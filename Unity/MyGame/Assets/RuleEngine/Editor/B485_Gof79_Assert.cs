// B485_Gof79_Assert.cs — 会话485 · B485-GOF79「GOF79 Beast Snagga Boy · trigger0 ThisCardPlayed(Rally) + boardCriteria(己方 Beast≥1) → ca40 buffSelf 永久近战+1」Editor 行为断言
//
// 由 wf_rulecard.py v0.7.0 scaffold 的断言骨架扩写；报告器/自动漂移矩阵用会话485公共件 OwnerAssertReporter / OwnerDriftMatrix。
// 口径：
//   · DATA：白名单仅 GOF79 / 快照 canon / live truth 与运行期 cards_engine 投影；非白名单不认领且不记漂移；既有 owner 不认领本卡。
//   · POS：真卡池 CardDatabase.Load() + 真 RuleCore.NewBattle/BeginTurn(NewBattle 本身已起手)+真 RuleCore.PlayCard→FireTriggerOnBoard(rally)→…→本 owner；读真实 UnitState（Attack/RangedAttack/Health/Armor/StatMods）· 真随机游标 ctx.RandomNumbersIndex · 真信号 EvtKind.Trigger。
//   · NEG/EDGE：无 Beast / 仅非 Beast / 仅敌方 Beast / Beast 督军(includeHero=0) / Beast 残骸(includeRemnants=0) / 多 Beast 只 +1 / 跨回合永久 / 重复触发叠加(doNotStack=0) / 非追溯光环 / 非本卡不触发 / 异关键词通道不认领。
//     ⚠️ 上游既有 ActionPump.EnqueueAbility 的通用 ability 级闸（ActionPump.cs:430-535 `AbilityLevelCriteriaAllows`）也会先按运行期投影判 boardCriteria：Reject 时它根本不入队 ⇒ 真实 PlayCard 负例里本 owner 计数为 0（未轮到）。
//        本文件另用公开自检口 `StructuredGof79TryExecuteKeywordForTest` 直调同一生产执行体，单独证明 **本 owner 自己的三态**（Reject ⇒ 认领 fired=0 / executions+1 / declined+1 / 旧正文不补跑）。
//   · DRIFT.truth：OwnerDriftMatrix.Run("GOF79", …) 反射突变 live truth abilities 全部数值/字符串叶子 → 逐个期望不认领；另手写 7 个数组/卡级结构漂移，真实 PlayCard 断言不认领、本 owner 计数全 0、旧路原样接手仍 +1 不抛。
//   · DRIFT.runtime：反射逐个改运行期投影对象字段（TriggerAbilityIndexSpec / CountSetSpec(logic targetCriteria) / ConditionSpec / CountSetSpec(count) / AbilityBuffSpec / AbilityDamageSpec）+ 行数结构 + 卡面假件；
//        逐项断言不认领、DriftRejects>0、真实 PlayCard 后本 owner executions/applied/declined 全 0、旧路接手不抛（条件类投影被改时旧上游闸可能放行(+1→4)或拒绝(3)，两者都是旧路行为，如实记录）。
//   · REGRESS：GOF89/GatedTrait R1 仍认领自己的 rally 行；本 owner 正例时邻近 owner 计数 0；非白名单 GOF86 真实打出不触本 owner。
// 只读产品/Resource/truth；不改任何既有断言。⛔ 离屏绿不是验收（Unity Editor L1/Player 权威）。
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using RuleEngine;
using UnityEngine;

public static class B485_Gof79_Assert
{
    const string CardId = "GOF79";
    const string BeastId = "GOF86";      // Unleashed Tramplasquig · real pool unit · keyword=35 Beast · Stomp only
    const string Beast2Id = "GOF91";     // Beastboss on Squigosaur · real pool Beast
    const string NonBeastId = "GOF82";   // Beast Snagga Nob · real pool Infantry(keyword5) 名字含 Beast 词但不是 Beast keyword
    const string CanonAb = "boardCriteria=countCriteria=friendlyUnits=1;includeMinions=1;keywordFilter=35;targetsAffected=10;playerTurn=10;referenceValue=1;triggerIf=2";
    const string CanonLg = "buff=buffType=1;meleeAttackChange=1;chosenAbility=40;targetCriteria=targetsAffected=20";
    const int SeedBase = 48500;

    // ── 自有计数读数 ──
    static int Exec { get { return RuleCore.StructuredGof79ExecutionsForTest; } }
    static int Applied { get { return RuleCore.StructuredGof79AppliedForTest; } }
    static int Declined { get { return RuleCore.StructuredGof79DeclinedForTest; } }
    static int Drift { get { return RuleCore.StructuredGof79DriftRejectsForTest; } }
    static string Counters() { return "exec=" + Exec + " applied=" + Applied + " declined=" + Declined + " drift=" + Drift; }
    static void ResetMine() { RuleCore.ResetStructuredGof79ForTest(); }
    static void ResetOthers()
    {
        try { RuleCore.ResetStructuredGatedTraitForTest(); } catch { }
        try { RuleCore.ResetStructuredGatedTraitR2ForTest(); } catch { }
        try { RuleCore.ResetStructuredRally97ForTest(); } catch { }
        try { RuleCore.ResetStructuredStatCostBuffForTest(); } catch { }
        try { RuleCore.ResetStructuredTimedStatBuffForTest(); } catch { }
    }
    static bool OthersZero()
    {
        return RuleCore.StructuredGatedTraitExecutionsForTest == 0 && RuleCore.StructuredGatedTraitR2ExecutionsForTest == 0
            && RuleCore.StructuredRally97ExecutionsForTest == 0 && RuleCore.StructuredStatCostBuffExecutionsForTest == 0
            && RuleCore.StructuredTimedStatBuffExecutionsForTest == 0;
    }

    // ── 夹具（同 B477/B481/B482/B483 已实跑口径）──
    static CardDef Get(List<CardDef> pool, string id)
    {
        if (pool == null) return null;
        for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].Id == id) return pool[i];
        return null;
    }
    static CardDef Pad(int p, int i) { return new CardDef("B485_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0); }
    static CardDef Hero(string id)
    {
        return new CardDef(id, id, "hero", "", null, "Goff", 0, 0, 30, 0, null, subtype: "Warlord");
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
    /// <summary>把一张真卡作为已在场单位摆上棋盘（不经 PlayCard ⇒ 不触发部署/Rally）。</summary>
    static UnitState PlaceReady(BattleContext ctx, int p, int slot, CardDef card)
    {
        if (ctx == null || card == null || !BoardSpec.IsValid(slot) || slot == BoardSpec.WarlordSlot || ctx.Players[p].Board[slot] != null) return null;
        var u = new UnitState(ctx.NewInstance(card), false) { Exhausted = false };
        u.DeployedTurn = ctx.Turn; u.PlayOrder = ctx.TakePlayOrder(); u.SetOwnerSeat(p);
        ctx.Players[p].Board[slot] = u;
        return u;
    }
    static int FreePlaySlot(PlayerState ps)
    {
        int[] order = { 5, 6, 7, 8, 3, 2, 1, 0 };
        for (int i = 0; i < order.Length; i++) if (ps.Board[order[i]] == null) return order[i];
        return -1;
    }
    /// <summary>真实从手牌打出：入合法空槽 → RuleCore.PlayCard → PumpActionQueues；返回落地的 UnitState（同一实例）。</summary>
    static UnitState PlayUnit(BattleContext ctx, int p, CardDef card, out int code, out int landed)
    {
        code = -99; landed = -1;
        if (ctx == null || card == null) return null;
        var ps = ctx.Players[p];
        var inst = ctx.NewInstance(card); ps.Hand.Add(inst);
        int slot = FreePlaySlot(ps);
        code = RuleCore.PlayCard(ctx, p, ps.Hand.Count - 1, slot, out landed);
        RuleCore.PumpActionQueues(ctx);
        if (landed >= 0 && BoardSpec.IsValid(landed) && ps.Board[landed] != null && ReferenceEquals(ps.Board[landed].Instance, inst)) return ps.Board[landed];
        return null;
    }
    static void EndAndPump(BattleContext ctx) { RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx); }
    static void BeginAndPump(BattleContext ctx) { RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx); }

    // ── 只读读数 ──
    static string Ds(UnitState u)
    {
        return u == null ? "null" : (u.Name + "{" + u.Attack + "/" + u.RangedAttack + "/" + u.Armor + "/" + u.Health + "/" + u.MaxHealth + " mods=" + u.StatMods.Count + " alive=" + u.IsAlive + " rem=" + u.IsRemnant + "}");
    }
    /// <summary>统计 attrs=="attack" ∧ Value==value ∧ BuffType==1 ∧ extrinsic=false ∧ 非覆盖(IsSet=false) 的 StatMod 条数。</summary>
    static int AttackMods(UnitState u, int value)
    {
        if (u == null) return -1;
        int n = 0;
        for (int i = 0; i < u.StatMods.Count; i++)
        {
            var m = u.StatMods[i];
            if (m != null && m.Attr == "attack" && m.Value == value && m.BuffType == 1 && !m.Extrinsic && !m.IsSet) n++;
        }
        return n;
    }
    static int CountTriggers(BattleContext ctx, string keyword)
    {
        int n = 0;
        for (int i = 0; i < ctx.Signals.Count; i++)
        {
            var e = ctx.Signals[i];
            if (e != null && e.Kind == EvtKind.Trigger && string.Equals(e.Keyword, keyword, StringComparison.OrdinalIgnoreCase)) n++;
        }
        return n;
    }
    static bool BaseStats(UnitState u, int atk, int rng, int hp, int armour)
    {
        return u != null && u.IsAlive && u.Attack == atk && u.RangedAttack == rng && u.Health == hp && u.MaxHealth == hp && u.Armor == armour;
    }

    // ==================================================================================================
    //  DATA
    // ==================================================================================================
    static void SectionData(OwnerAssertReporter R, List<CardDef> pool)
    {
        var snaps = RuleCore.StructuredGof79SnapshotsForTest();
        var ids = RuleCore.StructuredGof79IdsForTest();
        R.Ok(snaps != null && snaps.Length == 1 && RuleCore.StructuredGof79CountForTest == 1 && ids != null && ids.Length == 1 && ids[0] == CardId, "DATA.whitelist.singleRowOnlyGOF79", "rows=" + (snaps == null ? -1 : snaps.Length));
        if (snaps == null || snaps.Length != 1) return;
        var s = snaps[0];
        R.Ok(s.CardId == CardId && s.Name == "Beast Snagga Boy" && s.KeywordChannel == "rally", "DATA.snapshot.identity", s.CardId + "/" + s.Name + "/" + s.KeywordChannel);
        R.Ok(s.Cost == 2 && s.CardType == 0 && s.TriggerNumber == 0 && s.Ca == 40 && s.Ta == 20 && s.Melee == 1, "DATA.snapshot.loadout", "cost=" + s.Cost + " cardType=" + s.CardType + " trig=" + s.TriggerNumber + " ca=" + s.Ca + " ta=" + s.Ta + " melee=" + s.Melee);
        R.Ok(s.BoardPlayerTurn == 10 && s.BoardTriggerIf == 2 && s.BoardReferenceValue == 1 && s.CountTargetsAffected == 10 && s.CountFriendlyUnits == 1 && s.CountIncludeMinions == 1 && s.CountKeywordFilter == 35, "DATA.snapshot.boardCountShape", "playerTurn=" + s.BoardPlayerTurn + " triggerIf=" + s.BoardTriggerIf + " ref=" + s.BoardReferenceValue + " ta=" + s.CountTargetsAffected + " friendly=" + s.CountFriendlyUnits + " minions=" + s.CountIncludeMinions + " kw=" + s.CountKeywordFilter);
        R.Ok(s.TruthAbilityCanon == CanonAb, "DATA.snapshot.canonAbility", s.TruthAbilityCanon);
        R.Ok(s.TruthLogicCanon == CanonLg, "DATA.snapshot.canonLogic", s.TruthLogicCanon);

        var card = Get(pool, CardId);
        R.Ok(card != null && card.CardType == 0 && card.IsUnit && card.Cost == 2 && card.Name == "Beast Snagga Boy" && card.Targeted == 0 && card.KeywordId == 5, "DATA.live.runtimeCard.identity", card == null ? "null" : "cardType=" + card.CardType + " cost=" + card.Cost + " targeted=" + card.Targeted + " keywordId=" + card.KeywordId + " name=" + card.Name);
        var tc = CardAbilitiesTruth.Find(CardId);
        bool liveShape = tc != null && tc.cardType == 0 && tc.abilities != null && tc.abilities.Length == 1 && tc.abilities[0] != null
            && tc.abilities[0].trigger == 0 && tc.abilities[0].logic != null && tc.abilities[0].logic.Length == 1 && tc.abilities[0].logic[0] != null;
        R.Ok(liveShape, "DATA.liveTruth.singleAbilitySingleLogic.trigger0", liveShape ? "ca=" + tc.abilities[0].logic[0].chosenAbility : "shape-missing");
        if (liveShape)
        {
            var ab = tc.abilities[0]; var lg = ab.logic[0];
            var bc = ab.boardCriteria;
            bool boardOk = bc != null && bc.playerTurn == 10 && bc.countOptions == 0 && bc.triggerIf == 2 && bc.referenceValue == 1
                && bc.countCriteria != null && bc.countCriteria.targetsAffected == 10 && bc.countCriteria.friendlyUnits == 1 && bc.countCriteria.includeMinions == 1 && bc.countCriteria.keywordFilter == 35;
            R.Ok(boardOk, "DATA.liveTruth.boardCriteria.playerTurnSelf.countBeastMinionsGE1", boardOk ? "playerTurn=10 triggerIf=2 ref=1 count{ta10,friendly1,includeMinions1,keywordFilter35}" : "mismatch");
            bool logicOk = lg.chosenAbility == 40 && lg.playersAffected == 0 && lg.furtherMultiplier == 0 && lg.chanceOfHappening == 0 && lg.checkIfCasterInPlay == 0
                && lg.targetCriteria != null && lg.targetCriteria.targetsAffected == 20
                && lg.buff != null && lg.buff.buffType == 1 && lg.buff.meleeAttackChange == 1 && lg.buff.meleeAttackValueOptions == 0
                && lg.buff.untilEndOfTurn == 0 && lg.buff.untilPlayerTurnStart == 0 && lg.buff.untilEnemyTurnStart == 0 && lg.buff.untilFollowingPlayerTurnStart == 0 && lg.buff.untilNextAttack == 0 && lg.buff.doNotStack == 0 && lg.buff.extrinsic == 0;
            R.Ok(logicOk, "DATA.liveTruth.logic.ca40.buffType1.melee1.permanentNoFlags", logicOk ? "ca40 ta20 buffType1 melee+1 valueOptions0 until*=0 doNotStack0 extrinsic0" : "mismatch");
        }

        ResetMine(); ResetOthers();
        bool owns = card != null && RuleCore.StructuredGof79OwnsForTest(card);
        R.Ok(owns && Exec == 0 && Applied == 0 && Declined == 0 && Drift == 0, "DATA.shape.ownsGOF79.truthCanonAndRuntimeProjection.zeroExecCounters", Counters());
        R.Ok(OthersZero(), "DATA.shape.owningGOF79.touchesNoOtherOwnerCounters", "gt=" + RuleCore.StructuredGatedTraitExecutionsForTest + " rally97=" + RuleCore.StructuredRally97ExecutionsForTest + " scb=" + RuleCore.StructuredStatCostBuffExecutionsForTest);

        // 运行期投影直接读数（cards_engine v50）
        bool rowsOk = card != null && card.TriggerAbilityIndices != null && card.TriggerAbilityIndices.Length == 1;
        var row = rowsOk ? card.TriggerAbilityIndices[0] : null;
        rowsOk = rowsOk && row != null && row.Ab == 0 && row.Lg == 0 && row.Trigger == 0 && row.TriggerValue == 0 && row.Ca == 40 && row.Pa == 0;
        R.Ok(rowsOk, "DATA.runtime.triggerAbilityIndices.oneRow.ab0lg0trig0ca40pa0", row == null ? "missing" : "ab=" + row.Ab + " lg=" + row.Lg + " trig=" + row.Trigger + " tv=" + row.TriggerValue + " ca=" + row.Ca + " pa=" + row.Pa + " (Ta/Fm/Mult=" + row.Ta + "/" + row.Fm + "/" + row.Mult + " 哨兵未填,按坑15不读)");
        var crit = card == null ? null : card.AbilityTargetCriteriaAt(0, 0);
        R.Ok(crit != null && crit.TargetsAffected == 20 && crit.PlayerTurn == CardDef.CountSetSpec.Unknown && crit.FriendlyUnits == 0 && crit.EnemyUnits == 0 && crit.MaxTargets == 0, "DATA.runtime.abilityTargetCriteria(0,0).ta20SelfRestNeutral", crit == null ? "null" : "ta=" + crit.TargetsAffected + " playerTurn=" + crit.PlayerTurn + " friendly=" + crit.FriendlyUnits + " maxTargets=" + crit.MaxTargets);
        CardDef.ConditionSpec cs = null;
        bool hasCond = card != null && card.Conditions != null && card.Conditions.Count == 1 && card.TryGetCondition(0, -1, "count", out cs) && cs != null;
        R.Ok(hasCond && cs.Ability == 0 && cs.Logic == -1 && cs.Role == "count" && cs.Condition == 0 && !cs.Exclude && cs.CountOption == 0 && cs.StatOption == 2 && cs.ReferenceValue == 1, "DATA.runtime.unitConditions.roleCount.op2.ref1", hasCond ? "ab=" + cs.Ability + " lg=" + cs.Logic + " role=" + cs.Role + " cond=" + cs.Condition + " ex=" + cs.Exclude + " opt=" + cs.CountOption + " op=" + cs.StatOption + " ref=" + cs.ReferenceValue : "missing");
        var set = hasCond ? cs.CountSet : null;
        R.Ok(set != null && set.PlayerTurn == 10 && set.TargetsAffected == 10 && set.FriendlyUnits == 1 && set.IncludeMinions == 1 && set.KeywordFilter == 35 && set.IncludeHero == 0 && set.IncludeRemnants == 0 && set.EnemyUnits == 0 && set.MaxTargets == 0, "DATA.runtime.countSet.beastFriendlyMinionsOnly.selfTurn", set == null ? "null" : "playerTurn=" + set.PlayerTurn + " ta=" + set.TargetsAffected + " friendly=" + set.FriendlyUnits + " minions=" + set.IncludeMinions + " kw=" + set.KeywordFilter + " hero=" + set.IncludeHero + " remnants=" + set.IncludeRemnants + " enemy=" + set.EnemyUnits + " maxTargets=" + set.MaxTargets);
        var buffs = card == null ? null : CardDatabase.AbilityBuffsOf(card);
        var b0 = buffs != null && buffs.Count == 1 ? buffs[0] : null;
        R.Ok(b0 != null && b0.Ab == 0 && b0.Lg == 0 && !b0.IsHandBuff && b0.BuffType == 1 && b0.MeleeAttackChange == 1 && b0.MeleeAttackValueOptions == 0 && b0.RangeAttackChange == 0 && b0.ArmourChange == 0 && b0.HealthChange == 0 && b0.CostChange == 0 && b0.UntilEndOfTurn == 0 && b0.UntilPlayerTurnStart == 0 && b0.DoNotStack == 0 && b0.Extrinsic == 0, "DATA.runtime.abilityBuffs.oneAddStatsMelee1Permanent", b0 == null ? "missing" : "ab=" + b0.Ab + " lg=" + b0.Lg + " hand=" + b0.IsHandBuff + " type=" + b0.BuffType + " melee=" + b0.MeleeAttackChange + " vo=" + b0.MeleeAttackValueOptions + " untilEnd=" + b0.UntilEndOfTurn + " doNotStack=" + b0.DoNotStack);
        var rd = card == null ? null : card.AbilityDamageAt(0, 0);
        R.Ok(rd != null && rd.Min == 0 && rd.Max == 0 && rd.ValueOptions == 0 && rd.Type == 0, "DATA.runtime.abilityDamage(0,0).neutralZeros", rd == null ? "null" : "min=" + rd.Min + " max=" + rd.Max + " opt=" + rd.ValueOptions + " type=" + rd.Type);

        // 非白名单不认领（且不记 DriftRejects）
        ResetMine();
        string[] others = { BeastId, Beast2Id, NonBeastId, "GOF89", "GOF97", "GOF80" };
        int claimed = 0, drifted = 0;
        for (int i = 0; i < others.Length; i++)
        {
            var oc = Get(pool, others[i]);
            if (oc != null && RuleCore.StructuredGof79OwnsForTest(oc)) claimed++;
            if (Drift != 0) drifted++;
        }
        R.Ok(claimed == 0 && drifted == 0 && Exec == 0 && Applied == 0 && Declined == 0, "DATA.whitelist.nonWhitelistNotClaimed.noDriftCounter", "others=" + others.Length + " claimed=" + claimed + " driftedCases=" + drifted + " " + Counters());

        // 旧 owner 原谓词：都不认领 GOF79（⇒ 旧路文本解析是接线前的唯一处理；新 owner 不重复认领）
        bool anyOld = RuleCore.StructuredGatedTraitOwnsChannelForTest(card, "rally")
            || RuleCore.StructuredRally97OwnsKeywordForTest(card, "rally")
            || RuleCore.StructuredStatCostBuffOwnsKeywordForTest(card, "rally")
            || RuleCore.StructuredTimedStatBuffOwnsKeywordForTest(card, "rally")
            || RuleCore.StructuredTraitBuffOwnsKeywordForTest(card, "rally")
            || RuleCore.StructuredPilotOwnsKeywordForTest(card, "rally");
        R.Ok(!anyOld && Drift == 0, "DATA.legacyOwners.noneClaimsGOF79rally(noDoubleOwner)", "gatedTrait=" + RuleCore.StructuredGatedTraitOwnsChannelForTest(card, "rally") + " rally97=" + RuleCore.StructuredRally97OwnsKeywordForTest(card, "rally") + " scb=" + RuleCore.StructuredStatCostBuffOwnsKeywordForTest(card, "rally") + " pilot=" + RuleCore.StructuredPilotOwnsKeywordForTest(card, "rally"));
        ResetMine();
    }

    // ==================================================================================================
    //  POS（真 PlayCard / 真卡池 / 真随机游标）
    // ==================================================================================================
    static void PosWithBeast(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine(); ResetOthers();
        var card = Get(pool, CardId); var beastCard = Get(pool, BeastId); var nonBeastCard = Get(pool, NonBeastId);
        var ctx = Ctx(pool, SeedBase + 1);
        var beast = PlaceReady(ctx, 0, 5, beastCard);
        var nonBeast = PlaceReady(ctx, 0, 3, nonBeastCard);
        if (card == null || beast == null || nonBeast == null) { R.Ok(false, "POS.realPlayCard.withFriendlyBeast.fixture", "null card/beast/nonBeast"); return; }
        int w0Before = ctx.Players[0].Warlord.Health, w1Before = ctx.Players[1].Warlord.Health;
        int rng0 = ctx.RandomNumbersIndex; int ev0 = CountTriggers(ctx, "rally"); int e0 = ctx.Players[0].Energy;
        int code; int landed;
        var u = PlayUnit(ctx, 0, card, out code, out landed);
        int rngDelta = ctx.RandomNumbersIndex - rng0; int evDelta = CountTriggers(ctx, "rally") - ev0;
        bool stats = code == RuleCodes.OK && u != null && landed >= 0 && ReferenceEquals(ctx.Players[0].Board[landed], u) && BaseStats(u, 4, 1, 3, 0);
        R.Ok(stats, "POS.realPlayCard.withFriendlyBeast.attack3to4.ranged1.health3", "code=" + code + " landed=" + landed + " energy=" + e0 + "->" + ctx.Players[0].Energy + " u=" + Ds(u));
        R.Ok(u != null && AttackMods(u, 1) == 1 && u.StatMods.Count == 1, "POS.realPlayCard.statMod.attack+1.buffType1.permanentOnly", u == null ? "null" : "attackMods=" + AttackMods(u, 1) + " totalMods=" + u.StatMods.Count);
        R.Ok(BaseStats(beast, 4, 0, 5, 0) && AttackMods(beast, 1) == 0 && BaseStats(nonBeast, 4, 2, 4, 0) && AttackMods(nonBeast, 1) == 0, "POS.realPlayCard.otherFriendlyUnitsUntouched(selfOnly)", "beast=" + Ds(beast) + " nonBeast=" + Ds(nonBeast));
        R.Ok(ctx.Players[0].Warlord != null && ctx.Players[1].Warlord != null && ctx.Players[0].Warlord.Health == w0Before && ctx.Players[1].Warlord.Health == w1Before, "POS.realPlayCard.warlordsUntouched(healthBefore==after)", "p0w=" + w0Before + "->" + (ctx.Players[0].Warlord == null ? -1 : ctx.Players[0].Warlord.Health) + " p1w=" + w1Before + "->" + (ctx.Players[1].Warlord == null ? -1 : ctx.Players[1].Warlord.Health));
        R.Ok(rngDelta == 0 && evDelta == 1, "POS.realPlayCard.rng0.triggerSignalRallyOnce", "rngDelta=" + rngDelta + " rallySignals=" + evDelta);
        R.Ok(Exec == 1 && Applied == 1 && Declined == 0 && Drift == 0, "POS.realPlayCard.ownerClaimedOnce.exec1.applied1", Counters());
        R.Ok(OthersZero(), "POS.realPlayCard.otherOwnersNotTouched", "gt=" + RuleCore.StructuredGatedTraitExecutionsForTest + " rally97=" + RuleCore.StructuredRally97ExecutionsForTest + " scb=" + RuleCore.StructuredStatCostBuffExecutionsForTest + " tsb=" + RuleCore.StructuredTimedStatBuffExecutionsForTest);
    }

    static void PosSeat1(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var card = Get(pool, CardId); var beastCard = Get(pool, BeastId);
        var ctx = Ctx(pool, SeedBase + 2); ctx.Active = 1; ctx.Players[1].Energy = 20; ctx.Players[1].MaxEnergy = 20;
        var beast = PlaceReady(ctx, 1, 5, beastCard);
        if (card == null || beast == null) { R.Ok(false, "POS.seat1.fixture"); return; }
        int rng0 = ctx.RandomNumbersIndex; int code; int landed;
        var u = PlayUnit(ctx, 1, card, out code, out landed);
        R.Ok(code == RuleCodes.OK && u != null && BaseStats(u, 4, 1, 3, 0) && AttackMods(u, 1) == 1 && AttackMods(beast, 1) == 0 && BaseStats(beast, 4, 0, 5, 0) && ctx.RandomNumbersIndex == rng0, "POS.seat1.realPlayCardByP1.withOwnBeast.attack4.selfOnly.rng0", "code=" + code + " landed=" + landed + " u=" + Ds(u) + " beast=" + Ds(beast));
        R.Ok(Exec == 1 && Applied == 1 && Declined == 0 && Drift == 0, "POS.seat1.ownerSeatDerivedFromCarrier.exec1.applied1", Counters());
    }

    static void PosTwoCopies(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var card = Get(pool, CardId); var beastCard = Get(pool, BeastId);
        var ctx = Ctx(pool, SeedBase + 3);
        var beast = PlaceReady(ctx, 0, 5, beastCard);
        if (card == null || beast == null) { R.Ok(false, "POS.twoCopies.fixture"); return; }
        int rng0 = ctx.RandomNumbersIndex; int code1, landed1, code2, landed2;
        var u1 = PlayUnit(ctx, 0, card, out code1, out landed1);
        var u2 = PlayUnit(ctx, 0, card, out code2, out landed2);
        bool ok = code1 == RuleCodes.OK && code2 == RuleCodes.OK && u1 != null && u2 != null && !ReferenceEquals(u1, u2) && landed1 != landed2
            && BaseStats(u1, 4, 1, 3, 0) && BaseStats(u2, 4, 1, 3, 0) && AttackMods(u1, 1) == 1 && AttackMods(u2, 1) == 1 && ctx.RandomNumbersIndex == rng0;
        R.Ok(ok, "POS.twoCopiesSequential.eachSelfBuffTo4.onceEach(noCrossStack).rng0", "u1=" + Ds(u1) + " u2=" + Ds(u2) + " lands=" + landed1 + "/" + landed2 + " rngDelta=" + (ctx.RandomNumbersIndex - rng0));
        R.Ok(Exec == 2 && Applied == 2 && Declined == 0 && Drift == 0, "POS.twoCopies.exec2.applied2", Counters());
    }

    // ==================================================================================================
    //  NEG / EDGE（真实 PlayCard + 本 owner 三态直调）
    // ==================================================================================================
    /// <summary>真实 PlayCard 负例：终值必须无增益（attack3/无 attack StatMod），applied=0；上游闸拦(exec0)或本 owner 认领拒绝(exec1,declined1)二者之一，不允许半执行。</summary>
    static void ExpectRealRejected(OwnerAssertReporter R, string name, BattleContext ctx, CardDef card, UnitState carrierExpectedAtk3, int rng0)
    {
        int code; int landed;
        var u = PlayUnit(ctx, 0, card, out code, out landed);
        bool noBuff = code == RuleCodes.OK && u != null && BaseStats(u, 3, 1, 3, 0) && AttackMods(u, 1) == 0 && u.StatMods.Count == 0;
        bool countersValid = Applied == 0 && ((Exec == 0 && Declined == 0) || (Exec == 1 && Declined == 1));
        bool extra = carrierExpectedAtk3 == null || (BaseStats(carrierExpectedAtk3, 3, 1, 3, 0) && AttackMods(carrierExpectedAtk3, 1) == 0);
        R.Ok(noBuff && countersValid && extra && ctx.RandomNumbersIndex == rng0 && Drift == 0, name, "code=" + code + " landed=" + landed + " u=" + Ds(u) + " rngDelta=" + (ctx.RandomNumbersIndex - rng0) + " " + Counters() + (Exec == 0 ? " (upstream EnqueueAbility ability-gate rejected before owner)" : " (owner claimed Reject: declined1)"));
    }

    static void NegNoBeast(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var card = Get(pool, CardId); var ctx = Ctx(pool, SeedBase + 11);
        ExpectRealRejected(R, "NEG.noBeast.realPlayCard.attackStays3.noStatMod.applied0", ctx, card, null, ctx.RandomNumbersIndex);
    }

    static void NegFriendlyNonBeastOnly(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var card = Get(pool, CardId); var nbCard = Get(pool, NonBeastId); var ctx = Ctx(pool, SeedBase + 12);
        var nb = PlaceReady(ctx, 0, 5, nbCard);
        bool nbShape = nb != null && nb.Card.KeywordId == 5 && nb.Card.Type == "unit" && nb.Card.Name == "Beast Snagga Nob";
        R.Ok(nbShape, "NEG.fixture.friendlyGOF82.nameContainsBeastButkeywordInfantry5", nb == null ? "null" : "name=" + nb.Card.Name + " keywordId=" + nb.Card.KeywordId + " subtype=" + nb.Card.Subtype);
        ExpectRealRejected(R, "NEG.friendlyNonBeastOnly.realPlayCard.attackStays3", ctx, card, null, ctx.RandomNumbersIndex);
        R.Ok(nb != null && BaseStats(nb, 4, 2, 4, 0), "NEG.friendlyNonBeastOnly.bystanderUnchanged(4/2/4/4)", Ds(nb));
    }

    static void NegEnemyBeastOnly(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var card = Get(pool, CardId); var beastCard = Get(pool, BeastId); var ctx = Ctx(pool, SeedBase + 13);
        var enemyBeast = PlaceReady(ctx, 1, 5, beastCard);
        if (enemyBeast == null) { R.Ok(false, "NEG.enemyBeastOnly.fixture"); return; }
        ExpectRealRejected(R, "NEG.enemyBeastOnly(notFriendly).realPlayCard.attackStays3", ctx, card, null, ctx.RandomNumbersIndex);
        R.Ok(BaseStats(enemyBeast, 4, 0, 5, 0), "NEG.enemyBeastOnly.enemyBeastUntouched", Ds(enemyBeast));
    }

    static void EdgeBeastWarlordNotCounted(OwnerAssertReporter R, List<CardDef> pool)
    {
        var card = Get(pool, CardId);
        var beastHero = new CardDef("B485_HERO_BEAST", "BeastHero", "hero", "", null, "Goff", 0, 0, 30, 0, null, subtype: "Beast");
        beastHero.AttachKeywordId(35);
        var ctx = Ctx(pool, SeedBase + 14, beastHero);
        var w = ctx.Players[0].Warlord;
        bool fixture = w != null && w.Card.KeywordId == 35 && w.Card.Type == "hero";
        R.Ok(fixture, "EDGE.fixture.friendlyWarlordIsBeastKeyword35", w == null ? "null" : "type=" + w.Card.Type + " keywordId=" + w.Card.KeywordId + " subtype=" + w.Card.Subtype);
        ResetMine();
        ExpectRealRejected(R, "EDGE.beastWarlordOnly(includeHero0).realPlayCard.attackStays3", ctx, card, null, ctx.RandomNumbersIndex);

        // 本 owner 自己的三态：直接走同一生产执行体 ⇒ 认领但 Reject（fired0/exec1/declined1/applied0），旧路不补跑
        ResetMine();
        var ctx2 = Ctx(pool, SeedBase + 15, beastHero);
        var carrier = PlaceReady(ctx2, 0, 6, card);
        if (carrier == null) { R.Ok(false, "EDGE.beastWarlord.ownerTriState.fixture"); return; }
        bool handles = RuleCore.StructuredGof79HandlesKeywordForTest(ctx2, carrier, "rally", null);
        int fired;
        bool claimed = RuleCore.StructuredGof79TryExecuteKeywordForTest(ctx2, carrier, "rally", null, out fired);
        bool ok = handles && claimed && fired == 0 && BaseStats(carrier, 3, 1, 3, 0) && carrier.StatMods.Count == 0 && Exec == 1 && Applied == 0 && Declined == 1 && Drift == 0;
        R.Ok(ok, "EDGE.beastWarlordOnly.ownerOwnGateReject.claimed.fired0.exec1.declined1.noBuff", "handles=" + handles + " claimed=" + claimed + " fired=" + fired + " carrier=" + Ds(carrier) + " " + Counters());
    }

    static void EdgeRemnantBeastNotCounted(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var card = Get(pool, CardId); var beastCard = Get(pool, BeastId); var ctx = Ctx(pool, SeedBase + 16);
        var rem = PlaceReady(ctx, 0, 5, beastCard); if (rem == null) { R.Ok(false, "EDGE.remnantBeast.fixture"); return; }
        rem.IsRemnant = true;   // 同 B473 系列夹具：残骸占格、仍 IsAlive、KeywordId=35
        bool fixture = rem.IsRemnant && rem.IsAlive && rem.Card.KeywordId == 35;
        R.Ok(fixture, "EDGE.fixture.friendlyBeastRemnant.keyword35.alive", Ds(rem) + " kwId=" + rem.Card.KeywordId);
        ExpectRealRejected(R, "EDGE.remnantBeastOnly(includeRemnants0).realPlayCard.attackStays3", ctx, card, null, ctx.RandomNumbersIndex);

        ResetMine();
        var ctx2 = Ctx(pool, SeedBase + 17); var rem2 = PlaceReady(ctx2, 0, 5, beastCard); var carrier = PlaceReady(ctx2, 0, 6, card);
        if (rem2 == null || carrier == null) { R.Ok(false, "EDGE.remnantBeast.ownerTriState.fixture2"); return; }
        rem2.IsRemnant = true;
        bool handles = RuleCore.StructuredGof79HandlesKeywordForTest(ctx2, carrier, "rally", null);
        int fired;
        bool claimed = RuleCore.StructuredGof79TryExecuteKeywordForTest(ctx2, carrier, "rally", null, out fired);
        bool ok = handles && claimed && fired == 0 && BaseStats(carrier, 3, 1, 3, 0) && carrier.StatMods.Count == 0 && Exec == 1 && Applied == 0 && Declined == 1 && Drift == 0;
        R.Ok(ok, "EDGE.remnantBeastOnly.ownerOwnGateReject.claimed.fired0.exec1.declined1.noBuff", "handles=" + handles + " claimed=" + claimed + " fired=" + fired + " carrier=" + Ds(carrier) + " " + Counters());
    }

    static void EdgeMultipleBeastsSingleBuff(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var card = Get(pool, CardId); var b1 = Get(pool, BeastId); var b2 = Get(pool, Beast2Id);
        var ctx = Ctx(pool, SeedBase + 18);
        var beast1 = PlaceReady(ctx, 0, 5, b1); var beast2 = PlaceReady(ctx, 0, 6, b2);
        if (card == null || beast1 == null || beast2 == null) { R.Ok(false, "EDGE.multipleBeasts.fixture"); return; }
        int code; int landed; var u = PlayUnit(ctx, 0, card, out code, out landed);
        bool ok = code == RuleCodes.OK && u != null && BaseStats(u, 4, 1, 3, 0) && AttackMods(u, 1) == 1 && u.StatMods.Count == 1 && BaseStats(beast1, 4, 0, 5, 0) && BaseStats(beast2, 7, 5, 7, 0) && Exec == 1 && Applied == 1 && Declined == 0;
        R.Ok(ok, "EDGE.twoFriendlyBeasts.thresholdGE1.single+1NotPerBeast.attack4.oneStatMod", "code=" + code + " u=" + Ds(u) + " b1=" + Ds(beast1) + " b2=" + Ds(beast2) + " " + Counters());
    }

    static void EdgeMixedSides(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var card = Get(pool, CardId); var b1 = Get(pool, BeastId); var b2 = Get(pool, Beast2Id);
        var ctx = Ctx(pool, SeedBase + 19);
        var ally = PlaceReady(ctx, 0, 5, b1); var foe = PlaceReady(ctx, 1, 5, b2);
        if (card == null || ally == null || foe == null) { R.Ok(false, "EDGE.mixedSides.fixture"); return; }
        int code; int landed; var u = PlayUnit(ctx, 0, card, out code, out landed);
        bool ok = code == RuleCodes.OK && u != null && BaseStats(u, 4, 1, 3, 0) && AttackMods(u, 1) == 1 && BaseStats(ally, 4, 0, 5, 0) && AttackMods(ally, 1) == 0 && BaseStats(foe, 7, 5, 7, 0) && AttackMods(foe, 1) == 0 && ctx.Players[1].Warlord.Health == 30 && Exec == 1 && Applied == 1;
        R.Ok(ok, "EDGE.allyBeastPlusEnemyBeast.countsFriendlyOnly.buffsCarrierOnly.enemyUntouched", "code=" + code + " u=" + Ds(u) + " ally=" + Ds(ally) + " foe=" + Ds(foe) + " " + Counters());
    }

    static void EdgePermanentCrossTurn(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var card = Get(pool, CardId); var b1 = Get(pool, BeastId);
        var ctx = Ctx(pool, SeedBase + 20);
        var beast = PlaceReady(ctx, 0, 5, b1);
        if (card == null || beast == null) { R.Ok(false, "EDGE.permanent.fixture"); return; }
        int code; int landed; var u = PlayUnit(ctx, 0, card, out code, out landed);
        if (u == null) { R.Ok(false, "EDGE.permanent.play", "code=" + code); return; }
        bool at4 = BaseStats(u, 4, 1, 3, 0) && AttackMods(u, 1) == 1;
        EndAndPump(ctx);
        bool afterEnd1 = ctx.Active == 1 && BaseStats(u, 4, 1, 3, 0) && AttackMods(u, 1) == 1;
        BeginAndPump(ctx);
        bool afterBegin1 = BaseStats(u, 4, 1, 3, 0) && AttackMods(u, 1) == 1;
        EndAndPump(ctx);
        bool afterEnd2 = ctx.Active == 0 && BaseStats(u, 4, 1, 3, 0) && AttackMods(u, 1) == 1;
        BeginAndPump(ctx);
        bool afterOwnerNextTurn = BaseStats(u, 4, 1, 3, 0) && AttackMods(u, 1) == 1;
        R.Ok(at4 && afterEnd1 && afterBegin1 && afterEnd2 && afterOwnerNextTurn && Exec == 1 && Applied == 1 && Declined == 0 && Drift == 0, "EDGE.permanentAddStats.noUntilFlags.survivesFullRound(ownerTurn→enemyTurn→ownerTurn).attack4", "at4=" + at4 + " afterEnd1=" + afterEnd1 + " active=" + ctx.Active + " afterBegin1=" + afterBegin1 + " afterEnd2=" + afterEnd2 + " afterOwnerNext=" + afterOwnerNextTurn + " u=" + Ds(u) + " " + Counters());
    }

    static void EdgeRepeatTriggerStacks(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var card = Get(pool, CardId); var b1 = Get(pool, BeastId);
        var ctx = Ctx(pool, SeedBase + 21);
        var beast = PlaceReady(ctx, 0, 5, b1); var carrier = PlaceReady(ctx, 0, 6, card);
        if (beast == null || carrier == null) { R.Ok(false, "EDGE.repeatTrigger.fixture"); return; }
        int rng0 = ctx.RandomNumbersIndex;
        bool f1 = RuleCore.FireTriggerAtForTest(ctx, carrier, "rally", 0, 6, null); RuleCore.PumpActionQueues(ctx);
        bool once = BaseStats(carrier, 4, 1, 3, 0) && AttackMods(carrier, 1) == 1 && Exec == 1 && Applied == 1;
        bool f2 = RuleCore.FireTriggerAtForTest(ctx, carrier, "rally", 0, 6, null); RuleCore.PumpActionQueues(ctx);
        bool twice = BaseStats(carrier, 5, 1, 3, 0) && AttackMods(carrier, 1) == 2 && carrier.StatMods.Count == 2 && Exec == 2 && Applied == 2 && Declined == 0 && Drift == 0 && ctx.RandomNumbersIndex == rng0;
        R.Ok(f1 && f2 && once && twice, "EDGE.repeatTriggerSameCarrier(doNotStack0,extrinsic0).eachTriggerAddsAnother+1.noDedupe.finalAttack5.twoMods.rng0", "f1=" + f1 + " f2=" + f2 + " once=" + once + " u=" + Ds(carrier) + " rngDelta=" + (ctx.RandomNumbersIndex - rng0) + " " + Counters());
    }

    static void EdgeNoRetroactiveAura(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var card = Get(pool, CardId); var b1 = Get(pool, BeastId);
        var ctx = Ctx(pool, SeedBase + 22);
        int code; int landed;
        var first = PlayUnit(ctx, 0, card, out code, out landed);
        if (first == null) { R.Ok(false, "EDGE.noRetroactive.firstPlay", "code=" + code); return; }
        bool firstUnbuffed = BaseStats(first, 3, 1, 3, 0) && AttackMods(first, 1) == 0 && Exec == 0 && Applied == 0 && Declined == 0;
        int codeB; int landedB;
        var beast = PlayUnit(ctx, 0, b1, out codeB, out landedB);
        bool firstStill3 = BaseStats(first, 3, 1, 3, 0) && AttackMods(first, 1) == 0;
        int code2; int landed2;
        var second = PlayUnit(ctx, 0, card, out code2, out landed2);
        bool ok = code == RuleCodes.OK && firstUnbuffed && codeB == RuleCodes.OK && beast != null && firstStill3 && code2 == RuleCodes.OK && second != null && !ReferenceEquals(first, second)
            && BaseStats(first, 3, 1, 3, 0) && AttackMods(first, 1) == 0 && BaseStats(second, 4, 1, 3, 0) && AttackMods(second, 1) == 1 && Exec == 1 && Applied == 1 && Declined == 0 && Drift == 0;
        R.Ok(ok, "EDGE.notContinuousAura:noBeastOnFirstPlay→stays3.afterBeastEnters→still3.secondCopy→onlySecondGets+1", "first=" + Ds(first) + " beast=" + Ds(beast) + " second=" + Ds(second) + " codes=" + code + "/" + codeB + "/" + code2 + " " + Counters());
    }

    static void NegWrongKeywordChannel(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var card = Get(pool, CardId); var b1 = Get(pool, BeastId);
        var ctx = Ctx(pool, SeedBase + 23);
        var beast = PlaceReady(ctx, 0, 5, b1); var carrier = PlaceReady(ctx, 0, 6, card);
        if (beast == null || carrier == null) { R.Ok(false, "NEG.wrongKeyword.fixture"); return; }
        bool h1 = RuleCore.StructuredGof79HandlesKeywordForTest(ctx, carrier, "codex", null);
        bool h2 = RuleCore.StructuredGof79HandlesKeywordForTest(ctx, carrier, "mob", null);
        bool h3 = RuleCore.StructuredGof79HandlesKeywordForTest(ctx, carrier, "rally", null);
        int fired;
        bool claimed = RuleCore.StructuredGof79TryExecuteKeywordForTest(ctx, carrier, "codex", null, out fired);
        bool ok = !h1 && !h2 && h3 && !claimed && fired == 0 && BaseStats(carrier, 3, 1, 3, 0) && Exec == 0 && Applied == 0 && Declined == 0 && Drift == 0;
        R.Ok(ok, "NEG.keywordChannel.onlyRally(→ThisCardPlayed0).codex/mobNotOwned.noCounters", "codex=" + h1 + " mob=" + h2 + " rally=" + h3 + " claimedCodex=" + claimed + " fired=" + fired + " " + Counters());
    }

    static void RegOtherCardDoesNotTrigger(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine(); ResetOthers();
        var card = Get(pool, CardId); var beastCard = Get(pool, BeastId);
        var ctx = Ctx(pool, SeedBase + 24);
        var waiting = PlaceReady(ctx, 0, 5, card);   // 在场但未被 Play；不应自行触发 rally
        if (waiting == null || beastCard == null) { R.Ok(false, "REG.nonWhitelist.fixture"); return; }
        int code; int landed;
        var other = PlayUnit(ctx, 0, beastCard, out code, out landed);
        bool ok = code == RuleCodes.OK && other != null && BaseStats(other, 4, 0, 5, 0) && BaseStats(waiting, 3, 1, 3, 0) && AttackMods(waiting, 1) == 0 && AttackMods(other, 1) == 0 && Exec == 0 && Applied == 0 && Declined == 0 && Drift == 0;
        R.Ok(ok, "REG.playOtherCardGOF86(notWhitelisted).doesNotFireGof79Owner.existingGOF79OnBoardNotBuffPulse", "code=" + code + " other=" + Ds(other) + " waiting=" + Ds(waiting) + " " + Counters());
        var g89 = Get(pool, "GOF89");
        bool gt89 = g89 != null && RuleCore.StructuredGatedTraitOwnsChannelForTest(g89, "rally");
        bool ours89 = g89 != null && RuleCore.StructuredGof79OwnsForTest(g89);
        R.Ok(gt89 && !ours89 && Exec == 0 && Applied == 0 && Declined == 0 && Drift == 0, "REG.GOF89.rallyStillOwnedByExistingGatedTraitR1.notGof79.noDriftNoCounters", "gt89=" + gt89 + " ours89=" + ours89 + " " + Counters());
    }

    // ==================================================================================================
    //  DRIFT.truth：自动叶子矩阵 + 手工结构漂移（真实 PlayCard 旧路回落）
    // ==================================================================================================
    static void DriftTruthStructural(OwnerAssertReporter R, List<CardDef> pool, string originalTruth, string what, Action<CardAbilitiesTruth.CardDto> mutate, int seed)
    {
        bool mutated = false, owns = true, clean = true; int code = -99; UnitState u = null;
        try
        {
            var tc = CardAbilitiesTruth.Find(CardId);
            if (tc == null || tc.abilities == null || tc.abilities.Length != 1 || tc.abilities[0] == null || tc.abilities[0].logic == null || tc.abilities[0].logic.Length != 1)
            { R.Ok(false, "DRIFT.truth.structural[" + what + "].fixture", "truth shape missing"); return; }
            mutate(tc); mutated = true;
            ResetMine();
            var card = Get(pool, CardId);
            var ctx = Ctx(pool, seed);
            var beast = PlaceReady(ctx, 0, 5, Get(pool, BeastId));
            owns = RuleCore.StructuredGof79OwnsForTest(card);
            int driftAfterProbe = Drift;
            try
            {
                int landed; u = PlayUnit(ctx, 0, card, out code, out landed);
            }
            catch (Exception e) { clean = false; what += " [entry threw " + e.GetType().Name + ": " + e.Message + "]"; }
            bool fallback = clean && code == RuleCodes.OK && u != null && BaseStats(u, 4, 1, 3, 0) && AttackMods(u, 1) == 1;
            bool ok = mutated && !owns && driftAfterProbe >= 1 && Exec == 0 && Applied == 0 && Declined == 0 && fallback;
            R.Ok(ok, "DRIFT.truth.structural[" + what + "].notOwned.ownerCountersAll0.legacyFallbackBuffsTo4NoThrow", "mutated=" + mutated + " owns=" + owns + " driftAfterProbe=" + driftAfterProbe + " clean=" + clean + " playCode=" + code + " u=" + Ds(u) + " " + Counters());
        }
        catch (Exception e) { R.Ok(false, "DRIFT.truth.structural[" + what + "].exception", e.GetType().Name + ": " + e.Message); }
        finally { if (!string.IsNullOrEmpty(originalTruth)) { try { CardAbilitiesTruth.InstallFromJson(originalTruth); } catch { } } }
    }

    static void SectionTruthDrift(OwnerAssertReporter R, List<CardDef> pool, string originalTruth)
    {
        var card = Get(pool, CardId);
        ResetMine();
        var bad = OwnerDriftMatrix.Run(CardId, delegate { return RuleCore.StructuredGof79OwnsForTest(card); });
        int driftAfterMatrix = Drift;
        R.Ok(bad != null && bad.Count == 0, "DRIFT.truthMatrix.everyLeafMutationRejectedByOwnerTruthGate", "bad=" + (bad == null ? -1 : bad.Count) + " " + OwnerDriftMatrix.Join(bad) + " driftRejects=" + driftAfterMatrix);
        ResetMine();
        bool restored = RuleCore.StructuredGof79OwnsForTest(card);
        R.Ok(restored && Exec == 0 && Applied == 0 && Declined == 0 && Drift == 0, "DRIFT.truthMatrix.restored.ownedAgain.noCounters", "restored=" + restored + " " + Counters());

        int seed = SeedBase + 100;
        DriftTruthStructural(R, pool, originalTruth, "appendSecondAbility(trigger10,emptyLogic)", delegate (CardAbilitiesTruth.CardDto t) { var a = new CardAbilitiesTruth.AbilityDto[2]; Array.Copy(t.abilities, a, 1); a[1] = new CardAbilitiesTruth.AbilityDto { trigger = 10, logic = new CardAbilitiesTruth.LogicDto[0] }; t.abilities = a; }, ++seed);
        DriftTruthStructural(R, pool, originalTruth, "replaceAbilitiesWithEmptyArray", delegate (CardAbilitiesTruth.CardDto t) { t.abilities = new CardAbilitiesTruth.AbilityDto[0]; }, ++seed);
        DriftTruthStructural(R, pool, originalTruth, "abilitiesNull", delegate (CardAbilitiesTruth.CardDto t) { t.abilities = null; }, ++seed);
        DriftTruthStructural(R, pool, originalTruth, "appendSecondLogic(duplicateRow)", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[0].logic = new[] { t.abilities[0].logic[0], t.abilities[0].logic[0] }; }, ++seed);
        DriftTruthStructural(R, pool, originalTruth, "logicEmptyArray", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[0].logic = new CardAbilitiesTruth.LogicDto[0]; }, ++seed);
        DriftTruthStructural(R, pool, originalTruth, "logic[0]=null", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[0].logic[0] = null; }, ++seed);
        DriftTruthStructural(R, pool, originalTruth, "truth.cardType0→10", delegate (CardAbilitiesTruth.CardDto t) { t.cardType = 10; }, ++seed);
        DriftTruthStructural(R, pool, originalTruth, "truth.targeted0→1", delegate (CardAbilitiesTruth.CardDto t) { t.targeted = 1; }, ++seed);
        DriftTruthStructural(R, pool, originalTruth, "truth.hasActiveAbility0→1", delegate (CardAbilitiesTruth.CardDto t) { t.hasActiveAbility = 1; }, ++seed);
        DriftTruthStructural(R, pool, originalTruth, "truth.nameChanged", delegate (CardAbilitiesTruth.CardDto t) { t.name = "Not Beast Snagga Boy"; }, ++seed);
        DriftTruthStructural(R, pool, originalTruth, "activeAbility.logic injected(ab0 ca10)", delegate (CardAbilitiesTruth.CardDto t) { t.activeAbility = new CardAbilitiesTruth.ActiveAbilityDto { logic = new[] { new CardAbilitiesTruth.LogicDto { chosenAbility = 10 } } }; }, ++seed);

        ResetMine();
        bool back = RuleCore.StructuredGof79OwnsForTest(card);
        R.Ok(back && Exec == 0 && Applied == 0 && Declined == 0 && Drift == 0, "DRIFT.truth.restored.ownedAgain.noCountersYet", "back=" + back + " " + Counters());
    }

    // ==================================================================================================
    //  DRIFT.runtime：反射逐格运行期投影 + 代表性真 PlayCard 旧路接手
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

    static void CheckRuntimeDrift(OwnerAssertReporter R, List<CardDef> pool, string label, Action apply, Action restore, int seed)
    {
        bool owns = true, clean = true; int code = -99; UnitState u = null; int driftAfterProbe = 0; string thrown = "";
        try
        {
            ResetMine();
            apply();
            var card = Get(pool, CardId);
            owns = RuleCore.StructuredGof79OwnsForTest(card);   // 只读探针；漂移会 kit.Drift ⇒ DriftRejects+1
            driftAfterProbe = Drift;
            try
            {
                var ctx = Ctx(pool, seed);
                var beast = PlaceReady(ctx, 0, 5, Get(pool, BeastId));
                int landed; u = PlayUnit(ctx, 0, card, out code, out landed);
            }
            catch (Exception e) { clean = false; thrown = " [entry threw " + e.GetType().Name + ": " + e.Message + "]"; }
            bool zero = Exec == 0 && Applied == 0 && Declined == 0;
            // 旧路接手：运行期投影坏了 ≠ 旧文本 op 坏了。旧上游闸可能放行(旧正文 +1 → attack4, 1 mod)或按被改投影拒绝(attack3, 0 mod)；两者皆旧路行为，且绝不抛。
            bool legacyBuff = u != null && BaseStats(u, 4, 1, 3, 0) && AttackMods(u, 1) == 1 && u.StatMods.Count == 1;
            bool legacyGateReject = u != null && BaseStats(u, 3, 1, 3, 0) && u.StatMods.Count == 0;
            bool ok = !owns && driftAfterProbe >= 1 && zero && clean && code == RuleCodes.OK && (legacyBuff || legacyGateReject);
            R.Ok(ok, "DRIFT.runtime[" + label + "].notClaimed.driftRecorded.ownerCounters0.legacyPathHandledNoThrow", "owns=" + owns + " driftAfterProbe=" + driftAfterProbe + " clean=" + clean + " playCode=" + code + " u=" + Ds(u) + " legacy=" + (legacyBuff ? "oldTextBuff+1→4" : (legacyGateReject ? "oldUpstreamGateRejected→3" : "other")) + " " + Counters() + thrown);
        }
        catch (Exception e)
        {
            R.Ok(false, "DRIFT.runtime[" + label + "].exception", e.GetType().Name + ": " + e.Message);
        }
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
        R.Ok(cases > 0, "DRIFT.runtime[" + group + "].matrixCoverage.positiveCases", "cases=" + cases);
    }

    static void SectionRuntimeDrift(OwnerAssertReporter R, List<CardDef> pool)
    {
        var card = Get(pool, CardId);
        if (card == null) { R.Ok(false, "DRIFT.runtime.fixture.card", "null"); return; }
        int seed = SeedBase + 300;

        // 1) TriggerAbilityIndices：逐字段 + 数组结构
        var rowsOrig = card.TriggerAbilityIndices;
        if (rowsOrig == null || rowsOrig.Length != 1 || rowsOrig[0] == null) { R.Ok(false, "DRIFT.runtime.fixture.rows", "missing"); return; }
        var rowSkip = new HashSet<string>(StringComparer.Ordinal) { "Ta", "Fm", "Mult" };   // 坑15：普通行 mapper 不填的 -1 哨兵，不是语义、不入闸
        RunFieldMatrix(R, pool, "triggerAbilityIndices[0]", rowsOrig[0], rowSkip, ++seed * 100);
        var origRowsRef = rowsOrig;
        CheckRuntimeDrift(R, pool, "triggerAbilityIndices.emptyArray", delegate { card.AttachTriggerAbilityIndices(new CardDef.TriggerAbilityIndexSpec[0]); }, delegate { card.AttachTriggerAbilityIndices(origRowsRef); }, ++seed);
        var dupRows = new[] { origRowsRef[0], new CardDef.TriggerAbilityIndexSpec { Ab = 0, Lg = 0, Trigger = 0, TriggerValue = 0, Ca = 40, Ta = -1, Pa = 0, Fm = -1, Mult = -1 } };
        CheckRuntimeDrift(R, pool, "triggerAbilityIndices.duplicateSecondRow", delegate { card.AttachTriggerAbilityIndices(dupRows); }, delegate { card.AttachTriggerAbilityIndices(origRowsRef); }, ++seed);

        // 2) abilityTargetCriteria(0,0) 36 格逐格
        var crit = card.AbilityTargetCriteriaAt(0, 0);
        RunFieldMatrix(R, pool, "abilityTargetCriteria(0,0)", crit, null, ++seed * 100);

        // 3) unitConditions count 行头 + countSet 36 格逐格
        CardDef.ConditionSpec cs = null;
        if (!card.TryGetCondition(0, -1, "count", out cs) || cs == null || cs.CountSet == null) { R.Ok(false, "DRIFT.runtime.fixture.condition", "missing"); return; }
        var condSkip = new HashSet<string>(StringComparer.Ordinal) { "CountSet", "Name" };   // CountSet 单独逐格；Name 是展示标签非 truth 字段
        RunFieldMatrix(R, pool, "condition.count", cs, condSkip, ++seed * 100);
        RunFieldMatrix(R, pool, "condition.countSet", cs.CountSet, null, ++seed * 100);

        // 4) abilityBuffs[0] 逐格（跳过 handBuff 专用哨兵：at=buffEffect 的 addStats 臂不读）
        var buffs = CardDatabase.AbilityBuffsOf(card);
        if (buffs == null || buffs.Count != 1 || buffs[0] == null) { R.Ok(false, "DRIFT.runtime.fixture.buffs", "missing"); return; }
        var buffSkip = new HashSet<string>(StringComparer.Ordinal) { "PlayersAffected", "LimitedUses", "NumberOfUses", "Criteria" };
        RunFieldMatrix(R, pool, "abilityBuffs[0]", buffs[0], buffSkip, ++seed * 100);

        // 5) abilityDamage(0,0) 中性格（Ab/Lg 是行身份，改了只是查不到行；语义四格逐格）
        var rd = card.AbilityDamageAt(0, 0);
        if (rd != null) RunFieldMatrix(R, pool, "abilityDamage(0,0)", rd, new HashSet<string>(StringComparer.Ordinal) { "Ab", "Lg" }, ++seed * 100);

        // 6) CardDef 卡面字段漂移（假件同 id，形态不符 ⇒ 不认领；不走 PlayCard）
        ResetMine();
        var badCost = new CardDef(CardId, "Beast Snagga Boy", "unit", "", "rare", "Goff", 99, 3, 3, 1);
        bool ownsBadCost = RuleCore.StructuredGof79OwnsForTest(badCost);
        R.Ok(!ownsBadCost && Drift >= 1 && Exec == 0 && Applied == 0 && Declined == 0, "DRIFT.runtime.card.cost99.notOwned.driftRecorded.noExecCounters", "owns=" + ownsBadCost + " cost=" + badCost.Cost + " " + Counters());
        ResetMine();
        var badName = new CardDef(CardId, "Wrong Name", "unit", "", "rare", "Goff", 2, 3, 3, 1);
        bool ownsBadName = RuleCore.StructuredGof79OwnsForTest(badName);
        R.Ok(!ownsBadName && Drift >= 1 && Exec == 0 && Applied == 0 && Declined == 0, "DRIFT.runtime.card.nameDrift.notOwned.driftRecorded.noExecCounters", "owns=" + ownsBadName + " name=" + badName.Name + " " + Counters());
        ResetMine();
        var badType = new CardDef(CardId, "Beast Snagga Boy", "tactic", "", "rare", "Goff", 2, 0, 0, 0);
        bool ownsBadType = RuleCore.StructuredGof79OwnsForTest(badType);
        R.Ok(!ownsBadType && Drift >= 1 && Exec == 0 && Applied == 0 && Declined == 0, "DRIFT.runtime.card.typeDrift.notUnit.notOwned.driftRecorded.noExecCounters", "owns=" + ownsBadType + " isUnit=" + badType.IsUnit + " cardType=" + badType.CardType + " " + Counters());
    }

    static void DriftRestored(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var card = Get(pool, CardId); var beastCard = Get(pool, BeastId);
        bool back = card != null && RuleCore.StructuredGof79OwnsForTest(card);
        R.Ok(back && Exec == 0 && Applied == 0 && Declined == 0 && Drift == 0, "DRIFT.restored.GOF79.ownedAgain.noCountersYet", "back=" + back + " " + Counters());
        var ctx = Ctx(pool, SeedBase + 999);
        var beast = PlaceReady(ctx, 0, 5, beastCard);
        int rng0 = ctx.RandomNumbersIndex; int code; int landed;
        var u = PlayUnit(ctx, 0, card, out code, out landed);
        bool ok = code == RuleCodes.OK && u != null && BaseStats(u, 4, 1, 3, 0) && AttackMods(u, 1) == 1 && ctx.RandomNumbersIndex == rng0 && Exec == 1 && Applied == 1 && Declined == 0 && Drift == 0;
        R.Ok(ok, "DRIFT.restored.realPlayCardGOF79.ownerFiresAgainOnce.attack4.exec1.applied1.rng0", "code=" + code + " u=" + Ds(u) + " rngDelta=" + (ctx.RandomNumbersIndex - rng0) + " " + Counters());
    }

    // ==================================================================================================
    //  入口
    // ==================================================================================================
    public static void Run()
    {
        var R = new OwnerAssertReporter("B485GOF79");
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
            R.Section("POS_WITH_BEAST", delegate { PosWithBeast(R, pool); });
            R.Section("POS_SEAT1", delegate { PosSeat1(R, pool); });
            R.Section("POS_TWO_COPIES", delegate { PosTwoCopies(R, pool); });
            R.Section("NEG_NO_BEAST", delegate { NegNoBeast(R, pool); });
            R.Section("NEG_FRIENDLY_NONBEAST", delegate { NegFriendlyNonBeastOnly(R, pool); });
            R.Section("NEG_ENEMY_BEAST", delegate { NegEnemyBeastOnly(R, pool); });
            R.Section("EDGE_BEAST_WARLORD", delegate { EdgeBeastWarlordNotCounted(R, pool); });
            R.Section("EDGE_REMNANT_BEAST", delegate { EdgeRemnantBeastNotCounted(R, pool); });
            R.Section("EDGE_MULTIPLE_BEASTS", delegate { EdgeMultipleBeastsSingleBuff(R, pool); });
            R.Section("EDGE_MIXED_SIDES", delegate { EdgeMixedSides(R, pool); });
            R.Section("EDGE_PERMANENT", delegate { EdgePermanentCrossTurn(R, pool); });
            R.Section("EDGE_REPEAT_TRIGGER", delegate { EdgeRepeatTriggerStacks(R, pool); });
            R.Section("EDGE_NOT_RETROACTIVE", delegate { EdgeNoRetroactiveAura(R, pool); });
            R.Section("NEG_WRONG_KEYWORD", delegate { NegWrongKeywordChannel(R, pool); });
            R.Section("REG_OTHER_CARD", delegate { RegOtherCardDoesNotTrigger(R, pool); });
            R.Section("DRIFT_TRUTH", delegate { SectionTruthDrift(R, pool, originalTruth); });
            R.Section("DRIFT_RUNTIME", delegate { SectionRuntimeDrift(R, pool); });
            R.Section("DRIFT_RESTORED", delegate { DriftRestored(R, pool); });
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
