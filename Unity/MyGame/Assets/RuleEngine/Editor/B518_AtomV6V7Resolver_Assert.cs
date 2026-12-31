// B518_AtomV6V7Resolver_Assert.cs — 会话502 · P1 TargetResolver 第 2/3 个生产消费者：AtomEngine v6 `AtomBuffOnlyResolveTargets` 与 v7 `AtomTimedBuffOnlyResolveTargets` 薄适配
//
// 口径：真卡池 CardDatabase.Load + live truth；主证据 = 真·手牌打出 RuleCore.PlayCard（扣费→离手→PlayTactic→原子入口）与 B497/B498 同款直接执行入口
//   RuleCore.StructuredAtomTryExecuteTacticForTest（只用于自然出牌不可达的边界：残骸/已死/敌方/未落盘 chosen、chosen=null、合成未知卡种、WIRE）。
//   本断言只钉可观察行为（目标集合/顺序/每行生效数/计数/日志/RNG）+ 一个明确标注的 WIRE 段（反射直调私有解析器、非 canon 合成 step，用于证明生产路径已真的切到契约）。
//   · DATA：全池扫描 v6 仍恰 AM45/AM50/GOF72/SOR40/TAU73/UM33（12 行）、v7 仍恰 DA50/GOF101/SAU44/TAU43/TAU74/e01…（12 行），逐步 TargetShape 与旧一致，零计数零 Drift。
//   · V6_POS：六卡真手牌：AM45/UM33/SOR40（T30→T30）、AM50（T30→T90 含 Vehicle：载具 chosen 两行/非载具只 row0/敌方载具只 row0 不筛/督军 chosen 只 row0）、
//             GOF72（T90 含 Vehicle→T90 排除 Vehicle：载具只 row0/非载具野兽只 row1）、TAU73（T10 友方步兵两行）：PlayOrder 顺序（非棋盘格序）、同号稳定、-1 末尾、空桌、满场 8 步兵。
//   · V6_EDGE：AM45 ta30 chosen 残骸/已死/空/敌方（不筛、交施加原语拒）；GOF72 ta90 敌方/残骸/已死带 Vehicle/督军带运行时 vehicle 词。
//   · V7_POS：六卡真手牌：DA50（T10 友方督军+全部非残骸部队两行：混排 + 满场 9 目标）、SAU44（T10 全友方→T10 其中当前带 destroyer 的运行时刻词：含督军/运行时授予/残骸死亡敌方剔除/无词时空第二行）、
//             TAU43、e01（T30→T30）、GOF101（T90 已有 stomp→T90 尚无 stomp；运行时关键词、hero chosen、hero 已有 stomp）、TAU74（T30→T90 友方 Infantry 部队：步兵/载具/野兽）。
//   · V7_EDGE：TAU43 ta30 残骸/已死/空；GOF101 ta90 敌方 stomp/残骸 stomp/已死带 stomp/已死无 stomp；TAU74 ta90 残骸/已死/空/敌方步兵/督军。
//   · GAP ：真行为 Indeterminate/gap 整卡回落：TAU73/DA50 的 ta10 遇合成未知卡种（gap 固定文案「ta10 波3 目标解算返回 null」+ 旧诊断警告路径）、AM50/TAU74/GOF101 的 ta90 未知卡种（Detail=Matches gap 原文）、
//             AM50/GOF101 未落盘 chosen（gap「候选不在任何一方棋盘上 ⇒ 阵营判不了」）：整卡 false、零计数、零半施加、恰好一条 gap 日志、RNG 不动。
//   · WIRE：反射直调 v6/v7 私有解析器（合成 StructuredAtomStep；⛔ 非生产可达输入）：ta30 缺 criteria / ta10 缺 Wave3 视图 / ta90 缺 criteria / 未知 shape / step null 等旧新同值；
//             ★ 六个判别探针（ta30 Logic=null、ta10 非 null 但 Row 为空的畸形 Wave3、ta90 非 canon selectMethod=5）：未改基线必红，新版全绿 ⇒ 证明两函数的生产体确实已走 ResolveUnitTargets（不是自证同义反复）。
// 全部正/边场景 rng 游标前后不变（v6/v7 canon maxTargets=targetSelectMethod=0 ⇒ 零抽取）；executions/steps/buffed/declined 语义零改。
// ⚠️ 离屏 ownerprobe 绿只是 Editor/实现级快测；Unity Editor L1 / 全量 / Player L2 由主对话复核；不是验收。
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using RuleEngine;
using UnityEngine;

public static class B518_AtomV6V7Resolver_Assert
{
    const string Tag = "B518ATOMV67R";
    const int SeedBase = 518000;
    const int KwInfantry = 5;
    const int KwVehicle = 10;
    const int KwBeast = 35;
    const string E01 = "e01e8e933ad574b44bce5473ae486667";
    const string LaneV6 = "tactic_body_buffonly";
    const string LaneV7 = "tactic_body_buffonly_timed";
    const string ShT30 = "ta30_chosen";
    const string ShInf10 = "ta10_friendly_minions_kw5";
    const string ShVeh = "ta90_friendly_minions_kw10";
    const string ShVehX = "ta90_friendly_minions_kw10_exclude";
    const string ShHM10 = "ta10_friendly_hero_minions";
    const string ShHM680 = "ta10_friendly_hero_minions_trait680";
    const string ShHM1240 = "ta90_friendly_hero_minions_trait1240";
    const string ShHM1240X = "ta90_friendly_hero_minions_trait1240_exclude";
    const string ShIM5 = "ta90_friendly_minions_kw5";
    const string GapUnplaced = "候选不在任何一方棋盘上 ⇒ 阵营判不了";
    const string GapUnknownKind = "卡种白名单：候选的卡种本版没建模（或对应那一格未知）⇒ 判不了";
    const string GapTa10Null = "ta10 波3 目标解算返回 null";
    const string GapTa10NoWave3 = "ta10 缺 Wave3 只读视图";
    const string GapCriteriaEmpty = "criteria 映射为空";

    static readonly Regex ReHash = new Regex(@"#(\d+) ([^(]+?)\(slot=(-?\d+)", RegexOptions.Compiled);
    static readonly Regex ReXY = new Regex(@"生效 (\d+)/(\d+) 个目标", RegexOptions.Compiled);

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
    //  夹具（与 B497/B498/B515 同口径；全部 id/名字带 B518_ 前缀）
    // ==================================================================================================
    static CardDef Get(List<CardDef> pool, string id)
    {
        if (pool == null) return null;
        for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].Id == id) return pool[i];
        return null;
    }

    static CardDef Pad(int p, int i) { return new CardDef("B518_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0); }
    static CardDef Hero(string id) { return new CardDef(id, id, "hero", "", null, "Test", 0, 0, 30, 0, null, subtype: "Warlord"); }

    /// <summary>合成兵：关键字号显式 AttachKeywordId（infantry=5 / vehicle=10 / beast=35），不走 subtype 兜底。</summary>
    static CardDef FakeUnit(string id, int attack, int health, int range, int keywordId)
    {
        string sub = keywordId == KwInfantry ? "Infantry" : keywordId == KwVehicle ? "Vehicle" : keywordId == KwBeast ? "Beast" : "Other";
        var c = new CardDef(id, id, "unit", "", "common", "Test", 1, attack, health, range, null, subtype: sub);
        c.AttachKeywordId(keywordId);
        return c;
    }

    static CardDef Relic(string id) { return new CardDef(id, id, "relic", "", "common", "Test", 1, 2, 4, 1, null); }

    static BattleContext Ctx(int seed)
    {
        var ctx = RuleCore.NewBattle(new List<CardDef> { Hero("B518_HERO0") }, new List<CardDef> { Hero("B518_HERO1") }, seed: seed, shuffle: false);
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

    static bool Ready(OwnerAssertReporter R, string tag, params UnitState[] us)
    {
        for (int i = 0; i < us.Length; i++) if (us[i] == null) { R.Ok(false, tag + ".setup", "unit[" + i + "] null"); return false; }
        return true;
    }

    static int LogIdx(BattleContext ctx, int from, string needle)
    {
        for (int i = Math.Max(0, from); i < ctx.Events.Count; i++) { string s = ctx.Events[i]; if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) return i; }
        return -1;
    }

    static int AtomLogCount(BattleContext ctx, int from)
    {
        int n = 0;
        for (int i = Math.Max(0, from); i < ctx.Events.Count; i++) { string s = ctx.Events[i]; if (s != null && s.StartsWith("原子引擎[", StringComparison.Ordinal)) n++; }
        return n;
    }

    static string Tail(BattleContext ctx, int from, int max = 10)
    {
        var sb = new StringBuilder();
        for (int i = Math.Max(0, from); i < ctx.Events.Count && i < from + max; i++)
        {
            string s = ctx.Events[i] ?? "";
            if (s.Length > 230) s = s.Substring(0, 230);
            sb.Append(" || E").Append(i).Append(' ').Append(s);
        }
        return sb.ToString();
    }

    static string Stat(UnitState u) { return u == null ? "null" : u.Name + " atk=" + u.Attack + " rng=" + u.RangedAttack + " arm=" + u.Armor + " hp=" + u.Health + "/" + u.MaxHealth + " temp=" + (u.TempBuffs != null ? u.TempBuffs.Count : -1); }
    static string[] Arr(params string[] xs) { return xs; }

    static int PlayTacticFromHand(BattleContext ctx, CardDef card, int targetSlot)
    {
        if (ctx == null || card == null) return -999;
        ctx.Players[0].Hand.Add(ctx.NewInstance(card));
        int idx = ctx.Players[0].Hand.Count - 1;
        int code = RuleCore.PlayCard(ctx, 0, idx, targetSlot, out int placed);
        RuleCore.PumpActionQueues(ctx);
        return code;
    }

    // ==================================================================================================
    //  通用判定：两行目标表 / 每行 X/Y / 计数 / 日志 / RNG
    // ==================================================================================================
    static void CheckRow(OwnerAssertReporter R, string tag, string line, string[] exp, string shape, int hits)
    {
        var obs = new List<string>();
        foreach (Match m in ReHash.Matches(line)) obs.Add(m.Groups[2].Value);
        string got = string.Join(">", obs.ToArray()); string want = string.Join(">", exp);
        Match xy = ReXY.Match(line);
        string gotXy = xy.Success ? xy.Groups[1].Value + "/" + xy.Groups[2].Value : "?";
        string wantXy = hits + "/" + exp.Length;
        bool shapeOk = line.IndexOf("（" + shape + " · ", StringComparison.Ordinal) >= 0;
        bool ok = shapeOk && got == want && gotXy == wantXy;
        R.Ok(ok, tag + ".shape.targetsInOrder.xy", "shape=" + (shapeOk ? "ok" : "MISSING(want " + shape + ")") + " xy=" + gotXy + " want=" + wantXy + " got=[" + got + "] want=[" + want + "] line=" + (line.Length > 170 ? line.Substring(0, 170) : line));
    }

    /// <summary>hits0/hits1 = 该行「生效 X」的 X；目标个数 Y 由 exp 长度给。exp 顺序 = 日志 #0/#1… 顺序 = 解算返回 List 顺序。</summary>
    static void CheckRows(OwnerAssertReporter R, string tag, BattleContext ctx, string id, int ev0, int ri0, bool claimed, int reportedFired, int hits0, int hits1, string[] exp0, string[] exp1, string sh0, string sh1, bool exactThree)
    {
        int fired = hits0 + hits1; int declined = fired == 0 ? 1 : 0;
        R.Ok(claimed && (reportedFired < 0 || reportedFired == fired), tag + ".claimed.fired=" + fired, "claimed=" + claimed + " reportedFired=" + reportedFired + " expectFired=" + fired);
        R.Ok(Exec == 1 && Steps == 2 && Buffed == fired && Declined == declined && Applied == 0 && Stunned == 0 && Drift == 0, tag + ".counters.exec1.steps2.buffed" + fired + ".declined" + declined, Counters());
        R.Ok(ctx.RandomNumbersIndex == ri0, tag + ".rngCursorUnchanged", "rng " + ri0 + "→" + ctx.RandomNumbersIndex);
        int i0 = LogIdx(ctx, ev0, "·" + id + "·step0：组合步骤 0/2 ca30 buffOthers");
        int i1 = LogIdx(ctx, ev0, "·" + id + "·step1：组合步骤 1/2 ca30 buffOthers");
        int iS = LogIdx(ctx, ev0, "·" + id + "·tactic：按 truth logic");
        bool key = i0 >= 0 && i1 > i0 && iS > i1 && LogIdx(ctx, ev0, "目标解算判不了") < 0 && LogIdx(ctx, ev0, "criteria_indeterminate") < 0;
        if (exactThree) key = key && AtomLogCount(ctx, ev0) == 3;
        R.Ok(key, tag + ".logs.step0.step1.summaryInOrder.noGap" + (exactThree ? ".exactly3AtomLines" : ""), "i0=" + i0 + " i1=" + i1 + " iS=" + iS + " atoms=" + AtomLogCount(ctx, ev0) + " " + Tail(ctx, ev0));
        string L0 = i0 >= 0 ? ctx.Events[i0] : ""; string L1 = i1 >= 0 ? ctx.Events[i1] : ""; string LS = iS >= 0 ? ctx.Events[iS] : "";
        CheckRow(R, tag + ".row0", L0, exp0, sh0, hits0);
        CheckRow(R, tag + ".row1", L1, exp1, sh1, hits1);
        string tail = "计数[executions=1,applied=0,stunned=0,buffed=" + fired + ",steps=2,declined=" + declined + "]";
        R.Ok(iS >= 0 && LS.IndexOf("（buffHits=" + fired + "）；", StringComparison.Ordinal) >= 0 && LS.IndexOf("2 步", StringComparison.Ordinal) >= 0 && LS.EndsWith(tail, StringComparison.Ordinal), tag + ".summary.buffHits" + fired + ".declined" + declined, LS);
    }

    // ==================================================================================================
    //  DATA
    // ==================================================================================================
    static void SectionData(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        string[] ids6 = { "AM45", "AM50", "GOF72", "SOR40", "TAU73", "UM33" };
        string[][] shapes6 =
        {
            Arr(ShT30, ShT30), Arr(ShT30, ShVeh), Arr(ShVeh, ShVehX), Arr(ShT30, ShT30), Arr(ShInf10, ShInf10), Arr(ShT30, ShT30),
        };
        string[] ids7 = { "DA50", "GOF101", "SAU44", "TAU43", "TAU74", E01 };
        string[][] shapes7 =
        {
            Arr(ShHM10, ShHM10), Arr(ShHM1240, ShHM1240X), Arr(ShHM10, ShHM680), Arr(ShT30, ShT30), Arr(ShT30, ShIM5), Arr(ShT30, ShT30),
        };
        var v6 = new List<string>(); var v7 = new List<string>(); int r6 = 0, r7 = 0;
        for (int i = 0; i < pool.Count; i++)
        {
            var c = pool[i]; if (c == null) continue;
            var s6 = RuleCore.StructuredAtomBuffOnlySnapshotForTest(c);
            if (s6 != null && s6.Length == 1 && s6[0] != null && s6[0].Lane == LaneV6) { v6.Add(c.Id); r6 += s6[0].StepKinds != null ? s6[0].StepKinds.Length : 0; }
            var s7 = RuleCore.StructuredAtomBuffOnlyTimedSnapshotForTest(c);
            if (s7 != null && s7.Length == 1 && s7[0] != null && s7[0].Lane == LaneV7) { v7.Add(c.Id); r7 += s7[0].StepKinds != null ? s7[0].StepKinds.Length : 0; }
        }
        v6.Sort(StringComparer.Ordinal); v7.Sort(StringComparer.Ordinal);
        string got6 = string.Join(",", v6.ToArray()); string got7 = string.Join(",", v7.ToArray());
        R.Ok(got6 == string.Join(",", ids6) && r6 == 12, "b518.data.v6.scan.exact6cards12rows", "got=" + got6 + " rows=" + r6);
        R.Ok(got7 == string.Join(",", ids7) && r7 == 12, "b518.data.v7.scan.exact6cards12rows", "got=" + got7 + " rows=" + r7);
        for (int k = 0; k < ids6.Length; k++)
        {
            var c = Get(pool, ids6[k]);
            var s = c == null ? null : RuleCore.StructuredAtomBuffOnlySnapshotForTest(c);
            string got = s != null && s.Length == 1 && s[0] != null && s[0].StepTargetShapes != null ? string.Join(">", s[0].StepTargetShapes) : "null";
            string want = string.Join(">", shapes6[k]);
            R.Ok(c != null && s != null && s.Length == 1 && s[0].Lane == LaneV6 && got == want && RuleCore.StructuredAtomOwnsBuffOnlyTacticForTest(c) && !RuleCore.StructuredAtomOwnsTimedBuffTacticForTest(c), "b518.data.v6." + ids6[k] + ".shapesAndOwnerUnchanged", "lane/shapes=" + got + " want=" + want);
        }
        for (int k = 0; k < ids7.Length; k++)
        {
            var c = Get(pool, ids7[k]);
            var s = c == null ? null : RuleCore.StructuredAtomBuffOnlyTimedSnapshotForTest(c);
            string got = s != null && s.Length == 1 && s[0] != null && s[0].StepTargetShapes != null ? string.Join(">", s[0].StepTargetShapes) : "null";
            string want = string.Join(">", shapes7[k]);
            R.Ok(c != null && s != null && s.Length == 1 && s[0].Lane == LaneV7 && got == want && RuleCore.StructuredAtomOwnsTimedBuffTacticForTest(c) && !RuleCore.StructuredAtomOwnsBuffOnlyTacticForTest(c), "b518.data.v7." + ids7[k] + ".shapesAndOwnerUnchanged", "lane/shapes=" + got + " want=" + want);
        }
        R.Ok(Drift == 0 && ZeroCounts(), "b518.data.scan.noDriftNoCounts", Counters());
        ResetMine();
    }

    // ==================================================================================================
    //  V6 · POS（真手牌）
    // ==================================================================================================
    static void V6Pos(OwnerAssertReporter R, List<CardDef> pool)
    {
        // AM45 T30→T30
        {
            ResetMine(); var ctx = Ctx(SeedBase + 1);
            var chosen = PlaceReady(ctx, 0, 2, FakeUnit("B518_AM45_CHOSEN", 3, 4, 1, KwInfantry));
            var other = PlaceReady(ctx, 0, 6, FakeUnit("B518_AM45_OTHER_VEH", 2, 5, 2, KwVehicle));
            var enemy = PlaceReady(ctx, 1, 0, FakeUnit("B518_AM45_ENEMY", 2, 4, 1, KwInfantry));
            if (!Ready(R, "b518.v6.am45", chosen, other, enemy)) return;
            int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex;
            int code = PlayTacticFromHand(ctx, Get(pool, "AM45"), 2);
            CheckRows(R, "b518.v6.am45.natural.rich", ctx, "AM45", ev0, ri0, code == RuleCodes.OK, -1, 1, 1, Arr("B518_AM45_CHOSEN"), Arr("B518_AM45_CHOSEN"), ShT30, ShT30, true);
        }
        // UM33 T30→T30
        {
            ResetMine(); var ctx = Ctx(SeedBase + 2);
            var chosen = PlaceReady(ctx, 0, 5, FakeUnit("B518_UM33_CHOSEN", 3, 4, 2, KwVehicle));
            var other = PlaceReady(ctx, 0, 0, FakeUnit("B518_UM33_OTHER", 4, 6, 1, KwInfantry));
            var enemy = PlaceReady(ctx, 1, 2, FakeUnit("B518_UM33_ENEMY", 5, 6, 1, KwInfantry));
            if (!Ready(R, "b518.v6.um33", chosen, other, enemy)) return;
            int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex;
            int code = PlayTacticFromHand(ctx, Get(pool, "UM33"), 5);
            CheckRows(R, "b518.v6.um33.natural.rich", ctx, "UM33", ev0, ri0, code == RuleCodes.OK, -1, 1, 1, Arr("B518_UM33_CHOSEN"), Arr("B518_UM33_CHOSEN"), ShT30, ShT30, true);
        }
        // SOR40 T30→T30
        {
            ResetMine(); var ctx = Ctx(SeedBase + 3);
            var chosen = PlaceReady(ctx, 0, 2, FakeUnit("B518_SOR40_CHOSEN", 2, 5, 1, KwInfantry));
            var other = PlaceReady(ctx, 0, 6, FakeUnit("B518_SOR40_OTHER", 3, 4, 1, KwVehicle));
            var enemy = PlaceReady(ctx, 1, 1, FakeUnit("B518_SOR40_ENEMY", 3, 4, 1, KwInfantry));
            if (!Ready(R, "b518.v6.sor40", chosen, other, enemy)) return;
            int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex;
            int code = PlayTacticFromHand(ctx, Get(pool, "SOR40"), 2);
            CheckRows(R, "b518.v6.sor40.natural.rich", ctx, "SOR40", ev0, ri0, code == RuleCodes.OK, -1, 1, 1, Arr("B518_SOR40_CHOSEN"), Arr("B518_SOR40_CHOSEN"), ShT30, ShT30, true);
        }
        // AM50 chosen = friendly Vehicle：两行都只 [chosen]（另一台友方载具不入 ta90）
        {
            ResetMine(); var ctx = Ctx(SeedBase + 4);
            var chosen = PlaceReady(ctx, 0, 2, FakeUnit("B518_AM50_CHOSEN_VEH", 3, 6, 1, KwVehicle));
            var allyVeh = PlaceReady(ctx, 0, 6, FakeUnit("B518_AM50_ALLY_VEH", 3, 5, 1, KwVehicle));
            var enemyVeh = PlaceReady(ctx, 1, 1, FakeUnit("B518_AM50_ENEMY_VEH", 3, 6, 1, KwVehicle));
            if (!Ready(R, "b518.v6.am50.veh", chosen, allyVeh, enemyVeh)) return;
            int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex;
            int code = PlayTacticFromHand(ctx, Get(pool, "AM50"), 2);
            CheckRows(R, "b518.v6.am50.natural.vehicleChosen.bothRows", ctx, "AM50", ev0, ri0, code == RuleCodes.OK, -1, 1, 1, Arr("B518_AM50_CHOSEN_VEH"), Arr("B518_AM50_CHOSEN_VEH"), ShT30, ShVeh, true);
        }
        // AM50 chosen = friendly Infantry：row0 ta30 命中；row1 ta90 Vehicle 不含步兵 → 空表
        {
            ResetMine(); var ctx = Ctx(SeedBase + 5);
            var chosen = PlaceReady(ctx, 0, 2, FakeUnit("B518_AM50_CHOSEN_INF", 3, 6, 1, KwInfantry));
            var allyVeh = PlaceReady(ctx, 0, 6, FakeUnit("B518_AM50_ALLY_VEH2", 3, 5, 1, KwVehicle));
            if (!Ready(R, "b518.v6.am50.inf", chosen, allyVeh)) return;
            int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex;
            int code = PlayTacticFromHand(ctx, Get(pool, "AM50"), 2);
            CheckRows(R, "b518.v6.am50.natural.nonVehicleChosen.row1Empty", ctx, "AM50", ev0, ri0, code == RuleCodes.OK, -1, 1, 0, Arr("B518_AM50_CHOSEN_INF"), Arr(), ShT30, ShVeh, true);
        }
        // AM50 direct chosen = enemy Vehicle：ta30 不筛照挂 row0；ta90 friendly gate 拒
        {
            ResetMine(); var ctx = Ctx(SeedBase + 6);
            var enemyVeh = PlaceReady(ctx, 1, 2, FakeUnit("B518_AM50_DIRECT_ENEMY_VEH", 3, 6, 1, KwVehicle));
            var allyVeh = PlaceReady(ctx, 0, 6, FakeUnit("B518_AM50_DIRECT_ALLY_VEH", 3, 5, 1, KwVehicle));
            if (!Ready(R, "b518.v6.am50.enemy", enemyVeh, allyVeh)) return;
            int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; int fired;
            bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "AM50"), enemyVeh, out fired);
            CheckRows(R, "b518.v6.am50.direct.enemyVehicle.ta30Only", ctx, "AM50", ev0, ri0, claimed, fired, 1, 0, Arr("B518_AM50_DIRECT_ENEMY_VEH"), Arr(), ShT30, ShVeh, true);
        }
        // AM50 direct chosen = 己方督军带运行时 Vehicle 词：ta30 不筛查照样挂 blast；ta90 includeHero=0 拒
        {
            ResetMine(); var ctx = Ctx(SeedBase + 7);
            var hero0 = ctx.Players[0].Warlord; if (!Ready(R, "b518.v6.am50.hero", hero0)) return;
            hero0.AddKeyword("vehicle", 1);
            int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; int fired;
            bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "AM50"), hero0, out fired);
            CheckRows(R, "b518.v6.am50.direct.heroChosenWithVehicleKw.ta30Only", ctx, "AM50", ev0, ri0, claimed, fired, 1, 0, Arr("B518_HERO0"), Arr(), ShT30, ShVeh, true);
        }
        // GOF72 chosen = friendly Vehicle：row0 命中+挂 bloodthirst；row1 excludeRace 拒载具 → 空
        {
            ResetMine(); var ctx = Ctx(SeedBase + 8);
            var chosen = PlaceReady(ctx, 0, 1, FakeUnit("B518_GOF72_CHOSEN_VEH", 3, 6, 1, KwVehicle));
            var allyInf = PlaceReady(ctx, 0, 6, FakeUnit("B518_GOF72_ALLY_INF", 2, 5, 1, KwInfantry));
            var enemyVeh = PlaceReady(ctx, 1, 1, FakeUnit("B518_GOF72_ENEMY_VEH", 3, 6, 1, KwVehicle));
            if (!Ready(R, "b518.v6.gof72.veh", chosen, allyInf, enemyVeh)) return;
            int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex;
            int code = PlayTacticFromHand(ctx, Get(pool, "GOF72"), 1);
            CheckRows(R, "b518.v6.gof72.natural.vehicleChosen.row1Excluded", ctx, "GOF72", ev0, ri0, code == RuleCodes.OK, -1, 1, 0, Arr("B518_GOF72_CHOSEN_VEH"), Arr(), ShVeh, ShVehX, true);
        }
        // GOF72 chosen = friendly Beast（非载具非步兵）：row0 include 拒 → 空；row1 exclude 收 → 命中
        {
            ResetMine(); var ctx = Ctx(SeedBase + 9);
            var chosen = PlaceReady(ctx, 0, 2, FakeUnit("B518_GOF72_CHOSEN_BEAST", 3, 5, 0, KwBeast));
            var allyVeh = PlaceReady(ctx, 0, 6, FakeUnit("B518_GOF72_ALLY_VEH", 3, 5, 1, KwVehicle));
            if (!Ready(R, "b518.v6.gof72.beast", chosen, allyVeh)) return;
            int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex;
            int code = PlayTacticFromHand(ctx, Get(pool, "GOF72"), 2);
            CheckRows(R, "b518.v6.gof72.natural.nonVehicleBeastChosen.row0Empty.row1Hit", ctx, "GOF72", ev0, ri0, code == RuleCodes.OK, -1, 0, 1, Arr(), Arr("B518_GOF72_CHOSEN_BEAST"), ShVeh, ShVehX, true);
        }
        // GOF72 direct chosen = enemy Vehicle：两行 friendlyUnits=1 都拒
        {
            ResetMine(); var ctx = Ctx(SeedBase + 10);
            var enemyVeh = PlaceReady(ctx, 1, 1, FakeUnit("B518_GOF72_ENEMY_CHOSEN_VEH", 3, 6, 1, KwVehicle));
            var allyVeh = PlaceReady(ctx, 0, 6, FakeUnit("B518_GOF72_ALLY_VEH2", 3, 5, 1, KwVehicle));
            if (!Ready(R, "b518.v6.gof72.enemy", enemyVeh, allyVeh)) return;
            int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; int fired;
            bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "GOF72"), enemyVeh, out fired);
            CheckRows(R, "b518.v6.gof72.direct.enemyVehicle.bothEmpty", ctx, "GOF72", ev0, ri0, claimed, fired, 0, 0, Arr(), Arr(), ShVeh, ShVehX, true);
        }
        // GOF72 direct chosen = friendly Vehicle 残骸：includeRemnants=0 两行都拒
        {
            ResetMine(); var ctx = Ctx(SeedBase + 11);
            var rem = PlaceReady(ctx, 0, 2, FakeUnit("B518_GOF72_REMNANT_VEH", 3, 5, 1, KwVehicle));
            if (!Ready(R, "b518.v6.gof72.remnant", rem)) return;
            rem.IsRemnant = true;
            int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; int fired;
            bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "GOF72"), rem, out fired);
            CheckRows(R, "b518.v6.gof72.direct.remnantVehicle.bothEmpty", ctx, "GOF72", ev0, ri0, claimed, fired, 0, 0, Arr(), Arr(), ShVeh, ShVehX, true);
        }
        // GOF72 direct chosen = friendly Vehicle 已死：ta90 不判活 → row0 仍列 chosen 但施加原语拒；row1 排除载具 → 空
        {
            ResetMine(); var ctx = Ctx(SeedBase + 12);
            var dead = PlaceReady(ctx, 0, 2, FakeUnit("B518_GOF72_DEAD_VEH", 3, 5, 1, KwVehicle));
            if (!Ready(R, "b518.v6.gof72.dead", dead)) return;
            dead.Health = 0;
            int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; int fired;
            bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "GOF72"), dead, out fired);
            CheckRows(R, "b518.v6.gof72.direct.deadVehicle.row0ListsRejectsApply", ctx, "GOF72", ev0, ri0, claimed, fired, 0, 0, Arr("B518_GOF72_DEAD_VEH"), Arr(), ShVeh, ShVehX, false);
        }
        // GOF72 direct chosen = 己方督军带运行时 Vehicle 词：includeHero=0 → 两行都不收督军
        {
            ResetMine(); var ctx = Ctx(SeedBase + 13);
            var hero0 = ctx.Players[0].Warlord; if (!Ready(R, "b518.v6.gof72.hero", hero0)) return;
            hero0.AddKeyword("vehicle", 1);
            int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; int fired;
            bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "GOF72"), hero0, out fired);
            CheckRows(R, "b518.v6.gof72.direct.heroWithVehicleKw.bothEmpty", ctx, "GOF72", ev0, ri0, claimed, fired, 0, 0, Arr(), Arr(), ShVeh, ShVehX, true);
        }
        // TAU73 T10 友方步兵：PlayOrder 顺序（非棋盘格号）；敌/载具/野兽/残骸/已死/督军全剔除
        {
            ResetMine(); var ctx = Ctx(SeedBase + 14);
            var infSix = PlaceReady(ctx, 0, 6, FakeUnit("B518_TAU73_INF_SLOT6_FIRST", 2, 3, 1, KwInfantry));
            var veh = PlaceReady(ctx, 0, 1, FakeUnit("B518_TAU73_VEHICLE", 3, 5, 1, KwVehicle));
            var beast = PlaceReady(ctx, 0, 2, FakeUnit("B518_TAU73_BEAST", 3, 5, 0, KwBeast));
            var infZero = PlaceReady(ctx, 0, 0, FakeUnit("B518_TAU73_INF_SLOT0_SECOND", 2, 3, 1, KwInfantry));
            var rem = PlaceReady(ctx, 0, 7, FakeUnit("B518_TAU73_REMNANT_INF", 2, 2, 0, KwInfantry));
            var dead = PlaceReady(ctx, 0, 8, FakeUnit("B518_TAU73_DEAD_INF", 2, 2, 0, KwInfantry));
            var enemyInf = PlaceReady(ctx, 1, 0, FakeUnit("B518_TAU73_ENEMY_INF", 2, 4, 1, KwInfantry));
            if (!Ready(R, "b518.v6.tau73.orderTrap", infSix, veh, beast, infZero, rem, dead, enemyInf)) return;
            rem.IsRemnant = true; dead.Health = 0;
            int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex;
            int code = PlayTacticFromHand(ctx, Get(pool, "TAU73"), -1);
            CheckRows(R, "b518.v6.tau73.natural.orderByPlayOrderNotSlot", ctx, "TAU73", ev0, ri0, code == RuleCodes.OK, -1, 2, 2, Arr("B518_TAU73_INF_SLOT6_FIRST", "B518_TAU73_INF_SLOT0_SECOND"), Arr("B518_TAU73_INF_SLOT6_FIRST", "B518_TAU73_INF_SLOT0_SECOND"), ShInf10, ShInf10, true);
        }
        // TAU73 顺序边：同 PlayOrder 保持棋盘遍历序（稳定）；PlayOrder=-1 排末尾
        {
            ResetMine(); var ctx = Ctx(SeedBase + 15);
            var a = PlaceReady(ctx, 0, 0, FakeUnit("B518_TAU73_TIE_SLOT0", 2, 3, 1, KwInfantry));
            var c = PlaceReady(ctx, 0, 2, FakeUnit("B518_TAU73_NEG_SLOT2", 2, 3, 1, KwInfantry));
            var b = PlaceReady(ctx, 0, 6, FakeUnit("B518_TAU73_TIE_SLOT6", 2, 3, 1, KwInfantry));
            if (!Ready(R, "b518.v6.tau73.tie", a, c, b)) return;
            a.PlayOrder = 7; b.PlayOrder = 7; c.PlayOrder = -1;
            int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex;
            int code = PlayTacticFromHand(ctx, Get(pool, "TAU73"), -1);
            CheckRows(R, "b518.v6.tau73.natural.tieStableAndMinusOneLast", ctx, "TAU73", ev0, ri0, code == RuleCodes.OK, -1, 3, 3, Arr("B518_TAU73_TIE_SLOT0", "B518_TAU73_TIE_SLOT6", "B518_TAU73_NEG_SLOT2"), Arr("B518_TAU73_TIE_SLOT0", "B518_TAU73_TIE_SLOT6", "B518_TAU73_NEG_SLOT2"), ShInf10, ShInf10, true);
        }
        // TAU73 空桌（无合格友方步兵）：两行合法空表，仍认领 declined1
        {
            ResetMine(); var ctx = Ctx(SeedBase + 16);
            var veh = PlaceReady(ctx, 0, 0, FakeUnit("B518_TAU73_EMPTY_VEH", 3, 5, 1, KwVehicle));
            var beast = PlaceReady(ctx, 0, 1, FakeUnit("B518_TAU73_EMPTY_BEAST", 3, 5, 0, KwBeast));
            var foeInf = PlaceReady(ctx, 1, 0, FakeUnit("B518_TAU73_EMPTY_FOEINF", 2, 3, 1, KwInfantry));
            if (!Ready(R, "b518.v6.tau73.empty", veh, beast, foeInf)) return;
            int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex;
            int code = PlayTacticFromHand(ctx, Get(pool, "TAU73"), -1);
            CheckRows(R, "b518.v6.tau73.natural.empty.noQualifiedFriendlyInfantry", ctx, "TAU73", ev0, ri0, code == RuleCodes.OK, -1, 0, 0, Arr(), Arr(), ShInf10, ShInf10, true);
        }
        // TAU73 满场：己方 8 格全步兵 + 督军；逆格号落子，输出=PlayOrder 落子序，8×2=16 buffed
        {
            ResetMine(); var ctx = Ctx(SeedBase + 17);
            int[] slots = { 8, 0, 7, 1, 6, 2, 5, 3 };
            var exp = new string[8]; bool ok = true;
            for (int i = 0; i < slots.Length; i++)
            {
                string nm = "B518_TAU73_FULL_" + i + "_S" + slots[i];
                var u = PlaceReady(ctx, 0, slots[i], FakeUnit(nm, i + 1, 4 + i, i, KwInfantry));
                if (u == null) ok = false; exp[i] = nm;
            }
            if (!ok) { R.Ok(false, "b518.v6.tau73.fullBoard.setup", "place failed"); return; }
            int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex;
            int code = PlayTacticFromHand(ctx, Get(pool, "TAU73"), -1);
            CheckRows(R, "b518.v6.tau73.natural.fullBoard8Infantry.orderByPlayOrder", ctx, "TAU73", ev0, ri0, code == RuleCodes.OK, -1, 8, 8, exp, exp, ShInf10, ShInf10, true);
        }
    }

    // ==================================================================================================
    //  V6 · EDGE（直接执行入口；自然出牌不可达/合成态）
    // ==================================================================================================
    static void V6Edge(OwnerAssertReporter R, List<CardDef> pool)
    {
        // AM45 ta30 chosen 残骸：两行目标表仍列 [残骸]（ta30 不筛），施加原语全拒（AddStats 只收带 healthChange / addTrait 拒 bt3）
        {
            ResetMine(); var ctx = Ctx(SeedBase + 31);
            var rem = PlaceReady(ctx, 0, 2, FakeUnit("B518_AM45_REMNANT", 2, 4, 1, KwInfantry));
            if (!Ready(R, "b518.v6.am45.remnant", rem)) return;
            rem.IsRemnant = true;
            string before = Stat(rem);
            int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; int fired;
            bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "AM45"), rem, out fired);
            CheckRows(R, "b518.v6.am45.direct.remnant.listedBothRowsNotApplied", ctx, "AM45", ev0, ri0, claimed, fired, 0, 0, Arr("B518_AM45_REMNANT"), Arr("B518_AM45_REMNANT"), ShT30, ShT30, false);
            R.Ok(Stat(rem) == before, "b518.v6.am45.direct.remnant.stateUnchanged", before + " -> " + Stat(rem));
        }
        // AM45 ta30 chosen 已死：两行都列 [已死]
        {
            ResetMine(); var ctx = Ctx(SeedBase + 32);
            var dead = PlaceReady(ctx, 0, 2, FakeUnit("B518_AM45_DEAD", 2, 4, 1, KwInfantry));
            if (!Ready(R, "b518.v6.am45.dead", dead)) return;
            dead.Health = 0; string before = Stat(dead);
            int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; int fired;
            bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "AM45"), dead, out fired);
            CheckRows(R, "b518.v6.am45.direct.dead.listedBothRowsNotApplied", ctx, "AM45", ev0, ri0, claimed, fired, 0, 0, Arr("B518_AM45_DEAD"), Arr("B518_AM45_DEAD"), ShT30, ShT30, false);
            R.Ok(Stat(dead) == before && !dead.IsAlive, "b518.v6.am45.direct.dead.stateUnchanged", before + " -> " + Stat(dead));
        }
        // AM45 ta30 chosen=null：两行合法空表，不自动点选其他友军/督军
        {
            ResetMine(); var ctx = Ctx(SeedBase + 33);
            var by = PlaceReady(ctx, 0, 6, FakeUnit("B518_AM45_NULL_BYSTANDER", 2, 4, 1, KwInfantry));
            var hero0 = ctx.Players[0].Warlord;
            if (!Ready(R, "b518.v6.am45.null", by, hero0)) return;
            int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; int fired;
            bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "AM45"), null, out fired);
            CheckRows(R, "b518.v6.am45.direct.chosenNull.bothEmpty", ctx, "AM45", ev0, ri0, claimed, fired, 0, 0, Arr(), Arr(), ShT30, ShT30, true);
        }
        // AM45 ta30 chosen=敌方步兵：不筛不判阵营，两行照样施加（AddStats + AddTrait）
        {
            ResetMine(); var ctx = Ctx(SeedBase + 34);
            var enemy = PlaceReady(ctx, 1, 1, FakeUnit("B518_AM45_ENEMY_CHOSEN", 3, 5, 1, KwInfantry));
            var ally = PlaceReady(ctx, 0, 6, FakeUnit("B518_AM45_BYSTANDER", 2, 4, 1, KwInfantry));
            if (!Ready(R, "b518.v6.am45.enemy", enemy, ally)) return;
            int atk0 = enemy.Attack; string allyBefore = Stat(ally);
            int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; int fired;
            bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "AM45"), enemy, out fired);
            CheckRows(R, "b518.v6.am45.direct.enemyChosen.ta30UnfilteredBothApply", ctx, "AM45", ev0, ri0, claimed, fired, 1, 1, Arr("B518_AM45_ENEMY_CHOSEN"), Arr("B518_AM45_ENEMY_CHOSEN"), ShT30, ShT30, true);
            R.Ok(enemy.Attack == atk0 + 2 && enemy.KwValue("concussive") == 1 && Stat(ally) == allyBefore, "b518.v6.am45.direct.enemyChosen.actuallyBuffedAllyUntouched", "enemy=" + Stat(enemy) + " kw=" + enemy.KwValue("concussive") + " ally=" + Stat(ally));
        }
    }

    // ==================================================================================================
    //  V7 · POS（真手牌）
    // ==================================================================================================
    static void V7Pos(OwnerAssertReporter R, List<CardDef> pool)
    {
        // DA50 T10 友方督军+全部非残骸部队（两行同池）：PlayOrder 顺序；残骸/已死/敌方/敌方督军全剔除
        {
            ResetMine(); var ctx = Ctx(SeedBase + 101);
            var inf6 = PlaceReady(ctx, 0, 6, FakeUnit("B518_DA50_INF6_FIRST", 2, 4, 1, KwInfantry));
            var veh = PlaceReady(ctx, 0, 1, FakeUnit("B518_DA50_VEH", 3, 5, 3, KwVehicle));
            var beast = PlaceReady(ctx, 0, 2, FakeUnit("B518_DA50_BEAST", 1, 3, 0, KwBeast));
            var rem = PlaceReady(ctx, 0, 3, FakeUnit("B518_DA50_REMNANT", 2, 2, 0, KwInfantry));
            var dead = PlaceReady(ctx, 0, 5, FakeUnit("B518_DA50_DEAD", 2, 2, 0, KwInfantry));
            var enemy = PlaceReady(ctx, 1, 0, FakeUnit("B518_DA50_ENEMY", 2, 4, 1, KwInfantry));
            if (!Ready(R, "b518.v7.da50.rich", inf6, veh, beast, rem, dead, enemy)) return;
            rem.IsRemnant = true; dead.Health = 0;
            int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex;
            int code = PlayTacticFromHand(ctx, Get(pool, "DA50"), -1);
            string[] exp = Arr("B518_HERO0", "B518_DA50_INF6_FIRST", "B518_DA50_VEH", "B518_DA50_BEAST");
            CheckRows(R, "b518.v7.da50.natural.rich.heroFirstThenPlayOrder", ctx, "DA50", ev0, ri0, code == RuleCodes.OK, -1, 4, 4, exp, exp, ShHM10, ShHM10, true);
        }
        // DA50 满场：己方 8 格全放 + 督军 = 9 目标 ×2 行 = 18；逆格号落子，顺序=PlayOrder（督军先）
        {
            ResetMine(); var ctx = Ctx(SeedBase + 102);
            int[] slots = { 8, 0, 7, 1, 6, 2, 5, 3 };
            var exp = new string[9]; exp[0] = "B518_HERO0"; bool ok = true;
            for (int i = 0; i < slots.Length; i++)
            {
                string nm = "B518_DA50_FULL_" + i + "_S" + slots[i];
                int kw = i % 3 == 0 ? KwVehicle : i % 3 == 1 ? KwBeast : KwInfantry;
                var u = PlaceReady(ctx, 0, slots[i], FakeUnit(nm, i + 1, 4 + i, i, kw));
                if (u == null) ok = false; exp[i + 1] = nm;
            }
            if (!ok) { R.Ok(false, "b518.v7.da50.fullBoard.setup", "place failed"); return; }
            int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex;
            int code = PlayTacticFromHand(ctx, Get(pool, "DA50"), -1);
            CheckRows(R, "b518.v7.da50.natural.fullBoard9Targets.heroThenPlacementOrder", ctx, "DA50", ev0, ri0, code == RuleCodes.OK, -1, 9, 9, exp, exp, ShHM10, ShHM10, true);
        }
        // SAU44 row0 T10 全友方；row1 仅当前带 destroyer 的运行时刻词（静态/运行时授予/督军都算）
        {
            ResetMine(); var ctx = Ctx(SeedBase + 103);
            var plain6 = PlaceReady(ctx, 0, 6, FakeUnit("B518_S44_PLAIN6_FIRST", 2, 4, 1, KwInfantry));
            var mkA = PlaceReady(ctx, 0, 0, FakeUnit("B518_S44_MARK_A", 3, 5, 1, KwVehicle));
            var plain1 = PlaceReady(ctx, 0, 1, FakeUnit("B518_S44_PLAIN1", 2, 4, 1, KwInfantry));
            var mkB = PlaceReady(ctx, 0, 2, FakeUnit("B518_S44_MARK_B", 3, 5, 0, KwInfantry));
            var remD = PlaceReady(ctx, 0, 3, FakeUnit("B518_S44_REM_DESTROYER", 3, 5, 1, KwInfantry));
            var deadD = PlaceReady(ctx, 0, 5, FakeUnit("B518_S44_DEAD_DESTROYER", 3, 5, 1, KwInfantry));
            var enemyD = PlaceReady(ctx, 1, 0, FakeUnit("B518_S44_ENEMY_DESTROYER", 3, 5, 1, KwInfantry));
            var hero0 = ctx.Players[0].Warlord;
            if (!Ready(R, "b518.v7.sau44.rich", plain6, mkA, plain1, mkB, remD, deadD, enemyD, hero0)) return;
            mkA.AddKeyword("destroyer", 1); mkB.AddKeyword("destroyer", 1); remD.AddKeyword("destroyer", 1); deadD.AddKeyword("destroyer", 1); enemyD.AddKeyword("destroyer", 1); hero0.AddKeyword("destroyer", 1);
            remD.IsRemnant = true; deadD.Health = 0;
            int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex;
            int code = PlayTacticFromHand(ctx, Get(pool, "SAU44"), -1);
            CheckRows(R, "b518.v7.sau44.natural.rich.row0All.row1RuntimeDestroyerInclHero", ctx, "SAU44", ev0, ri0, code == RuleCodes.OK, -1, 5, 3,
                Arr("B518_HERO0", "B518_S44_PLAIN6_FIRST", "B518_S44_MARK_A", "B518_S44_PLAIN1", "B518_S44_MARK_B"),
                Arr("B518_HERO0", "B518_S44_MARK_A", "B518_S44_MARK_B"), ShHM10, ShHM680, true);
        }
        // SAU44 无任何 destroyer：row0 全友方命中；row1 空表
        {
            ResetMine(); var ctx = Ctx(SeedBase + 104);
            var plain = PlaceReady(ctx, 0, 0, FakeUnit("B518_S44_PLAIN", 2, 4, 1, KwInfantry));
            var veh = PlaceReady(ctx, 0, 1, FakeUnit("B518_S44_VEH", 3, 5, 1, KwVehicle));
            var enemy = PlaceReady(ctx, 1, 0, FakeUnit("B518_S44_ENEMY", 2, 4, 1, KwInfantry));
            if (!Ready(R, "b518.v7.sau44.nodestroyer", plain, veh, enemy)) return;
            int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex;
            int code = PlayTacticFromHand(ctx, Get(pool, "SAU44"), -1);
            CheckRows(R, "b518.v7.sau44.natural.noDestroyer.row1Empty", ctx, "SAU44", ev0, ri0, code == RuleCodes.OK, -1, 3, 0, Arr("B518_HERO0", "B518_S44_PLAIN", "B518_S44_VEH"), Arr(), ShHM10, ShHM680, true);
        }
        // TAU43 T30→T30
        {
            ResetMine(); var ctx = Ctx(SeedBase + 105);
            var chosen = PlaceReady(ctx, 0, 2, FakeUnit("B518_TAU43_CHOSEN", 3, 5, 1, KwVehicle));
            var ally = PlaceReady(ctx, 0, 0, FakeUnit("B518_TAU43_ALLY", 2, 4, 1, KwInfantry));
            var enemy = PlaceReady(ctx, 1, 1, FakeUnit("B518_TAU43_ENEMY", 2, 4, 1, KwInfantry));
            if (!Ready(R, "b518.v7.tau43", chosen, ally, enemy)) return;
            int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex;
            int code = PlayTacticFromHand(ctx, Get(pool, "TAU43"), 2);
            CheckRows(R, "b518.v7.tau43.natural.rich", ctx, "TAU43", ev0, ri0, code == RuleCodes.OK, -1, 1, 1, Arr("B518_TAU43_CHOSEN"), Arr("B518_TAU43_CHOSEN"), ShT30, ShT30, true);
        }
        // e01 T30→T30
        {
            ResetMine(); var ctx = Ctx(SeedBase + 106);
            var chosen = PlaceReady(ctx, 0, 1, FakeUnit("B518_E01_CHOSEN", 2, 6, 1, KwVehicle));
            var ally = PlaceReady(ctx, 0, 0, FakeUnit("B518_E01_ALLY", 2, 4, 1, KwInfantry));
            var enemy = PlaceReady(ctx, 1, 2, FakeUnit("B518_E01_ENEMY", 4, 4, 1, KwInfantry));
            if (!Ready(R, "b518.v7.e01", chosen, ally, enemy)) return;
            int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex;
            int code = PlayTacticFromHand(ctx, Get(pool, E01), 1);
            CheckRows(R, "b518.v7.e01.natural.rich", ctx, E01, ev0, ri0, code == RuleCodes.OK, -1, 1, 1, Arr("B518_E01_CHOSEN"), Arr("B518_E01_CHOSEN"), ShT30, ShT30, true);
        }
        // GOF101 已有 stomp（运行时当前词）：row0 命中限时 +2 攻；row1 排除 → 空
        {
            ResetMine(); var ctx = Ctx(SeedBase + 107);
            var chosen = PlaceReady(ctx, 0, 0, FakeUnit("B518_G101_STOMP_RT", 2, 4, 1, KwInfantry));
            var by = PlaceReady(ctx, 0, 1, FakeUnit("B518_G101_BYSTANDER", 3, 6, 2, KwVehicle));
            if (!Ready(R, "b518.v7.gof101.hasStomp", chosen, by)) return;
            chosen.AddKeyword("stomp", 1);
            int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex;
            int code = PlayTacticFromHand(ctx, Get(pool, "GOF101"), 0);
            CheckRows(R, "b518.v7.gof101.natural.runtimeStomp.row0Hit.row1Excluded", ctx, "GOF101", ev0, ri0, code == RuleCodes.OK, -1, 1, 0, Arr("B518_G101_STOMP_RT"), Arr(), ShHM1240, ShHM1240X, true);
        }
        // GOF101 尚无 stomp：row0 空；row1 命中获得永久 stomp
        {
            ResetMine(); var ctx = Ctx(SeedBase + 108);
            var chosen = PlaceReady(ctx, 0, 0, FakeUnit("B518_G101_PLAIN", 2, 4, 1, KwInfantry));
            var by = PlaceReady(ctx, 0, 1, FakeUnit("B518_G101_BYSTANDER2", 3, 6, 2, KwVehicle));
            if (!Ready(R, "b518.v7.gof101.noStomp", chosen, by)) return;
            int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex;
            int code = PlayTacticFromHand(ctx, Get(pool, "GOF101"), 0);
            CheckRows(R, "b518.v7.gof101.natural.noStomp.row0Empty.row1GetsPermanent", ctx, "GOF101", ev0, ri0, code == RuleCodes.OK, -1, 0, 1, Arr(), Arr("B518_G101_PLAIN"), ShHM1240, ShHM1240X, true);
        }
        // GOF101 chosen = 己方督军（无 stomp）：row0 空；row1 includeHero=1 收督军
        {
            ResetMine(); var ctx = Ctx(SeedBase + 109);
            var hero0 = ctx.Players[0].Warlord; var ally = PlaceReady(ctx, 0, 0, FakeUnit("B518_G101_ALLY", 2, 4, 1, KwInfantry));
            if (!Ready(R, "b518.v7.gof101.hero", hero0, ally)) return;
            string allyBefore = Stat(ally);
            int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex;
            int code = PlayTacticFromHand(ctx, Get(pool, "GOF101"), 4);
            CheckRows(R, "b518.v7.gof101.natural.heroChosen.row1IncludeHero", ctx, "GOF101", ev0, ri0, code == RuleCodes.OK, -1, 0, 1, Arr(), Arr("B518_HERO0"), ShHM1240, ShHM1240X, true);
            R.Ok(hero0.Has("stomp") && hero0.KwValue("stomp") == 1 && Stat(ally) == allyBefore, "b518.v7.gof101.natural.heroChosen.gainedStomp.allyUntouched", "hero kw=" + hero0.KwValue("stomp") + " ally=" + Stat(ally));
        }
        // GOF101 direct 己方督军已有 stomp：row0 命中（限时近战+2）；row1 排除
        {
            ResetMine(); var ctx = Ctx(SeedBase + 110);
            var hero0 = ctx.Players[0].Warlord; if (!Ready(R, "b518.v7.gof101.heroStomp", hero0)) return;
            hero0.AddKeyword("stomp", 1);
            int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; int fired;
            bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "GOF101"), hero0, out fired);
            CheckRows(R, "b518.v7.gof101.direct.heroWithStomp.row0Hit", ctx, "GOF101", ev0, ri0, claimed, fired, 1, 0, Arr("B518_HERO0"), Arr(), ShHM1240, ShHM1240X, true);
        }
        // TAU74 chosen = friendly Infantry：row0 ta30 + row1 ta90 INF5 都命中
        {
            ResetMine(); var ctx = Ctx(SeedBase + 111);
            var chosen = PlaceReady(ctx, 0, 2, FakeUnit("B518_T74_CHOSEN_INF", 2, 4, 1, KwInfantry));
            var allyVeh = PlaceReady(ctx, 0, 0, FakeUnit("B518_T74_ALLY_VEH", 3, 6, 2, KwVehicle));
            var allyBeast = PlaceReady(ctx, 0, 1, FakeUnit("B518_T74_ALLY_BEAST", 3, 5, 0, KwBeast));
            var enemy = PlaceReady(ctx, 1, 0, FakeUnit("B518_T74_ENEMY_INF", 2, 4, 1, KwInfantry));
            if (!Ready(R, "b518.v7.tau74.infantry", chosen, allyVeh, allyBeast, enemy)) return;
            int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex;
            int code = PlayTacticFromHand(ctx, Get(pool, "TAU74"), 2);
            CheckRows(R, "b518.v7.tau74.natural.friendlyInfantry.bothRows", ctx, "TAU74", ev0, ri0, code == RuleCodes.OK, -1, 1, 1, Arr("B518_T74_CHOSEN_INF"), Arr("B518_T74_CHOSEN_INF"), ShT30, ShIM5, true);
        }
        // TAU74 chosen = friendly Vehicle：row0 ta30 命中；row1 仅 Infantry → 空
        {
            ResetMine(); var ctx = Ctx(SeedBase + 112);
            var chosen = PlaceReady(ctx, 0, 1, FakeUnit("B518_T74_CHOSEN_VEH", 3, 6, 2, KwVehicle));
            var allyInf = PlaceReady(ctx, 0, 0, FakeUnit("B518_T74_ALLY_INF", 2, 4, 1, KwInfantry));
            if (!Ready(R, "b518.v7.tau74.vehicle", chosen, allyInf)) return;
            int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex;
            int code = PlayTacticFromHand(ctx, Get(pool, "TAU74"), 1);
            CheckRows(R, "b518.v7.tau74.natural.vehicleChosen.row1Empty", ctx, "TAU74", ev0, ri0, code == RuleCodes.OK, -1, 1, 0, Arr("B518_T74_CHOSEN_VEH"), Arr(), ShT30, ShIM5, true);
        }
        // TAU74 chosen = friendly Beast：同上非步兵
        {
            ResetMine(); var ctx = Ctx(SeedBase + 113);
            var chosen = PlaceReady(ctx, 0, 1, FakeUnit("B518_T74_CHOSEN_BEAST", 3, 5, 2, KwBeast));
            if (!Ready(R, "b518.v7.tau74.beast", chosen)) return;
            int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex;
            int code = PlayTacticFromHand(ctx, Get(pool, "TAU74"), 1);
            CheckRows(R, "b518.v7.tau74.natural.beastChosen.row1Empty", ctx, "TAU74", ev0, ri0, code == RuleCodes.OK, -1, 1, 0, Arr("B518_T74_CHOSEN_BEAST"), Arr(), ShT30, ShIM5, true);
        }
    }

    // ==================================================================================================
    //  V7 · EDGE（直接执行入口）
    // ==================================================================================================
    static void V7Edge(OwnerAssertReporter R, List<CardDef> pool)
    {
        // TAU43 ta30 chosen 残骸：两行都列 [残骸]；addTrait 拒 bt3、限时 armour-only AddStats 残骸拒 → 0 生效
        {
            ResetMine(); var ctx = Ctx(SeedBase + 131);
            var rem = PlaceReady(ctx, 0, 2, FakeUnit("B518_TAU43_REMNANT", 3, 5, 1, KwInfantry));
            if (!Ready(R, "b518.v7.tau43.remnant", rem)) return;
            rem.IsRemnant = true; string before = Stat(rem);
            int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; int fired;
            bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "TAU43"), rem, out fired);
            CheckRows(R, "b518.v7.tau43.direct.remnant.listedBothRowsNotApplied", ctx, "TAU43", ev0, ri0, claimed, fired, 0, 0, Arr("B518_TAU43_REMNANT"), Arr("B518_TAU43_REMNANT"), ShT30, ShT30, false);
            R.Ok(Stat(rem) == before && rem.TempBuffs.Count == 0, "b518.v7.tau43.direct.remnant.stateUnchanged", before + " -> " + Stat(rem));
        }
        // TAU43 ta30 chosen 已死
        {
            ResetMine(); var ctx = Ctx(SeedBase + 132);
            var dead = PlaceReady(ctx, 0, 2, FakeUnit("B518_TAU43_DEAD", 3, 5, 1, KwInfantry));
            if (!Ready(R, "b518.v7.tau43.dead", dead)) return;
            dead.Health = 0; string before = Stat(dead);
            int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; int fired;
            bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "TAU43"), dead, out fired);
            CheckRows(R, "b518.v7.tau43.direct.dead.listedBothRowsNotApplied", ctx, "TAU43", ev0, ri0, claimed, fired, 0, 0, Arr("B518_TAU43_DEAD"), Arr("B518_TAU43_DEAD"), ShT30, ShT30, false);
            R.Ok(Stat(dead) == before && dead.TempBuffs.Count == 0, "b518.v7.tau43.direct.dead.stateUnchanged", before + " -> " + Stat(dead));
        }
        // TAU43 ta30 chosen=null
        {
            ResetMine(); var ctx = Ctx(SeedBase + 133);
            var by = PlaceReady(ctx, 0, 6, FakeUnit("B518_TAU43_NULL_BYSTANDER", 2, 4, 1, KwInfantry));
            var hero0 = ctx.Players[0].Warlord;
            if (!Ready(R, "b518.v7.tau43.null", by, hero0)) return;
            int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; int fired;
            bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "TAU43"), null, out fired);
            CheckRows(R, "b518.v7.tau43.direct.chosenNull.bothEmpty", ctx, "TAU43", ev0, ri0, claimed, fired, 0, 0, Arr(), Arr(), ShT30, ShT30, true);
        }
        // GOF101 direct chosen = 敌方带 stomp：ta90 friendlyUnits=1 → 两行都空
        {
            ResetMine(); var ctx = Ctx(SeedBase + 134);
            var enemy = PlaceReady(ctx, 1, 0, FakeUnit("B518_G101_ENEMY_STOMP", 2, 4, 1, KwInfantry));
            if (!Ready(R, "b518.v7.gof101.enemyStomp", enemy)) return;
            enemy.AddKeyword("stomp", 1); string before = Stat(enemy);
            int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; int fired;
            bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "GOF101"), enemy, out fired);
            CheckRows(R, "b518.v7.gof101.direct.enemyStomp.bothEmpty", ctx, "GOF101", ev0, ri0, claimed, fired, 0, 0, Arr(), Arr(), ShHM1240, ShHM1240X, true);
            R.Ok(Stat(enemy) == before && enemy.TempBuffs.Count == 0, "b518.v7.gof101.direct.enemyStomp.stateUnchanged", before + " -> " + Stat(enemy));
        }
        // GOF101 direct chosen = 友方残骸带 stomp：includeRemnants=0 → 两行都空
        {
            ResetMine(); var ctx = Ctx(SeedBase + 135);
            var rem = PlaceReady(ctx, 0, 0, FakeUnit("B518_G101_REMNANT_STOMP", 2, 4, 1, KwInfantry));
            if (!Ready(R, "b518.v7.gof101.remnantStomp", rem)) return;
            rem.IsRemnant = true; rem.AddKeyword("stomp", 1); string before = Stat(rem);
            int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; int fired;
            bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "GOF101"), rem, out fired);
            CheckRows(R, "b518.v7.gof101.direct.remnantStomp.bothEmpty", ctx, "GOF101", ev0, ri0, claimed, fired, 0, 0, Arr(), Arr(), ShHM1240, ShHM1240X, true);
            R.Ok(Stat(rem) == before && rem.TempBuffs.Count == 0, "b518.v7.gof101.direct.remnantStomp.stateUnchanged", before + " -> " + Stat(rem));
        }
        // GOF101 direct chosen = 友方已死带 stomp：ta90 Matches 不判活 → row0 仍列 [已死] 但施加原语拒；row1 排除次 → 空
        {
            ResetMine(); var ctx = Ctx(SeedBase + 136);
            var dead = PlaceReady(ctx, 0, 0, FakeUnit("B518_G101_DEAD_STOMP", 2, 4, 1, KwInfantry));
            if (!Ready(R, "b518.v7.gof101.deadStomp", dead)) return;
            dead.Health = 0; dead.AddKeyword("stomp", 1); string before = Stat(dead);
            int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; int fired;
            bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "GOF101"), dead, out fired);
            CheckRows(R, "b518.v7.gof101.direct.deadStomp.row0ListsDeadRejectsApply", ctx, "GOF101", ev0, ri0, claimed, fired, 0, 0, Arr("B518_G101_DEAD_STOMP"), Arr(), ShHM1240, ShHM1240X, false);
            R.Ok(Stat(dead) == before && dead.TempBuffs.Count == 0 && !dead.IsAlive, "b518.v7.gof101.direct.deadStomp.stateUnchanged", before + " -> " + Stat(dead));
        }
        // GOF101 direct chosen = 友方已死无 stomp：row0 空（无 stomp）；row1 exclude 条件对「尚无 stomp」的已死单位仍过 Matches → 列 [已死] 但施加拒
        {
            ResetMine(); var ctx = Ctx(SeedBase + 137);
            var dead = PlaceReady(ctx, 0, 0, FakeUnit("B518_G101_DEAD_PLAIN", 2, 4, 1, KwInfantry));
            if (!Ready(R, "b518.v7.gof101.deadPlain", dead)) return;
            dead.Health = 0; string before = Stat(dead);
            int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; int fired;
            bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "GOF101"), dead, out fired);
            CheckRows(R, "b518.v7.gof101.direct.deadPlain.row1ListsDeadRejectsApply", ctx, "GOF101", ev0, ri0, claimed, fired, 0, 0, Arr(), Arr("B518_G101_DEAD_PLAIN"), ShHM1240, ShHM1240X, false);
            R.Ok(Stat(dead) == before && !dead.Has("stomp") && !dead.IsAlive, "b518.v7.gof101.direct.deadPlain.stateUnchanged", before + " -> " + Stat(dead));
        }
        // TAU74 direct chosen = 友方残骸步兵：row0 ta30 仍列 [残骸]（施加拒）；row1 ta90 includeRemnants=0 → 空
        {
            ResetMine(); var ctx = Ctx(SeedBase + 138);
            var rem = PlaceReady(ctx, 0, 1, FakeUnit("B518_T74_REMNANT", 2, 4, 1, KwInfantry));
            if (!Ready(R, "b518.v7.tau74.remnant", rem)) return;
            rem.IsRemnant = true; string before = Stat(rem);
            int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; int fired;
            bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "TAU74"), rem, out fired);
            CheckRows(R, "b518.v7.tau74.direct.remnant.row0Lists.row1Empty", ctx, "TAU74", ev0, ri0, claimed, fired, 0, 0, Arr("B518_T74_REMNANT"), Arr(), ShT30, ShIM5, false);
            R.Ok(Stat(rem) == before && rem.TempBuffs.Count == 0 && rem.TraitEffects.Count == 0, "b518.v7.tau74.direct.remnant.stateUnchanged", before + " -> " + Stat(rem));
        }
        // TAU74 direct chosen = 友方已死步兵：row0 列 [已死]；row1 ta90 Matches 不判活仍收（friendly/minion/kw5 全符）→ 列 [已死]；两行施加原语都拒
        {
            ResetMine(); var ctx = Ctx(SeedBase + 139);
            var dead = PlaceReady(ctx, 0, 1, FakeUnit("B518_T74_DEAD_INF", 2, 4, 1, KwInfantry));
            if (!Ready(R, "b518.v7.tau74.dead", dead)) return;
            dead.Health = 0; string before = Stat(dead);
            int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; int fired;
            bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "TAU74"), dead, out fired);
            CheckRows(R, "b518.v7.tau74.direct.dead.listedBothRowsNotApplied", ctx, "TAU74", ev0, ri0, claimed, fired, 0, 0, Arr("B518_T74_DEAD_INF"), Arr("B518_T74_DEAD_INF"), ShT30, ShIM5, false);
            R.Ok(Stat(dead) == before && dead.TempBuffs.Count == 0 && dead.TraitEffects.Count == 0 && !dead.IsAlive, "b518.v7.tau74.direct.dead.stateUnchanged", before + " -> " + Stat(dead));
        }
        // TAU74 direct chosen=null：两行空表；旁观友军步兵/督军不自动点选
        {
            ResetMine(); var ctx = Ctx(SeedBase + 140);
            var ally = PlaceReady(ctx, 0, 2, FakeUnit("B518_T74_NULL_BYSTANDER", 2, 4, 1, KwInfantry));
            var hero0 = ctx.Players[0].Warlord;
            if (!Ready(R, "b518.v7.tau74.null", ally, hero0)) return;
            int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; int fired;
            bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "TAU74"), null, out fired);
            CheckRows(R, "b518.v7.tau74.direct.chosenNull.bothEmpty", ctx, "TAU74", ev0, ri0, claimed, fired, 0, 0, Arr(), Arr(), ShT30, ShIM5, true);
        }
        // TAU74 direct chosen = 敌方步兵：row0 ta30 不筛施加限时近战+3（fired1）；row1 ta90 friendly gate 拒 → 空
        {
            ResetMine(); var ctx = Ctx(SeedBase + 141);
            var enemy = PlaceReady(ctx, 1, 0, FakeUnit("B518_T74_ENEMY_INF", 2, 4, 1, KwInfantry));
            if (!Ready(R, "b518.v7.tau74.enemyInf", enemy)) return;
            int atk0 = enemy.Attack;
            int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; int fired;
            bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "TAU74"), enemy, out fired);
            CheckRows(R, "b518.v7.tau74.direct.enemyInfantry.row0Applies.row1FriendlyGateRejects", ctx, "TAU74", ev0, ri0, claimed, fired, 1, 0, Arr("B518_T74_ENEMY_INF"), Arr(), ShT30, ShIM5, true);
            R.Ok(enemy.Attack == atk0 + 3 && !enemy.Has("flank") && enemy.TempBuffs.Count == 1, "b518.v7.tau74.direct.enemyInfantry.actuallyTimedMelee+3.noFlank", "atk " + atk0 + "→" + enemy.Attack + " " + Stat(enemy));
        }
        // TAU74 direct chosen = 己方督军：row0 ta30 施加限时近战+3；row1 ta90 includeHero=0 → 空
        {
            ResetMine(); var ctx = Ctx(SeedBase + 142);
            var hero0 = ctx.Players[0].Warlord; if (!Ready(R, "b518.v7.tau74.hero", hero0)) return;
            int atk0 = hero0.Attack;
            int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; int fired;
            bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "TAU74"), hero0, out fired);
            CheckRows(R, "b518.v7.tau74.direct.heroChosen.row0Applies.row1MinionsOnlyRejects", ctx, "TAU74", ev0, ri0, claimed, fired, 1, 0, Arr("B518_HERO0"), Arr(), ShT30, ShIM5, true);
            R.Ok(hero0.Attack == atk0 + 3 && !hero0.Has("flank") && hero0.TempBuffs.Count == 1, "b518.v7.tau74.direct.heroChosen.actuallyTimedMelee+3.noFlank", "atk " + atk0 + "→" + hero0.Attack + " " + Stat(hero0));
        }
    }

    // ==================================================================================================
    //  GAP — 真行为路径 Indeterminate / 整卡回落（零计数、零半施加、日志逐字）
    // ==================================================================================================
    static void CheckGap(OwnerAssertReporter R, string tag, BattleContext ctx, int ev0, int ri0, bool claimed, int reportedFired, int fired, string wantLine, string mustNotContain1, string mustNotContain2)
    {
        R.Ok(!claimed && fired == 0 && reportedFired == 0 && ZeroCounts(), tag + ".wholeCardFalse.zeroCounts", "claimed=" + claimed + " fired=" + fired + " reported=" + reportedFired + " " + Counters());
        R.Ok(ctx.RandomNumbersIndex == ri0, tag + ".rngCursorUnchanged", "rng " + ri0 + "→" + ctx.RandomNumbersIndex);
        int iGap = LogIdx(ctx, ev0, "目标解算判不了");
        string got = iGap >= 0 && iGap < ctx.Events.Count ? ctx.Events[iGap] : "";
        R.Ok(iGap >= 0 && got == wantLine, tag + ".gapLog.verbatimSameAsOld", "got=[" + got + "] want=[" + wantLine + "]");
        bool only = AtomLogCount(ctx, ev0) == 1 && iGap == LogIdx(ctx, ev0, "原子引擎[") && LogIdx(ctx, ev0, "组合步骤") < 0 && LogIdx(ctx, ev0, "tactic：按 truth logic") < 0;
        R.Ok(only, tag + ".onlyOneGapLine.noRowLog.noSummary.noHalfApply", "atoms=" + AtomLogCount(ctx, ev0) + " " + Tail(ctx, ev0));
        R.Ok(got.IndexOf(mustNotContain1, StringComparison.Ordinal) < 0 && got.IndexOf(mustNotContain2, StringComparison.Ordinal) < 0, tag + ".logUsesOriginalGapNotInternalCode", "got=[" + got + "] forbids=[" + mustNotContain1 + "," + mustNotContain2 + "]");
    }

    static void GapSection(OwnerAssertReporter R, List<CardDef> pool)
    {
        // G1 TAU73 ta10 遇合成未知卡种（relic，非卡池可达）→ 契约 Indeterminate → 旧固定 gap；排在前面的合法步兵也不半施加
        {
            ResetMine(); var ctx = Ctx(SeedBase + 201);
            var relic = PlaceReady(ctx, 0, 2, Relic("B518_TAU73_RELIC"));
            var inf = PlaceReady(ctx, 0, 0, FakeUnit("B518_TAU73_VALID_INF", 2, 3, 1, KwInfantry));
            if (!Ready(R, "b518.gap.tau73.relic", relic, inf)) return;
            string sR = Stat(relic), sI = Stat(inf);
            int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; int fired;
            bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "TAU73"), null, out fired);
            string want = "原子引擎[AddStats]·TAU73·step0：目标解算判不了（" + GapTa10Null + "）⇒ 整卡不认领、回落旧路（⛔ 不半执行）";
            CheckGap(R, "b518.gap.v6.tau73.ta10.indeterminate", ctx, ev0, ri0, claimed, fired, fired, want, "criteria_indeterminate", "resolver status=");
            R.Ok(Stat(relic) == sR && Stat(inf) == sI && !inf.Has("stealth") && inf.Attack == 2, "b518.gap.v6.tau73.ta10.zeroHalfApply.validInfantryUntouched", "relic=" + Stat(relic) + " inf=" + Stat(inf) + " +" + (inf.Attack - 2));
        }
        // G2 DA50 ta10 遇合成未知卡种 → 同上
        {
            ResetMine(); var ctx = Ctx(SeedBase + 202);
            var relic = PlaceReady(ctx, 0, 2, Relic("B518_DA50_RELIC"));
            var inf = PlaceReady(ctx, 0, 0, FakeUnit("B518_DA50_VALID_INF", 2, 3, 1, KwInfantry));
            var hero0 = ctx.Players[0].Warlord;
            if (!Ready(R, "b518.gap.da50.relic", relic, inf, hero0)) return;
            string sR = Stat(relic), sI = Stat(inf), sH = Stat(hero0); int hAtk = hero0.Attack, iAtk = inf.Attack;
            int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; int fired;
            bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "DA50"), null, out fired);
            string want = "原子引擎[AddStats]·DA50·step0：目标解算判不了（" + GapTa10Null + "）⇒ 整卡不认领、回落旧路（⛔ 不半执行）";
            CheckGap(R, "b518.gap.v7.da50.ta10.indeterminate", ctx, ev0, ri0, claimed, fired, fired, want, "criteria_indeterminate", "resolver status=");
            R.Ok(Stat(relic) == sR && Stat(inf) == sI && Stat(hero0) == sH && hero0.Attack == hAtk && inf.Attack == iAtk && !hero0.Has("blast") && !inf.Has("blast"), "b518.gap.v7.da50.ta10.zeroHalfApply.validInfantryAndHeroUntouched", "relic=" + Stat(relic) + " inf=" + Stat(inf) + " hero=" + Stat(hero0));
        }
        // G3 v6 AM50 chosen=relic：row0 ta30 已解出 [relic]，row1 ta90 Matches 卡种判不了 → 整卡脱底零半施加（row0 未执行）
        {
            ResetMine(); var ctx = Ctx(SeedBase + 203);
            var relic = PlaceReady(ctx, 0, 2, Relic("B518_AM50_RELIC"));
            if (!Ready(R, "b518.gap.am50.relic", relic)) return;
            string sR = Stat(relic);
            int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; int fired;
            bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "AM50"), relic, out fired);
            string want = "原子引擎[AddStats]·AM50·step1：目标解算判不了（" + GapUnknownKind + "）⇒ 整卡不认领、回落旧路（⛔ 不半执行）";
            CheckGap(R, "b518.gap.v6.am50.ta90.unknownKind.dotnetDetail", ctx, ev0, ri0, claimed, fired, fired, want, "criteria_indeterminate", "resolver status=");
            R.Ok(Stat(relic) == sR && !relic.Has("blast") && relic.TempBuffs.Count == 0, "b518.gap.v6.am50.ta90.row0ResolvedButNeverApplied", "relic=" + Stat(relic));
        }
        // G4 v7 TAU74 chosen=relic：row0 ta30 [relic] 已解，row1 ta90 keyword5 卡种判不了 → 整卡脱底
        {
            ResetMine(); var ctx = Ctx(SeedBase + 204);
            var relic = PlaceReady(ctx, 0, 2, Relic("B518_TAU74_RELIC"));
            if (!Ready(R, "b518.gap.tau74.relic", relic)) return;
            string sR = Stat(relic);
            int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; int fired;
            bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "TAU74"), relic, out fired);
            string want = "原子引擎[AddTrait]·TAU74·step1：目标解算判不了（" + GapUnknownKind + "）⇒ 整卡不认领、回落旧路（⛔ 不半执行）";
            CheckGap(R, "b518.gap.v7.tau74.ta90.unknownKind.detailPassThrough", ctx, ev0, ri0, claimed, fired, fired, want, "criteria_indeterminate", "resolver status=");
            R.Ok(Stat(relic) == sR && !relic.Has("flank") && relic.TempBuffs.Count == 0, "b518.gap.v7.tau74.ta90.row0ResolvedButNeverApplied", "relic=" + Stat(relic));
        }
        // G5 v7 GOF101 chosen=relic：step0 ta90 trait1240 卡种判不了 → 第一步即脱底
        {
            ResetMine(); var ctx = Ctx(SeedBase + 205);
            var relic = PlaceReady(ctx, 0, 0, Relic("B518_G101_RELIC"));
            var by = PlaceReady(ctx, 0, 1, FakeUnit("B518_G101_VALID_BYSTANDER", 2, 4, 1, KwInfantry));
            if (!Ready(R, "b518.gap.gof101.relic", relic, by)) return;
            string sR = Stat(relic), sB = Stat(by);
            int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; int fired;
            bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "GOF101"), relic, out fired);
            string want = "原子引擎[AddStats]·GOF101·step0：目标解算判不了（" + GapUnknownKind + "）⇒ 整卡不认领、回落旧路（⛔ 不半执行）";
            CheckGap(R, "b518.gap.v7.gof101.ta90.step0.unknownKind", ctx, ev0, ri0, claimed, fired, fired, want, "criteria_indeterminate", "resolver status=");
            R.Ok(Stat(relic) == sR && Stat(by) == sB, "b518.gap.v7.gof101.ta90.zeroHalfApply.bystanderUntouched", "relic=" + Stat(relic) + " by=" + Stat(by));
        }
        // G6 v6 AM50 chosen=未落盘友方载具：row0 ta30 [chosen] 已解，row1 ta90 Matches side=-1 ⇒ Indeterminate → 整卡脱底
        {
            ResetMine(); var ctx = Ctx(SeedBase + 206);
            var un = new UnitState(ctx.NewInstance(FakeUnit("B518_AM50_UNPLACED_VEH", 3, 5, 1, KwVehicle)), false) { Exhausted = false }; un.SetOwnerSeat(0);
            var by = PlaceReady(ctx, 0, 6, FakeUnit("B518_AM50_BYSTANDER", 2, 3, 1, KwInfantry));
            if (!Ready(R, "b518.gap.am50.unplaced", by)) return;
            int uAtk = un.Attack; string sU = Stat(un), sB = Stat(by);
            int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; int fired;
            bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "AM50"), un, out fired);
            string want = "原子引擎[AddStats]·AM50·step1：目标解算判不了（" + GapUnplaced + "）⇒ 整卡不认领、回落旧路（⛔ 不半执行）";
            CheckGap(R, "b518.gap.v6.am50.ta90.unplacedChosen", ctx, ev0, ri0, claimed, fired, fired, want, "criteria_indeterminate", "resolver status=");
            R.Ok(Stat(un) == sU && un.Attack == uAtk && !un.Has("blast") && Stat(by) == sB, "b518.gap.v6.am50.ta90.unplacedAndBystanderUntouched", "un=" + Stat(un) + " by=" + Stat(by));
        }
        // G7 v7 GOF101 chosen=未落盘友方带 stomp：step0 ta90 Matches side=-1 ⇒ Indeterminate → 整卡脱底
        {
            ResetMine(); var ctx = Ctx(SeedBase + 207);
            var un = new UnitState(ctx.NewInstance(FakeUnit("B518_G101_UNPLACED_STOMP", 2, 4, 1, KwInfantry)), false) { Exhausted = false }; un.SetOwnerSeat(0); un.AddKeyword("stomp", 1);
            var ally = PlaceReady(ctx, 0, 0, FakeUnit("B518_G101_ALLY2", 2, 4, 1, KwInfantry));
            if (!Ready(R, "b518.gap.gof101.unplaced", ally)) return;
            int uAtk = un.Attack; string sU = Stat(un), sA = Stat(ally);
            int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; int fired;
            bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "GOF101"), un, out fired);
            string want = "原子引擎[AddStats]·GOF101·step0：目标解算判不了（" + GapUnplaced + "）⇒ 整卡不认领、回落旧路（⛔ 不半执行）";
            CheckGap(R, "b518.gap.v7.gof101.ta90.unplacedChosen", ctx, ev0, ri0, claimed, fired, fired, want, "criteria_indeterminate", "resolver status=");
            R.Ok(Stat(un) == sU && un.Attack == uAtk && un.TempBuffs.Count == 0 && Stat(ally) == sA && ally.TempBuffs.Count == 0, "b518.gap.v7.gof101.ta90.unplacedAndAllyUntouched", "un=" + Stat(un) + " ally=" + Stat(ally));
        }
    }

    // ==================================================================================================
    //  WIRE — 反射直调私有 v6/v7 解析器（合成 StructuredAtomStep；⛔ 非生产可达，仅证明生产体已切契约 + 退化域对照）
    // ==================================================================================================
    static Type StepType() { return typeof(RuleCore).GetNestedType("StructuredAtomStep", BindingFlags.NonPublic); }
    static Type Wave3PlanType() { return typeof(RuleCore).GetNestedType("StructuredDamageHealWave3Plan", BindingFlags.NonPublic); }

    static object NewStep(Type stType, string shape, CardAbilitiesTruth.LogicDto logic, object wave3)
    {
        object st = Activator.CreateInstance(stType, true);
        stType.GetField("TargetShape", BindingFlags.Public | BindingFlags.Instance).SetValue(st, shape);
        stType.GetField("Logic", BindingFlags.Public | BindingFlags.Instance).SetValue(st, logic);
        stType.GetField("Wave3", BindingFlags.Public | BindingFlags.Instance).SetValue(st, wave3);
        return st;
    }

    static List<UnitState> WireCall(string method, BattleContext ctx, int owner, UnitState chosen, object st, out string gap)
    {
        gap = null;
        MethodInfo mi = typeof(RuleCore).GetMethod(method, BindingFlags.NonPublic | BindingFlags.Static);
        if (mi == null) { gap = "WIRE_MISSING_METHOD:" + method; return null; }
        object[] args = { ctx, owner, chosen, st, null };
        object ret = mi.Invoke(null, args);
        gap = args[4] as string;
        return ret as List<UnitState>;
    }

    static string Names(List<UnitState> xs)
    {
        if (xs == null) return "null";
        var sb = new StringBuilder();
        for (int i = 0; i < xs.Count; i++) { if (i > 0) sb.Append('>'); sb.Append(xs[i] == null ? "null" : xs[i].Name); }
        return "[" + sb + "](" + xs.Count + ")";
    }

    static void WireSection(OwnerAssertReporter R, List<CardDef> pool)
    {
        Type stT = StepType(); Type w3T = Wave3PlanType();
        R.Ok(stT != null && w3T != null && typeof(RuleCore).GetMethod("AtomBuffOnlyResolveTargets", BindingFlags.NonPublic | BindingFlags.Static) != null && typeof(RuleCore).GetMethod("AtomTimedBuffOnlyResolveTargets", BindingFlags.NonPublic | BindingFlags.Static) != null,
            "b518.wire.host.reflectionAnchorsFound", "step=" + (stT != null) + " wave3=" + (w3T != null));
        if (stT == null || w3T == null) return;
        const string V6M = "AtomBuffOnlyResolveTargets", V7M = "AtomTimedBuffOnlyResolveTargets";
        var truthTau73 = CardAbilitiesTruth.Find("TAU73").abilities[0].logic[0];
        var truthDa50 = CardAbilitiesTruth.Find("DA50").abilities[0].logic[0];

        // ★ W1/W2 判别：ta30 + Logic=null。旧手写版不读 Logic 直接 [chosen]；新适配交契约 → criteria_row_missing → null + gap「criteria 映射为空」。
        for (int k = 0; k < 2; k++)
        {
            ResetMine(); var ctx = Ctx(SeedBase + 301 + k); string v = k == 0 ? "v6" : "v7"; string m = k == 0 ? V6M : V7M;
            var chosen = PlaceReady(ctx, 0, 2, FakeUnit("B518_WIRE_" + v.ToUpperInvariant() + "_T30", 2, 4, 1, KwInfantry));
            if (!Ready(R, "b518.wire." + v + ".ta30.missingLogic", chosen)) continue;
            int ri = ctx.RandomNumbersIndex; string gap;
            var got = WireCall(m, ctx, 0, chosen, NewStep(stT, ShT30, null, null), out gap);
            R.Ok(got == null && gap == GapCriteriaEmpty && ctx.RandomNumbersIndex == ri && ZeroCounts(), "b518.wire." + v + ".DISCRIMINATOR.ta30.nullLogic.nowContractRejects.legacyWouldReturnChosen", "got=" + Names(got) + " gap=[" + gap + "] rng=" + ri + "→" + ctx.RandomNumbersIndex + " (old handwritten ta30 ignores Logic and returns [chosen])");
        }
        // ★ W3/W4 判别：ta10 + 真 truth Logic + 非 null 但畸形（Row=null）的 Wave3 视图。旧走 Wave3 → Row==null ⇒ null+固定 gap；新仅保留「Wave3==null」旧 guard，本体交契约 → 真目标表。
        for (int k = 0; k < 2; k++)
        {
            ResetMine(); var ctx = Ctx(SeedBase + 303 + k); string v = k == 0 ? "v6" : "v7"; string m = k == 0 ? V6M : V7M;
            string shape = k == 0 ? ShInf10 : ShHM10; var logic = k == 0 ? truthTau73 : truthDa50;
            var inf = PlaceReady(ctx, 0, 2, FakeUnit("B518_WIRE_" + v.ToUpperInvariant() + "_T10_INF", 2, 4, 1, KwInfantry));
            var hero0 = ctx.Players[0].Warlord;
            if (!Ready(R, "b518.wire." + v + ".ta10.malformedWave3", inf, hero0)) continue;
            object malformed = Activator.CreateInstance(w3T, true); // Row/Logic 全 null 的私有无参实例：旧 Wave3 入口即 null
            int ri = ctx.RandomNumbersIndex; string gap;
            var got = WireCall(m, ctx, 0, null, NewStep(stT, shape, logic, malformed), out gap);
            bool ok = k == 0
                ? (got != null && got.Count == 1 && ReferenceEquals(got[0], inf))
                : (got != null && got.Count == 2 && ReferenceEquals(got[0], hero0) && ReferenceEquals(got[1], inf));
            R.Ok(ok && gap == null && ctx.RandomNumbersIndex == ri && ZeroCounts(), "b518.wire." + v + ".DISCRIMINATOR.ta10.malformedWave3.nowContractResolvesFromTruth.legacyWouldFailOnWave3RowNull", "got=" + Names(got) + " gap=[" + gap + "] rng=" + ri + "→" + ctx.RandomNumbersIndex + " (old path read st.Wave3.Row/Logic and returned null+fixed gap)");
        }
        // ★ W5/W6 判别：ta90 + 非 canon selectMethod=5/maxTargets=1 的合成 truth 行。旧手写 Matches 不看 method/maxTargets → [chosen]；新契约形状闸 target_select_method_unsupported:5 → null+Error 出声。
        for (int k = 0; k < 2; k++)
        {
            ResetMine(); var ctx = Ctx(SeedBase + 305 + k); string v = k == 0 ? "v6" : "v7"; string m = k == 0 ? V6M : V7M;
            int kw = k == 0 ? KwVehicle : KwInfantry;
            var chosen = PlaceReady(ctx, 0, 1, FakeUnit("B518_WIRE_" + v.ToUpperInvariant() + "_T90", 3, 5, 1, kw));
            if (!Ready(R, "b518.wire." + v + ".ta90.nonCanonSelectMethod", chosen)) continue;
            var dto = new CardAbilitiesTruth.LogicDto { chosenAbility = 30, targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 90, friendlyUnits = 1, enemyUnits = 0, includeMinions = 1, keywordFilter = kw, targetSelectMethod = 5, maxTargets = 1 } };
            int ri = ctx.RandomNumbersIndex; string gap;
            var got = WireCall(m, ctx, 0, chosen, NewStep(stT, k == 0 ? ShVeh : ShIM5, dto, null), out gap);
            R.Ok(got == null && gap == "target_select_method_unsupported:5" && ctx.RandomNumbersIndex == ri && ZeroCounts(), "b518.wire." + v + ".DISCRIMINATOR.ta90.nonCanonMethod5.nowContractShapeGateRejects.legacyMatchesIgnoredMethod", "got=" + Names(got) + " gap=[" + gap + "] rng=" + ri + "→" + ctx.RandomNumbersIndex + " (old handwritten ta90 called Matches directly and ignored method/maxTargets)");
        }
        // W7/W8 等价：ta90 + Logic 非 null 但 targetCriteria=null。旧 Env→null ⇒ gap「criteria 映射为空」；新契约 criteria_row_missing ⇒ 适配器映射回同一文案（旧新同值，基线亦绿）。
        for (int k = 0; k < 2; k++)
        {
            ResetMine(); var ctx = Ctx(SeedBase + 307 + k); string v = k == 0 ? "v6" : "v7"; string m = k == 0 ? V6M : V7M;
            int kw = k == 0 ? KwVehicle : KwInfantry;
            var chosen = PlaceReady(ctx, 0, 1, FakeUnit("B518_WIRE_" + v.ToUpperInvariant() + "_T90_NULLTC", 3, 5, 1, kw));
            if (!Ready(R, "b518.wire." + v + ".ta90.missingCriteria", chosen)) continue;
            var dto = new CardAbilitiesTruth.LogicDto { chosenAbility = 30, targetCriteria = null };
            int ri = ctx.RandomNumbersIndex; string gap;
            var got = WireCall(m, ctx, 0, chosen, NewStep(stT, k == 0 ? ShVeh : ShIM5, dto, null), out gap);
            R.Ok(got == null && gap == GapCriteriaEmpty && ctx.RandomNumbersIndex == ri && ZeroCounts(), "b518.wire." + v + ".ta90.missingCriteria.gapVerbatimSameOld", "got=" + Names(got) + " gap=[" + gap + "]");
        }
        // W9/W10 等价：ta10 + Wave3=null。旧 guard「ta10 缺 Wave3 只读视图」保留（该退化入口仍 null+旧 gap，不进契约、不半执行）。
        for (int k = 0; k < 2; k++)
        {
            ResetMine(); var ctx = Ctx(SeedBase + 309 + k); string v = k == 0 ? "v6" : "v7"; string m = k == 0 ? V6M : V7M;
            var inf = PlaceReady(ctx, 0, 2, FakeUnit("B518_WIRE_" + v.ToUpperInvariant() + "_T10_NOW3", 2, 4, 1, KwInfantry));
            if (!Ready(R, "b518.wire." + v + ".ta10.missingWave3", inf)) continue;
            string gap;
            var got = WireCall(m, ctx, 0, null, NewStep(stT, k == 0 ? ShInf10 : ShHM10, k == 0 ? truthTau73 : truthDa50, null), out gap);
            R.Ok(got == null && gap == GapTa10NoWave3 && ZeroCounts() && inf.Attack == 2, "b518.wire." + v + ".ta10.missingWave3.legacyGuardAndGapKept", "got=" + Names(got) + " gap=[" + gap + "]");
        }
        // W11/W12 未知 TargetShape；W13/W14 st=null：旧新同文案。
        for (int k = 0; k < 2; k++)
        {
            ResetMine(); var ctx = Ctx(SeedBase + 311 + k); string v = k == 0 ? "v6" : "v7"; string m = k == 0 ? V6M : V7M;
            var chosen = PlaceReady(ctx, 0, 2, FakeUnit("B518_WIRE_" + v.ToUpperInvariant() + "_UNK", 2, 4, 1, KwInfantry));
            if (!Ready(R, "b518.wire." + v + ".guards", chosen)) continue;
            string gap;
            var got = WireCall(m, ctx, 0, chosen, NewStep(stT, "taXX_b518_unknown", null, null), out gap);
            R.Ok(got == null && gap == "未知 TargetShape=taXX_b518_unknown", "b518.wire." + v + ".unknownShape.gapVerbatimSameOld", "got=" + Names(got) + " gap=[" + gap + "]");
            string gap2;
            var got2 = WireCall(m, ctx, 0, chosen, null, out gap2);
            R.Ok(got2 == null && gap2 == "step null", "b518.wire." + v + ".stepNull.gapVerbatimSameOld", "got=" + Names(got2) + " gap=[" + gap2 + "]");
        }
        ResetMine();
    }

    public static void Run()
    {
        var R = new OwnerAssertReporter(Tag);
        try
        {
            var pool = CardDatabase.Load();
            CardAbilitiesTruth.WarmUp();
            R.Ok(pool != null && pool.Count >= 1142, "b518.host.pool.loaded", "pool=" + (pool == null ? -1 : pool.Count));
            R.Ok(CardAbilitiesTruth.IsLoaded && CardAbilitiesTruth.Count >= 1351, "b518.host.truth.loaded", "count=" + CardAbilitiesTruth.Count);
            if (pool == null || pool.Count == 0) { R.Finish(); return; }
            R.Section("DATA", delegate { SectionData(R, pool); });
            R.Section("V6_POS", delegate { V6Pos(R, pool); });
            R.Section("V6_EDGE", delegate { V6Edge(R, pool); });
            R.Section("V7_POS", delegate { V7Pos(R, pool); });
            R.Section("V7_EDGE", delegate { V7Edge(R, pool); });
            R.Section("GAP", delegate { GapSection(R, pool); });
            R.Section("WIRE", delegate { WireSection(R, pool); });
        }
        catch (Exception e) { R.Ok(false, "b518.host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace); }
        finally { ResetMine(); }
        R.Finish();
    }
}
