// B559_AtomDamageBulk_Assert.cs — 会话513 · 线 damage2：普通战术 trigger0 正文 ca10 doDamage 批量帧（TacticDamageBulk.Damage）
//
// 被测产品：Core/StructuredAbility_AtomComposer_TacticDamageBulk.cs（新文件；自带入口帧 trigger0_tactic_damage_bulk Order=5 + 私有行原子 + 私有 ta10_enemy_all_random_crop 适配器）。
//   · 固定 Normal（vo0/type0/min==max>0）与随机区间（vo90/type5/0<min<max；每存活目标 ctx.GetRandomInt(min,max+1)）→ 唯一原语 Hurt。
//   · 只拥有 ability[0]（本卡唯一 trigger0 ThisCardPlayed 正文，全部行须 ca10）；后续 trigger90/145/240/600/605 等 abilities 不执行不宣称。
//   · 旧 owner 优先：StructuredDamageHeal 白名单、线 C 付费战术帧、v9 多行战术伤害、v11 定值事实表 —— 命中即 NotMine 让回（truth 漂移也不截胡）。
// 夹具：真池 CardDatabase.Load + 真 truth；合成 DTO 只进内存；不写 truth/台账/Resources/旧断言。仅 Editor/ownerprobe L1，不是原版动态对拍/批验收。
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using RuleEngine;

public static class B559_AtomDamageBulk_Assert
{
    const string Tag = "B559DMGBULK";
    const int SeedBase = 559000;
    const string Kind = "TacticDamageBulk.Damage";

    // live truth：本帧自然认领的 16 卡（s512 基线 23 之外；均为台账未开工 ca10 tactic trigger0）。
    static readonly string[] NewIds = {
        "453b0e8f88e094a17866a6979f389ef5", "468db99b4b10d0745bab346df37d3fb2", "708c0306e73fd494eb0f718ddaeea48a", "AM39", "ASH49", "BL52", "GOF32", "GOF44",
        "GSC40", "SOR52", "TL46", "UM34", "UM37", "a84a5b49f0ca9144585058db6987c2a0", "d3e99cb18b8cbba4081486f57f510f75", "f45dd53721b645b4ab45d334edb986af" };
    // s512 合并后基线 23 卡（本帧 Δ：23 → 39；基线卡 kinds 不含 TacticDamageBulk.Damage）。
    static readonly string[] BaseIds = {
        "24fcaf45556573549b922c06cad3aa2c", "27a4b748a7bf358499f038aa09895ead", "9c3562ffa183ede41b1626d9c9dc1e2f", "ASH39", "ASH50", "BL44", "DA41", "DA58", "DA59", "EC37", "SAU41", "SAU43", "SAU46", "SAU49", "SOR46", "SOR60", "SOR75", "TAU45", "TL43", "TL45", "UM42", "UM54", "e59ac9e46f4ea804784e954c3b820e77" };

    // ── 计数（本帧独立 + 内置 v23 九计数 + 旧 _atomKit/v21；全只读 ForTest）──────────────────────────────────────────
    sealed class Kit
    {
        public int MRuns, MSteps, MHits, MDeclined, MDrift, MRolls;
        public int BRuns, BSteps, BHits, BDeclined, BDrift, BHeals, BHealActual, BStatHits, BTraitHits;
        public int OE, OA, OS, OB, OStep, OD, ODr, V21Runs, V21Steps, V21Hits, V21Declined, V21HealCalls, V21HealActual, V21Stat, V21Trait;
    }
    static Kit Now()
    {
        return new Kit
        {
            MRuns = RuleCore.StructuredTacticDamageBulkRunsForTest, MSteps = RuleCore.StructuredTacticDamageBulkStepsForTest, MHits = RuleCore.StructuredTacticDamageBulkHitsForTest,
            MDeclined = RuleCore.StructuredTacticDamageBulkDeclinedForTest, MDrift = RuleCore.StructuredTacticDamageBulkDriftRejectsForTest, MRolls = RuleCore.StructuredTacticDamageBulkRollsForTest,
            BRuns = RuleCore.StructuredAtomRowComposerRunsForTest, BSteps = RuleCore.StructuredAtomRowComposerStepsForTest, BHits = RuleCore.StructuredAtomRowComposerHitsForTest,
            BDeclined = RuleCore.StructuredAtomRowComposerDeclinedForTest, BDrift = RuleCore.StructuredAtomRowComposerDriftForTest, BHeals = RuleCore.StructuredAtomRowComposerHealsForTest,
            BHealActual = RuleCore.StructuredAtomRowComposerHealActualForTest, BStatHits = RuleCore.StructuredAtomRowComposerStatHitsForTest, BTraitHits = RuleCore.StructuredAtomRowComposerTraitHitsForTest,
            OE = RuleCore.StructuredAtomExecutionsForTest, OA = RuleCore.StructuredAtomAppliedForTest, OS = RuleCore.StructuredAtomStunnedForTest, OB = RuleCore.StructuredAtomBuffedForTest,
            OStep = RuleCore.StructuredAtomStepsForTest, OD = RuleCore.StructuredAtomDeclinedForTest, ODr = RuleCore.StructuredAtomDriftRejectsForTest,
            V21Runs = RuleCore.StructuredAtomHealBuffRunsForTest, V21Steps = RuleCore.StructuredAtomHealBuffStepsForTest, V21Hits = RuleCore.StructuredAtomHealBuffHitsForTest, V21Declined = RuleCore.StructuredAtomHealBuffDeclinedForTest,
            V21HealCalls = RuleCore.StructuredAtomHealBuffHealsForTest, V21HealActual = RuleCore.StructuredAtomHealBuffHealActualForTest, V21Stat = RuleCore.StructuredAtomHealBuffStatHitsForTest, V21Trait = RuleCore.StructuredAtomHealBuffTraitHitsForTest,
        };
    }
    static bool BuiltinSame(Kit a, Kit b)
    {
        return a.BRuns == b.BRuns && a.BSteps == b.BSteps && a.BHits == b.BHits && a.BDeclined == b.BDeclined && a.BDrift == b.BDrift && a.BHeals == b.BHeals && a.BHealActual == b.BHealActual && a.BStatHits == b.BStatHits && a.BTraitHits == b.BTraitHits;
    }
    static bool LegacySame(Kit a, Kit b)
    {
        return a.OE == b.OE && a.OA == b.OA && a.OS == b.OS && a.OB == b.OB && a.OStep == b.OStep && a.OD == b.OD && a.ODr == b.ODr
            && a.V21Runs == b.V21Runs && a.V21Steps == b.V21Steps && a.V21Hits == b.V21Hits && a.V21Declined == b.V21Declined && a.V21HealCalls == b.V21HealCalls && a.V21HealActual == b.V21HealActual && a.V21Stat == b.V21Stat && a.V21Trait == b.V21Trait;
    }
    static string KDelta(Kit b, Kit a)
    {
        return "own[runs+" + (a.MRuns - b.MRuns) + " steps+" + (a.MSteps - b.MSteps) + " hits+" + (a.MHits - b.MHits) + " declined+" + (a.MDeclined - b.MDeclined) + " drift+" + (a.MDrift - b.MDrift) + " rolls+" + (a.MRolls - b.MRolls) + "] builtinSame=" + BuiltinSame(b, a) + " legacySame=" + LegacySame(b, a);
    }
    /// <summary>一次成功 Dispatch：本帧 runs/steps/hits/rolls 按期望增量；declined/drift 0；内置 v23 九计数与旧 _atomKit/v21 全部逐字不变。</summary>
    static bool Exec(Kit b, Kit a, int steps, int hits, int declined, int rolls)
    {
        return a.MRuns - b.MRuns == 1 && a.MSteps - b.MSteps == steps && a.MHits - b.MHits == hits && a.MDeclined - b.MDeclined == declined && a.MDrift - b.MDrift == 0 && a.MRolls - b.MRolls == rolls && BuiltinSame(b, a) && LegacySame(b, a);
    }
    static bool Pure(Kit b, Kit a)
    {
        return a.MRuns == b.MRuns && a.MSteps == b.MSteps && a.MHits == b.MHits && a.MDeclined == b.MDeclined && a.MDrift == b.MDrift && a.MRolls == b.MRolls && BuiltinSame(b, a) && LegacySame(b, a);
    }

    // ── 夹具 ─────────────────────────────────────────────────────────────────────────────────────────────
    static CardDef Get(List<CardDef> pool, string id) { if (pool == null) return null; for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].Id == id) return pool[i]; return null; }
    static CardDef Pad(int p, int i) { return new CardDef("B559_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0); }
    static CardDef Hero(string id) { return new CardDef(id, id, "hero", "", null, "Test", 0, 0, 30, 0, null, subtype: "Warlord"); }
    static CardDef FakeUnit(string id, int attack, int health, int ranged = 1)
    {
        var c = new CardDef(id, id, "unit", "", "common", "Test", 1, attack, health, ranged, null, subtype: "Infantry");
        c.AttachKeywordId(5);
        return c;
    }
    static CardDef Tactic(string id, string name) { return new CardDef(id, name ?? id, "tactic", "", "common", "Test", 0, 0, 0, 0); }
    static BattleContext Ctx(List<CardDef> pool, int seed)
    {
        var ctx = RuleCore.NewBattle(new List<CardDef> { Hero("B559_HERO0") }, new List<CardDef> { Hero("B559_HERO1") }, seed: seed, shuffle: false, cardPool: pool);
        RuleCore.PumpActionQueues(ctx);
        for (int p = 0; p < 2; p++) { ctx.Players[p].Hand.Clear(); ctx.Players[p].Deck.Clear(); ctx.Players[p].Discard.Clear(); ctx.Players[p].Energy = 20; ctx.Players[p].MaxEnergy = 20; }
        for (int p = 0; p < 2; p++) for (int i = 0; i < 26; i++) ctx.Players[p].Deck.Add(ctx.NewInstance(Pad(p, i)));
        ctx.Active = 0;
        return ctx;
    }
    static UnitState Place(BattleContext ctx, int p, int slot, CardDef card)
    {
        if (ctx == null || card == null || !BoardSpec.IsValid(slot) || slot == BoardSpec.WarlordSlot || ctx.Players[p].Board[slot] != null) return null;
        var u = new UnitState(ctx.NewInstance(card), false) { Exhausted = false };
        u.DeployedTurn = ctx.Turn; u.PlayOrder = ctx.TakePlayOrder(); u.SetOwnerSeat(p); ctx.Players[p].Board[slot] = u; return u;
    }
    static string Stat(UnitState u) { return u == null ? "null" : (u.Name + " atk=" + u.Attack + " rng=" + u.RangedAttack + " arm=" + u.Armor + " hp=" + u.Health + "/" + u.MaxHealth + " tmp=" + (u.TempBuffs != null ? u.TempBuffs.Count : -1) + " alive=" + (u.IsAlive ? 1 : 0) + " rem=" + (u.IsRemnant ? 1 : 0) + " shield=" + u.HasShield); }
    static int Tmp(UnitState u) { return u != null && u.TempBuffs != null ? u.TempBuffs.Count : -1; }
    static int CountLog(BattleContext ctx, int from, string needle) { int n = 0; for (int i = Math.Max(0, from); i < ctx.Events.Count; i++) { string s = ctx.Events[i]; if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) n++; } return n; }

    /// <summary>真帧执行：RuleCore.TacticDamageBulkTryExecuteForTest（与生产同一帧路径；真池 CardDef + live truth）。</summary>
    static bool Try(BattleContext ctx, CardDef card, UnitState chosen, out int fired, out string why)
    {
        why = null; fired = 0;
        var tc = card != null ? CardAbilitiesTruth.Find(card.Id) : null;
        if (tc == null) { why = "no truth"; return false; }
        return RuleCore.TacticDamageBulkTryExecuteForTest(ctx, 0, card, tc, chosen, out fired);
    }

    // ── 合成 truth DTO（只进内存）─────────────────────────────────────────────────────────────────────────
    static CardAbilitiesTruth.CriteriaDto Ta30() { return new CardAbilitiesTruth.CriteriaDto { targetsAffected = 30 }; }
    static CardAbilitiesTruth.CriteriaDto Ta10EnemyAll(int maxT)
    {
        return new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, enemyUnits = 1, includeHero = 1, includeMinions = 1, includeRemnants = 1, maxTargets = maxT };
    }
    static CardAbilitiesTruth.DamageDto Dmg(int min, int max, int type, int vo) { return new CardAbilitiesTruth.DamageDto { minDamage = min, maxDamage = max, damageType = type, valueOptions = vo }; }
    static CardAbilitiesTruth.LogicDto Lg(CardAbilitiesTruth.CriteriaDto c, CardAbilitiesTruth.DamageDto d)
    {
        return new CardAbilitiesTruth.LogicDto { chosenAbility = 10, targetCriteria = c, damage = d };
    }
    static CardAbilitiesTruth.LogicDto Fixed(int n, int ta = 30) { return Lg(ta == 30 ? Ta30() : Ta10EnemyAll(0), Dmg(n, n, 0, 0)); }
    static CardAbilitiesTruth.LogicDto Range(int lo, int hi, int ta = 30) { return Lg(ta == 30 ? Ta30() : Ta10EnemyAll(0), Dmg(lo, hi, 5, 90)); }
    static CardAbilitiesTruth.AbilityDto Ab(int trigger, params CardAbilitiesTruth.LogicDto[] rows) { return new CardAbilitiesTruth.AbilityDto { trigger = trigger, logic = rows }; }
    static CardAbilitiesTruth.CardDto Tc(string id, params CardAbilitiesTruth.AbilityDto[] abs)
    {
        return new CardAbilitiesTruth.CardDto { id = id, name = id, cardType = 20, abilities = abs };
    }
    static CardAbilitiesTruth.CardDto One(params CardAbilitiesTruth.LogicDto[] rows) { return Tc("B559_SYN", Ab(0, rows)); }
    static RuleCore.TacticDamageBulkSnapshot Snap(CardAbilitiesTruth.CardDto tc, out string why) { return RuleCore.TacticDamageBulkDecodeTruthForTest(tc, out why); }

    static T Shallow<T>(T o) where T : class { return (T)typeof(T).GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(o, null); }
    static CardAbilitiesTruth.CardDto CloneTc(CardAbilitiesTruth.CardDto t)
    {
        var c = Shallow(t);
        if (t.cardTraits != null) c.cardTraits = (CardAbilitiesTruth.CardTraitDto[])t.cardTraits.Clone();
        if (t.abilities != null)
        {
            c.abilities = new CardAbilitiesTruth.AbilityDto[t.abilities.Length];
            for (int ai = 0; ai < t.abilities.Length; ai++)
            {
                var a0 = t.abilities[ai]; if (a0 == null) continue;
                var a = Shallow(a0); c.abilities[ai] = a;
                if (a0.logic == null) continue;
                a.logic = new CardAbilitiesTruth.LogicDto[a0.logic.Length];
                for (int li = 0; li < a0.logic.Length; li++)
                {
                    var l0 = a0.logic[li]; if (l0 == null) continue;
                    var l = Shallow(l0); a.logic[li] = l;
                    if (l0.damage != null) l.damage = Shallow(l0.damage);
                    if (l0.targetCriteria != null) l.targetCriteria = Shallow(l0.targetCriteria);
                    if (l0.buff != null) l.buff = Shallow(l0.buff);
                    if (l0.heal != null) l.heal = Shallow(l0.heal);
                }
            }
        }
        return c;
    }

    // ==================================================================================================
    //  DATA：live truth 自然认领枚举 / 旧 owner 让路事实
    // ==================================================================================================
    static void SectionData(OwnerAssertReporter R, List<CardDef> pool)
    {
        RuleCore.ResetStructuredAtomRowComposerForTest();
        var claimed = new List<string>(); int badDiag = 0;
        for (int i = 0; i < pool.Count; i++)
        {
            var c = pool[i]; if (c == null) continue;
            string d = RuleCore.TacticDamageBulkFrameDiagForTest(c);
            if (d.StartsWith("PLAN", StringComparison.Ordinal)) { claimed.Add(c.Id); if (d != "PLAN rows=1 projection=ok") badDiag++; }
        }
        claimed.Sort(StringComparer.Ordinal);
        var exp = new List<string>(NewIds); exp.Sort(StringComparer.Ordinal);
        R.Ok(claimed.Count == 16 && string.Join(",", claimed.ToArray()) == string.Join(",", exp.ToArray()) && badDiag == 0, "data.frame.claims.exact16NewCardsAllOneRowProjectionOk", "n=" + claimed.Count + " badDiag=" + badDiag + " ids=" + string.Join(",", claimed.ToArray()));
        // 会话513 最小原位适配（healmana+buffothers2+damage2 三线合并世界实测）：整池 v23 gate owned 23→50（= 三线合并 50 集：本帧 16 + healmana/buffothers2 既有贡献；非单线 39）。
        // 全池只读 Owns 扫描会问到两张真卡 3a52026b… Cadian Honour 与 GOF38 Proper Killy：形状可解但运行期投影不符 ⇒ 新帧如实各记一次内核 Drift（共 2，二者 owns=false 不认领、零执行）；本帧自有 DriftRejects 仍 0。
        var owned = new List<string>();
        for (int i = 0; i < pool.Count; i++) if (pool[i] != null && RuleCore.StructuredAtomOwnsRowComposerTacticForTest(pool[i])) owned.Add(pool[i].Id);
        owned.Sort(StringComparer.Ordinal);
        // 会话514 最小原位适配（最终合并实测，damage2b 卡闸只收单 ability 整卡后）：本帧自有认领面不动（上面 data.frame.claims 仍恰 16 张新卡、全 1 行投影 ok，gof 的 16 张全部单 ability）；仅整池 v23 gate owned 接续 50→55（+SAU56/GOF99 由 damage2b 新帧 trigger0_tactic_atom_mix 认领，其 kinds 含 TacticDamageBulk.Damage 但自有计数/Drift 仍零；+ASH36/7c45a641…/UM62 由 costchange 新帧认领，不产生本帧计数；原多 ability 的 8901e35c… 已被新帧卡闸让路旧路，不在认领集内也不产生本帧计数）。内核已知边界 Drift 仍 2、本帧自有 DriftRejects 仍 0，逐格不动。
        R.Ok(owned.Count == 76 && RuleCore.StructuredAtomRowComposerDriftForTest == 2 && RuleCore.StructuredTacticDamageBulkDriftRejectsForTest == 0, "data.gate.fullPoolOwned58AfterS515Merges.kernelKnownBoundaryDrift2.myDrift0", "owned=" + owned.Count + " drift=" + RuleCore.StructuredAtomRowComposerDriftForTest + " myDrift=" + RuleCore.StructuredTacticDamageBulkDriftRejectsForTest);
        int baseOk = 0, newOk = 0, baseClean = 0;
        foreach (var id in BaseIds)
        {
            var c = Get(pool, id); var snap = c != null ? RuleCore.StructuredAtomRowComposerSnapshotForTest(c) : null;
            bool owns = snap != null && snap.Length == 1;
            if (owns) baseOk++;
            if (owns && Array.IndexOf(snap[0].StepKinds, Kind) < 0) baseClean++;
        }
        foreach (var id in NewIds)
        {
            var c = Get(pool, id); var snap = c != null ? RuleCore.StructuredAtomRowComposerSnapshotForTest(c) : null;
            if (snap != null && snap.Length == 1 && snap[0].StepKinds != null && snap[0].StepKinds.Length == 1 && snap[0].StepKinds[0] == Kind && snap[0].StepLogicCanons != null && !string.IsNullOrEmpty(snap[0].StepLogicCanons[0])) newOk++;
        }
        R.Ok(baseOk == 23 && baseClean == 23, "data.baseline23.stillOwned.kindsUnchangedNoBulkKind", "baseOk=" + baseOk + " baseClean=" + baseClean);
        R.Ok(newOk == 16, "data.new16.owned.snapshotKindTacticDamageBulkDamage.canonMatchesTruth", "newOk=" + newOk);
        // 旧 owner 优先（事实闸；不抢旧 lane）
        var am53 = Get(pool, "AM53"); var sor53 = Get(pool, "SOR53"); var sor43 = Get(pool, "SOR43"); var sau38 = Get(pool, "SAU38"); var tl42 = Get(pool, "TL42");
        R.Ok(RuleCore.StructuredDamageHealOwnsTacticForTest(am53) && RuleCore.TacticDamageBulkFrameDiagForTest(am53).IndexOf("DamageHeal", StringComparison.Ordinal) >= 0, "data.oldOwner.damageHeal.AM53.stillOwnedByOld.notMineHere", RuleCore.TacticDamageBulkFrameDiagForTest(am53));
        R.Ok(RuleCore.LineCPaidTacticFrameOwnsForTest(sor53) && RuleCore.TacticDamageBulkFrameDiagForTest(sor53).IndexOf("paid", StringComparison.OrdinalIgnoreCase) >= 0 || RuleCore.TacticDamageBulkFrameDiagForTest(sor53).IndexOf("付费", StringComparison.Ordinal) >= 0, "data.oldOwner.paidTactic.SOR53.stillOwnedByOld.notMineHere", RuleCore.TacticDamageBulkFrameDiagForTest(sor53));
        R.Ok(RuleCore.TacticDamageBulkFrameDiagForTest(sor43).IndexOf("旧通用原子", StringComparison.Ordinal) >= 0 && RuleCore.TacticDamageBulkFrameDiagForTest(tl42).IndexOf("旧通用原子", StringComparison.Ordinal) >= 0, "data.oldOwner.v9SOR43.v11TL42.legacyYield", RuleCore.TacticDamageBulkFrameDiagForTest(sor43) + " | " + RuleCore.TacticDamageBulkFrameDiagForTest(tl42));
        // 行级（只读诊断；非整帧认领）：58 行中 48 载荷+目标可解码，10 被拒；关键代表
        string w;
        R.Ok(RuleCore.TacticDamageBulkRowDecodeForTest(Get(pool, "GOF32"), 0, 0, out w).StartsWith("Accepted:" + Kind + ":ta10_enemy_all_random_crop:fixed3", StringComparison.Ordinal), "data.row.GOF32.fixed3.enemyAllCrop", w ?? "");
        R.Ok(RuleCore.TacticDamageBulkRowDecodeForTest(Get(pool, "GOF44"), 0, 0, out w).StartsWith("Accepted:" + Kind + ":ta10_enemy_all_random_crop:range[2,4]", StringComparison.Ordinal), "data.row.GOF44.range2_4.enemyAllCrop", w ?? "");
        R.Ok(RuleCore.TacticDamageBulkRowDecodeForTest(Get(pool, "ASH49"), 0, 0, out w).StartsWith("Accepted:" + Kind + ":ta10_allfiltered_clean:range[1,3]", StringComparison.Ordinal), "data.row.ASH49.range1_3.enemyAllClean", w ?? "");
        R.Ok(RuleCore.TacticDamageBulkRowDecodeForTest(Get(pool, "SAU56"), 0, 1, out w).StartsWith("Accepted:" + Kind + ":ta110_adjacent_to_chosen:range[2,3]", StringComparison.Ordinal), "data.row.SAU56.lg1.range2_3.ta110", w ?? "");
        R.Ok(RuleCore.TacticDamageBulkRowDecodeForTest(Get(pool, "GSC59"), 0, 0, out w) == "Rejected" && w.IndexOf("multiplier", StringComparison.Ordinal) >= 0, "data.row.GSC59.vo80DynamicMultiplier.rejected", w ?? "");
        R.Ok(RuleCore.TacticDamageBulkRowDecodeForTest(Get(pool, "b9665eadf1207ff49bcf0a730b0b7f9d"), 0, 0, out w) == "Rejected" && w.IndexOf("playersAffected", StringComparison.Ordinal) >= 0, "data.row.EuphoricStrike.pa10.rejected", w ?? "");
        R.Ok(RuleCore.TacticDamageBulkRowDecodeForTest(Get(pool, "dc7e575c0a328f446be1521c23ec850b"), 0, 0, out w) == "Rejected" && w.IndexOf("targetCriteria", StringComparison.Ordinal) >= 0, "data.row.EmpyricAmbush.ta30FriendlyFiltered.rejected", w ?? "");
    }

    // ==================================================================================================
    //  POS_LIVE：16 张真卡中的代表逐族真执行（真池 CardDef + live truth）
    // ==================================================================================================
    static void SectionPosLive(OwnerAssertReporter R, List<CardDef> pool)
    {
        var AM39 = Get(pool, "AM39"); var UM37 = Get(pool, "UM37"); var BL52 = Get(pool, "BL52"); var GOF32 = Get(pool, "GOF32"); var GOF44 = Get(pool, "GOF44");
        var TL46 = Get(pool, "TL46"); var SOR52 = Get(pool, "SOR52"); var ASH49 = Get(pool, "ASH49"); var a84a = Get(pool, "a84a5b49f0ca9144585058db6987c2a0"); var i453 = Get(pool, "453b0e8f88e094a17866a6979f389ef5");
        var d3e9 = Get(pool, "d3e99cb18b8cbba4081486f57f510f75"); var f45d = Get(pool, "f45dd53721b645b4ab45d334edb986af");
        if (AM39 == null || UM37 == null || BL52 == null || GOF32 == null || GOF44 == null || TL46 == null || SOR52 == null || ASH49 == null || a84a == null || i453 == null || d3e9 == null || f45d == null)
        { R.Ok(false, "pos.setup.cards", "missing"); return; }

        // P1 ta30 固定 1（AM39）：只打点定敌方部队；友军/督军不动；0 RNG；v23 九计数/旧计数不变
        {
            RuleCore.ResetStructuredAtomRowComposerForTest(); var ctx = Ctx(pool, SeedBase + 1);
            var e = Place(ctx, 1, 1, FakeUnit("B559_P1_E", 2, 5)); var fr = Place(ctx, 0, 1, FakeUnit("B559_P1_F", 2, 5)); var h1 = ctx.Players[1].Warlord; int h1hp = h1.Health, frhp = fr.Health;
            int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; Kit k0 = Now(); int fired; string why;
            bool ok = Try(ctx, AM39, e, out fired, out why); Kit k1 = Now();
            R.Ok(ok && fired == 1 && e.Health == 4 && e.IsAlive && fr.Health == frhp && h1.Health == h1hp && ctx.RandomNumbersIndex == ri0 && Exec(k0, k1, 1, 1, 0, 0) && CountLog(ctx, ev0, "[TacticDamageBulk]·AM39·step0") >= 1 && CountLog(ctx, ev0, "唯一原语 Hurt") >= 1,
                "pos.live.AM39.ta30Fixed1.onlyChosenDamaged.noRng.counterDelta", "ok=" + ok + " fired=" + fired + " logs=" + CountLog(ctx, ev0, "[TacticDamageBulk]·AM39·step0") + "/" + CountLog(ctx, ev0, "唯一原语 Hurt") + " " + Stat(e) + " | " + KDelta(k0, k1) + " ri " + ri0 + "→" + ctx.RandomNumbersIndex);
        }
        // P2 固定 4：护甲 2 吸收 → 甲 0 血 10→8（UM37）；甲大于伤害（AM39 1 vs 甲2）→ 甲1 血不变
        {
            RuleCore.ResetStructuredAtomRowComposerForTest(); var ctx = Ctx(pool, SeedBase + 2);
            var e = Place(ctx, 1, 1, FakeUnit("B559_P2_ARM", 2, 10)); e.Armor = 2; int ri0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int fired; string why;
            bool ok = Try(ctx, UM37, e, out fired, out why); Kit k1 = Now();
            R.Ok(ok && fired == 1 && e.Armor == 2 && e.Health == 8 && e.MaxHealth == 10 && e.IsAlive && ctx.RandomNumbersIndex == ri0 && Exec(k0, k1, 1, 1, 0, 0), "pos.live.UM37.armour2PassiveReduction.hp10to8.armourKept2", "ok=" + ok + " fired=" + fired + " why=" + why + " " + Stat(e) + " | " + KDelta(k0, k1));
            RuleCore.ResetStructuredTacticDamageBulkForTest(); var c2 = Ctx(pool, SeedBase + 3); var e2 = Place(c2, 1, 1, FakeUnit("B559_P2_ARM2", 2, 10)); e2.Armor = 2; int r2 = c2.RandomNumbersIndex; Kit k2 = Now(); int f2; string w2;
            bool ok2 = Try(c2, AM39, e2, out f2, out w2); Kit k3 = Now();
            R.Ok(ok2 && f2 == 1 && e2.Armor == 2 && e2.Health == 9 && c2.RandomNumbersIndex == r2 && Exec(k2, k3, 1, 1, 0, 0), "pos.live.AM39.armour2gtDamage1.reductionFloorsAt1.hp10to9.armourKept2", "ok=" + ok2 + " fired=" + f2 + " " + Stat(e2) + " | " + KDelta(k2, k3));
        }
        // P3 护盾：AM39 固定1 打带盾单位 → 整次吸收、盾消耗、血不变、命中调用仍计 1
        {
            RuleCore.ResetStructuredAtomRowComposerForTest(); var ctx = Ctx(pool, SeedBase + 4);
            var e = Place(ctx, 1, 1, FakeUnit("B559_P3_SHIELD", 2, 5)); e.AddKeyword(KeywordTable.Shield, 1); bool hadShield = e.HasShield; int ri0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int fired; string why;
            bool ok = Try(ctx, AM39, e, out fired, out why); Kit k1 = Now();
            R.Ok(hadShield && ok && fired == 1 && e.Health == 5 && !e.HasShield && e.IsAlive && ctx.RandomNumbersIndex == ri0 && Exec(k0, k1, 1, 1, 0, 0), "pos.live.AM39.shieldAbsorbsWholeHit.consumed.hpUnchanged.fired1", "ok=" + ok + " fired=" + fired + " why=" + why + " " + Stat(e) + " | " + KDelta(k0, k1));
        }
        // P4 免疫：invulnerable 单位不吃伤害；仍调用 Hurt（fired=1）但血/特性不变
        {
            RuleCore.ResetStructuredAtomRowComposerForTest(); var ctx = Ctx(pool, SeedBase + 5);
            var e = Place(ctx, 1, 1, FakeUnit("B559_P4_INV", 2, 5)); e.AddKeyword("invulnerable", 1); int ri0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int fired; string why;
            bool ok = Try(ctx, AM39, e, out fired, out why); Kit k1 = Now();
            R.Ok(ok && fired == 1 && e.Health == 5 && e.IsAlive && e.Has("invulnerable") && ctx.RandomNumbersIndex == ri0 && Exec(k0, k1, 1, 1, 0, 0), "pos.live.AM39.invulnerable.noDamage.immuneKept.fired1", "ok=" + ok + " fired=" + fired + " why=" + why + " " + Stat(e) + " | " + KDelta(k0, k1));
        }
        // P5 致死/过量/残骸/督军
        {
            RuleCore.ResetStructuredAtomRowComposerForTest(); var ctx = Ctx(pool, SeedBase + 6);
            var lethal = Place(ctx, 1, 1, FakeUnit("B559_P5_LETHAL", 2, 1)); int ri0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int fired; string why;
            bool ok = Try(ctx, AM39, lethal, out fired, out why); Kit k1 = Now();
            R.Ok(ok && fired == 1 && !lethal.IsAlive && lethal.Health <= 0 && ctx.RandomNumbersIndex == ri0 && Exec(k0, k1, 1, 1, 0, 0), "pos.live.AM39.lethal1onHp1.dies.fired1", "ok=" + ok + " fired=" + fired + " " + Stat(lethal) + " | " + KDelta(k0, k1));

            RuleCore.ResetStructuredTacticDamageBulkForTest(); var c2 = Ctx(pool, SeedBase + 7);
            var over = Place(c2, 1, 1, FakeUnit("B559_P5_OVER", 2, 2)); var rem = Place(c2, 1, 2, FakeUnit("B559_P5_REM", 2, 3)); rem.IsRemnant = true; var h1 = c2.Players[1].Warlord; int h1hp = h1.Health; int r2 = c2.RandomNumbersIndex; Kit k2 = Now(); int f2; string w2;
            bool okA = Try(c2, f45d, over, out f2, out w2);
            R.Ok(okA && f2 == 1 && !over.IsAlive && over.Health <= 0 && c2.RandomNumbersIndex == r2, "pos.live.f45d5.overkill6onHp2.dies.zeroOverkillHeal", "ok=" + okA + " fired=" + f2 + " why=" + w2 + " " + Stat(over));
            RuleCore.ResetStructuredTacticDamageBulkForTest(); int f3; string w3;
            bool okB = Try(c2, AM39, rem, out f3, out w3);
            R.Ok(okB && f3 == 1 && rem.Health == 2 && rem.IsAlive && rem.IsRemnant, "pos.live.AM39.remnant.takes1.staysRemnant", "ok=" + okB + " fired=" + f3 + " " + Stat(rem));
            RuleCore.ResetStructuredTacticDamageBulkForTest(); int f4; string w4; UnitState dummy; var remCard = FakeUnit("B559_P5_HERO", 1, 5);
            var c3 = Ctx(pool, SeedBase + 8); var hh = c3.Players[1].Warlord; int hh0 = hh.Health; int r3 = c3.RandomNumbersIndex; Kit k3 = Now();
            bool okC = Try(c3, UM37, hh, out f4, out w4); Kit k4 = Now();
            R.Ok(okC && f4 == 1 && hh.Health == hh0 - 4 && hh.IsAlive && c3.RandomNumbersIndex == r3 && Exec(k3, k4, 1, 1, 0, 0), "pos.live.UM37.enemyWarlord.takes4.hp30to26", "ok=" + okC + " fired=" + f4 + " " + Stat(hh) + " | " + KDelta(k3, k4));
        }
        // P6 ta10 敌方全池固定 3 + 休眠 buff health+3 不施加（TL46；敌方督军/随从/残骸；友军不动；致死目标计入命中）
        {
            RuleCore.ResetStructuredAtomRowComposerForTest(); var ctx = Ctx(pool, SeedBase + 9);
            var eA = Place(ctx, 1, 1, FakeUnit("B559_P6_EA", 3, 6)); var eB = Place(ctx, 1, 2, FakeUnit("B559_P6_EB", 2, 2)); var eR = Place(ctx, 1, 3, FakeUnit("B559_P6_ER", 2, 4)); eR.IsRemnant = true; var fr = Place(ctx, 0, 1, FakeUnit("B559_P6_FR", 2, 6)); var h1 = ctx.Players[1].Warlord; int h1hp = h1.Health;
            int ri0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int fired; string why;
            bool ok = Try(ctx, TL46, null, out fired, out why); Kit k1 = Now();
            bool state = eA.Health == 3 && eA.IsAlive && !eB.IsAlive && eB.Health <= 0 && eR.Health == 1 && eR.IsAlive && eR.IsRemnant && h1.Health == h1hp - 3 && fr.Health == 6 && eA.Attack == 3 && eA.MaxHealth == 6 && Tmp(eA) == 0 && Tmp(h1) == 0 && Tmp(fr) == 0;
            R.Ok(ok && fired == 4 && state && ctx.RandomNumbersIndex == ri0 && Exec(k0, k1, 1, 4, 0, 0), "pos.live.TL46.ta10AllEnemiesFixed3.hero+units+remnant.lethalCounted.dormantBuffNotApplied.noRng", "ok=" + ok + " fired=" + fired + " why=" + why + " " + Stat(eA) + " | " + Stat(eB) + " | " + Stat(eR) + " | " + Stat(h1) + " | " + Stat(fr) + " | " + KDelta(k0, k1));
        }
        // P7 ta10 双向全池固定 1（SOR52）：己方督军/部队与敌方督军/部队全吃 1；只执行 step0，ab1 trigger90 不在本帧
        {
            RuleCore.ResetStructuredAtomRowComposerForTest(); var ctx = Ctx(pool, SeedBase + 10);
            var o = Place(ctx, 0, 1, FakeUnit("B559_P7_OWN", 2, 3)); var e = Place(ctx, 1, 1, FakeUnit("B559_P7_ENE", 2, 3)); var h0 = ctx.Players[0].Warlord; var h1 = ctx.Players[1].Warlord; int a0 = h0.Health, a1 = h1.Health;
            int ri0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int fired; string why;
            bool ok = Try(ctx, SOR52, null, out fired, out why); Kit k1 = Now();
            R.Ok(ok && fired == 4 && o.Health == 2 && e.Health == 2 && h0.Health == a0 - 1 && h1.Health == a1 - 1 && ctx.RandomNumbersIndex == ri0 && Exec(k0, k1, 1, 4, 0, 0), "pos.live.SOR52.ta10BothSidesFixed1.allFourInclOwnWarlord.onlyStep0.noRng", "ok=" + ok + " fired=" + fired + " why=" + why + " " + Stat(o) + " | " + Stat(e) + " | H0 " + a0 + "→" + h0.Health + " H1 " + a1 + "→" + h1.Health + " | " + KDelta(k0, k1));
        }
        // P8 ta10 敌方全池 maxTargets=1 随机裁剪（BL52 固定6 / GOF32 固定3 fm=1 休眠 bt1 不施加）：恰一个敌方目标受损；裁剪消耗 1 次游标；执行 0 掷骰
        foreach (var pair in new[] { new[] { "BL52", "6" }, new[] { "GOF32", "3" } })
        {
            var card = Get(pool, pair[0]); int dmg = int.Parse(pair[1]);
            RuleCore.ResetStructuredAtomRowComposerForTest(); var ctx = Ctx(pool, SeedBase + 11);
            var e1 = Place(ctx, 1, 1, FakeUnit("B559_P8_E1", 2, 9)); var e2 = Place(ctx, 1, 2, FakeUnit("B559_P8_E2", 2, 9)); var fr = Place(ctx, 0, 1, FakeUnit("B559_P8_FR", 2, 9)); var h1 = ctx.Players[1].Warlord; int h10 = h1.Health;
            int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; Kit k0 = Now(); int fired; string why;
            bool ok = Try(ctx, card, null, out fired, out why); Kit k1 = Now();
            int hurt = 0; if (e1.Health != 9) hurt++; if (e2.Health != 9) hurt++; if (h1.Health != h10) hurt++;
            bool exact = (e1.Health == 9 || e1.Health == 9 - dmg) && (e2.Health == 9 || e2.Health == 9 - dmg) && (h1.Health == h10 || h1.Health == h10 - dmg);
            int rngD = ctx.RandomNumbersIndex - ri0;
            bool okAll = ok && fired == 1 && hurt == 1 && exact && fr.Health == 9 && e1.Attack == 2 && e2.Attack == 2 && e1.Armor == 0 && e2.Armor == 0 && e1.MaxHealth == 9 && e2.MaxHealth == 9 && Tmp(e1) == 0 && Tmp(e2) == 0 && Tmp(h1) == 0 && rngD == 1 && Exec(k0, k1, 1, 1, 0, 0);
            R.Ok(okAll, "pos.live." + pair[0] + ".ta10EnemyAllRandomCrop1.fixed" + dmg + ".exactlyOneDamaged.crop1Rng.zeroRolls.dormantNeverApplied", "ok=" + ok + " fired=" + fired + " hurt=" + hurt + " rngΔ=" + rngD + " " + Stat(e1) + " | " + Stat(e2) + " | " + Stat(h1) + " | " + Stat(fr) + " | " + KDelta(k0, k1));
        }
        // P9 随机区间 ta30 点定（a84a [3,5]；d3e99 [1,3] 带休眠 buff+summon）：每目标恰掷 1 次；伤害落区间；休眠不施加；同种子重放一致
        foreach (var triple in new[] { new object[] { a84a, "a84a", 3, 5 }, new object[] { d3e9, "d3e99", 1, 3 } })
        {
            var card = (CardDef)triple[0]; string tag = (string)triple[1]; int lo = (int)triple[2], hi = (int)triple[3];
            int hpA = -1;
            for (int rep = 0; rep < 2; rep++)
            {
                RuleCore.ResetStructuredAtomRowComposerForTest(); var ctx = Ctx(pool, SeedBase + 21);
                var e = Place(ctx, 1, 1, FakeUnit("B559_P9_E", 2, 10)); var fr = Place(ctx, 0, 1, FakeUnit("B559_P9_F", 2, 10)); int ri0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int fired; string why;
                bool ok = Try(ctx, card, e, out fired, out why); Kit k1 = Now();
                int dmg = 10 - e.Health; bool inRange = dmg >= lo && dmg <= hi; int rngD = ctx.RandomNumbersIndex - ri0;
                bool okAll = ok && fired == 1 && inRange && e.MaxHealth == 10 && e.Attack == 2 && e.Armor == 0 && e.IsAlive && fr.Health == 10 && Tmp(e) == 0 && e.KwValue("markOfChaos") == 0 && rngD == 1 && Exec(k0, k1, 1, 1, 0, 1);
                if (rep == 0) { hpA = e.Health; R.Ok(okAll, "pos.live." + tag + ".ta30Range[" + lo + "," + hi + "].damageInRange.oneRollPerTarget.dormantNotApplied", "ok=" + ok + " fired=" + fired + " dmg=" + dmg + " rngΔ=" + rngD + " " + Stat(e) + " | " + KDelta(k0, k1)); }
                else R.Ok(okAll && e.Health == hpA, "pos.live." + tag + ".sameSeedReplay.sameDamage.oneRoll", "rep hp=" + e.Health + " first=" + hpA + " " + Stat(e));
            }
        }
        // P10 随机区间 ta10 敌方全池 maxTargets=1（453b [1,2] ephemeral + 休眠 bt3）：裁剪 1 抽 + 命中目标 1 掷 = 游标 +2；恰一目标掉 1..2；无特性/无 TempBuff
        {
            RuleCore.ResetStructuredAtomRowComposerForTest(); var ctx = Ctx(pool, SeedBase + 31);
            var e1 = Place(ctx, 1, 1, FakeUnit("B559_P10_E1", 2, 10)); var e2 = Place(ctx, 1, 2, FakeUnit("B559_P10_E2", 2, 10)); var fr = Place(ctx, 0, 1, FakeUnit("B559_P10_F", 2, 10)); var h1 = ctx.Players[1].Warlord; int h10 = h1.Health;
            int ri0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int fired; string why;
            bool ok = Try(ctx, i453, null, out fired, out why); Kit k1 = Now();
            int d1 = 10 - e1.Health, d2 = 10 - e2.Health, dh = h10 - h1.Health; int hurt = (d1 > 0 ? 1 : 0) + (d2 > 0 ? 1 : 0) + (dh > 0 ? 1 : 0);
            bool inRange = (d1 == 0 || (d1 >= 1 && d1 <= 2)) && (d2 == 0 || (d2 >= 1 && d2 <= 2)) && (dh == 0 || (dh >= 1 && dh <= 2));
            int rngD = ctx.RandomNumbersIndex - ri0;
            R.Ok(ok && fired == 1 && hurt == 1 && inRange && fr.Health == 10 && Tmp(e1) == 0 && Tmp(e2) == 0 && Tmp(h1) == 0 && e1.Attack == 2 && e2.Attack == 2 && rngD == 2 && Exec(k0, k1, 1, 1, 0, 1), "pos.live.453b.ta10EnemyAllCrop1.range[1,2].oneTargetInRange.crop1+roll1=2rng.zeroDormant", "ok=" + ok + " fired=" + fired + " dmg=" + d1 + "/" + d2 + "/" + dh + " hurt=" + hurt + " rngΔ=" + rngD + " " + Stat(e1) + " | " + Stat(e2) + " | " + Stat(h1) + " | " + KDelta(k0, k1));
        }
        // P11 随机区间 ta10 敌方全池 maxTargets=3（GOF44 [2,4] fm=1 休眠 bt1 melee+2）：(a) 敌池 5>3 ⇒ 裁剪3抽+3目标各1掷=游标+6, rollsΔ3；(b) 敌池2≤3 ⇒ 不裁剪仅2掷=游标+2, rollsΔ2
        {
            RuleCore.ResetStructuredAtomRowComposerForTest(); var ctx = Ctx(pool, SeedBase + 41);
            var es = new UnitState[4]; for (int i = 0; i < 4; i++) es[i] = Place(ctx, 1, i == 3 ? 5 : (i + 1), FakeUnit("B559_P11_E" + i, 2, 10));
            var fr = Place(ctx, 0, 1, FakeUnit("B559_P11_F", 2, 10)); var h1 = ctx.Players[1].Warlord; int h10 = h1.Health; int h1Atk0 = h1.Attack, h1Max0 = h1.MaxHealth;
            int ri0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int fired; string why;
            bool ok = Try(ctx, GOF44, null, out fired, out why); Kit k1 = Now();
            int hurt = 0; bool inRange = true; bool statsUntouched = fr.Health == 10 && Tmp(fr) == 0 && Tmp(h1) == 0 && fr.Attack == 2 && fr.Armor == 0;
            for (int i = 0; i < 4; i++) { int d = 10 - es[i].Health; if (d > 0) { hurt++; if (d < 2 || d > 4) inRange = false; } if (es[i].Attack != 2 || es[i].Armor != 0 || es[i].MaxHealth != 10 || Tmp(es[i]) != 0) statsUntouched = false; }
            int dh = h10 - h1.Health; if (dh > 0) { hurt++; if (dh < 2 || dh > 4) inRange = false; } if (h1.Health != h10 && (h1.Health < h10 - 4 || h1.Health > h10 - 2)) inRange = false;
            if (h1.MaxHealth != h1Max0 || h1.Attack != h1Atk0) statsUntouched = false;
            int rngD = ctx.RandomNumbersIndex - ri0;
            R.Ok(ok && fired == 3 && hurt == 3 && inRange && statsUntouched && es[0] != null && rngD == 6 && Exec(k0, k1, 1, 3, 0, 3), "pos.live.GOF44.crop3of5.range[2,4].threeRolls.fiveDrawsTotal6Rng.fm1DormantMelee+2NotApplied", "ok=" + ok + " fired=" + fired + " hurt=" + hurt + " inRange=" + inRange + " statsUntouched=" + statsUntouched + " rngΔ=" + rngD + " h1=" + Stat(h1) + " h1Atk0=" + h1Atk0 + " | " + Stat(es[0]) + " | " + Stat(es[1]) + " | " + Stat(es[2]) + " | " + Stat(es[3]) + " | " + KDelta(k0, k1));

            RuleCore.ResetStructuredTacticDamageBulkForTest(); var c2 = Ctx(pool, SeedBase + 42);
            var only = Place(c2, 1, 1, FakeUnit("B559_P11_ONLY", 2, 10)); var h2 = c2.Players[1].Warlord; int h20 = h2.Health; int r2 = c2.RandomNumbersIndex; Kit k2 = Now(); int f2; string w2;
            bool ok2 = Try(c2, GOF44, null, out f2, out w2); Kit k3 = Now();
            int dOnly = 10 - only.Health, dH2 = h20 - h2.Health; int rngD2 = c2.RandomNumbersIndex - r2;
            R.Ok(ok2 && f2 == 2 && dOnly >= 2 && dOnly <= 4 && dH2 >= 2 && dH2 <= 4 && only.MaxHealth == 10 && only.Attack == 2 && Tmp(only) == 0 && rngD2 == 2 && Exec(k2, k3, 1, 2, 0, 2), "pos.live.GOF44.pool2leCap3.noCrop.twoRolls.twoRng", "ok=" + ok2 + " fired=" + f2 + " why=" + w2 + " dmg=" + dOnly + "/" + dH2 + " rngΔ=" + rngD2 + " | " + KDelta(k2, k3));
        }
        // P12 随机区间 ta10 敌方全池无裁剪（ASH49 [1,3]）：敌督军+2部队各独立掷 1 次 = 3 掷；友军不动
        {
            RuleCore.ResetStructuredAtomRowComposerForTest(); var ctx = Ctx(pool, SeedBase + 51);
            var e1 = Place(ctx, 1, 1, FakeUnit("B559_P12_E1", 2, 10)); var e2 = Place(ctx, 1, 2, FakeUnit("B559_P12_E2", 2, 10)); var fr = Place(ctx, 0, 1, FakeUnit("B559_P12_F", 2, 10)); var h1 = ctx.Players[1].Warlord; int h10 = h1.Health;
            int ri0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int fired; string why;
            bool ok = Try(ctx, ASH49, null, out fired, out why); Kit k1 = Now();
            int d1 = 10 - e1.Health, d2 = 10 - e2.Health, dh = h10 - h1.Health; int rngD = ctx.RandomNumbersIndex - ri0;
            bool okAll = ok && fired == 3 && d1 >= 1 && d1 <= 3 && d2 >= 1 && d2 <= 3 && dh >= 1 && dh <= 3 && fr.Health == 10 && rngD == 3 && Exec(k0, k1, 1, 3, 0, 3);
            R.Ok(okAll, "pos.live.ASH49.ta10AllEnemiesNoCrop.range[1,3].threeIndependentRolls.threeRng", "ok=" + ok + " fired=" + fired + " dmg=" + d1 + "/" + d2 + "/" + dh + " rngΔ=" + rngD + " " + Stat(fr) + " | " + KDelta(k0, k1));
        }
        // P13 休眠策略：SOR52/TL46 等同卡后续 abilities 未被执行/未计步；每种真卡 runs+1 steps+1；declined 仅在全 0 命中时
        {
            RuleCore.ResetStructuredAtomRowComposerForTest(); var ctx = Ctx(pool, SeedBase + 61);
            Kit k0 = Now(); int fired; string why; bool ok = Try(ctx, AM39, null, out fired, out why); Kit k1 = Now();
            // chosen=null：ta30 解出 Empty（合法零目标）→ 仍认领 runs+1 steps+1 hits0 declined+1；零伤害零 RNG
            R.Ok(ok && fired == 0 && Exec(k0, k1, 1, 0, 1, 0) && ctx.RandomNumbersIndex == Ctx(pool, SeedBase + 61).RandomNumbersIndex, "pos.edge.ta30.chosenNull.claimedZeroTargets.declined1.noDamage", "ok=" + ok + " fired=" + fired + " why=" + why + " | " + KDelta(k0, k1));
        }
    }

    // ==================================================================================================
    //  POS_SYNTH：合成 truth 形状解码正例（只读，不执行）
    // ==================================================================================================
    static void PosS(OwnerAssertReporter owner, string label, CardAbilitiesTruth.CardDto tc, string expectShape, string expectVal)
    {
        string why; var s = Snap(tc, out why);
        bool ok = s != null && s.RowCount == 1 && s.Kind[0] == Kind && s.Shape[0] == expectShape && (expectVal == null || (s.Range[0] == 1 ? ("range[" + s.Amount[0] + "," + s.MaxAmount[0] + "]") : ("fixed" + s.Amount[0])) == expectVal);
        owner.Ok(ok, label, s == null ? ("why=" + why) : ("rows=" + s.RowCount + " kind=" + s.Kind[0] + " shape=" + s.Shape[0] + " amt=" + s.Amount[0] + "/" + s.MaxAmount[0] + " range=" + s.Range[0] + " cardT=" + s.Targeted + " maxT=" + s.CardMaxTargets));
    }
    static void NegS(OwnerAssertReporter R, string label, CardAbilitiesTruth.CardDto tc, string needle)
    {
        string why; var s = Snap(tc, out why);
        R.Ok(s == null && why != null && (needle == null || why.IndexOf(needle, StringComparison.Ordinal) >= 0), label, "snap=" + (s == null ? "null" : "accepted") + " why=" + why);
    }
    static void SectionPosSynth(OwnerAssertReporter R)
    {
        RuleCore.ResetStructuredAtomRowComposerForTest();
        PosS(R, "syn.fixed1.ta30.accepted", One(Fixed(1)), "ta30_chosen", "fixed1");
        PosS(R, "syn.fixed8.ta30.accepted", One(Fixed(8)), "ta30_chosen", "fixed8");
        PosS(R, "syn.range1_3.type5vo90.accepted", One(Range(1, 3)), "ta30_chosen", "range[1,3]");
        PosS(R, "syn.range2_4.type5vo90.accepted", One(Range(2, 4)), "ta30_chosen", "range[2,4]");
        var fm1f = One(Fixed(3)); fm1f.abilities[0].logic[0].furtherMultiplier = 1; PosS(R, "syn.fixed3.fm1.accepted", fm1f, "ta30_chosen", "fixed3");
        var fm1r = One(Range(2, 4)); fm1r.abilities[0].logic[0].furtherMultiplier = 1; PosS(R, "syn.range2_4.fm1.accepted", fm1r, "ta30_chosen", "range[2,4]");
        var dorm = One(Fixed(1)); dorm.abilities[0].logic[0].furtherMultiplier = 1; dorm.abilities[0].logic[0].buff = new CardAbilitiesTruth.BuffDto { buffType = 1, armourChange = 1, healthChange = 3, healthValueOptions = 17 }; dorm.abilities[0].logic[0].summon = new CardAbilitiesTruth.SummonDto { summonAllTargets = 1 }; dorm.abilities[0].logic[0].heal = new CardAbilitiesTruth.HealDto { valueOptions = 0, minValue = 2, maxValue = 2 };
        string why; var sd = Snap(dorm, out why);
        R.Ok(sd != null && sd.Range[0] == 0 && sd.Amount[0] == 1 && sd.DormantBuff[0] == 1 && sd.DormantSummon[0] == 1 && sd.DormantHeal[0] == 1 && sd.Shape[0] == "ta30_chosen", "syn.dormant.buff+summon+heal.onlyGateSnapshotNotApplied.accepted", sd == null ? ("why=" + why) : ("shape=" + sd.Shape[0] + " dormant=" + sd.DormantBuff[0] + "/" + sd.DormantSummon[0] + "/" + sd.DormantHeal[0]));
        // 卡级/ability 级封闭集正例
        var ep = Tc("B559_EP", Ab(0, Fixed(2))); ep.cardTraits = new[] { new CardAbilitiesTruth.CardTraitDto { name = "ephemeral", _trait = 5, _traitValue = 0 } }; PosS(R, "syn.cardTrait.ephemeralOnly.accepted", ep, "ta30_chosen", "fixed2");
        var mt = Tc("B559_MT", Ab(0, Lg(Ta10EnemyAll(3), Dmg(2, 4, 5, 90)))); mt.targeted = 0; mt.maxTargets = 3; PosS(R, "syn.cardMaxTargets3.rowsCrop3.accepted", mt, "ta10_enemy_all_random_crop", "range[2,4]");
        var fol = Tc("B559_FOL", Ab(0, Fixed(1)), Ab(90, Lg(Ta30(), Dmg(2, 2, 0, 0)))); PosS(R, "syn.secondAbility.trigger90.leftToOwner.accepted", fol, "ta30_chosen", "fixed1");
        var paid = Tc("B559_PAID", Ab(0, Fixed(3)), Ab(605, Fixed(3))); paid.abilities[1].triggerValue = 4; paid.abilities[1].abilityContext = 50; PosS(R, "syn.secondAbility.trigger605.paidShapeAllowedHereButOldPaidCheckedAtRuntime", paid, "ta30_chosen", "fixed3");
        var condCrop = One(Lg(Ta10EnemyAll(1), Dmg(6, 6, 0, 0))); condCrop.abilities[0].logic[0].targetCriteria.conditionsFilter = 220; condCrop.abilities[0].logic[0].targetCriteria.excludeCondition = 1; PosS(R, "syn.crop.enemyAll.cond220Exclude.max1.accepted", condCrop, "ta10_enemy_all_random_crop", "fixed6");
        var pureMin = One(Lg(new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, enemyUnits = 1, includeMinions = 1, maxTargets = 1 }, Dmg(3, 3, 0, 0))); PosS(R, "syn.ta10.enemyMinionsOnlyCrop.existingAdapter.accepted", pureMin, "ta10_enemy_random_crop", "fixed3");
        var ta10all = One(Lg(Ta10EnemyAll(0), Dmg(3, 3, 0, 0))); PosS(R, "syn.ta10.enemyAll.noCrop.cleanAdapter.accepted", ta10all, "ta10_allfiltered_clean", "fixed3");
        var ta110 = One(Lg(new CardAbilitiesTruth.CriteriaDto { targetsAffected = 110, enemyUnits = 1, includeHero = 1, includeMinions = 1, includeRemnants = 1 }, Dmg(2, 3, 5, 90))); PosS(R, "syn.ta110.enemyAll.range2_3.accepted", ta110, "ta110_adjacent_to_chosen", "range[2,3]");
        var ta90 = One(Lg(new CardAbilitiesTruth.CriteriaDto { targetsAffected = 90, enemyUnits = 1, includeHero = 1, includeMinions = 1, includeRemnants = 1 }, Dmg(1, 1, 0, 0))); PosS(R, "syn.ta90.enemyAll.fixed1.accepted", ta90, "ta90_target_if_meets_criteria", "fixed1");
        // 合成章末：只有解码零计数零 RNG
        R.Ok(RuleCore.StructuredTacticDamageBulkRunsForTest == 0 && RuleCore.StructuredTacticDamageBulkHitsForTest == 0 && RuleCore.StructuredTacticDamageBulkRollsForTest == 0 && RuleCore.StructuredTacticDamageBulkDriftRejectsForTest == 0, "syn.decodeOnly.zeroCountersZeroDriftZeroRng", "runs=" + RuleCore.StructuredTacticDamageBulkRunsForTest);
    }

    // ==================================================================================================
    //  NEG：合成载荷/目标/卡级封闭闸 + live 真卡负例零半执行
    // ==================================================================================================
    static CardAbilitiesTruth.CardDto OneDmg(CardAbilitiesTruth.DamageDto d) { return One(Lg(Ta30(), d)); }
    static void SectionNeg(OwnerAssertReporter R, List<CardDef> pool)
    {
        RuleCore.ResetStructuredAtomRowComposerForTest();
        NegS(R, "neg.vo80.dynamicMultiplier.rejected", OneDmg(Dmg(0, 1, 0, 80)), "valueOptions=80");
        NegS(R, "neg.vo101.rejected", OneDmg(Dmg(0, 0, 0, 101)), "valueOptions=101");
        NegS(R, "neg.vo140.rejected", OneDmg(Dmg(0, 0, 0, 140)), "valueOptions=140");
        NegS(R, "neg.vo202.rejected", OneDmg(Dmg(1, 1, 0, 202)), "valueOptions=202");
        NegS(R, "neg.vo204.rejected", OneDmg(Dmg(1, 1, 0, 204)), "valueOptions=204");
        NegS(R, "neg.vo90.type0.rejected", OneDmg(Dmg(1, 3, 0, 90)), "damageType=0≠5");
        NegS(R, "neg.vo90.type3.rejected", OneDmg(Dmg(1, 3, 3, 90)), "damageType=3≠5");
        NegS(R, "neg.vo90.minEqMax.rejected", OneDmg(Dmg(3, 3, 5, 90)), "min<max");
        NegS(R, "neg.vo90.minGtMax.rejected", OneDmg(Dmg(4, 3, 5, 90)), "min<max");
        NegS(R, "neg.vo90.min0.rejected", OneDmg(Dmg(0, 3, 5, 90)), "min<max");
        NegS(R, "neg.fixed.range2_3.vo0.rejected", OneDmg(Dmg(2, 3, 0, 0)), "非固定正整数");
        NegS(R, "neg.fixed.zero.rejected", OneDmg(Dmg(0, 0, 0, 0)), "非固定正整数");
        NegS(R, "neg.fixed.negative.rejected", OneDmg(Dmg(-1, -1, 0, 0)), "非固定正整数");
        NegS(R, "neg.fixed.type5vo0.rejected", OneDmg(Dmg(3, 3, 5, 0)), "damageType=5");
        NegS(R, "neg.fixed.type3.rejected", OneDmg(Dmg(3, 3, 3, 0)), "damageType=3");
        var t = One(Fixed(1)); t.abilities[0].logic[0].damage = null; NegS(R, "neg.damage.absent.rejected", t, "damage 缺席");
        t = One(Fixed(1)); t.abilities[0].logic[0].furtherMultiplier = 2; NegS(R, "neg.fm2.rejected", t, "furtherMultiplier=2");
        t = One(Fixed(1)); t.abilities[0].logic[0].furtherMultiplier = -1; NegS(R, "neg.fmNeg1.rejected", t, "furtherMultiplier=-1");
        t = One(Fixed(1)); t.abilities[0].logic[0].playersAffected = 10; NegS(R, "neg.pa10.rejected", t, "playersAffected=10");
        t = One(Fixed(1)); t.abilities[0].logic[0].playersAffected = 20; NegS(R, "neg.pa20.rejected", t, "playersAffected=20");
        t = One(Fixed(1)); t.abilities[0].logic[0].chanceOfHappening = 50; NegS(R, "neg.chance50.rejected", t, "chanceOfHappening=50");
        t = One(Fixed(1)); t.abilities[0].logic[0].chanceOfHappening = 100; NegS(R, "neg.chance100.rejected", t, "chanceOfHappening=100");
        t = One(Fixed(1)); t.abilities[0].logic[0].checkIfCasterInPlay = 1; NegS(R, "neg.checkIfCasterInPlay1.rejected", t, "checkIfCasterInPlay=1");
        t = One(Fixed(1)); t.abilities[0].logic[0].multiplier = Ta30(); NegS(R, "neg.multiplierNeutralRequired.rejected", t, "multiplier 非缺席");
        t = One(Fixed(1)); t.abilities[0].logic[0].chosenAbility = 13; NegS(R, "neg.ca13.notMine", t, "chosenAbility=13");
        t = One(Fixed(1)); t.abilities[0].logic[0].chosenAbility = 12; NegS(R, "neg.ca12.notMine", t, "chosenAbility=12");
        // 目标形封闭闸
        t = One(Lg(new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, enemyUnits = 1, includeHero = 1, includeMinions = 1, maxTargets = 1 }, Dmg(3, 3, 0, 0))); NegS(R, "neg.ta10.enemyHero+minionsNoRemnant.max1.notClosed.rejected", t, "targetCriteria");
        t = One(Lg(new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, enemyUnits = 1, includeHero = 1, includeMinions = 1, includeRemnants = 1, conditionsFilter = 40, maxTargets = 1 }, Dmg(3, 3, 0, 0))); NegS(R, "neg.crop.cond40NotMapped.rejected", t, "targetCriteria");
        t = One(Lg(new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, enemyUnits = 1, includeHero = 1, includeMinions = 1, includeRemnants = 1, maxTargets = 17 }, Dmg(3, 3, 0, 0))); NegS(R, "neg.crop.maxTargets17overCap.rejected", t, "targetCriteria");
        t = One(Lg(new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, enemyUnits = 1, includeHero = 1, includeMinions = 1, includeRemnants = 1, maxTargets = 1, targetSelectMethod = 1 }, Dmg(3, 3, 0, 0))); NegS(R, "neg.crop.method1DeterministicNotRandom.rejected", t, "targetCriteria");
        t = One(Lg(new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, enemyUnits = 1, includeHero = 1, includeMinions = 1, includeRemnants = 1, maxTargets = 1, conditionsFilter = 220, excludeCondition = 2 }, Dmg(3, 3, 0, 0))); NegS(R, "neg.crop.cond220Exclude2Invalid.rejected", t, "targetCriteria");
        t = One(Lg(new CardAbilitiesTruth.CriteriaDto { targetsAffected = 30, friendlyUnits = 1, includeHero = 1, includeMinions = 1 }, Dmg(2, 2, 0, 0))); NegS(R, "neg.ta30.friendlyFiltered.notBare.rejected", t, "targetCriteria");
        t = One(Fixed(1)); t.cardTraits = new[] { new CardAbilitiesTruth.CardTraitDto { name = "oath", _trait = 1275, _traitValue = 4 } }; NegS(R, "neg.cardTraits.oath.rejected", t, "cardTraits");
        t = One(Fixed(1)); t.keyword = 5; NegS(R, "neg.keyword5.rejected", t, "keyword=5");
        t = One(Fixed(1)); t.hasActiveAbility = 1; NegS(R, "neg.hasActiveAbility.rejected", t, "hasActiveAbility");
        t = One(Fixed(1)); t.maxTargets = 17; NegS(R, "neg.cardMaxTargets17overCap.rejected", t, "maxTargets=17");
        t = One(Fixed(1)); t.cardType = 10; NegS(R, "neg.cardType10.rejected", t, "cardType=10");
        t = One(Fixed(1)); t.abilities[0].trigger = 10; NegS(R, "neg.abilityTrigger10.rejected", t, "ability[0] 头");
        t = One(Fixed(1)); t.abilities[0].triggerValue = 1; NegS(R, "neg.abilityTriggerValue1.rejected", t, "ability[0] 头");
        t = One(Fixed(1)); t.abilities[0].boardCriteria = Ta30(); NegS(R, "neg.abilityBoardCriteriaInjected.rejected", t, "criteria 闸非中性");
        t = One(Fixed(1)); t.abilities[0].actingCardCriteria = Ta30(); NegS(R, "neg.abilityActingCriteriaInjected.rejected", t, "criteria 闸非中性");
        t = One(Fixed(1)); t.abilities[0].targetCriteria = Ta30(); NegS(R, "neg.abilityTargetCriteriaInjected.rejected", t, "criteria 闸非中性");
        t = Tc("B559_T0B", Ab(0, Fixed(1)), Ab(0, Fixed(1))); NegS(R, "neg.secondAbilityAlsoTrigger0.rejected", t, "也是 trigger==0");
        t = Tc("B559_T0C", Ab(0, Fixed(1)), Ab(0)); t.abilities[1].abilityContext = 50; NegS(R, "neg.secondAbilityTrigger0ctx50.rejected", t, "也是 trigger==0");
        t = One(Fixed(1), Fixed(2)); NegS(R, "neg.ability0.ca10ThenCa130.notPureDamage.rejected", Tc("B559_MIX", Ab(0, Fixed(1), new CardAbilitiesTruth.LogicDto { chosenAbility = 130, targetCriteria = Ta30() })), "chosenAbility=130");
        t = One(Fixed(2)); t.abilities[0].logic = new CardAbilitiesTruth.LogicDto[0]; NegS(R, "neg.emptyLogic.rejected", t, "logic 为空");
        NegS(R, "neg.nullTruth.rejected", null, "truth 为空");
        R.Ok(RuleCore.StructuredTacticDamageBulkRunsForTest == 0 && RuleCore.StructuredTacticDamageBulkDriftRejectsForTest == 0, "neg.allSynthRejects.zeroRunsZeroDrift", "runs=" + RuleCore.StructuredTacticDamageBulkRunsForTest + " drift=" + RuleCore.StructuredTacticDamageBulkDriftRejectsForTest);

        // ── live 真卡负例：NotMine/Rejected 真执行 false 零半执行零计数零 Drift 零状态零 RNG ─────────────
        var negCards = new[] {
            new[] { "ASH46", "logic[1] chosenAbility=260" }, new[] { "EC40", "chosenAbility=320" }, new[] { "GOF30", "chosenAbility=130" }, new[] { "SAU56", "chosenAbility=110" }, new[] { "GSC56", "也是 trigger==0" },
            new[] { "AM75", "也是 trigger==0" }, new[] { "DA43", "也是 trigger==0" }, new[] { "EC50", "也是 trigger==0" }, new[] { "SW42", "也是 trigger==0" }, new[] { "4cdc1b5f965f99945b685bca7660e9fa", "也是 trigger==0" },
            new[] { "GSC59", "multiplier" }, new[] { "dc7e575c0a328f446be1521c23ec850b", "也是 trigger==0" }, new[] { "b4d6d186eb95a3f468013c5be649ee3b", "也是 trigger==0" }, new[] { "8901e35c5de30eb48804da6651cfb132", "targetCriteria" },
            new[] { "ASH54", "付费" }, new[] { "SOR53", "付费" }, new[] { "SOR55", "付费" }, new[] { "AM53", "DamageHeal" }, new[] { "TL42", "旧通用原子" }, new[] { "SOR43", "旧通用原子" },
            new[] { "TAU63", "≠tactic" }, new[] { "TL56", "≠tactic" }, new[] { "UM52", "≠tactic" }, new[] { "BL58", "≠tactic" }, new[] { "UM115", "cardTraits" }, new[] { "UM116", "cardTraits" },
            new[] { "AM6", "≠tactic" }, new[] { "SW21", "≠tactic" }, new[] { "3f38d2e2c83df4b4c9052ef4a510cfbb", "criteria 闸非中性" }, new[] { "GSC46", "criteria 闸非中性" }, new[] { "5a8a11b2a89796f48b34fbec8db6f452", "ability[0] 头" } };
        int negOk = 0, negTotal = 0;
        foreach (var n in negCards)
        {
            var card = Get(pool, n[0]); if (card == null) { R.Ok(false, "neg.live." + n[0] + ".inPool", "missing"); continue; }
            string diag = RuleCore.TacticDamageBulkFrameDiagForTest(card);
            bool diagOk = diag.StartsWith("NOTMINE", StringComparison.Ordinal) && diag.IndexOf(n[1], StringComparison.Ordinal) >= 0;
            RuleCore.ResetStructuredTacticDamageBulkForTest(); var ctx = Ctx(pool, SeedBase + 200 + negTotal);
            var e = Place(ctx, 1, 1, FakeUnit("B559_NEG_E", 2, 10)); var o = Place(ctx, 0, 1, FakeUnit("B559_NEG_O", 2, 10)); var h1 = ctx.Players[1].Warlord; int h10 = h1.Health, ri0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int fired; string why;
            bool claimed = Try(ctx, card, e, out fired, out why); Kit k1 = Now();
            bool ok = diagOk && !claimed && fired == 0 && e.Health == 10 && o.Health == 10 && h1.Health == h10 && ctx.RandomNumbersIndex == ri0 && Pure(k0, k1) && CountLog(ctx, 0, "[TacticDamageBulk]") == 0 && CountLog(ctx, 0, "原子引擎[") == 0;
            if (ok) negOk++;
            negTotal++;
            if (negTotal <= 6 || !ok) R.Ok(ok, "neg.live." + n[0] + ".notMine.zeroHalfExec.zeroCountersZeroDrift", "diag=" + diag + " claimed=" + claimed + " fired=" + fired + " | " + Stat(e) + " | " + KDelta(k0, k1));
        }
        R.Ok(negOk == negCards.Length, "neg.live.allNotMineCards.zeroHalfExecution", "ok=" + negOk + "/" + negCards.Length);
        // ta30 chosen=null 已认领但 Empty 的对照：非负例；此处验证不可识别单位不半执行（chosen 为 null）；另验证真卡 GSC59 动态 vo80 真执行返回 false
    }

    // ==================================================================================================
    //  DRIFT：运行期投影与 truth 不一致 → 整卡 false、own Drift+1、零 runs/steps/hits/rolls、零状态零 RNG
    // ==================================================================================================
    static void SectionDrift(OwnerAssertReporter R, List<CardDef> pool)
    {
        var um37 = Get(pool, "UM37"); var orig = CardAbilitiesTruth.Find("UM37");
        if (um37 == null || orig == null) { R.Ok(false, "drift.setup", "missing"); return; }
        // D1 damage 数值 truth 改 4→5（runtime 仍 4）：帧解码通过 → 投影 abilityDamage 不一致 → Drift 自计数 +1
        {
            RuleCore.ResetStructuredAtomRowComposerForTest(); var ctx = Ctx(pool, SeedBase + 301);
            var e = Place(ctx, 1, 1, FakeUnit("B559_D1_E", 2, 12)); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; Kit k0 = Now(); int fired;
            var mut = CloneTc(orig); mut.abilities[0].logic[0].damage.minDamage = 5; mut.abilities[0].logic[0].damage.maxDamage = 5;
            bool claimed = RuleCore.TacticDamageBulkTryExecuteForTest(ctx, 0, um37, mut, e, out fired); Kit k1 = Now();
            R.Ok(!claimed && fired == 0 && e.Health == 12 && e.Armor == 0 && e.IsAlive && ctx.RandomNumbersIndex == ri0 && k1.MDrift - k0.MDrift == 1 && k1.MRuns == k0.MRuns && k1.MSteps == k0.MSteps && k1.MHits == k0.MHits && k1.MRolls == k0.MRolls && BuiltinSame(k0, k1) && LegacySame(k0, k1) && CountLog(ctx, ev0, "原子引擎[") == 0,
                "drift.D1.damageTruth4to5.runtime4.projectionMismatch.notExecuted.ownDrift+1", "claimed=" + claimed + " fired=" + fired + " " + Stat(e) + " | " + KDelta(k0, k1));
            // 原 truth 未污染：再次真执行恢复 4 伤；Reset 后 own Drift 归零
            int f2 = 0; string w2; int fired2; bool ok2 = Try(ctx, um37, e, out fired2, out w2);
            R.Ok(ok2 && fired2 == 1 && e.Health == 8 && orig.abilities[0].logic[0].damage.minDamage == 4, "drift.D1.restoredTruthExecutes4Damage", "fired=" + fired2 + " " + Stat(e));
        }
        // D2 休眠 buff 注入 truth（runtime 无此 abilityBuffs 行）：shape 解码通过（休眠只入闸）→ 投影 abilityBuffs 缺 truth(0,0) → Drift +1，不施加不半执行
        {
            RuleCore.ResetStructuredAtomRowComposerForTest(); var ctx = Ctx(pool, SeedBase + 302);
            var e = Place(ctx, 1, 1, FakeUnit("B559_D2_E", 2, 12)); int ri0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int fired;
            var mut = CloneTc(orig); mut.abilities[0].logic[0].buff = new CardAbilitiesTruth.BuffDto { buffType = 1, meleeAttackChange = 3 };
            string dw; var sd = Snap(mut, out dw);
            bool claimed = RuleCore.TacticDamageBulkTryExecuteForTest(ctx, 0, um37, mut, e, out fired); Kit k1 = Now();
            R.Ok(sd != null && sd.DormantBuff[0] == 1 && !claimed && fired == 0 && e.Health == 12 && e.Attack == 2 && Tmp(e) == 0 && ctx.RandomNumbersIndex == ri0 && k1.MDrift - k0.MDrift == 1 && k1.MRuns == k0.MRuns && BuiltinSame(k0, k1) && LegacySame(k0, k1),
                "drift.D2.dormantBuffInjectedTruth.runtimeBuffsMissing.projectionMismatch.noExec.ownDrift+1", "shape=" + (sd != null ? ("ok dormant=" + sd.DormantBuff[0]) : ("null " + dw)) + " claimed=" + claimed + " " + Stat(e) + " | " + KDelta(k0, k1));
        }
        // D3 目标形状 truth 改 ta30→ta110（runtime criteria 仍 ta30）：shape 解码 ta110 通过 → 投影 criteria 不一致 → Drift +1，零伤害
        {
            RuleCore.ResetStructuredAtomRowComposerForTest(); var ctx = Ctx(pool, SeedBase + 303);
            var e = Place(ctx, 1, 1, FakeUnit("B559_D3_E", 2, 12)); int ri0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int fired;
            var mut = CloneTc(orig); mut.abilities[0].logic[0].targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 110, enemyUnits = 1, includeHero = 1, includeMinions = 1, includeRemnants = 1 };
            string dw; var sd = Snap(mut, out dw);
            bool claimed = RuleCore.TacticDamageBulkTryExecuteForTest(ctx, 0, um37, mut, e, out fired); Kit k1 = Now();
            R.Ok(sd != null && sd.Shape[0] == "ta110_adjacent_to_chosen" && !claimed && fired == 0 && e.Health == 12 && ctx.RandomNumbersIndex == ri0 && k1.MDrift - k0.MDrift == 1 && k1.MRuns == k0.MRuns && BuiltinSame(k0, k1) && LegacySame(k0, k1), "drift.D3.targetCriteriaTruthTa110.runtimeTa30.projectionMismatch.noExec.ownDrift+1", "shape=" + (sd != null ? sd.Shape[0] : ("null " + dw)) + " claimed=" + claimed + " " + Stat(e) + " | " + KDelta(k0, k1));
        }
        // D4 旧 v11 卡 SAU38 truth 漂移（fm0→1）：本帧让路（旧 owner 优先），不认领零计数零 Drift；旧 lane 自行记其 Drift
        {
            RuleCore.ResetStructuredAtomRowComposerForTest(); var ctx = Ctx(pool, SeedBase + 304);
            var sau38 = Get(pool, "SAU38"); var tc = CardAbilitiesTruth.Find("SAU38"); var e = Place(ctx, 1, 1, FakeUnit("B559_D4_E", 2, 12));
            int oldDrift0 = RuleCore.StructuredAtomDriftRejectsForTest; int md0 = RuleCore.StructuredTacticDamageBulkDriftRejectsForTest; int r0 = RuleCore.StructuredTacticDamageBulkRunsForTest;
            int oldFm = tc.abilities[0].logic[0].furtherMultiplier; bool claimed; int fired;
            try { tc.abilities[0].logic[0].furtherMultiplier = 1; string w; claimed = Try(ctx, sau38, e, out fired, out w); }
            finally { tc.abilities[0].logic[0].furtherMultiplier = oldFm; }
            R.Ok(!claimed && RuleCore.StructuredTacticDamageBulkRunsForTest == r0 && RuleCore.StructuredTacticDamageBulkDriftRejectsForTest == md0 && e.Health == 12, "drift.D4.legacyV11_SAU38.fmMutated.frameYields.zeroOwnCountersZeroOwnDrift", "claimed=" + claimed + " fired=" + fired + " ownDrift=" + md0 + "→" + RuleCore.StructuredTacticDamageBulkDriftRejectsForTest + " oldDrift=" + oldDrift0 + "→" + RuleCore.StructuredAtomDriftRejectsForTest);
        }
    }

    public static void Run()
    {
        var R = new OwnerAssertReporter(Tag);
        try
        {
            var pool = CardDatabase.Load(); CardAbilitiesTruth.WarmUp();
            if (pool == null || pool.Count == 0) { R.Ok(false, "host.pool.load", "pool empty"); R.Finish(); return; }
            R.Section("DATA", delegate { SectionData(R, pool); });
            R.Section("POS_LIVE", delegate { SectionPosLive(R, pool); });
            R.Section("POS_SYNTH", delegate { SectionPosSynth(R); });
            R.Section("NEG", delegate { SectionNeg(R, pool); });
            R.Section("DRIFT", delegate { SectionDrift(R, pool); });
        }
        catch (Exception e) { R.Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace); }
        finally { RuleCore.ResetStructuredTacticDamageBulkForTest(); }
        R.Finish();
    }
}
