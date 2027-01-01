// B502_AtomTacticDamageRows_Assert.cs — 会话496续 · 原子引擎 v9：纯固定伤害多行战术正文 lane `tactic_body_damage_rows`（DA47／SOR43／SW54／TAU55 四卡八行）
//
// 口径：真卡池 CardDatabase.Load + live truth；主证据 = RuleCore.PlayCard(ctx,0,handIdx,targetSlot,out landed)（手牌→扣费→离手→PlayTacticCore→…→原子引擎战术入口）；
//   直接 ForTest 入口只作边界/负例辅助。每点伤害走唯一 RuleCore.Hurt（与 RunStructuredDamageHealWave3Row 固定值支同参）；目标表复用波3唯一解算器 / MobEvent300Rules.AdjacentUnits / TargetCriteriaEval.Matches。
//   · DATA：全池扫描 v9 lane 恰四卡 DA47/SOR43/SW54/TAU55；快照 Lane/Atom=FixedDamage+FixedDamage/两行 kind+金额+目标形状/非伤害字段全 0/canon；
//           旧通用面仍 18 卡 25 行；v6/v7/v8 专属面仍旧集合；四卡不走旧谓词/旧快照面；旧 lane 与邻形卡不被 v9 认领。
//   · POS ：SOR43 点定中间敌人（左右相邻各 3、隔格/己方同号格/双方督军不动）、点定贴督军随从（外侧邻含残骸 + 敌方督军各 3）、点定敌方督军（两翼最内各 3）、致死点定（锚点死仍照打相邻）；
//           DA47 飞行/非飞行/飞行残骸/普通残骸/飞行敌方督军各按 3/1 互补、己方飞行不动；全无飞行时只 row1；
//           TAU55 带 markerlight 只吃 4（⛔ 非 2+4=6）、不带只吃 2、带词残骸 4、带词敌方督军 4、叠层仍 4、己方不动；
//           SW54 双方督军+部队+残骸全体 3；带 huntMark 的敌方督军/部队再 +2 累计 5；带词残骸/不带词/友方带词都只 3；row0 致死的带词敌人 row1 略过；仅双督军无标记只 row0。
//   · EDGE：SOR43 直调 null/已死锚点 zero-effect declined1；直调友方 chosen ⇒ ta30 不筛只打 chosen、row1 enemyUnits 滤光相邻友方；残骸作锚点照打；同局连打两张累计；
//           DA47/TAU55 无目标（敌方督军已死且无部队）自然出牌仍扣费 Exec1 Steps2 Applied0 Declined1 零状态零 RNG；SW54 双督军已死+无部队零目标；SW54 同局连打两张累计。
//   · NEG ：v9 走关键词入口 / 部队与旧 lane 走战术入口 / 邻形卡全 false 零计数零状态零 RNG；运行期投影漂移逐格（trigger 行/36 格/damage/buffs/heal/mana/summon 注入）⇒ Drift+1 整卡回落；
//           truth 漂移逐格（整卡/ability 头/两行载荷/筛选）⇒ false 零计数零 Drift；每例恢复后再认领。
// ⚠️ 离屏 ownerprobe 绿只是内环快测；Unity Editor L1 / 全量由主对话权威复跑。仅 Editor 实现级，不是验收。
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using RuleEngine;

public static class B502_AtomTacticDamageRows_Assert
{
    const string Tag = "B502ATOMDMG";
    const int SeedBase = 502000;
    const string Lane = "tactic_body_damage_rows";
    const string Dam = "FixedDamage";
    const string DamPair = "FixedDamage+FixedDamage";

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

    // 期望表（ordinal 排序 = DA47, SOR43, SW54, TAU55）
    static readonly string[] ExpectedIds = { "DA47", "SOR43", "SW54", "TAU55" };
    static readonly int[][] ExpectedAmounts =
    {
        new[] { 3, 1 },   // DA47：飞行 3 → 其余 1
        new[] { 3, 3 },   // SOR43：点定 3 → 相邻 3
        new[] { 3, 2 },   // SW54：全体 3 → 带 huntMark 敌方督军/部队再加 2
        new[] { 2, 4 },   // TAU55：无 markerlight 2 → 带 markerlight 4
    };
    static readonly string[][] ExpectedShapes =
    {
        new[] { "ta10_enemy_hmr_trait390_include", "ta10_enemy_hmr_trait390_exclude" },     // DA47
        new[] { "ta30_chosen", "ta110_adjacent_enemy_hmr" },                                // SOR43
        new[] { "ta10_all_units_hmr", "ta10_enemy_hm_trait1260_include" },                  // SW54
        new[] { "ta10_enemy_hmr_trait1170_exclude", "ta10_enemy_hmr_trait1170_include" },   // TAU55
    };
    static readonly int[] ExpectedTargeted = { 0, 1, 0, 0 };
    static readonly int[] ExpectedCost = { 3, 4, 4, 4 };
    // 规则卡机读 canon（truth 未漂移的对照；与 ExpectedIds 同序）
    static readonly string[,] ExpectedCanon =
    {
        {
            "chosenAbility=10;damage=maxDamage=3;minDamage=3;targetCriteria=enemyUnits=1;includeHero=1;includeMinions=1;includeRemnants=1;targetsAffected=10;traitsFilter=390",
            "chosenAbility=10;damage=maxDamage=1;minDamage=1;targetCriteria=enemyUnits=1;excludeTrait=1;includeHero=1;includeMinions=1;includeRemnants=1;targetsAffected=10;traitsFilter=390",
        },   // DA47
        {
            "chosenAbility=10;damage=maxDamage=3;minDamage=3;targetCriteria=targetsAffected=30",
            "chosenAbility=10;damage=maxDamage=3;minDamage=3;targetCriteria=enemyUnits=1;includeHero=1;includeMinions=1;includeRemnants=1;targetsAffected=110",
        },   // SOR43
        {
            "chosenAbility=10;damage=maxDamage=3;minDamage=3;targetCriteria=enemyUnits=1;friendlyUnits=1;includeHero=1;includeMinions=1;includeRemnants=1;targetsAffected=10",
            "chosenAbility=10;damage=maxDamage=2;minDamage=2;targetCriteria=enemyUnits=1;includeHero=1;includeMinions=1;targetsAffected=10;traitsFilter=1260",
        },   // SW54
        {
            "chosenAbility=10;damage=maxDamage=2;minDamage=2;targetCriteria=enemyUnits=1;excludeTrait=1;includeHero=1;includeMinions=1;includeRemnants=1;targetsAffected=10;traitsFilter=1170",
            "chosenAbility=10;damage=maxDamage=4;minDamage=4;targetCriteria=enemyUnits=1;includeHero=1;includeMinions=1;includeRemnants=1;targetsAffected=10;traitsFilter=1170",
        },   // TAU55
    };

    // ==================================================================================================
    //  夹具（全部 id 带 B502_ 前缀；棋盘格位按「连续无洞」：左翼内侧=3→2→1→0，右翼内侧=5→6→7→8）
    // ==================================================================================================
    static CardDef Get(List<CardDef> pool, string id)
    {
        if (pool == null) return null;
        for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].Id == id) return pool[i];
        return null;
    }
    static CardDef Pad(int p, int i) { return new CardDef("B502_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0); }
    static CardDef Hero(string id) { return new CardDef(id, id, "hero", "", null, "Test", 0, 0, 30, 0, null, subtype: "Warlord"); }
    static CardDef FakeUnit(string id, int attack, int health) { return new CardDef(id, id, "unit", "", "common", "Test", 1, attack, health, 1, null, subtype: "Infantry"); }

    static BattleContext Ctx(List<CardDef> pool, int seed)
    {
        var ctx = RuleCore.NewBattle(new List<CardDef> { Hero("B502_HERO0") }, new List<CardDef> { Hero("B502_HERO1") }, seed: seed, shuffle: false, cardPool: pool);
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
            if (s.Length > 230) s = s.Substring(0, 230);
            sb.Append(" || E").Append(i).Append(' ').Append(s);
        }
        return sb.ToString();
    }
    static string St(UnitState u, string tag = null)
    {
        if (u == null) return "null";
        return (tag != null ? tag + "=" : "") + u.Name + " hp=" + u.Health + "/" + u.MaxHealth + " alive=" + u.IsAlive + " rem=" + u.IsRemnant
            + " atk=" + u.Attack + " rng=" + u.RangedAttack + " arm=" + u.Armor;
    }
    static string Sig(BattleContext ctx, params UnitState[] us)
    {
        var sb = new StringBuilder();
        sb.Append(St(ctx.Players[0].Warlord, "H0")).Append(" || ").Append(St(ctx.Players[1].Warlord, "H1"));
        for (int i = 0; i < us.Length; i++) sb.Append(" || ").Append(us[i] == null ? "null" : St(us[i]));
        return sb.ToString();
    }
    static int PlayCardFromHand(BattleContext ctx, CardDef card, int targetSlot)
    {
        if (ctx == null || card == null) return -999;
        ctx.Players[0].Hand.Add(ctx.NewInstance(card));
        int idx = ctx.Players[0].Hand.Count - 1;
        int code = RuleCore.PlayCard(ctx, 0, idx, targetSlot, out int placed);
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
        var v9 = new List<string>(); int v9Rows = 0;
        var gen = new List<string>(); int genRows = 0;
        var v6 = new List<string>(); var v7 = new List<string>(); var v8 = new List<string>();
        for (int i = 0; i < pool.Count; i++)
        {
            var c = pool[i]; if (c == null) continue;
            var s9 = RuleCore.StructuredAtomTacticDamageRowsSnapshotForTest(c);
            if (s9 != null && s9.Length == 1 && s9[0] != null && s9[0].Lane == Lane) { v9.Add(c.Id); v9Rows += s9[0].StepKinds != null ? s9[0].StepKinds.Length : 0; }
            var sg = RuleCore.StructuredAtomSnapshotForTest(c);
            if (sg != null && sg.Length == 1 && sg[0] != null) { gen.Add(c.Id); genRows += sg[0].StepKinds != null ? sg[0].StepKinds.Length : 0; }
            if (RuleCore.StructuredAtomOwnsBuffOnlyTacticForTest(c)) v6.Add(c.Id);
            if (RuleCore.StructuredAtomOwnsTimedBuffTacticForTest(c)) v7.Add(c.Id);
            if (RuleCore.StructuredAtomOwnsUnitAddTraitKeywordForTest(c)) v8.Add(c.Id);
        }
        v9.Sort(StringComparer.Ordinal); gen.Sort(StringComparer.Ordinal); v6.Sort(StringComparer.Ordinal); v7.Sort(StringComparer.Ordinal); v8.Sort(StringComparer.Ordinal);
        string got9 = string.Join(",", v9.ToArray()); string want9 = string.Join(",", ExpectedIds);
        R.Ok(v9.Count == 4 && got9 == want9, "data.v9Scan.exact4", "got=" + got9 + " want=" + want9);
        R.Ok(v9.Count == 4 && v9Rows == 8, "data.v9Scan.fourCardsEightRows", "cards=" + v9.Count + " rows=" + v9Rows);
        string gotGen = string.Join(",", gen.ToArray());
        R.Ok(gen.Count == 18 && genRows == 25 && gotGen == "AM25,AM29,AM32,AM42,AM6,AM74,ASH45,BL73,EC25,EC5,EC7,GOF98,GSC11,GSC28,GSC9,SOR21,SOR32,TL44", "data.genericSnapshot.stillV1ToV5_18cards25rows", "got=" + gotGen + " rows=" + genRows);
        string got6 = string.Join(",", v6.ToArray()); string got7 = string.Join(",", v7.ToArray()); string got8 = string.Join(",", v8.ToArray());
        R.Ok(v6.Count == 6 && got6 == "AM45,AM50,GOF72,SOR40,TAU73,UM33", "data.v6Snapshot.stillOldSixCards", "got=" + got6);
        R.Ok(v7.Count == 6 && got7 == "DA50,GOF101,SAU44,TAU43,TAU74,e01e8e933ad574b44bce5473ae486667", "data.v7Snapshot.stillOldSixCards", "got=" + got7);
        R.Ok(v8.Count == 2 && got8 == "GSC69,SOR27", "data.v8Snapshot.stillOldTwoCards", "got=" + got8);
        R.Ok(Drift == 0 && ZeroCounts(), "data.scan.noDriftNoCounts", Counters());

        for (int k = 0; k < ExpectedIds.Length; k++)
        {
            string id = ExpectedIds[k]; var c = Get(pool, id);
            R.Ok(c != null, "data." + id + ".present", c == null ? "null" : c.Name);
            if (c == null) continue;
            var snaps = RuleCore.StructuredAtomTacticDamageRowsSnapshotForTest(c);
            var s = snaps != null && snaps.Length == 1 ? snaps[0] : null;
            bool head = s != null && s.CardId == id && s.Lane == Lane && s.Atom == DamPair && s.Keyword == null && s.TriggerNumber == 0 && s.Amount == ExpectedAmounts[k][0] && !string.IsNullOrEmpty(s.Name);
            R.Ok(head, "data." + id + ".snapshot.head", s == null ? "null" : s.CardId + "/" + s.Lane + "/" + s.Atom + "/kw=" + (s.Keyword ?? "null") + "/trig=" + s.TriggerNumber + "/amount=" + s.Amount);
            bool kinds = s != null && s.StepKinds != null && s.StepKinds.Length == 2 && s.StepKinds[0] == Dam && s.StepKinds[1] == Dam;
            R.Ok(kinds, "data." + id + ".snapshot.twoFixedDamageSteps", s == null || s.StepKinds == null ? "null" : string.Join("+", s.StepKinds));
            bool amts = s != null && s.StepAmounts != null && s.StepAmounts.Length == 2 && s.StepAmounts[0] == ExpectedAmounts[k][0] && s.StepAmounts[1] == ExpectedAmounts[k][1];
            R.Ok(amts, "data." + id + ".snapshot.stepAmountsByRow", s == null || s.StepAmounts == null ? "null" : Arr(s.StepAmounts));
            bool shapes = s != null && s.StepTargetShapes != null && s.StepTargetShapes.Length == 2 && s.StepTargetShapes[0] == ExpectedShapes[k][0] && s.StepTargetShapes[1] == ExpectedShapes[k][1];
            R.Ok(shapes, "data." + id + ".snapshot.targetShapesByRow", s == null || s.StepTargetShapes == null ? "null" : string.Join(" | ", s.StepTargetShapes));
            bool zeros = s != null && s.StepExpiry != null && s.StepExpiry.Length == 2 && s.StepExpiry[0] == 0 && s.StepExpiry[1] == 0
                && s.StepMelee != null && s.StepMelee.Length == 2 && s.StepMelee[0] == 0 && s.StepMelee[1] == 0
                && s.StepRanged != null && s.StepRanged.Length == 2 && s.StepRanged[0] == 0 && s.StepRanged[1] == 0
                && s.StepArmour != null && s.StepArmour.Length == 2 && s.StepArmour[0] == 0 && s.StepArmour[1] == 0
                && s.StepHealth != null && s.StepHealth.Length == 2 && s.StepHealth[0] == 0 && s.StepHealth[1] == 0
                && s.StepTraits != null && s.StepTraits.Length == 2 && s.StepTraits[0] == 0 && s.StepTraits[1] == 0
                && s.StepTraitValues != null && s.StepTraitValues.Length == 2 && s.StepTraitValues[0] == 0 && s.StepTraitValues[1] == 0
                && s.StepDormantMelee != null && s.StepDormantMelee.Length == 2 && s.StepDormantMelee[0] == 0 && s.StepDormantMelee[1] == 0
                && s.StepDormantRanged != null && s.StepDormantRanged.Length == 2 && s.StepDormantRanged[0] == 0 && s.StepDormantRanged[1] == 0;
            R.Ok(zeros, "data." + id + ".snapshot.noBuffStatsTraitExpiryOnAnyStep", s == null ? "null" : "expiry=" + Arr(s.StepExpiry) + " melee=" + Arr(s.StepMelee) + " traits=" + Arr(s.StepTraits));
            R.Ok(RuleCore.StructuredAtomOwnsTacticDamageRowsForTest(c), "data." + id + ".ownsV9", "owns v9 lane");
            R.Ok(!RuleCore.StructuredAtomOwnsTacticBodyForTest(c) && !RuleCore.StructuredAtomOwnsBuffOthersTacticForTest(c) && !RuleCore.StructuredAtomOwnsDamageStunTa90TacticForTest(c) && !RuleCore.StructuredAtomOwnsBuffOnlyTacticForTest(c) && !RuleCore.StructuredAtomOwnsTimedBuffTacticForTest(c) && !RuleCore.StructuredAtomOwnsFriendlyAddStatsKeywordForTest(c) && !RuleCore.StructuredAtomOwnsUnitAddTraitKeywordForTest(c), "data." + id + ".notAnyOldForTestPredicate", "old predicates must stay on old sets");
            R.Ok(!RuleCore.StructuredAtomOwnsKeywordForTest(c, "regiment") && !RuleCore.StructuredAtomOwnsKeywordForTest(c, "ambush") && RuleCore.StructuredAtomKeywordForCardForTest(c) == null, "data." + id + ".notKeywordLane", "tactic must not be keyword lane");
            var s6 = RuleCore.StructuredAtomBuffOnlySnapshotForTest(c); var s7 = RuleCore.StructuredAtomBuffOnlyTimedSnapshotForTest(c); var s8 = RuleCore.StructuredAtomUnitAddTraitSnapshotForTest(c);
            R.Ok(RuleCore.StructuredAtomSnapshotForTest(c).Length == 0 && (s6 == null || s6.Length == 0) && (s7 == null || s7.Length == 0) && (s8 == null || s8.Length == 0), "data." + id + ".onlyV9SnapshotSurface", "generic/v6/v7/v8 surfaces must stay empty for v9");
            var tc = CardAbilitiesTruth.Find(id);
            var ab = tc != null && tc.abilities != null && tc.abilities.Length == 1 ? tc.abilities[0] : null;
            var lg0 = ab != null && ab.logic != null && ab.logic.Length == 2 ? ab.logic[0] : null;
            var lg1 = ab != null && ab.logic != null && ab.logic.Length == 2 ? ab.logic[1] : null;
            string c0 = lg0 != null ? RuleCore.StructuredGatedTraitLogicCanonForTest(lg0) : null;
            string c1 = lg1 != null ? RuleCore.StructuredGatedTraitLogicCanonForTest(lg1) : null;
            R.Ok(c0 == ExpectedCanon[k, 0] && c1 == ExpectedCanon[k, 1] && RuleCore.StructuredGatedTraitGateCanonForTest(ab) == null, "data." + id + ".truthCanonExact", "c0=[" + (c0 ?? "null") + "] c1=[" + (c1 ?? "null") + "]");
            bool truthHead = tc != null && ab != null && ab.trigger == 0 && ab.triggerValue == 0 && ab.priority == 0 && ab.abilityContext == 0 && ab.randomAbilityChoice == 0
                && lg0 != null && lg1 != null && lg0.chosenAbility == 10 && lg1.chosenAbility == 10
                && lg0.damage != null && lg0.damage.minDamage == ExpectedAmounts[k][0] && lg0.damage.minDamage == lg0.damage.maxDamage && lg0.damage.damageType == 0 && lg0.damage.valueOptions == 0
                && lg1.damage != null && lg1.damage.minDamage == ExpectedAmounts[k][1] && lg1.damage.minDamage == lg1.damage.maxDamage && lg1.damage.damageType == 0 && lg1.damage.valueOptions == 0;
            R.Ok(truthHead, "data." + id + ".truth.abilityHeadAndFixedDamageRows", tc == null ? "null" : "targeted=" + tc.targeted + " rows=" + (ab == null || ab.logic == null ? -1 : ab.logic.Length));
            R.Ok(tc != null && tc.targeted == ExpectedTargeted[k] && c != null && c.Targeted == ExpectedTargeted[k] && tc.cardType == 20 && tc.hasActiveAbility == 0 && tc.hasAlternativeAbility == 0 && c.CardType == 20 && !c.IsUnit, "data." + id + ".truthAndRuntime.targetedCardType", tc == null ? "null" : "truth.targeted=" + tc.targeted + " runtime.Targeted=" + c.Targeted);
        }
        R.Ok(Exec == 0 && Steps == 0 && Applied == 0 && Stunned == 0 && Buffed == 0 && Declined == 0 && Drift == 0, "data.snapshotOnly.noExecutionNoDrift", Counters());

        // 旧 lane / 邻形 / 其它 owner 卡：均不归 v9（⛔ 不翻旧账）
        string[] notOurs = { "AM45", "AM50", "GOF72", "SOR40", "TAU73", "UM33", "DA50", "GOF101", "SAU44", "TAU43", "TAU74", "e01e8e933ad574b44bce5473ae486667", "SOR27", "GSC69",
            "TL44", "GOF98", "AM74", "EC7", "BL73", "AM42", "ASH45", "AM25", "EC25", "GSC9", "AM29", "AM32", "EC5", "GSC11", "SOR21", "SOR32", "GSC28",
            "GOF100", "UM42", "TL45", "SOR46", "GOF38", "BL42", "AM53", "TL31", "UM41", "GSC43", "TAU49", "ASH39", "TAU45", "ASH63", "SAU43", "GOF36", "GOF43",
            "GOF52", "SW56", "GSC45", "ASH50", "TAU42", "GOF60", "DA24", "AM67", "UM72", "SW33", "GSC72", "ASH21", "EC29", "DA41", "UM54", "SW61" };
        for (int i = 0; i < notOurs.Length; i++)
        {
            var c = Get(pool, notOurs[i]);
            var s9 = c == null ? null : RuleCore.StructuredAtomTacticDamageRowsSnapshotForTest(c);
            R.Ok(c != null && !RuleCore.StructuredAtomOwnsTacticDamageRowsForTest(c) && (s9 == null || s9.Length == 0), "data.notV9." + notOurs[i], c == null ? "missing" : "must not own v9");
        }
        R.Ok(Drift == 0 && ZeroCounts(), "data.notOursScan.noDriftNoCounts", Counters());
        ResetMine();
    }

    // ==================================================================================================
    //  POS（真手牌自然 PlayCard）
    // ==================================================================================================
    static void PosSor43Mid(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 1);
        var e1 = PlaceReady(ctx, 1, 1, FakeUnit("B502_S1_E1", 1, 20));
        var e2 = PlaceReady(ctx, 1, 2, FakeUnit("B502_S1_E2", 1, 20));
        var e3 = PlaceReady(ctx, 1, 3, FakeUnit("B502_S1_E3", 1, 20));
        var e5 = PlaceReady(ctx, 1, 5, FakeUnit("B502_S1_E5", 1, 20));
        var m2 = PlaceReady(ctx, 0, 2, FakeUnit("B502_S1_M2", 1, 20));
        var m3 = PlaceReady(ctx, 0, 3, FakeUnit("B502_S1_M3", 1, 20));
        var h0 = ctx.Players[0].Warlord; var h1 = ctx.Players[1].Warlord;
        if (e1 == null || e2 == null || e3 == null || e5 == null || m2 == null || m3 == null) { R.Ok(false, "pos.SOR43.mid.setup", "null"); return; }
        int h00 = h0.Health, h10 = h1.Health, e0 = ctx.Players[0].Energy, ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count;
        int code = PlayCardFromHand(ctx, Get(pool, "SOR43"), 2);
        R.Ok(code == RuleCodes.OK, "pos.SOR43.mid.playCode.OK", "code=" + code + " " + Tail(ctx, ev0));
        R.Ok(e2.Health == 17 && e2.IsAlive, "pos.SOR43.mid.chosenTakes3", St(e2));
        R.Ok(e1.Health == 17 && e1.IsAlive, "pos.SOR43.mid.leftAdjacentTakes3", St(e1));
        R.Ok(e3.Health == 17 && e3.IsAlive, "pos.SOR43.mid.rightAdjacentTakes3", St(e3));
        R.Ok(e5.Health == 20 && m2.Health == 20 && m3.Health == 20 && h00 == h0.Health && h10 == h1.Health, "pos.SOR43.mid.nonAdjacentOwnSameSlotHeroesUntouched", St(e5) + " | " + St(m2) + " | " + St(m3) + " | " + St(h0) + " | " + St(h1));
        R.Ok(ctx.Players[0].Energy == e0 - 4, "pos.SOR43.mid.energyPaid4", "energy " + e0 + "→" + ctx.Players[0].Energy);
        R.Ok(Exec == 1 && Steps == 2 && Applied == 3 && Stunned == 0 && Buffed == 0 && Declined == 0 && Drift == 0, "pos.SOR43.mid.counters.exec1_steps2_applied3", Counters());
        R.Ok(ctx.RandomNumbersIndex == ri0, "pos.SOR43.mid.zeroRng", "rng " + ri0 + "→" + ctx.RandomNumbersIndex);
        int i0 = LogIdx(ctx, ev0, "原子引擎[FixedDamage]·SOR43·step0"); int i1 = LogIdx(ctx, ev0, "原子引擎[FixedDamage]·SOR43·step1"); int iE = LogIdx(ctx, ev0, "原子引擎[FixedDamage+FixedDamage]·SOR43·tactic");
        R.Ok(i0 >= 0 && i1 > i0 && iE > i1 && CountLog(ctx, ev0, "原子引擎[") == 3, "pos.SOR43.mid.logs.step0_step1_summaryOnly", "i0=" + i0 + " i1=" + i1 + " iE=" + iE + " atomLines=" + CountLog(ctx, ev0, "原子引擎[") + " " + Tail(ctx, ev0));
        string L0 = LogAt(ctx, i0), L1 = LogAt(ctx, i1), LE = LogAt(ctx, iE);
        R.Ok(L0.IndexOf("固定 3 点", StringComparison.Ordinal) >= 0 && L0.IndexOf("ta30_chosen", StringComparison.Ordinal) >= 0 && L0.IndexOf("命中 1/1", StringComparison.Ordinal) >= 0 && L0.IndexOf("B502_S1_E2", StringComparison.Ordinal) >= 0, "pos.SOR43.mid.log.step0.chosen3", L0);
        R.Ok(L1.IndexOf("固定 3 点", StringComparison.Ordinal) >= 0 && L1.IndexOf("ta110_adjacent_enemy_hmr", StringComparison.Ordinal) >= 0 && L1.IndexOf("命中 2/2", StringComparison.Ordinal) >= 0 && L1.IndexOf("B502_S1_E1", StringComparison.Ordinal) >= 0 && L1.IndexOf("B502_S1_E3", StringComparison.Ordinal) >= 0, "pos.SOR43.mid.log.step1.adjacentOuterThenInner", L1);
        R.Ok(L1.IndexOf("B502_S1_E1", StringComparison.Ordinal) < L1.IndexOf("B502_S1_E3", StringComparison.Ordinal), "pos.SOR43.mid.log.step1.orderOuterBeforeInner", L1);
        R.Ok(LE.IndexOf("damageHits=3", StringComparison.Ordinal) >= 0 && LE.IndexOf("2 步", StringComparison.Ordinal) >= 0, "pos.SOR43.mid.log.summary.damageHits3", LE);
        R.Ok(CountLog(ctx, ev0, "结构化·SOR43") == 0 && CountLog(ctx, ev0, "给了 1 个目标") == 0, "pos.SOR43.mid.oldTextPathNotRun", Tail(ctx, ev0));
    }

    static void PosSor43InnerAnchorHeroRemnant(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 2);
        var anchor = PlaceReady(ctx, 1, 3, FakeUnit("B502_S2_ANCHOR", 1, 10));       // 贴督军（左翼最内）
        var outer = PlaceReady(ctx, 1, 2, FakeUnit("B502_S2_OUTERREM", 1, 10)); outer.IsRemnant = true;   // 外侧邻 = 残骸
        var far = PlaceReady(ctx, 1, 1, FakeUnit("B502_S2_FAR", 1, 10));
        var r5 = PlaceReady(ctx, 1, 5, FakeUnit("B502_S2_R5", 1, 10));
        var own = PlaceReady(ctx, 0, 3, FakeUnit("B502_S2_OWN", 1, 10));
        if (anchor == null || outer == null || far == null || r5 == null || own == null) { R.Ok(false, "pos.SOR43.inner.setup", "null"); return; }
        var h0 = ctx.Players[0].Warlord; var h1 = ctx.Players[1].Warlord;
        int h00 = h0.Health, h10 = h1.Health, e0 = ctx.Players[0].Energy, ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count;
        int code = PlayCardFromHand(ctx, Get(pool, "SOR43"), 3);
        R.Ok(code == RuleCodes.OK, "pos.SOR43.inner.playCode.OK", "code=" + code + " " + Tail(ctx, ev0));
        R.Ok(anchor.Health == 7 && anchor.IsAlive, "pos.SOR43.inner.anchorTakes3", St(anchor));
        R.Ok(outer.Health == 7 && outer.IsAlive && outer.IsRemnant, "pos.SOR43.inner.outerRemnantAdjacentTakes3", St(outer));
        R.Ok(h1.Health == h10 - 3 && h1.IsAlive, "pos.SOR43.inner.enemyWarlordIsInnerAdjacentTakes3", "hero1 " + h10 + "→" + h1.Health);
        R.Ok(far.Health == 10 && r5.Health == 10 && own.Health == 10 && h0.Health == h00, "pos.SOR43.inner.farOtherWingOwnFriendlyHeroUntouched", St(far) + " | " + St(r5) + " | " + St(own) + " | " + St(h0));
        R.Ok(ctx.Players[0].Energy == e0 - 4, "pos.SOR43.inner.energyPaid4", "energy " + e0 + "→" + ctx.Players[0].Energy);
        R.Ok(Exec == 1 && Steps == 2 && Applied == 3 && Declined == 0 && Drift == 0 && Stunned == 0 && Buffed == 0 && ctx.RandomNumbersIndex == ri0, "pos.SOR43.inner.counters.exec1_steps2_applied3.rng0", Counters() + " rng=" + ctx.RandomNumbersIndex + "/" + ri0);
        int i1 = LogIdx(ctx, ev0, "原子引擎[FixedDamage]·SOR43·step1"); string L1 = LogAt(ctx, i1);
        R.Ok(i1 >= 0 && L1.IndexOf("命中 2/2", StringComparison.Ordinal) >= 0 && L1.IndexOf("B502_S2_OUTERREM", StringComparison.Ordinal) >= 0 && L1.IndexOf("B502_S2_OUTERREM", StringComparison.Ordinal) < L1.IndexOf("B502_HERO1", StringComparison.Ordinal) && L1.IndexOf("残骸", StringComparison.Ordinal) >= 0 && L1.IndexOf("slot=4", StringComparison.Ordinal) >= 0, "pos.SOR43.inner.log.step1.outerRemnantThenEnemyHero", L1);
        R.Ok(CountLog(ctx, ev0, "原子引擎[") == 3 && LogAt(ctx, LogIdx(ctx, ev0, "原子引擎[FixedDamage+FixedDamage]·SOR43·tactic")).IndexOf("damageHits=3", StringComparison.Ordinal) >= 0, "pos.SOR43.inner.logs.threeLines.damageHits3", Tail(ctx, ev0));
    }

    static void PosSor43HeroAnchor(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 3);
        var l3 = PlaceReady(ctx, 1, 3, FakeUnit("B502_S3_L3", 1, 10));
        var r5 = PlaceReady(ctx, 1, 5, FakeUnit("B502_S3_R5", 1, 10));
        var r6 = PlaceReady(ctx, 1, 6, FakeUnit("B502_S3_R6", 1, 10));
        if (l3 == null || r5 == null || r6 == null) { R.Ok(false, "pos.SOR43.hero.setup", "null"); return; }
        var h0 = ctx.Players[0].Warlord; var h1 = ctx.Players[1].Warlord;
        int h00 = h0.Health, h10 = h1.Health, ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count;
        int code = PlayCardFromHand(ctx, Get(pool, "SOR43"), BoardSpec.WarlordSlot);
        R.Ok(code == RuleCodes.OK, "pos.SOR43.hero.playCode.OK", "code=" + code + " " + Tail(ctx, ev0));
        R.Ok(h1.Health == h10 - 3 && h1.IsAlive, "pos.SOR43.hero.enemyWarlordChosenTakes3", "hero1 " + h10 + "→" + h1.Health);
        R.Ok(l3.Health == 7 && l3.IsAlive, "pos.SOR43.hero.leftInnerUnitAdjacentTakes3", St(l3));
        R.Ok(r5.Health == 7 && r5.IsAlive, "pos.SOR43.hero.rightInnerUnitAdjacentTakes3", St(r5));
        R.Ok(r6.Health == 10 && h0.Health == h00, "pos.SOR43.hero.rightOuterAndOwnHeroUntouched", St(r6) + " | " + St(h0));
        R.Ok(Exec == 1 && Steps == 2 && Applied == 3 && Declined == 0 && Drift == 0 && ctx.RandomNumbersIndex == ri0, "pos.SOR43.hero.counters.exec1_steps2_applied3.rng0", Counters());
        int i1 = LogIdx(ctx, ev0, "原子引擎[FixedDamage]·SOR43·step1"); string L1 = LogAt(ctx, i1);
        R.Ok(i1 >= 0 && L1.IndexOf("命中 2/2", StringComparison.Ordinal) >= 0 && L1.IndexOf("B502_S3_L3", StringComparison.Ordinal) >= 0 && L1.IndexOf("B502_S3_R5", StringComparison.Ordinal) >= 0 && L1.IndexOf("B502_S3_L3", StringComparison.Ordinal) < L1.IndexOf("B502_S3_R5", StringComparison.Ordinal) && L1.IndexOf("B502_S3_R6", StringComparison.Ordinal) < 0, "pos.SOR43.hero.log.step1.leftInnerThenRightInner", L1);
        R.Ok(CountLog(ctx, ev0, "原子引擎[") == 3 && LogAt(ctx, LogIdx(ctx, ev0, "原子引擎[FixedDamage+FixedDamage]·SOR43·tactic")).IndexOf("damageHits=3", StringComparison.Ordinal) >= 0, "pos.SOR43.hero.log.summary.damageHits3", Tail(ctx, ev0));
    }

    static void PosSor43LethalAnchor(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 4);
        var anchor = PlaceReady(ctx, 1, 3, FakeUnit("B502_S4_ANCHOR", 1, 3));
        var outer = PlaceReady(ctx, 1, 2, FakeUnit("B502_S4_OUTER", 1, 10));
        var far = PlaceReady(ctx, 1, 1, FakeUnit("B502_S4_FAR", 1, 10));
        if (anchor == null || outer == null || far == null) { R.Ok(false, "pos.SOR43.lethal.setup", "null"); return; }
        var h1 = ctx.Players[1].Warlord; int h10 = h1.Health, ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count;
        int code = PlayCardFromHand(ctx, Get(pool, "SOR43"), 3);
        R.Ok(code == RuleCodes.OK, "pos.SOR43.lethal.playCode.OK", "code=" + code + " " + Tail(ctx, ev0));
        R.Ok(anchor.Health <= 0 && !anchor.IsAlive, "pos.SOR43.lethal.chosenDiesInRow0", St(anchor));
        R.Ok(outer.Health == 7 && outer.IsAlive, "pos.SOR43.lethal.outerNeighbourStillTakes3AfterAnchorDies", St(outer));
        R.Ok(h1.Health == h10 - 3 && h1.IsAlive, "pos.SOR43.lethal.enemyHeroStillTakes3AfterAnchorDies", "hero1 " + h10 + "→" + h1.Health);
        R.Ok(far.Health == 10, "pos.SOR43.lethal.farUnitUntouched", St(far));
        R.Ok(Exec == 1 && Steps == 2 && Applied == 3 && Declined == 0 && Drift == 0 && ctx.RandomNumbersIndex == ri0, "pos.SOR43.lethal.counters.exec1_steps2_applied3", Counters());
        string L0 = LogAt(ctx, LogIdx(ctx, ev0, "原子引擎[FixedDamage]·SOR43·step0")); string L1 = LogAt(ctx, LogIdx(ctx, ev0, "原子引擎[FixedDamage]·SOR43·step1")); string LE = LogAt(ctx, LogIdx(ctx, ev0, "原子引擎[FixedDamage+FixedDamage]·SOR43·tactic"));
        R.Ok(L0.IndexOf("命中 1/1", StringComparison.Ordinal) >= 0 && L0.IndexOf("HP 3→0", StringComparison.Ordinal) >= 0 && L0.IndexOf("☠", StringComparison.Ordinal) >= 0, "pos.SOR43.lethal.log.step0.anchor3to0Dead", L0);
        R.Ok(L1.IndexOf("命中 2/2", StringComparison.Ordinal) >= 0 && L1.IndexOf("B502_S4_OUTER", StringComparison.Ordinal) >= 0 && L1.IndexOf("B502_S4_ANCHOR", StringComparison.Ordinal) < 0, "pos.SOR43.lethal.log.step1.onlyLivingNeighbours", L1);
        R.Ok(LE.IndexOf("damageHits=3", StringComparison.Ordinal) >= 0 && CountLog(ctx, ev0, "原子引擎[") == 3, "pos.SOR43.lethal.log.summary.damageHits3", LE);
    }

    static void PosDa47Mixed(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 11);
        var eFly = PlaceReady(ctx, 1, 3, FakeUnit("B502_D1_FLY", 1, 10)); eFly.AddKeyword("flying", 1);
        var ePlain = PlaceReady(ctx, 1, 2, FakeUnit("B502_D1_PLAIN", 1, 10));
        var eRem = PlaceReady(ctx, 1, 1, FakeUnit("B502_D1_REM", 1, 10)); eRem.IsRemnant = true;
        var eFlyRem = PlaceReady(ctx, 1, 0, FakeUnit("B502_D1_FLYREM", 1, 10)); eFlyRem.IsRemnant = true; eFlyRem.AddKeyword("flying", 1);
        var eRightPlain = PlaceReady(ctx, 1, 5, FakeUnit("B502_D1_R5", 1, 10));
        var ownFly = PlaceReady(ctx, 0, 3, FakeUnit("B502_D1_OWNFLY", 1, 10)); ownFly.AddKeyword("flying", 1);
        var ownFlyRem = PlaceReady(ctx, 0, 2, FakeUnit("B502_D1_OWNFLYREM", 1, 10)); ownFlyRem.IsRemnant = true; ownFlyRem.AddKeyword("flying", 1);
        var h0 = ctx.Players[0].Warlord; var h1 = ctx.Players[1].Warlord; h0.AddKeyword("flying", 1); h1.AddKeyword("flying", 1);
        if (eFly == null || ePlain == null || eRem == null || eFlyRem == null || eRightPlain == null || ownFly == null || ownFlyRem == null) { R.Ok(false, "pos.DA47.mixed.setup", "null"); return; }
        int h00 = h0.Health, h10 = h1.Health, e0 = ctx.Players[0].Energy, ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count;
        int code = PlayCardFromHand(ctx, Get(pool, "DA47"), -1);
        R.Ok(code == RuleCodes.OK, "pos.DA47.mixed.playCode.OK", "code=" + code + " " + Tail(ctx, ev0));
        R.Ok(h1.Health == h10 - 3 && h1.IsAlive && h1.Has("flying"), "pos.DA47.mixed.flyingEnemyWarlordTakes3Only", "hero1 " + h10 + "→" + h1.Health);
        R.Ok(eFly.Health == 7 && eFly.IsAlive, "pos.DA47.mixed.flyingMinionTakes3Only", St(eFly));
        R.Ok(eFlyRem.Health == 7 && eFlyRem.IsAlive && eFlyRem.IsRemnant, "pos.DA47.mixed.flyingRemnantTakes3Only", St(eFlyRem));
        R.Ok(ePlain.Health == 9 && ePlain.IsAlive, "pos.DA47.mixed.nonFlyingMinionTakes1Only", St(ePlain));
        R.Ok(eRem.Health == 9 && eRem.IsAlive && eRem.IsRemnant, "pos.DA47.mixed.nonFlyingRemnantTakes1Only", St(eRem));
        R.Ok(eRightPlain.Health == 9 && eRightPlain.IsAlive, "pos.DA47.mixed.rightWingNonFlyingTakes1Only", St(eRightPlain));
        R.Ok(ownFly.Health == 10 && ownFlyRem.Health == 10 && h0.Health == h00, "pos.DA47.mixed.friendlyFlyingMinionRemnantWarlordUntouched", St(ownFly) + " | " + St(ownFlyRem) + " | " + St(h0));
        R.Ok(ctx.Players[0].Energy == e0 - 3, "pos.DA47.mixed.energyPaid3", "energy " + e0 + "→" + ctx.Players[0].Energy);
        R.Ok(Exec == 1 && Steps == 2 && Applied == 6 && Stunned == 0 && Buffed == 0 && Declined == 0 && Drift == 0, "pos.DA47.mixed.counters.exec1_steps2_applied6", Counters());
        R.Ok(ctx.RandomNumbersIndex == ri0, "pos.DA47.mixed.zeroRng", "rng " + ri0 + "→" + ctx.RandomNumbersIndex);
        int i0 = LogIdx(ctx, ev0, "原子引擎[FixedDamage]·DA47·step0"); int i1 = LogIdx(ctx, ev0, "原子引擎[FixedDamage]·DA47·step1"); int iE = LogIdx(ctx, ev0, "原子引擎[FixedDamage+FixedDamage]·DA47·tactic");
        string L0 = LogAt(ctx, i0), L1 = LogAt(ctx, i1), LE = LogAt(ctx, iE);
        R.Ok(i0 >= 0 && i0 < i1 && i1 < iE && CountLog(ctx, ev0, "原子引擎[") == 3, "pos.DA47.mixed.logs.step0_then_step1_then_summary", "i0=" + i0 + " i1=" + i1 + " iE=" + iE + " " + Tail(ctx, ev0));
        R.Ok(L0.IndexOf("固定 3 点", StringComparison.Ordinal) >= 0 && L0.IndexOf("ta10_enemy_hmr_trait390_include", StringComparison.Ordinal) >= 0 && L0.IndexOf("命中 3/3", StringComparison.Ordinal) >= 0 && L0.IndexOf("B502_D1_FLYREM", StringComparison.Ordinal) >= 0 && L0.IndexOf("B502_D1_FLY(", StringComparison.Ordinal) >= 0 && L0.IndexOf("B502_HERO1", StringComparison.Ordinal) >= 0 && L0.IndexOf("B502_D1_PLAIN", StringComparison.Ordinal) < 0 && L0.IndexOf("B502_D1_REM", StringComparison.Ordinal) < 0 && L0.IndexOf("B502_D1_OWNFLY", StringComparison.Ordinal) < 0, "pos.DA47.mixed.log.step0.flying3", L0);
        R.Ok(L1.IndexOf("固定 1 点", StringComparison.Ordinal) >= 0 && L1.IndexOf("ta10_enemy_hmr_trait390_exclude", StringComparison.Ordinal) >= 0 && L1.IndexOf("命中 3/3", StringComparison.Ordinal) >= 0 && L1.IndexOf("B502_D1_PLAIN", StringComparison.Ordinal) >= 0 && L1.IndexOf("B502_D1_REM", StringComparison.Ordinal) >= 0 && L1.IndexOf("B502_D1_R5", StringComparison.Ordinal) >= 0 && L1.IndexOf("B502_D1_FLY", StringComparison.Ordinal) < 0 && L1.IndexOf("B502_D1_OWNFLY", StringComparison.Ordinal) < 0, "pos.DA47.mixed.log.step1.nonFlyingEnemies1", L1);
        R.Ok(LE.IndexOf("damageHits=6", StringComparison.Ordinal) >= 0 && CountLog(ctx, ev0, "结构化·DA47") == 0 && CountLog(ctx, ev0, "给了 1 个目标") == 0, "pos.DA47.mixed.log.summary.damageHits6.oldPathNotRun", LE);
    }

    static void PosDa47NoFlying(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 12);
        var plain = PlaceReady(ctx, 1, 3, FakeUnit("B502_D2_PLAIN", 1, 5));
        var rem = PlaceReady(ctx, 1, 2, FakeUnit("B502_D2_REM", 1, 5)); rem.IsRemnant = true;
        if (plain == null || rem == null) { R.Ok(false, "pos.DA47.noFlying.setup", "null"); return; }
        var h1 = ctx.Players[1].Warlord; int h10 = h1.Health, ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count;
        int code = PlayCardFromHand(ctx, Get(pool, "DA47"), -1);
        R.Ok(code == RuleCodes.OK && h1.Health == h10 - 1 && plain.Health == 4 && rem.Health == 4 && !h1.Has("flying"), "pos.DA47.noFlying.allEnemiesTake1ViaRow1Only", "code=" + code + " hero1 " + h10 + "→" + h1.Health + " | " + St(plain) + " | " + St(rem));
        R.Ok(Exec == 1 && Steps == 2 && Applied == 3 && Declined == 0 && Drift == 0 && ctx.RandomNumbersIndex == ri0, "pos.DA47.noFlying.counters.applied3.row0EmptyRow1Three", Counters());
        string L0 = LogAt(ctx, LogIdx(ctx, ev0, "原子引擎[FixedDamage]·DA47·step0")); string L1 = LogAt(ctx, LogIdx(ctx, ev0, "原子引擎[FixedDamage]·DA47·step1")); string LE = LogAt(ctx, LogIdx(ctx, ev0, "原子引擎[FixedDamage+FixedDamage]·DA47·tactic"));
        R.Ok(L0.IndexOf("命中 0/0", StringComparison.Ordinal) >= 0 && L1.IndexOf("命中 3/3", StringComparison.Ordinal) >= 0 && L1.IndexOf("固定 1 点", StringComparison.Ordinal) >= 0 && LE.IndexOf("damageHits=3", StringComparison.Ordinal) >= 0 && CountLog(ctx, ev0, "原子引擎[") == 3, "pos.DA47.noFlying.logs.row0Empty.row1Three.hitsAreNotDamageSum", L0 + " || " + L1 + " || " + LE);
    }

    static void PosTau55Mixed(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 21);
        var mL = PlaceReady(ctx, 1, 3, FakeUnit("B502_T1_ML", 1, 10)); mL.AddKeyword("markerlight", 1);
        var plain = PlaceReady(ctx, 1, 2, FakeUnit("B502_T1_PLAIN", 1, 10));
        var mRem = PlaceReady(ctx, 1, 1, FakeUnit("B502_T1_MLREM", 1, 10)); mRem.IsRemnant = true; mRem.AddKeyword("markerlight", 1);
        var mLStack = PlaceReady(ctx, 1, 0, FakeUnit("B502_T1_MLSTACK", 1, 10)); mLStack.AddKeyword("markerlight", 1); mLStack.AddKeyword("markerlight", 1);
        var rightPlain = PlaceReady(ctx, 1, 5, FakeUnit("B502_T1_R5PLAIN", 1, 10));
        var ownM = PlaceReady(ctx, 0, 3, FakeUnit("B502_T1_OWNML", 1, 10)); ownM.AddKeyword("markerlight", 1);
        var h0 = ctx.Players[0].Warlord; var h1 = ctx.Players[1].Warlord; h1.AddKeyword("markerlight", 1);
        if (mL == null || plain == null || mRem == null || mLStack == null || rightPlain == null || ownM == null) { R.Ok(false, "pos.TAU55.mixed.setup", "null"); return; }
        int h00 = h0.Health, h10 = h1.Health, e0 = ctx.Players[0].Energy, ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count;
        int code = PlayCardFromHand(ctx, Get(pool, "TAU55"), -1);
        R.Ok(code == RuleCodes.OK, "pos.TAU55.mixed.playCode.OK", "code=" + code + " " + Tail(ctx, ev0));
        R.Ok(h1.Health == h10 - 4 && h1.IsAlive && h1.Has("markerlight"), "pos.TAU55.mixed.markerlightEnemyWarlordTakes4OnlyNot6", "hero1 " + h10 + "→" + h1.Health);
        R.Ok(mL.Health == 6 && mL.IsAlive, "pos.TAU55.mixed.markerlightMinionTakes4OnlyNot6", St(mL));
        R.Ok(mRem.Health == 6 && mRem.IsAlive && mRem.IsRemnant, "pos.TAU55.mixed.markerlightRemnantTakes4Only", St(mRem));
        R.Ok(mLStack.KwValue("markerlight") == 2 && mLStack.Health == 6 && mLStack.IsAlive, "pos.TAU55.mixed.stackedMarkerlightStillTakes4Once", St(mLStack) + " kw=" + mLStack.KwValue("markerlight"));
        R.Ok(plain.Health == 8 && plain.IsAlive, "pos.TAU55.mixed.plainMinionTakes2Only", St(plain));
        R.Ok(rightPlain.Health == 8 && rightPlain.IsAlive, "pos.TAU55.mixed.rightWingPlainMinionTakes2Only", St(rightPlain));
        R.Ok(ownM.Health == 10 && h0.Health == h00, "pos.TAU55.mixed.friendlyMarkerlightMinionAndOwnWarlordUntouched", St(ownM) + " | " + St(h0));
        R.Ok(ctx.Players[0].Energy == e0 - 4, "pos.TAU55.mixed.energyPaid4", "energy " + e0 + "→" + ctx.Players[0].Energy);
        R.Ok(Exec == 1 && Steps == 2 && Applied == 6 && Stunned == 0 && Buffed == 0 && Declined == 0 && Drift == 0, "pos.TAU55.mixed.counters.exec1_steps2_applied6", Counters());
        R.Ok(ctx.RandomNumbersIndex == ri0, "pos.TAU55.mixed.zeroRng", "rng " + ri0 + "→" + ctx.RandomNumbersIndex);
        int i0 = LogIdx(ctx, ev0, "原子引擎[FixedDamage]·TAU55·step0"); int i1 = LogIdx(ctx, ev0, "原子引擎[FixedDamage]·TAU55·step1"); int iE = LogIdx(ctx, ev0, "原子引擎[FixedDamage+FixedDamage]·TAU55·tactic");
        string L0 = LogAt(ctx, i0), L1 = LogAt(ctx, i1), LE = LogAt(ctx, iE);
        R.Ok(i0 >= 0 && i0 < i1 && i1 < iE && CountLog(ctx, ev0, "原子引擎[") == 3, "pos.TAU55.mixed.logs.step0_exclude_then_step1_include_then_summary", "i0=" + i0 + " i1=" + i1 + " iE=" + iE + " " + Tail(ctx, ev0));
        R.Ok(L0.IndexOf("固定 2 点", StringComparison.Ordinal) >= 0 && L0.IndexOf("ta10_enemy_hmr_trait1170_exclude", StringComparison.Ordinal) >= 0 && L0.IndexOf("命中 2/2", StringComparison.Ordinal) >= 0 && L0.IndexOf("B502_T1_ML", StringComparison.Ordinal) < 0 && L0.IndexOf("B502_HERO1", StringComparison.Ordinal) < 0 && L0.IndexOf("B502_T1_PLAIN", StringComparison.Ordinal) >= 0 && L0.IndexOf("B502_T1_R5PLAIN", StringComparison.Ordinal) >= 0, "pos.TAU55.mixed.log.step0.excludeRowOnlyNonMarkerlight2", L0);
        R.Ok(L1.IndexOf("固定 4 点", StringComparison.Ordinal) >= 0 && L1.IndexOf("ta10_enemy_hmr_trait1170_include", StringComparison.Ordinal) >= 0 && L1.IndexOf("命中 4/4", StringComparison.Ordinal) >= 0 && L1.IndexOf("B502_HERO1", StringComparison.Ordinal) >= 0 && L1.IndexOf("B502_T1_ML(", StringComparison.Ordinal) >= 0 && L1.IndexOf("B502_T1_MLREM", StringComparison.Ordinal) >= 0 && L1.IndexOf("B502_T1_MLSTACK", StringComparison.Ordinal) >= 0 && L1.IndexOf("B502_T1_PLAIN", StringComparison.Ordinal) < 0 && L1.IndexOf("B502_T1_OWNML", StringComparison.Ordinal) < 0, "pos.TAU55.mixed.log.step1.includeRowMarkerlight4", L1);
        R.Ok(LE.IndexOf("damageHits=6", StringComparison.Ordinal) >= 0 && CountLog(ctx, ev0, "结构化·TAU55") == 0 && CountLog(ctx, ev0, "给了 1 个目标") == 0, "pos.TAU55.mixed.log.summary.damageHits6.oldPathNotRun", LE);
    }

    static void PosTau55PlainOnly(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 22);
        var plain = PlaceReady(ctx, 1, 3, FakeUnit("B502_T2_PLAIN", 1, 10));
        if (plain == null) { R.Ok(false, "pos.TAU55.plainOnly.setup", "null"); return; }
        var h1 = ctx.Players[1].Warlord; int h10 = h1.Health, ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count;
        int code = PlayCardFromHand(ctx, Get(pool, "TAU55"), -1);
        R.Ok(code == RuleCodes.OK && h1.Health == h10 - 2 && plain.Health == 8 && !h1.Has("markerlight"), "pos.TAU55.plainOnly.unmarkedHeroAndMinionTake2ViaRow0Only", "code=" + code + " hero1 " + h10 + "→" + h1.Health + " | " + St(plain));
        R.Ok(Exec == 1 && Steps == 2 && Applied == 2 && Declined == 0 && Drift == 0 && ctx.RandomNumbersIndex == ri0, "pos.TAU55.plainOnly.appliedCountsHits2.notDamageSum4", Counters());
        string L0 = LogAt(ctx, LogIdx(ctx, ev0, "原子引擎[FixedDamage]·TAU55·step0")); string L1 = LogAt(ctx, LogIdx(ctx, ev0, "原子引擎[FixedDamage]·TAU55·step1")); string LE = LogAt(ctx, LogIdx(ctx, ev0, "原子引擎[FixedDamage+FixedDamage]·TAU55·tactic"));
        R.Ok(L0.IndexOf("命中 2/2", StringComparison.Ordinal) >= 0 && L1.IndexOf("命中 0/0", StringComparison.Ordinal) >= 0 && LE.IndexOf("damageHits=2", StringComparison.Ordinal) >= 0 && CountLog(ctx, ev0, "原子引擎[") == 3, "pos.TAU55.plainOnly.logs.applied2_damageHits2", L0 + " || " + L1 + " || " + LE);
    }

    static void PosSw54Mixed(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 31);
        var h0 = ctx.Players[0].Warlord; var h1 = ctx.Players[1].Warlord; h1.AddKeyword("huntmark", 1);
        var m3 = PlaceReady(ctx, 0, 3, FakeUnit("B502_W1_M3", 1, 12));
        var m2 = PlaceReady(ctx, 0, 2, FakeUnit("B502_W1_M2", 1, 12));
        var fRem = PlaceReady(ctx, 0, 1, FakeUnit("B502_W1_FREM", 1, 8)); fRem.IsRemnant = true;
        var fHunt = PlaceReady(ctx, 0, 5, FakeUnit("B502_W1_FHUNT", 1, 12)); fHunt.AddKeyword("huntmark", 1);
        var eMarked = PlaceReady(ctx, 1, 3, FakeUnit("B502_W1_EMARKED", 1, 12)); eMarked.AddKeyword("huntmark", 1); eMarked.AddKeyword("huntmark", 1);
        var ePlain = PlaceReady(ctx, 1, 2, FakeUnit("B502_W1_EPLAIN", 1, 12));
        var eRem = PlaceReady(ctx, 1, 1, FakeUnit("B502_W1_EREM", 1, 8)); eRem.IsRemnant = true; eRem.AddKeyword("huntmark", 1);
        if (m3 == null || m2 == null || fRem == null || fHunt == null || eMarked == null || ePlain == null || eRem == null) { R.Ok(false, "pos.SW54.mixed.setup", "null"); return; }
        int h00 = h0.Health, h10 = h1.Health, e0 = ctx.Players[0].Energy, ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count;
        int code = PlayCardFromHand(ctx, Get(pool, "SW54"), -1);
        R.Ok(code == RuleCodes.OK, "pos.SW54.mixed.playCode.OK", "code=" + code + " " + Tail(ctx, ev0));
        R.Ok(h0.Health == h00 - 3 && h0.IsAlive, "pos.SW54.mixed.friendlyWarlordTakesRow0Three", "hero0 " + h00 + "→" + h0.Health);
        R.Ok(m3.Health == 9 && m2.Health == 9 && m3.IsAlive && m2.IsAlive, "pos.SW54.mixed.friendlyMinionsTakeRow0Three", St(m3) + " | " + St(m2));
        R.Ok(fRem.Health == 5 && fRem.IsAlive && fRem.IsRemnant, "pos.SW54.mixed.friendlyRemnantTakesRow0Three", St(fRem));
        R.Ok(fHunt.Health == 9 && fHunt.IsAlive && fHunt.Has("huntmark") && fHunt.KwValue("huntmark") == 1, "pos.SW54.mixed.friendlyHuntMarkTakes3NoExtra", St(fHunt));
        R.Ok(h1.Health == h10 - 5 && h1.IsAlive && h1.Has("huntmark"), "pos.SW54.mixed.enemyHuntMarkWarlordTakes3Plus2Cumulative5", "hero1 " + h10 + "→" + h1.Health);
        R.Ok(eMarked.Health == 7 && eMarked.IsAlive && eMarked.KwValue("huntmark") == 2, "pos.SW54.mixed.enemyHuntMarkMinionTakes5OnceDespiteStack2", St(eMarked) + " kw=" + eMarked.KwValue("huntmark"));
        R.Ok(ePlain.Health == 9 && ePlain.IsAlive, "pos.SW54.mixed.enemyUnmarkedMinionTakes3Only", St(ePlain));
        R.Ok(eRem.Health == 5 && eRem.IsAlive && eRem.IsRemnant && eRem.Has("huntmark"), "pos.SW54.mixed.huntMarkRemnantTakesRow0ThreeOnly", St(eRem));
        R.Ok(ctx.Players[0].Energy == e0 - 4, "pos.SW54.mixed.energyPaid4", "energy " + e0 + "→" + ctx.Players[0].Energy);
        R.Ok(Exec == 1 && Steps == 2 && Applied == 11 && Stunned == 0 && Buffed == 0 && Declined == 0 && Drift == 0, "pos.SW54.mixed.counters.exec1_steps2_applied11", Counters());
        R.Ok(ctx.RandomNumbersIndex == ri0, "pos.SW54.mixed.zeroRng", "rng " + ri0 + "→" + ctx.RandomNumbersIndex);
        int i0 = LogIdx(ctx, ev0, "原子引擎[FixedDamage]·SW54·step0"); int i1 = LogIdx(ctx, ev0, "原子引擎[FixedDamage]·SW54·step1"); int iE = LogIdx(ctx, ev0, "原子引擎[FixedDamage+FixedDamage]·SW54·tactic");
        string L0 = LogAt(ctx, i0), L1 = LogAt(ctx, i1), LE = LogAt(ctx, iE);
        R.Ok(i0 >= 0 && i0 < i1 && i1 < iE && CountLog(ctx, ev0, "原子引擎[") == 3, "pos.SW54.mixed.logs.step0_allUnits_then_step1_markedEnemies_then_summary", "i0=" + i0 + " i1=" + i1 + " iE=" + iE + " " + Tail(ctx, ev0));
        R.Ok(L0.IndexOf("固定 3 点", StringComparison.Ordinal) >= 0 && L0.IndexOf("ta10_all_units_hmr", StringComparison.Ordinal) >= 0 && L0.IndexOf("命中 9/9", StringComparison.Ordinal) >= 0 && L0.IndexOf("B502_W1_FREM", StringComparison.Ordinal) >= 0 && L0.IndexOf("B502_W1_EREM", StringComparison.Ordinal) >= 0 && L0.IndexOf("B502_W1_FHUNT", StringComparison.Ordinal) >= 0, "pos.SW54.mixed.log.step0.bothSidesAllNine", L0);
        R.Ok(L1.IndexOf("固定 2 点", StringComparison.Ordinal) >= 0 && L1.IndexOf("ta10_enemy_hm_trait1260_include", StringComparison.Ordinal) >= 0 && L1.IndexOf("命中 2/2", StringComparison.Ordinal) >= 0 && L1.IndexOf("B502_HERO1", StringComparison.Ordinal) >= 0 && L1.IndexOf("B502_W1_EMARKED", StringComparison.Ordinal) >= 0 && L1.IndexOf("B502_W1_EREM", StringComparison.Ordinal) < 0 && L1.IndexOf("B502_W1_EPLAIN", StringComparison.Ordinal) < 0 && L1.IndexOf("B502_W1_FHUNT", StringComparison.Ordinal) < 0 && L1.IndexOf("B502_W1_M3", StringComparison.Ordinal) < 0, "pos.SW54.mixed.log.step1.onlyMarkedEnemyHeroMinions", L1);
        R.Ok(LE.IndexOf("damageHits=11", StringComparison.Ordinal) >= 0 && CountLog(ctx, ev0, "结构化·SW54") == 0 && CountLog(ctx, ev0, "给了 1 个目标") == 0, "pos.SW54.mixed.log.summary.damageHits11.oldPathNotRun", LE);
    }

    static void PosSw54LethalMarked(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 32);
        var eDead = PlaceReady(ctx, 1, 3, FakeUnit("B502_W2_EDEAD", 1, 3)); eDead.AddKeyword("huntmark", 1);
        var eAlive = PlaceReady(ctx, 1, 2, FakeUnit("B502_W2_EALIVE", 1, 12)); eAlive.AddKeyword("huntmark", 1);
        var ePlain = PlaceReady(ctx, 1, 1, FakeUnit("B502_W2_EPLAIN", 1, 10));
        if (eDead == null || eAlive == null || ePlain == null) { R.Ok(false, "pos.SW54.lethal.setup", "null"); return; }
        var h0 = ctx.Players[0].Warlord; var h1 = ctx.Players[1].Warlord; int h00 = h0.Health, h10 = h1.Health, ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count;
        int code = PlayCardFromHand(ctx, Get(pool, "SW54"), -1);
        R.Ok(code == RuleCodes.OK, "pos.SW54.lethal.playCode.OK", "code=" + code + " " + Tail(ctx, ev0));
        R.Ok(eDead.Health <= 0 && !eDead.IsAlive, "pos.SW54.lethal.markedEnemyDiesInRow0", St(eDead));
        R.Ok(eAlive.Health == 7 && eAlive.IsAlive, "pos.SW54.lethal.survivingMarkedEnemyTakes3Then2", St(eAlive));
        R.Ok(ePlain.Health == 7 && ePlain.IsAlive, "pos.SW54.lethal.unmarkedEnemyTakes3Only", St(ePlain));
        R.Ok(Exec == 1 && Steps == 2 && Applied == 6 && Stunned == 0 && Buffed == 0 && Declined == 0 && Drift == 0, "pos.SW54.lethal.counters.exec1_steps2_applied6", Counters());
        R.Ok(ctx.RandomNumbersIndex == ri0, "pos.SW54.lethal.zeroRng", "rng " + ri0 + "→" + ctx.RandomNumbersIndex);
        int i0 = LogIdx(ctx, ev0, "原子引擎[FixedDamage]·SW54·step0"); int i1 = LogIdx(ctx, ev0, "原子引擎[FixedDamage]·SW54·step1"); int iE = LogIdx(ctx, ev0, "原子引擎[FixedDamage+FixedDamage]·SW54·tactic");
        string L0 = LogAt(ctx, i0), L1 = LogAt(ctx, i1), LE = LogAt(ctx, iE);
        R.Ok(i0 >= 0 && i0 < i1 && i1 < iE && CountLog(ctx, ev0, "原子引擎[") == 3, "pos.SW54.lethal.logs.threeAtomLines", "i0=" + i0 + " i1=" + i1 + " iE=" + iE + " " + Tail(ctx, ev0));
        R.Ok(L0.IndexOf("命中 5/5", StringComparison.Ordinal) >= 0 && L0.IndexOf("B502_W2_EDEAD", StringComparison.Ordinal) >= 0 && L0.IndexOf("HP 3→0", StringComparison.Ordinal) >= 0 && L0.IndexOf("B502_HERO0", StringComparison.Ordinal) >= 0 && L0.IndexOf("B502_HERO1", StringComparison.Ordinal) >= 0, "pos.SW54.lethal.log.step0.fiveHitsInclBothHeroesAndDeadMarked", L0);
        R.Ok(L1.IndexOf("命中 1/2", StringComparison.Ordinal) >= 0 && L1.IndexOf("B502_W2_EDEAD", StringComparison.Ordinal) >= 0 && L1.IndexOf("已死/已离场略过", StringComparison.Ordinal) >= 0 && L1.IndexOf("B502_W2_EALIVE", StringComparison.Ordinal) >= 0 && L1.IndexOf("B502_W2_EPLAIN", StringComparison.Ordinal) < 0, "pos.SW54.lethal.log.step1.deadMarkedSkipped.livingMarkedHit", L1);
        R.Ok(LE.IndexOf("damageHits=6", StringComparison.Ordinal) >= 0 && LE.IndexOf("2 步", StringComparison.Ordinal) >= 0, "pos.SW54.lethal.log.summary.damageHits6", LE);
    }

    static void PosSw54HeroesOnly(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 33);
        var h0 = ctx.Players[0].Warlord; var h1 = ctx.Players[1].Warlord;
        int h00 = h0.Health, h10 = h1.Health, e0 = ctx.Players[0].Energy, ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count;
        int code = PlayCardFromHand(ctx, Get(pool, "SW54"), -1);
        R.Ok(code == RuleCodes.OK, "pos.SW54.heroesOnly.playCode.OK", "code=" + code + " " + Tail(ctx, ev0));
        R.Ok(h0.Health == h00 - 3 && h1.Health == h10 - 3 && h0.IsAlive && h1.IsAlive, "pos.SW54.heroesOnly.bothWarlordsTake3ThroughOwnRow0", "hero0 " + h00 + "→" + h0.Health + " hero1 " + h10 + "→" + h1.Health);
        R.Ok(ctx.Players[0].Energy == e0 - 4 && ctx.RandomNumbersIndex == ri0, "pos.SW54.heroesOnly.energyPaid4.zeroRng", "energy " + e0 + "→" + ctx.Players[0].Energy + " rng=" + ctx.RandomNumbersIndex + "/" + ri0);
        R.Ok(Exec == 1 && Steps == 2 && Applied == 2 && Declined == 0 && Drift == 0 && Stunned == 0 && Buffed == 0, "pos.SW54.heroesOnly.counters.applied2_row1EmptyNotDeclined", Counters());
        string L0 = LogAt(ctx, LogIdx(ctx, ev0, "原子引擎[FixedDamage]·SW54·step0")); string L1 = LogAt(ctx, LogIdx(ctx, ev0, "原子引擎[FixedDamage]·SW54·step1")); string LE = LogAt(ctx, LogIdx(ctx, ev0, "原子引擎[FixedDamage+FixedDamage]·SW54·tactic"));
        R.Ok(L0.IndexOf("命中 2/2", StringComparison.Ordinal) >= 0 && L1.IndexOf("命中 0/0", StringComparison.Ordinal) >= 0 && LE.IndexOf("damageHits=2", StringComparison.Ordinal) >= 0 && CountLog(ctx, ev0, "原子引擎[") == 3, "pos.SW54.heroesOnly.logs.row0Hits2_row1Zero_total2_declined0", L0 + " || " + L1 + " || " + LE);
    }
    // ==================================================================================================
    //  EDGE
    // ==================================================================================================
    static void EdgeSor43DirectNull(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 101);
        var e3 = PlaceReady(ctx, 1, 3, FakeUnit("B502_E1_E3", 1, 10));
        var e2 = PlaceReady(ctx, 1, 2, FakeUnit("B502_E1_E2", 1, 10));
        var e1 = PlaceReady(ctx, 1, 1, FakeUnit("B502_E1_E1", 1, 10));
        if (e3 == null || e2 == null || e1 == null) { R.Ok(false, "edge.SOR43.null.setup", "null"); return; }
        string before = Sig(ctx, e3, e2, e1); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; int fired;
        bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "SOR43"), null, out fired);
        R.Ok(claimed && fired == 0, "edge.SOR43.nullChosen.claimedFired0", "claimed=" + claimed + " fired=" + fired);
        R.Ok(Exec == 1 && Steps == 2 && Applied == 0 && Stunned == 0 && Buffed == 0 && Declined == 1 && Drift == 0, "edge.SOR43.nullChosen.counters.exec1_steps2_applied0_declined1", Counters());
        R.Ok(Sig(ctx, e3, e2, e1) == before && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[") == 3, "edge.SOR43.nullChosen.zeroStateZeroRng.threeAtomLogLines", "rng=" + ctx.RandomNumbersIndex + "/" + ri0 + " " + Tail(ctx, ev0));
        string L0 = LogAt(ctx, LogIdx(ctx, ev0, "原子引擎[FixedDamage]·SOR43·step0")); string L1 = LogAt(ctx, LogIdx(ctx, ev0, "原子引擎[FixedDamage]·SOR43·step1")); string LE = LogAt(ctx, LogIdx(ctx, ev0, "原子引擎[FixedDamage+FixedDamage]·SOR43·tactic"));
        R.Ok(L0.IndexOf("命中 0/0", StringComparison.Ordinal) >= 0 && L1.IndexOf("命中 0/0", StringComparison.Ordinal) >= 0 && LE.IndexOf("damageHits=0", StringComparison.Ordinal) >= 0, "edge.SOR43.nullChosen.logs.bothRowsEmpty.damageHits0", L0 + " || " + L1 + " || " + LE);
    }

    static void EdgeSor43DirectDeadChosen(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 102);
        var left = PlaceReady(ctx, 1, 3, FakeUnit("B502_E2_LEFT", 1, 10));
        var dead = PlaceReady(ctx, 1, 2, FakeUnit("B502_E2_DEAD", 1, 10)); dead.Health = 0;
        var right = PlaceReady(ctx, 1, 1, FakeUnit("B502_E2_RIGHT", 1, 10));
        if (left == null || dead == null || right == null) { R.Ok(false, "edge.SOR43.dead.setup", "null"); return; }
        string before = Sig(ctx, left, dead, right); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; int fired;
        bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "SOR43"), dead, out fired);
        R.Ok(claimed && fired == 0, "edge.SOR43.deadChosen.claimedFired0", "claimed=" + claimed + " fired=" + fired);
        R.Ok(Exec == 1 && Steps == 2 && Applied == 0 && Stunned == 0 && Buffed == 0 && Declined == 1 && Drift == 0, "edge.SOR43.deadChosen.counters.exec1_steps2_applied0_declined1", Counters());
        R.Ok(Sig(ctx, left, dead, right) == before && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[") == 3, "edge.SOR43.deadChosen.zeroStateZeroRng", "rng=" + ctx.RandomNumbersIndex + "/" + ri0 + " " + Tail(ctx, ev0));
        string L0 = LogAt(ctx, LogIdx(ctx, ev0, "原子引擎[FixedDamage]·SOR43·step0")); string L1 = LogAt(ctx, LogIdx(ctx, ev0, "原子引擎[FixedDamage]·SOR43·step1")); string LE = LogAt(ctx, LogIdx(ctx, ev0, "原子引擎[FixedDamage+FixedDamage]·SOR43·tactic"));
        R.Ok(L0.IndexOf("命中 0/1", StringComparison.Ordinal) >= 0 && L0.IndexOf("已死/已离场略过", StringComparison.Ordinal) >= 0 && L1.IndexOf("命中 0/0", StringComparison.Ordinal) >= 0 && LE.IndexOf("damageHits=0", StringComparison.Ordinal) >= 0, "edge.SOR43.deadChosen.logs.row0SkipsDead.row1NoAnchor.adjacentUntouched", L0 + " || " + L1 + " || " + LE);
    }

    static void EdgeSor43DirectFriendlyChosen(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 103);
        var m3 = PlaceReady(ctx, 0, 3, FakeUnit("B502_E3_FRIENDLY_CHOSEN", 1, 10));
        var m2 = PlaceReady(ctx, 0, 2, FakeUnit("B502_E3_FRIENDLY_OUTER", 1, 10));
        var e3 = PlaceReady(ctx, 1, 3, FakeUnit("B502_E3_ENEMY_OPPOSITE", 1, 10));
        if (m3 == null || m2 == null || e3 == null) { R.Ok(false, "edge.SOR43.friendly.setup", "null"); return; }
        var h0 = ctx.Players[0].Warlord; var h1 = ctx.Players[1].Warlord; int h00 = h0.Health, h10 = h1.Health, ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; int fired;
        bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "SOR43"), m3, out fired);
        R.Ok(claimed && fired == 1, "edge.SOR43.friendlyChosen.directEntryTa30Unfiltered.claimedFired1", "claimed=" + claimed + " fired=" + fired);
        R.Ok(m3.Health == 7 && m3.IsAlive, "edge.SOR43.friendlyChosen.ta30ChosenItselfTakes3", St(m3));
        R.Ok(m2.Health == 10 && h0.Health == h00 && h10 == h1.Health && e3.Health == 10, "edge.SOR43.friendlyChosen.row1EnemyOnlyFilterRejectsFriendlyNeighboursAndOwnHero", St(m2) + " | " + St(h0) + " | " + St(h1) + " | " + St(e3));
        R.Ok(Exec == 1 && Steps == 2 && Applied == 1 && Stunned == 0 && Buffed == 0 && Declined == 0 && Drift == 0 && ctx.RandomNumbersIndex == ri0, "edge.SOR43.friendlyChosen.counters.exec1_steps2_applied1", Counters());
        string L0 = LogAt(ctx, LogIdx(ctx, ev0, "原子引擎[FixedDamage]·SOR43·step0")); string L1 = LogAt(ctx, LogIdx(ctx, ev0, "原子引擎[FixedDamage]·SOR43·step1")); string LE = LogAt(ctx, LogIdx(ctx, ev0, "原子引擎[FixedDamage+FixedDamage]·SOR43·tactic"));
        R.Ok(L0.IndexOf("命中 1/1", StringComparison.Ordinal) >= 0 && L1.IndexOf("命中 0/0", StringComparison.Ordinal) >= 0 && LE.IndexOf("damageHits=1", StringComparison.Ordinal) >= 0 && CountLog(ctx, ev0, "原子引擎[") == 3, "edge.SOR43.friendlyChosen.logs.row0Hit1.row1Empty", L0 + " || " + L1 + " || " + LE);
    }

    static void EdgeSor43RemnantAnchor(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 104);
        var left = PlaceReady(ctx, 1, 3, FakeUnit("B502_E4_LEFT", 1, 10));
        var anchor = PlaceReady(ctx, 1, 2, FakeUnit("B502_E4_REMANCHOR", 1, 10)); anchor.IsRemnant = true;
        var right = PlaceReady(ctx, 1, 1, FakeUnit("B502_E4_RIGHT", 1, 10));
        if (left == null || anchor == null || right == null) { R.Ok(false, "edge.SOR43.remAnchor.setup", "null"); return; }
        var h1 = ctx.Players[1].Warlord; int h10 = h1.Health, ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count;
        int code = PlayCardFromHand(ctx, Get(pool, "SOR43"), 2);
        R.Ok(code == RuleCodes.OK && anchor.Health == 7 && anchor.IsAlive && anchor.IsRemnant, "edge.SOR43.remnantAnchor.naturalPlayHitsRemnantAnchor3", "code=" + code + " " + St(anchor));
        R.Ok(left.Health == 7 && right.Health == 7 && left.IsAlive && right.IsAlive && h1.Health == h10, "edge.SOR43.remnantAnchor.bothFlankingUnitsTake3.heroNotAdjacentToMiddleAnchor", St(left) + " | " + St(right) + " | " + St(h1));
        R.Ok(Exec == 1 && Steps == 2 && Applied == 3 && Declined == 0 && Drift == 0 && ctx.RandomNumbersIndex == ri0, "edge.SOR43.remnantAnchor.counters.exec1_steps2_applied3", Counters());
        string L0 = LogAt(ctx, LogIdx(ctx, ev0, "原子引擎[FixedDamage]·SOR43·step0")); string L1 = LogAt(ctx, LogIdx(ctx, ev0, "原子引擎[FixedDamage]·SOR43·step1")); string LE = LogAt(ctx, LogIdx(ctx, ev0, "原子引擎[FixedDamage+FixedDamage]·SOR43·tactic"));
        R.Ok(L0.IndexOf("命中 1/1", StringComparison.Ordinal) >= 0 && L0.IndexOf("B502_E4_REMANCHOR", StringComparison.Ordinal) >= 0 && L0.IndexOf("残骸", StringComparison.Ordinal) >= 0 && L1.IndexOf("命中 2/2", StringComparison.Ordinal) >= 0 && L1.IndexOf("B502_E4_REMANCHOR", StringComparison.Ordinal) < 0 && LE.IndexOf("damageHits=3", StringComparison.Ordinal) >= 0 && CountLog(ctx, ev0, "原子引擎[") == 3, "edge.SOR43.remnantAnchor.logs.anchorRow0Only.notInOwnAdjacency", L0 + " || " + L1 + " || " + LE);
    }

    static void EdgeSor43RepeatCast(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 105);
        var e3 = PlaceReady(ctx, 1, 3, FakeUnit("B502_E5_E3", 1, 20));
        var e2 = PlaceReady(ctx, 1, 2, FakeUnit("B502_E5_ANCHOR", 1, 20));
        var e1 = PlaceReady(ctx, 1, 1, FakeUnit("B502_E5_E1", 1, 20));
        if (e3 == null || e2 == null || e1 == null) { R.Ok(false, "edge.SOR43.repeat.setup", "null"); return; }
        var h0 = ctx.Players[0].Warlord; var h1 = ctx.Players[1].Warlord; int h00 = h0.Health, h10 = h1.Health, ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count;
        int c1 = PlayCardFromHand(ctx, Get(pool, "SOR43"), 2);
        R.Ok(c1 == RuleCodes.OK && e3.Health == 17 && e2.Health == 17 && e1.Health == 17 && Exec == 1 && Steps == 2 && Applied == 3 && ctx.Players[0].Energy == 16 && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[") == 3, "edge.SOR43.repeat.cast1.threeUnitsTo17.counters1_2_3.energy16", St(e3) + " | " + St(e2) + " | " + St(e1) + " " + Counters());
        int ev1 = ctx.Events.Count;
        int c2 = PlayCardFromHand(ctx, Get(pool, "SOR43"), 2);
        R.Ok(c2 == RuleCodes.OK && e3.Health == 14 && e2.Health == 14 && e1.Health == 14 && h0.Health == h00 && h1.Health == h10, "edge.SOR43.repeat.cast2.threeUnitsTo14.heroesUntouched", St(e3) + " | " + St(e2) + " | " + St(e1) + " | " + St(h0) + " | " + St(h1));
        R.Ok(Exec == 2 && Steps == 4 && Applied == 6 && Stunned == 0 && Buffed == 0 && Declined == 0 && Drift == 0 && ctx.Players[0].Energy == 12 && ctx.RandomNumbersIndex == ri0, "edge.SOR43.repeat.cumulativeCounters.exec2_steps4_applied6.energy12.rng0", Counters() + " energy=" + ctx.Players[0].Energy + " rng=" + ctx.RandomNumbersIndex);
        string LE = LogAt(ctx, LogIdx(ctx, ev1, "原子引擎[FixedDamage+FixedDamage]·SOR43·tactic"));
        R.Ok(CountLog(ctx, ev0, "原子引擎[") == 6 && CountLog(ctx, ev1, "原子引擎[") == 3 && LE.IndexOf("damageHits=3", StringComparison.Ordinal) >= 0 && LE.IndexOf("executions=2", StringComparison.Ordinal) >= 0 && LE.IndexOf("applied=6", StringComparison.Ordinal) >= 0, "edge.SOR43.repeat.logs.secondCastSummaryCountersCumulative", LE);
    }

    static void EdgeZeroTargets(OwnerAssertReporter R, List<CardDef> pool, string id, int seed, int cost)
    {
        ResetMine();
        var ctx = Ctx(pool, seed);
        var own = PlaceReady(ctx, 0, 3, FakeUnit("B502_EZ_OWN_" + id, 1, 10));
        if (own == null) { R.Ok(false, "edge." + id + ".zeroTargets.setup", "null"); return; }
        ctx.Players[1].Warlord.Health = 0;      // 敌方督军已死 + 无任何敌方部队/残骸 ⇒ ta10 两行池皆空
        string before = Sig(ctx, own); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, e0 = ctx.Players[0].Energy;
        int code = PlayCardFromHand(ctx, Get(pool, id), -1);
        R.Ok(code == RuleCodes.OK, "edge." + id + ".zeroTargets.playCode.OK", "code=" + code + " " + Tail(ctx, ev0));
        R.Ok(Sig(ctx, own) == before && ctx.RandomNumbersIndex == ri0, "edge." + id + ".zeroTargets.zeroStateChange.zeroRng", "rng=" + ctx.RandomNumbersIndex + "/" + ri0 + " " + Sig(ctx, own));
        R.Ok(ctx.Players[0].Energy == e0 - cost, "edge." + id + ".zeroTargets.costStillPaid" + cost, "energy " + e0 + "→" + ctx.Players[0].Energy);
        R.Ok(Exec == 1 && Steps == 2 && Applied == 0 && Stunned == 0 && Buffed == 0 && Declined == 1 && Drift == 0, "edge." + id + ".zeroTargets.claimedCounted.exec1_steps2_applied0_declined1", Counters());
        string L0 = LogAt(ctx, LogIdx(ctx, ev0, "原子引擎[FixedDamage]·" + id + "·step0")); string L1 = LogAt(ctx, LogIdx(ctx, ev0, "原子引擎[FixedDamage]·" + id + "·step1")); string LE = LogAt(ctx, LogIdx(ctx, ev0, "原子引擎[FixedDamage+FixedDamage]·" + id + "·tactic"));
        R.Ok(L0.IndexOf("命中 0/0", StringComparison.Ordinal) >= 0 && L1.IndexOf("命中 0/0", StringComparison.Ordinal) >= 0 && LE.IndexOf("damageHits=0", StringComparison.Ordinal) >= 0 && CountLog(ctx, ev0, "原子引擎[") == 3, "edge." + id + ".zeroTargets.logs.bothRowsEmpty.summaryHits0", L0 + " || " + L1 + " || " + LE);
    }

    static void EdgeSw54ZeroTargets(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 113);
        ctx.Players[0].Warlord.Health = 0; ctx.Players[1].Warlord.Health = 0;     // 双方督军皆已死 + 无部队 ⇒ row0/row1 皆空
        string before = Sig(ctx); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; int fired;
        bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "SW54"), null, out fired);
        R.Ok(claimed && fired == 0 && Exec == 1 && Steps == 2 && Applied == 0 && Stunned == 0 && Buffed == 0 && Declined == 1 && Drift == 0, "edge.SW54.zeroTargets.direct.claimedFired0.exec1_steps2_applied0_declined1", "claimed=" + claimed + " fired=" + fired + " " + Counters());
        R.Ok(Sig(ctx) == before && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[") == 3, "edge.SW54.zeroTargets.zeroStateZeroRng", "rng=" + ctx.RandomNumbersIndex + "/" + ri0 + " " + Tail(ctx, ev0));
        string L0 = LogAt(ctx, LogIdx(ctx, ev0, "原子引擎[FixedDamage]·SW54·step0")); string L1 = LogAt(ctx, LogIdx(ctx, ev0, "原子引擎[FixedDamage]·SW54·step1")); string LE = LogAt(ctx, LogIdx(ctx, ev0, "原子引擎[FixedDamage+FixedDamage]·SW54·tactic"));
        R.Ok(L0.IndexOf("命中 0/0", StringComparison.Ordinal) >= 0 && L1.IndexOf("命中 0/0", StringComparison.Ordinal) >= 0 && LE.IndexOf("damageHits=0", StringComparison.Ordinal) >= 0, "edge.SW54.zeroTargets.logs.bothRowsEmpty.summaryHits0", L0 + " || " + L1 + " || " + LE);
    }

    static void EdgeSw54RepeatCast(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 114);
        var h0 = ctx.Players[0].Warlord; var h1 = ctx.Players[1].Warlord;
        var eMarked = PlaceReady(ctx, 1, 3, FakeUnit("B502_E6_EMARKED", 1, 30)); eMarked.AddKeyword("huntmark", 1);
        if (eMarked == null) { R.Ok(false, "edge.SW54.repeat.setup", "null"); return; }
        int h00 = h0.Health, h10 = h1.Health, ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count;
        int c1 = PlayCardFromHand(ctx, Get(pool, "SW54"), -1);
        R.Ok(c1 == RuleCodes.OK && h0.Health == h00 - 3 && h1.Health == h10 - 3 && eMarked.Health == 25 && eMarked.IsAlive && Exec == 1 && Steps == 2 && Applied == 4 && Declined == 0 && ctx.Players[0].Energy == 16 && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[") == 3, "edge.SW54.repeat.cast1.markedTakes5.heroesEach3.applied4.energy16", St(eMarked) + " | " + St(h0) + " | " + St(h1) + " " + Counters());
        int ev1 = ctx.Events.Count;
        int c2 = PlayCardFromHand(ctx, Get(pool, "SW54"), -1);
        R.Ok(c2 == RuleCodes.OK && h0.Health == h00 - 6 && h1.Health == h10 - 6 && eMarked.Health == 20 && eMarked.IsAlive && eMarked.KwValue("huntmark") == 1, "edge.SW54.repeat.cast2.cumulative.heroesMinus6.markedMinus5Again", St(eMarked) + " | " + St(h0) + " | " + St(h1));
        R.Ok(Exec == 2 && Steps == 4 && Applied == 8 && Stunned == 0 && Buffed == 0 && Declined == 0 && Drift == 0 && ctx.Players[0].Energy == 12 && ctx.RandomNumbersIndex == ri0, "edge.SW54.repeat.cumulativeCounters.exec2_steps4_applied8.energy12.rng0", Counters() + " energy=" + ctx.Players[0].Energy + " rng=" + ctx.RandomNumbersIndex);
        string LE = LogAt(ctx, LogIdx(ctx, ev1, "原子引擎[FixedDamage+FixedDamage]·SW54·tactic"));
        R.Ok(CountLog(ctx, ev0, "原子引擎[") == 6 && CountLog(ctx, ev1, "原子引擎[") == 3 && LE.IndexOf("damageHits=4", StringComparison.Ordinal) >= 0 && LE.IndexOf("executions=2", StringComparison.Ordinal) >= 0 && LE.IndexOf("applied=8", StringComparison.Ordinal) >= 0, "edge.SW54.repeat.logs.secondCastSummaryCountersCumulative", LE);
    }

    static void EdgeNonTargetedIgnoresChosen(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 115);
        var ePlain = PlaceReady(ctx, 1, 3, FakeUnit("B502_E7_EPLAIN", 1, 10));
        var own = PlaceReady(ctx, 0, 3, FakeUnit("B502_E7_OWN", 1, 10));
        if (ePlain == null || own == null) { R.Ok(false, "edge.DA47.ignoreChosen.setup", "null"); return; }
        var h0 = ctx.Players[0].Warlord; var h1 = ctx.Players[1].Warlord; int h00 = h0.Health, h10 = h1.Health, ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; int fired;
        bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "DA47"), own, out fired);    // 非点选卡：直调塞一个友方 chosen 也必须被 ta10 无视
        R.Ok(claimed && fired == 2 && ePlain.Health == 9 && h1.Health == h10 - 1 && own.Health == 10 && h0.Health == h00, "edge.DA47.nonTargeted.chosenFriendlyIgnored.enemyMinionAndHeroTake1", "claimed=" + claimed + " fired=" + fired + " " + St(ePlain) + " | " + St(h1) + " | " + St(own) + " | " + St(h0));
        R.Ok(Exec == 1 && Steps == 2 && Applied == 2 && Declined == 0 && Drift == 0 && ctx.RandomNumbersIndex == ri0, "edge.DA47.nonTargeted.counters.exec1_steps2_applied2", Counters());
        string L0 = LogAt(ctx, LogIdx(ctx, ev0, "原子引擎[FixedDamage]·DA47·step0")); string L1 = LogAt(ctx, LogIdx(ctx, ev0, "原子引擎[FixedDamage]·DA47·step1")); string LE = LogAt(ctx, LogIdx(ctx, ev0, "原子引擎[FixedDamage+FixedDamage]·DA47·tactic"));
        R.Ok(L0.IndexOf("命中 0/0", StringComparison.Ordinal) >= 0 && L1.IndexOf("命中 2/2", StringComparison.Ordinal) >= 0 && L1.IndexOf("B502_E7_OWN", StringComparison.Ordinal) < 0 && LE.IndexOf("damageHits=2", StringComparison.Ordinal) >= 0 && CountLog(ctx, ev0, "原子引擎[") == 3, "edge.DA47.nonTargeted.logs.chosenFriendlyNeverHit", L0 + " || " + L1 + " || " + LE);
    }

    // ==================================================================================================
    //  NEG — 错入口 / 邻形不认领 / 运行期投影漂移 / truth 漂移
    // ==================================================================================================
    static void NegDirectEntrances(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 901);
        var chosen = PlaceReady(ctx, 1, 3, FakeUnit("B502_NEG_TGT", 1, 14)); chosen.AddKeyword("flying", 1); chosen.AddKeyword("markerlight", 1); chosen.AddKeyword("huntmark", 1);
        var own = PlaceReady(ctx, 0, 3, FakeUnit("B502_NEG_OWN", 1, 14));
        if (chosen == null || own == null) { R.Ok(false, "neg.direct.setup", "null"); return; }
        string sig = Sig(ctx, chosen, own); int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count;
        string[] kws = { "regiment", "penitence", "ecstasy", "ambush" };
        // (a) v9 四张战术都是正文路（Keyword=null）：走关键词队列体入口一律 false 零计数零状态。
        for (int k = 0; k < ExpectedIds.Length; k++)
        {
            string id = ExpectedIds[k]; var card = Get(pool, id);
            bool anyClaimed = false; int anyFired = 0;
            var fakeCarrier = new UnitState(ctx.NewInstance(card), false) { Exhausted = false }; fakeCarrier.SetOwnerSeat(0);
            for (int w = 0; w < kws.Length; w++) { int firedK; if (RuleCore.StructuredAtomTryExecuteKeywordForTest(ctx, fakeCarrier, kws[w], chosen, out firedK)) anyClaimed = true; anyFired += firedK; }
            R.Ok(card != null && !anyClaimed && anyFired == 0 && ZeroCounts() && Sig(ctx, chosen, own) == sig && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[") == 0, "neg.keywordEntry.v9TacticNotClaimed." + id, "anyClaimed=" + anyClaimed + " fired=" + anyFired + " " + Counters());
        }
        // (b) 反向：关键词/部队路原子计划走战术入口一律 false 零计数零状态。
        string[] units = { "AM25", "EC7", "SOR27", "GSC69", "AM29", "EC5" };
        for (int i = 0; i < units.Length; i++)
        {
            var c = Get(pool, units[i]); int firedT; bool claimedT = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, c, chosen, out firedT);
            R.Ok(c != null && !claimedT && firedT == 0 && ZeroCounts() && Sig(ctx, chosen, own) == sig && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[") == 0, "neg.tacticEntry.rejectsKeywordUnit." + units[i], "claimed=" + claimedT + " fired=" + firedT + " " + Counters());
        }
        // (c) 邻形 / 其它 owner 战术：v9 不认领（全部经 DATA/probe 预核不在任何原子 lane）。
        // 会话509：ASH39 现由 v23 正当认领，本 v9 直调负例换仍未收编邻卡 BL50（原名单无 BL50；其它项不变）。
        // 会话514 最小原位适配：GOF99 现由 damage2b 新帧 trigger0_tactic_atom_mix 正当认领并真结算（kinds=TacticDamageBulk.Damage/LineA.RemoveTrait），不再属"未收编邻卡"；原位换仍未收编的真卡 SOR31（会话513 起作 B503/B505 负向邻例实测零计数零状态），邻表条数/断言行数不变。
        // 会话515 最小原位适配：GOF36(Scrag ’Em) 现由 buffothers3 新帧 trigger0_tactic_buffothers3_bulk 正当整卡认领并真结算（kinds=BuffOthers3.AddTrait/BuffOthers3.AddTrait；正例见 B566），移出本 v 系列直调负向邻表（原在列会真结算并级联污染后续邻例）；原位换仍未收编真卡 SAU58（B513 负例实测未认领、零计数零状态），邻表条数/断言行数不变。
        string[] neighbors = { "GOF100", "BL39", "BL40", "SW43", "GOF38", "BL42", "AM53", "TL31", "UM41", "GSC43", "TAU49", "BL50", "GOF85", "ASH63", "SOR31", "GOF74", "GOF43",
            "GOF52", "SW56", "GSC45", "GOF4", "TAU42", "GOF60", "DA24", "AM67", "UM72" };
        for (int i = 0; i < neighbors.Length; i++)
        {
            var c = Get(pool, neighbors[i]); int firedT = 0; bool claimedT = false;
            if (c != null) claimedT = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, c, chosen, out firedT);
            var s9 = c == null ? null : RuleCore.StructuredAtomTacticDamageRowsSnapshotForTest(c);
            R.Ok(c != null && !claimedT && firedT == 0 && ZeroCounts() && Sig(ctx, chosen, own) == sig && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[") == 0 && !RuleCore.StructuredAtomOwnsTacticDamageRowsForTest(c) && (s9 == null || s9.Length == 0), "neg.tacticEntry.v9NotOursNeighbour." + neighbors[i], c == null ? "missing" : "claimed=" + claimedT + " fired=" + firedT + " " + Counters());
        }
        // (d) owner 非法：战术入口直接 false 零计数零状态。
        int firedBad; bool claimedBad = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 2, Get(pool, "SOR43"), chosen, out firedBad);
        R.Ok(!claimedBad && firedBad == 0 && ZeroCounts() && Sig(ctx, chosen, own) == sig && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[") == 0, "neg.tacticEntry.invalidOwner2.rejected", "claimed=" + claimedBad + " fired=" + firedBad + " " + Counters());
        ResetMine();
    }

    delegate Action RuntimeMutation(CardDef card);
    static RuntimeMutation RM_Row(int i, Func<CardDef.TriggerAbilityIndexSpec, int> get, Action<CardDef.TriggerAbilityIndexSpec, int> set, int v)
    {
        return c => { var row = c.TriggerAbilityRowsOf(0)[i]; int o = get(row); set(row, v); return () => set(row, o); };
    }
    static RuntimeMutation RM_Dmg(int i, Func<CardDef.AbilityDamageSpec, int> get, Action<CardDef.AbilityDamageSpec, int> set, int v)
    {
        return c => { var d = c.AbilityDamageAt(0, i); int o = get(d); set(d, v); return () => set(d, o); };
    }
    static CardDef.CountSetSpec CritOf(CardDef c, int lg) { return c.AbilityTargetCriteriaAt(0, lg); }
    static RuntimeMutation RM_Crit(int i, Func<CardDef.CountSetSpec, int> get, Action<CardDef.CountSetSpec, int> set, int v)
    {
        return c => { var s = CritOf(c, i); int o = get(s); set(s, v); return () => set(s, o); };
    }
    static readonly FieldInfo AbilityBuffsField = typeof(CardDatabase).GetField("_abilityBuffsById", BindingFlags.NonPublic | BindingFlags.Static);
    static RuntimeMutation RM_InjectRuntimeBuff()
    {
        return c =>
        {
            if (AbilityBuffsField == null) throw new InvalidOperationException("CardDatabase._abilityBuffsById not found");
            var map = (Dictionary<string, CardDatabase.AbilityBuffSpec[]>)AbilityBuffsField.GetValue(null);
            CardDatabase.AbilityBuffSpec[] old; bool had = map.TryGetValue(c.Id, out old);
            map[c.Id] = new[] { new CardDatabase.AbilityBuffSpec { Ab = 0, Lg = 0, BuffType = 1, MeleeAttackChange = 1 } };
            string id = c.Id;
            return () => { if (had) map[id] = old; else map.Remove(id); };
        };
    }

    static void RuntimeDriftCase(OwnerAssertReporter R, List<CardDef> pool, int seed, string name, string id, RuntimeMutation mutate)
    {
        ResetMine();
        var ctx = Ctx(pool, seed);
        var h0 = ctx.Players[0].Warlord; var h1 = ctx.Players[1].Warlord;
        var anchor = PlaceReady(ctx, 1, 3, FakeUnit("B502_RD_ANCHOR", 1, 14)); anchor.AddKeyword("flying", 1); anchor.AddKeyword("markerlight", 1); anchor.AddKeyword("huntmark", 1);
        var e2 = PlaceReady(ctx, 1, 2, FakeUnit("B502_RD_E2", 1, 14));
        var e1 = PlaceReady(ctx, 1, 1, FakeUnit("B502_RD_E1", 1, 14));
        var own = PlaceReady(ctx, 0, 3, FakeUnit("B502_RD_OWN", 1, 14));
        var card = Get(pool, id);
        if (h0 == null || h1 == null || anchor == null || e2 == null || e1 == null || own == null || card == null) { R.Ok(false, "neg.runtimeDrift." + name + ".setup", "null"); return; }
        string before = Sig(ctx, anchor, e2, e1, own); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count;
        bool claimed; int fired; string why; Action undo = null;
        try { undo = mutate(card); claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, card, anchor, out fired); why = Counters(); }
        finally { if (undo != null) undo(); }
        string after = Sig(ctx, anchor, e2, e1, own);
        R.Ok(!claimed && fired == 0 && Exec == 0 && Steps == 0 && Applied == 0 && Stunned == 0 && Buffed == 0 && Declined == 0 && Drift == 1 && after == before && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[") == 0, "neg.runtimeDrift." + name, "claimed=" + claimed + " fired=" + fired + " " + why + " state=" + after);
        R.Ok(RuleCore.StructuredAtomOwnsTacticDamageRowsForTest(card) && Drift == 1 && Exec == 0 && Steps == 0 && Applied == 0 && Declined == 0 && after == before, "neg.runtimeDrift." + name + ".restoredCompilesAgain", Counters());
    }

    static void NegRuntimeDrift(OwnerAssertReporter R, List<CardDef> pool)
    {
        int s = SeedBase + 1000;
        string[] payloads = { "heal", "buff", "handBuff", "manaBuff", "summon" };
        for (int k = 0; k < ExpectedIds.Length; k++)
        {
            string id = ExpectedIds[k]; int a0 = ExpectedAmounts[k][0], a1 = ExpectedAmounts[k][1];
            // ── trigger 行（2 行 {Ab0,Lg=i,Trigger0,TV0,Ca10,Pa0}）──
            RuntimeDriftCase(R, pool, s++, id + "_trigRow0_Ca10to30", id, RM_Row(0, r => r.Ca, (r, v) => r.Ca = v, 30));
            RuntimeDriftCase(R, pool, s++, id + "_trigRow0_Ab0to1", id, RM_Row(0, r => r.Ab, (r, v) => r.Ab = v, 1));
            RuntimeDriftCase(R, pool, s++, id + "_trigRow0_Lg0to1", id, RM_Row(0, r => r.Lg, (r, v) => r.Lg = v, 1));
            RuntimeDriftCase(R, pool, s++, id + "_trigRow0_Pa0to10", id, RM_Row(0, r => r.Pa, (r, v) => r.Pa = v, 10));
            RuntimeDriftCase(R, pool, s++, id + "_trigRow0_TriggerValue0to1", id, RM_Row(0, r => r.TriggerValue, (r, v) => r.TriggerValue = v, 1));
            RuntimeDriftCase(R, pool, s++, id + "_trigRow0_Trigger0to1", id, RM_Row(0, r => r.Trigger, (r, v) => r.Trigger = v, 1));
            RuntimeDriftCase(R, pool, s++, id + "_trigRow1_Ca10to30", id, RM_Row(1, r => r.Ca, (r, v) => r.Ca = v, 30));
            RuntimeDriftCase(R, pool, s++, id + "_trigRow1_Ab0to1", id, RM_Row(1, r => r.Ab, (r, v) => r.Ab = v, 1));
            RuntimeDriftCase(R, pool, s++, id + "_trigRow1_Lg1to0", id, RM_Row(1, r => r.Lg, (r, v) => r.Lg = v, 0));
            RuntimeDriftCase(R, pool, s++, id + "_trigRow1_Pa0to10", id, RM_Row(1, r => r.Pa, (r, v) => r.Pa = v, 10));
            RuntimeDriftCase(R, pool, s++, id + "_trigRow1_TriggerValue0to1", id, RM_Row(1, r => r.TriggerValue, (r, v) => r.TriggerValue = v, 1));
            RuntimeDriftCase(R, pool, s++, id + "_trigRow1_Trigger0to1", id, RM_Row(1, r => r.Trigger, (r, v) => r.Trigger = v, 1));
            // ── abilityDamage 两行（min/max/type/valueOptions/Ab/Lg）──
            RuntimeDriftCase(R, pool, s++, id + "_dmgRow0_MinPlus1", id, RM_Dmg(0, d => d.Min, (d, v) => d.Min = v, a0 + 1));
            RuntimeDriftCase(R, pool, s++, id + "_dmgRow0_MaxPlus1", id, RM_Dmg(0, d => d.Max, (d, v) => d.Max = v, a0 + 1));
            RuntimeDriftCase(R, pool, s++, id + "_dmgRow0_Type0to3", id, RM_Dmg(0, d => d.Type, (d, v) => d.Type = v, 3));
            RuntimeDriftCase(R, pool, s++, id + "_dmgRow0_ValueOptions0to90", id, RM_Dmg(0, d => d.ValueOptions, (d, v) => d.ValueOptions = v, 90));
            RuntimeDriftCase(R, pool, s++, id + "_dmgRow0_Ab0to1", id, RM_Dmg(0, d => d.Ab, (d, v) => d.Ab = v, 1));
            RuntimeDriftCase(R, pool, s++, id + "_dmgRow0_Lg0to1", id, RM_Dmg(0, d => d.Lg, (d, v) => d.Lg = v, 1));
            RuntimeDriftCase(R, pool, s++, id + "_dmgRow1_MinPlus1", id, RM_Dmg(1, d => d.Min, (d, v) => d.Min = v, a1 + 1));
            RuntimeDriftCase(R, pool, s++, id + "_dmgRow1_MaxPlus1", id, RM_Dmg(1, d => d.Max, (d, v) => d.Max = v, a1 + 1));
            RuntimeDriftCase(R, pool, s++, id + "_dmgRow1_Type0to3", id, RM_Dmg(1, d => d.Type, (d, v) => d.Type = v, 3));
            RuntimeDriftCase(R, pool, s++, id + "_dmgRow1_ValueOptions0to90", id, RM_Dmg(1, d => d.ValueOptions, (d, v) => d.ValueOptions = v, 90));
            RuntimeDriftCase(R, pool, s++, id + "_dmgRow1_Ab0to1", id, RM_Dmg(1, d => d.Ab, (d, v) => d.Ab = v, 1));
            RuntimeDriftCase(R, pool, s++, id + "_dmgRow1_Lg1to0", id, RM_Dmg(1, d => d.Lg, (d, v) => d.Lg = v, 0));
            // ── 载荷注入：heal / mana / 非零 summon / abilityBuffs（reflection 临时挂一行，finally 还原）──
            RuntimeDriftCase(R, pool, s++, id + "_healInjectedRow0", id, c => { c.AttachAbilityHeal(new[] { new CardDef.AbilityHealSpec { Ab = 0, Lg = 0, Min = 1, Max = 1, ValueOptions = 0 } }); return () => c.AttachAbilityHeal(new CardDef.AbilityHealSpec[0]); });
            RuntimeDriftCase(R, pool, s++, id + "_manaInjectedRow1", id, c => { c.AttachAbilityManaBuff(new[] { new CardDef.AbilityManaBuffSpec { Ab = 0, Lg = 1, ManaAmount = 1, FriendlyPlayer = 1 } }); return () => c.AttachAbilityManaBuff(new CardDef.AbilityManaBuffSpec[0]); });
            RuntimeDriftCase(R, pool, s++, id + "_summonRow0IsForEnemy1", id, c => { var sp = c.AbilitySummonAt(0, 0); int o = sp.IsForEnemy; sp.IsForEnemy = 1; return () => sp.IsForEnemy = o; });
            RuntimeDriftCase(R, pool, s++, id + "_summonRow1CreateAtPos1", id, c => { var sp = c.AbilitySummonAt(0, 1); int o = sp.CreateAtPos; sp.CreateAtPos = 1; return () => sp.CreateAtPos = o; });
            RuntimeDriftCase(R, pool, s++, id + "_abilityBuffsInjectedNonEmpty", id, RM_InjectRuntimeBuff());
        }
        // ── 36 格 criteria 逐 card 逐行关键格突变 ──
        // DA47
        RuntimeDriftCase(R, pool, s++, "DA47_critRow0_TargetsAffected10to30", "DA47", RM_Crit(0, x => x.TargetsAffected, (x, v) => x.TargetsAffected = v, 30));
        RuntimeDriftCase(R, pool, s++, "DA47_critRow0_FriendlyUnits0to1", "DA47", RM_Crit(0, x => x.FriendlyUnits, (x, v) => x.FriendlyUnits = v, 1));
        RuntimeDriftCase(R, pool, s++, "DA47_critRow0_EnemyUnits1to0", "DA47", RM_Crit(0, x => x.EnemyUnits, (x, v) => x.EnemyUnits = v, 0));
        RuntimeDriftCase(R, pool, s++, "DA47_critRow0_IncludeHero1to0", "DA47", RM_Crit(0, x => x.IncludeHero, (x, v) => x.IncludeHero = v, 0));
        RuntimeDriftCase(R, pool, s++, "DA47_critRow0_IncludeMinions1to0", "DA47", RM_Crit(0, x => x.IncludeMinions, (x, v) => x.IncludeMinions = v, 0));
        RuntimeDriftCase(R, pool, s++, "DA47_critRow0_IncludeRemnants1to0", "DA47", RM_Crit(0, x => x.IncludeRemnants, (x, v) => x.IncludeRemnants = v, 0));
        RuntimeDriftCase(R, pool, s++, "DA47_critRow0_TraitsFilter390to1170", "DA47", RM_Crit(0, x => x.TraitsFilter, (x, v) => x.TraitsFilter = v, 1170));
        RuntimeDriftCase(R, pool, s++, "DA47_critRow0_ExcludeTrait0to1", "DA47", RM_Crit(0, x => x.ExcludeTrait, (x, v) => x.ExcludeTrait = v, 1));
        RuntimeDriftCase(R, pool, s++, "DA47_critRow0_MaxTargets0to1", "DA47", RM_Crit(0, x => x.MaxTargets, (x, v) => x.MaxTargets = v, 1));
        RuntimeDriftCase(R, pool, s++, "DA47_critRow0_KeywordFilter0to5", "DA47", RM_Crit(0, x => x.KeywordFilter, (x, v) => x.KeywordFilter = v, 5));
        RuntimeDriftCase(R, pool, s++, "DA47_critRow0_IncludeSelf0to1", "DA47", RM_Crit(0, x => x.IncludeSelf, (x, v) => x.IncludeSelf = v, 1));
        RuntimeDriftCase(R, pool, s++, "DA47_critRow1_ExcludeTrait1to0", "DA47", RM_Crit(1, x => x.ExcludeTrait, (x, v) => x.ExcludeTrait = v, 0));
        RuntimeDriftCase(R, pool, s++, "DA47_critRow1_TraitsFilter390to0", "DA47", RM_Crit(1, x => x.TraitsFilter, (x, v) => x.TraitsFilter = v, 0));
        RuntimeDriftCase(R, pool, s++, "DA47_critRow1_IncludeRemnants1to0", "DA47", RM_Crit(1, x => x.IncludeRemnants, (x, v) => x.IncludeRemnants = v, 0));
        RuntimeDriftCase(R, pool, s++, "DA47_critRow1_IncludeHero1to0", "DA47", RM_Crit(1, x => x.IncludeHero, (x, v) => x.IncludeHero = v, 0));
        RuntimeDriftCase(R, pool, s++, "DA47_critRow1_EnemyUnits1to0", "DA47", RM_Crit(1, x => x.EnemyUnits, (x, v) => x.EnemyUnits = v, 0));
        RuntimeDriftCase(R, pool, s++, "DA47_critRow1_TargetsAffected10to30", "DA47", RM_Crit(1, x => x.TargetsAffected, (x, v) => x.TargetsAffected = v, 30));
        // SOR43
        RuntimeDriftCase(R, pool, s++, "SOR43_critRow0_TargetsAffected30to10", "SOR43", RM_Crit(0, x => x.TargetsAffected, (x, v) => x.TargetsAffected = v, 10));
        RuntimeDriftCase(R, pool, s++, "SOR43_critRow0_FriendlyUnits0to1", "SOR43", RM_Crit(0, x => x.FriendlyUnits, (x, v) => x.FriendlyUnits = v, 1));
        RuntimeDriftCase(R, pool, s++, "SOR43_critRow0_EnemyUnits0to1", "SOR43", RM_Crit(0, x => x.EnemyUnits, (x, v) => x.EnemyUnits = v, 1));
        RuntimeDriftCase(R, pool, s++, "SOR43_critRow0_IncludeHero0to1", "SOR43", RM_Crit(0, x => x.IncludeHero, (x, v) => x.IncludeHero = v, 1));
        RuntimeDriftCase(R, pool, s++, "SOR43_critRow0_IncludeRemnants0to1", "SOR43", RM_Crit(0, x => x.IncludeRemnants, (x, v) => x.IncludeRemnants = v, 1));
        RuntimeDriftCase(R, pool, s++, "SOR43_critRow0_TraitsFilter0to390", "SOR43", RM_Crit(0, x => x.TraitsFilter, (x, v) => x.TraitsFilter = v, 390));
        RuntimeDriftCase(R, pool, s++, "SOR43_critRow0_ExcludeTrait0to1", "SOR43", RM_Crit(0, x => x.ExcludeTrait, (x, v) => x.ExcludeTrait = v, 1));
        RuntimeDriftCase(R, pool, s++, "SOR43_critRow0_MaxTargets0to1", "SOR43", RM_Crit(0, x => x.MaxTargets, (x, v) => x.MaxTargets = v, 1));
        RuntimeDriftCase(R, pool, s++, "SOR43_critRow0_KeywordFilter0to5", "SOR43", RM_Crit(0, x => x.KeywordFilter, (x, v) => x.KeywordFilter = v, 5));
        RuntimeDriftCase(R, pool, s++, "SOR43_critRow1_TargetsAffected110to10", "SOR43", RM_Crit(1, x => x.TargetsAffected, (x, v) => x.TargetsAffected = v, 10));
        RuntimeDriftCase(R, pool, s++, "SOR43_critRow1_FriendlyUnits0to1", "SOR43", RM_Crit(1, x => x.FriendlyUnits, (x, v) => x.FriendlyUnits = v, 1));
        RuntimeDriftCase(R, pool, s++, "SOR43_critRow1_EnemyUnits1to0", "SOR43", RM_Crit(1, x => x.EnemyUnits, (x, v) => x.EnemyUnits = v, 0));
        RuntimeDriftCase(R, pool, s++, "SOR43_critRow1_IncludeHero1to0", "SOR43", RM_Crit(1, x => x.IncludeHero, (x, v) => x.IncludeHero = v, 0));
        RuntimeDriftCase(R, pool, s++, "SOR43_critRow1_IncludeMinions1to0", "SOR43", RM_Crit(1, x => x.IncludeMinions, (x, v) => x.IncludeMinions = v, 0));
        RuntimeDriftCase(R, pool, s++, "SOR43_critRow1_IncludeRemnants1to0", "SOR43", RM_Crit(1, x => x.IncludeRemnants, (x, v) => x.IncludeRemnants = v, 0));
        RuntimeDriftCase(R, pool, s++, "SOR43_critRow1_TraitsFilter0to390", "SOR43", RM_Crit(1, x => x.TraitsFilter, (x, v) => x.TraitsFilter = v, 390));
        RuntimeDriftCase(R, pool, s++, "SOR43_critRow1_ExcludeTrait0to1", "SOR43", RM_Crit(1, x => x.ExcludeTrait, (x, v) => x.ExcludeTrait = v, 1));
        RuntimeDriftCase(R, pool, s++, "SOR43_critRow1_MaxTargets0to1", "SOR43", RM_Crit(1, x => x.MaxTargets, (x, v) => x.MaxTargets = v, 1));
        RuntimeDriftCase(R, pool, s++, "SOR43_critRow1_IncludeSelf0to1", "SOR43", RM_Crit(1, x => x.IncludeSelf, (x, v) => x.IncludeSelf = v, 1));
        // SW54
        RuntimeDriftCase(R, pool, s++, "SW54_critRow0_TargetsAffected10to30", "SW54", RM_Crit(0, x => x.TargetsAffected, (x, v) => x.TargetsAffected = v, 30));
        RuntimeDriftCase(R, pool, s++, "SW54_critRow0_FriendlyUnits1to0", "SW54", RM_Crit(0, x => x.FriendlyUnits, (x, v) => x.FriendlyUnits = v, 0));
        RuntimeDriftCase(R, pool, s++, "SW54_critRow0_EnemyUnits1to0", "SW54", RM_Crit(0, x => x.EnemyUnits, (x, v) => x.EnemyUnits = v, 0));
        RuntimeDriftCase(R, pool, s++, "SW54_critRow0_IncludeHero1to0", "SW54", RM_Crit(0, x => x.IncludeHero, (x, v) => x.IncludeHero = v, 0));
        RuntimeDriftCase(R, pool, s++, "SW54_critRow0_IncludeMinions1to0", "SW54", RM_Crit(0, x => x.IncludeMinions, (x, v) => x.IncludeMinions = v, 0));
        RuntimeDriftCase(R, pool, s++, "SW54_critRow0_IncludeRemnants1to0", "SW54", RM_Crit(0, x => x.IncludeRemnants, (x, v) => x.IncludeRemnants = v, 0));
        RuntimeDriftCase(R, pool, s++, "SW54_critRow0_TraitsFilter0to1260", "SW54", RM_Crit(0, x => x.TraitsFilter, (x, v) => x.TraitsFilter = v, 1260));
        RuntimeDriftCase(R, pool, s++, "SW54_critRow0_ExcludeTrait0to1", "SW54", RM_Crit(0, x => x.ExcludeTrait, (x, v) => x.ExcludeTrait = v, 1));
        RuntimeDriftCase(R, pool, s++, "SW54_critRow0_MaxTargets0to1", "SW54", RM_Crit(0, x => x.MaxTargets, (x, v) => x.MaxTargets = v, 1));
        RuntimeDriftCase(R, pool, s++, "SW54_critRow0_KeywordFilter0to5", "SW54", RM_Crit(0, x => x.KeywordFilter, (x, v) => x.KeywordFilter = v, 5));
        RuntimeDriftCase(R, pool, s++, "SW54_critRow1_FriendlyUnits0to1", "SW54", RM_Crit(1, x => x.FriendlyUnits, (x, v) => x.FriendlyUnits = v, 1));
        RuntimeDriftCase(R, pool, s++, "SW54_critRow1_IncludeRemnants0to1", "SW54", RM_Crit(1, x => x.IncludeRemnants, (x, v) => x.IncludeRemnants = v, 1));
        RuntimeDriftCase(R, pool, s++, "SW54_critRow1_TraitsFilter1260to0", "SW54", RM_Crit(1, x => x.TraitsFilter, (x, v) => x.TraitsFilter = v, 0));
        RuntimeDriftCase(R, pool, s++, "SW54_critRow1_ExcludeTrait0to1", "SW54", RM_Crit(1, x => x.ExcludeTrait, (x, v) => x.ExcludeTrait = v, 1));
        RuntimeDriftCase(R, pool, s++, "SW54_critRow1_IncludeHero1to0", "SW54", RM_Crit(1, x => x.IncludeHero, (x, v) => x.IncludeHero = v, 0));
        RuntimeDriftCase(R, pool, s++, "SW54_critRow1_IncludeMinions1to0", "SW54", RM_Crit(1, x => x.IncludeMinions, (x, v) => x.IncludeMinions = v, 0));
        RuntimeDriftCase(R, pool, s++, "SW54_critRow1_EnemyUnits1to0", "SW54", RM_Crit(1, x => x.EnemyUnits, (x, v) => x.EnemyUnits = v, 0));
        RuntimeDriftCase(R, pool, s++, "SW54_critRow1_TargetsAffected10to30", "SW54", RM_Crit(1, x => x.TargetsAffected, (x, v) => x.TargetsAffected = v, 30));
        RuntimeDriftCase(R, pool, s++, "SW54_critRow1_IncludeSelf0to1", "SW54", RM_Crit(1, x => x.IncludeSelf, (x, v) => x.IncludeSelf = v, 1));
        // TAU55
        RuntimeDriftCase(R, pool, s++, "TAU55_critRow0_TargetsAffected10to30", "TAU55", RM_Crit(0, x => x.TargetsAffected, (x, v) => x.TargetsAffected = v, 30));
        RuntimeDriftCase(R, pool, s++, "TAU55_critRow0_FriendlyUnits0to1", "TAU55", RM_Crit(0, x => x.FriendlyUnits, (x, v) => x.FriendlyUnits = v, 1));
        RuntimeDriftCase(R, pool, s++, "TAU55_critRow0_EnemyUnits1to0", "TAU55", RM_Crit(0, x => x.EnemyUnits, (x, v) => x.EnemyUnits = v, 0));
        RuntimeDriftCase(R, pool, s++, "TAU55_critRow0_IncludeHero1to0", "TAU55", RM_Crit(0, x => x.IncludeHero, (x, v) => x.IncludeHero = v, 0));
        RuntimeDriftCase(R, pool, s++, "TAU55_critRow0_IncludeMinions1to0", "TAU55", RM_Crit(0, x => x.IncludeMinions, (x, v) => x.IncludeMinions = v, 0));
        RuntimeDriftCase(R, pool, s++, "TAU55_critRow0_IncludeRemnants1to0", "TAU55", RM_Crit(0, x => x.IncludeRemnants, (x, v) => x.IncludeRemnants = v, 0));
        RuntimeDriftCase(R, pool, s++, "TAU55_critRow0_TraitsFilter1170to390", "TAU55", RM_Crit(0, x => x.TraitsFilter, (x, v) => x.TraitsFilter = v, 390));
        RuntimeDriftCase(R, pool, s++, "TAU55_critRow0_ExcludeTrait1to0", "TAU55", RM_Crit(0, x => x.ExcludeTrait, (x, v) => x.ExcludeTrait = v, 0));
        RuntimeDriftCase(R, pool, s++, "TAU55_critRow0_MaxTargets0to1", "TAU55", RM_Crit(0, x => x.MaxTargets, (x, v) => x.MaxTargets = v, 1));
        RuntimeDriftCase(R, pool, s++, "TAU55_critRow0_KeywordFilter0to5", "TAU55", RM_Crit(0, x => x.KeywordFilter, (x, v) => x.KeywordFilter = v, 5));
        RuntimeDriftCase(R, pool, s++, "TAU55_critRow1_TargetsAffected10to30", "TAU55", RM_Crit(1, x => x.TargetsAffected, (x, v) => x.TargetsAffected = v, 30));
        RuntimeDriftCase(R, pool, s++, "TAU55_critRow1_ExcludeTrait0to1", "TAU55", RM_Crit(1, x => x.ExcludeTrait, (x, v) => x.ExcludeTrait = v, 1));
        RuntimeDriftCase(R, pool, s++, "TAU55_critRow1_TraitsFilter1170to390", "TAU55", RM_Crit(1, x => x.TraitsFilter, (x, v) => x.TraitsFilter = v, 390));
        RuntimeDriftCase(R, pool, s++, "TAU55_critRow1_IncludeRemnants1to0", "TAU55", RM_Crit(1, x => x.IncludeRemnants, (x, v) => x.IncludeRemnants = v, 0));
        RuntimeDriftCase(R, pool, s++, "TAU55_critRow1_IncludeHero1to0", "TAU55", RM_Crit(1, x => x.IncludeHero, (x, v) => x.IncludeHero = v, 0));
        RuntimeDriftCase(R, pool, s++, "TAU55_critRow1_IncludeMinions1to0", "TAU55", RM_Crit(1, x => x.IncludeMinions, (x, v) => x.IncludeMinions = v, 0));
        RuntimeDriftCase(R, pool, s++, "TAU55_critRow1_EnemyUnits1to0", "TAU55", RM_Crit(1, x => x.EnemyUnits, (x, v) => x.EnemyUnits = v, 0));
        RuntimeDriftCase(R, pool, s++, "TAU55_critRow1_FriendlyUnits0to1", "TAU55", RM_Crit(1, x => x.FriendlyUnits, (x, v) => x.FriendlyUnits = v, 1));
        RuntimeDriftCase(R, pool, s++, "TAU55_critRow1_MaxTargets0to1", "TAU55", RM_Crit(1, x => x.MaxTargets, (x, v) => x.MaxTargets = v, 1));
        RuntimeDriftCase(R, pool, s++, "TAU55_critRow1_IncludeSelf0to1", "TAU55", RM_Crit(1, x => x.IncludeSelf, (x, v) => x.IncludeSelf = v, 1));
        ResetMine();
    }

    delegate Action TruthMutation(CardAbilitiesTruth.CardDto tc);
    static CardAbilitiesTruth.LogicDto TL(CardAbilitiesTruth.CardDto tc, int i) { return tc.abilities[0].logic[i]; }
    static TruthMutation TM_Ability(Func<CardAbilitiesTruth.AbilityDto, int> get, Action<CardAbilitiesTruth.AbilityDto, int> set, int v)
    {
        return tc => { var ab = tc.abilities[0]; int o = get(ab); set(ab, v); return () => set(ab, o); };
    }
    static TruthMutation TM_Logic(int i, Func<CardAbilitiesTruth.LogicDto, int> get, Action<CardAbilitiesTruth.LogicDto, int> set, int v)
    {
        return tc => { var lg = TL(tc, i); int o = get(lg); set(lg, v); return () => set(lg, o); };
    }
    static TruthMutation TM_DamageAdd(int i, Func<CardAbilitiesTruth.DamageDto, int> get, Action<CardAbilitiesTruth.DamageDto, int> set, int delta)
    {
        return tc => { var d = TL(tc, i).damage; int o = get(d); set(d, o + delta); return () => set(d, o); };
    }
    static TruthMutation TM_DamageSet(int i, Func<CardAbilitiesTruth.DamageDto, int> get, Action<CardAbilitiesTruth.DamageDto, int> set, int v)
    {
        return tc => { var d = TL(tc, i).damage; int o = get(d); set(d, v); return () => set(d, o); };
    }
    static TruthMutation TM_Crit(int i, Func<CardAbilitiesTruth.CriteriaDto, int> get, Action<CardAbilitiesTruth.CriteriaDto, int> set, int v)
    {
        return tc => { var c = TL(tc, i).targetCriteria; int o = get(c); set(c, v); return () => set(c, o); };
    }
    static TruthMutation TM_InjectLogic(int i, int kind)
    {
        return tc =>
        {
            var lg = TL(tc, i);
            if (kind == 0) { var o = lg.heal; lg.heal = new CardAbilitiesTruth.HealDto { minValue = 1, maxValue = 1, valueOptions = 0 }; return () => lg.heal = o; }
            if (kind == 1) { var o = lg.buff; lg.buff = new CardAbilitiesTruth.BuffDto { buffType = 1, meleeAttackChange = 1 }; return () => lg.buff = o; }
            if (kind == 2) { var o = lg.handBuff; lg.handBuff = new CardAbilitiesTruth.HandBuffDto { playersAffected = 10 }; return () => lg.handBuff = o; }
            if (kind == 3) { var o = lg.manaBuff; lg.manaBuff = new CardAbilitiesTruth.ManaBuffDto { manaAmount = 1 }; return () => lg.manaBuff = o; }
            var sm = lg.summon; lg.summon = new CardAbilitiesTruth.SummonDto { isForEnemy = 1 }; return () => lg.summon = sm;
        };
    }

    static void TruthDriftCase(OwnerAssertReporter R, List<CardDef> pool, int seed, string name, string id, TruthMutation mutate)
    {
        ResetMine();
        var ctx = Ctx(pool, seed);
        var h0 = ctx.Players[0].Warlord; var h1 = ctx.Players[1].Warlord;
        var anchor = PlaceReady(ctx, 1, 3, FakeUnit("B502_TD_ANCHOR", 1, 14)); anchor.AddKeyword("flying", 1); anchor.AddKeyword("markerlight", 1); anchor.AddKeyword("huntmark", 1);
        var e2 = PlaceReady(ctx, 1, 2, FakeUnit("B502_TD_E2", 1, 14));
        var e1 = PlaceReady(ctx, 1, 1, FakeUnit("B502_TD_E1", 1, 14));
        var own = PlaceReady(ctx, 0, 3, FakeUnit("B502_TD_OWN", 1, 14));
        var card = Get(pool, id); var tc = CardAbilitiesTruth.Find(id);
        if (h0 == null || h1 == null || anchor == null || e2 == null || e1 == null || own == null || card == null || tc == null) { R.Ok(false, "neg.truthDrift." + name + ".setup", "null"); return; }
        string before = Sig(ctx, anchor, e2, e1, own); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count;
        bool claimed; int fired; string why; Action undo = null;
        try { undo = mutate(tc); claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, card, anchor, out fired); why = Counters(); }
        finally { if (undo != null) undo(); }
        string after = Sig(ctx, anchor, e2, e1, own);
        R.Ok(!claimed && fired == 0 && ZeroCounts() && after == before && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[") == 0, "neg.truthDrift." + name, "claimed=" + claimed + " fired=" + fired + " " + why + " state=" + after);
        R.Ok(RuleCore.StructuredAtomOwnsTacticDamageRowsForTest(card) && ZeroCounts() && after == before, "neg.truthDrift." + name + ".restoredOwnsAgain", Counters());
    }

    static void NegTruthDrift(OwnerAssertReporter R, List<CardDef> pool)
    {
        int s = SeedBase + 2000;
        for (int k = 0; k < ExpectedIds.Length; k++)
        {
            string id = ExpectedIds[k];
            // ── 整卡级 ──
            TruthDriftCase(R, pool, s++, id + "_cardType20to0", id, tc => { int o = tc.cardType; tc.cardType = 0; return () => tc.cardType = o; });
            TruthDriftCase(R, pool, s++, id + "_hasActiveAbility0to1", id, tc => { int o = tc.hasActiveAbility; tc.hasActiveAbility = 1; return () => tc.hasActiveAbility = o; });
            TruthDriftCase(R, pool, s++, id + "_hasAlternativeAbility0to1", id, tc => { int o = tc.hasAlternativeAbility; tc.hasAlternativeAbility = 1; return () => tc.hasAlternativeAbility = o; });
            TruthDriftCase(R, pool, s++, id + "_targetedFlipped", id, tc => { int o = tc.targeted; tc.targeted = o == 0 ? 1 : 0; return () => tc.targeted = o; });
            // ── ability 头 ──
            TruthDriftCase(R, pool, s++, id + "_ability_trigger0to1", id, tc => { var ab = tc.abilities[0]; int o = ab.trigger; ab.trigger = 1; return () => ab.trigger = o; });
            TruthDriftCase(R, pool, s++, id + "_ability_triggerValue0to1", id, tc => { var ab = tc.abilities[0]; int o = ab.triggerValue; ab.triggerValue = 1; return () => ab.triggerValue = o; });
            TruthDriftCase(R, pool, s++, id + "_ability_priority0to1", id, tc => { var ab = tc.abilities[0]; int o = ab.priority; ab.priority = 1; return () => ab.priority = o; });
            TruthDriftCase(R, pool, s++, id + "_ability_abilityContext0to40", id, tc => { var ab = tc.abilities[0]; int o = ab.abilityContext; ab.abilityContext = 40; return () => ab.abilityContext = o; });
            TruthDriftCase(R, pool, s++, id + "_ability_randomAbilityChoice0to1", id, tc => { var ab = tc.abilities[0]; int o = ab.randomAbilityChoice; ab.randomAbilityChoice = 1; return () => ab.randomAbilityChoice = o; });
            TruthDriftCase(R, pool, s++, id + "_ability_actingCardCriteriaInjected", id, tc => { var ab = tc.abilities[0]; var o = ab.actingCardCriteria; ab.actingCardCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10 }; return () => ab.actingCardCriteria = o; });
            TruthDriftCase(R, pool, s++, id + "_ability_targetCriteriaInjected", id, tc => { var ab = tc.abilities[0]; var o = ab.targetCriteria; ab.targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10 }; return () => ab.targetCriteria = o; });
            TruthDriftCase(R, pool, s++, id + "_ability_boardCriteriaInjected", id, tc => { var ab = tc.abilities[0]; var o = ab.boardCriteria; ab.boardCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10 }; return () => ab.boardCriteria = o; });
            TruthDriftCase(R, pool, s++, id + "_ability_multiCountCriteriaInjected", id, tc => { var ab = tc.abilities[0]; var o = ab.multiCountCriteria; ab.multiCountCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10 }; return () => ab.multiCountCriteria = o; });
            // ── 两行 logic：核心字段 / damage / 兄弟载荷 ──
            for (int i = 0; i < 2; i++)
            {
                string rn = "_row" + i;
                TruthDriftCase(R, pool, s++, id + rn + "_chosenAbility10to130", id, TM_Logic(i, l => l.chosenAbility, (l, v) => l.chosenAbility = v, 130));
                TruthDriftCase(R, pool, s++, id + rn + "_playersAffected0to10", id, TM_Logic(i, l => l.playersAffected, (l, v) => l.playersAffected = v, 10));
                TruthDriftCase(R, pool, s++, id + rn + "_furtherMultiplier0to1", id, TM_Logic(i, l => l.furtherMultiplier, (l, v) => l.furtherMultiplier = v, 1));
                TruthDriftCase(R, pool, s++, id + rn + "_chanceOfHappening0to50", id, TM_Logic(i, l => l.chanceOfHappening, (l, v) => l.chanceOfHappening = v, 50));
                TruthDriftCase(R, pool, s++, id + rn + "_checkIfCasterInPlay0to1", id, TM_Logic(i, l => l.checkIfCasterInPlay, (l, v) => l.checkIfCasterInPlay = v, 1));
                TruthDriftCase(R, pool, s++, id + rn + "_multiplierInjected", id, tc => { var lg = TL(tc, i); var o = lg.multiplier; lg.multiplier = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 30 }; return () => lg.multiplier = o; });
                TruthDriftCase(R, pool, s++, id + rn + "_damageMinPlus1", id, TM_DamageAdd(i, d => d.minDamage, (d, v) => d.minDamage = v, 1));
                TruthDriftCase(R, pool, s++, id + rn + "_damageMaxPlus1", id, TM_DamageAdd(i, d => d.maxDamage, (d, v) => d.maxDamage = v, 1));
                TruthDriftCase(R, pool, s++, id + rn + "_damageType0to3", id, TM_DamageSet(i, d => d.damageType, (d, v) => d.damageType = v, 3));
                TruthDriftCase(R, pool, s++, id + rn + "_damageValueOptions0to90", id, TM_DamageSet(i, d => d.valueOptions, (d, v) => d.valueOptions = v, 90));
                TruthDriftCase(R, pool, s++, id + rn + "_damageNulled", id, tc => { var lg = TL(tc, i); var o = lg.damage; lg.damage = null; return () => lg.damage = o; });
                for (int pk = 0; pk < 5; pk++) TruthDriftCase(R, pool, s++, id + rn + "_" + new[] { "heal", "buff", "handBuff", "manaBuff", "summon" }[pk] + "Injected", id, TM_InjectLogic(i, pk));
            }
            // ── 36 格 criteria 逐格（每卡两行关键格）──
            if (id == "DA47")
            {
                TruthDriftCase(R, pool, s++, "DA47_row0TargetsAffected10to30", id, TM_Crit(0, c => c.targetsAffected, (c, v) => c.targetsAffected = v, 30));
                TruthDriftCase(R, pool, s++, "DA47_row0FriendlyUnits0to1", id, TM_Crit(0, c => c.friendlyUnits, (c, v) => c.friendlyUnits = v, 1));
                TruthDriftCase(R, pool, s++, "DA47_row0EnemyUnits1to0", id, TM_Crit(0, c => c.enemyUnits, (c, v) => c.enemyUnits = v, 0));
                TruthDriftCase(R, pool, s++, "DA47_row0IncludeHero1to0", id, TM_Crit(0, c => c.includeHero, (c, v) => c.includeHero = v, 0));
                TruthDriftCase(R, pool, s++, "DA47_row0IncludeMinions1to0", id, TM_Crit(0, c => c.includeMinions, (c, v) => c.includeMinions = v, 0));
                TruthDriftCase(R, pool, s++, "DA47_row0IncludeRemnants1to0", id, TM_Crit(0, c => c.includeRemnants, (c, v) => c.includeRemnants = v, 0));
                TruthDriftCase(R, pool, s++, "DA47_row0TraitsFilter390to1170", id, TM_Crit(0, c => c.traitsFilter, (c, v) => c.traitsFilter = v, 1170));
                TruthDriftCase(R, pool, s++, "DA47_row0ExcludeTrait0to1", id, TM_Crit(0, c => c.excludeTrait, (c, v) => c.excludeTrait = v, 1));
                TruthDriftCase(R, pool, s++, "DA47_row0MaxTargets0to1", id, TM_Crit(0, c => c.maxTargets, (c, v) => c.maxTargets = v, 1));
                TruthDriftCase(R, pool, s++, "DA47_row0ConditionsFilter0to40", id, TM_Crit(0, c => c.conditionsFilter, (c, v) => c.conditionsFilter = v, 40));
                TruthDriftCase(R, pool, s++, "DA47_row0KeywordFilter0to5", id, TM_Crit(0, c => c.keywordFilter, (c, v) => c.keywordFilter = v, 5));
                TruthDriftCase(R, pool, s++, "DA47_row0ExcludeRace0to1", id, TM_Crit(0, c => c.excludeRace, (c, v) => c.excludeRace = v, 1));
                TruthDriftCase(R, pool, s++, "DA47_row0IncludeSelf0to1", id, TM_Crit(0, c => c.includeSelf, (c, v) => c.includeSelf = v, 1));
                TruthDriftCase(R, pool, s++, "DA47_row0TargetSelectMethod0to1", id, TM_Crit(0, c => c.targetSelectMethod, (c, v) => c.targetSelectMethod = v, 1));
                TruthDriftCase(R, pool, s++, "DA47_row0ExcludeCondition0to1", id, TM_Crit(0, c => c.excludeCondition, (c, v) => c.excludeCondition = v, 1));
                TruthDriftCase(R, pool, s++, "DA47_row1ExcludeTrait1to0", id, TM_Crit(1, c => c.excludeTrait, (c, v) => c.excludeTrait = v, 0));
                TruthDriftCase(R, pool, s++, "DA47_row1TraitsFilter390to0", id, TM_Crit(1, c => c.traitsFilter, (c, v) => c.traitsFilter = v, 0));
                TruthDriftCase(R, pool, s++, "DA47_row1IncludeRemnants1to0", id, TM_Crit(1, c => c.includeRemnants, (c, v) => c.includeRemnants = v, 0));
                TruthDriftCase(R, pool, s++, "DA47_row1IncludeHero1to0", id, TM_Crit(1, c => c.includeHero, (c, v) => c.includeHero = v, 0));
                TruthDriftCase(R, pool, s++, "DA47_row1IncludeMinions1to0", id, TM_Crit(1, c => c.includeMinions, (c, v) => c.includeMinions = v, 0));
                TruthDriftCase(R, pool, s++, "DA47_row1EnemyUnits1to0", id, TM_Crit(1, c => c.enemyUnits, (c, v) => c.enemyUnits = v, 0));
                TruthDriftCase(R, pool, s++, "DA47_row1FriendlyUnits0to1", id, TM_Crit(1, c => c.friendlyUnits, (c, v) => c.friendlyUnits = v, 1));
                TruthDriftCase(R, pool, s++, "DA47_row1TargetsAffected10to30", id, TM_Crit(1, c => c.targetsAffected, (c, v) => c.targetsAffected = v, 30));
                TruthDriftCase(R, pool, s++, "DA47_row1MaxTargets0to1", id, TM_Crit(1, c => c.maxTargets, (c, v) => c.maxTargets = v, 1));
            }
            else if (id == "SOR43")
            {
                TruthDriftCase(R, pool, s++, "SOR43_row0TargetsAffected30to10", id, TM_Crit(0, c => c.targetsAffected, (c, v) => c.targetsAffected = v, 10));
                TruthDriftCase(R, pool, s++, "SOR43_row0FriendlyUnits0to1", id, TM_Crit(0, c => c.friendlyUnits, (c, v) => c.friendlyUnits = v, 1));
                TruthDriftCase(R, pool, s++, "SOR43_row0EnemyUnits0to1", id, TM_Crit(0, c => c.enemyUnits, (c, v) => c.enemyUnits = v, 1));
                TruthDriftCase(R, pool, s++, "SOR43_row0IncludeHero0to1", id, TM_Crit(0, c => c.includeHero, (c, v) => c.includeHero = v, 1));
                TruthDriftCase(R, pool, s++, "SOR43_row0IncludeMinions0to1", id, TM_Crit(0, c => c.includeMinions, (c, v) => c.includeMinions = v, 1));
                TruthDriftCase(R, pool, s++, "SOR43_row0IncludeRemnants0to1", id, TM_Crit(0, c => c.includeRemnants, (c, v) => c.includeRemnants = v, 1));
                TruthDriftCase(R, pool, s++, "SOR43_row0TraitsFilter0to390", id, TM_Crit(0, c => c.traitsFilter, (c, v) => c.traitsFilter = v, 390));
                TruthDriftCase(R, pool, s++, "SOR43_row0ExcludeTrait0to1", id, TM_Crit(0, c => c.excludeTrait, (c, v) => c.excludeTrait = v, 1));
                TruthDriftCase(R, pool, s++, "SOR43_row0MaxTargets0to1", id, TM_Crit(0, c => c.maxTargets, (c, v) => c.maxTargets = v, 1));
                TruthDriftCase(R, pool, s++, "SOR43_row0KeywordFilter0to5", id, TM_Crit(0, c => c.keywordFilter, (c, v) => c.keywordFilter = v, 5));
                TruthDriftCase(R, pool, s++, "SOR43_row0ExcludeRace0to1", id, TM_Crit(0, c => c.excludeRace, (c, v) => c.excludeRace = v, 1));
                TruthDriftCase(R, pool, s++, "SOR43_row0IncludeSelf0to1", id, TM_Crit(0, c => c.includeSelf, (c, v) => c.includeSelf = v, 1));
                TruthDriftCase(R, pool, s++, "SOR43_row1TargetsAffected110to10", id, TM_Crit(1, c => c.targetsAffected, (c, v) => c.targetsAffected = v, 10));
                TruthDriftCase(R, pool, s++, "SOR43_row1FriendlyUnits0to1", id, TM_Crit(1, c => c.friendlyUnits, (c, v) => c.friendlyUnits = v, 1));
                TruthDriftCase(R, pool, s++, "SOR43_row1EnemyUnits1to0", id, TM_Crit(1, c => c.enemyUnits, (c, v) => c.enemyUnits = v, 0));
                TruthDriftCase(R, pool, s++, "SOR43_row1IncludeHero1to0", id, TM_Crit(1, c => c.includeHero, (c, v) => c.includeHero = v, 0));
                TruthDriftCase(R, pool, s++, "SOR43_row1IncludeMinions1to0", id, TM_Crit(1, c => c.includeMinions, (c, v) => c.includeMinions = v, 0));
                TruthDriftCase(R, pool, s++, "SOR43_row1IncludeRemnants1to0", id, TM_Crit(1, c => c.includeRemnants, (c, v) => c.includeRemnants = v, 0));
                TruthDriftCase(R, pool, s++, "SOR43_row1TraitsFilter0to390", id, TM_Crit(1, c => c.traitsFilter, (c, v) => c.traitsFilter = v, 390));
                TruthDriftCase(R, pool, s++, "SOR43_row1ExcludeTrait0to1", id, TM_Crit(1, c => c.excludeTrait, (c, v) => c.excludeTrait = v, 1));
                TruthDriftCase(R, pool, s++, "SOR43_row1IncludeSelf0to1", id, TM_Crit(1, c => c.includeSelf, (c, v) => c.includeSelf = v, 1));
                TruthDriftCase(R, pool, s++, "SOR43_row1MaxTargets0to1", id, TM_Crit(1, c => c.maxTargets, (c, v) => c.maxTargets = v, 1));
                TruthDriftCase(R, pool, s++, "SOR43_row1KeywordFilter0to5", id, TM_Crit(1, c => c.keywordFilter, (c, v) => c.keywordFilter = v, 5));
            }
            else if (id == "SW54")
            {
                TruthDriftCase(R, pool, s++, "SW54_row0TargetsAffected10to30", id, TM_Crit(0, c => c.targetsAffected, (c, v) => c.targetsAffected = v, 30));
                TruthDriftCase(R, pool, s++, "SW54_row0FriendlyUnits1to0", id, TM_Crit(0, c => c.friendlyUnits, (c, v) => c.friendlyUnits = v, 0));
                TruthDriftCase(R, pool, s++, "SW54_row0EnemyUnits1to0", id, TM_Crit(0, c => c.enemyUnits, (c, v) => c.enemyUnits = v, 0));
                TruthDriftCase(R, pool, s++, "SW54_row0IncludeHero1to0", id, TM_Crit(0, c => c.includeHero, (c, v) => c.includeHero = v, 0));
                TruthDriftCase(R, pool, s++, "SW54_row0IncludeMinions1to0", id, TM_Crit(0, c => c.includeMinions, (c, v) => c.includeMinions = v, 0));
                TruthDriftCase(R, pool, s++, "SW54_row0IncludeRemnants1to0", id, TM_Crit(0, c => c.includeRemnants, (c, v) => c.includeRemnants = v, 0));
                TruthDriftCase(R, pool, s++, "SW54_row0TraitsFilter0to1260", id, TM_Crit(0, c => c.traitsFilter, (c, v) => c.traitsFilter = v, 1260));
                TruthDriftCase(R, pool, s++, "SW54_row0ExcludeTrait0to1", id, TM_Crit(0, c => c.excludeTrait, (c, v) => c.excludeTrait = v, 1));
                TruthDriftCase(R, pool, s++, "SW54_row0MaxTargets0to1", id, TM_Crit(0, c => c.maxTargets, (c, v) => c.maxTargets = v, 1));
                TruthDriftCase(R, pool, s++, "SW54_row0ConditionsFilter0to40", id, TM_Crit(0, c => c.conditionsFilter, (c, v) => c.conditionsFilter = v, 40));
                TruthDriftCase(R, pool, s++, "SW54_row0IncludeSelf0to1", id, TM_Crit(0, c => c.includeSelf, (c, v) => c.includeSelf = v, 1));
                TruthDriftCase(R, pool, s++, "SW54_row1TargetsAffected10to30", id, TM_Crit(1, c => c.targetsAffected, (c, v) => c.targetsAffected = v, 30));
                TruthDriftCase(R, pool, s++, "SW54_row1FriendlyUnits0to1", id, TM_Crit(1, c => c.friendlyUnits, (c, v) => c.friendlyUnits = v, 1));
                TruthDriftCase(R, pool, s++, "SW54_row1IncludeRemnants0to1", id, TM_Crit(1, c => c.includeRemnants, (c, v) => c.includeRemnants = v, 1));
                TruthDriftCase(R, pool, s++, "SW54_row1TraitsFilter1260to0", id, TM_Crit(1, c => c.traitsFilter, (c, v) => c.traitsFilter = v, 0));
                TruthDriftCase(R, pool, s++, "SW54_row1ExcludeTrait0to1", id, TM_Crit(1, c => c.excludeTrait, (c, v) => c.excludeTrait = v, 1));
                TruthDriftCase(R, pool, s++, "SW54_row1IncludeHero1to0", id, TM_Crit(1, c => c.includeHero, (c, v) => c.includeHero = v, 0));
                TruthDriftCase(R, pool, s++, "SW54_row1IncludeMinions1to0", id, TM_Crit(1, c => c.includeMinions, (c, v) => c.includeMinions = v, 0));
                TruthDriftCase(R, pool, s++, "SW54_row1EnemyUnits1to0", id, TM_Crit(1, c => c.enemyUnits, (c, v) => c.enemyUnits = v, 0));
                TruthDriftCase(R, pool, s++, "SW54_row1MaxTargets0to1", id, TM_Crit(1, c => c.maxTargets, (c, v) => c.maxTargets = v, 1));
                TruthDriftCase(R, pool, s++, "SW54_row1ExcludeRace0to1", id, TM_Crit(1, c => c.excludeRace, (c, v) => c.excludeRace = v, 1));
            }
            else if (id == "TAU55")
            {
                TruthDriftCase(R, pool, s++, "TAU55_row0TargetsAffected10to30", id, TM_Crit(0, c => c.targetsAffected, (c, v) => c.targetsAffected = v, 30));
                TruthDriftCase(R, pool, s++, "TAU55_row0FriendlyUnits0to1", id, TM_Crit(0, c => c.friendlyUnits, (c, v) => c.friendlyUnits = v, 1));
                TruthDriftCase(R, pool, s++, "TAU55_row0EnemyUnits1to0", id, TM_Crit(0, c => c.enemyUnits, (c, v) => c.enemyUnits = v, 0));
                TruthDriftCase(R, pool, s++, "TAU55_row0IncludeHero1to0", id, TM_Crit(0, c => c.includeHero, (c, v) => c.includeHero = v, 0));
                TruthDriftCase(R, pool, s++, "TAU55_row0IncludeMinions1to0", id, TM_Crit(0, c => c.includeMinions, (c, v) => c.includeMinions = v, 0));
                TruthDriftCase(R, pool, s++, "TAU55_row0IncludeRemnants1to0", id, TM_Crit(0, c => c.includeRemnants, (c, v) => c.includeRemnants = v, 0));
                TruthDriftCase(R, pool, s++, "TAU55_row0TraitsFilter1170to390", id, TM_Crit(0, c => c.traitsFilter, (c, v) => c.traitsFilter = v, 390));
                TruthDriftCase(R, pool, s++, "TAU55_row0ExcludeTrait1to0", id, TM_Crit(0, c => c.excludeTrait, (c, v) => c.excludeTrait = v, 0));
                TruthDriftCase(R, pool, s++, "TAU55_row0MaxTargets0to1", id, TM_Crit(0, c => c.maxTargets, (c, v) => c.maxTargets = v, 1));
                TruthDriftCase(R, pool, s++, "TAU55_row0KeywordFilter0to5", id, TM_Crit(0, c => c.keywordFilter, (c, v) => c.keywordFilter = v, 5));
                TruthDriftCase(R, pool, s++, "TAU55_row1TargetsAffected10to30", id, TM_Crit(1, c => c.targetsAffected, (c, v) => c.targetsAffected = v, 30));
                TruthDriftCase(R, pool, s++, "TAU55_row1FriendlyUnits0to1", id, TM_Crit(1, c => c.friendlyUnits, (c, v) => c.friendlyUnits = v, 1));
                TruthDriftCase(R, pool, s++, "TAU55_row1EnemyUnits1to0", id, TM_Crit(1, c => c.enemyUnits, (c, v) => c.enemyUnits = v, 0));
                TruthDriftCase(R, pool, s++, "TAU55_row1IncludeHero1to0", id, TM_Crit(1, c => c.includeHero, (c, v) => c.includeHero = v, 0));
                TruthDriftCase(R, pool, s++, "TAU55_row1IncludeMinions1to0", id, TM_Crit(1, c => c.includeMinions, (c, v) => c.includeMinions = v, 0));
                TruthDriftCase(R, pool, s++, "TAU55_row1IncludeRemnants1to0", id, TM_Crit(1, c => c.includeRemnants, (c, v) => c.includeRemnants = v, 0));
                TruthDriftCase(R, pool, s++, "TAU55_row1TraitsFilter1170to390", id, TM_Crit(1, c => c.traitsFilter, (c, v) => c.traitsFilter = v, 390));
                TruthDriftCase(R, pool, s++, "TAU55_row1ExcludeTrait0to1", id, TM_Crit(1, c => c.excludeTrait, (c, v) => c.excludeTrait = v, 1));
                TruthDriftCase(R, pool, s++, "TAU55_row1MaxTargets0to1", id, TM_Crit(1, c => c.maxTargets, (c, v) => c.maxTargets = v, 1));
                TruthDriftCase(R, pool, s++, "TAU55_row1IncludeSelf0to1", id, TM_Crit(1, c => c.includeSelf, (c, v) => c.includeSelf = v, 1));
                TruthDriftCase(R, pool, s++, "TAU55_row1ExcludeRace0to1", id, TM_Crit(1, c => c.excludeRace, (c, v) => c.excludeRace = v, 1));
            }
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
            R.Ok(pool != null && pool.Count >= 1142, "host.pool.loaded", "pool=" + (pool == null ? -1 : pool.Count));
            R.Ok(CardAbilitiesTruth.IsLoaded && CardAbilitiesTruth.Count >= 1351, "host.truth.loaded", "count=" + CardAbilitiesTruth.Count);
            R.Ok(typeof(CardDatabase).GetField("_abilityBuffsById", BindingFlags.NonPublic | BindingFlags.Static) != null, "host.runtimeBuffTable.reflectable", "CardDatabase._abilityBuffsById");
            if (pool == null || pool.Count == 0) { R.Finish(); return; }
            R.Section("DATA", delegate { SectionData(R, pool); });
            R.Section("POS", delegate {
                PosSor43Mid(R, pool); PosSor43InnerAnchorHeroRemnant(R, pool); PosSor43HeroAnchor(R, pool); PosSor43LethalAnchor(R, pool);
                PosDa47Mixed(R, pool); PosDa47NoFlying(R, pool);
                PosTau55Mixed(R, pool); PosTau55PlainOnly(R, pool);
                PosSw54Mixed(R, pool); PosSw54LethalMarked(R, pool); PosSw54HeroesOnly(R, pool);
            });
            R.Section("EDGE", delegate {
                EdgeSor43DirectNull(R, pool); EdgeSor43DirectDeadChosen(R, pool); EdgeSor43DirectFriendlyChosen(R, pool); EdgeSor43RemnantAnchor(R, pool); EdgeSor43RepeatCast(R, pool);
                EdgeZeroTargets(R, pool, "DA47", SeedBase + 111, 3); EdgeZeroTargets(R, pool, "TAU55", SeedBase + 112, 4); EdgeSw54ZeroTargets(R, pool); EdgeSw54RepeatCast(R, pool); EdgeNonTargetedIgnoresChosen(R, pool);
            });
            R.Section("NEG", delegate { NegDirectEntrances(R, pool); NegRuntimeDrift(R, pool); NegTruthDrift(R, pool); });
        }
        catch (Exception e) { R.Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace); }
        finally { ResetMine(); }
        R.Finish();
    }
}
