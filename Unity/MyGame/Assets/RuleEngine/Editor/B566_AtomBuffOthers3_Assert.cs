// B566_AtomBuffOthers3_Assert.cs — 会话515 · 线 buffothers3：普通战术正文 ca30 buffOthers 扩面第二波（BuffOthers3.AddStats / BuffOthers3.AddTrait；trigger0_tactic_buffothers3_bulk，Order=6）
//
// 被测（产品 Core/StructuredAbility_AtomComposer_TacticBuffOthers3.cs；内核 AtomComposer.cs 两行接线：EnsureKernel 注册 + Reset 归零）：
//   D1 直接档 ta 带旗标：私有适配器 buffothers3_ta30_flagged_direct / buffothers3_ta120_flagged_direct（不入全局表）→ 唯一共享契约 ResolveUnitTargets 的 ta30/ta120 直接返回档。
//   D2 playersAffected：原版 ca30 支不读（死字段）⇒ 任意值只入日志。
//   D3 卡级 maxTargets∈[0,16] 展示元数据；同行休眠残块（damage/heal/summon/handBuff/manaBuff）与 bt3 休眠属性增量（含 *ValueOptions/符号）任意形状只入日志、⛔ 不施加；bt1 fm 按 s508 effective=fm>0?fm:1。
// 夹具：真池 CardDatabase.Load + 真 truth CardAbilitiesTruth.Find（3 张 live 新认领 + 既有 55 卡逐字不变 + 2 处已知边界漂移）；合成督军+部队；合成 truth DTO 只进内存不写文件。
// 仅 Editor/ownerprobe L1 实现级；不是原版动态对拍/批验收。不改 truth/台账/Resources/旧断言。
using System;
using System.Collections.Generic;
using System.Text;
using RuleEngine;

public static class B566_AtomBuffOthers3_Assert
{
    const string Tag = "B566BUFFO3";
    const int SeedBase = 566000;
    const int BT1 = 1, BT3 = 3;
    const int Perm = 0, Eot = 1, Pts = 2;

    const string IdHardwired = "461354d98aa5e3142afa4eb4922e5456";
    const string IdScragEm = "GOF36";
    const string IdMasterOfArms = "55b8e3d2040f86d4190ffb1a91abb5ed";
    static readonly string[] NewIds = { IdHardwired, IdScragEm, IdMasterOfArms };
    static readonly string[] NewKinds = {
        "BuffOthers3.AddStats,BuffOthers3.AddStats",
        "BuffOthers3.AddTrait,BuffOthers3.AddTrait",
        "BuffOthers3.AddTrait,BuffOthers3.AddStats" };

    // 会话514 末（合入 costchange / atom_mix 后）全池自然认领 55 卡：逐 id|kinds；本帧不得改动其中任何一张。
    static readonly string[] Old55 = {
        "24fcaf45556573549b922c06cad3aa2c|LineA.Destroy,LineA.Stun",
        "27a4b748a7bf358499f038aa09895ead|LineA.Reanimate",
        "453b0e8f88e094a17866a6979f389ef5|TacticDamageBulk.Damage",
        "468db99b4b10d0745bab346df37d3fb2|TacticDamageBulk.Damage",
        "708c0306e73fd494eb0f718ddaeea48a|TacticDamageBulk.Damage",
        "760bd3afde513774d96d6492f995fd37|LineA.FixedDamage,BuffOthers2.AddStats",
        "7c45a641ec845994097d185af58715f6|LineA.Recall,TacticCostChange.BuffEffectCost",
        "9c3562ffa183ede41b1626d9c9dc1e2f|LineA.SummonFixed",
        "9e0eecf8cb9a8df49bf18cc5d9051109|BuffOthers2.AddStats,BuffOthers2.AddStats",
        "9f75a6fe11922eb409ffbad4ecdeb405|BuffOthers2.AddStats,BuffOthers2.AddTrait",
        "AM39|TacticDamageBulk.Damage",
        "AM47|TacticUtility.ResetDuty,LineA.DrawExpanded",
        "ASH36|LineA.Recall,TacticCostChange.BuffEffectCost",
        "ASH39|AddTrait,LineA.Stun",
        "ASH49|TacticDamageBulk.Damage",
        "ASH50|Heal,AddTrait",
        "BL44|AddTrait,AddTrait",
        "BL52|TacticDamageBulk.Damage",
        "DA41|Heal,LineA.BuffMana",
        "DA58|LineA.Destroy,LineA.BuffMana,LineA.BuffMana",
        "DA59|LineA.BuffMana,LineA.BuffMana",
        "EC37|LineA.FixedDamage,LineA.Draw",
        "GOF32|TacticDamageBulk.Damage",
        "GOF35|BuffOthers2.AddTrait,BuffOthers2.AddStats",
        "GOF44|TacticDamageBulk.Damage",
        "GOF53|TacticUtility.HandBuffCost",
        "GOF99|TacticDamageBulk.Damage,LineA.RemoveTrait",
        "GSC40|TacticDamageBulk.Damage",
        "SAU41|LineA.Reanimate",
        "SAU43|AddTrait,LineA.RemoveTrait,LineA.RemoveTrait",
        "SAU46|LineA.SummonFixed,LineA.SummonFixed,LineA.VfxOnly",
        "SAU49|LineA.Reanimate",
        "SAU56|LineA.Destroy,TacticDamageBulk.Damage",
        "SOR46|AddTrait,AddTrait",
        "SOR52|TacticDamageBulk.Damage",
        "SOR60|AddStats,AddStats,LineA.BuffMana",
        "SOR61|TacticUtility.HandBuffCost",
        "SOR75|AddTrait,Heal",
        "TAU45|LineA.Stun,AddTrait",
        "TL43|Heal,AddStats",
        "TL45|AddTrait,AddStats",
        "TL46|TacticDamageBulk.Damage",
        "UM34|TacticDamageBulk.Damage",
        "UM37|TacticDamageBulk.Damage",
        "UM42|AddTrait,AddStats",
        "UM54|AddStats,AddTrait",
        "UM62|TacticCostChange.BuffEffectCost,LineA.DrawExpanded",
        "a84a5b49f0ca9144585058db6987c2a0|TacticDamageBulk.Damage",
        "cc11838649ff68a40b7d5d2b9fccd2bc|BuffOthers2.AddStats,TacticUtility.ResetDuty",
        "d3e99cb18b8cbba4081486f57f510f75|TacticDamageBulk.Damage",
        "e3b5735d801fcbd49aa8d3975a5b0c31|LineA.FixedDamage,BuffOthers2.AddTrait",
        "e3d67d86f73f7564eb0bf886ec848af6|LineA.FixedDamage,BuffOthers2.AddStats",
        "e59ac9e46f4ea804784e954c3b820e77|LineA.SummonFixed,LineA.SummonFixed",
        "f45dd53721b645b4ab45d334edb986af|TacticDamageBulk.Damage",
        "f8260229254a09746af6d9ff7a9b0b54|BuffOthers2.AddStats,BuffOthers2.AddStats,LineA.CreateFixed" };

    // ── 计数访问器（本帧独立 + BuffOthers2 独立 + 内置 v23 九计数 + 旧 _atomKit/v21 对照；全只读 ForTest）──────────────
    static int MRuns { get { return RuleCore.StructuredBuffOthers3RunsForTest; } }
    static int MSteps { get { return RuleCore.StructuredBuffOthers3StepsForTest; } }
    static int MHits { get { return RuleCore.StructuredBuffOthers3HitsForTest; } }
    static int MDeclined { get { return RuleCore.StructuredBuffOthers3DeclinedForTest; } }
    static int MDrift { get { return RuleCore.StructuredBuffOthers3DriftRejectsForTest; } }
    static int MStat { get { return RuleCore.StructuredBuffOthers3StatHitsForTest; } }
    static int MTrait { get { return RuleCore.StructuredBuffOthers3TraitHitsForTest; } }
    static void ResetMine() { RuleCore.ResetStructuredBuffOthers3ForTest(); }

    sealed class Kit
    {
        public int MRuns, MSteps, MHits, MDeclined, MDrift, MStat, MTrait;
        public int O2Runs, O2Steps, O2Hits, O2Declined, O2Drift, O2Stat, O2Trait;
        public int BRuns, BSteps, BHits, BDeclined, BDrift, BHeals, BHealActual, BStatHits, BTraitHits;
        public int OE, OA, OS, OB, OStep, OD, ODr, V21Runs, V21Steps, V21Hits, V21Declined, V21HealCalls, V21HealActual, V21Stat, V21Trait;
    }
    static Kit Now()
    {
        return new Kit
        {
            MRuns = MRuns, MSteps = MSteps, MHits = MHits, MDeclined = MDeclined, MDrift = MDrift, MStat = MStat, MTrait = MTrait,
            O2Runs = RuleCore.StructuredBuffOthersBulkRunsForTest, O2Steps = RuleCore.StructuredBuffOthersBulkStepsForTest, O2Hits = RuleCore.StructuredBuffOthersBulkHitsForTest,
            O2Declined = RuleCore.StructuredBuffOthersBulkDeclinedForTest, O2Drift = RuleCore.StructuredBuffOthersBulkDriftRejectsForTest, O2Stat = RuleCore.StructuredBuffOthersBulkStatHitsForTest, O2Trait = RuleCore.StructuredBuffOthersBulkTraitHitsForTest,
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
    static bool Buff2Same(Kit a, Kit b)
    {
        return a.O2Runs == b.O2Runs && a.O2Steps == b.O2Steps && a.O2Hits == b.O2Hits && a.O2Declined == b.O2Declined && a.O2Drift == b.O2Drift && a.O2Stat == b.O2Stat && a.O2Trait == b.O2Trait;
    }
    static bool AllCountersZero(Kit a) { return a.MRuns == 0 && a.MSteps == 0 && a.MHits == 0 && a.MDeclined == 0 && a.MDrift == 0 && a.MStat == 0 && a.MTrait == 0; }
    static string Signed(int d) { return (d >= 0 ? "+" : "") + d; }
    static string KD(Kit b, Kit a)
    {
        return "own[runs" + Signed(a.MRuns - b.MRuns) + " steps" + Signed(a.MSteps - b.MSteps) + " hits" + Signed(a.MHits - b.MHits) + " declined" + Signed(a.MDeclined - b.MDeclined) + " drift" + Signed(a.MDrift - b.MDrift) + " stat" + Signed(a.MStat - b.MStat) + " trait" + Signed(a.MTrait - b.MTrait) + "]"
            + " buff2Same=" + Buff2Same(b, a) + " builtinSame=" + BuiltinSame(b, a) + " legacySame=" + LegacySame(b, a);
    }
    /// <summary>纯解码/负例：本帧全部计数含 drift 不变；BuffOthers2/内置 v23 九计数/旧 _atomKit/v21 逐字不变。</summary>
    static bool PureZero(Kit b, Kit a) { return a.MRuns == b.MRuns && a.MSteps == b.MSteps && a.MHits == b.MHits && a.MDeclined == b.MDeclined && a.MDrift == b.MDrift && a.MStat == b.MStat && a.MTrait == b.MTrait && Buff2Same(b, a) && BuiltinSame(b, a) && LegacySame(b, a); }
    /// <summary>正常执行：本帧 runs/steps/hits/declined/stat/trait/无 Drift 精确增量；其余 owner 计数不动。</summary>
    static bool ExecDeltaN(Kit b, Kit a, int runs, int steps, int hits, int declined, int stat, int trait)
    {
        return a.MRuns - b.MRuns == runs && a.MSteps - b.MSteps == steps && a.MHits - b.MHits == hits && a.MDeclined - b.MDeclined == declined && a.MDrift - b.MDrift == 0 && a.MStat - b.MStat == stat && a.MTrait - b.MTrait == trait
            && Buff2Same(b, a) && BuiltinSame(b, a) && LegacySame(b, a);
    }
    /// <summary>零执行（忽略本帧 Drift 增量）：runs/steps/hits/declined/stat/trait 全 0 且其余 owner 计数逐字不变。</summary>
    static bool NoExec(Kit b, Kit a) { return a.MRuns == b.MRuns && a.MSteps == b.MSteps && a.MHits == b.MHits && a.MDeclined == b.MDeclined && a.MStat == b.MStat && a.MTrait == b.MTrait && Buff2Same(b, a) && BuiltinSame(b, a) && LegacySame(b, a); }
    static void HardReset() { RuleCore.ResetStructuredAtomRowComposerForTest(); RuleCore.ResetStructuredBuffOthersBulkForTest(); RuleCore.ResetStructuredBuffOthers3ForTest(); }

    // ── 夹具 ────────────────────────────────────────────────────────────────────────────────────────────────
    static CardDef Get(List<CardDef> pool, string id) { if (pool == null) return null; for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].Id == id) return pool[i]; return null; }
    static CardDef Pad(int p, int i) { return new CardDef("B566_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0); }
    static CardDef Hero(string id) { return new CardDef(id, id, "hero", "", null, "Test", 0, 2, 30, 1, null, subtype: "Warlord"); }
    static CardDef Troop(string id, int attack, int health, int range) { var c = new CardDef(id, id, "unit", "", "common", "Test", 1, attack, health, range, null, subtype: "Infantry"); c.AttachKeywordId(5); return c; }
    static CardDef Vehicle(string id, int attack, int health, int range) { var c = new CardDef(id, id, "unit", "", "common", "Test", 1, attack, health, range, null, subtype: "Vehicle"); c.AttachKeywordId(10); return c; }
    static CardDef Tactic(string id, string name) { return new CardDef(id, name ?? id, "tactic", "", "common", "Test", 0, 0, 0, 0, spellType: 0); }
    static BattleContext Ctx(List<CardDef> pool, int seed)
    {
        var ctx = RuleCore.NewBattle(new List<CardDef> { Hero("B566_HERO0") }, new List<CardDef> { Hero("B566_HERO1") }, seed: seed, shuffle: false, cardPool: pool);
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
    static UnitState OwnHero(BattleContext ctx) { return ctx.Players[0].Board[BoardSpec.WarlordSlot]; }
    static UnitState FoeHero(BattleContext ctx) { return ctx.Players[1].Board[BoardSpec.WarlordSlot]; }
    static void EndAndPump(BattleContext ctx) { RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx); }
    static string CoreStats(UnitState u) { return u == null ? "null" : ("atk=" + u.Attack + " rng=" + u.RangedAttack + " arm=" + u.Armor + " hp=" + u.Health + "/" + u.MaxHealth + " alive=" + (u.IsAlive ? 1 : 0)); }
    static int TempCount(UnitState u) { return u != null && u.TempBuffs != null ? u.TempBuffs.Count : -1; }
    static string TempDump(UnitState u)
    {
        var sb = new StringBuilder(); sb.Append("temp").Append(TempCount(u)).Append('[');
        if (u != null && u.TempBuffs != null) for (int i = 0; i < u.TempBuffs.Count; i++) { var b = u.TempBuffs[i]; if (b == null) continue; sb.Append(b.IsKeyword ? "K:" : "N:").Append(b.Name).Append('=').Append(b.Value).Append("@o").Append(b.Owner).Append(b.UntilMyNextTurn ? "/mynext" : "").Append(b.Permanent ? "/perm" : "").Append(b.Src != null ? "/" + b.Src : "").Append(';'); }
        return sb.Append(']').ToString();
    }
    static bool HasTempN(UnitState u, string name, int value, int owner, bool untilMyNext, string srcNeedle)
    {
        if (u == null || u.TempBuffs == null) return false;
        for (int i = 0; i < u.TempBuffs.Count; i++)
        {
            var b = u.TempBuffs[i]; if (b == null || b.IsKeyword || b.Name != name || b.Value != value || b.Owner != owner || b.TargetOwner != owner || b.UntilMyNextTurn != untilMyNext || b.Permanent) continue;
            if (srcNeedle != null && (b.Src == null || b.Src.IndexOf(srcNeedle, StringComparison.Ordinal) < 0)) continue;
            return true;
        }
        return false;
    }
    static bool HasTempK(UnitState u, string name, int value)
    {
        if (u == null || u.TempBuffs == null) return false;
        for (int i = 0; i < u.TempBuffs.Count; i++) { var b = u.TempBuffs[i]; if (b != null && b.IsKeyword && b.Name == name && b.Value == value) return true; }
        return false;
    }
    static int CountLog(BattleContext ctx, int from, string needle) { int n = 0; for (int i = Math.Max(0, from); i < ctx.Events.Count; i++) { string s = ctx.Events[i]; if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) n++; } return n; }
    static int CountBoard(BattleContext ctx, int seat) { int n = 0; var b = ctx.Players[seat].Board; for (int s = 0; s < b.Length; s++) if (b[s] != null) n++; return n; }
    static bool AnyUnitCardId(BattleContext ctx, string cardId)
    {
        for (int p = 0; p < 2; p++) { var b = ctx.Players[p].Board; for (int s = 0; s < b.Length; s++) { var u = b[s]; if (u != null && u.Card != null && u.Card.Id == cardId) return true; } }
        return false;
    }

    // ── 合成 truth DTO（只进内存）────────────────────────────────────────────────────────────────────────────
    static CardAbilitiesTruth.CardTraitDto Eph() { return new CardAbilitiesTruth.CardTraitDto { name = "ephemeral", _trait = 5, _traitValue = 0 }; }
    static CardAbilitiesTruth.BuffDto Bt1(int m, int r, int a, int h) { return new CardAbilitiesTruth.BuffDto { buffType = BT1, meleeAttackChange = m, rangeAttackChange = r, armourChange = a, healthChange = h }; }
    static CardAbilitiesTruth.BuffDto Bt3(int trait, int traitValue) { return new CardAbilitiesTruth.BuffDto { buffType = BT3, trait = trait, traitValue = traitValue }; }
    static CardAbilitiesTruth.LogicDto Row(int ca, int ta, CardAbilitiesTruth.BuffDto b) { return new CardAbilitiesTruth.LogicDto { chosenAbility = ca, targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = ta }, buff = b }; }
    static CardAbilitiesTruth.CardDto Tc(string id, params CardAbilitiesTruth.LogicDto[] rows)
    {
        return new CardAbilitiesTruth.CardDto { id = id, name = id, cardType = 20, abilities = new[] { new CardAbilitiesTruth.AbilityDto { trigger = 0, logic = rows } } };
    }
    static CardAbilitiesTruth.CardDto TcWith(string id, CardAbilitiesTruth.BuffDto b) { return Tc(id, Row(30, 30, b)); }
    static RuleCore.BuffOthersBulkSnapshot Snap(CardAbilitiesTruth.CardDto tc, out string why) { return RuleCore.BuffOthers3DecodeSnapshotForTest(tc, out why); }
    static bool Reject(OwnerAssertReporter R, string label, CardAbilitiesTruth.CardDto tc, string needle)
    {
        string why; var s = Snap(tc, out why);
        return R.Ok(s == null && why != null && (needle == null || why.IndexOf(needle, StringComparison.Ordinal) >= 0), label, "snap=" + (s == null ? "null" : "accepted") + " why=" + why);
    }
    static bool Accept(OwnerAssertReporter R, string label, CardAbilitiesTruth.CardDto tc)
    {
        string why; var s = Snap(tc, out why);
        return R.Ok(s != null, label, s != null ? ("frame=" + s.FrameKey + " kind=" + s.Kind[0] + " rows=" + s.RowCount) : ("why=" + why));
    }

    // ==================================================================================================
    //  DATA：3 张 live 新认领精确解码 / 全池 58 卡（旧 55 逐字不变 + 新 3）/ 已知 Drift 仅 2 / 旧 owner 让路 / 非成员仍拒
    // ==================================================================================================
    static void SectionData(OwnerAssertReporter R, List<CardDef> pool)
    {
        HardReset(); CardAbilitiesTruth.WarmUp();
        R.Ok(pool != null && pool.Count >= 1142 && CardAbilitiesTruth.IsLoaded && CardAbilitiesTruth.Count >= 1351, "DATA.host.poolAndTruthLoaded", "pool=" + (pool == null ? -1 : pool.Count) + " truth=" + CardAbilitiesTruth.Count);

        // ① 3 张 live 新卡：真 truth DTO → 本帧 Order=6 解码；逐格核对 kinds/ta/bt/fm/expiry/trait/休眠残键。
        int acc = 0;
        for (int i = 0; i < NewIds.Length; i++)
        {
            string id = NewIds[i]; var c = Get(pool, id); var tc = CardAbilitiesTruth.Find(id); string why = null;
            var s = Snap(tc, out why);
            bool ok = c != null && tc != null && s != null && s.FrameKey == "trigger0_tactic_buffothers3_bulk" && string.Join(",", s.Kind) == NewKinds[i] && s.CardId == id && s.RowCount == 2;
            if (ok)
            {
                acc++;
                if (id == IdHardwired) ok = ok && s.Ca[0] == 30 && s.Ca[1] == 30 && s.Targeted == 1 && s.MaxTargets == 1 && s.EphemeralTraits == 1
                    && s.BuffType[0] == BT1 && s.BuffType[1] == BT1 && s.Ta[0] == 30 && s.Ta[1] == 90 && s.Expiry[0] == Pts && s.Expiry[1] == Pts
                    && s.Melee[0] == 1 && s.Ranged[0] == 1 && s.Armour[0] == 0 && s.Health[0] == 0 && s.Armour[1] == 1 && s.Melee[1] == 0 && s.Health[1] == 0
                    && s.DoNotStack[0] == 1 && s.DoNotStack[1] == 1 && s.FurtherMultiplier[0] == 0 && s.FurtherMultiplier[1] == 0 && s.DormantDamage[0] == 1 && s.DormantDamage[1] == 1 && s.DormantHeal[0] == 0 && s.DormantHeal[1] == 0;
                else if (id == IdScragEm) ok = ok && s.Ca[0] == 30 && s.Ca[1] == 30 && s.Targeted == 1 && s.MaxTargets == 0 && s.EphemeralTraits == 0
                    && s.BuffType[0] == BT3 && s.BuffType[1] == BT3 && s.Ta[0] == 30 && s.Ta[1] == 90 && s.Expiry[0] == Perm && s.Expiry[1] == Perm
                    && s.TraitNumber[0] == 460 && s.TraitKey[0] == "flank" && s.TraitValue[0] == 0 && s.TraitNumber[1] == 980 && s.TraitKey[1] == "vanguard" && s.TraitValue[1] == 0
                    && s.FurtherMultiplier[0] == 1 && s.FurtherMultiplier[1] == 1 && s.DormantArmour[0] == 1 && s.DormantArmour[1] == 1 && s.DormantHealth[0] == 3 && s.DormantHealth[1] == 3 && s.DormantDamage[0] == 1 && s.DormantDamage[1] == 1;
                else if (id == IdMasterOfArms) ok = ok && s.Ca[0] == 30 && s.Ca[1] == 30 && s.Targeted == 0 && s.MaxTargets == 1 && s.EphemeralTraits == 0
                    && s.BuffType[0] == BT3 && s.BuffType[1] == BT1 && s.Ta[0] == 120 && s.Ta[1] == 120 && s.Expiry[0] == Eot && s.Expiry[1] == Eot
                    && s.TraitNumber[0] == 350 && s.TraitKey[0] == "blast" && s.TraitValue[0] == 2 && s.Melee[1] == 1 && s.Ranged[1] == 0 && s.Armour[1] == 0 && s.Health[1] == 0
                    && s.FurtherMultiplier[0] == 0 && s.FurtherMultiplier[1] == 0 && s.DoNotStack[0] == 0 && s.DoNotStack[1] == 0 && s.DormantDamage[0] == 1 && s.DormantDamage[1] == 1;
            }
            R.Ok(ok, "DATA.live.decode." + (id.Length > 12 ? id.Substring(0, 8) : id) + ".kinds=" + NewKinds[i], s != null ? ("frame=" + s.FrameKey + " rows=" + s.RowCount + " bt=" + string.Join("/", s.BuffType) + " ta=" + string.Join("/", s.Ta) + " fm=" + string.Join("/", s.FurtherMultiplier) + " exp=" + string.Join("/", s.Expiry) + " trait=" + string.Join("/", s.TraitNumber) + ":" + string.Join("/", s.TraitKey) + ":" + string.Join("/", s.TraitValue) + " dormA=" + string.Join("/", s.DormantArmour) + " dormH=" + string.Join("/", s.DormantHealth) + " dormD=" + string.Join("/", s.DormantDamage)) : ("why=" + why));
        }
        R.Ok(acc == 3, "DATA.live.acceptedCount=3.cards", "acc=" + acc);
        for (int i = 0; i < NewIds.Length; i++)
        {
            string id = NewIds[i]; var c = Get(pool, id); var tc = CardAbilitiesTruth.Find(id); string pw;
            string rw = RuleCore.BuffOthers3RuntimeProbeForTest(c, tc, out pw);
            R.Ok(rw == null && pw == null && MDrift == 0, "DATA.live.runtimeProjection.ok." + (id.Length > 12 ? id.Substring(0, 8) : id), "rw=" + (rw ?? "null") + " planWhy=" + (pw ?? "null") + " drift=" + MDrift);
        }
        R.Ok(AllCountersZero(Now()), "DATA.live.pureDecodeProjectionCountersAllZero", KD(new Kit(), Now()));

        // ② 全池精确认领（生产门 StructuredAtomOwnsRowComposerTacticForTest，真池 1142）：58 卡 = 旧 55 逐字 + 新 3 逐 id/kinds。
        HardReset(); var oldExp = new Dictionary<string, string>(StringComparer.Ordinal); for (int i = 0; i < Old55.Length; i++) { int p = Old55[i].IndexOf('|'); oldExp[Old55[i].Substring(0, p)] = Old55[i].Substring(p + 1); }
        var newExp = new Dictionary<string, string>(StringComparer.Ordinal); for (int i = 0; i < NewIds.Length; i++) newExp[NewIds[i]] = NewKinds[i];
        // 会话516 范围更新（76 卡合并世界）：主仓又合入 costchange2/draw_next/damage_next/buffothers3b/eventctx 等线，全池自然认领 58→76。
        // 旧 55 与原 New3 逐字不变；余下 18 张他线/本帧扩面新卡逐 id+kinds 钉死（实测，非放宽）。
        // 会话517 Wave2 最小原位适配（P-DRAW/P-DMG/P-SELF 三试点合并实测）：仍 76 = 旧55 + 本帧新3 + ext18；ext 中 6 项 kinds 换主——ASH53/SOR58/dcbd2852…/c4ff2790… LineA.DrawExpanded→Draw（P-DRAW）；GOF30 TacticDamageBulk.Damage,TacticDamageNext.StunDormant→Damage,Stun、GSC59 TacticDamageNext.HandScaledDamage→Damage（P-DMG）；old55/new3/ext 其余 12 项逐字不变（extOk 仍 18）。
        var extExp = new Dictionary<string, string>(StringComparer.Ordinal);
        extExp["3e99603a7b7b2c54c8f1ad40250ee2ae"] = "LineA.DrawExpanded,TacticCostChange.PrevFilteredCost";
        extExp["508002f5d7ee54f4686aefa2e6adce41"] = "BuffOthers3.AddStats,BuffOthers3.AddTrait";
        extExp["8425b809e9e64e24f9035f709f5aaee4"] = "BuffOthers3.AddStats,BuffOthers3.AddTrait,BuffOthers3.AddStats";
        extExp["9f4e1b7ea9f00da458c6a859a4e958c8"] = "BuffOthers3.AddStats,BuffOthers3.AddTrait";
        extExp["ASH53"] = "Draw";
        extExp["EC40"] = "LineA.FixedDamage,EventCtx.FollowUpSchedule";
        extExp["GOF30"] = "Damage,Stun";
        extExp["GSC59"] = "Damage";
        extExp["SAU58"] = "TacticCostChange.BuffEffectCost,LineA.DrawExpanded";
        extExp["SOR58"] = "Draw";
        extExp["UM39"] = "EventCtx.FollowUpSchedule";
        extExp["b14d1db2b0730d649b3bec35af100363"] = "BuffOthers3.AddTrait";
        extExp["b3dce3f10cc118541910156ec8da1d9b"] = "LineA.DrawExpanded,TacticCostChange.BuffEffectCost";
        extExp["c4ff279078605aa42942c8dd16b77147"] = "Draw";
        extExp["cbc9d98e39cc7fb4fa6f94c7e69bda18"] = "LineA.CreateFixed,TacticCostChange.HandBuffCost";
        extExp["dcbd28525888ce54aaa93a47ba4de1e6"] = "Draw";
        extExp["e874c2bd84895e64694daa44bd5fd5c2"] = "BuffOthers3.AddStats";
        extExp["ef596edae1828bd46bfc4348535a3acc"] = "BuffOthers3.AddTrait,BuffOthers3.AddStats";
        int extOk = 0;
        int claims = 0, oldOk = 0, newOk = 0, badCount = 0; var bad = new List<string>(); var newSeen = new List<string>();
        for (int i = 0; i < pool.Count; i++)
        {
            var c = pool[i]; if (c == null) continue;
            bool owns = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(c);
            if (!owns) continue;
            claims++;
            var snaps = RuleCore.StructuredAtomRowComposerSnapshotForTest(c);
            if (snaps == null || snaps.Length != 1) { badCount++; bad.Add(c.Id + ":snap"); continue; }
            string kinds = string.Join(",", snaps[0].StepKinds); string exp;
            if (newExp.TryGetValue(c.Id, out exp)) { newSeen.Add(c.Id); if (kinds == exp && snaps[0].Lane == "tactic_body_row_composer") newOk++; else { badCount++; bad.Add(c.Id + ":newKinds=" + kinds); } }
            else if (oldExp.TryGetValue(c.Id, out exp)) { if (kinds == exp && snaps[0].Lane == "tactic_body_row_composer") oldOk++; else { badCount++; bad.Add(c.Id + ":oldKinds=" + kinds + " exp=" + exp); } }
            else if (extExp.TryGetValue(c.Id, out exp)) { if (kinds == exp && snaps[0].Lane == "tactic_body_row_composer") extOk++; else { badCount++; bad.Add(c.Id + ":extKinds=" + kinds + " exp=" + exp); } }
            else { badCount++; bad.Add(c.Id + ":unexpectedOwnerKinds=" + kinds); }
        }
        newSeen.Sort(StringComparer.Ordinal); var newSeenJoined = string.Join("|", newSeen.ToArray());
        R.Ok(claims == 76 && oldOk == 55 && newOk == 3 && extOk == 18 && badCount == 0 && newSeenJoined == string.Join("|", new[] { IdMasterOfArms, IdHardwired, IdScragEm }.SortOrdinal()), "DATA.pool.v23Claims76.exactIdsAndKinds.old55Unchanged.new3BuffOthers3.ext18MergedLines", "claims=" + claims + " oldOk=" + oldOk + "/55 newOk=" + newOk + "/3 extOk=" + extOk + "/18 newSeen=[" + newSeenJoined + "] bad=" + string.Join(";", bad.ToArray()));
        R.Ok(oldOk == 55 && newOk == 3 && extOk == 18, "DATA.pool.oldOwnersNotStolen.newFrameOnlyAdds3", "oldOk=" + oldOk + " newOk=" + newOk + " extOk=" + extOk);
        int kernelDrift = RuleCore.StructuredAtomRowComposerDriftForTest;
        R.Ok(kernelDrift == 2 && MDrift == 0 && MRuns == 0 && MSteps == 0 && MHits == 0 && MDeclined == 0 && MStat == 0 && MTrait == 0, "DATA.pool.scan.onlyKnownBoundaryDrift2.ownDrift0.zeroExecCounters", "kernelDrift=" + kernelDrift + " " + KD(new Kit(), Now()));
        // 已知边界两张仍不被本帧认领：Cadian Honour / GOF38（前者非普通战术形状/后归 BuffOthers2 Order5 形状）；均不在 claims 集。
        var g38 = Get(pool, "GOF38"); var cad = Get(pool, "3a52026b99bb56f40aa9dc130fc66f34");
        R.Ok(g38 != null && cad != null && !RuleCore.StructuredAtomOwnsRowComposerTacticForTest(g38) && !RuleCore.StructuredAtomOwnsRowComposerTacticForTest(cad) && !newExp.ContainsKey("GOF38") && !newExp.ContainsKey(cad.Id), "DATA.knownBoundary.CadianHonourAndGOF38.notOwnedByBuffOthers3", "g38=" + (g38 != null) + " cad=" + (cad != null));

        // ③ 旧结构化战术 owner 让路：B558 的 35 张旧 owner 探针逐张经本帧 TryDecodeTruth 全 false（含「让路」）且零计数零 Drift。
        string[] legacyProbe = { "ASH42", "ASH37", "SW39", "SW50", "SW52", "TAU53", "GSC57", "TL63", "TL64", "UM31", "UM60", "f279c5cf1c3e16e4db6b9df4d941ad11", "684196db974ab254090f39ef6e89868c", "5b5425f6e2848b449807bd1643d0d936", "BL54", "GSC42", "GSC43", "UM41", "TL31", "TAU46", "TAU49", "a58e05916eb5e994daa0349cbe237001", "4d4b9170663891f488c0e96ee8e55ba1", "DA53", "GSC58", "TAU52", "TL33", "TAU39", "TAU41", "TAU50", "TL32", "TL39", "TL48", "SW55" };
        HardReset(); int legOk = 0, legTot = 0; var legBad = new List<string>();
        for (int i = 0; i < legacyProbe.Length; i++)
        {
            string id = legacyProbe[i]; var c = Get(pool, id); if (c == null) continue; var tc = CardAbilitiesTruth.Find(id); if (tc == null) continue;
            legTot++; string pw; string rw = RuleCore.BuffOthers3RuntimeProbeForTest(c, tc, out pw);
            if (rw == null && pw != null && pw.IndexOf("让路", StringComparison.Ordinal) >= 0) legOk++; else legBad.Add(id + ":" + (pw ?? "null"));
        }
        R.Ok(legTot >= 20 && legOk == legTot && AllCountersZero(Now()), "DATA.legacyStructuredOwners.yield.notStolen.zeroOwnCounters", "ok=" + legOk + "/" + legTot + " bad=" + string.Join(";", legBad.ToArray()));

        // ④ 非普通战术（运行期 SpellType≠0）仍拒：真池真 CardDef；本帧单独询问（ForTest）给出 SpellType 原因，零 Drift 零计数。
        HardReset(); // 会话516 范围更新：Codicil 270 三卡（e874…/ef59…/b14d…）现由 buffothers3b 白名单 {0,270} 正当整卡认领（正例见 B568），移出非普通战术负向表；原位换仍被运行期 SpellType 白名单拒绝的真卡：Diabolic Strength(90)/Antrak Silk(260)/Enhanced Aggression(240)，ASH56(210) 原样，条数仍 4。
        string[] nonPlain = { "7bf8ce67fb6be4744ae44345a5b465fd", "5a8a11b2a89796f48b34fbec8db6f452", "GSC53", "ASH56" };
        for (int i = 0; i < nonPlain.Length; i++)
        {
            var c = Get(pool, nonPlain[i]); var tc = CardAbilitiesTruth.Find(nonPlain[i]); string pw;
            string rw = RuleCore.BuffOthers3RuntimeProbeForTest(c, tc, out pw);
            string needle = "SpellType=" + (c != null ? c.SpellType : -1);
            R.Ok(c != null && tc != null && c.SpellType != 0 && rw == null && pw != null && pw.IndexOf(needle, StringComparison.Ordinal) >= 0 && MDrift == 0, "DATA.nonPlainTactic.rejected." + nonPlain[i] + "." + needle, "spellType=" + (c != null ? c.SpellType : -999) + " planWhy=" + pw);
        }
        R.Ok(AllCountersZero(Now()), "DATA.nonPlain.pureZeroCounters", KD(new Kit(), Now()));

        // ⑤ 投影不闭合的白名单行：Wreckin Ball / More Dakka（bt3 行带 GOF* 白名单）/ Worst Temper（l1 白名单）在形状层直接拒（⛔ 不产生新 Drift），零计数。
        // 会话516 范围更新：Wreckin Ball/More Dakka/Worst Temper 三卡的白名单投影已由 buffothers3b 实算放行并整卡认领（正例见 B568），不再于形状层拒。原位换仍被本帧形状层拒绝的真卡：GOF74 / BL40 / DA73（动态或非中性 multiplier）。
        HardReset(); string[] whitelistLive = { "GOF74", "BL40", "DA73" };
        for (int i = 0; i < whitelistLive.Length; i++)
        {
            var c = Get(pool, whitelistLive[i]); var tc = CardAbilitiesTruth.Find(whitelistLive[i]); string why;
            var s = Snap(tc, out why);
            R.Ok(c != null && tc != null && s == null && why != null && why.IndexOf("multiplier", StringComparison.Ordinal) >= 0 && MDrift == 0, "DATA.dynamicMultiplierStillRejected.shapeRejected.zeroDrift." + whitelistLive[i], "snap=" + (s != null) + " why=" + why);
        }
        R.Ok(AllCountersZero(Now()), "DATA.whitelist.pureDecodeZeroCountersZeroDrift", KD(new Kit(), Now()));
        HardReset();
    }

    // ==================================================================================================
    //  POS_LIVE：3 张 live 新认领卡真执行（真池 CardDef + 真 truth DTO → Order=6 帧 Dispatch → 唯一原语）
    // ==================================================================================================
    static void SectionPosLive(OwnerAssertReporter R, List<CardDef> pool)
    {
        var cH = Get(pool, IdHardwired); var tH = CardAbilitiesTruth.Find(IdHardwired);

        // ── 1) Hardwired Destruction ────────────────────────────────────────────────────────────────────────
        // A：chosen=普通友军（无 frenzied=destroyer）⇒ roww0 ta30 带旗标直接档照落 PTS melee+1/ranged+1；row1 ta90 条件不中 ⇒ 空表。fired1 steps2 stat1，无伤害/无召唤/无部署，RNG0。
        {
            ResetMine(); var ctx = Ctx(pool, SeedBase + 1); var hero = OwnHero(ctx); var mate = Place(ctx, 0, 0, Troop("B566_HD_M", 3, 6, 2)); var foe = Place(ctx, 1, 0, Troop("B566_HD_F", 4, 7, 3));
            int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count; int b0 = CountBoard(ctx, 0), b1 = CountBoard(ctx, 1); Kit k0 = Now(); int fired;
            bool ex = RuleCore.BuffOthers3TryExecuteForTest(ctx, 0, cH, tH, mate, out fired); Kit k1 = Now();
            bool on = mate.Attack == 4 && mate.RangedAttack == 3 && mate.Armor == 0 && mate.Health == 6 && mate.MaxHealth == 6 && TempCount(mate) == 2
                && HasTempN(mate, "attack", 1, 0, true, "atombob3:" + IdHardwired + "#1") && HasTempN(mate, "ranged", 1, 0, true, "atombob3:" + IdHardwired + "#1")
                && hero.Attack == 2 && hero.RangedAttack == 1 && hero.Armor == 0 && hero.Health == 34 && hero.MaxHealth == 40 && TempCount(hero) == 0
                && foe.Attack == 4 && foe.RangedAttack == 3 && foe.Armor == 0 && foe.Health == 7 && TempCount(foe) == 0
                && ctx.RandomNumbersIndex == ri0 && CountBoard(ctx, 0) == b0 && CountBoard(ctx, 1) == b1 && !AnyUnitCardId(ctx, "SAU5");
            R.Ok(ex && fired == 1 && on && ExecDeltaN(k0, k1, 1, 2, 1, 0, 1, 0) && CountLog(ctx, ev0, "TsbApplyAddStats(同倍率行副本)") == 1 && CountLog(ctx, ev0, "summon{SAU5}") >= 1 && CountLog(ctx, ev0, "⛔不施加[damage{1..1 type=0 vo=0} summon{SAU5} playersAffected=10") >= 1,
                "POS.live.HardwiredDestruction.plainAlly.ta30Flagged.row0PTS.melee+1ranged+1.twoTemps.srcOwnToken.row1ta90Empty.dormantNotApplied.fired1", "ex=" + ex + " fired=" + fired + " mate[" + CoreStats(mate) + " " + TempDump(mate) + "] hero[" + CoreStats(hero) + "] foe[" + CoreStats(foe) + "] rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " " + KD(k0, k1));
        }
        // B：chosen=带 destroyer(frenzied 680) 的友军 ⇒ row0 落 PTS melee+1 ranged+1；row1 ta90 命中再落 PTS armour+1。fired2 steps2 stat2 hits2；休眠 damage1 不伤血、休眠 summon SAU5 不召唤；令牌 #1。
        {
            ResetMine(); var ctx = Ctx(pool, SeedBase + 2); var hero = OwnHero(ctx); var mate = Place(ctx, 0, 0, Troop("B566_HD_M2", 3, 6, 2)); var foe = Place(ctx, 1, 0, Troop("B566_HD_F2", 4, 7, 3));
            mate.AddKeyword("destroyer", 1);
            int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count; int b0 = CountBoard(ctx, 0), b1 = CountBoard(ctx, 1); Kit k0 = Now(); int fired;
            bool ex = RuleCore.BuffOthers3TryExecuteForTest(ctx, 0, cH, tH, mate, out fired); Kit k1 = Now();
            bool on = mate.Attack == 4 && mate.RangedAttack == 3 && mate.Armor == 1 && mate.Health == 6 && mate.MaxHealth == 6 && TempCount(mate) == 3
                && HasTempN(mate, "attack", 1, 0, true, "atombob3:" + IdHardwired + "#1") && HasTempN(mate, "ranged", 1, 0, true, "atombob3:" + IdHardwired + "#1") && HasTempN(mate, "armour", 1, 0, true, "atombob3:" + IdHardwired + "#1")
                && hero.Attack == 2 && hero.RangedAttack == 1 && hero.Armor == 0 && TempCount(hero) == 0
                && foe.Attack == 4 && foe.Armor == 0 && foe.Health == 7 && TempCount(foe) == 0
                && ctx.RandomNumbersIndex == ri0 && CountBoard(ctx, 0) == b0 && CountBoard(ctx, 1) == b1 && !AnyUnitCardId(ctx, "SAU5");
            R.Ok(ex && fired == 2 && on && ExecDeltaN(k0, k1, 1, 2, 2, 0, 2, 0) && CountLog(ctx, ev0, "TsbApplyAddStats(同倍率行副本)") == 2 && CountLog(ctx, ev0, "untilPlayerTurnStart(施放者下个回合开始撤)") >= 2,
                "POS.live.HardwiredDestruction.destroyerAlly.row0+row1ta90bothHit.PTS.melee+1ranged+1armour+1.threeTemps.srcOwnToken.dormantDamageSummonNotApplied.fired2", "ex=" + ex + " fired=" + fired + " mate[" + CoreStats(mate) + " " + TempDump(mate) + "] hero[" + CoreStats(hero) + "] foe[" + CoreStats(foe) + "] rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " " + KD(k0, k1));
            Kit kStay = Now(); if (ex) EndAndPump(ctx);
            R.Ok(ex && ctx.Active == 1 && mate.Attack == 4 && mate.RangedAttack == 3 && mate.Armor == 1 && mate.Health == 6 && TempCount(mate) == 3 && foe.Health == 7 && NoExec(kStay, Now()),
                "POS.live.HardwiredDestruction.PTS.survivesOwnEndTurn.statsHeld.countersFrozen", "active=" + ctx.Active + " mate[" + CoreStats(mate) + " " + TempDump(mate) + "] foe[" + CoreStats(foe) + "] " + KD(kStay, Now()));
        }

        // ── 2) GOF36 Scrag 'Em ───────────────────────────────────────────────────────────────────────────────
        // A：chosen=步兵友军（keywordId5，不满足 row1 keywordFilter=10 vehicle）⇒ 仅 row0 永久 flank；fm=1 恒等；休眠 armour+1/health+3(healthValueOptions=17) 不施加。fired1 steps2 trait1。
        {
            ResetMine(); var ctx = Ctx(pool, SeedBase + 11); var hero = OwnHero(ctx); var mate = Place(ctx, 0, 0, Troop("B566_SC_M", 3, 6, 2)); var foe = Place(ctx, 1, 0, Troop("B566_SC_F", 4, 7, 3));
            int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count; Kit k0 = Now(); int fired;
            bool ex = RuleCore.BuffOthers3TryExecuteForTest(ctx, 0, Get(pool, IdScragEm), CardAbilitiesTruth.Find(IdScragEm), mate, out fired); Kit k1 = Now();
            bool on = mate.Attack == 3 && mate.RangedAttack == 2 && mate.Armor == 0 && mate.Health == 6 && mate.MaxHealth == 6 && TempCount(mate) == 0 && mate.KwValue("flank") == 1 && mate.KwValue("vanguard") == 0
                && hero.Attack == 2 && hero.Armor == 0 && hero.Health == 34 && TempCount(hero) == 0 && hero.KwValue("flank") == 0
                && foe.Attack == 4 && foe.Armor == 0 && foe.Health == 7 && TempCount(foe) == 0 && foe.KwValue("flank") == 0 && ctx.RandomNumbersIndex == ri0;
            R.Ok(ex && fired == 1 && on && ExecDeltaN(k0, k1, 1, 2, 1, 0, 0, 1) && CountLog(ctx, ev0, "flank(460)") >= 1 && CountLog(ctx, ev0, "fm=1(恒等×1) 永久") >= 1 && CountLog(ctx, ev0, "永久 addTrait(3)") >= 2 && CountLog(ctx, ev0, "⛔不施加[attr m=0 r=0 a=1 h=3") >= 2,
                "POS.live.GOF36.infantryAlly.bt3fm1.permanentFlankOnly.row1keywordFilter10Miss.dormantArmour1Health3Vo17NotApplied.KwValue1not2.fired1", "ex=" + ex + " fired=" + fired + " mate[" + CoreStats(mate) + " flank=" + mate.KwValue("flank") + " vanguard=" + mate.KwValue("vanguard") + " " + TempDump(mate) + "] hero[" + CoreStats(hero) + "] foe[" + CoreStats(foe) + "] rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " " + KD(k0, k1));
        }
        // B：chosen=载具友军（keywordId10 vehicle）⇒ row0 flank + row1 vanguard 双永久；攻击/远程/护甲/生命不变（休眠属性未施加）；fired2 steps2 trait2 hits2；回合末保持。
        {
            ResetMine(); var ctx = Ctx(pool, SeedBase + 12); var hero = OwnHero(ctx); var mate = Place(ctx, 0, 0, Vehicle("B566_SC_V", 3, 6, 2)); var foe = Place(ctx, 1, 0, Troop("B566_SC_F2", 4, 7, 3));
            int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count; Kit k0 = Now(); int fired;
            bool ex = RuleCore.BuffOthers3TryExecuteForTest(ctx, 0, Get(pool, IdScragEm), CardAbilitiesTruth.Find(IdScragEm), mate, out fired); Kit k1 = Now();
            bool on = mate.Attack == 3 && mate.RangedAttack == 2 && mate.Armor == 0 && mate.Health == 6 && mate.MaxHealth == 6 && TempCount(mate) == 0 && mate.KwValue("flank") == 1 && mate.KwValue("vanguard") == 1
                && hero.Attack == 2 && hero.KwValue("flank") == 0 && hero.KwValue("vanguard") == 0 && TempCount(hero) == 0
                && foe.KwValue("flank") == 0 && foe.KwValue("vanguard") == 0 && foe.Health == 7 && ctx.RandomNumbersIndex == ri0;
            R.Ok(ex && fired == 2 && on && ExecDeltaN(k0, k1, 1, 2, 2, 0, 0, 2) && CountLog(ctx, ev0, "flank(460)") >= 1 && CountLog(ctx, ev0, "vanguard(980)") >= 1,
                "POS.live.GOF36.vehicleAlly.row0flank+row1vanguard.bothPermanent.KwValue1each.statsUnchanged.dormantNotApplied.fired2", "ex=" + ex + " fired=" + fired + " mate[" + CoreStats(mate) + " flank=" + mate.KwValue("flank") + " vanguard=" + mate.KwValue("vanguard") + " " + TempDump(mate) + "] hero[" + CoreStats(hero) + " flank=" + hero.KwValue("flank") + " vanguard=" + hero.KwValue("vanguard") + "] foe[" + CoreStats(foe) + "] rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " " + KD(k0, k1));
            Kit kStay = Now(); if (ex) EndAndPump(ctx);
            R.Ok(ex && mate.KwValue("flank") == 1 && mate.KwValue("vanguard") == 1 && mate.Attack == 3 && mate.RangedAttack == 2 && mate.Armor == 0 && mate.Health == 6 && mate.MaxHealth == 6 && TempCount(mate) == 0 && NoExec(kStay, Now()),
                "POS.live.GOF36.afterOwnEndTurn.traitsPersist.statsStillPlain.countersFrozen", "active=" + ctx.Active + " mate[" + CoreStats(mate) + " flank=" + mate.KwValue("flank") + " vanguard=" + mate.KwValue("vanguard") + " " + TempDump(mate) + "] " + KD(kStay, Now()));
        }

        // ── 3) Master of Arms ────────────────────────────────────────────────────────────────────────────────
        // ta120 带 friendlyUnits/includeSpells/maxTargets 旗标 → 直接档仍取施放方督军（chosen=enemy 也无关）；row0 bt3 EOT blast350 val2；row1 bt1 EOT melee+1；休眠 damage{1..3 type5 vo90} 不施加；pa=10 死字段无碍。
        {
            ResetMine(); var ctx = Ctx(pool, SeedBase + 21); var hero = OwnHero(ctx); var foeHero = FoeHero(ctx); var mate = Place(ctx, 0, 0, Troop("B566_MA_M", 3, 6, 2)); var foe = Place(ctx, 1, 0, Troop("B566_MA_F", 4, 7, 3));
            int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count; int hA0 = hero.Attack, hR0 = hero.RangedAttack, hArm0 = hero.Armor, hHp0 = hero.Health, hM0 = hero.MaxHealth; int fA0 = foeHero.Attack, fHp0 = foeHero.Health; int tA0 = foe.Attack, tHp0 = foe.Health; Kit k0 = Now(); int fired;
            bool ex = RuleCore.BuffOthers3TryExecuteForTest(ctx, 0, Get(pool, IdMasterOfArms), CardAbilitiesTruth.Find(IdMasterOfArms), foe, out fired); Kit k1 = Now();
            bool on = hero.Attack == hA0 + 1 && hero.RangedAttack == hR0 && hero.Armor == hArm0 && hero.Health == hHp0 && hero.MaxHealth == hM0 && hero.KwValue("blast") == 2 && TempCount(hero) == 2
                && HasTempN(hero, "attack", 1, 0, false, "atombob3:" + IdMasterOfArms + "#1") && HasTempK(hero, "blast", 2)
                && foeHero.Attack == fA0 && foeHero.Health == fHp0 && foeHero.KwValue("blast") == 0 && TempCount(foeHero) == 0
                && foe.Attack == tA0 && foe.Health == tHp0 && foe.Armor == 0 && foe.KwValue("blast") == 0 && TempCount(foe) == 0
                && mate.Attack == 3 && mate.Health == 6 && mate.Armor == 0 && TempCount(mate) == 0 && ctx.RandomNumbersIndex == ri0;
            R.Ok(ex && fired == 2 && on && ExecDeltaN(k0, k1, 1, 2, 2, 0, 1, 1) && CountLog(ctx, ev0, "blast(350) traitValue=2") >= 1 && CountLog(ctx, ev0, "TsbApplyAddStats(同倍率行副本)") == 1 && CountLog(ctx, ev0, "⛔不施加[attr m=0 r=0 a=0 h=0 damage=1 heal=0；damage{1..3 type=5 vo=90} playersAffected=10") >= 1 && CountLog(ctx, ev0, "⛔不施加[damage{1..3 type=5 vo=90} playersAffected=10") >= 2,
                "POS.live.MasterOfArms.ta120FlaggedDirect.ownHeroOnly.bt3EOTblast2+bt1EOTattack+1.chosenEnemyIgnored.dormantDamageNotApplied.fired2", "ex=" + ex + " fired=" + fired + " hero[" + CoreStats(hero) + " blast=" + hero.KwValue("blast") + " " + TempDump(hero) + "] foeHero[" + CoreStats(foeHero) + "] mate[" + CoreStats(mate) + "] foe[" + CoreStats(foe) + "] rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " " + KD(k0, k1));
            Kit kStay = Now(); if (ex) EndAndPump(ctx);
            R.Ok(ex && ctx.Active == 1 && hero.Attack == hA0 && hero.RangedAttack == hR0 && hero.Armor == hArm0 && hero.Health == hHp0 && hero.MaxHealth == hM0 && hero.KwValue("blast") == 0 && TempCount(hero) == 0 && NoExec(kStay, Now()),
                "POS.live.MasterOfArms.afterOwnEndTurn.blastReverts0.attackReverts.temps0.countersFrozen", "active=" + ctx.Active + " hero[" + CoreStats(hero) + " blast=" + hero.KwValue("blast") + " " + TempDump(hero) + "] " + KD(kStay, Now()));
        }
        ResetMine();
    }

    // ==================================================================================================
    //  POS_SYNTH：D1 私有适配器行为 / D2 pa 放行 / D3 maxTargets·休眠残键·bt3 休眠属性 / bt1 fm 真倍率（s508 口径）
    // ==================================================================================================
    static void SectionPosSynth(OwnerAssertReporter R, List<CardDef> pool)
    {
        // ① D1 ta30 带旗标直接档：合成 crit {ta30, friendlyUnits=1, includeMinions=1, keywordFilter=10(vehicle), maxTargets=1, targetSelectMethod=7}；chosen=步兵友军（不符筛选）仍落 melee+2。
        {
            ResetMine(); var ctx = Ctx(pool, SeedBase + 40); var u = Place(ctx, 0, 0, Troop("B566_SYN_T30", 2, 5, 1)); var foe = Place(ctx, 1, 0, Troop("B566_SYN_T30F", 3, 6, 1));
            var tc = TcWith("B566_SYN_T30", Bt1(2, 0, 0, 0)); tc.abilities[0].logic[0].targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 30, friendlyUnits = 1, includeMinions = 1, keywordFilter = 10, maxTargets = 1, targetSelectMethod = 7 };
            string why; var s = Snap(tc, out why); int ri0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int fired;
            bool ok = RuleCore.BuffOthers3TryExecuteForTest(ctx, 0, Tactic(tc.id, tc.name), tc, u, out fired); Kit k1 = Now();
            R.Ok(s != null && s.FrameKey == "trigger0_tactic_buffothers3_bulk" && s.Kind[0] == "BuffOthers3.AddStats" && s.Ta[0] == 30 && s.RowCount == 1 && ok && fired == 1 && u.Attack == 4 && u.RangedAttack == 1 && u.Armor == 0 && u.Health == 5 && TempCount(u) == 0 && foe.Attack == 3 && ctx.RandomNumbersIndex == ri0 && ExecDeltaN(k0, k1, 1, 1, 1, 0, 1, 0),
                "POS.synth.D1.ta30FlaggedDirect.critWithKeywordMaxTargets.chooseInfantryStillHits.melee+2.scb.fired1", "s=" + (s != null ? ("kind=" + s.Kind[0] + " ta=" + s.Ta[0]) : "null:" + why) + " fired=" + fired + " " + CoreStats(u) + " " + KD(k0, k1));
        }
        // ② D1 ta120 带旗标直接档：合成 crit {ta120, friendlyUnits=1, includeSpells=1, maxTargets=1, targetSelectMethod=6} bt1 EOT melee+1；chosen=敌方步兵 ⇒ 仍只命中施放方督军。
        {
            ResetMine(); var ctx = Ctx(pool, SeedBase + 41); var hero = OwnHero(ctx); var foeHero = FoeHero(ctx); var foe = Place(ctx, 1, 0, Troop("B566_SYN_T120F", 3, 6, 1));
            var b = Bt1(1, 0, 0, 0); b.untilEndOfTurn = 1; var tc = TcWith("B566_SYN_T120", b); tc.abilities[0].logic[0].targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 120, friendlyUnits = 1, includeSpells = 1, maxTargets = 1, targetSelectMethod = 6 };
            string why; var s = Snap(tc, out why); int ri0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int fired;
            bool ok = RuleCore.BuffOthers3TryExecuteForTest(ctx, 0, Tactic(tc.id, tc.name), tc, foe, out fired); Kit k1 = Now();
            R.Ok(s != null && s.Kind[0] == "BuffOthers3.AddStats" && s.Ta[0] == 120 && ok && fired == 1 && hero.Attack == 3 && hero.RangedAttack == 1 && hero.Armor == 0 && TempCount(hero) == 1 && HasTempN(hero, "attack", 1, 0, false, "atombob3:") && foeHero.Attack == 2 && TempCount(foeHero) == 0 && foe.Attack == 3 && foe.Health == 6 && TempCount(foe) == 0 && ctx.RandomNumbersIndex == ri0 && ExecDeltaN(k0, k1, 1, 1, 1, 0, 1, 0),
                "POS.synth.D1.ta120FlaggedDirect.critWithIncludeSpellsMaxTargets.chooseEnemyStillBuffsOwnHeroOnly.EOTattack+1.fired1", "s=" + (s != null ? ("kind=" + s.Kind[0] + " ta=" + s.Ta[0]) : "null:" + why) + " fired=" + fired + " hero[" + CoreStats(hero) + " " + TempDump(hero) + "] foeHero[" + CoreStats(foeHero) + "] foe[" + CoreStats(foe) + "] " + KD(k0, k1));
        }
        // ③ D2 playersAffected 死字段：bt1 永久 melee+1 @ pa∈{0,10,20} 三者解码/落点逐字相同；bt3 stealth EOT? 用永久 presence stealth @ pa=10 亦落 KwValue1。均 fired1 零 RNG。
        for (int pi = 0; pi < 3; pi++)
        {
            int pa = pi == 0 ? 0 : (pi == 1 ? 10 : 20);
            ResetMine(); var ctx = Ctx(pool, SeedBase + 45 + pi); var u = Place(ctx, 0, 0, Troop("B566_SYN_PA" + pa, 2, 5, 1));
            var tc = TcWith("B566_SYN_PA" + pa, Bt1(1, 0, 0, 0)); tc.abilities[0].logic[0].playersAffected = pa;
            // 带 ta30 附带旗标（maxTargets=1）：BuffOthers2(Order=5) 只收纯 ta30 + pa=0 ⇒ 此形状由本帧接管，便于对照 pa 三值同结果。
            tc.abilities[0].logic[0].targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 30, maxTargets = 1 };
            string why; var s = Snap(tc, out why); int ri0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int fired;
            bool ok = RuleCore.BuffOthers3TryExecuteForTest(ctx, 0, Tactic(tc.id, tc.name), tc, u, out fired); Kit k1 = Now();
            R.Ok(s != null && ok && fired == 1 && u.Attack == 3 && u.RangedAttack == 1 && u.Armor == 0 && u.Health == 5 && TempCount(u) == 0 && ctx.RandomNumbersIndex == ri0 && ExecDeltaN(k0, k1, 1, 1, 1, 0, 1, 0),
                "POS.synth.D2.playersAffected" + pa + ".bt1.permanent.melee+1.sameOutcomeAsPa0.fired1", "s=" + (s != null) + " why=" + why + " fired=" + fired + " " + CoreStats(u) + " " + KD(k0, k1));
        }
        {
            ResetMine(); var ctx = Ctx(pool, SeedBase + 49); var u = Place(ctx, 0, 0, Troop("B566_SYN_PAT", 2, 5, 1));
            var tc = TcWith("B566_SYN_PAT", Bt3(70, 0)); tc.abilities[0].logic[0].playersAffected = 10;
            string why; var s = Snap(tc, out why); int ri0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int fired;
            bool ok = RuleCore.BuffOthers3TryExecuteForTest(ctx, 0, Tactic(tc.id, tc.name), tc, u, out fired); Kit k1 = Now();
            R.Ok(s != null && s.Kind[0] == "BuffOthers3.AddTrait" && ok && fired == 1 && u.KwValue("stealth") == 1 && u.Attack == 2 && u.Armor == 0 && u.Health == 5 && TempCount(u) == 0 && ctx.RandomNumbersIndex == ri0 && ExecDeltaN(k0, k1, 1, 1, 1, 0, 0, 1),
                "POS.synth.D2.playersAffected10.bt3.stealth.presencePermanent.KwValue1.fired1", "s=" + (s != null) + " why=" + why + " fired=" + fired + " stealth=" + u.KwValue("stealth") + " " + CoreStats(u) + " " + KD(k0, k1));
        }
        // ④ D3 卡级 maxTargets 展示元数据：0..16 放行（16 上界、2 中间）；合成卡 maxTargets=2 与 16 各执行同结果 melee+1。
        for (int mi = 0; mi < 2; mi++)
        {
            int mt = mi == 0 ? 2 : 16;
            ResetMine(); var ctx = Ctx(pool, SeedBase + 52 + mi); var u = Place(ctx, 0, 0, Troop("B566_SYN_MT" + mt, 2, 5, 1));
            var tc = TcWith("B566_SYN_MT" + mt, Bt1(1, 0, 0, 0)); tc.maxTargets = mt;
            string why; var s = Snap(tc, out why); Kit k0 = Now(); int fired;
            bool ok = RuleCore.BuffOthers3TryExecuteForTest(ctx, 0, Tactic(tc.id, tc.name), tc, u, out fired); Kit k1 = Now();
            R.Ok(s != null && s.MaxTargets == mt && ok && fired == 1 && u.Attack == 3 && u.Health == 5 && ExecDeltaN(k0, k1, 1, 1, 1, 0, 1, 0),
                "POS.synth.D3.cardMaxTargets" + mt + ".metadataAccepted.bt1.melee+1.fired1", "s=" + (s != null ? ("maxT=" + s.MaxTargets) : "null:" + why) + " fired=" + fired + " " + CoreStats(u) + " " + KD(k0, k1));
        }
        // ⑤ D3 同行休眠残块任意形状只入日志⛔不施加：bt1 永久 melee+1 + 休眠 damage{1..3 type5 vo90} + heal{2..4 vo90} + summon{SAU5,SAU9} + handBuff 非中性 + manaBuff{3,1,1}；真执行只 +1 攻击：不伤人、不治疗、不召唤、不生成手牌/能量。
        {
            ResetMine(); var ctx = Ctx(pool, SeedBase + 55); var u = Place(ctx, 0, 0, Troop("B566_SYN_DORM", 2, 5, 1)); var foe = Place(ctx, 1, 0, Troop("B566_SYN_DORMF", 4, 7, 3));
            var lg = Row(30, 30, Bt1(1, 0, 0, 0)); lg.playersAffected = 10;
            lg.damage = new CardAbilitiesTruth.DamageDto { minDamage = 1, maxDamage = 3, damageType = 5, valueOptions = 90 };
            lg.heal = new CardAbilitiesTruth.HealDto { minValue = 2, maxValue = 4, valueOptions = 90 };
            lg.summon = new CardAbilitiesTruth.SummonDto { unitsToSummon = new[] { "SAU5", "SAU9" } };
            lg.handBuff = new CardAbilitiesTruth.HandBuffDto { playersAffected = 10, limitedUses = 2, numberOfUses = 2, cardEffect = new CardAbilitiesTruth.BuffDto { buffType = 2, costChange = -1, untilEndOfTurn = 1 } };
            lg.manaBuff = new CardAbilitiesTruth.ManaBuffDto { manaAmount = 3, friendlyPlayer = 1, enemyPlayer = 1, refillMana = 1 };
            var tc = Tc("B566_SYN_DORM", lg);
            string why; var s = Snap(tc, out why); int ev0 = ctx.Events.Count; int ri0 = ctx.RandomNumbersIndex;
            int uHp = u.Health, uMax = u.MaxHealth, uRng = u.RangedAttack, uArm = u.Armor, fHp = foe.Health, fMax = foe.MaxHealth, h0 = ctx.Players[0].Hand.Count, h1 = ctx.Players[1].Hand.Count, e0 = ctx.Players[0].Energy, b0 = CountBoard(ctx, 0), b1 = CountBoard(ctx, 1);
            Kit k0 = Now(); int fired;
            bool ok = RuleCore.BuffOthers3TryExecuteForTest(ctx, 0, Tactic(tc.id, tc.name), tc, u, out fired); Kit k1 = Now();
            bool same = u.Health == uHp && u.MaxHealth == uMax && u.RangedAttack == uRng && u.Armor == uArm && u.Attack == 3 && TempCount(u) == 0 && foe.Health == fHp && foe.MaxHealth == fMax && ctx.Players[0].Hand.Count == h0 && ctx.Players[1].Hand.Count == h1 && ctx.Players[0].Energy == e0 && CountBoard(ctx, 0) == b0 && CountBoard(ctx, 1) == b1 && !AnyUnitCardId(ctx, "SAU5") && !AnyUnitCardId(ctx, "SAU9") && ctx.RandomNumbersIndex == ri0;
            R.Ok(s != null && ok && fired == 1 && same && ExecDeltaN(k0, k1, 1, 1, 1, 0, 1, 0) && CountLog(ctx, ev0, "⛔不施加") >= 1 && CountLog(ctx, ev0, "damage{1..3 type=5 vo=90} heal{2..4 vo=90} summon{SAU5+SAU9} handBuff{非中性} manaBuff{非中性}") >= 1,
                "POS.synth.D3.dormantDamageHealSummonHandBuffManaBuff.allShapesLoggedOnly.bt1melee+1Only.noDamageNoHealNoSummonNoCards.zeroRng", "s=" + (s != null) + " why=" + why + " fired=" + fired + " " + CoreStats(u) + " foe[" + CoreStats(foe) + "] hand=" + ctx.Players[0].Hand.Count + "/" + ctx.Players[1].Hand.Count + " mana=" + ctx.Players[0].Energy + " board=" + CountBoard(ctx, 0) + "/" + CountBoard(ctx, 1) + " rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " " + KD(k0, k1));
        }
        // ⑥ D3 bt3 休眠属性增量（含负值/动态选项）任意形状只入日志⛔不施加：trait350 blast val2 EOT + armourChange=-5 + healthChange=3 + healthValueOptions=17 + meleeAttackValueOptions=201；执行仅 blast=2+限时 TempBuff；护甲不降、生命/上限不升、攻击/远程不变。
        {
            ResetMine(); var ctx = Ctx(pool, SeedBase + 56); var u = Place(ctx, 0, 0, Troop("B566_SYN_DORM3", 2, 5, 1));
            var b = Bt3(350, 2); b.untilEndOfTurn = 1; b.armourChange = -5; b.healthChange = 3; b.healthValueOptions = 17; b.meleeAttackValueOptions = 201; b.meleeAttackChange = 4; b.rangeAttackValueOptions = 80;
            var tc = TcWith("B566_SYN_DORM3", b); string why; var s = Snap(tc, out why); int ri0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int fired;
            bool ok = RuleCore.BuffOthers3TryExecuteForTest(ctx, 0, Tactic(tc.id, tc.name), tc, u, out fired); Kit k1 = Now();
            bool on = s != null && s.TraitKey[0] == "blast" && s.TraitValue[0] == 2 && s.DormantArmour[0] == -5 && s.DormantHealth[0] == 3 && ok && fired == 1 && u.KwValue("blast") == 2 && TempCount(u) == 1 && u.Attack == 2 && u.RangedAttack == 1 && u.Armor == 0 && u.Health == 5 && u.MaxHealth == 5 && ctx.RandomNumbersIndex == ri0 && ExecDeltaN(k0, k1, 1, 1, 1, 0, 0, 1);
            R.Ok(on, "POS.synth.D3.bt3.dormantAttrNegativeAndDynamicVo.loggedOnly.blast2Temp.appliedNoArmourDropNoHealthGain.fired1", "s=" + (s != null ? ("dormArm=" + s.DormantArmour[0] + " dormH=" + s.DormantHealth[0]) : "null:" + why) + " fired=" + fired + " " + CoreStats(u) + " blast=" + u.KwValue("blast") + " " + TempDump(u) + " " + KD(k0, k1));
        }
        // ⑦ bt1 fm 真实倍率（s508 原版口径 effective=fm>0?fm:1；永久 fold / 任意目标同倍率 / fm<=0 ×1）：melee+1 @fm=2 ⇒ +2；melee+1 @fm=-1 ⇒ +1；health+1 @fm=3 ⇒ 当前与上限 +3。
        {
            int[] fms = { 2, -1 };
            for (int fi = 0; fi < fms.Length; fi++)
            {
                int fm = fms[fi]; ResetMine(); var ctx = Ctx(pool, SeedBase + 60 + fi); var a = Place(ctx, 0, 0, Troop("B566_SYN_FMS" + fi, 2, 5, 1)); var b2 = Place(ctx, 0, 1, Troop("B566_SYN_FMSB" + fi, 4, 6, 3));
                var lg = Row(30, 30, Bt1(1, 0, 0, 0)); lg.furtherMultiplier = fm; var tc = Tc("B566_SYN_FMS" + fi, lg);
                string why; var s = Snap(tc, out why); Kit k0 = Now(); int fired;
                bool ok = RuleCore.BuffOthers3TryExecuteForTest(ctx, 0, Tactic(tc.id, tc.name), tc, a, out fired); Kit k1 = Now();
                int expAtk = fm > 0 ? 2 + fm : 3;
                R.Ok(s != null && s.FurtherMultiplier[0] == fm && s.Melee[0] == 1 && ok && fired == 1 && a.Attack == expAtk && a.RangedAttack == 1 && a.Armor == 0 && a.Health == 5 && TempCount(a) == 0 && b2.Attack == 4 && TempCount(b2) == 0 && ExecDeltaN(k0, k1, 1, 1, 1, 0, 1, 0),
                    "POS.synth.D3.bt1.permanent.melee+1.fm" + fm + ".effective" + (fm > 0 ? fm : 1) + ".attack2to" + expAtk + ".rolledScbFold" + (fm > 0 ? fm : 1), "fm=" + (s != null ? s.FurtherMultiplier[0] : -999) + " why=" + why + " fired=" + fired + " a[" + CoreStats(a) + "] b[" + CoreStats(b2) + "] " + KD(k0, k1));
            }
        }
        // ⑧ bt1 fm=3 health+1：永久 fold=3 ⇒ 当前生命与上限各 +3（5/5→8/8），攻击不变；对照未选中的友军不变。
        {
            ResetMine(); var ctx = Ctx(pool, SeedBase + 63); var a = Place(ctx, 0, 0, Troop("B566_SYN_FMH", 2, 5, 1)); var mate = Place(ctx, 0, 1, Troop("B566_SYN_FMHB", 4, 6, 3));
            var lg = Row(30, 30, Bt1(0, 0, 0, 1)); lg.furtherMultiplier = 3; var tc = Tc("B566_SYN_FMH", lg); string why; var s = Snap(tc, out why); Kit k0 = Now(); int fired;
            bool ok = RuleCore.BuffOthers3TryExecuteForTest(ctx, 0, Tactic(tc.id, tc.name), tc, a, out fired); Kit k1 = Now();
            R.Ok(s != null && s.FurtherMultiplier[0] == 3 && s.Health[0] == 1 && ok && fired == 1 && a.Attack == 2 && a.Health == 8 && a.MaxHealth == 8 && mate.Health == 6 && mate.MaxHealth == 6 && ExecDeltaN(k0, k1, 1, 1, 1, 0, 1, 0),
                "POS.synth.D3.bt1.permanent.health+1.fm3.effective3.currentAndMax5to8.scbFold3.withMateUnchanged", "fm=" + (s != null ? s.FurtherMultiplier[0] : -999) + " why=" + why + " fired=" + fired + " a[" + CoreStats(a) + "] mate[" + CoreStats(mate) + "] " + KD(k0, k1));
        }
        // ⑨ bt1 fm=2 限时 EOT melee+1：Tsb 无 fold 形参 ⇒ 传同倍率缩放后的行副本（payload 原件 Melee 仍 1 不被改写）；TempBuff attack=2；回合末撤；rng0。
        {
            ResetMine(); var ctx = Ctx(pool, SeedBase + 64); var a = Place(ctx, 0, 0, Troop("B566_SYN_FMT", 2, 5, 1));
            var b = Bt1(1, 0, 0, 0); b.untilEndOfTurn = 1; var lg = Row(30, 30, b); lg.furtherMultiplier = 2; var tc = Tc("B566_SYN_FMT", lg); string why; var s = Snap(tc, out why); int ri0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int fired;
            bool ok = RuleCore.BuffOthers3TryExecuteForTest(ctx, 0, Tactic(tc.id, tc.name), tc, a, out fired); Kit k1 = Now();
            bool on = s != null && s.FurtherMultiplier[0] == 2 && s.Melee[0] == 1 && ok && fired == 1 && a.Attack == 4 && a.Health == 5 && TempCount(a) == 1 && HasTempN(a, "attack", 2, 0, false, "atombob3:") && ctx.RandomNumbersIndex == ri0 && ExecDeltaN(k0, k1, 1, 1, 1, 0, 1, 0) && CountLog(ctx, 0, "fm=2 effective×2") >= 2;
            R.Ok(on, "POS.synth.D3.bt1.EOT.melee+1.fm2.effective2.scaledTimedRowCopy.attack2to4.oneTempAttack2.payloadRawMeleeStill1", "fm=" + (s != null ? s.FurtherMultiplier[0] : -999) + " rawMelee=" + (s != null ? s.Melee[0] : -999) + " why=" + why + " fired=" + fired + " a[" + CoreStats(a) + " " + TempDump(a) + "] rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " " + KD(k0, k1));
            Kit kStay = Now(); if (ok) EndAndPump(ctx);
            R.Ok(ok && ctx.Active == 1 && a.Attack == 2 && TempCount(a) == 0 && ExecDeltaN(kStay, Now(), 0, 0, 0, 0, 0, 0), "POS.synth.D3.bt1.EOT.fm2.expiresAtOwnEndTurn.attackBack2.temps0.countersFrozen", "active=" + ctx.Active + " " + CoreStats(a) + " " + TempDump(a) + " " + KD(kStay, Now()));
        }
        ResetMine();
    }

    // ==================================================================================================
    //  NEG：合成 truth 逐格负例（整卡 NotMine/Rejected；纯解码零计数零 Drift；半合法整卡执行零状态零 RNG）
    // ==================================================================================================
    static void SectionNeg(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine(); Kit k0 = Now();
        // 卡级/帧级（D3 放宽 maxTargets 只到 [0,16]；17/-1 仍拒）
        { var tc = TcWith("B566_N_TRIG", Bt1(2, 0, 0, 0)); tc.abilities[0].trigger = 10; Reject(R, "NEG.frame.trigger10", tc, "trigger/triggerValue"); }
        { var tc = TcWith("B566_N_CTX", Bt1(2, 0, 0, 0)); tc.abilities[0].abilityContext = 50; Reject(R, "NEG.frame.abilityContext50", tc, "trigger/triggerValue"); }
        { var tc = TcWith("B566_N_KW", Bt1(2, 0, 0, 0)); tc.keyword = 15; Reject(R, "NEG.card.keyword15", tc, "keyword=15"); }
        { var tc = TcWith("B566_N_MT17", Bt1(2, 0, 0, 0)); tc.maxTargets = 17; Reject(R, "NEG.card.maxTargets17.aboveCap16", tc, "maxTargets=17"); }
        { var tc = TcWith("B566_N_MTNEG", Bt1(2, 0, 0, 0)); tc.maxTargets = -1; Reject(R, "NEG.card.maxTargetsNeg1", tc, "maxTargets=-1"); }
        { var tc = TcWith("B566_N_ACTIVE", Bt1(2, 0, 0, 0)); tc.hasActiveAbility = 1; Reject(R, "NEG.card.hasActiveAbility", tc, "hasActiveAbility"); }
        { var tc = TcWith("B566_N_TARG", Bt1(2, 0, 0, 0)); tc.targeted = 2; Reject(R, "NEG.card.targeted2", tc, "targeted=2"); }
        { var tc = TcWith("B566_N_TYPE", Bt1(2, 0, 0, 0)); tc.cardType = 0; Reject(R, "NEG.card.cardType0.unit", tc, "cardType=0"); }
        { var tc = TcWith("B566_N_OATH", Bt1(2, 0, 0, 0)); tc.cardTraits = new[] { new CardAbilitiesTruth.CardTraitDto { name = "oath", _trait = 6, _traitValue = 0 } }; Reject(R, "NEG.traits.oathNonInert", tc, "cardTraits[0]=oath"); }
        { var tc = TcWith("B566_N_MIXT", Bt1(2, 0, 0, 0)); tc.cardTraits = new[] { Eph(), new CardAbilitiesTruth.CardTraitDto { name = "stun", _trait = 9, _traitValue = 0 } }; Reject(R, "NEG.traits.ephemeralPlusOther", tc, "cardTraits[1]"); }
        { var tc = TcWith("B566_N_EPHVAL", Bt1(2, 0, 0, 0)); tc.cardTraits = new[] { new CardAbilitiesTruth.CardTraitDto { name = "ephemeral", _trait = 5, _traitValue = 1 } }; Reject(R, "NEG.traits.ephemeralWithNonzeroValue", tc, "cardTraits[0]"); }
        { var tc = TcWith("B566_N_TWOAB", Bt1(2, 0, 0, 0)); tc.abilities = new[] { tc.abilities[0], new CardAbilitiesTruth.AbilityDto { trigger = 600, logic = new[] { Row(30, 30, Bt1(1, 0, 0, 0)) } } }; Reject(R, "NEG.abilities.twoIncludingPaid600.wholeCardNotMine", tc, "abilities 不是恰 1 条"); }
        { var tc = TcWith("B566_N_ABTC", Bt1(2, 0, 0, 0)); tc.abilities[0].targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 30 }; Reject(R, "NEG.ability.targetCriteriaTa30.gateI.unsupported(BL39shape)", tc, "targetCriteria 闸 I"); }
        { var tc = TcWith("B566_N_BOARD", Bt1(2, 0, 0, 0)); tc.abilities[0].boardCriteria = new CardAbilitiesTruth.CriteriaDto { playerTurn = 10 }; Reject(R, "NEG.ability.boardCriteriaNonNeutral", tc, "acting/target/board/multiCount"); }
        { var tc = Tc("B566_N_NOCA30", Row(10, 30, null)); Reject(R, "NEG.family.noCa30BuffOthersRow", tc, "无 ca30 buffOthers"); }
        // 活性修饰（D2 已放开 pa；chance/checkIfCasterInPlay/multiplier 仍严格拒）
        { var tc = Tc("B566_N_PA30", Row(30, 30, Bt1(1, 0, 0, 0))); tc.abilities[0].logic[0].playersAffected = 30; Reject(R, "NEG.mod.playersAffected30.unmappedEnum.rejected(D2only0120)", tc, "playersAffected=30"); }
        { var tc = Tc("B566_N_CHANCE", Row(30, 30, Bt1(1, 0, 0, 0))); tc.abilities[0].logic[0].chanceOfHappening = 50; Reject(R, "NEG.mod.chance50.rejected", tc, "chanceOfHappening"); }
        { var tc = Tc("B566_N_CIC", Row(30, 30, Bt1(1, 0, 0, 0))); tc.abilities[0].logic[0].checkIfCasterInPlay = 1; Reject(R, "NEG.mod.checkIfCasterInPlay.rejected", tc, "checkIfCasterInPlay"); }
        { var tc = Tc("B566_N_MULT", Row(30, 30, Bt1(1, 0, 0, 0))); tc.abilities[0].logic[0].multiplier = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeMinions = 1 }; Reject(R, "NEG.mod.multiplierDynamic.rejected", tc, "multiplier 非严格中性"); }
        { var tc = Tc("B566_N_MULTF", Row(30, 30, Bt1(1, 0, 0, 0))); tc.abilities[0].logic[0].multiplier = new CardAbilitiesTruth.CriteriaDto { friendlyUnits = 1, includeHero = 1 }; Reject(R, "NEG.mod.multiplierFlagsOnlyNonNeutral.rejected(AlphaWarriorShape)", tc, "multiplier 非严格中性"); }
        // bt1 解码（D3 fm 已按 s508 真倍率放行任意 int；负增量/零/动态 vo/旗标仍拒）
        { var tc = TcWith("B566_N_NEG", Bt1(-1, 0, 0, 0)); Reject(R, "NEG.bt1.negativeMelee.rejected", tc, "负增量"); }
        { var tc = TcWith("B566_N_NEGR", Bt1(0, -3, 0, 0)); Reject(R, "NEG.bt1.negativeRanged3.rejected", tc, "负增量"); }
        { var tc = TcWith("B566_N_ZERO", Bt1(0, 0, 0, 0)); Reject(R, "NEG.bt1.allZero.rejected", tc, "全零增量"); }
        { var b = Bt1(1, 0, 0, 0); b.meleeAttackValueOptions = 201; Reject(R, "NEG.bt1.dynamicVo201.rejected", TcWith("B566_N_VO", b), "动态取值选项"); }
        { var b = Bt1(1, 0, 0, 0); b.armourValueOptions = 80; Reject(R, "NEG.bt1.dynamicVo80onOtherAttr.rejected", TcWith("B566_N_VO80", b), "动态取值选项"); }
        { var b = Bt1(1, 0, 0, 0); b.trait = 460; Reject(R, "NEG.bt1.activeTraitCarried.rejected", TcWith("B566_N_BTTRAIT", b), "夹带 trait"); }
        { var b = Bt1(1, 0, 0, 0); b.permanentBuff = 1; Reject(R, "NEG.bt1.permanentBuffFlag.rejected", TcWith("B566_N_PERM", b), "夹带旗标"); }
        { var b = Bt1(1, 0, 0, 0); b.doNotStack = 2; Reject(R, "NEG.bt1.doNotStack2.gateI.rejected", TcWith("B566_N_DNS2", b), "doNotStack"); }
        { var b = Bt1(1, 0, 0, 0); b.untilEndOfTurn = 1; b.untilPlayerTurnStart = 1; Reject(R, "NEG.bt1.bothExpiryFlags.rejected", TcWith("B566_N_EXP2", b), "同时置位"); }
        // 会话516 范围更新：untilEnemyTurnStart=1 已成为本帧第四档合法到期（UETS，真卡 Worst Temper 正例见 B568）；负例改测同旗标域外值 2（仍拒：bt1 untilEnemyTurnStart=2∉{0,1}）。
        { var b = Bt1(1, 0, 0, 0); b.untilEnemyTurnStart = 2; Reject(R, "NEG.bt1.untilEnemyTurnStart2.outOfDomain.rejected(uets0or1Only)", TcWith("B566_N_EXPE", b), "untilEnemyTurnStart=2"); }
        { var b = Bt1(1, 0, 0, 0); b.effectName = "TL49"; Reject(R, "NEG.bt1.effectNameNotOpenedHere(strictAsBuiltin).rejected", TcWith("B566_N_EN", b), "夹带旗标/文本"); }
        { var b = Bt1(1, 0, 0, 0); b.untilEndOfTurn = 1; b.doNotStack = 1; b.effectText = "X"; Reject(R, "NEG.bt1.dns1.withEffectText.rejected", TcWith("B566_N_DNST", b), "夹带其它旗标/文本"); }
        { var b = Bt1(1, 0, 0, 0); b.costChange = 1; Reject(R, "NEG.bt1.costChangeCarried.rejected", TcWith("B566_N_COST", b), "夹带 cost/random"); }
        // bt3 解码（fm 仍只收 {0,1}；休眠属性任意值已只入日志，其它旗标/文本/附魔/时限仍拒；未映射 trait 仍拒）
        { var b = Bt3(985, 0); var lg = Row(30, 30, b); lg.furtherMultiplier = 2; Reject(R, "NEG.bt3.fm2.rejected(bt3onlyIdentity{0,1})", Tc("B566_N_FM2T", lg), "furtherMultiplier=2"); }
        { var b = Bt3(985, 0); var lg = Row(30, 30, b); lg.furtherMultiplier = -1; Reject(R, "NEG.bt3.fmNeg1.rejected(bt3onlyIdentity{0,1})", Tc("B566_N_FMNEGT", lg), "furtherMultiplier=-1"); }
        { var tc = Tc("B566_N_TFM3", Row(30, 30, Bt3(985, 0))); tc.abilities[0].logic[0].furtherMultiplier = 3; Reject(R, "NEG.bt3.fm3.rejected", tc, "furtherMultiplier=3"); }
        { var b = Bt3(70, 1); Reject(R, "NEG.bt3.presenceTrait.stealth.tv1Nonzero.rejected", TcWith("B566_N_TV1", b), "traitValue=1"); }
        { var b = Bt3(999, 1); Reject(R, "NEG.bt3.unknownTrait999.rejected", TcWith("B566_N_T999", b), "未映射"); }
        // 会话516 范围更新：1280=sentry 已映射并随 Master of Battle 整卡认领（B568）；负例改测仍未映射的 1030 regeneration（bt3 trait=1030 未映射）。
        { var b = Bt3(1030, 1); Reject(R, "NEG.bt3.unmappedTrait1030.rejected", TcWith("B566_N_T1030", b), "未映射"); }
        { var b = Bt3(0, 0); Reject(R, "NEG.bt3.trait0.rejected", TcWith("B566_N_T0", b), "≤0"); }
        { var b = Bt3(70, 0); b.costChange = 1; Reject(R, "NEG.bt3.costChangeCarried.rejected", TcWith("B566_N_TCOST", b), "夹带 cost/random"); }
        { var b = Bt3(70, 0); b.randomValueChange = 5; Reject(R, "NEG.bt3.randomValueChange.rejected", TcWith("B566_N_TRND", b), "夹带 cost/random"); }
        // 会话516 范围更新：bt3 doNotStack∈{0,1} 已按原版休眠旗标放行（真卡 Master of Battle/Supreme Strategist 见 B568）；负例改测域外值 2（bt3 doNotStack=2∉{0,1} 仍拒）。
        { var b = Bt3(220, 0); b.untilEndOfTurn = 1; b.meleeAttackChange = 2; b.doNotStack = 2; Reject(R, "NEG.bt3.doNotStack2.outOfDomain(gateIboolOnly).rejected", TcWith("B566_N_TDNS", b), "bt3 doNotStack=2"); }
        { var b = Bt3(350, 2); b.untilEndOfTurn = 1; b.untilNextAttack = 1; Reject(R, "NEG.bt3.untilNextAttack.rejected", TcWith("B566_N_TNEXT", b), "untilNextAttack"); }
        { var b = Bt3(80, 0); b.effectText = "EffectX"; Reject(R, "NEG.bt3.effectTextNonEmpty.rejected", TcWith("B566_N_TTXT", b), "夹带旗标/文本"); }
        { var b = Bt3(80, 0); b.enchantment = new CardAbilitiesTruth.PPtrDto { m_PathID = 123456789 }; Reject(R, "NEG.bt3.enchantmentRefCarried.rejected", TcWith("B566_N_TENCH", b), "夹带旗标/文本"); }
        { var b = Bt3(80, 0); b.permanentBuff = 1; Reject(R, "NEG.bt3.permanentBuffFlag.rejected", TcWith("B566_N_TPERM", b), "夹带旗标/文本"); }
        { var b = Bt3(80, 0); b.extrinsic = 1; Reject(R, "NEG.bt3.extrinsicFlag.rejected", TcWith("B566_N_TEXT", b), "夹带旗标/文本"); }
        // 非本族 buffType（附魔/改费/选择窗/markOfChaos 等别的原子族，本帧不抢）
        { var b = new CardAbilitiesTruth.BuffDto { buffType = 8, markOfChaosType = 30 }; Reject(R, "NEG.buffType8.markOfChaos.noAtom.rejected", TcWith("B566_N_BT8", b), null); }
        { var b = new CardAbilitiesTruth.BuffDto { buffType = 2, costChange = -1 }; Reject(R, "NEG.buffType2.changeCost.noAtomInThisFrame.rejected", TcWith("B566_N_BT2", b), null); }
        { var b = new CardAbilitiesTruth.BuffDto { buffType = 16 }; Reject(R, "NEG.buffType16.choiceEnchant.noAtom.rejected", TcWith("B566_N_BT16", b), null); }
        { var b = new CardAbilitiesTruth.BuffDto { buffType = 12 }; Reject(R, "NEG.buffType12.enchant.noAtom.rejected", TcWith("B566_N_BT12", b), null); }
        // 目标形状：本帧私有直接档只有 ta30/ta120；其余未注册 ta 仍 NotMine（⛔ 不猜）
        { var tc = Tc("B566_N_TA150", Row(30, 150, Bt1(1, 0, 0, 0))); tc.abilities[0].logic[0].targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 150, friendlyUnits = 1, includeMinions = 1 }; Reject(R, "NEG.target.ta150.notRegisteredByPrivateAdapters", tc, null); }
        { var tc = Tc("B566_N_TA50", Row(30, 50, Bt1(1, 0, 0, 0))); tc.abilities[0].logic[0].targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 50, friendlyUnits = 1, includeMinions = 1 }; Reject(R, "NEG.target.ta50.handZone.notRegistered", tc, null); }
        { var tc = Tc("B566_N_TA10F", Row(30, 10, Bt1(1, 0, 0, 0))); tc.abilities[0].logic[0].targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeMinions = 1, keywordFilter = 10 }; Reject(R, "NEG.target.ta10WithKeywordFilter.notCleanAdapter", tc, null); }
        // 会话516 范围更新：两张引用表不再于形状层拒；纯解码接受、由运行期投影 AtomCodex145RuntimeCriteriaListsWhy 逐项实算（truth 非空/运行期未知或不符 ⇒ 本帧 Drift+1 整卡零执行；真卡正例 Wreckin Ball/More Dakka/Worst Temper 见 B568）。
        { var tc = Tc("B566_N_WL", Row(30, 30, Bt1(1, 0, 0, 0))); tc.abilities[0].logic[0].targetCriteria.filterSpecificCards = new[] { "GOF2", "GOF6" }; string whyWl; var sWl = Snap(tc, out whyWl); R.Ok(sWl != null && sWl.RowCount == 1 && sWl.Kind[0] == "BuffOthers3.AddStats" && whyWl == null && MDrift == 0, "DATA.decode.target.filterSpecificCardsNonEmpty.nowAcceptedAtDecode.runtimeProjectionAudited.zeroDrift", "snap=" + (sWl != null) + " why=" + whyWl); }
        { var tc = Tc("B566_N_EXENCH", Row(30, 120, Bt1(1, 0, 0, 0))); tc.abilities[0].logic[0].targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 120, friendlyUnits = 1, includeSpells = 1, excludeEnchantments = new[] { 77 } }; string whyEx; var sEx = Snap(tc, out whyEx); R.Ok(sEx != null && sEx.RowCount == 1 && sEx.Kind[0] == "BuffOthers3.AddStats" && whyEx == null && MDrift == 0, "DATA.decode.target.excludeEnchantmentsNonEmpty.nowAcceptedAtDecode.runtimeProjectionAudited.zeroDrift", "snap=" + (sEx != null) + " why=" + whyEx); }
        R.Ok(PureZero(k0, Now()), "NEG.allPureDecode.rejects.zeroOwnCounters.zeroDrift.otherOwnersUntouched", KD(k0, Now()));

        // 半合法整卡：一行为合法 bt1、另一行非法 ⇒ 整卡拒认，⛔ 不半执行（row0 不施加）；真 ctx 零状态零 RNG 零计数。
        {
            ResetMine(); var ctx = Ctx(pool, SeedBase + 70); var u = Place(ctx, 0, 0, Troop("B566_N_HALF", 2, 5, 1));
            var badRow = Row(30, 30, Bt3(985, 0)); badRow.furtherMultiplier = 2; var tc = Tc("B566_N_HALF", Row(30, 30, Bt1(2, 0, 0, 0)), badRow);
            string why; var s = Snap(tc, out why); Kit a0 = Now(); int fired; int ri0 = ctx.RandomNumbersIndex;
            bool ex = RuleCore.BuffOthers3TryExecuteForTest(ctx, 0, Tactic(tc.id, tc.name), tc, u, out fired);
            R.Ok(s == null && why != null && !ex && fired == 0 && u.Attack == 2 && u.Armor == 0 && u.KwValue("camouflage") == 0 && u.Health == 5 && TempCount(u) == 0 && ctx.RandomNumbersIndex == ri0 && PureZero(a0, Now()),
                "NEG.halfValid.row0bt1ok.row1bt3fm2.wholeCardRejected.row0NotApplied.zeroCounters.zeroState.zeroRng", "s=" + (s != null) + " why=" + why + " ex=" + ex + " fired=" + fired + " " + CoreStats(u) + " camo=" + u.KwValue("camouflage") + " rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " " + KD(a0, Now()));
        }
        // 半合法整卡 2：row0 = D1 ta30 带旗标合法 bt1；row1 = ta150 未注册 ⇒ 整卡拒；证明私有适配器只在整卡所有行闭合时生效。
        {
            ResetMine(); var ctx = Ctx(null, SeedBase + 71); var u = Place(ctx, 0, 0, Troop("B566_N_HALF2", 2, 5, 1));
            var r0 = Row(30, 30, Bt1(2, 0, 0, 0)); r0.targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 30, friendlyUnits = 1, includeMinions = 1, keywordFilter = 10, maxTargets = 1 };
            var r1 = Row(30, 150, Bt1(1, 0, 0, 0)); r1.targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 150, friendlyUnits = 1, includeMinions = 1 };
            var tc = Tc("B566_N_HALF2", r0, r1); string why; var s = Snap(tc, out why); Kit a0 = Now(); int fired; int ri0 = ctx.RandomNumbersIndex;
            bool ex = RuleCore.BuffOthers3TryExecuteForTest(ctx, 0, Tactic(tc.id, tc.name), tc, u, out fired);
            R.Ok(s == null && why != null && !ex && fired == 0 && u.Attack == 2 && u.RangedAttack == 1 && u.Armor == 0 && u.Health == 5 && TempCount(u) == 0 && ctx.RandomNumbersIndex == ri0 && PureZero(a0, Now()),
                "NEG.halfValid.row0flaggedTa30ok.row1ta150unsupported.wholeCardRejected.row0NotApplied.zeroCounters.zeroState.zeroRng", "s=" + (s != null) + " why=" + (why != null && why.Length > 180 ? why.Substring(0, 180) : why) + " ex=" + ex + " fired=" + fired + " " + CoreStats(u) + " rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " " + KD(a0, Now()));
        }
        // 执行前守卫：chosen 带 Synapse（突触）⇒ 解码可过但整卡让回旧复读路，零计数零状态零 RNG。
        {
            ResetMine(); var ctx = Ctx(null, SeedBase + 72); var u = Place(ctx, 0, 0, Troop("B566_N_SYN", 2, 5, 1)); u.AddKeyword(KeywordTable.Synapse, 1);
            var tc = TcWith("B566_N_SYN", Bt1(2, 0, 0, 0)); tc.abilities[0].logic[0].playersAffected = 10; string why; var s = Snap(tc, out why); Kit a0 = Now(); int fired; int ri0 = ctx.RandomNumbersIndex;
            bool ex = RuleCore.BuffOthers3TryExecuteForTest(ctx, 0, Tactic(tc.id, tc.name), tc, u, out fired);
            R.Ok(s != null && !ex && fired == 0 && u.Attack == 2 && u.Health == 5 && TempCount(u) == 0 && ctx.RandomNumbersIndex == ri0 && PureZero(a0, Now()), "NEG.guard.chosenSynapse.yieldsWholeCard.zeroCounters.zeroState", "s=" + (s != null) + " ex=" + ex + " fired=" + fired + " " + CoreStats(u) + " " + KD(a0, Now()));
        }
        // 会话516 范围更新：Codicil 270 三卡（Primarch of the XIII / Master of Battle / Supreme Strategist）现由 buffothers3b SpellType 白名单 {0,270} 正当整卡认领并真执行（正例见 B568），不再是本帧负例；
        // 原位换仍被运行期 SpellType 白名单拒绝的真卡 ASH57（Webway Entrance，SpellType=210 Defence）：真实 CardDef 在入口被 SpellType 闸拒 ⇒ 零计数零状态零 RNG。
        {
            ResetMine(); string id = "ASH57"; var c = Get(pool, id); var tc = CardAbilitiesTruth.Find(id); var ctx = Ctx(pool, SeedBase + 73); var u = Place(ctx, 0, 0, Troop("B566_N_PRIM", 2, 5, 1)); var foe = Place(ctx, 1, 0, Troop("B566_N_PRIMF", 4, 7, 3));
            int ri0 = ctx.RandomNumbersIndex; Kit a0 = Now(); int fired = 0;
            bool ex = c != null && tc != null ? RuleCore.BuffOthers3TryExecuteForTest(ctx, 0, c, tc, u, out fired) : true;
            R.Ok(c != null && tc != null && c.SpellType == 210 && !ex && fired == 0 && u.Attack == 2 && u.RangedAttack == 1 && u.Armor == 0 && u.Health == 5 && TempCount(u) == 0 && foe.Health == 7 && ctx.RandomNumbersIndex == ri0 && PureZero(a0, Now()),
                "NEG.live.ASH57.runtimeSpellType210.notWhitelisted.rejectedAtEntry.zeroCounters.zeroState.zeroRng", "spellType=" + (c != null ? c.SpellType : -1) + " ex=" + ex + " fired=" + fired + " " + CoreStats(u) + " rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " " + KD(a0, Now()));
        }
        // 会话516 范围更新：Wreckin Ball 现由 buffothers3b 实算白名单投影放行并整卡认领、真执行（正例 B568）；原位换仍被本帧形状层拒绝的真卡 GSC75（Roaming Outriders，两 abilities 非单 ability trigger0 形）：ForTest 执行入口整卡拒 ⇒ 零状态零计数零 RNG。
        {
            ResetMine(); string id = "GSC75"; var c = Get(pool, id); var tc = CardAbilitiesTruth.Find(id); var ctx = Ctx(pool, SeedBase + 74); var u = Place(ctx, 0, 0, Troop("B566_N_WRECK", 2, 5, 1));
            int ri0 = ctx.RandomNumbersIndex; Kit a0 = Now(); int fired = 0;
            bool ex = c != null && tc != null ? RuleCore.BuffOthers3TryExecuteForTest(ctx, 0, c, tc, u, out fired) : true;
            R.Ok(c != null && tc != null && !ex && fired == 0 && u.Attack == 2 && u.RangedAttack == 1 && u.Health == 5 && TempCount(u) == 0 && ctx.RandomNumbersIndex == ri0 && PureZero(a0, Now()),
                "NEG.live.GSC75.multiAbilityShapeStillRejected.rejectedBeforeExec.zeroCounters.zeroState.zeroRng", "ex=" + ex + " fired=" + fired + " " + CoreStats(u) + " rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " " + KD(a0, Now()));
        }
        ResetMine();
    }

    // ==================================================================================================
    //  DRIFT：运行期投影不符 ⇒ 整卡拒认、本帧独立 Drift+1 去重、零执行计数；truth 变异恢复；真卡 targeted 变异恢复
    // ==================================================================================================
    static void SectionDrift(OwnerAssertReporter R, List<CardDef> pool)
    {
        // ① 运行期投影：把 live Hardwired Destruction 的 truth DTO 交给另一张真 CardDef（TL43，运行期投影不符）⇒ 本帧 Drift+1、重复同因去重、零执行计数、其它 owner 计数不变。
        {
            HardReset(); var tc = CardAbilitiesTruth.Find(IdHardwired); CardDef real = Get(pool, "TL43"); if (real == null) real = pool[0];
            Kit d0 = Now(); string pw1; string rw1 = RuleCore.BuffOthers3RuntimeProbeForTest(real, tc, out pw1); Kit d1 = Now();
            string pw2; string rw2 = RuleCore.BuffOthers3RuntimeProbeForTest(real, tc, out pw2); Kit d2 = Now();
            R.Ok(rw1 != null && pw1 == null && rw1.IndexOf("runtime ", StringComparison.Ordinal) >= 0 && d1.MDrift - d0.MDrift == 1 && NoExec(d0, d1), "DRIFT.runtime.mismatchedCardDef.rejects.ownDrift+1.zeroExecCounters.otherOwnersSame", "card=" + real.Id + " why=" + rw1 + " " + KD(d0, d1));
            R.Ok(rw2 != null && string.Equals(rw1, rw2, StringComparison.Ordinal) && d2.MDrift == d1.MDrift && NoExec(d1, d2), "DRIFT.runtime.sameCardSameCause.deduped.ownDriftStays1", "rw2=" + rw2 + " " + KD(d1, d2));
        }
        // ② 非成员真 truth（ASH36 Fire and Fade：ca140 recall + ca30 bt2 改费，本帧不接）交本帧：不解码、不记 Drift、不返回运行期原因（静默交旧路）。
        {
            HardReset(); CardDef real = Get(pool, "ASH36"); var realTc = CardAbilitiesTruth.Find("ASH36"); Kit d0 = Now(); string pw; string rw = RuleCore.BuffOthers3RuntimeProbeForTest(real, realTc, out pw); Kit d1 = Now();
            R.Ok(real != null && realTc != null && rw == null && !string.IsNullOrEmpty(pw) && pw.IndexOf("无 ca30 buffOthers", StringComparison.Ordinal) >= 0 && NoExec(d0, d1) && d1.MDrift == d0.MDrift, "DRIFT.runtime.nonMemberTruth.ASH36.NoDrift.silentFallback", "planWhy=" + (pw ?? "null") + " " + KD(d0, d1));
        }
        // ③ truth 变异（真 DTO 只读改写后立即还原）：Master of Arms card.maxTargets 1→17 拒 / GOF36 lg0 fm 1→2 拒 / Master of Arms bt1 melee +1→−1 拒 / GOF36 bt3 doNotStack 0→1 拒；每次恢复后可解码；全程纯解码零计数零 Drift。
        {
            HardReset(); int hits = 0; string why = null;
            var tcMoA = CardAbilitiesTruth.Find(IdMasterOfArms); var tcScr = CardAbilitiesTruth.Find(IdScragEm);
            int mt0 = tcMoA.maxTargets; try { tcMoA.maxTargets = 17; var s = Snap(tcMoA, out why); if (s == null && why != null && why.IndexOf("maxTargets=17", StringComparison.Ordinal) >= 0) hits++; } finally { tcMoA.maxTargets = mt0; }
            var back1 = Snap(tcMoA, out why); R.Ok(hits == 1 && back1 != null && back1.MaxTargets == 1 && back1.RowCount == 2, "DRIFT.truth.MasterOfArms.cardMaxTargets1to17.rejected.restoredAccepted", "hits=" + hits + " why=" + why + " back=" + (back1 != null));
            var lg0 = tcScr.abilities[0].logic[0]; int fm0 = lg0.furtherMultiplier; try { lg0.furtherMultiplier = 2; var s = Snap(tcScr, out why); if (s == null && why != null && why.IndexOf("furtherMultiplier=2", StringComparison.Ordinal) >= 0) hits++; } finally { lg0.furtherMultiplier = fm0; }
            var back2 = Snap(tcScr, out why); R.Ok(hits == 2 && back2 != null && back2.FurtherMultiplier[0] == 1 && back2.TraitNumber[0] == 460, "DRIFT.truth.GOF36.logic0.bt3fm1to2.rejected.restoredAccepted", "hits=" + hits + " why=" + why + " back=" + (back2 != null));
            var b1 = tcMoA.abilities[0].logic[1].buff; int melee0 = b1.meleeAttackChange; try { b1.meleeAttackChange = -1; var s = Snap(tcMoA, out why); if (s == null && why != null && why.IndexOf("负增量", StringComparison.Ordinal) >= 0) hits++; } finally { b1.meleeAttackChange = melee0; }
            var back3 = Snap(tcMoA, out why); R.Ok(hits == 3 && back3 != null && back3.Melee[1] == 1 && back3.BuffType[1] == BT1, "DRIFT.truth.MasterOfArms.logic1.bt1melee+1toNeg1.rejected.restoredAccepted", "hits=" + hits + " why=" + why + " back=" + (back3 != null));
            // 会话516 范围更新：bt3 doNotStack∈{0,1} 已是合法休眠旗标（0→1 现被接受，不再是可见 Drift）；第四个 truth 变异改测同旗标域外值 0→2（仍拒：bt3 doNotStack=2∉{0,1}），保持 4 个拒绝变异与恢复后可解码。
            var t0b = tcScr.abilities[0].logic[0].buff; int dns0 = t0b.doNotStack; try { t0b.doNotStack = 2; var s = Snap(tcScr, out why); if (s == null && why != null && why.IndexOf("bt3 doNotStack=2", StringComparison.Ordinal) >= 0) hits++; } finally { t0b.doNotStack = dns0; }
            var back4 = Snap(tcScr, out why); R.Ok(hits == 4 && back4 != null && back4.DoNotStack[0] == 0 && back4.FurtherMultiplier[0] == 1, "DRIFT.truth.GOF36.logic0.bt3doNotStack0to2.outOfDomain.rejected.restoredAccepted", "hits=" + hits + " why=" + why + " back=" + (back4 != null));
            R.Ok(hits == 4 && PureZero(new Kit(), Now()) && MDrift == 0, "DRIFT.truth.allMutationsPure.zeroOwnCountersZeroDrift", KD(new Kit(), Now()));
        }
        // ④ 同一张真卡真 CardDef：Master of Arms truth.targeted 临时 0→1（解码仍过）⇒ 运行期投影 ① 卡级比对不符 ⇒ 本帧 Drift+1、零执行计数、其它 owner 不变；还原后投影恢复 null、Drift 冻结。
        {
            HardReset(); var c = Get(pool, IdMasterOfArms); var tc = CardAbilitiesTruth.Find(IdMasterOfArms); string pw0; string ok0 = RuleCore.BuffOthers3RuntimeProbeForTest(c, tc, out pw0);
            R.Ok(ok0 == null && pw0 == null && c != null && c.Targeted == 0, "DRIFT.runtime.liveMasterOfArms.baselineProjectionOk.targeted0", "rw=" + (ok0 ?? "null") + " planWhy=" + (pw0 ?? "null") + " cardTargeted=" + (c != null ? c.Targeted : -9));
            int t0 = tc.targeted; int t1 = t0 == 0 ? 1 : 0; Kit k0 = Now(); string rw; string pw1 = null;
            try { tc.targeted = t1; rw = RuleCore.BuffOthers3RuntimeProbeForTest(c, tc, out pw1); } finally { tc.targeted = t0; }
            Kit k1 = Now(); string pw2; string okAfter = RuleCore.BuffOthers3RuntimeProbeForTest(c, tc, out pw2); Kit k2 = Now();
            R.Ok(rw != null && pw1 == null && rw.IndexOf("runtime Targeted=" + c.Targeted + "≠truth " + t1, StringComparison.Ordinal) >= 0 && k1.MDrift - k0.MDrift == 1 && NoExec(k0, k1),
                "DRIFT.runtime.liveMasterOfArms.truthTargetedMutated0to1.sameCard.rejects.ownDrift+1.zeroExecCounters", "rw=" + rw + " planWhy=" + (pw1 ?? "null") + " " + KD(k0, k1));
            R.Ok(okAfter == null && pw2 == null && k2.MDrift == k1.MDrift && NoExec(k1, k2), "DRIFT.runtime.liveMasterOfArms.restoredTargeted.decodesProjectsAgain.driftFrozen", "rw=" + (okAfter ?? "null") + " " + KD(k1, k2));
        }
        // ⑤ GOF36 真卡 targeted 变异同法：truth.targeted 1→0（解码仍过，criteria 忽略 targeted）⇒ 投影不符 Drift+1；还原恢复。证明 fm=1 bt3 新认领卡走同一投影审计。
        {
            HardReset(); var c = Get(pool, IdScragEm); var tc = CardAbilitiesTruth.Find(IdScragEm); int t0 = tc.targeted; int t1 = t0 == 0 ? 1 : 0; Kit k0 = Now(); string rw; string pw1 = null;
            try { tc.targeted = t1; rw = RuleCore.BuffOthers3RuntimeProbeForTest(c, tc, out pw1); } finally { tc.targeted = t0; }
            Kit k1 = Now(); string pw2; string okAfter = RuleCore.BuffOthers3RuntimeProbeForTest(c, tc, out pw2); Kit k2 = Now();
            R.Ok(rw != null && pw1 == null && rw.IndexOf("runtime Targeted=" + c.Targeted + "≠truth " + t1, StringComparison.Ordinal) >= 0 && k1.MDrift - k0.MDrift == 1 && NoExec(k0, k1), "DRIFT.runtime.liveGOF36.truthTargetedMutated.sameCard.rejects.ownDrift+1.zeroExecCounters", "t0=" + t0 + " t1=" + t1 + " rw=" + rw + " " + KD(k0, k1));
            R.Ok(okAfter == null && pw2 == null && k2.MDrift == k1.MDrift && NoExec(k1, k2), "DRIFT.runtime.liveGOF36.restored.decodesProjectsAgain.driftFrozen", "rw=" + (okAfter ?? "null") + " " + KD(k1, k2));
        }
        HardReset();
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
            R.Section("POS_SYNTH", delegate { SectionPosSynth(R, pool); });
            R.Section("NEG", delegate { SectionNeg(R, pool); });
            R.Section("DRIFT", delegate { SectionDrift(R, pool); });
        }
        catch (Exception e) { R.Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace); }
        finally { ResetMine(); }
        R.Finish();
    }
}

static class B566StringExt
{
    public static string[] SortOrdinal(this string[] a) { var b = (string[])a.Clone(); Array.Sort(b, StringComparer.Ordinal); return b; }
}
