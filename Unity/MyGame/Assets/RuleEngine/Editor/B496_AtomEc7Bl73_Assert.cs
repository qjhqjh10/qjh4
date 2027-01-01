// B496_AtomEc7Bl73_Assert.cs — 会话495续 · 原子引擎 v5：EC7（关键词部队路 ca30 buffOthers ta10 友方全体含自己）+ BL73（战术 [FixedDamage→Stun ta90 仅敌方非残骸部队]）
//
// 口径：真卡池 CardDatabase.Load + live truth；POS 主证据 = 真实自然入口：
//   · EC7：在场 Tormentor Obsessionist 真受 2 点伤害（RuleCore.HurtWithSourceForTest）→ Health 5→3 跨过 ecstasy 3 阈值 → CheckEcstasyCrossing → FireTriggerOnBoard("ecstasy") → 原子引擎。
//   · BL73：真手牌 RuleCore.PlayCard(ctx,0,handIdx,targetSlot,...) → 扣 2 能 → PlayTacticCore → … → RunTacticBodyOpsWithDamageHealOwner 顶部原子战术入口。
//   直接 ForTest 入口只作边界/负例辅助（与生产同一执行体）。
//   · DATA：全池扫描 v5 新 lane 恰 EC7（keyword_unit_addstats_friendly · AddStats）与 BL73（tactic_body_damage_stun_ta90 · FixedDamage+Stun）共 2 卡 3 行；
//           旧 v1(7 卡)/v2(2 卡)/v3(4 卡)/v4(3 卡) 认领集不变；逐卡快照/真值 canon/运行期投影（含普通卡 Ta/Fm/Mult=-1 哨兵）；邻形仍未收编。
//   · POS ：EC7 真受击 → 自己+友方非残骸部队各远程+2 恰一次；残骸/敌方/双方督军不变；exec1 steps1 buffed3 rng0；日志逐目标 before→after。
//            BL73 真打出：敌方 5 血部队 → hp3 且眩晕（exec1 steps2 applied1 stunned1）；敌方 2 血部队 → hp0 阵亡不被眩晕（applied1 stunned0）。
//   · EDGE：EC7 单独在场只自己（敌方/残骸/督军排除）· 已死友军排除 · 满场 8 个友方部队全部生效（maxTargets0 不裁）。
//            BL73 自然打敌方督军 → hp-2 不晕（ta90 includeMinions only）；友方/残骸/已死/null/未上盘 chosen 直调按原版裁决。
//   · NEG ：错入口/错关键字/邻形未收编（EC19 等）false 零计数；运行期投影漂移 ⇒ Drift+1 整卡回落零变化；truth 漂移 ⇒ false 零计数零变化；旧 v1–v4 代表卡行为不变。
// ⚠️ 离屏 ownerprobe 绿只是内环快测；Unity Editor L1 / 全量由主对话权威复跑。仅 Editor 实现级，不是验收，也不是原版动态对拍。
using System;
using System.Collections.Generic;
using System.Text;
using RuleEngine;

public static class B496_AtomEc7Bl73_Assert
{
    const string Tag = "B496ATOMX";
    const int SeedBase = 496000;
    const int KwInfantry = 5;
    const int KwBeast = 35;
    const string LaneEc7 = "keyword_unit_addstats_friendly";
    const string ShapeEc7 = "ta10_friendly_minions_self";
    const string LaneBl73 = "tactic_body_damage_stun_ta90";
    const string ShapeTa30 = "ta30_chosen";
    const string ShapeTa90 = "ta90_enemy_minions";
    const string Ec7AbilityCanon = "abilityContext=40;trigger=715";
    const string Ec7LogicCanon = "buff=buffType=1;rangeAttackChange=2;chosenAbility=30;targetCriteria=friendlyUnits=1;includeMinions=1;includeSelf=1;targetsAffected=10";
    const string Bl73Canon0 = "chosenAbility=10;damage=maxDamage=2;minDamage=2;targetCriteria=targetsAffected=30";
    const string Bl73Canon1 = "chosenAbility=130;damage=maxDamage=2;minDamage=2;targetCriteria=enemyUnits=1;includeMinions=1;targetsAffected=90";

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
    //  夹具（同 B493/B494/B495 口径）
    // ==================================================================================================
    static CardDef Get(List<CardDef> pool, string id)
    {
        if (pool == null) return null;
        for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].Id == id) return pool[i];
        return null;
    }

    static CardDef Pad(int p, int i) { return new CardDef("B496_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0); }
    static CardDef Hero(string id) { return new CardDef(id, id, "hero", "", null, "Test", 0, 0, 30, 0, null, subtype: "Warlord"); }

    static CardDef FakeUnit(string id, int attack, int health, int range, int keywordId)
    {
        var c = new CardDef(id, id, "unit", "", "common", "Test", 1, attack, health, range, null, subtype: keywordId == KwBeast ? "Beast" : "Infantry");
        c.AttachKeywordId(keywordId);
        return c;
    }

    static BattleContext Ctx(List<CardDef> pool, int seed)
    {
        var ctx = RuleCore.NewBattle(new List<CardDef> { Hero("B496_HERO0") }, new List<CardDef> { Hero("B496_HERO1") }, seed: seed, shuffle: false, cardPool: pool);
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

    static string Tail(BattleContext ctx, int from, int max = 14)
    {
        var sb = new StringBuilder();
        for (int i = Math.Max(0, from); i < ctx.Events.Count && i < from + max; i++)
        {
            string s = ctx.Events[i] ?? "";
            if (s.Length > 300) s = s.Substring(0, 300);
            sb.Append(" ‖ E").Append(i).Append(' ').Append(s);
        }
        return sb.ToString();
    }

    static string Stat(UnitState u) { return u == null ? "null" : u.Name + " atk=" + u.Attack + " rng=" + u.RangedAttack + " arm=" + u.Armor + " hp=" + u.Health + "/" + u.MaxHealth + " stun=" + u.Has(KeywordTable.Stun) + " rem=" + u.IsRemnant + " alive=" + u.IsAlive; }

    static int PlayTacticFromHand(BattleContext ctx, CardDef card, int targetSlot)
    {
        if (ctx == null || card == null) return -999;
        ctx.Players[0].Hand.Add(ctx.NewInstance(card));
        int idx = ctx.Players[0].Hand.Count - 1;
        int code = RuleCore.PlayCard(ctx, 0, idx, targetSlot, out int placed);
        RuleCore.PumpActionQueues(ctx);
        return code;
    }

    static bool IsStunned(UnitState u) { return u != null && u.Has(KeywordTable.Stun); }

    // ==================================================================================================
    //  DATA
    // ==================================================================================================
    static void SectionData(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ec7 = new List<string>(); var bl73 = new List<string>(); var v1 = new List<string>(); var v3 = new List<string>(); var v2 = new List<string>(); var v4 = new List<string>();
        int atomCards = 0, atomRows = 0;
        for (int i = 0; i < pool.Count; i++)
        {
            var c = pool[i]; if (c == null) continue;
            var snaps = RuleCore.StructuredAtomSnapshotForTest(c);
            var s = snaps != null && snaps.Length == 1 ? snaps[0] : null;
            if (s == null) continue;
            atomCards++; atomRows += s.StepKinds != null ? s.StepKinds.Length : 0;
            if (s.Lane == LaneEc7) ec7.Add(c.Id);
            else if (s.Lane == LaneBl73) bl73.Add(c.Id);
            else if (s.Lane == "keyword_unit" && s.Atom == "FixedDamage") v1.Add(c.Id);
            else if (s.Lane == "keyword_unit" && s.Atom != null && s.Atom.IndexOf("AddStats", StringComparison.Ordinal) >= 0) v3.Add(c.Id);
            else if (s.Lane == "tactic_body") v2.Add(c.Id);
            else if (s.Lane == "tactic_body_buffothers") v4.Add(c.Id);
        }
        ec7.Sort(StringComparer.Ordinal); bl73.Sort(StringComparer.Ordinal); v1.Sort(StringComparer.Ordinal); v3.Sort(StringComparer.Ordinal); v2.Sort(StringComparer.Ordinal); v4.Sort(StringComparer.Ordinal);
        string gEc7 = string.Join(",", ec7.ToArray()); string gBl = string.Join(",", bl73.ToArray());
        R.Ok(ec7.Count == 1 && gEc7 == "EC7" && bl73.Count == 1 && gBl == "BL73", "data.v5Scan.exactEC7_BL73", "ec7=[" + gEc7 + "] bl73=[" + gBl + "]");
        R.Ok(ec7.Count == 1 && gEc7 == "EC7", "data.v5Scan.ec7Lane.exact1", "got=" + gEc7);
        R.Ok(bl73.Count == 1 && gBl == "BL73", "data.v5Scan.bl73Lane.exact1", "got=" + gBl);
        R.Ok(string.Join(",", v1.ToArray()) == "AM29,AM32,AM6,EC5,GSC11,SOR21,SOR32", "data.oldV1SetUnchanged", string.Join(",", v1.ToArray()));
        R.Ok(string.Join(",", v2.ToArray()) == "AM42,ASH45", "data.oldV2SetUnchanged", string.Join(",", v2.ToArray()));
        R.Ok(string.Join(",", v3.ToArray()) == "AM25,EC25,GSC28,GSC9", "data.oldV3SetUnchanged", string.Join(",", v3.ToArray()));
        R.Ok(string.Join(",", v4.ToArray()) == "AM74,GOF98,TL44", "data.oldV4SetUnchanged", string.Join(",", v4.ToArray()));
        R.Ok(atomCards == 18 && atomRows == 25, "data.allAtomClaims.v5Totals.18cards25rows", "cards=" + atomCards + " rows=" + atomRows + " " + Counters());
        R.Ok(Drift == 0 && ZeroCounts(), "data.scan.noDriftNoCounts", Counters());

        // ---------------- EC7 snapshot / truth / runtime projection ----------------
        var c7 = Get(pool, "EC7");
        R.Ok(c7 != null, "data.EC7.present", c7 == null ? "null" : c7.Name);
        if (c7 != null)
        {
            var snaps = RuleCore.StructuredAtomSnapshotForTest(c7); var s = snaps != null && snaps.Length == 1 ? snaps[0] : null;
            R.Ok(s != null && s.CardId == "EC7" && s.Name == "Tormentor Obsessionist" && s.Lane == LaneEc7 && s.Atom == "AddStats" && s.Keyword == "ecstasy" && s.TriggerNumber == 715 && s.Amount == 0,
                "data.EC7.snapshot.head", s == null ? "null" : s.CardId + "/" + s.Name + "/" + s.Lane + "/" + s.Atom + "/" + s.Keyword + "/trig" + s.TriggerNumber + "/amt" + s.Amount);
            R.Ok(s != null && s.StepKinds != null && s.StepKinds.Length == 1 && s.StepKinds[0] == "AddStats" && s.StepAmounts != null && s.StepAmounts.Length == 1 && s.StepAmounts[0] == 0, "data.EC7.snapshot.singleAddStatsStep", s == null ? "null" : string.Join("+", s.StepKinds ?? new string[0]));
            R.Ok(s != null && s.StepTargetShapes != null && s.StepTargetShapes.Length == 1 && s.StepTargetShapes[0] == ShapeEc7, "data.EC7.snapshot.targetShape", s == null || s.StepTargetShapes == null ? "null" : string.Join(",", s.StepTargetShapes));
            R.Ok(s != null && s.StepMelee != null && s.StepMelee.Length == 1 && s.StepMelee[0] == 0 && s.StepRanged[0] == 2 && s.StepArmour[0] == 0 && s.StepHealth[0] == 0, "data.EC7.snapshot.deltas.melee0_ranged2_armour0_health0", s == null || s.StepRanged == null ? "null" : s.StepMelee[0] + "/" + s.StepRanged[0] + "/" + s.StepArmour[0] + "/" + s.StepHealth[0]);
            R.Ok(RuleCore.StructuredAtomOwnsFriendlyAddStatsKeywordForTest(c7), "data.EC7.ownsV5FriendlyLane", "owns v5 friendly lane");
            R.Ok(RuleCore.StructuredAtomOwnsKeywordForTest(c7, "ecstasy") && RuleCore.StructuredAtomKeywordForCardForTest(c7) == "ecstasy", "data.EC7.ownsKeyword.ecstasy", "kw=" + (RuleCore.StructuredAtomKeywordForCardForTest(c7) ?? "null"));
            R.Ok(!RuleCore.StructuredAtomOwnsKeywordForTest(c7, "regiment") && !RuleCore.StructuredAtomOwnsKeywordForTest(c7, "penitence") && !RuleCore.StructuredAtomOwnsKeywordForTest(c7, "ambush"), "data.EC7.rejectsOtherKeywords", "wrong keywords must not own");
            R.Ok(!RuleCore.StructuredAtomOwnsTacticBodyForTest(c7) && !RuleCore.StructuredAtomOwnsBuffOthersTacticForTest(c7) && !RuleCore.StructuredAtomOwnsDamageStunTa90TacticForTest(c7), "data.EC7.notTacticLanes", "unit plan must not own tactic lanes");

            var tc = CardAbilitiesTruth.Find("EC7");
            var ab = tc != null && tc.abilities != null && tc.abilities.Length == 1 ? tc.abilities[0] : null;
            var lg = ab != null && ab.logic != null && ab.logic.Length == 1 ? ab.logic[0] : null;
            R.Ok(tc != null && tc.cardType == 0 && tc.hasActiveAbility == 0 && tc.hasAlternativeAbility == 0 && tc.targeted == 0 && tc.abilities != null && tc.abilities.Length == 1, "data.EC7.truth.cardShape", tc == null ? "null" : "cardType=" + tc.cardType + " ab=" + (tc.abilities == null ? -1 : tc.abilities.Length));
            R.Ok(ab != null && ab.trigger == 715 && ab.triggerValue == 0 && ab.priority == 0 && ab.abilityContext == 40 && ab.randomAbilityChoice == 0, "data.EC7.truth.abilityHead.trigger715_ctx40", ab == null ? "null" : "trig=" + ab.trigger + " ctx=" + ab.abilityContext);
            R.Ok(lg != null && lg.chosenAbility == 30 && lg.playersAffected == 0 && lg.furtherMultiplier == 0 && lg.chanceOfHappening == 0 && lg.checkIfCasterInPlay == 0, "data.EC7.truth.logic.ca30_neutralCore", lg == null ? "null" : "ca=" + lg.chosenAbility + " pa=" + lg.playersAffected + " fm=" + lg.furtherMultiplier);
            R.Ok(lg != null && lg.targetCriteria != null && lg.targetCriteria.targetsAffected == 10 && lg.targetCriteria.friendlyUnits == 1 && lg.targetCriteria.enemyUnits == 0 && lg.targetCriteria.includeMinions == 1 && lg.targetCriteria.includeSelf == 1 && lg.targetCriteria.includeHero == 0 && lg.targetCriteria.includeRemnants == 0 && lg.targetCriteria.maxTargets == 0,
                "data.EC7.truth.criteria.ta10_friendly_minions_self", lg == null || lg.targetCriteria == null ? "null" : "ta=" + lg.targetCriteria.targetsAffected + " fr=" + lg.targetCriteria.friendlyUnits + " en=" + lg.targetCriteria.enemyUnits + " min=" + lg.targetCriteria.includeMinions + " self=" + lg.targetCriteria.includeSelf + " hero=" + lg.targetCriteria.includeHero + " rem=" + lg.targetCriteria.includeRemnants + " max=" + lg.targetCriteria.maxTargets);
            R.Ok(lg != null && lg.buff != null && lg.buff.buffType == 1 && lg.buff.rangeAttackChange == 2 && lg.buff.meleeAttackChange == 0 && lg.buff.armourChange == 0 && lg.buff.healthChange == 0 && lg.buff.untilEndOfTurn == 0 && lg.buff.doNotStack == 0 && lg.buff.extrinsic == 0,
                "data.EC7.truth.buff.permanent_addStats_range+2", lg == null || lg.buff == null ? "null" : "type=" + lg.buff.buffType + " m=" + lg.buff.meleeAttackChange + " r=" + lg.buff.rangeAttackChange + " a=" + lg.buff.armourChange + " h=" + lg.buff.healthChange);
            string cab = ab != null ? RuleCore.StructuredGatedTraitGateCanonForTest(ab) : null;
            string clg = lg != null ? RuleCore.StructuredGatedTraitLogicCanonForTest(lg) : null;
            R.Ok(cab == Ec7AbilityCanon && clg == Ec7LogicCanon, "data.EC7.truth.canonExact", "ability=[" + (cab ?? "null") + "] logic=[" + (clg ?? "null") + "]");

            // 运行期投影（只读 CardDef/CardDatabase；普通卡 Ta/Fm/Mult=-1 哨兵照实记录）
            R.Ok(c7.Type == "unit" && c7.CardType == 0 && c7.IsUnit, "data.EC7.runtime.unit", c7.Type + "/" + c7.CardType + "/" + c7.IsUnit);
            var rows = c7.TriggerAbilityRowsOf(715);
            var rr = rows != null && rows.Length == 1 ? rows[0] : null;
            R.Ok(rr != null && rr.Ab == 0 && rr.Lg == 0 && rr.Trigger == 715 && rr.TriggerValue == 0 && rr.Ca == 30 && rr.Pa == 0 && rr.Ta == -1 && rr.Fm == -1 && rr.Mult == -1, "data.EC7.runtime.triggerRow715.single_ca30_sentinel-1",
                rr == null ? "rows=" + (rows == null ? "null" : rows.Length.ToString()) : "ab=" + rr.Ab + " lg=" + rr.Lg + " trig=" + rr.Trigger + " tv=" + rr.TriggerValue + " ca=" + rr.Ca + " pa=" + rr.Pa + " ta=" + rr.Ta + " fm=" + rr.Fm + " mult=" + rr.Mult);
            var crit = c7.AbilityTargetCriteriaVersioned ? c7.AbilityTargetCriteriaAt(0, 0) : null;
            R.Ok(crit != null && crit.TargetsAffected == 10 && crit.FriendlyUnits == 1 && crit.EnemyUnits == 0 && crit.IncludeHero == 0 && crit.IncludeMinions == 1 && crit.IncludeRemnants == 0 && crit.IncludeSelf == 1
                && crit.KeywordFilter == 0 && crit.TraitsFilter == 0 && crit.MaxTargets == 0 && crit.TargetSelectMethod == 0 && crit.ExcludeNotSelf == 0 && crit.ExcludeSimilarCards == 0 && crit.ExcludeTargetted == 0
                && crit.IncludeSpells == 0 && crit.IncludeWhispers == 0 && crit.IncludeWeapons == 0 && crit.IncludeHeroParts == 0 && crit.ChosenArmy == 0 && crit.ArmyFilter == 0 && crit.ExcludeRace == 0 && crit.ExcludeTrait == 0
                && crit.AttackFilter == 0 && crit.AttackFilterOption == 0 && crit.CurrentHealthFilter == 0 && crit.CurrentHealthFilterOption == 0 && crit.ManaCostFilter == 0 && crit.ManaCostFilterOption == 0 && crit.RarityFilter == 0 && crit.RarityFilterOption == 0
                && crit.SpellType == 0 && crit.SelectFromChooseResolution == 0 && (crit.PlayerTurn == -1 || crit.PlayerTurn == 0)
                && (crit.FilterSpecificCardIds == null || crit.FilterSpecificCardIds.Length == 0) && (crit.ExcludeEnchantmentIds == null || crit.ExcludeEnchantmentIds.Length == 0), "data.EC7.runtime.criteria36.ta10_friendly_minions_self_only",
                crit == null ? "null/ver=" + c7.AbilityTargetCriteriaVersioned : "ta=" + crit.TargetsAffected + " fr=" + crit.FriendlyUnits + " en=" + crit.EnemyUnits + " hero=" + crit.IncludeHero + " min=" + crit.IncludeMinions + " rem=" + crit.IncludeRemnants + " self=" + crit.IncludeSelf + " max=" + crit.MaxTargets + " pt=" + crit.PlayerTurn);
            R.Ok(c7.AbilityTargetCriteriaAt(0, 1) == null, "data.EC7.runtime.noSecondCriteriaRow", c7.AbilityTargetCriteriaAt(0, 1) == null ? "null" : "not null");
            var buffs = CardDatabase.AbilityBuffsOf(c7);
            var b0 = buffs != null && buffs.Count == 1 ? buffs[0] : null;
            R.Ok(b0 != null && b0.Ab == 0 && b0.Lg == 0 && !b0.IsHandBuff && b0.BuffType == 1 && b0.RangeAttackChange == 2 && b0.MeleeAttackChange == 0 && b0.ArmourChange == 0 && b0.HealthChange == 0
                && b0.RangeAttackValueOptions == 0 && b0.MeleeAttackValueOptions == 0 && b0.ArmourValueOptions == 0 && b0.HealthValueOptions == 0 && b0.CostChange == 0 && b0.RandomValueChange == 0
                && b0.Trait == 0 && b0.TraitValue == 0 && b0.NewRace == 0 && b0.PermanentBuff == 0 && b0.DoNotStack == 0 && b0.MarkOfChaosType == 0 && b0.DaemonHostType == 0 && b0.MutationType == 0 && b0.Extrinsic == 0 && b0.ExtrinsicVariable == 0
                && b0.UntilEndOfTurn == 0 && b0.UntilPlayerTurnStart == 0 && b0.UntilEnemyTurnStart == 0 && b0.UntilFollowingPlayerTurnStart == 0 && b0.UntilNextAttack == 0 && string.IsNullOrEmpty(b0.EnchantmentId) && b0.EnchantmentPathId == 0,
                "data.EC7.runtime.abilityBuffs.single_permanent_addStats_range+2", b0 == null ? "count=" + (buffs == null ? -1 : buffs.Count) : "ab=" + b0.Ab + " lg=" + b0.Lg + " hand=" + b0.IsHandBuff + " type=" + b0.BuffType + " m=" + b0.MeleeAttackChange + " r=" + b0.RangeAttackChange + " a=" + b0.ArmourChange + " h=" + b0.HealthChange);
            var d0 = c7.AbilityDamageAt(0, 0); var sm0 = c7.AbilitySummonAt(0, 0);
            R.Ok(d0 != null && d0.Ab == 0 && d0.Lg == 0 && d0.Min == 0 && d0.Max == 0 && d0.ValueOptions == 0 && d0.Type == 0, "data.EC7.runtime.abilityDamage.zeroPlaceholder", d0 == null ? "null" : d0.Min + "/" + d0.Max + "/" + d0.ValueOptions + "/" + d0.Type);
            R.Ok(c7.HasAbilityDamage && c7.HasAbilityHeal && c7.HasAbilityManaBuff && c7.HasAbilitySummon && c7.AbilityHealAt(0, 0) == null && c7.AbilityManaBuffAt(0, 0) == null && c7.AbilityHealSole() == null && c7.AbilityManaBuffSole() == null, "data.EC7.runtime.healMana.neutral", "heal=" + (c7.AbilityHealAt(0, 0) == null ? "null" : "row") + " mana=" + (c7.AbilityManaBuffAt(0, 0) == null ? "null" : "row"));
            R.Ok(sm0 != null && sm0.Ab == 0 && sm0.Lg == 0 && (sm0.UnitsToSummon == null || sm0.UnitsToSummon.Length == 0) && sm0.IsForEnemy == 0 && sm0.CreateAtPos == 0 && sm0.MoveToPos == 0 && sm0.SummonAllTargets == 0 && sm0.ChooseCardInPlay == 0 && sm0.KeepEffects == 0 && sm0.ShouldRemoveFromCemetery == 0, "data.EC7.runtime.abilitySummon.zeroPlaceholder", sm0 == null ? "null" : "ids=" + (sm0.UnitsToSummon == null ? "null" : sm0.UnitsToSummon.Length.ToString()) + " flags=" + sm0.IsForEnemy + "/" + sm0.CreateAtPos + "/" + sm0.MoveToPos);
            R.Ok(c7.ConditionsVersioned && c7.Conditions != null && c7.Conditions.Count == 0 && c7.AbilityActingCriteriaVersioned && c7.AbilityActingCriteriaRowCount == 0 && c7.AbilityLevelCriteriaVersioned && c7.AbilityLevelCriteriaRowCount == 0, "data.EC7.runtime.conditionsActingLevel.empty", "conds=" + (c7.Conditions == null ? -1 : c7.Conditions.Count) + " acting=" + c7.AbilityActingCriteriaRowCount + " level=" + c7.AbilityLevelCriteriaRowCount);
        }

        // ---------------- BL73 snapshot / truth / runtime projection ----------------
        var cb = Get(pool, "BL73");
        R.Ok(cb != null, "data.BL73.present", cb == null ? "null" : cb.Name);
        if (cb != null)
        {
            var snaps = RuleCore.StructuredAtomSnapshotForTest(cb); var s = snaps != null && snaps.Length == 1 ? snaps[0] : null;
            R.Ok(s != null && s.CardId == "BL73" && s.Name == "Malicious Volleys" && s.Lane == LaneBl73 && s.Atom == "FixedDamage+Stun" && s.Keyword == null && s.TriggerNumber == 0 && s.Amount == 2,
                "data.BL73.snapshot.head", s == null ? "null" : s.CardId + "/" + s.Name + "/" + s.Lane + "/" + s.Atom + "/kw=" + (s.Keyword ?? "null") + "/trig" + s.TriggerNumber + "/amt" + s.Amount);
            R.Ok(s != null && s.StepKinds != null && s.StepKinds.Length == 2 && s.StepKinds[0] == "FixedDamage" && s.StepKinds[1] == "Stun" && s.StepAmounts != null && s.StepAmounts.Length == 2 && s.StepAmounts[0] == 2 && s.StepAmounts[1] == 0,
                "data.BL73.snapshot.twoStepsOrdered.FixedDamage2_Stun0", s == null ? "null" : string.Join("+", s.StepKinds ?? new string[0]) + "/" + string.Join(",", s.StepAmounts ?? new int[0]));
            R.Ok(s != null && s.StepTargetShapes != null && s.StepTargetShapes.Length == 2 && s.StepTargetShapes[0] == ShapeTa30 && s.StepTargetShapes[1] == ShapeTa90, "data.BL73.snapshot.targetShapes.ta30chosen_ta90enemyMinions", s == null || s.StepTargetShapes == null ? "null" : string.Join("→", s.StepTargetShapes));
            R.Ok(s != null && s.StepMelee != null && s.StepMelee.Length == 2 && s.StepMelee[0] == 0 && s.StepMelee[1] == 0 && s.StepRanged[0] == 0 && s.StepRanged[1] == 0 && s.StepArmour[0] == 0 && s.StepArmour[1] == 0 && s.StepHealth[0] == 0 && s.StepHealth[1] == 0, "data.BL73.snapshot.noAddStatsDeltas", "all zero");
            R.Ok(RuleCore.StructuredAtomOwnsDamageStunTa90TacticForTest(cb), "data.BL73.ownsV5Ta90Lane", "owns v5 ta90 lane");
            R.Ok(!RuleCore.StructuredAtomOwnsTacticBodyForTest(cb) && !RuleCore.StructuredAtomOwnsBuffOthersTacticForTest(cb), "data.BL73.notOldV2NotV4Predicates", "old ForTest predicates must stay AM42/ASH45 and AM74/GOF98/TL44");
            R.Ok(!RuleCore.StructuredAtomOwnsKeywordForTest(cb, "regiment") && !RuleCore.StructuredAtomOwnsKeywordForTest(cb, "ecstasy") && RuleCore.StructuredAtomKeywordForCardForTest(cb) == null && !RuleCore.StructuredAtomOwnsFriendlyAddStatsKeywordForTest(cb), "data.BL73.notKeywordLanes", "tactic must not be keyword lane");

            var tc = CardAbilitiesTruth.Find("BL73");
            var ab = tc != null && tc.abilities != null && tc.abilities.Length == 1 ? tc.abilities[0] : null;
            var lg0 = ab != null && ab.logic != null && ab.logic.Length == 2 ? ab.logic[0] : null;
            var lg1 = ab != null && ab.logic != null && ab.logic.Length == 2 ? ab.logic[1] : null;
            R.Ok(tc != null && tc.cardType == 20 && tc.hasActiveAbility == 0 && tc.hasAlternativeAbility == 0 && tc.targeted == 1 && tc.abilities != null && tc.abilities.Length == 1, "data.BL73.truth.cardShape.tacticTargeted", tc == null ? "null" : "cardType=" + tc.cardType + " ab=" + (tc.abilities == null ? -1 : tc.abilities.Length));
            R.Ok(ab != null && ab.trigger == 0 && ab.triggerValue == 0 && ab.priority == 0 && ab.abilityContext == 0 && ab.randomAbilityChoice == 0 && ab.logic != null && ab.logic.Length == 2, "data.BL73.truth.abilityHead.trigger0_twoRows", ab == null ? "null" : "trig=" + ab.trigger + " ctx=" + ab.abilityContext + " rows=" + (ab.logic == null ? -1 : ab.logic.Length));
            R.Ok(lg0 != null && lg0.chosenAbility == 10 && lg0.damage != null && lg0.damage.minDamage == 2 && lg0.damage.maxDamage == 2 && lg0.damage.damageType == 0 && lg0.damage.valueOptions == 0 && lg0.targetCriteria != null && lg0.targetCriteria.targetsAffected == 30 && lg0.playersAffected == 0 && lg0.furtherMultiplier == 0 && lg0.chanceOfHappening == 0,
                "data.BL73.truth.row0.ca10_fixed2normal_ta30", lg0 == null ? "null" : "ca=" + lg0.chosenAbility + " dmg=" + (lg0.damage == null ? "null" : lg0.damage.minDamage + "-" + lg0.damage.maxDamage + "/t" + lg0.damage.damageType + "/vo" + lg0.damage.valueOptions));
            R.Ok(lg1 != null && lg1.chosenAbility == 130 && lg1.targetCriteria != null && lg1.targetCriteria.targetsAffected == 90 && lg1.targetCriteria.enemyUnits == 1 && lg1.targetCriteria.friendlyUnits == 0 && lg1.targetCriteria.includeMinions == 1 && lg1.targetCriteria.includeHero == 0 && lg1.targetCriteria.includeRemnants == 0 && lg1.targetCriteria.includeSelf == 0
                && lg1.targetCriteria.keywordFilter == 0 && lg1.targetCriteria.traitsFilter == 0 && lg1.targetCriteria.maxTargets == 0 && lg1.targetCriteria.targetSelectMethod == 0 && lg1.targetCriteria.conditionsFilter == 0 && lg1.targetCriteria.excludeCondition == 0,
                "data.BL73.truth.row1.ca130_ta90_enemyMinionsOnly", lg1 == null ? "null" : "ca=" + lg1.chosenAbility + " ta=" + (lg1.targetCriteria == null ? -1 : lg1.targetCriteria.targetsAffected) + " en=" + (lg1.targetCriteria == null ? -1 : lg1.targetCriteria.enemyUnits) + " min=" + (lg1.targetCriteria == null ? -1 : lg1.targetCriteria.includeMinions) + " hero=" + (lg1.targetCriteria == null ? -1 : lg1.targetCriteria.includeHero) + " rem=" + (lg1.targetCriteria == null ? -1 : lg1.targetCriteria.includeRemnants));
            R.Ok(lg1 != null && lg1.damage != null && lg1.damage.minDamage == 2 && lg1.damage.maxDamage == 2 && lg1.damage.damageType == 0 && lg1.damage.valueOptions == 0 && lg1.playersAffected == 0 && lg1.furtherMultiplier == 0 && lg1.chanceOfHappening == 0 && lg1.checkIfCasterInPlay == 0 && (lg1.buff == null || (lg1.buff.buffType == 0 && lg1.buff.meleeAttackChange == 0 && lg1.buff.rangeAttackChange == 0 && lg1.buff.armourChange == 0 && lg1.buff.healthChange == 0 && lg1.buff.trait == 0 && lg1.buff.costChange == 0 && lg1.buff.untilEndOfTurn == 0 && lg1.buff.extrinsic == 0)),
                "data.BL73.truth.row1.dormantDamage_2_2_type0_vo0_otherPayloadNeutral", lg1 == null || lg1.damage == null ? "null" : lg1.damage.minDamage + "-" + lg1.damage.maxDamage + "/t" + lg1.damage.damageType + "/vo" + lg1.damage.valueOptions + " buff=" + (lg1.buff == null ? "null" : "type" + lg1.buff.buffType + "/m" + lg1.buff.meleeAttackChange + "/r" + lg1.buff.rangeAttackChange + "/a" + lg1.buff.armourChange + "/h" + lg1.buff.healthChange));
            string cab = ab != null ? RuleCore.StructuredGatedTraitGateCanonForTest(ab) : null;
            string c0 = lg0 != null ? RuleCore.StructuredGatedTraitLogicCanonForTest(lg0) : null;
            string c1 = lg1 != null ? RuleCore.StructuredGatedTraitLogicCanonForTest(lg1) : null;
            R.Ok(ab != null && cab == null && c0 == Bl73Canon0 && c1 == Bl73Canon1, "data.BL73.truth.canonExact", "ability=[" + (cab ?? "null") + "] c0=[" + (c0 ?? "null") + "] c1=[" + (c1 ?? "null") + "]");

            R.Ok(cb.Type == "tactic" && cb.CardType == 20 && !cb.IsUnit && cb.Cost == 2 && cb.Targeted != 0, "data.BL73.runtime.tacticTargetedCost2", cb.Type + "/" + cb.CardType + "/isUnit=" + cb.IsUnit + "/cost=" + cb.Cost + "/targeted=" + cb.Targeted);
            var rows = cb.TriggerAbilityRowsOf(0);
            var r0 = rows != null && rows.Length == 2 ? rows[0] : null; var r1 = rows != null && rows.Length == 2 ? rows[1] : null;
            R.Ok(r0 != null && r0.Ab == 0 && r0.Lg == 0 && r0.Trigger == 0 && r0.TriggerValue == 0 && r0.Ca == 10 && r0.Pa == 0 && r0.Ta == -1 && r0.Fm == -1 && r0.Mult == -1
                && r1 != null && r1.Ab == 0 && r1.Lg == 1 && r1.Trigger == 0 && r1.TriggerValue == 0 && r1.Ca == 130 && r1.Pa == 0 && r1.Ta == -1 && r1.Fm == -1 && r1.Mult == -1,
                "data.BL73.runtime.triggerRows0.twoRows_ca10_ca130_sentinel-1", rows == null ? "null" : "n=" + rows.Length + (r0 != null ? " r0=" + r0.Ab + "/" + r0.Lg + "/" + r0.Ca + "/" + r0.Pa + "/ta" + r0.Ta + "/fm" + r0.Fm + "/mult" + r0.Mult : "") + (r1 != null ? " r1=" + r1.Ab + "/" + r1.Lg + "/" + r1.Ca + "/" + r1.Pa + "/ta" + r1.Ta + "/fm" + r1.Fm + "/mult" + r1.Mult : ""));
            var cr0 = cb.AbilityTargetCriteriaVersioned ? cb.AbilityTargetCriteriaAt(0, 0) : null; var cr1 = cb.AbilityTargetCriteriaVersioned ? cb.AbilityTargetCriteriaAt(0, 1) : null;
            R.Ok(cr0 != null && cr0.TargetsAffected == 30 && cr0.FriendlyUnits == 0 && cr0.EnemyUnits == 0 && cr0.IncludeHero == 0 && cr0.IncludeMinions == 0 && cr0.IncludeRemnants == 0 && cr0.IncludeSelf == 0 && cr0.KeywordFilter == 0 && cr0.TraitsFilter == 0 && cr0.MaxTargets == 0 && cr0.TargetSelectMethod == 0 && cr0.PlayerTurn == -1,
                "data.BL73.runtime.criteria(0,0).ta30_only", cr0 == null ? "null" : "ta=" + cr0.TargetsAffected + " pt=" + cr0.PlayerTurn + " fr=" + cr0.FriendlyUnits + " en=" + cr0.EnemyUnits + " hero=" + cr0.IncludeHero + " min=" + cr0.IncludeMinions + " rem=" + cr0.IncludeRemnants + " self=" + cr0.IncludeSelf);
            R.Ok(cr1 != null && cr1.TargetsAffected == 90 && cr1.FriendlyUnits == 0 && cr1.EnemyUnits == 1 && cr1.IncludeHero == 0 && cr1.IncludeMinions == 1 && cr1.IncludeRemnants == 0 && cr1.IncludeSelf == 0 && cr1.KeywordFilter == 0 && cr1.ExcludeRace == 0 && cr1.TraitsFilter == 0 && cr1.ExcludeTrait == 0 && cr1.MaxTargets == 0 && cr1.TargetSelectMethod == 0
                && cr1.IncludeSpells == 0 && cr1.IncludeWhispers == 0 && cr1.IncludeWeapons == 0 && cr1.IncludeHeroParts == 0 && cr1.ExcludeNotSelf == 0 && cr1.ExcludeSimilarCards == 0 && cr1.ExcludeTargetted == 0 && cr1.ExcludeFriendlyHero == 0 && cr1.ExcludeEnemyHero == 0 && cr1.ChosenArmy == 0 && cr1.ArmyFilter == 0
                && cr1.AttackFilter == 0 && cr1.AttackFilterOption == 0 && cr1.CurrentHealthFilter == 0 && cr1.CurrentHealthFilterOption == 0 && cr1.ManaCostFilter == 0 && cr1.ManaCostFilterOption == 0 && cr1.RarityFilter == 0 && cr1.RarityFilterOption == 0 && cr1.SpellType == 0 && cr1.SelectFromChooseResolution == 0 && cr1.PlayerTurn == -1,
                "data.BL73.runtime.criteria(0,1).ta90_enemyMinionsOnly", cr1 == null ? "null" : "ta=" + cr1.TargetsAffected + " fr=" + cr1.FriendlyUnits + " en=" + cr1.EnemyUnits + " hero=" + cr1.IncludeHero + " min=" + cr1.IncludeMinions + " rem=" + cr1.IncludeRemnants + " self=" + cr1.IncludeSelf + " kw=" + cr1.KeywordFilter + " max=" + cr1.MaxTargets + " pt=" + cr1.PlayerTurn);
            var buffs = CardDatabase.AbilityBuffsOf(cb);
            R.Ok(buffs == null || buffs.Count == 0, "data.BL73.runtime.abilityBuffs.empty", buffs == null ? "null" : buffs.Count.ToString());
            var rd0 = cb.AbilityDamageAt(0, 0); var rd1 = cb.AbilityDamageAt(0, 1);
            R.Ok(rd0 != null && rd0.Ab == 0 && rd0.Lg == 0 && rd0.Min == 2 && rd0.Max == 2 && rd0.Type == 0 && rd0.ValueOptions == 0, "data.BL73.runtime.abilityDamage(0,0).fixed2normal", rd0 == null ? "null" : rd0.Ab + "/" + rd0.Lg + " " + rd0.Min + "-" + rd0.Max + "/t" + rd0.Type + "/vo" + rd0.ValueOptions);
            R.Ok(rd1 != null && rd1.Ab == 0 && rd1.Lg == 1 && rd1.Min == 2 && rd1.Max == 2 && rd1.Type == 0 && rd1.ValueOptions == 0, "data.BL73.runtime.abilityDamage(0,1).dormantProjection2normal", rd1 == null ? "null" : rd1.Ab + "/" + rd1.Lg + " " + rd1.Min + "-" + rd1.Max + "/t" + rd1.Type + "/vo" + rd1.ValueOptions);
            var sm0 = cb.AbilitySummonAt(0, 0); var sm1 = cb.AbilitySummonAt(0, 1);
            R.Ok(cb.HasAbilityDamage && cb.HasAbilityHeal && cb.HasAbilityManaBuff && cb.HasAbilitySummon && cb.AbilityHealAt(0, 0) == null && cb.AbilityHealAt(0, 1) == null && cb.AbilityManaBuffAt(0, 0) == null && cb.AbilityManaBuffAt(0, 1) == null && cb.AbilityHealSole() == null && cb.AbilityManaBuffSole() == null, "data.BL73.runtime.healMana.allNull", "heal/mana neutral");
            R.Ok(sm0 != null && sm0.Ab == 0 && sm0.Lg == 0 && (sm0.UnitsToSummon == null || sm0.UnitsToSummon.Length == 0) && sm0.IsForEnemy == 0 && sm0.CreateAtPos == 0 && sm0.MoveToPos == 0 && sm0.SummonAllTargets == 0 && sm0.ChooseCardInPlay == 0 && sm0.KeepEffects == 0 && sm0.ShouldRemoveFromCemetery == 0
                && sm1 != null && sm1.Ab == 0 && sm1.Lg == 1 && (sm1.UnitsToSummon == null || sm1.UnitsToSummon.Length == 0) && sm1.IsForEnemy == 0 && sm1.CreateAtPos == 0 && sm1.MoveToPos == 0 && sm1.SummonAllTargets == 0 && sm1.ChooseCardInPlay == 0 && sm1.KeepEffects == 0 && sm1.ShouldRemoveFromCemetery == 0,
                "data.BL73.runtime.abilitySummon.twoZeroPlaceholders", (sm0 == null ? "null" : sm0.Ab + "/" + sm0.Lg) + " | " + (sm1 == null ? "null" : sm1.Ab + "/" + sm1.Lg));
            R.Ok(cb.ConditionsVersioned && cb.Conditions != null && cb.Conditions.Count == 0 && cb.AbilityActingCriteriaVersioned && cb.AbilityActingCriteriaRowCount == 0 && cb.AbilityLevelCriteriaVersioned && cb.AbilityLevelCriteriaRowCount == 0, "data.BL73.runtime.conditionsActingLevel.empty", "conds=" + (cb.Conditions == null ? -1 : cb.Conditions.Count) + " acting=" + cb.AbilityActingCriteriaRowCount + " level=" + cb.AbilityLevelCriteriaRowCount);
        }

        // 邻形 / 旧负向：仍不归原子引擎（含 EC7 的 ecstasy/EC 邻域与 BL73 的战术邻域）
        string[] notOurs = { "EC19", "EC28", "EC30", "ASH39", "AM68", "GOF30", "BL50", "GOF74", "SAU44", "GOF31", "TL31", "UM41", "GSC43", "TAU49", "BL39", "GSC37", "SOR56" };
        for (int i = 0; i < notOurs.Length; i++)
        {
            var c = Get(pool, notOurs[i]);
            var snaps = c == null ? null : RuleCore.StructuredAtomSnapshotForTest(c);
            R.Ok(c != null && (snaps == null || snaps.Length == 0) && RuleCore.StructuredAtomKeywordForCardForTest(c) == null && !RuleCore.StructuredAtomOwnsFriendlyAddStatsKeywordForTest(c) && !RuleCore.StructuredAtomOwnsDamageStunTa90TacticForTest(c), "data.notOurs." + notOurs[i], c == null ? "missing" : "must not be atom-claimed");
        }
        R.Ok(ZeroCounts(), "data.end.zeroCounts", Counters());
        ResetMine();
    }

    // ==================================================================================================
    //  POS
    // ==================================================================================================
    static void PosEc7NaturalHurt(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 1);
        var carrier = PlaceReady(ctx, 0, 0, Get(pool, "EC7"));
        var allyA = PlaceReady(ctx, 0, 1, FakeUnit("B496_ALLY_A", 3, 4, 1, KwInfantry));
        var allyB = PlaceReady(ctx, 0, 5, FakeUnit("B496_ALLY_B", 2, 5, 2, KwBeast));
        var allyRem = PlaceReady(ctx, 0, 7, FakeUnit("B496_ALLY_REM", 1, 3, 0, KwInfantry));
        var hero0 = ctx.Players[0].Warlord;
        var enemy = PlaceReady(ctx, 1, 0, FakeUnit("B496_ENEMY", 2, 4, 1, KwInfantry));
        var enemyRem = PlaceReady(ctx, 1, 1, FakeUnit("B496_ENEMY_REM", 2, 4, 5, KwInfantry));
        var hero1 = ctx.Players[1].Warlord;
        R.Ok(carrier != null && allyA != null && allyB != null && allyRem != null && hero0 != null && enemy != null && enemyRem != null && hero1 != null, "pos.EC7.setup", carrier == null ? "null" : Stat(carrier));
        if (carrier == null || allyA == null || allyB == null || allyRem == null || hero0 == null || enemy == null || enemyRem == null || hero1 == null) return;
        allyRem.IsRemnant = true; enemyRem.IsRemnant = true;
        int cAtk = carrier.Attack, cRng = carrier.RangedAttack, cArm = carrier.Armor, cHp = carrier.Health, cMhp = carrier.MaxHealth;
        int aAtk = allyA.Attack, aRng = allyA.RangedAttack, bAtk = allyB.Attack, bRng = allyB.RangedAttack, remRng = allyRem.RangedAttack;
        string sHero0 = Stat(hero0), sEnemy = Stat(enemy), sEnemyRem = Stat(enemyRem), sHero1 = Stat(hero1), sRem = Stat(allyRem);
        int ev0 = ctx.Events.Count; int ri0 = ctx.RandomNumbersIndex; int en0 = ctx.Players[0].Energy;
        int dealt = RuleCore.HurtWithSourceForTest(ctx, carrier, 2, "B496_EC7_SELF_HURT");
        RuleCore.PumpActionQueues(ctx);
        R.Ok(dealt == 2 && carrier.Health == cHp - 2 && carrier.IsAlive && cHp == 5 && carrier.Health == 3, "pos.EC7.selfHurt2.crossesEcstasy3", "dealt=" + dealt + " hp " + cHp + "→" + carrier.Health + " alive=" + carrier.IsAlive);
        R.Ok(carrier.RangedAttack == cRng + 2 && carrier.Attack == cAtk && carrier.Armor == cArm && carrier.MaxHealth == cMhp, "pos.EC7.self.isFriendlyTroop.ranged+2_once", Stat(carrier));
        R.Ok(allyA.RangedAttack == aRng + 2 && allyA.Attack == aAtk && allyA.Health == 4, "pos.EC7.allyA(infantry).ranged+2", Stat(allyA));
        R.Ok(allyB.RangedAttack == bRng + 2 && allyB.Attack == bAtk && allyB.Health == 5, "pos.EC7.allyB(beast).ranged+2", Stat(allyB));
        R.Ok(allyRem.RangedAttack == remRng && Stat(allyRem) == sRem, "pos.EC7.friendlyRemnant.excluded", Stat(allyRem));
        R.Ok(Stat(hero0) == sHero0 && Stat(enemy) == sEnemy && Stat(enemyRem) == sEnemyRem && Stat(hero1) == sHero1, "pos.EC7.friendlyWarlord_enemyUnit_enemyRemnant_enemyWarlord.untouched", "hero0=" + Stat(hero0) + " enemy=" + Stat(enemy) + " enemyRem=" + Stat(enemyRem) + " hero1=" + Stat(hero1));
        R.Ok(ctx.RandomNumbersIndex == ri0 && ctx.Players[0].Energy == en0, "pos.EC7.noRngNoEnergy", "rng " + ri0 + "→" + ctx.RandomNumbersIndex + " energy " + en0 + "→" + ctx.Players[0].Energy);
        R.Ok(Exec == 1 && Steps == 1 && Buffed == 3 && Applied == 0 && Stunned == 0 && Declined == 0 && Drift == 0, "pos.EC7.counters.exec1_steps1_buffed3", Counters());
        string mark = "原子引擎[AddStats]·EC7·ecstasy";
        int iCross = LogIdx(ctx, ev0, "**狂喜 3**越过阈值"); int iTrig = LogIdx(ctx, ev0, "触发 ECSTASY"); int iAtom = LogIdx(ctx, ev0, mark + "：trigger 715");
        R.Ok(iCross >= 0 && iTrig > iCross && iAtom > iTrig, "pos.EC7.logs.ecstasyCrossThenTriggerThenAtom", "iCross=" + iCross + " iTrig=" + iTrig + " iAtom=" + iAtom + " " + Tail(ctx, ev0, 8));
        string L = iAtom >= 0 ? ctx.Events[iAtom] : ""; string S = string.Join("\n", ctx.Events.GetRange(ev0, ctx.Events.Count - ev0).ToArray());
        R.Ok(L.IndexOf("trigger 715", StringComparison.Ordinal) >= 0 && L.IndexOf("ca30 buffOthers", StringComparison.Ordinal) >= 0 && L.IndexOf(ShapeEc7, StringComparison.Ordinal) >= 0 && L.IndexOf("fold=1", StringComparison.Ordinal) >= 0 && L.IndexOf("ranged+2", StringComparison.Ordinal) >= 0 && L.IndexOf("生效 3/3 个目标", StringComparison.Ordinal) >= 0, "pos.EC7.log.summaryLine", L);
        int pSelf = L.IndexOf("Tormentor Obsessionist(slot=0,自己)", StringComparison.Ordinal); int pA = L.IndexOf("B496_ALLY_A(slot=1)", StringComparison.Ordinal); int pB = L.IndexOf("B496_ALLY_B(slot=5)", StringComparison.Ordinal);
        R.Ok(pSelf >= 0 && pA > pSelf && pB > pA, "pos.EC7.log.perTarget.playOrder_self_allyA_allyB", "pSelf=" + pSelf + " pA=" + pA + " pB=" + pB + " " + L);
        R.Ok(L.IndexOf("RangedAttack " + cRng + "→" + (cRng + 2), StringComparison.Ordinal) >= 0 && L.IndexOf("RangedAttack " + aRng + "→" + (aRng + 2), StringComparison.Ordinal) >= 0 && L.IndexOf("RangedAttack " + bRng + "→" + (bRng + 2), StringComparison.Ordinal) >= 0, "pos.EC7.log.perTarget.beforeAfterRanged", L);
        R.Ok(L.IndexOf("B496_ALLY_REM", StringComparison.Ordinal) < 0 && L.IndexOf("B496_HERO0", StringComparison.Ordinal) < 0 && L.IndexOf("B496_HERO1", StringComparison.Ordinal) < 0 && L.IndexOf("B496_ENEMY", StringComparison.Ordinal) < 0, "pos.EC7.log.excludedTargetsNotListed", L);
        R.Ok(L.IndexOf("Attack " + cAtk + "→" + cAtk, StringComparison.Ordinal) >= 0 && L.IndexOf("Armour " + cArm + "→" + cArm, StringComparison.Ordinal) >= 0 && L.IndexOf("Health 3/5→3/5", StringComparison.Ordinal) >= 0, "pos.EC7.log.otherStatsBeforeAfterUnchanged", L);
        int atomLines = 0; for (int i = ev0; i < ctx.Events.Count; i++) if ((ctx.Events[i] ?? "").IndexOf("原子引擎[", StringComparison.Ordinal) >= 0) atomLines++;
        R.Ok(atomLines == 1, "pos.EC7.singleAtomLogLine.noLegacyDoubleRun", "atomLines=" + atomLines + " tail=" + Tail(ctx, ev0, 8));
        R.Ok(carrier.RangedAttack == cRng + 2 && allyA.RangedAttack == aRng + 2 && allyB.RangedAttack == bRng + 2, "pos.EC7.exactlyOnceNotDoubleApplied", Stat(carrier) + " | " + Stat(allyA) + " | " + Stat(allyB));
    }

    static void PosBl73NonLethal(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 2);
        var m = PlaceReady(ctx, 1, 0, FakeUnit("B496_BL_M5", 1, 5, 0, KwInfantry));
        int hp0 = m != null ? m.Health : -1; int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count; int e0 = ctx.Players[0].Energy; int hand0 = ctx.Players[0].Hand.Count;
        int code = PlayTacticFromHand(ctx, Get(pool, "BL73"), 0);
        R.Ok(code == RuleCodes.OK, "pos.BL73.nonLethal.naturalPlay.OK", "code=" + code + " " + Tail(ctx, ev0, 8));
        R.Ok(m != null && m.Health == hp0 - 2 && m.Health == 3 && m.IsAlive, "pos.BL73.nonLethal.hp5to3.alive", Stat(m));
        R.Ok(IsStunned(m) && m.IsStunned, "pos.BL73.nonLethal.enemyTroopStunned", Stat(m));
        R.Ok(m != null && m.Attack == 1 && m.Armor == 0, "pos.BL73.nonLethal.otherStatsUntouched", Stat(m));
        R.Ok(ctx.Players[0].Energy == e0 - 2 && ctx.Players[0].Hand.Count == hand0, "pos.BL73.nonLethal.paid2AndLeftHand", "energy " + e0 + "→" + ctx.Players[0].Energy + " hand " + hand0 + "→" + ctx.Players[0].Hand.Count);
        R.Ok(ctx.RandomNumbersIndex == ri0, "pos.BL73.nonLethal.noRngConsumed", "rng " + ri0 + "→" + ctx.RandomNumbersIndex);
        R.Ok(Exec == 1 && Steps == 2 && Applied == 1 && Stunned == 1 && Buffed == 0 && Declined == 0 && Drift == 0, "pos.BL73.nonLethal.counters.exec1_steps2_applied1_stunned1", Counters());
        string byD = "原子引擎[FixedDamage]·BL73·step0"; string byS = "原子引擎[Stun]·BL73·step1"; string byT = "原子引擎[FixedDamage+Stun]·BL73·tactic";
        int iWave = LogIdx(ctx, ev0, byD + "：`chosenAbility 10`"); int iStep0 = LogIdx(ctx, ev0, byD + "：组合步骤 0/2"); int iStunInner = LogIdx(ctx, ev0, byS + "：`chosenAbility 130`"); int iStep1 = LogIdx(ctx, ev0, byS + "：组合步骤 1/2"); int iSum = LogIdx(ctx, ev0, byT + "：按 truth logic 行序组合结算完成 2 步");
        R.Ok(iWave >= 0 && iStep0 > iWave && iStunInner > iStep0 && iStep1 > iStunInner && iSum > iStep1, "pos.BL73.nonLethal.logs.order.row0Hurt_then_row1Stun_then_summary", "iWave=" + iWave + " iStep0=" + iStep0 + " iStunInner=" + iStunInner + " iStep1=" + iStep1 + " iSum=" + iSum + " " + Tail(ctx, ev0, 12));
        string LW = iWave >= 0 ? ctx.Events[iWave] : ""; string L0 = iStep0 >= 0 ? ctx.Events[iStep0] : ""; string L1 = iStep1 >= 0 ? ctx.Events[iStep1] : ""; string LS = iSum >= 0 ? ctx.Events[iSum] : "";
        R.Ok(LW.IndexOf("truth 结构化波3·固定值 2", StringComparison.Ordinal) >= 0 && L0.IndexOf("doDamage 固定 2 点", StringComparison.Ordinal) >= 0 && L0.IndexOf("ta30 点定目标", StringComparison.Ordinal) >= 0 && L0.IndexOf("命中 1", StringComparison.Ordinal) >= 0, "pos.BL73.nonLethal.log.row0.fixed2HurtHit1", LW + " || " + L0);
        R.Ok(L1.IndexOf(ShapeTa90, StringComparison.Ordinal) >= 0 && L1.IndexOf("ta90 仅敌方非残骸部队", StringComparison.Ordinal) >= 0 && L1.IndexOf("truth 行内 damage 休眠不施放", StringComparison.Ordinal) >= 0 && L1.IndexOf("1/1 个目标结算", StringComparison.Ordinal) >= 0 && L1.IndexOf("chosen=B496_BL_M5", StringComparison.Ordinal) >= 0 && L1.IndexOf(",已死", StringComparison.Ordinal) < 0 && L1.IndexOf(",残骸", StringComparison.Ordinal) < 0, "pos.BL73.nonLethal.log.row1.oneEnemyMinionStunned", L1);
        R.Ok(LS.IndexOf("damageHits=1 stunned=1", StringComparison.Ordinal) >= 0 && LS.IndexOf("2 步", StringComparison.Ordinal) >= 0, "pos.BL73.nonLethal.log.summary", LS);
    }

    static void PosBl73Lethal(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 3);
        var m = PlaceReady(ctx, 1, 0, FakeUnit("B496_BL_LETHAL", 1, 2, 0, KwInfantry));
        int hp0 = m != null ? m.Health : -1; int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count; int e0 = ctx.Players[0].Energy;
        int code = PlayTacticFromHand(ctx, Get(pool, "BL73"), 0);
        R.Ok(code == RuleCodes.OK, "pos.BL73.lethal.naturalPlay.OK", "code=" + code + " " + Tail(ctx, ev0, 10));
        R.Ok(m != null && hp0 == 2 && m.Health == 0 && !m.IsAlive, "pos.BL73.lethal.hp2to0.deadByRow0", Stat(m));
        R.Ok(m != null && !m.Has(KeywordTable.Stun) && !m.IsStunned, "pos.BL73.lethal.deadTargetNotStunned", Stat(m));
        R.Ok(ctx.Players[0].Energy == e0 - 2 && ctx.RandomNumbersIndex == ri0, "pos.BL73.lethal.paid2_noRng", "energy " + e0 + "→" + ctx.Players[0].Energy + " rng " + ri0 + "→" + ctx.RandomNumbersIndex);
        R.Ok(Exec == 1 && Steps == 2 && Applied == 1 && Stunned == 0 && Buffed == 0 && Declined == 0 && Drift == 0, "pos.BL73.lethal.counters.exec1_steps2_applied1_stunned0", Counters());
        string byS = "原子引擎[Stun]·BL73·step1"; string byT = "原子引擎[FixedDamage+Stun]·BL73·tactic";
        int iStep0 = LogIdx(ctx, ev0, "原子引擎[FixedDamage]·BL73·step0：组合步骤 0/2"); int iStep1 = LogIdx(ctx, ev0, byS + "：组合步骤 1/2"); int iSum = LogIdx(ctx, ev0, byT + "：按 truth logic 行序组合结算完成 2 步");
        string L0 = iStep0 >= 0 ? ctx.Events[iStep0] : ""; string L1 = iStep1 >= 0 ? ctx.Events[iStep1] : ""; string LS = iSum >= 0 ? ctx.Events[iSum] : "";
        R.Ok(iStep0 >= 0 && iStep1 > iStep0 && iSum > iStep1 && L0.IndexOf("命中 1", StringComparison.Ordinal) >= 0, "pos.BL73.lethal.logs.order", "iStep0=" + iStep0 + " iStep1=" + iStep1 + " iSum=" + iSum + " " + Tail(ctx, ev0, 10));
        R.Ok(L1.IndexOf("0/1 个目标结算", StringComparison.Ordinal) >= 0 && L1.IndexOf("chosen=B496_BL_LETHAL,已死", StringComparison.Ordinal) >= 0 && L1.IndexOf("获得 trait stun", StringComparison.Ordinal) < 0, "pos.BL73.lethal.log.row1.deadNotStunned", L1);
        R.Ok(LS.IndexOf("damageHits=1 stunned=0", StringComparison.Ordinal) >= 0, "pos.BL73.lethal.log.summary", LS);
        R.Ok(LogIdx(ctx, ev0, "获得 trait stun(100)") < 0, "pos.BL73.lethal.noStunTraitApplied", Tail(ctx, ev0, 10));
    }

    // ==================================================================================================
    //  EDGE
    // ==================================================================================================
    static void EdgeEc7CarrierAlone(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 11);
        var carrier = PlaceReady(ctx, 0, 0, Get(pool, "EC7"));
        var hero0 = ctx.Players[0].Warlord;
        var enemy = PlaceReady(ctx, 1, 0, FakeUnit("B496_ALONE_ENEMY", 2, 4, 3, KwInfantry));
        var enemyRem = PlaceReady(ctx, 1, 1, FakeUnit("B496_ALONE_ENEMY_REM", 2, 4, 5, KwInfantry));
        var hero1 = ctx.Players[1].Warlord;
        if (carrier == null || hero0 == null || enemy == null || enemyRem == null || hero1 == null) { R.Ok(false, "edge.EC7.alone.setup", "null"); return; }
        enemyRem.IsRemnant = true;
        int cRng = carrier.RangedAttack, cAtk = carrier.Attack, cHp = carrier.Health; string sH0 = Stat(hero0), sE = Stat(enemy), sER = Stat(enemyRem), sH1 = Stat(hero1); int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count;
        bool called = RuleCore.FireTriggerAtForTest(ctx, carrier, "ecstasy", 0, 0);
        RuleCore.PumpActionQueues(ctx);
        R.Ok(carrier.RangedAttack == cRng + 2 && carrier.Attack == cAtk && carrier.Health == cHp, "edge.EC7.alone.onlySelfRanged+2", "called=" + called + " " + Stat(carrier));
        R.Ok(Stat(hero0) == sH0 && Stat(enemy) == sE && Stat(enemyRem) == sER && Stat(hero1) == sH1, "edge.EC7.alone.warlordsEnemyEnemyRemnantUntouched", "hero0=" + Stat(hero0) + " enemy=" + Stat(enemy) + " enemyRem=" + Stat(enemyRem) + " hero1=" + Stat(hero1));
        R.Ok(Exec == 1 && Steps == 1 && Buffed == 1 && Applied == 0 && Stunned == 0 && Declined == 0 && Drift == 0 && ctx.RandomNumbersIndex == ri0, "edge.EC7.alone.counters.buffed1_rng0", Counters());
        int iAtom = LogIdx(ctx, ev0, "原子引擎[AddStats]·EC7·ecstasy：trigger 715"); string L = iAtom >= 0 ? ctx.Events[iAtom] : "";
        R.Ok(iAtom >= 0 && L.IndexOf("生效 1/1 个目标", StringComparison.Ordinal) >= 0 && L.IndexOf("Tormentor Obsessionist(slot=0,自己)", StringComparison.Ordinal) >= 0 && L.IndexOf("B496_ALONE_ENEMY", StringComparison.Ordinal) < 0 && L.IndexOf("B496_HERO", StringComparison.Ordinal) < 0, "edge.EC7.alone.log.onlySelfListed", L);
    }

    static void EdgeEc7ExcludesDeadAlly(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 12);
        var carrier = PlaceReady(ctx, 0, 0, Get(pool, "EC7"));
        var alive = PlaceReady(ctx, 0, 1, FakeUnit("B496_EDGE_ALIVE", 2, 4, 1, KwInfantry));
        var dead = PlaceReady(ctx, 0, 2, FakeUnit("B496_EDGE_DEAD", 4, 3, 7, KwInfantry));
        if (carrier == null || alive == null || dead == null) { R.Ok(false, "edge.EC7.deadAlly.setup", "null"); return; }
        dead.Health = 0;
        int cR = carrier.RangedAttack, aR = alive.RangedAttack, dR = dead.RangedAttack; int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count;
        RuleCore.FireTriggerAtForTest(ctx, carrier, "ecstasy", 0, 0);
        RuleCore.PumpActionQueues(ctx);
        R.Ok(carrier.RangedAttack == cR + 2 && alive.RangedAttack == aR + 2, "edge.EC7.deadAlly.livingFriendsStillBuff", Stat(carrier) + " | " + Stat(alive));
        R.Ok(dead.RangedAttack == dR && !dead.IsAlive && dead.Health == 0, "edge.EC7.deadAlly.excludedFromTargets", Stat(dead));
        R.Ok(Exec == 1 && Steps == 1 && Buffed == 2 && Declined == 0 && Drift == 0 && ctx.RandomNumbersIndex == ri0, "edge.EC7.deadAlly.counters.buffed2", Counters());
        int iAtom = LogIdx(ctx, ev0, "原子引擎[AddStats]·EC7·ecstasy：trigger 715"); string L = iAtom >= 0 ? ctx.Events[iAtom] : "";
        R.Ok(iAtom >= 0 && L.IndexOf("生效 2/2 个目标", StringComparison.Ordinal) >= 0 && L.IndexOf("B496_EDGE_DEAD", StringComparison.Ordinal) < 0 && L.IndexOf("B496_EDGE_ALIVE", StringComparison.Ordinal) >= 0 && L.IndexOf("Tormentor Obsessionist(slot=0,自己)", StringComparison.Ordinal) >= 0, "edge.EC7.deadAlly.log.livingOnly", L);
    }

    static void EdgeEc7AllEightFriendly(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 13);
        var carrier = PlaceReady(ctx, 0, 0, Get(pool, "EC7"));
        var allies = new List<UnitState>(); int[] slots = { 1, 2, 3, 5, 6, 7, 8 };
        for (int i = 0; i < slots.Length; i++) allies.Add(PlaceReady(ctx, 0, slots[i], FakeUnit("B496_E8_ALLY" + i, 1, 4, i + 1, i % 2 == 0 ? KwInfantry : KwBeast)));
        if (carrier == null || allies.Count != 7 || allies.Exists(delegate (UnitState u) { return u == null; })) { R.Ok(false, "edge.EC7.allEight.setup", "null"); return; }
        var hero0 = ctx.Players[0].Warlord; var hero1 = ctx.Players[1].Warlord;
        int cR = carrier.RangedAttack; int[] r0 = new int[7]; for (int i = 0; i < 7; i++) r0[i] = allies[i].RangedAttack;
        string sH0 = Stat(hero0), sH1 = Stat(hero1); int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count;
        R.Ok(ctx.Players[0].Board[0] == carrier && ctx.Players[0].Board[1] == allies[0] && ctx.Players[0].Board[8] == allies[6], "edge.EC7.allEight.boardFilled8MinionsPlusWarlord", "8 friendly units on board");
        RuleCore.FireTriggerAtForTest(ctx, carrier, "ecstasy", 0, 0);
        RuleCore.PumpActionQueues(ctx);
        bool allPlus2 = carrier.RangedAttack == cR + 2; int cnt = allPlus2 ? 1 : 0;
        for (int i = 0; i < 7; i++) if (allies[i].RangedAttack == r0[i] + 2) cnt++;
        R.Ok(allPlus2 && cnt == 8, "edge.EC7.allEight.all8Ranged+2.noCap", "carrier " + cR + "→" + carrier.RangedAttack + " allies=" + r0[0] + "→" + allies[0].RangedAttack + "," + r0[1] + "→" + allies[1].RangedAttack + ",...," + r0[6] + "→" + allies[6].RangedAttack + " count=" + cnt);
        R.Ok(allies.TrueForAll(delegate (UnitState u) { return u.Attack == 1 && u.Armor == 0 && u.Health == 4; }) && carrier.Attack == 3 && carrier.Armor == 0 && carrier.Health == 5, "edge.EC7.allEight.attackArmourHealthUntouched", Stat(carrier));
        R.Ok(Stat(hero0) == sH0 && Stat(hero1) == sH1, "edge.EC7.allEight.warlordsExcluded", "hero0=" + Stat(hero0) + " hero1=" + Stat(hero1));
        R.Ok(Exec == 1 && Steps == 1 && Buffed == 8 && Applied == 0 && Stunned == 0 && Declined == 0 && Drift == 0 && ctx.RandomNumbersIndex == ri0, "edge.EC7.allEight.counters.buffed8.rng0", Counters());
        int iAtom = LogIdx(ctx, ev0, "原子引擎[AddStats]·EC7·ecstasy：trigger 715"); string L = iAtom >= 0 ? ctx.Events[iAtom] : "";
        R.Ok(iAtom >= 0 && L.IndexOf("生效 8/8 个目标", StringComparison.Ordinal) >= 0 && L.IndexOf("B496_HERO0", StringComparison.Ordinal) < 0 && L.IndexOf("B496_HERO1", StringComparison.Ordinal) < 0, "edge.EC7.allEight.log.8of8NoWarlord", L);
        int p0 = L.IndexOf("Tormentor Obsessionist(slot=0,自己)", StringComparison.Ordinal); bool ordered = p0 >= 0; int prev = p0;
        for (int i = 0; i < 7 && ordered; i++) { int p = L.IndexOf("B496_E8_ALLY" + i + "(slot=" + slots[i] + ")", StringComparison.Ordinal); if (p <= prev) ordered = false; else prev = p; }
        R.Ok(ordered, "edge.EC7.allEight.log.playOrder_allListed", "ordered=" + ordered + " " + L);
    }

    static void EdgeBl73EnemyWarlordNatural(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 14);
        var hero0 = ctx.Players[0].Warlord; var hero1 = ctx.Players[1].Warlord;
        int hp = hero1.Health; int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count; int e0 = ctx.Players[0].Energy; string s0 = Stat(hero0);
        int code = PlayTacticFromHand(ctx, Get(pool, "BL73"), BoardSpec.WarlordSlot);
        R.Ok(code == RuleCodes.OK, "edge.BL73.enemyWarlord.naturalPlay.OK", "code=" + code + " " + Tail(ctx, ev0, 8));
        R.Ok(hero1.Health == hp - 2 && hero1.IsAlive && Stat(hero0) == s0, "edge.BL73.enemyWarlord.takesFixed2Normal", "hero1 hp " + hp + "→" + hero1.Health + " hero0=" + Stat(hero0));
        R.Ok(!hero1.Has(KeywordTable.Stun) && !hero1.IsStunned, "edge.BL73.enemyWarlord.notStunned.ta90ExcludesHero", Stat(hero1));
        R.Ok(ctx.Players[0].Energy == e0 - 2 && ctx.RandomNumbersIndex == ri0, "edge.BL73.enemyWarlord.paid2_rng0", "energy " + e0 + "→" + ctx.Players[0].Energy + " rng " + ri0 + "→" + ctx.RandomNumbersIndex);
        R.Ok(Exec == 1 && Steps == 2 && Applied == 1 && Stunned == 0 && Declined == 0 && Drift == 0, "edge.BL73.enemyWarlord.counters.applied1_stunned0", Counters());
        int iStep1 = LogIdx(ctx, ev0, "原子引擎[Stun]·BL73·step1：组合步骤 1/2"); string L1 = iStep1 >= 0 ? ctx.Events[iStep1] : "";
        int iSum = LogIdx(ctx, ev0, "原子引擎[FixedDamage+Stun]·BL73·tactic：按 truth logic 行序组合结算完成 2 步"); string LS = iSum >= 0 ? ctx.Events[iSum] : "";
        R.Ok(iStep1 >= 0 && L1.IndexOf("0/0 个目标结算", StringComparison.Ordinal) >= 0 && L1.IndexOf("chosen=B496_HERO1", StringComparison.Ordinal) >= 0, "edge.BL73.enemyWarlord.step1ZeroTargets", L1);
        R.Ok(LogIdx(ctx, ev0, "获得 trait stun(100)") < 0 && LS.IndexOf("damageHits=1 stunned=0", StringComparison.Ordinal) >= 0, "edge.BL73.enemyWarlord.noStunTrait_summary", LS);
    }

    static void EdgeBl73FriendlyChosenDirect(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 15);
        var friend = PlaceReady(ctx, 0, 5, FakeUnit("B496_BL_FRIEND", 3, 5, 1, KwInfantry));
        var enemy = PlaceReady(ctx, 1, 0, FakeUnit("B496_BL_OTHER_ENEMY", 2, 4, 1, KwInfantry));
        if (friend == null || enemy == null) { R.Ok(false, "edge.BL73.friendlyChosen.setup", "null"); return; }
        int hp = friend.Health, atk = friend.Attack, rng = friend.RangedAttack; string sE = Stat(enemy); int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count;
        int fired; bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "BL73"), friend, out fired);
        R.Ok(claimed && fired == 1 && friend.Health == hp - 2 && friend.Health == 3 && friend.IsAlive && friend.Attack == atk && friend.RangedAttack == rng, "edge.BL73.friendlyChosen.row0StillDeals2Normal", "claimed=" + claimed + " fired=" + fired + " " + Stat(friend));
        R.Ok(!friend.Has(KeywordTable.Stun) && !friend.IsStunned, "edge.BL73.friendlyChosen.row1RejectedByEnemyUnitsGate", Stat(friend));
        R.Ok(Stat(enemy) == sE && !enemy.Has(KeywordTable.Stun), "edge.BL73.friendlyChosen.otherEnemyUntouched", Stat(enemy));
        R.Ok(Exec == 1 && Steps == 2 && Applied == 1 && Stunned == 0 && Declined == 0 && Drift == 0 && ctx.RandomNumbersIndex == ri0, "edge.BL73.friendlyChosen.counters", Counters());
        int iStep1 = LogIdx(ctx, ev0, "原子引擎[Stun]·BL73·step1：组合步骤 1/2"); string L1 = iStep1 >= 0 ? ctx.Events[iStep1] : "";
        R.Ok(iStep1 >= 0 && L1.IndexOf("0/0 个目标结算", StringComparison.Ordinal) >= 0 && L1.IndexOf("chosen=B496_BL_FRIEND", StringComparison.Ordinal) >= 0 && LogIdx(ctx, ev0, "获得 trait stun(100)") < 0, "edge.BL73.friendlyChosen.log.step1ZeroTargets", L1);
    }

    static void EdgeBl73EnemyRemnantDirect(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 16);
        var rem = PlaceReady(ctx, 1, 0, FakeUnit("B496_BL_REM", 3, 5, 1, KwInfantry));
        if (rem == null) { R.Ok(false, "edge.BL73.remnant.setup", "null"); return; }
        rem.IsRemnant = true;
        int hp = rem.Health; int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count;
        int fired; bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "BL73"), rem, out fired);
        R.Ok(claimed && fired == 1 && rem.Health == hp - 2 && rem.Health == 3 && rem.IsAlive && rem.IsRemnant, "edge.BL73.remnant.row0StillDeals2", "claimed=" + claimed + " fired=" + fired + " " + Stat(rem));
        R.Ok(!rem.Has(KeywordTable.Stun) && !rem.IsStunned, "edge.BL73.remnant.row1RejectedByIncludeRemnants0", Stat(rem));
        R.Ok(Exec == 1 && Steps == 2 && Applied == 1 && Stunned == 0 && Declined == 0 && Drift == 0 && ctx.RandomNumbersIndex == ri0, "edge.BL73.remnant.counters", Counters());
        int iStep1 = LogIdx(ctx, ev0, "原子引擎[Stun]·BL73·step1：组合步骤 1/2"); string L1 = iStep1 >= 0 ? ctx.Events[iStep1] : "";
        R.Ok(iStep1 >= 0 && L1.IndexOf("0/0 个目标结算", StringComparison.Ordinal) >= 0 && L1.IndexOf("chosen=B496_BL_REM,残骸", StringComparison.Ordinal) >= 0 && LogIdx(ctx, ev0, "获得 trait stun(100)") < 0, "edge.BL73.remnant.log.step1ZeroTargets", L1);
    }

    static void EdgeBl73NullChosenDirect(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 17);
        var enemy = PlaceReady(ctx, 1, 0, FakeUnit("B496_BL_NULL_WITNESS", 2, 5, 1, KwInfantry));
        if (enemy == null) { R.Ok(false, "edge.BL73.nullChosen.setup", "null"); return; }
        string sE = Stat(enemy); int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count; int fired;
        bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "BL73"), null, out fired);
        R.Ok(claimed && fired == 0 && Exec == 1 && Steps == 2 && Applied == 0 && Stunned == 0 && Declined == 1 && Drift == 0, "edge.BL73.nullChosen.claimedZeroEffectDeclined1", "claimed=" + claimed + " fired=" + fired + " " + Counters());
        R.Ok(Stat(enemy) == sE && !enemy.Has(KeywordTable.Stun) && ctx.RandomNumbersIndex == ri0, "edge.BL73.nullChosen.zeroStateChange", Stat(enemy));
        int iStep0 = LogIdx(ctx, ev0, "原子引擎[FixedDamage]·BL73·step0：组合步骤 0/2"); string L0 = iStep0 >= 0 ? ctx.Events[iStep0] : "";
        int iStep1 = LogIdx(ctx, ev0, "原子引擎[Stun]·BL73·step1：组合步骤 1/2"); string L1 = iStep1 >= 0 ? ctx.Events[iStep1] : "";
        int iSum = LogIdx(ctx, ev0, "原子引擎[FixedDamage+Stun]·BL73·tactic：按 truth logic 行序组合结算完成 2 步"); string LS = iSum >= 0 ? ctx.Events[iSum] : "";
        R.Ok(iStep0 >= 0 && L0.IndexOf("命中 0", StringComparison.Ordinal) >= 0 && iStep1 > iStep0 && L1.IndexOf("0/0 个目标结算", StringComparison.Ordinal) >= 0 && L1.IndexOf("chosen=null", StringComparison.Ordinal) >= 0 && iSum > iStep1 && LS.IndexOf("damageHits=0 stunned=0", StringComparison.Ordinal) >= 0, "edge.BL73.nullChosen.logs", L0 + " || " + L1 + " || " + LS);
    }

    static void EdgeBl73DeadChosenDirect(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 18);
        var dead = PlaceReady(ctx, 1, 0, FakeUnit("B496_BL_DEAD", 3, 5, 1, KwInfantry));
        if (dead == null) { R.Ok(false, "edge.BL73.deadChosen.setup", "null"); return; }
        dead.Health = 0;
        int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count; int fired;
        bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "BL73"), dead, out fired);
        R.Ok(claimed && fired == 0 && dead.Health == 0 && !dead.IsAlive && !dead.Has(KeywordTable.Stun) && dead.Attack == 3, "edge.BL73.deadChosen.claimedZeroAppliedNoStun", "claimed=" + claimed + " fired=" + fired + " " + Stat(dead));
        R.Ok(Exec == 1 && Steps == 2 && Applied == 0 && Stunned == 0 && Declined == 1 && Drift == 0 && ctx.RandomNumbersIndex == ri0, "edge.BL73.deadChosen.counters.applied0_stunned0_declined1", Counters());
        int iStep0 = LogIdx(ctx, ev0, "原子引擎[FixedDamage]·BL73·step0：组合步骤 0/2"); string L0 = iStep0 >= 0 ? ctx.Events[iStep0] : "";
        int iStep1 = LogIdx(ctx, ev0, "原子引擎[Stun]·BL73·step1：组合步骤 1/2"); string L1 = iStep1 >= 0 ? ctx.Events[iStep1] : "";
        R.Ok(iStep0 >= 0 && L0.IndexOf("命中 0", StringComparison.Ordinal) >= 0 && iStep1 > iStep0 && L1.IndexOf("0/1 个目标结算", StringComparison.Ordinal) >= 0 && L1.IndexOf("chosen=B496_BL_DEAD,已死", StringComparison.Ordinal) >= 0 && LogIdx(ctx, ev0, "获得 trait stun(100)") < 0, "edge.BL73.deadChosen.row0SkipsDead_row1AliveGuardNoStun", L0 + " || " + L1);
    }

    static void EdgeBl73UnplacedChosenGap(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 19);
        var unplaced = new UnitState(ctx.NewInstance(FakeUnit("B496_BL_UNPLACED", 3, 5, 1, KwInfantry)), false) { Exhausted = false };
        unplaced.SetOwnerSeat(1);
        string sU = Stat(unplaced); int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count; int fired;
        bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "BL73"), unplaced, out fired);
        R.Ok(!claimed && fired == 0 && ZeroCounts() && Stat(unplaced) == sU && ctx.RandomNumbersIndex == ri0, "edge.BL73.unplacedChosen.gap.wholeCardFalseZeroCountsNoHalfDamage", "claimed=" + claimed + " fired=" + fired + " " + Counters() + " state=" + Stat(unplaced));
        int iGap = LogIdx(ctx, ev0, "原子引擎[Stun]·BL73·step1：ta90 目标解算判不了");
        R.Ok(iGap >= 0 && ctx.Events[iGap].IndexOf("候选不在任何一方棋盘上", StringComparison.Ordinal) >= 0 && ctx.Events[iGap].IndexOf("整卡不认领", StringComparison.Ordinal) >= 0 && LogIdx(ctx, ev0, "truth 结构化波3") < 0 && LogIdx(ctx, ev0, "组合步骤 0/2") < 0, "edge.BL73.unplacedChosen.gapLoggedBeforeAnyDamage", iGap >= 0 ? ctx.Events[iGap] : Tail(ctx, ev0));
    }

    // ==================================================================================================
    //  NEG
    // ==================================================================================================
    static void NegDirectEntrances(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 31);
        var ec7 = PlaceReady(ctx, 0, 0, Get(pool, "EC7"));
        var ally = PlaceReady(ctx, 0, 1, FakeUnit("B496_NEG_ALLY", 2, 4, 1, KwInfantry));
        var enemy = PlaceReady(ctx, 1, 0, FakeUnit("B496_NEG_ENEMY", 2, 5, 1, KwInfantry));
        if (ec7 == null || ally == null || enemy == null) { R.Ok(false, "neg.direct.setup", "null"); return; }
        string sC = Stat(ec7) + " | " + Stat(ally) + " | " + Stat(enemy); int ri0 = ctx.RandomNumbersIndex; int fired;

        // EC7（关键词卡）走战术入口 ⇒ false 零计数零变化
        bool claimedT = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "EC7"), ally, out fired);
        R.Ok(!claimedT && fired == 0 && ZeroCounts() && (Stat(ec7) + " | " + Stat(ally) + " | " + Stat(enemy)) == sC && ctx.RandomNumbersIndex == ri0, "neg.EC7.tacticEntry.falseNoEffect", "claimed=" + claimedT + " fired=" + fired + " " + Counters());

        // EC7 错关键字/空关键字 ⇒ false 零计数零变化
        string[] wrongKws = { "regiment", "penitence", "ambush", null, "" };
        for (int i = 0; i < wrongKws.Length; i++)
        {
            bool c = RuleCore.StructuredAtomTryExecuteKeywordForTest(ctx, ec7, wrongKws[i], null, out fired);
            R.Ok(!c && fired == 0 && ZeroCounts() && (Stat(ec7) + " | " + Stat(ally) + " | " + Stat(enemy)) == sC && ctx.RandomNumbersIndex == ri0, "neg.EC7.wrongKeyword." + (wrongKws[i] ?? "null"), "kw=" + (wrongKws[i] ?? "null") + " claimed=" + c + " fired=" + fired + " " + Counters());
        }

        // BL73（战术卡）走关键词入口 ⇒ false 零计数零变化
        var fakeCarrier = new UnitState(ctx.NewInstance(Get(pool, "BL73")), false) { Exhausted = false }; fakeCarrier.SetOwnerSeat(0);
        bool claimedK1 = RuleCore.StructuredAtomTryExecuteKeywordForTest(ctx, fakeCarrier, "ecstasy", enemy, out fired);
        R.Ok(!claimedK1 && fired == 0 && ZeroCounts() && (Stat(ec7) + " | " + Stat(ally) + " | " + Stat(enemy)) == sC && ctx.RandomNumbersIndex == ri0, "neg.BL73.keywordEntry.ecstasy.falseNoEffect", "claimed=" + claimedK1 + " fired=" + fired + " " + Counters());
        bool claimedK2 = RuleCore.StructuredAtomTryExecuteKeywordForTest(ctx, fakeCarrier, "regiment", enemy, out fired);
        R.Ok(!claimedK2 && fired == 0 && ZeroCounts() && (Stat(ec7) + " | " + Stat(ally) + " | " + Stat(enemy)) == sC, "neg.BL73.keywordEntry.regiment.falseNoEffect", "claimed=" + claimedK2 + " fired=" + fired + " " + Counters());

        // 邻形仍未收编：EC9（真 ecstasy 卡，trigger715 buffOthers 未开工）关键词直调 false；ASH39/BL50/GOF30 战术直调 false。（会话503：EC19 已归 v22 lane，同形邻卡原位换 EC9）
        var ec19 = PlaceReady(ctx, 0, 2, Get(pool, "EC9"));
        if (ec19 == null) R.Ok(false, "neg.EC9.setup", "null");
        else
        {
            string s19 = Stat(ec19); int a19 = ec19.Attack, r19 = ec19.RangedAttack, h19 = ec19.Health, hb19 = ec19.Has(KeywordTable.Stun) ? 1 : 0;
            bool c19 = RuleCore.StructuredAtomTryExecuteKeywordForTest(ctx, ec19, "ecstasy", null, out fired);
            R.Ok(!c19 && fired == 0 && ec19.Attack == a19 && ec19.RangedAttack == r19 && ec19.Health == h19 && ec19.Has(KeywordTable.Stun) == (hb19 != 0), "neg.EC9.ecstasyNeighbour.notClaimed", "claimed=" + c19 + " fired=" + fired + " " + Counters());
        }
        // 会话509：ASH39 现归 v23（不再是未收编邻形）；负例换仍未认领邻卡 SW43，保留 GOF30/BL50 与零计数强度。
        // 会话516 最小原位适配：GOF30 现由 damage_next 新帧正当认领并真结算（fired=2，级联污染 BL50），移出直调负表；原位换仍未收编真卡 GOF43，条数不变。
        string[] tactIds = { "SW43", "GOF43", "BL50" };
        string sEnemy0 = Stat(enemy);
        for (int i = 0; i < tactIds.Length; i++)
        {
            bool c = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, tactIds[i]), enemy, out fired);
            R.Ok(!c && fired == 0 && ZeroCounts() && Stat(enemy) == sEnemy0 && ctx.RandomNumbersIndex == ri0, "neg.tacticEntry.notOurs." + tactIds[i], "claimed=" + c + " fired=" + fired + " " + Counters());
        }
        ResetMine();
    }

    static void NegOldLanesUnchanged(OwnerAssertReporter R, List<CardDef> pool)
    {
        // v3 旧 lane 代表：EC25 同样在 ecstasy(715)，形状是 ca40 buffSelf ta20；新 EC7 lane 不得抢它。
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 41);
            var ec25 = PlaceReady(ctx, 0, 0, Get(pool, "EC25"));
            var ally = PlaceReady(ctx, 0, 1, FakeUnit("B496_OLD_ALLY", 2, 4, 1, KwInfantry));
            if (ec25 == null || ally == null) { R.Ok(false, "neg.oldLanes.EC25.setup", "null"); }
            else
            {
                int a0 = ec25.Attack, r0 = ec25.RangedAttack, ar0 = ec25.Armor, hp0 = ec25.Health; string sAlly = Stat(ally); int ri0 = ctx.RandomNumbersIndex;
                RuleCore.FireTriggerAtForTest(ctx, ec25, "ecstasy", 0, 0);
                RuleCore.PumpActionQueues(ctx);
                R.Ok(ec25.Attack == a0 + 2 && ec25.RangedAttack == r0 && ec25.Armor == ar0 && ec25.Health == hp0 && Stat(ally) == sAlly && ctx.RandomNumbersIndex == ri0, "neg.oldLanes.EC25.v3AddStatsSelfOnly.melee+2_allyUntouched", "ec25 atk " + a0 + "→" + ec25.Attack + " rng " + r0 + "→" + ec25.RangedAttack + " ally=" + Stat(ally));
                R.Ok(Exec == 1 && Steps == 1 && Buffed == 1 && Applied == 0 && Stunned == 0 && Declined == 0 && Drift == 0, "neg.oldLanes.EC25.v3Counters", Counters());
                var snap25 = RuleCore.StructuredAtomSnapshotForTest(Get(pool, "EC25")); var s25 = snap25 != null && snap25.Length == 1 ? snap25[0] : null;
                R.Ok(s25 != null && s25.Lane == "keyword_unit" && s25.Atom == "AddStats" && s25.Keyword == "ecstasy" && !RuleCore.StructuredAtomOwnsFriendlyAddStatsKeywordForTest(Get(pool, "EC25")), "neg.oldLanes.EC25.snapshotStillOldV3Lane", s25 == null ? "null" : s25.Lane + "/" + s25.Atom + "/" + s25.Keyword);
                R.Ok(ctx.Events.Exists(delegate (string e) { return e != null && e.IndexOf("原子引擎[AddStats]·EC25·ecstasy", StringComparison.Ordinal) >= 0; }), "neg.oldLanes.EC25.stillOldLogMark", Tail(ctx, 0, 3));
            }
        }
        // v2 旧 lane 代表：ASH45 仍 ta30 点定同一目标（伤害 3 + stun 任意目标含督军/非部队型角色）；新 BL73 ta90 lane 不得抢它。
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 42);
            var m = PlaceReady(ctx, 1, 0, FakeUnit("B496_OLD_M5", 1, 5, 0, KwInfantry));
            int ev0 = ctx.Events.Count; int ri0 = ctx.RandomNumbersIndex;
            int code = PlayTacticFromHand(ctx, Get(pool, "ASH45"), 0);
            R.Ok(code == RuleCodes.OK && m != null && m.Health == 2 && IsStunned(m), "neg.oldLanes.ASH45.v2Natural.hp5to2AndStunUnchanged", "code=" + code + " " + Stat(m) + " " + Tail(ctx, ev0, 6));
            R.Ok(Exec == 1 && Steps == 2 && Applied == 1 && Stunned == 1 && Declined == 0 && Drift == 0 && ctx.RandomNumbersIndex == ri0, "neg.oldLanes.ASH45.v2Counters", Counters());
            R.Ok(RuleCore.StructuredAtomOwnsTacticBodyForTest(Get(pool, "ASH45")) && !RuleCore.StructuredAtomOwnsDamageStunTa90TacticForTest(Get(pool, "ASH45")), "neg.oldLanes.ASH45.snapshotStillOldV2Predicate", "owns old=" + RuleCore.StructuredAtomOwnsTacticBodyForTest(Get(pool, "ASH45")));
            R.Ok(LogIdx(ctx, ev0, "原子引擎[FixedDamage]·ASH45·step0") >= 0 && LogIdx(ctx, ev0, "原子引擎[Stun]·ASH45·step1") >= 0 && LogIdx(ctx, ev0, "原子引擎[FixedDamage+Stun]·ASH45·tactic") >= 0 && LogIdx(ctx, ev0, "·BL73·") < 0, "neg.oldLanes.ASH45.oldLogPrefixesUnchanged", Tail(ctx, ev0, 10));
        }
        // v2 旧 lane AM42 对敌方督军仍能眩晕（ta30 不筛）；BL73 对敌方督军不晕已在 EDGE 证明——两者形状隔离。
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 43);
            var hero = ctx.Players[1].Warlord; int hp = hero.Health; int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count;
            int code = PlayTacticFromHand(ctx, Get(pool, "AM42"), BoardSpec.WarlordSlot);
            R.Ok(code == RuleCodes.OK && hero.Health == hp - 2 && hero.IsAlive && IsStunned(hero), "neg.oldLanes.AM42.v2WarlordStillDamagedAndStunned", "code=" + code + " " + Stat(hero));
            R.Ok(Exec == 1 && Steps == 2 && Applied == 1 && Stunned == 1 && Declined == 0 && Drift == 0 && ctx.RandomNumbersIndex == ri0, "neg.oldLanes.AM42.v2Counters", Counters());
            R.Ok(LogIdx(ctx, ev0, "原子引擎[Stun]·AM42·step1") >= 0, "neg.oldLanes.AM42.oldLogPrefixUnchanged", Tail(ctx, ev0, 10));
        }
        // v1 旧 lane 代表：EC5（ecstasy715 → ca10 固定直伤敌方）仍走 v1 FixedDamage。
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 44);
            var ec5 = PlaceReady(ctx, 0, 0, Get(pool, "EC5"));
            if (ec5 == null) { R.Ok(false, "neg.oldLanes.EC5.setup", "null"); }
            else
            {
                int hpBefore = 0; for (int s = 0; s < BoardSpec.Size; s++) if (s != BoardSpec.WarlordSlot && ctx.Players[1].Board[s] != null) hpBefore += ctx.Players[1].Board[s].Health;
                int hpBefore2 = ctx.Players[1].Warlord.Health; int total0 = hpBefore + hpBefore2; int ri0 = ctx.RandomNumbersIndex;
                RuleCore.FireTriggerAtForTest(ctx, ec5, "ecstasy", 0, 0); RuleCore.PumpActionQueues(ctx);
                int hpAfter = 0; for (int s = 0; s < BoardSpec.Size; s++) if (s != BoardSpec.WarlordSlot && ctx.Players[1].Board[s] != null) hpAfter += ctx.Players[1].Board[s].Health;
                int totalDelta = total0 - (hpAfter + ctx.Players[1].Warlord.Health);
                R.Ok(totalDelta == 3, "neg.oldLanes.EC5.v1StillFixedDamage3", "enemyTotalΔ=" + totalDelta + " rng " + ri0 + "→" + ctx.RandomNumbersIndex);
                R.Ok(Exec == 1 && Applied == 1 && Steps == 1 && Stunned == 0 && Buffed == 0 && Declined == 0 && Drift == 0, "neg.oldLanes.EC5.v1Counters", Counters());
                var snap5 = RuleCore.StructuredAtomSnapshotForTest(Get(pool, "EC5")); var s5 = snap5 != null && snap5.Length == 1 ? snap5[0] : null;
                R.Ok(s5 != null && s5.Lane == "keyword_unit" && s5.Atom == "FixedDamage" && s5.Keyword == "ecstasy" && !RuleCore.StructuredAtomOwnsFriendlyAddStatsKeywordForTest(Get(pool, "EC5")), "neg.oldLanes.EC5.snapshotStillOldV1Lane", s5 == null ? "null" : s5.Lane + "/" + s5.Atom + "/" + s5.Keyword);
            }
        }
        ResetMine();
    }

    // ---------------- 运行期投影漂移（mutate→try/finally restore→restored compiles again）----------------
    static void RuntimeDriftEc7(OwnerAssertReporter R, List<CardDef> pool, string name, Action mutate, Action restore)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 100 + name.Length);
        var carrier = PlaceReady(ctx, 0, 0, Get(pool, "EC7"));
        var ally = PlaceReady(ctx, 0, 1, FakeUnit("B496_RD_ALLY", 2, 4, 1, KwInfantry));
        if (carrier == null || ally == null) { R.Ok(false, "neg.runtimeDrift.EC7." + name + ".setup", "null"); return; }
        string sC = Stat(carrier) + " | " + Stat(ally); int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count;
        bool claimed; int fired; string why;
        mutate();
        try { claimed = RuleCore.StructuredAtomTryExecuteKeywordForTest(ctx, carrier, "ecstasy", null, out fired); why = Counters(); }
        finally { restore(); }
        R.Ok(!claimed && fired == 0 && Exec == 0 && Steps == 0 && Buffed == 0 && Applied == 0 && Stunned == 0 && Declined == 0 && Drift == 1 && (Stat(carrier) + " | " + Stat(ally)) == sC && ctx.RandomNumbersIndex == ri0 && LogIdx(ctx, ev0, "原子引擎[") < 0,
            "neg.runtimeDrift.EC7." + name, "claimed=" + claimed + " fired=" + fired + " " + why + " state=" + Stat(carrier) + " | " + Stat(ally));
        R.Ok(RuleCore.StructuredAtomOwnsFriendlyAddStatsKeywordForTest(Get(pool, "EC7")) && Drift == 1, "neg.runtimeDrift.EC7." + name + ".restoredCompilesAgain", Counters());
    }

    static void RuntimeDriftBl73(OwnerAssertReporter R, List<CardDef> pool, string name, Action mutate, Action restore)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 150 + name.Length);
        var enemy = PlaceReady(ctx, 1, 0, FakeUnit("B496_RD_ENEMY", 2, 5, 1, KwInfantry));
        if (enemy == null) { R.Ok(false, "neg.runtimeDrift.BL73." + name + ".setup", "null"); return; }
        string sE = Stat(enemy); int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count;
        bool claimed; int fired; string why;
        mutate();
        try { claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "BL73"), enemy, out fired); why = Counters(); }
        finally { restore(); }
        R.Ok(!claimed && fired == 0 && Exec == 0 && Steps == 0 && Buffed == 0 && Applied == 0 && Stunned == 0 && Declined == 0 && Drift == 1 && Stat(enemy) == sE && !enemy.Has(KeywordTable.Stun) && ctx.RandomNumbersIndex == ri0 && LogIdx(ctx, ev0, "原子引擎[") < 0,
            "neg.runtimeDrift.BL73." + name, "claimed=" + claimed + " fired=" + fired + " " + why + " state=" + Stat(enemy));
        R.Ok(RuleCore.StructuredAtomOwnsDamageStunTa90TacticForTest(Get(pool, "BL73")) && Drift == 1, "neg.runtimeDrift.BL73." + name + ".restoredCompilesAgain", Counters());
    }

    static void NegRuntimeDrift(OwnerAssertReporter R, List<CardDef> pool)
    {
        var ec7 = Get(pool, "EC7");
        if (ec7 != null)
        {
            var rows = ec7.TriggerAbilityRowsOf(715); int oldCa = rows != null && rows.Length == 1 ? rows[0].Ca : -1;
            RuntimeDriftEc7(R, pool, "triggerRow715_Ca30to10", delegate { rows[0].Ca = 10; }, delegate { rows[0].Ca = oldCa; });
            var buffs = CardDatabase.AbilityBuffsOf(ec7); var b = buffs != null && buffs.Count == 1 ? buffs[0] : null; int oldR = b != null ? b.RangeAttackChange : -1;
            RuntimeDriftEc7(R, pool, "abilityBuff_range2to3", delegate { b.RangeAttackChange = 3; }, delegate { b.RangeAttackChange = oldR; });
            var crit = ec7.AbilityTargetCriteriaAt(0, 0); int oldSelf = crit != null ? crit.IncludeSelf : -1;
            RuntimeDriftEc7(R, pool, "criteria_includeSelf1to0", delegate { crit.IncludeSelf = 0; }, delegate { crit.IncludeSelf = oldSelf; });
            int oldFr = crit != null ? crit.FriendlyUnits : -1;
            RuntimeDriftEc7(R, pool, "criteria_friendlyUnits1to0", delegate { crit.FriendlyUnits = 0; }, delegate { crit.FriendlyUnits = oldFr; });
            int oldKw = crit != null ? crit.KeywordFilter : -1;
            RuntimeDriftEc7(R, pool, "criteria_keywordFilter0to35", delegate { crit.KeywordFilter = 35; }, delegate { crit.KeywordFilter = oldKw; });
            var dmg = ec7.AbilityDamageAt(0, 0); int oldMin = dmg != null ? dmg.Min : -1;
            RuntimeDriftEc7(R, pool, "abilityDamage000_min0to1", delegate { dmg.Min = 1; }, delegate { dmg.Min = oldMin; });
            RuntimeDriftEc7(R, pool, "attachHealRow", delegate { ec7.AttachAbilityHeal(new[] { new CardDef.AbilityHealSpec { Ab = 0, Lg = 0, Min = 1, Max = 1, ValueOptions = 0 } }); }, delegate { ec7.AttachAbilityHeal(new CardDef.AbilityHealSpec[0]); });
        }
        var bl = Get(pool, "BL73");
        if (bl != null)
        {
            var rows = bl.TriggerAbilityRowsOf(0); int oldCa1 = rows != null && rows.Length == 2 ? rows[1].Ca : -1;
            RuntimeDriftBl73(R, pool, "triggerRow0_1_Ca130to10", delegate { rows[1].Ca = 10; }, delegate { rows[1].Ca = oldCa1; });
            var d0 = bl.AbilityDamageAt(0, 0); int oldMin0 = d0 != null ? d0.Min : -1;
            RuntimeDriftBl73(R, pool, "abilityDamage001_min2to3", delegate { d0.Min = 3; }, delegate { d0.Min = oldMin0; });
            var d1 = bl.AbilityDamageAt(0, 1); int oldMin1 = d1 != null ? d1.Min : -1;
            RuntimeDriftBl73(R, pool, "abilityDamage011_dormantMin2to3", delegate { d1.Min = 3; }, delegate { d1.Min = oldMin1; });
            var c1 = bl.AbilityTargetCriteriaAt(0, 1); int oldEn = c1 != null ? c1.EnemyUnits : -1;
            RuntimeDriftBl73(R, pool, "criteria01_enemyUnits1to0", delegate { c1.EnemyUnits = 0; }, delegate { c1.EnemyUnits = oldEn; });
            int oldMinions = c1 != null ? c1.IncludeMinions : -1;
            RuntimeDriftBl73(R, pool, "criteria01_includeMinions1to0", delegate { c1.IncludeMinions = 0; }, delegate { c1.IncludeMinions = oldMinions; });
            int oldMax = c1 != null ? c1.MaxTargets : -1;
            RuntimeDriftBl73(R, pool, "criteria01_maxTargets0to1", delegate { c1.MaxTargets = 1; }, delegate { c1.MaxTargets = oldMax; });
            var c0 = bl.AbilityTargetCriteriaAt(0, 0); int oldTa0 = c0 != null ? c0.TargetsAffected : -1;
            RuntimeDriftBl73(R, pool, "criteria00_targetsAffected30to10", delegate { c0.TargetsAffected = 10; }, delegate { c0.TargetsAffected = oldTa0; });
            RuntimeDriftBl73(R, pool, "attachHealRow", delegate { bl.AttachAbilityHeal(new[] { new CardDef.AbilityHealSpec { Ab = 0, Lg = 0, Min = 1, Max = 1, ValueOptions = 0 } }); }, delegate { bl.AttachAbilityHeal(new CardDef.AbilityHealSpec[0]); });
        }
        ResetMine();
    }

    // ---------------- truth 漂移（mutate live truth DTO→direct ForTest→finally restore）----------------
    delegate void TruthMutation(CardAbilitiesTruth.CardDto tc);

    static void TruthDriftEc7(OwnerAssertReporter R, List<CardDef> pool, string name, TruthMutation mutate, TruthMutation restore)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 200 + name.Length);
        var ec7 = Get(pool, "EC7");
        var carrier = PlaceReady(ctx, 0, 0, ec7);
        var ally = PlaceReady(ctx, 0, 1, FakeUnit("B496_TD_ALLY", 2, 4, 1, KwInfantry));
        var tc = CardAbilitiesTruth.Find("EC7");
        if (carrier == null || ally == null || tc == null) { R.Ok(false, "neg.truthDrift.EC7." + name + ".setup", "null"); return; }
        string s0 = Stat(carrier) + " | " + Stat(ally); int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count;
        bool claimed; int fired; string why;
        mutate(tc);
        try { claimed = RuleCore.StructuredAtomTryExecuteKeywordForTest(ctx, carrier, "ecstasy", null, out fired); why = Counters(); }
        finally { restore(tc); }
        R.Ok(!claimed && fired == 0 && ZeroCounts() && (Stat(carrier) + " | " + Stat(ally)) == s0 && ctx.RandomNumbersIndex == ri0 && LogIdx(ctx, ev0, "原子引擎[") < 0, "neg.truthDrift.EC7." + name, "claimed=" + claimed + " fired=" + fired + " " + why + " state=" + Stat(carrier) + " | " + Stat(ally));
        R.Ok(RuleCore.StructuredAtomOwnsFriendlyAddStatsKeywordForTest(Get(pool, "EC7")) && ZeroCounts(), "neg.truthDrift.EC7." + name + ".restoredOwnsAgain", Counters());
    }

    static void TruthDriftBl73(OwnerAssertReporter R, List<CardDef> pool, string name, TruthMutation mutate, TruthMutation restore)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 240 + name.Length);
        var enemy = PlaceReady(ctx, 1, 0, FakeUnit("B496_TD_ENEMY", 2, 5, 1, KwInfantry));
        var tc = CardAbilitiesTruth.Find("BL73");
        if (enemy == null || tc == null) { R.Ok(false, "neg.truthDrift.BL73." + name + ".setup", "null"); return; }
        string sE = Stat(enemy); int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count;
        bool claimed; int fired; string why;
        mutate(tc);
        try { claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "BL73"), enemy, out fired); why = Counters(); }
        finally { restore(tc); }
        R.Ok(!claimed && fired == 0 && ZeroCounts() && Stat(enemy) == sE && !enemy.Has(KeywordTable.Stun) && ctx.RandomNumbersIndex == ri0 && LogIdx(ctx, ev0, "原子引擎[") < 0, "neg.truthDrift.BL73." + name, "claimed=" + claimed + " fired=" + fired + " " + why + " state=" + Stat(enemy));
        R.Ok(RuleCore.StructuredAtomOwnsDamageStunTa90TacticForTest(Get(pool, "BL73")) && ZeroCounts(), "neg.truthDrift.BL73." + name + ".restoredOwnsAgain", Counters());
    }

    static void NegTruthDrift(OwnerAssertReporter R, List<CardDef> pool)
    {
        TruthDriftEc7(R, pool, "buff_range2to3", delegate (CardAbilitiesTruth.CardDto tc) { tc.abilities[0].logic[0].buff.rangeAttackChange = 3; }, delegate (CardAbilitiesTruth.CardDto tc) { tc.abilities[0].logic[0].buff.rangeAttackChange = 2; });
        TruthDriftEc7(R, pool, "criteria_friendlyUnits1to0", delegate (CardAbilitiesTruth.CardDto tc) { tc.abilities[0].logic[0].targetCriteria.friendlyUnits = 0; }, delegate (CardAbilitiesTruth.CardDto tc) { tc.abilities[0].logic[0].targetCriteria.friendlyUnits = 1; });
        TruthDriftEc7(R, pool, "criteria_includeSelf1to0", delegate (CardAbilitiesTruth.CardDto tc) { tc.abilities[0].logic[0].targetCriteria.includeSelf = 0; }, delegate (CardAbilitiesTruth.CardDto tc) { tc.abilities[0].logic[0].targetCriteria.includeSelf = 1; });
        TruthDriftEc7(R, pool, "criteria_includeMinions1to0", delegate (CardAbilitiesTruth.CardDto tc) { tc.abilities[0].logic[0].targetCriteria.includeMinions = 0; }, delegate (CardAbilitiesTruth.CardDto tc) { tc.abilities[0].logic[0].targetCriteria.includeMinions = 1; });
        TruthDriftEc7(R, pool, "criteria_keywordFilter0to35", delegate (CardAbilitiesTruth.CardDto tc) { tc.abilities[0].logic[0].targetCriteria.keywordFilter = 35; }, delegate (CardAbilitiesTruth.CardDto tc) { tc.abilities[0].logic[0].targetCriteria.keywordFilter = 0; });
        TruthDriftEc7(R, pool, "criteria_maxTargets0to1", delegate (CardAbilitiesTruth.CardDto tc) { tc.abilities[0].logic[0].targetCriteria.maxTargets = 1; }, delegate (CardAbilitiesTruth.CardDto tc) { tc.abilities[0].logic[0].targetCriteria.maxTargets = 0; });
        TruthDriftEc7(R, pool, "abilityContext40to0", delegate (CardAbilitiesTruth.CardDto tc) { tc.abilities[0].abilityContext = 0; }, delegate (CardAbilitiesTruth.CardDto tc) { tc.abilities[0].abilityContext = 40; });
        TruthDriftEc7(R, pool, "trigger715to130", delegate (CardAbilitiesTruth.CardDto tc) { tc.abilities[0].trigger = 130; }, delegate (CardAbilitiesTruth.CardDto tc) { tc.abilities[0].trigger = 715; });
        TruthDriftEc7(R, pool, "furtherMultiplier0to1", delegate (CardAbilitiesTruth.CardDto tc) { tc.abilities[0].logic[0].furtherMultiplier = 1; }, delegate (CardAbilitiesTruth.CardDto tc) { tc.abilities[0].logic[0].furtherMultiplier = 0; });
        TruthDriftEc7(R, pool, "buff_untilEndOfTurn0to1", delegate (CardAbilitiesTruth.CardDto tc) { tc.abilities[0].logic[0].buff.untilEndOfTurn = 1; }, delegate (CardAbilitiesTruth.CardDto tc) { tc.abilities[0].logic[0].buff.untilEndOfTurn = 0; });

        TruthDriftBl73(R, pool, "row1_includeMinions1to0", delegate (CardAbilitiesTruth.CardDto tc) { tc.abilities[0].logic[1].targetCriteria.includeMinions = 0; }, delegate (CardAbilitiesTruth.CardDto tc) { tc.abilities[0].logic[1].targetCriteria.includeMinions = 1; });
        TruthDriftBl73(R, pool, "row1_enemyUnits1to0", delegate (CardAbilitiesTruth.CardDto tc) { tc.abilities[0].logic[1].targetCriteria.enemyUnits = 0; }, delegate (CardAbilitiesTruth.CardDto tc) { tc.abilities[0].logic[1].targetCriteria.enemyUnits = 1; });
        TruthDriftBl73(R, pool, "row1_friendlyUnits0to1", delegate (CardAbilitiesTruth.CardDto tc) { tc.abilities[0].logic[1].targetCriteria.friendlyUnits = 1; }, delegate (CardAbilitiesTruth.CardDto tc) { tc.abilities[0].logic[1].targetCriteria.friendlyUnits = 0; });
        TruthDriftBl73(R, pool, "row1_includeRemnants0to1", delegate (CardAbilitiesTruth.CardDto tc) { tc.abilities[0].logic[1].targetCriteria.includeRemnants = 1; }, delegate (CardAbilitiesTruth.CardDto tc) { tc.abilities[0].logic[1].targetCriteria.includeRemnants = 0; });
        TruthDriftBl73(R, pool, "row1_maxTargets0to1", delegate (CardAbilitiesTruth.CardDto tc) { tc.abilities[0].logic[1].targetCriteria.maxTargets = 1; }, delegate (CardAbilitiesTruth.CardDto tc) { tc.abilities[0].logic[1].targetCriteria.maxTargets = 0; });
        TruthDriftBl73(R, pool, "row0_damageMin2to3", delegate (CardAbilitiesTruth.CardDto tc) { tc.abilities[0].logic[0].damage.minDamage = 3; }, delegate (CardAbilitiesTruth.CardDto tc) { tc.abilities[0].logic[0].damage.minDamage = 2; });
        TruthDriftBl73(R, pool, "row0_damageType0to3", delegate (CardAbilitiesTruth.CardDto tc) { tc.abilities[0].logic[0].damage.damageType = 3; }, delegate (CardAbilitiesTruth.CardDto tc) { tc.abilities[0].logic[0].damage.damageType = 0; });
        TruthDriftBl73(R, pool, "row1_dormantDamageMin2to3", delegate (CardAbilitiesTruth.CardDto tc) { tc.abilities[0].logic[1].damage.minDamage = 3; }, delegate (CardAbilitiesTruth.CardDto tc) { tc.abilities[0].logic[1].damage.minDamage = 2; });
        TruthDriftBl73(R, pool, "row1_furtherMultiplier0to1", delegate (CardAbilitiesTruth.CardDto tc) { tc.abilities[0].logic[1].furtherMultiplier = 1; }, delegate (CardAbilitiesTruth.CardDto tc) { tc.abilities[0].logic[1].furtherMultiplier = 0; });
        TruthDriftBl73(R, pool, "abilityTrigger0to10", delegate (CardAbilitiesTruth.CardDto tc) { tc.abilities[0].trigger = 10; }, delegate (CardAbilitiesTruth.CardDto tc) { tc.abilities[0].trigger = 0; });
        TruthDriftBl73(R, pool, "boardCriteria_injected", delegate (CardAbilitiesTruth.CardDto tc) { tc.abilities[0].boardCriteria = new CardAbilitiesTruth.CriteriaDto { playerTurn = 10 }; }, delegate (CardAbilitiesTruth.CardDto tc) { tc.abilities[0].boardCriteria = null; });
        TruthDriftBl73(R, pool, "cardTargeted1to0", delegate (CardAbilitiesTruth.CardDto tc) { tc.targeted = 0; }, delegate (CardAbilitiesTruth.CardDto tc) { tc.targeted = 1; });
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
            R.Section("POS", delegate { PosEc7NaturalHurt(R, pool); PosBl73NonLethal(R, pool); PosBl73Lethal(R, pool); });
            R.Section("EDGE", delegate {
                EdgeEc7CarrierAlone(R, pool); EdgeEc7ExcludesDeadAlly(R, pool); EdgeEc7AllEightFriendly(R, pool);
                EdgeBl73EnemyWarlordNatural(R, pool); EdgeBl73FriendlyChosenDirect(R, pool); EdgeBl73EnemyRemnantDirect(R, pool);
                EdgeBl73NullChosenDirect(R, pool); EdgeBl73DeadChosenDirect(R, pool); EdgeBl73UnplacedChosenGap(R, pool);
            });
            R.Section("NEG", delegate { NegDirectEntrances(R, pool); NegOldLanesUnchanged(R, pool); NegRuntimeDrift(R, pool); NegTruthDrift(R, pool); });
        }
        catch (Exception e) { R.Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace); }
        finally { ResetMine(); }
        R.Finish();
    }
}
