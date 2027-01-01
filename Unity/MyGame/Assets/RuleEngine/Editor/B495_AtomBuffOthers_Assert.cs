// B495_AtomBuffOthers_Assert.cs — 会话495 · 原子引擎 v4：AddStats 扩到 ca30 buffOthers（TL44 / GOF98 / AM74 · 3 张可见战术 · 6 行）
//
// 口径：真卡池 CardDatabase.Load + live truth；主证据 = RuleCore.PlayCard(ctx,0,handIdx,targetSlot,out placed)（手牌→扣费→离手→PlayTacticCore→
//   PlayTacticBodyDeferred→…→RunTacticBodyOpsWithDamageHealOwner 顶部原子入口）；直接 ForTest 入口只作边界/负例辅助。
//   · DATA：全池扫描 v4 lane 恰 AM74/GOF98/TL44；快照 Lane/Atom/Steps/目标形状/四条增量/truth canon；旧 v1(7)/v2(2)/v3(4) 认领集不变；邻形卡不归 v4。
//   · POS ：TL44 手牌打出 → chosen 护甲+2 再生命+1（当前+上限），其余单位/敌我督军不变；exec1 steps2 buffed2 rng0。
//            GOF98 手牌打出友方 Beast → 生命+2 当前/上限、近战+2；其它友方 Beast/非 Beast/敌方 Beast/督军不变。
//            AM74 手牌打出 → chosen 远程+2、相邻两友方部队各远程+2（chosen 不再多吃 row1）；非相邻/督军/敌方不变；buffed=3。
//   · EDGE：ta90 chosen 非 Beast/敌方/督军 → 仅 row0；残骸只收带 healthChange 的行；已死 0 生效 declined1；ta110 chosen 无相邻部队（仅督军邻）→ 仅 row0；
//            Synapse chosen → 整卡 false 零计数零变化（天然出牌则由旧正文链/突触接管）。
//   · NEG ：邻形卡/错入口 false 零计数；运行期投影漂移（trigger行/buff/36格/damage/heal）⇒ Drift+1 整条回落零变化；truth 漂移（delta/fm/until/target/ctx）⇒ false（会话508：GOF98 row1 bt1 fm=1 为正向例外——旧 v4 仍拒、回落 v23 正当接手整卡 fm1×1，见 TruthFallbackToV23Case）。
// ⚠️ 离屏 ownerprobe 绿只是内环快测；Unity Editor L1 / 全量由主对话权威复跑。仅 Editor 实现级，不是验收。
using System;
using System.Collections.Generic;
using System.Text;
using RuleEngine;

public static class B495_AtomBuffOthers_Assert
{
    const string Tag = "B495ATOMBUFF";
    const int SeedBase = 495000;
    const int KwInfantry = 5;
    const int KwBeast = 35;
    const string LaneV4 = "tactic_body_buffothers";
    const string ShT30 = "ta30_chosen";
    const string ShT90 = "ta90_friendly_beast";
    const string ShT110 = "ta110_adjacent_friendly_minions";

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

    // 期望表（ordinal 排序 = AM74, GOF98, TL44）
    static readonly string[] ExpectedTacticIds = { "AM74", "GOF98", "TL44" };
    static readonly string[][] ExpectedShapes =
    {
        new[] { ShT30, ShT110 },   // AM74
        new[] { ShT30, ShT90 },    // GOF98
        new[] { ShT30, ShT30 },    // TL44
    };
    // 每卡两行 × (melee, ranged, armour, health)
    static readonly int[][] ExpectedDeltas =
    {
        new[] { 0, 2, 0, 0,  0, 2, 0, 0 },   // AM74：远程+2 → 远程+2
        new[] { 0, 0, 0, 2,  2, 0, 0, 0 },   // GOF98：生命+2 → 近战+2
        new[] { 0, 0, 2, 0,  0, 0, 0, 1 },   // TL44：护甲+2 → 生命+1
    };
    // 规则卡机读 canon（truth 未漂移的对照）
    static readonly string[,] ExpectedCanon =
    {
        { "buff=buffType=1;rangeAttackChange=2;chosenAbility=30;targetCriteria=targetsAffected=30", "buff=buffType=1;rangeAttackChange=2;chosenAbility=30;targetCriteria=friendlyUnits=1;includeMinions=1;targetsAffected=110" },
        { "buff=buffType=1;healthChange=2;chosenAbility=30;targetCriteria=targetsAffected=30", "buff=buffType=1;meleeAttackChange=2;chosenAbility=30;targetCriteria=friendlyUnits=1;includeMinions=1;keywordFilter=35;targetsAffected=90" },
        { "buff=armourChange=2;buffType=1;chosenAbility=30;targetCriteria=targetsAffected=30", "buff=buffType=1;healthChange=1;chosenAbility=30;targetCriteria=targetsAffected=30" },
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

    static CardDef Pad(int p, int i) { return new CardDef("B495_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0); }
    static CardDef Hero(string id) { return new CardDef(id, id, "hero", "", null, "Test", 0, 0, 30, 0, null, subtype: "Warlord"); }

    /// <summary>合成兵：关键字号显式 AttachKeywordId（beast=35 / infantry=5），不走 subtype 兜底（同 B475 口径）。</summary>
    static CardDef FakeUnit(string id, int attack, int health, int range, int keywordId)
    {
        var c = new CardDef(id, id, "unit", "", "common", "Test", 1, attack, health, range, null, subtype: keywordId == KwBeast ? "Beast" : "Infantry");
        c.AttachKeywordId(keywordId);
        return c;
    }

    static BattleContext Ctx(List<CardDef> pool, int seed)
    {
        var ctx = RuleCore.NewBattle(new List<CardDef> { Hero("B495_HERO0") }, new List<CardDef> { Hero("B495_HERO1") }, seed: seed, shuffle: false, cardPool: pool);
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
    //  DATA
    // ==================================================================================================
    static void SectionData(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var v4 = new List<string>(); var v2 = new List<string>(); var v3 = new List<string>(); var v1 = new List<string>();
        for (int i = 0; i < pool.Count; i++)
        {
            var c = pool[i]; if (c == null) continue;
            var snaps = RuleCore.StructuredAtomSnapshotForTest(c);
            var s = snaps != null && snaps.Length == 1 ? snaps[0] : null;
            if (s != null && s.Lane == LaneV4 && s.Atom != null && s.Atom.IndexOf("AddStats", StringComparison.Ordinal) >= 0) v4.Add(c.Id);
            if (s != null && s.Lane == "keyword_unit")
            {
                if (s.Atom == "FixedDamage") v1.Add(c.Id);
                else if (s.Atom != null && s.Atom.IndexOf("AddStats", StringComparison.Ordinal) >= 0) v3.Add(c.Id);
            }
            if (RuleCore.StructuredAtomOwnsTacticBodyForTest(c)) v2.Add(c.Id);
        }
        v4.Sort(StringComparer.Ordinal); v2.Sort(StringComparer.Ordinal); v3.Sort(StringComparer.Ordinal); v1.Sort(StringComparer.Ordinal);
        string got4 = string.Join(",", v4.ToArray()); string want4 = string.Join(",", ExpectedTacticIds);
        R.Ok(v4.Count == 3 && got4 == want4, "data.v4Scan.exact3", "got=" + got4 + " want=" + want4);
        R.Ok(string.Join(",", v1.ToArray()) == "AM29,AM32,AM6,EC5,GSC11,SOR21,SOR32", "data.oldV1SetUnchanged", string.Join(",", v1.ToArray()));
        R.Ok(string.Join(",", v2.ToArray()) == "AM42,ASH45", "data.oldV2SetUnchanged", string.Join(",", v2.ToArray()));
        R.Ok(string.Join(",", v3.ToArray()) == "AM25,EC25,GSC28,GSC9", "data.oldV3SetUnchanged", string.Join(",", v3.ToArray()));
        R.Ok(v2.Count == 2 && v3.Count == 4 && v1.Count == 7, "data.oldSets.counts", "v1=" + v1.Count + " v2=" + v2.Count + " v3=" + v3.Count);
        R.Ok(Drift == 0 && ZeroCounts(), "data.scan.noDriftNoCounts", Counters());

        for (int k = 0; k < ExpectedTacticIds.Length; k++)
        {
            string id = ExpectedTacticIds[k]; var c = Get(pool, id);
            R.Ok(c != null, "data." + id + ".present", c == null ? "null" : c.Name);
            if (c == null) continue;
            var snaps = RuleCore.StructuredAtomSnapshotForTest(c);
            var s = snaps != null && snaps.Length == 1 ? snaps[0] : null;
            bool head = s != null && s.CardId == id && s.Lane == LaneV4 && s.Atom == "AddStats+AddStats" && s.Keyword == null && s.TriggerNumber == 0 && !string.IsNullOrEmpty(s.Name);
            R.Ok(head, "data." + id + ".snapshot.head", s == null ? "null" : s.CardId + "/" + s.Lane + "/" + s.Atom + "/kw=" + (s.Keyword ?? "null") + "/trig" + s.TriggerNumber);
            bool steps = s != null && s.StepKinds != null && s.StepKinds.Length == 2 && s.StepKinds[0] == "AddStats" && s.StepKinds[1] == "AddStats"
                && s.StepAmounts != null && s.StepAmounts.Length == 2 && s.StepAmounts[0] == 0 && s.StepAmounts[1] == 0;
            R.Ok(steps, "data." + id + ".snapshot.twoAddStatsSteps", s == null ? "null" : string.Join("+", s.StepKinds ?? new string[0]));
            bool shapes = s != null && s.StepTargetShapes != null && s.StepTargetShapes.Length == 2 && s.StepTargetShapes[0] == ExpectedShapes[k][0] && s.StepTargetShapes[1] == ExpectedShapes[k][1];
            R.Ok(shapes, "data." + id + ".snapshot.targetShapes", s == null || s.StepTargetShapes == null ? "null" : string.Join("→", s.StepTargetShapes));
            int[] d = ExpectedDeltas[k];
            bool deltas = s != null && s.StepMelee != null && s.StepRanged != null && s.StepArmour != null && s.StepHealth != null
                && s.StepMelee.Length == 2 && s.StepRanged.Length == 2 && s.StepArmour.Length == 2 && s.StepHealth.Length == 2
                && s.StepMelee[0] == d[0] && s.StepRanged[0] == d[1] && s.StepArmour[0] == d[2] && s.StepHealth[0] == d[3]
                && s.StepMelee[1] == d[4] && s.StepRanged[1] == d[5] && s.StepArmour[1] == d[6] && s.StepHealth[1] == d[7];
            R.Ok(deltas, "data." + id + ".snapshot.deltas", s == null || s.StepMelee == null ? "null" : "r0=" + s.StepMelee[0] + "/" + s.StepRanged[0] + "/" + s.StepArmour[0] + "/" + s.StepHealth[0] + " r1=" + s.StepMelee[1] + "/" + s.StepRanged[1] + "/" + s.StepArmour[1] + "/" + s.StepHealth[1]);
            R.Ok(RuleCore.StructuredAtomOwnsBuffOthersTacticForTest(c), "data." + id + ".ownsV4", "owns v4 lane");
            R.Ok(!RuleCore.StructuredAtomOwnsTacticBodyForTest(c), "data." + id + ".notOldV2Predicate", "old v2 ForTest predicate must stay AM42/ASH45-only");
            R.Ok(!RuleCore.StructuredAtomOwnsKeywordForTest(c, "regiment") && !RuleCore.StructuredAtomOwnsKeywordForTest(c, "ambush") && RuleCore.StructuredAtomKeywordForCardForTest(c) == null, "data." + id + ".notKeywordLane", "tactic must not be keyword lane");
            var tc = CardAbilitiesTruth.Find(id);
            var ab = tc != null && tc.abilities != null && tc.abilities.Length == 1 ? tc.abilities[0] : null;
            var lg0 = ab != null && ab.logic != null && ab.logic.Length == 2 ? ab.logic[0] : null;
            var lg1 = ab != null && ab.logic != null && ab.logic.Length == 2 ? ab.logic[1] : null;
            string c0 = lg0 != null ? RuleCore.StructuredGatedTraitLogicCanonForTest(lg0) : null;
            string c1 = lg1 != null ? RuleCore.StructuredGatedTraitLogicCanonForTest(lg1) : null;
            R.Ok(c0 == ExpectedCanon[k, 0] && c1 == ExpectedCanon[k, 1] && RuleCore.StructuredGatedTraitGateCanonForTest(ab) == null, "data." + id + ".truthCanonExact", "c0=[" + (c0 ?? "null") + "] c1=[" + (c1 ?? "null") + "]");
        }
        R.Ok(Exec == 0 && Steps == 0 && Buffed == 0 && Declined == 0 && Drift == 0, "data.snapshotOnly.noExecutionNoDrift", Counters());

        // 邻形 / 其它 owner 的卡：均不归 v4（不翻旧账：EC7/BL73 仍交旧路）
        string[] notOurs = { "EC7", "BL73", "GOF31", "GOF74", "SAU44", "TL31", "UM41", "GSC43", "TAU49", "SW55", "ASH40", "TL73", "BL54", "GSC42", "ASH69", "AM25", "GSC28", "AM42", "ASH45", "GSC45", "ASH73", "BL50", "ASH39", "AM68", "SOR56", "BL39", "GSC37" };
        for (int i = 0; i < notOurs.Length; i++)
        {
            var c = Get(pool, notOurs[i]);
            R.Ok(c != null && !RuleCore.StructuredAtomOwnsBuffOthersTacticForTest(c), "data.notV4." + notOurs[i], c == null ? "missing" : "must not own v4");
        }
        ResetMine();
    }

    // ==================================================================================================
    //  POS
    // ==================================================================================================
    static void PosTl44(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 1);
        var chosen = PlaceReady(ctx, 0, 2, FakeUnit("B495_TL44_CHOSEN", 2, 4, 1, KwInfantry));
        var otherAlly = PlaceReady(ctx, 0, 6, FakeUnit("B495_TL44_OTHER", 3, 5, 2, KwInfantry));
        var hero0 = ctx.Players[0].Warlord;
        var enemy = PlaceReady(ctx, 1, 0, FakeUnit("B495_TL44_ENEMY", 2, 4, 1, KwInfantry));
        var hero1 = ctx.Players[1].Warlord;
        R.Ok(chosen != null && otherAlly != null && hero0 != null && enemy != null && hero1 != null, "pos.TL44.setup", chosen == null ? "null" : Stat(chosen));
        if (chosen == null || otherAlly == null || hero0 == null || enemy == null || hero1 == null) return;
        int atk0 = chosen.Attack, rng0 = chosen.RangedAttack, arm0 = chosen.Armor, hp0 = chosen.Health, mhp0 = chosen.MaxHealth;
        string sOther = Stat(otherAlly), sHero0 = Stat(hero0), sEnemy = Stat(enemy), sHero1 = Stat(hero1);
        int e0 = ctx.Players[0].Energy; int ev0 = ctx.Events.Count; int ri0 = ctx.RandomNumbersIndex; int hand0 = ctx.Players[0].Hand.Count;
        int code = PlayTacticFromHand(ctx, Get(pool, "TL44"), 2);
        R.Ok(code == RuleCodes.OK, "pos.TL44.naturalPlay.OK", "code=" + code + " " + Tail(ctx, ev0));
        R.Ok(chosen.Armor == arm0 + 2, "pos.TL44.row0.armour+2", "armour " + arm0 + "→" + chosen.Armor);
        R.Ok(chosen.Health == hp0 + 1 && chosen.MaxHealth == mhp0 + 1, "pos.TL44.row1.health+1.curAndMax", "hp " + hp0 + "/" + mhp0 + "→" + chosen.Health + "/" + chosen.MaxHealth);
        R.Ok(chosen.Attack == atk0 && chosen.RangedAttack == rng0 && chosen.IsAlive, "pos.TL44.chosen.otherStatsUntouched", Stat(chosen));
        R.Ok(Stat(otherAlly) == sOther && Stat(hero0) == sHero0 && Stat(enemy) == sEnemy && Stat(hero1) == sHero1, "pos.TL44.otherFriendlyEnemyWarlordsUntouched", "other=" + Stat(otherAlly) + " hero0=" + Stat(hero0) + " enemy=" + Stat(enemy) + " hero1=" + Stat(hero1));
        R.Ok(ctx.Players[0].Energy == e0 - 3 && ctx.Players[0].Hand.Count == hand0, "pos.TL44.paid3AndLeftHand", "energy " + e0 + "→" + ctx.Players[0].Energy + " hand=" + ctx.Players[0].Hand.Count);
        R.Ok(Exec == 1 && Steps == 2 && Buffed == 2 && Applied == 0 && Stunned == 0 && Declined == 0 && Drift == 0, "pos.TL44.counters", Counters());
        R.Ok(ctx.RandomNumbersIndex == ri0, "pos.TL44.noRngConsumed", "rng " + ri0 + "→" + ctx.RandomNumbersIndex);
        string by0 = "原子引擎[AddStats]·TL44·step0"; string by1 = "原子引擎[AddStats]·TL44·step1"; string byS = "原子引擎[AddStats+AddStats]·TL44·tactic";
        int i0 = LogIdx(ctx, ev0, by0); int i1 = LogIdx(ctx, ev0, by1); int iS = LogIdx(ctx, ev0, byS);
        R.Ok(i0 >= 0 && i1 > i0 && iS > i1, "pos.TL44.logs.stepOrder", "i0=" + i0 + " i1=" + i1 + " iS=" + iS + " " + Tail(ctx, ev0));
        string L0 = i0 >= 0 ? ctx.Events[i0] : ""; string L1 = i1 >= 0 ? ctx.Events[i1] : ""; string LS = iS >= 0 ? ctx.Events[iS] : "";
        R.Ok(L0.IndexOf(ShT30, StringComparison.Ordinal) >= 0 && L0.IndexOf("armour+2", StringComparison.Ordinal) >= 0 && L0.IndexOf("生效 1/1 个目标", StringComparison.Ordinal) >= 0
            && L0.IndexOf("B495_TL44_CHOSEN", StringComparison.Ordinal) >= 0 && L0.IndexOf("Armour " + arm0 + "→" + (arm0 + 2), StringComparison.Ordinal) >= 0, "pos.TL44.log.step0.armour2Target", L0);
        R.Ok(L1.IndexOf("health+1", StringComparison.Ordinal) >= 0 && L1.IndexOf("生效 1/1 个目标", StringComparison.Ordinal) >= 0
            && L1.IndexOf("Health " + hp0 + "/" + mhp0 + "→" + (hp0 + 1) + "/" + (mhp0 + 1), StringComparison.Ordinal) >= 0, "pos.TL44.log.step1.health1Target", L1);
        R.Ok(LS.IndexOf("2 步", StringComparison.Ordinal) >= 0 && LS.IndexOf("buffHits=2", StringComparison.Ordinal) >= 0, "pos.TL44.log.summary", LS);
    }

    static void PosGof98Beast(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 2);
        var chosen = PlaceReady(ctx, 0, 0, FakeUnit("B495_BEAST_CHOSEN", 3, 4, 0, KwBeast));
        var otherBeast = PlaceReady(ctx, 0, 6, FakeUnit("B495_BEAST_OTHER", 4, 6, 0, KwBeast));
        var nonBeast = PlaceReady(ctx, 0, 5, FakeUnit("B495_INFANTRY_ALLY", 2, 3, 1, KwInfantry));
        var hero0 = ctx.Players[0].Warlord;
        var enemyBeast = PlaceReady(ctx, 1, 0, FakeUnit("B495_BEAST_ENEMY", 5, 6, 0, KwBeast));
        var hero1 = ctx.Players[1].Warlord;
        R.Ok(chosen != null && otherBeast != null && nonBeast != null && hero0 != null && enemyBeast != null && hero1 != null, "pos.GOF98.setup", chosen == null ? "null" : Stat(chosen));
        if (chosen == null || otherBeast == null || nonBeast == null || hero0 == null || enemyBeast == null || hero1 == null) return;
        int atk0 = chosen.Attack, rng0 = chosen.RangedAttack, arm0 = chosen.Armor, hp0 = chosen.Health, mhp0 = chosen.MaxHealth;
        string sBeast = Stat(otherBeast), sNon = Stat(nonBeast), sHero0 = Stat(hero0), sEnemy = Stat(enemyBeast), sHero1 = Stat(hero1);
        int e0 = ctx.Players[0].Energy; int ev0 = ctx.Events.Count; int ri0 = ctx.RandomNumbersIndex;
        int code = PlayTacticFromHand(ctx, Get(pool, "GOF98"), 0);
        R.Ok(code == RuleCodes.OK, "pos.GOF98.naturalPlay.OK", "code=" + code + " " + Tail(ctx, ev0));
        R.Ok(chosen.Health == hp0 + 2 && chosen.MaxHealth == mhp0 + 2, "pos.GOF98.row0.health+2.curAndMax", "hp " + hp0 + "/" + mhp0 + "→" + chosen.Health + "/" + chosen.MaxHealth);
        R.Ok(chosen.Attack == atk0 + 2, "pos.GOF98.row1.beastMelee+2", "atk " + atk0 + "→" + chosen.Attack);
        R.Ok(chosen.RangedAttack == rng0 && chosen.Armor == arm0 && chosen.IsAlive, "pos.GOF98.chosen.rangedArmourUntouched", Stat(chosen));
        R.Ok(Stat(otherBeast) == sBeast && Stat(nonBeast) == sNon && Stat(hero0) == sHero0 && Stat(enemyBeast) == sEnemy && Stat(hero1) == sHero1, "pos.GOF98.onlyChosenBeastAffected", "otherBeast=" + Stat(otherBeast) + " nonBeast=" + Stat(nonBeast) + " hero0=" + Stat(hero0) + " enemyBeast=" + Stat(enemyBeast) + " hero1=" + Stat(hero1));
        R.Ok(ctx.Players[0].Energy == e0 - 1, "pos.GOF98.paid1", "energy " + e0 + "→" + ctx.Players[0].Energy);
        R.Ok(Exec == 1 && Steps == 2 && Buffed == 2 && Applied == 0 && Stunned == 0 && Declined == 0 && Drift == 0, "pos.GOF98.counters", Counters());
        R.Ok(ctx.RandomNumbersIndex == ri0, "pos.GOF98.noRngConsumed", "rng " + ri0 + "→" + ctx.RandomNumbersIndex);
        int i0 = LogIdx(ctx, ev0, "原子引擎[AddStats]·GOF98·step0"); int i1 = LogIdx(ctx, ev0, "原子引擎[AddStats]·GOF98·step1"); int iS = LogIdx(ctx, ev0, "原子引擎[AddStats+AddStats]·GOF98·tactic");
        R.Ok(i0 >= 0 && i1 > i0 && iS > i1, "pos.GOF98.logs.stepOrder", "i0=" + i0 + " i1=" + i1 + " iS=" + iS + " " + Tail(ctx, ev0));
        string L0 = i0 >= 0 ? ctx.Events[i0] : ""; string L1 = i1 >= 0 ? ctx.Events[i1] : ""; string LS = iS >= 0 ? ctx.Events[iS] : "";
        R.Ok(L0.IndexOf(ShT30, StringComparison.Ordinal) >= 0 && L0.IndexOf("health+2", StringComparison.Ordinal) >= 0 && L0.IndexOf("B495_BEAST_CHOSEN", StringComparison.Ordinal) >= 0
            && L0.IndexOf("Health " + hp0 + "/" + mhp0 + "→" + (hp0 + 2) + "/" + (mhp0 + 2), StringComparison.Ordinal) >= 0 && L0.IndexOf("生效 1/1 个目标", StringComparison.Ordinal) >= 0, "pos.GOF98.log.step0.health2", L0);
        R.Ok(L1.IndexOf(ShT90, StringComparison.Ordinal) >= 0 && L1.IndexOf("melee+2", StringComparison.Ordinal) >= 0 && L1.IndexOf("B495_BEAST_CHOSEN", StringComparison.Ordinal) >= 0
            && L1.IndexOf("Attack " + atk0 + "→" + (atk0 + 2), StringComparison.Ordinal) >= 0 && L1.IndexOf("生效 1/1 个目标", StringComparison.Ordinal) >= 0
            && L1.IndexOf("B495_BEAST_OTHER", StringComparison.Ordinal) < 0 && L1.IndexOf("B495_INFANTRY_ALLY", StringComparison.Ordinal) < 0 && L1.IndexOf("B495_BEAST_ENEMY", StringComparison.Ordinal) < 0, "pos.GOF98.log.step1.beastOnly", L1);
        R.Ok(LS.IndexOf("buffHits=2", StringComparison.Ordinal) >= 0 && LS.IndexOf("2 步", StringComparison.Ordinal) >= 0, "pos.GOF98.log.summary", LS);
    }

    static void PosAm74Adjacent(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 3);
        // 槽位：左翼 0..3（外→内）· 4 督军 · 右翼 5..8（内→外）。chosen 放 6（右翼第 2 个）：相邻原序 = 外侧 slot7、内侧 slot5。
        var farAlly = PlaceReady(ctx, 0, 0, FakeUnit("B495_AM74_NONADJ", 2, 4, 1, KwInfantry));
        var adjInner = PlaceReady(ctx, 0, 5, FakeUnit("B495_AM74_ADJ_INNER", 3, 5, 1, KwInfantry));
        var chosen = PlaceReady(ctx, 0, 6, FakeUnit("B495_AM74_CHOSEN", 4, 4, 2, KwInfantry));
        var adjOuter = PlaceReady(ctx, 0, 7, FakeUnit("B495_AM74_ADJ_OUTER", 1, 3, 0, KwInfantry));
        var hero0 = ctx.Players[0].Warlord;
        var enemy = PlaceReady(ctx, 1, 0, FakeUnit("B495_AM74_ENEMY", 2, 4, 1, KwInfantry));
        var hero1 = ctx.Players[1].Warlord;
        R.Ok(farAlly != null && adjInner != null && chosen != null && adjOuter != null && hero0 != null && enemy != null && hero1 != null, "pos.AM74.setup", chosen == null ? "null" : Stat(chosen));
        if (farAlly == null || adjInner == null || chosen == null || adjOuter == null || hero0 == null || enemy == null || hero1 == null) return;
        int cA = chosen.Attack, cR = chosen.RangedAttack, cArm = chosen.Armor, cHp = chosen.Health, cMhp = chosen.MaxHealth;
        int inR = adjInner.RangedAttack, outR = adjOuter.RangedAttack;
        string sFar = Stat(farAlly), sHero0 = Stat(hero0), sEnemy = Stat(enemy), sHero1 = Stat(hero1);
        int inAtk = adjInner.Attack, outAtk = adjOuter.Attack;
        int e0 = ctx.Players[0].Energy; int ev0 = ctx.Events.Count; int ri0 = ctx.RandomNumbersIndex;
        int code = PlayTacticFromHand(ctx, Get(pool, "AM74"), 6);
        R.Ok(code == RuleCodes.OK, "pos.AM74.naturalPlay.OK", "code=" + code + " " + Tail(ctx, ev0));
        R.Ok(chosen.RangedAttack == cR + 2, "pos.AM74.row0.chosenRanged+2", "ranged " + cR + "→" + chosen.RangedAttack);
        R.Ok(adjInner.RangedAttack == inR + 2 && adjOuter.RangedAttack == outR + 2, "pos.AM74.row1.adjacentFriendlyMinionsRanged+2", "inner " + inR + "→" + adjInner.RangedAttack + " outer " + outR + "→" + adjOuter.RangedAttack);
        R.Ok(chosen.RangedAttack == cR + 2, "pos.AM74.chosenNotBuffedTwice", "chosen ranged " + cR + "→" + chosen.RangedAttack + "（adjacent 表不含自己）");
        R.Ok(chosen.Attack == cA && chosen.Armor == cArm && chosen.Health == cHp && chosen.MaxHealth == cMhp && adjInner.Attack == inAtk && adjOuter.Attack == outAtk && adjInner.Health == 5 && adjOuter.Health == 3, "pos.AM74.attackArmourHealthUntouched", Stat(chosen) + " inner " + Stat(adjInner) + " outer " + Stat(adjOuter));
        R.Ok(Stat(farAlly) == sFar && Stat(hero0) == sHero0 && Stat(enemy) == sEnemy && Stat(hero1) == sHero1, "pos.AM74.nonAdjacentAndEnemiesAndWarlordsUntouched", "far=" + Stat(farAlly) + " hero0=" + Stat(hero0) + " enemy=" + Stat(enemy) + " hero1=" + Stat(hero1));
        R.Ok(ctx.Players[0].Energy == e0 - 3, "pos.AM74.paid3", "energy " + e0 + "→" + ctx.Players[0].Energy);
        R.Ok(Exec == 1 && Steps == 2 && Buffed == 3 && Applied == 0 && Stunned == 0 && Declined == 0 && Drift == 0, "pos.AM74.counters.buffed3", Counters());
        R.Ok(ctx.RandomNumbersIndex == ri0, "pos.AM74.noRngConsumed", "rng " + ri0 + "→" + ctx.RandomNumbersIndex);
        int i0 = LogIdx(ctx, ev0, "原子引擎[AddStats]·AM74·step0"); int i1 = LogIdx(ctx, ev0, "原子引擎[AddStats]·AM74·step1"); int iS = LogIdx(ctx, ev0, "原子引擎[AddStats+AddStats]·AM74·tactic");
        R.Ok(i0 >= 0 && i1 > i0 && iS > i1, "pos.AM74.logs.stepOrder", "i0=" + i0 + " i1=" + i1 + " iS=" + iS + " " + Tail(ctx, ev0));
        string L0 = i0 >= 0 ? ctx.Events[i0] : ""; string L1 = i1 >= 0 ? ctx.Events[i1] : ""; string LS = iS >= 0 ? ctx.Events[iS] : "";
        R.Ok(L0.IndexOf(ShT30, StringComparison.Ordinal) >= 0 && L0.IndexOf("ranged+2", StringComparison.Ordinal) >= 0 && L0.IndexOf("B495_AM74_CHOSEN", StringComparison.Ordinal) >= 0
            && L0.IndexOf("RangedAttack " + cR + "→" + (cR + 2), StringComparison.Ordinal) >= 0 && L0.IndexOf("生效 1/1 个目标", StringComparison.Ordinal) >= 0 && L0.IndexOf("B495_AM74_ADJ_", StringComparison.Ordinal) < 0, "pos.AM74.log.step0.chosenOnly", L0);
        int posOuter = L1.IndexOf("B495_AM74_ADJ_OUTER", StringComparison.Ordinal); int posInner = L1.IndexOf("B495_AM74_ADJ_INNER", StringComparison.Ordinal);
        R.Ok(L1.IndexOf(ShT110, StringComparison.Ordinal) >= 0 && L1.IndexOf("ranged+2", StringComparison.Ordinal) >= 0 && L1.IndexOf("生效 2/2 个目标", StringComparison.Ordinal) >= 0
            && posOuter >= 0 && posInner > posOuter && L1.IndexOf("B495_AM74_CHOSEN", StringComparison.Ordinal) < 0 && L1.IndexOf("B495_AM74_NONADJ", StringComparison.Ordinal) < 0
            && L1.IndexOf("RangedAttack " + outR + "→" + (outR + 2), StringComparison.Ordinal) >= 0 && L1.IndexOf("RangedAttack " + inR + "→" + (inR + 2), StringComparison.Ordinal) >= 0, "pos.AM74.log.step1.adjacentOuterThenInnerOnly", L1);
        R.Ok(LS.IndexOf("buffHits=3", StringComparison.Ordinal) >= 0 && LS.IndexOf("2 步", StringComparison.Ordinal) >= 0, "pos.AM74.log.summary", LS);
    }

    // ==================================================================================================
    //  EDGE
    // ==================================================================================================
    static void EdgeGof98NonBeast(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 11);
        var chosen = PlaceReady(ctx, 0, 0, FakeUnit("B495_E_NONBEAST", 2, 3, 1, KwInfantry));
        var otherBeast = PlaceReady(ctx, 0, 6, FakeUnit("B495_E_OTHERBEAST", 4, 6, 0, KwBeast));
        R.Ok(chosen != null && otherBeast != null, "edge.GOF98.nonBeast.setup", chosen == null ? "null" : Stat(chosen));
        if (chosen == null || otherBeast == null) return;
        int atk0 = chosen.Attack, hp0 = chosen.Health, mhp0 = chosen.MaxHealth; string sBeast = Stat(otherBeast); int ev0 = ctx.Events.Count; int ri0 = ctx.RandomNumbersIndex;
        int code = PlayTacticFromHand(ctx, Get(pool, "GOF98"), 0);
        R.Ok(code == RuleCodes.OK && chosen.Health == hp0 + 2 && chosen.MaxHealth == mhp0 + 2 && chosen.Attack == atk0, "edge.GOF98.nonBeast.row0StillAppliesRow1Zero", "code=" + code + " " + Stat(chosen));
        R.Ok(chosen.RangedAttack == 1 && chosen.Armor == 0 && Stat(otherBeast) == sBeast, "edge.GOF98.nonBeast.otherBeastUntouched", "otherBeast=" + Stat(otherBeast));
        R.Ok(Exec == 1 && Steps == 2 && Buffed == 1 && Declined == 0 && Drift == 0, "edge.GOF98.nonBeast.counters", Counters());
        R.Ok(ctx.RandomNumbersIndex == ri0, "edge.GOF98.nonBeast.noRng", "rng " + ri0 + "→" + ctx.RandomNumbersIndex);
        int i0 = LogIdx(ctx, ev0, "原子引擎[AddStats]·GOF98·step0"); int i1 = LogIdx(ctx, ev0, "原子引擎[AddStats]·GOF98·step1"); int iS = LogIdx(ctx, ev0, "原子引擎[AddStats+AddStats]·GOF98·tactic");
        string L1 = i1 >= 0 ? ctx.Events[i1] : ""; string LS = iS >= 0 ? ctx.Events[iS] : "";
        R.Ok(i0 >= 0 && i1 > i0 && ctx.Events[i0].IndexOf("生效 1/1 个目标", StringComparison.Ordinal) >= 0 && L1.IndexOf(ShT90, StringComparison.Ordinal) >= 0 && L1.IndexOf("生效 0/0 个目标", StringComparison.Ordinal) >= 0, "edge.GOF98.nonBeast.logs", "i0=" + i0 + " i1=" + i1 + " " + L1);
        R.Ok(iS > i1 && LS.IndexOf("buffHits=1", StringComparison.Ordinal) >= 0, "edge.GOF98.nonBeast.summary", LS);
    }

    static void EdgeGof98EnemyBeast(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 12);
        var friendlyBeast = PlaceReady(ctx, 0, 0, FakeUnit("B495_E_FRIENDLYBEAST", 3, 4, 0, KwBeast));
        var enemyBeast = PlaceReady(ctx, 1, 2, FakeUnit("B495_E_ENEMYBEAST", 3, 4, 0, KwBeast));
        R.Ok(friendlyBeast != null && enemyBeast != null, "edge.GOF98.enemyBeast.setup", enemyBeast == null ? "null" : Stat(enemyBeast));
        if (friendlyBeast == null || enemyBeast == null) return;
        int hp0 = enemyBeast.Health, mhp0 = enemyBeast.MaxHealth, atk0 = enemyBeast.Attack; string sFriend = Stat(friendlyBeast); int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count;
        int fired; bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "GOF98"), enemyBeast, out fired);
        R.Ok(claimed && fired == 1 && enemyBeast.Health == hp0 + 2 && enemyBeast.MaxHealth == mhp0 + 2 && enemyBeast.Attack == atk0, "edge.GOF98.enemyBeast.ta30AppliesTa90Rejects", "claimed=" + claimed + " fired=" + fired + " " + Stat(enemyBeast));
        R.Ok(Stat(friendlyBeast) == sFriend, "edge.GOF98.enemyBeast.friendlyBeastNotTouched", Stat(friendlyBeast));
        R.Ok(Exec == 1 && Steps == 2 && Buffed == 1 && Declined == 0 && Drift == 0 && ctx.RandomNumbersIndex == ri0, "edge.GOF98.enemyBeast.counters", Counters());
        int i1 = LogIdx(ctx, ev0, "原子引擎[AddStats]·GOF98·step1");
        R.Ok(i1 >= 0 && ctx.Events[i1].IndexOf("生效 0/0 个目标", StringComparison.Ordinal) >= 0, "edge.GOF98.enemyBeast.step1ZeroTargets", i1 >= 0 ? ctx.Events[i1] : Tail(ctx, ev0));
    }

    static void EdgeGof98WarlordChosen(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 13);
        var hero0 = ctx.Players[0].Warlord;
        var ally = PlaceReady(ctx, 0, 5, FakeUnit("B495_E_ALLY", 2, 4, 1, KwBeast));
        int hp0 = hero0.Health, mhp0 = hero0.MaxHealth, atk0 = hero0.Attack, rng0 = hero0.RangedAttack; string sAlly = Stat(ally); int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count;
        int fired; bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "GOF98"), hero0, out fired);
        R.Ok(claimed && fired == 1 && hero0.Health == hp0 + 2 && hero0.MaxHealth == mhp0 + 2, "edge.GOF98.warlordChosen.ta30Health+2", "claimed=" + claimed + " fired=" + fired + " hero hp " + hp0 + "/" + mhp0 + "→" + hero0.Health + "/" + hero0.MaxHealth);
        R.Ok(hero0.Attack == atk0 && hero0.RangedAttack == rng0, "edge.GOF98.warlordChosen.noMelee", "hero " + Stat(hero0));
        R.Ok(Stat(ally) == sAlly, "edge.GOF98.warlordChosen.friendlyBeastUntouched", Stat(ally));
        R.Ok(Exec == 1 && Steps == 2 && Buffed == 1 && Declined == 0 && Drift == 0 && ctx.RandomNumbersIndex == ri0, "edge.GOF98.warlordChosen.counters", Counters());
        int i1 = LogIdx(ctx, ev0, "原子引擎[AddStats]·GOF98·step1");
        R.Ok(i1 >= 0 && ctx.Events[i1].IndexOf("生效 0/0 个目标", StringComparison.Ordinal) >= 0, "edge.GOF98.warlordChosen.step1ZeroTargets", i1 >= 0 ? ctx.Events[i1] : Tail(ctx, ev0));
    }

    static void EdgeGof98RemnantBeast(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 14);
        var rem = PlaceReady(ctx, 0, 0, FakeUnit("B495_E_REMNANT_BEAST", 3, 4, 0, KwBeast));
        R.Ok(rem != null, "edge.GOF98.remnantBeast.setup", rem == null ? "null" : Stat(rem));
        if (rem == null) return;
        rem.IsRemnant = true;
        int hp0 = rem.Health, mhp0 = rem.MaxHealth, atk0 = rem.Attack; int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count;
        int fired; bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "GOF98"), rem, out fired);
        R.Ok(claimed && fired == 1 && rem.Health == hp0 + 2 && rem.MaxHealth == mhp0 + 2, "edge.GOF98.remnant.healthRowApplies", "claimed=" + claimed + " fired=" + fired + " " + Stat(rem));
        R.Ok(rem.Attack == atk0, "edge.GOF98.remnant.meleeRowRejectedByIncludeRemnants0", "atk " + atk0 + "→" + rem.Attack);
        R.Ok(Exec == 1 && Steps == 2 && Buffed == 1 && Declined == 0 && Drift == 0 && ctx.RandomNumbersIndex == ri0, "edge.GOF98.remnant.counters", Counters());
        int i0 = LogIdx(ctx, ev0, "原子引擎[AddStats]·GOF98·step0"); int i1 = LogIdx(ctx, ev0, "原子引擎[AddStats]·GOF98·step1");
        R.Ok(i0 >= 0 && ctx.Events[i0].IndexOf("生效 1/1 个目标", StringComparison.Ordinal) >= 0 && i1 > i0 && ctx.Events[i1].IndexOf("生效 0/0 个目标", StringComparison.Ordinal) >= 0, "edge.GOF98.remnant.stepLogs", "i0=" + i0 + " i1=" + i1 + " " + Tail(ctx, ev0));
    }

    static void EdgeTl44Remnant(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 15);
        var rem = PlaceReady(ctx, 0, 2, FakeUnit("B495_E_REMNANT_ALLY", 1, 3, 0, KwInfantry));
        R.Ok(rem != null, "edge.TL44.remnant.setup", rem == null ? "null" : Stat(rem));
        if (rem == null) return;
        rem.IsRemnant = true;
        int arm0 = rem.Armor, hp0 = rem.Health, mhp0 = rem.MaxHealth; int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count;
        int fired; bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "TL44"), rem, out fired);
        R.Ok(claimed && fired == 1 && rem.Armor == arm0, "edge.TL44.remnant.armourOnlyRowRejected", "claimed=" + claimed + " fired=" + fired + " armour " + arm0 + "→" + rem.Armor);
        R.Ok(rem.Health == hp0 + 1 && rem.MaxHealth == mhp0 + 1, "edge.TL44.remnant.healthRowStillApplies", "hp " + hp0 + "/" + mhp0 + "→" + rem.Health + "/" + rem.MaxHealth);
        R.Ok(Exec == 1 && Steps == 2 && Buffed == 1 && Declined == 0 && Drift == 0 && ctx.RandomNumbersIndex == ri0, "edge.TL44.remnant.counters", Counters());
        // ScbApplyAddStats 先记一行「是残骸…整条不生效」（带同一 by 前缀），随后才是本步汇总行 ⇒ 汇总行按「：组合步骤 0/2」定位。
        int iRefuse = LogIdx(ctx, ev0, "原子引擎[AddStats]·TL44·step0：'B495_E_REMNANT_ALLY' 是残骸");
        int i0 = LogIdx(ctx, ev0, "原子引擎[AddStats]·TL44·step0：组合步骤 0/2"); int i1 = LogIdx(ctx, ev0, "原子引擎[AddStats]·TL44·step1"); int iS = LogIdx(ctx, ev0, "原子引擎[AddStats+AddStats]·TL44·tactic");
        string L0 = i0 >= 0 ? ctx.Events[i0] : "";
        R.Ok(iRefuse >= 0 && i0 > iRefuse && L0.IndexOf("生效 0/1 个目标", StringComparison.Ordinal) >= 0 && L0.IndexOf("B495_E_REMNANT_ALLY", StringComparison.Ordinal) >= 0 && L0.IndexOf("Armour " + arm0 + "→" + arm0, StringComparison.Ordinal) >= 0, "edge.TL44.remnant.step0NotApplied", "iRefuse=" + iRefuse + " i0=" + i0 + " " + L0);
        R.Ok(i1 > i0 && ctx.Events[i1].IndexOf("生效 1/1 个目标", StringComparison.Ordinal) >= 0 && iS > i1 && ctx.Events[iS].IndexOf("buffHits=1", StringComparison.Ordinal) >= 0, "edge.TL44.remnant.step1AndSummary", "i1=" + i1 + " iS=" + iS + " " + Tail(ctx, ev0));
    }

    static void EdgeDeadChosen(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 16);
        var dead = PlaceReady(ctx, 0, 0, FakeUnit("B495_E_DEAD_BEAST", 3, 4, 0, KwBeast));
        if (dead == null) { R.Ok(false, "edge.deadChosen.setup", "null"); return; }
        dead.Health = 0;
        int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count;
        int fired; bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "GOF98"), dead, out fired);
        R.Ok(claimed && fired == 0 && dead.Health == 0 && dead.Attack == 3 && dead.Armor == 0, "edge.deadChosen.claimedZeroApplied", "claimed=" + claimed + " fired=" + fired + " " + Stat(dead));
        R.Ok(Exec == 1 && Steps == 2 && Buffed == 0 && Declined == 1 && Applied == 0 && Stunned == 0 && Drift == 0 && ctx.RandomNumbersIndex == ri0, "edge.deadChosen.countersDeclined", Counters());
        int i0 = LogIdx(ctx, ev0, "原子引擎[AddStats]·GOF98·step0"); int i1 = LogIdx(ctx, ev0, "原子引擎[AddStats]·GOF98·step1"); int iS = LogIdx(ctx, ev0, "原子引擎[AddStats+AddStats]·GOF98·tactic");
        R.Ok(i0 >= 0 && ctx.Events[i0].IndexOf("生效 0/1 个目标", StringComparison.Ordinal) >= 0 && i1 > i0 && iS > i1 && ctx.Events[iS].IndexOf("buffHits=0", StringComparison.Ordinal) >= 0, "edge.deadChosen.logs", "i0=" + i0 + " i1=" + i1 + " iS=" + iS + " " + Tail(ctx, ev0));
    }

    static void EdgeDeadChosenTl44(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 17);
        var dead = PlaceReady(ctx, 0, 2, FakeUnit("B495_E_DEAD_ALLY", 2, 4, 1, KwInfantry));
        if (dead == null) { R.Ok(false, "edge.TL44.deadChosen.setup", "null"); return; }
        dead.Health = 0; int arm0 = dead.Armor;
        int fired; bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "TL44"), dead, out fired);
        R.Ok(claimed && fired == 0 && dead.Armor == arm0 && dead.Health == 0 && dead.Attack == 2, "edge.TL44.deadChosen.noEffect", "claimed=" + claimed + " fired=" + fired + " " + Stat(dead));
        R.Ok(Exec == 1 && Steps == 2 && Buffed == 0 && Declined == 1 && Drift == 0, "edge.TL44.deadChosen.counters", Counters());
    }

    static void EdgeAm74NoAdjacentFriendlyMinion(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 18);
        // chosen 在 slot5（右翼贴督军内侧第 1 个）：原版相邻表 = [外侧 slot6(空) 与 内侧督军] → 过滤掉督军后 0 目标。
        var chosen = PlaceReady(ctx, 0, 5, FakeUnit("B495_E_AM74_LONELY", 3, 4, 2, KwInfantry));
        var hero0 = ctx.Players[0].Warlord;
        var farAlly = PlaceReady(ctx, 0, 3, FakeUnit("B495_E_AM74_FAR", 2, 4, 1, KwInfantry));
        R.Ok(chosen != null && hero0 != null && farAlly != null, "edge.AM74.noAdjacent.setup", chosen == null ? "null" : Stat(chosen));
        if (chosen == null || hero0 == null || farAlly == null) return;
        int r0 = chosen.RangedAttack, hp0 = chosen.Health; string sHero = Stat(hero0), sFar = Stat(farAlly); int ev0 = ctx.Events.Count; int ri0 = ctx.RandomNumbersIndex;
        int code = PlayTacticFromHand(ctx, Get(pool, "AM74"), 5);
        R.Ok(code == RuleCodes.OK && chosen.RangedAttack == r0 + 2 && chosen.Health == hp0 && chosen.Attack == 3, "edge.AM74.noAdjacent.row0StillApplies", "code=" + code + " " + Stat(chosen));
        R.Ok(Stat(hero0) == sHero && Stat(farAlly) == sFar, "edge.AM74.noAdjacent.warlordAndFarAllyUntouched", "hero0=" + Stat(hero0) + " far=" + Stat(farAlly));
        R.Ok(Exec == 1 && Steps == 2 && Buffed == 1 && Declined == 0 && Drift == 0 && ctx.RandomNumbersIndex == ri0, "edge.AM74.noAdjacent.counters", Counters());
        int i1 = LogIdx(ctx, ev0, "原子引擎[AddStats]·AM74·step1"); int iS = LogIdx(ctx, ev0, "原子引擎[AddStats+AddStats]·AM74·tactic");
        R.Ok(i1 >= 0 && ctx.Events[i1].IndexOf(ShT110, StringComparison.Ordinal) >= 0 && ctx.Events[i1].IndexOf("生效 0/0 个目标", StringComparison.Ordinal) >= 0 && ctx.Events[i1].IndexOf("B495_HERO0", StringComparison.Ordinal) < 0, "edge.AM74.noAdjacent.step1ZeroTargetsWarlordExcluded", i1 >= 0 ? ctx.Events[i1] : Tail(ctx, ev0));
        R.Ok(iS > i1 && ctx.Events[iS].IndexOf("buffHits=1", StringComparison.Ordinal) >= 0, "edge.AM74.noAdjacent.summary", iS >= 0 ? ctx.Events[iS] : "none");
    }

    static void EdgeAm74AdjacentRemnantExcluded(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 19);
        // chosen slot6：相邻原序 = slot7(外侧) 与 slot5(内侧)。slot7 是友方残骸 ⇒ 被 includeRemnants=0 剔除，只有 slot5 得 +2。
        var adjInner = PlaceReady(ctx, 0, 5, FakeUnit("B495_E_AM74_INNER_OK", 3, 5, 1, KwInfantry));
        var chosen = PlaceReady(ctx, 0, 6, FakeUnit("B495_E_AM74_CHOSEN2", 4, 4, 2, KwInfantry));
        var adjOuterRem = PlaceReady(ctx, 0, 7, FakeUnit("B495_E_AM74_OUTER_REMNANT", 1, 3, 0, KwInfantry));
        var hero0 = ctx.Players[0].Warlord;
        if (adjInner == null || chosen == null || adjOuterRem == null || hero0 == null) { R.Ok(false, "edge.AM74.adjacentRemnant.setup", "null"); return; }
        adjOuterRem.IsRemnant = true;
        int inR = adjInner.RangedAttack, outR = adjOuterRem.RangedAttack, cR = chosen.RangedAttack; string sHero = Stat(hero0); int ev0 = ctx.Events.Count;
        int code = PlayTacticFromHand(ctx, Get(pool, "AM74"), 6);
        R.Ok(code == RuleCodes.OK && chosen.RangedAttack == cR + 2 && adjInner.RangedAttack == inR + 2 && adjOuterRem.RangedAttack == outR, "edge.AM74.adjacentRemnant.onlyLiveFriendlyMinion", "code=" + code + " chosen=" + Stat(chosen) + " inner=" + Stat(adjInner) + " rem=" + Stat(adjOuterRem));
        R.Ok(Stat(hero0) == sHero, "edge.AM74.adjacentRemnant.warlordUntouched", Stat(hero0));
        R.Ok(Exec == 1 && Steps == 2 && Buffed == 2 && Declined == 0 && Drift == 0, "edge.AM74.adjacentRemnant.counters.buffed2", Counters());
        int i1 = LogIdx(ctx, ev0, "原子引擎[AddStats]·AM74·step1");
        string L1 = i1 >= 0 ? ctx.Events[i1] : "";
        R.Ok(i1 >= 0 && L1.IndexOf("生效 1/1 个目标", StringComparison.Ordinal) >= 0 && L1.IndexOf("B495_E_AM74_INNER_OK", StringComparison.Ordinal) >= 0 && L1.IndexOf("B495_E_AM74_OUTER_REMNANT", StringComparison.Ordinal) < 0 && L1.IndexOf("B495_E_AM74_CHOSEN2", StringComparison.Ordinal) < 0, "edge.AM74.adjacentRemnant.log.onlyEligibleListed", L1);
    }

    static void EdgeSynapse(OwnerAssertReporter R, List<CardDef> pool)
    {
        // (a) 直接入口：三张各测一次，chosen 带突触 ⇒ false、零计数、零变化、零随机。
        string[] ids = { "TL44", "GOF98", "AM74" };
        for (int k = 0; k < ids.Length; k++)
        {
            ResetMine();
            var ctx = Ctx(pool, SeedBase + 20 + k);
            var chosen = PlaceReady(ctx, 0, 5, FakeUnit("B495_SYN_TARGET_" + k, 3, 5, 1, k == 1 ? KwBeast : KwInfantry));
            var adj = PlaceReady(ctx, 0, 6, FakeUnit("B495_SYN_ADJ_" + k, 2, 4, 1, KwInfantry));
            if (chosen == null || adj == null) { R.Ok(false, "edge.synapse." + ids[k] + ".setup", "null"); continue; }
            chosen.AddKeyword(KeywordTable.Synapse, 1);
            string sC = Stat(chosen), sA = Stat(adj); int ri0 = ctx.RandomNumbersIndex;
            int fired; bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, ids[k]), chosen, out fired);
            R.Ok(!claimed && fired == 0 && ZeroCounts() && Stat(chosen) == sC && Stat(adj) == sA && ctx.RandomNumbersIndex == ri0, "edge.synapse." + ids[k] + ".directFalseZeroCountsZeroChange", "claimed=" + claimed + " fired=" + fired + " " + Counters() + " " + Stat(chosen));
        }
        // (b) 天然手牌打出：owner 让位旧正文链（旧 RepeatTacticOnAdjacent 接管）；本引擎零计数，不是吞掉突触复读。
        ResetMine();
        var ctx2 = Ctx(pool, SeedBase + 24);
        var chosen2 = PlaceReady(ctx2, 0, 5, FakeUnit("B495_SYN_NATURAL", 3, 5, 1, KwInfantry));
        var adj2 = PlaceReady(ctx2, 0, 6, FakeUnit("B495_SYN_NATURAL_ADJ", 2, 4, 1, KwInfantry));
        if (chosen2 == null || adj2 == null) { R.Ok(false, "edge.synapse.natural.setup", "null"); return; }
        chosen2.AddKeyword(KeywordTable.Synapse, 1);
        int ev0 = ctx2.Events.Count;
        int code = PlayTacticFromHand(ctx2, Get(pool, "TL44"), 5);
        R.Ok(code == RuleCodes.OK && Exec == 0 && Steps == 0 && Buffed == 0 && Applied == 0 && Stunned == 0 && Declined == 0 && Drift == 0, "edge.synapse.TL44.naturalPlay.ownerYieldsZeroAtomCounts", "code=" + code + " " + Counters() + " " + Tail(ctx2, ev0));
        int iSyn = LogIdx(ctx2, ev0, "突触（Synapse）");
        R.Ok(iSyn >= 0, "edge.synapse.TL44.naturalPlay.legacySynapseTakesOver", "iSyn=" + iSyn + " " + Tail(ctx2, ev0));
    }

    // ==================================================================================================
    //  NEG
    // ==================================================================================================
    static void NegDirectEntrances(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 31);
        var chosen = PlaceReady(ctx, 0, 5, FakeUnit("B495_NEG_TGT", 3, 5, 1, KwBeast));
        var adj = PlaceReady(ctx, 0, 6, FakeUnit("B495_NEG_ADJ", 2, 4, 1, KwInfantry));
        if (chosen == null || adj == null) { R.Ok(false, "neg.direct.setup", "null"); return; }
        string sC = Stat(chosen), sA = Stat(adj); int ri0 = ctx.RandomNumbersIndex;
        // 会话509：ASH39 现由 v23 composer 正当认领（ta10 Stun + AddTrait），本 v4 直调负例换仍未收编邻卡 SW43。
        // 会话516 最小原位适配：GOF30 现由 damage_next 新帧正当认领并真结算（fired=2，级联污染后续邻例与 keyword 负例）；移出本 v4 直调负表，原位换仍未收编真卡 GOF43（实测 gate=false 零计数零状态），邻表条数/断言数不变。
        string[] ids = { "GOF43", "GOF74", "GOF52", "BL50", "GOF31", "TL31", "UM41", "GSC43", "TAU49", "SW43", "BL39" };
        for (int i = 0; i < ids.Length; i++)
        {
            int fired; bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, ids[i]), chosen, out fired);
            R.Ok(!claimed && fired == 0 && ZeroCounts() && Stat(chosen) == sC && Stat(adj) == sA && ctx.RandomNumbersIndex == ri0, "neg.tacticEntry.notOurs." + ids[i], "claimed=" + claimed + " fired=" + fired + " " + Counters());
        }
        // 错触发入口：v4 战术卡不走关键词入口（关键词队列体按 plan.Keyword==keyword 判；v4 Keyword=null）
        var tl44 = Get(pool, "TL44");
        var fakeCarrier = new UnitState(ctx.NewInstance(tl44), false) { Exhausted = false }; fakeCarrier.SetOwnerSeat(0);
        int firedK; bool claimedK = RuleCore.StructuredAtomTryExecuteKeywordForTest(ctx, fakeCarrier, "regiment", chosen, out firedK);
        R.Ok(!claimedK && firedK == 0 && ZeroCounts() && Stat(chosen) == sC && Stat(adj) == sA && ctx.RandomNumbersIndex == ri0, "neg.keywordEntry.v4TacticNotClaimed", "claimed=" + claimedK + " fired=" + firedK + " " + Counters());
        // 反向：部队关键词路计划（AM25）不走战术入口
        int firedT; bool claimedT = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "AM25"), chosen, out firedT);
        R.Ok(!claimedT && firedT == 0 && ZeroCounts() && Stat(chosen) == sC, "neg.tacticEntry.rejectsKeywordUnitPlanAM25", "claimed=" + claimedT + " fired=" + firedT + " " + Counters());
        // 目标解算判不了（chosen 不在任何一方棋盘 ⇒ ta90 阵营判不了）：整卡在计数/落状态前回落，⛔ 不先给 row0 加血再失败。
        var unplaced = new UnitState(ctx.NewInstance(FakeUnit("B495_NEG_UNPLACED_BEAST", 3, 4, 0, KwBeast)), false) { Exhausted = false };
        unplaced.SetOwnerSeat(0);
        string sU = Stat(unplaced);
        int firedU; bool claimedU = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "GOF98"), unplaced, out firedU);
        R.Ok(!claimedU && firedU == 0 && ZeroCounts() && Stat(unplaced) == sU, "neg.gap.GOF98.unplacedChosen.ta90Undecidable.wholeCardFallsBackNoHalfApply", "claimed=" + claimedU + " fired=" + firedU + " " + Counters() + " state=" + Stat(unplaced));
    }

    static void NegRuntimeDrift(OwnerAssertReporter R, List<CardDef> pool)
    {
        // (a) TL44：runtime trigger 行 [1] Ca 30→10
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 41); var chosen = PlaceReady(ctx, 0, 2, FakeUnit("B495_D_A", 2, 4, 1, KwInfantry)); if (chosen == null) { R.Ok(false, "neg.drift.a.setup", "null"); return; }
            var tl = Get(pool, "TL44"); string s = Stat(chosen); int ri0 = ctx.RandomNumbersIndex;
            var rows = tl.TriggerAbilityRowsOf(0); int old = rows[1].Ca; rows[1].Ca = 10;
            bool claimed; int fired; string why;
            try { claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, tl, chosen, out fired); why = Counters(); }
            finally { rows[1].Ca = old; }
            R.Ok(!claimed && fired == 0 && Exec == 0 && Steps == 0 && Buffed == 0 && Declined == 0 && Drift == 1 && Stat(chosen) == s && ctx.RandomNumbersIndex == ri0, "neg.drift.TL44.runtimeTriggerRowCa", "claimed=" + claimed + " fired=" + fired + " " + why + " state=" + Stat(chosen));
            R.Ok(RuleCore.StructuredAtomOwnsBuffOthersTacticForTest(tl) && Drift == 1, "neg.drift.TL44.restoredCompilesAgain", Counters());
        }
        // (b) GOF98：runtime abilityBuffs 行 lg1 近战增量 2→3
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 42); var chosen = PlaceReady(ctx, 0, 0, FakeUnit("B495_D_B", 3, 4, 0, KwBeast)); if (chosen == null) { R.Ok(false, "neg.drift.b.setup", "null"); return; }
            var gof = Get(pool, "GOF98"); string s = Stat(chosen); int ri0 = ctx.RandomNumbersIndex;
            var buffs = CardDatabase.AbilityBuffsOf(gof); CardDatabase.AbilityBuffSpec target = null;
            for (int i = 0; i < buffs.Count; i++) if (buffs[i].Lg == 1) target = buffs[i];
            if (target == null) { R.Ok(false, "neg.drift.b.findBuff", "null"); return; }
            int old = target.MeleeAttackChange; target.MeleeAttackChange = 3;
            bool claimed; int fired; string why;
            try { claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, gof, chosen, out fired); why = Counters(); }
            finally { target.MeleeAttackChange = old; }
            R.Ok(!claimed && fired == 0 && Exec == 0 && Steps == 0 && Buffed == 0 && Declined == 0 && Drift == 1 && Stat(chosen) == s && ctx.RandomNumbersIndex == ri0, "neg.drift.GOF98.runtimeBuffDelta", "claimed=" + claimed + " fired=" + fired + " " + why + " state=" + Stat(chosen));
            R.Ok(RuleCore.StructuredAtomOwnsBuffOthersTacticForTest(gof) && Drift == 1, "neg.drift.GOF98.restoredCompilesAgain", Counters());
        }
        // (c) AM74：runtime 36 格 (0,1) keywordFilter 0→35
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 43); var chosen = PlaceReady(ctx, 0, 5, FakeUnit("B495_D_C", 3, 4, 2, KwInfantry)); var adj = PlaceReady(ctx, 0, 6, FakeUnit("B495_D_C_ADJ", 2, 4, 1, KwInfantry)); if (chosen == null || adj == null) { R.Ok(false, "neg.drift.c.setup", "null"); return; }
            var am = Get(pool, "AM74"); string s = Stat(chosen) + " | " + Stat(adj); int ri0 = ctx.RandomNumbersIndex;
            var spec = am.AbilityTargetCriteriaAt(0, 1); int old = spec.KeywordFilter; spec.KeywordFilter = 35;
            bool claimed; int fired; string why;
            try { claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, am, chosen, out fired); why = Counters(); }
            finally { spec.KeywordFilter = old; }
            R.Ok(!claimed && fired == 0 && Exec == 0 && Steps == 0 && Buffed == 0 && Declined == 0 && Drift == 1 && (Stat(chosen) + " | " + Stat(adj)) == s && ctx.RandomNumbersIndex == ri0, "neg.drift.AM74.runtimeCriteriaKeywordFilter", "claimed=" + claimed + " fired=" + fired + " " + why + " state=" + Stat(chosen) + " | " + Stat(adj));
            R.Ok(RuleCore.StructuredAtomOwnsBuffOthersTacticForTest(am) && Drift == 1, "neg.drift.AM74.restoredCompilesAgain", Counters());
        }
        // (d) TL44：runtime abilityDamage(0,0) Min 0→1
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 44); var chosen = PlaceReady(ctx, 0, 2, FakeUnit("B495_D_D", 2, 4, 1, KwInfantry)); if (chosen == null) { R.Ok(false, "neg.drift.d.setup", "null"); return; }
            var tl = Get(pool, "TL44"); string s = Stat(chosen); int ri0 = ctx.RandomNumbersIndex;
            var d = tl.AbilityDamageAt(0, 0); int old = d.Min; d.Min = 1;
            bool claimed; int fired; string why;
            try { claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, tl, chosen, out fired); why = Counters(); }
            finally { d.Min = old; }
            R.Ok(!claimed && fired == 0 && Exec == 0 && Steps == 0 && Buffed == 0 && Declined == 0 && Drift == 1 && Stat(chosen) == s && ctx.RandomNumbersIndex == ri0, "neg.drift.TL44.runtimeDamagePayload", "claimed=" + claimed + " fired=" + fired + " " + why + " state=" + Stat(chosen));
            R.Ok(RuleCore.StructuredAtomOwnsBuffOthersTacticForTest(tl) && Drift == 1, "neg.drift.TL44.damageRestoredCompilesAgain", Counters());
        }
        // (e) AM74：runtime abilityHeal 注入一行（truth 无治疗载荷）
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 45); var chosen = PlaceReady(ctx, 0, 5, FakeUnit("B495_D_E", 3, 4, 2, KwInfantry)); if (chosen == null) { R.Ok(false, "neg.drift.e.setup", "null"); return; }
            var am = Get(pool, "AM74"); string s = Stat(chosen); int ri0 = ctx.RandomNumbersIndex;
            am.AttachAbilityHeal(new[] { new CardDef.AbilityHealSpec { Ab = 0, Lg = 0, Min = 1, Max = 1, ValueOptions = 0 } });
            bool claimed; int fired; string why;
            try { claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, am, chosen, out fired); why = Counters(); }
            finally { am.AttachAbilityHeal(new CardDef.AbilityHealSpec[0]); }
            R.Ok(!claimed && fired == 0 && Exec == 0 && Steps == 0 && Buffed == 0 && Declined == 0 && Drift == 1 && Stat(chosen) == s && ctx.RandomNumbersIndex == ri0, "neg.drift.AM74.runtimeHealPayload", "claimed=" + claimed + " fired=" + fired + " " + why + " state=" + Stat(chosen));
            R.Ok(RuleCore.StructuredAtomOwnsBuffOthersTacticForTest(am) && Drift == 1, "neg.drift.AM74.healRestoredCompilesAgain", Counters());
        }
        ResetMine();
    }

    delegate void TruthMutation(CardAbilitiesTruth.CardDto tc);

    static void TruthDriftCase(OwnerAssertReporter R, List<CardDef> pool, string name, string id, bool beast, TruthMutation mutate, TruthMutation restore)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 50 + name.Length);
        var chosen = PlaceReady(ctx, 0, 5, FakeUnit("B495_TD_" + name, 3, 4, 1, beast ? KwBeast : KwInfantry));
        var adj = PlaceReady(ctx, 0, 6, FakeUnit("B495_TD_ADJ_" + name, 2, 4, 1, KwInfantry));
        if (chosen == null || adj == null) { R.Ok(false, "neg.truthDrift." + name + ".setup", "null"); return; }
        var tc = CardAbilitiesTruth.Find(id);
        if (tc == null) { R.Ok(false, "neg.truthDrift." + name + ".truth", "missing"); return; }
        string s = Stat(chosen) + " | " + Stat(adj); int ri0 = ctx.RandomNumbersIndex;
        bool claimed; int fired; string why;
        mutate(tc);
        try { claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, id), chosen, out fired); why = Counters(); }
        finally { restore(tc); }
        R.Ok(!claimed && fired == 0 && ZeroCounts() && (Stat(chosen) + " | " + Stat(adj)) == s && ctx.RandomNumbersIndex == ri0, "neg.truthDrift." + name, "claimed=" + claimed + " fired=" + fired + " " + why + " state=" + Stat(chosen));
        R.Ok(RuleCore.StructuredAtomOwnsBuffOthersTacticForTest(Get(pool, id)) && ZeroCounts(), "neg.truthDrift." + name + ".restoredOwnsAgain", Counters());
    }

    /// <summary>会话508 最小原位适配（ta90 适配器合入后）：GOF98 row1(ca30 bt1 ta90 friendly minions keywordBeast35 melee+2) fm 0→1 后旧 v4 BuffOthers 仍拒（旧计数零增），
    /// 回落链由 v23 通用原子组合器正当接手整卡：row0 ta30 chosen bt1 health+2 永久（fm0×1；当前+上限 4/4→6/6）、row1 ta90 仅命中带 Beast(35) 的友方部队 bt1 melee+2 永久（fm=1×1，实加 +2 一次）；
    /// 本夹具 chosen=友方 Beast(3/4/1) 同时被两行命中 → atk3→5、hp4/4→6/6；友方 Infantry 邻军不动；两行永久无 Temp/无 trait。还原 truth 后旧 v4 复位且 v23 不再认领/计数冻结。</summary>
    static void TruthFallbackToV23Case(OwnerAssertReporter R, List<CardDef> pool, string name, string id, bool beast, TruthMutation mutate, TruthMutation restore)
    {
        RuleCore.ResetStructuredAtomRowComposerForTest(); ResetMine();
        var ctx = Ctx(pool, SeedBase + 50 + name.Length);
        var chosen = PlaceReady(ctx, 0, 5, FakeUnit("B495_TD_" + name, 3, 4, 1, beast ? KwBeast : KwInfantry));
        var adj = PlaceReady(ctx, 0, 6, FakeUnit("B495_TD_ADJ_" + name, 2, 4, 1, KwInfantry));
        var card = Get(pool, id); var tc = CardAbilitiesTruth.Find(id);
        if (chosen == null || adj == null || card == null || tc == null)
        {
            R.Ok(false, "fallback.truthDrift." + name + ".setup", "null");
            R.Ok(false, "fallback.truthDrift." + name + ".restoredOldV4OwnsAgain", "setup-null");
            RuleCore.ResetStructuredAtomRowComposerForTest(); return;
        }
        string beforeChosen = Stat(chosen), beforeAdj = Stat(adj); int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count;
        bool claimed = false; int fired = -1; string why = "";
        mutate(tc);
        try { claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, card, chosen, out fired); why = Counters(); }
        finally { restore(tc); }
        int v23Runs = RuleCore.StructuredAtomRowComposerRunsForTest, v23Steps = RuleCore.StructuredAtomRowComposerStepsForTest, v23Hits = RuleCore.StructuredAtomRowComposerHitsForTest, v23Declined = RuleCore.StructuredAtomRowComposerDeclinedForTest, v23Drift = RuleCore.StructuredAtomRowComposerDriftForTest;
        int v23Heals = RuleCore.StructuredAtomRowComposerHealsForTest, v23HealActual = RuleCore.StructuredAtomRowComposerHealActualForTest, v23Stat = RuleCore.StructuredAtomRowComposerStatHitsForTest, v23Trait = RuleCore.StructuredAtomRowComposerTraitHitsForTest;
        bool chosenOk = chosen.Attack == 5 && chosen.RangedAttack == 1 && chosen.Armor == 0 && chosen.Health == 6 && chosen.MaxHealth == 6 && chosen.IsAlive && chosen.TempBuffs != null && chosen.TempBuffs.Count == 0 && chosen.TraitEffects != null && chosen.TraitEffects.Count == 0 && chosen.KwValue("flank") == 0;
        bool adjOk = Stat(adj) == beforeAdj;
        bool v23Ok = v23Runs == 1 && v23Steps == 2 && v23Hits == 2 && v23Declined == 0 && v23Drift == 0 && v23Heals == 0 && v23HealActual == 0 && v23Stat == 2 && v23Trait == 0;
        int logs = CountLog(ctx, ev0, "原子引擎[RowComposer]");
        bool logOk = logs == 5 && CountLog(ctx, ev0, "原子引擎[RowComposer]·GOF98·tactic：") == 1 && CountLog(ctx, ev0, "v23 通用行序列组合结算完成 2 步") == 1 && CountLog(ctx, ev0, "fired=2 runs=1 steps=2 hits=2 declined=0 drift=0 heals=0 healActual=0 statHits=2 traitHits=0") == 1;
        R.Ok(claimed && fired == 2 && ZeroCounts() && ctx.RandomNumbersIndex == ri0 && chosenOk && adjOk && v23Ok && logOk,
            "fallback.truthDrift." + name + ".oldV4Rejects.v23ComposerClaimsWholeCard.row0Health2CurAndMax.row1Ta90BeastMelee2Only.fm1Times1.oldCountersZero",
            "claimed=" + claimed + " fired=" + fired + " old[" + why + "] v23[runs=" + v23Runs + " steps=" + v23Steps + " hits=" + v23Hits + " declined=" + v23Declined + " drift=" + v23Drift + " heals=" + v23Heals + " healActual=" + v23HealActual + " statHits=" + v23Stat + " traitHits=" + v23Trait + "] logs=" + logs + " rng=" + ri0 + "→" + ctx.RandomNumbersIndex + " chosen[" + beforeChosen + "]→[" + Stat(chosen) + "] adj[" + beforeAdj + "]→[" + Stat(adj) + "]");
        bool restoredV4 = RuleCore.StructuredAtomOwnsBuffOthersTacticForTest(card);
        bool v23Gate = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card);
        bool v23Frozen = RuleCore.StructuredAtomRowComposerRunsForTest == v23Runs && RuleCore.StructuredAtomRowComposerStepsForTest == v23Steps && RuleCore.StructuredAtomRowComposerHitsForTest == v23Hits && RuleCore.StructuredAtomRowComposerDriftForTest == v23Drift && RuleCore.StructuredAtomRowComposerStatHitsForTest == v23Stat && RuleCore.StructuredAtomRowComposerTraitHitsForTest == v23Trait;
        R.Ok(restoredV4 && !v23Gate && ZeroCounts() && v23Frozen, "fallback.truthDrift." + name + ".restoredOldV4OwnsAgain.v23NotOwner.countersFrozen", "restoredV4=" + restoredV4 + " v23Gate=" + v23Gate + " old[" + Counters() + "] v23Frozen=" + v23Frozen);
        RuleCore.ResetStructuredAtomRowComposerForTest(); ResetMine();
    }

    static void NegTruthDrift(OwnerAssertReporter R, List<CardDef> pool)
    {
        TruthDriftCase(R, pool, "TL44_buffArmour2to3", "TL44", false,
            delegate (CardAbilitiesTruth.CardDto tc) { tc.abilities[0].logic[0].buff.armourChange = 3; },
            delegate (CardAbilitiesTruth.CardDto tc) { tc.abilities[0].logic[0].buff.armourChange = 2; });
        TruthDriftCase(R, pool, "TL44_lg0_criteriaKeyword35", "TL44", false,
            delegate (CardAbilitiesTruth.CardDto tc) { tc.abilities[0].logic[0].targetCriteria.keywordFilter = 35; },
            delegate (CardAbilitiesTruth.CardDto tc) { tc.abilities[0].logic[0].targetCriteria.keywordFilter = 0; });
        TruthDriftCase(R, pool, "TL44_abilityContext40", "TL44", false,
            delegate (CardAbilitiesTruth.CardDto tc) { tc.abilities[0].abilityContext = 40; },
            delegate (CardAbilitiesTruth.CardDto tc) { tc.abilities[0].abilityContext = 0; });
        // 会话508 最小原位适配：原 `GOF98_fm1` 期望「整条链不认领」已过时——ta90 适配器合入 + bt1 fm 放行后，旧 v4 仍拒但 v23 composer 正当接手整卡（fm=1×1，实加同旧语义）；改 fallback 正向验证。
        TruthFallbackToV23Case(R, pool, "GOF98_fm1", "GOF98", true,
            delegate (CardAbilitiesTruth.CardDto tc) { tc.abilities[0].logic[1].furtherMultiplier = 1; },
            delegate (CardAbilitiesTruth.CardDto tc) { tc.abilities[0].logic[1].furtherMultiplier = 0; });
        TruthDriftCase(R, pool, "GOF98_buffUntilEndOfTurn", "GOF98", true,
            delegate (CardAbilitiesTruth.CardDto tc) { tc.abilities[0].logic[1].buff.untilEndOfTurn = 1; },
            delegate (CardAbilitiesTruth.CardDto tc) { tc.abilities[0].logic[1].buff.untilEndOfTurn = 0; });
        TruthDriftCase(R, pool, "GOF98_abilityLevelCriteria", "GOF98", true,
            delegate (CardAbilitiesTruth.CardDto tc) { tc.abilities[0].boardCriteria = new CardAbilitiesTruth.CriteriaDto { playerTurn = 10 }; },
            delegate (CardAbilitiesTruth.CardDto tc) { tc.abilities[0].boardCriteria = null; });
        TruthDriftCase(R, pool, "AM74_ta110friendly0", "AM74", false,
            delegate (CardAbilitiesTruth.CardDto tc) { tc.abilities[0].logic[1].targetCriteria.friendlyUnits = 0; },
            delegate (CardAbilitiesTruth.CardDto tc) { tc.abilities[0].logic[1].targetCriteria.friendlyUnits = 1; });
        TruthDriftCase(R, pool, "AM74_ranged2to1", "AM74", false,
            delegate (CardAbilitiesTruth.CardDto tc) { tc.abilities[0].logic[1].buff.rangeAttackChange = 1; },
            delegate (CardAbilitiesTruth.CardDto tc) { tc.abilities[0].logic[1].buff.rangeAttackChange = 2; });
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
            R.Section("POS", delegate { PosTl44(R, pool); PosGof98Beast(R, pool); PosAm74Adjacent(R, pool); });
            R.Section("EDGE", delegate {
                EdgeGof98NonBeast(R, pool); EdgeGof98EnemyBeast(R, pool); EdgeGof98WarlordChosen(R, pool); EdgeGof98RemnantBeast(R, pool);
                EdgeTl44Remnant(R, pool); EdgeDeadChosen(R, pool); EdgeDeadChosenTl44(R, pool); EdgeAm74NoAdjacentFriendlyMinion(R, pool);
                EdgeAm74AdjacentRemnantExcluded(R, pool); EdgeSynapse(R, pool);
            });
            R.Section("NEG", delegate { NegDirectEntrances(R, pool); NegRuntimeDrift(R, pool); NegTruthDrift(R, pool); });
        }
        catch (Exception e) { R.Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace); }
        finally { ResetMine(); }
        R.Finish();
    }
}
