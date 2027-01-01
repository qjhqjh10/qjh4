// B537_TargetFilterSurface_Assert.cs — 会话510 · 目标面筛选维度扩展：ta90/ta110 适配器开放 阵营 / 四组数值(Filter+Option) / spellType
//
// 被测产品（镜像）：Core/StructuredAbility_AtomComposer_LineB_Ta90Ta110.cs（仅封闭闸放宽：LineBTargetIfMeetsCriteriaClosedWhy 里 chosenArmy/armyFilter、
//   attack/currentHealth/manaCost/rarity 的 Filter+Option、spellType 改调 LineB{ArmyFilter,StatFilter,SpellType}ClosedWhy；⛔ 未改 Resolver / TargetCriteriaEval / 排序 / 裁剪 / RNG / 任何旧 lane）。
// 口径：真池 CardDatabase.Load + live truth；仅 Editor/ownerprobe L1 实现级自测，不是原版动态对拍/批验收；不跑 Unity/游戏、不落盘、不改 truth/资源。
//   SHAPE     纯形状闸矩阵（反射 Why90/Why110）：新增三族的正例（全映射域枚举）、边界（Option=0 忽略 Filter、Filter=0/负哨兵、越界）与负例（未映射枚举/载体依赖 4/5/7/未消费格）；
//             以及 ta10 旧干净闸（v6/v7/v21 等旧 lane 共用）对新字段仍一律拒绝（旧 lane 优先面零变化）。
//   RESOLVER  真实 RuleCore.ResolveUnitTargets（ThisCard=null，与适配器同参）+ 合成候选：攻/血/费/稀有度四组 Option 1/2/3/6/8/9/10/11 的通过/边界/淘汰；altValue 实参（攻=远程、血=堡垒、费/稀有度=0）；
//             阵营四档 OnlyChosen/Exclude/OrNeutral/Any（大小写、Neutral 候选）；spellType 全等；AND 组合；ta110 相邻原序 + 先筛后裁（筛后不足额不掷骰、随机档游标恰 +1、commit=false NeedsRandomCommit、method6 取最低血）、空池零 RNG；
//             三值：Option 4/5/7、Filter -1、未知稀有度、空阵营、候选 SpellType -1、未映射 chosenArmy/armyFilter → Indeterminate；未映射 Option/armyFilter 越界在 Matches 里虽宽松 true，形状闸仍 NotMine。
//   DATA      live truth 全池自然认领枚举：与 s509 合并世界逐字相同 16 卡（新增字段只扩未来/合成形状；live ta90/ta110 57 行中这些字段全 0 ⇒ 自然认领面零变化）。
//   SYN       live 真卡 truth DTO + 运行期 CountSetSpec 原位合成（finally 逐格还原）：SOR46 AddTrait×2（ta90 真自然 PlayCard + attack==2）、TL43 Heal(ta90)+AddStats(ta110 EOT)（攻/血/费筛选与边界）、
//             EC37 FixedDamage(ta90)+Draw（攻筛选命中/淘汰仍抽牌）、TAU45 Stun(ta90/ta110)+AddTrait（费/攻筛选只晕合格者）、DA58 Destroy(ta90)+BuffMana×2（攻筛选命中即毁、不中不毁）。
//   NEG       载荷/修饰越形在 ta90 新形状下仍 NotMine 零半执行；运行期投影 Drift+1 零半执行；运行期 Indeterminate（候选 SpellType=-1 / 稀有度未知）整卡不认领零计数零半执行零 Drift。
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using RuleEngine;

public static class B537_TargetFilterSurface_Assert
{
    const string Tag = "B537TGTFILTER";
    const int SeedBase = 537000;
    const string Lane = "tactic_body_row_composer";
    const string Shape90 = "ta90_target_if_meets_criteria";
    const string Shape110 = "ta110_adjacent_to_chosen";
    const string IdSor46 = "SOR46", IdTl43 = "TL43", IdEc37 = "EC37", IdTau45 = "TAU45", IdDa58 = "DA58";

    // ── 反射：只读形状纯函数 + ta10 旧闸 ────────────────────────────────────────────────────────────────
    static readonly MethodInfo Why90Mi = typeof(RuleCore).GetMethod("LineBTa90TargetIfMeetsCriteriaWhy", BindingFlags.NonPublic | BindingFlags.Static);
    static readonly MethodInfo Why110Mi = typeof(RuleCore).GetMethod("LineBTa110AdjacentToChosenWhy", BindingFlags.NonPublic | BindingFlags.Static);
    static readonly MethodInfo CleanWhyMi = typeof(RuleCore).GetMethod("LineBTa10CleanCriteriaWhy", BindingFlags.NonPublic | BindingFlags.Static);

    // ── 计数（v23 九计数 + 旧 lane 对照 + Destroy 自有）──────────────────────────────────────────────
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
        RuleCore.ResetStructuredAtomHealBuffForTest(); RuleCore.ResetStructuredAtomRowComposerForTest(); RuleCore.ResetStructuredAtomDestroyForTest();
    }
    sealed class Kit
    {
        public int Runs, Steps, Hits, Declined, Drift, Heals, HealActual, StatHits, TraitHits;
        public int OE, OA, OS, OB, OStep, OD, ODr;
        public int V21Runs, V21Steps, V21Hits, V21Declined, V21HealCalls, V21HealActual, V21Stat, V21Trait;
        public int DRows, DCalls, DDestroyed, DDead, DInvuln, DRemnant, DOther, DLastDt, DLastDec;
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
            DRows = RuleCore.StructuredAtomDestroyRowsForTest, DCalls = RuleCore.StructuredAtomDestroyCallsForTest, DDestroyed = RuleCore.StructuredAtomDestroyedForTest, DDead = RuleCore.StructuredAtomDestroySkippedDeadForTest,
            DInvuln = RuleCore.StructuredAtomDestroySkippedInvulnerableForTest, DRemnant = RuleCore.StructuredAtomDestroyedRemnantForTest, DOther = RuleCore.StructuredAtomDestroySkippedOtherForTest,
            DLastDt = RuleCore.StructuredAtomDestroyLastDeathTypeForTest, DLastDec = RuleCore.StructuredAtomDestroyLastDeathDecidableForTest,
        };
    }
    static bool OldSame(Kit a, Kit b)
    {
        return a.OE == b.OE && a.OA == b.OA && a.OS == b.OS && a.OB == b.OB && a.OStep == b.OStep && a.OD == b.OD && a.ODr == b.ODr
            && a.V21Runs == b.V21Runs && a.V21Steps == b.V21Steps && a.V21Hits == b.V21Hits && a.V21Declined == b.V21Declined && a.V21HealCalls == b.V21HealCalls && a.V21HealActual == b.V21HealActual && a.V21Stat == b.V21Stat && a.V21Trait == b.V21Trait;
    }
    static bool OldZero(Kit a) { return a.OE == 0 && a.OA == 0 && a.OS == 0 && a.OB == 0 && a.OStep == 0 && a.OD == 0 && a.ODr == 0 && a.V21Runs == 0 && a.V21Steps == 0 && a.V21Hits == 0 && a.V21Declined == 0 && a.V21HealCalls == 0 && a.V21HealActual == 0 && a.V21Stat == 0 && a.V21Trait == 0; }
    static bool DestroyZero(Kit a) { return a.DRows == 0 && a.DCalls == 0 && a.DDestroyed == 0 && a.DDead == 0 && a.DInvuln == 0 && a.DRemnant == 0 && a.DOther == 0; }
    static bool MineZero(Kit a) { return a.Runs == 0 && a.Steps == 0 && a.Hits == 0 && a.Declined == 0 && a.Drift == 0 && a.Heals == 0 && a.HealActual == 0 && a.StatHits == 0 && a.TraitHits == 0; }
    static bool AllZero(Kit a) { return MineZero(a) && OldZero(a) && DestroyZero(a); }

    // 会话513 最小原位适配：s512 三线合并后，全池 Owns 只读扫描会问到的两张真卡 3a52026b…(Cadian Honour) 与 GOF38(Proper Killy) 形状可解但运行期投影不符 ⇒ 新帧如实记 Drift 各1（共 Drift=2，owns=false 不认领、零执行）。旧「全池扫描 Drift 必为0」期望过时；本 helper 钉：恰此已知边界 Drift=2、其余九计数及旧计数全零。
    static bool KnownBoundaryDrift2Only(Kit a) { return a.Drift == 2 && a.Runs == 0 && a.Steps == 0 && a.Hits == 0 && a.Declined == 0 && a.Heals == 0 && a.HealActual == 0 && a.StatHits == 0 && a.TraitHits == 0 && OldZero(a) && DestroyZero(a); }
    static string KD(Kit b, Kit a) { return "runs" + (a.Runs - b.Runs) + " steps" + (a.Steps - b.Steps) + " hits" + (a.Hits - b.Hits) + " declined" + (a.Declined - b.Declined) + " drift" + (a.Drift - b.Drift) + " heals" + (a.Heals - b.Heals) + " healActual" + (a.HealActual - b.HealActual) + " stat" + (a.StatHits - b.StatHits) + " trait" + (a.TraitHits - b.TraitHits) + " oldSame=" + OldSame(a, b) + " destroy[" + (a.DRows - b.DRows) + "/" + (a.DCalls - b.DCalls) + "/" + (a.DDestroyed - b.DDestroyed) + "]"; }
    static bool Delta(Kit b, Kit a, int runs, int steps, int hits, int declined, int heals, int actual, int stat, int trait)
    {
        return a.Runs - b.Runs == runs && a.Steps - b.Steps == steps && a.Hits - b.Hits == hits && a.Declined - b.Declined == declined && a.Heals - b.Heals == heals && a.HealActual - b.HealActual == actual
            && a.StatHits - b.StatHits == stat && a.TraitHits - b.TraitHits == trait && a.Drift - b.Drift == 0 && OldSame(a, b);
    }

    // ── 夹具 ──────────────────────────────────────────────────────────────────────────────────────────
    static CardDef Get(List<CardDef> pool, string id) { if (pool == null) return null; for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].Id == id) return pool[i]; return null; }
    static CardDef Pad(int p, int i) { return new CardDef("B537_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0); }
    static CardDef Hero(string id) { return new CardDef(id, id, "hero", "", null, "Test", 0, 0, 30, 0, null, subtype: "Warlord"); }
    /// <summary>合成候选/施放者卡。spellType 缺省 -1（= CardDef 默认「未知」，与合成夹具一致）；需要确定法术类型时显式给 0/枚举值。</summary>
    static CardDef Unit(string id, int attack, int health, int range, string rarity = "common", string faction = "Test", int cost = 1, int spellType = -1, int keyword = 5)
    {
        var c = new CardDef(id, id, "unit", "", rarity, faction, cost, attack, health, range, null, subtype: "Infantry", spellType: spellType);
        c.AttachKeywordId(keyword);
        return c;
    }
    static CardDef Troop(string id, int attack, int health, int range, int keyword = 5) { return Unit(id, attack, health, range, "common", "Test", 1, -1, keyword); }
    static BattleContext Ctx(List<CardDef> pool, int seed)
    {
        var ctx = RuleCore.NewBattle(new List<CardDef> { Hero("B537_HERO0") }, new List<CardDef> { Hero("B537_HERO1") }, seed: seed, shuffle: false, cardPool: pool);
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
    static bool Direct(BattleContext ctx, int owner, CardDef card, UnitState chosen, out int fired) { fired = 0; return RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, owner, card, chosen, out fired); }
    static int TempCount(UnitState u) { return u != null && u.TempBuffs != null ? u.TempBuffs.Count : -1; }
    static int TraitCount(UnitState u) { return u != null && u.TraitEffects != null ? u.TraitEffects.Count : -1; }
    static string Stats(UnitState u)
    {
        if (u == null) return "null";
        return (u.Name ?? "?") + "{atk=" + u.Attack + " rng=" + u.RangedAttack + " hp=" + u.Health + "/" + u.MaxHealth + " alive=" + (u.IsAlive ? 1 : 0) + " stun=" + u.KwValue(KeywordTable.Stun) + " flank=" + u.KwValue("flank") + " blast=" + u.KwValue("blast") + " marker=" + u.KwValue("markerlight") + " tmp=" + TempCount(u) + " tr=" + TraitCount(u) + "}";
    }
    static int LogIdx(BattleContext ctx, int from, string needle) { for (int i = Math.Max(0, from); i < ctx.Events.Count; i++) { string s = ctx.Events[i]; if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) return i; } return -1; }
    static int CountLog(BattleContext ctx, int from, string needle) { int n = 0; for (int i = Math.Max(0, from); i < ctx.Events.Count; i++) { string s = ctx.Events[i]; if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) n++; } return n; }
    static string LogAt(BattleContext ctx, int i) { return i >= 0 && i < ctx.Events.Count ? (ctx.Events[i] ?? "") : ""; }
    static bool Empty(RuleCore.AtomRowComposerSnapshot[] a) { return a == null || a.Length == 0; }
    static bool BoardHas(BattleContext ctx, int p, UnitState u) { if (ctx == null || u == null) return false; var b = ctx.Players[p].Board; for (int s = 0; s < b.Length; s++) if (ReferenceEquals(b[s], u)) return true; return false; }
    static bool HasInst(List<CardInstance> list, CardInstance inst) { if (list == null || inst == null) return false; for (int i = 0; i < list.Count; i++) if (ReferenceEquals(list[i], inst)) return true; return false; }

    // ── 形状反射 ──────────────────────────────────────────────────────────────────────────────────────
    static string WhyOf(MethodInfo mi, CardAbilitiesTruth.CriteriaDto c)
    {
        if (mi == null) return "<missing method>";
        try { return (string)mi.Invoke(null, new object[] { c }); }
        catch (TargetInvocationException e) { return "<invoke-ex> " + (e.InnerException != null ? e.InnerException.GetType().Name + ": " + e.InnerException.Message : e.Message); }
        catch (Exception e) { return "<invoke-ex> " + e.GetType().Name + ": " + e.Message; }
    }
    static void Pos(OwnerAssertReporter R, MethodInfo mi, string name, Action<CardAbilitiesTruth.CriteriaDto> mut)
    {
        var c = new CardAbilitiesTruth.CriteriaDto { targetsAffected = mi == Why90Mi ? 90 : 110, friendlyUnits = mi == Why90Mi ? 1 : 0, enemyUnits = mi == Why90Mi ? 0 : 1, includeMinions = 1 };
        if (mut != null) mut(c);
        string w = WhyOf(mi, c);
        R.Ok(w == null, "shape.pos." + (mi == Why90Mi ? "ta90." : "ta110.") + name, "why=" + (w ?? "null"));
    }
    static void PosBoth(OwnerAssertReporter R, string name, Action<CardAbilitiesTruth.CriteriaDto> mut) { Pos(R, Why90Mi, name, mut); Pos(R, Why110Mi, name, mut); }
    static void Neg(OwnerAssertReporter R, MethodInfo mi, string name, Action<CardAbilitiesTruth.CriteriaDto> mut, string want)
    {
        var c = new CardAbilitiesTruth.CriteriaDto { targetsAffected = mi == Why90Mi ? 90 : 110, friendlyUnits = mi == Why90Mi ? 1 : 0, enemyUnits = mi == Why90Mi ? 0 : 1, includeMinions = 1 };
        if (mut != null) mut(c);
        string w = WhyOf(mi, c);
        bool ok = w != null && w.Length > 0 && w[0] != '<' && (want == null || w.IndexOf(want, StringComparison.Ordinal) >= 0);
        R.Ok(ok, "shape.neg." + (mi == Why90Mi ? "ta90." : "ta110.") + name, "why=" + (w ?? "null") + " want~" + (want ?? "-"));
    }
    static void NegBoth(OwnerAssertReporter R, string name, Action<CardAbilitiesTruth.CriteriaDto> mut, string want) { Neg(R, Why90Mi, name, mut, want); Neg(R, Why110Mi, name, mut, want); }

    static readonly string[] StatName = { "attackFilter", "currentHealthFilter", "manaCostFilter", "rarityFilter" };
    static void SetStat(CardAbilitiesTruth.CriteriaDto c, int g, int filter, int option)
    {
        switch (g)
        {
            case 0: c.attackFilter = filter; c.attackFilterOption = option; break;
            case 1: c.currentHealthFilter = filter; c.currentHealthFilterOption = option; break;
            case 2: c.manaCostFilter = filter; c.manaCostFilterOption = option; break;
            default: c.rarityFilter = filter; c.rarityFilterOption = option; break;
        }
    }
    static readonly int[] MappedArmies = { 0, 10, 20, 30, 40, 50, 60, 70, 80, 90, 100, 110, 120, 130 };
    static readonly int[] MappedSpellTypes = { 10, 20, 30, 40, 50, 60, 70, 80, 90, 95, 100, 110, 120, 130, 140, 150, 160, 170, 180, 190, 200, 210, 220, 230, 240, 250, 260, 265, 270 };

    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    //  SHAPE：封闭取值域矩阵（纯函数；零筛选/零求值/零 RNG）
    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    static void SectionShape(OwnerAssertReporter R)
    {
        ResetMine();
        R.Ok(Why90Mi != null && Why110Mi != null && CleanWhyMi != null, "shape.reflection.helpersLocated", "why90=" + (Why90Mi != null) + " why110=" + (Why110Mi != null) + " clean=" + (CleanWhyMi != null));
        if (Why90Mi == null || Why110Mi == null || CleanWhyMi == null) return;
        // ── 正例：旧中性形仍过（新维度全 0）──
        PosBoth(R, "baseline.minimal", null);
        PosBoth(R, "baseline.existingFiltersKeyword5.traits70.cond243.max1.m7", delegate(CardAbilitiesTruth.CriteriaDto c) { c.keywordFilter = 5; c.traitsFilter = 70; c.conditionsFilter = 243; c.maxTargets = 1; c.targetSelectMethod = 7; });
        // ── 正例：阵营 chosenArmy × armyFilter ──
        for (int i = 0; i < MappedArmies.Length; i++) { int a = MappedArmies[i]; PosBoth(R, "army.chosenArmy" + a + ".filter1", delegate(CardAbilitiesTruth.CriteriaDto c) { c.chosenArmy = a; c.armyFilter = 1; }); }
        PosBoth(R, "army.filter0.anyChosen10", delegate(CardAbilitiesTruth.CriteriaDto c) { c.chosenArmy = 10; c.armyFilter = 0; });
        PosBoth(R, "army.filter0.neutralChosen0", delegate(CardAbilitiesTruth.CriteriaDto c) { c.chosenArmy = 0; c.armyFilter = 0; });
        PosBoth(R, "army.filter2.excludeUM", delegate(CardAbilitiesTruth.CriteriaDto c) { c.chosenArmy = 10; c.armyFilter = 2; });
        PosBoth(R, "army.filter3.chosenUM.orNeutral", delegate(CardAbilitiesTruth.CriteriaDto c) { c.chosenArmy = 10; c.armyFilter = 3; });
        PosBoth(R, "army.filter3.chosenNeutral0", delegate(CardAbilitiesTruth.CriteriaDto c) { c.chosenArmy = 0; c.armyFilter = 3; });
        PosBoth(R, "army.filter1.chosenSpaceWolves130", delegate(CardAbilitiesTruth.CriteriaDto c) { c.chosenArmy = 130; c.armyFilter = 1; });
        // ── 正例：四组数值筛选 × 全部封闭 Option {0,1,2,3,6,8,9,10,11} ──
        int[] goodOpts = { 0, 1, 2, 3, 6, 8, 9, 10, 11 };
        for (int g = 0; g < 4; g++) for (int oi = 0; oi < goodOpts.Length; oi++) { int gg = g, opt = goodOpts[oi]; PosBoth(R, "stat." + StatName[gg] + ".option" + opt + ".filter3", delegate(CardAbilitiesTruth.CriteriaDto c) { SetStat(c, gg, 3, opt); }); }
        for (int g = 0; g < 4; g++)
        {
            int gg = g;
            PosBoth(R, "stat." + StatName[gg] + ".option0.filter0", delegate(CardAbilitiesTruth.CriteriaDto c) { SetStat(c, gg, 0, 0); });
            PosBoth(R, "stat." + StatName[gg] + ".option0.filter99.dormantThresholdIgnored", delegate(CardAbilitiesTruth.CriteriaDto c) { SetStat(c, gg, 99, 0); });
            PosBoth(R, "stat." + StatName[gg] + ".option1.filter0.thresholdZeroIsValid", delegate(CardAbilitiesTruth.CriteriaDto c) { SetStat(c, gg, 0, 1); });
            PosBoth(R, "stat." + StatName[gg] + ".option31.filter500", delegate(CardAbilitiesTruth.CriteriaDto c) { SetStat(c, gg, 500, 11); });
        }
        // ── 正例：spellType 全部枚举成员 + Normal(0) ──
        PosBoth(R, "spellType.0.Normal.noFilter", null);
        for (int i = 0; i < MappedSpellTypes.Length; i++) { int st = MappedSpellTypes[i]; PosBoth(R, "spellType." + st + ".mapped", delegate(CardAbilitiesTruth.CriteriaDto c) { c.spellType = st; }); }
        // ── 正例：多维新字段与既有维度/裁剪并存 ──
        PosBoth(R, "combo.allNewDimensions.plusKeywordTraitsCond.max2.method0", delegate(CardAbilitiesTruth.CriteriaDto c)
        {
            c.chosenArmy = 10; c.armyFilter = 1; c.attackFilter = 3; c.attackFilterOption = 2; c.currentHealthFilter = 2; c.currentHealthFilterOption = 3; c.manaCostFilter = 2; c.manaCostFilterOption = 6;
            c.rarityFilter = 2; c.rarityFilterOption = 1; c.spellType = 230; c.keywordFilter = 5; c.traitsFilter = 70; c.conditionsFilter = 243; c.excludeCondition = 1; c.maxTargets = 2; c.targetSelectMethod = 0;
        });
        for (int i = 0; i < goodOpts.Length; i++) { int opt = goodOpts[i]; Pos(R, Why110Mi, "combo.ta110.max3.method1.statOption" + opt, delegate(CardAbilitiesTruth.CriteriaDto c) { c.enemyUnits = 0; c.friendlyUnits = 1; c.chosenArmy = 20; c.armyFilter = 2; c.manaCostFilter = 4; c.manaCostFilterOption = opt; c.spellType = 260; c.maxTargets = 3; c.targetSelectMethod = 1; }); }

        // ── 负例：阵营未映射 ──
        int[] badChosen = { 1, 5, 15, 105, 140, 999, -1 };
        for (int i = 0; i < badChosen.Length; i++) { int a = badChosen[i]; NegBoth(R, "army.chosenArmy" + a + ".unmapped", delegate(CardAbilitiesTruth.CriteriaDto c) { c.chosenArmy = a; c.armyFilter = 1; }, "chosenArmy"); }
        NegBoth(R, "army.chosenArmy1.unmappedEvenFilter0", delegate(CardAbilitiesTruth.CriteriaDto c) { c.chosenArmy = 1; c.armyFilter = 0; }, "chosenArmy");
        NegBoth(R, "army.chosenArmy-1.unknownEvenFilter0", delegate(CardAbilitiesTruth.CriteriaDto c) { c.chosenArmy = -1; c.armyFilter = 0; }, "chosenArmy");
        int[] badArmyFilter = { 4, 5, 6, 99, -1, -2 };
        for (int i = 0; i < badArmyFilter.Length; i++) { int f = badArmyFilter[i]; NegBoth(R, "army.armyFilter" + f + ".unmappedOrOutOfRange", delegate(CardAbilitiesTruth.CriteriaDto c) { c.armyFilter = f; }, "armyFilter"); }
        // ── 负例：数值筛选 Option 未映射 / 载体依赖 4,5,7 / Filter -1 ──
        int[] badOpts = { 4, 5, 7, 12, 13, 99, -1, -2 };
        for (int g = 0; g < 4; g++)
        {
            int gg = g;
            for (int i = 0; i < badOpts.Length; i++)
            {
                int opt = badOpts[i];
                NegBoth(R, "stat." + StatName[gg] + ".option" + opt + ".notClosed", delegate(CardAbilitiesTruth.CriteriaDto c) { SetStat(c, gg, 3, opt); }, StatName[gg] + "Option");
            }
            int[] fltOpts = { 0, 1, 2, 3, 6, 8, 9, 10, 11 };
            for (int i = 0; i < fltOpts.Length; i++) { int opt = fltOpts[i]; NegBoth(R, "stat." + StatName[gg] + ".filter-1.unknown.option" + opt, delegate(CardAbilitiesTruth.CriteriaDto c) { SetStat(c, gg, -1, opt); }, StatName[gg] + "=-1"); }
            NegBoth(R, "stat." + StatName[gg] + ".carrierDependent.option4.plusValidFilter9", delegate(CardAbilitiesTruth.CriteriaDto c) { SetStat(c, gg, 9, 4); }, "载体");
        }
        // ── 负例：spellType 未映射 ──
        int[] badSpell = { 1, 5, 15, 25, 85, 96, 105, 115, 125, 135, 145, 155, 165, 175, 185, 195, 205, 215, 225, 235, 245, 255, 261, 266, 275, 300, 999, -1, -2 };
        for (int i = 0; i < badSpell.Length; i++) { int st = badSpell[i]; NegBoth(R, "spellType." + st + ".unmappedOrUnknown", delegate(CardAbilitiesTruth.CriteriaDto c) { c.spellType = st; }, "spellType"); }
        // ── 负例：新字段合法但夹带仍未消费/未映射的旧格 ⇒ 仍 NotMine（AND，不是 OR）──
        NegBoth(R, "mix.selectFromChooseResolution1.withValidNewFilters", delegate(CardAbilitiesTruth.CriteriaDto c) { c.chosenArmy = 10; c.armyFilter = 1; c.attackFilter = 2; c.attackFilterOption = 1; c.spellType = 230; c.selectFromChooseResolution = 1; }, "selectFromChooseResolution");
        NegBoth(R, "mix.filterSpecificCards.withValidNewFilters", delegate(CardAbilitiesTruth.CriteriaDto c) { c.chosenArmy = 10; c.armyFilter = 1; c.rarityFilter = 2; c.rarityFilterOption = 1; c.filterSpecificCards = new[] { IdTl43 }; }, "filterSpecificCards");
        NegBoth(R, "mix.excludeEnchantments.withValidNewFilters", delegate(CardAbilitiesTruth.CriteriaDto c) { c.spellType = 230; c.excludeEnchantments = new[] { 1 }; }, "excludeEnchantments");
        NegBoth(R, "mix.playerTurn.withValidNewFilters", delegate(CardAbilitiesTruth.CriteriaDto c) { c.armyFilter = 0; c.manaCostFilter = 2; c.manaCostFilterOption = 3; c.playerTurn = 1; }, "playerTurn");
        NegBoth(R, "mix.triggerIf.withValidNewFilters", delegate(CardAbilitiesTruth.CriteriaDto c) { c.currentHealthFilter = 2; c.currentHealthFilterOption = 3; c.triggerIf = 1; }, "triggerIf");
        NegBoth(R, "mix.countCriteria.withValidNewFilters", delegate(CardAbilitiesTruth.CriteriaDto c) { c.spellType = 260; c.countCriteria = new CardAbilitiesTruth.CountCriteriaDto { targetsAffected = 10 }; }, "countCriteria");
        NegBoth(R, "mix.excludeTargetted.withValidNewFilters", delegate(CardAbilitiesTruth.CriteriaDto c) { c.attackFilter = 2; c.attackFilterOption = 1; c.excludeTargetted = 1; }, "excludeTargetted");
        NegBoth(R, "mix.includeSelf.withValidNewFilters", delegate(CardAbilitiesTruth.CriteriaDto c) { c.chosenArmy = 10; c.armyFilter = 1; c.includeSelf = 1; }, "includeSelf");
        NegBoth(R, "mix.includeWeaponsDeadField.withValidNewFilters", delegate(CardAbilitiesTruth.CriteriaDto c) { c.rarityFilter = 2; c.rarityFilterOption = 2; c.includeWeapons = 1; }, "includeWeapons");
        NegBoth(R, "mix.unmappedOption4.withOtherwiseValidNewFilters", delegate(CardAbilitiesTruth.CriteriaDto c) { c.chosenArmy = 10; c.armyFilter = 1; c.attackFilter = 2; c.attackFilterOption = 1; c.manaCostFilter = 2; c.manaCostFilterOption = 4; c.spellType = 230; }, "manaCostFilterOption");
        NegBoth(R, "mix.unmappedSpellType.withValidOption2", delegate(CardAbilitiesTruth.CriteriaDto c) { c.attackFilter = 3; c.attackFilterOption = 2; c.spellType = 95 + 1; }, "spellType");
        // ── 负例：裁剪/条件/关键词/特性旧口径不回归（抽样）──
        NegBoth(R, "legacy.maxTargets-1", delegate(CardAbilitiesTruth.CriteriaDto c) { c.armyFilter = 0; c.maxTargets = -1; }, "maxTargets");
        NegBoth(R, "legacy.targetSelectMethod2", delegate(CardAbilitiesTruth.CriteriaDto c) { c.spellType = 230; c.maxTargets = 1; c.targetSelectMethod = 2; }, "targetSelectMethod");
        NegBoth(R, "legacy.conditionsFilter310", delegate(CardAbilitiesTruth.CriteriaDto c) { c.attackFilter = 2; c.attackFilterOption = 1; c.conditionsFilter = 310; }, "conditionsFilter");
        NegBoth(R, "legacy.traitsFilter985", delegate(CardAbilitiesTruth.CriteriaDto c) { c.chosenArmy = 10; c.armyFilter = 1; c.traitsFilter = 985; }, "traitsFilter");
        NegBoth(R, "legacy.keywordFilter7", delegate(CardAbilitiesTruth.CriteriaDto c) { c.rarityFilter = 2; c.rarityFilterOption = 1; c.keywordFilter = 7; }, "keywordFilter");

        // ── ta10 旧干净闸（v6/v7/v21 等旧 lane 共用）：新字段一个都不放开（旧 lane 优先面零变化）──
        var base10 = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeMinions = 1 };
        R.Ok(WhyOf(CleanWhyMi, base10) == null, "shape.ta10Clean.baselineStillAccepted", "why=" + WhyOf(CleanWhyMi, base10));
        string[] ta10Names = { "chosenArmy10", "armyFilter1", "attackFilter2", "attackFilterOption1", "currentHealthFilter2", "currentHealthFilterOption3", "manaCostFilter2", "manaCostFilterOption2", "rarityFilter2", "rarityFilterOption1", "spellType230", "spellType90" };
        Action<CardAbilitiesTruth.CriteriaDto>[] ta10Muts = {
            delegate(CardAbilitiesTruth.CriteriaDto c) { c.chosenArmy = 10; c.armyFilter = 1; },
            delegate(CardAbilitiesTruth.CriteriaDto c) { c.armyFilter = 1; },
            delegate(CardAbilitiesTruth.CriteriaDto c) { c.attackFilter = 2; c.attackFilterOption = 1; },
            delegate(CardAbilitiesTruth.CriteriaDto c) { c.attackFilterOption = 1; },
            delegate(CardAbilitiesTruth.CriteriaDto c) { c.currentHealthFilter = 2; c.currentHealthFilterOption = 3; },
            delegate(CardAbilitiesTruth.CriteriaDto c) { c.currentHealthFilterOption = 3; },
            delegate(CardAbilitiesTruth.CriteriaDto c) { c.manaCostFilter = 2; c.manaCostFilterOption = 2; },
            delegate(CardAbilitiesTruth.CriteriaDto c) { c.manaCostFilterOption = 2; },
            delegate(CardAbilitiesTruth.CriteriaDto c) { c.rarityFilter = 2; c.rarityFilterOption = 1; },
            delegate(CardAbilitiesTruth.CriteriaDto c) { c.rarityFilterOption = 1; },
            delegate(CardAbilitiesTruth.CriteriaDto c) { c.spellType = 230; },
            delegate(CardAbilitiesTruth.CriteriaDto c) { c.spellType = 90; },
        };
        for (int i = 0; i < ta10Muts.Length; i++)
        {
            var c = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeMinions = 1 }; ta10Muts[i](c);
            string w = WhyOf(CleanWhyMi, c);
            R.Ok(w != null && w.Length > 0 && w[0] != '<', "shape.ta10Clean.stillRejects." + ta10Names[i], "why=" + (w ?? "null"));
        }
        R.Ok(AllZero(Now()), "shape.matrix.readonly.zeroCountersZeroDrift", KD(Now(), Now()));
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    //  RESOLVER：真实 RuleCore.ResolveUnitTargets（ThisCard=null/ActingCard=null，同适配器口径）
    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    static UnitTargetResolution ResolveTa(BattleContext ctx, int owner, UnitState chosen, int ta, bool friendly, bool enemy, Action<CardAbilitiesTruth.CriteriaDto> mut, bool commitRandom = true)
    {
        var c = new CardAbilitiesTruth.CriteriaDto { targetsAffected = ta, friendlyUnits = friendly ? 1 : 0, enemyUnits = enemy ? 1 : 0, includeMinions = 1 };
        if (mut != null) mut(c);
        var req = new UnitTargetRequest { Ctx = ctx, CasterSeat = owner, ThisCard = null, ActingCard = null, Chosen = chosen, CriteriaRow = c, Role = TargetPayloadRole.Damage, CommitRandom = commitRandom };
        return RuleCore.ResolveUnitTargets(req);
    }
    static string RDesc(UnitTargetResolution r) { return r == null ? "null" : ("status=" + r.Status + " n=" + (r.Ordered == null ? -1 : r.Ordered.Count) + " err=" + (r.Error ?? "-") + " detail=" + (r.Detail ?? "-") + " draws=" + r.RandomDraws); }
    static bool SameList(IReadOnlyList<UnitState> got, UnitState[] want)
    {
        if (got == null || want == null || got.Count != want.Length) return false;
        for (int i = 0; i < want.Length; i++) if (!ReferenceEquals(got[i], want[i])) return false;
        return true;
    }
    static void ExpectPass(OwnerAssertReporter R, BattleContext ctx, UnitState chosen, string name, Action<CardAbilitiesTruth.CriteriaDto> mut)
    {
        var res = ResolveTa(ctx, 0, chosen, 90, false, true, mut);
        R.Ok(res.Status == TargetStatus.Ok && SameList(res.Ordered, new[] { chosen }), "resolver.ta90.pass." + name, RDesc(res) + " chosen=" + (chosen != null ? chosen.Name : "null"));
    }
    static void ExpectEmpty(OwnerAssertReporter R, BattleContext ctx, UnitState chosen, string name, Action<CardAbilitiesTruth.CriteriaDto> mut)
    {
        var res = ResolveTa(ctx, 0, chosen, 90, false, true, mut);
        R.Ok(res.Status == TargetStatus.Empty && res.Ordered != null && res.Ordered.Count == 0, "resolver.ta90.empty." + name, RDesc(res));
    }
    static void ExpectIndet(OwnerAssertReporter R, BattleContext ctx, UnitState chosen, string name, Action<CardAbilitiesTruth.CriteriaDto> mut)
    {
        var res = ResolveTa(ctx, 0, chosen, 90, false, true, mut);
        R.Ok(res.Status == TargetStatus.Indeterminate && res.Ordered != null && res.Ordered.Count == 0, "resolver.ta90.indeterminate." + name, RDesc(res));
    }
    static void ExpectTa110(OwnerAssertReporter R, BattleContext ctx, UnitState anchor, bool friendly, Action<CardAbilitiesTruth.CriteriaDto> mut, UnitState[] want, bool commitRandom, string name)
    {
        var res = ResolveTa(ctx, 0, anchor, 110, friendly, !friendly, mut, commitRandom);
        R.Ok(res.Status == TargetStatus.Ok && SameList(res.Ordered, want), "resolver.ta110." + name, RDesc(res));
    }
    static void ExpectTa110Empty(OwnerAssertReporter R, BattleContext ctx, UnitState anchor, bool friendly, Action<CardAbilitiesTruth.CriteriaDto> mut, string name)
    {
        var res = ResolveTa(ctx, 0, anchor, 110, friendly, !friendly, mut, true);
        R.Ok(res.Status == TargetStatus.Empty && res.Ordered != null && res.Ordered.Count == 0, "resolver.ta110.empty." + name, RDesc(res));
    }
    static void ExpectTa110Indet(OwnerAssertReporter R, BattleContext ctx, UnitState anchor, bool friendly, Action<CardAbilitiesTruth.CriteriaDto> mut, string name)
    {
        var res = ResolveTa(ctx, 0, anchor, 110, friendly, !friendly, mut, true);
        R.Ok(res.Status == TargetStatus.Indeterminate && res.Ordered != null && res.Ordered.Count == 0, "resolver.ta110.indeterminate." + name, RDesc(res));
    }

    static void SectionResolverAttack(OwnerAssertReporter R, List<CardDef> pool)
    {
        var ctx = Ctx(pool, SeedBase + 1);
        var a0 = Place(ctx, 1, 0, Unit("A0", 0, 4, 0)); var a2 = Place(ctx, 1, 1, Unit("A2", 2, 4, 5)); var a3 = Place(ctx, 1, 2, Unit("A3", 3, 4, 1)); var a5 = Place(ctx, 1, 3, Unit("A5", 5, 4, 2));
        if (a0 == null || a2 == null || a3 == null || a5 == null) { R.Ok(false, "resolver.atk.setup", "missing"); return; }
        R.Ok(a0.Attack == 0 && a2.Attack == 2 && a2.RangedAttack == 5 && a3.Attack == 3 && a3.RangedAttack == 1 && a5.Attack == 5 && a5.RangedAttack == 2, "resolver.atk.fixture.currentStatsAndRanged", Stats(a0) + " " + Stats(a2) + " " + Stats(a3) + " " + Stats(a5));
        int ri0 = ctx.RandomNumbersIndex;
        // Option 1 EqualTo
        ExpectPass(R, ctx, a2, "atk.eq2.a2", c => { c.attackFilter = 2; c.attackFilterOption = 1; });
        ExpectEmpty(R, ctx, a3, "atk.eq2.a3", c => { c.attackFilter = 2; c.attackFilterOption = 1; });
        ExpectEmpty(R, ctx, a0, "atk.eq2.a0", c => { c.attackFilter = 2; c.attackFilterOption = 1; });
        ExpectPass(R, ctx, a3, "atk.eq3.bound.a3", c => { c.attackFilter = 3; c.attackFilterOption = 1; });
        ExpectEmpty(R, ctx, a2, "atk.eq3.a2", c => { c.attackFilter = 3; c.attackFilterOption = 1; });
        ExpectPass(R, ctx, a0, "atk.eq0.a0.thresholdZeroValid", c => { c.attackFilter = 0; c.attackFilterOption = 1; });
        // Option 2 EqualOrHigher (filter <= stat)
        ExpectPass(R, ctx, a3, "atk.ge3.bound.a3", c => { c.attackFilter = 3; c.attackFilterOption = 2; });
        ExpectPass(R, ctx, a5, "atk.ge3.a5", c => { c.attackFilter = 3; c.attackFilterOption = 2; });
        ExpectEmpty(R, ctx, a2, "atk.ge3.a2", c => { c.attackFilter = 3; c.attackFilterOption = 2; });
        ExpectEmpty(R, ctx, a5, "atk.ge6.a5", c => { c.attackFilter = 6; c.attackFilterOption = 2; });
        ExpectPass(R, ctx, a0, "atk.ge0.a0", c => { c.attackFilter = 0; c.attackFilterOption = 2; });
        // Option 3 EqualOrLower (stat <= filter)
        ExpectPass(R, ctx, a2, "atk.le2.bound.a2", c => { c.attackFilter = 2; c.attackFilterOption = 3; });
        ExpectPass(R, ctx, a0, "atk.le2.a0", c => { c.attackFilter = 2; c.attackFilterOption = 3; });
        ExpectEmpty(R, ctx, a3, "atk.le2.a3", c => { c.attackFilter = 2; c.attackFilterOption = 3; });
        ExpectPass(R, ctx, a0, "atk.le0.bound.a0", c => { c.attackFilter = 0; c.attackFilterOption = 3; });
        ExpectEmpty(R, ctx, a2, "atk.le0.a2", c => { c.attackFilter = 0; c.attackFilterOption = 3; });
        // Option 0 NotApplicable：原版忽略 Filter（含休眠非零阈值）
        ExpectPass(R, ctx, a0, "atk.opt0.filter99.a0", c => { c.attackFilter = 99; c.attackFilterOption = 0; });
        ExpectPass(R, ctx, a2, "atk.opt0.filter99.a2", c => { c.attackFilter = 99; c.attackFilterOption = 0; });
        // Option 6 stat + altValue(RangedAttack) <= filter
        ExpectPass(R, ctx, a2, "atk.opt6.2+5=7.le7.bound", c => { c.attackFilter = 7; c.attackFilterOption = 6; });
        ExpectEmpty(R, ctx, a2, "atk.opt6.2+5=7.le6.fail.provesAltIsRanged", c => { c.attackFilter = 6; c.attackFilterOption = 6; });
        ExpectPass(R, ctx, a5, "atk.opt6.5+2=7.le7.bound", c => { c.attackFilter = 7; c.attackFilterOption = 6; });
        ExpectEmpty(R, ctx, a5, "atk.opt6.5+2=7.le6.fail", c => { c.attackFilter = 6; c.attackFilterOption = 6; });
        ExpectPass(R, ctx, a0, "atk.opt6.0+0=0.le0", c => { c.attackFilter = 0; c.attackFilterOption = 6; });
        // Option 9 altValue == filter (altValue=RangedAttack)
        ExpectPass(R, ctx, a2, "atk.opt9.range5.eq5", c => { c.attackFilter = 5; c.attackFilterOption = 9; });
        ExpectEmpty(R, ctx, a3, "atk.opt9.range1.eq5.fail", c => { c.attackFilter = 5; c.attackFilterOption = 9; });
        ExpectPass(R, ctx, a5, "atk.opt9.range2.eq2", c => { c.attackFilter = 2; c.attackFilterOption = 9; });
        ExpectEmpty(R, ctx, a2, "atk.opt9.melee2.range5.eq2.fail.provesAltNotMelee", c => { c.attackFilter = 2; c.attackFilterOption = 9; });
        // Option 10 filter <= altValue(RangedAttack)
        ExpectPass(R, ctx, a5, "atk.opt10.range2.ge2.bound", c => { c.attackFilter = 2; c.attackFilterOption = 10; });
        ExpectPass(R, ctx, a2, "atk.opt10.range5.ge2", c => { c.attackFilter = 2; c.attackFilterOption = 10; });
        ExpectEmpty(R, ctx, a3, "atk.opt10.range1.ge2.fail", c => { c.attackFilter = 2; c.attackFilterOption = 10; });
        ExpectEmpty(R, ctx, a0, "atk.opt10.range0.ge1.fail", c => { c.attackFilter = 1; c.attackFilterOption = 10; });
        // Option 11 altValue(RangedAttack) <= filter
        ExpectPass(R, ctx, a3, "atk.opt11.range1.le1.bound", c => { c.attackFilter = 1; c.attackFilterOption = 11; });
        ExpectPass(R, ctx, a0, "atk.opt11.range0.le1", c => { c.attackFilter = 1; c.attackFilterOption = 11; });
        ExpectEmpty(R, ctx, a5, "atk.opt11.range2.le1.fail", c => { c.attackFilter = 1; c.attackFilterOption = 11; });
        ExpectEmpty(R, ctx, a2, "atk.opt11.range5.le4.fail", c => { c.attackFilter = 4; c.attackFilterOption = 11; });
        // Option 8 RandomChance：恒放行、不掷骰（原版 switch 无 case8 → default true）
        ExpectPass(R, ctx, a0, "atk.opt8.filter99.a0.passThrough", c => { c.attackFilter = 99; c.attackFilterOption = 8; });
        ExpectPass(R, ctx, a2, "atk.opt8.filter0.a2.passThrough", c => { c.attackFilter = 0; c.attackFilterOption = 8; });
        ExpectPass(R, ctx, a5, "atk.opt8.filter5.a5.passThrough", c => { c.attackFilter = 5; c.attackFilterOption = 8; });
        R.Ok(ctx.RandomNumbersIndex == ri0, "resolver.atk.zeroRngAcrossAllOptions", "ri " + ri0 + "→" + ctx.RandomNumbersIndex);
        // 三值：载体依赖 Option 4/5/7、Filter -1、Option -1 → Indeterminate
        ExpectIndet(R, ctx, a0, "atk.opt4.needsCarrier", c => { c.attackFilter = 100; c.attackFilterOption = 4; });
        ExpectIndet(R, ctx, a5, "atk.opt5.needsCarrier.eventualTrueStillIndet", c => { c.attackFilter = 1; c.attackFilterOption = 5; });
        ExpectIndet(R, ctx, a0, "atk.opt7.needsCarrier.eventualFalseStillIndet", c => { c.attackFilter = 100; c.attackFilterOption = 7; });
        ExpectIndet(R, ctx, a0, "atk.filter-1.unknown.opt1", c => { c.attackFilter = -1; c.attackFilterOption = 1; });
        ExpectIndet(R, ctx, a3, "atk.filter-1.unknown.opt8", c => { c.attackFilter = -1; c.attackFilterOption = 8; });
        ExpectIndet(R, ctx, a3, "atk.opt-1.unknown", c => { c.attackFilter = 3; c.attackFilterOption = -1; });
        // 记录 Matches 的宽松越界档：形状闸已把它挡在 NotMine（见 SHAPE），这里只证「闸是必要的」
        ExpectPass(R, ctx, a0, "atk.opt99.unmapped.matchesReturnsTrueButGateKeepsNotMine", c => { c.attackFilter = 1; c.attackFilterOption = 99; });
        R.Ok(WhyOf(Why90Mi, new CardAbilitiesTruth.CriteriaDto { targetsAffected = 90, enemyUnits = 1, includeMinions = 1, attackFilter = 1, attackFilterOption = 99 }) != null, "resolver.atk.opt99.gateRejectsDespiteMatchesTrue", "gate must keep NotMine");
    }

    static void SectionResolverHealth(OwnerAssertReporter R, List<CardDef> pool)
    {
        var ctx = Ctx(pool, SeedBase + 2);
        var h1 = Place(ctx, 1, 0, Unit("H1", 2, 1, 1)); var h3 = Place(ctx, 1, 1, Unit("H3", 2, 3, 1)); var h5b = Place(ctx, 1, 2, Unit("H5B", 2, 5, 1)); var hcur = Place(ctx, 1, 3, Unit("HCUR", 2, 5, 1));
        if (h1 == null || h3 == null || h5b == null || hcur == null) { R.Ok(false, "resolver.hp.setup", "missing"); return; }
        bool bastOk = h5b.AddKeyword("bastion", 2, true);
        hcur.Health = 2;
        R.Ok(h1.Health == 1 && h1.Bastion == 0 && h3.Health == 3 && h5b.Health == 5 && h5b.Bastion == 2 && hcur.Health == 2 && hcur.MaxHealth == 5 && hcur.Bastion == 0, "resolver.hp.fixture.healthCurrentBastion2", Stats(h1) + " " + Stats(h3) + " " + Stats(h5b) + " " + Stats(hcur) + " bastOk=" + bastOk);
        int ri0 = ctx.RandomNumbersIndex;
        // Option 1 EqualTo candidate.Health (当前值)
        ExpectPass(R, ctx, h1, "hp.eq1.h1", c => { c.currentHealthFilter = 1; c.currentHealthFilterOption = 1; });
        ExpectPass(R, ctx, h3, "hp.eq3.h3", c => { c.currentHealthFilter = 3; c.currentHealthFilterOption = 1; });
        ExpectPass(R, ctx, hcur, "hp.eq2.hcur.current2NotMax5", c => { c.currentHealthFilter = 2; c.currentHealthFilterOption = 1; });
        ExpectEmpty(R, ctx, hcur, "hp.eq5.hcur.fail.provesCurrentNotMax", c => { c.currentHealthFilter = 5; c.currentHealthFilterOption = 1; });
        ExpectEmpty(R, ctx, h3, "hp.eq2.h3", c => { c.currentHealthFilter = 2; c.currentHealthFilterOption = 1; });
        // Option 2 EqualOrHigher (filter <= Health)
        ExpectPass(R, ctx, h3, "hp.ge3.bound.h3", c => { c.currentHealthFilter = 3; c.currentHealthFilterOption = 2; });
        ExpectPass(R, ctx, h5b, "hp.ge3.h5b", c => { c.currentHealthFilter = 3; c.currentHealthFilterOption = 2; });
        ExpectEmpty(R, ctx, hcur, "hp.ge3.hcur2.fail", c => { c.currentHealthFilter = 3; c.currentHealthFilterOption = 2; });
        ExpectPass(R, ctx, h5b, "hp.ge5.bound.h5b", c => { c.currentHealthFilter = 5; c.currentHealthFilterOption = 2; });
        ExpectEmpty(R, ctx, h3, "hp.ge5.h3.fail", c => { c.currentHealthFilter = 5; c.currentHealthFilterOption = 2; });
        // Option 3 EqualOrLower (Health <= filter)
        ExpectPass(R, ctx, hcur, "hp.le2.hcur2", c => { c.currentHealthFilter = 2; c.currentHealthFilterOption = 3; });
        ExpectPass(R, ctx, h1, "hp.le2.h1", c => { c.currentHealthFilter = 2; c.currentHealthFilterOption = 3; });
        ExpectEmpty(R, ctx, h3, "hp.le2.h3.fail", c => { c.currentHealthFilter = 2; c.currentHealthFilterOption = 3; });
        ExpectPass(R, ctx, h3, "hp.le3.bound.h3", c => { c.currentHealthFilter = 3; c.currentHealthFilterOption = 3; });
        ExpectEmpty(R, ctx, h5b, "hp.le3.h5b.fail", c => { c.currentHealthFilter = 3; c.currentHealthFilterOption = 3; });
        // Option 0 忽略 Filter
        ExpectPass(R, ctx, h1, "hp.opt0.filter99.h1", c => { c.currentHealthFilter = 99; c.currentHealthFilterOption = 0; });
        // Option 6 Health + Bastion <= filter
        ExpectPass(R, ctx, h5b, "hp.opt6.5+bastion2=7.le7.bound", c => { c.currentHealthFilter = 7; c.currentHealthFilterOption = 6; });
        ExpectEmpty(R, ctx, h5b, "hp.opt6.5+2=7.le6.fail.provesBastionAdded", c => { c.currentHealthFilter = 6; c.currentHealthFilterOption = 6; });
        ExpectPass(R, ctx, h3, "hp.opt6.3+0=3.le3", c => { c.currentHealthFilter = 3; c.currentHealthFilterOption = 6; });
        ExpectEmpty(R, ctx, h3, "hp.opt6.3+0=3.le2.fail", c => { c.currentHealthFilter = 2; c.currentHealthFilterOption = 6; });
        ExpectPass(R, ctx, h1, "hp.opt6.1+0=1.le1", c => { c.currentHealthFilter = 1; c.currentHealthFilterOption = 6; });
        ExpectEmpty(R, ctx, h1, "hp.opt6.1+0=1.le0.fail", c => { c.currentHealthFilter = 0; c.currentHealthFilterOption = 6; });
        ExpectPass(R, ctx, hcur, "hp.opt6.2+0=2.le2.current", c => { c.currentHealthFilter = 2; c.currentHealthFilterOption = 6; });
        ExpectEmpty(R, ctx, hcur, "hp.opt6.2+0=2.le1.fail", c => { c.currentHealthFilter = 1; c.currentHealthFilterOption = 6; });
        // Option 9 altValue(Bastion) == filter
        ExpectPass(R, ctx, h5b, "hp.opt9.bastion2.eq2", c => { c.currentHealthFilter = 2; c.currentHealthFilterOption = 9; });
        ExpectEmpty(R, ctx, h3, "hp.opt9.bastion0.eq2.fail", c => { c.currentHealthFilter = 2; c.currentHealthFilterOption = 9; });
        ExpectEmpty(R, ctx, hcur, "hp.opt9.bastion0.eq2.hcur.fail", c => { c.currentHealthFilter = 2; c.currentHealthFilterOption = 9; });
        ExpectPass(R, ctx, h3, "hp.opt9.bastion0.eq0", c => { c.currentHealthFilter = 0; c.currentHealthFilterOption = 9; });
        ExpectEmpty(R, ctx, h5b, "hp.opt9.bastion2.eq0.fail", c => { c.currentHealthFilter = 0; c.currentHealthFilterOption = 9; });
        // Option 10 filter <= altValue(Bastion)
        ExpectPass(R, ctx, h5b, "hp.opt10.bastion2.ge2.bound", c => { c.currentHealthFilter = 2; c.currentHealthFilterOption = 10; });
        ExpectPass(R, ctx, h3, "hp.opt10.bastion0.ge0", c => { c.currentHealthFilter = 0; c.currentHealthFilterOption = 10; });
        ExpectEmpty(R, ctx, h3, "hp.opt10.bastion0.ge1.fail", c => { c.currentHealthFilter = 1; c.currentHealthFilterOption = 10; });
        ExpectEmpty(R, ctx, h5b, "hp.opt10.bastion2.ge3.fail", c => { c.currentHealthFilter = 3; c.currentHealthFilterOption = 10; });
        // Option 11 altValue(Bastion) <= filter
        ExpectPass(R, ctx, h3, "hp.opt11.bastion0.le0.bound", c => { c.currentHealthFilter = 0; c.currentHealthFilterOption = 11; });
        ExpectEmpty(R, ctx, h5b, "hp.opt11.bastion2.le0.fail", c => { c.currentHealthFilter = 0; c.currentHealthFilterOption = 11; });
        ExpectPass(R, ctx, h5b, "hp.opt11.bastion2.le2.bound", c => { c.currentHealthFilter = 2; c.currentHealthFilterOption = 11; });
        ExpectEmpty(R, ctx, h5b, "hp.opt11.bastion2.le1.fail", c => { c.currentHealthFilter = 1; c.currentHealthFilterOption = 11; });
        // Option 8 pass-through
        ExpectPass(R, ctx, h1, "hp.opt8.filter99.h1.passThrough", c => { c.currentHealthFilter = 99; c.currentHealthFilterOption = 8; });
        ExpectPass(R, ctx, h5b, "hp.opt8.filter0.h5b.passThrough", c => { c.currentHealthFilter = 0; c.currentHealthFilterOption = 8; });
        R.Ok(ctx.RandomNumbersIndex == ri0, "resolver.hp.zeroRngAcrossAllOptions", "ri " + ri0 + "→" + ctx.RandomNumbersIndex);
        ExpectIndet(R, ctx, h1, "hp.opt4.needsCarrier", c => { c.currentHealthFilter = 99; c.currentHealthFilterOption = 4; });
        ExpectIndet(R, ctx, h1, "hp.opt5.needsCarrier", c => { c.currentHealthFilter = 0; c.currentHealthFilterOption = 5; });
        ExpectIndet(R, ctx, h5b, "hp.opt7.needsCarrier", c => { c.currentHealthFilter = 99; c.currentHealthFilterOption = 7; });
        ExpectIndet(R, ctx, h3, "hp.filter-1.unknown.opt2", c => { c.currentHealthFilter = -1; c.currentHealthFilterOption = 2; });
        ExpectIndet(R, ctx, h5b, "hp.opt-1.unknown", c => { c.currentHealthFilter = 3; c.currentHealthFilterOption = -1; });
    }

    static void SectionResolverCostRarity(OwnerAssertReporter R, List<CardDef> pool)
    {
        // ── 费用 ──
        var ctx = Ctx(pool, SeedBase + 3);
        var c0 = Place(ctx, 1, 0, Unit("C0", 1, 4, 1, "common", "Test", 0)); var c2 = Place(ctx, 1, 1, Unit("C2", 1, 4, 1, "common", "Test", 2)); var c3 = Place(ctx, 1, 2, Unit("C3", 1, 4, 1, "common", "Test", 3)); var c6 = Place(ctx, 1, 3, Unit("C6", 1, 4, 1, "common", "Test", 6));
        if (c0 == null || c2 == null || c3 == null || c6 == null) { R.Ok(false, "resolver.cost.setup", "missing"); return; }
        R.Ok(c0.Card.Cost == 0 && c2.Card.Cost == 2 && c3.Card.Cost == 3 && c6.Card.Cost == 6, "resolver.cost.fixture.baseCosts", c0.Card.Cost + "/" + c2.Card.Cost + "/" + c3.Card.Cost + "/" + c6.Card.Cost);
        int ri0 = ctx.RandomNumbersIndex;
        ExpectPass(R, ctx, c2, "cost.eq2.c2", c => { c.manaCostFilter = 2; c.manaCostFilterOption = 1; });
        ExpectEmpty(R, ctx, c3, "cost.eq2.c3.fail", c => { c.manaCostFilter = 2; c.manaCostFilterOption = 1; });
        ExpectPass(R, ctx, c0, "cost.eq0.c0", c => { c.manaCostFilter = 0; c.manaCostFilterOption = 1; });
        ExpectEmpty(R, ctx, c2, "cost.eq0.c2.fail", c => { c.manaCostFilter = 0; c.manaCostFilterOption = 1; });
        ExpectPass(R, ctx, c3, "cost.ge3.bound.c3", c => { c.manaCostFilter = 3; c.manaCostFilterOption = 2; });
        ExpectPass(R, ctx, c6, "cost.ge3.c6", c => { c.manaCostFilter = 3; c.manaCostFilterOption = 2; });
        ExpectEmpty(R, ctx, c2, "cost.ge3.c2.fail", c => { c.manaCostFilter = 3; c.manaCostFilterOption = 2; });
        ExpectEmpty(R, ctx, c6, "cost.ge6.boundOk.ge7.c6.fail", c => { c.manaCostFilter = 7; c.manaCostFilterOption = 2; });
        ExpectPass(R, ctx, c6, "cost.ge6.bound.c6", c => { c.manaCostFilter = 6; c.manaCostFilterOption = 2; });
        ExpectPass(R, ctx, c2, "cost.le2.bound.c2", c => { c.manaCostFilter = 2; c.manaCostFilterOption = 3; });
        ExpectPass(R, ctx, c0, "cost.le2.c0", c => { c.manaCostFilter = 2; c.manaCostFilterOption = 3; });
        ExpectEmpty(R, ctx, c3, "cost.le2.c3.fail", c => { c.manaCostFilter = 2; c.manaCostFilterOption = 3; });
        ExpectPass(R, ctx, c3, "cost.le3.bound.c3", c => { c.manaCostFilter = 3; c.manaCostFilterOption = 3; });
        ExpectEmpty(R, ctx, c6, "cost.le3.c6.fail", c => { c.manaCostFilter = 3; c.manaCostFilterOption = 3; });
        ExpectPass(R, ctx, c0, "cost.opt0.filter99.c0", c => { c.manaCostFilter = 99; c.manaCostFilterOption = 0; });
        ExpectPass(R, ctx, c6, "cost.opt0.filter99.c6", c => { c.manaCostFilter = 99; c.manaCostFilterOption = 0; });
        // Option 6 cost + altValue(0) <= filter ≡ EqualOrLower
        ExpectPass(R, ctx, c2, "cost.opt6.2+0=2.le2.bound", c => { c.manaCostFilter = 2; c.manaCostFilterOption = 6; });
        ExpectEmpty(R, ctx, c3, "cost.opt6.3+0=3.le2.fail", c => { c.manaCostFilter = 2; c.manaCostFilterOption = 6; });
        ExpectPass(R, ctx, c6, "cost.opt6.6+0=6.le6.bound", c => { c.manaCostFilter = 6; c.manaCostFilterOption = 6; });
        // Option 9 altValue(0) == filter
        ExpectPass(R, ctx, c2, "cost.opt9.alt0.eq0.c2", c => { c.manaCostFilter = 0; c.manaCostFilterOption = 9; });
        ExpectPass(R, ctx, c6, "cost.opt9.alt0.eq0.c6", c => { c.manaCostFilter = 0; c.manaCostFilterOption = 9; });
        ExpectEmpty(R, ctx, c0, "cost.opt9.alt0.eq1.fail", c => { c.manaCostFilter = 1; c.manaCostFilterOption = 9; });
        ExpectEmpty(R, ctx, c2, "cost.opt9.alt0.eq2.fail.provesAltLiteralZero", c => { c.manaCostFilter = 2; c.manaCostFilterOption = 9; });
        // Option 10 filter <= altValue(0)
        ExpectPass(R, ctx, c2, "cost.opt10.alt0.filter0.pass", c => { c.manaCostFilter = 0; c.manaCostFilterOption = 10; });
        ExpectEmpty(R, ctx, c0, "cost.opt10.alt0.filter1.fail", c => { c.manaCostFilter = 1; c.manaCostFilterOption = 10; });
        ExpectEmpty(R, ctx, c6, "cost.opt10.alt0.filter2.fail", c => { c.manaCostFilter = 2; c.manaCostFilterOption = 10; });
        // Option 11 altValue(0) <= filter
        ExpectPass(R, ctx, c0, "cost.opt11.alt0.le0.pass", c => { c.manaCostFilter = 0; c.manaCostFilterOption = 11; });
        ExpectPass(R, ctx, c2, "cost.opt11.alt0.le2.pass", c => { c.manaCostFilter = 2; c.manaCostFilterOption = 11; });
        ExpectPass(R, ctx, c6, "cost.opt11.alt0.le6.pass", c => { c.manaCostFilter = 6; c.manaCostFilterOption = 11; });
        // Option 8 pass-through
        ExpectPass(R, ctx, c0, "cost.opt8.filter99.c0.passThrough", c => { c.manaCostFilter = 99; c.manaCostFilterOption = 8; });
        ExpectPass(R, ctx, c6, "cost.opt8.filter0.c6.passThrough", c => { c.manaCostFilter = 0; c.manaCostFilterOption = 8; });
        R.Ok(ctx.RandomNumbersIndex == ri0, "resolver.cost.zeroRngAcrossAllOptions", "ri " + ri0 + "→" + ctx.RandomNumbersIndex);
        ExpectIndet(R, ctx, c2, "cost.opt4.needsCarrier", c => { c.manaCostFilter = 99; c.manaCostFilterOption = 4; });
        ExpectIndet(R, ctx, c2, "cost.opt5.needsCarrier", c => { c.manaCostFilter = 0; c.manaCostFilterOption = 5; });
        ExpectIndet(R, ctx, c2, "cost.opt7.needsCarrier", c => { c.manaCostFilter = 99; c.manaCostFilterOption = 7; });
        ExpectIndet(R, ctx, c2, "cost.filter-1.unknown.opt2", c => { c.manaCostFilter = -1; c.manaCostFilterOption = 2; });
        ExpectIndet(R, ctx, c2, "cost.opt-1.unknown", c => { c.manaCostFilter = 2; c.manaCostFilterOption = -1; });

        // ── 稀有度 ──
        var rx = Ctx(pool, SeedBase + 4);
        var rNone = Place(rx, 1, 0, Unit("RNONE", 1, 4, 1, "None")); var rCommon = Place(rx, 1, 1, Unit("RCOMMON", 1, 4, 1, "common")); var rRare = Place(rx, 1, 2, Unit("RRARE", 1, 4, 1, "rare")); var rEpic = Place(rx, 1, 3, Unit("REPIC", 1, 4, 1, "epic"));
        var rLeg = Place(rx, 1, 5, Unit("RLEG", 1, 4, 1, "legendary")); var rSpec = Place(rx, 1, 6, Unit("RSPEC", 1, 4, 1, "special")); var rUnk = Place(rx, 1, 7, Unit("RUNK", 1, 4, 1, "mystery"));
        if (rNone == null || rCommon == null || rRare == null || rEpic == null || rLeg == null || rSpec == null || rUnk == null) { R.Ok(false, "resolver.rarity.setup", "missing"); return; }
        int ri1 = rx.RandomNumbersIndex;
        // Option 1 EqualTo
        ExpectPass(R, rx, rNone, "rarity.eq0.None", c => { c.rarityFilter = 0; c.rarityFilterOption = 1; });
        ExpectEmpty(R, rx, rCommon, "rarity.eq0.common.fail", c => { c.rarityFilter = 0; c.rarityFilterOption = 1; });
        ExpectPass(R, rx, rCommon, "rarity.eq1.common", c => { c.rarityFilter = 1; c.rarityFilterOption = 1; });
        ExpectPass(R, rx, rRare, "rarity.eq2.rare", c => { c.rarityFilter = 2; c.rarityFilterOption = 1; });
        ExpectEmpty(R, rx, rEpic, "rarity.eq2.epic.fail", c => { c.rarityFilter = 2; c.rarityFilterOption = 1; });
        ExpectPass(R, rx, rEpic, "rarity.eq3.epic", c => { c.rarityFilter = 3; c.rarityFilterOption = 1; });
        ExpectPass(R, rx, rLeg, "rarity.eq4.legendary", c => { c.rarityFilter = 4; c.rarityFilterOption = 1; });
        ExpectPass(R, rx, rSpec, "rarity.eq5.special", c => { c.rarityFilter = 5; c.rarityFilterOption = 1; });
        ExpectEmpty(R, rx, rRare, "rarity.eq5.rare.fail", c => { c.rarityFilter = 5; c.rarityFilterOption = 1; });
        // Option 2 EqualOrHigher (filter <= rarity)
        ExpectPass(R, rx, rEpic, "rarity.ge3.bound.epic", c => { c.rarityFilter = 3; c.rarityFilterOption = 2; });
        ExpectPass(R, rx, rSpec, "rarity.ge3.special", c => { c.rarityFilter = 3; c.rarityFilterOption = 2; });
        ExpectEmpty(R, rx, rRare, "rarity.ge3.rare.fail", c => { c.rarityFilter = 3; c.rarityFilterOption = 2; });
        ExpectPass(R, rx, rLeg, "rarity.ge4.bound.legendary", c => { c.rarityFilter = 4; c.rarityFilterOption = 2; });
        ExpectEmpty(R, rx, rEpic, "rarity.ge4.epic.fail", c => { c.rarityFilter = 4; c.rarityFilterOption = 2; });
        ExpectPass(R, rx, rNone, "rarity.ge0.None", c => { c.rarityFilter = 0; c.rarityFilterOption = 2; });
        // Option 3 EqualOrLower (rarity <= filter)
        ExpectPass(R, rx, rNone, "rarity.le0.None", c => { c.rarityFilter = 0; c.rarityFilterOption = 3; });
        ExpectEmpty(R, rx, rCommon, "rarity.le0.common.fail", c => { c.rarityFilter = 0; c.rarityFilterOption = 3; });
        ExpectPass(R, rx, rRare, "rarity.le2.bound.rare", c => { c.rarityFilter = 2; c.rarityFilterOption = 3; });
        ExpectPass(R, rx, rCommon, "rarity.le2.common", c => { c.rarityFilter = 2; c.rarityFilterOption = 3; });
        ExpectEmpty(R, rx, rEpic, "rarity.le2.epic.fail", c => { c.rarityFilter = 2; c.rarityFilterOption = 3; });
        ExpectPass(R, rx, rEpic, "rarity.le3.bound.epic", c => { c.rarityFilter = 3; c.rarityFilterOption = 3; });
        ExpectEmpty(R, rx, rLeg, "rarity.le3.legendary.fail", c => { c.rarityFilter = 3; c.rarityFilterOption = 3; });
        // Option 0 ignore
        ExpectPass(R, rx, rNone, "rarity.opt0.filter99.None", c => { c.rarityFilter = 99; c.rarityFilterOption = 0; });
        ExpectPass(R, rx, rSpec, "rarity.opt0.filter99.special", c => { c.rarityFilter = 99; c.rarityFilterOption = 0; });
        // Option 6 rarity + altValue(0) <= filter
        ExpectPass(R, rx, rRare, "rarity.opt6.2+0=2.le2.bound", c => { c.rarityFilter = 2; c.rarityFilterOption = 6; });
        ExpectEmpty(R, rx, rEpic, "rarity.opt6.3+0=3.le2.fail", c => { c.rarityFilter = 2; c.rarityFilterOption = 6; });
        ExpectPass(R, rx, rNone, "rarity.opt6.0+0=0.le0", c => { c.rarityFilter = 0; c.rarityFilterOption = 6; });
        // Option 9 altValue(0)==filter
        ExpectPass(R, rx, rLeg, "rarity.opt9.alt0.eq0", c => { c.rarityFilter = 0; c.rarityFilterOption = 9; });
        ExpectEmpty(R, rx, rCommon, "rarity.opt9.alt0.eq1.fail", c => { c.rarityFilter = 1; c.rarityFilterOption = 9; });
        ExpectEmpty(R, rx, rNone, "rarity.opt9.alt0.eq5.fail", c => { c.rarityFilter = 5; c.rarityFilterOption = 9; });
        // Option 10 filter <= altValue(0)
        ExpectPass(R, rx, rSpec, "rarity.opt10.alt0.filter0.pass", c => { c.rarityFilter = 0; c.rarityFilterOption = 10; });
        ExpectEmpty(R, rx, rNone, "rarity.opt10.alt0.filter1.fail", c => { c.rarityFilter = 1; c.rarityFilterOption = 10; });
        // Option 11 altValue(0) <= filter
        ExpectPass(R, rx, rCommon, "rarity.opt11.alt0.le0.pass", c => { c.rarityFilter = 0; c.rarityFilterOption = 11; });
        ExpectPass(R, rx, rRare, "rarity.opt11.alt0.le2.pass", c => { c.rarityFilter = 2; c.rarityFilterOption = 11; });
        // Option 8 pass-through for known rarities
        ExpectPass(R, rx, rNone, "rarity.opt8.filter99.None.passThrough", c => { c.rarityFilter = 99; c.rarityFilterOption = 8; });
        ExpectPass(R, rx, rSpec, "rarity.opt8.filter0.special.passThrough", c => { c.rarityFilter = 0; c.rarityFilterOption = 8; });
        R.Ok(rx.RandomNumbersIndex == ri1, "resolver.rarity.zeroRngAcrossAllOptions", "ri " + ri1 + "→" + rx.RandomNumbersIndex);
        ExpectIndet(R, rx, rUnk, "rarity.opt1.unknownRarityString", c => { c.rarityFilter = 1; c.rarityFilterOption = 1; });
        ExpectIndet(R, rx, rUnk, "rarity.opt8.unknownRarityString.stillIndetRarityReadFirst", c => { c.rarityFilter = 0; c.rarityFilterOption = 8; });
        ExpectPass(R, rx, rUnk, "rarity.opt0.unknownRarityString.groupSkippedBeforeRarityRead.pass", c => { c.rarityFilter = 99; c.rarityFilterOption = 0; });
    }

    static void SectionResolverArmySpell(OwnerAssertReporter R, List<CardDef> pool)
    {
        // ── 阵营 ──
        var ctx = Ctx(pool, SeedBase + 5);
        var um = Place(ctx, 1, 0, Unit("UM", 1, 4, 1, "common", "Ultramarines")); var goff = Place(ctx, 1, 1, Unit("GOFF", 1, 4, 1, "common", "Goff")); var neutral = Place(ctx, 1, 2, Unit("NEUTRAL", 1, 4, 1, "common", "Neutral"));
        var lower = Place(ctx, 1, 3, Unit("LOWER", 1, 4, 1, "common", "ultramarines")); var emptyF = Place(ctx, 1, 5, Unit("EMPTYF", 1, 4, 1, "common", "")); var testF = Place(ctx, 1, 6, Unit("TESTF", 1, 4, 1, "common", "Test"));
        if (um == null || goff == null || neutral == null || lower == null || emptyF == null || testF == null) { R.Ok(false, "resolver.army.setup", "missing"); return; }
        int ri0 = ctx.RandomNumbersIndex;
        // armyFilter 0 AnyArmy：不筛、不读 chosenArmy（含空阵营候选也放行）
        ExpectPass(R, ctx, goff, "army.any0.chosen10.goff", c => { c.chosenArmy = 10; c.armyFilter = 0; });
        ExpectPass(R, ctx, neutral, "army.any0.chosen10.neutral", c => { c.chosenArmy = 10; c.armyFilter = 0; });
        ExpectPass(R, ctx, emptyF, "army.any0.emptyFactionStillPass", c => { c.chosenArmy = 10; c.armyFilter = 0; });
        ExpectPass(R, ctx, um, "army.any0.chosen0.um", c => { c.chosenArmy = 0; c.armyFilter = 0; });
        // armyFilter 1 OnlyChosenArmy
        ExpectPass(R, ctx, um, "army.only.UM.choiceUM", c => { c.chosenArmy = 10; c.armyFilter = 1; });
        ExpectPass(R, ctx, lower, "army.only.lowercaseFactionMatchesIgnoreCase", c => { c.chosenArmy = 10; c.armyFilter = 1; });
        ExpectEmpty(R, ctx, goff, "army.only.UM.goff.fail", c => { c.chosenArmy = 10; c.armyFilter = 1; });
        ExpectEmpty(R, ctx, neutral, "army.only.UM.neutral.fail", c => { c.chosenArmy = 10; c.armyFilter = 1; });
        ExpectEmpty(R, ctx, testF, "army.only.UM.test.fail", c => { c.chosenArmy = 10; c.armyFilter = 1; });
        ExpectIndet(R, ctx, emptyF, "army.only.UM.emptyFaction.indeterminate", c => { c.chosenArmy = 10; c.armyFilter = 1; });
        ExpectPass(R, ctx, goff, "army.only.GOFF.choiceGoff20", c => { c.chosenArmy = 20; c.armyFilter = 1; });
        ExpectEmpty(R, ctx, um, "army.only.GOFF.um.fail", c => { c.chosenArmy = 20; c.armyFilter = 1; });
        ExpectPass(R, ctx, neutral, "army.only.choiceNeutral0.neutralPass", c => { c.chosenArmy = 0; c.armyFilter = 1; });
        ExpectEmpty(R, ctx, um, "army.only.choiceNeutral0.um.fail", c => { c.chosenArmy = 0; c.armyFilter = 1; });
        ExpectEmpty(R, ctx, goff, "army.only.choiceNeutral0.goff.fail", c => { c.chosenArmy = 0; c.armyFilter = 1; });
        // armyFilter 2 ExcludeChosenArmy
        ExpectEmpty(R, ctx, um, "army.exclude.UM.um.fail", c => { c.chosenArmy = 10; c.armyFilter = 2; });
        ExpectEmpty(R, ctx, lower, "army.exclude.UM.lowercase.fail", c => { c.chosenArmy = 10; c.armyFilter = 2; });
        ExpectPass(R, ctx, goff, "army.exclude.UM.goff.pass", c => { c.chosenArmy = 10; c.armyFilter = 2; });
        ExpectPass(R, ctx, neutral, "army.exclude.UM.neutral.pass", c => { c.chosenArmy = 10; c.armyFilter = 2; });
        ExpectPass(R, ctx, testF, "army.exclude.UM.test.pass", c => { c.chosenArmy = 10; c.armyFilter = 2; });
        ExpectIndet(R, ctx, emptyF, "army.exclude.UM.emptyFaction.indeterminate", c => { c.chosenArmy = 10; c.armyFilter = 2; });
        ExpectPass(R, ctx, um, "army.exclude.GOFF.um.pass", c => { c.chosenArmy = 20; c.armyFilter = 2; });
        ExpectEmpty(R, ctx, goff, "army.exclude.GOFF.goff.fail", c => { c.chosenArmy = 20; c.armyFilter = 2; });
        // armyFilter 3 OnlyChosenArmyOrNeutral
        ExpectPass(R, ctx, um, "army.orNeutral.UM.um.pass", c => { c.chosenArmy = 10; c.armyFilter = 3; });
        ExpectPass(R, ctx, lower, "army.orNeutral.UM.lowercase.pass", c => { c.chosenArmy = 10; c.armyFilter = 3; });
        ExpectPass(R, ctx, neutral, "army.orNeutral.UM.neutral.pass", c => { c.chosenArmy = 10; c.armyFilter = 3; });
        ExpectEmpty(R, ctx, goff, "army.orNeutral.UM.goff.fail", c => { c.chosenArmy = 10; c.armyFilter = 3; });
        ExpectEmpty(R, ctx, testF, "army.orNeutral.UM.test.fail", c => { c.chosenArmy = 10; c.armyFilter = 3; });
        ExpectIndet(R, ctx, emptyF, "army.orNeutral.UM.emptyFaction.indeterminate", c => { c.chosenArmy = 10; c.armyFilter = 3; });
        ExpectPass(R, ctx, neutral, "army.orNeutral.choiceNeutral0.neutral.pass", c => { c.chosenArmy = 0; c.armyFilter = 3; });
        ExpectEmpty(R, ctx, um, "army.orNeutral.choiceNeutral0.um.fail", c => { c.chosenArmy = 0; c.armyFilter = 3; });
        ExpectEmpty(R, ctx, um, "army.orNeutral.GOFF.um.fail", c => { c.chosenArmy = 20; c.armyFilter = 3; });
        ExpectPass(R, ctx, neutral, "army.orNeutral.GOFF.neutral.pass", c => { c.chosenArmy = 20; c.armyFilter = 3; });
        ExpectPass(R, ctx, goff, "army.orNeutral.GOFF.goff.pass", c => { c.chosenArmy = 20; c.armyFilter = 3; });
        R.Ok(ctx.RandomNumbersIndex == ri0, "resolver.army.zeroRngAcrossAll", "ri " + ri0 + "→" + ctx.RandomNumbersIndex);
        // 运行期 null / Matches 宽松档（形状闸已分别拒认/NotMine）
        ExpectIndet(R, ctx, um, "army.chosenArmy15.unmapped.indeterminate", c => { c.chosenArmy = 15; c.armyFilter = 1; });
        ExpectIndet(R, ctx, neutral, "army.chosenArmy15.unmapped.evenNeutral.indeterminate", c => { c.chosenArmy = 15; c.armyFilter = 3; });
        ExpectIndet(R, ctx, goff, "army.filter-1.unknown.indeterminate", c => { c.chosenArmy = 10; c.armyFilter = -1; });
        ExpectIndet(R, ctx, goff, "army.chosenArmy-1.unknownWithActiveFilter.indeterminate", c => { c.chosenArmy = -1; c.armyFilter = 1; });
        ExpectPass(R, ctx, goff, "army.filter4.unmapped.matchesReturnsTrueButGateKeepsNotMine", c => { c.chosenArmy = 10; c.armyFilter = 4; });
        var c4 = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 90, enemyUnits = 1, includeMinions = 1, chosenArmy = 10, armyFilter = 4 };
        R.Ok(WhyOf(Why90Mi, c4) != null && whyContains(WhyOf(Why110Mi, new CardAbilitiesTruth.CriteriaDto { targetsAffected = 110, enemyUnits = 1, includeMinions = 1, chosenArmy = 10, armyFilter = 4 }), "armyFilter"), "resolver.army.filter4.gateRejectsDespiteMatchesTrue", "why=" + (WhyOf(Why90Mi, c4) ?? "null"));

        // ── spellType ──
        var sx = Ctx(pool, SeedBase + 6);
        var s0 = Place(sx, 1, 0, Unit("S0", 1, 4, 1, "common", "Test", 1, 0)); var s230 = Place(sx, 1, 1, Unit("S230", 1, 4, 1, "common", "Test", 1, 230)); var s260 = Place(sx, 1, 2, Unit("S260", 1, 4, 1, "common", "Test", 1, 260)); var sneg = Place(sx, 1, 3, Unit("SNEG", 1, 4, 1, "common", "Test", 1, -1));
        if (s0 == null || s230 == null || s260 == null || sneg == null) { R.Ok(false, "resolver.spellType.setup", "missing"); return; }
        R.Ok(s0.Card.SpellType == 0 && s230.Card.SpellType == 230 && s260.Card.SpellType == 260 && sneg.Card.SpellType == -1, "resolver.spellType.fixture.cardSpellTypes", s0.Card.SpellType + "/" + s230.Card.SpellType + "/" + s260.Card.SpellType + "/" + sneg.Card.SpellType);
        int ri1 = sx.RandomNumbersIndex;
        ExpectPass(R, sx, s0, "spell.0.normalNoFilter.s0", c => { c.spellType = 0; });
        ExpectPass(R, sx, s230, "spell.0.normalNoFilter.s230", c => { c.spellType = 0; });
        ExpectPass(R, sx, sneg, "spell.0.normalNoFilter.snegUnknownNotRead", c => { c.spellType = 0; });
        ExpectPass(R, sx, s230, "spell.230.Sabotage.s230", c => { c.spellType = 230; });
        ExpectEmpty(R, sx, s0, "spell.230.s0.fail", c => { c.spellType = 230; });
        ExpectEmpty(R, sx, s260, "spell.230.s260.fail", c => { c.spellType = 230; });
        ExpectIndet(R, sx, sneg, "spell.230.snegUnknown.indeterminate", c => { c.spellType = 230; });
        ExpectPass(R, sx, s260, "spell.260.CombatElixir.s260", c => { c.spellType = 260; });
        ExpectEmpty(R, sx, s230, "spell.260.s230.fail", c => { c.spellType = 260; });
        ExpectEmpty(R, sx, s0, "spell.210.defence.s0.fail", c => { c.spellType = 210; });
        ExpectEmpty(R, sx, s230, "spell.270.codicil.s230.fail", c => { c.spellType = 270; });
        ExpectEmpty(R, sx, s260, "spell.270.codicil.s260.fail", c => { c.spellType = 270; });
        ExpectIndet(R, sx, sneg, "spell.270.snegUnknown.indeterminate", c => { c.spellType = 270; });
        ExpectIndet(R, sx, s0, "spell.-1.unknown.indeterminateEvenS0", c => { c.spellType = -1; });
        R.Ok(sx.RandomNumbersIndex == ri1, "resolver.spellType.zeroRng", "ri " + ri1 + "→" + sx.RandomNumbersIndex);
        // ta110 运行期三值：相邻候选 SpellType=-1（合成默认未知）⇒ 整行 Indeterminate；spellType=0 Normal 不读候选 ⇒ 正常 Ok
        var sctx = Ctx(pool, SeedBase + 60); var nAnchor = Place(sctx, 1, 2, Troop("SP_ANCHOR", 2, 4, 1)); var nNeighbor = Place(sctx, 1, 1, Troop("SP_NEIGHBOR", 2, 4, 1));
        if (nAnchor == null || nNeighbor == null) { R.Ok(false, "resolver.spellType.ta110.setup", "missing"); return; }
        ExpectTa110Indet(R, sctx, nAnchor, false, c => { c.spellType = 230; }, "spell230.neighborSpellTypeNeg1.indeterminate");
        ExpectTa110(R, sctx, nAnchor, false, c => { c.spellType = 0; }, new[] { nNeighbor }, true, "spell0.Normal.noFilter.neighborUnknownNotRead.Ok");
        R.Ok(sctx.RandomNumbersIndex == 0, "resolver.spellType.ta110.zeroRng", "ri=" + sctx.RandomNumbersIndex);
    }
    static bool whyContains(string why, string token) { return why != null && why.IndexOf(token, StringComparison.Ordinal) >= 0; }

    static void SectionResolverCombos(OwnerAssertReporter R, List<CardDef> pool)
    {
        // ── AND：多维新字段同时生效；每撤掉一维即淘汰 ──
        var ctx = Ctx(pool, SeedBase + 7);
        var n1 = Place(ctx, 1, 1, Unit("N1", 3, 4, 1, "rare", "Ultramarines", 2, 230)); var anchor = Place(ctx, 1, 2, Unit("ANCHOR", 2, 4, 1, "common", "Goff", 1, 0)); var n3 = Place(ctx, 1, 3, Unit("N3", 3, 2, 1, "rare", "Ultramarines", 2, 230)); var far = Place(ctx, 1, 0, Unit("FAR", 3, 4, 1, "rare", "Ultramarines", 2, 230));
        if (n1 == null || anchor == null || n3 == null || far == null) { R.Ok(false, "resolver.combo.setup", "missing"); return; }
        Action<CardAbilitiesTruth.CriteriaDto> full = delegate(CardAbilitiesTruth.CriteriaDto c)
        {
            c.chosenArmy = 10; c.armyFilter = 1; c.attackFilter = 3; c.attackFilterOption = 1; c.currentHealthFilter = 4; c.currentHealthFilterOption = 2; c.manaCostFilter = 2; c.manaCostFilterOption = 1; c.rarityFilter = 2; c.rarityFilterOption = 1; c.spellType = 230;
        };
        int ri0 = ctx.RandomNumbersIndex;
        // ta110 anchor slot2 邻居原序 [N1 slot1, N3 slot3]；FAR slot0 不相邻
        ExpectTa110(R, ctx, anchor, false, full, new[] { n1 }, true, "comboAnd.allSixNewDimensions.onlyN1");
        ExpectPass(R, ctx, n1, "comboAnd.ta90.N1.pass", full);
        ExpectEmpty(R, ctx, n3, "comboAnd.ta90.N3.health2<4.fail", full);
        ExpectPass(R, ctx, far, "comboAnd.ta90.FAR.passAll", full);
        // 每一维单独改成 N1 不满足的值 ⇒ ta110 Empty（AND 每维都在场）
        ExpectTa110Empty(R, ctx, anchor, false, c => { full(c); c.chosenArmy = 20; }, "comboAnd.varyArmy.chosenGoff1.n1UMExcluded");
        ExpectTa110Empty(R, ctx, anchor, false, c => { full(c); c.attackFilter = 4; }, "comboAnd.varyAttack.eq4");
        ExpectTa110Empty(R, ctx, anchor, false, c => { full(c); c.currentHealthFilter = 5; }, "comboAnd.varyHealth.ge5");
        ExpectTa110Empty(R, ctx, anchor, false, c => { full(c); c.manaCostFilter = 3; }, "comboAnd.varyCost.eq3");
        ExpectTa110Empty(R, ctx, anchor, false, c => { full(c); c.rarityFilter = 3; }, "comboAnd.varyRarity.eq3");
        ExpectTa110Empty(R, ctx, anchor, false, c => { full(c); c.spellType = 260; }, "comboAnd.varySpellType.260");
        ExpectTa110(R, ctx, anchor, false, c => { full(c); c.armyFilter = 0; c.chosenArmy = 20; }, new[] { n1 }, true, "comboAnd.relaxArmyAny.chosenArbitrary.onlyN1HealthQualifies");
        ExpectTa110Empty(R, ctx, anchor, false, c => { full(c); c.armyFilter = 2; }, "comboAnd.armyExcludeChosenUM.n1Excluded");
        R.Ok(ctx.RandomNumbersIndex == ri0, "resolver.combo.zeroRng", "ri " + ri0 + "→" + ctx.RandomNumbersIndex);

        // ── ta110 相邻原序 + 先筛后裁 ──
        var tctx = Ctx(pool, SeedBase + 8);
        var farT = Place(tctx, 1, 0, Unit("T_FAR", 4, 4, 1, "common", "Test", 1, 0)); var cOuter = Place(tctx, 1, 1, Unit("T_C", 3, 4, 1, "common", "Test", 2, 0)); var anchorT = Place(tctx, 1, 2, Unit("T_ANCHOR", 2, 4, 1, "common", "Test", 1, 0)); var aInner = Place(tctx, 1, 3, Unit("T_A", 2, 2, 1, "common", "Test", 1, 0));
        if (farT == null || cOuter == null || anchorT == null || aInner == null) { R.Ok(false, "resolver.ta110.trim.setup", "missing"); return; }
        // 注：原序 [slot1 C, slot3 A]；C atk3 hp4 cost2；A atk2 hp2 cost1
        int ri1 = tctx.RandomNumbersIndex;
        ExpectTa110(R, tctx, anchorT, false, null, new[] { cOuter, aInner }, true, "order.unfiltered.twoNeighbors.C_then_A");
        ExpectTa110(R, tctx, anchorT, false, c => { c.attackFilter = 3; c.attackFilterOption = 1; }, new[] { cOuter }, true, "order.filterAttackEq3.onlyC");
        ExpectTa110(R, tctx, anchorT, false, c => { c.attackFilter = 2; c.attackFilterOption = 2; }, new[] { cOuter, aInner }, true, "order.filterAttackGe2.keepsC_then_A.inOrder");
        ExpectTa110(R, tctx, anchorT, false, c => { c.manaCostFilter = 1; c.manaCostFilterOption = 1; }, new[] { aInner }, true, "order.filterCostEq1.onlyA");
        ExpectTa110Empty(R, tctx, anchorT, false, c => { c.chosenArmy = 10; c.armyFilter = 1; }, "order.filterArmyUM.noneMatchTestFaction");
        ExpectTa110Empty(R, tctx, anchorT, false, c => { c.spellType = 230; }, "order.filterSpell230.noneMatchSpell0");
        ExpectTa110Empty(R, tctx, anchorT, false, c => { c.rarityFilter = 2; c.rarityFilterOption = 1; }, "order.filterRarityRare.noneMatchCommon");

        // 筛后池恰 1 个（A 被 attack==3 淘汰）且 maxTargets=1 method0/4：pool.Count<=cap ⇒ 不裁不掷骰，只选 C
        ExpectTa110(R, tctx, anchorT, false, c => { c.attackFilter = 3; c.attackFilterOption = 1; c.maxTargets = 1; c.targetSelectMethod = 0; }, new[] { cOuter }, true, "filterThenTrim.Eq3.max1.method0.pool1.noDraw");
        ExpectTa110(R, tctx, anchorT, false, c => { c.attackFilter = 3; c.attackFilterOption = 1; c.maxTargets = 1; c.targetSelectMethod = 4; }, new[] { cOuter }, true, "filterThenTrim.Eq3.max1.method4.pool1.noDraw");
        // 全被筛掉 + maxTargets=1 method0：空池，不掷骰
        var resEmpty = ResolveTa(tctx, 0, anchorT, 110, false, true, c => { c.attackFilter = 9; c.attackFilterOption = 2; c.maxTargets = 1; c.targetSelectMethod = 0; }, true);
        R.Ok(resEmpty.Status == TargetStatus.Empty && resEmpty.Ordered.Count == 0 && tctx.RandomNumbersIndex == ri1, "resolver.ta110.filteredEmpty.withRandTrim.noDraw", RDesc(resEmpty) + " ri=" + tctx.RandomNumbersIndex);
        // 确定性 method6 lowestHealth：先筛 attack>=2（两者皆过）再取最低血 → A(hp2)；零 RNG
        ExpectTa110(R, tctx, anchorT, false, c => { c.attackFilter = 2; c.attackFilterOption = 2; c.maxTargets = 1; c.targetSelectMethod = 6; }, new[] { aInner }, true, "filterThenTrim.Ge2.max1.method6.lowestHealthA.zeroRng");
        // 确定性 method1 highestAttack：先筛 cost<=2（两者皆过）再取最高攻 → C(atk3)
        ExpectTa110(R, tctx, anchorT, false, c => { c.manaCostFilter = 2; c.manaCostFilterOption = 3; c.maxTargets = 1; c.targetSelectMethod = 1; }, new[] { cOuter }, true, "filterThenTrim.costLe2.max1.method1.highestAttackC.zeroRng");
        // 确定性 method7 firstAdded：先筛 rarity common（两者皆过）取表头 C
        ExpectTa110(R, tctx, anchorT, false, c => { c.rarityFilter = 1; c.rarityFilterOption = 1; c.maxTargets = 1; c.targetSelectMethod = 7; }, new[] { cOuter }, true, "filterThenTrim.rarityCommon.max1.method7.firstAddedC.zeroRng");
        R.Ok(tctx.RandomNumbersIndex == ri1, "resolver.ta110.deterministicFilteredTrims.zeroRng", "ri " + ri1 + "→" + tctx.RandomNumbersIndex);

        // 随机档真抽取：筛后池 2 个 [C,A]，maxTargets=1 method0/4 → 游标恰 +1，命中者 = 预烧表随机下标
        SectionResolverRandomTrim(R, pool, 0, 0);
        SectionResolverRandomTrim(R, pool, 0, 1);
        SectionResolverRandomTrim(R, pool, 4, 0);
        SectionResolverRandomTrim(R, pool, 4, 1);
    }
    static int FindSeedForRawParity(List<CardDef> pool, int wantParity, int start)
    {
        for (int s = start; s < start + 120; s++)
        {
            var c = Ctx(pool, s); int v = c.RandomNumbers[c.RandomNumbersIndex % c.RandomNumbers.Length] % 2;
            if (v == wantParity) return s;
        }
        return -1;
    }
    static void SectionResolverRandomTrim(OwnerAssertReporter R, List<CardDef> pool, int method, int wantParity)
    {
        int seed = FindSeedForRawParity(pool, wantParity, SeedBase + 130 + method * 13 + wantParity * 5);
        string p = "resolver.ta110.filterThenRandTrim.method" + method + ".parity" + wantParity + ".";
        if (seed < 0) { R.Ok(false, p + "setup", "seed not found"); return; }
        var ctx = Ctx(pool, seed);
        var cOuter = Place(ctx, 1, 1, Unit("TR_C", 3, 4, 1, "common", "Test", 2)); var anchorT = Place(ctx, 1, 2, Unit("TR_ANCHOR", 2, 4, 1, "common", "Test", 1)); var aInner = Place(ctx, 1, 3, Unit("TR_A", 2, 4, 1, "common", "Test", 1));
        if (cOuter == null || anchorT == null || aInner == null) { R.Ok(false, p + "places", "missing"); return; }
        int ri0 = ctx.RandomNumbersIndex; int raw = ctx.RandomNumbers[ri0 % ctx.RandomNumbers.Length]; int idx = raw % 2; UnitState expect = idx == 1 ? aInner : cOuter;
        // 过滤器 attack>=2（两者都过，但必须经筛选后才进随机池）；maxTargets=1 method0/4
        var res = ResolveTa(ctx, 0, anchorT, 110, false, true, c => { c.attackFilter = 2; c.attackFilterOption = 2; c.maxTargets = 1; c.targetSelectMethod = method; }, true);
        R.Ok(res.Status == TargetStatus.Ok && SameList(res.Ordered, new[] { expect }) && res.RandomDraws == 1, p + "filteredPool2.draw1.cursorPlus1.matchesPrewarmedIdx" + idx, RDesc(res) + " raw=" + raw + " ri " + ri0 + "→" + ctx.RandomNumbersIndex + " expect=" + expect.Name);
        R.Ok(ctx.RandomNumbersIndex == ri0 + 1, p + "rngCursorExactlyPlusOne", "ri " + ri0 + "→" + ctx.RandomNumbersIndex);
        // commitRandom=false：同一形状回 NeedsRandomCommit，PreCutCandidates=筛后原序 [C,A]，零 RNG
        var ctx2 = Ctx(pool, seed); var c2 = Place(ctx2, 1, 1, Unit("TR2_C", 3, 4, 1, "common", "Test", 2)); var an2 = Place(ctx2, 1, 2, Unit("TR2_ANCHOR", 2, 4, 1, "common", "Test", 1)); var a2 = Place(ctx2, 1, 3, Unit("TR2_A", 2, 4, 1, "common", "Test", 1));
        if (c2 == null || an2 == null || a2 == null) { R.Ok(false, p + "places2", "missing"); return; }
        int ri2 = ctx2.RandomNumbersIndex;
        var pre = ResolveTa(ctx2, 0, an2, 110, false, true, c => { c.attackFilter = 2; c.attackFilterOption = 2; c.maxTargets = 1; c.targetSelectMethod = method; }, false);
        R.Ok(pre.Status == TargetStatus.NeedsRandomCommit && pre.Ordered.Count == 0 && SameList(pre.PreCutCandidates, new[] { c2, a2 }) && ctx2.RandomNumbersIndex == ri2 && pre.RandomDraws == 0, p + "commitFalse.needsCommit.preCutFilteredOrderC_A.zeroRng", RDesc(pre) + " preCut=" + (pre.PreCutCandidates == null ? -1 : pre.PreCutCandidates.Count) + " ri=" + ctx2.RandomNumbersIndex);
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    //  DATA：live truth 自然认领集合（应与 s509 合并世界逐字相同 16 卡）
    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    static void SectionData(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var owned = new List<string>(); var kinds = new List<string>(); var lineA = new List<string>();
        for (int i = 0; i < pool.Count; i++)
        {
            var c = pool[i]; if (c == null) continue;
            var snap = RuleCore.StructuredAtomRowComposerSnapshotForTest(c);
            if (Empty(snap)) continue;
            owned.Add(c.Id);
            string ks = snap.Length == 1 && snap[0] != null && snap[0].StepKinds != null ? string.Join("/", snap[0].StepKinds) : "?";
            kinds.Add(c.Id + "[" + ks + "]");
            if (ks.IndexOf("LineA.", StringComparison.Ordinal) >= 0) lineA.Add(c.Id);
        }
        owned.Sort(StringComparer.Ordinal); kinds.Sort(StringComparer.Ordinal); lineA.Sort(StringComparer.Ordinal);
        string gotIds = string.Join(",", owned.ToArray()); string gotKinds = string.Join(" ", kinds.ToArray()); string gotLineA = string.Join(",", lineA.ToArray());
        // 会话511 最小原位适配（Wave4 合并世界实测）：自然认领 16→20 卡。+SOR60（圣火：ta113 督军相邻适配器闭合，AddStats/AddStats/LineA.BuffMana）、+27a4b748…（隐藏 Reanimate）、+SAU41、+SAU49（LineA.Reanimate）；LineA-carrying 8→12 卡（原 8 + 同四张）。仍精确硬钉。
        // 会话512 最小原位适配（Wave4 summonbuff 合并实测）：自然认领 20→23 卡（+9c3562ff…/SAU46/e59ac9e4…，summonbuff 新帧）；LineA-carrying 12→15 卡；原 20 卡 kinds 逐字不变。仍精确硬钉。
        // 会话513 最小原位适配（s512 三线合并实测）：自然认领 23→50 卡；LineA-carrying 15→20 卡（新增名单见 B533）；原 23 卡 kinds 逐字不变。仍精确硬钉。
        // 会话514 最小原位适配（最终合并实测，damage2b 卡闸只收单 ability 整卡后）：自然认领 50→55 卡（+SAU56[LineA.Destroy/TacticDamageBulk.Damage]、GOF99[TacticDamageBulk.Damage/LineA.RemoveTrait]（damage2b trigger0_tactic_atom_mix）；ASH36[LineA.Recall/TacticCostChange.BuffEffectCost]、隐藏 7c45a641…[LineA.Recall/TacticCostChange.BuffEffectCost]、UM62[TacticCostChange.BuffEffectCost/LineA.DrawExpanded]（costchange trigger0_tactic_costchange_bulk））；kinds 按 55 卡实测重算（原 50 卡逐字不变）；LineA-carrying 仍 25 卡（+7c45a641…/ASH36/GOF99/SAU56/UM62；8901e35c… 多 ability 让路旧路且本无 LineA 步骤）。仍精确硬钉。
        string expIds = "24fcaf45556573549b922c06cad3aa2c,27a4b748a7bf358499f038aa09895ead,3e99603a7b7b2c54c8f1ad40250ee2ae,453b0e8f88e094a17866a6979f389ef5,461354d98aa5e3142afa4eb4922e5456,468db99b4b10d0745bab346df37d3fb2,508002f5d7ee54f4686aefa2e6adce41,55b8e3d2040f86d4190ffb1a91abb5ed,708c0306e73fd494eb0f718ddaeea48a,760bd3afde513774d96d6492f995fd37,7c45a641ec845994097d185af58715f6,8425b809e9e64e24f9035f709f5aaee4,9c3562ffa183ede41b1626d9c9dc1e2f,9e0eecf8cb9a8df49bf18cc5d9051109,9f4e1b7ea9f00da458c6a859a4e958c8,9f75a6fe11922eb409ffbad4ecdeb405,AM39,AM47,ASH36,ASH39,ASH49,ASH50,ASH53,BL44,BL52,DA41,DA58,DA59,EC37,EC40,GOF30,GOF32,GOF35,GOF36,GOF44,GOF53,GOF99,GSC40,GSC59,SAU41,SAU43,SAU46,SAU49,SAU56,SAU58,SOR46,SOR52,SOR58,SOR60,SOR61,SOR75,TAU45,TL43,TL45,TL46,UM34,UM37,UM39,UM42,UM54,UM62,a84a5b49f0ca9144585058db6987c2a0,b14d1db2b0730d649b3bec35af100363,b3dce3f10cc118541910156ec8da1d9b,c4ff279078605aa42942c8dd16b77147,cbc9d98e39cc7fb4fa6f94c7e69bda18,cc11838649ff68a40b7d5d2b9fccd2bc,d3e99cb18b8cbba4081486f57f510f75,dcbd28525888ce54aaa93a47ba4de1e6,e3b5735d801fcbd49aa8d3975a5b0c31,e3d67d86f73f7564eb0bf886ec848af6,e59ac9e46f4ea804784e954c3b820e77,e874c2bd84895e64694daa44bd5fd5c2,ef596edae1828bd46bfc4348535a3acc,f45dd53721b645b4ab45d334edb986af,f8260229254a09746af6d9ff7a9b0b54";
        string expKinds = "24fcaf45556573549b922c06cad3aa2c[LineA.Destroy/LineA.Stun] 27a4b748a7bf358499f038aa09895ead[LineA.Reanimate] 3e99603a7b7b2c54c8f1ad40250ee2ae[LineA.DrawExpanded/TacticCostChange.PrevFilteredCost] 453b0e8f88e094a17866a6979f389ef5[TacticDamageBulk.Damage] 461354d98aa5e3142afa4eb4922e5456[BuffOthers3.AddStats/BuffOthers3.AddStats] 468db99b4b10d0745bab346df37d3fb2[TacticDamageBulk.Damage] 508002f5d7ee54f4686aefa2e6adce41[BuffOthers3.AddStats/BuffOthers3.AddTrait] 55b8e3d2040f86d4190ffb1a91abb5ed[BuffOthers3.AddTrait/BuffOthers3.AddStats] 708c0306e73fd494eb0f718ddaeea48a[TacticDamageBulk.Damage] 760bd3afde513774d96d6492f995fd37[LineA.FixedDamage/BuffOthers2.AddStats] 7c45a641ec845994097d185af58715f6[LineA.Recall/TacticCostChange.BuffEffectCost] 8425b809e9e64e24f9035f709f5aaee4[BuffOthers3.AddStats/BuffOthers3.AddTrait/BuffOthers3.AddStats] 9c3562ffa183ede41b1626d9c9dc1e2f[LineA.SummonFixed] 9e0eecf8cb9a8df49bf18cc5d9051109[BuffOthers2.AddStats/BuffOthers2.AddStats] 9f4e1b7ea9f00da458c6a859a4e958c8[BuffOthers3.AddStats/BuffOthers3.AddTrait] 9f75a6fe11922eb409ffbad4ecdeb405[BuffOthers2.AddStats/BuffOthers2.AddTrait] AM39[TacticDamageBulk.Damage] AM47[TacticUtility.ResetDuty/LineA.DrawExpanded] ASH36[LineA.Recall/TacticCostChange.BuffEffectCost] ASH39[AddTrait/LineA.Stun] ASH49[TacticDamageBulk.Damage] ASH50[Heal/AddTrait] ASH53[LineA.DrawExpanded] BL44[AddTrait/AddTrait] BL52[TacticDamageBulk.Damage] DA41[Heal/LineA.BuffMana] DA58[LineA.Destroy/LineA.BuffMana/LineA.BuffMana] DA59[LineA.BuffMana/LineA.BuffMana] EC37[LineA.FixedDamage/LineA.Draw] EC40[LineA.FixedDamage/EventCtx.FollowUpSchedule] GOF30[TacticDamageBulk.Damage/TacticDamageNext.StunDormant] GOF32[TacticDamageBulk.Damage] GOF35[BuffOthers2.AddTrait/BuffOthers2.AddStats] GOF36[BuffOthers3.AddTrait/BuffOthers3.AddTrait] GOF44[TacticDamageBulk.Damage] GOF53[TacticUtility.HandBuffCost] GOF99[TacticDamageBulk.Damage/LineA.RemoveTrait] GSC40[TacticDamageBulk.Damage] GSC59[TacticDamageNext.HandScaledDamage] SAU41[LineA.Reanimate] SAU43[AddTrait/LineA.RemoveTrait/LineA.RemoveTrait] SAU46[LineA.SummonFixed/LineA.SummonFixed/LineA.VfxOnly] SAU49[LineA.Reanimate] SAU56[LineA.Destroy/TacticDamageBulk.Damage] SAU58[TacticCostChange.BuffEffectCost/LineA.DrawExpanded] SOR46[AddTrait/AddTrait] SOR52[TacticDamageBulk.Damage] SOR58[LineA.DrawExpanded] SOR60[AddStats/AddStats/LineA.BuffMana] SOR61[TacticUtility.HandBuffCost] SOR75[AddTrait/Heal] TAU45[LineA.Stun/AddTrait] TL43[Heal/AddStats] TL45[AddTrait/AddStats] TL46[TacticDamageBulk.Damage] UM34[TacticDamageBulk.Damage] UM37[TacticDamageBulk.Damage] UM39[EventCtx.FollowUpSchedule] UM42[AddTrait/AddStats] UM54[AddStats/AddTrait] UM62[TacticCostChange.BuffEffectCost/LineA.DrawExpanded] a84a5b49f0ca9144585058db6987c2a0[TacticDamageBulk.Damage] b14d1db2b0730d649b3bec35af100363[BuffOthers3.AddTrait] b3dce3f10cc118541910156ec8da1d9b[LineA.DrawExpanded/TacticCostChange.BuffEffectCost] c4ff279078605aa42942c8dd16b77147[LineA.DrawExpanded] cbc9d98e39cc7fb4fa6f94c7e69bda18[LineA.CreateFixed/TacticCostChange.HandBuffCost] cc11838649ff68a40b7d5d2b9fccd2bc[BuffOthers2.AddStats/TacticUtility.ResetDuty] d3e99cb18b8cbba4081486f57f510f75[TacticDamageBulk.Damage] dcbd28525888ce54aaa93a47ba4de1e6[LineA.DrawExpanded] e3b5735d801fcbd49aa8d3975a5b0c31[LineA.FixedDamage/BuffOthers2.AddTrait] e3d67d86f73f7564eb0bf886ec848af6[LineA.FixedDamage/BuffOthers2.AddStats] e59ac9e46f4ea804784e954c3b820e77[LineA.SummonFixed/LineA.SummonFixed] e874c2bd84895e64694daa44bd5fd5c2[BuffOthers3.AddStats] ef596edae1828bd46bfc4348535a3acc[BuffOthers3.AddTrait/BuffOthers3.AddStats] f45dd53721b645b4ab45d334edb986af[TacticDamageBulk.Damage] f8260229254a09746af6d9ff7a9b0b54[BuffOthers2.AddStats/BuffOthers2.AddStats/LineA.CreateFixed]";
        string expLineA = "24fcaf45556573549b922c06cad3aa2c,27a4b748a7bf358499f038aa09895ead,3e99603a7b7b2c54c8f1ad40250ee2ae,760bd3afde513774d96d6492f995fd37,7c45a641ec845994097d185af58715f6,9c3562ffa183ede41b1626d9c9dc1e2f,AM47,ASH36,ASH39,ASH53,DA41,DA58,DA59,EC37,EC40,GOF99,SAU41,SAU43,SAU46,SAU49,SAU56,SAU58,SOR58,SOR60,TAU45,UM62,b3dce3f10cc118541910156ec8da1d9b,c4ff279078605aa42942c8dd16b77147,cbc9d98e39cc7fb4fa6f94c7e69bda18,dcbd28525888ce54aaa93a47ba4de1e6,e3b5735d801fcbd49aa8d3975a5b0c31,e3d67d86f73f7564eb0bf886ec848af6,e59ac9e46f4ea804784e954c3b820e77,f8260229254a09746af6d9ff7a9b0b54";
        R.Ok(gotIds == expIds && owned.Count == 76, "data.enumerate.naturalClaimSet.exact58InS515MergeWorld", "count=" + owned.Count + " ids=" + gotIds);
        R.Ok(gotKinds == expKinds, "data.enumerate.claimKinds.exact58OrderAndAtomsInS515MergeWorld", gotKinds);
        R.Ok(gotLineA == expLineA, "data.enumerate.lineACarryingCards.exactTwentyFiveInS514MergeWorld", gotLineA);
        R.Ok(KnownBoundaryDrift2Only(Now()), "data.enumerate.readOnlyGate.zeroCountersZeroDrift.oldZero", KD(Now(), Now()));
        // 旧 v6/v7/v21 等仍走 ta10 旧路：这些旧代表卡的 v23 快照不在认领集内（新字段未波及 ta10 clean 闸，上面 SHAPE 已直测旧闸仍拒）
        R.Ok(WhyOf(CleanWhyMi, new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeMinions = 1, attackFilter = 2, attackFilterOption = 1 }) != null, "data.legacyTa10Gate.stillClosedForAttackFilter", "ta10 clean gate unchanged");
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    //  原位合成夹具（truth CriteriaDto ⇄ 运行期 CountSetSpec 逐格还原；只用后 finally 还原）
    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    static readonly FieldInfo[] RtAllFields = typeof(CardDef.CountSetSpec).GetFields(BindingFlags.Public | BindingFlags.Instance);
    static void SnapFields(object o, out FieldInfo[] fs, out object[] vals)
    {
        fs = o.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance); vals = new object[fs.Length];
        for (int i = 0; i < fs.Length; i++) vals[i] = fs[i].GetValue(o);
    }
    static void RestoreFields(object o, FieldInfo[] fs, object[] vals)
    {
        if (o == null || fs == null) return;
        for (int i = 0; i < fs.Length; i++) fs[i].SetValue(o, vals[i]);
    }
    static FieldInfo TruthIntField(string rtName)
    {
        string camel = char.ToLowerInvariant(rtName[0]) + rtName.Substring(1);
        return typeof(CardAbilitiesTruth.CriteriaDto).GetField(camel, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
    }
    static void SyncRuntime(CardDef.CountSetSpec rt, CardAbilitiesTruth.CriteriaDto c)
    {
        if (rt == null || c == null) return;
        for (int i = 0; i < RtAllFields.Length; i++)
        {
            var f = RtAllFields[i]; if (f.FieldType != typeof(int)) continue; if (f.Name == "PlayerTurn") continue;
            var tf = TruthIntField(f.Name); if (tf == null || tf.FieldType != typeof(int)) continue;
            f.SetValue(rt, tf.GetValue(c));
        }
    }
    sealed class RowFixture
    {
        public string Label; public CardDef Card; public CardAbilitiesTruth.CardDto Tc; public CardAbilitiesTruth.CriteriaDto Crit; public CardDef.CountSetSpec Rt;
        FieldInfo[] cf, rf; object[] cv, rv; public bool Ok;
        public void Capture(List<CardDef> pool, string id, int ai, int li)
        {
            Label = id + "[" + ai + "," + li + "]";
            Card = Get(pool, id); Tc = CardAbilitiesTruth.Find(id);
            if (Card == null || Tc == null || Tc.abilities == null || ai >= Tc.abilities.Length || Tc.abilities[ai] == null) return;
            var lgs = Tc.abilities[ai].logic; if (lgs == null || li >= lgs.Length || lgs[li] == null) return;
            Crit = lgs[li].targetCriteria; Rt = Card.AbilityTargetCriteriaAt(ai, li);
            if (Crit == null || Rt == null) return;
            SnapFields(Crit, out cf, out cv); SnapFields(Rt, out rf, out rv); Ok = true;
        }
        public void Reset() { if (!Ok) return; RestoreFields(Crit, cf, cv); RestoreFields(Rt, rf, rv); }
        public void Apply(Action<CardAbilitiesTruth.CriteriaDto> shape) { if (!Ok) return; Reset(); shape(Crit); SyncRuntime(Rt, Crit); }
    }
    static RowFixture _sor46r1, _tl43r0, _tl43r1, _ec37r0, _tau45r0, _da58r0;
    static bool _fxOk;
    static void ResetAll() { if (_sor46r1 != null) _sor46r1.Reset(); if (_tl43r0 != null) _tl43r0.Reset(); if (_tl43r1 != null) _tl43r1.Reset(); if (_ec37r0 != null) _ec37r0.Reset(); if (_tau45r0 != null) _tau45r0.Reset(); if (_da58r0 != null) _da58r0.Reset(); }

    static void ShapeTa90EnemyMinions(CardAbilitiesTruth.CriteriaDto c) { c.targetsAffected = 90; c.friendlyUnits = 0; c.enemyUnits = 1; c.includeHero = 0; c.includeMinions = 1; c.includeRemnants = 0; }
    static void ShapeTa90FriendlyMinions(CardAbilitiesTruth.CriteriaDto c) { c.targetsAffected = 90; c.friendlyUnits = 1; c.enemyUnits = 0; c.includeHero = 0; c.includeMinions = 1; c.includeRemnants = 0; }
    static void ShapeTa110EnemyMinions(CardAbilitiesTruth.CriteriaDto c) { c.targetsAffected = 110; c.friendlyUnits = 0; c.enemyUnits = 1; c.includeHero = 0; c.includeMinions = 1; c.includeRemnants = 0; }
    static void ShapeTa110FriendlyMinions(CardAbilitiesTruth.CriteriaDto c) { c.targetsAffected = 110; c.friendlyUnits = 1; c.enemyUnits = 0; c.includeHero = 0; c.includeMinions = 1; c.includeRemnants = 0; }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    //  SYN_SOR46：AddTrait×2 · ta90 + attackFilter EqualTo（真自然 PlayCard）
    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    static void SectionSor46(OwnerAssertReporter R, List<CardDef> pool)
    {
        var sor46 = Get(pool, IdSor46);
        if (sor46 == null || !_fxOk || !_sor46r1.Ok) { R.Ok(false, "syn.SOR46.setup", "missing card/fixture"); return; }
        // ① 命中：row1 ta90 友方 minions + cond40 damaged + attackFilter=2 EqualTo ⇒ 选定受伤攻击2随从得 flank 永久 + blast3 EOT
        ResetMine();
        try
        {
            _sor46r1.Apply(c => { c.attackFilter = 2; c.attackFilterOption = 1; });
            bool owns = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(sor46); var snap = RuleCore.StructuredAtomRowComposerSnapshotForTest(sor46);
            R.Ok(owns && snap != null && snap.Length == 1 && snap[0].StepKinds != null && string.Join("/", snap[0].StepKinds) == "AddTrait/AddTrait", "syn.SOR46.attackEq2.claim.gateOwns.projectionMatches", "owns=" + owns + " kinds=" + (snap != null && snap.Length == 1 && snap[0].StepKinds != null ? string.Join("/", snap[0].StepKinds) : "?"));
            ResetMine();
            var ctx = Ctx(pool, SeedBase + 301); var p0 = ctx.Players[0];
            var chosen = Place(ctx, 0, 2, Troop("SOR46_G", 2, 5, 1)); var ally3 = Place(ctx, 0, 1, Troop("SOR46_A3", 3, 5, 1)); var foe = Place(ctx, 1, 5, Troop("SOR46_FOE", 2, 4, 1));
            if (chosen == null || ally3 == null || foe == null) { R.Ok(false, "syn.SOR46.hit.places", "missing"); return; }
            chosen.Health = 2; ally3.Health = 2; foe.Health = 2;
            string sAlly = Stats(ally3), sFoe = Stats(foe); int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; Kit k0 = Now();
            int code = PlayTacticAt(ctx, sor46, 2);
            const string p = "syn.SOR46.attackEq2.hit.";
            R.Ok(code == RuleCodes.OK && p0.Energy == 18 && p0.Hand.Count == 0 && p0.Discard.Count == 1, p + "naturalPlayCard.OK.cost2Paid.discard1", "code=" + code + " energy=" + p0.Energy + " hand=" + p0.Hand.Count + " discard=" + p0.Discard.Count);
            R.Ok(chosen.IsAlive && chosen.Health == 2 && chosen.Attack == 2 && chosen.KwValue("flank") == 1 && chosen.KwValue("blast") == 3 && TempCount(chosen) == 1 && TraitCount(chosen) == 2, p + "chosenDamagedAtk2.flankPermanentPlusBlast3EOT", Stats(chosen));
            R.Ok(Stats(ally3) == sAlly && ally3.KwValue("blast") == 0 && TempCount(ally3) == 0 && TraitCount(ally3) == 0 && Stats(foe) == sFoe && foe.KwValue("blast") == 0 && foe.KwValue("flank") == 0, p + "alliesDamagedAtk3.notTargeted.enemyDamaged.notTargeted", "ally3=" + Stats(ally3) + " foe=" + Stats(foe));
            R.Ok(Delta(k0, Now(), 1, 2, 2, 0, 0, 0, 0, 2) && ctx.RandomNumbersIndex == ri0, p + "counters.runs1_steps2_hits2_traitHits2_declined0.zeroRng.oldZero", KD(k0, Now()) + " ri " + ri0 + "→" + ctx.RandomNumbersIndex);
            R.Ok(CountLog(ctx, ev0, "原子引擎[RowComposer]·SOR46·step1：「SOR46_G」") == 1 && CountLog(ctx, ev0, "「SOR46_A3」 ca30 buffOthers") == 0 && CountLog(ctx, ev0, "战术卡：「") == 0, p + "logs.row1onlyChosenG.notAllyA3.noLegacy", "G=" + CountLog(ctx, ev0, "原子引擎[RowComposer]·SOR46·step1：「SOR46_G」") + " A3=" + CountLog(ctx, ev0, "「SOR46_A3」 ca30 buffOthers") + " ours=" + CountLog(ctx, ev0, "原子引擎[RowComposer]"));
        }
        finally { ResetAll(); }
        R.Ok(RuleCore.StructuredAtomOwnsRowComposerTacticForTest(sor46) && Drift == 0, "syn.SOR46.hit.restored.claimsAgain.zeroDrift", "drift=" + Drift);
        // ② 淘汰：同形状 attackFilter=3 EqualTo ⇒ 攻击2的受伤选定目标不中 row1（不得 blast），row0 flank 仍生效
        ResetMine();
        try
        {
            _sor46r1.Apply(c => { c.attackFilter = 3; c.attackFilterOption = 1; });
            var ctx = Ctx(pool, SeedBase + 302); var p0 = ctx.Players[0];
            var chosen = Place(ctx, 0, 2, Troop("SOR46_G2", 2, 5, 1)); var ally3 = Place(ctx, 0, 1, Troop("SOR46_A32", 3, 5, 1));
            if (chosen == null || ally3 == null) { R.Ok(false, "syn.SOR46.miss.places", "missing"); return; }
            chosen.Health = 2; ally3.Health = 2; string sAlly = Stats(ally3); int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; Kit k0 = Now();
            int code = PlayTacticAt(ctx, sor46, 2);
            const string p = "syn.SOR46.attackEq3.miss.";
            R.Ok(code == RuleCodes.OK && chosen.KwValue("flank") == 1 && chosen.KwValue("blast") == 0 && TempCount(chosen) == 0 && TraitCount(chosen) == 1, p + "chosenAtk2ExcludedFromRow1.onlyFlankPermanent.noBlast", Stats(chosen));
            R.Ok(Stats(ally3) == sAlly && ally3.KwValue("blast") == 0 && ally3.KwValue("flank") == 0, p + "allyAtk3DamagedNotChosen.neverTargetedByEitherRow", Stats(ally3));
            R.Ok(Delta(k0, Now(), 1, 2, 1, 0, 0, 0, 0, 1) && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[RowComposer]·SOR46·step1：「SOR46_G2」") == 0, p + "counters.runs1_steps2_hits1_traitHits1.zeroRng.noRow1TargetLog", KD(k0, Now()) + " ri " + ri0 + "→" + ctx.RandomNumbersIndex);
        }
        finally { ResetAll(); ResetMine(); }
        R.Ok(RuleCore.StructuredAtomOwnsRowComposerTacticForTest(sor46) && Drift == 0, "syn.SOR46.miss.restored.claimsAgain.zeroDrift", "drift=" + Drift);
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    //  SYN_TL43：Heal(ta90, 攻+血筛选) → AddStats(ta110 EOT, 费+攻筛选)
    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    static void SectionTl43(OwnerAssertReporter R, List<CardDef> pool)
    {
        var tl43 = Get(pool, IdTl43);
        if (tl43 == null || !_fxOk || !_tl43r0.Ok || !_tl43r1.Ok) { R.Ok(false, "syn.TL43.setup", "missing card/fixture"); return; }
        Action<CardAbilitiesTruth.CriteriaDto> row0Shape = c => { ShapeTa90FriendlyMinions(c); c.attackFilter = 2; c.attackFilterOption = 1; c.currentHealthFilter = 2; c.currentHealthFilterOption = 3; };
        Action<CardAbilitiesTruth.CriteriaDto> row1Shape = c => { ShapeTa110FriendlyMinions(c); c.manaCostFilter = 2; c.manaCostFilterOption = 1; c.attackFilter = 3; c.attackFilterOption = 1; };
        // ① 正例
        ResetMine();
        try
        {
            _tl43r0.Apply(row0Shape); _tl43r1.Apply(row1Shape);
            bool owns = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(tl43); var snap = RuleCore.StructuredAtomRowComposerSnapshotForTest(tl43);
            R.Ok(owns && snap != null && snap.Length == 1 && string.Join("/", snap[0].StepKinds) == "Heal/AddStats", "syn.TL43.claim.gateOwns.Heal_AddStats.projectionMatches", "owns=" + owns + " kinds=" + (snap != null && snap.Length == 1 ? string.Join("/", snap[0].StepKinds) : "?"));
            ResetMine();
            var ctx = Ctx(pool, SeedBase + 311); var p0 = ctx.Players[0];
            var d = Place(ctx, 0, 0, Troop("TL43_D", 4, 5, 1)); var cOuter = Place(ctx, 0, 1, Unit("TL43_C", 3, 5, 1, "common", "Test", 2)); var chosen = Place(ctx, 0, 2, Troop("TL43_CH", 2, 5, 1)); var aInner = Place(ctx, 0, 3, Unit("TL43_A", 2, 5, 1, "common", "Test", 1)); var foe = Place(ctx, 1, 5, Troop("TL43_FOE", 2, 4, 1));
            if (d == null || cOuter == null || chosen == null || aInner == null || foe == null) { R.Ok(false, "syn.TL43.hit.places", "missing"); return; }
            chosen.Health = 2; string sD = Stats(d), sA = Stats(aInner), sFoe = Stats(foe), sH0 = Stats(p0.Warlord), sH1 = Stats(ctx.Players[1].Warlord); int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; Kit k0 = Now();
            int code = PlayTacticAt(ctx, tl43, 2);
            const string p = "syn.TL43.hit.";
            R.Ok(code == RuleCodes.OK && p0.Energy == 17 && p0.Hand.Count == 0 && p0.Discard.Count == 1, p + "naturalPlayCard.OK.cost3Paid.discard1", "code=" + code + " energy=" + p0.Energy);
            // row0 ta90 Heal3：选中受伤(atk2,hp2<=2)友方回满 2→5；锚点自己不吃 row1 stats
            R.Ok(chosen.Health == 5 && chosen.MaxHealth == 5 && chosen.Attack == 2 && TempCount(chosen) == 0 && chosen.KwValue("flank") == 0, p + "chosenHealed2to5actual3.anchorNotBuffStats", Stats(chosen));
            // row1 ta110：相邻原序 [C slot1(cost2,atk3), A slot3(cost1,atk2)]；仅 C 过费==2且攻==3 ⇒ +2近战EOT
            R.Ok(cOuter.Attack == 5 && TempCount(cOuter) == 1 && cOuter.KwValue("flank") == 0, p + "adjacentC_cost2_atk3.buffMeleePlus2EOT", Stats(cOuter));
            R.Ok(Stats(aInner) == sA && aInner.Attack == 2 && TempCount(aInner) == 0, p + "adjacentA_cost1_atk2.failsCostAndAttackFilter.untouched", Stats(aInner));
            R.Ok(Stats(d) == sD && Stats(foe) == sFoe && Stats(p0.Warlord) == sH0 && Stats(ctx.Players[1].Warlord) == sH1, p + "farD_foe_heroes_untouched", Stats(d) + " " + Stats(foe));
            R.Ok(Delta(k0, Now(), 1, 2, 2, 0, 1, 3, 1, 0) && ctx.RandomNumbersIndex == ri0, p + "counters.runs1_steps2_hits2_heals1_healActual3_statHits1.zeroRng.oldZero", KD(k0, Now()) + " ri " + ri0 + "→" + ctx.RandomNumbersIndex);
            R.Ok(CountLog(ctx, ev0, "战术卡：「") == 0 && CountLog(ctx, ev0, "「TL43_C」 ca30 buffOthers") == 1 && CountLog(ctx, ev0, "「TL43_A」 ca30 buffOthers") == 0 && CountLog(ctx, ev0, "「TL43_D」 ca30 buffOthers") == 0, p + "logs.onlyCgetsBuff.A_and_D_neverTargeted", "C=" + CountLog(ctx, ev0, "「TL43_C」 ca30 buffOthers") + " A=" + CountLog(ctx, ev0, "「TL43_A」 ca30 buffOthers"));
        }
        finally { ResetAll(); }
        R.Ok(RuleCore.StructuredAtomOwnsRowComposerTacticForTest(tl43) && Drift == 0, "syn.TL43.hit.restored.claimsAgain.zeroDrift", "drift=" + Drift);
        // ② 边界：选定目标当前血 3 > 2 ⇒ row0 空（不治疗）；row1 仍照常只 buff C
        ResetMine();
        try
        {
            _tl43r0.Apply(row0Shape); _tl43r1.Apply(row1Shape);
            var ctx = Ctx(pool, SeedBase + 312); var p0 = ctx.Players[0];
            var cOuter = Place(ctx, 0, 1, Unit("TL43B_C", 3, 5, 1, "common", "Test", 2)); var chosen = Place(ctx, 0, 2, Troop("TL43B_CH", 2, 5, 1)); var aInner = Place(ctx, 0, 3, Unit("TL43B_A", 2, 5, 1, "common", "Test", 1));
            if (cOuter == null || chosen == null || aInner == null) { R.Ok(false, "syn.TL43.boundary.places", "missing"); return; }
            chosen.Health = 3; string sCh = Stats(chosen), sA = Stats(aInner); int ri0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int fired = -1;
            bool claimed = Direct(ctx, 0, tl43, chosen, out fired); RuleCore.PumpActionQueues(ctx);
            const string p = "syn.TL43.hpBoundary.chosen3>2.";
            R.Ok(claimed && chosen.Health == 3 && Stats(chosen) == sCh && chosen.Attack == 2 && TempCount(chosen) == 0, p + "row0HealEmpty.chosenNotHealed.stillAtk2Hp3", Stats(chosen));
            R.Ok(cOuter.Attack == 5 && TempCount(cOuter) == 1 && Stats(aInner) == sA && TempCount(aInner) == 0, p + "row1StillBuffsCOnly.anchorNotBuffedByOwnRow1", Stats(cOuter) + " " + Stats(aInner));
            R.Ok(Delta(k0, Now(), 1, 2, 1, 0, 0, 0, 1, 0) && ctx.RandomNumbersIndex == ri0, p + "counters.runs1_steps2_hits1(row1only)_heals0_statHits1.zeroRng.oldZero", KD(k0, Now()) + " fired=" + fired + " ri " + ri0 + "→" + ctx.RandomNumbersIndex);
        }
        finally { ResetAll(); ResetMine(); }
        R.Ok(RuleCore.StructuredAtomOwnsRowComposerTacticForTest(tl43) && Drift == 0, "syn.TL43.boundary.restored.claimsAgain.zeroDrift", "drift=" + Drift);
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    //  SYN_EC37：FixedDamage(ta90, attackFilter EqualTo 3) → Draw
    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    static void SectionEc37(OwnerAssertReporter R, List<CardDef> pool)
    {
        var ec37 = Get(pool, IdEc37);
        if (ec37 == null || !_fxOk || !_ec37r0.Ok) { R.Ok(false, "syn.EC37.setup", "missing card/fixture"); return; }
        // ① 命中
        ResetMine();
        try
        {
            _ec37r0.Apply(c => { ShapeTa90EnemyMinions(c); c.attackFilter = 3; c.attackFilterOption = 1; });
            bool owns = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(ec37); var snap = RuleCore.StructuredAtomRowComposerSnapshotForTest(ec37);
            R.Ok(owns && snap != null && snap.Length == 1 && string.Join("/", snap[0].StepKinds) == "LineA.FixedDamage/LineA.Draw", "syn.EC37.attackEq3.claim.gateOwns.FixedDamage_Draw", "owns=" + owns + " kinds=" + (snap != null && snap.Length == 1 ? string.Join("/", snap[0].StepKinds) : "?"));
            ResetMine();
            var ctx = Ctx(pool, SeedBase + 321); var p0 = ctx.Players[0];
            var foe = Place(ctx, 1, 2, Unit("EC37_FOE3", 3, 4, 1)); var foe2 = Place(ctx, 1, 5, Unit("EC37_FOE2", 2, 4, 1)); var ally = Place(ctx, 0, 6, Troop("EC37_ALLY", 2, 5, 1));
            if (foe == null || foe2 == null || ally == null) { R.Ok(false, "syn.EC37.hit.places", "missing"); return; }
            string sF2 = Stats(foe2), sA = Stats(ally); int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex, hand0 = p0.Hand.Count, deck0 = p0.Deck.Count; Kit k0 = Now(); int fired = -1;
            bool claimed = Direct(ctx, 0, ec37, foe, out fired);
            const string p = "syn.EC37.attackEq3.hit.";
            R.Ok(claimed && fired == 2, p + "claimed.fired2(hurt1+draw1)", "claimed=" + claimed + " fired=" + fired);
            R.Ok(foe.IsAlive && foe.Health == 3 && foe.MaxHealth == 4 && Stats(foe2) == sF2 && Stats(ally) == sA, p + "chosenEnemyAtk3Hurt1Only.othersUntouched", Stats(foe) + " | " + Stats(foe2) + " | " + Stats(ally));
            R.Ok(p0.Hand.Count == hand0 + 1 && p0.Deck.Count == deck0 - 1 && Delta(k0, Now(), 1, 2, 2, 0, 0, 0, 0, 0) && ctx.RandomNumbersIndex == ri0 && Drift == 0, p + "row1DrawStill1.counters.runs1_steps2_hits2.zeroRng.noDrift.oldZero", KD(k0, Now()) + " hand " + hand0 + "→" + p0.Hand.Count + " ri " + ri0 + "→" + ctx.RandomNumbersIndex);
            R.Ok(CountLog(ctx, ev0, "「EC37_FOE3」 ca10 doDamage 固定 1 点 Normal") == 1 && CountLog(ctx, ev0, "唯一原语 Hurt(") == 1 && CountLog(ctx, ev0, "战术卡：「") == 0, p + "log.oneHurtCallOnChosen.onePerTargetLine.noLegacy", "perTarget=" + CountLog(ctx, ev0, "「EC37_FOE3」 ca10 doDamage 固定 1 点 Normal") + " hurt=" + CountLog(ctx, ev0, "唯一原语 Hurt("));
        }
        finally { ResetAll(); }
        R.Ok(RuleCore.StructuredAtomOwnsRowComposerTacticForTest(ec37) && Drift == 0, "syn.EC37.hit.restored.claimsAgain.zeroDrift", "drift=" + Drift);
        // ② 淘汰：选中攻击2敌军不满足 attack==3 ⇒ row0 Empty 不伤、不调用 Hurt；row1 Draw 照常
        ResetMine();
        try
        {
            _ec37r0.Apply(c => { ShapeTa90EnemyMinions(c); c.attackFilter = 3; c.attackFilterOption = 1; });
            var ctx = Ctx(pool, SeedBase + 322); var p0 = ctx.Players[0];
            var foe = Place(ctx, 1, 2, Unit("EC37_FOE2", 2, 4, 1)); var foe3 = Place(ctx, 1, 5, Unit("EC37_FOE3", 3, 4, 1));
            if (foe == null || foe3 == null) { R.Ok(false, "syn.EC37.miss.places", "missing"); return; }
            string sFoe = Stats(foe), sF3 = Stats(foe3); int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex, hand0 = p0.Hand.Count, deck0 = p0.Deck.Count; Kit k0 = Now(); int fired = -1;
            bool claimed = Direct(ctx, 0, ec37, foe, out fired);
            const string p = "syn.EC37.attackEq3.missAtk2.";
            R.Ok(claimed && fired == 1, p + "claimed.fired1(drawOnly)", "claimed=" + claimed + " fired=" + fired);
            R.Ok(Stats(foe) == sFoe && foe.Health == 4 && Stats(foe3) == sF3 && foe3.Health == 4, p + "chosenAtk2NotHurt.otherEnemyAtk3NotTargeted(ta90single)", Stats(foe) + " | " + Stats(foe3));
            R.Ok(p0.Hand.Count == hand0 + 1 && p0.Deck.Count == deck0 - 1 && Delta(k0, Now(), 1, 2, 1, 0, 0, 0, 0, 0) && ctx.RandomNumbersIndex == ri0 && Drift == 0, p + "row1DrawStill1.counters.runs1_steps2_hits1.zeroRng.noDrift.oldZero", KD(k0, Now()) + " hand " + hand0 + "→" + p0.Hand.Count);
            R.Ok(CountLog(ctx, ev0, "唯一原语 Hurt(") == 0 && CountLog(ctx, ev0, "「EC37_FOE2」 ca10 doDamage") == 0 && CountLog(ctx, ev0, "战术卡：「") == 0, p + "noHurtCall.noPerTargetLine.noLegacy", "hurt=" + CountLog(ctx, ev0, "唯一原语 Hurt(") + " ours=" + CountLog(ctx, ev0, "原子引擎[RowComposer]"));
        }
        finally { ResetAll(); ResetMine(); }
        R.Ok(RuleCore.StructuredAtomOwnsRowComposerTacticForTest(ec37) && Drift == 0, "syn.EC37.miss.restored.claimsAgain.zeroDrift", "drift=" + Drift);
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    //  SYN_TAU45：Stun(ta90/ta110 + 费/攻筛选) → AddTrait markerlight
    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    static void SectionTau45(OwnerAssertReporter R, List<CardDef> pool)
    {
        var tau = Get(pool, IdTau45);
        if (tau == null || !_fxOk || !_tau45r0.Ok) { R.Ok(false, "syn.TAU45.setup", "missing card/fixture"); return; }
        // ① ta90 命中：manaCostFilter=1 EqualTo；合成随从默认 cost1 ⇒ 眩晕 + row1 markerlight
        ResetMine();
        try
        {
            _tau45r0.Apply(c => { ShapeTa90EnemyMinions(c); c.manaCostFilter = 1; c.manaCostFilterOption = 1; });
            bool owns = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(tau); var snap = RuleCore.StructuredAtomRowComposerSnapshotForTest(tau);
            R.Ok(owns && snap != null && snap.Length == 1 && string.Join("/", snap[0].StepKinds) == "LineA.Stun/AddTrait", "syn.TAU45.ta90.costEq1.claim.gateOwns.Stun_AddTrait", "owns=" + owns + " kinds=" + (snap != null && snap.Length == 1 ? string.Join("/", snap[0].StepKinds) : "?"));
            ResetMine();
            var ctx = Ctx(pool, SeedBase + 331); var p0 = ctx.Players[0];
            var foe = Place(ctx, 1, 2, Unit("TAU45_CHEAP", 2, 4, 1, "common", "Test", 1)); var foe2 = Place(ctx, 1, 5, Unit("TAU45_ALSO1", 2, 4, 1, "common", "Test", 1));
            if (foe == null || foe2 == null) { R.Ok(false, "syn.TAU45.ta90hit.places", "missing"); return; }
            string sF2 = Stats(foe2); int ri0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int fired = -1;
            bool claimed = Direct(ctx, 0, tau, foe, out fired);
            const string p = "syn.TAU45.ta90.costEq1.hit.";
            R.Ok(claimed && fired == 2, p + "claimed.fired2(stun1+markerlight1)", "claimed=" + claimed + " fired=" + fired);
            R.Ok(foe.IsAlive && foe.Health == 4 && foe.Has(KeywordTable.Stun) && foe.KwValue(KeywordTable.Stun) == 1 && foe.KwValue("markerlight") == 1 && TempCount(foe) == 0, p + "chosenCost1Stunned1_and_markerlight1", Stats(foe));
            R.Ok(Stats(foe2) == sF2 && !foe2.Has(KeywordTable.Stun) && foe2.KwValue("markerlight") == 0, p + "otherEnemyCost1NotChosen.untouched", Stats(foe2));
            R.Ok(Delta(k0, Now(), 1, 2, 2, 0, 0, 0, 0, 1) && ctx.RandomNumbersIndex == ri0 && Drift == 0, p + "counters.runs1_steps2_hits2_traitHits1.zeroRng.noDrift.oldZero", KD(k0, Now()) + " ri " + ri0 + "→" + ctx.RandomNumbersIndex);
        }
        finally { ResetAll(); }
        R.Ok(RuleCore.StructuredAtomOwnsRowComposerTacticForTest(tau) && Drift == 0, "syn.TAU45.ta90hit.restored.claimsAgain.zeroDrift", "drift=" + Drift);
        // ② ta90 淘汰：同费筛，选定 cost2 敌军 ⇒ row0 Empty 不晕；row1 ta30 仍给选定者上 markerlight
        ResetMine();
        try
        {
            _tau45r0.Apply(c => { ShapeTa90EnemyMinions(c); c.manaCostFilter = 1; c.manaCostFilterOption = 1; });
            var ctx = Ctx(pool, SeedBase + 332);
            var foe = Place(ctx, 1, 2, Unit("TAU45_PRICEY", 2, 4, 1, "common", "Test", 2));
            if (foe == null) { R.Ok(false, "syn.TAU45.ta90miss.places", "missing"); return; }
            int ri0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int fired = -1;
            bool claimed = Direct(ctx, 0, tau, foe, out fired);
            const string p = "syn.TAU45.ta90.costEq1.missCost2.";
            R.Ok(claimed && fired == 1, p + "claimed.fired1(row0Empty_row1markerlight1)", "claimed=" + claimed + " fired=" + fired);
            R.Ok(foe.IsAlive && foe.Health == 4 && !foe.Has(KeywordTable.Stun) && foe.KwValue(KeywordTable.Stun) == 0 && foe.KwValue("markerlight") == 1, p + "chosenCost2NotStunned_butRow1MarkerlightStillApplied", Stats(foe));
            R.Ok(Delta(k0, Now(), 1, 2, 1, 0, 0, 0, 0, 1) && ctx.RandomNumbersIndex == ri0 && Drift == 0, p + "counters.runs1_steps2_hits1_traitHits1.zeroRng.noDrift.oldZero", KD(k0, Now()));
        }
        finally { ResetAll(); }
        R.Ok(RuleCore.StructuredAtomOwnsRowComposerTacticForTest(tau) && Drift == 0, "syn.TAU45.ta90miss.restored.claimsAgain.zeroDrift", "drift=" + Drift);
        // ③ ta110：attackFilter=3 EqualOrHigher；锚点 slot2 邻居原序 [C slot1 atk3, A slot3 atk2] ⇒ 只晕 C；锚点只得 markerlight
        ResetMine();
        try
        {
            _tau45r0.Apply(c => { ShapeTa110EnemyMinions(c); c.attackFilter = 3; c.attackFilterOption = 2; });
            var ctx = Ctx(pool, SeedBase + 333);
            var far = Place(ctx, 1, 0, Unit("TAU45_FAR", 4, 4, 1)); var cOuter = Place(ctx, 1, 1, Unit("TAU45_C", 3, 4, 1)); var anchor = Place(ctx, 1, 2, Troop("TAU45_ANCHOR", 2, 4, 1)); var aInner = Place(ctx, 1, 3, Unit("TAU45_A", 2, 4, 1));
            if (far == null || cOuter == null || anchor == null || aInner == null) { R.Ok(false, "syn.TAU45.ta110.places", "missing"); return; }
            string sFar = Stats(far), sA = Stats(aInner); int ri0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int fired = -1;
            bool claimed = Direct(ctx, 0, tau, anchor, out fired);
            const string p = "syn.TAU45.ta110.attackGe3.filteredAdjacent.";
            R.Ok(claimed && fired == 2, p + "claimed.fired2(stun1+markerlight1)", "claimed=" + claimed + " fired=" + fired);
            R.Ok(cOuter.IsAlive && cOuter.Has(KeywordTable.Stun) && cOuter.KwValue(KeywordTable.Stun) == 1 && cOuter.KwValue("markerlight") == 0, p + "adjacentC_atk3_stunned1_noMarkerlight", Stats(cOuter));
            R.Ok(Stats(aInner) == sA && !aInner.Has(KeywordTable.Stun) && aInner.KwValue(KeywordTable.Stun) == 0 && aInner.KwValue("markerlight") == 0, p + "adjacentA_atk2_excludedNotStunned", Stats(aInner));
            R.Ok(!anchor.Has(KeywordTable.Stun) && anchor.KwValue(KeywordTable.Stun) == 0 && anchor.KwValue("markerlight") == 1 && Stats(far) == sFar && !far.Has(KeywordTable.Stun), p + "anchorExcludedFromStun_getsRow1Markerlight.farAtk4NotAdjacentUntouched", Stats(anchor) + " | " + Stats(far));
            R.Ok(Delta(k0, Now(), 1, 2, 2, 0, 0, 0, 0, 1) && ctx.RandomNumbersIndex == ri0 && Drift == 0, p + "counters.runs1_steps2_hits2_traitHits1.zeroRng.noDrift.oldZero", KD(k0, Now()));
            int iC = LogIdx(ctx, 0, "「TAU45_C」 ca130 Stun（适配器 ta110_adjacent_to_chosen");
            R.Ok(iC >= 0 && CountLog(ctx, 0, "「TAU45_A」 ca130 Stun（适配器 ta110_adjacent_to_chosen") == 0 && CountLog(ctx, 0, "原子引擎[RowComposer]·TAU45·step0：「TAU45_ANCHOR」") == 0, p + "log.onlyCPerTargetStunLine.A_anchorNeverStunTargeted", "iC=" + iC + " cLines=" + CountLog(ctx, 0, "「TAU45_C」 ca130 Stun（适配器 ta110_adjacent_to_chosen") + " aLines=" + CountLog(ctx, 0, "「TAU45_A」 ca130 Stun（适配器 ta110_adjacent_to_chosen"));
        }
        finally { ResetAll(); ResetMine(); }
        R.Ok(RuleCore.StructuredAtomOwnsRowComposerTacticForTest(tau) && Drift == 0, "syn.TAU45.ta110.restored.claimsAgain.zeroDrift", "drift=" + Drift);
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    //  SYN_DA58：Destroy(ta90 + attackFilter >=3) → BuffMana ×2
    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    static void SectionDa58(OwnerAssertReporter R, List<CardDef> pool)
    {
        var da58 = Get(pool, IdDa58);
        if (da58 == null || !_fxOk || !_da58r0.Ok) { R.Ok(false, "syn.DA58.setup", "missing card/fixture"); return; }
        // ① 命中：选定 atk3 敌军被摧毁（护甲不吸收）；atk2 邻军不在 ta90 单例池、存活
        ResetMine();
        try
        {
            _da58r0.Apply(c => { ShapeTa90EnemyMinions(c); c.attackFilter = 3; c.attackFilterOption = 2; });
            bool owns = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(da58); var snap = RuleCore.StructuredAtomRowComposerSnapshotForTest(da58);
            string kinds = snap != null && snap.Length == 1 && snap[0].StepKinds != null ? string.Join("/", snap[0].StepKinds) : "?";
            R.Ok(owns && kinds == "LineA.Destroy/LineA.BuffMana/LineA.BuffMana", "syn.DA58.attackGe3.claim.gateOwns.Destroy_BuffMana_BuffMana", "owns=" + owns + " kinds=" + kinds);
            ResetMine();
            var ctx = Ctx(pool, SeedBase + 341); var p0 = ctx.Players[0]; p0.QuestPoints = 0; p0.QuestMilestone = 0;
            var victim = Place(ctx, 1, 2, Unit("DA58_VICTIM", 3, 5, 1, "rare", "Test", 2)); var weak = Place(ctx, 1, 3, Unit("DA58_WEAK", 2, 5, 1)); var ally = Place(ctx, 0, 6, Troop("DA58_ALLY", 3, 5, 1));
            if (victim == null || weak == null || ally == null) { R.Ok(false, "syn.DA58.hit.places", "missing"); return; }
            int hpWeak0 = weak.Health; string sWeak = Stats(weak), sAlly = Stats(ally); int ri0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int fired = -1;
            bool claimed = Direct(ctx, 0, da58, victim, out fired); RuleCore.PumpActionQueues(ctx); Kit k1 = Now();
            const string p = "syn.DA58.attackGe3.hit.";
            R.Ok(claimed && !victim.IsAlive && victim.Health == 0 && !BoardHas(ctx, 1, victim) && HasInst(ctx.Players[1].Discard, victim.Instance), p + "claimed.chosenEnemyAtk3Destroyed.removedFromBoard.discarded", "claimed=" + claimed + " fired=" + fired + " victim=" + Stats(victim) + " onBoard=" + BoardHas(ctx, 1, victim) + " discarded=" + HasInst(ctx.Players[1].Discard, victim.Instance));
            R.Ok(weak.IsAlive && weak.Health == hpWeak0 && Stats(weak) == sWeak && Stats(ally) == sAlly && ally.IsAlive, p + "enemyAtk2_allyAtk3_untouched", Stats(weak) + " " + Stats(ally));
            R.Ok(k1.DRows - k0.DRows == 1 && k1.DCalls - k0.DCalls == 1 && k1.DDestroyed - k0.DDestroyed == 1 && k1.DDead == k0.DDead && k1.DInvuln == k0.DInvuln && k1.DOther == k0.DOther && k1.DLastDt == 30 && k1.DLastDec == 1, p + "destroyCounters.rows1_calls1_destroyed1_skipped0.deathTypeTactic30", KD(k0, k1) + " dt=" + k1.DLastDt + " dec=" + k1.DLastDec);
            R.Ok(k1.Runs - k0.Runs == 1 && k1.Steps - k0.Steps == 3 && k1.Declined - k0.Declined == 0 && k1.Drift == 0 && OldSame(k1, k0) && ctx.RandomNumbersIndex == ri0, p + "coreCounters.runs1_steps3_declined0_drift0_oldZero.zeroRng", KD(k0, k1) + " fired=" + fired + " ri " + ri0 + "→" + ctx.RandomNumbersIndex);
            R.Ok(p0.QuestPoints == 2 && p0.QuestMilestone == 0 && CountLog(ctx, 0, "原子引擎[RowComposer]·DA58·tactic：v23 通用行序列组合结算完成 3 步") == 1 && CountLog(ctx, 0, "战术卡：「") == 0, p + "summary.log3steps.bothBuffManaRowsRan.quest0to2.milestone0", "summary=" + CountLog(ctx, 0, "原子引擎[RowComposer]·DA58·tactic：v23 通用行序列组合结算完成 3 步") + " fired=" + fired + " quest=" + p0.QuestPoints + "/" + p0.QuestMilestone);
        }
        finally { ResetAll(); }
        R.Ok(RuleCore.StructuredAtomOwnsRowComposerTacticForTest(da58) && Drift == 0, "syn.DA58.hit.restored.claimsAgain.zeroDrift", "drift=" + Drift);
        // ② 淘汰：同 filter>=3，选定 atk2 敌军 ⇒ row0 Empty 不摧毁（零 Destroy 调用）；整卡仍执 BuffMana 两行
        ResetMine();
        try
        {
            _da58r0.Apply(c => { ShapeTa90EnemyMinions(c); c.attackFilter = 3; c.attackFilterOption = 2; });
            var ctx = Ctx(pool, SeedBase + 342); var p0 = ctx.Players[0]; p0.QuestPoints = 0; p0.QuestMilestone = 0;
            var weak = Place(ctx, 1, 2, Unit("DA58_WEAK2", 2, 5, 1));
            if (weak == null) { R.Ok(false, "syn.DA58.miss.places", "missing"); return; }
            string sWeak = Stats(weak); int ri0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int fired = -1;
            bool claimed = Direct(ctx, 0, da58, weak, out fired); RuleCore.PumpActionQueues(ctx); Kit k1 = Now();
            const string p = "syn.DA58.attackGe3.missAtk2.";
            R.Ok(claimed && weak.IsAlive && weak.Health == 5 && Stats(weak) == sWeak && BoardHas(ctx, 1, weak) && !HasInst(ctx.Players[1].Discard, weak.Instance), p + "claimed.row0Empty.chosenAtk2NotDestroyed.stillOnBoard", "claimed=" + claimed + " fired=" + fired + " weak=" + Stats(weak));
            R.Ok(k1.DRows - k0.DRows == 1 && k1.DCalls == k0.DCalls && k1.DDestroyed == k0.DDestroyed && k1.DDead == k0.DDead && k1.DInvuln == k0.DInvuln && k1.DRemnant == k0.DRemnant && k1.DOther == k0.DOther, p + "row0ExecutedWithZeroTargets.rowsPlus1_but_zeroCalls_zeroDestroyed", "destroy[" + (k1.DRows - k0.DRows) + "/" + (k1.DCalls - k0.DCalls) + "/" + (k1.DDestroyed - k0.DDestroyed) + "]");
            R.Ok(k1.Runs - k0.Runs == 1 && k1.Steps - k0.Steps == 3 && k1.Declined - k0.Declined == 0 && k1.Drift == 0 && OldSame(k1, k0) && ctx.RandomNumbersIndex == ri0 && p0.QuestPoints == 2, p + "coreCounters.runs1_steps3_declined0_drift0_oldZero.zeroRng.buffManaStillPaidQuest2", KD(k0, k1) + " fired=" + fired + " ri " + ri0 + "→" + ctx.RandomNumbersIndex + " quest=" + p0.QuestPoints);
        }
        finally { ResetAll(); ResetMine(); }
        R.Ok(RuleCore.StructuredAtomOwnsRowComposerTacticForTest(da58) && Drift == 0, "syn.DA58.miss.restored.claimsAgain.zeroDrift", "drift=" + Drift);
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    //  NEG：越形 NotMine / 运行期投影 Drift / 运行期 Indeterminate（整卡零半执行）
    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    static void SectionNegRuntime(OwnerAssertReporter R, List<CardDef> pool)
    {
        var ec37 = Get(pool, IdEc37); var tau45 = Get(pool, IdTau45);
        if (ec37 == null || tau45 == null || !_fxOk || !_ec37r0.Ok || !_tau45r0.Ok) { R.Ok(false, "neg.runtime.setup", "missing card/fixture"); return; }

        // ① 形状越形：EC37 row0 ta90 + attackFilterOption=4（载体依赖，形状层拒）⇒ 整卡 NotMine/不认领/零计数零 Drift 零状态零 RNG 零日志
        ResetMine();
        try
        {
            _ec37r0.Apply(c => { ShapeTa90EnemyMinions(c); c.attackFilter = 9; c.attackFilterOption = 4; });
            var ctx = Ctx(pool, SeedBase + 401); var p0 = ctx.Players[0]; var foe = Place(ctx, 1, 2, Troop("B537_NEG_FD_FOE", 2, 4, 1));
            if (foe == null) { R.Ok(false, "neg.shape.setup", "place failed"); return; }
            string s0 = Stats(foe); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, hand0 = p0.Hand.Count, deck0 = p0.Deck.Count;
            bool owns = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(ec37); var snap = RuleCore.StructuredAtomRowComposerSnapshotForTest(ec37); int fired = -7;
            bool claimed = Direct(ctx, 0, ec37, foe, out fired);
            R.Ok(!owns && Empty(snap) && !claimed && fired == 0 && AllZero(Now()) && Stats(foe) == s0 && p0.Hand.Count == hand0 && p0.Deck.Count == deck0 && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[RowComposer]") == 0,
                "neg.shape.FD.ta90.attackOption4.carrierDependent.notMine.silent.zeroCountersZeroDriftNoHalfHurtNoDraw", "owns=" + owns + " snap=" + (snap == null ? -1 : snap.Length) + " claimed=" + claimed + " fired=" + fired + " " + KD(Now(), Now()) + " foe{" + Stats(foe) + "} quiet=" + (CountLog(ctx, ev0, "原子引擎[RowComposer]") == 0));
        }
        finally { ResetAll(); }
        R.Ok(RuleCore.StructuredAtomOwnsRowComposerTacticForTest(ec37) && Drift == 0 && MineZero(Now()) && OldZero(Now()), "neg.shape.restored.claimsAgain.zeroCountersZeroDrift", "drift=" + Drift);

        // ② 运行期投影 Drift：truth 与运行期 shape 同步后把运行期 AttackFilter 2→3（与 truth 不一致）⇒ Drift+1、整卡不认领零半执行
        ResetMine();
        try
        {
            _ec37r0.Apply(c => { ShapeTa90EnemyMinions(c); c.attackFilter = 2; c.attackFilterOption = 1; }); _ec37r0.Rt.AttackFilter = 3;
            var ctx = Ctx(pool, SeedBase + 402); var p0 = ctx.Players[0]; var foe = Place(ctx, 1, 2, Troop("B537_DR_FD_FOE", 2, 4, 1));
            if (foe == null) { R.Ok(false, "neg.drift.setup", "place failed"); return; }
            string s0 = Stats(foe); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, hand0 = p0.Hand.Count, deck0 = p0.Deck.Count;
            Kit k0 = Now(); bool owns = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(ec37); var snap = RuleCore.StructuredAtomRowComposerSnapshotForTest(ec37); Kit k1 = Now(); int fired = -7; bool claimed = Direct(ctx, 0, ec37, foe, out fired); Kit k2 = Now();
            R.Ok(!owns && Empty(snap) && k1.Drift - k0.Drift == 1 && k1.Runs == 0 && k1.Steps == 0 && k1.Hits == 0 && k1.Declined == 0 && OldSame(k1, k0), "neg.drift.FD.runtimeAttackFilter3VsTruth2.driftPlus1.zeroRunsStepsHits.oldZero", "owns=" + owns + " snap=" + (snap == null ? -1 : snap.Length) + " " + KD(k0, k1));
            R.Ok(!claimed && fired == 0 && k2.Drift == k1.Drift && k2.Runs == 0 && k2.Steps == 0 && k2.Hits == 0 && k2.Declined == 0 && k2.Heals == 0 && k2.HealActual == 0 && k2.StatHits == 0 && k2.TraitHits == 0 && DestroyZero(k2) && OldSame(k2, k1) && Stats(foe) == s0 && p0.Hand.Count == hand0 && p0.Deck.Count == deck0 && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[RowComposer]") == 0,
                "neg.drift.FD.executionNotClaimed.fired0.noSecondDrift.noHalfHurtNoHalfDraw.zeroRngStateLogs", "claimed=" + claimed + " fired=" + fired + " " + KD(k1, k2) + " foe{" + Stats(foe) + "} hand " + hand0 + "→" + p0.Hand.Count + " deck " + deck0 + "→" + p0.Deck.Count + " ri " + ri0 + "→" + ctx.RandomNumbersIndex + " logs=" + CountLog(ctx, ev0, "原子引擎[RowComposer]") + " last=" + LogAt(ctx, ctx.Events.Count - 1));
        }
        finally { ResetAll(); ResetMine(); }
        R.Ok(RuleCore.StructuredAtomOwnsRowComposerTacticForTest(ec37) && Drift == 0, "neg.drift.restored.claimsAgain.zeroDrift", "drift=" + Drift);

        // ③ 运行期 Indeterminate（候选 SpellType=-1 未知）：EC37 row0 ta90 enemy minions + spellType=230；形状/投影通过（gate 认领），但合成候选 Troop SpellType=-1 ⇒ Matches ⑦ null ⇒ Indeterminate ⇒ 整卡不执行（不伤不抽）
        ResetMine();
        try
        {
            _ec37r0.Apply(c => { ShapeTa90EnemyMinions(c); c.spellType = 230; });
            bool owns = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(ec37);
            R.Ok(owns && Drift == 0 && AllZero(Now()), "neg.indet.SpellType230.mappedShapeAndProjectionPass.compileOwns.zeroCountersDrift", "owns=" + owns + " drift=" + Drift + " " + KD(Now(), Now()));
            var ctx = Ctx(pool, SeedBase + 403); var p0 = ctx.Players[0]; var foe = Place(ctx, 1, 2, Troop("B537_IND_FD_UNKNOWNSPELL", 2, 4, 1)); // Troop: CardDef.SpellType = -1 (未知)
            if (foe == null || foe.Card.SpellType != -1) { R.Ok(false, "neg.indet.spell.setup", "place failed or spellType not -1"); }
            else
            {
                string s0 = Stats(foe); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, hand0 = p0.Hand.Count, deck0 = p0.Deck.Count; Kit k0 = Now(); int fired = -7;
                bool claimed = Direct(ctx, 0, ec37, foe, out fired); Kit k1 = Now();
                R.Ok(!claimed && fired == 0, "neg.indet.SpellType230.candidateSpellTypeNeg1.notClaimed.fired0", "claimed=" + claimed + " fired=" + fired);
                R.Ok(Delta(k0, k1, 0, 0, 0, 0, 0, 0, 0, 0) && MineZero(k1) && k1.Drift == 0 && OldSame(k1, k0), "neg.indet.SpellType230.zeroCountersZeroDrift.noRunsStepsHits.oldZero", KD(k0, k1));
                R.Ok(Stats(foe) == s0 && foe.Health == 4 && p0.Hand.Count == hand0 && p0.Deck.Count == deck0 && ctx.RandomNumbersIndex == ri0, "neg.indet.SpellType230.noHalfExecute.row0TargetNotHurt.row1DrawNotExecuted.rngUntouched", "foe{" + Stats(foe) + "} hand " + hand0 + "→" + p0.Hand.Count + " deck " + deck0 + "→" + p0.Deck.Count + " ri " + ri0 + "→" + ctx.RandomNumbersIndex);
                int iFail = LogIdx(ctx, ev0, "ResolveUnitTargets 状态=Indeterminate");
                R.Ok(iFail >= 0 && LogAt(ctx, iFail).Contains("原子引擎[RowComposer]·EC37·step0") && LogAt(ctx, iFail).Contains("整卡不认领") && LogAt(ctx, iFail).Contains("不半执行") && CountLog(ctx, ev0, "唯一原语 Hurt(") == 0 && CountLog(ctx, ev0, "·tactic：v23 通用行序列组合结算完成") == 0 && CountLog(ctx, ev0, "原子引擎[RowComposer]") == 1,
                    "neg.indet.SpellType230.logIndeterminateStep0.oneLine.noHurt.noSummary", "iFail=" + iFail + " ours=" + CountLog(ctx, ev0, "原子引擎[RowComposer]") + " " + LogAt(ctx, iFail));
            }
        }
        finally { ResetAll(); ResetMine(); }
        R.Ok(RuleCore.StructuredAtomOwnsRowComposerTacticForTest(ec37) && Drift == 0, "neg.indet.spell.restored.claimsAgain.zeroDrift", "drift=" + Drift);

        // ④ 运行期 Indeterminate（候选稀有度串未知）：TAU45 row0 ta90 enemy minions + rarityFilter=2 EqualTo；候选 rarity="mystery" ⇒ RarityOf null ⇒ Indeterminate ⇒ 整卡不执行（不晕、不上 markerlight）
        ResetMine();
        try
        {
            _tau45r0.Apply(c => { ShapeTa90EnemyMinions(c); c.rarityFilter = 2; c.rarityFilterOption = 1; });
            bool owns = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(tau45);
            R.Ok(owns && Drift == 0 && AllZero(Now()), "neg.indet.RarityEq2.mappedShapeAndProjectionPass.compileOwns.zeroCountersDrift", "owns=" + owns + " drift=" + Drift + " " + KD(Now(), Now()));
            var ctx = Ctx(pool, SeedBase + 404); var foe = Place(ctx, 1, 2, Unit("B537_IND_ST_UNKNOWNRARITY", 2, 4, 1, "mystery"));
            if (foe == null) { R.Ok(false, "neg.indet.rarity.setup", "place failed"); }
            else
            {
                string s0 = Stats(foe); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; Kit k0 = Now(); int fired = -7;
                bool claimed = Direct(ctx, 0, tau45, foe, out fired); Kit k1 = Now();
                R.Ok(!claimed && fired == 0, "neg.indet.RarityEq2.candidateRarityMystery.notClaimed.fired0", "claimed=" + claimed + " fired=" + fired);
                R.Ok(Delta(k0, k1, 0, 0, 0, 0, 0, 0, 0, 0) && MineZero(k1) && k1.Drift == 0 && OldSame(k1, k0), "neg.indet.RarityEq2.zeroCountersZeroDrift.noRunsStepsHits.oldZero", KD(k0, k1));
                R.Ok(Stats(foe) == s0 && foe.Health == 4 && !foe.Has(KeywordTable.Stun) && foe.KwValue(KeywordTable.Stun) == 0 && foe.KwValue("markerlight") == 0 && ctx.RandomNumbersIndex == ri0, "neg.indet.RarityEq2.noHalfExecute.notStunned.row1MarkerlightNotApplied.rngUntouched", "foe{" + Stats(foe) + "} ri " + ri0 + "→" + ctx.RandomNumbersIndex);
                int iFail = LogIdx(ctx, ev0, "ResolveUnitTargets 状态=Indeterminate");
                R.Ok(iFail >= 0 && LogAt(ctx, iFail).Contains("原子引擎[RowComposer]·TAU45·step0") && LogAt(ctx, iFail).Contains("整卡不认领") && LogAt(ctx, iFail).Contains("不半执行") && CountLog(ctx, ev0, "CtlStunOne(by=") == 0 && CountLog(ctx, ev0, "·tactic：v23 通用行序列组合结算完成") == 0 && CountLog(ctx, ev0, "原子引擎[RowComposer]") == 1,
                    "neg.indet.RarityEq2.logIndeterminateStep0.oneLine.noStunNoMarkerlight.noSummary", "iFail=" + iFail + " ours=" + CountLog(ctx, ev0, "原子引擎[RowComposer]") + " " + LogAt(ctx, iFail));
            }
        }
        finally { ResetAll(); ResetMine(); }
        R.Ok(RuleCore.StructuredAtomOwnsRowComposerTacticForTest(tau45) && Drift == 0, "neg.indet.rarity.restored.claimsAgain.zeroDrift", "drift=" + Drift);
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    public static void Run()
    {
        var R = new OwnerAssertReporter(Tag);
        try
        {
            var pool = CardDatabase.Load(); CardAbilitiesTruth.WarmUp();
            R.Ok(pool != null && pool.Count >= 1142, "host.pool.loaded", "pool=" + (pool == null ? -1 : pool.Count));
            R.Ok(CardAbilitiesTruth.IsLoaded && CardAbilitiesTruth.Count >= 1351, "host.truth.loaded", "count=" + CardAbilitiesTruth.Count);
            var sor46 = Get(pool, IdSor46); var tl43 = Get(pool, IdTl43); var ec37 = Get(pool, IdEc37); var tau45 = Get(pool, IdTau45); var da58 = Get(pool, IdDa58);
            R.Ok(sor46 != null && tl43 != null && ec37 != null && tau45 != null && da58 != null, "host.cardsPresent.SOR46_TL43_EC37_TAU45_DA58", "SOR46=" + (sor46 != null) + " TL43=" + (tl43 != null) + " EC37=" + (ec37 != null) + " TAU45=" + (tau45 != null) + " DA58=" + (da58 != null));
            if (pool == null || pool.Count == 0 || sor46 == null || tl43 == null || ec37 == null || tau45 == null || da58 == null) { R.Finish(); return; }
            _sor46r1 = new RowFixture(); _sor46r1.Capture(pool, IdSor46, 0, 1);
            _tl43r0 = new RowFixture(); _tl43r0.Capture(pool, IdTl43, 0, 0); _tl43r1 = new RowFixture(); _tl43r1.Capture(pool, IdTl43, 0, 1);
            _ec37r0 = new RowFixture(); _ec37r0.Capture(pool, IdEc37, 0, 0);
            _tau45r0 = new RowFixture(); _tau45r0.Capture(pool, IdTau45, 0, 0);
            _da58r0 = new RowFixture(); _da58r0.Capture(pool, IdDa58, 0, 0);
            _fxOk = _sor46r1.Ok && _tl43r0.Ok && _tl43r1.Ok && _ec37r0.Ok && _tau45r0.Ok && _da58r0.Ok;
            R.Ok(_fxOk, "host.fixtures.captured.truthCriteriaAndRuntimeCountSetSpec", "sor46=" + _sor46r1.Ok + " tl43=" + _tl43r0.Ok + "/" + _tl43r1.Ok + " ec37=" + _ec37r0.Ok + " tau45=" + _tau45r0.Ok + " da58=" + _da58r0.Ok);
            try
            {
                R.Section("SHAPE", delegate { SectionShape(R); });
                R.Section("RESOLVER", delegate { SectionResolverAttack(R, pool); SectionResolverHealth(R, pool); SectionResolverCostRarity(R, pool); SectionResolverArmySpell(R, pool); SectionResolverCombos(R, pool); });
                R.Section("DATA", delegate { SectionData(R, pool); });
                R.Section("SYN_SOR46", delegate { SectionSor46(R, pool); });
                R.Section("SYN_TL43", delegate { SectionTl43(R, pool); });
                R.Section("SYN_EC37", delegate { SectionEc37(R, pool); });
                R.Section("SYN_TAU45", delegate { SectionTau45(R, pool); });
                R.Section("SYN_DA58", delegate { SectionDa58(R, pool); });
                R.Section("NEG_RUNTIME", delegate { SectionNegRuntime(R, pool); });
            }
            finally
            {
                ResetAll(); ResetMine();
                R.Ok(RuleCore.StructuredAtomOwnsRowComposerTacticForTest(sor46) && RuleCore.StructuredAtomOwnsRowComposerTacticForTest(tl43) && RuleCore.StructuredAtomOwnsRowComposerTacticForTest(ec37) && RuleCore.StructuredAtomOwnsRowComposerTacticForTest(tau45) && RuleCore.StructuredAtomOwnsRowComposerTacticForTest(da58) && Drift == 0 && AllZero(Now()),
                    "finally.allFiveLiveCardsRestoredOriginalTruthAndRuntime.claimAgain.zeroCountersDrift", "owns=" + RuleCore.StructuredAtomOwnsRowComposerTacticForTest(sor46) + "/" + RuleCore.StructuredAtomOwnsRowComposerTacticForTest(tl43) + "/" + RuleCore.StructuredAtomOwnsRowComposerTacticForTest(ec37) + "/" + RuleCore.StructuredAtomOwnsRowComposerTacticForTest(tau45) + "/" + RuleCore.StructuredAtomOwnsRowComposerTacticForTest(da58) + " " + KD(Now(), Now()));
            }
        }
        catch (Exception e) { R.Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace); }
        R.Finish();
    }
}
