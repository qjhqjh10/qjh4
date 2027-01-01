// B563_EnchantDownstream_Assert — 会话514 · enchant 线（bt12/15 附魔下游派发接线）Editor L1 断言
//
// 证明对象（全部真卡表 / 真 PlayCard / 真事件派发；非 ForTest 直投）：
//   DATA           生产总闸打开后，只有模板形状通过「下游派发能力闸」的 4 张被自然认领：EC38 · EC51 · SOR57 · UM113；
//                  其余 3 张（GOF106 · SW46 · ASH72）仍 NotMine（Why=template downstream dispatch unproven），零计数零 Drift。
//   POS_SOR57      Hallowed Martyrs：打出→挂到己方督军 bt12；督军受 1 点自然伤害→Penitence/Rage(130)→B115 ca320→既有 410 sink→ab1 ca10：
//                  3 个敌方部队里恰好 2 个各掉 1 血；敌方督军 / 自己能量 / 信仰不动；RNG 恰 2 次（两次无放回随机抽取）。
//   POS_EC38       Pledge to the Dark Prince：打出→只挂点定友方部队 bt12；Slay(120)→B115 ca20 治 2 ＋ ca40 markOfChaos(8) type30：
//                  目标 +2 血（只一次）、近战 +2 / 远程 +2、Dark Pact 1 层；旧正文路同拍双发的病态（+4 血 / 2 层）不再出现。
//   POS_UM113      Duty's End：打出→只挂点定友方部队 bt12；载体自然死亡→Backlash/ThisUnitDeath(80)→B115 ca410：
//                  全部友方单位的 Codex 各真触发恰一次（UM3 Firstborn +1/+1/+1；UM24 Lieutenant Calsius 对敌督军 3 伤 → 30→27）。
//   POS_EC51       Coterie of the Conceited：打出→挂己方督军 bt12；过两个回合到自己下一个回合开始（ctx.Active==0 / turn3）→
//                  新增 RunEnchantBuffTurnStartPlayerPass→B115 ca100：手牌恰好 +1 张，且是 6 张 Combat Elixir 之一。
//   NEG_UNPROVEN   GOF106 / SW46 / ASH72 真打仍走旧路（零本 owner 计数）：GOF106 Mob 旧路 +1 攻击并到期归零；SW46 旧 PersistentEffects(when) 仍在；
//                  ASH72 旧路 backlash 关键词 + FxOps + 死亡回手仍工作。
using System;
using System.Collections.Generic;
using RuleEngine;
using UnityEngine;

public static class B563_EnchantDownstream_Assert
{
    const string Tag = "B563ENCHDS";
    const string ASH72 = "ASH72", EC38 = "EC38", EC51 = "EC51", GOF106 = "GOF106", SOR57 = "SOR57", SW46 = "SW46", UM113 = "UM113";
    const string TokASH72 = "d4ed3be9de80b00469a9cd255df63f35";
    const string TokEC38 = "d0549600681827a42963bd24a46f297a";
    const string TokEC51 = "e9d68c658708e7149b6ddefa492e7357";
    const string TokGOF106 = "0094e6b79ffe12e4c8d9fd70beb02b5e";
    const string TokSOR57 = "752141bbf0543314987e3b9afed938af";
    const string TokSW46 = "41e94f2d95a5b6143b44d5356a486213";
    const string TokUM113 = "ed8105674efc55e4185a5c74d5abf844";
    static readonly string[] EnabledIds = { EC38, EC51, SOR57, UM113 };
    static readonly string[] UnprovenIds = { ASH72, GOF106, SW46 };
    static readonly string[] ElixirIds =
    {
        "5a8a11b2a89796f48b34fbec8db6f452", "70199b6f183ec364082ca16e62f3d0cb", "6e6d14006d8e9514b83a6c99e572081c",
        "9215799995ff7a941b14737e27021032", "4eec3b13d157dae48b14ed412169e692", "aa45079b714e3ff498549e533c5954a1",
    };
    static readonly string[] ElixirNames = { "Antrak Silk", "Heliotrophos", "Quail", "Shivversplint", "Skorflense", "Xylocil" };
    static List<CardDef> _pool;

    static int Exec { get { return RuleCore.StructuredEnchantBuffExecutionsForTest; } }
    static int Rows { get { return RuleCore.StructuredEnchantBuffRowsForTest; } }
    static int Targets { get { return RuleCore.StructuredEnchantBuffTargetsForTest; } }
    static int Attached { get { return RuleCore.StructuredEnchantBuffAttachedForTest; } }
    static int Refused { get { return RuleCore.StructuredEnchantBuffRefusedForTest; } }
    static int TmplMissing { get { return RuleCore.StructuredEnchantBuffTemplateMissingForTest; } }
    static int Drift { get { return RuleCore.StructuredEnchantBuffDriftRejectsForTest; } }
    static string Cnt() { return "exec=" + Exec + " rows=" + Rows + " targets=" + Targets + " attached=" + Attached + " refused=" + Refused + " tmplMissing=" + TmplMissing + " drift=" + Drift; }
    static bool AllZero() { return Exec == 0 && Rows == 0 && Targets == 0 && Attached == 0 && Refused == 0 && TmplMissing == 0 && Drift == 0; }
    static bool CountersAre(int exec, int rows, int targets, int attached) { return Exec == exec && Rows == rows && Targets == targets && Attached == attached && Refused == 0 && TmplMissing == 0 && Drift == 0; }
    static void ResetMine() { RuleCore.ResetStructuredEnchantBuffForTest(); }
    static string Tok(string id) { return id == ASH72 ? TokASH72 : id == EC38 ? TokEC38 : id == EC51 ? TokEC51 : id == GOF106 ? TokGOF106 : id == SOR57 ? TokSOR57 : id == SW46 ? TokSW46 : TokUM113; }

    static CardDef Get(string id)
    {
        if (_pool == null || id == null) return null;
        for (int i = 0; i < _pool.Count; i++) if (_pool[i] != null && _pool[i].Id == id) return _pool[i];
        return null;
    }
    static CardDef Pad(int p, int i) { return new CardDef("B563_PAD_" + p + "_" + i, "Pad" + p + "_" + i, "unit", "", "common", "Test", 1, 2, 10, 1); }
    static CardDef Hero(string id) { return new CardDef(id, id, "hero", "", null, "Test", 0, 0, 30, 0, null, subtype: "Warlord"); }

    static BattleContext Ready(int seed, int energy = 20)
    {
        var ctx = RuleCore.NewBattle(new List<CardDef> { Hero("B563_HERO0") }, new List<CardDef> { Hero("B563_HERO1") }, seed: seed, shuffle: false, cardPool: _pool);
        RuleCore.PumpActionQueues(ctx);
        for (int p = 0; p < 2; p++)
        {
            ctx.Players[p].Hand.Clear(); ctx.Players[p].Deck.Clear(); ctx.Players[p].Discard.Clear();
            ctx.Players[p].Energy = energy; ctx.Players[p].MaxEnergy = energy;
            for (int i = 0; i < 8; i++) ctx.Players[p].Deck.Add(ctx.NewInstance(Pad(p, i)));
            ctx.Players[p].Faith = 0; ctx.Players[p].SpiritStones = 0; ctx.Players[p].QuestPoints = 0; ctx.Players[p].QuestMilestone = 0;
        }
        ctx.Active = 0;
        RuleCore.BeginTurn(ctx);
        RuleCore.PumpActionQueues(ctx);
        for (int p = 0; p < 2; p++) { ctx.Players[p].Hand.Clear(); ctx.Players[p].Discard.Clear(); ctx.Players[p].Energy = energy; ctx.Players[p].MaxEnergy = energy; ctx.Players[p].Deck.Clear(); }
        ctx.Active = 0;
        ctx.Players[0].Warlord.MaxHealthBase = 30; ctx.Players[0].Warlord.Health = 30;
        ctx.Players[1].Warlord.MaxHealthBase = 30; ctx.Players[1].Warlord.Health = 30;
        return ctx;
    }
    static UnitState PlacePad(BattleContext ctx, int side, int slot, string tag, int hp = 10)
    {
        if (ctx == null || slot == BoardSpec.WarlordSlot || ctx.Players[side].Board[slot] != null) return null;
        var u = new UnitState(ctx.NewInstance(Pad(900 + side * 50 + slot, tag.Length)), false) { Exhausted = false };
        u.MaxHealthBase = hp; u.Health = hp;
        u.DeployedTurn = ctx.Turn; u.PlayOrder = ctx.TakePlayOrder(); u.SetOwnerSeat(side); ctx.Players[side].Board[slot] = u;
        return u;
    }
    static UnitState PlaceReal(BattleContext ctx, int side, int slot, string id)
    {
        if (ctx == null || slot == BoardSpec.WarlordSlot || ctx.Players[side].Board[slot] != null) return null;
        var card = Get(id); if (card == null) return null;
        var u = new UnitState(ctx.NewInstance(card), false) { Exhausted = false };
        u.DeployedTurn = ctx.Turn; u.PlayOrder = ctx.TakePlayOrder(); u.SetOwnerSeat(side); ctx.Players[side].Board[slot] = u;
        return u;
    }
    static int Play(BattleContext ctx, string id, UnitState chosen, out int energyBefore, out int energyAfter)
    {
        var ps = ctx.Players[0]; var inst = ctx.NewInstance(Get(id)); ps.Hand.Add(inst);
        energyBefore = ps.Energy;
        int code = RuleCore.PlayCard(ctx, 0, ps.Hand.Count - 1, -1, chosen);
        RuleCore.PumpActionQueues(ctx);
        energyAfter = ps.Energy;
        return code;
    }
    static int EnchCount(UnitState u, string token)
    {
        if (u == null || u.Instance == null || u.Instance.ActiveEnchantments == null) return 0;
        int n = 0; var list = u.Instance.ActiveEnchantments;
        for (int i = 0; i < list.Count; i++) { var e = list[i]; if (e != null && e.Card != null && e.Card.Id == token) n++; }
        return n;
    }
    static ActiveCardEffect EffectOf(UnitState u, string token)
    {
        if (u == null || u.Instance == null || u.Instance.ActiveEffects == null) return null;
        var list = u.Instance.ActiveEffects;
        for (int i = 0; i < list.Count; i++) { var e = list[i]; if (e != null && e.EnchantmentCard != null && e.EnchantmentCard.Id == token) return e; }
        return null;
    }
    static int EffectsOnBoard(BattleContext ctx, string token)
    {
        int n = 0;
        for (int p = 0; p < 2; p++)
        {
            var ps = ctx.Players[p];
            var b = ps.Board;
            for (int s = 0; s < b.Length; s++) if (b[s] != null && EffectOf(b[s], token) != null) n++;
        }
        return n;
    }
    static int EvCount(BattleContext ctx, string sub)
    {
        int n = 0;
        for (int i = 0; i < ctx.Events.Count; i++) { var s = ctx.Events[i]; if (!string.IsNullOrEmpty(s) && s.IndexOf(sub, StringComparison.Ordinal) >= 0) n++; }
        return n;
    }
    static string Tail(BattleContext ctx, int from, int max)
    {
        var sb = new System.Text.StringBuilder(); int n = 0;
        for (int i = from; i < ctx.Events.Count && n < max; i++)
        {
            string s = (ctx.Events[i] ?? "").Replace("\n", " ");
            if (s.Contains("valueOptions = 0") || s.Contains("`meleeAttackChange`") || s.Contains("`rangeAttackChange`") || s.Contains("`healthChange`") || s.Contains("`armourChange`") || s.Contains("`costChange`")) continue;
            if (s.Length > 170) s = s.Substring(0, 170) + "…";
            if (n > 0) sb.Append(" ¦ "); sb.Append(s); n++;
        }
        return sb.ToString();
    }

    // ── DATA：总闸开 + 逐模板形状闸 ─────────────────────────────────────────────
    static void SectionData(OwnerAssertReporter R)
    {
        ResetMine();
        R.Ok(RuleCore.StructuredEnchantBuffProductionEnabledForTest, "DATA.gate.productionEnabled.onlyProvenShapesClaim", "enabled=" + RuleCore.StructuredEnchantBuffProductionEnabledForTest);
        var cand = RuleCore.StructuredEnchantBuffCandidateSnapshotsForTest();
        var prod = RuleCore.StructuredEnchantBuffSnapshotsForTest();
        var candIds = new List<string>(); if (cand != null) foreach (var s in cand) if (s != null) candIds.Add(s.CardId);
        var prodIds = new List<string>(); if (prod != null) foreach (var s in prod) if (s != null) prodIds.Add(s.CardId);
        R.Ok(candIds.Count == 7, "DATA.candidates.stillSevenSnapshots", "cand=[" + string.Join(",", candIds.ToArray()) + "]");
        R.Ok(string.Join(",", prodIds.ToArray()) == "EC38,EC51,SOR57,UM113", "DATA.productionSnapshots.exactlyFourProven", "prod=[" + string.Join(",", prodIds.ToArray()) + "]");

        R.Ok(RuleCore.StructuredEnchantBuffTemplateDispatchKindForTest(TokEC38) == "slay_heal_excess_mark"
          && RuleCore.StructuredEnchantBuffTemplateDispatchKindForTest(TokEC51) == "turnstart_elixir_to_hand"
          && RuleCore.StructuredEnchantBuffTemplateDispatchKindForTest(TokSOR57) == "rage_followup_damage"
          && RuleCore.StructuredEnchantBuffTemplateDispatchKindForTest(TokUM113) == "death_codex_all_friendly",
            "DATA.templateKind.provenFour", "EC38=" + RuleCore.StructuredEnchantBuffTemplateDispatchKindForTest(TokEC38) + " EC51=" + RuleCore.StructuredEnchantBuffTemplateDispatchKindForTest(TokEC51)
            + " SOR57=" + RuleCore.StructuredEnchantBuffTemplateDispatchKindForTest(TokSOR57) + " UM113=" + RuleCore.StructuredEnchantBuffTemplateDispatchKindForTest(TokUM113));
        R.Ok(RuleCore.StructuredEnchantBuffTemplateDispatchKindForTest(TokGOF106) == "" && RuleCore.StructuredEnchantBuffTemplateDispatchKindForTest(TokSW46) == "" && RuleCore.StructuredEnchantBuffTemplateDispatchKindForTest(TokASH72) == "",
            "DATA.templateKind.unprovenThree.empty", "GOF106='" + RuleCore.StructuredEnchantBuffTemplateDispatchKindForTest(TokGOF106) + "' SW46='" + RuleCore.StructuredEnchantBuffTemplateDispatchKindForTest(TokSW46) + "' ASH72='" + RuleCore.StructuredEnchantBuffTemplateDispatchKindForTest(TokASH72) + "'");
        R.Ok(RuleCore.StructuredEnchantBuffTemplateDispatchKindForTest("00000000000000000000000000000000") == "template missing", "DATA.templateKind.unknownToken.templateMissing");
        foreach (var id in EnabledIds)
        {
            var c = Get(id);
            R.Ok(c != null && RuleCore.StructuredEnchantBuffOwnsCardForTest(c) && RuleCore.StructuredEnchantBuffOwnsTacticBodyForTest(c, null) && RuleCore.StructuredEnchantBuffWhyForTest(c) == "owned",
                "DATA." + id + ".productionOwnedBodyYields", "card=" + (c != null) + " owns=" + (c != null && RuleCore.StructuredEnchantBuffOwnsCardForTest(c)) + " body=" + (c != null && RuleCore.StructuredEnchantBuffOwnsTacticBodyForTest(c, null)) + " why=" + (c != null ? RuleCore.StructuredEnchantBuffWhyForTest(c) : "null"));
        }
        foreach (var id in UnprovenIds)
        {
            var c = Get(id); string why = c != null ? RuleCore.StructuredEnchantBuffWhyForTest(c) : "null";
            R.Ok(c != null && !RuleCore.StructuredEnchantBuffOwnsCardForTest(c) && !RuleCore.StructuredEnchantBuffOwnsTacticBodyForTest(c, null) && why.IndexOf("production gate: template downstream dispatch unproven", StringComparison.Ordinal) == 0,
                "DATA." + id + ".notOwned.templateDownstreamUnproven", "why=" + why);
        }
        R.Ok(AllZero(), "DATA.countersZeroAfterReadOnlyGates", Cnt());
    }

    // ── POS SOR57：Hallowed Martyrs ───────────────────────────────────────────
    static void SectionSor57(OwnerAssertReporter R)
    {
        ResetMine();
        var ctx = Ready(563201); var hero = ctx.Players[0].Warlord; var ehero = ctx.Players[1].Warlord;
        var e0 = PlacePad(ctx, 1, 0, "Enemy0", 5); var e1 = PlacePad(ctx, 1, 1, "Enemy1", 5); var e2 = PlacePad(ctx, 1, 2, "Enemy2", 5);
        int eb, ea; int code = Play(ctx, SOR57, null, out eb, out ea);
        R.Ok(code == RuleCodes.OK && eb == 20 && ea == 15 && CountersAre(1, 1, 1, 1), "POS.SOR57.realPlay.attachesViaEnchantBuffOwner", "code=" + code + " energy " + eb + "->" + ea + " " + Cnt());
        var eff = EffectOf(hero, TokSOR57);
        R.Ok(eff != null && eff.BuffType == 12 && !eff.Used && EnchCount(hero, TokSOR57) == 1 && EffectsOnBoard(ctx, TokSOR57) == 1, "POS.SOR57.effect.onOwnWarlordOnly.bt12.unused.one", "heroFx=" + (eff != null ? ("bt" + eff.BuffType + " used=" + eff.Used) : "null") + " heroEnch=" + EnchCount(hero, TokSOR57) + " board=" + EffectsOnBoard(ctx, TokSOR57));
        R.Ok(!hero.Has("penitence"), "POS.SOR57.legacyEmbeddedKeywordNotGranted.newPathOnly", "heroKw=" + string.Join(",", new List<string>(hero.Keywords.Keys).ToArray()));

        int rng0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count;
        int dealt = RuleCore.HurtWithSourceForTest(ctx, hero, 1, "B563_natural_damage"); RuleCore.PumpActionQueues(ctx);
        int d0 = 5 - e0.Health, d1 = 5 - e1.Health, d2 = 5 - e2.Health;
        int damaged = (d0 > 0 ? 1 : 0) + (d1 > 0 ? 1 : 0) + (d2 > 0 ? 1 : 0);
        R.Ok(dealt == 1 && hero.Health == 29 && hero.IsAlive, "POS.SOR57.naturalHurtWarlord1.triggerCarrierStillAlive", "dealt=" + dealt + " heroHp=" + hero.Health);
        R.Ok(damaged == 2 && d0 + d1 + d2 == 2 && d0 <= 1 && d1 <= 1 && d2 <= 1, "POS.SOR57.penitence.rage130.followUp410.deals1ToExactlyTwoRandomEnemyTroops", "enemyHp=" + e0.Health + "/" + e1.Health + "/" + e2.Health + " dmg=" + d0 + "/" + d1 + "/" + d2);
        R.Ok(ehero.Health == 30 && ctx.Players[0].Faith == 0 && ctx.Players[0].SpiritStones == 0 && ctx.Players[0].QuestPoints == 0 && ctx.Players[0].Energy == 15 && ctx.Players[0].MaxEnergy == 20,
            "POS.SOR57.dormantManaFaithNotApplied.enemyWarlordUntouched", "enemyHeroHp=" + ehero.Health + " faith=" + ctx.Players[0].Faith + " spirit=" + ctx.Players[0].SpiritStones + " quest=" + ctx.Players[0].QuestPoints + " energy=" + ctx.Players[0].Energy + "/" + ctx.Players[0].MaxEnergy);
        R.Ok(ctx.RandomNumbersIndex - rng0 == 2, "POS.SOR57.rngExactlyTwoDrawsForTwoDistinctTargets", "rngΔ=" + (ctx.RandomNumbersIndex - rng0));
        R.Ok(CountersAre(1, 1, 1, 1) && EvCount(ctx, "Hallowed Martyrs·trigger#410") >= 1 && EvCount(ctx, "chosenAbility 10`（doDamage）⇒ 对 2/2") >= 1,
            "POS.SOR57.dispatchLog.templateTrigger410.2of2.ownerAttachStillOnce", Cnt() + " ev410=" + EvCount(ctx, "Hallowed Martyrs·trigger#410") + " tail=" + Tail(ctx, ev0, 4));
    }

    // ── POS EC38：Pledge to the Dark Prince ───────────────────────────────────
    static void SectionEc38(OwnerAssertReporter R)
    {
        ResetMine();
        var ctx = Ready(563202); var hero = ctx.Players[0].Warlord; var ehero = ctx.Players[1].Warlord;
        var a = PlacePad(ctx, 0, 0, "OwnA", 10); a.Health = 3; var b = PlacePad(ctx, 0, 1, "OwnB", 10);
        int eb, ea; int code = Play(ctx, EC38, a, out eb, out ea);
        R.Ok(code == RuleCodes.OK && eb == 20 && ea == 17 && CountersAre(1, 1, 1, 1), "POS.EC38.realPlay.targeted.attachesViaOwner", "code=" + code + " energy " + eb + "->" + ea + " " + Cnt());
        var eff = EffectOf(a, TokEC38);
        R.Ok(eff != null && eff.BuffType == 12 && !eff.Used && EnchCount(a, TokEC38) == 1 && EffectsOnBoard(ctx, TokEC38) == 1 && EffectOf(hero, TokEC38) == null && EffectOf(b, TokEC38) == null,
            "POS.EC38.effect.onChosenFriendlyTroopOnly.bt12.unused.one", "aFx=" + (eff != null ? ("bt" + eff.BuffType + " used=" + eff.Used) : "null") + " board=" + EffectsOnBoard(ctx, TokEC38));
        R.Ok(!a.Has("slay"), "POS.EC38.legacyEmbeddedKeywordNotGranted.newPathOnly", "aKw=" + string.Join(",", new List<string>(a.Keywords.Keys).ToArray()));
        int atk0 = a.Attack, rngAtk0 = a.RangedAttack; int rng0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count;
        bool ret = RuleCore.FireTriggerAtForTest(ctx, a, KeywordTable.Slay, 0, 0); RuleCore.PumpActionQueues(ctx);
        R.Ok(ret && a.Health == 5 && a.Health - 3 == 2, "POS.EC38.slay120.healsExactly2Once.notLegacyDouble", "ret=" + ret + " hp 3->" + a.Health);
        R.Ok(a.Attack == atk0 + 2 && a.RangedAttack == rngAtk0 + 2 && a.KwValue(KeywordTable.DarkPact) == 1 && a.Has("markofchaos"),
            "POS.EC38.slay120.grantsExactlyOneDarkPactOfExcess(+2melee,+2ranged)", "atk " + atk0 + "->" + a.Attack + " rng " + rngAtk0 + "->" + a.RangedAttack + " darkpact=" + a.KwValue(KeywordTable.DarkPact) + " mark=" + a.Has("markofchaos"));
        R.Ok(a.MaxHealth == 10 && b.Health == 10 && b.Attack == 2 && hero.Health == 30 && hero.Attack == 0 && ehero.Health == 30,
            "POS.EC38.onlyCarrierAffected.othersUntouched", "aMaxHp=" + a.MaxHealth + " bHp=" + b.Health + " bAtk=" + b.Attack + " heroHp=" + hero.Health + " heroAtk=" + hero.Attack + " enemyHeroHp=" + ehero.Health);
        R.Ok(ctx.RandomNumbersIndex == rng0 && CountersAre(1, 1, 1, 1) && EvCount(ctx, "Pledge to the Dark Prince·trigger#120") >= 1 && EvCount(ctx, "chosenAbility 20`（doHeal）⇒ 1/1") == 1 && EvCount(ctx, "获得「纵欲」黑暗契约") == 1,
            "POS.EC38.zeroRng.singleHealRow.singleMark.pactOnce.dispatchViaB115", "rngΔ=" + (ctx.RandomNumbersIndex - rng0) + " healLogs=" + EvCount(ctx, "chosenAbility 20`（doHeal）⇒ 1/1") + " pactLogs=" + EvCount(ctx, "获得「纵欲」黑暗契约") + " " + Cnt() + " tail=" + Tail(ctx, ev0, 5));
    }

    // ── POS UM113：Duty's End ─────────────────────────────────────────────────
    static void SectionUm113(OwnerAssertReporter R)
    {
        ResetMine();
        var ctx = Ready(563203); var hero = ctx.Players[0].Warlord; var ehero = ctx.Players[1].Warlord;
        var a = PlacePad(ctx, 0, 0, "OwnA", 3);
        var um3 = PlaceReal(ctx, 0, 1, "UM3"); var um24 = PlaceReal(ctx, 0, 2, "UM24");
        R.Ok(um3 != null && um24 != null && um3.Attack == 1 && um3.RangedAttack == 2 && um3.MaxHealth == 2 && um24.Attack == 6, "POS.UM113.fixture.realCodexTroops", "UM3=" + (um3 != null ? (um3.Attack + "/" + um3.RangedAttack + " hp" + um3.Health + "/" + um3.MaxHealth) : "null") + " UM24=" + (um24 != null ? (um24.Attack + "/" + um24.RangedAttack) : "null"));
        if (um3 == null || um24 == null) return;
        int um3Atk0 = um3.Attack, um3Rng0 = um3.RangedAttack, um3Max0 = um3.MaxHealth, um3Hp0 = um3.Health; int um24Atk0 = um24.Attack, um24Rng0 = um24.RangedAttack;
        int eb, ea; int code = Play(ctx, UM113, a, out eb, out ea);
        R.Ok(code == RuleCodes.OK && eb == 20 && ea == 18 && CountersAre(1, 1, 1, 1), "POS.UM113.realPlay.targeted.attachesViaOwner", "code=" + code + " energy " + eb + "->" + ea + " " + Cnt());
        var eff = EffectOf(a, TokUM113);
        R.Ok(eff != null && eff.BuffType == 12 && !eff.Used && EnchCount(a, TokUM113) == 1 && EffectsOnBoard(ctx, TokUM113) == 1 && EffectOf(hero, TokUM113) == null && EffectOf(um3, TokUM113) == null && EffectOf(um24, TokUM113) == null,
            "POS.UM113.effect.onChosenFriendlyTroopOnly.bt12.unused.one", "aFx=" + (eff != null ? ("bt" + eff.BuffType + " used=" + eff.Used) : "null") + " board=" + EffectsOnBoard(ctx, TokUM113));
        R.Ok(!a.Has("backlash"), "POS.UM113.legacyEmbeddedKeywordNotGranted.newPathOnly", "aKw=" + string.Join(",", new List<string>(a.Keywords.Keys).ToArray()));
        int ev0 = ctx.Events.Count;
        int dealt = RuleCore.HurtWithSourceForTest(ctx, a, 99, "B563_kill", killer: 0); RuleCore.PumpActionQueues(ctx);
        R.Ok(dealt == 99 && !a.IsAlive && a.Health <= 0, "POS.UM113.carrierDiesByRealDamagePath", "dealt=" + dealt + " hp=" + a.Health + " alive=" + a.IsAlive);
        R.Ok(ehero.Health == 27, "POS.UM113.deathCodex.allFriendlyCodexOnce.UM24dealsExactly3Once(30->27)", "enemyHeroHp=" + ehero.Health + " triggerLogs=" + EvCount(ctx, "Lieutenant Calsius 触发 CODEX"));
        R.Ok(um3.Attack == um3Atk0 + 1 && um3.RangedAttack == um3Rng0 + 1 && um3.MaxHealth == um3Max0 + 1 && um3.Health == um3Hp0 + 1,
            "POS.UM113.deathCodex.UM3FirstbornGainsExactly+1/+1/+1Once", "UM3 atk " + um3Atk0 + "->" + um3.Attack + " rng " + um3Rng0 + "->" + um3.RangedAttack + " hp " + um3Hp0 + "/" + um3Max0 + "->" + um3.Health + "/" + um3.MaxHealth);
        R.Ok(um24.Attack == um24Atk0 && um24.RangedAttack == um24Rng0 && EvCount(ctx, "Firstborn 触发 CODEX") == 1 && EvCount(ctx, "Lieutenant Calsius 触发 CODEX") == 1 && EvCount(ctx, "Duty's End·trigger#80") >= 1,
            "POS.UM113.eachFriendlyCodexAbilityFiresExactlyOnce.dispatchViaB115ca410", "firstbornLogs=" + EvCount(ctx, "Firstborn 触发 CODEX") + " calsiusLogs=" + EvCount(ctx, "Lieutenant Calsius 触发 CODEX") + " trig80Logs=" + EvCount(ctx, "Duty's End·trigger#80"));
        R.Ok(CountersAre(1, 1, 1, 1) && EvCount(ctx, "chosenAbility 410`（triggerCodex）⇒ 给 3/3") >= 1, "POS.UM113.ownerAttachOnce.templateRegistersAllThreeFriendlyCarriers(hero+2troops)", Cnt() + " reg3=" + EvCount(ctx, "chosenAbility 410`（triggerCodex）⇒ 给 3/3") + " tail=" + Tail(ctx, ev0, 6));
    }

    // ── POS EC51：Coterie of the Conceited ────────────────────────────────────
    static void SectionEc51(OwnerAssertReporter R)
    {
        ResetMine();
        var ctx = Ready(563204); var hero = ctx.Players[0].Warlord;
        int eb, ea; int code = Play(ctx, EC51, null, out eb, out ea);
        R.Ok(code == RuleCodes.OK && eb == 20 && ea == 16 && CountersAre(1, 1, 1, 1), "POS.EC51.realPlay.attachesViaOwner", "code=" + code + " energy " + eb + "->" + ea + " " + Cnt());
        var eff = EffectOf(hero, TokEC51);
        R.Ok(eff != null && eff.BuffType == 12 && !eff.Used && EnchCount(hero, TokEC51) == 1 && EffectsOnBoard(ctx, TokEC51) == 1, "POS.EC51.effect.onOwnWarlord.bt12.unused.one", "fx=" + (eff != null ? ("bt" + eff.BuffType + " used=" + eff.Used) : "null") + " board=" + EffectsOnBoard(ctx, TokEC51));
        R.Ok(ctx.Players[0].Hand.Count == 0 && ctx.PersistentEffects.Count == 0, "POS.EC51.afterPlay.noLegacyPersistent.noCardYet", "hand=" + ctx.Players[0].Hand.Count + " persistent=" + ctx.PersistentEffects.Count);

        int p0h = ctx.Players[0].Hand.Count;
        int ec1 = RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx);
        bool afterEnd0 = ctx.Active == 1 && ctx.Players[0].Hand.Count == p0h;
        RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx);
        bool oppStart = ctx.Active == 1 && ctx.Turn == 2 && ctx.Players[0].Hand.Count == p0h;
        RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx);
        bool ownTurnBack = ctx.Active == 0 && ctx.Players[0].Hand.Count == p0h;
        int rngBefore = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count;
        RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx);
        R.Ok(ec1 == RuleCodes.OK && afterEnd0 && oppStart && ownTurnBack && ctx.Active == 0 && ctx.Turn == 3, "POS.EC51.turnCycle.reachesOwnNextTurnStart(active0,turn3).noCardBefore", "endRc=" + ec1 + " active=" + ctx.Active + " turn=" + ctx.Turn + " hand=" + ctx.Players[0].Hand.Count);
        var hand = ctx.Players[0].Hand;
        CardDef made = hand.Count == 1 && hand[0] != null ? hand[0].Card : null;
        string madeName = made != null ? made.Name : "null"; string madeId = made != null ? made.Id : "null";
        bool isElixir = false; for (int i = 0; i < ElixirIds.Length; i++) if (ElixirIds[i] == madeId) isElixir = true;
        R.Ok(hand.Count == 1 && made != null && isElixir && Array.IndexOf(ElixirNames, madeName) >= 0, "POS.EC51.ownTurnStart.turnStartPlayerPass.B115ca100.createsExactlyOneRandomCombatElixirInHand", "handN=" + hand.Count + " card=" + madeName + "/" + madeId + " rngΔ=" + (ctx.RandomNumbersIndex - rngBefore));
        R.Ok(EvCount(ctx, "Coterie of the Conceited·trigger#31") >= 1 && EvCount(ctx, "chosenAbility 100`（createCardInHand）⇒ 造出 1 张进己方手牌") >= 1 && ctx.RandomNumbersIndex - rngBefore == 1 && CountersAre(1, 1, 1, 1),
            "POS.EC51.naturalTurnStartDispatchLog.once.oneRandomDraw.ownerAttachStillOnce", "trig31Logs=" + EvCount(ctx, "Coterie of the Conceited·trigger#31") + " createLogs=" + EvCount(ctx, "造出 1 张进己方手牌") + " rngΔ=" + (ctx.RandomNumbersIndex - rngBefore) + " " + Cnt() + " tail=" + Tail(ctx, ev0, 5));
    }

    // ── NEG：未证模板仍整卡 NotMine，旧路逐字保留 ──────────────────────────────
    static void SectionNegGoF106(OwnerAssertReporter R)
    {
        ResetMine();
        var ctx = Ready(563205); var hero = ctx.Players[0].Warlord;
        int eb, ea; int code = Play(ctx, GOF106, null, out eb, out ea);
        R.Ok(code == RuleCodes.OK && eb == 20 && ea == 17 && AllZero() && EnchCount(hero, TokGOF106) == 0 && hero.Has(KeywordTable.Mob),
            "NEG.GOF106.realPlay.notMinedByOwner.legacyEmbeddedMobGranted.noRealEnchant", "code=" + code + " energy " + eb + "->" + ea + " " + Cnt() + " ench=" + EnchCount(hero, TokGOF106) + " kwMob=" + hero.Has(KeywordTable.Mob));
        int atk0 = hero.Attack;
        int ev = ctx.Events.Count;
        bool ret = RuleCore.FireTriggerAtForTest(ctx, hero, KeywordTable.Mob, 0, BoardSpec.WarlordSlot); RuleCore.PumpActionQueues(ctx);
        R.Ok(ret && atk0 == 0 && hero.Attack == 1, "NEG.GOF106.legacyMobTrigger.stillGives+1Attack", "ret=" + ret + " atk " + atk0 + "->" + hero.Attack + " tail=" + Tail(ctx, ev, 3));
        RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx); RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx);
        RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx); RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx);
        R.Ok(ctx.Active == 0 && ctx.Turn == 3 && hero.Attack == atk0 && AllZero(), "NEG.GOF106.legacyTimedBuff.expiresAtOwnNextTurnStart.oldBehaviorPreserved", "active=" + ctx.Active + " turn=" + ctx.Turn + " atk=" + hero.Attack + " " + Cnt());
    }
    static void SectionNegSw46(OwnerAssertReporter R)
    {
        ResetMine();
        var ctx = Ready(563206); var hero = ctx.Players[0].Warlord;
        int eb, ea; int code = Play(ctx, SW46, null, out eb, out ea);
        bool persistentWhen = ctx.PersistentEffects != null && ctx.PersistentEffects.Exists(delegate(PersistentEffect pe) { return pe != null && pe.Trigger == "when"; });
        R.Ok(code == RuleCodes.OK && eb == 20 && ea == 16 && AllZero() && EnchCount(hero, TokSW46) == 0 && persistentWhen,
            "NEG.SW46.realPlay.notMinedByOwner.legacyPersistentWhenRegistered.oldBehaviorPreserved", "code=" + code + " energy " + eb + "->" + ea + " " + Cnt() + " ench=" + EnchCount(hero, TokSW46) + " persistentWhen=" + persistentWhen);
    }
    static void SectionNegAsh72(OwnerAssertReporter R)
    {
        ResetMine();
        var ctx = Ready(563207); var hero = ctx.Players[0].Warlord;
        var a = PlacePad(ctx, 0, 0, "OwnA", 3);
        int eb, ea; int code = Play(ctx, ASH72, a, out eb, out ea);
        var fops = a.FxOps("backlash");
        R.Ok(code == RuleCodes.OK && eb == 20 && ea == 18 && AllZero() && a.Has("backlash") && fops != null && fops.Count > 0 && EnchCount(a, TokASH72) == 1,
            "NEG.ASH72.realPlay.notMinedByOwner.legacyBacklashKeywordFxOpsAndLegacyAttachStillWork", "code=" + code + " energy " + eb + "->" + ea + " " + Cnt() + " backlash=" + a.Has("backlash") + " fxOps=" + (fops != null ? fops.Count : -1) + " legacyEnch=" + EnchCount(a, TokASH72));
        int ev = ctx.Events.Count;
        int dealt = RuleCore.HurtWithSourceForTest(ctx, a, 99, "B563_kill", killer: 0); RuleCore.PumpActionQueues(ctx);
        bool inHand = ctx.Players[0].Hand.Exists(delegate(CardInstance x) { return x != null && ReferenceEquals(x, a.Instance); });
        R.Ok(dealt == 99 && !a.IsAlive && inHand && ctx.Players[0].Hand.Count == 1 && AllZero(), "NEG.ASH72.legacyNaturalDeath.stillReturnsToHand.oldBehaviorPreserved", "dealt=" + dealt + " alive=" + a.IsAlive + " inHand=" + inHand + " handN=" + ctx.Players[0].Hand.Count + " " + Cnt() + " tail=" + Tail(ctx, ev, 3));
    }

    public static void Run()
    {
        var R = new OwnerAssertReporter(Tag);
        try
        {
            _pool = CardDatabase.Load();
            CardAbilitiesTruth.WarmUp();
            if (_pool == null || _pool.Count == 0) { R.Ok(false, "host.pool.missing", "pool=" + (_pool == null ? -1 : _pool.Count)); R.Finish(); return; }
            if (!CardAbilitiesTruth.IsLoaded) { R.Ok(false, "host.truth.missing"); R.Finish(); return; }
            ResetMine();
            R.Section("DATA", delegate { SectionData(R); });
            R.Section("POS_SOR57", delegate { SectionSor57(R); });
            R.Section("POS_EC38", delegate { SectionEc38(R); });
            R.Section("POS_UM113", delegate { SectionUm113(R); });
            R.Section("POS_EC51", delegate { SectionEc51(R); });
            R.Section("NEG_UNPROVEN", delegate { SectionNegGoF106(R); ResetMine(); SectionNegSw46(R); ResetMine(); SectionNegAsh72(R); });
        }
        catch (Exception e)
        {
            R.Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
        }
        finally
        {
            ResetMine();
            R.Finish();
        }
    }
}
