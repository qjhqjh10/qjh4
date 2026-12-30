// B486_Pray655_Assert.cs — 会话486 · B486PRAY655「Sororitas · Pray(655) 23 行表驱动挂载阶段家族 owner」Editor/ownerprobe 行为断言
//
// 口径：只测产品真实路径（CardDatabase.Load 真卡池 + CardAbilitiesTruth live truth + RuleCore.UseAlternative/UseActiveAbility/FireTriggerAt 真入口 + Enchantments 真原语）
//       ＋ 本 owner 自有只读计数/诊断。⛔ 不改既有断言/产品 truth/台账；owners 只认白名单 23 行（19 Canon19 + 4 PosVariant）。
//   · DATA：23 白名单/双名/整卡 truth 快照（scaffold 19 + 手工并入 4 PosVariant）/真卡逐张认领/运行期投影直读/模板对象结构与休眠残值/非白名单不认领不记漂移。
//   · POS ：真 SOR26 走真人 UseAlternative(pray) 挂上唯一 PE（实例/模板/trait/buffType/流水号/仅自身）；23 张逐张真实替代行动各认领1+挂1；UseActiveAbility ca462 真多行卡
//           （SOR26/SOR4/SOR2/SOR67）也各挂1；旧可见 Pray ops 与兄弟 t660 照旧。
//   · NEG ：合成非白名单 pray 仍走旧路恰一次且幂等（EngineX13 口径）；模板缺失/仅按名兜底到别的附魔 ⇒ owner Drift 零执行，旧路原样；active 早期拒不发 owner。
//   · EDGE：同卡摘除前重复祈祷 = 继承旧幂等（executions2/attachments1/alreadyPresent1/仍一条/流水号不动/旧 ops 仍跑）；非 pray 关键词与 opsOverride 路不认领。
//   · DRIFT：OwnerDriftMatrix.Run 对 SOR26/SOR4/SOR29/SOR67/SOR1 五张代表（含兄弟行/3 行/双 buff/脏 sibling/督军 AI1）逐叶突变全拒；手工 truth 漂移 20 例（含 4 变体 createAtPos/moveToPos、buffType/trait/模板/summon/targetsAffected/兄弟行等）真祈祷回落旧路；
//           OwnerRuntimeDriftKit.RunFields 对 SOR26 TriggerAbilityIndices/AbilityTargetCriteriaAt/AbilityDamageAt/abilityBuffs/AbilitySummon、SOR4 AbilitySummon(14/14) 逐字段突变 → 不认领+Drift+零 owner 计数+旧 AttachPray 恰挂一次；+ positive payload(heal/mana/mutation/conditions) 与卡面/EnchantTrait 漂移。
//   · REGRESS：旧 PE 手写生命周期（真伤摘/盾吸收不摘/敌方回合开始不加不摘/己方下回合+1信仰并摘）；SOR26 兄弟 t660 给盾；相邻 Unstable81 owner 在 GOF66 真死亡仍恰一次；全量既有套件见 ownerprobe.sh all。
// ⚠️ 离屏 ownerprobe 绿只是内环自测；Unity Editor L1 / Player 由主对话权威复跑。本 owner 为「窄口径收编旧近似（挂载阶段）」，不宣称逐字原版（幂等/时点/PE 手写扫描面等继承边界见产品文件头）。
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using RuleEngine;
using UnityEngine;

public static class B486_Pray655_Assert
{
    const string Tag = "B486PRAY655";
    const string Pe = "9218576fd3e26554db5b4c239a36dbc7";
    const string PeName = "Pray Enchantment";
    const string DormantSummon = "f104d4c21abe84546abc9365d9eda8dd";
    const int SeedBase = 486000;
    const string CanonAb = "trigger=655";
    const string CanonLg = "buff=buffType=15;enchantment=m_PathID=1528516720421242597;trait=1185;chosenAbility=40;summon=unitsToSummon=[\"f104d4c21abe84546abc9365d9eda8dd\"];targetCriteria=targetsAffected=20";
    const string CanonLgPos = "buff=buffType=15;enchantment=m_PathID=1528516720421242597;trait=1185;chosenAbility=40;summon=createAtPos=14;moveToPos=14;unitsToSummon=[\"f104d4c21abe84546abc9365d9eda8dd\"];targetCriteria=targetsAffected=20";

    // 由 wf_rulecard scaffold SOR26 --owner Pray655 --family（19 行）＋手工并入 SOR4/SOR67/SOR68/SOR69（PosVariant）导出的期望；顺序＝产品表顺序。
    static readonly string[] ExpectedIds = { "SOR26", "SOR6", "SOR5", "SOR30", "SOR34", "SOR15", "SOR18", "SOR29", "SOR20", "SOR25", "SOR13", "SOR24", "SOR17", "SOR37", "SOR35", "SOR65", "SOR1", "SOR2", "SOR3", "SOR4", "SOR67", "SOR68", "SOR69" };
    static readonly string[] ExpectedTruthNames = { "Aestred-Thurga", "Battle Sister Gunner", "Battle Sister", "Celestian Sacresant", "Celestian Superior", "Celestian", "Dialogus", "Ephrael Stern", "Hospitaller", "Imagifier", "Simulacrum Bearer", "Simulacrum Imperialis", "Sister Superior", "Triumph of Saint Katherine", "Immolator", "Celestian Sacresant Aveline", "Erika Luminas", "Junith Eruita", "Morvenn Vahl", "Sister Novitiate", "Sacred Rose Sister", "Ministorum Priest", "Zephyrim Superior" };
    static readonly string[] ExpectedRuntimeNames = { "Aestred-Thurga", "Battle Sister Gunner", "Battle Sister", "Celestian Sacresant", "Celestian Superior", "Celestian", "Dialogus", "Ephrael Stern", "Hospitaller", "Imagifier", "Simulacrum Bearer", "Simulacrum Celestian", "Sister Superior", "Triumph of St. Katherine", "Immolator", "Celestian Sacresant Aveline", "Erika Luminas", "Junith Eruita", "Morvenn Vahl", "Sister Novitiate", "Sacred Rose Sister", "Ministorum Priest", "Zephyrim Superior" };
    static readonly int[] ExpectedCosts = { 5, 2, 2, 6, 7, 3, 4, 6, 4, 5, 3, 5, 4, 9, 8, 2, 2, 2, 2, 1, 2, 3, 5 };
    static readonly string[] ExpectedRarity = { "legendary", "rare", "common", "rare", "epic", "rare", "epic", "epic", "common", "epic", "common", "epic", "common", "legendary", "common", "legendary", "rare", "epic", "legendary", "rare", "rare", "common", "common" };
    static readonly int[] ExpectedCardType = { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 10, 10, 10, 10, 0, 0, 0, 0 };
    static readonly int[] ExpectedAI = { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 1, 1, 1, 0, 0, 0, 0 };
    static readonly int[] ExpectedAbilityCount = { 2, 1, 1, 1, 2, 1, 1, 2, 1, 1, 1, 1, 1, 2, 1, 2, 2, 2, 2, 2, 3, 1, 1 };
    static readonly int[] ExpectedTruthRows = { 2, 1, 1, 1, 2, 1, 1, 2, 1, 1, 1, 1, 1, 2, 1, 2, 2, 2, 2, 2, 3, 1, 1 };
    static readonly int[] ExpectedPos = { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 14, 14, 14, 14 };

    // ── 自有计数读数 ──
    static int Exec { get { return RuleCore.StructuredPray655ExecutionsForTest; } }
    static int AttachN { get { return RuleCore.StructuredPray655AttachmentsForTest; } }
    static int Already { get { return RuleCore.StructuredPray655AlreadyPresentForTest; } }
    static int Declined { get { return RuleCore.StructuredPray655DeclinedForTest; } }
    static int Drift { get { return RuleCore.StructuredPray655DriftRejectsForTest; } }
    static string Counters() { return "exec=" + Exec + " att=" + AttachN + " already=" + Already + " declined=" + Declined + " drift=" + Drift; }
    static void ResetMine() { RuleCore.ResetStructuredPray655ForTest(); }

    // ── 夹具（与 B485_Unstable81_Assert / B480–485 已实跑口径同形）──
    static CardDef Get(List<CardDef> pool, string id)
    {
        if (pool == null) return null;
        for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].Id == id) return pool[i];
        return null;
    }
    static CardDef Pad(int p, int i) { return new CardDef("B486_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0); }
    static CardDef Hero(string id) { return new CardDef(id, id, "hero", "", null, "Sororitas", 0, 0, 30, 0, null, subtype: "Warlord"); }
    static BattleContext Ctx(List<CardDef> pool, int seed, CardDef hero0 = null, CardDef hero1 = null)
    {
        var h0 = hero0 ?? Hero("B486_HERO0"); var h1 = hero1 ?? Hero("B486_HERO1");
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
    /// <summary>把一张卡作为已在场单位摆上棋盘（不经 PlayCard ⇒ 不触发部署/Rally/UseFaith）。</summary>
    static UnitState PlaceReady(BattleContext ctx, int p, int slot, CardDef card, bool exhausted = false)
    {
        if (ctx == null || card == null || !BoardSpec.IsValid(slot) || slot == BoardSpec.WarlordSlot || ctx.Players[p].Board[slot] != null) return null;
        var u = new UnitState(ctx.NewInstance(card), false) { Exhausted = exhausted };
        u.DeployedTurn = ctx.Turn; u.PlayOrder = ctx.TakePlayOrder(); u.SetOwnerSeat(p);
        ctx.Players[p].Board[slot] = u;
        return u;
    }
    static void PassTurn(BattleContext ctx) { RuleCore.EndTurn(ctx); RuleCore.BeginTurn(ctx); }
    static void ArmRng(BattleContext ctx, params int[] values)
    {
        for (int i = 0; i < ctx.RandomNumbers.Length; i++) ctx.RandomNumbers[i] = 0;
        for (int i = 0; i < values.Length; i++) ctx.RandomNumbers[(ctx.RandomNumbersIndex + i) % ctx.RandomNumbers.Length] = values[i];
    }
    /// <summary>确认真卡上挂着的 Pray Enchantment 条目数（ActiveEnchantments 与 ActiveEffects 两表一致才返回该数；不一致返回负数）。</summary>
    static int PeCount(UnitState u)
    {
        if (u == null || u.Instance == null) return -1;
        int a = 0, b = 0;
        foreach (var e in u.Instance.ActiveEnchantments) if (e != null && e.Card != null && e.Card.Id == Pe) a++;
        foreach (var ef in u.Instance.ActiveEffects) if (ef != null && ef.EnchantmentCard != null && ef.EnchantmentCard.Id == Pe) b++;
        return a == b ? a : -100 - b;
    }
    static int LogIdx(BattleContext ctx, int from, string needle)
    {
        if (ctx == null || ctx.Events == null) return -1;
        for (int i = Math.Max(0, from); i < ctx.Events.Count; i++) if (ctx.Events[i] != null && ctx.Events[i].IndexOf(needle, StringComparison.Ordinal) >= 0) return i;
        return -1;
    }
    static int CountLogs(BattleContext ctx, int from, string needle)
    {
        int n = 0;
        for (int i = Math.Max(0, from); i < ctx.Events.Count; i++) if (ctx.Events[i] != null && ctx.Events[i].IndexOf(needle, StringComparison.Ordinal) >= 0) n++;
        return n;
    }
    static string LogTail(BattleContext ctx, int from, int max = 8)
    {
        if (ctx == null || ctx.Events == null) return "";
        var sb = new StringBuilder();
        for (int i = Math.Max(0, from); i < ctx.Events.Count && i < from + max; i++) { string s = ctx.Events[i] ?? ""; if (s.Length > 150) s = s.Substring(0, 150); sb.Append(" ‖ ").Append(s); }
        return sb.ToString();
    }
    static T PrivField<T>(object node, string fieldName) where T : class
    {
        if (node == null) return null;
        var f = node.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        return f == null ? null : f.GetValue(node) as T;
    }

    // ==================================================================================================
    //  DATA
    // ==================================================================================================
    static void SectionData(OwnerAssertReporter R, List<CardDef> pool)
    {
        var ids = RuleCore.StructuredPray655IdsForTest();
        var snaps = RuleCore.StructuredPray655SnapshotsForTest();
        R.Ok(RuleCore.StructuredPray655FamilyCountForTest == 23 && ids != null && ids.Length == 23 && snaps != null && snaps.Length == 23, "DATA.whitelist.count23", "count=" + RuleCore.StructuredPray655FamilyCountForTest + " ids=" + (ids == null ? -1 : ids.Length));
        if (ids == null || snaps == null || snaps.Length != 23) return;
        int orderBad = 0; string firstBad = "";
        for (int i = 0; i < 23; i++) if (snaps[i].CardId != ExpectedIds[i] || ids[i] != ExpectedIds[i]) { orderBad++; if (firstBad.Length == 0) firstBad = "i" + i + "=" + snaps[i].CardId; }
        R.Ok(orderBad == 0, "DATA.whitelist.idsExactOrder23", firstBad);

        int ai1 = 0, variants = 0, dual = 0, uidBad = 0;
        for (int i = 0; i < 23; i++)
        {
            var s = snaps[i];
            string wantVariant = ExpectedPos[i] == 14 ? "PosVariant" : "Canon19";
            bool ok = s.CardId == ExpectedIds[i] && s.TruthName == ExpectedTruthNames[i] && s.RuntimeName == ExpectedRuntimeNames[i] && s.Cost == ExpectedCosts[i]
                && s.CardType == ExpectedCardType[i] && s.Rarity == ExpectedRarity[i] && s.Faction == "Sororitas" && s.AbilityIndex == ExpectedAI[i]
                && s.AbilityCount == ExpectedAbilityCount[i] && s.TruthRowCount == ExpectedTruthRows[i] && s.CreateAtPos == ExpectedPos[i] && s.MoveToPos == ExpectedPos[i] && s.Variant == wantVariant;
            if (s.AbilityIndex == 1) ai1++;
            if (s.Variant == "PosVariant") variants++;
            if (s.TruthName != s.RuntimeName) dual++;
            string wantUid = ExpectedIds[i] + "|normal|" + ExpectedAI[i] + "|0";
            if (s.ClaimedRowUid != wantUid) uidBad++;
            R.Ok(ok && s.ClaimedRowUid == wantUid, "DATA.snapshot[" + i + "].identity." + s.CardId, s.ClaimedRowUid + " truth=[" + s.TruthName + "] runtime=[" + s.RuntimeName + "] cost=" + s.Cost + " type=" + s.CardType + " rarity=" + s.Rarity + " AI=" + s.AbilityIndex + " abilities=" + s.AbilityCount + " truthRows=" + s.TruthRowCount + " variant=" + s.Variant + " pos=" + s.CreateAtPos + "/" + s.MoveToPos);
            string wantLg = ExpectedPos[i] == 14 ? CanonLgPos : CanonLg;
            R.Ok(s.TruthAbilityCanon == CanonAb && s.TruthLogicCanon == wantLg, "DATA.snapshot[" + i + "].claimedCanon." + s.CardId, "ab=[" + (s.TruthAbilityCanon ?? "null") + "] lg=[" + (s.TruthLogicCanon ?? "null") + "]");
        }
        R.Ok(ai1 == 4 && ExpectedAI[15] == 1 && ExpectedAI[16] == 1 && ExpectedAI[17] == 1 && ExpectedAI[18] == 1, "DATA.snapshot.fourCardsAtAbilityIndex1(SOR65/SOR1/SOR2/SOR3).others0", "ai1=" + ai1);
        R.Ok(variants == 4 && snaps[19].CardId == "SOR4" && snaps[20].CardId == "SOR67" && snaps[21].CardId == "SOR68" && snaps[22].CardId == "SOR69" && ExpectedPos[19] == 14, "DATA.snapshot.variantCount4(SOR4/SOR67/SOR68/SOR69).pos14", "variants=" + variants);
        R.Ok(dual == 2 && snaps[11].TruthName == "Simulacrum Imperialis" && snaps[11].RuntimeName == "Simulacrum Celestian" && snaps[13].TruthName == "Triumph of Saint Katherine" && snaps[13].RuntimeName == "Triumph of St. Katherine", "DATA.snapshot.dualNameSOR24_SOR37.othersSame", "dual=" + dual);
        R.Ok(uidBad == 0, "DATA.snapshot.claimedRowUidFormat23", "uidBad=" + uidBad);

        // 真卡池 23 张逐张认领（只读探针；零执行计数）
        ResetMine();
        int owned = 0; string miss = "";
        for (int i = 0; i < 23; i++)
        {
            var card = Get(pool, ExpectedIds[i]);
            bool owns = card != null && RuleCore.StructuredPray655OwnsForTest(card);
            if (owns) owned++; else miss += ExpectedIds[i] + ",";
            R.Ok(owns, "DATA.shape.ownsReal[" + ExpectedIds[i] + "]", card == null ? "card missing" : ("cost=" + card.Cost + " name=" + card.Name + " AI=" + ExpectedAI[i]));
        }
        R.Ok(owned == 23 && Exec == 0 && AttachN == 0 && Already == 0 && Declined == 0 && Drift == 0, "DATA.shape.all23Claimed.probeTouchesNoExecCounters", "owned=" + owned + " miss=" + miss + " " + Counters());

        // 运行期投影直读（cards_engine v50；独立于 owner 闸再读一遍）
        ResetMine();
        var c26 = Get(pool, "SOR26"); var c1 = Get(pool, "SOR1"); var c4 = Get(pool, "SOR4"); var c29 = Get(pool, "SOR29"); var c67 = Get(pool, "SOR67"); var c24 = Get(pool, "SOR24"); var c37 = Get(pool, "SOR37");
        var r26 = c26 == null ? null : c26.TriggerAbilityRowsOf(655);
        var r26all = c26 == null ? null : c26.TriggerAbilityIndices;
        bool r26ok = r26 != null && r26.Length == 1 && r26[0] != null && r26[0].Ab == 0 && r26[0].Lg == 0 && r26[0].Trigger == 655 && r26[0].TriggerValue == 0 && r26[0].Ca == 40 && r26[0].Pa == 0 && r26[0].Ta == -1 && r26[0].Fm == -1 && r26[0].Mult == -1
            && r26all != null && r26all.Length == 2 && r26all[1] != null && r26all[1].Ab == 1 && r26all[1].Lg == 0 && r26all[1].Trigger == 660 && r26all[1].Ca == 30 && r26all[1].Pa == 0 && r26all[1].Ta == -1;
        R.Ok(r26ok, "DATA.runtime.SOR26.rowsOf655=1{ab0.ca40.pa0}.allRows2(+660@ab1).sentinelsTaFmMult-1Ignored", r26 == null ? "null" : ("n=" + r26.Length + " r0=" + (r26.Length > 0 && r26[0] != null ? r26[0].Ab + "/" + r26[0].Trigger + "/" + r26[0].Ca + " TFM=" + r26[0].Ta + "/" + r26[0].Fm + "/" + r26[0].Mult : "?") + " allN=" + (r26all == null ? -1 : r26all.Length) + " r1=" + (r26all != null && r26all.Length > 1 && r26all[1] != null ? r26all[1].Ab + "/" + r26all[1].Trigger + "/" + r26all[1].Ca : "?")));
        var crit26 = c26 == null ? null : c26.AbilityTargetCriteriaAt(0, 0);
        bool critOk = crit26 != null && crit26.PlayerTurn == CardDef.CountSetSpec.Unknown && crit26.TargetsAffected == 20 && crit26.MaxTargets == 0 && crit26.FriendlyUnits == 0 && crit26.EnemyUnits == 0 && crit26.IncludeHero == 0 && crit26.IncludeSelf == 0 && crit26.SelectFromChooseResolution == 0
            && (crit26.FilterSpecificCardIds == null || crit26.FilterSpecificCardIds.Length == 0) && (crit26.ExcludeEnchantmentIds == null || crit26.ExcludeEnchantmentIds.Length == 0);
        R.Ok(critOk, "DATA.runtime.SOR26.abilityTargetCriteria(0,0).ta20.selfOnly.playerTurn-1sentinel", crit26 == null ? "null" : "ta=" + crit26.TargetsAffected + " pt=" + crit26.PlayerTurn + " max=" + crit26.MaxTargets);
        var sm26 = c26 == null ? null : c26.AbilitySummonAt(0, 0);
        bool sm26ok = sm26 != null && sm26.Ab == 0 && sm26.Lg == 0 && sm26.CreateAtPos == 0 && sm26.MoveToPos == 0 && sm26.SummonAllTargets == 0 && sm26.ChooseCardInPlay == 0 && sm26.KeepEffects == 0 && sm26.ShouldRemoveFromCemetery == 0 && sm26.IsForEnemy == 0 && sm26.UnitsToSummon != null && sm26.UnitsToSummon.Length == 1 && sm26.UnitsToSummon[0] == DormantSummon;
        R.Ok(sm26ok, "DATA.runtime.SOR26.abilitySummon(0,0).dormantRighteousRepugnanceOnly.flags0", sm26 == null ? "null" : "ids=" + (sm26.UnitsToSummon == null ? "null" : string.Join(",", sm26.UnitsToSummon)) + " cap/mv=" + sm26.CreateAtPos + "/" + sm26.MoveToPos);
        var r1 = c1 == null ? null : c1.TriggerAbilityRowsOf(655);
        var sm1 = c1 == null ? null : c1.AbilitySummonAt(1, 0);
        R.Ok(c1 != null && c1.Type == "hero" && c1.CardType == 10 && c1.Cost == 2 && c1.Rarity == "rare" && c1.EnchantTrait == "pray" && r1 != null && r1.Length == 1 && r1[0].Ab == 1 && r1[0].Lg == 0 && r1[0].Trigger == 655 && r1[0].Ca == 40 && r1[0].Pa == 0 && r1[0].Ta == -1
            && sm1 != null && sm1.Ab == 1 && sm1.CreateAtPos == 0 && sm1.MoveToPos == 0 && sm1.UnitsToSummon != null && sm1.UnitsToSummon.Length == 1 && sm1.UnitsToSummon[0] == DormantSummon,
            "DATA.runtime.SOR1.hero.AI1.trigger655AtAb1.summonAt(1,0).dormantOnly", c1 == null ? "null" : ("name=" + c1.Name + " type=" + c1.Type + " AI rows=" + (r1 == null ? -1 : r1.Length) + " smAb=" + (sm1 == null ? -1 : sm1.Ab)));
        var sm4 = c4 == null ? null : c4.AbilitySummonAt(0, 0);
        bool sm4ok = sm4 != null && sm4.Ab == 0 && sm4.Lg == 0 && sm4.CreateAtPos == 14 && sm4.MoveToPos == 14 && sm4.SummonAllTargets == 0 && sm4.ChooseCardInPlay == 0 && sm4.KeepEffects == 0 && sm4.ShouldRemoveFromCemetery == 0 && sm4.IsForEnemy == 0 && sm4.UnitsToSummon != null && sm4.UnitsToSummon.Length == 1 && sm4.UnitsToSummon[0] == DormantSummon;
        R.Ok(sm4ok && c4 != null && c4.Name == "Sister Novitiate" && c4.Cost == 1, "DATA.runtime.SOR4.posVariant.abilitySummon(0,0).createAtPos14.moveToPos14.dormantNotCast", sm4 == null ? "null" : "cap/mv=" + sm4.CreateAtPos + "/" + sm4.MoveToPos + " ids=" + (sm4.UnitsToSummon == null ? "null" : string.Join(",", sm4.UnitsToSummon)));
        var b29 = CardDatabase.AbilityBuffsOf(c29); var g29 = c29 == null ? null : CardDatabase.EnchantmentGrantsOf("SOR29");
        int b29ab0 = 0, b29ab1 = 0, g29_655 = 0, g29_180 = 0;
        if (b29 != null) foreach (var b in b29) { if (b == null) continue; if (b.Ab == 0 && b.Lg == 0 && !b.IsHandBuff) b29ab0++; if (b.Ab == 1 && b.Lg == 0 && !b.IsHandBuff) b29ab1++; }
        if (g29 != null) foreach (var g in g29) { if (g == null) continue; if (g.Trigger == 655) g29_655++; if (g.Trigger == 180) g29_180++; }
        R.Ok(b29 != null && b29.Count == 2 && b29ab0 == 1 && b29ab1 == 1 && g29 != null && g29.Count == 2 && g29_655 == 1 && g29_180 == 1 && RuleCore.StructuredPray655OwnsForTest(c29),
            "DATA.runtime.SOR29.dirtySiblingBuffer+GrantAtTrigger180.notRejectedWholeCard.notExecuted", "buffs=" + (b29 == null ? -1 : b29.Count) + " ab0=" + b29ab0 + " ab1=" + b29ab1 + " grants=" + (g29 == null ? -1 : g29.Count) + " g655=" + g29_655 + " g180=" + g29_180);
        var r67 = c67 == null ? null : c67.TriggerAbilityRowsOf(655); var r67all = c67 == null ? null : c67.TriggerAbilityIndices;
        R.Ok(c67 != null && r67 != null && r67.Length == 1 && r67[0].Ab == 0 && r67all != null && r67all.Length == 3 && r67all[1].Trigger == 605 && r67all[2].Trigger == 605 && c24 != null && c24.Name == "Simulacrum Celestian" && c37 != null && c37.Name == "Triumph of St. Katherine"
            && RuleCore.StructuredPray655OwnsForTest(c67) && RuleCore.StructuredPray655OwnsForTest(c24) && RuleCore.StructuredPray655OwnsForTest(c37),
            "DATA.runtime.SOR67.threeRows.only655Claimed + SOR24/37.runtimeNamesWithOldSpellings.claimed", "r67=" + (r67 == null ? -1 : r67.Length) + " all=" + (r67all == null ? -1 : r67all.Length) + " c24=" + (c24 == null ? "null" : c24.Name) + " c37=" + (c37 == null ? "null" : c37.Name));
        R.Ok(Drift == 0 && Exec == 0 && AttachN == 0 && Already == 0 && Declined == 0, "DATA.runtime.directReadsNoDriftNoExecCounters", Counters());
        ResetMine();

        // 模板 DATA（真值模板对象结构 + 休眠残值；不执行其手写链）
        var tctx = Ctx(pool, SeedBase + 5);
        var tmpl = tctx.FindEnchantmentTemplate(Pe);
        R.Ok(tmpl != null && tmpl.Id == Pe && tmpl.Name == PeName && tmpl.Type == "enchantment" && tmpl.IsEnchantment && tmpl.CardType == 20, "DATA.template.identity.id921857….PrayEnchantment.enchantment.cardType20", tmpl == null ? "null" : ("id=" + tmpl.Id + " name=" + tmpl.Name + " type=" + tmpl.Type + " cardType=" + tmpl.CardType));
        R.Ok(tmpl != null && tmpl.Cost == 2 && tmpl.Rarity == "epic" && tmpl.Faction == "Sororitas" && tmpl.SpellType == 0 && tmpl.WhileInPlayAnim == 0 && tmpl.Targeted == 0 && tmpl.EnchantTrait == "", "DATA.template.meta.cost2.epic.Sororitas.spellType0.wipAnim0.enchantTraitEmpty", tmpl == null ? "null" : ("cost=" + tmpl.Cost + " rarity=" + tmpl.Rarity + " faction=" + tmpl.Faction + " trait=[" + (tmpl.EnchantTrait ?? "null") + "]"));
        var tr = tmpl == null ? null : tmpl.TriggerAbilityIndices;
        bool trOk = tr != null && tr.Length == 3 && tr[0] != null && tr[0].Ab == 0 && tr[0].Lg == 0 && tr[0].Trigger == 60 && tr[0].Ca == 340 && tr[0].Pa == 0
            && tr[1] != null && tr[1].Ab == 1 && tr[1].Lg == 0 && tr[1].Trigger == 31 && tr[1].Ca == 60 && tr[1].Pa == 0
            && tr[2] != null && tr[2].Ab == 1 && tr[2].Lg == 1 && tr[2].Trigger == 31 && tr[2].Ca == 340 && tr[2].Pa == 0;
        R.Ok(trOk, "DATA.template.triggerRows3.ab0lg0.60ca340 + ab1lg0.31ca60 + ab1lg1.31ca340", tr == null ? "null" : ("n=" + tr.Length + " " + (tr.Length > 0 && tr[0] != null ? tr[0].Trigger + "/" + tr[0].Ca : "?") + " " + (tr.Length > 1 && tr[1] != null ? tr[1].Trigger + "/" + tr[1].Ca : "?") + " " + (tr.Length > 2 && tr[2] != null ? tr[2].Trigger + "/" + tr[2].Ca : "?")));
        var tb = tmpl == null ? null : CardDatabase.AbilityBuffsOf(tmpl);
        bool tbOk = tb != null && tb.Count == 3;
        if (tbOk)
        {
            int[] ab = { 0, 1, 1 }; int[] lg = { 0, 0, 1 };
            for (int i = 0; i < 3 && tbOk; i++)
            {
                var b = tb[i];
                tbOk = b != null && b.Ab == ab[i] && b.Lg == lg[i] && !b.IsHandBuff && b.BuffType == 3 && b.Trait == 1170 && b.TraitValue == 2 && b.NewRace == 0
                    && b.MeleeAttackChange == 0 && b.RangeAttackChange == 0 && b.ArmourChange == 0 && b.HealthChange == 0 && b.CostChange == 0 && b.RandomValueChange == 0
                    && b.PermanentBuff == 0 && b.DoNotStack == 0 && b.Extrinsic == 0 && b.ExtrinsicVariable == 0 && b.UntilEndOfTurn == 0 && b.UntilPlayerTurnStart == 0 && b.UntilEnemyTurnStart == 0
                    && b.UntilFollowingPlayerTurnStart == 0 && b.UntilNextAttack == 0 && b.EnchantmentPathId == 0 && string.IsNullOrEmpty(b.EnchantmentId);
            }
        }
        R.Ok(tbOk, "DATA.template.buffs3{dormant buffType3.trait1170.traitValue2}.notCastNotMarkerlightOnCarrier", tb == null ? "null" : ("n=" + tb.Count + (tb.Count > 0 && tb[0] != null ? " b0=" + tb[0].BuffType + "/" + tb[0].Trait + "/" + tb[0].TraitValue : "")));
        R.Ok(tmpl != null && ReferenceEquals(Enchantments.FindPrayCard(tctx), tmpl) && ReferenceEquals(CardDatabase.FindById(pool, Pe), tmpl), "DATA.template.inPlayablePoolById.FindPrayCardResolvesSameTemplateObject", "inPool=" + (CardDatabase.FindById(pool, Pe) != null) + " sameRefPool=" + ReferenceEquals(CardDatabase.FindById(pool, Pe), tmpl));

        // 非白名单不认领且不记漂移
        ResetMine();
        string[] others = { "SOR66", "SOR70", "SOR31", "UM46", "GOF66" };
        int claimedOther = 0, presentOther = 0;
        for (int i = 0; i < others.Length; i++) { var oc = Get(pool, others[i]); if (oc == null) continue; presentOther++; if (RuleCore.StructuredPray655OwnsForTest(oc)) claimedOther++; }
        var synth = new CardDef("B486_SYNTH_PRAYER", "Synthetic Prayer", "unit", "Pray: Gain Shield", "common", "Test", 2, 1, 6, 0, new[] { "Pray" }, subtype: "Infantry");
        bool synthOwns = RuleCore.StructuredPray655OwnsForTest(synth);
        bool nullOwns = RuleCore.StructuredPray655OwnsForTest(null);
        var s66 = Get(pool, "SOR66"); int s66rows = s66 == null || s66.TriggerAbilityRowsOf(655) == null ? -1 : s66.TriggerAbilityRowsOf(655).Length;
        R.Ok(presentOther >= 4 && claimedOther == 0 && !synthOwns && !nullOwns && s66rows == 0 && Drift == 0 && Exec == 0 && AttachN == 0 && Already == 0 && Declined == 0,
            "DATA.whitelist.nonWhitelistNotClaimed.noDriftNoCounters(SOR66/SOR70/SOR31/UM46/GOF66+synthetic+null)", "presentOther=" + presentOther + " claimedOther=" + claimedOther + " synthOwns=" + synthOwns + " s66rows655=" + s66rows + " " + Counters());
        ResetMine();
    }

    // ==================================================================================================
    //  POS
    // ==================================================================================================
    static void PosBasicSor26(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 1);
        var card = Get(pool, "SOR26");
        var u = PlaceReady(ctx, 0, 5, card);
        var ally = PlaceReady(ctx, 0, 6, Get(pool, "SOR5"));
        var foe = PlaceReady(ctx, 1, 3, Get(pool, "SOR6"));
        if (card == null || u == null || ally == null || foe == null) { R.Ok(false, "POS.basic.fixture", "missing real cards/boards"); return; }
        var tmpl = ctx.FindEnchantmentTemplate(Pe);
        int hp0 = u.Health, aHp0 = ally.Health, fHp0 = foe.Health, r0 = ctx.RandomNumbersIndex, used0 = ctx.EnchantmentsUsed, ev0 = ctx.Events.Count;
        string alt = RuleCore.AlternativeActionKeyword(u);
        int code = RuleCore.UseAlternative(ctx, 0, 5, "pray");
        bool hasBeforePump = Enchantments.HasPray(u);
        RuleCore.PumpActionQueues(ctx);
        var e = Enchantments.FindPray(u);
        var eff = e == null ? null : e.Effect;
        R.Ok(alt == "pray" && code == RuleCodes.OK && u.Prayed && u.Exhausted && u.UsedActiveAbilityThisTurn && !u.ActiveAbilityUsed, "POS.basic.SOR26.realAlternative.pray.OK.flagExhaustedPrayedUsedThisTurn(+0x4c untouched)", "alt=" + (alt ?? "null") + " code=" + code + " prayed=" + u.Prayed + " exhausted=" + u.Exhausted);
        R.Ok(hasBeforePump && Exec == 1 && AttachN == 1 && Already == 0 && Declined == 0 && Drift == 0, "POS.basic.SOR26.ownerClaimsOnce.attachSynchronouslyBeforePump.attachments1", "hasBeforePump=" + hasBeforePump + " " + Counters());
        R.Ok(tmpl != null && e != null && e.Card != null && ReferenceEquals(e.Card, tmpl) && e.Card.Id == Pe && e.Card.Name == PeName && tmpl.IsEnchantment && ReferenceEquals(tmpl, Enchantments.FindPrayCard(ctx)),
            "POS.basic.SOR26.attachedEnchantmentCardIsRealPoolEnchantmentTemplate(ReferenceEquals,IsEnchantment)", e == null || e.Card == null ? "e=null" : ("id=" + e.Card.Id + " name=" + e.Card.Name + " sameRefTmpl=" + ReferenceEquals(e.Card, tmpl)));
        R.Ok(u.Instance.ActiveEnchantments.Count == 1 && u.Instance.ActiveEffects.Count == 1 && ReferenceEquals(u.Instance.ActiveEnchantments[0], e) && eff != null && ReferenceEquals(u.Instance.ActiveEffects[0], eff) && eff.Enchantment != null && ReferenceEquals(eff.Enchantment, e)
            && ctx.EnchantmentsUsed == used0 + 1 && e.EnchantmentCardId == used0 && eff.EnchantmentCardId == used0,
            "POS.basic.SOR26.bothTablesOneEntry.linked.enchantmentsUsed+1.id==oldSeq", "AE=" + u.Instance.ActiveEnchantments.Count + " AF=" + u.Instance.ActiveEffects.Count + " used=" + used0 + "->" + ctx.EnchantmentsUsed + " seq=" + (e == null ? -1 : e.EnchantmentCardId));
        R.Ok(eff != null && eff.BuffType == 15 && eff.Trait == "pray" && eff.Source == "Aestred-Thurga" && ReferenceEquals(eff.ActingUnit, u) && ReferenceEquals(eff.EnchantmentCard, tmpl) && !eff.Used && !eff.Permanent && !eff.UntilEndOfTurn,
            "POS.basic.SOR26.effect{buffType15,trait pray,source carrier,acting carrier,unused,nonpermanent}", eff == null ? "null" : ("buffType=" + eff.BuffType + " trait=[" + (eff.Trait ?? "null") + "] source=[" + (eff.Source ?? "null") + "] actingSame=" + ReferenceEquals(eff.ActingUnit, u)));
        R.Ok(!Enchantments.HasAny(ally) && !Enchantments.HasAny(foe) && PeCount(ally) == 0 && PeCount(foe) == 0 && ally.Instance.ActiveEnchantments.Count == 0 && foe.Instance.ActiveEnchantments.Count == 0, "POS.basic.SOR26.onlyCarrierSelfAttached.allyAndEnemyUntouched", "allyAny=" + Enchantments.HasAny(ally) + " foeAny=" + Enchantments.HasAny(foe));
        R.Ok(u.Health == hp0 + 1 && ally.Health == aHp0 + 1 && foe.Health == fHp0, "POS.basic.SOR26.legacyVisiblePrayOpsStillRun(self6->7,ally3->4,foeUntouched)", "hp=" + hp0 + "->" + u.Health + " ally=" + aHp0 + "->" + ally.Health + " foe=" + fHp0 + "->" + foe.Health);
        R.Ok(u.Has("shield"), "POS.basic.SOR26.siblingTriggeredPray660OldPathStillGivesShieldToCarrier", "shield=" + u.Has("shield"));
        R.Ok(CountLogs(ctx, ev0, "附魔层：把「Pray Enchantment」挂到「Aestred-Thurga」身上") == 1 && LogIdx(ctx, ev0, "Aestred-Thurga 触发 PRAY") >= ev0 && LogIdx(ctx, ev0, "Give +1 Health to your units") >= ev0,
            "POS.basic.SOR26.nativeAttachLogOnce.plusLegacyTriggerLog", "attachLogs=" + CountLogs(ctx, ev0, "附魔层：把「Pray Enchantment」挂到「Aestred-Thurga」身上") + LogTail(ctx, ev0, 8));
        R.Ok(ctx.RandomNumbersIndex == r0 && ctx.EffectChain == 0 && ctx.ActionQueue.Count == 0, "POS.basic.SOR26.noOwnerRngDelta0.chain0.queueDrained", "rngDelta=" + (ctx.RandomNumbersIndex - r0) + " chain=" + ctx.EffectChain + " q=" + ctx.ActionQueue.Count);
        ResetMine();
    }

    static void PosAll23RealCards(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        int okCount = 0, variantsOk = 0, heroesOk = 0; string bad = "";
        for (int i = 0; i < ExpectedIds.Length; i++)
        {
            string id = ExpectedIds[i];
            var ctx = Ctx(pool, SeedBase + 100 + i); var card = Get(pool, id); var tmpl = ctx.FindEnchantmentTemplate(Pe); var u = PlaceReady(ctx, 0, 5, card);
            if (card == null || u == null || tmpl == null) { R.Ok(false, "POS.all23[" + (i + 1) + "].fixture." + id, "null"); continue; }
            int used0 = ctx.EnchantmentsUsed, ev0 = ctx.Events.Count;
            string alt = RuleCore.AlternativeActionKeyword(u);
            int code = RuleCore.UseAlternative(ctx, 0, 5, "pray");
            RuleCore.PumpActionQueues(ctx);
            var e = Enchantments.FindPray(u);
            bool ok = alt == "pray" && code == RuleCodes.OK && u.Prayed && u.Exhausted && Exec == i + 1 && AttachN == i + 1 && Already == 0 && Declined == 0 && Drift == 0
                && e != null && ReferenceEquals(e.Card, tmpl) && e.Card.Id == Pe && PeCount(u) == 1 && e.Effect != null && e.Effect.BuffType == 15 && e.Effect.Trait == "pray" && ReferenceEquals(e.Effect.ActingUnit, u)
                && ctx.EnchantmentsUsed == used0 + 1 && e.EnchantmentCardId == used0 && LogIdx(ctx, ev0, "Pray Enchantment") >= ev0;
            if (ok) { okCount++; if (ExpectedPos[i] == 14) variantsOk++; if (ExpectedCardType[i] == 10) heroesOk++; }
            else if (bad.Length == 0) bad = id + " code=" + code + " alt=" + (alt ?? "null") + " hasPE=" + (e != null) + " cnt=" + PeCount(u) + " used=" + used0 + "->" + ctx.EnchantmentsUsed + " " + Counters() + LogTail(ctx, ev0, 6);
            R.Ok(ok, "POS.all23[" + (i + 1) + "].realCard." + id + ".UseAlternative(pray).ownerExecOnce.attachPE.{buffType15,trait pray,sameTemplate}", ok ? ("AI=" + ExpectedAI[i] + " AEid=" + e.EnchantmentCardId + " seq=" + ctx.EnchantmentsUsed) : bad);
        }
        R.Ok(okCount == 23 && variantsOk == 4 && heroesOk == 4 && Exec == 23 && AttachN == 23 && Already == 0 && Declined == 0 && Drift == 0, "POS.all23.aggregate.exec23.attachments23.variants4.heroes4.noDrift", "ok=" + okCount + " variants=" + variantsOk + " heroes=" + heroesOk + " " + bad + " " + Counters());
        ResetMine();
    }

    static void PosActiveEntry(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        string[] ids = { "SOR26", "SOR4", "SOR2", "SOR67" };   // 真多行 active：部队 AI0 / PosVariant / 督军 AI1 / 三行 PosVariant
        int okCount = 0;
        for (int i = 0; i < ids.Length; i++)
        {
            string id = ids[i];
            var ctx = Ctx(pool, SeedBase + 300 + i); var card = Get(pool, id); var tmpl = ctx.FindEnchantmentTemplate(Pe);
            var u = PlaceReady(ctx, 0, 5, card); var foe = PlaceReady(ctx, 1, 3, Get(pool, "SOR5"));
            if (card == null || u == null || foe == null || tmpl == null) { R.Ok(false, "POS.active[" + id + "].fixture", "null"); continue; }
            int used0 = ctx.EnchantmentsUsed, ev0 = ctx.Events.Count;
            int code = RuleCore.UseActiveAbility(ctx, 0, 5, -1);
            RuleCore.PumpActionQueues(ctx);
            var e = Enchantments.FindPray(u);
            bool ok = code == RuleCodes.OK && u.Prayed && u.Exhausted && Exec == i + 1 && AttachN == i + 1 && Already == 0 && Declined == 0 && Drift == 0
                && e != null && ReferenceEquals(e.Card, tmpl) && e.Card.Id == Pe && PeCount(u) == 1 && e.Effect != null && e.Effect.BuffType == 15 && e.Effect.Trait == "pray" && ReferenceEquals(e.Effect.ActingUnit, u)
                && ctx.EnchantmentsUsed == used0 + 1 && LogIdx(ctx, ev0, "附魔层：把「Pray Enchantment」挂到") >= ev0 && u.Card.Id == id;
            if (ok) okCount++;
            R.Ok(ok, "POS.activeUseActiveAbility[" + id + "].ca462FireTrigger655.ownerAttachesPEOnce(previouslyMissingEntry)", "code=" + code + " prayed=" + u.Prayed + " hasPE=" + (e != null) + " cnt=" + PeCount(u) + " used=" + used0 + "->" + ctx.EnchantmentsUsed + " " + Counters() + (ok ? "" : LogTail(ctx, ev0, 8)));
        }
        R.Ok(okCount == 4 && Exec == 4 && AttachN == 4 && Already == 0 && Declined == 0 && Drift == 0, "POS.active.aggregate.exec4.attachments4.eachAttachedExactlyOnce", "ok=" + okCount + " " + Counters());
        // 负边界：旧 active 入口在到达 ca462 之前就拒（SOR1 无合法目标）⇒ owner 不被调、零计数、零 PE、状态不变
        ResetMine();
        var nctx = Ctx(pool, SeedBase + 310); var nsor1 = Get(pool, "SOR1"); var nu = PlaceReady(nctx, 0, 5, nsor1); var nfoe = PlaceReady(nctx, 1, 3, Get(pool, "SOR5"));
        if (nu != null)
        {
            int ncode = RuleCore.UseActiveAbility(nctx, 0, 5, -1);
            R.Ok(ncode != RuleCodes.OK && Exec == 0 && AttachN == 0 && Already == 0 && Declined == 0 && Drift == 0 && !uOrNullHasPe(nu) && !nu.Prayed && !nu.Exhausted, "NEG.activeEarlyReject.SOR1.noTarget.rejectedBeforeCa462.ownerNotCalled.zeroCounters.noPE", "code=" + ncode + " prayed=" + nu.Prayed + " exhausted=" + nu.Exhausted + " " + Counters());
        }
        else R.Ok(false, "NEG.activeEarlyReject.fixture", "null");
        ResetMine();
    }
    static bool uOrNullHasPe(UnitState u) { return u != null && (Enchantments.HasAny(u) || PeCount(u) != 0); }

    // ==================================================================================================
    //  NEG
    // ==================================================================================================
    static void NegSyntheticLegacy(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        // 与 RuleEngineTest_EngineX13 同形状的合成祈祷卡：非白名单 ⇒ 旧 AttachPray 路径原样（含幂等/流水号）。
        var prayer = new CardDef("FX13Prayer", "FX13Prayer", "unit", "Pray: Gain Shield", "common", "Test", 2, 1, 6, 0, new[] { "Pray" }, subtype: "Infantry");
        var ctx = Ctx(pool, SeedBase + 400); var u = PlaceReady(ctx, 0, 2, prayer);
        if (u == null) { R.Ok(false, "NEG.synthetic.fixture", "null"); return; }
        string alt = RuleCore.AlternativeActionKeyword(u);
        int used0 = ctx.EnchantmentsUsed;
        int c1 = RuleCore.UseAlternative(ctx, 0, 2, "pray"); RuleCore.PumpActionQueues(ctx);
        var e1 = Enchantments.FindPray(u);
        R.Ok(alt == "pray" && c1 == RuleCodes.OK && Exec == 0 && AttachN == 0 && Already == 0 && Declined == 0 && Drift == 0 && e1 != null && e1.Card != null && e1.Card.Id == Pe && PeCount(u) == 1 && ctx.EnchantmentsUsed == used0 + 1 && u.Has("shield") && e1.Effect != null && e1.Effect.BuffType == 15,
            "NEG.syntheticNonWhitelist.FX13Prayer.legacyAttachPrayOnce.ownerAllZero.oldOpsShield", "alt=" + (alt ?? "null") + " code=" + c1 + " used=" + used0 + "->" + ctx.EnchantmentsUsed + " shield=" + u.Has("shield") + " " + Counters());
        int used1 = ctx.EnchantmentsUsed; var e1Ref = e1;
        u.Exhausted = false;   // 人为给第二次行动（摘除前再祈祷）
        int c2 = RuleCore.UseAlternative(ctx, 0, 2, "pray"); RuleCore.PumpActionQueues(ctx);
        var e2 = Enchantments.FindPray(u);
        R.Ok(c2 == RuleCodes.OK && Exec == 0 && AttachN == 0 && Already == 0 && Declined == 0 && Drift == 0 && e2 != null && ReferenceEquals(e1Ref, e2) && PeCount(u) == 1 && u.Instance.ActiveEnchantments.Count == 1 && ctx.EnchantmentsUsed == used1 && u.Has("shield"),
            "NEG.syntheticNonWhitelist.secondPray.legacyIdempotent.sameEntry.onePE.usedUnchanged.ownerStillZero", "code=" + c2 + " sameEntry=" + ReferenceEquals(e1Ref, e2) + " cnt=" + PeCount(u) + " used=" + used1 + "->" + ctx.EnchantmentsUsed + " " + Counters());
        ResetMine();
    }

    static void NegTemplateGates(OwnerAssertReporter R, List<CardDef> pool)
    {
        // ① 模板缺失：owner Drift 零执行零挂载；旧路（UseAlternative 动作经济 + 可见 ops）原样继续，只是旧 AttachPray 自己找不到模板不挂。
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 410);
            ctx.CardPool = new List<CardDef>();
            ctx.EnchantmentTemplates = new List<CardDef>();
            var card = Get(pool, "SOR26"); var u = PlaceReady(ctx, 0, 5, card); var ally = PlaceReady(ctx, 0, 6, Get(pool, "SOR5"));
            if (u == null || ally == null) { R.Ok(false, "NEG.templateMissing.fixture", "null"); return; }
            int used0 = ctx.EnchantmentsUsed, hp0 = u.Health, a0 = ally.Health, ev0 = ctx.Events.Count;
            int code = RuleCore.UseAlternative(ctx, 0, 5, "pray"); RuleCore.PumpActionQueues(ctx);
            R.Ok(code == RuleCodes.OK && Drift == 1 && Exec == 0 && AttachN == 0 && Already == 0 && Declined == 0 && !Enchantments.HasAny(u) && PeCount(u) == 0 && ctx.EnchantmentsUsed == used0 && u.Prayed && u.Exhausted,
                "NEG.templateMissing.ownerDrift1.zeroExec.noPE.usedUnchanged.oldActionStillSpent", "code=" + code + " prayed=" + u.Prayed + " exhausted=" + u.Exhausted + " " + Counters());
            R.Ok(u.Health == hp0 + 1 && ally.Health == a0 + 1 && LogIdx(ctx, ev0, "找不到「Pray Enchantment」") >= ev0 && LogIdx(ctx, ev0, "触发 PRAY") >= ev0,
                "NEG.templateMissing.legacyVisibleOpsStillRun(+1hp carrier&ally).nativeMissingTemplateLog", "hp=" + hp0 + "->" + u.Health + " ally=" + a0 + "->" + ally.Health + LogTail(ctx, ev0, 8));
        }
        ResetMine();
        // ② 仅按名字兜底的假附魔占名：FindEnchantmentTemplate(真id) 拿得到真模板，但 FindPrayCard(ctx) 会返回池里那张同名假卡 ⇒ owner 拒绝（不伪造成真 PE 挂上）；旧 AttachPray 原样挂假卡（继承旧行为，由 Drift 出声）。
        {
            var ctx = Ctx(pool, SeedBase + 411);
            var realTmpl = ctx.FindEnchantmentTemplate(Pe);
            var fake = new CardDef("B486_FAKE_PE", PeName, "enchantment", "", "common", "Test", 0, 0, 0, 0, null, fromOriginalPool: false);
            ctx.CardPool = new List<CardDef> { fake };
            var card = Get(pool, "SOR26"); var u = PlaceReady(ctx, 0, 5, card);
            if (realTmpl == null || u == null) { R.Ok(false, "NEG.templateByNameFallback.fixture", "null"); return; }
            bool will = RuleCore.StructuredPray655WillHandleForTest(ctx, u);
            var viaAttach = Enchantments.FindPrayCard(ctx);
            int used0 = ctx.EnchantmentsUsed, ev0 = ctx.Events.Count;
            int code = RuleCore.UseAlternative(ctx, 0, 5, "pray"); RuleCore.PumpActionQueues(ctx);
            R.Ok(ReferenceEquals(viaAttach, fake) && !ReferenceEquals(viaAttach, realTmpl) && !will && Drift == 1 && Exec == 0 && AttachN == 0 && Already == 0 && Declined == 0,
                "NEG.templateNameFallbackOnly.FindPrayCardPointsToFakeByName.notHandled.ownerDrift1.zeroCounters", "will=" + will + " sameReal=" + ReferenceEquals(viaAttach, realTmpl) + " sameFake=" + ReferenceEquals(viaAttach, fake) + " " + Counters());
            R.Ok(code == RuleCodes.OK && Enchantments.FindPray(u) == null && u.Instance.ActiveEnchantments.Count == 1 && u.Instance.ActiveEnchantments[0] != null && ReferenceEquals(u.Instance.ActiveEnchantments[0].Card, fake) && ctx.EnchantmentsUsed == used0 + 1 && u.Prayed,
                "NEG.templateNameFallbackOnly.legacyAttachPrayStillAttachedByItsOwnNameFallback(fake).ownerDidNotAttachPE", "code=" + code + " AE=" + u.Instance.ActiveEnchantments.Count + " used=" + used0 + "->" + ctx.EnchantmentsUsed + LogTail(ctx, ev0, 6));
        }
        ResetMine();
    }

    // ==================================================================================================
    //  EDGE
    // ==================================================================================================
    static void EdgeRepeatAndOtherRoutes(OwnerAssertReporter R, List<CardDef> pool)
    {
        // ① 同卡摘除前重复祈祷：走既有 AttachPray ⇒ 继承旧幂等；旧可见 ops 每次都跑。
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 500); var u = PlaceReady(ctx, 0, 5, Get(pool, "SOR26"));
            if (u == null) { R.Ok(false, "EDGE.repeat.fixture", "null"); return; }
            int used0 = ctx.EnchantmentsUsed;
            int c1 = RuleCore.UseAlternative(ctx, 0, 5, "pray"); RuleCore.PumpActionQueues(ctx);
            var e1 = Enchantments.FindPray(u); int used1 = ctx.EnchantmentsUsed, hp1 = u.Health;
            u.Exhausted = false;   // 人为重置行动经济，模拟额外行动边界（非本 owner 设计）
            int c2 = RuleCore.UseAlternative(ctx, 0, 5, "pray"); RuleCore.PumpActionQueues(ctx);
            var e2 = Enchantments.FindPray(u);
            R.Ok(c1 == RuleCodes.OK && c2 == RuleCodes.OK && Exec == 2 && AttachN == 1 && Already == 1 && Declined == 0 && Drift == 0 && e1 != null && e2 != null && ReferenceEquals(e1, e2) && ReferenceEquals(e1, u.Instance.ActiveEnchantments[0])
                && PeCount(u) == 1 && u.Instance.ActiveEnchantments.Count == 1 && u.Instance.ActiveEffects.Count == 1 && ctx.EnchantmentsUsed == used1 && used1 == used0 + 1 && e2.EnchantmentCardId == used0,
                "EDGE.repeatPrayBeforeRemoval.ownerSeesExisting.onePE.exec2.attachments1.alreadyPresent1.seqUnchanged(inheritedAttachPrayIdempotence)", "c1=" + c1 + " c2=" + c2 + " sameEntry=" + ReferenceEquals(e1, e2) + " used=" + used0 + "->" + used1 + "->" + ctx.EnchantmentsUsed + " AE=" + u.Instance.ActiveEnchantments.Count + " " + Counters());
            R.Ok(u.Health == hp1 + 1 && CountLogs(ctx, 0, "附魔层：把「Pray Enchantment」挂到「Aestred-Thurga」身上") == 1, "EDGE.repeatPray.legacyVisibleOpsRunAgain(hp+1 second time).nativeAttachLogStillOnlyOnce", "hp=" + hp1 + "->" + u.Health + " attachLogs=" + CountLogs(ctx, 0, "附魔层：把「Pray Enchantment」挂到「Aestred-Thurga」身上"));
        }
        ResetMine();
        // ② 白名单卡上的非 pray 关键词事件：owner 零计数零挂载。
        {
            var ctx = Ctx(pool, SeedBase + 501); var u = PlaceReady(ctx, 0, 5, Get(pool, "SOR26"));
            if (u != null)
            {
                bool fired = RuleCore.FireTriggerAtForTest(ctx, u, "rally", 0, 5);
                RuleCore.PumpActionQueues(ctx);
                R.Ok(Exec == 0 && AttachN == 0 && Already == 0 && Declined == 0 && Drift == 0 && !Enchantments.HasAny(u) && PeCount(u) == 0, "EDGE.otherKeywordOnWhitelistedUnit.rally.ownerZero.noPE", "fired=" + fired + " " + Counters());
            }
            else R.Ok(false, "EDGE.otherKeyword.fixture", "null");
        }
        ResetMine();
        // ③ opsOverride 路（按数值派发的显式正文）不归挂载 owner：不认领、不挂、不计数。
        {
            var ctx = Ctx(pool, SeedBase + 502); var u = PlaceReady(ctx, 0, 5, Get(pool, "SOR26"));
            if (u != null)
            {
                var ops = new List<EffectOp>();
                bool fired = RuleCore.FireTriggerAtWithOverrideForTest(ctx, u, "pray", 0, 5, ops);
                RuleCore.PumpActionQueues(ctx);
                R.Ok(Exec == 0 && AttachN == 0 && Already == 0 && Declined == 0 && Drift == 0 && !Enchantments.HasAny(u) && PeCount(u) == 0, "EDGE.fireTriggerAtWithOpsOverride.pray.notClaimedByOwner.noPE.zeroCounters", "fired=" + fired + " " + Counters());
            }
            else R.Ok(false, "EDGE.opsOverride.fixture", "null");
        }
        ResetMine();
    }

    // ==================================================================================================
    //  DRIFT.truth
    // ==================================================================================================
    static void DriftTruthMatrix(OwnerAssertReporter R, List<CardDef> pool, string id, string label)
    {
        var card = Get(pool, id);
        if (card == null) { R.Ok(false, "DRIFT.truthMatrix." + label + ".fixture", "card missing"); return; }
        ResetMine();
        int before = Drift;
        var bad = OwnerDriftMatrix.Run(id, delegate { return RuleCore.StructuredPray655OwnsForTest(card); });
        int drifts = Drift - before;
        R.Ok(bad != null && bad.Count == 0 && drifts > 0, "DRIFT.truthMatrix." + label + ".everyLeafMutationRejected(wholeCard34RowsCanonical)", "bad=" + (bad == null ? -1 : bad.Count) + " " + OwnerDriftMatrix.Join(bad) + " leafCasesRejected=" + drifts);
        ResetMine();
        bool restored = RuleCore.StructuredPray655OwnsForTest(card);
        R.Ok(restored && Exec == 0 && AttachN == 0 && Already == 0 && Declined == 0 && Drift == 0, "DRIFT.truthMatrix." + label + ".restored.ownedAgain.zeroCounters", "restored=" + restored + " " + Counters());
    }

    static void DriftTruthCase(OwnerAssertReporter R, List<CardDef> pool, string originalTruth, string cardId, string what, Action<CardAbilitiesTruth.CardDto> mutate, int seed)
    {
        bool mutated = false, clean = true; string thrown = ""; bool owns = true; int driftAfterProbe = 0; bool fallback = false; string detail = "";
        try
        {
            var tc = CardAbilitiesTruth.Find(cardId);
            if (tc == null) { R.Ok(false, "DRIFT.truth[" + what + "].fixture", "truth missing " + cardId); return; }
            mutate(tc); mutated = true;
            ResetMine();
            var card = Get(pool, cardId);
            owns = card != null && RuleCore.StructuredPray655OwnsForTest(card);
            driftAfterProbe = Drift;
            try
            {
                var ctx = Ctx(pool, seed); var u = PlaceReady(ctx, 0, 5, card); var ally = PlaceReady(ctx, 0, 6, Get(pool, "SOR5"));
                int used0 = ctx.EnchantmentsUsed, hp0 = u == null ? -1 : u.Health, a0 = ally == null ? -1 : ally.Health;
                int code = RuleCore.UseAlternative(ctx, 0, 5, "pray"); RuleCore.PumpActionQueues(ctx);
                var e = Enchantments.FindPray(u);
                bool peOk = e != null && e.Card != null && e.Card.Id == Pe && PeCount(u) == 1 && ctx.EnchantmentsUsed == used0 + 1 && u.Prayed && u.Exhausted;
                bool oldOpsOk = cardId == "SOR26" ? (u.Health == hp0 + 1 && ally != null && ally.Health == a0 + 1 && u.Has("shield")) : true;   // 旧正文 ops + 兄弟 t660 仍走旧路
                bool hookDrift = Drift >= driftAfterProbe + 1;
                fallback = code == RuleCodes.OK && peOk && oldOpsOk && hookDrift;
                detail = "code=" + code + " peOk=" + peOk + " oldOpsOk=" + oldOpsOk + " hookDrift=" + hookDrift + " used=" + used0 + "->" + ctx.EnchantmentsUsed + " hp=" + hp0 + "->" + (u == null ? -9 : u.Health) + " ally=" + a0 + "->" + (ally == null ? -9 : ally.Health) + " " + Counters() + LogTail(ctx, 0, 6);
            }
            catch (Exception e) { clean = false; thrown = " [entry threw " + e.GetType().Name + ": " + e.Message + "]"; }
            bool zero = Exec == 0 && AttachN == 0 && Already == 0 && Declined == 0;
            R.Ok(mutated && !owns && driftAfterProbe >= 1 && zero && clean && fallback,
                "DRIFT.truth[" + what + "].notOwned.driftRecorded.ownerCounters0.legacyAttachPrayFallbackOnce(oldOpsStillRun)", "mutated=" + mutated + " owns=" + owns + " driftAfterProbe=" + driftAfterProbe + " clean=" + clean + " zero=" + zero + " fallback=" + fallback + " " + detail + thrown);
        }
        catch (Exception e) { R.Ok(false, "DRIFT.truth[" + what + "].exception", e.GetType().Name + ": " + e.Message); }
        finally { if (!string.IsNullOrEmpty(originalTruth)) { try { CardAbilitiesTruth.InstallFromJson(originalTruth); } catch { } } }
    }

    static void SectionTruthDrift(OwnerAssertReporter R, List<CardDef> pool, string originalTruth)
    {
        DriftTruthMatrix(R, pool, "SOR26", "SOR26.unitAI0.sibling660Row");
        DriftTruthMatrix(R, pool, "SOR4", "SOR4.posVariant.sibling605Row");
        DriftTruthMatrix(R, pool, "SOR29", "SOR29.dirtySibling180.secondDirtyBuffRow");
        DriftTruthMatrix(R, pool, "SOR67", "SOR67.posVariant.threeRows");
        DriftTruthMatrix(R, pool, "SOR1", "SOR1.heroAI1.talent46Row");

        int seed = SeedBase + 600;
        DriftTruthCase(R, pool, originalTruth, "SOR26", "SOR26.buff.buffType15→12", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[0].logic[0].buff.buffType = 12; }, ++seed);
        DriftTruthCase(R, pool, originalTruth, "SOR26", "SOR26.buff.trait1185→1184", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[0].logic[0].buff.trait = 1184; }, ++seed);
        DriftTruthCase(R, pool, originalTruth, "SOR26", "SOR26.buff.enchantment.m_PathID+1(wrong template token)", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[0].logic[0].buff.enchantment.m_PathID = 1528516720421242597L + 1; }, ++seed);
        DriftTruthCase(R, pool, originalTruth, "SOR26", "SOR26.buff.enchantment.m_FileID0→1", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[0].logic[0].buff.enchantment.m_FileID = 1; }, ++seed);
        DriftTruthCase(R, pool, originalTruth, "SOR26", "SOR26.buff.untilEndOfTurn0→1(dormant timing drift)", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[0].logic[0].buff.untilEndOfTurn = 1; }, ++seed);
        DriftTruthCase(R, pool, originalTruth, "SOR26", "SOR26.summon.unitsToSummon[0]→GOF66(dormant summon drift)", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[0].logic[0].summon.unitsToSummon[0] = "GOF66"; }, ++seed);
        DriftTruthCase(R, pool, originalTruth, "SOR26", "SOR26.targetCriteria.targetsAffected20→10", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[0].logic[0].targetCriteria.targetsAffected = 10; }, ++seed);
        DriftTruthCase(R, pool, originalTruth, "SOR26", "SOR26.chosenAbility40→30", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[0].logic[0].chosenAbility = 30; }, ++seed);
        DriftTruthCase(R, pool, originalTruth, "SOR26", "SOR26.damage injected(damage1/1)", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[0].logic[0].damage = new CardAbilitiesTruth.DamageDto { minDamage = 1, maxDamage = 1 }; }, ++seed);
        DriftTruthCase(R, pool, originalTruth, "SOR26", "SOR26.priority0→1(canon drift)", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[0].priority = 1; }, ++seed);
        DriftTruthCase(R, pool, originalTruth, "SOR26", "SOR26.truthName changed(top-level name drift)", delegate (CardAbilitiesTruth.CardDto t) { t.name = "Aestred-Thurga X"; }, ++seed);
        DriftTruthCase(R, pool, originalTruth, "SOR26", "SOR26.hasAlternativeAbility0→1(top-level explicit drift)", delegate (CardAbilitiesTruth.CardDto t) { t.hasAlternativeAbility = 1; }, ++seed);
        DriftTruthCase(R, pool, originalTruth, "SOR26", "SOR26.cardTraits pray removed(explicit static trait drift)", delegate (CardAbilitiesTruth.CardDto t) { t.cardTraits = new CardAbilitiesTruth.CardTraitDto[0]; }, ++seed);
        DriftTruthCase(R, pool, originalTruth, "SOR26", "SOR26.abilities appended second trigger655(extra ability)", delegate (CardAbilitiesTruth.CardDto t) { var arr = new CardAbilitiesTruth.AbilityDto[t.abilities.Length + 1]; Array.Copy(t.abilities, arr, t.abilities.Length); arr[t.abilities.Length] = new CardAbilitiesTruth.AbilityDto { trigger = 655, logic = new[] { new CardAbilitiesTruth.LogicDto { chosenAbility = 40 } } }; t.abilities = arr; }, ++seed);
        DriftTruthCase(R, pool, originalTruth, "SOR26", "SOR26.logic duplicated(2x same row)", delegate (CardAbilitiesTruth.CardDto t) { var l = t.abilities[0].logic[0]; t.abilities[0].logic = new[] { l, l }; }, ++seed);
        DriftTruthCase(R, pool, originalTruth, "SOR26", "SOR26.sibling ab1.logic[0].buff.trait80→81(triggeredPray sibling drift)", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[1].logic[0].buff.trait = 81; }, ++seed);
        DriftTruthCase(R, pool, originalTruth, "SOR29", "SOR29.sibling ab1.logic[0].manaBuff.manaAmount1→2(dirty trigger180 sibling drift)", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[1].logic[0].manaBuff.manaAmount = 2; }, ++seed);
        DriftTruthCase(R, pool, originalTruth, "SOR67", "SOR67.sibling ab2.logic[0].buff.healthChange1→2(third row drift)", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[2].logic[0].buff.healthChange = 2; }, ++seed);
        DriftTruthCase(R, pool, originalTruth, "SOR4", "SOR4.posVariant.createAtPos14→15(dormant landing drift)", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[0].logic[0].summon.createAtPos = 15; }, ++seed);
        DriftTruthCase(R, pool, originalTruth, "SOR4", "SOR4.posVariant.moveToPos14→13(dormant landing drift)", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[0].logic[0].summon.moveToPos = 13; }, ++seed);
        DriftTruthCase(R, pool, originalTruth, "SOR1", "SOR1.hero sibling ab0.logic[0].chosenAbility100→101(talent46 drift)", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[0].logic[0].chosenAbility = 101; }, ++seed);

        ResetMine();
        bool back = true; string miss = "";
        for (int i = 0; i < ExpectedIds.Length; i++) { var c = Get(pool, ExpectedIds[i]); if (c == null || !RuleCore.StructuredPray655OwnsForTest(c)) { back = false; miss += ExpectedIds[i] + ","; } }
        R.Ok(back && Drift == 0 && Exec == 0 && AttachN == 0 && Already == 0 && Declined == 0, "DRIFT.truth.restored.all23OwnedAgain.zeroCounters", "back=" + back + " miss=" + miss + " " + Counters());
        ResetMine();
    }

    // ==================================================================================================
    //  DRIFT.runtime（OwnerRuntimeDriftKit.RunFields：逐字段突变 → 真祈祷入口 → 不认领/Drift/零 owner 计数/旧 AttachPray 恰挂一次）
    // ==================================================================================================
    /// <summary>改一个运行期投影字段 → 探针不认领且 Drift+1 → 真 UseAlternative(pray)：本 owner 计数全 0，旧 AttachPray 恰挂 PE 一次（旧可见 ops 照跑）→ 还原字段。</summary>
    static void CheckRuntimeDrift(OwnerAssertReporter R, List<CardDef> pool, string label, Action apply, Action restore, int seed, string cardId)
    {
        bool owns = true, clean = true; int driftAfterProbe = 0; string thrown = ""; bool fallback = false; string detail = "";
        try
        {
            ResetMine();
            var card = Get(pool, cardId);
            if (card == null) { R.Ok(false, "DRIFT.runtime[" + label + "].fixture", "card missing " + cardId); return; }
            apply();
            owns = RuleCore.StructuredPray655OwnsForTest(card);
            driftAfterProbe = Drift;
            try
            {
                var ctx = Ctx(pool, seed); var tmpl = ctx.FindEnchantmentTemplate(Pe); var u = PlaceReady(ctx, 0, 5, card);
                int used0 = ctx.EnchantmentsUsed, ev0 = ctx.Events.Count;
                int code = RuleCore.UseAlternative(ctx, 0, 5, "pray"); RuleCore.PumpActionQueues(ctx);
                var e = Enchantments.FindPray(u);
                bool peOk = e != null && e.Card != null && ReferenceEquals(e.Card, tmpl) && PeCount(u) == 1 && ctx.EnchantmentsUsed == used0 + 1 && u.Prayed && u.Exhausted;
                bool oldLog = CountLogs(ctx, ev0, "附魔层：把「Pray Enchantment」挂到") == 1;
                bool hookDrift = Drift >= driftAfterProbe + 1;
                fallback = code == RuleCodes.OK && peOk && oldLog && hookDrift;
                detail = "code=" + code + " peOk=" + peOk + " oldLog=" + oldLog + " hookDrift=" + hookDrift + " used=" + used0 + "->" + ctx.EnchantmentsUsed + " AE=" + (u == null || u.Instance == null ? -1 : u.Instance.ActiveEnchantments.Count) + " " + Counters() + (fallback ? "" : LogTail(ctx, ev0, 6));
            }
            catch (Exception e) { clean = false; thrown = " [entry threw " + e.GetType().Name + ": " + e.Message + "]"; }
            bool zero = Exec == 0 && AttachN == 0 && Already == 0 && Declined == 0;
            R.Ok(!owns && driftAfterProbe >= 1 && zero && clean && fallback,
                "DRIFT.runtime[" + label + "].notClaimed.driftRecorded.ownerCounters0.legacyAttachPrayFallbackOnce(PE attached by old path)", "owns=" + owns + " driftAfterProbe=" + driftAfterProbe + " clean=" + clean + " zero=" + zero + " fallback=" + fallback + " " + detail + thrown);
        }
        catch (Exception e) { R.Ok(false, "DRIFT.runtime[" + label + "].exception", e.GetType().Name + ": " + e.Message); }
        finally
        {
            try { restore(); } catch { R.Ok(false, "DRIFT.runtime[" + label + "].restoreFailed", ""); }
            ResetMine();
        }
    }

    static void RunRuntimeFields(OwnerAssertReporter R, List<CardDef> pool, string group, object target, string[] skipNames, int seed, string cardId)
    {
        if (target == null) { R.Ok(false, "DRIFT.runtime[" + group + "].fixtureNull", ""); return; }
        int idx = 0;
        int cases = OwnerRuntimeDriftKit.RunFields(target, group, skipNames, delegate (string label, Action apply, Action restore) { CheckRuntimeDrift(R, pool, label, apply, restore, seed + idx, cardId); idx++; });
        R.Ok(cases > 0 && cases == idx, "DRIFT.runtime[" + group + "].matrixCoverage.cases>0(card=" + cardId + ")", "cases=" + cases);
    }

    static void CheckPayloadProbe(OwnerAssertReporter R, string name, CardDef c26, Action apply, Action restore)
    {
        ResetMine();
        try
        {
            apply();
            bool owns = RuleCore.StructuredPray655OwnsForTest(c26);
            R.Ok(!owns && Drift >= 1 && Exec == 0 && AttachN == 0 && Already == 0 && Declined == 0, "DRIFT.runtime[" + name + "].notClaimed.driftRecorded.zeroOwnerCounters", "owns=" + owns + " " + Counters());
        }
        catch (Exception e) { R.Ok(false, "DRIFT.runtime[" + name + "].exception", e.GetType().Name + ": " + e.Message); }
        finally { try { restore(); } catch { R.Ok(false, "DRIFT.runtime[" + name + "].restoreFailed", ""); } ResetMine(); }
    }

    static void SectionRuntimeDrift(OwnerAssertReporter R, List<CardDef> pool)
    {
        var c26 = Get(pool, "SOR26"); var c4 = Get(pool, "SOR4");
        if (c26 == null || c4 == null) { R.Ok(false, "DRIFT.runtime.fixture.cards", "SOR26/SOR4 missing"); return; }
        int seed = SeedBase + 700;

        // 1) SOR26 trigger row：逐字段（Ta/Fm/Mult 是普通卡 mapper 未填的 -1 哨兵，⛔ 不读作语义 ⇒ 跳过；另由 probe 断言它们原值 -1）
        var rowsOrig = c26.TriggerAbilityIndices;
        if (rowsOrig == null || rowsOrig.Length != 2 || rowsOrig[0] == null) { R.Ok(false, "DRIFT.runtime.fixture.SOR26rows", "missing"); return; }
        RunRuntimeFields(R, pool, "SOR26.triggerAbilityIndices[0]", rowsOrig[0], new[] { "Ta", "Fm", "Mult" }, seed += 10, "SOR26");

        // 2) SOR26 logic target criteria CountSetSpec 全字段（PlayerTurn/TargetsAffected/各 filter/两数组）
        var crit = c26.AbilityTargetCriteriaAt(0, 0);
        RunRuntimeFields(R, pool, "SOR26.abilityTargetCriteria(0,0)", crit, null, seed += 10, "SOR26");

        // 3) SOR26 abilityDamage(0,0) 全字段
        var dmg = c26.AbilityDamageAt(0, 0);
        RunRuntimeFields(R, pool, "SOR26.abilityDamage(0,0)", dmg, null, seed += 10, "SOR26");

        // 4) SOR26 abilityBuffs[claimed] 全字段（跳过 handBuff 专用哨兵 PlayersAffected/LimitedUses/NumberOfUses/Criteria；at=buffEffect 行不读）
        CardDatabase.AbilityBuffSpec b26 = null; var buffs26 = CardDatabase.AbilityBuffsOf(c26);
        if (buffs26 != null) foreach (var b in buffs26) if (b != null && b.Ab == 0 && b.Lg == 0 && !b.IsHandBuff) { b26 = b; break; }
        RunRuntimeFields(R, pool, "SOR26.abilityBuffs[claimed ab0lg0]", b26, new[] { "PlayersAffected", "LimitedUses", "NumberOfUses", "Criteria" }, seed += 10, "SOR26");

        // 5) SOR26 abilitySummon(0,0) 全字段（Canon19 cap/mv=0 期望；只核休眠形状，不改执行）
        var sm26 = c26.AbilitySummonAt(0, 0);
        RunRuntimeFields(R, pool, "SOR26.abilitySummon(0,0).canon19", sm26, null, seed += 10, "SOR26");

        // 6) SOR4 (PosVariant) abilitySummon(0,0) 全字段（cap/mv=14 期望）
        var sm4 = c4.AbilitySummonAt(0, 0);
        RunRuntimeFields(R, pool, "SOR4.abilitySummon(0,0).posVariant14", sm4, null, seed += 10, "SOR4");

        // 7) 正载荷注入（公开 Attach 口 / 私有 list）→ 不认领 + Drift；还原原数组/原列表
        var origHeal = PrivField<CardDef.AbilityHealSpec[]>(c26, "_abilityHeals");
        CheckPayloadProbe(R, "payload.SOR26.abilityHealPositive(min1)", c26,
            delegate { c26.AttachAbilityHeal(new[] { new CardDef.AbilityHealSpec { Ab = 0, Lg = 0, Min = 1, Max = 1, ValueOptions = 0 } }); },
            delegate { c26.AttachAbilityHeal(origHeal); });
        var origMana = PrivField<CardDef.AbilityManaBuffSpec[]>(c26, "_abilityManaBuffs");
        CheckPayloadProbe(R, "payload.SOR26.abilityManaPositive(faithMana1)", c26,
            delegate { c26.AttachAbilityManaBuff(new[] { new CardDef.AbilityManaBuffSpec { Ab = 0, Lg = 0, FaithMana = 1 } }); },
            delegate { c26.AttachAbilityManaBuff(origMana); });
        var origMut = PrivField<CardDef.AbilityMutationSpec[]>(c26, "_abilityMutations");
        CheckPayloadProbe(R, "payload.SOR26.abilityMutationPositive(type10)", c26,
            delegate { c26.AttachAbilityMutations(new[] { new CardDef.AbilityMutationSpec { Ab = 0, Lg = 0, MutationType = 10 } }); },
            delegate { c26.AttachAbilityMutations(origMut); });
        var conds = PrivField<List<CardDef.ConditionSpec>>(c26, "_conditions");
        if (conds != null)
        {
            int c0 = conds.Count;
            CheckPayloadProbe(R, "payload.SOR26.unitConditionsExtraRow(cond220)", c26,
                delegate { conds.Add(new CardDef.ConditionSpec { Ability = 0, Logic = 0, Role = "target", Condition = 220, Exclude = false }); },
                delegate { while (conds.Count > c0) conds.RemoveAt(conds.Count - 1); });
        }
        else R.Ok(false, "DRIFT.runtime.payload.SOR26._conditions.fixture", "private list not found");

        // 8) 运行期卡面对象/EnchantTrait 漂移：手工假件（同 id、形态不符）只探针不认领 + Drift；零执行计数。真实卡 EnchantTrait 用公开 AttachEnchantTrait 临时改再还原。
        string[] badLabels = { "cost99", "nameChanged", "factionTest", "rarityCommon", "typeTactic", "SOR24truthNameAsRuntimeName", "SOR37truthNameAsRuntimeName", "SOR1heroAsUnit" };
        CardDef[] badCards =
        {
            new CardDef("SOR26", "Aestred-Thurga", "unit", "", "legendary", "Sororitas", 99, 5, 6, 4),
            new CardDef("SOR26", "Wrong Name", "unit", "", "rare", "Sororitas", 5, 5, 6, 4, null, subtype: "Infantry"),
            new CardDef("SOR26", "Aestred-Thurga", "unit", "", "legendary", "Test", 5, 5, 6, 4),
            new CardDef("SOR26", "Aestred-Thurga", "unit", "", "common", "Sororitas", 5, 5, 6, 4),
            new CardDef("SOR26", "Aestred-Thurga", "tactic", "", "legendary", "Sororitas", 5, 0, 0, 0),
            new CardDef("SOR24", "Simulacrum Imperialis", "unit", "", "epic", "Sororitas", 5, 5, 5, 3),
            new CardDef("SOR37", "Triumph of Saint Katherine", "unit", "", "legendary", "Sororitas", 9, 7, 9, 5),
            new CardDef("SOR1", "Erika Luminas", "unit", "", "rare", "Sororitas", 2, 2, 25, 2),
        };
        for (int i = 0; i < badCards.Length; i++)
        {
            ResetMine();
            bool owns = RuleCore.StructuredPray655OwnsForTest(badCards[i]);
            R.Ok(!owns && Drift >= 1 && Exec == 0 && AttachN == 0 && Already == 0 && Declined == 0, "DRIFT.runtime.card[" + badLabels[i] + "].notOwned.driftRecorded.zeroOwnerCounters", "owns=" + owns + " " + Counters());
        }
        ResetMine();
        string origTrait = c26.EnchantTrait;
        try
        {
            c26.AttachEnchantTrait("");
            bool owns = RuleCore.StructuredPray655OwnsForTest(c26);
            R.Ok(!owns && Drift >= 1 && Exec == 0 && AttachN == 0, "DRIFT.runtime.card.SOR26.enchantTraitChangedEmpty.notOwned.driftRecorded.zeroOwnerCounters", "owns=" + owns + " trait=[" + c26.EnchantTrait + "] " + Counters());
        }
        finally { c26.AttachEnchantTrait(origTrait); ResetMine(); }

        // 9) 全部还原后 SOR26/SOR4 仍被认领且真祈祷恢复 owner 执行一次
        ResetMine();
        bool back26 = RuleCore.StructuredPray655OwnsForTest(c26), back4 = RuleCore.StructuredPray655OwnsForTest(c4);
        var ctx2 = Ctx(pool, SeedBase + 798); var u2 = PlaceReady(ctx2, 0, 5, c26); var tmpl2 = ctx2.FindEnchantmentTemplate(Pe);
        int h0b = u2 == null ? -1 : u2.Health; string alt2 = u2 == null ? null : RuleCore.AlternativeActionKeyword(u2);
        int code2 = u2 == null ? -99 : RuleCore.UseAlternative(ctx2, 0, 5, "pray"); RuleCore.PumpActionQueues(ctx2);
        var e2 = u2 == null ? null : Enchantments.FindPray(u2);
        R.Ok(back26 && back4 && Drift == 0 && Exec == 1 && AttachN == 1 && Already == 0 && Declined == 0 && alt2 == "pray" && code2 == RuleCodes.OK && e2 != null && ReferenceEquals(e2.Card, tmpl2) && PeCount(u2) == 1 && u2.Health == h0b + 1 && u2.Has("shield"),
            "DRIFT.runtime.restored.SOR26_and_SOR4.ownedAgain.realPrayOwnerExecutesOnce.oldOpsStillRun", "back26=" + back26 + " back4=" + back4 + " code=" + code2 + " alt=" + (alt2 ?? "null") + " hp=" + h0b + "->" + (u2 == null ? -9 : u2.Health) + " " + Counters());
        ResetMine();
    }

    // ==================================================================================================
    //  REGRESS：旧 PE 手写生命周期 / 旧可见 ops / 相邻 owner
    // ==================================================================================================
    static void SectionRegressPeLifecycle(OwnerAssertReporter R, List<CardDef> pool)
    {
        // ① 真伤打断：SOR26 祈祷后摘掉兄弟 t660 给的盾 → ApplyDamage 真扣血 ⇒ Prayed 复位、PE 摘除（两表清空）；经典档信仰不提前发。
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 800); RuleCore.BeginTurn(ctx);
            var u = PlaceReady(ctx, 0, 5, Get(pool, "SOR26"));
            if (u == null) { R.Ok(false, "REGRESS.pe.realDamage.fixture", "null"); return; }
            int f0 = ctx.Players[0].Faith, hp0 = u.Health;
            int code = RuleCore.UseAlternative(ctx, 0, 5, "pray"); RuleCore.PumpActionQueues(ctx);
            bool set = code == RuleCodes.OK && Enchantments.HasPray(u) && u.Prayed && u.Has("shield") && ctx.Players[0].Faith == f0 && PeCount(u) == 1;
            u.RemoveAll(KeywordTable.Shield);
            RuleCore.ApplyDamage(ctx, u, 2, "B486_PRAY655_REGRESS"); RuleCore.PumpActionQueues(ctx);
            R.Ok(set && u.Health == hp0 + 1 - 2 && !u.Prayed && !Enchantments.HasPray(u) && PeCount(u) == 0 && u.Instance.ActiveEnchantments.Count == 0 && u.Instance.ActiveEffects.Count == 0 && ctx.Players[0].Faith == f0 && Exec == 1 && AttachN == 1 && Drift == 0,
                "REGRESS.pe.realDamageAfterShieldRemoved.hp-2.prayedCleared.PEremovedBothTables.noImmediateFaithClassic", "set=" + set + " hp=" + hp0 + "->" + u.Health + " prayed=" + u.Prayed + " hasPE=" + Enchantments.HasPray(u) + " AE=" + u.Instance.ActiveEnchantments.Count + " AF=" + u.Instance.ActiveEffects.Count + " faith=" + f0 + "->" + ctx.Players[0].Faith + " " + Counters());
        }
        // ② Shield 全挡（SOR15 自带 Shield）⇒ 不算挨伤害：PE 仍在；随后自己下个回合开始 +1 信仰并摘掉。
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 801); RuleCore.BeginTurn(ctx);
            var u = PlaceReady(ctx, 0, 5, Get(pool, "SOR15"));
            if (u == null) { R.Ok(false, "REGRESS.pe.shieldAbsorb.fixture", "null"); return; }
            int f0 = ctx.Players[0].Faith, hp0 = u.Health;
            int code = RuleCore.UseAlternative(ctx, 0, 5, "pray"); RuleCore.PumpActionQueues(ctx);
            bool set = code == RuleCodes.OK && Enchantments.HasPray(u) && u.Has("shield") && hp0 == 4 && ctx.Players[0].Faith == f0;
            RuleCore.ApplyDamage(ctx, u, 3, "B486_PRAY655_REGRESS"); RuleCore.PumpActionQueues(ctx);
            bool afterHit = u.Has("shield") == false && u.Health == hp0 && u.Prayed && Enchantments.HasPray(u) && PeCount(u) == 1;
            R.Ok(set && afterHit, "REGRESS.pe.shieldAbsorbed0dmg.doesNotRemovePE.shieldConsumed.hpUnchanged", "set=" + set + " hp=" + hp0 + "->" + u.Health + " shield=" + u.Has("shield") + " prayed=" + u.Prayed + " hasPE=" + Enchantments.HasPray(u) + " cnt=" + PeCount(u));
            PassTurn(ctx);
            bool enemyStart = ctx.Active == 1 && ctx.Players[0].Faith == f0 && Enchantments.HasPray(u) && PeCount(u) == 1;
            PassTurn(ctx);
            bool ownStart = ctx.Active == 0 && ctx.Players[0].Faith == f0 + 1 && !Enchantments.HasPray(u) && PeCount(u) == 0 && u.Instance.ActiveEnchantments.Count == 0 && u.Instance.ActiveEffects.Count == 0;
            R.Ok(set && afterHit && enemyStart && ownStart && Exec == 1 && AttachN == 1 && Drift == 0,
                "REGRESS.pe.turnStart.enemyTurnNoFaithNoRemove.ownNextTurnFaith+1.removedOnce.bothTablesEmpty", "enemyStart=" + enemyStart + " ownStart=" + ownStart + " active=" + ctx.Active + " faith=" + f0 + "->" + ctx.Players[0].Faith + " hasPE=" + Enchantments.HasPray(u) + " cnt=" + PeCount(u) + " " + Counters());
        }
        ResetMine();
    }

    static void SectionRegressOtherOwners(OwnerAssertReporter R, List<CardDef> pool)
    {
        // 相邻 StructuredAbility owner（Unstable81）在 GOF66 真死亡仍恰一次；本 owner 对非 pray 事件零计数零挂载。
        ResetMine(); RuleCore.ResetStructuredUnstable81ForTest();
        {
            var ctx = Ctx(pool, SeedBase + 820); var victim = PlaceReady(ctx, 0, 5, Get(pool, "GOF66"));
            if (victim == null) { R.Ok(false, "REGRESS.adjacentUnstable81.fixture", "GOF66 missing"); return; }
            var w0 = ctx.Players[0].Warlord; var w1 = ctx.Players[1].Warlord; int h0 = w0.Health, h1 = w1.Health, r0 = ctx.RandomNumbersIndex;
            ArmRng(ctx, 1, 1);   // N=2 选 P1 督军；伤害 1+1=2
            RuleCore.HurtWithSourceForTest(ctx, victim, 99, "B486_PRAY655_REGRESS"); RuleCore.PumpActionQueues(ctx);
            R.Ok(victim.Health <= 0 && ctx.Players[0].Board[5] != victim && RuleCore.StructuredUnstable81ExecutionsForTest == 1 && RuleCore.StructuredUnstable81DamageEventsForTest == 1 && RuleCore.StructuredUnstable81TotalDealtForTest == 2 && w1.Health == h1 - 2 && w0.Health == h0 && ctx.RandomNumbersIndex - r0 == 2
                && Exec == 0 && AttachN == 0 && Already == 0 && Declined == 0 && Drift == 0,
                "REGRESS.adjacentUnstable81Owner.GOF66.realDeathStillExecutesOnce(dmg2.rngDelta2).Pray655OwnerUntouchedOnNonPrayTriggers", "unstExec=" + RuleCore.StructuredUnstable81ExecutionsForTest + " dmgEvents=" + RuleCore.StructuredUnstable81DamageEventsForTest + " dealt=" + RuleCore.StructuredUnstable81TotalDealtForTest + " w1=" + h1 + "->" + w1.Health + " rngDelta=" + (ctx.RandomNumbersIndex - r0) + " " + Counters());
        }
        ResetMine(); RuleCore.ResetStructuredUnstable81ForTest();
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
            R.Section("POS_BASIC_SOR26", delegate { PosBasicSor26(R, pool); });
            R.Section("POS_ALL23", delegate { PosAll23RealCards(R, pool); });
            R.Section("POS_ACTIVE_ENTRY", delegate { PosActiveEntry(R, pool); });
            R.Section("NEG_SYNTHETIC_LEGACY", delegate { NegSyntheticLegacy(R, pool); });
            R.Section("NEG_TEMPLATE_GATES", delegate { NegTemplateGates(R, pool); });
            R.Section("EDGE_REPEAT_OTHER_ROUTES", delegate { EdgeRepeatAndOtherRoutes(R, pool); });
            R.Section("DRIFT_TRUTH", delegate { SectionTruthDrift(R, pool, originalTruth); });
            R.Section("DRIFT_RUNTIME", delegate { SectionRuntimeDrift(R, pool); });
            R.Section("REGRESS_PE_LIFECYCLE", delegate { SectionRegressPeLifecycle(R, pool); });
            R.Section("REGRESS_OTHER_OWNERS", delegate { SectionRegressOtherOwners(R, pool); });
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
