// B551_AtomCarrierScopeAdapter_Assert.cs — 会话512续 · 线 frames：通用「在场载体作用域 ta10」适配器 + trigger690 自然闭合 DA37/DA65 断言
//
// 被测：Core/StructuredAbility_AtomComposer_EntryFrames_CarrierTa10.cs（新）+ EventTriggers.cs 注册 + RuleCore.cs/Pilot.cs 最小接线（真实 PlayCard→teleport→FireTriggerAt→ExecuteStructuredPilotKeyword→本帧）。
// 口径：L1 Editor 断言（ownerprobe net8 实跑；非原版动态对拍）。
//   A SHAPE   适配器封闭形纯函数：正/负逐格（ta10 + 友/敌旗 + 卡种旗 + includeSelf∈{0,1}；其余严格中性）。
//   B SCOPE   TryClassify 只认 trigger690 行：DA37/DA65/DA30/DA32 为 trigger690（合形 true / 形状不合 false）；UM18(trigger240) 与任意非690 行 false。
//   C LIVE    真卡真装配：DA37/DA65 自然 ACCEPTED 2 行，kinds=FixedDamage/AddStats/AddTrait + 目标形状 ta10_allfiltered_clean(DA37 lg0) / ta10_carrier_allfiltered(其余)；其余 5 卡旧 lane/NotMine 不变。
//   D NAT37   真 RuleCore.PlayCard（手牌→扣费→上场→当回合抽到→teleport 队列体→新帧）：DA37 扣9费、敌方英雄/随从各-3、载具/友军/己方督军+2近战永久、零RNG、旧 owner 计数零；再 EndTurn 仍永久。
//   E NAT65   真 PlayCard：DA65 扣7费、载具/友军/己方督军+3近战 EOT + invulnerable310 EOT；敌方不动；零RNG；EndTurn 全部到期回原值。
//   F NEG     未当回合抽到的 DA37 真 PlayCard：不触发、零计数零状态零RNG；旧 lane DA30 真 PlayCard 仍旧 owner 执行且新帧零计数。
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using RuleEngine;

public static class B551_AtomCarrierScopeAdapter_Assert
{
    const string Tag = "[B551CARRIER]";

    static CardDef Get(List<CardDef> pool, string id)
    {
        if (pool == null) return null;
        for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].Id == id) return pool[i];
        return null;
    }
    static CardDef PreyCard(string id, int hp) { return new CardDef(id, id, "unit", "", "common", "Test", 1, 0, hp, 0); }
    static UnitState PlaceReady(BattleContext ctx, int p, int slot, CardDef card)
    {
        if (ctx == null || card == null || !BoardSpec.IsValid(slot) || ctx.Players[p].Board[slot] != null) return null;
        var u = new UnitState(ctx.NewInstance(card), false) { Exhausted = false };
        u.DeployedTurn = ctx.Turn; u.PlayOrder = ctx.TakePlayOrder(); u.SetOwnerSeat(p);
        ctx.Players[p].Board[slot] = u;
        return u;
    }
    static BattleContext Ctx(List<CardDef> pool, int seed)
    {
        var d0 = new List<CardDef> { new CardDef("B551_HERO0", "Hero0", "hero", "", null, "Test", 0, 2, 30, 0) };
        var d1 = new List<CardDef> { new CardDef("B551_HERO1", "Hero1", "hero", "", null, "Test", 0, 2, 30, 0) };
        var ctx = RuleCore.NewBattle(d0, d1, seed: seed, shuffle: false, cardPool: pool);
        RuleCore.PumpActionQueues(ctx);
        for (int p = 0; p < 2; p++)
        {
            ctx.Players[p].Hand.Clear(); ctx.Players[p].Deck.Clear(); ctx.Players[p].Discard.Clear();
            ctx.Players[p].Energy = 10; ctx.Players[p].MaxEnergy = 10;
        }
        return ctx;
    }
    static void ResetAll()
    {
        RuleCore.ResetAtomTriggerFramesForTest();
        RuleCore.ResetStructuredAtomRowComposerForTest();
        RuleCore.ResetStructuredStatCostBuffForTest();
        RuleCore.ResetStructuredPilotForTest();
        RuleCore.ResetStructuredDamageHealForTest();
        RuleCore.ResetStructuredAtomForTest();
    }
    static bool FramesZero()
    {
        return RuleCore.AtomTriggerFramesAttemptsForTest == 0 && RuleCore.AtomTriggerFramesRunsForTest == 0 && RuleCore.AtomTriggerFramesStepsForTest == 0
            && RuleCore.AtomTriggerFramesHitsForTest == 0 && RuleCore.AtomTriggerFramesDeclinedForTest == 0 && RuleCore.AtomTriggerFramesDriftForTest == 0;
    }
    static bool ComposerZero()
    {
        return RuleCore.StructuredAtomRowComposerRunsForTest == 0 && RuleCore.StructuredAtomRowComposerStepsForTest == 0 && RuleCore.StructuredAtomRowComposerHitsForTest == 0
            && RuleCore.StructuredAtomRowComposerDeclinedForTest == 0 && RuleCore.StructuredAtomRowComposerDriftForTest == 0 && RuleCore.StructuredAtomRowComposerHealsForTest == 0
            && RuleCore.StructuredAtomRowComposerHealActualForTest == 0 && RuleCore.StructuredAtomRowComposerStatHitsForTest == 0 && RuleCore.StructuredAtomRowComposerTraitHitsForTest == 0;
    }
    static string FramesText()
    {
        return "att=" + RuleCore.AtomTriggerFramesAttemptsForTest + " runs=" + RuleCore.AtomTriggerFramesRunsForTest + " steps=" + RuleCore.AtomTriggerFramesStepsForTest + " hits=" + RuleCore.AtomTriggerFramesHitsForTest
            + " declined=" + RuleCore.AtomTriggerFramesDeclinedForTest + " drift=" + RuleCore.AtomTriggerFramesDriftForTest;
    }
    static string ComposerText()
    {
        return "runs=" + RuleCore.StructuredAtomRowComposerRunsForTest + " steps=" + RuleCore.StructuredAtomRowComposerStepsForTest + " hits=" + RuleCore.StructuredAtomRowComposerHitsForTest + " declined=" + RuleCore.StructuredAtomRowComposerDeclinedForTest
            + " drift=" + RuleCore.StructuredAtomRowComposerDriftForTest + " heals=" + RuleCore.StructuredAtomRowComposerHealsForTest + " statHits=" + RuleCore.StructuredAtomRowComposerStatHitsForTest + " traitHits=" + RuleCore.StructuredAtomRowComposerTraitHitsForTest;
    }
    static string Stats(UnitState u)
    {
        if (u == null) return "null";
        return (u.Name ?? "?") + "(atk=" + u.Attack + ",rng=" + u.RangedAttack + ",arm=" + u.Armor + ",hp=" + u.Health + "/" + u.MaxHealth + ",tb=" + (u.TempBuffs == null ? -1 : u.TempBuffs.Count) + ",inv=" + u.KwValue("invulnerable") + ")";
    }
    static bool OldZero() { return RuleCore.StructuredStatCostBuffExecutionsForTest == 0 && RuleCore.StructuredDamageHealExecutionsForTest == 0 && RuleCore.StructuredPilotExecutionsForTest == 0 && RuleCore.StructuredAtomExecutionsForTest == 0; }

    static CardAbilitiesTruth.CriteriaDto BaseCriteria()
    {
        return new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeHero = 1, includeMinions = 1, includeSelf = 1 };
    }

    // ── A · 封闭形纯函数 ─────────────────────────────────────────────────────────────────────────────────────
    static void SectionShape(OwnerAssertReporter R)
    {
        string w = RuleCore.AtomTriggerCarrierTa10CriteriaWhyForTest(null);
        R.Ok(w != null && w.Contains("targetCriteria 缺席"), "SHAPE.null.reject", w ?? "null");
        w = RuleCore.AtomTriggerCarrierTa10CriteriaWhyForTest(BaseCriteria());
        R.Ok(w == null, "SHAPE.liveDA37IncludeSelf1.base.accept", w ?? "null");

        // 正例：允许的旗标组合
        var c = BaseCriteria(); c.includeSelf = 0; w = RuleCore.AtomTriggerCarrierTa10CriteriaWhyForTest(c);
        R.Ok(w == null, "SHAPE.includeSelf0.accept", w ?? "null");
        c = BaseCriteria(); c.friendlyUnits = 0; c.enemyUnits = 1; c.includeHero = 1; c.includeMinions = 0; c.includeRemnants = 1; c.includeSelf = 0; w = RuleCore.AtomTriggerCarrierTa10CriteriaWhyForTest(c);
        R.Ok(w == null, "SHAPE.enemyHeroPlusRemnants.accept", w ?? "null");
        c = BaseCriteria(); c.friendlyUnits = 1; c.enemyUnits = 1; c.includeSpells = 1; c.includeWhispers = 1; c.includeSelf = 0; w = RuleCore.AtomTriggerCarrierTa10CriteriaWhyForTest(c);
        R.Ok(w == null, "SHAPE.bothSidesPlusSpellsWhispers.accept", w ?? "null");

        // 负例：逐格破坏，必须 NotMine（非 null 原因）
        string[] names = { "ta30", "friendly2", "enemy2", "bothZero", "includeHero2", "includeMinions2", "includeSpells2", "includeWhispers2", "includeRemnants2", "includeWeapons1", "includeHeroParts1", "includeSelf2", "includeSelfNeg1", "excludeNotSelf1", "excludeSimilarCards1", "excludeTargetted1", "excludeFriendlyHero1", "excludeEnemyHero1", "chosenArmy1", "armyFilter1", "keywordFilter10", "excludeRace1", "traitsFilter390", "excludeTrait1", "conditionsFilter243", "excludeCondition1", "attackFilter1", "attackFilterOption1", "currentHealthFilter1", "currentHealthFilterOption1", "manaCostFilter1", "manaCostFilterOption1", "rarityFilter1", "rarityFilterOption1", "spellType1", "selectFromChooseResolution1", "filterSpecificCards", "excludeEnchantments", "maxTargets1", "targetSelectMethod1", "playerTurn10", "countOptions1", "triggerIf2", "referenceValue1", "countCriteriaNonNeutral" };
        int bad = 0; var badNames = new List<string>();
        foreach (var nm in names)
        {
            var x = BaseCriteria(); string why = null;
            switch (nm)
            {
                case "ta30": x.targetsAffected = 30; break;
                case "friendly2": x.friendlyUnits = 2; break;
                case "enemy2": x.enemyUnits = 2; break;
                case "bothZero": x.friendlyUnits = 0; x.enemyUnits = 0; break;
                case "includeHero2": x.includeHero = 2; break;
                case "includeMinions2": x.includeMinions = 2; break;
                case "includeSpells2": x.includeSpells = 2; break;
                case "includeWhispers2": x.includeWhispers = 2; break;
                case "includeRemnants2": x.includeRemnants = 2; break;
                case "includeWeapons1": x.includeWeapons = 1; break;
                case "includeHeroParts1": x.includeHeroParts = 1; break;
                case "includeSelf2": x.includeSelf = 2; break;
                case "includeSelfNeg1": x.includeSelf = -1; break;
                case "excludeNotSelf1": x.excludeNotSelf = 1; break;
                case "excludeSimilarCards1": x.excludeSimilarCards = 1; break;
                case "excludeTargetted1": x.excludeTargetted = 1; break;
                case "excludeFriendlyHero1": x.excludeFriendlyHero = 1; break;
                case "excludeEnemyHero1": x.excludeEnemyHero = 1; break;
                case "chosenArmy1": x.chosenArmy = 1; break;
                case "armyFilter1": x.armyFilter = 1; break;
                case "keywordFilter10": x.keywordFilter = 10; break;
                case "excludeRace1": x.excludeRace = 1; break;
                case "traitsFilter390": x.traitsFilter = 390; break;
                case "excludeTrait1": x.excludeTrait = 1; break;
                case "conditionsFilter243": x.conditionsFilter = 243; break;
                case "excludeCondition1": x.excludeCondition = 1; break;
                case "attackFilter1": x.attackFilter = 1; break;
                case "attackFilterOption1": x.attackFilterOption = 1; break;
                case "currentHealthFilter1": x.currentHealthFilter = 1; break;
                case "currentHealthFilterOption1": x.currentHealthFilterOption = 1; break;
                case "manaCostFilter1": x.manaCostFilter = 1; break;
                case "manaCostFilterOption1": x.manaCostFilterOption = 1; break;
                case "rarityFilter1": x.rarityFilter = 1; break;
                case "rarityFilterOption1": x.rarityFilterOption = 1; break;
                case "spellType1": x.spellType = 1; break;
                case "selectFromChooseResolution1": x.selectFromChooseResolution = 1; break;
                case "filterSpecificCards": x.filterSpecificCards = new[] { "EC32" }; break;
                case "excludeEnchantments": x.excludeEnchantments = new[] { 1 }; break;
                case "maxTargets1": x.maxTargets = 1; break;
                case "targetSelectMethod1": x.targetSelectMethod = 1; break;
                case "playerTurn10": x.playerTurn = 10; break;
                case "countOptions1": x.countOptions = 1; break;
                case "triggerIf2": x.triggerIf = 2; break;
                case "referenceValue1": x.referenceValue = 1; break;
                case "countCriteriaNonNeutral": x.countCriteria = new CardAbilitiesTruth.CountCriteriaDto { targetsAffected = 10 }; break;
            }
            why = RuleCore.AtomTriggerCarrierTa10CriteriaWhyForTest(x);
            if (why == null) { bad++; badNames.Add(nm); }
        }
        R.Ok(bad == 0 && names.Length == 45, "SHAPE.negatives45.allRejected", "bad=" + bad + " " + string.Join(",", badNames));
        R.Ok(RuleCore.AtomTriggerCarrierTa10CriteriaWhyForTest(BaseCriteria()) == null, "SHAPE.pureRead.afterNegatives.stillAccept", "");
    }

    // ── B · 作用域：只认 trigger690 行 ─────────────────────────────────────────────────────────────────────────
    static void SectionScope(OwnerAssertReporter R, List<CardDef> pool)
    {
        string got;
        got = RuleCore.AtomTriggerCarrierTa10ClassifyForTest(Get(pool, "DA37"), 0, 0);
        R.Ok(got == "true|ta10_carrier_allfiltered", "SCOPE.DA37.lg0.cleanShape.classifiedByCarrierAdapterIfAsked", got);
        got = RuleCore.AtomTriggerCarrierTa10ClassifyForTest(Get(pool, "DA37"), 0, 1);
        R.Ok(got == "true|ta10_carrier_allfiltered", "SCOPE.DA37.lg1.includeSelf1.classified", got);
        got = RuleCore.AtomTriggerCarrierTa10ClassifyForTest(Get(pool, "DA65"), 0, 0);
        R.Ok(got == "true|ta10_carrier_allfiltered", "SCOPE.DA65.lg0.classified", got);
        got = RuleCore.AtomTriggerCarrierTa10ClassifyForTest(Get(pool, "DA65"), 0, 1);
        R.Ok(got == "true|ta10_carrier_allfiltered", "SCOPE.DA65.lg1.classified", got);
        got = RuleCore.AtomTriggerCarrierTa10ClassifyForTest(Get(pool, "AM28"), 0, 0);
        R.Ok(got.StartsWith("false|", StringComparison.Ordinal) && got.Contains("非 trigger690"), "SCOPE.AM28.trigger240.sameTa10Shape.outOfScopeBeforeCriteria", got);
        got = RuleCore.AtomTriggerCarrierTa10ClassifyForTest(Get(pool, "UM18"), 0, 0);
        R.Ok(got.StartsWith("false|", StringComparison.Ordinal) && got.Contains("非 trigger690"), "SCOPE.UM18.trigger240.cleanTa10.outOfScope", got);
        got = RuleCore.AtomTriggerCarrierTa10ClassifyForTest(Get(pool, "DA30"), 0, 0);
        R.Ok(got == "true|ta10_carrier_allfiltered" && RuleCore.AtomTrigger690DecodeWhyForTest(Get(pool, "DA30")).StartsWith("LEGACY_PREEMPT", StringComparison.Ordinal), "SCOPE.DA30.trigger690.shapeAcceptedButFrameLegacyPreempts", got + " | frame=" + RuleCore.AtomTrigger690DecodeWhyForTest(Get(pool, "DA30")).Substring(0, 30));
        got = RuleCore.AtomTriggerCarrierTa10ClassifyForTest(Get(pool, "DA32"), 0, 0);
        R.Ok(got.StartsWith("false|", StringComparison.Ordinal) && got.Contains("targetsAffected=20"), "SCOPE.DA32.trigger690.ta20Reject", got);
        got = RuleCore.AtomTriggerCarrierTa10ClassifyForTest(Get(pool, "DA37"), 5, 0);
        R.Ok(got.StartsWith("false|", StringComparison.Ordinal), "SCOPE.invalidAbilityIndex.false", got);
        got = RuleCore.AtomTriggerCarrierTa10ClassifyForTest(Get(pool, "DA37"), 0, 5);
        R.Ok(got.StartsWith("false|", StringComparison.Ordinal), "SCOPE.invalidLogicIndex.false", got);
        got = RuleCore.AtomTriggerCarrierTa10ClassifyForTest(null, 0, 0);
        R.Ok(got.StartsWith("false|", StringComparison.Ordinal), "SCOPE.nullCard.false", got);
    }

    // ── C · live 真卡解码 kinds ──────────────────────────────────────────────────────────────────────────────
    static void SectionLive(OwnerAssertReporter R, List<CardDef> pool)
    {
        var da37 = Get(pool, "DA37"); var da65 = Get(pool, "DA65");
        string w37 = RuleCore.AtomTrigger690DecodeWhyForTest(da37);
        string w65 = RuleCore.AtomTrigger690DecodeWhyForTest(da65);
        R.Ok(w37.StartsWith("ACCEPTED", StringComparison.Ordinal) && w37.Contains("steps=2"), "LIVE.DA37.accepted2Rows", w37);
        R.Ok(w65.StartsWith("ACCEPTED", StringComparison.Ordinal) && w65.Contains("steps=2"), "LIVE.DA65.accepted2Rows", w65);
        var p37 = RuleCore.AtomTrigger690PlanForTest(da37);
        var p65 = RuleCore.AtomTrigger690PlanForTest(da65);
        string s37 = string.Join(" ; ", p37), s65 = string.Join(" ; ", p65);
        R.Ok(p37.Length == 2 && p37[0] == "ab0.lg0:ca10|LineA.FixedDamage|ta10_allfiltered_clean" && p37[1] == "ab0.lg1:ca30|AddStats|ta10_carrier_allfiltered", "LIVE.DA37.kinds.fixedDamageCleanThenAddStatsCarrier", s37);
        R.Ok(p65.Length == 2 && p65[0] == "ab0.lg0:ca30|AddStats|ta10_carrier_allfiltered" && p65[1] == "ab0.lg1:ca30|AddTrait|ta10_carrier_allfiltered", "LIVE.DA65.kinds.addStatsThenAddTraitBothCarrier", s65);
        // 其余 5 卡不变
        R.Ok(RuleCore.AtomTrigger690DecodeWhyForTest(Get(pool, "DA17")).StartsWith("LEGACY_PREEMPT", StringComparison.Ordinal) && RuleCore.AtomTrigger690DecodeWhyForTest(Get(pool, "DA17")).Contains("StructuredDamageHeal"), "LIVE.DA17.legacyPreemptUnchanged", "");
        R.Ok(RuleCore.AtomTrigger690DecodeWhyForTest(Get(pool, "DA30")).StartsWith("LEGACY_PREEMPT", StringComparison.Ordinal) && RuleCore.AtomTrigger690DecodeWhyForTest(Get(pool, "DA30")).Contains("StructuredStatCostBuff"), "LIVE.DA30.legacyPreemptUnchanged", "");
        R.Ok(RuleCore.AtomTrigger690DecodeWhyForTest(Get(pool, "DA67")).StartsWith("LEGACY_PREEMPT", StringComparison.Ordinal) && RuleCore.AtomTrigger690DecodeWhyForTest(Get(pool, "DA67")).Contains("StructuredControl"), "LIVE.DA67.legacyPreemptUnchanged", "");
        string w25 = RuleCore.AtomTrigger690DecodeWhyForTest(Get(pool, "DA25"));
        R.Ok(w25.StartsWith("NOTMINE", StringComparison.Ordinal) && w25.Contains("ta=0"), "LIVE.DA25.stillNotMine", w25);
        string w32 = RuleCore.AtomTrigger690DecodeWhyForTest(Get(pool, "DA32"));
        R.Ok(w32.StartsWith("NOTMINE", StringComparison.Ordinal) && w32.Contains("playersAffected=10"), "LIVE.DA32.stillNotMine", w32);
        var scan = RuleCore.AtomTriggerFramesScanForTest(pool, 690);
        int acc = 0, pre = 0, nm = 0;
        foreach (var l in scan) { if (l.Contains("\tACCEPTED|")) acc++; else if (l.Contains("\tLEGACY_PREEMPT|")) pre++; else if (l.Contains("\tNOTMINE|")) nm++; }
        R.Ok(scan.Length == 7 && acc == 2 && pre == 3 && nm == 2, "LIVE.scan690.counts.accepted2.preempt3.notMine2", "n=" + scan.Length + " acc=" + acc + " pre=" + pre + " nm=" + nm);
        // 240 仍全骨架拒绝
        int sk = 0; var s240 = RuleCore.AtomTriggerFramesScanForTest(pool, 240);
        foreach (var l in s240) if (l.Contains("\tSKELETON|")) sk++;
        R.Ok(s240.Length == 33 && sk == 33, "LIVE.scan240.stillAllSkeleton", "n=" + s240.Length + " sk=" + sk);
        R.Ok(FramesZero() && ComposerZero(), "LIVE.triagePureRead.noCounters", FramesText() + " | " + ComposerText());
    }

    // ── D · DA37 真 PlayCard（当回合抽到→传送触发）────────────────────────────────────────────────────────────
    static void SectionNaturalDA37(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetAll();
        var da37 = Get(pool, "DA37");
        var ctx = Ctx(pool, seed: 551);
        var ps = ctx.Players[0]; var os = ctx.Players[1];
        var ally = PlaceReady(ctx, 0, 3, PreyCard("B551_ALLY_DA37", 20));
        var foe = PlaceReady(ctx, 1, 2, PreyCard("B551_FOE_DA37", 20));
        var ownW = ps.Warlord; var foeW = os.Warlord;
        var inst = ctx.NewInstance(da37); inst.DrawnThisTurn = true; ps.Hand.Add(inst);
        int allyA0 = ally.Attack, ownWA0 = ownW.Attack, foeH0 = foe.Health, foeWH0 = foeW.Health, foeA0 = foe.Attack, foeWA0 = foeW.Attack;
        int ri0 = ctx.RandomNumbersIndex;
        ResetAll();
        int code = RuleCore.PlayCard(ctx, 0, 0, 2);
        RuleCore.PumpActionQueues(ctx);
        var carrier = ps.Board[2];
        bool placed = carrier != null && carrier.Card != null && carrier.Card.Id == "DA37";
        R.Ok(code == RuleCodes.OK && placed && ps.Energy == 1 && ps.Hand.Count == 0 && ps.Discard.Count == 0, "NAT37.realPlayCard.OK.cost9.energy1.boardSlot2.unitNotDiscard", "code=" + code + " placed=" + placed + " energy=" + ps.Energy + " hand=" + ps.Hand.Count + " discard=" + ps.Discard.Count);
        if (!placed) return;
        R.Ok(carrier.Attack == 11 && carrier.RangedAttack == 0 && carrier.Armor == 2 && carrier.MaxHealth == 9 && carrier.Health == 9, "NAT37.carrier.selfBuffedMelee9to11.othersSame", Stats(carrier));
        R.Ok(ally.Attack == allyA0 + 2 && ownW.Attack == ownWA0 + 2 && ally.RangedAttack == 0 && ownW.RangedAttack == 0, "NAT37.friendlyTroopAndOwnWarlord.eachMeleePlus2", Stats(ally) + " | " + Stats(ownW));
        R.Ok(foe.Health == foeH0 - 3 && foeW.Health == foeWH0 - 3 && foe.Health == 17 && foeW.Health == 27, "NAT37.enemyMinionAndEnemyWarlord.eachDamaged3Normal", Stats(foe) + " | " + Stats(foeW));
        R.Ok(foe.Attack == foeA0 && foeW.Attack == foeWA0 && foe.Attack == 0 && foeW.Attack == 2, "NAT37.enemyStatsNotBuffed", Stats(foe) + " | " + Stats(foeW));
        R.Ok(ctx.RandomNumbersIndex == ri0, "NAT37.zeroRng", "ri " + ri0 + "→" + ctx.RandomNumbersIndex);
        R.Ok(RuleCore.AtomTriggerFramesAttemptsForTest == 1 && RuleCore.AtomTriggerFramesRunsForTest == 1 && RuleCore.AtomTriggerFramesStepsForTest == 2 && RuleCore.AtomTriggerFramesHitsForTest == 5 && RuleCore.AtomTriggerFramesDeclinedForTest == 0 && RuleCore.AtomTriggerFramesDriftForTest == 0,
            "NAT37.frameCounters.att1.runs1.steps2.hits5.declined0.drift0", FramesText());
        R.Ok(RuleCore.StructuredAtomRowComposerRunsForTest == 1 && RuleCore.StructuredAtomRowComposerStepsForTest == 2 && RuleCore.StructuredAtomRowComposerHitsForTest == 5 && RuleCore.StructuredAtomRowComposerStatHitsForTest == 3 && RuleCore.StructuredAtomRowComposerTraitHitsForTest == 0 && RuleCore.StructuredAtomRowComposerHealsForTest == 0 && RuleCore.StructuredAtomRowComposerDriftForTest == 0,
            "NAT37.sharedComposer.runs1.steps2.hits5.statHits3.traitHits0.heals0.drift0", ComposerText());
        R.Ok(OldZero(), "NAT37.oldOwnersZero.noDoubleExecution", "scb=" + RuleCore.StructuredStatCostBuffExecutionsForTest + " dh=" + RuleCore.StructuredDamageHealExecutionsForTest + " pilot=" + RuleCore.StructuredPilotExecutionsForTest + " atom=" + RuleCore.StructuredAtomExecutionsForTest);
        R.Ok(!inst.DrawnThisTurn, "NAT37.instance.drawnThisTurnClearedByTeleport", "drawn=" + inst.DrawnThisTurn);
        // 永久性：扫四档到期 + 过回合，+2 近战仍在
        int rev = carrier.RevertBuffs(true, 0) + carrier.RevertBuffs(true, 1) + carrier.RevertBuffs(false, 0) + carrier.RevertBuffs(false, 1);
        RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx);
        R.Ok(rev == 0 && carrier.Attack == 11 && ally.Attack == allyA0 + 2 && ownW.Attack == ownWA0 + 2 && foe.Health == 17 && foeW.Health == 27, "NAT37.effectsPermanent.sweep0.afterEndTurnStill", "rev=" + rev + " " + Stats(carrier) + " | " + Stats(ally) + " | " + Stats(ownW) + " | " + Stats(foe) + " | " + Stats(foeW));
        R.Ok(RuleCore.AtomTriggerFramesRunsForTest == 1 && FramesText().Contains("hits=5"), "NAT37.endTurnNoRetrigger", FramesText());
    }

    // ── E · DA65 真 PlayCard（EOT 增益 + invulnerable310 EOT）─────────────────────────────────────────────────
    static void SectionNaturalDA65(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetAll();
        var da65 = Get(pool, "DA65");
        var ctx = Ctx(pool, seed: 552);
        var ps = ctx.Players[0]; var os = ctx.Players[1];
        var ally = PlaceReady(ctx, 0, 3, PreyCard("B551_ALLY_DA65", 20));
        var foe = PlaceReady(ctx, 1, 2, PreyCard("B551_FOE_DA65", 20));
        var ownW = ps.Warlord; var foeW = os.Warlord;
        var inst = ctx.NewInstance(da65); inst.DrawnThisTurn = true; ps.Hand.Add(inst);
        int allyA0 = ally.Attack, ownWA0 = ownW.Attack, foeH0 = foe.Health, foeWH0 = foeW.Health, ri0 = ctx.RandomNumbersIndex;
        ResetAll();
        int code = RuleCore.PlayCard(ctx, 0, 0, 2);
        RuleCore.PumpActionQueues(ctx);
        var carrier = ps.Board[2];
        bool placed = carrier != null && carrier.Card != null && carrier.Card.Id == "DA65";
        R.Ok(code == RuleCodes.OK && placed && ps.Energy == 3 && ps.Hand.Count == 0 && ps.Discard.Count == 0, "NAT65.realPlayCard.OK.cost7.energy3.boardSlot2.unitNotDiscard", "code=" + code + " placed=" + placed + " energy=" + ps.Energy + " hand=" + ps.Hand.Count + " discard=" + ps.Discard.Count);
        if (!placed) return;
        R.Ok(carrier.Attack == 8 && carrier.RangedAttack == 5 && carrier.Armor == 2 && carrier.Health == 7 && carrier.MaxHealth == 7, "NAT65.carrier.melee5to8EOT.othersSame", Stats(carrier));
        R.Ok(ally.Attack == allyA0 + 3 && ownW.Attack == ownWA0 + 3 && ally.Attack == 3 && ownW.Attack == 5, "NAT65.allyAndOwnWarlord.meleePlus3EOT", Stats(ally) + " | " + Stats(ownW));
        R.Ok(carrier.KwValue("invulnerable") == 1 && ally.KwValue("invulnerable") == 1 && ownW.KwValue("invulnerable") == 1 && carrier.Has("invulnerable") && ally.Has("invulnerable") && ownW.Has("invulnerable"), "NAT65.threeFriendlyTargets.gainInvulnerable310", Stats(carrier) + " | " + Stats(ally) + " | " + Stats(ownW));
        R.Ok(foe.KwValue("invulnerable") == 0 && foeW.KwValue("invulnerable") == 0, "NAT65.enemiesNoInvulnerable", Stats(foe) + " | " + Stats(foeW));
        R.Ok(foe.Health == foeH0 && foeW.Health == foeWH0 && foe.Attack == 0 && foeW.Attack == 2, "NAT65.enemiesUntouched", Stats(foe) + " | " + Stats(foeW));
        R.Ok(ctx.RandomNumbersIndex == ri0, "NAT65.zeroRng", "ri " + ri0 + "→" + ctx.RandomNumbersIndex);
        R.Ok(RuleCore.AtomTriggerFramesAttemptsForTest == 1 && RuleCore.AtomTriggerFramesRunsForTest == 1 && RuleCore.AtomTriggerFramesStepsForTest == 2 && RuleCore.AtomTriggerFramesHitsForTest == 6 && RuleCore.AtomTriggerFramesDeclinedForTest == 0 && RuleCore.AtomTriggerFramesDriftForTest == 0,
            "NAT65.frameCounters.att1.runs1.steps2.hits6.declined0.drift0", FramesText());
        R.Ok(RuleCore.StructuredAtomRowComposerRunsForTest == 1 && RuleCore.StructuredAtomRowComposerStepsForTest == 2 && RuleCore.StructuredAtomRowComposerHitsForTest == 6 && RuleCore.StructuredAtomRowComposerStatHitsForTest == 3 && RuleCore.StructuredAtomRowComposerTraitHitsForTest == 3 && RuleCore.StructuredAtomRowComposerHealsForTest == 0 && RuleCore.StructuredAtomRowComposerDriftForTest == 0,
            "NAT65.sharedComposer.runs1.steps2.hits6.statHits3.traitHits3.heals0.drift0", ComposerText());
        R.Ok(OldZero(), "NAT65.oldOwnersZero.noDoubleExecution", "scb=" + RuleCore.StructuredStatCostBuffExecutionsForTest + " dh=" + RuleCore.StructuredDamageHealExecutionsForTest + " pilot=" + RuleCore.StructuredPilotExecutionsForTest + " atom=" + RuleCore.StructuredAtomExecutionsForTest);
        R.Ok(!inst.DrawnThisTurn, "NAT65.instance.drawnThisTurnCleared", "drawn=" + inst.DrawnThisTurn);
        // EOT：己方回合结束 → 近战 +3 与 invulnerable 同时撤，其它对象不被误撤
        RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx);
        R.Ok(carrier.Attack == 5 && ally.Attack == allyA0 && ownW.Attack == ownWA0 && carrier.KwValue("invulnerable") == 0 && ally.KwValue("invulnerable") == 0 && ownW.KwValue("invulnerable") == 0
            && !carrier.Has("invulnerable") && !ally.Has("invulnerable") && !ownW.Has("invulnerable"),
            "NAT65.endOfTurn.bothMelee3AndInvulnerableExpire.statsBack", Stats(carrier) + " | " + Stats(ally) + " | " + Stats(ownW));
        R.Ok(carrier.TempBuffs != null && carrier.TempBuffs.Count == 0 && ally.TempBuffs != null && ally.TempBuffs.Count == 0, "NAT65.endOfTurn.tempBuffsCleared", Stats(carrier) + " | " + Stats(ally));
        R.Ok(foe.Health == foeH0 && foeW.Health == foeWH0 && RuleCore.AtomTriggerFramesRunsForTest == 1 && ctx.RandomNumbersIndex == ri0, "NAT65.endTurn.enemiesStillUntouched.noRetrigger.zeroRng", FramesText());
    }

    // ── F · 自然负例 + 旧 lane 真触发零回归 ───────────────────────────────────────────────────────────────────
    static void SectionNegAndOld(OwnerAssertReporter R, List<CardDef> pool)
    {
        // F1 同一张 DA37：不是当回合抽到的 → PlayCard 成功上场但 teleport 690 不触发
        ResetAll();
        var da37 = Get(pool, "DA37");
        var ctx = Ctx(pool, seed: 553);
        var ps = ctx.Players[0]; var os = ctx.Players[1];
        var ally = PlaceReady(ctx, 0, 3, PreyCard("B551_ALLY_N", 20));
        var foe = PlaceReady(ctx, 1, 2, PreyCard("B551_FOE_N", 20));
        var ownW = ps.Warlord; var foeW = os.Warlord;
        var inst = ctx.NewInstance(da37); inst.DrawnThisTurn = false; ps.Hand.Add(inst);
        int ri0 = ctx.RandomNumbersIndex;
        ResetAll();
        int code = RuleCore.PlayCard(ctx, 0, 0, 2);
        RuleCore.PumpActionQueues(ctx);
        var carrier = ps.Board[2];
        bool placed = carrier != null && carrier.Card != null && carrier.Card.Id == "DA37";
        R.Ok(code == RuleCodes.OK && placed && ps.Energy == 1 && ps.Hand.Count == 0 && ps.Discard.Count == 0, "NEG37.notDrawnThisTurn.playStillOK.boarded", "code=" + code + " placed=" + placed + " energy=" + ps.Energy + " discard=" + ps.Discard.Count);
        R.Ok(placed && carrier.Attack == 9 && carrier.RangedAttack == 0 && carrier.MaxHealth == 9 && ally.Attack == 0 && ownW.Attack == 2 && foe.Health == 20 && foeW.Health == 30, "NEG37.notDrawn.noTeleportNoBuffNoDamage", Stats(carrier) + " | " + Stats(ally) + " | " + Stats(ownW) + " | " + Stats(foe) + " | " + Stats(foeW));
        R.Ok(FramesZero() && ComposerZero() && OldZero() && ctx.RandomNumbersIndex == ri0, "NEG37.notDrawn.zeroCounters.zeroRng.oldZero", FramesText() + " | " + ComposerText() + " | ri=" + ctx.RandomNumbersIndex);

        // F2 旧 lane DA30：真 PlayCard 当回合抽到 teleport → StructuredStatCostBuff 仍执行，新帧让路零计数
        ResetAll();
        var da30 = Get(pool, "DA30");
        var c2 = Ctx(pool, seed: 554);
        var ps2 = c2.Players[0];
        var ally2 = PlaceReady(c2, 0, 3, PreyCard("B551_ALLY_OLD", 20));
        var inst30 = c2.NewInstance(da30); inst30.DrawnThisTurn = true; ps2.Hand.Add(inst30);
        int ri2 = c2.RandomNumbersIndex;
        ResetAll();
        int code2 = RuleCore.PlayCard(c2, 0, 0, 2);
        RuleCore.PumpActionQueues(c2);
        var carrier30 = ps2.Board[2];
        bool placed30 = carrier30 != null && carrier30.Card != null && carrier30.Card.Id == "DA30";
        int scb = RuleCore.StructuredStatCostBuffExecutionsForTest;
        R.Ok(code2 == RuleCodes.OK && placed30 && ps2.Energy == 4 && scb == 1, "OLD30.realPlayCard.oldOwnerStructuredStatCostBuffExecutedOnce", "code=" + code2 + " placed=" + placed30 + " energy=" + ps2.Energy + " scb=" + scb);
        R.Ok(placed30 && carrier30.Attack == 7 && carrier30.RangedAttack == 5 && carrier30.Armor == 1 && carrier30.Health == 7 && carrier30.MaxHealth == 7 && ally2.Attack == 1 && ally2.RangedAttack == 1 && ally2.Health == 21 && ally2.MaxHealth == 21 && ally2.Armor == 0, "OLD30.oldLaneActualEffect.selfAndAlly.meleeRangedHealthPlus1.armourSame", Stats(carrier30) + " | " + Stats(ally2));
        R.Ok(FramesZero() && ComposerZero() && RuleCore.StructuredAtomExecutionsForTest == 0 && c2.RandomNumbersIndex == ri2, "OLD30.newFrameBypassed.zeroCounters.zeroRng", FramesText() + " | " + ComposerText() + " | ri=" + c2.RandomNumbersIndex);
        RuleCore.ResetStructuredStatCostBuffForTest();
    }

    public static void Run()
    {
        var R = new OwnerAssertReporter(Tag);
        List<CardDef> pool = null;
        try { pool = CardDatabase.Load(); CardAbilitiesTruth.WarmUp(); }
        catch (Exception e) { R.Ok(false, "setup.loadPoolOrTruth", e.GetType().Name + ": " + e.Message); }
        R.Ok(pool != null && pool.Count > 1000 && CardAbilitiesTruth.IsLoaded, "setup.poolAndTruthLoaded", "pool=" + (pool == null ? -1 : pool.Count) + " truth=" + CardAbilitiesTruth.Count);
        ResetAll();
        if (pool != null && CardAbilitiesTruth.IsLoaded)
        {
            R.Section("A.SHAPE.closedCarrierTa10Criteria", () => SectionShape(R));
            R.Section("B.SCOPE.trigger690Only", () => SectionScope(R, pool));
            R.Section("C.LIVE.naturalClaims", () => SectionLive(R, pool));
            R.Section("D.NAT37.realPlayCard.teleport", () => SectionNaturalDA37(R, pool));
            R.Section("E.NAT65.realPlayCard.teleport", () => SectionNaturalDA65(R, pool));
            R.Section("F.NEG.oldLane", () => SectionNegAndOld(R, pool));
        }
        ResetAll();
        R.Finish();
    }
}
