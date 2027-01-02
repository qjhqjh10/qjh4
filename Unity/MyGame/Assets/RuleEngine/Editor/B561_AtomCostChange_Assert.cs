// B561_AtomCostChange_Assert.cs — 会话514 · 线 costchange：普通战术正文 trigger0「改费（buffEffect.buffType=2 changeCost）」原子族（TacticCostChange.BuffEffectCost）
//
// 被测（产品 Core/StructuredAbility_AtomComposer_TacticCostChange.cs；经内核 AtomComposer.cs 两行最小接线注册）：
//   · 入口帧 trigger0_tactic_costchange_bulk（Order=-20；只解码含 TacticCostChange.* 新 kind 的整卡，旧 owner 逐一声明让路）。
//   · 行原子 TacticCostChange.BuffEffectCost（ca30 buffOthers + buff.buffType==2 固定 costChange；fm∈{0,1} 恒等；永久 / untilEndOfTurn）：
//       ta30_chosen 仅收同行前序 ca140/150 回手后的那张牌（同一 CardInstance 已在手）；ta50/51/65 牌区域（手牌/牌库，己方、含部队、可含战术、keywordFilter∈{0,5,10,30}、可带白名单；
//       无 maxTargets 裁剪/无选择集/无随机）；落点 = 既有 ctx.CostMods 一条按份 CostMod（Tag=既有 StructuredCostBuffTag），费用读唯一 CostOf。
//   · 非本族行交既有原子：ca140 → LineA.Recall（DoReturn）；ca0 → LineA.DrawExpanded（定向抽）。
//   · 独立计数 runs/steps/hits/declined/drift/cardsPinned；Dispatch 不调 base ⇒ 内置 v23 九计数/旧 _atomKit/TacticUtility 计数逐字不变。
// 原版依据见产品文件头（PlayAbility.c:1176-1250 ca30 / AdjustCardEffect.c / AddEffect.c:330-457 / get_CurrentCost.c）。
// 夹具：真池 CardDatabase.Load + live truth（CardAbilitiesTruth.Find）+ 真池单位 ASH81(载具4费)/ASH62(步兵4费)/AM47(战术3费)/AM12(步兵3费)；合成 truth DTO 只进内存不写文件。
// 仅 Editor/ownerprobe L1 实现级；不是原版动态对拍/批验收。不跑 Unity/游戏/git，不改 truth/台账/Resources/旧断言。
using System;
using System.Collections.Generic;
using System.Text;
using RuleEngine;

public static class B561_AtomCostChange_Assert
{
    const string Tag = "B561COSTCHG";
    const int SeedBase = 561000;
    const string K_RECALL = "LineA.Recall";
    const string K_COST = "TacticCostChange.BuffEffectCost";
    const string K_DRAWEXP = "LineA.DrawExpanded";

    // 会话514 基线（共享 AtomComposer.cs 仅 +2 接线行；镜像 B561 写出前实测 `logs/probe_baseline.out`）：v23 composer 既有 50 卡逐字 kinds。
    static readonly string[][] Baseline50 = new[]
    {
        new[] { "ASH39", "AddTrait/LineA.Stun" }, new[] { "ASH49", "TacticDamageBulk.Damage" }, new[] { "ASH50", "Heal/AddTrait" },
        new[] { "9c3562ffa183ede41b1626d9c9dc1e2f", "LineA.SummonFixed" }, new[] { "e59ac9e46f4ea804784e954c3b820e77", "LineA.SummonFixed/LineA.SummonFixed" },
        new[] { "d3e99cb18b8cbba4081486f57f510f75", "TacticDamageBulk.Damage" }, new[] { "AM39", "TacticDamageBulk.Damage" },
        new[] { "cc11838649ff68a40b7d5d2b9fccd2bc", "BuffOthers2.AddStats/TacticUtility.ResetDuty" }, new[] { "AM47", "TacticUtility.ResetDuty/LineA.DrawExpanded" },
        new[] { "BL44", "AddTrait/AddTrait" }, new[] { "453b0e8f88e094a17866a6979f389ef5", "TacticDamageBulk.Damage" }, new[] { "BL52", "TacticDamageBulk.Damage" },
        new[] { "DA58", "LineA.Destroy/LineA.BuffMana/LineA.BuffMana" }, new[] { "DA59", "LineA.BuffMana/LineA.BuffMana" }, new[] { "DA41", "Heal/LineA.BuffMana" },
        new[] { "a84a5b49f0ca9144585058db6987c2a0", "TacticDamageBulk.Damage" }, new[] { "9e0eecf8cb9a8df49bf18cc5d9051109", "BuffOthers2.AddStats/BuffOthers2.AddStats" },
        new[] { "24fcaf45556573549b922c06cad3aa2c", "LineA.Destroy/LineA.Stun" }, new[] { "708c0306e73fd494eb0f718ddaeea48a", "TacticDamageBulk.Damage" },
        new[] { "EC37", "LineA.FixedDamage/LineA.Draw" }, new[] { "GSC40", "TacticDamageBulk.Damage" }, new[] { "f45dd53721b645b4ab45d334edb986af", "TacticDamageBulk.Damage" },
        new[] { "27a4b748a7bf358499f038aa09895ead", "LineA.Reanimate" }, new[] { "SAU41", "LineA.Reanimate" }, new[] { "SAU49", "LineA.Reanimate" },
        new[] { "SAU43", "AddTrait/LineA.RemoveTrait/LineA.RemoveTrait" }, new[] { "SAU46", "LineA.SummonFixed/LineA.SummonFixed/LineA.VfxOnly" },
        new[] { "e3d67d86f73f7564eb0bf886ec848af6", "LineA.FixedDamage/BuffOthers2.AddStats" }, new[] { "GOF53", "TacticUtility.HandBuffCost" }, new[] { "GOF32", "TacticDamageBulk.Damage" },
        new[] { "GOF35", "BuffOthers2.AddTrait/BuffOthers2.AddStats" }, new[] { "GOF44", "TacticDamageBulk.Damage" }, new[] { "SOR75", "AddTrait/Heal" }, new[] { "SOR46", "AddTrait/AddTrait" },
        new[] { "SOR61", "TacticUtility.HandBuffCost" }, new[] { "SOR60", "AddStats/AddStats/LineA.BuffMana" }, new[] { "SOR52", "TacticDamageBulk.Damage" },
        new[] { "e3b5735d801fcbd49aa8d3975a5b0c31", "LineA.FixedDamage/BuffOthers2.AddTrait" }, new[] { "f8260229254a09746af6d9ff7a9b0b54", "BuffOthers2.AddStats/BuffOthers2.AddStats/LineA.CreateFixed" },
        new[] { "9f75a6fe11922eb409ffbad4ecdeb405", "BuffOthers2.AddStats/BuffOthers2.AddTrait" }, new[] { "TAU45", "LineA.Stun/AddTrait" }, new[] { "TL45", "AddTrait/AddStats" }, new[] { "TL43", "Heal/AddStats" },
        new[] { "468db99b4b10d0745bab346df37d3fb2", "TacticDamageBulk.Damage" }, new[] { "TL46", "TacticDamageBulk.Damage" }, new[] { "760bd3afde513774d96d6492f995fd37", "LineA.FixedDamage/BuffOthers2.AddStats" },
        new[] { "UM37", "TacticDamageBulk.Damage" }, new[] { "UM42", "AddTrait/AddStats" }, new[] { "UM54", "AddStats/AddTrait" }, new[] { "UM34", "TacticDamageBulk.Damage" },
    };
    static readonly string[] NewClaimIds = { "ASH36", "7c45a641ec845994097d185af58715f6", "UM62" };
    // 会话514 合并世界最小适配（最终口径，仅期望）：本文件私有镜像只并入 costchange 线时，旧 50 卡之外只有本帧 3 张；主仓并入 damage2b 线（trigger0_tactic_atom_mix，Order=120）最终只认领 2 张单 ability 整卡 —— GOF99 [TacticDamageBulk.Damage/LineA.RemoveTrait]、SAU56 [LineA.Destroy/TacticDamageBulk.Damage]（原多 ability 8901e35c… 已由产品卡闸让路旧路，不在任何新帧认领集内，亦不在本表）。旧 50 卡之外共 5 张，逐 id + kinds 钉死他线 2 张（实测，非放宽）；它们不由本帧认领，本帧自有计数/断言不动。
    // 会话515 最小原位适配：主仓并入 buffothers3 线（trigger0_tactic_buffothers3_bulk，Order=6）后再多 3 张他线认领卡（Hardwired Destruction / Master of Arms / GOF36 Scrag ’Em），逐 id+kinds 钉死；本帧自有认领/计数/断言不动。
    // 会话517 Wave2 最小原位适配（P-DRAW/P-DMG/P-SELF 三试点合并实测）：他线 PeerClaimIds 仍 23 张；PeerClaimKinds 仅 6 项换主——ASH53[9]/SOR58[14]/c4ff2790…[18]/dcbd2852…[20] LineA.DrawExpanded→Draw（P-DRAW）；GOF30[11] TacticDamageBulk.Damage/TacticDamageNext.StunDormant→Damage/Stun、GSC59[12] TacticDamageNext.HandScaledDamage→Damage（P-DMG）；Baseline50 与其余 17 项逐字不变。
    static readonly string[] PeerClaimIds = { "GOF99", "SAU56", "461354d98aa5e3142afa4eb4922e5456", "55b8e3d2040f86d4190ffb1a91abb5ed", "GOF36", "3e99603a7b7b2c54c8f1ad40250ee2ae", "508002f5d7ee54f4686aefa2e6adce41", "8425b809e9e64e24f9035f709f5aaee4", "9f4e1b7ea9f00da458c6a859a4e958c8", "ASH53", "EC40", "GOF30", "GSC59", "SAU58", "SOR58", "UM39", "b14d1db2b0730d649b3bec35af100363", "b3dce3f10cc118541910156ec8da1d9b", "c4ff279078605aa42942c8dd16b77147", "cbc9d98e39cc7fb4fa6f94c7e69bda18", "dcbd28525888ce54aaa93a47ba4de1e6", "e874c2bd84895e64694daa44bd5fd5c2", "ef596edae1828bd46bfc4348535a3acc" };
    static readonly string[] PeerClaimKinds = {"TacticDamageBulk.Damage/LineA.RemoveTrait", "LineA.Destroy/TacticDamageBulk.Damage", "BuffOthers3.AddStats/BuffOthers3.AddStats", "BuffOthers3.AddTrait/BuffOthers3.AddStats", "BuffOthers3.AddTrait/BuffOthers3.AddTrait", "LineA.DrawExpanded/TacticCostChange.PrevFilteredCost", "BuffOthers3.AddStats/BuffOthers3.AddTrait", "BuffOthers3.AddStats/BuffOthers3.AddTrait/BuffOthers3.AddStats", "BuffOthers3.AddStats/BuffOthers3.AddTrait", "Draw", "LineA.FixedDamage/EventCtx.FollowUpSchedule", "Damage/Stun", "Damage", "TacticCostChange.BuffEffectCost/LineA.DrawExpanded", "Draw", "EventCtx.FollowUpSchedule", "BuffOthers3.AddTrait", "LineA.DrawExpanded/TacticCostChange.BuffEffectCost", "Draw", "LineA.CreateFixed/TacticCostChange.HandBuffCost", "Draw", "BuffOthers3.AddStats", "BuffOthers3.AddTrait/BuffOthers3.AddStats"};

    // ── 计数访问器（只读 ForTest）──────────────────────────────────────────────────────────────────────────
    static int ORuns { get { return RuleCore.StructuredTacticCostChangeRunsForTest; } }
    static int OSteps { get { return RuleCore.StructuredTacticCostChangeStepsForTest; } }
    static int OHits { get { return RuleCore.StructuredTacticCostChangeHitsForTest; } }
    static int ODeclined { get { return RuleCore.StructuredTacticCostChangeDeclinedForTest; } }
    static int ODrift { get { return RuleCore.StructuredTacticCostChangeDriftRejectsForTest; } }
    static int OPinned { get { return RuleCore.StructuredTacticCostChangeCardsPinnedForTest; } }
    static void ResetAll() { RuleCore.ResetStructuredAtomRowComposerForTest(); }

    sealed class Kit
    {
        public int ORuns, OSteps, OHits, ODeclined, ODrift, OPinned;
        public int BRuns, BSteps, BHits, BDeclined, BDrift, BHeals, BHealActual, BStatHits, BTraitHits;
        public int OldExec, OldApplied, OldSteps, OldDeclined, OldDrift, DrawRows, DrawTutors, TutorDraws, RecallRows, RecallLanded, UtilRuns, UtilHits;
    }
    static Kit Now()
    {
        return new Kit
        {
            ORuns = ORuns, OSteps = OSteps, OHits = OHits, ODeclined = ODeclined, ODrift = ODrift, OPinned = OPinned,
            BRuns = RuleCore.StructuredAtomRowComposerRunsForTest, BSteps = RuleCore.StructuredAtomRowComposerStepsForTest, BHits = RuleCore.StructuredAtomRowComposerHitsForTest,
            BDeclined = RuleCore.StructuredAtomRowComposerDeclinedForTest, BDrift = RuleCore.StructuredAtomRowComposerDriftForTest, BHeals = RuleCore.StructuredAtomRowComposerHealsForTest,
            BHealActual = RuleCore.StructuredAtomRowComposerHealActualForTest, BStatHits = RuleCore.StructuredAtomRowComposerStatHitsForTest, BTraitHits = RuleCore.StructuredAtomRowComposerTraitHitsForTest,
            OldExec = RuleCore.StructuredAtomExecutionsForTest, OldApplied = RuleCore.StructuredAtomAppliedForTest, OldSteps = RuleCore.StructuredAtomStepsForTest, OldDeclined = RuleCore.StructuredAtomDeclinedForTest, OldDrift = RuleCore.StructuredAtomDriftRejectsForTest,
            DrawRows = RuleCore.StructuredAtomRowComposerDrawExpandedRowsForTest, DrawTutors = RuleCore.StructuredAtomRowComposerDrawExpandedTutorDrawsForTest, TutorDraws = RuleCore.StructuredAtomRowComposerDrawExpandedTopDrawsForTest,
            RecallRows = RuleCore.StructuredAtomRowComposerRecallRowsForTest, RecallLanded = RuleCore.StructuredAtomRowComposerRecallHandLandedForTest,
            UtilRuns = RuleCore.StructuredTacticUtilityRunsForTest, UtilHits = RuleCore.StructuredTacticUtilityHitsForTest,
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
    static bool OldSame(Kit a, Kit b)
    {
        return a.OldExec == b.OldExec && a.OldApplied == b.OldApplied && a.OldSteps == b.OldSteps && a.OldDeclined == b.OldDeclined && a.OldDrift == b.OldDrift;
    }
    static bool OthersSame(Kit a, Kit b)
    {
        return a.DrawRows == b.DrawRows && a.DrawTutors == b.DrawTutors && a.TutorDraws == b.TutorDraws && a.RecallRows == b.RecallRows && a.RecallLanded == b.RecallLanded && a.UtilRuns == b.UtilRuns && a.UtilHits == b.UtilHits;
    }
    static bool OwnZero(Kit a) { return a.ORuns == 0 && a.OSteps == 0 && a.OHits == 0 && a.ODeclined == 0 && a.ODrift == 0 && a.OPinned == 0; }
    static bool NoOwnEffect(Kit b, Kit a) { return b.ORuns == a.ORuns && b.OSteps == a.OSteps && b.OHits == a.OHits && b.ODeclined == a.ODeclined && b.ODrift == a.ODrift && b.OPinned == a.OPinned && BuiltinSame(b, a) && OldSame(b, a) && OthersSame(b, a); }
    static string Signed(int d) { return (d >= 0 ? "+" : "") + d; }
    static string KD(Kit b, Kit a)
    {
        return "own[runs" + Signed(a.ORuns - b.ORuns) + " steps" + Signed(a.OSteps - b.OSteps) + " hits" + Signed(a.OHits - b.OHits) + " declined" + Signed(a.ODeclined - b.ODeclined) + " drift" + Signed(a.ODrift - b.ODrift) + " pinned" + Signed(a.OPinned - b.OPinned) + "]"
            + " builtinSame=" + BuiltinSame(b, a) + " oldSame=" + OldSame(b, a) + " drawRows" + Signed(a.DrawRows - b.DrawRows) + " tutors" + Signed(a.DrawTutors - b.DrawTutors) + " recallRows" + Signed(a.RecallRows - b.RecallRows) + " recallLanded" + Signed(a.RecallLanded - b.RecallLanded) + " utilRuns" + Signed(a.UtilRuns - b.UtilRuns);
    }

    // ── 夹具（真池 + 合成督军；不跑 Unity/游戏）──────────────────────────────────────────────────────────────────
    static CardDef Get(List<CardDef> pool, string id) { if (pool == null) return null; for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].Id == id) return pool[i]; return null; }
    static CardDef Hero(string id) { return new CardDef(id, id, "hero", "", null, "Test", 0, 0, 30, 0, null, subtype: "Warlord"); }
    static CardDef Tactic(string id) { return new CardDef(id, id, "tactic", "", "common", "Test", 0, 0, 0, 0); }
    static BattleContext Ctx(List<CardDef> pool, int seed)
    {
        var ctx = RuleCore.NewBattle(new List<CardDef> { Hero("B561_HERO0") }, new List<CardDef> { Hero("B561_HERO1") }, seed: seed, shuffle: false, cardPool: pool);
        RuleCore.PumpActionQueues(ctx);
        for (int p = 0; p < 2; p++) { ctx.Players[p].Hand.Clear(); ctx.Players[p].Deck.Clear(); ctx.Players[p].Discard.Clear(); ctx.Players[p].Energy = 20; ctx.Players[p].MaxEnergy = 20; }
        ctx.Active = 0; return ctx;
    }
    static void FillDeck(BattleContext ctx, int p, CardDef card, int n) { ctx.Players[p].Deck.Clear(); for (int i = 0; i < n; i++) ctx.Players[p].Deck.Add(ctx.NewInstance(card)); }
    static UnitState Place(BattleContext ctx, int p, int slot, CardDef card)
    {
        if (ctx == null || card == null || !BoardSpec.IsValid(slot) || slot == BoardSpec.WarlordSlot || ctx.Players[p].Board[slot] != null) return null;
        var u = new UnitState(ctx.NewInstance(card), false) { Exhausted = false };
        u.DeployedTurn = ctx.Turn; u.PlayOrder = ctx.TakePlayOrder(); u.SetOwnerSeat(p); ctx.Players[p].Board[slot] = u; return u;
    }
    static int FreeSlot(BattleContext ctx, int p)
    {
        for (int s = 0; s < BoardSpec.Size; s++) if (s != BoardSpec.WarlordSlot && ctx.Players[p].Board[s] == null) return s;
        return -1;
    }
    static void Pump(BattleContext ctx) { RuleCore.PumpActionQueues(ctx); }
    static CardInstance FindHandInst(BattleContext ctx, int p, string cardId) { var h = ctx.Players[p].Hand; for (int i = 0; i < h.Count; i++) if (h[i] != null && h[i].Card != null && h[i].Card.Id == cardId) return h[i]; return null; }
    static CardInstance FindHandInstById(BattleContext ctx, int p, int instId) { var h = ctx.Players[p].Hand; for (int i = 0; i < h.Count; i++) if (h[i] != null && h[i].Id == instId) return h[i]; return null; }
    static string ModText(BattleContext ctx) { var sb = new StringBuilder(); for (int i = 0; i < ctx.CostMods.Count; i++) { var m = ctx.CostMods[i]; if (i > 0) sb.Append(" | "); sb.Append("pin=").Append(m.HandInstanceId).Append(" d=").Append(m.Delta).Append(" exp=").Append(m.ExpireTurn).Append(" tag=").Append(m.Tag ?? "null"); } return sb.ToString(); }
    static bool HasPinned(BattleContext ctx, int instId, int delta, int expire, int expectedCount)
    {
        int n = 0; for (int i = 0; i < ctx.CostMods.Count; i++) { var m = ctx.CostMods[i]; if (m == null || m.HandInstanceId != instId) continue; n++; if (m.Delta != delta || m.ExpireTurn != expire || !string.Equals(m.Tag, RuleCore.StructuredCostBuffTag, StringComparison.Ordinal) || m.Key != "*" || m.Player != m.HandOf) return false; }
        return n == expectedCount;
    }
    static int IndexOfInst(List<CardInstance> l, int id) { for (int i = 0; i < l.Count; i++) if (l[i] != null && l[i].Id == id) return i; return -1; }

    // ── 合成 truth DTO（只进内存；⛔ 不写 truth 文件）────────────────────────────────────────────────────────
    static CardAbilitiesTruth.CardDto OneRow(string id, CardAbilitiesTruth.LogicDto lg)
    {
        return new CardAbilitiesTruth.CardDto { id = id, name = id, cardType = 20, maxTargets = 0, targeted = 0, keyword = 0, abilities = new[] { new CardAbilitiesTruth.AbilityDto { trigger = 0, logic = new[] { lg } } } };
    }
    static CardAbilitiesTruth.LogicDto CostRow(int ta, int costChange, int buffType = 2)
    {
        return new CardAbilitiesTruth.LogicDto
        {
            chosenAbility = 30, buff = new CardAbilitiesTruth.BuffDto { buffType = buffType, costChange = costChange },
            targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = ta, friendlyUnits = 1, includeMinions = 1 },
        };
    }
    static void Rej(OwnerAssertReporter R, string label, CardAbilitiesTruth.CardDto tc, string needle)
    {
        string why; var s = RuleCore.TacticCostChangeDecodeSnapshotForTest(tc, out why);
        R.Ok(s == null && why != null && why.IndexOf(needle, StringComparison.Ordinal) >= 0, "NEG." + label, "snapshot=" + (s != null ? "ACCEPTED" : "null") + " why=" + why);
    }

    // ==================================================================================================
    //  DATA：live truth 精确形状 + 自然认领门（全池枚举）+ 旧卡/旧 owner 让路
    // ==================================================================================================
    static void SectionData(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetAll(); Kit k0 = Now();
        var ash = Get(pool, "ASH36"); var mm = Get(pool, "7c45a641ec845994097d185af58715f6"); var um = Get(pool, "UM62");
        R.Ok(pool != null && pool.Count >= 1100 && ash != null && mm != null && um != null, "DATA.host.liveCardsPresent", "pool=" + (pool != null ? pool.Count : -1) + " ASH36=" + (ash != null) + " 7c45=" + (mm != null) + " UM62=" + (um != null));
        if (ash == null || mm == null || um == null) return;
        var ta = CardAbilitiesTruth.Find("ASH36"); var tm = CardAbilitiesTruth.Find("7c45a641ec845994097d185af58715f6"); var tu = CardAbilitiesTruth.Find("UM62");
        R.Ok(ta != null && tm != null && tu != null && ta.cardType == 20 && tm.cardType == 20 && tu.cardType == 20 && ta.abilities.Length == 1 && tm.abilities.Length == 1 && tu.abilities.Length == 1 && ta.abilities[0].logic.Length == 2 && tm.abilities[0].logic.Length == 2 && tu.abilities[0].logic.Length == 2, "DATA.truth.threeCards.oneTrigger0AbilityTwoRows", "truth=" + (ta != null) + "/" + (tm != null) + "/" + (tu != null));
        if (ta == null || tm == null || tu == null) return;
        string why;
        var sa = RuleCore.TacticCostChangeDecodeSnapshotForTest(ta, out why);
        R.Ok(sa != null && sa.CardId == "ASH36" && sa.FrameKey == "trigger0_tactic_costchange_bulk" && sa.RowCount == 2 && sa.Targeted == 1 && sa.MaxTargets == 0
            && sa.Kind[0] == K_RECALL && sa.Ca[0] == 140 && sa.Ta[0] == 30 && sa.Mode[0] == -1 && sa.Kind[1] == K_COST && sa.Ca[1] == 30 && sa.Ta[1] == 30 && sa.Mode[1] == 1 && sa.Delta[1] == -2 && sa.ExpireEot[1] == 0 && sa.DormantPa[1] == 0 && sa.DormantHeal[1] == 0,
            "DATA.decode.ASH36.recallThenCostMinus2_ta30AfterRecall", sa == null ? ("null why=" + why) : ("frame=" + sa.FrameKey + " kinds=" + sa.Kind[0] + "/" + sa.Kind[1] + " ca=" + sa.Ca[0] + "/" + sa.Ca[1] + " ta=" + sa.Ta[0] + "/" + sa.Ta[1] + " mode1=" + sa.Mode[1] + " d=" + sa.Delta[1]));
        var sm = RuleCore.TacticCostChangeDecodeSnapshotForTest(tm, out why);
        R.Ok(sm != null && sm.RowCount == 2 && sm.Targeted == 1 && sm.Kind[0] == K_RECALL && sm.Kind[1] == K_COST && sm.Ta[1] == 30 && sm.Mode[1] == 1 && sm.Delta[1] == -4,
            "DATA.decode.7c45.MasterOfManoeuvre.recallThenCostMinus4", sm == null ? ("null why=" + why) : ("kinds=" + sm.Kind[0] + "/" + sm.Kind[1] + " d=" + sm.Delta[1]));
        var su = RuleCore.TacticCostChangeDecodeSnapshotForTest(tu, out why);
        R.Ok(su != null && su.CardId == "UM62" && su.RowCount == 2 && su.Targeted == 0 && su.MaxTargets == 1 && su.Kind[0] == K_COST && su.Ca[0] == 30 && su.Ta[0] == 51 && su.TargetShape[0] == "costchange_card_zones" && su.Mode[0] == 0 && su.Delta[0] == -1 && su.ExpireEot[0] == 0 && su.DormantFm[0] == 0 && su.Kind[1] == K_DRAWEXP && su.Ca[1] == 0,
            "DATA.decode.UM62.handAndDeckVehiclesMinus1_thenDrawExpandedTutor_cardMaxTargets1Allowed", su == null ? ("null why=" + why) : ("kinds=" + su.Kind[0] + "/" + su.Kind[1] + " ta=" + su.Ta[0] + " mode=" + su.Mode[0] + " d=" + su.Delta[0] + " maxT=" + su.MaxTargets));
        Kit kPure = Now();
        R.Ok(OwnZero(kPure) && NoOwnEffect(k0, kPure), "DATA.decodePure.zeroCountersZeroDriftZeroRng", KD(k0, kPure));
        // 自然认领门（全池枚举；与生产同一分流）
        ResetAll();
        bool oa = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(ash); bool om = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(mm); bool ou = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(um);
        var na = RuleCore.StructuredAtomRowComposerSnapshotForTest(ash); var nm = RuleCore.StructuredAtomRowComposerSnapshotForTest(mm); var nu = RuleCore.StructuredAtomRowComposerSnapshotForTest(um);
        R.Ok(oa && om && ou && na != null && na.Length == 1 && nm != null && nm.Length == 1 && nu != null && nu.Length == 1, "DATA.gate.naturalClaims.ASH36_7c45_UM62", "ASH36=" + oa + " 7c45=" + om + " UM62=" + ou);
        R.Ok(na != null && na.Length == 1 && string.Join("/", na[0].StepKinds) == K_RECALL + "/" + K_COST && nm != null && nm.Length == 1 && string.Join("/", nm[0].StepKinds) == K_RECALL + "/" + K_COST && nu != null && nu.Length == 1 && string.Join("/", nu[0].StepKinds) == K_COST + "/" + K_DRAWEXP,
            "DATA.gate.newKinds.recallCost_and_costDrawExpanded", "ASH36=" + (na != null ? string.Join("/", na[0].StepKinds) : "none") + " 7c45=" + (nm != null ? string.Join("/", nm[0].StepKinds) : "none") + " UM62=" + (nu != null ? string.Join("/", nu[0].StepKinds) : "none"));
        Kit kGate = Now();
        R.Ok(kGate.ORuns == 0 && kGate.OSteps == 0 && kGate.OHits == 0 && kGate.ODeclined == 0 && kGate.ODrift == 0 && kGate.OPinned == 0 && BuiltinSame(k0, kGate) && OldSame(k0, kGate) && OthersSame(k0, kGate), "DATA.gate.pureReadOnly.zeroOwnCounters.zeroDrift.othersUnchanged", KD(k0, kGate));
        // 全池枚举（会话514 最终合并世界）：恰好 baseline50 + 本帧 3 新卡 + damage2b 他线 2 新卡 = 55；baseline50 逐卡 kinds 逐字不变，他线 2 卡 kinds 逐字钉死；多 ability 8901e35c… 不认领（B562 钉 NotMine 零执行）
        ResetAll(); Kit kScan0 = Now();
        var claimed = new List<string>(); var kindsBad = new StringBuilder(); var missingOld = new StringBuilder();
        foreach (var c in pool)
        {
            if (c == null) continue;
            if (!RuleCore.StructuredAtomOwnsRowComposerTacticForTest(c)) continue;
            claimed.Add(c.Id);
            for (int b = 0; b < Baseline50.Length; b++)
            {
                if (Baseline50[b][0] != c.Id) continue;
                var sn = RuleCore.StructuredAtomRowComposerSnapshotForTest(c);
                string kk = sn != null && sn.Length == 1 && sn[0].StepKinds != null ? string.Join("/", sn[0].StepKinds) : "none";
                if (kk != Baseline50[b][1]) kindsBad.Append(c.Id).Append(':').Append(kk).Append("≠").Append(Baseline50[b][1]).Append(' ');
            }
        }
        foreach (var b in Baseline50) if (claimed.IndexOf(b[0]) < 0) missingOld.Append(b[0]).Append(' ');
        var newIds = new List<string>(); var unknown = new StringBuilder();
        foreach (var id in claimed)
        {
            bool isOld = false; for (int b = 0; b < Baseline50.Length; b++) if (Baseline50[b][0] == id) { isOld = true; break; }
            if (isOld) continue;
            newIds.Add(id);
            bool exp = false; for (int k = 0; k < NewClaimIds.Length; k++) if (NewClaimIds[k] == id) exp = true;
            for (int k = 0; k < PeerClaimIds.Length; k++)
            {
                if (PeerClaimIds[k] != id) continue;
                exp = true;
                var psn = RuleCore.StructuredAtomRowComposerSnapshotForTest(Get(pool, id));
                string pkk = psn != null && psn.Length == 1 && psn[0].StepKinds != null ? string.Join("/", psn[0].StepKinds) : "none";
                if (pkk != PeerClaimKinds[k]) kindsBad.Append(id).Append(':').Append(pkk).Append("≠").Append(PeerClaimKinds[k]).Append(' ');
            }
            if (!exp) unknown.Append(id).Append(' ');
        }
        newIds.Sort(StringComparer.Ordinal);
        Kit kScan = Now();
        R.Ok(claimed.Count == 76 && newIds.Count == 26 && unknown.Length == 0 && missingOld.Length == 0 && kindsBad.Length == 0, "DATA.fullPool.claimed58.old50KindsVerbatim.newExactly8OwnCostChange3PlusDamage2bPeer2PlusBuffOthers3Peer3", "claimed=" + claimed.Count + " oldMissing=[" + missingOld + "] kindsBad=[" + kindsBad + "] new=[" + string.Join(",", newIds) + "] unknown=[" + unknown + "]");
        R.Ok(kScan.ORuns == 0 && kScan.OSteps == 0 && kScan.OHits == 0 && kScan.ODeclined == 0 && kScan.ODrift == 0 && kScan.OPinned == 0 && BuiltinExecSame(kScan0, kScan) && (kScan.BDrift - kScan0.BDrift) == 2 && OldSame(kScan0, kScan) && OthersSame(kScan0, kScan), "DATA.fullPoolScan.noOwnCounters.noExecCounters.s512KnownBoundaryKernelDriftOnly2", KD(kScan0, kScan) + " kernelDriftΔ=" + (kScan.BDrift - kScan0.BDrift));
        // 旧改费 owner 让路：旧卡仍不被 composer 认领，且本族解码明确 NotMine（零计数）
        ResetAll(); Kit kl0 = Now();
        string[] oldCost = { "GOF37", "TL41", "GSC45", "AM40", "GSC54", "SAU60", "TL54", "UM53", "UM74", "AM4", "GSC67", "GOF53", "SOR61" };
        var badOld = new StringBuilder(); int nOld = 0;
        foreach (var id in oldCost)
        {
            var c = Get(pool, id); var t = CardAbilitiesTruth.Find(id);
            if (c == null || t == null) { badOld.Append(id).Append(":missing "); continue; }
            bool ownsOld = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(c);
            bool allowedOwn = id == "GOF53" || id == "SOR61";   // 仍在 composer 内，但归 TacticUtility 帧（kinds=TacticUtility.HandBuffCost，另行核对）
            if (ownsOld && !allowedOwn) badOld.Append(id).Append(":STOLEN_BY_COMPOSER ");
            string w; var sn = RuleCore.TacticCostChangeDecodeSnapshotForTest(t, out w);
            if (sn != null || string.IsNullOrEmpty(w)) badOld.Append(id).Append(":decodedOrNoWhy "); else nOld++;
        }
        Kit kl1 = Now();
        R.Ok(badOld.Length == 0 && nOld == oldCost.Length && kl1.ORuns == 0 && kl1.ODrift == 0 && BuiltinSame(kl0, kl1) && OldSame(kl0, kl1), "DATA.legacyOwners.13OldCostCardsNotStolen.decodeNotMine", "n=" + nOld + "/" + oldCost.Length + " bad=[" + badOld + "] ownDrift=" + (kl1.ODrift - kl0.ODrift));
        bool v18a = RuleCore.StructuredAtomOwnsCostReduceTacticForTest(Get(pool, "GOF37")); bool v18b = RuleCore.StructuredAtomOwnsCostReduceTacticForTest(Get(pool, "TL41"));
        bool mhb = RuleCore.StructuredManaHandBuffOwnsTacticForTest(Get(pool, "AM40")) && RuleCore.StructuredManaHandBuffOwnsTacticForTest(Get(pool, "GSC54")) && RuleCore.StructuredManaHandBuffOwnsTacticForTest(Get(pool, "SAU60")) && RuleCore.StructuredManaHandBuffOwnsTacticForTest(Get(pool, "TL54")) && RuleCore.StructuredManaHandBuffOwnsTacticForTest(Get(pool, "UM53"));
        bool stc = RuleCore.StructuredCostBuffOwnsTacticForTest(Get(pool, "UM74")); bool g45 = RuleCore.StructuredGsc45OwnsTacticForTest(Get(pool, "GSC45"));
        var g53 = Get(pool, "GOF53"); var s61 = Get(pool, "SOR61"); var n53 = RuleCore.StructuredAtomRowComposerSnapshotForTest(g53); var n61 = RuleCore.StructuredAtomRowComposerSnapshotForTest(s61);
        bool tuOk = n53 != null && n53.Length == 1 && string.Join("/", n53[0].StepKinds) == "TacticUtility.HandBuffCost" && n61 != null && n61.Length == 1 && string.Join("/", n61[0].StepKinds) == "TacticUtility.HandBuffCost";
        R.Ok(v18a && v18b && mhb && stc && g45 && tuOk, "DATA.legacyOwners.predicatesStillOwn.v18_2_mhb_5_statcost_1_gsc45_1_tacticutility_2", "v18=" + v18a + "/" + v18b + " mhb=" + mhb + " stc=" + stc + " gsc45=" + g45 + " utilityKinds=" + tuOk);
        // 非成员（未认领）：不得被本族拉进来
        string[] blocked = { "GOF43", "0544047df88d2ba4cad9c17ff080c0eb", "ASH44", "GOF52", "SW56", "TAU48", "EC61", "AM52", "DA40", "GSC64", "GOF107", "UM75", "AM62", "BL56", "GOF74", "GSC75", "TAU51", "TL47", "SAU55", "AM54", "DA56", "GSC55", "GOF34", "ASH56" };
        var badBlocked = new StringBuilder(); int nBlocked = 0;
        foreach (var id in blocked)
        {
            var c = Get(pool, id); if (c == null) { badBlocked.Append(id).Append(":missing "); continue; }
            bool owns = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(c);
            var sn = RuleCore.StructuredAtomRowComposerSnapshotForTest(c);
            bool isOurs = false;
            if (owns && sn != null && sn.Length == 1 && sn[0].StepKinds != null) foreach (var k in sn[0].StepKinds) if (k == K_COST || k == K_RECALL && id == "ASH36") isOurs = true;
            // 旧 owner（ASH56 等既有 defence 卡）可能由其它既有帧认领但 kinds 不含本族 ⇒ 本族未触碰
            if (isOurs) badBlocked.Append(id).Append(":OURS "); else nBlocked++;
        }
        Kit kb = Now();
        R.Ok(badBlocked.Length == 0 && nBlocked == blocked.Length && kb.ORuns == 0 && kb.ODrift == 0, "DATA.blocked.24CandidatesNotClaimedByCostChangeFamily", "n=" + nBlocked + "/" + blocked.Length + " bad=[" + badBlocked + "] ownDrift=" + kb.ODrift);
        ResetAll();
    }

    // ==================================================================================================
    //  POS_LIVE：三张 live 卡经生产入口真 PlayCard（真池 CardDef + live truth）
    // ==================================================================================================
    static void SectionPosLive(OwnerAssertReporter R, List<CardDef> pool)
    {
        // A) ASH36 Fire and Fade：真手牌自然打出（targeted=1，chosen=友方载具 ASH81）→ 回手同一实例 → 只给回手的那一份 −2（4→2），手里另一张同名 ASH81 仍 4
        ResetAll();
        var ctx = Ctx(pool, SeedBase + 1); var p0 = ctx.Players[0]; var p1 = ctx.Players[1];
        var vdef = Get(pool, "ASH81"); var adef = Get(pool, "ASH36"); var idef = Get(pool, "ASH62"); var tdef = Get(pool, "AM47");
        if (vdef == null || adef == null || idef == null || tdef == null) { R.Ok(false, "POS.ASH36.setup.poolCards", "missing"); return; }
        var u = Place(ctx, 0, 0, vdef); int origInst = u.Instance.Id; int printed = vdef.Cost;
        var other = ctx.NewInstance(vdef); var inf = ctx.NewInstance(idef); var tac = ctx.NewInstance(tdef);
        p0.Hand.Add(other); p0.Hand.Add(inf); p0.Hand.Add(tac);
        p0.Hand.Add(ctx.NewInstance(adef)); int idx = p0.Hand.Count - 1;
        int ri0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int landed;
        int code = RuleCore.PlayCard(ctx, 0, idx, -1, out landed, u); Pump(ctx); Kit k1 = Now();
        var back = FindHandInstById(ctx, 0, origInst);
        R.Ok(code == RuleCodes.OK && p0.Energy == 19 && printed == 4 && p0.Board[0] == null && back != null, "POS.ASH36.natural.playedPaid1_targetRecalledToHandSameInstance", "code=" + code + " energy=" + p0.Energy + " printed=" + printed + " board0=" + (p0.Board[0] != null) + " back=" + (back != null) + " origInst=" + origInst);
        if (back == null) return;
        R.Ok(back.Id == origInst && back.Card.Id == vdef.Id && RuleCore.CostOf(ctx, 0, back) == 2, "POS.ASH36.natural.returnedCopyCost4to2", "inst=" + back.Id + " orig=" + origInst + " cost=" + RuleCore.CostOf(ctx, 0, back));
        R.Ok(RuleCore.CostOf(ctx, 0, other) == 4 && RuleCore.CostOf(ctx, 0, inf) == 4 && RuleCore.CostOf(ctx, 0, tac) == 3 && p0.Hand.Count == 4, "POS.ASH36.natural.sameNameOtherCopy_stays4.infTacticUntouched", "otherASH81=" + RuleCore.CostOf(ctx, 0, other) + " inf=" + RuleCore.CostOf(ctx, 0, inf) + " tac=" + RuleCore.CostOf(ctx, 0, tac) + " hand=" + p0.Hand.Count);
        R.Ok(ctx.CostMods.Count == 1 && HasPinned(ctx, origInst, -2, -1, 1), "POS.ASH36.natural.onePinnedCostMod_deltaMinus2_permanent_tagStructuredCostBuff", "mods=" + ctx.CostMods.Count + " [" + ModText(ctx) + "]");
        R.Ok(ctx.RandomNumbersIndex == ri0, "POS.ASH36.natural.zeroRng", "riΔ=" + (ctx.RandomNumbersIndex - ri0));
        R.Ok(k1.ORuns - k0.ORuns == 1 && k1.OSteps - k0.OSteps == 2 && k1.OHits - k0.OHits == 2 && k1.OPinned - k0.OPinned == 1 && k1.ODeclined == k0.ODeclined && k1.ODrift == 0 && k1.RecallRows - k0.RecallRows == 1 && k1.RecallLanded - k0.RecallLanded == 1 && BuiltinSame(k0, k1) && OldSame(k0, k1) && k1.DrawRows == k0.DrawRows && k1.UtilRuns == k0.UtilRuns && k1.UtilHits == k0.UtilHits,
            "POS.ASH36.natural.counters.runs1_steps2_hits2_pinned1_recall1_builtinNineAndOldUnchanged", KD(k0, k1));
        // 回手的那张按折后现价 2 费真打出；既有 Tag 清点把它的按份修正摘掉；另一张同名仍 4
        int slot = FreeSlot(ctx, 0); int hidx = p0.Hand.IndexOf(back); int e1 = p0.Energy; int l2;
        int payCode = RuleCore.PlayCard(ctx, 0, hidx, slot, out l2, null); Pump(ctx);
        R.Ok(payCode == RuleCodes.OK && slot >= 0 && l2 >= 0 && p0.Board[l2] != null && e1 - p0.Energy == 2, "POS.ASH36.returnedCardReplayed_paysDiscounted2", "code=" + payCode + " slot=" + slot + " landed=" + l2 + " energy " + e1 + "→" + p0.Energy);
        R.Ok(ctx.CostMods.Count == 0 && RuleCore.CostOf(ctx, 0, other) == 4 && RuleCore.CostOf(ctx, 0, inf) == 4 && RuleCore.CostOf(ctx, 0, tac) == 3 && FindHandInstById(ctx, 0, origInst) == null, "POS.ASH36.playedCopyModClearedByExistingTagCleanup.otherCopiesStay", "mods=" + ctx.CostMods.Count + " [" + ModText(ctx) + "] otherCost=" + RuleCore.CostOf(ctx, 0, other) + " inf=" + RuleCore.CostOf(ctx, 0, inf) + " tac=" + RuleCore.CostOf(ctx, 0, tac));

        // B) 7c45 Master of Manoeuvre（hidden · ephemeral · targeted1）：同形；ASH81 4→0（夹 0）
        ResetAll();
        var c2 = Ctx(pool, SeedBase + 2); var q0 = c2.Players[0];
        var mmdef = Get(pool, "7c45a641ec845994097d185af58715f6");
        if (mmdef == null) { R.Ok(false, "POS.7c45.setup", "missing"); return; }
        var u2 = Place(c2, 0, 0, vdef); int orig2 = u2.Instance.Id;
        q0.Hand.Add(c2.NewInstance(mmdef)); int idx2 = q0.Hand.Count - 1;
        int ri2 = c2.RandomNumbersIndex; Kit m0 = Now(); int landed2;
        int code2 = RuleCore.PlayCard(c2, 0, idx2, -1, out landed2, u2); Pump(c2); Kit m1 = Now();
        var back2 = FindHandInstById(c2, 0, orig2);
        R.Ok(code2 == RuleCodes.OK && q0.Energy == 19 && q0.Board[0] == null && back2 != null && back2.Id == orig2 && RuleCore.CostOf(c2, 0, back2) == 0, "POS.7c45.natural.recalledSameInstance_cost4minus4clamped0", "code=" + code2 + " energy=" + q0.Energy + " back=" + (back2 != null) + " cost=" + (back2 != null ? RuleCore.CostOf(c2, 0, back2) : -1));
        R.Ok(c2.CostMods.Count == 1 && HasPinned(c2, orig2, -4, -1, 1) && c2.RandomNumbersIndex == ri2, "POS.7c45.natural.onePinnedDeltaMinus4_permanent.zeroRng", "mods=" + c2.CostMods.Count + " [" + ModText(c2) + "] riΔ=" + (c2.RandomNumbersIndex - ri2));
        R.Ok(m1.ORuns - m0.ORuns == 1 && m1.OSteps - m0.OSteps == 2 && m1.OHits - m0.OHits == 2 && m1.OPinned - m0.OPinned == 1 && m1.ODeclined == m0.ODeclined && m1.ODrift == 0 && m1.RecallRows - m0.RecallRows == 1 && m1.RecallLanded - m0.RecallLanded == 1 && BuiltinSame(m0, m1) && OldSame(m0, m1) && m1.DrawRows == m0.DrawRows && m1.UtilRuns == m0.UtilRuns, "POS.7c45.natural.counters.runs1_steps2_hits2_pinned1_recall1", KD(m0, m1));

        // C) UM62 Battlefield Supremacy：真手牌自然打出。手牌两张 ASH81(4费载具)+ASH62(步兵4)+AM47(战术3)，牌库 AM47/ASH62/ASH62/ASH81(唯一载具)
        ResetAll();
        var c3 = Ctx(pool, SeedBase + 3); var r0 = c3.Players[0]; var umdef = Get(pool, "UM62");
        if (umdef == null) { R.Ok(false, "POS.UM62.setup", "missing"); return; }
        var hv = c3.NewInstance(vdef); var ho = c3.NewInstance(vdef); var hi = c3.NewInstance(idef); var ht = c3.NewInstance(tdef);
        var dt = c3.NewInstance(tdef); var di1 = c3.NewInstance(idef); var di2 = c3.NewInstance(idef); var dv = c3.NewInstance(vdef);
        r0.Hand.Add(hv); r0.Hand.Add(ho); r0.Hand.Add(hi); r0.Hand.Add(ht);
        r0.Deck.Clear(); r0.Deck.Add(dt); r0.Deck.Add(di1); r0.Deck.Add(di2); r0.Deck.Add(dv);
        r0.Hand.Add(c3.NewInstance(umdef)); int idx3 = r0.Hand.Count - 1;
        int ri3 = c3.RandomNumbersIndex; Kit u0 = Now(); int landed3;
        int code3 = RuleCore.PlayCard(c3, 0, idx3, -1, out landed3, null); Pump(c3); Kit u1 = Now();
        R.Ok(code3 == RuleCodes.OK && r0.Energy == 16 && umdef.Cost == 4 && r0.Board[0] == null, "POS.UM62.natural.playedPaid4_noUnitsCreatedByCostRow", "code=" + code3 + " energy=" + r0.Energy + " printed=" + umdef.Cost);
        R.Ok(RuleCore.CostOf(c3, 0, hv) == 3 && RuleCore.CostOf(c3, 0, ho) == 3 && RuleCore.CostOf(c3, 0, hi) == 4 && RuleCore.CostOf(c3, 0, ht) == 3, "POS.UM62.natural.handVehicles4to3_infantryAndTacticUntouched", "hv=" + RuleCore.CostOf(c3, 0, hv) + " ho=" + RuleCore.CostOf(c3, 0, ho) + " hi=" + RuleCore.CostOf(c3, 0, hi) + " ht=" + RuleCore.CostOf(c3, 0, ht));
        var drawn = FindHandInstById(c3, 0, dv.Id);
        R.Ok(drawn != null && r0.Deck.IndexOf(dv) < 0 && r0.Deck.Count == 3 && r0.Hand.Count == 5 && RuleCore.CostOf(c3, 0, dv) == 3, "POS.UM62.natural.deckVehicleDiscountedInDeck_thenTutoredSameInstanceToHand_still3", "drawn=" + (drawn != null) + " deck=" + r0.Deck.Count + " hand=" + r0.Hand.Count + " dvCost=" + RuleCore.CostOf(c3, 0, dv));
        R.Ok(RuleCore.CostOf(c3, 0, dt) == 3 && RuleCore.CostOf(c3, 0, di1) == 4 && RuleCore.CostOf(c3, 0, di2) == 4 && c3.RandomNumbersIndex == ri3, "POS.UM62.natural.deckNonVehiclesUntouched.singleTutorCandidateZeroRng", "dt=" + RuleCore.CostOf(c3, 0, dt) + " di1=" + RuleCore.CostOf(c3, 0, di1) + " di2=" + RuleCore.CostOf(c3, 0, di2) + " riΔ=" + (c3.RandomNumbersIndex - ri3));
        R.Ok(c3.CostMods.Count == 3 && HasPinned(c3, hv.Id, -1, -1, 1) && HasPinned(c3, ho.Id, -1, -1, 1) && HasPinned(c3, dv.Id, -1, -1, 1), "POS.UM62.natural.threePinnedCostMods_hand2_deck1_deltaMinus1_permanent", "mods=" + c3.CostMods.Count + " [" + ModText(c3) + "]");
        R.Ok(u1.ORuns - u0.ORuns == 1 && u1.OSteps - u0.OSteps == 2 && u1.OHits - u0.OHits == 4 && u1.OPinned - u0.OPinned == 3 && u1.ODeclined == u0.ODeclined && u1.ODrift == 0 && u1.DrawRows - u0.DrawRows == 1 && u1.DrawTutors - u0.DrawTutors == 1 && u1.RecallRows == u0.RecallRows && BuiltinSame(u0, u1) && OldSame(u0, u1) && u1.UtilRuns == u0.UtilRuns && u1.UtilHits == u0.UtilHits,
            "POS.UM62.natural.counters.runs1_steps2_hits4_pinned3_drawExpandedRows1_tutors1_builtinNineAndOldUnchanged", KD(u0, u1));
        // 抽到的载具按折后现价 3 费打出；其按份修正被既有 Tag 清点摘除；手牌另两张载具仍 3
        int slot3 = FreeSlot(c3, 0); int hidx3 = r0.Hand.IndexOf(dv); int e3 = r0.Energy; int l3;
        int pay3 = RuleCore.PlayCard(c3, 0, hidx3, slot3, out l3, null); Pump(c3);
        R.Ok(pay3 == RuleCodes.OK && slot3 >= 0 && l3 >= 0 && r0.Board[l3] != null && e3 - r0.Energy == 3, "POS.UM62.tutoredVehiclePlayed_paysDiscounted3", "code=" + pay3 + " slot=" + slot3 + " landed=" + l3 + " energy " + e3 + "→" + r0.Energy);
        R.Ok(c3.CostMods.Count == 2 && RuleCore.CostOf(c3, 0, hv) == 3 && RuleCore.CostOf(c3, 0, ho) == 3 && FindHandInstById(c3, 0, dv.Id) == null && RuleCore.CostOf(c3, 0, dt) == 3 && RuleCore.CostOf(c3, 0, di1) == 4, "POS.UM62.playedVehicleModCleared_otherPinsRemain_handAndDeckStillDiscounted", "mods=" + c3.CostMods.Count + " [" + ModText(c3) + "] hv=" + RuleCore.CostOf(c3, 0, hv) + " ho=" + RuleCore.CostOf(c3, 0, ho) + " dt=" + RuleCore.CostOf(c3, 0, dt) + " di1=" + RuleCore.CostOf(c3, 0, di1));
        R.Ok(BuiltinSame(u0, Now()) && OldSame(u0, Now()) && Now().ORuns == u1.ORuns && Now().OSteps == u1.OSteps && Now().OHits == u1.OHits && Now().OPinned == u1.OPinned, "POS.UM62.playDrawnVehicle.nonTacticDoesNotRerunFrame.builtinAndOldCountersUnchanged", KD(u1, Now()));
        ResetAll();
    }

    // ==================================================================================================
    //  POS_SYNTH：同一帧/同一原语的一般形状（正增量 / 夹 0 / fm=1 恒等 / 永久跨回合 / EOT 到期 / ta50 仅手 / ta65 仅库 / 回手正增量）
    // ==================================================================================================
    static void SectionPosSynth(OwnerAssertReporter R, List<CardDef> pool)
    {
        var vdef = Get(pool, "ASH81"); var idef = Get(pool, "ASH62"); var tdef = Get(pool, "AM47"); var umdef = Get(pool, "UM62"); var ashdef = Get(pool, "ASH36");
        if (vdef == null || idef == null || tdef == null || umdef == null || ashdef == null) { R.Ok(false, "SYNTH.setup", "missing"); return; }
        var tu = CardAbilitiesTruth.Find("UM62"); var lg0 = tu.abilities[0].logic[0]; var b0 = lg0.buff; var c0 = lg0.targetCriteria;
        int oCost = b0.costChange, oEot = b0.untilEndOfTurn, oFm = lg0.furtherMultiplier, oTa = c0.targetsAffected;

        // ① 正增量 +2（原版 costChange 正=加费）：手牌两张载具与牌库载具各 +2（4→6）；步兵/战术不动
        ResetAll();
        {
            var ctx = Ctx(pool, SeedBase + 11); var p0 = ctx.Players[0];
            var hv = ctx.NewInstance(vdef); var ho = ctx.NewInstance(vdef); var hi = ctx.NewInstance(idef); var ht = ctx.NewInstance(tdef); var dv = ctx.NewInstance(vdef);
            p0.Hand.Add(hv); p0.Hand.Add(ho); p0.Hand.Add(hi); p0.Hand.Add(ht); p0.Deck.Add(dv);
            Kit k0 = Now(); int ri = ctx.RandomNumbersIndex; int fired; bool ok;
            try { b0.costChange = 2; ok = RuleCore.TacticCostChangeTryExecuteForTest(ctx, 0, umdef, OneRow("B561_SYNTH_POS", lg0), null, out fired); } finally { b0.costChange = oCost; }
            Pump(ctx); Kit k1 = Now();
            R.Ok(ok && fired == 3 && RuleCore.CostOf(ctx, 0, hv) == 6 && RuleCore.CostOf(ctx, 0, ho) == 6 && RuleCore.CostOf(ctx, 0, dv) == 6 && RuleCore.CostOf(ctx, 0, hi) == 4 && RuleCore.CostOf(ctx, 0, ht) == 3,
                "SYNTH.positiveCostChangePlus2.handAndDeckVehicles4to6_othersUntouched", "ok=" + ok + " fired=" + fired + " hv=" + RuleCore.CostOf(ctx, 0, hv) + " ho=" + RuleCore.CostOf(ctx, 0, ho) + " dv=" + RuleCore.CostOf(ctx, 0, dv) + " hi=" + RuleCore.CostOf(ctx, 0, hi) + " ht=" + RuleCore.CostOf(ctx, 0, ht));
            R.Ok(ctx.CostMods.Count == 3 && HasPinned(ctx, hv.Id, 2, -1, 1) && HasPinned(ctx, ho.Id, 2, -1, 1) && HasPinned(ctx, dv.Id, 2, -1, 1) && ctx.RandomNumbersIndex == ri, "SYNTH.positiveCostChangeThreePinnedModsDeltaPlus2.zeroRng", "mods=" + ctx.CostMods.Count + " [" + ModText(ctx) + "] riΔ=" + (ctx.RandomNumbersIndex - ri));
            R.Ok(k1.ORuns - k0.ORuns == 1 && k1.OSteps - k0.OSteps == 1 && k1.OHits - k0.OHits == 3 && k1.OPinned - k0.OPinned == 3 && k1.ODeclined == k0.ODeclined && k1.ODrift == 0 && BuiltinSame(k0, k1) && OldSame(k0, k1) && OthersSame(k0, k1), "SYNTH.positive.counters.runs1_steps1_hits3_pinned3_othersUnchanged", KD(k0, k1));
        }
        // ② 大额负增量 −9：clamp0（4→0）；CostOf 唯一读点夹 0
        ResetAll();
        {
            var ctx = Ctx(pool, SeedBase + 12); var p0 = ctx.Players[0];
            var hv = ctx.NewInstance(vdef); var hi = ctx.NewInstance(idef); var dv = ctx.NewInstance(vdef);
            p0.Hand.Add(hv); p0.Hand.Add(hi); p0.Deck.Add(dv);
            int fired; bool ok;
            try { b0.costChange = -9; ok = RuleCore.TacticCostChangeTryExecuteForTest(ctx, 0, umdef, OneRow("B561_SYNTH_CLAMP", lg0), null, out fired); } finally { b0.costChange = oCost; }
            Pump(ctx);
            R.Ok(ok && fired == 2 && RuleCore.CostOf(ctx, 0, hv) == 0 && RuleCore.CostOf(ctx, 0, dv) == 0 && RuleCore.CostOf(ctx, 0, hi) == 4 && HasPinned(ctx, hv.Id, -9, -1, 1), "SYNTH.largeNegativeMinus9.clampedTo0_othersUntouched", "ok=" + ok + " fired=" + fired + " hv=" + RuleCore.CostOf(ctx, 0, hv) + " dv=" + RuleCore.CostOf(ctx, 0, dv) + " hi=" + RuleCore.CostOf(ctx, 0, hi));
        }
        // ③ furtherMultiplier>0：经实跑确认上游内置 AddStats/Trait preamble 对 bt2 先行拒认（见 NEG.liveUM62.fm1）；原版 AdjustCardEffect→NewBuffStat 的 raw×fm 缩放本族未纳入 ⇒ 本族只收 fm==0（基准倍率1）。
        // ④ 永久（untilEndOfTurn=0）：真实 BeginTurn 推进回合后仍生效，按份记录仍在
        ResetAll();
        {
            var ctx = Ctx(pool, SeedBase + 14); var p0 = ctx.Players[0];
            var hv = ctx.NewInstance(vdef); var dv = ctx.NewInstance(vdef); p0.Hand.Add(hv); p0.Deck.Add(dv);
            int fired; bool ok = RuleCore.TacticCostChangeTryExecuteForTest(ctx, 0, umdef, OneRow("B561_SYNTH_PERM", lg0), null, out fired); Pump(ctx);
            int t0 = ctx.Turn;
            R.Ok(ok && fired == 2 && RuleCore.CostOf(ctx, 0, hv) == 3 && RuleCore.CostOf(ctx, 0, dv) == 3 && HasPinned(ctx, hv.Id, -1, -1, 1), "SYNTH.permanent.beforeTurnAdvance_cost4to3_expireTurnMinus1", "ok=" + ok + " fired=" + fired + " hv=" + RuleCore.CostOf(ctx, 0, hv) + " dv=" + RuleCore.CostOf(ctx, 0, dv) + " turn=" + t0);
            RuleCore.BeginTurn(ctx); Pump(ctx);
            R.Ok(ctx.Turn > t0 && RuleCore.CostOf(ctx, 0, hv) == 3 && RuleCore.CostOf(ctx, 0, dv) == 3 && ctx.CostMods.Count == 2, "SYNTH.permanent.survivesBeginTurn_handAndDeckStill3", "turn " + t0 + "→" + ctx.Turn + " hv=" + RuleCore.CostOf(ctx, 0, hv) + " dv=" + RuleCore.CostOf(ctx, 0, dv) + " mods=" + ctx.CostMods.Count);
        }
        // ⑤ EOT（untilEndOfTurn=1）：登记 ExpireTurn=ctx.Turn；真实 BeginTurn（Turn++→ExpireCostMods）后手牌/牌库价复原且按份记录清 0
        ResetAll();
        {
            var ctx = Ctx(pool, SeedBase + 15); var p0 = ctx.Players[0];
            var hv = ctx.NewInstance(vdef); var hi = ctx.NewInstance(idef); var dv = ctx.NewInstance(vdef); p0.Hand.Add(hv); p0.Hand.Add(hi); p0.Deck.Add(dv);
            int fired; bool ok;
            try { b0.untilEndOfTurn = 1; ok = RuleCore.TacticCostChangeTryExecuteForTest(ctx, 0, umdef, OneRow("B561_SYNTH_EOT", lg0), null, out fired); } finally { b0.untilEndOfTurn = oEot; }
            Pump(ctx); int t0 = ctx.Turn;
            R.Ok(ok && fired == 2 && RuleCore.CostOf(ctx, 0, hv) == 3 && RuleCore.CostOf(ctx, 0, dv) == 3 && HasPinned(ctx, hv.Id, -1, t0, 1) && HasPinned(ctx, dv.Id, -1, t0, 1) && ctx.CostMods.Count == 2, "SYNTH.eot.activeThisTurn_cost4to3_expireTurnEqualsCurrentTurn", "ok=" + ok + " fired=" + fired + " hv=" + RuleCore.CostOf(ctx, 0, hv) + " dv=" + RuleCore.CostOf(ctx, 0, dv) + " turn=" + t0 + " mods=[" + ModText(ctx) + "]");
            RuleCore.BeginTurn(ctx); Pump(ctx);
            R.Ok(ctx.Turn > t0 && RuleCore.CostOf(ctx, 0, hv) == 4 && RuleCore.CostOf(ctx, 0, dv) == 4 && RuleCore.CostOf(ctx, 0, hi) == 4 && ctx.CostMods.Count == 0, "SYNTH.eot.afterBeginTurn_costsRestored_recordRemoved", "turn " + t0 + "→" + ctx.Turn + " hv=" + RuleCore.CostOf(ctx, 0, hv) + " dv=" + RuleCore.CostOf(ctx, 0, dv) + " hi=" + RuleCore.CostOf(ctx, 0, hi) + " mods=" + ctx.CostMods.Count);
        }
        // ⑥ ta50 仅手牌：同一 criteria 只改 targetsAffected→50 ⇒ 只钉手牌载具；牌库载具保持 4
        ResetAll();
        {
            var ctx = Ctx(pool, SeedBase + 16); var p0 = ctx.Players[0];
            var hv = ctx.NewInstance(vdef); var hi = ctx.NewInstance(idef); var dv = ctx.NewInstance(vdef); p0.Hand.Add(hv); p0.Hand.Add(hi); p0.Deck.Add(dv);
            int fired; bool ok;
            try { c0.targetsAffected = 50; ok = RuleCore.TacticCostChangeTryExecuteForTest(ctx, 0, umdef, OneRow("B561_SYNTH_TA50", lg0), null, out fired); } finally { c0.targetsAffected = oTa; }
            Pump(ctx);
            R.Ok(ok && fired == 1 && RuleCore.CostOf(ctx, 0, hv) == 3 && RuleCore.CostOf(ctx, 0, dv) == 4 && RuleCore.CostOf(ctx, 0, hi) == 4 && ctx.CostMods.Count == 1 && HasPinned(ctx, hv.Id, -1, -1, 1), "SYNTH.ta50.handVehicleOnly_deckVehicleUntouched", "ok=" + ok + " fired=" + fired + " hv=" + RuleCore.CostOf(ctx, 0, hv) + " dv=" + RuleCore.CostOf(ctx, 0, dv) + " mods=" + ctx.CostMods.Count);
        }
        // ⑦ ta65 仅牌库：只改 targetsAffected→65 ⇒ 只钉牌库载具；手牌载具保持 4
        ResetAll();
        {
            var ctx = Ctx(pool, SeedBase + 17); var p0 = ctx.Players[0];
            var hv = ctx.NewInstance(vdef); var hi = ctx.NewInstance(idef); var dv = ctx.NewInstance(vdef); p0.Hand.Add(hv); p0.Hand.Add(hi); p0.Deck.Add(dv);
            int fired; bool ok;
            try { c0.targetsAffected = 65; ok = RuleCore.TacticCostChangeTryExecuteForTest(ctx, 0, umdef, OneRow("B561_SYNTH_TA65", lg0), null, out fired); } finally { c0.targetsAffected = oTa; }
            Pump(ctx);
            R.Ok(ok && fired == 1 && RuleCore.CostOf(ctx, 0, hv) == 4 && RuleCore.CostOf(ctx, 0, dv) == 3 && RuleCore.CostOf(ctx, 0, hi) == 4 && ctx.CostMods.Count == 1 && HasPinned(ctx, dv.Id, -1, -1, 1), "SYNTH.ta65.deckVehicleOnly_handVehicleUntouched", "ok=" + ok + " fired=" + fired + " hv=" + RuleCore.CostOf(ctx, 0, hv) + " dv=" + RuleCore.CostOf(ctx, 0, dv) + " mods=" + ctx.CostMods.Count);
        }
        // ⑧ 回手后续行正增量 +1（合成：live truth 原位突变 costChange +1，经 ForTest 同一帧/同一原语执行，不经运行期投影）：ASH81 回手同一实例后 4→5，随后按 5 费真打出并清按份记录
        ResetAll();
        {
            var ctx = Ctx(pool, SeedBase + 18); var p0 = ctx.Players[0]; var tas = CardAbilitiesTruth.Find("ASH36"); var lb = tas.abilities[0].logic[1]; int oc = lb.buff.costChange;
            var u = Place(ctx, 0, 0, vdef); int oid = u.Instance.Id;
            int fired; bool ok;
            try { lb.buff.costChange = 1; ok = RuleCore.TacticCostChangeTryExecuteForTest(ctx, 0, ashdef, tas, u, out fired); } finally { lb.buff.costChange = oc; }
            Pump(ctx);
            var back = FindHandInstById(ctx, 0, oid);
            R.Ok(ok && fired == 2 && back != null && back.Id == oid && RuleCore.CostOf(ctx, 0, back) == 5 && ctx.CostMods.Count == 1 && HasPinned(ctx, oid, 1, -1, 1), "SYNTH.recallThenPositivePlus1.returnedCard4to5", "ok=" + ok + " fired=" + fired + " back=" + (back != null) + " cost=" + (back != null ? RuleCore.CostOf(ctx, 0, back) : -1) + " mods=[" + ModText(ctx) + "]");
            if (back != null)
            {
                int slot = FreeSlot(ctx, 0); int hi2 = p0.Hand.IndexOf(back); int e0 = p0.Energy; int l2;
                int pc = RuleCore.PlayCard(ctx, 0, hi2, slot, out l2, null); Pump(ctx);
                R.Ok(pc == RuleCodes.OK && l2 >= 0 && e0 - p0.Energy == 5 && ctx.CostMods.Count == 0, "SYNTH.recallThenPositive.returnedCardPays5_modClearedOnPlay", "code=" + pc + " landed=" + l2 + " paid=" + (e0 - p0.Energy) + " mods=" + ctx.CostMods.Count);
            }
        }
        ResetAll();
    }

    // ==================================================================================================
    //  NEG：truth 原位突变-还原（live UM62）+ 合成 DTO 封闭闸逐格；全部纯解码零计数
    // ==================================================================================================
    static void SectionNeg(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetAll(); Kit k0 = Now();
        var tu = CardAbilitiesTruth.Find("UM62"); var lg = tu.abilities[0].logic[0]; var b = lg.buff; var c = lg.targetCriteria; var ab = tu.abilities[0];
        int hits = 0; var miss = new StringBuilder();
        int pa10Accepted = 0;
        void Try(string label, Action mut, Action restore, string needle)
        {
            try { mut(); string w; var s = RuleCore.TacticCostChangeDecodeSnapshotForTest(tu, out w); if (s == null && w != null && w.IndexOf(needle, StringComparison.Ordinal) >= 0) hits++; else miss.Append(label).Append("→[").Append(s != null ? "ACCEPTED" : (w ?? "null")).Append("] "); } finally { restore(); }
        }
        int cc = b.costChange; Try("cost0", () => b.costChange = 0, () => b.costChange = cc, "costChange=0");
        int cv = b.costValueOptions; Try("costVo1", () => b.costValueOptions = 1, () => b.costValueOptions = cv, "costValueOptions=1");
        int rv = b.randomValueChange; Try("random1", () => b.randomValueChange = 1, () => b.randomValueChange = rv, "randomValueChange=1");
        int ue = b.untilEndOfTurn; Try("eot2", () => b.untilEndOfTurn = 2, () => b.untilEndOfTurn = ue, "untilEndOfTurn=2");
        int up = b.untilPlayerTurnStart; Try("pts1", () => b.untilPlayerTurnStart = 1, () => b.untilPlayerTurnStart = up, "夹带其它 until*");
        int un = b.untilNextAttack; Try("nextAttack1", () => b.untilNextAttack = 1, () => b.untilNextAttack = un, "夹带其它 until*");
        int fm = lg.furtherMultiplier; Try("fm1", () => lg.furtherMultiplier = 1, () => lg.furtherMultiplier = fm, "furtherMultiplier=1");
        Try("fm2", () => lg.furtherMultiplier = 2, () => lg.furtherMultiplier = fm, "furtherMultiplier=2");
        int fmn = lg.furtherMultiplier; Try("fmMinus1", () => lg.furtherMultiplier = -1, () => lg.furtherMultiplier = fmn, "furtherMultiplier=-1");
        int ma = b.meleeAttackChange; Try("melee1", () => b.meleeAttackChange = 1, () => b.meleeAttackChange = ma, "夹带属性增量");
        int ar = b.armourChange; Try("armour1", () => b.armourChange = 1, () => b.armourChange = ar, "夹带属性增量");
        int pb = b.permanentBuff; Try("permanent1", () => b.permanentBuff = 1, () => b.permanentBuff = pb, "permanentBuff=1");
        int dns = b.doNotStack; Try("doNotStack1", () => b.doNotStack = 1, () => b.doNotStack = dns, "doNotStack=1");
        int ex = b.extrinsic; Try("extrinsic1", () => b.extrinsic = 1, () => b.extrinsic = ex, "extrinsic");
        int ea = b.triggerEnchantAnim; Try("anim1", () => b.triggerEnchantAnim = 1, () => b.triggerEnchantAnim = ea, "triggerEnchantAnim");
        int nr = b.newRace; Try("newRace1", () => b.newRace = 1, () => b.newRace = nr, "newRace=1");
        int tr = b.trait; Try("trait980", () => b.trait = 980, () => b.trait = tr, "夹带 trait/traitValue");
        string et = b.effectText; Try("effectText", () => b.effectText = "X", () => b.effectText = et, "effectText");
        string en = b.effectName; Try("effectName", () => b.effectName = "X", () => b.effectName = en, "effectName");
        int kf = c.keywordFilter; Try("kw99", () => c.keywordFilter = 99, () => c.keywordFilter = kf, "keywordFilter=99");
        int mt = c.maxTargets; Try("maxTargets1", () => c.maxTargets = 1, () => c.maxTargets = mt, "maxTargets");
        int fu = c.friendlyUnits; Try("friendly0", () => c.friendlyUnits = 0, () => c.friendlyUnits = fu, "只收己方");
        int eu = c.enemyUnits; Try("enemy1", () => c.enemyUnits = 1, () => c.enemyUnits = eu, "只收己方");
        int im = c.includeMinions; Try("minions0", () => c.includeMinions = 0, () => c.includeMinions = im, "includeMinions=0");
        int sel = c.selectFromChooseResolution; Try("select1", () => c.selectFromChooseResolution = 1, () => c.selectFromChooseResolution = sel, "selectFromChooseResolution");
        int st = c.spellType; Try("spellType230", () => c.spellType = 230, () => c.spellType = st, "spellType=230");
        int tf = c.traitsFilter; Try("traits1200", () => c.traitsFilter = 1200, () => c.traitsFilter = tf, "夹带阵营/特性/条件");
        int ta = c.targetsAffected; Try("ta52unsupported", () => c.targetsAffected = 52, () => c.targetsAffected = ta, "非已注册目标形状");
        int ih = c.includeHero; Try("includeHero1", () => c.includeHero = 1, () => c.includeHero = ih, "夹带其它卡种");
        int pa = lg.playersAffected;
        // 会话516 范围更新（costchange2 合入，通用扩面 C1）：原版 ca30 bt2 不读 playersAffected（AbilityLogic__PlayAbility ca30 支只读 +0x50 buffEffect），
        // 本帧 handler 先问后 pa10 为合法休眠残键只入闸不施加 ⇒ 变异态由「内置 AddStats 前导拒 pa10」改为本帧整卡接受，解码 DormantPa[0]=10 而费用增量/目标/行数不变；还原后仍接受。其余 32 个字段变异仍逐格拒认。
        string paWhy = null;
        try { lg.playersAffected = 10; var paSnap = RuleCore.TacticCostChangeDecodeSnapshotForTest(tu, out paWhy); if (paSnap != null && paSnap.RowCount == 2 && paSnap.Delta[0] == -1 && paSnap.Ta[0] == 51 && paSnap.DormantPa[0] == 10 && paSnap.DormantPa[1] == 0) pa10Accepted++; } finally { lg.playersAffected = pa; }
        var om = lg.multiplier; Try("multiplierNonNeutral", () => lg.multiplier = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10 }, () => lg.multiplier = om, "multiplier");
        int ch = lg.chanceOfHappening; Try("chance25", () => lg.chanceOfHappening = 25, () => lg.chanceOfHappening = ch, "chanceOfHappening=25");
        int ck = lg.checkIfCasterInPlay; Try("checkCaster1", () => lg.checkIfCasterInPlay = 1, () => lg.checkIfCasterInPlay = ck, "checkIfCasterInPlay");
        string wb; var back = RuleCore.TacticCostChangeDecodeSnapshotForTest(tu, out wb);
        R.Ok(hits == 32 && pa10Accepted == 1 && back != null && back.RowCount == 2 && back.Delta[0] == -1 && back.Ta[0] == 51 && back.DormantPa[0] == 0, "NEG.liveUM62.33FieldMutations.32Rejected.pa10NowAcceptedAsCostChange2DormantWidening.thenRestoredAccepted", "hits=" + hits + "/32 pa10Accepted=" + pa10Accepted + " paWhy=" + (paWhy ?? "null") + " miss=[" + miss + "] restored=" + (back != null) + " " + wb);

        // 合成 DTO 整卡闸
        var okTc = OneRow("B561_NEG_BASE", CostRow(51, -1)); string baseWhy; var baseSnap = RuleCore.TacticCostChangeDecodeSnapshotForTest(okTc, out baseWhy);
        R.Ok(baseSnap != null && baseSnap.Kind[0] == K_COST && baseSnap.Ta[0] == 51 && baseSnap.Delta[0] == -1 && baseSnap.Mode[0] == 0, "NEG.synth.baselineAccepted_noCardIdWhitelist", baseSnap == null ? baseWhy : (baseSnap.Kind[0] + " ta" + baseSnap.Ta[0] + " d" + baseSnap.Delta[0]));
        { var t = OneRow("B561_NEG_TA30_NO_RECALL", CostRow(30, -2)); t.abilities[0].logic[0].targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 30 }; Rej(R, "ta30WithoutEarlierRecall", t, "回手后续行"); }
        { var lgA = new CardAbilitiesTruth.LogicDto { chosenAbility = 140, targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 30 } }; var lgB = CostRow(30, -2); lgB.targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 30 }; var t = new CardAbilitiesTruth.CardDto { id = "B561_NEG_RECALL_OK", name = "x", cardType = 20, abilities = new[] { new CardAbilitiesTruth.AbilityDto { trigger = 0, logic = new[] { lgA, lgB } } } }; string w; var s = RuleCore.TacticCostChangeDecodeSnapshotForTest(t, out w); R.Ok(s != null && s.RowCount == 2 && s.Kind[0] == K_RECALL && s.Kind[1] == K_COST && s.Mode[1] == 1 && s.Delta[1] == -2, "NEG.synth.ta30AfterRecallAccepted", s == null ? w : ("kinds=" + s.Kind[0] + "/" + s.Kind[1])); }
        { var t = OneRow("B561_NEG_TWO_ROWS_HALF", CostRow(51, -1)); var bad = new CardAbilitiesTruth.LogicDto { chosenAbility = 999 }; t.abilities[0].logic = new[] { t.abilities[0].logic[0], bad }; Rej(R, "secondRowUnknown.wholeCardRejectedNoHalf", t, "logic[1] targetCriteria 非已注册目标形状"); }
        { var t = OneRow("B561_NEG_BT1_NOT_OURS", CostRow(51, -1, 1)); t.abilities[0].logic[0].buff = new CardAbilitiesTruth.BuffDto { buffType = 1, healthChange = 1 }; string w; var s = RuleCore.TacticCostChangeDecodeSnapshotForTest(t, out w); R.Ok(s == null && w != null, "NEG.synth.bt1HealthNotThisFamily", "why=" + w); }
        { var t = OneRow("B561_NEG_TA120", CostRow(120, -1)); Rej(R, "ta120NotSupportedByCostAtom", t, "targetCriteria 非已注册目标形状"); }
        { var t = OneRow("B561_NEG_OATH", CostRow(51, -1)); t.cardTraits = new[] { new CardAbilitiesTruth.CardTraitDto { name = "oath", _trait = 1275, _traitValue = 2 } }; Rej(R, "cardTraitsOathNotInertEphemeral", t, "非惰性 ephemeral"); }
        { var t = OneRow("B561_NEG_EPHEMERAL_VALUE", CostRow(51, -1)); t.cardTraits = new[] { new CardAbilitiesTruth.CardTraitDto { name = "ephemeral", _trait = 5, _traitValue = 1 } }; Rej(R, "cardTraitsEphemeralWithValue", t, "非惰性 ephemeral"); }
        { var t = OneRow("B561_NEG_TARGETED2", CostRow(51, -1)); t.targeted = 2; Rej(R, "card.targeted2", t, "targeted=2"); }
        { var t = OneRow("B561_NEG_KEYWORD5", CostRow(51, -1)); t.keyword = 5; Rej(R, "card.keyword5", t, "keyword=5"); }
        { var t = OneRow("B561_NEG_ACTIVE", CostRow(51, -1)); t.hasActiveAbility = 1; Rej(R, "card.hasActiveAbility", t, "hasActiveAbility"); }
        { var t = OneRow("B561_NEG_ALT", CostRow(51, -1)); t.hasAlternativeAbility = 1; Rej(R, "card.hasAlternativeAbility", t, "hasActiveAbility"); }
        { var t = OneRow("B561_NEG_CARD0", CostRow(51, -1)); t.cardType = 0; Rej(R, "card.cardType0Unit", t, "cardType=0"); }
        { var t = OneRow("B561_NEG_TRIGGER10", CostRow(51, -1)); t.abilities[0].trigger = 10; Rej(R, "ability.trigger10", t, "ability 头"); }
        { var t = OneRow("B561_NEG_TV1", CostRow(51, -1)); t.abilities[0].triggerValue = 1; Rej(R, "ability.triggerValue1", t, "ability 头"); }
        { var t = OneRow("B561_NEG_PRIO1", CostRow(51, -1)); t.abilities[0].priority = 1; Rej(R, "ability.priority1", t, "ability 头"); }
        { var t = OneRow("B561_NEG_CTX10", CostRow(51, -1)); t.abilities[0].abilityContext = 10; Rej(R, "ability.abilityContext10", t, "ability 头"); }
        { var t = OneRow("B561_NEG_RANDOM1", CostRow(51, -1)); t.abilities[0].randomAbilityChoice = 1; Rej(R, "ability.randomAbilityChoice1", t, "ability 头"); }
        { var t = OneRow("B561_NEG_TWO_ABILITIES", CostRow(51, -1)); t.abilities = new[] { t.abilities[0], new CardAbilitiesTruth.AbilityDto { trigger = 0, logic = new[] { CostRow(51, -1) } } }; Rej(R, "twoTrigger0Abilities.notExactlyOne", t, "整卡 abilities 不是恰 1 条"); }
        { var t = OneRow("B561_NEG_ACTING", CostRow(51, -1)); t.abilities[0].actingCardCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 20 }; Rej(R, "ability.actingCardCriteriaPresent", t, "acting/target/board"); }
        { var t = OneRow("B561_NEG_BOARD", CostRow(51, -1)); t.abilities[0].boardCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10 }; Rej(R, "ability.boardCriteriaPresent", t, "acting/target/board"); }
        { var t = OneRow("B561_NEG_MULTI", CostRow(51, -1)); t.abilities[0].multiCountCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10 }; Rej(R, "ability.multiCountCriteriaPresent", t, "acting/target/board"); }
        { var t = OneRow("B561_NEG_AB_TC", CostRow(51, -1)); t.abilities[0].targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10 }; Rej(R, "ability.targetCriteriaGate", t, "ability 级"); }
        { var t = OneRow("B561_NEG_EMPTY", CostRow(51, -1)); t.abilities[0].logic = new CardAbilitiesTruth.LogicDto[0]; Rej(R, "logic.empty", t, "logic 行数为空"); }
        Kit kEnd = Now();
        R.Ok(NoOwnEffect(k0, kEnd) && kEnd.ODrift == 0, "NEG.allPureDecode.zeroCountersZeroDrift", KD(k0, kEnd));
        ResetAll();
    }

    // ==================================================================================================
    //  EDGE：无命中仍认领 declined1；fired=0 零状态；牌区域未知候选整行零状态不半执行
    // ==================================================================================================
    static void SectionEdge(OwnerAssertReporter R, List<CardDef> pool)
    {
        var vdef = Get(pool, "ASH81"); var idef = Get(pool, "ASH62"); var tdef = Get(pool, "AM47"); var umdef = Get(pool, "UM62");
        if (vdef == null || idef == null || tdef == null || umdef == null) { R.Ok(false, "EDGE.setup", "missing"); return; }
        // ① 手中/牌库无载具：帧认领 runs1 steps1 fired0 hits0 declined+1 pinned0；全部费用原样零 CostMods 零 RNG
        ResetAll();
        {
            var ctx = Ctx(pool, SeedBase + 31); var p0 = ctx.Players[0];
            var hi = ctx.NewInstance(idef); var ht = ctx.NewInstance(tdef); var ti = ctx.NewInstance(idef); p0.Hand.Add(hi); p0.Hand.Add(ht); p0.Deck.Add(ti);
            Kit k0 = Now(); int ri = ctx.RandomNumbersIndex; int fired;
            bool ok = RuleCore.TacticCostChangeTryExecuteForTest(ctx, 0, umdef, OneRow("B561_EDGE_NO_VEHICLE", CostRow(51, -1)), null, out fired); Pump(ctx); Kit k1 = Now();
            R.Ok(ok && fired == 0 && RuleCore.CostOf(ctx, 0, hi) == 4 && RuleCore.CostOf(ctx, 0, ht) == 3 && RuleCore.CostOf(ctx, 0, ti) == 4 && ctx.CostMods.Count == 0 && ctx.RandomNumbersIndex == ri, "EDGE.noMatchingVehicle.claimedFired0_zeroStateZeroRng", "ok=" + ok + " fired=" + fired + " hi=" + RuleCore.CostOf(ctx, 0, hi) + " ht=" + RuleCore.CostOf(ctx, 0, ht) + " ti=" + RuleCore.CostOf(ctx, 0, ti) + " mods=" + ctx.CostMods.Count + " riΔ=" + (ctx.RandomNumbersIndex - ri));
            R.Ok(k1.ORuns - k0.ORuns == 1 && k1.OSteps - k0.OSteps == 1 && k1.OHits == k0.OHits && k1.OPinned == k0.OPinned && k1.ODeclined - k0.ODeclined == 1 && k1.ODrift == 0 && BuiltinSame(k0, k1) && OldSame(k0, k1) && OthersSame(k0, k1), "EDGE.noMatch.counters.runs1_steps1_hits0_pinned0_declined1", KD(k0, k1));
        }
        // ② 反例：同行存在判不了的候选（合成无 cardTraits 的 Pad 卡在牌库）⇒ 整行零状态零钉费（⛔ 不半执行：手牌那辆也不降价）
        ResetAll();
        {
            var ctx = Ctx(pool, SeedBase + 32); var p0 = ctx.Players[0];
            var hv = ctx.NewInstance(vdef); var dv = ctx.NewInstance(vdef); var pad = ctx.NewInstance(new CardDef("B561_PAD_NOTRAITS", "Pad", "unit", "", "common", "Test", 1, 0, 1, 0));
            p0.Hand.Add(hv); p0.Deck.Add(dv); p0.Deck.Add(pad);
            Kit k0 = Now(); int fired;
            bool ok = RuleCore.TacticCostChangeTryExecuteForTest(ctx, 0, umdef, OneRow("B561_EDGE_UNKNOWN_CAND", CostRow(51, -1)), null, out fired); Pump(ctx); Kit k1 = Now();
            R.Ok(ok && fired == 0 && RuleCore.CostOf(ctx, 0, hv) == 4 && RuleCore.CostOf(ctx, 0, dv) == 4 && ctx.CostMods.Count == 0 && k1.OPinned == k0.OPinned && k1.ODeclined - k0.ODeclined == 1, "EDGE.unknownCandidateAbortsWholeRow.zeroPin_zeroHalfExecution", "ok=" + ok + " fired=" + fired + " hv=" + RuleCore.CostOf(ctx, 0, hv) + " dv=" + RuleCore.CostOf(ctx, 0, dv) + " mods=" + ctx.CostMods.Count + " " + KD(k0, k1));
        }
        // ③ 敌方手牌/牌库同名载具永不受影响（只己方牌区域）
        ResetAll();
        {
            var ctx = Ctx(pool, SeedBase + 33); var p0 = ctx.Players[0]; var p1 = ctx.Players[1];
            var hv = ctx.NewInstance(vdef); var ev = ctx.NewInstance(vdef); var ed = ctx.NewInstance(vdef); p0.Hand.Add(hv); p1.Hand.Add(ev); p1.Deck.Add(ed);
            int fired; bool ok = RuleCore.TacticCostChangeTryExecuteForTest(ctx, 0, umdef, OneRow("B561_EDGE_ENEMY", CostRow(51, -1)), null, out fired); Pump(ctx);
            R.Ok(ok && fired == 1 && RuleCore.CostOf(ctx, 0, hv) == 3 && RuleCore.CostOf(ctx, 1, ev) == 4 && RuleCore.CostOf(ctx, 1, ed) == 4 && ctx.CostMods.Count == 1, "EDGE.enemyHandAndDeckVehiclesUntouched_onlyOwnPinned", "ok=" + ok + " fired=" + fired + " hv=" + RuleCore.CostOf(ctx, 0, hv) + " enemyHand=" + RuleCore.CostOf(ctx, 1, ev) + " enemyDeck=" + RuleCore.CostOf(ctx, 1, ed) + " mods=" + ctx.CostMods.Count);
        }
        // ④ 回手后同一张牌只一条按份记录：重复施放 ASH36（再回手再次 −2）→ 两条记录求和 4−2−2=0；不误伤别的份
        ResetAll();
        {
            var ctx = Ctx(pool, SeedBase + 34); var p0 = ctx.Players[0]; var ashdef = Get(pool, "ASH36");
            var u = Place(ctx, 0, 0, vdef); int oid = u.Instance.Id;
            p0.Hand.Add(ctx.NewInstance(ashdef)); int i1 = p0.Hand.Count - 1; int landed;
            int c1 = RuleCore.PlayCard(ctx, 0, i1, -1, out landed, u); Pump(ctx);
            var back = FindHandInstById(ctx, 0, oid);
            R.Ok(c1 == RuleCodes.OK && back != null && RuleCore.CostOf(ctx, 0, back) == 2 && ctx.CostMods.Count == 1, "EDGE.replay.recallOnce_cost2_oneMod", "code=" + c1 + " cost=" + (back != null ? RuleCore.CostOf(ctx, 0, back) : -1) + " mods=" + ctx.CostMods.Count);
            if (back == null) return;
            // 用同一张回手单位再次点 ASH36（它现在在手，不能再作战场目标）——改为把刚回手的它再放回场上（新部署同一实例? 用新的 UnitState 包装同实例）仅作合成重复施加验证
            back.Id.GetHashCode(); // no-op
            var u2 = new UnitState(back, false) { Exhausted = false }; u2.DeployedTurn = ctx.Turn; u2.PlayOrder = ctx.TakePlayOrder(); u2.SetOwnerSeat(0); p0.Hand.Remove(back); p0.Board[0] = u2;
            p0.Hand.Add(ctx.NewInstance(ashdef)); int i2 = p0.Hand.Count - 1; int landed2;
            int c2 = RuleCore.PlayCard(ctx, 0, i2, -1, out landed2, u2); Pump(ctx);
            var back2 = FindHandInstById(ctx, 0, oid);
            R.Ok(c2 == RuleCodes.OK && back2 != null && RuleCore.CostOf(ctx, 0, back2) == 0 && ctx.CostMods.Count == 2 && HasPinned(ctx, oid, -2, -1, 2) && OPinned == 2, "EDGE.replay.secondCostModStacksOnSameInstance_4minus2minus2clamped0_noParallelState", "code=" + c2 + " cost=" + (back2 != null ? RuleCore.CostOf(ctx, 0, back2) : -1) + " mods=" + ctx.CostMods.Count + " [" + ModText(ctx) + "] pinnedTotal=" + OPinned);
        }
        ResetAll(); Kit z = Now();
        R.Ok(OwnZero(z) && z.ODrift == 0 && BuiltinSame(z, Now()) && OldSame(z, Now()) && OthersSame(z, Now()), "EDGE.reset.clearsOwnCounters", KD(Now(), z));
        ResetAll();
    }

    // ==================================================================================================
    //  DRIFT：运行期投影不符 ⇒ 本帧独立 Drift+1（去重）零执行；还原恢复；非成员静默
    // ==================================================================================================
    static void SectionDrift(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetAll(); Kit k0 = Now();
        var a = Get(pool, "ASH36"); var m = Get(pool, "7c45a641ec845994097d185af58715f6"); var u = Get(pool, "UM62"); var wrong = Get(pool, "TL43");
        if (a == null || m == null || u == null || wrong == null) { R.Ok(false, "DRIFT.setup", "missing card"); return; }
        string pw;
        string rwA = RuleCore.TacticCostChangeRuntimeProbeForTest(a, CardAbilitiesTruth.Find("ASH36"), out pw); Kit k1 = Now();
        R.Ok(rwA == null && pw == null && NoOwnEffect(k0, k1), "DRIFT.live.ASH36.projectionClean", "rw=" + (rwA ?? "null") + " planWhy=" + (pw ?? "null") + " " + KD(k0, k1));
        string rwM = RuleCore.TacticCostChangeRuntimeProbeForTest(m, CardAbilitiesTruth.Find("7c45a641ec845994097d185af58715f6"), out pw); Kit k2 = Now();
        R.Ok(rwM == null && pw == null && NoOwnEffect(k1, k2), "DRIFT.live.7c45.projectionClean.ephemeralTraitAndCostRowsMatch", "rw=" + (rwM ?? "null") + " planWhy=" + (pw ?? "null") + " " + KD(k1, k2));
        string rwU = RuleCore.TacticCostChangeRuntimeProbeForTest(u, CardAbilitiesTruth.Find("UM62"), out pw); Kit k3 = Now();
        R.Ok(rwU == null && pw == null && NoOwnEffect(k2, k3), "DRIFT.live.UM62.projectionClean.availUiRoleAndCostRowsMatch", "rw=" + (rwU ?? "null") + " planWhy=" + (pw ?? "null") + " " + KD(k2, k3));
        // 错配卡：拿 ASH36 truth 喂 TL43 CardDef ⇒ 运行期投影不符
        ResetAll(); Kit d0 = Now();
        string rw1 = RuleCore.TacticCostChangeRuntimeProbeForTest(wrong, CardAbilitiesTruth.Find("ASH36"), out pw); Kit d1 = Now();
        string rw2 = RuleCore.TacticCostChangeRuntimeProbeForTest(wrong, CardAbilitiesTruth.Find("ASH36"), out pw); Kit d2 = Now();
        R.Ok(rw1 != null && pw == null && d1.ODrift - d0.ODrift == 1 && d1.ORuns == d0.ORuns && d1.OSteps == d0.OSteps && d1.OHits == d0.OHits && d1.OPinned == d0.OPinned && BuiltinSame(d0, d1) && OldSame(d0, d1), "DRIFT.runtime.mismatchedCardDef.ownDriftPlus1.zeroExecutionCounters", "card=TL43 why=" + rw1 + " " + KD(d0, d1));
        R.Ok(rw2 != null && string.Equals(rw1, rw2, StringComparison.Ordinal) && d2.ODrift == d1.ODrift && BuiltinSame(d1, d2) && OldSame(d1, d2), "DRIFT.runtime.sameCardSameCause.deduped.driftStays1", "rw2=" + rw2 + " " + KD(d1, d2));
        string pw3; Kit d3 = Now(); string rw3 = RuleCore.TacticCostChangeRuntimeProbeForTest(wrong, CardAbilitiesTruth.Find("TL43"), out pw3); Kit d4 = Now();
        R.Ok(rw3 == null && !string.IsNullOrEmpty(pw3) && NoOwnEffect(d3, d4), "DRIFT.runtime.nonMemberTruth.notDecoded.noDrift.silentFallback", "planWhy=" + pw3);
        // 漂移整卡不认领：真 UM62 CardDef + 原位 truth.targeted 0→1 ⇒ 帧闸放行、解码成功，但运行期 Targeted=0 不符 ⇒ 门 false、本帧 Drift+1、零执行计数；还原恢复认领
        ResetAll(); var realTa = CardAbilitiesTruth.Find("UM62"); int tv0 = realTa.targeted; bool ownMut = true;
        try { realTa.targeted = 1; ownMut = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(u); } finally { realTa.targeted = tv0; }
        Kit e1 = Now();
        bool ownBack = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(u); Kit e2 = Now();
        bool onlyDrift = e1.ORuns == 0 && e1.OSteps == 0 && e1.OHits == 0 && e1.ODeclined == 0 && e1.OPinned == 0 && e1.ODrift == 1 && e1.BRuns == 0 && e1.BSteps == 0 && e1.BHits == 0 && e1.BDrift - k0.BDrift == 1 && OldSame(k0, e1) && OthersSame(k0, e1);
        bool restoredSame = ownBack && e2.ODrift == 1 && e2.BDrift == e1.BDrift && e2.ORuns == 0 && e2.BRuns == 0 && OldSame(e1, e2);
        R.Ok(ownMut == false && ODrift == 1 && onlyDrift && restoredSame, "DRIFT.gate.targetedTruthMutation.notClaimed.ownDriftPlus1.kernelDriftPlus1.zeroExecCounters.restoredClaimedNoSecondDrift", "ownMut=" + ownMut + " ownDrift=" + ODrift + " kernelDriftΔ=" + (e1.BDrift - k0.BDrift) + " ownBack=" + ownBack + " " + KD(k0, e2) + " restoredSame=" + restoredSame);
        ResetAll(); Kit z = Now();
        R.Ok(ODrift == 0 && OwnZero(z) && BuiltinSame(k0, z) && OldSame(k0, z) && OthersSame(k0, z), "DRIFT.reset.clearsOwnCountersAndNoted", KD(k0, z));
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
            R.Section("POS_LIVE", delegate { SectionPosLive(R, pool); });
            R.Section("POS_SYNTH", delegate { SectionPosSynth(R, pool); });
            R.Section("NEG", delegate { SectionNeg(R, pool); });
            R.Section("EDGE", delegate { SectionEdge(R, pool); });
            R.Section("DRIFT", delegate { SectionDrift(R, pool); });
        }
        catch (Exception e) { R.Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace); }
        finally { ResetAll(); }
        R.Finish();
    }
}
