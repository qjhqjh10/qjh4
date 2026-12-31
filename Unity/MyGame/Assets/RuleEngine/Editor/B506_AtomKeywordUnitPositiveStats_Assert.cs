// B506_AtomKeywordUnitPositiveStats_Assert.cs — 会话498 · 原子引擎 v12：部队关键词路正向属性增益参数化 lane `keyword_unit_positive_stats`
//   ca40 buffSelf（ta20 self）/ ca30 buffOthers（ta10 友方含督军/部队/自己）· buffType1 正向固定 addStats · 永久 或 untilEndOfTurn · 触发走既有绑定关键词。
//   闭合 3 卡 / 3 行（均可见常规卡）：AM14 Autocannon Squad（Regiment301 ctx50 永久 Ranged+1）/ AM37 Rogal Dorn Tank（Regiment301 ctx40 EOT 全友军含自己 Ranged+1）/ GSC32 Abominant（Ambush670 ctx40 pa10 休眠 永久 Armour+1）。
//
// 口径：真卡池 CardDatabase.Load + live truth；主证据 POS = 真手牌 RuleCore.PlayCard 自然部署 → 真实关键词触发（Regiment：同侧其它友军真 ranged DeclareAttack；
//   Ambush：面朝下过一轮后卡主自己回合 DeclareAttack 翻开）→ FireTriggerAt → StructuredAbilityPilot.ExecuteStructuredPilotKeyword → TryExecuteStructuredAtomKeyword → 本 lane。
//   直接入口 StructuredAtomTryExecuteKeywordForTest 只作边界/负例辅助。永久走既有 ScbApplyAddStats(fold1)；EOT 走既有 TsbApplyAddStats + 既有 EndTurn 到期链；0 RNG；不改 truth/台账/旧 lane。
//   · DATA：全池新 lane 认领集恰 3 卡 3 行；逐卡快照 Lane/Atom=AddStats/Keyword/Trigger/形状/四增量/到期；旧通用面仍 18 卡 25 行、v6/v7/v8/v9/v10/v11 面仍旧集合；旧谓词全 false；隐藏/可见口径均为可见。
//   · POS ：AM14 真手牌部署 → 真 ranged 攻击触发：仅载体 RangedAttack +1 永久（攻/甲/血不变、Temp0）；跨整回合仍 +1。
//           AM37 真手牌部署 → 连续两次友军 ranged 攻击各触发一次：己方督军+AM37自己+全部友方部队 RangedAttack 各 +1/+2，每目标 1/2 条 ranged TempBuff(value1, UntilMyNextTurn=false, Src=B03W2|AM37|E|atomv12:AM37#…)；友方残骸/敌方/敌方单位不变；EndTurn 全部精确回基线 Temp0。
//           GSC32 真手牌面朝下部署 → AdvanceFullRound → 下个自己回合 DeclareAttack 揭示：Armour 1→2 永久、Attack/Ranged/Health/Max不变、Temp0；过整回合仍 Armour2。
//   · EDGE：ca40 直调任意 chosen 仍只施加载体自己（AM14/GSC32）；GSC32 pa10 休眠不重定向；ca30 直调 chosen 被忽略仍自动全友军；dead carrier ca40 原语拒施 declined1；AM14 两次真 ranged 触发叠加 Ranged+2 永久。
//   · NEG ：错入口（错关键词队列/战术入口/非法 owner/null carrier）与未收邻形零认领零计数零状态零日志零RNG；运行期投影逐字段漂移 ⇒ Drift=1 整卡回落零计数零状态零日志零RNG；
//           truth 漂移逐字段（整卡/ability 头/逻辑/damage+heal/summon/休眠 pa/ca 定向/全 buff/criteria 全格）⇒ 静默 false 零计数零 Drift；每例 finally 还原并复核重新认领。
// ⚠️ 离屏 ownerprobe 绿只是内环快测；Unity Editor L1 / 全量由主对话权威复跑。仅 Editor 实现级，不代表真 UI 可玩/批验收/核销。
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using RuleEngine;

public static class B506_AtomKeywordUnitPositiveStats_Assert
{
    const string Tag = "B506ATOMKWPS";
    const int SeedBase = 506000;
    const string Lane = "keyword_unit_positive_stats";
    const string Stats = "AddStats";

    // 期望表（ordinal 排序：AM14, AM37, GSC32）
    static readonly string[] ExpectedIds = { "AM14", "AM37", "GSC32" };
    static readonly string[] ExpectedNames = { "Autocannon Squad", "Rogal Dorn Tank", "Abominant" };
    static readonly string[] ExpectedKw = { "regiment", "regiment", "ambush" };
    static readonly int[] ExpectedTrigger = { 301, 301, 670 };
    static readonly int[] ExpectedCtx = { 50, 40, 40 };
    static readonly string[] ExpectedAbCanon = { "abilityContext=50;trigger=301", "abilityContext=40;trigger=301", "abilityContext=40;trigger=670" };
    static readonly string[] ExpectedLogicCanon =
    {
        "buff=buffType=1;rangeAttackChange=1;chosenAbility=40;targetCriteria=targetsAffected=20",
        "buff=buffType=1;rangeAttackChange=1;untilEndOfTurn=1;chosenAbility=30;targetCriteria=friendlyUnits=1;includeHero=1;includeMinions=1;includeSelf=1;targetsAffected=10",
        "buff=armourChange=1;buffType=1;chosenAbility=40;playersAffected=10;targetCriteria=targetsAffected=20",
    };
    static readonly int[] ExpectedCa = { 40, 30, 40 };
    static readonly int[] ExpectedPa = { 0, 0, 10 };
    static readonly int[] ExpectedExpiry = { 0, 1, 0 };
    static readonly string[] ExpectedShape = { "ta20_self_buffSelf", "ta10_friendly_minions_hero_self", "ta20_self_buffSelf" };
    static readonly int[] ExpMelee = { 0, 0, 0 };
    static readonly int[] ExpRanged = { 1, 1, 0 };
    static readonly int[] ExpArmour = { 0, 0, 1 };
    static readonly int[] ExpHealth = { 0, 0, 0 };
    static readonly int[] ExpTa = { 20, 10, 20 };
    static readonly int[] ExpFriendly = { 0, 1, 0 };
    static readonly int[] ExpHero = { 0, 1, 0 };
    static readonly int[] ExpMinions = { 0, 1, 0 };
    static readonly int[] ExpSelf = { 0, 1, 0 };
    static readonly int[] ExpCost = { 3, 9, 7 };
    static int Md(int k) { return k == 0 ? 0 : k == 1 ? 1 : 2; }
    static int[] StatOf(int k) { return new[] { ExpMelee[k], ExpRanged[k], ExpArmour[k], ExpHealth[k] }; }
    static string Arr(int[] a) { return a == null ? "null" : string.Join("/", Array.ConvertAll(a, x => x.ToString())); }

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
    static bool NoRunCounts() { return Exec == 0 && Steps == 0 && Applied == 0 && Stunned == 0 && Buffed == 0 && Declined == 0; }
    sealed class Kit { public int Exec, Applied, Stunned, Buffed, Steps, Declined, Drift; }
    static Kit Now()
    {
        return new Kit { Exec = Exec, Applied = Applied, Stunned = Stunned, Buffed = Buffed, Steps = Steps, Declined = Declined, Drift = Drift };
    }
    static string KitText(Kit c) { return c == null ? "null" : "executions=" + c.Exec + " applied=" + c.Applied + " stunned=" + c.Stunned + " buffed=" + c.Buffed + " steps=" + c.Steps + " declined=" + c.Declined + " drift=" + c.Drift; }
    static string Signed(int d) { return (d >= 0 ? "+" : "") + d; }
    static string KitDelta(Kit b, Kit a)
    {
        if (b == null || a == null) return "null";
        return "exec" + Signed(a.Exec - b.Exec) + " applied" + Signed(a.Applied - b.Applied) + " stunned" + Signed(a.Stunned - b.Stunned) + " buffed" + Signed(a.Buffed - b.Buffed)
             + " steps" + Signed(a.Steps - b.Steps) + " declined" + Signed(a.Declined - b.Declined) + " drift" + Signed(a.Drift - b.Drift);
    }
    /// <summary>v12 增量：exec/steps/buffed 为期望，applied/stunned/declined/drift 必须 0。</summary>
    static bool DeltaOk(Kit b, Kit a, int expectedExec, int expectedSteps, int expectedBuffed)
    {
        if (b == null || a == null) return false;
        return a.Exec - b.Exec == expectedExec && a.Steps - b.Steps == expectedSteps && a.Buffed - b.Buffed == expectedBuffed
            && a.Applied - b.Applied == 0 && a.Stunned - b.Stunned == 0 && a.Declined - b.Declined == 0 && a.Drift - b.Drift == 0;
    }

    // ==================================================================================================
    //  夹具（全部 id 带 B506_ 前缀；棋盘格位避开 WarlordSlot=4）
    // ==================================================================================================
    static CardDef Get(List<CardDef> pool, string id)
    {
        if (pool == null) return null;
        for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].Id == id) return pool[i];
        return null;
    }
    static CardDef Pad(int p, int i) { return new CardDef("B506_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0); }
    static CardDef Hero(string id) { return new CardDef(id, id, "hero", "", null, "Test", 0, 0, 30, 0, null, subtype: "Warlord"); }
    static CardDef Probe(string id, int attack, int health, int ranged) { return new CardDef(id, id, "unit", "", "common", "Test", 1, attack, health, ranged, null, subtype: "Infantry"); }
    static BattleContext Ctx(List<CardDef> pool, int seed)
    {
        var ctx = RuleCore.NewBattle(new List<CardDef> { Hero("B506_HERO0") }, new List<CardDef> { Hero("B506_HERO1") }, seed: seed, shuffle: false, cardPool: pool);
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
    static int FirstFreeSlot(BattleContext ctx, int p, int from = 0)
    {
        for (int s = from; s < BoardSpec.Size; s++) { if (s == BoardSpec.WarlordSlot) continue; if (ctx.Players[p].Board[s] == null) return s; }
        return -1;
    }
    static int PlayFromHand(BattleContext ctx, CardDef card, int targetSlot, out int placed)
    {
        placed = -1;
        if (ctx == null || card == null) return -999;
        ctx.Players[0].Hand.Add(ctx.NewInstance(card));
        int idx = ctx.Players[0].Hand.Count - 1;
        int code = RuleCore.PlayCard(ctx, 0, idx, targetSlot, out placed);
        RuleCore.PumpActionQueues(ctx);
        return code;
    }
    static void AdvanceFullRound(BattleContext ctx)
    {
        RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx);
        RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx);
        RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx);
        RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx);
    }
    static void EndAndPump(BattleContext ctx) { RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx); }
    static void BeginAndPump(BattleContext ctx) { RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx); }
    static UnitState FindMine(BattleContext ctx, int me, string id)
    {
        for (int s = 0; s < BoardSpec.Size; s++) { var u = ctx.Players[me].Board[s]; if (u != null && u.Card != null && u.Card.Id == id) return u; }
        return null;
    }
    static int TempCount(UnitState u) { return u != null && u.TempBuffs != null ? u.TempBuffs.Count : -1; }
    static string Rich(UnitState u)
    {
        if (u == null) return "null";
        return u.Name + " id=" + (u.Card != null ? u.Card.Id : "?") + " atk=" + u.Attack + " rng=" + u.RangedAttack + " arm=" + u.Armor + " hp=" + u.Health + "/" + u.MaxHealth
            + " tmp=" + TempCount(u) + " fd=" + u.FaceDown + " alive=" + u.IsAlive + " rem=" + u.IsRemnant + " ambush=" + (u.Has("ambush") ? 1 : 0);
    }
    static string Temps(UnitState u)
    {
        if (u == null) return "null";
        var sb = new StringBuilder();
        if (u.TempBuffs != null) for (int i = 0; i < u.TempBuffs.Count; i++)
        {
            var b = u.TempBuffs[i]; if (b == null) continue;
            sb.Append('{').Append(b.IsKeyword ? "KW:" : "S:").Append(b.Name).Append('=').Append(b.Value).Append(" o").Append(b.Owner).Append(" to").Append(b.TargetOwner)
              .Append(" my").Append(b.UntilMyNextTurn ? 1 : 0).Append(" op").Append(b.UntilOpponentNextTurn ? 1 : 0).Append(" perm").Append(b.Permanent ? 1 : 0).Append(" extr").Append(b.Extrinsic ? 1 : 0)
              .Append(" rec=").Append(b.TraitRec != null ? "Y" : "N").Append(" src=").Append(b.Src ?? "null").Append(" card=").Append(b.SourceCard ?? "null").Append("};");
        }
        return "tempBuffs[" + (u.TempBuffs != null ? u.TempBuffs.Count : -1) + "]=" + sb;
    }
    /// <summary>AM37 EOT ranged TempBuff 逐格：非关键词 stat、Name=ranged、Value=expectedValue、Owner=TargetOwner=owner、UntilMyNextTurn=false、UntilOpponentNextTurn=false、Permanent=false、Extrinsic=false、无 TraitRec、Src=B03W2|AM37|E|atomv12:AM37#…。</summary>
    static bool IsRangedEotBuff(UnitState.TempBuff b, int expectedValue, int owner)
    {
        if (b == null) return false;
        return !b.IsKeyword && b.Name == "ranged" && b.Value == expectedValue && b.Owner == owner && b.TargetOwner == owner && !b.UntilMyNextTurn && !b.UntilOpponentNextTurn
            && !b.Permanent && !b.Extrinsic && b.TraitRec == null && b.Src != null && b.Src.StartsWith("B03W2|AM37|E|atomv12:AM37#", StringComparison.Ordinal);
    }
    static int CountRangedTemps(UnitState u, int expectedValue, int owner)
    {
        int n = 0;
        if (u != null && u.TempBuffs != null) for (int i = 0; i < u.TempBuffs.Count; i++) if (IsRangedEotBuff(u.TempBuffs[i], expectedValue, owner)) n++;
        return n;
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
    static string EvAt(BattleContext ctx, int idx) { return idx >= 0 && idx < ctx.Events.Count && ctx.Events[idx] != null ? ctx.Events[idx] : ""; }
    static int CountSub(string s, string needle)
    {
        if (string.IsNullOrEmpty(s) || string.IsNullOrEmpty(needle)) return 0;
        int n = 0, p = 0;
        while ((p = s.IndexOf(needle, p, StringComparison.Ordinal)) >= 0) { n++; p += needle.Length; }
        return n;
    }
    static string Tail(BattleContext ctx, int from, int max = 14)
    {
        var sb = new StringBuilder();
        for (int i = Math.Max(0, from); i < ctx.Events.Count && i < from + max; i++)
        {
            string s = ctx.Events[i] ?? ""; if (s.Length > 230) s = s.Substring(0, 230);
            sb.Append(" || E").Append(i).Append(' ').Append(s);
        }
        return sb.ToString();
    }
    static bool DirectKeyword(BattleContext ctx, UnitState carrier, string kw, UnitState chosen, out int fired)
    {
        return RuleCore.StructuredAtomTryExecuteKeywordForTest(ctx, carrier, kw, chosen, out fired);
    }
    static bool Empty(RuleCore.AtomEngineSnapshot[] a) { return a == null || a.Length == 0; }

    // ==================================================================================================
    //  DATA
    // ==================================================================================================
    static void SectionData(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var mine = new List<string>(); int mineRows = 0;
        var gen = new List<string>(); int genRows = 0;
        var v6 = new List<string>(); var v7 = new List<string>(); var v8 = new List<string>(); var v9 = new List<string>(); var v10 = new List<string>(); var v11 = new List<string>();
        for (int i = 0; i < pool.Count; i++)
        {
            var c = pool[i]; if (c == null) continue;
            var sm = RuleCore.StructuredAtomKeywordUnitPositiveStatsSnapshotForTest(c);
            bool owns = RuleCore.StructuredAtomOwnsKeywordUnitPositiveStatsForTest(c);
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
            if (RuleCore.StructuredAtomOwnsPositiveStatsTacticForTest(c)) v10.Add(c.Id);
            if (RuleCore.StructuredAtomOwnsFixedDamageBodyForTest(c)) v11.Add(c.Id);
        }
        mine.Sort(StringComparer.Ordinal); gen.Sort(StringComparer.Ordinal); v6.Sort(StringComparer.Ordinal); v7.Sort(StringComparer.Ordinal); v8.Sort(StringComparer.Ordinal); v9.Sort(StringComparer.Ordinal); v10.Sort(StringComparer.Ordinal); v11.Sort(StringComparer.Ordinal);
        string gotMine = string.Join(",", mine.ToArray()); string wantMine = string.Join(",", ExpectedIds);
        R.Ok(mine.Count == 3 && gotMine == wantMine, "data.v12Scan.exact3CardsOrdinal", "got=" + gotMine + " want=" + wantMine);
        R.Ok(mine.Count == 3 && mineRows == 3, "data.v12Scan.threeCardsThreeRows", "cards=" + mine.Count + " rows=" + mineRows);
        string gotGen = string.Join(",", gen.ToArray());
        R.Ok(gen.Count == 18 && genRows == 25 && gotGen == "AM25,AM29,AM32,AM42,AM6,AM74,ASH45,BL73,EC25,EC5,EC7,GOF98,GSC11,GSC28,GSC9,SOR21,SOR32,TL44", "data.genericSnapshot.stillV1ToV5_18cards25rows", "got=" + gotGen + " rows=" + genRows);
        string got6 = string.Join(",", v6.ToArray()); string got7 = string.Join(",", v7.ToArray()); string got8 = string.Join(",", v8.ToArray()); string got9 = string.Join(",", v9.ToArray()); string got10 = string.Join(",", v10.ToArray()); string got11 = string.Join(",", v11.ToArray());
        R.Ok(v6.Count == 6 && got6 == "AM45,AM50,GOF72,SOR40,TAU73,UM33", "data.v6Snapshot.stillOldSixCards", "got=" + got6);
        R.Ok(v7.Count == 6 && got7 == "DA50,GOF101,SAU44,TAU43,TAU74,e01e8e933ad574b44bce5473ae486667", "data.v7Snapshot.stillOldSixCards", "got=" + got7);
        R.Ok(v8.Count == 2 && got8 == "GSC69,SOR27", "data.v8Snapshot.stillOldTwoCards", "got=" + got8);
        R.Ok(v9.Count == 4 && got9 == "DA47,SOR43,SW54,TAU55", "data.v9Snapshot.stillOldFourCards", "got=" + got9);
        R.Ok(v10.Count == 11 && got10 == "4eec3b13d157dae48b14ed412169e692,507f79fa60945d04e93fe806aca912b7,6ba4b132d24528844a86304f8ce67833,7693f2b21b2f85644b739da990bc2216,9215799995ff7a941b14737e27021032,98d3c65702746b04baf7f5ead1a9e507,GOF33,GOF45,aa45079b714e3ff498549e533c5954a1,b3735ef3d1408d544b0947e31f898e20,d19e8b68aaa9a884781d06697ad237a6", "data.v10Snapshot.stillOldElevenCards", "got=" + got10);
        R.Ok(v11.Count == 4 && got11 == "9238c27730a0c424288d46ed0f4a742c,SAU38,TL42,eb17cd22c6a5d7941a7456838d927ab1", "data.v11Snapshot.stillOldFourCards", "got=" + got11);
        R.Ok(Drift == 0 && ZeroCounts(), "data.scan.noDriftNoCounts", Counters());

        for (int k = 0; k < ExpectedIds.Length; k++)
        {
            string id = ExpectedIds[k]; var c = Get(pool, id); var tc = CardAbilitiesTruth.Find(id);
            R.Ok(c != null && tc != null, "data." + id + ".present", c == null || tc == null ? "missing" : c.Name);
            if (c == null || tc == null) continue;
            var snaps = RuleCore.StructuredAtomKeywordUnitPositiveStatsSnapshotForTest(c);
            var s = snaps != null && snaps.Length == 1 ? snaps[0] : null;
            bool head = s != null && s.CardId == id && s.Name == ExpectedNames[k] && s.Lane == Lane && s.Atom == Stats && s.Keyword == ExpectedKw[k] && s.TriggerNumber == ExpectedTrigger[k] && s.Amount == 0;
            R.Ok(head, "data." + id + ".snapshot.head", s == null ? "null" : s.CardId + "/" + s.Name + "/" + s.Lane + "/" + s.Atom + "/kw=" + (s.Keyword ?? "null") + "/trig=" + s.TriggerNumber + "/amt=" + s.Amount);
            bool kinds = s != null && s.StepKinds != null && s.StepKinds.Length == 1 && s.StepKinds[0] == Stats && s.StepAmounts != null && s.StepAmounts.Length == 1 && s.StepAmounts[0] == 0 && s.StepTargetShapes != null && s.StepTargetShapes.Length == 1 && s.StepTargetShapes[0] == ExpectedShape[k];
            R.Ok(kinds, "data." + id + ".snapshot.singleAddStatsStep.amountZero.shape", s == null || s.StepKinds == null ? "null" : string.Join("+", s.StepKinds) + " / " + Arr(s.StepAmounts) + " / " + string.Join("+", s.StepTargetShapes ?? new string[0]));
            bool stats = s != null && s.StepMelee != null && s.StepRanged != null && s.StepArmour != null && s.StepHealth != null && s.StepExpiry != null
                && s.StepMelee.Length == 1 && s.StepRanged.Length == 1 && s.StepArmour.Length == 1 && s.StepHealth.Length == 1 && s.StepExpiry.Length == 1
                && s.StepMelee[0] == ExpMelee[k] && s.StepRanged[0] == ExpRanged[k] && s.StepArmour[0] == ExpArmour[k] && s.StepHealth[0] == ExpHealth[k] && s.StepExpiry[0] == ExpectedExpiry[k];
            R.Ok(stats, "data." + id + ".snapshot.statsAndExpiry", s == null ? "null" : "m=" + Arr(s.StepMelee) + " r=" + Arr(s.StepRanged) + " a=" + Arr(s.StepArmour) + " h=" + Arr(s.StepHealth) + " exp=" + Arr(s.StepExpiry));
            bool noTrait = s != null && s.StepTraits != null && s.StepTraitValues != null && s.StepDormantMelee != null && s.StepDormantRanged != null && s.StepTraits.Length == 1 && s.StepTraitValues.Length == 1 && s.StepDormantMelee.Length == 1 && s.StepDormantRanged.Length == 1
                && s.StepTraits[0] == 0 && s.StepTraitValues[0] == 0 && s.StepDormantMelee[0] == 0 && s.StepDormantRanged[0] == 0;
            R.Ok(noTrait, "data." + id + ".snapshot.noTraitFields", s == null ? "null" : "traits=" + Arr(s.StepTraits) + " dm=" + Arr(s.StepDormantMelee));
            R.Ok(RuleCore.StructuredAtomOwnsKeywordUnitPositiveStatsForTest(c), "data." + id + ".ownsV12", "owns v12 lane");
            bool anyOld = RuleCore.StructuredAtomOwnsTacticBodyForTest(c) || RuleCore.StructuredAtomOwnsBuffOthersTacticForTest(c) || RuleCore.StructuredAtomOwnsDamageStunTa90TacticForTest(c) || RuleCore.StructuredAtomOwnsBuffOnlyTacticForTest(c) || RuleCore.StructuredAtomOwnsTimedBuffTacticForTest(c)
                || RuleCore.StructuredAtomOwnsFriendlyAddStatsKeywordForTest(c) || RuleCore.StructuredAtomOwnsUnitAddTraitKeywordForTest(c) || RuleCore.StructuredAtomOwnsTacticDamageRowsForTest(c) || RuleCore.StructuredAtomOwnsPositiveStatsTacticForTest(c) || RuleCore.StructuredAtomOwnsFixedDamageBodyForTest(c);
            R.Ok(!anyOld, "data." + id + ".notAnyOldForTestPredicate", "old predicates must stay on old sets");
            R.Ok(RuleCore.StructuredAtomKeywordForCardForTest(c) == ExpectedKw[k] && RuleCore.StructuredAtomOwnsKeywordForTest(c, ExpectedKw[k]), "data." + id + ".genericKeywordFaceReportsV12BoundKeyword", "kwForCard=" + (RuleCore.StructuredAtomKeywordForCardForTest(c) ?? "null"));
            string[] wrongKw = k == 2 ? new[] { "regiment", "penitence", "ecstasy" } : new[] { "ambush", "penitence", "ecstasy" };
            bool wrongOk = true; for (int w = 0; w < wrongKw.Length; w++) wrongOk &= !RuleCore.StructuredAtomOwnsKeywordForTest(c, wrongKw[w]);
            R.Ok(wrongOk, "data." + id + ".rejectsOtherBoundKeywords", string.Join("/", wrongKw));
            R.Ok(!RuleCore.StructuredTraitBuffOwnsKeywordForTest(c, ExpectedKw[k]), "data." + id + ".w2TraitBuffTableUntouched", "W2 must not own " + ExpectedKw[k]);
            var s6 = RuleCore.StructuredAtomBuffOnlySnapshotForTest(c); var s7 = RuleCore.StructuredAtomBuffOnlyTimedSnapshotForTest(c); var s8 = RuleCore.StructuredAtomUnitAddTraitSnapshotForTest(c); var s9 = RuleCore.StructuredAtomTacticDamageRowsSnapshotForTest(c); var s10 = RuleCore.StructuredAtomPositiveStatsSnapshotForTest(c); var s11 = RuleCore.StructuredAtomFixedDamageBodySnapshotForTest(c);
            R.Ok(Empty(RuleCore.StructuredAtomSnapshotForTest(c)) && Empty(s6) && Empty(s7) && Empty(s8) && Empty(s9) && Empty(s10) && Empty(s11), "data." + id + ".onlyV12SnapshotSurface", "generic/v6..v11 surfaces must stay empty for v12");

            // truth 事实表
            var abils = tc.abilities; var ab = abils != null && abils.Length == 1 ? abils[0] : null; var lgs = ab != null ? ab.logic : null; var lg = lgs != null && lgs.Length == 1 ? lgs[0] : null;
            R.Ok(tc.cardType == 0 && tc.targeted == 0 && tc.hasActiveAbility == 0 && tc.hasAlternativeAbility == 0 && ab != null && lgs != null && lgs.Length == 1 && lg != null, "data." + id + ".truth.singleAbilityRow", "ct=" + tc.cardType + " targeted=" + tc.targeted + " ab=" + (ab != null) + " rows=" + (lgs == null ? -1 : lgs.Length));
            R.Ok(string.Equals(RuleCore.StructuredGatedTraitGateCanonForTest(ab) ?? "", ExpectedAbCanon[k], StringComparison.Ordinal), "data." + id + ".canon.ability", "got=[" + (RuleCore.StructuredGatedTraitGateCanonForTest(ab) ?? "null") + "]");
            R.Ok(string.Equals(RuleCore.StructuredGatedTraitLogicCanonForTest(lg) ?? "", ExpectedLogicCanon[k], StringComparison.Ordinal), "data." + id + ".canon.logic0", "got=[" + (RuleCore.StructuredGatedTraitLogicCanonForTest(lg) ?? "null") + "]");
            bool truthHead = ab.trigger == ExpectedTrigger[k] && ab.abilityContext == ExpectedCtx[k] && ab.triggerValue == 0 && ab.priority == 0 && ab.randomAbilityChoice == 0
                && RuleCore.TruthCriteriaAbsentForTest(ab.actingCardCriteria) && RuleCore.TruthCriteriaAbsentForTest(ab.targetCriteria) && RuleCore.TruthCriteriaAbsentForTest(ab.boardCriteria) && RuleCore.TruthCriteriaAbsentForTest(ab.multiCountCriteria);
            R.Ok(truthHead, "data." + id + ".truth.abilityHead", "trigger=" + ab.trigger + " ctx=" + ab.abilityContext + " tv=" + ab.triggerValue + " prio=" + ab.priority);
            var b = lg.buff; var d = lg.damage; var dm = lg.targetCriteria;
            bool lgOk = lg.chosenAbility == ExpectedCa[k] && lg.playersAffected == ExpectedPa[k] && lg.furtherMultiplier == 0 && lg.chanceOfHappening == 0 && lg.checkIfCasterInPlay == 0 && RuleCore.TruthCriteriaAbsentForTest(lg.multiplier);
            bool payloadNeutral = d == null || (d.minDamage == 0 && d.maxDamage == 0 && d.damageType == 0 && d.valueOptions == 0);
            payloadNeutral &= lg.heal == null || (lg.heal.minValue == 0 && lg.heal.maxValue == 0 && lg.heal.valueOptions == 0);
            payloadNeutral &= lg.handBuff == null || (lg.handBuff.playersAffected == 0 && lg.handBuff.limitedUses == 0 && lg.handBuff.numberOfUses == 0 && TruthBuffAllZero(lg.handBuff.cardEffect) && (lg.handBuff.targetCriteria == null || RuleCore.TruthCriteriaAbsentForTest(lg.handBuff.targetCriteria)));
            payloadNeutral &= lg.manaBuff == null || (lg.manaBuff.manaAmount == 0 && lg.manaBuff.friendlyPlayer == 0 && lg.manaBuff.enemyPlayer == 0 && lg.manaBuff.createMana == 0 && lg.manaBuff.refillMana == 0 && lg.manaBuff.untilEndOfTurn == 0 && lg.manaBuff.psychicMana == 0 && lg.manaBuff.plasmaMana == 0 && lg.manaBuff.spiritStoneMana == 0 && lg.manaBuff.faithMana == 0 && lg.manaBuff.questPoints == 0);
            payloadNeutral &= lg.summon == null || ((lg.summon.unitsToSummon == null || lg.summon.unitsToSummon.Length == 0) && lg.summon.isForEnemy == 0 && lg.summon.createAtPos == 0 && lg.summon.moveToPos == 0 && lg.summon.summonAllTargets == 0 && lg.summon.chooseCardInPlay == 0 && lg.summon.keepEffects == 0 && lg.summon.shouldRemoveFromCemetery == 0);
            R.Ok(lgOk && payloadNeutral, "data." + id + ".truth.logicCoreAndSiblingPayloadsNeutral", "ca=" + lg.chosenAbility + " pa=" + lg.playersAffected + " fm=" + lg.furtherMultiplier + " chance=" + lg.chanceOfHappening + " neutral=" + payloadNeutral);
            int expEnd = ExpectedExpiry[k] == 1 ? 1 : 0;
            bool bOk = b != null && b.buffType == 1 && b.meleeAttackChange == ExpMelee[k] && b.rangeAttackChange == ExpRanged[k] && b.armourChange == ExpArmour[k] && b.healthChange == ExpHealth[k]
                && b.meleeAttackValueOptions == 0 && b.rangeAttackValueOptions == 0 && b.armourValueOptions == 0 && b.healthValueOptions == 0 && b.costChange == 0 && b.costValueOptions == 0 && b.randomValueChange == 0
                && b.trait == 0 && b.traitValue == 0 && b.newRace == 0 && b.triggerEnchantAnim == 0 && b.extrinsic == 0 && b.extrinsicVariable == 0 && b.permanentBuff == 0 && b.doNotStack == 0
                && b.markOfChaosType == 0 && b.daemonHostType == 0 && b.mutationType == 0 && string.IsNullOrEmpty(b.effectName) && string.IsNullOrEmpty(b.effectText) && (b.enchantment == null || (b.enchantment.m_FileID == 0 && b.enchantment.m_PathID == 0))
                && b.untilEndOfTurn == expEnd && b.untilPlayerTurnStart == 0 && b.untilEnemyTurnStart == 0 && b.untilFollowingPlayerTurnStart == 0 && b.untilNextAttack == 0;
            R.Ok(bOk, "data." + id + ".truth.buffExact", b == null ? "null" : "bt=" + b.buffType + " m/r/a/h=" + b.meleeAttackChange + "/" + b.rangeAttackChange + "/" + b.armourChange + "/" + b.healthChange + " until=" + b.untilEndOfTurn + "/" + b.untilPlayerTurnStart + "/" + b.untilEnemyTurnStart + "/" + b.untilFollowingPlayerTurnStart + "/" + b.untilNextAttack);
            bool dmOk = dm != null && dm.targetsAffected == ExpTa[k] && dm.friendlyUnits == ExpFriendly[k] && dm.enemyUnits == 0 && dm.includeHero == ExpHero[k] && dm.includeMinions == ExpMinions[k] && dm.includeRemnants == 0 && dm.includeSelf == ExpSelf[k]
                && dm.includeSpells == 0 && dm.includeWhispers == 0 && dm.includeWeapons == 0 && dm.includeHeroParts == 0 && dm.excludeNotSelf == 0 && dm.excludeSimilarCards == 0 && dm.excludeTargetted == 0 && dm.excludeFriendlyHero == 0 && dm.excludeEnemyHero == 0
                && dm.chosenArmy == 0 && dm.armyFilter == 0 && dm.keywordFilter == 0 && dm.excludeRace == 0 && dm.traitsFilter == 0 && dm.excludeTrait == 0 && dm.conditionsFilter == 0 && dm.excludeCondition == 0
                && dm.maxTargets == 0 && dm.targetSelectMethod == 0 && dm.attackFilter == 0 && dm.attackFilterOption == 0 && dm.currentHealthFilter == 0 && dm.currentHealthFilterOption == 0 && dm.manaCostFilter == 0 && dm.manaCostFilterOption == 0
                && dm.rarityFilter == 0 && dm.rarityFilterOption == 0 && dm.spellType == 0 && dm.selectFromChooseResolution == 0 && dm.playerTurn == 0 && dm.countOptions == 0 && dm.triggerIf == 0 && dm.referenceValue == 0
                && (dm.filterSpecificCards == null || dm.filterSpecificCards.Length == 0) && (dm.excludeEnchantments == null || dm.excludeEnchantments.Length == 0) && (dm.countCriteria == null || RuleCore.TruthCriteriaAbsentForTest(dm.countCriteria.ToCriteriaDto()));
            R.Ok(dmOk, "data." + id + ".truth.criteriaExact", dm == null ? "null" : "ta=" + dm.targetsAffected + " fr=" + dm.friendlyUnits + " hero/min/self=" + dm.includeHero + "/" + dm.includeMinions + "/" + dm.includeSelf + " max=" + dm.maxTargets);

            // runtime CardDef projection
            bool rtHead = c.IsUnit && c.CardType == 0 && c.Targeted == 0 && c.Cost == ExpCost[k] && c.InventoryOptions == 0 && c.ShowInCollectionOptions == 5 && !c.CantBeRandomlyCreated;
            R.Ok(rtHead, "data." + id + ".runtime.unit.visible.targeted0.cost", "isUnit=" + c.IsUnit + " ct=" + c.CardType + " targeted=" + c.Targeted + " cost=" + c.Cost + " inv=" + c.InventoryOptions + " show=" + c.ShowInCollectionOptions + " cant=" + c.CantBeRandomlyCreated);
            var rows = c.TriggerAbilityRowsOf(ExpectedTrigger[k]); var idxs = c.TriggerAbilityIndices;
            bool rtRows = rows != null && rows.Length == 1 && idxs != null && idxs.Length == 1 && rows[0] != null && idxs[0] != null
                && rows[0].Ab == 0 && rows[0].Lg == 0 && rows[0].Trigger == ExpectedTrigger[k] && rows[0].TriggerValue == 0 && rows[0].Ca == ExpectedCa[k] && rows[0].Pa == ExpectedPa[k]
                && idxs[0].Ab == 0 && idxs[0].Lg == 0 && idxs[0].Trigger == ExpectedTrigger[k] && idxs[0].TriggerValue == 0 && idxs[0].Ca == ExpectedCa[k] && idxs[0].Pa == ExpectedPa[k];
            R.Ok(rtRows, "data." + id + ".runtime.triggerRowsAndIndices", rows == null ? "null" : "rows=" + rows.Length + " idx=" + (idxs == null ? "null" : idxs.Length.ToString()) + " ca=" + rows[0].Ca + " trig=" + rows[0].Trigger + " pa=" + rows[0].Pa);
            var cs = c.AbilityTargetCriteriaAt(0, 0);
            bool rtCrit = c.AbilityTargetCriteriaVersioned && cs != null && cs.PlayerTurn == -1 && cs.TargetsAffected == ExpTa[k] && cs.FriendlyUnits == ExpFriendly[k] && cs.EnemyUnits == 0 && cs.IncludeHero == ExpHero[k] && cs.IncludeMinions == ExpMinions[k] && cs.IncludeRemnants == 0 && cs.IncludeSelf == ExpSelf[k]
                && cs.IncludeSpells == 0 && cs.IncludeWhispers == 0 && cs.IncludeWeapons == 0 && cs.IncludeHeroParts == 0 && cs.ExcludeNotSelf == 0 && cs.ExcludeSimilarCards == 0 && cs.ExcludeTargetted == 0 && cs.ExcludeFriendlyHero == 0 && cs.ExcludeEnemyHero == 0
                && cs.ChosenArmy == 0 && cs.ArmyFilter == 0 && cs.KeywordFilter == 0 && cs.ExcludeRace == 0 && cs.TraitsFilter == 0 && cs.ExcludeTrait == 0 && cs.MaxTargets == 0 && cs.TargetSelectMethod == 0
                && cs.AttackFilter == 0 && cs.AttackFilterOption == 0 && cs.CurrentHealthFilter == 0 && cs.CurrentHealthFilterOption == 0 && cs.ManaCostFilter == 0 && cs.ManaCostFilterOption == 0 && cs.RarityFilter == 0 && cs.RarityFilterOption == 0
                && cs.SpellType == 0 && cs.SelectFromChooseResolution == 0 && (cs.FilterSpecificCardIds == null || cs.FilterSpecificCardIds.Length == 0) && (cs.ExcludeEnchantmentIds == null || cs.ExcludeEnchantmentIds.Length == 0);
            R.Ok(rtCrit, "data." + id + ".runtime.criteria36", cs == null ? "null" : "pt=" + cs.PlayerTurn + " ta=" + cs.TargetsAffected + " fr=" + cs.FriendlyUnits + " hero/min/rem/self=" + cs.IncludeHero + "/" + cs.IncludeMinions + "/" + cs.IncludeRemnants + "/" + cs.IncludeSelf);
            var buffs = CardDatabase.AbilityBuffsOf(c);
            bool rtBuff = buffs != null && buffs.Count == 1 && RuntimeBuffOk(buffs[0], k);
            R.Ok(rtBuff, "data." + id + ".runtime.abilityBuffExact", buffs == null ? "null" : "count=" + buffs.Count);
            bool rtPay = c.HasAbilityDamage && c.HasAbilityHeal && c.HasAbilityManaBuff && c.HasAbilitySummon && c.AbilityHealSole() == null && c.AbilityManaBuffSole() == null;
            var rd = c.AbilityDamageAt(0, 0); var rs = c.AbilitySummonAt(0, 0);
            rtPay &= rd != null && rd.Ab == 0 && rd.Lg == 0 && rd.Min == 0 && rd.Max == 0 && rd.ValueOptions == 0 && rd.Type == 0 && c.AbilityHealAt(0, 0) == null && c.AbilityManaBuffAt(0, 0) == null
                && rs != null && rs.Ab == 0 && rs.Lg == 0 && rs.IsForEnemy == 0 && rs.CreateAtPos == 0 && rs.MoveToPos == 0 && rs.SummonAllTargets == 0 && rs.ChooseCardInPlay == 0 && rs.KeepEffects == 0 && rs.ShouldRemoveFromCemetery == 0 && (rs.UnitsToSummon == null || rs.UnitsToSummon.Length == 0);
            R.Ok(rtPay, "data." + id + ".runtime.damageHealManaSummonPlaceholdersNeutral", "dmg=" + (rd == null ? "null" : rd.Min + "-" + rd.Max + "/" + rd.Type + "/" + rd.ValueOptions));
            R.Ok(c.AbilityActingCriteriaVersioned && c.AbilityActingCriteriaRowCount == 0 && c.AbilityActingCriteriaAt(0) == null && c.AbilityLevelCriteriaVersioned && c.AbilityLevelCriteriaRowCount == 0 && c.AbilityLevelCriteriaAt(0) == null && c.ConditionsVersioned && c.Conditions != null && c.Conditions.Count == 0, "data." + id + ".runtime.actingLevelConditionsEmpty", "acting=" + c.AbilityActingCriteriaRowCount + " level=" + c.AbilityLevelCriteriaRowCount);
        }
        R.Ok(Exec == 0 && Steps == 0 && Applied == 0 && Stunned == 0 && Buffed == 0 && Declined == 0 && Drift == 0, "data.snapshotOnly.noExecutionNoDrift", Counters());

        // 旧 lane 卡 + 未收邻形：均不归 v12（事实表外静默 false 零 Drift）
        string[] notOurs =
        {
            "AM45", "AM50", "GOF72", "SOR40", "TAU73", "UM33", "DA50", "GOF101", "SAU44", "TAU43", "TAU74", "e01e8e933ad574b44bce5473ae486667", "SOR27", "GSC69", "TL44", "GOF98", "AM74", "EC7", "BL73", "AM42", "ASH45", "AM25", "EC25", "GSC9", "AM29", "AM32", "EC5", "GSC11", "SOR21", "SOR32", "GSC28",
            "DA47", "SOR43", "SW54", "TAU55", "GOF33", "GOF45", "TL42", "SAU38", "AM12", "ASH62", "ASH68", "SW5", "GSC72",
            "SOR8", "SOR10", "GSC16", "EC57", "GOF17", "UM3", "AM31", "EC19", "EC30", "GSC20", "GSC25", "EC28", "SOR23", "BL12", "BL21", "DA70", "SAU4", "GOF66", "GOF79", "SOR15", "SOR26", "AM7", "EC24", "EC27", "GSC57", "GOF81", "SOR33", "ASH16", "TL63",
        };
        for (int i = 0; i < notOurs.Length; i++)
        {
            var c = Get(pool, notOurs[i]);
            var s12 = c == null ? null : RuleCore.StructuredAtomKeywordUnitPositiveStatsSnapshotForTest(c);
            R.Ok(c != null && !RuleCore.StructuredAtomOwnsKeywordUnitPositiveStatsForTest(c) && Empty(s12), "data.notV12." + notOurs[i], c == null ? "missing" : "must not own v12");
        }
        string[] uncollected = { "SOR8", "SOR10", "GSC16", "EC57", "GOF17", "UM3" };
        for (int i = 0; i < uncollected.Length; i++)
        {
            var c = Get(pool, uncollected[i]);
            bool anyAtom = c != null && (!Empty(RuleCore.StructuredAtomSnapshotForTest(c)) || RuleCore.StructuredAtomKeywordForCardForTest(c) != null || !Empty(RuleCore.StructuredAtomBuffOnlySnapshotForTest(c)) || !Empty(RuleCore.StructuredAtomBuffOnlyTimedSnapshotForTest(c)) || !Empty(RuleCore.StructuredAtomUnitAddTraitSnapshotForTest(c)) || !Empty(RuleCore.StructuredAtomTacticDamageRowsSnapshotForTest(c)) || !Empty(RuleCore.StructuredAtomPositiveStatsSnapshotForTest(c)) || !Empty(RuleCore.StructuredAtomFixedDamageBodySnapshotForTest(c)));
            R.Ok(c != null && !anyAtom, "data.uncollectedNeighbors.notOwnedByAnyAtomLane." + uncollected[i], c == null ? "missing" : "anyAtom=" + anyAtom);
        }
        R.Ok(Drift == 0 && ZeroCounts(), "data.notOursScan.noDriftNoCounts", Counters());
        ResetMine();
    }
    /// <summary>truth DTO 的 BuffDto 是否缺席/全零（Unity JsonUtility 把嵌套对象物化成非 null 全零；handBuff.cardEffect 即此形）。</summary>
    static bool TruthBuffAllZero(CardAbilitiesTruth.BuffDto b)
    {
        if (b == null) return true;
        return b.triggerEnchantAnim == 0 && b.extrinsic == 0 && b.extrinsicVariable == 0 && b.untilEndOfTurn == 0 && b.untilPlayerTurnStart == 0 && b.untilEnemyTurnStart == 0 && b.untilFollowingPlayerTurnStart == 0 && b.untilNextAttack == 0
            && b.buffType == 0 && b.trait == 0 && b.traitValue == 0 && b.newRace == 0 && b.meleeAttackChange == 0 && b.meleeAttackValueOptions == 0 && b.rangeAttackChange == 0 && b.rangeAttackValueOptions == 0
            && b.armourChange == 0 && b.armourValueOptions == 0 && b.healthChange == 0 && b.healthValueOptions == 0 && b.costChange == 0 && b.costValueOptions == 0 && b.randomValueChange == 0
            && b.permanentBuff == 0 && b.doNotStack == 0 && b.markOfChaosType == 0 && b.daemonHostType == 0 && b.mutationType == 0 && string.IsNullOrEmpty(b.effectName) && string.IsNullOrEmpty(b.effectText)
            && (b.enchantment == null || (b.enchantment.m_FileID == 0 && b.enchantment.m_PathID == 0));
    }
    static bool RuntimeBuffOk(CardDatabase.AbilityBuffSpec b, int k)
    {
        if (b == null) return false;
        if (b.Ab != 0 || b.Lg != 0 || b.IsHandBuff) return false;
        if (b.BuffType != 1 || b.MeleeAttackChange != ExpMelee[k] || b.RangeAttackChange != ExpRanged[k] || b.ArmourChange != ExpArmour[k] || b.HealthChange != ExpHealth[k]) return false;
        if (b.MeleeAttackValueOptions != 0 || b.RangeAttackValueOptions != 0 || b.ArmourValueOptions != 0 || b.HealthValueOptions != 0) return false;
        if (b.CostChange != 0 || b.CostValueOptions != 0 || b.RandomValueChange != 0) return false;
        if (b.Trait != 0 || b.TraitValue != 0 || b.NewRace != 0) return false;
        if (b.PermanentBuff != 0 || b.DoNotStack != 0 || b.MarkOfChaosType != 0 || b.DaemonHostType != 0 || b.MutationType != 0) return false;
        if (b.Extrinsic != 0 || b.ExtrinsicVariable != 0) return false;
        int e = ExpectedExpiry[k] == 1 ? 1 : 0;
        if (b.UntilEndOfTurn != e || b.UntilPlayerTurnStart != 0 || b.UntilEnemyTurnStart != 0 || b.UntilFollowingPlayerTurnStart != 0 || b.UntilNextAttack != 0) return false;
        if (!string.IsNullOrEmpty(b.EnchantmentId) || b.EnchantmentPathId != 0) return false;
        return true;
    }

    // ==================================================================================================
    //  POS：真手牌自然 PlayCard → 真实关键词触发（Regiment301 / Ambush670）→ TryExecuteStructuredAtomKeyword
    // ==================================================================================================
    static void PosAm14(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 10); var p0 = ctx.Players[0]; var hero0 = p0.Warlord; var hero1 = ctx.Players[1].Warlord;
        var def = Get(pool, "AM14"); var atkDef = Get(pool, "ASH62");
        if (def == null || atkDef == null) { R.Ok(false, "pos.AM14.setupPool", "null"); return; }
        string hero0B = Rich(hero0); int hero0Hp0 = hero0.Health; int evPlay = ctx.Events.Count; int energy0 = p0.Energy; int hand0 = p0.Hand.Count;
        int placed; int code = PlayFromHand(ctx, def, 0, out placed);
        var u = placed >= 0 && placed < BoardSpec.Size ? p0.Board[placed] : null;
        R.Ok(code == RuleCodes.OK && u != null && u.Card != null && u.Card.Id == "AM14" && placed != BoardSpec.WarlordSlot, "pos.AM14.naturalPlayCard.lands", "code=" + code + " placed=" + placed + " hand " + hand0 + "→" + p0.Hand.Count + " energy " + energy0 + "→" + p0.Energy);
        if (u == null) return;
        R.Ok(p0.Energy == energy0 - 3 && p0.Hand.Count == 0, "pos.AM14.playCost3AndHand", "energy=" + p0.Energy + " hand=" + p0.Hand.Count);
        int atk0 = u.Attack, r0 = u.RangedAttack, ar0 = u.Armor, hp0 = u.Health, mh0 = u.MaxHealth;
        R.Ok(atk0 == 1 && r0 == 4 && ar0 == 0 && hp0 == 4 && mh0 == 4 && TempCount(u) == 0 && !u.FaceDown && u.Has("regiment"), "pos.AM14.afterPlay.baseStatsOnlyNoTriggerYet", Rich(u));
        R.Ok(ZeroCounts() && CountLog(ctx, evPlay, "原子引擎[") == 0, "pos.AM14.deployOnlyDoesNotTrigger.zeroCountsNoAtomLog", Counters());
        int freeA = FirstFreeSlot(ctx, 0, 0); var attacker = freeA >= 0 ? PlaceReady(ctx, 0, freeA, atkDef) : null;
        if (attacker == null) { R.Ok(false, "pos.AM14.attackerSetup", "freeSlot=" + freeA); return; }
        int aAtk0 = attacker.Attack, aRng0 = attacker.RangedAttack, aArm0 = attacker.Armor, aHp0 = attacker.Health, hero0Rng0 = hero0.RangedAttack, hp1 = hero1.Health;
        R.Ok(attacker.RangedAttack > 0, "pos.AM14.rangedAttackerReady", Rich(attacker));
        int evAtk = ctx.Events.Count; int riAtk = ctx.RandomNumbersIndex; Kit k0 = Now();
        int rc = RuleCore.DeclareAttack(ctx, 0, freeA, 1, BoardSpec.WarlordSlot, ranged: true); RuleCore.PumpActionQueues(ctx);
        Kit k1 = Now(); string atomAtk = "";
        for (int i = evAtk; i < ctx.Events.Count; i++) if (ctx.Events[i] != null && ctx.Events[i].IndexOf("原子引擎[", StringComparison.Ordinal) >= 0) atomAtk += " <E" + i + ">" + ctx.Events[i];
        bool attackOk = rc == RuleCodes.OK;
        bool carrierOk = u.RangedAttack == r0 + 1 && u.Attack == atk0 && u.Armor == ar0 && u.Health == hp0 && u.MaxHealth == mh0 && TempCount(u) == 0 && u.IsAlive;
        bool othersOk = hero0.RangedAttack == hero0Rng0 && hero0.Health == hero0Hp0 && attacker.Attack == aAtk0 && attacker.RangedAttack == aRng0 && attacker.Armor == aArm0 && attacker.Health == aHp0 && TempCount(attacker) == 0 && hero1.Health < hp1;
        bool deltaOk = DeltaOk(k0, k1, 1, 1, 1); bool rngSame = ctx.RandomNumbersIndex == riAtk;
        int i0 = LogIdx(ctx, evAtk, "原子引擎[AddStats]·AM14·regiment·step0"); int i1 = LogIdx(ctx, evAtk, "原子引擎[AddStats]·AM14·regiment：按 truth logic 行序组合结算完成 1 步（buffHits=1）");
        string L0 = EvAt(ctx, i0), L1 = EvAt(ctx, i1);
        bool logOk = i0 >= 0 && i1 > i0 && CountLog(ctx, evAtk, "原子引擎[") == 2 && CountLog(ctx, evAtk, "给了 1 个目标") == 0;
        bool textOk = L0.Contains("组合步骤 0/1 ca40 buffSelf（ta20_self_buffSelf · permanent(永久无到期) addStats 固定值 fold=1）melee+0 ranged+1 armour+0 health+0 ⇒ 生效 1/1 个目标")
            && L0.Contains("#0 Autocannon Squad(slot=" + placed + ",自己)") && L0.Contains("Attack 1→1 RangedAttack 4→5 Armour 0→0 Health 4/4→4/4 ✓") && L1.Contains("计数[") && L1.Contains("buffHits=1");
        R.Ok(attackOk && carrierOk, "pos.AM14.realRangedAttackTriggersRegiment.carrierRanged+1PermanentOnly", "rc=" + rc + " carrier[" + Rich(u) + "] atomEvents=[" + atomAtk + "]");
        R.Ok(othersOk, "pos.AM14.othersUntouched.heroAttackerUnchanged.enemyTookNormalAttack", "hero0[" + Rich(hero0) + "] attacker[" + Rich(attacker) + "] hero1 hp " + hp1 + "→" + hero1.Health);
        R.Ok(Exec == 1 && Steps == 1 && Buffed == 1 && Declined == 0 && Applied == 0 && Stunned == 0 && Drift == 0 && deltaOk && rngSame, "pos.AM14.countersDelta.exec1_steps1_buffed1.rngSame", Counters() + " delta[" + KitDelta(k0, k1) + "] rng " + riAtk + "→" + ctx.RandomNumbersIndex);
        R.Ok(logOk && textOk, "pos.AM14.atomLogs.step0_summaryOnly.exactText", L0 + " || " + L1 + " || " + Tail(ctx, evAtk, 10));
        if (rc != RuleCodes.OK || !carrierOk) { R.Ok(false, "pos.AM14.stopOnMiss", "carrier not buffed as expected"); return; }
        // 永久：过完整一轮（自己末 → 对手始 → 对手末 → 自己下回合始）仍 Ranged+1、Temp0、计数不增
        for (int round = 0; round < 2; round++)
        {
            EndAndPump(ctx);
            R.Ok(u.Health > 0 && u.RangedAttack == r0 + 1 && u.Attack == atk0 && u.Armor == ar0 && u.MaxHealth == mh0 && TempCount(u) == 0 && Exec == 1 && Steps == 1 && Buffed == 1 && Declined == 0 && Drift == 0, "pos.AM14.permanent.afterEndTurn" + round + ".stillRanged+1", "active=" + ctx.Active + " turn=" + ctx.Turn + " " + Rich(u) + " " + Counters());
            BeginAndPump(ctx);
            R.Ok(u.Health > 0 && u.RangedAttack == r0 + 1 && u.Attack == atk0 && u.Armor == ar0 && u.MaxHealth == mh0 && TempCount(u) == 0 && Exec == 1 && Steps == 1 && Buffed == 1 && Declined == 0 && Drift == 0, "pos.AM14.permanent.afterBeginTurn" + round + ".stillRanged+1", "active=" + ctx.Active + " turn=" + ctx.Turn + " " + Rich(u) + " " + Counters());
        }
        R.Ok(Temps(u).StartsWith("tempBuffs[0]=", StringComparison.Ordinal), "pos.AM14.noTempBuffShape", Temps(u));
        ResetMine();
    }

    static void PosAm37(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 20); var p0 = ctx.Players[0]; var p1 = ctx.Players[1]; var hero0 = p0.Warlord; var hero1 = p1.Warlord;
        var def = Get(pool, "AM37"); var atkDef = Get(pool, "ASH62"); var remDef = Get(pool, "SW5");
        if (def == null || atkDef == null || remDef == null) { R.Ok(false, "pos.AM37.setupPool", "null"); return; }
        int evPlay = ctx.Events.Count; int energy0 = p0.Energy; int hand0 = p0.Hand.Count;
        int placed; int code = PlayFromHand(ctx, def, 0, out placed);
        var u = placed >= 0 && placed < BoardSpec.Size ? p0.Board[placed] : null;
        R.Ok(code == RuleCodes.OK && u != null && u.Card != null && u.Card.Id == "AM37" && placed != BoardSpec.WarlordSlot, "pos.AM37.naturalPlayCard.lands", "code=" + code + " placed=" + placed + " hand " + hand0 + "→" + p0.Hand.Count + " energy " + energy0 + "→" + p0.Energy);
        if (u == null) return;
        R.Ok(p0.Energy == energy0 - 9 && p0.Hand.Count == 0, "pos.AM37.playCost9AndHand", "energy=" + p0.Energy + " hand=" + p0.Hand.Count);
        int uAtk0 = u.Attack, uRng0 = u.RangedAttack, uArm0 = u.Armor, uHp0 = u.Health, uMh0 = u.MaxHealth, hero0Atk0 = hero0.Attack, hero0Rng0 = hero0.RangedAttack, hero0Arm0 = hero0.Armor, hero0Hp0 = hero0.Health, hero0Mh0 = hero0.MaxHealth;
        R.Ok(uAtk0 == 6 && uRng0 == 9 && uArm0 == 1 && uHp0 == 9 && uMh0 == 9 && TempCount(u) == 0 && !u.FaceDown && u.Has("regiment"), "pos.AM37.afterPlay.baseStatsOnlyNoTriggerYet", Rich(u));
        R.Ok(ZeroCounts() && CountLog(ctx, evPlay, "原子引擎[") == 0, "pos.AM37.deployOnlyDoesNotTrigger.zeroCountsNoAtomLog", Counters());
        int slotA1 = FirstFreeSlot(ctx, 0, 0); var a1 = slotA1 >= 0 ? PlaceReady(ctx, 0, slotA1, atkDef) : null;
        int slotA2 = a1 != null ? FirstFreeSlot(ctx, 0, 0) : -1; var a2 = slotA2 >= 0 ? PlaceReady(ctx, 0, slotA2, atkDef) : null;
        int slotRem = a2 != null ? FirstFreeSlot(ctx, 0, 0) : -1; var rem = slotRem >= 0 ? PlaceReady(ctx, 0, slotRem, remDef) : null; if (rem != null) rem.IsRemnant = true;
        var enemyDef = Probe("B506_AM37_ENEMY_UNIT", 1, 20, 1);
        int slotEnemy = FirstFreeSlot(ctx, 1, 0); var enemy = slotEnemy >= 0 ? PlaceReady(ctx, 1, slotEnemy, enemyDef) : null;
        if (a1 == null || a2 == null || rem == null || enemy == null) { R.Ok(false, "pos.AM37.boardSetup", "a1=" + slotA1 + " a2=" + slotA2 + " rem=" + slotRem + " enemy=" + slotEnemy); return; }
        R.Ok(rem.IsRemnant && rem.IsAlive && rem.Card != null && rem.Card.IsUnit, "pos.AM37.remnantWitnessSetup", Rich(rem));
        int a1Atk0 = a1.Attack, a1Rng0 = a1.RangedAttack, a2Atk0 = a2.Attack, a2Rng0 = a2.RangedAttack, remRng0 = rem.RangedAttack, remAtk0 = rem.Attack, enemyAtk0 = enemy.Attack, enemyRng0 = enemy.RangedAttack, enemyHp0 = enemy.Health, hero1Rng0 = hero1.RangedAttack, hero1Hp0 = hero1.Health;
        int ev1 = ctx.Events.Count; int ri0 = ctx.RandomNumbersIndex; Kit k0 = Now();
        int rc1 = RuleCore.DeclareAttack(ctx, 0, slotA1, 1, BoardSpec.WarlordSlot, ranged: true); RuleCore.PumpActionQueues(ctx);
        Kit k1 = Now();
        bool firstDelta = DeltaOk(k0, k1, 1, 1, 4);
        bool firstStats = hero0.RangedAttack == hero0Rng0 + 1 && u.RangedAttack == uRng0 + 1 && a1.RangedAttack == a1Rng0 + 1 && a2.RangedAttack == a2Rng0 + 1
            && hero0.Attack == hero0Atk0 && hero0.Armor == hero0Arm0 && hero0.Health == hero0Hp0 && hero0.MaxHealth == hero0Mh0
            && u.Attack == uAtk0 && u.Armor == uArm0 && u.Health == uHp0 && u.MaxHealth == uMh0 && a2.Attack == a2Atk0;
        bool firstTemps = TempCount(hero0) == 1 && TempCount(u) == 1 && TempCount(a1) == 1 && TempCount(a2) == 1
            && CountRangedTemps(hero0, 1, 0) == 1 && CountRangedTemps(u, 1, 0) == 1 && CountRangedTemps(a1, 1, 0) == 1 && CountRangedTemps(a2, 1, 0) == 1;
        bool firstExcl = rem.RangedAttack == remRng0 && rem.Attack == remAtk0 && TempCount(rem) == 0 && enemy.Health == enemyHp0 && enemy.Attack == enemyAtk0 && enemy.RangedAttack == enemyRng0 && TempCount(enemy) == 0
            && hero1.RangedAttack == hero1Rng0 && TempCount(hero1) == 0 && hero1.Health == ctx.Players[1].Warlord.Health;
        int iS0 = LogIdx(ctx, ev1, "原子引擎[AddStats]·AM37·regiment·step0"); int iE0 = LogIdx(ctx, ev1, "原子引擎[AddStats]·AM37·regiment：按 truth logic 行序组合结算完成 1 步（buffHits=4）");
        string L0 = EvAt(ctx, iS0), LE0 = EvAt(ctx, iE0);
        bool firstLogOk = iS0 >= 0 && iE0 > iS0 && CountLog(ctx, ev1, "原子引擎[") == 2 && CountLog(ctx, ev1, "给了 1 个目标") == 0;
        bool firstText = L0.Contains("组合步骤 0/1 ca30 buffOthers（ta10_friendly_minions_hero_self · untilEndOfTurn(本回合结束撤) addStats 固定值 fold=1）melee+0 ranged+1 armour+0 health+0 ⇒ 生效 4/4 个目标")
            && CountSub(L0, "TempBuffs 0→1") == 4 && CountSub(L0, "✓") == 4 && L0.Contains("Dire Avenger") && L0.Contains("Rogal Dorn Tank(slot=" + placed + ",自己)") && L0.Contains("ranged+1")
            && LE0.Contains("buffHits=4") && !L0.Contains("B506_AM37_ENEMY_UNIT");
        R.Ok(rc1 == RuleCodes.OK && firstStats, "pos.AM37.firstRangedAttack.allFriendlyHeroCarrierTwoUnitsRanged+1", "rc=" + rc1 + " hero0[" + Rich(hero0) + "] AM37[" + Rich(u) + "] a1[" + Rich(a1) + "] a2[" + Rich(a2) + "]");
        R.Ok(firstTemps, "pos.AM37.firstTrigger.eachOf4TargetsOneRangedEotTempBuffValue1UntilMyNextTurnFalse", "hero0 " + Temps(hero0) + " | AM37 " + Temps(u) + " | a1 " + Temps(a1) + " | a2 " + Temps(a2));
        R.Ok(firstExcl, "pos.AM37.firstTrigger.friendlyRemnantEnemyUnitEnemyWarlordUntouched", "rem[" + Rich(rem) + "] enemy[" + Rich(enemy) + "] hero1[" + Rich(hero1) + "]");
        R.Ok(Exec == 1 && Steps == 1 && Buffed == 4 && Declined == 0 && Applied == 0 && Stunned == 0 && Drift == 0 && firstDelta, "pos.AM37.firstTrigger.counters.exec1_steps1_buffed4", Counters() + " delta[" + KitDelta(k0, k1) + "]");
        R.Ok(firstLogOk && firstText, "pos.AM37.firstTrigger.atomLogs.step0_summaryOnly.exactText", L0 + " || " + LE0);
        if (rc1 != RuleCodes.OK || !firstDelta || !firstTemps) { R.Ok(false, "pos.AM37.stopOnFirstMiss", "first trigger not as expected"); return; }
        // 第二次友军 ranged 攻击：同回合再次触发 → 每个友方目标再 +1（Ranged +2、两条 ranged TempBuff value1）
        int ev2 = ctx.Events.Count; Kit k1b = Now();
        int rc2 = RuleCore.DeclareAttack(ctx, 0, slotA2, 1, BoardSpec.WarlordSlot, ranged: true); RuleCore.PumpActionQueues(ctx);
        Kit k2 = Now();
        bool secondDelta = DeltaOk(k1b, k2, 1, 1, 4);
        bool secondStats = hero0.RangedAttack == hero0Rng0 + 2 && u.RangedAttack == uRng0 + 2 && a1.RangedAttack == a1Rng0 + 2 && a2.RangedAttack == a2Rng0 + 2
            && hero0.Attack == hero0Atk0 && hero0.Armor == hero0Arm0 && hero0.Health == hero0Hp0 && hero0.MaxHealth == hero0Mh0
            && u.Attack == uAtk0 && u.Armor == uArm0 && u.Health == uHp0 && u.MaxHealth == uMh0 && a1.Attack == a1Atk0 && a2.Attack == a2Atk0 && a2.Health == 4 && a2.RangedAttack == a2Rng0 + 2;
        bool secondTemps = TempCount(hero0) == 2 && TempCount(u) == 2 && TempCount(a1) == 2 && TempCount(a2) == 2
            && CountRangedTemps(hero0, 1, 0) == 2 && CountRangedTemps(u, 1, 0) == 2 && CountRangedTemps(a1, 1, 0) == 2 && CountRangedTemps(a2, 1, 0) == 2;
        bool secondExcl = rem.RangedAttack == remRng0 && TempCount(rem) == 0 && enemy.Health == enemyHp0 && enemy.Attack == enemyAtk0 && enemy.RangedAttack == enemyRng0 && TempCount(enemy) == 0 && hero1.RangedAttack == hero1Rng0 && TempCount(hero1) == 0;
        int iS1 = LogIdx(ctx, ev2, "原子引擎[AddStats]·AM37·regiment·step0"); int iE1 = LogIdx(ctx, ev2, "原子引擎[AddStats]·AM37·regiment：按 truth logic 行序组合结算完成 1 步（buffHits=4）");
        string L1 = EvAt(ctx, iS1), LE1 = EvAt(ctx, iE1);
        bool secondLogOk = iS1 >= 0 && iE1 > iS1 && CountLog(ctx, ev2, "原子引擎[") == 2 && CountSub(L1, "TempBuffs 1→2") == 4 && L1.Contains("RangedAttack 10→11") && LE1.Contains("计数[") && LE1.Contains("buffHits=4");
        bool rngSame = ctx.RandomNumbersIndex == ri0;
        R.Ok(rc2 == RuleCodes.OK && secondStats, "pos.AM37.secondRangedAttackSameTurn.retriggersAll4Ranged+2Total", "rc=" + rc2 + " hero0[" + Rich(hero0) + "] AM37[" + Rich(u) + "] a1[" + Rich(a1) + "] a2[" + Rich(a2) + "]");
        R.Ok(secondTemps, "pos.AM37.secondTrigger.eachOf4TargetsTwoRangedTempBuffs", "hero0 " + Temps(hero0) + " | AM37 " + Temps(u) + " | a1 " + Temps(a1) + " | a2 " + Temps(a2));
        R.Ok(secondExcl, "pos.AM37.secondTrigger.remnantEnemyStillUntouched", "rem[" + Rich(rem) + "] enemy[" + Rich(enemy) + "] hero1[" + Rich(hero1) + "]");
        R.Ok(Exec == 2 && Steps == 2 && Buffed == 8 && Declined == 0 && Applied == 0 && Stunned == 0 && Drift == 0 && secondDelta && rngSame, "pos.AM37.cumulativeCounters.exec2_steps2_buffed8.noRng", Counters() + " delta2[" + KitDelta(k1b, k2) + "] rng " + ri0 + "→" + ctx.RandomNumbersIndex);
        R.Ok(secondLogOk, "pos.AM37.secondTrigger.atomLogs.step0_summaryOnly.tempBuffs1to2", L1 + " || " + LE1);
        // EOT：自己回合结束+Pump → 全部 TempBuff 撤、Ranged 精确回基线；残骸/敌方从未变化；计数不变
        Kit kEnd0 = Now(); int evEnd = ctx.Events.Count;
        EndAndPump(ctx);
        Kit kEnd1 = Now();
        bool reverted = hero0.RangedAttack == hero0Rng0 && TempCount(hero0) == 0 && hero0.Attack == hero0Atk0 && hero0.Armor == hero0Arm0 && hero0.Health == hero0Hp0 && hero0.MaxHealth == hero0Mh0
            && u.RangedAttack == uRng0 && TempCount(u) == 0 && u.Attack == uAtk0 && u.Armor == uArm0 && u.Health == uHp0 && u.MaxHealth == uMh0
            && a1.RangedAttack == a1Rng0 && TempCount(a1) == 0 && a2.RangedAttack == a2Rng0 && TempCount(a2) == 0 && a2.Attack == a2Atk0;
        R.Ok(reverted, "pos.AM37.EOT.allFourTargetsRevertedToBaseline.temp0", "hero0[" + Rich(hero0) + "] AM37[" + Rich(u) + "] a1[" + Rich(a1) + "] a2[" + Rich(a2) + "] | hero0 " + Temps(hero0) + " | AM37 " + Temps(u));
        R.Ok(rem.RangedAttack == remRng0 && TempCount(rem) == 0 && enemy.Health == enemyHp0 && enemy.Attack == enemyAtk0 && enemy.RangedAttack == enemyRng0 && TempCount(enemy) == 0 && hero1.RangedAttack == hero1Rng0 && TempCount(hero1) == 0, "pos.AM37.EOT.remnantEnemyNeverBuff", "rem[" + Rich(rem) + "] enemy[" + Rich(enemy) + "] hero1[" + Rich(hero1) + "]");
        R.Ok(DeltaOk(kEnd0, kEnd1, 0, 0, 0) && Exec == 2 && Steps == 2 && Buffed == 8 && Declined == 0 && Drift == 0, "pos.AM37.EOT.countersFrozen.exec2_steps2_buffed8", Counters() + " delta[" + KitDelta(kEnd0, kEnd1) + "]");
        R.Ok(CountLog(ctx, evEnd, "原子引擎[") == 0, "pos.AM37.EOT.noExtraAtomLog", Tail(ctx, evEnd, 8));
        ResetMine();
    }

    static void PosGsc32(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 30); var p0 = ctx.Players[0]; var hero0 = p0.Warlord; var hero1 = ctx.Players[1].Warlord;
        var def = Get(pool, "GSC32");
        if (def == null) { R.Ok(false, "pos.GSC32.setupPool", "null"); return; }
        int evPlay = ctx.Events.Count; int energy0 = p0.Energy; int hand0 = p0.Hand.Count;
        int placed; int code = PlayFromHand(ctx, def, 0, out placed);
        var u = placed >= 0 && placed < BoardSpec.Size ? p0.Board[placed] : null;
        R.Ok(code == RuleCodes.OK && u != null && u.Card != null && u.Card.Id == "GSC32" && placed != BoardSpec.WarlordSlot, "pos.GSC32.naturalPlayCard.lands", "code=" + code + " placed=" + placed + " hand " + hand0 + "→" + p0.Hand.Count + " energy " + energy0 + "→" + p0.Energy);
        if (u == null) return;
        R.Ok(p0.Energy == energy0 - 7 && p0.Hand.Count == 0, "pos.GSC32.playCost7AndHand", "energy=" + p0.Energy + " hand=" + p0.Hand.Count);
        int atk0 = u.Attack, r0 = u.RangedAttack, ar0 = u.Armor, hp0 = u.Health, mh0 = u.MaxHealth;
        R.Ok(atk0 == 8 && r0 == 0 && ar0 == 1 && hp0 == 8 && mh0 == 8 && u.FaceDown && u.Has("ambush") && TempCount(u) == 0, "pos.GSC32.afterPlay.faceDownBaseArmour1NoTriggerYet", Rich(u));
        R.Ok(ZeroCounts() && CountLog(ctx, evPlay, "原子引擎[") == 0, "pos.GSC32.playOnlyDeploysFaceDown.zeroCountsNoAtomLog", Counters());
        int riBefore = ctx.RandomNumbersIndex;
        AdvanceFullRound(ctx);
        u = p0.Board[placed] ?? u;
        R.Ok(ctx.Active == 0 && u.FaceDown && u.Has("ambush") && u.Armor == ar0 && u.Health == hp0 && TempCount(u) == 0 && ZeroCounts() && ctx.RandomNumbersIndex == riBefore, "pos.GSC32.nextOwnTurn.stillFaceDownArmourStill1NothingYet", "active=" + ctx.Active + " turn=" + ctx.Turn + " " + Rich(u) + " " + Counters());
        int evAtk = ctx.Events.Count; int riAtk = ctx.RandomNumbersIndex; Kit k0 = Now(); int hp1 = hero1.Health;
        int ac = RuleCore.DeclareAttack(ctx, 0, placed, 1, BoardSpec.WarlordSlot, ranged: false); RuleCore.PumpActionQueues(ctx);
        Kit k1 = Now();
        bool revealed = !u.FaceDown && !u.Has("ambush") && u.IsAlive;
        bool armourOk = u.Armor == ar0 + 1 && u.Attack == atk0 && u.RangedAttack == r0 && u.MaxHealth == mh0 && u.Health == hp0 && TempCount(u) == 0;
        bool deltaOk = DeltaOk(k0, k1, 1, 1, 1); bool rngSame = ctx.RandomNumbersIndex == riAtk;
        int i0 = LogIdx(ctx, evAtk, "原子引擎[AddStats]·GSC32·ambush·step0"); int i1 = LogIdx(ctx, evAtk, "原子引擎[AddStats]·GSC32·ambush：按 truth logic 行序组合结算完成 1 步（buffHits=1）");
        string L0 = EvAt(ctx, i0), L1 = EvAt(ctx, i1);
        bool logOk = ac == RuleCodes.OK && i0 >= 0 && i1 > i0 && CountLog(ctx, evAtk, "原子引擎[") == 2 && CountLog(ctx, evAtk, "给了 1 个目标") == 0;
        bool textOk = L0.Contains("组合步骤 0/1 ca40 buffSelf（ta20_self_buffSelf · permanent(永久无到期) addStats 固定值 fold=1）melee+0 ranged+0 armour+1 health+0 ⇒ 生效 1/1 个目标")
            && L0.Contains("#0 Abominant(slot=" + placed + ",自己)") && L0.Contains("Attack 8→8 RangedAttack 0→0 Armour 1→2 Health 8/8→8/8 ✓") && L1.Contains("buffHits=1") && L1.Contains("计数[");
        R.Ok(ac == RuleCodes.OK && revealed && armourOk, "pos.GSC32.realAmbushReveal.armour1to2PermanentOnly", "attackCode=" + ac + " " + Rich(u) + " atomEvents=[" + Tail(ctx, evAtk, 8) + "]");
        R.Ok(Exec == 1 && Steps == 1 && Buffed == 1 && Declined == 0 && Applied == 0 && Stunned == 0 && Drift == 0 && deltaOk && rngSame, "pos.GSC32.countersDelta.exec1_steps1_buffed1.rngSame", Counters() + " delta[" + KitDelta(k0, k1) + "] rng " + riAtk + "→" + ctx.RandomNumbersIndex);
        R.Ok(logOk && textOk, "pos.GSC32.atomLogs.step0_summaryOnly.exactText", L0 + " || " + L1 + " || " + Tail(ctx, evAtk, 10));
        if (ac != RuleCodes.OK || !armourOk) { R.Ok(false, "pos.GSC32.stopOnMiss", "armour not buffed as expected"); return; }
        R.Ok(hero1.Health == hp1 - atk0, "pos.GSC32.continuationAttackDealtNormalDamage", "hero1 hp " + hp1 + "→" + hero1.Health);
        // 永久：Armour 1→2 跨整回合保留；无 TempBuff、无 Armour 再增长
        for (int round = 0; round < 2; round++)
        {
            EndAndPump(ctx);
            R.Ok(u.IsAlive && u.Armor == ar0 + 1 && u.Attack == atk0 && u.RangedAttack == r0 && u.MaxHealth == mh0 && TempCount(u) == 0 && Exec == 1 && Steps == 1 && Buffed == 1 && Declined == 0 && Drift == 0, "pos.GSC32.permanent.afterEndTurn" + round + ".stillArmour2Temp0", "active=" + ctx.Active + " turn=" + ctx.Turn + " " + Rich(u) + " " + Counters());
            BeginAndPump(ctx);
            R.Ok(u.IsAlive && u.Armor == ar0 + 1 && u.Attack == atk0 && u.RangedAttack == r0 && u.MaxHealth == mh0 && TempCount(u) == 0 && Exec == 1 && Steps == 1 && Buffed == 1 && Declined == 0 && Drift == 0, "pos.GSC32.permanent.afterBeginTurn" + round + ".stillArmour2Temp0", "active=" + ctx.Active + " turn=" + ctx.Turn + " " + Rich(u) + " " + Counters());
        }
        R.Ok(Temps(u).StartsWith("tempBuffs[0]=", StringComparison.Ordinal), "pos.GSC32.permanentNoTempBuff", Temps(u));
        ResetMine();
    }

    // ==================================================================================================
    //  EDGE
    // ==================================================================================================
    static void EdgeSelfDirectIgnoresChosen(OwnerAssertReporter R, List<CardDef> pool)
    {
        // AM14 ca40：直调给任意 chosen（这里塞友方 ASH62）→ 仍只作用于载体自己；chosen/其它人不动。
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 101); var hero0 = ctx.Players[0].Warlord;
            var carrier = PlaceReady(ctx, 0, 2, Get(pool, "AM14")); var other = PlaceReady(ctx, 0, 3, Get(pool, "ASH62"));
            var enemy = PlaceReady(ctx, 1, 0, Probe("B506_EDGE_ENEMY", 1, 20, 1));
            if (carrier == null || other == null || enemy == null) { R.Ok(false, "edge.AM14.directChosen.setup", "null"); }
            else
            {
                int r0 = carrier.RangedAttack, atk0 = carrier.Attack, ar0 = carrier.Armor, hp0 = carrier.Health; string otherB = Rich(other), enemyB = Rich(enemy), heroB = Rich(hero0); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; Kit k0 = Now(); int fired;
                bool claimed = DirectKeyword(ctx, carrier, "regiment", other, out fired); Kit k1 = Now();
                R.Ok(claimed && fired == 1 && carrier.RangedAttack == r0 + 1 && carrier.Attack == atk0 && carrier.Armor == ar0 && carrier.Health == hp0 && TempCount(carrier) == 0 && Rich(other) == otherB && Rich(enemy) == enemyB && Rich(hero0) == heroB, "edge.AM14.ca40Self.arbitraryChosenIgnored.onlyCarrierRanged+1", "claimed=" + claimed + " fired=" + fired + " carrier[" + Rich(carrier) + "] other[" + Rich(other) + "] enemy[" + Rich(enemy) + "]");
                R.Ok(Exec == 1 && Steps == 1 && Buffed == 1 && Declined == 0 && Applied == 0 && Stunned == 0 && Drift == 0 && DeltaOk(k0, k1, 1, 1, 1) && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[") == 2, "edge.AM14.directChosen.counters.exec1_steps1_buffed1.rng0.logs2", Counters() + " delta[" + KitDelta(k0, k1) + "] rng=" + ctx.RandomNumbersIndex + "/" + ri0);
            }
        }
        // GSC32 ca40 pa=10 休眠镜像：直调给另一友方 chosen → 仍只给载体 Abominant Armour 1→2；chosen 的 Armour 0 不变；Attack/Ranged/Health/Max 不变、Temp0。
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 102); var hero0 = ctx.Players[0].Warlord;
            var carrier = PlaceReady(ctx, 0, 2, Get(pool, "GSC32")); var other = PlaceReady(ctx, 0, 3, Get(pool, "ASH62"));
            var enemy = PlaceReady(ctx, 1, 0, Probe("B506_EDGE_ENEMY2", 1, 20, 1));
            if (carrier == null || other == null || enemy == null) { R.Ok(false, "edge.GSC32.directChosen.setup", "null"); }
            else
            {
                int atk0 = carrier.Attack, r0 = carrier.RangedAttack, ar0 = carrier.Armor, hp0 = carrier.Health, mh0 = carrier.MaxHealth; string otherB = Rich(other), enemyB = Rich(enemy), heroB = Rich(hero0); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; Kit k0 = Now(); int fired;
                R.Ok(ar0 == 1 && other.Armor == 0, "edge.GSC32.baselineArmourCarrier1Chosen0", "carrier " + Rich(carrier) + " other " + Rich(other));
                bool claimed = DirectKeyword(ctx, carrier, "ambush", other, out fired); Kit k1 = Now();
                R.Ok(claimed && fired == 1 && carrier.Armor == ar0 + 1 && carrier.Armor == 2 && carrier.Attack == atk0 && carrier.RangedAttack == r0 && carrier.Health == hp0 && carrier.MaxHealth == mh0 && TempCount(carrier) == 0 && Rich(other) == otherB && Rich(enemy) == enemyB && Rich(hero0) == heroB, "edge.GSC32.ca40Self.arbitraryChosenIgnored.pa10Dormant.onlyCarrierArmour1to2", "claimed=" + claimed + " fired=" + fired + " carrier[" + Rich(carrier) + "] other[" + Rich(other) + "]");
                R.Ok(Exec == 1 && Steps == 1 && Buffed == 1 && Declined == 0 && Applied == 0 && Stunned == 0 && Drift == 0 && DeltaOk(k0, k1, 1, 1, 1) && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[") == 2, "edge.GSC32.directChosen.counters.rng0.logs2", Counters() + " delta[" + KitDelta(k0, k1) + "] rng=" + ctx.RandomNumbersIndex + "/" + ri0);
            }
        }
        // AM37 ca30：直调时故意 chosen=敌方单位 → chosen 被忽略，仍自动施加己方督军+全部友方部队（含自己），敌方/残骸不含。
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 103); var hero0 = ctx.Players[0].Warlord;
            var carrier = PlaceReady(ctx, 0, 2, Get(pool, "AM37")); var ally = PlaceReady(ctx, 0, 0, Get(pool, "ASH62")); var rem = PlaceReady(ctx, 0, 1, Get(pool, "SW5")); if (rem != null) rem.IsRemnant = true;
            var enemy = PlaceReady(ctx, 1, 0, Probe("B506_EDGE_ENEMY3", 1, 20, 1));
            if (carrier == null || ally == null || rem == null || enemy == null) { R.Ok(false, "edge.AM37.directChosen.setup", "null"); }
            else
            {
                int hr = hero0.RangedAttack, cr = carrier.RangedAttack, ar = ally.RangedAttack, rr = rem.RangedAttack, er = enemy.RangedAttack; string remB = Rich(rem), enemyB = Rich(enemy); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; Kit k0 = Now(); int fired;
                bool claimed = DirectKeyword(ctx, carrier, "regiment", enemy, out fired); Kit k1 = Now();
                R.Ok(claimed && fired == 3 && hero0.RangedAttack == hr + 1 && carrier.RangedAttack == cr + 1 && ally.RangedAttack == ar + 1 && rem.RangedAttack == rr && enemy.RangedAttack == er && TempCount(hero0) == 1 && TempCount(carrier) == 1 && TempCount(ally) == 1 && TempCount(rem) == 0 && TempCount(enemy) == 0 && Rich(rem) == remB && Rich(enemy) == enemyB, "edge.AM37.ca30AutoPool.chosenEnemyIgnored.heroCarrierAllyBuffed3.remnantEnemyExcluded", "claimed=" + claimed + " fired=" + fired + " hero0 rng " + hr + "→" + hero0.RangedAttack + " AM37 " + cr + "→" + carrier.RangedAttack + " ally " + ar + "→" + ally.RangedAttack + " remTmp=" + TempCount(rem) + " enemyTmp=" + TempCount(enemy));
                R.Ok(Exec == 1 && Steps == 1 && Buffed == 3 && Declined == 0 && Applied == 0 && Stunned == 0 && Drift == 0 && DeltaOk(k0, k1, 1, 1, 3) && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[") == 2, "edge.AM37.directChosen.counters.exec1_steps1_buffed3.rng0.logs2", Counters() + " delta[" + KitDelta(k0, k1) + "] rng=" + ctx.RandomNumbersIndex + "/" + ri0);
            }
        }
        ResetMine();
    }

    static void EdgeDeadCarrierSelfBuffDeclined(OwnerAssertReporter R, List<CardDef> pool)
    {
        // ca40 载体已死：原语 ScbApplyAddStats 拒施 ⇒ 已认领计数 exec1 steps1 buffed0 declined1，零状态零 RNG；日志两行（行+汇总）标明未生效。
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 110); var hero0 = ctx.Players[0].Warlord;
        var dead = PlaceReady(ctx, 0, 2, Get(pool, "AM14")); dead.Health = 0;
        string before = Rich(dead) + " || " + Rich(hero0); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; int fired;
        bool claimed = DirectKeyword(ctx, dead, "regiment", null, out fired);
        R.Ok(claimed && fired == 0 && Exec == 1 && Steps == 1 && Buffed == 0 && Declined == 1 && Applied == 0 && Stunned == 0 && Drift == 0 && Rich(dead) + " || " + Rich(hero0) == before && ctx.RandomNumbersIndex == ri0, "edge.deadCarrierCA40.primitiveDeclines.exec1_steps1_buffed0_declined1", "claimed=" + claimed + " fired=" + fired + " " + Counters() + " " + Rich(dead));
        int i0 = LogIdx(ctx, ev0, "原子引擎[AddStats]·AM14·regiment·step0"); int i1 = LogIdx(ctx, ev0, "原子引擎[AddStats]·AM14·regiment：按 truth logic 行序组合结算完成 1 步（buffHits=0）");
        R.Ok(i0 >= 0 && i1 > i0 && CountLog(ctx, ev0, "原子引擎[") == 2 && EvAt(ctx, i0).Contains("✗未生效") && EvAt(ctx, i0).Contains("已死") && EvAt(ctx, i1).Contains("declined=1"), "edge.deadCarrierCA40.logs.notAppliedDeclined", EvAt(ctx, i0) + " || " + EvAt(ctx, i1));
        ResetMine();
    }

    static void EdgeAm14RepeatRealTriggersStacks(OwnerAssertReporter R, List<CardDef> pool)
    {
        // 真手牌 AM14 → 两名友军真 ranged 攻击各触发一次：永久 Ranged 4→5→6（两层 StatMod），每次 buffed1、0 TempBuff；之后 EndTurn 仍6；其它单位不动。
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 120); var p0 = ctx.Players[0]; var hero0 = p0.Warlord; var hero1 = ctx.Players[1].Warlord; var atkDef = Get(pool, "ASH62");
        int placed; int code = PlayFromHand(ctx, Get(pool, "AM14"), 0, out placed); var u = placed >= 0 ? p0.Board[placed] : null;
        if (code != RuleCodes.OK || u == null || atkDef == null) { R.Ok(false, "edge.AM14.repeat.setup", "code=" + code + " slot=" + placed); return; }
        int s1 = FirstFreeSlot(ctx, 0, 0); var a1 = PlaceReady(ctx, 0, s1, atkDef); int s2 = FirstFreeSlot(ctx, 0, 0); var a2 = PlaceReady(ctx, 0, s2, atkDef);
        if (a1 == null || a2 == null) { R.Ok(false, "edge.AM14.repeat.attackers", "null"); return; }
        int rBase = 4, hR = hero0.RangedAttack, ar0 = a1.RangedAttack; int ri0 = ctx.RandomNumbersIndex;
        int rc1 = RuleCore.DeclareAttack(ctx, 0, s1, 1, BoardSpec.WarlordSlot, ranged: true); RuleCore.PumpActionQueues(ctx);
        R.Ok(rc1 == RuleCodes.OK && u.RangedAttack == rBase + 1 && TempCount(u) == 0 && Exec == 1 && Steps == 1 && Buffed == 1 && Declined == 0, "edge.AM14.repeat.firstTrigger.ranged4to5.exec1_buffed1", "rc=" + rc1 + " " + Rich(u) + " " + Counters());
        int rc2 = RuleCore.DeclareAttack(ctx, 0, s2, 1, BoardSpec.WarlordSlot, ranged: true); RuleCore.PumpActionQueues(ctx);
        R.Ok(rc2 == RuleCodes.OK && u.RangedAttack == rBase + 2 && u.Attack == 1 && u.Armor == 0 && u.Health == 4 && u.MaxHealth == 4 && TempCount(u) == 0 && hero0.RangedAttack == hR && a1.RangedAttack == ar0 && ctx.RandomNumbersIndex == ri0, "edge.AM14.repeat.secondTrigger.ranged4to6PermanentStacks.othersUnchanged.rng0", "rc=" + rc2 + " " + Rich(u) + " hero0 rng " + hR + "→" + hero0.RangedAttack + " a1 rng " + ar0 + "→" + a1.RangedAttack);
        R.Ok(Exec == 2 && Steps == 2 && Buffed == 2 && Declined == 0 && Applied == 0 && Stunned == 0 && Drift == 0, "edge.AM14.repeat.counters.exec2_steps2_buffed2", Counters());
        EndAndPump(ctx);
        R.Ok(u.IsAlive && u.RangedAttack == rBase + 2 && TempCount(u) == 0 && Exec == 2 && Buffed == 2, "edge.AM14.repeat.afterEndTurn.stillRanged6", Rich(u) + " " + Counters());
        ResetMine();
    }

    // ==================================================================================================
    //  NEG — 错入口 / 邻形不认领 / 运行期投影漂移 / truth 漂移
    // ==================================================================================================
    static string BroadSig(BattleContext ctx)
    {
        var sb = new StringBuilder();
        for (int p = 0; p < 2; p++)
        {
            var pl = ctx.Players[p];
            sb.Append("P").Append(p).Append(" e=").Append(pl.Energy).Append('/').Append(pl.MaxEnergy).Append(" h=").Append(pl.Hand.Count).Append(" d=").Append(pl.Deck.Count).Append(" x=").Append(pl.Discard.Count).Append(" W[").Append(Rich(pl.Warlord)).Append(Temps(pl.Warlord)).Append("] ");
            for (int s = 0; s < BoardSpec.Size; s++) { if (s == BoardSpec.WarlordSlot) continue; var u = pl.Board[s]; if (u != null) sb.Append("B").Append(s).Append('[').Append(Rich(u)).Append(Temps(u)).Append("] "); }
        }
        return sb.ToString();
    }
    static void NegDirectEntrances(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 901); var p0 = ctx.Players[0];
        var chosen = PlaceReady(ctx, 0, 0, Probe("B506_NEG_CHOSEN", 1, 10, 1));
        var enemy = PlaceReady(ctx, 1, 0, Probe("B506_NEG_ENEMY", 1, 10, 1));
        if (chosen == null || enemy == null) { R.Ok(false, "neg.direct.setup", "null"); return; }
        string sig0 = BroadSig(ctx); int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count;
        // (a) 错关键词队列：每张 v12 卡只认自己的绑定关键词；其余绑定关键词一律 false 零计数零状态零日志零 RNG。
        for (int k = 0; k < ExpectedIds.Length; k++)
        {
            string id = ExpectedIds[k]; string[] wrongKw = k == 2 ? new[] { "regiment", "penitence", "ecstasy" } : new[] { "ambush", "penitence", "ecstasy" };
            var carrier = PlaceReady(ctx, 0, 2, Get(pool, id));
            string before = BroadSig(ctx);
            for (int w = 0; w < wrongKw.Length; w++)
            {
                int fired; bool claimed = DirectKeyword(ctx, carrier, wrongKw[w], chosen, out fired);
                R.Ok(!claimed && fired == 0 && ZeroCounts() && BroadSig(ctx) == before && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[") == 0, "neg.wrongKeyword." + id + "." + wrongKw[w] + ".rejected", "claimed=" + claimed + " fired=" + fired + " " + Counters() + " " + Rich(carrier));
            }
            // 战术正文入口错用（v12 是关键词部队 lane）；非法 owner 2/-1 也经由战术入口拒绝。
            int firedT; bool claimedT = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, id), chosen, out firedT);
            R.Ok(!claimedT && firedT == 0 && ZeroCounts() && BroadSig(ctx) == before && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[") == 0, "neg.tacticEntry.rejectsV12KeywordUnit." + id, "claimed=" + claimedT + " fired=" + firedT + " " + Counters());
            ctx.Players[0].Board[2] = null;
        }
        // (b) 合法关键词但不同载体：把 regiment 用在 GSC32 / ambush 用在 AM14/AM37 → 拒绝（绑定表按各自触发号）。
        {
            var a14 = PlaceReady(ctx, 0, 2, Get(pool, "AM14")); string bA = BroadSig(ctx); int firedA; bool cA = DirectKeyword(ctx, a14, "ambush", chosen, out firedA);
            R.Ok(!cA && firedA == 0 && ZeroCounts() && BroadSig(ctx) == bA && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[") == 0, "neg.crossKeyword.AM14WithAmbush.rejected", "claimed=" + cA + " fired=" + firedA + " " + Counters());
            ctx.Players[0].Board[2] = null;
            var g32 = PlaceReady(ctx, 0, 2, Get(pool, "GSC32")); string bG = BroadSig(ctx); int firedG; bool cG = DirectKeyword(ctx, g32, "regiment", chosen, out firedG);
            R.Ok(!cG && firedG == 0 && ZeroCounts() && BroadSig(ctx) == bG && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[") == 0, "neg.crossKeyword.GSC32WithRegiment.rejected", "claimed=" + cG + " fired=" + firedG + " " + Counters());
            ctx.Players[0].Board[2] = null;
        }
        // (c) 未收邻形 + 旧 lane 卡：不归 v12；对无任何原子 owner 的邻形直调关键词入口也一律 false 零计数零状态零日志零 RNG。
        // 会话503：EC19 已归 v22 lane（真 ecstasy 归属），从 uncollected 换出，原位换仍未认领的 ecstasy 邻形 EC9；条数不变。
        string[] uncollected = { "SOR8", "SOR10", "GSC16", "EC57", "GOF17", "UM3", "AM31", "GSC20", "GSC25", "EC9", "EC30", "BL12", "DA70", "SAU4", "SOR15", "SOR26", "GOF66", "GOF79", "SW5", "AM12", "ASH62", "ASH68" };
        for (int i = 0; i < uncollected.Length; i++)
        {
            var c = Get(pool, uncollected[i]);
            var s12 = c == null ? null : RuleCore.StructuredAtomKeywordUnitPositiveStatsSnapshotForTest(c);
            R.Ok(c != null && !RuleCore.StructuredAtomOwnsKeywordUnitPositiveStatsForTest(c) && Empty(s12), "neg.notV12Predicate." + uncollected[i], c == null ? "missing" : "must not own v12");
            string[] tryKw = { "regiment", "ambush", "penitence", "ecstasy" };
            for (int w = 0; w < tryKw.Length; w++)
            {
                if (c == null) break;
                // 只对不被任何原子 lane 拥有的邻形做直调零状态断言（旧 lane owner 的卡不能走通用入口，否则会执行旧 lane）。
                if (RuleCore.StructuredAtomKeywordForCardForTest(c) != null) continue;
                var carrier = PlaceReady(ctx, 0, 2, c); string before = BroadSig(ctx); int fired;
                bool claimed = DirectKeyword(ctx, carrier, tryKw[w], chosen, out fired);
                R.Ok(!claimed && fired == 0 && ZeroCounts() && BroadSig(ctx) == before && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[") == 0, "neg.uncollectedNeighbor." + uncollected[i] + "." + tryKw[w] + ".zeroClaimZeroState", "claimed=" + claimed + " fired=" + fired + " " + Counters());
                ctx.Players[0].Board[2] = null;
            }
        }
        // (d) null carrier：TryExecuteKeyword 首闸拒，零计数零状态零日志零 RNG。
        {
            string before = BroadSig(ctx); int fired; bool claimed = RuleCore.StructuredAtomTryExecuteKeywordForTest(ctx, null, "regiment", chosen, out fired);
            R.Ok(!claimed && fired == 0 && ZeroCounts() && BroadSig(ctx) == before && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[") == 0, "neg.keywordEntry.nullCarrier.rejected", "claimed=" + claimed + " fired=" + fired + " " + Counters());
        }
        ResetMine();
    }

    // ── 运行期投影漂移辅助 ─────────────────────────────────────────────────────────────────────────────
    delegate Action RuntimeMut(CardDef c);
    delegate Action TruthMut(CardAbilitiesTruth.CardDto tc);
    static CardDatabase.AbilityBuffSpec BuffOf(CardDef c, int lg) { var bs = CardDatabase.AbilityBuffsOf(c); if (bs != null) for (int i = 0; i < bs.Count; i++) if (bs[i] != null && bs[i].Lg == lg) return bs[i]; return null; }
    static CardDef.CountSetSpec CritOf(CardDef c, int lg) { return c.AbilityTargetCriteriaAt(0, lg); }
    static readonly FieldInfo AbilityBuffsField = typeof(CardDatabase).GetField("_abilityBuffsById", BindingFlags.NonPublic | BindingFlags.Static);
    static readonly FieldInfo ConditionsField = typeof(CardDef).GetField("_conditions", BindingFlags.NonPublic | BindingFlags.Instance);
    static readonly FieldInfo LevelDictField = typeof(CardDef).GetField("_abilityLevelCriteria", BindingFlags.NonPublic | BindingFlags.Instance);
    static readonly FieldInfo ActingDictField = typeof(CardDef).GetField("_abilityActingCriteria", BindingFlags.NonPublic | BindingFlags.Instance);
    static RuntimeMut RM_Row(int trigger, int i, string field, int v)
    {
        return c => { var r = c.TriggerAbilityRowsOf(trigger)[i]; var fi = typeof(CardDef.TriggerAbilityIndexSpec).GetField(field); int old = (int)fi.GetValue(r); fi.SetValue(r, v); return () => fi.SetValue(r, old); };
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
    static RuntimeMut RM_BuffLong(int lg, string field, long v)
    {
        return c => { var b = BuffOf(c, lg); var fi = typeof(CardDatabase.AbilityBuffSpec).GetField(field); long old = (long)fi.GetValue(b); fi.SetValue(b, v); return () => fi.SetValue(b, old); };
    }
    static RuntimeMut RM_BuffBool(int lg, string field, bool v)
    {
        return c => { var b = BuffOf(c, lg); var fi = typeof(CardDatabase.AbilityBuffSpec).GetField(field); bool old = (bool)fi.GetValue(b); fi.SetValue(b, v); return () => fi.SetValue(b, old); };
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
    static RuntimeMut RM_BuffMapNull()
    {
        return c =>
        {
            if (AbilityBuffsField == null) throw new InvalidOperationException("CardDatabase._abilityBuffsById not found");
            var map = (Dictionary<string, CardDatabase.AbilityBuffSpec[]>)AbilityBuffsField.GetValue(null);
            CardDatabase.AbilityBuffSpec[] old; bool had = map.TryGetValue(c.Id, out old);
            map[c.Id] = null;
            return () => { if (had) map[c.Id] = old; else map.Remove(c.Id); };
        };
    }
    static RuntimeMut RM_HealInject() { return c => { c.AttachAbilityHeal(new[] { new CardDef.AbilityHealSpec { Ab = 0, Lg = 0, Min = 1, Max = 1, ValueOptions = 0 } }); return () => c.AttachAbilityHeal(new CardDef.AbilityHealSpec[0]); }; }
    static RuntimeMut RM_ManaInject() { return c => { c.AttachAbilityManaBuff(new[] { new CardDef.AbilityManaBuffSpec { Ab = 0, Lg = 0, ManaAmount = 1, FriendlyPlayer = 1 } }); return () => c.AttachAbilityManaBuff(new CardDef.AbilityManaBuffSpec[0]); }; }
    static RuntimeMut RM_LevelInject()
    {
        return c => { var d = (Dictionary<int, CardDef.CountSetSpec>)LevelDictField.GetValue(c); d[1] = new CardDef.CountSetSpec { PlayerTurn = -1, TargetsAffected = 10, FriendlyUnits = 1, IncludeMinions = 1 }; return () => d.Remove(1); };
    }
    static RuntimeMut RM_ActingInject()
    {
        return c => { var d = (Dictionary<int, CardDef.CountSetSpec>)ActingDictField.GetValue(c); d[1] = new CardDef.CountSetSpec { PlayerTurn = -1, TargetsAffected = 10, FriendlyUnits = 1, IncludeMinions = 1 }; return () => d.Remove(1); };
    }
    static RuntimeMut RM_CondAdd()
    {
        return c => { var list = (List<CardDef.ConditionSpec>)ConditionsField.GetValue(c); list.Add(new CardDef.ConditionSpec { Ability = -3, Logic = -1, Role = "cardtarget", Condition = 276, Name = "isBattlesuitOrVehicle", Exclude = false, CountOption = -1, StatOption = -1, ReferenceValue = -1 }); return () => list.RemoveAt(list.Count - 1); };
    }

    static void RuntimeDriftCase(OwnerAssertReporter R, List<CardDef> pool, int seed, string name, string id, string kw, RuntimeMut mutate)
    {
        ResetMine();
        var ctx = Ctx(pool, seed);
        var carrier = PlaceReady(ctx, 0, 2, Get(pool, id));
        var ally = PlaceReady(ctx, 0, 1, Get(pool, "ASH62"));
        var enemy = PlaceReady(ctx, 1, 0, Probe("B506_RD_ENEMY", 1, 10, 1));
        if (carrier == null || ally == null || enemy == null) { R.Ok(false, "neg.runtimeDrift." + name + ".setup", "null id=" + id); return; }
        string before = BroadSig(ctx); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count;
        bool claimed = false; int fired = 0; string why = ""; string err = null; Action undo = null;
        try { undo = mutate(carrier.Card); if (undo == null) throw new InvalidOperationException("mutate returned null undo"); claimed = DirectKeyword(ctx, carrier, kw, ally, out fired); why = Counters(); }
        catch (Exception e) { err = e.GetType().Name + ": " + e.Message; }
        finally { if (undo != null) try { undo(); } catch (Exception e2) { err = (err ?? "") + " restore:" + e2.Message; } }
        string after = BroadSig(ctx);
        R.Ok(err == null && !claimed && fired == 0 && NoRunCounts() && Drift == 1 && after == before && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[") == 0, "neg.runtimeDrift." + name, "err=" + (err ?? "-") + " claimed=" + claimed + " fired=" + fired + " " + why + " stateDiff=" + (after == before ? "none" : "CHANGED"));
        bool restored = RuleCore.StructuredAtomOwnsKeywordUnitPositiveStatsForTest(carrier.Card);
        R.Ok(restored && Drift == 1 && NoRunCounts() && after == before, "neg.runtimeDrift." + name + ".restoredCompilesAgain", Counters());
    }

    static void NegRuntimeDrift(OwnerAssertReporter R, List<CardDef> pool)
    {
        int s = SeedBase + 2000;
        var cases = new List<KeyValuePair<string, RuntimeMut>>();
        Action<string, RuntimeMut> add = (name, mut) => cases.Add(new KeyValuePair<string, RuntimeMut>(name, mut));
        for (int k = 0; k < ExpectedIds.Length; k++) add(ExpectedIds[k] + "_targeted0to1", RM_Targeted(1));
        // trigger rows/indices
        for (int k = 0; k < ExpectedIds.Length; k++)
        {
            string id = ExpectedIds[k]; int trig = ExpectedTrigger[k], caOther = ExpectedCa[k] == 40 ? 30 : 40, trigOther = trig == 301 ? 670 : 301, paOther = ExpectedPa[k] == 0 ? 10 : 0;
            add(id + "_row0_Ca" + ExpectedCa[k] + "to" + caOther, RM_Row(trig, 0, "Ca", caOther));
            add(id + "_row0_Ab0to1", RM_Row(trig, 0, "Ab", 1));
            add(id + "_row0_Lg0to1", RM_Row(trig, 0, "Lg", 1));
            add(id + "_row0_Pa" + ExpectedPa[k] + "to" + paOther, RM_Row(trig, 0, "Pa", paOther));
            add(id + "_row0_Trigger" + trig + "to" + trigOther, RM_Row(trig, 0, "Trigger", trigOther));
            add(id + "_row0_TriggerValue0to1", RM_Row(trig, 0, "TriggerValue", 1));
            add(id + "_idx0_Ca" + ExpectedCa[k] + "to" + caOther, RM_Index(0, "Ca", caOther));
            add(id + "_idx0_Ab0to1", RM_Index(0, "Ab", 1));
            add(id + "_idx0_Lg0to1", RM_Index(0, "Lg", 1));
            add(id + "_idx0_Pa" + ExpectedPa[k] + "to" + paOther, RM_Index(0, "Pa", paOther));
            add(id + "_idx0_Trigger" + trig + "to" + trigOther, RM_Index(0, "Trigger", trigOther));
            add(id + "_idx0_TriggerValue0to1", RM_Index(0, "TriggerValue", 1));
            // abilityDamage zero placeholder row
            add(id + "_dmg0_Min0to1", RM_Dmg(0, "Min", 1)); add(id + "_dmg0_Max0to1", RM_Dmg(0, "Max", 1)); add(id + "_dmg0_Type0to3", RM_Dmg(0, "Type", 3));
            add(id + "_dmg0_ValueOptions0to90", RM_Dmg(0, "ValueOptions", 90)); add(id + "_dmg0_Ab0to1", RM_Dmg(0, "Ab", 1)); add(id + "_dmg0_Lg0to1", RM_Dmg(0, "Lg", 1));
            // buff fields
            string tag = id + "_buff0"; int[] st = StatOf(k); int endNow = ExpectedExpiry[k] == 1 ? 1 : 0;
            string[] statFields = { "MeleeAttackChange", "RangeAttackChange", "ArmourChange", "HealthChange" };
            for (int a = 0; a < 4; a++)
            {
                add(tag + "_" + statFields[a] + "_" + st[a] + "to" + (st[a] + 1), RM_BuffInt(0, statFields[a], st[a] + 1));
                if (st[a] != 0) { add(tag + "_" + statFields[a] + "_" + st[a] + "toNeg" + (-st[a]), RM_BuffInt(0, statFields[a], -st[a])); add(tag + "_" + statFields[a] + "_" + st[a] + "toZero", RM_BuffInt(0, statFields[a], 0)); }
            }
            add(tag + "_BuffType1to2", RM_BuffInt(0, "BuffType", 2)); add(tag + "_BuffType1to3", RM_BuffInt(0, "BuffType", 3)); add(tag + "_BuffType1to0", RM_BuffInt(0, "BuffType", 0));
            string[] voFields = { "MeleeAttackValueOptions", "RangeAttackValueOptions", "ArmourValueOptions", "HealthValueOptions" };
            for (int a = 0; a < 4; a++) add(tag + "_" + voFields[a] + "0to1", RM_BuffInt(0, voFields[a], 1));
            add(tag + "_CostChange0to1", RM_BuffInt(0, "CostChange", 1)); add(tag + "_CostValueOptions0to90", RM_BuffInt(0, "CostValueOptions", 90)); add(tag + "_RandomValueChange0to1", RM_BuffInt(0, "RandomValueChange", 1));
            add(tag + "_Trait0to460", RM_BuffInt(0, "Trait", 460)); add(tag + "_TraitValue0to1", RM_BuffInt(0, "TraitValue", 1)); add(tag + "_NewRace0to3", RM_BuffInt(0, "NewRace", 3));
            add(tag + "_PermanentBuff0to1", RM_BuffInt(0, "PermanentBuff", 1)); add(tag + "_DoNotStack0to1", RM_BuffInt(0, "DoNotStack", 1)); add(tag + "_MarkOfChaosType0to10", RM_BuffInt(0, "MarkOfChaosType", 10));
            add(tag + "_DaemonHostType0to1", RM_BuffInt(0, "DaemonHostType", 1)); add(tag + "_MutationType0to1", RM_BuffInt(0, "MutationType", 1)); add(tag + "_Extrinsic0to1", RM_BuffInt(0, "Extrinsic", 1)); add(tag + "_ExtrinsicVariable0to1", RM_BuffInt(0, "ExtrinsicVariable", 1));
            add(tag + "_UntilEndOfTurn" + endNow + "to" + (1 - endNow), RM_BuffInt(0, "UntilEndOfTurn", 1 - endNow));
            add(tag + "_UntilPlayerTurnStart0to1", RM_BuffInt(0, "UntilPlayerTurnStart", 1)); add(tag + "_UntilEnemyTurnStart0to1", RM_BuffInt(0, "UntilEnemyTurnStart", 1));
            add(tag + "_UntilFollowingPlayerTurnStart0to1", RM_BuffInt(0, "UntilFollowingPlayerTurnStart", 1)); add(tag + "_UntilNextAttack0to1", RM_BuffInt(0, "UntilNextAttack", 1));
            add(tag + "_Ab0to1", RM_BuffInt(0, "Ab", 1)); add(tag + "_Lg0to1", RM_BuffInt(0, "Lg", 1)); add(tag + "_IsHandBuffFalseToTrue", RM_BuffBool(0, "IsHandBuff", true));
            add(tag + "_EnchantmentIdNullToX", RM_BuffStr(0, "EnchantmentId", "B506_ENCH")); add(tag + "_EnchantmentPathId0to9", RM_BuffLong(0, "EnchantmentPathId", 9L));
            var c0 = Get(pool, id); var b0 = c0 != null ? BuffOf(c0, 0) : null;
            add(id + "_buffsZeroRows", RM_BuffMapReplace(new CardDatabase.AbilityBuffSpec[0])); add(id + "_buffsNullMapEntry", RM_BuffMapNull()); add(id + "_buffsNullRow", RM_BuffMapReplace(new CardDatabase.AbilityBuffSpec[] { null }));
            if (b0 != null) add(id + "_buffsDuplicateLg0Row", RM_BuffMapReplace(new[] { b0, b0 }));
            add(id + "_healInjectedRow0", RM_HealInject()); add(id + "_manaInjectedRow0", RM_ManaInject());
            string[] sumFields = { "IsForEnemy", "CreateAtPos", "MoveToPos", "SummonAllTargets", "ChooseCardInPlay", "KeepEffects", "ShouldRemoveFromCemetery", "Ab", "Lg" };
            for (int a = 0; a < sumFields.Length; a++) add(id + "_summon0_" + sumFields[a] + "0to1", RM_SummonInt(0, sumFields[a], 1));
            add(id + "_summon0_UnitsInjected", RM_SummonIds(0, new[] { "B506_NOT_A_CARD" }));
            add(id + "_actingCriteriaInjected", RM_ActingInject()); add(id + "_levelCriteriaInjected", RM_LevelInject()); add(id + "_conditionsInjected", RM_CondAdd());
            // 36 格 criteria
            string ct = id + "_crit0";
            add(ct + "_TargetsAffected" + ExpTa[k] + "to" + (ExpTa[k] == 20 ? 10 : 30), RM_Crit(0, "TargetsAffected", ExpTa[k] == 20 ? 10 : 30));
            add(ct + "_FriendlyUnits" + ExpFriendly[k] + "to" + (1 - ExpFriendly[k]), RM_Crit(0, "FriendlyUnits", 1 - ExpFriendly[k]));
            add(ct + "_EnemyUnits0to1", RM_Crit(0, "EnemyUnits", 1));
            add(ct + "_IncludeHero" + ExpHero[k] + "to" + (1 - ExpHero[k]), RM_Crit(0, "IncludeHero", 1 - ExpHero[k]));
            add(ct + "_IncludeMinions" + ExpMinions[k] + "to" + (1 - ExpMinions[k]), RM_Crit(0, "IncludeMinions", 1 - ExpMinions[k]));
            add(ct + "_IncludeRemnants0to1", RM_Crit(0, "IncludeRemnants", 1));
            add(ct + "_IncludeSelf" + ExpSelf[k] + "to" + (1 - ExpSelf[k]), RM_Crit(0, "IncludeSelf", 1 - ExpSelf[k]));
            add(ct + "_MaxTargets0to1", RM_Crit(0, "MaxTargets", 1));
            add(ct + "_PlayerTurnMinus1to10", RM_Crit(0, "PlayerTurn", 10));
            string[] critZeroFields = { "IncludeSpells", "IncludeWhispers", "IncludeWeapons", "IncludeHeroParts", "ExcludeNotSelf", "ExcludeSimilarCards", "ExcludeTargetted", "ExcludeFriendlyHero", "ExcludeEnemyHero",
                "ChosenArmy", "ArmyFilter", "KeywordFilter", "ExcludeRace", "TraitsFilter", "ExcludeTrait", "TargetSelectMethod", "AttackFilter", "AttackFilterOption", "CurrentHealthFilter", "CurrentHealthFilterOption",
                "ManaCostFilter", "ManaCostFilterOption", "RarityFilter", "RarityFilterOption", "SpellType", "SelectFromChooseResolution" };
            for (int f = 0; f < critZeroFields.Length; f++) { string fn = critZeroFields[f]; int v = fn == "SpellType" ? 260 : 1; add(ct + "_" + fn + "0to" + v, RM_Crit(0, fn, v)); }
            add(ct + "_FilterSpecificCardsInjected", RM_CritArr(0, "FilterSpecificCardIds", new[] { "B506_FAKE" })); add(ct + "_ExcludeEnchantmentsInjected", RM_CritArr(0, "ExcludeEnchantmentIds", new[] { "B506_FAKE" }));
        }
        for (int i = 0; i < cases.Count; i++)
        {
            string name = cases[i].Key; string id = name.Substring(0, name.IndexOf('_')); int k = id == "AM14" ? 0 : id == "AM37" ? 1 : 2;
            RuntimeDriftCase(R, pool, s++, name, id, ExpectedKw[k], cases[i].Value);
        }
        R.Ok(cases.Count > 250, "neg.runtimeDrift.caseCountGt250", "cases=" + cases.Count);
        ResetMine();
    }

    // ── truth 漂移辅助 ───────────────────────────────────────────────────────────────────────────────
    static FieldInfo TruthField(Type t, string name)
    {
        var fi = t.GetField(name, BindingFlags.Public | BindingFlags.Instance);
        if (fi == null) throw new MissingFieldException(t.Name, name);
        return fi;
    }
    static TruthMut TM_Abl(string field, int v) { return tc => { var fi = TruthField(typeof(CardAbilitiesTruth.AbilityDto), field); var ab = tc.abilities[0]; int old = (int)fi.GetValue(ab); fi.SetValue(ab, v); return () => fi.SetValue(ab, old); }; }
    static TruthMut TM_LgInt(int i, string field, int v) { return tc => { var fi = TruthField(typeof(CardAbilitiesTruth.LogicDto), field); var lg = tc.abilities[0].logic[i]; int old = (int)fi.GetValue(lg); fi.SetValue(lg, v); return () => fi.SetValue(lg, old); }; }
    static TruthMut TM_BuffInt(int i, string field, int v) { return tc => { var fi = TruthField(typeof(CardAbilitiesTruth.BuffDto), field); var b = tc.abilities[0].logic[i].buff; int old = (int)fi.GetValue(b); fi.SetValue(b, v); return () => fi.SetValue(b, old); }; }
    static TruthMut TM_BuffStr(int i, string field, string v) { return tc => { var fi = TruthField(typeof(CardAbilitiesTruth.BuffDto), field); var b = tc.abilities[0].logic[i].buff; string old = (string)fi.GetValue(b); fi.SetValue(b, v); return () => fi.SetValue(b, old); }; }
    static TruthMut TM_CritInt(int i, string field, int v) { return tc => { var fi = TruthField(typeof(CardAbilitiesTruth.CriteriaDto), field); var c = tc.abilities[0].logic[i].targetCriteria; int old = (int)fi.GetValue(c); fi.SetValue(c, v); return () => fi.SetValue(c, old); }; }

    static void TruthDriftCase(OwnerAssertReporter R, List<CardDef> pool, int seed, string name, string id, string kw, TruthMut mutate)
    {
        ResetMine();
        var ctx = Ctx(pool, seed);
        var carrier = PlaceReady(ctx, 0, 2, Get(pool, id));
        var ally = PlaceReady(ctx, 0, 1, Get(pool, "ASH62"));
        var enemy = PlaceReady(ctx, 1, 0, Probe("B506_TD_ENEMY", 1, 10, 1));
        var tc = CardAbilitiesTruth.Find(id);
        if (carrier == null || ally == null || enemy == null || tc == null) { R.Ok(false, "neg.truthDrift." + name + ".setup", "null id=" + id); return; }
        string before = BroadSig(ctx); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count;
        bool claimed = false; int fired = 0; int snapLen = -2; string err = null; Action undo = null;
        try
        {
            undo = mutate(tc); if (undo == null) throw new InvalidOperationException("mutate returned null undo");
            claimed = DirectKeyword(ctx, carrier, kw, ally, out fired);
            snapLen = RuleCore.StructuredAtomKeywordUnitPositiveStatsSnapshotForTest(carrier.Card).Length;
        }
        catch (Exception e) { err = e.GetType().Name + ": " + e.Message; }
        finally { if (undo != null) try { undo(); } catch (Exception e2) { err = (err ?? "") + " restore:" + e2.Message; } }
        string after = BroadSig(ctx);
        R.Ok(err == null && !claimed && fired == 0 && ZeroCounts() && snapLen == 0 && after == before && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[") == 0, "neg.truthDrift." + name, "err=" + (err ?? "-") + " claimed=" + claimed + " fired=" + fired + " snap=" + snapLen + " " + Counters() + " stateDiff=" + (after == before ? "none" : "CHANGED"));
        bool restored = RuleCore.StructuredAtomOwnsKeywordUnitPositiveStatsForTest(carrier.Card);
        R.Ok(restored && ZeroCounts() && after == before, "neg.truthDrift." + name + ".restoredCompilesAgain", Counters());
    }

    static void NegTruthDrift(OwnerAssertReporter R, List<CardDef> pool)
    {
        int s = SeedBase + 4000;
        var cases = new List<KeyValuePair<string, TruthMut>>();
        Action<string, TruthMut> add = (name, mut) => cases.Add(new KeyValuePair<string, TruthMut>(name, mut));
        string[] statFields = { "meleeAttackChange", "rangeAttackChange", "armourChange", "healthChange" };
        string[] statVos = { "meleeAttackValueOptions", "rangeAttackValueOptions", "armourValueOptions", "healthValueOptions" };
        string[] truthCritZero =
        {
            "includeSpells", "includeWhispers", "includeWeapons", "includeHeroParts", "excludeNotSelf", "excludeSimilarCards", "excludeTargetted", "excludeFriendlyHero", "excludeEnemyHero",
            "chosenArmy", "armyFilter", "keywordFilter", "excludeRace", "traitsFilter", "excludeTrait", "conditionsFilter", "excludeCondition", "targetSelectMethod",
            "attackFilter", "attackFilterOption", "currentHealthFilter", "currentHealthFilterOption", "manaCostFilter", "manaCostFilterOption", "rarityFilter", "rarityFilterOption",
            "spellType", "selectFromChooseResolution", "playerTurn", "countOptions", "triggerIf", "referenceValue",
        };
        for (int k = 0; k < ExpectedIds.Length; k++)
        {
            string id = ExpectedIds[k]; string kw = ExpectedKw[k]; int[] st = StatOf(k);
            // 整卡级
            add(id + "_cardType0to20", tc => { int o = tc.cardType; tc.cardType = 20; return () => tc.cardType = o; });
            add(id + "_cardType0to10", tc => { int o = tc.cardType; tc.cardType = 10; return () => tc.cardType = o; });
            add(id + "_hasActiveAbility0to1", tc => { int o = tc.hasActiveAbility; tc.hasActiveAbility = 1; return () => tc.hasActiveAbility = o; });
            add(id + "_hasAlternativeAbility0to1", tc => { int o = tc.hasAlternativeAbility; tc.hasAlternativeAbility = 1; return () => tc.hasAlternativeAbility = o; });
            add(id + "_targeted0to1", tc => { int o = tc.targeted; tc.targeted = 1; return () => tc.targeted = o; });
            add(id + "_abilitiesAppendedSecond", tc => { var o = tc.abilities; var extra = new CardAbilitiesTruth.AbilityDto { trigger = 145, priority = 3, logic = new[] { new CardAbilitiesTruth.LogicDto { chosenAbility = 40, targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 20 }, buff = new CardAbilitiesTruth.BuffDto { buffType = 1, rangeAttackChange = 1 } } } }; tc.abilities = new[] { o[0], extra }; return () => tc.abilities = o; });
            add(id + "_abilitiesEmptied", tc => { var o = tc.abilities; tc.abilities = new CardAbilitiesTruth.AbilityDto[0]; return () => tc.abilities = o; });
            // ability 头
            add(id + "_ab_trigger" + ExpectedTrigger[k] + "to" + (ExpectedTrigger[k] == 301 ? 670 : 301), TM_Abl("trigger", ExpectedTrigger[k] == 301 ? 670 : 301));
            add(id + "_ab_triggerValue0to1", TM_Abl("triggerValue", 1));
            add(id + "_ab_priority0to1", TM_Abl("priority", 1));
            add(id + "_ab_abilityContext" + ExpectedCtx[k] + "to" + (ExpectedCtx[k] == 50 ? 0 : 50), TM_Abl("abilityContext", ExpectedCtx[k] == 50 ? 0 : 50));
            add(id + "_ab_randomAbilityChoice0to1", TM_Abl("randomAbilityChoice", 1));
            add(id + "_ab_actingCardCriteriaInjected", tc => { var ab = tc.abilities[0]; var o = ab.actingCardCriteria; ab.actingCardCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10 }; return () => ab.actingCardCriteria = o; });
            add(id + "_ab_targetCriteriaInjected", tc => { var ab = tc.abilities[0]; var o = ab.targetCriteria; ab.targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10 }; return () => ab.targetCriteria = o; });
            add(id + "_ab_boardCriteriaInjected", tc => { var ab = tc.abilities[0]; var o = ab.boardCriteria; ab.boardCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10 }; return () => ab.boardCriteria = o; });
            add(id + "_ab_multiCountCriteriaInjected", tc => { var ab = tc.abilities[0]; var o = ab.multiCountCriteria; ab.multiCountCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10 }; return () => ab.multiCountCriteria = o; });
            string rn = id + "_row0"; int li = 0;
            // 行核心
            add(rn + "_chosenAbility" + ExpectedCa[k] + "to" + (ExpectedCa[k] == 40 ? 30 : 40), TM_LgInt(0, "chosenAbility", ExpectedCa[k] == 40 ? 30 : 40));
            add(rn + "_playersAffected" + ExpectedPa[k] + "to" + (ExpectedPa[k] == 10 ? 20 : 10), TM_LgInt(0, "playersAffected", ExpectedPa[k] == 10 ? 20 : 10));
            add(rn + "_furtherMultiplier0to1", TM_LgInt(0, "furtherMultiplier", 1));
            add(rn + "_furtherMultiplier0to2", TM_LgInt(0, "furtherMultiplier", 2));
            add(rn + "_chanceOfHappening0to50", TM_LgInt(0, "chanceOfHappening", 50));
            add(rn + "_checkIfCasterInPlay0to1", TM_LgInt(0, "checkIfCasterInPlay", 1));
            add(rn + "_multiplierInjected", tc => { var lg = tc.abilities[0].logic[li]; var o = lg.multiplier; lg.multiplier = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 30 }; return () => lg.multiplier = o; });
            add(rn + "_damageInjectedNonZero", tc => { var lg = tc.abilities[0].logic[li]; var o = lg.damage; lg.damage = new CardAbilitiesTruth.DamageDto { minDamage = 1, maxDamage = 1, damageType = 0, valueOptions = 0 }; return () => lg.damage = o; });
            add(rn + "_healInjected", tc => { var lg = tc.abilities[0].logic[li]; var o = lg.heal; lg.heal = new CardAbilitiesTruth.HealDto { minValue = 1, maxValue = 1, valueOptions = 0 }; return () => lg.heal = o; });
            add(rn + "_handBuffInjected", tc => { var lg = tc.abilities[0].logic[li]; var o = lg.handBuff; lg.handBuff = new CardAbilitiesTruth.HandBuffDto { playersAffected = 10 }; return () => lg.handBuff = o; });
            add(rn + "_manaBuffInjected", tc => { var lg = tc.abilities[0].logic[li]; var o = lg.manaBuff; lg.manaBuff = new CardAbilitiesTruth.ManaBuffDto { manaAmount = 1 }; return () => lg.manaBuff = o; });
            add(rn + "_summonIsForEnemySet1", tc => { var lg = tc.abilities[0].logic[li]; var oSummon = lg.summon; var sm = oSummon; if (sm == null) { sm = new CardAbilitiesTruth.SummonDto(); lg.summon = sm; } int o = sm.isForEnemy; sm.isForEnemy = 1; return () => { sm.isForEnemy = o; lg.summon = oSummon; }; });
            add(rn + "_summonCreateAtPosSet1", tc => { var lg = tc.abilities[0].logic[li]; var oSummon = lg.summon; var sm = oSummon; if (sm == null) { sm = new CardAbilitiesTruth.SummonDto(); lg.summon = sm; } int o = sm.createAtPos; sm.createAtPos = 1; return () => { sm.createAtPos = o; lg.summon = oSummon; }; });
            add(rn + "_summonUnitsInjected", tc => { var lg = tc.abilities[0].logic[li]; var oSummon = lg.summon; var sm = oSummon; if (sm == null) { sm = new CardAbilitiesTruth.SummonDto(); lg.summon = sm; } var o = sm.unitsToSummon; sm.unitsToSummon = new[] { "B506_NOT_A_CARD" }; return () => { sm.unitsToSummon = o; lg.summon = oSummon; }; });
            // buff truth 逐字段
            add(rn + "_buff_buffType1to3", TM_BuffInt(0, "buffType", 3)); add(rn + "_buff_buffType1to2", TM_BuffInt(0, "buffType", 2)); add(rn + "_buff_buffType1to0", TM_BuffInt(0, "buffType", 0));
            for (int a = 0; a < 4; a++)
            {
                add(rn + "_buff_" + statFields[a] + "_" + st[a] + "to" + (st[a] + 1), TM_BuffInt(0, statFields[a], st[a] + 1));
                if (st[a] != 0) { add(rn + "_buff_" + statFields[a] + "_" + st[a] + "toNeg" + (-st[a]), TM_BuffInt(0, statFields[a], -st[a])); add(rn + "_buff_" + statFields[a] + "_" + st[a] + "to0", TM_BuffInt(0, statFields[a], 0)); }
                add(rn + "_buff_" + statFields[a] + "_extraDifferent", TM_BuffInt(0, statFields[a], st[a] == 0 ? 2 : st[a] + 2));
            }
            for (int a = 0; a < 4; a++) add(rn + "_buff_" + statVos[a] + "0to1", TM_BuffInt(0, statVos[a], 1));
            add(rn + "_buff_costChange0to1", TM_BuffInt(0, "costChange", 1)); add(rn + "_buff_costValueOptions0to90", TM_BuffInt(0, "costValueOptions", 90)); add(rn + "_buff_randomValueChange0to1", TM_BuffInt(0, "randomValueChange", 1));
            add(rn + "_buff_trait0to460", TM_BuffInt(0, "trait", 460)); add(rn + "_buff_traitValue0to1", TM_BuffInt(0, "traitValue", 1)); add(rn + "_buff_newRace0to3", TM_BuffInt(0, "newRace", 3));
            add(rn + "_buff_triggerEnchantAnim0to1", TM_BuffInt(0, "triggerEnchantAnim", 1)); add(rn + "_buff_extrinsic0to1", TM_BuffInt(0, "extrinsic", 1)); add(rn + "_buff_extrinsicVariable0to1", TM_BuffInt(0, "extrinsicVariable", 1));
            add(rn + "_buff_permanentBuff0to1", TM_BuffInt(0, "permanentBuff", 1)); add(rn + "_buff_doNotStack0to1", TM_BuffInt(0, "doNotStack", 1)); add(rn + "_buff_markOfChaosType0to10", TM_BuffInt(0, "markOfChaosType", 10));
            add(rn + "_buff_daemonHostType0to1", TM_BuffInt(0, "daemonHostType", 1)); add(rn + "_buff_mutationType0to3", TM_BuffInt(0, "mutationType", 3));
            if (ExpectedExpiry[k] == 1) { add(rn + "_buff_untilEndOfTurn1to0", TM_BuffInt(0, "untilEndOfTurn", 0)); add(rn + "_buff_untilEndOfTurn1to2", TM_BuffInt(0, "untilEndOfTurn", 2)); }
            else add(rn + "_buff_untilEndOfTurn0to1", TM_BuffInt(0, "untilEndOfTurn", 1));
            add(rn + "_buff_untilPlayerTurnStart0to1", TM_BuffInt(0, "untilPlayerTurnStart", 1)); add(rn + "_buff_untilEnemyTurnStart0to1", TM_BuffInt(0, "untilEnemyTurnStart", 1));
            add(rn + "_buff_untilFollowingPlayerTurnStart0to1", TM_BuffInt(0, "untilFollowingPlayerTurnStart", 1)); add(rn + "_buff_untilNextAttack0to1", TM_BuffInt(0, "untilNextAttack", 1));
            add(rn + "_buff_effectNameAdded", TM_BuffStr(0, "effectName", "B506_BUFF")); add(rn + "_buff_effectTextAdded", TM_BuffStr(0, "effectText", "B506_BUFF"));
            add(rn + "_buff_enchantmentRefAdded", tc => { var b = tc.abilities[0].logic[li].buff; var o = b.enchantment; b.enchantment = new CardAbilitiesTruth.PPtrDto { m_FileID = 0, m_PathID = 123 }; return () => b.enchantment = o; });
            add(rn + "_buff_nulled", tc => { var lg = tc.abilities[0].logic[li]; var o = lg.buff; lg.buff = null; return () => lg.buff = o; });
            // criteria truth 逐格
            add(rn + "_crit_targetsAffected" + ExpTa[k] + "to" + (ExpTa[k] == 20 ? 10 : 30), TM_CritInt(0, "targetsAffected", ExpTa[k] == 20 ? 10 : 30));
            add(rn + "_crit_friendlyUnits" + ExpFriendly[k] + "to" + (1 - ExpFriendly[k]), TM_CritInt(0, "friendlyUnits", 1 - ExpFriendly[k]));
            add(rn + "_crit_enemyUnits0to1", TM_CritInt(0, "enemyUnits", 1));
            add(rn + "_crit_includeHero" + ExpHero[k] + "to" + (1 - ExpHero[k]), TM_CritInt(0, "includeHero", 1 - ExpHero[k]));
            add(rn + "_crit_includeMinions" + ExpMinions[k] + "to" + (1 - ExpMinions[k]), TM_CritInt(0, "includeMinions", 1 - ExpMinions[k]));
            add(rn + "_crit_includeRemnants0to1", TM_CritInt(0, "includeRemnants", 1));
            add(rn + "_crit_includeSelf" + ExpSelf[k] + "to" + (1 - ExpSelf[k]), TM_CritInt(0, "includeSelf", 1 - ExpSelf[k]));
            add(rn + "_crit_maxTargets0to1", TM_CritInt(0, "maxTargets", 1));
            for (int f = 0; f < truthCritZero.Length; f++)
            {
                string fn = truthCritZero[f]; int v = fn == "spellType" ? 260 : fn == "conditionsFilter" ? 40 : 1;
                add(rn + "_crit_" + fn + "0to" + v, TM_CritInt(0, fn, v));
            }
            add(rn + "_crit_filterSpecificCardsInjected", tc => { var c = tc.abilities[0].logic[li].targetCriteria; var o = c.filterSpecificCards; c.filterSpecificCards = new[] { "B506_FAKE" }; return () => c.filterSpecificCards = o; });
            add(rn + "_crit_excludeEnchantmentsInjected", tc => { var c = tc.abilities[0].logic[li].targetCriteria; var o = c.excludeEnchantments; c.excludeEnchantments = new[] { 1 }; return () => c.excludeEnchantments = o; });
            add(rn + "_crit_countCriteriaInjected", tc => { var c = tc.abilities[0].logic[li].targetCriteria; var o = c.countCriteria; c.countCriteria = new CardAbilitiesTruth.CountCriteriaDto { targetsAffected = 10 }; return () => c.countCriteria = o; });
        }
        for (int i = 0; i < cases.Count; i++)
        {
            string name = cases[i].Key; string id = name.Substring(0, name.IndexOf('_')); int k = id == "AM14" ? 0 : id == "AM37" ? 1 : 2;
            TruthDriftCase(R, pool, s++, name, id, ExpectedKw[k], cases[i].Value);
        }
        R.Ok(cases.Count > 300, "neg.truthDrift.caseCountGt300", "cases=" + cases.Count);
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
            R.Section("POS", delegate { PosAm14(R, pool); PosAm37(R, pool); PosGsc32(R, pool); });
            R.Section("EDGE", delegate { EdgeSelfDirectIgnoresChosen(R, pool); EdgeDeadCarrierSelfBuffDeclined(R, pool); EdgeAm14RepeatRealTriggersStacks(R, pool); });
            R.Section("NEG", delegate { NegDirectEntrances(R, pool); NegRuntimeDrift(R, pool); NegTruthDrift(R, pool); });
        }
        catch (Exception e) { R.Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace); }
        finally { ResetMine(); }
        R.Finish();
    }
}
