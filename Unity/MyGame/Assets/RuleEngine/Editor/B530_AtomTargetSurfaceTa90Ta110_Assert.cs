// B530_AtomTargetSurfaceTa90Ta110_Assert.cs — 会话508 · 线 B「目标面」扩展 II：ta90 targetIfMeetsCriteria ＋ ta110 adjacentToTargetIfMeetsCriteria（通用原子组合器）
//
// 口径：真池 CardDatabase.Load + live truth；仅 Editor/ownerprobe L1 实现级自测，不是原版动态对拍/批验收；不跑 Unity/游戏、不改 truth/台账/CardDef 持久状态。
//   · SHAPE  纯函数封闭形矩阵（反射调 Core 内部 `LineBTa90TargetIfMeetsCriteriaWhy` / `LineBTa110AdjacentToChosenWhy`；不筛候选不掷骰）。
//   · REG    注册表只追加：两个新 Shape 位于既有 ta10_allfiltered_clean / ta120_friendly_hero 之后；AcceptsTargetStatus 只收 Ok/Empty。
//   · DATA   live 真池：SOR46 Furious Reprisal 新自然认领（1 卡 2 行 Heal→… 实为 AddTrait flank 永久 + AddTrait blast3 EOT）；旧认领面不变；其它 ta90/ta110 邻形不抢。
//   · POS    真手牌 RuleCore.PlayCard 走生产装配到 v23：
//              – SOR46（真 truth 零改）：选中受损友方部队 ⇒ row1 ta90 命中（flank1 + blast3 EOT，TempBuff/到期）；选中满血 ⇒ ta90 Empty 只留 flank；直接入口 chosen=null ⇒ 两行目标空 fired0；
//              – TL43 Augmented Ferocity 合成 truth DTO + 同步运行期 CountSetSpec（同一真卡/真投影/Tb/Heal 原语；用后还原）：
//                row0 Heal3 ta90 友方随从 + row1 AddStats melee+2 EOT ta110 以 chosen 为锚取相邻原序：
//                · 多邻居原序（外侧先于内侧）、不含锚点、非邻居/敌方/督军不中；EOT 到期恢复；
//                · maxTargets=1 method0 / method4 随机裁剪：恰 1 个目标、RNG 游标恰 +1、命中者 = 预烧表随机下标所指；method7 首取零 RNG；
//                · 边界（最外格只剩内侧邻居；贴督军格=外侧+己方督军，includeHero=1 才含督军）；死亡邻居仍在目标表（日志未施加、不计 hit）、存活邻居照常；
//                · keywordFilter=5 组合：相邻载具被筛掉、相邻步兵命中。
//   · NEG    SOR46 真卡：truth row1 conditionsFilter 改未映射 310 ⇒ 形状层 NotMine 零计数零 Drift 零状态；改已映射 110（同步运行期条件行）⇒ 门仍认领但运行期 Resolver=Indeterminate ⇒ 整卡不执行零计数零 Drift 零状态零 RNG（半路已解出的 row0 不施加）。
// 运行期合成只写 TL43 的 truth DTO 字段与 CardDef 运行期 CountSetSpec 对应字段，finally 逐格还原；不改任何产品文件/资源。
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using RuleEngine;

public static class B530_AtomTargetSurfaceTa90Ta110_Assert
{
    const string Tag = "B530ATSURF";
    const int SeedBase = 530000;
    const string Lane = "tactic_body_row_composer";
    const string IdSor46 = "SOR46";
    const string IdTl43 = "TL43";

    // ── 反射入口（Core 内部 static；只为断言形状矩阵与适配器状态策略）────────────────────────────────────────────
    static readonly MethodInfo Why90Mi = typeof(RuleCore).GetMethod("LineBTa90TargetIfMeetsCriteriaWhy", BindingFlags.NonPublic | BindingFlags.Static);
    static readonly MethodInfo Why110Mi = typeof(RuleCore).GetMethod("LineBTa110AdjacentToChosenWhy", BindingFlags.NonPublic | BindingFlags.Static);
    static readonly MethodInfo ShapesMi = typeof(RuleCore).GetMethod("AtomComposerRegisteredShapeList", BindingFlags.NonPublic | BindingFlags.Static);

    // ── 计数（v23 自有 9 计数 + 旧 _atomKit / v21 对照；ResetMine 与 B522 同口径）──────────────────────────────────
    static int Runs { get { return RuleCore.StructuredAtomRowComposerRunsForTest; } }
    static int Steps { get { return RuleCore.StructuredAtomRowComposerStepsForTest; } }
    static int Hits { get { return RuleCore.StructuredAtomRowComposerHitsForTest; } }
    static int Declined { get { return RuleCore.StructuredAtomRowComposerDeclinedForTest; } }
    static int Drift { get { return RuleCore.StructuredAtomRowComposerDriftForTest; } }
    static int Heals { get { return RuleCore.StructuredAtomRowComposerHealsForTest; } }
    static int HealActual { get { return RuleCore.StructuredAtomRowComposerHealActualForTest; } }
    static int StatHits { get { return RuleCore.StructuredAtomRowComposerStatHitsForTest; } }
    static int TraitHits { get { return RuleCore.StructuredAtomRowComposerTraitHitsForTest; } }
    static void ResetMine()
    {
        RuleCore.ResetStructuredAtomForTest(); RuleCore.ResetStructuredAtomHealFixedForTest(); RuleCore.ResetStructuredAtomEcForTest();
        RuleCore.ResetStructuredAtomHealBuffForTest(); RuleCore.ResetStructuredAtomRowComposerForTest();
    }
    sealed class Kit
    {
        public int Runs, Steps, Hits, Declined, Drift, Heals, HealActual, StatHits, TraitHits;
        public int OE, OA, OS, OB, OStep, OD, ODr;
        public int V21Runs, V21Steps, V21Hits, V21Declined, V21HealCalls, V21HealActual, V21Stat, V21Trait;
    }
    static Kit Now()
    {
        return new Kit
        {
            Runs = Runs, Steps = Steps, Hits = Hits, Declined = Declined, Drift = Drift, Heals = Heals, HealActual = HealActual, StatHits = StatHits, TraitHits = TraitHits,
            OE = RuleCore.StructuredAtomExecutionsForTest, OA = RuleCore.StructuredAtomAppliedForTest, OS = RuleCore.StructuredAtomStunnedForTest, OB = RuleCore.StructuredAtomBuffedForTest,
            OStep = RuleCore.StructuredAtomStepsForTest, OD = RuleCore.StructuredAtomDeclinedForTest, ODr = RuleCore.StructuredAtomDriftRejectsForTest,
            V21Runs = RuleCore.StructuredAtomHealBuffRunsForTest, V21Steps = RuleCore.StructuredAtomHealBuffStepsForTest, V21Hits = RuleCore.StructuredAtomHealBuffHitsForTest, V21Declined = RuleCore.StructuredAtomHealBuffDeclinedForTest,
            V21HealCalls = RuleCore.StructuredAtomHealBuffHealsForTest, V21HealActual = RuleCore.StructuredAtomHealBuffHealActualForTest, V21Stat = RuleCore.StructuredAtomHealBuffStatHitsForTest, V21Trait = RuleCore.StructuredAtomHealBuffTraitHitsForTest,
        };
    }
    static bool OldSame(Kit a, Kit b)
    {
        return a.OE == b.OE && a.OA == b.OA && a.OS == b.OS && a.OB == b.OB && a.OStep == b.OStep && a.OD == b.OD && a.ODr == b.ODr
            && a.V21Runs == b.V21Runs && a.V21Steps == b.V21Steps && a.V21Hits == b.V21Hits && a.V21Declined == b.V21Declined && a.V21HealCalls == b.V21HealCalls && a.V21HealActual == b.V21HealActual && a.V21Stat == b.V21Stat && a.V21Trait == b.V21Trait;
    }
    static bool OldZero(Kit a) { return a.OE == 0 && a.OA == 0 && a.OS == 0 && a.OB == 0 && a.OStep == 0 && a.OD == 0 && a.ODr == 0 && a.V21Runs == 0 && a.V21Steps == 0 && a.V21Hits == 0 && a.V21Declined == 0 && a.V21HealCalls == 0 && a.V21HealActual == 0 && a.V21Stat == 0 && a.V21Trait == 0; }
    static bool MineZero(Kit a) { return a.Runs == 0 && a.Steps == 0 && a.Hits == 0 && a.Declined == 0 && a.Drift == 0 && a.Heals == 0 && a.HealActual == 0 && a.StatHits == 0 && a.TraitHits == 0; }
    static bool AllZero(Kit a) { return MineZero(a) && OldZero(a); }
    static string KD(Kit b, Kit a) { return "runs" + (a.Runs - b.Runs) + " steps" + (a.Steps - b.Steps) + " hits" + (a.Hits - b.Hits) + " declined" + (a.Declined - b.Declined) + " drift" + (a.Drift - b.Drift) + " heals" + (a.Heals - b.Heals) + " healActual" + (a.HealActual - b.HealActual) + " stat" + (a.StatHits - b.StatHits) + " trait" + (a.TraitHits - b.TraitHits) + " oldSame=" + OldSame(a, b); }
    static bool Delta(Kit b, Kit a, int runs, int steps, int hits, int declined, int heals, int actual, int stat, int trait)
    {
        return a.Runs - b.Runs == runs && a.Steps - b.Steps == steps && a.Hits - b.Hits == hits && a.Declined - b.Declined == declined && a.Heals - b.Heals == heals && a.HealActual - b.HealActual == actual
            && a.StatHits - b.StatHits == stat && a.TraitHits - b.TraitHits == trait && a.Drift - b.Drift == 0 && OldSame(a, b);
    }

    // ── 夹具（同 B520/B522：真池 + 合成督军/部队；不跑 Unity/游戏）────────────────────────────────────────────────
    static CardDef Get(List<CardDef> pool, string id) { if (pool == null) return null; for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].Id == id) return pool[i]; return null; }
    static CardDef Pad(int p, int i) { return new CardDef("B530_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0); }
    static CardDef Hero(string id) { return new CardDef(id, id, "hero", "", null, "Test", 0, 0, 30, 0, null, subtype: "Warlord"); }
    static CardDef Troop(string id, int attack, int health, int range, int keyword = 5)
    {
        var c = new CardDef(id, id, "unit", "", "common", "Test", 1, attack, health, range, null, subtype: "Infantry");
        c.AttachKeywordId(keyword);
        return c;
    }
    static BattleContext Ctx(List<CardDef> pool, int seed)
    {
        var ctx = RuleCore.NewBattle(new List<CardDef> { Hero("B530_HERO0") }, new List<CardDef> { Hero("B530_HERO1") }, seed: seed, shuffle: false, cardPool: pool);
        RuleCore.PumpActionQueues(ctx);
        for (int p = 0; p < 2; p++) { ctx.Players[p].Hand.Clear(); ctx.Players[p].Deck.Clear(); ctx.Players[p].Discard.Clear(); ctx.Players[p].Energy = 20; ctx.Players[p].MaxEnergy = 20; }
        for (int p = 0; p < 2; p++) for (int i = 0; i < 26; i++) ctx.Players[p].Deck.Add(ctx.NewInstance(Pad(p, i)));
        ctx.Active = 0; return ctx;
    }
    static UnitState Place(BattleContext ctx, int p, int slot, CardDef card)
    {
        if (ctx == null || card == null || !BoardSpec.IsValid(slot) || slot == BoardSpec.WarlordSlot || ctx.Players[p].Board[slot] != null) return null;
        var u = new UnitState(ctx.NewInstance(card), false) { Exhausted = false };
        u.DeployedTurn = ctx.Turn; u.PlayOrder = ctx.TakePlayOrder(); u.SetOwnerSeat(p); ctx.Players[p].Board[slot] = u; return u;
    }
    static int PlayTacticAt(BattleContext ctx, CardDef card, int targetSlot)
    {
        if (ctx == null || card == null) return -999;
        ctx.Players[0].Hand.Add(ctx.NewInstance(card)); int idx = ctx.Players[0].Hand.Count - 1;
        int placed; int code = RuleCore.PlayCard(ctx, 0, idx, targetSlot, out placed); RuleCore.PumpActionQueues(ctx); return code;
    }
    static void EndAndPump(BattleContext ctx) { RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx); }
    static int TempCount(UnitState u) { return u != null && u.TempBuffs != null ? u.TempBuffs.Count : -1; }
    static int TraitCount(UnitState u) { return u != null && u.TraitEffects != null ? u.TraitEffects.Count : -1; }
    static bool HasTemp(UnitState u, bool isKeyword, string name, int value, int owner, bool untilMyNextTurn, bool wantTraitRec)
    {
        if (u == null || u.TempBuffs == null) return false;
        for (int i = 0; i < u.TempBuffs.Count; i++)
        {
            var b = u.TempBuffs[i]; if (b == null) continue;
            if (b.IsKeyword == isKeyword && b.Name == name && b.Value == value && b.Owner == owner && b.TargetOwner == owner && b.UntilMyNextTurn == untilMyNextTurn && !b.UntilOpponentNextTurn && !b.Permanent && (b.TraitRec != null) == wantTraitRec) return true;
        }
        return false;
    }
    static string Stats(UnitState u)
    {
        if (u == null) return "null";
        return (u.Name ?? "?") + " atk=" + u.Attack + " rng=" + u.RangedAttack + " arm=" + u.Armor + " hp=" + u.Health + "/" + u.MaxHealth + " alive=" + (u.IsAlive ? 1 : 0) + " tmp=" + TempCount(u) + " tr=" + TraitCount(u) + " flank=" + u.KwValue("flank") + " blast=" + u.KwValue("blast");
    }
    static int LogIdx(BattleContext ctx, int from, string needle) { for (int i = Math.Max(0, from); i < ctx.Events.Count; i++) { string s = ctx.Events[i]; if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) return i; } return -1; }
    static int CountLog(BattleContext ctx, int from, string needle) { int n = 0; for (int i = Math.Max(0, from); i < ctx.Events.Count; i++) { string s = ctx.Events[i]; if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) n++; } return n; }
    static string LogAt(BattleContext ctx, int i) { return i >= 0 && i < ctx.Events.Count ? (ctx.Events[i] ?? "") : ""; }
    static bool Empty(RuleCore.AtomRowComposerSnapshot[] a) { return a == null || a.Length == 0; }

    // ── 形状反射调用 ──────────────────────────────────────────────────────────────────────────────────────────
    static string WhyOf(MethodInfo mi, CardAbilitiesTruth.CriteriaDto c)
    {
        if (mi == null) return "<missing method>";
        try { return (string)mi.Invoke(null, new object[] { c }); }
        catch (TargetInvocationException e) { return "<invoke-ex> " + (e.InnerException != null ? e.InnerException.GetType().Name + ": " + e.InnerException.Message : e.Message); }
        catch (Exception e) { return "<invoke-ex> " + e.GetType().Name + ": " + e.Message; }
    }
    static void Pos(OwnerAssertReporter R, MethodInfo mi, string name, CardAbilitiesTruth.CriteriaDto c)
    {
        string w = WhyOf(mi, c);
        R.Ok(w == null, "shape.pos." + name, "why=" + (w ?? "null"));
    }
    static void Neg(OwnerAssertReporter R, MethodInfo mi, string name, int ta, Action<CardAbilitiesTruth.CriteriaDto> mut, string want)
    {
        var c = new CardAbilitiesTruth.CriteriaDto { targetsAffected = ta };
        if (mut != null) mut(c);
        string w = WhyOf(mi, c);
        bool ok = w != null && w.Length > 0 && w[0] != '<' && (want == null || w.IndexOf(want, StringComparison.Ordinal) >= 0);
        R.Ok(ok, "shape.neg." + name, "why=" + (w ?? "null"));
    }
    static void NegBoth(OwnerAssertReporter R, string name, Action<CardAbilitiesTruth.CriteriaDto> mut, string want)
    {
        Neg(R, Why90Mi, "ta90." + name, 90, mut, want);
        Neg(R, Why110Mi, "ta110." + name, 110, mut, want);
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════════════
    //  SHAPE：封闭形正/负矩阵（纯 truth criteria；未映射条件/筛选/白名单/随机状态一律 NotMine）
    // ══════════════════════════════════════════════════════════════════════════════════════════════════════════
    static void SectionShape(OwnerAssertReporter R)
    {
        ResetMine();
        R.Ok(Why90Mi != null && Why110Mi != null, "shape.reflection.helpersLocated", "why90=" + (Why90Mi != null) + " why110=" + (Why110Mi != null));
        if (Why90Mi == null || Why110Mi == null) return;
        // ── 正例 ──
        Pos(R, Why90Mi, "ta90.minimal.friendlyMinions", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 90, friendlyUnits = 1, includeMinions = 1 });
        Pos(R, Why90Mi, "ta90.sor46Shape.friendlyMinions.cond40damaged", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 90, friendlyUnits = 1, includeMinions = 1, conditionsFilter = 40 });
        Pos(R, Why90Mi, "ta90.friendlyHeroMinions.cond243.exclude1", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 90, friendlyUnits = 1, includeHero = 1, includeMinions = 1, conditionsFilter = 243, excludeCondition = 1 });
        Pos(R, Why90Mi, "ta90.enemyAll.inclRemnants", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 90, enemyUnits = 1, includeHero = 1, includeMinions = 1, includeRemnants = 1 });
        Pos(R, Why90Mi, "ta90.keyword10.excludeRace1", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 90, friendlyUnits = 1, includeMinions = 1, keywordFilter = 10, excludeRace = 1 });
        Pos(R, Why90Mi, "ta90.traits70.excludeTrait0", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 90, friendlyUnits = 1, includeMinions = 1, traitsFilter = 70 });
        Pos(R, Why90Mi, "ta90.traits1260.excludeTrait1", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 90, enemyUnits = 1, includeMinions = 1, traitsFilter = 1260, excludeTrait = 1 });
        Pos(R, Why90Mi, "ta90.cond244.exclude0", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 90, enemyUnits = 1, includeHero = 1, includeMinions = 1, includeRemnants = 1, conditionsFilter = 244 });
        Pos(R, Why110Mi, "ta110.natural.enemyAll.inclRemnants", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 110, enemyUnits = 1, includeHero = 1, includeMinions = 1, includeRemnants = 1 });
        Pos(R, Why110Mi, "ta110.friendlyMinions.includeHero0.max0", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 110, friendlyUnits = 1, includeMinions = 1 });
        Pos(R, Why110Mi, "ta110.bothSides.allKinds.maxTargets2", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 110, friendlyUnits = 1, enemyUnits = 1, includeHero = 1, includeMinions = 1, includeRemnants = 1, maxTargets = 2 });
        Pos(R, Why110Mi, "ta110.keyword5.excludeRace0", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 110, friendlyUnits = 1, includeMinions = 1, keywordFilter = 5 });
        Pos(R, Why110Mi, "ta110.traits390.excludeTrait1", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 110, enemyUnits = 1, includeHero = 1, includeMinions = 1, includeRemnants = 1, traitsFilter = 390, excludeTrait = 1 });
        Pos(R, Why110Mi, "ta110.cond243.exclude1.method7", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 110, friendlyUnits = 1, includeHero = 1, includeMinions = 1, conditionsFilter = 243, excludeCondition = 1, maxTargets = 1, targetSelectMethod = 7 });
        Pos(R, Why110Mi, "ta110.excludeFriendlyHero1.excludeEnemyHero1", new CardAbilitiesTruth.CriteriaDto { targetsAffected = 110, enemyUnits = 1, includeHero = 1, includeMinions = 1, excludeFriendlyHero = 1, excludeEnemyHero = 1 });
        int[] methods = { 0, 1, 4, 6, 7 };
        for (int i = 0; i < methods.Length; i++)
            Pos(R, Why110Mi, "ta110.maxTargets3.method" + methods[i], new CardAbilitiesTruth.CriteriaDto { targetsAffected = 110, friendlyUnits = 1, includeMinions = 1, maxTargets = 3, targetSelectMethod = methods[i] });
        // ── 负例：主开关 ──
        R.Ok(WhyOf(Why90Mi, null) != null && WhyOf(Why90Mi, null)[0] != '<', "shape.neg.ta90.nullCriteria", "why=" + WhyOf(Why90Mi, null));
        R.Ok(WhyOf(Why110Mi, null) != null && WhyOf(Why110Mi, null)[0] != '<', "shape.neg.ta110.nullCriteria", "why=" + WhyOf(Why110Mi, null));
        Neg(R, Why90Mi, "ta90.wrongTa110", 110, delegate(CardAbilitiesTruth.CriteriaDto c) { c.enemyUnits = 1; c.includeHero = 1; c.includeMinions = 1; }, "≠90");
        Neg(R, Why90Mi, "ta90.wrongTa30", 30, null, "≠90");
        Neg(R, Why90Mi, "ta90.wrongTa10", 10, delegate(CardAbilitiesTruth.CriteriaDto c) { c.friendlyUnits = 1; c.includeMinions = 1; }, "≠90");
        Neg(R, Why110Mi, "ta110.wrongTa90", 90, delegate(CardAbilitiesTruth.CriteriaDto c) { c.friendlyUnits = 1; c.includeMinions = 1; }, "≠110");
        Neg(R, Why110Mi, "ta110.wrongTa120", 120, null, "≠110");
        // ── 负例：阵营/卡种旗（两侧）──
        NegBoth(R, "friendlyUnits2", delegate(CardAbilitiesTruth.CriteriaDto c) { c.friendlyUnits = 2; c.includeMinions = 1; }, "friendlyUnits");
        NegBoth(R, "enemyUnits-1", delegate(CardAbilitiesTruth.CriteriaDto c) { c.enemyUnits = -1; c.includeMinions = 1; }, "enemyUnits");
        NegBoth(R, "bothSidesZero", delegate(CardAbilitiesTruth.CriteriaDto c) { c.includeMinions = 1; c.includeHero = 1; }, "全 0");
        NegBoth(R, "includeHero2", delegate(CardAbilitiesTruth.CriteriaDto c) { c.friendlyUnits = 1; c.includeHero = 2; }, "includeHero");
        NegBoth(R, "includeMinions-1", delegate(CardAbilitiesTruth.CriteriaDto c) { c.friendlyUnits = 1; c.includeMinions = -1; }, "includeMinions");
        NegBoth(R, "includeSpells2", delegate(CardAbilitiesTruth.CriteriaDto c) { c.friendlyUnits = 1; c.includeSpells = 2; }, "includeSpells");
        NegBoth(R, "includeWhispers-1", delegate(CardAbilitiesTruth.CriteriaDto c) { c.enemyUnits = 1; c.includeWhispers = -1; }, "includeWhispers");
        NegBoth(R, "includeRemnants2", delegate(CardAbilitiesTruth.CriteriaDto c) { c.enemyUnits = 1; c.includeRemnants = 2; }, "includeRemnants");
        NegBoth(R, "excludeFriendlyHero2", delegate(CardAbilitiesTruth.CriteriaDto c) { c.friendlyUnits = 1; c.excludeFriendlyHero = 2; }, "excludeFriendlyHero");
        NegBoth(R, "excludeEnemyHero-1", delegate(CardAbilitiesTruth.CriteriaDto c) { c.enemyUnits = 1; c.excludeEnemyHero = -1; }, "excludeEnemyHero");
        // ── 负例：死字段 / 载体依赖 / Resolver 未消费 ──
        NegBoth(R, "includeWeapons1.deadField", delegate(CardAbilitiesTruth.CriteriaDto c) { c.friendlyUnits = 1; c.includeWeapons = 1; }, "includeWeapons");
        NegBoth(R, "includeHeroParts1.deadField", delegate(CardAbilitiesTruth.CriteriaDto c) { c.friendlyUnits = 1; c.includeHeroParts = 1; }, "includeHeroParts");
        NegBoth(R, "includeSelf1.needsCarrier", delegate(CardAbilitiesTruth.CriteriaDto c) { c.friendlyUnits = 1; c.includeSelf = 1; }, "includeSelf");
        NegBoth(R, "excludeNotSelf1.needsCarrier", delegate(CardAbilitiesTruth.CriteriaDto c) { c.friendlyUnits = 1; c.excludeNotSelf = 1; }, "excludeNotSelf");
        NegBoth(R, "excludeSimilarCards1.needsCarrier", delegate(CardAbilitiesTruth.CriteriaDto c) { c.friendlyUnits = 1; c.excludeSimilarCards = 1; }, "excludeSimilarCards");
        NegBoth(R, "excludeTargetted1.notConsumed", delegate(CardAbilitiesTruth.CriteriaDto c) { c.friendlyUnits = 1; c.excludeTargetted = 1; }, "excludeTargetted");
        // ── 负例：关键词/阵营/特性筛选（未映射值一律 NotMine）──
        NegBoth(R, "keywordFilter7.unmapped", delegate(CardAbilitiesTruth.CriteriaDto c) { c.friendlyUnits = 1; c.keywordFilter = 7; }, "keywordFilter");
        NegBoth(R, "keywordFilter-1.unknown", delegate(CardAbilitiesTruth.CriteriaDto c) { c.friendlyUnits = 1; c.keywordFilter = -1; }, "keywordFilter");
        NegBoth(R, "excludeRace2", delegate(CardAbilitiesTruth.CriteriaDto c) { c.friendlyUnits = 1; c.keywordFilter = 10; c.excludeRace = 2; }, "excludeRace");
        NegBoth(R, "excludeRace1WithoutKeyword", delegate(CardAbilitiesTruth.CriteriaDto c) { c.friendlyUnits = 1; c.excludeRace = 1; }, "keywordFilter=0");
        NegBoth(R, "chosenArmy1.notOpened", delegate(CardAbilitiesTruth.CriteriaDto c) { c.friendlyUnits = 1; c.chosenArmy = 1; }, "chosenArmy");
        // 会话510：阵营/四组数值筛选已按 Matches 封闭闸放开（armyFilter∈{0,1,2,3}、StatFilterOptions∈{0,1,2,3,6,8,9,10,11}、Filter 任意整数但 -1=Unknown 哨兵仍拒）。
        // 旧 armyFilter1 / Filter1 / Option1 负例已合法 → 原位改用越界/哨兵/载体依赖档，保持每字段负例强度与总条数223。
        NegBoth(R, "armyFilter4.unmapped", delegate(CardAbilitiesTruth.CriteriaDto c) { c.friendlyUnits = 1; c.armyFilter = 4; }, "armyFilter");
        NegBoth(R, "traitsFilter985.camouflageUnmappedInMatches", delegate(CardAbilitiesTruth.CriteriaDto c) { c.friendlyUnits = 1; c.traitsFilter = 985; }, "traitsFilter");
        NegBoth(R, "traitsFilter999.unmapped", delegate(CardAbilitiesTruth.CriteriaDto c) { c.friendlyUnits = 1; c.traitsFilter = 999; }, "traitsFilter");
        NegBoth(R, "traitsFilter-1.unknown", delegate(CardAbilitiesTruth.CriteriaDto c) { c.friendlyUnits = 1; c.traitsFilter = -1; }, "traitsFilter");
        NegBoth(R, "excludeTrait2", delegate(CardAbilitiesTruth.CriteriaDto c) { c.friendlyUnits = 1; c.traitsFilter = 70; c.excludeTrait = 2; }, "excludeTrait");
        NegBoth(R, "excludeTrait1WithoutTrait", delegate(CardAbilitiesTruth.CriteriaDto c) { c.friendlyUnits = 1; c.excludeTrait = 1; }, "traitsFilter=0");
        // ── 负例：条件格（未映射/未支持 Kind≠Ok / excludeCondition 越界）──
        int[] badConds = { 290, 300, 310 };
        for (int i = 0; i < badConds.Length; i++)
            NegBoth(R, "conditionsFilter" + badConds[i] + ".originalUnhandled", delegate(CardAbilitiesTruth.CriteriaDto c) { c.friendlyUnits = 1; c.conditionsFilter = badConds[i]; }, "OriginalUnhandled");
        NegBoth(R, "conditionsFilter999.unknownValue", delegate(CardAbilitiesTruth.CriteriaDto c) { c.friendlyUnits = 1; c.conditionsFilter = 999; }, "UnknownValue");
        NegBoth(R, "conditionsFilter-1.unknownValue", delegate(CardAbilitiesTruth.CriteriaDto c) { c.friendlyUnits = 1; c.conditionsFilter = -1; }, "UnknownValue");
        NegBoth(R, "excludeCondition2", delegate(CardAbilitiesTruth.CriteriaDto c) { c.friendlyUnits = 1; c.conditionsFilter = 244; c.excludeCondition = 2; }, "excludeCondition");
        NegBoth(R, "excludeCondition1WithoutCondition", delegate(CardAbilitiesTruth.CriteriaDto c) { c.friendlyUnits = 1; c.excludeCondition = 1; }, "excludeCondition");
        // ── 负例：数值筛选四组 / 法术类型 / 选择集 ──
        NegBoth(R, "attackFilter-1.unknownSentinel", delegate(CardAbilitiesTruth.CriteriaDto c) { c.friendlyUnits = 1; c.attackFilter = -1; }, "attackFilter");
        NegBoth(R, "attackFilterOption4.requiresCarrier", delegate(CardAbilitiesTruth.CriteriaDto c) { c.friendlyUnits = 1; c.attackFilterOption = 4; }, "attackFilter");
        NegBoth(R, "currentHealthFilter-1.unknownSentinel", delegate(CardAbilitiesTruth.CriteriaDto c) { c.friendlyUnits = 1; c.currentHealthFilter = -1; }, "currentHealthFilter");
        NegBoth(R, "currentHealthFilterOption12.unmapped", delegate(CardAbilitiesTruth.CriteriaDto c) { c.friendlyUnits = 1; c.currentHealthFilterOption = 12; }, "currentHealthFilter");
        NegBoth(R, "manaCostFilter-1.unknownSentinel", delegate(CardAbilitiesTruth.CriteriaDto c) { c.friendlyUnits = 1; c.manaCostFilter = -1; }, "manaCostFilter");
        NegBoth(R, "manaCostFilterOption99.unmapped", delegate(CardAbilitiesTruth.CriteriaDto c) { c.friendlyUnits = 1; c.manaCostFilterOption = 99; }, "manaCostFilter");
        NegBoth(R, "rarityFilter-1.unknownSentinel", delegate(CardAbilitiesTruth.CriteriaDto c) { c.friendlyUnits = 1; c.rarityFilter = -1; }, "rarityFilter");
        NegBoth(R, "rarityFilterOption4.requiresCarrier", delegate(CardAbilitiesTruth.CriteriaDto c) { c.friendlyUnits = 1; c.rarityFilterOption = 4; }, "rarityFilter");
        NegBoth(R, "spellType1", delegate(CardAbilitiesTruth.CriteriaDto c) { c.friendlyUnits = 1; c.spellType = 1; }, "spellType");
        NegBoth(R, "selectFromChooseResolution1", delegate(CardAbilitiesTruth.CriteriaDto c) { c.friendlyUnits = 1; c.selectFromChooseResolution = 1; }, "selectFromChooseResolution");
        // ── 负例：白名单/排除附魔/棋盘标量/countCriteria ──
        NegBoth(R, "filterSpecificCards.nonEmpty", delegate(CardAbilitiesTruth.CriteriaDto c) { c.friendlyUnits = 1; c.filterSpecificCards = new[] { "TL43" }; }, "filterSpecificCards");
        NegBoth(R, "excludeEnchantments.nonEmpty", delegate(CardAbilitiesTruth.CriteriaDto c) { c.friendlyUnits = 1; c.excludeEnchantments = new[] { 1 }; }, "excludeEnchantments");
        NegBoth(R, "playerTurn1", delegate(CardAbilitiesTruth.CriteriaDto c) { c.friendlyUnits = 1; c.playerTurn = 1; }, "playerTurn");
        NegBoth(R, "countOptions1", delegate(CardAbilitiesTruth.CriteriaDto c) { c.friendlyUnits = 1; c.countOptions = 1; }, "countOptions");
        NegBoth(R, "triggerIf1", delegate(CardAbilitiesTruth.CriteriaDto c) { c.friendlyUnits = 1; c.triggerIf = 1; }, "triggerIf");
        NegBoth(R, "referenceValue1", delegate(CardAbilitiesTruth.CriteriaDto c) { c.friendlyUnits = 1; c.referenceValue = 1; }, "referenceValue");
        NegBoth(R, "countCriteria.nonNeutral", delegate(CardAbilitiesTruth.CriteriaDto c) { c.friendlyUnits = 1; c.countCriteria = new CardAbilitiesTruth.CountCriteriaDto { targetsAffected = 10 }; }, "countCriteria");
        // ── 负例：裁剪随机状态只收 Resolver 已实现档 {0,1,4,6,7}；maxTargets 不得为负 ──
        int[] badMethods = { 2, 3, 5, 8, -1 };
        for (int i = 0; i < badMethods.Length; i++)
            NegBoth(R, "targetSelectMethod" + badMethods[i] + ".unsupported", delegate(CardAbilitiesTruth.CriteriaDto c) { c.friendlyUnits = 1; c.maxTargets = 1; c.targetSelectMethod = badMethods[i]; }, "targetSelectMethod");
        NegBoth(R, "maxTargets-1.negative", delegate(CardAbilitiesTruth.CriteriaDto c) { c.friendlyUnits = 1; c.maxTargets = -1; }, "maxTargets");
        R.Ok(AllZero(Now()), "shape.matrix.readonly.zeroCountersZeroDrift", KD(Now(), Now()));
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════════════
    //  REG：注册表顺序 + AcceptsTargetStatus 策略（默认只收 Ok/Empty）
    // ══════════════════════════════════════════════════════════════════════════════════════════════════════════
    static bool? Accepts(string nestedName, TargetStatus status)
    {
        try
        {
            Type t = typeof(RuleCore).GetNestedType(nestedName, BindingFlags.NonPublic);
            if (t == null) return null;
            var f = t.GetField("Instance", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            object inst = f != null ? f.GetValue(null) : null;
            if (inst == null) return null;
            var m = t.GetMethod("AcceptsTargetStatus", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (m == null) return null;
            return (bool)m.Invoke(inst, new object[] { status });
        }
        catch { return null; }
    }
    static void SectionRegistry(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var tl43 = Get(pool, IdTl43);
        bool init = tl43 != null && RuleCore.StructuredAtomOwnsRowComposerTacticForTest(tl43);
        string shapes = ShapesMi == null ? "<missing>" : Convert.ToString(ShapesMi.Invoke(null, null));
        // 会话510 合并实测：LineA.CreateFixed 的 linea_ca100_create_fixed 注册在 LineA 列尾（linea_ca60_mana 之后、LineB 的 ta10_allfiltered_clean 之前）；其余顺序不变。
        // 会话511 合并实测（线 autoplay · 非静默改）：LineA.AutoPlayFromHand 的 linea_ca250_autoplay_ta140 注册在 LineA 列尾（linea_ca100_create_fixed 之后、LineB 的 ta10_allfiltered_clean 之前）；其余顺序不变。
        // 会话512 最小原位适配（summonbuff）：V24_LineA 槽尾追加两适配器 linea_ca70_summon_fixed / linea_ca3_vfx_neutral，位于既有 LineA 适配器（…linea_ta10_only_remnants）之后、旧 LineB 适配器（ta10_allfiltered_clean…）之前；其余顺序逐字不变。
        // 会话513 最小原位适配（healmana）：新增 ca50 非单位适配器 tacticutility_ca50_handbuff 注册在适配器表末位（ta10_carrier_allfiltered 之后）；既有 18 个 shape 顺序逐字不变。（draw2 的 linea_ca0_draw_expanded 仍紧接 linea_ca0_draw_any。）
        // 会话514 最小原位适配（costchange）：新增 ca30 非单位适配器 costchange_card_zones（ta50/51/65，Subject=Player）注册在适配器表末位（tacticutility_ca50_handbuff 之后）；既有 19 个 shape 顺序逐字不变。damage2b 的 TacticAtomMix 不注册全局适配器（仅帧内私有目标形），故本表不再追加。
        string exp = "ta30_chosen/linea_ca0_draw_any/linea_ca0_draw_expanded/linea_ca60_mana/linea_ca100_create_fixed/linea_ca250_autoplay_ta140/linea_ta10_only_remnants/linea_ca70_summon_fixed/linea_ca3_vfx_neutral/ta10_allfiltered_clean/ta120_friendly_hero/ta90_target_if_meets_criteria/ta110_adjacent_to_chosen/ta113_adjacent_to_friendly_warlord/ta115_adjacent_to_enemy_warlord/ta20_ca40_self/ta10_enemy_random_crop/ta10_carrier_allfiltered/tacticutility_ca50_handbuff/costchange_card_zones/eventctx_ca320_schedule";
        R.Ok(init && shapes == exp, "reg.targetAdapters.exactOrder.afterExistingLineB", "init=" + init + " shapes=" + shapes);
        int i10 = shapes.IndexOf("ta10_allfiltered_clean", StringComparison.Ordinal), i120 = shapes.IndexOf("ta120_friendly_hero", StringComparison.Ordinal), i90 = shapes.IndexOf("ta90_target_if_meets_criteria", StringComparison.Ordinal), i110 = shapes.IndexOf("ta110_adjacent_to_chosen", StringComparison.Ordinal);
        R.Ok(i10 >= 0 && i120 > i10 && i90 > i120 && i110 > i90, "reg.newShapesAfterExistingTwoLineBAdapters", "i10=" + i10 + " i120=" + i120 + " i90=" + i90 + " i110=" + i110);
        string[] names = { "LineBTa90TargetIfMeetsCriteriaAdapter", "LineBTa110AdjacentToChosenAdapter" };
        for (int a = 0; a < names.Length; a++)
        {
            bool ok = Accepts(names[a], TargetStatus.Ok) == true && Accepts(names[a], TargetStatus.Empty) == true
                && Accepts(names[a], TargetStatus.NeedsRandomCommit) == false && Accepts(names[a], TargetStatus.NeedsChoice) == false && Accepts(names[a], TargetStatus.Unsupported) == false
                && Accepts(names[a], TargetStatus.Indeterminate) == false && Accepts(names[a], TargetStatus.InvalidRequest) == false;
            R.Ok(ok, "reg.acceptsOnlyOkEmpty." + names[a], "Ok=" + Accepts(names[a], TargetStatus.Ok) + " Empty=" + Accepts(names[a], TargetStatus.Empty) + " NeedsRandomCommit=" + Accepts(names[a], TargetStatus.NeedsRandomCommit) + " Indeterminate=" + Accepts(names[a], TargetStatus.Indeterminate) + " Unsupported=" + Accepts(names[a], TargetStatus.Unsupported) + " Invalid=" + Accepts(names[a], TargetStatus.InvalidRequest));
        }
        R.Ok(AllZero(Now()), "reg.readonly.zeroCountersZeroDrift", KD(Now(), Now()));
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════════════
    //  DATA：SOR46 新自然认领；旧已认领卡仍归 v23；旧 atom lane 的 ta90/ta110 卡不被抢；其它 ta90/ta110 邻形仍不认领
    // ══════════════════════════════════════════════════════════════════════════════════════════════════════════
    static void SectionData(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var sor46 = Get(pool, IdSor46);
        bool owns = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(sor46);
        var snap = RuleCore.StructuredAtomRowComposerSnapshotForTest(sor46);
        R.Ok(sor46 != null && owns && snap != null && snap.Length == 1 && snap[0].Lane == Lane && snap[0].CardId == IdSor46 && snap[0].Name == "Furious Reprisal" && snap[0].CardType == 20 && snap[0].Targeted == 1 && snap[0].MaxTargets == 0 && snap[0].LogicCanons != null && snap[0].LogicCanons.Length == 2,
            "data.SOR46.newlyOwnedByV23.snapshot1.header", "present=" + (sor46 != null) + " owns=" + owns + " snap=" + (snap == null ? -1 : snap.Length));
        string kinds = snap != null && snap.Length == 1 && snap[0].StepKinds != null ? string.Join("/", snap[0].StepKinds) : "?";
        R.Ok(kinds == "AddTrait/AddTrait", "data.SOR46.stepKinds.traitFlank_then_traitBlast", "kinds=" + kinds);
        R.Ok(AllZero(Now()), "data.SOR46.gateReadOnly.zeroCountersZeroDrift", KD(Now(), Now()));
        // 旧 atom lane 不抢：仍在旧 compile 面的 ta90/ta110 卡 gate=false（生产优先走旧 lane，行为不变）
        var oldClaimed = new[] { "AM50", "AM74", "GOF101", "GOF72", "GOF98", "TAU74", "BL73" };
        int oldOk = 0; var oldBad = new List<string>();
        for (int i = 0; i < oldClaimed.Length; i++)
        {
            var c = Get(pool, oldClaimed[i]); if (c == null) { oldBad.Add(oldClaimed[i] + "(absent)"); continue; }
            bool o = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(c);
            bool old = RuleCore.StructuredAtomOwnsBuffOnlyTacticForTest(c) || RuleCore.StructuredAtomOwnsTimedBuffTacticForTest(c) || RuleCore.StructuredAtomOwnsDamageStunTa90TacticForTest(c) || RuleCore.StructuredAtomOwnsBuffOthersTacticForTest(c) || RuleCore.StructuredAtomOwnsPositiveStatsTacticForTest(c) || RuleCore.StructuredAtomOwnsTimedBuffTacticForTest(c) || RuleCore.StructuredAtomOwnsFixedDamageBodyForTest(c);
            if (!o && old) oldOk++; else oldBad.Add(oldClaimed[i] + "(v23=" + o + ",old=" + old + ")");
        }
        R.Ok(oldOk == oldClaimed.Length && oldBad.Count == 0, "data.oldAtomLanes.ta90ta110Cards.stillNotStolen.behaviorUnchanged", "ok=" + oldOk + "/" + oldClaimed.Length + " bad=" + string.Join(";", oldBad.ToArray()));
        // 其它 ta90/ta110 自然邻形仍不归 v23（帧/载荷/原子面不闭合；只在旧路处理，本适配器不越权）
        // 会话509：ASH39 现由 v23（AddTrait ta90 + LineA.Stun ta10_enemy_random_crop）正当认领，从负例移出（正向见 B529/B533 实测集合；B530 自身已有 SOR46 正向）。
        // 会话513 最小原位适配：e3b5735d… War Howl 现由 buffothers2 扩面帧正当整卡认领（kinds=LineA.FixedDamage/BuffOthers2.AddTrait；入实测 50 集，见 B558/B529），移出本负向邻表；其余 7 张仍不归 v23。
        // 会话515 最小原位适配：GOF36(Scrag ’Em) 现由 buffothers3 新帧 trigger0_tactic_buffothers3_bulk 正当整卡认领（kinds=BuffOthers3.AddTrait/BuffOthers3.AddTrait，正例见 B566），移出本负向邻表；原位换仍未收编真卡 SAU58（实测 gate=false 快照空），邻表仍 7 张。
        // 会话514 最小原位适配：SAU56(Methodical Destruction) 现由 damage2b 新帧 trigger0_tactic_atom_mix 整卡正当认领（kinds=LineA.Destroy/TacticDamageBulk.Damage，入实测 56 集，见 B562/B531），移出本负向邻表；原位换仍未收编的真卡 SOR31（B526 拒认环实测 gate=false 快照空），其余 6 张不变，邻表仍 7 张。
        var stillNo = new[] { "SW43", "ASH73", "GOF97", "SOR31", "TL27", "SOR43", "GOF43" };
        var noBad = new List<string>();
        for (int i = 0; i < stillNo.Length; i++)
        {
            var c = Get(pool, stillNo[i]); if (c == null) { noBad.Add(stillNo[i] + "(absent)"); continue; }
            bool o = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(c); bool hasSnap = !Empty(RuleCore.StructuredAtomRowComposerSnapshotForTest(c));
            if (o || hasSnap) noBad.Add(stillNo[i] + "(owns=" + o + ",snap=" + hasSnap + ")");
        }
        R.Ok(noBad.Count == 0, "data.otherTa90Ta110Neighbors.stillNotClaimedByV23", "n=" + stillNo.Length + " bad=" + string.Join(";", noBad.ToArray()));
        R.Ok(AllZero(Now()), "data.neighborProbes.zeroCountersZeroDrift", KD(Now(), Now()));
        ResetMine();
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════════════
    //  POS · ta90 自然路径：SOR46 真 truth（零修改）
    // ══════════════════════════════════════════════════════════════════════════════════════════════════════════
    static void PosSor46Damaged(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 1); var p0 = ctx.Players[0]; var card = Get(pool, IdSor46);
        var chosen = Place(ctx, 0, 2, Troop("B530_SOR46_D", 2, 5, 1)); var ally = Place(ctx, 0, 6, Troop("B530_SOR46_ALLY", 3, 5, 1)); var foe = Place(ctx, 1, 1, Troop("B530_SOR46_FOE", 2, 4, 1));
        if (card == null || chosen == null || ally == null || foe == null) { R.Ok(false, "pos.SOR46.damaged.setup", "missing"); return; }
        chosen.Health = 2;
        string sAlly = Stats(ally), sFoe = Stats(foe), sHero0 = Stats(p0.Warlord), sHero1 = Stats(ctx.Players[1].Warlord);
        int energy0 = p0.Energy, disc0 = p0.Discard.Count, ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; Kit k0 = Now();
        int code = PlayTacticAt(ctx, card, 2);
        const string p = "pos.SOR46.damaged.";
        R.Ok(code == RuleCodes.OK && p0.Energy == energy0 - 2 && p0.Hand.Count == 0 && p0.Discard.Count == disc0 + 1, p + "naturalPlayCard.OK.cost2Paid.leftHand.discard1", "code=" + code + " energy " + energy0 + "→" + p0.Energy + " hand=" + p0.Hand.Count + " discard=" + p0.Discard.Count);
        // row0 ta30_chosen：flank(460) 永久；row1 ta90 cond40 damaged 命中选定目标：blast(350) 值3 EOT（限时 TempBuff + TraitEffect 记录）。
        R.Ok(chosen.Health == 2 && chosen.IsAlive && chosen.KwValue("flank") == 1 && chosen.KwValue("blast") == 3 && TempCount(chosen) == 1 && TraitCount(chosen) == 2 && HasTemp(chosen, true, "blast", 3, 0, false, true),
            p + "chosen.ta90Hit.flank1Permanent_then_blast3EOT.tempBlast3", Stats(chosen));
        R.Ok(Stats(ally) == sAlly && Stats(foe) == sFoe && Stats(p0.Warlord) == sHero0 && Stats(ctx.Players[1].Warlord) == sHero1, p + "onlyChosenAffected.allyEnemyHeroesUntouched", Stats(ally) + " | " + Stats(foe));
        R.Ok(Delta(k0, Now(), 1, 2, 2, 0, 0, 0, 0, 2), p + "counters.runs1_steps2_hits2_declined0_traitHits2.oldZero", KD(k0, Now()));
        R.Ok(ctx.RandomNumbersIndex == ri0 && Drift == 0, p + "zeroRng.noDrift", "ri " + ri0 + "→" + ctx.RandomNumbersIndex + " drift=" + Drift);
        int iFlank = LogIdx(ctx, ev0, "原子引擎[RowComposer]·SOR46·step0：「B530_SOR46_D」 ca30 buffOthers addTrait(3) flank(460)");
        int iBlast = LogIdx(ctx, ev0, "原子引擎[RowComposer]·SOR46·step1：「B530_SOR46_D」 ca30 buffOthers addTrait(3) blast(350) traitValue=3");
        int iSum = LogIdx(ctx, ev0, "原子引擎[RowComposer]·SOR46·tactic：v23 通用行序列组合结算完成 2 步");
        R.Ok(iFlank >= 0 && iBlast > iFlank && iSum > iBlast && CountLog(ctx, ev0, "原子引擎[RowComposer]") == 5 && CountLog(ctx, ev0, "战术卡：「") == 0,
            p + "logs.truthOrderFlankThenBlast.5linesOurs.noLegacy", "flank@" + iFlank + " blast@" + iBlast + " sum@" + iSum + " ours=" + CountLog(ctx, ev0, "原子引擎[RowComposer]") + " legacy=" + CountLog(ctx, ev0, "战术卡：「"));
        R.Ok(LogAt(ctx, iBlast).Contains("已施加 KwValue 0→3 限时TempBuff 0→1 timingBits=1") && LogAt(ctx, iFlank).Contains("已施加 KwValue 0→1 永久无 TempBuff"), p + "log.flankPermanent.blastTemporary", LogAt(ctx, iFlank) + " || " + LogAt(ctx, iBlast));
        // 本回合结束：blast(3, EOT) 撤；flank(460, 永久) 保留；计数不因到期变化。
        Kit k1 = Now(); EndAndPump(ctx);
        R.Ok(ctx.Active == 1 && chosen.KwValue("blast") == 0 && chosen.KwValue("flank") == 1 && TempCount(chosen) == 0 && TraitCount(chosen) == 1 && Delta(k0, Now(), 1, 2, 2, 0, 0, 0, 0, 2) && ctx.RandomNumbersIndex == ri0,
            p + "ownEndTurn.blast3Expired.flank1Kept.countersUnchanged.zeroRng", Stats(chosen) + " " + KD(k1, Now()));
        ResetMine();
    }

    static void PosSor46Healthy(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 2); var p0 = ctx.Players[0]; var card = Get(pool, IdSor46);
        var chosen = Place(ctx, 0, 2, Troop("B530_SOR46_H", 2, 5, 1)); var ally = Place(ctx, 0, 6, Troop("B530_SOR46_ALLYH", 3, 5, 1)); var foe = Place(ctx, 1, 1, Troop("B530_SOR46_FOEH", 2, 4, 1));
        if (card == null || chosen == null || ally == null || foe == null) { R.Ok(false, "pos.SOR46.healthy.setup", "missing"); return; }
        string sAlly = Stats(ally), sFoe = Stats(foe); int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; Kit k0 = Now();
        int code = PlayTacticAt(ctx, card, 2);
        const string p = "pos.SOR46.healthy.";
        R.Ok(code == RuleCodes.OK && p0.Energy == 18 && p0.Discard.Count == 1, p + "naturalPlayCard.OK.cost2Paid", "code=" + code + " energy=" + p0.Energy);
        R.Ok(chosen.Health == 5 && chosen.MaxHealth == 5 && chosen.KwValue("flank") == 1 && chosen.KwValue("blast") == 0 && TempCount(chosen) == 0 && TraitCount(chosen) == 1,
            p + "ta90Cond40NotMet.emptyTargetsOnlyFlank1.blast0NoTemp", Stats(chosen));
        R.Ok(Stats(ally) == sAlly && Stats(foe) == sFoe, p + "othersUntouched", Stats(ally));
        R.Ok(Delta(k0, Now(), 1, 2, 1, 0, 0, 0, 0, 1), p + "counters.runs1_steps2_hits1_traitHits1.step1EmptyNotDeclinedSinceTotalHits1", KD(k0, Now()));
        R.Ok(ctx.RandomNumbersIndex == ri0 && Drift == 0, p + "zeroRng.noDrift", "ri " + ri0 + "→" + ctx.RandomNumbersIndex);
        int iEmpty = LogIdx(ctx, ev0, "原子引擎[RowComposer]·SOR46·step1：ca30 buffOthers untilEndOfTurn(本回合末撤) addTrait(3) blast(350) traitValue=3");
        R.Ok(iEmpty >= 0 && LogAt(ctx, iEmpty).Contains("目标 0 个 · 成功 0") && CountLog(ctx, ev0, "原子引擎[RowComposer]") == 4, p + "log.step1ta90Empty.target0.success0.noBlast", "iEmpty=" + iEmpty + " " + LogAt(ctx, iEmpty));
        ResetMine();
    }

    static void PosSor46ChosenNull(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 3); var card = Get(pool, IdSor46); var ally = Place(ctx, 0, 6, Troop("B530_SOR46_NULLALLY", 3, 5, 1));
        if (card == null || ally == null) { R.Ok(false, "pos.SOR46.nullChosen.setup", "missing"); return; }
        string sAlly = Stats(ally); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; Kit k0 = Now(); int fired = -1;
        bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, card, null, out fired);
        const string p = "pos.SOR46.nullChosen.";
        R.Ok(claimed && fired == 0, p + "ta30EmptyAndta90Empty.wholeCardRunsNoOp", "claimed=" + claimed + " fired=" + fired);
        R.Ok(Delta(k0, Now(), 1, 2, 0, 1, 0, 0, 0, 0), p + "counters.runs1_steps2_hits0_declined1.zeroOldCounters", KD(k0, Now()));
        R.Ok(Stats(ally) == sAlly && ctx.RandomNumbersIndex == ri0 && Drift == 0, p + "noStateRngDrift.allyUntouched", Stats(ally));
        int i0 = LogIdx(ctx, ev0, "原子引擎[RowComposer]·SOR46·step0：ca30 buffOthers 永久 addTrait(3) flank(460)");
        int i1 = LogIdx(ctx, ev0, "原子引擎[RowComposer]·SOR46·step1：ca30 buffOthers untilEndOfTurn(本回合末撤) addTrait(3) blast(350)");
        R.Ok(i0 >= 0 && i1 > i0 && LogAt(ctx, i0).Contains("目标 0 个 · 成功 0") && LogAt(ctx, i1).Contains("目标 0 个 · 成功 0"), p + "logs.bothRowsTarget0", LogAt(ctx, i0) + " || " + LogAt(ctx, i1));
        ResetMine();
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════════════
    //  NEG · SOR46 真卡条件格：未支持条件形状层 NotMine；已映射条件运行期 Indeterminate 整卡不执行
    // ══════════════════════════════════════════════════════════════════════════════════════════════════════════
    static void NegSor46Conditions(OwnerAssertReporter R, List<CardDef> pool)
    {
        var card = Get(pool, IdSor46); var tc = CardAbilitiesTruth.Find(IdSor46);
        if (card == null || tc == null || tc.abilities == null || tc.abilities.Length != 1 || tc.abilities[0].logic == null || tc.abilities[0].logic.Length != 2) { R.Ok(false, "neg.SOR46.cond.setup", "missing"); return; }
        var crit = tc.abilities[0].logic[1].targetCriteria; CardDef.ConditionSpec row = null; var conds = card.Conditions;
        if (conds != null) for (int i = 0; i < conds.Count; i++) { var r = conds[i]; if (r != null && r.Role == "target" && r.Ability == 0 && r.Logic == 1) row = r; }
        int oCond = crit.conditionsFilter, oEx = crit.excludeCondition; int oRowCond = row != null ? row.Condition : -2; bool oRowEx = row != null && row.Exclude; string oRowName = row != null ? row.Name : null;
        bool setup = crit.conditionsFilter == 40 && crit.excludeCondition == 0 && row != null && row.Condition == 40 && !row.Exclude && row.Name == "damaged";
        R.Ok(setup, "neg.SOR46.cond.setup.truth40.runtimeTargetRow40", "truth=" + crit.conditionsFilter + "/" + crit.excludeCondition + " row=" + (row == null ? "null" : row.Condition + "/" + row.Exclude + "/" + row.Name));
        if (!setup) return;
        try
        {
            // ① 未支持条件（Kind=OriginalUnhandled）：形状层 NotMine，整卡不认领、零计数零 Drift 零 RNG 零状态。
            ResetMine();
            crit.conditionsFilter = 310;
            string why = WhyOf(Why90Mi, crit);
            R.Ok(why != null && why.IndexOf("conditionsFilter=310", StringComparison.Ordinal) >= 0 && why.IndexOf("OriginalUnhandled", StringComparison.Ordinal) >= 0, "neg.SOR46.cond310.shapeNotMine", "why=" + (why ?? "null"));
            bool owns = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card); var snap = RuleCore.StructuredAtomRowComposerSnapshotForTest(card);
            R.Ok(!owns && Empty(snap) && Drift == 0 && MineZero(Now()), "neg.SOR46.cond310.gateFalse.emptySnapshot.zeroDrift", "owns=" + owns + " snap=" + (snap == null ? -1 : snap.Length) + " " + KD(Now(), Now()));
            var ctx = Ctx(pool, SeedBase + 11); var chosen = Place(ctx, 0, 2, Troop("B530_NEG310_CH", 2, 5, 1)); chosen.Health = 2; string before = Stats(chosen); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; int fired = -1;
            bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, card, chosen, out fired);
            R.Ok(!claimed && fired == 0 && AllZero(Now()) && Stats(chosen) == before && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[RowComposer]") == 0,
                "neg.SOR46.cond310.executionNotClaimed.zeroCountersOldCountersRngNoLog.noHalfExecute", "claimed=" + claimed + " fired=" + fired + " " + KD(Now(), Now()) + " chosen{" + Stats(chosen) + "}");
            crit.conditionsFilter = oCond;
            R.Ok(crit.conditionsFilter == 40 && RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card), "neg.SOR46.cond310.restored.claimsAgain", "cond=" + crit.conditionsFilter);
            // ② 已映射条件 110（Kind=Ok）但本局无施法者载体 ⇒ ConditionEval=null ⇒ Resolver Indeterminate：形状/投影仍通过，运行期预解整卡拒认（row0 已解出也不执行）。
            ResetMine();
            crit.conditionsFilter = 110; row.Condition = 110; row.Name = "protectedFromAttackDamage";
            bool owns110 = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card); int driftAfterGate = Drift;
            R.Ok(owns110 && driftAfterGate == 0 && MineZero(Now()), "neg.SOR46.cond110.mappedKindOk.stillCompilesAndProjects.zeroCountersDrift", "owns=" + owns110 + " drift=" + driftAfterGate + " " + KD(Now(), Now()));
            var ctx2 = Ctx(pool, SeedBase + 12); var ch2 = Place(ctx2, 0, 2, Troop("B530_NEG110_CH", 2, 5, 1)); var other = Place(ctx2, 0, 1, Troop("B530_NEG110_OTHER", 3, 5, 1)); ch2.Health = 2;
            string before2 = Stats(ch2), beforeOther = Stats(other); int ri2 = ctx2.RandomNumbersIndex, ev2 = ctx2.Events.Count; int fired2 = -1;
            bool claimed2 = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx2, 0, card, ch2, out fired2);
            R.Ok(!claimed2 && fired2 == 0, "neg.SOR46.cond110.runtimeIndeterminate.notClaimed.fired0", "claimed=" + claimed2 + " fired=" + fired2);
            R.Ok(Delta(Now(), Now(), 0, 0, 0, 0, 0, 0, 0, 0) && Runs == 0 && Steps == 0 && Hits == 0 && Declined == 0 && Heals == 0 && TraitHits == 0 && Drift == 0 && ctx2.RandomNumbersIndex == ri2 && OldZero(Now()),
                "neg.SOR46.cond110.zeroCountersZeroRngZeroDrift.oldZero", KD(Now(), Now()) + " ri " + ri2 + "→" + ctx2.RandomNumbersIndex);
            R.Ok(Stats(ch2) == before2 && Stats(other) == beforeOther, "neg.SOR46.cond110.noPartial.row0FlankNotApplied.row1BlastNotApplied", Stats(ch2));
            int iFail = LogIdx(ctx2, ev2, "ResolveUnitTargets 状态=Indeterminate");
            R.Ok(iFail >= 0 && CountLog(ctx2, ev2, "原子引擎[RowComposer]·SOR46·step0") == 0 && CountLog(ctx2, ev2, "v23 通用行序列组合结算完成") == 0,
                "neg.SOR46.cond110.logIndeterminate.noStepExecuted", "iFail=" + iFail + " " + LogAt(ctx2, iFail));
        }
        finally
        {
            crit.conditionsFilter = oCond; crit.excludeCondition = oEx;
            if (row != null) { row.Condition = oRowCond; row.Exclude = oRowEx; row.Name = oRowName; }
        }
        ResetMine();
        R.Ok(crit.conditionsFilter == 40 && row != null && row.Condition == 40 && row.Name == "damaged" && RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card), "neg.SOR46.cond.finallyRestored.claimsAgain", "truth=" + crit.conditionsFilter + " row=" + (row == null ? "null" : row.Condition + "/" + row.Name));
        ResetMine();
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════════════
    //  POS · 合成 truth DTO：TL43 Augmented Ferocity（真卡/真原子 Heal3 + AddStats melee+2 EOT）改为 row0 ta90 / row1 ta110
    // ══════════════════════════════════════════════════════════════════════════════════════════════════════════
    static CardAbilitiesTruth.CardDto _tl43Tc;
    static CardAbilitiesTruth.CriteriaDto _tl43C0, _tl43C1;
    static CardDef.CountSetSpec _tl43R0, _tl43R1;
    static bool _tl43Captured;
    static void CaptureTl43(List<CardDef> pool)
    {
        if (_tl43Captured) return;
        var card = Get(pool, IdTl43); _tl43Tc = CardAbilitiesTruth.Find(IdTl43);
        if (card == null || _tl43Tc == null) return;
        _tl43C0 = _tl43Tc.abilities[0].logic[0].targetCriteria; _tl43C1 = _tl43Tc.abilities[0].logic[1].targetCriteria;
        _tl43R0 = card.AbilityTargetCriteriaAt(0, 0); _tl43R1 = card.AbilityTargetCriteriaAt(0, 1);
        _tl43Captured = _tl43C0 != null && _tl43C1 != null && _tl43R0 != null && _tl43R1 != null;
    }
    /// <summary>合成 truth DTO + 同步运行期 CountSetSpec：row0 ta90(friendly,minions) Heal3；row1 ta110(friendly,minions,可选 hero/keyword,maxTargets/method) AddStats melee+2 EOT。enabled=false 完整还原 TL43 原值。</summary>
    static void SetTl43(bool enabled, int maxTargets, int method, int keywordFilter, int includeHero)
    {
        if (!_tl43Captured) return;
        int ta1 = enabled ? 110 : 30, f1 = enabled ? 1 : 0, m1 = enabled ? 1 : 0, h1 = enabled ? includeHero : 0, kw1 = enabled ? keywordFilter : 0, mt1 = enabled ? maxTargets : 0, me1 = enabled ? method : 0;
        _tl43C0.targetsAffected = enabled ? 90 : 30; _tl43C0.friendlyUnits = enabled ? 1 : 0; _tl43C0.enemyUnits = 0; _tl43C0.includeMinions = enabled ? 1 : 0; _tl43C0.includeHero = 0; _tl43C0.includeRemnants = 0; _tl43C0.keywordFilter = 0; _tl43C0.maxTargets = 0; _tl43C0.targetSelectMethod = 0;
        _tl43R0.TargetsAffected = enabled ? 90 : 30; _tl43R0.FriendlyUnits = enabled ? 1 : 0; _tl43R0.EnemyUnits = 0; _tl43R0.IncludeMinions = enabled ? 1 : 0; _tl43R0.IncludeHero = 0; _tl43R0.IncludeRemnants = 0; _tl43R0.KeywordFilter = 0; _tl43R0.MaxTargets = 0; _tl43R0.TargetSelectMethod = 0;
        _tl43C1.targetsAffected = ta1; _tl43C1.friendlyUnits = f1; _tl43C1.enemyUnits = 0; _tl43C1.includeMinions = m1; _tl43C1.includeHero = h1; _tl43C1.includeRemnants = 0; _tl43C1.keywordFilter = kw1; _tl43C1.maxTargets = mt1; _tl43C1.targetSelectMethod = me1;
        _tl43R1.TargetsAffected = ta1; _tl43R1.FriendlyUnits = f1; _tl43R1.EnemyUnits = 0; _tl43R1.IncludeMinions = m1; _tl43R1.IncludeHero = h1; _tl43R1.IncludeRemnants = 0; _tl43R1.KeywordFilter = kw1; _tl43R1.MaxTargets = mt1; _tl43R1.TargetSelectMethod = me1;
    }
    static int FindSeedForRawParity(List<CardDef> pool, int wantParity, int start)
    {
        for (int s = start; s < start + 80; s++)
        {
            var c = Ctx(pool, s); int v = c.RandomNumbers[c.RandomNumbersIndex % c.RandomNumbers.Length] % 2;
            if (v == wantParity) return s;
        }
        return -1;
    }

    static void PosTl43AllNeighborsOrder(OwnerAssertReporter R, List<CardDef> pool)
    {
        SetTl43(true, 0, 0, 0, 1);
        var tl43 = Get(pool, IdTl43);
        bool gate = tl43 != null && RuleCore.StructuredAtomOwnsRowComposerTacticForTest(tl43);
        R.Ok(gate, "syn.TL43.ta90ta110.gateClaims.mutatedTruthAndRuntimeProjectionMatch", "gate=" + gate);
        if (!gate) return;
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 21); var p0 = ctx.Players[0];
        var a = Place(ctx, 0, 3, Troop("B530_A_INNER", 2, 5, 1)); var chosen = Place(ctx, 0, 2, Troop("B530_CHOSEN", 2, 5, 1)); var c = Place(ctx, 0, 1, Troop("B530_C_OUTER", 3, 5, 1)); var d = Place(ctx, 0, 0, Troop("B530_D_FAR", 4, 5, 1)); var foe = Place(ctx, 1, 5, Troop("B530_FOE2", 2, 4, 1));
        if (tl43 == null || a == null || chosen == null || c == null || d == null || foe == null) { R.Ok(false, "syn.TL43.allNeighbors.setup", "missing"); return; }
        chosen.Health = 2; string sD = Stats(d), sFoe = Stats(foe), sHero0 = Stats(p0.Warlord), sHero1 = Stats(ctx.Players[1].Warlord);
        int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; Kit k0 = Now();
        int code = PlayTacticAt(ctx, tl43, 2);
        const string p = "syn.TL43.allNeighbors.";
        R.Ok(code == RuleCodes.OK && p0.Energy == 17 && p0.Discard.Count == 1, p + "naturalPlayCard.OK.cost3Paid.row0ta90Heal_row1ta110Adjacent", "code=" + code + " energy=" + p0.Energy);
        // row0 ta90 Heal3：只命中选定受伤目标；row1 ta110：锚点相邻原序 [外侧 C, 内侧 A]，两者 +2 近战 EOT；锚点自己不吃 stats。
        R.Ok(chosen.Health == 5 && chosen.MaxHealth == 5 && chosen.Attack == 2 && TempCount(chosen) == 0 && TraitCount(chosen) == 0, p + "chosen.row0ta90Heal3actualOnly.notInOwnAdjacentStats", Stats(chosen));
        R.Ok(c.Attack == 5 && c.TempBuffs != null && HasTemp(c, false, "attack", 2, 0, false, false) && TraitCount(c) == 0 && a.Attack == 4 && a.TempBuffs != null && HasTemp(a, false, "attack", 2, 0, false, false) && TraitCount(a) == 0,
            p + "adjacentOuterC_and_innerA.bothMeleePlus2EOT.anchorExcluded", "C{" + Stats(c) + "} A{" + Stats(a) + "}");
        R.Ok(Stats(d) == sD && Stats(foe) == sFoe && Stats(p0.Warlord) == sHero0 && Stats(ctx.Players[1].Warlord) == sHero1, p + "nonAdjacentD_foe_heroes_untouched", Stats(d) + " | " + Stats(foe));
        R.Ok(Delta(k0, Now(), 1, 2, 3, 0, 1, 3, 2, 0), p + "counters.runs1_steps2_hits3_heals1_healActual3_statHits2.oldZero", KD(k0, Now()));
        R.Ok(ctx.RandomNumbersIndex == ri0 && Drift == 0, p + "zeroRng.noDrift", "ri " + ri0 + "→" + ctx.RandomNumbersIndex + " drift=" + Drift);
        // 相邻原序：MobEvent300Rules.AdjacentUnits 对位于内侧索引1的随从先取外侧(C)再取内侧(A)；日志施加顺序同目标表顺序。
        int iC = LogIdx(ctx, ev0, "「B530_C_OUTER」 ca30 buffOthers untilEndOfTurn(本回合末撤) addStats melee+2");
        int iA = LogIdx(ctx, ev0, "「B530_A_INNER」 ca30 buffOthers untilEndOfTurn(本回合末撤) addStats melee+2");
        int iHeal = LogIdx(ctx, ev0, "原子引擎[RowComposer]·TL43·step0：「B530_CHOSEN」 ca20 doHeal 固定 3");
        int iSum = LogIdx(ctx, ev0, "原子引擎[RowComposer]·TL43·tactic：v23 通用行序列组合结算完成 2 步");
        R.Ok(iHeal >= 0 && iC > iHeal && iA > iC && iSum > iA && CountLog(ctx, ev0, "原子引擎[RowComposer]") == 6 && CountLog(ctx, ev0, "战术卡：「") == 0 && CountLog(ctx, ev0, "「B530_D_FAR」 ca30") == 0 && CountLog(ctx, ev0, "「B530_CHOSEN」 ca30") == 0,
            p + "logs.truthOrderHeal_thenOuterC_thenInnerA.summary.anchorAndFarAbsent", "heal@" + iHeal + " C@" + iC + " A@" + iA + " sum@" + iSum + " ours=" + CountLog(ctx, ev0, "原子引擎[RowComposer]"));
        R.Ok(CountLog(ctx, ev0, "目标 2 个 · 成功 2") >= 1 && LogAt(ctx, iSum).Contains("fired=3 runs=1 steps=2 hits=3 declined=0 drift=0 heals=1 healActual=3 statHits=2 traitHits=0"), p + "log.ta110TargetCount2.summaryCounters", LogAt(ctx, iSum));
        // EOT 到期：A/C 的近战 +2 撤销，锚点治疗永久保留；计数/RNG 不变。
        Kit k1 = Now(); EndAndPump(ctx);
        R.Ok(ctx.Active == 1 && a.Attack == 2 && c.Attack == 3 && TempCount(a) == 0 && TempCount(c) == 0 && chosen.Health == 5 && chosen.Attack == 2 && Delta(k0, Now(), 1, 2, 3, 0, 1, 3, 2, 0) && ctx.RandomNumbersIndex == ri0,
            p + "ownEndTurn.adjacentStatsExpired.healKept.countersUnchanged.zeroRng", "A{" + Stats(a) + "} C{" + Stats(c) + "} CH{" + Stats(chosen) + "} " + KD(k1, Now()));
        ResetMine();
    }

    /// <summary>随机裁剪：method0/4 + maxTargets1，池=[C外侧,A内侧] 两员；命中者必须等于预烧表随机下标所指，RNG 游标恰 +1。</summary>
    static void PosTl43RandomTrim(OwnerAssertReporter R, List<CardDef> pool, int method, int wantParity)
    {
        SetTl43(true, 1, method, 0, 1);
        var tl43 = Get(pool, IdTl43); int seed = FindSeedForRawParity(pool, wantParity, SeedBase + 30 + method * 7 + wantParity * 3);
        if (tl43 == null || seed < 0) { R.Ok(false, "syn.TL43.random.m" + method + ".setup", "seed=" + seed); return; }
        ResetMine();
        var ctx = Ctx(pool, seed); var p0 = ctx.Players[0];
        var a = Place(ctx, 0, 3, Troop("B530R_A", 2, 5, 1)); var chosen = Place(ctx, 0, 2, Troop("B530R_CH", 2, 5, 1)); var c = Place(ctx, 0, 1, Troop("B530R_C", 3, 5, 1)); var d = Place(ctx, 0, 0, Troop("B530R_D", 4, 5, 1));
        if (a == null || chosen == null || c == null || d == null) { R.Ok(false, "syn.TL43.random.m" + method + ".places", "missing"); return; }
        chosen.Health = 2; int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; int raw = ctx.RandomNumbers[ri0 % ctx.RandomNumbers.Length]; int expectIdx = raw % 2; bool wantA = expectIdx == 1; Kit k0 = Now();
        int code = PlayTacticAt(ctx, tl43, 2);
        string p = "syn.TL43.random.method" + method + ".mt1.poolC_A.";
        R.Ok(code == RuleCodes.OK && ctx.RandomNumbersIndex == ri0 + 1, p + "naturalPlayCard.OK.rngCursorPlusExactly1", "code=" + code + " ri " + ri0 + "→" + ctx.RandomNumbersIndex + " raw=" + raw + " idx=" + expectIdx);
        bool aBuffed = a.Attack == 4 && TempCount(a) == 1, cBuffed = c.Attack == 5 && TempCount(c) == 1;
        R.Ok(wantA ? (aBuffed && !cBuffed) : (cBuffed && !aBuffed), p + "exactlyOneUniformDraw.matchesPrewarmedRandomIndex" + expectIdx, "want=" + (wantA ? "A(inner idx1)" : "C(outer idx0)") + " A{" + Stats(a) + "} C{" + Stats(c) + "}");
        R.Ok(chosen.Health == 5 && chosen.Attack == 2 && TempCount(chosen) == 0 && d.Attack == 4 && TempCount(d) == 0, p + "anchorHealedNotStats.nonAdjacentDUnchanged", Stats(chosen) + " | " + Stats(d));
        R.Ok(Delta(k0, Now(), 1, 2, 2, 0, 1, 3, 1, 0), p + "counters.runs1_steps2_hits2_heals1_healActual3_statHits1", KD(k0, Now()));
        R.Ok(Drift == 0 && CountLog(ctx, ev0, "原子引擎[RowComposer]") == 5 && CountLog(ctx, ev0, "目标 1 个 · 成功 1") >= 1 && CountLog(ctx, ev0, "战术卡：「") == 0, p + "drift0.logs5.ta110Target1Only.noLegacy", "ours=" + CountLog(ctx, ev0, "原子引擎[RowComposer]") + " target1=" + CountLog(ctx, ev0, "目标 1 个 · 成功 1"));
        ResetMine();
    }

    static void PosTl43DeterministicTrim(OwnerAssertReporter R, List<CardDef> pool)
    {
        // method7 firstAdded：不掷骰，取已筛池表头（外侧 C 先于内侧 A）⇒ 只 buff C。
        SetTl43(true, 1, 7, 0, 1);
        var tl43 = Get(pool, IdTl43); if (tl43 == null) { R.Ok(false, "syn.TL43.m7.setup", "missing"); return; }
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 40);
        var a = Place(ctx, 0, 3, Troop("B530S_A", 2, 5, 1)); var chosen = Place(ctx, 0, 2, Troop("B530S_CH", 2, 5, 1)); var c = Place(ctx, 0, 1, Troop("B530S_C", 3, 5, 1));
        if (a == null || chosen == null || c == null) { R.Ok(false, "syn.TL43.m7.places", "missing"); return; }
        chosen.Health = 2; int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; Kit k0 = Now(); int code = PlayTacticAt(ctx, tl43, 2);
        const string p = "syn.TL43.deterministic.method7.mt1.";
        R.Ok(code == RuleCodes.OK && ctx.RandomNumbersIndex == ri0 && Drift == 0, p + "naturalPlayCard.OK.zeroRng", "code=" + code + " ri " + ri0 + "→" + ctx.RandomNumbersIndex);
        R.Ok(c.Attack == 5 && TempCount(c) == 1 && a.Attack == 2 && TempCount(a) == 0 && chosen.Health == 5 && chosen.Attack == 2, p + "firstKeptOuterCOnly.innerANot.anchorHealed", "C{" + Stats(c) + "} A{" + Stats(a) + "} CH{" + Stats(chosen) + "}");
        R.Ok(Delta(k0, Now(), 1, 2, 2, 0, 1, 3, 1, 0) && CountLog(ctx, ev0, "原子引擎[RowComposer]") == 5 && CountLog(ctx, ev0, "目标 1 个 · 成功 1") >= 1, p + "countersAndLogs.target1", KD(k0, Now()));
        ResetMine();
    }

    static void PosTl43Boundary(OwnerAssertReporter R, List<CardDef> pool)
    {
        var tl43 = Get(pool, IdTl43); if (tl43 == null) { R.Ok(false, "syn.TL43.boundary.setup", "missing"); return; }
        // ① 贴督军格（内侧 slot3）：邻居原序 [外侧 slot2, 己方督军]；includeHero=1 ⇒ 两者都命中（督军 also +2 近战 EOT）。
        SetTl43(true, 0, 0, 0, 1);
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 41); var p0 = ctx.Players[0];
        var outer = Place(ctx, 0, 2, Troop("B530B_OUTER", 3, 5, 1)); var chosen = Place(ctx, 0, 3, Troop("B530B_CH", 2, 5, 1));
        if (outer == null || chosen == null) { R.Ok(false, "syn.TL43.boundary.inner.places", "missing"); return; }
        chosen.Health = 2; int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int code = PlayTacticAt(ctx, tl43, 3);
        const string p1 = "syn.TL43.boundary.innerSlot3.";
        R.Ok(code == RuleCodes.OK && outer.Attack == 5 && TempCount(outer) == 1 && p0.Warlord.Attack == 2 && TempCount(p0.Warlord) == 1 && chosen.Health == 5 && chosen.Attack == 2 && TempCount(chosen) == 0 && ctx.Players[1].Warlord.Attack == 0,
            p1 + "neighborsOuterSlot2_and_friendlyHero0.bothBuffWithIncludeHero1.anchorHealedOnly", "outer{" + Stats(outer) + "} hero0{" + Stats(p0.Warlord) + "} CH{" + Stats(chosen) + "} hero1{" + Stats(ctx.Players[1].Warlord) + "}");
        R.Ok(Delta(k0, Now(), 1, 2, 3, 0, 1, 3, 2, 0) && ctx.RandomNumbersIndex == ri0 && Drift == 0, p1 + "countersHits3_statHits2.zeroRng", KD(k0, Now()));
        int iOuter = LogIdx(ctx, ev0, "「B530B_OUTER」 ca30 buffOthers untilEndOfTurn(本回合末撤) addStats melee+2");
        int iHero = LogIdx(ctx, ev0, "「B530_HERO0」 ca30 buffOthers untilEndOfTurn(本回合末撤) addStats melee+2");
        R.Ok(iOuter > 0 && iHero > iOuter && CountLog(ctx, ev0, "目标 2 个 · 成功 2") >= 1, p1 + "logOrder.outerThenWarlord.target2", "outer@" + iOuter + " hero@" + iHero);
        ResetMine();
        // ② 最外侧边界 slot0：只有内侧 slot1 一个邻居；越界外侧无候选。
        SetTl43(true, 0, 0, 0, 1);
        ResetMine();
        ctx = Ctx(pool, SeedBase + 42);
        var only = Place(ctx, 0, 1, Troop("B530E_ONLY", 3, 5, 1)); chosen = Place(ctx, 0, 0, Troop("B530E_CH", 2, 5, 1));
        if (only == null || chosen == null) { R.Ok(false, "syn.TL43.boundary.outer.places", "missing"); return; }
        chosen.Health = 2; ev0 = ctx.Events.Count; ri0 = ctx.RandomNumbersIndex; Kit k0b = Now(); code = PlayTacticAt(ctx, tl43, 0);
        const string p2 = "syn.TL43.boundary.outerSlot0.";
        R.Ok(code == RuleCodes.OK && only.Attack == 5 && TempCount(only) == 1 && chosen.Health == 5 && chosen.Attack == 2 && TempCount(chosen) == 0 && ctx.Players[0].Warlord.Attack == 0 && ctx.Players[1].Board[BoardSpec.WarlordSlot].Attack == 0,
            p2 + "onlyInnerSlot1Buff.outerBeyondBoardAbsent.heroesUntouched", "only{" + Stats(only) + "} CH{" + Stats(chosen) + "} hero0{" + Stats(ctx.Players[0].Warlord) + "}");
        R.Ok(Delta(k0b, Now(), 1, 2, 2, 0, 1, 3, 1, 0) && ctx.RandomNumbersIndex == ri0 && Drift == 0 && CountLog(ctx, ev0, "目标 1 个 · 成功 1") >= 1, p2 + "counters.zeroRng.target1", KD(k0b, Now()));
        ResetMine();
    }

    static void PosTl43DeadNeighbor(OwnerAssertReporter R, List<CardDef> pool)
    {
        SetTl43(true, 0, 0, 0, 1);
        var tl43 = Get(pool, IdTl43); if (tl43 == null) { R.Ok(false, "syn.TL43.deadNeighbor.setup", "missing"); return; }
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 43);
        var dead = Place(ctx, 0, 3, Troop("B530X_DEADN", 2, 5, 1)); var chosen = Place(ctx, 0, 2, Troop("B530X_CH", 2, 5, 1)); var alive = Place(ctx, 0, 1, Troop("B530X_ALIVEN", 3, 5, 1));
        if (dead == null || chosen == null || alive == null) { R.Ok(false, "syn.TL43.deadNeighbor.places", "missing"); return; }
        dead.Health = 0; chosen.Health = 2; string sDead = Stats(dead); int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int code = PlayTacticAt(ctx, tl43, 2);
        const string p = "syn.TL43.deadNeighbor.";
        R.Ok(!dead.IsAlive && dead.IsRemnant == false && code == RuleCodes.OK, p + "naturalPlayCard.OK.deadNonRemnantStillOnBoardList", "code=" + code + " dead{" + Stats(dead) + "}");
        // 锚点活着 ⇒ ta110 邻居原表 [外侧 slot1 alive, 内侧 slot3 dead] 不预滤死活：死邻居进最终目标表（日志逐目标「未施加」），唯一原语拒施 ⇒ 不计 statHits。
        R.Ok(alive.Attack == 5 && TempCount(alive) == 1 && Stats(dead) == sDead && TempCount(dead) == 0 && chosen.Health == 5 && chosen.Attack == 2, p + "aliveNeighborBuffed.deadNeighborInTableButPrimitiveDeclined.anchorHealedOnly", "alive{" + Stats(alive) + "} dead{" + Stats(dead) + "} CH{" + Stats(chosen) + "}");
        R.Ok(Delta(k0, Now(), 1, 2, 2, 0, 1, 3, 1, 0) && ctx.RandomNumbersIndex == ri0 && Drift == 0, p + "counters.hits2_heal1_statHits1.deadNotHit.zeroRng", KD(k0, Now()));
        int iAlive = LogIdx(ctx, ev0, "「B530X_ALIVEN」 ca30 buffOthers untilEndOfTurn(本回合末撤) addStats melee+2");
        int iDead = LogIdx(ctx, ev0, "「B530X_DEADN」 ca30 buffOthers untilEndOfTurn(本回合末撤) addStats melee+2");
        R.Ok(iAlive > 0 && iDead > iAlive && LogAt(ctx, iDead).Contains("未施加（已死/残骸/无可变属性等）") && CountLog(ctx, ev0, "目标 2 个 · 成功 1") >= 1 && CountLog(ctx, ev0, "「B530X_DEADN」 ca20") == 0,
            p + "logs.deadNeighborReceivedTargetLogAfterAlive.notHealed.target2success1", "alive@" + iAlive + " dead@" + iDead + " " + LogAt(ctx, iDead));
        ResetMine();
    }

    static void PosTl43KeywordFilter(OwnerAssertReporter R, List<CardDef> pool)
    {
        // 组合筛选：row1 ta110 friendly minions + keywordFilter=5(infantry) —— 相邻载具(KeywordId10)被唯一 Matches 淘汰，相邻步兵命中。
        SetTl43(true, 0, 0, 5, 1);
        var tl43 = Get(pool, IdTl43); if (tl43 == null) { R.Ok(false, "syn.TL43.keywordFilter.setup", "missing"); return; }
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 44);
        var veh = Place(ctx, 0, 3, Troop("B530K_VEH", 2, 5, 1, 10)); var chosen = Place(ctx, 0, 2, Troop("B530K_CH", 2, 5, 1, 5)); var inf = Place(ctx, 0, 1, Troop("B530K_INF", 3, 5, 1, 5));
        if (veh == null || chosen == null || inf == null) { R.Ok(false, "syn.TL43.keywordFilter.places", "missing"); return; }
        chosen.Health = 2; string sVeh = Stats(veh); int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int code = PlayTacticAt(ctx, tl43, 2);
        const string p = "syn.TL43.keywordFilter5.";
        R.Ok(code == RuleCodes.OK && inf.Attack == 5 && TempCount(inf) == 1 && Stats(veh) == sVeh && TempCount(veh) == 0 && chosen.Health == 5 && chosen.Attack == 2 && TempCount(chosen) == 0,
            p + "adjacentInfantryBuff.adjacentVehicleExcluded.anchorHealedOnly", "inf{" + Stats(inf) + "} veh{" + Stats(veh) + "} CH{" + Stats(chosen) + "}");
        R.Ok(Delta(k0, Now(), 1, 2, 2, 0, 1, 3, 1, 0) && ctx.RandomNumbersIndex == ri0 && Drift == 0, p + "counters.hits2_statHits1.zeroRng", KD(k0, Now()));
        R.Ok(CountLog(ctx, ev0, "「B530K_INF」 ca30 buffOthers") == 1 && CountLog(ctx, ev0, "「B530K_VEH」 ca30 buffOthers") == 0 && CountLog(ctx, ev0, "目标 1 个 · 成功 1") >= 1, p + "logs.infantryOnly.vehicleNeverTargeted.target1", "inf=" + CountLog(ctx, ev0, "「B530K_INF」 ca30 buffOthers") + " veh=" + CountLog(ctx, ev0, "「B530K_VEH」 ca30 buffOthers"));
        ResetMine();
    }

    public static void Run()
    {
        var R = new OwnerAssertReporter(Tag);
        try
        {
            var pool = CardDatabase.Load(); CardAbilitiesTruth.WarmUp();
            R.Ok(pool != null && pool.Count >= 1142, "host.pool.loaded", "pool=" + (pool == null ? -1 : pool.Count));
            R.Ok(CardAbilitiesTruth.IsLoaded && CardAbilitiesTruth.Count >= 1351, "host.truth.loaded", "count=" + CardAbilitiesTruth.Count);
            var sor46 = Get(pool, IdSor46); var tl43 = Get(pool, IdTl43);
            R.Ok(sor46 != null && tl43 != null, "host.cardsPresent.SOR46_TL43", "SOR46=" + (sor46 != null) + " TL43=" + (tl43 != null));
            if (pool == null || pool.Count == 0 || sor46 == null || tl43 == null) { R.Finish(); return; }
            CaptureTl43(pool);
            R.Ok(_tl43Captured, "host.fixture.tl43TruthAndRuntimeMutableCaptured", "captured=" + _tl43Captured);
            try
            {
                R.Section("SHAPE", delegate { SectionShape(R); });
                R.Section("REG", delegate { SectionRegistry(R, pool); });
                R.Section("DATA", delegate { SectionData(R, pool); });
                R.Section("POS_SOR46", delegate
                {
                    PosSor46Damaged(R, pool);
                    PosSor46Healthy(R, pool);
                    PosSor46ChosenNull(R, pool);
                });
                R.Section("NEG_SOR46_COND", delegate { NegSor46Conditions(R, pool); });
                R.Section("POS_SYN_TL43", delegate
                {
                    PosTl43AllNeighborsOrder(R, pool);
                    PosTl43RandomTrim(R, pool, 0, 1);   // method0：选 raw后index1 ⇒ 内侧 A（防“总取第一个”假绿）
                    PosTl43RandomTrim(R, pool, 4, 0);   // method4：选 raw后index0 ⇒ 外侧 C
                    PosTl43DeterministicTrim(R, pool);
                    PosTl43Boundary(R, pool);
                    PosTl43DeadNeighbor(R, pool);
                    PosTl43KeywordFilter(R, pool);
                });
            }
            finally
            {
                SetTl43(false, 0, 0, 0, 0);
                ResetMine();
                bool restored = _tl43Captured && _tl43C0.targetsAffected == 30 && _tl43C0.friendlyUnits == 0 && _tl43C0.includeMinions == 0 && _tl43R0.TargetsAffected == 30 && _tl43R0.FriendlyUnits == 0 && _tl43R0.IncludeMinions == 0 && _tl43C1.targetsAffected == 30 && _tl43C1.friendlyUnits == 0 && _tl43C1.includeMinions == 0 && _tl43C1.maxTargets == 0 && _tl43R1.TargetsAffected == 30 && _tl43R1.FriendlyUnits == 0 && _tl43R1.IncludeMinions == 0 && _tl43R1.MaxTargets == 0;
                bool stillOwned = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(tl43);
                R.Ok(restored && stillOwned, "finally.TL43.restoredToOriginalTruthAndRuntime.claimsAgain", "restored=" + restored + " stillOwned=" + stillOwned);
            }
        }
        catch (Exception e) { R.Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace); }
        finally { if (_tl43Captured) SetTl43(false, 0, 0, 0, 0); ResetMine(); }
        R.Finish();
    }
}
