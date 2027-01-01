// B545_AtomRecall_Assert.cs — 会话511 · Wave4 原子补全 · 线 A Recall/回手·回牌库（LineA.Recall）· 只做基础框架正确性，不落新卡台账
//
// 被测 = StructuredAbility_AtomComposer_LineA_Recall.cs（LineARecallHandler / 独立计数 / ForTest 诊断口）
//        + AtomEngine_V24_LineA.cs（槽注册 handler LineA.Recall）+ AtomComposer.cs（Reset 归零本原子计数）
//        + EffectResolver.cs DoReturn 新增可选形参 originalRecallInsert（缺省 false 旧正文路逐字不变；truth ca300/ca301 走原版牌库插入）。
// 原版依据（第一权威 Ghidra d:/2/tools/decomp_full/；本会话实读）：
//   · AbilityLogic__PlayAbility.c:541-566（case 0x8c ca140）：逐目标 AddRecallToHand(target, target.isPlayer, priority, checkIfCasterInPlay, thisCard, block, 0)。
//   · AbilityLogic__PlayAbility.c:568-583（case 0x96 ca150）：同形，第 3 实参 = actingCard.isPlayer。
//   · AbilityLogic__PlayAbility.c:2160-2194（case 300/301）：逐目标 AddRecallToDeck(target, target.isPlayer, onTop=0/1, priority, …, shouldCheckIfDead=0)。
//   · BattleManager._ResolveRecallToHand_d__542__MoveNext.c:65-140（clean BattleManager.cs:37856+）：Warlord ⇒ 取消；战场支 ResetToValuesInHand(true)
//       → RemoveMinion → TransformUnitInPlayToCard → AddCardNotDrawnToHand 进 target.isPlayer 自己的手牌（满手进弃牌堆）。
//   · BattleManager._ResolveRecallToDeck_d__543__MoveNext.c:44-140,300-365：Warlord 取消；ephemeral 取消；战场支 Reset → RemoveMinion → MoveToDeck →
//       AddCardInPlayToDeck(onTop=extraValue)。
//   · BattleManager__AddCardInPlayToDeck.c:24-70：Count>0 无条件先 GetRandomInt(0, Count+1)；onTop≠0 插原列表下标 0（顶）；否则插下标=随机值。
// 夹具：A) live truth 全 1351 张逐 recall 行只读解码枚举（22 行/21 卡）；池内自然认领仍 exact16 零新增；候选卡逐张帧拒认根因。
//       B) 合成 DTO 正/负/边界解码（四 ca、pa 三档、休眠残键闭形、越形 Rejected、目标域 NotMine、外来 adapter 形状 NotMine）。
//       C) 真 live truth 行经 ForTest 直调同一 handler.ExecuteRow（ASH36/GSC39/TAU68/UM110/DA51 ab0/7c45 真实 ta30 行；含回手、回牌库顶、RNG、旧 owner 行 NotMine）。
//       D) 合成 DTO 经同一 handler.ExecuteRow：回自己手/回对方属主手/满手溢出/督军跳过/空目标/ca150 战场口径/ca300 随机槽(0,内部,N 极值)/空牌库不掷/
//          ca301 落顶仍吃随机/ephemeral 回牌库取消 vs 回手放行/原实例保留/Reset 清关键词/零新实例。
//       E) 内存把 live TL45 row0 临时改成 ca140（保留 bt3 休眠残键）→ 自然 v23 [LineA.Recall→AddStats] 全链；还原后基线不变。
//       F) 同一突变下只改运行期投影（truth 仍合法）→ 帧 Drift 一次 + 整卡 false + 零执行零状态零 RNG；还原恢复。
// 仅 Editor/ownerprobe L1 实现级自测；不是原版动态对拍/批验收。⛔ 不改 truth/台账/旧断言/旧 lane/D2a/D2b/B115/旧 owner 表。
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using RuleEngine;

public static class B545_AtomRecall_Assert
{
    const string Tag = "B545ATOMRECALL";
    const int SeedBase = 545000;
    const string IdAsh13 = "ASH13", IdAsh36 = "ASH36", IdAsh82 = "ASH82", IdDash75 = "DA51", IdDau75 = "DA75", IdGof2 = "GOF2", IdGof80 = "GOF80", IdGsc39 = "GSC39", IdSau39 = "SAU39", IdSor66 = "SOR66", IdTau68 = "TAU68", IdTl16 = "TL16", IdUm110 = "UM110", IdUm61 = "UM61", IdUm97 = "UM97", IdTl45 = "TL45";
    const string IdMaster = "7c45a641ec845994097d185af58715f6", IdSeer = "09bcb1b3b8794c4429d82d4b2e68fa1f", IdFB2 = "cd053fb3b46dc4d4c93762a20fa3c7e1", IdFB3 = "fe6fde3df4104374092a642460dadf03", IdGrace = "d4ed3be9de80b00469a9cd255df63f35", IdMakariHidden = "77a7253295da8234f8c04de2ad5e2d59";
    static List<CardDef> _pool;

    // ── 计数访问器（本原子独立 + 内核九计数 + 其余 owner；全只读 ForTest）──────────────────────────────────
    sealed class Kit
    {
        public int OE, OStep, OA, OStun, OBuff, ODecl, ODrift;                                  // 旧 _atomKit
        public int Runs, Steps, Hits, Declined, Drift, Heals, HealActual, StatHits, TraitHits;   // v23 内核
        public int CRows, CRounds, CLanded, COverflow, CBroadcasts, CSabotage;                   // LineA.CreateFixed 独立（旧，须恒 0）
        public int Rows, Targets, HandLanded, HandOverflow, DeckRandom, DeckTop, DeckRolls, Skipped;   // 本原子独立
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
            CRows = RuleCore.StructuredAtomRowComposerCreateRowsForTest, CRounds = RuleCore.StructuredAtomRowComposerCreateRoundsForTest, CLanded = RuleCore.StructuredAtomRowComposerCreateLandedForTest, COverflow = RuleCore.StructuredAtomRowComposerCreateOverflowForTest, CBroadcasts = RuleCore.StructuredAtomRowComposerCreateBroadcastsForTest, CSabotage = RuleCore.StructuredAtomRowComposerCreateSabotageForTest,
            Rows = RuleCore.StructuredAtomRowComposerRecallRowsForTest, Targets = RuleCore.StructuredAtomRowComposerRecallTargetsForTest, HandLanded = RuleCore.StructuredAtomRowComposerRecallHandLandedForTest, HandOverflow = RuleCore.StructuredAtomRowComposerRecallHandOverflowForTest,
            DeckRandom = RuleCore.StructuredAtomRowComposerRecallDeckRandomForTest, DeckTop = RuleCore.StructuredAtomRowComposerRecallDeckTopForTest, DeckRolls = RuleCore.StructuredAtomRowComposerRecallDeckRollsForTest, Skipped = RuleCore.StructuredAtomRowComposerRecallSkippedForTest,
            Gsc45 = RuleCore.StructuredGsc45ExecutionsForTest, Talent = RuleCore.StructuredTalentGrantExecutionsForTest,
            D2aExec = RuleCore.StructuredChoiceCa100ExecutionsForTest, D2aRows = RuleCore.StructuredChoiceCa100RowsForTest, D2aCreated = RuleCore.StructuredChoiceCa100CreatedForTest, D2aOverflow = RuleCore.StructuredChoiceCa100OverflowForTest, D2aDrift = RuleCore.StructuredChoiceCa100DriftRejectsForTest,
            D2bExec = RuleCore.StructuredChoiceDynExecutionsForTest, D2bRows = RuleCore.StructuredChoiceDynRowsForTest, D2bSummoned = RuleCore.StructuredChoiceDynSummonedForTest, D2bCreated = RuleCore.StructuredChoiceDynCreatedForTest, D2bOverflow = RuleCore.StructuredChoiceDynOverflowForTest, D2bDrift = RuleCore.StructuredChoiceDynDriftRejectsForTest,
        };
    }
    static bool KernelSame(Kit a, Kit b) { return a.Runs == b.Runs && a.Steps == b.Steps && a.Hits == b.Hits && a.Declined == b.Declined && a.Drift == b.Drift && a.Heals == b.Heals && a.HealActual == b.HealActual && a.StatHits == b.StatHits && a.TraitHits == b.TraitHits; }
    static bool OthersSame(Kit a, Kit b) { return a.OE == b.OE && a.OStep == b.OStep && a.OA == b.OA && a.OStun == b.OStun && a.OBuff == b.OBuff && a.ODecl == b.ODecl && a.ODrift == b.ODrift && a.Gsc45 == b.Gsc45 && a.Talent == b.Talent && a.D2aExec == b.D2aExec && a.D2aRows == b.D2aRows && a.D2aCreated == b.D2aCreated && a.D2aOverflow == b.D2aOverflow && a.D2aDrift == b.D2aDrift && a.D2bExec == b.D2bExec && a.D2bRows == b.D2bRows && a.D2bSummoned == b.D2bSummoned && a.D2bCreated == b.D2bCreated && a.D2bOverflow == b.D2bOverflow && a.D2bDrift == b.D2bDrift; }
    static bool OldCreateSame(Kit a, Kit b) { return a.CRows == b.CRows && a.CRounds == b.CRounds && a.CLanded == b.CLanded && a.COverflow == b.COverflow && a.CBroadcasts == b.CBroadcasts && a.CSabotage == b.CSabotage; }
    static bool OursZero(Kit a) { return a.Rows == 0 && a.Targets == 0 && a.HandLanded == 0 && a.HandOverflow == 0 && a.DeckRandom == 0 && a.DeckTop == 0 && a.DeckRolls == 0 && a.Skipped == 0; }
    static bool NothingMoved(Kit a) { return KernelSame(a, new Kit()) && OthersSame(a, new Kit()) && OldCreateSame(a, new Kit()) && OursZero(a); }
    // 会话513 最小原位适配：全池扫描已知边界 Drift=2（Cadian Honour/GOF38），其余内核/本原子/旧/建牌计数全零。
    static bool KnownBoundaryDrift2Moved(Kit a) { return KernelSame(a, new Kit { Drift = 2 }) && OthersSame(a, new Kit()) && OldCreateSame(a, new Kit()) && OursZero(a); }
    static string KD(Kit a) { return "kernel[runs=" + a.Runs + " steps=" + a.Steps + " hits=" + a.Hits + " declined=" + a.Declined + " drift=" + a.Drift + " heals=" + a.Heals + " healActual=" + a.HealActual + " stat=" + a.StatHits + " trait=" + a.TraitHits + "] own[rows=" + a.Rows + " targets=" + a.Targets + " handLanded=" + a.HandLanded + " handOverflow=" + a.HandOverflow + " deckRandom=" + a.DeckRandom + " deckTop=" + a.DeckTop + " deckRolls=" + a.DeckRolls + " skipped=" + a.Skipped + "] createFixed[rows=" + a.CRows + " rounds=" + a.CRounds + " created=" + a.CLanded + " overflow=" + a.COverflow + " broadcasts=" + a.CBroadcasts + " sabotage=" + a.CSabotage + "] old[atom=" + a.OE + "/" + a.OStep + "/" + a.OA + "/" + a.OStun + "/" + a.OBuff + "/" + a.ODecl + "/drift" + a.ODrift + " gsc45=" + a.Gsc45 + " talent=" + a.Talent + " d2a=" + a.D2aExec + "/" + a.D2aRows + "/" + a.D2aCreated + "/" + a.D2aOverflow + "/drift" + a.D2aDrift + " d2b=" + a.D2bExec + "/" + a.D2bRows + "/" + a.D2bSummoned + "/" + a.D2bCreated + "/" + a.D2bOverflow + "/drift" + a.D2bDrift + "]"; }
    static bool OwnDelta(Kit b, Kit a, int rows, int targets, int handLanded, int handOverflow, int deckRandom, int deckTop, int deckRolls, int skipped)
    {
        return a.Rows - b.Rows == rows && a.Targets - b.Targets == targets && a.HandLanded - b.HandLanded == handLanded && a.HandOverflow - b.HandOverflow == handOverflow
            && a.DeckRandom - b.DeckRandom == deckRandom && a.DeckTop - b.DeckTop == deckTop && a.DeckRolls - b.DeckRolls == deckRolls && a.Skipped - b.Skipped == skipped;
    }
    static void ResetAll()
    {
        RuleCore.ResetStructuredAtomForTest(); RuleCore.ResetStructuredAtomRowComposerForTest(); RuleCore.ResetStructuredGsc45ForTest(); RuleCore.ResetStructuredTalentGrantForTest();
        RuleCore.ResetStructuredChoiceCa100ForTest(); RuleCore.ResetStructuredChoiceDynForTest(); RuleCore.ResetStructuredAtomRowComposerRecallForTest();
    }

    // ── 夹具（同 B538：真池 CardDatabase.Load + 合成督军/PAD/部队；不跑 Unity/游戏）────────────────────────
    static CardDef Get(string id) { if (_pool == null || id == null) return null; for (int i = 0; i < _pool.Count; i++) if (_pool[i] != null && _pool[i].Id == id) return _pool[i]; return null; }
    static CardDef Pad(int p, int i) { return new CardDef("B545_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0); }
    static CardDef Hero(string id) { return new CardDef(id, id, "hero", "", null, "Test", 0, 0, 30, 0, null, subtype: "Warlord"); }
    static CardDef Troop(string id, int attack, int health, int range)
    {
        var c = new CardDef(id, id, "unit", "", "common", "Test", 1, attack, health, range, null, subtype: "Infantry");
        c.AttachKeywordId(5);
        return c;
    }
    static BattleContext Ctx(int seed)
    {
        var ctx = RuleCore.NewBattle(new List<CardDef> { Hero("B545_HERO0") }, new List<CardDef> { Hero("B545_HERO1") }, seed: seed, shuffle: false, cardPool: _pool);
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
    static string Names(List<CardInstance> zone) { var l = new List<string>(); if (zone != null) foreach (var m in zone) if (m != null && m.Card != null) l.Add(m.Card.Id + "#" + m.Id); return string.Join(",", l.ToArray()); }
    static List<CardInstance> Snap(List<CardInstance> zone) { return zone == null ? new List<CardInstance>() : new List<CardInstance>(zone); }
    static bool SameRefs(List<CardInstance> a, List<CardInstance> b) { if (a == null || b == null || a.Count != b.Count) return false; for (int i = 0; i < a.Count; i++) if (!ReferenceEquals(a[i], b[i])) return false; return true; }
    static bool ContainsRef(List<CardInstance> zone, CardInstance x) { if (zone == null) return false; for (int i = 0; i < zone.Count; i++) if (ReferenceEquals(zone[i], x)) return true; return false; }
    static int IndexOfRef(List<CardInstance> zone, CardInstance x) { if (zone == null) return -1; for (int i = 0; i < zone.Count; i++) if (ReferenceEquals(zone[i], x)) return i; return -1; }
    static int LogCount(BattleContext ctx, string needle) { int n = 0; for (int i = 0; i < ctx.Events.Count; i++) { string s = ctx.Events[i]; if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) n++; } return n; }
    static string Tail(BattleContext ctx, int from, int max) { var sb = new StringBuilder(); for (int i = Math.Max(0, from); i < ctx.Events.Count && i < from + max; i++) { string s = ctx.Events[i] ?? ""; if (s.Length > 230) s = s.Substring(0, 230); sb.Append("\n      ").Append(s); } return sb.ToString(); }
    static int SigCount(BattleContext ctx, EvtKind kind) { int n = 0; for (int i = 0; i < ctx.Signals.Count; i++) { var e = ctx.Signals[i]; if (e != null && e.Kind == kind) n++; } return n; }
    static int BoardCount(BattleContext ctx, int seat) { int n = 0; for (int s = 0; s < BoardSpec.Size; s++) if (ctx.Players[seat].Board[s] != null) n++; return n; }
    static int FindSlot(BattleContext ctx, int seat, UnitState u) { for (int s = 0; s < BoardSpec.Size; s++) if (ReferenceEquals(ctx.Players[seat].Board[s], u)) return s; return -1; }

    // ── 合成 truth DTO（不写 truth 文件；只给同一 handler/原语执行合成行）────────────────────────────────────────
    static CardAbilitiesTruth.CriteriaDto Ta30(int extraField = 0)
    {
        var c = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 30 };
        if (extraField == 1) c.friendlyUnits = 1; else if (extraField == 2) c.includeSelf = 1; else if (extraField == 3) c.maxTargets = 1;
        return c;
    }
    static CardAbilitiesTruth.LogicDto Synth(int ca, int pa = 0, int chance = 0)
    {
        return new CardAbilitiesTruth.LogicDto { chosenAbility = ca, playersAffected = pa, chanceOfHappening = chance, targetCriteria = Ta30() };
    }
    static CardDef SynthCaster(string id) { return new CardDef(id, id, "tactic", "", "common", "Test", 1, 0, 0, 0); }
    static string Dec(CardAbilitiesTruth.LogicDto lg, out string why) { return RuleCore.StructuredAtomRowComposerRecallDecodeForTest(lg, out why); }
    static string DecShape(CardAbilitiesTruth.LogicDto lg, string shape, out string why) { return RuleCore.StructuredAtomRowComposerRecallDecodeWithShapeForTest(lg, shape, out why); }
    static bool Acc(string dec, string why, params string[] needles)
    {
        if (dec == null || !dec.StartsWith("Accepted|", StringComparison.Ordinal)) return false;
        for (int i = 0; i < needles.Length; i++) if (dec.IndexOf(needles[i], StringComparison.Ordinal) < 0) return false;
        return true;
    }
    static bool Rej(string dec, string why, string needle) { return dec == "Rejected" && why != null && (needle == null || why.IndexOf(needle, StringComparison.Ordinal) >= 0); }
    static bool NotMine(string dec, string why, string needle) { return dec == "NotMine" && why != null && (needle == null || why.IndexOf(needle, StringComparison.Ordinal) >= 0); }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════════
    //  DATA：live truth 全量 census + 池内自然认领 exact16 不变 + 旧 owner 面不变
    // ══════════════════════════════════════════════════════════════════════════════════════════════════════
    static void SectionData(OwnerAssertReporter R)
    {
        ResetAll();
        R.Ok(_pool != null && _pool.Count >= 1142, "host.pool.loaded", "pool=" + (_pool == null ? -1 : _pool.Count));
        R.Ok(CardAbilitiesTruth.IsLoaded && CardAbilitiesTruth.Count >= 1351, "host.truth.loaded", "count=" + CardAbilitiesTruth.Count);

        // ① 池内自然认领（整卡）逐字核对：会话511 合并世界实测 16→20 卡（+SOR60 圣火[AddStats/AddStats/LineA.BuffMana]、+27a4b748…[LineA.Reanimate]、+SAU41[LineA.Reanimate]、+SAU49[LineA.Reanimate]）；Recall 仍 0 张整卡携带（本原子只加 Recall，不新增认领）。
        var infos = new List<string>(); int recallCarriers = 0;
        for (int i = 0; i < _pool.Count; i++)
        {
            var c = _pool[i]; if (c == null || string.IsNullOrEmpty(c.Id)) continue;
            if (!RuleCore.StructuredAtomOwnsRowComposerTacticForTest(c)) continue;
            var sn = RuleCore.StructuredAtomRowComposerSnapshotForTest(c);
            string ks = sn != null && sn.Length == 1 && sn[0].StepKinds != null ? string.Join("/", sn[0].StepKinds) : "?";
            infos.Add(c.Id + "[" + ks + "]");
            if (ks.IndexOf("LineA.Recall", StringComparison.Ordinal) >= 0) recallCarriers++;
        }
        infos.Sort(StringComparer.Ordinal);
        // 会话514 最小原位适配（最终合并实测，damage2b 卡闸只收单 ability 整卡后）：池内自然认领 50→55 卡（+SAU56/GOF99/ASH36/7c45a641…/UM62，见 B520 注释；8901e35c… 多 ability 让路旧路不在集内）；kinds 按 55 卡实测重算（原 50 卡逐字不变）。其中 ASH36[LineA.Recall/TacticCostChange.BuffEffectCost] 与隐藏 7c45a641…[LineA.Recall/TacticCostChange.BuffEffectCost] 两张现由 costchange 新帧 trigger0_tactic_costchange_bulk 整卡正当认领并携带 LineA.Recall ⇒ Recall 携带者 0→2（正例/真打出见 B561）；其余 53 张（含 damage2b 两张）不带 Recall。仍精确硬钉。
        string[] kinds = {
        "24fcaf45556573549b922c06cad3aa2c[LineA.Destroy/LineA.Stun]", "27a4b748a7bf358499f038aa09895ead[LineA.Reanimate]", "3e99603a7b7b2c54c8f1ad40250ee2ae[LineA.DrawExpanded/TacticCostChange.PrevFilteredCost]", "453b0e8f88e094a17866a6979f389ef5[TacticDamageBulk.Damage]",
        "461354d98aa5e3142afa4eb4922e5456[BuffOthers3.AddStats/BuffOthers3.AddStats]", "468db99b4b10d0745bab346df37d3fb2[TacticDamageBulk.Damage]", "508002f5d7ee54f4686aefa2e6adce41[BuffOthers3.AddStats/BuffOthers3.AddTrait]", "55b8e3d2040f86d4190ffb1a91abb5ed[BuffOthers3.AddTrait/BuffOthers3.AddStats]",
        "708c0306e73fd494eb0f718ddaeea48a[TacticDamageBulk.Damage]", "760bd3afde513774d96d6492f995fd37[LineA.FixedDamage/BuffOthers2.AddStats]", "7c45a641ec845994097d185af58715f6[LineA.Recall/TacticCostChange.BuffEffectCost]", "8425b809e9e64e24f9035f709f5aaee4[BuffOthers3.AddStats/BuffOthers3.AddTrait/BuffOthers3.AddStats]",
        "9c3562ffa183ede41b1626d9c9dc1e2f[LineA.SummonFixed]", "9e0eecf8cb9a8df49bf18cc5d9051109[BuffOthers2.AddStats/BuffOthers2.AddStats]", "9f4e1b7ea9f00da458c6a859a4e958c8[BuffOthers3.AddStats/BuffOthers3.AddTrait]", "9f75a6fe11922eb409ffbad4ecdeb405[BuffOthers2.AddStats/BuffOthers2.AddTrait]",
        "AM39[TacticDamageBulk.Damage]", "AM47[TacticUtility.ResetDuty/LineA.DrawExpanded]", "ASH36[LineA.Recall/TacticCostChange.BuffEffectCost]", "ASH39[AddTrait/LineA.Stun]",
        "ASH49[TacticDamageBulk.Damage]", "ASH50[Heal/AddTrait]", "ASH53[LineA.DrawExpanded]", "BL44[AddTrait/AddTrait]",
        "BL52[TacticDamageBulk.Damage]", "DA41[Heal/LineA.BuffMana]", "DA58[LineA.Destroy/LineA.BuffMana/LineA.BuffMana]", "DA59[LineA.BuffMana/LineA.BuffMana]",
        "EC37[LineA.FixedDamage/LineA.Draw]", "EC40[LineA.FixedDamage/EventCtx.FollowUpSchedule]", "GOF30[TacticDamageBulk.Damage/TacticDamageNext.StunDormant]", "GOF32[TacticDamageBulk.Damage]",
        "GOF35[BuffOthers2.AddTrait/BuffOthers2.AddStats]", "GOF36[BuffOthers3.AddTrait/BuffOthers3.AddTrait]", "GOF44[TacticDamageBulk.Damage]", "GOF53[TacticUtility.HandBuffCost]",
        "GOF99[TacticDamageBulk.Damage/LineA.RemoveTrait]", "GSC40[TacticDamageBulk.Damage]", "GSC59[TacticDamageNext.HandScaledDamage]", "SAU41[LineA.Reanimate]",
        "SAU43[AddTrait/LineA.RemoveTrait/LineA.RemoveTrait]", "SAU46[LineA.SummonFixed/LineA.SummonFixed/LineA.VfxOnly]", "SAU49[LineA.Reanimate]", "SAU56[LineA.Destroy/TacticDamageBulk.Damage]",
        "SAU58[TacticCostChange.BuffEffectCost/LineA.DrawExpanded]", "SOR46[AddTrait/AddTrait]", "SOR52[TacticDamageBulk.Damage]", "SOR58[LineA.DrawExpanded]",
        "SOR60[AddStats/AddStats/LineA.BuffMana]", "SOR61[TacticUtility.HandBuffCost]", "SOR75[AddTrait/Heal]", "TAU45[LineA.Stun/AddTrait]",
        "TL43[Heal/AddStats]", "TL45[AddTrait/AddStats]", "TL46[TacticDamageBulk.Damage]", "UM34[TacticDamageBulk.Damage]",
        "UM37[TacticDamageBulk.Damage]", "UM39[EventCtx.FollowUpSchedule]", "UM42[AddTrait/AddStats]", "UM54[AddStats/AddTrait]",
        "UM62[TacticCostChange.BuffEffectCost/LineA.DrawExpanded]", "a84a5b49f0ca9144585058db6987c2a0[TacticDamageBulk.Damage]", "b14d1db2b0730d649b3bec35af100363[BuffOthers3.AddTrait]", "b3dce3f10cc118541910156ec8da1d9b[LineA.DrawExpanded/TacticCostChange.BuffEffectCost]",
        "c4ff279078605aa42942c8dd16b77147[LineA.DrawExpanded]", "cbc9d98e39cc7fb4fa6f94c7e69bda18[LineA.CreateFixed/TacticCostChange.HandBuffCost]", "cc11838649ff68a40b7d5d2b9fccd2bc[BuffOthers2.AddStats/TacticUtility.ResetDuty]", "d3e99cb18b8cbba4081486f57f510f75[TacticDamageBulk.Damage]",
        "dcbd28525888ce54aaa93a47ba4de1e6[LineA.DrawExpanded]", "e3b5735d801fcbd49aa8d3975a5b0c31[LineA.FixedDamage/BuffOthers2.AddTrait]", "e3d67d86f73f7564eb0bf886ec848af6[LineA.FixedDamage/BuffOthers2.AddStats]", "e59ac9e46f4ea804784e954c3b820e77[LineA.SummonFixed/LineA.SummonFixed]",
        "e874c2bd84895e64694daa44bd5fd5c2[BuffOthers3.AddStats]", "ef596edae1828bd46bfc4348535a3acc[BuffOthers3.AddTrait/BuffOthers3.AddStats]", "f45dd53721b645b4ab45d334edb986af[TacticDamageBulk.Damage]", "f8260229254a09746af6d9ff7a9b0b54[BuffOthers2.AddStats/BuffOthers2.AddStats/LineA.CreateFixed]"
        };
        R.Ok(infos.Count == kinds.Length && string.Join(" ", infos.ToArray()) == string.Join(" ", kinds), "data.naturalClaimSet.exact58InS515MergeWorld.recallCarriedByASH36AndHidden7c45ViaCostChange", "n=" + infos.Count + " " + string.Join(" ", infos.ToArray()));
        // 会话514 最小原位适配：原「0 张整卡自然认领携带 LineA.Recall」已过时——costchange 新帧把既有 LineA.Recall 原子与 TacticCostChange.BuffEffectCost 组合，ASH36 Fire and Fade 与隐藏 7c45a641… Master of Manoeuvre 两张整卡正当认领且各带 1 个 LineA.Recall 步骤 ⇒ 恰 2 张，其余 54 张不得携带。仍精确硬钉。
        R.Ok(recallCarriers == 2, "data.liveTruth.exactlyTwoWholeCardNaturalClaimsCarryLineARecall.ASH36_7c45a641ViaCostChangeFrame", "carriers=" + recallCarriers);
        R.Ok(KnownBoundaryDrift2Moved(Now()), "data.poolScan.zeroCountersZeroDrift.oldCounters", KD(Now()));

        // ② 旧 owner 认领面逐字不变（D2a/D2b/事实 owner）；本原子注册不抢任何旧 lane。
        var d2b = RuleCore.StructuredChoiceDynSnapshotsForTest(); var d2bIds = new List<string>(); foreach (var s in d2b) if (s != null) d2bIds.Add(s.CardId);
        string d2bStr = string.Join(",", d2bIds.ToArray());
        R.Ok(d2b != null && d2b.Length == 6 && d2bStr == "EC48,GOF48,GSC52,SAU50,TL53,TL72", "data.d2b.oldOwnerStillExactly6Cards", "n=" + (d2b == null ? -1 : d2b.Length) + " " + d2bStr);
        var d2a = RuleCore.StructuredChoiceCa100SnapshotsForTest(); var d2aIds = new List<string>(); foreach (var s in d2a) if (s != null) d2aIds.Add(s.CardId);
        string d2aStr = string.Join(",", d2aIds.ToArray());
        R.Ok(d2a != null && d2a.Length == 5 && d2aStr == "EC52,GSC15,GSC27,GSC7,GSC70", "data.d2a.oldOwnerStillExactly5Cards", "n=" + (d2a == null ? -1 : d2a.Length) + " " + d2aStr);
        R.Ok(RuleCore.StructuredGsc45OwnsTacticForTest(Get("GSC45")) && RuleCore.StructuredTalentGrantOwnsForTest(Get("BL23")) && RuleCore.StructuredTalentGrantOwnsForTest(Get("BL36")), "data.oldFactOwners.gsc45AndTalentGrantStillOwn");
        // 会话514 最小原位适配：原「ASH36 未被自然认领」过时——ASH36 现由 costchange 新帧整卡正当认领（kinds=LineA.Recall/TacticCostChange.BuffEffectCost，1 条快照、零 Drift），隐藏同形 7c45a641… 同样已认领；TL45/SOR46 仍由原 v23 正文认领，GSC39/DA51 仍未认领（原位 7c45a641… 亦可作新认领正向钉）。
        var ash36Snap = Get(IdAsh36) == null ? null : RuleCore.StructuredAtomRowComposerSnapshotForTest(Get(IdAsh36));
        var masterSnap = Get(IdMaster) == null ? null : RuleCore.StructuredAtomRowComposerSnapshotForTest(Get(IdMaster));
        R.Ok(RuleCore.StructuredAtomOwnsRowComposerTacticForTest(Get("TL45")) && RuleCore.StructuredAtomOwnsRowComposerTacticForTest(Get("SOR46")) && RuleCore.StructuredAtomOwnsRowComposerTacticForTest(Get(IdAsh36)) && RuleCore.StructuredAtomOwnsRowComposerTacticForTest(Get(IdMaster)) && ash36Snap != null && ash36Snap.Length == 1 && string.Join("/", ash36Snap[0].StepKinds) == "LineA.Recall/TacticCostChange.BuffEffectCost" && masterSnap != null && masterSnap.Length == 1 && string.Join("/", masterSnap[0].StepKinds) == "LineA.Recall/TacticCostChange.BuffEffectCost" && !RuleCore.StructuredAtomOwnsRowComposerTacticForTest(Get(IdGsc39)) && !RuleCore.StructuredAtomOwnsRowComposerTacticForTest(Get(IdDash75)), "data.recallCandidates.newOwnerSplit.TL45_SOR46StillV23.ASH36_7c45NowOwnedByS514CostChangeFrame.GSC39_DA51StillUnclaimed");
        R.Ok(KnownBoundaryDrift2Moved(Now()), "data.oldOwnerChecks.zeroCountersZeroDrift", KD(Now()));

        // ③ 全 truth（1351 张）逐 recall 行只读解码枚举：abilities + activeAbility + alternativeAbility 共 22 行 / 21 卡。
        var fi = typeof(CardAbilitiesTruth).GetField("_byId", BindingFlags.NonPublic | BindingFlags.Static);
        var map = fi != null ? fi.GetValue(null) as IDictionary : null;
        int allTc = 0, rows = 0, acc = 0, nm = 0, rej = 0, other = 0;
        var accKeys = new List<string>(); var nmKeys = new List<string>(); var seenCards = new HashSet<string>();
        if (map != null)
        {
            foreach (DictionaryEntry e in map)
            {
                var c = e.Value as CardAbilitiesTruth.CardDto; if (c == null) continue; allTc++;
                if (c.abilities != null) for (int ai = 0; ai < c.abilities.Length; ai++) { var ab = c.abilities[ai]; if (ab == null || ab.logic == null) continue; for (int li = 0; li < ab.logic.Length; li++) { var lg = ab.logic[li]; if (lg == null || !RuleCore.LineARecallIsChosenAbility(lg.chosenAbility)) continue; rows++; seenCards.Add(c.id); string why; string dd = Dec(lg, out why); string key = c.id + "(" + ai + "," + li + ")#" + lg.chosenAbility; if (dd.StartsWith("Accepted|", StringComparison.Ordinal)) { acc++; accKeys.Add(key); } else if (dd == "Rejected") { rej++; } else if (dd == "NotMine") { nm++; nmKeys.Add(key); } else other++; } }
                foreach (var pair in new[] { new KeyValuePair<string, CardAbilitiesTruth.ActiveAbilityDto>("active", c.activeAbility), new KeyValuePair<string, CardAbilitiesTruth.ActiveAbilityDto>("alt", c.alternativeAbility) })
                { var ab = pair.Value; if (ab == null || ab.logic == null) continue; for (int li = 0; li < ab.logic.Length; li++) { var lg = ab.logic[li]; if (lg == null || !RuleCore.LineARecallIsChosenAbility(lg.chosenAbility)) continue; rows++; seenCards.Add(c.id); string why; string dd = Dec(lg, out why); string key = c.id + "(" + pair.Key + "," + li + ")#" + lg.chosenAbility; if (dd.StartsWith("Accepted|", StringComparison.Ordinal)) { acc++; accKeys.Add(key); } else if (dd == "Rejected") { rej++; } else if (dd == "NotMine") { nm++; nmKeys.Add(key); } else other++; } }
            }
        }
        R.Ok(map != null && allTc == 1351, "truth.all.cards1351", "byId=" + (map != null) + " n=" + allTc);
        R.Ok(rows == 22 && seenCards.Count == 21, "truth.all.recallFamily.rows22.cards21", "rows=" + rows + " cards=" + seenCards.Count);
        R.Ok(acc == 8 && rej == 0 && nm == 14 && other == 0, "truth.all.ta30ChosenAccepted8Rows.notMine14Rows.rejected0", "acc=" + acc + " rej=" + rej + " nm=" + nm + " other=" + other);
        string[] accExpect = { IdMaster + "(0,0)#140", IdAsh36 + "(0,0)#140", IdDash75 + "(0,0)#301", IdGsc39 + "(0,0)#140", IdTau68 + "(0,0)#140", IdUm110 + "(0,0)#140", IdFB2 + "(0,0)#140", IdFB3 + "(0,0)#140" };
        accKeys.Sort(StringComparer.Ordinal); Array.Sort(accExpect, StringComparer.Ordinal);
        R.Ok(string.Join(" ", accKeys.ToArray()) == string.Join(" ", accExpect), "truth.all.acceptedExactRows.pureTa30Recalls", string.Join(" ", accKeys.ToArray()));
        R.Ok(nmKeys.Count == 14 && !accKeys.Contains(IdAsh13 + "(0,0)#140") && !accKeys.Contains(IdTl16 + "(0,0)#300") && !accKeys.Contains(IdSau39 + "(0,0)#140") && !accKeys.Contains(IdUm61 + "(0,0)#300") && !accKeys.Contains(IdAsh82 + "(0,0)#300") && !accKeys.Contains(IdDau75 + "(active,0)#300") && !accKeys.Contains(IdSeer + "(0,0)#300") && !accKeys.Contains(IdGrace + "(0,0)#140"), "truth.all.nonTa30DomainRowsNotClaimed(ta20/ta10/ta50/ta60/extraFilters)");
        R.Ok(KnownBoundaryDrift2Moved(Now()), "truth.all.scan.readonlyZeroCountersZeroDrift", KD(Now()));

        // ④ 池内候选卡逐张帧诊断（为什么 Δ0）：无一张被 v23 自然认领；根因逐条钉住。
        string d;
        // 会话514 最小原位适配（仅只读诊断读数）：costchange 注册的全局行原子 TacticCostChange.BuffEffectCost 让内置 trigger0_tactic 帧的 TryDecodeTruth 现能把 ASH36 两行都解出（row0 LineA.Recall/ta30_chosen、row1 TacticCostChange.BuffEffectCost/ta30_chosen），旧「row1 chosenAbility=30 不支持」的 decodeFail 不再出现；自然认领因新帧 Order=-20 先行归 trigger0_tactic_costchange_bulk（正例见 B561），非回归。仍精确钉住两行 kinds/目标形。
        d = RuleCore.StructuredAtomRowComposerRecallFrameDiagForTest(Get(IdAsh36)); R.Ok(d == "ok: LineA.Recall/ta30_chosen TacticCostChange.BuffEffectCost/ta30_chosen", "diag.ASH36.FireAndFade.oldBuiltinFrameDecodeNowOkWithRegisteredCostChangeAtom.naturalOwnerIsCostChangeFrame", d);
        d = RuleCore.StructuredAtomRowComposerRecallFrameDiagForTest(Get(IdGsc39)); R.Ok(d.StartsWith("decodeFail: logic[1] chosenAbility=30", StringComparison.Ordinal), "diag.GSC39.LyingInWait.siblingCostRowUnsupported", d);
        d = RuleCore.StructuredAtomRowComposerRecallFrameDiagForTest(Get(IdMaster)); R.Ok(d.IndexOf("cardTraits", StringComparison.Ordinal) >= 0, "diag.MasterOfManoeuvre.ephemeralTraitRejectedAtCardGate(beforeRows)", d);
        d = RuleCore.StructuredAtomRowComposerRecallFrameDiagForTest(Get(IdUm110)); R.Ok(d.IndexOf("cardTraits", StringComparison.Ordinal) >= 0, "diag.UM110.FallBack.oathTraitRejectedAtCardGate(also2abilities)", d);
        d = RuleCore.StructuredAtomRowComposerRecallFrameDiagForTest(Get(IdDash75)); R.Ok(d.IndexOf("maxTargets=1", StringComparison.Ordinal) >= 0 || d.IndexOf("abilities", StringComparison.Ordinal) >= 0, "diag.DA51.CovertOperation.cardMaxTargets1Or2AbilitiesRejected", d);
        d = RuleCore.StructuredAtomRowComposerRecallFrameDiagForTest(Get(IdSeer)); R.Ok(d.IndexOf("maxTargets=1", StringComparison.Ordinal) >= 0 || d.IndexOf("cardTraits", StringComparison.Ordinal) >= 0, "diag.PathOfTheSeer.maxTargetsOrEphemeralRejected", d);
        d = RuleCore.StructuredAtomRowComposerRecallFrameDiagForTest(Get(IdSau39)); R.Ok(d.IndexOf("maxTargets=1", StringComparison.Ordinal) >= 0 || d.IndexOf("logic 行数<2", StringComparison.Ordinal) >= 0, "diag.SAU39.cemeteryChoiceRejected", d);
        d = RuleCore.StructuredAtomRowComposerRecallFrameDiagForTest(Get(IdUm61)); R.Ok(d.IndexOf("maxTargets=1", StringComparison.Ordinal) >= 0, "diag.UM61.maxTargets1Rejected", d);
        foreach (string id in new[] { IdAsh13, IdTau68, IdAsh82, IdTl16, IdGof80, IdGof2, IdSor66, IdUm97, IdDau75 })
        { d = RuleCore.StructuredAtomRowComposerRecallFrameDiagForTest(Get(id)); R.Ok(d.StartsWith("decodeFail: cardType=", StringComparison.Ordinal), "diag." + id + ".notTactic20RejectedAtCardTypeGate", d); }
        R.Ok(KnownBoundaryDrift2Moved(Now()), "diag.frames.zeroCountersZeroDrift", KD(Now()));
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════════
    //  DECODE_SYNTH：合成 DTO 正例 / 休眠残键 / 越形 Rejected / 目标域 NotMine / 外来 adapter 形状 NotMine
    // ══════════════════════════════════════════════════════════════════════════════════════════════════════
    static void SectionDecodeSynth(OwnerAssertReporter R)
    {
        ResetAll();
        string w, d;
        // ① 四 ca 基础正例（纯 ta30；pa=0；全中性）。
        d = Dec(Synth(140), out w); R.Ok(d == "Accepted|ca=140;verb=recallToOwnerHand;dest=hand;pa=0;chance=0;dormantDamage=0;dormantHeal=0;dormantHandBuff=0;dormantManaBuff=0;dormantBuffType=0", "decode.ca140.ta30.pure.acceptedHand", d + " | " + w);
        d = Dec(Synth(150), out w); R.Ok(d == "Accepted|ca=150;verb=recallToCasterHand;dest=hand;pa=0;chance=0;dormantDamage=0;dormantHeal=0;dormantHandBuff=0;dormantManaBuff=0;dormantBuffType=0", "decode.ca150.ta30.pure.acceptedHand", d + " | " + w);
        d = Dec(Synth(300), out w); R.Ok(d == "Accepted|ca=300;verb=recallToDeck;dest=deck;pa=0;chance=0;dormantDamage=0;dormantHeal=0;dormantHandBuff=0;dormantManaBuff=0;dormantBuffType=0", "decode.ca300.ta30.pure.acceptedDeck", d + " | " + w);
        d = Dec(Synth(301), out w); R.Ok(d == "Accepted|ca=301;verb=recallToDeckToTop;dest=decktop;pa=0;chance=0;dormantDamage=0;dormantHeal=0;dormantHandBuff=0;dormantManaBuff=0;dormantBuffType=0", "decode.ca301.ta30.pure.acceptedDeckTop", d + " | " + w);
        // ② pa 现池三档 {0,10,20} 只作休眠放行；chance 100 必中放行。
        d = Dec(Synth(140, 10), out w); R.Ok(Acc(d, w, "ca=140;", "dest=hand;pa=10;chance=0;"), "decode.ca140.pa10.dormantAccepted", d);
        d = Dec(Synth(150, 10), out w); R.Ok(Acc(d, w, "ca=150;", "dest=hand;pa=10;chance=0;"), "decode.ca150.pa10.dormantAccepted(SOR66shape)", d);
        d = Dec(Synth(300, 20), out w); R.Ok(Acc(d, w, "ca=300;", "dest=deck;pa=20;chance=0;"), "decode.ca300.pa20.dormantAccepted(ASH82shape)", d);
        d = Dec(Synth(301, 20), out w); R.Ok(Acc(d, w, "ca=301;", "dest=decktop;pa=20;chance=0;"), "decode.ca301.pa20.dormantAccepted(DA51ab1shape)", d);
        d = Dec(Synth(140, 10, 100), out w); R.Ok(Acc(d, w, "ca=140;", "pa=10;chance=100;"), "decode.ca140.chance100.certainAccepted", d);
        // ③ 休眠残键封闭形：只入闸/只读，⛔ 不施加（payload 仅诊断值）。
        var lh = Synth(150); lh.heal = new CardAbilitiesTruth.HealDto { minValue = 2, maxValue = 2, valueOptions = 0 };
        d = Dec(lh, out w); R.Ok(Acc(d, w, "ca=150;", "dormantHeal=2;"), "decode.dormant.healFixed2.vo0.acceptedReadonly", d + " | " + w);
        var lb1 = Synth(140); lb1.buff = new CardAbilitiesTruth.BuffDto { buffType = 1, meleeAttackChange = 1, rangeAttackChange = 1 };
        d = Dec(lb1, out w); R.Ok(Acc(d, w, "ca=140;", "dormantBuffType=1"), "decode.dormant.buffBt1AddStats.acceptedReadonly(GOF2shape)", d + " | " + w);
        var lb3 = Synth(300); lb3.buff = new CardAbilitiesTruth.BuffDto { buffType = 3, trait = 310, untilEndOfTurn = 1 };
        d = Dec(lb3, out w); R.Ok(Acc(d, w, "ca=300;", "dormantBuffType=3"), "decode.dormant.buffBt3AddTraitEot.acceptedReadonly", d + " | " + w);
        var ld = Synth(140); ld.damage = new CardAbilitiesTruth.DamageDto { minDamage = 1, maxDamage = 1, damageType = 0, valueOptions = 0 };
        d = Dec(ld, out w); R.Ok(Acc(d, w, "dormantDamage=1;"), "decode.dormant.damageFixed1NormalVo0.acceptedReadonly", d + " | " + w);
        var lm = Synth(140); lm.manaBuff = new CardAbilitiesTruth.ManaBuffDto { manaAmount = 1, friendlyPlayer = 1, refillMana = 1 };
        d = Dec(lm, out w); R.Ok(Acc(d, w, "dormantManaBuff=1;"), "decode.dormant.manaBuffCanonicalShape.acceptedReadonly", d + " | " + w);
        var lhb = Synth(140); lhb.handBuff = new CardAbilitiesTruth.HandBuffDto { playersAffected = 0, limitedUses = 1, numberOfUses = 1, cardEffect = new CardAbilitiesTruth.BuffDto { buffType = 2, untilEndOfTurn = 1, costChange = -1 }, targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 50, friendlyUnits = 1, includeMinions = 1, includeSpells = 1 } };
        d = Dec(lhb, out w); R.Ok(Acc(d, w, "dormantHandBuff=1;"), "decode.dormant.handBuffCanonicalResidual.acceptedReadonly", d + " | " + w);
        // ④ 修饰越形 → Rejected（整卡回落，零计数）。
        var lg = Synth(140, 5); d = Dec(lg, out w); R.Ok(Rej(d, w, "playersAffected=5"), "decode.rej.pa5OutOfClosedSet", d + " | " + w);
        lg = Synth(140); lg.furtherMultiplier = 1; d = Dec(lg, out w); R.Ok(Rej(d, w, "furtherMultiplier=1"), "decode.rej.furtherMultiplier1NotReadByRecall", d + " | " + w);
        lg = Synth(140); lg.furtherMultiplier = -1; d = Dec(lg, out w); R.Ok(Rej(d, w, "furtherMultiplier=-1"), "decode.rej.furtherMultiplierNeg1", d + " | " + w);
        lg = Synth(140, 0, 50); d = Dec(lg, out w); R.Ok(Rej(d, w, "chanceOfHappening=50"), "decode.rej.chance50RandomRollUnmapped", d + " | " + w);
        lg = Synth(140); lg.checkIfCasterInPlay = 1; d = Dec(lg, out w); R.Ok(Rej(d, w, "checkIfCasterInPlay=1"), "decode.rej.checkIfCasterInPlay1Unmodeled", d + " | " + w);
        lg = Synth(140); lg.multiplier = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10 }; d = Dec(lg, out w); R.Ok(Rej(d, w, "multiplier 非中性"), "decode.rej.multiplierTa10Dynamic", d + " | " + w);
        lg = Synth(300); lg.summon = new CardAbilitiesTruth.SummonDto { unitsToSummon = new[] { "X" } }; d = Dec(lg, out w); R.Ok(Rej(d, w, "summon 非中性"), "decode.rej.summonNonNeutralNotReadByRecall", d + " | " + w);
        lg = Synth(300); lg.damage = new CardAbilitiesTruth.DamageDto { minDamage = 2, maxDamage = 4, damageType = 5, valueOptions = 90 }; d = Dec(lg, out w); R.Ok(Rej(d, w, "休眠 damage"), "decode.rej.dormantDamageRandomInterval", d + " | " + w);
        lg = Synth(140); lg.damage = new CardAbilitiesTruth.DamageDto { minDamage = 2, maxDamage = 4, damageType = 0, valueOptions = 0 }; d = Dec(lg, out w); R.Ok(Rej(d, w, "休眠 damage"), "decode.rej.dormantDamageIntervalNormal", d + " | " + w);
        lg = Synth(150); lg.heal = new CardAbilitiesTruth.HealDto { minValue = 1, maxValue = 3, valueOptions = 0 }; d = Dec(lg, out w); R.Ok(Rej(d, w, "休眠 heal"), "decode.rej.dormantHealInterval", d + " | " + w);
        lg = Synth(140); lg.handBuff = new CardAbilitiesTruth.HandBuffDto { playersAffected = 10, targetCriteria = Ta30() }; d = Dec(lg, out w); R.Ok(Rej(d, w, "休眠 handBuff"), "decode.rej.dormantHandBuffOutOfCanonicalShape", d + " | " + w);
        lg = Synth(140); lg.manaBuff = new CardAbilitiesTruth.ManaBuffDto { manaAmount = 2, friendlyPlayer = 1, refillMana = 1 }; d = Dec(lg, out w); R.Ok(Rej(d, w, "休眠 manaBuff"), "decode.rej.dormantManaBuffOutOfCanonicalShape", d + " | " + w);
        lg = Synth(140); lg.buff = new CardAbilitiesTruth.BuffDto { buffType = 2, costChange = -2 }; d = Dec(lg, out w); R.Ok(Rej(d, w, "休眠 buff"), "decode.rej.dormantBuffBt2CostChangeNotReadByRecall", d + " | " + w);
        // ⑤ 目标域 NotMine：非纯 ta30 的 recall 行不归本原子（整卡交旧 owner / 留分诊），不 Rejected。
        int[] tas = { 20, 10, 50, 60, 70, 90, 110, 120, 130, 180 };
        foreach (int ta in tas) { var l = Synth(140); l.targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = ta }; d = Dec(l, out w); R.Ok(NotMine(d, w, "非纯 ta30"), "decode.notMine.targetDomainTa" + ta + ".notOurs", d + " | " + w); }
        lg = Synth(140); lg.targetCriteria = Ta30(1); d = Dec(lg, out w); R.Ok(NotMine(d, w, "非纯 ta30"), "decode.notMine.ta30PlusFriendlyUnits1.notPure", d + " | " + w);
        lg = Synth(140); lg.targetCriteria = Ta30(2); d = Dec(lg, out w); R.Ok(NotMine(d, w, "非纯 ta30"), "decode.notMine.ta30PlusIncludeSelf1.notPure", d + " | " + w);
        lg = Synth(140); lg.targetCriteria = Ta30(3); d = Dec(lg, out w); R.Ok(NotMine(d, w, "非纯 ta30"), "decode.notMine.ta30PlusMaxTargets1.notPure", d + " | " + w);
        lg = Synth(301); lg.targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, enemyUnits = 1, includeMinions = 1, maxTargets = 1 }; d = Dec(lg, out w); R.Ok(NotMine(d, w, "非纯 ta30"), "decode.notMine.DA51ab1Shape.ta10Filtered.notOurs", d + " | " + w);
        lg = Synth(300); lg.targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 50, friendlyUnits = 1, includeMinions = 1, includeSpells = 1, maxTargets = 1, selectFromChooseResolution = 1 }; d = Dec(lg, out w); R.Ok(NotMine(d, w, "非纯 ta30"), "decode.notMine.handFilteredChoiceShape.notOurs", d + " | " + w);
        lg = Synth(140); lg.targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 60, friendlyUnits = 1, includeMinions = 1, maxTargets = 1, selectFromChooseResolution = 1 }; d = Dec(lg, out w); R.Ok(NotMine(d, w, "非纯 ta30"), "decode.notMine.cemeteryChoiceShape.notOurs", d + " | " + w);
        // ⑥ 非 recall 族 → NotMine；logic=null → NotMine。
        foreach (int ca in new[] { 0, 10, 20, 30, 40, 60, 100, 110, 130, 139, 141, 149, 151, 299, 302, 360, 430 })
        { lg = Synth(ca); d = Dec(lg, out w); R.Ok(NotMine(d, w, "非 recall 族"), "decode.notMine.ca" + ca + ".notRecallFamily", d + " | " + w); }
        d = Dec(null, out w); R.Ok(d == "NotMine" && w != null, "decode.notMine.lgNull", d + " | " + w);
        // ⑦ 外来已注册 adapter 形状 → NotMine（不抢别的目标域）；同一行给 ta30_chosen → Accepted。
        foreach (string shape in new[] { "ta10_allfiltered_clean", "ta20_ca40_self", "ta120_friendly_hero", "ta90_target_if_meets_criteria", "ta110_adjacent_to_chosen", "ta10_enemy_random_crop", "linea_ca0_draw_any", "linea_ca60_mana", "linea_ca100_create_fixed", "linea_ta20_self" })
        { lg = Synth(301); d = DecShape(lg, shape, out w); R.Ok(d == "NotMine" && w != null && w.IndexOf("只收内置 ta30_chosen", StringComparison.Ordinal) >= 0, "decode.foreignAdapterShape." + shape + ".notMine", d + " | " + w); }
        d = DecShape(Synth(140), "ta30_chosen", out w); R.Ok(Acc(d, w, "ca=140;", "dest=hand;"), "decode.withShape.ta30Chosen.accepted", d + " | " + w);
        d = DecShape(Synth(140), "ta30_chosen", out w); lg = Synth(140); lg.chanceOfHappening = 50; d = DecShape(lg, "ta30_chosen", out w); R.Ok(Rej(d, w, "LineA.Recall chanceOfHappening=50"), "decode.withShape.ta30Chosen.badModifierRejectedWithPrefix", d + " | " + w);
        R.Ok(NothingMoved(Now()), "decode.all.zeroCountersZeroDrift", KD(Now()));
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════════
    //  EXEC_TRUTH：真 live truth 行经 ForTest 直调同一 handler.ExecuteRow（真实 ta30 行；仅本原子计数变动）
    // ══════════════════════════════════════════════════════════════════════════════════════════════════════
    static void SectionExecTruth(OwnerAssertReporter R)
    {
        // ① ASH36 Fire and Fade row(0,0) ca140 ta30：点定友方 → 其属主手牌（同实例；0 RNG；无新实例；无死亡信号；Return 信号 1）。
        ResetAll(); var card = Get(IdAsh36); var ctx = Ctx(SeedBase + 10); var p0 = ctx.Players[0]; var p1 = ctx.Players[1];
        if (card == null) { R.Ok(false, "exec.ASH36.fixture", "missing"); return; }
        var ally = Place(ctx, 0, 1, Troop("B545_ASH36_ALLY", 2, 6, 1)); if (ally == null) { R.Ok(false, "exec.ASH36.place", "place failed"); return; }
        ally.Health = 4; ally.AddKeyword("stun", 1); var keep0 = Snap(p0.Hand); var keep1 = Snap(p1.Hand); var inst = ally.Instance;
        int instCount0 = ctx.InstanceCount, ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, board0 = BoardCount(ctx, 0); Kit k0 = Now(); string why;
        int fired = RuleCore.StructuredAtomRowComposerRecallExecuteTruthRowForTest(ctx, 0, card, 0, 0, ally, out why); Kit k1 = Now();
        R.Ok(fired == 1 && why == null, "exec.ASH36.truthRow0.fired1", "fired=" + fired + " why=" + why + " " + Tail(ctx, ev0, 4));
        R.Ok(p0.Hand.Count == 1 && ReferenceEquals(p0.Hand[0], inst) && ReferenceEquals(inst, ally.Instance), "exec.ASH36.allySameInstanceNowInOwnerHand(noNewInstance)", "hand=" + Names(p0.Hand) + " instCount=" + instCount0 + "->" + ctx.InstanceCount);
        R.Ok(FindSlot(ctx, 0, ally) < 0 && ctx.Players[0].Board[1] == null && BoardCount(ctx, 0) == board0 - 1, "exec.ASH36.removedFromBoardSlot1.boardCount-1", "slot=" + FindSlot(ctx, 0, ally) + " board=" + board0 + "->" + BoardCount(ctx, 0));
        R.Ok(!ally.Has("stun") && ally.Health == inst.Card.Health && ctx.InstanceCount == instCount0 && SameRefs(p1.Hand, keep1) && p0.Discard.Count == 0 && p1.Discard.Count == 0, "exec.ASH36.resetToHandClearsStun.restoresBaseFigures.noNewInstance.noDiscard", "stun=" + ally.Has("stun") + " hp=" + ally.Health + "/" + inst.Card.Health);
        R.Ok(ctx.RandomNumbersIndex == ri0 && SigCount(ctx, EvtKind.Return) == 1 && SigCount(ctx, EvtKind.Death) == 0, "exec.ASH36.zeroRng.oneReturnSignal.zeroDeathSignal", "rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " ret=" + SigCount(ctx, EvtKind.Return) + " death=" + SigCount(ctx, EvtKind.Death));
        R.Ok(OwnDelta(k0, k1, 1, 1, 1, 0, 0, 0, 0, 0) && KernelSame(k0, k1) && OthersSame(k0, k1) && OldCreateSame(k0, k1), "exec.ASH36.counters.ownRows1Targets1HandLanded1.kernelOldZero", KD(k1));
        R.Ok(LogCount(ctx, "ca140 recallToOwnerHand（LineA.Recall") == 1 && LogCount(ctx, "LineA.Recall") >= 1, "exec.ASH36.log.oneLineARecallSummary", "n=" + LogCount(ctx, "LineA.Recall") + Tail(ctx, ev0, 6));

        // ② 同真行点定敌方单位（座位1）→ 回 **目标属主** 座位1 手牌（不是施放方）；施放方手不动；0 RNG。
        ResetAll(); ctx = Ctx(SeedBase + 11); p0 = ctx.Players[0]; p1 = ctx.Players[1];
        var foe = Place(ctx, 1, 1, Troop("B545_ASH36_FOE", 3, 5, 0)); if (foe == null) { R.Ok(false, "exec.ASH36.foePlace", "place failed"); return; }
        var foeInst = foe.Instance; keep0 = Snap(p0.Hand); ri0 = ctx.RandomNumbersIndex; k0 = Now(); ev0 = ctx.Events.Count;
        fired = RuleCore.StructuredAtomRowComposerRecallExecuteTruthRowForTest(ctx, 0, card, 0, 0, foe, out why); k1 = Now();
        R.Ok(fired == 1 && why == null && p1.Hand.Count == 1 && ReferenceEquals(p1.Hand[0], foeInst) && p0.Hand.Count == 0 && SameRefs(p0.Hand, keep0), "exec.ASH36.enemyTargetGoesToItsOwnOwnerHandSeat1.notCaster", "fired=" + fired + " p0H=" + Names(p0.Hand) + " p1H=" + Names(p1.Hand));
        R.Ok(FindSlot(ctx, 1, foe) < 0 && p1.Board[1] == null && p0.Board[1] == null && ctx.RandomNumbersIndex == ri0 && OwnDelta(k0, k1, 1, 1, 1, 0, 0, 0, 0, 0) && KernelSame(k0, k1) && OthersSame(k0, k1), "exec.ASH36.enemyTarget.removed.zeroRng.ownCountersOnly", KD(k1));

        // ③ DA51 Covert Operation 真 truth ab0.lg0 ca301 ta30 pa=10 → 目标属主牌库顶；非空牌库必吃 1 格随机（ca301 落顶仍掷）；原序保留。
        ResetAll(); var da51 = Get(IdDash75); ctx = Ctx(SeedBase + 12); p0 = ctx.Players[0]; p1 = ctx.Players[1];
        if (da51 == null) { R.Ok(false, "exec.DA51.fixture", "missing"); return; }
        ally = Place(ctx, 0, 2, Troop("B545_DA51_ALLY", 2, 6, 1)); if (ally == null) { R.Ok(false, "exec.DA51.place", "place failed"); return; }
        var deckSnap = Snap(p0.Deck); int nDeck = p0.Deck.Count; inst = ally.Instance; ri0 = ctx.RandomNumbersIndex; k0 = Now(); ev0 = ctx.Events.Count;
        int rollPre = ctx.RandomNumbers[ri0 % ctx.RandomNumbers.Length] % (nDeck + 1);
        fired = RuleCore.StructuredAtomRowComposerRecallExecuteTruthRowForTest(ctx, 0, da51, 0, 0, ally, out why); k1 = Now();
        R.Ok(fired == 1 && why == null && p0.Deck.Count == nDeck + 1 && ReferenceEquals(p0.Deck[nDeck], inst), "exec.DA51.truthAb0.ca301Top.pa10.dormant.allyInstanceAtEngineDeckTop", "fired=" + fired + " why=" + why + " deckN=" + p0.Deck.Count + " idx=" + IndexOfRef(p0.Deck, inst));
        R.Ok(ctx.RandomNumbersIndex - ri0 == 1, "exec.DA51.ca301DeckTopStillConsumesOneRollEvenThoughTop(rollIgnored)", "rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " discardedRoll=" + rollPre);
        bool prefixKept = true; for (int i = 0; i < nDeck; i++) if (!ReferenceEquals(p0.Deck[i], deckSnap[i])) prefixKept = false;
        R.Ok(prefixKept && p0.Hand.Count == 0 && p1.Deck.Count == 26 && p1.Hand.Count == 0 && p0.Discard.Count == 0 && SigCount(ctx, EvtKind.Return) == 1 && SigCount(ctx, EvtKind.Death) == 0 && FindSlot(ctx, 0, ally) < 0, "exec.DA51.deckOrderPreservedTop=last.handAndEnemyDeckUntouched.returnNotDeath", "prefix=" + prefixKept + " p0H=" + Names(p0.Hand) + " ret=" + SigCount(ctx, EvtKind.Return) + " death=" + SigCount(ctx, EvtKind.Death));
        R.Ok(OwnDelta(k0, k1, 1, 1, 0, 0, 0, 1, 1, 0) && KernelSame(k0, k1) && OthersSame(k0, k1) && OldCreateSame(k0, k1), "exec.DA51.counters.ownRows1Targets1DeckTop1DeckRolls1.kernelOldZero", KD(k1));
        R.Ok(LogCount(ctx, "ca301 recallToDeckToTop（LineA.Recall") == 1, "exec.DA51.log.oneRecallSummary", "n=" + LogCount(ctx, "LineA.Recall") + Tail(ctx, ev0, 5));

        // ④ DA51 ab1.lg0 ca301 ta10 筛选 → 非本原子（why=非纯 ta30），fired0 零计数零状态（交旧 owner / 分诊）。
        ResetAll(); ctx = Ctx(SeedBase + 13); p0 = ctx.Players[0]; ally = Place(ctx, 0, 1, Troop("B545_DA51_AB1_ALLY", 2, 6, 1)); int deckN0 = p0.Deck.Count; ri0 = ctx.RandomNumbersIndex; k0 = Now();
        fired = RuleCore.StructuredAtomRowComposerRecallExecuteTruthRowForTest(ctx, 0, da51, 1, 0, ally, out why); k1 = Now();
        R.Ok(fired == 0 && why != null && why.IndexOf("非纯 ta30", StringComparison.Ordinal) >= 0 && p0.Deck.Count == deckN0 && FindSlot(ctx, 0, ally) == 1 && ctx.RandomNumbersIndex == ri0 && OwnDelta(k0, k1, 0, 0, 0, 0, 0, 0, 0, 0) && NothingMoved(k1), "exec.DA51.ab1.ta10FilteredRowNotMine.zeroCountersZeroStateZeroRng", "fired=" + fired + " why=" + why + " " + KD(k1));

        // ⑤ GSC39 / TAU68 / UM110 / Master of Manoeuvre 真 ta30 ca140 行逐一可作行原子：各自 fired1 回属主手。
        foreach (string id in new[] { IdGsc39, IdTau68, IdUm110, IdMaster })
        {
            ResetAll(); var c2 = Get(id); if (c2 == null) { R.Ok(false, "exec." + id + ".fixture", "missing"); continue; }
            ctx = Ctx(SeedBase + 14 + id.Length); p0 = ctx.Players[0]; ally = Place(ctx, 0, 1, Troop("B545_" + id + "_ALLY", 2, 6, 1)); inst = ally.Instance; ri0 = ctx.RandomNumbersIndex; k0 = Now();
            fired = RuleCore.StructuredAtomRowComposerRecallExecuteTruthRowForTest(ctx, 0, c2, 0, 0, ally, out why); k1 = Now();
            R.Ok(fired == 1 && why == null && p0.Hand.Count == 1 && ReferenceEquals(p0.Hand[0], inst) && FindSlot(ctx, 0, ally) < 0 && ctx.RandomNumbersIndex == ri0 && OwnDelta(k0, k1, 1, 1, 1, 0, 0, 0, 0, 0) && KernelSame(k0, k1) && OthersSame(k0, k1), "exec." + id + ".truthCa140Ta30Row.fired1SameInstanceToHand.zeroRng.ownCounterOnly", "fired=" + fired + " why=" + why + " hand=" + Names(p0.Hand) + " " + KD(k1));
        }

        // ⑥ 真 truth 非 ta30 域行（ASH13 ta20 旧 owner / TL16 ca300 ta20 / SAU39 ta60 / ASH82 ca300 ta50 / GOF80 ca150 ta20）→ 本 handler NotMine fired0，零计数零状态零 RNG（旧 owner 面不动）。
        ResetAll(); ctx = Ctx(SeedBase + 30); p0 = ctx.Players[0]; ally = Place(ctx, 0, 1, Troop("B545_NOTMINE_ALLY", 2, 6, 1)); k0 = Now(); ri0 = ctx.RandomNumbersIndex; int dcnt = p0.Deck.Count;
        string[][] nm = { new[] { IdAsh13, "0", "0" }, new[] { IdTl16, "0", "0" }, new[] { IdSau39, "0", "0" }, new[] { IdAsh82, "0", "0" }, new[] { IdGof80, "1", "0" } };
        foreach (var t3 in nm)
        {
            var cc = Get(t3[0]); if (cc == null) { R.Ok(false, "exec.notMine." + t3[0] + ".fixture", "missing"); continue; }
            fired = RuleCore.StructuredAtomRowComposerRecallExecuteTruthRowForTest(ctx, 0, cc, int.Parse(t3[1]), int.Parse(t3[2]), ally, out why);
            R.Ok(fired == 0 && why != null && why.IndexOf("非纯 ta30", StringComparison.Ordinal) >= 0, "exec.notMine." + t3[0] + ".row(" + t3[1] + "," + t3[2] + ").nonTa30DomainReturns0", "fired=" + fired + " why=" + why);
        }
        // 非 recall 族真行：ASH36 row(1,0) ca30 → 非本族。
        fired = RuleCore.StructuredAtomRowComposerRecallExecuteTruthRowForTest(ctx, 0, card, 0, 1, ally, out why);
        R.Ok(fired == 0 && why != null && why.IndexOf("非 recall 族", StringComparison.Ordinal) >= 0, "exec.notMine.ASH36row(0,1).ca30.notRecallFamilyReturns0", "fired=" + fired + " why=" + why);
        k1 = Now();
        R.Ok(FindSlot(ctx, 0, ally) == 1 && p0.Hand.Count == 0 && p0.Deck.Count == dcnt && ctx.RandomNumbersIndex == ri0 && OwnDelta(k0, k1, 0, 0, 0, 0, 0, 0, 0, 0) && NothingMoved(k1), "exec.notMine.allZeroCountersZeroStateZeroRngZeroDrift", KD(k1));
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════════
    //  EXEC_SYNTH：同一 handler.ExecuteRow 对合成 DTO 的行为（真原语 DoReturn / 真棋盘 / 真随机表）
    // ══════════════════════════════════════════════════════════════════════════════════════════════════════
    static int ExpectedRoll(BattleContext ctx, int r0, int deckCount) { return ctx.RandomNumbers[r0 % ctx.RandomNumbers.Length] % (deckCount + 1); }
    static int FindSeedForRoll(int deckCount, int wantRoll, int startSeed)
    {
        for (int s = 0; s < 4000; s++)
        {
            var c = Ctx(startSeed + s);
            if (c.Players[0].Deck.Count != deckCount) continue;
            int r0 = c.RandomNumbersIndex; int roll = c.RandomNumbers[r0 % c.RandomNumbers.Length] % (deckCount + 1);
            if (roll == wantRoll) return startSeed + s;
        }
        return -1;
    }
    static void SectionExecSynth(OwnerAssertReporter R)
    {
        var caster = SynthCaster("B545_SYNTH_CASTER"); string why;
        // ① ca140 回自己属主手：同实例、离棋盘、清 stun/回白板、无新实例、0 RNG、Return 非 Death；只动本原子计数。
        ResetAll(); var ctx = Ctx(SeedBase + 100); var p0 = ctx.Players[0]; var p1 = ctx.Players[1];
        var a1 = Place(ctx, 0, 1, Troop("B545_A1", 2, 6, 1)); var a2 = Place(ctx, 0, 2, Troop("B545_A2", 3, 4, 2)); if (a1 == null || a2 == null) { R.Ok(false, "synth.hand.place", "place failed"); return; }
        a1.Health = 4; a1.AddKeyword("stun", 1); var instA = a1.Instance; int instC0 = ctx.InstanceCount, ri0 = ctx.RandomNumbersIndex, board0 = BoardCount(ctx, 0), ev0 = ctx.Events.Count; var hand1Snap = Snap(p1.Hand); Kit k0 = Now();
        int fired = RuleCore.StructuredAtomRowComposerRecallExecuteSyntheticForTest(ctx, 0, caster, Synth(140), new List<UnitState> { a1 }, out why); Kit k1 = Now();
        R.Ok(fired == 1 && why == null, "synth.ca140.fired1", "fired=" + fired + " why=" + why + Tail(ctx, ev0, 6));
        R.Ok(p0.Hand.Count == 1 && ReferenceEquals(p0.Hand[0], instA) && ReferenceEquals(instA, a1.Instance) && ctx.InstanceCount == instC0 && SameRefs(p1.Hand, hand1Snap) && p0.Discard.Count == 0 && p1.Discard.Count == 0, "synth.ca140.sameInstanceOwnerHand.noNewInstance.enemyUntouched", "p0H=" + Names(p0.Hand) + " inst=" + instC0 + "->" + ctx.InstanceCount);
        R.Ok(!a1.Has("stun") && a1.Health == instA.Card.Health && BoardCount(ctx, 0) == board0 - 1 && FindSlot(ctx, 0, a1) < 0 && FindSlot(ctx, 0, a2) >= 0, "synth.ca140.resetClearsStun.baseFigures.boardCompacted.otherAllyStays", "stun=" + a1.Has("stun") + " hp=" + a1.Health + "/" + instA.Card.Health + " board=" + board0 + "->" + BoardCount(ctx, 0) + " a2slot=" + FindSlot(ctx, 0, a2));
        R.Ok(ctx.RandomNumbersIndex == ri0 && SigCount(ctx, EvtKind.Return) == 1 && SigCount(ctx, EvtKind.Death) == 0 && OwnDelta(k0, k1, 1, 1, 1, 0, 0, 0, 0, 0) && KernelSame(k0, k1) && OthersSame(k0, k1) && OldCreateSame(k0, k1), "synth.ca140.zeroRng.returnNotDeath.counters.ownRows1Targets1Landed1.kernelOldZero", "rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " " + KD(k1));

        // ② ca150 战场口径：原版协程战场支只用 target.isPlayer（actingCard.isPlayer 只用于墓地复归归属）⇒ 点定敌方单位回 **敌方属主** 手。
        ResetAll(); ctx = Ctx(SeedBase + 101); p0 = ctx.Players[0]; p1 = ctx.Players[1];
        var foe = Place(ctx, 1, 2, Troop("B545_FOE150", 2, 5, 1)); var instF = foe.Instance; ri0 = ctx.RandomNumbersIndex; k0 = Now();
        fired = RuleCore.StructuredAtomRowComposerRecallExecuteSyntheticForTest(ctx, 0, caster, Synth(150, 10), new List<UnitState> { foe }, out why); k1 = Now();
        R.Ok(fired == 1 && why == null && p1.Hand.Count == 1 && ReferenceEquals(p1.Hand[0], instF) && p0.Hand.Count == 0 && ctx.Players[1].Board[2] == null && p1.Discard.Count == 0 && ctx.RandomNumbersIndex == ri0, "synth.ca150.battlefieldTargetGoesToItsOwnOwnerHand(actingCardSideOnlyForCemetery).enemySeat1", "fired=" + fired + " p0H=" + Names(p0.Hand) + " p1H=" + Names(p1.Hand));
        R.Ok(OwnDelta(k0, k1, 1, 1, 1, 0, 0, 0, 0, 0) && KernelSame(k0, k1) && OthersSame(k0, k1), "synth.ca150.counters.ownRows1Targets1Landed1.zeroRng", KD(k1));
        // ②-b ca150 点定己方单位 → 回己方手（同 ca140 战场口径）。
        ResetAll(); ctx = Ctx(SeedBase + 102); p0 = ctx.Players[0]; var own = Place(ctx, 0, 1, Troop("B545_OWN150", 2, 5, 1)); var instO = own.Instance; ri0 = ctx.RandomNumbersIndex; k0 = Now();
        fired = RuleCore.StructuredAtomRowComposerRecallExecuteSyntheticForTest(ctx, 0, caster, Synth(150), new List<UnitState> { own }, out why); k1 = Now();
        R.Ok(fired == 1 && p0.Hand.Count == 1 && ReferenceEquals(p0.Hand[0], instO) && ctx.Players[0].Board[1] == null && ctx.RandomNumbersIndex == ri0 && OwnDelta(k0, k1, 1, 1, 1, 0, 0, 0, 0, 0) && KernelSame(k0, k1), "synth.ca150.friendlyTargetBackToOwnHand.counters", "fired=" + fired + " " + KD(k1));

        // ③ ca140 满手溢出：手牌满 10/10 ⇒ 原实例直进属主弃牌堆、手牌一张不动（原版 AddCardNotDrawnToHand 满手 SendToCemetery）；fired 仍计 1（已离场）；0 RNG。
        ResetAll(); ctx = Ctx(SeedBase + 103); p0 = ctx.Players[0]; int limit = ctx.Vars.handLimit;
        for (int i = p0.Hand.Count; i < limit; i++) p0.Hand.Add(ctx.NewInstance(Pad(0, i + 60)));
        var handSnap = Snap(p0.Hand); var full = Place(ctx, 0, 1, Troop("B545_FULL", 2, 6, 1)); var instFull = full.Instance; ri0 = ctx.RandomNumbersIndex; ev0 = ctx.Events.Count; k0 = Now();
        fired = RuleCore.StructuredAtomRowComposerRecallExecuteSyntheticForTest(ctx, 0, caster, Synth(140), new List<UnitState> { full }, out why); k1 = Now();
        R.Ok(limit == 10 && p0.Hand.Count == limit && SameRefs(p0.Hand, handSnap) && p0.Discard.Count == 1 && ReferenceEquals(p0.Discard[0], instFull) && fired == 1 && why == null, "synth.ca140.handFull.originalInstanceToOwnerDiscard.handUntouched.fired1", "limit=" + limit + " fired=" + fired + " handSame=" + SameRefs(p0.Hand, handSnap) + " disc=" + Names(p0.Discard));
        R.Ok(FindSlot(ctx, 0, full) < 0 && ctx.RandomNumbersIndex == ri0 && SigCount(ctx, EvtKind.Return) == 1 && SigCount(ctx, EvtKind.Death) == 0, "synth.ca140.handOverflow.leftBoard.zeroRng.returnSignal", "rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " ret=" + SigCount(ctx, EvtKind.Return));
        R.Ok(OwnDelta(k0, k1, 1, 1, 0, 1, 0, 0, 0, 0) && KernelSame(k0, k1) && OthersSame(k0, k1), "synth.ca140.handOverflow.counters.ownRows1Targets1Overflow1Landed0", KD(k1));
        R.Ok(LogCount(ctx, "LineA.Recall") >= 1 && LogCount(ctx, "满手直进弃牌堆 1") == 1, "synth.ca140.handOverflow.summaryLogNotesOverflow1", "n=" + LogCount(ctx, "LineA.Recall"));

        // ④ 督军/英雄目标：原版 IsWarlordEquivalent ⇒ 取消该张（不回手/不回牌库）。ca140 与 ca300 各验。
        ResetAll(); ctx = Ctx(SeedBase + 104); p0 = ctx.Players[0]; var w0 = p0.Warlord; var wInst = w0.Instance; ri0 = ctx.RandomNumbersIndex; k0 = Now();
        fired = RuleCore.StructuredAtomRowComposerRecallExecuteSyntheticForTest(ctx, 0, caster, Synth(140), new List<UnitState> { w0 }, out why); k1 = Now();
        R.Ok(fired == 0 && why == null && p0.Warlord == w0 && p0.Board[BoardSpec.WarlordSlot] == w0 && p0.Hand.Count == 0 && p0.Discard.Count == 0 && ctx.RandomNumbersIndex == ri0 && SigCount(ctx, EvtKind.Return) == 0, "synth.ca140.warlordTargetCancelled.notMoved.zeroRng.noReturnSignal", "fired=" + fired + " " + Tail(ctx, 0, 4));
        R.Ok(OwnDelta(k0, k1, 1, 1, 0, 0, 0, 0, 0, 1) && KernelSame(k0, k1) && OthersSame(k0, k1), "synth.ca140.warlord.counters.rows1Targets1Skipped1", KD(k1));
        ResetAll(); ctx = Ctx(SeedBase + 105); p0 = ctx.Players[0]; var w0b = p0.Warlord; int deckN0 = p0.Deck.Count; ri0 = ctx.RandomNumbersIndex; k0 = Now();
        fired = RuleCore.StructuredAtomRowComposerRecallExecuteSyntheticForTest(ctx, 0, caster, Synth(300), new List<UnitState> { w0b }, out why); k1 = Now();
        R.Ok(fired == 0 && p0.Warlord == w0b && p0.Deck.Count == deckN0 && ctx.RandomNumbersIndex == ri0 && OwnDelta(k0, k1, 1, 1, 0, 0, 0, 0, 0, 1) && KernelSame(k0, k1), "synth.ca300.warlordTargetCancelled.deckUntouched.zeroRng.skipped1", "fired=" + fired + " " + KD(k1));

        // ⑤ 空目标表（ta30 chosen=null ⇒ PreResolve Empty）：ExecuteRow 进入记 rows/targets0，不动任何状态。
        ResetAll(); ctx = Ctx(SeedBase + 106); ri0 = ctx.RandomNumbersIndex; k0 = Now();
        fired = RuleCore.StructuredAtomRowComposerRecallExecuteSyntheticForTest(ctx, 0, caster, Synth(301), new List<UnitState>(), out why); k1 = Now();
        R.Ok(fired == 0 && why == null && OwnDelta(k0, k1, 1, 0, 0, 0, 0, 0, 0, 0) && KernelSame(k0, k1) && OthersSame(k0, k1) && ctx.RandomNumbersIndex == ri0, "synth.emptyTargets.noChosen.fired0.rows1Targets0.zeroStateZeroRng", KD(k1));
        // ⑤-b null 目标槽：跳过计数。
        ResetAll(); ctx = Ctx(SeedBase + 107); ri0 = ctx.RandomNumbersIndex; k0 = Now();
        fired = RuleCore.StructuredAtomRowComposerRecallExecuteSyntheticForTest(ctx, 0, caster, Synth(140), new List<UnitState> { null }, out why); k1 = Now();
        R.Ok(fired == 0 && OwnDelta(k0, k1, 1, 1, 0, 0, 0, 0, 0, 1) && NothingMoved(k1) == false && KernelSame(k0, k1) && ctx.RandomNumbersIndex == ri0, "synth.nullTargetSlot.skipped1.fired0.zeroState", KD(k1));

        // ⑥ ca300 回牌库随机槽：roll=内部值 ⇒ 插到本引擎下标 N-roll；原牌序保留；随机恰 +1；同实例；清 stun；无手牌/弃牌变动。
        int rollWant = 5, seedMid = FindSeedForRoll(26, rollWant, SeedBase + 200);
        ResetAll(); ctx = seedMid >= 0 ? Ctx(seedMid) : Ctx(SeedBase + 108); p0 = ctx.Players[0]; p1 = ctx.Players[1];
        a1 = Place(ctx, 0, 1, Troop("B545_DECK_MID", 2, 6, 1)); a1.AddKeyword("stun", 1); var deckSnap = Snap(p0.Deck); int n = p0.Deck.Count; instA = a1.Instance; ri0 = ctx.RandomNumbersIndex; int rollMid = ExpectedRoll(ctx, ri0, n); var handSnap0 = Snap(p0.Hand); int p1DeckN = p1.Deck.Count; k0 = Now(); ev0 = ctx.Events.Count;
        fired = RuleCore.StructuredAtomRowComposerRecallExecuteSyntheticForTest(ctx, 0, caster, Synth(300, 20), new List<UnitState> { a1 }, out why); k1 = Now();
        var expectedDeck = Snap(deckSnap); expectedDeck.Insert(n - rollMid, instA);
        R.Ok(seedMid >= 0 && rollMid == rollWant && rollMid > 0 && rollMid < n && fired == 1 && why == null, "synth.ca300.interiorRollFixture.fired1", "seed=" + seedMid + " roll=" + rollMid + " n=" + n + " fired=" + fired + " why=" + why);
        R.Ok(p0.Deck.Count == n + 1 && SameRefs(p0.Deck, expectedDeck) && IndexOfRef(p0.Deck, instA) == n - rollMid, "synth.ca300.insertAtEngineIndexCountMinusRoll(roll=" + rollWant + "->idx=" + (n - rollWant) + ").existingOrderPreserved", "idx=" + IndexOfRef(p0.Deck, instA) + " expect=" + (n - rollMid) + " deck=" + Names(p0.Deck));
        R.Ok(ctx.RandomNumbersIndex - ri0 == 1 && ExpectedRoll(ctx, ri0, n) == rollWant && !a1.Has("stun") && FindSlot(ctx, 0, a1) < 0 && SameRefs(p0.Hand, handSnap0) && p0.Discard.Count == 0 && p1.Deck.Count == p1DeckN && p1.Hand.Count == 0 && SigCount(ctx, EvtKind.Return) == 1 && SigCount(ctx, EvtKind.Death) == 0, "synth.ca300.oneRollOnly.reset.staysOutOfHandAndDiscard.enemyUntouched.returnNotDeath", "rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " stun=" + a1.Has("stun") + " ret=" + SigCount(ctx, EvtKind.Return));
        R.Ok(OwnDelta(k0, k1, 1, 1, 0, 0, 1, 0, 1, 0) && KernelSame(k0, k1) && OthersSame(k0, k1) && OldCreateSame(k0, k1), "synth.ca300.counters.ownRows1Targets1DeckRandom1DeckRolls1.kernelOldZero", KD(k1));
        R.Ok(LogCount(ctx, "ca300 recallToDeck（LineA.Recall") == 1 && LogCount(ctx, "耗随机游标 1 格") == 1, "synth.ca300.logSummaryNotesOneRoll", "n=" + LogCount(ctx, "LineA.Recall") + Tail(ctx, ev0, 5));

        // ⑦ ca300 极值：roll=0 ⇒ 本引擎下标 N（顶，Add 末尾）；roll=N ⇒ 下标 0（底，Insert(0,·)）。证明 roll→原版下标 0..N 的镜像映射。
        int seedTop = FindSeedForRoll(26, 0, SeedBase + 400), seedBottom = FindSeedForRoll(26, 26, SeedBase + 800);
        ResetAll(); ctx = seedTop >= 0 ? Ctx(seedTop) : Ctx(SeedBase + 109); p0 = ctx.Players[0]; a1 = Place(ctx, 0, 1, Troop("B545_DECK_ROLL0", 2, 6, 1)); deckSnap = Snap(p0.Deck); n = p0.Deck.Count; instA = a1.Instance; ri0 = ctx.RandomNumbersIndex; k0 = Now();
        fired = RuleCore.StructuredAtomRowComposerRecallExecuteSyntheticForTest(ctx, 0, caster, Synth(300), new List<UnitState> { a1 }, out why); k1 = Now();
        R.Ok(seedTop >= 0 && ExpectedRoll(ctx, ri0, n) == 0 && fired == 1 && p0.Deck.Count == n + 1 && ReferenceEquals(p0.Deck[n], instA) && ctx.RandomNumbersIndex - ri0 == 1 && OwnDelta(k0, k1, 1, 1, 0, 0, 1, 0, 1, 0), "synth.ca300.roll0.landsAtEngineTopIndexN(originalIndex0).oneRoll", "seed=" + seedTop + " idx=" + IndexOfRef(p0.Deck, instA) + " rngΔ=" + (ctx.RandomNumbersIndex - ri0));
        ResetAll(); ctx = seedBottom >= 0 ? Ctx(seedBottom) : Ctx(SeedBase + 110); p0 = ctx.Players[0]; a1 = Place(ctx, 0, 1, Troop("B545_DECK_ROLLN", 2, 6, 1)); deckSnap = Snap(p0.Deck); n = p0.Deck.Count; instA = a1.Instance; ri0 = ctx.RandomNumbersIndex; k0 = Now();
        fired = RuleCore.StructuredAtomRowComposerRecallExecuteSyntheticForTest(ctx, 0, caster, Synth(300), new List<UnitState> { a1 }, out why); k1 = Now();
        bool tailKept = p0.Deck.Count == n + 1 && ReferenceEquals(p0.Deck[0], instA); for (int i = 1; tailKept && i <= n; i++) if (!ReferenceEquals(p0.Deck[i], deckSnap[i - 1])) tailKept = false;
        R.Ok(seedBottom >= 0 && ExpectedRoll(ctx, ri0, n) == n && fired == 1 && tailKept && ctx.RandomNumbersIndex - ri0 == 1 && OwnDelta(k0, k1, 1, 1, 0, 0, 1, 0, 1, 0), "synth.ca300.rollN.landsAtEngineBottomIndex0(originalBottomIndexN).orderPreserved.oneRoll", "seed=" + seedBottom + " idx=" + IndexOfRef(p0.Deck, instA) + " kept=" + tailKept + " rngΔ=" + (ctx.RandomNumbersIndex - ri0));

        // ⑧ ca300 空牌库：原版 Count==0 不调 GetRandomInt（0 随机）；唯一一张落 engine index0（顶=底）。
        ResetAll(); ctx = Ctx(SeedBase + 111); p0 = ctx.Players[0]; p0.Deck.Clear(); a1 = Place(ctx, 0, 1, Troop("B545_DECK_EMPTY", 2, 6, 1)); instA = a1.Instance; ri0 = ctx.RandomNumbersIndex; k0 = Now();
        fired = RuleCore.StructuredAtomRowComposerRecallExecuteSyntheticForTest(ctx, 0, caster, Synth(300), new List<UnitState> { a1 }, out why); k1 = Now();
        R.Ok(fired == 1 && p0.Deck.Count == 1 && ReferenceEquals(p0.Deck[0], instA) && ctx.RandomNumbersIndex == ri0 && OwnDelta(k0, k1, 1, 1, 0, 0, 1, 0, 0, 0) && KernelSame(k0, k1), "synth.ca300.emptyDeck.noRoll.zeroRng.singleCardAt0.deckRolls0", "fired=" + fired + " rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " " + KD(k1));

        // ⑨ ca301 落顶：非空牌库仍吃 1 格随机（这里选 roll≠0 的种子，证明不是随机把它放上去的）；实例落 engine 末尾=顶；原序保留。
        int seedTop301 = FindSeedForRoll(26, rollWant, SeedBase + 1200);
        ResetAll(); ctx = seedTop301 >= 0 ? Ctx(seedTop301) : Ctx(SeedBase + 112); p0 = ctx.Players[0]; p1 = ctx.Players[1]; a1 = Place(ctx, 0, 1, Troop("B545_TOP301", 2, 6, 1)); deckSnap = Snap(p0.Deck); n = p0.Deck.Count; instA = a1.Instance; ri0 = ctx.RandomNumbersIndex; int roll301 = ExpectedRoll(ctx, ri0, n); int p1DeckN301 = p1.Deck.Count; k0 = Now();
        fired = RuleCore.StructuredAtomRowComposerRecallExecuteSyntheticForTest(ctx, 0, caster, Synth(301, 10), new List<UnitState> { a1 }, out why); k1 = Now();
        bool deckKept = p0.Deck.Count == n + 1 && ReferenceEquals(p0.Deck[n], instA); for (int i = 0; deckKept && i < n; i++) if (!ReferenceEquals(p0.Deck[i], deckSnap[i])) deckKept = false;
        R.Ok(seedTop301 >= 0 && roll301 != 0 && fired == 1 && deckKept && IndexOfRef(p0.Deck, instA) == n, "synth.ca301.topIgnoresRollLandsAtEngineEnd.oneRollConsumed(discardedRoll=" + roll301 + ")", "seed=" + seedTop301 + " roll=" + roll301 + " idx=" + IndexOfRef(p0.Deck, instA) + " kept=" + deckKept);
        R.Ok(ctx.RandomNumbersIndex - ri0 == 1 && p0.Hand.Count == 0 && p0.Discard.Count == 0 && p1.Deck.Count == p1DeckN301 && SigCount(ctx, EvtKind.Return) == 1 && SigCount(ctx, EvtKind.Death) == 0 && OwnDelta(k0, k1, 1, 1, 0, 0, 0, 1, 1, 0) && KernelSame(k0, k1) && OthersSame(k0, k1), "synth.ca301.oneRoll.deckTop1DeckRolls1.notHandNotDeath.kernelOldZero", "rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " " + KD(k1));

        // ⑨-b ca301 空牌库：不掷随机；唯一落 index0。ca301 点定敌方属主单位 → 进 **敌方属主** 牌库顶（不是施放方牌库）。
        ResetAll(); ctx = Ctx(SeedBase + 113); p0 = ctx.Players[0]; p1 = ctx.Players[1]; p0.Deck.Clear(); a1 = Place(ctx, 0, 1, Troop("B545_TOP301_EMPTY", 2, 6, 1)); instA = a1.Instance; ri0 = ctx.RandomNumbersIndex; k0 = Now();
        fired = RuleCore.StructuredAtomRowComposerRecallExecuteSyntheticForTest(ctx, 0, caster, Synth(301), new List<UnitState> { a1 }, out why); k1 = Now();
        R.Ok(fired == 1 && p0.Deck.Count == 1 && ReferenceEquals(p0.Deck[0], instA) && ctx.RandomNumbersIndex == ri0 && OwnDelta(k0, k1, 1, 1, 0, 0, 0, 1, 0, 0), "synth.ca301.emptyDeck.zeroRng.landsIndex0.deckTop1Rolls0", "rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " " + KD(k1));
        ResetAll(); ctx = Ctx(SeedBase + 114); p0 = ctx.Players[0]; p1 = ctx.Players[1]; var enemyT = Place(ctx, 1, 1, Troop("B545_TOP301_FOE", 2, 6, 1)); var instE = enemyT.Instance; var p1DeckSnap = Snap(p1.Deck); int p1N = p1.Deck.Count; int p0DeckN = p0.Deck.Count; ri0 = ctx.RandomNumbersIndex; k0 = Now();
        fired = RuleCore.StructuredAtomRowComposerRecallExecuteSyntheticForTest(ctx, 0, caster, Synth(301), new List<UnitState> { enemyT }, out why); k1 = Now();
        R.Ok(fired == 1 && p1.Deck.Count == p1N + 1 && ReferenceEquals(p1.Deck[p1N], instE) && p0.Deck.Count == p0DeckN && p1.Hand.Count == 0 && p0.Hand.Count == 0 && ctx.RandomNumbersIndex - ri0 == 1 && FindSlot(ctx, 1, enemyT) < 0 && OwnDelta(k0, k1, 1, 1, 0, 0, 0, 1, 1, 0), "synth.ca301.enemyTargetGoesToItsOwnOwnerDeckTOP.notCasterDeck.oneRoll", "p1Deck=" + p1.Deck.Count + "/" + p1N + " topRef=" + (p1.Deck.Count > p1N && ReferenceEquals(p1.Deck[p1N], instE)) + " p0Deck=" + p0.Deck.Count + " rngΔ=" + (ctx.RandomNumbersIndex - ri0));
        // ⑨-c ca300 敌方属主目标 → 敌方牌库随机槽（校验选的是目标属主的牌库表，而非施放方）。
        ResetAll(); ctx = Ctx(SeedBase + 115); p0 = ctx.Players[0]; p1 = ctx.Players[1]; enemyT = Place(ctx, 1, 2, Troop("B545_DECKR_FOE", 2, 6, 1)); instE = enemyT.Instance; p1DeckSnap = Snap(p1.Deck); p1N = p1.Deck.Count; p0DeckN = p0.Deck.Count; ri0 = ctx.RandomNumbersIndex; int rollE = ExpectedRoll(ctx, ri0, p1N); k0 = Now();
        fired = RuleCore.StructuredAtomRowComposerRecallExecuteSyntheticForTest(ctx, 0, caster, Synth(300), new List<UnitState> { enemyT }, out why); k1 = Now();
        R.Ok(fired == 1 && p1.Deck.Count == p1N + 1 && IndexOfRef(p1.Deck, instE) == p1N - rollE && p0.Deck.Count == p0DeckN && p0.Hand.Count == 0 && p1.Hand.Count == 0 && ctx.RandomNumbersIndex - ri0 == 1 && OwnDelta(k0, k1, 1, 1, 0, 0, 1, 0, 1, 0), "synth.ca300.enemyTargetGoesToItsOwnOwnerDeckRandomSlot(roll=" + rollE + "->idx=" + (p1N - rollE) + ").oneRoll", "p1Deck=" + p1.Deck.Count + "/" + p1N + " idx=" + IndexOfRef(p1.Deck, instE) + " p0Deck=" + p0.Deck.Count + " rngΔ=" + (ctx.RandomNumbersIndex - ri0));

        // ⑩ ephemeral 对照：ca300/ca301 原版 reflectedCopy 不许回牌库 ⇒ 取消（牌库/随机/棋盘不动）；ca140 回手**不设此闸** ⇒ 正常回手。
        ResetAll(); ctx = Ctx(SeedBase + 116); p0 = ctx.Players[0]; var eph1 = Place(ctx, 0, 1, Troop("B545_EPH300", 2, 6, 1)); eph1.AddKeyword("ephemeral", 1); deckSnap = Snap(p0.Deck); ri0 = ctx.RandomNumbersIndex; ev0 = ctx.Events.Count; k0 = Now();
        fired = RuleCore.StructuredAtomRowComposerRecallExecuteSyntheticForTest(ctx, 0, caster, Synth(300), new List<UnitState> { eph1 }, out why); k1 = Now();
        R.Ok(eph1.Has("ephemeral") && fired == 0 && why == null && FindSlot(ctx, 0, eph1) == 1 && SameRefs(p0.Deck, deckSnap) && p0.Hand.Count == 0 && p0.Discard.Count == 0 && ctx.RandomNumbersIndex == ri0 && SigCount(ctx, EvtKind.Return) == 0 && OwnDelta(k0, k1, 1, 1, 0, 0, 0, 0, 0, 1) && KernelSame(k0, k1), "synth.ca300.ephemeralTargetCancelled.staysOnBoard.deckUntouched.zeroRng.skipped1", "fired=" + fired + " " + KD(k1) + Tail(ctx, ev0, 4));
        ResetAll(); ctx = Ctx(SeedBase + 117); p0 = ctx.Players[0]; var eph2 = Place(ctx, 0, 1, Troop("B545_EPH301", 2, 6, 1)); eph2.AddKeyword("ephemeral", 1); ri0 = ctx.RandomNumbersIndex; k0 = Now();
        fired = RuleCore.StructuredAtomRowComposerRecallExecuteSyntheticForTest(ctx, 0, caster, Synth(301), new List<UnitState> { eph2 }, out why); k1 = Now();
        R.Ok(fired == 0 && FindSlot(ctx, 0, eph2) == 1 && ctx.RandomNumbersIndex == ri0 && OwnDelta(k0, k1, 1, 1, 0, 0, 0, 0, 0, 1) && KernelSame(k0, k1), "synth.ca301.ephemeralTargetCancelled.zeroRng.skipped1", "fired=" + fired + " " + KD(k1));
        ResetAll(); ctx = Ctx(SeedBase + 118); p0 = ctx.Players[0]; var eph3 = Place(ctx, 0, 1, Troop("B545_EPH140", 2, 6, 1)); eph3.AddKeyword("ephemeral", 1); ri0 = ctx.RandomNumbersIndex; k0 = Now();
        fired = RuleCore.StructuredAtomRowComposerRecallExecuteSyntheticForTest(ctx, 0, caster, Synth(140), new List<UnitState> { eph3 }, out why); k1 = Now();
        R.Ok(fired == 1 && p0.Hand.Count == 1 && ReferenceEquals(p0.Hand[0], eph3.Instance) && FindSlot(ctx, 0, eph3) < 0 && ctx.RandomNumbersIndex == ri0 && OwnDelta(k0, k1, 1, 1, 1, 0, 0, 0, 0, 0) && KernelSame(k0, k1), "synth.ca140.ephemeralTargetStillRecalledToHand(guardOnlyForDeckCases)", "fired=" + fired + " " + KD(k1));

        // ⑪ 多目标表（合成直调绕过 ta30 单点定）：按表序逐张处理，非法目标只跳自己不影响其余；混合 回手+督军+敌方回牌库。
        ResetAll(); ctx = Ctx(SeedBase + 119); p0 = ctx.Players[0]; p1 = ctx.Players[1]; var m1 = Place(ctx, 0, 1, Troop("B545_M1", 2, 6, 1)); var m2 = Place(ctx, 1, 1, Troop("B545_M2", 2, 6, 1)); ri0 = ctx.RandomNumbersIndex; k0 = Now();
        int h0n = p0.Hand.Count, p1deckN = p1.Deck.Count;
        fired = RuleCore.StructuredAtomRowComposerRecallExecuteSyntheticForTest(ctx, 0, caster, Synth(140), new List<UnitState> { m1, p0.Warlord, m2 }, out why); k1 = Now();
        R.Ok(fired == 2 && p0.Hand.Count == h0n + 1 && ReferenceEquals(p0.Hand[p0.Hand.Count - 1], m1.Instance) && p1.Hand.Count == 1 && ReferenceEquals(p1.Hand[0], m2.Instance) && p0.Warlord == p0.Board[BoardSpec.WarlordSlot] && FindSlot(ctx, 0, m1) < 0 && FindSlot(ctx, 1, m2) < 0 && ctx.RandomNumbersIndex == ri0, "synth.ca140.multiTargetTable.validOnesMovedWarlordSkippedInOrder.zeroRng", "fired=" + fired + " p0H=" + Names(p0.Hand) + " p1H=" + Names(p1.Hand));
        R.Ok(OwnDelta(k0, k1, 1, 3, 2, 0, 0, 0, 0, 1) && KernelSame(k0, k1) && OthersSame(k0, k1), "synth.ca140.multiTarget.counters.rows1Targets3Landed2Skipped1", KD(k1));

        // ⑫ 合成 But NotMine / Rejected 直调：fired0、why 指明、零计数零状态零 RNG。
        ResetAll(); ctx = Ctx(SeedBase + 120); p0 = ctx.Players[0]; a1 = Place(ctx, 0, 1, Troop("B545_REJ", 2, 6, 1)); ri0 = ctx.RandomNumbersIndex; k0 = Now();
        var bad = Synth(140); bad.chanceOfHappening = 50;
        fired = RuleCore.StructuredAtomRowComposerRecallExecuteSyntheticForTest(ctx, 0, caster, bad, new List<UnitState> { a1 }, out why);
        R.Ok(fired == 0 && why != null && why.IndexOf("chanceOfHappening=50", StringComparison.Ordinal) >= 0, "synth.badModifier.chance50.returns0WithWhy", "fired=" + fired + " why=" + why);
        var bad2 = Synth(140); bad2.targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 20 };
        fired = RuleCore.StructuredAtomRowComposerRecallExecuteSyntheticForTest(ctx, 0, caster, bad2, new List<UnitState> { a1 }, out why);
        R.Ok(fired == 0 && why != null && why.IndexOf("非纯 ta30", StringComparison.Ordinal) >= 0, "synth.nonTa30Row.returns0WithWhy", "fired=" + fired + " why=" + why);
        fired = RuleCore.StructuredAtomRowComposerRecallExecuteSyntheticForTest(ctx, 0, caster, Synth(30), new List<UnitState> { a1 }, out why);
        R.Ok(fired == 0 && why != null && why.IndexOf("非 recall 族", StringComparison.Ordinal) >= 0, "synth.nonRecallCa.returns0WithWhy", "fired=" + fired + " why=" + why);
        k1 = Now();
        R.Ok(FindSlot(ctx, 0, a1) == 1 && p0.Hand.Count == 0 && ctx.RandomNumbersIndex == ri0 && OwnDelta(k0, k1, 0, 0, 0, 0, 0, 0, 0, 0) && NothingMoved(k1), "synth.rejectedOrNotMine.zeroCountersZeroStateZeroRng", "k0:" + KD(k0) + " k1:" + KD(k1));
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════════
    //  NATURAL_COMBO：内存突变 TL45 row0 → ca140，整卡自然 v23 [LineA.Recall → AddStats] 全链
    // ══════════════════════════════════════════════════════════════════════════════════════════════════════
    static void SectionNaturalCombos(OwnerAssertReporter R)
    {
        ResetAll(); var tl45 = Get(IdTl45); var tc45 = CardAbilitiesTruth.Find(IdTl45);
        if (tl45 == null || tc45 == null || tc45.abilities == null || tc45.abilities[0] == null || tc45.abilities[0].logic == null || tc45.abilities[0].logic.Length < 2) { R.Ok(false, "natural.TL45.fixture", "missing"); return; }
        var ab45 = tc45.abilities[0]; var lg45 = ab45.logic[0]; var rtIdx = tl45.TriggerAbilityIndices;
        var sBefore = RuleCore.StructuredAtomRowComposerSnapshotForTest(tl45); string kindsBefore = sBefore != null && sBefore.Length == 1 && sBefore[0].StepKinds != null ? string.Join("/", sBefore[0].StepKinds) : "?";
        R.Ok(RuleCore.StructuredAtomOwnsRowComposerTacticForTest(tl45) && kindsBefore == "AddTrait/AddStats" && lg45.chosenAbility == 30 && rtIdx != null && rtIdx.Length == 2 && rtIdx[0].Ca == 30, "natural.TL45.before.baselineAddTrait+AddStatsOwnedByV23", "kinds=" + kindsBefore);
        if (rtIdx == null || rtIdx.Length < 2) return;
        int oCa = lg45.chosenAbility; int oRtCa = rtIdx[0].Ca; int oPa = lg45.playersAffected; int oRtPa = rtIdx[0].Pa;
        try
        {
            lg45.chosenAbility = 140; lg45.playersAffected = 10; rtIdx[0].Ca = 140; rtIdx[0].Pa = 10;   // pa=10：顺带证明休眠 pa 随 truth/runtime 投影一致放行
            ResetAll(); string diag = RuleCore.StructuredAtomRowComposerRecallFrameDiagForTest(tl45);
            bool owned = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(tl45); var sn = RuleCore.StructuredAtomRowComposerSnapshotForTest(tl45);
            string kinds = sn != null && sn.Length == 1 && sn[0].StepKinds != null ? string.Join("/", sn[0].StepKinds) : "?";
            string cas = sn != null && sn.Length == 1 && sn[0].StepCa != null ? string.Join("/", Array.ConvertAll(sn[0].StepCa, x => x.ToString())) : "?";
            R.Ok(owned && kinds == "LineA.Recall/AddStats" && cas == "140/30" && diag.StartsWith("ok: LineA.Recall/ta30_chosen AddStats/ta30_chosen", StringComparison.Ordinal), "natural.TL45.mutatedShape.claimedAsLineA.Recall+AddStats.ca140_30", "diag=" + diag + " kinds=" + kinds + " ca=" + cas);
            R.Ok(NothingMoved(Now()), "natural.TL45.shapeCheck.zeroCountersZeroDrift", KD(Now()));

            var ctx = Ctx(SeedBase + 300); var p0 = ctx.Players[0]; var p1 = ctx.Players[1]; var ally = Place(ctx, 0, 1, Troop("B545_TL45_ALLY", 2, 5, 1)); var enemy = Place(ctx, 1, 1, Troop("B545_TL45_ENEMY", 2, 5, 1)); var h0 = p0.Warlord; var h1 = p1.Warlord;
            if (ally == null || enemy == null) { R.Ok(false, "natural.TL45.units", "place failed"); return; }
            var keep = ctx.NewInstance(Get("AM5") != null ? Get("AM5") : tl45); p0.Hand.Add(keep);
            int r0 = ally.CurrentRangeAttack, m0 = ally.CurrentMeleeAttack, eHp0 = enemy.Health, eR0 = enemy.CurrentRangeAttack, h0Hp = h0.Health, aHp0 = ally.Health; var instAlly = ally.Instance; var handSnap = Snap(p0.Hand); var instBefore = ctx.InstanceCount;
            int ri0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int ev0 = ctx.Events.Count;
            int fired; bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, tl45, ally, out fired); Kit k1 = Now();
            R.Ok(claimed && fired == 2, "natural.TL45.claimedAndDispatched.fired2(recall1+addStats1)", "claimed=" + claimed + " fired=" + fired + " " + Tail(ctx, ev0, 18));
            R.Ok(FindSlot(ctx, 0, ally) < 0 && ally.Instance != null && !ally.Has("invulnerable") && p0.Hand.Count == 2 && ReferenceEquals(p0.Hand[0], keep) && ReferenceEquals(p0.Hand[1], instAlly), "natural.TL45.row0.oursRecallAllyToOwnHand.dormantBuffBt3InvulnerableNotApplied", "hand=" + Names(p0.Hand) + " allyInvuln=" + ally.Has("invulnerable") + " enemyInvuln=" + enemy.Has("invulnerable") + " h0Invuln=" + h0.Has("invulnerable"));
            R.Ok(ally.CurrentRangeAttack == r0 + 3 && ally.CurrentRangeAttack == 4 && ally.CurrentMeleeAttack == m0 && enemy.CurrentRangeAttack == eR0 && enemy.Health == eHp0 && h0.Health == h0Hp && ally.Health == aHp0 && ctx.InstanceCount == instBefore, "natural.TL45.row1.builtinAddStats.range+3OnPreResolvedChosen(1to4).othersUntouched.noNewInstance", "range " + r0 + "->" + ally.CurrentRangeAttack + " melee " + m0 + "->" + ally.CurrentMeleeAttack + " inst=" + instBefore + "->" + ctx.InstanceCount);
            R.Ok(OwnDelta(k0, k1, 1, 1, 1, 0, 0, 0, 0, 0) && k1.Runs - k0.Runs == 1 && k1.Steps - k0.Steps == 2 && k1.Hits - k0.Hits == 2 && k1.Declined == k0.Declined && k1.StatHits - k0.StatHits == 1 && k1.TraitHits == k0.TraitHits && k1.Heals == k0.Heals && k1.Drift == 0 && OthersSame(k0, k1) && OldCreateSame(k0, k1) && ctx.RandomNumbersIndex == ri0,
                "natural.TL45.counters.ownRows1Targets1Landed1.kernelRuns1Steps2Hits2StatHits1Drift0.oldZero.zeroRng", KD(k1));
            R.Ok(LogCount(ctx, "LineA.Recall") >= 1 && LogCount(ctx, "ca140 recallToOwnerHand（LineA.Recall") == 1 && LogCount(ctx, "v23 通用行序列组合结算完成 2 步") == 1 && LogCount(ctx, "dormantBuffType=3") >= 1 && LogCount(ctx, "只入闸/投影、⛔不施加") >= 1 && LogCount(ctx, "ca30 buffOthers") >= 1, "natural.TL45.logs.recallStep0ThenBuiltinAddStatsStep1.final2steps.dormantReadonly", "recall=" + LogCount(ctx, "LineA.Recall") + " final=" + LogCount(ctx, "结算完成 2 步") + " dorm=" + LogCount(ctx, "dormantBuffType=3") + Tail(ctx, ev0, 12));
        }
        finally
        {
            lg45.chosenAbility = oCa; lg45.playersAffected = oPa; rtIdx[0].Ca = oRtCa; rtIdx[0].Pa = oRtPa;
        }
        ResetAll();
        var sAfter = RuleCore.StructuredAtomRowComposerSnapshotForTest(tl45); string kindsAfter = sAfter != null && sAfter.Length == 1 && sAfter[0].StepKinds != null ? string.Join("/", sAfter[0].StepKinds) : "?";
        R.Ok(RuleCore.StructuredAtomOwnsRowComposerTacticForTest(tl45) && kindsAfter == "AddTrait/AddStats" && lg45.chosenAbility == 30 && rtIdx[0].Ca == 30 && RuleCore.StructuredAtomRowComposerDriftForTest == 0 && OursZero(Now()), "natural.TL45.restored.baselineAddTrait+AddStats.truthRuntimeFieldsBack.zeroDrift", "kinds=" + kindsAfter + " diag=" + RuleCore.StructuredAtomRowComposerRecallFrameDiagForTest(tl45) + " " + KD(Now()));
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════════
    //  DRIFT_RUNTIME：突变 TL45 row0=ca140 后只改运行期投影（truth 仍合法）→ 帧 Drift 一次 + 整卡 false + 零执行零状态零 RNG
    // ══════════════════════════════════════════════════════════════════════════════════════════════════════
    static FieldInfo FieldOf(string name) { return typeof(CardDef).GetField(name, BindingFlags.NonPublic | BindingFlags.Instance); }
    static void DriftCase(OwnerAssertReporter R, string label, Func<CardDef, CardDef.TriggerAbilityIndexSpec, Action> tamper)
    {
        ResetAll();
        var tl45 = Get(IdTl45); var tc45 = CardAbilitiesTruth.Find(IdTl45);
        if (tl45 == null || tc45 == null || tc45.abilities[0].logic.Length < 2) { R.Ok(false, "drift." + label + ".fixture", "missing"); return; }
        var lg45 = tc45.abilities[0].logic[0]; var rtIdx = tl45.TriggerAbilityIndices;
        if (rtIdx == null || rtIdx.Length < 2) { R.Ok(false, "drift." + label + ".fixture2", "missing runtime"); return; }
        int oCa = lg45.chosenAbility; int oRtCa = rtIdx[0].Ca; int oPa = lg45.playersAffected; int oRtPa = rtIdx[0].Pa;
        Action restoreRt = null;
        try
        {
            lg45.chosenAbility = 140; lg45.playersAffected = 10; rtIdx[0].Ca = 140; rtIdx[0].Pa = 10;
            ResetAll();
            R.Ok(RuleCore.StructuredAtomOwnsRowComposerTacticForTest(tl45) && RuleCore.StructuredAtomRowComposerDriftForTest == 0, "drift." + label + ".baselineMutatedOwnedZeroDrift", RuleCore.StructuredAtomRowComposerRecallFrameDiagForTest(tl45));
            ResetAll();
            var ctx = Ctx(SeedBase + 400); var p0 = ctx.Players[0]; var p1 = ctx.Players[1]; var ally = Place(ctx, 0, 1, Troop("B545_DRIFT_ALLY", 2, 5, 1)); var enemy = Place(ctx, 1, 1, Troop("B545_DRIFT_ENEMY", 2, 5, 1)); var keep = ctx.NewInstance(Get("AM5") != null ? Get("AM5") : tl45); p0.Hand.Add(keep);
            var instAlly = ally.Instance; var handSnap = Snap(p0.Hand); var deckSnap = Snap(p0.Deck); var p1HandSnap = Snap(p1.Hand); int p1DeckN = p1.Deck.Count;
            int r0 = ally.CurrentRangeAttack, eR0 = enemy.CurrentRangeAttack, h0Hp = p0.Warlord.Health, ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; Kit k0 = Now();
            restoreRt = tamper(tl45, rtIdx[0]);
            string diag = RuleCore.StructuredAtomRowComposerRecallFrameDiagForTest(tl45);
            int fired = -7; bool claimed = true; string ex = "";
            try { claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, tl45, ally, out fired); } catch (Exception e) { ex = e.GetType().Name + ": " + e.Message; }
            Kit k1 = Now();
            R.Ok(!claimed && fired == 0 && ex == "" && k1.Drift - k0.Drift == 1 && diag.StartsWith("runtimeDrift:", StringComparison.Ordinal), "drift." + label + ".frameDriftExactlyOnce.wholeCardFalse.zeroFired", "claimed=" + claimed + " fired=" + fired + " ex=" + ex + " diag=" + diag + " " + KD(k1));
            R.Ok(OwnDelta(k0, k1, 0, 0, 0, 0, 0, 0, 0, 0) && k1.Runs == k0.Runs && k1.Steps == k0.Steps && k1.Hits == k0.Hits && k1.Declined == k0.Declined && k1.Heals == k0.Heals && k1.HealActual == k0.HealActual && k1.StatHits == k0.StatHits && k1.TraitHits == k0.TraitHits && OthersSame(k0, k1) && OldCreateSame(k0, k1), "drift." + label + ".noRunsNoStepsNoHitsNoOwnCountersNoPrimitive.oldZero", KD(k1));
            R.Ok(FindSlot(ctx, 0, ally) == 1 && ReferenceEquals(ally.Instance, instAlly) && ally.CurrentRangeAttack == r0 && ally.Has("invulnerable") == false && enemy.CurrentRangeAttack == eR0 && SameRefs(p0.Hand, handSnap) && p0.Discard.Count == 0 && SameRefs(p0.Deck, deckSnap) && SameRefs(p1.Hand, p1HandSnap) && p1.Deck.Count == p1DeckN && ctx.RandomNumbersIndex == ri0 && p0.Warlord.Health == h0Hp,
                "drift." + label + ".zeroStateChange.allyStays.zeroRng.zeroDeckShift.zeroHandShift", "slot=" + FindSlot(ctx, 0, ally) + " allyRange=" + ally.CurrentRangeAttack + " hand=" + Names(p0.Hand) + " deckN=" + p0.Deck.Count + " rngΔ=" + (ctx.RandomNumbersIndex - ri0));
            R.Ok(LogCount(ctx, "LineA.Recall") == 0 && LogCount(ctx, "ca140 recallToOwnerHand（LineA.Recall") == 0, "drift." + label + ".noHandlerLog", Tail(ctx, ev0, 4));
        }
        finally
        {
            if (restoreRt != null) restoreRt();
            lg45.chosenAbility = oCa; lg45.playersAffected = oPa; rtIdx[0].Ca = oRtCa; rtIdx[0].Pa = oRtPa;
        }
    }
    static void SectionRuntimeDrift(OwnerAssertReporter R)
    {
        DriftCase(R, "runtimeTriggerAbilityCaMismatch", delegate (CardDef c, CardDef.TriggerAbilityIndexSpec rtIdx) { rtIdx.Ca = 30; return null; });
        DriftCase(R, "runtimeTriggerAbilityPaMismatch", delegate (CardDef c, CardDef.TriggerAbilityIndexSpec rtIdx) { rtIdx.Pa = 0; return null; });
        DriftCase(R, "runtimeAbilityHealColumnInjected", delegate (CardDef c, CardDef.TriggerAbilityIndexSpec rtIdx)
        {
            var fi = FieldOf("_abilityHeals"); var orig = (CardDef.AbilityHealSpec[])fi.GetValue(c);
            var rows = new CardDef.AbilityHealSpec[(orig == null ? 0 : orig.Length) + 1]; if (orig != null) Array.Copy(orig, rows, orig.Length);
            rows[rows.Length - 1] = new CardDef.AbilityHealSpec { Ab = 0, Lg = 0, Min = 2, Max = 2, ValueOptions = 0 };
            fi.SetValue(c, rows);
            return delegate { fi.SetValue(c, orig); };
        });
        DriftCase(R, "runtimeAbilityManaColumnInjected", delegate (CardDef c, CardDef.TriggerAbilityIndexSpec rtIdx)
        {
            var fi = FieldOf("_abilityManaBuffs"); var orig = (CardDef.AbilityManaBuffSpec[])fi.GetValue(c);
            var rows = new CardDef.AbilityManaBuffSpec[(orig == null ? 0 : orig.Length) + 1]; if (orig != null) Array.Copy(orig, rows, orig.Length);
            rows[rows.Length - 1] = new CardDef.AbilityManaBuffSpec { Ab = 0, Lg = 0, ManaAmount = 1, FriendlyPlayer = 1, CreateMana = 1, RefillMana = 1 };
            fi.SetValue(c, rows);
            return delegate { fi.SetValue(c, orig); };
        });
        DriftCase(R, "runtimeAbilityDamageRowInjected", delegate (CardDef c, CardDef.TriggerAbilityIndexSpec rtIdx)
        {
            // 运行期 abilityDamage 对 truth 每行都有投影行（全零也落）⇒ 原表已有 (0,0)；改那一行的字段（不能 append 重复，AbilityDamageAt 取首条）。
            var row = c.AbilityDamageAt(0, 0);
            if (row == null) return null;
            int oMin = row.Min, oMax = row.Max, oType = row.Type, oVo = row.ValueOptions;
            row.Min = 1; row.Max = 1; row.Type = 0; row.ValueOptions = 0;
            return delegate { row.Min = oMin; row.Max = oMax; row.Type = oType; row.ValueOptions = oVo; };
        });
        ResetAll();
        var tl45 = Get(IdTl45); var s = RuleCore.StructuredAtomRowComposerSnapshotForTest(tl45);
        R.Ok(tl45 != null && RuleCore.StructuredAtomOwnsRowComposerTacticForTest(tl45) && s != null && s.Length == 1 && string.Join("/", s[0].StepKinds) == "AddTrait/AddStats" && RuleCore.StructuredAtomRowComposerDriftForTest == 0 && OursZero(Now()) && s[0].StepCa[0] == 30, "drift.restored.baselineTL45AddTrait+AddStats.zeroDrift.ownZero", RuleCore.StructuredAtomRowComposerRecallFrameDiagForTest(tl45) + " " + KD(Now()));
    }

    public static void Run()
    {
        var R = new OwnerAssertReporter(Tag);
        try
        {
            _pool = CardDatabase.Load(); CardAbilitiesTruth.WarmUp();
            if (_pool == null || _pool.Count == 0 || !CardAbilitiesTruth.IsLoaded) { R.Ok(false, "host.load", "pool/truth missing"); R.Finish(); return; }
            R.Section("DATA", delegate { SectionData(R); });
            R.Section("DECODE_SYNTH", delegate { SectionDecodeSynth(R); });
            R.Section("EXEC_TRUTH", delegate { SectionExecTruth(R); });
            R.Section("EXEC_SYNTH", delegate { SectionExecSynth(R); });
            R.Section("NATURAL_COMBO", delegate { SectionNaturalCombos(R); });
            R.Section("DRIFT_RUNTIME", delegate { SectionRuntimeDrift(R); });
        }
        catch (Exception e) { R.Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace); }
        finally { ResetAll(); }
        R.Finish();
    }
}
