// B567_AtomCostChange2_Assert.cs — 会话516 · 线 costchange2：改费能力第二波（通用扩面；同帧 trigger0_tactic_costchange_bulk 内三类能力）
//
// 被测（产品 Core/StructuredAbility_AtomComposer_TacticCostChange2.cs 新增 + TacticCostChange.cs 同帧接线）：
//   A. TacticCostChange.HandBuffCost（私有适配器 costchange_timed_handbuff）：ca50 buffHand · cardEffect bt2 固定减费(<0) · untilEndOfTurn=1 · limitedUses/numberOfUses=1/1 · pa∈{0,10,20} · ta50 己方手牌部队；
//      落点唯一原语 RunHandBuffRowOfEnchantment（B115_W20，会话515 R1/R1b 修后）；逻辑级 pa/targetCriteria(ta0 any)/buff bt2 只作休眠残键入闸，⛔ 不施加。
//   B. TacticCostChange.PrevFilteredCost（私有适配器 costchange_ta150_prev_filtered）：ca30 buffEffect bt2 固定 costChange · ta150 previousAbilityFiltered；
//      上一跳生产者 = 同一 ability 前序 ca0 ta==any 牌库顶抽（LineA.DrawExpanded top）——Dispatch 执行前按原版 GetNextCardsInDeck 口径快照牌库顶 N 张（含所属方），
//      再逐张过既有唯一判据 CountEval.CardPoolCandidatePasses → TargetCriteriaEval.MatchesRawCard，复用唯一原语 CostChangePinCard 钉费；无前序生产者整卡拒认（不读陈旧表）。
//   C. 私有优先路由 + 同帧封闭放宽：ca30 bt2 先问本族 TacticCostChangeBuffHandler（不被内置 AddStats/Trait 的 bt1/bt3 前导误挡 pa≠0；原版 ca30 bt2 不读 pa）；
//      ca0 ta65/top 同行唯一非中性残块为可严格解码的 bt2 休眠 buff 时，复用既有 LineADrawExpandedHandler 同一实例执行（休眠 buff 只入闸不施加）。
// 夹具：真池 CardDatabase.Load + live truth；真 PlayCard 自然打出四张卡（cbc Brood Progenitor 隐藏 / 3e9960 Convoke the Circle / b3dce3 High King of Fenris 隐藏 / SAU58 Implacable Conqueror）。
// 仅 Editor/ownerprobe L1 实现级自测；不是原版动态对拍/批验收。不跑 Unity/游戏/git，不改 truth/台账/Resources/旧断言。
using System;
using System.Collections.Generic;
using System.Text;
using RuleEngine;

public static class B567_AtomCostChange2_Assert
{
    const string Tag = "B567CC2";
    const int SeedBase = 567000;
    const string CBC = "cbc9d98e39cc7fb4fa6f94c7e69bda18";
    const string CONV = "3e99603a7b7b2c54c8f1ad40250ee2ae";
    const string HK = "b3dce3f10cc118541910156ec8da1d9b";
    const string SAU58 = "SAU58";
    const string TYRN = "6e4f9040e8cc59641a32f29e33ea4cbc";
    const string K_RECALL = "LineA.Recall";
    const string K_COST = "TacticCostChange.BuffEffectCost";
    const string K_DRAWEXP = "LineA.DrawExpanded";
    const string K_CREATE = "LineA.CreateFixed";
    const string K_HB = "TacticCostChange.HandBuffCost";
    const string K_PREV = "TacticCostChange.PrevFilteredCost";

    // 会话516 基线（logs/scan_baseline.out；改动前 mirror ownerprobe 实测）：v23 composer 既有 58 卡逐字 kinds。本波新增不得改动其中任何一条。
    static readonly string[][] Baseline58 = new[]
    {
        new[] { "ASH39", "AddTrait/LineA.Stun" }, new[] { "ASH49", "TacticDamageBulk.Damage" }, new[] { "ASH50", "Heal/AddTrait" }, new[] { "ASH36", "LineA.Recall/TacticCostChange.BuffEffectCost" },
        new[] { "9c3562ffa183ede41b1626d9c9dc1e2f", "LineA.SummonFixed" }, new[] { "e59ac9e46f4ea804784e954c3b820e77", "LineA.SummonFixed/LineA.SummonFixed" },
        new[] { "d3e99cb18b8cbba4081486f57f510f75", "TacticDamageBulk.Damage" }, new[] { "AM39", "TacticDamageBulk.Damage" }, new[] { "cc11838649ff68a40b7d5d2b9fccd2bc", "BuffOthers2.AddStats/TacticUtility.ResetDuty" },
        new[] { "AM47", "TacticUtility.ResetDuty/LineA.DrawExpanded" }, new[] { "BL44", "AddTrait/AddTrait" }, new[] { "453b0e8f88e094a17866a6979f389ef5", "TacticDamageBulk.Damage" }, new[] { "BL52", "TacticDamageBulk.Damage" },
        new[] { "DA58", "LineA.Destroy/LineA.BuffMana/LineA.BuffMana" }, new[] { "DA59", "LineA.BuffMana/LineA.BuffMana" }, new[] { "DA41", "Heal/LineA.BuffMana" },
        new[] { "a84a5b49f0ca9144585058db6987c2a0", "TacticDamageBulk.Damage" }, new[] { "7c45a641ec845994097d185af58715f6", "LineA.Recall/TacticCostChange.BuffEffectCost" },
        new[] { "9e0eecf8cb9a8df49bf18cc5d9051109", "BuffOthers2.AddStats/BuffOthers2.AddStats" }, new[] { "24fcaf45556573549b922c06cad3aa2c", "LineA.Destroy/LineA.Stun" },
        new[] { "708c0306e73fd494eb0f718ddaeea48a", "TacticDamageBulk.Damage" }, new[] { "EC37", "LineA.FixedDamage/LineA.Draw" }, new[] { "GSC40", "TacticDamageBulk.Damage" },
        new[] { "f45dd53721b645b4ab45d334edb986af", "TacticDamageBulk.Damage" }, new[] { "461354d98aa5e3142afa4eb4922e5456", "BuffOthers3.AddStats/BuffOthers3.AddStats" },
        new[] { "SAU56", "LineA.Destroy/TacticDamageBulk.Damage" }, new[] { "27a4b748a7bf358499f038aa09895ead", "LineA.Reanimate" }, new[] { "SAU41", "LineA.Reanimate" }, new[] { "SAU49", "LineA.Reanimate" },
        new[] { "SAU43", "AddTrait/LineA.RemoveTrait/LineA.RemoveTrait" }, new[] { "SAU46", "LineA.SummonFixed/LineA.SummonFixed/LineA.VfxOnly" }, new[] { "GOF99", "TacticDamageBulk.Damage/LineA.RemoveTrait" },
        new[] { "e3d67d86f73f7564eb0bf886ec848af6", "LineA.FixedDamage/BuffOthers2.AddStats" }, new[] { "GOF53", "TacticUtility.HandBuffCost" }, new[] { "GOF32", "TacticDamageBulk.Damage" },
        new[] { "GOF35", "BuffOthers2.AddTrait/BuffOthers2.AddStats" }, new[] { "GOF36", "BuffOthers3.AddTrait/BuffOthers3.AddTrait" }, new[] { "GOF44", "TacticDamageBulk.Damage" }, new[] { "SOR75", "AddTrait/Heal" },
        new[] { "SOR46", "AddTrait/AddTrait" }, new[] { "SOR61", "TacticUtility.HandBuffCost" }, new[] { "SOR60", "AddStats/AddStats/LineA.BuffMana" }, new[] { "SOR52", "TacticDamageBulk.Damage" },
        new[] { "e3b5735d801fcbd49aa8d3975a5b0c31", "LineA.FixedDamage/BuffOthers2.AddTrait" }, new[] { "f8260229254a09746af6d9ff7a9b0b54", "BuffOthers2.AddStats/BuffOthers2.AddStats/LineA.CreateFixed" },
        new[] { "9f75a6fe11922eb409ffbad4ecdeb405", "BuffOthers2.AddStats/BuffOthers2.AddTrait" }, new[] { "TAU45", "LineA.Stun/AddTrait" }, new[] { "TL45", "AddTrait/AddStats" }, new[] { "TL43", "Heal/AddStats" },
        new[] { "468db99b4b10d0745bab346df37d3fb2", "TacticDamageBulk.Damage" }, new[] { "TL46", "TacticDamageBulk.Damage" }, new[] { "760bd3afde513774d96d6492f995fd37", "LineA.FixedDamage/BuffOthers2.AddStats" },
        new[] { "UM62", "TacticCostChange.BuffEffectCost/LineA.DrawExpanded" }, new[] { "UM37", "TacticDamageBulk.Damage" }, new[] { "UM42", "AddTrait/AddStats" }, new[] { "UM54", "AddStats/AddTrait" },
        new[] { "55b8e3d2040f86d4190ffb1a91abb5ed", "BuffOthers3.AddTrait/BuffOthers3.AddStats" }, new[] { "UM34", "TacticDamageBulk.Damage" },
    };
    // 本波新增认领（truth 行序 kinds）：58 → 62；旧 58 卡仍全部在列且 kinds 逐字不变。
    static readonly string[] NewClaimIds = { CBC, CONV, HK, SAU58 };
    static readonly string[] NewClaimKinds = { K_CREATE + "/" + K_HB, K_DRAWEXP + "/" + K_PREV, K_DRAWEXP + "/" + K_COST, K_COST + "/" + K_DRAWEXP };
    // 会话516 范围更新（76 卡合并世界）：除本帧自有 4 张外，其余 14 张为同波他线正当认领（costchange2 之外的 buffothers3b/draw_next/damage_next/eventctx），逐 id+kinds 钉死；全池 58+4+14=76。
    // 会话517 Wave2 最小原位适配（P-DRAW/P-DMG/P-SELF 三试点合并实测）：仍 76 = 基线58 + 本帧自有新 4 + 他线 14；他线 PeerClaimKinds 中 6 项 kinds 换主——ASH53/SOR58/dcbd2852…/c4ff2790… LineA.DrawExpanded→Draw（P-DRAW）；GOF30 TacticDamageBulk.Damage/TacticDamageNext.StunDormant→Damage/Stun、GSC59 TacticDamageNext.HandScaledDamage→Damage（P-DMG）；本帧自有 4 项与其余 8 项逐字不变（peerOk 仍 14）。
    static readonly System.Collections.Generic.Dictionary<string, string> PeerClaimKinds = new System.Collections.Generic.Dictionary<string, string>(StringComparer.Ordinal)
    {
        { "508002f5d7ee54f4686aefa2e6adce41", "BuffOthers3.AddStats/BuffOthers3.AddTrait" },
        { "8425b809e9e64e24f9035f709f5aaee4", "BuffOthers3.AddStats/BuffOthers3.AddTrait/BuffOthers3.AddStats" },
        { "9f4e1b7ea9f00da458c6a859a4e958c8", "BuffOthers3.AddStats/BuffOthers3.AddTrait" },
        { "ASH53", "Draw" },
        { "EC40", "LineA.FixedDamage/EventCtx.FollowUpSchedule" },
        { "GOF30", "Damage/Stun" },
        { "GSC59", "Damage" },
        { "SOR58", "Draw" },
        { "UM39", "EventCtx.FollowUpSchedule" },
        { "b14d1db2b0730d649b3bec35af100363", "BuffOthers3.AddTrait" },
        { "c4ff279078605aa42942c8dd16b77147", "Draw" },
        { "dcbd28525888ce54aaa93a47ba4de1e6", "Draw" },
        { "e874c2bd84895e64694daa44bd5fd5c2", "BuffOthers3.AddStats" },
        { "ef596edae1828bd46bfc4348535a3acc", "BuffOthers3.AddTrait/BuffOthers3.AddStats" },
    };

    static int ORuns { get { return RuleCore.StructuredTacticCostChangeRunsForTest; } }
    static int OSteps { get { return RuleCore.StructuredTacticCostChangeStepsForTest; } }
    static int OHits { get { return RuleCore.StructuredTacticCostChangeHitsForTest; } }
    static int ODeclined { get { return RuleCore.StructuredTacticCostChangeDeclinedForTest; } }
    static int ODrift { get { return RuleCore.StructuredTacticCostChangeDriftRejectsForTest; } }
    static int OPinned { get { return RuleCore.StructuredTacticCostChangeCardsPinnedForTest; } }
    static void ResetAll() { RuleCore.ResetStructuredAtomRowComposerForTest(); }

    sealed class Kit
    {
        public int ORuns, OSteps, OHits, ODeclined, ODrift, OPinned, HbRows, HbApplied, PrevRows, PrevSeen, PrevPinned, Relaxed;
        public int BRuns, BSteps, BHits, BDeclined, BDrift, BHeals, BHealActual, BStatHits, BTraitHits;
        public int CRows, CRounds, CLanded, COverflow, DrawRows, DrawTops, DrawTutors, UtilRuns, UtilHits, UtilHbHits, UtilSteps, UtilDrift;
        public int OldExec, OldApplied, OldSteps, OldDeclined, OldDrift;
    }
    static Kit Now()
    {
        return new Kit
        {
            ORuns = ORuns, OSteps = OSteps, OHits = OHits, ODeclined = ODeclined, ODrift = ODrift, OPinned = OPinned,
            HbRows = RuleCore.StructuredTacticCostChangeHandBuffRowsForTest, HbApplied = RuleCore.StructuredTacticCostChangeHandBuffAppliedForTest,
            PrevRows = RuleCore.StructuredTacticCostChangePrevRowsForTest, PrevSeen = RuleCore.StructuredTacticCostChangePrevSeenForTest, PrevPinned = RuleCore.StructuredTacticCostChangePrevPinnedForTest, Relaxed = RuleCore.StructuredTacticCostChangeRelaxedDrawDecodesForTest,
            BRuns = RuleCore.StructuredAtomRowComposerRunsForTest, BSteps = RuleCore.StructuredAtomRowComposerStepsForTest, BHits = RuleCore.StructuredAtomRowComposerHitsForTest,
            BDeclined = RuleCore.StructuredAtomRowComposerDeclinedForTest, BDrift = RuleCore.StructuredAtomRowComposerDriftForTest, BHeals = RuleCore.StructuredAtomRowComposerHealsForTest,
            BHealActual = RuleCore.StructuredAtomRowComposerHealActualForTest, BStatHits = RuleCore.StructuredAtomRowComposerStatHitsForTest, BTraitHits = RuleCore.StructuredAtomRowComposerTraitHitsForTest,
            CRows = RuleCore.StructuredAtomRowComposerCreateRowsForTest, CRounds = RuleCore.StructuredAtomRowComposerCreateRoundsForTest, CLanded = RuleCore.StructuredAtomRowComposerCreateLandedForTest, COverflow = RuleCore.StructuredAtomRowComposerCreateOverflowForTest,
            DrawRows = RuleCore.StructuredAtomRowComposerDrawExpandedRowsForTest, DrawTops = RuleCore.StructuredAtomRowComposerDrawExpandedTopDrawsForTest, DrawTutors = RuleCore.StructuredAtomRowComposerDrawExpandedTutorDrawsForTest,
            UtilRuns = RuleCore.StructuredTacticUtilityRunsForTest, UtilHits = RuleCore.StructuredTacticUtilityHitsForTest, UtilHbHits = RuleCore.StructuredTacticUtilityHandBuffHitsForTest, UtilSteps = RuleCore.StructuredTacticUtilityStepsForTest, UtilDrift = RuleCore.StructuredTacticUtilityDriftRejectsForTest,
            OldExec = RuleCore.StructuredAtomExecutionsForTest, OldApplied = RuleCore.StructuredAtomAppliedForTest, OldSteps = RuleCore.StructuredAtomStepsForTest, OldDeclined = RuleCore.StructuredAtomDeclinedForTest, OldDrift = RuleCore.StructuredAtomDriftRejectsForTest,
        };
    }
    static bool BuiltinSame(Kit a, Kit b)
    {
        return a.BRuns == b.BRuns && a.BSteps == b.BSteps && a.BHits == b.BHits && a.BDeclined == b.BDeclined && a.BDrift == b.BDrift && a.BHeals == b.BHeals && a.BHealActual == b.BHealActual && a.BStatHits == b.BStatHits && a.BTraitHits == b.BTraitHits;
    }
    static bool BuiltinExecSame(Kit a, Kit b)
    {
        return a.BRuns == b.BRuns && a.BSteps == b.BSteps && a.BHits == b.BHits && a.BDeclined == b.BDeclined && a.BHeals == b.BHeals && a.BHealActual == b.BHealActual && a.BStatHits == b.BStatHits && a.BTraitHits == b.BTraitHits;
    }
    static bool OldSame(Kit a, Kit b) { return a.OldExec == b.OldExec && a.OldApplied == b.OldApplied && a.OldSteps == b.OldSteps && a.OldDeclined == b.OldDeclined && a.OldDrift == b.OldDrift; }
    static bool UtilSame(Kit a, Kit b) { return a.UtilRuns == b.UtilRuns && a.UtilHits == b.UtilHits && a.UtilHbHits == b.UtilHbHits && a.UtilSteps == b.UtilSteps && a.UtilDrift == b.UtilDrift; }
    static bool CreateSame(Kit a, Kit b) { return a.CRows == b.CRows && a.CRounds == b.CRounds && a.CLanded == b.CLanded && a.COverflow == b.COverflow; }
    static bool OwnZero(Kit a) { return a.ORuns == 0 && a.OSteps == 0 && a.OHits == 0 && a.ODeclined == 0 && a.ODrift == 0 && a.OPinned == 0 && a.HbRows == 0 && a.HbApplied == 0 && a.PrevRows == 0 && a.PrevSeen == 0 && a.PrevPinned == 0 && a.Relaxed == 0; }
    static string Signed(int d) { return (d >= 0 ? "+" : "") + d; }
    static string KD(Kit b, Kit a)
    {
        return "own[runs" + Signed(a.ORuns - b.ORuns) + " steps" + Signed(a.OSteps - b.OSteps) + " hits" + Signed(a.OHits - b.OHits) + " declined" + Signed(a.ODeclined - b.ODeclined) + " drift" + Signed(a.ODrift - b.ODrift) + " pinned" + Signed(a.OPinned - b.OPinned)
            + " hbRows" + Signed(a.HbRows - b.HbRows) + " hbApplied" + Signed(a.HbApplied - b.HbApplied) + " prevRows" + Signed(a.PrevRows - b.PrevRows) + " prevSeen" + Signed(a.PrevSeen - b.PrevSeen) + " prevPinned" + Signed(a.PrevPinned - b.PrevPinned) + " relaxed" + Signed(a.Relaxed - b.Relaxed) + "]"
            + " builtinSame=" + BuiltinSame(b, a) + " oldSame=" + OldSame(b, a) + " utilSame=" + UtilSame(b, a) + " create[rows" + Signed(a.CRows - b.CRows) + " rounds" + Signed(a.CRounds - b.CRounds) + " landed" + Signed(a.CLanded - b.CLanded) + "] drawExp[rows" + Signed(a.DrawRows - b.DrawRows) + " top" + Signed(a.DrawTops - b.DrawTops) + " tutors" + Signed(a.DrawTutors - b.DrawTutors) + "]";
    }

    // ── 夹具（真池 + 合成督军）──────────────────────────────────────────────────────────────────────────────────
    static CardDef Get(List<CardDef> pool, string id) { if (pool == null) return null; for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].Id == id) return pool[i]; return null; }
    static CardDef Hero(string id) { return new CardDef(id, id, "hero", "", null, "Test", 0, 0, 30, 0, null, subtype: "Warlord"); }
    static BattleContext Ctx(List<CardDef> pool, int seed)
    {
        var ctx = RuleCore.NewBattle(new List<CardDef> { Hero("B567_HERO0") }, new List<CardDef> { Hero("B567_HERO1") }, seed: seed, shuffle: false, cardPool: pool);
        RuleCore.PumpActionQueues(ctx);
        for (int p = 0; p < 2; p++) { ctx.Players[p].Hand.Clear(); ctx.Players[p].Deck.Clear(); ctx.Players[p].Discard.Clear(); ctx.Players[p].Energy = 20; ctx.Players[p].MaxEnergy = 20; }
        ctx.Active = 0; return ctx;
    }
    static void Pump(BattleContext ctx) { RuleCore.PumpActionQueues(ctx); }
    static int FreeSlot(BattleContext ctx, int p) { for (int s = 0; s < BoardSpec.Size; s++) if (s != BoardSpec.WarlordSlot && ctx.Players[p].Board[s] == null) return s; return -1; }
    static CardInstance FindHandInstById(BattleContext ctx, int p, int instId) { var h = ctx.Players[p].Hand; for (int i = 0; i < h.Count; i++) if (h[i] != null && h[i].Id == instId) return h[i]; return null; }
    static CardInstance FindHandByCard(BattleContext ctx, int p, string cardId) { var h = ctx.Players[p].Hand; for (int i = 0; i < h.Count; i++) if (h[i] != null && h[i].Card != null && h[i].Card.Id == cardId) return h[i]; return null; }
    static string ModText(BattleContext ctx) { var sb = new StringBuilder(); for (int i = 0; i < ctx.CostMods.Count; i++) { var m = ctx.CostMods[i]; if (i > 0) sb.Append(" | "); sb.Append("pin=").Append(m.HandInstanceId).Append(" d=").Append(m.Delta).Append(" exp=").Append(m.ExpireTurn).Append(" tag=").Append(m.Tag ?? "null"); } return "n=" + ctx.CostMods.Count + " [" + sb + "]"; }
    static string RecText(BattleContext ctx, int p) { var sb = new StringBuilder(); var recs = ctx.Players[p].HandEffectRecords; for (int i = 0; i < recs.Count; i++) { var r = recs[i]; if (i > 0) sb.Append(" | "); sb.Append("rid=").Append(r.RecordId).Append(" src=").Append(r.Source).Append(" cs=").Append(r.CasterSide).Append(" uses=").Append(r.Uses == null ? "null" : ("L" + r.Uses.Limited + ":" + r.Uses.Left + "/" + r.Uses.Max)).Append(" spec=").Append(r.Spec != null ? ("bt" + r.Spec.BuffType + "/d" + r.Spec.CostChange + "/eot" + r.Spec.UntilEndOfTurn + "/lim" + r.Spec.LimitedUses + "/n" + r.Spec.NumberOfUses + "/pa" + r.Spec.PlayersAffected) : "null"); } return "recs" + p + "=" + recs.Count + " {" + sb + "}"; }
    static string HandText(BattleContext ctx, int p) { var sb = new StringBuilder(); var h = ctx.Players[p].Hand; for (int i = 0; i < h.Count; i++) { var x = h[i]; if (x == null) continue; if (sb.Length > 0) sb.Append(", "); sb.Append("#").Append(x.Id).Append(" ").Append(x.Card.Id).Append("(").Append(x.Card.Cost).Append("->").Append(RuleCore.CostOf(ctx, p, x)).Append(") he=").Append(x.HandEffects.Count); } return "hand" + p + "[" + sb + "]"; }
    /// <summary>按份 CostMod 精确核对：钉在该实例上、delta、到期回合、Tag=既有 StructuredCostBuffTag、Key="*"、Player=HandOf 的条数。</summary>
    static bool HasCostBuffPin(BattleContext ctx, int instId, int delta, int expire, int expectedCount)
    {
        int n = 0; for (int i = 0; i < ctx.CostMods.Count; i++) { var m = ctx.CostMods[i]; if (m == null || m.HandInstanceId != instId) continue; n++; if (m.Delta != delta || m.ExpireTurn != expire || !string.Equals(m.Tag, RuleCore.StructuredCostBuffTag, StringComparison.Ordinal) || m.Key != "*" || m.Player != m.HandOf) return false; }
        return n == expectedCount;
    }
    /// <summary>按份 CostMod 核对（B115 手牌限次原语 Tag 前缀 + delta + expire + 条数）。</summary>
    static bool HasHandBuffPin(BattleContext ctx, int instId, int delta, int expire, string tagPrefix, int expectedCount)
    {
        int n = 0; for (int i = 0; i < ctx.CostMods.Count; i++) { var m = ctx.CostMods[i]; if (m == null || m.HandInstanceId != instId) continue; n++; if (m.Delta != delta || m.ExpireTurn != expire || m.Tag == null || !m.Tag.StartsWith(tagPrefix, StringComparison.Ordinal) || m.Key != "*" || m.Player != m.HandOf) return false; }
        return n == expectedCount;
    }
    static int PinCount(BattleContext ctx, int instId) { int n = 0; for (int i = 0; i < ctx.CostMods.Count; i++) if (ctx.CostMods[i] != null && ctx.CostMods[i].HandInstanceId == instId) n++; return n; }

    // ==================================================================================================
    //  DATA：live truth 形状 / 四卡真解码 / 全池天然认领（58→62）/ 旧 owner 让路 / 未闭合候选保持不认领
    // ==================================================================================================
    static void SectionData(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetAll(); Kit k0 = Now();
        var dc = Get(pool, CBC); var dv = Get(pool, CONV); var dh = Get(pool, HK); var ds = Get(pool, SAU58);
        var tc = CardAbilitiesTruth.Find(CBC); var tv = CardAbilitiesTruth.Find(CONV); var th = CardAbilitiesTruth.Find(HK); var ts = CardAbilitiesTruth.Find(SAU58);
        R.Ok(pool != null && pool.Count >= 1100 && dc != null && dv != null && dh != null && ds != null && tc != null && tv != null && th != null && ts != null,
            "DATA.host.liveCardsPresent", "pool=" + (pool != null ? pool.Count : -1) + " cbc=" + (dc != null) + " conv=" + (dv != null) + " hk=" + (dh != null) + " sau58=" + (ds != null));
        if (dc == null || dv == null || dh == null || ds == null || tc == null || tv == null || th == null || ts == null) return;
        R.Ok(dc.Cost == 1 && dc.Type == "tactic" && dv.Cost == 2 && dv.Type == "tactic" && dh.Cost == 2 && dh.Type == "tactic" && ds.Cost == 5 && ds.Type == "tactic" && Get(pool, "TL4") != null && Get(pool, "TL4").Cost == 2 && Get(pool, TYRN) != null && Get(pool, TYRN).Cost == 10,
            "DATA.live.printedCosts.cbc1_convoke2_hk2_sau58_5_tl4_2_tyrnak10", "cbc=" + dc.Cost + " conv=" + dv.Cost + " hk=" + dh.Cost + " sau58=" + ds.Cost);
        // ── truth 精确形状 ──
        var cb = tc.abilities[0].logic[1].handBuff; var cbb = tc.abilities[0].logic[1].buff; var cbh = cb != null ? cb.cardEffect : null; var cbcrit = cb != null ? cb.targetCriteria : null;
        bool tCbc = tc.cardType == 20 && tc.abilities.Length == 1 && tc.abilities[0].trigger == 0 && tc.abilities[0].logic.Length == 2
            && tc.abilities[0].logic[0].chosenAbility == 100 && tc.abilities[0].logic[0].playersAffected == 10 && tc.abilities[0].logic[0].summon != null && tc.abilities[0].logic[0].summon.unitsToSummon != null && tc.abilities[0].logic[0].summon.unitsToSummon.Length == 1 && tc.abilities[0].logic[0].summon.unitsToSummon[0] == "TL4"
            && tc.abilities[0].logic[1].chosenAbility == 50 && tc.abilities[0].logic[1].playersAffected == 10 && cbb != null && cbb.buffType == 2 && cbb.costChange == -1 && cbb.untilEndOfTurn == 1
            && cb != null && cb.playersAffected == 10 && cb.limitedUses == 1 && cb.numberOfUses == 1 && cbh != null && cbh.buffType == 2 && cbh.costChange == -1 && cbh.untilEndOfTurn == 1 && cbcrit != null && cbcrit.targetsAffected == 50 && cbcrit.friendlyUnits == 1 && cbcrit.includeMinions == 1 && cbcrit.includeSpells == 0 && tc.cardTraits != null && tc.cardTraits.Length == 1 && tc.cardTraits[0]._trait == 5;
        R.Ok(tCbc, "DATA.truth.cbc.createTL4_then_timedLimitedHandBuffMinus1_withDormantPa10BuffAndAnyCriteria", "rows=" + tc.abilities[0].logic.Length);
        var vl0 = tv.abilities[0].logic[0]; var vl1 = tv.abilities[0].logic[1]; var vc = vl1.targetCriteria; var vb = vl1.buff;
        bool tConv = tv.cardType == 20 && tv.abilities.Length == 1 && tv.abilities[0].trigger == 0 && tv.abilities[0].logic.Length == 2
            && vl0.chosenAbility == 0 && vl0.playersAffected == 10 && vl0.furtherMultiplier == 3 && (vl0.targetCriteria == null || vl0.targetCriteria.targetsAffected == 0)
            && vl1.chosenAbility == 30 && vl1.playersAffected == 10 && vl1.furtherMultiplier == 0 && vc != null && vc.targetsAffected == 150 && vc.friendlyUnits == 1 && vc.enemyUnits == 0 && vc.includeMinions == 1 && vc.includeSpells == 1 && vc.maxTargets == 0 && vc.keywordFilter == 0 && vb != null && vb.buffType == 2 && vb.costChange == -3 && vb.untilEndOfTurn == 0;
        R.Ok(tConv, "DATA.truth.convoke.drawTop3_then_ta150_previousAbilityFiltered_minus3_permanent", "rows=" + tv.abilities[0].logic.Length);
        var hl0 = th.abilities[0].logic[0]; var hl1 = th.abilities[0].logic[1]; var hc = hl1.targetCriteria; var hb = hl1.buff;
        bool tHk = th.cardType == 20 && th.abilities.Length == 1 && th.abilities[0].trigger == 0 && th.abilities[0].logic.Length == 2
            && hl0.chosenAbility == 0 && hl0.playersAffected == 10 && hl0.targetCriteria != null && hl0.targetCriteria.targetsAffected == 65 && hl0.targetCriteria.friendlyUnits == 1 && hl0.targetCriteria.includeMinions == 1 && hl0.targetCriteria.maxTargets == 1
            && hl1.chosenAbility == 30 && hl1.playersAffected == 10 && hc != null && hc.targetsAffected == 50 && hc.friendlyUnits == 1 && hc.includeMinions == 1 && hc.filterSpecificCards != null && hc.filterSpecificCards.Length == 1 && hc.filterSpecificCards[0] == TYRN && hb != null && hb.buffType == 2 && hb.costChange == -1
            && th.cardTraits != null && th.cardTraits.Length == 1 && th.cardTraits[0]._trait == 5;
        R.Ok(tHk, "DATA.truth.highKing.tutorDrawMinion_then_ta50_whiteListTyrnak_minus1", "rows=" + th.abilities[0].logic.Length);
        var sl0 = ts.abilities[0].logic[0]; var sl1 = ts.abilities[0].logic[1]; var sc0 = sl0.targetCriteria; var sb0 = sl0.buff; var sc1 = sl1.targetCriteria; var sb1 = sl1.buff;
        bool tSau = ts.cardType == 20 && ts.abilities.Length == 1 && ts.abilities[0].trigger == 0 && ts.abilities[0].logic.Length == 2
            && sl0.chosenAbility == 30 && sl0.playersAffected == 0 && sc0 != null && sc0.targetsAffected == 65 && sc0.friendlyUnits == 1 && sc0.includeMinions == 1 && sb0 != null && sb0.buffType == 2 && sb0.costChange == -2 && sb0.untilEndOfTurn == 0
            && sl1.chosenAbility == 0 && sl1.playersAffected == 10 && sc1 != null && sc1.targetsAffected == 65 && sc1.friendlyUnits == 1 && sc1.includeMinions == 1 && sc1.maxTargets == 1 && sb1 != null && sb1.buffType == 2 && sb1.costChange == -2 && sb1.untilEndOfTurn == 0;
        R.Ok(tSau, "DATA.truth.sau58.deckTroopsMinus2_then_tutorDrawMinion_with_dormantBuffMinus2_residue", "rows=" + ts.abilities[0].logic.Length);

        // ── 四卡真解码（与生产同一帧）──
        string why;
        var sc = RuleCore.TacticCostChangeDecodeSnapshotForTest(tc, out why);
        R.Ok(sc != null && sc.CardId == CBC && sc.FrameKey == "trigger0_tactic_costchange_bulk" && sc.RowCount == 2 && sc.CardType == 20 && sc.MaxTargets == 1
            && sc.Kind[0] == K_CREATE && sc.Ca[0] == 100 && sc.Kind[1] == K_HB && sc.Ca[1] == 50 && sc.TargetShape[1] == "costchange_timed_handbuff"
            && sc.HandCostChange[1] == -1 && sc.HandUntilEot[1] == 1 && sc.HandLimitedUses[1] == 1 && sc.HandNumberOfUses[1] == 1 && sc.HandPlayersAffected[1] == 10
            && sc.HandLogicPa[1] == 10 && sc.HandLogicCriteriaTa[1] == 0 && sc.HandDormantBuffType[1] == 2 && sc.HandDormantBuffDelta[1] == -1 && sc.HandDormantBuffEot[1] == 1,
            "DATA.decode.cbc.createFixedThenHandBuffCost_timedLimited_minus1_pa10_dormantResiduesGated", sc == null ? ("null why=" + why) : ("kinds=" + sc.Kind[0] + "/" + sc.Kind[1] + " hb=" + sc.HandCostChange[1] + " eot" + sc.HandUntilEot[1] + " lim" + sc.HandLimitedUses[1] + "/" + sc.HandNumberOfUses[1] + " pa" + sc.HandPlayersAffected[1] + " dormLogicPa" + sc.HandLogicPa[1] + " dormBuff" + sc.HandDormantBuffType[1] + "/" + sc.HandDormantBuffDelta[1] + "/" + sc.HandDormantBuffEot[1]));
        var sv = RuleCore.TacticCostChangeDecodeSnapshotForTest(tv, out why);
        R.Ok(sv != null && sv.CardId == CONV && sv.RowCount == 2 && sv.Kind[0] == K_DRAWEXP && sv.Ca[0] == 0 && sv.Ta[0] == 0 && sv.Kind[1] == K_PREV && sv.Ca[1] == 30 && sv.Ta[1] == 150 && sv.TargetShape[1] == "costchange_ta150_prev_filtered" && sv.Mode[1] == 2 && sv.Delta[1] == -3 && sv.ExpireEot[1] == 0 && sv.DormantPa[1] == 10,
            "DATA.decode.convoke.drawExpandedTop_then_prevFilteredCost_minus3_permanent_ta150", sv == null ? ("null why=" + why) : ("kinds=" + sv.Kind[0] + "/" + sv.Kind[1] + " ta=" + sv.Ta[0] + "/" + sv.Ta[1] + " mode1=" + sv.Mode[1] + " d=" + sv.Delta[1] + " eot=" + sv.ExpireEot[1]));
        var sh = RuleCore.TacticCostChangeDecodeSnapshotForTest(th, out why);
        R.Ok(sh != null && sh.CardId == HK && sh.RowCount == 2 && sh.MaxTargets == 1 && sh.Kind[0] == K_DRAWEXP && sh.Ca[0] == 0 && sh.Ta[0] == 65 && sh.TargetShape[0] == "linea_ca0_draw_expanded" && sh.Kind[1] == K_COST && sh.Ca[1] == 30 && sh.Ta[1] == 50 && sh.TargetShape[1] == "costchange_card_zones" && sh.Mode[1] == 0 && sh.Delta[1] == -1 && sh.ExpireEot[1] == 0 && sh.DormantPa[1] == 10,
            "DATA.decode.highKing.tutorDraw_then_existingBuffEffectCost_ta50_minus1_pa10DormantNowRouted", sh == null ? ("null why=" + why) : ("kinds=" + sh.Kind[0] + "/" + sh.Kind[1] + " ta=" + sh.Ta[0] + "/" + sh.Ta[1] + " mode1=" + sh.Mode[1] + " d=" + sh.Delta[1]));
        var ss = RuleCore.TacticCostChangeDecodeSnapshotForTest(ts, out why);
        R.Ok(ss != null && ss.CardId == SAU58 && ss.RowCount == 2 && ss.MaxTargets == 1 && ss.Kind[0] == K_COST && ss.Ca[0] == 30 && ss.Ta[0] == 65 && ss.TargetShape[0] == "costchange_card_zones" && ss.Mode[0] == 0 && ss.Delta[0] == -2 && ss.ExpireEot[0] == 0 && ss.Kind[1] == K_DRAWEXP && ss.Ca[1] == 0 && ss.Ta[1] == 65 && ss.TargetShape[1] == "linea_ca0_draw_expanded",
            "DATA.decode.sau58.buffEffectCost_ta65_minus2_then_drawExpandedTutor_dormantBuffRelaxed", ss == null ? ("null why=" + why) : ("kinds=" + ss.Kind[0] + "/" + ss.Kind[1] + " ta=" + ss.Ta[0] + "/" + ss.Ta[1] + " d=" + ss.Delta[0]));
        Kit kPure = Now();
        R.Ok(OwnZero(kPure) && kPure.ODrift == 0 && BuiltinSame(k0, kPure) && OldSame(k0, kPure) && UtilSame(k0, kPure) && CreateSame(k0, kPure) && kPure.DrawRows == k0.DrawRows && kPure.DrawTops == k0.DrawTops && kPure.DrawTutors == k0.DrawTutors, "DATA.decodePure.zeroOwnAndNewCounters.zeroDrift.zeroRngState", KD(k0, kPure));

        // ── 自然认领门（与生产同一分流，纯读）──
        ResetAll(); Kit kg0 = Now();
        bool oc = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(dc); bool ov = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(dv); bool oh = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(dh); bool os = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(ds);
        string kc = KindsOf(dc), kv = KindsOf(dv), kh = KindsOf(dh), ks = KindsOf(ds);
        Kit kg = Now();
        R.Ok(oc && ov && oh && os && kc == K_CREATE + "/" + K_HB && kv == K_DRAWEXP + "/" + K_PREV && kh == K_DRAWEXP + "/" + K_COST && ks == K_COST + "/" + K_DRAWEXP,
            "DATA.gate.naturalClaims.cbc_convoke_highKing_sau58_withExactKinds", "cbc=" + oc + "[" + kc + "] conv=" + ov + "[" + kv + "] hk=" + oh + "[" + kh + "] sau58=" + os + "[" + ks + "]");
        R.Ok(OwnZero(kg) && kg.ODrift == 0 && BuiltinSame(k0, kg) && OldSame(k0, kg) && UtilSame(k0, kg) && CreateSame(k0, kg) && kg.DrawRows == kg0.DrawRows && kg.DrawTutors == kg0.DrawTutors, "DATA.gate.pureReadOnly.zeroOwnExecCounters.zeroDrift", KD(k0, kg));

        // ── 全池枚举：58 + 4 = 62；Baseline58 逐卡 kinds 逐字不变；新增恰为四张 ──
        ResetAll(); Kit ks0 = Now();
        var claimed = new List<string>(); var kindsBad = new StringBuilder(); var missingOld = new StringBuilder();
        foreach (var c in pool)
        {
            if (c == null) continue;
            if (!RuleCore.StructuredAtomOwnsRowComposerTacticForTest(c)) continue;
            claimed.Add(c.Id);
            for (int b = 0; b < Baseline58.Length; b++)
            {
                if (Baseline58[b][0] != c.Id) continue;
                string kk = KindsOf(c);
                if (kk != Baseline58[b][1]) kindsBad.Append(c.Id).Append(':').Append(kk).Append("≠").Append(Baseline58[b][1]).Append(' ');
            }
        }
        foreach (var b in Baseline58) if (claimed.IndexOf(b[0]) < 0) missingOld.Append(b[0]).Append(' ');
        var newIds = new List<string>(); var unknown = new StringBuilder(); var newKindsBad = new StringBuilder(); int ownNewOk = 0, peerOk = 0;
        foreach (var id in claimed)
        {
            bool isOld = false; for (int b = 0; b < Baseline58.Length; b++) if (Baseline58[b][0] == id) { isOld = true; break; }
            if (isOld) continue;
            newIds.Add(id);
            int ni = Array.IndexOf(NewClaimIds, id);
            if (ni < 0)
            {
                string pk;
                if (PeerClaimKinds.TryGetValue(id, out pk)) { string pgot = KindsOf(Get(pool, id)); if (pgot == pk) peerOk++; else newKindsBad.Append(id).Append(":peerKinds=").Append(pgot).Append("≠").Append(pk).Append(' '); continue; }
                unknown.Append(id).Append(' '); continue;
            }
            string kk = KindsOf(Get(pool, id));
            if (kk != NewClaimKinds[ni]) newKindsBad.Append(id).Append(':').Append(kk).Append("≠").Append(NewClaimKinds[ni]).Append(' '); else ownNewOk++;
        }
        newIds.Sort(StringComparer.Ordinal);
        Kit ks1 = Now();
        R.Ok(claimed.Count == 76 && newIds.Count == 18 && ownNewOk == 4 && peerOk == 14 && unknown.Length == 0 && missingOld.Length == 0 && kindsBad.Length == 0 && newKindsBad.Length == 0,
            "DATA.fullPool.claimed76.baseline58KindsVerbatim.ownExactly4_costchange2.peer14_mergedLines", "claimed=" + claimed.Count + " oldMissing=[" + missingOld + "] oldKindsBad=[" + kindsBad + "] new=[" + string.Join(",", newIds) + "] ownNewOk=" + ownNewOk + "/4 peerOk=" + peerOk + "/14 newKindsBad=[" + newKindsBad + "] unknown=[" + unknown + "]");
        R.Ok(OwnZero(ks1) && ks1.ODrift == 0 && BuiltinExecSame(ks0, ks1) && (ks1.BDrift - ks0.BDrift) == 2 && OldSame(ks0, ks1) && UtilSame(ks0, ks1) && CreateSame(ks0, ks1) && ks1.DrawRows == ks0.DrawRows && ks1.DrawTutors == ks0.DrawTutors,
            "DATA.fullPoolScan.noOwnExecCounters.newCountersZero.ownDrift0.kernelDriftDeltaOnly2KnownBoundary", KD(ks0, ks1) + " kernelDriftΔ=" + (ks1.BDrift - ks0.BDrift));

        // ── 旧改费 owner 仍持有原卡（新增 ca50 timed 形与 TacticUtility 既有永久限次形互斥，不抢 GOF53/SOR61）──
        ResetAll(); Kit kl0 = Now();
        bool v18 = RuleCore.StructuredAtomOwnsCostReduceTacticForTest(Get(pool, "GOF37")) && RuleCore.StructuredAtomOwnsCostReduceTacticForTest(Get(pool, "TL41"));
        bool mhb = RuleCore.StructuredManaHandBuffOwnsTacticForTest(Get(pool, "AM40")) && RuleCore.StructuredManaHandBuffOwnsTacticForTest(Get(pool, "GSC54")) && RuleCore.StructuredManaHandBuffOwnsTacticForTest(Get(pool, "SAU60")) && RuleCore.StructuredManaHandBuffOwnsTacticForTest(Get(pool, "TL54")) && RuleCore.StructuredManaHandBuffOwnsTacticForTest(Get(pool, "UM53"));
        bool stc = RuleCore.StructuredCostBuffOwnsTacticForTest(Get(pool, "UM74")); bool g45 = RuleCore.StructuredGsc45OwnsTacticForTest(Get(pool, "GSC45"));
        string k53 = KindsOf(Get(pool, "GOF53")); string k61 = KindsOf(Get(pool, "SOR61")); Kit kl1 = Now();
        R.Ok(v18 && mhb && stc && g45 && k53 == "TacticUtility.HandBuffCost" && k61 == "TacticUtility.HandBuffCost" && OwnZero(kl1) && kl1.ODrift == 0 && BuiltinSame(kl0, kl1) && OldSame(kl0, kl1), "DATA.legacyOwners.v18_2_mhb_5_statcost_1_gsc45_1_and_utilityGOF53_SOR61Kept", "v18=" + v18 + " mhb=" + mhb + " stc=" + stc + " gsc45=" + g45 + " GOF53=" + k53 + " SOR61=" + k61);

        // ── 仍未闭合者不得被本族拉进来（含 Greatest Deeds trait980 / 其它 ta150 阻断 / 多 ability / bt12 附魔族）──
        string[] blocked = { "0544047df88d2ba4cad9c17ff080c0eb", "GSC75", "TAU48", "EC61", "AM52", "AM62", "BL56", "GOF107", "UM75", "GSC64", "DA40", "ASH44", "DA56", "GSC55", "TAU51", "TL47", "SAU55", "AM54", "GOF34", "ASH56" };
        var badBlocked = new StringBuilder(); int nBlocked = 0;
        foreach (var id in blocked)
        {
            var c = Get(pool, id); if (c == null) { badBlocked.Append(id).Append(":missing "); continue; }
            bool owns = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(c);
            string kk = owns ? KindsOf(c) : "-";
            bool ours = false; if (owns) foreach (var k in kk.Split('/')) if (k == K_COST || k == K_HB || k == K_PREV) ours = true;
            if (ours) badBlocked.Append(id).Append(":OURS[").Append(kk).Append("] "); else nBlocked++;
        }
        Kit kb = Now();
        R.Ok(badBlocked.Length == 0 && nBlocked == blocked.Length && kb.ORuns == 0 && kb.ODrift == 0, "DATA.blocked.20CandidatesNotClaimedByCostChangeFamily", "n=" + nBlocked + "/" + blocked.Length + " bad=[" + badBlocked + "] ownDrift=" + kb.ODrift + " claimedIds=" + kb.BRuns);
        ResetAll();
    }
    static string KindsOf(CardDef c) { if (c == null) return "none"; var sn = RuleCore.StructuredAtomRowComposerSnapshotForTest(c); return sn != null && sn.Length == 1 && sn[0].StepKinds != null ? string.Join("/", sn[0].StepKinds) : "none"; }

    // ==================================================================================================
    //  POS_LIVE · 四张 live 卡经生产入口 RuleCore.PlayCard 自然打出（真池 CardDef + live truth）
    // ==================================================================================================
    static void LiveCbc(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetAll();
        var ctx = Ctx(pool, SeedBase + 1); var p0 = ctx.Players[0]; var p1 = ctx.Players[1];
        var cbcDef = Get(pool, CBC); var tl4Def = Get(pool, "TL4"); var ash62 = Get(pool, "ASH62"); var am12 = Get(pool, "AM12"); var am47 = Get(pool, "AM47"); var ash81 = Get(pool, "ASH81"); var ash65 = Get(pool, "ASH65");
        if (cbcDef == null || tl4Def == null || ash62 == null || am12 == null || am47 == null || ash81 == null || ash65 == null) { R.Ok(false, "POS.cbc.setup.poolCards", "missing"); return; }
        var a = ctx.NewInstance(ash62); var b = ctx.NewInstance(am12); var tac = ctx.NewInstance(am47); var enemy = ctx.NewInstance(ash62);
        p0.Hand.Add(a); p0.Hand.Add(b); p0.Hand.Add(tac); p1.Hand.Add(enemy);
        var dActive = ctx.NewInstance(ash81); var dAfter = ctx.NewInstance(ash81); var dBottom = ctx.NewInstance(ash65);
        p0.Deck.Clear(); p0.Deck.Add(dBottom); p0.Deck.Add(dAfter); p0.Deck.Add(dActive);   // 末尾=牌库顶
        p0.Hand.Add(ctx.NewInstance(cbcDef)); int idx = p0.Hand.Count - 1;
        int e0 = p0.Energy; int ri0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int landed;
        int code = RuleCore.PlayCard(ctx, 0, idx, -1, out landed, null); Pump(ctx); Kit k1 = Now();
        var tl4 = FindHandByCard(ctx, 0, "TL4");
        R.Ok(code == RuleCodes.OK && e0 - p0.Energy == 1 && p0.Energy == 19 && landed == -1 && ctx.RandomNumbersIndex == ri0 && p0.Discard.Count == 1 && FindHandByCard(ctx, 0, CBC) == null,
            "POS.cbc.natural.playedTacticPaidPrinted1_ephemeralToDiscard_zeroRng", "code=" + code + " paid=" + (e0 - p0.Energy) + " energy=" + p0.Energy + " landed=" + landed + " riΔ=" + (ctx.RandomNumbersIndex - ri0) + " discard=" + p0.Discard.Count + " " + HandText(ctx, 0));
        R.Ok(tl4 != null && tl4.Card == tl4Def && tl4.Card.Type == "unit" && tl4.Card.Cost == 2 && RuleCore.CostOf(ctx, 0, tl4) == 1 && tl4.HandEffects.Count == 1,
            "POS.cbc.natural.row0CreateFixed.createdTermagantTL4InOwnHand_cost2to1", "tl4=" + (tl4 != null ? ("#" + tl4.Id + " " + tl4.Card.Name + " " + tl4.Card.Cost + "->" + RuleCore.CostOf(ctx, 0, tl4) + " he" + tl4.HandEffects.Count) : "null"));
        R.Ok(RuleCore.CostOf(ctx, 0, a) == 3 && RuleCore.CostOf(ctx, 0, b) == 2 && RuleCore.CostOf(ctx, 0, tac) == 3 && a.HandEffects.Count == 1 && b.HandEffects.Count == 1 && tac.HandEffects.Count == 0 && p0.Hand.Count == 4,
            "POS.cbc.natural.timedLimitedMinus1.friendlyHandTroopsDiscounted_infantry5to4_3to2_created2to1_tacticUntouched", "a=" + RuleCore.CostOf(ctx, 0, a) + " b=" + RuleCore.CostOf(ctx, 0, b) + " tac=" + RuleCore.CostOf(ctx, 0, tac) + " hand=" + p0.Hand.Count + " " + HandText(ctx, 0));
        R.Ok(RuleCore.CostOf(ctx, 1, enemy) == 4 && enemy.HandEffects.Count == 0 && p1.HandEffectRecords.Count == 0 && PinCount(ctx, enemy.Id) == 0,
            "POS.cbc.natural.enemyHandNotAffected.pa10OnlyCasterHand", "enemy=" + RuleCore.CostOf(ctx, 1, enemy) + " he=" + enemy.HandEffects.Count + " " + RecText(ctx, 1));
        int t0 = ctx.Turn;
        R.Ok(ctx.CostMods.Count == 3 && tl4 != null && HasHandBuffPin(ctx, a.Id, -1, t0, "B115手牌费用#", 1) && HasHandBuffPin(ctx, b.Id, -1, t0, "B115手牌费用#", 1) && HasHandBuffPin(ctx, tl4.Id, -1, t0, "B115手牌费用#", 1),
            "POS.cbc.natural.threeTaggedPinsByInstance_deltaMinus1_expireCurrentTurn", ModText(ctx) + " turn=" + t0);
        var recs = p0.HandEffectRecords;
        R.Ok(recs.Count == 1 && recs[0] != null && recs[0].RecordId > 0 && recs[0].Source == "Brood Progenitor" && recs[0].CasterSide == 0 && recs[0].Spec != null && recs[0].Uses != null
            && recs[0].Spec.BuffType == 2 && recs[0].Spec.CostChange == -1 && recs[0].Spec.UntilEndOfTurn == 1 && recs[0].Spec.LimitedUses == 1 && recs[0].Spec.NumberOfUses == 1 && recs[0].Spec.PlayersAffected == 10
            && recs[0].Uses.Limited && recs[0].Uses.Left == 1 && recs[0].Uses.Max == 1 && recs[0].ExpireTurn == t0,
            "POS.cbc.natural.oneOwnHandRecord_bt2_minus1_EOT_limited1of1_casterSide0_expireTurn=turn", RecText(ctx, 0) + " expireTurn=" + (recs.Count > 0 ? recs[0].ExpireTurn : -99));
        R.Ok(k1.ORuns - k0.ORuns == 1 && k1.OSteps - k0.OSteps == 2 && k1.OHits - k0.OHits == 4 && k1.OPinned == k0.OPinned && k1.ODeclined == k0.ODeclined && k1.ODrift == 0
            && k1.HbRows - k0.HbRows == 1 && k1.HbApplied - k0.HbApplied == 3 && k1.PrevRows == k0.PrevRows && k1.Relaxed == k0.Relaxed
            && BuiltinSame(k0, k1) && OldSame(k0, k1) && UtilSame(k0, k1) && k1.CRows - k0.CRows == 1 && k1.CLanded - k0.CLanded == 1 && k1.DrawRows == k0.DrawRows,
            "POS.cbc.natural.counters.runs1_steps2_hits4_createLanded1_hbRows1_hbApplied3_builtinOldUtilZero", KD(k0, k1));
        // 记录存活期新抽到的己方部队：既有 SetupCardInHand 补挂同一记录 ⇒ 也折价
        R.Ok(!p0.Hand.Contains(dActive) && RuleCore.CostOf(ctx, 0, dActive) == 4, "POS.cbc.beforeDraw.dActiveInDeckNotYETDiscounted", "inHand=" + p0.Hand.Contains(dActive) + " cost=" + RuleCore.CostOf(ctx, 0, dActive));
        RuleCore.Draw(ctx, 0); Pump(ctx);
        R.Ok(p0.Hand.Contains(dActive) && RuleCore.CostOf(ctx, 0, dActive) == 3 && dActive.HandEffects.Count == 1 && ctx.CostMods.Count == 4 && HasHandBuffPin(ctx, dActive.Id, -1, t0, "B115手牌费用#", 1) && Now().HbApplied == k1.HbApplied,
            "POS.cbc.newDrawWhileRecordAlive.vehicleASH81_4to3_getsSharedRecordAndTaggedPin", "dActive=" + RuleCore.CostOf(ctx, 0, dActive) + " he=" + dActive.HandEffects.Count + " " + ModText(ctx));
        // 第一张真打（ASH62 Dire Avenger 步兵 #a）：真扣折后价 3；核销后余牌/新牌回原价
        int slot = FreeSlot(ctx, 0); int e1 = p0.Energy; int l1; int hPa = p0.Hand.IndexOf(a);
        int pc1 = RuleCore.PlayCard(ctx, 0, hPa, slot, out l1, null); Pump(ctx);
        R.Ok(pc1 == RuleCodes.OK && slot >= 0 && l1 >= 0 && p0.Board[l1] != null && p0.Board[l1].Instance == a && e1 - p0.Energy == 3 && a.Card.Cost == 4 && RuleCore.CostOf(ctx, 0, a) == 4,
            "POS.cbc.firstTroopPlayed.paysDiscounted3_notPrinted4_boardHoldsInstanceAtPrintedCost", "code=" + pc1 + " slot=" + slot + " landed=" + l1 + " energy " + e1 + "→" + p0.Energy + " boardCost=" + RuleCore.CostOf(ctx, 0, a));
        R.Ok(RuleCore.CostOf(ctx, 0, b) == 3 && b.HandEffects.Count == 0 && tl4 != null && RuleCore.CostOf(ctx, 0, tl4) == 2 && tl4.HandEffects.Count == 0 && RuleCore.CostOf(ctx, 0, dActive) == 4 && dActive.HandEffects.Count == 0 && RuleCore.CostOf(ctx, 0, tac) == 3 && RuleCore.CostOf(ctx, 1, enemy) == 4,
            "POS.cbc.afterFirstPlayed.remainingCardsBackToOriginalPrice_b3_tl4_2_dActive4_tactic3_enemy4", "b=" + RuleCore.CostOf(ctx, 0, b) + " tl4=" + RuleCore.CostOf(ctx, 0, tl4) + " dActive=" + RuleCore.CostOf(ctx, 0, dActive) + " tac=" + RuleCore.CostOf(ctx, 0, tac) + " enemy=" + RuleCore.CostOf(ctx, 1, enemy));
        R.Ok(p0.HandEffectRecords.Count == 0 && p1.HandEffectRecords.Count == 0 && ctx.CostMods.Count == 0 && b.HandEffects.Count == 0 && dActive.HandEffects.Count == 0 && tl4 != null && tl4.HandEffects.Count == 0,
            "POS.cbc.afterFirstPlayed.limitedRecordConsumed_taggedPinsAllRemoved_zeroResidue", ModText(ctx) + " " + RecText(ctx, 0));
        // 新抽（记录已消费）：原价且无条目无钉
        RuleCore.Draw(ctx, 0); Pump(ctx); Kit kAfterDraw = Now();
        R.Ok(p0.Hand.Contains(dAfter) && RuleCore.CostOf(ctx, 0, dAfter) == 4 && dAfter.HandEffects.Count == 0 && ctx.CostMods.Count == 0 && p0.HandEffectRecords.Count == 0,
            "POS.cbc.newDrawAfterConsumed.dAfterASH81_staysOriginal4_noHandEffect_noPin", "dAfter=" + RuleCore.CostOf(ctx, 0, dAfter) + " he=" + dAfter.HandEffects.Count + " " + ModText(ctx));
        // 再打第二张原折价部队 #b：按原价 3 真扣，不再折
        int e2 = p0.Energy; int l2; int pc2 = RuleCore.PlayCard(ctx, 0, p0.Hand.IndexOf(b), FreeSlot(ctx, 0), out l2, null); Pump(ctx); Kit kEnd = Now();
        R.Ok(pc2 == RuleCodes.OK && l2 >= 0 && l2 != l1 && p0.Board[l2] != null && e2 - p0.Energy == 3 && b.Card.Cost == 3,
            "POS.cbc.secondTroopPlayedLater.paysFullOriginal3_notDiscounted", "code=" + pc2 + " landed=" + l2 + " paid=" + (e2 - p0.Energy) + " printed=" + b.Card.Cost + " energy=" + p0.Energy);
        R.Ok(kEnd.ORuns == 1 && kEnd.OSteps == 2 && kEnd.OHits == 4 && kEnd.HbRows == 1 && kEnd.HbApplied == 3 && kAfterDraw.HbApplied == 3 && BuiltinSame(k0, kEnd) && OldSame(k0, kEnd) && UtilSame(k0, kEnd) && kEnd.CRows == k0.CRows + 1 && kEnd.DrawRows == k0.DrawRows,
            "POS.cbc.followUpPlaysAndDrawsDoNotRerunFrame.countersFrozen_builtinOldUtilUntouched", KD(k0, kEnd));
        ResetAll();
    }

    static void LiveConvoke(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetAll();
        var ctx = Ctx(pool, SeedBase + 2); var p0 = ctx.Players[0];
        var cv = Get(pool, CONV); var ash81 = Get(pool, "ASH81"); var ash62 = Get(pool, "ASH62"); var am47 = Get(pool, "AM47");
        if (cv == null || ash81 == null || ash62 == null || am47 == null) { R.Ok(false, "POS.convoke.setup.poolCards", "missing"); return; }
        var keep = ctx.NewInstance(ash62); var deep = ctx.NewInstance(ash62); var c = ctx.NewInstance(ash62); var b = ctx.NewInstance(am47); var a = ctx.NewInstance(ash81);
        p0.Deck.Clear(); p0.Deck.Add(keep); p0.Deck.Add(deep); p0.Deck.Add(c); p0.Deck.Add(b); p0.Deck.Add(a);   // 顶 = a(ASH81) → b(AM47) → c(ASH62)
        p0.Hand.Add(ctx.NewInstance(cv)); int idx = p0.Hand.Count - 1;
        int ri0 = ctx.RandomNumbersIndex; int e0 = p0.Energy; Kit k0 = Now(); int landed;
        int code = RuleCore.PlayCard(ctx, 0, idx, -1, out landed, null); Pump(ctx); Kit k1 = Now();
        R.Ok(code == RuleCodes.OK && e0 - p0.Energy == 2 && p0.Energy == 18 && landed == -1 && ctx.RandomNumbersIndex == ri0 && p0.Discard.Count == 1 && FindHandByCard(ctx, 0, CONV) == null,
            "POS.convoke.natural.playedTacticPaidPrinted2_zeroRng", "code=" + code + " paid=" + (e0 - p0.Energy) + " energy=" + p0.Energy + " riΔ=" + (ctx.RandomNumbersIndex - ri0) + " discard=" + p0.Discard.Count);
        R.Ok(p0.Hand.Count == 3 && p0.Hand.Contains(a) && p0.Hand.Contains(b) && p0.Hand.Contains(c) && p0.Deck.Count == 2 && p0.Deck.Contains(keep) && p0.Deck.Contains(deep),
            "POS.convoke.natural.drawExpandedTopDrew3_sameInstancesToHand_deck5to2", HandText(ctx, 0) + " deck=" + p0.Deck.Count);
        R.Ok(RuleCore.CostOf(ctx, 0, a) == 1 && RuleCore.CostOf(ctx, 0, b) == 0 && RuleCore.CostOf(ctx, 0, c) == 1 && RuleCore.CostOf(ctx, 0, keep) == 4 && RuleCore.CostOf(ctx, 0, deep) == 4,
            "POS.convoke.natural.drawnASH81_4to1_AM47_3to0_ASH62_4to1_nonDrawnStay4", "a=" + RuleCore.CostOf(ctx, 0, a) + " b=" + RuleCore.CostOf(ctx, 0, b) + " c=" + RuleCore.CostOf(ctx, 0, c) + " keep=" + RuleCore.CostOf(ctx, 0, keep) + " deep=" + RuleCore.CostOf(ctx, 0, deep));
        R.Ok(ctx.CostMods.Count == 3 && HasCostBuffPin(ctx, a.Id, -3, -1, 1) && HasCostBuffPin(ctx, b.Id, -3, -1, 1) && HasCostBuffPin(ctx, c.Id, -3, -1, 1),
            "POS.convoke.natural.threePermanentPinsOnPreviousDrawnInstances_deltaMinus3_tagStructuredCostBuff", ModText(ctx));
        R.Ok(k1.ORuns - k0.ORuns == 1 && k1.OSteps - k0.OSteps == 2 && k1.OHits - k0.OHits == 6 && k1.ODeclined == k0.ODeclined && k1.ODrift == 0 && k1.OPinned == k0.OPinned
            && k1.PrevRows - k0.PrevRows == 1 && k1.PrevSeen - k0.PrevSeen == 3 && k1.PrevPinned - k0.PrevPinned == 3 && k1.HbRows == k0.HbRows && k1.Relaxed == k0.Relaxed
            && k1.DrawRows - k0.DrawRows == 1 && k1.DrawTops - k0.DrawTops == 3 && k1.DrawTutors == k0.DrawTutors && BuiltinSame(k0, k1) && OldSame(k0, k1) && UtilSame(k0, k1) && CreateSame(k0, k1),
            "POS.convoke.natural.counters.runs1_steps2_hits6_drawExpTop3_prevRows1_seen3_pinned3_builtinOldUtilCreateZero", KD(k0, k1));
        // 抽到的载具按折后价 1 真打出：只摘它自己那份按份修正，其余两张仍折价且跨回合保持（永久）
        int e1 = p0.Energy; int l1; int pc1 = RuleCore.PlayCard(ctx, 0, p0.Hand.IndexOf(a), FreeSlot(ctx, 0), out l1, null); Pump(ctx);
        R.Ok(pc1 == RuleCodes.OK && l1 >= 0 && p0.Board[l1] != null && p0.Board[l1].Instance == a && e1 - p0.Energy == 1 && RuleCore.CostOf(ctx, 0, a) == 4 && p0.Hand.Count == 2,
            "POS.convoke.drawnVehiclePlayed.paysDiscounted1_boardAtPrinted4", "code=" + pc1 + " landed=" + l1 + " paid=" + (e1 - p0.Energy) + " energy=" + p0.Energy + " boardCost=" + RuleCore.CostOf(ctx, 0, a));
        R.Ok(ctx.CostMods.Count == 2 && PinCount(ctx, a.Id) == 0 && HasCostBuffPin(ctx, b.Id, -3, -1, 1) && HasCostBuffPin(ctx, c.Id, -3, -1, 1) && RuleCore.CostOf(ctx, 0, b) == 0 && RuleCore.CostOf(ctx, 0, c) == 1 && RuleCore.CostOf(ctx, 0, keep) == 4 && RuleCore.CostOf(ctx, 0, deep) == 4,
            "POS.convoke.playedVehiclePinRemovedByExistingTagCleanup_otherTwoStillDiscounted_nonDrawnUntouched", ModText(ctx) + " b=" + RuleCore.CostOf(ctx, 0, b) + " c=" + RuleCore.CostOf(ctx, 0, c));
        int t0 = ctx.Turn; RuleCore.BeginTurn(ctx); Pump(ctx); Kit kTurn = Now();
        R.Ok(ctx.Turn > t0 && ctx.CostMods.Count == 2 && RuleCore.CostOf(ctx, 0, b) == 0 && RuleCore.CostOf(ctx, 0, c) == 1 && RuleCore.CostOf(ctx, 0, keep) == 4 && kTurn.ORuns == k1.ORuns && BuiltinSame(k0, kTurn) && OldSame(k0, kTurn),
            "POS.convoke.permanentDiscount.survivesBeginTurn_remainingDrawnStillDiscounted", "turn " + t0 + "→" + ctx.Turn + " " + ModText(ctx) + " b=" + RuleCore.CostOf(ctx, 0, b) + " c=" + RuleCore.CostOf(ctx, 0, c));

        // 牌库只剩 2 张（< fm3）：只预测/命中实际存在的 2 张；第 3 抽无牌不凭空钉费
        ResetAll();
        var c2 = Ctx(pool, SeedBase + 3); var q0 = c2.Players[0];
        var s1 = c2.NewInstance(ash62); var s2 = c2.NewInstance(ash81); q0.Deck.Clear(); q0.Deck.Add(s1); q0.Deck.Add(s2);   // 顶=s2(ASH81)→s1(ASH62)
        q0.Hand.Add(c2.NewInstance(cv)); int idx2 = q0.Hand.Count - 1;
        int ri2 = c2.RandomNumbersIndex; int e2 = q0.Energy; Kit k20 = Now(); int l2;
        int code2 = RuleCore.PlayCard(c2, 0, idx2, -1, out l2, null); Pump(c2); Kit k21 = Now();
        R.Ok(code2 == RuleCodes.OK && e2 - q0.Energy == 2 && c2.RandomNumbersIndex == ri2 && q0.Hand.Count == 2 && q0.Deck.Count == 0 && q0.Hand.Contains(s1) && q0.Hand.Contains(s2),
            "POS.convoke.shortDeck2.drewOnlyTwoExisting_thirdDrawNoCard", "code=" + code2 + " paid=" + (e2 - q0.Energy) + " riΔ=" + (c2.RandomNumbersIndex - ri2) + " " + HandText(c2, 0));
        R.Ok(c2.CostMods.Count == 2 && HasCostBuffPin(c2, s2.Id, -3, -1, 1) && HasCostBuffPin(c2, s1.Id, -3, -1, 1) && RuleCore.CostOf(c2, 0, s1) == 1 && RuleCore.CostOf(c2, 0, s2) == 1 && k21.PrevSeen - k20.PrevSeen == 2 && k21.PrevPinned - k20.PrevPinned == 2 && k21.PrevRows - k20.PrevRows == 1 && k21.ODrift == 0,
            "POS.convoke.shortDeck2.twoPinsOnly_deltaMinus3_prevSeen2_pinned2", ModText(c2) + " s1=" + RuleCore.CostOf(c2, 0, s1) + " s2=" + RuleCore.CostOf(c2, 0, s2));
        ResetAll();
    }

    static void LiveHighKing(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetAll();
        var ctx = Ctx(pool, SeedBase + 4); var p0 = ctx.Players[0]; var p1 = ctx.Players[1];
        var hk = Get(pool, HK); var tyr = Get(pool, TYRN); var ash62 = Get(pool, "ASH62"); var am47 = Get(pool, "AM47");
        if (hk == null || tyr == null || ash62 == null || am47 == null) { R.Ok(false, "POS.highKing.setup.poolCards", "missing"); return; }
        var tA = ctx.NewInstance(tyr); var hOther = ctx.NewInstance(ash62); var hTactic = ctx.NewInstance(am47);
        p0.Hand.Add(tA); p0.Hand.Add(hOther); p0.Hand.Add(hTactic);
        var eTyr = ctx.NewInstance(tyr); p1.Hand.Add(eTyr);
        var dInf = ctx.NewInstance(ash62); var dTac1 = ctx.NewInstance(am47); var dTac2 = ctx.NewInstance(am47);
        p0.Deck.Clear(); p0.Deck.Add(dTac2); p0.Deck.Add(dTac1); p0.Deck.Add(dInf);   // 唯一部队候选 = 顶 dInf（ASH62 4）；其余为战术（includeMinions=1 ⇒ 非候选）
        p0.Hand.Add(ctx.NewInstance(hk)); int idx = p0.Hand.Count - 1;
        int e0 = p0.Energy; int ri0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int landed;
        int code = RuleCore.PlayCard(ctx, 0, idx, -1, out landed, null); Pump(ctx); Kit k1 = Now();
        R.Ok(code == RuleCodes.OK && e0 - p0.Energy == 2 && p0.Energy == 18 && landed == -1 && ctx.RandomNumbersIndex == ri0 && p0.Discard.Count == 1 && FindHandByCard(ctx, 0, HK) == null,
            "POS.highKing.natural.playedTacticPaidPrinted2_ephemeralToDiscard_singleTutorCandidateZeroRng", "code=" + code + " paid=" + (e0 - p0.Energy) + " riΔ=" + (ctx.RandomNumbersIndex - ri0) + " discard=" + p0.Discard.Count);
        R.Ok(p0.Hand.Contains(dInf) && !p0.Deck.Contains(dInf) && p0.Deck.Count == 2 && p0.Hand.Count == 4 && RuleCore.CostOf(ctx, 0, dInf) == 4 && dInf.Card == ash62 && dInf.Card.Cost == 4,
            "POS.highKing.natural.row0DrawExpandedTutorDrewOnlyUnitASH62_sameInstanceNotDiscounted", "drawnASH62InHand=" + p0.Hand.Contains(dInf) + " deck=" + p0.Deck.Count + " cost=" + RuleCore.CostOf(ctx, 0, dInf) + " " + HandText(ctx, 0));
        R.Ok(RuleCore.CostOf(ctx, 0, tA) == 9 && RuleCore.CostOf(ctx, 0, hOther) == 4 && RuleCore.CostOf(ctx, 0, hTactic) == 3 && RuleCore.CostOf(ctx, 1, eTyr) == 10 && RuleCore.CostOf(ctx, 0, dTac1) == 3 && RuleCore.CostOf(ctx, 0, dTac2) == 3,
            "POS.highKing.natural.whiteListTyrnak_minus1_onlyTyrnakInHand_10to9_otherHandCardsDeckTacticsEnemyTyrnakUntouched", "tA=" + RuleCore.CostOf(ctx, 0, tA) + " hOther=" + RuleCore.CostOf(ctx, 0, hOther) + " hTactic=" + RuleCore.CostOf(ctx, 0, hTactic) + " drawn=" + RuleCore.CostOf(ctx, 0, dInf) + " enemyTyrnak=" + RuleCore.CostOf(ctx, 1, eTyr) + " dTac=" + RuleCore.CostOf(ctx, 0, dTac1) + "/" + RuleCore.CostOf(ctx, 0, dTac2));
        R.Ok(ctx.CostMods.Count == 1 && HasCostBuffPin(ctx, tA.Id, -1, -1, 1) && PinCount(ctx, hOther.Id) == 0 && PinCount(ctx, dInf.Id) == 0 && PinCount(ctx, eTyr.Id) == 0,
            "POS.highKing.natural.onePermanentPinOnTyrnakOnly_deltaMinus1_tagStructuredCostBuff", ModText(ctx));
        // Hits = DrawExpanded tutor 1 抽 + BuffEffectCost 1 钉 = 2；旧 OPinned（既有 BuffHandler 计数）+1；内核九计数/旧 _atomKit/Utility 不动
        R.Ok(k1.ORuns - k0.ORuns == 1 && k1.OSteps - k0.OSteps == 2 && k1.OHits - k0.OHits == 2 && k1.OPinned - k0.OPinned == 1 && k1.ODeclined == k0.ODeclined && k1.ODrift == 0
            && k1.DrawRows - k0.DrawRows == 1 && k1.DrawTutors - k0.DrawTutors == 1 && k1.DrawTops == k0.DrawTops && k1.HbRows == k0.HbRows && k1.PrevRows == k0.PrevRows && k1.Relaxed == k0.Relaxed && CreateSame(k0, k1) && BuiltinSame(k0, k1) && OldSame(k0, k1) && UtilSame(k0, k1),
            "POS.highKing.natural.counters.runs1_steps2_hits2_pinned1_tutor1_builtinOldUtilCreateZero", KD(k0, k1));
        // 折价 Tyrnak 按 9 费真打出；旧 Tag 清点摘其按份修正；其余手牌/牌库价不变
        int e1 = p0.Energy; int l1; int pc1 = RuleCore.PlayCard(ctx, 0, p0.Hand.IndexOf(tA), FreeSlot(ctx, 0), out l1, null); Pump(ctx); Kit k2 = Now();
        R.Ok(pc1 == RuleCodes.OK && l1 >= 0 && p0.Board[l1] != null && p0.Board[l1].Instance == tA && e1 - p0.Energy == 9 && p0.Energy == 9 && tA.Card.Cost == 10 && RuleCore.CostOf(ctx, 0, tA) == 10,
            "POS.highKing.discountedTyrnakPlayed.pays9_notPrinted10_boardAtPrinted10", "code=" + pc1 + " landed=" + l1 + " paid=" + (e1 - p0.Energy) + " energy=" + p0.Energy + " boardCost=" + RuleCore.CostOf(ctx, 0, tA));
        R.Ok(ctx.CostMods.Count == 0 && PinCount(ctx, tA.Id) == 0 && RuleCore.CostOf(ctx, 0, hOther) == 4 && RuleCore.CostOf(ctx, 0, hTactic) == 3 && RuleCore.CostOf(ctx, 0, dInf) == 4 && RuleCore.CostOf(ctx, 1, eTyr) == 10 && k2.ORuns == k1.ORuns && BuiltinSame(k0, k2) && OldSame(k0, k2),
            "POS.highKing.afterPlay.taggedPinRemoved_otherCardsStayOriginal", ModText(ctx) + " " + HandText(ctx, 0));
        ResetAll();
    }

    static void LiveSau58(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetAll();
        var ctx = Ctx(pool, SeedBase + 5); var p0 = ctx.Players[0]; var p1 = ctx.Players[1];
        var sau = Get(pool, SAU58); var ash62 = Get(pool, "ASH62"); var ash81 = Get(pool, "ASH81"); var am12 = Get(pool, "AM12"); var am47 = Get(pool, "AM47");
        if (sau == null || ash62 == null || ash81 == null || am12 == null || am47 == null) { R.Ok(false, "POS.sau58.setup.poolCards", "missing"); return; }
        var hInf = ctx.NewInstance(ash62); p0.Hand.Add(hInf);
        var eInf = ctx.NewInstance(ash62); p1.Hand.Add(eInf);
        var dA = ctx.NewInstance(ash62); var dB = ctx.NewInstance(ash81); var dC = ctx.NewInstance(am12); var dT = ctx.NewInstance(am47); var eD = ctx.NewInstance(ash62);
        p0.Deck.Clear(); p0.Deck.Add(dT); p0.Deck.Add(dA); p0.Deck.Add(dC); p0.Deck.Add(dB);   // 部队候选 dA(4) dB(4) dC(3)；dT 战术非候选
        p1.Deck.Clear(); p1.Deck.Add(eD);
        p0.Hand.Add(ctx.NewInstance(sau)); int idx = p0.Hand.Count - 1;
        int e0 = p0.Energy; int ri0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int landed;
        int code = RuleCore.PlayCard(ctx, 0, idx, -1, out landed, null); Pump(ctx); Kit k1 = Now();
        R.Ok(code == RuleCodes.OK && e0 - p0.Energy == 5 && p0.Energy == 15 && landed == -1 && p0.Discard.Count == 1 && ctx.RandomNumbersIndex - ri0 == 1 && p0.Deck.Count == 3,
            "POS.sau58.natural.playedTacticPaidPrinted5_rngOneRandomCropAmongThreeDeckTroops", "code=" + code + " paid=" + (e0 - p0.Energy) + " energy=" + p0.Energy + " riΔ=" + (ctx.RandomNumbersIndex - ri0) + " deck=" + p0.Deck.Count);
        R.Ok(RuleCore.CostOf(ctx, 0, dA) == 2 && RuleCore.CostOf(ctx, 0, dB) == 2 && RuleCore.CostOf(ctx, 0, dC) == 1 && RuleCore.CostOf(ctx, 0, dT) == 3 && RuleCore.CostOf(ctx, 0, hInf) == 4 && RuleCore.CostOf(ctx, 1, eInf) == 4 && RuleCore.CostOf(ctx, 1, eD) == 4,
            "POS.sau58.natural.deckTroopsAllMinus2_dA4to2_dB4to2_dC3to1_tacticHandTroopEnemyDeckUntouched", "dA=" + RuleCore.CostOf(ctx, 0, dA) + " dB=" + RuleCore.CostOf(ctx, 0, dB) + " dC=" + RuleCore.CostOf(ctx, 0, dC) + " dT=" + RuleCore.CostOf(ctx, 0, dT) + " hInf=" + RuleCore.CostOf(ctx, 0, hInf) + " eInf=" + RuleCore.CostOf(ctx, 1, eInf) + " eD=" + RuleCore.CostOf(ctx, 1, eD));
        // 行1 定向抽（既有 DrawExpanded tutor）：抽到 dA/dB/dC 之一；其休眠 buff bt2 −2 只入闸不施加 ⇒ 抽到的牌只折一次（不是 −4）
        CardInstance drawn = null; foreach (var x in p0.Hand) if (ReferenceEquals(x, dA) || ReferenceEquals(x, dB) || ReferenceEquals(x, dC)) drawn = x;
        int drawnPrinted = drawn != null ? drawn.Card.Cost : -1; int drawnCost = drawn != null ? RuleCore.CostOf(ctx, 0, drawn) : -1;
        R.Ok(drawn != null && !p0.Deck.Contains(drawn) && p0.Hand.Count == 2 && p0.Hand.Contains(hInf) && drawnPrinted - drawnCost == 2 && ((drawn == dC && drawnCost == 1) || (drawn != dC && drawnCost == 2)),
            "POS.sau58.natural.row1DrawExpandedTutorDrewOneTroop_discountedExactlyOnceByMinus2_dormantBuffNotAppliedTwice", drawn == null ? "drawn=null" : ("drawn=" + drawn.Card.Id + "#" + drawn.Id + " printed=" + drawnPrinted + " now=" + drawnCost + " " + HandText(ctx, 0)));
        R.Ok(ctx.CostMods.Count == 3 && HasCostBuffPin(ctx, dA.Id, -2, -1, 1) && HasCostBuffPin(ctx, dB.Id, -2, -1, 1) && HasCostBuffPin(ctx, dC.Id, -2, -1, 1) && PinCount(ctx, hInf.Id) == 0 && PinCount(ctx, dT.Id) == 0 && hInf.HandEffects.Count == 0,
            "POS.sau58.natural.threePermanentPinsOnDeckTroopsOnly_deltaMinus2_noHandPin", ModText(ctx));
        R.Ok(k1.ORuns - k0.ORuns == 1 && k1.OSteps - k0.OSteps == 2 && k1.OHits - k0.OHits == 4 && k1.OPinned - k0.OPinned == 3 && k1.ODeclined == k0.ODeclined && k1.ODrift == 0
            && k1.Relaxed - k0.Relaxed == 1 && k1.HbRows == k0.HbRows && k1.PrevRows == k0.PrevRows
            && k1.DrawRows - k0.DrawRows == 1 && k1.DrawTutors - k0.DrawTutors == 1 && k1.DrawTops == k0.DrawTops && CreateSame(k0, k1) && BuiltinSame(k0, k1) && OldSame(k0, k1) && UtilSame(k0, k1),
            "POS.sau58.natural.counters.runs1_steps2_hits4_pinned3_relaxedDecode1_tutor1_builtinOldUtilCreateZero", KD(k0, k1));
        if (drawn != null)
        {
            int e1 = p0.Energy; int l1; int expectPaid = drawnCost; int dIdx = p0.Hand.IndexOf(drawn);
            int pc1 = RuleCore.PlayCard(ctx, 0, dIdx, FreeSlot(ctx, 0), out l1, null); Pump(ctx); Kit k2 = Now();
            R.Ok(pc1 == RuleCodes.OK && l1 >= 0 && p0.Board[l1] != null && p0.Board[l1].Instance == drawn && e1 - p0.Energy == expectPaid && drawn.Card.Cost == drawnPrinted && RuleCore.CostOf(ctx, 0, drawn) == drawnPrinted,
                "POS.sau58.drawnDiscountedTroopPlayed.paysDiscountedPrice_boardAtPrintedCost", "drawn=" + drawn.Card.Id + " expectedPaid=" + expectPaid + " paid=" + (e1 - p0.Energy) + " landed=" + l1 + " boardCost=" + RuleCore.CostOf(ctx, 0, drawn));
            int otherPins = ctx.CostMods.Count; bool othersOk = otherPins == 2 && PinCount(ctx, drawn.Id) == 0;
            if (!ReferenceEquals(drawn, dA)) othersOk &= HasCostBuffPin(ctx, dA.Id, -2, -1, 1) && RuleCore.CostOf(ctx, 0, dA) == 2;
            if (!ReferenceEquals(drawn, dB)) othersOk &= HasCostBuffPin(ctx, dB.Id, -2, -1, 1) && RuleCore.CostOf(ctx, 0, dB) == 2;
            if (!ReferenceEquals(drawn, dC)) othersOk &= HasCostBuffPin(ctx, dC.Id, -2, -1, 1) && RuleCore.CostOf(ctx, 0, dC) == 1;
            R.Ok(othersOk && RuleCore.CostOf(ctx, 0, dT) == 3 && k2.ORuns == k1.ORuns && BuiltinSame(k0, k2) && OldSame(k0, k2),
                "POS.sau58.afterPlayedItsPinRemoved_otherDeckTroopsStillMinus2_tacticUntouched", ModText(ctx) + " dA=" + RuleCore.CostOf(ctx, 0, dA) + " dB=" + RuleCore.CostOf(ctx, 0, dB) + " dC=" + RuleCore.CostOf(ctx, 0, dC) + " dT=" + RuleCore.CostOf(ctx, 0, dT));
        }
        ResetAll();
    }

    // ==================================================================================================
    //  POS_SYNTH：同帧/同一原语的其它一般形（ta150 再筛可淘汰不合格牌 / 私有 C1 对 bt2 pa10 的通用放行）
    // ==================================================================================================
    static void SectionPosSynth(OwnerAssertReporter R, List<CardDef> pool)
    {
        var cv = Get(pool, CONV); var ash62 = Get(pool, "ASH62"); var am47 = Get(pool, "AM47"); var ash1 = Get(pool, "ASH1");
        if (cv == null || ash62 == null || am47 == null || ash1 == null) { R.Ok(false, "SYNTH.setup.poolCards", "missing"); return; }

        // ① ta150 再筛负例（live Convoke 真打出）：顶3张 = 部队 ASH62(4) + 英雄 ASH1(2, type=hero) + 战术 AM47(3)；第4张牌库底 zKeep(ASH62) 不在上一跳表。
        //    criteria{friendlyUnits=1, includeMinions=1, includeSpells=1}（includeHero=0）⇒ 英雄被 CheckIfMeetsCriteria 同口径淘汰、不钉费；部队/战术照常 −3。
        ResetAll();
        var ctx = Ctx(pool, SeedBase + 21); var p0 = ctx.Players[0];
        var zKeep = ctx.NewInstance(ash62); var zTac = ctx.NewInstance(am47); var zHero = ctx.NewInstance(ash1); var zUnit = ctx.NewInstance(ash62);
        p0.Deck.Clear(); p0.Deck.Add(zKeep); p0.Deck.Add(zTac); p0.Deck.Add(zHero); p0.Deck.Add(zUnit);   // 顶=zUnit(部队) → zHero(英雄) → zTac(战术)
        p0.Hand.Add(ctx.NewInstance(cv)); int idx = p0.Hand.Count - 1;
        int ri0 = ctx.RandomNumbersIndex; int e0 = p0.Energy; Kit k0 = Now(); int landed;
        bool castOk = false; int code = -999;
        try { code = RuleCore.PlayCard(ctx, 0, idx, -1, out landed, null); Pump(ctx); castOk = code == RuleCodes.OK; } catch (Exception e) { R.Ok(false, "SYNTH.prevFiltered.heroDrawnCast.exception", e.GetType().Name + ": " + e.Message); }
        if (castOk)
        {
            Kit k1 = Now();
            R.Ok(e0 - p0.Energy == 2 && p0.Hand.Count == 3 && p0.Hand.Contains(zUnit) && p0.Hand.Contains(zHero) && p0.Hand.Contains(zTac) && p0.Deck.Count == 1 && p0.Deck.Contains(zKeep),
                "SYNTH.prevFiltered.heroAmongTop3.stillDrawnIntoHand_all3Drawn", "paid=" + (e0 - p0.Energy) + " " + HandText(ctx, 0));
            R.Ok(RuleCore.CostOf(ctx, 0, zUnit) == 1 && RuleCore.CostOf(ctx, 0, zTac) == 0 && RuleCore.CostOf(ctx, 0, zHero) == 2 && zHero.Card.Type == "hero" && RuleCore.CostOf(ctx, 0, zKeep) == 4,
                "SYNTH.prevFiltered.heroRejectedByTypeFilter_unitASH62_4to1_tacticAM47_3to0_heroASH1_stays2", "zUnit=" + RuleCore.CostOf(ctx, 0, zUnit) + " zTac=" + RuleCore.CostOf(ctx, 0, zTac) + " zHero=" + RuleCore.CostOf(ctx, 0, zHero) + "(" + zHero.Card.Type + ") zKeep=" + RuleCore.CostOf(ctx, 0, zKeep));
            R.Ok(ctx.CostMods.Count == 2 && HasCostBuffPin(ctx, zUnit.Id, -3, -1, 1) && HasCostBuffPin(ctx, zTac.Id, -3, -1, 1) && PinCount(ctx, zHero.Id) == 0 && PinCount(ctx, zKeep.Id) == 0,
                "SYNTH.prevFiltered.twoPinsOnly_heroAndNonDrawnHaveNoPin", ModText(ctx));
            R.Ok(k1.PrevSeen - k0.PrevSeen == 3 && k1.PrevPinned - k0.PrevPinned == 2 && k1.PrevRows - k0.PrevRows == 1 && k1.ODrift == 0 && k1.OHits - k0.OHits == 5 && k1.DrawTops - k0.DrawTops == 3 && ctx.RandomNumbersIndex == ri0,
                "SYNTH.prevFiltered.counters.seen3_pinned2_rows1_hits5(draw3+pin2)_zeroRng_zeroDrift", KD(k0, k1));
        }

        // ② C1 通用化：既有 BuffEffectCost 的 ca30 bt2 行现在由私有优先路由先问本族 handler ⇒ playersAffected=10（原版 ca30 支不读的休眠位）不再被内置 AddStats 前导误拒。
        //    用 live UM62 truth 原位突变 pa 0→10 只读解码：接受且载荷不变（Delta−1 ta51 Mode0 DormantPa10）；还原后仍接受。
        ResetAll(); Kit s0 = Now();
        var tu = CardAbilitiesTruth.Find("UM62"); var ulg = tu.abilities[0].logic[0]; int upa = ulg.playersAffected; string w1;
        RuleCore.TacticCostChangeSnapshot sPa = null;
        try { ulg.playersAffected = 10; sPa = RuleCore.TacticCostChangeDecodeSnapshotForTest(tu, out w1); } finally { ulg.playersAffected = upa; }
        string w2; var sBack = RuleCore.TacticCostChangeDecodeSnapshotForTest(tu, out w2); Kit s1 = Now();
        R.Ok(sPa != null && sPa.Kind[0] == K_COST && sPa.Ta[0] == 51 && sPa.Mode[0] == 0 && sPa.Delta[0] == -1 && sPa.DormantPa[0] == 10 && sBack != null && sBack.DormantPa[0] == 0 && OwnZero(s1) && s1.ODrift == 0 && BuiltinSame(s0, s1) && OldSame(s0, s1),
            "SYNTH.c1.ca30bt2_pa10DormantNowAcceptedByPrivateFirstRouting_UM62ShapePayloadUnchanged_restored", sPa == null ? ("why=" + w1) : ("mode=" + sPa.Mode[0] + " d=" + sPa.Delta[0] + " dormantPa=" + sPa.DormantPa[0] + " back=" + (sBack != null)) + " " + KD(s0, s1));
        ResetAll();
    }

    // ==================================================================================================
    //  NEG：live truth 原位突变-还原（封闭闸逐格）+ 合成 DTO（上一跳生产者/放宽边界）；全部纯解码零计数零状态
    // ==================================================================================================
    static CardAbilitiesTruth.CardDto TwoRow(string id, params CardAbilitiesTruth.LogicDto[] lgs)
    {
        return new CardAbilitiesTruth.CardDto { id = id, name = id, cardType = 20, maxTargets = 0, targeted = 0, keyword = 0, abilities = new[] { new CardAbilitiesTruth.AbilityDto { trigger = 0, logic = lgs } } };
    }
    static CardAbilitiesTruth.LogicDto TopDrawRow(int pa, int fm)
    {
        return new CardAbilitiesTruth.LogicDto { chosenAbility = 0, playersAffected = pa, furtherMultiplier = fm };
    }
    static CardAbilitiesTruth.LogicDto PrevRow(int costChange)
    {
        return new CardAbilitiesTruth.LogicDto
        {
            chosenAbility = 30, playersAffected = 10,
            targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 150, friendlyUnits = 1, enemyUnits = 0, includeMinions = 1, includeSpells = 1 },
            buff = new CardAbilitiesTruth.BuffDto { buffType = 2, costChange = costChange },
        };
    }
    static void RejSnap(OwnerAssertReporter R, string label, CardAbilitiesTruth.CardDto tc, string needle)
    {
        string why; var s = RuleCore.TacticCostChangeDecodeSnapshotForTest(tc, out why);
        R.Ok(s == null && why != null && why.IndexOf(needle, StringComparison.Ordinal) >= 0, label, "snapshot=" + (s != null ? "ACCEPTED" : "null") + " why=" + why);
    }

    static void SectionNeg(OwnerAssertReporter R, List<CardDef> pool)
    {
        // ── A. cbc（ca50 timed handbuff）逐格封闭闸：每一项单独突变 → 整卡拒认；还原 → 恢复接受 ──
        ResetAll(); Kit n0 = Now();
        var tc = CardAbilitiesTruth.Find(CBC); var lg1 = tc.abilities[0].logic[1]; var h = lg1.handBuff; var ce = h.cardEffect; var c = h.targetCriteria; var db = lg1.buff; var dcrit = lg1.targetCriteria;
        int cbHits = 0; var cbMiss = new StringBuilder();
        Action<string, Action, Action, string> T = delegate(string label, Action mut, Action restore, string needle)
        {
            try { mut(); string w; var s = RuleCore.TacticCostChangeDecodeSnapshotForTest(tc, out w); if (s == null && w != null && w.IndexOf(needle, StringComparison.Ordinal) >= 0) cbHits++; else cbMiss.Append(label).Append("→[").Append(s != null ? "ACCEPTED" : (w ?? "null")).Append("] "); } finally { restore(); }
        };
        int v;
        v = ce.costChange; T("costPlus1", () => ce.costChange = 1, () => ce.costChange = v, "≥0");
        v = ce.costChange; T("costZero", () => ce.costChange = 0, () => ce.costChange = v, "≥0");
        v = ce.buffType; T("ceBuffType1", () => ce.buffType = 1, () => ce.buffType = v, "≠2(changeCost)");
        v = ce.untilEndOfTurn; T("eot0permanentNotThisShape", () => ce.untilEndOfTurn = 0, () => ce.untilEndOfTurn = v, "untilEndOfTurn=0≠1");
        v = ce.untilNextAttack; T("untilNextAttack1", () => ce.untilNextAttack = 1, () => ce.untilNextAttack = v, "夹带其它 until*");
        v = ce.costValueOptions; T("costVo1", () => ce.costValueOptions = 1, () => ce.costValueOptions = v, "动态取值/随机值");
        v = ce.randomValueChange; T("random1", () => ce.randomValueChange = 1, () => ce.randomValueChange = v, "动态取值/随机值");
        v = ce.armourChange; T("armour1", () => ce.armourChange = 1, () => ce.armourChange = v, "夹带属性增量");
        v = ce.permanentBuff; T("permanent1", () => ce.permanentBuff = 1, () => ce.permanentBuff = v, "permanent/doNotStack");
        v = ce.doNotStack; T("doNotStack1", () => ce.doNotStack = 1, () => ce.doNotStack = v, "permanent/doNotStack");
        v = ce.extrinsic; T("extrinsic1", () => ce.extrinsic = 1, () => ce.extrinsic = v, "permanent/doNotStack/extrinsic");
        v = ce.newRace; T("newRace1", () => ce.newRace = 1, () => ce.newRace = v, "夹带非 changeCost 载荷格");
        v = ce.triggerEnchantAnim; T("anim1", () => ce.triggerEnchantAnim = 1, () => ce.triggerEnchantAnim = v, "permanent/doNotStack/extrinsic");
        string et = ce.effectText; T("effectText", () => ce.effectText = "X", () => ce.effectText = et, "文本/附魔引用");
        v = h.playersAffected; T("hbPa30", () => h.playersAffected = 30, () => h.playersAffected = v, "handBuff.playersAffected=30");
        v = h.limitedUses; T("limited0", () => h.limitedUses = 0, () => h.limitedUses = v, "只收限次 1/1");
        v = h.limitedUses; T("limited2", () => h.limitedUses = 2, () => h.limitedUses = v, "只收限次 1/1");
        v = h.numberOfUses; T("numberOfUses2", () => h.numberOfUses = 2, () => h.numberOfUses = v, "只收限次 1/1");
        v = h.numberOfUses; T("numberOfUses0", () => h.numberOfUses = 0, () => h.numberOfUses = v, "只收限次 1/1");
        v = c.targetsAffected; T("hbTa65", () => c.targetsAffected = 65, () => c.targetsAffected = v, "≠50(inHandFiltered)");
        v = c.friendlyUnits; T("hbFriendly0", () => c.friendlyUnits = 0, () => c.friendlyUnits = v, "只收 friendlyUnits=1 enemyUnits=0");
        v = c.enemyUnits; T("hbEnemy1", () => c.enemyUnits = 1, () => c.enemyUnits = v, "只收 friendlyUnits=1 enemyUnits=0");
        v = c.includeSpells; T("hbIncludeSpells1", () => c.includeSpells = 1, () => c.includeSpells = v, "只收 includeMinions=1");
        v = c.includeHero; T("hbIncludeHero1", () => c.includeHero = 1, () => c.includeHero = v, "只收 includeMinions=1");
        v = c.keywordFilter; T("hbKeyword99", () => c.keywordFilter = 99, () => c.keywordFilter = v, "keywordFilter=99");
        v = c.keywordFilter; T("hbKeyword30DroneNotModelled", () => c.keywordFilter = 30, () => c.keywordFilter = v, "keywordFilter=30");
        v = c.maxTargets; T("hbMaxTargets1", () => c.maxTargets = 1, () => c.maxTargets = v, "夹带裁剪/选择集格");
        v = c.excludeSimilarCards; T("hbExcludeSimilar1", () => c.excludeSimilarCards = 1, () => c.excludeSimilarCards = v, "夹带排除旗标");
        v = lg1.playersAffected; T("logicPa30", () => lg1.playersAffected = 30, () => lg1.playersAffected = v, "逻辑级 playersAffected=30");
        v = dcrit.targetsAffected; T("dormantLogicCriteriaTa50", () => dcrit.targetsAffected = 50, () => dcrit.targetsAffected = v, "逻辑级 targetCriteria.targetsAffected=50");
        v = lg1.furtherMultiplier; T("logicFm1", () => lg1.furtherMultiplier = 1, () => lg1.furtherMultiplier = v, "furtherMultiplier=1");
        v = lg1.chanceOfHappening; T("logicChance25", () => lg1.chanceOfHappening = 25, () => lg1.chanceOfHappening = v, "chanceOfHappening=25");
        v = lg1.checkIfCasterInPlay; T("logicCheckCaster1", () => lg1.checkIfCasterInPlay = 1, () => lg1.checkIfCasterInPlay = v, "checkIfCasterInPlay=1");
        v = db.buffType; T("dormantBuffBt12NotClosed", () => db.buffType = 12, () => db.buffType = v, "不在封闭残形");
        v = db.trait; T("dormantBuffTrait980", () => db.trait = 980, () => db.trait = v, "不在封闭残形");
        v = db.costChange; T("dormantBuffCostZero", () => db.costChange = 0, () => db.costChange = v, "不在封闭残形");
        string wb; var backC = RuleCore.TacticCostChangeDecodeSnapshotForTest(tc, out wb); Kit n1 = Now();
        R.Ok(cbHits == 36 && backC != null && backC.Kind[1] == K_HB && backC.HandCostChange[1] == -1 && backC.HandLimitedUses[1] == 1 && backC.HandUntilEot[1] == 1,
            "NEG.cbc.36FieldMutationsRejected.wholeCard_notHalf.thenRestoredAccepted", "hits=" + cbHits + "/36 miss=[" + cbMiss + "] restored=" + (backC != null) + " " + wb);
        R.Ok(OwnZero(n1) && n1.ODrift == 0 && BuiltinSame(n0, n1) && OldSame(n0, n1) && UtilSame(n0, n1), "NEG.cbc.pureDecode.zeroCountersZeroDrift", KD(n0, n1));

        // ── B. 3e9960 Convoke（ta150）：criteria 封闭闸 + buff 封闭闸逐格 ──
        var tv = CardAbilitiesTruth.Find(CONV); var vl1 = tv.abilities[0].logic[1]; var vc = vl1.targetCriteria; var vb = vl1.buff;
        int cvHits = 0; var cvMiss = new StringBuilder();
        Action<string, Action, Action, string> TV = delegate(string label, Action mut, Action restore, string needle)
        {
            try { mut(); string w; var s = RuleCore.TacticCostChangeDecodeSnapshotForTest(tv, out w); if (s == null && w != null && w.IndexOf(needle, StringComparison.Ordinal) >= 0) cvHits++; else cvMiss.Append(label).Append("→[").Append(s != null ? "ACCEPTED" : (w ?? "null")).Append("] "); } finally { restore(); }
        };
        v = vc.friendlyUnits; TV("friendly0", () => vc.friendlyUnits = 0, () => vc.friendlyUnits = v, "只收己方上一跳");
        v = vc.enemyUnits; TV("enemy1", () => vc.enemyUnits = 1, () => vc.enemyUnits = v, "只收己方上一跳");
        v = vc.includeMinions; TV("includeMinions2", () => vc.includeMinions = 2, () => vc.includeMinions = v, "includeMinions=2∉{0,1}");
        v = vc.includeSpells; TV("includeSpells2", () => vc.includeSpells = 2, () => vc.includeSpells = v, "includeSpells=2∉{0,1}");
        v = vc.includeHero; TV("includeHero1", () => vc.includeHero = 1, () => vc.includeHero = v, "夹带其它卡种/自身旗标");
        v = vc.keywordFilter; TV("keyword4", () => vc.keywordFilter = 4, () => vc.keywordFilter = v, "keywordFilter=4 未建模");
        v = vc.maxTargets; TV("maxTargets1CropNotAllowed", () => vc.maxTargets = 1, () => vc.maxTargets = v, "夹带 maxTargets/targetSelectMethod");
        v = vc.targetSelectMethod; TV("targetSelectMethod1", () => vc.targetSelectMethod = 1, () => vc.targetSelectMethod = v, "夹带 maxTargets/targetSelectMethod");
        v = vc.selectFromChooseResolution; TV("select1D1", () => vc.selectFromChooseResolution = 1, () => vc.selectFromChooseResolution = v, "selectFromChooseResolution≠0");
        v = vc.excludeTrait; TV("excludeTrait1", () => vc.excludeTrait = 1, () => vc.excludeTrait = v, "夹带排除旗标");
        v = vc.traitsFilter; TV("traitsFilter1200", () => vc.traitsFilter = 1200, () => vc.traitsFilter = v, "夹带阵营/特性/条件筛选");
        v = vc.chosenArmy; TV("chosenArmy10", () => vc.chosenArmy = 10, () => vc.chosenArmy = v, "夹带阵营/特性/条件筛选");
        v = vc.attackFilter; TV("attackFilter1", () => vc.attackFilter = 1, () => vc.attackFilter = v, "夹带数值/稀有度筛选");
        v = vc.spellType; TV("spellType230", () => vc.spellType = 230, () => vc.spellType = v, "spellType=230≠0");
        var fs = vc.filterSpecificCards; TV("filterSpecificCardsNonEmpty", () => vc.filterSpecificCards = new[] { "X" }, () => vc.filterSpecificCards = fs, "夹带 filterSpecificCards 白名单");
        var savedCrit = vl1.targetCriteria; TV("criteriaNull", () => vl1.targetCriteria = null, () => vl1.targetCriteria = savedCrit, "targetCriteria 非已注册目标形状");
        v = vl1.chanceOfHappening; TV("logicChance25", () => vl1.chanceOfHappening = 25, () => vl1.chanceOfHappening = v, "chanceOfHappening=25");
        v = vl1.furtherMultiplier; TV("logicFm1", () => vl1.furtherMultiplier = 1, () => vl1.furtherMultiplier = v, "furtherMultiplier=1≠0");
        v = vl1.playersAffected; TV("logicPa30", () => vl1.playersAffected = 30, () => vl1.playersAffected = v, "playersAffected=30∉");
        v = vb.buffType; TV("buffType1NotBt2", () => vb.buffType = 1, () => vb.buffType = v, "只收 buffEffect bt2");
        v = vb.costChange; TV("cost0", () => vb.costChange = 0, () => vb.costChange = v, "costChange=0");
        v = vb.untilEndOfTurn; TV("eot2", () => vb.untilEndOfTurn = 2, () => vb.untilEndOfTurn = v, "untilEndOfTurn=2");
        v = vb.trait; TV("trait980", () => vb.trait = 980, () => vb.trait = v, "夹带 trait/traitValue");
        v = vb.doNotStack; TV("doNotStack1", () => vb.doNotStack = 1, () => vb.doNotStack = v, "doNotStack=1");
        v = vb.permanentBuff; TV("permanent1", () => vb.permanentBuff = 1, () => vb.permanentBuff = v, "permanentBuff=1");
        v = vb.extrinsic; TV("extrinsic1", () => vb.extrinsic = 1, () => vb.extrinsic = v, "extrinsic");
        v = vb.costValueOptions; TV("costVo1", () => vb.costValueOptions = 1, () => vb.costValueOptions = v, "costValueOptions=1");
        v = vb.untilNextAttack; TV("untilNextAttack1", () => vb.untilNextAttack = 1, () => vb.untilNextAttack = v, "夹带其它 until*");
        string wv; var backV = RuleCore.TacticCostChangeDecodeSnapshotForTest(tv, out wv); Kit nv1 = Now();
        R.Ok(cvHits == 28 && backV != null && backV.Kind[1] == K_PREV && backV.Mode[1] == 2 && backV.Delta[1] == -3,
            "NEG.convoke.28FieldMutationsRejected.wholeCard_notHalf.thenRestoredAccepted", "hits=" + cvHits + "/28 miss=[" + cvMiss + "] restored=" + (backV != null) + " " + wv);
        R.Ok(OwnZero(nv1) && nv1.ODrift == 0 && BuiltinSame(n0, nv1) && OldSame(n0, nv1) && UtilSame(n0, nv1), "NEG.convoke.pureDecode.zeroCountersZeroDrift", KD(n0, nv1));

        // ── C. SAU58（C2 私有封闭放宽）：休眠 buff 只收可严格解码的 bt2 固定 changeCost；其它荒形/其它兄弟非中性一律回落拒认 ──
        var ts = CardAbilitiesTruth.Find(SAU58); var sl1 = ts.abilities[0].logic[1]; var sb1 = sl1.buff; var sc1 = sl1.targetCriteria;
        int saHits = 0; var saMiss = new StringBuilder();
        Action<string, Action, Action, string> TS = delegate(string label, Action mut, Action restore, string needle)
        {
            try { mut(); string w; var s = RuleCore.TacticCostChangeDecodeSnapshotForTest(ts, out w); if (s == null && w != null && w.IndexOf(needle, StringComparison.Ordinal) >= 0) saHits++; else saMiss.Append(label).Append("→[").Append(s != null ? "ACCEPTED" : (w ?? "null")).Append("] "); } finally { restore(); }
        };
        v = sb1.buffType; TS("dormantBuffBt1", () => sb1.buffType = 1, () => sb1.buffType = v, "buffType=1≠2");
        v = sb1.buffType; TS("dormantBuffBt3", () => sb1.buffType = 3, () => sb1.buffType = v, "buffType=3≠2");
        v = sb1.costValueOptions; TS("dormantBuffDynamicVo", () => sb1.costValueOptions = 1, () => sb1.costValueOptions = v, "不在 bt2 封闭残形");
        v = sb1.randomValueChange; TS("dormantBuffRandom", () => sb1.randomValueChange = 1, () => sb1.randomValueChange = v, "不在 bt2 封闭残形");
        v = sb1.costChange; TS("dormantBuffCost0", () => sb1.costChange = 0, () => sb1.costChange = v, "不在 bt2 封闭残形");
        v = sb1.trait; TS("dormantBuffTrait980", () => sb1.trait = 980, () => sb1.trait = v, "不在 bt2 封闭残形");
        v = sb1.doNotStack; TS("dormantBuffDoNotStack", () => sb1.doNotStack = 1, () => sb1.doNotStack = v, "不在 bt2 封闭残形");
        v = sb1.untilPlayerTurnStart; TS("dormantBuffPts", () => sb1.untilPlayerTurnStart = 1, () => sb1.untilPlayerTurnStart = v, "不在 bt2 封闭残形");
        v = sb1.healthChange; TS("dormantBuffHealth1", () => sb1.healthChange = 1, () => sb1.healthChange = v, "不在 bt2 封闭残形");
        v = sc1.selectFromChooseResolution; TS("tutorSelect1D1", () => sc1.selectFromChooseResolution = 1, () => sc1.selectFromChooseResolution = v, "selectFromChooseResolution=1");
        v = sc1.targetSelectMethod; TS("tutorSelectMethod1", () => sc1.targetSelectMethod = 1, () => sc1.targetSelectMethod = v, "targetSelectMethod=1");
        v = sl1.playersAffected; TS("tutorPa20Enemy", () => sl1.playersAffected = 20, () => sl1.playersAffected = v, "只收 pa∈{0,10}");
        v = sl1.furtherMultiplier; TS("tutorFmMinus1", () => sl1.furtherMultiplier = -1, () => sl1.furtherMultiplier = v, "furtherMultiplier<0");
        v = sc1.includeMinions; TS("tutorNoKinds", () => sc1.includeMinions = 0, () => sc1.includeMinions = v, "同为 0");
        v = sc1.friendlyUnits; TS("tutorFriendly0", () => sc1.friendlyUnits = 0, () => sc1.friendlyUnits = v, "定向抽只收 friendlyUnits=1");
        string ws; var backS = RuleCore.TacticCostChangeDecodeSnapshotForTest(ts, out ws); Kit ns1 = Now();
        R.Ok(saHits == 15 && backS != null && backS.Kind[0] == K_COST && backS.Kind[1] == K_DRAWEXP && backS.Delta[0] == -2 && backS.Mode[0] == 0,
            "NEG.sau58.15DormantRelaxBoundaryMutationsRejected.thenRestoredAccepted", "hits=" + saHits + "/15 miss=[" + saMiss + "] restored=" + (backS != null) + " " + ws);
        R.Ok(OwnZero(ns1) && ns1.ODrift == 0 && BuiltinSame(n0, ns1) && OldSame(n0, ns1) && UtilSame(n0, ns1), "NEG.sau58.pureDecode.zeroCountersZeroDrift", KD(n0, ns1));

        // ── D. 合成 DTO：ta150 适配器的上一跳生产者约束（无生产者/旧 LineA.Draw 生产者均拒；DrawExpanded top 生产者闭合接受）──
        ResetAll(); Kit nsyn0 = Now();
        { var tcAlone = TwoRow("B567_NEG_TA150_ALONE", PrevRow(-3)); RejSnap(R, "NEG.synth.ta150WithoutPrecedingRow.rejected_noStalePreviousTable", tcAlone, "前面没有 ca0 ta==any"); }
        { var tcOld = TwoRow("B567_NEG_TA150_OLD_DRAW", TopDrawRow(10, 0), PrevRow(-3)); RejSnap(R, "NEG.synth.ta150AfterOldStrictNeutralDrawLineADraw.rejected_notDrawExpandedTopProducer", tcOld, "之前没有已绑定的 LineA.DrawExpanded"); }
        { var tcBadPrev = TwoRow("B567_NEG_TA150_TUTOR", TopDrawRow(10, 3), PrevRow(-3)); tcBadPrev.abilities[0].logic[0].targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 65, friendlyUnits = 1, includeMinions = 1, maxTargets = 1 }; RejSnap(R, "NEG.synth.ta150AfterTutorOrNonTopDraw.rejected", tcBadPrev, "前面没有 ca0 ta==any"); }
        { var tcOops = TwoRow("B567_NEG_TA150_MISMATCH", TopDrawRow(10, 3), PrevRow(-3)); tcOops.abilities[0].logic[0].chosenAbility = 20; RejSnap(R, "NEG.synth.ta150PrecedingRowNotDraw.rejected", tcOops, "logic[0] targetCriteria 非已注册目标形状"); }
        string wo; var tcOk = TwoRow("B567_SYNTH_TA150_OK", TopDrawRow(10, 3), PrevRow(-3)); var okSnap = RuleCore.TacticCostChangeDecodeSnapshotForTest(tcOk, out wo);
        R.Ok(okSnap != null && okSnap.Kind[0] == K_DRAWEXP && okSnap.Kind[1] == K_PREV && okSnap.Mode[1] == 2 && okSnap.Delta[1] == -3 && okSnap.Ta[1] == 150 && okSnap.ExpireEot[1] == 0,
            "NEG.synth.ta150AfterFreshDrawExpandedTopDraw.accepted_noCardIdWhitelist", okSnap == null ? ("why=" + wo) : ("kinds=" + okSnap.Kind[0] + "/" + okSnap.Kind[1] + " mode=" + okSnap.Mode[1] + " d=" + okSnap.Delta[1]));
        Kit nsyn1 = Now();
        R.Ok(OwnZero(nsyn1) && nsyn1.ODrift == 0 && BuiltinSame(nsyn0, nsyn1) && OldSame(nsyn0, nsyn1) && UtilSame(nsyn0, nsyn1), "NEG.synth.zeroCountersZeroDrift.zeroState", KD(nsyn0, nsyn1));
        ResetAll();
    }

    public static void Run()
    {
        var R = new OwnerAssertReporter(Tag);
        try
        {
            var pool = CardDatabase.Load(); CardAbilitiesTruth.WarmUp();
            if (pool == null || pool.Count == 0) { R.Ok(false, "host.pool.load", "pool empty"); R.Finish(); return; }
            R.Section("DATA", delegate { SectionData(R, pool); });
            R.Section("POS_LIVE_CBC", delegate { LiveCbc(R, pool); });
            R.Section("POS_LIVE_CONVOKE", delegate { LiveConvoke(R, pool); });
            R.Section("POS_LIVE_HIGHKING", delegate { LiveHighKing(R, pool); });
            R.Section("POS_LIVE_SAU58", delegate { LiveSau58(R, pool); });
            R.Section("POS_SYNTH", delegate { SectionPosSynth(R, pool); });
            R.Section("NEG", delegate { SectionNeg(R, pool); });
        }
        catch (Exception e) { R.Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace); }
        finally { ResetAll(); }
        R.Finish();
    }
}
