// B570_AtomDrawNext_Assert.cs — 会话516 · 线 draw_next：普通战术 trigger0「纯抽牌正文」扩面帧（trigger0_tactic_draw_next，Order=110）
//
// 被测（产品 Core/StructuredAbility_AtomComposer_TacticDrawNext.cs；内核 AtomComposer.cs 两行接线：EnsureKernel 追加注册 + Reset 追加归零）：
//   · 新入口帧只认「整段普通打出正文全部是 ca0 drawCard 行」的普通战术（cardType=20 tactic）；允许卡级 maxTargets∈[0,16]、cardTraits 仅 ephemeral(5,0)、
//     非 trigger0 兄弟 ability（600/605/145…）、以及 ca0 不读的休眠兄弟块（damage 固定正 Normal；buff bt1 静态属性残键可负 / bt3 既有封闭形）。
//   · 执行 100% 复用既有已验抽牌原子 LineADrawExpanded（payload/handler 同型）：顶抽 → RuleCore.Draw；ta65 定向抽 → Dd2DrawSpecificInstance。
//   · 本帧自有 Dispatch/计数/Drift；旧 owner 优先：旧结构化 DrawDeck 波1（UM36）让回；旧 58 卡 owned/kinds 逐字不变。
// 夹具：真池 CardDatabase.Load + 真 truth CardAbilitiesTruth.Find（4 张 live 新认领真 PlayCard；其余 46 张未开工仍不归本帧/旧路）+ 合成 DTO 只进内存。
// 仅 Editor/ownerprobe L1 实现级；不是原版动态对拍/批验收。不改 truth/台账/Resources/旧断言/旧 owner 表。
using System;
using System.Collections.Generic;
using System.Text;
using RuleEngine;

public static class B570_AtomDrawNext_Assert
{
    const string Tag = "B570DRAWN";
    const int SeedBase = 570000;
    const string IdAsh53 = "ASH53";                             // Reclaim the Stars（可见）
    const string IdMaster = "dcbd28525888ce54aaa93a47ba4de1e6";   // Master Tactician（隐藏 ephemeral）
    const string IdDevout = "SOR58";                            // Devout Warriors（可见）
    const string IdScryer = "c4ff279078605aa42942c8dd16b77147";    // Scryer's Gaze（隐藏 ephemeral spellType90）
    const string KindDraw = "LineA.DrawExpanded";
    const string FrameKey = "trigger0_tactic_draw_next";
    static readonly string[] NewIds = { IdAsh53, IdMaster, IdDevout, IdScryer };
    static readonly string[] NewIdKinds = { IdAsh53 + "|" + KindDraw, IdMaster + "|" + KindDraw, IdDevout + "|" + KindDraw, IdScryer + "|" + KindDraw };
    static readonly string[] Remaining43 = {
        "09bcb1b3b8794c4429d82d4b2e68fa1f", "ASH41", "AM54", "1ff4815a506d2f34e94ec2f50900d352", "AM43", "AM58", "BL55", "BL51",
        "BL48", "DA56", "DA49", "b3364cdc54882b04e8a931e86700ac23", "DA44", "EC54", "EC45", "GSC50",
        "GSC51", "GSC74", "SAU75", "SAU74", "GOF102", "20d0f4451f16fc441836a02f99bf77da", "GOF34", "GOF39",
        "SOR49", "SW19", "SW57", "SW44", "SW61", "SW51", "SW47", "TAU57",
        "TAU47", "TAU48", "TL47", "TL52", "UM63", "315d9f293e4f56d4f813584b43f0511c", "UM45", "d94f91051ecfe014f97577ff573571aa",
        "UM61", "EC60", "EC61"
    };

    // 会话515 末全池自然认领 58 卡（逐 id|kinds；本帧不得改动其中任何一张；UM36 仍归旧结构化 DrawDeck 波1，不在 v23 集内）。
    static readonly string[] Base58 = {
        "24fcaf45556573549b922c06cad3aa2c|LineA.Destroy,LineA.Stun",
        "27a4b748a7bf358499f038aa09895ead|LineA.Reanimate",
        "453b0e8f88e094a17866a6979f389ef5|TacticDamageBulk.Damage",
        "461354d98aa5e3142afa4eb4922e5456|BuffOthers3.AddStats,BuffOthers3.AddStats",
        "468db99b4b10d0745bab346df37d3fb2|TacticDamageBulk.Damage",
        "55b8e3d2040f86d4190ffb1a91abb5ed|BuffOthers3.AddTrait,BuffOthers3.AddStats",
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
        "GOF36|BuffOthers3.AddTrait,BuffOthers3.AddTrait",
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
        "f8260229254a09746af6d9ff7a9b0b54|BuffOthers2.AddStats,BuffOthers2.AddStats,LineA.CreateFixed",
    };

    // ── 计数访问器（本帧独立 + 既有 draw 原子独立 + 内核九计数；全只读 ForTest）──────────────────────────────
    sealed class Kit
    {
        public int ORuns, OSteps, OHits, ODeclined, ODrift;
        public int DRows, DTop, DTut;
        public int KRuns, KSteps, KHits, KDeclined, KDrift, KHeals, KHealActual, KStat, KTrait;
    }
    static Kit Now()
    {
        return new Kit
        {
            ORuns = RuleCore.StructuredTacticDrawNextRunsForTest, OSteps = RuleCore.StructuredTacticDrawNextStepsForTest, OHits = RuleCore.StructuredTacticDrawNextHitsForTest,
            ODeclined = RuleCore.StructuredTacticDrawNextDeclinedForTest, ODrift = RuleCore.StructuredTacticDrawNextDriftRejectsForTest,
            DRows = RuleCore.StructuredAtomRowComposerDrawExpandedRowsForTest, DTop = RuleCore.StructuredAtomRowComposerDrawExpandedTopDrawsForTest, DTut = RuleCore.StructuredAtomRowComposerDrawExpandedTutorDrawsForTest,
            KRuns = RuleCore.StructuredAtomRowComposerRunsForTest, KSteps = RuleCore.StructuredAtomRowComposerStepsForTest, KHits = RuleCore.StructuredAtomRowComposerHitsForTest,
            KDeclined = RuleCore.StructuredAtomRowComposerDeclinedForTest, KDrift = RuleCore.StructuredAtomRowComposerDriftForTest, KHeals = RuleCore.StructuredAtomRowComposerHealsForTest,
            KHealActual = RuleCore.StructuredAtomRowComposerHealActualForTest, KStat = RuleCore.StructuredAtomRowComposerStatHitsForTest, KTrait = RuleCore.StructuredAtomRowComposerTraitHitsForTest,
        };
    }
    static bool KernelSame(Kit b, Kit a)
    {
        return a.KRuns == b.KRuns && a.KSteps == b.KSteps && a.KHits == b.KHits && a.KDeclined == b.KDeclined && a.KDrift == b.KDrift && a.KHeals == b.KHeals && a.KHealActual == b.KHealActual && a.KStat == b.KStat && a.KTrait == b.KTrait;
    }
    static string Signed(int d) { return (d >= 0 ? "+" : "") + d; }
    static string KD(Kit b, Kit a)
    {
        return "own[runs" + Signed(a.ORuns - b.ORuns) + " steps" + Signed(a.OSteps - b.OSteps) + " hits" + Signed(a.OHits - b.OHits) + " declined" + Signed(a.ODeclined - b.ODeclined) + " drift" + Signed(a.ODrift - b.ODrift)
            + "] drawAtom[rows" + Signed(a.DRows - b.DRows) + " top" + Signed(a.DTop - b.DTop) + " tutor" + Signed(a.DTut - b.DTut) + "] kernelSame=" + KernelSame(b, a);
    }
    /// <summary>正常执行：本帧 runs/steps/hits/declined 精确增量、Drift 不变；既有 draw 原子独立计数精确增量；内核九计数逐字不变。</summary>
    static bool ExecDelta(Kit b, Kit a, int runs, int steps, int hits, int declined, int dRows, int dTop, int dTut)
    {
        return a.ORuns - b.ORuns == runs && a.OSteps - b.OSteps == steps && a.OHits - b.OHits == hits && a.ODeclined - b.ODeclined == declined && a.ODrift == b.ODrift
            && a.DRows - b.DRows == dRows && a.DTop - b.DTop == dTop && a.DTut - b.DTut == dTut && KernelSame(b, a);
    }
    /// <summary>纯解码/拒认/让路：本帧全部计数(含 Drift 增量由调用方另判)、draw 原子计数、内核九计数逐字不变。</summary>
    static bool PureZero(Kit b, Kit a)
    {
        return a.ORuns == b.ORuns && a.OSteps == b.OSteps && a.OHits == b.OHits && a.ODeclined == b.ODeclined && a.ODrift == b.ODrift
            && a.DRows == b.DRows && a.DTop == b.DTop && a.DTut == b.DTut && KernelSame(b, a);
    }
    static void HardReset() { RuleCore.ResetStructuredAtomRowComposerForTest(); }

    // ── 夹具 ────────────────────────────────────────────────────────────────────────────────────────────────
    static CardDef Get(List<CardDef> pool, string id) { if (pool == null) return null; for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].Id == id) return pool[i]; return null; }
    static CardDef Pad(int p, int i) { return new CardDef("B570_PAD_" + p + "_" + i, "Pad" + i, "unit", "", "common", "Test", 1, 0, 1, 0); }
    static CardDef Hero(string id) { return new CardDef(id, id, "hero", "", null, "Test", 0, 2, 30, 1, null, subtype: "Warlord"); }
    static CardDef Troop(string id, int attack, int health, int range, string sub) { return new CardDef(id, id, "unit", "", "common", "Test", 1, attack, health, range, null, subtype: sub ?? "Infantry"); }
    static CardDef Spell(string id) { return new CardDef(id, id, "tactic", "", "common", "Test", 0, 0, 0, 0, spellType: 0); }
    static BattleContext Ctx(List<CardDef> pool, int seed)
    {
        var ctx = RuleCore.NewBattle(new List<CardDef> { Hero("B570_HERO0") }, new List<CardDef> { Hero("B570_HERO1") }, seed: seed, shuffle: false, cardPool: pool);
        RuleCore.PumpActionQueues(ctx);
        for (int p = 0; p < 2; p++) { ctx.Players[p].Hand.Clear(); ctx.Players[p].Deck.Clear(); ctx.Players[p].Discard.Clear(); ctx.Players[p].Energy = 20; ctx.Players[p].MaxEnergy = 20; }
        ctx.Active = 0; return ctx;
    }
    /// <summary>topToBottom[0] = 牌库顶（我方 Deck 末尾 = 顶，RuleCore.MoveDeckTopToHand 口径）；内部按底→顶 Add，实例经 ctx.NewInstance。</summary>
    static void DeckTop(BattleContext ctx, int seat, params CardDef[] topToBottom)
    {
        var ps = ctx.Players[seat]; ps.Deck.Clear();
        if (topToBottom == null) return;
        for (int i = topToBottom.Length - 1; i >= 0; i--) ps.Deck.Add(ctx.NewInstance(topToBottom[i]));
    }
    static int PlayLive(BattleContext ctx, CardDef card, out int placed)
    {
        var ps = ctx.Players[0]; ps.Hand.Add(ctx.NewInstance(card)); int idx = ps.Hand.Count - 1;
        int code = RuleCore.PlayCard(ctx, 0, idx, -1, out placed, null); RuleCore.PumpActionQueues(ctx); return code;
    }
    static string Names(List<CardInstance> list) { var sb = new StringBuilder(); if (list != null) foreach (var h in list) sb.Append(h != null && h.Card != null ? (h.Card.Name ?? h.Card.Id ?? "?") : "null").Append(','); return sb.ToString(); }
    static string Ids(List<CardInstance> list) { var sb = new StringBuilder(); if (list != null) foreach (var h in list) sb.Append(h != null && h.Card != null ? (h.Card.Id ?? "?") : "null").Append(','); return sb.ToString(); }
    static int CountLog(BattleContext ctx, int from, string needle) { int n = 0; for (int i = Math.Max(0, from); i < ctx.Events.Count; i++) { string s = ctx.Events[i]; if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) n++; } return n; }
    static UnitState Place(BattleContext ctx, int p, int slot, CardDef card)
    {
        if (ctx == null || card == null || !BoardSpec.IsValid(slot) || slot == BoardSpec.WarlordSlot || ctx.Players[p].Board[slot] != null) return null;
        var u = new UnitState(ctx.NewInstance(card), false) { Exhausted = false };
        u.DeployedTurn = ctx.Turn; u.PlayOrder = ctx.TakePlayOrder(); u.SetOwnerSeat(p); ctx.Players[p].Board[slot] = u; return u;
    }

    // ── 合成 truth DTO（只进内存）────────────────────────────────────────────────────────────────────────────
    static CardAbilitiesTruth.CardTraitDto Trait(string name, int t, int v) { return new CardAbilitiesTruth.CardTraitDto { name = name, _trait = t, _traitValue = v }; }
    static CardAbilitiesTruth.CardTraitDto Eph() { return Trait("ephemeral", 5, 0); }
    static CardAbilitiesTruth.LogicDto Top(int pa = 10, int fm = 0, CardAbilitiesTruth.CriteriaDto tc = null) { return new CardAbilitiesTruth.LogicDto { chosenAbility = 0, playersAffected = pa, furtherMultiplier = fm, targetCriteria = tc }; }
    static CardAbilitiesTruth.CriteriaDto TutorCrit(int minions = 0, int spells = 0, int kw = 0, int max = 1, int choose = 0, int friendly = 1, int enemy = 0)
    {
        return new CardAbilitiesTruth.CriteriaDto { targetsAffected = 65, friendlyUnits = friendly, enemyUnits = enemy, includeMinions = minions, includeSpells = spells, keywordFilter = kw, maxTargets = max, selectFromChooseResolution = choose };
    }
    static CardAbilitiesTruth.LogicDto Tutor(int pa = 10, int fm = 0, int minions = 0, int spells = 0, int kw = 0, int max = 1, int choose = 0, CardAbilitiesTruth.CriteriaDto crit = null)
    {
        return new CardAbilitiesTruth.LogicDto { chosenAbility = 0, playersAffected = pa, furtherMultiplier = fm, targetCriteria = crit ?? TutorCrit(minions, spells, kw, max, choose) };
    }
    static CardAbilitiesTruth.AbilityDto Ability(int trigger, params CardAbilitiesTruth.LogicDto[] rows) { return new CardAbilitiesTruth.AbilityDto { trigger = trigger, logic = rows }; }
    static CardAbilitiesTruth.CardDto Tc(string id, params CardAbilitiesTruth.LogicDto[] rows) { return new CardAbilitiesTruth.CardDto { id = id, name = id, cardType = 20, abilities = new[] { Ability(0, rows) } }; }
    static CardDef SynthCard() { return new CardDef("B570_SYNTH", "B570_SYNTH", "tactic", "", "common", "Test", 0, 0, 0, 0, spellType: 0); }
    static RuleCore.TacticDrawNextSnapshot Snap(CardAbilitiesTruth.CardDto tc, out string why) { return RuleCore.TacticDrawNextDecodeTruthForTest(tc, out why); }
    static bool Reject(OwnerAssertReporter R, string label, CardAbilitiesTruth.CardDto tc, string needle)
    {
        string why; var s = Snap(tc, out why);
        bool ok = s == null && why != null && (needle == null || why.IndexOf(needle, StringComparison.Ordinal) >= 0);
        return R.Ok(ok, label, "snap=" + (s == null ? "null" : "accepted") + " why=" + why);
    }
    static bool Accept(OwnerAssertReporter R, string label, CardAbilitiesTruth.CardDto tc, string mode, int count, int pa)
    {
        string why; var s = Snap(tc, out why);
        bool ok = s != null && s.RowCount >= 1 && s.Mode[0] == mode && s.DrawCount[0] == count && s.PlayersAffected[0] == pa && s.Kind[0] == KindDraw && s.Ca[0] == 0;
        return R.Ok(ok, label, s != null ? ("frame=" + s.FrameKey + " mode=" + s.Mode[0] + " count=" + s.DrawCount[0] + " pa=" + s.PlayersAffected[0] + " rows=" + s.RowCount) : ("why=" + why));
    }
    static string LiveWhy(CardDef c) { return c == null ? "card=null" : RuleCore.TacticDrawNextRuntimeProbeScratchForTest(c, CardAbilitiesTruth.Find(c.Id), out string dummy); }

    // ==================================================================================================
    //  DATA：4 张 live 新卡精确解码 / 全池 62=旧58逐字+新4 / 已知内核 Drift 仍 2 / 自有 Drift 0 / 其余 46 不归本帧 / 旧 owner 让路
    // ==================================================================================================
    static void SectionData(OwnerAssertReporter R, List<CardDef> pool)
    {
        HardReset(); CardAbilitiesTruth.WarmUp();
        R.Ok(pool != null && pool.Count >= 1142 && CardAbilitiesTruth.IsLoaded && CardAbilitiesTruth.Count >= 1351, "DATA.host.poolAndTruthLoaded", "pool=" + (pool == null ? -1 : pool.Count) + " truth=" + CardAbilitiesTruth.Count);
        R.Ok(RuleCore.StructuredTacticDrawNextFrameRegisteredForTest, "DATA.host.frameRegistered", FrameKey);

        // ① 4 张 live 新卡：真 truth DTO 逐格解码（零执行计数）。
        Kit k0 = Now();
        string why;
        {
            var tc = CardAbilitiesTruth.Find(IdAsh53); var s = Snap(tc, out why);
            bool ok = s != null && s.FrameKey == FrameKey && s.RowCount == 1 && s.AbilityCount == 2 && s.Kind[0] == KindDraw && s.Ca[0] == 0 && s.Ta[0] == 0 && s.Mode[0] == "top" && s.DrawCount[0] == 5 && s.PlayersAffected[0] == 10 && s.FurtherMultiplier[0] == 5
                && s.IncludeMinions[0] == 0 && s.IncludeSpells[0] == 0 && s.KeywordFilter[0] == 0 && s.TutorMaxTargets[0] == 0 && s.DormantDamage[0] == 0 && s.DormantHeal[0] == 0 && s.CardType == 20 && s.Targeted == 0 && s.MaxTargets == 5 && !string.IsNullOrEmpty(s.RowLogicCanons[0]);
            R.Ok(ok, "DATA.live.ASH53.ReclaimTheStars.top.fm5.count5.pa10.cardMaxT5.sibling600ignored.oneRow.LineADrawExpanded", s != null ? (s.Mode[0] + " count=" + s.DrawCount[0] + " pa=" + s.PlayersAffected[0] + " ab=" + s.AbilityCount + " canon=" + s.RowLogicCanons[0]) : ("why=" + why));
        }
        {
            var tc = CardAbilitiesTruth.Find(IdMaster); var s = Snap(tc, out why);
            bool ok = s != null && s.FrameKey == FrameKey && s.RowCount == 1 && s.AbilityCount == 2 && s.Kind[0] == KindDraw && s.Ca[0] == 0 && s.Ta[0] == 0 && s.Mode[0] == "top" && s.DrawCount[0] == 1 && s.PlayersAffected[0] == 10 && s.FurtherMultiplier[0] == 0
                && s.DormantDamage[0] == 0 && s.DormantHeal[0] == 0 && s.CardType == 20 && s.MaxTargets == 0 && !string.IsNullOrEmpty(s.RowLogicCanons[0]);
            R.Ok(ok, "DATA.live.dcbd.MasterTactician.top.neutralFm0.count1.pa10.ephemeralAllowed.sibling145ignored.oneRow", s != null ? (s.Mode[0] + " count=" + s.DrawCount[0] + " ab=" + s.AbilityCount + " canon=" + s.RowLogicCanons[0]) : ("why=" + why));
        }
        {
            var tc = CardAbilitiesTruth.Find(IdDevout); var s = Snap(tc, out why);
            bool ok = s != null && s.FrameKey == FrameKey && s.RowCount == 1 && s.AbilityCount == 2 && s.Kind[0] == KindDraw && s.Ca[0] == 0 && s.Ta[0] == 65 && s.Mode[0] == "tutor" && s.DrawCount[0] == 0 && s.PlayersAffected[0] == 10 && s.FurtherMultiplier[0] == 0
                && s.IncludeMinions[0] == 1 && s.IncludeSpells[0] == 0 && s.KeywordFilter[0] == 0 && s.TutorMaxTargets[0] == 1 && s.DormantDamage[0] == 0 && s.DormantHeal[0] == 0 && s.AbilityCount == 2 && s.CardType == 20 && s.MaxTargets == 1;
            R.Ok(ok, "DATA.live.SOR58.DevoutWarriors.tutor.ta65.friendlyMinions.maxT1.kw0.pa10.cardMaxT1.sibling605ignored.oneRow", s != null ? (s.Mode[0] + " ta=" + s.Ta[0] + " minions=" + s.IncludeMinions[0] + " max=" + s.TutorMaxTargets[0] + " ab=" + s.AbilityCount) : ("why=" + why));
        }
        {
            var tc = CardAbilitiesTruth.Find(IdScryer); var s = Snap(tc, out why);
            bool ok = s != null && s.FrameKey == FrameKey && s.RowCount == 1 && s.AbilityCount == 1 && s.Kind[0] == KindDraw && s.Ca[0] == 0 && s.Ta[0] == 65 && s.Mode[0] == "tutor" && s.PlayersAffected[0] == 10 && s.FurtherMultiplier[0] == 0
                && s.IncludeMinions[0] == 0 && s.IncludeSpells[0] == 1 && s.KeywordFilter[0] == 0 && s.TutorMaxTargets[0] == 1 && s.DormantDamage[0] == 2 && s.DormantHeal[0] == 0 && s.CardType == 20 && s.MaxTargets == 1;
            R.Ok(ok, "DATA.live.c4ff.ScryersGaze.tutor.ta65.friendlySpells.maxT1.ephemeral.spellType90.dormantDamage2FixedNormal.dormantBuffNegRangeAcceptedNotApplied", s != null ? (s.Mode[0] + " ta=" + s.Ta[0] + " spells=" + s.IncludeSpells[0] + " max=" + s.TutorMaxTargets[0] + " dormDmg=" + s.DormantDamage[0] + " dormHeal=" + s.DormantHeal[0]) : ("why=" + why));
        }
        R.Ok(PureZero(k0, Now()), "DATA.live.decodeOnly.zeroOwnAndDrawAtomAndKernelCounters", KD(k0, Now()));
        R.Ok(LiveWhy(Get(pool, IdAsh53)) == null && LiveWhy(Get(pool, IdMaster)) == null && LiveWhy(Get(pool, IdDevout)) == null && LiveWhy(Get(pool, IdScryer)) == null, "DATA.live.fourCards.runtimeProjectionAllMatch", "scratch projection");

        // ② 全池自然认领（与生产门同口径 StructuredAtomOwnsRowComposerTacticForTest）：62 = 旧 58（逐字）+ 新 4；内核已知 Drift 仍 2；自有 Drift 0。
        HardReset();
        var claims = new List<string>(); var kindsOf = new Dictionary<string, string>();
        for (int i = 0; i < pool.Count; i++)
        {
            var c = pool[i]; if (c == null) continue;
            bool owns = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(c);
            if (!owns) continue;
            var snaps = RuleCore.StructuredAtomRowComposerSnapshotForTest(c);
            string kinds = snaps != null && snaps.Length == 1 ? string.Join(",", snaps[0].StepKinds) : "<snap?>";
            claims.Add(c.Id + "|" + kinds); kindsOf[c.Id] = kinds;
        }
        claims.Sort(StringComparer.Ordinal);
        var missOld = new List<string>(); foreach (var b in Base58) if (!claims.Contains(b)) missOld.Add(b);
        var extra = new List<string>(); foreach (var s in claims) if (Array.IndexOf(Base58, s) < 0) extra.Add(s);
        extra.Sort(StringComparer.Ordinal);
        // 会话516 范围更新（76 卡合并世界）：Base58 之外共 18 张 = 本帧 LineADrawExpanded 自有 4 张（NewIdKinds）+ 同波他线正当认领 14 张（costchange2/buffothers3b/damage_next/eventctx），逐 id|kinds 钉死（实测）。
        string[] PeerIdKinds = {
            "3e99603a7b7b2c54c8f1ad40250ee2ae|LineA.DrawExpanded,TacticCostChange.PrevFilteredCost",
            "508002f5d7ee54f4686aefa2e6adce41|BuffOthers3.AddStats,BuffOthers3.AddTrait",
            "8425b809e9e64e24f9035f709f5aaee4|BuffOthers3.AddStats,BuffOthers3.AddTrait,BuffOthers3.AddStats",
            "9f4e1b7ea9f00da458c6a859a4e958c8|BuffOthers3.AddStats,BuffOthers3.AddTrait",
            "EC40|LineA.FixedDamage,EventCtx.FollowUpSchedule",
            "GOF30|TacticDamageBulk.Damage,TacticDamageNext.StunDormant",
            "GSC59|TacticDamageNext.HandScaledDamage",
            "SAU58|TacticCostChange.BuffEffectCost,LineA.DrawExpanded",
            "UM39|EventCtx.FollowUpSchedule",
            "b14d1db2b0730d649b3bec35af100363|BuffOthers3.AddTrait",
            "b3dce3f10cc118541910156ec8da1d9b|LineA.DrawExpanded,TacticCostChange.BuffEffectCost",
            "cbc9d98e39cc7fb4fa6f94c7e69bda18|LineA.CreateFixed,TacticCostChange.HandBuffCost",
            "ef596edae1828bd46bfc4348535a3acc|BuffOthers3.AddTrait,BuffOthers3.AddStats",
            "e874c2bd84895e64694daa44bd5fd5c2|BuffOthers3.AddStats",
        };
        var expNewList = new List<string>(NewIdKinds); expNewList.AddRange(PeerIdKinds); var expNew = expNewList.ToArray(); Array.Sort(expNew, StringComparer.Ordinal);
        R.Ok(claims.Count == 76, "DATA.pool.claims76MergedWorld", "claims=" + claims.Count);
        R.Ok(missOld.Count == 0, "DATA.pool.old58.allStillOwnedWithExactSameKinds", "missing=" + string.Join(";", missOld.ToArray()));
        R.Ok(extra.Count == 18 && string.Join(";", extra.ToArray()) == string.Join(";", expNew), "DATA.pool.newClaims.own4LineADrawExpanded.plus14MergedPeers", "extra=" + string.Join(";", extra.ToArray()));
        R.Ok(RuleCore.StructuredAtomRowComposerDriftForTest == 2 && RuleCore.StructuredAtomRowComposerRunsForTest == 0 && RuleCore.StructuredTacticDrawNextDriftRejectsForTest == 0 && RuleCore.StructuredTacticDrawNextRunsForTest == 0
            && RuleCore.StructuredAtomRowComposerDrawExpandedRowsForTest == 0 && RuleCore.StructuredAtomRowComposerDrawExpandedTopDrawsForTest == 0 && RuleCore.StructuredAtomRowComposerDrawExpandedTutorDrawsForTest == 0,
            "DATA.pool.scan.kernelDriftStill2.ownDrift0.zeroRuns.zeroDrawAtomCounters", "kernelDrift=" + RuleCore.StructuredAtomRowComposerDriftForTest + " ownDrift=" + RuleCore.StructuredTacticDrawNextDriftRejectsForTest + " runs=" + RuleCore.StructuredAtomRowComposerRunsForTest);
        bool oldGateOk = true; for (int i = 0; i < NewIds.Length; i++) if (!RuleCore.StructuredAtomOwnsRowComposerTacticForTest(Get(pool, NewIds[i]))) oldGateOk = false;
        R.Ok(oldGateOk, "DATA.pool.new4.gateTrue", "four live cards owned");

        // ③ 其余 46 张未开工 ca0 卡：一张也不归本帧（不半认领）；ForTest 解码 null 且给出原因。
        int leaked = 0, nullSnap = 0, whyMissing = 0; string leakIds = "";
        for (int i = 0; i < Remaining43.Length; i++)
        {
            var c = Get(pool, Remaining43[i]); var tc = CardAbilitiesTruth.Find(Remaining43[i]);
            if (RuleCore.StructuredAtomOwnsRowComposerTacticForTest(c)) { leaked++; leakIds += Remaining43[i] + ","; }
            var s = RuleCore.TacticDrawNextDecodeTruthForTest(tc, out why);
            if (s == null) nullSnap++; if (string.IsNullOrEmpty(why)) whyMissing++;
        }
        // 会话516 范围更新：Remaining46 中 3e99603a…/SAU58/b3dce3f1… 三张已由 costchange2 新帧正当整卡认领（正例见 B567），移出待办负向表 ⇒ 余 43 张；本帧 TacticDrawNext 解码对其仍全 null 且给 why（新认领三张不属本帧）。
        R.Ok(leaked == 0 && nullSnap == 43 && whyMissing == 0, "DATA.pool.remaining43.noneClaimed.noneDecoded.allHaveWhy", "leaked=" + leaked + "[" + leakIds + "] nullSnap=" + nullSnap + " whyMissing=" + whyMissing);

        // ④ 明确分诊读数：D1 选择窗 / 非 ca0 混排 / ability[1] trigger0 / 多 trigger0 正文 —— why 点名首阻断。
        string w;
        R.Ok(Snap(CardAbilitiesTruth.Find("ASH41"), out w) == null && w != null && w.IndexOf("selectFromChooseResolution=1", StringComparison.Ordinal) >= 0, "DATA.triage.ASH41.WebwayGate.D1chooseResolutionRejected", w);
        R.Ok(Snap(CardAbilitiesTruth.Find("GOF34"), out w) == null && w != null && w.IndexOf("handBuff 非中性", StringComparison.Ordinal) >= 0, "DATA.triage.GOF34.ProphetOfWaaagh.D1tutorWithDormantHandBuffRejected", w);
        R.Ok(Snap(CardAbilitiesTruth.Find("TAU48"), out w) == null && w != null && w.IndexOf("selectFromChooseResolution=1", StringComparison.Ordinal) >= 0, "DATA.triage.TAU48.EmergencyDispensation.D1chooseResolutionRejected", w);
        R.Ok(Snap(CardAbilitiesTruth.Find("b3364cdc54882b04e8a931e86700ac23"), out w) == null && w != null && w.IndexOf("chosenAbility=60", StringComparison.Ordinal) >= 0, "DATA.triage.b3364.ObscureRitual.refillManaRow0NotDrawOnly", w);
        R.Ok(Snap(CardAbilitiesTruth.Find("TL52"), out w) == null && w != null && w.IndexOf("logic[1] chosenAbility=30", StringComparison.Ordinal) >= 0, "DATA.triage.TL52.LeviathansTendrils.drawThenCa30NotOurs", w);
        R.Ok(Snap(CardAbilitiesTruth.Find("GOF39"), out w) == null && w != null && w.IndexOf("logic[1] chosenAbility=30", StringComparison.Ordinal) >= 0, "DATA.triage.GOF39.TideOfMuscle.drawThenCa30NotOurs", w);
        R.Ok(Snap(CardAbilitiesTruth.Find("TAU57"), out w) == null && w != null && w.IndexOf("ability[0]", StringComparison.Ordinal) >= 0, "DATA.triage.TAU57.BurgeoningEmpire.trigger0AtAbility1BehindTrigger90GateRejected", w);
        R.Ok(Snap(CardAbilitiesTruth.Find("SW47"), out w) == null && w != null && w.IndexOf("abilities[1] 也是 trigger==0", StringComparison.Ordinal) >= 0, "DATA.triage.SW47.SagaOfTheBold.secondTrigger0AbilityConditionedDrawRejected", w);
        R.Ok(Snap(CardAbilitiesTruth.Find("AM43"), out w) == null && w != null && w.IndexOf("ability[0] 级", StringComparison.Ordinal) >= 0, "DATA.triage.AM43.ReconOperation.ability0CondsGateNonNeutralRejected", w);
        R.Ok(Snap(CardAbilitiesTruth.Find("SW19"), out w) == null && w != null && w.IndexOf("cardType=0", StringComparison.Ordinal) >= 0, "DATA.triage.SW19.IronPriest.truthCardType0UnitNotTacticFrameRejected", w);

        // ⑤ 旧 owner 让路：UM36 归旧结构化 DrawDeck 波1；本帧解码明确点名让路；旧 owner 谓词仍真；v23 集不含它。
        var um36 = Get(pool, "UM36"); string w36; var s36 = Snap(CardAbilitiesTruth.Find("UM36"), out w36);
        R.Ok(s36 == null && w36 != null && w36.IndexOf("旧结构化 DrawDeck owner 优先", StringComparison.Ordinal) >= 0 && RuleCore.StructuredDrawDeckOwnsTacticForTest(um36) && !RuleCore.StructuredAtomOwnsRowComposerTacticForTest(um36),
            "DATA.yield.UM36.HeroRespite.oldDrawDeckWave1OwnerWins.newFrameDeclines.v23GateFalse", "snap=" + (s36 == null ? "null" : "accepted") + " why=" + w36 + " oldOwns=" + RuleCore.StructuredDrawDeckOwnsTacticForTest(um36));
        R.Ok(Snap(CardAbilitiesTruth.Find("UM62"), out w) == null && Snap(CardAbilitiesTruth.Find("EC37"), out w) == null && Snap(CardAbilitiesTruth.Find("GOF36"), out w) == null && Snap(CardAbilitiesTruth.Find("AM47"), out w) == null && Snap(CardAbilitiesTruth.Find("UM36"), out w) == null,
            "DATA.yield.oldOwmixedCards.UM62_EC37_GOF36_AM47_notClaimedByDrawOnlyFrame", "all null");
        HardReset();
    }

    // ==================================================================================================
    //  POS_LIVE：4 张 live 新卡经生产入口 RuleCore.PlayCard 真手牌自然打出（扣费、手牌/牌库/疲劳/随机/计数/日志）
    // ==================================================================================================
    static void SectionPosLive(OwnerAssertReporter R, List<CardDef> pool)
    {
        // ── 1) ASH53 Reclaim the Stars(7 费)：Draw 5 cards。牌库顶→底 T1,S1,T2,T3,S2,T4,T5 ⇒ 手牌依次前 5 张，余 [T5,T4]（顶 T4）。RNG0、无疲劳、无休眠。 ──
        {
            HardReset(); var ctx = Ctx(pool, SeedBase + 1); var ps = ctx.Players[0]; var foe = ctx.Players[1];
            DeckTop(ctx, 0, Troop("T1", 2, 2, 1, "Infantry"), Spell("S1"), Troop("T2", 2, 2, 1, "Vehicle"), Troop("T3", 2, 2, 1, "Infantry"), Spell("S2"), Troop("T4", 2, 2, 1, "Beast"), Troop("T5", 2, 2, 1, "Infantry"));
            int e0 = ps.Energy, f0 = ps.Fatigue, h0 = ps.Warlord.Health, r0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; int foeHand0 = foe.Hand.Count, foeDeck0 = foe.Deck.Count, foeFat0 = foe.Fatigue; int placed; Kit k0 = Now();
            int code = PlayLive(ctx, Get(pool, IdAsh53), out placed); Kit k1 = Now();
            bool state = ps.Energy == e0 - 7 && ps.Energy == 13 && placed == -1 && Names(ps.Hand) == "T1,S1,T2,T3,S2," && ps.Deck.Count == 2 && Ids(ps.Deck) == "T5,T4," && ps.Discard.Count == 1 && ps.Discard[0].Card.Id == IdAsh53
                && ps.Fatigue == f0 && ps.Warlord.Health == h0 && ctx.RandomNumbersIndex == r0 && foe.Hand.Count == foeHand0 && foe.Deck.Count == foeDeck0 && foe.Fatigue == foeFat0 && !ctx.IsOver;
            R.Ok(code == RuleCodes.OK && state, "POS.live.ASH53.realPlayCard.cost7.energy20to13.draw5TopOrder.hand5.deck7to2.remainingT5T4.discardPlayed.fatigue0.rng0", "code=" + code + " e=" + ps.Energy + " hand=" + Names(ps.Hand) + " deck=" + Ids(ps.Deck) + " disc=" + Ids(ps.Discard) + " fatigue=" + ps.Fatigue + "/" + f0 + " hp=" + ps.Warlord.Health + "/" + h0 + " rngΔ=" + (ctx.RandomNumbersIndex - r0));
            bool logs = CountLog(ctx, ev0, "原子引擎[DrawNext]·ASH53·step0") == 1 && CountLog(ctx, ev0, "LineA.DrawExpanded · 牌库顶普通抽 · playersAffected=10 · 每侧固定 5 张") == 1 && CountLog(ctx, ev0, "唯一原语 RuleCore.Draw 调用 5/5 次") == 1 && CountLog(ctx, ev0, "原子引擎[DrawNext]·ASH53·tactic：trigger0_tactic_draw_next") == 1 && CountLog(ctx, ev0, "fired=5") >= 1;
            R.Ok(logs, "POS.live.ASH53.logs.step0DrawExpanded.fixed5.RuleCoreDraw5of5.summaryDrawNext", "step0=" + CountLog(ctx, ev0, "[DrawNext]·ASH53·step0") + " summary=" + CountLog(ctx, ev0, "·tactic：trigger0_tactic_draw_next"));
            R.Ok(ExecDelta(k0, k1, 1, 1, 5, 0, 1, 5, 0), "POS.live.ASH53.counters.ownRuns1.steps1.hits5.declined0.drawAtomRows1.top5.tutor0.kernelNineUntouched", KD(k0, k1));
        }
        // ── 2) dcbd Master Tactician(2 费)：Draw a card。ephemeral 静态层不归本帧；只抽 1 张顶 T1。 ──
        {
            HardReset(); var ctx = Ctx(pool, SeedBase + 2); var ps = ctx.Players[0];
            DeckTop(ctx, 0, Troop("T1", 2, 2, 1, "Infantry"), Spell("S1"), Troop("T2", 2, 2, 1, "Vehicle"), Troop("T3", 2, 2, 1, "Infantry"), Spell("S2"), Troop("T4", 2, 2, 1, "Beast"));
            int e0 = ps.Energy, f0 = ps.Fatigue, h0 = ps.Warlord.Health, r0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; int placed; Kit k0 = Now();
            int code = PlayLive(ctx, Get(pool, IdMaster), out placed); Kit k1 = Now();
            bool state = ps.Energy == e0 - 2 && placed == -1 && Names(ps.Hand) == "T1," && ps.Deck.Count == 5 && Ids(ps.Deck) == "T4,S2,T3,T2,S1," && ps.Fatigue == f0 && ps.Warlord.Health == h0 && ctx.RandomNumbersIndex == r0 && ps.Discard.Count == 1 && ps.Discard[0].Card.Id == IdMaster;
            R.Ok(code == RuleCodes.OK && state, "POS.live.dcbd.MasterTactician.realPlayCard.cost2.energy20to18.draw1TopT1.hand1.deck6to5.fatigue0.rng0.ephemeralNotAppliedByFrame", "code=" + code + " e=" + ps.Energy + " hand=" + Names(ps.Hand) + " deck=" + Ids(ps.Deck) + " rngΔ=" + (ctx.RandomNumbersIndex - r0));
            R.Ok(CountLog(ctx, ev0, "原子引擎[DrawNext]·" + IdMaster + "·step0") == 1 && CountLog(ctx, ev0, "每侧固定 1 张 · fm=0") == 1 && CountLog(ctx, ev0, "原子引擎[DrawNext]·" + IdMaster + "·tactic：trigger0_tactic_draw_next") == 1, "POS.live.dcbd.logs.fm0defaults1.fullId", "step0=" + CountLog(ctx, ev0, "step0：ca0"));
            R.Ok(ExecDelta(k0, k1, 1, 1, 1, 0, 1, 1, 0), "POS.live.dcbd.counters.ownRuns1.steps1.hits1.drawAtomRows1.top1.kernelUntouched", KD(k0, k1));
        }
        // ── 3) SOR58 Devout Warriors(1 费)：Draw a troop。牌库顶→底 X1, U_ONLY(Infantry), X2 ⇒ 唯一候选 U_ONLY，不掷骰，从牌库中间抽出，余两张战术原序。 ──
        {
            HardReset(); var ctx = Ctx(pool, SeedBase + 3); var ps = ctx.Players[0];
            DeckTop(ctx, 0, Spell("X1"), Troop("U_ONLY", 2, 2, 1, "Infantry"), Spell("X2"));
            int e0 = ps.Energy, f0 = ps.Fatigue, h0 = ps.Warlord.Health, r0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; int placed; Kit k0 = Now();
            int code = PlayLive(ctx, Get(pool, IdDevout), out placed); Kit k1 = Now();
            bool state = ps.Energy == e0 - 1 && placed == -1 && Names(ps.Hand) == "U_ONLY," && ps.Deck.Count == 2 && Ids(ps.Deck) == "X2,X1," && ps.Fatigue == f0 && ps.Warlord.Health == h0 && ctx.RandomNumbersIndex == r0 && ps.Discard.Count == 1 && ps.Discard[0].Card.Id == IdDevout;
            R.Ok(code == RuleCodes.OK && state, "POS.live.SOR58.realPlayCard.cost1.energy20to19.singleMinionCandidate.drawnFromMiddle.U_ONLY.hand1.twoSpellsRemainInOrder.rng0.noFatigue", "code=" + code + " e=" + ps.Energy + " hand=" + Names(ps.Hand) + " deck=" + Ids(ps.Deck) + " rngΔ=" + (ctx.RandomNumbersIndex - r0));
            R.Ok(CountLog(ctx, ev0, "定向抽 ta65 inDeckFiltered · pa=10 · 己方牌库 2 张 → 候选 1（includeMinions=1 includeSpells=0 keywordFilter=0 maxTargets=1）→ 选中 1 · 随机裁剪消耗 0 格") == 1 && CountLog(ctx, ev0, "Dd2DrawSpecificInstance 成功 1/1 次") == 1 && CountLog(ctx, ev0, "原子引擎[DrawNext]·SOR58·tactic：trigger0_tactic_draw_next") == 1,
                "POS.live.SOR58.logs.tutor.candidates1.selected1.cropRolls0.Dd2Success1of1", "tutorLines=" + CountLog(ctx, ev0, "定向抽 ta65"));
            R.Ok(ExecDelta(k0, k1, 1, 1, 1, 0, 1, 0, 1), "POS.live.SOR58.counters.ownRuns1.steps1.hits1.drawAtomRows1.tutor1.top0.kernelUntouched", KD(k0, k1));
        }
        // ── 4) c4ff Scryer's Gaze(1 费)：Draw a Stratagem。牌库顶→底 U1, S_ONLY(tactic), U2 ⇒ 唯一法术候选 S_ONLY，不掷骰；休眠 damage2/buff ranged-2 不施加（无任何伤害事件、所有单位属性不变、费用只扣1）。 ──
        {
            HardReset(); var ctx = Ctx(pool, SeedBase + 4); var ps = ctx.Players[0]; var hero = ps.Warlord; var foeHero = ctx.Players[1].Warlord;
            DeckTop(ctx, 0, Troop("U1", 2, 2, 1, "Infantry"), Spell("S_ONLY"), Troop("U2", 2, 2, 1, "Vehicle"));
            var ownUnit = Place(ctx, 0, 0, Troop("WIT1", 3, 5, 2, "Infantry")); var foeUnit = Place(ctx, 1, 0, Troop("WIT2", 4, 6, 3, "Infantry"));
            int e0 = ps.Energy, f0 = ps.Fatigue, h0 = hero.Health, ha0 = hero.Attack, hr0 = hero.RangedAttack, hArm0 = hero.Armor, r0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count;
            int placed; Kit k0 = Now();
            int code = PlayLive(ctx, Get(pool, IdScryer), out placed); Kit k1 = Now();
            bool state = ps.Energy == e0 - 1 && placed == -1 && Names(ps.Hand) == "S_ONLY," && ps.Deck.Count == 2 && Ids(ps.Deck) == "U2,U1," && ps.Fatigue == f0 && hero.Health == h0 && hero.Attack == ha0 && hero.RangedAttack == hr0 && hero.Armor == hArm0 && ctx.RandomNumbersIndex == r0
                && ownUnit.Attack == 3 && ownUnit.Health == 5 && ownUnit.MaxHealth == 5 && ownUnit.RangedAttack == 2 && ownUnit.Armor == 0 && (ownUnit.TempBuffs == null || ownUnit.TempBuffs.Count == 0)
                && foeUnit.Attack == 4 && foeUnit.Health == 6 && foeUnit.MaxHealth == 6 && foeUnit.Armor == 0 && (foeUnit.TempBuffs == null || foeUnit.TempBuffs.Count == 0);
            R.Ok(code == RuleCodes.OK && state, "POS.live.c4ff.ScryersGaze.realPlayCard.cost1.energy20to19.singleSpellCandidateFromMiddle.S_ONLY.hand1.spellsOnly.troopsUntouched.rng0.dormantDamage2AndNegRangeBuffNotApplied", "code=" + code + " e=" + ps.Energy + " hand=" + Names(ps.Hand) + " deck=" + Ids(ps.Deck) + " rngΔ=" + (ctx.RandomNumbersIndex - r0) + " hero=" + hero.Attack + "/" + hero.RangedAttack + "/" + hero.Health + "/" + hero.Armor + " own=" + ownUnit.Attack + "/" + ownUnit.RangedAttack + "/" + ownUnit.Health + "/" + ownUnit.Armor + " temp=" + (ownUnit.TempBuffs == null ? 0 : ownUnit.TempBuffs.Count) + " foe=" + foeUnit.Attack + "/" + foeUnit.Health);
            R.Ok(CountLog(ctx, ev0, "定向抽 ta65 inDeckFiltered · pa=10 · 己方牌库 2 张 → 候选 1（includeMinions=0 includeSpells=1 keywordFilter=0 maxTargets=1）→ 选中 1 · 随机裁剪消耗 0 格") == 1 && CountLog(ctx, ev0, "休眠残键 damage=2 heal=0") >= 1 && CountLog(ctx, ev0, "原子引擎[DrawNext]·" + IdScryer + "·tactic：trigger0_tactic_draw_next") == 1 && CountLog(ctx, ev0, "Hurt") == 0,
                "POS.live.c4ff.logs.candidates1.spellsOnly.rolls0.dormantDamage2LoggedNotApplied.noHurt", "tutorLines=" + CountLog(ctx, ev0, "定向抽 ta65") + " hurt=" + CountLog(ctx, ev0, "Hurt"));
            R.Ok(ExecDelta(k0, k1, 1, 1, 1, 0, 1, 0, 1), "POS.live.c4ff.counters.ownRuns1.steps1.hits1.drawAtomRows1.tutor1.top0.kernelUntouched", KD(k0, k1));
        }
        // ── 5) SOR58 多候选随机裁剪：候选 U1,U2,U3（中间夹战术 X）maxT1 ⇒ 恰好掷 1 次 ctx.GetRandomInt(0,当前个数)，只抽中其一进手；不抽非部队 X。 ──
        {
            HardReset(); var ctx = Ctx(pool, SeedBase + 5); var ps = ctx.Players[0];
            DeckTop(ctx, 0, Troop("U1", 2, 2, 1, "Infantry"), Spell("X"), Troop("U2", 2, 2, 1, "Vehicle"), Troop("U3", 2, 2, 1, "Beast"));
            int r0 = ctx.RandomNumbersIndex, f0 = ps.Fatigue; int placed; Kit k0 = Now();
            int code = PlayLive(ctx, Get(pool, IdDevout), out placed); Kit k1 = Now();
            string drawn = ps.Hand.Count == 1 ? ps.Hand[0].Card.Id : "count" + ps.Hand.Count;
            bool isTroop = drawn == "U1" || drawn == "U2" || drawn == "U3";
            R.Ok(code == RuleCodes.OK && isTroop && ps.Hand.Count == 1 && ps.Deck.Count == 3 && Names(ps.Deck).IndexOf("X,", StringComparison.Ordinal) >= 0 && ps.Fatigue == f0 && ctx.RandomNumbersIndex - r0 == 1,
                "POS.live.SOR58.multiCandidate.3troops+1spell.maxT1.randomCrop.oneRngRoll.oneOfU1U2U3.drawnIntoHand.spellXNotDrawn", "code=" + code + " drawn=" + drawn + " hand=" + Names(ps.Hand) + " deck=" + Ids(ps.Deck) + " rngΔ=" + (ctx.RandomNumbersIndex - r0));
            R.Ok(ExecDelta(k0, k1, 1, 1, 1, 0, 1, 0, 1), "POS.live.SOR58.multiCandidate.counters.ownRuns1.hits1.tutor1.rng1", KD(k0, k1));
        }
        // ── 6) c4ff 多法术候选：两份战术 S1,S2 中随机取 1（候选含中间单位被排除）；RNGΔ1；只进一张 tactic。 ──
        {
            HardReset(); var ctx = Ctx(pool, SeedBase + 6); var ps = ctx.Players[0];
            DeckTop(ctx, 0, Spell("S1"), Troop("U1", 2, 2, 1, "Infantry"), Spell("S2"));
            int r0 = ctx.RandomNumbersIndex, f0 = ps.Fatigue; int placed; Kit k0 = Now();
            int code = PlayLive(ctx, Get(pool, IdScryer), out placed); Kit k1 = Now();
            string drawn = ps.Hand.Count == 1 ? ps.Hand[0].Card.Id : "count" + ps.Hand.Count;
            bool okDraw = (drawn == "S1" || drawn == "S2") && ps.Hand.Count == 1 && ps.Hand[0].Card.Type == "tactic" && ps.Deck.Count == 2 && ps.Fatigue == f0 && ctx.RandomNumbersIndex - r0 == 1;
            R.Ok(code == RuleCodes.OK && okDraw, "POS.live.c4ff.multiSpellCandidate.S1_U1_S2.maxT1.randomCrop.oneRngRoll.oneOfS1S2.unitU1ExcludedByIncludeSpells", "code=" + code + " drawn=" + drawn + " hand=" + Names(ps.Hand) + " deck=" + Ids(ps.Deck) + " rngΔ=" + (ctx.RandomNumbersIndex - r0));
            R.Ok(ExecDelta(k0, k1, 1, 1, 1, 0, 1, 0, 1), "POS.live.c4ff.multiSpellCandidate.counters.ownRuns1.hits1.tutor1.rng1", KD(k0, k1));
        }
        // ── 7) SOR58 无合格牌：牌库只有两张战术 ⇒ 命中 0、declined+1、仍扣 1 费；手牌空、牌库/疲劳/血量/随机全不动（定向抽不疲劳）。 ──
        {
            HardReset(); var ctx = Ctx(pool, SeedBase + 7); var ps = ctx.Players[0];
            DeckTop(ctx, 0, Spell("S1"), Spell("S2"));
            int e0 = ps.Energy, f0 = ps.Fatigue, h0 = ps.Warlord.Health, r0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; int placed; Kit k0 = Now();
            int code = PlayLive(ctx, Get(pool, IdDevout), out placed); Kit k1 = Now();
            bool state = ps.Energy == e0 - 1 && ps.Hand.Count == 0 && ps.Deck.Count == 2 && Ids(ps.Deck) == "S2,S1," && ps.Fatigue == f0 && ps.Warlord.Health == h0 && ctx.RandomNumbersIndex == r0 && CountLog(ctx, ev0, "候选 0") == 1 && CountLog(ctx, ev0, "fired=0") >= 1;
            R.Ok(code == RuleCodes.OK && state, "POS.live.SOR58.noMinionCandidate.deck2spells.fired0.declined1.costStillPaid.hand0.deckUnchanged.fatigueUnchanged.hpUnchanged.rng0", "code=" + code + " e=" + ps.Energy + " hand=" + Names(ps.Hand) + " deck=" + Ids(ps.Deck) + " fatigue=" + ps.Fatigue + "/" + f0 + " hp=" + ps.Warlord.Health + "/" + h0);
            R.Ok(ExecDelta(k0, k1, 1, 1, 0, 1, 1, 0, 0), "POS.live.SOR58.noCandidate.counters.ownRuns1.steps1.hits0.declined1.drawAtomRows1.tutor0", KD(k0, k1));
        }
        // ── 8) ASH53 牌库不足/疲劳：2 张库存抽完后余 3 次走 RuleCore.Draw 原生疲劳（fatigue 3→6；伤害 4+5+6=15 血）；hits 仍 5；手牌 2 张。 ──
        {
            HardReset(); var ctx = Ctx(pool, SeedBase + 8); var ps = ctx.Players[0];
            DeckTop(ctx, 0, Troop("U1", 2, 2, 1, "Infantry"), Spell("S1"));
            int e0 = ps.Energy, f0 = ps.Fatigue, h0 = ps.Warlord.Health, r0 = ctx.RandomNumbersIndex; int placed; Kit k0 = Now();
            int code = PlayLive(ctx, Get(pool, IdAsh53), out placed); Kit k1 = Now();
            bool state = ps.Energy == e0 - 7 && Names(ps.Hand) == "U1,S1," && ps.Deck.Count == 0 && ps.Fatigue == f0 + 3 && ps.Fatigue == 6 && (h0 - ps.Warlord.Health) == 15 && ps.Warlord.Health == 19 && ctx.RandomNumbersIndex == r0 && !ctx.IsOver;
            R.Ok(code == RuleCodes.OK && state, "EDGE.live.ASH53.draw5WithDeck2.hand2then.fatigue3to6.heroHp34to19(dmg4+5+6=15 via RuleCoreDraw).hitsStill5.rng0", "code=" + code + " hand=" + Names(ps.Hand) + " deck=" + ps.Deck.Count + " fatigue=" + ps.Fatigue + "/" + f0 + " hp=" + ps.Warlord.Health + "/" + h0);
            R.Ok(ExecDelta(k0, k1, 1, 1, 5, 0, 1, 5, 0), "EDGE.live.ASH53.fatigueDraws.countedAsDrawCalls.hits5.top5", KD(k0, k1));
        }
        // ── 9) 边界：c4ff 满手定向抽 ⇒ 选中牌离库进墓地（手牌保持上限不动），Dd2 仍成功 fired1。 ──
        {
            HardReset(); var ctx = Ctx(pool, SeedBase + 9); var ps = ctx.Players[0]; var card = Get(pool, IdScryer); var tc = CardAbilitiesTruth.Find(IdScryer);
            int lim = RuleCore.HandMaxFor(ctx); for (int i = 0; i < lim; i++) ps.Hand.Add(ctx.NewInstance(Pad(0, i)));
            DeckTop(ctx, 0, Troop("U1", 2, 2, 1, "Infantry"), Spell("S_FULL"), Troop("U2", 2, 2, 1, "Vehicle"));
            int f0 = ps.Fatigue, h0 = ps.Warlord.Health, r0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; Kit k0 = Now(); int fired;
            bool ex = RuleCore.TacticDrawNextTryExecuteForTest(ctx, 0, card, tc, null, out fired); Kit k1 = Now();
            bool state = ex && fired == 1 && ps.Hand.Count == lim && ps.Deck.Count == 2 && Ids(ps.Deck) == "U2,U1," && ps.Discard.Count == 1 && ps.Discard[0].Card.Id == "S_FULL" && ps.Fatigue == f0 && ps.Warlord.Health == h0 && ctx.RandomNumbersIndex == r0 && CountLog(ctx, ev0, "手牌已满 ⇒ 进墓地") == 1;
            R.Ok(state, "EDGE.live.c4ff.fullHand(" + lim + ").tutor.selectedSpellLeavesDeck.goesGraveyard.handStaysFull.fired1.fatigue0.rng0", "ex=" + ex + " fired=" + fired + " hand=" + ps.Hand.Count + "/" + lim + " deck=" + Ids(ps.Deck) + " disc=" + Ids(ps.Discard) + " rngΔ=" + (ctx.RandomNumbersIndex - r0));
            R.Ok(ExecDelta(k0, k1, 1, 1, 1, 0, 1, 0, 1), "EDGE.live.c4ff.fullHand.counters.ownRuns1.hits1.tutor1", KD(k0, k1));
        }
        // ── 10) 边界：空牌库定向抽（SOR58）⇒ 候选 0、不调 Draw、不疲劳、零随机、fired0 declined1。 ──
        {
            HardReset(); var ctx = Ctx(pool, SeedBase + 10); var ps = ctx.Players[0]; var card = Get(pool, IdDevout); var tc = CardAbilitiesTruth.Find(IdDevout);
            ps.Deck.Clear(); int f0 = ps.Fatigue, h0 = ps.Warlord.Health, r0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int fired;
            bool ex = RuleCore.TacticDrawNextTryExecuteForTest(ctx, 0, card, tc, null, out fired); Kit k1 = Now();
            bool state = ex && fired == 0 && ps.Hand.Count == 0 && ps.Deck.Count == 0 && ps.Fatigue == f0 && ps.Warlord.Health == h0 && ctx.RandomNumbersIndex == r0;
            R.Ok(state, "EDGE.live.SOR58.emptyDeck.tutor.zeroCandidates.fired0.declined1.noFatigue.noDraw.hand0.rng0", "ex=" + ex + " fired=" + fired + " fatigue=" + ps.Fatigue + "/" + f0 + " hp=" + ps.Warlord.Health + "/" + h0);
            R.Ok(ExecDelta(k0, k1, 1, 1, 0, 1, 1, 0, 0), "EDGE.live.SOR58.emptyDeck.counters.ownRuns1.hits0.declined1.tutor1", KD(k0, k1));
        }
        // ── 11) 让路守卫：chosen 带 Synapse(突触) ⇒ 解码可过但整卡让回旧复读路，零计数零状态。 ──
        {
            HardReset(); var ctx = Ctx(pool, SeedBase + 11); var ps = ctx.Players[0]; var card = Get(pool, IdAsh53); var tc = CardAbilitiesTruth.Find(IdAsh53);
            var u = Place(ctx, 0, 0, Troop("B570_SYN", 2, 5, 1, "Infantry")); u.AddKeyword(KeywordTable.Synapse, 1);
            int f0 = ps.Fatigue, h0 = ps.Warlord.Health, r0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int fired; string pw; string rw = RuleCore.TacticDrawNextRuntimeProbeScratchForTest(card, tc, out pw);
            bool ex = RuleCore.TacticDrawNextTryExecuteForTest(ctx, 0, card, tc, u, out fired); Kit k1 = Now();
            R.Ok(rw == null && pw == null && !ex && fired == 0 && ps.Hand.Count == 0 && ps.Deck.Count == 0 && ps.Fatigue == f0 && ps.Warlord.Health == h0 && ctx.RandomNumbersIndex == r0 && PureZero(k0, k1),
                "NEG.guard.chosenSynapse.decodesButYieldsWholeCard.zeroCounters.zeroState.zeroRng", "rw=" + (rw ?? "null") + " ex=" + ex + " fired=" + fired + " hand=" + ps.Hand.Count + " " + KD(k0, k1));
        }
        HardReset();
    }

    // ==================================================================================================
    //  POS_SYNTH：通用形状（同帧同一 handler 原语；合成 DTO 只进内存）
    // ==================================================================================================
    static void SectionPosSynth(OwnerAssertReporter R, List<CardDef> pool)
    {
        var sc = SynthCard();
        // ① 解码族：顶抽 pa∈{0,10,20} × fm∈{0,1,2,5}；ta0 带残格仍顶抽；tutor 合法组合；chance100 必中。
        Accept(R, "POS.synth.decode.top.pa10.fm0.count1", Tc("S_TOP0", Top(10, 0)), "top", 1, 10);
        Accept(R, "POS.synth.decode.top.pa10.fm1.count1", Tc("S_TOP1", Top(10, 1)), "top", 1, 10);
        Accept(R, "POS.synth.decode.top.pa10.fm5.count5", Tc("S_TOP5", Top(10, 5)), "top", 5, 10);
        Accept(R, "POS.synth.decode.top.pa0.Both.fm2.count2", Tc("S_BOTH", Top(0, 2)), "top", 2, 0);
        Accept(R, "POS.synth.decode.top.pa20.Enemy.fm3.count3", Tc("S_ENEMY", Top(20, 3)), "top", 3, 20);
        Accept(R, "POS.synth.decode.top.ta0residualFiltersStillTop", Tc("S_RESID", Top(10, 2, new CardAbilitiesTruth.CriteriaDto { targetsAffected = 0, friendlyUnits = 1, includeMinions = 1, includeSpells = 1, keywordFilter = 5, maxTargets = 1, targetSelectMethod = 4 })), "top", 2, 10);
        Accept(R, "POS.synth.decode.tutor.minionsOnly.kw5.max1", Tc("S_TUTM", Tutor(10, 0, 1, 0, 5, 1)), "tutor", 0, 10);
        Accept(R, "POS.synth.decode.tutor.spellsOnly.max2", Tc("S_TUTS", Tutor(10, 0, 0, 1, 0, 2)), "tutor", 0, 10);
        Accept(R, "POS.synth.decode.tutor.minionsAndSpells.max2", Tc("S_TUTB", Tutor(10, 0, 1, 1, 0, 2)), "tutor", 0, 10);
        Accept(R, "POS.synth.decode.tutor.max0.noCap", Tc("S_TUT0", Tutor(10, 0, 1, 0, 0, 0)), "tutor", 0, 10);
        Accept(R, "POS.synth.decode.tutor.pa0.accepted", Tc("S_TUTP0", Tutor(0, 0, 1, 0, 0, 1)), "tutor", 0, 0);
        Accept(R, "POS.synth.decode.tutor.fm3.ignoredForCount", Tc("S_TUTF3", Tutor(10, 3, 1, 0, 0, 1)), "tutor", 0, 10);
        {
            var t100 = Top(10, 1); t100.chanceOfHappening = 100; Accept(R, "POS.synth.decode.top.chance100.alwaysHits", Tc("S_C100", t100), "top", 1, 10);
        }
        {
            var ephT = Tc("S_EPH", Top(10, 1)); ephT.cardTraits = new[] { Eph() }; ephT.maxTargets = 7; ephT.targeted = 1;
            Accept(R, "POS.synth.decode.top.ephemeralTrait.cardMaxT7.targeted1.ok", ephT, "top", 1, 10);
        }
        // ② 执行：顶抽 pa0 Both fm2 → 先施放方后另一方各抽2；fired4=Σ实际 Draw 调用；RNG0。
        {
            HardReset(); var ctx = Ctx(null, SeedBase + 101); var p0 = ctx.Players[0]; var p1 = ctx.Players[1];
            DeckTop(ctx, 0, Spell("A1"), Spell("A2"), Spell("A3")); DeckTop(ctx, 1, Spell("B1"), Spell("B2"), Spell("B3"));
            int r0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int fired; bool ex = RuleCore.TacticDrawNextTryExecuteForTest(ctx, 0, sc, Tc("S_EX_BOTH", Top(0, 2)), null, out fired); Kit k1 = Now();
            R.Ok(ex && fired == 4 && Names(p0.Hand) == "A1,A2," && Names(p1.Hand) == "B1,B2," && p0.Deck.Count == 1 && p1.Deck.Count == 1 && ctx.RandomNumbersIndex == r0 && ExecDelta(k0, k1, 1, 1, 4, 0, 1, 4, 0),
                "POS.synth.exec.top.pa0Both.fm2.ownerDraws2thenOtherDraws2.fired4.hits4.rng0", "ex=" + ex + " fired=" + fired + " own=" + Names(p0.Hand) + " other=" + Names(p1.Hand) + " rngΔ=" + (ctx.RandomNumbersIndex - r0) + " " + KD(k0, k1));
        }
        // ③ 执行：顶抽 pa20 Enemy fm3 → 只另一方抽3；施放方不动；fired3。
        {
            HardReset(); var ctx = Ctx(null, SeedBase + 102); var p0 = ctx.Players[0]; var p1 = ctx.Players[1];
            DeckTop(ctx, 0, Spell("A1"), Spell("A2"), Spell("A3")); DeckTop(ctx, 1, Spell("B1"), Spell("B2"), Spell("B3"), Spell("B4"));
            int r0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int fired; bool ex = RuleCore.TacticDrawNextTryExecuteForTest(ctx, 0, sc, Tc("S_EX_ENEMY", Top(20, 3)), null, out fired); Kit k1 = Now();
            R.Ok(ex && fired == 3 && p0.Hand.Count == 0 && p0.Deck.Count == 3 && Names(p1.Hand) == "B1,B2,B3," && p1.Deck.Count == 1 && ctx.RandomNumbersIndex == r0 && ExecDelta(k0, k1, 1, 1, 3, 0, 1, 3, 0),
                "POS.synth.exec.top.pa20Enemy.fm3.onlyOpponentDraws3.ownerUntouched.fired3.rng0", "ex=" + ex + " fired=" + fired + " own=" + Names(p0.Hand) + " other=" + Names(p1.Hand) + " " + KD(k0, k1));
        }
        // ④ 执行：已认领方 owner=1（敌方施放）时 pa10 抽其自己（owner 侧参数化，不写死玩家0）。
        {
            HardReset(); var ctx = Ctx(null, SeedBase + 103); var p0 = ctx.Players[0]; var p1 = ctx.Players[1];
            DeckTop(ctx, 0, Spell("A1"), Spell("A2")); DeckTop(ctx, 1, Spell("B1"), Spell("B2"));
            int r0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int fired; bool ex = RuleCore.TacticDrawNextTryExecuteForTest(ctx, 1, sc, Tc("S_EX_OWNER1", Top(10, 2)), null, out fired); Kit k1 = Now();
            R.Ok(ex && fired == 2 && p0.Hand.Count == 0 && Names(p1.Hand) == "B1,B2," && p1.Deck.Count == 0 && ctx.RandomNumbersIndex == r0 && ExecDelta(k0, k1, 1, 1, 2, 0, 1, 2, 0),
                "POS.synth.exec.top.ownerSeat1.pa10Self.drawsCasterSide.two.fired2", "ex=" + ex + " fired=" + fired + " own0=" + Names(p0.Hand) + " own1=" + Names(p1.Hand) + " " + KD(k0, k1));
        }
        // ⑤ 执行：ta0 带残格（friendlyUnits=1/includeMinions=1/keywordFilter=5/maxT1/method4）仍走顶抽 fm2 → 抽顶两张（不按残格筛选、不裁不掷骰）。
        {
            HardReset(); var ctx = Ctx(null, SeedBase + 104); var p0 = ctx.Players[0];
            DeckTop(ctx, 0, Spell("R1"), Troop("R2", 2, 2, 1, "Infantry"), Troop("R3", 2, 2, 1, "Vehicle"));
            int r0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int fired;
            bool ex = RuleCore.TacticDrawNextTryExecuteForTest(ctx, 0, sc, Tc("S_EX_RESID", Top(10, 2, new CardAbilitiesTruth.CriteriaDto { targetsAffected = 0, friendlyUnits = 1, includeMinions = 1, includeSpells = 1, keywordFilter = 5, maxTargets = 1, targetSelectMethod = 4 })), null, out fired); Kit k1 = Now();
            R.Ok(ex && fired == 2 && Names(p0.Hand) == "R1,R2," && p0.Deck.Count == 1 && ctx.RandomNumbersIndex == r0 && ExecDelta(k0, k1, 1, 1, 2, 0, 1, 2, 0),
                "POS.synth.exec.top.ta0residualFiltersStillTopDraw.fm2.drawsR1R2.norCrop.fired2.rng0", "ex=" + ex + " fired=" + fired + " hand=" + Names(p0.Hand) + " " + KD(k0, k1));
        }
        // ⑥ 执行：tutor includeMinions+includeSpells max2，候选5（3 units+2 spells）>2 ⇒ 无放回随机裁剪恰好掷2次、得2张、余3；候选含单位与法术两类。
        {
            HardReset(); var ctx = Ctx(null, SeedBase + 105); var p0 = ctx.Players[0];
            DeckTop(ctx, 0, Troop("M1", 2, 2, 1, "Infantry"), Spell("SC1"), Troop("M2", 2, 2, 1, "Vehicle"), Spell("SC2"), Troop("M3", 2, 2, 1, "Beast"));
            int r0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int fired;
            bool ex = RuleCore.TacticDrawNextTryExecuteForTest(ctx, 0, sc, Tc("S_EX_TB", Tutor(10, 0, 1, 1, 0, 2)), null, out fired); Kit k1 = Now();
            bool pickedOk = p0.Hand.Count == 2; if (pickedOk) foreach (var h in p0.Hand) { string n = h.Card.Id; if (!(n == "M1" || n == "SC1" || n == "M2" || n == "SC2" || n == "M3")) pickedOk = false; }
            R.Ok(ex && fired == 2 && pickedOk && p0.Deck.Count == 3 && ctx.RandomNumbersIndex - r0 == 2 && ExecDelta(k0, k1, 1, 1, 2, 0, 1, 0, 2),
                "POS.synth.exec.tutor.minionsAndSpells.max2.candidates5.withoutReplacement.randomCrop2Rolls.fired2.deck3.hand2", "ex=" + ex + " fired=" + fired + " hand=" + Names(p0.Hand) + " deck=" + Ids(p0.Deck) + " rngΔ=" + (ctx.RandomNumbersIndex - r0) + " " + KD(k0, k1));
        }
        // ⑦ 执行：tutor includeMinionsOnly max0（不限）⇒ 候选3全取不裁不掷骰；战术SC1/SC2不取；RNG0 fired3。
        {
            HardReset(); var ctx = Ctx(null, SeedBase + 106); var p0 = ctx.Players[0];
            DeckTop(ctx, 0, Troop("M1", 2, 2, 1, "Infantry"), Spell("SC1"), Troop("M2", 2, 2, 1, "Vehicle"), Spell("SC2"), Troop("M3", 2, 2, 1, "Beast"));
            int r0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int fired;
            bool ex = RuleCore.TacticDrawNextTryExecuteForTest(ctx, 0, sc, Tc("S_EX_TALL", Tutor(10, 0, 1, 0, 0, 0)), null, out fired); Kit k1 = Now();
            R.Ok(ex && fired == 3 && Names(p0.Hand) == "M1,M2,M3," && Ids(p0.Deck) == "SC2,SC1," && ctx.RandomNumbersIndex == r0 && ExecDelta(k0, k1, 1, 1, 3, 0, 1, 0, 3),
                "POS.synth.exec.tutor.minionsOnly.max0.takesAll3NoCrop.spellsStayDeckOrder.fired3.rng0", "ex=" + ex + " fired=" + fired + " hand=" + Names(p0.Hand) + " deck=" + Ids(p0.Deck) + " rngΔ=" + (ctx.RandomNumbersIndex - r0) + " " + KD(k0, k1));
        }
        // ⑧ 执行：tutor includeSpells max3 候选2≤上限 ⇒ 全取不掷骰；fm3 不改变张数（仍2，不是6）；RNG0。
        {
            HardReset(); var ctx = Ctx(null, SeedBase + 107); var p0 = ctx.Players[0];
            DeckTop(ctx, 0, Troop("M1", 2, 2, 1, "Infantry"), Spell("SC1"), Troop("M2", 2, 2, 1, "Infantry"), Spell("SC2"));
            int r0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int fired;
            bool ex = RuleCore.TacticDrawNextTryExecuteForTest(ctx, 0, sc, Tc("S_EX_TS", Tutor(10, 3, 0, 1, 0, 3)), null, out fired); Kit k1 = Now();
            R.Ok(ex && fired == 2 && Names(p0.Hand) == "SC1,SC2," && Ids(p0.Deck) == "M2,M1," && ctx.RandomNumbersIndex == r0 && ExecDelta(k0, k1, 1, 1, 2, 0, 1, 0, 2),
                "POS.synth.exec.tutor.spellsOnly.max3.candidates2leCap.takeAllNoRoll.fm3DoesNotMultiplyCardCount.still2", "ex=" + ex + " fired=" + fired + " hand=" + Names(p0.Hand) + " deck=" + Ids(p0.Deck) + " rngΔ=" + (ctx.RandomNumbersIndex - r0) + " " + KD(k0, k1));
        }
        // ⑨ 休眠残键绝不施加：顶抽 fm2 + 休眠 damage{2..2 Normal vo0} + 休眠 buff bt1 melee+2（静态正增量）→ 只抽 2 张；己方单位攻击不变、无 TempBuff、无 Hurt/掉血。
        {
            HardReset(); var ctx = Ctx(null, SeedBase + 108); var p0 = ctx.Players[0]; var h = p0.Warlord; var hHp = h.Health; var hAtk = h.Attack; var u = Place(ctx, 0, 0, Troop("WIT_A", 3, 5, 2, "Infantry"));
            DeckTop(ctx, 0, Spell("D1"), Spell("D2"), Spell("D3"));
            var lg = Top(10, 2); lg.damage = new CardAbilitiesTruth.DamageDto { minDamage = 2, maxDamage = 2, damageType = 0, valueOptions = 0 }; lg.buff = new CardAbilitiesTruth.BuffDto { buffType = 1, meleeAttackChange = 2 };
            int r0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count; Kit k0 = Now(); int fired;
            bool ex = RuleCore.TacticDrawNextTryExecuteForTest(ctx, 0, sc, Tc("S_EX_DORM_STAT", lg), null, out fired); Kit k1 = Now();
            bool clean = u.Attack == 3 && u.Health == 5 && u.MaxHealth == 5 && (u.TempBuffs == null || u.TempBuffs.Count == 0) && h.Health == hHp && h.Attack == hAtk && ctx.RandomNumbersIndex == r0 && CountLog(ctx, ev0, "Hurt") == 0;
            R.Ok(ex && fired == 2 && Names(p0.Hand) == "D1,D2," && clean && ExecDelta(k0, k1, 1, 1, 2, 0, 1, 2, 0),
                "POS.synth.dormant.damage2Normal+bt1staticMelee2.notApplied.drawsOnly2.unitStatsUnchanged.noTempBuffs.noHurt.heroHpSame", "ex=" + ex + " fired=" + fired + " hand=" + Names(p0.Hand) + " u=" + u.Attack + "/" + u.Health + " temp=" + (u.TempBuffs == null ? 0 : u.TempBuffs.Count) + " hp=" + h.Health + "/" + hHp + " " + KD(k0, k1));
        }
        // ⑩ 休眠残键绝不施加：顶抽 fm1 + 休眠 buff bt3 trait350 value2 untilEndOfTurn=1（形态=可解码 AddTrait）→ 只抽 1；场上单位无 blast、无 TempBuff。
        {
            HardReset(); var ctx = Ctx(null, SeedBase + 109); var p0 = ctx.Players[0]; var u = Place(ctx, 0, 0, Troop("WIT_B", 3, 5, 2, "Infantry"));
            DeckTop(ctx, 0, Spell("E1"), Spell("E2"));
            var lg = Top(10, 1); lg.buff = new CardAbilitiesTruth.BuffDto { buffType = 3, trait = 350, traitValue = 2, untilEndOfTurn = 1 };
            Kit k0 = Now(); int fired;
            bool ex = RuleCore.TacticDrawNextTryExecuteForTest(ctx, 0, sc, Tc("S_EX_DORM_TRAIT", lg), null, out fired); Kit k1 = Now();
            bool clean = u.KwValue("blast") == 0 && (u.TempBuffs == null || u.TempBuffs.Count == 0) && u.Attack == 3 && u.Health == 5;
            R.Ok(ex && fired == 1 && Names(p0.Hand) == "E1," && clean && ExecDelta(k0, k1, 1, 1, 1, 0, 1, 1, 0),
                "POS.synth.dormant.bt3EotBlast2.notApplied.drawsOnly1.unitBlast0.noTempBuffs", "ex=" + ex + " fired=" + fired + " hand=" + Names(p0.Hand) + " blast=" + u.KwValue("blast") + " temp=" + (u.TempBuffs == null ? 0 : u.TempBuffs.Count) + " " + KD(k0, k1));
        }
        HardReset();
    }

    // ==================================================================================================
    //  NEG：形状闸（合成 DTO 逐项拒认 + 点名原因；全部零执行计数零状态）
    // ==================================================================================================
    static void SectionNeg(OwnerAssertReporter R, List<CardDef> pool)
    {
        Kit k0 = Now();
        string w; R.Ok(Snap(null, out w) == null && !string.IsNullOrEmpty(w), "NEG.decode.nullTruth", w);
        { var t = Tc("N_CARD10", Top()); t.cardType = 10; Reject(R, "NEG.frame.cardType10.notTactic", t, "cardType=10"); }
        { var t = Tc("N_ACTIVE", Top()); t.hasActiveAbility = 1; Reject(R, "NEG.frame.hasActiveAbility1", t, "hasActiveAbility"); }
        { var t = Tc("N_ALT", Top()); t.hasAlternativeAbility = 1; Reject(R, "NEG.frame.hasAlternativeAbility1", t, "hasAlternativeAbility"); }
        { var t = Tc("N_KW", Top()); t.keyword = 5; Reject(R, "NEG.frame.keyword5.staticKeywordLayer", t, "keyword=5"); }
        { var t = Tc("N_TGT", Top()); t.targeted = 2; Reject(R, "NEG.frame.targeted2", t, "targeted=2"); }
        { var t = Tc("N_MAX17", Top()); t.maxTargets = 17; Reject(R, "NEG.frame.cardMaxTargets17.outOf0to16", t, "maxTargets=17"); }
        { var t = Tc("N_MAXNEG", Top()); t.maxTargets = -1; Reject(R, "NEG.frame.cardMaxTargets-1.outOf0to16", t, "maxTargets=-1"); }
        { var t = Tc("N_TRAIT", Top()); t.cardTraits = new[] { Trait("rally", 10, 0) }; Reject(R, "NEG.frame.nonEphemeralCardTrait.rally10", t, "cardTraits[0]"); }
        { var t = Tc("N_EPHVAL", Top()); t.cardTraits = new[] { Trait("ephemeral", 5, 1) }; Reject(R, "NEG.frame.ephemeralNonzeroValue", t, "cardTraits[0]"); }
        {
            var t = Tc("N_TWO_T0", Top()); t.abilities = new[] { Ability(0, Top()), Ability(0, Top()) };
            Reject(R, "NEG.frame.multiTrigger0Abilities.rejected", t, "abilities[1] 也是 trigger==0");
        }
        {
            var t = Tc("N_TRIG600", Top()); t.abilities[0].trigger = 600; t.abilities[0].triggerValue = 5;
            Reject(R, "NEG.frame.ability0.trigger600", t, "trigger/triggerValue");
        }
        { var t = Tc("N_CTX", Top()); t.abilities[0].abilityContext = 50; Reject(R, "NEG.frame.ability0.context50", t, "abilityContext"); }
        { var t = Tc("N_PRIO", Top()); t.abilities[0].priority = 3; Reject(R, "NEG.frame.ability0.priority3", t, "priority"); }
        { var t = Tc("N_RAND", Top()); t.abilities[0].randomAbilityChoice = 1; Reject(R, "NEG.frame.ability0.randomAbilityChoice1", t, "randomAbilityChoice"); }
        { var t = Tc("N_BOARD", Top()); t.abilities[0].boardCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeMinions = 1 }; Reject(R, "NEG.frame.ability0.boardCriteriaNonNeutral", t, "board/multiCount"); }
        { var t = Tc("N_ACTING", Top()); t.abilities[0].actingCardCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, enemyUnits = 1 }; Reject(R, "NEG.frame.ability0.actingCardCriteriaNonNeutral", t, "acting/board"); }
        {
            var t = Tc("N_ABTGT", Top()); t.abilities[0].targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, enemyUnits = 1, includeMinions = 1 };
            Reject(R, "NEG.frame.ability0.abilityTargetCriteriaNonNeutral", t, "target/acting");
        }
        { var t = Tc("N_EMPTY", new CardAbilitiesTruth.LogicDto[0]); Reject(R, "NEG.frame.logicEmpty", t, "logic 为空"); }
        { Reject(R, "NEG.row.chosenAbility10.damageNotDraw", Tc("N_CA10", new CardAbilitiesTruth.LogicDto { chosenAbility = 10, damage = new CardAbilitiesTruth.DamageDto { minDamage = 1, maxDamage = 1 } }), "chosenAbility=10"); }
        { Reject(R, "NEG.row.chosenAbility30.buffOthersNotOurs", Tc("N_CA30", new CardAbilitiesTruth.LogicDto { chosenAbility = 30, buff = new CardAbilitiesTruth.BuffDto { buffType = 1, meleeAttackChange = 1 } }), "chosenAbility=30"); }
        { Reject(R, "NEG.row.chosenAbility60.manaNotOurs", Tc("N_CA60", new CardAbilitiesTruth.LogicDto { chosenAbility = 60 }), "chosenAbility=60"); }
        { Reject(R, "NEG.row.drawThenCa30.mixedBodyRejectedWhole", Tc("N_MIX", Top(10, 2), new CardAbilitiesTruth.LogicDto { chosenAbility = 30, buff = new CardAbilitiesTruth.BuffDto { buffType = 1, meleeAttackChange = 1 } }), "logic[1] chosenAbility=30"); }
        { Reject(R, "NEG.row.ta30.drawWithChosenTarget.notDrawShape", Tc("N_TA30", Top(10, 1, new CardAbilitiesTruth.CriteriaDto { targetsAffected = 30 })), "targetsAffected=30"); }
        { Reject(R, "NEG.row.ta120.notDrawShape", Tc("N_TA120", Top(10, 1, new CardAbilitiesTruth.CriteriaDto { targetsAffected = 120 })), "targetsAffected=120"); }
        { Reject(R, "NEG.row.ta10.notDrawShape", Tc("N_TA10", Top(10, 1, new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeMinions = 1 })), "targetsAffected=10"); }
        { Reject(R, "NEG.row.pa30.invalidPlayersAffected", Tc("N_PA30", Top(30, 1)), "playersAffected=30"); }
        { Reject(R, "NEG.row.fmNegative", Tc("N_FMNEG", Top(10, -1)), "furtherMultiplier=-1"); }
        { var lg = Top(10, 1); lg.multiplier = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 150, friendlyUnits = 1, includeMinions = 1 }; Reject(R, "NEG.row.multiplierDynamicCount.rejected", Tc("N_MULT", lg), "multiplier 非严格中性"); }
        { var lg = Top(10, 1); lg.chanceOfHappening = 50; Reject(R, "NEG.row.chance50.needsRoll.rejected", Tc("N_C50", lg), "chanceOfHappening=50"); }
        { var lg = Top(10, 1); lg.chanceOfHappening = 1; Reject(R, "NEG.row.chance1.needsRoll.rejected", Tc("N_C1", lg), "chanceOfHappening=1"); }
        { var lg = Top(10, 1); lg.checkIfCasterInPlay = 1; Reject(R, "NEG.row.checkIfCasterInPlay1.rejected", Tc("N_CASTER", lg), "checkIfCasterInPlay=1"); }
        // tutor ta65 封闭 filters
        { Reject(R, "NEG.tutor.chooseResolution1.D1Rejected", Tc("N_D1", Tutor(10, 0, 1, 0, 0, 1, 1)), "selectFromChooseResolution=1"); }
        { Reject(R, "NEG.tutor.includeHero1.rejected", Tc("N_TUT_TARGETHERO", Tutor(10, 0, 1, 0, 0, 1, 0, new CardAbilitiesTruth.CriteriaDto { targetsAffected = 65, friendlyUnits = 1, includeMinions = 1, maxTargets = 1, includeHero = 1 })), "include/exclude 牌种旗标"); }
        { Reject(R, "NEG.tutor.includeMinions0Spells0.rejected", Tc("N_TUT_NONE", Tutor(10, 0, 0, 0, 0, 1)), "includeMinions/includeSpells 同为 0"); }
        { Reject(R, "NEG.tutor.friendlyUnits0.rejected", Tc("N_TUT_FRIENDLY0", Tutor(10, 0, 1, 0, 0, 1, 0, new CardAbilitiesTruth.CriteriaDto { targetsAffected = 65, friendlyUnits = 0, includeMinions = 1, maxTargets = 1 })), "friendlyUnits=1∧enemyUnits=0"); }
        { Reject(R, "NEG.tutor.enemyUnits1.rejected", Tc("N_TUT_ENEMY1", Tutor(10, 0, 1, 0, 0, 1, 0, new CardAbilitiesTruth.CriteriaDto { targetsAffected = 65, friendlyUnits = 1, enemyUnits = 1, includeMinions = 1, maxTargets = 1 })), "friendlyUnits=1∧enemyUnits=0"); }
        { Reject(R, "NEG.tutor.keywordFilterNegative.rejected", Tc("N_TUT_KWNEG", Tutor(10, 0, 1, 0, -1, 1)), "keywordFilter=-1"); }
        { Reject(R, "NEG.tutor.maxTargetsNegative.rejected", Tc("N_TUT_MAXNEG", Tutor(10, 0, 1, 0, 0, -1)), "maxTargets=-1"); }
        { Reject(R, "NEG.tutor.targetSelectMethod1.rejected", Tc("N_TUT_SEL1", Tutor(10, 0, 1, 0, 0, 1, 0, new CardAbilitiesTruth.CriteriaDto { targetsAffected = 65, friendlyUnits = 1, includeMinions = 1, maxTargets = 1, targetSelectMethod = 1 })), "targetSelectMethod=1"); }
        { Reject(R, "NEG.tutor.traitsFilterNonZero.rejected", Tc("N_TUT_TRAITSF", Tutor(10, 0, 1, 0, 0, 1, 0, new CardAbilitiesTruth.CriteriaDto { targetsAffected = 65, friendlyUnits = 1, includeMinions = 1, maxTargets = 1, traitsFilter = 70 })), "特性/条件筛选"); }
        // 休眠兄弟块闸
        { var lg = Top(10, 1); lg.damage = new CardAbilitiesTruth.DamageDto { minDamage = 1, maxDamage = 3, damageType = 5, valueOptions = 90 }; Reject(R, "NEG.dormant.damageRandomRange.notClosedRejected", Tc("N_DD_RANGE", lg), "休眠 damage"); }
        { var lg = Top(10, 1); lg.damage = new CardAbilitiesTruth.DamageDto { minDamage = 2, maxDamage = 2, damageType = 3, valueOptions = 0 }; Reject(R, "NEG.dormant.damageNonNormalType3.rejected", Tc("N_DD_TYPE", lg), "damageType=3"); }
        { var lg = Top(10, 1); lg.damage = new CardAbilitiesTruth.DamageDto { minDamage = -2, maxDamage = -2, damageType = 0, valueOptions = 0 }; Reject(R, "NEG.dormant.damageNegativeNotPositive.rejected", Tc("N_DD_NEG", lg), "非固定正等值"); }
        { var lg = Top(10, 1); lg.heal = new CardAbilitiesTruth.HealDto { minValue = 1, maxValue = 3, valueOptions = 0 }; Reject(R, "NEG.dormant.healRange.notFixed.rejected", Tc("N_DH_RANGE", lg), "休眠 heal"); }
        { var lg = Top(10, 1); lg.buff = new CardAbilitiesTruth.BuffDto { buffType = 2, costChange = -1 }; Reject(R, "NEG.dormant.buffBt2costChange.TAU57ShapeNotAccepted", Tc("N_DB_BT2", lg), "buffType=2"); }
        { var lg = Top(10, 1); lg.buff = new CardAbilitiesTruth.BuffDto { buffType = 4, trait = 70 }; Reject(R, "NEG.dormant.buffBt4removeTrait.rejected", Tc("N_DB_BT4", lg), "buffType=4"); }
        { var lg = Top(10, 1); lg.buff = new CardAbilitiesTruth.BuffDto { buffType = 1, meleeAttackChange = 1, meleeAttackValueOptions = 90 }; Reject(R, "NEG.dormant.buffBt1dynamicValueOptions90.rejected", Tc("N_DB_VO90", lg), "动态取值选项"); }
        { var lg = Top(10, 1); lg.buff = new CardAbilitiesTruth.BuffDto { buffType = 1, meleeAttackChange = 1, doNotStack = 1 }; Reject(R, "NEG.dormant.buffBt1doNotStackFlag.rejected", Tc("N_DB_DNS", lg), "夹带旗标"); }
        { var lg = Top(10, 1); lg.buff = new CardAbilitiesTruth.BuffDto { buffType = 1, meleeAttackChange = 1, untilEnemyTurnStart = 1 }; Reject(R, "NEG.dormant.buffBt1untilEnemyTurnStart.rejected", Tc("N_DB_UNTIL", lg), "untilEnemyTurnStart"); }
        { var lg = Top(10, 1); lg.buff = new CardAbilitiesTruth.BuffDto { buffType = 1, meleeAttackChange = 1, permanentBuff = 1 }; Reject(R, "NEG.dormant.buffBt1permanentBuffFlag.rejected", Tc("N_DB_PERM", lg), "夹带旗标"); }
        { var lg = Top(10, 1); lg.buff = new CardAbilitiesTruth.BuffDto { buffType = 3, trait = 350, traitValue = 2, rangeAttackChange = -1 }; Reject(R, "NEG.dormant.buffBt3negativeAttr.rejected", Tc("N_DB_BT3NEG", lg), "bt3"); }
        { var lg = Top(10, 1); lg.handBuff = new CardAbilitiesTruth.HandBuffDto { cardEffect = new CardAbilitiesTruth.BuffDto { buffType = 2, costChange = -1, untilEndOfTurn = 1 }, limitedUses = 1, numberOfUses = 1 }; Reject(R, "NEG.dormant.handBuffNonNeutral.rejected", Tc("N_DHAND", lg), "handBuff 非中性"); }
        { var lg = Top(10, 1); lg.manaBuff = new CardAbilitiesTruth.ManaBuffDto { manaAmount = 1, friendlyPlayer = 1, refillMana = 1 }; Reject(R, "NEG.dormant.manaBuffNonNeutral.rejected", Tc("N_DMANA", lg), "manaBuff 非中性"); }
        { var lg = Top(10, 1); lg.summon = new CardAbilitiesTruth.SummonDto { unitsToSummon = new[] { "X" }, chooseCardInPlay = 1 }; Reject(R, "NEG.dormant.summonNonNeutral.rejected", Tc("N_DSUMMON", lg), "summon 非中性"); }
        { var lg = Top(10, 1); lg.buff = new CardAbilitiesTruth.BuffDto { buffType = 1, rangeAttackChange = -2, untilPlayerTurnStart = 1, trait = 70 }; Reject(R, "NEG.dormant.buffBt1withTraitResidue.rejected", Tc("N_DB_TRAIT", lg), "夹带 trait"); }
        R.Ok(PureZero(k0, Now()), "NEG.decode.allRejected.zeroCounters.zeroRng.zeroState", KD(k0, Now()));

        // 负例 DTO 直接塞进 ForTest 执行口 ⇒ 不执行、零计数零状态零 RNG。
        {
            HardReset(); var ctx = Ctx(null, SeedBase + 201); var p0 = ctx.Players[0]; DeckTop(ctx, 0, Spell("N1"), Spell("N2")); int r0 = ctx.RandomNumbersIndex; int f0 = p0.Fatigue; Kit kk0 = Now(); int fired;
            bool exMix = RuleCore.TacticDrawNextTryExecuteForTest(ctx, 0, SynthCard(), Tc("N_EX_MIX", Top(10, 1), new CardAbilitiesTruth.LogicDto { chosenAbility = 30 }), null, out fired);
            bool exD1 = RuleCore.TacticDrawNextTryExecuteForTest(ctx, 0, SynthCard(), Tc("N_EX_D1", Tutor(10, 0, 1, 0, 0, 1, 1)), null, out fired);
            bool exTa30 = RuleCore.TacticDrawNextTryExecuteForTest(ctx, 0, SynthCard(), Tc("N_EX_TA30", Top(10, 1, new CardAbilitiesTruth.CriteriaDto { targetsAffected = 30 })), null, out fired);
            bool exDorm = RuleCore.TacticDrawNextTryExecuteForTest(ctx, 0, SynthCard(), Tc("N_EX_DORM", new CardAbilitiesTruth.LogicDto { chosenAbility = 0, playersAffected = 10, buff = new CardAbilitiesTruth.BuffDto { buffType = 2, costChange = -1 } }), null, out fired);
            Kit kk1 = Now();
            R.Ok(!exMix && !exD1 && !exTa30 && !exDorm && fired == 0 && p0.Hand.Count == 0 && p0.Deck.Count == 2 && p0.Fatigue == f0 && ctx.RandomNumbersIndex == r0 && PureZero(kk0, kk1),
                "NEG.exec.rejectedDtOs.mix_D1_ta30_dormantBt2.allReturnFalse.fired0.zeroCounters.zeroState.zeroRng", "ex=" + exMix + "/" + exD1 + "/" + exTa30 + "/" + exDorm + " " + KD(kk0, kk1));
        }
        HardReset();
    }

    // ==================================================================================================
    //  DRIFT：live truth 原位突变 → 运行期投影拒认（自有 Drift+1 去重）零执行；还原后重新可解码可投影；旧 owner 不受影响
    // ==================================================================================================
    static void SectionDrift(OwnerAssertReporter R, List<CardDef> pool)
    {
        // ① ASH53：truth.targeted 0→1，运行期卡仍0 ⇒ 投影漂移；同因二次探针不重复计数；零执行计数零状态；还原后 scratch null。
        {
            HardReset(); var card = Get(pool, IdAsh53); var tc = CardAbilitiesTruth.Find(IdAsh53); int orig = tc.targeted; Kit k0 = Now(); string pw;
            tc.targeted = 1; string rw1; try { rw1 = RuleCore.TacticDrawNextRuntimeProbeForTest(card, tc, out pw); } finally { tc.targeted = orig; }
            Kit k1 = Now();
            // 二次同因（mutate again）不重复计 Drift
            tc.targeted = 1; string pw2; string rw2; try { rw2 = RuleCore.TacticDrawNextRuntimeProbeForTest(card, tc, out pw2); } finally { tc.targeted = orig; }
            Kit k2 = Now();
            string rwAfter = RuleCore.TacticDrawNextRuntimeProbeScratchForTest(card, tc, out pw);
            R.Ok(pw == null && rw1 != null && rw1.IndexOf("runtime Targeted=0", StringComparison.Ordinal) >= 0 && rw1.IndexOf("truth 1", StringComparison.Ordinal) >= 0 && k1.ODrift - k0.ODrift == 1 && k1.ORuns == k0.ORuns && k1.OSteps == k0.OSteps && k1.OHits == k0.OHits && k1.ODeclined == k0.ODeclined && k1.DRows == k0.DRows && KernelSame(k0, k1),
                "DRIFT.ASH53.truthTargeted0to1.projectionRejects.runtimeTargetedMismatch.ownDrift+1.zeroExec.zeroDrawAtomCounters.kernelUntouched", "rw=" + rw1 + " " + KD(k0, k1));
            R.Ok(pw2 == null && rw2 != null && k2.ODrift == k1.ODrift, "DRIFT.ASH53.sameCardSameReason.secondProbe.dedupeNoExtraDrift.zeroExec", "driftΔ=" + (k2.ODrift - k1.ODrift));
            R.Ok(rwAfter == null && pw == null, "DRIFT.ASH53.restoredTruth.projectsCleanAgain", "rw=" + (rwAfter ?? "null"));
            Kit k3 = Now(); bool ownsAfter = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card); Kit k4 = Now();
            R.Ok(ownsAfter && k4.OHits == k3.OHits && k4.ORuns == k3.ORuns && k4.ODrift == k3.ODrift, "DRIFT.ASH53.restored.ownsAgain.noExtraDrift.noExec", "owns=" + ownsAfter + " " + KD(k3, k4));
        }
        // ② SOR58：truth 行多出固定 damage{2..2 Normal vo0}（运行期 abilityDamage 投影仍空）⇒ 投影拒认；零执行；还原复绿。
        {
            HardReset(); var card = Get(pool, IdDevout); var tc = CardAbilitiesTruth.Find(IdDevout); var orig = tc.abilities[0].logic[0].damage; Kit k0 = Now(); string pw;
            tc.abilities[0].logic[0].damage = new CardAbilitiesTruth.DamageDto { minDamage = 2, maxDamage = 2, damageType = 0, valueOptions = 0 };
            string rw; try { rw = RuleCore.TacticDrawNextRuntimeProbeForTest(card, tc, out pw); } finally { tc.abilities[0].logic[0].damage = orig; }
            Kit k1 = Now(); string pwA; string rwAfter = RuleCore.TacticDrawNextRuntimeProbeScratchForTest(card, tc, out pwA);
            R.Ok(pw == null && rw != null && rw.IndexOf("abilityDamage(0,0)", StringComparison.Ordinal) >= 0 && k1.ODrift - k0.ODrift == 1 && k1.ORuns == k0.ORuns && k1.OHits == k0.OHits && k1.DRows == k0.DRows && KernelSame(k0, k1),
                "DRIFT.SOR58.truthDamageAddedButRuntimeAbilityDamageNull.projectionRejects.ownDrift+1.zeroExec", "rw=" + rw + " " + KD(k0, k1));
            R.Ok(rwAfter == null && pwA == null, "DRIFT.SOR58.restoredTruth.projectsCleanAgain", "rw=" + (rwAfter ?? "null"));
        }
        // ③ c4ff：truth 休眠 buff rangeAttackChange -2→-3（运行期 abilityBuffs 镜像仍 -2）⇒ 投影拒认；只入闸的休眠残键也被运行期镜像核对；零执行；还原复绿。
        {
            HardReset(); var card = Get(pool, IdScryer); var tc = CardAbilitiesTruth.Find(IdScryer); var bf = tc.abilities[0].logic[0].buff; int orig = bf.rangeAttackChange; Kit k0 = Now(); string pw;
            bf.rangeAttackChange = -3;
            string rw; try { rw = RuleCore.TacticDrawNextRuntimeProbeForTest(card, tc, out pw); } finally { bf.rangeAttackChange = orig; }
            Kit k1 = Now(); string pwA; string rwAfter = RuleCore.TacticDrawNextRuntimeProbeScratchForTest(card, tc, out pwA);
            R.Ok(pw == null && rw != null && rw.IndexOf("abilityBuffs", StringComparison.Ordinal) >= 0 && rw.IndexOf("melee/range", StringComparison.Ordinal) >= 0 && k1.ODrift - k0.ODrift == 1 && k1.ORuns == k0.ORuns && k1.OHits == k0.OHits && k1.DRows == k0.DRows && KernelSame(k0, k1),
                "DRIFT.c4ff.dormantBuffTruthMutated(-2to-3).runtimeAbilityBuffsMirrorMismatch.projectionRejects.ownDrift+1.zeroExec", "rw=" + rw + " " + KD(k0, k1));
            R.Ok(rwAfter == null && pwA == null, "DRIFT.c4ff.restoredTruth.projectsCleanAgain", "rw=" + (rwAfter ?? "null"));
        }
        // ④ dcbd：truth abilities[1]（trigger145）logic 破坏加一行 ⇒ 整卡 TriggerAbilityIndices 镜像对不上 ⇒ 投影拒认（兄弟 ability 也入全卡索引审计）；还原复绿。
        {
            HardReset(); var card = Get(pool, IdMaster); var tc = CardAbilitiesTruth.Find(IdMaster); var ab1 = tc.abilities[1]; var origLogic = ab1.logic; Kit k0 = Now(); string pw;
            ab1.logic = new[] { origLogic[0], new CardAbilitiesTruth.LogicDto { chosenAbility = 30, playersAffected = 10 } };
            string rw; try { rw = RuleCore.TacticDrawNextRuntimeProbeForTest(card, tc, out pw); } finally { ab1.logic = origLogic; }
            Kit k1 = Now(); string pwA; string rwAfter = RuleCore.TacticDrawNextRuntimeProbeScratchForTest(card, tc, out pwA);
            R.Ok(pw == null && rw != null && rw.IndexOf("TriggerAbilityIndices", StringComparison.Ordinal) >= 0 && k1.ODrift - k0.ODrift == 1 && k1.ORuns == k0.ORuns && k1.OHits == k0.OHits && k1.DRows == k0.DRows && KernelSame(k0, k1),
                "DRIFT.dcbd.siblingAbility145TruthMutated.wholeCardTriggerAbilityIndicesMismatch.projectionRejects.ownDrift+1.zeroExec", "rw=" + rw + " " + KD(k0, k1));
            R.Ok(rwAfter == null && pwA == null, "DRIFT.dcbd.restoredTruth.projectsCleanAgain", "rw=" + (rwAfter ?? "null"));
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
        finally { HardReset(); }
        R.Finish();
    }
}
