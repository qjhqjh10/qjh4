// B481_FollowUp410_Assert.cs — 会话481 · GOF31 Cloud of Smoke 整卡 3 行（FollowUp410）结构化 owner 行为级断言（B481_FOLLOWUP410）
//
// 口径：正例全部走真实生产入口 `RuleCore.PlayTactic(ctx, 0, handIdx, -1)`（真卡池 `CardDatabase.Load()` + 真 `NewBattle/BeginTurn/PlayTactic/PumpActionQueues`），
//   不直调 owner 执行体冒充全链；读数只读真实 UnitState（Health/MaxHealth/Attack/RangedAttack/Armor/IsBlind/KwValue/TraitEffects/TempBuffs/
//   Instance.ActiveEnchantments）+ ctx.RandomNumbersIndex 游标增量 + ctx.Signals 事件 + 本 owner 自有诊断计数（只用来确认「谁认领」，不用日志串自证行为）。
//   唯一非 PlayTactic 的边界段 = CTX30：经既有公开派发门 `DispatchCardAbilityRowsForTest`（B116 自己的测试口）在「GOF31 实例不在墓地 / 在墓地」两种状态直接调同一生产派发链，隔离 ctx30 运行期闸。
//   原版语义（详见 Core/StructuredAbility_FollowUp410.cs 头注；锚点 A040–A069 实读）：
//     · 初发盲：敌方在场 hero+minions 中当前不带 blind 者随机至多1；N_init>1 掷1次 GetRandomInt(0,N_init)，N∈{0,1} 不掷。
//     · ca320 休眠：只排后续；本行 buff/fm/targetCriteria 不施加。
//     · follow 出队：GOF31 必须在墓地(ctx30) 才发410→ca260；外层=己方在场非残骸 Vehicle(10) 部队（不含督军/残骸/非载具），不裁剪不掷骰；每辆恰1次模板 trigger0 ca30。
//     · 模板盲：相对载具敌方的 hero+minions 中当前不带 blind 者随机至多1；各次 N_tmpl>1 掷1次 GetRandomInt(0,N_tmpl)，N∈{0,1} 0次；
//       所有载具先各自选完（同一池：初发目标已排除、彼此未落盘）→ 再按入队顺序落盘 ⇒ 可重复命中同一目标（层数/合并记录/TempBuff 同增）。
//     · healthValueOptions=17 是 SO 残留（NewBuffStat 无分支返回 base healthChange 0）⇒ 无任何治疗/血量变化。chance=100 不掷骰。
//     · blind 限时：本 owner 落 TbApplyTrait 同款（ApplyTraitEffect timingBits0x02 + TempBuff UntilMyNextTurn Owner=TargetOwner=施放方）。
//       本引擎/原版盲的强制清除：施放方回合内挂上 → 敌方回合开始 BlindedAtStartOfTurn(+0x56) 置位且仍盲（不提前在敌回合开始撤）→ 敌方回合末 +0x56 支首摘 → 施放方下回合开始已恢复、远程值回原。
// 预计调用：Unity -batchmode -quit -projectPath <工作树>/Unity/MyGame -executeMethod B481_FollowUp410_Assert.Run -logFile <日志>
// TAG `[B481FU410]`。本文件由执行子代理按主仓当前源码与 truth 编写，**未运行 Unity/Editor/Player/游戏**；PASS/FAIL/GAP 由主对话实跑裁决。
using System;
using System.Collections.Generic;
using RuleEngine;
using UnityEngine;

public static class B481_FollowUp410_Assert
{
    const string Tag = "[B481FU410]";
    const string TmplId = "cde6b147d68431341a6408b7720ca460";
    const string TbSrcInitial = "B476|GOF31";
    const string TbSrcTemplate = "B476|" + TmplId;
    const string RealDesc = "Blind a random enemy. Repeat this effect for each friendly Vehicle";
    const string CanonAb0 = null;
    const string CanonLg00 = "buff=buffType=3;healthValueOptions=17;trait=975;untilPlayerTurnStart=1;chosenAbility=30;furtherMultiplier=1;targetCriteria=enemyUnits=1;excludeTrait=1;includeHero=1;includeMinions=1;maxTargets=1;targetsAffected=10;traitsFilter=975";
    const string CanonLg01 = "buff=buffType=3;healthValueOptions=17;trait=975;untilPlayerTurnStart=1;chosenAbility=320;furtherMultiplier=1;targetCriteria=targetsAffected=20";
    const string CanonAb1 = "abilityContext=30;trigger=410";
    const string CanonLg10 = "buff=enchantment=m_PathID=-1735153906028455678;chanceOfHappening=100;chosenAbility=260;furtherMultiplier=1;targetCriteria=friendlyUnits=1;includeMinions=1;keywordFilter=10;targetsAffected=10";
    const string CanonTmplAb0 = null;
    const string CanonTmplLg00 = "buff=buffType=3;trait=975;untilPlayerTurnStart=1;chosenAbility=30;furtherMultiplier=1;targetCriteria=enemyUnits=1;excludeTrait=1;includeHero=1;includeMinions=1;maxTargets=1;targetsAffected=10;traitsFilter=975";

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
    static int Exec { get { return RuleCore.StructuredFollowUp410ExecutionsForTest; } }
    static int InitApplied { get { return RuleCore.StructuredFollowUp410InitialBlindsForTest; } }
    static int FollowClaims { get { return RuleCore.StructuredFollowUp410FollowClaimsForTest; } }
    static int FollowRuns { get { return RuleCore.StructuredFollowUp410FollowRunsForTest; } }
    static int Ctx30Rej { get { return RuleCore.StructuredFollowUp410Ctx30RejectsForTest; } }
    static int TmplTrig { get { return RuleCore.StructuredFollowUp410TemplateTriggersForTest; } }
    static int TmplDecided { get { return RuleCore.StructuredFollowUp410TemplateDecidedForTest; } }
    static int TmplApplied { get { return RuleCore.StructuredFollowUp410TemplateAppliedForTest; } }
    static void ResetMine() { RuleCore.ResetStructuredFollowUp410ForTest(); }
    static string Counters() { return "exec=" + Exec + " init=" + InitApplied + " claims=" + FollowClaims + " runs=" + FollowRuns + " rej=" + Ctx30Rej + " trig=" + TmplTrig + " decided=" + TmplDecided + " applied=" + TmplApplied; }

    // ── 夹具 ──
    static CardDef Pad(int p, int i) { return new CardDef("B481FU410_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0); }
    static CardDef Foe(string id, int hp, int ranged) { return new CardDef(id, id, "unit", "", "common", "Test", 1, 1, hp, ranged); }

    /// <summary>合成双方督军（白板 30 血、近/远 0）+ 给定卡池；清空起手/牌库/弃牌；各垫 24 张白板防疲劳（同 B479/B480 夹具）。</summary>
    static BattleContext NewCtx(List<CardDef> cardPool, int seed)
    {
        var d0 = new List<CardDef> { new CardDef("B481FU410_HERO0", "Hero0", "hero", "", null, "Test", 0, 0, 30, 0, null, subtype: "Warlord") };
        var d1 = new List<CardDef> { new CardDef("B481FU410_HERO1", "Hero1", "hero", "", null, "Test", 0, 0, 30, 0, null, subtype: "Warlord") };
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

    /// <summary>把一张真卡/合成卡作为已在场单位放上棋盘（不经 PlayCard/PlayTactic ⇒ 不触发部署/Rally 等）。</summary>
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

    // ── 状态读数（只读真实 UnitState / ctx）──
    static int Layers(UnitState u) { return u == null ? -999 : u.KwValue(KeywordTable.Blind); }
    static int TempCount(UnitState u) { return u == null || u.TempBuffs == null ? -1 : u.TempBuffs.Count; }
    static bool IsOwnedBuff(UnitState.TempBuff b)
    {
        if (b == null || string.IsNullOrEmpty(b.Src)) return false;
        return string.Equals(b.Src, TbSrcInitial, StringComparison.Ordinal) || string.Equals(b.Src, TbSrcTemplate, StringComparison.Ordinal);
    }
    static int OwnedBuffs(UnitState u)
    {
        if (u == null || u.TempBuffs == null) return -1;
        int n = 0;
        for (int i = 0; i < u.TempBuffs.Count; i++) if (IsOwnedBuff(u.TempBuffs[i])) n++;
        return n;
    }
    static bool OwnedBuffShapeOk(UnitState u, int owner)
    {
        if (u == null || u.TempBuffs == null) return false;
        bool any = false;
        for (int i = 0; i < u.TempBuffs.Count; i++)
        {
            var b = u.TempBuffs[i];
            if (!IsOwnedBuff(b)) continue;
            any = true;
            if (!b.IsKeyword || b.Name != KeywordTable.Blind || b.Value != 1 || b.Owner != owner || b.TargetOwner != owner
                || !b.UntilMyNextTurn || b.UntilOpponentNextTurn || b.Permanent || b.Extrinsic || b.TraitRec == null) return false;
        }
        return any;
    }
    static int RecCount(UnitState u)
    {
        if (u == null || u.TraitEffects == null) return -1;
        int n = 0;
        for (int i = 0; i < u.TraitEffects.Count; i++) { var r = u.TraitEffects[i]; if (r != null && r.Trait == KeywordTable.Blind && r.StructuredW2) n++; }
        return n;
    }
    static int RecVal(UnitState u)
    {
        if (u == null || u.TraitEffects == null) return -999;
        int v = 0;
        for (int i = 0; i < u.TraitEffects.Count; i++) { var r = u.TraitEffects[i]; if (r != null && r.Trait == KeywordTable.Blind && r.StructuredW2) v += r.TraitValue; }
        return v;
    }
    static int EncCount(UnitState u)
    {
        if (u == null || u.Instance == null || u.Instance.ActiveEnchantments == null) return -1;
        return u.Instance.ActiveEnchantments.Count;
    }
    static List<UnitState> AllBoardUnits(BattleContext ctx)
    {
        var list = new List<UnitState>(); var seen = new HashSet<UnitState>();
        for (int p = 0; p < 2; p++)
        {
            var b = ctx.Players[p].Board;
            for (int s = 0; s < b.Length; s++) { var u = b[s]; if (u != null && seen.Add(u)) list.Add(u); }
            var w = ctx.Players[p].Warlord; if (w != null && seen.Add(w)) list.Add(w);
        }
        return list;
    }
    static int ResidualOwnedBuffs(BattleContext ctx)
    {
        int n = 0; var all = AllBoardUnits(ctx);
        for (int i = 0; i < all.Count; i++) n += Math.Max(0, OwnedBuffs(all[i]));
        return n;
    }
    static int ResidualStructuredBlindRecords(BattleContext ctx)
    {
        int n = 0; var all = AllBoardUnits(ctx);
        for (int i = 0; i < all.Count; i++) n += Math.Max(0, RecCount(all[i]));
        return n;
    }
    static int TotalEnchantments(BattleContext ctx)
    {
        int n = 0; var all = AllBoardUnits(ctx);
        for (int i = 0; i < all.Count; i++) n += Math.Max(0, EncCount(all[i]));
        return n;
    }
    static int CountFollowUp(BattleContext ctx)
    {
        int n = 0;
        for (int i = 0; i < ctx.Signals.Count; i++)
        {
            var e = ctx.Signals[i];
            if (e != null && e.Kind == EvtKind.Trigger && e.Keyword == "FollowUpResolution") n++;
        }
        return n;
    }
    static int HandCountOf(PlayerState ps, string id) { int n = 0; if (ps == null || ps.Hand == null) return -1; for (int i = 0; i < ps.Hand.Count; i++) if (ps.Hand[i] != null && ps.Hand[i].Card != null && ps.Hand[i].Card.Id == id) n++; return n; }
    static string Ds(UnitState u)
    {
        if (u == null) return "null";
        return (u.Card != null ? u.Card.Id : "?") + "[hp=" + u.Health + "/" + u.MaxHealth + " atk=" + u.Attack + " rng=" + u.RangedAttack + " blind=" + u.IsBlind + " kw=" + u.KwValue(KeywordTable.Blind) + " own=" + OwnedBuffs(u) + " temp=" + TempCount(u) + " rec=" + RecVal(u) + " enc=" + EncCount(u) + "]";
    }

    // ================================================================== DATA：真卡 / truth canon / 模板本体 / 负例 / 旧 owner 不被抢
    static void SectionData(List<CardDef> pool)
    {
        Ok(pool != null && pool.Count >= 1142, "DATA.pool.loaded", "pool=" + (pool == null ? -1 : pool.Count));
        Ok(CardAbilitiesTruth.IsLoaded && CardAbilitiesTruth.Count >= 1351, "DATA.truth.loaded", "count=" + CardAbilitiesTruth.Count);
        var snaps = RuleCore.StructuredFollowUp410SnapshotsForTest();
        Ok(snaps != null && snaps.Length == 1 && snaps[0].CardId == "GOF31" && snaps[0].Name == "Cloud of Smoke", "DATA.whitelist.exactly1.GOF31", "n=" + (snaps == null ? -1 : snaps.Length));
        if (snaps == null || snaps.Length != 1) return;
        var s = snaps[0];
        var card = Get(pool, "GOF31");
        Ok(card != null && card.Name == "Cloud of Smoke" && card.Cost == 2 && card.CardType == 20 && !card.IsUnit && card.KeywordId == 0, "DATA.card.GOF31.name.cost2.cardType20.tactic.nonUnit", card == null ? "missing" : "name=" + card.Name + " cost=" + card.Cost + " cardType=" + card.CardType + " isUnit=" + card.IsUnit + " kw=" + card.KeywordId);
        Ok(s.TemplatePathId == -1735153906028455678L && s.TemplateId == TmplId && s.TemplateName == "EnchantmentCloud of Smoke" && s.TemplateMName == "T2 Goff-Cloud of Smoke_enchantment", "DATA.token.pathid.cde6", "pid=" + s.TemplatePathId + " id=" + s.TemplateId);
        Ok(RuleCore.StructuredFollowUp410TemplateIdForTest("GOF31") == TmplId && RuleCore.StructuredFollowUp410TemplateIdForTest("SW56") == null && RuleCore.StructuredFollowUp410TemplateIdForTest("ASH43") == null && RuleCore.StructuredFollowUp410TemplateIdForTest("SAU52") == null && RuleCore.StructuredFollowUp410TemplateIdForTest("UM82") == null, "DATA.token.otherCards.null");
        Ok(s.Cost == 2 && s.CardType == 20 && s.TemplateCardType == 20 && s.TemplateCa == 30 && s.TemplateTa == 10 && s.TemplateFm == 1 && s.TemplatePa == 0 && s.TemplateTraitNumber == 975, "DATA.snapshot.GOF31.cost2.tactic.templateCardType20.ca30.ta10.fm1.trait975", "cost=" + s.Cost + " ct=" + s.CardType + " tct=" + s.TemplateCardType + " ca=" + s.TemplateCa + " ta=" + s.TemplateTa + " fm=" + s.TemplateFm + " tr=" + s.TemplateTraitNumber);
        Ok(s.Ability0Canon == CanonAb0 && s.Logic00Canon == CanonLg00 && s.Logic01Canon == CanonLg01 && s.Ability1Canon == CanonAb1 && s.Logic10Canon == CanonLg10 && s.TemplateAbilityCanon == CanonTmplAb0 && s.TemplateLogicCanon == CanonTmplLg00, "DATA.snapshot.canonStrings.inlined", "inlined canon");

        var ctx = Ready(pool, 48101);
        Ok(card != null && RuleCore.StructuredFollowUp410OwnsForTest(card), "DATA.owns.GOF31");
        Ok(card != null && RuleCore.StructuredFollowUp410TemplateReadyForTest(ctx, card), "DATA.templateReady.GOF31.token.rows.buffs");

        // live truth canon（走既有公开 wrapper，与快照逐字比）
        var tc = CardAbilitiesTruth.Find("GOF31");
        bool truthOk = tc != null && tc.abilities != null && tc.abilities.Length == 2
                       && tc.abilities[0] != null && tc.abilities[0].trigger == 0 && tc.abilities[0].logic != null && tc.abilities[0].logic.Length == 2
                       && tc.abilities[1] != null && tc.abilities[1].trigger == 410 && tc.abilities[1].abilityContext == 30 && tc.abilities[1].logic != null && tc.abilities[1].logic.Length == 1;
        Ok(truthOk, "DATA.truthShape.GOF31.ab0.trigger0.2logic(30,320).ab1.trigger410.ctx30.1logic(260)", truthOk ? "" : "truth ability/logic shape drift");
        if (truthOk)
        {
            var a0 = tc.abilities[0]; var a1 = tc.abilities[1];
            Ok(RuleCore.StructuredGatedTraitGateCanonForTest(a0) == CanonAb0 && RuleCore.StructuredGatedTraitLogicCanonForTest(a0.logic[0]) == CanonLg00 && RuleCore.StructuredGatedTraitLogicCanonForTest(a0.logic[1]) == CanonLg01
               && RuleCore.StructuredGatedTraitGateCanonForTest(a1) == CanonAb1 && RuleCore.StructuredGatedTraitLogicCanonForTest(a1.logic[0]) == CanonLg10,
               "DATA.canon.live.GOF31.all5", "live truth canon differs");
            var tt = CardAbilitiesTruth.Find(TmplId);
            bool tmplCanon = tt != null && tt.abilities != null && tt.abilities.Length == 1 && tt.abilities[0] != null && tt.abilities[0].trigger == 0 && tt.abilities[0].logic != null && tt.abilities[0].logic.Length == 1
                && RuleCore.StructuredGatedTraitGateCanonForTest(tt.abilities[0]) == CanonTmplAb0 && RuleCore.StructuredGatedTraitLogicCanonForTest(tt.abilities[0].logic[0]) == CanonTmplLg00;
            Ok(tmplCanon, "DATA.templateTruthCanon.cde6.ability.null.logic.ca30.blind", tmplCanon ? "" : "live template truth canon differs");
        }

        // 运行时模板本体
        var tmpl = ctx.FindEnchantmentTemplate(TmplId);
        var trows = tmpl != null ? tmpl.TriggerAbilityRowsOf(0) : null;
        var tr = trows != null && trows.Length == 1 ? trows[0] : null;
        Ok(tmpl != null && tmpl.CardType == 20 && tmpl.SpellType == 0 && tmpl.Name == "EnchantmentCloud of Smoke" && tr != null && tr.Ab == 0 && tr.Lg == 0 && tr.Trigger == 0 && tr.TriggerValue == 0 && tr.Ca == 30 && tr.Ta == 10 && tr.Fm == 1 && tr.Pa == 0,
           "DATA.runtimeTemplate.cde6.tactic20.trigger0.row.ab0.lg0.ca30.ta10.fm1.pa0", tmpl == null ? "null" : "cardType=" + tmpl.CardType + " spell=" + tmpl.SpellType + " name=" + tmpl.Name + " rows=" + (trows == null ? -1 : trows.Length) + (tr == null ? "" : " ca=" + tr.Ca + " ta=" + tr.Ta + " fm=" + tr.Fm + " pa=" + tr.Pa));
        var tset = tmpl != null ? tmpl.AbilityTargetCriteriaAt(0, 0) : null;
        Ok(tset != null && tset.TargetsAffected == 10 && tset.EnemyUnits == 1 && tset.FriendlyUnits == 0 && tset.IncludeHero == 1 && tset.IncludeMinions == 1 && tset.IncludeRemnants == 0 && tset.IncludeSelf == 0
           && tset.TraitsFilter == 975 && tset.ExcludeTrait == 1 && tset.MaxTargets == 1 && tset.KeywordFilter == 0 && tset.TargetSelectMethod == 0,
           "DATA.runtimeTemplate.cde6.criteria.ta10.enemy.hero+minions.unblind(excludeTrait).max1", tset == null ? "null" : "ta=" + tset.TargetsAffected + " en=" + tset.EnemyUnits + " h/m=" + tset.IncludeHero + "/" + tset.IncludeMinions + " tr=" + tset.TraitsFilter + " ex=" + tset.ExcludeTrait + " max=" + tset.MaxTargets);
        var tcond = tmpl != null ? tmpl.AbilityTargetConditionAt(0, 0) : null;
        Ok(tcond == null || (tcond.Condition == 0 && !tcond.Exclude), "DATA.runtimeTemplate.cde6.noCondition", tcond == null ? "null(absent)" : "cond=" + tcond.Condition + " ex=" + tcond.Exclude);
        var buffs = tmpl != null ? CardDatabase.AbilityBuffsOf(tmpl) : null;
        var br = buffs != null && buffs.Count == 1 ? buffs[0] : null;
        Ok(buffs != null && buffs.Count == 1 && br != null && br.Ab == 0 && br.Lg == 0 && !br.IsHandBuff && br.BuffType == 3 && br.Trait == 975 && br.TraitValue == 0 && br.UntilPlayerTurnStart == 1
           && br.HealthValueOptions == 0 && br.HealthChange == 0 && br.MeleeAttackChange == 0 && br.RangeAttackChange == 0 && br.ArmourChange == 0 && br.UntilEndOfTurn == 0 && br.UntilEnemyTurnStart == 0 && br.PermanentBuff == 0 && br.DoNotStack == 0,
           "DATA.runtimeTemplate.cde6.abilityBuffs.single.ab0.lg0.buffEffect.buffType3.trait975.traitValue0.untilPlayerTurnStart1", buffs == null ? "null(unknown)" : "count=" + buffs.Count + (br == null ? "" : " at=" + (br.IsHandBuff ? "handBuff" : "buffEffect") + " bt=" + br.BuffType + " tr=" + br.Trait + " tv=" + br.TraitValue + " ups=" + br.UntilPlayerTurnStart + " hvo=" + br.HealthValueOptions));

        // 运行时普通卡行（v50 triggerAbilityIndices；Ta/Fm/Mult 对普通卡恒 -1，不当 truth 读）
        var rows0 = card != null ? card.TriggerAbilityRowsOf(0) : null;
        var rows410 = card != null ? card.TriggerAbilityRowsOf(410) : null;
        Ok(rows0 != null && rows0.Length == 2 && rows0[0].Ca == 30 && rows0[0].Ab == 0 && rows0[0].Lg == 0 && rows0[0].Pa == 0 && rows0[1].Ca == 320 && rows0[1].Ab == 0 && rows0[1].Lg == 1 && rows0[1].Pa == 0
           && rows410 != null && rows410.Length == 1 && rows410[0].Ca == 260 && rows410[0].Ab == 1 && rows410[0].Lg == 0 && rows410[0].Pa == 0,
           "DATA.runtimeCard.GOF31.trigger0rows(30@0,0;320@0,1).trigger410row(260@1,0)", "r0=" + (rows0 == null ? -1 : rows0.Length) + " r410=" + (rows410 == null ? -1 : rows410.Length));

        // 负例：非白名单卡/漂移卡 ⇒ 本 owner 不认领；既有 owner 仍认领自己的代表行
        var sw56 = Get(pool, "SW56"); var ash43 = Get(pool, "ASH43"); var ash46 = Get(pool, "ASH46"); var gof41 = Get(pool, "GOF41"); var um82 = Get(pool, "UM82"); var sau52 = Get(pool, "SAU52"); var gof97 = Get(pool, "GOF97"); var gof70 = Get(pool, "GOF70"); var tl51 = Get(pool, "TL51"); var tl33 = Get(pool, "TL33");
        bool noneClaimed = sw56 != null && ash43 != null && ash46 != null && gof41 != null && um82 != null && sau52 != null && gof97 != null && gof70 != null && tl51 != null && tl33 != null && card != null;
        if (noneClaimed)
        {
            CardDef[] others = { sw56, ash43, ash46, gof41, um82, sau52, gof97, gof70, tl51, tl33 };
            for (int i = 0; i < others.Length; i++) if (RuleCore.StructuredFollowUp410OwnsForTest(others[i])) noneClaimed = false;
        }
        Ok(noneClaimed, "DATA.negative.FollowUp410.notClaimed.SW56/ASH43/ASH46/GOF41/UM82/SAU52/GOF97/GOF70/TL51/TL33");
        Ok(card != null && !RuleCore.StructuredTriggerEffectInCardOwnsTacticForTest(card), "DATA.boundary.GOF31.notClaimedByT9.TEIC");
        Ok(card != null && !RuleCore.StructuredSelfDestruct52OwnsTacticForTest(card) && !RuleCore.StructuredTraitBuffOwnsTacticForTest(card) && !RuleCore.StructuredTimedStatBuffOwnsTacticForTest(card), "DATA.boundary.GOF31.notClaimedByOldTacticOwners");
        Ok(ash43 != null && RuleCore.StructuredTriggerEffectInCardOwnsTacticForTest(ash43) && ash46 != null && RuleCore.StructuredTriggerEffectInCardOwnsTacticForTest(ash46) && gof41 != null && RuleCore.StructuredTriggerEffectInCardOwnsTacticForTest(gof41), "DATA.boundary.oldOwner.T9.stillOwns.ASH43/ASH46/GOF41");
        Ok(um82 != null && RuleCore.StructuredCodex145OwnsKeywordForTest(um82, "codex"), "DATA.boundary.oldOwner.Codex145.stillOwns.UM82");
        Ok(sau52 != null && RuleCore.StructuredSelfDestruct52OwnsTacticForTest(sau52), "DATA.boundary.oldOwner.SelfDestruct52.stillOwns.SAU52");
        Ok(gof97 != null && RuleCore.StructuredMob97OwnsKeywordForTest(gof97, "mob"), "DATA.boundary.oldOwner.Mob97.stillOwns.GOF97");
        Ok(gof70 != null && RuleCore.StructuredMob300OwnsTriggerForTest(gof70, 300), "DATA.boundary.oldOwner.Mob300.stillOwns.GOF70.trigger300");
        Ok(tl51 != null && RuleCore.StructuredTraitBuffOwnsTacticForTest(tl51), "DATA.boundary.oldOwner.TraitBuff.stillOwns.TL51");
        Ok(tl33 != null && RuleCore.StructuredTimedStatBuffOwnsTacticForTest(tl33), "DATA.boundary.oldOwner.TimedStatBuff.stillOwns.TL33");
        bool idsClean = true;
        string[] oldIdSets = { "TL51", "TL33", "GOF70", "GOF97", "ASH43", "UM82", "SAU52" };
        for (int i = 0; i < oldIdSets.Length; i++) if (oldIdSets[i] == "GOF31") idsClean = false;
        Ok(idsClean && RuleCore.StructuredTraitBuffIdsForTest().Length > 0 && RuleCore.StructuredTimedStatBuffIdsForTest().Length > 0 && RuleCore.StructuredMob300IdsForTest().Length > 0 && RuleCore.StructuredMob97IdsForTest().Length > 0, "DATA.boundary.oldOwner.tables.nonEmpty.and.noGOF31");

        var fakeCost = new CardDef("GOF31", "Cloud of Smoke", "tactic", RealDesc, "rare", "Goff", 99, 0, 0, 0);
        var fakeName = new CardDef("GOF31", "Not Cloud of Smoke", "tactic", RealDesc, "rare", "Goff", 2, 0, 0, 0);
        var fakeUnit = new CardDef("GOF31", "Cloud of Smoke", "unit", RealDesc, "rare", "Goff", 2, 1, 1, 0);
        Ok(!RuleCore.StructuredFollowUp410OwnsForTest(fakeCost), "DATA.negative.drift.cost99.notClaimed");
        Ok(!RuleCore.StructuredFollowUp410OwnsForTest(fakeName), "DATA.negative.drift.wrongName.notClaimed");
        Ok(!RuleCore.StructuredFollowUp410OwnsForTest(fakeUnit), "DATA.negative.drift.unitNotTactic.notClaimed");
        Ok(!RuleCore.StructuredFollowUp410TemplateReadyForTest(ctx, fakeCost) && !RuleCore.StructuredFollowUp410TemplateReadyForTest(ctx, fakeName), "DATA.negative.drift.templateReadyFalse");
        var badPoolData = new List<CardDef>(pool);
        badPoolData.Add(new CardDef(TmplId, "EnchantmentCloud of Smoke", "unit", "", "common", "Test", 1, 0, 1, 0));   // 先查 CardPool ⇒ 遮住真模板（CardType20→0）
        var badCtx = NewCtx(badPoolData, 48102);
        Ok(card != null && !RuleCore.StructuredFollowUp410TemplateReadyForTest(badCtx, card), "DATA.negative.drift.runtimeTemplateCardType0.notReady");
        ResetMine();
        Ok(Exec == 0 && InitApplied == 0 && FollowClaims == 0 && FollowRuns == 0 && Ctx30Rej == 0 && TmplTrig == 0 && TmplDecided == 0 && TmplApplied == 0, "DATA.readonlyChecks.noCounter", Counters());
    }

    // ================================================================== 正例①：0 辆载具 ⇒ 只初发 1 盲；N_init=3 ⇒ 恰 1 次随机；己方不误伤、敌方多类型池只中 1
    static void SectionZeroVehicles(List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ready(pool, 48110);
        var ps = ctx.Players[0]; var os = ctx.Players[1];
        var ownHero = ps.Warlord; var foeHero = os.Warlord;
        var allyA = PlaceReady(ctx, 0, 1, Get(pool, "BL26"));   // 真非载具 kw5
        var allyB = PlaceReady(ctx, 0, 2, Get(pool, "BL2"));    // 真非载具 kw5
        var e1 = PlaceReady(ctx, 1, 1, Foe("B481_Z_E1", 10, 4));
        var e2 = PlaceReady(ctx, 1, 2, Foe("B481_Z_E2", 10, 3));
        bool pre = allyA != null && allyB != null && e1 != null && e2 != null && ownHero != null && foeHero != null;
        Ok(pre, "ZERO.fixture.ownHero+2nonVehicle+enemyHero+2minions");
        if (!pre) return;
        int ohpH = ownHero.Health, ohpM = ownHero.MaxHealth, fhp = foeHero.Health, aHp = allyA.Health, bHp = allyB.Health, e1Hp = e1.Health, e2Hp = e2.Health;
        int e1Atk = e1.Attack, e2Atk = e2.Attack, e1R = e1.RangedAttack, e2R = e2.RangedAttack;
        FillRandom(ctx, 0);
        int rng0 = ctx.RandomNumbersIndex;
        int eb, ea; int code = PlayTacticFromHand(ctx, Get(pool, "GOF31"), out eb, out ea);
        Ok(code == RuleCodes.OK && eb - ea == 2 && ps.Energy == 18, "ZERO.play.ok.cost2", "code=" + code + " energy " + eb + "->" + ea);
        Ok(Exec == 1 && InitApplied == 1 && FollowClaims == 1 && FollowRuns == 1 && Ctx30Rej == 0 && TmplTrig == 0 && TmplDecided == 0 && TmplApplied == 0, "ZERO.ownerOnce.initialOnly.noTemplateTrigger", Counters());
        Ok(ctx.RandomNumbersIndex - rng0 == 1, "ZERO.rngDelta==1.onlyInitialN3", "delta=" + (ctx.RandomNumbersIndex - rng0));
        int total = Layers(e1) + Layers(e2) + Layers(foeHero);
        int totalOwned = OwnedBuffs(e1) + OwnedBuffs(e2) + OwnedBuffs(foeHero);
        Ok(total == 1 && totalOwned == 1 && RecVal(e1) + RecVal(e2) + RecVal(foeHero) == 1, "ZERO.exactlyOneEnemyBlind.layer1.owned1.record1", "layers=" + Layers(e1) + "/" + Layers(e2) + "/" + Layers(foeHero) + " owned=" + totalOwned + " rec=" + RecVal(e1) + "/" + RecVal(e2) + "/" + RecVal(foeHero));
        bool ownClean = !ownHero.IsBlind && Layers(ownHero) == 0 && !allyA.IsBlind && Layers(allyA) == 0 && !allyB.IsBlind && Layers(allyB) == 0 && OwnedBuffs(ownHero) == 0 && OwnedBuffs(allyA) == 0 && OwnedBuffs(allyB) == 0;
        Ok(ownClean && allyA.IsAlive && allyB.IsAlive && ownHero.IsAlive, "ZERO.ownHero.nonVehicles.notBlinded.notHarmfullyTouched");
        Ok(e1.Health == e1Hp && e2.Health == e2Hp && foeHero.Health == fhp && ownHero.Health == ohpH && allyA.Health == aHp && allyB.Health == bHp && ownHero.MaxHealth == ohpM && e1.MaxHealth == 10 && e2.MaxHealth == 10,
           "ZERO.healthValueOptions17.noHeal.noHealthChange.allUnits", "e1=" + e1.Health + " e2=" + e2.Health + " heroF=" + foeHero.Health + " own=" + ownHero.Health + "/" + allyA.Health + "/" + allyB.Health);
        bool atkOk = e1.Attack == e1Atk && e2.Attack == e2Atk && (Layers(e1) == 0 ? e1.RangedAttack == e1R : e1.RangedAttack == 0) && (Layers(e2) == 0 ? e2.RangedAttack == e2R : e2.RangedAttack == 0);
        Ok(atkOk, "ZERO.blindOnlyRangedProjectionZero.meleeUnchanged", "e1 atk/rng=" + e1.Attack + "/" + e1.RangedAttack + " e2=" + e2.Attack + "/" + e2.RangedAttack);
        Ok(TotalEnchantments(ctx) == 0 && TempCount(allyA) == 0 && TempCount(allyB) == 0 && TempCount(ownHero) == 0 && TempCount(e1) == (Layers(e1) > 0 ? 1 : 0) && TempCount(e2) == (Layers(e2) > 0 ? 1 : 0), "ZERO.noActiveEnchantments.noBuffOnNonTargets", "enc=" + TotalEnchantments(ctx) + " temps=" + TempCount(ownHero) + "/" + TempCount(allyA) + "/" + TempCount(allyB) + "/" + TempCount(e1) + "/" + TempCount(e2));
        Ok(HandCountOf(ps, "GOF31") == 0 && ps.Discard.Count == 1 && ps.Discard[0] != null && ps.Discard[0].Card != null && ps.Discard[0].Card.Id == "GOF31", "ZERO.cardGoesToCemetery.normalCtx30Path", "discard=" + ps.Discard.Count + " hand=" + ps.Hand.Count + " handGof=" + HandCountOf(ps, "GOF31") + " disc0=" + (ps.Discard.Count > 0 && ps.Discard[0] != null && ps.Discard[0].Card != null ? ps.Discard[0].Card.Id : "null"));
    }

    // ================================================================== 正例②：1 辆载具 + 非载具/残骸载具/督军诱饵 ⇒ 只1次模板；初发与模板各盲1个不同敌人；N=3→1,N=2→1
    static void SectionOneVehicleWithDecoys(List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ready(pool, 48120);
        var ps = ctx.Players[0];
        var veh = PlaceReady(ctx, 0, 1, Get(pool, "ASH32"));    // 真卡 Vehicle(kw10)
        var non = PlaceReady(ctx, 0, 2, Get(pool, "BL26"));     // 真卡非载具(kw5)
        var rem = PlaceReady(ctx, 0, 3, Get(pool, "BL72"));     // 真卡 Vehicle(kw10) 但置残骸 ⇒ 不算外层
        var ownHero = ps.Warlord;
        var e1 = PlaceReady(ctx, 1, 1, Foe("B481_O_E1", 10, 4));
        var e2 = PlaceReady(ctx, 1, 2, Foe("B481_O_E2", 10, 3));
        var foeHero = ctx.Players[1].Warlord;
        bool pre = veh != null && veh.Card.KeywordId == 10 && non != null && non.Card.KeywordId != 10 && rem != null && rem.Card.KeywordId == 10 && e1 != null && e2 != null && foeHero != null && ownHero != null;
        Ok(pre, "ONE.fixture.realVehiclesKw10.decoyNonVehicle.decoyRemnantVehicle.ownHero");
        if (!pre) return;
        rem.IsRemnant = true;
        int vHp = veh.Health, vAtk = veh.Attack, vRng = veh.RangedAttack, vArm = veh.Armor;
        int nHp = non.Health, nAtk = non.Attack, nRng = non.RangedAttack, rHp = rem.Health, oHp = ownHero.Health;
        int e1R = e1.RangedAttack, e2R = e2.RangedAttack, fR = foeHero.RangedAttack, e1Hp = e1.Health, e2Hp = e2.Health, fHp = foeHero.Health;
        FillRandom(ctx, 0);
        int rng0 = ctx.RandomNumbersIndex;
        int eb, ea; int code = PlayTacticFromHand(ctx, Get(pool, "GOF31"), out eb, out ea);
        Ok(code == RuleCodes.OK && eb - ea == 2, "ONE.play.ok.cost2", "code=" + code + " energy " + eb + "->" + ea);
        Ok(Exec == 1 && InitApplied == 1 && FollowClaims == 1 && FollowRuns == 1 && Ctx30Rej == 0 && TmplTrig == 1 && TmplDecided == 1 && TmplApplied == 1, "ONE.onlyRealNonRemnantOwnVehicleTriggersTemplate.once", Counters());
        Ok(ctx.RandomNumbersIndex - rng0 == 2, "ONE.rngDelta==2.initialN3(1)+templateN2(1)", "delta=" + (ctx.RandomNumbersIndex - rng0));
        int total = Layers(e1) + Layers(e2) + Layers(foeHero);
        int owned = OwnedBuffs(e1) + OwnedBuffs(e2) + OwnedBuffs(foeHero);
        int n1 = (Layers(e1) == 1 ? 1 : 0) + (Layers(e2) == 1 ? 1 : 0) + (Layers(foeHero) == 1 ? 1 : 0);
        Ok(total == 2 && n1 == 2 && owned == 2 && RecVal(e1) + RecVal(e2) + RecVal(foeHero) == 2, "ONE.twoDistinctEnemiesEachLayer1.noDuplicatesWhenNrem2picks2", "e1=" + Ds(e1) + " e2=" + Ds(e2) + " heroF=" + Ds(foeHero));
        bool shapeOk = true; UnitState[] foes = { e1, e2, foeHero }; int[] fr = { e1R, e2R, fR };
        for (int i = 0; i < foes.Length; i++)
        {
            var u = foes[i]; int L = Layers(u);
            if (L == 0) { if (u.IsBlind || u.RangedAttack != fr[i] || OwnedBuffs(u) != 0 || TempCount(u) != 0) shapeOk = false; }
            else { if (!u.IsBlind || L != 1 || u.RangedAttack != 0 || OwnedBuffs(u) != 1 || TempCount(u) != 1 || RecVal(u) != 1 || RecCount(u) != 1 || !OwnedBuffShapeOk(u, 0) || u.BlindedAtStartOfTurn || u.Attack != 1) shapeOk = false; }
        }
        Ok(shapeOk, "ONE.blindShapeOk.rangedZeroWhileBlind.unblindedKeepsRanged.attackMeleeUnchanged.owner0.myNextTurnTemp", "e1=" + Ds(e1) + " e2=" + Ds(e2) + " heroF=" + Ds(foeHero));
        Ok(e1.Health == e1Hp && e2.Health == e2Hp && foeHero.Health == fHp && veh.Health == vHp && non.Health == nHp && rem.Health == rHp && ownHero.Health == oHp, "ONE.noHealthChangeOnAnyUnit.healthValueOptions17.noHeal", "e1=" + e1.Health + " e2=" + e2.Health + " veh=" + veh.Health + " non=" + non.Health);
        Ok(!veh.IsBlind && Layers(veh) == 0 && TempCount(veh) == 0 && RecCount(veh) == 0 && EncCount(veh) == 0 && veh.Attack == vAtk && veh.RangedAttack == vRng && veh.Armor == vArm && veh.Health == vHp && veh.IsAlive,
           "ONE.vehicleNotBlinded.ca320Dormant.noBuffNoStatChange.noEnchant", Ds(veh));
        Ok(!non.IsBlind && Layers(non) == 0 && TempCount(non) == 0 && non.Attack == nAtk && non.RangedAttack == nRng && !ownHero.IsBlind && Layers(ownHero) == 0 && TempCount(ownHero) == 0 && ownHero.Health == oHp && rem.IsRemnant && rem.IsAlive && !rem.IsBlind && Layers(rem) == 0 && TempCount(rem) == 0,
           "ONE.decoysUntouched.nonVehicleOwnHeroRemnantVehicleNotOuterNotBlinded", Ds(non) + " heroOwn=" + Ds(ownHero) + " rem=" + Ds(rem));
        Ok(TotalEnchantments(ctx) == 0, "ONE.noActiveEnchantments.anywhere", "enc=" + TotalEnchantments(ctx));
    }

    // ================================================================== 随机分布：3 个非盲敌人（2 部队+督军）+ 2 辆载具 ⇒ 填 0/1/2 两发模板独立选、可重复命中；另证可各选不同
    static void SectionDistributionAndIndependentRolls(List<CardDef> pool, int[] doubleIdx, int[] singleIdx)
    {
        for (int k = 0; k < 3; k++)
        {
            ResetMine();
            var ctx = Ready(pool, 48200 + k);
            var ps = ctx.Players[0];
            var v1 = PlaceReady(ctx, 0, 1, Get(pool, "ASH32")); var v2 = PlaceReady(ctx, 0, 2, Get(pool, "BL72"));
            var e0 = PlaceReady(ctx, 1, 1, Foe("B481_R_E0", 10, 4)); var e1 = PlaceReady(ctx, 1, 2, Foe("B481_R_E1", 10, 3)); var eh = ctx.Players[1].Warlord;
            if (v1 == null || v2 == null || e0 == null || e1 == null || eh == null) { Ok(false, "DIST.fill" + k + ".fixture.missing"); continue; }
            UnitState[] foes = { e0, e1, eh };
            int[] baseR = { e0.RangedAttack, e1.RangedAttack, eh.RangedAttack }; int[] baseHp = { e0.Health, e1.Health, eh.Health }; int[] baseMax = { e0.MaxHealth, e1.MaxHealth, eh.MaxHealth }; int[] baseAtk = { e0.Attack, e1.Attack, eh.Attack }; int[] baseArm = { e0.Armor, e1.Armor, eh.Armor };
            int v1Atk = v1.Attack, v1Rng = v1.RangedAttack, v1Hp = v1.Health, v2Atk = v2.Attack, v2Rng = v2.RangedAttack, v2Hp = v2.Health;
            FillRandom(ctx, k);
            int rng0 = ctx.RandomNumbersIndex;
            int eb, ea; int code = PlayTacticFromHand(ctx, Get(pool, "GOF31"), out eb, out ea);
            string P = "DIST.fill" + k + ".";
            Ok(code == RuleCodes.OK && eb - ea == 2, P + "play.ok.cost2", "code=" + code + " energy " + eb + "->" + ea);
            Ok(Exec == 1 && InitApplied == 1 && FollowClaims == 1 && FollowRuns == 1 && Ctx30Rej == 0 && TmplTrig == 2 && TmplDecided == 2 && TmplApplied == 2, P + "ownerOnce.templateTriggers2.decisions2.applied2", Counters());
            Ok(ctx.RandomNumbersIndex - rng0 == 3, P + "rngDelta==3.initial(0,3)+twoTemplates(each0,2)", "delta=" + (ctx.RandomNumbersIndex - rng0));
            int dbl = -1, sgl = -1, zero = 0, sum = 0; bool shape = true;
            for (int i = 0; i < foes.Length; i++)
            {
                var u = foes[i]; int Lv = Layers(u); sum += Lv;
                if (Lv == 2) dbl = i; else if (Lv == 1) sgl = i; else if (Lv == 0) zero++; else shape = false;
                if (Lv > 0) { if (!u.IsBlind || u.RangedAttack != 0 || OwnedBuffs(u) != Lv || TempCount(u) != Lv || RecVal(u) != Lv || RecCount(u) != 1 || !OwnedBuffShapeOk(u, 0) || u.BlindedAtStartOfTurn) shape = false; }
                else if (Lv == 0) { if (u.IsBlind || u.RangedAttack != baseR[i] || OwnedBuffs(u) != 0 || TempCount(u) != 0 || RecVal(u) != 0) shape = false; }
                if (u.Health != baseHp[i] || u.MaxHealth != baseMax[i] || u.Attack != baseAtk[i] || u.Armor != baseArm[i]) shape = false;
            }
            Ok(sum == 3 && shape, P + "totalBlindLayers3.shapeOk.ranged0whileBlind/restoredWhenUnblinded.hpMaxAtkArmorUnchanged", "layers=" + Layers(e0) + "/" + Layers(e1) + "/" + Layers(eh) + " e0=" + Ds(e0) + " e1=" + Ds(e1) + " hero=" + Ds(eh));
            Ok(dbl >= 0 && sgl >= 0 && zero == 1, P + "distribution.is{2,1,0}.oneEnemyHitByBothVehicles", "doubleIdx=" + dbl + " singleIdx=" + sgl + " zero=" + zero);
            doubleIdx[k] = dbl; singleIdx[k] = sgl;
            Ok(!v1.IsBlind && Layers(v1) == 0 && TempCount(v1) == 0 && RecCount(v1) == 0 && EncCount(v1) == 0 && v1.Attack == v1Atk && v1.RangedAttack == v1Rng && v1.Health == v1Hp
               && !v2.IsBlind && Layers(v2) == 0 && TempCount(v2) == 0 && RecCount(v2) == 0 && EncCount(v2) == 0 && v2.Attack == v2Atk && v2.RangedAttack == v2Rng && v2.Health == v2Hp,
               P + "ownVehiclesUnaffected.ca320Dormant.healthValueOptions17.noHeal.noStatChange", Ds(v1) + " " + Ds(v2));
            Ok(TotalEnchantments(ctx) == 0 && ResidualOwnedBuffs(ctx) == (dbl >= 0 ? 3 : 0), P + "noEnchantments.ownedBuffCount==3(1+2 layers)", "enc=" + TotalEnchantments(ctx));
        }
        Ok(doubleIdx.Length == 3 && doubleIdx[0] >= 0 && doubleIdx[1] >= 0 && doubleIdx[2] >= 0 && doubleIdx[0] != doubleIdx[1] && doubleIdx[1] != doubleIdx[2] && doubleIdx[0] != doubleIdx[2], "DIST.doubleTargetRotatesWithFillValue=0/1/2.independentUniformIndex", "double targets @" + doubleIdx[0] + "," + doubleIdx[1] + "," + doubleIdx[2]);
        Ok(singleIdx.Length == 3 && singleIdx[0] >= 0 && singleIdx[1] >= 0 && singleIdx[2] >= 0 && singleIdx[0] != singleIdx[1] && singleIdx[1] != singleIdx[2] && singleIdx[0] != singleIdx[2] && singleIdx[0] != doubleIdx[0] && singleIdx[1] != doubleIdx[1] && singleIdx[2] != doubleIdx[2], "DIST.initialTargetRotatesAndIsNeverRetemplated(landedBeforeTemplateSelection)", "single targets @" + singleIdx[0] + "," + singleIdx[1] + "," + singleIdx[2]);

        // (d) 同一池两辆载具各自独立随机：初始0、第一辆0、第二辆1 ⇒ 三敌各中1（可不同，不是强制相同）
        ResetMine();
        var ctx2 = Ready(pool, 48250);
        var w1 = PlaceReady(ctx2, 0, 1, Get(pool, "ASH32")); var w2 = PlaceReady(ctx2, 0, 2, Get(pool, "BL72"));
        var f0 = PlaceReady(ctx2, 1, 1, Foe("B481_RD_E0", 10, 4)); var f1 = PlaceReady(ctx2, 1, 2, Foe("B481_RD_E1", 10, 3)); var fh = ctx2.Players[1].Warlord;
        if (w1 == null || w2 == null || f0 == null || f1 == null || fh == null) { Ok(false, "DIST.independent.fixture.missing"); return; }
        FillRandom(ctx2, 0);
        int start = ctx2.RandomNumbersIndex; int RL = ctx2.RandomNumbers.Length;
        ctx2.RandomNumbers[start % RL] = 0; ctx2.RandomNumbers[(start + 1) % RL] = 0; ctx2.RandomNumbers[(start + 2) % RL] = 1;
        int eb2, ea2; int code2 = PlayTacticFromHand(ctx2, Get(pool, "GOF31"), out eb2, out ea2);
        Ok(code2 == RuleCodes.OK && eb2 - ea2 == 2, "DIST.independent.play.ok.cost2", "code=" + code2 + " energy " + eb2 + "->" + ea2);
        Ok(Exec == 1 && InitApplied == 1 && FollowClaims == 1 && FollowRuns == 1 && TmplTrig == 2 && TmplDecided == 2 && TmplApplied == 2, "DIST.independent.counters", Counters());
        Ok(ctx2.RandomNumbersIndex - start == 3, "DIST.independent.rngDelta==3.secondVehicleStillRolls(0,2)", "delta=" + (ctx2.RandomNumbersIndex - start));
        Ok(Layers(f0) == 1 && Layers(f1) == 1 && Layers(fh) == 1 && OwnedBuffs(f0) == 1 && OwnedBuffs(f1) == 1 && OwnedBuffs(fh) == 1 && (f0.RangedAttack == 0) && (f1.RangedAttack == 0) && !w1.IsBlind && !w2.IsBlind && Layers(w1) == 0 && Layers(w2) == 0,
           "DIST.independent.rolls(0,0,1)=>threeDistinctEnemiesEachBlindOnce.notForcedSame", "e0=" + Ds(f0) + " e1=" + Ds(f1) + " hero=" + Ds(fh));
    }

    // ================================================================== 正例③：2 辆载具 + 2 敌人（1 部队+督军）：初发 N=2 掷1；模板各看 N=1 不掷；同一名敌人被两辆各选一次 ⇒ layer2
    static void SectionTwoVehiclesDuplicateAcrossHeroAndMinion(List<CardDef> pool)
    {
        bool[] heroIsDouble = new bool[2];
        for (int fill = 0; fill < 2; fill++)
        {
            ResetMine();
            var ctx = Ready(pool, 48260 + fill);
            var v1 = PlaceReady(ctx, 0, 1, Get(pool, "ASH32")); var v2 = PlaceReady(ctx, 0, 2, Get(pool, "BL72"));
            var m = PlaceReady(ctx, 1, 1, Foe("B481_D_M", 10, 4)); var h = ctx.Players[1].Warlord;
            if (v1 == null || v2 == null || m == null || h == null) { Ok(false, "DUP.fill" + fill + ".fixture.missing"); continue; }
            int mR = m.RangedAttack, hR = h.RangedAttack, hpM = m.Health, hpH = h.Health, mAtk = m.Attack, v1Hp = v1.Health, v2Hp = v2.Health;
            FillRandom(ctx, fill);
            int rng0 = ctx.RandomNumbersIndex;
            int eb, ea; int code = PlayTacticFromHand(ctx, Get(pool, "GOF31"), out eb, out ea);
            string P = "DUP.fill" + fill + ".";
            Ok(code == RuleCodes.OK && eb - ea == 2, P + "play.ok.cost2", "code=" + code + " energy " + eb + "->" + ea);
            Ok(Exec == 1 && InitApplied == 1 && FollowClaims == 1 && FollowRuns == 1 && Ctx30Rej == 0 && TmplTrig == 2 && TmplDecided == 2 && TmplApplied == 2, P + "twoVehiclesEachTriggerTemplate.decisions2.applied2", Counters());
            Ok(ctx.RandomNumbersIndex - rng0 == 1, P + "rngDelta==1.onlyInitialN2.templatesEachSeeN1 => noRoll", "delta=" + (ctx.RandomNumbersIndex - rng0));
            int lm = Layers(m), lh = Layers(h);
            Ok(lm + lh == 3 && ((lm == 1 && lh == 2) || (lm == 2 && lh == 1)), P + "enemyMinion+hero.layers{1,2}.bothSelectedByTemplateOnRemainingOne", "minion=" + Ds(m) + " hero=" + Ds(h));
            bool shape = m.IsBlind && h.IsBlind && OwnedBuffs(m) == lm && OwnedBuffs(h) == lh && TempCount(m) == lm && TempCount(h) == lh && RecVal(m) == lm && RecVal(h) == lh && OwnedBuffShapeOk(m, 0) && OwnedBuffShapeOk(h, 0)
                         && m.RangedAttack == 0 && h.RangedAttack == 0 && m.Attack == mAtk && m.Health == hpM && h.Health == hpH && m.MaxHealth == 10 && v1.Health == v1Hp && v2.Health == v2Hp && !v1.IsBlind && !v2.IsBlind && Layers(v1) == 0 && Layers(v2) == 0 && TempCount(v1) == 0 && TempCount(v2) == 0;
            Ok(shape, P + "layeredBlindShapeOk.enemyHeroAndMinionBothCanBeTemplatedBlind.vehiclesUntouched.noHealthChange", "minion=" + Ds(m) + " hero=" + Ds(h));
            heroIsDouble[fill] = lh == 2;
        }
        Ok(heroIsDouble[0] != heroIsDouble[1], "DUP.enemyHeroAndEnemyMinionEachCanBeDoubleTemplated(swapWithFill).bothEligible", "fill0 heroDouble=" + heroIsDouble[0] + " fill1 heroDouble=" + heroIsDouble[1]);
    }

    // ================================================================== 正例④：3 辆己方 Vehicle（+非载具诱饵）× 4 敌人：初发 N=4 掷1，三辆模板各看 N=3 掷1，全0 ⇒ 初始目标1层、下一名被三辆同选得3层
    static void SectionThreeVehicles(List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ready(pool, 48270);
        var v1 = PlaceReady(ctx, 0, 1, Get(pool, "ASH32")); var v2 = PlaceReady(ctx, 0, 2, Get(pool, "BL72")); var v3 = PlaceReady(ctx, 0, 3, Get(pool, "AM26"));
        var decoy = PlaceReady(ctx, 0, 5, Get(pool, "BL26")); var ownHero = ctx.Players[0].Warlord;
        var e0 = PlaceReady(ctx, 1, 1, Foe("B481_T3_E0", 10, 2)); var e1 = PlaceReady(ctx, 1, 2, Foe("B481_T3_E1", 10, 3)); var e2 = PlaceReady(ctx, 1, 3, Foe("B481_T3_E2", 10, 4)); var eh = ctx.Players[1].Warlord;
        bool pre = v1 != null && v2 != null && v3 != null && decoy != null && ownHero != null && e0 != null && e1 != null && e2 != null && eh != null;
        Ok(pre, "THREE.fixture.realVehicles ASH32+BL72+AM26(kw10)+nonVehicleOwn+hero+4foes", "v1=" + (v1 != null) + " v2=" + (v2 != null) + " v3=" + (v3 != null) + " decoy=" + (decoy != null) + " ownHero=" + (ownHero != null) + " e0=" + (e0 != null) + " e1=" + (e1 != null) + " e2=" + (e2 != null) + " eh=" + (eh != null));
        if (!pre) return;
        UnitState[] vs = { v1, v2, v3 }; int[] vAtk = { v1.Attack, v2.Attack, v3.Attack }; int[] vRng = { v1.RangedAttack, v2.RangedAttack, v3.RangedAttack }; int[] vHp = { v1.Health, v2.Health, v3.Health }; int[] vArm = { v1.Armor, v2.Armor, v3.Armor };
        int dHp = decoy.Health, dAtk = decoy.Attack, dRng = decoy.RangedAttack, oHp = ownHero.Health;
        UnitState[] foes = { e0, e1, e2, eh }; int[] fR = { e0.RangedAttack, e1.RangedAttack, e2.RangedAttack, eh.RangedAttack }; int[] fHp = { e0.Health, e1.Health, e2.Health, eh.Health };
        FillRandom(ctx, 0);
        int rng0 = ctx.RandomNumbersIndex;
        int eb, ea; int code = PlayTacticFromHand(ctx, Get(pool, "GOF31"), out eb, out ea);
        Ok(code == RuleCodes.OK && eb - ea == 2, "THREE.play.ok.cost2", "code=" + code + " energy " + eb + "->" + ea);
        Ok(Exec == 1 && InitApplied == 1 && FollowClaims == 1 && FollowRuns == 1 && Ctx30Rej == 0 && TmplTrig == 3 && TmplDecided == 3 && TmplApplied == 3, "THREE.threeVehiclesEachTriggerTemplateOnce.decisions3.applied3", Counters());
        Ok(ctx.RandomNumbersIndex - rng0 == 4, "THREE.rngDelta==4.initialN4(1)+threeTemplatesEachN3(3)", "delta=" + (ctx.RandomNumbersIndex - rng0));
        int c1 = 0, c3 = 0, c0 = 0, sum = 0; bool shape = true; string ls = "";
        for (int i = 0; i < foes.Length; i++)
        {
            var u = foes[i]; int Lk = Layers(u); sum += Lk; ls += (i > 0 ? "/" : "") + Lk;
            if (Lk == 1) c1++; else if (Lk == 3) c3++; else if (Lk == 0) c0++; else shape = false;
            if (Lk > 0) { if (!u.IsBlind || u.RangedAttack != 0 || OwnedBuffs(u) != Lk || TempCount(u) != Lk || RecVal(u) != Lk || RecCount(u) != 1 || !OwnedBuffShapeOk(u, 0)) shape = false; }
            else if (Lk == 0) { if (u.IsBlind || u.RangedAttack != fR[i] || OwnedBuffs(u) != 0 || TempCount(u) != 0 || RecVal(u) != 0) shape = false; }
            if (u.Health != fHp[i]) shape = false;
        }
        Ok(sum == 4 && c1 == 1 && c3 == 1 && c0 == 2 && shape, "THREE.layers{1,3,0,0}.initialTarget1.theNextSelectedByAll3Vehicles=3", "layers=" + ls + " e0=" + Ds(e0) + " e1=" + Ds(e1) + " e2=" + Ds(e2) + " hero=" + Ds(eh));
        bool ownOk = true;
        for (int i = 0; i < vs.Length; i++) { var v = vs[i]; if (v.IsBlind || Layers(v) != 0 || OwnedBuffs(v) != 0 || TempCount(v) != 0 || RecCount(v) != 0 || EncCount(v) != 0 || v.Attack != vAtk[i] || v.RangedAttack != vRng[i] || v.Health != vHp[i] || v.Armor != vArm[i] || !v.IsAlive) ownOk = false; }
        Ok(ownOk, "THREE.all3OwnVehiclesUnaffected.ca320Dormant.noStat/PermanentChange.noEnchant", Ds(v1) + " " + Ds(v2) + " " + Ds(v3));
        Ok(!decoy.IsBlind && Layers(decoy) == 0 && TempCount(decoy) == 0 && decoy.Health == dHp && decoy.Attack == dAtk && decoy.RangedAttack == dRng && !ownHero.IsBlind && Layers(ownHero) == 0 && TempCount(ownHero) == 0 && ownHero.Health == oHp, "THREE.ownNonVehicleAndHeroUntouched", Ds(decoy) + " " + Ds(ownHero));
        Ok(TotalEnchantments(ctx) == 0 && ResidualOwnedBuffs(ctx) == 4, "THREE.noEnchantments.ownedBuffLayersTotal4", "enc=" + TotalEnchantments(ctx) + " owned=" + ResidualOwnedBuffs(ctx));
    }

    // ================================================================== 边界①：已带 blind 的敌人不进初发池也不进模板池；初发目标落盘早于模板选择（所以不被模板再选）
    static void SectionAlreadyBlindExcluded(List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ready(pool, 48280);
        var v = PlaceReady(ctx, 0, 1, Get(pool, "ASH32"));
        var e0 = PlaceReady(ctx, 1, 1, Foe("B481_PREBLIND_E0", 10, 2));
        var e1 = PlaceReady(ctx, 1, 2, Foe("B481_PRE_E1", 10, 3));
        var eh = ctx.Players[1].Warlord;
        if (v == null || e0 == null || e1 == null || eh == null) { Ok(false, "PRE.fixture.missing"); return; }
        bool pre = RuleCore.StructuredTraitBuffApplyProbeForTest(ctx, e0, 975, 0, 2, 0, "B481PRE");   // 既有 W2 小径给 e0 预先上 blind(untilPlayerTurnStart owner0)
        Ok(pre && e0.IsBlind && Layers(e0) == 1 && TempCount(e0) == 1 && OwnedBuffs(e0) == 0, "PRE.fixture.e0AlreadyBlindByExistingW2Probe", Ds(e0));
        int e0R = e0.RangedAttack, e1R = e1.RangedAttack, ehR = eh.RangedAttack;
        FillRandom(ctx, 0);
        int rng0 = ctx.RandomNumbersIndex;
        int eb, ea; int code = PlayTacticFromHand(ctx, Get(pool, "GOF31"), out eb, out ea);
        Ok(code == RuleCodes.OK && eb - ea == 2, "PRE.play.ok.cost2", "code=" + code + " energy " + eb + "->" + ea);
        Ok(Exec == 1 && InitApplied == 1 && FollowClaims == 1 && FollowRuns == 1 && Ctx30Rej == 0 && TmplTrig == 1 && TmplDecided == 1 && TmplApplied == 1, "PRE.oneVehicleTemplateOnce.decisions1.applied1", Counters());
        Ok(ctx.RandomNumbersIndex - rng0 == 1, "PRE.rngDelta==1.initialSeesOnly2Eligible(N=2).templateSeesN=1 => noRoll", "delta=" + (ctx.RandomNumbersIndex - rng0));
        Ok(Layers(e0) == 1 && OwnedBuffs(e0) == 0 && TempCount(e0) == 1 && RecVal(e0) == 1 && e0.RangedAttack == 0, "PRE.e0ExcludedFromBothPools.noExtraLayer.owned0.tempStillProbeOnly", Ds(e0));
        Ok(Layers(e1) == 1 && Layers(eh) == 1 && OwnedBuffs(e1) == 1 && OwnedBuffs(eh) == 1 && TempCount(e1) == 1 && TempCount(eh) == 1 && e1.RangedAttack == 0 && eh.RangedAttack == 0 && OwnedBuffShapeOk(e1, 0) && OwnedBuffShapeOk(eh, 0),
           "PRE.e1+enemyHeroEachBlindOnce(oneByInitial.oneByTemplate).e0NotReselected", "e1=" + Ds(e1) + " hero=" + Ds(eh));
        Ok(Layers(e0) + Layers(e1) + Layers(eh) == 3 && ResidualOwnedBuffs(ctx) == 2 && TotalEnchantments(ctx) == 0, "PRE.totalLayers3 = pre1+new2.noEnchant", "layers=" + Layers(e0) + "/" + Layers(e1) + "/" + Layers(eh));
    }

    // ================================================================== 边界②：N=0 / N=1 不掷骰；池空仍逐辆调模板（0 决策）
    static void SectionZeroAndOnePoolNoRoll(List<CardDef> pool)
    {
        // (a) 敌方唯一督军已带 blind、无载具 ⇒ 初发池 N=0：不掷、不施加、仍认领整卡
        ResetMine();
        var ctx = Ready(pool, 48290);
        var h = ctx.Players[1].Warlord;
        bool pre = h != null && RuleCore.StructuredTraitBuffApplyProbeForTest(ctx, h, 975, 0, 2, 0, "B481ALLBLIND");
        Ok(pre && h.IsBlind && Layers(h) == 1, "N0.fixture.enemyHeroPreBlind", h == null ? "null" : Ds(h));
        FillRandom(ctx, 0);
        int rng0 = ctx.RandomNumbersIndex;
        int eb, ea; int code = PlayTacticFromHand(ctx, Get(pool, "GOF31"), out eb, out ea);
        Ok(code == RuleCodes.OK && eb - ea == 2, "N0.allEnemiesAlreadyBlind.play.ok.cost2", "code=" + code + " energy " + eb + "->" + ea);
        Ok(Exec == 1 && InitApplied == 0 && FollowClaims == 1 && FollowRuns == 1 && Ctx30Rej == 0 && TmplTrig == 0 && TmplDecided == 0 && TmplApplied == 0, "N0.initialPoolEmpty.noApply.ownerStillClaims.templates0", Counters());
        Ok(ctx.RandomNumbersIndex - rng0 == 0 && Layers(h) == 1 && OwnedBuffs(h) == 0 && TempCount(h) == 1, "N0.rngDelta0.noNewBlindOnHero", "delta=" + (ctx.RandomNumbersIndex - rng0) + " " + Ds(h));

        // (b) 仅 1 个非盲敌人（督军）+ 2 辆载具：初发 N=1 取唯一不掷 → 模板池 N=0 两辆都调但不掷不选、不重复施加
        ResetMine();
        var ctx2 = Ready(pool, 48291);
        var v1 = PlaceReady(ctx2, 0, 1, Get(pool, "ASH32")); var v2 = PlaceReady(ctx2, 0, 2, Get(pool, "BL72"));
        var h2 = ctx2.Players[1].Warlord;
        if (v1 == null || v2 == null || h2 == null) { Ok(false, "N1.fixture.missing"); return; }
        FillRandom(ctx2, 0);
        int rng1 = ctx2.RandomNumbersIndex;
        int eb2, ea2; int code2 = PlayTacticFromHand(ctx2, Get(pool, "GOF31"), out eb2, out ea2);
        Ok(code2 == RuleCodes.OK && eb2 - ea2 == 2, "N1.singleEnemyTwoVehicles.play.ok.cost2", "code=" + code2 + " energy " + eb2 + "->" + ea2);
        Ok(Exec == 1 && InitApplied == 1 && FollowClaims == 1 && FollowRuns == 1 && Ctx30Rej == 0 && TmplTrig == 2 && TmplDecided == 0 && TmplApplied == 0, "N1.initialTakesOnlyTarget.noRoll.templatesCalled2.poolEmpty.noDecision", Counters());
        Ok(ctx2.RandomNumbersIndex - rng1 == 0, "N1.rngDelta0.initialN1.templatesN0", "delta=" + (ctx2.RandomNumbersIndex - rng1));
        Ok(h2.IsBlind && Layers(h2) == 1 && OwnedBuffs(h2) == 1 && TempCount(h2) == 1 && RecVal(h2) == 1 && h2.RangedAttack == 0 && OwnedBuffShapeOk(h2, 0) && h2.BlindedAtStartOfTurn == false && !v1.IsBlind && !v2.IsBlind && Layers(v1) == 0 && Layers(v2) == 0 && TempCount(v1) == 0 && TempCount(v2) == 0,
           "N1.enemyHeroBlindExactlyOnce.initialLandedBeforeTemplatesSoBothSeeEmpty.vehiclesUntouched", Ds(h2) + " " + Ds(v1) + " " + Ds(v2));
        Ok(TotalEnchantments(ctx2) == 0, "N1.noEnchantments", "enc=" + TotalEnchantments(ctx2));
    }

    // ================================================================== 限时：撑过敌方回合、不提前在敌回合开始撤；施放方下个回合开始已恢复、远程可正常打；多层同清、不永久
    static void SectionExpiryAcrossTurns(List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ready(pool, 48300);
        var v1 = PlaceReady(ctx, 0, 1, Get(pool, "ASH32")); var v2 = PlaceReady(ctx, 0, 2, Get(pool, "BL72"));
        var m1 = PlaceReady(ctx, 1, 1, Foe("B481_T_M1", 10, 4)); var m2 = PlaceReady(ctx, 1, 2, Foe("B481_T_M2", 10, 3)); var eh = ctx.Players[1].Warlord;
        if (v1 == null || v2 == null || m1 == null || m2 == null || eh == null) { Ok(false, "EXPIRY.fixture.missing"); return; }
        UnitState[] foes = { m1, m2, eh };
        int[] baseR = { m1.RangedAttack, m2.RangedAttack, eh.RangedAttack }; int[] baseAtk = { m1.Attack, m2.Attack, eh.Attack }; int[] baseHp = { m1.Health, m2.Health, eh.Health }; int[] baseMax = { m1.MaxHealth, m2.MaxHealth, eh.MaxHealth }; int[] baseArm = { m1.Armor, m2.Armor, eh.Armor };
        Ok(baseR[0] == 4 && baseR[1] == 3 && baseAtk[0] == 1 && baseHp[0] == 10, "EXPIRY.fixture.rangedTargetsHaveRealRangedValues(4,3)", "r=" + baseR[0] + "/" + baseR[1] + " atk=" + baseAtk[0] + " hp=" + baseHp[0]);
        FillRandom(ctx, 0);
        int rng0 = ctx.RandomNumbersIndex;
        int eb, ea; int code = PlayTacticFromHand(ctx, Get(pool, "GOF31"), out eb, out ea);
        Ok(code == RuleCodes.OK && eb - ea == 2, "EXPIRY.play.ok.cost2", "code=" + code + " energy " + eb + "->" + ea);
        Ok(Exec == 1 && InitApplied == 1 && FollowClaims == 1 && FollowRuns == 1 && Ctx30Rej == 0 && TmplTrig == 2 && TmplDecided == 2 && TmplApplied == 2 && ctx.RandomNumbersIndex - rng0 == 3, "EXPIRY.applied2.delta3", Counters() + " delta=" + (ctx.RandomNumbersIndex - rng0));
        int[] layers0 = { Layers(m1), Layers(m2), Layers(eh) };
        int sum = layers0[0] + layers0[1] + layers0[2]; int two = 0, one = 0, zero = 0;
        for (int i = 0; i < 3; i++) { if (layers0[i] == 2) two++; else if (layers0[i] == 1) one++; else if (layers0[i] == 0) zero++; }
        Ok(sum == 3 && two == 1 && one == 1 && zero == 1, "EXPIRY.initialLayers{2,1,0}.oneEnemyHoldsTwoTempBuffs", "layers=" + layers0[0] + "/" + layers0[1] + "/" + layers0[2]);

        string phase = "cast(P0)"; bool ok = true; string bad = "";
        for (int i = 0; i < 3; i++)
        {
            var u = foes[i]; int Lk = layers0[i];
            if (Lk > 0)
            {
                if (!u.IsBlind || Layers(u) != Lk || OwnedBuffs(u) != Lk || TempCount(u) != Lk || RecVal(u) != Lk || RecCount(u) != 1 || !OwnedBuffShapeOk(u, 0) || u.BlindedAtStartOfTurn || u.RangedAttack != 0 || u.Attack != baseAtk[i] || u.Health != baseHp[i] || u.MaxHealth != baseMax[i] || u.Armor != baseArm[i]) { ok = false; bad += " [" + i + "]" + Ds(u); }
            }
            else if (u.IsBlind || Layers(u) != 0 || OwnedBuffs(u) != 0 || TempCount(u) != 0 || RecVal(u) != 0 || u.RangedAttack != baseR[i] || u.Attack != baseAtk[i] || u.Health != baseHp[i]) { ok = false; bad += " [" + i + "]" + Ds(u); }
        }
        Ok(ok, "EXPIRY.atCast.owner0.TargetOwner0.UntilMyNextTurn.notOpponent.layer1=>temp1.layer2=>temp2.rangedZeroOnlyWhenBlind", bad + " | " + Ds(m1) + " " + Ds(m2) + " " + Ds(eh));

        // 结束 P0（施放方回合末）：UntilMyNextTurn 不在回合末撤；敌方回合尚未开始，+0x56 仍为假
        RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx);
        ok = true; bad = "";
        for (int i = 0; i < 3; i++) { var u = foes[i]; if (u.IsBlind != (layers0[i] > 0) || Layers(u) != layers0[i] || OwnedBuffs(u) != layers0[i] || TempCount(u) != layers0[i] || RecVal(u) != layers0[i] || u.Attack != baseAtk[i] || u.Health != baseHp[i]) { ok = false; bad += " [" + i + "]" + Ds(u); } }
        Ok(ok && ctx.Active == 1, "EXPIRY.afterEndTurnP0.blindSurvivesEndOfCasterTurn.notUntilEndOfTurnBuff", "active=" + ctx.Active + bad + " | " + Ds(m1) + " " + Ds(m2) + " " + Ds(eh));

        // 敌方回合开始：不撤（≥ 撑过整个敌方回合）；+0x56 置位（原版 OnTurnStart）
        RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx);
        ok = true; bad = "";
        for (int i = 0; i < 3; i++)
        {
            var u = foes[i]; int Lk = layers0[i];
            if (Lk > 0)
            {
                if (!u.IsBlind || Layers(u) != Lk || OwnedBuffs(u) != Lk || TempCount(u) != Lk || RecVal(u) != Lk || !OwnedBuffShapeOk(u, 0) || u.RangedAttack != 0 || u.Attack != baseAtk[i] || u.Health != baseHp[i] || !u.BlindedAtStartOfTurn) { ok = false; bad += " [" + i + "]" + Ds(u) + " atStart=" + u.BlindedAtStartOfTurn; }
            }
            else if (u.IsBlind || Layers(u) != 0 || u.BlindedAtStartOfTurn) { ok = false; bad += " [" + i + "]" + Ds(u); }
        }
        Ok(ctx.Active == 1 && ok, "EXPIRY.duringEnemyTurnStart.notRemovedEarly.StillBlind.rangedStillZero.blindedAtStartSet", "active=" + ctx.Active + bad + " | " + Ds(m1) + " " + Ds(m2) + " " + Ds(eh));

        // 敌方回合结束：原版/本引擎的 +0x56 强制清除支先摘（若已摘则此处只记录读数，不作为「施放方回合开始」的替身）；施放方下个回合开始必须已恢复
        RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx);
        int survivedEnemyEnd = 0; string info = "";
        for (int i = 0; i < 3; i++) { if (foes[i].IsBlind) survivedEnemyEnd++; info += Ds(foes[i]) + " "; }
        Debug.Log(Tag + " INFO EXPIRY.afterEnemyEndTurnP1 " + info + "(原版 OnTurnEnd.c:130-134 +0x56 支：blindedAtStartOfTurn 者在敌方回合末先摘；若未摘则由施放者下回合开始 TempBuff 到期收口)");
        RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx);
        ok = true; bad = "";
        for (int i = 0; i < 3; i++)
        {
            var u = foes[i];
            if (u.IsBlind || Layers(u) != 0 || OwnedBuffs(u) != 0 || TempCount(u) != 0 || RecVal(u) != 0 || RecCount(u) != 0 || u.KwValue(KeywordTable.Blind) != 0 || u.RangedAttack != baseR[i] || u.Attack != baseAtk[i] || u.Health != baseHp[i] || u.MaxHealth != baseMax[i] || u.Armor != baseArm[i] || u.BlindedAtStartOfTurn) { ok = false; bad += " [" + i + "]" + Ds(u) + " atStart=" + u.BlindedAtStartOfTurn; }
        }
        Ok(ctx.Active == 0 && ok, "EXPIRY.atCasterNextTurnStart.allCleared.IsBlindFalse.kw0.temp0.record0.rangeRestored.attack/hp/max/armorUnchanged.notPermanent", "active=" + ctx.Active + " survivedEnemyEnd=" + survivedEnemyEnd + bad + " | " + Ds(m1) + " " + Ds(m2) + " " + Ds(eh));
        Ok(!v1.IsBlind && Layers(v1) == 0 && OwnedBuffs(v1) == 0 && TempCount(v1) == 0 && !v2.IsBlind && Layers(v2) == 0 && OwnedBuffs(v2) == 0 && TempCount(v2) == 0, "EXPIRY.ownVehiclesNeverBlind.noResidue", Ds(v1) + " " + Ds(v2));

        // 再走一整个回环仍保持已恢复（不复活/不永久）
        RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx); RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx); RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx); RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx);
        Ok(!m1.IsBlind && !m2.IsBlind && !eh.IsBlind && Layers(m1) == 0 && Layers(m2) == 0 && Layers(eh) == 0 && TempCount(m1) == 0 && TempCount(m2) == 0 && m1.RangedAttack == baseR[0] && m2.RangedAttack == baseR[1], "EXPIRY.laterTurns.remainCleared.rangedStillNormal", Ds(m1) + " " + Ds(m2) + " " + Ds(eh));
    }

    // ================================================================== 边界③：ctx30 —— 同一生产派发链，GOF31 不在墓地 ⇒ 410 不触发无模板副作用；移入墓地 ⇒ 发1拍事件并跑模板
    static void SectionCtx30RuntimeGate(List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ready(pool, 48320);
        var ps = ctx.Players[0];
        var v = PlaceReady(ctx, 0, 1, Get(pool, "ASH32"));
        var m = PlaceReady(ctx, 1, 1, Foe("B481_CTX_M", 10, 4)); var eh = ctx.Players[1].Warlord;
        var card = Get(pool, "GOF31");
        if (v == null || m == null || eh == null || card == null) { Ok(false, "CTX30.fixture.missing"); return; }
        int mR = m.RangedAttack, mHp = m.Health, hHp = eh.Health, vHp = v.Health;
        var inst = ctx.NewInstance(card);
        ps.Hand.Add(inst);   // 在手牌：不在墓地
        FillRandom(ctx, 0);
        int rng0 = ctx.RandomNumbersIndex; int ev0 = CountFollowUp(ctx);
        var rows = card.TriggerAbilityRowsOf(0);
        Ok(rows != null && rows.Length == 2 && rows[1].Ca == 320, "CTX30.fixture.runtimeRow320");
        int fired1 = RuleCore.DispatchCardAbilityRowsForTest(ctx, card, inst, 0, 0, -1, actingCard: null, targetCard: null, tacticPath: true, tacticSide: "");
        RuleCore.PumpActionQueues(ctx);
        Ok(fired1 == 1 && FollowClaims == 1 && Ctx30Rej == 1 && FollowRuns == 0 && TmplTrig == 0 && TmplDecided == 0 && TmplApplied == 0 && Exec == 0 && InitApplied == 0, "CTX30.notInCemetery.ownerClaimsRowBut410Rejected.noTemplate", "fired=" + fired1 + " " + Counters());
        Ok(ctx.RandomNumbersIndex - rng0 == 0 && CountFollowUp(ctx) == ev0 && !m.IsBlind && !eh.IsBlind && Layers(m) == 0 && Layers(eh) == 0 && OwnedBuffs(m) == 0 && OwnedBuffs(eh) == 0 && TempCount(m) == 0 && TempCount(eh) == 0 && RecCount(m) == 0 && RecCount(eh) == 0 && m.RangedAttack == mR && m.Health == mHp && eh.Health == hHp && v.Health == vHp && !v.IsBlind && TotalEnchantments(ctx) == 0,
           "CTX30.notInCemetery.noRng.noEvent.noBlind.noSideEffect", "delta=" + (ctx.RandomNumbersIndex - rng0) + " ev=" + ev0 + "->" + CountFollowUp(ctx) + " " + Ds(m) + " " + Ds(eh));

        // 对照：同一实例移入 GOF31 施放方墓地 ⇒ ctx30 过 → Emit 1 拍 → 模板以该己方载具跑 1 次（此直调夹具无初发盲，故模板池=2 敌，N=2 掷1取1）
        ps.Hand.Remove(inst); ps.Discard.Add(inst);
        Ok(ps.IsInCemetery(inst), "CTX30.control.instNowInCemetery");
        FillRandom(ctx, 0);
        int rng1 = ctx.RandomNumbersIndex; int ev1 = CountFollowUp(ctx);
        int fired2 = RuleCore.DispatchCardAbilityRowsForTest(ctx, card, inst, 0, 0, -1, actingCard: null, targetCard: null, tacticPath: true, tacticSide: "");
        RuleCore.PumpActionQueues(ctx);
        Ok(fired2 == 1 && FollowClaims == 2 && Ctx30Rej == 1 && FollowRuns == 1 && TmplTrig == 1 && TmplDecided == 1 && TmplApplied == 1 && Exec == 0 && InitApplied == 0, "CTX30.inCemetery.410Fires.templateTriggersOnce.applied1", "fired=" + fired2 + " " + Counters());
        Ok(ctx.RandomNumbersIndex - rng1 == 1 && CountFollowUp(ctx) - ev1 == 1, "CTX30.inCemetery.oneFollowUpEvent.templateN2oneRoll", "delta=" + (ctx.RandomNumbersIndex - rng1) + " evDelta=" + (CountFollowUp(ctx) - ev1));
        int tot = Layers(m) + Layers(eh); int own = OwnedBuffs(m) + OwnedBuffs(eh);
        Ok(tot == 1 && own == 1 && ((Layers(m) == 1 && Layers(eh) == 0) || (Layers(m) == 0 && Layers(eh) == 1)) && m.Health == mHp && eh.Health == hHp && v.Health == vHp && !v.IsBlind && Layers(v) == 0 && TempCount(v) == 0 && TotalEnchantments(ctx) == 0,
           "CTX30.inCemetery.control.oneOfTwoEnemiesBlindOnce.owner0.vehicleUntouched.noHealthChange", "m=" + Ds(m) + " hero=" + Ds(eh) + " v=" + Ds(v));
    }

    // ================================================================== 漂移回落：运行时卡面/模板本体不符 ⇒ 本 owner 不认领、零结构化副作用；旧路照常接手（存活到旧正文 + 旧 B116 表现拍）
    static void SectionDriftFallback(List<CardDef> pool)
    {
        // (a) 运行时卡面漂移：同 id/名/正文，但 cost99 ≠ truth 2 ⇒ 整卡回旧正文（desc 仍可被旧 EffectText 解析），本 owner 全 0
        ResetMine();
        var ctx = Ready(pool, 48330);
        var ps = ctx.Players[0];
        var v = PlaceReady(ctx, 0, 1, Get(pool, "ASH32"));
        var m = PlaceReady(ctx, 1, 1, Foe("B481_DRIFT_M", 10, 4)); var eh = ctx.Players[1].Warlord;
        if (v == null || m == null || eh == null) { Ok(false, "DRIFT.cost.fixture.missing"); return; }
        ps.Energy = 500; ps.MaxEnergy = 500;
        var fakeCost = new CardDef("GOF31", "Cloud of Smoke", "tactic", RealDesc, "rare", "Goff", 99, 0, 0, 0);
        FillRandom(ctx, 0);
        int rng0 = ctx.RandomNumbersIndex; int ev0 = CountFollowUp(ctx);
        int eb, ea; int code = PlayTacticFromHand(ctx, fakeCost, out eb, out ea);
        Ok(code == RuleCodes.OK && eb == 500 && ea == 401, "DRIFT.cost99.play.ok.paid99.oldPathHandled", "code=" + code + " energy " + eb + "->" + ea);
        Ok(Exec == 0 && InitApplied == 0 && FollowClaims == 0 && FollowRuns == 0 && Ctx30Rej == 0 && TmplTrig == 0 && TmplDecided == 0 && TmplApplied == 0, "DRIFT.cost99.structuredOwnerNeverClaimsOrTouchesCounters", Counters());
        Ok(ResidualOwnedBuffs(ctx) == 0 && ResidualStructuredBlindRecords(ctx) == 0 && TotalEnchantments(ctx) == 0 && TempCount(v) == 0, "DRIFT.cost99.noStructuredHalfExecution(noOwnedTempBuff/noStructuredRecord/noEnchant)", "owned=" + ResidualOwnedBuffs(ctx) + " recs=" + ResidualStructuredBlindRecords(ctx) + " enc=" + TotalEnchantments(ctx) + " " + Ds(m) + " " + Ds(eh) + " " + Ds(v));
        int legacyBlind = Layers(m) + Layers(eh);
        Debug.Log(Tag + " INFO DRIFT.cost99.oldTextPath diagnostic: legacyBlindLayers=" + legacyBlind + " followEvents=" + (CountFollowUp(ctx) - ev0) + " rngDelta=" + (ctx.RandomNumbersIndex - rng0) + " m=" + Ds(m) + " hero=" + Ds(eh));
        Ok(legacyBlind >= 1 && ctx.RandomNumbersIndex - rng0 >= 1, "DRIFT.cost99.oldTextPathStillTakesEffect(notClaimedByNewOwner)", "legacyBlindLayers=" + legacyBlind + " rngDelta=" + (ctx.RandomNumbersIndex - rng0));

        // (b) 运行期模板本体漂移：把同 token 的错模板(CardType0 unit)塞进 ctx.CardPool 遮住真模板（FindEnchantmentTemplate 先查池）⇒ TemplateReady=false ⇒ 整卡回旧路、全 0
        ResetMine();
        var badPool = new List<CardDef>(pool);
        var badDef = new CardDef(TmplId, "EnchantmentCloud of Smoke", "unit", "", "common", "Test", 1, 0, 1, 0);
        badDef.AttachCardType(0);   // 新构造 CardDef 的 CardType 默认 -1；显式钉成 CardTypeOptions.Minion=0，才是「错卡种为部队」的漂移模板
        badPool.Add(badDef);
        var ctx2 = Ready(badPool, 48331);
        var v2 = PlaceReady(ctx2, 0, 1, Get(pool, "ASH32"));
        var m2 = PlaceReady(ctx2, 1, 1, Foe("B481_DRIFT_T_M", 10, 4)); var eh2 = ctx2.Players[1].Warlord;
        var card = Get(pool, "GOF31");
        if (v2 == null || m2 == null || eh2 == null || card == null) { Ok(false, "DRIFT.template.fixture.missing"); return; }
        var badTmpl = ctx2.FindEnchantmentTemplate(TmplId);
        Ok(badTmpl != null && badTmpl.CardType == 0 && !RuleCore.StructuredFollowUp410TemplateReadyForTest(ctx2, card), "DRIFT.template.runtimeWrongCardType0.TemplateReadyFalse", badTmpl == null ? "null" : "found cardType=" + badTmpl.CardType);
        FillRandom(ctx2, 0);
        int rng1 = ctx2.RandomNumbersIndex; int ev1 = CountFollowUp(ctx2);
        int eb2, ea2; int code2 = PlayTacticFromHand(ctx2, card, out eb2, out ea2);
        Ok(code2 == RuleCodes.OK && eb2 - ea2 == 2, "DRIFT.template.play.ok.cost2.oldPathHandled", "code=" + code2 + " energy " + eb2 + "->" + ea2);
        Ok(Exec == 0 && InitApplied == 0 && FollowClaims == 0 && FollowRuns == 0 && Ctx30Rej == 0 && TmplTrig == 0 && TmplDecided == 0 && TmplApplied == 0, "DRIFT.template.structuredOwnerNeverClaimsOrTouchesCounters", Counters());
        Ok(ResidualOwnedBuffs(ctx2) == 0 && ResidualStructuredBlindRecords(ctx2) == 0 && TotalEnchantments(ctx2) == 0 && TempCount(v2) == 0, "DRIFT.template.noStructuredHalfExecution(noOwnedTempBuff/noStructuredRecord/noEnchant)", "owned=" + ResidualOwnedBuffs(ctx2) + " recs=" + ResidualStructuredBlindRecords(ctx2) + " enc=" + TotalEnchantments(ctx2) + " " + Ds(m2) + " " + Ds(eh2) + " " + Ds(v2));
        Debug.Log(Tag + " INFO DRIFT.template diagnostic: legacyBlindLayers=" + (Layers(m2) + Layers(eh2)) + " followEvents=" + (CountFollowUp(ctx2) - ev1) + " rngDelta=" + (ctx2.RandomNumbersIndex - rng1) + " m=" + Ds(m2) + " hero=" + Ds(eh2));
        Ok(CountFollowUp(ctx2) - ev1 >= 1, "DRIFT.template.oldB116FollowEventStillEmitted(notClaimedByNewOwner)", "evDelta=" + (CountFollowUp(ctx2) - ev1));
    }

    // ================================================================== 连续两次打出（同一局同回合）+ 多局（新 ctx）计数累计/状态复位不串
    static void SectionConsecutiveAndMultiGame(List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ready(pool, 48340);
        var ps = ctx.Players[0];
        var v = PlaceReady(ctx, 0, 1, Get(pool, "ASH32"));
        var m = PlaceReady(ctx, 1, 1, Foe("B481_C_M", 10, 4)); var eh = ctx.Players[1].Warlord;
        if (v == null || m == null || eh == null) { Ok(false, "CONSEC.fixture.missing"); return; }
        int mR = m.RangedAttack, hHp = eh.Health, vHp = v.Health;
        var card = Get(pool, "GOF31");
        FillRandom(ctx, 0);
        int rng0 = ctx.RandomNumbersIndex;
        int eb1, ea1; int c1 = PlayTacticFromHand(ctx, card, out eb1, out ea1);
        Ok(c1 == RuleCodes.OK && eb1 == 20 && ea1 == 18, "CONSEC.firstPlay.ok.cost2", "code=" + c1 + " energy " + eb1 + "->" + ea1);
        Ok(Exec == 1 && InitApplied == 1 && FollowClaims == 1 && FollowRuns == 1 && Ctx30Rej == 0 && TmplTrig == 1 && TmplDecided == 1 && TmplApplied == 1, "CONSEC.firstPlay.counters", Counters());
        Ok(ctx.RandomNumbersIndex - rng0 == 1 && Layers(m) == 1 && Layers(eh) == 1 && OwnedBuffs(m) == 1 && OwnedBuffs(eh) == 1 && TempCount(m) == 1 && TempCount(eh) == 1 && RecVal(m) == 1 && RecVal(eh) == 1 && m.RangedAttack == 0 && eh.RangedAttack == 0 && OwnedBuffShapeOk(m, 0) && OwnedBuffShapeOk(eh, 0),
           "CONSEC.firstPlay.bothEnemiesLayer1(m+RangedHero).delta1", "m=" + Ds(m) + " hero=" + Ds(eh));

        // 同一局紧接着第二张 GOF31：两敌已带 blind ⇒ 初发池 N=0 不掷；模板仍对每辆载具各调1次但池 N=0 不掷不选；不产生第二层
        FillRandom(ctx, 0);
        int rng1 = ctx.RandomNumbersIndex;
        int eb2, ea2; int c2 = PlayTacticFromHand(ctx, card, out eb2, out ea2);
        Ok(c2 == RuleCodes.OK && eb2 == 18 && ea2 == 16, "CONSEC.secondPlay.sameCtx.ok.cost2", "code=" + c2 + " energy " + eb2 + "->" + ea2);
        Ok(Exec == 2 && InitApplied == 1 && FollowClaims == 2 && FollowRuns == 2 && Ctx30Rej == 0 && TmplTrig == 2 && TmplDecided == 1 && TmplApplied == 1, "CONSEC.secondPlay.countersAccumulate.ownerClaimsAgain.noNewBlind", Counters());
        Ok(ctx.RandomNumbersIndex - rng1 == 0, "CONSEC.secondPlay.rngDelta0.allEnemiesAlreadyBlind", "delta=" + (ctx.RandomNumbersIndex - rng1));
        Ok(Layers(m) == 1 && Layers(eh) == 1 && OwnedBuffs(m) == 1 && OwnedBuffs(eh) == 1 && TempCount(m) == 1 && TempCount(eh) == 1 && RecVal(m) == 1 && RecVal(eh) == 1 && m.RangedAttack == 0 && eh.RangedAttack == 0 && eh.Health == hHp && v.Health == vHp && !v.IsBlind && Layers(v) == 0 && TempCount(v) == 0 && ps.Discard.Count == 2 && HandCountOf(ps, "GOF31") == 0 && ps.Discard[0] != null && ps.Discard[1] != null && ps.Discard[0].Card != null && ps.Discard[1].Card != null && ps.Discard[0].Card.Id == "GOF31" && ps.Discard[1].Card.Id == "GOF31",
           "CONSEC.secondPlay.noExtraLayer.noDuplicateTemp.noResetOfExistingBlind.twoDiscarded", "m=" + Ds(m) + " hero=" + Ds(eh) + " discard=" + ps.Discard.Count + " hand=" + ps.Hand.Count + " handGof=" + HandCountOf(ps, "GOF31"));

        // 多局：全新 ctx 同夹具，计数从上一局累计（不复位）；新局单位干净 ⇒ 再次 layer1；随后 Reset 清零
        var ctx2 = Ready(pool, 48341);
        var v2 = PlaceReady(ctx2, 0, 1, Get(pool, "ASH32"));
        var m2 = PlaceReady(ctx2, 1, 1, Foe("B481_C2_M", 10, 4)); var eh2 = ctx2.Players[1].Warlord;
        if (v2 == null || m2 == null || eh2 == null) { Ok(false, "MULTI.fixture.missing"); return; }
        FillRandom(ctx2, 0);
        int rng2 = ctx2.RandomNumbersIndex;
        int eb3, ea3; int c3 = PlayTacticFromHand(ctx2, card, out eb3, out ea3);
        Ok(c3 == RuleCodes.OK && eb3 - ea3 == 2, "MULTI.newGame.play.ok.cost2", "code=" + c3 + " energy " + eb3 + "->" + ea3);
        Ok(Exec == 3 && InitApplied == 2 && FollowClaims == 3 && FollowRuns == 3 && Ctx30Rej == 0 && TmplTrig == 3 && TmplDecided == 2 && TmplApplied == 2, "MULTI.newGame.countersCumulativeAcrossContexts", Counters());
        Ok(ctx2.RandomNumbersIndex - rng2 == 1 && Layers(m2) == 1 && Layers(eh2) == 1 && OwnedBuffs(m2) == 1 && OwnedBuffs(eh2) == 1 && TempCount(m2) == 1 && TempCount(eh2) == 1 && m2.RangedAttack == 0 && eh2.RangedAttack == 0 && !v2.IsBlind && TempCount(v2) == 0 && m2.IsBlind && eh2.IsBlind,
           "MULTI.newGame.stateFresh(previousGameLayer2NotCarried).bothLayer1", "m2=" + Ds(m2) + " hero2=" + Ds(eh2));
        ResetMine();
        Ok(Exec == 0 && InitApplied == 0 && FollowClaims == 0 && FollowRuns == 0 && Ctx30Rej == 0 && TmplTrig == 0 && TmplDecided == 0 && TmplApplied == 0, "MULTI.resetClearsAllOwnerCounters", Counters());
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
            Try(delegate { SectionZeroVehicles(pool); }, "ZERO");
            Try(delegate { SectionOneVehicleWithDecoys(pool); }, "ONE");
            int[] doubleIdx = { -1, -1, -1 }; int[] singleIdx = { -1, -1, -1 };
            Try(delegate { SectionDistributionAndIndependentRolls(pool, doubleIdx, singleIdx); }, "DIST");
            Try(delegate { SectionTwoVehiclesDuplicateAcrossHeroAndMinion(pool); }, "DUP");
            Try(delegate { SectionThreeVehicles(pool); }, "THREE");
            Try(delegate { SectionAlreadyBlindExcluded(pool); }, "PRE");
            Try(delegate { SectionZeroAndOnePoolNoRoll(pool); }, "N0N1");
            Try(delegate { SectionExpiryAcrossTurns(pool); }, "EXPIRY");
            Try(delegate { SectionCtx30RuntimeGate(pool); }, "CTX30");
            Try(delegate { SectionDriftFallback(pool); }, "DRIFT");
            Try(delegate { SectionConsecutiveAndMultiGame(pool); }, "CONSEC_MULTI");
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
