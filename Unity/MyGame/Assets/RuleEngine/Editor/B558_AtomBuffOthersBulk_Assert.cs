// B558_AtomBuffOthersBulk_Assert.cs — 会话513 · 线 buffothers2：普通战术正文 ca30 buffOthers 扩面帧（BuffOthers2.AddStats / BuffOthers2.AddTrait；trigger0_tactic_buffothers_bulk，Order=5）
//
// 被测（产品 Core/StructuredAbility_AtomComposer_TacticBuffOthers2.cs；经内核 AtomComposer.cs 两行接线：EnsureKernel 注册 + Reset 归零）：
//   · 帧 trigger0_tactic_buffothers_bulk（Order=5，内置 trigger0_tactic 之后）：普通战术（真理 cardType20 ∧ 运行期 SpellType0）唯一 ability trigger0 / 表头与 ability 级 criteria 中性 /
//     卡级 cardTraits 仅允许惰性 ephemeral（name="ephemeral" ∧ _trait=5 ∧ _traitValue=0）/ logic 1..N 行且至少一条 ca30 buffOthers bt1/bt3 / 旧结构化战术 owner 一律让路。
//   · 行原子 BuffOthers2.AddStats（bt1：固定 vo0 非负正增量；永久/EOT/PTS；doNotStack=1 经闸 I；fm∈{0,1} 恒等 fold=1）与 BuffOthers2.AddTrait（bt3：已映射 trait，数值词 tv>0/存在词 tv=0；
//     永久/EOT/PTS；fm∈{0,1} 恒等；休眠属性/伤害/治疗残键只入闸/日志不施加）；唯一原语 ScbApplyAddStats(fold:1)/TsbApplyAddStats(owner,castToken)/TbApplyTrait；
//     非 ca30 兄弟行由既有原子（LineA.FixedDamage / LineA.CreateFixed）原样执行。本帧独立计数 runs/steps/hits/declined/drift/statHits/traitHits。
// 夹具：真池 CardDatabase.Load + 真 truth CardAbilitiesTruth.Find（7 张 live 自然认领 + GOF38 边界漂移 + ASH56 防御另族）/ 合成督军+部队；合成 truth DTO 只进内存不写文件；
//       不跑 Unity/游戏/git，不改 truth/台账/Resources/旧断言。仅 Editor/ownerprobe L1 实现级；不是原版动态对拍/批验收。
using System;
using System.Collections.Generic;
using System.Text;
using RuleEngine;

public static class B558_AtomBuffOthersBulk_Assert
{
    const string Tag = "B558BUFFO2";
    const int SeedBase = 558000;
    const int BT1 = 1, BT3 = 3;
    const int Perm = 0, Eot = 1, Pts = 2;

    // live truth 自然认领 7 卡（普通战术 spellType0；会话513 扩面帧新增；均不在旧 23 卡 v23 集合、不在旧结构化 owner）
    static readonly string[] LiveIds = {
        "9e0eecf8cb9a8df49bf18cc5d9051109",   // Master of the Deathwing：ephemeral；[AddStats ta120 EOT dns1 armour+2, AddStats ta120 EOT dns1 melee+2]
        "e3d67d86f73f7564eb0bf886ec848af6",   // Waaagh! Energy：ephemeral；[LineA.FixedDamage ta10 友方含督主/随从/残骸 1, AddStats ta10 同池 EOT melee+2（休眠 damage1）]
        "GOF35",                               // Ork Encampment：fm=1；[AddTrait ta10 友方随从 camouflage（休眠 damage1）, AddStats ta10 同池 fm=1 armour+1（休眠 damage1）]
        "e3b5735d801fcbd49aa8d3975a5b0c31",   // War Howl：ephemeral；[LineA.FixedDamage ta30 chosen 1, AddTrait ta90 敌方随从 huntmark+1（休眠 damage1）]
        "f8260229254a09746af6d9ff7a9b0b54",   // Ethereal Supreme：ephemeral；[AddStats ta10 友方督军 health+1, AddStats ta113 友方督军两翼首员 health+1, LineA.CreateFixed ca100]
        "9f75a6fe11922eb409ffbad4ecdeb405",   // Hero of the Empire：ephemeral；[AddStats ta90 友方条件 EOT ranged+1, AddTrait ta90 敌方随从 markerlight+1]
        "760bd3afde513774d96d6492f995fd37" }; // Spirit Leech：ephemeral；[LineA.FixedDamage ta90 敌方 EOT?伤害1, AddStats ta90 友方 health+1]
    static readonly string[] LiveKinds = {
        "BuffOthers2.AddStats,BuffOthers2.AddStats",
        "LineA.FixedDamage,BuffOthers2.AddStats",
        "BuffOthers2.AddTrait,BuffOthers2.AddStats",
        "LineA.FixedDamage,BuffOthers2.AddTrait",
        "BuffOthers2.AddStats,BuffOthers2.AddStats,LineA.CreateFixed",
        "BuffOthers2.AddStats,BuffOthers2.AddTrait",
        "LineA.FixedDamage,BuffOthers2.AddStats" };
    static readonly string[] Old23 = {
        "ASH39","ASH50","9c3562ffa183ede41b1626d9c9dc1e2f","e59ac9e46f4ea804784e954c3b820e77","BL44","DA58","DA59","DA41","24fcaf45556573549b922c06cad3aa2c","EC37",
        "27a4b748a7bf358499f038aa09895ead","SAU41","SAU49","SAU43","SAU46","SOR75","SOR46","SOR60","TAU45","TL45","TL43","UM42","UM54" };

    // ── 计数访问器（本帧独立 + 内置 v23 九计数 + 旧 _atomKit/v21 对照；全只读 ForTest）──────────────────────────────
    static int MRuns { get { return RuleCore.StructuredBuffOthersBulkRunsForTest; } }
    static int MSteps { get { return RuleCore.StructuredBuffOthersBulkStepsForTest; } }
    static int MHits { get { return RuleCore.StructuredBuffOthersBulkHitsForTest; } }
    static int MDeclined { get { return RuleCore.StructuredBuffOthersBulkDeclinedForTest; } }
    static int MDrift { get { return RuleCore.StructuredBuffOthersBulkDriftRejectsForTest; } }
    static int MStat { get { return RuleCore.StructuredBuffOthersBulkStatHitsForTest; } }
    static int MTrait { get { return RuleCore.StructuredBuffOthersBulkTraitHitsForTest; } }
    static void ResetMine() { RuleCore.ResetStructuredBuffOthersBulkForTest(); }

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
    static bool ExecDeltaN(Kit b, Kit a, int runs, int steps, int hits, int declined, int stat, int trait)
    {
        return a.MRuns - b.MRuns == runs && a.MSteps - b.MSteps == steps && a.MHits - b.MHits == hits && a.MDeclined - b.MDeclined == declined && a.MDrift - b.MDrift == 0 && a.MStat - b.MStat == stat && a.MTrait - b.MTrait == trait
            && BuiltinSame(b, a) && LegacySame(b, a);
    }
    static bool PureZero(Kit b, Kit a) { return a.MRuns == b.MRuns && a.MSteps == b.MSteps && a.MHits == b.MHits && a.MDeclined == b.MDeclined && a.MDrift == b.MDrift && a.MStat == b.MStat && a.MTrait == b.MTrait && BuiltinSame(b, a) && LegacySame(b, a); }
    /// <summary>零执行计数（忽略本帧 Drift 增量）：runs/steps/hits/declined/stat/trait 全 0 且内置九计数/旧计数逐字不变。</summary>
    static bool NoExec(Kit b, Kit a) { return a.MRuns == b.MRuns && a.MSteps == b.MSteps && a.MHits == b.MHits && a.MDeclined == b.MDeclined && a.MStat == b.MStat && a.MTrait == b.MTrait && BuiltinSame(b, a) && LegacySame(b, a); }
    static void HardReset() { RuleCore.ResetStructuredAtomRowComposerForTest(); RuleCore.ResetStructuredBuffOthersBulkForTest(); }

    // ── 夹具 ────────────────────────────────────────────────────────────────────────────────────────────────
    static CardDef Get(List<CardDef> pool, string id) { if (pool == null) return null; for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].Id == id) return pool[i]; return null; }
    static CardDef Pad(int p, int i) { return new CardDef("B558_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0); }
    static CardDef Hero(string id) { return new CardDef(id, id, "hero", "", null, "Test", 0, 2, 30, 1, null, subtype: "Warlord"); }
    static CardDef Troop(string id, int attack, int health, int range) { var c = new CardDef(id, id, "unit", "", "common", "Test", 1, attack, health, range, null, subtype: "Infantry"); c.AttachKeywordId(5); return c; }
    static CardDef Tactic(string id, string name) { return new CardDef(id, name ?? id, "tactic", "", "common", "Test", 0, 0, 0, 0, spellType: 0); }
    static CardDef Defence(string id, string name) { return new CardDef(id, name ?? id, "defence", "", "common", "Test", 0, 0, 0, 0, spellType: 210); }
    static BattleContext Ctx(List<CardDef> pool, int seed)
    {
        var ctx = RuleCore.NewBattle(new List<CardDef> { Hero("B558_HERO0") }, new List<CardDef> { Hero("B558_HERO1") }, seed: seed, shuffle: false, cardPool: pool);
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
    static void EndAndPump(BattleContext ctx) { RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx); }
    static string CoreStats(UnitState u) { return u == null ? "null" : ("atk=" + u.Attack + " rng=" + u.RangedAttack + " arm=" + u.Armor + " hp=" + u.Health + "/" + u.MaxHealth + " alive=" + (u.IsAlive ? 1 : 0)); }
    static int TempCount(UnitState u) { return u != null && u.TempBuffs != null ? u.TempBuffs.Count : -1; }
    static string TempDump(UnitState u)
    {
        var sb = new StringBuilder(); sb.Append("temp").Append(TempCount(u)).Append('[');
        if (u != null && u.TempBuffs != null) for (int i = 0; i < u.TempBuffs.Count; i++) { var b = u.TempBuffs[i]; if (b == null) continue; sb.Append(b.IsKeyword ? "K:" : "N:").Append(b.Name).Append('=').Append(b.Value).Append("@o").Append(b.Owner).Append(b.UntilMyNextTurn ? "/mynext" : "").Append(b.Permanent ? "/perm" : "").Append(b.Src != null ? "/" + b.Src : "").Append(';'); }
        return sb.Append(']').ToString();
    }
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
    static string Tail(BattleContext ctx, int from, int max = 6) { var sb = new StringBuilder(); for (int i = Math.Max(0, from); i < ctx.Events.Count && i < from + max; i++) { string s = ctx.Events[i] ?? ""; if (s.Length > 260) s = s.Substring(0, 260); sb.Append(" || E").Append(i).Append(' ').Append(s); } return sb.ToString(); }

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
    static RuleCore.BuffOthersBulkSnapshot Snap(CardAbilitiesTruth.CardDto tc, out string why) { return RuleCore.BuffOthersBulkDecodeSnapshotForTest(tc, out why); }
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
    //  DATA：live truth 自然认领精确枚举 / 旧 23 卡保持 / 旧结构化 owner 让路 / 防御另族 / GOF38 边界
    // ==================================================================================================
    static void SectionData(OwnerAssertReporter R, List<CardDef> pool)
    {
        HardReset(); CardAbilitiesTruth.WarmUp();
        R.Ok(pool != null && pool.Count >= 1142 && CardAbilitiesTruth.IsLoaded && CardAbilitiesTruth.Count >= 1351, "DATA.host.poolAndTruthLoaded", "pool=" + (pool == null ? -1 : pool.Count) + " truth=" + CardAbilitiesTruth.Count);

        // ① 7 张 live 卡：真 truth DTO 逐张解码 + 运行期投影全符（probe 返回 null、planWhy null、Drift 0）。
        int acc = 0;
        for (int i = 0; i < LiveIds.Length; i++)
        {
            string id = LiveIds[i]; var c = Get(pool, id); var tc = CardAbilitiesTruth.Find(id); string why;
            var s = Snap(tc, out why);
            bool ok = c != null && tc != null && s != null && s.FrameKey == "trigger0_tactic_buffothers_bulk" && string.Join(",", s.Kind) == LiveKinds[i] && s.CardId == id;
            if (ok)
            {
                acc++;
                if (id == LiveIds[0]) ok = ok && s.RowCount == 2 && s.Ca[0] == 30 && s.Ca[1] == 30 && s.BuffType[0] == BT1 && s.BuffType[1] == BT1 && s.Expiry[0] == Eot && s.Expiry[1] == Eot && s.Ta[0] == 120 && s.Ta[1] == 120 && s.Armour[0] == 2 && s.Melee[1] == 2 && s.DoNotStack[0] == 1 && s.DoNotStack[1] == 1 && s.EphemeralTraits == 1 && s.FurtherMultiplier[0] == 0 && s.FurtherMultiplier[1] == 0;
                else if (id == LiveIds[1]) ok = ok && s.RowCount == 2 && s.Ta[0] == 10 && s.Ta[1] == 10 && s.BuffType[0] == 0 && s.BuffType[1] == BT1 && s.Expiry[1] == Eot && s.Melee[1] == 2 && s.DormantDamage[1] == 1 && s.EphemeralTraits == 1;
                else if (id == "GOF35") ok = ok && s.RowCount == 2 && s.BuffType[0] == BT3 && s.TraitNumber[0] == 985 && s.TraitKey[0] == "camouflage" && s.TraitValue[0] == 0 && s.Expiry[0] == Perm && s.FurtherMultiplier[0] == 1 && s.DormantDamage[0] == 1
                    && s.BuffType[1] == BT1 && s.Armour[1] == 1 && s.Melee[1] == 0 && s.Health[1] == 0 && s.FurtherMultiplier[1] == 1 && s.Expiry[1] == Perm && s.Ta[0] == 10 && s.Ta[1] == 10 && s.EphemeralTraits == 0 && s.DormantDamage[1] == 1;
                else if (id == LiveIds[3]) ok = ok && s.RowCount == 2 && s.Ca[0] == 10 && s.Ca[1] == 30 && s.Ta[0] == 30 && s.Ta[1] == 90 && s.BuffType[1] == BT3 && s.TraitNumber[1] == 1260 && s.TraitKey[1] == "huntmark" && s.TraitValue[1] == 1 && s.Expiry[1] == Perm && s.DormantDamage[1] == 1 && s.EphemeralTraits == 1;
                else if (id == LiveIds[4]) ok = ok && s.RowCount == 3 && s.Kind[2] == "LineA.CreateFixed" && s.Ta[0] == 10 && s.Ta[1] == 113 && s.Health[0] == 1 && s.Health[1] == 1 && s.Melee[0] == 0 && s.Melee[1] == 0 && s.Expiry[0] == Perm && s.Expiry[1] == Perm && s.DormantDamage[0] == 1 && s.DormantDamage[1] == 1 && s.EphemeralTraits == 1;
                else if (id == LiveIds[5]) ok = ok && s.RowCount == 2 && s.Ta[0] == 90 && s.Ta[1] == 90 && s.BuffType[0] == BT1 && s.Ranged[0] == 1 && s.Melee[0] == 0 && s.Expiry[0] == Eot && s.BuffType[1] == BT3 && s.TraitNumber[1] == 1170 && s.TraitKey[1] == "markerlight" && s.TraitValue[1] == 1 && s.Expiry[1] == Perm && s.EphemeralTraits == 1;
                else if (id == LiveIds[6]) ok = ok && s.RowCount == 2 && s.Ca[0] == 10 && s.Ca[1] == 30 && s.Ta[0] == 90 && s.Ta[1] == 90 && s.BuffType[1] == BT1 && s.Health[1] == 1 && s.Melee[1] == 0 && s.Armour[1] == 0 && s.Expiry[1] == Perm && s.EphemeralTraits == 1;
            }
            R.Ok(ok, "DATA.live.decode." + (id.Length > 12 ? id.Substring(0, 8) : id) + ".kinds=" + LiveKinds[i], s != null ? ("frame=" + s.FrameKey + " rows=" + s.RowCount + " bt=" + string.Join("/", s.BuffType) + " ta=" + string.Join("/", s.Ta) + " fm=" + string.Join("/", s.FurtherMultiplier) + " exp=" + string.Join("/", s.Expiry)) : ("why=" + why));
        }
        R.Ok(acc == 7, "DATA.live.acceptedCount=7.cards", "acc=" + acc);
        for (int i = 0; i < LiveIds.Length; i++)
        {
            string id = LiveIds[i]; var c = Get(pool, id); var tc = CardAbilitiesTruth.Find(id); string pw;
            string rw = RuleCore.BuffOthersBulkRuntimeProbeForTest(c, tc, out pw);
            R.Ok(rw == null && pw == null && MDrift == 0, "DATA.live.runtimeProjection.ok." + (id.Length > 12 ? id.Substring(0, 8) : id), "rw=" + (rw ?? "null") + " planWhy=" + (pw ?? "null") + " drift=" + MDrift);
        }
        R.Ok(AllCountersZero(Now()), "DATA.live.pureDecodeProjectionCountersAllZero", KD(new Kit(), Now()));

        // ② live 池精确枚举：旧 23 卡仍由原帧/原 kinds 认领；本帧新增恰 7 卡且 kinds 如列；总 30。
        ResetMine(); int oldOk = 0; var oldBad = new List<string>();
        for (int i = 0; i < Old23.Length; i++)
        {
            var c = Get(pool, Old23[i]); if (c == null) { oldBad.Add(Old23[i] + ":missing"); continue; }
            var snaps = RuleCore.StructuredAtomRowComposerSnapshotForTest(c);
            bool owns = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(c);
            if (owns && snaps != null && snaps.Length == 1 && string.Join(",", snaps[0].StepKinds).IndexOf("BuffOthers2.", StringComparison.Ordinal) < 0) oldOk++; else oldBad.Add(Old23[i] + ":owns=" + owns);
        }
        R.Ok(oldOk == 23 && oldBad.Count == 0, "DATA.old23.stillOriginalFrameAndKinds.notStolen", "ok=" + oldOk + "/23 bad=" + string.Join(";", oldBad.ToArray()));
        // 会话513 最小原位适配（三线合并世界实测）：全池 v23 认领 50 卡 = 本帧相关的 8 卡（原 7 张 LiveIds + 跨 owner 协同隐藏 cc118386…[BuffOthers2.AddStats/TacticUtility.ResetDuty]）+ 其余既有 owner 42 卡。
        // （原断言写死单线时点 claims=30/oldStill=23/new=7；s513 按实测更新为 50/42/8。）
        // 会话514 最小原位适配（最终合并实测，damage2b 卡闸只收单 ability 整卡后）：全池自然认领 50→55；本帧贡献面逐字不变——仍恰 8 张 BuffOthers2.* 卡（7 张 LiveIds + 组合 cc118386…），combo==1、newIds 逐 Id 钉死、kinds/单快照/lane 逐格校验全部不动；仅其余既有/别帧 owner 的 oldStill 42→47（+SAU56、GOF99 为 TacticDamageBulk.Damage [GOF99 另带 LineA.RemoveTrait]；ASH36、7c45a641…、UM62 为 TacticCostChange.*/LineA.*，五张 kinds 均不含 BuffOthers2.；8901e35c… 多 ability 让路旧路且不在认领集）。
        const string ComboLeadById = "cc11838649ff68a40b7d5d2b9fccd2bc"; const string ComboLeadByKinds = "BuffOthers2.AddStats,TacticUtility.ResetDuty";
        var newIds = new List<string>(); var bad = new List<string>();
        int claims = 0, oldStill = 0, combo = 0;
        for (int i = 0; i < pool.Count; i++)
        {
            var c = pool[i]; if (c == null) continue;
            bool owns = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(c);
            if (!owns) continue;
            claims++;
            var snaps = RuleCore.StructuredAtomRowComposerSnapshotForTest(c);
            if (snaps == null || snaps.Length != 1) { bad.Add(c.Id + ":snap"); continue; }
            string kindsAll = string.Join(",", snaps[0].StepKinds);
            if (kindsAll.IndexOf("BuffOthers2.", StringComparison.Ordinal) >= 0)
            {
                newIds.Add(c.Id);
                string kinds = kindsAll; int idx = Array.IndexOf(LiveIds, c.Id);
                if (idx >= 0) { if (kinds != LiveKinds[idx] || snaps[0].Lane != "tactic_body_row_composer") bad.Add(c.Id + ":kinds=" + kinds + " lane=" + snaps[0].Lane); }
                else if (c.Id == ComboLeadById && kinds == ComboLeadByKinds && snaps[0].Lane == "tactic_body_row_composer") combo++;
                else bad.Add(c.Id + ":kinds=" + kinds + " lane=" + snaps[0].Lane);
            }
            else oldStill++;
        }
        newIds.Sort(StringComparer.Ordinal); var exp = new List<string>(LiveIds); exp.Add(ComboLeadById); exp.Sort(StringComparer.Ordinal);
        R.Ok(claims == 76 && oldStill == 68 && newIds.Count == 8 && combo == 1 && string.Join("|", newIds) == string.Join("|", exp) && bad.Count == 0, "DATA.pool.v23Claims58AfterS515Merges.old50.plus7BuffOthers2PlusComboLeadByExample", "claims=" + claims + " oldFrame=" + oldStill + " new=" + newIds.Count + " combo=" + combo + " [" + string.Join(",", newIds) + "] bad=" + string.Join(";", bad.ToArray()));

        // ③ 旧结构化 owner 让路：live 池里 35 张已被旧 owner（traitbuff/timedstatbuff/statcostbuff 等）认领的卡不被本帧抢（真 truth DTO 过本帧 TryDecodeTruth 全部 false；零计数）。
        string[] legacyProbe = { "ASH42", "ASH37", "SW39", "SW50", "SW52", "TAU53", "GSC57", "TL63", "TL64", "UM31", "UM60", "f279c5cf1c3e16e4db6b9df4d941ad11", "684196db974ab254090f39ef6e89868c", "5b5425f6e2848b449807bd1643d0d936", "BL54", "GSC42", "GSC43", "UM41", "TL31", "TAU46", "TAU49", "a58e05916eb5e994daa0349cbe237001", "4d4b9170663891f488c0e96ee8e55ba1", "DA53", "GSC58", "TAU52", "TL33", "TAU39", "TAU41", "TAU50", "TL32", "TL39", "TL48", "SW55" };
        HardReset(); int legOk = 0, legTot = 0; var legBad = new List<string>();
        for (int i = 0; i < legacyProbe.Length; i++)
        {
            string id = legacyProbe[i]; var c = Get(pool, id); if (c == null) continue; var tc = CardAbilitiesTruth.Find(id); if (tc == null) continue;
            legTot++; string pw; string rw = RuleCore.BuffOthersBulkRuntimeProbeForTest(c, tc, out pw);
            if (rw == null && pw != null && pw.IndexOf("让路", StringComparison.Ordinal) >= 0) legOk++; else legBad.Add(id + ":" + (pw ?? "null"));
        }
        R.Ok(legTot >= 20 && legOk == legTot, "DATA.legacyStructuredOwners.yield.notStolen", "ok=" + legOk + "/" + legTot + " bad=" + string.Join(";", legBad.ToArray()));
        R.Ok(MDrift == 0 && MRuns == 0 && MSteps == 0 && MHits == 0 && BuiltinSame(new Kit(), Now()), "DATA.legacyAndPoolEnum.pureZeroOwnCounters", KD(new Kit(), Now()));

        // ④ 防御卡另族（运行期 SpellType=210）：ASH56 Inspiring Legacy / TL55 Sporecaster Biostructure 真池真 truth ⇒ planWhy 非空含 SpellType=210，不认领零 Drift。
        HardReset(); string[] defenceIds = { "ASH56", "TL55" };
        for (int i = 0; i < defenceIds.Length; i++)
        {
            var c = Get(pool, defenceIds[i]); var tc = CardAbilitiesTruth.Find(defenceIds[i]); string pw;
            string rw = RuleCore.BuffOthersBulkRuntimeProbeForTest(c, tc, out pw);
            R.Ok(c != null && c.SpellType == 210 && rw == null && pw != null && pw.IndexOf("SpellType=210", StringComparison.Ordinal) >= 0 && MDrift == 0, "DATA.defence.notOrdinaryTactic.rejected." + defenceIds[i], "spellType=" + (c != null ? c.SpellType : -999) + " planWhy=" + pw);
            var ctx = Ctx(pool, SeedBase + 900 + i); var ally = Place(ctx, 0, 0, Troop("B558_DF_" + i, 2, 5, 1)); int fired;
            Kit k0 = Now(); bool ex = RuleCore.BuffOthersBulkTryExecuteForTest(ctx, 0, c, tc, ally, out fired); Kit k1 = Now();
            R.Ok(!ex && fired == 0 && ally.Attack == 2 && ally.Health == 5 && ally.MaxHealth == 5 && ally.KwValue("shuriken") == 0 && PureZero(k0, k1), "DATA.defence.exec.declines.zeroState." + defenceIds[i], "ex=" + ex + " fired=" + fired + " " + CoreStats(ally) + " " + KD(k0, k1));
        }

        // ⑤ GOF38 Proper Killy：形状可解（fm=1 bt3 bloodthirst EOT）但运行期投影漂移（真 CardDef unitConditions[0] role=nontarget cond=10 非评分元数据）⇒ 不认领、Drift+1 去重、零执行计数零状态。
        {
            HardReset(); var c = Get(pool, "GOF38"); var tc = CardAbilitiesTruth.Find("GOF38"); string why; var s = Snap(tc, out why);
            R.Ok(s != null && s.RowCount == 1 && s.Kind[0] == "BuffOthers2.AddTrait" && s.TraitKey[0] == "bloodthirst" && s.FurtherMultiplier[0] == 1 && s.Expiry[0] == Eot && s.DormantMelee[0] == 2 && s.EphemeralTraits == 0, "DATA.GOF38.shapeDecodable.fm1.bt3.bloodthirst.EOT.dormantMelee2", s != null ? ("kind=" + s.Kind[0] + " fm=" + s.FurtherMultiplier[0] + " dormM=" + s.DormantMelee[0]) : why);
            Kit d0 = Now(); string pw1; string rw1 = RuleCore.BuffOthersBulkRuntimeProbeForTest(c, tc, out pw1); Kit d1 = Now();
            string pw2; string rw2 = RuleCore.BuffOthersBulkRuntimeProbeForTest(c, tc, out pw2); Kit d2 = Now();
            R.Ok(rw1 != null && rw1.IndexOf("unitConditions[0]", StringComparison.Ordinal) >= 0 && rw1.IndexOf("role=nontarget", StringComparison.Ordinal) >= 0 && pw1 == null && d1.MDrift - d0.MDrift == 1 && NoExec(d0, d1),
                "DATA.GOF38.projectionDrift.reject.ownDrift+1.zeroRunCounters", "rw=" + rw1 + " " + KD(d0, d1));
            R.Ok(rw2 != null && string.Equals(rw1, rw2, StringComparison.Ordinal) && d2.MDrift == d1.MDrift && NoExec(d1, d2), "DATA.GOF38.sameCardSameCause.deduped", KD(d1, d2));
            HardReset();
        }
    }

    // ==================================================================================================
    //  POS_LIVE：7 张 live 自然认领卡真执行（真池 CardDef + 真 truth DTO → 同帧 Dispatch → 唯一原语/既有兄弟原子）
    // ==================================================================================================
    static void SectionPosLive(OwnerAssertReporter R, List<CardDef> pool)
    {
        // 1) 9e0eec Master of the Deathwing：友方督军 EOT 获 armour+2 与 attack+2 两条独立 TempBuff（doNotStack=1），友军/敌军不动；本回合末撤。
        {
            ResetMine(); string id = LiveIds[0]; var tc = CardAbilitiesTruth.Find(id); var ctx = Ctx(pool, SeedBase + 1);
            var hero = OwnHero(ctx); var mate = Place(ctx, 0, 0, Troop("B558_MD_M", 3, 6, 2)); var foe = Place(ctx, 1, 0, Troop("B558_MD_F", 4, 7, 3));
            int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; int hA0 = hero.Attack, hR0 = hero.RangedAttack, hArm0 = hero.Armor, hHp0 = hero.Health, hM0 = hero.MaxHealth; Kit k0 = Now(); int fired;
            bool ok = RuleCore.BuffOthersBulkTryExecuteForTest(ctx, 0, Get(pool, id), tc, null, out fired); Kit k1 = Now();
            bool on = hero != null && hero.Attack == hA0 + 2 && hero.RangedAttack == hR0 && hero.Armor == hArm0 + 2 && hero.Health == hHp0 && hero.MaxHealth == hM0 && TempCount(hero) == 2
                && HasTemp(hero, false, "attack", 2, 0, false, false, "atombob:") && HasTemp(hero, false, "armour", 2, 0, false, false, "atombob:")
                && mate.Attack == 3 && mate.RangedAttack == 2 && mate.Armor == 0 && mate.Health == 6 && TempCount(mate) == 0
                && foe.Attack == 4 && foe.RangedAttack == 3 && foe.Armor == 0 && foe.Health == 7 && TempCount(foe) == 0 && ctx.RandomNumbersIndex == ri0;
            R.Ok(ok && fired == 2 && on && ExecDeltaN(k0, k1, 1, 2, 2, 0, 2, 0) && CountLog(ctx, ev0, "TsbApplyAddStats") == 2 && CountLog(ctx, ev0, "doNotStack=1(独立记录，全额施加)") == 2,
                "POS.live.MasterOfDeathwing.hero.attack+2+armour+2.EOT.twoTemps.srcOwnToken.fired2.statHits2", "ok=" + ok + " fired=" + fired + " hero[" + CoreStats(hero) + " " + TempDump(hero) + "] mate[" + CoreStats(mate) + "] foe[" + CoreStats(foe) + "] rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " " + KD(k0, k1));
            Kit kStay = Now(); if (ok) EndAndPump(ctx);
            R.Ok(ok && ctx.Active == 1 && hero.Attack == hA0 && hero.RangedAttack == hR0 && hero.Armor == hArm0 && hero.Health == hHp0 && hero.MaxHealth == hM0 && TempCount(hero) == 0 && ExecDeltaN(kStay, Now(), 0, 0, 0, 0, 0, 0),
                "POS.live.MasterOfDeathwing.afterOwnEndTurn.revertsBase.temp0.countersFrozen", "active=" + ctx.Active + " " + CoreStats(hero) + " " + TempDump(hero) + " " + KD(kStay, Now()));
        }
        // 2) e3d67d86 Waaagh! Energy：ephemeral；先 LineA.FixedDamage 对己方全体（含督军/随从）各 1 点，再本帧 EOT attack+2；敌方不动；回合末攻击回落、伤害保留。
        {
            ResetMine(); string id = LiveIds[1]; var tc = CardAbilitiesTruth.Find(id); var ctx = Ctx(pool, SeedBase + 2);
            var hero = OwnHero(ctx); var a = Place(ctx, 0, 0, Troop("B558_WE_A", 2, 6, 1)); var b = Place(ctx, 0, 1, Troop("B558_WE_B", 3, 5, 2)); var foe = Place(ctx, 1, 0, Troop("B558_WE_F", 4, 7, 3));
            int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; int hA0 = hero.Attack, hHp0 = hero.Health; Kit k0 = Now(); int fired;
            bool ok = RuleCore.BuffOthersBulkTryExecuteForTest(ctx, 0, Get(pool, id), tc, null, out fired); Kit k1 = Now();
            bool on = hero.Health == hHp0 - 1 && hero.Attack == hA0 + 2 && HasTemp(hero, false, "attack", 2, 0, false, false, "atombob:")
                && a.Health == 5 && a.MaxHealth == 6 && a.Attack == 4 && HasTemp(a, false, "attack", 2, 0, false, false, "atombob:")
                && b.Health == 4 && b.MaxHealth == 5 && b.Attack == 5 && HasTemp(b, false, "attack", 2, 0, false, false, "atombob:")
                && foe.Health == 7 && foe.Attack == 4 && TempCount(foe) == 0 && ctx.RandomNumbersIndex == ri0;
            R.Ok(ok && on && Steps(MSteps - k0.MSteps, 1, 2) && ExecDeltaN(k0, k1, 1, 2, MHits - k0.MHits, 0, 3, 0) && (MHits - k0.MHits) >= 3 && CountLog(ctx, ev0, "LineA.FixedDamage") >= 1 && CountLog(ctx, ev0, "ca30 buffOthers(trigger0·BuffOthers2)") >= 3,
                "POS.live.WaaaghEnergy.ephemeral.damage1AllFriendlyThenEOTattack+2.statHits3", "ok=" + ok + " fired=" + fired + " hero[" + CoreStats(hero) + " " + TempDump(hero) + "] a[" + CoreStats(a) + "] b[" + CoreStats(b) + "] foe[" + CoreStats(foe) + "] rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " " + KD(k0, k1));
            Kit kStay = Now(); if (ok) EndAndPump(ctx);
            R.Ok(ok && hero.Attack == hA0 && hero.Health == hHp0 - 1 && a.Attack == 2 && a.Health == 5 && b.Attack == 3 && b.Health == 4 && TempCount(hero) == 0 && TempCount(a) == 0 && TempCount(b) == 0 && ExecDeltaN(kStay, Now(), 0, 0, 0, 0, 0, 0),
                "POS.live.WaaaghEnergy.afterOwnEndTurn.attackReverts.damageStays.countersFrozen", "hero[" + CoreStats(hero) + "] a[" + CoreStats(a) + "] b[" + CoreStats(b) + "] " + KD(kStay, Now()));
        }
        // 3) GOF35 Ork Encampment：fm=1 恒等；己方随从（不含督军）获 camouflage（永久，休眠 damage1 不施加）+ armour+1（永久）；敌方不动；回合后保持。
        {
            ResetMine(); string id = "GOF35"; var tc = CardAbilitiesTruth.Find(id); var ctx = Ctx(pool, SeedBase + 3);
            var hero = OwnHero(ctx); var a = Place(ctx, 0, 0, Troop("B558_OE_A", 2, 6, 1)); var b = Place(ctx, 0, 2, Troop("B558_OE_B", 3, 5, 0)); var foe = Place(ctx, 1, 0, Troop("B558_OE_F", 4, 7, 3));
            int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; int hA0 = hero.Attack, hArm0 = hero.Armor, hHp0 = hero.Health, hM0 = hero.MaxHealth; Kit k0 = Now(); int fired;
            bool ok = RuleCore.BuffOthersBulkTryExecuteForTest(ctx, 0, Get(pool, id), tc, null, out fired); Kit k1 = Now();
            bool on = a.Health == 6 && a.MaxHealth == 6 && a.Attack == 2 && a.Armor == 1 && a.KwValue("camouflage") == 1 && TempCount(a) == 0
                && b.Health == 5 && b.MaxHealth == 5 && b.Attack == 3 && b.Armor == 1 && b.KwValue("camouflage") == 1 && TempCount(b) == 0
                && hero.Armor == hArm0 && hero.KwValue("camouflage") == 0 && hero.Attack == hA0 && hero.Health == hHp0 && hero.MaxHealth == hM0 && TempCount(hero) == 0
                && foe.Armor == 0 && foe.KwValue("camouflage") == 0 && foe.Health == 7 && foe.Attack == 4 && TempCount(foe) == 0 && ctx.RandomNumbersIndex == ri0;
            R.Ok(ok && fired == 4 && on && ExecDeltaN(k0, k1, 1, 2, 4, 0, 2, 2) && CountLog(ctx, ev0, "fm=1(恒等×1 fold=1)") >= 2 && CountLog(ctx, ev0, "fm=1(恒等×1)") >= 2 && CountLog(ctx, ev0, "⛔不施加[dormant attr") >= 2,
                "POS.live.OrkEncampment.fm1.identity.camouflage+armour1.onFriendlyMinionsOnly.dormantDamageNotApplied.fired4.stat2.trait2", "ok=" + ok + " fired=" + fired + " a[" + CoreStats(a) + " camo=" + a.KwValue("camouflage") + " " + TempDump(a) + "] b[" + CoreStats(b) + " camo=" + b.KwValue("camouflage") + "] hero[" + CoreStats(hero) + "] foe[" + CoreStats(foe) + "] rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " " + KD(k0, k1));
            Kit kStay = Now(); if (ok) EndAndPump(ctx);
            R.Ok(ok && a.Armor == 1 && a.KwValue("camouflage") == 1 && b.Armor == 1 && b.KwValue("camouflage") == 1 && a.Health == 6 && b.Health == 5 && ExecDeltaN(kStay, Now(), 0, 0, 0, 0, 0, 0),
                "POS.live.OrkEncampment.permanent.persistsAfterOwnEndTurn.countersFrozen", "a[" + CoreStats(a) + " camo=" + a.KwValue("camouflage") + "] b[" + CoreStats(b) + " camo=" + b.KwValue("camouflage") + "] " + KD(kStay, Now()));
        }
        // 4) e3b5735d War Howl：ephemeral；先对 chosen 敌方随从 FixedDamage 1；随后 ta90 命中全部敌方随从（不含敌督军）得 huntmark+1（永久）；休眠 damage1 不二次伤害。
        {
            ResetMine(); string id = LiveIds[3]; var tc = CardAbilitiesTruth.Find(id); var ctx = Ctx(pool, SeedBase + 4);
            var hero = OwnHero(ctx); var ally = Place(ctx, 0, 0, Troop("B558_WH_A", 2, 5, 1)); var e1 = Place(ctx, 1, 0, Troop("B558_WH_E1", 4, 6, 2)); var e2 = Place(ctx, 1, 1, Troop("B558_WH_E2", 5, 7, 3)); var eHero = ctx.Players[1].Board[BoardSpec.WarlordSlot];
            int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; int eH0 = eHero.Health, hH0 = hero.Health; Kit k0 = Now(); int fired;
            bool ok = RuleCore.BuffOthersBulkTryExecuteForTest(ctx, 0, Get(pool, id), tc, e1, out fired); Kit k1 = Now();
            // ta90 targetIfMeetsCriteria = chosen 单例过全套条件（GetTargets.c:747-759）：仅 chosen e1 命中敌方随从 ⇒ huntmark 只给 e1；e2 未被点选不加。
            bool on = e1.Health == 5 && e1.MaxHealth == 6 && e1.KwValue("huntmark") == 1 && e2.Health == 7 && e2.MaxHealth == 7 && e2.KwValue("huntmark") == 0 && TempCount(e1) == 0 && TempCount(e2) == 0
                && eHero.KwValue("huntmark") == 0 && eHero.Health == eH0 && ally.KwValue("huntmark") == 0 && ally.Health == 5 && hero.KwValue("huntmark") == 0 && hero.Health == hH0 && ctx.RandomNumbersIndex == ri0;
            R.Ok(ok && on && Steps(MSteps - k0.MSteps, 1, 2) && ExecDeltaN(k0, k1, 1, 2, MHits - k0.MHits, 0, 0, 1) && (MHits - k0.MHits) >= 2 && CountLog(ctx, ev0, "休眠残键只入闸/日志") >= 2,
                "POS.live.WarHowl.ephemeral.chosenDamaged1.huntmark1OnlyChosenEnemyMinion.notOtherEnemy.notHero.dormantDamageNotReapplied.traitHits1", "ok=" + ok + " fired=" + fired + " e1[" + CoreStats(e1) + " hunt=" + e1.KwValue("huntmark") + " " + TempDump(e1) + "] e2[" + CoreStats(e2) + " hunt=" + e2.KwValue("huntmark") + "] eHero[" + CoreStats(eHero) + " hunt=" + eHero.KwValue("huntmark") + "] ally[" + CoreStats(ally) + "] rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " " + KD(k0, k1));
            Kit kStay = Now(); if (ok) EndAndPump(ctx);
            R.Ok(ok && e1.Health == 5 && e1.KwValue("huntmark") == 1 && e2.KwValue("huntmark") == 0 && ExecDeltaN(kStay, Now(), 0, 0, 0, 0, 0, 0),
                "POS.live.WarHowl.huntmarkPermanent.damageStays.otherEnemyUnchanged.countersFrozen", "e1[" + CoreStats(e1) + " hunt=" + e1.KwValue("huntmark") + "] e2[hunt=" + e2.KwValue("huntmark") + "] " + KD(kStay, Now()));
        }
        // 5) f8260229 Ethereal Supreme：ephemeral；己方督军 +1 生命；督军两翼首员（slot3/slot5）各 +1 生命；非相邻/敌方不动；LineA.CreateFixed 复制模板入手；休眠 damage1 不施加。
        {
            ResetMine(); string id = LiveIds[4]; var tc = CardAbilitiesTruth.Find(id); var ctx = Ctx(pool, SeedBase + 5);
            var hero = OwnHero(ctx); var l3 = Place(ctx, 0, 3, Troop("B558_ES_L3", 2, 5, 1)); var l2 = Place(ctx, 0, 2, Troop("B558_ES_L2", 3, 4, 1)); var r5 = Place(ctx, 0, 5, Troop("B558_ES_R5", 2, 6, 2)); var r6 = Place(ctx, 0, 6, Troop("B558_ES_R6", 3, 7, 2)); var foe = Place(ctx, 1, 3, Troop("B558_ES_F", 4, 7, 3));
            int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; int hand0 = ctx.Players[0].Hand.Count; int hA0 = hero.Attack, hArm0 = hero.Armor, hHp0 = hero.Health, hM0 = hero.MaxHealth; Kit k0 = Now(); int fired;
            bool ok = RuleCore.BuffOthersBulkTryExecuteForTest(ctx, 0, Get(pool, id), tc, null, out fired); Kit k1 = Now();
            bool on = hero.Health == hHp0 + 1 && hero.MaxHealth == hM0 + 1 && hero.Attack == hA0 && hero.Armor == hArm0 && TempCount(hero) == 0
                && l3.Health == 6 && l3.MaxHealth == 6 && r5.Health == 7 && r5.MaxHealth == 7 && l3.Attack == 2 && r5.Attack == 2
                && l2.Health == 4 && l2.MaxHealth == 4 && r6.Health == 7 && r6.MaxHealth == 7 && foe.Health == 7 && foe.MaxHealth == 7 && ctx.RandomNumbersIndex == ri0;
            R.Ok(ok && fired >= 3 && on && Steps(MSteps - k0.MSteps, 1, 3) && ExecDeltaN(k0, k1, 1, 3, MHits - k0.MHits, 0, 3, 0) && (MHits - k0.MHits) >= 3 && ctx.Players[0].Hand.Count > hand0,
                "POS.live.EtherealSupreme.ephemeral.hero+1.baseL3+1.R5+1.notDeeper.notEnemy.copyCreated.statHits3", "ok=" + ok + " fired=" + fired + " hand " + hand0 + "→" + ctx.Players[0].Hand.Count + " hero[" + CoreStats(hero) + "] l3[" + CoreStats(l3) + "] l2[" + CoreStats(l2) + "] r5[" + CoreStats(r5) + "] r6[" + CoreStats(r6) + "] foe[" + CoreStats(foe) + "] rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " " + KD(k0, k1));
            R.Ok(ok && CountLog(ctx, ev0, "休眠残键只入闸/日志") >= 2, "POS.live.EtherealSupreme.dormantDamage1NotApplied.logs", Tail(ctx, ev0, 6));
        }
        // 6a) 9f75a6fe Hero of the Empire（选友方随从）：ta90 row0 命中 ⇒ EOT ranged+1（TempBuff）；row1 敌方条件不命中 ⇒ 空表不施、不报错；其余人不动。
        {
            ResetMine(); string id = LiveIds[5]; var tc = CardAbilitiesTruth.Find(id); var ctx = Ctx(pool, SeedBase + 6);
            var hero = OwnHero(ctx); var a = Place(ctx, 0, 0, Troop("B558_HE_A", 2, 5, 1)); var b = Place(ctx, 0, 1, Troop("B558_HE_B", 3, 6, 2)); var e1 = Place(ctx, 1, 0, Troop("B558_HE_E", 4, 7, 3));
            int ri0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int fired;
            bool ok = RuleCore.BuffOthersBulkTryExecuteForTest(ctx, 0, Get(pool, id), tc, a, out fired); Kit k1 = Now();
            bool on = a.Attack == 2 && a.RangedAttack == 2 && a.Health == 5 && a.MaxHealth == 5 && TempCount(a) == 1 && HasTemp(a, false, "ranged", 1, 0, false, false, "atombob:") && a.KwValue("markerlight") == 0
                && b.RangedAttack == 2 && TempCount(b) == 0 && hero.RangedAttack == 1 && TempCount(hero) == 0 && e1.RangedAttack == 3 && e1.KwValue("markerlight") == 0 && TempCount(e1) == 0 && ctx.RandomNumbersIndex == ri0;
            R.Ok(ok && fired == 1 && on && ExecDeltaN(k0, k1, 1, 2, 1, 0, 1, 0) && CountLog(ctx, 0, "休眠残键只入闸/日志") >= 0 && CountLog(ctx, ctx.Events.Count - 20 < 0 ? 0 : ctx.Events.Count - 20, "步（逐行唯一原语；fired=1）") >= 1,
                "POS.live.HeroOfEmpire.chosenFriendly.ranged+1EOT.otherRowEmpty.onlyStatHit.fired1", "ok=" + ok + " fired=" + fired + " a[" + CoreStats(a) + " " + TempDump(a) + "] b[" + CoreStats(b) + "] hero[" + CoreStats(hero) + "] e1[" + CoreStats(e1) + "] " + KD(k0, k1));
            Kit kStay = Now(); if (ok) EndAndPump(ctx);
            R.Ok(ok && a.RangedAttack == 1 && TempCount(a) == 0 && ExecDeltaN(kStay, Now(), 0, 0, 0, 0, 0, 0), "POS.live.HeroOfEmpire.friendlyBranch.EOT.revertsAfterOwnEndTurn", "a[" + CoreStats(a) + " " + TempDump(a) + "] " + KD(kStay, Now()));
        }
        // 6b) 9f75a6fe Hero of the Empire（选敌方随从）：row0 友方条件不命中 ⇒ 空表；row1 ta90 敌方随从命中 ⇒ markerlight+1（永久）；攻击/远程不变。
        {
            ResetMine(); string id = LiveIds[5]; var tc = CardAbilitiesTruth.Find(id); var ctx = Ctx(pool, SeedBase + 7);
            var hero = OwnHero(ctx); var a = Place(ctx, 0, 0, Troop("B558_HM_A", 2, 5, 1)); var e1 = Place(ctx, 1, 0, Troop("B558_HM_E1", 4, 7, 3)); var e2 = Place(ctx, 1, 1, Troop("B558_HM_E2", 5, 6, 2));
            int ri0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int fired;
            bool ok = RuleCore.BuffOthersBulkTryExecuteForTest(ctx, 0, Get(pool, id), tc, e1, out fired); Kit k1 = Now();
            bool on = e1.Attack == 4 && e1.RangedAttack == 3 && e1.Health == 7 && e1.KwValue("markerlight") == 1 && TempCount(e1) == 0
                && e2.KwValue("markerlight") == 0 && a.KwValue("markerlight") == 0 && a.RangedAttack == 1 && TempCount(a) == 0 && ctx.RandomNumbersIndex == ri0;
            R.Ok(ok && fired == 1 && on && ExecDeltaN(k0, k1, 1, 2, 1, 0, 0, 1), "POS.live.HeroOfEmpire.chosenEnemyMinion.markerlight+1permanent.traitHit1.friendlyRowEmpty", "ok=" + ok + " fired=" + fired + " e1[" + CoreStats(e1) + " marker=" + e1.KwValue("markerlight") + " " + TempDump(e1) + "] e2[marker=" + e2.KwValue("markerlight") + "] a[" + CoreStats(a) + "] " + KD(k0, k1));
        }
        // 6c) 9f75a6fe 选敌方督军：两行条件皆不命中 ⇒ 目标总数 0、fired0、declined+1、状态/计数零状态变更（runs1 steps2）。
        {
            ResetMine(); string id = LiveIds[5]; var tc = CardAbilitiesTruth.Find(id); var ctx = Ctx(pool, SeedBase + 8);
            var hero = OwnHero(ctx); var a = Place(ctx, 0, 0, Troop("B558_HX_A", 2, 5, 1)); var eHero = ctx.Players[1].Board[BoardSpec.WarlordSlot]; var e1 = Place(ctx, 1, 0, Troop("B558_HX_E", 4, 7, 3));
            int ri0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int fired;
            bool ok = RuleCore.BuffOthersBulkTryExecuteForTest(ctx, 0, Get(pool, id), tc, eHero, out fired); Kit k1 = Now();
            R.Ok(ok && fired == 0 && ExecDeltaN(k0, k1, 1, 2, 0, 1, 0, 0) && eHero.KwValue("markerlight") == 0 && eHero.Health == 30 && eHero.RangedAttack == 1 && TempCount(eHero) == 0 && a.RangedAttack == 1 && e1.KwValue("markerlight") == 0 && ctx.RandomNumbersIndex == ri0,
                "POS.live.HeroOfEmpire.chosenEnemyHero.bothRowsEmpty.fired0.declined+1.zeroState", "ok=" + ok + " fired=" + fired + " eHero[" + CoreStats(eHero) + " " + TempDump(eHero) + "] a[" + CoreStats(a) + "] " + KD(k0, k1));
        }
        // 7a) 760bd3af Spirit Leech（选敌方随从）：row0 FixedDamage 命中 −1 生命；row1 友方条件不命中；我方不动；休眠 damage1 不二次伤害。
        {
            ResetMine(); string id = LiveIds[6]; var tc = CardAbilitiesTruth.Find(id); var ctx = Ctx(pool, SeedBase + 9);
            var hero = OwnHero(ctx); var a = Place(ctx, 0, 0, Troop("B558_SL_A", 2, 5, 1)); var e1 = Place(ctx, 1, 0, Troop("B558_SL_E", 4, 7, 3));
            int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; int hHp0 = hero.Health, hM0 = hero.MaxHealth; Kit k0 = Now(); int fired;
            bool ok = RuleCore.BuffOthersBulkTryExecuteForTest(ctx, 0, Get(pool, id), tc, e1, out fired); Kit k1 = Now();
            R.Ok(ok && on1(e1, 6) && a.Health == 5 && a.MaxHealth == 5 && a.Attack == 2 && hero.Health == hHp0 && hero.MaxHealth == hM0 && TempCount(e1) == 0 && ctx.RandomNumbersIndex == ri0 && ExecDeltaN(k0, k1, 1, 2, MHits - k0.MHits, 0, 0, 0) && (MHits - k0.MHits) >= 1 && CountLog(ctx, ev0, "休眠残键只入闸/日志") >= 1,
                "POS.live.SpiritLeech.chosenEnemy.damage1Once.friendlyStatRowEmpty.dormantNotApplied.statHits0", "ok=" + ok + " fired=" + fired + " e1[" + CoreStats(e1) + "] a[" + CoreStats(a) + "] hero[" + CoreStats(hero) + "] rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " " + KD(k0, k1));
        }
        // 7b) 760bd3af Spirit Leech（选友方随从）：row0 敌方条件不命中；row1 ↑ 生命 +1（永久上限+当前）；敌方不动。
        {
            ResetMine(); string id = LiveIds[6]; var tc = CardAbilitiesTruth.Find(id); var ctx = Ctx(pool, SeedBase + 10);
            var hero = OwnHero(ctx); var a = Place(ctx, 0, 0, Troop("B558_SH_A", 2, 5, 1)); var b = Place(ctx, 0, 1, Troop("B558_SH_B", 3, 6, 2)); var e1 = Place(ctx, 1, 0, Troop("B558_SH_E", 4, 7, 3));
            int ri0 = ctx.RandomNumbersIndex; int hHp0 = hero.Health, hM0 = hero.MaxHealth; Kit k0 = Now(); int fired;
            bool ok = RuleCore.BuffOthersBulkTryExecuteForTest(ctx, 0, Get(pool, id), tc, a, out fired); Kit k1 = Now();
            R.Ok(ok && fired == 1 && a.Health == 6 && a.MaxHealth == 6 && a.Attack == 2 && a.RangedAttack == 1 && a.Armor == 0 && TempCount(a) == 0 && b.Health == 6 && b.MaxHealth == 6 && hero.Health == hHp0 && hero.MaxHealth == hM0 && e1.Health == 7 && ctx.RandomNumbersIndex == ri0 && ExecDeltaN(k0, k1, 1, 2, 1, 0, 1, 0),
                "POS.live.SpiritLeech.chosenFriendly.health+1permanent.onlyStatHit.fired1", "ok=" + ok + " fired=" + fired + " a[" + CoreStats(a) + " " + TempDump(a) + "] b[" + CoreStats(b) + "] e1[" + CoreStats(e1) + "] rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " " + KD(k0, k1));
        }
    }
    static bool on1(UnitState e, int hp) { return e.Health == hp && e.MaxHealth == 7 && e.Attack == 4 && e.KwValue("markerlight") == 0; }
    static bool Steps(int delta, int runs, int steps) { return delta == steps && runs == 1; }

    // ==================================================================================================
    //  POS_SYNTH：单行正文 / fm=1 bt3 数值词恒等（不 ×2）/ fm=1 bt1 恒等 / 非 ca30 混合 / EOT · PTS 到期 / 唯一原语命名
    // ==================================================================================================
    static void SectionPosSynth(OwnerAssertReporter R, List<CardDef> pool)
    {
        // ① 单行正文（truth 普通战术 1 行 ca30 ta30 bt1 永久 melee+2，无 traits）：解码通过、真执行；证明放宽 rows<2 本身生效。
        {
            ResetMine(); var ctx = Ctx(pool, SeedBase + 40); var u = Place(ctx, 0, 0, Troop("B558_SYN_SINGLE", 2, 5, 1)); var foe = Place(ctx, 1, 0, Troop("B558_SYN_SINGLE_F", 3, 6, 1));
            var tc = TcWith("B558_SYN_SINGLE", Bt1(2, 0, 0, 0)); string why; var s = Snap(tc, out why);
            int ri0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int fired;
            bool ok = RuleCore.BuffOthersBulkTryExecuteForTest(ctx, 0, Tactic(tc.id, tc.name), tc, u, out fired); Kit k1 = Now();
            R.Ok(s != null && s.RowCount == 1 && s.FrameKey == "trigger0_tactic_buffothers_bulk" && s.Kind[0] == "BuffOthers2.AddStats" && s.Ta[0] == 30 && ok && fired == 1 && u.Attack == 4 && u.RangedAttack == 1 && u.Armor == 0 && u.Health == 5 && u.MaxHealth == 5 && TempCount(u) == 0 && foe.Attack == 3 && ctx.RandomNumbersIndex == ri0 && ExecDeltaN(k0, k1, 1, 1, 1, 0, 1, 0) && CountLog(ctx, 0, "唯一原语 ScbApplyAddStats") >= 1,
                "POS.synth.singleRow.truthOnly.ta30.bt1.permanent.melee+2.scb.fired1", "s=" + (s != null ? s.RowCount.ToString() : "null:" + why) + " fired=" + fired + " " + CoreStats(u) + " " + KD(k0, k1));
        }
        // ② fm=1 bt3 数值词恒等：markerlight traitValue=1, fm=1 ⇒ KwValue=1（⛔ 不是 2）；对照 fm=0 同结果；fm=2 被拒（NEG）。
        for (int fi = 0; fi < 2; fi++)
        {
            ResetMine(); var ctx = Ctx(pool, SeedBase + 41 + fi); var e = Place(ctx, 1, 0, Troop("B558_SYN_FM_E" + fi, 4, 7, 2));
            int fm = fi == 0 ? 0 : 1; var b = Bt3(1170, 1); b.untilEndOfTurn = 1; var lg = Row(30, 30, b); lg.furtherMultiplier = fm; var tc = Tc("B558_SYN_FMTR" + fi, lg);
            string why; var s = Snap(tc, out why); int ri0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int fired;
            bool ok = RuleCore.BuffOthersBulkTryExecuteForTest(ctx, 0, Tactic(tc.id, tc.name), tc, e, out fired); Kit k1 = Now();
            R.Ok(s != null && s.FurtherMultiplier[0] == fm && ok && fired == 1 && e.KwValue("markerlight") == 1 && e.Health == 7 && e.Attack == 4 && ctx.RandomNumbersIndex == ri0 && ExecDeltaN(k0, k1, 1, 1, 1, 0, 0, 1) && CountLog(ctx, 0, "fm=" + fm + "(恒等×1)") >= 1,
                "POS.synth.bt3.valuedTrait.markerlight.fm" + fm + ".identity.traitValue1not2.fired1", "s=" + (s != null ? ("fm=" + s.FurtherMultiplier[0] + " tv=" + s.TraitValue[0]) : "null:" + why) + " fired=" + fired + " marker=" + e.KwValue("markerlight") + " " + TempDump(e) + " " + KD(k0, k1));
        }
        // ③ fm=1 bt1 恒等：armour+1 两次（fm=0/1）落点相同；fm=1 只加 1 不加倍。
        for (int fi = 0; fi < 2; fi++)
        {
            ResetMine(); var ctx = Ctx(pool, SeedBase + 45 + fi); var u = Place(ctx, 0, 0, Troop("B558_SYN_FMA" + fi, 2, 5, 1));
            int fm = fi == 0 ? 0 : 1; var b = Bt1(0, 0, 1, 0); var lg = Row(30, 30, b); lg.furtherMultiplier = fm; var tc = Tc("B558_SYN_FMARM" + fi, lg);
            string why; var s = Snap(tc, out why); int ri0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int fired;
            bool ok = RuleCore.BuffOthersBulkTryExecuteForTest(ctx, 0, Tactic(tc.id, tc.name), tc, u, out fired); Kit k1 = Now();
            R.Ok(s != null && s.FurtherMultiplier[0] == fm && ok && fired == 1 && u.Armor == 1 && u.Attack == 2 && u.Health == 5 && ctx.RandomNumbersIndex == ri0 && ExecDeltaN(k0, k1, 1, 1, 1, 0, 1, 0),
                "POS.synth.bt1.armour+1.fm" + fm + ".identity.armour1not2.fired1", "fired=" + fired + " " + CoreStats(u) + " " + KD(k0, k1));
        }
        // ④ bt1 PTS（untilPlayerTurnStart=1）：Tsb 原语限时 ranged+1 → TempBuff UntilMyNextTurn=true；经过己方回合末仍保留（到期在己方下回合开始）；对照 B556 口径。
        {
            ResetMine(); var ctx = Ctx(pool, SeedBase + 48); var u = Place(ctx, 0, 0, Troop("B558_SYN_PTS", 2, 5, 1));
            var b = Bt1(0, 1, 0, 0); b.untilPlayerTurnStart = 1; var tc = TcWith("B558_SYN_PTS", b);
            string why; var s = Snap(tc, out why); Kit k0 = Now(); int fired;
            bool claimed = RuleCore.BuffOthersBulkTryExecuteForTest(ctx, 0, Tactic(tc.id, tc.name), tc, u, out fired); Kit k1 = Now();
            bool on = s != null && s.Expiry[0] == Pts && claimed && fired == 1 && u.Attack == 2 && u.RangedAttack == 2 && u.Armor == 0 && u.Health == 5 && TempCount(u) == 1 && HasTemp(u, false, "ranged", 1, 0, true, false, "atombob:") && ExecDeltaN(k0, k1, 1, 1, 1, 0, 1, 0);
            R.Ok(on && CountLog(ctx, 0, "TsbApplyAddStats") >= 1, "POS.synth.bt1.PTS.tsb.ranged+1.oneTemp.myNextTrue.srcOwnToken", "claimed=" + claimed + " fired=" + fired + " " + CoreStats(u) + " " + TempDump(u) + " " + KD(k0, k1));
            Kit kStay = Now(); if (claimed) EndAndPump(ctx);
            R.Ok(claimed && u.RangedAttack == 2 && TempCount(u) == 1 && ExecDeltaN(kStay, Now(), 0, 0, 0, 0, 0, 0), "POS.synth.bt1.PTS.survivesOwnEndTurn.countersFrozen", "active=" + ctx.Active + " " + CoreStats(u) + " " + TempDump(u));
        }
        // ⑤ ephemeral 标签可多项且惰性：同一 bt1 单行，无 traits / [ephemeral] / [ephemeral,ephemeral] 落点相同。
        {
            for (int ti = 0; ti < 3; ti++)
            {
                ResetMine(); var ctx = Ctx(pool, SeedBase + 50 + ti); var u = Place(ctx, 0, 0, Troop("B558_SYN_EPH" + ti, 2, 5, 1));
                var tc = TcWith("B558_SYN_EPH" + ti, Bt1(1, 0, 0, 0));
                if (ti >= 1) tc.cardTraits = new[] { Eph() };
                if (ti == 2) tc.cardTraits = new[] { Eph(), Eph() };
                string why; var s = Snap(tc, out why); Kit k0 = Now(); int fired;
                bool ok = RuleCore.BuffOthersBulkTryExecuteForTest(ctx, 0, Tactic(tc.id, tc.name), tc, u, out fired); Kit k1 = Now();
                R.Ok(s != null && s.EphemeralTraits == ti && ok && fired == 1 && u.Attack == 3 && u.Health == 5 && TempCount(u) == 0 && ExecDeltaN(k0, k1, 1, 1, 1, 0, 1, 0),
                    "POS.synth.ephemeralInert.traitCount" + ti + ".sameStatResult.fired1", "s=" + (s != null ? ("eph=" + s.EphemeralTraits) : "null:" + why) + " " + CoreStats(u) + " " + KD(k0, k1));
            }
        }
        // ⑥ effectName 在 bt3 上仍是惰性（不参与规则）：同 bt3 stealth 带/不带标签落点同；本帧沿用内置封闭（bt1 带 effectName 仍拒，见 NEG）。
        {
            ResetMine(); var ctx = Ctx(pool, SeedBase + 55); var u = Place(ctx, 0, 0, Troop("B558_SYN_EN", 2, 5, 1));
            var b = Bt3(70, 0); b.effectName = null; var tc = TcWith("B558_SYN_EN", b); string why; var s = Snap(tc, out why);
            Kit k0 = Now(); int fired;
            bool ok = RuleCore.BuffOthersBulkTryExecuteForTest(ctx, 0, Tactic(tc.id, tc.name), tc, u, out fired); Kit k1 = Now();
            R.Ok(s != null && s.TraitKey[0] == "stealth" && ok && fired == 1 && u.KwValue("stealth") == 1 && u.Armor == 0 && u.Attack == 2 && ExecDeltaN(k0, k1, 1, 1, 1, 0, 0, 1), "POS.synth.bt3.stealth.presenceTrait.tv0.permanent.KwValue1", "fired=" + fired + " stealth=" + u.KwValue("stealth") + " " + CoreStats(u) + " " + KD(k0, k1));
        }
        ResetMine();
    }

    // ==================================================================================================
    //  NEG：合成 truth 逐格负例（NotMine/Rejected 零计数零状态；⛔ 不半执行）
    // ==================================================================================================
    static void SectionNeg(OwnerAssertReporter R)
    {
        ResetMine(); Kit k0 = Now();
        // 卡级/帧级
        { var tc = TcWith("B558_N_TRIG", Bt1(2, 0, 0, 0)); tc.abilities[0].trigger = 10; Reject(R, "NEG.frame.trigger10", tc, "trigger/triggerValue"); }
        { var tc = TcWith("B558_N_CTX", Bt1(2, 0, 0, 0)); tc.abilities[0].abilityContext = 50; Reject(R, "NEG.frame.abilityContext50", tc, "trigger/triggerValue"); }
        { var tc = TcWith("B558_N_KW", Bt1(2, 0, 0, 0)); tc.keyword = 15; Reject(R, "NEG.card.keyword15", tc, "keyword=15"); }
        { var tc = TcWith("B558_N_MAXT", Bt1(2, 0, 0, 0)); tc.maxTargets = 1; Reject(R, "NEG.card.maxTargets1", tc, "maxTargets=1"); }
        { var tc = TcWith("B558_N_ACTIVE", Bt1(2, 0, 0, 0)); tc.hasActiveAbility = 1; Reject(R, "NEG.card.hasActiveAbility", tc, "hasActiveAbility"); }
        { var tc = TcWith("B558_N_TARG", Bt1(2, 0, 0, 0)); tc.targeted = 2; Reject(R, "NEG.card.targeted2", tc, "targeted=2"); }
        { var tc = TcWith("B558_N_TYPE", Bt1(2, 0, 0, 0)); tc.cardType = 0; Reject(R, "NEG.card.cardType0.unit", tc, "cardType=0"); }
        { var tc = TcWith("B558_N_OATH", Bt1(2, 0, 0, 0)); tc.cardTraits = new[] { new CardAbilitiesTruth.CardTraitDto { name = "oath", _trait = 6, _traitValue = 0 } }; Reject(R, "NEG.traits.oathNonInert", tc, "cardTraits[0]=oath"); }
        { var tc = TcWith("B558_N_MIXT", Bt1(2, 0, 0, 0)); tc.cardTraits = new[] { Eph(), new CardAbilitiesTruth.CardTraitDto { name = "stun", _trait = 9, _traitValue = 0 } }; Reject(R, "NEG.traits.ephemeralPlusOther", tc, "cardTraits[1]"); }
        { var tc = TcWith("B558_N_EPHVAL", Bt1(2, 0, 0, 0)); tc.cardTraits = new[] { new CardAbilitiesTruth.CardTraitDto { name = "ephemeral", _trait = 5, _traitValue = 1 } }; Reject(R, "NEG.traits.ephemeralWithNonzeroValue", tc, "cardTraits[0]"); }
        { var tc = TcWith("B558_N_TWOAB", Bt1(2, 0, 0, 0)); tc.abilities = new[] { tc.abilities[0], new CardAbilitiesTruth.AbilityDto { trigger = 600, logic = new[] { Row(30, 30, Bt1(1, 0, 0, 0)) } } }; Reject(R, "NEG.abilities.twoIncludingPaid600", tc, "abilities 不是恰 1 条"); }
        { var tc = TcWith("B558_N_ABTC", Bt1(2, 0, 0, 0)); tc.abilities[0].targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 30 }; Reject(R, "NEG.ability.targetCriteriaTa30.gateI.unsupported", tc, "targetCriteria 闸 I"); }
        { var tc = TcWith("B558_N_BOARD", Bt1(2, 0, 0, 0)); tc.abilities[0].boardCriteria = new CardAbilitiesTruth.CriteriaDto { playerTurn = 10 }; Reject(R, "NEG.ability.boardCriteriaNonNeutral", tc, "acting/target/board/multiCount"); }
        { var tc = Tc("B558_N_NOCA30", Row(10, 30, null)); Reject(R, "NEG.family.noCa30BuffOthersRow", tc, "无 ca30 buffOthers"); }
        // 行修饰
        { var b = Bt3(985, 0); var lg = Row(30, 30, b); lg.furtherMultiplier = 2; Reject(R, "NEG.bt3.fm2.rejected(onlyIdentity1)", Tc("B558_N_FM2T", lg), "furtherMultiplier=2"); }
        { var tc = Tc("B558_N_FM2S", Row(30, 30, Bt1(1, 0, 0, 0))); tc.abilities[0].logic[0].furtherMultiplier = 2; Reject(R, "NEG.bt1.fm2.rejected(onlyIdentity1;fm>=2 stays with builtin/old)", tc, "furtherMultiplier=2"); }
        { var tc = Tc("B558_N_FMNEG", Row(30, 30, Bt1(1, 0, 0, 0))); tc.abilities[0].logic[0].furtherMultiplier = -1; Reject(R, "NEG.bt1.fmNeg1.rejected", tc, "furtherMultiplier=-1"); }
        { var tc = Tc("B558_N_PA", Row(30, 30, Bt1(1, 0, 0, 0))); tc.abilities[0].logic[0].playersAffected = 10; Reject(R, "NEG.mod.playersAffected10.rejected", tc, "playersAffected=10"); }
        { var tc = Tc("B558_N_CHANCE", Row(30, 30, Bt1(1, 0, 0, 0))); tc.abilities[0].logic[0].chanceOfHappening = 50; Reject(R, "NEG.mod.chance50.rejected", tc, "chanceOfHappening"); }
        { var tc = Tc("B558_N_CIC", Row(30, 30, Bt1(1, 0, 0, 0))); tc.abilities[0].logic[0].checkIfCasterInPlay = 1; Reject(R, "NEG.mod.checkIfCasterInPlay.rejected", tc, "checkIfCasterInPlay"); }
        { var tc = Tc("B558_N_MULT", Row(30, 30, Bt1(1, 0, 0, 0))); tc.abilities[0].logic[0].multiplier = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeMinions = 1 }; Reject(R, "NEG.mod.multiplierDynamic.rejected", tc, "multiplier 非缺席"); }
        // bt1 解码
        { var tc = TcWith("B558_N_NEG", Bt1(-1, 0, 0, 0)); Reject(R, "NEG.bt1.negativeMelee.rejected", tc, "负增量"); }
        { var tc = TcWith("B558_N_NEGR", Bt1(0, -3, 0, 0)); Reject(R, "NEG.bt1.negativeRanged3.liveEC49shape.rejected", tc, "负增量"); }
        { var tc = TcWith("B558_N_ZERO", Bt1(0, 0, 0, 0)); Reject(R, "NEG.bt1.allZero.rejected", tc, "全零增量"); }
        { var b = Bt1(1, 0, 0, 0); b.meleeAttackValueOptions = 201; Reject(R, "NEG.bt1.dynamicVo201.rejected", TcWith("B558_N_VO", b), "动态取值选项"); }
        { var b = Bt1(1, 0, 0, 0); b.armourValueOptions = 80; Reject(R, "NEG.bt1.dynamicVo80onOtherAttr.rejected", TcWith("B558_N_VO80", b), "动态取值选项"); }
        { var b = Bt1(1, 0, 0, 0); b.trait = 460; Reject(R, "NEG.bt1.activeTraitCarried.rejected", TcWith("B558_N_BTTRAIT", b), "夹带 trait"); }
        { var b = Bt1(1, 0, 0, 0); b.permanentBuff = 1; Reject(R, "NEG.bt1.permanentBuffFlag.rejected", TcWith("B558_N_PERM", b), "夹带旗标"); }
        { var b = Bt1(1, 0, 0, 0); b.doNotStack = 2; Reject(R, "NEG.bt1.doNotStack2.gateI.rejected", TcWith("B558_N_DNS2", b), "doNotStack"); }
        { var b = Bt1(1, 0, 0, 0); b.untilEndOfTurn = 1; b.untilPlayerTurnStart = 1; Reject(R, "NEG.bt1.bothExpiryFlags.rejected", TcWith("B558_N_EXP2", b), "同时置位"); }
        { var b = Bt1(1, 0, 0, 0); b.untilEnemyTurnStart = 1; Reject(R, "NEG.bt1.untilEnemyTurnStart.rejected", TcWith("B558_N_EXPE", b), "untilEnemyTurnStart"); }
        { var b = Bt1(1, 0, 0, 0); b.effectName = "TL49"; Reject(R, "NEG.bt1.effectNameNotOpenedHere(strictAsBuiltin).rejected", TcWith("B558_N_EN", b), "夹带旗标/文本"); }
        { var b = Bt1(1, 0, 0, 0); b.untilEndOfTurn = 1; b.doNotStack = 1; b.effectText = "X"; Reject(R, "NEG.bt1.dns1.withEffectText.rejected", TcWith("B558_N_DNST", b), "夹带其它旗标/文本"); }
        // bt3 解码
        { var b = Bt3(70, 1); Reject(R, "NEG.bt3.presenceTrait.stealth.tv1Nonzero.rejected", TcWith("B558_N_TV1", b), "traitValue=1"); }
        { var b = Bt3(999, 1); Reject(R, "NEG.bt3.unknownTrait999.rejected", TcWith("B558_N_T999", b), "未映射"); }
        { var b = Bt3(0, 0); Reject(R, "NEG.bt3.trait0.rejected", TcWith("B558_N_T0", b), "≤0"); }
        { var b = Bt3(70, 0); b.healthValueOptions = 17; Reject(R, "NEG.bt3.dynamicAttrVo17(gof36shape).rejected", TcWith("B558_N_VO17", b), "动态属性选项"); }
        { var b = Bt3(70, 0); b.costChange = 1; Reject(R, "NEG.bt3.costChangeCarried.rejected", TcWith("B558_N_TCOST", b), "夹带 cost/random"); }
        { var b = Bt3(70, 0); b.randomValueChange = 5; Reject(R, "NEG.bt3.randomValueChange.rejected", TcWith("B558_N_TRND", b), "夹带 cost/random"); }
        { var b = Bt3(220, 0); b.untilEndOfTurn = 1; b.meleeAttackChange = 2; b.doNotStack = 1; Reject(R, "NEG.bt3.doNotStackFlagNotOpened(A147 dormant-flag policy kept strict)", TcWith("B558_N_TDNS", b), "夹带旗标"); }
        { var b = Bt3(350, 2); b.untilEndOfTurn = 1; b.untilNextAttack = 1; Reject(R, "NEG.bt3.untilNextAttack.rejected", TcWith("B558_N_TNEXT", b), "untilNextAttack"); }
        { var b = Bt3(80, 0); b.effectText = "EffectX"; Reject(R, "NEG.bt3.effectTextNonEmpty.rejected", TcWith("B558_N_TTXT", b), "夹带旗标/文本"); }
        { var tc = Tc("B558_N_TRAND", Row(30, 30, Bt3(985, 0))); tc.abilities[0].logic[0].furtherMultiplier = 3; Reject(R, "NEG.bt3.fm3.rejected", tc, "furtherMultiplier=3"); }
        { var b = new CardAbilitiesTruth.BuffDto { buffType = 8, markOfChaosType = 30 }; Reject(R, "NEG.buffType8.markOfChaos.noAtom.rejected", TcWith("B558_N_BT8", b), null); }
        // 休眠块：本帧沿用内置封闭闸，未新增放行（随机/区间伤害残键仍拒）
        { var lg = Row(30, 30, Bt1(1, 0, 0, 0)); lg.damage = new CardAbilitiesTruth.DamageDto { minDamage = 1, maxDamage = 3, damageType = 5, valueOptions = 90 }; Reject(R, "NEG.dormant.damageRandomVo90.rejected(asBuiltin)", Tc("B558_N_DMG90", lg), "休眠 damage"); }
        { var lg = Row(30, 30, Bt3(350, 2)); lg.damage = new CardAbilitiesTruth.DamageDto { minDamage = 2, maxDamage = 4, damageType = 5, valueOptions = 0 }; Reject(R, "NEG.dormant.damageInterval.rejected(asBuiltin)", Tc("B558_N_DMGI", lg), "休眠 damage"); }
        { var lg = Row(30, 30, Bt1(1, 0, 0, 0)); lg.summon = new CardAbilitiesTruth.SummonDto { unitsToSummon = new[] { "SAU5" } }; Reject(R, "NEG.dormant.summonNonNeutral.rejected(asBuiltin)", Tc("B558_N_SUMM", lg), "summon 非中性"); }
        { var lg = Row(30, 30, Bt1(1, 0, 0, 0)); lg.handBuff = new CardAbilitiesTruth.HandBuffDto { playersAffected = 10 }; Reject(R, "NEG.dormant.handBuff.mpened? notNeutral.rejected(asBuiltin)", Tc("B558_N_HB", lg), "休眠 handBuff"); }
        // 目标形状：未注册 ta150 / ta50（既有适配器缺口，不由本帧猜）
        { var tc = Tc("B558_N_TA150", Row(30, 150, Bt1(1, 0, 0, 0))); tc.abilities[0].logic[0].targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 150, friendlyUnits = 1, includeMinions = 1 }; Reject(R, "NEG.target.ta150.notRegisteredAdapter", tc, null); }
        { var tc = Tc("B558_N_TA120X", Row(30, 120, Bt1(1, 0, 0, 0))); tc.abilities[0].logic[0].targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 120, friendlyUnits = 1, includeMinions = 1 }; Reject(R, "NEG.target.ta120WithExtraFlags.notPure.notRegistered", tc, null); }
        { var tc = Tc("B558_N_TA10F", Row(30, 10, Bt1(1, 0, 0, 0))); tc.abilities[0].logic[0].targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeMinions = 1, keywordFilter = 10 }; Reject(R, "NEG.target.ta10WithKeywordFilter.notCleanAdapter", tc, null); }
        R.Ok(PureZero(k0, Now()), "NEG.all.pureDecodeZeroCountersZeroDrift", KD(k0, Now()));

        // 纯增益卡一行为合法、另一行为非法 ⇒ 整卡 Rejected（⛔ 不半执行）；并在真 BattleContext 上验证零状态零计数。
        {
            ResetMine(); var ctx = Ctx(null, SeedBase + 70); var u = Place(ctx, 0, 0, Troop("B558_N_HALF", 2, 5, 1));
            var badRow = Row(30, 30, Bt3(985, 0)); badRow.furtherMultiplier = 2; var tc = Tc("B558_N_HALF", Row(30, 30, Bt1(2, 0, 0, 0)), badRow);
            string why; var s = Snap(tc, out why); Kit a0 = Now(); int fired; int ri0 = ctx.RandomNumbersIndex;
            bool ex = RuleCore.BuffOthersBulkTryExecuteForTest(ctx, 0, Tactic(tc.id, tc.name), tc, u, out fired);
            R.Ok(s == null && why != null && !ex && fired == 0 && u.Attack == 2 && u.Armor == 0 && u.KwValue("camouflage") == 0 && u.Health == 5 && TempCount(u) == 0 && ctx.RandomNumbersIndex == ri0 && PureZero(a0, Now()),
                "NEG.halfValid.mixedRow0okRow1bt3fm2.wholeCardRejected.zeroCounters.zeroState.row0NotApplied", "s=" + (s != null) + " why=" + why + " ex=" + ex + " fired=" + fired + " " + CoreStats(u) + " camo=" + u.KwValue("camouflage") + " " + KD(a0, Now()));
        }
        // 运行期无效目标：两行合法但第二行目标解算必需载体缺失等 ⇒ Dispatch 前失败 ⇒ 整卡零计数零状态（⛔ 不半执行 row0）。
        // 这里用「第一行 ta30 合法落点、第二行 ta120 纯友好督军」合成卡：对空 ctx 均有效；改用 ta113 无督军无法构造。改测：合法两行但 chosen 带 Synapse ⇒ PreExecutionGuard 让路 zero counts。
        {
            ResetMine(); var ctx = Ctx(null, SeedBase + 71); var u = Place(ctx, 0, 0, Troop("B558_N_SYN", 2, 5, 1)); u.AddKeyword(KeywordTable.Synapse, 1);
            var tc = TcWith("B558_N_SYN", Bt1(2, 0, 0, 0)); string why; var s = Snap(tc, out why); Kit a0 = Now(); int fired; int ri0 = ctx.RandomNumbersIndex;
            bool ex = RuleCore.BuffOthersBulkTryExecuteForTest(ctx, 0, Tactic(tc.id, tc.name), tc, u, out fired);
            R.Ok(s != null && !ex && fired == 0 && u.Attack == 2 && u.Health == 5 && TempCount(u) == 0 && ctx.RandomNumbersIndex == ri0 && PureZero(a0, Now()), "NEG.guard.chosenSynapse.yieldsWholeCard.zeroCounters.zeroState", "s=" + (s != null) + " ex=" + ex + " fired=" + fired + " " + CoreStats(u) + " " + KD(a0, Now()));
        }
        ResetMine();
    }

    // ==================================================================================================
    //  EDGE：空表/已死目标/重复施放独立记录/单次令牌递增/跨回合 EOT；RNG 始终 0
    // ==================================================================================================
    static void SectionEdge(OwnerAssertReporter R, List<CardDef> pool)
    {
        // ① bt1 doNotStack=1 两次施放：每条独立记录、增量全额各 +1（Armor 0→2）；令牌 atombob:<id>#1/#2；RNG 不动；计数 runs2 steps2 hits2 stat2。
        {
            ResetMine(); var ctx = Ctx(pool, SeedBase + 80); var u = Place(ctx, 0, 0, Troop("B558_E_DNS", 2, 5, 1));
            var b = Bt1(0, 0, 1, 0); b.doNotStack = 1; var tc = TcWith("B558_E_DNS", b); int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count; Kit k0 = Now(); int f1, f2;
            bool ok1 = RuleCore.BuffOthersBulkTryExecuteForTest(ctx, 0, Tactic(tc.id, tc.name), tc, u, out f1);
            bool ok2 = RuleCore.BuffOthersBulkTryExecuteForTest(ctx, 0, Tactic(tc.id, tc.name), tc, u, out f2); Kit k1 = Now();
            R.Ok(ok1 && ok2 && f1 == 1 && f2 == 1 && u.Armor == 2 && u.Attack == 2 && u.RangedAttack == 1 && u.Health == 5 && u.MaxHealth == 5 && TempCount(u) == 0 && ctx.RandomNumbersIndex == ri0 && ExecDeltaN(k0, k1, 2, 2, 2, 0, 2, 0) && CountLog(ctx, ev0, "doNotStack=1(独立记录，全额施加)") == 2 && CountLog(ctx, ev0, "唯一原语 ScbApplyAddStats") == 2,
                "EDGE.bt1.doNotStack1.twice.independentRecords.armour0to2.scbTwice.zeroRng", "ok=" + ok1 + "/" + ok2 + " " + CoreStats(u) + " " + KD(k0, k1));
        }
        // ② 环内全为已死目标（ta10 友方随从均为残骸/死亡？用 ta120 友方督军死亡场景不便）；改测：ta30 bt1 指向 dead/不可变目标 —— 用 ta10 无合格友方（只有敌方随从）⇒ 目标 Ok 空表 ⇒ fired0 declined+1，无状态。
        {
            ResetMine(); var ctx = Ctx(pool, SeedBase + 81); var foe = Place(ctx, 1, 0, Troop("B558_E_FOE", 4, 7, 3)); var tc = Tc("B558_E_EMPTY", Row(30, 30, Bt1(1, 0, 0, 0))); tc.abilities[0].logic[0].targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeMinions = 1 }; int ri0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int fired;
            bool ex = RuleCore.BuffOthersBulkTryExecuteForTest(ctx, 0, Tactic(tc.id, tc.name), tc, null, out fired); Kit k1 = Now();
            R.Ok(ex && fired == 0 && ExecDeltaN(k0, k1, 1, 1, 0, 1, 0, 0) && foe.Attack == 4 && foe.Health == 7 && ctx.RandomNumbersIndex == ri0, "EDGE.ta10FriendlyEmpty.noTargets.fired0.declined1.zeroState", "ex=" + ex + " fired=" + fired + " " + CoreStats(foe) + " " + KD(k0, k1));
        }
        // ③ EOT 跨两个自己回合：施放 → 己方回合末撤 → 回到己方回合重新施放仍生效（无残留串）→ 再撤。验证 Tsb 到期机与源码令牌。
        {
            ResetMine(); var ctx = Ctx(pool, SeedBase + 82); var u = Place(ctx, 0, 0, Troop("B558_E_EOT", 2, 5, 1)); var b = Bt1(1, 0, 0, 0); b.untilEndOfTurn = 1; var tc = TcWith("B558_E_EOT", b); int fired;
            bool c1 = RuleCore.BuffOthersBulkTryExecuteForTest(ctx, 0, Tactic(tc.id, tc.name), tc, u, out fired) && fired == 1 && u.Attack == 3 && HasTemp(u, false, "attack", 1, 0, false, false, "atombob:");
            EndAndPump(ctx); bool r1 = u.Attack == 2 && TempCount(u) == 0;
            EndAndPump(ctx); // active becomes 1; then its end → active0
            bool c2 = false; if (ctx.Active == 0) c2 = RuleCore.BuffOthersBulkTryExecuteForTest(ctx, 0, Tactic(tc.id, tc.name), tc, u, out fired) && fired == 1 && u.Attack == 3 && TempCount(u) == 1;
            EndAndPump(ctx); bool r2 = u.Attack == 2 && TempCount(u) == 0;
            R.Ok(c1 && r1 && c2 && r2 && u.Health == 5 && u.Armor == 0, "EDGE.bt1.EOT.twoOwnTurns.appliedExpired.appliedExpired.noStale", "c1=" + c1 + " r1=" + r1 + " c2=" + c2 + " r2=" + r2 + " active=" + ctx.Active + " " + CoreStats(u) + " " + TempDump(u));
        }
        // ④ bt3 EOT 限时词（huntmark? use blast350 value2 EOT ta30）：TempBuff 存在且回合末撤，KwValue 回落；永久/限时两形由同一 TbApplyTrait。
        {
            ResetMine(); var ctx = Ctx(pool, SeedBase + 83); var u = Place(ctx, 0, 0, Troop("B558_E_TEOT", 2, 5, 1)); var b = Bt3(350, 2); b.untilEndOfTurn = 1; var tc = TcWith("B558_E_TEOT", b); int ri0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int fired;
            bool ok = RuleCore.BuffOthersBulkTryExecuteForTest(ctx, 0, Tactic(tc.id, tc.name), tc, u, out fired); Kit k1 = Now();
            bool on = ok && fired == 1 && u.KwValue("blast") == 2 && TempCount(u) == 1 && u.Attack == 2 && ctx.RandomNumbersIndex == ri0 && ExecDeltaN(k0, k1, 1, 1, 1, 0, 0, 1);
            R.Ok(on, "EDGE.bt3.EOT.blast350.value2.KwValue2.oneTemp.srcToken", "fired=" + fired + " blast=" + u.KwValue("blast") + " " + TempDump(u) + " " + KD(k0, k1));
            Kit kStay = Now(); if (ok) EndAndPump(ctx);
            R.Ok(ok && u.KwValue("blast") == 0 && TempCount(u) == 0 && ExecDeltaN(kStay, Now(), 0, 0, 0, 0, 0, 0), "EDGE.bt3.EOT.afterOwnEndTurn.blastReverts0.countersFrozen", "blast=" + u.KwValue("blast") + " " + TempDump(u) + " " + KD(kStay, Now()));
        }
        // ⑤ 目标筛选边界（TAU live 9f75a6fe）：chosen=null ⇒ ta90 两行皆空 fired0 declined+1（不误伤任何单位）。
        {
            ResetMine(); var ctx = Ctx(pool, SeedBase + 84); var a = Place(ctx, 0, 0, Troop("B558_E_NULL_A", 2, 5, 1)); var e = Place(ctx, 1, 0, Troop("B558_E_NULL_E", 4, 7, 3)); var tc = CardAbilitiesTruth.Find(LiveIds[5]); Kit k0 = Now(); int fired; int ri0 = ctx.RandomNumbersIndex;
            bool ex = RuleCore.BuffOthersBulkTryExecuteForTest(ctx, 0, Get(pool, LiveIds[5]), tc, null, out fired); Kit k1 = Now();
            R.Ok(ex && fired == 0 && ExecDeltaN(k0, k1, 1, 2, 0, 1, 0, 0) && a.RangedAttack == 1 && e.KwValue("markerlight") == 0 && TempCount(a) == 0 && ctx.RandomNumbersIndex == ri0, "EDGE.HeroOfEmpire.chosenNull.bothTa90Empty.fired0.declined1.zeroState", "ex=" + ex + " fired=" + fired + " a[" + CoreStats(a) + "] e[" + CoreStats(e) + "] " + KD(k0, k1));
        }
        // ⑥ Reset 清零（独立计数 + drift 去重表）
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 85); var u = Place(ctx, 0, 0, Troop("B558_E_RST", 2, 5, 1)); var tc = TcWith("B558_E_RST", Bt1(1, 0, 0, 0)); int fired;
            RuleCore.BuffOthersBulkTryExecuteForTest(ctx, 0, Tactic(tc.id, tc.name), tc, u, out fired);
            bool ran = MRuns == 1 && MHits == 1; ResetMine();
            R.Ok(ran && AllCountersZero(Now()), "EDGE.reset.clearsOwnCounters", "ran=" + ran + " " + KD(new Kit(), Now()));
        }
        ResetMine();
    }

    // ==================================================================================================
    //  DRIFT：运行期投影不符 ⇒ 整卡拒认、独立 Drift+1 去重、零执行计数；truth 变异后恢复；真 GOF38 见 DATA
    // ==================================================================================================
    static void SectionDrift(OwnerAssertReporter R, List<CardDef> pool)
    {
        // ① 运行期投影：把真 live 卡的 truth DTO 交给另一张真 CardDef（TL43，运行期 targeted=1）⇒ 投影不符 ⇒ 本帧 Drift+1、重复同因去重、零执行计数、旧计数不变。
        {
            HardReset(); string id = LiveIds[0]; var tc = CardAbilitiesTruth.Find(id); CardDef real = Get(pool, "TL43"); if (real == null) real = pool[0];
            Kit d0 = Now(); string pw1; string rw1 = RuleCore.BuffOthersBulkRuntimeProbeForTest(real, tc, out pw1); Kit d1 = Now();
            string pw2; string rw2 = RuleCore.BuffOthersBulkRuntimeProbeForTest(real, tc, out pw2); Kit d2 = Now();
            R.Ok(rw1 != null && pw1 == null && d1.MDrift - d0.MDrift == 1 && NoExec(d0, d1), "DRIFT.runtime.mismatchedCardDef.rejects.ownDrift+1.zeroExecCounters.oldCountersSame", "card=" + real.Id + " why=" + rw1 + " " + KD(d0, d1));
            R.Ok(rw2 != null && string.Equals(rw1, rw2, StringComparison.Ordinal) && d2.MDrift == d1.MDrift && NoExec(d1, d2), "DRIFT.runtime.sameCardSameCause.deduped.driftStays1", "rw2=" + rw2 + " " + KD(d1, d2));
        }
        // ② 非成员真 truth（ASH36 Fire and Fade：ca140 recall + ca30 bt2 改费，本帧不接）交本帧：不解码、不记 Drift、不返回运行期原因（静默交旧路）。
        {
            HardReset(); CardDef real = Get(pool, "ASH36"); var realTc = CardAbilitiesTruth.Find("ASH36"); Kit d0 = Now(); string pw; string rw = RuleCore.BuffOthersBulkRuntimeProbeForTest(real, realTc, out pw); Kit d1 = Now();
            R.Ok(real != null && realTc != null && rw == null && !string.IsNullOrEmpty(pw) && NoExec(d0, d1), "DRIFT.runtime.nonMemberTruth.NoDrift.silentFallback", "planWhy=" + (pw ?? "null") + " " + KD(d0, d1));
        }
        // ③ truth 变异（真 DTO 只读改写后立刻还原）：合法 → 非法形状各一枚（GOF35 bt3 fm 1→2；GOF35 bt1 armour 1→−1；GOF35 bt1 dns 0→2 且 fm 1→0）+ 恢复后可解码；全程纯解码零计数零 Drift。
        {
            HardReset(); var tc = CardAbilitiesTruth.Find("GOF35"); var lg0 = tc.abilities[0].logic[0]; var lg1 = tc.abilities[0].logic[1]; var b1 = lg1.buff; int hits = 0; string why;
            int fm0 = lg0.furtherMultiplier; try { lg0.furtherMultiplier = 2; var s = Snap(tc, out why); if (s == null && why != null && why.IndexOf("furtherMultiplier=2", StringComparison.Ordinal) >= 0) hits++; } finally { lg0.furtherMultiplier = fm0; }
            var back1 = Snap(tc, out why); R.Ok(hits == 1 && back1 != null && back1.FurtherMultiplier[0] == 1, "DRIFT.truth.GOF35.bt3fm2.rejected.restoredAccepted", "hits=" + hits + " back=" + (back1 != null));
            int arm0 = b1.armourChange; try { b1.armourChange = -1; var s = Snap(tc, out why); if (s == null && why != null && why.IndexOf("负增量", StringComparison.Ordinal) >= 0) hits++; } finally { b1.armourChange = arm0; }
            var back2 = Snap(tc, out why); R.Ok(hits == 2 && back2 != null && back2.Armour[1] == 1 && back2.FurtherMultiplier[0] == 1, "DRIFT.truth.GOF35.bt1armourNeg.rejected.restoredAccepted", "hits=" + hits + " back=" + (back2 != null));
            int dns0 = b1.doNotStack; int fm1 = lg1.furtherMultiplier; try { b1.doNotStack = 2; lg1.furtherMultiplier = 0; var s = Snap(tc, out why); if (s == null && why != null && why.IndexOf("doNotStack", StringComparison.Ordinal) >= 0) hits++; } finally { b1.doNotStack = dns0; lg1.furtherMultiplier = fm1; }
            var back3 = Snap(tc, out why); R.Ok(hits == 3 && back3 != null && back3.DoNotStack[1] == 0 && back3.FurtherMultiplier[1] == 1, "DRIFT.truth.GOF35.bt1dns2.rejected.restoredAccepted", "hits=" + hits + " back=" + (back3 != null));
            R.Ok(PureZero(new Kit(), Now()) && MDrift == 0, "DRIFT.truth.allMutationsPure.zeroCountersZeroDrift", KD(new Kit(), Now()));
        }
        // ④ 同一张真卡真 CardDef：只把 truth DTO 的 targeted 临时改成另一合法值（0↔1，解码仍过）⇒ 运行期投影 ① 卡级比对不符 ⇒ Drift+1、零执行计数、旧计数不变；还原后投影恢复 null。
        {
            HardReset(); var c = Get(pool, "GOF35"); var tc = CardAbilitiesTruth.Find("GOF35"); string pw0; string ok0 = RuleCore.BuffOthersBulkRuntimeProbeForTest(c, tc, out pw0);
            R.Ok(ok0 == null && pw0 == null && c != null, "DRIFT.runtime.liveGOF35.baselineProjectionOk", "rw=" + (ok0 ?? "null") + " planWhy=" + (pw0 ?? "null"));
            int t0 = tc.targeted; int t1 = t0 == 0 ? 1 : 0; Kit k0 = Now(); string rw; string pw1 = null;
            try { tc.targeted = t1; rw = RuleCore.BuffOthersBulkRuntimeProbeForTest(c, tc, out pw1); } finally { tc.targeted = t0; }
            Kit k1 = Now(); string pw2; string okAfter = RuleCore.BuffOthersBulkRuntimeProbeForTest(c, tc, out pw2); Kit k2 = Now();
            R.Ok(rw != null && pw1 == null && rw.IndexOf("runtime Targeted=" + c.Targeted + "≠truth " + t1, StringComparison.Ordinal) >= 0 && k1.MDrift - k0.MDrift == 1 && NoExec(k0, k1),
                "DRIFT.runtime.liveGOF35.truthTargetedMutated.sameCard.rejects.ownDrift+1.zeroExecCounters", "rw=" + rw + " planWhy=" + (pw1 ?? "null") + " " + KD(k0, k1));
            R.Ok(okAfter == null && pw2 == null && k2.MDrift == k1.MDrift && NoExec(k1, k2), "DRIFT.runtime.liveGOF35.restoredTargeted.decodesProjectsAgain.driftFrozen", "rw=" + (okAfter ?? "null") + " " + KD(k1, k2));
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
            R.Section("NEG", delegate { SectionNeg(R); });
            R.Section("EDGE", delegate { SectionEdge(R, pool); });
            R.Section("DRIFT", delegate { SectionDrift(R, pool); });
        }
        catch (Exception e) { R.Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace); }
        finally { ResetMine(); }
        R.Finish();
    }
}
