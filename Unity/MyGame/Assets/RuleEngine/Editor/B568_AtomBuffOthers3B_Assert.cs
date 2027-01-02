// B568_AtomBuffOthers3B_Assert.cs — 会话516 · 线 buffothers3b：ca30 buffOthers 第三波清阻断（BuffOthers3 帧 trigger0_tactic_buffothers3_bulk，Order=6）
//
// 被测（产品改动全部在私有镜像；主仓零改动）：
//   A 投影：共享审计 AtomCodex145RuntimeCriteriaWhy 的两张引用表由「非空即拒」改成与 truth 逐项实算（filterSpecificCards 卡id序等；excludeEnchantments truth 是 m_PathID[]、运行期是卡id[]，空/空才放行，非空判不可核）；
//           BuffOthers3 卡级闸删除「表非空整卡拒」；本帧投影改用 AtomTrigger0TacticFrame.RuntimeProjectionCoreForBuffOthers3（额外放行 ab=-3 只读 AI/UI 元数据 role=nontarget/avail；旧入口仍走 core(false)）。
//   B 时限：BuffOthers3DecodeExpiry 在旧三档外收 untilEnemyTurnStart（仅本帧）；bt1 走 TsbApplyAddStats 新第三档 TtbUntilEnemyTurnStart=2（TempBuff.UntilOpponentNextTurn + Src 后缀 O），bt3 走 TbApplyTrait 新第三档（timingBits bit2=0x04）。到期全部复用既有 UnitState.TempBuff 回合末/回合开始扫描。
//   C bt3 休眠：doNotStack∈{0,1} 只入日志（原版 AddEffect case3 不读 +0x75）；furtherMultiplier≥2 仍拒（原版是重复施加次数、bt3 合并语义随 trait 类而异，无真卡、不猜）。
//   D trait 扩展：仅本帧映射 40 fast / 990 sniper / 1280 sentry（TbApplyTrait 新增可选 traitKeyOverride；共享 TbTraitKeyOfNumber 不动）。
//   E SpellType：本帧白名单 {0 Normal,270 Codicil}；220/240 真卡归旧结构化 owner 让路，其余仍拒。
// 仅 Editor/ownerprobe L1；非原版动态对拍、非批验收。不改 truth/台账/Resources/旧断言/旧 owner 表。
using System;
using System.Collections.Generic;
using System.Text;
using RuleEngine;

public static class B568_AtomBuffOthers3B_Assert
{
    const string Tag = "B568BO3B";
    const int SeedBase = 568000;
    const int BT1 = 1, BT3 = 3;
    const int Perm = 0, Eot = 1, Pts = 2, Uets = 3;   // 快照 Expiry 值：TbUntilEnemyTurnStart=3（Ttb 原语内第三档=2 仅存于 TimedRow）

    const string IdWreckin = "508002f5d7ee54f4686aefa2e6adce41";
    const string IdMoreDakka = "9f4e1b7ea9f00da458c6a859a4e958c8";
    const string IdWorstTemper = "8425b809e9e64e24f9035f709f5aaee4";
    const string IdMasterOfBattle = "b14d1db2b0730d649b3bec35af100363";
    const string IdPrimarch = "e874c2bd84895e64694daa44bd5fd5c2";
    const string IdSupreme = "ef596edae1828bd46bfc4348535a3acc";
    const string IdHardwired = "461354d98aa5e3142afa4eb4922e5456";
    const string IdScragEm = "GOF36";
    const string IdMasterOfArms = "55b8e3d2040f86d4190ffb1a91abb5ed";
    static readonly string[] NewIds = { IdMasterOfArms, IdMasterOfBattle, IdMoreDakka, IdPrimarch, IdSupreme, IdWorstTemper, IdWreckin };
    static readonly string[] NewKinds = {
        "BuffOthers3.AddTrait,BuffOthers3.AddStats",
        "BuffOthers3.AddTrait",
        "BuffOthers3.AddStats,BuffOthers3.AddTrait",
        "BuffOthers3.AddStats",
        "BuffOthers3.AddTrait,BuffOthers3.AddStats",
        "BuffOthers3.AddStats,BuffOthers3.AddTrait,BuffOthers3.AddStats",
        "BuffOthers3.AddStats,BuffOthers3.AddTrait" };

    // 会话515 末全池自然认领 58 卡（id|kinds）逐字基线：本波不得改动/抢占其中任何一张。
    static readonly string[] Old58 = {
        "ASH39|AddTrait,LineA.Stun",
        "ASH49|TacticDamageBulk.Damage",
        "ASH50|Heal,AddTrait",
        "ASH36|LineA.Recall,TacticCostChange.BuffEffectCost",
        "9c3562ffa183ede41b1626d9c9dc1e2f|LineA.SummonFixed",
        "e59ac9e46f4ea804784e954c3b820e77|LineA.SummonFixed,LineA.SummonFixed",
        "d3e99cb18b8cbba4081486f57f510f75|TacticDamageBulk.Damage",
        "AM39|TacticDamageBulk.Damage",
        "cc11838649ff68a40b7d5d2b9fccd2bc|BuffOthers2.AddStats,TacticUtility.ResetDuty",
        "AM47|TacticUtility.ResetDuty,LineA.DrawExpanded",
        "BL44|AddTrait,AddTrait",
        "453b0e8f88e094a17866a6979f389ef5|TacticDamageBulk.Damage",
        "BL52|TacticDamageBulk.Damage",
        "DA58|LineA.Destroy,LineA.BuffMana,LineA.BuffMana",
        "DA59|LineA.BuffMana,LineA.BuffMana",
        "DA41|Heal,LineA.BuffMana",
        "a84a5b49f0ca9144585058db6987c2a0|TacticDamageBulk.Damage",
        "7c45a641ec845994097d185af58715f6|LineA.Recall,TacticCostChange.BuffEffectCost",
        "9e0eecf8cb9a8df49bf18cc5d9051109|BuffOthers2.AddStats,BuffOthers2.AddStats",
        "24fcaf45556573549b922c06cad3aa2c|LineA.Destroy,LineA.Stun",
        "708c0306e73fd494eb0f718ddaeea48a|TacticDamageBulk.Damage",
        "EC37|LineA.FixedDamage,LineA.Draw",
        "GSC40|TacticDamageBulk.Damage",
        "f45dd53721b645b4ab45d334edb986af|TacticDamageBulk.Damage",
        "461354d98aa5e3142afa4eb4922e5456|BuffOthers3.AddStats,BuffOthers3.AddStats",
        "SAU56|LineA.Destroy,TacticDamageBulk.Damage",
        "27a4b748a7bf358499f038aa09895ead|LineA.Reanimate",
        "SAU41|LineA.Reanimate",
        "SAU49|LineA.Reanimate",
        "SAU43|AddTrait,LineA.RemoveTrait,LineA.RemoveTrait",
        "SAU46|LineA.SummonFixed,LineA.SummonFixed,LineA.VfxOnly",
        "GOF99|TacticDamageBulk.Damage,LineA.RemoveTrait",
        "e3d67d86f73f7564eb0bf886ec848af6|LineA.FixedDamage,BuffOthers2.AddStats",
        "GOF53|TacticUtility.HandBuffCost",
        "GOF32|TacticDamageBulk.Damage",
        "GOF35|BuffOthers2.AddTrait,BuffOthers2.AddStats",
        "GOF36|BuffOthers3.AddTrait,BuffOthers3.AddTrait",
        "GOF44|TacticDamageBulk.Damage",
        "SOR75|AddTrait,Heal",
        "SOR46|AddTrait,AddTrait",
        "SOR61|TacticUtility.HandBuffCost",
        "SOR60|AddStats,AddStats,LineA.BuffMana",
        "SOR52|TacticDamageBulk.Damage",
        "e3b5735d801fcbd49aa8d3975a5b0c31|LineA.FixedDamage,BuffOthers2.AddTrait",
        "f8260229254a09746af6d9ff7a9b0b54|BuffOthers2.AddStats,BuffOthers2.AddStats,LineA.CreateFixed",
        "9f75a6fe11922eb409ffbad4ecdeb405|BuffOthers2.AddStats,BuffOthers2.AddTrait",
        "TAU45|LineA.Stun,AddTrait",
        "TL45|AddTrait,AddStats",
        "TL43|Heal,AddStats",
        "468db99b4b10d0745bab346df37d3fb2|TacticDamageBulk.Damage",
        "TL46|TacticDamageBulk.Damage",
        "760bd3afde513774d96d6492f995fd37|LineA.FixedDamage,BuffOthers2.AddStats",
        "UM62|TacticCostChange.BuffEffectCost,LineA.DrawExpanded",
        "UM37|TacticDamageBulk.Damage",
        "UM42|AddTrait,AddStats",
        "UM54|AddStats,AddTrait",
        "55b8e3d2040f86d4190ffb1a91abb5ed|BuffOthers3.AddTrait,BuffOthers3.AddStats",
        "UM34|TacticDamageBulk.Damage",
    };

    // ── 计数访问器（只读 ForTest）────────────────────────────────────────────────────────────────────────────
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
    static bool PureZero(Kit b, Kit a) { return a.MRuns == b.MRuns && a.MSteps == b.MSteps && a.MHits == b.MHits && a.MDeclined == b.MDeclined && a.MDrift == b.MDrift && a.MStat == b.MStat && a.MTrait == b.MTrait && Buff2Same(b, a) && BuiltinSame(b, a) && LegacySame(b, a); }
    static bool ExecDeltaN(Kit b, Kit a, int runs, int steps, int hits, int declined, int stat, int trait)
    {
        return a.MRuns - b.MRuns == runs && a.MSteps - b.MSteps == steps && a.MHits - b.MHits == hits && a.MDeclined - b.MDeclined == declined && a.MDrift - b.MDrift == 0 && a.MStat - b.MStat == stat && a.MTrait - b.MTrait == trait
            && Buff2Same(b, a) && BuiltinSame(b, a) && LegacySame(b, a);
    }
    static bool NoExec(Kit b, Kit a) { return a.MRuns == b.MRuns && a.MSteps == b.MSteps && a.MHits == b.MHits && a.MDeclined == b.MDeclined && a.MStat == b.MStat && a.MTrait == b.MTrait && Buff2Same(b, a) && BuiltinSame(b, a) && LegacySame(b, a); }
    static void HardReset() { RuleCore.ResetStructuredAtomRowComposerForTest(); RuleCore.ResetStructuredBuffOthersBulkForTest(); RuleCore.ResetStructuredBuffOthers3ForTest(); }

    // ── 夹具 ────────────────────────────────────────────────────────────────────────────────────────────────
    static CardDef Get(List<CardDef> pool, string id) { if (pool == null) return null; for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].Id == id) return pool[i]; return null; }
    static CardDef Pad(int p, int i) { return new CardDef("B568_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0); }
    static CardDef Hero(string id) { return new CardDef(id, id, "hero", "", null, "Test", 0, 2, 30, 1, null, subtype: "Warlord"); }
    static CardDef Troop(string id, int attack, int health, int range) { var c = new CardDef(id, id, "unit", "", "common", "Test", 1, attack, health, range, null, subtype: "Infantry"); c.AttachKeywordId(5); return c; }
    static CardDef Vehicle(string id, int attack, int health, int range) { var c = new CardDef(id, id, "unit", "", "common", "Test", 1, attack, health, range, null, subtype: "Vehicle"); c.AttachKeywordId(10); return c; }
    static CardDef Tactic(string id, string name) { return new CardDef(id, name ?? id, "tactic", "", "common", "Test", 0, 0, 0, 0, spellType: 0); }
    static BattleContext Ctx(List<CardDef> pool, int seed)
    {
        var ctx = RuleCore.NewBattle(new List<CardDef> { Hero("B568_HERO0") }, new List<CardDef> { Hero("B568_HERO1") }, seed: seed, shuffle: false, cardPool: pool);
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
    static void BeginAndPump(BattleContext ctx) { RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx); }
    static string CoreStats(UnitState u) { return u == null ? "null" : ("atk=" + u.Attack + " rng=" + u.RangedAttack + " arm=" + u.Armor + " hp=" + u.Health + "/" + u.MaxHealth + " alive=" + (u.IsAlive ? 1 : 0)); }
    static int TempCount(UnitState u) { return u != null && u.TempBuffs != null ? u.TempBuffs.Count : -1; }
    static string TempDump(UnitState u)
    {
        var sb = new StringBuilder(); sb.Append("temp").Append(TempCount(u)).Append('[');
        if (u != null && u.TempBuffs != null) for (int i = 0; i < u.TempBuffs.Count; i++) { var b = u.TempBuffs[i]; if (b == null) continue; sb.Append(b.IsKeyword ? "K:" : "N:").Append(b.Name).Append('=').Append(b.Value).Append("@o").Append(b.Owner).Append(b.UntilMyNextTurn ? "/mynext" : "").Append(b.UntilOpponentNextTurn ? "/oppnext" : "").Append(b.Permanent ? "/perm" : "").Append(b.Src != null ? "/" + b.Src : "").Append(';'); }
        return sb.Append(']').ToString();
    }
    /// <summary>TempBuff 逐格：IsKeyword/Name/Value/Owner/TargetOwner/UntilMyNextTurn/UntilOpponentNextTurn/!Permanent + Src 含 needle。</summary>
    static bool HasTemp(UnitState u, bool keyword, string name, int value, int owner, bool untilMyNext, bool untilOpp, string srcNeedle)
    {
        if (u == null || u.TempBuffs == null) return false;
        for (int i = 0; i < u.TempBuffs.Count; i++)
        {
            var b = u.TempBuffs[i]; if (b == null || b.IsKeyword != keyword || b.Name != name || b.Value != value || b.Owner != owner || b.TargetOwner != owner || b.UntilMyNextTurn != untilMyNext || b.UntilOpponentNextTurn != untilOpp || b.Permanent) continue;
            if (srcNeedle != null && (b.Src == null || b.Src.IndexOf(srcNeedle, StringComparison.Ordinal) < 0)) continue;
            return true;
        }
        return false;
    }
    static int CountLog(BattleContext ctx, int from, string needle) { int n = 0; for (int i = Math.Max(0, from); i < ctx.Events.Count; i++) { string s = ctx.Events[i]; if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) n++; } return n; }

    // ── 合成 truth DTO（只进内存）────────────────────────────────────────────────────────────────────────────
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
        return R.Ok(s != null, label, s != null ? ("frame=" + s.FrameKey + " kind=" + string.Join(",", s.Kind)) : ("why=" + why));
    }

    // ==================================================================================================
    //  DATA：6 张新认领 live 解码/投影；全池 64 卡（旧58逐字 + 新6）；已知 Drift 仅 2；旧 owner 让路；SpellType 白名单；引用表逐项实算
    // ==================================================================================================
    static void SectionData(OwnerAssertReporter R, List<CardDef> pool)
    {
        HardReset(); CardAbilitiesTruth.WarmUp();
        R.Ok(pool != null && pool.Count >= 1142 && CardAbilitiesTruth.IsLoaded && CardAbilitiesTruth.Count >= 1351, "DATA.host.poolAndTruthLoaded", "pool=" + (pool == null ? -1 : pool.Count) + " truth=" + CardAbilitiesTruth.Count);

        // ① 6 张 live 新卡逐格解码
        int acc = 0;
        for (int i = 0; i < NewIds.Length; i++)
        {
            string id = NewIds[i]; var c = Get(pool, id); var tc = CardAbilitiesTruth.Find(id); string why = null;
            var s = Snap(tc, out why);
            bool ok = c != null && tc != null && s != null && s.FrameKey == "trigger0_tactic_buffothers3_bulk" && string.Join(",", s.Kind) == NewKinds[i] && s.CardId == id;
            if (ok)
            {
                if (id == IdWreckin) ok = ok && s.RowCount == 2 && s.Targeted == 1 && s.MaxTargets == 1 && s.EphemeralTraits == 1
                    && s.Ca[0] == 30 && s.Ca[1] == 30 && s.Ta[0] == 30 && s.Ta[1] == 30 && s.BuffType[0] == BT1 && s.BuffType[1] == BT3
                    && s.Expiry[0] == Perm && s.Expiry[1] == Perm && s.Melee[0] == 2 && s.Ranged[0] == 0 && s.Armour[0] == 0 && s.Health[0] == 0
                    && s.TraitNumber[1] == 930 && s.TraitKey[1] == "concussive" && s.TraitValue[1] == 0 && s.DormantMelee[1] == 2 && s.DormantArmour[1] == 0 && s.DormantHealth[1] == 0
                    && s.FurtherMultiplier[0] == 0 && s.FurtherMultiplier[1] == 0 && s.DoNotStack[0] == 0 && s.DoNotStack[1] == 0 && s.DormantDamage[0] == 3 && s.DormantDamage[1] == 3;
                else if (id == IdMoreDakka) ok = ok && s.RowCount == 2 && s.Targeted == 1 && s.MaxTargets == 1 && s.EphemeralTraits == 1
                    && s.Ca[0] == 30 && s.Ca[1] == 30 && s.Ta[0] == 30 && s.Ta[1] == 30 && s.BuffType[0] == BT1 && s.BuffType[1] == BT3
                    && s.Expiry[0] == Perm && s.Expiry[1] == Perm && s.Melee[0] == 0 && s.Ranged[0] == 2 && s.Armour[0] == 0 && s.Health[0] == 0
                    && s.TraitNumber[1] == 460 && s.TraitKey[1] == "flank" && s.TraitValue[1] == 0 && s.DormantMelee[1] == 2 && s.DormantArmour[1] == 0 && s.DormantHealth[1] == 0
                    && s.FurtherMultiplier[0] == 0 && s.FurtherMultiplier[1] == 0 && s.DormantDamage[0] == 3 && s.DormantDamage[1] == 3;
                else if (id == IdWorstTemper) ok = ok && s.RowCount == 3 && s.Targeted == 0 && s.MaxTargets == 0 && s.EphemeralTraits == 1
                    && s.Ca[0] == 30 && s.Ca[1] == 30 && s.Ca[2] == 30 && s.Ta[0] == 120 && s.Ta[1] == 120 && s.Ta[2] == 120
                    && s.BuffType[0] == BT1 && s.BuffType[1] == BT3 && s.BuffType[2] == BT1 && s.Expiry[0] == Eot && s.Expiry[1] == Eot && s.Expiry[2] == Uets
                    && s.Melee[0] == 1 && s.Ranged[0] == 0 && s.Armour[0] == 0 && s.Melee[2] == 0 && s.Ranged[2] == 0 && s.Armour[2] == 1 && s.Health[2] == 0
                    && s.TraitNumber[1] == 390 && s.TraitKey[1] == "flying" && s.TraitValue[1] == 0 && s.DormantMelee[1] == 1 && s.DormantHealth[1] == 0
                    && s.FurtherMultiplier[0] == 0 && s.FurtherMultiplier[1] == 0 && s.FurtherMultiplier[2] == 0 && s.DormantDamage[0] == 3 && s.DormantDamage[1] == 3 && s.DormantDamage[2] == 3;
                else if (id == IdMasterOfBattle) ok = ok && s.RowCount == 1 && s.Targeted == 1 && s.MaxTargets == 0 && s.EphemeralTraits == 1
                    && s.Ca[0] == 30 && s.Ta[0] == 30 && s.BuffType[0] == BT3 && s.Expiry[0] == Pts && s.TraitNumber[0] == 1280 && s.TraitKey[0] == "sentry" && s.TraitValue[0] == 1
                    && s.FurtherMultiplier[0] == 0 && s.DormantDamage[0] == 3 && s.DormantMelee[0] == 0 && s.DormantArmour[0] == 0 && s.DormantHealth[0] == 0
                    && tc.abilities[0].logic[0].buff.doNotStack == 1;
                else if (id == IdPrimarch) ok = ok && s.RowCount == 1 && s.Targeted == 1 && s.MaxTargets == 0 && s.EphemeralTraits == 1
                    && s.Ca[0] == 30 && s.Ta[0] == 30 && s.BuffType[0] == BT1 && s.Expiry[0] == Eot && s.Melee[0] == 1 && s.Ranged[0] == 1 && s.Armour[0] == 0 && s.Health[0] == 0
                    && s.DoNotStack[0] == 1 && s.FurtherMultiplier[0] == 0 && s.DormantDamage[0] == 3;
                else if (id == IdSupreme) ok = ok && s.RowCount == 2 && s.Targeted == 1 && s.MaxTargets == 0 && s.EphemeralTraits == 1
                    && s.Ca[0] == 30 && s.Ca[1] == 30 && s.Ta[0] == 30 && s.Ta[1] == 30 && s.BuffType[0] == BT3 && s.BuffType[1] == BT1 && s.Expiry[0] == Pts && s.Expiry[1] == Pts
                    && s.TraitNumber[0] == 980 && s.TraitKey[0] == "vanguard" && s.TraitValue[0] == 0 && s.Melee[1] == 0 && s.Ranged[1] == 0 && s.Armour[1] == 1 && s.Health[1] == 0
                    && s.DoNotStack[1] == 1 && s.FurtherMultiplier[0] == 0 && s.FurtherMultiplier[1] == 0 && s.DormantDamage[0] == 3 && s.DormantDamage[1] == 3 && tc.abilities[0].logic[0].buff.doNotStack == 1;
            }
            if (ok) acc++;
            R.Ok(ok, "DATA.live.decode." + id + ".kinds=" + NewKinds[i], s != null ? ("frame=" + s.FrameKey + " rows=" + s.RowCount + " bt=" + string.Join("/", s.BuffType) + " ta=" + string.Join("/", s.Ta) + " fm=" + string.Join("/", s.FurtherMultiplier) + " exp=" + string.Join("/", s.Expiry) + " trait=" + string.Join("/", s.TraitNumber) + ":" + string.Join("/", s.TraitKey) + ":" + string.Join("/", s.TraitValue) + " dns=" + string.Join("/", s.DoNotStack) + " dormM=" + string.Join("/", s.DormantMelee) + " dormA=" + string.Join("/", s.DormantArmour) + " dormH=" + string.Join("/", s.DormantHealth) + " dormDmg=" + string.Join("/", s.DormantDamage)) : ("why=" + why));
        }
        R.Ok(acc == 7, "DATA.live.acceptedCount=7=s515MasterOfArmsUnchanged+new6.cards", "acc=" + acc);
        for (int i = 0; i < NewIds.Length; i++)
        {
            string id = NewIds[i]; if (id == IdMasterOfArms || id == IdHardwired || id == IdScragEm) continue;
            var c = Get(pool, id); var tc = CardAbilitiesTruth.Find(id); string pw;
            string rw = RuleCore.BuffOthers3RuntimeProbeForTest(c, tc, out pw);
            R.Ok(rw == null && pw == null && MDrift == 0, "DATA.live.runtimeProjection.ok." + id, "rw=" + (rw ?? "null") + " planWhy=" + (pw ?? "null") + " drift=" + MDrift);
        }
        R.Ok(AllCountersZero(Now()), "DATA.live.pureDecodeProjectionCountersAllZero", KD(new Kit(), Now()));

        // ② 全池精确认领（生产门，真池 1142）：64 = 旧 58 逐字 + 新 6 逐 id/kinds。
        HardReset(); var oldExp = new Dictionary<string, string>(StringComparer.Ordinal); for (int i = 0; i < Old58.Length; i++) { int p = Old58[i].IndexOf('|'); oldExp[Old58[i].Substring(0, p)] = Old58[i].Substring(p + 1); }
        var newExp = new Dictionary<string, string>(StringComparer.Ordinal); for (int i = 0; i < NewIds.Length; i++) { if (NewIds[i] == IdMasterOfArms) continue; newExp[NewIds[i]] = NewKinds[i]; }
        // 会话516 范围更新（76 卡合并世界）：全池 76 = Old58 逐字 + 本帧新 6 + 其余 12 张他线正当认领（costchange2/draw_next/damage_next/eventctx），逐 id+kinds 钉死。
        // 会话517 Wave2 最小原位适配（P-DRAW/P-DMG/P-SELF 三试点合并实测）：仍 76 = Old58 逐字 + 本帧新 6 + 他线 peer12；peer 中 6 项 kinds 换主——ASH53/SOR58/dcbd2852…/c4ff2790… LineA.DrawExpanded→Draw（P-DRAW）；GOF30 TacticDamageBulk.Damage,TacticDamageNext.StunDormant→Damage,Stun、GSC59 TacticDamageNext.HandScaledDamage→Damage（P-DMG）；其余 peer6 项与 old58/new6 逐字不变（peerOk 仍 12）。
        var peerExp = new Dictionary<string, string>(StringComparer.Ordinal);
        peerExp["3e99603a7b7b2c54c8f1ad40250ee2ae"] = "LineA.DrawExpanded,TacticCostChange.PrevFilteredCost";
        peerExp["ASH53"] = "Draw";
        peerExp["EC40"] = "LineA.FixedDamage,EventCtx.FollowUpSchedule";
        peerExp["GOF30"] = "Damage,Stun";
        peerExp["GSC59"] = "Damage";
        peerExp["SAU58"] = "TacticCostChange.BuffEffectCost,LineA.DrawExpanded";
        peerExp["SOR58"] = "Draw";
        peerExp["UM39"] = "EventCtx.FollowUpSchedule";
        peerExp["b3dce3f10cc118541910156ec8da1d9b"] = "LineA.DrawExpanded,TacticCostChange.BuffEffectCost";
        peerExp["c4ff279078605aa42942c8dd16b77147"] = "Draw";
        peerExp["cbc9d98e39cc7fb4fa6f94c7e69bda18"] = "LineA.CreateFixed,TacticCostChange.HandBuffCost";
        peerExp["dcbd28525888ce54aaa93a47ba4de1e6"] = "Draw";
        int peerOk = 0;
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
            else if (peerExp.TryGetValue(c.Id, out exp)) { if (kinds == exp && snaps[0].Lane == "tactic_body_row_composer") peerOk++; else { badCount++; bad.Add(c.Id + ":peerKinds=" + kinds + " exp=" + exp); } }
            else { badCount++; bad.Add(c.Id + ":unexpectedOwnerKinds=" + kinds); }
        }
        newSeen.Sort(StringComparer.Ordinal); var expSeen = new List<string>(newExp.Keys); expSeen.Sort(StringComparer.Ordinal);
        R.Ok(claims == 76 && oldOk == 58 && newOk == 6 && peerOk == 12 && badCount == 0 && string.Join("|", newSeen.ToArray()) == string.Join("|", expSeen.ToArray()), "DATA.pool.claims76.exactIdsAndKinds.old58Unchanged.new6OwnBuffOthers3B.peer12MergedLines", "claims=" + claims + " oldOk=" + oldOk + "/58 newOk=" + newOk + "/6 peerOk=" + peerOk + "/12 newSeen=[" + string.Join("|", newSeen.ToArray()) + "] bad=" + string.Join(";", bad.ToArray()));
        R.Ok(oldOk == 58 && newOk == 6 && peerOk == 12, "DATA.pool.oldOwnersNotStolen.newFrameOnlyAdds6", "oldOk=" + oldOk + " newOk=" + newOk + " peerOk=" + peerOk);
        int kernelDrift = RuleCore.StructuredAtomRowComposerDriftForTest;
        R.Ok(kernelDrift == 2 && MDrift == 0 && MRuns == 0 && MSteps == 0 && MHits == 0 && MDeclined == 0 && MStat == 0 && MTrait == 0, "DATA.pool.scan.onlyKnownBoundaryDrift2.ownDrift0.zeroExecCounters", "kernelDrift=" + kernelDrift + " " + KD(new Kit(), Now()));
        var g38 = Get(pool, "GOF38"); var cad = Get(pool, "3a52026b99bb56f40aa9dc130fc66f34");
        R.Ok(g38 != null && cad != null && !RuleCore.StructuredAtomOwnsRowComposerTacticForTest(g38) && !RuleCore.StructuredAtomOwnsRowComposerTacticForTest(cad) && !newExp.ContainsKey("GOF38") && !newExp.ContainsKey(cad.Id), "DATA.knownBoundary.CadianHonourAndGOF38.notOwnedByBuffOthers3", "g38=" + (g38 != null) + " cad=" + (cad != null));

        // ③ 旧结构化战术 owner 让路（含 220/240 的 TAU41/TAU46/TAU52/GSC42/GSC43）：仍全部「让路」零计数。
        string[] legacyProbe = { "GSC42", "GSC43", "TAU41", "TAU46", "TAU52", "TAU49", "TAU50", "SW55", "ASH42", "ASH37", "SW39", "SW50", "SW52", "TAU53", "GSC57", "TL63", "TL64", "UM31", "UM60", "TL33", "TAU39", "TL32", "TL39", "TL48", "UM41", "TL31", "BL54" };
        HardReset(); int legOk = 0, legTot = 0; var legBad = new List<string>();
        for (int i = 0; i < legacyProbe.Length; i++)
        {
            string id = legacyProbe[i]; var c = Get(pool, id); if (c == null) continue; var tc = CardAbilitiesTruth.Find(id); if (tc == null) continue;
            legTot++; string pw; string rw = RuleCore.BuffOthers3RuntimeProbeForTest(c, tc, out pw);
            if (rw == null && pw != null && pw.IndexOf("让路", StringComparison.Ordinal) >= 0) legOk++; else legBad.Add(id + ":" + (pw ?? "null"));
        }
        R.Ok(legTot >= 20 && legOk == legTot && AllCountersZero(Now()), "DATA.legacyStructuredOwners.yield.notStolen.zeroOwnCounters", "ok=" + legOk + "/" + legTot + " bad=" + string.Join(";", legBad.ToArray()));
        HardReset();

        // ④ SpellType 白名单：{0,270}；90/150/210/260 等真卡仍拒（SpellType 原因，零计数零 Drift）。
        bool stAllow = RuleCore.BuffOthers3SpellTypeAllowedForTest(0) && RuleCore.BuffOthers3SpellTypeAllowedForTest(270);
        int[] stDeny = { 60, 70, 90, 95, 150, 190, 200, 210, 220, 230, 240, 250, 260, 265 };
        var stBad = new List<string>(); for (int i = 0; i < stDeny.Length; i++) if (RuleCore.BuffOthers3SpellTypeAllowedForTest(stDeny[i])) stBad.Add(stDeny[i].ToString());
        R.Ok(stAllow && stBad.Count == 0, "DATA.spellType.allowlist.only0and270", "allow0_270=" + stAllow + " badAllowed=[" + string.Join(",", stBad.ToArray()) + "]");
        string[] nonPlain = { "0740581c2c0523745a42dbec1b2ef82a", "ASH56", "4eec3b13d157dae48b14ed412169e692", "e01e8e933ad574b44bce5473ae486667" };
        for (int i = 0; i < nonPlain.Length; i++)
        {
            var c = Get(pool, nonPlain[i]); var tc = CardAbilitiesTruth.Find(nonPlain[i]); string pw;
            string rw = RuleCore.BuffOthers3RuntimeProbeForTest(c, tc, out pw);
            string needle = "SpellType=" + (c != null ? c.SpellType : -1);
            R.Ok(c != null && tc != null && c.SpellType != 0 && c.SpellType != 270 && rw == null && pw != null && pw.IndexOf(needle, StringComparison.Ordinal) >= 0 && MDrift == 0, "DATA.spellType.rejectedLive." + nonPlain[i] + "." + needle, "spellType=" + (c != null ? c.SpellType : -999) + " planWhy=" + pw);
        }
        R.Ok(AllCountersZero(Now()), "DATA.spellType.pureZeroCounters", KD(new Kit(), Now()));

        // ⑤ 运行期两张引用表与 truth 逐项实算（全池）：13 行非空全等；旧「空/空」口径不变。
        HardReset(); int listRows = 0, listBad = 0; var listCards = new HashSet<string>(StringComparer.Ordinal); var listBadMsg = new List<string>();
        for (int i = 0; i < pool.Count; i++)
        {
            var c = pool[i]; if (c == null) continue; var tc = CardAbilitiesTruth.Find(c.Id); if (tc == null || tc.abilities == null) continue;
            for (int ai = 0; ai < tc.abilities.Length; ai++)
            {
                var ab = tc.abilities[ai]; if (ab == null || ab.logic == null) continue;
                for (int li = 0; li < ab.logic.Length; li++)
                {
                    var lg = ab.logic[li]; if (lg == null) continue; var cr = lg.targetCriteria;
                    bool hasF = cr != null && cr.filterSpecificCards != null && cr.filterSpecificCards.Length > 0;
                    bool hasE = cr != null && cr.excludeEnchantments != null && cr.excludeEnchantments.Length > 0;
                    if (!hasF && !hasE) continue;
                    listRows++; listCards.Add(c.Id);
                    string lw = RuleCore.StructuredAtomRuntimeCriteriaListsWhyForTest(c.AbilityTargetCriteriaAt(ai, li), cr, "probe(" + ai + "," + li + ") ");
                    if (lw != null) { listBad++; listBadMsg.Add(c.Id + ":" + lw); }
                }
            }
        }
        R.Ok(listRows == 13 && listCards.Count == 12 && listBad == 0, "DATA.projection.fullPool.truthNonEmptyLists13rows12cards.allMatchRuntime", "rows=" + listRows + " cards=" + listCards.Count + " bad=" + listBad + " " + string.Join(" ; ", listBadMsg.ToArray()));
        // 三个本轮新认领的带表白名单行：真卡真 truth 投影通过（Wreckin/MoreDakka 的 avail 元数据行、Worst Temper 的 nontarget 元数据行走本帧专用 core）。
        string[] listLive = { IdWreckin, IdMoreDakka, IdWorstTemper };
        for (int i = 0; i < listLive.Length; i++)
        {
            var c = Get(pool, listLive[i]); var tc = CardAbilitiesTruth.Find(listLive[i]); string pw;
            string rw = RuleCore.BuffOthers3RuntimeProbeForTest(c, tc, out pw);
            R.Ok(c != null && tc != null && rw == null && pw == null && MDrift == 0, "DATA.projection.live." + listLive[i] + ".passes", "rw=" + (rw ?? "null") + " planWhy=" + (pw ?? "null") + " drift=" + MDrift);
        }
        HardReset();
    }

    // ==================================================================================================
    //  POS_LIVE：6 张 live 新卡真执行（真池 CardDef + 真 truth → Order=6 Dispatch → 唯一原语）
    // ==================================================================================================
    static void SectionPosLive(OwnerAssertReporter R, List<CardDef> pool)
    {
        // 1) Wreckin Ball：chosen=友方载具。row0 bt1 永久 melee+2；row1 bt3 ta30 带 filterSpecificCards 白名单直接档仍落 concussive；休眠 melee+2/damage 不施加。
        {
            ResetMine(); var ctx = Ctx(pool, SeedBase + 1); var hero = OwnHero(ctx); var veh = Place(ctx, 0, 0, Vehicle("B568_WR_V", 3, 6, 2)); var foe = Place(ctx, 1, 0, Troop("B568_WR_F", 4, 7, 3));
            int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count; Kit k0 = Now(); int fired;
            bool ex = RuleCore.BuffOthers3TryExecuteForTest(ctx, 0, Get(pool, IdWreckin), CardAbilitiesTruth.Find(IdWreckin), veh, out fired); Kit k1 = Now();
            bool on = veh.Attack == 5 && veh.RangedAttack == 2 && veh.Armor == 0 && veh.Health == 6 && veh.MaxHealth == 6 && TempCount(veh) == 0 && veh.KwValue("concussive") == 1
                && hero.Attack == 2 && hero.RangedAttack == 1 && hero.Armor == 0 && hero.Health == 34 && TempCount(hero) == 0 && hero.KwValue("concussive") == 0
                && foe.Attack == 4 && foe.Armor == 0 && foe.Health == 7 && TempCount(foe) == 0 && foe.KwValue("concussive") == 0 && ctx.RandomNumbersIndex == ri0;
            R.Ok(ex && fired == 2 && on && ExecDeltaN(k0, k1, 1, 2, 2, 0, 1, 1) && CountLog(ctx, ev0, "concussive(930)") >= 1 && CountLog(ctx, ev0, "[attr m=2 r=0 a=0 h=0 damage=3") >= 1 && CountLog(ctx, ev0, "damage{3..5 type=5 vo=8}") >= 2,
                "POS.live.WreckinBall.vehicleAlly.bt1melee+2permanent.bt3concussive1.row1whitelistTa30DirectHits.dormantMelee2DamageNotApplied.fired2", "ex=" + ex + " fired=" + fired + " veh[" + CoreStats(veh) + " conc=" + veh.KwValue("concussive") + " " + TempDump(veh) + "] hero[" + CoreStats(hero) + "] foe[" + CoreStats(foe) + "] rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " " + KD(k0, k1));
        }
        // 2) More Dakka：chosen=友方载具。row0 bt1 永久 ranged+2；row1 bt3 flank；休眠 melee+2/damage 不施加（攻击仍 3）。
        {
            ResetMine(); var ctx = Ctx(pool, SeedBase + 2); var hero = OwnHero(ctx); var veh = Place(ctx, 0, 0, Vehicle("B568_MD_V", 3, 6, 2)); var foe = Place(ctx, 1, 0, Troop("B568_MD_F", 4, 7, 3));
            int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count; Kit k0 = Now(); int fired;
            bool ex = RuleCore.BuffOthers3TryExecuteForTest(ctx, 0, Get(pool, IdMoreDakka), CardAbilitiesTruth.Find(IdMoreDakka), veh, out fired); Kit k1 = Now();
            bool on = veh.Attack == 3 && veh.RangedAttack == 4 && veh.Armor == 0 && veh.Health == 6 && veh.MaxHealth == 6 && TempCount(veh) == 0 && veh.KwValue("flank") == 1 && veh.KwValue("concussive") == 0
                && hero.Attack == 2 && hero.RangedAttack == 1 && TempCount(hero) == 0 && foe.Attack == 4 && foe.RangedAttack == 3 && foe.Health == 7 && TempCount(foe) == 0 && foe.KwValue("flank") == 0 && ctx.RandomNumbersIndex == ri0;
            R.Ok(ex && fired == 2 && on && ExecDeltaN(k0, k1, 1, 2, 2, 0, 1, 1) && CountLog(ctx, ev0, "flank(460)") >= 1 && CountLog(ctx, ev0, "[attr m=2 r=0 a=0 h=0 damage=3") >= 1 && CountLog(ctx, ev0, "damage{3..5 type=5 vo=8}") >= 2,
                "POS.live.MoreDakka.vehicleAlly.bt1ranged+2permanent.bt3flank1.dormantMelee2NotApplied.attackStill3.fired2", "ex=" + ex + " fired=" + fired + " veh[" + CoreStats(veh) + " flank=" + veh.KwValue("flank") + " " + TempDump(veh) + "] hero[" + CoreStats(hero) + "] foe[" + CoreStats(foe) + "] rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " " + KD(k0, k1));
        }
        // 3) Worst Temper：chosen 故意传敌方步兵；ta120 三行带旗标仍只作用己方督军。row0 bt1 EOT attack+1；row1 bt3 EOT flying；row2 bt1 untilEnemyTurnStart armour+1（TempBuff UntilOpponentNextTurn=true）。休眠 damage 不施加。
        {
            ResetMine(); var ctx = Ctx(pool, SeedBase + 3); var hero = OwnHero(ctx); var foeHero = FoeHero(ctx); var foe = Place(ctx, 1, 0, Troop("B568_WT_F", 4, 7, 3));
            int fA0 = foeHero.Attack, fH0 = foeHero.Health, fArm0 = foeHero.Armor;
            int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count; Kit k0 = Now(); int fired;
            bool ex = RuleCore.BuffOthers3TryExecuteForTest(ctx, 0, Get(pool, IdWorstTemper), CardAbilitiesTruth.Find(IdWorstTemper), foe, out fired); Kit k1 = Now();
            bool on = hero.Attack == 3 && hero.RangedAttack == 1 && hero.Armor == 1 && hero.Health == 34 && hero.MaxHealth == 40 && hero.KwValue("flying") == 1 && TempCount(hero) == 3
                && HasTemp(hero, false, "attack", 1, 0, false, false, "atombob3:" + IdWorstTemper + "#1") && HasTemp(hero, true, "flying", 1, 0, false, false, "B476|" + IdWorstTemper)
                && HasTemp(hero, false, "armour", 1, 0, false, true, "atombob3:" + IdWorstTemper + "#1")
                && foeHero.Attack == fA0 && foeHero.Health == fH0 && foeHero.Armor == fArm0 && TempCount(foeHero) == 0 && foeHero.KwValue("flying") == 0
                && foe.Attack == 4 && foe.RangedAttack == 3 && foe.Armor == 0 && foe.Health == 7 && TempCount(foe) == 0 && foe.KwValue("flying") == 0 && ctx.RandomNumbersIndex == ri0;
            R.Ok(ex && fired == 3 && on && ExecDeltaN(k0, k1, 1, 3, 3, 0, 2, 1) && CountLog(ctx, ev0, "untilEnemyTurnStart(敌方下个回合开始撤)") >= 2 && CountLog(ctx, ev0, "flying(390)") >= 1 && CountLog(ctx, ev0, "⛔不施加") >= 3,
                "POS.live.WorstTemper.ta120FlaggedDirect.ownHeroOnly.attack+1EOT.flyingEOT.armour+1untilEnemyTurnStart.untilOppNextFlag.chosenEnemyIgnored.dormantDamageNotApplied.fired3", "ex=" + ex + " fired=" + fired + " hero[" + CoreStats(hero) + " fly=" + hero.KwValue("flying") + " " + TempDump(hero) + "] foeHero[" + CoreStats(foeHero) + "] foe[" + CoreStats(foe) + "] rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " " + KD(k0, k1));
            // 只跑既有回合末扫描（EndTurn 的 EOT 阶段）：EOT 的 attack/flying 到期撤；UETS armour 因 UntilOpponentNextTurn 被跳过、仍在。
            Kit kScan0 = Now(); int due = ex ? RuleCore.EnqueueEndOfTurnEffectRemovals(ctx, 0) : -1; RuleCore.PumpActionQueues(ctx); Kit kScan1 = Now();
            bool eotCleared = hero.Attack == 2 && hero.RangedAttack == 1 && hero.Armor == 1 && hero.KwValue("flying") == 0 && TempCount(hero) == 1 && HasTemp(hero, false, "armour", 1, 0, false, true, "atombob3:" + IdWorstTemper + "#1") && NoExec(kScan0, kScan1);
            R.Ok(ex && due >= 0 && eotCleared, "POS.live.WorstTemper.endOfTurnScan.clearsEOTattackAndFlying.keepsUntilEnemyTurnStartArmour", "due=" + due + " hero[" + CoreStats(hero) + " fly=" + hero.KwValue("flying") + " " + TempDump(hero) + "] " + KD(kScan0, kScan1));
            // 结束己方回合（EndTurn 只做回合末撤除并翻 Active）：untilEnemyTurnStart 的 armour 不属回合末档 ⇒ 仍保留（与 EOT 不同）。
            Kit kEnd0 = Now(); if (ex) EndAndPump(ctx); Kit kEnd1 = Now();
            R.Ok(ex && ctx.Active == 1 && hero.Attack == 2 && hero.RangedAttack == 1 && hero.Armor == 1 && hero.Health == 34 && hero.KwValue("flying") == 0 && TempCount(hero) == 1 && HasTemp(hero, false, "armour", 1, 0, false, true, "atombob3:" + IdWorstTemper + "#1") && NoExec(kEnd0, kEnd1),
                "POS.live.WorstTemper.afterOwnEndTurn.untilEnemyTurnStartArmourStillHeld.tempUntilOppNext.attack2.armour1.countersFrozen", "active=" + ctx.Active + " hero[" + CoreStats(hero) + " fly=" + hero.KwValue("flying") + " " + TempDump(hero) + "] " + KD(kEnd0, kEnd1));
            // 敌方回合开始（BeginTurn→EnqueueTurnSetupEffectRemovals(Active=1)→IsDueAtTurnStart(Owner0≠1)）：armour 到期撤；攻击/飞行不回。
            Kit kBeg0 = Now(); if (ex) BeginAndPump(ctx); Kit kBeg1 = Now();
            R.Ok(ex && ctx.Active == 1 && hero.Attack == 2 && hero.RangedAttack == 1 && hero.Armor == 0 && hero.Health == 34 && hero.KwValue("flying") == 0 && TempCount(hero) == 0 && NoExec(kBeg0, kBeg1),
                "POS.live.WorstTemper.enemyTurnBegin.untilEnemyTurnStartArmourExpires.attack2.armour0.temps0.countersFrozen", "active=" + ctx.Active + " hero[" + CoreStats(hero) + " fly=" + hero.KwValue("flying") + " " + TempDump(hero) + "] " + KD(kBeg0, kBeg1));
        }
        // 4) Master of Battle：SpellType270 + bt3 trait1280 sentry tv1 + bt3 休眠 doNotStack=1 + PTS；休眠 damage 不施加。
        {
            ResetMine(); var ctx = Ctx(pool, SeedBase + 4); var hero = OwnHero(ctx); var mate = Place(ctx, 0, 0, Troop("B568_MB_M", 3, 6, 2)); var foe = Place(ctx, 1, 0, Troop("B568_MB_F", 4, 7, 3));
            int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count; Kit k0 = Now(); int fired;
            bool ex = RuleCore.BuffOthers3TryExecuteForTest(ctx, 0, Get(pool, IdMasterOfBattle), CardAbilitiesTruth.Find(IdMasterOfBattle), mate, out fired); Kit k1 = Now();
            bool on = mate.Attack == 3 && mate.RangedAttack == 2 && mate.Armor == 0 && mate.Health == 6 && mate.MaxHealth == 6 && TempCount(mate) == 1 && mate.KwValue("sentry") == 1
                && HasTemp(mate, true, "sentry", 1, 0, true, false, "B476|" + IdMasterOfBattle)
                && hero.Attack == 2 && TempCount(hero) == 0 && hero.KwValue("sentry") == 0 && foe.Attack == 4 && foe.Health == 7 && TempCount(foe) == 0 && ctx.RandomNumbersIndex == ri0;
            R.Ok(ex && fired == 1 && on && ExecDeltaN(k0, k1, 1, 1, 1, 0, 0, 1) && CountLog(ctx, ev0, "sentry(1280) traitValue=1") >= 1 && CountLog(ctx, ev0, "timingBits=2") >= 1 && CountLog(ctx, ev0, "doNotStack=1(bt3休眠") >= 2 && CountLog(ctx, ev0, "⛔不施加") >= 2,
                "POS.live.MasterOfBattle.spell270.bt3sentry1280tv1.PTS.UntilMyNextTurn.timingBits2.dormantDoNotStackLoggedNotApplied.dormantDamageNotApplied.fired1", "ex=" + ex + " fired=" + fired + " mate[" + CoreStats(mate) + " sentry=" + mate.KwValue("sentry") + " " + TempDump(mate) + "] hero[" + CoreStats(hero) + "] foe[" + CoreStats(foe) + "] rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " " + KD(k0, k1));
            Kit kStay = Now(); if (ex) EndAndPump(ctx);
            R.Ok(ex && ctx.Active == 1 && mate.KwValue("sentry") == 1 && TempCount(mate) == 1 && mate.Attack == 3 && NoExec(kStay, Now()), "POS.live.MasterOfBattle.PTS.survivesOwnEndTurn.sentryStill1.countersFrozen", "active=" + ctx.Active + " mate[" + CoreStats(mate) + " sentry=" + mate.KwValue("sentry") + " " + TempDump(mate) + "] " + KD(kStay, Now()));
            Kit kEnemyBeg0 = Now(); if (ex) BeginAndPump(ctx); Kit kEnemyBeg1 = Now();
            R.Ok(ex && ctx.Active == 1 && mate.KwValue("sentry") == 1 && TempCount(mate) == 1 && mate.Attack == 3 && NoExec(kEnemyBeg0, kEnemyBeg1), "POS.live.MasterOfBattle.enemyTurnBegin.PTSnotDue.sentryStill1.temps1.countersFrozen", "active=" + ctx.Active + " mate[" + CoreStats(mate) + " sentry=" + mate.KwValue("sentry") + " " + TempDump(mate) + "] " + KD(kEnemyBeg0, kEnemyBeg1));
            Kit kNext = Now(); if (ex) { EndAndPump(ctx); BeginAndPump(ctx); }
            R.Ok(ex && ctx.Active == 0 && mate.KwValue("sentry") == 0 && TempCount(mate) == 0 && mate.Attack == 3 && mate.RangedAttack == 2 && mate.Armor == 0 && mate.Health == 6 && NoExec(kNext, Now()), "POS.live.MasterOfBattle.PTS.expiresAtOwnNextTurnStart.sentry0.temps0.countersFrozen", "active=" + ctx.Active + " mate[" + CoreStats(mate) + " sentry=" + mate.KwValue("sentry") + " " + TempDump(mate) + "] " + KD(kNext, Now()));
        }
        // 5) Primarch of the XIII：SpellType270 + bt1 EOT melee+1 ranged+1 + doNotStack=1（AddStats 独立全额，原版 AddEffect:376 跳过合并）；休眠 damage 不施加。
        {
            ResetMine(); var ctx = Ctx(pool, SeedBase + 5); var hero = OwnHero(ctx); var mate = Place(ctx, 0, 0, Troop("B568_PR_M", 3, 6, 2)); var foe = Place(ctx, 1, 0, Troop("B568_PR_F", 4, 7, 3));
            int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count; Kit k0 = Now(); int fired;
            bool ex = RuleCore.BuffOthers3TryExecuteForTest(ctx, 0, Get(pool, IdPrimarch), CardAbilitiesTruth.Find(IdPrimarch), mate, out fired); Kit k1 = Now();
            bool on = mate.Attack == 4 && mate.RangedAttack == 3 && mate.Armor == 0 && mate.Health == 6 && mate.MaxHealth == 6 && TempCount(mate) == 2
                && HasTemp(mate, false, "attack", 1, 0, false, false, "atombob3:" + IdPrimarch + "#1") && HasTemp(mate, false, "ranged", 1, 0, false, false, "atombob3:" + IdPrimarch + "#1")
                && hero.Attack == 2 && TempCount(hero) == 0 && foe.Attack == 4 && foe.Health == 7 && TempCount(foe) == 0 && ctx.RandomNumbersIndex == ri0;
            R.Ok(ex && fired == 1 && on && ExecDeltaN(k0, k1, 1, 1, 1, 0, 1, 0) && CountLog(ctx, ev0, "untilEndOfTurn(本回合末撤)") >= 2 && CountLog(ctx, ev0, "⛔不施加") >= 2,
                "POS.live.PrimarchOfXIII.spell270.bt1EOT.melee+1ranged+1.dns1.fullIncrement.twoTempStats.untilOppNextFalse.dormantDamageNotApplied.fired1", "ex=" + ex + " fired=" + fired + " mate[" + CoreStats(mate) + " " + TempDump(mate) + "] hero[" + CoreStats(hero) + "] foe[" + CoreStats(foe) + "] rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " " + KD(k0, k1));
            Kit kStay = Now(); if (ex) EndAndPump(ctx);
            R.Ok(ex && ctx.Active == 1 && mate.Attack == 3 && mate.RangedAttack == 2 && mate.Armor == 0 && mate.Health == 6 && TempCount(mate) == 0 && NoExec(kStay, Now()),
                "POS.live.PrimarchOfXIII.afterOwnEndTurn.EOTexpires.attack3.ranged2.temps0.countersFrozen", "active=" + ctx.Active + " mate[" + CoreStats(mate) + " " + TempDump(mate) + "] " + KD(kStay, Now()));
        }
        // 6) Supreme Strategist：SpellType270 + two rows：row0 bt3 PTS vanguard980（tv0）+ 休眠 doNotStack=1；row1 bt1 PTS armour+1 doNotStack=1；休眠 damage 不施加。
        {
            ResetMine(); var ctx = Ctx(pool, SeedBase + 6); var hero = OwnHero(ctx); var mate = Place(ctx, 0, 0, Troop("B568_SS_M", 3, 6, 2)); var foe = Place(ctx, 1, 0, Troop("B568_SS_F", 4, 7, 3));
            int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count; Kit k0 = Now(); int fired;
            bool ex = RuleCore.BuffOthers3TryExecuteForTest(ctx, 0, Get(pool, IdSupreme), CardAbilitiesTruth.Find(IdSupreme), mate, out fired); Kit k1 = Now();
            bool on = mate.Attack == 3 && mate.RangedAttack == 2 && mate.Armor == 1 && mate.Health == 6 && mate.MaxHealth == 6 && TempCount(mate) == 2 && mate.KwValue("vanguard") == 1
                && HasTemp(mate, true, "vanguard", 1, 0, true, false, "B476|" + IdSupreme) && HasTemp(mate, false, "armour", 1, 0, true, false, "atombob3:" + IdSupreme + "#1")
                && hero.Attack == 2 && hero.Armor == 0 && TempCount(hero) == 0 && hero.KwValue("vanguard") == 0 && foe.Attack == 4 && foe.Armor == 0 && foe.Health == 7 && TempCount(foe) == 0 && ctx.RandomNumbersIndex == ri0;
            R.Ok(ex && fired == 2 && on && ExecDeltaN(k0, k1, 1, 2, 2, 0, 1, 1) && CountLog(ctx, ev0, "vanguard(980) traitValue=0") >= 1 && CountLog(ctx, ev0, "timingBits=2") >= 1 && CountLog(ctx, ev0, "doNotStack=1(bt3休眠") >= 2 && CountLog(ctx, ev0, "armour+1") >= 1,
                "POS.live.SupremeStrategist.spell270.bt3PTSvanguard+bt1PTSarmour+1.bothUntilMyNextTurn.bt3dnsDormantLogged.dormantDamageNotApplied.fired2", "ex=" + ex + " fired=" + fired + " mate[" + CoreStats(mate) + " vg=" + mate.KwValue("vanguard") + " " + TempDump(mate) + "] hero[" + CoreStats(hero) + "] foe[" + CoreStats(foe) + "] rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " " + KD(k0, k1));
            Kit kStay = Now(); if (ex) EndAndPump(ctx);
            R.Ok(ex && ctx.Active == 1 && mate.Armor == 1 && mate.KwValue("vanguard") == 1 && TempCount(mate) == 2 && NoExec(kStay, Now()), "POS.live.SupremeStrategist.PTS.survivesOwnEndTurn.armour1.vanguard1.temps2.countersFrozen", "active=" + ctx.Active + " mate[" + CoreStats(mate) + " vg=" + mate.KwValue("vanguard") + " " + TempDump(mate) + "] " + KD(kStay, Now()));
            Kit kEnemyBeg0 = Now(); if (ex) BeginAndPump(ctx); Kit kEnemyBeg1 = Now();
            R.Ok(ex && ctx.Active == 1 && mate.Armor == 1 && mate.KwValue("vanguard") == 1 && TempCount(mate) == 2 && NoExec(kEnemyBeg0, kEnemyBeg1), "POS.live.SupremeStrategist.enemyTurnBegin.PTSnotDue.armour1.vanguard1.temps2.countersFrozen", "active=" + ctx.Active + " mate[" + CoreStats(mate) + " vg=" + mate.KwValue("vanguard") + " " + TempDump(mate) + "] " + KD(kEnemyBeg0, kEnemyBeg1));
            Kit kNext = Now(); if (ex) { EndAndPump(ctx); BeginAndPump(ctx); }
            R.Ok(ex && ctx.Active == 0 && mate.Armor == 0 && mate.KwValue("vanguard") == 0 && TempCount(mate) == 0 && mate.Attack == 3 && mate.Health == 6 && NoExec(kNext, Now()), "POS.live.SupremeStrategist.PTS.expiresAtOwnNextTurnStart.armour0.vanguard0.temps0.countersFrozen", "active=" + ctx.Active + " mate[" + CoreStats(mate) + " vg=" + mate.KwValue("vanguard") + " " + TempDump(mate) + "] " + KD(kNext, Now()));
        }
        ResetMine();
    }

    // ==================================================================================================
    //  POS_SYNTH：投影引用表逐项；untilEnemyTurnStart（bt1 scaled/fm2、bt3）；bt3 休眠 doNotStack；trait 40/990/1280
    // ==================================================================================================
    static void SectionPosSynth(OwnerAssertReporter R, List<CardDef> pool)
    {
        // ① 引用表逐项核对（纯函数；运行期 CountSetSpec ⇄ truth CriteriaDto）
        {
            string p = "p ";
            var c = new CardAbilitiesTruth.CriteriaDto { filterSpecificCards = new[] { "GOF2", "GOF6" }, excludeEnchantments = null };
            var sOk = new CardDef.CountSetSpec { FilterSpecificCardIds = new[] { "GOF2", "GOF6" }, ExcludeEnchantmentIds = new string[0] };
            var w1 = RuleCore.StructuredAtomRuntimeCriteriaListsWhyForTest(sOk, c, p);
            R.Ok(w1 == null, "POS.synth.lists.equalFilter.pass", "w=" + (w1 ?? "null"));
            var w2 = RuleCore.StructuredAtomRuntimeCriteriaListsWhyForTest(new CardDef.CountSetSpec { FilterSpecificCardIds = new[] { "GOF2", "GOF999" }, ExcludeEnchantmentIds = new string[0] }, c, p);
            R.Ok(w2 != null && w2.IndexOf("filterSpecificCards[1]=GOF999", StringComparison.Ordinal) >= 0, "POS.synth.lists.filterItemMismatch.detected", "w=" + w2);
            var w3 = RuleCore.StructuredAtomRuntimeCriteriaListsWhyForTest(new CardDef.CountSetSpec { FilterSpecificCardIds = new[] { "GOF2" }, ExcludeEnchantmentIds = new string[0] }, c, p);
            R.Ok(w3 != null && w3.IndexOf("长度=1≠truth 2", StringComparison.Ordinal) >= 0, "POS.synth.lists.filterLengthMismatch.detected", "w=" + w3);
            var w4 = RuleCore.StructuredAtomRuntimeCriteriaListsWhyForTest(new CardDef.CountSetSpec { FilterSpecificCardIds = new string[0], ExcludeEnchantmentIds = new string[0] }, new CardAbilitiesTruth.CriteriaDto(), p);
            R.Ok(w4 == null, "POS.synth.lists.bothEmptyOrNullTruth.pass", "w=" + (w4 ?? "null"));
            var w5 = RuleCore.StructuredAtomRuntimeCriteriaListsWhyForTest(new CardDef.CountSetSpec { FilterSpecificCardIds = null, ExcludeEnchantmentIds = new string[0] }, c, p);
            R.Ok(w5 != null && w5.IndexOf("运行期未知(null)", StringComparison.Ordinal) >= 0, "POS.synth.lists.runtimeNullUnknown.rejected", "w=" + w5);
            var w6 = RuleCore.StructuredAtomRuntimeCriteriaListsWhyForTest(new CardDef.CountSetSpec { FilterSpecificCardIds = new string[0], ExcludeEnchantmentIds = new string[0] }, c, p);
            R.Ok(w6 != null && w6.IndexOf("长度=0≠truth 2", StringComparison.Ordinal) >= 0, "POS.synth.lists.runtimeEmptyTruthNonEmpty.rejected", "w=" + w6);
            var w7 = RuleCore.StructuredAtomRuntimeCriteriaListsWhyForTest(new CardDef.CountSetSpec { FilterSpecificCardIds = new string[0], ExcludeEnchantmentIds = new[] { "X" } }, new CardAbilitiesTruth.CriteriaDto(), p);
            R.Ok(w7 != null && w7.IndexOf("excludeEnchantments 运行期=1项≠truth 0", StringComparison.Ordinal) >= 0, "POS.synth.lists.runtimeExcludeNonEmptyTruthEmpty.rejected", "w=" + w7);
            var ce = new CardAbilitiesTruth.CriteriaDto { excludeEnchantments = new[] { 77 } };
            var w8 = RuleCore.StructuredAtomRuntimeCriteriaListsWhyForTest(new CardDef.CountSetSpec { FilterSpecificCardIds = new string[0], ExcludeEnchantmentIds = new string[0] }, ce, p);
            R.Ok(w8 != null && w8.IndexOf("excludeEnchantments 运行期=0项≠truth 1项", StringComparison.Ordinal) >= 0, "POS.synth.lists.truthExcludeNonEmptyRuntimeEmpty.rejected", "w=" + w8);
            var w9 = RuleCore.StructuredAtomRuntimeCriteriaListsWhyForTest(new CardDef.CountSetSpec { FilterSpecificCardIds = new string[0], ExcludeEnchantmentIds = new[] { "X" } }, ce, p);
            R.Ok(w9 != null && w9.IndexOf("无可核解析", StringComparison.Ordinal) >= 0, "POS.synth.lists.truthExcludePathIdNonNull.cannotVerify.rejectedNotGuessed", "w=" + w9);
            var w10 = RuleCore.StructuredAtomRuntimeCriteriaListsWhyForTest(new CardDef.CountSetSpec { FilterSpecificCardIds = new string[0], ExcludeEnchantmentIds = null }, new CardAbilitiesTruth.CriteriaDto(), p);
            R.Ok(w10 != null && w10.IndexOf("excludeEnchantments 运行期未知(null)", StringComparison.Ordinal) >= 0, "POS.synth.lists.runtimeExcludeNullUnknown.rejected", "w=" + w10);
        }
        // ② bt1 untilEnemyTurnStart + fm=2：缩放行副本保留第三档；TempBuff attack=2 UntilOpponentNextTurn=true；回合末扫描不撤、敌方回合开始撤。原 BuffOthers2 仍拒。
        {
            ResetMine(); var ctx = Ctx(pool, SeedBase + 10); var a = Place(ctx, 0, 0, Troop("B568_SYN_UE1", 2, 5, 1)); var mate = Place(ctx, 0, 1, Troop("B568_SYN_UE1B", 4, 6, 3));
            var b = Bt1(1, 0, 0, 0); b.untilEnemyTurnStart = 1; var lg = Row(30, 30, b); lg.furtherMultiplier = 2; var tc = Tc("B568_SYN_UE1", lg); string why; var s = Snap(tc, out why);
            string oldWhy = null; var oldSnap = RuleCore.BuffOthersBulkDecodeSnapshotForTest(tc, out oldWhy);
            int ri0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int fired;
            bool ok = RuleCore.BuffOthers3TryExecuteForTest(ctx, 0, Tactic(tc.id, tc.name), tc, a, out fired); Kit k1 = Now();
            bool on = s != null && s.Expiry[0] == Uets && s.FurtherMultiplier[0] == 2 && s.Melee[0] == 1 && s.Kind[0] == "BuffOthers3.AddStats"
                && oldSnap == null && oldWhy != null && oldWhy.IndexOf("untilEnemyTurnStart", StringComparison.Ordinal) >= 0
                && ok && fired == 1 && a.Attack == 4 && a.RangedAttack == 1 && a.Armor == 0 && a.Health == 5 && TempCount(a) == 1 && HasTemp(a, false, "attack", 2, 0, false, true, "atombob3:" + tc.id)
                && mate.Attack == 4 && TempCount(mate) == 0 && ctx.RandomNumbersIndex == ri0 && ExecDeltaN(k0, k1, 1, 1, 1, 0, 1, 0);
            R.Ok(on, "POS.synth.untilEnemyTurnStart.bt1.fm2.melee+1.effective2.scaledRowKeepsUets.attack2to4.tempAttack2UntilOppNext.buff2StillRejects", "s=" + (s != null ? ("exp=" + s.Expiry[0] + " fm=" + s.FurtherMultiplier[0]) : "null:" + why) + " oldWhy=" + oldWhy + " fired=" + fired + " a[" + CoreStats(a) + " " + TempDump(a) + "] rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " " + KD(k0, k1));
            Kit kScan0 = Now(); int due = ok ? RuleCore.EnqueueEndOfTurnEffectRemovals(ctx, 0) : -1; RuleCore.PumpActionQueues(ctx); Kit kScan1 = Now();
            R.Ok(ok && due >= 0 && a.Attack == 4 && TempCount(a) == 1 && HasTemp(a, false, "attack", 2, 0, false, true, "atombob3:" + tc.id) && NoExec(kScan0, kScan1), "POS.synth.untilEnemyTurnStart.bt1.survivesEndOfTurnScan.attackStill4.tempKept", "due=" + due + " a[" + CoreStats(a) + " " + TempDump(a) + "] " + KD(kScan0, kScan1));
            Kit kEnd0 = Now(); if (ok) EndAndPump(ctx); Kit kEnd1 = Now();
            R.Ok(ok && ctx.Active == 1 && a.Attack == 4 && TempCount(a) == 1 && HasTemp(a, false, "attack", 2, 0, false, true, "atombob3:" + tc.id) && NoExec(kEnd0, kEnd1), "POS.synth.untilEnemyTurnStart.bt1.afterOwnEndTurnStillHeld.attack4.tempKept.countersFrozen", "active=" + ctx.Active + " a[" + CoreStats(a) + " " + TempDump(a) + "] " + KD(kEnd0, kEnd1));
            Kit kBeg0 = Now(); if (ok) BeginAndPump(ctx); Kit kBeg1 = Now();
            R.Ok(ok && ctx.Active == 1 && a.Attack == 2 && a.RangedAttack == 1 && a.Armor == 0 && a.Health == 5 && TempCount(a) == 0 && NoExec(kBeg0, kBeg1), "POS.synth.untilEnemyTurnStart.bt1.expiresAtEnemyTurnBegin.attackBack2.temps0.countersFrozen", "active=" + ctx.Active + " a[" + CoreStats(a) + " " + TempDump(a) + "] " + KD(kBeg0, kBeg1));
        }
        // ③ bt3 untilEnemyTurnStart：trait930 concussive EOT? 用 untilEnemyTurnStart：TempBuff 关键词 UntilOpponentNextTurn=true；回合末扫描保留，敌方回合开始撤；原 BuffOthers2 仍拒。
        {
            ResetMine(); var ctx = Ctx(pool, SeedBase + 11); var a = Place(ctx, 0, 0, Troop("B568_SYN_UE3", 2, 5, 1));
            var b = Bt3(930, 0); b.untilEnemyTurnStart = 1; var tc = TcWith("B568_SYN_UE3", b); string why; var s = Snap(tc, out why);
            string oldWhy = null; var oldSnap = RuleCore.BuffOthersBulkDecodeSnapshotForTest(tc, out oldWhy);
            int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count; Kit k0 = Now(); int fired;
            bool ok = RuleCore.BuffOthers3TryExecuteForTest(ctx, 0, Tactic(tc.id, tc.name), tc, a, out fired); Kit k1 = Now();
            bool on = s != null && s.Expiry[0] == Uets && s.TraitKey[0] == "concussive" && s.TraitValue[0] == 0 && s.Kind[0] == "BuffOthers3.AddTrait"
                && oldSnap == null && oldWhy != null && oldWhy.IndexOf("untilEnemyTurnStart", StringComparison.Ordinal) >= 0
                && ok && fired == 1 && a.KwValue("concussive") == 1 && a.Attack == 2 && a.Armor == 0 && a.Health == 5 && TempCount(a) == 1 && HasTemp(a, true, "concussive", 1, 0, false, true, "B476|" + tc.id) && ctx.RandomNumbersIndex == ri0 && ExecDeltaN(k0, k1, 1, 1, 1, 0, 0, 1) && CountLog(ctx, ev0, "timingBits=4") >= 1;
            R.Ok(on, "POS.synth.untilEnemyTurnStart.bt3.concussive930.tempKeywordUntilOppNext.timingBits4.sharedDecoderOldStillRejects", "s=" + (s != null ? ("exp=" + s.Expiry[0] + " key=" + s.TraitKey[0]) : "null:" + why) + " oldWhy=" + oldWhy + " fired=" + fired + " a[" + CoreStats(a) + " conc=" + a.KwValue("concussive") + " " + TempDump(a) + "] " + KD(k0, k1));
            Kit kScan0 = Now(); int due = ok ? RuleCore.EnqueueEndOfTurnEffectRemovals(ctx, 0) : -1; RuleCore.PumpActionQueues(ctx); Kit kScan1 = Now();
            R.Ok(ok && due >= 0 && a.KwValue("concussive") == 1 && TempCount(a) == 1 && HasTemp(a, true, "concussive", 1, 0, false, true, "B476|" + tc.id) && NoExec(kScan0, kScan1), "POS.synth.untilEnemyTurnStart.bt3.survivesEndOfTurnScan.concussiveStill1.tempKept", "due=" + due + " a[" + CoreStats(a) + " conc=" + a.KwValue("concussive") + " " + TempDump(a) + "] " + KD(kScan0, kScan1));
            Kit kEnd0 = Now(); if (ok) EndAndPump(ctx); Kit kEnd1 = Now();
            R.Ok(ok && ctx.Active == 1 && a.KwValue("concussive") == 1 && TempCount(a) == 1 && HasTemp(a, true, "concussive", 1, 0, false, true, "B476|" + tc.id) && NoExec(kEnd0, kEnd1), "POS.synth.untilEnemyTurnStart.bt3.afterOwnEndTurnStillHeld.concussive1.tempKept.countersFrozen", "active=" + ctx.Active + " a[" + CoreStats(a) + " conc=" + a.KwValue("concussive") + " " + TempDump(a) + "] " + KD(kEnd0, kEnd1));
            Kit kBeg0 = Now(); if (ok) BeginAndPump(ctx); Kit kBeg1 = Now();
            R.Ok(ok && ctx.Active == 1 && a.KwValue("concussive") == 0 && TempCount(a) == 0 && a.Attack == 2 && a.Armor == 0 && a.Health == 5 && NoExec(kBeg0, kBeg1), "POS.synth.untilEnemyTurnStart.bt3.expiresAtEnemyTurnBegin.concussive0.temps0.countersFrozen", "active=" + ctx.Active + " a[" + CoreStats(a) + " conc=" + a.KwValue("concussive") + " " + TempDump(a) + "] " + KD(kBeg0, kBeg1));
        }
        // ④ bt3 休眠 doNotStack=1：EOT stealth 生效（只入日志不改语义）；旧 BuffOthers2 仍拒；dns0/dns1 两次永久 blast 结果逐格相同（原版 case3 不读 +0x75）。
        {
            ResetMine(); var ctx = Ctx(pool, SeedBase + 12); var a = Place(ctx, 0, 0, Troop("B568_SYN_DNS1", 2, 5, 1));
            var b = Bt3(70, 0); b.doNotStack = 1; b.untilEndOfTurn = 1; var tc = TcWith("B568_SYN_DNS1", b); string why; var s = Snap(tc, out why);
            string oldWhy = null; var oldSnap = RuleCore.BuffOthersBulkDecodeSnapshotForTest(tc, out oldWhy);
            int ev0 = ctx.Events.Count; Kit k0 = Now(); int fired;
            bool ok = RuleCore.BuffOthers3TryExecuteForTest(ctx, 0, Tactic(tc.id, tc.name), tc, a, out fired); Kit k1 = Now();
            bool on = s != null && s.TraitKey[0] == "stealth" && s.Expiry[0] == Eot && s.DoNotStack[0] == 0
                && oldSnap == null && oldWhy != null && oldWhy.IndexOf("夹带旗标", StringComparison.Ordinal) >= 0
                && ok && fired == 1 && a.KwValue("stealth") == 1 && TempCount(a) == 1 && HasTemp(a, true, "stealth", 1, 0, false, false, "B476|" + tc.id) && CountLog(ctx, ev0, "doNotStack=1(bt3休眠") >= 2 && ExecDeltaN(k0, k1, 1, 1, 1, 0, 0, 1);
            R.Ok(on, "POS.synth.bt3.doNotStack1.dormantOnlyEOTstealthApplied.logged.oldBuff2StillRejects", "s=" + (s != null ? ("key=" + s.TraitKey[0] + " exp=" + s.Expiry[0]) : "null:" + why) + " oldWhy=" + oldWhy + " fired=" + fired + " a[" + CoreStats(a) + " stealth=" + a.KwValue("stealth") + " " + TempDump(a) + "] " + KD(k0, k1));
        }
        {
            int[] results = new int[2]; int[] temps = new int[2];
            for (int di = 0; di < 2; di++)
            {
                ResetMine(); var ctx = Ctx(pool, SeedBase + 14 + di); var a = Place(ctx, 0, 0, Troop("B568_SYN_DNSM" + di, 2, 5, 1));
                var b = Bt3(350, 1); b.doNotStack = di; var tc = TcWith("B568_SYN_DNSM" + di, b); tc.abilities[0].logic[0].targetCriteria.maxTargets = 1; string why; var s = Snap(tc, out why);
                int f1, f2; bool ok1 = RuleCore.BuffOthers3TryExecuteForTest(ctx, 0, Tactic(tc.id, tc.name), tc, a, out f1); bool ok2 = RuleCore.BuffOthers3TryExecuteForTest(ctx, 0, Tactic(tc.id, tc.name), tc, a, out f2);
                results[di] = (s != null && ok1 && ok2) ? a.KwValue("blast") : -999; temps[di] = TempCount(a);
            }
            R.Ok(results[0] == results[1] && results[0] >= 1 && temps[0] == 0 && temps[1] == 0, "POS.synth.bt3.doNotStack0vs1.permanentBlastCastTwice.sameMergedOutcome.flagIgnoredByCase3", "dns0=" + results[0] + " dns1=" + results[1] + " temps=" + temps[0] + "/" + temps[1]);
        }
        // ⑤ trait 扩展映射（仅本帧）：40 fast / 990 sniper / 1280 sentry(tv1)；共享原语旧映射仍拒（BuffOthers2 对三值均「未映射」）。
        {
            int[] traits = { 40, 990, 1280 }; int[] vals = { 0, 0, 1 }; string[] keys = { "fast", "sniper", "sentry" };
            for (int i = 0; i < traits.Length; i++)
            {
                ResetMine(); var ctx = Ctx(pool, SeedBase + 20 + i); var a = Place(ctx, 0, 0, Troop("B568_SYN_TR" + traits[i], 2, 5, 1));
                var tc = TcWith("B568_SYN_TR" + traits[i], Bt3(traits[i], vals[i])); string why; var s = Snap(tc, out why);
                string oldWhy = null; var oldSnap = RuleCore.BuffOthersBulkDecodeSnapshotForTest(tc, out oldWhy);
                int ri0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int fired;
                bool ok = RuleCore.BuffOthers3TryExecuteForTest(ctx, 0, Tactic(tc.id, tc.name), tc, a, out fired); Kit k1 = Now();
                bool on = s != null && s.TraitNumber[0] == traits[i] && s.TraitKey[0] == keys[i] && s.TraitValue[0] == vals[i] && s.Expiry[0] == Perm
                    && oldSnap == null && oldWhy != null && oldWhy.IndexOf("未映射", StringComparison.Ordinal) >= 0
                    && ok && fired == 1 && a.KwValue(keys[i]) == 1  // 纯存在词内部层数1；sentry tv1 层数1
                    && a.Attack == 2 && a.RangedAttack == 1 && a.Armor == 0 && a.Health == 5 && a.MaxHealth == 5 && TempCount(a) == 0 && ctx.RandomNumbersIndex == ri0 && ExecDeltaN(k0, k1, 1, 1, 1, 0, 0, 1);
                R.Ok(on, "POS.synth.traitMap." + traits[i] + "." + keys[i] + ".tv" + vals[i] + ".permanentKwValue1.oldBuff2StillUnmapped", "s=" + (s != null ? ("key=" + s.TraitKey[0] + " tv=" + s.TraitValue[0] + " exp=" + s.Expiry[0]) : "null:" + why) + " oldWhy=" + oldWhy + " fired=" + fired + " a[" + CoreStats(a) + " " + keys[i] + "=" + a.KwValue(keys[i]) + " " + TempDump(a) + "] rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " " + KD(k0, k1));
            }
            // sentry 数值词可读 tv=2（永久，KwValue=2）
            ResetMine(); var ctx2 = Ctx(pool, SeedBase + 24); var u2 = Place(ctx2, 0, 0, Troop("B568_SYN_SENTRY2", 2, 5, 1));
            var tc2 = TcWith("B568_SYN_SENTRY2", Bt3(1280, 2)); string why2; var s2 = Snap(tc2, out why2); int fired2;
            bool okS2 = RuleCore.BuffOthers3TryExecuteForTest(ctx2, 0, Tactic(tc2.id, tc2.name), tc2, u2, out fired2);
            R.Ok(s2 != null && s2.TraitKey[0] == "sentry" && s2.TraitValue[0] == 2 && okS2 && fired2 == 1 && u2.KwValue("sentry") == 2 && TempCount(u2) == 0, "POS.synth.traitMap.1280.sentry.tv2.valued.permanentKwValue2.fired1", "s=" + (s2 != null ? ("key=" + s2.TraitKey[0] + " tv=" + s2.TraitValue[0]) : "null:" + why2) + " sentry=" + u2.KwValue("sentry") + " fired=" + fired2);
        }
        // ⑥ 旧两档不变：bt1 EOT melee+1 仍 UntilOpponentNextTurn=false（不因第三档加入串位）。
        {
            ResetMine(); var ctx = Ctx(pool, SeedBase + 26); var a = Place(ctx, 0, 0, Troop("B568_SYN_OLDEOT", 2, 5, 1));
            var b = Bt1(1, 0, 0, 0); b.untilEndOfTurn = 1; var tc = TcWith("B568_SYN_OLDEOT", b); tc.abilities[0].logic[0].targetCriteria.maxTargets = 1; string why; var s = Snap(tc, out why); int fired;
            bool ok = RuleCore.BuffOthers3TryExecuteForTest(ctx, 0, Tactic(tc.id, tc.name), tc, a, out fired);
            R.Ok(s != null && s.Expiry[0] == Eot && ok && fired == 1 && a.Attack == 3 && TempCount(a) == 1 && HasTemp(a, false, "attack", 1, 0, false, false, "atombob3:" + tc.id + "#1"), "POS.regress.bt1EOT.oldTwoModesUnchanged.untilMyNextFalse.untilOppNextFalse", "s=" + (s != null ? ("exp=" + s.Expiry[0]) : "null:" + why) + " a[" + CoreStats(a) + " " + TempDump(a) + "]");
        }
        ResetMine();
    }

    // ==================================================================================================
    //  NEG：合成 truth 逐格负例（纯解码零计数零 Drift；半合法整卡零状态零 RNG）
    // ==================================================================================================
    static void SectionNeg(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine(); Kit k0 = Now();
        // 时限（bt1）
        { var b = Bt1(1, 0, 0, 0); b.untilEndOfTurn = 1; b.untilEnemyTurnStart = 1; Reject(R, "NEG.bt1.expiry.EOT+UETS.bothSet.rejected", TcWith("B568_N_EX1", b), "同时置位"); }
        { var b = Bt1(1, 0, 0, 0); b.untilPlayerTurnStart = 1; b.untilEnemyTurnStart = 1; Reject(R, "NEG.bt1.expiry.PTS+UETS.bothSet.rejected", TcWith("B568_N_EX2", b), "同时置位"); }
        { var b = Bt1(1, 0, 0, 0); b.untilEndOfTurn = 1; b.untilPlayerTurnStart = 1; Reject(R, "NEG.bt1.expiry.EOT+PTS.bothSet.rejected", TcWith("B568_N_EX3", b), "同时置位"); }
        { var b = Bt1(1, 0, 0, 0); b.untilEnemyTurnStart = 2; Reject(R, "NEG.bt1.expiry.UETS=2.outOfBool.rejected", TcWith("B568_N_EX4", b), "untilEnemyTurnStart=2"); }
        { var b = Bt1(1, 0, 0, 0); b.untilEnemyTurnStart = -1; Reject(R, "NEG.bt1.expiry.UETS=-1.outOfBool.rejected", TcWith("B568_N_EX5", b), "untilEnemyTurnStart=-1"); }
        { var b = Bt1(1, 0, 0, 0); b.untilEnemyTurnStart = 1; b.untilNextAttack = 1; Reject(R, "NEG.bt1.expiry.UETS+untilNextAttack.rejected", TcWith("B568_N_EX6", b), "untilNextAttack"); }
        { var b = Bt1(1, 0, 0, 0); b.untilEnemyTurnStart = 1; b.untilFollowingPlayerTurnStart = 1; Reject(R, "NEG.bt1.expiry.UETS+untilFollowing.rejected", TcWith("B568_N_EX7", b), "untilFollowingPlayerTurnStart"); }
        // 时限（bt3）
        { var b = Bt3(70, 0); b.untilEndOfTurn = 1; b.untilEnemyTurnStart = 1; Reject(R, "NEG.bt3.expiry.EOT+UETS.bothSet.rejected", TcWith("B568_N_EX8", b), "同时置位"); }
        { var b = Bt3(70, 0); b.untilEnemyTurnStart = 2; Reject(R, "NEG.bt3.expiry.UETS=2.outOfBool.rejected", TcWith("B568_N_EX9", b), "untilEnemyTurnStart=2"); }
        { var b = Bt3(70, 0); b.untilEnemyTurnStart = 1; b.untilNextAttack = 1; Reject(R, "NEG.bt3.expiry.UETS+untilNextAttack.rejected", TcWith("B568_N_EX10", b), "untilNextAttack"); }
        // bt3 休眠 doNotStack 边界
        { var b = Bt3(70, 0); b.doNotStack = 2; Reject(R, "NEG.bt3.doNotStack2.outOfBool.rejected", TcWith("B568_N_DNS2", b), "doNotStack=2"); }
        { var b = Bt3(70, 0); b.doNotStack = -1; Reject(R, "NEG.bt3.doNotStackNeg1.outOfBool.rejected", TcWith("B568_N_DNSN", b), "doNotStack=-1"); }
        { var b = Bt3(70, 0); b.doNotStack = 1; b.permanentBuff = 1; Reject(R, "NEG.bt3.doNotStack1.plusPermanentBuff.rejected", TcWith("B568_N_DNSP", b), "夹带旗标"); }
        { var b = Bt3(70, 0); b.doNotStack = 1; b.effectText = "X"; Reject(R, "NEG.bt3.doNotStack1.plusEffectText.rejected", TcWith("B568_N_DNST", b), "夹带旗标"); }
        { var b = Bt3(70, 0); b.doNotStack = 1; b.enchantment = new CardAbilitiesTruth.PPtrDto { m_PathID = 123456789 }; Reject(R, "NEG.bt3.doNotStack1.plusEnchantment.rejected", TcWith("B568_N_DNSE", b), "夹带旗标"); }
        { var b = Bt3(70, 0); b.doNotStack = 1; b.extrinsic = 1; Reject(R, "NEG.bt3.doNotStack1.plusExtrinsic.rejected", TcWith("B568_N_DNSX", b), "夹带旗标"); }
        { var b = Bt3(70, 0); b.doNotStack = 1; b.randomValueChange = 5; Reject(R, "NEG.bt3.doNotStack1.plusRandomValueChange.rejected", TcWith("B568_N_DNSR", b), "夹带 cost/random"); }
        // bt3 fm 仍只恒等（不硬吞：原版是重复施加次数，合并/层数随 trait 类而异，无真卡）
        { var lg = Row(30, 30, Bt3(930, 0)); lg.furtherMultiplier = 2; Reject(R, "NEG.bt3.fm2.stillRejectedNotGuessed", Tc("B568_N_FM2", lg), "furtherMultiplier=2"); }
        { var lg = Row(30, 30, Bt3(930, 0)); lg.furtherMultiplier = -1; Reject(R, "NEG.bt3.fmNeg1.stillRejected", Tc("B568_N_FMN", lg), "furtherMultiplier=-1"); }
        { var lg = Row(30, 30, Bt3(1280, 1)); lg.furtherMultiplier = 2; lg.buff.doNotStack = 1; Reject(R, "NEG.bt3.sentry.dns1.fm2.stillRejected", Tc("B568_N_FM2S", lg), "furtherMultiplier=2"); }
        // bt1 既有边界仍拒：负增量 / 动态 vo / 全零 / chance 等
        { Reject(R, "NEG.bt1.negativeMelee.stillRejected", TcWith("B568_N_B1N", Bt1(-1, 0, 0, 0)), "负增量"); }
        { var b = Bt1(1, 0, 0, 0); b.meleeAttackValueOptions = 201; Reject(R, "NEG.bt1.dynamicVo201.stillRejected", TcWith("B568_N_B1V", b), "动态取值选项"); }
        { Reject(R, "NEG.bt1.allZero.stillRejected", TcWith("B568_N_B1Z", Bt1(0, 0, 0, 0)), "全零增量"); }
        { var lg = Row(30, 30, Bt1(1, 0, 0, 0)); lg.multiplier = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeMinions = 1 }; Reject(R, "NEG.multiplierDynamic.stillRejected", Tc("B568_N_MULT", lg), "multiplier 非严格中性"); }
        // bt3 其它激活修饰仍拒（Might of Heroes 的 randomValueChange=5 形态仍被挡）
        { var b = Bt3(80, 0); b.randomValueChange = 5; Reject(R, "NEG.bt3.randomValueChange5.stillRejected", TcWith("B568_N_TRND", b), "夹带 cost/random"); }
        { var b = Bt3(80, 0); b.healthValueOptions = 90; b.healthChange = 2; Reject(R, "NEG.bt3.permanentBuffFlag.stillRejected", TcWith("B568_N_TPERM", new CardAbilitiesTruth.BuffDto { buffType = BT3, trait = 80, permanentBuff = 1 }), "夹带旗标"); }
        // trait 映射域边界
        { Reject(R, "NEG.trait.sentry1280.tv0.valuedNeedsPositive.rejected", TcWith("B568_N_S0", Bt3(1280, 0)), "数值词 sentry(1280) traitValue=0≤0"); }
        { Reject(R, "NEG.trait.sentry1280.tvNeg1.rejected", TcWith("B568_N_SN", Bt3(1280, -1)), "≤0"); }
        { Reject(R, "NEG.trait.sniper990.tv1.presenceNeedsZero.rejected", TcWith("B568_N_SN1", Bt3(990, 1)), "纯存在词 sniper(990) traitValue=1≠0"); }
        { Reject(R, "NEG.trait.fast40.tv1.presenceNeedsZero.rejected", TcWith("B568_N_FA1", Bt3(40, 1)), "纯存在词 fast(40) traitValue=1≠0"); }
        { Reject(R, "NEG.trait.unknown999.stillUnmapped.rejected", TcWith("B568_N_T999", Bt3(999, 1)), "未映射"); }
        { Reject(R, "NEG.trait.regeneration1030.notInThisMap.stillUnmapped.rejected", TcWith("B568_N_T1030", Bt3(1030, 1)), "未映射"); }
        R.Ok(PureZero(k0, Now()), "NEG.allPureDecode.rejects.zeroOwnCounters.zeroDrift.otherOwnersUntouched", KD(k0, Now()));

        // 半合法整卡：row0 合法 bt1、row1 UETS=2 非法 ⇒ 整卡拒，row0 不施加；真 ctx 零状态零 RNG 零计数。
        {
            ResetMine(); var ctx = Ctx(pool, SeedBase + 70); var u = Place(ctx, 0, 0, Troop("B568_N_HALF", 2, 5, 1));
            var bad = Bt1(1, 0, 0, 0); bad.untilEnemyTurnStart = 2; var tc = Tc("B568_N_HALF", Row(30, 30, Bt1(2, 0, 0, 0)), Row(30, 30, bad));
            string why; var s = Snap(tc, out why); Kit a0 = Now(); int fired; int ri0 = ctx.RandomNumbersIndex;
            bool ex = RuleCore.BuffOthers3TryExecuteForTest(ctx, 0, Tactic(tc.id, tc.name), tc, u, out fired);
            R.Ok(s == null && why != null && why.IndexOf("untilEnemyTurnStart=2", StringComparison.Ordinal) >= 0 && !ex && fired == 0 && u.Attack == 2 && u.Armor == 0 && u.Health == 5 && TempCount(u) == 0 && ctx.RandomNumbersIndex == ri0 && PureZero(a0, Now()),
                "NEG.halfValid.row0bt1ok.row1UETS2invalid.wholeCardRejected.row0NotApplied.zeroCounters.zeroState.zeroRng", "s=" + (s != null) + " why=" + why + " ex=" + ex + " fired=" + fired + " " + CoreStats(u) + " rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " " + KD(a0, Now()));
        }
        // 半合法整卡2：row0 合法 bt3 fast(40)，row1 未映射 1030 ⇒ 整卡拒，row0 不施加 fast。
        {
            ResetMine(); var ctx = Ctx(pool, SeedBase + 71); var u = Place(ctx, 0, 0, Troop("B568_N_HALF2", 2, 5, 1));
            var tc = Tc("B568_N_HALF2", Row(30, 30, Bt3(40, 0)), Row(30, 30, Bt3(1030, 1)));
            string why; var s = Snap(tc, out why); Kit a0 = Now(); int fired; int ri0 = ctx.RandomNumbersIndex;
            bool ex = RuleCore.BuffOthers3TryExecuteForTest(ctx, 0, Tactic(tc.id, tc.name), tc, u, out fired);
            R.Ok(s == null && why != null && why.IndexOf("未映射", StringComparison.Ordinal) >= 0 && !ex && fired == 0 && u.KwValue("fast") == 0 && u.Attack == 2 && u.Health == 5 && TempCount(u) == 0 && ctx.RandomNumbersIndex == ri0 && PureZero(a0, Now()),
                "NEG.halfValid.row0trait40ok.row1trait1030unmapped.wholeCardRejected.row0NotApplied.fast0.zeroCounters.zeroState.zeroRng", "s=" + (s != null) + " why=" + why + " ex=" + ex + " fired=" + fired + " " + CoreStats(u) + " fast=" + u.KwValue("fast") + " rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " " + KD(a0, Now()));
        }
        ResetMine();
    }

    // ==================================================================================================
    //  DRIFT：真卡真 runtime 上突变 truth 的引用表/时限/休眠旗标/映射 ⇒ 本帧独立 Drift+1（去重）、零执行；恢复后投影/解码恢复
    // ==================================================================================================
    static void SectionDrift(OwnerAssertReporter R, List<CardDef> pool)
    {
        HardReset();
        // ① Wreckin Ball truth filterSpecificCards[0] 变异：解码仍过（形状不再按非空拒），运行期投影逐项实算报错；本帧 Drift+1；还原恢复。
        {
            var c = Get(pool, IdWreckin); var tc = CardAbilitiesTruth.Find(IdWreckin); string pw0; string ok0 = RuleCore.BuffOthers3RuntimeProbeForTest(c, tc, out pw0);
            R.Ok(ok0 == null && pw0 == null, "DRIFT.runtime.liveWreckinBall.baselineProjectionOk", "rw=" + (ok0 ?? "null") + " planWhy=" + (pw0 ?? "null"));
            var arr = tc.abilities[0].logic[1].targetCriteria.filterSpecificCards; string old = arr[0];
            Kit k0 = Now(); string rw = null; string pw1 = null;
            try { arr[0] = "GOF999"; rw = RuleCore.BuffOthers3RuntimeProbeForTest(c, tc, out pw1); } finally { arr[0] = old; }
            Kit k1 = Now(); string pw2; string okAfter = RuleCore.BuffOthers3RuntimeProbeForTest(c, tc, out pw2); Kit k2 = Now();
            R.Ok(rw != null && pw1 == null && rw.IndexOf("filterSpecificCards[0]=GOF2≠truth GOF999", StringComparison.Ordinal) >= 0 && k1.MDrift - k0.MDrift == 1 && NoExec(k0, k1),
                "DRIFT.runtime.liveWreckinBall.truthFilterItemMutated.decodesButProjectionMismatch.ownDrift+1.zeroExec", "rw=" + (rw ?? "null") + " planWhy=" + (pw1 ?? "null") + " " + KD(k0, k1));
            R.Ok(okAfter == null && pw2 == null && k2.MDrift == k1.MDrift && NoExec(k1, k2), "DRIFT.runtime.liveWreckinBall.restored.itemProjectionOkAgain.driftFrozen", "rw=" + (okAfter ?? "null") + " " + KD(k1, k2));
            // 同卡同因去重：再次同一变异，Drift 不增。
            Kit kd0 = Now(); string rwDup = null; string pwDup = null;
            try { arr[0] = "GOF999"; rwDup = RuleCore.BuffOthers3RuntimeProbeForTest(c, tc, out pwDup); } finally { arr[0] = old; }
            Kit kd1 = Now();
            R.Ok(rwDup != null && string.Equals(rw, rwDup, StringComparison.Ordinal) && kd1.MDrift == kd0.MDrift && NoExec(kd0, kd1), "DRIFT.runtime.liveWreckinBall.sameCauseAgain.deduped.driftNotRaisedTwice", "rw=" + (rwDup ?? "null") + " " + KD(kd0, kd1));
        }
        // ② Wreckin Ball truth filterSpecificCards 缩短为 1 项（运行期 10 项）：长度不符 ⇒ Drift+1；还原恢复。
        {
            var c = Get(pool, IdWreckin); var tc = CardAbilitiesTruth.Find(IdWreckin); var cr = tc.abilities[0].logic[1].targetCriteria; var orig = cr.filterSpecificCards;
            Kit k0 = Now(); string rw = null; string pw = null;
            try { cr.filterSpecificCards = new[] { orig[0] }; rw = RuleCore.BuffOthers3RuntimeProbeForTest(c, tc, out pw); } finally { cr.filterSpecificCards = orig; }
            Kit k1 = Now(); string pwA; string okA = RuleCore.BuffOthers3RuntimeProbeForTest(c, tc, out pwA);
            R.Ok(rw != null && pw == null && rw.IndexOf("filterSpecificCards 长度=10≠truth 1", StringComparison.Ordinal) >= 0 && k1.MDrift - k0.MDrift == 1 && NoExec(k0, k1) && okA == null && pwA == null,
                "DRIFT.runtime.liveWreckinBall.truthFilterLengthMutated.10vs1.ownDrift+1.zeroExec.restoredOk", "rw=" + (rw ?? "null") + " " + KD(k0, k1));
        }
        // ③ More Dakka truth 注入 excludeEnchantments{77}（运行期空）：逐项实算报长度不符 ⇒ Drift+1；还原恢复。
        {
            var c = Get(pool, IdMoreDakka); var tc = CardAbilitiesTruth.Find(IdMoreDakka); var cr = tc.abilities[0].logic[1].targetCriteria; var orig = cr.excludeEnchantments;
            string pw0; string ok0 = RuleCore.BuffOthers3RuntimeProbeForTest(c, tc, out pw0);
            Kit k0 = Now(); string rw = null; string pw = null;
            try { cr.excludeEnchantments = new[] { 77 }; rw = RuleCore.BuffOthers3RuntimeProbeForTest(c, tc, out pw); } finally { cr.excludeEnchantments = orig; }
            Kit k1 = Now(); string pwA; string okA = RuleCore.BuffOthers3RuntimeProbeForTest(c, tc, out pwA);
            R.Ok(ok0 == null && pw0 == null && rw != null && pw == null && rw.IndexOf("excludeEnchantments 运行期=0项≠truth 1项", StringComparison.Ordinal) >= 0 && k1.MDrift - k0.MDrift == 1 && NoExec(k0, k1) && okA == null && pwA == null,
                "DRIFT.runtime.liveMoreDakka.truthExcludeEnchantmentsInjected.runtimeEmptyMismatch.ownDrift+1.zeroExec.restoredOk", "rw=" + (rw ?? "null") + " " + KD(k0, k1));
        }
        // ④ 真 truth 时限变异（纯解码）：Worst Temper lg2 untilEnemyTurnStart 1→2 拒；Master of Battle dns 1→2 / traitValue 1→0 拒；恢复后接受。全程零计数零 Drift。
        {
            HardReset(); int hits = 0; string why = null; Kit k0 = Now();
            var tcW = CardAbilitiesTruth.Find(IdWorstTemper); var bW = tcW.abilities[0].logic[2].buff; int e0 = bW.untilEnemyTurnStart;
            try { bW.untilEnemyTurnStart = 2; var s0 = Snap(tcW, out why); if (s0 == null && why != null && why.IndexOf("untilEnemyTurnStart=2", StringComparison.Ordinal) >= 0) hits++; } finally { bW.untilEnemyTurnStart = e0; }
            var backW = Snap(tcW, out why);
            R.Ok(hits == 1 && backW != null && backW.Expiry[2] == Uets && backW.RowCount == 3, "DRIFT.truth.WorstTemper.logic2.UETS1to2.rejected.restoredAccepted", "hits=" + hits + " why=" + why + " back=" + (backW != null));
            var tcM = CardAbilitiesTruth.Find(IdMasterOfBattle); var bM = tcM.abilities[0].logic[0].buff; int d0 = bM.doNotStack;
            try { bM.doNotStack = 2; var s1 = Snap(tcM, out why); if (s1 == null && why != null && why.IndexOf("doNotStack=2", StringComparison.Ordinal) >= 0) hits++; } finally { bM.doNotStack = d0; }
            var backM = Snap(tcM, out why);
            R.Ok(hits == 2 && backM != null && backM.TraitKey[0] == "sentry" && backM.TraitValue[0] == 1, "DRIFT.truth.MasterOfBattle.dns1to2.rejected.restoredAccepted", "hits=" + hits + " why=" + why + " back=" + (backM != null));
            int tv0 = bM.traitValue; try { bM.traitValue = 0; var s2 = Snap(tcM, out why); if (s2 == null && why != null && why.IndexOf("数值词 sentry(1280) traitValue=0", StringComparison.Ordinal) >= 0) hits++; } finally { bM.traitValue = tv0; }
            var backM2 = Snap(tcM, out why);
            R.Ok(hits == 3 && backM2 != null && backM2.TraitValue[0] == 1, "DRIFT.truth.MasterOfBattle.sentryTraitValue1to0.rejected.restoredAccepted", "hits=" + hits + " why=" + why + " back=" + (backM2 != null));
            R.Ok(hits == 3 && PureZero(k0, Now()) && MDrift == 0, "DRIFT.truth.allMutationsPure.zeroOwnCountersZeroDrift", KD(k0, Now()));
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
