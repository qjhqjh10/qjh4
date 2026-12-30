// B480_Codex145_Assert.cs — 会话480 · B13 trigger145 Codex → ca260 triggerEffectInCard → 模板 trigger0 ca10（UM82 Sergeant Gadriel · UM82|normal|0|0）行为级断言
//
// 口径：正例全部走真实生产入口 `RuleCore.PlayCard(ctx, 0, 0, targetSlot, out slot)`（真卡池 `CardDatabase.Load()` + 真 `NewBattle`/`BeginTurn`/`CheckCodex`/`FireTriggerAt`），
//   不直调本 owner 的执行体；读数只读真实 UnitState（Health / Energy / Board / 物品牌）与本 owner 自有诊断计数 + 既有 owner 计数。
//   原版语义（详见 Core/StructuredAbility_Codex145.cs 头注；Editor 断言只钉本引擎的可观察结果，**不是原版动态对拍**）：
//     · 触发：花光法力（付费后余 0）才 CheckCodex；刚打出的 UM82 入场后自己也在「己方在场单位」里 ⇒ 它也作为外层目标。
//     · 外层 ca260：对**每个己方单位**（含督军 + 含 UM82 自身 + 其它己方非残骸部队；不含对方单位）各立即跑一次模板 trigger0。
//     · 模板 ca10：每次触发独立挑 1 个「未将死」的敌方单位（enemyUnits+hero+minions+remnants、maxTargets1），对它掷 1 次 [1,2] 伤害；无甲目标实际掉血 = 掷骰值。
//   预计调用：Unity -batchmode -quit -projectPath <工作树>/Unity/MyGame -executeMethod B480_Codex145_Assert.Run -logFile <日志>
// TAG `[B480CODEX145]`。本文件由子代理按 HEAD c9088aef 源码编写，**未运行 Unity/Editor/Player/游戏**；PASS/FAIL 由主对话实跑裁决。
using System;
using System.Collections.Generic;
using RuleEngine;
using UnityEngine;

public static class B480_Codex145_Assert
{
    const string Tag = "[B480CODEX145]";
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
    static int Exec { get { return RuleCore.StructuredCodex145ExecutionsForTest; } }
    static int TmplTrig { get { return RuleCore.StructuredCodex145TemplateTriggersForTest; } }
    static void ResetMine()
    {
        RuleCore.ResetStructuredCodex145ForTest();
        RuleCore.ResetStructuredPilotForTest();
        RuleCore.ResetStructuredDamageHealForTest();
    }

    static CardDef Pad(int p, int i)
    {
        return new CardDef("B480CDX_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0);
    }
    static CardDef PreyCard(string id, int hp)
    {
        return new CardDef(id, id, "unit", "", "common", "Test", 1, 0, hp, 0);
    }

    /// <summary>合成双方督军（白板）+ 真卡池；清空起手/牌库/弃牌；各垫 24 张白板防疲劳（同 B479 夹具）。</summary>
    static BattleContext NewCtx(List<CardDef> pool, int seed)
    {
        var d0 = new List<CardDef> { new CardDef("B480CDX_HERO0", "Hero0", "hero", "", null, "Test", 0, 0, 30, 0, null, subtype: "Warlord") };
        var d1 = new List<CardDef> { new CardDef("B480CDX_HERO1", "Hero1", "hero", "", null, "Test", 0, 0, 30, 0, null, subtype: "Warlord") };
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

    /// <summary>合成白板单位直接在场（不经过 PlayCard ⇒ 不触发部署/Rally/Codex；只当陪练靶子或己方普通单位）。</summary>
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
    static int EnemyTotalHp(BattleContext ctx)
    {
        int n = 0;
        var w = ctx.Players[1].Warlord; if (w != null) n += Math.Max(0, w.Health);
        var b = ctx.Players[1].Board;
        for (int s = 0; s < b.Length; s++) { if (s == BoardSpec.WarlordSlot) continue; if (b[s] != null) n += Math.Max(0, b[s].Health); }
        return n;
    }

    /// <summary>真从手牌打出一张真卡到 targetSlot；能量由调用方先设好。返回 RuleCore.PlayCard 码。</summary>
    static int PlayFromHand(BattleContext ctx, CardDef card, int targetSlot, out int placedSlot)
    {
        placedSlot = -1;
        if (ctx == null || card == null) return -999;
        ctx.Players[0].Hand.Add(ctx.NewInstance(card));
        int idx = ctx.Players[0].Hand.Count - 1;
        int code = RuleCore.PlayCard(ctx, 0, idx, targetSlot, out placedSlot);
        RuleCore.PumpActionQueues(ctx);
        return code;
    }

    static UnitState OwnBoard(PlayerState ps, int slot)
    {
        return ps != null && ps.Board != null && BoardSpec.IsValid(slot) ? ps.Board[slot] : null;
    }

    // ================================================================== DATA：真卡 / truth canon / 模板本体 / 负例
    static void SectionData(List<CardDef> pool)
    {
        Ok(pool != null && pool.Count >= 1142, "DATA.pool.loaded", "pool=" + (pool == null ? -1 : pool.Count));
        Ok(CardAbilitiesTruth.IsLoaded && CardAbilitiesTruth.Count >= 1351, "DATA.truth.loaded", "count=" + CardAbilitiesTruth.Count);
        var snaps = RuleCore.StructuredCodex145SnapshotsForTest();
        Ok(snaps != null && snaps.Length == 1 && snaps[0].CardId == "UM82" && snaps[0].Name == "Sergeant Gadriel",
           "DATA.whitelist.exactly1.UM82", "n=" + (snaps == null ? -1 : snaps.Length));
        if (snaps == null || snaps.Length != 1) return;
        var s = snaps[0];
        var card = Get(pool, "UM82");
        Ok(card != null && card.Name == "Sergeant Gadriel" && card.Cost == 7 && card.CardType == 0 && card.IsUnit,
           "DATA.card.UM82.name.cost7.cardType0.unit", card == null ? "missing" : "name=" + card.Name + " cost=" + card.Cost + " cardType=" + card.CardType + " isUnit=" + card.IsUnit);
        Ok(RuleCore.StructuredCodex145TemplateIdForTest("UM82") == "d4ef67e300a56834f9cef7715118362f", "DATA.token.UM82", "expect=d4ef67e300a56834f9cef7715118362f");
        Ok(RuleCore.StructuredCodex145TemplateIdForTest("UM23") == null && RuleCore.StructuredCodex145TemplateIdForTest("ASH43") == null, "DATA.token.otherCards.null");
        Ok(s.TemplatePathId == -4255833173094542867L && s.TemplateId == "d4ef67e300a56834f9cef7715118362f" && s.TriggerKeyword == "codex"
           && s.Cost == 7 && s.CardType == 0 && s.TriggerNumber == 145 && s.Ca == 260 && s.RowCount == 1,
           "DATA.snapshot.UM82.pathid/token/trigger145/ca260", "pid=" + s.TemplatePathId + " trig=" + s.TriggerNumber + " ca=" + s.Ca);
        Ok(s.TemplateCardType == 0 && s.TemplateTa == 10 && s.TemplateMaxTargets == 1 && s.TemplateSelectMethod == 0
           && s.TemplateMinDamage == 1 && s.TemplateMaxDamage == 2 && s.TemplateDamageType == 5 && s.TemplateValueOptions == 90
           && s.TemplateCondition == 220 && s.TemplateExclude == 1,
           "DATA.snapshot.UM82.templateShape.minion.ta10.dmg1-2.type5.opt90.cond220.ex1", "tCardType=" + s.TemplateCardType + " ta=" + s.TemplateTa + " cond=" + s.TemplateCondition + "/" + s.TemplateExclude);
        Ok(s.AbilityCanon == "trigger=145" && s.LogicCanon == "buff=enchantment=m_PathID=-4255833173094542867;chosenAbility=260;targetCriteria=friendlyUnits=1;includeHero=1;includeMinions=1;includeSelf=1;targetsAffected=10"
           && s.TemplateAbilityCanon == null && s.TemplateLogicCanon == "chosenAbility=10;damage=damageType=5;maxDamage=2;minDamage=1;valueOptions=90;targetCriteria=conditionsFilter=220;enemyUnits=1;excludeCondition=1;includeHero=1;includeMinions=1;includeRemnants=1;maxTargets=1;targetsAffected=10",
           "DATA.snapshot.UM82.canonStrings", "inlined canon");

        var ctx = Ready(pool, 4801);
        Ok(card != null && RuleCore.StructuredCodex145OwnsKeywordForTest(card, "codex"), "DATA.owns.UM82.codex");
        Ok(card != null && !RuleCore.StructuredCodex145OwnsKeywordForTest(card, "rally") && !RuleCore.StructuredCodex145OwnsKeywordForTest(card, "flying") && !RuleCore.StructuredCodex145OwnsKeywordForTest(card, "codex2"),
           "DATA.owns.UM82.otherKeywordsRejected");
        Ok(card != null && RuleCore.StructuredCodex145TemplateReadyForTest(ctx, card), "DATA.templateReady.UM82.token");

        var tcard = CardAbilitiesTruth.Find("UM82");
        bool truthOk = tcard != null && tcard.abilities != null && tcard.abilities.Length == 1 && tcard.abilities[0].trigger == 145
                       && tcard.abilities[0].logic != null && tcard.abilities[0].logic.Length == 1 && tcard.abilities[0].logic[0].chosenAbility == 260;
        Ok(truthOk, "DATA.truthShape.UM82.trigger145.logic1.ca260", truthOk ? "" : "truth ability/logic shape drift");
        if (truthOk)
        {
            var ab = tcard.abilities[0];
            Ok(RuleCore.StructuredGatedTraitGateCanonForTest(ab) == s.AbilityCanon, "DATA.canon.ability.UM82", "live=[" + (RuleCore.StructuredGatedTraitGateCanonForTest(ab) ?? "null") + "]");
            Ok(RuleCore.StructuredGatedTraitLogicCanonForTest(ab.logic[0]) == s.LogicCanon, "DATA.canon.logic.UM82", "live=[" + (RuleCore.StructuredGatedTraitLogicCanonForTest(ab.logic[0]) ?? "null") + "]");
            var tt = CardAbilitiesTruth.Find(s.TemplateId);
            bool tmplCanon = tt != null && tt.abilities != null && tt.abilities.Length == 1 && tt.abilities[0].trigger == 0 && tt.abilities[0].logic != null && tt.abilities[0].logic.Length == 1
                && RuleCore.StructuredGatedTraitGateCanonForTest(tt.abilities[0]) == s.TemplateAbilityCanon
                && RuleCore.StructuredGatedTraitLogicCanonForTest(tt.abilities[0].logic[0]) == s.TemplateLogicCanon;
            Ok(tmplCanon, "DATA.templateTruthCanon.UM82", tmplCanon ? "" : "live template truth canon differs");
        }
        var tmpl = ctx.FindEnchantmentTemplate(s.TemplateId);
        var rd = tmpl != null ? tmpl.AbilityDamageAt(0, 0) : null;
        var tset = tmpl != null ? tmpl.AbilityTargetCriteriaAt(0, 0) : null;
        var tcond = tmpl != null ? tmpl.AbilityTargetConditionAt(0, 0) : null;
        var trows = tmpl != null ? tmpl.TriggerAbilityRowsOf(0) : null;
        Ok(tmpl != null && tmpl.CardType == 0 && trows != null && trows.Length == 1 && trows[0].Ta == 10 && trows[0].Ca == 10 && trows[0].Trigger == 0,
           "DATA.runtimeTemplate.UM82.minionCardType0.trigger0row.ta10.ca10", tmpl == null ? "null" : "cardType=" + tmpl.CardType);
        Ok(rd != null && rd.Min == 1 && rd.Max == 2 && rd.Type == 5 && rd.ValueOptions == 90, "DATA.runtimeTemplate.UM82.damage{1,2,5,90}", rd == null ? "null" : rd.Min + "/" + rd.Max + "/" + rd.Type + "/" + rd.ValueOptions);
        Ok(tset != null && tset.TargetsAffected == 10 && tset.EnemyUnits == 1 && tset.FriendlyUnits == 0 && tset.IncludeHero == 1 && tset.IncludeMinions == 1 && tset.IncludeRemnants == 1
           && tset.IncludeSelf == 0 && tset.MaxTargets == 1 && tset.TargetSelectMethod == 0,
           "DATA.runtimeTemplate.UM82.criteria.ta10.enemy.hero+minions+remnants.max1", tset == null ? "null" : "ta=" + tset.TargetsAffected + " max=" + tset.MaxTargets);
        Ok(tcond != null && tcond.Condition == 220 && tcond.Exclude, "DATA.runtimeTemplate.UM82.cond220.exclude", tcond == null ? "null" : "cond=" + tcond.Condition + " ex=" + tcond.Exclude);

        // ---- 负例：非白名单 / 运行时卡面漂移 ⇒ 不认领（整条回落旧路）
        var um23 = Get(pool, "UM23"); var um24 = Get(pool, "UM24"); var um71 = Get(pool, "UM71"); var ash62 = Get(pool, "ASH62");
        Ok(um23 != null && !RuleCore.StructuredCodex145OwnsKeywordForTest(um23, "codex"), "DATA.negative.nonWhitelist.UM23.codex.notClaimed");
        Ok(um24 != null && !RuleCore.StructuredCodex145OwnsKeywordForTest(um24, "codex"), "DATA.negative.nonWhitelist.UM24.codex.notClaimed");
        Ok(um71 != null && !RuleCore.StructuredCodex145OwnsKeywordForTest(um71, "codex"), "DATA.negative.nonWhitelist.UM71.codex.notClaimed");
        Ok(ash62 != null && !RuleCore.StructuredCodex145OwnsKeywordForTest(ash62, "codex"), "DATA.negative.nonWhitelist.ASH62.codex.notClaimed");
        Ok(um71 != null && RuleCore.StructuredDamageHealOwnsKeywordForTest(um71, "codex"), "DATA.boundary.UM71.stillOwnedByB02.notStolen");
        var fakeCost = new CardDef("UM82", "Sergeant Gadriel", "unit", "", "legendary", "Ultramarines", 99, 7, 7, 6);
        Ok(!RuleCore.StructuredCodex145OwnsKeywordForTest(fakeCost, "codex"), "DATA.negative.drift.cost99.notClaimed");
        var fakeName = new CardDef("UM82", "Not Sergeant Gadriel", "unit", "", "legendary", "Ultramarines", 7, 7, 7, 6);
        Ok(!RuleCore.StructuredCodex145OwnsKeywordForTest(fakeName, "codex"), "DATA.negative.drift.wrongName.notClaimed");
        var fakeType = new CardDef("UM82", "Sergeant Gadriel", "tactic", "", "legendary", "Ultramarines", 7, 0, 0, 0);
        Ok(!RuleCore.StructuredCodex145OwnsKeywordForTest(fakeType, "codex"), "DATA.negative.drift.notUnit.notClaimed");
        Ok(!RuleCore.StructuredCodex145TemplateReadyForTest(ctx, fakeCost), "DATA.negative.drift.templateReadyFalse");
        Ok(Exec == 0 && TmplTrig == 0, "DATA.readonlyChecks.noCounter", "exec=" + Exec + " tmplTrig=" + TmplTrig);
    }

    // ================================================================== 正例：真打 UM82 且恰好花光法力 ⇒ UM82 自己（刚入场）+ 己方督军 各触发一次模板
    static void SectionOwnPlayExactMana(List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ready(pool, 5101);
        var ps = ctx.Players[0];
        int w0 = WarlordHp(ctx, 0), w1 = WarlordHp(ctx, 1);
        ps.Energy = 7;
        int slot = -1;
        int code = PlayFromHand(ctx, Get(pool, "UM82"), 3, out slot);
        var placed = OwnBoard(ps, slot);
        Ok(code == RuleCodes.OK && placed != null && placed.Card != null && placed.Card.Id == "UM82" && placed.IsAlive,
           "UM82.exactMana.realPlayCard.placedFromHand", "code=" + code + " slot=" + slot + " energy=" + ps.Energy);
        Ok(ps.Energy == 0, "UM82.exactMana.cost7.energy7to0", "energy=" + ps.Energy);
        int loss = w1 - WarlordHp(ctx, 1);
        Ok(Exec == 1, "UM82.exactMana.ownerExecutions==1", "exec=" + Exec);
        Ok(TmplTrig == 2, "UM82.exactMana.templateTriggers==2.ownHero+UM82self", "tmplTrig=" + TmplTrig + "（含督军 1 + 刚入场的 UM82 自己 1；敌督军不算外层）");
        Ok(loss >= 2 && loss <= 4, "UM82.exactMana.enemyWarlordLoss.in[2,4].twoRolls1-2", "loss=" + loss + " before=" + w1);
        Ok(WarlordHp(ctx, 0) == w0 && placed != null && placed.Health == 7, "UM82.exactMana.ownSideUndamaged",
           "ownW=" + WarlordHp(ctx, 0) + "/base" + w0 + " um82Hp=" + (placed == null ? -99 : placed.Health));
    }

    // ================================================================== 触发闸：未花光法力不触发；已在场的 UM82 在之后某张牌花光法力时被触发（且新入场的己方单位也计入外层）
    static void SectionTriggerGateAndAlreadyInPlay(List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ready(pool, 5201);
        var ps = ctx.Players[0];
        int w1 = WarlordHp(ctx, 1);
        ps.Energy = 10;
        int slot = -1;
        int code = PlayFromHand(ctx, Get(pool, "UM82"), 3, out slot);
        Ok(code == RuleCodes.OK && ps.Energy == 3, "UM82.notZero.pre.energy10.cost7.left3", "code=" + code + " energy=" + ps.Energy);
        Ok(Exec == 0 && TmplTrig == 0 && WarlordHp(ctx, 1) == w1, "UM82.notZero.noTrigger.noDamage", "exec=" + Exec + " tmplTrig=" + TmplTrig + " loss=" + (w1 - WarlordHp(ctx, 1)));

        var bl1 = Get(pool, "BL1");
        ps.Energy = 1;
        int blSlot = -1;
        int code2 = PlayFromHand(ctx, bl1, 0, out blSlot);
        var blOnBoard = OwnBoard(ps, blSlot);
        Ok(code2 == RuleCodes.OK && ps.Energy == 0 && blOnBoard != null && blOnBoard.Card != null && blOnBoard.Card.Id == "BL1",
           "UM82.alreadyInPlay.BL1played.energy1to0", "code=" + code2 + " energy=" + ps.Energy + " bl1Slot=" + blSlot);
        int loss2 = w1 - WarlordHp(ctx, 1);
        Ok(Exec == 1, "UM82.alreadyInPlay.ownerExecutions==1", "exec=" + Exec);
        Ok(TmplTrig == 3, "UM82.alreadyInPlay.templateTriggers==3.ownHero+UM82+BL1", "tmplTrig=" + TmplTrig);
        Ok(loss2 >= 3 && loss2 <= 6, "UM82.alreadyInPlay.enemyWarlordLoss.in[3,6]", "loss=" + loss2);
    }

    // ================================================================== 外层目标池：己方督军/自身/其它己方部队都算；敌方在场单位不算外层源
    static void SectionOuterPool(List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ready(pool, 5301);
        var ps = ctx.Players[0];
        var ally = PlaceReady(ctx, 0, 2, PreyCard("B480CDX_ALLY", 6));
        var foe = PlaceReady(ctx, 1, 1, PreyCard("B480CDX_FOE", 10));
        Ok(ally != null && foe != null, "UM82.outerPool.pre.ally+enemyMinion", "");
        int w0 = WarlordHp(ctx, 0);
        int eBefore = EnemyTotalHp(ctx);
        ps.Energy = 7;
        int slot = -1;
        int code = PlayFromHand(ctx, Get(pool, "UM82"), 3, out slot);
        int eLoss = eBefore - EnemyTotalHp(ctx);
        Ok(code == RuleCodes.OK && ps.Energy == 0 && Exec == 1, "UM82.outerPool.play.ok.ownerOnce", "code=" + code + " energy=" + ps.Energy + " exec=" + Exec);
        Ok(TmplTrig == 3, "UM82.outerPool.templateTriggers==3.ownHero+ally+self.enemyMinionExcluded", "tmplTrig=" + TmplTrig + "（若把敌方那 1 个也算外层会变 4；若漏督军/自身/友方部队任一格会 <3）");
        Ok(eLoss >= 3 && eLoss <= 6, "UM82.outerPool.enemyTotalLoss.in[3,6].enemyMinionIsTargetOnly", "loss=" + eLoss + "（敌方 10 血靶子不会被 3 次各 1-2 打死 ⇒ 无过量截断）");
        Ok(WarlordHp(ctx, 0) == w0 && ally != null && ally.Health == 6, "UM82.outerPool.ownSideNotDamaged.allyStill6", "ownW=" + WarlordHp(ctx, 0) + "/base" + w0 + " ally=" + (ally == null ? -99 : ally.Health));
    }

    // ================================================================== 单 owner / 不双跑：多个随机种子下每次执行恰 1 次 owner、2 次模板触发，敌方总掉血恒在 [2,4]（旧正文若也跑会叠加到 [4,8]）
    static void SectionSingleOwnerAcrossSeeds(List<CardDef> pool)
    {
        int badCount = 0, badRange = 0; string sample = "";
        for (int k = 0; k < 12; k++)
        {
            ResetMine();
            var ctx = Ready(pool, 5400 + k);
            var ps = ctx.Players[0];
            int w1 = WarlordHp(ctx, 1);
            ps.Energy = 7;
            int slot = -1;
            int code = PlayFromHand(ctx, Get(pool, "UM82"), 3, out slot);
            int loss = w1 - WarlordHp(ctx, 1);
            if (code != RuleCodes.OK || ps.Energy != 0 || Exec != 1 || TmplTrig != 2) badCount++;
            if (loss < 2 || loss > 4) badRange++;
            sample += loss + (k == 11 ? "" : ",");
        }
        Ok(badCount == 0, "UM82.multiSeed.12.ownerOnce.templateTwice", "bad=" + badCount);
        Ok(badRange == 0, "UM82.multiSeed.12.noDoubleDamage.lossIn[2,4]", "losses=" + sample);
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
            Try(delegate { SectionOwnPlayExactMana(pool); }, "OWN_PLAY");
            Try(delegate { SectionTriggerGateAndAlreadyInPlay(pool); }, "GATE");
            Try(delegate { SectionOuterPool(pool); }, "OUTER_POOL");
            Try(delegate { SectionSingleOwnerAcrossSeeds(pool); }, "SINGLE_OWNER");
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
