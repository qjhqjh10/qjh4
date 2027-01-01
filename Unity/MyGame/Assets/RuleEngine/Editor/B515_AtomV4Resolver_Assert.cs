// B515_AtomV4Resolver_Assert.cs — 会话501 · P1 TargetResolver 第一个生产消费者：AtomEngine v4 `AtomBuffOthersResolveTargets` 薄适配
//
// 口径：本断言只钉「可观察行为」，不直调私有解析器。主路径 = 真·手牌打出 RuleCore.PlayCard(ctx,0,handIdx,slot,out placed)（扣费→离手→PlayTactic→原子入口）；
//   B495 同款的直接执行入口 RuleCore.StructuredAtomTryExecuteTacticForTest 只用于自然出牌不可达的边界（残骸/已死 chosen、chosen=null、未落盘/合成夹具、已死锚点新裁定）。
//   · DATA：全池扫描 v4 认领仍恰为 AM74/GOF98/TL44；旧 v1/v2/v3 集合与 7/2/4 计数、旧通用快照面 18 张不变；v4 卡不被其它 lane 认领、别的 lane 代表卡仍归自己；零 Drift 零计数。
//   · POS ：TL44 正常（护甲+2→生命+1，exec1 steps2 buffed2）；GOF98 友方非残骸 Beast 命中（生命+2→近战+2，buffed2）；
//           AM74 外→内原序（chosen 远程+2，外侧 slot7 先、内侧 slot5 后，各远程+2；buffed3，日志 #0/#1 顺序）。
//   · EDGE：TL44 残骸只吃 health 行（buffed1）、已死整卡认领但 0 生效（declined1）、chosen=null 两步空表（exec1 steps2 declined1）、Synapse 自然出牌让回旧复读（零原子计数，旧路给相邻也加）；
//           GOF98 非 Beast / 敌方 Beast / 督军 / 残骸 Beast 四种排除（均只 row0 生效，row1 零目标，buffed1）；GOF98 chosen=null 两步空表；
//           AM74 外侧残骸被剔 / 内侧残骸被剔（各只 buff 合格邻+buffed2）；仅督军相邻 / 独坐棋盘 / 两邻皆残骸（row1 零目标，buffed1）；AM74 chosen=null 两步空表。
//   · NEG ：GOF98 chosen 未落盘 ⇒ 契约 Indeterminate ⇒ 整卡 false、零计数、零半施加、gap 日志逐字同旧；
//           AM74 邻位合成未知卡种 ⇒ 契约 ta110 Indeterminate ⇒ 同样整卡回落、gap 日志逐字同旧（合成夹具，非卡池可达）；
//           ★ AM74 已死锚点新裁定：旧 v4 会给两邻 +2（fired2/buffed2），现契约回 Empty ⇒ fired0、buffed0、declined1、邻居零变化、零 RNG，且不是走「判不了」；自然 PlayCard 对三张卡的已死目标均 ErrNoTargetAvailable 且零计数。
// 全部场景 rng 游标前后不变（v4 canon maxTargets=0 ⇒ 零抽取）；executions/steps/buffed/declined 语义零改。
// ⚠️ 离屏 ownerprobe 绿只是 Editor/实现级快测；Unity Editor L1 / 全量 / Player L2 由主对话复核；不是验收。
using System;
using System.Collections.Generic;
using System.Text;
using RuleEngine;

public static class B515_AtomV4Resolver_Assert
{
    const string Tag = "B515ATOMV4R";
    const int SeedBase = 515000;
    const int KwInfantry = 5;
    const int KwBeast = 35;
    const string LaneV4 = "tactic_body_buffothers";
    const string ShT30 = "ta30_chosen";
    const string ShT90 = "ta90_friendly_beast";
    const string ShT110 = "ta110_adjacent_friendly_minions";
    const string GapUnplaced = "候选不在任何一方棋盘上 ⇒ 阵营判不了";
    const string GapUnknownKind = "卡种白名单：候选的卡种本版没建模（或对应那一格未知）⇒ 判不了";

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
    //  夹具（与 B495 同口径：真卡池 CardDatabase.Load + live truth）
    // ==================================================================================================
    static CardDef Get(List<CardDef> pool, string id)
    {
        if (pool == null) return null;
        for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].Id == id) return pool[i];
        return null;
    }

    static CardDef Pad(int p, int i) { return new CardDef("B515_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0); }
    static CardDef Hero(string id) { return new CardDef(id, id, "hero", "", null, "Test", 0, 0, 30, 0, null, subtype: "Warlord"); }

    /// <summary>合成兵：关键字号显式 AttachKeywordId（beast=35 / infantry=5），不走 subtype 兜底（同 B495）。</summary>
    static CardDef FakeUnit(string id, int attack, int health, int range, int keywordId)
    {
        var c = new CardDef(id, id, "unit", "", "common", "Test", 1, attack, health, range, null, subtype: keywordId == KwBeast ? "Beast" : "Infantry");
        c.AttachKeywordId(keywordId);
        return c;
    }

    static BattleContext Ctx(List<CardDef> pool, int seed)
    {
        var ctx = RuleCore.NewBattle(new List<CardDef> { Hero("B515_HERO0") }, new List<CardDef> { Hero("B515_HERO1") }, seed: seed, shuffle: false, cardPool: pool);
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

    /// <summary>从 from 起以「原子引擎[」开头的日志条数（用于钉零半执行/恰好三行）。</summary>
    static int AtomLogCount(BattleContext ctx, int from)
    {
        int n = 0;
        for (int i = Math.Max(0, from); i < ctx.Events.Count; i++) { string s = ctx.Events[i]; if (s != null && s.StartsWith("原子引擎[", StringComparison.Ordinal)) n++; }
        return n;
    }

    static string Tail(BattleContext ctx, int from, int max = 12)
    {
        var sb = new StringBuilder();
        for (int i = Math.Max(0, from); i < ctx.Events.Count && i < from + max; i++)
        {
            string s = ctx.Events[i] ?? "";
            if (s.Length > 260) s = s.Substring(0, 260);
            sb.Append(" || E").Append(i).Append(' ').Append(s);
        }
        return sb.ToString();
    }

    static string Stat(UnitState u) { return u == null ? "null" : u.Name + " atk=" + u.Attack + " rng=" + u.RangedAttack + " arm=" + u.Armor + " hp=" + u.Health + "/" + u.MaxHealth; }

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
    //  DATA — 全池扫描：v4 认领集合不变、其它 lane 不受影响
    // ==================================================================================================
    static void SectionData(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var v4 = new List<string>(); var v4Snap = new List<string>(); var v2 = new List<string>(); var v3 = new List<string>(); var v1 = new List<string>();
        int genericSnapNonEmpty = 0; int overlapOther = 0;
        for (int i = 0; i < pool.Count; i++)
        {
            var c = pool[i]; if (c == null) continue;
            var snaps = RuleCore.StructuredAtomSnapshotForTest(c);
            var s = snaps != null && snaps.Length == 1 ? snaps[0] : null;
            if (snaps != null && snaps.Length > 0) genericSnapNonEmpty++;
            bool ownsV4 = RuleCore.StructuredAtomOwnsBuffOthersTacticForTest(c);
            if (ownsV4) v4.Add(c.Id);
            if (s != null && s.Lane == LaneV4 && s.Atom != null && s.Atom.IndexOf("AddStats", StringComparison.Ordinal) >= 0) v4Snap.Add(c.Id);
            if (s != null && s.Lane == "keyword_unit")
            {
                if (s.Atom == "FixedDamage") v1.Add(c.Id);
                else if (s.Atom != null && s.Atom.IndexOf("AddStats", StringComparison.Ordinal) >= 0) v3.Add(c.Id);
            }
            if (RuleCore.StructuredAtomOwnsTacticBodyForTest(c)) v2.Add(c.Id);
            // 互斥：v4 认领的卡不得同时被其它独立 lane 的只读门认领；其它 lane 的卡也不得被 v4 认领。
            if (ownsV4)
            {
                if (RuleCore.StructuredAtomOwnsDamageStunTa90TacticForTest(c) || RuleCore.StructuredAtomOwnsBuffOnlyTacticForTest(c) || RuleCore.StructuredAtomOwnsTimedBuffTacticForTest(c)
                    || RuleCore.StructuredAtomOwnsTacticDamageRowsForTest(c) || RuleCore.StructuredAtomOwnsPositiveStatsTacticForTest(c) || RuleCore.StructuredAtomOwnsFixedDamageBodyForTest(c)
                    || RuleCore.StructuredAtomOwnsBodySingleAddTraitForTest(c) || RuleCore.StructuredAtomOwnsHealFixedForTest(c) || RuleCore.StructuredAtomOwnsTacticBodyForTest(c))
                    overlapOther++;
            }
            else if (RuleCore.StructuredAtomOwnsDamageStunTa90TacticForTest(c) || RuleCore.StructuredAtomOwnsBuffOnlyTacticForTest(c) || RuleCore.StructuredAtomOwnsTimedBuffTacticForTest(c)
                    || RuleCore.StructuredAtomOwnsTacticDamageRowsForTest(c) || RuleCore.StructuredAtomOwnsPositiveStatsTacticForTest(c) || RuleCore.StructuredAtomOwnsFixedDamageBodyForTest(c)
                    || RuleCore.StructuredAtomOwnsBodySingleAddTraitForTest(c) || RuleCore.StructuredAtomOwnsHealFixedForTest(c))
            {
                if (ownsV4) overlapOther++;
            }
        }
        v4.Sort(StringComparer.Ordinal); v4Snap.Sort(StringComparer.Ordinal); v2.Sort(StringComparer.Ordinal); v3.Sort(StringComparer.Ordinal); v1.Sort(StringComparer.Ordinal);
        string got4 = string.Join(",", v4.ToArray()); string got4Snap = string.Join(",", v4Snap.ToArray());
        R.Ok(v4.Count == 3 && got4 == "AM74,GOF98,TL44" && got4Snap == got4, "b515.data.v4Scan.exact3.claimAndSnapshotAgree", "claim=" + got4 + "(" + v4.Count + ") snapshot=" + got4Snap + "(" + v4Snap.Count + ")");
        R.Ok(string.Join(",", v1.ToArray()) == "AM29,AM32,AM6,EC5,GSC11,SOR21,SOR32", "b515.data.oldV1SetUnchanged", string.Join(",", v1.ToArray()));
        R.Ok(string.Join(",", v2.ToArray()) == "AM42,ASH45", "b515.data.oldV2SetUnchanged", string.Join(",", v2.ToArray()));
        R.Ok(string.Join(",", v3.ToArray()) == "AM25,EC25,GSC28,GSC9", "b515.data.oldV3SetUnchanged", string.Join(",", v3.ToArray()));
        R.Ok(v2.Count == 2 && v3.Count == 4 && v1.Count == 7, "b515.data.oldSets.counts", "v1=" + v1.Count + " v2=" + v2.Count + " v3=" + v3.Count);
        R.Ok(genericSnapNonEmpty == 18, "b515.data.genericSnapshotSurface.18cardsUnchanged", "genericSnapNonEmpty=" + genericSnapNonEmpty);
        R.Ok(overlapOther == 0, "b515.data.lanesDisjoint.v4VsOtherOwners", "overlap=" + overlapOther);
        R.Ok(Drift == 0 && ZeroCounts(), "b515.data.scan.noDriftNoCounts", Counters());

        var tl = Get(pool, "TL44"); var gof = Get(pool, "GOF98"); var am = Get(pool, "AM74");
        R.Ok(tl != null && gof != null && am != null, "b515.data.threeCards.present", tl == null ? "TL44 missing" : (gof == null ? "GOF98 missing" : (am == null ? "AM74 missing" : "ok")));
        if (tl != null)
        {
            var s = RuleCore.StructuredAtomSnapshotForTest(tl);
            R.Ok(RuleCore.StructuredAtomOwnsBuffOthersTacticForTest(tl) && s != null && s.Length == 1 && s[0].Lane == LaneV4 && s[0].Atom == "AddStats+AddStats" && s[0].StepTargetShapes != null && s[0].StepTargetShapes.Length == 2 && s[0].StepTargetShapes[0] == ShT30 && s[0].StepTargetShapes[1] == ShT30, "b515.data.TL44.snapshot.v4.ta30_ta30", s == null || s.Length == 0 || s[0].StepTargetShapes == null ? "null" : string.Join("→", s[0].StepTargetShapes));
            R.Ok(!RuleCore.StructuredAtomOwnsTacticBodyForTest(tl) && !RuleCore.StructuredAtomOwnsBuffOnlyTacticForTest(tl) && !RuleCore.StructuredAtomOwnsTimedBuffTacticForTest(tl) && !RuleCore.StructuredAtomOwnsHealFixedForTest(tl), "b515.data.TL44.notOtherLanes", "TL44 other lane predicates must stay false");
        }
        if (gof != null)
        {
            var s = RuleCore.StructuredAtomSnapshotForTest(gof);
            R.Ok(RuleCore.StructuredAtomOwnsBuffOthersTacticForTest(gof) && s != null && s.Length == 1 && s[0].Lane == LaneV4 && s[0].StepTargetShapes != null && s[0].StepTargetShapes.Length == 2 && s[0].StepTargetShapes[0] == ShT30 && s[0].StepTargetShapes[1] == ShT90, "b515.data.GOF98.snapshot.v4.ta30_ta90", s == null || s.Length == 0 || s[0].StepTargetShapes == null ? "null" : string.Join("→", s[0].StepTargetShapes));
            R.Ok(!RuleCore.StructuredAtomOwnsTacticBodyForTest(gof) && !RuleCore.StructuredAtomOwnsBuffOnlyTacticForTest(gof) && !RuleCore.StructuredAtomOwnsTimedBuffTacticForTest(gof) && !RuleCore.StructuredAtomOwnsHealFixedForTest(gof), "b515.data.GOF98.notOtherLanes", "GOF98 other lane predicates must stay false");
        }
        if (am != null)
        {
            var s = RuleCore.StructuredAtomSnapshotForTest(am);
            R.Ok(RuleCore.StructuredAtomOwnsBuffOthersTacticForTest(am) && s != null && s.Length == 1 && s[0].Lane == LaneV4 && s[0].StepTargetShapes != null && s[0].StepTargetShapes.Length == 2 && s[0].StepTargetShapes[0] == ShT30 && s[0].StepTargetShapes[1] == ShT110, "b515.data.AM74.snapshot.v4.ta30_ta110", s == null || s.Length == 0 || s[0].StepTargetShapes == null ? "null" : string.Join("→", s[0].StepTargetShapes));
            R.Ok(!RuleCore.StructuredAtomOwnsTacticBodyForTest(am) && !RuleCore.StructuredAtomOwnsBuffOnlyTacticForTest(am) && !RuleCore.StructuredAtomOwnsTimedBuffTacticForTest(am) && !RuleCore.StructuredAtomOwnsHealFixedForTest(am), "b515.data.AM74.notOtherLanes", "AM74 other lane predicates must stay false");
        }
        // 其它 lane 的代表卡仍归自己（细项由 B496–B512 各自基线负责；这里只做邻接烟测，确认没被 v4 吞掉）。
        R.Ok(Get(pool, "BL73") != null && RuleCore.StructuredAtomOwnsDamageStunTa90TacticForTest(Get(pool, "BL73")) && !RuleCore.StructuredAtomOwnsBuffOthersTacticForTest(Get(pool, "BL73")), "b515.data.otherLane.bl73.v5Stays", "BL73 must stay v5 DamageStunTa90");
        R.Ok(Get(pool, "EC7") != null && RuleCore.StructuredAtomOwnsFriendlyAddStatsKeywordForTest(Get(pool, "EC7")) && !RuleCore.StructuredAtomOwnsBuffOthersTacticForTest(Get(pool, "EC7")), "b515.data.otherLane.ec7.v5Stays", "EC7 must stay v5 friendly-addstats keyword");
        R.Ok(Get(pool, "AM45") != null && RuleCore.StructuredAtomOwnsBuffOnlyTacticForTest(Get(pool, "AM45")) && !RuleCore.StructuredAtomOwnsBuffOthersTacticForTest(Get(pool, "AM45")), "b515.data.otherLane.am45.v6Stays", "AM45 must stay v6 buffonly");
        R.Ok(Get(pool, "DA50") != null && RuleCore.StructuredAtomOwnsTimedBuffTacticForTest(Get(pool, "DA50")) && !RuleCore.StructuredAtomOwnsBuffOthersTacticForTest(Get(pool, "DA50")), "b515.data.otherLane.da50.v7Stays", "DA50 must stay v7 timed");
        R.Ok(Get(pool, "SOR43") != null && RuleCore.StructuredAtomOwnsTacticDamageRowsForTest(Get(pool, "SOR43")) && !RuleCore.StructuredAtomOwnsBuffOthersTacticForTest(Get(pool, "SOR43")), "b515.data.otherLane.sor43.v9Stays", "SOR43 must stay v9 damage-rows");
        R.Ok(Get(pool, "AM42") != null && RuleCore.StructuredAtomOwnsTacticBodyForTest(Get(pool, "AM42")) && !RuleCore.StructuredAtomOwnsBuffOthersTacticForTest(Get(pool, "AM42")), "b515.data.otherLane.am42.v2Stays", "AM42 must stay legacy v2");
        R.Ok(Drift == 0 && ZeroCounts(), "b515.data.afterLaneProbes.noDriftNoCounts", Counters());
        ResetMine();
    }

    // ==================================================================================================
    //  POS — 自然手牌打出命中
    // ==================================================================================================
    static void PosTl44Normal(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 1);
        var chosen = PlaceReady(ctx, 0, 2, FakeUnit("B515_TL44_CHOSEN", 2, 4, 1, KwInfantry));
        var otherAlly = PlaceReady(ctx, 0, 6, FakeUnit("B515_TL44_OTHER", 3, 5, 2, KwInfantry));
        var hero0 = ctx.Players[0].Warlord;
        var enemy = PlaceReady(ctx, 1, 0, FakeUnit("B515_TL44_ENEMY", 2, 4, 1, KwInfantry));
        var hero1 = ctx.Players[1].Warlord;
        if (chosen == null || otherAlly == null || hero0 == null || enemy == null || hero1 == null) { R.Ok(false, "b515.pos.TL44.setup", "null"); return; }
        int atk0 = chosen.Attack, rng0 = chosen.RangedAttack, arm0 = chosen.Armor, hp0 = chosen.Health, mhp0 = chosen.MaxHealth;
        string sOther = Stat(otherAlly), sHero0 = Stat(hero0), sEnemy = Stat(enemy), sHero1 = Stat(hero1);
        int e0 = ctx.Players[0].Energy; int ev0 = ctx.Events.Count; int ri0 = ctx.RandomNumbersIndex; int hand0 = ctx.Players[0].Hand.Count;
        int code = PlayTacticFromHand(ctx, Get(pool, "TL44"), 2);
        R.Ok(code == RuleCodes.OK && ctx.Players[0].Energy == e0 - 3 && ctx.Players[0].Hand.Count == hand0, "b515.pos.TL44.naturalPlay.OK.paid3.leftHand", "code=" + code + " energy " + e0 + "→" + ctx.Players[0].Energy + " hand=" + ctx.Players[0].Hand.Count + " " + Tail(ctx, ev0));
        R.Ok(chosen.Armor == arm0 + 2 && chosen.Health == hp0 + 1 && chosen.MaxHealth == mhp0 + 1, "b515.pos.TL44.chosen.armour+2.thenHealth+1.curAndMax", "armour " + arm0 + "→" + chosen.Armor + " hp " + hp0 + "/" + mhp0 + "→" + chosen.Health + "/" + chosen.MaxHealth);
        R.Ok(chosen.Attack == atk0 && chosen.RangedAttack == rng0 && chosen.IsAlive, "b515.pos.TL44.chosen.otherStatsUntouched", Stat(chosen));
        R.Ok(Stat(otherAlly) == sOther && Stat(hero0) == sHero0 && Stat(enemy) == sEnemy && Stat(hero1) == sHero1, "b515.pos.TL44.otherFriendlyEnemyWarlordsUntouched", "other=" + Stat(otherAlly) + " hero0=" + Stat(hero0) + " enemy=" + Stat(enemy) + " hero1=" + Stat(hero1));
        R.Ok(Exec == 1 && Steps == 2 && Buffed == 2 && Applied == 0 && Stunned == 0 && Declined == 0 && Drift == 0, "b515.pos.TL44.counters.exec1.steps2.buffed2", Counters());
        R.Ok(ctx.RandomNumbersIndex == ri0, "b515.pos.TL44.noRngConsumed", "rng " + ri0 + "→" + ctx.RandomNumbersIndex);
        int i0 = LogIdx(ctx, ev0, "原子引擎[AddStats]·TL44·step0：组合步骤 0/2"); int i1 = LogIdx(ctx, ev0, "原子引擎[AddStats]·TL44·step1：组合步骤 1/2"); int iS = LogIdx(ctx, ev0, "原子引擎[AddStats+AddStats]·TL44·tactic");
        R.Ok(i0 >= 0 && i1 > i0 && iS > i1 && AtomLogCount(ctx, ev0) == 3, "b515.pos.TL44.logs.threeLines.stepOrder", "i0=" + i0 + " i1=" + i1 + " iS=" + iS + " atoms=" + AtomLogCount(ctx, ev0) + " " + Tail(ctx, ev0));
        string L0 = i0 >= 0 ? ctx.Events[i0] : ""; string L1 = i1 >= 0 ? ctx.Events[i1] : ""; string LS = iS >= 0 ? ctx.Events[iS] : "";
        R.Ok(L0.IndexOf(ShT30, StringComparison.Ordinal) >= 0 && L0.IndexOf("armour+2", StringComparison.Ordinal) >= 0 && L0.IndexOf("生效 1/1 个目标", StringComparison.Ordinal) >= 0
            && L0.IndexOf("#0 B515_TL44_CHOSEN(slot=2)", StringComparison.Ordinal) >= 0 && L0.IndexOf("Armour " + arm0 + "→" + (arm0 + 2), StringComparison.Ordinal) >= 0
            && L0.EndsWith("计数[executions=1,applied=0,stunned=0,buffed=1,steps=1,declined=0]", StringComparison.Ordinal), "b515.pos.TL44.log.step0.armour2.chosenOnly", L0);
        R.Ok(L1.IndexOf(ShT30, StringComparison.Ordinal) >= 0 && L1.IndexOf("health+1", StringComparison.Ordinal) >= 0 && L1.IndexOf("生效 1/1 个目标", StringComparison.Ordinal) >= 0
            && L1.IndexOf("#0 B515_TL44_CHOSEN(slot=2)", StringComparison.Ordinal) >= 0 && L1.IndexOf("Health " + hp0 + "/" + mhp0 + "→" + (hp0 + 1) + "/" + (mhp0 + 1), StringComparison.Ordinal) >= 0
            && L1.EndsWith("计数[executions=1,applied=0,stunned=0,buffed=2,steps=2,declined=0]", StringComparison.Ordinal), "b515.pos.TL44.log.step1.health1.sameChosen", L1);
        R.Ok(LS.IndexOf("2 步", StringComparison.Ordinal) >= 0 && LS.IndexOf("buffHits=2", StringComparison.Ordinal) >= 0 && LS.EndsWith("计数[executions=1,applied=0,stunned=0,buffed=2,steps=2,declined=0]", StringComparison.Ordinal), "b515.pos.TL44.log.summary.buffHits2", LS);
        R.Ok(LogIdx(ctx, ev0, "目标解算判不了") < 0 && LogIdx(ctx, ev0, "criteria_indeterminate") < 0, "b515.pos.TL44.noFallbackGapLog", Tail(ctx, ev0));
    }

    static void PosGof98BeastHit(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 2);
        var chosen = PlaceReady(ctx, 0, 0, FakeUnit("B515_BEAST_CHOSEN", 3, 4, 0, KwBeast));
        var otherBeast = PlaceReady(ctx, 0, 6, FakeUnit("B515_BEAST_OTHER", 4, 6, 0, KwBeast));
        var nonBeast = PlaceReady(ctx, 0, 5, FakeUnit("B515_INFANTRY_ALLY", 2, 3, 1, KwInfantry));
        var hero0 = ctx.Players[0].Warlord;
        var enemyBeast = PlaceReady(ctx, 1, 0, FakeUnit("B515_BEAST_ENEMY", 5, 6, 0, KwBeast));
        var hero1 = ctx.Players[1].Warlord;
        if (chosen == null || otherBeast == null || nonBeast == null || hero0 == null || enemyBeast == null || hero1 == null) { R.Ok(false, "b515.pos.GOF98.setup", "null"); return; }
        int atk0 = chosen.Attack, rng0 = chosen.RangedAttack, arm0 = chosen.Armor, hp0 = chosen.Health, mhp0 = chosen.MaxHealth;
        string sBeast = Stat(otherBeast), sNon = Stat(nonBeast), sHero0 = Stat(hero0), sEnemy = Stat(enemyBeast), sHero1 = Stat(hero1);
        int e0 = ctx.Players[0].Energy; int ev0 = ctx.Events.Count; int ri0 = ctx.RandomNumbersIndex; int hand0 = ctx.Players[0].Hand.Count;
        int code = PlayTacticFromHand(ctx, Get(pool, "GOF98"), 0);
        R.Ok(code == RuleCodes.OK && ctx.Players[0].Energy == e0 - 1 && ctx.Players[0].Hand.Count == hand0, "b515.pos.GOF98.naturalPlay.OK.paid1.leftHand", "code=" + code + " energy " + e0 + "→" + ctx.Players[0].Energy + " hand=" + ctx.Players[0].Hand.Count + " " + Tail(ctx, ev0));
        R.Ok(chosen.Health == hp0 + 2 && chosen.MaxHealth == mhp0 + 2 && chosen.Attack == atk0 + 2, "b515.pos.GOF98.chosen.health+2.curAndMax.thenMelee+2", "hp " + hp0 + "/" + mhp0 + "→" + chosen.Health + "/" + chosen.MaxHealth + " atk " + atk0 + "→" + chosen.Attack);
        R.Ok(chosen.RangedAttack == rng0 && chosen.Armor == arm0 && chosen.IsAlive, "b515.pos.GOF98.chosen.rangedArmourUntouched", Stat(chosen));
        R.Ok(Stat(otherBeast) == sBeast && Stat(nonBeast) == sNon && Stat(hero0) == sHero0 && Stat(enemyBeast) == sEnemy && Stat(hero1) == sHero1, "b515.pos.GOF98.onlyChosenBeastAffected", "otherBeast=" + Stat(otherBeast) + " nonBeast=" + Stat(nonBeast) + " hero0=" + Stat(hero0) + " enemyBeast=" + Stat(enemyBeast) + " hero1=" + Stat(hero1));
        R.Ok(Exec == 1 && Steps == 2 && Buffed == 2 && Applied == 0 && Stunned == 0 && Declined == 0 && Drift == 0, "b515.pos.GOF98.counters.exec1.steps2.buffed2", Counters());
        R.Ok(ctx.RandomNumbersIndex == ri0, "b515.pos.GOF98.noRngConsumed", "rng " + ri0 + "→" + ctx.RandomNumbersIndex);
        int i0 = LogIdx(ctx, ev0, "原子引擎[AddStats]·GOF98·step0：组合步骤 0/2"); int i1 = LogIdx(ctx, ev0, "原子引擎[AddStats]·GOF98·step1：组合步骤 1/2"); int iS = LogIdx(ctx, ev0, "原子引擎[AddStats+AddStats]·GOF98·tactic");
        R.Ok(i0 >= 0 && i1 > i0 && iS > i1 && AtomLogCount(ctx, ev0) == 3, "b515.pos.GOF98.logs.threeLines.stepOrder", "i0=" + i0 + " i1=" + i1 + " iS=" + iS + " atoms=" + AtomLogCount(ctx, ev0) + " " + Tail(ctx, ev0));
        string L0 = i0 >= 0 ? ctx.Events[i0] : ""; string L1 = i1 >= 0 ? ctx.Events[i1] : ""; string LS = iS >= 0 ? ctx.Events[iS] : "";
        R.Ok(L0.IndexOf(ShT30, StringComparison.Ordinal) >= 0 && L0.IndexOf("health+2", StringComparison.Ordinal) >= 0 && L0.IndexOf("生效 1/1 个目标", StringComparison.Ordinal) >= 0
            && L0.IndexOf("#0 B515_BEAST_CHOSEN(slot=0)", StringComparison.Ordinal) >= 0 && L0.IndexOf("Health " + hp0 + "/" + mhp0 + "→" + (hp0 + 2) + "/" + (mhp0 + 2), StringComparison.Ordinal) >= 0
            && L0.EndsWith("计数[executions=1,applied=0,stunned=0,buffed=1,steps=1,declined=0]", StringComparison.Ordinal), "b515.pos.GOF98.log.step0.ta30.health2", L0);
        R.Ok(L1.IndexOf(ShT90, StringComparison.Ordinal) >= 0 && L1.IndexOf("melee+2", StringComparison.Ordinal) >= 0 && L1.IndexOf("生效 1/1 个目标", StringComparison.Ordinal) >= 0
            && L1.IndexOf("#0 B515_BEAST_CHOSEN(slot=0)", StringComparison.Ordinal) >= 0 && L1.IndexOf("Attack " + atk0 + "→" + (atk0 + 2), StringComparison.Ordinal) >= 0
            && L1.IndexOf("B515_BEAST_OTHER", StringComparison.Ordinal) < 0 && L1.IndexOf("B515_INFANTRY_ALLY", StringComparison.Ordinal) < 0 && L1.IndexOf("B515_BEAST_ENEMY", StringComparison.Ordinal) < 0
            && L1.EndsWith("计数[executions=1,applied=0,stunned=0,buffed=2,steps=2,declined=0]", StringComparison.Ordinal), "b515.pos.GOF98.log.step1.ta90.beastChosenOnly", L1);
        R.Ok(LS.IndexOf("buffHits=2", StringComparison.Ordinal) >= 0 && LS.IndexOf("2 步", StringComparison.Ordinal) >= 0 && LS.EndsWith("计数[executions=1,applied=0,stunned=0,buffed=2,steps=2,declined=0]", StringComparison.Ordinal), "b515.pos.GOF98.log.summary.buffHits2", LS);
        R.Ok(LogIdx(ctx, ev0, "目标解算判不了") < 0, "b515.pos.GOF98.noFallbackGapLog", Tail(ctx, ev0));
    }

    static void PosAm74OuterThenInner(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 3);
        // 槽位：左翼 0..3（外→内）· 4 督军 · 右翼 5..8（内→外）。chosen 放 6（右翼第 2 个）：原版相邻表原序 = 外侧 slot7、内侧 slot5。
        var farAlly = PlaceReady(ctx, 0, 0, FakeUnit("B515_AM74_NONADJ", 2, 4, 1, KwInfantry));
        var adjInner = PlaceReady(ctx, 0, 5, FakeUnit("B515_AM74_ADJ_INNER", 3, 5, 1, KwInfantry));
        var chosen = PlaceReady(ctx, 0, 6, FakeUnit("B515_AM74_CHOSEN", 4, 4, 2, KwInfantry));
        var adjOuter = PlaceReady(ctx, 0, 7, FakeUnit("B515_AM74_ADJ_OUTER", 1, 3, 0, KwInfantry));
        var hero0 = ctx.Players[0].Warlord;
        var enemy = PlaceReady(ctx, 1, 0, FakeUnit("B515_AM74_ENEMY", 2, 4, 1, KwInfantry));
        var hero1 = ctx.Players[1].Warlord;
        if (farAlly == null || adjInner == null || chosen == null || adjOuter == null || hero0 == null || enemy == null || hero1 == null) { R.Ok(false, "b515.pos.AM74.setup", "null"); return; }
        int cA = chosen.Attack, cR = chosen.RangedAttack, cArm = chosen.Armor, cHp = chosen.Health, cMhp = chosen.MaxHealth;
        int inR = adjInner.RangedAttack, outR = adjOuter.RangedAttack, inAtk = adjInner.Attack, outAtk = adjOuter.Attack;
        string sFar = Stat(farAlly), sHero0 = Stat(hero0), sEnemy = Stat(enemy), sHero1 = Stat(hero1);
        int e0 = ctx.Players[0].Energy; int ev0 = ctx.Events.Count; int ri0 = ctx.RandomNumbersIndex; int hand0 = ctx.Players[0].Hand.Count;
        int code = PlayTacticFromHand(ctx, Get(pool, "AM74"), 6);
        R.Ok(code == RuleCodes.OK && ctx.Players[0].Energy == e0 - 3 && ctx.Players[0].Hand.Count == hand0, "b515.pos.AM74.naturalPlay.OK.paid3.leftHand", "code=" + code + " energy " + e0 + "→" + ctx.Players[0].Energy + " hand=" + ctx.Players[0].Hand.Count + " " + Tail(ctx, ev0));
        R.Ok(chosen.RangedAttack == cR + 2, "b515.pos.AM74.row0.chosenRanged+2.exactlyOnce", "ranged " + cR + "→" + chosen.RangedAttack);
        R.Ok(adjInner.RangedAttack == inR + 2 && adjOuter.RangedAttack == outR + 2, "b515.pos.AM74.row1.bothAdjacentFriendlyMinionsRanged+2", "inner " + inR + "→" + adjInner.RangedAttack + " outer " + outR + "→" + adjOuter.RangedAttack);
        R.Ok(chosen.Attack == cA && chosen.Armor == cArm && chosen.Health == cHp && chosen.MaxHealth == cMhp && adjInner.Attack == inAtk && adjOuter.Attack == outAtk && adjInner.Armor == 0 && adjOuter.Armor == 0 && adjInner.Health == 5 && adjOuter.Health == 3, "b515.pos.AM74.attackArmourHealthUntouched", Stat(chosen) + " inner " + Stat(adjInner) + " outer " + Stat(adjOuter));
        R.Ok(Stat(farAlly) == sFar && Stat(hero0) == sHero0 && Stat(enemy) == sEnemy && Stat(hero1) == sHero1, "b515.pos.AM74.nonAdjacentEnemiesWarlordsUntouched", "far=" + Stat(farAlly) + " hero0=" + Stat(hero0) + " enemy=" + Stat(enemy) + " hero1=" + Stat(hero1));
        R.Ok(Exec == 1 && Steps == 2 && Buffed == 3 && Applied == 0 && Stunned == 0 && Declined == 0 && Drift == 0, "b515.pos.AM74.counters.exec1.steps2.buffed3", Counters());
        R.Ok(ctx.RandomNumbersIndex == ri0, "b515.pos.AM74.noRngConsumed", "rng " + ri0 + "→" + ctx.RandomNumbersIndex);
        int i0 = LogIdx(ctx, ev0, "原子引擎[AddStats]·AM74·step0：组合步骤 0/2"); int i1 = LogIdx(ctx, ev0, "原子引擎[AddStats]·AM74·step1：组合步骤 1/2"); int iS = LogIdx(ctx, ev0, "原子引擎[AddStats+AddStats]·AM74·tactic");
        R.Ok(i0 >= 0 && i1 > i0 && iS > i1 && AtomLogCount(ctx, ev0) == 3, "b515.pos.AM74.logs.threeLines.stepOrder", "i0=" + i0 + " i1=" + i1 + " iS=" + iS + " atoms=" + AtomLogCount(ctx, ev0) + " " + Tail(ctx, ev0));
        string L0 = i0 >= 0 ? ctx.Events[i0] : ""; string L1 = i1 >= 0 ? ctx.Events[i1] : ""; string LS = iS >= 0 ? ctx.Events[iS] : "";
        R.Ok(L0.IndexOf(ShT30, StringComparison.Ordinal) >= 0 && L0.IndexOf("ranged+2", StringComparison.Ordinal) >= 0 && L0.IndexOf("生效 1/1 个目标", StringComparison.Ordinal) >= 0
            && L0.IndexOf("#0 B515_AM74_CHOSEN(slot=6)", StringComparison.Ordinal) >= 0 && L0.IndexOf("RangedAttack " + cR + "→" + (cR + 2), StringComparison.Ordinal) >= 0
            && L0.IndexOf("B515_AM74_ADJ_", StringComparison.Ordinal) < 0 && L0.EndsWith("计数[executions=1,applied=0,stunned=0,buffed=1,steps=1,declined=0]", StringComparison.Ordinal), "b515.pos.AM74.log.step0.chosenOnly", L0);
        int pOuterTag = L1.IndexOf("#0 B515_AM74_ADJ_OUTER(slot=7)", StringComparison.Ordinal); int pInnerTag = L1.IndexOf("#1 B515_AM74_ADJ_INNER(slot=5)", StringComparison.Ordinal);
        R.Ok(L1.IndexOf(ShT110, StringComparison.Ordinal) >= 0 && L1.IndexOf("ranged+2", StringComparison.Ordinal) >= 0 && L1.IndexOf("生效 2/2 个目标", StringComparison.Ordinal) >= 0
            && pOuterTag >= 0 && pInnerTag > pOuterTag, "b515.pos.AM74.log.step1.outerIsHash0.innerIsHash1", L1);
        R.Ok(L1.IndexOf("RangedAttack " + outR + "→" + (outR + 2), StringComparison.Ordinal) > pOuterTag && L1.IndexOf("B515_AM74_ADJ_OUTER(slot=7)", StringComparison.Ordinal) >= 0
            && L1.IndexOf("RangedAttack " + inR + "→" + (inR + 2), StringComparison.Ordinal) > pInnerTag
            && L1.IndexOf("B515_AM74_CHOSEN", StringComparison.Ordinal) < 0 && L1.IndexOf("B515_AM74_NONADJ", StringComparison.Ordinal) < 0 && L1.IndexOf("B515_HERO0", StringComparison.Ordinal) < 0
            && L1.EndsWith("计数[executions=1,applied=0,stunned=0,buffed=3,steps=2,declined=0]", StringComparison.Ordinal), "b515.pos.AM74.log.step1.outerThenInnerOnly.deltasAppliedInOrder", L1);
        R.Ok(LS.IndexOf("buffHits=3", StringComparison.Ordinal) >= 0 && LS.IndexOf("2 步", StringComparison.Ordinal) >= 0 && LS.EndsWith("计数[executions=1,applied=0,stunned=0,buffed=3,steps=2,declined=0]", StringComparison.Ordinal), "b515.pos.AM74.log.summary.buffHits3", LS);
        R.Ok(LogIdx(ctx, ev0, "目标解算判不了") < 0, "b515.pos.AM74.noFallbackGapLog", Tail(ctx, ev0));
    }

    // ==================================================================================================
    //  EDGE — TL44 (ta30)
    // ==================================================================================================
    static void EdgeTl44RemnantAlive(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 11);
        var rem = PlaceReady(ctx, 0, 2, FakeUnit("B515_TL44_REMNANT", 1, 3, 0, KwInfantry));
        if (rem == null) { R.Ok(false, "b515.edge.TL44.remnant.setup", "null"); return; }
        rem.IsRemnant = true;
        int arm0 = rem.Armor, hp0 = rem.Health, mhp0 = rem.MaxHealth, atk0 = rem.Attack; int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count;
        int fired; bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "TL44"), rem, out fired);
        R.Ok(claimed && fired == 1 && rem.Armor == arm0 && rem.Health == hp0 + 1 && rem.MaxHealth == mhp0 + 1 && rem.Attack == atk0, "b515.edge.TL44.remnant.armourRowRejected.healthRowApplies.zeroHalfApply", "claimed=" + claimed + " fired=" + fired + " " + Stat(rem));
        R.Ok(Exec == 1 && Steps == 2 && Buffed == 1 && Declined == 0 && Applied == 0 && Stunned == 0 && Drift == 0, "b515.edge.TL44.remnant.counters.exec1.steps2.buffed1", Counters());
        R.Ok(ctx.RandomNumbersIndex == ri0, "b515.edge.TL44.remnant.noRngConsumed", "rng " + ri0 + "→" + ctx.RandomNumbersIndex);
        int iRefuse = LogIdx(ctx, ev0, "原子引擎[AddStats]·TL44·step0：'B515_TL44_REMNANT' 是残骸");
        int i0 = LogIdx(ctx, ev0, "原子引擎[AddStats]·TL44·step0：组合步骤 0/2"); int i1 = LogIdx(ctx, ev0, "原子引擎[AddStats]·TL44·step1：组合步骤 1/2"); int iS = LogIdx(ctx, ev0, "原子引擎[AddStats+AddStats]·TL44·tactic");
        string L0 = i0 >= 0 ? ctx.Events[i0] : ""; string L1 = i1 >= 0 ? ctx.Events[i1] : ""; string LS = iS >= 0 ? ctx.Events[iS] : "";
        R.Ok(iRefuse >= 0 && i0 > iRefuse && i1 > i0 && iS > i1 && AtomLogCount(ctx, ev0) == 4, "b515.edge.TL44.remnant.logs.refusalThenStepsThenSummary", "iRefuse=" + iRefuse + " i0=" + i0 + " i1=" + i1 + " iS=" + iS + " atoms=" + AtomLogCount(ctx, ev0) + " " + Tail(ctx, ev0));
        R.Ok(L0.IndexOf(ShT30, StringComparison.Ordinal) >= 0 && L0.IndexOf("armour+2", StringComparison.Ordinal) >= 0 && L0.IndexOf("生效 0/1 个目标", StringComparison.Ordinal) >= 0 && L0.IndexOf("#0 B515_TL44_REMNANT(slot=2,残骸)", StringComparison.Ordinal) >= 0
            && L0.IndexOf("Armour " + arm0 + "→" + arm0, StringComparison.Ordinal) >= 0 && L0.IndexOf("✗未生效", StringComparison.Ordinal) >= 0 && L0.EndsWith("计数[executions=1,applied=0,stunned=0,buffed=0,steps=1,declined=0]", StringComparison.Ordinal), "b515.edge.TL44.remnant.log.step0.notApplied", L0);
        R.Ok(L1.IndexOf(ShT30, StringComparison.Ordinal) >= 0 && L1.IndexOf("health+1", StringComparison.Ordinal) >= 0 && L1.IndexOf("生效 1/1 个目标", StringComparison.Ordinal) >= 0 && L1.IndexOf("#0 B515_TL44_REMNANT(slot=2,残骸)", StringComparison.Ordinal) >= 0
            && L1.IndexOf("Health " + hp0 + "/" + mhp0 + "→" + (hp0 + 1) + "/" + (mhp0 + 1), StringComparison.Ordinal) >= 0 && L1.IndexOf("✓", StringComparison.Ordinal) >= 0
            && L1.EndsWith("计数[executions=1,applied=0,stunned=0,buffed=1,steps=2,declined=0]", StringComparison.Ordinal), "b515.edge.TL44.remnant.log.step1.appliedToRemnant", L1);
        R.Ok(LS.IndexOf("buffHits=1", StringComparison.Ordinal) >= 0 && LS.EndsWith("计数[executions=1,applied=0,stunned=0,buffed=1,steps=2,declined=0]", StringComparison.Ordinal), "b515.edge.TL44.remnant.log.summary", LS);
    }

    static void EdgeTl44Dead(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 12);
        var dead = PlaceReady(ctx, 0, 2, FakeUnit("B515_TL44_DEAD", 2, 4, 1, KwInfantry));
        if (dead == null) { R.Ok(false, "b515.edge.TL44.dead.setup", "null"); return; }
        dead.Health = 0;
        string s0 = Stat(dead); int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count;
        int fired; bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "TL44"), dead, out fired);
        R.Ok(claimed && fired == 0 && Stat(dead) == s0 && !dead.IsAlive, "b515.edge.TL44.dead.ta30StillTargetsChosen.applyRefused.zeroEffect", "claimed=" + claimed + " fired=" + fired + " " + Stat(dead));
        R.Ok(Exec == 1 && Steps == 2 && Buffed == 0 && Declined == 1 && Applied == 0 && Stunned == 0 && Drift == 0, "b515.edge.TL44.dead.counters.exec1.steps2.buffed0.declined1", Counters());
        R.Ok(ctx.RandomNumbersIndex == ri0, "b515.edge.TL44.dead.noRngConsumed", "rng " + ri0 + "→" + ctx.RandomNumbersIndex);
        int i0 = LogIdx(ctx, ev0, "原子引擎[AddStats]·TL44·step0：组合步骤 0/2"); int i1 = LogIdx(ctx, ev0, "原子引擎[AddStats]·TL44·step1：组合步骤 1/2"); int iS = LogIdx(ctx, ev0, "原子引擎[AddStats+AddStats]·TL44·tactic");
        string L0 = i0 >= 0 ? ctx.Events[i0] : ""; string L1 = i1 >= 0 ? ctx.Events[i1] : ""; string LS = iS >= 0 ? ctx.Events[iS] : "";
        R.Ok(i0 >= 0 && i1 > i0 && iS > i1 && AtomLogCount(ctx, ev0) == 3, "b515.edge.TL44.dead.logs.threeLines.stepOrder", "i0=" + i0 + " i1=" + i1 + " iS=" + iS + " atoms=" + AtomLogCount(ctx, ev0) + " " + Tail(ctx, ev0));
        R.Ok(L0.IndexOf("生效 0/1 个目标", StringComparison.Ordinal) >= 0 && L0.IndexOf("#0 B515_TL44_DEAD(slot=2)", StringComparison.Ordinal) >= 0 && L0.IndexOf("Armour 0→0", StringComparison.Ordinal) >= 0 && L0.IndexOf("✗未生效", StringComparison.Ordinal) >= 0, "b515.edge.TL44.dead.log.step0.chosenListedApplyFailed", L0);
        R.Ok(L1.IndexOf("health+1", StringComparison.Ordinal) >= 0 && L1.IndexOf("生效 0/1 个目标", StringComparison.Ordinal) >= 0 && L1.IndexOf("#0 B515_TL44_DEAD(slot=2)", StringComparison.Ordinal) >= 0 && L1.IndexOf("Health 0/4→0/4 ✗未生效", StringComparison.Ordinal) >= 0, "b515.edge.TL44.dead.log.step1.chosenListedApplyFailed", L1);
        R.Ok(LS.IndexOf("buffHits=0", StringComparison.Ordinal) >= 0 && LS.EndsWith("计数[executions=1,applied=0,stunned=0,buffed=0,steps=2,declined=1]", StringComparison.Ordinal) && LogIdx(ctx, ev0, "目标解算判不了") < 0, "b515.edge.TL44.dead.log.summary.declined1.notGap", LS);
    }

    static void EdgeTl44SynapseNatural(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 13);
        var chosen = PlaceReady(ctx, 0, 5, FakeUnit("B515_TL44_SYN", 3, 5, 1, KwInfantry));
        var adj = PlaceReady(ctx, 0, 6, FakeUnit("B515_TL44_SYN_ADJ", 2, 4, 1, KwInfantry));
        if (chosen == null || adj == null) { R.Ok(false, "b515.edge.TL44.synapse.setup", "null"); return; }
        chosen.AddKeyword(KeywordTable.Synapse, 1);
        int cA = chosen.Attack, cR = chosen.RangedAttack, cArm = chosen.Armor, cHp = chosen.Health, cMhp = chosen.MaxHealth;
        int aA = adj.Attack, aR = adj.RangedAttack, aArm = adj.Armor, aHp = adj.Health, aMhp = adj.MaxHealth;
        int e0 = ctx.Players[0].Energy; int ev0 = ctx.Events.Count; int ri0 = ctx.RandomNumbersIndex; int hand0 = ctx.Players[0].Hand.Count;
        int code = PlayTacticFromHand(ctx, Get(pool, "TL44"), 5);
        R.Ok(code == RuleCodes.OK && ctx.Players[0].Energy == e0 - 3 && ctx.Players[0].Hand.Count == hand0, "b515.edge.TL44.synapse.naturalPlay.OK.paid3.leftHand", "code=" + code + " energy " + e0 + "→" + ctx.Players[0].Energy + " hand=" + ctx.Players[0].Hand.Count + " " + Tail(ctx, ev0));
        R.Ok(ZeroCounts(), "b515.edge.TL44.synapse.naturalPlay.zeroAtomCounts.notClaimedByV4", Counters());
        R.Ok(ctx.RandomNumbersIndex == ri0, "b515.edge.TL44.synapse.notV4.noRngByAtomLane", "rng " + ri0 + "→" + ctx.RandomNumbersIndex);
        // 旧正文链 RepeatTacticOnAdjacent 接管：chosen 与相邻友军都吃到「护甲+2、生命+1」；原子引擎零行日志、零计数。
        R.Ok(chosen.Armor == cArm + 2 && chosen.Health == cHp + 1 && chosen.MaxHealth == cMhp + 1 && chosen.Attack == cA && chosen.RangedAttack == cR, "b515.edge.TL44.synapse.legacyAppliedToChosen", Stat(chosen));
        R.Ok(adj.Armor == aArm + 2 && adj.Health == aHp + 1 && adj.MaxHealth == aMhp + 1 && adj.Attack == aA && adj.RangedAttack == aR, "b515.edge.TL44.synapse.legacyRepeatedOnAdjacent", Stat(adj));
        int iSyn = LogIdx(ctx, ev0, "突触（Synapse）：B515_TL44_SYN 被友方战术选中"); int iAdj = LogIdx(ctx, ev0, "（突触：效果也在相邻的 B515_TL44_SYN_ADJ 上跑了一遍）");
        R.Ok(iSyn >= 0 && iAdj > iSyn && ctx.Events[iSyn].IndexOf("对相邻单位重复效果", StringComparison.Ordinal) >= 0, "b515.edge.TL44.synapse.legacySynapseLogOrder", "iSyn=" + iSyn + " iAdj=" + iAdj + " " + Tail(ctx, ev0));
        R.Ok(AtomLogCount(ctx, ev0) == 0 && LogIdx(ctx, ev0, "原子引擎[") < 0, "b515.edge.TL44.synapse.zeroAtomLogLines", "atoms=" + AtomLogCount(ctx, ev0) + " " + Tail(ctx, ev0));
    }

    static void EdgeTl44ChosenNull(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 14);
        var other = PlaceReady(ctx, 0, 6, FakeUnit("B515_TL44_NULL_OTHER", 3, 5, 2, KwInfantry));
        if (other == null) { R.Ok(false, "b515.edge.TL44.chosenNull.setup", "null"); return; }
        string sOther = Stat(other), sHero = Stat(ctx.Players[0].Warlord); int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count;
        int fired; bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "TL44"), null, out fired);
        R.Ok(claimed && fired == 0 && Stat(other) == sOther && Stat(ctx.Players[0].Warlord) == sHero, "b515.edge.TL44.chosenNull.claimed.noTargetsChanged", "claimed=" + claimed + " fired=" + fired + " other=" + Stat(other));
        R.Ok(Exec == 1 && Steps == 2 && Buffed == 0 && Declined == 1 && Applied == 0 && Stunned == 0 && Drift == 0, "b515.edge.TL44.chosenNull.counters.exec1.steps2.buffed0.declined1", Counters());
        R.Ok(ctx.RandomNumbersIndex == ri0, "b515.edge.TL44.chosenNull.noRngConsumed", "rng " + ri0 + "→" + ctx.RandomNumbersIndex);
        int i0 = LogIdx(ctx, ev0, "原子引擎[AddStats]·TL44·step0：组合步骤 0/2"); int i1 = LogIdx(ctx, ev0, "原子引擎[AddStats]·TL44·step1：组合步骤 1/2"); int iS = LogIdx(ctx, ev0, "原子引擎[AddStats+AddStats]·TL44·tactic");
        string L0 = i0 >= 0 ? ctx.Events[i0] : ""; string L1 = i1 >= 0 ? ctx.Events[i1] : ""; string LS = iS >= 0 ? ctx.Events[iS] : "";
        R.Ok(i0 >= 0 && i1 > i0 && iS > i1 && AtomLogCount(ctx, ev0) == 3 && LogIdx(ctx, ev0, "目标解算判不了") < 0, "b515.edge.TL44.chosenNull.logs.legalEmpty.notGap", "i0=" + i0 + " i1=" + i1 + " iS=" + iS + " atoms=" + AtomLogCount(ctx, ev0) + " " + Tail(ctx, ev0));
        R.Ok(L0.IndexOf(ShT30, StringComparison.Ordinal) >= 0 && L0.IndexOf("生效 0/0 个目标（目标表为空）", StringComparison.Ordinal) >= 0 && L0.EndsWith("计数[executions=1,applied=0,stunned=0,buffed=0,steps=1,declined=0]", StringComparison.Ordinal), "b515.edge.TL44.chosenNull.log.step0.emptyList", L0);
        R.Ok(L1.IndexOf(ShT30, StringComparison.Ordinal) >= 0 && L1.IndexOf("生效 0/0 个目标（目标表为空）", StringComparison.Ordinal) >= 0 && L1.EndsWith("计数[executions=1,applied=0,stunned=0,buffed=0,steps=2,declined=0]", StringComparison.Ordinal), "b515.edge.TL44.chosenNull.log.step1.emptyList", L1);
        R.Ok(LS.IndexOf("buffHits=0", StringComparison.Ordinal) >= 0 && LS.EndsWith("计数[executions=1,applied=0,stunned=0,buffed=0,steps=2,declined=1]", StringComparison.Ordinal), "b515.edge.TL44.chosenNull.log.summary", LS);
    }

    // ==================================================================================================
    //  EDGE — GOF98 (ta90 friendly non-remnant Beast)
    // ==================================================================================================
    static void EdgeGof98NonBeastChosen(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 21);
        var chosen = PlaceReady(ctx, 0, 0, FakeUnit("B515_G_E_NONBEAST", 2, 3, 1, KwInfantry));
        var otherBeast = PlaceReady(ctx, 0, 6, FakeUnit("B515_G_E_OTHERBEAST", 4, 6, 0, KwBeast));
        if (chosen == null || otherBeast == null) { R.Ok(false, "b515.edge.GOF98.nonBeast.setup", "null"); return; }
        int atk0 = chosen.Attack, hp0 = chosen.Health, mhp0 = chosen.MaxHealth; string sBeast = Stat(otherBeast); int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count;
        int fired; bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "GOF98"), chosen, out fired);
        R.Ok(claimed && fired == 1 && chosen.Health == hp0 + 2 && chosen.MaxHealth == mhp0 + 2 && chosen.Attack == atk0 && chosen.RangedAttack == 1 && chosen.Armor == 0, "b515.edge.GOF98.nonBeast.row0Health+2.row1NoMelee", "claimed=" + claimed + " fired=" + fired + " " + Stat(chosen));
        R.Ok(Stat(otherBeast) == sBeast, "b515.edge.GOF98.nonBeast.otherBeastUntouched", Stat(otherBeast));
        R.Ok(Exec == 1 && Steps == 2 && Buffed == 1 && Declined == 0 && Applied == 0 && Stunned == 0 && Drift == 0, "b515.edge.GOF98.nonBeast.counters.exec1.steps2.buffed1", Counters());
        R.Ok(ctx.RandomNumbersIndex == ri0, "b515.edge.GOF98.nonBeast.noRngConsumed", "rng " + ri0 + "→" + ctx.RandomNumbersIndex);
        int i0 = LogIdx(ctx, ev0, "原子引擎[AddStats]·GOF98·step0：组合步骤 0/2"); int i1 = LogIdx(ctx, ev0, "原子引擎[AddStats]·GOF98·step1：组合步骤 1/2"); int iS = LogIdx(ctx, ev0, "原子引擎[AddStats+AddStats]·GOF98·tactic");
        string L1 = i1 >= 0 ? ctx.Events[i1] : ""; string LS = iS >= 0 ? ctx.Events[iS] : "";
        R.Ok(i0 >= 0 && i1 > i0 && iS > i1 && ctx.Events[i0].IndexOf("health+2", StringComparison.Ordinal) >= 0 && ctx.Events[i0].IndexOf("生效 1/1 个目标", StringComparison.Ordinal) >= 0, "b515.edge.GOF98.nonBeast.step0Applied", i0 >= 0 ? ctx.Events[i0] : Tail(ctx, ev0));
        R.Ok(L1.IndexOf(ShT90, StringComparison.Ordinal) >= 0 && L1.IndexOf("生效 0/0 个目标（目标表为空）", StringComparison.Ordinal) >= 0 && L1.IndexOf("B515_G_E_", StringComparison.Ordinal) < 0 && L1.EndsWith("计数[executions=1,applied=0,stunned=0,buffed=1,steps=2,declined=0]", StringComparison.Ordinal), "b515.edge.GOF98.nonBeast.step1ZeroTargets", L1);
        R.Ok(LS.IndexOf("buffHits=1", StringComparison.Ordinal) >= 0 && LS.EndsWith("计数[executions=1,applied=0,stunned=0,buffed=1,steps=2,declined=0]", StringComparison.Ordinal), "b515.edge.GOF98.nonBeast.summary", LS);
    }

    static void EdgeGof98EnemyBeastChosen(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 22);
        var friendlyBeast = PlaceReady(ctx, 0, 0, FakeUnit("B515_G_E_FRIENDLYBEAST", 3, 4, 0, KwBeast));
        var enemyBeast = PlaceReady(ctx, 1, 2, FakeUnit("B515_G_E_ENEMYBEAST", 3, 4, 0, KwBeast));
        if (friendlyBeast == null || enemyBeast == null) { R.Ok(false, "b515.edge.GOF98.enemyBeast.setup", "null"); return; }
        int hp0 = enemyBeast.Health, mhp0 = enemyBeast.MaxHealth, atk0 = enemyBeast.Attack; string sFriend = Stat(friendlyBeast); int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count;
        int fired; bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "GOF98"), enemyBeast, out fired);
        R.Ok(claimed && fired == 1 && enemyBeast.Health == hp0 + 2 && enemyBeast.MaxHealth == mhp0 + 2 && enemyBeast.Attack == atk0, "b515.edge.GOF98.enemyBeast.ta30AppliesTa90Rejects", "claimed=" + claimed + " fired=" + fired + " " + Stat(enemyBeast));
        R.Ok(Stat(friendlyBeast) == sFriend, "b515.edge.GOF98.enemyBeast.friendlyBeastNotTouched", Stat(friendlyBeast));
        R.Ok(Exec == 1 && Steps == 2 && Buffed == 1 && Declined == 0 && Applied == 0 && Stunned == 0 && Drift == 0, "b515.edge.GOF98.enemyBeast.counters.exec1.steps2.buffed1", Counters());
        R.Ok(ctx.RandomNumbersIndex == ri0, "b515.edge.GOF98.enemyBeast.noRngConsumed", "rng " + ri0 + "→" + ctx.RandomNumbersIndex);
        int i1 = LogIdx(ctx, ev0, "原子引擎[AddStats]·GOF98·step1：组合步骤 1/2");
        string L1 = i1 >= 0 ? ctx.Events[i1] : "";
        R.Ok(i1 >= 0 && L1.IndexOf(ShT90, StringComparison.Ordinal) >= 0 && L1.IndexOf("生效 0/0 个目标（目标表为空）", StringComparison.Ordinal) >= 0 && L1.IndexOf("B515_G_E_FRIENDLYBEAST", StringComparison.Ordinal) < 0 && L1.IndexOf("B515_G_E_ENEMYBEAST", StringComparison.Ordinal) < 0, "b515.edge.GOF98.enemyBeast.step1ZeroTargets.enemyExcluded", i1 >= 0 ? L1 : Tail(ctx, ev0));
    }

    static void EdgeGof98WarlordChosen(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 23);
        var hero0 = ctx.Players[0].Warlord;
        var ally = PlaceReady(ctx, 0, 5, FakeUnit("B515_G_E_ALLY", 2, 4, 1, KwBeast));
        if (hero0 == null || ally == null) { R.Ok(false, "b515.edge.GOF98.warlordChosen.setup", "null"); return; }
        int hp0 = hero0.Health, mhp0 = hero0.MaxHealth, atk0 = hero0.Attack, rng0 = hero0.RangedAttack; string sAlly = Stat(ally); int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count;
        int fired; bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "GOF98"), hero0, out fired);
        R.Ok(claimed && fired == 1 && hero0.Health == hp0 + 2 && hero0.MaxHealth == mhp0 + 2 && hero0.Attack == atk0 && hero0.RangedAttack == rng0, "b515.edge.GOF98.warlordChosen.ta30Health+2.noMelee", "claimed=" + claimed + " fired=" + fired + " hero hp " + hp0 + "/" + mhp0 + "→" + hero0.Health + "/" + hero0.MaxHealth + " " + Stat(hero0));
        R.Ok(Stat(ally) == sAlly, "b515.edge.GOF98.warlordChosen.friendlyBeastUntouched", Stat(ally));
        R.Ok(Exec == 1 && Steps == 2 && Buffed == 1 && Declined == 0 && Applied == 0 && Stunned == 0 && Drift == 0, "b515.edge.GOF98.warlordChosen.counters.exec1.steps2.buffed1", Counters());
        R.Ok(ctx.RandomNumbersIndex == ri0, "b515.edge.GOF98.warlordChosen.noRngConsumed", "rng " + ri0 + "→" + ctx.RandomNumbersIndex);
        int i1 = LogIdx(ctx, ev0, "原子引擎[AddStats]·GOF98·step1：组合步骤 1/2");
        string L1 = i1 >= 0 ? ctx.Events[i1] : "";
        R.Ok(i1 >= 0 && L1.IndexOf(ShT90, StringComparison.Ordinal) >= 0 && L1.IndexOf("生效 0/0 个目标（目标表为空）", StringComparison.Ordinal) >= 0 && L1.IndexOf("B515_HERO0", StringComparison.Ordinal) < 0 && L1.IndexOf("B515_G_E_ALLY", StringComparison.Ordinal) < 0, "b515.edge.GOF98.warlordChosen.step1ZeroTargets.heroExcluded", i1 >= 0 ? L1 : Tail(ctx, ev0));
    }

    static void EdgeGof98RemnantBeastChosen(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 24);
        var rem = PlaceReady(ctx, 0, 0, FakeUnit("B515_G_E_REMNANT_BEAST", 3, 4, 0, KwBeast));
        if (rem == null) { R.Ok(false, "b515.edge.GOF98.remnantBeast.setup", "null"); return; }
        rem.IsRemnant = true;
        int hp0 = rem.Health, mhp0 = rem.MaxHealth, atk0 = rem.Attack; int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count;
        int fired; bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "GOF98"), rem, out fired);
        R.Ok(claimed && fired == 1 && rem.Health == hp0 + 2 && rem.MaxHealth == mhp0 + 2 && rem.Attack == atk0, "b515.edge.GOF98.remnantBeast.ta30Health+2.ta90Rejected", "claimed=" + claimed + " fired=" + fired + " " + Stat(rem));
        R.Ok(Exec == 1 && Steps == 2 && Buffed == 1 && Declined == 0 && Applied == 0 && Stunned == 0 && Drift == 0, "b515.edge.GOF98.remnantBeast.counters.exec1.steps2.buffed1", Counters());
        R.Ok(ctx.RandomNumbersIndex == ri0, "b515.edge.GOF98.remnantBeast.noRngConsumed", "rng " + ri0 + "→" + ctx.RandomNumbersIndex);
        int i0 = LogIdx(ctx, ev0, "原子引擎[AddStats]·GOF98·step0：组合步骤 0/2"); int i1 = LogIdx(ctx, ev0, "原子引擎[AddStats]·GOF98·step1：组合步骤 1/2");
        string L0 = i0 >= 0 ? ctx.Events[i0] : ""; string L1 = i1 >= 0 ? ctx.Events[i1] : "";
        R.Ok(i0 >= 0 && L0.IndexOf("health+2", StringComparison.Ordinal) >= 0 && L0.IndexOf("生效 1/1 个目标", StringComparison.Ordinal) >= 0 && L0.IndexOf("#0 B515_G_E_REMNANT_BEAST(slot=0,残骸)", StringComparison.Ordinal) >= 0 && L0.IndexOf("✓", StringComparison.Ordinal) >= 0, "b515.edge.GOF98.remnantBeast.step0HealthRowAppliesToRemnant", i0 >= 0 ? L0 : Tail(ctx, ev0));
        R.Ok(i1 > i0 && L1.IndexOf(ShT90, StringComparison.Ordinal) >= 0 && L1.IndexOf("生效 0/0 个目标（目标表为空）", StringComparison.Ordinal) >= 0 && L1.IndexOf("B515_G_E_REMNANT_BEAST", StringComparison.Ordinal) < 0, "b515.edge.GOF98.remnantBeast.step1ZeroTargets.includeRemnants0", i1 >= 0 ? L1 : Tail(ctx, ev0));
    }

    static void EdgeGof98ChosenNull(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 25);
        var ally = PlaceReady(ctx, 0, 6, FakeUnit("B515_G_NULL_ALLY", 2, 3, 1, KwBeast));
        var bystander = PlaceReady(ctx, 0, 5, FakeUnit("B515_G_NULL_BYSTANDER", 2, 3, 1, KwBeast));
        if (ally == null || bystander == null) { R.Ok(false, "b515.edge.GOF98.chosenNull.setup", "null"); return; }
        string sA = Stat(ally), sB = Stat(bystander); int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count;
        int fired; bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "GOF98"), null, out fired);
        R.Ok(claimed && fired == 0 && Stat(ally) == sA && Stat(bystander) == sB, "b515.edge.GOF98.chosenNull.claimed.noBeastTouched", "claimed=" + claimed + " fired=" + fired + " " + Stat(ally) + " | " + Stat(bystander));
        R.Ok(Exec == 1 && Steps == 2 && Buffed == 0 && Declined == 1 && Applied == 0 && Stunned == 0 && Drift == 0, "b515.edge.GOF98.chosenNull.counters.exec1.steps2.buffed0.declined1", Counters());
        R.Ok(ctx.RandomNumbersIndex == ri0, "b515.edge.GOF98.chosenNull.noRngConsumed", "rng " + ri0 + "→" + ctx.RandomNumbersIndex);
        int i0 = LogIdx(ctx, ev0, "原子引擎[AddStats]·GOF98·step0：组合步骤 0/2"); int i1 = LogIdx(ctx, ev0, "原子引擎[AddStats]·GOF98·step1：组合步骤 1/2"); int iS = LogIdx(ctx, ev0, "原子引擎[AddStats+AddStats]·GOF98·tactic");
        string L0 = i0 >= 0 ? ctx.Events[i0] : ""; string L1 = i1 >= 0 ? ctx.Events[i1] : ""; string LS = iS >= 0 ? ctx.Events[iS] : "";
        R.Ok(i0 >= 0 && i1 > i0 && iS > i1 && AtomLogCount(ctx, ev0) == 3 && LogIdx(ctx, ev0, "目标解算判不了") < 0, "b515.edge.GOF98.chosenNull.logs.legalEmpty.notGap", "i0=" + i0 + " i1=" + i1 + " iS=" + iS + " atoms=" + AtomLogCount(ctx, ev0) + " " + Tail(ctx, ev0));
        R.Ok(L0.IndexOf(ShT30, StringComparison.Ordinal) >= 0 && L0.IndexOf("生效 0/0 个目标（目标表为空）", StringComparison.Ordinal) >= 0, "b515.edge.GOF98.chosenNull.log.step0.emptyList", L0);
        R.Ok(L1.IndexOf(ShT90, StringComparison.Ordinal) >= 0 && L1.IndexOf("生效 0/0 个目标（目标表为空）", StringComparison.Ordinal) >= 0 && L1.IndexOf("B515_G_NULL", StringComparison.Ordinal) < 0 && L1.EndsWith("计数[executions=1,applied=0,stunned=0,buffed=0,steps=2,declined=0]", StringComparison.Ordinal), "b515.edge.GOF98.chosenNull.log.step1.emptyList.noOtherBeast", L1);
        R.Ok(LS.IndexOf("buffHits=0", StringComparison.Ordinal) >= 0 && LS.EndsWith("计数[executions=1,applied=0,stunned=0,buffed=0,steps=2,declined=1]", StringComparison.Ordinal), "b515.edge.GOF98.chosenNull.log.summary", LS);
    }

    // ==================================================================================================
    //  EDGE — AM74 (ta110 adjacent friendly non-remnant minions)
    // ==================================================================================================
    static void EdgeAm74OuterRemnantExcluded(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 31);
        // chosen slot6：相邻原序 = slot7(外侧) 与 slot5(内侧)。slot7 是友方残骸 ⇒ includeRemnants=0 剔除，只有 slot5 得 +2。
        var adjInner = PlaceReady(ctx, 0, 5, FakeUnit("B515_E_AM74_INNER_OK", 3, 5, 1, KwInfantry));
        var chosen = PlaceReady(ctx, 0, 6, FakeUnit("B515_E_AM74_CHOSEN2", 4, 4, 2, KwInfantry));
        var adjOuterRem = PlaceReady(ctx, 0, 7, FakeUnit("B515_E_AM74_OUTER_REMNANT", 1, 3, 0, KwInfantry));
        var hero0 = ctx.Players[0].Warlord;
        if (adjInner == null || chosen == null || adjOuterRem == null || hero0 == null) { R.Ok(false, "b515.edge.AM74.outerRemnant.setup", "null"); return; }
        adjOuterRem.IsRemnant = true;
        int inR = adjInner.RangedAttack, outR = adjOuterRem.RangedAttack, cR = chosen.RangedAttack; string sHero = Stat(hero0); string sOuter = Stat(adjOuterRem); int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count;
        int code = PlayTacticFromHand(ctx, Get(pool, "AM74"), 6);
        R.Ok(code == RuleCodes.OK && chosen.RangedAttack == cR + 2 && adjInner.RangedAttack == inR + 2 && adjOuterRem.RangedAttack == outR, "b515.edge.AM74.outerRemnant.onlyLiveInnerMinionBuffed", "code=" + code + " chosen=" + Stat(chosen) + " inner=" + Stat(adjInner) + " rem=" + Stat(adjOuterRem));
        R.Ok(Stat(hero0) == sHero && Stat(adjOuterRem) == sOuter && adjInner.RangedAttack == 3 && adjInner.Attack == 3, "b515.edge.AM74.outerRemnant.warlordAndRemnantUntouched", "hero0=" + Stat(hero0) + " rem=" + Stat(adjOuterRem) + " inner=" + Stat(adjInner));
        R.Ok(Exec == 1 && Steps == 2 && Buffed == 2 && Declined == 0 && Applied == 0 && Stunned == 0 && Drift == 0, "b515.edge.AM74.outerRemnant.counters.exec1.steps2.buffed2", Counters());
        R.Ok(ctx.RandomNumbersIndex == ri0, "b515.edge.AM74.outerRemnant.noRngConsumed", "rng " + ri0 + "→" + ctx.RandomNumbersIndex);
        int i1 = LogIdx(ctx, ev0, "原子引擎[AddStats]·AM74·step1：组合步骤 1/2"); int iS = LogIdx(ctx, ev0, "原子引擎[AddStats+AddStats]·AM74·tactic");
        string L1 = i1 >= 0 ? ctx.Events[i1] : ""; string LS = iS >= 0 ? ctx.Events[iS] : "";
        R.Ok(i1 >= 0 && L1.IndexOf(ShT110, StringComparison.Ordinal) >= 0 && L1.IndexOf("生效 1/1 个目标", StringComparison.Ordinal) >= 0
            && L1.IndexOf("#0 B515_E_AM74_INNER_OK(slot=5)", StringComparison.Ordinal) >= 0 && L1.IndexOf("RangedAttack " + inR + "→" + (inR + 2), StringComparison.Ordinal) >= 0
            && L1.IndexOf("B515_E_AM74_OUTER_REMNANT", StringComparison.Ordinal) < 0 && L1.IndexOf("B515_E_AM74_CHOSEN2", StringComparison.Ordinal) < 0 && L1.IndexOf("B515_HERO0", StringComparison.Ordinal) < 0
            && L1.EndsWith("计数[executions=1,applied=0,stunned=0,buffed=2,steps=2,declined=0]", StringComparison.Ordinal), "b515.edge.AM74.outerRemnant.log.step1.onlyInnerListed", L1);
        R.Ok(iS > i1 && LS.IndexOf("buffHits=2", StringComparison.Ordinal) >= 0, "b515.edge.AM74.outerRemnant.summary", iS >= 0 ? LS : Tail(ctx, ev0));
    }

    static void EdgeAm74InnerRemnantExcluded(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 32);
        var adjInnerRem = PlaceReady(ctx, 0, 5, FakeUnit("B515_E_AM74_INNER_REMNANT", 3, 5, 1, KwInfantry));
        var chosen = PlaceReady(ctx, 0, 6, FakeUnit("B515_E_AM74_CHOSEN3", 4, 4, 2, KwInfantry));
        var adjOuter = PlaceReady(ctx, 0, 7, FakeUnit("B515_E_AM74_OUTER_OK", 1, 3, 0, KwInfantry));
        var hero0 = ctx.Players[0].Warlord;
        if (adjInnerRem == null || chosen == null || adjOuter == null || hero0 == null) { R.Ok(false, "b515.edge.AM74.innerRemnant.setup", "null"); return; }
        adjInnerRem.IsRemnant = true;
        int inR = adjInnerRem.RangedAttack, outR = adjOuter.RangedAttack, cR = chosen.RangedAttack; string sHero = Stat(hero0); string sInner = Stat(adjInnerRem); int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count;
        int code = PlayTacticFromHand(ctx, Get(pool, "AM74"), 6);
        R.Ok(code == RuleCodes.OK && chosen.RangedAttack == cR + 2 && adjOuter.RangedAttack == outR + 2 && adjInnerRem.RangedAttack == inR, "b515.edge.AM74.innerRemnant.onlyLiveOuterMinionBuffed", "code=" + code + " chosen=" + Stat(chosen) + " innerRem=" + Stat(adjInnerRem) + " outer=" + Stat(adjOuter));
        R.Ok(Stat(hero0) == sHero && Stat(adjInnerRem) == sInner && adjOuter.RangedAttack == 2 && adjOuter.Attack == 1, "b515.edge.AM74.innerRemnant.warlordAndRemnantUntouched", "hero0=" + Stat(hero0) + " rem=" + Stat(adjInnerRem) + " outer=" + Stat(adjOuter));
        R.Ok(Exec == 1 && Steps == 2 && Buffed == 2 && Declined == 0 && Applied == 0 && Stunned == 0 && Drift == 0, "b515.edge.AM74.innerRemnant.counters.exec1.steps2.buffed2", Counters());
        R.Ok(ctx.RandomNumbersIndex == ri0, "b515.edge.AM74.innerRemnant.noRngConsumed", "rng " + ri0 + "→" + ctx.RandomNumbersIndex);
        int i1 = LogIdx(ctx, ev0, "原子引擎[AddStats]·AM74·step1：组合步骤 1/2"); int iS = LogIdx(ctx, ev0, "原子引擎[AddStats+AddStats]·AM74·tactic");
        string L1 = i1 >= 0 ? ctx.Events[i1] : ""; string LS = iS >= 0 ? ctx.Events[iS] : "";
        R.Ok(i1 >= 0 && L1.IndexOf(ShT110, StringComparison.Ordinal) >= 0 && L1.IndexOf("生效 1/1 个目标", StringComparison.Ordinal) >= 0
            && L1.IndexOf("#0 B515_E_AM74_OUTER_OK(slot=7)", StringComparison.Ordinal) >= 0 && L1.IndexOf("RangedAttack " + outR + "→" + (outR + 2), StringComparison.Ordinal) >= 0
            && L1.IndexOf("B515_E_AM74_INNER_REMNANT", StringComparison.Ordinal) < 0 && L1.IndexOf("B515_E_AM74_CHOSEN3", StringComparison.Ordinal) < 0 && L1.IndexOf("B515_HERO0", StringComparison.Ordinal) < 0
            && L1.EndsWith("计数[executions=1,applied=0,stunned=0,buffed=2,steps=2,declined=0]", StringComparison.Ordinal), "b515.edge.AM74.innerRemnant.log.step1.onlyOuterListed", L1);
        R.Ok(iS > i1 && LS.IndexOf("buffHits=2", StringComparison.Ordinal) >= 0, "b515.edge.AM74.innerRemnant.summary", iS >= 0 ? LS : Tail(ctx, ev0));
    }

    static void EdgeAm74OnlyWarlordAdjacent(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 33);
        // chosen 在 slot5（右翼贴督军内侧第 1 个）：相邻原表 = [外侧 slot6(空) / 内侧督军] → includeHero=0 剔督军后 0 目标。
        var chosen = PlaceReady(ctx, 0, 5, FakeUnit("B515_E_AM74_LONELY", 3, 4, 2, KwInfantry));
        var hero0 = ctx.Players[0].Warlord;
        var farAlly = PlaceReady(ctx, 0, 3, FakeUnit("B515_E_AM74_FAR", 2, 4, 1, KwInfantry));
        if (chosen == null || hero0 == null || farAlly == null) { R.Ok(false, "b515.edge.AM74.onlyWarlord.setup", "null"); return; }
        int r0 = chosen.RangedAttack, hp0 = chosen.Health; string sHero = Stat(hero0), sFar = Stat(farAlly); int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count;
        int code = PlayTacticFromHand(ctx, Get(pool, "AM74"), 5);
        R.Ok(code == RuleCodes.OK && chosen.RangedAttack == r0 + 2 && chosen.Health == hp0 && chosen.Attack == 3, "b515.edge.AM74.onlyWarlord.row0StillApplies", "code=" + code + " " + Stat(chosen));
        R.Ok(Stat(hero0) == sHero && Stat(farAlly) == sFar, "b515.edge.AM74.onlyWarlord.warlordAndFarAllyUntouched", "hero0=" + Stat(hero0) + " far=" + Stat(farAlly));
        R.Ok(Exec == 1 && Steps == 2 && Buffed == 1 && Declined == 0 && Applied == 0 && Stunned == 0 && Drift == 0, "b515.edge.AM74.onlyWarlord.counters.exec1.steps2.buffed1", Counters());
        R.Ok(ctx.RandomNumbersIndex == ri0, "b515.edge.AM74.onlyWarlord.noRngConsumed", "rng " + ri0 + "→" + ctx.RandomNumbersIndex);
        int i1 = LogIdx(ctx, ev0, "原子引擎[AddStats]·AM74·step1：组合步骤 1/2"); int iS = LogIdx(ctx, ev0, "原子引擎[AddStats+AddStats]·AM74·tactic");
        string L1 = i1 >= 0 ? ctx.Events[i1] : ""; string LS = iS >= 0 ? ctx.Events[iS] : "";
        R.Ok(i1 >= 0 && L1.IndexOf(ShT110, StringComparison.Ordinal) >= 0 && L1.IndexOf("生效 0/0 个目标（目标表为空）", StringComparison.Ordinal) >= 0
            && L1.IndexOf("B515_HERO0", StringComparison.Ordinal) < 0 && L1.IndexOf("B515_E_AM74_FAR", StringComparison.Ordinal) < 0 && L1.IndexOf("B515_E_AM74_LONELY", StringComparison.Ordinal) < 0
            && L1.EndsWith("计数[executions=1,applied=0,stunned=0,buffed=1,steps=2,declined=0]", StringComparison.Ordinal), "b515.edge.AM74.onlyWarlord.step1ZeroTargets.warlordExcluded", i1 >= 0 ? L1 : Tail(ctx, ev0));
        R.Ok(iS > i1 && LS.IndexOf("buffHits=1", StringComparison.Ordinal) >= 0 && LogIdx(ctx, ev0, "目标解算判不了") < 0, "b515.edge.AM74.onlyWarlord.summary.legalEmpty", iS >= 0 ? LS : Tail(ctx, ev0));
    }

    static void EdgeAm74AloneOnBoard(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 34);
        var chosen = PlaceReady(ctx, 0, 6, FakeUnit("B515_E_AM74_ALONE", 3, 4, 2, KwInfantry));
        var hero0 = ctx.Players[0].Warlord; var hero1 = ctx.Players[1].Warlord;
        if (chosen == null || hero0 == null || hero1 == null) { R.Ok(false, "b515.edge.AM74.alone.setup", "null"); return; }
        int r0 = chosen.RangedAttack; string sHero0 = Stat(hero0), sHero1 = Stat(hero1); int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count;
        int code = PlayTacticFromHand(ctx, Get(pool, "AM74"), 6);
        R.Ok(code == RuleCodes.OK && chosen.RangedAttack == r0 + 2 && Stat(hero0) == sHero0 && Stat(hero1) == sHero1, "b515.edge.AM74.alone.row0Only.warlordsUntouched", "code=" + code + " " + Stat(chosen));
        R.Ok(Exec == 1 && Steps == 2 && Buffed == 1 && Declined == 0 && Applied == 0 && Stunned == 0 && Drift == 0, "b515.edge.AM74.alone.counters.exec1.steps2.buffed1", Counters());
        R.Ok(ctx.RandomNumbersIndex == ri0, "b515.edge.AM74.alone.noRngConsumed", "rng " + ri0 + "→" + ctx.RandomNumbersIndex);
        int i1 = LogIdx(ctx, ev0, "原子引擎[AddStats]·AM74·step1：组合步骤 1/2"); int iS = LogIdx(ctx, ev0, "原子引擎[AddStats+AddStats]·AM74·tactic");
        string L1 = i1 >= 0 ? ctx.Events[i1] : ""; string LS = iS >= 0 ? ctx.Events[iS] : "";
        R.Ok(i1 >= 0 && L1.IndexOf(ShT110, StringComparison.Ordinal) >= 0 && L1.IndexOf("生效 0/0 个目标（目标表为空）", StringComparison.Ordinal) >= 0
            && L1.IndexOf("B515_", StringComparison.Ordinal) < 0 && L1.EndsWith("计数[executions=1,applied=0,stunned=0,buffed=1,steps=2,declined=0]", StringComparison.Ordinal), "b515.edge.AM74.alone.step1ZeroTargets", i1 >= 0 ? L1 : Tail(ctx, ev0));
        R.Ok(iS > i1 && LS.IndexOf("buffHits=1", StringComparison.Ordinal) >= 0 && LogIdx(ctx, ev0, "目标解算判不了") < 0, "b515.edge.AM74.alone.summary.legalEmpty", iS >= 0 ? LS : Tail(ctx, ev0));
    }

    static void EdgeAm74BothAdjacentRemnants(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 35);
        var innerRem = PlaceReady(ctx, 0, 5, FakeUnit("B515_E_AM74_BOTH_INNER_REM", 3, 4, 2, KwInfantry));
        var chosen = PlaceReady(ctx, 0, 6, FakeUnit("B515_E_AM74_BOTH_CHOSEN", 3, 4, 2, KwInfantry));
        var outerRem = PlaceReady(ctx, 0, 7, FakeUnit("B515_E_AM74_BOTH_OUTER_REM", 1, 3, 0, KwInfantry));
        var hero0 = ctx.Players[0].Warlord;
        if (innerRem == null || chosen == null || outerRem == null || hero0 == null) { R.Ok(false, "b515.edge.AM74.bothRemnants.setup", "null"); return; }
        innerRem.IsRemnant = true; outerRem.IsRemnant = true;
        int inR = innerRem.RangedAttack, outR = outerRem.RangedAttack, cR = chosen.RangedAttack; string sInner = Stat(innerRem), sOuter = Stat(outerRem), sHero = Stat(hero0); int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count;
        int code = PlayTacticFromHand(ctx, Get(pool, "AM74"), 6);
        R.Ok(code == RuleCodes.OK && chosen.RangedAttack == cR + 2 && innerRem.RangedAttack == inR && outerRem.RangedAttack == outR && Stat(innerRem) == sInner && Stat(outerRem) == sOuter && Stat(hero0) == sHero, "b515.edge.AM74.bothRemnants.row0Only.noEligibleNeighbour", "code=" + code + " chosen=" + Stat(chosen) + " innerRem=" + Stat(innerRem) + " outerRem=" + Stat(outerRem));
        R.Ok(Exec == 1 && Steps == 2 && Buffed == 1 && Declined == 0 && Applied == 0 && Stunned == 0 && Drift == 0, "b515.edge.AM74.bothRemnants.counters.exec1.steps2.buffed1", Counters());
        R.Ok(ctx.RandomNumbersIndex == ri0, "b515.edge.AM74.bothRemnants.noRngConsumed", "rng " + ri0 + "→" + ctx.RandomNumbersIndex);
        int i1 = LogIdx(ctx, ev0, "原子引擎[AddStats]·AM74·step1：组合步骤 1/2"); int iS = LogIdx(ctx, ev0, "原子引擎[AddStats+AddStats]·AM74·tactic");
        string L1 = i1 >= 0 ? ctx.Events[i1] : ""; string LS = iS >= 0 ? ctx.Events[iS] : "";
        R.Ok(i1 >= 0 && L1.IndexOf(ShT110, StringComparison.Ordinal) >= 0 && L1.IndexOf("生效 0/0 个目标（目标表为空）", StringComparison.Ordinal) >= 0 && L1.IndexOf("B515_E_AM74_BOTH", StringComparison.Ordinal) < 0 && L1.IndexOf("B515_HERO0", StringComparison.Ordinal) < 0, "b515.edge.AM74.bothRemnants.step1ZeroTargets", i1 >= 0 ? L1 : Tail(ctx, ev0));
        R.Ok(iS > i1 && LS.IndexOf("buffHits=1", StringComparison.Ordinal) >= 0 && LogIdx(ctx, ev0, "目标解算判不了") < 0, "b515.edge.AM74.bothRemnants.summary.legalEmpty", iS >= 0 ? LS : Tail(ctx, ev0));
    }

    static void EdgeAm74ChosenNull(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 36);
        var inner = PlaceReady(ctx, 0, 5, FakeUnit("B515_E_AM74_NULL_INNER", 2, 4, 1, KwInfantry));
        var outer = PlaceReady(ctx, 0, 7, FakeUnit("B515_E_AM74_NULL_OUTER", 2, 4, 1, KwInfantry));
        if (inner == null || outer == null) { R.Ok(false, "b515.edge.AM74.chosenNull.setup", "null"); return; }
        string sIn = Stat(inner), sOut = Stat(outer), sHero = Stat(ctx.Players[0].Warlord); int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count;
        int fired; bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "AM74"), null, out fired);
        R.Ok(claimed && fired == 0 && Stat(inner) == sIn && Stat(outer) == sOut && Stat(ctx.Players[0].Warlord) == sHero, "b515.edge.AM74.chosenNull.claimed.noUnitTouched", "claimed=" + claimed + " fired=" + fired + " " + Stat(inner) + " | " + Stat(outer));
        R.Ok(Exec == 1 && Steps == 2 && Buffed == 0 && Declined == 1 && Applied == 0 && Stunned == 0 && Drift == 0, "b515.edge.AM74.chosenNull.counters.exec1.steps2.buffed0.declined1", Counters());
        R.Ok(ctx.RandomNumbersIndex == ri0, "b515.edge.AM74.chosenNull.noRngConsumed", "rng " + ri0 + "→" + ctx.RandomNumbersIndex);
        int i0 = LogIdx(ctx, ev0, "原子引擎[AddStats]·AM74·step0：组合步骤 0/2"); int i1 = LogIdx(ctx, ev0, "原子引擎[AddStats]·AM74·step1：组合步骤 1/2"); int iS = LogIdx(ctx, ev0, "原子引擎[AddStats+AddStats]·AM74·tactic");
        string L0 = i0 >= 0 ? ctx.Events[i0] : ""; string L1 = i1 >= 0 ? ctx.Events[i1] : ""; string LS = iS >= 0 ? ctx.Events[iS] : "";
        R.Ok(i0 >= 0 && i1 > i0 && iS > i1 && AtomLogCount(ctx, ev0) == 3 && LogIdx(ctx, ev0, "目标解算判不了") < 0, "b515.edge.AM74.chosenNull.logs.legalEmpty.notGap", "i0=" + i0 + " i1=" + i1 + " iS=" + iS + " atoms=" + AtomLogCount(ctx, ev0) + " " + Tail(ctx, ev0));
        R.Ok(L0.IndexOf(ShT30, StringComparison.Ordinal) >= 0 && L0.IndexOf("ranged+2", StringComparison.Ordinal) >= 0 && L0.IndexOf("生效 0/0 个目标（目标表为空）", StringComparison.Ordinal) >= 0 && L0.EndsWith("计数[executions=1,applied=0,stunned=0,buffed=0,steps=1,declined=0]", StringComparison.Ordinal), "b515.edge.AM74.chosenNull.log.step0.emptyList", L0);
        R.Ok(L1.IndexOf(ShT110, StringComparison.Ordinal) >= 0 && L1.IndexOf("ranged+2", StringComparison.Ordinal) >= 0 && L1.IndexOf("生效 0/0 个目标（目标表为空）", StringComparison.Ordinal) >= 0 && L1.IndexOf("B515_", StringComparison.Ordinal) < 0 && L1.EndsWith("计数[executions=1,applied=0,stunned=0,buffed=0,steps=2,declined=0]", StringComparison.Ordinal), "b515.edge.AM74.chosenNull.log.step1.emptyList.adjacentNotConsulted", L1);
        R.Ok(LS.IndexOf("buffHits=0", StringComparison.Ordinal) >= 0 && LS.EndsWith("计数[executions=1,applied=0,stunned=0,buffed=0,steps=2,declined=1]", StringComparison.Ordinal), "b515.edge.AM74.chosenNull.log.summary", LS);
    }

    // ==================================================================================================
    //  NEG / 防御
    // ==================================================================================================
    /// <summary>ta90 Indeterminate（三值 null）：GOF98 chosen 不在任何棋盘 ⇒ 契约 Indeterminate ⇒ 适配器 null ⇒ 执行体整卡 false、零计数、零半施加；gap 逐字同旧。</summary>
    static void NegGof98UnplacedIndeterminate(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 41);
        var unplaced = new UnitState(ctx.NewInstance(FakeUnit("B515_GAP_UNPLACED_BEAST", 3, 4, 0, KwBeast)), false) { Exhausted = false };
        unplaced.SetOwnerSeat(0);
        var bystander = PlaceReady(ctx, 0, 6, FakeUnit("B515_GAP_BYSTANDER", 2, 3, 1, KwBeast));
        if (bystander == null) { R.Ok(false, "b515.neg.GOF98.unplaced.setup", "null"); return; }
        string sU = Stat(unplaced), sB = Stat(bystander), sH = Stat(ctx.Players[0].Warlord); int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count;
        int fired; bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "GOF98"), unplaced, out fired);
        R.Ok(!claimed && fired == 0 && Stat(unplaced) == sU && Stat(bystander) == sB && Stat(ctx.Players[0].Warlord) == sH, "b515.neg.GOF98.unplaced.wholeCardFalse.zeroHalfApply", "claimed=" + claimed + " fired=" + fired + " unplaced=" + Stat(unplaced) + " bystander=" + Stat(bystander) + " " + Counters());
        R.Ok(ZeroCounts(), "b515.neg.GOF98.unplaced.zeroCounts.noExecNoStepsNoBuffedNoDeclined", Counters());
        R.Ok(ctx.RandomNumbersIndex == ri0, "b515.neg.GOF98.unplaced.noRngConsumed", "rng " + ri0 + "→" + ctx.RandomNumbersIndex);
        string want = "原子引擎[AddStats]·GOF98·step1：目标解算判不了（" + GapUnplaced + "）⇒ 整卡不认领、回落旧路（⛔ 不半执行）";
        int iGap = LogIdx(ctx, ev0, "原子引擎[AddStats]·GOF98·step1：目标解算判不了");
        string got = iGap >= 0 ? ctx.Events[iGap] : "";
        R.Ok(iGap >= 0 && got == want, "b515.neg.GOF98.unplaced.gapLog.verbatimSameAsOld.ta90DetailPassThrough", "got=[" + got + "] want=[" + want + "]");
        R.Ok(AtomLogCount(ctx, ev0) == 1 && LogIdx(ctx, ev0, "原子引擎[AddStats]·GOF98·step0") < 0 && LogIdx(ctx, ev0, "组合步骤") < 0 && LogIdx(ctx, ev0, "tactic：按 truth logic") < 0, "b515.neg.GOF98.unplaced.noRow0Log.noSummary.onlyGapLine", "atoms=" + AtomLogCount(ctx, ev0) + " " + Tail(ctx, ev0));
        R.Ok(got.IndexOf("criteria_indeterminate", StringComparison.Ordinal) < 0 && got.IndexOf("resolver status=", StringComparison.Ordinal) < 0, "b515.neg.GOF98.unplaced.logShowsOriginalGapNotStatusCode", got);
    }

    /// <summary>ta110 Indeterminate（合成夹具，非卡池可达）：相邻外侧友军单位挂了本版未建模的卡种 ⇒ Matches 三值 null ⇒ 契约 Indeterminate ⇒ 同旧整卡回落；验证 ta110 分支 Detail 透传与非空 gap 文案。</summary>
    static void NegAm74UnknownKindIndeterminate(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 42);
        var weird = new CardDef("B515_AM_UNKNOWN_KIND", "B515_AM_UNKNOWN_KIND", "relic", "", "common", "Test", 1, 2, 4, 1, null);
        var outerUnknown = PlaceReady(ctx, 0, 7, weird);
        var inner = PlaceReady(ctx, 0, 5, FakeUnit("B515_AM_MIXED_INNER", 3, 5, 1, KwInfantry));
        var chosen = PlaceReady(ctx, 0, 6, FakeUnit("B515_AM_MIXED_CHOSEN", 4, 4, 2, KwInfantry));
        var hero0 = ctx.Players[0].Warlord;
        if (outerUnknown == null || inner == null || chosen == null || hero0 == null) { R.Ok(false, "b515.neg.AM74.unknownKind.setup", "null"); return; }
        string sOuter = Stat(outerUnknown), sInner = Stat(inner), sChosen = Stat(chosen), sHero = Stat(hero0); int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count;
        int fired; bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "AM74"), chosen, out fired);
        R.Ok(!claimed && fired == 0 && Stat(outerUnknown) == sOuter && Stat(inner) == sInner && Stat(chosen) == sChosen && Stat(hero0) == sHero, "b515.neg.AM74.unknownKindAdjacent.wholeCardFalse.zeroHalfApply.row0Discarded", "claimed=" + claimed + " fired=" + fired + " chosen=" + Stat(chosen) + " inner=" + Stat(inner) + " outer=" + Stat(outerUnknown) + " " + Counters());
        R.Ok(ZeroCounts(), "b515.neg.AM74.unknownKindAdjacent.zeroCounts.noExecNoStepsNoBuffedNoDeclined", Counters());
        R.Ok(ctx.RandomNumbersIndex == ri0, "b515.neg.AM74.unknownKindAdjacent.noRngConsumed", "rng " + ri0 + "→" + ctx.RandomNumbersIndex);
        string want = "原子引擎[AddStats]·AM74·step1：目标解算判不了（" + GapUnknownKind + "）⇒ 整卡不认领、回落旧路（⛔ 不半执行）";
        int iGap = LogIdx(ctx, ev0, "原子引擎[AddStats]·AM74·step1：目标解算判不了");
        string got = iGap >= 0 ? ctx.Events[iGap] : "";
        R.Ok(iGap >= 0 && got == want, "b515.neg.AM74.unknownKindAdjacent.gapLog.verbatimSameAsOld.ta110DetailPassThrough", "got=[" + got + "] want=[" + want + "]");
        R.Ok(AtomLogCount(ctx, ev0) == 1 && LogIdx(ctx, ev0, "原子引擎[AddStats]·AM74·step0") < 0 && LogIdx(ctx, ev0, "组合步骤") < 0 && LogIdx(ctx, ev0, "tactic：按 truth logic") < 0, "b515.neg.AM74.unknownKindAdjacent.noRow0Log.noSummary.onlyGapLine", "atoms=" + AtomLogCount(ctx, ev0) + " " + Tail(ctx, ev0));
    }

    /// <summary>会话510 原版对齐（resolver 去掉 ta110 的 !Chosen.IsAlive 前置）：AM74 ta110 已死锚点仍在棋盘列表 ⇒ 照原版取相邻两友军，row1 实加 ranged+2：fired=2/buffed=2/declined=0、exec1 steps2；
    /// 顺序先外后内（ADJ_OUTER slot7 0→2，ADJ_INNER slot5 1→3），dead/far/hero/enemy 不变。直调执行入口属 test-only（自然 PlayCard 仍由 DefenseNaturalDeadTargetRejected 证明 ErrNoTargetAvailable）。</summary>
    static void Am74DeadAnchorOriginalParity(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 43);
        var farAlly = PlaceReady(ctx, 0, 0, FakeUnit("B515_AM_DEAD_FAR", 2, 4, 1, KwInfantry));
        var adjInner = PlaceReady(ctx, 0, 5, FakeUnit("B515_AM_DEAD_ADJ_INNER", 3, 5, 1, KwInfantry));
        var dead = PlaceReady(ctx, 0, 6, FakeUnit("B515_AM_DEAD_CHOSEN", 4, 4, 2, KwInfantry));
        var adjOuter = PlaceReady(ctx, 0, 7, FakeUnit("B515_AM_DEAD_ADJ_OUTER", 1, 3, 0, KwInfantry));
        var hero0 = ctx.Players[0].Warlord; var hero1 = ctx.Players[1].Warlord;
        var enemy = PlaceReady(ctx, 1, 0, FakeUnit("B515_AM_DEAD_ENEMY", 2, 4, 1, KwInfantry));
        if (farAlly == null || adjInner == null || dead == null || adjOuter == null || hero0 == null || hero1 == null || enemy == null) { R.Ok(false, "b515.neg.AM74.deadAnchor.setup", "null"); return; }
        dead.Health = 0;
        if (dead.IsAlive) { R.Ok(false, "b515.neg.AM74.deadAnchor.fixture.deadNotAlive", "Health=0 but IsAlive still true"); return; }
        string sDead = Stat(dead), sIn = Stat(adjInner), sOut = Stat(adjOuter), sFar = Stat(farAlly), sH0 = Stat(hero0), sH1 = Stat(hero1), sEnemy = Stat(enemy);
        int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count;
        int fired; bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "AM74"), dead, out fired);
        R.Ok(claimed && fired == 2, "b515.originalParity.AM74.deadAnchor.claimed.fired2", "claimed=" + claimed + " fired=" + fired + " " + Counters());
        // 原版结果：dead 锚点本身不变（仍死、攻/远/甲/血原样）；两相邻友军仅远程各 +2（inner 1→3、outer 0→2），攻击/护甲/生命不变；far/hero0/hero1/enemy 逐字不变。
        R.Ok(Stat(dead) == sDead && adjInner.Attack == 3 && adjInner.RangedAttack == 3 && adjInner.Armor == 0 && adjInner.Health == 5 && adjInner.MaxHealth == 5 && adjOuter.Attack == 1 && adjOuter.RangedAttack == 2 && adjOuter.Armor == 0 && adjOuter.Health == 3 && adjOuter.MaxHealth == 3 && Stat(farAlly) == sFar && Stat(hero0) == sH0 && Stat(hero1) == sH1 && Stat(enemy) == sEnemy,
            "b515.originalParity.AM74.deadAnchor.deadUnchanged.twoNeighboursGetRangedPlus2.farHeroesEnemyUntouched", "dead=" + Stat(dead) + " inner=" + Stat(adjInner) + " outer=" + Stat(adjOuter) + " far=" + Stat(farAlly));
        R.Ok(adjInner.RangedAttack == 3 && adjOuter.RangedAttack == 2 && dead.RangedAttack == 2 && dead.Health == 0, "b515.originalParity.AM74.deadAnchor.explicit.neighbourRangedPlus2.deadRangedUntouched", "inner.rng=" + adjInner.RangedAttack + " outer.rng=" + adjOuter.RangedAttack + " dead.rng=" + dead.RangedAttack + " dead.hp=" + dead.Health);
        R.Ok(Exec == 1 && Steps == 2 && Buffed == 2 && Declined == 0 && Applied == 0 && Stunned == 0 && Drift == 0, "b515.originalParity.AM74.deadAnchor.counters.exec1.steps2.buffed2.declined0", Counters());
        R.Ok(ctx.RandomNumbersIndex == ri0, "b515.neg.AM74.deadAnchor.noRngConsumed", "rng " + ri0 + "→" + ctx.RandomNumbersIndex);
        int i0 = LogIdx(ctx, ev0, "原子引擎[AddStats]·AM74·step0：组合步骤 0/2"); int i1 = LogIdx(ctx, ev0, "原子引擎[AddStats]·AM74·step1：组合步骤 1/2"); int iS = LogIdx(ctx, ev0, "原子引擎[AddStats+AddStats]·AM74·tactic");
        string L0 = i0 >= 0 ? ctx.Events[i0] : ""; string L1 = i1 >= 0 ? ctx.Events[i1] : ""; string LS = iS >= 0 ? ctx.Events[iS] : "";
        R.Ok(i0 >= 0 && i1 > i0 && iS > i1 && AtomLogCount(ctx, ev0) == 3 && LogIdx(ctx, ev0, "目标解算判不了") < 0, "b515.neg.AM74.deadAnchor.logs.threeNormalLines.notIndeterminateFallback", "i0=" + i0 + " i1=" + i1 + " iS=" + iS + " atoms=" + AtomLogCount(ctx, ev0) + " " + Tail(ctx, ev0));
        R.Ok(L0.IndexOf(ShT30, StringComparison.Ordinal) >= 0 && L0.IndexOf("ranged+2", StringComparison.Ordinal) >= 0 && L0.IndexOf("生效 0/1 个目标", StringComparison.Ordinal) >= 0 && L0.IndexOf("#0 B515_AM_DEAD_CHOSEN(slot=6)", StringComparison.Ordinal) >= 0
            && L0.IndexOf("RangedAttack 2→2", StringComparison.Ordinal) >= 0 && L0.IndexOf("✗未生效", StringComparison.Ordinal) >= 0 && L0.EndsWith("计数[executions=1,applied=0,stunned=0,buffed=0,steps=1,declined=0]", StringComparison.Ordinal), "b515.neg.AM74.deadAnchor.log.step0.ta30StillListsDeadChosen.applyFails", L0);
        // 原版日志：step1 ta110 仍列两相邻友军，原序先 OUTER(slot7) 后 INNER(slot5)，两行均生效；dead/far/hero 不列入。
        R.Ok(L1.IndexOf(ShT110, StringComparison.Ordinal) >= 0 && L1.IndexOf("ranged+2", StringComparison.Ordinal) >= 0 && L1.IndexOf("生效 2/2 个目标", StringComparison.Ordinal) >= 0
            && L1.IndexOf("#0 B515_AM_DEAD_ADJ_OUTER(slot=7)", StringComparison.Ordinal) >= 0 && L1.IndexOf("#1 B515_AM_DEAD_ADJ_INNER(slot=5)", StringComparison.Ordinal) >= 0
            && L1.IndexOf("#0 B515_AM_DEAD_ADJ_OUTER(slot=7)", StringComparison.Ordinal) < L1.IndexOf("#1 B515_AM_DEAD_ADJ_INNER(slot=5)", StringComparison.Ordinal)
            && L1.IndexOf("B515_AM_DEAD_ADJ_OUTER(slot=7) Attack 1→1 RangedAttack 0→2 Armour 0→0 Health 3/3→3/3 ✓", StringComparison.Ordinal) >= 0
            && L1.IndexOf("B515_AM_DEAD_ADJ_INNER(slot=5) Attack 3→3 RangedAttack 1→3 Armour 0→0 Health 5/5→5/5 ✓", StringComparison.Ordinal) >= 0
            && L1.IndexOf("B515_AM_DEAD_CHOSEN", StringComparison.Ordinal) < 0 && L1.IndexOf("B515_AM_DEAD_FAR", StringComparison.Ordinal) < 0 && L1.IndexOf("B515_HERO", StringComparison.Ordinal) < 0
            && L1.EndsWith("计数[executions=1,applied=0,stunned=0,buffed=2,steps=2,declined=0]", StringComparison.Ordinal), "b515.originalParity.AM74.deadAnchor.log.step1.ta110ListsOuterThenInner.bothApplied", L1);
        R.Ok(LS.IndexOf("buffHits=2", StringComparison.Ordinal) >= 0 && LS.IndexOf("2 步", StringComparison.Ordinal) >= 0 && LS.EndsWith("计数[executions=1,applied=0,stunned=0,buffed=2,steps=2,declined=0]", StringComparison.Ordinal), "b515.originalParity.AM74.deadAnchor.log.summary.buffHits2.buffed2.declined0", LS);
    }

    /// <summary>自然出牌不可选死目标：三张卡各自 PlayCard(targetSlot=已死单位所在格) ⇒ ErrNoTargetAvailable(18)、零原子计数、零日志、零扣费、手牌仍在、状态与 RNG 不变。证明旧 v4 死锚点洞只能由直调执行入口触达。</summary>
    static void DefenseNaturalDeadTargetRejected(OwnerAssertReporter R, List<CardDef> pool)
    {
        string[] ids = { "TL44", "GOF98", "AM74" };
        for (int k = 0; k < ids.Length; k++)
        {
            ResetMine();
            var ctx = Ctx(pool, SeedBase + 51 + k);
            int kw = ids[k] == "GOF98" ? KwBeast : KwInfantry;
            var adjInner = PlaceReady(ctx, 0, 5, FakeUnit("B515_NATDEAD_" + ids[k] + "_INNER", 3, 5, 1, kw));
            var dead = PlaceReady(ctx, 0, 6, FakeUnit("B515_NATDEAD_" + ids[k] + "_CHOSEN", 4, 4, 2, kw));
            var adjOuter = PlaceReady(ctx, 0, 7, FakeUnit("B515_NATDEAD_" + ids[k] + "_OUTER", 1, 3, 0, kw));
            var hero0 = ctx.Players[0].Warlord;
            if (adjInner == null || dead == null || adjOuter == null || hero0 == null) { R.Ok(false, "b515.defense.naturalDeadTarget." + ids[k] + ".setup", "null"); continue; }
            dead.Health = 0;
            string sIn = Stat(adjInner), sDead = Stat(dead), sOut = Stat(adjOuter), sHero = Stat(hero0);
            int e0 = ctx.Players[0].Energy; int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count;
            int code = PlayTacticFromHand(ctx, Get(pool, ids[k]), 6);
            R.Ok(code == RuleCodes.ErrNoTargetAvailable && ctx.Players[0].Energy == e0 && ctx.Players[0].Hand.Count == 1, "b515.defense.naturalDeadTarget." + ids[k] + ".ErrNoTargetAvailable.noCost.cardStaysInHand", "code=" + code + " energy=" + ctx.Players[0].Energy + " hand=" + ctx.Players[0].Hand.Count + " " + Tail(ctx, ev0));
            R.Ok(ZeroCounts() && AtomLogCount(ctx, ev0) == 0 && ctx.RandomNumbersIndex == ri0, "b515.defense.naturalDeadTarget." + ids[k] + ".zeroAtomCounts.zeroAtomLogs.noRng", Counters() + " atoms=" + AtomLogCount(ctx, ev0) + " rng=" + ri0 + "→" + ctx.RandomNumbersIndex);
            R.Ok(Stat(adjInner) == sIn && Stat(dead) == sDead && Stat(adjOuter) == sOut && Stat(hero0) == sHero, "b515.defense.naturalDeadTarget." + ids[k] + ".zeroStateChange.deadOrNeighbours", "dead=" + Stat(dead) + " inner=" + Stat(adjInner) + " outer=" + Stat(adjOuter) + " hero0=" + Stat(hero0));
        }
    }

    /// <summary>Synapse 整卡守卫原样：三张卡直接入口 chosen 带突触 ⇒ false、零计数、零变化、零 RNG（B495 同口径；自然出牌 TL44 已由 EdgeTl44SynapseNatural 覆盖）。</summary>
    static void DefenseSynapseDirectGuardUnchanged(OwnerAssertReporter R, List<CardDef> pool)
    {
        string[] ids = { "TL44", "GOF98", "AM74" };
        for (int k = 0; k < ids.Length; k++)
        {
            ResetMine();
            var ctx = Ctx(pool, SeedBase + 61 + k);
            int kw = ids[k] == "GOF98" ? KwBeast : KwInfantry;
            var chosen = PlaceReady(ctx, 0, 5, FakeUnit("B515_SYN_DIRECT_" + ids[k], 3, 5, 1, kw));
            var adj = PlaceReady(ctx, 0, 6, FakeUnit("B515_SYN_DIRECT_ADJ_" + ids[k], 2, 4, 1, KwInfantry));
            if (chosen == null || adj == null) { R.Ok(false, "b515.defense.synapseDirect." + ids[k] + ".setup", "null"); continue; }
            chosen.AddKeyword(KeywordTable.Synapse, 1);
            string sC = Stat(chosen), sA = Stat(adj); int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count;
            int fired; bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, ids[k]), chosen, out fired);
            R.Ok(!claimed && fired == 0 && ZeroCounts() && Stat(chosen) == sC && Stat(adj) == sA && ctx.RandomNumbersIndex == ri0 && AtomLogCount(ctx, ev0) == 0, "b515.defense.synapseDirect." + ids[k] + ".false.zeroCounts.zeroChange.zeroLogs.zeroRng", "claimed=" + claimed + " fired=" + fired + " " + Counters() + " " + Stat(chosen) + " | " + Stat(adj));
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
            R.Ok(pool != null && pool.Count >= 1142, "b515.host.pool.loaded", "pool=" + (pool == null ? -1 : pool.Count));
            R.Ok(CardAbilitiesTruth.IsLoaded && CardAbilitiesTruth.Count >= 1351, "b515.host.truth.loaded", "count=" + CardAbilitiesTruth.Count);
            if (pool == null || pool.Count == 0) { R.Finish(); return; }
            R.Section("DATA", delegate { SectionData(R, pool); });
            R.Section("POS", delegate { PosTl44Normal(R, pool); PosGof98BeastHit(R, pool); PosAm74OuterThenInner(R, pool); });
            R.Section("EDGE_TL44", delegate { EdgeTl44RemnantAlive(R, pool); EdgeTl44Dead(R, pool); EdgeTl44SynapseNatural(R, pool); EdgeTl44ChosenNull(R, pool); });
            R.Section("EDGE_GOF98", delegate { EdgeGof98NonBeastChosen(R, pool); EdgeGof98EnemyBeastChosen(R, pool); EdgeGof98WarlordChosen(R, pool); EdgeGof98RemnantBeastChosen(R, pool); EdgeGof98ChosenNull(R, pool); });
            R.Section("EDGE_AM74", delegate { EdgeAm74OuterRemnantExcluded(R, pool); EdgeAm74InnerRemnantExcluded(R, pool); EdgeAm74OnlyWarlordAdjacent(R, pool); EdgeAm74AloneOnBoard(R, pool); EdgeAm74BothAdjacentRemnants(R, pool); EdgeAm74ChosenNull(R, pool); });
            R.Section("NEG", delegate { NegGof98UnplacedIndeterminate(R, pool); NegAm74UnknownKindIndeterminate(R, pool); Am74DeadAnchorOriginalParity(R, pool); });
            R.Section("DEFENSE", delegate { DefenseNaturalDeadTargetRejected(R, pool); DefenseSynapseDirectGuardUnchanged(R, pool); });
        }
        catch (Exception e) { R.Ok(false, "b515.host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace); }
        finally { ResetMine(); }
        R.Finish();
    }
}
