// B485_Unstable81_Assert.cs — 会话485 · B485UNSTABLE81「兽人 Goff · Unstable(81) 18 行表驱动家族 owner」Editor/ownerprobe 行为断言
//
// 口径：只测产品真实路径（CardDatabase.Load 真卡池 + RuleCore.NewBattle/HurtWithSourceForTest/DeclareAttack/PumpActionQueues 真死亡链）+ 本 owner 自有只读计数/诊断 + ctx.RandomNumbers 受控表。
//   · DATA：18 白名单/真值双名/整卡快照/真卡逐张认领/运行期投影直读/非白名单不认领不记漂移。
//   · POS ：真 GOF66 自爆一次；五类目标（友/敌督军、友/敌普通部队、残骸）皆可被选中；伤害 1/2/3 边界 + 20 自然种子；RNG 次序（先选靶后伤害）/N>1、N=1、N=0 次数；18 张真卡逐张死亡均只认领一次+一次伤害。
//   · NEG ：合成非白名单带 Unstable 走旧路恰一次；白名单 id 运行期卡面漂移回落旧路；将死/死者不入池、仅掉血健在者仍合格；GOF3 Backlash 兄弟行仍先于 Unstable。
//   · EDGE：满场 18 格 17 候选只命中 1 个；残骸可受伤；仅两督军 N=2 可炸己方督军；A 炸死 B→B 再爆各一次；EffectChain=8 抑制 / 7 照常且 ++/-- 复位；同 ctx 多 GOF 各爆一次；空池仍认领。
//   · DRIFT：OwnerDriftMatrix 对 GOF66/GOF95(含兄弟行)/GOF3(含 Backlash) 真值逐叶突变全拒 + 手工结构/双名/兄弟行漂移真死亡回落；运行期投影逐字段反射突变不认领+零计数+旧路照常接手。
//   · REGRESS：复刻 W58 D5 场景（真 GOF3 + DeclareAttack）：Backlash 日志先于「不稳定：」，且「不稳定：」由本 owner 真实日志发出。
// ⚠️ 离屏 ownerprobe 绿只是内环自测；Unity Editor L1 / Player 由主对话权威复跑。不改任何既有断言/产品 truth/台账。
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using RuleEngine;
using UnityEngine;

public static class B485_Unstable81_Assert
{
    const string Tag = "B485UNSTABLE81";
    const string Gof66 = "GOF66";
    const int SeedBase = 48500;
    const string CanonAb = "abilityContext=40;trigger=81";
    const string CanonLg = "buff=buffType=3;trait=40;chosenAbility=10;damage=damageType=5;maxDamage=3;minDamage=1;valueOptions=90;targetCriteria=conditionsFilter=220;enemyUnits=1;excludeCondition=1;friendlyUnits=1;includeHero=1;includeMinions=1;includeRemnants=1;maxTargets=1;targetsAffected=10";

    static readonly string[] ExpectedIds = { "GOF95", "GOF90", "GOF96", "GOF92", "GOF3", "GOF66", "GOF24", "GOF58", "GOF22", "GOF56", "GOF25", "GOF10", "GOF63", "GOF17", "GOF70", "GOF61", "GOF26", "GOF69" };
    static readonly string[] ExpectedTruthNames = { "Kill Rig", "Wurrboy", "Snakebite Battlewagon", "Weirdboy", "Bomb Squig", "Rokkit Boy", "Battlewagon", "Boomdakka Snazzwagon", "Deff Dread", "Deffkopta", "Gorkanaut", "Grot Tank", "Gunwagon", "Killa Kan", "Krumpaklaw", "Rukkatrukk Squigbuggy", "Stompa", "Mega Blasta Deffkopta" };
    static readonly string[] ExpectedRuntimeNames = { "Kill Rig", "Wurrboy", "Snakebite Battlewagon", "Weirdboy", "Bomb Squig", "Rokkit Boy", "Battlewagon", "Boomdakka Snazzwagon", "Deff Dread", "Deffkopta", "Gorkanaut", "Grot Tank", "Gunwagon", "Killa Kan", "Krumpaklaw", "Rukkatrukk Squigbuggy", "Stompa", "Mega-Blasta Deffkopta" };
    static readonly int[] ExpectedCosts = { 8, 5, 9, 6, 2, 4, 8, 5, 7, 4, 9, 3, 8, 5, 8, 6, 10, 7 };
    static readonly int[] ExpectedAI = { 0, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 1, 0, 0 };
    static readonly int[] ExpectedAbilityCount = { 2, 2, 2, 2, 2, 1, 2, 1, 2, 2, 1, 1, 1, 2, 2, 2, 2, 2 };
    static readonly int[] ExpectedTruthRows = { 3, 3, 2, 2, 2, 1, 2, 1, 2, 2, 1, 1, 1, 2, 2, 2, 2, 2 };
    const string HiddenUnstableTraitCardId = "c40a06616a2968240b1f765d0f919b69";

    // ── 自有计数读数 ──
    static int Exec { get { return RuleCore.StructuredUnstable81ExecutionsForTest; } }
    static int Declined { get { return RuleCore.StructuredUnstable81DeclinedForTest; } }
    static int EmptyPool { get { return RuleCore.StructuredUnstable81EmptyPoolForTest; } }
    static int PickRolls { get { return RuleCore.StructuredUnstable81TargetPickRollsForTest; } }
    static int DamageRolls { get { return RuleCore.StructuredUnstable81DamageRollsForTest; } }
    static int DamageEvents { get { return RuleCore.StructuredUnstable81DamageEventsForTest; } }
    static int TotalDealt { get { return RuleCore.StructuredUnstable81TotalDealtForTest; } }
    static int Drift { get { return RuleCore.StructuredUnstable81DriftRejectsForTest; } }
    static int LastPool { get { return RuleCore.StructuredUnstable81LastPoolSizeForTest; } }
    static int LastPickIdx { get { return RuleCore.StructuredUnstable81LastPickedIndexForTest; } }
    static int LastSeat { get { return RuleCore.StructuredUnstable81LastTargetSeatForTest; } }
    static int LastSlot { get { return RuleCore.StructuredUnstable81LastTargetSlotForTest; } }
    static string LastName { get { return RuleCore.StructuredUnstable81LastTargetNameForTest; } }
    static int LastRolled { get { return RuleCore.StructuredUnstable81LastDamageRolledForTest; } }
    static int LastDealt { get { return RuleCore.StructuredUnstable81LastDealtForTest; } }
    static int LastHpBefore { get { return RuleCore.StructuredUnstable81LastTargetHealthBeforeForTest; } }
    static int LastHpAfter { get { return RuleCore.StructuredUnstable81LastTargetHealthAfterForTest; } }
    static string Counters() { return "exec=" + Exec + " declined=" + Declined + " empty=" + EmptyPool + " pickRolls=" + PickRolls + " dmgRolls=" + DamageRolls + " dmgEvents=" + DamageEvents + " totalDealt=" + TotalDealt + " drift=" + Drift; }
    static string Last() { return "pool=" + LastPool + " pickIdx=" + LastPickIdx + " tgt=" + LastSeat + "/" + LastSlot + ":" + (LastName ?? "null") + " rolled=" + LastRolled + " dealt=" + LastDealt + " hp=" + LastHpBefore + "->" + LastHpAfter; }
    static void ResetMine() { RuleCore.ResetStructuredUnstable81ForTest(); }

    // ── 夹具（同 B485_Gof79_Assert / 既有 B4xx 已实跑口径）──
    static CardDef Get(List<CardDef> pool, string id)
    {
        if (pool == null) return null;
        for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].Id == id) return pool[i];
        return null;
    }
    static CardDef Pad(int p, int i) { return new CardDef("B485_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0); }
    static CardDef Hero(string id) { return new CardDef(id, id, "hero", "", null, "Goff", 0, 0, 30, 0, null, subtype: "Warlord"); }
    static CardDef FakeUnit(string id, int attack, int health, int armour = 0)
    {
        return new CardDef(id, id, "unit", "", "common", "Test", 1, attack, health, 0, null, subtype: "Infantry", armour: armour);
    }
    static BattleContext Ctx(List<CardDef> pool, int seed, CardDef hero0 = null, CardDef hero1 = null)
    {
        var h0 = hero0 ?? Hero("B485_HERO0");
        var h1 = hero1 ?? Hero("B485_HERO1");
        var ctx = RuleCore.NewBattle(new List<CardDef> { h0 }, new List<CardDef> { h1 }, seed: seed, shuffle: false, cardPool: pool);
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
    /// <summary>把一张卡作为已在场单位摆上棋盘（不经 PlayCard ⇒ 不触发部署/Rally）。</summary>
    static UnitState PlaceReady(BattleContext ctx, int p, int slot, CardDef card)
    {
        if (ctx == null || card == null || !BoardSpec.IsValid(slot) || slot == BoardSpec.WarlordSlot || ctx.Players[p].Board[slot] != null) return null;
        var u = new UnitState(ctx.NewInstance(card), false) { Exhausted = false };
        u.DeployedTurn = ctx.Turn; u.PlayOrder = ctx.TakePlayOrder(); u.SetOwnerSeat(p);
        ctx.Players[p].Board[slot] = u;
        return u;
    }
    /// <summary>整表清零后只给本次自爆要用的随机格赋值（按当前游标顺序）。</summary>
    static void ArmRng(BattleContext ctx, params int[] values)
    {
        for (int i = 0; i < ctx.RandomNumbers.Length; i++) ctx.RandomNumbers[i] = 0;
        for (int i = 0; i < values.Length; i++) ctx.RandomNumbers[(ctx.RandomNumbersIndex + i) % ctx.RandomNumbers.Length] = values[i];
    }
    /// <summary>通过公开自检伤害口致死（同一 Hurt→CleanupDeaths→Pump 真链）；返回 Hurt 损伤值。</summary>
    static int Kill(BattleContext ctx, UnitState victim, int amount = 99)
    {
        int d = RuleCore.HurtWithSourceForTest(ctx, victim, amount, "B485_UNSTABLE81_TEST");
        RuleCore.PumpActionQueues(ctx);
        return d;
    }
    /// <summary>按 Name 全等找日志（含子串），找不到返回 -1。</summary>
    static int LogIdx(BattleContext ctx, int from, string needle)
    {
        if (ctx == null || ctx.Events == null) return -1;
        for (int i = Math.Max(0, from); i < ctx.Events.Count; i++)
        {
            string s = ctx.Events[i];
            if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) return i;
        }
        return -1;
    }
    static int CountLogs(BattleContext ctx, int from, string needle)
    {
        int n = 0;
        for (int i = Math.Max(0, from); i < ctx.Events.Count; i++) if (ctx.Events[i] != null && ctx.Events[i].IndexOf(needle, StringComparison.Ordinal) >= 0) n++;
        return n;
    }
    static string LogTail(BattleContext ctx, int from, int max = 6)
    {
        if (ctx == null || ctx.Events == null) return "";
        var sb = new StringBuilder();
        for (int i = Math.Max(0, from); i < ctx.Events.Count && i < from + max; i++) { string s = ctx.Events[i] ?? ""; if (s.Length > 160) s = s.Substring(0, 160); sb.Append(" ‖ ").Append(s); }
        return sb.ToString();
    }
    static bool OnBoard(BattleContext ctx, UnitState u)
    {
        if (ctx == null || u == null) return false;
        for (int p = 0; p < 2; p++) for (int s = 0; s < BoardSpec.Size; s++) if (ReferenceEquals(ctx.Players[p].Board[s], u)) return true;
        return false;
    }
    static bool AnyFast(BattleContext ctx)
    {
        for (int p = 0; p < 2; p++) for (int s = 0; s < BoardSpec.Size; s++) { var t = ctx.Players[p].Board[s]; if (t != null && t.Has("fast")) return true; }
        return false;
    }
    static int WarlordHp(BattleContext ctx, int seat) { var w = ctx.Players[seat].Warlord; return w == null ? -999 : w.Health; }

    // ==================================================================================================
    //  DATA
    // ==================================================================================================
    static void SectionData(OwnerAssertReporter R, List<CardDef> pool)
    {
        var ids = RuleCore.StructuredUnstable81IdsForTest();
        var snaps = RuleCore.StructuredUnstable81SnapshotsForTest();
        R.Ok(RuleCore.StructuredUnstable81CountForTest == 18 && ids != null && ids.Length == 18 && snaps != null && snaps.Length == 18, "DATA.whitelist.count18", "count=" + RuleCore.StructuredUnstable81CountForTest + " ids=" + (ids == null ? -1 : ids.Length));
        if (ids == null || snaps == null || snaps.Length != 18) return;
        int orderBad = 0; var firstBad = "";
        for (int i = 0; i < 18; i++) if (snaps[i].CardId != ExpectedIds[i]) { orderBad++; if (firstBad.Length == 0) firstBad = "i" + i + "=" + snaps[i].CardId; }
        R.Ok(orderBad == 0, "DATA.whitelist.idsExactOrder18", firstBad);

        int ai1 = 0;
        for (int i = 0; i < 18; i++)
        {
            var s = snaps[i];
            bool ok = s.CardId == ExpectedIds[i] && s.TruthName == ExpectedTruthNames[i] && s.RuntimeName == ExpectedRuntimeNames[i] && s.Cost == ExpectedCosts[i]
                && s.CardType == 0 && s.Faction == "Goff" && s.AbilityIndex == ExpectedAI[i] && s.AbilityCount == ExpectedAbilityCount[i] && s.TruthRowCount == ExpectedTruthRows[i];
            if (s.AbilityIndex == 1) ai1++;
            R.Ok(ok, "DATA.snapshot[" + i + "].identity." + s.CardId, s.CardId + " truth=" + s.TruthName + " runtime=" + s.RuntimeName + " cost=" + s.Cost + " type=" + s.CardType + " faction=" + s.Faction + " AI=" + s.AbilityIndex + " abilities=" + s.AbilityCount + " truthRows=" + s.TruthRowCount);
            R.Ok(s.TruthAbilityCanon == CanonAb && s.TruthLogicCanon == CanonLg, "DATA.snapshot[" + i + "].claimedCanon." + s.CardId, "ab=[" + (s.TruthAbilityCanon ?? "null") + "] lg.len=" + (s.TruthLogicCanon == null ? -1 : s.TruthLogicCanon.Length));
        }
        R.Ok(ai1 == 3 && ExpectedAI[4] == 1 && ExpectedAI[14] == 1 && ExpectedAI[15] == 1, "DATA.snapshot.threeCardsAtAbilityIndex1(GOF3/GOF70/GOF61).others0", "ai1=" + ai1);
        R.Ok(snaps[17].TruthName == "Mega Blasta Deffkopta" && snaps[17].RuntimeName == "Mega-Blasta Deffkopta", "DATA.snapshot.GOF69.truthNameNoHyphen.runtimeNameHyphen", snaps[17].TruthName + " / " + snaps[17].RuntimeName);

        // live truth 逐张（显式形状，与 owner 闸互相独立地读一遍）
        int liveBad = 0; var liveDetail = "";
        for (int i = 0; i < 18; i++)
        {
            string id = ExpectedIds[i]; int ai = ExpectedAI[i];
            var tc = CardAbilitiesTruth.Find(id);
            bool ok = tc != null && tc.cardType == 0 && tc.name == ExpectedTruthNames[i] && tc.hasActiveAbility == 0 && tc.hasAlternativeAbility == 0
                && tc.abilities != null && tc.abilities.Length == ExpectedAbilityCount[i];
            int trig81 = 0;
            if (ok)
            {
                for (int a = 0; a < tc.abilities.Length; a++) if (tc.abilities[a] != null && tc.abilities[a].trigger == 81) trig81++;
                var ab = tc.abilities[ai];
                ok = trig81 == 1 && ab != null && ab.trigger == 81 && ab.triggerValue == 0 && ab.priority == 0 && ab.abilityContext == 40 && ab.randomAbilityChoice == 0
                    && ab.actingCardCriteria != null && ab.targetCriteria != null && ab.boardCriteria != null && ab.multiCountCriteria != null
                    && ab.logic != null && ab.logic.Length == 1 && ab.logic[0] != null;
                if (ok)
                {
                    var lg = ab.logic[0];
                    ok = lg.chosenAbility == 10 && lg.playersAffected == 0 && lg.furtherMultiplier == 0 && lg.chanceOfHappening == 0 && lg.checkIfCasterInPlay == 0
                        && lg.damage != null && lg.damage.minDamage == 1 && lg.damage.maxDamage == 3 && lg.damage.damageType == 5 && lg.damage.valueOptions == 90
                        && lg.buff != null && lg.buff.buffType == 3 && lg.buff.trait == 40 && lg.buff.traitValue == 0 && lg.buff.untilEndOfTurn == 0 && lg.buff.doNotStack == 0 && lg.buff.extrinsic == 0
                        && lg.buff.enchantment != null && lg.buff.enchantment.m_PathID == 0
                        && lg.targetCriteria != null && lg.targetCriteria.targetsAffected == 10 && lg.targetCriteria.friendlyUnits == 1 && lg.targetCriteria.enemyUnits == 1
                        && lg.targetCriteria.includeHero == 1 && lg.targetCriteria.includeMinions == 1 && lg.targetCriteria.includeRemnants == 1
                        && lg.targetCriteria.conditionsFilter == 220 && lg.targetCriteria.excludeCondition == 1 && lg.targetCriteria.maxTargets == 1 && lg.targetCriteria.targetSelectMethod == 0;
                }
            }
            R.Ok(ok, "DATA.liveTruth[" + id + "].explicitTrigger81Shape", ok ? "AI=" + ai + " ca10 dmg1-3 type5 opt90 buff{buffType3,trait40} ta10 cond220 ex1 max1" : "shape mismatch");
            if (!ok) { liveBad++; if (liveDetail.Length == 0) liveDetail = id; }
        }
        R.Ok(liveBad == 0, "DATA.liveTruth.all18ExplicitShape", "bad=" + liveBad + " " + liveDetail);

        // 真卡池 18 张逐张认领（只读探针；零执行计数）
        ResetMine();
        int owned = 0; var miss = "";
        for (int i = 0; i < 18; i++)
        {
            var card = Get(pool, ExpectedIds[i]);
            bool owns = card != null && RuleCore.StructuredUnstable81OwnsForTest(card);
            if (owns) owned++; else miss += ExpectedIds[i] + ",";
            R.Ok(owns, "DATA.shape.ownsReal[" + ExpectedIds[i] + "]", card == null ? "card missing" : ("cost=" + card.Cost + " name=" + card.Name));
        }
        R.Ok(owned == 18 && Drift == 0 && Exec == 0 && DamageEvents == 0 && PickRolls == 0 && DamageRolls == 0 && TotalDealt == 0 && EmptyPool == 0, "DATA.shape.all18Claimed.probeTouchesNoExecCounters", "owned=" + owned + " miss=" + miss + " " + Counters());

        // 运行期投影直读（cards_engine v50；GOF66 单行 / GOF3 双行 / GOF69 双名）
        var c66 = Get(pool, Gof66); var c3 = Get(pool, "GOF3"); var c69 = Get(pool, "GOF69");
        var r66 = c66 == null ? null : c66.TriggerAbilityRowsOf(81);
        bool r66ok = r66 != null && r66.Length == 1 && r66[0] != null && r66[0].Ab == 0 && r66[0].Lg == 0 && r66[0].Trigger == 81 && r66[0].TriggerValue == 0 && r66[0].Ca == 10 && r66[0].Pa == 0 && r66[0].Ta == -1 && r66[0].Fm == -1 && r66[0].Mult == -1;
        R.Ok(r66ok, "DATA.runtime.GOF66.trigger81UniqueRow.ab0lg0ca10pa0.sentinelsTaFmMult-1Ignored", r66 == null || r66.Length == 0 || r66[0] == null ? "missing" : "ab=" + r66[0].Ab + " lg=" + r66[0].Lg + " trig=" + r66[0].Trigger + " tv=" + r66[0].TriggerValue + " ca=" + r66[0].Ca + " pa=" + r66[0].Pa + " Ta/Fm/Mult=" + r66[0].Ta + "/" + r66[0].Fm + "/" + r66[0].Mult);
        var rows3 = c3 == null ? null : c3.TriggerAbilityIndices;
        bool r3ok = rows3 != null && rows3.Length == 2 && rows3[0] != null && rows3[0].Ab == 0 && rows3[0].Trigger == 80 && rows3[0].Ca == 10 && rows3[0].Pa == 0 && rows3[1] != null && rows3[1].Ab == 1 && rows3[1].Lg == 0 && rows3[1].Trigger == 81 && rows3[1].TriggerValue == 0 && rows3[1].Ca == 10 && rows3[1].Pa == 0 && rows3[1].Ta == -1;
        R.Ok(r3ok, "DATA.runtime.GOF3.twoRows.ab0Backlash80.ab1Unstable81(claimedAI1)", rows3 == null ? "null" : ("n=" + rows3.Length + (rows3.Length > 1 && rows3[1] != null ? " row1 ab=" + rows3[1].Ab + " trig=" + rows3[1].Trigger + " ca=" + rows3[1].Ca + " pa=" + rows3[1].Pa + " Ta=" + rows3[1].Ta : "")));
        R.Ok(c69 != null && c69.Name == "Mega-Blasta Deffkopta" && c69.TriggerAbilityRowsOf(81) != null && c69.TriggerAbilityRowsOf(81).Length == 1 && RuleCore.StructuredUnstable81OwnsForTest(c69), "DATA.runtime.GOF69.runtimeNameHyphen.claimedByRealName", c69 == null ? "null" : c69.Name + " " + Counters());

        var crit66 = c66 == null ? null : c66.AbilityTargetCriteriaAt(0, 0);
        bool critOk = crit66 != null && crit66.PlayerTurn == CardDef.CountSetSpec.Unknown && crit66.TargetsAffected == 10 && crit66.FriendlyUnits == 1 && crit66.EnemyUnits == 1
            && crit66.IncludeHero == 1 && crit66.IncludeMinions == 1 && crit66.IncludeRemnants == 1 && crit66.MaxTargets == 1 && crit66.TargetSelectMethod == 0
            && crit66.ChosenArmy == 0 && crit66.ArmyFilter == 0 && crit66.KeywordFilter == 0 && crit66.TraitsFilter == 0 && crit66.IncludeSpells == 0 && crit66.IncludeSelf == 0
            && (crit66.FilterSpecificCardIds == null || crit66.FilterSpecificCardIds.Length == 0) && (crit66.ExcludeEnchantmentIds == null || crit66.ExcludeEnchantmentIds.Length == 0);
        R.Ok(critOk, "DATA.runtime.GOF66.abilityTargetCriteria(0,0).ta10.bothSides.heroMinionsRemnants.max1.playerTurn-1sentinel", crit66 == null ? "null" : "ta=" + crit66.TargetsAffected + " fr=" + crit66.FriendlyUnits + " en=" + crit66.EnemyUnits + " hero=" + crit66.IncludeHero + " min=" + crit66.IncludeMinions + " rem=" + crit66.IncludeRemnants + " max=" + crit66.MaxTargets + " pt=" + crit66.PlayerTurn);
        CardDef.ConditionSpec spec66 = null;
        bool condOk = c66 != null && c66.TryGetCondition(0, 0, "target", out spec66) && spec66 != null && spec66.Ability == 0 && spec66.Logic == 0 && spec66.Role == "target" && spec66.Condition == 220 && spec66.Exclude
            && spec66.CountOption == -1 && spec66.StatOption == -1 && spec66.ReferenceValue == -1 && spec66.CountSet == null && spec66.MultiplierSet == null && spec66.MultiSet == null && spec66.AvailSet == null && spec66.ChoiceSet == null;
        R.Ok(condOk, "DATA.runtime.GOF66.TryGetCondition(0,0,target).cond220.exclude.true.countParamsNeutral", spec66 == null ? "missing" : "role=" + spec66.Role + " cond=" + spec66.Condition + " ex=" + spec66.Exclude + " opt/op/ref=" + spec66.CountOption + "/" + spec66.StatOption + "/" + spec66.ReferenceValue);
        var dmg66 = c66 == null ? null : c66.AbilityDamageAt(0, 0);
        R.Ok(dmg66 != null && dmg66.Ab == 0 && dmg66.Lg == 0 && dmg66.Min == 1 && dmg66.Max == 3 && dmg66.Type == 5 && dmg66.ValueOptions == 90, "DATA.runtime.GOF66.abilityDamage(0,0).min1.max3.type5.opt90", dmg66 == null ? "null" : "min=" + dmg66.Min + " max=" + dmg66.Max + " type=" + dmg66.Type + " opt=" + dmg66.ValueOptions);
        var buffs66 = c66 == null ? null : CardDatabase.AbilityBuffsOf(c66);
        var b66 = buffs66 != null && buffs66.Count == 1 ? buffs66[0] : null;
        bool bOk = b66 != null && b66.Ab == 0 && b66.Lg == 0 && !b66.IsHandBuff && b66.BuffType == 3 && b66.Trait == 40 && b66.TraitValue == 0 && b66.NewRace == 0
            && b66.MeleeAttackChange == 0 && b66.RangeAttackChange == 0 && b66.ArmourChange == 0 && b66.HealthChange == 0 && b66.CostChange == 0 && b66.RandomValueChange == 0
            && b66.PermanentBuff == 0 && b66.DoNotStack == 0 && b66.Extrinsic == 0 && b66.ExtrinsicVariable == 0 && b66.UntilEndOfTurn == 0 && b66.UntilPlayerTurnStart == 0 && b66.UntilEnemyTurnStart == 0
            && b66.UntilFollowingPlayerTurnStart == 0 && b66.UntilNextAttack == 0 && b66.MarkOfChaosType == 0 && b66.DaemonHostType == 0 && b66.MutationType == 0
            && b66.EnchantmentPathId == 0 && string.IsNullOrEmpty(b66.EnchantmentId);
        R.Ok(bOk, "DATA.runtime.GOF66.abilityBuffs.oneRow{buffType3,trait40}.dormantFastResidueNot1010.notCast", b66 == null ? "missing" : "ab=" + b66.Ab + " lg=" + b66.Lg + " hand=" + b66.IsHandBuff + " buffType=" + b66.BuffType + " trait=" + b66.Trait + " traitValue=" + b66.TraitValue + " untilEnd=" + b66.UntilEndOfTurn + " pathId=" + b66.EnchantmentPathId);

        // 非白名单不认领且不记漂移
        ResetMine();
        string[] others = { "GOF97", "GOF79", "GOF86", "GOF82", "GOF89" };
        int claimedOther = 0;
        for (int i = 0; i < others.Length; i++) { var oc = Get(pool, others[i]); if (oc != null && RuleCore.StructuredUnstable81OwnsForTest(oc)) claimedOther++; }
        var bomb = new CardDef("B485_FIXTURE_BOMB", "Fixture Bomb", "unit", "", "common", "Test", 1, 1, 1, 0, new[] { "Unstable" }, subtype: "Infantry");
        bool bombOwns = RuleCore.StructuredUnstable81OwnsForTest(bomb);
        bool hiddenInTable = ids != null && Array.IndexOf(ids, HiddenUnstableTraitCardId) >= 0;
        var hiddenTruth = CardAbilitiesTruth.Find(HiddenUnstableTraitCardId);
        int hidden81 = 0; if (hiddenTruth != null && hiddenTruth.abilities != null) for (int i = 0; i < hiddenTruth.abilities.Length; i++) if (hiddenTruth.abilities[i] != null && hiddenTruth.abilities[i].trigger == 81) hidden81++;
        R.Ok(claimedOther == 0 && !bombOwns && !hiddenInTable && Drift == 0 && Exec == 0 && DamageEvents == 0 && PickRolls == 0 && DamageRolls == 0 && TotalDealt == 0, "DATA.whitelist.nonWhitelistNotClaimed.noDriftNoCounters(hiddenDeffkoptaTruth81rows=" + hidden81 + ")", "othersClaimed=" + claimedOther + " bombOwns=" + bombOwns + " hiddenInTable=" + hiddenInTable + " hiddenTruth=" + (hiddenTruth != null) + " hidden81=" + hidden81 + " " + Counters());
        ResetMine();
    }

    // ==================================================================================================
    //  POS：基本自爆 / 五类目标 / 伤害边界 / RNG 次序与次数 / 18 张逐张
    // ==================================================================================================
    static void PosBasic(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 1);
        var victim = PlaceReady(ctx, 0, 5, Get(pool, Gof66));
        if (victim == null || Get(pool, Gof66) == null) { R.Ok(false, "POS.basic.fixture", "null"); return; }
        var w0 = ctx.Players[0].Warlord; var w1 = ctx.Players[1].Warlord;
        int h0 = w0.Health, h1 = w1.Health, r0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count;
        ArmRng(ctx, 1, 1);   // N=2 [P0督军(index0), P1督军(index1)] ⇒ 选 index1；伤害 1+1%3=2
        Kill(ctx, victim);
        R.Ok(!OnBoard(ctx, victim) && victim.Health <= 0, "POS.basic.realGOF66.dead.removedFromBoard", "hp=" + victim.Health + " onBoard=" + OnBoard(ctx, victim));
        R.Ok(Exec == 1 && Drift == 0 && Declined == 0 && EmptyPool == 0, "POS.basic.ownerClaimedOnce.exec1.noDrift", Counters());
        R.Ok(PickRolls == 1 && DamageRolls == 1 && DamageEvents == 1 && TotalDealt == 2 && LastPool == 2 && LastPickIdx == 1, "POS.basic.N2.pickRoll1.dmgRoll1.hurt1.dealt2.pool2.pickIdx1", Last());
        R.Ok(ctx.RandomNumbersIndex - r0 == 2 && LastRolled == 2 && LastDealt == 2 && LastHpBefore == h1 && LastHpAfter == h1 - 2, "POS.basic.rngDelta2.rolled2.dealt2.targetHp6BeforeAfterMatches", "rngDelta=" + (ctx.RandomNumbersIndex - r0) + " " + Last());
        R.Ok(w1.Health == h1 - 2 && w0.Health == h0 && LastSeat == 1 && LastSlot == BoardSpec.WarlordSlot && LastName == w1.Name, "POS.basic.hitEnemyWarlordExactly2.friendlyWarlordUntouched", "w0=" + h0 + "->" + w0.Health + " w1=" + h1 + "->" + w1.Health + " " + Last());
        int logUnst = LogIdx(ctx, ev0, "不稳定："); int logOwner = LogIdx(ctx, ev0, "结构化Unstable81·GOF66");
        R.Ok(logUnst >= ev0 && logOwner >= ev0 && LogIdx(ctx, ev0, "挨了 2 点") >= ev0 && LogIdx(ctx, ev0, "随机自爆") >= ev0, "POS.basic.realEventLog.legacyPrefixAndWords.plusOwnerMarker", "unst=" + logUnst + " owner=" + logOwner + LogTail(ctx, ev0, 10));
        R.Ok(!w1.Has("fast") && !w0.Has("fast") && !AnyFast(ctx) && w1.StatMods.Count == 0 && ctx.EffectChain == 0 && ctx.ActionQueue.Count == 0, "POS.basic.dormantFastResidueNotCast.noFastNoStatMod.effectChainRestored0.queueEmpty", "fastAny=" + AnyFast(ctx) + " w1mods=" + w1.StatMods.Count + " chain=" + ctx.EffectChain + " q=" + ctx.ActionQueue.Count);
    }

    static void PosTargetCategories(OwnerAssertReporter R, List<CardDef> pool)
    {
        // 1) 友方督军（仅两督军 N=2；index0 = P0 自己的督军）
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 2); var victim = PlaceReady(ctx, 0, 5, Get(pool, Gof66));
            if (victim == null) { R.Ok(false, "POS.category.fixtureA", "null"); }
            else
            {
                var w0 = ctx.Players[0].Warlord; var w1 = ctx.Players[1].Warlord; int h0 = w0.Health, h1 = w1.Health, r0 = ctx.RandomNumbersIndex;
                ArmRng(ctx, 0, 2);   // index0=P0督军；伤害 1+2%3=3
                Kill(ctx, victim);
                R.Ok(Exec == 1 && Drift == 0 && LastPool == 2 && LastPickIdx == 0 && PickRolls == 1 && DamageRolls == 1 && DamageEvents == 1 && TotalDealt == 3 && LastRolled == 3 && ctx.RandomNumbersIndex - r0 == 2
                    && w0.Health == h0 - 3 && w1.Health == h1 && LastSeat == 0 && LastSlot == BoardSpec.WarlordSlot && LastName == w0.Name && !w0.Has("fast") && w0.StatMods.Count == 0,
                    "POS.category.friendlyWarlord.canBeHitByOwnUnstable(onlyTwoWarlordsN2).hp-3.noFast", "w0=" + h0 + "->" + w0.Health + " w1=" + h1 + "->" + w1.Health + " rngDelta=" + (ctx.RandomNumbersIndex - r0) + " " + Last() + " " + Counters());
            }
        }
        // 2) 敌方督军（index1 = P1 督军）
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 3); var victim = PlaceReady(ctx, 0, 5, Get(pool, Gof66));
            if (victim == null) { R.Ok(false, "POS.category.fixtureB", "null"); }
            else
            {
                var w0 = ctx.Players[0].Warlord; var w1 = ctx.Players[1].Warlord; int h0 = w0.Health, h1 = w1.Health, r0 = ctx.RandomNumbersIndex;
                ArmRng(ctx, 1, 0);   // index1=P1督军；伤害 1+0%3=1
                Kill(ctx, victim);
                R.Ok(Exec == 1 && LastPool == 2 && LastPickIdx == 1 && PickRolls == 1 && DamageRolls == 1 && DamageEvents == 1 && TotalDealt == 1 && LastRolled == 1 && ctx.RandomNumbersIndex - r0 == 2
                    && w1.Health == h1 - 1 && w0.Health == h0 && LastSeat == 1 && LastSlot == BoardSpec.WarlordSlot && LastName == w1.Name && !w1.Has("fast"),
                    "POS.category.enemyWarlord.canBeHit.hp-1.ownWarlordUntouched", "w0=" + h0 + "->" + w0.Health + " w1=" + h1 + "->" + w1.Health + " " + Last() + " " + Counters());
            }
        }
        // 3) 敌方普通部队（P1 slot3；池序 q0:P0W(idx0) → q1:敌部队(idx1),P1W(idx2)）
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 4); var victim = PlaceReady(ctx, 0, 5, Get(pool, Gof66)); var foe = PlaceReady(ctx, 1, 3, FakeUnit("B485_FOE_MINION", 0, 30));
            if (victim == null || foe == null) { R.Ok(false, "POS.category.fixtureC", "null"); }
            else
            {
                var w0 = ctx.Players[0].Warlord; var w1 = ctx.Players[1].Warlord; int h0 = w0.Health, h1 = w1.Health, r0 = ctx.RandomNumbersIndex;
                ArmRng(ctx, 1, 1);   // index1=敌普通部队；伤害 2
                Kill(ctx, victim);
                R.Ok(Exec == 1 && LastPool == 3 && LastPickIdx == 1 && PickRolls == 1 && DamageRolls == 1 && DamageEvents == 1 && TotalDealt == 2 && LastRolled == 2 && ctx.RandomNumbersIndex - r0 == 2
                    && foe.Health == 28 && foe.IsAlive && foe.Health == LastHpAfter && LastHpBefore == 30 && w0.Health == h0 && w1.Health == h1 && LastSeat == 1 && LastSlot == 3 && LastName == "B485_FOE_MINION" && !foe.Has("fast") && foe.StatMods.Count == 0,
                    "POS.category.enemyMinion.canBeHit.pool3.pickIdx1.hp30to28.warlordsUntouched.noFast", "foe=" + foe.Health + " w0=" + h0 + "->" + w0.Health + " w1=" + h1 + "->" + w1.Health + " " + Last() + " " + Counters());
            }
        }
        // 4) 友方普通部队（P0 slot2；池序 q0:友部队(idx0),P0W(idx1) → q1:P1W(idx2)）
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 5); var victim = PlaceReady(ctx, 0, 5, Get(pool, Gof66)); var ally = PlaceReady(ctx, 0, 2, FakeUnit("B485_ALLY_MINION", 0, 30));
            if (victim == null || ally == null) { R.Ok(false, "POS.category.fixtureD", "null"); }
            else
            {
                var w0 = ctx.Players[0].Warlord; var w1 = ctx.Players[1].Warlord; int h0 = w0.Health, h1 = w1.Health, r0 = ctx.RandomNumbersIndex;
                ArmRng(ctx, 0, 2);   // index0=友普通部队；伤害 3
                Kill(ctx, victim);
                R.Ok(Exec == 1 && LastPool == 3 && LastPickIdx == 0 && PickRolls == 1 && DamageRolls == 1 && DamageEvents == 1 && TotalDealt == 3 && LastRolled == 3 && ctx.RandomNumbersIndex - r0 == 2
                    && ally.Health == 27 && ally.IsAlive && ally.Health == LastHpAfter && LastHpBefore == 30 && w0.Health == h0 && w1.Health == h1 && LastSeat == 0 && LastSlot == 2 && LastName == "B485_ALLY_MINION" && !ally.Has("fast") && ally.StatMods.Count == 0,
                    "POS.category.friendlyMinion.canBeHit.pool3.pickIdx0.hp30to27.noFast", "ally=" + ally.Health + " w0=" + h0 + "->" + w0.Health + " w1=" + h1 + "->" + w1.Health + " " + Last() + " " + Counters());
            }
        }
        // 5) 残骸（P0 slot6 真卡 GOF58 置 IsRemnant；死者 slot5 移走后它左补到 slot5；池序 q0:P0W(idx0),残骸(idx1) → q1:P1W(idx2)）
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 6); var victim = PlaceReady(ctx, 0, 5, Get(pool, Gof66)); var rem = PlaceReady(ctx, 0, 6, Get(pool, "GOF58"));
            if (victim == null || rem == null) { R.Ok(false, "POS.category.fixtureE", "null"); }
            else
            {
                rem.IsRemnant = true;
                var w0 = ctx.Players[0].Warlord; var w1 = ctx.Players[1].Warlord; int h0 = w0.Health, h1 = w1.Health, r0 = ctx.RandomNumbersIndex;
                ArmRng(ctx, 1, 1);   // index1=残骸；伤害 2
                Kill(ctx, victim);
                bool remOk = rem.Health == 3 && rem.IsAlive && rem.IsRemnant && OnBoard(ctx, rem) && rem.Health == LastHpAfter && LastHpBefore == 5;
                R.Ok(Exec == 1 && LastPool == 3 && LastPickIdx == 1 && PickRolls == 1 && DamageRolls == 1 && DamageEvents == 1 && TotalDealt == 2 && LastRolled == 2 && ctx.RandomNumbersIndex - r0 == 2
                    && remOk && w0.Health == h0 && w1.Health == h1 && LastSeat == 0 && LastName == "Boomdakka Snazzwagon" && !rem.Has("fast") && w0.Health == h0 && w1.Health == h1,
                    "POS.category.remnant.canBeHit(includeRemnants1).hp5to3.staysRemnant.pool3.pickIdx1", "rem=" + rem.Health + " alive=" + rem.IsAlive + " rem=" + rem.IsRemnant + " onBoard=" + OnBoard(ctx, rem) + " slotRecorded=" + LastSlot + " w0=" + h0 + "->" + w0.Health + " w1=" + h1 + "->" + w1.Health + " " + Last() + " " + Counters());
            }
        }
    }

    static void PosDamageBoundaries(OwnerAssertReporter R, List<CardDef> pool)
    {
        for (int k = 1; k <= 3; k++)
        {
            ResetMine();
            int dmg = k;
            var ctx = Ctx(pool, SeedBase + 10 + k); var victim = PlaceReady(ctx, 0, 5, Get(pool, Gof66));
            int h0 = WarlordHp(ctx, 0), h1 = WarlordHp(ctx, 1), r0 = ctx.RandomNumbersIndex;
            ArmRng(ctx, 1, dmg - 1);   // index1=P1督军；GetRandomInt(1,4)=1+(dmg-1)%3=dmg
            Kill(ctx, victim);
            R.Ok(Exec == 1 && Drift == 0 && LastPool == 2 && PickRolls == 1 && DamageRolls == 1 && DamageEvents == 1 && TotalDealt == dmg && LastRolled == dmg && LastDealt == dmg && LastHpBefore == h1 && LastHpAfter == h1 - dmg
                && WarlordHp(ctx, 1) == h1 - dmg && WarlordHp(ctx, 0) == h0 && ctx.RandomNumbersIndex - r0 == 2,
                "POS.damage.boundary.rolled" + dmg + ".dealt" + dmg + ".hp-" + dmg + ".oneEvent", "w1=" + h1 + "->" + WarlordHp(ctx, 1) + " rngDelta=" + (ctx.RandomNumbersIndex - r0) + " " + Last() + " " + Counters());
        }
        // 自然种子扫描：每次新局只死一张真 GOF66，不控表；伤害必落 1..3 且 dealt==rolled==目标掉血，RNG 增量恒 2(N=2)。
        ResetMine();
        int good = 0; var bad = "";
        for (int i = 0; i < 20; i++)
        {
            var ctx = Ctx(pool, SeedBase + 30 + i); var victim = PlaceReady(ctx, 0, 5, Get(pool, Gof66));
            int h0 = WarlordHp(ctx, 0), h1 = WarlordHp(ctx, 1), r0 = ctx.RandomNumbersIndex;
            Kill(ctx, victim);
            int rolled = LastRolled, dealt = LastDealt; int drop0 = h0 - WarlordHp(ctx, 0), drop1 = h1 - WarlordHp(ctx, 1);
            bool ok = Exec == i + 1 && DamageEvents == i + 1 && TargetPickRollsNow(i + 1) && rolled >= 1 && rolled <= 3 && dealt == rolled && (drop0 + drop1) == rolled && (drop0 == rolled || drop1 == rolled) && ctx.RandomNumbersIndex - r0 == 2 && LastPool == 2 && Drift == 0;
            if (ok) good++; else if (bad.Length == 0) bad = "seed#" + i + " rolled=" + rolled + " dealt=" + dealt + " drops=" + drop0 + "/" + drop1 + " rng=" + (ctx.RandomNumbersIndex - r0) + " " + Counters();
        }
        R.Ok(good == 20 && Exec == 20 && DamageEvents == 20 && PickRolls == 20 && DamageRolls == 20 && EmptyPool == 0 && Drift == 0, "POS.damage.naturalSeeds20.always1to3.dealtEqRolled.rngDelta2Each.exec20", "good=" + good + " " + bad + " " + Counters());
    }
    static bool TargetPickRollsNow(int expect) { return PickRolls == expect; }

    static void PosRngOrderAndCounts(OwnerAssertReporter R, List<CardDef> pool)
    {
        // N=3 >1：v0=1 → 选过滤后候选下标1（P1 slot3 普通部队）；v1=2 → 伤害 1+2%3=3。若先掷伤害后选靶会得到 伤2 / 目标 index2=P1督军 ⇒ 本断言可区分次序。
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 50); var victim = PlaceReady(ctx, 0, 5, Get(pool, Gof66)); var idx1 = PlaceReady(ctx, 1, 3, FakeUnit("B485_RNG_IDX1", 0, 30));
            if (victim == null || idx1 == null) { R.Ok(false, "POS.rng.N3.fixture", "null"); return; }
            var w0 = ctx.Players[0].Warlord; var w1 = ctx.Players[1].Warlord; int h0 = w0.Health, h1 = w1.Health, r0 = ctx.RandomNumbersIndex;
            ArmRng(ctx, 1, 2);
            Kill(ctx, victim);
            bool ok = Exec == 1 && LastPool == 3 && PickRolls == 1 && DamageRolls == 1 && DamageEvents == 1 && ctx.RandomNumbersIndex - r0 == 2 && LastPickIdx == 1 && LastRolled == 3 && LastDealt == 3 && TotalDealt == 3
                && LastSeat == 1 && LastSlot == 3 && LastName == "B485_RNG_IDX1" && idx1.Health == 27 && w0.Health == h0 && w1.Health == h1 && !idx1.Has("fast");
            R.Ok(ok, "POS.rng.N3.v0=1selectsIndex1.v1=2deals3.pickThenDamage.rngDelta2", "rngDelta=" + (ctx.RandomNumbersIndex - r0) + " idx1hp=" + idx1.Health + " w0=" + h0 + "->" + w0.Health + " w1=" + h1 + "->" + w1.Health + " " + Last());
        }
        // N==1：把 P1 督军从 Board 槽摘走（Warlord 字段仍在，游戏不结束）⇒ 仅 P0 督军候选。选靶 GetRandomInt(0,1) 约定不耗表；仅伤害骰耗 1 格：v0=2 → 3。
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 51); var victim = PlaceReady(ctx, 0, 5, Get(pool, Gof66));
            if (victim == null) { R.Ok(false, "POS.rng.N1.fixture", "null"); return; }
            ctx.Players[1].Board[BoardSpec.WarlordSlot] = null;
            var w0 = ctx.Players[0].Warlord; int h0 = w0.Health, r0 = ctx.RandomNumbersIndex; ArmRng(ctx, 2);
            Kill(ctx, victim);
            bool ok = Exec == 1 && LastPool == 1 && PickRolls == 0 && DamageRolls == 1 && DamageEvents == 1 && ctx.RandomNumbersIndex - r0 == 1 && LastPickIdx == 0 && LastRolled == 3 && LastDealt == 3 && TotalDealt == 3
                && LastSeat == 0 && LastSlot == BoardSpec.WarlordSlot && LastName == w0.Name && w0.Health == h0 - 3 && !w0.Has("fast") && Drift == 0;
            R.Ok(ok, "POS.rng.N1.onlySingleDamageRoll.rngDelta1.pickRolls0.hitsSoleCandidate3", "rngDelta=" + (ctx.RandomNumbersIndex - r0) + " w0=" + h0 + "->" + w0.Health + " " + Last() + " " + Counters());
        }
        // N==0：两督军都已是将死（Health<=0且无 Survivor）⇒ 池空。认领+declined/empty，不耗表、不掷骰、不伤害、留「不稳定：」日志，旧路不补跑。
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 52); var victim = PlaceReady(ctx, 0, 5, Get(pool, Gof66));
            if (victim == null) { R.Ok(false, "POS.rng.N0.fixture", "null"); return; }
            ctx.Players[0].Warlord.Health = 0; ctx.Players[1].Warlord.Health = 0;
            int r0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; ArmRng(ctx, 7);
            Kill(ctx, victim);
            bool ok = Exec == 1 && Declined == 1 && EmptyPool == 1 && PickRolls == 0 && DamageRolls == 0 && DamageEvents == 0 && TotalDealt == 0 && ctx.RandomNumbersIndex - r0 == 0
                && LastPool == 0 && LastPickIdx == -1 && LastSeat == -1 && LastSlot == -1 && LastName == null && LastRolled == 0 && LastDealt == 0 && WarlordHp(ctx, 0) == 0 && WarlordHp(ctx, 1) == 0 && Drift == 0 && ctx.EffectChain == 0;
            bool logOk = LogIdx(ctx, ev0, "不稳定：") >= ev0 && LogIdx(ctx, ev0, "空池") >= ev0 && LogIdx(ctx, ev0, "结构化Unstable81·GOF66") >= ev0 && CountLogs(ctx, ev0, "随机自爆") == 0;
            R.Ok(ok && logOk, "POS.rng.N0.emptyPool.claimed.exec1.declined1.empty1.rngDelta0.noHurt.realLogPrefix", "rngDelta=" + (ctx.RandomNumbersIndex - r0) + " logUnst=" + LogIdx(ctx, ev0, "不稳定：") + " " + Last() + " " + Counters() + LogTail(ctx, ev0, 6));
        }
        ResetMine();
    }

    static void PosAll18RealCards(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        int okCount = 0; var bad = "";
        for (int i = 0; i < ExpectedIds.Length; i++)
        {
            string id = ExpectedIds[i];
            var ctx = Ctx(pool, SeedBase + 200 + i); var card = Get(pool, id); var u = PlaceReady(ctx, 0, 5, card);
            if (card == null || u == null) { R.Ok(false, "POS.all18[" + (i + 1) + "].fixture." + id, "null"); continue; }
            int e0 = Exec, ev0 = DamageEvents, pr0 = PickRolls, dr0 = DamageRolls, tot0 = TotalDealt, evStart = ctx.Events.Count;
            // 真致死伤害：多数真卡一击离场；GOF92 Weirdboy 原生 Shield 会吃掉第一次致死打击（实测仍 6 血在场），再打才死。循环只发真实 Hurt，直至离场；
            // 只有真正死亡那一刻才入队 Unstable ⇒ 次数断言仍必须恰 +1（Shield 吸收那次不计执行、不计伤害事件）。
            int hits = 0;
            while (OnBoard(ctx, u) && hits < 6) { Kill(ctx, u); hits++; }
            bool dead = !OnBoard(ctx, u) && u.Health <= 0;
            bool ok = dead && hits >= 1 && hits <= 2 && Exec == e0 + 1 && DamageEvents == ev0 + 1 && PickRolls == pr0 + 1 && DamageRolls == dr0 + 1 && Drift == 0 && LastPool == 2
                && LastRolled >= 1 && LastRolled <= 3 && LastDealt == LastRolled && TotalDealt == tot0 + LastDealt && LogIdx(ctx, evStart, "不稳定：") >= evStart && LogIdx(ctx, evStart, "结构化Unstable81·" + id) >= evStart && CountLogs(ctx, evStart, "结构化Unstable81·") == 1 && !ctx.IsOver;
            if (ok) okCount++; else if (bad.Length == 0) bad = id + " dead=" + dead + " hits=" + hits + " hp=" + u.Health + " onBoard=" + OnBoard(ctx, u) + " exec=" + e0 + "->" + Exec + " events=" + ev0 + "->" + DamageEvents + " pick=" + pr0 + "->" + PickRolls + " droll=" + dr0 + "->" + DamageRolls + " pool=" + LastPool + " rolled/dealt=" + LastRolled + "/" + LastDealt + " drift=" + Drift;
            R.Ok(ok, "POS.all18[" + (i + 1) + "].realCard." + id + ".dies.ownerExecOnce.oneDamageEvent", ok ? ("AI=" + ExpectedAI[i] + " hits=" + hits + " rolled=dealt=" + LastRolled + " target=" + LastSeat + "/" + LastSlot + (hits > 1 ? " (Shield absorbed a lethal hit before death)" : "")) : bad);
        }
        R.Ok(okCount == 18 && Exec == 18 && DamageEvents == 18 && PickRolls == 18 && DamageRolls == 18 && EmptyPool == 0 && Declined == 0 && Drift == 0 && TotalDealt >= 18 && TotalDealt <= 54, "POS.all18.aggregate.exec18.dmgEvents18.pickRolls18.dmgRolls18.noDrift.noEmpty", "ok=" + okCount + " " + bad + " " + Counters());
        ResetMine();
    }

    // ==================================================================================================
    //  NEG：旧路回落 / 将死排除 / 死者不自选
    // ==================================================================================================
    static void NegSyntheticNonWhitelist(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var bomb = new CardDef("B485_FIXTURE_BOMB", "Fixture Bomb", "unit", "", "common", "Test", 1, 1, 1, 0, new[] { "Unstable" }, subtype: "Infantry");
        var ctx = Ctx(pool, SeedBase + 400); var u = PlaceReady(ctx, 0, 5, bomb);
        if (u == null) { R.Ok(false, "NEG.fixtureBomb.fixture", "null"); return; }
        var w0 = ctx.Players[0].Warlord; var w1 = ctx.Players[1].Warlord; int h0 = w0.Health, h1 = w1.Health, r0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count;
        ArmRng(ctx, 0, 2);   // 旧 UnstableBlast：N=2 → index0=P0督军；dmg=1+2%3=3
        Kill(ctx, u);
        bool oldLog = LogIdx(ctx, ev0, "不稳定：") >= ev0 && LogIdx(ctx, ev0, "（随机自爆）") >= ev0 && CountLogs(ctx, ev0, "结构化Unstable81") == 0 && LogIdx(ctx, ev0, "挨了 3 点") >= ev0;
        R.Ok(!OnBoard(ctx, u) && Exec == 0 && Drift == 0 && Declined == 0 && EmptyPool == 0 && PickRolls == 0 && DamageRolls == 0 && DamageEvents == 0 && TotalDealt == 0 && LastTargetName_IsNull(), "NEG.syntheticNonWhitelist.notClaimed.ownerCountersAllZero.noDrift", Counters() + " " + Last());
        R.Ok(w0.Health == h0 - 3 && w1.Health == h1 && ctx.RandomNumbersIndex - r0 == 2 && oldLog, "NEG.syntheticNonWhitelist.legacyUnstableBlastStillFiresExactlyOnce(dmg3.rngDelta2.oldLogText)", "w0=" + h0 + "->" + w0.Health + " w1=" + h1 + "->" + w1.Health + " rngDelta=" + (ctx.RandomNumbersIndex - r0) + " oldLog=" + oldLog + LogTail(ctx, ev0, 8));
    }
    static bool LastTargetName_IsNull() { return LastName == null; }

    static void NegWhitelistedIdRuntimeCardDriftFallsBack(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        // id 正好是白名单 GOF66，但运行期卡面 cost=99（真值 cost4）⇒ 形状闸 Drift ⇒ 旧路接手。带 Unstable 关键词让旧 CleanupDeaths 入队。
        var fake = new CardDef(Gof66, "Rokkit Boy", "unit", "", "common", "Goff", 99, 3, 5, 5, new[] { "Unstable" }, subtype: "Infantry");
        var ctx = Ctx(pool, SeedBase + 401); var u = PlaceReady(ctx, 0, 5, fake);
        if (u == null) { R.Ok(false, "NEG.runtimeDriftCard.fixture", "null"); return; }
        var w0 = ctx.Players[0].Warlord; var w1 = ctx.Players[1].Warlord; int h0 = w0.Health, h1 = w1.Health, r0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count;
        ArmRng(ctx, 1, 1);   // 旧路：N=2 → index1=P1督军；dmg=2
        Kill(ctx, u);
        bool oldLog = LogIdx(ctx, ev0, "不稳定：") >= ev0 && LogIdx(ctx, ev0, "（随机自爆）") >= ev0 && CountLogs(ctx, ev0, "结构化Unstable81") == 0;
        R.Ok(!OnBoard(ctx, u) && Exec == 0 && Drift == 1 && Declined == 0 && EmptyPool == 0 && PickRolls == 0 && DamageRolls == 0 && DamageEvents == 0 && TotalDealt == 0, "NEG.whitelistIdCostDrift.notClaimed.drift1.zeroExecCounters", Counters() + " " + Last());
        R.Ok(w1.Health == h1 - 2 && w0.Health == h0 && ctx.RandomNumbersIndex - r0 == 2 && oldLog, "NEG.whitelistIdCostDrift.legacyFallbackOnce(dmg2.rngDelta2.oldLogText)", "w0=" + h0 + "->" + w0.Health + " w1=" + h1 + "->" + w1.Health + " rngDelta=" + (ctx.RandomNumbersIndex - r0) + " oldLog=" + oldLog + LogTail(ctx, ev0, 8));
        ResetMine();
    }

    static void NegDyingExcludedAndVictimNotSelf(OwnerAssertReporter R, List<CardDef> pool)
    {
        // 死者已离场不自选 + 将死(Health<=0)不入池；受伤但健在(Health=1)仍合格。
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 410); var victim = PlaceReady(ctx, 0, 5, Get(pool, Gof66));
            var dying = PlaceReady(ctx, 0, 3, FakeUnit("B485_DYING", 0, 30)); var wounded = PlaceReady(ctx, 1, 3, FakeUnit("B485_WOUNDED", 0, 30));
            if (victim == null || dying == null || wounded == null) { R.Ok(false, "NEG.dying.fixture1", "null"); return; }
            dying.Health = 0; wounded.Health = 1;
            var w0 = ctx.Players[0].Warlord; var w1 = ctx.Players[1].Warlord; int h0 = w0.Health, h1 = w1.Health, r0 = ctx.RandomNumbersIndex;
            // 死者已离场；存活候选（槽升序）：q0 s4 P0督军 idx0；q0 s3 dying 被排；q1 s3 wounded idx1；q1 s4 P1督军 idx2 ⇒ N=3。v0=2 选 idx2=P1督军；v1=0 伤害1。
            ArmRng(ctx, 2, 0);
            Kill(ctx, victim);
            bool ok = Exec == 1 && Drift == 0 && LastPool == 3 && PickRolls == 1 && DamageRolls == 1 && DamageEvents == 1 && TotalDealt == 1 && LastPickIdx == 2 && LastRolled == 1 && ctx.RandomNumbersIndex - r0 == 2
                && LastSeat == 1 && LastSlot == BoardSpec.WarlordSlot && LastName == w1.Name && w1.Health == h1 - 1 && w0.Health == h0
                && dying.Health == 0 && wounded.Health == 1 && wounded.IsAlive && OnBoard(ctx, dying) && OnBoard(ctx, wounded) && LastName != "B485_DYING" && LastName != victim.Name;
            R.Ok(ok && !OnBoard(ctx, victim), "NEG.dyingExcluded.victimNotInPool.woundedStillEligible.pool3.pickIdx2.hitsP1Warlord1", "pool=" + LastPool + " pickIdx=" + LastPickIdx + " target=" + LastName + " dyingHp=" + dying.Health + " woundedHp=" + wounded.Health + " w0=" + h0 + "->" + w0.Health + " w1=" + h1 + "->" + w1.Health + " rngDelta=" + (ctx.RandomNumbersIndex - r0) + " " + Counters());
        }
        // 对照：仅「掉过血但仍健在」的单位（Health=10/30）确实可被自爆选中并受伤 ⇒ cond220 不是「已受伤」。
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 411); var victim = PlaceReady(ctx, 0, 5, Get(pool, Gof66)); var hurtAlive = PlaceReady(ctx, 1, 3, FakeUnit("B485_HURT_ALIVE", 0, 30));
            if (victim == null || hurtAlive == null) { R.Ok(false, "NEG.woundedEligible.fixture2", "null"); return; }
            hurtAlive.Health = 10;
            var w0 = ctx.Players[0].Warlord; var w1 = ctx.Players[1].Warlord; int h0 = w0.Health, h1 = w1.Health;
            ArmRng(ctx, 1, 1);   // 池 q0:P0W idx0; q1: wounded idx1, P1W idx2；选 idx1，伤害2
            Kill(ctx, victim);
            R.Ok(Exec == 1 && LastPool == 3 && LastPickIdx == 1 && LastSeat == 1 && LastSlot == 3 && LastName == "B485_HURT_ALIVE" && hurtAlive.Health == 8 && hurtAlive.IsAlive && TotalDealt == 2 && w0.Health == h0 && w1.Health == h1 && PickRolls == 1 && DamageRolls == 1,
                "NEG.control.woundedButAliveStillEligible(cond220NotDamaged).hp10to8", "pool=" + LastPool + " pickIdx=" + LastPickIdx + " target=" + LastName + " hp=" + hurtAlive.Health + " " + Last() + " " + Counters());
        }
        ResetMine();
    }

    static void NegSiblingRowsNotOwned(OwnerAssertReporter R, List<CardDef> pool)
    {
        // GOF22 的 ab1 trigger300 ca10（Mob 伤害，同带 trait40 残值、同样 ca10 ta10 cond220 ex1）与认领行不同 ability/canon ⇒ 本 owner 只认 ab0 trigger81；对活着的 GOF22/GOF70/GOF92 不发生任何结算。
        ResetMine();
        var c22 = Get(pool, "GOF22"); var c70 = Get(pool, "GOF70"); var c92 = Get(pool, "GOF92");
        bool owns22 = c22 != null && RuleCore.StructuredUnstable81OwnsForTest(c22);
        bool owns70 = c70 != null && RuleCore.StructuredUnstable81OwnsForTest(c70);
        bool owns92 = c92 != null && RuleCore.StructuredUnstable81OwnsForTest(c92);
        var t22 = c22 == null ? null : c22.TriggerAbilityRowsOf(300);
        bool row22 = t22 != null && t22.Length == 1 && t22[0].Ab == 1 && t22[0].Trigger == 300 && t22[0].Ca == 10;
        R.Ok(owns22 && owns70 && owns92 && row22 && Exec == 0 && DamageEvents == 0 && Drift == 0 && c22.TriggerAbilityRowsOf(81).Length == 1 && c22.TriggerAbilityRowsOf(81)[0].Ab == 0, "NEG.siblings.GOF22.ab1Mob300ca10SameResidueNotClaimedRow.ownersClaimOnlyTrigger81Row.zeroExec", "owns22/70/92=" + owns22 + "/" + owns70 + "/" + owns92 + " row22ab=" + (row22 ? t22[0].Ab.ToString() : "?") + " " + Counters());

        // 活着时死亡触发不自行发生：摆上 GOF70/GOF92/GOF22 但不杀死 ⇒ 本 owner 零执行零伤害。
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 420);
        var a = PlaceReady(ctx, 0, 5, c22); var b = PlaceReady(ctx, 0, 6, c70); var c = PlaceReady(ctx, 1, 3, c92);
        RuleCore.PumpActionQueues(ctx);
        R.Ok(a != null && b != null && c != null && OnBoard(ctx, a) && OnBoard(ctx, b) && OnBoard(ctx, c) && Exec == 0 && DamageEvents == 0 && PickRolls == 0 && DamageRolls == 0 && TotalDealt == 0 && Drift == 0 && WarlordHp(ctx, 0) > 0 && WarlordHp(ctx, 1) > 0,
            "NEG.siblings.livingGOF22/70/92.idleNoUnstableSettlement.zeroOwnerCounters", "exec=" + Exec + " dmgEvents=" + DamageEvents + " " + Counters());
        ResetMine();
    }

    // ==================================================================================================
    //  EDGE：满场 / 两督军 / 连锁 / EffectChain / 多死者
    // ==================================================================================================
    static void EdgeFullBoard(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 500); var victim = PlaceReady(ctx, 0, 5, Get(pool, Gof66));
        if (victim == null) { R.Ok(false, "EDGE.fullBoard.fixture", "null"); return; }
        var all = new List<UnitState>();
        for (int p = 0; p < 2; p++)
        {
            for (int s = 0; s < BoardSpec.Size; s++)
            {
                if (s == BoardSpec.WarlordSlot) continue;
                if (p == 0 && s == 5) { all.Add(victim); continue; }
                var u = PlaceReady(ctx, p, s, FakeUnit("B485_FILL_" + p + "_" + s, 0, 30));
                if (u != null) all.Add(u);
            }
        }
        int aliveCount = 0; for (int p = 0; p < 2; p++) for (int s = 0; s < BoardSpec.Size; s++) if (ctx.Players[p].Board[s] != null) aliveCount++;
        int victimHpBefore = victim.Health;
        int sumBefore = 0; foreach (var u in all) sumBefore += u.Health;
        var w0 = ctx.Players[0].Warlord; var w1 = ctx.Players[1].Warlord; int h0 = w0.Health, h1 = w1.Health, r0 = ctx.RandomNumbersIndex;
        ArmRng(ctx, 16, 2);   // 死者离场后 17 候选：idx0..7=P0 其余8只，idx8..16=P1 九格；idx16=P1 slot8；dmg=1+2%3=3
        Kill(ctx, victim);
        int sumAfter = 0; int changed = 0; foreach (var u in all) { if (u == victim) continue; sumAfter += u.Health; }
        int sumBeforeAlive = sumBefore - victimHpBefore;   // 只比较死者之外其余在场单位的血量总和
        for (int p = 0; p < 2; p++) for (int s = 0; s < BoardSpec.Size; s++) { var t = ctx.Players[p].Board[s]; if (t != null && t.Health < 30) changed++; }
        var hit = ctx.Players[1].Board[8];
        bool ok = aliveCount == 18 && Exec == 1 && Drift == 0 && LastPool == 17 && PickRolls == 1 && DamageRolls == 1 && DamageEvents == 1 && TotalDealt == 3 && LastRolled == 3 && LastDealt == 3 && ctx.RandomNumbersIndex - r0 == 2
            && LastPickIdx == 16 && LastSeat == 1 && LastSlot == 8 && hit != null && LastName == "B485_FILL_1_8" && hit.Health == 27 && hit.Health == LastHpAfter && LastHpBefore == 30
            && sumBeforeAlive - sumAfter == 3 && changed == 1 && WarlordHp(ctx, 0) == h0 && WarlordHp(ctx, 1) == h1 && !OnBoard(ctx, victim) && !hit.Has("fast") && hit.StatMods.Count == 0 && ctx.ActionQueue.Count == 0;
        R.Ok(ok, "EDGE.fullBoard.18slots.afterVictimDies17Candidates.N17.pickIdx16.hitP1slot8Exactly3.sumDrop3.singleTarget", "aliveBefore=" + aliveCount + " sumBeforeAlive=" + sumBeforeAlive + " sumAfter=" + sumAfter + " changed=" + changed + " hit=" + (hit == null ? "null" : hit.Name + ":" + hit.Health) + " LastSlot=" + LastSlot + " rngDelta=" + (ctx.RandomNumbersIndex - r0) + " " + Last() + " " + Counters());
        ResetMine();
    }

    static void EdgeChainRealCards(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 510);
        var aDef = Get(pool, "GOF66"); var bDef = Get(pool, "GOF58");
        var a = PlaceReady(ctx, 0, 5, aDef); var b = PlaceReady(ctx, 1, 3, bDef);
        if (a == null || b == null) { R.Ok(false, "EDGE.chain.fixture", "null"); return; }
        b.Health = 1;   // 预伤：A 的 1 点自爆足以致死 B → B 自爆再次入队并由同一泵执行
        var w0 = ctx.Players[0].Warlord; var w1 = ctx.Players[1].Warlord; int h0 = w0.Health, h1 = w1.Health, r0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count;
        // A 自爆：池 [P0督军, B, P1督军] N=3；v0=1→选B；v1=0→伤1 → B死。
        // B 自爆（队列后段）：池 [P0督军, P1督军] N=2；v2=1→选P1督军；v3=2→伤3。
        ArmRng(ctx, 1, 0, 1, 2);
        Kill(ctx, a);
        bool ok = !OnBoard(ctx, a) && !OnBoard(ctx, b) && b.Health <= 0 && Exec == 2 && Drift == 0 && Declined == 0 && EmptyPool == 0 && PickRolls == 2 && DamageRolls == 2 && DamageEvents == 2 && TotalDealt == 4
            && ctx.RandomNumbersIndex - r0 == 4 && LastPool == 2 && LastPickIdx == 1 && LastRolled == 3 && LastDealt == 3 && LastSeat == 1 && LastSlot == BoardSpec.WarlordSlot && LastName == w1.Name
            && w0.Health == h0 && w1.Health == h1 - 3 && LogIdx(ctx, ev0, "结构化Unstable81·GOF66") >= ev0 && LogIdx(ctx, ev0, "结构化Unstable81·GOF58") >= ev0 && CountLogs(ctx, ev0, "不稳定：") == 2
            && !w1.Has("fast") && ctx.EffectChain == 0 && ctx.ActionQueue.Count == 0;
        R.Ok(ok, "EDGE.chain.A(GOF66)blastsB(GOF58)toDeath.BqueuesOwnUnstableEachFiresOnce.exec2.dmgEvents2.totalDealt1+3.rngDelta4(2+2).hitP1Warlord3", "aHp=" + a.Health + " bHp=" + b.Health + " w0=" + h0 + "->" + w0.Health + " w1=" + h1 + "->" + w1.Health + " rngDelta=" + (ctx.RandomNumbersIndex - r0) + " logsUnst=" + CountLogs(ctx, ev0, "不稳定：") + " " + Last() + " " + Counters() + LogTail(ctx, ev0, 8));
        ResetMine();
    }

    static void EdgeEffectChainBoundary(OwnerAssertReporter R, List<CardDef> pool)
    {
        // EffectChain=8：旧入队闸 ctx.EffectChain<Max 不排 Unstable ⇒ 本 owner 不被调用（exec0、无伤害、无RNG）。基线/入队点共享守卫未改。
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 520); var victim = PlaceReady(ctx, 0, 5, Get(pool, Gof66));
            if (victim == null) { R.Ok(false, "EDGE.effectChain8.fixture", "null"); return; }
            var w0 = ctx.Players[0].Warlord; var w1 = ctx.Players[1].Warlord; int h0 = w0.Health, h1 = w1.Health, r0 = ctx.RandomNumbersIndex;
            ArmRng(ctx, 1, 0); ctx.EffectChain = BattleContext.MaxEffectChain;
            Kill(ctx, victim);
            R.Ok(!OnBoard(ctx, victim) && Exec == 0 && Drift == 0 && Declined == 0 && EmptyPool == 0 && PickRolls == 0 && DamageRolls == 0 && DamageEvents == 0 && TotalDealt == 0 && LastTargetName_IsNull()
                && ctx.RandomNumbersIndex - r0 == 0 && w0.Health == h0 && w1.Health == h1 && ctx.EffectChain == BattleContext.MaxEffectChain,
                "EDGE.effectChain8.enqueueGateSkipsUnstable.ownerNotCalled.exec0.noDamage.noRng.chainUnchanged", "chain=" + ctx.EffectChain + " rngDelta=" + (ctx.RandomNumbersIndex - r0) + " w0=" + w0.Health + "/" + h0 + " w1=" + w1.Health + "/" + h1 + " " + Counters());
        }
        // EffectChain=7（上限-1）：照常入队并出队执行；owner 内 ++ → 8 夹 Hurt → finally -- 回 7（成对复位，不泄漏）。
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 521); var victim = PlaceReady(ctx, 0, 5, Get(pool, Gof66));
            if (victim == null) { R.Ok(false, "EDGE.effectChain7.fixture", "null"); return; }
            var w0 = ctx.Players[0].Warlord; var w1 = ctx.Players[1].Warlord; int h0 = w0.Health, h1 = w1.Health, r0 = ctx.RandomNumbersIndex;
            ArmRng(ctx, 1, 0); ctx.EffectChain = BattleContext.MaxEffectChain - 1;
            Kill(ctx, victim);
            R.Ok(Exec == 1 && Drift == 0 && PickRolls == 1 && DamageRolls == 1 && DamageEvents == 1 && TotalDealt == 1 && LastPool == 2 && LastRolled == 1 && w1.Health == h1 - 1 && w0.Health == h0 && ctx.RandomNumbersIndex - r0 == 2 && ctx.EffectChain == BattleContext.MaxEffectChain - 1,
                "EDGE.effectChain7(oneBelowMax).executesOnce.dmg1.rngDelta2.chainRestoredTo7(pairedIncrementFinallyDecrement)", "chainAfter=" + ctx.EffectChain + " w0=" + h0 + "->" + w0.Health + " w1=" + h1 + "->" + w1.Health + " rngDelta=" + (ctx.RandomNumbersIndex - r0) + " " + Last() + " " + Counters());
        }
        ResetMine();
    }

    static void EdgeMultipleDeathsSameContext(OwnerAssertReporter R, List<CardDef> pool)
    {
        // 同一 ctx 两张真 GOF（A=GOF66 P0 slot5，B=GOF58 P0 slot6；A 死时 B 左补到 slot5）先后各自死亡：每张各认领一次、各一次伤害事件，互不覆盖/不吞。
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 530); var a = PlaceReady(ctx, 0, 5, Get(pool, "GOF66")); var b = PlaceReady(ctx, 0, 6, Get(pool, "GOF58"));
        if (a == null || b == null) { R.Ok(false, "EDGE.multiDeaths.fixture", "null"); return; }
        var w0 = ctx.Players[0].Warlord; var w1 = ctx.Players[1].Warlord; int h0 = w0.Health, h1 = w1.Health, r0 = ctx.RandomNumbersIndex;
        // A 死：池 q0 [P0督军(s4) idx0, B(s5) idx1] q1 [P1督军 idx2] N=3；v0=0→P0督军；v1=0→伤1。P0督军 h0→h0-1。
        ArmRng(ctx, 0, 0);
        Kill(ctx, a);
        bool firstOk = Exec == 1 && DamageEvents == 1 && TotalDealt == 1 && LastPool == 3 && LastSeat == 0 && LastSlot == BoardSpec.WarlordSlot && LastRolled == 1 && w0.Health == h0 - 1 && w1.Health == h1 && OnBoard(ctx, b);
        // B 死：池 q0 [P0督军] q1 [P1督军] N=2；v0=1→P1督军；v1=1→伤2。P1督军 h1→h1-2。
        int rMid = ctx.RandomNumbersIndex;
        ArmRng(ctx, 1, 1);
        Kill(ctx, b);
        bool ok = firstOk && !OnBoard(ctx, a) && !OnBoard(ctx, b) && Exec == 2 && Drift == 0 && PickRolls == 2 && DamageRolls == 2 && DamageEvents == 2 && TotalDealt == 3 && ctx.RandomNumbersIndex - rMid == 2
            && LastPool == 2 && LastSeat == 1 && LastSlot == BoardSpec.WarlordSlot && LastRolled == 2 && LastDealt == 2 && w0.Health == h0 - 1 && w1.Health == h1 - 2 && !w0.Has("fast") && !w1.Has("fast") && ctx.ActionQueue.Count == 0;
        R.Ok(ok, "EDGE.multipleDeathsSameCtx.twoRealGOFeachBlastsOnce.statsAccumulate.exec2.dmgEvents2.dealt1+2.finalW0-1.W1-2", "afterA: exec1=" + firstOk + " afterB: w0=" + h0 + "->" + w0.Health + " w1=" + h1 + "->" + w1.Health + " rngDeltaB=" + (ctx.RandomNumbersIndex - rMid) + " " + Last() + " " + Counters());
        ResetMine();
    }

    // ==================================================================================================
    //  DRIFT.truth：整卡自动矩阵（GOF66 单行 / GOF95 三行含兄弟 / GOF3 两行含 Backlash）+ 手工结构漂移真死亡回落
    // ==================================================================================================
    static void DriftTruthMatrix(OwnerAssertReporter R, List<CardDef> pool, string id, string label)
    {
        var card = Get(pool, id);
        if (card == null) { R.Ok(false, "DRIFT.truthMatrix." + label + ".fixture", "card missing"); return; }
        ResetMine();
        int before = Drift;
        var bad = OwnerDriftMatrix.Run(id, delegate { return RuleCore.StructuredUnstable81OwnsForTest(card); });
        int drifts = Drift - before;
        R.Ok(bad != null && bad.Count == 0 && drifts > 0, "DRIFT.truthMatrix." + label + ".everyLeafMutationRejected(wholeCardCanonical)", "bad=" + (bad == null ? -1 : bad.Count) + " " + OwnerDriftMatrix.Join(bad) + " driftRejects=" + drifts);
        ResetMine();
        bool restored = RuleCore.StructuredUnstable81OwnsForTest(card);
        R.Ok(restored && Exec == 0 && DamageEvents == 0 && PickRolls == 0 && DamageRolls == 0 && Drift == 0, "DRIFT.truthMatrix." + label + ".restored.ownedAgain.zeroCounters", "restored=" + restored + " " + Counters());
    }

    static void DriftTruthCase(OwnerAssertReporter R, List<CardDef> pool, string originalTruth, string cardId, string what, Action<CardAbilitiesTruth.CardDto> mutate, int seed, bool exactLegacy = true)
    {
        bool mutated = false, clean = true; string thrown = ""; bool owns = true; int driftAfterProbe = 0; bool fallback = false; string detail = "";
        try
        {
            var tc = CardAbilitiesTruth.Find(cardId);
            if (tc == null) { R.Ok(false, "DRIFT.truth[" + what + "].fixture", "truth missing " + cardId); return; }
            mutate(tc); mutated = true;
            ResetMine();
            var card = Get(pool, cardId);
            owns = card != null && RuleCore.StructuredUnstable81OwnsForTest(card);
            driftAfterProbe = Drift;
            BattleContext ctx = null; UnitState u = null; int h0 = 0, h1 = 0, r0 = 0, ev0 = 0;
            try
            {
                ctx = Ctx(pool, seed); var w0 = ctx.Players[0].Warlord; var w1 = ctx.Players[1].Warlord; h0 = w0.Health; h1 = w1.Health;
                u = PlaceReady(ctx, 0, 5, card); ArmRng(ctx, 0, 2); ev0 = ctx.Events.Count; r0 = ctx.RandomNumbersIndex;
                Kill(ctx, u);
                bool oldUnstable = LogIdx(ctx, ev0, "不稳定：") >= ev0 && LogIdx(ctx, ev0, "（随机自爆）") >= ev0 && CountLogs(ctx, ev0, "结构化Unstable81") == 0;
                if (exactLegacy)
                    fallback = !OnBoard(ctx, u) && oldUnstable && WarlordHp(ctx, 0) == h0 - 3 && WarlordHp(ctx, 1) == h1 && ctx.RandomNumbersIndex - r0 == 2;
                else
                    // GOF3 还有兄弟 Backlash 行：旧路照旧先反噬（自己掷骰/打敌方全体），Unstable 仍旧算法 ⇒ 只钉「旧 Backlash 日志在 + 旧 Unstable 日志为旧文案 + 本 owner 零计数」，不钉具体掉血。
                    fallback = !OnBoard(ctx, u) && oldUnstable && LogIdx(ctx, ev0, "触发 BACKLASH") >= ev0;
                detail = "w0=" + h0 + "->" + WarlordHp(ctx, 0) + " w1=" + h1 + "->" + WarlordHp(ctx, 1) + " rngDelta=" + (ctx.RandomNumbersIndex - r0) + LogTail(ctx, ev0, 6);
            }
            catch (Exception e) { clean = false; thrown = " [entry threw " + e.GetType().Name + ": " + e.Message + "]"; }
            bool zero = Exec == 0 && Declined == 0 && EmptyPool == 0 && PickRolls == 0 && DamageRolls == 0 && DamageEvents == 0 && TotalDealt == 0;
            R.Ok(mutated && !owns && driftAfterProbe >= 1 && zero && clean && fallback,
                "DRIFT.truth[" + what + "].notOwned.driftRecorded.ownerCounters0.legacyFallbackOnce(dmg3.rngDelta2.oldLog)", "mutated=" + mutated + " owns=" + owns + " driftAfterProbe=" + driftAfterProbe + " clean=" + clean + " zero=" + zero + " fallback=" + fallback + " " + detail + " " + Counters() + thrown);
        }
        catch (Exception e) { R.Ok(false, "DRIFT.truth[" + what + "].exception", e.GetType().Name + ": " + e.Message); }
        finally { if (!string.IsNullOrEmpty(originalTruth)) { try { CardAbilitiesTruth.InstallFromJson(originalTruth); } catch { } } }
    }

    static void SectionTruthDrift(OwnerAssertReporter R, List<CardDef> pool, string originalTruth)
    {
        DriftTruthMatrix(R, pool, "GOF66", "GOF66.singleRow");
        DriftTruthMatrix(R, pool, "GOF95", "GOF95.siblingRallyRows");
        DriftTruthMatrix(R, pool, "GOF3", "GOF3.siblingBacklashRow");

        int seed = SeedBase + 600;
        DriftTruthCase(R, pool, originalTruth, "GOF66", "GOF66.name→Not Rokkit Boy", delegate (CardAbilitiesTruth.CardDto t) { t.name = "Not Rokkit Boy"; }, ++seed);
        DriftTruthCase(R, pool, originalTruth, "GOF66", "GOF66.cardType0→10", delegate (CardAbilitiesTruth.CardDto t) { t.cardType = 10; }, ++seed);
        DriftTruthCase(R, pool, originalTruth, "GOF66", "GOF66.hasActiveAbility0→1", delegate (CardAbilitiesTruth.CardDto t) { t.hasActiveAbility = 1; }, ++seed);
        DriftTruthCase(R, pool, originalTruth, "GOF66", "GOF66.activeAbility.logic injected(ca10)", delegate (CardAbilitiesTruth.CardDto t) { t.activeAbility = new CardAbilitiesTruth.ActiveAbilityDto { logic = new[] { new CardAbilitiesTruth.LogicDto { chosenAbility = 10 } } }; }, ++seed);
        DriftTruthCase(R, pool, originalTruth, "GOF66", "GOF66.abilities appended second trigger81", delegate (CardAbilitiesTruth.CardDto t) { var arr = new CardAbilitiesTruth.AbilityDto[t.abilities.Length + 1]; Array.Copy(t.abilities, arr, t.abilities.Length); arr[t.abilities.Length] = new CardAbilitiesTruth.AbilityDto { trigger = 81, abilityContext = 40, logic = new[] { new CardAbilitiesTruth.LogicDto { chosenAbility = 10 } } }; t.abilities = arr; }, ++seed);
        DriftTruthCase(R, pool, originalTruth, "GOF66", "GOF66.abilities empty array", delegate (CardAbilitiesTruth.CardDto t) { t.abilities = new CardAbilitiesTruth.AbilityDto[0]; }, ++seed);
        DriftTruthCase(R, pool, originalTruth, "GOF66", "GOF66.abilities null", delegate (CardAbilitiesTruth.CardDto t) { t.abilities = null; }, ++seed);
        DriftTruthCase(R, pool, originalTruth, "GOF66", "GOF66.logic duplicated(2x same row)", delegate (CardAbilitiesTruth.CardDto t) { var l = t.abilities[0].logic[0]; t.abilities[0].logic = new[] { l, l }; }, ++seed);
        DriftTruthCase(R, pool, originalTruth, "GOF66", "GOF66.logic empty array", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[0].logic = new CardAbilitiesTruth.LogicDto[0]; }, ++seed);
        DriftTruthCase(R, pool, originalTruth, "GOF66", "GOF66.logic[0]=null", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[0].logic[0] = null; }, ++seed);
        DriftTruthCase(R, pool, originalTruth, "GOF69", "GOF69.truthName hyphenated(=runtime display) rejects", delegate (CardAbilitiesTruth.CardDto t) { t.name = "Mega-Blasta Deffkopta"; }, ++seed);
        DriftTruthCase(R, pool, originalTruth, "GOF95", "GOF95.sibling ab1.logic[0].damage.maxDamage 4→5", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[1].logic[0].damage.maxDamage = 5; }, ++seed);
        DriftTruthCase(R, pool, originalTruth, "GOF3", "GOF3.sibling Backlash ab0.logic[0].damage.minDamage 1→2", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[0].logic[0].damage.minDamage = 2; }, ++seed, exactLegacy: false);

        ResetMine();
        bool back = true; for (int i = 0; i < ExpectedIds.Length; i++) { var c = Get(pool, ExpectedIds[i]); if (c == null || !RuleCore.StructuredUnstable81OwnsForTest(c)) back = false; }
        R.Ok(back && Drift == 0 && Exec == 0 && DamageEvents == 0, "DRIFT.truth.restored.all18OwnedAgain.zeroCounters", "back=" + back + " " + Counters());
    }

    // ==================================================================================================
    //  DRIFT.runtime：反射逐字段改实际 CardDef 投影对象 → 不认领/Drift/零计数/旧路接手
    // ==================================================================================================
    static bool TryMakeMutant(Type ft, object orig, out object mut)
    {
        mut = null;
        if (ft == typeof(int)) { int v = orig == null ? 0 : (int)orig; mut = v == 0 ? 1 : v + 1; return true; }
        if (ft == typeof(long)) { long v = orig == null ? 0L : (long)orig; mut = v + 1L; return true; }
        if (ft == typeof(bool)) { bool v = orig != null && (bool)orig; mut = !v; return true; }
        if (ft == typeof(string)) { string v = (string)orig; mut = string.IsNullOrEmpty(v) ? "B485_DRIFT" : v + "X"; return true; }
        if (ft == typeof(string[])) { mut = new[] { "B485_DRIFT" }; return true; }
        if (ft == typeof(int[])) { mut = new[] { 1 }; return true; }
        if (ft == typeof(CardDef.CountSetSpec) && orig == null) { mut = new CardDef.CountSetSpec(); return true; }
        return false;
    }

    /// <summary>改一个运行期投影字段 → 探针不认领且 Drift+1 → 真杀 GOF66：本 owner 计数全 0，旧 UnstableBlast 恰跑一次（受控 RNG：N=2 选 P0 督军、伤 3、旧日志无 owner 标记）→ 还原字段。</summary>
    static void CheckRuntimeDrift(OwnerAssertReporter R, List<CardDef> pool, string label, Action apply, Action restore, int seed)
    {
        bool owns = true, clean = true; int driftAfterProbe = 0; string thrown = ""; bool fallback = false; string detail = "";
        try
        {
            ResetMine();
            apply();
            var card = Get(pool, Gof66);
            owns = card != null && RuleCore.StructuredUnstable81OwnsForTest(card);
            driftAfterProbe = Drift;
            try
            {
                var ctx = Ctx(pool, seed); var w0 = ctx.Players[0].Warlord; var w1 = ctx.Players[1].Warlord; int h0 = w0.Health, h1 = w1.Health;
                var u = PlaceReady(ctx, 0, 5, card); ArmRng(ctx, 0, 2); int ev0 = ctx.Events.Count, r0 = ctx.RandomNumbersIndex;
                Kill(ctx, u);
                fallback = u != null && !OnBoard(ctx, u) && WarlordHp(ctx, 0) == h0 - 3 && WarlordHp(ctx, 1) == h1 && ctx.RandomNumbersIndex - r0 == 2
                    && LogIdx(ctx, ev0, "不稳定：") >= ev0 && LogIdx(ctx, ev0, "（随机自爆）") >= ev0 && CountLogs(ctx, ev0, "结构化Unstable81") == 0;
                detail = "w0=" + h0 + "->" + WarlordHp(ctx, 0) + " w1=" + h1 + "->" + WarlordHp(ctx, 1) + " rngDelta=" + (ctx.RandomNumbersIndex - r0) + LogTail(ctx, ev0, 5);
            }
            catch (Exception e) { clean = false; thrown = " [entry threw " + e.GetType().Name + ": " + e.Message + "]"; }
            bool zero = Exec == 0 && Declined == 0 && EmptyPool == 0 && PickRolls == 0 && DamageRolls == 0 && DamageEvents == 0 && TotalDealt == 0 && LastTargetName_IsNull();
            R.Ok(!owns && driftAfterProbe >= 1 && zero && clean && fallback, "DRIFT.runtime[" + label + "].notClaimed.driftRecorded.ownerCounters0.legacyFallbackOnce(dmg3.rngDelta2)", "owns=" + owns + " driftAfterProbe=" + driftAfterProbe + " clean=" + clean + " zero=" + zero + " fallback=" + fallback + " " + detail + " " + Counters() + thrown);
        }
        catch (Exception e) { R.Ok(false, "DRIFT.runtime[" + label + "].exception", e.GetType().Name + ": " + e.Message); }
        finally
        {
            try { restore(); } catch { R.Ok(false, "DRIFT.runtime[" + label + "].restoreFailed", ""); }
            ResetMine();
        }
    }

    static void RunFieldMatrix(OwnerAssertReporter R, List<CardDef> pool, string group, object target, HashSet<string> skip, int seed)
    {
        if (target == null) { R.Ok(false, "DRIFT.runtime[" + group + "].fixtureNull", ""); return; }
        var fields = target.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance);
        int cases = 0;
        for (int i = 0; i < fields.Length; i++)
        {
            var f = fields[i];
            if (skip != null && skip.Contains(f.Name)) continue;
            object orig = f.GetValue(target); object mut;
            if (!TryMakeMutant(f.FieldType, orig, out mut)) continue;
            var field = f; var node = target; var o = orig; var m = mut;
            CheckRuntimeDrift(R, pool, group + "." + f.Name, delegate { field.SetValue(node, m); }, delegate { field.SetValue(node, o); }, seed + cases);
            cases++;
        }
        R.Ok(cases > 0, "DRIFT.runtime[" + group + "].matrixCoverage.cases>0", "cases=" + cases);
    }

    static void SectionRuntimeDrift(OwnerAssertReporter R, List<CardDef> pool)
    {
        var card = Get(pool, Gof66);
        if (card == null) { R.Ok(false, "DRIFT.runtime.fixture.card", "null"); return; }
        int seed = SeedBase + 700;

        // 1) TriggerAbilityIndices[0]：逐字段（Ta/Fm/Mult 是普通卡未填 -1 哨兵，不读）；另测行数组结构。
        var rowsOrig = card.TriggerAbilityIndices;
        if (rowsOrig == null || rowsOrig.Length != 1 || rowsOrig[0] == null) { R.Ok(false, "DRIFT.runtime.fixture.rows", "missing"); return; }
        RunFieldMatrix(R, pool, "triggerAbilityIndices[0]", rowsOrig[0], new HashSet<string>(StringComparer.Ordinal) { "Ta", "Fm", "Mult" }, ++seed * 100);
        CheckRuntimeDrift(R, pool, "triggerAbilityIndices.emptyArray", delegate { card.AttachTriggerAbilityIndices(new CardDef.TriggerAbilityIndexSpec[0]); }, delegate { card.AttachTriggerAbilityIndices(rowsOrig); }, ++seed);
        var dupRows = new[] { rowsOrig[0], new CardDef.TriggerAbilityIndexSpec { Ab = 0, Lg = 0, Trigger = 81, TriggerValue = 0, Ca = 10, Ta = -1, Pa = 0, Fm = -1, Mult = -1 } };
        CheckRuntimeDrift(R, pool, "triggerAbilityIndices.duplicateSecondTrigger81Row", delegate { card.AttachTriggerAbilityIndices(dupRows); }, delegate { card.AttachTriggerAbilityIndices(rowsOrig); }, ++seed);

        // 2) abilityTargetCriteria(0,0) CountSetSpec 逐字段（含 PlayerTurn 哨兵 -1、两数组）
        var crit = card.AbilityTargetCriteriaAt(0, 0);
        RunFieldMatrix(R, pool, "abilityTargetCriteria(0,0)", crit, null, ++seed * 100);

        // 3) 条件行 (ab0,lg0,role=target)：逐字段（Name 只给人看，不读）；另加集合/新行结构
        CardDef.ConditionSpec cs;
        if (!card.TryGetCondition(0, 0, "target", out cs) || cs == null) { R.Ok(false, "DRIFT.runtime.fixture.condition", "missing"); return; }
        RunFieldMatrix(R, pool, "condition(0,0,target)", cs, new HashSet<string>(StringComparer.Ordinal) { "Name" }, ++seed * 100);

        // 4) abilityDamage(0,0) 逐字段（Ab/Lg 也核：改了只是查不到行 ⇒ 拒）
        var rd = card.AbilityDamageAt(0, 0);
        if (rd == null) { R.Ok(false, "DRIFT.runtime.fixture.damage", "null"); return; }
        RunFieldMatrix(R, pool, "abilityDamage(0,0)", rd, null, ++seed * 100);

        // 5) abilityBuffs[0] 逐字段（跳过 handBuff 专用哨兵：at=buffEffect 行不读）
        var buffs = CardDatabase.AbilityBuffsOf(card);
        if (buffs == null || buffs.Count != 1 || buffs[0] == null) { R.Ok(false, "DRIFT.runtime.fixture.buffs", "missing"); return; }
        RunFieldMatrix(R, pool, "abilityBuffs[0]", buffs[0], new HashSet<string>(StringComparer.Ordinal) { "PlayersAffected", "LimitedUses", "NumberOfUses", "Criteria" }, ++seed * 100);

        // 6) 卡面身份假件（同 id，形态不符 ⇒ 不认领、只记 Drift、零执行计数）
        ResetMine();
        var badCost = new CardDef(Gof66, "Rokkit Boy", "unit", "", "common", "Goff", 99, 3, 5, 5);
        bool ownsBadCost = RuleCore.StructuredUnstable81OwnsForTest(badCost);
        R.Ok(!ownsBadCost && Drift >= 1 && Exec == 0 && DamageEvents == 0 && PickRolls == 0 && DamageRolls == 0, "DRIFT.runtime.card.cost99.notOwned.driftRecorded.zeroExecCounters", "owns=" + ownsBadCost + " cost=" + badCost.Cost + " " + Counters());
        ResetMine();
        var badName = new CardDef(Gof66, "Wrong Name", "unit", "", "common", "Goff", 4, 3, 5, 5);
        bool ownsBadName = RuleCore.StructuredUnstable81OwnsForTest(badName);
        R.Ok(!ownsBadName && Drift >= 1 && Exec == 0 && DamageEvents == 0, "DRIFT.runtime.card.nameDrift.notOwned.driftRecorded.zeroExecCounters", "owns=" + ownsBadName + " name=" + badName.Name + " " + Counters());
        ResetMine();
        var badFaction = new CardDef(Gof66, "Rokkit Boy", "unit", "", "common", "Test", 4, 3, 5, 5);
        bool ownsBadFaction = RuleCore.StructuredUnstable81OwnsForTest(badFaction);
        R.Ok(!ownsBadFaction && Drift >= 1 && Exec == 0 && DamageEvents == 0, "DRIFT.runtime.card.factionTest.notOwned.driftRecorded.zeroExecCounters", "owns=" + ownsBadFaction + " faction=" + badFaction.Faction + " " + Counters());
        ResetMine();
        var badType = new CardDef(Gof66, "Rokkit Boy", "tactic", "", "common", "Goff", 4, 0, 0, 0);
        bool ownsBadType = RuleCore.StructuredUnstable81OwnsForTest(badType);
        R.Ok(!ownsBadType && Drift >= 1 && Exec == 0 && DamageEvents == 0, "DRIFT.runtime.card.tacticNotUnit.notOwned.driftRecorded.zeroExecCounters", "owns=" + ownsBadType + " isUnit=" + badType.IsUnit + " cardType=" + badType.CardType + " " + Counters());
        ResetMine();
        var bad69Name = new CardDef("GOF69", "Mega Blasta Deffkopta", "unit", "", "common", "Goff", 7, 4, 8, 5);
        bool ownsBad69 = RuleCore.StructuredUnstable81OwnsForTest(bad69Name);
        R.Ok(!ownsBad69 && Drift >= 1 && Exec == 0 && DamageEvents == 0, "DRIFT.runtime.card.GOF69.truthNameWithoutHyphenAsRuntimeName.notOwned.driftRecorded", "owns=" + ownsBad69 + " name=" + bad69Name.Name + " " + Counters());

        // 7) 全部还原后 GOF66 仍被认领且能真实执行一次（无残留）
        ResetMine();
        bool back = RuleCore.StructuredUnstable81OwnsForTest(card);
        var ctx2 = Ctx(pool, SeedBase + 798); var victim = PlaceReady(ctx2, 0, 5, card); int h0b = WarlordHp(ctx2, 0), h1b = WarlordHp(ctx2, 1);
        ArmRng(ctx2, 1, 1); Kill(ctx2, victim);
        R.Ok(back && Drift == 0 && Exec == 1 && DamageEvents == 1 && TotalDealt == 2 && WarlordHp(ctx2, 1) == h1b - 2 && WarlordHp(ctx2, 0) == h0b, "DRIFT.runtime.restored.GOF66.ownedAgain.realDeathExecutesOnce(dmg2)", "back=" + back + " w0=" + h0b + "->" + WarlordHp(ctx2, 0) + " w1=" + h1b + "->" + WarlordHp(ctx2, 1) + " " + Counters());
        ResetMine();
    }

    // ==================================================================================================
    //  REGRESS：W58 D5 次序（真 GOF3 + 真 DeclareAttack）；「不稳定：」由本 owner 真实日志发出，Backlash 仍走旧路
    // ==================================================================================================
    static void SectionRegressD5(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 900);
        var thumper = FakeUnit("B485_D5_THUMPER", 8, 20);
        var attacker = PlaceReady(ctx, 0, 3, thumper);
        var squigDef = Get(pool, "GOF3");
        var squig = PlaceReady(ctx, 1, 5, squigDef);
        if (attacker == null || squig == null) { R.Ok(false, "REGRESS.D5.fixture", "null attacker/squig"); return; }
        int ev0 = ctx.Events.Count; int h0 = WarlordHp(ctx, 0), h1 = WarlordHp(ctx, 1);
        int code = RuleCore.DeclareAttack(ctx, 0, 3, 1, 5);
        RuleCore.PumpActionQueues(ctx);
        bool dead = !OnBoard(ctx, squig) && squig.Health <= 0;
        R.Ok(code == RuleCodes.OK && dead, "REGRESS.D5.realDeclareAttackKillsRealGOF3(BombSquig)", "code=" + code + " squigHp=" + squig.Health + " onBoard=" + OnBoard(ctx, squig) + LogTail(ctx, ev0, 10));
        int back = LogIdx(ctx, ev0, "触发 BACKLASH"); int unst = LogIdx(ctx, ev0, "不稳定："); int ownerMark = LogIdx(ctx, ev0, "结构化Unstable81·GOF3");
        R.Ok(back >= ev0 && unst >= ev0 && back < unst, "REGRESS.D5.backlash80LogStrictlyBeforeUnstable81Log", "backIdx=" + back + " unstIdx=" + unst + " from=" + ev0 + LogTail(ctx, ev0, 14));
        R.Ok(ownerMark >= ev0 && CountLogs(ctx, ev0, "不稳定：") == 1 && LogIdx(ctx, ev0, "随机自爆") >= ev0, "REGRESS.D5.unstableLogIsOwnerRealEvent(oneUnstableLogWithOwnerMarker)", "ownerMarkIdx=" + ownerMark + " unstCount=" + CountLogs(ctx, ev0, "不稳定：") + LogTail(ctx, ev0, 14));
        R.Ok(Exec == 1 && Drift == 0 && Declined == 0 && EmptyPool == 0 && DamageEvents == 1 && DamageRolls == 1 && PickRolls == 1 && TotalDealt >= 1 && TotalDealt <= 3 && LastPool == 3 && ctx.ActionQueue.Count == 0 && ctx.EffectChain == 0,
            "REGRESS.D5.ownerClaimsGOF3UnstableOnce.oneHurtEvent.backlashNotOwnedByThisOwner.chain0", Counters() + " " + Last() + " w0=" + h0 + "->" + WarlordHp(ctx, 0) + " w1=" + h1 + "->" + WarlordHp(ctx, 1));
        ResetMine();
    }

    // ==================================================================================================
    //  入口
    // ==================================================================================================
    public static void Run()
    {
        var R = new OwnerAssertReporter(Tag);
        string originalTruth = null;
        try
        {
            var pool = CardDatabase.Load();
            CardAbilitiesTruth.WarmUp();
            R.Ok(pool != null && pool.Count >= 1142, "host.pool.loaded", "pool=" + (pool == null ? -1 : pool.Count));
            R.Ok(CardAbilitiesTruth.IsLoaded && CardAbilitiesTruth.Count >= 1351, "host.truth.loaded", "count=" + CardAbilitiesTruth.Count);
            var raw = Resources.Load<TextAsset>("cards_truth");
            originalTruth = raw != null ? raw.text : null;
            R.Ok(!string.IsNullOrEmpty(originalTruth), "host.truth.rawText.loaded", "len=" + (originalTruth == null ? -1 : originalTruth.Length));
            if (pool == null || pool.Count == 0 || string.IsNullOrEmpty(originalTruth)) { R.Finish(); return; }

            R.Section("DATA", delegate { SectionData(R, pool); });
            R.Section("POS_BASIC", delegate { PosBasic(R, pool); });
            R.Section("POS_TARGET_CATEGORIES", delegate { PosTargetCategories(R, pool); });
            R.Section("POS_DAMAGE_BOUNDARIES", delegate { PosDamageBoundaries(R, pool); });
            R.Section("POS_RNG_ORDER_COUNTS", delegate { PosRngOrderAndCounts(R, pool); });
            R.Section("POS_ALL18", delegate { PosAll18RealCards(R, pool); });
            R.Section("NEG_SYNTHETIC_OLD_PATH", delegate { NegSyntheticNonWhitelist(R, pool); });
            R.Section("NEG_WHITELIST_ID_RUNTIME_CARD_DRIFT", delegate { NegWhitelistedIdRuntimeCardDriftFallsBack(R, pool); });
            R.Section("NEG_DYING_EXCLUDED", delegate { NegDyingExcludedAndVictimNotSelf(R, pool); });
            R.Section("NEG_SIBLINGS", delegate { NegSiblingRowsNotOwned(R, pool); });
            R.Section("EDGE_FULL_BOARD", delegate { EdgeFullBoard(R, pool); });
            R.Section("EDGE_CHAIN", delegate { EdgeChainRealCards(R, pool); });
            R.Section("EDGE_EFFECT_CHAIN", delegate { EdgeEffectChainBoundary(R, pool); });
            R.Section("EDGE_MULTI_DEATHS", delegate { EdgeMultipleDeathsSameContext(R, pool); });
            R.Section("DRIFT_TRUTH", delegate { SectionTruthDrift(R, pool, originalTruth); });
            R.Section("DRIFT_RUNTIME", delegate { SectionRuntimeDrift(R, pool); });
            R.Section("REGRESS_D5", delegate { SectionRegressD5(R, pool); });
        }
        catch (Exception e)
        {
            R.Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
        }
        finally
        {
            if (!string.IsNullOrEmpty(originalTruth)) { try { CardAbilitiesTruth.InstallFromJson(originalTruth); } catch { } }
            ResetMine();
        }
        R.Finish();
    }
}
