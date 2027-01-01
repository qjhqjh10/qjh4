// B503_AtomPositiveStats_Assert.cs — 会话497 · 原子引擎 v10：L2 能力族参数化首个试点 `tactic_body_positive_stats`
//   普通打出的正向属性增益战术（ca30 buffOthers · buffType1 addStats 正值任意组合 · 永久/EOT/PTS · ta30/ta10）· 11 卡 / 14 行。
//
// 口径：真卡池 CardDatabase.Load + live truth；主证据 = RuleCore.PlayCard(ctx,0,handIdx,targetSlot,out landed)（真手牌→扣费→离手→正文）。
//   一套参数化执行体覆盖全部 11 卡；每卡事实表 `_atomPosStatsCanons` 只是机读 canon 快照，不是执行分支。
//   永久走既有 ScbApplyAddStats(fold=1)；限时走既有 TsbApplyAddStats + 既有 EndTurn/BeginTurn TempBuff 到期；0 RNG；不改 truth/台账/旧 lane。
//   · DATA：全池新 lane 认领集恰 11 卡 14 行；逐卡快照 Lane/Atom/行形状/四增量/到期/旧字段全 0；旧通用面仍 18 卡 25 行、v6/v7/v8/v9 面仍旧集合；旧谓词全 false；隐藏卡 runtime unitConditions 登记。
//   · POS ：逐卡标准盘面自然出牌：属性 before→after、计时（EOT 施放者回合末撤 / PTS 施放者下回合开始撤）、多行（Grisly 4 行）、多目标/旁观者/残骸/敌方督军不变、计数、日志、0 RNG、扣费。
//   · EDGE：永久跨整回合保持；限时重复施放叠加与到期全撤；EOT+PTS 同回合落到同一目标（Paragon→Grisly）分层到期；ta30 休眠筛选不参与（直调非载具仍只 buff chosen、0 RNG）；
//           ta10 排除残骸/已死/敌方/对方督军；无部队时 Paragon 合法 0 目标 declined1、Grisly 只有督军行命中；null chosen 的 ta30 合法空表；Synapse 让路零计数零状态；多增量一行 buffed 只 +1。
//   · NEG ：错入口（战术卡走关键词入口、部队/关键词卡走战术入口、邻形卡、非法 owner）；运行期投影逐格漂移 ⇒ Drift+1 整卡回落零计数零状态零日志零 RNG；
//           truth 漂移逐格 ⇒ 静默 false 零计数零 Drift；每例 finally 还原并复核重新认领。
// ⚠️ 离屏 ownerprobe 绿只是内环快测；Unity Editor L1 / 全量由主对话权威复跑。仅 Editor 实现级，不代表真 UI 可玩/批验收/核销。
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using RuleEngine;

public static class B503_AtomPositiveStats_Assert
{
    const string Tag = "B503ATOMPS";
    const int SeedBase = 503000;
    const string Lane = "tactic_body_positive_stats";
    const string Stats = "AddStats";
    const string Stats4 = "AddStats+AddStats+AddStats+AddStats";
    const int KwInf = 5, KwVeh = 10, KwBeast = 35;

    // 期望表（ordinal 排序：数字 GUID 在前，其后 GOF33/GOF45/aa45/b373/d19e）
    static readonly string[] ExpectedIds =
    {
        "4eec3b13d157dae48b14ed412169e692", "507f79fa60945d04e93fe806aca912b7", "6ba4b132d24528844a86304f8ce67833",
        "7693f2b21b2f85644b739da990bc2216", "9215799995ff7a941b14737e27021032", "98d3c65702746b04baf7f5ead1a9e507",
        "GOF33", "GOF45", "aa45079b714e3ff498549e533c5954a1", "b3735ef3d1408d544b0947e31f898e20", "d19e8b68aaa9a884781d06697ad237a6",
    };
    static readonly int[] ExpectedRows = { 1, 1, 1, 1, 1, 1, 1, 1, 1, 4, 1 };
    static readonly int[] ExpectedTargeted = { 1, 1, 1, 0, 1, 1, 0, 0, 1, 0, 1 };
    static readonly int[] ExpectedCost = { 0, 4, 2, 0, 0, 0, 2, 4, 0, 2, 1 };
    static readonly int[] ExpectedPa = { 0, 0, 0, 10, 0, 0, 10, 0, 0, 0, 0 };
    static readonly int[] ExpectedBuffedStd = { 1, 1, 1, 4, 1, 1, 5, 5, 1, 4, 1 };
    // 自然出牌点定的棋盘格（-1=非点定）；对应 0=Infantry 1=Vehicle 2=Beast 3=Other(kw0)
    static readonly int[] ExpectedTargetSlot = { 0, 1, 0, -1, 0, 1, -1, -1, 0, -1, 0 };
    static readonly string[] ExpectedAbilityCanon =
    {
        "abilityContext=50", null, null, null, "abilityContext=50", null, null, null, "abilityContext=50", null, null,
    };
    static readonly string[][] ExpectedShapes =
    {
        new[] { "ta30_chosen" },
        new[] { "ta30_chosen" },
        new[] { "ta30_chosen_friendly_minions" },
        new[] { "ta10_friendly_minions" },
        new[] { "ta30_chosen" },
        new[] { "ta30_chosen_friendly_minions_kw10_max1" },
        new[] { "ta10_friendly_hero_minions" },
        new[] { "ta10_friendly_hero_minions" },
        new[] { "ta30_chosen" },
        new[] { "ta10_friendly_hero", "ta10_friendly_minions_infantry", "ta10_friendly_hero", "ta10_friendly_minions_infantry" },
        new[] { "ta30_chosen" },
    };
    static readonly int[][][] ExpectedDeltas =
    {
        new[] { new[] { 0, 2, 0, 0 } },
        new[] { new[] { 0, 5, 0, 0 } },
        new[] { new[] { 2, 0, 0, 2 } },
        new[] { new[] { 1, 1, 0, 0 } },
        new[] { new[] { 0, 0, 1, 0 } },
        new[] { new[] { 0, 0, 0, 4 } },
        new[] { new[] { 0, 0, 0, 2 } },
        new[] { new[] { 2, 0, 0, 0 } },
        new[] { new[] { 2, 0, 0, 0 } },
        new[] { new[] { 1, 0, 0, 0 }, new[] { 1, 0, 0, 0 }, new[] { 0, 0, 0, 1 }, new[] { 0, 0, 0, 1 } },
        new[] { new[] { 3, 0, 0, 1 } },
    };
    static readonly int[][] ExpectedExpiry =
    {
        new[] { 0 }, new[] { 0 }, new[] { 0 }, new[] { 1 }, new[] { 0 }, new[] { 0 }, new[] { 0 }, new[] { 1 }, new[] { 0 }, new[] { 2, 2, 0, 0 }, new[] { 0 },
    };
    static readonly string[][] ExpectedCanon =
    {
        new[] { "buff=buffType=1;rangeAttackChange=2;chosenAbility=30;targetCriteria=targetsAffected=30" },
        new[] { "buff=buffType=1;rangeAttackChange=5;chosenAbility=30;targetCriteria=targetsAffected=30" },
        new[] { "buff=buffType=1;healthChange=2;meleeAttackChange=2;chosenAbility=30;damage=damageType=5;maxDamage=2;minDamage=1;valueOptions=8;targetCriteria=friendlyUnits=1;includeMinions=1;targetsAffected=30" },
        new[] { "buff=buffType=1;meleeAttackChange=1;rangeAttackChange=1;untilEndOfTurn=1;chosenAbility=30;damage=damageType=5;maxDamage=3;minDamage=1;valueOptions=90;playersAffected=10;targetCriteria=friendlyUnits=1;includeMinions=1;targetsAffected=10" },
        new[] { "buff=armourChange=1;buffType=1;chosenAbility=30;targetCriteria=targetsAffected=30" },
        new[] { "buff=buffType=1;healthChange=4;chosenAbility=30;damage=damageType=5;maxDamage=5;minDamage=3;valueOptions=8;targetCriteria=friendlyUnits=1;includeMinions=1;keywordFilter=10;maxTargets=1;targetsAffected=30" },
        new[] { "buff=buffType=1;healthChange=2;chosenAbility=30;playersAffected=10;summon=unitsToSummon=[\"6ba4b132d24528844a86304f8ce67833\"];targetCriteria=friendlyUnits=1;includeHero=1;includeMinions=1;targetsAffected=10" },
        new[] { "buff=buffType=1;meleeAttackChange=2;untilEndOfTurn=1;chosenAbility=30;damage=damageType=5;maxDamage=4;minDamage=2;valueOptions=8;furtherMultiplier=1;targetCriteria=friendlyUnits=1;includeHero=1;includeMinions=1;targetsAffected=10" },
        new[] { "buff=buffType=1;meleeAttackChange=2;chosenAbility=30;targetCriteria=targetsAffected=30" },
        new[]
        {
            "buff=buffType=1;meleeAttackChange=1;untilPlayerTurnStart=1;chosenAbility=30;targetCriteria=friendlyUnits=1;includeHero=1;targetsAffected=10",
            "buff=buffType=1;meleeAttackChange=1;untilPlayerTurnStart=1;chosenAbility=30;targetCriteria=friendlyUnits=1;includeMinions=1;keywordFilter=5;targetsAffected=10",
            "buff=buffType=1;healthChange=1;chosenAbility=30;targetCriteria=friendlyUnits=1;includeHero=1;targetsAffected=10",
            "buff=buffType=1;healthChange=1;chosenAbility=30;targetCriteria=friendlyUnits=1;includeMinions=1;keywordFilter=5;targetsAffected=10",
        },
        new[] { "buff=buffType=1;healthChange=1;meleeAttackChange=3;chosenAbility=30;targetCriteria=targetsAffected=30" },
    };
    static string AtomOf(int k) { return ExpectedRows[k] == 1 ? Stats : Stats4; }
    static string ExpLabel(int e) { return e == 1 ? "untilEndOfTurn(本回合结束撤)" : e == 2 ? "untilPlayerTurnStart(施放者下个回合开始撤)" : "permanent(永久无到期)"; }

    // ── 计数（B492ATOM 原 kit）──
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
    //  夹具（全部 id 带 B503_ 前缀；棋盘格位避开 WarlordSlot=4）
    // ==================================================================================================
    static CardDef Get(List<CardDef> pool, string id)
    {
        if (pool == null) return null;
        for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].Id == id) return pool[i];
        return null;
    }
    static CardDef Pad(int p, int i) { return new CardDef("B503_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0); }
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
        var ctx = RuleCore.NewBattle(new List<CardDef> { Hero("B503_HERO0") }, new List<CardDef> { Hero("B503_HERO1") }, seed: seed, shuffle: false, cardPool: pool);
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
    static int CountSub(string s, string needle)
    {
        if (string.IsNullOrEmpty(s) || string.IsNullOrEmpty(needle)) return 0;
        int n = 0, p = 0;
        while ((p = s.IndexOf(needle, p, StringComparison.Ordinal)) >= 0) { n++; p += needle.Length; }
        return n;
    }
    static string LogAt(BattleContext ctx, int idx) { return idx >= 0 && idx < ctx.Events.Count && ctx.Events[idx] != null ? ctx.Events[idx] : ""; }
    static string Tail(BattleContext ctx, int from, int max = 12)
    {
        var sb = new StringBuilder();
        for (int i = Math.Max(0, from); i < ctx.Events.Count && i < from + max; i++)
        {
            string s = ctx.Events[i] ?? "";
            if (s.Length > 200) s = s.Substring(0, 200);
            sb.Append(" || E").Append(i).Append(' ').Append(s);
        }
        return sb.ToString();
    }
    static string Stat(UnitState u)
    {
        if (u == null) return "null";
        return u.Name + " atk=" + u.Attack + " rng=" + u.RangedAttack + " arm=" + u.Armor + " hp=" + u.Health + "/" + u.MaxHealth + " tmp=" + (u.TempBuffs != null ? u.TempBuffs.Count : -1) + " alive=" + u.IsAlive + " rem=" + u.IsRemnant;
    }
    static string Rich(UnitState u)
    {
        if (u == null) return "null";
        var sb = new StringBuilder(Stat(u));
        if (u.TempBuffs != null) for (int i = 0; i < u.TempBuffs.Count; i++) { var b = u.TempBuffs[i]; if (b == null) continue; sb.Append(" {").Append(b.IsKeyword ? "KW:" : "").Append(b.Name).Append('=').Append(b.Value).Append(" o").Append(b.Owner).Append(" t").Append(b.TargetOwner).Append(" my").Append(b.UntilMyNextTurn ? 1 : 0).Append(" opp").Append(b.UntilOpponentNextTurn ? 1 : 0).Append(" perm").Append(b.Permanent ? 1 : 0).Append('}'); }
        return sb.ToString();
    }
    static int CountTempNamed(UnitState u, string name, int value, int owner, bool untilMy)
    {
        if (u == null || u.TempBuffs == null) return 0;
        int n = 0;
        for (int i = 0; i < u.TempBuffs.Count; i++)
        {
            var b = u.TempBuffs[i];
            if (b != null && !b.IsKeyword && b.Name == name && b.Value == value && b.Owner == owner && b.TargetOwner == owner && b.UntilMyNextTurn == untilMy && !b.UntilOpponentNextTurn && !b.Permanent && b.TraitRec == null) n++;
        }
        return n;
    }
    static void EndAndPump(BattleContext ctx) { RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx); }
    static void BeginAndPump(BattleContext ctx) { RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx); }
    static int PlayFromHand(BattleContext ctx, CardDef card, int targetSlot)
    {
        if (ctx == null || card == null) return -999;
        ctx.Players[0].Hand.Add(ctx.NewInstance(card));
        int idx = ctx.Players[0].Hand.Count - 1;
        int placed;
        int code = RuleCore.PlayCard(ctx, 0, idx, targetSlot, out placed);
        RuleCore.PumpActionQueues(ctx);
        return code;
    }
    static string Arr(int[] a) { return a == null ? "null" : string.Join("/", Array.ConvertAll(a, x => x.ToString())); }

    // ==================================================================================================
    //  DATA
    // ==================================================================================================
    static void SectionData(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var mine = new List<string>(); int mineRows = 0;
        var gen = new List<string>(); int genRows = 0;
        var v6 = new List<string>(); var v7 = new List<string>(); var v8 = new List<string>(); var v9 = new List<string>();
        for (int i = 0; i < pool.Count; i++)
        {
            var c = pool[i]; if (c == null) continue;
            var sm = RuleCore.StructuredAtomPositiveStatsSnapshotForTest(c);
            bool owns = RuleCore.StructuredAtomOwnsPositiveStatsTacticForTest(c);
            if ((sm != null && sm.Length > 0) || owns)
            {
                mine.Add(c.Id);
                if (sm != null && sm.Length == 1 && sm[0] != null && sm[0].Lane == Lane) mineRows += sm[0].StepKinds != null ? sm[0].StepKinds.Length : 0;
            }
            var sg = RuleCore.StructuredAtomSnapshotForTest(c);
            if (sg != null && sg.Length == 1 && sg[0] != null) { gen.Add(c.Id); genRows += sg[0].StepKinds != null ? sg[0].StepKinds.Length : 0; }
            if (RuleCore.StructuredAtomOwnsBuffOnlyTacticForTest(c)) v6.Add(c.Id);
            if (RuleCore.StructuredAtomOwnsTimedBuffTacticForTest(c)) v7.Add(c.Id);
            if (RuleCore.StructuredAtomOwnsUnitAddTraitKeywordForTest(c)) v8.Add(c.Id);
            if (RuleCore.StructuredAtomOwnsTacticDamageRowsForTest(c)) v9.Add(c.Id);
        }
        mine.Sort(StringComparer.Ordinal); gen.Sort(StringComparer.Ordinal); v6.Sort(StringComparer.Ordinal); v7.Sort(StringComparer.Ordinal); v8.Sort(StringComparer.Ordinal); v9.Sort(StringComparer.Ordinal);
        string gotMine = string.Join(",", mine.ToArray()); string wantMine = string.Join(",", ExpectedIds);
        R.Ok(mine.Count == 11 && gotMine == wantMine, "data.v10Scan.exact11Cards", "got=" + gotMine + " want=" + wantMine);
        R.Ok(mine.Count == 11 && mineRows == 14, "data.v10Scan.elevenCardsFourteenRows", "cards=" + mine.Count + " rows=" + mineRows);
        string gotGen = string.Join(",", gen.ToArray());
        R.Ok(gen.Count == 18 && genRows == 25 && gotGen == "AM25,AM29,AM32,AM42,AM6,AM74,ASH45,BL73,EC25,EC5,EC7,GOF98,GSC11,GSC28,GSC9,SOR21,SOR32,TL44", "data.genericSnapshot.stillV1ToV5_18cards25rows", "got=" + gotGen + " rows=" + genRows);
        string got6 = string.Join(",", v6.ToArray()); string got7 = string.Join(",", v7.ToArray()); string got8 = string.Join(",", v8.ToArray()); string got9 = string.Join(",", v9.ToArray());
        R.Ok(v6.Count == 6 && got6 == "AM45,AM50,GOF72,SOR40,TAU73,UM33", "data.v6Snapshot.stillOldSixCards", "got=" + got6);
        R.Ok(v7.Count == 6 && got7 == "DA50,GOF101,SAU44,TAU43,TAU74,e01e8e933ad574b44bce5473ae486667", "data.v7Snapshot.stillOldSixCards", "got=" + got7);
        R.Ok(v8.Count == 2 && got8 == "GSC69,SOR27", "data.v8Snapshot.stillOldTwoCards", "got=" + got8);
        R.Ok(v9.Count == 4 && got9 == "DA47,SOR43,SW54,TAU55", "data.v9Snapshot.stillOldFourCards", "got=" + got9);
        R.Ok(Drift == 0 && ZeroCounts(), "data.scan.noDriftNoCounts", Counters());

        for (int k = 0; k < ExpectedIds.Length; k++)
        {
            string id = ExpectedIds[k]; int n = ExpectedRows[k];
            var c = Get(pool, id);
            R.Ok(c != null, "data." + id + ".present", c == null ? "null" : c.Name);
            if (c == null) continue;
            var snaps = RuleCore.StructuredAtomPositiveStatsSnapshotForTest(c);
            var s = snaps != null && snaps.Length == 1 ? snaps[0] : null;
            bool head = s != null && s.CardId == id && s.Lane == Lane && s.Atom == AtomOf(k) && s.Keyword == null && s.TriggerNumber == 0 && s.Amount == 0 && !string.IsNullOrEmpty(s.Name);
            R.Ok(head, "data." + id + ".snapshot.head", s == null ? "null" : s.CardId + "/" + s.Lane + "/" + s.Atom + "/kw=" + (s.Keyword ?? "null") + "/trig=" + s.TriggerNumber + "/amount=" + s.Amount);
            bool kinds = s != null && s.StepKinds != null && s.StepKinds.Length == n;
            for (int i = 0; kinds && i < n; i++) kinds &= s.StepKinds[i] == Stats && s.StepAmounts != null && s.StepAmounts.Length == n && s.StepAmounts[i] == 0;
            R.Ok(kinds, "data." + id + ".snapshot.addStatsStepsOnly.amountsZero", s == null || s.StepKinds == null ? "null" : string.Join("+", s.StepKinds));
            bool shapes = s != null && s.StepTargetShapes != null && s.StepTargetShapes.Length == n;
            for (int i = 0; shapes && i < n; i++) shapes &= s.StepTargetShapes[i] == ExpectedShapes[k][i];
            R.Ok(shapes, "data." + id + ".snapshot.targetShapesByRow", s == null || s.StepTargetShapes == null ? "null" : string.Join(" | ", s.StepTargetShapes));
            bool deltas = s != null && s.StepMelee != null && s.StepRanged != null && s.StepArmour != null && s.StepHealth != null && s.StepExpiry != null
                && s.StepMelee.Length == n && s.StepRanged.Length == n && s.StepArmour.Length == n && s.StepHealth.Length == n && s.StepExpiry.Length == n;
            for (int i = 0; deltas && i < n; i++)
            {
                int[] d = ExpectedDeltas[k][i];
                deltas &= s.StepMelee[i] == d[0] && s.StepRanged[i] == d[1] && s.StepArmour[i] == d[2] && s.StepHealth[i] == d[3] && s.StepExpiry[i] == ExpectedExpiry[k][i];
            }
            R.Ok(deltas, "data." + id + ".snapshot.deltasAndExpiryByRow", s == null ? "null" : "m=" + Arr(s.StepMelee) + " r=" + Arr(s.StepRanged) + " a=" + Arr(s.StepArmour) + " h=" + Arr(s.StepHealth) + " exp=" + Arr(s.StepExpiry));
            bool noTrait = s != null && s.StepTraits != null && s.StepTraitValues != null && s.StepDormantMelee != null && s.StepDormantRanged != null
                && s.StepTraits.Length == n && s.StepTraitValues.Length == n && s.StepDormantMelee.Length == n && s.StepDormantRanged.Length == n;
            for (int i = 0; noTrait && i < n; i++) noTrait &= s.StepTraits[i] == 0 && s.StepTraitValues[i] == 0 && s.StepDormantMelee[i] == 0 && s.StepDormantRanged[i] == 0;
            R.Ok(noTrait, "data." + id + ".snapshot.noTraitFields", s == null ? "null" : "traits=" + Arr(s.StepTraits) + " tv=" + Arr(s.StepTraitValues) + " dm=" + Arr(s.StepDormantMelee) + " dr=" + Arr(s.StepDormantRanged));
            R.Ok(RuleCore.StructuredAtomOwnsPositiveStatsTacticForTest(c), "data." + id + ".ownsV10", "owns v10 lane");
            R.Ok(!RuleCore.StructuredAtomOwnsTacticBodyForTest(c) && !RuleCore.StructuredAtomOwnsBuffOthersTacticForTest(c) && !RuleCore.StructuredAtomOwnsDamageStunTa90TacticForTest(c)
                && !RuleCore.StructuredAtomOwnsBuffOnlyTacticForTest(c) && !RuleCore.StructuredAtomOwnsTimedBuffTacticForTest(c) && !RuleCore.StructuredAtomOwnsFriendlyAddStatsKeywordForTest(c)
                && !RuleCore.StructuredAtomOwnsUnitAddTraitKeywordForTest(c) && !RuleCore.StructuredAtomOwnsTacticDamageRowsForTest(c), "data." + id + ".notAnyOldForTestPredicate", "old predicates must stay on old sets");
            R.Ok(!RuleCore.StructuredAtomOwnsKeywordForTest(c, "regiment") && !RuleCore.StructuredAtomOwnsKeywordForTest(c, "ambush") && RuleCore.StructuredAtomKeywordForCardForTest(c) == null, "data." + id + ".notKeywordLane", "tactic must not be keyword lane");
            var s6 = RuleCore.StructuredAtomBuffOnlySnapshotForTest(c); var s7 = RuleCore.StructuredAtomBuffOnlyTimedSnapshotForTest(c); var s8 = RuleCore.StructuredAtomUnitAddTraitSnapshotForTest(c); var s9 = RuleCore.StructuredAtomTacticDamageRowsSnapshotForTest(c);
            R.Ok(RuleCore.StructuredAtomSnapshotForTest(c).Length == 0 && (s6 == null || s6.Length == 0) && (s7 == null || s7.Length == 0) && (s8 == null || s8.Length == 0) && (s9 == null || s9.Length == 0), "data." + id + ".onlyV10SnapshotSurface", "generic/v6/v7/v8/v9 surfaces must stay empty for v10");

            var tc = CardAbilitiesTruth.Find(id);
            var ab = tc != null && tc.abilities != null && tc.abilities.Length == 1 ? tc.abilities[0] : null;
            var lgs = ab != null ? ab.logic : null;
            string gc = ab != null ? RuleCore.StructuredGatedTraitGateCanonForTest(ab) : "NOAB";
            R.Ok(gc == ExpectedAbilityCanon[k], "data." + id + ".truthAbilityCanonExact", "got=[" + (gc ?? "null") + "]");
            bool canonOk = lgs != null && lgs.Length == n;
            for (int i = 0; canonOk && i < n; i++) canonOk &= RuleCore.StructuredGatedTraitLogicCanonForTest(lgs[i]) == ExpectedCanon[k][i];
            R.Ok(canonOk, "data." + id + ".truthLogicCanonExact", lgs == null ? "null" : "rows=" + lgs.Length);
            bool truthHead = tc != null && ab != null && tc.cardType == 20 && tc.hasActiveAbility == 0 && tc.hasAlternativeAbility == 0 && tc.targeted == ExpectedTargeted[k] && ab.trigger == 0 && ab.triggerValue == 0 && ab.priority == 0 && ab.randomAbilityChoice == 0
                && ab.abilityContext == (ExpectedAbilityCanon[k] == null ? 0 : 50)
                && RuleCore.TruthCriteriaAbsentForTest(ab.actingCardCriteria) && RuleCore.TruthCriteriaAbsentForTest(ab.targetCriteria) && RuleCore.TruthCriteriaAbsentForTest(ab.boardCriteria) && RuleCore.TruthCriteriaAbsentForTest(ab.multiCountCriteria);
            R.Ok(truthHead, "data." + id + ".truth.abilityHead", tc == null ? "null" : "ctx=" + ab.abilityContext + " targeted=" + tc.targeted + " rows=" + (lgs == null ? -1 : lgs.Length));
            bool truthRows = lgs != null && lgs.Length == n;
            for (int i = 0; truthRows && i < n; i++)
            {
                var lg = lgs[i]; int[] d = ExpectedDeltas[k][i]; var b = lg.buff;
                truthRows &= lg != null && lg.chosenAbility == 30 && lg.playersAffected == ExpectedPa[k] && lg.furtherMultiplier == (k == 7 ? 1 : 0) && lg.chanceOfHappening == 0 && lg.checkIfCasterInPlay == 0 && RuleCore.TruthCriteriaAbsentForTest(lg.multiplier)
                    && b != null && b.buffType == 1 && b.meleeAttackChange == d[0] && b.rangeAttackChange == d[1] && b.armourChange == d[2] && b.healthChange == d[3]
                    && b.meleeAttackValueOptions == 0 && b.rangeAttackValueOptions == 0 && b.armourValueOptions == 0 && b.healthValueOptions == 0 && b.extrinsic == 0 && b.doNotStack == 0 && b.costChange == 0;
            }
            R.Ok(truthRows, "data." + id + ".truth.rowsPositiveAddStatsOnly", lgs == null ? "null" : "rows=" + lgs.Length);

            R.Ok(c.CardType == 20 && !c.IsUnit && c.Targeted == ExpectedTargeted[k] && c.Cost == ExpectedCost[k], "data." + id + ".runtime.cardKind.targeted.cost", "type=" + c.CardType + " isUnit=" + c.IsUnit + " targeted=" + c.Targeted + " cost=" + c.Cost);
            var rows = c.TriggerAbilityRowsOf(0);
            bool rtRows = rows != null && rows.Length == n && c.TriggerAbilityIndices != null && c.TriggerAbilityIndices.Length == n;
            for (int i = 0; rtRows && i < n; i++) rtRows &= rows[i] != null && rows[i].Ab == 0 && rows[i].Lg == i && rows[i].Trigger == 0 && rows[i].TriggerValue == 0 && rows[i].Ca == 30 && rows[i].Pa == ExpectedPa[k];
            R.Ok(rtRows, "data." + id + ".runtime.triggerRows", rows == null ? "null" : "rows=" + rows.Length);
            var buffs = CardDatabase.AbilityBuffsOf(c);
            bool rtBuffs = buffs != null && buffs.Count == n;
            for (int i = 0; rtBuffs && i < n; i++)
            {
                CardDatabase.AbilityBuffSpec b = null;
                for (int q = 0; q < buffs.Count; q++) if (buffs[q] != null && buffs[q].Lg == i) b = buffs[q];
                int[] d = ExpectedDeltas[k][i];
                bool untilOk = ExpectedExpiry[k][i] == 0 ? b != null && b.UntilEndOfTurn == 0 && b.UntilPlayerTurnStart == 0 : ExpectedExpiry[k][i] == 1 ? b != null && b.UntilEndOfTurn == 1 && b.UntilPlayerTurnStart == 0 : b != null && b.UntilEndOfTurn == 0 && b.UntilPlayerTurnStart == 1;
                rtBuffs &= b != null && b.BuffType == 1 && b.MeleeAttackChange == d[0] && b.RangeAttackChange == d[1] && b.ArmourChange == d[2] && b.HealthChange == d[3] && untilOk && b.DoNotStack == 0 && b.Extrinsic == 0 && b.ExtrinsicVariable == 0 && b.PermanentBuff == 0 && b.UntilEnemyTurnStart == 0 && b.UntilFollowingPlayerTurnStart == 0 && b.UntilNextAttack == 0;
            }
            R.Ok(rtBuffs, "data." + id + ".runtime.abilityBuffsByRow", buffs == null ? "null" : "count=" + buffs.Count);
            int expCond = (k == 1 || k == 5 || k == 10) ? 1 : 0;
            bool condOk = c.ConditionsVersioned && c.Conditions != null && c.Conditions.Count == expCond;
            if (condOk && expCond == 1)
            {
                var cd = c.Conditions[0];
                if (k == 1) condOk = cd.Ability == -3 && cd.Logic == -1 && cd.Role == "cardtarget" && cd.Condition == 276 && cd.Name == "isBattlesuitOrVehicle" && !cd.Exclude;
                else if (k == 10) condOk = cd.Ability == -3 && cd.Logic == -1 && cd.Role == "cardtarget" && cd.Condition == 277 && cd.Name == "isInfrantryOrBeast" && !cd.Exclude;
                else condOk = cd.Ability == -3 && cd.Logic == -1 && cd.Role == "avail" && cd.Condition == 0 && cd.Name == null && !cd.Exclude && cd.AvailSet != null && cd.AvailSet.TargetsAffected == 10 && cd.AvailSet.KeywordFilter == 10 && cd.AvailSet.FriendlyUnits == 1 && cd.AvailSet.IncludeMinions == 1;
            }
            R.Ok(condOk, "data." + id + ".runtime.hiddenUnitConditionsPinned", "count=" + (c.Conditions == null ? "null" : c.Conditions.Count.ToString()) + " expected=" + expCond);
        }
        R.Ok(Exec == 0 && Steps == 0 && Applied == 0 && Stunned == 0 && Buffed == 0 && Declined == 0 && Drift == 0, "data.snapshotOnly.noExecutionNoDrift", Counters());

        // 旧 lane / 邻形 / 本族其它候选：均不归 v10（⛔ 不翻旧账；不在事实表 ⇒ 静默 false 零 Drift）
        string[] notOurs =
        {
            "AM45", "AM50", "GOF72", "SOR40", "TAU73", "UM33", "DA50", "GOF101", "SAU44", "TAU43", "TAU74", "e01e8e933ad574b44bce5473ae486667", "SOR27", "GSC69",
            "TL44", "GOF98", "AM74", "EC7", "BL73", "AM42", "ASH45", "AM25", "EC25", "GSC9", "AM29", "AM32", "EC5", "GSC11", "SOR21", "SOR32", "GSC28",
            "DA47", "SOR43", "SW54", "TAU55",
            "BL39", "BL40", "GOF4", "GOF74", "GOF85", "TL68", "UM80", "SOR54", "SOR56", "ASH64", "33eabec155f628440a426a4ba480ec24",
            "AM14", "AM37", "EC23", "EC56", "EC57", "DA70", "SAU32", "SAU4", "SOR19", "SOR7", "TAU70", "TL15", "TL75", "UM3", "GOF12", "GOF82", "TAU34", "GOF17", "GSC32", "BL12",
            "GOF100", "UM42", "TL45", "SOR46", "GOF38", "BL42", "AM53", "TL31", "UM41", "GSC43", "TAU49", "ASH39", "TAU45", "ASH63", "SAU43", "GOF36", "GOF43",
            "GOF52", "SW56", "GSC45", "ASH50", "TAU42", "GOF60", "DA24", "AM67", "UM72", "SW33", "GSC72", "ASH21", "EC29", "DA41", "UM54", "SW61",
        };
        for (int i = 0; i < notOurs.Length; i++)
        {
            var c = Get(pool, notOurs[i]);
            var s = c == null ? null : RuleCore.StructuredAtomPositiveStatsSnapshotForTest(c);
            R.Ok(c != null && !RuleCore.StructuredAtomOwnsPositiveStatsTacticForTest(c) && (s == null || s.Length == 0), "data.notV10." + notOurs[i], c == null ? "missing" : "must not own v10");
        }
        R.Ok(Exec == 0 && Steps == 0 && Applied == 0 && Stunned == 0 && Buffed == 0 && Declined == 0 && Drift == 0, "data.notOursScan.noDriftNoCounts", Counters());
        ResetMine();
    }

    // ==================================================================================================
    //  POS（真手牌自然 PlayCard：逐卡标准盘面）
    // ==================================================================================================
    sealed class Board
    {
        public BattleContext Ctx; public UnitState H0, H1, Inf, Veh, Beast, Other, Rem, Foe;
        public UnitState[] Units; // Inf,Veh,Beast,Other,Rem
    }
    static Board StdBoard(List<CardDef> pool, int seed, bool withRemnant = true, bool withDead = false)
    {
        var b = new Board();
        b.Ctx = Ctx(pool, seed);
        b.Inf = PlaceReady(b.Ctx, 0, 0, FakeUnit("B503_INF", 3, 5, 1, KwInf));
        b.Veh = PlaceReady(b.Ctx, 0, 1, FakeUnit("B503_VEH", 4, 6, 3, KwVeh));
        b.Beast = PlaceReady(b.Ctx, 0, 2, FakeUnit("B503_BEAST", 2, 4, 1, KwBeast));
        b.Other = PlaceReady(b.Ctx, 0, 3, FakeUnit("B503_OTHER", 1, 3, 0, 0));
        b.Rem = withRemnant ? PlaceReady(b.Ctx, 0, 5, FakeUnit("B503_REM_INF", 2, 3, 1, KwInf)) : null;
        if (b.Rem != null) b.Rem.IsRemnant = true;
        if (withDead)
        {
            var dead = PlaceReady(b.Ctx, 0, 6, FakeUnit("B503_DEAD_INF", 2, 3, 1, KwInf));
            if (dead != null) dead.Health = 0;
        }
        b.Foe = PlaceReady(b.Ctx, 1, 6, FakeUnit("B503_FOE_INF", 2, 5, 1, KwInf));
        b.H0 = b.Ctx.Players[0].Warlord; b.H1 = b.Ctx.Players[1].Warlord;
        b.Units = new[] { b.Inf, b.Veh, b.Beast, b.Other, b.Rem };
        return b;
    }
    static string BoardSig(Board b)
    {
        var sb = new StringBuilder();
        sb.Append("H0 ").Append(Rich(b.H0)).Append(" || INF ").Append(Rich(b.Inf)).Append(" || VEH ").Append(Rich(b.Veh)).Append(" || BEAST ").Append(Rich(b.Beast)).Append(" || OTHER ").Append(Rich(b.Other)).Append(" || REM ").Append(Rich(b.Rem));
        sb.Append(" || H1 ").Append(Rich(b.H1)).Append(" || FOE ").Append(Rich(b.Foe));
        for (int s = 0; s < 9; s++) if (s != BoardSpec.WarlordSlot && s != 0 && s != 1 && s != 2 && s != 3 && s != 5 && b.Ctx.Players[0].Board[s] != null) sb.Append(" || P0B").Append(s).Append(' ').Append(Rich(b.Ctx.Players[0].Board[s]));
        for (int s = 0; s < 9; s++) if (s != BoardSpec.WarlordSlot && s != 6 && b.Ctx.Players[1].Board[s] != null) sb.Append(" || P1B").Append(s).Append(' ').Append(Rich(b.Ctx.Players[1].Board[s]));
        return sb.ToString();
    }

    static void PosCard(OwnerAssertReporter R, List<CardDef> pool, int k, int seed)
    {
        ResetMine();
        string id = ExpectedIds[k]; int n = ExpectedRows[k];
        var b = StdBoard(pool, seed);
        if (b.Inf == null || b.Veh == null || b.Beast == null || b.Other == null || b.Rem == null || b.Foe == null || b.H0 == null || b.H1 == null) { R.Ok(false, "pos." + id + ".setup", "null"); return; }
        var card = Get(pool, id); if (card == null) { R.Ok(false, "pos." + id + ".card", "null"); return; }
        // 期望状态：从标准基线按 ExpectedShapes/ExpectedDeltas/ExpectedExpiry 逐行推演
        int[] baseAtk = new int[5], baseRng = new int[5], baseArm = new int[5], baseHp = new int[5], baseMhp = new int[5], baseTmp = new int[5];
        int[] eAtk = new int[5], eRng = new int[5], eArm = new int[5], eHp = new int[5], eMhp = new int[5], eTmp = new int[5];
        for (int j = 0; j < 5; j++)
        {
            var u = b.Units[j]; baseAtk[j] = eAtk[j] = u.Attack; baseRng[j] = eRng[j] = u.RangedAttack; baseArm[j] = eArm[j] = u.Armor; baseHp[j] = eHp[j] = u.Health; baseMhp[j] = eMhp[j] = u.MaxHealth; baseTmp[j] = eTmp[j] = u.TempBuffs != null ? u.TempBuffs.Count : 0;
        }
        int hAtk0 = b.H0.Attack, hRng0 = b.H0.RangedAttack, hArm0 = b.H0.Armor, hHp0 = b.H0.Health, hMhp0 = b.H0.MaxHealth, hTmp0 = b.H0.TempBuffs != null ? b.H0.TempBuffs.Count : 0;
        int hAtk = hAtk0, hRng = hRng0, hArm = hArm0, hHp = hHp0, hMhp = hMhp0, hTmp = hTmp0;
        string enemySig = Rich(b.H1) + " || " + Rich(b.Foe);
        int[] expStepHits = new int[n];
        for (int i = 0; i < n; i++)
        {
            string shape = ExpectedShapes[k][i]; int[] d = ExpectedDeltas[k][i]; int exp = ExpectedExpiry[k][i];
            bool heroT = shape == "ta10_friendly_hero_minions" || shape == "ta10_friendly_hero";
            bool[] jt = new bool[5];
            if (shape.StartsWith("ta30_chosen", StringComparison.Ordinal)) jt[ExpectedTargetSlot[k]] = true;
            else if (shape == "ta10_friendly_minions" || shape == "ta10_friendly_hero_minions") { jt[0] = jt[1] = jt[2] = jt[3] = true; }
            else if (shape == "ta10_friendly_minions_infantry") jt[0] = true;
            int nz = (d[0] != 0 ? 1 : 0) + (d[1] != 0 ? 1 : 0) + (d[2] != 0 ? 1 : 0) + (d[3] != 0 ? 1 : 0);
            if (heroT)
            {
                hAtk += d[0]; hRng += d[1]; hArm += d[2];
                if (exp == 0) { hHp += d[3]; hMhp += d[3]; } else { hHp += d[3]; hTmp += nz; }
                expStepHits[i]++;
            }
            for (int j = 0; j < 4; j++)
            {
                if (!jt[j]) continue;
                eAtk[j] += d[0]; eRng[j] += d[1]; eArm[j] += d[2];
                if (exp == 0) { eHp[j] += d[3]; eMhp[j] += d[3]; } else { eHp[j] += d[3]; eTmp[j] += nz; }
                expStepHits[i]++;
            }
        }
        int expBuffed = 0; for (int i = 0; i < n; i++) expBuffed += expStepHits[i];
        R.Ok(expBuffed == ExpectedBuffedStd[k], "pos." + id + ".expectedModel.buffedMatchesTable", "model=" + expBuffed + " table=" + ExpectedBuffedStd[k]);
        string remBefore = Rich(b.Rem);
        int energy0 = b.Ctx.Players[0].Energy, ri0 = b.Ctx.RandomNumbersIndex, ev0 = b.Ctx.Events.Count;
        int code = PlayFromHand(b.Ctx, card, ExpectedTargetSlot[k]);
        R.Ok(code == RuleCodes.OK && b.Ctx.Players[0].Energy == energy0 - ExpectedCost[k] && b.Ctx.Players[0].Hand.Count == 0, "pos." + id + ".naturalPlay.OK.costPaid.handLeft", "code=" + code + " energy=" + energy0 + "→" + b.Ctx.Players[0].Energy + " hand=" + b.Ctx.Players[0].Hand.Count);
        R.Ok(b.Ctx.RandomNumbersIndex == ri0, "pos." + id + ".noRngConsumed", "rng=" + b.Ctx.RandomNumbersIndex + "/" + ri0);
        R.Ok(b.H0.Attack == hAtk && b.H0.RangedAttack == hRng && b.H0.Armor == hArm && b.H0.Health == hHp && b.H0.MaxHealth == hMhp && (b.H0.TempBuffs != null ? b.H0.TempBuffs.Count : -1) == hTmp, "pos." + id + ".warlord0.expected", "got " + Stat(b.H0) + " want atk=" + hAtk + " rng=" + hRng + " arm=" + hArm + " hp=" + hHp + "/" + hMhp + " tmp=" + hTmp);
        for (int j = 0; j < 4; j++)
        {
            var u = b.Units[j]; bool ok = u.Attack == eAtk[j] && u.RangedAttack == eRng[j] && u.Armor == eArm[j] && u.Health == eHp[j] && u.MaxHealth == eMhp[j] && (u.TempBuffs != null ? u.TempBuffs.Count : -1) == eTmp[j] && u.IsAlive;
            R.Ok(ok, "pos." + id + ".minion" + j + ".expected", "got " + Stat(u) + " want atk=" + eAtk[j] + " rng=" + eRng[j] + " arm=" + eArm[j] + " hp=" + eHp[j] + "/" + eMhp[j] + " tmp=" + eTmp[j]);
        }
        R.Ok(Rich(b.Rem) == remBefore, "pos." + id + ".remnantInfantryUntouched", "got " + Rich(b.Rem));
        R.Ok(Rich(b.H1) + " || " + Rich(b.Foe) == enemySig, "pos." + id + ".enemyWarlordAndMinionUntouched", "got " + Rich(b.H1) + " || " + Rich(b.Foe));
        R.Ok(Exec == 1 && Steps == n && Buffed == expBuffed && Applied == 0 && Stunned == 0 && Declined == 0 && Drift == 0, "pos." + id + ".counters", "want exec=1 steps=" + n + " buffed=" + expBuffed + " applied0 stunned0 declined0 drift0 | got " + Counters());
        // 日志：逐步行按序 + 汇总；每行含形状/时限/增量/命中比；无失败标记
        int prev = -1; bool orderOk = true; int lines = CountLog(b.Ctx, ev0, "原子引擎[");
        for (int i = 0; i < n; i++)
        {
            int idx = LogIdx(b.Ctx, ev0, "原子引擎[" + Stats + "]·" + id + "·step" + i);
            string L = LogAt(b.Ctx, idx); int[] d = ExpectedDeltas[k][i]; string shape = ExpectedShapes[k][i];
            bool content = idx > prev && L.IndexOf("组合步骤 " + i + "/" + n + " ca30 buffOthers（" + shape + " · " + ExpLabel(ExpectedExpiry[k][i]) + " addStats 固定值 fold=1）melee+" + d[0] + " ranged+" + d[1] + " armour+" + d[2] + " health+" + d[3], StringComparison.Ordinal) >= 0
                && L.IndexOf("⇒ 生效 " + expStepHits[i] + "/" + expStepHits[i] + " 个目标", StringComparison.Ordinal) >= 0 && CountSub(L, " ✓") == expStepHits[i] && CountSub(L, "✗未生效") == 0
                && (ExpectedExpiry[k][i] == 0 || L.IndexOf("TempBuffs ", StringComparison.Ordinal) >= 0);
            if (idx >= 0) prev = idx; else orderOk = false;
            R.Ok(content, "pos." + id + ".log.step" + i, idx < 0 ? "missing | " + Tail(b.Ctx, ev0, 20) : L);
        }
        int iSum = LogIdx(b.Ctx, ev0, "原子引擎[" + AtomOf(k) + "]·" + id + "·tactic");
        string LS = LogAt(b.Ctx, iSum);
        R.Ok(orderOk && iSum > prev && LS.IndexOf("按 truth logic 行序组合结算完成 " + n + " 步（buffHits=" + expBuffed + "）", StringComparison.Ordinal) >= 0 && LS.IndexOf("executions=1", StringComparison.Ordinal) >= 0 && LS.IndexOf("buffed=" + expBuffed, StringComparison.Ordinal) >= 0 && LS.IndexOf("declined=0", StringComparison.Ordinal) >= 0, "pos." + id + ".log.summary", LS);
        R.Ok(lines == n + 1, "pos." + id + ".log.onlyStepLinesPlusSummary", "atomLines=" + lines + " expected=" + (n + 1) + " | " + Tail(b.Ctx, ev0, 16));

        // 计时：限时卡跑完整回合轮（施放者末 → 对手始 → 对手末 → 施放者下回合始）
        if (k == 3 || k == 7 || k == 9)
        {
            if (k == 3)
            {
                for (int j = 0; j < 4; j++) R.Ok(CountTempNamed(b.Units[j], "attack", 1, 0, false) == 1 && CountTempNamed(b.Units[j], "ranged", 1, 0, false) == 1, "pos.Paragon.minion" + j + ".twoEotTempBuffs.attack1.ranged1", Rich(b.Units[j]));
            }
            else if (k == 7)
            {
                R.Ok(CountTempNamed(b.H0, "attack", 2, 0, false) == 1 && b.H0.TempBuffs.Count == 1, "pos.GOF45.hero0.oneEotTempBuff.attack2", Rich(b.H0));
                for (int j = 0; j < 4; j++) R.Ok(CountTempNamed(b.Units[j], "attack", 2, 0, false) == 1 && b.Units[j].TempBuffs.Count == 1, "pos.GOF45.minion" + j + ".oneEotTempBuff.attack2", Rich(b.Units[j]));
            }
            else
            {
                R.Ok(CountTempNamed(b.H0, "attack", 1, 0, true) == 1 && b.H0.TempBuffs.Count == 1, "pos.Grisly.hero0.onePtsTempBuff.attack1", Rich(b.H0));
                R.Ok(CountTempNamed(b.Inf, "attack", 1, 0, true) == 1 && b.Inf.TempBuffs.Count == 1, "pos.Grisly.infantry.onePtsTempBuff.attack1", Rich(b.Inf));
                R.Ok(b.Veh.TempBuffs.Count == 0 && b.Beast.TempBuffs.Count == 0 && b.Other.TempBuffs.Count == 0 && b.H1.TempBuffs.Count == 0 && b.Foe.TempBuffs.Count == 0, "pos.Grisly.vehicleBeastOtherEnemyNoTempBuff", Rich(b.Veh) + " || " + Rich(b.Other));
            }
            EndAndPump(b.Ctx);
            R.Ok(b.Ctx.Active == 1, "pos." + id + ".casterEndTurn.activeFlips", "active=" + b.Ctx.Active);
            if (ExpectedExpiry[k][0] == 1)
            {
                bool heroBack = b.H0.Attack == hAtk0 && b.H0.RangedAttack == hRng0 && b.H0.Armor == hArm0 && b.H0.Health == hHp0 && b.H0.MaxHealth == hMhp0 && (b.H0.TempBuffs != null ? b.H0.TempBuffs.Count : -1) == hTmp0;
                R.Ok(heroBack, "pos." + id + ".EOT.hero0.revertedToBaseline.temp0", Rich(b.H0) + " want atk=" + hAtk0 + " rng=" + hRng0 + " arm=" + hArm0 + " hp=" + hHp0 + "/" + hMhp0 + " tmp=" + hTmp0);
                bool minionsBack = true;
                for (int j = 0; j < 4; j++)
                {
                    var u = b.Units[j];
                    minionsBack &= u.Attack == baseAtk[j] && u.RangedAttack == baseRng[j] && u.Armor == baseArm[j] && u.Health == baseHp[j] && u.MaxHealth == baseMhp[j] && u.TempBuffs.Count == baseTmp[j];
                }
                R.Ok(minionsBack, "pos." + id + ".EOT.allMinionsRevertedToBaseline.tempBuffs0", "INF " + Stat(b.Inf) + " || VEH " + Stat(b.Veh) + " || BEAST " + Stat(b.Beast) + " || OTHER " + Stat(b.Other));
            }
            else
            {
                R.Ok(b.H0.Attack == hAtk && b.H0.RangedAttack == hRng && b.Inf.Attack == eAtk[0] && b.Inf.RangedAttack == eRng[0] && b.H0.TempBuffs.Count == 1 && b.Inf.TempBuffs.Count == 1 && b.Veh.TempBuffs.Count == 0, "pos.Grisly.afterCasterEndTurn.ptsStillActive", "H0 " + Stat(b.H0) + " || INF " + Stat(b.Inf));
            }
            BeginAndPump(b.Ctx);
            R.Ok(b.Ctx.Active == 1, "pos." + id + ".opponentTurnStart.activeStill1", "active=" + b.Ctx.Active);
            if (ExpectedExpiry[k][0] == 1)
            {
                bool stillBack = b.H0.Attack == hAtk0 && b.H0.RangedAttack == hRng0 && b.H0.Health == hHp0 && b.H0.MaxHealth == hMhp0 && b.H0.TempBuffs.Count == 0 && b.Inf.Attack == baseAtk[0] && b.Inf.RangedAttack == baseRng[0] && b.Inf.TempBuffs.Count == 0 && b.Veh.TempBuffs.Count == 0;
                R.Ok(stillBack, "pos." + id + ".opponentStart.staysExpired", "H0 " + Stat(b.H0) + " || INF " + Stat(b.Inf));
            }
            else
            {
                R.Ok(b.H0.Attack == hAtk && b.H0.RangedAttack == hRng && b.H0.TempBuffs.Count == 1 && b.Inf.Attack == eAtk[0] && b.Inf.RangedAttack == eRng[0] && b.Inf.TempBuffs.Count == 1, "pos.Grisly.opponentStart.ptsStillActive", "H0 " + Stat(b.H0) + " || INF " + Stat(b.Inf));
            }
            EndAndPump(b.Ctx);
            if (ExpectedExpiry[k][0] == 1)
            {
                R.Ok(b.H0.Attack == hAtk0 && b.H0.RangedAttack == hRng0 && b.H0.TempBuffs.Count == 0 && b.Inf.Attack == baseAtk[0] && b.Inf.TempBuffs.Count == 0 && b.Veh.Attack == baseAtk[1], "pos." + id + ".opponentEnd.staysExpired", "H0 " + Stat(b.H0) + " || INF " + Stat(b.Inf));
            }
            else
            {
                R.Ok(b.H0.Attack == hAtk && b.H0.RangedAttack == hRng && b.H0.TempBuffs.Count == 1 && b.H0.Health == hHp && b.H0.MaxHealth == hMhp
                    && b.Inf.Attack == eAtk[0] && b.Inf.RangedAttack == eRng[0] && b.Inf.TempBuffs.Count == 1 && b.Inf.Health == eHp[0] && b.Inf.MaxHealth == eMhp[0], "pos.Grisly.opponentEnd.ptsStillActive.permanentHealthStill", "H0 " + Stat(b.H0) + " || INF " + Stat(b.Inf));
            }
            BeginAndPump(b.Ctx);
            if (ExpectedExpiry[k][0] == 1)
            {
                bool allBack = b.H0.Attack == hAtk0 && b.H0.RangedAttack == hRng0 && b.H0.Armor == hArm0 && b.H0.Health == hHp0 && b.H0.MaxHealth == hMhp0 && b.H0.TempBuffs.Count == 0
                    && b.Inf.Attack == baseAtk[0] && b.Inf.RangedAttack == baseRng[0] && b.Inf.Health == baseHp[0] && b.Inf.MaxHealth == baseMhp[0] && b.Inf.TempBuffs.Count == 0
                    && b.Veh.Attack == baseAtk[1] && b.Veh.RangedAttack == baseRng[1] && b.Veh.TempBuffs.Count == 0 && b.Beast.Attack == baseAtk[2] && b.Beast.RangedAttack == baseRng[2] && b.Beast.TempBuffs.Count == 0
                    && b.Other.Attack == baseAtk[3] && b.Other.RangedAttack == baseRng[3] && b.Other.TempBuffs.Count == 0;
                R.Ok(allBack, "pos." + id + ".fullRound.backAtCasterTurnStart.allTimedRevertedToBaseline", BoardSig(b));
            }
            else
            {
                // PTS 在自己的下个回合开始撤：攻/远/临时回基线，永久生命增量保留
                R.Ok(b.H0.Attack == hAtk0 && b.H0.RangedAttack == hRng0 && b.H0.Armor == hArm0 && b.H0.TempBuffs.Count == 0 && b.H0.Health == hHp && b.H0.MaxHealth == hMhp
                    && b.Inf.Attack == baseAtk[0] && b.Inf.RangedAttack == baseRng[0] && b.Inf.TempBuffs.Count == 0 && b.Inf.Health == eHp[0] && b.Inf.MaxHealth == eMhp[0]
                    && b.Veh.Health == baseHp[1] && b.Veh.MaxHealth == baseMhp[1] && b.Veh.TempBuffs.Count == 0 && b.Beast.Health == baseHp[2] && b.Other.Health == baseHp[3] && b.Other.TempBuffs.Count == 0, "pos.Grisly.fullRound.ptsRevertedAtOwnNextStart.permanentHealthKept.othersBaseline", "H0 " + Stat(b.H0) + " || INF " + Stat(b.Inf) + " || VEH " + Stat(b.Veh) + " || BEAST " + Stat(b.Beast) + " || OTHER " + Stat(b.Other));
            }
            R.Ok(Exec == 1 && Steps == n && Buffed == expBuffed && Declined == 0 && Drift == 0 && Rich(b.H1) + " || " + Rich(b.Foe) == enemySig && Rich(b.Rem) == remBefore, "pos." + id + ".fullRound.countersUnchanged.enemyRemnantUntouched", Counters());
        }
        ResetMine();
    }

    // ==================================================================================================
    //  EDGE
    // ==================================================================================================
    static void EdgePermanentPersists(OwnerAssertReporter R, List<CardDef> pool)
    {
        for (int k = 0; k < ExpectedIds.Length; k++)
        {
            bool anyTimed = false; for (int i = 0; i < ExpectedRows[k]; i++) if (ExpectedExpiry[k][i] != 0) anyTimed = true;
            if (anyTimed) continue;
            ResetMine();
            string id = ExpectedIds[k]; var b = StdBoard(pool, seed: SeedBase + 1000 + k); var card = Get(pool, id);
            int code = PlayFromHand(b.Ctx, card, ExpectedTargetSlot[k]);
            string after = BoardSig(b); int ri = b.Ctx.RandomNumbersIndex;
            EndAndPump(b.Ctx); BeginAndPump(b.Ctx); EndAndPump(b.Ctx); BeginAndPump(b.Ctx);
            R.Ok(code == RuleCodes.OK && BoardSig(b) == after && b.Ctx.RandomNumbersIndex == ri && Exec == 1 && Steps == ExpectedRows[k] && Buffed == ExpectedBuffedStd[k] && Declined == 0 && Drift == 0, "edge.permanent." + id + ".survivesFullRound.unchanged", "code=" + code + " " + Counters() + " diff=" + (BoardSig(b) == after ? "none" : BoardSig(b)));
            ResetMine();
        }
    }

    static void EdgeTa30DormantFiltersIgnored(OwnerAssertReporter R, List<CardDef> pool)
    {
        // (a) Ramshackle：truth ta30 带 friendlyUnits/includeMinions/keywordFilter=10/maxTargets=1（休眠镜像）。直调给非载具 Infantry 仍只 buff chosen；场上另有载具也不裁不掷。
        ResetMine();
        {
            var b = StdBoard(pool, SeedBase + 1101); var card = Get(pool, "98d3c65702746b04baf7f5ead1a9e507");
            string sVeh = Stat(b.Veh), sBeast = Stat(b.Beast), sOther = Stat(b.Other), sH0 = Stat(b.H0), sEn = Rich(b.Foe); int ri0 = b.Ctx.RandomNumbersIndex;
            int fired; bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(b.Ctx, 0, card, b.Inf, out fired);
            R.Ok(claimed && fired == 1 && b.Inf.MaxHealth == 9 && b.Inf.Health == 9 && Stat(b.Veh) == sVeh && Stat(b.Beast) == sBeast && Stat(b.Other) == sOther && Stat(b.H0) == sH0 && Rich(b.Foe) == sEn, "edge.Ramshackle.directChosenNonVehicleInfantry.onlyChosenHealth+4.noFilter", "claimed=" + claimed + " fired=" + fired + " INF " + Stat(b.Inf) + " VEH " + Stat(b.Veh));
            R.Ok(b.Ctx.RandomNumbersIndex == ri0 && Exec == 1 && Steps == 1 && Buffed == 1 && Declined == 0 && Drift == 0, "edge.Ramshackle.ta30MaxTargets1NoCutNoRng.counters", Counters() + " rng=" + b.Ctx.RandomNumbersIndex + "/" + ri0);
        }
        // (b) Follower of Gork：truth ta30 带 friendlyUnits/includeMinions 镜像。直调给督军（非部队）仍只 buff chosen；其它友方/敌方不动。
        ResetMine();
        {
            var b = StdBoard(pool, SeedBase + 1102); var card = Get(pool, "6ba4b132d24528844a86304f8ce67833");
            string sInf = Stat(b.Inf), sVeh = Stat(b.Veh); int h0a = b.H0.Attack, h0h = b.H0.Health, h0m = b.H0.MaxHealth; int ri0 = b.Ctx.RandomNumbersIndex;
            int fired; bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(b.Ctx, 0, card, b.H0, out fired);
            R.Ok(claimed && fired == 1 && b.H0.Attack == h0a + 2 && b.H0.Health == h0h + 2 && b.H0.MaxHealth == h0m + 2 && Stat(b.Inf) == sInf && Stat(b.Veh) == sVeh && b.Ctx.RandomNumbersIndex == ri0, "edge.FollowerOfGork.directChosenWarlord.onlyChosen+2atk+2hp.includeMinionsMirrorDormant", "claimed=" + claimed + " fired=" + fired + " H0 " + Stat(b.H0));
            R.Ok(Exec == 1 && Steps == 1 && Buffed == 1 && Drift == 0, "edge.FollowerOfGork.counters", Counters());
        }
        // (c) 普通 ta30 直调给敌方单位：GetTargets ta30 不筛只放 chosen（与 v6 既有 ta30 口径一致）；只 chosen 变。
        ResetMine();
        {
            var b = StdBoard(pool, SeedBase + 1103); var card = Get(pool, "aa45079b714e3ff498549e533c5954a1");
            string sInf = Stat(b.Inf), sH0 = Stat(b.H0); int fa0 = b.Foe.Attack;
            int fired; bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(b.Ctx, 0, card, b.Foe, out fired);
            R.Ok(claimed && fired == 1 && b.Foe.Attack == fa0 + 2 && Stat(b.Inf) == sInf && Stat(b.H0) == sH0, "edge.Xylocil.directEnemyChosen.ta30OnlyPutsChosen", "claimed=" + claimed + " fired=" + fired + " FOE " + Stat(b.Foe));
        }
        // (d) ta30 直调 chosen=null：合法空表 ⇒ Exec1 Steps1 Buffed0 Declined1 fired0，零状态零 RNG，无失败标记。
        ResetMine();
        {
            var b = StdBoard(pool, SeedBase + 1104); var card = Get(pool, "9215799995ff7a941b14737e27021032");
            string before = BoardSig(b); int ri0 = b.Ctx.RandomNumbersIndex, ev0 = b.Ctx.Events.Count;
            int fired; bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(b.Ctx, 0, card, null, out fired);
            R.Ok(claimed && fired == 0 && Exec == 1 && Steps == 1 && Buffed == 0 && Declined == 1 && Applied == 0 && Stunned == 0 && Drift == 0 && BoardSig(b) == before && b.Ctx.RandomNumbersIndex == ri0 && CountLog(b.Ctx, ev0, "原子引擎[") == 2 && CountLog(b.Ctx, ev0, "✗未生效") == 0, "edge.Shivversplint.directNullChosen.emptyTable.exec1.declined1", Counters() + " claimed=" + claimed + " fired=" + fired + " " + Tail(b.Ctx, ev0, 6));
        }
        ResetMine();
    }

    static void EdgeDeadAndNoMinions(OwnerAssertReporter R, List<CardDef> pool)
    {
        // (a) GOF33 ta10：残骸、已死、敌方、敌方督军都不在目标表；只有 H0 + 4 个存活非残骸友方部队。
        ResetMine();
        {
            var b = StdBoard(pool, SeedBase + 1201, withRemnant: true, withDead: true); var card = Get(pool, "GOF33");
            var dead = b.Ctx.Players[0].Board[6];
            if (dead == null) { R.Ok(false, "edge.dead.setup", "null"); }
            else
            {
                string sDead = Rich(dead), sRem = Rich(b.Rem), sEn = Rich(b.Foe), sH1 = Rich(b.H1); int ev0 = b.Ctx.Events.Count;
                int code = PlayFromHand(b.Ctx, card, -1);
                R.Ok(code == RuleCodes.OK && Rich(dead) == sDead && Rich(b.Rem) == sRem && Rich(b.Foe) == sEn && Rich(b.H1) == sH1 && b.Inf.MaxHealth == 7 && b.Veh.MaxHealth == 8 && b.Beast.MaxHealth == 6 && b.Other.MaxHealth == 5 && b.H0.MaxHealth == 42, "edge.GOF33.deadAndRemnantEnemyExcluded.livingFriendlyHeroMinions+2hp", "dead=" + Rich(dead) + " rem=" + Rich(b.Rem) + " inf=" + Stat(b.Inf));
                R.Ok(Exec == 1 && Steps == 1 && Buffed == 5 && Declined == 0 && Applied == 0 && Stunned == 0 && Drift == 0, "edge.GOF33.deadExcluded.countersBuffed5", Counters());
            }
        }
        // (b) Paragon：只有友方部队吃；盘面没有任何友方部队 ⇒ 合法 0 目标 Exec1 Steps1 Buffed0 Declined1，不误 buff 督军/敌方。
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 1202); var h0 = ctx.Players[0].Warlord; var h1 = ctx.Players[1].Warlord; var foe = PlaceReady(ctx, 1, 0, FakeUnit("B503_PAR_FOE", 2, 5, 1, KwInf)); var card = Get(pool, "7693f2b21b2f85644b739da990bc2216");
            string before = Rich(h0) + " || " + Rich(h1) + " || " + Rich(foe); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count;
            int code = PlayFromHand(ctx, card, -1);
            R.Ok(code == RuleCodes.OK && ctx.Players[0].Hand.Count == 0 && Rich(h0) + " || " + Rich(h1) + " || " + Rich(foe) == before && ctx.RandomNumbersIndex == ri0, "edge.Paragon.noFriendlyMinions.legalZeroTargets.zeroState", "code=" + code + " state=" + Rich(h0) + " " + Rich(foe));
            R.Ok(Exec == 1 && Steps == 1 && Buffed == 0 && Declined == 1 && Applied == 0 && Stunned == 0 && Drift == 0 && CountLog(ctx, ev0, "原子引擎[") == 2 && CountLog(ctx, ev0, "生效 0/0 个目标（目标表为空）") == 1 && CountLog(ctx, ev0, "declined=1") == 1, "edge.Paragon.noFriendlyMinions.exec1.steps1.buffed0.declined1", Counters() + " " + Tail(ctx, ev0, 6));
        }
        // (c) Grisly Feast：无友方 Infantry（只有督军+载具+野兽）⇒ row0 督军 PTS+1、row2 督军永久+1；row1/3 空表；Buffed2（非4），Declined0。
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 1203); var h0 = ctx.Players[0].Warlord; var veh = PlaceReady(ctx, 0, 0, FakeUnit("B503_GF_VEH", 4, 6, 3, KwVeh)); var beast = PlaceReady(ctx, 0, 1, FakeUnit("B503_GF_BEAST", 2, 4, 1, KwBeast)); var card = Get(pool, "b3735ef3d1408d544b0947e31f898e20");
            int h0atk = h0.Attack, h0rng = h0.RangedAttack, h0hp = h0.Health, h0mhp = h0.MaxHealth, vehA = veh.Attack, beA = beast.Attack; int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count;
            int code = PlayFromHand(ctx, card, -1);
            R.Ok(code == RuleCodes.OK && h0.Attack == h0atk + 1 && h0.RangedAttack == h0rng && h0.Health == h0hp + 1 && h0.MaxHealth == h0mhp + 1 && h0.TempBuffs.Count == 1 && CountTempNamed(h0, "attack", 1, 0, true) == 1 && veh.Attack == vehA && beast.Attack == beA && veh.TempBuffs.Count == 0 && beast.TempBuffs.Count == 0 && ctx.RandomNumbersIndex == ri0, "edge.Grisly.noInfantry.onlyHeroRowsHit.vehicleBeastUntouched", "H0 " + Rich(h0) + " || VEH " + Stat(veh) + " || BEAST " + Stat(beast));
            R.Ok(Exec == 1 && Steps == 4 && Buffed == 2 && Declined == 0 && Drift == 0 && CountLog(ctx, ev0, "原子引擎[") == 5 && CountLog(ctx, ev0, "生效 1/1 个目标") == 2 && CountLog(ctx, ev0, "生效 0/0 个目标（目标表为空）") == 2, "edge.Grisly.noInfantry.steps4.buffed2.declined0.mixedRowHits", Counters() + " " + Tail(ctx, ev0, 8));
            EndAndPump(ctx);
            R.Ok(h0.Attack == h0atk + 1 && h0.Health == h0hp + 1 && h0.MaxHealth == h0mhp + 1 && h0.TempBuffs.Count == 1, "edge.Grisly.noInfantry.afterCasterEnd.ptsStill", Rich(h0));
            BeginAndPump(ctx); EndAndPump(ctx);
            R.Ok(h0.Attack == h0atk + 1 && h0.TempBuffs.Count == 1, "edge.Grisly.noInfantry.opponentRound.ptsStill", Rich(h0));
            BeginAndPump(ctx);
            R.Ok(h0.Attack == h0atk && h0.TempBuffs.Count == 0 && h0.Health == h0hp + 1 && h0.MaxHealth == h0mhp + 1, "edge.Grisly.noInfantry.ownNextStart.ptsReverted.permanentKept", Rich(h0));
        }
        ResetMine();
    }

    static void EdgeStackAndMixedTiming(OwnerAssertReporter R, List<CardDef> pool)
    {
        // (a) 永久重复施放叠加：Xylocil 同局同目标两次 → 近战 +4（每次 +2）。
        ResetMine();
        {
            var b = StdBoard(pool, SeedBase + 1301); var card = Get(pool, "aa45079b714e3ff498549e533c5954a1"); int a0 = b.Inf.Attack;
            int c1 = PlayFromHand(b.Ctx, card, 0); int atk1 = b.Inf.Attack; int c2 = PlayFromHand(b.Ctx, card, 0);
            R.Ok(c1 == RuleCodes.OK && c2 == RuleCodes.OK && atk1 == a0 + 2 && b.Inf.Attack == a0 + 4 && b.Veh.Attack == 4 && b.H0.Attack == 0, "edge.Xylocil.repeatCastPermanentStacks.attack+2→+4.othersUntouched", "atk " + a0 + "→" + atk1 + "→" + b.Inf.Attack);
            R.Ok(Exec == 2 && Steps == 2 && Buffed == 2 && Declined == 0 && Drift == 0, "edge.Xylocil.repeat.counters.exec2.buffed2", Counters());
        }
        // (b) 限时同回合重复施放：GOF45 两次 → 每个目标两条 attack TempBuff、Attack+4；EndTurn 全部撤回基线。
        ResetMine();
        {
            var b = StdBoard(pool, SeedBase + 1302); var card = Get(pool, "GOF45"); int h0a = b.H0.Attack, ha = b.Inf.Attack, h0hp = b.H0.Health, mhp = b.Inf.MaxHealth; int ri0 = b.Ctx.RandomNumbersIndex;
            int c1 = PlayFromHand(b.Ctx, card, -1); int c2 = PlayFromHand(b.Ctx, card, -1);
            R.Ok(c1 == RuleCodes.OK && c2 == RuleCodes.OK && b.H0.Attack == h0a + 4 && b.H0.TempBuffs.Count == 2 && CountTempNamed(b.H0, "attack", 2, 0, false) == 2 && b.Inf.Attack == ha + 4 && b.Inf.TempBuffs.Count == 2 && b.Veh.Attack == 8 && b.Beast.Attack == 6 && b.Other.Attack == 5 && b.H0.Health == h0hp && b.Inf.MaxHealth == mhp && b.Ctx.RandomNumbersIndex == ri0, "edge.GOF45.repeatSameTurn.stacksTwoTempBuffs.attack+4", "H0 " + Rich(b.H0) + " || INF " + Rich(b.Inf));
            R.Ok(Exec == 2 && Steps == 2 && Buffed == 10 && Declined == 0 && Drift == 0, "edge.GOF45.repeat.counters.exec2.steps2.buffed10", Counters());
            EndAndPump(b.Ctx);
            R.Ok(b.H0.Attack == h0a && b.H0.TempBuffs.Count == 0 && b.Inf.Attack == ha && b.Inf.TempBuffs.Count == 0 && b.Veh.Attack == 4 && b.Beast.Attack == 2 && b.Other.Attack == 1 && b.H0.Health == h0hp && b.Inf.MaxHealth == mhp, "edge.GOF45.repeat.endTurn.bothLayersRevertedToBaseline", "H0 " + Rich(b.H0) + " || INF " + Rich(b.Inf));
        }
        // (c) 同回合双时限落到同一目标：先 Paragon（EOT 近战+1 远程+1 给友方部队）再 Grisly Feast（PTS 近战+1+永久生命+1 给督军/Infantry）。
        ResetMine();
        {
            var b = StdBoard(pool, SeedBase + 1303); var par = Get(pool, "7693f2b21b2f85644b739da990bc2216"); var feast = Get(pool, "b3735ef3d1408d544b0947e31f898e20");
            int h0a = b.H0.Attack, h0rng = b.H0.RangedAttack, h0hp = b.H0.Health, h0mhp = b.H0.MaxHealth;
            int ia = b.Inf.Attack, ir = b.Inf.RangedAttack, ih = b.Inf.Health, im = b.Inf.MaxHealth;
            int va = b.Veh.Attack, vr = b.Veh.RangedAttack, ba = b.Beast.Attack, br = b.Beast.RangedAttack, oa = b.Other.Attack, othR = b.Other.RangedAttack;
            int ri0 = b.Ctx.RandomNumbersIndex;
            int c1 = PlayFromHand(b.Ctx, par, -1); int c2 = PlayFromHand(b.Ctx, feast, -1);
            R.Ok(c1 == RuleCodes.OK && c2 == RuleCodes.OK && ri0 == b.Ctx.RandomNumbersIndex, "edge.mixedTiming.bothCastsOK.noRng", "codes=" + c1 + "," + c2);
            R.Ok(b.Inf.Attack == ia + 2 && b.Inf.RangedAttack == ir + 1 && b.Inf.TempBuffs.Count == 3 && CountTempNamed(b.Inf, "attack", 1, 0, false) == 1 && CountTempNamed(b.Inf, "ranged", 1, 0, false) == 1 && CountTempNamed(b.Inf, "attack", 1, 0, true) == 1 && b.Inf.Health == ih + 1 && b.Inf.MaxHealth == im + 1, "edge.mixedTiming.infantry.holdsEotMeleeRanged+PtsMelee+PermHealth", Rich(b.Inf));
            R.Ok(b.H0.Attack == h0a + 1 && b.H0.RangedAttack == h0rng && b.H0.TempBuffs.Count == 1 && CountTempNamed(b.H0, "attack", 1, 0, true) == 1 && b.H0.Health == h0hp + 1 && b.H0.MaxHealth == h0mhp + 1, "edge.mixedTiming.hero.onlyPtsMelee+PermHealth", Rich(b.H0));
            R.Ok(b.Veh.Attack == va + 1 && b.Veh.RangedAttack == vr + 1 && b.Veh.TempBuffs.Count == 2 && b.Veh.Health == 6 && b.Veh.MaxHealth == 6 && b.Beast.Attack == ba + 1 && b.Beast.RangedAttack == br + 1 && b.Beast.TempBuffs.Count == 2 && b.Other.Attack == oa + 1 && b.Other.RangedAttack == othR + 1 && b.Other.TempBuffs.Count == 2 && b.Other.Health == 3, "edge.mixedTiming.otherMinions.onlyParagonEot.healthUnchanged", "VEH " + Rich(b.Veh) + " || BEAST " + Rich(b.Beast) + " || OTHER " + Rich(b.Other));
            R.Ok(Exec == 2 && Steps == 5 && Buffed == 8 && Declined == 0 && Drift == 0, "edge.mixedTiming.counters.exec2.steps1+4.buffed4+4", Counters());
            EndAndPump(b.Ctx);
            R.Ok(b.Inf.Attack == ia + 1 && b.Inf.RangedAttack == ir && b.Inf.TempBuffs.Count == 1 && CountTempNamed(b.Inf, "attack", 1, 0, true) == 1 && b.Inf.Health == ih + 1 && b.Inf.MaxHealth == im + 1
                && b.H0.Attack == h0a + 1 && b.H0.TempBuffs.Count == 1 && b.H0.Health == h0hp + 1
                && b.Veh.Attack == va && b.Veh.RangedAttack == vr && b.Veh.TempBuffs.Count == 0 && b.Beast.Attack == ba && b.Beast.RangedAttack == br && b.Beast.TempBuffs.Count == 0 && b.Other.Attack == oa && b.Other.RangedAttack == othR && b.Other.TempBuffs.Count == 0, "edge.mixedTiming.afterCasterEnd.eotLayersRemoved.ptsAndPermanentRemain", "H0 " + Rich(b.H0) + " || INF " + Rich(b.Inf) + " || VEH " + Stat(b.Veh) + " || BEAST " + Stat(b.Beast) + " || OTHER " + Stat(b.Other));
            BeginAndPump(b.Ctx); EndAndPump(b.Ctx);
            R.Ok(b.Inf.Attack == ia + 1 && b.Inf.RangedAttack == ir && b.Inf.TempBuffs.Count == 1 && b.H0.Attack == h0a + 1 && b.H0.TempBuffs.Count == 1 && b.Veh.Attack == va && b.Veh.TempBuffs.Count == 0, "edge.mixedTiming.opponentRound.ptsLayersStillActive", "H0 " + Stat(b.H0) + " || INF " + Stat(b.Inf));
            BeginAndPump(b.Ctx);
            R.Ok(b.Inf.Attack == ia && b.Inf.RangedAttack == ir && b.Inf.TempBuffs.Count == 0 && b.Inf.Health == ih + 1 && b.Inf.MaxHealth == im + 1 && b.H0.Attack == h0a && b.H0.TempBuffs.Count == 0 && b.H0.Health == h0hp + 1 && b.H0.MaxHealth == h0mhp + 1 && b.Veh.Attack == va && b.Veh.TempBuffs.Count == 0, "edge.mixedTiming.ownNextStart.ptsLayersRemoved.permanentHealthRemains", "H0 " + Rich(b.H0) + " || INF " + Rich(b.Inf));
        }
        // (d) 一行多增量只计一次 buffed：Speshul Dose（+3 近战 +1 生命）单目标 → Buffed1（非2），两种属性都到位。
        ResetMine();
        {
            var b = StdBoard(pool, SeedBase + 1304); int code = PlayFromHand(b.Ctx, Get(pool, "d19e8b68aaa9a884781d06697ad237a6"), 0);
            R.Ok(code == RuleCodes.OK && b.Inf.Attack == 6 && b.Inf.Health == 6 && b.Inf.MaxHealth == 6 && Exec == 1 && Steps == 1 && Buffed == 1 && CountLog(b.Ctx, 0, "生效 1/1 个目标") == 1, "edge.multiStatRow.SpeshulDose.oneRowOneTarget.buffed1.not2", Counters() + " INF " + Stat(b.Inf));
        }
        ResetMine();
    }

    static void EdgeSynapseGuard(OwnerAssertReporter R, List<CardDef> pool)
    {
        // ta30：chosen 带突触 ⇒ 直调原子入口整卡让回旧路：false/fired0/零计数/零状态/0 RNG；仅一条让路日志。
        ResetMine();
        {
            var b = StdBoard(pool, SeedBase + 1401); var card = Get(pool, "aa45079b714e3ff498549e533c5954a1"); b.Inf.AddKeyword(KeywordTable.Synapse, 1);
            string before = BoardSig(b); int ri0 = b.Ctx.RandomNumbersIndex, ev0 = b.Ctx.Events.Count; int fired;
            bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(b.Ctx, 0, card, b.Inf, out fired);
            R.Ok(!claimed && fired == 0 && ZeroCounts() && BoardSig(b) == before && b.Ctx.RandomNumbersIndex == ri0 && CountLog(b.Ctx, ev0, "chosen 带突触（Synapse）") == 1 && CountLog(b.Ctx, ev0, "组合步骤 ") == 0, "edge.synapse.ta30ChosenYields.zeroCounts.zeroState", "claimed=" + claimed + " fired=" + fired + " " + Counters() + " " + Tail(b.Ctx, ev0, 4));
        }
        // ta10：任一已解目标（此处友方 Infantry）带突触 ⇒ 同样整卡让路；不先给督军/其它人加任何东西。
        ResetMine();
        {
            var b = StdBoard(pool, SeedBase + 1402); var card = Get(pool, "GOF45"); b.Inf.AddKeyword(KeywordTable.Synapse, 1);
            string before = BoardSig(b); int ri0 = b.Ctx.RandomNumbersIndex, ev0 = b.Ctx.Events.Count; int fired;
            bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(b.Ctx, 0, card, null, out fired);
            R.Ok(!claimed && fired == 0 && ZeroCounts() && BoardSig(b) == before && b.Ctx.RandomNumbersIndex == ri0 && CountLog(b.Ctx, ev0, "目标表含突触（Synapse）单位 B503_INF") == 1 && CountLog(b.Ctx, ev0, "组合步骤 ") == 0, "edge.synapse.ta10ResolvedTargetYieldsBeforeAnyApply.zeroCounts.zeroState", "claimed=" + claimed + " fired=" + fired + " " + Counters() + " " + Tail(b.Ctx, ev0, 4));
        }
        ResetMine();
    }

    // ==================================================================================================
    //  NEG：错入口 / 邻形
    // ==================================================================================================
    static void NegDirectEntrances(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var b = StdBoard(pool, SeedBase + 1901); var chosen = b.Inf;
        string sig = BoardSig(b); int ri0 = b.Ctx.RandomNumbersIndex, ev0 = b.Ctx.Events.Count;
        string[] kws = { "regiment", "penitence", "ecstasy", "ambush" };
        // (a) 11 张都是战术正文路（Keyword=null）：走关键词队列体入口一律 false 零计数零状态零日志零 RNG。
        for (int k = 0; k < ExpectedIds.Length; k++)
        {
            string id = ExpectedIds[k]; var card = Get(pool, id);
            bool any = false; int firedSum = 0;
            var fakeCarrier = new UnitState(b.Ctx.NewInstance(card), false) { Exhausted = false }; fakeCarrier.SetOwnerSeat(0);
            for (int w = 0; w < kws.Length; w++) { int firedK; if (RuleCore.StructuredAtomTryExecuteKeywordForTest(b.Ctx, fakeCarrier, kws[w], chosen, out firedK)) any = true; firedSum += firedK; }
            R.Ok(card != null && !any && firedSum == 0 && ZeroCounts() && BoardSig(b) == sig && b.Ctx.RandomNumbersIndex == ri0 && CountLog(b.Ctx, ev0, "原子引擎[") == 0, "neg.keywordEntry.v10TacticNotClaimed." + id, "any=" + any + " fired=" + firedSum + " " + Counters());
        }
        // (b) 反向：关键词/部队路旧原子计划走战术入口一律 false 零计数零状态。
        string[] units = { "AM25", "EC7", "SOR27", "GSC69", "AM29", "EC5" };
        for (int i = 0; i < units.Length; i++)
        {
            var c = Get(pool, units[i]); int firedT; bool claimedT = RuleCore.StructuredAtomTryExecuteTacticForTest(b.Ctx, 0, c, chosen, out firedT);
            R.Ok(c != null && !claimedT && firedT == 0 && ZeroCounts() && BoardSig(b) == sig && b.Ctx.RandomNumbersIndex == ri0 && CountLog(b.Ctx, ev0, "原子引擎[") == 0, "neg.tacticEntry.rejectsKeywordUnit." + units[i], "claimed=" + claimedT + " fired=" + firedT + " " + Counters());
        }
        // (c) 邻形 / 本族未收编候选 / 其它 owner 战术：v10 不认领，直调战术入口 false 零计数零状态零日志零 RNG。
        //     会话513 最小原位适配：UM37 现由 damage2 新帧 TacticDamageBulk.Damage 正当整卡认领并真结算（正例见 B559），不能再作负例（原在列会真实改血+写日志并级联污染后续条目），原位换仍未收编的真卡 SOR31（B526 拒认环/B532 负例实测 gate=false 快照空）；邻表条数/断言行数不变。v10 谓词面仍不认领 UM37。
        //     会话514 最小原位适配：GOF99 现由 damage2b 新帧 trigger0_tactic_atom_mix 正当认领并真结算（kinds=TacticDamageBulk.Damage/LineA.RemoveTrait，正例见 B562），移出负向邻表（原在列会真改状态并级联污染后续邻例及 invalidOwner）；SOR31 已在列，原位换仍未被任何 owner 认领的真卡 SOR48（B526 拒认环成员：abilities=2/maxTargets=3 非单 ability 帧形，实测零计数零状态），邻表条数/断言行数不变。
        // 会话515 最小原位适配：GOF36(Scrag ’Em) 现由 buffothers3 新帧 trigger0_tactic_buffothers3_bulk 正当整卡认领并真结算（kinds=BuffOthers3.AddTrait/BuffOthers3.AddTrait；正例见 B566），移出本 v10 负向邻表（原在列会真结算并级联污染后续邻例及 invalidOwner±）；SOR31/SOR48 已在列，原位换仍未收编真卡 SAU58（B513 负例实测未认领、零计数零状态），邻表条数/断言行数不变。
        string[] neighbors =
        {
            "BL39", "BL40", "GOF4", "GOF74", "GOF85", "TL68", "UM80", "SOR54", "SOR56", "ASH64", "33eabec155f628440a426a4ba480ec24",
            "AM14", "AM37", "EC23", "EC56", "EC57", "DA70", "SAU32", "SAU4", "SOR19", "SOR7", "TAU70", "TL15", "TL75", "UM3", "GOF12", "GOF82", "TAU34", "GOF17", "GSC32", "BL12",
            "GOF100", "SOR31", "SOR8", "SW43", "GOF38", "BL42", "AM53", "TL31", "UM41", "GSC43", "TAU49", "BL50", "GOF34", "ASH63", "SOR48", "GOF31", "GOF43",
            "GOF52", "SW56", "GSC45", "GSC72", "TAU42", "GOF60", "DA24", "AM67", "UM72",
        };
        for (int i = 0; i < neighbors.Length; i++)
        {
            var c = Get(pool, neighbors[i]); int firedT = 0; bool claimedT = false;
            if (c != null) claimedT = RuleCore.StructuredAtomTryExecuteTacticForTest(b.Ctx, 0, c, chosen, out firedT);
            R.Ok(c != null && !claimedT && firedT == 0 && ZeroCounts() && BoardSig(b) == sig && b.Ctx.RandomNumbersIndex == ri0 && CountLog(b.Ctx, ev0, "原子引擎[") == 0 && !RuleCore.StructuredAtomOwnsPositiveStatsTacticForTest(c), "neg.tacticEntry.v10NotOursNeighbour." + neighbors[i], c == null ? "missing" : "claimed=" + claimedT + " fired=" + firedT + " " + Counters());
        }
        // (d) owner 非法（2 / -1）：直调战术入口 false 零计数零状态零日志零 RNG。
        int[] badOwners = { 2, -1 };
        for (int i = 0; i < badOwners.Length; i++)
        {
            int firedBad; bool claimedBad = RuleCore.StructuredAtomTryExecuteTacticForTest(b.Ctx, badOwners[i], Get(pool, "GOF45"), chosen, out firedBad);
            R.Ok(!claimedBad && firedBad == 0 && ZeroCounts() && BoardSig(b) == sig && b.Ctx.RandomNumbersIndex == ri0 && CountLog(b.Ctx, ev0, "原子引擎[") == 0, "neg.tacticEntry.invalidOwner" + badOwners[i] + ".rejected", "claimed=" + claimedBad + " fired=" + firedBad + " " + Counters());
        }
        ResetMine();
    }

    // ==================================================================================================
    //  NEG：运行期投影漂移（Drift+1 整卡回落 → 还原后重新认领）
    // ==================================================================================================
    delegate Action RuntimeMut(CardDef c);
    delegate Action TruthMut(CardAbilitiesTruth.CardDto tc);

    static CardDatabase.AbilityBuffSpec BuffOf(CardDef c, int lg) { var bs = CardDatabase.AbilityBuffsOf(c); if (bs != null) for (int i = 0; i < bs.Count; i++) if (bs[i] != null && bs[i].Lg == lg) return bs[i]; return null; }
    static CardDef.CountSetSpec CritOf(CardDef c, int lg) { return c.AbilityTargetCriteriaAt(0, lg); }
    static readonly FieldInfo AbilityBuffsField = typeof(CardDatabase).GetField("_abilityBuffsById", BindingFlags.NonPublic | BindingFlags.Static);
    static readonly FieldInfo ConditionsField = typeof(CardDef).GetField("_conditions", BindingFlags.NonPublic | BindingFlags.Instance);
    static readonly FieldInfo LevelDictField = typeof(CardDef).GetField("_abilityLevelCriteria", BindingFlags.NonPublic | BindingFlags.Instance);
    static readonly FieldInfo ActingDictField = typeof(CardDef).GetField("_abilityActingCriteria", BindingFlags.NonPublic | BindingFlags.Instance);

    static RuntimeMut RM_Row(int i, string field, int v)
    {
        return c => { var r = c.TriggerAbilityRowsOf(0)[i]; var fi = typeof(CardDef.TriggerAbilityIndexSpec).GetField(field); int old = (int)fi.GetValue(r); fi.SetValue(r, v); return () => fi.SetValue(r, old); };
    }
    static RuntimeMut RM_Index(int i, string field, int v)
    {
        return c => { var r = c.TriggerAbilityIndices[i]; var fi = typeof(CardDef.TriggerAbilityIndexSpec).GetField(field); int old = (int)fi.GetValue(r); fi.SetValue(r, v); return () => fi.SetValue(r, old); };
    }
    static RuntimeMut RM_BuffInt(int lg, string field, int v)
    {
        return c => { var b = BuffOf(c, lg); var fi = typeof(CardDatabase.AbilityBuffSpec).GetField(field); int old = (int)fi.GetValue(b); fi.SetValue(b, v); return () => fi.SetValue(b, old); };
    }
    static RuntimeMut RM_BuffStr(int lg, string field, string v)
    {
        return c => { var b = BuffOf(c, lg); var fi = typeof(CardDatabase.AbilityBuffSpec).GetField(field); string old = (string)fi.GetValue(b); fi.SetValue(b, v); return () => fi.SetValue(b, old); };
    }
    static RuntimeMut RM_Crit(int lg, string field, int v)
    {
        return c => { var s = CritOf(c, lg); var fi = typeof(CardDef.CountSetSpec).GetField(field); int old = (int)fi.GetValue(s); fi.SetValue(s, v); return () => fi.SetValue(s, old); };
    }
    static RuntimeMut RM_CritArr(int lg, string field, string[] v)
    {
        return c => { var s = CritOf(c, lg); var fi = typeof(CardDef.CountSetSpec).GetField(field); var old = (string[])fi.GetValue(s); fi.SetValue(s, v); return () => fi.SetValue(s, old); };
    }
    static RuntimeMut RM_Dmg(int lg, string field, int v)
    {
        return c => { var d = c.AbilityDamageAt(0, lg); var fi = typeof(CardDef.AbilityDamageSpec).GetField(field); int old = (int)fi.GetValue(d); fi.SetValue(d, v); return () => fi.SetValue(d, old); };
    }
    static RuntimeMut RM_SummonInt(int lg, string field, int v)
    {
        return c => { var s = c.AbilitySummonAt(0, lg); var fi = typeof(CardDef.AbilitySummonSpec).GetField(field); int old = (int)fi.GetValue(s); fi.SetValue(s, v); return () => fi.SetValue(s, old); };
    }
    static RuntimeMut RM_SummonIds(int lg, string[] v)
    {
        return c => { var s = c.AbilitySummonAt(0, lg); var old = s.UnitsToSummon; s.UnitsToSummon = v; return () => s.UnitsToSummon = old; };
    }
    static RuntimeMut RM_Targeted(int v)
    {
        return c => { var pi = typeof(CardDef).GetProperty("Targeted"); var set = pi.GetSetMethod(true); int old = c.Targeted; set.Invoke(c, new object[] { v }); return () => set.Invoke(c, new object[] { old }); };
    }
    static RuntimeMut RM_BuffMapReplace(CardDatabase.AbilityBuffSpec[] rows)
    {
        return c =>
        {
            if (AbilityBuffsField == null) throw new InvalidOperationException("CardDatabase._abilityBuffsById not found");
            var map = (Dictionary<string, CardDatabase.AbilityBuffSpec[]>)AbilityBuffsField.GetValue(null);
            CardDatabase.AbilityBuffSpec[] old; bool had = map.TryGetValue(c.Id, out old);
            map[c.Id] = rows;
            return () => { if (had) map[c.Id] = old; else map.Remove(c.Id); };
        };
    }
    static RuntimeMut RM_HealInject() { return c => { c.AttachAbilityHeal(new[] { new CardDef.AbilityHealSpec { Ab = 0, Lg = 0, Min = 1, Max = 1, ValueOptions = 0 } }); return () => c.AttachAbilityHeal(new CardDef.AbilityHealSpec[0]); }; }
    static RuntimeMut RM_ManaInject() { return c => { c.AttachAbilityManaBuff(new[] { new CardDef.AbilityManaBuffSpec { Ab = 0, Lg = 0, ManaAmount = 1, FriendlyPlayer = 1 } }); return () => c.AttachAbilityManaBuff(new CardDef.AbilityManaBuffSpec[0]); }; }
    static RuntimeMut RM_LevelInject()
    {
        return c => { var d = (Dictionary<int, CardDef.CountSetSpec>)LevelDictField.GetValue(c); d[0] = new CardDef.CountSetSpec { PlayerTurn = -1, TargetsAffected = 10, FriendlyUnits = 1, IncludeMinions = 1 }; return () => d.Remove(0); };
    }
    static RuntimeMut RM_ActingInject()
    {
        return c => { var d = (Dictionary<int, CardDef.CountSetSpec>)ActingDictField.GetValue(c); d[1] = new CardDef.CountSetSpec { PlayerTurn = -1, TargetsAffected = 10, FriendlyUnits = 1, IncludeMinions = 1 }; return () => d.Remove(1); };
    }
    static RuntimeMut RM_CondAdd()
    {
        return c => { var list = (List<CardDef.ConditionSpec>)ConditionsField.GetValue(c); list.Add(new CardDef.ConditionSpec { Ability = -3, Logic = -1, Role = "cardtarget", Condition = 276, Name = "isBattlesuitOrVehicle", Exclude = false, CountOption = -1, StatOption = -1, ReferenceValue = -1 }); return () => list.RemoveAt(list.Count - 1); };
    }

    static string IdOfCase(string name)
    {
        string p = name.Substring(0, name.IndexOf('_'));
        if (p == "DeployAnchors") return "507f79fa60945d04e93fe806aca912b7";
        if (p == "Ramshackle") return "98d3c65702746b04baf7f5ead1a9e507";
        if (p == "Follower") return "6ba4b132d24528844a86304f8ce67833";
        if (p == "Paragon") return "7693f2b21b2f85644b739da990bc2216";
        if (p == "Skorflense") return "4eec3b13d157dae48b14ed412169e692";
        if (p == "Speshul" || p == "SpeshulDose") return "d19e8b68aaa9a884781d06697ad237a6";
        if (p == "Grisly") return "b3735ef3d1408d544b0947e31f898e20";
        return p;
    }

    static void RuntimeDriftCase(OwnerAssertReporter R, List<CardDef> pool, int seed, string name, string id, RuntimeMut mutate)
    {
        ResetMine();
        var ctx = Ctx(pool, seed);
        var chosen = PlaceReady(ctx, 0, 0, FakeUnit("B503_RD_CHOSEN", 3, 5, 1, KwInf)); var foe = PlaceReady(ctx, 1, 0, FakeUnit("B503_RD_FOE", 2, 5, 1, KwInf));
        var h0 = ctx.Players[0].Warlord; var h1 = ctx.Players[1].Warlord; var card = Get(pool, id);
        if (chosen == null || foe == null || h0 == null || h1 == null || card == null) { R.Ok(false, "neg.runtimeDrift." + name + ".setup", "null id=" + id); return; }
        string before = Rich(h0) + " || " + Rich(chosen) + " || " + Rich(h1) + " || " + Rich(foe); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count;
        bool claimed = false; int fired = 0; string why = ""; string err = null; Action undo = null;
        try { undo = mutate(card); if (undo == null) throw new InvalidOperationException("mutate returned null undo"); claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, card, chosen, out fired); why = Counters(); }
        catch (Exception e) { err = e.GetType().Name + ": " + e.Message; }
        finally { if (undo != null) try { undo(); } catch (Exception e2) { err = (err ?? "") + " restore:" + e2.Message; } }
        string after = Rich(h0) + " || " + Rich(chosen) + " || " + Rich(h1) + " || " + Rich(foe);
        R.Ok(err == null && !claimed && fired == 0 && Exec == 0 && Steps == 0 && Applied == 0 && Stunned == 0 && Buffed == 0 && Declined == 0 && Drift == 1 && after == before && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[") == 0, "neg.runtimeDrift." + name, "err=" + (err ?? "-") + " claimed=" + claimed + " fired=" + fired + " " + why + " state=" + after);
        bool restored = RuleCore.StructuredAtomOwnsPositiveStatsTacticForTest(card);
        R.Ok(restored && Drift == 1 && Exec == 0 && Steps == 0 && Buffed == 0 && Declined == 0 && after == before, "neg.runtimeDrift." + name + ".restoredCompilesAgain", Counters());
    }

    static void NegRuntimeDrift(OwnerAssertReporter R, List<CardDef> pool)
    {
        int s = SeedBase + 2000;
        var cases = new List<KeyValuePair<string, RuntimeMut>>();
        Action<string, RuntimeMut> add = (name, mut) => cases.Add(new KeyValuePair<string, RuntimeMut>(name, mut));
        // ── 整卡头 Targeted：逐卡 0↔1 翻转 ──
        for (int k = 0; k < ExpectedIds.Length; k++) add(ExpectedIds[k] + "_targetedFlip", RM_Targeted(1 - ExpectedTargeted[k]));
        // ── trigger 行 / 索引：逐卡 row0 六格 {Ca,Ab,Lg,Pa,Trigger,TriggerValue} ──
        for (int k = 0; k < ExpectedIds.Length; k++)
        {
            string id = ExpectedIds[k];
            add(id + "_row0_Ca30to31", RM_Row(0, "Ca", 31));
            add(id + "_row0_Ab0to1", RM_Row(0, "Ab", 1));
            add(id + "_row0_Lg0to1", RM_Row(0, "Lg", 1));
            add(id + "_row0_PaFlip", RM_Row(0, "Pa", ExpectedPa[k] == 0 ? 10 : 0));
            add(id + "_row0_Trigger0to1", RM_Row(0, "Trigger", 1));
            add(id + "_row0_TriggerValue0to1", RM_Row(0, "TriggerValue", 1));
            add(id + "_idx0_Ca30to10", RM_Index(0, "Ca", 10));
        }
        // Grisly Feast 其余行/索引
        add("Grisly_row1_Ca30to31", RM_Row(1, "Ca", 31)); add("Grisly_row2_Lg2to0", RM_Row(2, "Lg", 0)); add("Grisly_row3_Ab0to1", RM_Row(3, "Ab", 1)); add("Grisly_row3_TriggerValue0to1", RM_Row(3, "TriggerValue", 1)); add("Grisly_idx3_Pa0to10", RM_Index(3, "Pa", 10));
        // ── 每卡每行 buff 核心格 ──
        for (int k = 0; k < ExpectedIds.Length; k++)
        {
            string id = ExpectedIds[k]; int n = ExpectedRows[k];
            for (int i = 0; i < n; i++)
            {
                int[] d = ExpectedDeltas[k][i]; int exp = ExpectedExpiry[k][i]; string tag = id + "_buffRow" + i;
                if (d[0] != 0) add(tag + "_MeleeChange+" + d[0] + "to" + (d[0] + 1), RM_BuffInt(i, "MeleeAttackChange", d[0] + 1));
                if (d[1] != 0) add(tag + "_RangeChange+" + d[1] + "to" + (d[1] + 1), RM_BuffInt(i, "RangeAttackChange", d[1] + 1));
                if (d[2] != 0) add(tag + "_ArmourChange+" + d[2] + "to" + (d[2] + 1), RM_BuffInt(i, "ArmourChange", d[2] + 1));
                if (d[3] != 0) add(tag + "_HealthChange+" + d[3] + "to" + (d[3] + 1), RM_BuffInt(i, "HealthChange", d[3] + 1));
                add(tag + "_BuffType1to2", RM_BuffInt(i, "BuffType", 2));
                add(tag + "_LgToOther", RM_BuffInt(i, "Lg", n == 1 ? 1 : (i + 1) % n));
                add(tag + "_Ab0to1", RM_BuffInt(i, "Ab", 1));
                if (exp == 0) add(tag + "_PermUntilEot0to1", RM_BuffInt(i, "UntilEndOfTurn", 1));
                else if (exp == 1) { add(tag + "_EotUntil1to0", RM_BuffInt(i, "UntilEndOfTurn", 0)); add(tag + "_EotPlusPts0to1", RM_BuffInt(i, "UntilPlayerTurnStart", 1)); }
                else { add(tag + "_PtsUntil1to0", RM_BuffInt(i, "UntilPlayerTurnStart", 0)); add(tag + "_PtsPlusEot0to1", RM_BuffInt(i, "UntilEndOfTurn", 1)); }
            }
        }
        // ── 代表性整行 buff 字段全表（Speshul Dose 永久 +3/+1；GOF45 限时）──
        string G = "GOF45";
        add("Speshul_buff_IsHandBuff", c => { var b = BuffOf(c, 0); bool old = b.IsHandBuff; b.IsHandBuff = true; return () => b.IsHandBuff = old; });
        add("Speshul_buff_RangeAdd0to1", RM_BuffInt(0, "RangeAttackChange", 1));
        add("Speshul_buff_ArmourAdd0to1", RM_BuffInt(0, "ArmourChange", 1));
        add("Speshul_buff_MeleeVO0to1", RM_BuffInt(0, "MeleeAttackValueOptions", 1));
        add("Speshul_buff_RangeVO0to1", RM_BuffInt(0, "RangeAttackValueOptions", 1));
        add("Speshul_buff_ArmourVO0to1", RM_BuffInt(0, "ArmourValueOptions", 1));
        add("Speshul_buff_HealthVO0to1", RM_BuffInt(0, "HealthValueOptions", 1));
        add("Speshul_buff_CostChange0to1", RM_BuffInt(0, "CostChange", 1));
        add("Speshul_buff_CostVO0to1", RM_BuffInt(0, "CostValueOptions", 1));
        add("Speshul_buff_RandomValueChange0to1", RM_BuffInt(0, "RandomValueChange", 1));
        add("Speshul_buff_Trait0to460", RM_BuffInt(0, "Trait", 460));
        add("Speshul_buff_TraitValue0to1", RM_BuffInt(0, "TraitValue", 1));
        add("Speshul_buff_NewRace0to1", RM_BuffInt(0, "NewRace", 1));
        add("Speshul_buff_PermanentBuff0to1", RM_BuffInt(0, "PermanentBuff", 1));
        add("Speshul_buff_DoNotStack0to1", RM_BuffInt(0, "DoNotStack", 1));
        add("Speshul_buff_MarkOfChaosType0to10", RM_BuffInt(0, "MarkOfChaosType", 10));
        add("Speshul_buff_DaemonHostType0to1", RM_BuffInt(0, "DaemonHostType", 1));
        add("Speshul_buff_MutationType0to1", RM_BuffInt(0, "MutationType", 1));
        add("Speshul_buff_Extrinsic0to1", RM_BuffInt(0, "Extrinsic", 1));
        add("Speshul_buff_ExtrinsicVariable0to1", RM_BuffInt(0, "ExtrinsicVariable", 1));
        add("Speshul_buff_UntilEnemyTurnStart0to1", RM_BuffInt(0, "UntilEnemyTurnStart", 1));
        add("Speshul_buff_UntilFollowingPlayerTurnStart0to1", RM_BuffInt(0, "UntilFollowingPlayerTurnStart", 1));
        add("Speshul_buff_UntilNextAttack0to1", RM_BuffInt(0, "UntilNextAttack", 1));
        add("Speshul_buff_EnchantmentIdNullToX", RM_BuffStr(0, "EnchantmentId", "B503_ENCH"));
        add("Speshul_buff_EnchantmentPathId0to9", c => { var b = BuffOf(c, 0); long old = b.EnchantmentPathId; b.EnchantmentPathId = 9L; return () => b.EnchantmentPathId = old; });
        add(G + "_buff_UntilEnemyTurnStart0to1", RM_BuffInt(0, "UntilEnemyTurnStart", 1));
        add(G + "_buff_UntilFollowing0to1", RM_BuffInt(0, "UntilFollowingPlayerTurnStart", 1));
        add(G + "_buff_UntilNextAttack0to1", RM_BuffInt(0, "UntilNextAttack", 1));
        add("GOF45_buff_Extrinsic0to1", RM_BuffInt(0, "Extrinsic", 1));
        // abilityBuffs 行数：单行卡换成 0 行 / 2 行
        add("Skorflense_abilityBuffsZeroRows", RM_BuffMapReplace(new CardDatabase.AbilityBuffSpec[0]));
        add("GOF45_abilityBuffsTwoRows", RM_BuffMapReplace(new[] { new CardDatabase.AbilityBuffSpec { Ab = 0, Lg = 0, BuffType = 1, MeleeAttackChange = 2, UntilEndOfTurn = 1 }, new CardDatabase.AbilityBuffSpec { Ab = 0, Lg = 0, BuffType = 1, MeleeAttackChange = 1, UntilEndOfTurn = 1 } }));
        // ── 36 格 criteria：逐卡逐行形状关键格 ──
        for (int k = 0; k < ExpectedIds.Length; k++)
        {
            string id = ExpectedIds[k]; int n = ExpectedRows[k];
            for (int i = 0; i < n; i++)
            {
                string tag = id + "_critRow" + i; string shape = ExpectedShapes[k][i];
                bool ta10 = shape.StartsWith("ta10_", StringComparison.Ordinal);
                add(tag + "_TargetsAffectedFlip", RM_Crit(i, "TargetsAffected", ta10 ? 30 : 10));
                int frNow = ta10 || shape.Contains("_friendly") ? 1 : 0;
                add(tag + "_FriendlyUnitsFlip", RM_Crit(i, "FriendlyUnits", 1 - frNow));
                add(tag + "_IncludeHeroFlip", RM_Crit(i, "IncludeHero", shape.Contains("_hero") ? 0 : 1));
                add(tag + "_IncludeMinionsFlip", RM_Crit(i, "IncludeMinions", shape.Contains("_minions") ? 0 : 1));
                int kwNow = shape.Contains("_infantry") ? 5 : shape.Contains("_kw10") ? 10 : 0;
                add(tag + "_KeywordFilter" + kwNow + "to" + (kwNow == 0 ? 5 : 0), RM_Crit(i, "KeywordFilter", kwNow == 0 ? 5 : 0));
                int mx = shape.Contains("_max1") ? 1 : 0;
                add(tag + "_MaxTargets" + mx + "to" + (1 - mx), RM_Crit(i, "MaxTargets", 1 - mx));
                add(tag + "_IncludeRemnants0to1", RM_Crit(i, "IncludeRemnants", 1));
                add(tag + "_IncludeSelf0to1", RM_Crit(i, "IncludeSelf", 1));
            }
        }
        // 代表性：GOF33 row0 的其余 36 格各维逐一漂移（与 truth 不等即 Drift）
        string G33 = "GOF33";
        add("GOF33_critRow0_PlayerTurnMinus1to10", RM_Crit(0, "PlayerTurn", 10));
        add("GOF33_critRow0_EnemyUnits0to1", RM_Crit(0, "EnemyUnits", 1));
        add("GOF33_critRow0_IncludeSpells0to1", RM_Crit(0, "IncludeSpells", 1));
        add("GOF33_critRow0_IncludeWhispers0to1", RM_Crit(0, "IncludeWhispers", 1));
        add("GOF33_critRow0_IncludeWeapons0to1", RM_Crit(0, "IncludeWeapons", 1));
        add("GOF33_critRow0_IncludeHeroParts0to1", RM_Crit(0, "IncludeHeroParts", 1));
        add("GOF33_critRow0_ExcludeNotSelf0to1", RM_Crit(0, "ExcludeNotSelf", 1));
        add("GOF33_critRow0_ExcludeSimilarCards0to1", RM_Crit(0, "ExcludeSimilarCards", 1));
        add("GOF33_critRow0_ExcludeTargetted0to1", RM_Crit(0, "ExcludeTargetted", 1));
        add("GOF33_critRow0_ExcludeFriendlyHero0to1", RM_Crit(0, "ExcludeFriendlyHero", 1));
        add("GOF33_critRow0_ExcludeEnemyHero0to1", RM_Crit(0, "ExcludeEnemyHero", 1));
        add("GOF33_critRow0_ChosenArmy0to1", RM_Crit(0, "ChosenArmy", 1));
        add("GOF33_critRow0_ArmyFilter0to1", RM_Crit(0, "ArmyFilter", 1));
        add("GOF33_critRow0_ExcludeRace0to1", RM_Crit(0, "ExcludeRace", 1));
        add("GOF33_critRow0_TraitsFilter0to680", RM_Crit(0, "TraitsFilter", 680));
        add("GOF33_critRow0_ExcludeTrait0to1", RM_Crit(0, "ExcludeTrait", 1));
        add("GOF33_critRow0_TargetSelectMethod0to1", RM_Crit(0, "TargetSelectMethod", 1));
        add("GOF33_critRow0_AttackFilter0to1", RM_Crit(0, "AttackFilter", 1));
        add("GOF33_critRow0_AttackFilterOption0to1", RM_Crit(0, "AttackFilterOption", 1));
        add("GOF33_critRow0_CurrentHealthFilter0to1", RM_Crit(0, "CurrentHealthFilter", 1));
        add("GOF33_critRow0_CurrentHealthFilterOption0to1", RM_Crit(0, "CurrentHealthFilterOption", 1));
        add("GOF33_critRow0_ManaCostFilter0to1", RM_Crit(0, "ManaCostFilter", 1));
        add("GOF33_critRow0_ManaCostFilterOption0to1", RM_Crit(0, "ManaCostFilterOption", 1));
        add("GOF33_critRow0_RarityFilter0to1", RM_Crit(0, "RarityFilter", 1));
        add("GOF33_critRow0_RarityFilterOption0to1", RM_Crit(0, "RarityFilterOption", 1));
        add("GOF33_critRow0_SpellType0to260", RM_Crit(0, "SpellType", 260));
        add("GOF33_critRow0_SelectFromChooseResolution0to1", RM_Crit(0, "SelectFromChooseResolution", 1));
        add("GOF33_critRow0_FilterSpecificCardsEmptyToX", RM_CritArr(0, "FilterSpecificCardIds", new[] { "B503_FAKE" }));
        add("GOF33_critRow0_ExcludeEnchantmentsEmptyToX", RM_CritArr(0, "ExcludeEnchantmentIds", new[] { "B503_FAKE" }));
        // ── 休眠载荷投影：damage / summon / heal / mana ──
        add("Follower_dmg_Min1to2", RM_Dmg(0, "Min", 2));
        add("Paragon_dmg_Min1to2", RM_Dmg(0, "Min", 2));
        add("Ramshackle_dmg_Min3to4", RM_Dmg(0, "Min", 4));
        add("GOF45_dmg_Min2to3", RM_Dmg(0, "Min", 3));
        add("GOF45_dmg_Max4to5", RM_Dmg(0, "Max", 5));
        add("GOF45_dmg_Type5to0", RM_Dmg(0, "Type", 0));
        add("GOF45_dmg_ValueOptions8to0", RM_Dmg(0, "ValueOptions", 0));
        add("GOF45_dmg_Lg0to1", RM_Dmg(0, "Lg", 1));
        add("GOF45_dmg_Ab0to1", RM_Dmg(0, "Ab", 1));
        add("Skorflense_dmg_InjectMin0to1", RM_Dmg(0, "Min", 1));
        add("GOF33_summon_UnitsReplaced", RM_SummonIds(0, new[] { "B503_NOT_A_CARD" }));
        add("GOF33_summon_UnitsEmptied", RM_SummonIds(0, new string[0]));
        add("GOF33_summon_IsForEnemy0to1", RM_SummonInt(0, "IsForEnemy", 1));
        add("GOF33_summon_CreateAtPos0to1", RM_SummonInt(0, "CreateAtPos", 1));
        add("GOF33_summon_MoveToPos0to1", RM_SummonInt(0, "MoveToPos", 1));
        add("GOF33_summon_SummonAllTargets0to1", RM_SummonInt(0, "SummonAllTargets", 1));
        add("GOF33_summon_ChooseCardInPlay0to1", RM_SummonInt(0, "ChooseCardInPlay", 1));
        add("GOF33_summon_KeepEffects0to1", RM_SummonInt(0, "KeepEffects", 1));
        add("GOF33_summon_ShouldRemoveFromCemetery0to1", RM_SummonInt(0, "ShouldRemoveFromCemetery", 1));
        add("GOF33_summon_Ab0to1", RM_SummonInt(0, "Ab", 1));
        add("GOF33_summon_Lg0to1", RM_SummonInt(0, "Lg", 1));
        add("Skorflense_summon_InjectUnits", RM_SummonIds(0, new[] { "B503_NOT_A_CARD" }));
        add("Skorflense_healInjected", RM_HealInject());
        add("GOF45_healInjected", RM_HealInject());
        add("GOF45_manaInjected", RM_ManaInject());
        // ── acting / level / unitConditions ──
        add("Skorflense_actingCriteriaInjected", RM_ActingInject());
        add("GOF45_levelCriteriaInjected", RM_LevelInject());
        add("Skorflense_conditionsInjectedCardtarget", RM_CondAdd());
        add("DeployAnchors_cond276to277", c => { var cd = c.Conditions[0]; int old = cd.Condition; cd.Condition = 277; return () => cd.Condition = old; });
        add("DeployAnchors_condNameMutated", c => { var cd = c.Conditions[0]; string old = cd.Name; cd.Name = "isVehicleOnly"; return () => cd.Name = old; });
        add("Ramshackle_condAvailKeyword10to5", c => { var cd = c.Conditions[0]; int old = cd.AvailSet.KeywordFilter; cd.AvailSet.KeywordFilter = 5; return () => cd.AvailSet.KeywordFilter = old; });
        add("Ramshackle_condRoleAvailToCardtarget", c => { var cd = c.Conditions[0]; string old = cd.Role; cd.Role = "cardtarget"; return () => cd.Role = old; });
        add("SpeshulDose_cond277to276", c => { var cd = c.Conditions[0]; int old = cd.Condition; cd.Condition = 276; return () => cd.Condition = old; });
        add("SpeshulDose_condExcludeFlipped", c => { var cd = c.Conditions[0]; bool old = cd.Exclude; cd.Exclude = true; return () => cd.Exclude = old; });

        for (int i = 0; i < cases.Count; i++) RuntimeDriftCase(R, pool, s++, cases[i].Key, IdOfCase(cases[i].Key), cases[i].Value);
        ResetMine();
    }

    // ==================================================================================================
    //  NEG：truth 漂移（静默 false、零计数零 Drift、零状态零日志零 RNG → 还原后重新认领）
    // ==================================================================================================
    static FieldInfo TruthField(Type t, string name)
    {
        var fi = t.GetField(name, BindingFlags.Public | BindingFlags.Instance);
        if (fi == null) throw new MissingFieldException(t.Name, name);
        return fi;
    }
    static TruthMut TM_Abl(string field, int v)
    {
        return tc => { var fi = TruthField(typeof(CardAbilitiesTruth.AbilityDto), field); var ab = tc.abilities[0]; int old = (int)fi.GetValue(ab); fi.SetValue(ab, v); return () => fi.SetValue(ab, old); };
    }
    static TruthMut TM_LgInt(int i, string field, int v)
    {
        return tc => { var fi = TruthField(typeof(CardAbilitiesTruth.LogicDto), field); var lg = tc.abilities[0].logic[i]; int old = (int)fi.GetValue(lg); fi.SetValue(lg, v); return () => fi.SetValue(lg, old); };
    }
    static TruthMut TM_BuffInt(int i, string field, int v)
    {
        return tc => { var fi = TruthField(typeof(CardAbilitiesTruth.BuffDto), field); var b = tc.abilities[0].logic[i].buff; int old = (int)fi.GetValue(b); fi.SetValue(b, v); return () => fi.SetValue(b, old); };
    }
    static TruthMut TM_CritInt(int i, string field, int v)
    {
        return tc => { var fi = TruthField(typeof(CardAbilitiesTruth.CriteriaDto), field); var c = tc.abilities[0].logic[i].targetCriteria; int old = (int)fi.GetValue(c); fi.SetValue(c, v); return () => fi.SetValue(c, old); };
    }

    // 会话515 最小原位适配（buffothers3 扩面帧，Order=6）：下列 4 个 truth 变异把 v10 事实表的 furtherMultiplier 改离原值后，v10 仍恰拒（旧九计数全零、快照空），
    // 但变异后的真值是合法的 BuffOthers3 trigger0 buffOthers bt1 形（fm 0→1 为恒等倍率；GOF45 fm 1→2 按 s508 原版口径 effective=2 放大）⇒ 整卡由新帧正当认领并真结算。
    // 不再整卡拒绝；原「零计数零状态」负例改为钉新实际归属/真实施放（条数/断言数不变），其余 100+ 变异仍走原负例。
    static bool BuffOthers3AcceptsMutatedTruth(string name)
    {
        // 会话516 范围更新（buffothers3b 扩面）：旧 atom-lane 隐藏卡 Ramshackle 98d3c657… 的 truth 变异 lg0.furtherMultiplier 0→1 后旧路不接，
        // 变异态 = 合法 ca30 bt1 永久 +health4 fm=1（恒等×1；同行休眠 damage{3..5 type5 vo8} 只入闸不施加）⇒ BuffOthers3 新帧整卡正当认领并真结算；真池原值仍归旧 lane（v13Owns=True）、kernelDrift 仍 2。
        return name == "6ba4b132d24528844a86304f8ce67833_lg0_fm0to1" || name == "7693f2b21b2f85644b739da990bc2216_lg0_fm0to1"
            || name == "GOF33_lg0_fm0to1" || name == "GOF45_lg0_fm1to2" || name == "98d3c65702746b04baf7f5ead1a9e507_lg0_fm0to1";
    }

    static void TruthDriftCase(OwnerAssertReporter R, List<CardDef> pool, int seed, string name, string id, TruthMut mutate)
    {
        ResetMine(); RuleCore.ResetStructuredBuffOthers3ForTest();
        var ctx = Ctx(pool, seed);
        var chosen = PlaceReady(ctx, 0, 0, FakeUnit("B503_TD_CHOSEN", 3, 5, 1, KwInf)); var h0 = ctx.Players[0].Warlord; var card = Get(pool, id); var tc = CardAbilitiesTruth.Find(id);
        if (chosen == null || h0 == null || card == null || tc == null) { R.Ok(false, "neg.truthDrift." + name + ".setup", "null id=" + id); return; }
        string before = Rich(h0) + " || " + Rich(chosen); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count;
        bool claimed = false; int fired = 0; int snapLen = -2; string err = null; Action undo = null;
        try
        {
            undo = mutate(tc); if (undo == null) throw new InvalidOperationException("mutate returned null undo");
            claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, card, chosen, out fired);
            snapLen = RuleCore.StructuredAtomPositiveStatsSnapshotForTest(card).Length;
        }
        catch (Exception e) { err = e.GetType().Name + ": " + e.Message; }
        finally { if (undo != null) try { undo(); } catch (Exception e2) { err = (err ?? "") + " restore:" + e2.Message; } }
        string after = Rich(h0) + " || " + Rich(chosen);
        bool isNew = BuffOthers3AcceptsMutatedTruth(name);
        if (isNew)
        {
            int hits = (name.StartsWith("GOF33", StringComparison.Ordinal) || name.StartsWith("GOF45", StringComparison.Ordinal)) ? 2 : 1;
            bool b3 = RuleCore.StructuredBuffOthers3RunsForTest == 1 && RuleCore.StructuredBuffOthers3StepsForTest == 1 && RuleCore.StructuredBuffOthers3HitsForTest == hits && RuleCore.StructuredBuffOthers3DeclinedForTest == 0 && RuleCore.StructuredBuffOthers3DriftRejectsForTest == 0 && RuleCore.StructuredBuffOthers3StatHitsForTest == hits && RuleCore.StructuredBuffOthers3TraitHitsForTest == 0;
            bool heroBase = h0.Attack == 0 && h0.RangedAttack == 0 && h0.Armor == 0 && h0.TempBuffs.Count == 0;
            bool st;
            if (id == "6ba4b132d24528844a86304f8ce67833") st = heroBase && h0.Health == 34 && h0.MaxHealth == 40 && chosen.Attack == 5 && chosen.RangedAttack == 1 && chosen.Armor == 0 && chosen.Health == 7 && chosen.MaxHealth == 7 && chosen.TempBuffs.Count == 0;
            else if (id == "7693f2b21b2f85644b739da990bc2216") st = heroBase && h0.Health == 34 && h0.MaxHealth == 40 && chosen.Attack == 4 && chosen.RangedAttack == 2 && chosen.Armor == 0 && chosen.Health == 5 && chosen.MaxHealth == 5 && chosen.TempBuffs.Count == 2 && CountTempNamed(chosen, "attack", 1, 0, false) == 1 && CountTempNamed(chosen, "ranged", 1, 0, false) == 1;
            else if (name.StartsWith("GOF33", StringComparison.Ordinal)) st = h0.Attack == 0 && h0.RangedAttack == 0 && h0.Armor == 0 && h0.Health == 36 && h0.MaxHealth == 42 && h0.TempBuffs.Count == 0 && chosen.Attack == 3 && chosen.RangedAttack == 1 && chosen.Armor == 0 && chosen.Health == 7 && chosen.MaxHealth == 7 && chosen.TempBuffs.Count == 0;
            else if (id == "98d3c65702746b04baf7f5ead1a9e507") st = heroBase && h0.Health == 34 && h0.MaxHealth == 40 && chosen.Attack == 3 && chosen.RangedAttack == 1 && chosen.Armor == 0 && chosen.Health == 9 && chosen.MaxHealth == 9 && chosen.TempBuffs.Count == 0;   // 会话516：实测同实例 5/5→9/9（+health4 永久，无 TempBuff）；督军 34/40 不动；休眠 damage 不掷骰不施加
            else st = h0.Attack == 4 && h0.RangedAttack == 0 && h0.Armor == 0 && h0.Health == 34 && h0.MaxHealth == 40 && h0.TempBuffs.Count == 1 && CountTempNamed(h0, "attack", 4, 0, false) == 1 && chosen.Attack == 7 && chosen.RangedAttack == 1 && chosen.Armor == 0 && chosen.Health == 5 && chosen.MaxHealth == 5 && chosen.TempBuffs.Count == 1 && CountTempNamed(chosen, "attack", 4, 0, false) == 1;
            R.Ok(err == null && claimed && fired == hits && ZeroCounts() && snapLen == 0 && b3 && st, "neg.truthDrift." + name + ".nowWholeCardAttributedToBuffOthers3NewFrame.appliedExpectedStats.v10ZeroCounters",
                "err=" + (err ?? "-") + " claimed=" + claimed + " fired=" + fired + " snap=" + snapLen + " " + Counters() + " B3[runs=" + RuleCore.StructuredBuffOthers3RunsForTest + " steps=" + RuleCore.StructuredBuffOthers3StepsForTest + " hits=" + RuleCore.StructuredBuffOthers3HitsForTest + " declined=" + RuleCore.StructuredBuffOthers3DeclinedForTest + " drift=" + RuleCore.StructuredBuffOthers3DriftRejectsForTest + " stat=" + RuleCore.StructuredBuffOthers3StatHitsForTest + " trait=" + RuleCore.StructuredBuffOthers3TraitHitsForTest + "] state=" + after);
        }
        else
        {
            R.Ok(err == null && !claimed && fired == 0 && ZeroCounts() && snapLen == 0 && after == before && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[") == 0, "neg.truthDrift." + name, "err=" + (err ?? "-") + " claimed=" + claimed + " fired=" + fired + " snap=" + snapLen + " " + Counters());
        }
        bool restored = RuleCore.StructuredAtomOwnsPositiveStatsTacticForTest(card);
        R.Ok(restored && ZeroCounts() && (isNew || after == before), "neg.truthDrift." + name + ".restoredCompilesAgain", Counters());
    }

    static string IdOfTruthCase(string name)
    {
        string p = name.Substring(0, name.IndexOf('_'));
        if (p == "Speshul") return "d19e8b68aaa9a884781d06697ad237a6";
        if (p == "Skorflense") return "4eec3b13d157dae48b14ed412169e692";
        if (p == "Follower") return "6ba4b132d24528844a86304f8ce67833";
        if (p == "Grisly") return "b3735ef3d1408d544b0947e31f898e20";
        return p;
    }

    static void NegTruthDrift(OwnerAssertReporter R, List<CardDef> pool)
    {
        int s = SeedBase + 3000;
        var cases = new List<KeyValuePair<string, TruthMut>>();
        Action<string, TruthMut> add = (name, mut) => cases.Add(new KeyValuePair<string, TruthMut>(name, mut));
        for (int k = 0; k < ExpectedIds.Length; k++)
        {
            string id = ExpectedIds[k]; int n = ExpectedRows[k]; int ctxNow = ExpectedAbilityCanon[k] == null ? 0 : 50;
            // 整卡头
            add(id + "_targetedFlip", tc => { int old = tc.targeted; tc.targeted = 1 - old; return () => tc.targeted = old; });
            add(id + "_abilityContext" + ctxNow + "to" + (ctxNow == 0 ? 50 : 0), TM_Abl("abilityContext", ctxNow == 0 ? 50 : 0));
            add(id + "_trigger0to1", TM_Abl("trigger", 1)); add(id + "_triggerValue0to1", TM_Abl("triggerValue", 1)); add(id + "_priority0to1", TM_Abl("priority", 1)); add(id + "_randomAbilityChoice0to1", TM_Abl("randomAbilityChoice", 1));
            for (int i = 0; i < n; i++)
            {
                int[] d = ExpectedDeltas[k][i]; int exp = ExpectedExpiry[k][i]; string tag = id + "_lg" + i;
                add(tag + "_chosenAbility30to31", TM_LgInt(i, "chosenAbility", 31));
                add(tag + "_paFlip", TM_LgInt(i, "playersAffected", ExpectedPa[k] == 0 ? 10 : 0));
                add(tag + "_fm" + (k == 7 ? 1 : 0) + "to" + (k == 7 ? 2 : 1), TM_LgInt(i, "furtherMultiplier", k == 7 ? 2 : 1));
                add(tag + "_chance0to1", TM_LgInt(i, "chanceOfHappening", 1)); add(tag + "_casterInPlay0to1", TM_LgInt(i, "checkIfCasterInPlay", 1));
                add(tag + "_buffType1to3", TM_BuffInt(i, "buffType", 3)); add(tag + "_buffType1to2", TM_BuffInt(i, "buffType", 2));
                // 四增量：非零 +1；为零的 0→1（仍为正但已偏离事实表 canon）
                add(tag + "_melee" + d[0] + "to" + (d[0] + 1), TM_BuffInt(i, "meleeAttackChange", d[0] + 1));
                add(tag + "_range" + d[1] + "to" + (d[1] + 1), TM_BuffInt(i, "rangeAttackChange", d[1] + 1));
                add(tag + "_armour" + d[2] + "to" + (d[2] + 1), TM_BuffInt(i, "armourChange", d[2] + 1));
                add(tag + "_health" + d[3] + "to" + (d[3] + 1), TM_BuffInt(i, "healthChange", d[3] + 1));
                if (exp == 0) add(tag + "_untilEot0to1", TM_BuffInt(i, "untilEndOfTurn", 1));
                else if (exp == 1) { add(tag + "_untilEot1to0", TM_BuffInt(i, "untilEndOfTurn", 0)); add(tag + "_plusUntilPts0to1", TM_BuffInt(i, "untilPlayerTurnStart", 1)); }
                else { add(tag + "_untilPts1to0", TM_BuffInt(i, "untilPlayerTurnStart", 0)); add(tag + "_plusUntilEot0to1", TM_BuffInt(i, "untilEndOfTurn", 1)); }
                add(tag + "_untilEnemy0to1", TM_BuffInt(i, "untilEnemyTurnStart", 1)); add(tag + "_untilFollowing0to1", TM_BuffInt(i, "untilFollowingPlayerTurnStart", 1)); add(tag + "_untilNextAttack0to1", TM_BuffInt(i, "untilNextAttack", 1));
                // 目标 criteria 漂移
                bool ta10 = ExpectedShapes[k][i].StartsWith("ta10_", StringComparison.Ordinal);
                add(tag + "_critTargetsAffectedFlip", TM_CritInt(i, "targetsAffected", ta10 ? 30 : 10));
                int frNowT = ta10 || ExpectedShapes[k][i].Contains("_friendly") ? 1 : 0;
                add(tag + "_critFriendlyUnitsFlip", TM_CritInt(i, "friendlyUnits", 1 - frNowT));
                add(tag + "_critIncludeHeroFlip", TM_CritInt(i, "includeHero", ExpectedShapes[k][i].Contains("_hero") ? 0 : 1));
                add(tag + "_critIncludeMinionsFlip", TM_CritInt(i, "includeMinions", ExpectedShapes[k][i].Contains("_minions") ? 0 : 1));
                add(tag + "_critMaxTargetsFlip", TM_CritInt(i, "maxTargets", ExpectedShapes[k][i].Contains("_max1") ? 0 : 1));
                add(tag + "_critEnemyUnits0to1", TM_CritInt(i, "enemyUnits", 1));
                add(tag + "_critKeywordFilterFlip", TM_CritInt(i, "keywordFilter", ExpectedShapes[k][i].Contains("_infantry") ? 0 : 5));
                add(tag + "_critIncludeRemnants0to1", TM_CritInt(i, "includeRemnants", 1));
            }
        }
        // 负值 / 全零 / 动态 VO / 旗标（代表性永久与限时行）
        add("Speshul_buff_meleeNegative", TM_BuffInt(0, "meleeAttackChange", -3));
        add("Speshul_buff_healthNegative", TM_BuffInt(0, "healthChange", -1));
        add("GOF45_buff_meleeNegative", TM_BuffInt(0, "meleeAttackChange", -2));
        add("Speshul_buff_allZero", tc => { var b = tc.abilities[0].logic[0].buff; int m = b.meleeAttackChange, h = b.healthChange; b.meleeAttackChange = 0; b.healthChange = 0; return () => { b.meleeAttackChange = m; b.healthChange = h; }; });
        add("Skorflense_buff_rangeZeroAllZero", tc => { var b = tc.abilities[0].logic[0].buff; b.rangeAttackChange = 0; return () => b.rangeAttackChange = 2; });
        add("Speshul_buff_MeleeVO0to40", TM_BuffInt(0, "meleeAttackValueOptions", 40));
        add("Speshul_buff_RangeVO0to80", TM_BuffInt(0, "rangeAttackValueOptions", 80));
        add("Speshul_buff_ArmourVO0to201", TM_BuffInt(0, "armourValueOptions", 201));
        add("Speshul_buff_HealthVO0to201", TM_BuffInt(0, "healthValueOptions", 201));
        add("Speshul_buff_costChange0to1", TM_BuffInt(0, "costChange", 1));
        add("Speshul_buff_costVO0to90", TM_BuffInt(0, "costValueOptions", 90));
        add("Speshul_buff_randomValueChange0to1", TM_BuffInt(0, "randomValueChange", 1));
        add("Speshul_buff_trait0to460", TM_BuffInt(0, "trait", 460));
        add("Speshul_buff_traitValue0to1", TM_BuffInt(0, "traitValue", 1));
        add("Speshul_buff_newRace0to3", TM_BuffInt(0, "newRace", 3));
        add("Speshul_buff_extrinsic0to1", TM_BuffInt(0, "extrinsic", 1));
        add("Speshul_buff_extrinsicVariable0to1", TM_BuffInt(0, "extrinsicVariable", 1));
        add("Speshul_buff_triggerEnchantAnim0to1", TM_BuffInt(0, "triggerEnchantAnim", 1));
        add("Speshul_buff_permanentBuff0to1", TM_BuffInt(0, "permanentBuff", 1));
        add("Speshul_buff_doNotStack0to1", TM_BuffInt(0, "doNotStack", 1));
        add("Speshul_buff_markOfChaosType0to10", TM_BuffInt(0, "markOfChaosType", 10));
        add("Speshul_buff_daemonHostType0to1", TM_BuffInt(0, "daemonHostType", 1));
        add("Speshul_buff_mutationType0to3", TM_BuffInt(0, "mutationType", 3));
        add("Speshul_buff_effectNameAdded", tc => { var b = tc.abilities[0].logic[0].buff; string o = b.effectName; b.effectName = "B503"; return () => b.effectName = o; });
        add("Speshul_buff_effectTextAdded", tc => { var b = tc.abilities[0].logic[0].buff; string o = b.effectText; b.effectText = "B503"; return () => b.effectText = o; });
        add("Speshul_buff_enchantmentRefAdded", tc => { var b = tc.abilities[0].logic[0].buff; var o = b.enchantment; b.enchantment = new CardAbilitiesTruth.PPtrDto { m_FileID = 0, m_PathID = 123 }; return () => b.enchantment = o; });
        // 非读/休眠 truth 字段被改动也令事实表失配（静默 false，不半执行）
        add("GOF45_lg_damageMin2to1", tc => { var d = tc.abilities[0].logic[0].damage; int o = d.minDamage; d.minDamage = 1; return () => d.minDamage = o; });
        add("GOF33_lg_summonUnitsCleared", tc => { var sm = tc.abilities[0].logic[0].summon; var o = sm.unitsToSummon; sm.unitsToSummon = new string[0]; return () => sm.unitsToSummon = o; });
        add("GOF33_lg_summonIsForEnemy1", tc => { var sm = tc.abilities[0].logic[0].summon; int o = sm.isForEnemy; sm.isForEnemy = 1; return () => sm.isForEnemy = o; });
        add("GOF45_lg_multiplierAdded", tc => { var lg = tc.abilities[0].logic[0]; var o = lg.multiplier; lg.multiplier = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeMinions = 1 }; return () => lg.multiplier = o; });
        add("Speshul_lg_healAdded", tc => { var lg = tc.abilities[0].logic[0]; var o = lg.heal; lg.heal = new CardAbilitiesTruth.HealDto { minValue = 1, maxValue = 1 }; return () => lg.heal = o; });
        add("Speshul_ab_targetCriteriaAdded", tc => { var ab = tc.abilities[0]; var o = ab.targetCriteria; ab.targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 30 }; return () => ab.targetCriteria = o; });
        add("Speshul_ab_boardCriteriaAdded", tc => { var ab = tc.abilities[0]; var o = ab.boardCriteria; ab.boardCriteria = new CardAbilitiesTruth.CriteriaDto { playerTurn = 10, triggerIf = 1 }; return () => ab.boardCriteria = o; });
        add("Speshul_ab_actingCardCriteriaAdded", tc => { var ab = tc.abilities[0]; var o = ab.actingCardCriteria; ab.actingCardCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeMinions = 1 }; return () => ab.actingCardCriteria = o; });
        add("Speshul_ab_multiCountCriteriaAdded", tc => { var ab = tc.abilities[0]; var o = ab.multiCountCriteria; ab.multiCountCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeMinions = 1 }; return () => ab.multiCountCriteria = o; });
        // Grisly Feast 多行：单改某一行 → 整卡不认领（不是只跳过那行）
        add("Grisly_lg1_melee1to2", TM_BuffInt(1, "meleeAttackChange", 2));
        add("Grisly_lg2_health1to2", TM_BuffInt(2, "healthChange", 2));
        add("Grisly_lg1_untilPtsDropped", TM_BuffInt(1, "untilPlayerTurnStart", 0));
        add("Grisly_lg1_to3_addedRow", tc => { var ab = tc.abilities[0]; var o = ab.logic; var extra = new CardAbilitiesTruth.LogicDto { chosenAbility = 30, targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 30 }, buff = new CardAbilitiesTruth.BuffDto { buffType = 1, meleeAttackChange = 1 } }; ab.logic = new[] { o[0], o[1], o[2], o[3], extra }; return () => ab.logic = o; });

        for (int i = 0; i < cases.Count; i++) TruthDriftCase(R, pool, s++, cases[i].Key, IdOfTruthCase(cases[i].Key), cases[i].Value);
        ResetMine();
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
            R.Ok(pool != null && pool.Count >= 1142, "host.pool.loaded", "pool=" + (pool == null ? -1 : pool.Count));
            R.Ok(CardAbilitiesTruth.IsLoaded && CardAbilitiesTruth.Count >= 1351, "host.truth.loaded", "count=" + CardAbilitiesTruth.Count);
            R.Ok(AbilityBuffsField != null && ConditionsField != null && LevelDictField != null && ActingDictField != null, "host.reflection.mutators.ready", "buffMap=" + (AbilityBuffsField != null) + " cond=" + (ConditionsField != null) + " level=" + (LevelDictField != null) + " acting=" + (ActingDictField != null));
            if (pool == null || pool.Count == 0) { R.Finish(); return; }
            R.Section("DATA", delegate { SectionData(R, pool); });
            R.Section("POS", delegate { for (int k = 0; k < ExpectedIds.Length; k++) PosCard(R, pool, k, SeedBase + 10 + k); });
            R.Section("EDGE", delegate { EdgePermanentPersists(R, pool); EdgeTa30DormantFiltersIgnored(R, pool); EdgeDeadAndNoMinions(R, pool); EdgeStackAndMixedTiming(R, pool); EdgeSynapseGuard(R, pool); });
            R.Section("NEG", delegate { NegDirectEntrances(R, pool); NegRuntimeDrift(R, pool); NegTruthDrift(R, pool); });
        }
        catch (Exception e) { R.Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace); }
        finally { ResetMine(); }
        R.Finish();
    }
}
