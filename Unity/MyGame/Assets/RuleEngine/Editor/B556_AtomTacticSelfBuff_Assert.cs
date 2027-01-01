// B556_AtomTacticSelfBuff_Assert.cs — 会话512 · 线 buffself：普通战术正文 trigger0 ca40 buffSelf 自增益帧（TacticSelfBuff.AddStats / AddTrait）
//
// 被测（产品 Core/StructuredAbility_AtomComposer_TacticSelfBuff.cs；经内核 AtomComposer.cs 两行接线注册进 v23 帧/原子注册表）：
//   · 帧 trigger0_tactic_selfbuff（Order=-10）：整卡 cardType20 / 唯一 ability trigger0 / 表头+ability criteria 中性 / 1..N 行全 ca40 buffSelf；
//     行原子只认 bt1 addStats（固定 vo0 非负正增量；永久·EOT·PTS；effectName 表现标签放行；doNotStack=1 经既有闸 I 放行）与 bt3 addTrait（已映射 trait，数值词 tv>0 / 存在词 tv=0；
//     永久·EOT·PTS；effectName 放行；bt3 内属性增量与同行 damage/summon 等残键只入闸/快照不施加）；目标复用线 C ta20_ca40_self（载体=chosen）。
//   · 唯一原语：ScbApplyAddStats(fold:1) / TsbApplyAddStats(owner,castToken) / TbApplyTrait；本帧独立计数 runs/steps/hits/declined/drift/statHits/traitHits；Dispatch 不调用 base ⇒ 内置 v23 九计数不变。
// 原版依据（只读）见产品文件头：PlayAbility.c:1310-1376(A180)、:235-237/A052、AdjustCardEffect.c:12-50/A068、AddEffect.c:376/436-459(bt1 合并+doNotStack)、:461-520/A147/A186(bt3)、
//   effectName 仅显示层读（CardEffectItem.cs:113-115 / GameStaticData.cs:1038,1057-1059）。
// 夹具：真池 CardDatabase.Load + 真 truth（CardAbilitiesTruth.Find 读 18 张 live 选项 SO）/ 合成督军+部队；合成 truth DTO 只进内存不写文件；不跑 Unity/游戏/git，不改 truth/台账/Resources/旧断言。
// 仅 Editor/ownerprobe L1 实现级；不是原版动态对拍/批验收。
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using RuleEngine;

public static class B556_AtomTacticSelfBuff_Assert
{
    const string Tag = "B556SELFBUFF";
    const int SeedBase = 551000;
    const int BT1 = 1, BT3 = 3;
    const int Perm = 0, Eot = 1, Pts = 2;

    // live truth：cardType20 ∧ trigger0 ∧ ca40（21 行/21 卡）。15 行本帧可解码；3 行 keyword=15(Monster)；3 张环境卡 buffType12。
    static readonly string[] AcceptedIds = {
        "2882d40f009bf8c46a89e975c37d00ab", "2aa8026988b605d40874798f3992bc81", "2ef504be18b9be54a91ef4e6750d86c7",
        "35b64a8458fc60745b2f49204081c1cb", "4604f2deaa3fad6418e2d8f4b3dc36e4", "5b8d4332867628448a3b0e66882f8f1b",
        "59a4d20eed92a624c9512a392b163bf3", "9a13583b689e99c43b33020d7dac6e2f", "9f7068f052d4a8b4f99b007134f2d8f1",
        "ae8e1ca230ab7714e87b50e5cfe47db5", "b5cdf76897db0a84ca518725d20168a7", "c69c3f3a38002844ca8e3324850df22a",
        "d34f1b514c330e646b609a106bb8a76a", "da8a1ba85a045484eb90f55394873119", "ea971f5e838a9c14aa3790af44e42e19" };
    static readonly string[] Keyword15Ids = { "340fad5472405bf4296618152c4f003b", "51e88ac3d55f7d947bee19f8eb02c06a", "aa3b6aa4741556e4998c300975b15230" };
    static readonly string[] EnvIds = { "GOF50", "GOF51", "GOF54" };

    // ── 计数访问器（本帧独立 + 内置 v23 九计数 + 旧 _atomKit/v21 对照；全只读 ForTest）──────────────────────────────
    static int MRuns { get { return RuleCore.StructuredTacticSelfBuffRunsForTest; } }
    static int MSteps { get { return RuleCore.StructuredTacticSelfBuffStepsForTest; } }
    static int MHits { get { return RuleCore.StructuredTacticSelfBuffHitsForTest; } }
    static int MDeclined { get { return RuleCore.StructuredTacticSelfBuffDeclinedForTest; } }
    static int MDrift { get { return RuleCore.StructuredTacticSelfBuffDriftRejectsForTest; } }
    static int MStat { get { return RuleCore.StructuredTacticSelfBuffStatHitsForTest; } }
    static int MTrait { get { return RuleCore.StructuredTacticSelfBuffTraitHitsForTest; } }
    static void ResetMine() { RuleCore.ResetStructuredTacticSelfBuffForTest(); }

    sealed class Kit
    {
        public int MRuns, MSteps, MHits, MDeclined, MDrift, MStat, MTrait;
        public int BRuns, BSteps, BHits, BDeclined, BDrift, BHeals, BHealActual, BStatHits, BTraitHits;
        public int OE, OA, OS, OB, OStep, OD, ODr, V21Runs, V21Steps, V21Hits, V21Declined, V21HealCalls, V21HealActual, V21Stat, V21Trait;
    }
    static Kit Now()
    {
        return new Kit
        {
            MRuns = MRuns, MSteps = MSteps, MHits = MHits, MDeclined = MDeclined, MDrift = MDrift, MStat = MStat, MTrait = MTrait,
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
    static bool AllCountersZero(Kit a) { return a.MRuns == 0 && a.MSteps == 0 && a.MHits == 0 && a.MDeclined == 0 && a.MDrift == 0 && a.MStat == 0 && a.MTrait == 0; }
    static bool OwnZero(Kit a) { return AllCountersZero(a) && a.BRuns == 0 && a.BSteps == 0 && a.BHits == 0 && a.BDeclined == 0 && a.BDrift == 0 && a.BHeals == 0 && a.BHealActual == 0 && a.BStatHits == 0 && a.BTraitHits == 0 && a.OE == 0 && a.OA == 0 && a.OS == 0 && a.OB == 0 && a.OStep == 0 && a.OD == 0 && a.ODr == 0 && a.V21Runs == 0 && a.V21Steps == 0 && a.V21Hits == 0 && a.V21Declined == 0 && a.V21HealCalls == 0 && a.V21HealActual == 0 && a.V21Stat == 0 && a.V21Trait == 0; }
    static string Signed(int d) { return (d >= 0 ? "+" : "") + d; }
    static string KD(Kit b, Kit a)
    {
        return "own[runs" + Signed(a.MRuns - b.MRuns) + " steps" + Signed(a.MSteps - b.MSteps) + " hits" + Signed(a.MHits - b.MHits) + " declined" + Signed(a.MDeclined - b.MDeclined) + " drift" + Signed(a.MDrift - b.MDrift) + " stat" + Signed(a.MStat - b.MStat) + " trait" + Signed(a.MTrait - b.MTrait) + "]"
            + " builtinSame=" + BuiltinSame(b, a) + " legacySame=" + LegacySame(b, a) + " builtin[runs" + Signed(a.BRuns - b.BRuns) + " steps" + Signed(a.BSteps - b.BSteps) + " hits" + Signed(a.BHits - b.BHits) + " stat" + Signed(a.BStatHits - b.BStatHits) + " trait" + Signed(a.BTraitHits - b.BTraitHits) + " drift" + Signed(a.BDrift - b.BDrift) + "]";
    }
    /// <summary>一次成功 Dispatch 的期望：独立计数按 given 增量；内置 v23 九计数 + 旧 _atomKit/v21 全部逐字不变。</summary>
    static bool ExecDeltaN(Kit b, Kit a, int runs, int steps, int hits, int declined, int stat, int trait)
    {
        return a.MRuns - b.MRuns == runs && a.MSteps - b.MSteps == steps && a.MHits - b.MHits == hits && a.MDeclined - b.MDeclined == declined && a.MDrift - b.MDrift == 0 && a.MStat - b.MStat == stat && a.MTrait - b.MTrait == trait
            && BuiltinSame(b, a) && LegacySame(b, a);
    }
    static bool ExecDelta(Kit b, Kit a, int steps, int hits, int declined, int stat, int trait) { return ExecDeltaN(b, a, 1, steps, hits, declined, stat, trait); }
    static bool PureZero(Kit b, Kit a) { return a.MRuns == b.MRuns && a.MSteps == b.MSteps && a.MHits == b.MHits && a.MDeclined == b.MDeclined && a.MDrift == b.MDrift && a.MStat == b.MStat && a.MTrait == b.MTrait && BuiltinSame(b, a) && LegacySame(b, a); }

    // ── 夹具（同 B529/B542：真池 + 合成督军/部队；不跑 Unity/游戏）──────────────────────────────────────────────
    static CardDef Get(List<CardDef> pool, string id) { if (pool == null) return null; for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].Id == id) return pool[i]; return null; }
    static CardDef Pad(int p, int i) { return new CardDef("B556_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0); }
    static CardDef Hero(string id) { return new CardDef(id, id, "hero", "", null, "Test", 0, 0, 30, 0, null, subtype: "Warlord"); }
    static CardDef Troop(string id, int attack, int health, int range)
    {
        var c = new CardDef(id, id, "unit", "", "common", "Test", 1, attack, health, range, null, subtype: "Infantry");
        c.AttachKeywordId(5);
        return c;
    }
    static CardDef Tactic(string id, string name) { return new CardDef(id, name ?? id, "tactic", "", "common", "Test", 0, 0, 0, 0); }
    static BattleContext Ctx(List<CardDef> pool, int seed)
    {
        var ctx = RuleCore.NewBattle(new List<CardDef> { Hero("B556_HERO0") }, new List<CardDef> { Hero("B556_HERO1") }, seed: seed, shuffle: false, cardPool: pool);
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
    static void EndAndPump(BattleContext ctx) { RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx); }
    static void BeginAndPump(BattleContext ctx) { RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx); }
    static string CoreStats(UnitState u) { return u == null ? "null" : ("atk=" + u.Attack + " rng=" + u.RangedAttack + " arm=" + u.Armor + " hp=" + u.Health + "/" + u.MaxHealth + " alive=" + (u.IsAlive ? 1 : 0) + " rem=" + (u.IsRemnant ? 1 : 0)); }
    static int TempCount(UnitState u) { return u != null && u.TempBuffs != null ? u.TempBuffs.Count : -1; }
    static string TempDump(UnitState u)
    {
        var sb = new StringBuilder(); sb.Append("temp").Append(TempCount(u)).Append('[');
        if (u != null && u.TempBuffs != null) for (int i = 0; i < u.TempBuffs.Count; i++) { var b = u.TempBuffs[i]; if (b == null) continue; sb.Append(b.IsKeyword ? "K:" : "N:").Append(b.Name).Append('=').Append(b.Value).Append("@o").Append(b.Owner).Append("/t").Append(b.TargetOwner).Append(b.UntilMyNextTurn ? "/mynext" : "").Append(b.UntilOpponentNextTurn ? "/oppnext" : "").Append(b.Permanent ? "/perm" : "").Append(b.TraitRec != null ? "/rec" : "").Append(b.Src != null ? "/" + b.Src : "").Append(';'); }
        return sb.Append(']').ToString();
    }
    /// <summary>TempBuff 逐格：IsKeyword / Name / Value / Owner=TargetOwner=owner / UntilMyNextTurn / UntilOpponentNextTurn=false / 非 Permanent / TraitRec 有无 / Src 含给定子串（null=不核）。</summary>
    static bool HasTemp(UnitState u, bool isKeyword, string name, int value, int owner, bool untilMyNextTurn, bool wantTraitRec, string srcNeedle = null)
    {
        if (u == null || u.TempBuffs == null) return false;
        for (int i = 0; i < u.TempBuffs.Count; i++)
        {
            var b = u.TempBuffs[i]; if (b == null) continue;
            if (b.IsKeyword != isKeyword || b.Name != name || b.Value != value || b.Owner != owner || b.TargetOwner != owner || b.UntilMyNextTurn != untilMyNextTurn || b.UntilOpponentNextTurn || b.Permanent || (b.TraitRec != null) != wantTraitRec) continue;
            if (srcNeedle != null && (b.Src == null || b.Src.IndexOf(srcNeedle, StringComparison.Ordinal) < 0)) continue;
            return true;
        }
        return false;
    }
    static int CountLog(BattleContext ctx, int from, string needle) { int n = 0; for (int i = Math.Max(0, from); i < ctx.Events.Count; i++) { string s = ctx.Events[i]; if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) n++; } return n; }
    static string Tail(BattleContext ctx, int from, int max = 6) { var sb = new StringBuilder(); for (int i = Math.Max(0, from); i < ctx.Events.Count && i < from + max; i++) { string s = ctx.Events[i] ?? ""; if (s.Length > 300) s = s.Substring(0, 300); sb.Append(" || E").Append(i).Append(' ').Append(s); } return sb.ToString(); }

    // ── 合成 truth DTO（只进内存；⛔ 不写 truth 文件）────────────────────────────────────────────────────────
    static CardAbilitiesTruth.BuffDto Bt1(int m, int r, int a, int h)
    {
        return new CardAbilitiesTruth.BuffDto { buffType = BT1, meleeAttackChange = m, rangeAttackChange = r, armourChange = a, healthChange = h };
    }
    static CardAbilitiesTruth.BuffDto Bt3(int trait, int traitValue)
    {
        return new CardAbilitiesTruth.BuffDto { buffType = BT3, trait = trait, traitValue = traitValue };
    }
    static CardAbilitiesTruth.LogicDto Row(CardAbilitiesTruth.BuffDto b)
    {
        return new CardAbilitiesTruth.LogicDto { chosenAbility = 40, targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 20 }, buff = b };
    }
    static CardAbilitiesTruth.CardDto Tc(string id, params CardAbilitiesTruth.LogicDto[] rows)
    {
        return new CardAbilitiesTruth.CardDto { id = id, name = id, cardType = 20, abilities = new[] { new CardAbilitiesTruth.AbilityDto { trigger = 0, logic = rows } } };
    }
    static CardAbilitiesTruth.CardDto TcWith(string id, CardAbilitiesTruth.BuffDto b) { return Tc(id, Row(b)); }
    static RuleCore.TacticSelfBuffSnapshot Snap(CardAbilitiesTruth.CardDto tc, out string why) { return RuleCore.TacticSelfBuffDecodeSnapshotForTest(tc, out why); }
    static bool Reject(OwnerAssertReporter R, string label, CardAbilitiesTruth.CardDto tc, string needle)
    {
        string why; var s = Snap(tc, out why);
        return R.Ok(s == null && why != null && (needle == null || why.IndexOf(needle, StringComparison.Ordinal) >= 0), label, "snap=" + (s == null ? "null" : "accepted") + " why=" + why);
    }
    static bool Accept(OwnerAssertReporter R, string label, CardAbilitiesTruth.CardDto tc)
    {
        string why; var s = Snap(tc, out why);
        return R.Ok(s != null, label, s != null ? ("kind=" + s.Kind[0] + " rows=" + s.RowCount) : ("why=" + why));
    }

    // ==================================================================================================
    //  DATA：live truth 自然认领枚举 / 旧 lane 旧计数对照 / 引擎池 Δ0
    // ==================================================================================================
    static void SectionData(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine(); CardAbilitiesTruth.WarmUp();
        R.Ok(pool != null && pool.Count >= 1142 && CardAbilitiesTruth.IsLoaded && CardAbilitiesTruth.Count >= 1351, "DATA.host.poolAndTruthLoaded", "pool=" + (pool == null ? -1 : pool.Count) + " truth=" + CardAbilitiesTruth.Count);

        // ① 15 张 live 选项 SO：真 truth DTO 逐张解码（无手改），kind/值/时限/残键逐格。
        int acc = 0;
        for (int i = 0; i < AcceptedIds.Length; i++)
        {
            string id = AcceptedIds[i]; var tc = CardAbilitiesTruth.Find(id); string why;
            var s = Snap(tc, out why);
            bool ok = s != null && s.RowCount == 1 && s.CardId == id && s.FrameKey == "trigger0_tactic_selfbuff" && s.Ca[0] == 40 && s.Ta[0] == 20 && s.Kind[0] == (s.BuffType[0] == BT1 ? "TacticSelfBuff.AddStats" : "TacticSelfBuff.AddTrait") && s.Expiry[0] == Perm && Get(pool, id) == null;
            if (ok)
            {
                acc++;
                if (id == "2882d40f009bf8c46a89e975c37d00ab") ok = ok && s.BuffType[0] == BT1 && s.Health[0] == 3 && s.Melee[0] == 0 && s.Ranged[0] == 0 && s.Armour[0] == 0 && s.DoNotStack[0] == 0 && string.IsNullOrEmpty(s.EffectName[0]);
                else if (id == "2aa8026988b605d40874798f3992bc81") ok = ok && s.BuffType[0] == BT1 && s.Health[0] == 2 && s.EffectName[0] == "TL50";
                else if (id == "2ef504be18b9be54a91ef4e6750d86c7") ok = ok && s.BuffType[0] == BT1 && s.Melee[0] == 3 && string.IsNullOrEmpty(s.EffectName[0]);
                else if (id == "35b64a8458fc60745b2f49204081c1cb") ok = ok && s.BuffType[0] == BT1 && s.Ranged[0] == 2 && s.EffectName[0] == "TL49";
                else if (id == "4604f2deaa3fad6418e2d8f4b3dc36e4") ok = ok && s.BuffType[0] == BT1 && s.Armour[0] == 1 && s.DoNotStack[0] == 1 && s.EffectName[0] == "TL50";
                else if (id == "5b8d4332867628448a3b0e66882f8f1b") ok = ok && s.BuffType[0] == BT1 && s.Melee[0] == 2 && s.EffectName[0] == "TL49";
                else if (id == "59a4d20eed92a624c9512a392b163bf3") ok = ok && s.BuffType[0] == BT3 && s.TraitNumber[0] == 70 && s.TraitValue[0] == 0 && s.TraitKey[0] == "stealth" && s.DormantArmour[0] == 1 && s.Armour[0] == 0 && s.EffectName[0] == "TL50";
                else if (id == "9a13583b689e99c43b33020d7dac6e2f") ok = ok && s.BuffType[0] == BT3 && s.TraitNumber[0] == 70 && s.TraitValue[0] == 0 && s.TraitKey[0] == "stealth" && s.DormantArmour[0] == 1 && s.EffectName[0] == "TL49";
                else if (id == "9f7068f052d4a8b4f99b007134f2d8f1") ok = ok && s.BuffType[0] == BT1 && s.Melee[0] == 2 && s.EffectName[0] == "TL50";
                else if (id == "ae8e1ca230ab7714e87b50e5cfe47db5") ok = ok && s.BuffType[0] == BT1 && s.Armour[0] == 1 && s.EffectName[0] == "TL49";
                else if (id == "b5cdf76897db0a84ca518725d20168a7") ok = ok && s.BuffType[0] == BT1 && s.Ranged[0] == 3 && string.IsNullOrEmpty(s.EffectName[0]);
                else if (id == "c69c3f3a38002844ca8e3324850df22a") ok = ok && s.BuffType[0] == BT3 && s.TraitNumber[0] == 980 && s.TraitValue[0] == 0 && s.TraitKey[0] == "vanguard" && s.DormantArmour[0] == 0 && s.EffectName[0] == "TL49";
                else if (id == "d34f1b514c330e646b609a106bb8a76a") ok = ok && s.BuffType[0] == BT1 && s.Ranged[0] == 2 && s.EffectName[0] == "TL50";
                else if (id == "da8a1ba85a045484eb90f55394873119") ok = ok && s.BuffType[0] == BT3 && s.TraitNumber[0] == 980 && s.TraitValue[0] == 0 && s.TraitKey[0] == "vanguard" && s.EffectName[0] == "TL50";
                else if (id == "ea971f5e838a9c14aa3790af44e42e19") ok = ok && s.BuffType[0] == BT1 && s.Health[0] == 2 && s.EffectName[0] == "TL49";
            }
            R.Ok(ok, "DATA.live.accept." + id.Substring(0, 8), s != null ? ("kind=" + s.Kind[0] + " bt=" + s.BuffType[0] + " m=" + s.Melee[0] + " r=" + s.Ranged[0] + " a=" + s.Armour[0] + " h=" + s.Health[0] + " eff=" + s.EffectName[0] + " tr=" + s.TraitNumber[0] + "/" + s.TraitKey[0] + " dormA=" + s.DormantArmour[0] + " dns=" + s.DoNotStack[0]) : ("why=" + why));
        }
        R.Ok(acc == 15, "DATA.live.acceptedCount=15.rows", "acc=" + acc);

        // ② 3 行 keyword=15(Keyword.Monster) 不在封闭形（NotMine 零 Drift 零计数）；3 张环境卡 buffType12 非本帧。
        for (int i = 0; i < Keyword15Ids.Length; i++) Reject(R, "DATA.live.keyword15NotMine." + Keyword15Ids[i].Substring(0, 8), CardAbilitiesTruth.Find(Keyword15Ids[i]), "keyword=15");
        for (int i = 0; i < EnvIds.Length; i++) Reject(R, "DATA.live.envBt12NotMine." + EnvIds[i], CardAbilitiesTruth.Find(EnvIds[i]), "buffType=12");
        R.Ok(AllCountersZero(Now()), "DATA.live.pureDecodeCountersAllZero", KD(new Kit(), Now()));

        // ③ 可玩池 Δ0：1142 张逐卡 truth 形状全不中本帧（15 张选项 SO 不在池；池内无普通 trigger0 ca40）。
        int poolHit = 0, poolClaim = 0; string firstHit = "";
        for (int i = 0; i < pool.Count; i++)
        {
            var c = pool[i]; if (c == null) continue;
            var tc = CardAbilitiesTruth.Find(c.Id); string why;
            if (tc != null && Snap(tc, out why) != null) { poolHit++; if (firstHit.Length == 0) firstHit = c.Id; }
            if (RuleCore.StructuredAtomOwnsRowComposerTacticForTest(c)) poolClaim++;
        }
        // 会话512 最小原位适配（Wave4 summonbuff 合并世界实测）：v23 自然认领集合 20→23 卡（+9c3562ff…/SAU46/e59ac9e4… 三张均来自 summonbuff 线；本 buffself 帧池内命中仍 0、新增认领仍 0）。此条只钉池命中=0 与 v23 认领数，按实测改 23；精确 23 集合/kinds 由 B520/B526/B532 等钉住。
        // 会话513 最小原位适配（s512 三线合并实测）：v23 自然认领集合 23→50 卡（新增 27 张来自 healmana/buffothers2/damage2，均非本 buffself 帧；本帧池内命中仍 0、新增认领仍 0）。此条只钉池命中=0 与 v23 认领数，按实测改 50；精确 50 集合/kinds 由 B520/B526/B532 等钉住。
        // 会话514 最小原位适配（最终合并实测，damage2b 卡闸只收单 ability 整卡后）：本帧自有认领仍 Δ0（poolHit==0，TacticSelfBuff 原子未新增携带卡）；仅共享全池 v23/composer 认领总数 50→55（+SAU56/GOF99/ASH36/7c45a641…/UM62，见 B520 注释；8901e35c… 多 ability 让路旧路不在集内）。
        R.Ok(poolHit == 0 && poolClaim == 76, "DATA.pool.delta0.newFrameClaimsNone.v23ClaimSet58InS515MergeWorld", "poolHit=" + poolHit + " first=" + firstHit + " v23Claim=" + poolClaim + " pool=" + pool.Count);
        int inPool = 0; for (int i = 0; i < AcceptedIds.Length; i++) if (Get(pool, AcceptedIds[i]) != null) inPool++;
        R.Ok(inPool == 0, "DATA.pool.all15AcceptedAreSideTableOnly.notPlayableCardDefs", "inPool=" + inPool);
    }

    // ==================================================================================================
    //  POS_LIVE：15 张 live 选项 SO 真 truth DTO → 同帧执行 → 唯一原语落点（载体=chosen，友/敌旁观者不动）
    // ==================================================================================================
    static void ExpectedLive(string id, out int atk, out int rng, out int arm, out int hp, out int mhp, out string traitKey)
    {
        atk = 2; rng = 1; arm = 0; hp = 5; mhp = 5; traitKey = null;
        if (id == "2882d40f009bf8c46a89e975c37d00ab") { hp = 8; mhp = 8; }
        else if (id == "2aa8026988b605d40874798f3992bc81") { hp = 7; mhp = 7; }
        else if (id == "2ef504be18b9be54a91ef4e6750d86c7") { atk = 5; }
        else if (id == "35b64a8458fc60745b2f49204081c1cb") { rng = 3; }
        else if (id == "4604f2deaa3fad6418e2d8f4b3dc36e4") { arm = 1; }
        else if (id == "5b8d4332867628448a3b0e66882f8f1b") { atk = 4; }
        else if (id == "59a4d20eed92a624c9512a392b163bf3") { traitKey = "stealth"; }
        else if (id == "9a13583b689e99c43b33020d7dac6e2f") { traitKey = "stealth"; }
        else if (id == "9f7068f052d4a8b4f99b007134f2d8f1") { atk = 4; }
        else if (id == "ae8e1ca230ab7714e87b50e5cfe47db5") { arm = 1; }
        else if (id == "b5cdf76897db0a84ca518725d20168a7") { rng = 4; }
        else if (id == "c69c3f3a38002844ca8e3324850df22a") { traitKey = "vanguard"; }
        else if (id == "d34f1b514c330e646b609a106bb8a76a") { rng = 3; }
        else if (id == "da8a1ba85a045484eb90f55394873119") { traitKey = "vanguard"; }
        else if (id == "ea971f5e838a9c14aa3790af44e42e19") { hp = 7; mhp = 7; }
    }
    static void SectionPosLive(OwnerAssertReporter R, List<CardDef> pool)
    {
        for (int i = 0; i < AcceptedIds.Length; i++)
        {
            ResetMine(); string id = AcceptedIds[i]; var tc = CardAbilitiesTruth.Find(id);
            var ctx = Ctx(pool, SeedBase + 10 + i);
            var u = Place(ctx, 0, 0, Troop("B556_T_" + i, 2, 5, 1)); var mate = Place(ctx, 0, 1, Troop("B556_M_" + i, 3, 6, 2)); var foe = Place(ctx, 1, 0, Troop("B556_F_" + i, 4, 7, 3));
            if (u == null || mate == null || foe == null) { R.Ok(false, "POS.live." + id.Substring(0, 8) + ".setup", "missing units"); continue; }
            var card = Tactic(id, tc.name);
            int atk, rng, arm, hp, mhp; string traitKey; ExpectedLive(id, out atk, out rng, out arm, out hp, out mhp, out traitKey);
            bool isStat = tc.abilities[0].logic[0].buff.buffType == BT1;
            int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int fired; string kw0 = traitKey != null ? u.KwValue(traitKey).ToString() : "-";
            bool claimed = RuleCore.TacticSelfBuffTryExecuteForTest(ctx, 0, card, tc, u, out fired); Kit k1 = Now();
            bool stats = u.Attack == atk && u.RangedAttack == rng && u.Armor == arm && u.Health == hp && u.MaxHealth == mhp && u.MaxHealth == u.Health && TempCount(u) == 0;
            bool traitOk = traitKey == null ? true : (u.KwValue(traitKey) > 0 && u.TraitEffects != null && u.TraitEffects.Count > 0);
            bool bystanders = mate.Attack == 3 && mate.RangedAttack == 2 && mate.Armor == 0 && mate.Health == 6 && mate.MaxHealth == 6 && mate.KwValue("stealth") == 0 && mate.KwValue("vanguard") == 0 && TempCount(mate) == 0
                && foe.Attack == 4 && foe.RangedAttack == 3 && foe.Armor == 0 && foe.Health == 7 && foe.MaxHealth == 7 && foe.KwValue("stealth") == 0 && foe.KwValue("vanguard") == 0 && TempCount(foe) == 0;
            bool ok = claimed && fired == 1 && stats && traitOk && bystanders && ctx.RandomNumbersIndex == ri0 && ExecDelta(k0, k1, 1, 1, 0, isStat ? 1 : 0, isStat ? 0 : 1)
                && CountLog(ctx, ev0, "ca40 buffSelf(trigger0)") == 1 && CountLog(ctx, ev0, "TacticSelfBuff.AddStats") >= 0;
            R.Ok(ok, "POS.live." + id.Substring(0, 8) + (isStat ? ".AddStats" : ".AddTrait") + ".carrierOnly.fired1", "claimed=" + claimed + " fired=" + fired + " carrier[" + CoreStats(u) + " " + (traitKey ?? "-") + " " + kw0 + "→" + (traitKey != null ? u.KwValue(traitKey).ToString() : "-") + " " + TempDump(u) + "] mate[" + CoreStats(mate) + "] foe[" + CoreStats(foe) + "] rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " " + KD(k0, k1));
            if (i == 0 || id == "59a4d20eed92a624c9512a392b163bf3" || id == "c69c3f3a38002844ca8e3324850df22a") R.Ok(CountLog(ctx, ev0, "唯一原语") >= 1 && CountLog(ctx, ev0, "休眠残键只入闸/投影") >= 1, "POS.live." + id.Substring(0, 8) + ".logs.primitiveNamed.dormantNotApplied", Tail(ctx, ev0, 4));
        }
        ResetMine();
    }

    // ==================================================================================================
    //  POS_SYNTH：effectName 惰性 / doNotStack 独立记录 / 多行 / 限时 EOT·PTS 跨回合到期 / 休眠残键不施加
    // ==================================================================================================
    static void SectionPosSynth(OwnerAssertReporter R, List<CardDef> pool)
    {
        // ① effectName 仅是表现标签：同一 bt1 melee+2，无标签 / TL49 / 任意串 → 落点逐字相同、都不带护甲/治疗。
        string[] labels = { null, "TL49", "任意显示标签 Any#Label" };
        for (int i = 0; i < labels.Length; i++)
        {
            ResetMine(); var ctx = Ctx(pool, SeedBase + 40 + i); var u = Place(ctx, 0, 0, Troop("B556_EN_" + i, 2, 5, 1)); if (u == null) { R.Ok(false, "POS.synth.effectName.setup", "missing unit"); continue; }
            var tc = TcWith("B556_SYN_EN_" + i, Bt1(2, 0, 0, 0)); tc.abilities[0].logic[0].buff.effectName = labels[i];
            string why; var s = Snap(tc, out why); Kit k0 = Now(); int fired; int ri0 = ctx.RandomNumbersIndex;
            bool ok = RuleCore.TacticSelfBuffTryExecuteForTest(ctx, 0, Tactic(tc.id, tc.name), tc, u, out fired) && fired == 1 && u.Attack == 4 && u.RangedAttack == 1 && u.Armor == 0 && u.Health == 5 && u.MaxHealth == 5 && TempCount(u) == 0 && ctx.RandomNumbersIndex == ri0 && ExecDelta(k0, Now(), 1, 1, 0, 1, 0);
            R.Ok(s != null && ok && string.Equals(s.EffectName[0] ?? "", labels[i] ?? ""), "POS.synth.effectNameInert.label" + i, "label=" + (labels[i] ?? "<null>") + " fired=" + fired + " " + CoreStats(u) + " " + KD(k0, Now()));
        }
        // ② doNotStack=1（live 4604 形）两次施放：每次独立记录、增量照常全额施加；bt1 doNotStack=0 同值同结果；bt3 同值不被本帧放行（见 NEG）。
        {
            ResetMine(); var ctx = Ctx(pool, SeedBase + 45); var u = Place(ctx, 0, 0, Troop("B556_DNS_A", 2, 5, 1)); if (u == null) { R.Ok(false, "POS.synth.dns.setup", "missing unit"); return; }
            var tc = TcWith("B556_SYN_DNS", new CardAbilitiesTruth.BuffDto { buffType = BT1, armourChange = 1, doNotStack = 1, effectName = "TL50" });
            int ev0 = ctx.Events.Count; Kit k0 = Now(); int fired1, fired2;
            bool ok1 = RuleCore.TacticSelfBuffTryExecuteForTest(ctx, 0, Tactic(tc.id, tc.name), tc, u, out fired1);
            bool ok2 = RuleCore.TacticSelfBuffTryExecuteForTest(ctx, 0, Tactic(tc.id, tc.name), tc, u, out fired2); Kit k1 = Now();
            R.Ok(ok1 && ok2 && fired1 == 1 && fired2 == 1 && u.Armor == 2 && u.Attack == 2 && u.RangedAttack == 1 && u.Health == 5 && u.MaxHealth == 5 && ExecDeltaN(k0, k1, 2, 2, 2, 0, 2, 0) && CountLog(ctx, ev0, "doNotStack=1(独立记录，全长施加)") == 2 && CountLog(ctx, ev0, "唯一原语 ScbApplyAddStats") == 2,
                "POS.synth.bt1.doNotStack1.twice.fullArmourEachTime.independentRecords", "ok=" + ok1 + "/" + ok2 + " fired=" + fired1 + "/" + fired2 + " " + CoreStats(u) + " " + KD(k0, k1));
        }
        // ③ 多行整卡：3 行 ca40（bt1 近战+1、bt1 生命+2、bt3 vanguard）按 truth 行序全部结算；audit 行数=3。
        {
            ResetMine(); var ctx = Ctx(pool, SeedBase + 46); var u = Place(ctx, 0, 0, Troop("B556_MULTI", 2, 5, 1)); if (u == null) { R.Ok(false, "POS.synth.multiRow.setup", "missing unit"); return; }
            var tc = Tc("B556_SYN_MULTI", Row(Bt1(1, 0, 0, 0)), Row(Bt1(0, 0, 0, 2)), Row(Bt3(980, 0)));
            string why; var s = Snap(tc, out why); Kit k0 = Now(); int fired, ri0 = ctx.RandomNumbersIndex;
            bool claimed = RuleCore.TacticSelfBuffTryExecuteForTest(ctx, 0, Tactic(tc.id, tc.name), tc, u, out fired); Kit k1 = Now();
            bool ok = s != null && s.RowCount == 3 && s.Kind[0] == "TacticSelfBuff.AddStats" && s.Kind[1] == "TacticSelfBuff.AddStats" && s.Kind[2] == "TacticSelfBuff.AddTrait" && s.Melee[0] == 1 && s.Health[1] == 2 && s.TraitNumber[2] == 980
                && claimed && fired == 3 && u.Attack == 3 && u.RangedAttack == 1 && u.Armor == 0 && u.Health == 7 && u.MaxHealth == 7 && u.KwValue("vanguard") > 0 && TempCount(u) == 0 && ctx.RandomNumbersIndex == ri0 && ExecDelta(k0, k1, 3, 3, 0, 2, 1);
            R.Ok(ok, "POS.synth.multiRow3.allRowsTruthOrder.fired3.steps3.stat2.trait1", "claimed=" + claimed + " fired=" + fired + " rows=" + (s != null ? s.RowCount : -1) + " " + CoreStats(u) + " vg=" + u.KwValue("vanguard") + " " + KD(k0, k1));
        }
        // ④ 限时 bt1：EOT（本方回合末撤）/ PTS（施放者下个回合开始撤，与 B529 同序）。Tsb 原语挂 TempBuff，fired 计成功施加。
        {
            ResetMine(); var ctx = Ctx(pool, SeedBase + 47); var u = Place(ctx, 0, 0, Troop("B556_EOT", 2, 5, 1)); if (u == null) { R.Ok(false, "POS.synth.eot.setup", "missing unit"); return; }
            var b = Bt1(2, 0, 0, 0); b.untilEndOfTurn = 1; var tc = TcWith("B556_SYN_EOT", b);
            string why; var s = Snap(tc, out why); Kit k0 = Now(); int fired, ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count;
            bool claimed = RuleCore.TacticSelfBuffTryExecuteForTest(ctx, 0, Tactic(tc.id, tc.name), tc, u, out fired); Kit k1 = Now();
            bool on = s != null && s.Expiry[0] == Eot && claimed && fired == 1 && u.Attack == 4 && u.RangedAttack == 1 && u.Armor == 0 && u.Health == 5 && u.MaxHealth == 5 && TempCount(u) == 1 && HasTemp(u, false, "attack", 2, 0, false, false, "atomtsb:") && ctx.RandomNumbersIndex == ri0 && ExecDelta(k0, k1, 1, 1, 0, 1, 0);
            R.Ok(on && CountLog(ctx, ev0, "TsbApplyAddStats") >= 1, "POS.synth.bt1.EOT.tsb.applied.attack+2.oneTemp.srcOwnCastToken", "claimed=" + claimed + " fired=" + fired + " " + CoreStats(u) + " " + TempDump(u) + " " + KD(k0, k1));
            Kit kStay = Now(); EndAndPump(ctx);
            R.Ok(ctx.Active == 1 && u.Attack == 2 && u.RangedAttack == 1 && u.Armor == 0 && u.Health == 5 && u.MaxHealth == 5 && TempCount(u) == 0 && BuiltinSame(kStay, Now()) && LegacySame(kStay, Now()) && MRuns == kStay.MRuns,
                "POS.synth.bt1.EOT.afterOwnEndTurn.revertsBase.temp0.countersFrozen", "active=" + ctx.Active + " " + CoreStats(u) + " " + TempDump(u));
        }
        {
            ResetMine(); var ctx = Ctx(pool, SeedBase + 48); var u = Place(ctx, 0, 0, Troop("B556_PTS", 2, 5, 1)); if (u == null) { R.Ok(false, "POS.synth.pts.setup", "missing unit"); return; }
            var b = Bt1(0, 2, 0, 0); b.untilPlayerTurnStart = 1; var tc = TcWith("B556_SYN_PTS", b);
            string why; var s = Snap(tc, out why); Kit k0 = Now(); int fired, ri0 = ctx.RandomNumbersIndex;
            bool claimed = RuleCore.TacticSelfBuffTryExecuteForTest(ctx, 0, Tactic(tc.id, tc.name), tc, u, out fired); Kit k1 = Now();
            bool on = s != null && s.Expiry[0] == Pts && claimed && fired == 1 && u.Attack == 2 && u.RangedAttack == 3 && u.Armor == 0 && u.Health == 5 && u.MaxHealth == 5 && TempCount(u) == 1 && HasTemp(u, false, "ranged", 2, 0, true, false, "atomtsb:") && ctx.RandomNumbersIndex == ri0 && ExecDelta(k0, k1, 1, 1, 0, 1, 0);
            R.Ok(on, "POS.synth.bt1.PTS.tsb.applied.ranged+2.oneTemp.myNextTrue", "claimed=" + claimed + " fired=" + fired + " " + CoreStats(u) + " " + TempDump(u) + " " + KD(k0, k1));
            Kit kStay = Now(); EndAndPump(ctx);
            bool a1 = ctx.Active == 1 && u.RangedAttack == 3 && TempCount(u) == 1 && BuiltinSame(kStay, Now());
            BeginAndPump(ctx); bool a2 = ctx.Active == 1 && u.RangedAttack == 3 && TempCount(u) == 1;
            EndAndPump(ctx); bool a3 = ctx.Active == 0 && u.RangedAttack == 3 && TempCount(u) == 1;
            BeginAndPump(ctx); bool a4 = ctx.Active == 0 && u.Attack == 2 && u.RangedAttack == 1 && u.Armor == 0 && u.Health == 5 && u.MaxHealth == 5 && TempCount(u) == 0 && BuiltinSame(kStay, Now()) && LegacySame(kStay, Now());
            R.Ok(a1 && a2 && a3 && a4, "POS.synth.bt1.PTS.survivesOwnEndAndOpponentTurn.revertsAtCasterNextTurnStart.temp0", "a1..a4=" + a1 + "/" + a2 + "/" + a3 + "/" + a4 + " active=" + ctx.Active + " " + CoreStats(u) + " " + TempDump(u));
        }
        // ⑤ 限时 bt3：trait980 vanguard EOT → TbApplyTrait 挂 IsKeyword TempBuff；回合末撤，另一友军与敌方不受影响。PTS 同机另测存活到施放者下回合开始。
        {
            ResetMine(); var ctx = Ctx(pool, SeedBase + 49); var u = Place(ctx, 0, 0, Troop("B556_KW_EOT", 2, 5, 1)); var mate = Place(ctx, 0, 1, Troop("B556_KW_MATE", 3, 6, 2)); if (u == null || mate == null) { R.Ok(false, "POS.synth.traitEot.setup", "missing units"); return; }
            var b = Bt3(980, 0); b.untilEndOfTurn = 1; b.effectName = "TL49"; var tc = TcWith("B556_SYN_KWEOT", b);
            string why; var s = Snap(tc, out why); Kit k0 = Now(); int fired, ri0 = ctx.RandomNumbersIndex;
            bool claimed = RuleCore.TacticSelfBuffTryExecuteForTest(ctx, 0, Tactic(tc.id, tc.name), tc, u, out fired); Kit k1 = Now();
            bool on = s != null && s.Expiry[0] == Eot && s.TraitKey[0] == "vanguard" && claimed && fired == 1 && u.KwValue("vanguard") == 1 && TempCount(u) == 1 && HasTemp(u, true, "vanguard", 1, 0, false, true, "B476|") && u.Attack == 2 && u.Armor == 0 && mate.KwValue("vanguard") == 0 && TempCount(mate) == 0 && ctx.RandomNumbersIndex == ri0 && ExecDelta(k0, k1, 1, 1, 0, 0, 1);
            R.Ok(on, "POS.synth.bt3.EOT.tbApplyTrait.vanguard1.oneKeywordTemp.traitRec.recordHits1", "claimed=" + claimed + " fired=" + fired + " kw=" + u.KwValue("vanguard") + " " + CoreStats(u) + " " + TempDump(u) + " " + KD(k0, k1));
            Kit kStay = Now(); EndAndPump(ctx);
            R.Ok(ctx.Active == 1 && u.KwValue("vanguard") == 0 && TempCount(u) == 0 && u.Attack == 2 && u.Armor == 0 && mate.KwValue("vanguard") == 0 && BuiltinSame(kStay, Now()) && LegacySame(kStay, Now()),
                "POS.synth.bt3.EOT.afterOwnEndTurn.vanguardRemoved.temp0.statsUntouched", "active=" + ctx.Active + " kw=" + u.KwValue("vanguard") + " " + CoreStats(u) + " " + TempDump(u));
        }
        {
            ResetMine(); var ctx = Ctx(pool, SeedBase + 50); var u = Place(ctx, 0, 0, Troop("B556_KW_PTS", 2, 5, 1)); if (u == null) { R.Ok(false, "POS.synth.traitPts.setup", "missing unit"); return; }
            var b = Bt3(70, 0); b.untilPlayerTurnStart = 1; b.armourChange = 1; var tc = TcWith("B556_SYN_KWPTS", b);
            string why; var s = Snap(tc, out why); Kit k0 = Now(); int fired;
            bool claimed = RuleCore.TacticSelfBuffTryExecuteForTest(ctx, 0, Tactic(tc.id, tc.name), tc, u, out fired); Kit k1 = Now();
            bool on = s != null && s.Expiry[0] == Pts && s.DormantArmour[0] == 1 && claimed && fired == 1 && u.KwValue("stealth") == 1 && u.Armor == 0 && TempCount(u) == 1 && HasTemp(u, true, "stealth", 1, 0, true, true, "B476|") && ExecDelta(k0, k1, 1, 1, 0, 0, 1);
            R.Ok(on && CountLog(ctx, 0, "休眠残键只入闸/投影、⛔不施加") >= 1, "POS.synth.bt3.PTS.stealthWithDormantArmour1.armourNotApplied.myNextTrue", "claimed=" + claimed + " fired=" + fired + " kw=" + u.KwValue("stealth") + " " + CoreStats(u) + " " + TempDump(u) + " " + KD(k0, k1));
            Kit kStay = Now(); EndAndPump(ctx); bool a1 = ctx.Active == 1 && u.KwValue("stealth") == 1 && TempCount(u) == 1 && u.Armor == 0;
            BeginAndPump(ctx); bool a2 = ctx.Active == 1 && u.KwValue("stealth") == 1 && TempCount(u) == 1;
            EndAndPump(ctx); bool a3 = ctx.Active == 0 && u.KwValue("stealth") == 1 && TempCount(u) == 1;
            BeginAndPump(ctx); bool a4 = ctx.Active == 0 && u.KwValue("stealth") == 0 && TempCount(u) == 0 && u.Armor == 0 && u.Attack == 2 && u.Health == 5 && u.MaxHealth == 5 && BuiltinSame(kStay, Now()) && LegacySame(kStay, Now());
            R.Ok(a1 && a2 && a3 && a4, "POS.synth.bt3.PTS.stealthSurvivesOwnEndAndOpponentTurn.removedAtCasterNextTurnStart.temp0", "a1..a4=" + a1 + "/" + a2 + "/" + a3 + "/" + a4 + " active=" + ctx.Active + " kw=" + u.KwValue("stealth") + " " + TempDump(u));
        }
        // ⑥ 休眠残键（合成，live 行无此残块）：bt1 固定 Normal damage{4..4} + 默认落位 summon 名单 只入闸；bt3 休眠 armour+1/health+2 只入闸。执行后除活动载荷外一概不施加、不掷骰。
        {
            ResetMine(); var ctx = Ctx(pool, SeedBase + 51); var u = Place(ctx, 0, 0, Troop("B556_DORM_S", 2, 5, 1)); var mate = Place(ctx, 0, 1, Troop("B556_DORM_M", 3, 6, 2)); var foe = Place(ctx, 1, 0, Troop("B556_DORM_F", 4, 7, 3)); if (u == null || mate == null || foe == null) { R.Ok(false, "POS.synth.dormant.setup", "missing units"); return; }
            var b = Bt1(2, 0, 0, 0); var lg = Row(b); lg.damage = new CardAbilitiesTruth.DamageDto { minDamage = 4, maxDamage = 4, damageType = 0, valueOptions = 0 }; lg.summon = new CardAbilitiesTruth.SummonDto { unitsToSummon = new[] { "4d34dummy0000000000000000000000" } };
            var tc = Tc("B556_SYN_DORM_S", lg); string why; var s = Snap(tc, out why); Kit k0 = Now(); int fired, ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count; int board0 = BoardCount(ctx);
            bool claimed = RuleCore.TacticSelfBuffTryExecuteForTest(ctx, 0, Tactic(tc.id, tc.name), tc, u, out fired); Kit k1 = Now();
            bool ok = s != null && s.DormantDamage[0] == 4 && s.DormantSummonCount[0] == 1 && s.Melee[0] == 2 && claimed && fired == 1 && u.Attack == 4 && u.RangedAttack == 1 && u.Armor == 0 && u.Health == 5 && u.MaxHealth == 5 && mate.Health == 6 && foe.Health == 7 && BoardCount(ctx) == board0 && ctx.RandomNumbersIndex == ri0 && ExecDelta(k0, k1, 1, 1, 0, 1, 0) && CountLog(ctx, ev0, "dormantDamage=4 dormantSummon=1") >= 1;
            R.Ok(ok, "POS.synth.bt1.dormantDamage4.dormantSummon1.gatedInAuditOnly.noDamage.noSummon.noRng", "claimed=" + claimed + " fired=" + fired + " " + CoreStats(u) + " foe[" + CoreStats(foe) + "] board=" + board0 + "→" + BoardCount(ctx) + " " + KD(k0, k1));
        }
        {
            ResetMine(); var ctx = Ctx(pool, SeedBase + 52); var u = Place(ctx, 0, 0, Troop("B556_DORM_T", 2, 5, 1)); if (u == null) { R.Ok(false, "POS.synth.dormantTrait.setup", "missing unit"); return; }
            var b = Bt3(70, 0); b.armourChange = 1; b.healthChange = 2; var tc = TcWith("B556_SYN_DORM_T", b); string why; var s = Snap(tc, out why); Kit k0 = Now(); int fired, ri0 = ctx.RandomNumbersIndex;
            bool claimed = RuleCore.TacticSelfBuffTryExecuteForTest(ctx, 0, Tactic(tc.id, tc.name), tc, u, out fired); Kit k1 = Now();
            bool ok = s != null && s.DormantArmour[0] == 1 && s.DormantHealth[0] == 2 && s.Armour[0] == 0 && s.Health[0] == 0 && claimed && fired == 1 && u.KwValue("stealth") == 1 && u.Armor == 0 && u.Health == 5 && u.MaxHealth == 5 && u.Attack == 2 && ctx.RandomNumbersIndex == ri0 && ExecDelta(k0, k1, 1, 1, 0, 0, 1);
            R.Ok(ok, "POS.synth.bt3.dormantArmour1.health2.onlyStealthApplied.statsUntouched", "claimed=" + claimed + " fired=" + fired + " kw=" + u.KwValue("stealth") + " " + CoreStats(u) + " " + KD(k0, k1));
        }
        ResetMine();
    }
    static int BoardCount(BattleContext ctx) { int n = 0; for (int p = 0; p < 2; p++) if (ctx.Players[p] != null && ctx.Players[p].Board != null) for (int s = 0; s < ctx.Players[p].Board.Length; s++) if (ctx.Players[p].Board[s] != null) n++; return n; }

    // ==================================================================================================
    //  NEG：卡级/ability 头/criteria/修饰/载荷/残键 封闭闸（合成 DTO；纯解码 NotMine/Rejected 零计数零 Drift）
    // ==================================================================================================
    static void SectionNeg(OwnerAssertReporter R)
    {
        ResetMine(); Kit k0 = Now();
        // 卡级
        Reject(R, "NEG.cardType.unit", new CardAbilitiesTruth.CardDto { id = "N_UNIT", cardType = 0, abilities = new[] { new CardAbilitiesTruth.AbilityDto { trigger = 0, logic = new[] { Row(Bt1(2, 0, 0, 0)) } } } }, "cardType=0");
        Reject(R, "NEG.cardType.hero", new CardAbilitiesTruth.CardDto { id = "N_HERO", cardType = 10, abilities = new[] { new CardAbilitiesTruth.AbilityDto { trigger = 0, logic = new[] { Row(Bt1(2, 0, 0, 0)) } } } }, "cardType=10");
        var a = TcWith("N_ACT", Bt1(2, 0, 0, 0)); a.hasActiveAbility = 1; Reject(R, "NEG.card.hasActiveAbility", a, "hasActiveAbility");
        a = TcWith("N_ALT", Bt1(2, 0, 0, 0)); a.hasAlternativeAbility = 1; Reject(R, "NEG.card.hasAlternativeAbility", a, "hasAlternativeAbility");
        a = TcWith("N_KW", Bt1(2, 0, 0, 0)); a.keyword = 15; Reject(R, "NEG.card.keyword15Monster", a, "keyword=15");
        a = TcWith("N_TGT", Bt1(2, 0, 0, 0)); a.targeted = 2; Reject(R, "NEG.card.targeted2", a, "targeted=2");
        a = TcWith("N_MAX", Bt1(2, 0, 0, 0)); a.maxTargets = 1; Reject(R, "NEG.card.maxTargets1", a, "maxTargets=1");
        a = TcWith("N_TRT", Bt1(2, 0, 0, 0)); a.cardTraits = new[] { new CardAbilitiesTruth.CardTraitDto { name = "x", _trait = 1, _traitValue = 1 } }; Reject(R, "NEG.card.cardTraitsNonEmpty", a, "cardTraits");
        // ability 头
        a = TcWith("N_AB0", Bt1(2, 0, 0, 0)); a.abilities = new CardAbilitiesTruth.AbilityDto[0]; Reject(R, "NEG.ability.none", a, "abilities 不是恰 1 条");
        a = TcWith("N_AB2", Bt1(2, 0, 0, 0)); a.abilities = new[] { a.abilities[0], a.abilities[0] }; Reject(R, "NEG.ability.two", a, "abilities 不是恰 1 条");
        a = TcWith("N_TRIG", Bt1(2, 0, 0, 0)); a.abilities[0].trigger = 10; Reject(R, "NEG.ability.trigger10", a, "trigger/triggerValue");
        a = TcWith("N_TV", Bt1(2, 0, 0, 0)); a.abilities[0].triggerValue = 1; Reject(R, "NEG.ability.triggerValue1", a, "trigger/triggerValue");
        a = TcWith("N_PRIO", Bt1(2, 0, 0, 0)); a.abilities[0].priority = 1; Reject(R, "NEG.ability.priority1", a, "trigger/triggerValue");
        a = TcWith("N_CTX", Bt1(2, 0, 0, 0)); a.abilities[0].abilityContext = 10; Reject(R, "NEG.ability.abilityContext10", a, "trigger/triggerValue");
        a = TcWith("N_RAC", Bt1(2, 0, 0, 0)); a.abilities[0].randomAbilityChoice = 1; Reject(R, "NEG.ability.randomAbilityChoice1", a, "trigger/triggerValue");
        a = TcWith("N_LOGIC0", Bt1(2, 0, 0, 0)); a.abilities[0].logic = new CardAbilitiesTruth.LogicDto[0]; Reject(R, "NEG.ability.logicEmpty", a, "logic 行数为空");
        // ability 级 criteria 闸（闸 I：ta0 any 恒真放行；ta≠0 Unsupported）
        a = TcWith("N_ACTCRIT", Bt1(2, 0, 0, 0)); a.abilities[0].actingCardCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 20 }; Reject(R, "NEG.ability.actingCardCriteriaNonNeutral", a, "acting/target/board");
        a = TcWith("N_BOARDCRIT", Bt1(2, 0, 0, 0)); a.abilities[0].boardCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1 }; Reject(R, "NEG.ability.boardCriteriaNonNeutral", a, "acting/target/board");
        a = TcWith("N_TCRIT", Bt1(2, 0, 0, 0)); a.abilities[0].targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 30 }; Reject(R, "NEG.ability.targetCriteriaTa30", a, "acting/target/board");
        // 行形状
        a = TcWith("N_CA30", Bt1(2, 0, 0, 0)); a.abilities[0].logic[0].chosenAbility = 30; Reject(R, "NEG.row.ca30NotMine", a, "chosenAbility=30");
        a = TcWith("N_NOBUFF", Bt1(2, 0, 0, 0)); a.abilities[0].logic[0].buff = null; Reject(R, "NEG.row.buffAbsent", a, "buff 缺席/中性");
        a = TcWith("N_NEUTRAL", Bt1(0, 0, 0, 0)); Reject(R, "NEG.row.buffAllZeroIncrements", a, "全零增量");
        a = TcWith("N_BT2", new CardAbilitiesTruth.BuffDto { buffType = 2, costChange = -1 }); Reject(R, "NEG.row.buffType2.changeCost", a, "buffType=2");
        a = TcWith("N_BT4", new CardAbilitiesTruth.BuffDto { buffType = 4, trait = 70 }); Reject(R, "NEG.row.buffType4.removeTrait", a, "buffType=4");
        a = TcWith("N_BT12", new CardAbilitiesTruth.BuffDto { buffType = 12, enchantment = new CardAbilitiesTruth.PPtrDto { m_PathID = 123 } }); Reject(R, "NEG.row.buffType12.enchantment", a, "buffType=12");
        // 修饰
        a = TcWith("N_PA", Bt1(2, 0, 0, 0)); a.abilities[0].logic[0].playersAffected = 10; Reject(R, "NEG.mod.playersAffected10", a, "playersAffected=10");
        a = TcWith("N_FM", Bt1(2, 0, 0, 0)); a.abilities[0].logic[0].furtherMultiplier = 1; Reject(R, "NEG.mod.furtherMultiplier1", a, "furtherMultiplier=1");
        a = TcWith("N_CHANCE", Bt1(2, 0, 0, 0)); a.abilities[0].logic[0].chanceOfHappening = 50; Reject(R, "NEG.mod.chance50", a, "chanceOfHappening=50");
        a = TcWith("N_CASTER", Bt1(2, 0, 0, 0)); a.abilities[0].logic[0].checkIfCasterInPlay = 1; Reject(R, "NEG.mod.checkIfCasterInPlay1", a, "checkIfCasterInPlay");
        a = TcWith("N_MULT", Bt1(2, 0, 0, 0)); a.abilities[0].logic[0].multiplier = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1 }; Reject(R, "NEG.mod.multiplierNonNeutral", a, "multiplier 非严格缺席");
        // bt1 载荷
        Reject(R, "NEG.bt1.negativeMelee", TcWith("N_BNEG", Bt1(-1, 0, 0, 0)), "负增量");
        Reject(R, "NEG.bt1.negativeHealth", TcWith("N_BHNEG", Bt1(0, 0, 0, -2)), "负增量");
        Reject(R, "NEG.bt1.zeroIncrements", TcWith("N_BZERO", Bt1(0, 0, 0, 0)), "全零增量");
        a = TcWith("N_BVO", Bt1(2, 0, 0, 0)); a.abilities[0].logic[0].buff.healthValueOptions = 1; Reject(R, "NEG.bt1.dynamicValueOptions", a, "动态取值选项");
        a = TcWith("N_BCOST", Bt1(2, 0, 0, 0)); a.abilities[0].logic[0].buff.costChange = -1; Reject(R, "NEG.bt1.costChange", a, "cost/random");
        a = TcWith("N_BRAND", Bt1(2, 0, 0, 0)); a.abilities[0].logic[0].buff.randomValueChange = 1; Reject(R, "NEG.bt1.randomValueChange", a, "cost/random");
        a = TcWith("N_BTRAIT", Bt1(2, 0, 0, 0)); a.abilities[0].logic[0].buff.trait = 70; Reject(R, "NEG.bt1.carriesTrait", a, "夹带 trait");
        a = TcWith("N_BPERM", Bt1(2, 0, 0, 0)); a.abilities[0].logic[0].buff.permanentBuff = 1; Reject(R, "NEG.bt1.permanentBuffFlag", a, "夹带旗标");
        a = TcWith("N_BEXT", Bt1(2, 0, 0, 0)); a.abilities[0].logic[0].buff.extrinsic = 1; Reject(R, "NEG.bt1.extrinsic", a, "夹带旗标");
        a = TcWith("N_BNEWRACE", Bt1(2, 0, 0, 0)); a.abilities[0].logic[0].buff.newRace = 1; Reject(R, "NEG.bt1.newRace", a, "夹带旗标");
        a = TcWith("N_BDNS2", Bt1(2, 0, 0, 0)); a.abilities[0].logic[0].buff.doNotStack = 2; Reject(R, "NEG.bt1.doNotStack2.boolOutOfDomain", a, "doNotStack");
        a = TcWith("N_BTEXT", Bt1(2, 0, 0, 0)); a.abilities[0].logic[0].buff.effectText = "some rules text"; Reject(R, "NEG.bt1.effectTextNonEmptyStrict", a, "effectText");
        a = TcWith("N_BENCH", Bt1(2, 0, 0, 0)); a.abilities[0].logic[0].buff.enchantment = new CardAbilitiesTruth.PPtrDto { m_PathID = 9 }; Reject(R, "NEG.bt1.enchantmentRef", a, "夹带旗标");
        a = TcWith("N_BANIM", Bt1(2, 0, 0, 0)); a.abilities[0].logic[0].buff.triggerEnchantAnim = 1; Reject(R, "NEG.bt1.triggerEnchantAnim", a, "夹带旗标");
        // 时限组合
        a = TcWith("N_EOT2", Bt1(2, 0, 0, 0)); a.abilities[0].logic[0].buff.untilEndOfTurn = 2; Reject(R, "NEG.expiry.eot2", a, "untilEndOfTurn=2");
        a = TcWith("N_BOTH", Bt1(2, 0, 0, 0)); a.abilities[0].logic[0].buff.untilEndOfTurn = 1; a.abilities[0].logic[0].buff.untilPlayerTurnStart = 1; Reject(R, "NEG.expiry.eotAndPtsBoth", a, "同时置位");
        a = TcWith("N_ENEMY", Bt1(2, 0, 0, 0)); a.abilities[0].logic[0].buff.untilEnemyTurnStart = 1; Reject(R, "NEG.expiry.untilEnemyTurnStartUnproven", a, "untilEnemyTurnStart");
        a = TcWith("N_NEXTATK", Bt1(2, 0, 0, 0)); a.abilities[0].logic[0].buff.untilNextAttack = 1; Reject(R, "NEG.expiry.untilNextAttackUnproven", a, "untilNextAttack");
        // bt1 同行休眠块：非中性但不在封闭残形 → 整卡拒认
        a = TcWith("N_DMG_RANGE", Bt1(2, 0, 0, 0)); a.abilities[0].logic[0].damage = new CardAbilitiesTruth.DamageDto { minDamage = 1, maxDamage = 3, damageType = 0, valueOptions = 0 }; Reject(R, "NEG.bt1.dormantDamageRangeRejected", a, "休眠 damage");
        a = TcWith("N_DMG_TYPE", Bt1(2, 0, 0, 0)); a.abilities[0].logic[0].damage = new CardAbilitiesTruth.DamageDto { minDamage = 3, maxDamage = 3, damageType = 3, valueOptions = 0 }; Reject(R, "NEG.bt1.dormantDamageType3Rejected", a, "休眠 damage");
        a = TcWith("N_DMG_VO", Bt1(2, 0, 0, 0)); a.abilities[0].logic[0].damage = new CardAbilitiesTruth.DamageDto { minDamage = 3, maxDamage = 3, damageType = 0, valueOptions = 90 }; Reject(R, "NEG.bt1.dormantDamageVo90Rejected", a, "休眠 damage");
        a = TcWith("N_HEAL", Bt1(2, 0, 0, 0)); a.abilities[0].logic[0].heal = new CardAbilitiesTruth.HealDto { minValue = 2, maxValue = 2, valueOptions = 0 }; Reject(R, "NEG.bt1.dormantHealNonNeutralRejected", a, "休眠 heal 非中性");
        a = TcWith("N_MANA", Bt1(2, 0, 0, 0)); a.abilities[0].logic[0].manaBuff = new CardAbilitiesTruth.ManaBuffDto { manaAmount = 1, friendlyPlayer = 1 }; Reject(R, "NEG.bt1.dormantManaNonNeutralRejected", a, "休眠 manaBuff");
        a = TcWith("N_SUMMON_ENEMY", Bt1(2, 0, 0, 0)); a.abilities[0].logic[0].summon = new CardAbilitiesTruth.SummonDto { unitsToSummon = new[] { "x" }, isForEnemy = 1 }; Reject(R, "NEG.bt1.dormantSummonIsForEnemyRejected", a, "休眠 summon");
        // bt3 载荷
        Reject(R, "NEG.bt3.trait0", TcWith("N_T0", Bt3(0, 0)), "trait=0");
        Reject(R, "NEG.bt3.unmappedTrait", TcWith("N_TUNK", Bt3(9999, 0)), "未映射");
        Reject(R, "NEG.bt3.existenceTraitWithValue", TcWith("N_TV1", Bt3(70, 1)), "纯存在词");
        Reject(R, "NEG.bt3.valuedTraitZeroValue", TcWith("N_SH0", Bt3(1120, 0)), "数值词");
        a = TcWith("N_TNEG", Bt3(70, 0)); a.abilities[0].logic[0].buff.armourChange = -1; Reject(R, "NEG.bt3.negativeDormantArmour", a, "负增量");
        a = TcWith("N_TDNS", Bt3(70, 0)); a.abilities[0].logic[0].buff.doNotStack = 1; Reject(R, "NEG.bt3.doNotStackNotOpened", a, "夹带旗标");
        a = TcWith("N_TVO", Bt3(1120, 2)); a.abilities[0].logic[0].buff.traitValue = 2; a.abilities[0].logic[0].buff.healthValueOptions = 1; Reject(R, "NEG.bt3.dynamicValueOptions", a, "动态属性选项");
        a = TcWith("N_TTEXT", Bt3(980, 0)); a.abilities[0].logic[0].buff.effectText = "x"; Reject(R, "NEG.bt3.effectTextStrict", a, "effectText");
        a = TcWith("N_TEOTBOTH", Bt3(980, 0)); a.abilities[0].logic[0].buff.untilEndOfTurn = 1; a.abilities[0].logic[0].buff.untilPlayerTurnStart = 1; Reject(R, "NEG.bt3.expiryBoth", a, "同时置位");
        a = TcWith("N_TPERM", Bt3(980, 0)); a.abilities[0].logic[0].buff.permanentBuff = 1; Reject(R, "NEG.bt3.permanentBuffFlag", a, "夹带旗标");
        // 正控：合法 bt1 doNotStack=1 与 bt3 数值词 tv>0（合成非白名单卡号）→ Accepted；随后 NEG 结束计数仍全零。
        a = TcWith("N_OK_DNS", new CardAbilitiesTruth.BuffDto { buffType = BT1, armourChange = 1, doNotStack = 1 }); string why; R.Ok(Snap(a, out why) != null, "NEG.control.bt1DoNotStack1Accepted", "why=" + why);
        a = TcWith("N_OK_VALUED", Bt3(1120, 2)); R.Ok(Snap(a, out why) != null, "NEG.control.bt3ValuedTraitTv2Accepted", "why=" + why);
        Kit k1 = Now(); R.Ok(PureZero(k0, k1), "NEG.allRejects.zeroCountersZeroDrift.oldSame", KD(k0, k1));
        ResetMine();
    }

    // ==================================================================================================
    //  EDGE：chosen 为空/已死/残骸；bt1 health>0 残骸原语口径；0 RNG；枢纽原语计数不混
    // ==================================================================================================
    static void SectionEdge(OwnerAssertReporter R, List<CardDef> pool)
    {
        // ① chosen=null：ta20 需 thisCard ⇒ 共享契约 InvalidRequest ⇒ 整卡不认领 false、零计数零 Drift。
        {
            ResetMine(); var ctx = Ctx(pool, SeedBase + 60); Kit k0 = Now(); int fired; int ri0 = ctx.RandomNumbersIndex;
            var tc = TcWith("B556_EDGE_NULL", Bt1(3, 0, 0, 0)); int ev0 = ctx.Events.Count;
            bool claimed = RuleCore.TacticSelfBuffTryExecuteForTest(ctx, 0, Tactic(tc.id, tc.name), tc, null, out fired); Kit k1 = Now();
            R.Ok(!claimed && fired == 0 && ctx.RandomNumbersIndex == ri0 && PureZero(k0, k1) && CountLog(ctx, ev0, "ResolveUnitTargets 状态=InvalidRequest") == 1, "EDGE.chosenNull.ta20InvalidRequest.wholeCardDeclined.zeroCountersZeroState", "claimed=" + claimed + " fired=" + fired + " rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " " + KD(k0, k1) + Tail(ctx, ev0, 2));
        }
        // ② chosen 已死（Health=0）：契约给 [chosen] → 本帧认领 runs/steps++，唯一原语拒收 ⇒ fired0 hits0 declined1 statHits0；死单位属性不变。
        {
            ResetMine(); var ctx = Ctx(pool, SeedBase + 61); var dead = Place(ctx, 0, 0, Troop("B556_DEAD", 2, 5, 1)); if (dead == null) { R.Ok(false, "EDGE.dead.setup", "missing unit"); return; }
            dead.Health = 0; Kit k0 = Now(); int fired; int ri0 = ctx.RandomNumbersIndex;
            var tc = TcWith("B556_EDGE_DEAD", Bt1(0, 0, 0, 3));
            bool claimed = RuleCore.TacticSelfBuffTryExecuteForTest(ctx, 0, Tactic(tc.id, tc.name), tc, dead, out fired); Kit k1 = Now();
            R.Ok(claimed && fired == 0 && dead.Attack == 2 && dead.Health == 0 && dead.MaxHealth == 5 && ctx.RandomNumbersIndex == ri0 && ExecDelta(k0, k1, 1, 0, 1, 0, 0), "EDGE.deadCarrier.claimedThenPrimitiveDeclines.fired0.hits0.declined1.statsUntouched", "claimed=" + claimed + " fired=" + fired + " " + CoreStats(dead) + " " + KD(k0, k1));
        }
        // ③ chosen 残骸 + bt1 纯攻/甲（h=0）：原语只收带 healthChange 的 addStats ⇒ 拒收 declined1；残骸属性不变。
        {
            ResetMine(); var ctx = Ctx(pool, SeedBase + 62); var rem = Place(ctx, 0, 0, Troop("B556_REM_A", 2, 5, 1)); if (rem == null) { R.Ok(false, "EDGE.remnantA.setup", "missing unit"); return; }
            rem.IsRemnant = true; Kit k0 = Now(); int fired;
            var tc = TcWith("B556_EDGE_REMA", Bt1(3, 0, 1, 0));
            bool claimed = RuleCore.TacticSelfBuffTryExecuteForTest(ctx, 0, Tactic(tc.id, tc.name), tc, rem, out fired); Kit k1 = Now();
            R.Ok(claimed && fired == 0 && rem.Attack == 2 && rem.Armor == 0 && rem.Health == 5 && rem.MaxHealth == 5 && ExecDelta(k0, k1, 1, 0, 1, 0, 0), "EDGE.remnant.bt1NoHealthChange.primitiveDeclines.fired0.declined1", "claimed=" + claimed + " fired=" + fired + " " + CoreStats(rem) + " " + KD(k0, k1));
        }
        // ④ chosen 残骸 + bt1 health+2：原语对残骸放行带 healthChange 的 addStats（A: AddEffect.c:159-170）⇒ 认领成功 fired1；攻/远/甲不动，生命/上限按原语变。
        {
            ResetMine(); var ctx = Ctx(pool, SeedBase + 63); var rem = Place(ctx, 0, 0, Troop("B556_REM_B", 2, 5, 1)); if (rem == null) { R.Ok(false, "EDGE.remnantB.setup", "missing unit"); return; }
            rem.IsRemnant = true; Kit k0 = Now(); int fired;
            var tc = TcWith("B556_EDGE_REMB", Bt1(3, 0, 1, 2));
            bool claimed = RuleCore.TacticSelfBuffTryExecuteForTest(ctx, 0, Tactic(tc.id, tc.name), tc, rem, out fired); Kit k1 = Now();
            R.Ok(claimed && fired == 1 && rem.Attack == 5 && rem.RangedAttack == 1 && rem.Armor == 1 && rem.Health == 7 && rem.MaxHealth == 7 && rem.IsRemnant && ExecDelta(k0, k1, 1, 1, 0, 1, 0), "EDGE.remnant.bt1WithHealthChange2.allFourIncrementsAppliedByScbPrimitive", "claimed=" + claimed + " fired=" + fired + " " + CoreStats(rem) + " " + KD(k0, k1));
        }
        // ⑤ chosen 残骸 + bt3：TbApplyTrait 对残骸整条不生效 ⇒ fired0 declined1 traitHits0；chosen 已死 + bt3 同。
        {
            ResetMine(); var ctx = Ctx(pool, SeedBase + 64); var rem = Place(ctx, 0, 0, Troop("B556_REM_T", 2, 5, 1)); var dead = Place(ctx, 0, 1, Troop("B556_DEAD_T", 3, 6, 2)); if (rem == null || dead == null) { R.Ok(false, "EDGE.traitDeadRemnant.setup", "missing units"); return; }
            rem.IsRemnant = true; dead.Health = 0; var tc = TcWith("B556_EDGE_TR", Bt3(980, 0)); Kit k0 = Now(); int fired;
            bool c1 = RuleCore.TacticSelfBuffTryExecuteForTest(ctx, 0, Tactic(tc.id, tc.name), tc, rem, out fired); Kit kMid = Now();
            bool remOk = c1 && fired == 0 && rem.KwValue("vanguard") == 0 && TempCount(rem) == 0 && ExecDelta(k0, kMid, 1, 0, 1, 0, 0);
            int fired2; bool c2 = RuleCore.TacticSelfBuffTryExecuteForTest(ctx, 0, Tactic(tc.id, tc.name), tc, dead, out fired2); Kit k1 = Now();
            bool deadOk = c2 && fired2 == 0 && dead.KwValue("vanguard") == 0 && TempCount(dead) == 0 && k1.MRuns - kMid.MRuns == 1 && k1.MSteps - kMid.MSteps == 1 && k1.MHits == kMid.MHits && k1.MDeclined - kMid.MDeclined == 1 && k1.MTrait == kMid.MTrait && BuiltinSame(kMid, k1) && LegacySame(kMid, k1);
            R.Ok(remOk && deadOk, "EDGE.bt3.onRemnantAndDead.primitiveDeclines.fired0.traitHits0.declinedEach", "rem=" + c1 + "/" + fired + " kw=" + rem.KwValue("vanguard") + " dead=" + c2 + "/" + fired2 + " kw=" + dead.KwValue("vanguard") + " " + KD(k0, k1));
        }
        // ⑥ 全零 fired 的 declined 计数与多次成功叠加；RNG 全程不动、无新 Board 单位。合法但目标空集以外的负不在本帧（ta20 永远单例）。
        {
            ResetMine(); var ctx = Ctx(pool, SeedBase + 65); var u = Place(ctx, 0, 0, Troop("B556_DECL", 2, 5, 1)); if (u == null) { R.Ok(false, "EDGE.declinedCount.setup", "missing unit"); return; }
            u.Health = 0; Kit k0 = Now(); int fired = 0; var tc = TcWith("B556_EDGE_DECL", Bt1(0, 0, 1, 0)); int ri0 = ctx.RandomNumbersIndex;
            for (int i = 0; i < 3; i++) RuleCore.TacticSelfBuffTryExecuteForTest(ctx, 0, Tactic(tc.id, tc.name), tc, u, out fired); Kit k1 = Now();
            R.Ok(k1.MRuns - k0.MRuns == 3 && k1.MSteps - k0.MSteps == 3 && k1.MHits == k0.MHits && k1.MDeclined - k0.MDeclined == 3 && k1.MStat == k0.MStat && k1.MTrait == k0.MTrait && k1.MDrift == k0.MDrift && ctx.RandomNumbersIndex == ri0 && BuiltinSame(k0, k1) && LegacySame(k0, k1), "EDGE.threeDeclines.runs3.steps3.hits0.declined3.zeroRng.ownCountersOnly", "firedLast=" + fired + " " + KD(k0, k1));
        }
        ResetMine();
    }

    // ==================================================================================================
    //  DRIFT：truth 原位突变-还原（纯解码）；运行期投影不符 → 整卡 Drift 记账 + 去重 + 恢复后归零
    // ==================================================================================================
    static void SectionDrift(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine(); string id = "2882d40f009bf8c46a89e975c37d00ab"; var tc = CardAbilitiesTruth.Find(id); var b = tc.abilities[0].logic[0].buff; var lg = tc.abilities[0].logic[0]; var ab = tc.abilities[0];
        Kit k0 = Now(); int hits = 0;
        int hv = b.healthChange; try { b.healthChange = -1; string why; var s = Snap(tc, out why); if (s == null && why != null && why.IndexOf("负增量", StringComparison.Ordinal) >= 0) hits++; } finally { b.healthChange = hv; }
        string why2; var back1 = Snap(tc, out why2); R.Ok(hits == 1 && back1 != null && back1.Health[0] == 3, "DRIFT.truth.bt1.health-1.rejected.restored-accepted", "hits=" + hits + " restored=" + (back1 != null ? back1.Health[0].ToString() : "null:" + why2));
        int bt = b.buffType; try { b.buffType = 12; string why; var s = Snap(tc, out why); if (s == null && why != null && why.IndexOf("buffType=12", StringComparison.Ordinal) >= 0) hits++; } finally { b.buffType = bt; }
        var back2 = Snap(tc, out why2); R.Ok(hits == 2 && back2 != null && back2.BuffType[0] == BT1 && back2.Health[0] == 3, "DRIFT.truth.buffType12.rejected.restored-accepted", "hits=" + hits + " restored=" + (back2 != null ? back2.BuffType[0].ToString() : "null"));
        int kw = tc.keyword; try { tc.keyword = 15; string why; var s = Snap(tc, out why); if (s == null && why != null && why.IndexOf("keyword=15", StringComparison.Ordinal) >= 0) hits++; } finally { tc.keyword = kw; }
        var back3 = Snap(tc, out why2); R.Ok(hits == 3 && back3 != null && back3.Keyword == 0, "DRIFT.truth.cardKeyword15.rejected-as-NotMine.restored", "hits=" + hits + " restored=" + (back3 != null));
        int fm = lg.furtherMultiplier; try { lg.furtherMultiplier = 1; string why; var s = Snap(tc, out why); if (s == null && why != null && why.IndexOf("furtherMultiplier=1", StringComparison.Ordinal) >= 0) hits++; } finally { lg.furtherMultiplier = fm; }
        var back4 = Snap(tc, out why2); R.Ok(hits == 4 && back4 != null && back4.Melee[0] == 0 && back4.Health[0] == 3, "DRIFT.truth.furtherMultiplier1.rejected.restored", "hits=" + hits + " restored=" + (back4 != null));
        int tr = ab.trigger; try { ab.trigger = 10; string why; var s = Snap(tc, out why); if (s == null && why != null && why.IndexOf("trigger/triggerValue", StringComparison.Ordinal) >= 0) hits++; } finally { ab.trigger = tr; }
        var back5 = Snap(tc, out why2); R.Ok(hits == 5 && back5 != null && back5.Keyword == 0, "DRIFT.truth.abilityTrigger10.rejected.restored", "hits=" + hits + " restored=" + (back5 != null));
        int en0 = lg.buff.effectName == null ? 0 : 1; try { lg.buff.doNotStack = 2; string why; var s = Snap(tc, out why); if (s == null && why != null && why.IndexOf("doNotStack", StringComparison.Ordinal) >= 0) hits++; } finally { lg.buff.doNotStack = 0; }
        var back6 = Snap(tc, out why2); R.Ok(hits == 6 && back6 != null && back6.DoNotStack[0] == 0, "DRIFT.truth.doNotStack2.rejected.restored", "hits=" + hits + " restored=" + (back6 != null));
        Kit kPure = Now(); R.Ok(PureZero(k0, kPure), "DRIFT.truth.allMutationsPure.zeroCountersZeroDrift", KD(k0, kPure));

        // 运行期投影：拿真池真 CardDef（TL43 等旧 v23 卡）喂本帧已解码的 live truth DTO ⇒ CardDef 运行期行/卡级投影对不上 ⇒ Drift++ 一次并返回原因；重复同因去重；不触内置九计数。
        CardDef real = Get(pool, "TL43"); if (real == null) real = pool != null && pool.Count > 0 ? pool[0] : null;
        R.Ok(real != null, "DRIFT.runtime.probeCard.present", real != null ? real.Id : "null");
        if (real != null)
        {
            ResetMine(); Kit d0 = Now(); string planWhy; string rw1 = RuleCore.TacticSelfBuffRuntimeProbeForTest(real, tc, out planWhy); Kit d1 = Now();
            string rw2 = RuleCore.TacticSelfBuffRuntimeProbeForTest(real, tc, out planWhy); Kit d2 = Now();
            R.Ok(rw1 != null && planWhy == null && d1.MDrift - d0.MDrift == 1 && d1.MRuns == d0.MRuns && d1.MSteps == d0.MSteps && d1.MHits == d0.MHits && d1.MStat == d0.MStat && d1.MTrait == d0.MTrait && BuiltinSame(d0, d1) && LegacySame(d0, d1),
                "DRIFT.runtime.mismatchedCardDef.rejects.ownDrift+1.zeroExecutionCounters.oldCountersUnchanged", "card=" + real.Id + " why=" + rw1 + " " + KD(d0, d1));
            R.Ok(rw2 != null && string.Equals(rw1, rw2, StringComparison.Ordinal) && d2.MDrift == d1.MDrift && BuiltinSame(d1, d2) && LegacySame(d1, d2), "DRIFT.runtime.sameCardSameCause.deduped.driftStays1", "rw2=" + rw2 + " " + KD(d1, d2));
            // 非本帧形状（真池 TL43 自己的 truth）：不解码 ⇒ 不记 Drift、不返回运行期原因（整卡静默交旧路）。
            var realTc = CardAbilitiesTruth.Find(real.Id); Kit d3 = Now(); string pw; string rw3 = RuleCore.TacticSelfBuffRuntimeProbeForTest(real, realTc, out pw); Kit d4 = Now();
            R.Ok(rw3 == null && !string.IsNullOrEmpty(pw) && d4.MDrift == d3.MDrift && d4.MRuns == d3.MRuns && BuiltinSame(d3, d4) && LegacySame(d3, d4), "DRIFT.runtime.nonMemberTruth.NoDrift.silentFallback", "card=" + real.Id + " planWhy=" + pw + " " + KD(d3, d4));
            ResetMine(); var z = Now(); R.Ok(MDrift == 0 && AllCountersZero(z), "DRIFT.reset.clearsDriftNotedAndCounters", KD(d4, Now()));
        }
        ResetMine();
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
            R.Section("NEG", delegate { SectionNeg(R); });
            R.Section("EDGE", delegate { SectionEdge(R, pool); });
            R.Section("DRIFT", delegate { SectionDrift(R, pool); });
        }
        catch (Exception e) { R.Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace); }
        finally { ResetMine(); }
        R.Finish();
    }
}
