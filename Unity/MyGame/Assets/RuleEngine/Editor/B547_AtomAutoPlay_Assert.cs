// B547_AtomAutoPlay_Assert.cs — 会话511 · Wave4 · 线 autoplay：ca250 autoPlayFromHand 原子（LineA.AutoPlayFromHand）断言
// 被测 = Core/StructuredAbility_AtomComposer_LineA_AutoPlay.cs（LineACa250AutoPlayAdapter / LineAAutoPlayHandler / 独立计数 / ForTest 诊断口）
//        + V24_LineA.cs（槽注册：适配器在列尾、handler LineA.AutoPlayFromHand）+ AtomComposer.cs（Reset 归零本原子计数）。
// 证据分层（L1 离屏/Editor；不是原版动态对拍）：
//   A) live truth 全量普查（13 行 ca250 / 4 卡）：仅 BL55 ab0..3 lg1 四行 Accepted；其余 9 行 NotMine；全库无其它行被误认。
//   B) 合成 DTO 正/负/边界解码；C) 真 live truth 行（BL55 运行期真卡）经 ForTest 直调同一 adapter+handler.ExecuteRow → 既有唯一原语 DeployFree(fromHand:true)
//      + 真实手牌/棋盘/信号/计数；D) 合成 DTO 边界（多目标原序、maxTargets=0、需裁剪拦截、非部队拦截、重复引用、非手牌）；E) 运行期投影漂移 + 旧 lane 零回归。
//   ⛔ 不跑 Unity/游戏/git；不写 truth/Resources/台账。
using System;
using System.Collections.Generic;
using System.Text;
using RuleEngine;

public static class B547_AtomAutoPlay_Assert
{
    const string Tag = "B547ATOMAUTOPLAY";
    const string Kind = "LineA.AutoPlayFromHand";
    const int SeedBase = 547000;
    static List<CardDef> _pool;
    static CardDef _troopA, _troopB, _troopC, _casterTactic;

    // ── 计数访问器（本原子独立 + 内核九计数 + 其它 owner 只读 ForTest）────────────────────────────────────
    sealed class Kit
    {
        public int Runs, Steps, Hits, Declined, Drift, Heals, HealActual, StatHits, TraitHits;
        public int ARows, ATargets, ADeployed, AFull, ANotInHand, AUnsup;
        public int CFrows, D2bExec;
    }
    static Kit Now()
    {
        return new Kit
        {
            Runs = RuleCore.StructuredAtomRowComposerRunsForTest, Steps = RuleCore.StructuredAtomRowComposerStepsForTest, Hits = RuleCore.StructuredAtomRowComposerHitsForTest,
            Declined = RuleCore.StructuredAtomRowComposerDeclinedForTest, Drift = RuleCore.StructuredAtomRowComposerDriftForTest, Heals = RuleCore.StructuredAtomRowComposerHealsForTest,
            HealActual = RuleCore.StructuredAtomRowComposerHealActualForTest, StatHits = RuleCore.StructuredAtomRowComposerStatHitsForTest, TraitHits = RuleCore.StructuredAtomRowComposerTraitHitsForTest,
            ARows = RuleCore.StructuredAtomRowComposerAutoPlayRowsForTest, ATargets = RuleCore.StructuredAtomRowComposerAutoPlayTargetsForTest, ADeployed = RuleCore.StructuredAtomRowComposerAutoPlayDeployedForTest,
            AFull = RuleCore.StructuredAtomRowComposerAutoPlayFullForTest, ANotInHand = RuleCore.StructuredAtomRowComposerAutoPlayNotInHandForTest, AUnsup = RuleCore.StructuredAtomRowComposerAutoPlayUnsupportedForTest,
            CFrows = RuleCore.StructuredAtomRowComposerCreateRowsForTest, D2bExec = RuleCore.StructuredChoiceDynExecutionsForTest,
        };
    }
    static bool NothingMoved(Kit a) { return a.Runs == 0 && a.Steps == 0 && a.Hits == 0 && a.Declined == 0 && a.Drift == 0 && a.Heals == 0 && a.HealActual == 0 && a.StatHits == 0 && a.TraitHits == 0 && a.ARows == 0 && a.ATargets == 0 && a.ADeployed == 0 && a.AFull == 0 && a.ANotInHand == 0 && a.AUnsup == 0; }
    static bool KernelZero(Kit a) { return a.Runs == 0 && a.Steps == 0 && a.Hits == 0 && a.Declined == 0 && a.Drift == 0 && a.Heals == 0 && a.HealActual == 0 && a.StatHits == 0 && a.TraitHits == 0; }
    static bool OthersZero(Kit a) { return a.CFrows == 0 && a.D2bExec == 0; }
    static string KD(Kit a) { return "kernel[runs=" + a.Runs + " steps=" + a.Steps + " hits=" + a.Hits + " declined=" + a.Declined + " drift=" + a.Drift + " heals=" + a.Heals + " stat=" + a.StatHits + " trait=" + a.TraitHits + "] " + AD(a); }
    static string AD(Kit a) { return "auto[rows=" + a.ARows + " targets=" + a.ATargets + " deployed=" + a.ADeployed + " full=" + a.AFull + " notInHand=" + a.ANotInHand + " unsupported=" + a.AUnsup + "]"; }
    static bool AutoDelta(Kit b, Kit a, int rows, int targets, int deployed, int full, int notInHand, int unsup)
    { return a.ARows - b.ARows == rows && a.ATargets - b.ATargets == targets && a.ADeployed - b.ADeployed == deployed && a.AFull - b.AFull == full && a.ANotInHand - b.ANotInHand == notInHand && a.AUnsup - b.AUnsup == unsup; }
    static void ResetAll()
    {
        RuleCore.ResetStructuredAtomForTest(); RuleCore.ResetStructuredAtomRowComposerForTest(); RuleCore.ResetStructuredGsc45ForTest(); RuleCore.ResetStructuredTalentGrantForTest();
        RuleCore.ResetStructuredChoiceCa100ForTest(); RuleCore.ResetStructuredChoiceDynForTest();
    }

    // ── 夹具（同 B538：真池 CardDatabase.Load + 合成督军/部队；不跑 Unity/游戏）──────────────────────────────
    static CardDef Get(string id) { if (_pool == null || id == null) return null; for (int i = 0; i < _pool.Count; i++) if (_pool[i] != null && _pool[i].Id == id) return _pool[i]; return null; }
    static CardDef Pad(int p, int i) { return new CardDef("B547_PAD_" + p + "_" + i, "Pad" + i, "unit", "", "common", "Test", 1, 0, 1, 0); }
    static CardDef Hero(string id) { return new CardDef(id, id, "hero", "", null, "Test", 0, 0, 30, 0, null, subtype: "Warlord"); }
    static CardDef Troop(string id, int attack, int health, int range)
    {
        var c = new CardDef(id, id, "unit", "", "common", "Test", 1, attack, health, range, null, subtype: "Infantry");
        c.AttachKeywordId(5);
        c.AttachCardType(CardDef.CardTypeMinion);
        return c;
    }
    static BattleContext Ctx(int seed)
    {
        var ctx = RuleCore.NewBattle(new List<CardDef> { Hero("B547_HERO0") }, new List<CardDef> { Hero("B547_HERO1") }, seed: seed, shuffle: false, cardPool: _pool);
        RuleCore.PumpActionQueues(ctx);
        for (int p = 0; p < 2; p++) { ctx.Players[p].Hand.Clear(); ctx.Players[p].Deck.Clear(); ctx.Players[p].Discard.Clear(); ctx.Players[p].Energy = 20; ctx.Players[p].MaxEnergy = 20; }
        ctx.Active = 0; ctx.ClearSignals(); return ctx;
    }
    static UnitState Place(BattleContext ctx, int p, int slot, CardDef card)
    {
        if (ctx == null || card == null || !BoardSpec.IsValid(slot) || slot == BoardSpec.WarlordSlot || ctx.Players[p].Board[slot] != null) return null;
        var u = new UnitState(ctx.NewInstance(card), false) { Exhausted = false };
        u.DeployedTurn = ctx.Turn; u.PlayOrder = ctx.TakePlayOrder(); u.SetOwnerSeat(p); ctx.Players[p].Board[slot] = u; return u;
    }
    static int FillBoard(BattleContext ctx, int p)
    {
        int n = 0; var ps = ctx.Players[p];
        for (int slot = 0; slot < ps.Board.Length; slot++)
        {
            if (!BoardSpec.IsValid(slot) || slot == BoardSpec.WarlordSlot || ps.Board[slot] != null) continue;
            if (Place(ctx, p, slot, Pad(p, slot)) != null) n++;
        }
        return n;
    }
    static int ExpectedSlot(BattleContext ctx, int side) { int blocked; return BoardSlots.NextFreeWithoutDisplacing(ctx.Players[side], out blocked); }
    static string Names(List<CardInstance> zone) { var l = new List<string>(); if (zone != null) foreach (var m in zone) if (m != null && m.Card != null) l.Add(m.Card.Id + "#" + m.Id); return string.Join(",", l.ToArray()); }
    static int LogCount(BattleContext ctx, string needle) { int n = 0; for (int i = 0; i < ctx.Events.Count; i++) { string s = ctx.Events[i]; if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) n++; } return n; }
    static int SigCount(BattleContext ctx, EvtKind kind) { int n = 0; for (int i = 0; i < ctx.Signals.Count; i++) { var e = ctx.Signals[i]; if (e != null && e.Kind == kind) n++; } return n; }
    static BattleEvent FirstDeploy(BattleContext ctx) { for (int i = 0; i < ctx.Signals.Count; i++) { var e = ctx.Signals[i]; if (e != null && e.Kind == EvtKind.Deploy) return e; } return null; }
    static int CountDeployOf(BattleContext ctx, int instanceId) { int n = 0; for (int i = 0; i < ctx.Signals.Count; i++) { var e = ctx.Signals[i]; if (e != null && e.Kind == EvtKind.Deploy && e.InstanceId == instanceId) n++; } return n; }
    static BattleEvent NthDeploy(BattleContext ctx, int nth) { int k = 0; for (int i = 0; i < ctx.Signals.Count; i++) { var e = ctx.Signals[i]; if (e != null && e.Kind == EvtKind.Deploy) { if (k == nth) return e; k++; } } return null; }

    // ── 合成 truth DTO（不写 truth 文件）────────────────────────────────────────────────────────────────
    static CardAbilitiesTruth.CriteriaDto Crit()
    {
        return new CardAbilitiesTruth.CriteriaDto { targetsAffected = 140, friendlyUnits = 1, includeMinions = 1, maxTargets = 1 };
    }
    static CardAbilitiesTruth.LogicDto Synth()
    {
        return new CardAbilitiesTruth.LogicDto { chosenAbility = 250, playersAffected = 10, targetCriteria = Crit() };
    }
    static string Dec(CardAbilitiesTruth.LogicDto lg, out string why) { return RuleCore.StructuredAtomRowComposerAutoPlayDecodeForTest(lg, out why); }
    static bool Acc(string dec, string why, params string[] needles)
    {
        if (dec == null || !dec.StartsWith("Accepted|", StringComparison.Ordinal)) return false;
        for (int i = 0; i < needles.Length; i++) if (dec.IndexOf(needles[i], StringComparison.Ordinal) < 0) return false;
        return true;
    }
    static bool Rej(string dec, string why, string needle) { return dec == "Rejected" && why != null && (needle == null || why.IndexOf(needle, StringComparison.Ordinal) >= 0); }
    static bool NotMine(string dec, string why, string needle) { return dec == "NotMine" && (needle == null || (why != null && why.IndexOf(needle, StringComparison.Ordinal) >= 0)); }
    static CardAbilitiesTruth.LogicDto TruthLg(string id, int ab, int lg)
    {
        var tc = CardAbilitiesTruth.Find(id);
        return tc != null && tc.abilities != null && ab >= 0 && ab < tc.abilities.Length && tc.abilities[ab] != null && tc.abilities[ab].logic != null && lg >= 0 && lg < tc.abilities[ab].logic.Length ? tc.abilities[ab].logic[lg] : null;
    }
    static string TruthDec(string id, int ab, int lg, out string why)
    {
        why = null; var d = TruthLg(id, ab, lg); if (d == null) { why = "truth row missing " + id + "(" + ab + "," + lg + ")"; return "Missing"; }
        return Dec(d, out why);
    }
    static int ExecTruth(BattleContext ctx, int owner, CardDef card, int ab, int lg, out string why) { return RuleCore.StructuredAtomRowComposerAutoPlayExecuteTruthRowForTest(ctx, owner, card, ab, lg, out why); }
    static int ExecSynth(BattleContext ctx, int owner, CardAbilitiesTruth.LogicDto lg, out string why) { return RuleCore.StructuredAtomRowComposerAutoPlayExecuteSyntheticForTest(ctx, owner, _casterTactic, lg, out why); }
    static string Pre(BattleContext ctx, int owner, CardDef card, int ab, int lg, out string why) { return RuleCore.StructuredAtomRowComposerAutoPlayPreResolveForTest(ctx, owner, card, ab, lg, out why); }
    static CardInstance InHand(BattleContext ctx, int side, CardDef card) { var inst = ctx.NewInstance(card); ctx.Players[side].Hand.Add(inst); return inst; }

    // ==================================================================================================
    //  A. DATA：live truth 全量普查 + 自然认领 Δ0 + 旧 owner 边界
    // ==================================================================================================
    static void SectionData(OwnerAssertReporter R)
    {
        ResetAll();
        R.Ok(_pool != null && _pool.Count >= 1142, "data.pool.loaded", "pool=" + (_pool == null ? -1 : _pool.Count));
        R.Ok(CardAbilitiesTruth.IsLoaded && CardAbilitiesTruth.Count >= 1351, "data.truth.loaded", "count=" + CardAbilitiesTruth.Count);

        int ca250Rows = 0, accepted = 0, rejected = 0, notMine = 0, otherRows = 0, otherNotMine = 0, wrongAcc = 0;
        int activeAltCa250 = 0; bool bl55ShapeOk = true; var accKeys = new List<string>(); var nmWhy = new StringBuilder();
        var seenIds = new HashSet<string>(StringComparer.Ordinal);
        for (int ci = 0; ci < _pool.Count; ci++)
        {
            var rc = _pool[ci]; if (rc == null || string.IsNullOrEmpty(rc.Id) || !seenIds.Add(rc.Id)) continue;
            var tc = CardAbilitiesTruth.Find(rc.Id);
            if (tc == null || tc.abilities == null) continue;
            for (int ai = 0; ai < tc.abilities.Length; ai++)
            {
                var ab = tc.abilities[ai]; if (ab == null || ab.logic == null) continue;
                for (int li = 0; li < ab.logic.Length; li++)
                {
                    var lg = ab.logic[li]; if (lg == null) continue;
                    if (lg.chosenAbility != 250) { otherRows++; string ow; string od = Dec(lg, out ow); if (od == "NotMine") otherNotMine++; else wrongAcc++; continue; }
                    ca250Rows++;
                    string w; string d = Dec(lg, out w);
                    if (d.StartsWith("Accepted|", StringComparison.Ordinal))
                    {
                        accepted++; accKeys.Add(tc.id + "(" + ai + "," + li + ")");
                        if (tc.id != "BL55" || li != 1) bl55ShapeOk = false;
                        if (!(d.IndexOf("max=1;friendly=1;minions=1;pa=10;fm=0;chance=0", StringComparison.Ordinal) >= 0)) bl55ShapeOk = false;
                    }
                    else if (d == "NotMine") { notMine++; nmWhy.Append(tc.id + "(" + ai + "," + li + "):" + (w ?? "") + " ; "); }
                    else rejected++;
                }
            }
        }
        // 目标卡任一缺失则普查分母不成立（四张 ca250 卡都在官方运行期池）。
        int autoTruthRows = seenIds.Count;
        R.Ok(ca250Rows == 13 && accepted + notMine + rejected == 13 && otherRows > 1000, "census.ca250.rows13", "rows=" + ca250Rows + " scannedCards=" + autoTruthRows);
        R.Ok(accepted == 4 && rejected == 0 && notMine == 9, "census.ca250.accepted4_notMine9_rejected0", "accepted=" + accepted + " notMine=" + notMine + " rejected=" + rejected);
        R.Ok(bl55ShapeOk && accKeys.Count == 4, "census.ca250.acceptedAreBl55_ab0to3_lg1", string.Join(",", accKeys.ToArray()));
        R.Ok(otherRows > 1000 && otherNotMine == otherRows && wrongAcc == 0, "census.nonCa250.allNotMine", "otherRows=" + otherRows + " notMine=" + otherNotMine + " wrongAcc=" + wrongAcc);
        nmWhy.Length = 0;
        // 逐卡点名 NotMine 根因
        string w1; string d1 = TruthDec("AM58", 0, 1, out w1); R.Ok(NotMine(d1, w1, "150"), "census.AM58.ab0lg1.ta150.NotMine", d1 + "|" + w1);
        string w2; string d2 = TruthDec("AM58", 1, 1, out w2); R.Ok(NotMine(d2, w2, "150") && TruthLg("AM58", 1, 1).targetCriteria.targetsAffected == 150, "census.AM58.ab1lg1.ta150.NotMine", d2 + "|" + w2);
        bool swAllNm = true; string swDetail = "";
        for (int ai = 0; ai < 6; ai++) { string w; string d = TruthDec("SW57", ai, 1, out w); if (!NotMine(d, w, "150")) { swAllNm = false; swDetail += "ab" + ai + "=" + d + ";"; } }
        R.Ok(swAllNm && TruthLg("SW57", 0, 1).furtherMultiplier == 3, "census.SW57.ab0to5lg1.ta150_fm3.NotMine", swDetail == "" ? "6/6 NotMine" : swDetail);
        string w3; string d3 = TruthDec("GOF93", 0, 0, out w3);
        R.Ok(NotMine(d3, w3, "50") || NotMine(d3, w3, "selectFromChooseResolution"), "census.GOF93.ab0lg0.ta50_choice.NotMine", d3 + "|" + w3);
        string w4; string d4 = TruthDec("BL55", 0, 0, out w4); R.Ok(NotMine(d4, w4, "250") && TruthLg("BL55", 0, 0).chosenAbility == 0, "census.BL55.ab0lg0.ca0.NotMine", d4 + "|" + w4);

        // 自然认领：四张 ca250 卡无一进 v23 composer；旧 owner 快照里无本 Kind；自然尝试零计数零 Drift。
        var autoCards = new[] { "BL55", "AM58", "SW57", "GOF93" };
        int autoOwned = 0, kindHits = 0, kindHitsAll = 0; string ownedList = "";
        for (int i = 0; i < _pool.Count; i++)
        {
            var c = _pool[i]; if (c == null || string.IsNullOrEmpty(c.Id)) continue;
            bool owns = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(c);
            var sn = RuleCore.StructuredAtomRowComposerSnapshotForTest(c);
            if (sn != null && sn.Length > 0 && sn[0].StepKinds != null) for (int k = 0; k < sn[0].StepKinds.Length; k++) if (string.Equals(sn[0].StepKinds[k], Kind, StringComparison.Ordinal)) kindHitsAll++;
            for (int a = 0; a < autoCards.Length; a++) if (autoCards[a] == c.Id && owns) autoOwned++;
            if (owns) { ownedList += c.Id + ","; if (sn != null && sn.Length > 0 && sn[0].StepKinds != null) for (int k = 0; k < sn[0].StepKinds.Length; k++) if (string.Equals(sn[0].StepKinds[k], Kind, StringComparison.Ordinal)) kindHits++; }
        }
        R.Ok(autoOwned == 0 && kindHits == 0 && kindHitsAll == 0, "natural.delta0.noCa250CardOwnedByComposer", "autoCardsOwned=" + autoOwned + " kindInOwnedSnapshots=" + kindHits + " kindAnySnapshot=" + kindHitsAll);
        ResetAll(); var k0 = Now();
        for (int a = 0; a < autoCards.Length; a++) { var c = Get(autoCards[a]); R.Ok(c != null && !RuleCore.StructuredAtomOwnsRowComposerTacticForTest(c), "natural.notOwned." + autoCards[a], c == null ? "runtime missing" : "atoms=" + RuleCore.StructuredAtomRowComposerAutoPlayFrameDiagForTest(c)); }
        R.Ok(NothingMoved(Now()) && OthersZero(Now()), "natural.before.countersZero", KD(Now()));

        foreach (var id in autoCards)
        {
            var c = Get(id); if (c == null) continue;
            var ctx = Ctx(SeedBase + id.GetHashCode());
            int fired; bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, c, null, out fired); var k = Now();
            R.Ok(!claimed && fired == 0 && NothingMoved(k) && OthersZero(k), "natural.tryExecute." + id + ".notClaimed_zeroCounters", "claimed=" + claimed + " fired=" + fired + " " + KD(k));
        }
        ResetAll();
        R.Ok(NothingMoved(Now()), "natural.afterReset.allZero", KD(Now()));
    }

    // ==================================================================================================
    //  B. DECODE_SYNTH：封闭形正/负/边界
    // ==================================================================================================
    static void RejCase(OwnerAssertReporter R, string name, Action<CardAbilitiesTruth.LogicDto> mutate, string needle)
    {
        var lg = Synth(); mutate(lg); string why; string d = Dec(lg, out why);
        R.Ok(Rej(d, why, needle), "dec.reject." + name, d + "|" + why);
    }
    static void AccCase(OwnerAssertReporter R, string name, Action<CardAbilitiesTruth.LogicDto> mutate, params string[] needles)
    {
        var lg = Synth(); mutate(lg); string why; string d = Dec(lg, out why);
        R.Ok(Acc(d, why, needles), "dec.accept." + name, d + "|" + why);
    }
    static void NmCase(OwnerAssertReporter R, string name, Action<CardAbilitiesTruth.LogicDto> mutate, string needle)
    {
        var lg = Synth(); mutate(lg); string why; string d = Dec(lg, out why);
        R.Ok(NotMine(d, why, needle), "dec.notmine." + name, d + "|" + why);
    }
    static void SectionDecodeSynth(OwnerAssertReporter R)
    {
        ResetAll(); var k0 = Now();
        string why0; string d0 = Dec(Synth(), out why0);
        R.Ok(Acc(d0, why0, "max=1", "friendly=1", "minions=1", "pa=10", "fm=0", "chance=0", "dormantDamage=0", "dormantHeal=0", "dormantHandBuff=0", "dormantManaBuff=0", "dormantBuffType=0"), "dec.accept.baselineSynth", d0);
        R.Ok(NothingMoved(Now()), "dec.zeroCountersSideEffects", KD(Now()));

        // 接受边界
        AccCase(R, "friendly0_minions0_max0", delegate (CardAbilitiesTruth.LogicDto l) { l.targetCriteria.friendlyUnits = 0; l.targetCriteria.includeMinions = 0; l.targetCriteria.maxTargets = 0; }, "max=0;friendly=0;minions=0");
        AccCase(R, "pa0", delegate (CardAbilitiesTruth.LogicDto l) { l.playersAffected = 0; }, ";pa=0;");
        AccCase(R, "pa20", delegate (CardAbilitiesTruth.LogicDto l) { l.playersAffected = 20; }, ";pa=20;");
        AccCase(R, "fm1_singleRound", delegate (CardAbilitiesTruth.LogicDto l) { l.furtherMultiplier = 1; }, ";fm=1;");
        AccCase(R, "chance100", delegate (CardAbilitiesTruth.LogicDto l) { l.chanceOfHappening = 100; }, ";chance=100;");
        AccCase(R, "multiplier_anyZero", delegate (CardAbilitiesTruth.LogicDto l) { l.multiplier = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 0 }; }, "Accepted|");
        AccCase(R, "maxTargets0_pa20_fm1_chance100", delegate (CardAbilitiesTruth.LogicDto l) { l.targetCriteria.maxTargets = 0; l.playersAffected = 20; l.furtherMultiplier = 1; l.chanceOfHappening = 100; }, "max=0;friendly=1;minions=1;pa=20;fm=1;chance=100");
        AccCase(R, "dormantSummon_allZeroObject", delegate (CardAbilitiesTruth.LogicDto l) { l.summon = new CardAbilitiesTruth.SummonDto { unitsToSummon = new string[0] }; }, "Accepted|");
        AccCase(R, "dormantDamage_allZero", delegate (CardAbilitiesTruth.LogicDto l) { l.damage = new CardAbilitiesTruth.DamageDto(); }, "dormantDamage=0");
        AccCase(R, "dormantDamage_fixedPositiveNormalVo0_closedResidue", delegate (CardAbilitiesTruth.LogicDto l) { l.damage = new CardAbilitiesTruth.DamageDto { minDamage = 3, maxDamage = 3, damageType = 0, valueOptions = 0 }; }, "dormantDamage=3");
        AccCase(R, "dormantHeal_allZero", delegate (CardAbilitiesTruth.LogicDto l) { l.heal = new CardAbilitiesTruth.HealDto(); }, "dormantHeal=0");
        AccCase(R, "dormantHeal_fixedPositiveVo0_closedResidue", delegate (CardAbilitiesTruth.LogicDto l) { l.heal = new CardAbilitiesTruth.HealDto { minValue = 4, maxValue = 4, valueOptions = 0 }; }, "dormantHeal=4");
        AccCase(R, "dormantManaBuff_allZero", delegate (CardAbilitiesTruth.LogicDto l) { l.manaBuff = new CardAbilitiesTruth.ManaBuffDto(); }, "dormantManaBuff=0");
        AccCase(R, "dormantManaBuff_closedResidue_1friendlyRefill", delegate (CardAbilitiesTruth.LogicDto l) { l.manaBuff = new CardAbilitiesTruth.ManaBuffDto { manaAmount = 1, friendlyPlayer = 1, refillMana = 1 }; }, "dormantManaBuff=1");
        AccCase(R, "dormantBuff_allZero", delegate (CardAbilitiesTruth.LogicDto l) { l.buff = new CardAbilitiesTruth.BuffDto(); }, "dormantBuffType=0");
        AccCase(R, "dormantHandBuff_allZero", delegate (CardAbilitiesTruth.LogicDto l) { l.handBuff = new CardAbilitiesTruth.HandBuffDto(); }, "dormantHandBuff=0");

        // NotMine（不归我：交旧路/D1）
        NmCase(R, "ca249", delegate (CardAbilitiesTruth.LogicDto l) { l.chosenAbility = 249; }, "249");
        NmCase(R, "ca0", delegate (CardAbilitiesTruth.LogicDto l) { l.chosenAbility = 0; }, "0");
        NmCase(R, "ca251", delegate (CardAbilitiesTruth.LogicDto l) { l.chosenAbility = 251; }, "251");
        NmCase(R, "ta150_previousAbilityFiltered", delegate (CardAbilitiesTruth.LogicDto l) { l.targetCriteria.targetsAffected = 150; }, "150");
        NmCase(R, "ta50_inHandFiltered", delegate (CardAbilitiesTruth.LogicDto l) { l.targetCriteria.targetsAffected = 50; }, "50");
        NmCase(R, "ta30", delegate (CardAbilitiesTruth.LogicDto l) { l.targetCriteria.targetsAffected = 30; }, "30");
        NmCase(R, "ta0", delegate (CardAbilitiesTruth.LogicDto l) { l.targetCriteria.targetsAffected = 0; }, "0");
        NmCase(R, "ta140_choiceResolutionBranch", delegate (CardAbilitiesTruth.LogicDto l) { l.targetCriteria.selectFromChooseResolution = 1; }, "selectFromChooseResolution");
        NmCase(R, "targetCriteria_null", delegate (CardAbilitiesTruth.LogicDto l) { l.targetCriteria = null; }, "targetCriteria");

        // Rejected：criteria 越形/休眠格非零
        RejCase(R, "enemyUnits1", delegate (CardAbilitiesTruth.LogicDto l) { l.targetCriteria.enemyUnits = 1; }, "enemyUnits");
        RejCase(R, "includeHero1", delegate (CardAbilitiesTruth.LogicDto l) { l.targetCriteria.includeHero = 1; }, "includeHero");
        RejCase(R, "includeSpells1", delegate (CardAbilitiesTruth.LogicDto l) { l.targetCriteria.includeSpells = 1; }, "includeSpells");
        RejCase(R, "includeWhispers1", delegate (CardAbilitiesTruth.LogicDto l) { l.targetCriteria.includeWhispers = 1; }, "includeWhispers");
        RejCase(R, "includeWeapons1", delegate (CardAbilitiesTruth.LogicDto l) { l.targetCriteria.includeWeapons = 1; }, "includeWeapons");
        RejCase(R, "includeRemnants1", delegate (CardAbilitiesTruth.LogicDto l) { l.targetCriteria.includeRemnants = 1; }, "includeRemnants");
        RejCase(R, "includeHeroParts1", delegate (CardAbilitiesTruth.LogicDto l) { l.targetCriteria.includeHeroParts = 1; }, "includeHeroParts");
        RejCase(R, "includeSelf1", delegate (CardAbilitiesTruth.LogicDto l) { l.targetCriteria.includeSelf = 1; }, "includeSelf");
        RejCase(R, "excludeNotSelf1", delegate (CardAbilitiesTruth.LogicDto l) { l.targetCriteria.excludeNotSelf = 1; }, "excludeNotSelf");
        RejCase(R, "excludeSimilarCards1", delegate (CardAbilitiesTruth.LogicDto l) { l.targetCriteria.excludeSimilarCards = 1; }, "excludeSimilarCards");
        RejCase(R, "excludeTargetted1", delegate (CardAbilitiesTruth.LogicDto l) { l.targetCriteria.excludeTargetted = 1; }, "excludeTargetted");
        RejCase(R, "excludeFriendlyHero1", delegate (CardAbilitiesTruth.LogicDto l) { l.targetCriteria.excludeFriendlyHero = 1; }, "excludeFriendlyHero");
        RejCase(R, "excludeEnemyHero1", delegate (CardAbilitiesTruth.LogicDto l) { l.targetCriteria.excludeEnemyHero = 1; }, "excludeEnemyHero");
        RejCase(R, "chosenArmy10", delegate (CardAbilitiesTruth.LogicDto l) { l.targetCriteria.chosenArmy = 10; }, "chosenArmy");
        RejCase(R, "armyFilter1", delegate (CardAbilitiesTruth.LogicDto l) { l.targetCriteria.armyFilter = 1; }, "armyFilter");
        RejCase(R, "keywordFilter10", delegate (CardAbilitiesTruth.LogicDto l) { l.targetCriteria.keywordFilter = 10; }, "keywordFilter");
        RejCase(R, "excludeRace1", delegate (CardAbilitiesTruth.LogicDto l) { l.targetCriteria.excludeRace = 1; }, "excludeRace");
        RejCase(R, "traitsFilter1", delegate (CardAbilitiesTruth.LogicDto l) { l.targetCriteria.traitsFilter = 1; }, "traitsFilter");
        RejCase(R, "conditionsFilter1", delegate (CardAbilitiesTruth.LogicDto l) { l.targetCriteria.conditionsFilter = 1; }, "conditionsFilter");
        RejCase(R, "excludeTrait1", delegate (CardAbilitiesTruth.LogicDto l) { l.targetCriteria.excludeTrait = 1; }, "excludeTrait");
        RejCase(R, "excludeCondition1", delegate (CardAbilitiesTruth.LogicDto l) { l.targetCriteria.excludeCondition = 1; }, "excludeCondition");
        RejCase(R, "attackFilter1", delegate (CardAbilitiesTruth.LogicDto l) { l.targetCriteria.attackFilter = 1; }, "attackFilter");
        RejCase(R, "attackFilterOption1", delegate (CardAbilitiesTruth.LogicDto l) { l.targetCriteria.attackFilterOption = 1; }, "attackFilter");
        RejCase(R, "currentHealthFilter1", delegate (CardAbilitiesTruth.LogicDto l) { l.targetCriteria.currentHealthFilter = 1; }, "currentHealthFilter");
        RejCase(R, "currentHealthFilterOption1", delegate (CardAbilitiesTruth.LogicDto l) { l.targetCriteria.currentHealthFilterOption = 1; }, "currentHealthFilter");
        RejCase(R, "manaCostFilter1", delegate (CardAbilitiesTruth.LogicDto l) { l.targetCriteria.manaCostFilter = 1; }, "manaCostFilter");
        RejCase(R, "manaCostFilterOption1", delegate (CardAbilitiesTruth.LogicDto l) { l.targetCriteria.manaCostFilterOption = 1; }, "manaCostFilter");
        RejCase(R, "rarityFilter1", delegate (CardAbilitiesTruth.LogicDto l) { l.targetCriteria.rarityFilter = 1; }, "rarityFilter");
        RejCase(R, "rarityFilterOption1", delegate (CardAbilitiesTruth.LogicDto l) { l.targetCriteria.rarityFilterOption = 1; }, "rarityFilter");
        RejCase(R, "spellType10", delegate (CardAbilitiesTruth.LogicDto l) { l.targetCriteria.spellType = 10; }, "spellType");
        RejCase(R, "filterSpecificCards", delegate (CardAbilitiesTruth.LogicDto l) { l.targetCriteria.filterSpecificCards = new[] { "X" }; }, "filterSpecificCards");
        RejCase(R, "excludeEnchantments", delegate (CardAbilitiesTruth.LogicDto l) { l.targetCriteria.excludeEnchantments = new[] { 1 }; }, "excludeEnchantments");
        RejCase(R, "board_perTurn", delegate (CardAbilitiesTruth.LogicDto l) { l.targetCriteria.playerTurn = 1; }, "BoardCriteria");
        RejCase(R, "board_countOptions", delegate (CardAbilitiesTruth.LogicDto l) { l.targetCriteria.countOptions = 1; }, "BoardCriteria");
        RejCase(R, "board_triggerIf", delegate (CardAbilitiesTruth.LogicDto l) { l.targetCriteria.triggerIf = 1; }, "BoardCriteria");
        RejCase(R, "board_referenceValue", delegate (CardAbilitiesTruth.LogicDto l) { l.targetCriteria.referenceValue = 1; }, "BoardCriteria");
        RejCase(R, "board_countCriteria", delegate (CardAbilitiesTruth.LogicDto l) { l.targetCriteria.countCriteria = new CardAbilitiesTruth.CountCriteriaDto { targetsAffected = 10 }; }, "BoardCriteria");
        RejCase(R, "targetSelectMethod1", delegate (CardAbilitiesTruth.LogicDto l) { l.targetCriteria.targetSelectMethod = 1; }, "targetSelectMethod");
        RejCase(R, "maxTargets2", delegate (CardAbilitiesTruth.LogicDto l) { l.targetCriteria.maxTargets = 2; }, "maxTargets");
        RejCase(R, "maxTargets3", delegate (CardAbilitiesTruth.LogicDto l) { l.targetCriteria.maxTargets = 3; }, "maxTargets");
        RejCase(R, "maxTargets_neg1", delegate (CardAbilitiesTruth.LogicDto l) { l.targetCriteria.maxTargets = -1; }, "maxTargets");
        RejCase(R, "friendlyUnits2", delegate (CardAbilitiesTruth.LogicDto l) { l.targetCriteria.friendlyUnits = 2; }, "friendlyUnits");
        RejCase(R, "includeMinions_neg1", delegate (CardAbilitiesTruth.LogicDto l) { l.targetCriteria.includeMinions = -1; }, "includeMinions");

        // Rejected：logic 修饰越形
        RejCase(R, "pa30", delegate (CardAbilitiesTruth.LogicDto l) { l.playersAffected = 30; }, "playersAffected");
        RejCase(R, "pa_neg1", delegate (CardAbilitiesTruth.LogicDto l) { l.playersAffected = -1; }, "playersAffected");
        RejCase(R, "pa1", delegate (CardAbilitiesTruth.LogicDto l) { l.playersAffected = 1; }, "playersAffected");
        RejCase(R, "fm2_multiRound", delegate (CardAbilitiesTruth.LogicDto l) { l.furtherMultiplier = 2; }, "furtherMultiplier");
        RejCase(R, "fm3_SW57like", delegate (CardAbilitiesTruth.LogicDto l) { l.furtherMultiplier = 3; }, "furtherMultiplier");
        RejCase(R, "fm_neg1", delegate (CardAbilitiesTruth.LogicDto l) { l.furtherMultiplier = -1; }, "furtherMultiplier");
        RejCase(R, "chance1", delegate (CardAbilitiesTruth.LogicDto l) { l.chanceOfHappening = 1; }, "chanceOfHappening");
        RejCase(R, "chance50", delegate (CardAbilitiesTruth.LogicDto l) { l.chanceOfHappening = 50; }, "chanceOfHappening");
        RejCase(R, "chance99", delegate (CardAbilitiesTruth.LogicDto l) { l.chanceOfHappening = 99; }, "chanceOfHappening");
        RejCase(R, "chance_neg1", delegate (CardAbilitiesTruth.LogicDto l) { l.chanceOfHappening = -1; }, "chanceOfHappening");
        RejCase(R, "chance101", delegate (CardAbilitiesTruth.LogicDto l) { l.chanceOfHappening = 101; }, "chanceOfHappening");
        RejCase(R, "checkIfCasterInPlay1", delegate (CardAbilitiesTruth.LogicDto l) { l.checkIfCasterInPlay = 1; }, "checkIfCasterInPlay");
        RejCase(R, "multiplier_ta30", delegate (CardAbilitiesTruth.LogicDto l) { l.multiplier = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 30 }; }, "multiplier");
        RejCase(R, "multiplier_allFiltered", delegate (CardAbilitiesTruth.LogicDto l) { l.multiplier = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1 }; }, "multiplier");

        // Rejected：summon 残块非中性（ca250 不读 summonCriteria）
        RejCase(R, "summon_isForEnemy1", delegate (CardAbilitiesTruth.LogicDto l) { l.summon = new CardAbilitiesTruth.SummonDto { isForEnemy = 1 }; }, "summon.isForEnemy");
        RejCase(R, "summon_createAtPos14_AM58like", delegate (CardAbilitiesTruth.LogicDto l) { l.summon = new CardAbilitiesTruth.SummonDto { createAtPos = 14, moveToPos = 14 }; }, "summon.createAtPos");
        RejCase(R, "summon_createAtPos1", delegate (CardAbilitiesTruth.LogicDto l) { l.summon = new CardAbilitiesTruth.SummonDto { createAtPos = 1 }; }, "summon.createAtPos");
        RejCase(R, "summon_moveToPos3", delegate (CardAbilitiesTruth.LogicDto l) { l.summon = new CardAbilitiesTruth.SummonDto { moveToPos = 3 }; }, "summon.moveToPos");
        RejCase(R, "summon_all1", delegate (CardAbilitiesTruth.LogicDto l) { l.summon = new CardAbilitiesTruth.SummonDto { summonAllTargets = 1 }; }, "summon.summonAllTargets");
        RejCase(R, "summon_chooseCardInPlay1", delegate (CardAbilitiesTruth.LogicDto l) { l.summon = new CardAbilitiesTruth.SummonDto { chooseCardInPlay = 1 }; }, "summon.chooseCardInPlay");
        RejCase(R, "summon_keepEffects1", delegate (CardAbilitiesTruth.LogicDto l) { l.summon = new CardAbilitiesTruth.SummonDto { keepEffects = 1 }; }, "summon.keepEffects");
        RejCase(R, "summon_removeFromCemetery1", delegate (CardAbilitiesTruth.LogicDto l) { l.summon = new CardAbilitiesTruth.SummonDto { shouldRemoveFromCemetery = 1 }; }, "summon.shouldRemoveFromCemetery");
        RejCase(R, "summon_unitsToSummon1", delegate (CardAbilitiesTruth.LogicDto l) { l.summon = new CardAbilitiesTruth.SummonDto { unitsToSummon = new[] { "x" } }; }, "summon.unitsToSummon");

        // Rejected：同行休眠残块越出既有封闭残形
        RejCase(R, "dormantDamage_random_vo90_type5", delegate (CardAbilitiesTruth.LogicDto l) { l.damage = new CardAbilitiesTruth.DamageDto { minDamage = 2, maxDamage = 4, damageType = 5, valueOptions = 90 }; }, "休眠 damage");
        RejCase(R, "dormantDamage_range", delegate (CardAbilitiesTruth.LogicDto l) { l.damage = new CardAbilitiesTruth.DamageDto { minDamage = 2, maxDamage = 3, damageType = 0, valueOptions = 0 }; }, "休眠 damage");
        RejCase(R, "dormantDamage_typeAbility", delegate (CardAbilitiesTruth.LogicDto l) { l.damage = new CardAbilitiesTruth.DamageDto { minDamage = 3, maxDamage = 3, damageType = 3, valueOptions = 0 }; }, "休眠 damage");
        RejCase(R, "dormantHeal_vo90", delegate (CardAbilitiesTruth.LogicDto l) { l.heal = new CardAbilitiesTruth.HealDto { minValue = 2, maxValue = 2, valueOptions = 90 }; }, "休眠 heal");
        RejCase(R, "dormantHeal_range", delegate (CardAbilitiesTruth.LogicDto l) { l.heal = new CardAbilitiesTruth.HealDto { minValue = 1, maxValue = 3, valueOptions = 0 }; }, "休眠 heal");
        RejCase(R, "dormantBuff_type8_markOfChaos", delegate (CardAbilitiesTruth.LogicDto l) { l.buff = new CardAbilitiesTruth.BuffDto { buffType = 8 }; }, "休眠 buff");
        RejCase(R, "dormantBuff_type4_removeTrait", delegate (CardAbilitiesTruth.LogicDto l) { l.buff = new CardAbilitiesTruth.BuffDto { buffType = 4 }; }, "休眠 buff");
        RejCase(R, "dormantHandBuff_playersAffected10", delegate (CardAbilitiesTruth.LogicDto l) { l.handBuff = new CardAbilitiesTruth.HandBuffDto { playersAffected = 10 }; }, "休眠 handBuff");
        RejCase(R, "dormantManaBuff_amount2", delegate (CardAbilitiesTruth.LogicDto l) { l.manaBuff = new CardAbilitiesTruth.ManaBuffDto { manaAmount = 2 }; }, "休眠 manaBuff");
        RejCase(R, "dormantManaBuff_allPositiveNotClosed", delegate (CardAbilitiesTruth.LogicDto l) { l.manaBuff = new CardAbilitiesTruth.ManaBuffDto { manaAmount = 1, friendlyPlayer = 1 }; }, "休眠 manaBuff");

        // 无目标/空 DTO 的只读入口
        string wn; string dn = RuleCore.StructuredAtomRowComposerAutoPlayDecodeForTest(null, out wn);
        R.Ok(NotMine(dn, wn, "logic=null"), "dec.notmine.logicNull", dn + "|" + wn);
        // 非 ca250 ta140（如别的 ca 也用 ta140）不得被本原子认领
        var other = Synth(); other.chosenAbility = 30; string wo; string doo = Dec(other, out wo);
        R.Ok(NotMine(doo, wo, "30"), "dec.notmine.ca30_ta140_notStolen", doo + "|" + wo);
        // 真 live 行通过同一 Dec
        string wt; string dt = TruthDec("BL55", 2, 1, out wt);
        R.Ok(Acc(dt, wt, "max=1;friendly=1;minions=1;pa=10;fm=0;chance=0"), "dec.truth.BL55.ab2lg1", dt);
        R.Ok(NothingMoved(Now()), "dec.allRejects_zeroCountersZeroState", KD(Now()));
    }

    // ==================================================================================================
    //  C. EXEC_TRUTH：真实 BL55 运行时卡 + 真手牌/棋盘/信号 → 唯一原语 DeployFree(fromHand:true)
    // ==================================================================================================
    static void SectionExecTruth(OwnerAssertReporter R)
    {
        // ① 正例：敌手牌目标（牌主=座位1）由施放方座位0 的 ca250 行自动上场：落牌主棋盘、免费、AutoPlayFromHand 来源、TroopsPlayed++、非 Play。
        ResetAll(); var k0 = Now();
        var ctx = Ctx(SeedBase + 1); var bl55 = Get("BL55");
        var instA = InHand(ctx, 1, _troopA); ctx.PreviousAbilityTargets.Clear(); ctx.PreviousAbilityTargets.Add(instA);
        ctx.ClearSignals(); int expSlot = ExpectedSlot(ctx, 1);
        int e0 = ctx.Players[0].Energy, e1 = ctx.Players[1].Energy, me0 = ctx.Players[0].MaxEnergy, me1 = ctx.Players[1].MaxEnergy;
        string why; int fired = ExecTruth(ctx, 0, bl55, 0, 1, out why); var k1 = Now();
        var dep = FirstDeploy(ctx);
        R.Ok(fired == 1 && why == null, "truth.pos.fired1", "fired=" + fired + " why=" + why);
        R.Ok(ctx.Players[1].Board[expSlot] != null && ReferenceEquals(ctx.Players[1].Board[expSlot].Instance, instA) && expSlot >= 0, "truth.pos.deployedToCardOwnerBoard_atNextFreeSlot", "slot=" + expSlot + " expected=" + expSlot);
        R.Ok(ctx.Players[0].Board[expSlot] == null, "truth.pos.casterBoardUntouched", "owner0 slot" + expSlot + "=" + (ctx.Players[0].Board[expSlot] == null ? "null" : ctx.Players[0].Board[expSlot].Name));
        R.Ok(ctx.Players[1].Hand.Count == 0, "truth.pos.removedFromHand", Names(ctx.Players[1].Hand));
        R.Ok(dep != null && dep.Player == 1 && dep.Slot == expSlot && dep.DeployFrom == DeploySource.AutoPlayFromHand && dep.InstanceId == instA.Id, "truth.pos.signalDeploy_AutoPlayFromHand_atOwner", dep == null ? "noDeploy" : ("player=" + dep.Player + " slot=" + dep.Slot + " from=" + dep.DeployFrom + " inst=" + dep.InstanceId + "/" + instA.Id));
        R.Ok(SigCount(ctx, EvtKind.Deploy) == 1 && SigCount(ctx, EvtKind.Play) == 0, "truth.pos.oneDeploy_zeroPlaySignal_notNormalPlay", "deploy=" + SigCount(ctx, EvtKind.Deploy) + " play=" + SigCount(ctx, EvtKind.Play));
        R.Ok(ctx.Players[0].Energy == e0 && ctx.Players[1].Energy == e1 && ctx.Players[0].MaxEnergy == me0 && ctx.Players[1].MaxEnergy == me1, "truth.pos.free_noManaTouched", "energy " + e0 + "/" + e1 + " max " + me0 + "/" + me1);
        R.Ok(ctx.TroopsPlayed[1] == 1 && ctx.TroopsPlayed[0] == 0, "truth.pos.troopsPlayed_ownerSideOnly", "tp=" + ctx.TroopsPlayed[0] + "/" + ctx.TroopsPlayed[1]);
        R.Ok(AutoDelta(k0, k1, 1, 1, 1, 0, 0, 0), "truth.pos.autoCounters", AD(k1));
        R.Ok(KernelZero(k1) && OthersZero(k1), "truth.pos.directCall_kernelAndOtherLanesZero", KD(k1));
        R.Ok(LogCount(ctx, "ca250 autoPlayFromHand") >= 2 && LogCount(ctx, "DeploySource=AutoPlayFromHand") >= 1, "truth.pos.logs", "lines=" + LogCount(ctx, "ca250 autoPlayFromHand"));

        // ② 四行 live truth（BL55 ab0..3 lg1）逐行同上可执行
        for (int ab = 0; ab < 4; ab++)
        {
            ResetAll(); var c2 = Ctx(SeedBase + 20 + ab); var t2 = InHand(c2, 1, _troopA); c2.PreviousAbilityTargets.Clear(); c2.PreviousAbilityTargets.Add(t2); c2.ClearSignals(); int es = ExpectedSlot(c2, 1);
            string w2; int f2 = ExecTruth(c2, 0, bl55, ab, 1, out w2); var d2 = FirstDeploy(c2);
            R.Ok(f2 == 1 && c2.Players[1].Board[es] != null && ReferenceEquals(c2.Players[1].Board[es].Instance, t2) && d2 != null && d2.DeployFrom == DeploySource.AutoPlayFromHand && c2.TroopsPlayed[1] == 1 && c2.Players[1].Hand.Count == 0, "truth.liveRow.BL55.ab" + ab + ".lg1.deploys", "fired=" + f2 + " slot=" + es + " why=" + w2);
        }

        // ③ 牌主=施放方（同侧）与反向
        ResetAll(); var c3 = Ctx(SeedBase + 31); var i3 = InHand(c3, 1, _troopA); c3.PreviousAbilityTargets.Clear(); c3.PreviousAbilityTargets.Add(i3); c3.ClearSignals();
        string w3; int f3 = ExecTruth(c3, 1, bl55, 0, 1, out w3); var d3 = FirstDeploy(c3);
        R.Ok(f3 == 1 && d3 != null && d3.Player == 1 && c3.Players[1].Hand.Count == 0 && c3.TroopsPlayed[1] == 1 && c3.TroopsPlayed[0] == 0 && c3.Players[1].Energy == 20, "truth.pos.casterEqualsOwner1_deploysToOwnBoard_free", "fired=" + f3 + " player=" + (d3 == null ? -9 : d3.Player));
        ResetAll(); var c3b = Ctx(SeedBase + 32); var i3b = InHand(c3b, 0, _troopA); c3b.PreviousAbilityTargets.Clear(); c3b.PreviousAbilityTargets.Add(i3b); c3b.ClearSignals(); int es3 = ExpectedSlot(c3b, 0);
        string w3b; int f3b = ExecTruth(c3b, 1, bl55, 0, 1, out w3b); var d3b = FirstDeploy(c3b);
        R.Ok(f3b == 1 && d3b != null && d3b.Player == 0 && d3b.Slot == es3 && c3b.Players[0].Board[es3] != null && ReferenceEquals(c3b.Players[0].Board[es3].Instance, i3b) && c3b.TroopsPlayed[0] == 1 && c3b.Players[0].Energy == 20, "truth.pos.owner1Caster_cardInSide0Hand_deploysToSide0(cardOwner)", "fired=" + f3b + " player=" + (d3b == null ? -9 : d3b.Player) + " slot=" + (d3b == null ? -9 : d3b.Slot) + "/" + es3);

        // ④ 目标不在手牌：牌库 / 弃牌堆 / 已在场单位 / 仅模板 / 空表 ⇒ 零动作零状态
        ResetAll(); var c4 = Ctx(SeedBase + 41); var deckInst = c4.NewInstance(_troopA); c4.Players[1].Deck.Add(deckInst); c4.PreviousAbilityTargets.Clear(); c4.PreviousAbilityTargets.Add(deckInst); c4.ClearSignals(); string dkBefore = Names(c4.Players[1].Deck);
        var k4a = Now(); string w4; int f4 = ExecTruth(c4, 0, bl55, 0, 1, out w4); var k4b = Now();
        R.Ok(f4 == 0 && c4.Players[1].Deck.Count == 1 && Names(c4.Players[1].Deck) == dkBefore && c4.Players[1].Hand.Count == 0 && c4.Players[0].Board[ExpectedSlot(c4, 0)] == null && SigCount(c4, EvtKind.Deploy) == 0 && c4.TroopsPlayed[1] == 0 && c4.Players[1].Energy == 20, "truth.neg.targetInDeck_notInHand_skippedZeroState", "fired=" + f4 + " deck=" + Names(c4.Players[1].Deck));
        R.Ok(AutoDelta(k4a, k4b, 1, 1, 0, 0, 1, 0), "truth.neg.targetInDeck.counters_rows1_targets1_notInHand1", AD(k4b));
        R.Ok(LogCount(c4, "不在任何一方手牌") >= 1, "truth.neg.targetInDeck.warnLogged", "n=" + LogCount(c4, "不在任何一方手牌"));

        ResetAll(); var c4b = Ctx(SeedBase + 42); var discInst = c4b.NewInstance(_troopA); c4b.Players[0].Discard.Add(discInst); c4b.PreviousAbilityTargets.Clear(); c4b.PreviousAbilityTargets.Add(discInst); c4b.ClearSignals(); var k4c = Now();
        string w4b; int f4b = ExecTruth(c4b, 1, bl55, 0, 1, out w4b); var k4d = Now();
        R.Ok(f4b == 0 && c4b.Players[0].Discard.Count == 1 && c4b.Players[0].Hand.Count == 0 && SigCount(c4b, EvtKind.Deploy) == 0 && c4b.TroopsPlayed[0] == 0, "truth.neg.targetInDiscard_skippedZeroState", "fired=" + f4b);
        R.Ok(AutoDelta(k4c, k4d, 1, 1, 0, 0, 1, 0), "truth.neg.targetInDiscard.counters", AD(k4d));

        ResetAll(); var c4c = Ctx(SeedBase + 43); var onBoard = Place(c4c, 1, ExpectedSlot(c4c, 1), Pad(1, 99));
        int padSlot = -1; for (int s = 0; s < c4c.Players[1].Board.Length; s++) if (ReferenceEquals(c4c.Players[1].Board[s], onBoard)) padSlot = s;
        c4c.PreviousAbilityTargets.Clear(); c4c.PreviousAbilityTargets.Add(onBoard); c4c.ClearSignals(); var k4e = Now();
        string w4c; int f4c = ExecTruth(c4c, 0, bl55, 0, 1, out w4c); var k4f = Now();
        R.Ok(f4c == 0 && ReferenceEquals(c4c.Players[1].Board[padSlot], onBoard) && c4c.Players[1].Hand.Count == 0 && SigCount(c4c, EvtKind.Deploy) == 0 && c4c.TroopsPlayed[1] == 0, "truth.neg.previousTargetAlreadyOnBoard_skippedZeroState", "fired=" + f4c + " padSlot=" + padSlot);
        R.Ok(AutoDelta(k4e, k4f, 1, 1, 0, 0, 1, 0), "truth.neg.onBoard.counters", AD(k4f));

        ResetAll(); var c4d = Ctx(SeedBase + 44); c4d.PreviousAbilityTargets.Clear(); c4d.PreviousAbilityTargets.Add(CardRef.Of(_troopA)); c4d.ClearSignals(); var k4g = Now();
        string w4d; int f4d = ExecTruth(c4d, 0, bl55, 0, 1, out w4d); var k4h = Now();
        R.Ok(f4d == 0 && c4d.Players[0].Board[ExpectedSlot(c4d, 0)] == null && c4d.Players[1].Board[ExpectedSlot(c4d, 1)] == null && SigCount(c4d, EvtKind.Deploy) == 0, "truth.neg.templateOnlyRef_noInstance_skipped", "fired=" + f4d);
        R.Ok(AutoDelta(k4g, k4h, 1, 1, 0, 0, 1, 0), "truth.neg.templateOnlyRef.counters", AD(k4h));

        ResetAll(); var c4e = Ctx(SeedBase + 45); c4e.PreviousAbilityTargets.Clear(); c4e.ClearSignals(); var k4i = Now();
        string w4e; int f4e = ExecTruth(c4e, 0, bl55, 0, 1, out w4e); var k4j = Now();
        R.Ok(f4e == 0 && SigCount(c4e, EvtKind.Deploy) == 0 && c4e.TroopsPlayed[0] == 0 && c4e.TroopsPlayed[1] == 0, "truth.empty.prevTargetsEmpty_zeroDeploy", "fired=" + f4e);
        R.Ok(AutoDelta(k4i, k4j, 1, 0, 0, 0, 0, 0), "truth.empty.counters_rows1_targets0", AD(k4j));

        // ⑤ 满场：取消、牌原位留在手牌[1]、零 Deploy、不扣费
        ResetAll(); var c5 = Ctx(SeedBase + 51); int filled = FillBoard(c5, 1);
        var x5 = InHand(c5, 1, _troopB); var t5 = InHand(c5, 1, _troopA); var y5 = InHand(c5, 1, _troopC); string handBefore5 = Names(c5.Players[1].Hand);
        c5.PreviousAbilityTargets.Clear(); c5.PreviousAbilityTargets.Add(t5); c5.ClearSignals(); var k5a = Now(); int energyBefore5 = c5.Players[1].Energy;
        string w5; int f5 = ExecTruth(c5, 0, bl55, 0, 1, out w5); var k5b = Now();
        R.Ok(filled >= 8 && filled == 8, "truth.full.fixtureBoardFilled8", "filled=" + filled);
        R.Ok(f5 == 0 && Names(c5.Players[1].Hand) == handBefore5 && c5.Players[1].Hand.Count == 3 && ReferenceEquals(c5.Players[1].Hand[1], t5), "truth.full.cancelled_cardKeptInPlaceInHand", "hand=" + Names(c5.Players[1].Hand) + " was=" + handBefore5);
        R.Ok(SigCount(c5, EvtKind.Deploy) == 0 && c5.TroopsPlayed[1] == 0 && c5.Players[1].Energy == energyBefore5 && c5.Players[0].Energy == 20, "truth.full.noDeploySignal_noTroopCount_noMana", "deploy=" + SigCount(c5, EvtKind.Deploy) + " tp=" + c5.TroopsPlayed[1]);
        R.Ok(AutoDelta(k5a, k5b, 1, 1, 0, 1, 0, 0), "truth.full.counters_rows1_targets1_full1", AD(k5b));
        R.Ok(LogCount(c5, "无可用格") >= 1 && LogCount(c5, "Cancelling auto summon") >= 1, "truth.full.cancelLogged", "n=" + LogCount(c5, "无可用格"));

        // ⑥ 满场只按目标牌主判定：敌方(座位1)满、目标在己方(座位0)手牌 ⇒ 照常落到座位0
        ResetAll(); var c6 = Ctx(SeedBase + 61); FillBoard(c6, 1);
        var t6 = InHand(c6, 0, _troopA); c6.PreviousAbilityTargets.Clear(); c6.PreviousAbilityTargets.Add(t6); c6.ClearSignals(); int es6 = ExpectedSlot(c6, 0); var k6a = Now();
        string w6; int f6 = ExecTruth(c6, 0, bl55, 0, 1, out w6); var k6b = Now(); var d6 = FirstDeploy(c6);
        R.Ok(f6 == 1 && d6 != null && d6.Player == 0 && d6.Slot == es6 && ReferenceEquals(c6.Players[0].Board[es6].Instance, t6) && d6.DeployFrom == DeploySource.AutoPlayFromHand && c6.Players[0].Hand.Count == 0 && c6.TroopsPlayed[0] == 1 && c6.TroopsPlayed[1] == 0, "truth.full.enemySideFull_doesNotBlockOwnHandCard", "fired=" + f6 + " player=" + (d6 == null ? -9 : d6.Player));
        R.Ok(AutoDelta(k6a, k6b, 1, 1, 1, 0, 0, 0), "truth.full.otherSide.counters", AD(k6b));
    }

    // ==================================================================================================
    //  D1. EXEC_SYNTH：合成 ta140 行边界（多目标原序/重复/混合/满场多张/裁剪拦截/非部队拦截/0 RNG）
    // ==================================================================================================
    static void SectionExecSynth(OwnerAssertReporter R)
    {
        // ① maxTargets=0：不裁剪 ⇒ 上一批目标全部按原序上场到手牌持有方座位1
        ResetAll(); var k0 = Now(); var c1 = Ctx(SeedBase + 101);
        var a1 = InHand(c1, 1, _troopA); var b1 = InHand(c1, 1, _troopB); var c1inst = InHand(c1, 1, _troopC); string hand1 = Names(c1.Players[1].Hand);
        c1.PreviousAbilityTargets.Clear(); c1.PreviousAbilityTargets.Add(b1); c1.PreviousAbilityTargets.Add(a1); c1.PreviousAbilityTargets.Add(c1inst); c1.ClearSignals();
        int es1 = ExpectedSlot(c1, 1);
        var lg1 = Synth(); lg1.targetCriteria.maxTargets = 0; string w1; int f1 = ExecSynth(c1, 0, lg1, out w1); var k1 = Now();
        var d1a = NthDeploy(c1, 0); var d1b = NthDeploy(c1, 1); var d1c = NthDeploy(c1, 2);
        R.Ok(f1 == 3 && d1a != null && d1b != null && d1c != null, "synth.multi.max0_fired3", "fired=" + f1 + " why=" + w1 + " handWas=" + hand1);
        R.Ok(d1a.InstanceId == b1.Id && d1a.Slot == es1 && ReferenceEquals(c1.Players[1].Board[es1].Instance, b1), "synth.multi.order1_prevListFirst_B_atFirstFreeSlot", d1a == null ? "" : "inst=" + d1a.InstanceId + "/" + b1.Id + " slot=" + d1a.Slot + "/" + es1);
        R.Ok(d1b.InstanceId == a1.Id && d1b.Slot != es1 && ReferenceEquals(c1.Players[1].Board[d1b.Slot].Instance, a1), "synth.multi.order2_A_atNextSlot", "inst=" + d1b.InstanceId + "/" + a1.Id + " slot=" + d1b.Slot);
        R.Ok(d1c.InstanceId == c1inst.Id && d1c.Slot != es1 && d1c.Slot != d1b.Slot && ReferenceEquals(c1.Players[1].Board[d1c.Slot].Instance, c1inst), "synth.multi.order3_C_atNextSlot", "inst=" + d1c.InstanceId + "/" + c1inst.Id + " slot=" + d1c.Slot);
        R.Ok(c1.Players[1].Hand.Count == 0 && SigCount(c1, EvtKind.Deploy) == 3 && SigCount(c1, EvtKind.Play) == 0 && c1.TroopsPlayed[1] == 3 && c1.TroopsPlayed[0] == 0 && c1.Players[1].Energy == 20 && c1.Players[0].Energy == 20, "synth.multi.handEmptied_3deploy_zeroPlay_free", "hand=" + c1.Players[1].Hand.Count + " tp=" + c1.TroopsPlayed[1]);
        R.Ok(d1a.DeployFrom == DeploySource.AutoPlayFromHand && d1b.DeployFrom == DeploySource.AutoPlayFromHand && d1c.DeployFrom == DeploySource.AutoPlayFromHand && d1a.Player == 1 && d1b.Player == 1 && d1c.Player == 1, "synth.multi.allDeploySignals_AutoPlayFromHand", "from=" + d1a.DeployFrom + "/" + d1b.DeployFrom + "/" + d1c.DeployFrom);
        R.Ok(AutoDelta(k0, k1, 1, 3, 3, 0, 0, 0), "synth.multi.max0.counters", AD(k1));

        // ② maxTargets=1（live BL55 形状）池=1 ⇒ 正常；同名重复引用 ⇒ 第二次已离手跳过
        ResetAll(); var k2a = Now(); var c2 = Ctx(SeedBase + 102); var a2 = InHand(c2, 1, _troopA);
        c2.PreviousAbilityTargets.Clear(); c2.PreviousAbilityTargets.Add(a2); c2.PreviousAbilityTargets.Add(a2); c2.ClearSignals(); int es2 = ExpectedSlot(c2, 1);
        var lg2 = Synth(); lg2.targetCriteria.maxTargets = 0;   // maxTargets=0：不裁剪 ⇒ 池=2 合法进 handler；重复引用第二次已离手自然跳过
        string w2;
        R.Ok(ExecTruth(c2, 0, Get("BL55"), 0, 1, out w2) == 0 && SigCount(c2, EvtKind.Deploy) == 0 && c2.Players[1].Hand.Count == 1, "synth.dupRef.maxTargets1_pool2_isCropDomain_blockedBeforeRun", "why=" + w2);
        string w2b; int f2 = ExecSynth(c2, 0, lg2, out w2b); var k2b = Now();
        R.Ok(f2 == 1 && SigCount(c2, EvtKind.Deploy) == 1 && CountDeployOf(c2, a2.Id) == 1 && c2.Players[1].Board[es2] != null && ReferenceEquals(c2.Players[1].Board[es2].Instance, a2) && c2.Players[1].Hand.Count == 0 && c2.TroopsPlayed[1] == 1, "synth.dupRef.max0_deployedOnce_secondSkippedNotInHand", "fired=" + f2 + " deploy=" + SigCount(c2, EvtKind.Deploy) + " why=" + w2b);
        R.Ok(AutoDelta(k2a, k2b, 1, 2, 1, 0, 1, 0), "synth.dupRef.counters_targets2_deployed1_notInHand1", AD(k2b));

        // ③ 混合列表 [场上一单位(非手牌), 手牌A, 仅模板] ⇒ 只上A；顺序保持
        ResetAll(); var k3a = Now(); var c3 = Ctx(SeedBase + 103);
        var padU = Place(c3, 1, c3.Players[1].Board.Length - 1, Pad(1, 7)); int padSlot3 = -1; for (int s = 0; s < c3.Players[1].Board.Length; s++) if (ReferenceEquals(c3.Players[1].Board[s], padU)) padSlot3 = s;
        var a3 = InHand(c3, 1, _troopA);
        c3.PreviousAbilityTargets.Clear(); c3.PreviousAbilityTargets.Add(padU); c3.PreviousAbilityTargets.Add(a3); c3.PreviousAbilityTargets.Add(CardRef.Of(_troopB)); c3.ClearSignals();
        var lg3 = Synth(); lg3.targetCriteria.maxTargets = 0; string w3; int f3 = ExecSynth(c3, 0, lg3, out w3); var k3b = Now(); var d3 = FirstDeploy(c3);
        R.Ok(f3 == 1 && SigCount(c3, EvtKind.Deploy) == 1 && d3 != null && d3.InstanceId == a3.Id && d3.Player == 1 && padSlot3 >= 0 && ReferenceEquals(c3.Players[1].Board[padSlot3], padU) && d3.Slot != padSlot3 && c3.Players[1].Hand.Count == 0 && c3.TroopsPlayed[1] == 1, "synth.mixed.onlyHandInstanceDeploys_othersSkipped", "fired=" + f3 + " slot=" + (d3 == null ? -9 : d3.Slot) + " padSlot=" + padSlot3);
        R.Ok(AutoDelta(k3a, k3b, 1, 3, 1, 0, 2, 0), "synth.mixed.counters_targets3_deployed1_notInHand2", AD(k3b));

        // ④ maxTargets=1 且池=2 ⇒ 原版需随机裁剪：adapter Indeterminate + handler 直调整行零动作（A 仍在手、零计数零 RNG）
        ResetAll(); var k4a = Now(); var c4 = Ctx(SeedBase + 104); var a4 = InHand(c4, 1, _troopA); var b4 = InHand(c4, 1, _troopB);
        c4.PreviousAbilityTargets.Clear(); c4.PreviousAbilityTargets.Add(a4); c4.PreviousAbilityTargets.Add(b4); c4.ClearSignals(); string hand4 = Names(c4.Players[1].Hand);
        var pr4 = Pre(c4, 0, Get("BL55"), 0, 1, out string pw4);
        R.Ok(pr4 == "Indeterminate" && pw4 != null && pw4.IndexOf("maxTargets=1", StringComparison.Ordinal) >= 0 && pw4.IndexOf("裁剪", StringComparison.Ordinal) >= 0, "synth.crop.preResolve_Indeterminate_zeroRng", pr4 + "|" + pw4);
        R.Ok(NothingMoved(Now()), "synth.crop.preResolve_zeroCountersBeforeRunIncrement", KD(Now()));
        string w4; int f4 = ExecTruth(c4, 0, Get("BL55"), 0, 1, out w4); var k4b = Now();
        R.Ok(f4 == 0 && w4 != null && w4.IndexOf("adapter.Indeterminate", StringComparison.Ordinal) >= 0 && Names(c4.Players[1].Hand) == hand4 && SigCount(c4, EvtKind.Deploy) == 0 && c4.TroopsPlayed[1] == 0 && c4.Players[1].Energy == 20 && c4.Players[0].Board[ExpectedSlot(c4, 0)] == null, "synth.crop.truthExec_blocked_zeroState", "fired=" + f4 + " why=" + w4 + " hand=" + Names(c4.Players[1].Hand));
        R.Ok(NothingMoved(k4b) && OthersZero(k4b), "synth.crop.truthExec_blockedAllCountersZero", KD(k4b));
        // 直接调 handler（绕过 adapter 预解）同一判据：整行零动作，Unsupported++，rows/targets 仍 0
        string w4d; int f4d = ExecSynth(c4, 0, Synth(), out w4d); var k4c = Now();
        R.Ok(f4d == 0 && Names(c4.Players[1].Hand) == hand4 && SigCount(c4, EvtKind.Deploy) == 0 && c4.TroopsPlayed[1] == 0 && LogCount(c4, "maxTargets=1") >= 1 && LogCount(c4, "整行零状态零 RNG") >= 1, "synth.crop.directHandler_blockedNoHalfExec", "fired=" + f4d + " log=" + LogCount(c4, "maxTargets=1"));
        R.Ok(AutoDelta(k4b, k4c, 0, 0, 0, 0, 0, 1) && KernelZero(k4c) && OthersZero(k4c), "synth.crop.directHandler.onlyUnsupportedCounter", AD(k4c));

        // ⑤ 池超限判据看整张静态表（含不在手牌者）：[场上单位, 手牌A] 池=2>maxTargets1 ⇒ 整行中止，A 不被半执行
        ResetAll(); var k5a = Now(); var c5 = Ctx(SeedBase + 105); var pad5 = Place(c5, 1, 0, Pad(1, 8)); int padSlot5 = -1; for (int s = 0; s < c5.Players[1].Board.Length; s++) if (ReferenceEquals(c5.Players[1].Board[s], pad5)) padSlot5 = s;
        var a5 = InHand(c5, 1, _troopA); c5.PreviousAbilityTargets.Clear(); c5.PreviousAbilityTargets.Add(pad5); c5.PreviousAbilityTargets.Add(a5); c5.ClearSignals();
        string w5; int f5 = ExecSynth(c5, 0, Synth(), out w5); var k5 = Now();   // 直调 handler 入口闸（同 adapter 共用 LineAAutoPlayRuntimeBlocker）
        R.Ok(f5 == 0 && LogCount(c5, "maxTargets=1") >= 1 && LogCount(c5, "整行零状态零 RNG") >= 1 && c5.Players[1].Hand.Count == 1 && ReferenceEquals(c5.Players[1].Hand[0], a5) && SigCount(c5, EvtKind.Deploy) == 0 && c5.TroopsPlayed[1] == 0 && padSlot5 >= 0 && ReferenceEquals(c5.Players[1].Board[padSlot5], pad5), "synth.crop.poolCountsAllPrevRefs_evenNonHand_noPartialDeploy", "fired=" + f5 + " why=" + w5);
        R.Ok(AutoDelta(k5a, k5, 0, 0, 0, 0, 0, 1) && KernelZero(k5), "synth.crop.poolCountsAllPrevRefs.unsupportedOnly", AD(k5));

        // ⑥ 边界：池=1 但唯一目标不在手牌（牌库）⇒ 不算裁剪（1<=1），合法行进 notInHand
        ResetAll(); var k6a = Now(); var c6 = Ctx(SeedBase + 106); var dInst6 = c6.NewInstance(_troopA); c6.Players[1].Deck.Add(dInst6);
        c6.PreviousAbilityTargets.Clear(); c6.PreviousAbilityTargets.Add(dInst6); c6.ClearSignals();
        var pr6 = Pre(c6, 0, Get("BL55"), 0, 1, out string pw6); string w6; int f6 = ExecTruth(c6, 0, Get("BL55"), 0, 1, out w6); var k6b = Now();
        R.Ok(pr6 == "Ok" && f6 == 0 && w6 == null && c6.Players[1].Deck.Count == 1 && SigCount(c6, EvtKind.Deploy) == 0, "synth.cropBoundary.pool1_notInHand_okRow_notInHand", pr6 + "|fired=" + f6 + " why=" + w6);
        R.Ok(AutoDelta(k6a, k6b, 1, 1, 0, 0, 1, 0), "synth.cropBoundary.counters", AD(k6b));

        // ⑦ 非部队目标（在手战术）：整行零动作零计数（adapter Indeterminate）；与另一手牌随从混合也不半执行
        ResetAll(); var c7 = Ctx(SeedBase + 107); var bl55rt = Get("BL55"); var tacticInst = c7.NewInstance(bl55rt); c7.Players[1].Hand.Add(tacticInst);
        c7.PreviousAbilityTargets.Clear(); c7.PreviousAbilityTargets.Add(tacticInst); c7.ClearSignals(); string hand7 = Names(c7.Players[1].Hand);
        var pr7 = Pre(c7, 0, bl55rt, 0, 1, out string pw7);
        R.Ok(pr7 == "Indeterminate" && pw7 != null && pw7.IndexOf("cardType=20", StringComparison.Ordinal) >= 0, "synth.nonMinion.tacticInHand_preResolveIndeterminate", pr7 + "|" + pw7);
        R.Ok(NothingMoved(Now()), "synth.nonMinion.preResolve_zeroCounters", KD(Now()));
        string w7; int f7 = ExecTruth(c7, 0, bl55rt, 0, 1, out w7); var k7 = Now();
        R.Ok(f7 == 0 && w7 != null && w7.IndexOf("adapter.Indeterminate", StringComparison.Ordinal) >= 0 && Names(c7.Players[1].Hand) == hand7 && SigCount(c7, EvtKind.Deploy) == 0 && c7.TroopsPlayed[1] == 0 && c7.Players[0].Board[ExpectedSlot(c7, 0)] == null && c7.Players[1].Energy == 20, "synth.nonMinion.tacticInHand_blocked_zeroState", "fired=" + f7 + " why=" + w7);
        R.Ok(NothingMoved(k7) && OthersZero(k7), "synth.nonMinion.blockedAllCountersZero", KD(k7));

        ResetAll(); var k8a = Now(); var c8 = Ctx(SeedBase + 108); var a8 = InHand(c8, 1, _troopA); var t8 = c8.NewInstance(Get("BL55")); c8.Players[1].Hand.Add(t8);
        c8.PreviousAbilityTargets.Clear(); c8.PreviousAbilityTargets.Add(a8); c8.PreviousAbilityTargets.Add(t8); c8.ClearSignals(); string hand8 = Names(c8.Players[1].Hand);
        var lg8 = Synth(); lg8.targetCriteria.maxTargets = 0;   // 先不触发裁剪闸，单钉非部队闸
        string w8; int f8 = ExecSynth(c8, 0, lg8, out w8); var k8b = Now();
        R.Ok(f8 == 0 && Names(c8.Players[1].Hand) == hand8 && SigCount(c8, EvtKind.Deploy) == 0 && c8.TroopsPlayed[1] == 0 && c8.Players[1].Board[ExpectedSlot(c8, 1)] == null && LogCount(c8, "cardType=20") >= 1 && LogCount(c8, "整行零状态零 RNG") >= 1, "synth.nonMinion.mixedWithMinion_wholeRowAborted_noPartialDeploy", "fired=" + f8 + " log=" + LogCount(c8, "cardType=20") + " hand=" + Names(c8.Players[1].Hand));
        R.Ok(AutoDelta(k8a, k8b, 0, 0, 0, 0, 0, 1) && KernelZero(k8b) && OthersZero(k8b), "synth.nonMinion.mixed.onlyUnsupportedCounter", AD(k8b));

        // ⑧ 多张满场中途：座位1 仅剩1格，池=[A,B,C] max0 ⇒ 首张A落最后一格，B/C 各取消并原位留手
        ResetAll(); var k9a = Now(); var c9 = Ctx(SeedBase + 109); int fillSlots = 0; var ps9 = c9.Players[1];
        for (int slot = 0; slot < ps9.Board.Length; slot++) { if (!BoardSpec.IsValid(slot) || slot == BoardSpec.WarlordSlot || ps9.Board[slot] != null) continue; if (fillSlots < 7) { if (Place(c9, 1, slot, Pad(1, 200 + slot)) != null) fillSlots++; } }
        var a9 = InHand(c9, 1, _troopA); var b9 = InHand(c9, 1, _troopB); var c9i = InHand(c9, 1, _troopC); c9.PreviousAbilityTargets.Clear(); c9.PreviousAbilityTargets.Add(a9); c9.PreviousAbilityTargets.Add(b9); c9.PreviousAbilityTargets.Add(c9i); c9.ClearSignals(); int lastFree9 = ExpectedSlot(c9, 1);
        var lg9 = Synth(); lg9.targetCriteria.maxTargets = 0; string w9; int f9 = ExecSynth(c9, 0, lg9, out w9); var k9b = Now(); var d9 = FirstDeploy(c9);
        R.Ok(fillSlots == 7 && f9 == 1 && d9 != null && d9.InstanceId == a9.Id && d9.Slot == lastFree9 && ReferenceEquals(ps9.Board[lastFree9].Instance, a9), "synth.partialFull.firstDeploysToLastSlot", "filled=" + fillSlots + " fired=" + f9 + " slot=" + (d9 == null ? -9 : d9.Slot) + "/" + lastFree9);
        R.Ok(ps9.Hand.Count == 2 && ReferenceEquals(ps9.Hand[0], b9) && ReferenceEquals(ps9.Hand[1], c9i) && SigCount(c9, EvtKind.Deploy) == 1 && c9.TroopsPlayed[1] == 1, "synth.partialFull.laterTwoCancelled_keptInOrderInHand", "hand=" + Names(ps9.Hand) + " deploy=" + SigCount(c9, EvtKind.Deploy));
        R.Ok(AutoDelta(k9a, k9b, 1, 3, 1, 2, 0, 0), "synth.partialFull.counters_deployed1_full2", AD(k9b));

        // ⑨ 合成 fm=1 / chance=100 接受后执行同形：单目标正常上场；fm=2 Rejected 经合成口零动作
        ResetAll(); var c10 = Ctx(SeedBase + 110); var a10 = InHand(c10, 0, _troopA); c10.PreviousAbilityTargets.Clear(); c10.PreviousAbilityTargets.Add(a10); c10.ClearSignals(); int es10 = ExpectedSlot(c10, 0);
        var lg10 = Synth(); lg10.furtherMultiplier = 1; lg10.chanceOfHappening = 100; lg10.playersAffected = 20; string w10; int f10 = ExecSynth(c10, 1, lg10, out w10); var d10 = FirstDeploy(c10);
        R.Ok(f10 == 1 && d10 != null && d10.Player == 0 && d10.Slot == es10 && d10.DeployFrom == DeploySource.AutoPlayFromHand && c10.Players[0].Hand.Count == 0 && c10.TroopsPlayed[0] == 1 && c10.Players[0].Energy == 20, "synth.accepted_fm1_chance100_pa20_deploysToCardOwner", "fired=" + f10 + " why=" + w10 + " player=" + (d10 == null ? -9 : d10.Player));
        ResetAll(); var k11 = Now(); var c11 = Ctx(SeedBase + 111); var a11 = InHand(c11, 1, _troopA); c11.PreviousAbilityTargets.Clear(); c11.PreviousAbilityTargets.Add(a11); c11.ClearSignals();
        var lg11 = Synth(); lg11.furtherMultiplier = 2; string w11; int f11 = ExecSynth(c11, 0, lg11, out w11); var k11b = Now();
        R.Ok(f11 == 0 && w11 != null && w11.IndexOf("furtherMultiplier=2", StringComparison.Ordinal) >= 0 && c11.Players[1].Hand.Count == 1 && ReferenceEquals(c11.Players[1].Hand[0], a11) && SigCount(c11, EvtKind.Deploy) == 0 && c11.TroopsPlayed[1] == 0 && NothingMoved(k11b) && OthersZero(k11b), "synth.rejected_fm2_zeroActionZeroCounters", "fired=" + f11 + " why=" + w11 + " " + KD(k11b));
        ResetAll(); var c12 = Ctx(SeedBase + 112); var a12 = InHand(c12, 1, _troopA); c12.PreviousAbilityTargets.Clear(); c12.PreviousAbilityTargets.Add(a12); c12.ClearSignals();
        var lg12 = Synth(); lg12.targetCriteria.targetsAffected = 150; string w12; int f12 = ExecSynth(c12, 0, lg12, out w12); var k12 = Now();
        R.Ok(f12 == 0 && w12 != null && w12.IndexOf("150", StringComparison.Ordinal) >= 0 && c12.Players[1].Hand.Count == 1 && SigCount(c12, EvtKind.Deploy) == 0 && NothingMoved(k12), "synth.notMine_ta150_zeroActionZeroCounters", "fired=" + f12 + " why=" + w12);
    }

    // ==================================================================================================
    //  E. DRIFT_RUNTIME：行级投影钩 + 复位
    // ==================================================================================================
    static void SectionRuntimeDrift(OwnerAssertReporter R)
    {
        ResetAll(); var bl55 = Get("BL55");
        bool normOk = bl55 != null;
        for (int ab = 0; ab < 4; ab++) { string pw = RuleCore.StructuredAtomRowComposerAutoPlayProjectionForTest(bl55, "BL55", ab, 1); if (pw != null) normOk = false; }
        R.Ok(normOk, "drift.runtimeProjection.normalBl55_fourRows_null", "");
        var tam = new CardDef("B547_TAMPER", "B547_TAMPER", "tactic", "", "common", "Test", 1, 0, 0, 0); tam.AttachCardType(CardDef.CardTypeTactic);
        tam.AttachAbilityHeal(new[] { new CardDef.AbilityHealSpec { Ab = 0, Lg = 1, Min = 1, Max = 1, ValueOptions = 0 } });
        string tw = RuleCore.StructuredAtomRowComposerAutoPlayProjectionForTest(tam, "BL55", 0, 1);
        R.Ok(tw != null && tw.IndexOf("abilityHeal(0,1)", StringComparison.Ordinal) >= 0, "drift.runtimeProjection.tamperedAbilityHeal_rejected", tw ?? "null");
        var clean = new CardDef("B547_CLEAN", "B547_CLEAN", "tactic", "", "common", "Test", 1, 0, 0, 0); clean.AttachCardType(CardDef.CardTypeTactic);
        clean.AttachAbilityHeal(new CardDef.AbilityHealSpec[0]);
        R.Ok(RuleCore.StructuredAtomRowComposerAutoPlayProjectionForTest(clean, "BL55", 0, 1) == null, "drift.runtimeProjection.emptyHealTable_null", "");
        ResetAll();
        R.Ok(NothingMoved(Now()) && OthersZero(Now()), "drift.reset.allZero", KD(Now()));
    }

    public static void Run()
    {
        var R = new OwnerAssertReporter(Tag);
        try
        {
            _pool = CardDatabase.Load(); CardAbilitiesTruth.WarmUp();
            if (_pool == null || _pool.Count == 0 || !CardAbilitiesTruth.IsLoaded) { R.Ok(false, "host.load", "pool/truth missing"); R.Finish(); return; }
            _troopA = Troop("B547_TROOP_A", 2, 3, 1); _troopB = Troop("B547_TROOP_B", 3, 4, 1); _troopC = Troop("B547_TROOP_C", 4, 5, 2);
            _casterTactic = new CardDef("B547_CAST", "B547_CAST", "tactic", "", "common", "Test", 1, 0, 0, 0); _casterTactic.AttachCardType(CardDef.CardTypeTactic);
            R.Section("DATA", delegate { SectionData(R); });
            R.Section("DECODE_SYNTH", delegate { SectionDecodeSynth(R); });
            R.Section("EXEC_TRUTH", delegate { SectionExecTruth(R); });
            R.Section("EXEC_SYNTH", delegate { SectionExecSynth(R); });
            R.Section("DRIFT_RUNTIME", delegate { SectionRuntimeDrift(R); });
        }
        catch (Exception e) { R.Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace); }
        finally { ResetAll(); }
        R.Finish();
    }
}
