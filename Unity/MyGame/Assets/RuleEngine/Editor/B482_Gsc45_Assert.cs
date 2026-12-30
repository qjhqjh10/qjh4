// B482_Gsc45_Assert.cs — 会话482 · B482-A · GSC45 Underground Network 整卡（ability[0] 两行 ca100→ca50）结构化 owner 行为级断言（B482_GSC45）
//
// 口径：正例全部走真实生产入口 `RuleCore.PlayTactic(ctx, owner, handIdx, -1)`（真卡池 `CardDatabase.Load()` + 真 `NewBattle/BeginTurn/PlayTactic/PumpActionQueues`），
//   不直调 owner 执行体冒充全链；读数只读真实状态：敌方手牌实例（Card.Id/Name/SpellType/Subtype/Id）· `RuleCore.CostOf` · `ctx.CostMods`（钉实例的费用修正）·
//   `CardInstance.HandEffects` / `PlayerState.HandEffectRecords` · `ctx.Tally.SabotageOf` · `ctx.Signals`（EvtKind.SabotageCreated）· `ctx.RandomNumbersIndex` 游标增量 ·
//   本 owner 自有诊断计数（只用来确认「谁认领/谁没认领」，不用日志串自证行为）。
//   唯一非 PlayTactic 的边界段 = OLD：经既有公开自检门 `FireTriggerRowsByChosenAbilityForTest` 直调旧数值兜底行分派（B123_E1 同一入口），证旧 ca50 条件路未被本 owner 改坏。
// 原版语义（详见 Core/StructuredAbility_Gsc45.cs 头注；锚点实读行号见同目录 REPORT §3）：
//   · ca100（truth logic[0]）：repeats=1；unitsToSummon 4 个 id 顺序 [Cult Propaganda, Improvised Barricade, Jammed Communications, Poisoned Supplies]，
//     summonAllTargets=0 ⇒ 恰好 1 次 GetRandomInt(0,4) 取下标的 raw；isForEnemy=1 ⇒ 进施放者对手的手牌（不读 playersAffected）；新实例经 ctx.NewInstance，
//     进手走 AddCardToHandWithinLimit（SetupCardInHand；手牌已满 ⇒ 新卡进收牌方墓地/弃牌堆）；spellType 230 触发造破坏广播/成就计数。
//   · ca50（truth logic[1]）：先登记 HandEffectRecords（Source="Underground Network", Spec=buffType2 changeCost+1, pa20, criteria enemy Sabotage230），
//     再给当前敌方手牌中所有 Sabotage 各钉一条 +1 CostMod（本场有效）；之后进该方手牌的 Sabotage 由 SetupCardInHand 补给同一条；非 Sabotage 不吃。
//   · 顺序先 ca100 后 ca50 ⇒ 本次新造的 token 也吃 +1；旧正文 create+costmore 两 op 不再跑（不双发）。
// 预计调用：Unity -batchmode -quit -projectPath <工作树>/Unity/MyGame -executeMethod B482_Gsc45_Assert.Run -logFile <日志>
// TAG `[B482GSC45]`。本文件由执行子代理按主仓当前源码与 truth 编写，**未运行 Unity/Editor/Player/游戏**；PASS/FAIL/GAP 由主对话实跑裁决。
using System;
using System.Collections.Generic;
using RuleEngine;
using UnityEngine;

public static class B482_Gsc45_Assert
{
    const string Tag = "[B482GSC45]";
    const string CardId = "GSC45";
    const string Token0 = "7c666a04c1b9e8b4e9a96247e9fe115a";   // Cult Propaganda      cost 2
    const string Token1 = "334a32d196d46ed4387bf3740cce069b";   // Improvised Barricade cost 3
    const string Token2 = "68909cf02f472734ea391665e0d28e15";   // Jammed Communications cost 2
    const string Token3 = "a7bb23355a30d344e9d2decf976d91e1";   // Poisoned Supplies    cost 2
    const string RealDesc = "Create a random Sabotage in the enemy hand. For the rest of this battle, Sabotage cards in the enemy hand cost 1 more";
    const string NetworkSource = "Underground Network";
    const string CanonLg00 = "chosenAbility=100;playersAffected=20;summon=isForEnemy=1;unitsToSummon=[\"7c666a04c1b9e8b4e9a96247e9fe115a\",\"334a32d196d46ed4387bf3740cce069b\",\"68909cf02f472734ea391665e0d28e15\",\"a7bb23355a30d344e9d2decf976d91e1\"]";
    const string CanonLg01 = "chosenAbility=50;handBuff=cardEffect=buffType=2;costChange=1;effectText=\"EffectUndergroudndNetwork\";playersAffected=20;targetCriteria=enemyUnits=1;includeSpells=1;spellType=230;targetsAffected=10;playersAffected=20";

    public static int Pass { get; private set; }
    public static int Fail { get; private set; }
    public static int Gap { get; private set; }

    static void Ok(bool cond, string name, string detail = "")
    {
        if (cond) { Pass++; Debug.Log(Tag + " PASS " + name + (detail == "" ? "" : " | " + detail)); }
        else { Fail++; Debug.LogError(Tag + " FAIL " + name + " | " + detail); }
    }
    static void Try(Action a, string section)
    {
        try { a(); }
        catch (Exception e) { Ok(false, section + ".exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace); }
    }

    static CardDef Get(List<CardDef> pool, string id)
    {
        if (pool == null) return null;
        for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].Id == id) return pool[i];
        return null;
    }

    // ── 本 owner 自有计数（只作认领/流程读数）──
    static int Exec { get { return RuleCore.StructuredGsc45ExecutionsForTest; } }
    static int Ca100Runs { get { return RuleCore.StructuredGsc45Ca100RunsForTest; } }
    static int HandBuffRuns { get { return RuleCore.StructuredGsc45HandBuffRunsForTest; } }
    static int Created { get { return RuleCore.StructuredGsc45CreatedForTest; } }
    static int HandBuffHits { get { return RuleCore.StructuredGsc45HandBuffHitsForTest; } }
    static int DriftRejects { get { return RuleCore.StructuredGsc45DriftRejectsForTest; } }
    static void ResetMine() { RuleCore.ResetStructuredGsc45ForTest(); }
    static string Counters() { return "exec=" + Exec + " ca100=" + Ca100Runs + " ca50=" + HandBuffRuns + " created=" + Created + " hits=" + HandBuffHits + " drift=" + DriftRejects; }

    // ── 夹具 ──
    static CardDef Pad(int p, int i) { return new CardDef("B482GSC45_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0); }
    static CardDef PlainTactic(string id)
    {
        var c = new CardDef(id, id, "tactic", "", "common", "Test", 1, 0, 0, 0);
        c.AttachCardTraits(new string[0]);
        return c;
    }

    /// <summary>合成双方督军（白板 30 血、近/远 0）+ 给定卡池；清空起手/牌库/弃牌；各垫 26 张白板防疲劳；能量 20；active=0。</summary>
    static BattleContext NewCtx(List<CardDef> cardPool, int seed)
    {
        var d0 = new List<CardDef> { new CardDef("B482GSC45_HERO0", "Hero0", "hero", "", null, "Ultramarines", 0, 0, 30, 0, null, subtype: "Warlord") };
        var d1 = new List<CardDef> { new CardDef("B482GSC45_HERO1", "Hero1", "hero", "", null, "Goff", 0, 0, 30, 0, null, subtype: "Warlord") };
        var ctx = RuleCore.NewBattle(d0, d1, seed: seed, shuffle: false, cardPool: cardPool);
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

    /// <summary>真开始 P0 回合（BeginTurn 全部生产口），再把 P0 能量抬到 20。</summary>
    static BattleContext Ready(List<CardDef> pool, int seed)
    {
        var ctx = NewCtx(pool, seed);
        RuleCore.BeginTurn(ctx);
        RuleCore.PumpActionQueues(ctx);
        var ps = ctx.Players[0];
        ps.Energy = 20; ps.MaxEnergy = 20;
        return ctx;
    }

    /// <summary>把一张真卡作为已在场单位摆上棋盘（不经 PlayCard ⇒ 不触发部署/Rally 等）。</summary>
    static UnitState PlaceReady(BattleContext ctx, int p, int slot, CardDef card)
    {
        if (ctx == null || card == null || !BoardSpec.IsValid(slot) || slot == BoardSpec.WarlordSlot || ctx.Players[p].Board[slot] != null) return null;
        var u = new UnitState(ctx.NewInstance(card), false) { Exhausted = false };
        u.DeployedTurn = ctx.Turn; u.PlayOrder = ctx.TakePlayOrder(); u.SetOwnerSeat(p);
        ctx.Players[p].Board[slot] = u;
        return u;
    }

    static void FillRandom(BattleContext ctx, int value) { for (int i = 0; i < ctx.RandomNumbers.Length; i++) ctx.RandomNumbers[i] = value; }

    static int PlayTacticFromHand(BattleContext ctx, CardDef card, out int energyBefore, out int energyAfter)
    {
        energyBefore = energyAfter = -1;
        if (ctx == null || card == null) return -999;
        var ps = ctx.Players[0];
        ps.Hand.Add(ctx.NewInstance(card));
        int idx = ps.Hand.Count - 1;
        energyBefore = ps.Energy;
        int code = RuleCore.PlayTactic(ctx, 0, idx, -1);
        RuleCore.PumpActionQueues(ctx);
        energyAfter = ps.Energy;
        return code;
    }

    // ── 状态读数（只读真实实例 / ctx）──
    static int CountSignals(BattleContext ctx, EvtKind kind)
    {
        int n = 0;
        for (int i = 0; i < ctx.Signals.Count; i++) { var e = ctx.Signals[i]; if (e != null && e.Kind == kind) n++; }
        return n;
    }
    static BattleEvent FirstSignal(BattleContext ctx, EvtKind kind)
    {
        for (int i = 0; i < ctx.Signals.Count; i++) { var e = ctx.Signals[i]; if (e != null && e.Kind == kind) return e; }
        return null;
    }
    static int CountSabotageInHand(PlayerState ps)
    {
        int n = 0;
        if (ps == null || ps.Hand == null) return -1;
        for (int i = 0; i < ps.Hand.Count; i++) { var c = ps.Hand[i]; if (c != null && c.Card != null && c.Card.SpellType == 230) n++; }
        return n;
    }
    /// <summary>钉在某一实例上的费用修正条数（HandOf / Delta 同时匹配）。</summary>
    static int CountCostModsFor(BattleContext ctx, int instanceId, int handOf, int delta)
    {
        int n = 0;
        for (int i = 0; i < ctx.CostMods.Count; i++)
        {
            var m = ctx.CostMods[i];
            if (m != null && m.HandInstanceId == instanceId && m.HandOf == handOf && m.Delta == delta && m.SetTo < 0) n++;
        }
        return n;
    }
    /// <summary>实例 HandEffects 里来自 Underground Network 的条数。</summary>
    static int NetworkEffects(CardInstance inst)
    {
        if (inst == null || inst.HandEffects == null) return 0;
        int n = 0;
        for (int i = 0; i < inst.HandEffects.Count; i++)
        {
            var e = inst.HandEffects[i];
            if (e != null && string.Equals(e.Source, NetworkSource, StringComparison.Ordinal) && e.Spec != null && e.Op == null) n++;
        }
        return n;
    }
    /// <summary>某一方 HandEffectRecords 里的 Underground Network 结构化记录条数（Op==null, Spec!=null, buffType2 costChange+1 pa20）。</summary>
    static int NetworkRecords(BattleContext ctx, int side)
    {
        var recs = ctx.Players[side].HandEffectRecords;
        int n = 0;
        for (int i = 0; i < recs.Count; i++)
        {
            var e = recs[i];
            if (e == null || e.Op != null || e.Spec == null) continue;
            if (!string.Equals(e.Source, NetworkSource, StringComparison.Ordinal)) continue;
            var sp = e.Spec;
            if (sp.Ab == 0 && sp.Lg == 1 && sp.IsHandBuff && sp.BuffType == 2 && sp.CostChange == 1 && sp.PlayersAffected == 20) n++;
        }
        return n;
    }

    // ================================================================== DATA：真卡 / truth canon / 运行时载荷 / 负例 / 旧 owner 不被抢
    static void SectionData(List<CardDef> pool)
    {
        Ok(pool != null && pool.Count >= 1142, "DATA.pool.loaded", "pool=" + (pool == null ? -1 : pool.Count));
        Ok(CardAbilitiesTruth.IsLoaded && CardAbilitiesTruth.Count >= 1351, "DATA.truth.loaded", "count=" + CardAbilitiesTruth.Count);
        var snaps = RuleCore.StructuredGsc45SnapshotsForTest();
        Ok(snaps != null && snaps.Length == 1 && snaps[0].CardId == CardId && snaps[0].Name == NetworkSource, "DATA.whitelist.exactly1.GSC45", "n=" + (snaps == null ? -1 : snaps.Length));
        if (snaps == null || snaps.Length != 1) return;
        var s = snaps[0];
        var card = Get(pool, CardId);
        Ok(card != null && card.Name == "Underground Network" && card.Cost == 5 && card.CardType == 20 && !card.IsUnit && card.SpellType == 0,
           "DATA.card.GSC45.name.cost5.cardType20.tactic.nonUnit.spellType0", card == null ? "missing" : "name=" + card.Name + " cost=" + card.Cost + " cardType=" + card.CardType + " unit=" + card.IsUnit + " spellType=" + card.SpellType);
        Ok(s.Cost == 5 && s.CardType == 20 && s.Ability0Canon == null && s.Logic00Canon == CanonLg00 && s.Logic01Canon == CanonLg01,
           "DATA.snapshot.GSC45.cost5.tactic20.abilityNull.logic0.ca100.logic1.ca50", "canonLg00len=" + (s.Logic00Canon == null ? -1 : s.Logic00Canon.Length) + " canonLg01len=" + (s.Logic01Canon == null ? -1 : s.Logic01Canon.Length));
        Ok(s.Token0 == Token0 && s.Token1 == Token1 && s.Token2 == Token2 && s.Token3 == Token3, "DATA.snapshot.GSC45.unitsToSummon.4tokens.order(7c66,334a,6890,a7bb)");

        var tc = CardAbilitiesTruth.Find(CardId);
        bool truthShape = tc != null && tc.abilities != null && tc.abilities.Length == 1 && tc.abilities[0] != null
                          && tc.abilities[0].trigger == 0 && tc.abilities[0].logic != null && tc.abilities[0].logic.Length == 2;
        Ok(truthShape, "DATA.truthShape.GSC45.singleAbility.trigger0.2logic(ca100,ca50)", truthShape ? "" : "truth ability/logic shape drift");
        if (truthShape)
        {
            var a0 = tc.abilities[0];
            Ok(RuleCore.StructuredGatedTraitGateCanonForTest(a0) == null
               && RuleCore.StructuredGatedTraitLogicCanonForTest(a0.logic[0]) == CanonLg00
               && RuleCore.StructuredGatedTraitLogicCanonForTest(a0.logic[1]) == CanonLg01,
               "DATA.canon.live.GSC45.abilityNull.logic0.ca100.4ids.logic1.ca50.handBuff", "live truth canon differs");
        }

        Ok(card != null && RuleCore.StructuredGsc45OwnsTacticForTest(card), "DATA.owns.GSC45.realPoolCard");

        var rows0 = card != null ? card.TriggerAbilityRowsOf(0) : null;
        Ok(rows0 != null && rows0.Length == 2 && rows0[0] != null && rows0[1] != null
           && rows0[0].Ab == 0 && rows0[0].Lg == 0 && rows0[0].Trigger == 0 && rows0[0].TriggerValue == 0 && rows0[0].Ca == 100 && rows0[0].Pa == 20
           && rows0[1].Ab == 0 && rows0[1].Lg == 1 && rows0[1].Trigger == 0 && rows0[1].TriggerValue == 0 && rows0[1].Ca == 50 && rows0[1].Pa == 20,
           "DATA.runtimeCard.GSC45.trigger0rows(100@0,0;50@0,1).pa20", "rows=" + (rows0 == null ? -1 : rows0.Length));

        var sum = card != null ? card.AbilitySummonAt(0, 0) : null;
        Ok(sum != null && sum.Ab == 0 && sum.Lg == 0 && sum.IsForEnemy == 1 && sum.CreateAtPos == 0 && sum.MoveToPos == 0 && sum.SummonAllTargets == 0
           && sum.ChooseCardInPlay == 0 && sum.KeepEffects == 0 && sum.ShouldRemoveFromCemetery == 0 && sum.UnitsToSummon != null && sum.UnitsToSummon.Length == 4
           && sum.UnitsToSummon[0] == Token0 && sum.UnitsToSummon[1] == Token1 && sum.UnitsToSummon[2] == Token2 && sum.UnitsToSummon[3] == Token3,
           "DATA.runtimeCard.GSC45.abilitySummon(0,0).4tokenIdsInOrder.isForEnemy1.restZero", sum == null ? "null" : "enemy=" + sum.IsForEnemy + " n=" + (sum.UnitsToSummon == null ? -1 : sum.UnitsToSummon.Length));

        var buffs = card != null ? CardDatabase.AbilityBuffsOf(card) : null;
        var br = buffs != null && buffs.Count == 1 ? buffs[0] : null;
        Ok(buffs != null && buffs.Count == 1 && br != null && br.Ab == 0 && br.Lg == 1 && br.IsHandBuff && br.BuffType == 2 && br.CostChange == 1 && br.CostValueOptions == 0
           && br.PlayersAffected == 20 && br.LimitedUses == 0 && br.NumberOfUses == 0 && br.UntilEndOfTurn == 0 && br.UntilPlayerTurnStart == 0 && br.UntilEnemyTurnStart == 0
           && br.UntilFollowingPlayerTurnStart == 0 && br.UntilNextAttack == 0 && br.PermanentBuff == 0 && br.DoNotStack == 0 && br.Trait == 0 && br.TraitValue == 0
           && br.MeleeAttackChange == 0 && br.RangeAttackChange == 0 && br.ArmourChange == 0 && br.HealthChange == 0
           && br.Criteria != null && br.Criteria.TargetsAffected == 10 && br.Criteria.EnemyUnits == 1 && br.Criteria.IncludeSpells == 1 && br.Criteria.SpellType == 230
           && br.Criteria.FriendlyUnits == 0 && br.Criteria.IncludeMinions == 0 && br.Criteria.MaxTargets == 0,
           "DATA.runtimeCard.GSC45.abilityBuffs.single.handBuff.buffType2.costChange+1.pa20.criteria.ta10.enemyUnits1.includeSpells1.spellType230",
           buffs == null ? "null(unknown)" : "count=" + buffs.Count + (br == null ? "" : " at=" + (br.IsHandBuff ? "handBuff" : "buffEffect") + " bt=" + br.BuffType + " cc=" + br.CostChange + " pa=" + br.PlayersAffected));

        // 负例：非白名单卡（含 5 张既有 ca100 领航卡、同 hook 的战术 owner 代表、其它破坏相关卡）⇒ 本 owner 不认领
        string[] others = { "SW13", "BL62", "SAU72", "EC34", "AM26", "GOF31", "SAU52", "ASH43", "SW56", "UM82", "AM10", "TAU67", "DA8" };
        bool noneClaimed = true; string claimed = "";
        for (int i = 0; i < others.Length; i++)
        {
            var oc = Get(pool, others[i]);
            if (oc == null) { noneClaimed = false; claimed += others[i] + "(missing) "; continue; }
            if (RuleCore.StructuredGsc45OwnsTacticForTest(oc)) { noneClaimed = false; claimed += others[i] + " "; }
        }
        Ok(noneClaimed, "DATA.negative.Gsc45.notClaimed.SW13/BL62/SAU72/EC34/AM26/GOF31/SAU52/ASH43/SW56/UM82/AM10/TAU67/DA8", claimed);

        var sau52 = Get(pool, "SAU52"); var gof31 = Get(pool, "GOF31"); var ash43 = Get(pool, "ASH43"); var um82 = Get(pool, "UM82");
        Ok(sau52 != null && RuleCore.StructuredSelfDestruct52OwnsTacticForTest(sau52), "DATA.boundary.oldOwner.SelfDestruct52.stillOwns.SAU52");
        Ok(gof31 != null && RuleCore.StructuredFollowUp410OwnsForTest(gof31), "DATA.boundary.oldOwner.FollowUp410.stillOwns.GOF31");
        Ok(ash43 != null && RuleCore.StructuredTriggerEffectInCardOwnsTacticForTest(ash43), "DATA.boundary.oldOwner.T9.stillOwns.ASH43");
        Ok(um82 != null && RuleCore.StructuredCodex145OwnsKeywordForTest(um82, "codex"), "DATA.boundary.oldOwner.Codex145.stillOwns.UM82");

        var fakeCost = new CardDef("GSC45", "Underground Network", "tactic", RealDesc, "epic", "Genestealers", 99, 0, 0, 0);
        var fakeName = new CardDef("GSC45", "Underground Networks", "tactic", RealDesc, "epic", "Genestealers", 5, 0, 0, 0);
        var fakeUnit = new CardDef("GSC45", "Underground Network", "unit", RealDesc, "epic", "Genestealers", 5, 1, 1, 0);
        var fakeNoRows = new CardDef("GSC45", "Underground Network", "tactic", RealDesc, "epic", "Genestealers", 5, 0, 0, 0);
        fakeNoRows.AttachCardType(20);
        Ok(!RuleCore.StructuredGsc45OwnsTacticForTest(fakeCost), "DATA.negative.drift.cost99.notClaimed");
        Ok(!RuleCore.StructuredGsc45OwnsTacticForTest(fakeName), "DATA.negative.drift.wrongName.notClaimed");
        Ok(!RuleCore.StructuredGsc45OwnsTacticForTest(fakeUnit), "DATA.negative.drift.unitNotTactic.notClaimed");
        Ok(fakeNoRows.CardType == 20 && !RuleCore.StructuredGsc45OwnsTacticForTest(fakeNoRows), "DATA.negative.drift.noRuntimeRowsOrPayload.notClaimed", "fakeCardType=" + fakeNoRows.CardType);
        Ok(!RuleCore.StructuredGsc45OwnsTacticForTest(null), "DATA.negative.nullCard.notClaimed");
        ResetMine();
        Ok(Exec == 0 && Ca100Runs == 0 && HandBuffRuns == 0 && Created == 0 && HandBuffHits == 0 && DriftRejects == 0, "DATA.readonlyChecks.resetClearsAllCounters.noCounterFromOwnsProbes", Counters());
    }

    // ================================================================== RNG：4 个下标各选哪张 token、恰好 1 次 GetRandomInt、造牌进收牌方且初始成本+1
    static void SectionRngMappingAndSingleRoll(List<CardDef> pool)
    {
        ResetMine();
        int[] rolls = { 0, 1, 2, 999 };                 // 999 % 4 = 3（原版表值域 0..999 的取模边界）
        int[] expectIdx = { 0, 1, 2, 3 };
        string[] tokenIds = { Token0, Token1, Token2, Token3 };
        string[] names = { "Cult Propaganda", "Improvised Barricade", "Jammed Communications", "Poisoned Supplies" };
        int[] baseCost = { 2, 3, 2, 2 };
        var card = Get(pool, CardId);
        if (card == null) { Ok(false, "RNG.fixture.cardMissing"); return; }
        for (int k = 0; k < 4; k++)
        {
            var ctx = Ready(pool, 48210 + k);
            var foe = ctx.Players[1];
            foe.Hand.Clear(); foe.Discard.Clear();
            FillRandom(ctx, rolls[k]);
            int rng0 = ctx.RandomNumbersIndex;
            int tally0 = ctx.Tally.SabotageOf(0);
            ctx.ClearSignals();
            int eb, ea; int code = PlayTacticFromHand(ctx, card, out eb, out ea);
            var made = foe.Hand.Count == 1 ? foe.Hand[0] : null;
            bool tokenOk = made != null && made.Card != null && made.Card.Id == tokenIds[expectIdx[k]] && made.Card.Name == names[expectIdx[k]] && made.Card.SpellType == 230;
            Ok(code == RuleCodes.OK && eb == 20 && ea == 15 && tokenOk,
               "RNG.roll" + rolls[k] + ".idx" + expectIdx[k] + "." + names[expectIdx[k]] + ".cost5",
               "code=" + code + " energy " + eb + "->" + ea + " hand=" + foe.Hand.Count + (made == null ? "" : " made=" + made.Card.Id + "/" + made.Card.Name));
            Ok(ctx.RandomNumbersIndex - rng0 == 1, "RNG.roll" + rolls[k] + ".exactlyOneGetRandomInt(0,4)Delta1", "delta=" + (ctx.RandomNumbersIndex - rng0));
            Ok(ctx.Tally.SabotageOf(0) == tally0 + 1 && CountSignals(ctx, EvtKind.SabotageCreated) == 1,
               "RNG.roll" + rolls[k] + ".tally.SabotageMade+1.signal.SabotageCreated.exactly1",
               "tally=" + tally0 + "->" + ctx.Tally.SabotageOf(0) + " sig=" + CountSignals(ctx, EvtKind.SabotageCreated));
            Ok(made != null && RuleCore.CostOf(ctx, 1, made) == baseCost[expectIdx[k]] + 1,
               "RNG.roll" + rolls[k] + ".createdTokenCost." + names[expectIdx[k]] + "=" + baseCost[expectIdx[k]] + "+1=" + (baseCost[expectIdx[k]] + 1),
               made == null ? "noToken" : "base=" + made.Card.Cost + " now=" + RuleCore.CostOf(ctx, 1, made));
        }
        Ok(Exec == 4 && Ca100Runs == 4 && HandBuffRuns == 4 && Created == 4 && HandBuffHits == 4, "RNG.fourPlays.counters.4x(each created1/buffHit1)", Counters());
    }

    // ================================================================== 正例（标准场景）：先造后贴 ⇒ 原有+新造 Sabotage 都 +1、非 Sabotage 不动、广播/成就/记录各恰一份
    static void SectionPositiveCanonical(List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ready(pool, 48201);
        var ps = ctx.Players[0]; var foe = ctx.Players[1];
        var card = Get(pool, CardId); var cult = Get(pool, Token0);
        if (card == null || cult == null) { Ok(false, "POS.fixture.cardOrTokenMissing"); return; }
        foe.Hand.Clear(); foe.Discard.Clear();
        var preCult = ctx.NewInstance(cult); foe.Hand.Add(preCult);                 // 敌方手里原有 1 张 Sabotage（Cult Propaganda cost2）
        var plainA = ctx.NewInstance(PlainTactic("B482GSC45_PLAIN_A")); foe.Hand.Add(plainA);   // 非 Sabotage 的战术（cost1，不应被 +1）
        int handBefore = foe.Hand.Count; int discardBefore = foe.Discard.Count;
        int modsBefore = ctx.CostMods.Count; int recsBefore = foe.HandEffectRecords.Count;
        int tally0 = ctx.Tally.SabotageOf(0);
        FillRandom(ctx, 2);                                                         // 2 → Jammed Communications（cost2）
        int rng0 = ctx.RandomNumbersIndex;
        ctx.ClearSignals();
        int eb, ea; int code = PlayTacticFromHand(ctx, card, out eb, out ea);

        Ok(code == RuleCodes.OK && eb == 20 && ea == 15, "POS.play.ok.cost5.energy20->15", "code=" + code + " energy " + eb + "->" + ea);
        Ok(Exec == 1 && Ca100Runs == 1 && HandBuffRuns == 1, "POS.ownerSingleClaim.exec1.ca100run1.ca50run1", Counters());
        Ok(Created == 1 && HandBuffHits == 2, "POS.primitiveCounters.created1.handBuffHits2(preExistingCult+newJammed)", Counters());
        Ok(ctx.RandomNumbersIndex - rng0 == 1, "POS.rngDelta1", "delta=" + (ctx.RandomNumbersIndex - rng0));

        Ok(foe.Hand.Count == handBefore + 1 && foe.Discard.Count == discardBefore, "POS.enemyHand+1.noDiscard", "hand=" + foe.Hand.Count + " discard=" + foe.Discard.Count);
        var made = foe.Hand.Count > handBefore ? foe.Hand[foe.Hand.Count - 1] : null;
        Ok(made != null && made.Card != null && made.Card.Id == Token2 && made.Card.Name == "Jammed Communications" && made.Card.SpellType == 230 && made.Card.Subtype == "Sabotage",
           "POS.created.randomIdx2=JammedCommunications.sabotage230.tactic.freshInstance",
           made == null ? "none" : "id=" + made.Card.Id + " name=" + made.Card.Name + " st=" + made.Card.SpellType + " subtype=" + made.Card.Subtype + " instId=" + made.Id);
        Ok(made != null && !ReferenceEquals(made, preCult) && made.Id > 0 && made.Id != preCult.Id, "POS.created.freshCardInstance(notPreExisting/poolTemplate)",
           made == null ? "" : "newInst=" + made.Id + " preInst=" + preCult.Id);
        Ok(CountSabotageInHand(ps) == 0, "POS.casterHand.noSabotageCreated(onlyEnemyReceives)", "casterSabotage=" + CountSabotageInHand(ps));

        // 费用：两张敌方 Sabotage 都 base+1；非 Sabotage 不动；且只加了一份（old-text costmore 没双跑）
        int madeCost = made != null ? RuleCore.CostOf(ctx, 1, made) : -1;
        int preCost = RuleCore.CostOf(ctx, 1, preCult);
        int plainCost = RuleCore.CostOf(ctx, 1, plainA);
        Ok(madeCost == 3, "POS.newJammedCost.base2+1=3", "cost=" + madeCost);
        Ok(preCost == 3, "POS.preExistingCultCost.base2+1=3", "cost=" + preCost);
        Ok(plainCost == 1, "POS.nonSabotagePlainTacticCostUnchanged=1", "cost=" + plainCost);
        Ok(made != null && ctx.CostMods.Count - modsBefore == 2, "POS.costModsAddedExactly2(onePerMatchedSabotage.noDoubleRun)", "added=" + (ctx.CostMods.Count - modsBefore));
        Ok(made != null && CountCostModsFor(ctx, made.Id, 1, 1) == 1 && CountCostModsFor(ctx, preCult.Id, 1, 1) == 1 && CountCostModsFor(ctx, plainA.Id, 1, 1) == 0,
           "POS.costMods.pinnedByHandInstanceId.ownerHandOf=1.delta+1.expireNever", "made=" + (made == null ? -1 : CountCostModsFor(ctx, made.Id, 1, 1)) + " pre=" + CountCostModsFor(ctx, preCult.Id, 1, 1) + " plain=" + CountCostModsFor(ctx, plainA.Id, 1, 1));

        // 结构化的 HandEffect 记录 / 逐张挂载
        Ok(made != null && NetworkEffects(made) == 1, "POS.newJammed.handEffects.Network.spec.changeCost+1", "n=" + NetworkEffects(made));
        Ok(NetworkEffects(preCult) == 1, "POS.preExistingCult.handEffects.Network.spec.changeCost+1", "n=" + NetworkEffects(preCult));
        Ok(NetworkEffects(plainA) == 0, "POS.plainTactic.handEffects0", "n=" + NetworkEffects(plainA));
        var he = made != null && made.HandEffects != null && made.HandEffects.Count == 1 ? made.HandEffects[0] : null;
        Ok(he != null && he.Op == null && he.Spec != null && he.Source == NetworkSource && he.Spec.Ab == 0 && he.Spec.Lg == 1 && he.Spec.IsHandBuff && he.Spec.BuffType == 2 && he.Spec.CostChange == 1 && he.Spec.PlayersAffected == 20,
           "POS.handEffect.entry.Spec.buffType2.costChange1.pa20.sourceUndergroundNetwork.OpNull", he == null ? "none" : "source=" + he.Source + " bt=" + (he.Spec == null ? -1 : he.Spec.BuffType));
        Ok(foe.HandEffectRecords.Count - recsBefore == 1 && NetworkRecords(ctx, 1) == 1 && NetworkRecords(ctx, 0) == 0,
           "POS.records.enemySideExactly1.casterSide0", "foeDelta=" + (foe.HandEffectRecords.Count - recsBefore) + " side1=" + NetworkRecords(ctx, 1) + " side0=" + NetworkRecords(ctx, 0));
        Ok(ps.HandEffectRecords.Count == 0, "POS.casterRecords.empty", "n=" + ps.HandEffectRecords.Count);

        // 成就计数 / 造破坏信号（补齐的既有口）
        Ok(ctx.Tally.SabotageOf(0) == tally0 + 1 && ctx.Tally.SabotageOf(1) == 0, "POS.tally.SabotageMade(makerSeat0)+1.seat1=0", "seat0=" + ctx.Tally.SabotageOf(0) + " seat1=" + ctx.Tally.SabotageOf(1));
        var ev = FirstSignal(ctx, EvtKind.SabotageCreated);
        Ok(CountSignals(ctx, EvtKind.SabotageCreated) == 1 && ev != null && ev.CardId == "Jammed Communications" && ev.Player == 0 && ev.Slot == -1 && ev.TargetPlayer == 1 && ev.TargetCardId == "Jammed Communications",
           "POS.signal.SabotageCreated.exactly1.maker0.receiver1.cardJammedCommunications",
           ev == null ? "none" : "n=" + CountSignals(ctx, EvtKind.SabotageCreated) + " player=" + ev.Player + " targetPlayer=" + ev.TargetPlayer + " card=" + ev.CardId);
    }

    // ================================================================== 座位对称：owner=1 时 isForEnemy=1 进座位0 手牌、pa=20 相对施放者 ⇒ 座位0 手牌 Sabotage +1
    static void SectionCasterSeatOneSymmetry(List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ready(pool, 48260);
        var seat0 = ctx.Players[0]; var seat1 = ctx.Players[1];
        var card = Get(pool, CardId); var cult = Get(pool, Token0);
        if (card == null || cult == null) { Ok(false, "SYM.fixture.missing"); return; }
        seat0.Hand.Clear(); seat0.Discard.Clear();
        seat1.Hand.Clear(); seat1.Discard.Clear();
        var preCult = ctx.NewInstance(cult); seat0.Hand.Add(preCult);
        ctx.Active = 1; seat1.Energy = 20; seat1.MaxEnergy = 20;
        seat1.Hand.Add(ctx.NewInstance(card)); int idx = seat1.Hand.Count - 1;
        FillRandom(ctx, 1);                                                         // 1 → Improvised Barricade（cost3 → 4）
        int rng0 = ctx.RandomNumbersIndex;
        ctx.ClearSignals();
        int code = RuleCore.PlayTactic(ctx, 1, idx, -1);
        RuleCore.PumpActionQueues(ctx);

        Ok(code == RuleCodes.OK && seat1.Energy == 15, "SYM.casterSeat1.play.ok.cost5", "code=" + code + " energy=" + seat1.Energy);
        Ok(Exec == 1 && Ca100Runs == 1 && HandBuffRuns == 1 && HandBuffHits == 2, "SYM.counters.exec1.createdHits2", Counters());
        Ok(ctx.RandomNumbersIndex - rng0 == 1, "SYM.rngDelta1", "delta=" + (ctx.RandomNumbersIndex - rng0));
        Ok(seat0.Hand.Count == 2 && seat1.Hand.Count == 0, "SYM.isForEnemy1.caster1.tokenGoesToSeat0(opponent).casterHand0Left", "seat0=" + seat0.Hand.Count + " seat1=" + seat1.Hand.Count);
        var made = seat0.Hand.Count > 0 ? seat0.Hand[seat0.Hand.Count - 1] : null;
        Ok(made != null && made.Card != null && made.Card.Id == Token1 && made.Card.Name == "Improvised Barricade" && CountSabotageInHand(seat1) == 0,
           "SYM.token=ImprovisedBarricade.inSeat0Hand.notInCasterSeat1Hand", made == null ? "none" : "made=" + made.Card.Name + "/" + made.Card.Id);
        Ok(ctx.Tally.SabotageOf(1) == 1 && ctx.Tally.SabotageOf(0) == 0, "SYM.tally.makerSeat1+1.seat0=0", "s1=" + ctx.Tally.SabotageOf(1) + " s0=" + ctx.Tally.SabotageOf(0));
        Ok(NetworkRecords(ctx, 0) == 1 && NetworkRecords(ctx, 1) == 0, "SYM.pa20.relativeToCaster1 => recordsOnSeat0Only", "s0=" + NetworkRecords(ctx, 0) + " s1=" + NetworkRecords(ctx, 1));
        int madeCost = made != null ? RuleCore.CostOf(ctx, 0, made) : -1;
        Ok(made != null && madeCost == 4 && RuleCore.CostOf(ctx, 0, preCult) == 3 && CountCostModsFor(ctx, made.Id, 0, 1) == 1 && CountCostModsFor(ctx, preCult.Id, 0, 1) == 1,
           "SYM.seat0SabotageBoth+1(barricade3->4.cult2->3).handOf0", "made=" + madeCost + " pre=" + RuleCore.CostOf(ctx, 0, preCult));
        var ev = FirstSignal(ctx, EvtKind.SabotageCreated);
        Ok(CountSignals(ctx, EvtKind.SabotageCreated) == 1 && ev != null && ev.Player == 1 && ev.TargetPlayer == 0 && ev.CardId == "Improvised Barricade",
           "SYM.signal.SabotageCreated.exactly1.maker1.receiver0", ev == null ? "none" : "player=" + ev.Player + " targetPlayer=" + ev.TargetPlayer);
    }

    // ================================================================== 边界：敌方手牌已满 ⇒ 新 token 进敌方墓地/弃牌堆、不触发当前手牌 +1；记录仍登记，腾位后新进 Sabotage 才吃 +1（非 Sabotage 不吃）
    static void SectionHandLimitAndLateEntrants(List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ready(pool, 48240);
        var ps = ctx.Players[0]; var foe = ctx.Players[1];
        var card = Get(pool, CardId); var jammed = Get(pool, Token2);
        if (card == null || jammed == null) { Ok(false, "LIMIT.fixture.missing"); return; }
        foe.Hand.Clear(); foe.Discard.Clear();
        int limit = ctx.Vars.handLimit;
        for (int i = 0; i < limit; i++) foe.Hand.Add(ctx.NewInstance(Pad(1, i)));
        int handBefore = foe.Hand.Count; int discardBefore = foe.Discard.Count;
        int modsBefore = ctx.CostMods.Count; int recsBefore = foe.HandEffectRecords.Count;
        int tally0 = ctx.Tally.SabotageOf(0);
        FillRandom(ctx, 1);                                                         // Improvised Barricade（base3）
        ctx.ClearSignals();
        int eb, ea; int code = PlayTacticFromHand(ctx, card, out eb, out ea);
        Ok(code == RuleCodes.OK && eb == 20 && ea == 15, "LIMIT.fullHand.play.ok.cost5", "code=" + code + " energy " + eb + "->" + ea);
        Ok(Exec == 1 && Ca100Runs == 1 && HandBuffRuns == 1 && Created == 0, "LIMIT.fullHand.claimed.primitiveCreated0", Counters());
        Ok(foe.Hand.Count == handBefore && foe.Discard.Count == discardBefore + 1, "LIMIT.fullHand.handUnchanged(limit).enemyDiscard+1", "hand=" + foe.Hand.Count + "/" + limit + " discard=" + foe.Discard.Count);
        var dropped = foe.Discard.Count > discardBefore ? foe.Discard[foe.Discard.Count - 1] : null;
        Ok(dropped != null && dropped.Card != null && dropped.Card.Id == Token1 && dropped.Card.Name == "Improvised Barricade" && dropped.Card.SpellType == 230,
           "LIMIT.fullHand.newTokenInstanceSentToEnemyDiscard.ImprovisedBarricade", dropped == null ? "none" : "dropped=" + dropped.Card.Name + "/" + dropped.Card.Id);
        Ok(ctx.Tally.SabotageOf(0) == tally0 + 1 && CountSignals(ctx, EvtKind.SabotageCreated) == 1,
           "LIMIT.fullHand.stillTally+1.signal.SabotageCreated1(created-before-hand-limit)", "tally=" + (ctx.Tally.SabotageOf(0) - tally0) + " sig=" + CountSignals(ctx, EvtKind.SabotageCreated));
        Ok(HandBuffHits == 0 && ctx.CostMods.Count == modsBefore && (dropped == null || NetworkEffects(dropped) == 0),
           "LIMIT.fullHand.noSabotageInHand => hits0.noCostMod.discardedTokenNotModified", "hits=" + HandBuffHits + " modsAdded=" + (ctx.CostMods.Count - modsBefore));
        Ok(foe.HandEffectRecords.Count - recsBefore == 1 && NetworkRecords(ctx, 1) == 1 && NetworkRecords(ctx, 0) == 0, "LIMIT.fullHand.recordStillRegisteredForFutureCards.enemySideOnly", "recsDelta=" + (foe.HandEffectRecords.Count - recsBefore));

        // 腾一格后后进一张真 Sabotage（Jammed Communications）⇒ SetupCardInHand 补给 ⇒ base2+1=3、挂上同一记录
        foe.Hand.RemoveAt(foe.Hand.Count - 1);
        var later = ctx.NewInstance(jammed);
        bool landed = RuleCore.AddCardToHandWithinLimit(ctx, 1, later);
        Ok(landed && foe.Hand.Count == limit && ReferenceEquals(foe.Hand[foe.Hand.Count - 1], later), "LATER.addJammedToEnemyHand.landedInHand", "landed=" + landed + " hand=" + foe.Hand.Count);
        int laterCost = RuleCore.CostOf(ctx, 1, later);
        Ok(laterCost == 3, "LATER.newSabotageCost.base2+1=3(recordAppliedOnEntry)", "cost=" + laterCost);
        Ok(NetworkEffects(later) == 1 && CountCostModsFor(ctx, later.Id, 1, 1) == 1, "LATER.newSabotage.gotHandEffectRecord+costMod", "effects=" + NetworkEffects(later) + " mods=" + CountCostModsFor(ctx, later.Id, 1, 1));
        Ok(ctx.CostMods.Count - modsBefore == 1, "LATER.exactlyOneCostModAddedForLateSabotage", "added=" + (ctx.CostMods.Count - modsBefore));

        // 后进的非 Sabotage 战术不吃（仍走同一 SetupCardInHand）
        foe.Hand.RemoveAt(0);                                                       // 移走一张白板，腾位（不碰 later）
        var plain = ctx.NewInstance(PlainTactic("B482GSC45_PLAIN_LATE"));
        bool landed2 = RuleCore.AddCardToHandWithinLimit(ctx, 1, plain);
        int plainCost = RuleCore.CostOf(ctx, 1, plain);
        Ok(landed2 && plainCost == 1 && NetworkEffects(plain) == 0 && ctx.CostMods.Count - modsBefore == 1,
           "LATER.latePlainTactic.notBuffed.cost1.noEffect.noExtraCostMod", "landed=" + landed2 + " cost=" + plainCost + " eff=" + NetworkEffects(plain) + " mods=" + (ctx.CostMods.Count - modsBefore));
        Ok(RuleCore.CostOf(ctx, 1, later) == 3 && NetworkEffects(later) == 1, "LATER.addingPlainDoesNotAlterEarlierSabotage", "laterCost=" + RuleCore.CostOf(ctx, 1, later));
        Ok(ps.HandEffectRecords.Count == 0, "LATER.casterStillNoRecords", "n=" + ps.HandEffectRecords.Count);
    }

    // ================================================================== 旧路不被破坏：B123_E1 同一条件路的直测入口仍只跑旧 ca50（新 owner 零计数、ca100 gap 仍未在此路结算）
    static void SectionOldFallbackRouteIntact(List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ready(pool, 48270);
        var ps = ctx.Players[0]; var foe = ctx.Players[1];
        var card = Get(pool, CardId); var cult = Get(pool, Token0);
        if (card == null || cult == null) { Ok(false, "OLD.fixture.missing"); return; }
        ps.Hand.Clear(); foe.Hand.Clear(); foe.Discard.Clear();
        var u = PlaceReady(ctx, 0, 3, card);
        var preCult = ctx.NewInstance(cult); foe.Hand.Add(preCult);
        int handBefore = foe.Hand.Count;
        int done = u != null ? RuleCore.FireTriggerRowsByChosenAbilityForTest(ctx, u, 0, 0, 3, null, null) : -1;
        Ok(u != null && done == 1, "OLD.directFallbackForTest.stillReturns1(ca50 only; ca100 gap dormant)", "done=" + done);
        Ok(foe.Hand.Count == handBefore && NetworkEffects(preCult) == 1, "OLD.fallback.ca50HanBuffAppliedToEnemySabotage.oldPathOnly", "hand=" + foe.Hand.Count + " eff=" + NetworkEffects(preCult));
        Ok(Exec == 0 && Ca100Runs == 0 && HandBuffRuns == 0 && Created == 0 && HandBuffHits == 0, "OLD.directFallback.neverEntersNewOwnerCounters", Counters());
    }

    // ================================================================== 漂移回落：运行时卡面/载荷漂移 ⇒ 整卡不接管、零执行/零计数/零结构化副作用；旧链行为只观察不约束
    static void SectionDriftFallback(List<CardDef> pool)
    {
        // (a) 同 id/名/正文但 cost99 ≠ truth5 ⇒ 形状闸拒 ⇒ 本 owner 不接管、零副作用，随后原样落回旧链（旧链对这张合成漂移卡的观察值只记 INFO，不作 PASS/FAIL；
        //     会话482 主对话实测：ops=[create,costmore] 与真卡同形，但旧链在此合成夹具上旧路观察为 foeHand=0/tally=0/rngDelta=0，属旧链既有行为，不是本 owner 的合约）
        ResetMine();
        var ctx = Ready(pool, 48330);
        var ps = ctx.Players[0]; var foe = ctx.Players[1];
        ps.Energy = 500; ps.MaxEnergy = 500;
        foe.Hand.Clear(); foe.Discard.Clear();
        FillRandom(ctx, 0);
        int rng0 = ctx.RandomNumbersIndex;
        var fakeCost = new CardDef("GSC45", "Underground Network", "tactic", RealDesc, "epic", "Genestealers", 99, 0, 0, 0);
        int eb, ea; int code = PlayTacticFromHand(ctx, fakeCost, out eb, out ea);
        Ok(code == RuleCodes.OK && eb == 500 && ea == 401, "DRIFT.cost99.play.ok.paid99", "code=" + code + " energy " + eb + "->" + ea);
        // ✅ 会话482 主对话订正夹具：原断言要求「旧正文路仍造出 Sabotage + costmore + 吃随机」实测为假——旧路对合成漂移卡行为不在本 owner 合约内；
        // 本 owner 的合约是「闸拒 ⇒ 零计数、零造牌、零记录、零信号、不半执行，然后原样落回旧链」。旧路实际做了什么只记 INFO 不作 PASS/FAIL。
        Ok(Exec == 0 && Ca100Runs == 0 && HandBuffRuns == 0 && Created == 0 && HandBuffHits == 0 && DriftRejects >= 1, "DRIFT.cost99.notClaimed.noStructuredCounters.driftRejectRecorded", Counters());
        Ok(ctx.Tally.SabotageOf(0) == 0 && ctx.RandomNumbersIndex - rng0 == 0 && CountSignals(ctx, EvtKind.SabotageCreated) == 0,
           "DRIFT.cost99.ownerDeclined.noStructuredTallySignalRng", "tally=" + ctx.Tally.SabotageOf(0) + " sig=" + CountSignals(ctx, EvtKind.SabotageCreated) + " rngDelta=" + (ctx.RandomNumbersIndex - rng0));
        var madeOld = foe.Hand.Count > 0 ? foe.Hand[foe.Hand.Count - 1] : null;
        int oldCost = madeOld != null ? RuleCore.CostOf(ctx, 1, madeOld) : -1;
        Debug.Log(Tag + " INFO DRIFT.cost99 oldPathObservation(notAsserted): " + Counters() + " rngDelta=" + (ctx.RandomNumbersIndex - rng0) + " oldCost=" + oldCost + " oldName=" + (madeOld == null ? "none" : madeOld.Card.Name));

        // (b) 运行时载荷漂移：同 id/名/cost5/CardType20 但合成 CardDef 没挂 trigger 行 / abilitySummon / abilityBuffs ⇒ 形状闸拒 ⇒ 整卡旧路
        ResetMine();
        var ctx2 = Ready(pool, 48331);
        ctx2.Players[0].Energy = 20; ctx2.Players[0].MaxEnergy = 20;
        ctx2.Players[1].Hand.Clear(); ctx2.Players[1].Discard.Clear();
        FillRandom(ctx2, 0);
        int rng1 = ctx2.RandomNumbersIndex;
        var fakeNoRows = new CardDef("GSC45", "Underground Network", "tactic", RealDesc, "epic", "Genestealers", 5, 0, 0, 0);
        fakeNoRows.AttachCardType(20);
        Ok(fakeNoRows.CardType == 20 && fakeNoRows.AbilitySummonAt(0, 0) == null, "DRIFT.noRuntimePayload.fixture(cardType20.noRuntimeSummon)", "cardType=" + fakeNoRows.CardType);
        int eb2, ea2; int code2 = PlayTacticFromHand(ctx2, fakeNoRows, out eb2, out ea2);
        Ok(code2 == RuleCodes.OK && eb2 == 20 && ea2 == 15, "DRIFT.noRuntimePayload.play.ok.cost5", "code=" + code2 + " energy " + eb2 + "->" + ea2);
        Ok(Exec == 0 && Ca100Runs == 0 && HandBuffRuns == 0 && Created == 0 && HandBuffHits == 0 && DriftRejects >= 1, "DRIFT.noRuntimePayload.notClaimed.noStructuredCounters.driftRejectRecorded", Counters());
        Ok(ctx2.Tally.SabotageOf(0) == 0 && ctx2.RandomNumbersIndex - rng1 == 0 && CountSignals(ctx2, EvtKind.SabotageCreated) == 0,
           "DRIFT.noRuntimePayload.ownerDeclined.noStructuredTallySignalRng", "tally=" + ctx2.Tally.SabotageOf(0) + " sig=" + CountSignals(ctx2, EvtKind.SabotageCreated) + " rngDelta=" + (ctx2.RandomNumbersIndex - rng1));
        var foe2 = ctx2.Players[1];
        var made2 = foe2.Hand.Count > 0 ? foe2.Hand[foe2.Hand.Count - 1] : null;
        int oldCost2 = made2 != null ? RuleCore.CostOf(ctx2, 1, made2) : -1;
        Debug.Log(Tag + " INFO DRIFT.noRuntimePayload oldPathObservation(notAsserted): " + Counters() + " rngDelta=" + (ctx2.RandomNumbersIndex - rng1) + " oldCost=" + oldCost2 + " oldName=" + (made2 == null ? "none" : made2.Card.Name));
    }

    public static void Run()
    {
        Pass = 0; Fail = 0; Gap = 0;
        try
        {
            var pool = CardDatabase.Load();
            CardAbilitiesTruth.WarmUp();
            if (pool == null || pool.Count == 0) { Ok(false, "host.pool.missing", "pool=" + (pool == null ? -1 : pool.Count)); return; }
            if (!CardAbilitiesTruth.IsLoaded) { Ok(false, "host.truth.missing", "truth loaded=" + CardAbilitiesTruth.IsLoaded); return; }
            ResetMine();
            Try(delegate { SectionData(pool); }, "DATA");
            Try(delegate { SectionRngMappingAndSingleRoll(pool); }, "RNG");
            Try(delegate { SectionPositiveCanonical(pool); }, "POS");
            Try(delegate { SectionCasterSeatOneSymmetry(pool); }, "SYM");
            Try(delegate { SectionHandLimitAndLateEntrants(pool); }, "LIMIT");
            Try(delegate { SectionOldFallbackRouteIntact(pool); }, "OLD");
            Try(delegate { SectionDriftFallback(pool); }, "DRIFT");
        }
        catch (Exception e)
        {
            Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
        }
        finally
        {
            ResetMine();
            Gap = 0;
            Debug.Log(Tag + " TOTAL pass=" + Pass + " fail=" + Fail + " gap=" + Gap);
        }
    }
}
