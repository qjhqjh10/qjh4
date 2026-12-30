// B480_SelfDestruct52_Assert.cs — 会话480 · B13 trigger0 → ca260 triggerEffectInCard → 模板 trigger0(boardCriteria 闸) ca15 doDamageAndDestroySelf（SAU52 Self-Destruction · SAU52|normal|0|0）行为级断言
//
// 口径：正例全部走真实生产入口 `RuleCore.PlayTactic(ctx, 0, handIdx, -1)`（真卡池 `CardDatabase.Load()` + 真 `NewBattle`/`BeginTurn`/`PlayTactic`/`PumpActionQueues`），
//   不直调本 owner 的执行体；读数只读真实 UnitState（Health / IsAlive / Board）与本 owner 自有诊断计数 + ctx.RandomNumbersIndex 游标增量。
//   原版语义（详见 Core/StructuredAbility_SelfDestruct52.cs 头注；Editor 断言只钉本引擎的可观察结果，**不是原版动态对拍**）：
//     · 外层：只己方在场、非残骸、卡种部队、卡 id == "SAU1"（Canoptek Scarab）；不含督军/其它友方/敌方 SAU1/残骸。
//     · 每只外层甲虫各自立即跑模板 trigger0：
//         boardCriteria：对 T 的敌方池（hero+minions+remnants，未将死 cond220 ex1）做一次带 maxTargets=1 的 GetTargets：
//           合法敌人数 N≥1 才过闸；N>1 时这次「预检」先消耗 1 个随机，N==1 不掷；N==0 不过闸（甲虫不标记、不出伤、不掷逻辑骰）。
//         ca15：过闸后对同一敌方池再 GetTargets 一次（N>1 再消耗 1 个随机；N==1 不掷）取 1 个目标，固定造成 3 点伤害（type Normal，不掷伤害骰），
//               随后该甲虫自我摧毁（不记给任何杀手的击杀、绕过护甲/幸存者）。
//     · 随机消耗（每次 SAU52 结算）：N_in>1 的每只过闸甲虫 = 2 个（预检 1 + 选目标 1）；N_in==1 的每只 = 0 个；被闸挡下的 = 0 个。
//   夹具里的随机表整表填 0/1 或按游标改单格：N=2 时 GetRandomInt(0,2) 取 `RandomNumbers[cursor%100] % 2` ⇒ 0 选池第 0 个（敌方部队），1 选第 1 个（敌方督军）。
// 预计调用：Unity -batchmode -quit -projectPath <工作树>/Unity/MyGame -executeMethod B480_SelfDestruct52_Assert.Run -logFile <日志>
// TAG `[B480SAUSELF]`。本文件由子代理按当前主仓源码编写，**未运行 Unity/Editor/Player/游戏**；PASS/FAIL/GAP 由主对话实跑裁决。
using System;
using System.Collections.Generic;
using RuleEngine;
using UnityEngine;

public static class B480_SelfDestruct52_Assert
{
    const string Tag = "[B480SAUSELF]";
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
    static int Exec { get { return RuleCore.StructuredSelfDestruct52ExecutionsForTest; } }
    static int TmplCalls { get { return RuleCore.StructuredSelfDestruct52TemplateTriggersForTest; } }
    static int TmplFires { get { return RuleCore.StructuredSelfDestruct52TemplateFiresForTest; } }
    static int GateRejects { get { return RuleCore.StructuredSelfDestruct52BoardGateRejectsForTest; } }
    static void ResetMine() { RuleCore.ResetStructuredSelfDestruct52ForTest(); }

    static CardDef Pad(int p, int i)
    {
        return new CardDef("B480SD52_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0);
    }
    static CardDef PreyCard(string id, int hp)
    {
        return new CardDef(id, id, "unit", "", "common", "Test", 1, 0, hp, 0);
    }

    /// <summary>合成双方督军（白板 30 血）+ 真卡池；清空起手/牌库/弃牌；各垫 24 张白板防疲劳（同 B479/B480 夹具）。</summary>
    static BattleContext NewCtx(List<CardDef> pool, int seed)
    {
        var d0 = new List<CardDef> { new CardDef("B480SD52_HERO0", "Hero0", "hero", "", null, "Test", 0, 0, 30, 0, null, subtype: "Warlord") };
        var d1 = new List<CardDef> { new CardDef("B480SD52_HERO1", "Hero1", "hero", "", null, "Test", 0, 0, 30, 0, null, subtype: "Warlord") };
        var ctx = RuleCore.NewBattle(d0, d1, seed: seed, shuffle: false, cardPool: pool);
        RuleCore.PumpActionQueues(ctx);
        for (int p = 0; p < 2; p++)
        {
            ctx.Players[p].Hand.Clear(); ctx.Players[p].Deck.Clear(); ctx.Players[p].Discard.Clear();
            ctx.Players[p].Energy = 20; ctx.Players[p].MaxEnergy = 20;
        }
        for (int p = 0; p < 2; p++) for (int i = 0; i < 24; i++) ctx.Players[p].Deck.Add(ctx.NewInstance(Pad(p, i)));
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

    /// <summary>把一张真卡/合成卡作为已在场单位放上棋盘（不经过 PlayCard/PlayTactic ⇒ 不触发部署/Rally/Artifice 等）。</summary>
    static UnitState PlaceReady(BattleContext ctx, int p, int slot, CardDef card)
    {
        if (ctx == null || card == null || !BoardSpec.IsValid(slot) || slot == BoardSpec.WarlordSlot || ctx.Players[p].Board[slot] != null) return null;
        var u = new UnitState(ctx.NewInstance(card), false) { Exhausted = false };
        u.DeployedTurn = ctx.Turn; u.PlayOrder = ctx.TakePlayOrder(); u.SetOwnerSeat(p);
        ctx.Players[p].Board[slot] = u;
        return u;
    }

    static int WarlordHp(BattleContext ctx, int p)
    {
        return ctx != null && ctx.Players[p] != null && ctx.Players[p].Warlord != null ? ctx.Players[p].Warlord.Health : -999;
    }

    static int CountOwnAlive(BattleContext ctx, int p, string cardId)
    {
        int n = 0; var b = ctx.Players[p].Board;
        for (int s = 0; s < b.Length; s++) { var u = b[s]; if (u != null && u.IsAlive && u.Card != null && u.Card.Id == cardId) n++; }
        return n;
    }

    static bool OwnBoardContains(BattleContext ctx, int p, UnitState u)
    {
        var b = ctx.Players[p].Board;
        for (int s = 0; s < b.Length; s++) if (ReferenceEquals(b[s], u)) return true;
        return false;
    }

    /// <summary>把整张预烧随机表填成同一个值（0/1）：N=2 时任何一次 GetRandomInt(0,2) 都确定地取到池 idx = value%2。</summary>
    static void FillRandom(BattleContext ctx, int value)
    {
        for (int i = 0; i < ctx.RandomNumbers.Length; i++) ctx.RandomNumbers[i] = value;
    }

    /// <summary>真从手牌打出一张真卡到 targetSlot；能量由调用方先设好。返回 RuleCore.PlayCard 码。</summary>
    static int PlayTacticFromHand(BattleContext ctx, CardDef card, out int energyBefore, out int energyAfter, out string err)
    {
        energyBefore = energyAfter = -1; err = "";
        if (ctx == null || card == null) { err = "ctx/card null"; return -999; }
        var ps = ctx.Players[0];
        ps.Hand.Add(ctx.NewInstance(card));
        int idx = ps.Hand.Count - 1;
        energyBefore = ps.Energy;
        int code = RuleCore.PlayTactic(ctx, 0, idx, -1);
        RuleCore.PumpActionQueues(ctx);
        energyAfter = ps.Energy;
        if (code != RuleCodes.OK) err = "code=" + code;
        return code;
    }

    // ================================================================== DATA：真卡 / truth canon / 模板本体 / 负例
    static void SectionData(List<CardDef> pool)
    {
        Ok(pool != null && pool.Count >= 1142, "DATA.pool.loaded", "pool=" + (pool == null ? -1 : pool.Count));
        Ok(CardAbilitiesTruth.IsLoaded && CardAbilitiesTruth.Count >= 1351, "DATA.truth.loaded", "count=" + CardAbilitiesTruth.Count);
        var snaps = RuleCore.StructuredSelfDestruct52SnapshotsForTest();
        Ok(snaps != null && snaps.Length == 1 && snaps[0].CardId == "SAU52" && snaps[0].Name == "Self-Destruction",
           "DATA.whitelist.exactly1.SAU52", "n=" + (snaps == null ? -1 : snaps.Length));
        if (snaps == null || snaps.Length != 1) return;
        var s = snaps[0];
        var card = Get(pool, "SAU52");
        Ok(card != null && card.Name == "Self-Destruction" && card.Cost == 5 && card.CardType == 20 && !card.IsUnit,
           "DATA.card.SAU52.name.cost5.cardType20.tactic", card == null ? "missing" : "name=" + card.Name + " cost=" + card.Cost + " cardType=" + card.CardType + " isUnit=" + card.IsUnit);
        Ok(RuleCore.StructuredSelfDestruct52TemplateIdForTest("SAU52") == "a3f0dda16acf35140add842152477c94", "DATA.token.SAU52", "expect=a3f0dda16acf35140add842152477c94");
        Ok(RuleCore.StructuredSelfDestruct52TemplateIdForTest("UM82") == null && RuleCore.StructuredSelfDestruct52TemplateIdForTest("ASH43") == null && RuleCore.StructuredSelfDestruct52TemplateIdForTest("BL49") == null,
           "DATA.token.otherCards.null");
        Ok(s.TemplatePathId == 5766222747707384423L && s.TemplateId == "a3f0dda16acf35140add842152477c94" && s.Cost == 5 && s.CardType == 20 && s.TriggerNumber == 0 && s.Ca == 260 && s.RowCount == 1,
           "DATA.snapshot.SAU52.pathid/token/trigger0/ca260", "pid=" + s.TemplatePathId + " trig=" + s.TriggerNumber + " ca=" + s.Ca);
        Ok(s.TemplateCardType == 20 && s.TemplateCa == 15 && s.TemplateTa == 10 && s.TemplateMaxTargets == 1 && s.TemplateSelectMethod == 0
           && s.TemplateMinDamage == 3 && s.TemplateMaxDamage == 3 && s.TemplateDamageType == 0 && s.TemplateValueOptions == 0
           && s.TemplateCondition == 220 && s.TemplateExclude == 1,
           "DATA.snapshot.SAU52.templateShape.tacticCardType20.ca15.ta10.dmg3.type0.opt0.cond220.ex1", "tCardType=" + s.TemplateCardType + " ca=" + s.TemplateCa + " dmg=" + s.TemplateMinDamage + "/" + s.TemplateMaxDamage + "/" + s.TemplateDamageType + "/" + s.TemplateValueOptions);
        Ok(s.TemplateBoardTriggerIf == 2 && s.TemplateBoardReferenceValue == 1 && s.TemplateBoardCountOptions == 0 && s.TemplateBoardPlayerTurn == 0,
           "DATA.snapshot.SAU52.boardGate.triggerIf2.EqualOrHigher.ref1", "triggerIf=" + s.TemplateBoardTriggerIf + " ref=" + s.TemplateBoardReferenceValue);
        Ok(s.AbilityCanon == null
           && s.LogicCanon == "buff=enchantment=m_PathID=5766222747707384423;chosenAbility=260;targetCriteria=filterSpecificCards=[\"SAU1\"];friendlyUnits=1;includeMinions=1;targetsAffected=10"
           && s.TemplateAbilityCanon == "boardCriteria=countCriteria=conditionsFilter=220;enemyUnits=1;excludeCondition=1;includeHero=1;includeMinions=1;includeRemnants=1;maxTargets=1;targetsAffected=10;referenceValue=1;triggerIf=2"
           && s.TemplateLogicCanon == "buff=enchantment=m_PathID=5766222747707384423;chosenAbility=15;damage=maxDamage=3;minDamage=3;targetCriteria=conditionsFilter=220;enemyUnits=1;excludeCondition=1;includeHero=1;includeMinions=1;includeRemnants=1;maxTargets=1;targetsAffected=10",
           "DATA.snapshot.SAU52.canonStrings", "inlined canon");

        var ctx = Ready(pool, 4801);
        Ok(card != null && RuleCore.StructuredSelfDestruct52OwnsTacticForTest(card), "DATA.owns.SAU52");
        Ok(card != null && RuleCore.StructuredSelfDestruct52TemplateReadyForTest(ctx, card), "DATA.templateReady.SAU52.token");

        var tcard = CardAbilitiesTruth.Find("SAU52");
        bool truthOk = tcard != null && tcard.abilities != null && tcard.abilities.Length == 1 && tcard.abilities[0].trigger == 0
                       && tcard.abilities[0].logic != null && tcard.abilities[0].logic.Length == 1 && tcard.abilities[0].logic[0].chosenAbility == 260;
        Ok(truthOk, "DATA.truthShape.SAU52.trigger0.logic1.ca260", truthOk ? "" : "truth ability/logic shape drift");
        if (truthOk)
        {
            var ab = tcard.abilities[0];
            string liveAb = RuleCore.StructuredGatedTraitGateCanonForTest(ab);
            string liveLg = RuleCore.StructuredGatedTraitLogicCanonForTest(ab.logic[0]);
            Ok(liveAb == null && s.AbilityCanon == null, "DATA.canon.ability.SAU52.null", "live=[" + (liveAb ?? "null") + "]");
            Ok(liveLg == s.LogicCanon, "DATA.canon.logic.SAU52", "live=[" + (liveLg ?? "null") + "]");
            var tt = CardAbilitiesTruth.Find(s.TemplateId);
            bool tmplCanon = tt != null && tt.abilities != null && tt.abilities.Length == 1 && tt.abilities[0].trigger == 0 && tt.abilities[0].logic != null && tt.abilities[0].logic.Length == 1
                && RuleCore.StructuredGatedTraitGateCanonForTest(tt.abilities[0]) == s.TemplateAbilityCanon
                && RuleCore.StructuredGatedTraitLogicCanonForTest(tt.abilities[0].logic[0]) == s.TemplateLogicCanon;
            Ok(tmplCanon, "DATA.templateTruthCanon.SAU52.boardCriteria+ca15", tmplCanon ? "" : "live template truth canon differs");
        }

        var tmpl = ctx.FindEnchantmentTemplate(s.TemplateId);
        var rd = tmpl != null ? tmpl.AbilityDamageAt(0, 0) : null;
        var tset = tmpl != null ? tmpl.AbilityTargetCriteriaAt(0, 0) : null;
        var tcond = tmpl != null ? tmpl.AbilityTargetConditionAt(0, 0) : null;
        var trows = tmpl != null ? tmpl.TriggerAbilityRowsOf(0) : null;
        Ok(tmpl != null && tmpl.CardType == 20 && trows != null && trows.Length == 1 && trows[0].Ta == 10 && trows[0].Ca == 15 && trows[0].Trigger == 0 && trows[0].Ab == 0 && trows[0].Lg == 0,
           "DATA.runtimeTemplate.SAU52.tacticCardType20.trigger0row.ta10.ca15", tmpl == null ? "null" : "cardType=" + tmpl.CardType + " rows=" + (trows == null ? -1 : trows.Length));
        Ok(rd != null && rd.Min == 3 && rd.Max == 3 && rd.Type == 0 && rd.ValueOptions == 0, "DATA.runtimeTemplate.SAU52.damage{3,3,type0,opt0}", rd == null ? "null" : rd.Min + "/" + rd.Max + "/" + rd.Type + "/" + rd.ValueOptions);
        Ok(tset != null && tset.TargetsAffected == 10 && tset.EnemyUnits == 1 && tset.FriendlyUnits == 0 && tset.IncludeHero == 1 && tset.IncludeMinions == 1 && tset.IncludeRemnants == 1
           && tset.IncludeSelf == 0 && tset.ExcludeNotSelf == 0 && tset.MaxTargets == 1 && tset.TargetSelectMethod == 0
           && tset.KeywordFilter == 0 && tset.TraitsFilter == 0 && tset.ExcludeRace == 0 && tset.ExcludeTrait == 0
           && (tset.FilterSpecificCardIds == null || tset.FilterSpecificCardIds.Length == 0),
           "DATA.runtimeTemplate.SAU52.criteria.ta10.enemy.hero+minions+remnants.max1", tset == null ? "null" : "ta=" + tset.TargetsAffected + " max=" + tset.MaxTargets);
        Ok(tcond != null && tcond.Condition == 220 && tcond.Exclude, "DATA.runtimeTemplate.SAU52.cond220.exclude", tcond == null ? "null" : "cond=" + tcond.Condition + " ex=" + tcond.Exclude);

        // ---- 负例：非白名单 / 运行时卡面漂移 ⇒ 不认领（整条回落旧路）；既有 owner 不被抢 ----
        var ash43 = Get(pool, "ASH43"); var bl49 = Get(pool, "BL49"); var um82 = Get(pool, "UM82"); var sau1 = Get(pool, "SAU1");
        Ok(ash43 != null && !RuleCore.StructuredSelfDestruct52OwnsTacticForTest(ash43), "DATA.negative.nonWhitelist.ASH43.notClaimedBySD52");
        Ok(bl49 != null && !RuleCore.StructuredSelfDestruct52OwnsTacticForTest(bl49), "DATA.negative.nonWhitelist.BL49.ca260.notClaimed");
        Ok(um82 != null && !RuleCore.StructuredSelfDestruct52OwnsTacticForTest(um82), "DATA.negative.nonWhitelist.UM82.codex.notClaimedBySD52");
        Ok(sau1 != null && !RuleCore.StructuredSelfDestruct52OwnsTacticForTest(sau1), "DATA.negative.SAU1ScarabIsNotTactic.notClaimed");
        Ok(card != null && !RuleCore.StructuredTriggerEffectInCardOwnsTacticForTest(card), "DATA.boundary.SAU52.notClaimedByT9TEIC");
        Ok(ash43 != null && RuleCore.StructuredTriggerEffectInCardOwnsTacticForTest(ash43), "DATA.boundary.ASH43.stillOwnedByT9TEIC");
        Ok(um82 != null && RuleCore.StructuredCodex145OwnsKeywordForTest(um82, "codex") && !RuleCore.StructuredCodex145OwnsKeywordForTest(um82, "tactic"), "DATA.boundary.UM82.stillOwnedByCodex145");
        var fakeCost = new CardDef("SAU52", "Self-Destruction", "tactic", "", "rare", "Sautekh", 99, 0, 0, 0);
        Ok(!RuleCore.StructuredSelfDestruct52OwnsTacticForTest(fakeCost), "DATA.negative.drift.cost99.notClaimed");
        var fakeName = new CardDef("SAU52", "Not Self-Destruction", "tactic", "", "rare", "Sautekh", 5, 0, 0, 0);
        Ok(!RuleCore.StructuredSelfDestruct52OwnsTacticForTest(fakeName), "DATA.negative.drift.wrongName.notClaimed");
        var fakeUnit = new CardDef("SAU52", "Self-Destruction", "unit", "", "rare", "Sautekh", 5, 1, 1, 0);
        Ok(!RuleCore.StructuredSelfDestruct52OwnsTacticForTest(fakeUnit), "DATA.negative.drift.unitNotTactic.notClaimed");
        Ok(!RuleCore.StructuredSelfDestruct52TemplateReadyForTest(ctx, fakeCost), "DATA.negative.drift.templateReadyFalse");
        ResetMine();
        Ok(Exec == 0 && TmplCalls == 0 && TmplFires == 0 && GateRejects == 0, "DATA.readonlyChecks.noCounter", "exec=" + Exec + " calls=" + TmplCalls + " fires=" + TmplFires + " rej=" + GateRejects);
    }

    // ================================================================== 正例①：没有己方 SAU1 ⇒ 外层空，什么都不发生，仍归本 owner（旧路不跑）
    static void SectionNoScarabs(List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ready(pool, 5201);
        var ps = ctx.Players[0];
        var ally = PlaceReady(ctx, 0, 1, PreyCard("B480SD52_ALLYONLY", 6));
        int hp1 = WarlordHp(ctx, 1); int rng0 = ctx.RandomNumbersIndex;
        int eb, ea; string err;
        int code = PlayTacticFromHand(ctx, Get(pool, "SAU52"), out eb, out ea, out err);
        Ok(code == RuleCodes.OK, "SD52.noScarab.play.ok", err);
        Ok(code == RuleCodes.OK && eb - ea == 5, "SD52.noScarab.cost5", "energy " + eb + "->" + ea);
        Ok(Exec == 1 && TmplCalls == 0 && TmplFires == 0 && GateRejects == 0, "SD52.noScarab.ownerClaimsOnce.zeroTemplateCalls", "exec=" + Exec + " calls=" + TmplCalls + " fires=" + TmplFires + " rej=" + GateRejects);
        Ok(WarlordHp(ctx, 1) == hp1 && ally != null && ally.IsAlive && ally.Health == 6, "SD52.noScarab.noDamage.noDestruction", "enemyHero " + hp1 + "->" + WarlordHp(ctx, 1) + " ally=" + (ally == null ? -99 : ally.Health));
        Ok(ctx.RandomNumbersIndex == rng0, "SD52.noScarab.rngDelta0", "delta=" + (ctx.RandomNumbersIndex - rng0));
    }

    // ================================================================== 正例②：1 只甲虫 + 仅敌方督军（N=1）⇒ 不掷任何随机；3 点伤；甲虫自我摧毁
    static void SectionOneScarabOneEnemy(List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ready(pool, 5301);
        var ps = ctx.Players[0];
        var scarab = PlaceReady(ctx, 0, 1, Get(pool, "SAU1"));
        Ok(scarab != null && scarab.IsAlive && scarab.Card.Id == "SAU1", "SD52.one.pre.realSAU1OnBoard", scarab == null ? "null" : scarab.Card.Id + " hp=" + scarab.Health);
        int hp1 = WarlordHp(ctx, 1); int rng0 = ctx.RandomNumbersIndex;
        int eb, ea; string err;
        int code = PlayTacticFromHand(ctx, Get(pool, "SAU52"), out eb, out ea, out err);
        Ok(code == RuleCodes.OK, "SD52.one.play.ok", err);
        Ok(code == RuleCodes.OK && eb - ea == 5, "SD52.one.cost5", "energy " + eb + "->" + ea);
        Ok(Exec == 1 && TmplCalls == 1 && TmplFires == 1 && GateRejects == 0, "SD52.one.ownerOnce.templateCall1.fire1", "exec=" + Exec + " calls=" + TmplCalls + " fires=" + TmplFires + " rej=" + GateRejects);
        Ok(WarlordHp(ctx, 1) == hp1 - 3, "SD52.one.enemyHeroLoss==3.heroIncluded", "enemyHero " + hp1 + "->" + WarlordHp(ctx, 1));
        Ok(scarab != null && !scarab.IsAlive && !OwnBoardContains(ctx, 0, scarab) && CountOwnAlive(ctx, 0, "SAU1") == 0, "SD52.one.scarabSelfDestroyed.leftPlay", scarab == null ? "null" : "alive=" + scarab.IsAlive + " hp=" + scarab.Health);
        Ok(ctx.RandomNumbersIndex == rng0, "SD52.one.rngDelta0.whenN1", "delta=" + (ctx.RandomNumbersIndex - rng0));
    }

    // ================================================================== 正例③：3 只甲虫 + 仅敌方督军 ⇒ 每只都打 3（共 9）且全部自我摧毁；N=1 ⇒ 全程 0 随机
    static void SectionThreeScarabsOneEnemy(List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ready(pool, 5401);
        var s1 = PlaceReady(ctx, 0, 1, Get(pool, "SAU1"));
        var s2 = PlaceReady(ctx, 0, 2, Get(pool, "SAU1"));
        var s3 = PlaceReady(ctx, 0, 3, Get(pool, "SAU1"));
        Ok(s1 != null && s2 != null && s3 != null && s1 != s2 && s2 != s3, "SD52.three.pre.3distinctSAU1", "");
        int hp1 = WarlordHp(ctx, 1); int rng0 = ctx.RandomNumbersIndex;
        int eb, ea; string err;
        int code = PlayTacticFromHand(ctx, Get(pool, "SAU52"), out eb, out ea, out err);
        Ok(code == RuleCodes.OK && eb - ea == 5, "SD52.three.play.ok.cost5", Explain(code, err));
        Ok(Exec == 1 && TmplCalls == 3 && TmplFires == 3 && GateRejects == 0, "SD52.three.ownerOnce.templateCalls3.fires3", "exec=" + Exec + " calls=" + TmplCalls + " fires=" + TmplFires + " rej=" + GateRejects);
        Ok(WarlordHp(ctx, 1) == hp1 - 9, "SD52.three.enemyHeroLoss==9.3perScarab", "enemyHero " + hp1 + "->" + WarlordHp(ctx, 1));
        bool allGone = s1 != null && s2 != null && s3 != null && !s1.IsAlive && !s2.IsAlive && !s3.IsAlive && CountOwnAlive(ctx, 0, "SAU1") == 0;
        Ok(allGone, "SD52.three.all3ScarabsDestroyed.noArtificeSurvivor", "alive=" + (s1 == null ? "?" : s1.IsAlive.ToString()) + "/" + (s2 == null ? "?" : s2.IsAlive.ToString()) + "/" + (s3 == null ? "?" : s3.IsAlive.ToString()) + " ownSAU1Alive=" + CountOwnAlive(ctx, 0, "SAU1"));
        Ok(ctx.RandomNumbersIndex == rng0, "SD52.three.rngDelta0.whenN1", "delta=" + (ctx.RandomNumbersIndex - rng0));
    }

    // ================================================================== 正例④：白名单只认 SAU1；己方其它部队（含督军之外的合成白板）不被摧毁、不被当作外层源
    static void SectionOuterPoolFilter(List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ready(pool, 5501);
        var scarab = PlaceReady(ctx, 0, 1, Get(pool, "SAU1"));
        var ally = PlaceReady(ctx, 0, 2, PreyCard("B480SD52_OTHER_ALLY", 6));
        var swarm = PlaceReady(ctx, 0, 3, Get(pool, "SAU27"));   // Scarab Swarm：名字近似但 id≠SAU1，不得被外层/白名单收走
        Ok(scarab != null && ally != null && swarm != null && swarm.Card.Id == "SAU27", "SD52.filter.pre.SAU1+otherAlly+SAU27ScarabSwarm", swarm == null ? "null" : swarm.Card.Id + " hp=" + swarm.Health);
        int hp1 = WarlordHp(ctx, 1); int w0 = WarlordHp(ctx, 0);
        int eb, ea; string err;
        int code = PlayTacticFromHand(ctx, Get(pool, "SAU52"), out eb, out ea, out err);
        Ok(code == RuleCodes.OK && eb - ea == 5, "SD52.filter.play.ok.cost5", Explain(code, err));
        Ok(Exec == 1 && TmplCalls == 1 && TmplFires == 1 && GateRejects == 0, "SD52.filter.only1SAU1IsOuter", "exec=" + Exec + " calls=" + TmplCalls + " fires=" + TmplFires + " rej=" + GateRejects);
        Ok(scarab != null && !scarab.IsAlive, "SD52.filter.SAU1destroyed", scarab == null ? "null" : "alive=" + scarab.IsAlive);
        Ok(ally != null && ally.IsAlive && ally.Health == 6 && OwnBoardContains(ctx, 0, ally), "SD52.filter.syntheticAllySurvives.untouched", ally == null ? "null" : "alive=" + ally.IsAlive + " hp=" + ally.Health);
        Ok(swarm != null && swarm.IsAlive && swarm.Health == 8, "SD52.filter.SAU27ScarabSwarmSurvives.notSAU1", swarm == null ? "null" : "alive=" + swarm.IsAlive + " hp=" + swarm.Health);
        Ok(WarlordHp(ctx, 1) == hp1 - 3 && WarlordHp(ctx, 0) == w0, "SD52.filter.enemyHeroLoss3.ownHeroUntouched", "enemy " + hp1 + "->" + WarlordHp(ctx, 1) + " own=" + w0 + "->" + WarlordHp(ctx, 0));
    }

    // ================================================================== 负例①：敌方的 SAU1 不是「friendly」⇒ 不当外层源、不被摧毁、不造成任何伤害
    static void SectionEnemyScarabNotOuter(List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ready(pool, 5601);
        var foeScarab = PlaceReady(ctx, 1, 1, Get(pool, "SAU1"));
        Ok(foeScarab != null && foeScarab.IsAlive && foeScarab.Card.Id == "SAU1", "SD52.enemyScarab.pre", foeScarab == null ? "null" : foeScarab.Card.Id);
        int hp0 = WarlordHp(ctx, 0), hp1 = WarlordHp(ctx, 1); int rng0 = ctx.RandomNumbersIndex;
        int eb, ea; string err;
        int code = PlayTacticFromHand(ctx, Get(pool, "SAU52"), out eb, out ea, out err);
        Ok(code == RuleCodes.OK && eb - ea == 5, "SD52.enemyScarab.play.ok.cost5", Explain(code, err));
        Ok(Exec == 1 && TmplCalls == 0 && TmplFires == 0 && GateRejects == 0, "SD52.enemyScarab.noOuterTarget.noTemplateCall", "exec=" + Exec + " calls=" + TmplCalls + " fires=" + TmplFires + " rej=" + GateRejects);
        Ok(foeScarab != null && foeScarab.IsAlive && foeScarab.Health == 1, "SD52.enemyScarab.untouched.alive1hp", foeScarab == null ? "null" : "alive=" + foeScarab.IsAlive + " hp=" + foeScarab.Health);
        Ok(WarlordHp(ctx, 1) == hp1 && WarlordHp(ctx, 0) == hp0 && ctx.RandomNumbersIndex == rng0, "SD52.enemyScarab.noDamage.noRng", "enemy " + hp1 + "->" + WarlordHp(ctx, 1) + " own " + hp0 + "->" + WarlordHp(ctx, 0) + " delta=" + (ctx.RandomNumbersIndex - rng0));
    }

    // ================================================================== 边界①：boardCriteria 闸——敌方没有合法目标（敌方督军已不在场：heroless/0血）⇒ 模板不触发，甲虫存活；N=0 不掷随机
    static void SectionBoardGateRejects(List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ready(pool, 5701);
        var scarab = PlaceReady(ctx, 0, 1, Get(pool, "SAU1"));
        if (ctx.Players[1].Warlord != null) ctx.Players[1].Warlord.Health = 0;   // 令敌方唯一可能的合法单位（督军）不满足 cond220（将死/已死）⇒ 合法敌方池 N=0
        int eb, ea; string err;
        int code = PlayTacticFromHand(ctx, Get(pool, "SAU52"), out eb, out ea, out err);
        Ok(code == RuleCodes.OK, "SD52.gateReject.play.ok", Explain(code, err));
        Ok(Exec == 1 && TmplCalls == 1 && TmplFires == 0 && GateRejects == 1, "SD52.gateReject.templateCalledOnce.butBoardGateRejected", "exec=" + Exec + " calls=" + TmplCalls + " fires=" + TmplFires + " rej=" + GateRejects);
        Ok(scarab != null && scarab.IsAlive && OwnBoardContains(ctx, 0, scarab), "SD52.gateReject.scarabSurvives.notMarkedNotDestroyed", scarab == null ? "null" : "alive=" + scarab.IsAlive + " hp=" + scarab.Health);
        // ⚠️ 这里不断言全 PlayTactic 的随机游标差：幸存的 SAU1 带 Artifice(560) ⇒ 本 owner 返回后 PlayTacticBodyDeferred 的 FireTriggerOnSide(Artifice) 会对它触发造牌，
        //    那一段不属于本 owner（可能消耗随机）。本 owner 在 N=0 时不掷随机由代码路径（gatePool.Count=0 < 1 ⇒ continue）与其它用例的 delta 断言共同保证。
    }

    // ================================================================== 正例⑤/随机：N=2（敌方部队 + 敌方督军）⇒ 每只甲虫 2 次随机（预检 1 + 选目标 1），固定 3 点落到第二个随机选中的那一个
    static void SectionRandomTargetsAndRng(List<CardDef> pool)
    {
        // (a) 全表 0：两次 GetRandomInt(0,2) 都取池 idx0 = 敌方部队 B（slots1 先于督军）
        ResetMine();
        var ctx = Ready(pool, 5801);
        var scarab = PlaceReady(ctx, 0, 1, Get(pool, "SAU1"));
        var b = PlaceReady(ctx, 1, 1, PreyCard("B480SD52_ENEMY_B", 10));
        FillRandom(ctx, 0);
        int hp1 = WarlordHp(ctx, 1); int rng0 = ctx.RandomNumbersIndex;
        int eb, ea; string err;
        int code = PlayTacticFromHand(ctx, Get(pool, "SAU52"), out eb, out ea, out err);
        Ok(code == RuleCodes.OK && eb - ea == 5, "SD52.rngN2.a.play.ok.cost5", Explain(code, err));
        Ok(Exec == 1 && TmplCalls == 1 && TmplFires == 1 && GateRejects == 0, "SD52.rngN2.a.ownerOnce.fire1", "exec=" + Exec + " calls=" + TmplCalls + " fires=" + TmplFires + " rej=" + GateRejects);
        Ok(b != null && b.IsAlive && b.Health == 7 && WarlordHp(ctx, 1) == hp1, "SD52.rngN2.a.roll0hitsEnemyMinion3.heroUntouched", "B=" + (b == null ? "null" : b.Health.ToString()) + " hero=" + hp1 + "->" + WarlordHp(ctx, 1));
        Ok(ctx.RandomNumbersIndex - rng0 == 2, "SD52.rngN2.a.rngDelta==2.precheck+logic", "delta=" + (ctx.RandomNumbersIndex - rng0));
        Ok(scarab != null && !scarab.IsAlive, "SD52.rngN2.a.scarabDestroyed", scarab == null ? "null" : "alive=" + scarab.IsAlive);

        // (b) 全表 1：两次都取池 idx1 = 敌方督军
        ResetMine();
        var ctx2 = Ready(pool, 5802);
        var scarab2 = PlaceReady(ctx2, 0, 1, Get(pool, "SAU1"));
        var b2 = PlaceReady(ctx2, 1, 1, PreyCard("B480SD52_ENEMY_B", 10));
        FillRandom(ctx2, 1);
        int hp12 = WarlordHp(ctx2, 1); int rng02 = ctx2.RandomNumbersIndex;
        int code2 = PlayTacticFromHand(ctx2, Get(pool, "SAU52"), out eb, out ea, out err);
        Ok(code2 == RuleCodes.OK && eb - ea == 5, "SD52.rngN2.b.play.ok.cost5", Explain(code2, err));
        Ok(b2 != null && b2.IsAlive && b2.Health == 10 && WarlordHp(ctx2, 1) == hp12 - 3, "SD52.rngN2.b.roll1hitsEnemyHero3.minionUntouched", "B=" + (b2 == null ? "null" : b2.Health.ToString()) + " hero=" + hp12 + "->" + WarlordHp(ctx2, 1));
        Ok(ctx2.RandomNumbersIndex - rng02 == 2, "SD52.rngN2.b.rngDelta==2", "delta=" + (ctx2.RandomNumbersIndex - rng02));
        Ok(scarab2 != null && !scarab2.IsAlive, "SD52.rngN2.b.scarabDestroyed", scarab2 == null ? "null" : "alive=" + scarab2.IsAlive);

        // (c) 顺序钉：游标第 1 格=1（若被当成真目标会打督军），第 2 格=0（逻辑目标真正用的是这一次）⇒ 必须打中敌方部队 B
        ResetMine();
        var ctx3 = Ready(pool, 5803);
        var scarab3 = PlaceReady(ctx3, 0, 1, Get(pool, "SAU1"));
        var b3 = PlaceReady(ctx3, 1, 1, PreyCard("B480SD52_ENEMY_B", 10));
        int start = ctx3.RandomNumbersIndex;
        for (int i = 0; i < ctx3.RandomNumbers.Length; i++) ctx3.RandomNumbers[i] = 0;   // 其余格无关；下面覆盖本次预检/逻辑两格
        ctx3.RandomNumbers[start % ctx3.RandomNumbers.Length] = 1;                         // 第 1 次（boardCriteria 预检）：选中 idx1（督军）但被丢弃
        ctx3.RandomNumbers[(start + 1) % ctx3.RandomNumbers.Length] = 0;                   // 第 2 次（ca15 选目标）：选中 idx0（敌方部队）
        int hp13 = WarlordHp(ctx3, 1);
        int code3 = PlayTacticFromHand(ctx3, Get(pool, "SAU52"), out eb, out ea, out err);
        Ok(code3 == RuleCodes.OK && eb - ea == 5, "SD52.rngOrder.play.ok.cost5", Explain(code3, err));
        Ok(b3 != null && b3.IsAlive && b3.Health == 7 && WarlordHp(ctx3, 1) == hp13, "SD52.rngOrder.secondRollIsLogicTarget.precheckRollDiscarded", "B=" + (b3 == null ? "null" : b3.Health.ToString()) + " hero=" + hp13 + "->" + WarlordHp(ctx3, 1) + "（若只掷1次或拿预检结果当目标：督军 -3、B 不变）");
        Ok(ctx3.RandomNumbersIndex - start == 2, "SD52.rngOrder.rngDelta==2", "delta=" + (ctx3.RandomNumbersIndex - start));
        Ok(scarab3 != null && !scarab3.IsAlive, "SD52.rngOrder.scarabDestroyed", scarab3 == null ? "null" : "alive=" + scarab3.IsAlive);
    }

    // ================================================================== 正例⑥：2 只甲虫 × N=2 ⇒ 每只 2 次随机共 4 次；全 0 ⇒ 都打 B（10→4），英雄不挨
    static void SectionTwoScarabsRandom(List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ready(pool, 5901);
        var s1 = PlaceReady(ctx, 0, 1, Get(pool, "SAU1"));
        var s2 = PlaceReady(ctx, 0, 2, Get(pool, "SAU1"));
        var b = PlaceReady(ctx, 1, 1, PreyCard("B480SD52_ENEMY_B", 10));
        FillRandom(ctx, 0);
        int hp1 = WarlordHp(ctx, 1); int rng0 = ctx.RandomNumbersIndex;
        int eb, ea; string err;
        int code = PlayTacticFromHand(ctx, Get(pool, "SAU52"), out eb, out ea, out err);
        Ok(code == RuleCodes.OK && eb - ea == 5, "SD52.twoN2.play.ok.cost5", Explain(code, err));
        Ok(Exec == 1 && TmplCalls == 2 && TmplFires == 2 && GateRejects == 0, "SD52.twoN2.ownerOnce.calls2.fires2", "exec=" + Exec + " calls=" + TmplCalls + " fires=" + TmplFires + " rej=" + GateRejects);
        Ok(b != null && b.IsAlive && b.Health == 4 && WarlordHp(ctx, 1) == hp1, "SD52.twoN2.bothRollsHitB.total6.B10to4.heroUntouched", "B=" + (b == null ? "null" : b.Health.ToString()) + " hero=" + hp1 + "->" + WarlordHp(ctx, 1));
        Ok(ctx.RandomNumbersIndex - rng0 == 4, "SD52.twoN2.rngDelta==4.2perScarab", "delta=" + (ctx.RandomNumbersIndex - rng0));
        Ok(s1 != null && s2 != null && !s1.IsAlive && !s2.IsAlive && CountOwnAlive(ctx, 0, "SAU1") == 0, "SD52.twoN2.bothScarabsDestroyed", "");
    }

    // ================================================================== 正例⑦：先打死后敌方池变小 ⇒ 第二只面对 N=1 不再掷随机；被击杀的敌方部队与伤害归属
    static void SectionKillShrinksPoolAndRng(List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ready(pool, 6001);
        var s1 = PlaceReady(ctx, 0, 1, Get(pool, "SAU1"));
        var s2 = PlaceReady(ctx, 0, 2, Get(pool, "SAU1"));
        var b = PlaceReady(ctx, 1, 1, PreyCard("B480SD52_ENEMY_B3HP", 3));
        var hero = ctx.Players[1].Warlord;
        FillRandom(ctx, 0);
        int hp1 = WarlordHp(ctx, 1); int rng0 = ctx.RandomNumbersIndex;
        int eb, ea; string err;
        int code = PlayTacticFromHand(ctx, Get(pool, "SAU52"), out eb, out ea, out err);
        Ok(code == RuleCodes.OK && eb - ea == 5, "SD52.shrink.play.ok.cost5", Explain(code, err));
        Ok(Exec == 1 && TmplCalls == 2 && TmplFires == 2 && GateRejects == 0, "SD52.shrink.ownerOnce.calls2.fires2", "exec=" + Exec + " calls=" + TmplCalls + " fires=" + TmplFires + " rej=" + GateRejects);
        Ok(b != null && !b.IsAlive && b.Health <= 0, "SD52.shrink.enemyB3hpKilledByFirstScarab3dmg", b == null ? "null" : "alive=" + b.IsAlive + " hp=" + b.Health);
        Ok(hero != null && hero.Health == hp1 - 3, "SD52.shrink.secondScarabHitsHero3.deterministicWhenN1", "hero " + hp1 + "->" + (hero == null ? -999 : hero.Health));
        Ok(ctx.RandomNumbersIndex - rng0 == 2, "SD52.shrink.rngDelta==2.onlyFirstSawN2", "delta=" + (ctx.RandomNumbersIndex - rng0) + "（第一只 N=2：预检1+选目标1；B死后第二只 N=1：0）");
        Ok(s1 != null && s2 != null && !s1.IsAlive && !s2.IsAlive && CountOwnAlive(ctx, 0, "SAU1") == 0, "SD52.shrink.bothScarabsDestroyed", "");
    }

    static string Explain(int code, string err) { return err == "" ? "code=" + code : err; }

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
            Try(delegate { SectionNoScarabs(pool); }, "NO_SCARABS");
            Try(delegate { SectionOneScarabOneEnemy(pool); }, "ONE_SCARAB");
            Try(delegate { SectionThreeScarabsOneEnemy(pool); }, "THREE_SCARABS");
            Try(delegate { SectionOuterPoolFilter(pool); }, "OUTER_FILTER");
            Try(delegate { SectionEnemyScarabNotOuter(pool); }, "ENEMY_SCARAB");
            Try(delegate { SectionBoardGateRejects(pool); }, "BOARD_GATE");
            Try(delegate { SectionRandomTargetsAndRng(pool); }, "RANDOM_RNG");
            Try(delegate { SectionTwoScarabsRandom(pool); }, "TWO_SCARABS_RNG");
            Try(delegate { SectionKillShrinksPoolAndRng(pool); }, "KILL_SHRINK");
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
