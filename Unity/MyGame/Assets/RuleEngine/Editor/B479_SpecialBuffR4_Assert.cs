// B479_SpecialBuffR4_Assert.cs — 会话479 · T7 · W5 trigger90 OtherUnitDeath（DA55 Wages of Retribution）行为级断言
//
// 被测产品（只读；不改 truth / 卡表 / 台账 / 旧断言）：
//   · Core/StructuredAbility_SpecialBuff.cs — 白名单追加 DA55（现行 6 行：AM51/BL75/TAU42/GOF71/UM44/DA55）。
//   · Core/EnchantmentExecutor_B478R4.cs（新）— 通用非环境附魔模板 trigger90 派发口 + Die 专用 ability 闸；Core/EnchantmentExecutor_B478.cs 只加 Die 分支与 trigger90 闸选择。
//   · Core/RuleCore.cs — CleanupDeaths 的 `if (u.IsRemnant)`（残骸被摧毁）支同一物理行追加调用本通用口（零行数变化；旧文本监听器/Backlash/Unstable 仍不跑）。
//   · Editor/B477_SpecialBuff_Assert.cs — 仅守卫名单同步（Released/StillLegacy/partition/DA55 外层 until 期望 false）；原 5 行断言保留。
//   · Editor/B479_SpecialBuffR3_Assert.cs — 仅白名单计数同步（5→6，T6 那行守卫计数）。
//
// 原版/truth 判据（本波实读；只读参考，未运行原版/Unity/Player）：
//   · 外层 DA55：cost3 · tactic spellType0 · abilities[0] trigger0 · logic ca30 buffOthers · targetCriteria{ta120 friendlyHero}
//     · buff{buffType12 enchantment pathId 5500860342435260374 effectText "EffectWagesRetribution"} · until* 五位全 0 ⇒ 永久外层附魔。
//     engine DA55.enchantment = {buffEffect,ab0,lg0,buffType12,trigger0,ta120,token 41642ef512a2dbf42889c51fff3a8aaa}。
//   · 模板 41642ef5…：truth abilities[0] trigger90 · targetCriteria{ta10, enemyUnits1, includeMinions1, includeRemnants1}（其余 0）
//     · logic[0] ca60 pa10 ta20 fm0 · manaBuff{amount1, friendlyPlayer1, enemyPlayer0, questPoints1, create/refill/spirit/faith/psychic/plasma/untilEndOfTurn 全 0}。
//   · RawCardScript.OnMinionDeath（out_il2csharp RawCardScript.cs:1406-1429）：thisCard != deadCard → OnTrigger(OtherUnitDeath 90, actingCard, deadCard)；thisCard == deadCard → 80/81。
//   · BroadcastDeadUnit（decomp_full BattleManagerSupport__BroadcastDeadUnit.c；out_il2csharp BattleManagerSupport.cs:282-318）：棋盘跳遍历 unitsInPlay，只对 IsInPlay 且 != battleAction.actingCard 的卡 ResolveDeadCard ⇒ 观察者 = 双方在场卡，排除死者本人与来源卡（凶手）。
//     CardAbility.CanTriggerAbility（decomp_full 同名 .c:130-141）：ability 级 targetCriteria 对 targetCard=死者求值，enemyUnits 相对观察者 thisCard.isPlayer（= 载体属主）。
//     ⇒ 载体的「敌人」死亡才给；友军/自己/督军不算（truth includeMinions1 includeRemnants1 includeHero缺省0）；凶手恰为带附魔的载体本人时，原版棋盘跳不叫醒它（照抄原版形状）。
//   · 残骸：原版 CardScript.CheckIfDead（out_il2csharp CardScript.cs:8691-8910）对 Remnant/Waystone 部队翻面那一次触发 TriggerUnitBacklashActions；对已是 remnant 被摧毁也置 waitingToDie 并同样触发
//     ⇒ 两次都进 _ResolveBacklash → BroadcastDeadUnit（90）。truth includeRemnants:1 ⇒ 两次都是敌人的合格死亡。本断言用真池卡 ASH77 Death Spinner Warp Spider（Waystone）验完整两死。
//   · 资源：RunManaBuffRowOfEnchantment（B115 ca60）→ ProcessManaBuffForSide：questPoints 优先路径 → DoFactionResource(...,"quest")：载体属主 QuestPoints +1；不改能量/上限/对方/信仰/灵魂石；满阈值由既有 QuestPointThreshold 扣减并 QuestMilestone+1（本断言每个上下文都控制在阈值 3 以下，避免把里程碑口径混入）。
//
// 真实入口（全部生产口，不直调 B478R4/B466/B115 执行器）：
//   RuleCore.PlayCard(DA55 战术) → BroadcastWhen(Play) → … → W5 单挂外层模板到己方督军；
//   RuleCore.DeployFree(真池部队) → 棋盘；RuleCore.HurtForTest / HurtWithSourceForTest(真伤害) → CleanupDeaths → BroadcastWhen(Die) → BroadcastWhenCore → B478.RunGenericB478OnPlayOrDeploy(Die)
//   → B478R4 RunGenericB478R4OtherUnitDeath → B478RunGenericForCarrier → B478R4OtherUnitDeathAbilityGate → RunEnvB466RunAbility → RunEnchantmentLogicRows(ca60) → RunManaBuffRowOfEnchantment → DoFactionResource。
//
// 入口：Unity -batchmode -quit -projectPath <工作树>/Unity/MyGame -executeMethod B479_SpecialBuffR4_Assert.Run -logFile <日志>
//   TAG `[B479SBR4]`。不注册进 RuleEngineTest.Run（主对话另行调度）；不替代 B477/B478/B479_R3/TAU42/全量 RuleEngineTest 回归。
// 本代理只跑 Roslyn 类型检查，**未运行 Unity/Editor/Player/游戏/原版客户端**；pass 数为静态推算，以主对话实跑为准。
using System;
using System.Collections.Generic;
using RuleEngine;
using UnityEngine;

public static class B479_SpecialBuffR4_Assert
{
    const string Tag = "[B479SBR4]";
    const string Da55Token = "41642ef512a2dbf42889c51fff3a8aaa";
    const string Sau53Token = "eab54e4c131034e4dacf8ce72807ed07";   // 未放回的 trigger90 非环境模板（Undying Legions）——只作白名单闸反例

    // 真池白板/干净单位（cards_engine.json 实读）
    const string VictimA = "UM6";      // Primaris Intercessor · Ultramarines · unit cost2 atk2 hp3 armour0 · keyword5 Infantry · 无触发正文
    const string VictimB = "BL2";      // Black Legionary · BlackLegion · unit cost2 atk3 hp2 armour0 · keyword5 Infantry
    const string WaystoneUnit = "ASH77"; // Death Spinner Warp Spider · SaimHann · unit · Keyword Waystone（只用于真实翻面→残骸→被摧毁两死）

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
    static int SbExec { get { return RuleCore.StructuredSpecialBuffExecutionsForTest; } }
    static int GenRows { get { return RuleCore.GenericTemplateRowsExecutedForTest; } }
    static void ResetMine()
    {
        RuleCore.ResetStructuredSpecialBuffForTest();
        RuleCore.ResetGenericTemplateDispatchForTest();
    }

    static CardDef Pad(int p, int i)
    {
        return new CardDef("B479R4_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0);
    }
    /// <summary>合成督军（与 B479_SpecialBuffR3_Assert.NewCtx 同形）+ 真卡池；双方牌库各 6 张白板垫牌；Active=0。P0 用 DarkAngels 与 DA55 同阵营。</summary>
    static BattleContext NewCtx(List<CardDef> pool, int seed)
    {
        var d0 = new List<CardDef> { new CardDef("B479R4_HERO0", "Hero0", "hero", "", null, "DarkAngels", 0, 3, 30, 0, null, subtype: "Warlord") };
        var d1 = new List<CardDef> { new CardDef("B479R4_HERO1", "Hero1", "hero", "", null, "Ultramarines", 0, 3, 30, 0, null, subtype: "Warlord") };
        var ctx = RuleCore.NewBattle(d0, d1, seed: seed, shuffle: false, cardPool: pool);
        RuleCore.PumpActionQueues(ctx);
        for (int p = 0; p < 2; p++)
        {
            ctx.Players[p].Hand.Clear(); ctx.Players[p].Deck.Clear(); ctx.Players[p].Discard.Clear();
            ctx.Players[p].Energy = 10; ctx.Players[p].MaxEnergy = 10;
            for (int i = 0; i < 6; i++) ctx.Players[p].Deck.Add(ctx.NewInstance(Pad(p, i)));
        }
        ctx.Active = 0;
        return ctx;
    }
    static BattleContext Ready(List<CardDef> pool, int seed, int energy)
    {
        var ctx = NewCtx(pool, seed);
        RuleCore.BeginTurn(ctx);
        for (int p = 0; p < 2; p++)
        {
            var ps = ctx.Players[p];
            ps.Energy = energy; ps.MaxEnergy = energy;
            ps.QuestPoints = 0; ps.QuestMilestone = 0; ps.Faith = 0; ps.SpiritStones = 0;
        }
        return ctx;
    }
    static void Refill(BattleContext ctx, int energy)
    {
        for (int p = 0; p < 2; p++) { ctx.Players[p].Energy = energy; ctx.Players[p].MaxEnergy = energy; }
    }
    static int FirstFreeSlot(BattleContext ctx, int side)
    {
        var b = ctx.Players[side].Board;
        for (int s = 0; s < b.Length; s++) { if (s == 4) continue; if (b[s] == null) return s; }
        return -1;
    }
    static UnitState FindOnBoardByInstance(BattleContext ctx, int side, CardInstance inst)
    {
        var b = ctx.Players[side].Board;
        for (int s = 0; s < b.Length; s++) if (b[s] != null && ReferenceEquals(b[s].Instance, inst)) return b[s];
        return null;
    }
    /// <summary>真打出一张手牌战术（RuleCore.PlayCard 5 参 → PlayTactic；与 B477/B479_R3 同入口）。</summary>
    static int PlayTacticCard(BattleContext ctx, int side, CardDef card, out CardInstance inst, out int energyBefore, out int energyAfter)
    {
        inst = null; energyBefore = -1; energyAfter = -1;
        if (ctx == null || card == null) return RuleCodes.ErrBadHand;
        var ps = ctx.Players[side];
        inst = ctx.NewInstance(card);
        ps.Hand.Add(inst);
        int idx = ps.Hand.Count - 1;
        energyBefore = ps.Energy;
        int code = RuleCore.PlayCard(ctx, side, idx, -1, null);
        RuleCore.PumpActionQueues(ctx);
        energyAfter = ps.Energy;
        return code;
    }
    /// <summary>通过生产口 DeployFree 把一个真池单位放到指定侧棋盘（不是直写 Board）；返回落点 UnitState。</summary>
    static UnitState DeployReal(List<CardDef> pool, BattleContext ctx, int side, string id, out bool placed, out int slot)
    {
        placed = false; slot = -1;
        var card = Get(pool, id);
        if (card == null || ctx == null) return null;
        var inst = ctx.NewInstance(card);
        placed = RuleCore.DeployFree(ctx, side, inst, out slot);
        RuleCore.PumpActionQueues(ctx);
        if (!placed || slot < 0 || slot >= ctx.Players[side].Board.Length) return null;
        var u = FindOnBoardByInstance(ctx, side, inst);
        if (u == null) { placed = false; return null; }
        return u;
    }
    static bool OnBoard(BattleContext ctx, int side, UnitState u)
    {
        if (ctx == null || u == null) return false;
        var b = ctx.Players[side].Board;
        for (int s = 0; s < b.Length; s++) if (ReferenceEquals(b[s], u)) return true;
        return false;
    }

    static int EnchCount(UnitState u, string token)
    {
        var inst = u != null ? u.Instance : null;
        if (inst == null || inst.ActiveEnchantments == null) return 0;
        int n = 0;
        for (int i = 0; i < inst.ActiveEnchantments.Count; i++)
        {
            var e = inst.ActiveEnchantments[i];
            if (e != null && e.Card != null && e.Card.Id == token) n++;
        }
        return n;
    }
    static int EffCount(UnitState u, string token, int buffType)
    {
        var inst = u != null ? u.Instance : null;
        if (inst == null || inst.ActiveEffects == null) return 0;
        int n = 0;
        for (int i = 0; i < inst.ActiveEffects.Count; i++)
        {
            var e = inst.ActiveEffects[i];
            if (e != null && e.EnchantmentCard != null && e.EnchantmentCard.Id == token && e.BuffType == buffType) n++;
        }
        return n;
    }
    static bool UntilFlag(UnitState u, string token, int buffType)
    {
        var inst = u != null ? u.Instance : null;
        if (inst == null || inst.ActiveEffects == null) return false;
        for (int i = 0; i < inst.ActiveEffects.Count; i++)
        {
            var e = inst.ActiveEffects[i];
            if (e != null && e.EnchantmentCard != null && e.EnchantmentCard.Id == token && e.BuffType == buffType) return e.UntilEndOfTurn;
        }
        return false;
    }
    static int PersistentCount(BattleContext ctx, int owner, string triggerOrNull)
    {
        int n = 0;
        if (ctx == null || ctx.PersistentEffects == null) return 0;
        foreach (var pe in ctx.PersistentEffects)
        {
            if (pe == null || pe.Owner != owner) continue;
            if (triggerOrNull != null && pe.Trigger != triggerOrNull) continue;
            n++;
        }
        return n;
    }
    /// <summary>把模板手动挂到某侧督军实例（Enchantments.Attach 是唯一挂载口；只作反例造态：未放回模板 / 另一侧载体）。</summary>
    static bool AttachTemplate(BattleContext ctx, int side, string token, out string why)
    {
        why = "";
        var hero = ctx.Players[side].Warlord; var tmpl = ctx.FindEnchantmentTemplate(token);
        if (hero == null || hero.Instance == null) { why = "no hero"; return false; }
        if (tmpl == null) { why = "template not found: " + token; return false; }
        var eff = Enchantments.Attach(ctx, hero.Instance, tmpl, buffType: Enchantments.BuffTypeEnchantment, source: "B479R4", acting: null, trait: "");
        if (eff == null) { why = "Attach returned null"; return false; }
        return true;
    }
    static int Quest(BattleContext ctx, int side) { return ctx != null && ctx.Players[side] != null ? ctx.Players[side].QuestPoints : -999; }
    static int Milestone(BattleContext ctx, int side) { return ctx != null && ctx.Players[side] != null ? ctx.Players[side].QuestMilestone : -999; }
    static string Cnt() { return "w5sb=" + SbExec + " b478r4rows=" + GenRows; }
    static string Qs(BattleContext ctx)
    {
        return "quest P0=" + Quest(ctx, 0) + "/m" + Milestone(ctx, 0) + " P1=" + Quest(ctx, 1) + "/m" + Milestone(ctx, 1);
    }
    static string EnchInfo(UnitState hero0, UnitState hero1)
    {
        return "enc0=" + EnchCount(hero0, Da55Token) + " eff12_0=" + EffCount(hero0, Da55Token, 12) + " until0=" + UntilFlag(hero0, Da55Token, 12)
             + " enc1=" + EnchCount(hero1, Da55Token) + " eff12_1=" + EffCount(hero1, Da55Token, 12);
    }

    // ================================================================== DATA：真卡/真值/白名单/模板装载
    static void SectionData(List<CardDef> pool)
    {
        Ok(pool != null && pool.Count >= 1142, "DATA.pool.loaded", "pool=" + (pool == null ? -1 : pool.Count));
        Ok(CardAbilitiesTruth.IsLoaded && CardAbilitiesTruth.Count >= 1351, "DATA.truth.loaded", "count=" + CardAbilitiesTruth.Count);
        var da = Get(pool, "DA55");
        Ok(da != null && da.Name == "Wages of Retribution" && da.Cost == 3 && da.SpellType == 0, "DATA.realPool.DA55.WagesOfRetribution.cost3.spellType0",
           da == null ? "missing" : "name=" + da.Name + " cost=" + da.Cost + " spellType=" + da.SpellType);
        var victimA = Get(pool, VictimA); var victimB = Get(pool, VictimB); var way = Get(pool, WaystoneUnit);
        Ok(victimA != null && victimA.Name == "Primaris Intercessor" && victimA.Cost == 2 && victimA.IsUnit && victimA.KeywordId == 5, "DATA.realPool.UM6.victimA.infantry",
           victimA == null ? "missing" : "name=" + victimA.Name + " cost=" + victimA.Cost + " keywordId=" + victimA.KeywordId);
        Ok(victimB != null && victimB.Name == "Black Legionary" && victimB.Cost == 2 && victimB.IsUnit && victimB.KeywordId == 5, "DATA.realPool.BL2.victimB.infantry",
           victimB == null ? "missing" : "name=" + victimB.Name + " cost=" + victimB.Cost + " keywordId=" + victimB.KeywordId);
        Ok(way != null && way.Name == "Death Spinner Warp Spider" && way.IsUnit && way.Has(KeywordTable.Waystone), "DATA.realPool.ASH77.waystoneUnit",
           way == null ? "missing" : "name=" + way.Name + " waystone=" + way.Has(KeywordTable.Waystone) + " remnant=" + way.Has(KeywordTable.Remnant));
        Ok(RuleCore.StructuredSpecialBuffCountForTest == 6, "DATA.whitelist.size6", "count=" + RuleCore.StructuredSpecialBuffCountForTest);
        string td = RuleCore.StructuredSpecialBuffTemplateIdForTest("DA55");
        Ok(td == Da55Token, "DATA.whitelist.DA55.templateId", "DA55=" + (td ?? "null"));
        bool od = da != null && RuleCore.StructuredSpecialBuffOwnsTacticForTest(da);
        bool ad = da != null && RuleCore.StructuredSpecialBuffTacticIsAutoAllForTest(da, null);
        bool bd = da != null && RuleCore.StructuredSpecialBuffOwnsTacticBodyForTest(da, null);
        Ok(da != null && od && ad && bd, "DATA.whitelist.DA55.w5Owned.autoAll.body", "owned=" + od + " autoAll=" + ad + " body=" + bd);

        var probe = NewCtx(pool, 47980);
        var tmpl = probe.FindEnchantmentTemplate(Da55Token);
        bool enabled = RuleCore.StructuredSpecialBuffTemplateDispatchEnabledForTest(tmpl);
        Ok(tmpl != null && enabled && tmpl.SpellType == 0 && tmpl.CardType == 20, "DATA.template.DA55Token.spellType0.cardType20.dispatchEnabled",
           "tmpl=" + (tmpl != null) + " enabled=" + enabled + " spell=" + (tmpl != null ? tmpl.SpellType : -99) + " cardType=" + (tmpl != null ? tmpl.CardType : -99));
        var rows = tmpl != null ? tmpl.TriggerAbilityRowsOf(90) : null;
        bool rowOk = rows != null && rows.Length == 1 && rows[0] != null && rows[0].Ab == 0 && rows[0].Lg == 0 && rows[0].Trigger == 90
                     && rows[0].Ca == 60 && rows[0].Ta == 20 && rows[0].Pa == 10 && rows[0].Fm == 0;
        Ok(rowOk, "DATA.runtimeTemplateRow.trigger90.ab0.lg0.ca60.ta20.pa10.fm0",
           rows == null ? "rows=null" : ("len=" + rows.Length + (rows.Length > 0 && rows[0] != null ? (" ab=" + rows[0].Ab + " lg=" + rows[0].Lg + " trig=" + rows[0].Trigger + " ca=" + rows[0].Ca + " ta=" + rows[0].Ta + " pa=" + rows[0].Pa + " fm=" + rows[0].Fm) : "")));
        var mb = tmpl != null ? tmpl.AbilityManaBuffAt(0, 0) : null;
        bool mbOk = mb != null && mb.ManaAmount == 1 && mb.FriendlyPlayer == 1 && mb.EnemyPlayer == 0 && mb.QuestPoints == 1
                    && mb.CreateMana == 0 && mb.RefillMana == 0 && mb.UntilEndOfTurn == 0 && mb.PsychicMana == 0 && mb.PlasmaMana == 0
                    && mb.SpiritStoneMana == 0 && mb.FaithMana == 0;
        Ok(mbOk, "DATA.runtimeTemplateManaBuff.amount1.friendly1.enemy0.quest1.onlyQuest",
           mb == null ? "mb=null" : ("amount=" + mb.ManaAmount + " friendly=" + mb.FriendlyPlayer + " enemy=" + mb.EnemyPlayer + " quest=" + mb.QuestPoints + " create=" + mb.CreateMana + " refill=" + mb.RefillMana + " spirit=" + mb.SpiritStoneMana + " faith=" + mb.FaithMana + " until=" + mb.UntilEndOfTurn));
        var tc = CardAbilitiesTruth.Find(Da55Token);
        var ta = tc != null && tc.abilities != null && tc.abilities.Length == 1 ? tc.abilities[0] : null;
        bool truthOk = ta != null && ta.trigger == 90 && ta.targetCriteria != null && ta.targetCriteria.targetsAffected == 10
                       && ta.targetCriteria.enemyUnits == 1 && ta.targetCriteria.friendlyUnits == 0 && ta.targetCriteria.includeMinions == 1
                       && ta.targetCriteria.includeRemnants == 1 && ta.targetCriteria.includeHero == 0 && ta.actingCardCriteria != null && TruthEmpty(ta.actingCardCriteria);
        Ok(truthOk, "DATA.truthTemplate.ability.trigger90.targetCriteria.enemyMinionsAndRemnantsOnly.noActingCriteria",
           ta == null ? "truth ability missing" : ("trigger=" + ta.trigger + " ta=" + ta.targetCriteria.targetsAffected + " friendly=" + ta.targetCriteria.friendlyUnits + " enemy=" + ta.targetCriteria.enemyUnits + " minions=" + ta.targetCriteria.includeMinions + " remnants=" + ta.targetCriteria.includeRemnants + " hero=" + ta.targetCriteria.includeHero));
        var raw = EnvB466TruthRaw.Find(Da55Token);
        Ok(raw != null && raw.abilities != null && raw.abilities.Length == 1 && raw.abilities[0] != null && raw.abilities[0].trigger == 90, "DATA.rawTruthForBoardGate.DA55Token.trigger90Present",
           "raw=" + (raw != null) + " ab=" + (raw != null && raw.abilities != null ? raw.abilities.Length : -1));
        Ok(!RuleCore.StructuredSpecialBuffTemplateDispatchEnabledForTest(null) && !RuleCore.StructuredSpecialBuffTemplateDispatchEnabledForTest(da), "DATA.dispatchEnabled.rejects.null.and.poolCard", "");
    }
    /// <summary>actingCardCriteria 语义为空（全 0；用于 DATA 判 truth 形状，与 B115 TruthCriteriaAbsent 同口径）。</summary>
    static bool TruthEmpty(CardAbilitiesTruth.CriteriaDto c)
    {
        if (c == null) return true;
        if ((c.filterSpecificCards != null && c.filterSpecificCards.Length > 0) || (c.excludeEnchantments != null && c.excludeEnchantments.Length > 0)) return false;
        return c.targetsAffected == 0 && c.friendlyUnits == 0 && c.enemyUnits == 0 && c.includeHero == 0 && c.includeMinions == 0 && c.includeSpells == 0
            && c.includeWhispers == 0 && c.includeWeapons == 0 && c.includeRemnants == 0 && c.includeHeroParts == 0 && c.includeSelf == 0
            && c.excludeNotSelf == 0 && c.excludeSimilarCards == 0 && c.excludeTargetted == 0 && c.excludeFriendlyHero == 0 && c.excludeEnemyHero == 0
            && c.chosenArmy == 0 && c.armyFilter == 0 && c.keywordFilter == 0 && c.excludeRace == 0 && c.traitsFilter == 0 && c.conditionsFilter == 0
            && c.excludeTrait == 0 && c.excludeCondition == 0 && c.maxTargets == 0 && c.targetSelectMethod == 0 && c.spellType == 0 && c.selectFromChooseResolution == 0;
    }

    // ================================================================== POS：真 PlayCard DA55 → 真敌人死亡 → 任务点 +1（同回合多次）
    static void SectionPositiveSameTurn(List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ready(pool, 47981, 40);
        var ps0 = ctx.Players[0]; var ps1 = ctx.Players[1];
        var da = Get(pool, "DA55");
        if (da == null) { Ok(false, "POS.fixture.DA55", "missing DA55"); return; }
        var hero0 = ps0.Warlord; var hero1 = ps1.Warlord;
        int e0Before = ps0.Energy, e0MaxBefore = ps0.MaxEnergy, e1Before = ps1.Energy, e1MaxBefore = ps1.MaxEnergy;

        CardInstance inst; int eb, ea;
        int code = PlayTacticCard(ctx, 0, da, out inst, out eb, out ea);
        bool paid = code == RuleCodes.OK && ea == eb - da.Cost && inst != null && !ps0.Hand.Contains(inst);
        Ok(paid && SbExec == 1 && GenRows == 0, "POS.realPlayDA55.w5OwnsOnce.cost3Paid.noImmediateRows",
           "code=" + code + " energy=" + eb + "->" + ea + " cost=" + da.Cost + " paid=" + paid + " " + Cnt());
        bool attached = EnchCount(hero0, Da55Token) == 1 && EffCount(hero0, Da55Token, 12) == 1 && !UntilFlag(hero0, Da55Token, 12) && EnchCount(hero1, Da55Token) == 0;
        Ok(attached, "POS.realPlayDA55.outerEnchantOnOwnWarlord.permanentUntilFlagFalse",
           EnchInfo(hero0, hero1) + " used=" + ctx.EnchantmentsUsed);
        Ok(ps0.QuestPoints == 0 && ps0.QuestMilestone == 0 && ps1.QuestPoints == 0 && ps1.QuestMilestone == 0, "POS.realPlayDA55.noImmediateQuestChange", Qs(ctx));
        int pe0 = PersistentCount(ctx, 0, null), pe1 = PersistentCount(ctx, 1, null);
        Ok(pe0 == 0 && pe1 == 0, "POS.realPlayDA55.singleOwner.noLegacyPersistent", "persistent[owner0]=" + pe0 + " persistent[owner1]=" + pe1 + " " + Cnt());

        // 敌方真池部队 A 上场（真 DeployFree；不扣任务点/不触发 90）。
        bool placedA; int slotA;
        var victimA = DeployReal(pool, ctx, 1, VictimA, out placedA, out slotA);
        int q0AfterDeploy = ps0.QuestPoints, q1AfterDeploy = ps1.QuestPoints;
        Ok(placedA && victimA != null && victimA.Card != null && victimA.Card.Id == VictimA && OnBoard(ctx, 1, victimA) && q0AfterDeploy == 0 && q1AfterDeploy == 0 && GenRows == 0,
           "POS.enemyVictimDeployed.noQuestYet.noRows",
           "placed=" + placedA + " slot=" + slotA + " victim=" + (victimA != null ? victimA.Name : "null") + " " + Qs(ctx) + " " + Cnt());

        int e0AfterPlay = ps0.Energy;
        RuleCore.HurtForTest(ctx, victimA, 99, "B479R4.POS.A"); RuleCore.PumpActionQueues(ctx);
        bool deadA = victimA != null && victimA.Health <= 0 && !OnBoard(ctx, 1, victimA);
        bool qAfterA = ps0.QuestPoints == q0AfterDeploy + 1 && ps0.QuestMilestone == 0 && ps1.QuestPoints == q1AfterDeploy && ps1.QuestMilestone == 0;
        bool noEnergy = ps0.Energy == e0AfterPlay && ps0.MaxEnergy == e0MaxBefore && ps1.Energy == e1Before && ps1.MaxEnergy == e1MaxBefore;
        bool noOtherRes = ps0.Faith == 0 && ps1.Faith == 0 && ps0.SpiritStones == 0 && ps1.SpiritStones == 0;
        Ok(deadA && qAfterA && noEnergy && noOtherRes && GenRows == 1 && EnchCount(hero0, Da55Token) == 1,
           "POS.enemyTroopDies.ownerGainsExactly1QuestPoint.noEnergyFaithSpiritChange.oneRow",
           "dead=" + deadA + " " + Qs(ctx) + " energy P0 " + e0AfterPlay + "->" + ps0.Energy + " max " + ps0.MaxEnergy + " P1 " + ps1.Energy + "/" + ps1.MaxEnergy + " faith=" + ps0.Faith + "/" + ps1.Faith + " spirit=" + ps0.SpiritStones + "/" + ps1.SpiritStones + " " + Cnt());

        // 同一回合第二个敌人（另一张真池卡）死亡 → 再 +1（每次死亡各结算一次，不是一次性）。
        bool placedB; int slotB;
        var victimB = DeployReal(pool, ctx, 1, VictimB, out placedB, out slotB);
        RuleCore.HurtForTest(ctx, victimB, 99, "B479R4.POS.B"); RuleCore.PumpActionQueues(ctx);
        bool deadB = victimB != null && victimB.Health <= 0 && !OnBoard(ctx, 1, victimB);
        Ok(placedB && deadB && ps0.QuestPoints == q0AfterDeploy + 2 && ps0.QuestMilestone == 0 && ps1.QuestPoints == 0 && ps1.QuestMilestone == 0
           && ps0.Energy == e0AfterPlay && ps0.MaxEnergy == e0MaxBefore && ps1.Energy == e1Before && ps1.MaxEnergy == e1MaxBefore
           && GenRows == 2 && EnchCount(hero0, Da55Token) == 1 && PersistentCount(ctx, 0, null) == 0,
           "POS.secondEnemyDiesSameTurn.ownerGainsAnotherQuestPoint.total2.repeatable.notConsumed",
           "placedB=" + placedB + " slotB=" + slotB + " deadB=" + deadB + " " + Qs(ctx) + " energy P0=" + ps0.Energy + "/" + ps0.MaxEnergy + " P1=" + ps1.Energy + "/" + ps1.MaxEnergy + " " + EnchInfo(hero0, hero1) + " " + Cnt());
    }

    // ================================================================== POS：同一伤害批里两个敌人同时死（SimultaneousDamage）→ 每个死者各一次 → +2
    static void SectionSimultaneousDeaths(List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ready(pool, 47990, 40);
        var ps0 = ctx.Players[0]; var da = Get(pool, "DA55");
        if (da == null) { Ok(false, "SIMUL.fixture.DA55", "missing DA55"); return; }
        CardInstance inst; int eb, ea;
        int c = PlayTacticCard(ctx, 0, da, out inst, out eb, out ea);
        bool pa, pb; int sa, sb;
        var x = DeployReal(pool, ctx, 1, VictimA, out pa, out sa);
        var y = DeployReal(pool, ctx, 1, VictimB, out pb, out sb);
        int en0 = ps0.Energy, en1 = ctx.Players[1].Energy;
        using (RuleCore.SimultaneousDamage(ctx))
        {
            RuleCore.HurtWithSourceForTest(ctx, x, 99, "B479R4.SIMUL.x", killer: 0);
            RuleCore.HurtWithSourceForTest(ctx, y, 99, "B479R4.SIMUL.y", killer: 0);
        }
        RuleCore.PumpActionQueues(ctx);
        bool bothDead = x != null && y != null && x.Health <= 0 && y.Health <= 0 && !OnBoard(ctx, 1, x) && !OnBoard(ctx, 1, y);
        Ok(c == RuleCodes.OK && pa && pb && bothDead && ps0.QuestPoints == 2 && ps0.QuestMilestone == 0 && Quest(ctx, 1) == 0 && Milestone(ctx, 1) == 0
           && ps0.Energy == en0 && ctx.Players[1].Energy == en1 && GenRows == 2 && EnchCount(ps0.Warlord, Da55Token) == 1,
           "SIMUL.twoEnemiesDieInOneDamageBatch.eachDeathTriggersOnce.quest+2.twoRows",
           "bothDead=" + bothDead + " " + Qs(ctx) + " energy P0=" + ps0.Energy + "/" + en0 + " P1=" + ctx.Players[1].Energy + "/" + en1 + " " + Cnt());
    }

    // ================================================================== POS：两张 DA55（同督军两条外层）各自结算一次 → +2
    static void SectionTwoCopies(List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ready(pool, 47982, 40);
        var ps0 = ctx.Players[0]; var da = Get(pool, "DA55");
        if (da == null) { Ok(false, "COPIES.fixture.DA55", "missing DA55"); return; }
        var hero0 = ps0.Warlord;
        CardInstance i1, i2; int eb1, ea1, eb2, ea2;
        int c1 = PlayTacticCard(ctx, 0, da, out i1, out eb1, out ea1);
        int c2 = PlayTacticCard(ctx, 0, da, out i2, out eb2, out ea2);
        bool bothPaid = c1 == RuleCodes.OK && c2 == RuleCodes.OK && ea1 == eb1 - da.Cost && ea2 == eb2 - da.Cost && !ReferenceEquals(i1, i2);
        bool twoCopies = EnchCount(hero0, Da55Token) == 2 && EffCount(hero0, Da55Token, 12) == 2 && SbExec == 2 && GenRows == 0 && PersistentCount(ctx, 0, null) == 0;
        Ok(bothPaid && twoCopies, "COPIES.twoRealPlays.twoOuterRecordsNoMerge.noLegacyPersistent",
           "codes=" + c1 + "," + c2 + " paid=" + bothPaid + " " + EnchInfo(hero0, ctx.Players[1].Warlord) + " " + Cnt());
        bool placed; int slot;
        var victim = DeployReal(pool, ctx, 1, VictimA, out placed, out slot);
        RuleCore.HurtForTest(ctx, victim, 99, "B479R4.COPIES"); RuleCore.PumpActionQueues(ctx);
        Ok(placed && victim != null && victim.Health <= 0 && ps0.QuestPoints == 2 && ps0.QuestMilestone == 0 && Quest(ctx, 1) == 0 && GenRows == 2,
           "COPIES.oneEnemyDies.eachAttachedCopyFiresOnce.total2rows2QuestPoints",
           "placed=" + placed + " dead=" + (victim != null && victim.Health <= 0) + " " + Qs(ctx) + " " + Cnt());
    }

    // ================================================================== POS：友方另一张单位是凶手（actingCard=友军≠载体）→ 载体仍收到 90 → +1
    static void SectionFriendlyActorKills(List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ready(pool, 47983, 40);
        var ps0 = ctx.Players[0]; var da = Get(pool, "DA55");
        if (da == null) { Ok(false, "ACTOR.fixture.DA55", "missing DA55"); return; }
        CardInstance inst; int eb, ea;
        int c = PlayTacticCard(ctx, 0, da, out inst, out eb, out ea);
        bool placedAlly, placedFoe; int sa, sf;
        var ally = DeployReal(pool, ctx, 0, VictimA, out placedAlly, out sa);
        var foe = DeployReal(pool, ctx, 1, VictimB, out placedFoe, out sf);
        RuleCore.HurtWithSourceForTest(ctx, foe, 99, "B479R4.ACTOR", killer: 0, actingCard: ally); RuleCore.PumpActionQueues(ctx);
        Ok(c == RuleCodes.OK && placedAlly && placedFoe && ally != null && foe != null && ally.IsAlive && !ally.Has(KeywordTable.Remnant) && foe.Health <= 0 && !OnBoard(ctx, 1, foe)
           && ps0.QuestPoints == 1 && ps0.QuestMilestone == 0 && Quest(ctx, 1) == 0 && GenRows == 1 && EnchCount(ps0.Warlord, Da55Token) == 1,
           "POS.friendlyNonCarrierUnitIsKiller.heroCarrierStillObserves.enemyDies.quest+1",
           "play=" + c + " placedAlly=" + placedAlly + " placedFoe=" + placedFoe + " foeDead=" + (foe != null && foe.Health <= 0) + " " + Qs(ctx) + " " + Cnt());
    }

    // ================================================================== POS：双方督军各带 DA55（各自真 PlayCard）→ 谁的敌人死谁 +1；跨回合永久；对方回合也触发
    static void SectionBothSidesCrossTurn(List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ready(pool, 47984, 40);
        var ps0 = ctx.Players[0]; var ps1 = ctx.Players[1]; var da = Get(pool, "DA55");
        if (da == null) { Ok(false, "BOTH.fixture.DA55", "missing DA55"); return; }
        CardInstance i0, i1; int eb0, ea0, eb1, ea1;
        int c0 = PlayTacticCard(ctx, 0, da, out i0, out eb0, out ea0);
        var hero0 = ps0.Warlord; var hero1 = ps1.Warlord;
        Ok(c0 == RuleCodes.OK && EnchCount(hero0, Da55Token) == 1 && EnchCount(hero1, Da55Token) == 0, "BOTH.P0PlayedDA55.onlyP0HeroEnchanted", "code=" + c0 + " " + EnchInfo(hero0, hero1));

        RuleCore.EndTurn(ctx); RuleCore.BeginTurn(ctx);          // → P1 回合
        Refill(ctx, 40);
        int c1 = PlayTacticCard(ctx, 1, da, out i1, out eb1, out ea1);
        bool bothAttached = c1 == RuleCodes.OK && ea1 == eb1 - da.Cost && EnchCount(hero0, Da55Token) == 1 && EnchCount(hero1, Da55Token) == 1
                            && EffCount(hero0, Da55Token, 12) == 1 && EffCount(hero1, Da55Token, 12) == 1 && !UntilFlag(hero0, Da55Token, 12) && !UntilFlag(hero1, Da55Token, 12)
                            && SbExec == 2 && GenRows == 0 && PersistentCount(ctx, 0, null) == 0 && PersistentCount(ctx, 1, null) == 0;
        Ok(bothAttached, "BOTH.P1TurnsRealPlayDA55.bothHeroesPermanentOuterEnch.active=P" + ctx.Active + ".noLegacyPersistent",
           "code=" + c1 + " active=" + ctx.Active + " " + EnchInfo(hero0, hero1) + " " + Cnt());

        // P1 的部队（= P0 的敌人，= P1 自己的友军）死亡：P0 DA55 响 +1；P1 DA55 的 friendlyUnits 不满足 → 不响。
        bool placedFoe; int sf;
        var foeOfP0 = DeployReal(pool, ctx, 1, VictimA, out placedFoe, out sf);
        int en0 = ps0.Energy, en1 = ps1.Energy;
        RuleCore.HurtForTest(ctx, foeOfP0, 99, "B479R4.BOTH.enemyOfP0"); RuleCore.PumpActionQueues(ctx);
        bool first = placedFoe && foeOfP0 != null && foeOfP0.Health <= 0 && ps0.QuestPoints == 1 && ps0.QuestMilestone == 0 && ps1.QuestPoints == 0 && ps1.QuestMilestone == 0
                     && ps0.Energy == en0 && ps1.Energy == en1 && GenRows == 1 && EnchCount(hero0, Da55Token) == 1 && EnchCount(hero1, Da55Token) == 1;
        Ok(first, "BOTH.p1Turn.p1FriendlyUnitDies.p0CarrierSeesEnemyGains+1.p1CarrierFriendlyGateRejects",
           "placed=" + placedFoe + " " + Qs(ctx) + " energy P0=" + ps0.Energy + "/" + en0 + " P1=" + ps1.Energy + "/" + en1 + " " + Cnt());

        // P0 的部队（= P0 自己的友军，= P1 的敌人）死亡：P0 不响（仍 1）；P1 的 DA55 响 +1。
        bool placedOwn; int so;
        var ownOfP0 = DeployReal(pool, ctx, 0, VictimB, out placedOwn, out so);
        RuleCore.HurtForTest(ctx, ownOfP0, 99, "B479R4.BOTH.enemyOfP1"); RuleCore.PumpActionQueues(ctx);
        bool second = placedOwn && ownOfP0 != null && ownOfP0.Health <= 0 && ps0.QuestPoints == 1 && ps0.QuestMilestone == 0 && ps1.QuestPoints == 1 && ps1.QuestMilestone == 0
                      && ps0.Energy == en0 && ps1.Energy == en1 && GenRows == 2 && EnchCount(hero0, Da55Token) == 1 && EnchCount(hero1, Da55Token) == 1;
        Ok(second, "BOTH.p1Turn.p0FriendlyUnitDies.p0CarrierFriendlyGateRejects.p1CarrierSeesEnemyGains+1",
           "placed=" + placedOwn + " " + Qs(ctx) + " energy P0=" + ps0.Energy + "/" + en0 + " P1=" + ps1.Energy + "/" + en1 + " " + Cnt());
    }

    // ================================================================== REM：敌方 Waystone 部队先翻面成残骸（第一死）+ 残骸被摧毁（第二死）→ 各 +1
    static void SectionRemnantEnemyChain(List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ready(pool, 47985, 40);
        var ps0 = ctx.Players[0]; var da = Get(pool, "DA55");
        if (da == null) { Ok(false, "REM.fixture.DA55", "missing DA55"); return; }
        CardInstance inst; int eb, ea;
        int c = PlayTacticCard(ctx, 0, da, out inst, out eb, out ea);
        bool placed; int slot;
        var unit = DeployReal(pool, ctx, 1, WaystoneUnit, out placed, out slot);
        bool wayOk = c == RuleCodes.OK && placed && unit != null && unit.Card != null && unit.Card.Id == WaystoneUnit && (unit.Has(KeywordTable.Waystone) || unit.Has(KeywordTable.Remnant)) && !unit.IsRemnant;
        Ok(wayOk, "REM.realWaystoneEnemyDeployed.notYetRemnant.noQuest",
           "play=" + c + " placed=" + placed + " slot=" + slot + " waystone=" + (unit != null && unit.Has(KeywordTable.Waystone)) + " " + Qs(ctx) + " " + Cnt());

        // 第一死：真伤害打穿 1 血 Waystone 部队 → 翻面成残骸（留在原格）；Die 广播 → 90 → +1。
        RuleCore.HurtForTest(ctx, unit, 99, "B479R4.REM.firstDeath"); RuleCore.PumpActionQueues(ctx);
        var rem = unit != null && slot >= 0 && slot < ctx.Players[1].Board.Length ? ctx.Players[1].Board[slot] : null;
        bool remOnBoard = rem != null && rem.IsRemnant && ReferenceEquals(rem.Instance, unit.Instance) && !ReferenceEquals(rem, unit);
        Ok(remOnBoard && unit.Health <= 0 && rem.Health > 0 && ps0.QuestPoints == 1 && ps0.QuestMilestone == 0 && Quest(ctx, 1) == 0 && GenRows == 1,
           "REM.firstDeath.unitTransformsIntoRemnant.otherUnitDeathTriggers.quest+1",
           "remOnBoard=" + remOnBoard + " oldHp=" + (unit == null ? -9 : unit.Health) + " remHp=" + (rem == null ? -9 : rem.Health) + " " + Qs(ctx) + " " + Cnt());

        // 第二死：真伤害摧毁该残骸（IsRemnant=true）→ CleanupDeaths 残骸被摧毁支 → B478R4 通用口（truth includeRemnants:1）→ 再 +1。
        int rowsBefore = GenRows;
        RuleCore.HurtWithSourceForTest(ctx, rem, 1, "B479R4.REM.secondDeath", killer: 0); RuleCore.PumpActionQueues(ctx);
        bool remGone = rem != null && rem.Health <= 0 && !OnBoard(ctx, 1, rem);
        Ok(remGone && ps0.QuestPoints == 2 && ps0.QuestMilestone == 0 && Quest(ctx, 1) == 0 && GenRows == rowsBefore + 1 && EnchCount(ps0.Warlord, Da55Token) == 1,
           "REM.remnantDestroyed.secondDeath.includeRemnantsTriggers.quest+1.total2",
           "remGone=" + remGone + " remHp=" + (rem == null ? -9 : rem.Health) + " " + Qs(ctx) + " rowsBefore=" + rowsBefore + " " + Cnt());
    }

    // ================================================================== NEG：无载体 / 友军死亡 / 载体本人是凶手 / 未放回模板
    static void SectionNegatives(List<CardDef> pool)
    {
        // ① 没打 DA55：真敌人死亡 → 双方任务点不变、通用口 0 行。
        ResetMine();
        {
            var ctx = Ready(pool, 47986, 40);
            bool placed; int slot;
            var foe = DeployReal(pool, ctx, 1, VictimA, out placed, out slot);
            RuleCore.HurtForTest(ctx, foe, 99, "B479R4.NEG.noCarrier"); RuleCore.PumpActionQueues(ctx);
            Ok(placed && foe != null && foe.Health <= 0 && Quest(ctx, 0) == 0 && Quest(ctx, 1) == 0 && Milestone(ctx, 0) == 0 && Milestone(ctx, 1) == 0 && GenRows == 0 && SbExec == 0 && PersistentCount(ctx, 0, null) == 0,
               "NEG.noCarrier.enemyDies.noQuest.noRows",
               "placed=" + placed + " dead=" + (foe != null && foe.Health <= 0) + " " + Qs(ctx) + " " + Cnt());
        }
        // ② 己方督军带 DA55 真打：己方部队死亡 → friendlyUnits=0 不满足 → 不给任务点；随后敌人死亡 → 仍正常 +1（证明载体/模板确实在生效，不是空转）。
        ResetMine();
        {
            var ctx = Ready(pool, 47987, 40);
            var ps0 = ctx.Players[0]; var da = Get(pool, "DA55");
            if (da == null) { Ok(false, "NEG.friendlyVictim.fixture.DA55", "missing DA55"); return; }
            CardInstance inst; int eb, ea;
            int c = PlayTacticCard(ctx, 0, da, out inst, out eb, out ea);
            bool placedOwn, placedFoe; int so, sf;
            var own = DeployReal(pool, ctx, 0, VictimA, out placedOwn, out so);
            var foe = DeployReal(pool, ctx, 1, VictimB, out placedFoe, out sf);
            RuleCore.HurtForTest(ctx, own, 99, "B479R4.NEG.friendlyDies"); RuleCore.PumpActionQueues(ctx);
            bool ownDead = own != null && own.Health <= 0 && !OnBoard(ctx, 0, own);
            Ok(c == RuleCodes.OK && placedOwn && ownDead && ps0.QuestPoints == 0 && ps0.QuestMilestone == 0 && Quest(ctx, 1) == 0 && Milestone(ctx, 1) == 0 && GenRows == 0 && EnchCount(ps0.Warlord, Da55Token) == 1,
               "NEG.ownTroopDiesWhileCarrierActive.friendlyUnitsGateRejects.noQuest.noRows",
               "ownDead=" + ownDead + " " + Qs(ctx) + " " + EnchInfo(ps0.Warlord, ctx.Players[1].Warlord) + " " + Cnt());
            RuleCore.HurtForTest(ctx, foe, 99, "B479R4.NEG.thenEnemyDies"); RuleCore.PumpActionQueues(ctx);
            Ok(placedFoe && foe != null && foe.Health <= 0 && ps0.QuestPoints == 1 && ps0.QuestMilestone == 0 && Quest(ctx, 1) == 0 && GenRows == 1,
               "NEG.sameContext.thenEnemyDies.carrierStillLive.quest+1.controlPositive",
               "foeDead=" + (foe != null && foe.Health <= 0) + " " + Qs(ctx) + " " + Cnt());
        }
        // ③ 原版 BroadcastDeadUnit 棋盘跳排除 actingCard：带附魔的督军本人是凶手（actingCard=hero0）→ 它不作为 90 观察者 → 不给任务点、0 行。
        ResetMine();
        {
            var ctx = Ready(pool, 47988, 40);
            var ps0 = ctx.Players[0]; var da = Get(pool, "DA55");
            if (da == null) { Ok(false, "NEG.killerCarrier.fixture.DA55", "missing DA55"); return; }
            var hero0 = ps0.Warlord;
            CardInstance inst; int eb, ea;
            int c = PlayTacticCard(ctx, 0, da, out inst, out eb, out ea);
            bool placed; int sf;
            var foe = DeployReal(pool, ctx, 1, VictimB, out placed, out sf);
            RuleCore.HurtWithSourceForTest(ctx, foe, 99, "B479R4.NEG.killerIsCarrier", killer: 0, actingCard: hero0); RuleCore.PumpActionQueues(ctx);
            Ok(c == RuleCodes.OK && placed && foe != null && foe.Health <= 0 && !OnBoard(ctx, 1, foe) && ps0.QuestPoints == 0 && ps0.QuestMilestone == 0 && Quest(ctx, 1) == 0 && GenRows == 0
               && EnchCount(hero0, Da55Token) == 1,
               "NEG.actingCardIsEnchantedCarrierItself.originalBoardLoopExcludesKiller.noQuest.noRows",
               "dead=" + (foe != null && foe.Health <= 0) + " " + Qs(ctx) + " " + EnchInfo(hero0, ctx.Players[1].Warlord) + " " + Cnt());
        }
        // ④ 白名单闸：未放回的 trigger90 非环境模板（SAU53 Undying Legions eab54e4c…）手动挂到 P0 督军，敌人死亡 → 本通用口一条都不派发。
        ResetMine();
        {
            var ctx = Ready(pool, 47989, 40);
            var ps0 = ctx.Players[0];
            string why; bool att = AttachTemplate(ctx, 0, Sau53Token, out why);
            bool placed; int sf;
            var foe = DeployReal(pool, ctx, 1, VictimA, out placed, out sf);
            RuleCore.HurtForTest(ctx, foe, 99, "B479R4.NEG.unlistedTemplate"); RuleCore.PumpActionQueues(ctx);
            Ok(att && placed && foe != null && foe.Health <= 0 && ps0.QuestPoints == 0 && ps0.QuestMilestone == 0 && Quest(ctx, 1) == 0 && GenRows == 0
               && EnchCount(ps0.Warlord, Sau53Token) == 1 && PersistentCount(ctx, 0, null) == 0,
               "NEG.unlistedTrigger90TemplateSAU53.attachedOnCarrier.enemyDies.genericDispatchRejects.noRows",
               "att=" + att + " why=" + why + " dead=" + (foe != null && foe.Health <= 0) + " " + Qs(ctx) + " sauEnc=" + EnchCount(ps0.Warlord, Sau53Token) + " " + Cnt());
        }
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
            Try(delegate { SectionPositiveSameTurn(pool); }, "POS_SAME_TURN");
            Try(delegate { SectionSimultaneousDeaths(pool); }, "SIMULTANEOUS");
            Try(delegate { SectionTwoCopies(pool); }, "COPIES");
            Try(delegate { SectionFriendlyActorKills(pool); }, "ACTOR");
            Try(delegate { SectionBothSidesCrossTurn(pool); }, "BOTH_SIDES");
            Try(delegate { SectionRemnantEnemyChain(pool); }, "REMNANT");
            Try(delegate { SectionNegatives(pool); }, "NEG");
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
