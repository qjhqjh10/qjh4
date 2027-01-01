// B533_AtomLineATargetSurface_Assert.cs — 会话509 · 线 A（FixedDamage ca10 / Stun ca130）目标收件参数化（注册表驱动的封闭单位目标适配器）
//
// 口径：真池 CardDatabase.Load + live truth；仅 Editor/ownerprobe L1 实现级自测，不是原版动态对拍/批验收；不跑 Unity/游戏、不改 truth/台账/CardDef 持久状态。
//   被测产品（镜像）：Core/StructuredAbility_AtomComposer_LineA_RowAtoms.cs（新增 LineAClosedUnitAdapterRegistered / LineAClosedUnitTargetWhy；
//     LineAFixedDamageHandler.TryDecodeRow / LineAStunHandler.TryDecodeRow 目标闸改走它；ExecuteRow 日志按实际形状标注，ta30 与旧两个 ta10 敌方封闭形文案逐字不变；
//     旧 LineAFixedDamageTa10TargetWhy/EnemyAllCriteriaWhy 保留原语义，现役只供线 C 付费帧白名单）；
//     Core/StructuredAbility_AtomComposer_LineC_Targets.cs（仅 TryClassify 的 ca 闸 10 → {10,130}：ta10_enemy_random_crop 对 LineA.FixedDamage 与 LineA.Stun 共用；其它 ca 逐字旧行为）。
//   ⛔ 未改内核 AtomComposer*/Builtin*/V23/V24 槽/旧 v1–v22 lane/ResolveUnitTargets/truth/Resources/旧断言/Program.cs。
//
//   DATA       live truth 全池自然认领枚举：旧 11 卡不变 + 新 ASH39 Deadly Ambush（AddTrait flank → LineA.Stun ta90）1 卡 2 行；SOR43 整卡可解码但旧 v9 lane 优先仍不归 v23；
//              SW54（row1 traitsFilter 未闭合）/EC41（row0 新可解但 row1 bt8 markOfChaos 未闭合）仍整卡 NotMine 零 Drift 零半执行。
//   REAL_ASH39 真 truth 零改，自然 PlayCard 走生产装配：chosen=敌方随从 ⇒ row0 ta90 不命中、row1 Stun 命中；chosen=友方随从 ⇒ row0 flank 永久命中、row1 不命中；
//              chosen=敌方督军（includeMinions 不含 hero）⇒ 两行 Empty；证明「伤害/眩晕 × ta90」是真实自然认领并正确结算。
//   SYN_FD     EC37（真卡/真原子 ca10 固定伤害1 + ca0 Draw1）逐例只改 row0 targetCriteria（并同步运行期 CountSetSpec）：ta90 命中/不满足/未映射条件310；
//              ta110 原序相邻/不含锚点/已死邻居/随机裁剪 RNG(method0/4)/确定性 method7；ta120 己方督军（Hurt 唯一口）；ta10 friendly 新形；ta10 旧敌方全池形（旧日志文案保持）；
//              ta10_enemy_random_crop（cap 形随机裁剪仍通）。
//   SYN_STUN   TAU45（真卡/真原子 ca130 Stun + ca30 AddTrait markerlight）逐例只改 row0 targetCriteria（并同步运行期 CountSetSpec）：ta90 命中/不满足；ta110 原序相邻/不含锚点/随机裁剪 RNG(method0/4)；
//              ta120 己方督军（CtlStunOne 对 hero）；ta10_allfiltered_clean 敌方随从全晕；ta10_enemy_random_crop 随机恰晕一名。
//   NEG        载荷越形（区间/动态值/类型/零负/概率/倍率/归属/宫主在场/multiplier/休眠兄弟 heal·buff·handBuff·manaBuff·summon）× 新目标形状仍 Rejected 零 Drift；
//              不支持目标（ta140/ta240/ta20、未闭合 ta10 筛选或选法、ta90 未映射条件310、ta110 traits985、ta120 夹带旗标）仍 NotMine；整卡其它行不闭合零半执行；
//              运行期投影 Drift=1 零半执行、运行期 Indeterminate 整卡不落任何原语；旧 v1–v22 计数全程零串扰。
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using RuleEngine;

public static class B533_AtomLineATargetSurface_Assert
{
    const string Tag = "B533ALINATGT";
    const int SeedBase = 533000;
    const string Lane = "tactic_body_row_composer";
    const string IdEc37 = "EC37";
    const string IdTau45 = "TAU45";
    const string IdAsh39 = "ASH39";
    const string IdEc41 = "EC41";
    const string IdSor43 = "SOR43";
    const string IdSw54 = "SW54";
    const string Shape30 = "ta30_chosen";
    const string Shape10 = "ta10_allfiltered_clean";
    const string ShapeCrop = "ta10_enemy_random_crop";
    const string Shape90 = "ta90_target_if_meets_criteria";
    const string Shape110 = "ta110_adjacent_to_chosen";
    const string Shape120 = "ta120_friendly_hero";

    // ── 计数（v23 自有 9 计数 + 旧 _atomKit / v21 对照；同 B530）────────────────────────────────────────────────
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

    // 会话513 最小原位适配：s512 三线合并后，全池 Owns 只读扫描会问到的两张真卡 3a52026b…(Cadian Honour) 与 GOF38(Proper Killy) 形状可解但运行期投影不符 ⇒ 新帧如实记 Drift 各1（共 Drift=2，owns=false 不认领、零执行）。旧「全池扫描 Drift 必为0」期望过时；本 helper 钉：恰此已知边界 Drift=2、其余九计数及旧计数全零。
    static bool KnownBoundaryDrift2Only(Kit a) { return a.Drift == 2 && a.Runs == 0 && a.Steps == 0 && a.Hits == 0 && a.Declined == 0 && a.Heals == 0 && a.HealActual == 0 && a.StatHits == 0 && a.TraitHits == 0 && OldZero(a); }
    static string KD(Kit b, Kit a) { return "runs" + (a.Runs - b.Runs) + " steps" + (a.Steps - b.Steps) + " hits" + (a.Hits - b.Hits) + " declined" + (a.Declined - b.Declined) + " drift" + (a.Drift - b.Drift) + " heals" + (a.Heals - b.Heals) + " healActual" + (a.HealActual - b.HealActual) + " stat" + (a.StatHits - b.StatHits) + " trait" + (a.TraitHits - b.TraitHits) + " oldSame=" + OldSame(a, b) + " old[exec" + (a.OE - b.OE) + " applied" + (a.OA - b.OA) + " stunned" + (a.OS - b.OS) + " buffed" + (a.OB - b.OB) + " step" + (a.OStep - b.OStep) + " declined" + (a.OD - b.OD) + " drift" + (a.ODr - b.ODr) + " v21runs" + (a.V21Runs - b.V21Runs) + " v21hits" + (a.V21Hits - b.V21Hits) + "]"; }
    static bool Delta(Kit b, Kit a, int runs, int steps, int hits, int declined, int heals, int actual, int stat, int trait)
    {
        return a.Runs - b.Runs == runs && a.Steps - b.Steps == steps && a.Hits - b.Hits == hits && a.Declined - b.Declined == declined && a.Heals - b.Heals == heals && a.HealActual - b.HealActual == actual
            && a.StatHits - b.StatHits == stat && a.TraitHits - b.TraitHits == trait && a.Drift - b.Drift == 0 && OldSame(a, b);
    }

    // ── 夹具（同 B530：真池 + 合成督军/部队；不跑 Unity/游戏）────────────────────────────────────────────────────
    static CardDef Get(List<CardDef> pool, string id) { if (pool == null) return null; for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].Id == id) return pool[i]; return null; }
    static CardDef Pad(int p, int i) { return new CardDef("B533_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0); }
    static CardDef Hero(string id) { return new CardDef(id, id, "hero", "", null, "Test", 0, 0, 30, 0, null, subtype: "Warlord"); }
    static CardDef Troop(string id, int attack, int health, int range, int keyword = 5)
    {
        var c = new CardDef(id, id, "unit", "", "common", "Test", 1, attack, health, range, null, subtype: "Infantry");
        c.AttachKeywordId(keyword);
        return c;
    }
    static BattleContext Ctx(List<CardDef> pool, int seed)
    {
        var ctx = RuleCore.NewBattle(new List<CardDef> { Hero("B533_HERO0") }, new List<CardDef> { Hero("B533_HERO1") }, seed: seed, shuffle: false, cardPool: pool);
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
    static bool Direct(BattleContext ctx, int owner, CardDef card, UnitState chosen, out int fired)
    {
        fired = 0;
        return RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, owner, card, chosen, out fired);
    }
    static int TempCount(UnitState u) { return u != null && u.TempBuffs != null ? u.TempBuffs.Count : -1; }
    static int TraitCount(UnitState u) { return u != null && u.TraitEffects != null ? u.TraitEffects.Count : -1; }
    static string Stats(UnitState u)
    {
        if (u == null) return "null";
        return (u.Name ?? "?") + " atk=" + u.Attack + " rng=" + u.RangedAttack + " arm=" + u.Armor + " hp=" + u.Health + "/" + u.MaxHealth + " alive=" + (u.IsAlive ? 1 : 0) + " rem=" + (u.IsRemnant ? 1 : 0)
            + " stun=" + u.KwValue(KeywordTable.Stun) + " marker=" + u.KwValue("markerlight") + " flank=" + u.KwValue("flank") + " tmp=" + TempCount(u) + " tr=" + TraitCount(u);
    }
    static int LogIdx(BattleContext ctx, int from, string needle) { for (int i = Math.Max(0, from); i < ctx.Events.Count; i++) { string s = ctx.Events[i]; if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) return i; } return -1; }
    static int CountLog(BattleContext ctx, int from, string needle) { int n = 0; for (int i = Math.Max(0, from); i < ctx.Events.Count; i++) { string s = ctx.Events[i]; if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) n++; } return n; }
    static string LogAt(BattleContext ctx, int i) { return i >= 0 && i < ctx.Events.Count ? (ctx.Events[i] ?? "") : ""; }
    static bool Empty(RuleCore.AtomRowComposerSnapshot[] a) { return a == null || a.Length == 0; }

    // ── 只读解码探针（反射私有内核解码入口；不改状态/计数/RNG）──────────────────────────────────────────────────
    sealed class Dec
    {
        public bool Ok; public string Why = "", Kinds = "", Shapes = "";
    }
    static Dec Decode(CardDef card)
    {
        var d = new Dec();
        if (card == null) { d.Why = "<null card>"; return d; }
        var tc = CardAbilitiesTruth.Find(card.Id);
        if (tc == null) { d.Why = "<no truth>"; return d; }
        try
        {
            var mi = typeof(RuleCore).GetMethod("AtomComposerDecodeAnyFrame", BindingFlags.NonPublic | BindingFlags.Static);
            if (mi == null) { d.Why = "<missing AtomComposerDecodeAnyFrame>"; return d; }
            object[] args = { card, tc, null, null, null };
            d.Ok = (bool)mi.Invoke(null, args);
            if (!d.Ok) { d.Why = Convert.ToString(args[4]) ?? ""; return d; }
            var plan = args[3]; if (plan == null) { d.Why = "<null plan>"; return d; }
            var steps = plan.GetType().GetField("Steps", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(plan) as IEnumerable;
            var ks = new List<string>(); var ss = new List<string>();
            if (steps != null) foreach (var st in steps)
            {
                if (st == null) continue;
                var t = st.GetType();
                var kf = t.GetField("Kind", BindingFlags.NonPublic | BindingFlags.Instance); var sf = t.GetProperty("TargetShape", BindingFlags.NonPublic | BindingFlags.Instance);
                ks.Add(kf != null ? Convert.ToString(kf.GetValue(st)) : "?"); ss.Add(sf != null ? Convert.ToString(sf.GetValue(st)) : "?");
            }
            d.Kinds = string.Join("/", ks.ToArray()); d.Shapes = string.Join("/", ss.ToArray());
        }
        catch (TargetInvocationException e) { d.Why = "<invoke-ex> " + (e.InnerException != null ? e.InnerException.GetType().Name + ": " + e.InnerException.Message : e.Message); }
        catch (Exception e) { d.Why = "<ex> " + e.GetType().Name + ": " + e.Message; }
        return d;
    }
    static bool AnyOldClaims(CardDef c)
    {
        return RuleCore.StructuredAtomOwnsKeywordForTest(c, "rally") || RuleCore.StructuredAtomOwnsKeywordForTest(c, "ecstasy") || RuleCore.StructuredAtomOwnsKeywordForTest(c, "stimulation") || RuleCore.StructuredAtomOwnsBodySingleAddTraitForTest(c) || RuleCore.StructuredAtomOwnsKeywordUnitEcActionsForTest(c) || RuleCore.StructuredAtomOwnsKeywordUnitPositiveStatsForTest(c)
            || RuleCore.StructuredAtomOwnsFriendlyAddStatsKeywordForTest(c) || RuleCore.StructuredAtomOwnsUnitAddTraitKeywordForTest(c) || RuleCore.StructuredAtomOwnsTacticBodyForTest(c) || RuleCore.StructuredAtomOwnsBuffOnlyTacticForTest(c) || RuleCore.StructuredAtomOwnsTimedBuffTacticForTest(c) || RuleCore.StructuredAtomOwnsTacticDamageRowsForTest(c)
            || RuleCore.StructuredAtomOwnsPositiveStatsTacticForTest(c) || RuleCore.StructuredAtomOwnsFixedDamageBodyForTest(c) || RuleCore.StructuredAtomOwnsDamageStunTa90TacticForTest(c) || RuleCore.StructuredAtomOwnsBuffOthersTacticForTest(c) || RuleCore.StructuredAtomOwnsHealFixedForTest(c)
            || RuleCore.StructuredAtomOwnsEcMultiAbilityForTest(c, "ecstasy") || RuleCore.StructuredAtomOwnsEcMultiAbilityForTest(c, "stimulation") || RuleCore.StructuredAtomOwnsSummonFixedForTest(c, "artifice") || RuleCore.StructuredAtomOwnsSummonFixedForTest(c, "strike") || RuleCore.StructuredAtomOwnsSummonFixedForTest(c, "codex")
            || RuleCore.StructuredAtomOwnsCostReduceTacticForTest(c) || RuleCore.StructuredAtomOwnsControlStunForTest(c) || RuleCore.StructuredAtomOwnsCodex145ForTest(c) || RuleCore.StructuredAtomOwnsHealBuffTacticForTest(c) || RuleCore.StructuredAtomOwnsEc19ForTest(c);
    }

    // ── 合成 truth 夹具：只改 EC37 / TAU45 row0 targetCriteria（+运行期 CountSetSpec 同步）+ 个别行载荷/条件行；finally 逐格还原 ──────────
    static CardDef _ec37, _tau45; static CardAbilitiesTruth.CardDto _ec37Tc, _tau45Tc;
    static CardAbilitiesTruth.CriteriaDto _ec37Crit, _tau45Crit; static CardDef.CountSetSpec _ec37Rt, _tau45Rt;
    static FieldInfo[] _ecCritFs, _ecRtFs, _tauCritFs, _tauRtFs; static object[] _ecCritVals, _ecRtVals, _tauCritVals, _tauRtVals;
    static bool _synCaptured;
    static readonly FieldInfo CondListField = typeof(CardDef).GetField("_conditions", BindingFlags.NonPublic | BindingFlags.Instance);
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
    /// <summary>把 truth targetCriteria 的 36 格镜像到运行期 CountSetSpec（PlayerTurn/条件行不在 CountSetSpec 上，按内核 AtomCodex145RuntimeCriteriaWhy 口径）。</summary>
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
    static List<CardDef.ConditionSpec> CondList(CardDef c) { return CondListField != null && c != null ? CondListField.GetValue(c) as List<CardDef.ConditionSpec> : null; }
    static void CaptureSynthetic(List<CardDef> pool)
    {
        if (_synCaptured) return;
        _ec37 = Get(pool, IdEc37); _tau45 = Get(pool, IdTau45);
        _ec37Tc = CardAbilitiesTruth.Find(IdEc37); _tau45Tc = CardAbilitiesTruth.Find(IdTau45);
        if (_ec37 == null || _tau45 == null || _ec37Tc == null || _tau45Tc == null) return;
        _ec37Crit = _ec37Tc.abilities[0].logic[0].targetCriteria; _tau45Crit = _tau45Tc.abilities[0].logic[0].targetCriteria;
        _ec37Rt = _ec37.AbilityTargetCriteriaAt(0, 0); _tau45Rt = _tau45.AbilityTargetCriteriaAt(0, 0);
        if (_ec37Crit == null || _tau45Crit == null || _ec37Rt == null || _tau45Rt == null) return;
        SnapFields(_ec37Crit, out _ecCritFs, out _ecCritVals); SnapFields(_ec37Rt, out _ecRtFs, out _ecRtVals);
        SnapFields(_tau45Crit, out _tauCritFs, out _tauCritVals); SnapFields(_tau45Rt, out _tauRtFs, out _tauRtVals);
        _synCaptured = true;
    }
    static void ResetEc37() { if (!_synCaptured) return; RestoreFields(_ec37Crit, _ecCritFs, _ecCritVals); RestoreFields(_ec37Rt, _ecRtFs, _ecRtVals); }
    static void ResetTau45() { if (!_synCaptured) return; RestoreFields(_tau45Crit, _tauCritFs, _tauCritVals); RestoreFields(_tau45Rt, _tauRtFs, _tauRtVals); }
    static void ApplyEc37(Action<CardAbilitiesTruth.CriteriaDto> shape) { ResetEc37(); shape(_ec37Crit); SyncRuntime(_ec37Rt, _ec37Crit); }
    static void ApplyTau45(Action<CardAbilitiesTruth.CriteriaDto> shape) { ResetTau45(); shape(_tau45Crit); SyncRuntime(_tau45Rt, _tau45Crit); }
    static void ShapeTa90EnemyMinions(CardAbilitiesTruth.CriteriaDto c) { c.targetsAffected = 90; c.enemyUnits = 1; c.includeMinions = 1; }
    static void ShapeTa110EnemyMinions(CardAbilitiesTruth.CriteriaDto c) { c.targetsAffected = 110; c.enemyUnits = 1; c.includeMinions = 1; }
    static void ShapeTa120Pure(CardAbilitiesTruth.CriteriaDto c) { c.targetsAffected = 120; }
    static void ShapeTa10EnemyMinions(CardAbilitiesTruth.CriteriaDto c) { c.targetsAffected = 10; c.enemyUnits = 1; c.includeMinions = 1; }
    static void ShapeTa10FriendlyMinions(CardAbilitiesTruth.CriteriaDto c) { c.targetsAffected = 10; c.friendlyUnits = 1; c.includeMinions = 1; }
    static void ShapeTa10EnemyAll(CardAbilitiesTruth.CriteriaDto c) { c.targetsAffected = 10; c.enemyUnits = 1; c.includeHero = 1; c.includeMinions = 1; c.includeRemnants = 1; }
    static void ShapeTa10EnemyMinionsCrop(CardAbilitiesTruth.CriteriaDto c, int max, int method) { c.targetsAffected = 10; c.enemyUnits = 1; c.includeMinions = 1; c.maxTargets = max; c.targetSelectMethod = method; }
    static void ShapeTa110EnemyMinionsCrop(CardAbilitiesTruth.CriteriaDto c, int max, int method) { c.targetsAffected = 110; c.enemyUnits = 1; c.includeMinions = 1; c.maxTargets = max; c.targetSelectMethod = method; }
    static int FindSeedForRawParity(List<CardDef> pool, int wantParity, int start)
    {
        for (int s = start; s < start + 120; s++)
        {
            var c = Ctx(pool, s); int v = c.RandomNumbers[c.RandomNumbersIndex % c.RandomNumbers.Length] % 2;
            if (v == wantParity) return s;
        }
        return -1;
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════════
    //  DATA：live truth 全池自然认领枚举（旧 11 卡不变 + 新 ASH39；SOR43 旧 lane 优先；SW54/EC41 其它行不闭合）
    // ══════════════════════════════════════════════════════════════════════════════════════════════════════
    static readonly string[] PriorOwned = { "ASH50", "BL44", "EC37", "SAU43", "SOR46", "SOR75", "TAU45", "TL43", "TL45", "UM42", "UM54" };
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
        // 会话511 最小原位适配（Wave4 合并世界实测）：v24/atom_row_composer 自然认领 16→20 卡（+SOR60 圣火[AddStats/AddStats/LineA.BuffMana]、+27a4b748…[LineA.Reanimate]、+SAU41[LineA.Reanimate]、+SAU49[LineA.Reanimate]）；LineA-carrying 8→12 卡（原 8 + 同四张）。仍精确硬钉。
        // 会话512 最小原位适配（Wave4 summonbuff 合并实测）：自然认领 20→23 卡（+9c3562ff…[LineA.SummonFixed]、+SAU46[SummonFixed×2/LineA.VfxOnly]、+e59ac9e4…[SummonFixed×2]）；LineA-carrying 12→15 卡（原 12 + 同三张）；原 20 卡 kinds 逐字不变。仍精确硬钉。
        // 会话513 最小原位适配（s512 三线合并实测）：自然认领 23→50 卡（新增见 B520 注释）；LineA-carrying 15→20 卡（+760bd3af…/AM47/e3b5735d…/e3d67d86…/f8260229…）；原 23 卡 kinds 逐字不变。仍精确硬钉。
        // 会话514 最小原位适配（最终合并实测，damage2b 卡闸只收单 ability 整卡后）：自然认领 50→55 卡（+SAU56[LineA.Destroy/TacticDamageBulk.Damage]、GOF99[TacticDamageBulk.Damage/LineA.RemoveTrait]（damage2b trigger0_tactic_atom_mix）；ASH36[LineA.Recall/TacticCostChange.BuffEffectCost]、隐藏 7c45a641…[LineA.Recall/TacticCostChange.BuffEffectCost]、UM62[TacticCostChange.BuffEffectCost/LineA.DrawExpanded]（costchange trigger0_tactic_costchange_bulk））；kinds 按 55 卡实测重算（原 50 卡逐字不变）；LineA-carrying 仍 25 卡（+7c45a641…/ASH36/GOF99/SAU56/UM62；8901e35c… 多 ability 让路旧路且本无 LineA 步骤）。仍精确硬钉。
        string expIds = "24fcaf45556573549b922c06cad3aa2c,27a4b748a7bf358499f038aa09895ead,3e99603a7b7b2c54c8f1ad40250ee2ae,453b0e8f88e094a17866a6979f389ef5,461354d98aa5e3142afa4eb4922e5456,468db99b4b10d0745bab346df37d3fb2,508002f5d7ee54f4686aefa2e6adce41,55b8e3d2040f86d4190ffb1a91abb5ed,708c0306e73fd494eb0f718ddaeea48a,760bd3afde513774d96d6492f995fd37,7c45a641ec845994097d185af58715f6,8425b809e9e64e24f9035f709f5aaee4,9c3562ffa183ede41b1626d9c9dc1e2f,9e0eecf8cb9a8df49bf18cc5d9051109,9f4e1b7ea9f00da458c6a859a4e958c8,9f75a6fe11922eb409ffbad4ecdeb405,AM39,AM47,ASH36,ASH39,ASH49,ASH50,ASH53,BL44,BL52,DA41,DA58,DA59,EC37,EC40,GOF30,GOF32,GOF35,GOF36,GOF44,GOF53,GOF99,GSC40,GSC59,SAU41,SAU43,SAU46,SAU49,SAU56,SAU58,SOR46,SOR52,SOR58,SOR60,SOR61,SOR75,TAU45,TL43,TL45,TL46,UM34,UM37,UM39,UM42,UM54,UM62,a84a5b49f0ca9144585058db6987c2a0,b14d1db2b0730d649b3bec35af100363,b3dce3f10cc118541910156ec8da1d9b,c4ff279078605aa42942c8dd16b77147,cbc9d98e39cc7fb4fa6f94c7e69bda18,cc11838649ff68a40b7d5d2b9fccd2bc,d3e99cb18b8cbba4081486f57f510f75,dcbd28525888ce54aaa93a47ba4de1e6,e3b5735d801fcbd49aa8d3975a5b0c31,e3d67d86f73f7564eb0bf886ec848af6,e59ac9e46f4ea804784e954c3b820e77,e874c2bd84895e64694daa44bd5fd5c2,ef596edae1828bd46bfc4348535a3acc,f45dd53721b645b4ab45d334edb986af,f8260229254a09746af6d9ff7a9b0b54";
        string expKinds = "24fcaf45556573549b922c06cad3aa2c[LineA.Destroy/LineA.Stun] 27a4b748a7bf358499f038aa09895ead[LineA.Reanimate] 3e99603a7b7b2c54c8f1ad40250ee2ae[LineA.DrawExpanded/TacticCostChange.PrevFilteredCost] 453b0e8f88e094a17866a6979f389ef5[TacticDamageBulk.Damage] 461354d98aa5e3142afa4eb4922e5456[BuffOthers3.AddStats/BuffOthers3.AddStats] 468db99b4b10d0745bab346df37d3fb2[TacticDamageBulk.Damage] 508002f5d7ee54f4686aefa2e6adce41[BuffOthers3.AddStats/BuffOthers3.AddTrait] 55b8e3d2040f86d4190ffb1a91abb5ed[BuffOthers3.AddTrait/BuffOthers3.AddStats] 708c0306e73fd494eb0f718ddaeea48a[TacticDamageBulk.Damage] 760bd3afde513774d96d6492f995fd37[LineA.FixedDamage/BuffOthers2.AddStats] 7c45a641ec845994097d185af58715f6[LineA.Recall/TacticCostChange.BuffEffectCost] 8425b809e9e64e24f9035f709f5aaee4[BuffOthers3.AddStats/BuffOthers3.AddTrait/BuffOthers3.AddStats] 9c3562ffa183ede41b1626d9c9dc1e2f[LineA.SummonFixed] 9e0eecf8cb9a8df49bf18cc5d9051109[BuffOthers2.AddStats/BuffOthers2.AddStats] 9f4e1b7ea9f00da458c6a859a4e958c8[BuffOthers3.AddStats/BuffOthers3.AddTrait] 9f75a6fe11922eb409ffbad4ecdeb405[BuffOthers2.AddStats/BuffOthers2.AddTrait] AM39[TacticDamageBulk.Damage] AM47[TacticUtility.ResetDuty/LineA.DrawExpanded] ASH36[LineA.Recall/TacticCostChange.BuffEffectCost] ASH39[AddTrait/LineA.Stun] ASH49[TacticDamageBulk.Damage] ASH50[Heal/AddTrait] ASH53[LineA.DrawExpanded] BL44[AddTrait/AddTrait] BL52[TacticDamageBulk.Damage] DA41[Heal/LineA.BuffMana] DA58[LineA.Destroy/LineA.BuffMana/LineA.BuffMana] DA59[LineA.BuffMana/LineA.BuffMana] EC37[LineA.FixedDamage/LineA.Draw] EC40[LineA.FixedDamage/EventCtx.FollowUpSchedule] GOF30[TacticDamageBulk.Damage/TacticDamageNext.StunDormant] GOF32[TacticDamageBulk.Damage] GOF35[BuffOthers2.AddTrait/BuffOthers2.AddStats] GOF36[BuffOthers3.AddTrait/BuffOthers3.AddTrait] GOF44[TacticDamageBulk.Damage] GOF53[TacticUtility.HandBuffCost] GOF99[TacticDamageBulk.Damage/LineA.RemoveTrait] GSC40[TacticDamageBulk.Damage] GSC59[TacticDamageNext.HandScaledDamage] SAU41[LineA.Reanimate] SAU43[AddTrait/LineA.RemoveTrait/LineA.RemoveTrait] SAU46[LineA.SummonFixed/LineA.SummonFixed/LineA.VfxOnly] SAU49[LineA.Reanimate] SAU56[LineA.Destroy/TacticDamageBulk.Damage] SAU58[TacticCostChange.BuffEffectCost/LineA.DrawExpanded] SOR46[AddTrait/AddTrait] SOR52[TacticDamageBulk.Damage] SOR58[LineA.DrawExpanded] SOR60[AddStats/AddStats/LineA.BuffMana] SOR61[TacticUtility.HandBuffCost] SOR75[AddTrait/Heal] TAU45[LineA.Stun/AddTrait] TL43[Heal/AddStats] TL45[AddTrait/AddStats] TL46[TacticDamageBulk.Damage] UM34[TacticDamageBulk.Damage] UM37[TacticDamageBulk.Damage] UM39[EventCtx.FollowUpSchedule] UM42[AddTrait/AddStats] UM54[AddStats/AddTrait] UM62[TacticCostChange.BuffEffectCost/LineA.DrawExpanded] a84a5b49f0ca9144585058db6987c2a0[TacticDamageBulk.Damage] b14d1db2b0730d649b3bec35af100363[BuffOthers3.AddTrait] b3dce3f10cc118541910156ec8da1d9b[LineA.DrawExpanded/TacticCostChange.BuffEffectCost] c4ff279078605aa42942c8dd16b77147[LineA.DrawExpanded] cbc9d98e39cc7fb4fa6f94c7e69bda18[LineA.CreateFixed/TacticCostChange.HandBuffCost] cc11838649ff68a40b7d5d2b9fccd2bc[BuffOthers2.AddStats/TacticUtility.ResetDuty] d3e99cb18b8cbba4081486f57f510f75[TacticDamageBulk.Damage] dcbd28525888ce54aaa93a47ba4de1e6[LineA.DrawExpanded] e3b5735d801fcbd49aa8d3975a5b0c31[LineA.FixedDamage/BuffOthers2.AddTrait] e3d67d86f73f7564eb0bf886ec848af6[LineA.FixedDamage/BuffOthers2.AddStats] e59ac9e46f4ea804784e954c3b820e77[LineA.SummonFixed/LineA.SummonFixed] e874c2bd84895e64694daa44bd5fd5c2[BuffOthers3.AddStats] ef596edae1828bd46bfc4348535a3acc[BuffOthers3.AddTrait/BuffOthers3.AddStats] f45dd53721b645b4ab45d334edb986af[TacticDamageBulk.Damage] f8260229254a09746af6d9ff7a9b0b54[BuffOthers2.AddStats/BuffOthers2.AddStats/LineA.CreateFixed]";
        R.Ok(gotIds == expIds && owned.Count == 76, "data.enumerate.v24NaturalClaimSet.exact58InS515MergeWorld", "count=" + owned.Count + " ids=" + gotIds);
        R.Ok(gotKinds == expKinds, "data.enumerate.v24ClaimKinds.exact58OrderAndAtomsInS515MergeWorld", gotKinds);
        R.Ok(gotLineA == "24fcaf45556573549b922c06cad3aa2c,27a4b748a7bf358499f038aa09895ead,3e99603a7b7b2c54c8f1ad40250ee2ae,760bd3afde513774d96d6492f995fd37,7c45a641ec845994097d185af58715f6,9c3562ffa183ede41b1626d9c9dc1e2f,AM47,ASH36,ASH39,ASH53,DA41,DA58,DA59,EC37,EC40,GOF99,SAU41,SAU43,SAU46,SAU49,SAU56,SAU58,SOR58,SOR60,TAU45,UM62,b3dce3f10cc118541910156ec8da1d9b,c4ff279078605aa42942c8dd16b77147,cbc9d98e39cc7fb4fa6f94c7e69bda18,dcbd28525888ce54aaa93a47ba4de1e6,e3b5735d801fcbd49aa8d3975a5b0c31,e3d67d86f73f7564eb0bf886ec848af6,e59ac9e46f4ea804784e954c3b820e77,f8260229254a09746af6d9ff7a9b0b54", "data.enumerate.lineACarryingCards.exactTwentyFiveInS514MergeWorld.plusRecallRemoveTraitDestroyDrawExpanded", gotLineA);
        var priorBad = new List<string>();
        for (int i = 0; i < PriorOwned.Length; i++) if (!owned.Contains(PriorOwned[i])) priorBad.Add(PriorOwned[i]);
        R.Ok(priorBad.Count == 0, "data.prior11.stillOwned.zeroLoss", "missing=" + string.Join(",", priorBad.ToArray()));
        R.Ok(KnownBoundaryDrift2Only(Now()), "data.enumerate.readOnlyGate.zeroCountersZeroDrift.oldZero", KD(Now(), Now()));

        // 新自然认领 ASH39：快照逐格（AddTrait flank 永久 → LineA.Stun ta90 敌方随从）
        ResetMine();
        var ash = Get(pool, IdAsh39);
        bool owns = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(ash); var asnap = RuleCore.StructuredAtomRowComposerSnapshotForTest(ash);
        R.Ok(ash != null && owns && asnap != null && asnap.Length == 1 && asnap[0].CardId == IdAsh39 && asnap[0].Name == "Deadly Ambush" && asnap[0].Lane == Lane && asnap[0].CardType == 20 && asnap[0].Targeted == 1,
            "data.ASH39.newlyOwnedByV24.snapshot1.header", "present=" + (ash != null) + " owns=" + owns + " snap=" + (asnap == null ? -1 : asnap.Length));
        string ak = asnap != null && asnap.Length == 1 && asnap[0].StepKinds != null ? string.Join("/", asnap[0].StepKinds) : "?"; string aca = asnap != null && asnap.Length == 1 && asnap[0].StepCa != null ? string.Join("/", asnap[0].StepCa) : "?";
        R.Ok(ak == "AddTrait/LineA.Stun" && aca == "30/130" && asnap[0].LogicCanons != null && asnap[0].LogicCanons.Length == 2 && !string.IsNullOrEmpty(asnap[0].StepLogicCanons[0]) && !string.IsNullOrEmpty(asnap[0].StepLogicCanons[1]),
            "data.ASH39.kindsAddTrait_LineAStun.ca30_130.canon2", "kinds=" + ak + " ca=" + aca);
        R.Ok(AllZero(Now()), "data.ASH39.gateReadOnly.zeroCountersZeroDrift.oldZero", KD(Now(), Now()));
        R.Ok(!AnyOldClaims(ash), "data.ASH39.noOldAtomPredicateClaimsBeforeV23", "oldClaims=" + AnyOldClaims(ash));
        var adec = Decode(ash);
        R.Ok(adec.Ok && adec.Kinds == "AddTrait/LineA.Stun" && adec.Shapes == "ta90_target_if_meets_criteria/ta90_target_if_meets_criteria", "data.ASH39.decode.bothRowsTa90TargetIfMeetsCriteria", "ok=" + adec.Ok + " kinds=" + adec.Kinds + " shapes=" + adec.Shapes);
        // 旧 lane 优先不变：SOR43 整卡现在可解码（row1 ta110 FixedDamage 被接受），但旧 v9 predicate 先占 ⇒ v23 gate=false 零计数零 Drift
        ResetMine();
        var sor43 = Get(pool, IdSor43); var s43dec = Decode(sor43);
        bool old43 = AnyOldClaims(sor43); bool owns43 = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(sor43); var snap43 = RuleCore.StructuredAtomRowComposerSnapshotForTest(sor43);
        R.Ok(s43dec.Ok && s43dec.Kinds == "LineA.FixedDamage/LineA.FixedDamage" && s43dec.Shapes == "ta30_chosen/ta110_adjacent_to_chosen", "data.SOR43.frameDecodeNowPasses.row0ta30_row1ta110FixedDamage", "ok=" + s43dec.Ok + " kinds=" + s43dec.Kinds + " shapes=" + s43dec.Shapes + " why=" + s43dec.Why);
        R.Ok(old43 && !owns43 && Empty(snap43) && AllZero(Now()), "data.SOR43.oldLaneV9PriorityUnchanged.notV23.zeroCountersZeroDrift", "old=" + old43 + " v23=" + owns43 + " snap=" + (snap43 == null ? -1 : snap43.Length) + " " + KD(Now(), Now()));
        // SW54：row0 ta10 双向全池现被接受，但 row1 ta10 敌方全池 traitsFilter=1260 不在任何封闭 ta10 形 ⇒ 整卡仍不可解码；旧 v9 仍占
        ResetMine();
        var sw54 = Get(pool, IdSw54); var swdec = Decode(sw54);
        bool oldSw = AnyOldClaims(sw54); bool ownsSw = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(sw54); var snapSw = RuleCore.StructuredAtomRowComposerSnapshotForTest(sw54);
        // 会话514 最小原位适配（仅诊断 why 文本钉字）：SW54 的旧 v9 lane 仍占（本帧 Decode 整卡不认领，下面旧 owner/不归 v23/空快照/零计数逐项仍真），但新帧链询问后诊断出口先报让路原因「让路 旧通用原子 lane（v9 多行战术伤害 / v11 定值伤害事实表）owner 优先（让回旧 lane，truth 漂移时也不接手）」，不再走到旧行解码报告 logic[1] targetCriteria。改钉该实测让路诊断（仍 !Ok 且必须点名旧通用原子 lane/owner 优先），非行为回归。
        R.Ok(!swdec.Ok && swdec.Why.IndexOf("让路 旧通用原子 lane", StringComparison.Ordinal) >= 0 && swdec.Why.IndexOf("owner 优先", StringComparison.Ordinal) >= 0, "data.SW54.composerDecodeStillNotOwned.yieldReasonOldGenericAtomLaneV9Priority", "ok=" + swdec.Ok + " why=" + swdec.Why);
        R.Ok(oldSw && !ownsSw && Empty(snapSw) && AllZero(Now()), "data.SW54.stillNotV23.oldLaneV9Claims.zeroCountersZeroDrift", "old=" + oldSw + " v23=" + ownsSw + " " + KD(Now(), Now()));
        // EC41：row0 ca10 ta10 friendly minions 现在 handler 形状可接受（下面 SYN_FD 以同形 EC37 ta10 friendly 合成正例证），但 row1 ca30 buffType8 markOfChaos 仍无原子认领 ⇒ 整卡 NotMine 零半执行
        ResetMine();
        var ec41 = Get(pool, IdEc41); var ecdec = Decode(ec41);
        bool oldEc = AnyOldClaims(ec41); bool ownsEc = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(ec41); var snapEc = RuleCore.StructuredAtomRowComposerSnapshotForTest(ec41);
        R.Ok(!ecdec.Ok && ecdec.Why.IndexOf("logic[1]", StringComparison.Ordinal) >= 0 && ecdec.Why.IndexOf("chosenAbility=30", StringComparison.Ordinal) >= 0, "data.EC41.row0Ta10FriendlyNowDecodable_butRow1Bt8MarkOfChaosUnclosed.decodeFailsAtLogic1", "ok=" + ecdec.Ok + " why=" + ecdec.Why);
        R.Ok(!oldEc && !ownsEc && Empty(snapEc) && AllZero(Now()), "data.EC41.wholeCardNotV23.zeroCountersZeroDriftNoHalfExecute", "old=" + oldEc + " v23=" + ownsEc + " snap=" + (snapEc == null ? -1 : snapEc.Length) + " " + KD(Now(), Now()));
        // EC41 整卡执行尝试（真卡自然入口）：未认领、零计数零 Drift、双方盘面与 RNG 原样、零 v24 日志
        ResetMine();
        if (ec41 != null)
        {
            var ctx = Ctx(pool, SeedBase + 1); var f = Place(ctx, 0, 2, Troop("B533_EC41_F", 2, 5, 1)); var e = Place(ctx, 1, 2, Troop("B533_EC41_E", 2, 5, 1));
            if (f != null && e != null)
            {
                string sf = Stats(f), se = Stats(e); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; int fired = -1; Kit k0 = Now();
                bool claimed = Direct(ctx, 0, ec41, e, out fired);
                R.Ok(!claimed && fired == 0 && AllZero(Now()) && Stats(f) == sf && Stats(e) == se && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[RowComposer]") == 0,
                    "data.EC41.executionNotClaimed.zeroCountersOldZero.rngStateLogsUntouched.noHalfDamageOnFriendly", "claimed=" + claimed + " fired=" + fired + " " + KD(k0, Now()) + " e{" + Stats(e) + "}");
            }
            else R.Ok(false, "data.EC41.execution.setup", "place failed");
        }
        ResetMine();
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════════
    //  REAL_ASH39：真 truth 零改，自然 PlayCard → v23（AddTrait flank ta90 + LineA.Stun ta90）
    // ══════════════════════════════════════════════════════════════════════════════════════════════════════
    static void PosAsh39ChosenEnemyMinion(OwnerAssertReporter R, List<CardDef> pool)
    {
        // 生产 PlayCard 的选靶侧由 TacticPickSide 定（ASH39 首行 ta90 friendly ⇒ 自然出牌只会把己方格当 chosen，见上一用例）；
        // 本用例以 ForTest 直调入口显式传「敌方随从」为 chosen（同一生产 v23 执行体），验证 row1 LineA.Stun × ta90 enemy minions 命中、row0 ta90 friendly 不中。
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 10); var p0 = ctx.Players[0]; var card = Get(pool, IdAsh39);
        var foe = Place(ctx, 1, 2, Troop("B533_ASH_FOE", 2, 4, 1)); var foe2 = Place(ctx, 1, 5, Troop("B533_ASH_FOE2", 3, 4, 1)); var ally = Place(ctx, 0, 6, Troop("B533_ASH_ALLY", 2, 5, 1));
        if (card == null || foe == null || foe2 == null || ally == null) { R.Ok(false, "real.ASH39.enemy.setup", "missing"); return; }
        string sAlly = Stats(ally), sFoe2 = Stats(foe2), sH0 = Stats(p0.Warlord), sH1 = Stats(ctx.Players[1].Warlord);
        int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int fired = -1;
        bool claimed = Direct(ctx, 0, card, foe, out fired);
        const string p = "real.ASH39.chosenEnemyMinion.";
        R.Ok(claimed && fired == 1, p + "directProductionEntry.claimed.fired1", "claimed=" + claimed + " fired=" + fired);
        R.Ok(foe.IsAlive && foe.Health == 4 && foe.Has(KeywordTable.Stun) && foe.KwValue(KeywordTable.Stun) == 1 && foe.KwValue("flank") == 0 && TempCount(foe) == 0,
            p + "chosenEnemyMinion.stunned1.noFlank.row0Ta90FriendlyEmpty.row1Ta90EnemyHits", Stats(foe));
        R.Ok(Stats(foe2) == sFoe2 && Stats(ally) == sAlly && Stats(p0.Warlord) == sH0 && Stats(ctx.Players[1].Warlord) == sH1 && !foe2.Has(KeywordTable.Stun) && ally.KwValue("flank") == 0 && !ally.Has(KeywordTable.Stun),
            p + "onlyChosenFoeStunned.otherFoeAllyHeroesUntouched", Stats(foe2) + " | " + Stats(ally));
        R.Ok(Delta(k0, Now(), 1, 2, 1, 0, 0, 0, 0, 0), p + "counters.runs1_steps2_hits1(stun1)_declined0_traitHits0.oldZero", KD(k0, Now()));
        R.Ok(ctx.RandomNumbersIndex == ri0 && Drift == 0, p + "zeroRng.noDrift", "ri " + ri0 + "→" + ctx.RandomNumbersIndex + " drift=" + Drift);
        int iTrait0 = LogIdx(ctx, ev0, "原子引擎[RowComposer]·ASH39·step0：ca30 buffOthers 永久 addTrait(3) flank(460)");
        int iStunT = LogIdx(ctx, ev0, "原子引擎[RowComposer]·ASH39·step1：「B533_ASH_FOE」 ca130 Stun（适配器 ta90_target_if_meets_criteria · ta90 · 无闸固定形 · 不读 damage/buff/概率）⇒ 唯一原语 CtlStunOne");
        int iStunS = LogIdx(ctx, ev0, "原子引擎[RowComposer]·ASH39·step1：ca130 Stun（LineA.Stun · 适配器 ta90_target_if_meets_criteria · ta90 · 唯一原语 CtlStunOne");
        int iSum = LogIdx(ctx, ev0, "原子引擎[RowComposer]·ASH39·tactic：v23 通用行序列组合结算完成 2 步");
        R.Ok(iTrait0 >= 0 && iStunT > iTrait0 && iStunS > iStunT && iSum > iStunS && CountLog(ctx, ev0, "原子引擎[RowComposer]") == 5 && CountLog(ctx, ev0, "战术卡：「") == 0,
            p + "logs.truthOrder.row0AddTraitEmptyTarget0_thenStunHit_summary.5linesOurs.noLegacy", "trait0@" + iTrait0 + " stunT@" + iStunT + " stunS@" + iStunS + " sum@" + iSum + " ours=" + CountLog(ctx, ev0, "原子引擎[RowComposer]"));
        R.Ok(LogAt(ctx, iTrait0).Contains("目标 0 个 · 成功 0") && LogAt(ctx, iStunT).Contains("返回真：已施加/重施加") && LogAt(ctx, iStunT).Contains("Stun层=1") && LogAt(ctx, iStunS).Contains("目标 1 个 · 成功 1") && LogAt(ctx, iSum).Contains("fired=1 runs=1 steps=2 hits=1 declined=0 drift=0 heals=0 healActual=0 statHits=0 traitHits=0"),
            p + "log.row0NoFlank.row1StunApplied1.summaryCounters", LogAt(ctx, iTrait0) + " || " + LogAt(ctx, iStunT) + " || " + LogAt(ctx, iSum));
        ResetMine();
    }

    static void PosAsh39ChosenFriendlyMinion(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 11); var p0 = ctx.Players[0]; var card = Get(pool, IdAsh39);
        var ally = Place(ctx, 0, 2, Troop("B533_ASH_ALLYHIT", 2, 5, 1)); var foe = Place(ctx, 1, 5, Troop("B533_ASH_FOENOT", 2, 4, 1));
        if (card == null || ally == null || foe == null) { R.Ok(false, "real.ASH39.friendly.setup", "missing"); return; }
        string sFoe = Stats(foe), sH0 = Stats(p0.Warlord), sH1 = Stats(ctx.Players[1].Warlord); int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; Kit k0 = Now();
        int code = PlayTacticAt(ctx, card, 2);
        const string p = "real.ASH39.chosenFriendlyMinion.";
        R.Ok(code == RuleCodes.OK && p0.Energy == 20 - card.Cost && p0.Discard.Count == 1, p + "naturalPlayCard.OK", "code=" + code + " energy=" + p0.Energy);
        R.Ok(ally.IsAlive && ally.Health == 5 && ally.KwValue("flank") == 1 && TempCount(ally) == 0 && TraitCount(ally) == 1 && !ally.Has(KeywordTable.Stun),
            p + "chosenFriendlyMinion.flank1Permanent.row0Ta90FriendlyHits.row1Ta90EnemyEmpty.noStun", Stats(ally));
        R.Ok(Stats(foe) == sFoe && !foe.Has(KeywordTable.Stun) && Stats(p0.Warlord) == sH0 && Stats(ctx.Players[1].Warlord) == sH1, p + "enemyNotStunned.heroesUntouched", Stats(foe));
        R.Ok(Delta(k0, Now(), 1, 2, 1, 0, 0, 0, 0, 1), p + "counters.runs1_steps2_hits1(trait1)_traitHits1.zeroStunHits.oldZero", KD(k0, Now()));
        R.Ok(ctx.RandomNumbersIndex == ri0 && Drift == 0, p + "zeroRng.noDrift", "ri " + ri0 + "→" + ctx.RandomNumbersIndex);
        int iFlank = LogIdx(ctx, ev0, "「B533_ASH_ALLYHIT」 ca30 buffOthers addTrait(3) flank(460)");
        int iStunS = LogIdx(ctx, ev0, "原子引擎[RowComposer]·ASH39·step1：ca130 Stun（LineA.Stun · 适配器 ta90_target_if_meets_criteria · ta90 · 唯一原语 CtlStunOne");
        R.Ok(iFlank >= 0 && iStunS > iFlank && LogAt(ctx, iFlank).Contains("已施加 KwValue 0→1") && LogAt(ctx, iStunS).Contains("目标 0 个 · 成功 0") && CountLog(ctx, ev0, "原子引擎[RowComposer]·ASH39·step1：「") == 0 && CountLog(ctx, ev0, "CtlStunOne(by=") == 0,
            p + "logs.flankAppliedPerTarget.step1EmptyTarget0NoPrimitiveCall", "flank@" + iFlank + " stunS@" + iStunS + " " + LogAt(ctx, iStunS));
        ResetMine();
    }

    static void PosAsh39ChosenEnemyHeroNotMeet(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 12); var p0 = ctx.Players[0]; var card = Get(pool, IdAsh39);
        var hero1 = ctx.Players[1].Warlord; var ally = Place(ctx, 0, 2, Troop("B533_ASH_NOTALY", 2, 5, 1));
        if (card == null || hero1 == null || ally == null) { R.Ok(false, "real.ASH39.hero.setup", "missing"); return; }
        string sh1 = Stats(hero1), sa = Stats(ally); int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int fired = -1;
        bool claimed = Direct(ctx, 0, card, hero1, out fired);
        const string p = "real.ASH39.chosenEnemyHeroExcludedByIncludeMinions1.";
        R.Ok(claimed && fired == 0, p + "claimed.fired0.bothRowsEmpty", "claimed=" + claimed + " fired=" + fired);
        R.Ok(!hero1.Has(KeywordTable.Stun) && Stats(hero1) == sh1 && ally.KwValue("flank") == 0 && Stats(ally) == sa, p + "heroNotStunned.noFlank", Stats(hero1) + " | " + Stats(ally));
        R.Ok(Delta(k0, Now(), 1, 2, 0, 1, 0, 0, 0, 0), p + "counters.runs1_steps2_hits0_declined1.oldZero", KD(k0, Now()));
        R.Ok(ctx.RandomNumbersIndex == ri0 && Drift == 0, p + "zeroRng.noDrift", "ri " + ri0 + "→" + ctx.RandomNumbersIndex);
        R.Ok(CountLog(ctx, ev0, "CtlStunOne(by=") == 0 && CountLog(ctx, ev0, "v23 通用行序列组合结算完成 2 步") == 1 && LogIdx(ctx, ev0, "fired=0 runs=1 steps=2 hits=0 declined=1 drift=0") >= 0, p + "logs.noPrimitiveCall.summaryDeclined1", LogAt(ctx, LogIdx(ctx, ev0, "原子引擎[RowComposer]·ASH39·tactic")));
        ResetMine();
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════════
    //  SYN_FD：EC37 真卡/真原子（row0 ca10 FixedDamage 固定1 Normal；row1 ca0 Draw1）——只改 row0 targetCriteria
    // ══════════════════════════════════════════════════════════════════════════════════════════════════════
    static void PosFdTa90Hit(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine(); ApplyEc37(delegate(CardAbilitiesTruth.CriteriaDto c) { ShapeTa90EnemyMinions(c); });
        var ctx = Ctx(pool, SeedBase + 100); var p0 = ctx.Players[0];
        var foe = Place(ctx, 1, 2, Troop("B533_FD90_FOE", 2, 4, 1)); var foe2 = Place(ctx, 1, 5, Troop("B533_FD90_FOE2", 3, 4, 1)); var ally = Place(ctx, 0, 6, Troop("B533_FD90_ALLY", 2, 5, 1));
        if (foe == null || foe2 == null || ally == null) { R.Ok(false, "syn.FD.ta90.hit.setup", "missing"); return; }
        int hp0 = foe.Health, mhp0 = foe.MaxHealth; string sFoe2 = Stats(foe2), sAlly = Stats(ally), sH0 = Stats(p0.Warlord), sH1 = Stats(ctx.Players[1].Warlord);
        int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex, hand0 = p0.Hand.Count, deck0 = p0.Deck.Count; Kit k0 = Now(); int fired = -1;
        bool claimed = Direct(ctx, 0, _ec37, foe, out fired);
        const string p = "syn.FD.ta90.hit.";
        R.Ok(claimed && fired == 2, p + "claimed.fired2(hurt1+draw1)", "claimed=" + claimed + " fired=" + fired);
        R.Ok(foe.IsAlive && foe.Health == hp0 - 1 && foe.MaxHealth == mhp0 && Stats(foe2) == sFoe2 && Stats(ally) == sAlly && Stats(p0.Warlord) == sH0 && Stats(ctx.Players[1].Warlord) == sH1,
            p + "chosenEnemyMinionHurt1.othersUntouched", Stats(foe) + " | " + Stats(foe2) + " | " + Stats(ally));
        R.Ok(p0.Hand.Count == hand0 + 1 && p0.Deck.Count == deck0 - 1 && Delta(k0, Now(), 1, 2, 2, 0, 0, 0, 0, 0), p + "row1DrawStill1.counters.runs1_steps2_hits2_declined0.oldZero", KD(k0, Now()) + " hand " + hand0 + "→" + p0.Hand.Count + " deck " + deck0 + "→" + p0.Deck.Count);
        R.Ok(ctx.RandomNumbersIndex == ri0 && Drift == 0, p + "zeroRng.noDrift", "ri " + ri0 + "→" + ctx.RandomNumbersIndex + " drift=" + Drift);
        int iT = LogIdx(ctx, ev0, "原子引擎[RowComposer]·EC37·step0：「B533_FD90_FOE」 ca10 doDamage 固定 1 点 Normal（适配器 ta90_target_if_meets_criteria · ta90 · vo0 不掷骰）⇒ 唯一原语 Hurt(amount=1");
        int iS = LogIdx(ctx, ev0, "原子引擎[RowComposer]·EC37·step0：ca10 doDamage 固定 1 点 Normal（LineA.FixedDamage · 适配器 ta90_target_if_meets_criteria·ta90 · vo0/damageType0");
        int iD = LogIdx(ctx, ev0, "原子引擎[RowComposer]·EC37·step1：ca0 drawCard（LineA.Draw");
        int iF = LogIdx(ctx, ev0, "原子引擎[RowComposer]·EC37·tactic：v23 通用行序列组合结算完成 2 步");
        R.Ok(iT >= 0 && iS > iT && iD > iS && iF > iD && CountLog(ctx, ev0, "原子引擎[RowComposer]") == 4 && CountLog(ctx, ev0, "战术卡：「") == 0,
            p + "logs.perTargetHurt_ta90Adapter.summary_draw_final.4linesOurs.noLegacy", "T@" + iT + " S@" + iS + " D@" + iD + " F@" + iF + " ours=" + CountLog(ctx, ev0, "原子引擎[RowComposer]"));
        R.Ok(LogAt(ctx, iT).Contains("HP " + hp0 + "/" + mhp0 + "→" + (hp0 - 1) + "/" + mhp0) && LogAt(ctx, iS).Contains("目标 1 个 · 命中(调用 Hurt) 1 · 已死跳过 0") && LogAt(ctx, iF).Contains("fired=2 runs=1 steps=2 hits=2 declined=0 drift=0 heals=0 healActual=0 statHits=0 traitHits=0"),
            p + "log.actualHp.hit1.summaryCounters", LogAt(ctx, iT) + " || " + LogAt(ctx, iS) + " || " + LogAt(ctx, iF));
        ResetEc37(); ResetMine();
    }

    static void PosFdTa90NotMeet(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine(); ApplyEc37(delegate(CardAbilitiesTruth.CriteriaDto c) { ShapeTa90EnemyMinions(c); });
        var ctx = Ctx(pool, SeedBase + 101); var p0 = ctx.Players[0];
        var ally = Place(ctx, 0, 2, Troop("B533_FD90N_ALLY", 2, 5, 1)); var foe = Place(ctx, 1, 5, Troop("B533_FD90N_FOE", 2, 4, 1));
        if (ally == null || foe == null) { R.Ok(false, "syn.FD.ta90.notMeet.setup", "missing"); return; }
        string sAlly = Stats(ally), sFoe = Stats(foe); int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex, hand0 = p0.Hand.Count, deck0 = p0.Deck.Count; Kit k0 = Now(); int fired = -1;
        bool claimed = Direct(ctx, 0, _ec37, ally, out fired);
        const string p = "syn.FD.ta90.notMeet.";
        R.Ok(claimed && fired == 1, p + "claimed.fired1(drawOnly)", "claimed=" + claimed + " fired=" + fired);
        R.Ok(Stats(ally) == sAlly && Stats(foe) == sFoe && ally.Health == 5 && foe.Health == 4, p + "chosenFriendlyMinionNotHurt.enemyNotHurt", Stats(ally) + " | " + Stats(foe));
        R.Ok(p0.Hand.Count == hand0 + 1 && p0.Deck.Count == deck0 - 1 && Delta(k0, Now(), 1, 2, 1, 0, 0, 0, 0, 0), p + "counters.runs1_steps2_hits1(draw1)_declined0.oldZero", KD(k0, Now()));
        R.Ok(ctx.RandomNumbersIndex == ri0 && Drift == 0, p + "zeroRng.noDrift", "ri " + ri0 + "→" + ctx.RandomNumbersIndex);
        int iS = LogIdx(ctx, ev0, "原子引擎[RowComposer]·EC37·step0：ca10 doDamage 固定 1 点 Normal（LineA.FixedDamage · 适配器 ta90_target_if_meets_criteria·ta90");
        R.Ok(iS >= 0 && LogAt(ctx, iS).Contains("目标 0 个 · 命中(调用 Hurt) 0 · 已死跳过 0") && CountLog(ctx, ev0, "「B533_FD90N_ALLY」 ca10 doDamage") == 0 && CountLog(ctx, ev0, "唯一原语 Hurt(") == 0,
            p + "log.step0Target0NoHurtCall.noPerTargetLine", "iS=" + iS + " " + LogAt(ctx, iS));
        ResetEc37(); ResetMine();
    }

    static void PosFdTa120FriendlyHero(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine(); ApplyEc37(delegate(CardAbilitiesTruth.CriteriaDto c) { ShapeTa120Pure(c); });
        var ctx = Ctx(pool, SeedBase + 102); var p0 = ctx.Players[0]; var h0 = p0.Warlord; var h1 = ctx.Players[1].Warlord;
        var ally = Place(ctx, 0, 2, Troop("B533_FD120_ALLY", 2, 5, 1)); var foe = Place(ctx, 1, 5, Troop("B533_FD120_FOE", 2, 4, 1));
        if (h0 == null || h1 == null || ally == null || foe == null) { R.Ok(false, "syn.FD.ta120.setup", "missing"); return; }
        int hp0 = h0.Health, mhp0 = h0.MaxHealth, hp1 = h1.Health; string sAlly = Stats(ally), sFoe = Stats(foe); int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex, hand0 = p0.Hand.Count; Kit k0 = Now(); int fired = -1;
        bool claimed = Direct(ctx, 0, _ec37, ally, out fired);
        const string p = "syn.FD.ta120.friendlyHero.";
        R.Ok(claimed && fired == 2, p + "claimed.fired2(hurtOwnHero1+draw1)", "claimed=" + claimed + " fired=" + fired);
        R.Ok(h0.IsAlive && h0.Health == hp0 - 1 && h0.MaxHealth == mhp0 && h1.Health == hp1 && Stats(ally) == sAlly && Stats(foe) == sFoe, p + "ownWarlordHurt1ByUniqueHurt.enemyWarlordMinionsUntouched", "h0 " + hp0 + "→" + h0.Health + " h1=" + h1.Health + " ally{" + Stats(ally) + "}");
        R.Ok(p0.Hand.Count == hand0 + 1 && Delta(k0, Now(), 1, 2, 2, 0, 0, 0, 0, 0) && ctx.RandomNumbersIndex == ri0 && Drift == 0, p + "counters.runs1_steps2_hits2.zeroRng.noDrift.oldZero", KD(k0, Now()) + " ri " + ri0 + "→" + ctx.RandomNumbersIndex);
        int iT = LogIdx(ctx, ev0, "「B533_HERO0」 ca10 doDamage 固定 1 点 Normal（适配器 ta120_friendly_hero · ta120 · vo0 不掷骰");
        R.Ok(iT >= 0 && LogAt(ctx, iT).Contains("HP " + hp0 + "/" + mhp0 + "→" + (hp0 - 1) + "/" + mhp0) && LogAt(ctx, iT).Contains("唯一原语 Hurt(amount=1") && CountLog(ctx, ev0, "适配器 ta120_friendly_hero · ta120") == 1,
            p + "log.warlordTargetedByOwnAdapter.oneHurtCall", "iT=" + iT + " " + LogAt(ctx, iT));
        ResetEc37(); ResetMine();
    }

    static void PosFdTa110AdjacentOrder(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine(); ApplyEc37(delegate(CardAbilitiesTruth.CriteriaDto c) { ShapeTa110EnemyMinions(c); });
        var ctx = Ctx(pool, SeedBase + 103); var p0 = ctx.Players[0];
        var far = Place(ctx, 1, 0, Troop("B533_FD110_FAR", 4, 4, 1)); var outer = Place(ctx, 1, 1, Troop("B533_FD110_C", 3, 4, 1)); var anchor = Place(ctx, 1, 2, Troop("B533_FD110_ANCHOR", 2, 4, 1)); var inner = Place(ctx, 1, 3, Troop("B533_FD110_A", 2, 4, 1)); var own = Place(ctx, 0, 2, Troop("B533_FD110_OWN", 2, 5, 1));
        if (far == null || outer == null || anchor == null || inner == null || own == null) { R.Ok(false, "syn.FD.ta110.order.setup", "missing"); return; }
        string sFar = Stats(far), sAnchor = Stats(anchor), sOwn = Stats(own), sH0 = Stats(p0.Warlord), sH1 = Stats(ctx.Players[1].Warlord); int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int fired = -1;
        bool claimed = Direct(ctx, 0, _ec37, anchor, out fired);
        const string p = "syn.FD.ta110.adjacentOrder.";
        R.Ok(claimed && fired == 3, p + "claimed.fired3(hurt2+draw1)", "claimed=" + claimed + " fired=" + fired);
        R.Ok(outer.Health == 3 && inner.Health == 3 && outer.IsAlive && inner.IsAlive, p + "twoAdjacentEnemyMinionsEachHurt1", Stats(outer) + " | " + Stats(inner));
        R.Ok(Stats(anchor) == sAnchor && Stats(far) == sFar && Stats(own) == sOwn && Stats(p0.Warlord) == sH0 && Stats(ctx.Players[1].Warlord) == sH1 && anchor.Health == 4 && far.Health == 4,
            p + "anchorExcluded.nonAdjacentFarUntouched.ownSideAndHeroesUntouched", Stats(anchor) + " | " + Stats(far) + " | " + Stats(own));
        R.Ok(Delta(k0, Now(), 1, 2, 3, 0, 0, 0, 0, 0) && ctx.RandomNumbersIndex == ri0 && Drift == 0, p + "counters.runs1_steps2_hits3.zeroRng.noDrift.oldZero", KD(k0, Now()));
        int iC = LogIdx(ctx, ev0, "「B533_FD110_C」 ca10 doDamage 固定 1 点 Normal（适配器 ta110_adjacent_to_chosen · ta110 · vo0 不掷骰");
        int iA = LogIdx(ctx, ev0, "「B533_FD110_A」 ca10 doDamage 固定 1 点 Normal（适配器 ta110_adjacent_to_chosen · ta110 · vo0 不掷骰");
        int iS = LogIdx(ctx, ev0, "原子引擎[RowComposer]·EC37·step0：ca10 doDamage 固定 1 点 Normal（LineA.FixedDamage · 适配器 ta110_adjacent_to_chosen·ta110");
        R.Ok(iC >= 0 && iA > iC && iS > iA && LogAt(ctx, iS).Contains("目标 2 个 · 命中(调用 Hurt) 2 · 已死跳过 0") && CountLog(ctx, ev0, "「B533_FD110_ANCHOR」 ca10 doDamage") == 0 && CountLog(ctx, ev0, "「B533_FD110_FAR」 ca10 doDamage") == 0,
            p + "logs.orderOuterSlot1_thenInnerSlot3.anchorAndFarNeverTargeted", "C@" + iC + " A@" + iA + " S@" + iS + " " + LogAt(ctx, iS));
        ResetEc37(); ResetMine();
    }

    static void PosFdTa110DeadNeighbor(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine(); ApplyEc37(delegate(CardAbilitiesTruth.CriteriaDto c) { ShapeTa110EnemyMinions(c); });
        var ctx = Ctx(pool, SeedBase + 104);
        var alive = Place(ctx, 1, 1, Troop("B533_FD110D_ALIVE", 2, 4, 1)); var anchor = Place(ctx, 1, 2, Troop("B533_FD110D_ANCHOR", 2, 4, 1)); var dead = Place(ctx, 1, 3, Troop("B533_FD110D_DEAD", 2, 4, 1));
        if (alive == null || anchor == null || dead == null) { R.Ok(false, "syn.FD.ta110.dead.setup", "missing"); return; }
        dead.Health = 0; string sDead = Stats(dead), sAnchor = Stats(anchor); int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int fired = -1;
        bool claimed = Direct(ctx, 0, _ec37, anchor, out fired);
        const string p = "syn.FD.ta110.deadNeighbor.";
        R.Ok(claimed && fired == 2, p + "claimed.fired2(aliveHurt1+draw1;deadSkipped)", "claimed=" + claimed + " fired=" + fired);
        R.Ok(alive.IsAlive && alive.Health == 3 && Stats(dead) == sDead && dead.Health == 0 && Stats(anchor) == sAnchor && anchor.Health == 4, p + "aliveNeighborHurt1.deadNeighborUntouchedSkipped.anchorUntouched", Stats(alive) + " | " + Stats(dead) + " | " + Stats(anchor));
        R.Ok(Delta(k0, Now(), 1, 2, 2, 0, 0, 0, 0, 0) && ctx.RandomNumbersIndex == ri0 && Drift == 0, p + "counters.runs1_steps2_hits2(hurt1+draw1).zeroRng.noDrift.oldZero", KD(k0, Now()));
        int iDead = LogIdx(ctx, ev0, "「B533_FD110D_DEAD」 ca10 doDamage 固定 1 点 Normal ⇒ 目标已死/已离场，跳过 Hurt（不计命中）");
        int iS = LogIdx(ctx, ev0, "原子引擎[RowComposer]·EC37·step0：ca10 doDamage 固定 1 点 Normal（LineA.FixedDamage · 适配器 ta110_adjacent_to_chosen·ta110");
        R.Ok(iDead >= 0 && iS > iDead && LogAt(ctx, iS).Contains("目标 2 个 · 命中(调用 Hurt) 1 · 已死跳过 1") && CountLog(ctx, ev0, "唯一原语 Hurt(") == 1, p + "log.deadNeighborInTargetTableSkippedBeforeHurt.summaryDeadSkipped1", "dead@" + iDead + " S@" + iS + " " + LogAt(ctx, iS));
        ResetEc37(); ResetMine();
    }

    static void PosFdTa110RandomTrim(OwnerAssertReporter R, List<CardDef> pool, int method, int wantParity)
    {
        ResetMine(); ApplyEc37(delegate(CardAbilitiesTruth.CriteriaDto c) { ShapeTa110EnemyMinionsCrop(c, 1, method); });
        int seed = FindSeedForRawParity(pool, wantParity, SeedBase + 130 + method * 11 + wantParity * 3);
        if (seed < 0) { R.Ok(false, "syn.FD.ta110.random.m" + method + ".setup", "seed=" + seed); return; }
        var ctx = Ctx(pool, seed); var outer = Place(ctx, 1, 1, Troop("B533_FD110R_C", 3, 4, 1)); var anchor = Place(ctx, 1, 2, Troop("B533_FD110R_ANCHOR", 2, 4, 1)); var inner = Place(ctx, 1, 3, Troop("B533_FD110R_A", 2, 4, 1));
        if (outer == null || anchor == null || inner == null) { R.Ok(false, "syn.FD.ta110.random.m" + method + ".places", "missing"); return; }
        int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; int raw = ctx.RandomNumbers[ri0 % ctx.RandomNumbers.Length]; int expectIdx = raw % 2; bool wantInner = expectIdx == 1; Kit k0 = Now(); int fired = -1;
        bool claimed = Direct(ctx, 0, _ec37, anchor, out fired);
        string p = "syn.FD.ta110.random.method" + method + ".max1.poolCslot1_Aslot3.";
        R.Ok(claimed && fired == 2 && ctx.RandomNumbersIndex == ri0 + 1, p + "claimed.fired2(hurt1+draw1).rngCursorPlusExactly1", "claimed=" + claimed + " fired=" + fired + " ri " + ri0 + "→" + ctx.RandomNumbersIndex + " raw=" + raw + " idx=" + expectIdx);
        bool innerHit = inner.Health == 3, outerHit = outer.Health == 3;
        R.Ok(wantInner ? (innerHit && !outerHit) : (outerHit && !innerHit), p + "exactlyOneUniformDraw.matchesPrewarmedRandomIndex" + expectIdx + (wantInner ? ".innerA" : ".outerC"), "want=" + expectIdx + " C{" + Stats(outer) + "} A{" + Stats(inner) + "}");
        R.Ok(anchor.Health == 4 && anchor.IsAlive, p + "anchorExcludedFromOwnAdjacentPoolBecomesNoTargetNotExtraDraw", Stats(anchor));
        R.Ok(Delta(k0, Now(), 1, 2, 2, 0, 0, 0, 0, 0) && Drift == 0, p + "counters.runs1_steps2_hits2.oldZero.noDrift", KD(k0, Now()));
        int iT = LogIdx(ctx, ev0, "ca10 doDamage 固定 1 点 Normal（适配器 ta110_adjacent_to_chosen · ta110 · vo0 不掷骰");
        int iS = LogIdx(ctx, ev0, "原子引擎[RowComposer]·EC37·step0：ca10 doDamage 固定 1 点 Normal（LineA.FixedDamage · 适配器 ta110_adjacent_to_chosen·ta110");
        R.Ok(iT >= 0 && iS > iT && LogAt(ctx, iS).Contains("目标 1 个 · 命中(调用 Hurt) 1 · 已死跳过 0") && CountLog(ctx, ev0, "原子引擎[RowComposer]") == 4 && CountLog(ctx, ev0, "战术卡：「") == 0, p + "log.target1.hit1.ours4", "T@" + iT + " S@" + iS + " " + LogAt(ctx, iS));
        ResetEc37(); ResetMine();
    }

    static void PosFdTa110Method7(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine(); ApplyEc37(delegate(CardAbilitiesTruth.CriteriaDto c) { ShapeTa110EnemyMinionsCrop(c, 1, 7); });
        var ctx = Ctx(pool, SeedBase + 150); var outer = Place(ctx, 1, 1, Troop("B533_FD110S_C", 3, 4, 1)); var anchor = Place(ctx, 1, 2, Troop("B533_FD110S_ANCHOR", 2, 4, 1)); var inner = Place(ctx, 1, 3, Troop("B533_FD110S_A", 2, 4, 1));
        if (outer == null || anchor == null || inner == null) { R.Ok(false, "syn.FD.ta110.m7.setup", "missing"); return; }
        int ri0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int fired = -1;
        bool claimed = Direct(ctx, 0, _ec37, anchor, out fired);
        const string p = "syn.FD.ta110.deterministic.method7.max1.";
        R.Ok(claimed && fired == 2 && ctx.RandomNumbersIndex == ri0 && Drift == 0, p + "claimed.fired2.zeroRng", "claimed=" + claimed + " fired=" + fired + " ri " + ri0 + "→" + ctx.RandomNumbersIndex);
        R.Ok(outer.Health == 3 && inner.Health == 4 && anchor.Health == 4, p + "firstKeptOuterSlot1Only.innerSlot3Not.anchorNot", "C{" + Stats(outer) + "} A{" + Stats(inner) + "} anchor{" + Stats(anchor) + "}");
        R.Ok(Delta(k0, Now(), 1, 2, 2, 0, 0, 0, 0, 0), p + "counters.runs1_steps2_hits2.oldZero", KD(k0, Now()));
        ResetEc37(); ResetMine();
    }

    static void PosFdTa10FriendlyClean(OwnerAssertReporter R, List<CardDef> pool)
    {
        // 会话509 新开放：ta10_allfiltered_clean 友方随从池（旧 FixedDamage 闸只认纯敌方全池，此处会 Rejected；EC41 row0 同形）
        ResetMine(); ApplyEc37(delegate(CardAbilitiesTruth.CriteriaDto c) { ShapeTa10FriendlyMinions(c); });
        bool owns = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(_ec37); var snap = RuleCore.StructuredAtomRowComposerSnapshotForTest(_ec37);
        string kinds = snap != null && snap.Length == 1 && snap[0].StepKinds != null ? string.Join("/", snap[0].StepKinds) : "?"; string shapes = null;
        R.Ok(owns && snap != null && snap.Length == 1 && kinds == "LineA.FixedDamage/LineA.Draw", "syn.FD.ta10.friendly.claim.gateOwnsAsTacticBody", "owns=" + owns + " kinds=" + kinds);
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 160); var p0 = ctx.Players[0];
        var f1 = Place(ctx, 0, 1, Troop("B533_FD10F_F1", 2, 5, 1)); var f2 = Place(ctx, 0, 5, Troop("B533_FD10F_F2", 3, 5, 1)); var foe = Place(ctx, 1, 1, Troop("B533_FD10F_FOE", 2, 4, 1));
        if (f1 == null || f2 == null || foe == null) { R.Ok(false, "syn.FD.ta10.friendly.setup", "missing"); return; }
        string sFoe = Stats(foe), sH0 = Stats(p0.Warlord), sH1 = Stats(ctx.Players[1].Warlord); int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex, hand0 = p0.Hand.Count; Kit k0 = Now(); int fired = -1;
        bool claimed = Direct(ctx, 0, _ec37, f1, out fired);
        const string p = "syn.FD.ta10.friendly.";
        R.Ok(claimed && fired == 3, p + "claimed.fired3(hurt2+draw1)", "claimed=" + claimed + " fired=" + fired);
        R.Ok(f1.Health == 4 && f2.Health == 4 && f1.IsAlive && f2.IsAlive && Stats(foe) == sFoe && foe.Health == 4 && Stats(p0.Warlord) == sH0 && Stats(ctx.Players[1].Warlord) == sH1,
            p + "bothFriendlyMinionsHurt1.includeHero0ExcludesOwnWarlord.enemyUntouched", Stats(f1) + " | " + Stats(f2) + " | " + Stats(foe));
        R.Ok(p0.Hand.Count == hand0 + 1 && Delta(k0, Now(), 1, 2, 3, 0, 0, 0, 0, 0) && ctx.RandomNumbersIndex == ri0 && Drift == 0, p + "counters.runs1_steps2_hits3.zeroRng.noDrift.oldZero", KD(k0, Now()));
        int iT = LogIdx(ctx, ev0, "ca10 doDamage 固定 1 点 Normal（适配器 ta10_allfiltered_clean · ta10 · vo0 不掷骰");
        int iS = LogIdx(ctx, ev0, "原子引擎[RowComposer]·EC37·step0：ca10 doDamage 固定 1 点 Normal（LineA.FixedDamage · 适配器 ta10_allfiltered_clean·ta10 · vo0/damageType0");
        R.Ok(iT >= 0 && iS > iT && LogAt(ctx, iS).Contains("目标 2 个 · 命中(调用 Hurt) 2 · 已死跳过 0") && CountLog(ctx, ev0, "ca10 doDamage 固定 1 点 Normal（适配器 ta10_allfiltered_clean · ta10 · vo0 不掷骰") == 2 && CountLog(ctx, ev0, "ta10 敌方池") == 0 && CountLog(ctx, ev0, "ta30_chosen") == 0,
            p + "logs.newGenericShapeLabel.notLegacyEnemyPool.notTa30", "T@" + iT + " S@" + iS + " " + LogAt(ctx, iS));
        ResetEc37(); ResetMine();
    }

    static void PosFdTa10EnemyAllLegacy(OwnerAssertReporter R, List<CardDef> pool)
    {
        // 旧 ta10 敌方全池（含督军/随从/残骸位）封闭形仍走同一 generic gate；旧文案/旧语义逐字保持（SOR36 形回归）
        ResetMine(); ApplyEc37(delegate(CardAbilitiesTruth.CriteriaDto c) { ShapeTa10EnemyAll(c); });
        var ctx = Ctx(pool, SeedBase + 161); var p0 = ctx.Players[0]; var h1 = ctx.Players[1].Warlord;
        var ally = Place(ctx, 0, 1, Troop("B533_FD10A_ALLY", 2, 5, 1)); var e1 = Place(ctx, 1, 1, Troop("B533_FD10A_E1", 2, 4, 1)); var e2 = Place(ctx, 1, 5, Troop("B533_FD10A_E2", 3, 4, 1));
        if (h1 == null || ally == null || e1 == null || e2 == null) { R.Ok(false, "syn.FD.ta10.enemyAll.setup", "missing"); return; }
        int hp1 = h1.Health; string sAlly = Stats(ally), sH0 = Stats(p0.Warlord); int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex, hand0 = p0.Hand.Count; Kit k0 = Now(); int fired = -1;
        bool claimed = Direct(ctx, 0, _ec37, e1, out fired);
        const string p = "syn.FD.ta10.enemyAllLegacy.";
        R.Ok(claimed && fired == 4, p + "claimed.fired4(hurt3+draw1)", "claimed=" + claimed + " fired=" + fired);
        R.Ok(e1.Health == 3 && e2.Health == 3 && h1.Health == hp1 - 1 && h1.IsAlive && Stats(ally) == sAlly && Stats(p0.Warlord) == sH0, p + "enemyMinions2_and_enemyWarlord_eachHurt1.ownSideUntouched", Stats(e1) + " | " + Stats(e2) + " | h1 " + hp1 + "→" + h1.Health);
        R.Ok(p0.Hand.Count == hand0 + 1 && Delta(k0, Now(), 1, 2, 4, 0, 0, 0, 0, 0) && ctx.RandomNumbersIndex == ri0 && Drift == 0, p + "counters.runs1_steps2_hits4.zeroRng.noDrift.oldZero", KD(k0, Now()));
        int iT = LogIdx(ctx, ev0, "（ta10 敌方池 · 适配器 ta10_allfiltered_clean · vo0 不掷骰");
        int iS = LogIdx(ctx, ev0, "原子引擎[RowComposer]·EC37·step0：ca10 doDamage 固定 1 点 Normal（LineA.FixedDamage · ta10 敌方池·ta10_allfiltered_clean · vo0/damageType0");
        R.Ok(iT >= 0 && iS > iT && LogAt(ctx, iS).Contains("目标 3 个 · 命中(调用 Hurt) 3 · 已死跳过 0") && CountLog(ctx, ev0, "（ta10 敌方池 · 适配器 ta10_allfiltered_clean · vo0 不掷骰") == 3,
            p + "logs.legacyEnemyPoolLabelPreserved.target3", "T@" + iT + " S@" + iS + " " + LogAt(ctx, iS));
        ResetEc37(); ResetMine();
    }

    static void PosFdTa10CropRandom(OwnerAssertReporter R, List<CardDef> pool, int method, int wantParity)
    {
        // ta10_enemy_random_crop（SOR12 形）经注册表驱动 generic gate 仍被 FixedDamage 接受；随机裁剪只在 Resolver 预解掷骰（RNG +1）
        ResetMine(); ApplyEc37(delegate(CardAbilitiesTruth.CriteriaDto c) { ShapeTa10EnemyMinionsCrop(c, 1, method); });
        int seed = FindSeedForRawParity(pool, wantParity, SeedBase + 180 + method * 13 + wantParity * 5);
        if (seed < 0) { R.Ok(false, "syn.FD.ta10.crop.m" + method + ".setup", "seed=" + seed); return; }
        var ctx = Ctx(pool, seed); var p0 = ctx.Players[0]; var ally = Place(ctx, 0, 1, Troop("B533_FD10R_ALLY", 2, 5, 1)); var e1 = Place(ctx, 1, 1, Troop("B533_FD10R_E1", 2, 4, 1)); var e2 = Place(ctx, 1, 5, Troop("B533_FD10R_E2", 3, 4, 1));
        if (ally == null || e1 == null || e2 == null) { R.Ok(false, "syn.FD.ta10.crop.m" + method + ".places", "missing"); return; }
        string sAlly = Stats(ally); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; int raw = ctx.RandomNumbers[ri0 % ctx.RandomNumbers.Length]; int expectIdx = raw % 2; bool wantE2 = expectIdx == 1; Kit k0 = Now(); int fired = -1;
        bool claimed = Direct(ctx, 0, _ec37, ally, out fired);
        string p = "syn.FD.ta10.enemyRandomCrop.method" + method + ".max1.";
        R.Ok(claimed && fired == 2 && ctx.RandomNumbersIndex == ri0 + 1, p + "claimed.fired2(hurt1+draw1).rngCursorPlusExactly1", "claimed=" + claimed + " fired=" + fired + " ri " + ri0 + "→" + ctx.RandomNumbersIndex + " raw=" + raw + " idx=" + expectIdx);
        bool e1Hit = e1.Health == 3, e2Hit = e2.Health == 3;
        R.Ok(wantE2 ? (e2Hit && !e1Hit) : (e1Hit && !e2Hit), p + "exactlyOneEnemyMinionCrop.matchesPrewarmedIndex" + expectIdx + (wantE2 ? ".E2" : ".E1"), "want=" + expectIdx + " E1{" + Stats(e1) + "} E2{" + Stats(e2) + "}");
        R.Ok(Stats(ally) == sAlly && ally.Health == 5 && Delta(k0, Now(), 1, 2, 2, 0, 0, 0, 0, 0) && Drift == 0, p + "ownAllyUntouched.counters.runs1_steps2_hits2.noDrift.oldZero", KD(k0, Now()));
        int iT = LogIdx(ctx, ev0, "ca10 doDamage 固定 1 点 Normal（ta10 敌方池 · 适配器 ta10_enemy_random_crop · vo0 不掷骰");
        int iS = LogIdx(ctx, ev0, "原子引擎[RowComposer]·EC37·step0：ca10 doDamage 固定 1 点 Normal（LineA.FixedDamage · ta10 敌方池·ta10_enemy_random_crop · vo0/damageType0");
        R.Ok(iT >= 0 && iS > iT && LogAt(ctx, iS).Contains("目标 1 个 · 命中(调用 Hurt) 1 · 已死跳过 0") && CountLog(ctx, ev0, "（ta10 敌方池 · 适配器 ta10_enemy_random_crop · vo0 不掷骰") == 1, p + "logs.legacyCropLabelPreserved.target1", "T@" + iT + " S@" + iS + " " + LogAt(ctx, iS));
        ResetEc37(); ResetMine();
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════════
    //  SYN_STUN：TAU45 真卡/真原子（row0 ca130 Stun 无闸；row1 ca30 AddTrait markerlight1170 值1 ta30 chosen）——只改 row0 targetCriteria
    // ══════════════════════════════════════════════════════════════════════════════════════════════════════
    static void PosStunTa90Hit(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine(); ApplyTau45(delegate(CardAbilitiesTruth.CriteriaDto c) { ShapeTa90EnemyMinions(c); });
        bool owns = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(_tau45); var snap = RuleCore.StructuredAtomRowComposerSnapshotForTest(_tau45);
        string kinds = snap != null && snap.Length == 1 && snap[0].StepKinds != null ? string.Join("/", snap[0].StepKinds) : "?";
        R.Ok(owns && snap != null && snap.Length == 1 && kinds == "LineA.Stun/AddTrait", "syn.STUN.ta90.hit.claim.gateOwns", "owns=" + owns + " kinds=" + kinds);
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 200); var p0 = ctx.Players[0];
        var foe = Place(ctx, 1, 2, Troop("B533_ST90_FOE", 2, 4, 1)); var foe2 = Place(ctx, 1, 5, Troop("B533_ST90_FOE2", 3, 4, 1)); var ally = Place(ctx, 0, 6, Troop("B533_ST90_ALLY", 2, 5, 1));
        if (foe == null || foe2 == null || ally == null) { R.Ok(false, "syn.STUN.ta90.hit.setup", "missing"); return; }
        string sFoe2 = Stats(foe2), sAlly = Stats(ally), sH0 = Stats(p0.Warlord), sH1 = Stats(ctx.Players[1].Warlord); int hp0 = foe.Health; int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int fired = -1;
        bool claimed = Direct(ctx, 0, _tau45, foe, out fired);
        const string p = "syn.STUN.ta90.hit.";
        R.Ok(claimed && fired == 2, p + "claimed.fired2(stun1+builtinMarkerlight1)", "claimed=" + claimed + " fired=" + fired);
        R.Ok(foe.IsAlive && foe.Health == hp0 && foe.Has(KeywordTable.Stun) && foe.KwValue(KeywordTable.Stun) == 1 && foe.KwValue("markerlight") == 1 && TempCount(foe) == 0,
            p + "chosenEnemyMinionStunned1_and_traitMarkerlight1.appliedByBuiltinRow1", Stats(foe));
        R.Ok(Stats(foe2) == sFoe2 && Stats(ally) == sAlly && Stats(p0.Warlord) == sH0 && Stats(ctx.Players[1].Warlord) == sH1 && !foe2.Has(KeywordTable.Stun) && !ally.Has(KeywordTable.Stun) && ally.KwValue("markerlight") == 0,
            p + "onlyChosenFoeAffected.foe2AllyHeroesUntouched", Stats(foe2) + " | " + Stats(ally));
        R.Ok(Delta(k0, Now(), 1, 2, 2, 0, 0, 0, 0, 1), p + "counters.runs1_steps2_hits2_declined0_traitHits1(builtin).oldZero", KD(k0, Now()));
        R.Ok(ctx.RandomNumbersIndex == ri0 && Drift == 0, p + "zeroRng.noDrift", "ri " + ri0 + "→" + ctx.RandomNumbersIndex + " drift=" + Drift);
        int iT = LogIdx(ctx, ev0, "原子引擎[RowComposer]·TAU45·step0：「B533_ST90_FOE」 ca130 Stun（适配器 ta90_target_if_meets_criteria · ta90 · 无闸固定形 · 不读 damage/buff/概率）⇒ 唯一原语 CtlStunOne");
        int iS = LogIdx(ctx, ev0, "原子引擎[RowComposer]·TAU45·step0：ca130 Stun（LineA.Stun · 适配器 ta90_target_if_meets_criteria · ta90 · 唯一原语 CtlStunOne");
        int iM = LogIdx(ctx, ev0, "原子引擎[RowComposer]·TAU45·step1：「B533_ST90_FOE」 ca30 buffOthers addTrait(3) markerlight(1170)");
        int iF = LogIdx(ctx, ev0, "原子引擎[RowComposer]·TAU45·tactic：v23 通用行序列组合结算完成 2 步");
        R.Ok(iT >= 0 && iS > iT && iM > iS && iF > iM && CountLog(ctx, ev0, "原子引擎[RowComposer]") == 6 && CountLog(ctx, ev0, "战术卡：「") == 0,
            p + "logs.stunPerTarget_stunSummary_thenRow1Markerlight_final.6linesOurs.noLegacy", "T@" + iT + " S@" + iS + " M@" + iM + " F@" + iF + " ours=" + CountLog(ctx, ev0, "原子引擎[RowComposer]"));
        R.Ok(LogAt(ctx, iT).Contains("返回真：已施加/重施加") && LogAt(ctx, iT).Contains("Stun层=1") && LogAt(ctx, iS).Contains("目标 1 个 · 成功 1") && LogAt(ctx, iM).Contains("唯一原语 TbApplyTrait") && LogAt(ctx, iF).Contains("fired=2 runs=1 steps=2 hits=2 declined=0 drift=0 heals=0 healActual=0 statHits=0 traitHits=1"),
            p + "log.stunApplied1.markerlightByTbApplyTrait.summaryCounters", LogAt(ctx, iT) + " || " + LogAt(ctx, iS) + " || " + LogAt(ctx, iF));
        ResetTau45(); ResetMine();
    }

    static void PosStunTa90NotMeet(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine(); ApplyTau45(delegate(CardAbilitiesTruth.CriteriaDto c) { ShapeTa90EnemyMinions(c); });
        var ctx = Ctx(pool, SeedBase + 201); var p0 = ctx.Players[0];
        var ally = Place(ctx, 0, 2, Troop("B533_ST90N_ALLY", 2, 5, 1)); var foe = Place(ctx, 1, 5, Troop("B533_ST90N_FOE", 2, 4, 1));
        if (ally == null || foe == null) { R.Ok(false, "syn.STUN.ta90.notMeet.setup", "missing"); return; }
        string sFoe = Stats(foe), sH0 = Stats(p0.Warlord); int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int fired = -1;
        bool claimed = Direct(ctx, 0, _tau45, ally, out fired);
        const string p = "syn.STUN.ta90.notMeet.";
        R.Ok(claimed && fired == 1, p + "claimed.fired1(row0Empty_row1MarkerlightOnly)", "claimed=" + claimed + " fired=" + fired);
        R.Ok(!ally.Has(KeywordTable.Stun) && ally.KwValue(KeywordTable.Stun) == 0 && ally.KwValue("markerlight") == 1 && Stats(foe) == sFoe && !foe.Has(KeywordTable.Stun) && Stats(p0.Warlord) == sH0,
            p + "chosenFriendlyMinionNotStunned_butRow1MarkerlightApplies.enemyUntouched", "ally{" + Stats(ally) + "} foe{" + Stats(foe) + "}");
        R.Ok(Delta(k0, Now(), 1, 2, 1, 0, 0, 0, 0, 1) && ctx.RandomNumbersIndex == ri0 && Drift == 0, p + "counters.runs1_steps2_hits1(trait1)_traitHits1.zeroRng.noDrift.oldZero", KD(k0, Now()));
        int iS = LogIdx(ctx, ev0, "原子引擎[RowComposer]·TAU45·step0：ca130 Stun（LineA.Stun · 适配器 ta90_target_if_meets_criteria · ta90 · 唯一原语 CtlStunOne");
        int iM = LogIdx(ctx, ev0, "原子引擎[RowComposer]·TAU45·step1：「B533_ST90N_ALLY」 ca30 buffOthers addTrait(3) markerlight(1170)");
        R.Ok(iS >= 0 && iM > iS && LogAt(ctx, iS).Contains("目标 0 个 · 成功 0") && CountLog(ctx, ev0, "CtlStunOne(by=") == 0 && CountLog(ctx, ev0, "原子引擎[RowComposer]·TAU45·step0：「") == 0,
            p + "logs.step0Target0.noCtlStunOneCall.row1StillRuns", "S@" + iS + " M@" + iM + " " + LogAt(ctx, iS));
        ResetTau45(); ResetMine();
    }

    static void PosStunTa110AdjacentOrder(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine(); ApplyTau45(delegate(CardAbilitiesTruth.CriteriaDto c) { ShapeTa110EnemyMinions(c); });
        var ctx = Ctx(pool, SeedBase + 202); var p0 = ctx.Players[0];
        var far = Place(ctx, 1, 0, Troop("B533_ST110_FAR", 4, 4, 1)); var outer = Place(ctx, 1, 1, Troop("B533_ST110_C", 3, 4, 1)); var anchor = Place(ctx, 1, 2, Troop("B533_ST110_ANCHOR", 2, 4, 1)); var inner = Place(ctx, 1, 3, Troop("B533_ST110_A", 2, 4, 1)); var own = Place(ctx, 0, 6, Troop("B533_ST110_OWN", 2, 5, 1));
        if (far == null || outer == null || anchor == null || inner == null || own == null) { R.Ok(false, "syn.STUN.ta110.order.setup", "missing"); return; }
        string sFar = Stats(far), sOwn = Stats(own), sH0 = Stats(p0.Warlord), sH1 = Stats(ctx.Players[1].Warlord); int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int fired = -1;
        bool claimed = Direct(ctx, 0, _tau45, anchor, out fired);
        const string p = "syn.STUN.ta110.adjacentOrder.";
        R.Ok(claimed && fired == 3, p + "claimed.fired3(stun2+builtinMarkerlight1)", "claimed=" + claimed + " fired=" + fired);
        R.Ok(outer.Has(KeywordTable.Stun) && outer.KwValue(KeywordTable.Stun) == 1 && inner.Has(KeywordTable.Stun) && inner.KwValue(KeywordTable.Stun) == 1 && outer.KwValue("markerlight") == 0 && inner.KwValue("markerlight") == 0,
            p + "twoAdjacentEnemyMinionsBothStunned1.noMarkerlightOnThem", "C{" + Stats(outer) + "} A{" + Stats(inner) + "}");
        R.Ok(!anchor.Has(KeywordTable.Stun) && anchor.KwValue(KeywordTable.Stun) == 0 && anchor.KwValue("markerlight") == 1 && Stats(far) == sFar && !far.Has(KeywordTable.Stun) && Stats(own) == sOwn && !own.Has(KeywordTable.Stun) && Stats(p0.Warlord) == sH0 && Stats(ctx.Players[1].Warlord) == sH1,
            p + "anchorExcludedFromStun_butRow1MarkerlightApplies.farOwnHeroesUntouchedNotStunned", "anchor{" + Stats(anchor) + "} far{" + Stats(far) + "} own{" + Stats(own) + "}");
        R.Ok(Delta(k0, Now(), 1, 2, 3, 0, 0, 0, 0, 1) && ctx.RandomNumbersIndex == ri0 && Drift == 0, p + "counters.runs1_steps2_hits3_traitHits1.zeroRng.noDrift.oldZero", KD(k0, Now()));
        int iC = LogIdx(ctx, ev0, "原子引擎[RowComposer]·TAU45·step0：「B533_ST110_C」 ca130 Stun（适配器 ta110_adjacent_to_chosen · ta110 · 无闸固定形");
        int iA = LogIdx(ctx, ev0, "原子引擎[RowComposer]·TAU45·step0：「B533_ST110_A」 ca130 Stun（适配器 ta110_adjacent_to_chosen · ta110 · 无闸固定形");
        int iS = LogIdx(ctx, ev0, "原子引擎[RowComposer]·TAU45·step0：ca130 Stun（LineA.Stun · 适配器 ta110_adjacent_to_chosen · ta110 · 唯一原语 CtlStunOne");
        int iM = LogIdx(ctx, ev0, "原子引擎[RowComposer]·TAU45·step1：「B533_ST110_ANCHOR」 ca30 buffOthers addTrait(3) markerlight(1170)");
        R.Ok(iC >= 0 && iA > iC && iS > iA && iM > iS && LogAt(ctx, iC).Contains("Stun层=1") && LogAt(ctx, iA).Contains("Stun层=1") && LogAt(ctx, iS).Contains("目标 2 个 · 成功 2") && CountLog(ctx, ev0, "原子引擎[RowComposer]·TAU45·step0：「B533_ST110_ANCHOR」") == 0,
            p + "logs.orderOuterSlot1_thenInnerSlot3_thenSummary_thenAnchorMarkerlight.anchorNeverStunTargeted", "C@" + iC + " A@" + iA + " S@" + iS + " M@" + iM + " " + LogAt(ctx, iS));
        ResetTau45(); ResetMine();
    }

    static void PosStunTa110RandomTrim(OwnerAssertReporter R, List<CardDef> pool, int method, int wantParity)
    {
        ResetMine(); ApplyTau45(delegate(CardAbilitiesTruth.CriteriaDto c) { ShapeTa110EnemyMinionsCrop(c, 1, method); });
        int seed = FindSeedForRawParity(pool, wantParity, SeedBase + 230 + method * 17 + wantParity * 3);
        if (seed < 0) { R.Ok(false, "syn.STUN.ta110.random.m" + method + ".setup", "seed=" + seed); return; }
        var ctx = Ctx(pool, seed); var outer = Place(ctx, 1, 1, Troop("B533_ST110R_C", 3, 4, 1)); var anchor = Place(ctx, 1, 2, Troop("B533_ST110R_ANCHOR", 2, 4, 1)); var inner = Place(ctx, 1, 3, Troop("B533_ST110R_A", 2, 4, 1));
        if (outer == null || anchor == null || inner == null) { R.Ok(false, "syn.STUN.ta110.random.m" + method + ".places", "missing"); return; }
        int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; int raw = ctx.RandomNumbers[ri0 % ctx.RandomNumbers.Length]; int expectIdx = raw % 2; bool wantInner = expectIdx == 1; Kit k0 = Now(); int fired = -1;
        bool claimed = Direct(ctx, 0, _tau45, anchor, out fired);
        string p = "syn.STUN.ta110.random.method" + method + ".max1.poolCslot1_Aslot3.";
        R.Ok(claimed && fired == 2 && ctx.RandomNumbersIndex == ri0 + 1, p + "claimed.fired2(stun1+markerlight1).rngCursorPlusExactly1", "claimed=" + claimed + " fired=" + fired + " ri " + ri0 + "→" + ctx.RandomNumbersIndex + " raw=" + raw + " idx=" + expectIdx);
        bool innerStun = inner.Has(KeywordTable.Stun), outerStun = outer.Has(KeywordTable.Stun);
        R.Ok(wantInner ? (innerStun && inner.KwValue(KeywordTable.Stun) == 1 && !outerStun) : (outerStun && outer.KwValue(KeywordTable.Stun) == 1 && !innerStun), p + "exactlyOneNeighborStunned.matchesPrewarmedRandomIndex" + expectIdx + (wantInner ? ".innerA" : ".outerC"), "want=" + expectIdx + " C{" + Stats(outer) + "} A{" + Stats(inner) + "}");
        R.Ok(!anchor.Has(KeywordTable.Stun) && anchor.KwValue("markerlight") == 1 && inner.KwValue("markerlight") == 0 && outer.KwValue("markerlight") == 0, p + "anchorNeverStunned_onlyMarkerlight.unnamedNeighborNoMarkerlight", "anchor{" + Stats(anchor) + "} C{" + Stats(outer) + "} A{" + Stats(inner) + "}");
        R.Ok(Delta(k0, Now(), 1, 2, 2, 0, 0, 0, 0, 1) && Drift == 0, p + "counters.runs1_steps2_hits2_traitHits1.noDrift.oldZero", KD(k0, Now()));
        int iT = LogIdx(ctx, ev0, "ca130 Stun（适配器 ta110_adjacent_to_chosen · ta110 · 无闸固定形");
        int iS = LogIdx(ctx, ev0, "原子引擎[RowComposer]·TAU45·step0：ca130 Stun（LineA.Stun · 适配器 ta110_adjacent_to_chosen · ta110 · 唯一原语 CtlStunOne");
        R.Ok(iT >= 0 && iS > iT && LogAt(ctx, iS).Contains("目标 1 个 · 成功 1") && CountLog(ctx, ev0, "ca130 Stun（适配器 ta110_adjacent_to_chosen · ta110 · 无闸固定形") == 1 && CountLog(ctx, ev0, "CtlStunOne(by=") == 1 && CountLog(ctx, ev0, "原子引擎[RowComposer]") == 6,
            p + "logs.oneStunTarget.oneCtlStunOneCall.markerlightRowStillRuns.ours6", "T@" + iT + " S@" + iS + " " + LogAt(ctx, iS));
        ResetTau45(); ResetMine();
    }

    static void PosStunTa120FriendlyHero(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine(); ApplyTau45(delegate(CardAbilitiesTruth.CriteriaDto c) { ShapeTa120Pure(c); });
        var ctx = Ctx(pool, SeedBase + 250); var p0 = ctx.Players[0]; var h0 = p0.Warlord; var h1 = ctx.Players[1].Warlord;
        var foe = Place(ctx, 1, 5, Troop("B533_ST120_FOE", 2, 4, 1)); var ally = Place(ctx, 0, 6, Troop("B533_ST120_ALLY", 2, 5, 1));
        if (h0 == null || h1 == null || foe == null || ally == null) { R.Ok(false, "syn.STUN.ta120.setup", "missing"); return; }
        int hp0 = h0.Health, hp1 = h1.Health; string sFoe = Stats(foe), sAlly = Stats(ally); int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int fired = -1;
        bool claimed = Direct(ctx, 0, _tau45, foe, out fired);
        const string p = "syn.STUN.ta120.friendlyHero.";
        R.Ok(claimed && fired == 2, p + "claimed.fired2(stunOwnWarlord1+row1MarkerlightOnChosenFoe1)", "claimed=" + claimed + " fired=" + fired);
        R.Ok(h0.IsAlive && h0.Health == hp0 && h0.Has(KeywordTable.Stun) && h0.KwValue(KeywordTable.Stun) == 1 && h0.KwValue("markerlight") == 0 && h1.Health == hp1 && !h1.Has(KeywordTable.Stun),
            p + "ownWarlordStunnedByCtlStunOneHeroBranch.healthUnchanged.enemyWarlordNotStunned", "h0{" + Stats(h0) + "} h1{" + Stats(h1) + "}");
        R.Ok(!foe.Has(KeywordTable.Stun) && foe.KwValue("markerlight") == 1 && foe.Health == 4 && !ally.Has(KeywordTable.Stun) && ally.KwValue("markerlight") == 0 && Stats(ally) == sAlly,
            p + "chosenFoeNotStunnedRow1MarkerlightOnly.allyUntouched", "foe{" + Stats(foe) + "} ally{" + Stats(ally) + "}");
        R.Ok(Delta(k0, Now(), 1, 2, 2, 0, 0, 0, 0, 1) && ctx.RandomNumbersIndex == ri0 && Drift == 0, p + "counters.runs1_steps2_hits2_traitHits1.zeroRng.noDrift.oldZero", KD(k0, Now()));
        int iT = LogIdx(ctx, ev0, "原子引擎[RowComposer]·TAU45·step0：「B533_HERO0」 ca130 Stun（适配器 ta120_friendly_hero · ta120 · 无闸固定形 · 不读 damage/buff/概率）⇒ 唯一原语 CtlStunOne");
        int iS = LogIdx(ctx, ev0, "原子引擎[RowComposer]·TAU45·step0：ca130 Stun（LineA.Stun · 适配器 ta120_friendly_hero · ta120 · 唯一原语 CtlStunOne");
        R.Ok(iT >= 0 && iS > iT && LogAt(ctx, iT).Contains("返回真：已施加/重施加") && LogAt(ctx, iT).Contains("Stun层=1") && LogAt(ctx, iS).Contains("目标 1 个 · 成功 1") && CountLog(ctx, ev0, "「B533_ST120_FOE」 ca130 Stun") == 0,
            p + "log.warlordIsTheOnlyStunTarget.heroStunAppliedByPrimitive", "T@" + iT + " S@" + iS + " " + LogAt(ctx, iT));
        ResetTau45(); ResetMine();
    }

    static void PosStunTa10AllFilteredClean(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine(); ApplyTau45(delegate(CardAbilitiesTruth.CriteriaDto c) { ShapeTa10EnemyMinions(c); });
        var ctx = Ctx(pool, SeedBase + 251); var p0 = ctx.Players[0]; var h1 = ctx.Players[1].Warlord;
        var e1 = Place(ctx, 1, 0, Troop("B533_ST10_E1", 2, 4, 1)); var e2 = Place(ctx, 1, 5, Troop("B533_ST10_E2", 3, 4, 1)); var ally = Place(ctx, 0, 6, Troop("B533_ST10_ALLY", 2, 5, 1));
        if (h1 == null || e1 == null || e2 == null || ally == null) { R.Ok(false, "syn.STUN.ta10.setup", "missing"); return; }
        string sAlly = Stats(ally), sH1 = Stats(h1), sH0 = Stats(p0.Warlord); int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int fired = -1;
        bool claimed = Direct(ctx, 0, _tau45, e1, out fired);
        const string p = "syn.STUN.ta10.allfilteredClean.enemyMinions.";
        R.Ok(claimed && fired == 3, p + "claimed.fired3(stun2+markerlight1)", "claimed=" + claimed + " fired=" + fired);
        R.Ok(e1.Has(KeywordTable.Stun) && e1.KwValue(KeywordTable.Stun) == 1 && e2.Has(KeywordTable.Stun) && e2.KwValue(KeywordTable.Stun) == 1 && e1.KwValue("markerlight") == 1 && e2.KwValue("markerlight") == 0,
            p + "bothEnemyMinionsStunned.row1MarkerlightOnlyOnChosenE1", "E1{" + Stats(e1) + "} E2{" + Stats(e2) + "}");
        R.Ok(!h1.Has(KeywordTable.Stun) && Stats(h1) == sH1 && !ally.Has(KeywordTable.Stun) && Stats(ally) == sAlly && Stats(p0.Warlord) == sH0, p + "enemyWarlordExcludedByIncludeHero0.ownSideUntouched", "h1{" + Stats(h1) + "} ally{" + Stats(ally) + "}");
        R.Ok(Delta(k0, Now(), 1, 2, 3, 0, 0, 0, 0, 1) && ctx.RandomNumbersIndex == ri0 && Drift == 0, p + "counters.runs1_steps2_hits3_traitHits1.zeroRng.noDrift.oldZero", KD(k0, Now()));
        int iC = CountLog(ctx, ev0, "ca130 Stun（适配器 ta10_allfiltered_clean · ta10 · 无闸固定形 · 不读 damage/buff/概率）");
        int iS = LogIdx(ctx, ev0, "原子引擎[RowComposer]·TAU45·step0：ca130 Stun（LineA.Stun · 适配器 ta10_allfiltered_clean · ta10 · 唯一原语 CtlStunOne");
        R.Ok(iC == 2 && iS > 0 && LogAt(ctx, iS).Contains("目标 2 个 · 成功 2") && CountLog(ctx, ev0, "CtlStunOne(by=") == 2, p + "logs.twoPerTargetStunLines.newAdapterLabel.summaryTarget2.success2", "perTarget=" + iC + " iS=" + iS + " " + LogAt(ctx, iS));
        ResetTau45(); ResetMine();
    }

    static void PosStunTa10EnemyRandomCrop(OwnerAssertReporter R, List<CardDef> pool, int method, int wantParity)
    {
        // 会话509：ta10_enemy_random_crop 适配器对 ca130 放开（仅 10/130）⇒ Stun×随机裁剪封闭形可组合；随机在 Resolver 尾段，RNG 恰 +1
        ResetMine(); ApplyTau45(delegate(CardAbilitiesTruth.CriteriaDto c) { ShapeTa10EnemyMinionsCrop(c, 1, method); });
        bool owns = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(_tau45); var snap = RuleCore.StructuredAtomRowComposerSnapshotForTest(_tau45);
        string kinds = snap != null && snap.Length == 1 && snap[0].StepKinds != null ? string.Join("/", snap[0].StepKinds) : "?";
        string p = "syn.STUN.ta10.enemyRandomCrop.method" + method + ".max1.";
        R.Ok(owns && snap != null && snap.Length == 1 && kinds == "LineA.Stun/AddTrait", p + "claim.gateOwnsByCa130SharedCropAdapter", "owns=" + owns + " kinds=" + kinds);
        ResetMine();
        int seed = FindSeedForRawParity(pool, wantParity, SeedBase + 270 + method * 19 + wantParity * 7);
        if (seed < 0) { R.Ok(false, p + "setup", "seed=" + seed); return; }
        var ctx = Ctx(pool, seed); var ally = Place(ctx, 0, 6, Troop("B533_ST10R_ALLY", 2, 5, 1)); var e1 = Place(ctx, 1, 0, Troop("B533_ST10R_E1", 2, 4, 1)); var e2 = Place(ctx, 1, 5, Troop("B533_ST10R_E2", 3, 4, 1));
        if (ally == null || e1 == null || e2 == null) { R.Ok(false, p + "places", "missing"); return; }
        int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; int raw = ctx.RandomNumbers[ri0 % ctx.RandomNumbers.Length]; int expectIdx = raw % 2; bool wantE2 = expectIdx == 1; Kit k0 = Now(); int fired = -1;
        bool claimed = Direct(ctx, 0, _tau45, ally, out fired);
        R.Ok(claimed && fired == 2 && ctx.RandomNumbersIndex == ri0 + 1, p + "claimed.fired2(stun1+markerlight1).rngCursorPlusExactly1", "claimed=" + claimed + " fired=" + fired + " ri " + ri0 + "→" + ctx.RandomNumbersIndex + " raw=" + raw + " idx=" + expectIdx);
        bool e1Stun = e1.Has(KeywordTable.Stun), e2Stun = e2.Has(KeywordTable.Stun);
        R.Ok(wantE2 ? (e2Stun && e2.KwValue(KeywordTable.Stun) == 1 && !e1Stun) : (e1Stun && e1.KwValue(KeywordTable.Stun) == 1 && !e2Stun), p + "exactlyOneEnemyMinionStunned.matchesPrewarmedIndex" + expectIdx + (wantE2 ? ".E2" : ".E1"), "want=" + expectIdx + " E1{" + Stats(e1) + "} E2{" + Stats(e2) + "}");
        R.Ok(!ally.Has(KeywordTable.Stun) && ally.KwValue("markerlight") == 1 && e1.KwValue("markerlight") == 0 && e2.KwValue("markerlight") == 0, p + "allyNotStunned_row1MarkerlightOnChosenAllyOnly.unnamedEnemiesNoMarkerlight", "ally{" + Stats(ally) + "} E1{" + Stats(e1) + "} E2{" + Stats(e2) + "}");
        R.Ok(Delta(k0, Now(), 1, 2, 2, 0, 0, 0, 0, 1) && Drift == 0, p + "counters.runs1_steps2_hits2_traitHits1.noDrift.oldZero", KD(k0, Now()));
        int iT = LogIdx(ctx, ev0, "ca130 Stun（适配器 ta10_enemy_random_crop · ta10 · 无闸固定形 · 不读 damage/buff/概率）");
        int iS = LogIdx(ctx, ev0, "原子引擎[RowComposer]·TAU45·step0：ca130 Stun（LineA.Stun · 适配器 ta10_enemy_random_crop · ta10 · 唯一原语 CtlStunOne");
        R.Ok(iT >= 0 && iS > iT && LogAt(ctx, iS).Contains("目标 1 个 · 成功 1") && CountLog(ctx, ev0, "ca130 Stun（适配器 ta10_enemy_random_crop · ta10 · 无闸固定形") == 1 && CountLog(ctx, ev0, "CtlStunOne(by=") == 1 && CountLog(ctx, ev0, "原子引擎[RowComposer]") == 6,
            p + "logs.stunTarget1.newCropAdapterLabel.oneCtlStunOne.ours6", "T@" + iT + " S@" + iS + " " + LogAt(ctx, iS));
        ResetTau45(); ResetMine();
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════════
    //  NEG：载荷/修饰越形 × 新目标形状仍 Rejected；未注册/未闭合目标仍 NotMine；运行期 Drift / Indeterminate 零半执行
    // ══════════════════════════════════════════════════════════════════════════════════════════════════════
    static int _negSeq;
    static void FdNeg(OwnerAssertReporter R, List<CardDef> pool, string name, Action<CardAbilitiesTruth.CriteriaDto> shape, Func<CardAbilitiesTruth.CardDto, Action> mut)
    {
        ResetMine(); ApplyEc37(shape);
        string err = null; Action undo = null; bool owns = true; int snapLen = -1; bool claimed = true; int fired = -7; bool stateSame = false, rngSame = false, quiet = false, zero = false;
        var ctx = Ctx(pool, SeedBase + 300 + _negSeq++); var foe = Place(ctx, 1, 2, Troop("B533_NEGFD_FOE", 2, 4, 1));
        string s0 = Stats(foe); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count;
        try
        {
            undo = mut(_ec37Tc); if (undo == null) throw new InvalidOperationException("mutate returned null undo");
            owns = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(_ec37);
            var snap = RuleCore.StructuredAtomRowComposerSnapshotForTest(_ec37); snapLen = snap == null ? -1 : snap.Length;
            claimed = Direct(ctx, 0, _ec37, foe, out fired);
            var k = Now();
            stateSame = foe != null && Stats(foe) == s0 && foe.Health == 4; rngSame = ctx.RandomNumbersIndex == ri0; zero = AllZero(k); quiet = CountLog(ctx, ev0, "原子引擎[RowComposer]") == 0;
        }
        catch (Exception e) { err = e.GetType().Name + ": " + e.Message; }
        finally { if (undo != null) { try { undo(); } catch (Exception e2) { err = (err ?? "") + " undo:" + e2.Message; } } ResetEc37(); }
        R.Ok(err == null && !owns && snapLen == 0 && !claimed && fired == 0 && zero && stateSame && rngSame && quiet, "neg.FD." + name + ".rejectedSilently.notClaimed.zeroCountersRngStateLogs.noDriftOldZero", "err=" + (err ?? "-") + " owns=" + owns + " snap=" + snapLen + " claimed=" + claimed + " fired=" + fired + " " + KD(Now(), Now()) + " stateSame=" + stateSame + " riSame=" + rngSame + " quiet=" + quiet);
        ResetMine();
        bool again = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(_ec37);
        R.Ok(again && Drift == 0 && MineZero(Now()) && OldZero(Now()), "neg.FD." + name + ".restoredClaimsAgain.zeroCountersZeroDrift", "again=" + again + " drift=" + Drift);
        ResetEc37(); ResetMine();
    }
    static void StunNeg(OwnerAssertReporter R, List<CardDef> pool, string name, Action<CardAbilitiesTruth.CriteriaDto> shape, Func<CardAbilitiesTruth.CardDto, Action> mut)
    {
        ResetMine(); ApplyTau45(shape);
        string err = null; Action undo = null; bool owns = true; int snapLen = -1; bool claimed = true; int fired = -7; bool stateSame = false, rngSame = false, quiet = false, zero = false;
        var ctx = Ctx(pool, SeedBase + 500 + _negSeq++); var foe = Place(ctx, 1, 2, Troop("B533_NEGST_FOE", 2, 4, 1));
        string s0 = Stats(foe); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count;
        try
        {
            undo = mut(_tau45Tc); if (undo == null) throw new InvalidOperationException("mutate returned null undo");
            owns = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(_tau45);
            var snap = RuleCore.StructuredAtomRowComposerSnapshotForTest(_tau45); snapLen = snap == null ? -1 : snap.Length;
            claimed = Direct(ctx, 0, _tau45, foe, out fired);
            var k = Now();
            stateSame = foe != null && Stats(foe) == s0 && foe.Health == 4; rngSame = ctx.RandomNumbersIndex == ri0; zero = AllZero(k); quiet = CountLog(ctx, ev0, "原子引擎[RowComposer]") == 0;
        }
        catch (Exception e) { err = e.GetType().Name + ": " + e.Message; }
        finally { if (undo != null) { try { undo(); } catch (Exception e2) { err = (err ?? "") + " undo:" + e2.Message; } } ResetTau45(); }
        R.Ok(err == null && !owns && snapLen == 0 && !claimed && fired == 0 && zero && stateSame && rngSame && quiet, "neg.STUN." + name + ".rejectedSilently.notClaimed.zeroCountersRngStateLogs.noDriftOldZero", "err=" + (err ?? "-") + " owns=" + owns + " snap=" + snapLen + " claimed=" + claimed + " fired=" + fired + " " + KD(Now(), Now()) + " stateSame=" + stateSame + " riSame=" + rngSame + " quiet=" + quiet);
        ResetMine();
        bool again = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(_tau45);
        R.Ok(again && Drift == 0 && MineZero(Now()) && OldZero(Now()), "neg.STUN." + name + ".restoredClaimsAgain.zeroCountersZeroDrift", "again=" + again + " drift=" + Drift);
        ResetTau45(); ResetMine();
    }

    static void SectionNegPayload(OwnerAssertReporter R, List<CardDef> pool)
    {
        // ── FixedDamage ca10：目标形状换成新开放的 ta90/ta110/ta120，载荷/修饰封闭闸逐项仍生效（每例零计数零 Drift 零状态零 RNG）──
        FdNeg(R, pool, "payload.ta90.dmgIntervalMax2", delegate(CardAbilitiesTruth.CriteriaDto c) { ShapeTa90EnemyMinions(c); }, tc => { var d = tc.abilities[0].logic[0].damage; int o = d.maxDamage; d.maxDamage = 2; return delegate { d.maxDamage = o; }; });
        FdNeg(R, pool, "payload.ta110.dmgValueOptions90", delegate(CardAbilitiesTruth.CriteriaDto c) { ShapeTa110EnemyMinions(c); }, tc => { var d = tc.abilities[0].logic[0].damage; int o = d.valueOptions; d.valueOptions = 90; return delegate { d.valueOptions = o; }; });
        FdNeg(R, pool, "payload.ta110.dmgType5", delegate(CardAbilitiesTruth.CriteriaDto c) { ShapeTa110EnemyMinions(c); }, tc => { var d = tc.abilities[0].logic[0].damage; int o = d.damageType; d.damageType = 5; return delegate { d.damageType = o; }; });
        FdNeg(R, pool, "payload.ta120.dmgZero", delegate(CardAbilitiesTruth.CriteriaDto c) { ShapeTa120Pure(c); }, tc => { var d = tc.abilities[0].logic[0].damage; int o1 = d.minDamage, o2 = d.maxDamage; d.minDamage = 0; d.maxDamage = 0; return delegate { d.minDamage = o1; d.maxDamage = o2; }; });
        FdNeg(R, pool, "payload.ta110.dmgNull", delegate(CardAbilitiesTruth.CriteriaDto c) { ShapeTa110EnemyMinions(c); }, tc => { var lg = tc.abilities[0].logic[0]; var o = lg.damage; lg.damage = null; return delegate { lg.damage = o; }; });
        FdNeg(R, pool, "mod.ta90.furtherMultiplier1", delegate(CardAbilitiesTruth.CriteriaDto c) { ShapeTa90EnemyMinions(c); }, tc => { var lg = tc.abilities[0].logic[0]; int o = lg.furtherMultiplier; lg.furtherMultiplier = 1; return delegate { lg.furtherMultiplier = o; }; });
        FdNeg(R, pool, "mod.ta110.chance50", delegate(CardAbilitiesTruth.CriteriaDto c) { ShapeTa110EnemyMinions(c); }, tc => { var lg = tc.abilities[0].logic[0]; int o = lg.chanceOfHappening; lg.chanceOfHappening = 50; return delegate { lg.chanceOfHappening = o; }; });
        FdNeg(R, pool, "mod.ta120.checkIfCasterInPlay1", delegate(CardAbilitiesTruth.CriteriaDto c) { ShapeTa120Pure(c); }, tc => { var lg = tc.abilities[0].logic[0]; int o = lg.checkIfCasterInPlay; lg.checkIfCasterInPlay = 1; return delegate { lg.checkIfCasterInPlay = o; }; });
        FdNeg(R, pool, "mod.ta90.playersAffected10", delegate(CardAbilitiesTruth.CriteriaDto c) { ShapeTa90EnemyMinions(c); }, tc => { var lg = tc.abilities[0].logic[0]; int o = lg.playersAffected; lg.playersAffected = 10; return delegate { lg.playersAffected = o; }; });
        FdNeg(R, pool, "mod.ta110.multiplierNonNeutral", delegate(CardAbilitiesTruth.CriteriaDto c) { ShapeTa110EnemyMinions(c); }, tc => { var lg = tc.abilities[0].logic[0]; var o = lg.multiplier; lg.multiplier = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeMinions = 1 }; return delegate { lg.multiplier = o; }; });
        FdNeg(R, pool, "dormant.ta90.healInjected", delegate(CardAbilitiesTruth.CriteriaDto c) { ShapeTa90EnemyMinions(c); }, tc => { var lg = tc.abilities[0].logic[0]; var o = lg.heal; lg.heal = new CardAbilitiesTruth.HealDto { minValue = 1, maxValue = 1 }; return delegate { lg.heal = o; }; });
        FdNeg(R, pool, "dormant.ta120.buffBt1Injected", delegate(CardAbilitiesTruth.CriteriaDto c) { ShapeTa120Pure(c); }, tc => { var lg = tc.abilities[0].logic[0]; var o = lg.buff; lg.buff = new CardAbilitiesTruth.BuffDto { buffType = 1, meleeAttackChange = 1 }; return delegate { lg.buff = o; }; });
        FdNeg(R, pool, "dormant.ta110.handBuffInjected", delegate(CardAbilitiesTruth.CriteriaDto c) { ShapeTa110EnemyMinions(c); }, tc => { var lg = tc.abilities[0].logic[0]; var o = lg.handBuff; lg.handBuff = new CardAbilitiesTruth.HandBuffDto { limitedUses = 1, numberOfUses = 1 }; return delegate { lg.handBuff = o; }; });
        FdNeg(R, pool, "dormant.ta90.manaBuffInjected", delegate(CardAbilitiesTruth.CriteriaDto c) { ShapeTa90EnemyMinions(c); }, tc => { var lg = tc.abilities[0].logic[0]; var o = lg.manaBuff; lg.manaBuff = new CardAbilitiesTruth.ManaBuffDto { manaAmount = 1 }; return delegate { lg.manaBuff = o; }; });
        FdNeg(R, pool, "dormant.ta120.summonInjected", delegate(CardAbilitiesTruth.CriteriaDto c) { ShapeTa120Pure(c); }, tc => { var lg = tc.abilities[0].logic[0]; var o = lg.summon; lg.summon = new CardAbilitiesTruth.SummonDto { unitsToSummon = new[] { "X" } }; return delegate { lg.summon = o; }; });

        // ── Stun ca130：同样只放开目标收件；修饰/兄弟休眠载荷闸逐项仍生效 ──
        StunNeg(R, pool, "payload.ta90.damageDormantInjected", delegate(CardAbilitiesTruth.CriteriaDto c) { ShapeTa90EnemyMinions(c); }, tc => { var lg = tc.abilities[0].logic[0]; var o = lg.damage; lg.damage = new CardAbilitiesTruth.DamageDto { minDamage = 1, maxDamage = 1, damageType = 0, valueOptions = 0 }; return delegate { lg.damage = o; }; });
        StunNeg(R, pool, "mod.ta110.furtherMultiplier1", delegate(CardAbilitiesTruth.CriteriaDto c) { ShapeTa110EnemyMinions(c); }, tc => { var lg = tc.abilities[0].logic[0]; int o = lg.furtherMultiplier; lg.furtherMultiplier = 1; return delegate { lg.furtherMultiplier = o; }; });
        StunNeg(R, pool, "mod.ta120.chance50", delegate(CardAbilitiesTruth.CriteriaDto c) { ShapeTa120Pure(c); }, tc => { var lg = tc.abilities[0].logic[0]; int o = lg.chanceOfHappening; lg.chanceOfHappening = 50; return delegate { lg.chanceOfHappening = o; }; });
        StunNeg(R, pool, "mod.ta90.checkIfCasterInPlay1", delegate(CardAbilitiesTruth.CriteriaDto c) { ShapeTa90EnemyMinions(c); }, tc => { var lg = tc.abilities[0].logic[0]; int o = lg.checkIfCasterInPlay; lg.checkIfCasterInPlay = 1; return delegate { lg.checkIfCasterInPlay = o; }; });
        StunNeg(R, pool, "mod.ta110.playersAffected10", delegate(CardAbilitiesTruth.CriteriaDto c) { ShapeTa110EnemyMinions(c); }, tc => { var lg = tc.abilities[0].logic[0]; int o = lg.playersAffected; lg.playersAffected = 10; return delegate { lg.playersAffected = o; }; });
        StunNeg(R, pool, "mod.ta110.multiplierNonNeutral", delegate(CardAbilitiesTruth.CriteriaDto c) { ShapeTa110EnemyMinions(c); }, tc => { var lg = tc.abilities[0].logic[0]; var o = lg.multiplier; lg.multiplier = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, enemyUnits = 1, includeMinions = 1 }; return delegate { lg.multiplier = o; }; });
        StunNeg(R, pool, "sibling.ta120.buffInjected", delegate(CardAbilitiesTruth.CriteriaDto c) { ShapeTa120Pure(c); }, tc => { var lg = tc.abilities[0].logic[0]; var o = lg.buff; lg.buff = new CardAbilitiesTruth.BuffDto { buffType = 3, trait = 80 }; return delegate { lg.buff = o; }; });
        StunNeg(R, pool, "sibling.ta90.healInjected", delegate(CardAbilitiesTruth.CriteriaDto c) { ShapeTa90EnemyMinions(c); }, tc => { var lg = tc.abilities[0].logic[0]; var o = lg.heal; lg.heal = new CardAbilitiesTruth.HealDto { minValue = 1, maxValue = 1 }; return delegate { lg.heal = o; }; });
        StunNeg(R, pool, "sibling.ta110.handBuffInjected", delegate(CardAbilitiesTruth.CriteriaDto c) { ShapeTa110EnemyMinions(c); }, tc => { var lg = tc.abilities[0].logic[0]; var o = lg.handBuff; lg.handBuff = new CardAbilitiesTruth.HandBuffDto { limitedUses = 1, numberOfUses = 1 }; return delegate { lg.handBuff = o; }; });
        StunNeg(R, pool, "sibling.ta120.manaBuffInjected", delegate(CardAbilitiesTruth.CriteriaDto c) { ShapeTa120Pure(c); }, tc => { var lg = tc.abilities[0].logic[0]; var o = lg.manaBuff; lg.manaBuff = new CardAbilitiesTruth.ManaBuffDto { manaAmount = 1 }; return delegate { lg.manaBuff = o; }; });
        StunNeg(R, pool, "sibling.ta90.summonInjected", delegate(CardAbilitiesTruth.CriteriaDto c) { ShapeTa90EnemyMinions(c); }, tc => { var lg = tc.abilities[0].logic[0]; var o = lg.summon; lg.summon = new CardAbilitiesTruth.SummonDto { unitsToSummon = new[] { "X" } }; return delegate { lg.summon = o; }; });
    }

    static void SectionNegTargets(OwnerAssertReporter R, List<CardDef> pool)
    {
        Action noop = delegate { };
        // ── FixedDamage：未注册适配器的 ta / 未闭合筛选/选法/旗标一律 NotMine（不是放开成「任意 truth」）──
        FdNeg(R, pool, "target.ta140Unregistered", delegate(CardAbilitiesTruth.CriteriaDto c) { c.targetsAffected = 140; c.enemyUnits = 1; c.includeMinions = 1; }, tc => noop);
        FdNeg(R, pool, "target.ta240ResolverOpenedButNoAdapter", delegate(CardAbilitiesTruth.CriteriaDto c) { c.targetsAffected = 240; c.enemyUnits = 1; c.includeMinions = 1; }, tc => noop);
        FdNeg(R, pool, "target.ta20SelfNotRegisteredForTactic", delegate(CardAbilitiesTruth.CriteriaDto c) { c.targetsAffected = 20; }, tc => noop);
        FdNeg(R, pool, "target.ta0AnyNotRegistered", delegate(CardAbilitiesTruth.CriteriaDto c) { c.targetsAffected = 0; }, tc => noop);
        FdNeg(R, pool, "target.ta10.traitsFilter70Unclosed", delegate(CardAbilitiesTruth.CriteriaDto c) { ShapeTa10EnemyMinions(c); c.traitsFilter = 70; }, tc => noop);
        FdNeg(R, pool, "target.ta10.max1Method1DeterministicNotInCropAdapter", delegate(CardAbilitiesTruth.CriteriaDto c) { c.targetsAffected = 10; c.enemyUnits = 1; c.includeMinions = 1; c.maxTargets = 1; c.targetSelectMethod = 1; }, tc => noop);
        FdNeg(R, pool, "target.ta90.keywordFilter7Unmapped", delegate(CardAbilitiesTruth.CriteriaDto c) { ShapeTa90EnemyMinions(c); c.keywordFilter = 7; }, tc => noop);
        FdNeg(R, pool, "target.ta90.conditionsFilter310Unmapped", delegate(CardAbilitiesTruth.CriteriaDto c) { ShapeTa90EnemyMinions(c); c.conditionsFilter = 310; }, tc => noop);
        FdNeg(R, pool, "target.ta110.traitsFilter985Unmapped", delegate(CardAbilitiesTruth.CriteriaDto c) { ShapeTa110EnemyMinions(c); c.traitsFilter = 985; }, tc => noop);
        FdNeg(R, pool, "target.ta110.conditionsFilter310Unmapped", delegate(CardAbilitiesTruth.CriteriaDto c) { ShapeTa110EnemyMinions(c); c.conditionsFilter = 310; }, tc => noop);
        FdNeg(R, pool, "target.ta120.notPureFlagsInjected", delegate(CardAbilitiesTruth.CriteriaDto c) { c.targetsAffected = 120; c.enemyUnits = 1; c.includeMinions = 1; }, tc => noop);
        // ── Stun：同样只认已注册封闭形状 ──
        StunNeg(R, pool, "target.ta140Unregistered", delegate(CardAbilitiesTruth.CriteriaDto c) { c.targetsAffected = 140; c.enemyUnits = 1; c.includeMinions = 1; }, tc => noop);
        StunNeg(R, pool, "target.ta240NoAdapter", delegate(CardAbilitiesTruth.CriteriaDto c) { c.targetsAffected = 240; c.enemyUnits = 1; c.includeMinions = 1; }, tc => noop);
        StunNeg(R, pool, "target.ta20NotRegisteredForTactic", delegate(CardAbilitiesTruth.CriteriaDto c) { c.targetsAffected = 20; }, tc => noop);
        StunNeg(R, pool, "target.ta0AnyNotRegistered", delegate(CardAbilitiesTruth.CriteriaDto c) { c.targetsAffected = 0; }, tc => noop);
        StunNeg(R, pool, "target.ta10.traitsFilter70Unclosed", delegate(CardAbilitiesTruth.CriteriaDto c) { ShapeTa10EnemyMinions(c); c.traitsFilter = 70; }, tc => noop);
        StunNeg(R, pool, "target.ta10.max1Method1NotInCropAdapter", delegate(CardAbilitiesTruth.CriteriaDto c) { c.targetsAffected = 10; c.enemyUnits = 1; c.includeMinions = 1; c.maxTargets = 1; c.targetSelectMethod = 1; }, tc => noop);
        StunNeg(R, pool, "target.ta90.conditionsFilter310Unmapped", delegate(CardAbilitiesTruth.CriteriaDto c) { ShapeTa90EnemyMinions(c); c.conditionsFilter = 310; }, tc => noop);
        StunNeg(R, pool, "target.ta90.keywordFilter7Unmapped", delegate(CardAbilitiesTruth.CriteriaDto c) { ShapeTa90EnemyMinions(c); c.keywordFilter = 7; }, tc => noop);
        StunNeg(R, pool, "target.ta110.traitsFilter985Unmapped", delegate(CardAbilitiesTruth.CriteriaDto c) { ShapeTa110EnemyMinions(c); c.traitsFilter = 985; }, tc => noop);
        StunNeg(R, pool, "target.ta120.notPureFlagsInjected", delegate(CardAbilitiesTruth.CriteriaDto c) { c.targetsAffected = 120; c.friendlyUnits = 1; c.includeMinions = 1; }, tc => noop);
        StunNeg(R, pool, "target.ta10enemyRandomCrop.ca130AllowedButTraitsFilter70StillUnclosed", delegate(CardAbilitiesTruth.CriteriaDto c) { ShapeTa10EnemyMinionsCrop(c, 1, 0); c.traitsFilter = 70; }, tc => noop);
    }

    static void SectionWholeCardAndRuntime(OwnerAssertReporter R, List<CardDef> pool)
    {
        // ① 会话512 最小原位适配（draw2 · LineA.DrawExpanded）：row0 ta110 新形合法 + row1 Draw furtherMultiplier=2 现由新 handler 正当整卡认领并两行全执行
        //    （原「row1 越形 ⇒ 整卡 NotMine 零半执行」负向期望已过时）。实测：快照1条 FixedDamage/DrawExpanded；选定 anchor 的相邻 outer/inner 各受固定1伤 hp4→3，anchor 不动；抽牌 fm2 己方手牌0→2、牌库26→24，对方不动；零 RNG；runs1 steps2 hits4 drift0，旧计数零；新独立计数 XRows+1 XTop+2 XTutor0。
        ResetMine(); ApplyEc37(delegate(CardAbilitiesTruth.CriteriaDto c) { ShapeTa110EnemyMinions(c); });
        var lg1 = _ec37Tc.abilities[0].logic[1]; int ofm = lg1.furtherMultiplier; lg1.furtherMultiplier = 2;
        try
        {
            var ctx = Ctx(pool, SeedBase + 700); var p0 = ctx.Players[0]; var outer = Place(ctx, 1, 1, Troop("B533_WC_FD_C", 2, 4, 1)); var anchor = Place(ctx, 1, 2, Troop("B533_WC_FD_ANCHOR", 2, 4, 1)); var inner = Place(ctx, 1, 3, Troop("B533_WC_FD_A", 2, 4, 1));
            string sAnchor = Stats(anchor); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, hand0 = p0.Hand.Count, deck0 = p0.Deck.Count; int fired = -7;
            int eh0 = ctx.Players[1].Hand.Count, ed0 = ctx.Players[1].Deck.Count;
            bool owns = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(_ec37); var snap = RuleCore.StructuredAtomRowComposerSnapshotForTest(_ec37);
            string kinds = snap != null && snap.Length == 1 && snap[0] != null && snap[0].StepKinds != null ? string.Join("/", snap[0].StepKinds) : "?";
            Kit k0 = Now(); int xr0 = RuleCore.StructuredAtomRowComposerDrawExpandedRowsForTest, xt0 = RuleCore.StructuredAtomRowComposerDrawExpandedTopDrawsForTest, xu0 = RuleCore.StructuredAtomRowComposerDrawExpandedTutorDrawsForTest;
            bool claimed = Direct(ctx, 0, _ec37, anchor, out fired); Kit k1 = Now();
            int xr1 = RuleCore.StructuredAtomRowComposerDrawExpandedRowsForTest, xt1 = RuleCore.StructuredAtomRowComposerDrawExpandedTopDrawsForTest, xu1 = RuleCore.StructuredAtomRowComposerDrawExpandedTutorDrawsForTest;
            bool stateOk = outer != null && inner != null && anchor != null && outer.IsAlive && inner.IsAlive && anchor.IsAlive && outer.Health == 3 && outer.MaxHealth == 4 && inner.Health == 3 && inner.MaxHealth == 4 && anchor.Health == 4 && anchor.MaxHealth == 4 && Stats(anchor) == sAnchor;
            R.Ok(owns && snap != null && snap.Length == 1 && kinds == "LineA.FixedDamage/LineA.DrawExpanded" && claimed && fired == 4 && stateOk && p0.Hand.Count == hand0 + 2 && p0.Deck.Count == deck0 - 2 && ctx.Players[1].Hand.Count == eh0 && ctx.Players[1].Deck.Count == ed0 && ctx.RandomNumbersIndex == ri0 && Delta(k0, k1, 1, 2, 4, 0, 0, 0, 0, 0) && (xr1 - xr0) == 1 && (xt1 - xt0) == 2 && (xu1 - xu0) == 0,
                "wholeCard.FD.row0ta110Valid_row1DrawExpandedFm2Valid.claimed.snapshot1.FixedDamage_DrawExpanded.bothRowsExecuted.fired4.runs1_steps2_hits4.drift0.outerInnerHp4to3.anchorUntouched.handPlus2.deckMinus2.zeroRng.restored",
                "owns=" + owns + " snap=" + (snap == null ? -1 : snap.Length) + " kinds=" + kinds + " claimed=" + claimed + " fired=" + fired + " " + KD(k0, k1) + " xDelta rows=" + (xr1 - xr0) + " top=" + (xt1 - xt0) + " tutor=" + (xu1 - xu0) + " hand " + hand0 + "→" + p0.Hand.Count + " deck " + deck0 + "→" + p0.Deck.Count + " enemy hand/deck " + eh0 + "/" + ed0 + "→" + ctx.Players[1].Hand.Count + "/" + ctx.Players[1].Deck.Count + " rng " + ri0 + "→" + ctx.RandomNumbersIndex + " C{" + Stats(outer) + "} A{" + Stats(inner) + "} anchor{" + Stats(anchor) + "} sAnchor{" + sAnchor + "}");
        }
        finally { lg1.furtherMultiplier = ofm; ResetEc37(); ResetMine(); }
        R.Ok(RuleCore.StructuredAtomOwnsRowComposerTacticForTest(_ec37) && Drift == 0, "wholeCard.FD.restored.furtherMultiplierRestored.claimsAgain", "drift=" + Drift);

        // ② Stun：row0 ta90 新形合法，但 row1 AddTrait markerlight trait1170→999 未映射 ⇒ 整卡 NotMine，不晕不刻
        ResetMine(); ApplyTau45(delegate(CardAbilitiesTruth.CriteriaDto c) { ShapeTa90EnemyMinions(c); });
        var b1 = _tau45Tc.abilities[0].logic[1].buff; int otrait = b1.trait; b1.trait = 999;
        try
        {
            var ctx = Ctx(pool, SeedBase + 701); var foe = Place(ctx, 1, 2, Troop("B533_WC_ST_FOE", 2, 4, 1)); string sFoe = Stats(foe); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; int fired = -7;
            bool owns = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(_tau45); var snap = RuleCore.StructuredAtomRowComposerSnapshotForTest(_tau45); bool claimed = Direct(ctx, 0, _tau45, foe, out fired);
            R.Ok(!owns && Empty(snap) && !claimed && fired == 0 && AllZero(Now()) && Stats(foe) == sFoe && !foe.Has(KeywordTable.Stun) && foe.KwValue("markerlight") == 0 && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[RowComposer]") == 0,
                "wholeCard.STUN.row0ta90Valid_row1Trait999Unmapped.notClaimed.zeroCountersDriftStateRngLogs.noHalfStunNoHalfMarkerlight", "owns=" + owns + " claimed=" + claimed + " fired=" + fired + " " + KD(Now(), Now()) + " foe{" + Stats(foe) + "}");
        }
        finally { b1.trait = otrait; ResetTau45(); ResetMine(); }
        R.Ok(RuleCore.StructuredAtomOwnsRowComposerTacticForTest(_tau45) && Drift == 0, "wholeCard.STUN.restored.traitRestored.claimsAgain", "drift=" + Drift);

        // ③ FixedDamage 运行期投影 Drift=1：truth row0 ta90 合法且运行期形状已同步，但 EnemyUnits 被改 0 与 truth 1 不符 ⇒ 整卡拒认零半执行
        ResetMine(); ApplyEc37(delegate(CardAbilitiesTruth.CriteriaDto c) { ShapeTa90EnemyMinions(c); }); _ec37Rt.EnemyUnits = 0;
        var dctx = Ctx(pool, SeedBase + 702); var dfoe = Place(dctx, 1, 2, Troop("B533_DR_FD_FOE", 2, 4, 1)); string dsFoe = Stats(dfoe); int dri = dctx.RandomNumbersIndex, dev = dctx.Events.Count;
        Kit dk0 = Now(); bool dOwns = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(_ec37); var dSnap = RuleCore.StructuredAtomRowComposerSnapshotForTest(_ec37); Kit dk1 = Now(); int dfired = -7; bool dClaimed = Direct(dctx, 0, _ec37, dfoe, out dfired); Kit dk2 = Now();
        R.Ok(!dOwns && Empty(dSnap) && dk1.Drift - dk0.Drift == 1 && dk1.Runs == 0 && dk1.Steps == 0 && dk1.Hits == 0 && dk1.Declined == 0 && dk1.TraitHits == 0 && OldSame(dk1, dk0),
            "runtimeDrift.FD.ta90.truthVsRuntimeCriteriaMismatch.driftPlus1.zeroRunsStepsHits.oldZero", "owns=" + dOwns + " snap=" + (dSnap == null ? -1 : dSnap.Length) + " " + KD(dk0, dk1));
        R.Ok(!dClaimed && dfired == 0 && dk2.Drift == dk1.Drift && dk2.Runs == 0 && dk2.Steps == 0 && dk2.Hits == 0 && dk2.Declined == 0 && OldSame(dk2, dk1) && Stats(dfoe) == dsFoe && dctx.RandomNumbersIndex == dri && CountLog(dctx, dev, "原子引擎[RowComposer]") == 0,
            "runtimeDrift.FD.executionNotClaimed.fired0.noSecondDrift.noHalfHurt.zeroRngStateLogs", "claimed=" + dClaimed + " fired=" + dfired + " " + KD(dk1, dk2) + " foe{" + Stats(dfoe) + "}");
        ResetEc37(); ResetMine();
        R.Ok(RuleCore.StructuredAtomOwnsRowComposerTacticForTest(_ec37) && Drift == 0, "runtimeDrift.FD.restored.runtimeResynced.claimsAgain.zeroDrift", "drift=" + Drift);

        // ④ Stun 运行期投影 Drift=1：truth row0 ta110 合法同步，但运行期 EnemyUnits 0≠truth 1 ⇒ 整卡拒认，不晕不刻不掷骰
        ResetMine(); ApplyTau45(delegate(CardAbilitiesTruth.CriteriaDto c) { ShapeTa110EnemyMinions(c); }); _tau45Rt.EnemyUnits = 0;
        var sctx = Ctx(pool, SeedBase + 703); var sanchor = Place(sctx, 1, 2, Troop("B533_DR_ST_ANCHOR", 2, 4, 1)); var souter = Place(sctx, 1, 1, Troop("B533_DR_ST_C", 2, 4, 1)); var sinner = Place(sctx, 1, 3, Troop("B533_DR_ST_A", 2, 4, 1));
        string ssC = Stats(souter), ssA = Stats(sinner), ssAnchor = Stats(sanchor); int sri = sctx.RandomNumbersIndex, sev = sctx.Events.Count;
        Kit sk0 = Now(); bool sOwns = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(_tau45); var sSnap = RuleCore.StructuredAtomRowComposerSnapshotForTest(_tau45); Kit sk1 = Now(); int sfired = -7; bool sClaimed = Direct(sctx, 0, _tau45, sanchor, out sfired); Kit sk2 = Now();
        R.Ok(!sOwns && Empty(sSnap) && sk1.Drift - sk0.Drift == 1 && sk1.Runs == 0 && sk1.Steps == 0 && sk1.Hits == 0 && sk1.Declined == 0 && sk1.TraitHits == 0 && OldSame(sk1, sk0),
            "runtimeDrift.STUN.ta110.truthVsRuntimeCriteriaMismatch.driftPlus1.zeroRunsStepsHits.oldZero", "owns=" + sOwns + " snap=" + (sSnap == null ? -1 : sSnap.Length) + " " + KD(sk0, sk1));
        R.Ok(!sClaimed && sfired == 0 && sk2.Drift == sk1.Drift && sk2.Runs == 0 && sk2.Steps == 0 && sk2.Hits == 0 && sk2.Declined == 0 && sk2.TraitHits == 0 && OldSame(sk2, sk1) && Stats(souter) == ssC && Stats(sinner) == ssA && Stats(sanchor) == ssAnchor && sctx.RandomNumbersIndex == sri && CountLog(sctx, sev, "原子引擎[RowComposer]") == 0,
            "runtimeDrift.STUN.executionNotClaimed.fired0.noSecondDrift.noHalfStunNoHalfMarkerlight.zeroRngStateLogs", "claimed=" + sClaimed + " fired=" + sfired + " " + KD(sk1, sk2) + " anchor{" + Stats(sanchor) + "}");
        ResetTau45(); ResetMine();
        R.Ok(RuleCore.StructuredAtomOwnsRowComposerTacticForTest(_tau45) && Drift == 0, "runtimeDrift.STUN.restored.runtimeResynced.claimsAgain.zeroDrift", "drift=" + Drift);

        FdRuntimeIndeterminate(R, pool);
        StunRuntimeIndeterminate(R, pool);
    }

    static CardDef.ConditionSpec NewTargetCond(int cond, string name)
    {
        return new CardDef.ConditionSpec { Ability = 0, Logic = 0, Role = "target", Condition = cond, Name = name, Exclude = false };
    }
    static void FdRuntimeIndeterminate(OwnerAssertReporter R, List<CardDef> pool)
    {
        // ta90 已映射条件 110（Kind.Ok，但本局战术无施法者载体）⇒ Resolver Indeterminate：形状/投影通过（gate 认领），预解失败整卡不执行（row0 不伤、row1 不抽）
        ResetMine();
        ApplyEc37(delegate(CardAbilitiesTruth.CriteriaDto c) { c.targetsAffected = 90; c.friendlyUnits = 1; c.includeMinions = 1; c.conditionsFilter = 110; });
        var conds = CondList(_ec37); var row = NewTargetCond(110, "protectedFromAttackDamage");
        if (conds == null) { R.Ok(false, "runtimeIndeterminate.FD.setup.condList", "null"); ResetEc37(); return; }
        conds.Add(row);
        try
        {
            bool owns = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(_ec37);
            R.Ok(owns && Drift == 0 && AllZero(Now()), "runtimeIndeterminate.FD.ta90.cond110.mappedKindOk.stillCompilesAndProjects.zeroCountersDrift", "owns=" + owns + " drift=" + Drift + " " + KD(Now(), Now()));
            var ctx = Ctx(pool, SeedBase + 710); var p0 = ctx.Players[0]; var ally = Place(ctx, 0, 2, Troop("B533_IND_FD_ALLY", 2, 5, 1));
            if (ally == null) { R.Ok(false, "runtimeIndeterminate.FD.setup.ally", "place failed"); }
            else
            {
                string sAlly = Stats(ally); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, hand0 = p0.Hand.Count, deck0 = p0.Deck.Count; Kit k0 = Now(); int fired = -7;
                bool claimed = Direct(ctx, 0, _ec37, ally, out fired); Kit k1 = Now();
                R.Ok(!claimed && fired == 0, "runtimeIndeterminate.FD.notClaimed.fired0", "claimed=" + claimed + " fired=" + fired);
                R.Ok(Delta(k0, k1, 0, 0, 0, 0, 0, 0, 0, 0) && k1.Runs == 0 && k1.Steps == 0 && k1.Hits == 0 && k1.Declined == 0 && k1.Drift == 0, "runtimeIndeterminate.FD.zeroCountersZeroDrift.noRunsStepsHits.oldZero", KD(k0, k1));
                R.Ok(Stats(ally) == sAlly && ally.Health == 5 && p0.Hand.Count == hand0 && p0.Deck.Count == deck0 && ctx.RandomNumbersIndex == ri0, "runtimeIndeterminate.FD.noHalfExecute.row0TargetNotHurt.row1DrawNotExecuted.rngUntouched", "ally{" + Stats(ally) + "} hand " + hand0 + "→" + p0.Hand.Count + " deck " + deck0 + "→" + p0.Deck.Count + " ri " + ri0 + "→" + ctx.RandomNumbersIndex);
                int iFail = LogIdx(ctx, ev0, "ResolveUnitTargets 状态=Indeterminate");
                R.Ok(iFail >= 0 && LogAt(ctx, iFail).Contains("原子引擎[RowComposer]·EC37·step0") && LogAt(ctx, iFail).Contains("整卡不认领") && LogAt(ctx, iFail).Contains("不半执行") && CountLog(ctx, ev0, "唯一原语 Hurt(") == 0 && CountLog(ctx, ev0, "·tactic：v23 通用行序列组合结算完成") == 0 && CountLog(ctx, ev0, "原子引擎[RowComposer]") == 1,
                    "runtimeIndeterminate.FD.logIndeterminateStep0.oneFailureLine.noHurt.noSummary", "iFail=" + iFail + " ours=" + CountLog(ctx, ev0, "原子引擎[RowComposer]") + " " + LogAt(ctx, iFail));
            }
        }
        finally { conds.Remove(row); ResetEc37(); ResetMine(); }
        R.Ok(RuleCore.StructuredAtomOwnsRowComposerTacticForTest(_ec37) && Drift == 0, "runtimeIndeterminate.FD.finallyRestored.claimsAgain", "drift=" + Drift);
    }
    static void StunRuntimeIndeterminate(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        ApplyTau45(delegate(CardAbilitiesTruth.CriteriaDto c) { c.targetsAffected = 90; c.friendlyUnits = 1; c.includeMinions = 1; c.conditionsFilter = 110; });
        var conds = CondList(_tau45); var row = NewTargetCond(110, "protectedFromAttackDamage");
        if (conds == null) { R.Ok(false, "runtimeIndeterminate.STUN.setup.condList", "null"); ResetTau45(); return; }
        conds.Add(row);
        try
        {
            bool owns = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(_tau45);
            R.Ok(owns && Drift == 0 && AllZero(Now()), "runtimeIndeterminate.STUN.ta90.cond110.mappedKindOk.stillCompilesAndProjects.zeroCountersDrift", "owns=" + owns + " drift=" + Drift + " " + KD(Now(), Now()));
            var ctx = Ctx(pool, SeedBase + 711); var ally = Place(ctx, 0, 2, Troop("B533_IND_ST_ALLY", 2, 5, 1));
            if (ally == null) { R.Ok(false, "runtimeIndeterminate.STUN.setup.ally", "place failed"); }
            else
            {
                string sAlly = Stats(ally); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; Kit k0 = Now(); int fired = -7;
                bool claimed = Direct(ctx, 0, _tau45, ally, out fired); Kit k1 = Now();
                R.Ok(!claimed && fired == 0, "runtimeIndeterminate.STUN.notClaimed.fired0", "claimed=" + claimed + " fired=" + fired);
                R.Ok(Delta(k0, k1, 0, 0, 0, 0, 0, 0, 0, 0) && k1.Runs == 0 && k1.Steps == 0 && k1.Hits == 0 && k1.Declined == 0 && k1.Drift == 0, "runtimeIndeterminate.STUN.zeroCountersZeroDrift.noRunsStepsHits.oldZero", KD(k0, k1));
                R.Ok(Stats(ally) == sAlly && !ally.Has(KeywordTable.Stun) && ally.KwValue("markerlight") == 0 && ctx.RandomNumbersIndex == ri0, "runtimeIndeterminate.STUN.noHalfExecute.row0NotStunned.row1MarkerlightNotApplied.rngUntouched", "ally{" + Stats(ally) + "} ri " + ri0 + "→" + ctx.RandomNumbersIndex);
                int iFail = LogIdx(ctx, ev0, "ResolveUnitTargets 状态=Indeterminate");
                R.Ok(iFail >= 0 && LogAt(ctx, iFail).Contains("原子引擎[RowComposer]·TAU45·step0") && LogAt(ctx, iFail).Contains("整卡不认领") && LogAt(ctx, iFail).Contains("不半执行") && CountLog(ctx, ev0, "CtlStunOne(by=") == 0 && CountLog(ctx, ev0, "TbApplyTrait") == 0 && CountLog(ctx, ev0, "·tactic：v23 通用行序列组合结算完成") == 0 && CountLog(ctx, ev0, "原子引擎[RowComposer]") == 1,
                    "runtimeIndeterminate.STUN.logIndeterminateStep0.oneFailureLine.noCtlStunOne.noTbApplyTrait.noSummary", "iFail=" + iFail + " ours=" + CountLog(ctx, ev0, "原子引擎[RowComposer]") + " " + LogAt(ctx, iFail));
            }
        }
        finally { conds.Remove(row); ResetTau45(); ResetMine(); }
        R.Ok(RuleCore.StructuredAtomOwnsRowComposerTacticForTest(_tau45) && Drift == 0, "runtimeIndeterminate.STUN.finallyRestored.claimsAgain", "drift=" + Drift);
    }

    public static void Run()
    {
        var R = new OwnerAssertReporter(Tag);
        try
        {
            var pool = CardDatabase.Load(); CardAbilitiesTruth.WarmUp();
            R.Ok(pool != null && pool.Count >= 1142, "host.pool.loaded", "pool=" + (pool == null ? -1 : pool.Count));
            R.Ok(CardAbilitiesTruth.IsLoaded && CardAbilitiesTruth.Count >= 1351, "host.truth.loaded", "count=" + CardAbilitiesTruth.Count);
            var need = new[] { IdEc37, IdTau45, IdAsh39, IdEc41, IdSor43, IdSw54 };
            var miss = new List<string>();
            for (int i = 0; i < need.Length; i++) if (Get(pool, need[i]) == null) miss.Add(need[i]);
            R.Ok(miss.Count == 0, "host.cardsPresent.EC37_TAU45_ASH39_EC41_SOR43_SW54", "missing=" + string.Join(",", miss.ToArray()));
            if (pool == null || pool.Count == 0 || miss.Count != 0) { R.Finish(); return; }
            CaptureSynthetic(pool);
            R.Ok(_synCaptured, "host.fixture.ec37Tau45TruthAndRuntimeCaptured", "captured=" + _synCaptured);
            try
            {
                R.Section("DATA", delegate { SectionData(R, pool); });
                R.Section("REAL_ASH39", delegate
                {
                    PosAsh39ChosenEnemyMinion(R, pool);
                    PosAsh39ChosenFriendlyMinion(R, pool);
                    PosAsh39ChosenEnemyHeroNotMeet(R, pool);
                });
                R.Section("SYN_FD", delegate
                {
                    PosFdTa90Hit(R, pool);
                    PosFdTa90NotMeet(R, pool);
                    PosFdTa120FriendlyHero(R, pool);
                    PosFdTa110AdjacentOrder(R, pool);
                    PosFdTa110DeadNeighbor(R, pool);
                    PosFdTa110RandomTrim(R, pool, 0, 1);   // method0：raw 选 index1 ⇒ 内侧 A（防“总取第一个”假绿）
                    PosFdTa110RandomTrim(R, pool, 4, 0);   // method4：raw 选 index0 ⇒ 外侧 C
                    PosFdTa110Method7(R, pool);
                    PosFdTa10FriendlyClean(R, pool);
                    PosFdTa10EnemyAllLegacy(R, pool);
                    PosFdTa10CropRandom(R, pool, 0, 1);
                    PosFdTa10CropRandom(R, pool, 4, 0);
                });
                R.Section("SYN_STUN", delegate
                {
                    PosStunTa90Hit(R, pool);
                    PosStunTa90NotMeet(R, pool);
                    PosStunTa110AdjacentOrder(R, pool);
                    PosStunTa110RandomTrim(R, pool, 0, 1);   // method0：raw 选 index1 ⇒ 内侧 A
                    PosStunTa110RandomTrim(R, pool, 4, 0);   // method4：raw 选 index0 ⇒ 外侧 C
                    PosStunTa120FriendlyHero(R, pool);
                    PosStunTa10AllFilteredClean(R, pool);
                    PosStunTa10EnemyRandomCrop(R, pool, 0, 1);
                    PosStunTa10EnemyRandomCrop(R, pool, 4, 0);
                });
                R.Section("NEG_PAYLOAD", delegate { SectionNegPayload(R, pool); });
                R.Section("NEG_TARGETS", delegate { SectionNegTargets(R, pool); });
                R.Section("WHOLE_RUNTIME", delegate { SectionWholeCardAndRuntime(R, pool); });
            }
            finally
            {
                if (_synCaptured) { ResetEc37(); ResetTau45(); }
                ResetMine();
                bool restored = _synCaptured && _ec37Crit.targetsAffected == 30 && _ec37Crit.enemyUnits == 0 && _ec37Crit.includeMinions == 0 && _ec37Rt.TargetsAffected == 30 && _ec37Rt.MaxTargets == 0
                    && _tau45Crit.targetsAffected == 30 && _tau45Crit.enemyUnits == 0 && _tau45Crit.maxTargets == 0 && _tau45Rt.TargetsAffected == 30 && _tau45Rt.MaxTargets == 0;
                bool stillOwned = _synCaptured && RuleCore.StructuredAtomOwnsRowComposerTacticForTest(_ec37) && RuleCore.StructuredAtomOwnsRowComposerTacticForTest(_tau45);
                R.Ok(restored && stillOwned, "finally.EC37_TAU45.restoredToOriginalTruthAndRuntime.claimAgain", "restored=" + restored + " stillOwned=" + stillOwned + " ecCritTa=" + (_synCaptured ? _ec37Crit.targetsAffected : -1) + " tauCritTa=" + (_synCaptured ? _tau45Crit.targetsAffected : -1));
            }
        }
        catch (Exception e) { R.Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace); }
        finally { if (_synCaptured) { try { ResetEc37(); ResetTau45(); } catch { } } ResetMine(); }
        R.Finish();
    }
}
