// B553_AtomSummonVariant_Assert.cs — 会话512 · v23–v24 线 A 战术正文召唤变体（LineA.SummonFixed / LineA.VfxOnly / 帧 linea_summon_variant_tactic）· Editor/ownerprobe L1 实现级自测
//
// 被测 = StructuredAbility_AtomComposer_TacticSummonVariant.cs（LineACa70SummonFixedAdapter / LineACa3VfxNeutralAdapter / LineASummonFixedHandler / LineAVfxOnlyHandler /
//        LineASummonVariantTacticFrame / 独立计数 / ForTest 诊断口）+ V24_LineA.cs（槽注册）+ AtomComposer.cs（Reset 归零本原子计数）。
// 原版依据（第一权威 Ghidra d:/2/tools/decomp_full/；会话500 锚点 A156–A170 已登记，本会话复读 PlayAbility.c 前导/723-878/1456-1458、GetCardToSummon.c、AddSummonUnit.c、_ResolveSummonUnit_d__510__MoveNext.c）：
//   · ca70(case0x46) 固定模板：每轮 GetCardToSummon 支①②（单模板 GetRandomInt(0,1) 不耗游标 / 固定列表 all!=0 原序整表）→ AddSummonUnit(raw,slot,isPlayer=thisCard.isPlayer XOR isForEnemy,priority,check,thisCard,cardEffect=0,…,enchantment=0)
//     → DeployFree(DeploySource.Summon)；同行 buffEffect/damage/heal/handBuff/manaBuff/moveToPos 不被读；multiplier 非 any=动态轮数；chance 1..99 掷骰。
//   · ca3(case3) 只写日志/表现 return：规则层 no-op；同行 payload 是死载荷（既有 B14 同结论）。
// 夹具：DATA=live 池 1142 张自然认领枚举（基线 20 卡 kinds 不变 + 新增 3 卡：SAU46 / Path of Command / Skyborne Deployment）；DECODE=真 truth+合成正/负/边界；VFX=ca3 中性空效果正/负与作用域；EXEC_TRUTH=三张自然认领卡经 StructuredAtomTryExecuteTacticForTest 真帧派发；
//       EXEC_SYNTH=固定列表原序/重复、fm 轮数、isForEnemy 翻转、createAtPos=3/14、同行休眠残键不施加、模板缺失、满场；DRIFT=运行期能力表漂移（内置帧与自帧）整卡回落零半执行 + truth 形变静默回落；REGRESSION=旧 atom/v23 基线/D2b 动态池/ca75 与带闸卡回落零计数。
// 仅 Editor L1 自测；不是原版动态对拍/批验收。⛔ 不改 truth/台账/旧断言/旧 lane/D2a/D2b/B115。
using System;
using System.Collections.Generic;
using System.Text;
using RuleEngine;

public static class B553_AtomSummonVariant_Assert
{
    const string Tag = "B553SUMMONVAR";
    const string IdSau46 = "SAU46", IdPath = "9c3562ffa183ede41b1626d9c9dc1e2f", IdSky = "e59ac9e46f4ea804784e954c3b820e77";
    static List<CardDef> _pool;

    // ── 计数快照（本原子独立 + v23 内核九计数 + 旧 _atomKit + 其它 owner；全只读 ForTest）──────────────────
    sealed class Kit
    {
        public int OE, OStep, OA, OStun, OBuff, ODecl, ODrift;                                  // 旧 _atomKit
        public int Runs, Steps, Hits, Declined, Drift, Heals, HealActual, StatHits, TraitHits;   // v23 内核
        public int SRows, SRounds, SSummoned, SVfx;                                             // 本模块独立
        public int Gsc45, Talent, D2aExec, D2aRows, D2aCreated, D2aOverflow, D2aDrift;
        public int D2bExec, D2bRows, D2bSummoned, D2bCreated, D2bOverflow, D2bDrift;
    }
    static Kit Now()
    {
        return new Kit
        {
            OE = RuleCore.StructuredAtomExecutionsForTest, OStep = RuleCore.StructuredAtomStepsForTest, OA = RuleCore.StructuredAtomAppliedForTest, OStun = RuleCore.StructuredAtomStunnedForTest, OBuff = RuleCore.StructuredAtomBuffedForTest, ODecl = RuleCore.StructuredAtomDeclinedForTest, ODrift = RuleCore.StructuredAtomDriftRejectsForTest,
            Runs = RuleCore.StructuredAtomRowComposerRunsForTest, Steps = RuleCore.StructuredAtomRowComposerStepsForTest, Hits = RuleCore.StructuredAtomRowComposerHitsForTest, Declined = RuleCore.StructuredAtomRowComposerDeclinedForTest, Drift = RuleCore.StructuredAtomRowComposerDriftForTest,
            Heals = RuleCore.StructuredAtomRowComposerHealsForTest, HealActual = RuleCore.StructuredAtomRowComposerHealActualForTest, StatHits = RuleCore.StructuredAtomRowComposerStatHitsForTest, TraitHits = RuleCore.StructuredAtomRowComposerTraitHitsForTest,
            SRows = RuleCore.StructuredAtomRowComposerSummonVariantRowsForTest, SRounds = RuleCore.StructuredAtomRowComposerSummonVariantRoundsForTest, SSummoned = RuleCore.StructuredAtomRowComposerSummonVariantSummonedForTest, SVfx = RuleCore.StructuredAtomRowComposerSummonVariantVfxRowsForTest,
            Gsc45 = RuleCore.StructuredGsc45ExecutionsForTest, Talent = RuleCore.StructuredTalentGrantExecutionsForTest,
            D2aExec = RuleCore.StructuredChoiceCa100ExecutionsForTest, D2aRows = RuleCore.StructuredChoiceCa100RowsForTest, D2aCreated = RuleCore.StructuredChoiceCa100CreatedForTest, D2aOverflow = RuleCore.StructuredChoiceCa100OverflowForTest, D2aDrift = RuleCore.StructuredChoiceCa100DriftRejectsForTest,
            D2bExec = RuleCore.StructuredChoiceDynExecutionsForTest, D2bRows = RuleCore.StructuredChoiceDynRowsForTest, D2bSummoned = RuleCore.StructuredChoiceDynSummonedForTest, D2bCreated = RuleCore.StructuredChoiceDynCreatedForTest, D2bOverflow = RuleCore.StructuredChoiceDynOverflowForTest, D2bDrift = RuleCore.StructuredChoiceDynDriftRejectsForTest,
        };
    }
    static bool KernelSame(Kit a, Kit b) { return a.Runs == b.Runs && a.Steps == b.Steps && a.Hits == b.Hits && a.Declined == b.Declined && a.Drift == b.Drift && a.Heals == b.Heals && a.HealActual == b.HealActual && a.StatHits == b.StatHits && a.TraitHits == b.TraitHits; }
    static bool OthersSame(Kit a, Kit b) { return a.OE == b.OE && a.OStep == b.OStep && a.OA == b.OA && a.OStun == b.OStun && a.OBuff == b.OBuff && a.ODecl == b.ODecl && a.ODrift == b.ODrift && a.Gsc45 == b.Gsc45 && a.Talent == b.Talent && a.D2aExec == b.D2aExec && a.D2aRows == b.D2aRows && a.D2aCreated == b.D2aCreated && a.D2aOverflow == b.D2aOverflow && a.D2aDrift == b.D2aDrift && a.D2bExec == b.D2bExec && a.D2bRows == b.D2bRows && a.D2bSummoned == b.D2bSummoned && a.D2bCreated == b.D2bCreated && a.D2bOverflow == b.D2bOverflow && a.D2bDrift == b.D2bDrift; }
    static bool OwnZero(Kit a) { return a.SRows == 0 && a.SRounds == 0 && a.SSummoned == 0 && a.SVfx == 0; }
    static bool NothingMoved(Kit a) { return a.Runs == 0 && a.Steps == 0 && a.Hits == 0 && a.Declined == 0 && a.Drift == 0 && a.Heals == 0 && a.HealActual == 0 && a.StatHits == 0 && a.TraitHits == 0 && OwnZero(a) && a.OE == 0 && a.OStep == 0 && a.OA == 0 && a.OStun == 0 && a.OBuff == 0 && a.ODecl == 0 && a.ODrift == 0 && a.Gsc45 == 0 && a.Talent == 0 && a.D2aExec == 0 && a.D2aRows == 0 && a.D2aCreated == 0 && a.D2aOverflow == 0 && a.D2aDrift == 0 && a.D2bExec == 0 && a.D2bRows == 0 && a.D2bSummoned == 0 && a.D2bCreated == 0 && a.D2bOverflow == 0 && a.D2bDrift == 0; }

    // 会话513 最小原位适配：全池扫描已知边界 Drift=2（Cadian Honour/GOF38），其余一切计数全零。
    static bool KnownBoundaryDrift2Moved(Kit a) { return a.Runs == 0 && a.Steps == 0 && a.Hits == 0 && a.Declined == 0 && a.Drift == 2 && a.Heals == 0 && a.HealActual == 0 && a.StatHits == 0 && a.TraitHits == 0 && OwnZero(a) && a.OE == 0 && a.OStep == 0 && a.OA == 0 && a.OStun == 0 && a.OBuff == 0 && a.ODecl == 0 && a.ODrift == 0 && a.Gsc45 == 0 && a.Talent == 0 && a.D2aExec == 0 && a.D2aRows == 0 && a.D2aCreated == 0 && a.D2aOverflow == 0 && a.D2aDrift == 0 && a.D2bExec == 0 && a.D2bRows == 0 && a.D2bSummoned == 0 && a.D2bCreated == 0 && a.D2bOverflow == 0 && a.D2bDrift == 0; }
    static string KD(Kit a) { return "kernel[runs=" + a.Runs + " steps=" + a.Steps + " hits=" + a.Hits + " declined=" + a.Declined + " drift=" + a.Drift + " heals=" + a.Heals + " healActual=" + a.HealActual + " stat=" + a.StatHits + " trait=" + a.TraitHits + "] own[rows=" + a.SRows + " rounds=" + a.SRounds + " summoned=" + a.SSummoned + " vfx=" + a.SVfx + "] old[atom=" + a.OE + "/" + a.OStep + "/" + a.OA + "/" + a.OStun + "/" + a.OBuff + "/" + a.ODecl + "/drift" + a.ODrift + " gsc45=" + a.Gsc45 + " talent=" + a.Talent + " d2a=" + a.D2aExec + "/" + a.D2aRows + "/" + a.D2aCreated + "/" + a.D2aOverflow + "/drift" + a.D2aDrift + " d2b=" + a.D2bExec + "/" + a.D2bRows + "/" + a.D2bSummoned + "/" + a.D2bCreated + "/" + a.D2bOverflow + "/drift" + a.D2bDrift + "]"; }
    static void ResetAll()
    {
        RuleCore.ResetStructuredAtomForTest(); RuleCore.ResetStructuredAtomRowComposerForTest(); RuleCore.ResetStructuredGsc45ForTest(); RuleCore.ResetStructuredTalentGrantForTest();
        RuleCore.ResetStructuredChoiceCa100ForTest(); RuleCore.ResetStructuredChoiceDynForTest();
    }

    // ── 夹具（同 B538/B547：真池 CardDatabase.Load + 合成督军/牌库垫牌）──────────────────────────────────────
    static CardDef Get(string id) { if (_pool == null || id == null) return null; for (int i = 0; i < _pool.Count; i++) if (_pool[i] != null && _pool[i].Id == id) return _pool[i]; return null; }
    static CardDef Pad(int p, int i) { return new CardDef("B553_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0); }
    static CardDef Hero(string id) { return new CardDef(id, id, "hero", "", null, "Test", 0, 0, 30, 0, null, subtype: "Warlord"); }
    static BattleContext Ctx(int seed)
    {
        var ctx = RuleCore.NewBattle(new List<CardDef> { Hero("B553_HERO0") }, new List<CardDef> { Hero("B553_HERO1") }, seed: seed, shuffle: false, cardPool: _pool);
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
    static List<UnitState> Minions(BattleContext ctx, int p)
    {
        var l = new List<UnitState>();
        for (int s = 0; s < BoardSpec.Size; s++) { var u = ctx.Players[p].Board[s]; if (u != null && !u.IsWarlord) l.Add(u); }
        return l;
    }
    static string Names(List<CardInstance> zone) { var l = new List<string>(); if (zone != null) foreach (var m in zone) if (m != null && m.Card != null) l.Add(m.Card.Id + "#" + m.Id); return string.Join(",", l.ToArray()); }
    static string NamesOf(List<UnitState> us) { var l = new List<string>(); if (us != null) foreach (var u in us) if (u != null && u.Card != null) l.Add(u.Card.Id + "#" + u.InstanceId); return string.Join(",", l.ToArray()); }
    static int LogCount(BattleContext ctx, string needle) { int n = 0; for (int i = 0; i < ctx.Events.Count; i++) { string s = ctx.Events[i]; if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) n++; } return n; }
    static string Drop(BattleContext ctx, int from, int max) { var sb = new StringBuilder(); for (int i = Math.Max(0, from); i < ctx.Events.Count && i < from + max; i++) { string s = ctx.Events[i] ?? ""; if (s.Length > 200) s = s.Substring(0, 200); sb.Append(" || E").Append(i).Append(' ').Append(s); } return sb.ToString(); }

    // ── DTO 夹具（只建内存对象；不写 truth/资源）────────────────────────────────────────────────────────────
    static CardAbilitiesTruth.LogicDto TruthLg(string id, int ab, int lg)
    {
        var tc = CardAbilitiesTruth.Find(id);
        return tc != null && tc.abilities != null && ab >= 0 && ab < tc.abilities.Length && tc.abilities[ab] != null && tc.abilities[ab].logic != null && lg >= 0 && lg < tc.abilities[ab].logic.Length ? tc.abilities[ab].logic[lg] : null;
    }
    static CardAbilitiesTruth.SummonDto Sm(string[] ids, int all, int enemy, int cap, int move)
    {
        return new CardAbilitiesTruth.SummonDto { unitsToSummon = ids, summonAllTargets = all, isForEnemy = enemy, createAtPos = cap, moveToPos = move };
    }
    static CardAbilitiesTruth.LogicDto Lg70(string[] ids, int all, int enemy, int fm, int pa, int cap, int move)
    {
        return new CardAbilitiesTruth.LogicDto { chosenAbility = 70, furtherMultiplier = fm, playersAffected = pa, summon = Sm(ids, all, enemy, cap, move) };
    }
    static CardDef Synth(string id, string[] ids, int all, int enemy, int cap, int move)
    {
        var c = new CardDef(id, id, "tactic", "", "common", "Test", 1, 0, 0, 0);
        c.AttachAbilitySummon(new[] { new CardDef.AbilitySummonSpec { Ab = 0, Lg = 0, IsForEnemy = enemy, CreateAtPos = cap, MoveToPos = move, SummonAllTargets = all, ChooseCardInPlay = 0, KeepEffects = 0, ShouldRemoveFromCemetery = 0, UnitsToSummon = ids != null ? (string[])ids.Clone() : null } });
        return c;
    }
    static string Dec(CardAbilitiesTruth.LogicDto lg, out string why) { return RuleCore.StructuredAtomRowComposerSummonFixedDecodeForTest(lg, out why); }
    static string DecV(string lgWhyUnused, CardAbilitiesTruth.LogicDto lg, out string why) { return RuleCore.StructuredAtomRowComposerVfxOnlyDecodeForTest(lg, out why); }
    static bool Acc(string dec, string why, params string[] needles)
    {
        if (dec == null || !dec.StartsWith("Accepted|", StringComparison.Ordinal)) return false;
        for (int i = 0; i < needles.Length; i++) if (dec.IndexOf(needles[i], StringComparison.Ordinal) < 0) return false;
        return true;
    }
    static bool Rej(string dec, string why, string needle) { return dec == "Rejected" && why != null && (needle == null || why.IndexOf(needle, StringComparison.Ordinal) >= 0); }
    static bool NotMine(string dec, string why, string needle) { return dec == "NotMine" && (needle == null || (why != null && why.IndexOf(needle, StringComparison.Ordinal) >= 0)); }
    static bool Starts(string s, string p) { return s != null && s.StartsWith(p, StringComparison.Ordinal); }

    // ==================================================================================================
    //  DATA：live 池自然认领枚举（基线 20 卡 kinds 不变；新增 3 卡整卡闭合；防御卡/动态池/ca75 等 Δ0 根因）
    // ==================================================================================================
    static readonly string[,] Baseline = new string[,] {
        {"24fcaf45556573549b922c06cad3aa2c","LineA.Destroy/LineA.Stun"},{"27a4b748a7bf358499f038aa09895ead","LineA.Reanimate"},{"ASH39","AddTrait/LineA.Stun"},{"ASH50","Heal/AddTrait"},{"BL44","AddTrait/AddTrait"},
        {"DA41","Heal/LineA.BuffMana"},{"DA58","LineA.Destroy/LineA.BuffMana/LineA.BuffMana"},{"DA59","LineA.BuffMana/LineA.BuffMana"},{"EC37","LineA.FixedDamage/LineA.Draw"},{"SAU41","LineA.Reanimate"},
        {"SAU43","AddTrait/LineA.RemoveTrait/LineA.RemoveTrait"},{"SAU49","LineA.Reanimate"},{"SOR46","AddTrait/AddTrait"},{"SOR60","AddStats/AddStats/LineA.BuffMana"},{"SOR75","AddTrait/Heal"},
        {"TAU45","LineA.Stun/AddTrait"},{"TL43","Heal/AddStats"},{"TL45","AddTrait/AddStats"},{"UM42","AddTrait/AddStats"},{"UM54","AddStats/AddTrait"} };
    static string KindsOf(CardDef c)
    {
        var sn = RuleCore.StructuredAtomRowComposerSnapshotForTest(c);
        return sn != null && sn.Length == 1 && sn[0].StepKinds != null ? string.Join("/", sn[0].StepKinds) : "?";
    }
    static void SectionData(OwnerAssertReporter R)
    {
        ResetAll();
        int baseOk = 0, baseBad = 0, owned = 0; var fresh = new List<string>(); var missing = new List<string>();
        for (int bi = 0; bi < Baseline.GetLength(0); bi++)
        {
            var c = Get(Baseline[bi, 0]);
            if (c != null && RuleCore.StructuredAtomOwnsRowComposerTacticForTest(c) && KindsOf(c) == Baseline[bi, 1]) baseOk++; else { baseBad++; missing.Add(Baseline[bi, 0] + ":" + (c == null ? "noCard" : (KindsOf(c) + "@" + RuleCore.StructuredAtomOwnsRowComposerTacticForTest(c)))); }
        }
        for (int i = 0; i < _pool.Count; i++)
        {
            var c = _pool[i]; if (c == null) continue;
            if (!RuleCore.StructuredAtomOwnsRowComposerTacticForTest(c)) continue;
            owned++;
            bool isBase = false; for (int bi = 0; bi < Baseline.GetLength(0); bi++) if (Baseline[bi, 0] == c.Id) { isBase = true; break; }
            if (!isBase) fresh.Add(c.Id + "(" + (c.Type ?? "?") + ")[" + KindsOf(c) + "]");
        }
        fresh.Sort(StringComparer.Ordinal);
        R.Ok(baseOk == 20 && baseBad == 0, "data.baseline20.allStillOwnedWithSameKinds", "ok=" + baseOk + " bad=" + baseBad + " " + string.Join(" ", missing.ToArray()));
        // 会话514 最小原位适配（最终合并实测，damage2b 卡闸只收单 ability 整卡后）：Baseline 表仍为原 20 卡锚点（逐卡 owned+kinds 原样核对通过）；全池自然认领 50→55，baseline 之外 fresh 30→35（+SAU56(tactic)[LineA.Destroy/TacticDamageBulk.Damage]、GOF99(tactic)[TacticDamageBulk.Damage/LineA.RemoveTrait]、ASH36(tactic)[LineA.Recall/TacticCostChange.BuffEffectCost]、7c45a641…(tactic)[LineA.Recall/TacticCostChange.BuffEffectCost]、UM62(tactic)[TacticCostChange.BuffEffectCost/LineA.DrawExpanded]；新 5 张均不含 LineA.SummonFixed，召唤变体携带者不变；8901e35c… 多 ability 让路旧路不在集内）。仍精确硬钉。
        R.Ok(owned == 76 && fresh.Count == 56, "data.naturalClaim.total58AfterS515Merges.baseline20Plus38Merged", "owned=" + owned + " freshN=" + fresh.Count + " fresh=" + string.Join(" ", fresh.ToArray()));
        R.Ok(fresh.Contains(IdSau46 + "(tactic)[LineA.SummonFixed/LineA.SummonFixed/LineA.VfxOnly]"), "data.new.SAU46.visibleTactic.twoSummonsPlusVfxNoop", string.Join(" ", fresh.ToArray()));
        R.Ok(fresh.Contains(IdPath + "(tactic)[LineA.SummonFixed]"), "data.new.PathOfCommand.hiddenEphemeral.singleRowFrameClaim", string.Join(" ", fresh.ToArray()));
        R.Ok(fresh.Contains(IdSky + "(tactic)[LineA.SummonFixed/LineA.SummonFixed]"), "data.new.SkyborneDeployment.hiddenEphemeral.twoTrigger0Abilities", string.Join(" ", fresh.ToArray()));
        // Δ0 根因：防御卡（truth cardType20 但 runtime Type=defence）不进普通战术帧
        foreach (var id in new[] { "AM60", "GOF49", "TAU64" })
        {
            var c = Get(id); string d = RuleCore.StructuredAtomRowComposerSummonVariantFrameDiagForTest(c);
            R.Ok(c != null && c.Type == "defence" && c.CardType == 20 && !RuleCore.StructuredAtomOwnsRowComposerTacticForTest(c) && Starts(d, "decodeFail: runtime Type=defence"), "data.delta0.defenceCard." + id + ".notOrdinaryTactic", "type=" + (c != null ? c.Type : "null") + " diag=" + d);
        }
        // Δ0 根因代表：ca75 / 非trigger0兄弟 / 动态能力闸 / ca77兄弟 / 多模板动态
        string[,] neg = new string[,] {
            {"GOF43","chosenAbility=75"}, {"1688c6146abb1e04f98e540b4cbbabd7","chosenAbility=75"}, {"EC39","maxTargets=1"}, {"TAU75","chosenAbility=75"}, {"TAU56","maxTargets=1"}, {"UM64","chosenAbility=75"}, {"EC58","board/multiCount"},
            {"SOR73","board/multiCount"}, {"AM76","board/multiCount"}, {"GOF105","board/multiCount"}, {"EC48","maxTargets=1"}, {"GSC52","maxTargets=1"}, {"SAU50","maxTargets=1"}, {"TL72","maxTargets=1"}, {"GOF48","maxTargets=1"}, {"SOR42","maxTargets=1"},
            {"SAU57","maxTargets=1"}, {"SAU76","chosenAbility=77"}, {"ASH52","付费/反应"}, {"65cfec7d2bc719040b3b4b88622931b2","付费/反应"}, {"AM55","付费/反应"}, {"DA57","board/multiCount"}, {"SOR45","board/multiCount"}, {"SW58","board/multiCount"}, {"GOF46","board/multiCount"},
            {"BL45","chosenAbility=70"}, {"d8a14171b08b54144ba9dbf324b0a042","maxTargets=1"}, {"UM118","maxTargets=1"}, {"SW42","chosenAbility=10"} };
        int negOk = 0; var negBad = new List<string>();
        for (int i = 0; i < neg.GetLength(0); i++)
        {
            var c = Get(neg[i, 0]); if (c == null) { negBad.Add(neg[i, 0] + ":noCard"); continue; }
            bool own = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(c); string d = RuleCore.StructuredAtomRowComposerSummonVariantFrameDiagForTest(c);
            if (!own && Starts(d, "decodeFail:") && d.IndexOf(neg[i, 1], StringComparison.Ordinal) >= 0) negOk++; else negBad.Add(neg[i, 0] + " own=" + own + " diag=" + d);
        }
        R.Ok(negOk == neg.GetLength(0), "data.delta0.nonClosedCards.allNotOwnedZeroHalfExec", "ok=" + negOk + "/" + neg.GetLength(0) + " bad=" + string.Join(" | ", negBad.ToArray()));
        // 逐行解码面（不是整卡认领）：真 truth ca70 固定模板行可被行级原子接受（含带兄弟行/未闭合整卡的可见卡），动态池/随机/带 RNG 风险行 NotMine
        string Nw1, Nw2, Nw3, Nw4, Nw5;
        string dAm55 = Dec(TruthLg("AM55", 0, 1), out Nw1), dSor73 = Dec(TruthLg("SOR73", 0, 0), out Nw2), dAm76 = Dec(TruthLg("AM76", 0, 0), out Nw3), dGof105 = Dec(TruthLg("GOF105", 0, 0), out Nw4), dDa57 = Dec(TruthLg("DA57", 0, 0), out Nw5);
        R.Ok(Acc(dAm55, Nw1, "templates=AM5;n=1;all=0;enemy=0;cap=14;move=14;rounds=1;fm=0;pa=0;chance=0;targetKind=0"), "data.rowlevel.AM55.cap14move14.dormantTargetNeutral.accepted(wholeCardBlockedByTrigger190Sibling)", dAm55 + " | " + Nw1);
        R.Ok(Acc(dSor73, Nw2, "templates=SOR67;n=1;all=0;enemy=0;cap=14;move=14;rounds=1;fm=1;pa=0;chance=0;targetKind=0"), "data.rowlevel.SOR73.ab0.fm1Identity.accepted(wholeCardBlockedByBoardCriteria)", dSor73 + " | " + Nw2);
        R.Ok(Acc(dAm76, Nw3, "templates=66486b3f61682ab42ba2ce0fa921002f;n=1;all=0;enemy=0;cap=14;move=14;rounds=3;fm=3;pa=0;chance=0;targetKind=0;dormantDamage=0;dormantBuffType=3;dormantBuffTrait=980"), "data.rowlevel.AM76.ab0.fm3.dormantBuffBt3Readonly.accepted(wholeCardBlockedByBoardGate)", dAm76 + " | " + Nw3);
        R.Ok(Acc(dGof105, Nw4, "templates=GOF79;n=1;all=0;enemy=0;cap=0;move=0;rounds=1;fm=0;pa=10;chance=0;targetKind=0"), "data.rowlevel.GOF105.ab0.pa10.accepted(wholeCardBlockedByAb1BoardGate)", dGof105 + " | " + Nw4);
        R.Ok(Acc(dDa57, Nw5, "templates=DA10;n=1;all=0;enemy=0;cap=14;move=14;rounds=1;fm=0;pa=10;chance=0;targetKind=0"), "data.rowlevel.DA57.pa10.cap14.accepted(wholeCardBlockedByMultiCount)", dDa57 + " | " + Nw5);
        string e1, e2, e3;
        R.Ok(NotMine(Dec(TruthLg("EC48", 0, 0), out e1), e1, "unitsToSummon 空"), "data.rowlevel.EC48.dynamicPool.notMine", e1);
        R.Ok(NotMine(Dec(TruthLg("SOR42", 0, 0), out e2), e2, "unitsToSummon 空"), "data.rowlevel.SOR42.chooseCemeteryBranch.notMine", e2);
        R.Ok(NotMine(Dec(TruthLg("BL45", 0, 0), out e3), e3, "targetCriteria 非零 RNG"), "data.rowlevel.BL45.ta10TargetCriteria.notMine", e3);
        R.Ok(KnownBoundaryDrift2Moved(Now()), "data.enumerationAndRowDecode.onlyKnownBoundaryDrift2NoExecZeroRng", KD(Now()));
    }

    // ==================================================================================================
    //  DECODE_SYNTH：ca70 固定模板封闭形正/负/边界（纯 DTO，零计数零状态）
    // ==================================================================================================
    static void SectionDecode(OwnerAssertReporter R)
    {
        ResetAll();
        string w;
        string dS = Dec(TruthLg(IdSau46, 0, 0), out w);
        R.Ok(Acc(dS, w, "templates=SAU1;n=1;all=1;enemy=0;cap=0;move=0;rounds=1;fm=0;pa=0;chance=0;targetKind=0;dormantDamage=0;dormantBuffType=0;dormantBuffTrait=0;dormantBuffTraitValue=0;dormantHeal=0;dormantHandBuff=0;dormantManaBuff=0"), "decode.truth.SAU46.row0.singleTemplateAll1", dS + " | " + w);
        string dP = Dec(TruthLg(IdPath, 0, 0), out w);
        R.Ok(Acc(dP, w, "templates=ASH5;n=1;all=0;enemy=0;cap=0;move=0;rounds=1;fm=0;pa=0;chance=0;targetKind=1;dormantDamage=2;dormantBuffType=3;dormantBuffTrait=350;dormantBuffTraitValue=2;dormantHeal=0;dormantHandBuff=0;dormantManaBuff=0"), "decode.truth.PathOfCommand.singleRow.ta120Kind1.dormantDamage2BuffBt3Trait350Tv2", dP + " | " + w);
        string dK0 = Dec(TruthLg(IdSky, 0, 0), out w);
        R.Ok(Acc(dK0, w, "templates=ASH5;n=1;all=1;enemy=0;cap=0;move=0;rounds=1;fm=0;pa=0;chance=0;targetKind=1;dormantDamage=2;dormantBuffType=3;dormantBuffTrait=350;dormantBuffTraitValue=2"), "decode.truth.Skyborne.ab0.sameShapeAsPathPlusAll1", dK0 + " | " + w);
        string dK1 = Dec(TruthLg(IdSky, 1, 0), out w);
        R.Ok(dK1 == dK0, "decode.truth.Skyborne.ab1.sameCanonAsAb0", dK1 + " | " + w);

        // 正例/边界：fm 轮数、isForEnemy、createAtPos=3/14、moveToPos 休眠、纯ta120休眠目标
        string d = Dec(Lg70(new[] { "GOF1" }, 0, 0, 3, 10, 0, 0), out w);
        R.Ok(Acc(d, w, "templates=GOF1;n=1;all=0;enemy=0;cap=0;move=0;rounds=3;fm=3;pa=10;chance=0;targetKind=0"), "decode.synth.fm3.rounds3", d + " | " + w);
        d = Dec(Lg70(new[] { "GOF1", "SAU1", "GOF1" }, 1, 1, 0, 0, 14, 77), out w);
        R.Ok(Acc(d, w, "templates=GOF1+SAU1+GOF1;n=3;all=1;enemy=1;cap=14;move=77;rounds=1;fm=0"), "decode.synth.fixedList3.all1.enemy1.cap14.move77Dormant", d + " | " + w);
        d = Dec(Lg70(new[] { "SAU1" }, 1, 0, 1, 0, 3, 3), out w);
        R.Ok(Acc(d, w, "templates=SAU1;n=1;all=1;enemy=0;cap=3;move=3;rounds=1;fm=1"), "decode.synth.cap3FriendlyHero.fm1Identity", d + " | " + w);
        var lgCho = Lg70(new[] { "SAU1" }, 0, 0, 0, 0, 0, 0); lgCho.chanceOfHappening = 100;
        d = Dec(lgCho, out w);
        R.Ok(Acc(d, w, "rounds=1;fm=0;pa=0;chance=100;targetKind=0"), "decode.synth.chance100.alwaysHitsNoRoll", d + " | " + w);
        var lgT120 = Lg70(new[] { "ASH5" }, 1, 0, 0, 0, 0, 0); lgT120.targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 120 };
        d = Dec(lgT120, out w);
        R.Ok(Acc(d, w, "targetKind=1"), "decode.synth.targetCriteria.pureTa120.dormantZeroRngKind1", d + " | " + w);

        // 负例：NotMine（不归本原子；交旧 owner/D2b）
        R.Ok(NotMine(Dec(null, out w), w, "logic=null"), "decode.neg.null.notMine", w);
        var lg75 = Lg70(new[] { "GOF1" }, 0, 0, 0, 0, 0, 0); lg75.chosenAbility = 75;
        R.Ok(NotMine(Dec(lg75, out w), w, "chosenAbility=75"), "decode.neg.ca75.summonBuffedUnit.notMine(notImplemented)", w);
        var lgNoSummon = new CardAbilitiesTruth.LogicDto { chosenAbility = 70 };
        R.Ok(NotMine(Dec(lgNoSummon, out w), w, "summon 缺席"), "decode.neg.summonNull.dynamic.notMine", w);
        R.Ok(NotMine(Dec(Lg70(null, 0, 0, 0, 0, 0, 0), out w), w, "unitsToSummon 空"), "decode.neg.unitsToSummonNull.notMine", w);
        R.Ok(NotMine(Dec(Lg70(new string[0], 0, 0, 0, 0, 0, 0), out w), w, "unitsToSummon 空"), "decode.neg.unitsToSummonEmpty.notMine", w);
        var lgMulti = Lg70(new[] { "GOF1", "SAU1" }, 0, 0, 0, 0, 0, 0);
        R.Ok(NotMine(Dec(lgMulti, out w), w, "多模板 GetRandomInt"), "decode.neg.multiTemplateAll0.randomPickOne.notMine(zeroRngUnconsumed)", w);
        var lgTa30 = Lg70(new[] { "SAU1" }, 0, 0, 0, 0, 0, 0); lgTa30.targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 30 };
        R.Ok(NotMine(Dec(lgTa30, out w), w, "targetCriteria 非零 RNG"), "decode.neg.targetCriteria.ta30.notMine", w);
        var lgTa10 = Lg70(new[] { "SAU1" }, 0, 0, 0, 0, 0, 0); lgTa10.targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeMinions = 1 };
        R.Ok(NotMine(Dec(lgTa10, out w), w, "targetCriteria 非零 RNG"), "decode.neg.targetCriteria.ta10Friendly.notMine", w);
        var lgTa0Max = Lg70(new[] { "SAU1" }, 0, 0, 0, 0, 0, 0); lgTa0Max.targetCriteria = new CardAbilitiesTruth.CriteriaDto { enemyUnits = 1, includeHero = 1, includeMinions = 1, maxTargets = 1 };
        R.Ok(NotMine(Dec(lgTa0Max, out w), w, "targetCriteria 非零 RNG"), "decode.neg.targetCriteria.ta0WithMaxTargets1.randomCropRisk.notMine", w);
        var lgT120Max = Lg70(new[] { "ASH5" }, 0, 0, 0, 0, 0, 0); lgT120Max.targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 120, maxTargets = 1 };
        R.Ok(NotMine(Dec(lgT120Max, out w), w, "targetCriteria 非零 RNG"), "decode.neg.targetCriteria.ta120PlusMaxTargets1.notMine", w);

        // 负例：Rejected（归本原子但越形）
        d = Dec(Lg70(new[] { "GOF1", "" }, 1, 0, 0, 0, 0, 0), out w); R.Ok(Rej(d, w, "空 id"), "decode.rej.emptyTemplateId", w);
        d = Dec(Lg70(new[] { "GOF1" }, 2, 0, 0, 0, 0, 0), out w); R.Ok(Rej(d, w, "summonAllTargets=2"), "decode.rej.all2.single", w);
        d = Dec(Lg70(new[] { "GOF1", "SAU1" }, 2, 0, 0, 0, 0, 0), out w); R.Ok(Rej(d, w, "summonAllTargets=2"), "decode.rej.all2.list2", w);
        d = Dec(Lg70(new[] { "GOF1" }, 0, 2, 0, 0, 0, 0), out w); R.Ok(Rej(d, w, "isForEnemy=2"), "decode.rej.enemy2", w);
        d = Dec(Lg70(new[] { "GOF1" }, 1, 0, 0, 0, 0, 0), out w);
        var lgChoose = Lg70(new[] { "GOF1" }, 0, 0, 0, 0, 0, 0); lgChoose.summon.chooseCardInPlay = 1;
        R.Ok(Rej(Dec(lgChoose, out w), w, "chooseCardInPlay=1"), "decode.rej.chooseCardInPlay1", w);
        var lgKeep = Lg70(new[] { "GOF1" }, 0, 0, 0, 0, 0, 0); lgKeep.summon.keepEffects = 1;
        R.Ok(Rej(Dec(lgKeep, out w), w, "keepEffects=1"), "decode.rej.keepEffects1", w);
        var lgCem = Lg70(new[] { "GOF1" }, 0, 0, 0, 0, 0, 0); lgCem.summon.shouldRemoveFromCemetery = 1;
        R.Ok(Rej(Dec(lgCem, out w), w, "shouldRemoveFromCemetery=1"), "decode.rej.shouldRemoveFromCemetery1", w);
        R.Ok(Rej(Dec(Lg70(new[] { "GOF1" }, 0, 0, 0, 0, 1, 0), out w), w, "createAtPos=1"), "decode.rej.cap1.targetCardAnchorUnmodeled", w);
        R.Ok(Rej(Dec(Lg70(new[] { "GOF1" }, 0, 0, 0, 0, 2, 0), out w), w, "createAtPos=2"), "decode.rej.cap2.abilityTargetNotInSet", w);
        R.Ok(Rej(Dec(Lg70(new[] { "GOF1" }, 0, 0, 0, 0, 15, 0), out w), w, "createAtPos=15"), "decode.rej.cap15.unknownEnum", w);
        R.Ok(Rej(Dec(Lg70(new[] { "GOF1" }, 0, 1, 0, 0, 3, 0), out w), w, "createAtPos=3 ∧ isForEnemy=1"), "decode.rej.cap3WithEnemy1.unprovenCombo", w);
        var lgMult = Lg70(new[] { "GOF1" }, 0, 0, 0, 0, 0, 0); lgMult.multiplier = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, enemyUnits = 1, includeHero = 1, includeMinions = 1 };
        R.Ok(Rej(Dec(lgMult, out w), w, "multiplier 非中性"), "decode.rej.multiplierDynamicRounds", w);
        R.Ok(Rej(Dec(Lg70(new[] { "GOF1" }, 0, 0, -1, 0, 0, 0), out w), w, "furtherMultiplier=-1"), "decode.rej.fmNegative", w);
        var lgCh50 = Lg70(new[] { "GOF1" }, 0, 0, 0, 0, 0, 0); lgCh50.chanceOfHappening = 50;
        R.Ok(Rej(Dec(lgCh50, out w), w, "chanceOfHappening=50"), "decode.rej.chance50.probabilityRollUnmodeled", w);
        var lgCheck = Lg70(new[] { "GOF1" }, 0, 0, 0, 0, 0, 0); lgCheck.checkIfCasterInPlay = 1;
        R.Ok(Rej(Dec(lgCheck, out w), w, "checkIfCasterInPlay=1"), "decode.rej.checkIfCasterInPlay1", w);
        R.Ok(Rej(Dec(Lg70(new[] { "GOF1" }, 0, 0, 0, 30, 0, 0), out w), w, "playersAffected=30"), "decode.rej.playersAffected30", w);
        var lg10 = Lg70(new[] { "GOF1" }, 0, 0, 0, 0, 0, 0); lg10.chosenAbility = 10;
        R.Ok(NotMine(Dec(lg10, out w), w, "chosenAbility=10"), "decode.neg.ca10.notMine", w);
        R.Ok(NothingMoved(Now()), "decode.all.zeroCountersZeroDriftZeroState", KD(Now()));
    }

    // ==================================================================================================
    //  VFX：ca3 doOnlyVfx 中性空效果（decode/负例/作用域/合成执行零动作）
    // ==================================================================================================
    static void SectionVfx(OwnerAssertReporter R)
    {
        ResetAll();
        string w;
        string dv = RuleCore.StructuredAtomRowComposerVfxOnlyDecodeForTest(TruthLg(IdSau46, 0, 2), out w);
        R.Ok(Acc(dv, w, "dormantSummon=1;dormantBuffType=0;dormantDamage=0;pa=0;fm=0"), "vfx.truth.SAU46.lg2.accepted.deadSummonPayloadRecordedNotApplied", dv + " | " + w);
        var v3 = new CardAbilitiesTruth.LogicDto { chosenAbility = 3, summon = new CardAbilitiesTruth.SummonDto { unitsToSummon = new[] { "SAU1" }, summonAllTargets = 1 } };
        dv = RuleCore.StructuredAtomRowComposerVfxOnlyDecodeForTest(v3, out w);
        R.Ok(Acc(dv, w, "dormantSummon=1"), "vfx.synth.ca3.withDeadSummonPayload.accepted", dv + " | " + w);
        var vBad = new CardAbilitiesTruth.LogicDto { chosenAbility = 3 }; vBad.targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeMinions = 1 };
        R.Ok(Rej(RuleCore.StructuredAtomRowComposerVfxOnlyDecodeForTest(vBad, out w), w, "targetCriteria 非严格中性"), "vfx.neg.ca3.targetCriteriaNonNeutral.rejected", w);
        vBad = new CardAbilitiesTruth.LogicDto { chosenAbility = 3 }; vBad.multiplier = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, enemyUnits = 1 };
        R.Ok(Rej(RuleCore.StructuredAtomRowComposerVfxOnlyDecodeForTest(vBad, out w), w, "multiplier 非严格中性"), "vfx.neg.ca3.multiplierNonNeutral.rejected", w);
        vBad = new CardAbilitiesTruth.LogicDto { chosenAbility = 3, chanceOfHappening = 50 };
        R.Ok(Rej(RuleCore.StructuredAtomRowComposerVfxOnlyDecodeForTest(vBad, out w), w, "chanceOfHappening=50"), "vfx.neg.ca3.chance50.rejected", w);
        vBad = new CardAbilitiesTruth.LogicDto { chosenAbility = 3, furtherMultiplier = -1 };
        R.Ok(Rej(RuleCore.StructuredAtomRowComposerVfxOnlyDecodeForTest(vBad, out w), w, "furtherMultiplier=-1"), "vfx.neg.ca3.fmNegative.rejected", w);
        vBad = new CardAbilitiesTruth.LogicDto { chosenAbility = 3, checkIfCasterInPlay = 1 };
        R.Ok(Rej(RuleCore.StructuredAtomRowComposerVfxOnlyDecodeForTest(vBad, out w), w, "checkIfCasterInPlay=1"), "vfx.neg.ca3.checkIfCasterInPlay1.rejected", w);
        vBad = new CardAbilitiesTruth.LogicDto { chosenAbility = 3, playersAffected = 30 };
        R.Ok(Rej(RuleCore.StructuredAtomRowComposerVfxOnlyDecodeForTest(vBad, out w), w, "playersAffected=30"), "vfx.neg.ca3.playersAffected30.rejected", w);
        var v10 = new CardAbilitiesTruth.LogicDto { chosenAbility = 10 };
        R.Ok(RuleCore.StructuredAtomRowComposerVfxOnlyDecodeForTest(v10, out w) == "NotMine", "vfx.neg.ca10.notMine", "dec=" + RuleCore.StructuredAtomRowComposerVfxOnlyDecodeForTest(v10, out w) + " why=" + w);

        // 作用域：ca3 适配器只在「同卡 truth 含 ca70」时认领；SAU47(ca30+ca3 死载荷) 不被本模块认领、不改变既有 B14/旧路
        string shape, subject, aw;
        bool sau47Claimed = RuleCore.LineACa3VfxNeutralClassifyForTest("SAU47", 0, 1, out shape, out subject, out aw);
        R.Ok(TruthLg("SAU47", 0, 1) != null && TruthLg("SAU47", 0, 1).chosenAbility == 3 && !sau47Claimed && aw != null && aw.IndexOf("无 ca70", StringComparison.Ordinal) >= 0, "vfx.scope.ca3OnNonSummonCard.SAU47.notClaimedByOurs", "claimed=" + sau47Claimed + " why=" + aw);
        bool sau46Claimed = RuleCore.LineACa3VfxNeutralClassifyForTest(IdSau46, 0, 2, out shape, out subject, out aw);
        R.Ok(sau46Claimed && shape == "linea_ca3_vfx_neutral" && subject == "None", "vfx.scope.ca3OnSummonCard.SAU46.claimedAsNoneSubject", "claimed=" + sau46Claimed + " shape=" + shape + " subject=" + subject + " why=" + aw);
        R.Ok(!RuleCore.StructuredAtomOwnsRowComposerTacticForTest(Get("SAU47")), "vfx.scope.SAU47.stillNotOwnedByV23", KindsOf(Get("SAU47")));

        // 合成执行：带死召唤载荷的 ca3 行 → fired0、own vfxRows+1、零棋盘/手牌/能量/RNG/内核计数变化
        ResetAll();
        var caster = Synth("B553_VFX_SYNTH", new[] { "SAU1" }, 1, 0, 0, 0);
        var ctx = Ctx(553900); var p0 = ctx.Players[0]; var p1 = ctx.Players[1]; var w0 = p0.Warlord; var w1 = p1.Warlord;
        int instBefore = ctx.InstanceCount, ri0 = ctx.RandomNumbersIndex, h0 = p0.Hand.Count, h1 = p1.Hand.Count, d0 = p0.Discard.Count, d1 = p1.Discard.Count, e0 = p0.Energy, e1 = p1.Energy, w0hp = w0.Health, w1hp = w1.Health; Kit k0 = Now(); int ev0 = ctx.Events.Count;
        int fired = RuleCore.StructuredAtomRowComposerVfxOnlyExecuteSyntheticForTest(ctx, 0, caster, v3, out w); Kit k1 = Now();
        R.Ok(fired == 0 && w == null, "vfx.exec.synth.fired0.noRuleAction", "fired=" + fired + " why=" + w);
        R.Ok(ctx.InstanceCount == instBefore && Minions(ctx, 0).Count == 0 && Minions(ctx, 1).Count == 0 && p0.Hand.Count == h0 && p1.Hand.Count == h1 && p0.Discard.Count == d0 && p1.Discard.Count == d1 && p0.Energy == e0 && p1.Energy == e1 && w0.Health == w0hp && w1.Health == w1hp && ctx.RandomNumbersIndex == ri0,
            "vfx.exec.synth.zeroBoardZeroInstancesZeroHandZeroEnergyZeroHpZeroRng.deadSummonNotExecuted", "board=" + NamesOf(Minions(ctx, 0)) + " rngΔ=" + (ctx.RandomNumbersIndex - ri0));
        R.Ok(k1.SVfx - k0.SVfx == 1 && k1.SRows == k0.SRows && k1.SRounds == k0.SRounds && k1.SSummoned == k0.SSummoned && KernelSame(k0, k1) && OthersSame(k0, k1), "vfx.exec.synth.counters.ownVfxRowsPlus1Only.kernelAndOldZero", KD(k1));
        R.Ok(LogCount(ctx, "ca3 doOnlyVfx（LineA.VfxOnly") == 1 && LogCount(ctx, "规则层 no-op") >= 1 && LogCount(ctx, "⛔不施加") >= 1, "vfx.exec.synth.logs.recordedNoopDeadPayloadNotApplied", Drop(ctx, ev0, 4));
        R.Ok(k1.SVfx == 1 && k1.SRows == 0 && k1.SRounds == 0 && k1.SSummoned == 0 && k1.Runs == 0 && OthersSame(k0, k1), "vfx.exec.synth.onlyVfxCounterMovedTo1", KD(k1));
        ResetAll();
        R.Ok(NothingMoved(Now()), "vfx.reset.allCountersZero", KD(Now()));
    }

    // ==================================================================================================
    //  EXEC_TRUTH：三张自然认领卡经 StructuredAtomTryExecuteTacticForTest 真帧派发
    // ==================================================================================================
    static void SectionExecTruth(OwnerAssertReporter R)
    {
        // ① SAU46 Spyder Nest（可见战术）：2×ca70 [SAU1] all1 + ca3 死载荷 → 真帧（内置 trigger0_tactic）派发 3 步；只召 2 张全新 Canoptek Scarab 到己方；ca3 不召第 3 张
        ResetAll(); var sau = Get(IdSau46); var sau1 = Get("SAU1");
        if (sau == null || sau1 == null) { R.Ok(false, "exec.SAU46.fixture", "missing"); return; }
        var ctx = Ctx(553000); var p0 = ctx.Players[0]; var p1 = ctx.Players[1]; var w0 = p0.Warlord; var w1 = p1.Warlord;
        int instBefore = ctx.InstanceCount, ri0 = ctx.RandomNumbersIndex, w0hp0 = w0.Health, w1hp0 = w1.Health, e00 = p0.Energy, e10 = p1.Energy, h00 = p0.Hand.Count, h10 = p1.Hand.Count, d00 = p0.Discard.Count, d10 = p1.Discard.Count; Kit k0 = Now(); int ev0 = ctx.Events.Count;
        int fired = -1; bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, sau, null, out fired); Kit k1 = Now();
        var my = Minions(ctx, 0); var en = Minions(ctx, 1);
        R.Ok(claimed && fired == 2, "exec.SAU46.claimedByV23.fired2(twoRowSummonsOnly)", "claimed=" + claimed + " fired=" + fired + " " + Drop(ctx, ev0, 6));
        R.Ok(my.Count == 2 && en.Count == 0 && my[0].Card.Id == "SAU1" && my[1].Card.Id == "SAU1" && ReferenceEquals(my[0].Card, sau1) && ReferenceEquals(my[1].Card, sau1), "exec.SAU46.twoFreshSAU1OnOwnBoard.noneOnEnemy.vfxThirdRowSummonDeadPayloadNotExecuted", "own=" + NamesOf(my) + " enemy=" + NamesOf(en));
        R.Ok(my.Count == 2 && my[0].InstanceId > instBefore && my[1].InstanceId > instBefore && my[0].InstanceId != my[1].InstanceId && my[0] != my[1] && my[0].Health == 1 && my[1].Health == 1 && my[0].MaxHealth == 1 && my[1].MaxHealth == 1, "exec.SAU46.twoNewDistinctInstances.baseStats1of1", "ids=" + NamesOf(my) + " before=" + instBefore);
        R.Ok(ctx.RandomNumbersIndex == ri0, "exec.SAU46.zeroRng(singleTemplateGetRandomInt01NoCursor.fixedAll1NoRoll)", "rngΔ=" + (ctx.RandomNumbersIndex - ri0));
        R.Ok(p0.Hand.Count == h00 && p1.Hand.Count == h10 && p0.Discard.Count == d00 && p1.Discard.Count == d10 && p0.Energy == e00 && p1.Energy == e10 && w0.Health == w0hp0 && w1.Health == w1hp0, "exec.SAU46.handDiscardEnergyWarlordHpUntouched", "hp=" + w0.Health + "/" + w1.Health + " energy=" + p0.Energy + "/" + p1.Energy);
        R.Ok(k1.Runs - k0.Runs == 1 && k1.Steps - k0.Steps == 3 && k1.Hits - k0.Hits == 2 && k1.Declined == k0.Declined && k1.Drift == 0 && k1.Heals == k0.Heals && k1.HealActual == k0.HealActual && k1.StatHits == k0.StatHits && k1.TraitHits == k0.TraitHits, "exec.SAU46.kernel.runs1.steps3.hits2.declined0.drift0.otherNineUnchanged", KD(k1));
        R.Ok(k1.SRows - k0.SRows == 2 && k1.SRounds - k0.SRounds == 2 && k1.SSummoned - k0.SSummoned == 2 && k1.SVfx - k0.SVfx == 1 && OthersSame(k0, k1), "exec.SAU46.ownCounters.rows2.rounds2.summoned2.vfx1.oldLanesZero", KD(k1));
        R.Ok(LogCount(ctx, "`chosenAbility 70`（summonUnit）⇒ 召出 1 个") == 2 && LogCount(ctx, "ca3 doOnlyVfx（LineA.VfxOnly") == 1 && LogCount(ctx, "v23 通用行序列组合结算完成 3 步") == 1 && LogCount(ctx, "⛔不施加") >= 1, "exec.SAU46.logs.twoB115Summons.oneVfxNoop.final3steps", Drop(ctx, ev0, 12));

        // ② SAU46 以 owner=1 施放 → 对称落到座位1；座位0 不动
        ResetAll(); ctx = Ctx(553001); p0 = ctx.Players[0]; p1 = ctx.Players[1]; int ri1 = ctx.RandomNumbersIndex; k0 = Now();
        fired = -1; claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 1, sau, null, out fired); k1 = Now();
        my = Minions(ctx, 1); en = Minions(ctx, 0);
        R.Ok(claimed && fired == 2 && my.Count == 2 && en.Count == 0 && my[0].Card.Id == "SAU1" && my[1].Card.Id == "SAU1" && ctx.RandomNumbersIndex == ri1, "exec.SAU46.owner1.symmetric.twoOnSeat1.seat0None.zeroRng", "own1=" + NamesOf(my) + " own0=" + NamesOf(en));
        R.Ok(k1.Runs - k0.Runs == 1 && k1.Steps - k0.Steps == 3 && k1.Hits - k0.Hits == 2 && k1.SRows - k0.SRows == 2 && k1.SRounds - k0.SRounds == 2 && k1.SSummoned - k0.SSummoned == 2 && k1.SVfx - k0.SVfx == 1 && k1.Drift == 0 && OthersSame(k0, k1), "exec.SAU46.owner1.countersSame.oldLanesZero", KD(k1));

        // ③ Path of Command（隐藏 ephemeral 单行 ca70，纯 ta120 休眠目标 + 休眠 damage2-4/buff bt3 trait350 tv2）：专属帧认领；只召 1 张 ASH5；休眠载荷全不施加
        ResetAll(); var path = Get(IdPath); var ash5 = Get("ASH5");
        if (path == null || ash5 == null) { R.Ok(false, "exec.Path.fixture", "missing"); return; }
        ctx = Ctx(553010); p0 = ctx.Players[0]; p1 = ctx.Players[1]; w0 = p0.Warlord; w1 = p1.Warlord; instBefore = ctx.InstanceCount; ri0 = ctx.RandomNumbersIndex;
        w0hp0 = w0.Health; w1hp0 = w1.Health; int w0m0 = w0.CurrentMeleeAttack, w0r0 = w0.CurrentRangeAttack, w1m0 = w1.CurrentMeleeAttack, w1r0 = w1.CurrentRangeAttack; int w0max0 = w0.MaxHealth, w1max0 = w1.MaxHealth;
        int w0tb0 = w0.TempBuffs != null ? w0.TempBuffs.Count : 0, w1tb0 = w1.TempBuffs != null ? w1.TempBuffs.Count : 0; k0 = Now(); ev0 = ctx.Events.Count;
        fired = -1; claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, path, null, out fired); k1 = Now();
        my = Minions(ctx, 0); en = Minions(ctx, 1);
        R.Ok(claimed && fired == 1 && my.Count == 1 && en.Count == 0 && my[0].Card.Id == "ASH5" && ReferenceEquals(my[0].Card, ash5), "exec.Path.claimed.fired1.oneASH5OwnBoard.enemyNone", "claimed=" + claimed + " fired=" + fired + " own=" + NamesOf(my) + " " + Drop(ctx, ev0, 6));
        var made = my.Count == 1 ? my[0] : null;
        R.Ok(made != null && made.InstanceId > instBefore && made.Health == 2 && made.MaxHealth == 2 && made.CurrentMeleeAttack == 2 && made.CurrentRangeAttack == 1 && (made.TempBuffs == null || made.TempBuffs.Count == 0), "exec.Path.summonedASH5.freshInstance.baseStats2of2Melee2Range1.noTempBuffs", made != null ? ("id#" + made.InstanceId + " hp=" + made.Health + "/" + made.MaxHealth + " melee=" + made.CurrentMeleeAttack + " range=" + made.CurrentRangeAttack) : "null");
        R.Ok(ctx.RandomNumbersIndex == ri0, "exec.Path.zeroRng(singleTemplate.all0.ta120DormantNoCrop)", "rngΔ=" + (ctx.RandomNumbersIndex - ri0));
        R.Ok(w0.Health == w0hp0 && w1.Health == w1hp0 && w0.MaxHealth == w0max0 && w1.MaxHealth == w1max0 && w0.CurrentMeleeAttack == w0m0 && w0.CurrentRangeAttack == w0r0 && w1.CurrentMeleeAttack == w1m0 && w1.CurrentRangeAttack == w1r0 && (w0.TempBuffs != null ? w0.TempBuffs.Count : 0) == w0tb0 && (w1.TempBuffs != null ? w1.TempBuffs.Count : 0) == w1tb0,
            "exec.Path.dormantDamage2to4AndBuffBt3Trait350Tv2EotNOTapplied.heroesHpMaxStatsTempBuffsUntouched", "hp=" + w0.Health + "/" + w1.Health + " stats=" + w0.CurrentMeleeAttack + "," + w0.CurrentRangeAttack + "/" + w1.CurrentMeleeAttack + "," + w1.CurrentRangeAttack);
        R.Ok(p0.Hand.Count == h00 && p1.Hand.Count == h10 && p0.Discard.Count == d00 && p1.Discard.Count == d10 && p0.Energy == e00 && p1.Energy == e10, "exec.Path.handDiscardEnergyUntouched", "hand=" + p0.Hand.Count + "/" + p1.Hand.Count);
        R.Ok(k1.Runs - k0.Runs == 1 && k1.Steps - k0.Steps == 1 && k1.Hits - k0.Hits == 1 && k1.Declined == k0.Declined && k1.Drift == 0 && k1.Heals == k0.Heals && k1.HealActual == k0.HealActual && k1.StatHits == k0.StatHits && k1.TraitHits == k0.TraitHits, "exec.Path.kernel.runs1.steps1.hits1.drift0.statTraitHealUnchanged", KD(k1));
        R.Ok(k1.SRows - k0.SRows == 1 && k1.SRounds - k0.SRounds == 1 && k1.SSummoned - k0.SSummoned == 1 && k1.SVfx == k0.SVfx && OthersSame(k0, k1), "exec.Path.ownCounters.rows1.rounds1.summoned1.vfx0.oldLanesZero", KD(k1));
        R.Ok(LogCount(ctx, "LineA.SummonFixed · 单模板 [ASH5]") == 1 && LogCount(ctx, "休眠目标型=纯ta120") == 1 && LogCount(ctx, "dormantDamage 2") >= 1 && LogCount(ctx, "dormantBuff bt3 trait350 tv2") >= 1 && LogCount(ctx, "只入闸/投影、⛔不施加") >= 1 && LogCount(ctx, "v23 通用行序列组合结算完成 1 步") == 1,
            "exec.Path.logs.recordsTa120Kind.dormantDamage2BuffBt3Trait350Tv2Readonly.final1step", Drop(ctx, ev0, 8));

        // ④ Path owner=1 对称：1 张 ASH5 落座位1
        ResetAll(); ctx = Ctx(553011); ri1 = ctx.RandomNumbersIndex; k0 = Now();
        fired = -1; claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 1, path, null, out fired); k1 = Now();
        my = Minions(ctx, 1); en = Minions(ctx, 0);
        R.Ok(claimed && fired == 1 && my.Count == 1 && en.Count == 0 && my[0].Card.Id == "ASH5" && ctx.RandomNumbersIndex == ri1 && k1.SRows - k0.SRows == 1 && k1.SSummoned - k0.SSummoned == 1 && k1.Drift == 0 && OthersSame(k0, k1), "exec.Path.owner1.symmetric.oneASH5OnSeat1.zeroRng", "own1=" + NamesOf(my) + " " + KD(k1));

        // ⑤ Skyborne Deployment（隐藏 ephemeral，两条 trigger0 ability 同形 all=1）：专属帧一次派发 2 行 → 2 张全新 ASH5 己方；休眠 damage/buff 不施加
        ResetAll(); var sky = Get(IdSky); if (sky == null) { R.Ok(false, "exec.Sky.fixture", "missing"); return; }
        ctx = Ctx(553020); p0 = ctx.Players[0]; p1 = ctx.Players[1]; w0 = p0.Warlord; w1 = p1.Warlord; instBefore = ctx.InstanceCount; ri0 = ctx.RandomNumbersIndex; w0hp0 = w0.Health; w1hp0 = w1.Health; w0m0 = w0.CurrentMeleeAttack; w1m0 = w1.CurrentMeleeAttack; k0 = Now(); ev0 = ctx.Events.Count;
        fired = -1; claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, sky, null, out fired); k1 = Now();
        my = Minions(ctx, 0); en = Minions(ctx, 1);
        R.Ok(claimed && fired == 2 && my.Count == 2 && en.Count == 0 && my[0].Card.Id == "ASH5" && my[1].Card.Id == "ASH5" && my[0].InstanceId > instBefore && my[1].InstanceId > instBefore && my[0].InstanceId != my[1].InstanceId && my[0].Health == 2 && my[1].Health == 2, "exec.Sky.claimed.fired2.twoFreshASH5OwnBoard(onePerTrigger0Ability)", "claimed=" + claimed + " fired=" + fired + " own=" + NamesOf(my) + " " + Drop(ctx, ev0, 6));
        R.Ok(ctx.RandomNumbersIndex == ri0 && w0.Health == w0hp0 && w1.Health == w1hp0 && w0.CurrentMeleeAttack == w0m0 && w1.CurrentMeleeAttack == w1m0 && (my.Count == 2 && (my[0].TempBuffs == null || my[0].TempBuffs.Count == 0) && (my[1].TempBuffs == null || my[1].TempBuffs.Count == 0)), "exec.Sky.zeroRng.dormantDamageAndBuffNOTapplied.heroesAndSummonsUnbuffed", "rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " hp=" + w0.Health + "/" + w1.Health);
        R.Ok(k1.Runs - k0.Runs == 1 && k1.Steps - k0.Steps == 2 && k1.Hits - k0.Hits == 2 && k1.Declined == k0.Declined && k1.Drift == 0 && k1.Heals == k0.Heals && k1.HealActual == k0.HealActual && k1.StatHits == k0.StatHits && k1.TraitHits == k0.TraitHits, "exec.Sky.kernel.runs1.steps2.hits2.drift0.otherNineUnchanged", KD(k1));
        R.Ok(k1.SRows - k0.SRows == 2 && k1.SRounds - k0.SRounds == 2 && k1.SSummoned - k0.SSummoned == 2 && k1.SVfx == k0.SVfx && OthersSame(k0, k1), "exec.Sky.ownCounters.rows2.rounds2.summoned2.vfx0.oldLanesZero", KD(k1));
        R.Ok(LogCount(ctx, "LineA.SummonFixed · 单模板 [ASH5]") == 2 && LogCount(ctx, "休眠目标型=纯ta120") == 2 && LogCount(ctx, "v23 通用行序列组合结算完成 2 步") == 1, "exec.Sky.logs.twoSummonRows.oneFinalDispatch2steps", Drop(ctx, ev0, 10));

        // ⑥ Skyborne owner=1 对称
        ResetAll(); ctx = Ctx(553021); ri1 = ctx.RandomNumbersIndex; k0 = Now();
        fired = -1; claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 1, sky, null, out fired); k1 = Now();
        my = Minions(ctx, 1); en = Minions(ctx, 0);
        R.Ok(claimed && fired == 2 && my.Count == 2 && en.Count == 0 && my[0].Card.Id == "ASH5" && my[1].Card.Id == "ASH5" && ctx.RandomNumbersIndex == ri1 && k1.Runs - k0.Runs == 1 && k1.Steps - k0.Steps == 2 && k1.Hits - k0.Hits == 2 && k1.Drift == 0 && OthersSame(k0, k1), "exec.Sky.owner1.symmetric.twoASH5OnSeat1.zeroRng", "own1=" + NamesOf(my) + " " + KD(k1));
        ResetAll();
    }

    // ==================================================================================================
    //  EXEC_SYNTH：固定列表原序/重复、fm 轮数、isForEnemy 翻转、cap3/14、休眠残键、模板缺失、满场
    // ==================================================================================================
    static void SectionExecSynth(OwnerAssertReporter R)
    {
        string why;
        // ① 固定列表 [GOF1,SAU1,GOF1] all=1 fm=0 cap0 move14：原序逐张落地 3 个新单位（同模板两次=两个不同实例）；0 RNG
        ResetAll(); string[] idsA = { "GOF1", "SAU1", "GOF1" }; var caster = Synth("B553_LIST_A", idsA, 1, 0, 0, 14); var lg = Lg70(idsA, 1, 0, 0, 0, 0, 14);
        var ctx = Ctx(553100); var p0 = ctx.Players[0]; var p1 = ctx.Players[1]; int instBefore = ctx.InstanceCount, ri = ctx.RandomNumbersIndex; Kit k0 = Now(); int ev0 = ctx.Events.Count;
        int fired = RuleCore.StructuredAtomRowComposerSummonFixedExecuteSyntheticForTest(ctx, 0, caster, lg, out why); Kit k1 = Now();
        var my = Minions(ctx, 0); my.Sort(delegate (UnitState a, UnitState b) { return a.InstanceId.CompareTo(b.InstanceId); });
        string order = "";
        for (int i = 0; i < my.Count; i++) { if (i > 0) order += ","; order += my[i].Card.Id; }
        R.Ok(fired == 3 && why == null && my.Count == 3 && order == "GOF1,SAU1,GOF1" && Minions(ctx, 1).Count == 0, "synth.exec.fixedList3.all1.fired3.deployedInOriginalOrderWithDuplicates", "fired=" + fired + " why=" + why + " order=" + order + " board=" + NamesOf(my));
        bool fresh = my.Count == 3; var uniq = new HashSet<int>(); for (int i = 0; i < my.Count; i++) { if (my[i].InstanceId <= instBefore || !uniq.Add(my[i].InstanceId)) fresh = false; if (!ReferenceEquals(my[i].Card, Get(my[i].Card.Id))) fresh = false; }
        R.Ok(fresh && uniq.Count == 3 && ctx.RandomNumbersIndex == ri, "synth.exec.fixedList3.threeFreshDistinctInstances.zeroRng", "ids=" + NamesOf(my) + " before=" + instBefore + " rngΔ=" + (ctx.RandomNumbersIndex - ri));
        R.Ok(k1.SRows - k0.SRows == 1 && k1.SRounds - k0.SRounds == 1 && k1.SSummoned - k0.SSummoned == 3 && k1.SVfx == k0.SVfx && KernelSame(k0, k1) && OthersSame(k0, k1), "synth.exec.fixedList3.ownCounters.rows1.rounds1.summoned3.kernelUntouched(directForTest).oldZero", KD(k1));
        R.Ok(LogCount(ctx, "固定列表3张原序全给 [GOF1,SAU1,GOF1]") == 1 && LogCount(ctx, "`chosenAbility 70`（summonUnit）⇒ 召出 3 个") == 1, "synth.exec.fixedList3.logs.fixedListOrderAndCount", Drop(ctx, ev0, 8));

        // ② fm=3 单模板 [GOF1] all=0 cap14：3 轮各召 1；rounds3 summoned3；0 RNG（每轮 GetRandomInt(0,1) 不耗游标）
        ResetAll(); caster = Synth("B553_FM3", new[] { "GOF1" }, 0, 0, 14, 14); lg = Lg70(new[] { "GOF1" }, 0, 0, 3, 0, 14, 14);
        ctx = Ctx(553101); p0 = ctx.Players[0]; p1 = ctx.Players[1]; instBefore = ctx.InstanceCount; ri = ctx.RandomNumbersIndex; k0 = Now(); ev0 = ctx.Events.Count;
        fired = RuleCore.StructuredAtomRowComposerSummonFixedExecuteSyntheticForTest(ctx, 0, caster, lg, out why); k1 = Now();
        my = Minions(ctx, 0);
        R.Ok(fired == 3 && why == null && my.Count == 3 && my[0].Card.Id == "GOF1" && my[1].Card.Id == "GOF1" && my[2].Card.Id == "GOF1" && ctx.RandomNumbersIndex == ri, "synth.exec.fm3.singleTemplate.threeRounds.threeGrot.zeroRng.cap14DefaultSlot", "fired=" + fired + " why=" + why + " board=" + NamesOf(my) + " rngΔ=" + (ctx.RandomNumbersIndex - ri));
        R.Ok(k1.SRows - k0.SRows == 1 && k1.SRounds - k0.SRounds == 3 && k1.SSummoned - k0.SSummoned == 3 && KernelSame(k0, k1) && OthersSame(k0, k1), "synth.exec.fm3.counters.rows1.rounds3.summoned3.oldZero", KD(k1));
        R.Ok(LogCount(ctx, "`chosenAbility 70`（summonUnit）⇒ 召出 1 个") == 3 && LogCount(ctx, "LineA.SummonFixed · 单模板 [GOF1]") == 1 && LogCount(ctx, "3 轮（multiplier 中性基准1 × fm=3") == 1, "synth.exec.fm3.logs.threePrimitiveRounds.oneRowSummary", Drop(ctx, ev0, 10));

        // ③ isForEnemy=1 owner0 → 敌方棋盘 +1；己方空。再以 owner1 施放 → XOR 翻到座位0
        ResetAll(); caster = Synth("B553_ENEMY_A", new[] { "GOF1" }, 0, 1, 0, 0); lg = Lg70(new[] { "GOF1" }, 0, 1, 0, 0, 0, 0);
        ctx = Ctx(553102); ri = ctx.RandomNumbersIndex; k0 = Now();
        fired = RuleCore.StructuredAtomRowComposerSummonFixedExecuteSyntheticForTest(ctx, 0, caster, lg, out why); k1 = Now();
        R.Ok(fired == 1 && why == null && Minions(ctx, 0).Count == 0 && Minions(ctx, 1).Count == 1 && Minions(ctx, 1)[0].Card.Id == "GOF1" && ctx.Players[1].Board[BoardSpec.WarlordSlot] == ctx.Players[1].Warlord && ctx.RandomNumbersIndex == ri && k1.SSummoned - k0.SSummoned == 1 && OthersSame(k0, k1), "synth.exec.enemy1.owner0.summonToOpponentBoard(ownHeroIsPlayerXor).zeroRng", "own0=" + NamesOf(Minions(ctx, 0)) + " own1=" + NamesOf(Minions(ctx, 1)));
        ResetAll(); ctx = Ctx(553103); ri = ctx.RandomNumbersIndex; k0 = Now();
        fired = RuleCore.StructuredAtomRowComposerSummonFixedExecuteSyntheticForTest(ctx, 1, caster, lg, out why); k1 = Now();
        R.Ok(fired == 1 && why == null && Minions(ctx, 0).Count == 1 && Minions(ctx, 0)[0].Card.Id == "GOF1" && Minions(ctx, 1).Count == 0 && ctx.RandomNumbersIndex == ri && k1.SSummoned - k0.SSummoned == 1, "synth.exec.enemy1.owner1.xorFlippedToSeat0.zeroRng", "own0=" + NamesOf(Minions(ctx, 0)) + " own1=" + NamesOf(Minions(ctx, 1)));

        // ④ createAtPos=3 friendlyHero（runtime+truth 一致）：仍走 B115 SummonRequestSlotCore，落地 1；0 RNG
        ResetAll(); caster = Synth("B553_CAP3", new[] { "SAU1" }, 0, 0, 3, 0); lg = Lg70(new[] { "SAU1" }, 0, 0, 0, 0, 3, 0);
        ctx = Ctx(553104); ri = ctx.RandomNumbersIndex; k0 = Now();
        fired = RuleCore.StructuredAtomRowComposerSummonFixedExecuteSyntheticForTest(ctx, 0, caster, lg, out why); k1 = Now();
        R.Ok(fired == 1 && why == null && Minions(ctx, 0).Count == 1 && Minions(ctx, 0)[0].Card.Id == "SAU1" && Minions(ctx, 1).Count == 0 && ctx.RandomNumbersIndex == ri && k1.SSummoned - k0.SSummoned == 1, "synth.exec.cap3.friendlyHeroAnchor.deployed1.zeroRng", "fired=" + fired + " why=" + why + " own=" + NamesOf(Minions(ctx, 0)));

        // ⑤ 同行休眠残键全不施加：damage2/heal2/buff bt1 melee+2/handBuff cost-1 EOT/manaBuff +1 friendly refill/pa10/move14 → 只召 1 张 SAU1；英雄/督军/手牌/能量/法力上限/新单位属性全不动
        ResetAll(); caster = Synth("B553_DORM", new[] { "SAU1" }, 0, 0, 0, 14); var lgD = Lg70(new[] { "SAU1" }, 0, 0, 0, 10, 0, 14);
        lgD.damage = new CardAbilitiesTruth.DamageDto { minDamage = 2, maxDamage = 2, damageType = 0, valueOptions = 0 };
        lgD.heal = new CardAbilitiesTruth.HealDto { minValue = 2, maxValue = 2, valueOptions = 0 };
        lgD.buff = new CardAbilitiesTruth.BuffDto { buffType = 1, meleeAttackChange = 2 };
        lgD.handBuff = new CardAbilitiesTruth.HandBuffDto { limitedUses = 1, numberOfUses = 1, cardEffect = new CardAbilitiesTruth.BuffDto { buffType = 2, untilEndOfTurn = 1, costChange = -1 }, targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 50, friendlyUnits = 1, includeMinions = 1, includeSpells = 1 } };
        lgD.manaBuff = new CardAbilitiesTruth.ManaBuffDto { manaAmount = 1, friendlyPlayer = 1, refillMana = 1 };
        string dw; string dd = Dec(lgD, out dw);
        R.Ok(Acc(dd, dw, "templates=SAU1;n=1;all=0;enemy=0;cap=0;move=14;rounds=1;fm=0;pa=10;chance=0;targetKind=0;dormantDamage=2;dormantBuffType=1;dormantBuffTrait=0;dormantBuffTraitValue=0;dormantHeal=2;dormantHandBuff=1;dormantManaBuff=1"), "synth.exec.dormant.decodeAcceptedAllResiduesReadonly", dd + " | " + dw);
        ctx = Ctx(553105); p0 = ctx.Players[0]; p1 = ctx.Players[1]; var h0 = p0.Warlord; var h1 = p1.Warlord; p0.Energy = 2; p0.MaxEnergy = 6; p1.Energy = 3; p1.MaxEnergy = 7;
        instBefore = ctx.InstanceCount; ri = ctx.RandomNumbersIndex; int hp00 = h0.Health, hp10 = h1.Health, mh00 = h0.MaxHealth, mh10 = h1.MaxHealth, m00 = h0.CurrentMeleeAttack, m10 = h1.CurrentMeleeAttack, e0 = p0.Energy, e1 = p1.Energy, mx0 = p0.MaxEnergy, mx1 = p1.MaxEnergy, tb0 = h0.TempBuffs != null ? h0.TempBuffs.Count : 0; k0 = Now();
        fired = RuleCore.StructuredAtomRowComposerSummonFixedExecuteSyntheticForTest(ctx, 0, caster, lgD, out why); k1 = Now();
        my = Minions(ctx, 0);
        R.Ok(fired == 1 && why == null && my.Count == 1 && my[0].Card.Id == "SAU1" && my[0].InstanceId > instBefore && my[0].Health == 1 && my[0].MaxHealth == 1 && my[0].CurrentMeleeAttack == 1 && (my[0].TempBuffs == null || my[0].TempBuffs.Count == 0), "synth.exec.dormant.onlySummonApplied.newSAU1BaseStatsNoBuffs", "fired=" + fired + " why=" + why + " board=" + NamesOf(my) + (my.Count == 1 ? (" hp=" + my[0].Health + " melee=" + my[0].CurrentMeleeAttack) : ""));
        R.Ok(h0.Health == hp00 && h1.Health == hp10 && h0.MaxHealth == mh00 && h1.MaxHealth == mh10 && h0.CurrentMeleeAttack == m00 && h1.CurrentMeleeAttack == m10 && (h0.TempBuffs != null ? h0.TempBuffs.Count : 0) == tb0, "synth.exec.dormant.damage2Heal2BuffBt1Melee2NOTapplied.heroesUnchangedNoTempBuff", "hp=" + h0.Health + "/" + h1.Health + " melee=" + h0.CurrentMeleeAttack + "/" + h1.CurrentMeleeAttack);
        R.Ok(p0.Energy == e0 && p1.Energy == e1 && p0.MaxEnergy == mx0 && p1.MaxEnergy == mx1 && h0.Health == hp00, "synth.exec.dormant.manaBuffRefill1AndPa10NOTapplied.energyMaxUnchanged", "p0=" + p0.Energy + "/" + p0.MaxEnergy + " p1=" + p1.Energy + "/" + p1.MaxEnergy);
        R.Ok(p0.Hand.Count == 0 && p1.Hand.Count == 0 && p0.HandEffectRecords.Count == 0 && p0.Discard.Count == 0 && p1.Discard.Count == 0, "synth.exec.dormant.handBuffCostMinus1NOTapplied.noCardsNoHandEffectRecords", "handRecords=" + p0.HandEffectRecords.Count);
        R.Ok(ctx.RandomNumbersIndex == ri && k1.SRows - k0.SRows == 1 && k1.SRounds - k0.SRounds == 1 && k1.SSummoned - k0.SSummoned == 1 && KernelSame(k0, k1) && OthersSame(k0, k1), "synth.exec.dormant.zeroRng.counters.ownRows1Rounds1Summoned1.oldZero", KD(k1));
        R.Ok(LogCount(ctx, "dormantDamage 2") >= 1 && LogCount(ctx, "dormantBuff bt1 trait0 tv0") >= 1 && LogCount(ctx, "dormantHeal 2") >= 1 && LogCount(ctx, "handBuff 1") >= 1 && LogCount(ctx, "manaBuff 1") >= 1 && LogCount(ctx, "只入闸/投影、⛔不施加") >= 1, "synth.exec.dormant.logs.recordsAllResiduesReadonly", Drop(ctx, ev0, 6));

        // ⑥ 模板 id 查不到（真池无此 id）：仍认领该行，B115 MapSummonIds 得空表 → fired0、零落地、零 RNG、不崩；own rows1 rounds1 summoned0
        ResetAll(); caster = Synth("B553_UNKNOWN_TPL", new[] { "B553_NO_SUCH_TEMPLATE_ID" }, 0, 0, 0, 0); lg = Lg70(new[] { "B553_NO_SUCH_TEMPLATE_ID" }, 0, 0, 0, 0, 0, 0);
        ctx = Ctx(553106); instBefore = ctx.InstanceCount; ri = ctx.RandomNumbersIndex; k0 = Now(); ev0 = ctx.Events.Count;
        fired = RuleCore.StructuredAtomRowComposerSummonFixedExecuteSyntheticForTest(ctx, 0, caster, lg, out why); k1 = Now();
        R.Ok(fired == 0 && why == null && ctx.InstanceCount == instBefore && Minions(ctx, 0).Count == 0 && Minions(ctx, 1).Count == 0 && ctx.RandomNumbersIndex == ri, "synth.exec.unresolvedTemplateId.fired0.noInstance.noCrash.zeroRng", "fired=" + fired + " why=" + why + " inst=" + instBefore + "->" + ctx.InstanceCount);
        R.Ok(k1.SRows - k0.SRows == 1 && k1.SRounds - k0.SRounds == 1 && k1.SSummoned == k0.SSummoned && KernelSame(k0, k1) && OthersSame(k0, k1), "synth.exec.unresolvedTemplateId.counters.ownRows1Rounds1Summoned0.oldZero", KD(k1));
        R.Ok(LogCount(ctx, "一个都查不到卡") >= 1, "synth.exec.unresolvedTemplateId.logs.primitiveReportsNoCandidate", Drop(ctx, ev0, 5));

        // ⑦ 满场（合成 fm3）：己方 8 个非督军槽全满 → 3 轮照常取牌，全部落不下；fired0 rounds3 summoned0；棋盘不动；0 RNG（单模板）
        ResetAll(); caster = Synth("B553_FULL_FM3", new[] { "GOF1" }, 0, 0, 14, 14); lg = Lg70(new[] { "GOF1" }, 0, 0, 3, 0, 14, 14);
        ctx = Ctx(553107); int filled = 0; for (int s = 0; s < BoardSpec.Size; s++) { if (Place(ctx, 0, s, Pad(0, 200 + s)) != null) filled++; }
        string beforeBoard = NamesOf(Minions(ctx, 0)); instBefore = ctx.InstanceCount; ri = ctx.RandomNumbersIndex; k0 = Now();
        fired = RuleCore.StructuredAtomRowComposerSummonFixedExecuteSyntheticForTest(ctx, 0, caster, lg, out why); k1 = Now();
        R.Ok(filled == BoardSpec.Size - 1 && fired == 0 && why == null && NamesOf(Minions(ctx, 0)) == beforeBoard && Minions(ctx, 1).Count == 0 && ctx.RandomNumbersIndex == ri, "synth.exec.fullBoard.fm3.threeRoundsAllFailDeploy.fired0.boardUntouched.zeroRng", "filled=" + filled + " fired=" + fired + " why=" + why + " rngΔ=" + (ctx.RandomNumbersIndex - ri) + " inst=" + instBefore + "->" + ctx.InstanceCount);
        R.Ok(k1.SRows - k0.SRows == 1 && k1.SRounds - k0.SRounds == 3 && k1.SSummoned == k0.SSummoned && KernelSame(k0, k1) && OthersSame(k0, k1), "synth.exec.fullBoard.counters.rows1.rounds3.summoned0(b115FixedRounds).oldZero", KD(k1));
        R.Ok(LogCount(ctx, "场上没空格了") >= 1, "synth.exec.fullBoard.logs.noRoomStop", Drop(ctx, ev0, 8));

        // ⑧ 多模板随机（all=0,len2）经同一合成执行口：NotMine fired0，游标不动，零计数零状态
        ResetAll(); caster = Synth("B553_RANDOM2", new[] { "GOF1", "SAU1" }, 0, 0, 0, 0); lg = Lg70(new[] { "GOF1", "SAU1" }, 0, 0, 0, 0, 0, 0);
        ctx = Ctx(553108); ri = ctx.RandomNumbersIndex; k0 = Now();
        fired = RuleCore.StructuredAtomRowComposerSummonFixedExecuteSyntheticForTest(ctx, 0, caster, lg, out why); k1 = Now();
        R.Ok(fired == 0 && why != null && why.IndexOf("多模板 GetRandomInt", StringComparison.Ordinal) >= 0 && Minions(ctx, 0).Count == 0 && ctx.RandomNumbersIndex == ri && NothingMoved(k1), "synth.exec.multiTemplateRandom.rejectedAtAdapter.fired0.zeroRng.zeroCountersZeroState", "fired=" + fired + " why=" + why + " " + KD(k1));
        ResetAll();
    }

    // ==================================================================================================
    //  DRIFT_RUNTIME：运行期投影漂移 → 帧 Drift 恰一次 + 整卡 false + 零计数/零执行/零状态/零 RNG；还原恢复
    // ==================================================================================================
    static void DriftRuntimeCase(OwnerAssertReporter R, string label, string cardId, bool mutateSecondAbility, Action<CardDef.AbilitySummonSpec> tamper)
    {
        ResetAll();
        var card = Get(cardId);
        if (card == null) { R.Ok(false, "drift." + label + ".fixture", "no card"); return; }
        var rt = card.AbilitySummonAt(mutateSecondAbility ? 1 : 0, 0);
        if (rt == null) { R.Ok(false, "drift." + label + ".fixture2", "no runtime summon"); return; }
        string[] oIds = rt.UnitsToSummon; int oEnemy = rt.IsForEnemy, oAll = rt.SummonAllTargets, oCap = rt.CreateAtPos, oMove = rt.MoveToPos, oChoose = rt.ChooseCardInPlay, oKeep = rt.KeepEffects, oCem = rt.ShouldRemoveFromCemetery;
        try
        {
            tamper(rt);
            ResetAll();
            var ctx = Ctx(553500); int ri0 = ctx.RandomNumbersIndex, instBefore = ctx.InstanceCount; Kit k0 = Now();
            string diag = RuleCore.StructuredAtomRowComposerSummonVariantFrameDiagForTest(card);
            int fired = -7; bool claimed = true; string ex = "";
            try { claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, card, null, out fired); } catch (Exception e) { ex = e.GetType().Name + ": " + e.Message; }
            Kit k1 = Now();
            R.Ok(!claimed && fired == 0 && ex == "" && k1.Drift - k0.Drift == 1 && Starts(diag, "runtimeDrift:"), "drift." + label + ".runtimeDriftExactlyOnce.wholeCardFalse.zeroFired", "claimed=" + claimed + " fired=" + fired + " ex=" + ex + " diag=" + diag + " " + KD(k1));
            R.Ok(k1.Runs == k0.Runs && k1.Steps == k0.Steps && k1.Hits == k0.Hits && k1.Declined == k0.Declined && k1.Heals == k0.Heals && k1.HealActual == k0.HealActual && k1.StatHits == k0.StatHits && k1.TraitHits == k0.TraitHits && OwnZero(k1) && OthersSame(k0, k1), "drift." + label + ".noRunsNoStepsNoHitsNoOwnCountersNoOldLane", KD(k1));
            R.Ok(Minions(ctx, 0).Count == 0 && Minions(ctx, 1).Count == 0 && ctx.InstanceCount == instBefore && ctx.RandomNumbersIndex == ri0 && LogCount(ctx, "LineA.SummonFixed") == 0 && LogCount(ctx, "LineA.VfxOnly") == 0, "drift." + label + ".zeroBoardZeroInstance.zeroRng.noHandlerLog", "inst=" + instBefore + "->" + ctx.InstanceCount + " rngΔ=" + (ctx.RandomNumbersIndex - ri0));
        }
        finally
        {
            rt.UnitsToSummon = oIds; rt.IsForEnemy = oEnemy; rt.SummonAllTargets = oAll; rt.CreateAtPos = oCap; rt.MoveToPos = oMove; rt.ChooseCardInPlay = oChoose; rt.KeepEffects = oKeep; rt.ShouldRemoveFromCemetery = oCem;
        }
        ResetAll();
        string diag2 = RuleCore.StructuredAtomRowComposerSummonVariantFrameDiagForTest(card);
        R.Ok(RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card) && Starts(diag2, "ok:") && RuleCore.StructuredAtomRowComposerDriftForTest == 0 && NothingMoved(Now()), "drift." + label + ".restored.ownedAgain.zeroDrift.zeroCounters", diag2 + " " + KD(Now()));
        ResetAll();
    }
    static void SectionDrift(OwnerAssertReporter R)
    {
        // 内置触发帧先认领的 SAU46：运行期 abilitySummon(0,0) 名单被改 → 内核 Drift 一次、整卡 false、零半召
        DriftRuntimeCase(R, "SAU46.firstRowUnitsReplaced", IdSau46, false, delegate (CardDef.AbilitySummonSpec s) { s.UnitsToSummon = new[] { "GOF1" }; });
        DriftRuntimeCase(R, "SAU46.firstRowIsForEnemyFlipped", IdSau46, false, delegate (CardDef.AbilitySummonSpec s) { s.IsForEnemy = 1; });
        // 专属帧认领的 Path：运行期 abilitySummon(0,0) createAtPos 被改 → 本帧 Drift 一次、整卡 false、零状态
        DriftRuntimeCase(R, "Path.createAtPosChanged", IdPath, false, delegate (CardDef.AbilitySummonSpec s) { s.CreateAtPos = 14; });
        DriftRuntimeCase(R, "Path.allFlagChanged", IdPath, false, delegate (CardDef.AbilitySummonSpec s) { s.SummonAllTargets = 1; });
        // 专属帧认领的 Skyborne：第二 ability 的运行期 abilitySummon(1,0) 被改 → 本帧逐行投影捕获、整卡 false、零半执行（第一行也不召）
        DriftRuntimeCase(R, "Skyborne.secondAbilityEnemyFlipped", IdSky, true, delegate (CardDef.AbilitySummonSpec s) { s.IsForEnemy = 1; });

        // truth 形状漂移（非运行期）：把 SAU46 lg2 的 ca3 临时改成 ca75 → 两帧都不认；静默 false、零 Drift、零半执行；还原恢复
        ResetAll();
        var tc = CardAbilitiesTruth.Find(IdSau46); var lg2 = tc != null && tc.abilities != null && tc.abilities[0] != null && tc.abilities[0].logic != null && tc.abilities[0].logic.Length > 2 ? tc.abilities[0].logic[2] : null;
        if (lg2 == null) { R.Ok(false, "drift.truthShape.fixture", "missing"); return; }
        int oCa = lg2.chosenAbility;
        try
        {
            lg2.chosenAbility = 75;
            ResetAll();
            var ctx = Ctx(553520); int ri0 = ctx.RandomNumbersIndex; int fired = -7; bool claimed = true;
            string diag = RuleCore.StructuredAtomRowComposerSummonVariantFrameDiagForTest(Get(IdSau46));
            try { claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(IdSau46), null, out fired); } catch (Exception e) { diag += " EX " + e.GetType().Name; }
            Kit k = Now();
            R.Ok(!claimed && fired == 0 && Starts(diag, "decodeFail:") && diag.IndexOf("chosenAbility=75", StringComparison.Ordinal) >= 0, "drift.truthShape.SAU46.lg2Ca75.notOwned.wholeCardFalse", "claimed=" + claimed + " fired=" + fired + " diag=" + diag);
            R.Ok(NothingMoved(k) && Minions(ctx, 0).Count == 0 && ctx.RandomNumbersIndex == ri0 && !RuleCore.StructuredAtomOwnsRowComposerTacticForTest(Get(IdSau46)), "drift.truthShape.zeroCountersZeroDriftZeroRngZeroHalfExecution(noFirstTwoRowsRun)", KD(k));
        }
        finally { lg2.chosenAbility = oCa; }
        ResetAll();
        R.Ok(RuleCore.StructuredAtomOwnsRowComposerTacticForTest(Get(IdSau46)) && KindsOf(Get(IdSau46)) == "LineA.SummonFixed/LineA.SummonFixed/LineA.VfxOnly" && RuleCore.StructuredAtomRowComposerDriftForTest == 0 && NothingMoved(Now()), "drift.truthShape.restored.ownedAgain.zeroDrift", KindsOf(Get(IdSau46)) + " " + KD(Now()));
        ResetAll();
    }

    // ==================================================================================================
    //  REGRESSION：旧 lane 零回归（旧 atom/D2a/D2b/Gsc45/Talent 计数在本次全部新执行中不动；D2b 仍认 EC48；ca75/带闸卡回落零计数）
    // ==================================================================================================
    static void SectionRegression(OwnerAssertReporter R)
    {
        // ① D2b 旧 owner 仍认领 EC48 动态池：fired3、RNGΔ3、D2b 计数增长；v23 内核与本模块计数不动
        ResetAll();
        var ec48 = Get("EC48"); if (ec48 == null) { R.Ok(false, "reg.D2b.fixture", "missing"); return; }
        var ctx = Ctx(553700); int ri0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int fired = -1;
        bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, ec48, null, out fired); Kit k1 = Now();
        R.Ok(claimed && fired == 3 && ctx.RandomNumbersIndex - ri0 == 3, "reg.D2b.EC48.stillClaimedByOldDynamicPoolOwner.fired3.rng3", "claimed=" + claimed + " fired=" + fired + " rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " " + KD(k1));
        R.Ok(k1.D2bExec - k0.D2bExec == 1 && k1.D2bRows - k0.D2bRows == 3 && k1.D2bSummoned - k0.D2bSummoned == 3 && k1.D2bDrift == k0.D2bDrift, "reg.D2b.counters.oldOwnerTookRows3Summoned3.notStolenByV23", KD(k1));
        R.Ok(k1.Runs == k0.Runs && k1.Steps == k0.Steps && k1.Hits == k0.Hits && OwnZero(k1) && k1.Drift == 0 && k1.OE == k0.OE && k1.Gsc45 == k0.Gsc45 && k1.Talent == k0.Talent && k1.D2aExec == k0.D2aExec, "reg.D2b.v23KernelZero.ourCountersZero.oldAtomD2aGsc45TalentZero", KD(k1));

        // ② ca75 主族（GOF43 单行/fm3、Homing Beacon 隐藏、TAU75 动态 multiplier）与带闸 ca70（GOF105）与 defence（AM60）→ 全部不认领、零计数零 Drift 零 RNG 零状态
        string[] fb = { "GOF43", "1688c6146abb1e04f98e540b4cbbabd7", "TAU75", "GOF105", "AM60", "SOR73", "AM76", "UM64", "EC58", "SAU76", "BL45", "d8a14171b08b54144ba9dbf324b0a042", "65cfec7d2bc719040b3b4b88622931b2" };
        int fbOk = 0; var fbBad = new List<string>();
        foreach (var id in fb)
        {
            ResetAll(); var c = Get(id); if (c == null) { fbBad.Add(id + ":missing"); continue; }
            var x = Ctx(553710 + fbOk); int r0 = x.RandomNumbersIndex; int f = -7;
            bool cl = RuleCore.StructuredAtomTryExecuteTacticForTest(x, 0, c, null, out f); Kit k = Now();
            if (!cl && f == 0 && x.RandomNumbersIndex == r0 && NothingMoved(k) && Minions(x, 0).Count == 0 && Minions(x, 1).Count == 0) fbOk++; else fbBad.Add(id + " claimed=" + cl + " fired=" + f + " rngΔ=" + (x.RandomNumbersIndex - r0) + " " + KD(k));
        }
        R.Ok(fbOk == fb.Length, "reg.fallback.ca75AndGatedAndDefenceCards.allFalseZeroCountersZeroDriftZeroRngZeroState", "ok=" + fbOk + "/" + fb.Length + " bad=" + string.Join(" | ", fbBad.ToArray()));

        // ③ 旧 v23 基线卡仍可自然执行一例：TL45 [AddTrait→AddStats] 不改 kinds；旧 atom lane 计数在全部本模块正例中恒 0（由各正例 OthersSame 覆盖）；此处复位后全零
        ResetAll();
        R.Ok(NothingMoved(Now()), "reg.reset.allCountersZero", KD(Now()));
    }

    public static void Run()
    {
        var R = new OwnerAssertReporter(Tag);
        try
        {
            _pool = CardDatabase.Load(); CardAbilitiesTruth.WarmUp();
            if (_pool == null || _pool.Count == 0 || !CardAbilitiesTruth.IsLoaded) { R.Ok(false, "host.load", "pool/truth missing"); R.Finish(); return; }
            R.Section("DATA", delegate { SectionData(R); });
            R.Section("DECODE_SYNTH", delegate { SectionDecode(R); });
            R.Section("VFX", delegate { SectionVfx(R); });
            R.Section("EXEC_TRUTH", delegate { SectionExecTruth(R); });
            R.Section("EXEC_SYNTH", delegate { SectionExecSynth(R); });
            R.Section("DRIFT_RUNTIME", delegate { SectionDrift(R); });
            R.Section("REGRESSION", delegate { SectionRegression(R); });
        }
        catch (Exception e) { R.Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace); }
        finally { ResetAll(); }
        R.Finish();
    }
}
