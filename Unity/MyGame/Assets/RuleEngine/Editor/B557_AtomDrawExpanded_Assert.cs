// B557_AtomDrawExpanded_Assert.cs — 会话512 · 线 draw2 · 原子引擎 v24 线 A 抽牌扩容：LineA.DrawExpanded（ca0 drawCard · 牌库顶固定 N 张 Self/Enemy/Both · ta65 己方牌库定向抽）
//
// 测的是 StructuredAbility_AtomComposer_LineA_DrawExpanded.cs + V24_LineA 槽两行注册 + AtomComposer.Reset 一行独立计数清零（不改旧 LineA.Draw/旧断言/truth/Resources）。
//   DATA ：全池 v23 自然认领仍恰 20 卡（Δ0，逐 Id 硬钉）；live truth 58 条未开工 tactic trigger0 ca0 行逐行过新解码器：Accepted 24 / Rejected 32 / NotMine 2（旧 LineA.Draw 自有形）。
//   TOP  ：牌库顶固定 N 张（fm>0?fm:1）Self / Enemy / Both 顺序；正例含 13 条 live truth 行真执行读数；手牌上限溢出进墓/牌库空疲劳/牌库短于 N 疲劳缺格/疲劳致死 ctx.IsOver 截断/随机游标不动。
//   TUTOR：ta65 inDeckFiltered 己方牌库定向抽：includeMinions/includeSpells/keywordFilter 过滤、顶→底序、maxTargets 裁剪（候选≤上限不掷骰；超过时无放回 GetRandomInt 并核对游标）、无合格牌不抽不疲劳、fm 不参与指定牌张数、满手进墓。
//   NEG  ：合成 DTO 逐格突变（ca/ta/归属/倍率/概率/在场闸/休眠兄弟块/筛选格/选择窗/裁剪法）⇒ NotMine 或 Rejected；旧封闭形交旧 handler（新计数 0）；旧 v23 EC37 真执行回归、新独立计数保持 0、内核九计数口径不动。
// 仅 Editor/ownerprobe L1 离屏实现级自测；不是 Unity 权威、不是原版动态对拍、不是批验收；不改 truth/台账/手册/旧断言。
using System;
using System.Collections.Generic;
using System.Text;
using RuleEngine;

public static class B557_AtomDrawExpanded_Assert
{
    const string Tag = "B557DRAWX";
    const int SeedBase = 552000;
    // 会话512 最小原位适配（Wave4 合并世界实测）：v23 自然认领 20→23 卡（+9c3562ff…[LineA.SummonFixed]、+SAU46[SummonFixed×2/VfxOnly]、+e59ac9e4…[SummonFixed×2]，均来自 summonbuff 线；本 draw2 线 Δ0 不新增整卡）。
    // 会话513 最小原位适配（s512 三线合并实测）：全池 v23 自然认领 23→50 卡（新增 27 张见 B520 注释；本 draw2 线 Δ0 不新增）。
    // 会话514 最小原位适配（最终合并实测，damage2b 卡闸只收单 ability 整卡后）：全池自然认领 50→55 卡（+SAU56/GOF99/ASH36/7c45a641…/UM62，见 B520 注释；8901e35c… 多 ability 让路旧路不在集内）；原 50 卡逐字不变。UM62 由 costchange 新帧整卡认领且其 row1 正是本原子 LineA.DrawExpanded（kinds=TacticCostChange.BuffEffectCost/LineA.DrawExpanded，零新 draw2 claim 代码），新增 7c45a641…/ASH36 的 Recall 不计入本原子；本 draw2 线自有计数 Δ0 不变。
    static readonly string[] ClaimedIdsSorted = { "24fcaf45556573549b922c06cad3aa2c", "27a4b748a7bf358499f038aa09895ead", "3e99603a7b7b2c54c8f1ad40250ee2ae", "453b0e8f88e094a17866a6979f389ef5", "461354d98aa5e3142afa4eb4922e5456", "468db99b4b10d0745bab346df37d3fb2", "508002f5d7ee54f4686aefa2e6adce41", "55b8e3d2040f86d4190ffb1a91abb5ed", "708c0306e73fd494eb0f718ddaeea48a", "760bd3afde513774d96d6492f995fd37", "7c45a641ec845994097d185af58715f6", "8425b809e9e64e24f9035f709f5aaee4", "9c3562ffa183ede41b1626d9c9dc1e2f", "9e0eecf8cb9a8df49bf18cc5d9051109", "9f4e1b7ea9f00da458c6a859a4e958c8", "9f75a6fe11922eb409ffbad4ecdeb405", "AM39", "AM47", "ASH36", "ASH39", "ASH49", "ASH50", "ASH53", "BL44", "BL52", "DA41", "DA58", "DA59", "EC37", "EC40", "GOF30", "GOF32", "GOF35", "GOF36", "GOF44", "GOF53", "GOF99", "GSC40", "GSC59", "SAU41", "SAU43", "SAU46", "SAU49", "SAU56", "SAU58", "SOR46", "SOR52", "SOR58", "SOR60", "SOR61", "SOR75", "TAU45", "TL43", "TL45", "TL46", "UM34", "UM37", "UM39", "UM42", "UM54", "UM62", "a84a5b49f0ca9144585058db6987c2a0", "b14d1db2b0730d649b3bec35af100363", "b3dce3f10cc118541910156ec8da1d9b", "c4ff279078605aa42942c8dd16b77147", "cbc9d98e39cc7fb4fa6f94c7e69bda18", "cc11838649ff68a40b7d5d2b9fccd2bc", "d3e99cb18b8cbba4081486f57f510f75", "dcbd28525888ce54aaa93a47ba4de1e6", "e3b5735d801fcbd49aa8d3975a5b0c31", "e3d67d86f73f7564eb0bf886ec848af6", "e59ac9e46f4ea804784e954c3b820e77", "e874c2bd84895e64694daa44bd5fd5c2", "ef596edae1828bd46bfc4348535a3acc", "f45dd53721b645b4ab45d334edb986af", "f8260229254a09746af6d9ff7a9b0b54" };
    // 会话514 最小原位适配：UM62(Battlefield Supremacy) 现由 costchange 新帧整卡正当认领（kinds=TacticCostChange.BuffEffectCost/LineA.DrawExpanded；入实测 56 集，正例见 B561），移出本待办负向名单 ⇒ 原 47 张余 46 张，均仍无一被自然整卡认领（PendingRowKeys 行级探针另计不动）。
    static readonly string[] PendingIds = { "09bcb1b3b8794c4429d82d4b2e68fa1f", "ASH41", "AM54", "1ff4815a506d2f34e94ec2f50900d352", "AM43", "AM58", "BL55", "BL51", "BL48", "DA56", "DA49", "b3364cdc54882b04e8a931e86700ac23", "DA44", "EC54", "EC45", "GSC50", "GSC51", "GSC74", "SAU75", "SAU74", "GOF102", "20d0f4451f16fc441836a02f99bf77da", "GOF34", "GOF39", "SOR49", "SW57", "SW44", "SW51", "SW47", "TAU57", "TAU47", "TAU48", "TL47", "TL52", "UM63", "315d9f293e4f56d4f813584b43f0511c", "UM45", "d94f91051ecfe014f97577ff573571aa", "UM61" };
    static readonly string[] PendingRowKeys = { "09bcb1b3b8794c4429d82d4b2e68fa1f|0|1", "ASH53|0|0", "ASH41|0|0", "AM54|0|0", "1ff4815a506d2f34e94ec2f50900d352|1|0", "AM47|0|1", "AM43|1|0", "AM58|0|0", "BL55|0|0", "BL55|1|0", "BL55|2|0", "BL55|3|0", "BL51|0|0", "BL48|0|1", "3e99603a7b7b2c54c8f1ad40250ee2ae|0|0", "DA56|0|0", "DA56|1|0", "DA56|2|0", "DA49|0|0", "b3364cdc54882b04e8a931e86700ac23|0|1", "DA44|1|0", "EC54|1|0", "EC45|0|0", "GSC50|0|1", "GSC51|0|1", "GSC74|0|0", "SAU75|0|0", "SAU74|0|0", "SAU58|0|1", "GOF102|0|0", "20d0f4451f16fc441836a02f99bf77da|0|0", "GOF34|0|0", "GOF39|0|0", "SOR58|0|0", "SOR49|0|0", "SW57|0|0", "SW57|1|0", "SW57|2|0", "SW57|3|0", "SW57|4|0", "SW57|5|0", "SW44|0|1", "b3dce3f10cc118541910156ec8da1d9b|0|0", "SW51|0|0", "SW47|1|0", "TAU57|1|0", "TAU47|0|0", "TAU48|0|0", "TL47|0|2", "TL52|0|0", "UM62|0|1", "UM63|0|0", "315d9f293e4f56d4f813584b43f0511c|1|0", "UM45|0|0", "dcbd28525888ce54aaa93a47ba4de1e6|0|0", "c4ff279078605aa42942c8dd16b77147|0|0", "d94f91051ecfe014f97577ff573571aa|0|0", "UM61|0|1" };

    static List<CardDef> _pool;
    static CardDef _caster;
    static UnitState _chosen;

    // ── 计数（v23 九计数 + 本原子独立三计数；全只读 ForTest）────────────────────────────────────────────
    static int Runs { get { return RuleCore.StructuredAtomRowComposerRunsForTest; } }
    static int Steps { get { return RuleCore.StructuredAtomRowComposerStepsForTest; } }
    static int Hits { get { return RuleCore.StructuredAtomRowComposerHitsForTest; } }
    static int Declined { get { return RuleCore.StructuredAtomRowComposerDeclinedForTest; } }
    static int Drift { get { return RuleCore.StructuredAtomRowComposerDriftForTest; } }
    static int XRows { get { return RuleCore.StructuredAtomRowComposerDrawExpandedRowsForTest; } }
    static int XTop { get { return RuleCore.StructuredAtomRowComposerDrawExpandedTopDrawsForTest; } }
    static int XTutor { get { return RuleCore.StructuredAtomRowComposerDrawExpandedTutorDrawsForTest; } }
    sealed class Kit { public int Runs, Steps, Hits, Declined, Drift, OldExec, OldApplied, XRows, XTop, XTutor; }
    static Kit Now()
    {
        return new Kit { Runs = Runs, Steps = Steps, Hits = Hits, Declined = Declined, Drift = Drift, OldExec = RuleCore.StructuredAtomExecutionsForTest, OldApplied = RuleCore.StructuredAtomAppliedForTest, XRows = XRows, XTop = XTop, XTutor = XTutor };
    }
    static bool KernelSame(Kit b, Kit a) { return a.Runs == b.Runs && a.Steps == b.Steps && a.Hits == b.Hits && a.Declined == b.Declined && a.Drift == b.Drift && a.OldExec == b.OldExec && a.OldApplied == b.OldApplied; }
    static bool XDelta(Kit b, Kit a, int rows, int top, int tutor) { return a.XRows - b.XRows == rows && a.XTop - b.XTop == top && a.XTutor - b.XTutor == tutor; }
    static bool KernelZero(Kit a) { return a.Runs == 0 && a.Steps == 0 && a.Hits == 0 && a.Declined == 0 && a.Drift == 0 && a.OldExec == 0 && a.OldApplied == 0; }
    // 会话513 最小原位适配：全池 Owns 扫描的已知边界 Drift=2（3a52026b… Cadian Honour / GOF38 Proper Killy 形状可解但运行期投影不符各1，owns=false 零执行），其余一切计数全零。
    static bool KnownBoundaryDrift2Only(Kit a) { return a.Runs == 0 && a.Steps == 0 && a.Hits == 0 && a.Declined == 0 && a.Drift == 2 && a.OldExec == 0 && a.OldApplied == 0 && a.XRows == 0 && a.XTop == 0 && a.XTutor == 0; }
    static string KD(Kit b, Kit a) { return "d[runs=" + (a.Runs - b.Runs) + " steps=" + (a.Steps - b.Steps) + " hits=" + (a.Hits - b.Hits) + " decl=" + (a.Declined - b.Declined) + " drift=" + (a.Drift - b.Drift) + " oldExec=" + (a.OldExec - b.OldExec) + " xRows=" + (a.XRows - b.XRows) + " xTop=" + (a.XTop - b.XTop) + " xTutor=" + (a.XTutor - b.XTutor) + "]"; }
    static void ResetMine() { RuleCore.ResetStructuredAtomRowComposerForTest(); RuleCore.ResetStructuredAtomForTest(); }

    // ── 夹具 ─────────────────────────────────────────────────────────────────────────────────────────
    static CardDef Get(string id) { if (_pool == null) return null; for (int i = 0; i < _pool.Count; i++) if (_pool[i] != null && _pool[i].Id == id) return _pool[i]; return null; }
    static CardDef Hero(string id) { return new CardDef(id, id, "hero", "", null, "Test", 0, 0, 30, 0, null, subtype: "Warlord"); }
    static CardDef Unit(string id, int kw) { var c = new CardDef(id, id, "unit", "", "common", "Test", 1, 1, 1, 0, null, subtype: "Infantry"); c.AttachKeywordId(kw); return c; }
    static CardDef Tactic(string id) { var c = new CardDef(id, id, "tactic", "", "common", "Test", 1, 0, 0, 0); return c; }
    static BattleContext Ctx(int seed)
    {
        var ctx = RuleCore.NewBattle(new List<CardDef> { Hero("B552_HERO0") }, new List<CardDef> { Hero("B552_HERO1") }, seed: seed, shuffle: false, cardPool: _pool);
        RuleCore.PumpActionQueues(ctx);
        for (int p = 0; p < 2; p++) { ctx.Players[p].Hand.Clear(); ctx.Players[p].Deck.Clear(); ctx.Players[p].Discard.Clear(); ctx.Players[p].Energy = 20; ctx.Players[p].MaxEnergy = 20; }
        ctx.Active = 0;
        return ctx;
    }
    static void DeckBottomToTop(BattleContext ctx, int side, params CardDef[] bottomToTop)
    {
        for (int i = 0; i < bottomToTop.Length; i++) ctx.Players[side].Deck.Add(ctx.NewInstance(bottomToTop[i]));
    }
    static void DeckUnits(BattleContext ctx, int side, int n)
    {
        for (int i = 0; i < n; i++) ctx.Players[side].Deck.Add(ctx.NewInstance(Unit("B552_D" + side + "_" + i, 5)));
    }
    static string Names(List<CardInstance> zone)
    {
        if (zone == null) return "null"; var sb = new StringBuilder();
        for (int i = 0; i < zone.Count; i++) { if (i > 0) sb.Append(','); sb.Append(zone[i] != null && zone[i].Card != null ? zone[i].Card.Id : "?"); }
        return sb.ToString();
    }
    static string TopDownIds(BattleContext ctx, int side)
    {
        var sb = new StringBuilder(); var d = ctx.Players[side].Deck;
        for (int i = d.Count - 1; i >= 0; i--) { if (sb.Length > 0) sb.Append(','); sb.Append(d[i] != null && d[i].Card != null ? d[i].Card.Id : "?"); }
        return sb.ToString();
    }
    static UnitState Place(BattleContext ctx, int p, int slot, CardDef card)
    {
        if (ctx == null || card == null || !BoardSpec.IsValid(slot) || slot == BoardSpec.WarlordSlot || ctx.Players[p].Board[slot] != null) return null;
        var u = new UnitState(ctx.NewInstance(card), false) { Exhausted = false };
        u.DeployedTurn = ctx.Turn; u.PlayOrder = ctx.TakePlayOrder(); u.SetOwnerSeat(p); ctx.Players[p].Board[slot] = u; return u;
    }
    static int LogIdx(BattleContext ctx, int from, string needle) { for (int i = Math.Max(0, from); i < ctx.Events.Count; i++) { string s = ctx.Events[i]; if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) return i; } return -1; }

    // ── 合成 DTO（不改 truth）────────────────────────────────────────────────────────────────────────
    static CardAbilitiesTruth.CriteriaDto TutorCrit(int maxT, int minions, int spells, int kw)
    {
        return new CardAbilitiesTruth.CriteriaDto { targetsAffected = 65, friendlyUnits = 1, includeMinions = minions, includeSpells = spells, keywordFilter = kw, maxTargets = maxT };
    }
    static CardAbilitiesTruth.LogicDto TopLg(int pa, int fm, CardAbilitiesTruth.CriteriaDto tc = null)
    {
        return new CardAbilitiesTruth.LogicDto { chosenAbility = 0, playersAffected = pa, furtherMultiplier = fm, targetCriteria = tc };
    }
    static CardAbilitiesTruth.LogicDto TutorLg(int pa, int fm, int maxT, int minions, int spells, int kw)
    {
        return new CardAbilitiesTruth.LogicDto { chosenAbility = 0, playersAffected = pa, furtherMultiplier = fm, targetCriteria = TutorCrit(maxT, minions, spells, kw) };
    }
    static string Dec(CardAbilitiesTruth.LogicDto lg, out string why) { return RuleCore.StructuredAtomRowComposerDrawExpandedDecodeForTest(lg, out why); }
    static bool Acc(string dec, string why, params string[] needles)
    {
        if (dec == null || !dec.StartsWith("Accepted|", StringComparison.Ordinal)) return false;
        for (int i = 0; i < needles.Length; i++) if (dec.IndexOf(needles[i], StringComparison.Ordinal) < 0) return false;
        return true;
    }
    static bool Rej(string dec, string why, string needle) { return dec == "Rejected" && why != null && (needle == null || why.IndexOf(needle, StringComparison.Ordinal) >= 0); }
    static bool Nm(string dec, string why) { return dec == "NotMine"; }
    static int ExecSynth(BattleContext ctx, int owner, CardAbilitiesTruth.LogicDto lg, out string why) { return RuleCore.StructuredAtomRowComposerDrawExpandedExecuteSyntheticForTest(ctx, owner, _caster, lg, out why); }
    static int ExecTruth(BattleContext ctx, int owner, CardDef card, int ab, int lg, out string why) { return RuleCore.StructuredAtomRowComposerDrawExpandedExecuteTruthRowForTest(ctx, owner, card, ab, lg, out why); }
    static CardAbilitiesTruth.LogicDto TruthLg(string id, int ab, int lg)
    {
        var tc = CardAbilitiesTruth.Find(id);
        return tc != null && tc.abilities != null && ab >= 0 && ab < tc.abilities.Length && tc.abilities[ab] != null && tc.abilities[ab].logic != null && lg >= 0 && lg < tc.abilities[ab].logic.Length ? tc.abilities[ab].logic[lg] : null;
    }
    static CardAbilitiesTruth.CardDto Truth(string id) { return CardAbilitiesTruth.Find(id); }
    static string TruthDec(string id, int ab, int lg, out string why)
    {
        why = null; var d = TruthLg(id, ab, lg); if (d == null) { why = "truth row missing " + id + "(" + ab + "," + lg + ")"; return "Missing"; }
        return Dec(d, out why);
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    //  DATA
    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    struct RowT { public string Id; public int Ab, Lg, Count; public string Mode; public RowT(string id, int ab, int lg, string mode, int count) { Id = id; Ab = ab; Lg = lg; Mode = mode; Count = count; } }
    static readonly RowT[] AcceptedTruth = new RowT[]
    {
        new RowT("ASH53", 0, 0, "top", 5), new RowT("AM54", 0, 0, "top", 3), new RowT("BL51", 0, 0, "top", 2), new RowT("3e99603a7b7b2c54c8f1ad40250ee2ae", 0, 0, "top", 3),
        new RowT("DA49", 0, 0, "top", 2), new RowT("DA44", 1, 0, "top", 1), new RowT("EC45", 0, 0, "top", 2), new RowT("SAU75", 0, 0, "top", 2),
        new RowT("SOR49", 0, 0, "top", 3), new RowT("SW51", 0, 0, "top", 2), new RowT("TL52", 0, 0, "top", 2), new RowT("UM45", 0, 0, "top", 3), new RowT("UM61", 0, 1, "top", 1),
        new RowT("AM47", 0, 1, "tutor", 0), new RowT("AM58", 0, 0, "tutor", 0), new RowT("DA56", 0, 0, "tutor", 0), new RowT("DA56", 1, 0, "tutor", 0), new RowT("DA56", 2, 0, "tutor", 0),
        new RowT("GOF102", 0, 0, "tutor", 0), new RowT("GOF39", 0, 0, "tutor", 0), new RowT("SOR58", 0, 0, "tutor", 0), new RowT("b3dce3f10cc118541910156ec8da1d9b", 0, 0, "tutor", 0),
        new RowT("TAU47", 0, 0, "tutor", 0), new RowT("UM62", 0, 1, "tutor", 0),
    };
    static readonly string[][] RejectedTruth = new string[][]
    {
        new[]{"09bcb1b3b8794c4429d82d4b2e68fa1f","0","1","同行 damage"}, new[]{"1ff4815a506d2f34e94ec2f50900d352","1","0","同行 damage"}, new[]{"AM43","1","0","同行 buff"},
        new[]{"BL55","0","0","summon"}, new[]{"BL55","1","0","summon"}, new[]{"BL55","2","0","summon"}, new[]{"BL55","3","0","summon"},
        new[]{"BL48","0","1","multiplier"}, new[]{"b3364cdc54882b04e8a931e86700ac23","0","1","manaBuff"}, new[]{"EC54","1","0","同行 buff"},
        new[]{"GSC51","0","1","同行 buff"}, new[]{"SAU58","0","1","同行 buff"}, new[]{"ASH41","0","0","selectFromChooseResolution"}, new[]{"GSC74","0","0","selectFromChooseResolution"},
        new[]{"SAU74","0","0","selectFromChooseResolution"}, new[]{"TAU48","0","0","selectFromChooseResolution"}, new[]{"UM63","0","0","selectFromChooseResolution"},
        new[]{"20d0f4451f16fc441836a02f99bf77da","0","0","同行 damage"}, new[]{"GOF34","0","0","handBuff"}, new[]{"SW57","0","0","summon"}, new[]{"SW57","1","0","summon"}, new[]{"SW57","2","0","summon"},
        new[]{"SW57","3","0","summon"}, new[]{"SW57","4","0","summon"}, new[]{"SW57","5","0","summon"}, new[]{"SW44","0","1","同行 buff"}, new[]{"SW47","1","0","同行 buff"}, new[]{"TAU57","1","0","同行 buff"},
        new[]{"TL47","0","2","同行 buff"}, new[]{"315d9f293e4f56d4f813584b43f0511c","1","0","同行 damage"}, new[]{"c4ff279078605aa42942c8dd16b77147","0","0","同行 damage"}, new[]{"d94f91051ecfe014f97577ff573571aa","0","0","同行 damage"},
    };
    static readonly string[][] OldOwnedTruth = new string[][] { new[] { "GSC50", "0", "1" }, new[] { "dcbd28525888ce54aaa93a47ba4de1e6", "0", "0" } };

    static void SectionData(OwnerAssertReporter R)
    {
        ResetMine();
        var kit0 = Now();
        var owned = new List<string>();
        for (int i = 0; i < _pool.Count; i++) if (_pool[i] != null && RuleCore.StructuredAtomOwnsRowComposerTacticForTest(_pool[i])) owned.Add(_pool[i].Id);
        owned.Sort(StringComparer.Ordinal);
        R.Ok(owned.Count == 76 && string.Join(",", owned.ToArray()) == string.Join(",", ClaimedIdsSorted), "data.fullPool.v23ClaimSetExactAfterS515Merges58.draw2Delta0", "n=" + owned.Count + " ids=" + string.Join(",", owned.ToArray()));
        var kit1 = Now();
        R.Ok(KnownBoundaryDrift2Only(kit1) && XDelta(kit0, kit1, 0, 0, 0), "data.fullPoolScan.onlyKnownBoundaryDrift2.newCountersZero", KD(kit0, kit1));
        R.Ok(RuleCore.StructuredAtomRowComposerDriftForTest == 2, "data.fullPoolScan.knownBoundaryDrift2", "drift=" + RuleCore.StructuredAtomRowComposerDriftForTest);
        // 本线原 48 张待办卡：会话513 起 AM47 已由 healmana 的 TacticUtility.ResetDuty/LineA.DrawExpanded 正当整卡认领；会话514 起 UM62 由 costchange 帧整卡认领且其 row1 走本原子 LineA.DrawExpanded，一并移出待办负向名单；余 46 张无一被任何自然整卡认领（本 draw2 线自有 Δ0；逐卡根因见报告）。
        int pendOwned = 0; var pendOwnedIds = new List<string>();
        for (int i = 0; i < PendingIds.Length; i++) { var c = Get(PendingIds[i]); if (c != null && RuleCore.StructuredAtomOwnsRowComposerTacticForTest(c)) { pendOwned++; pendOwnedIds.Add(PendingIds[i]); } }
        R.Ok(pendOwned == 0, "data.pending46AfterAM47AndUM62Claimed.noneWholeCardClaimed.delta0", "owned=" + pendOwned + " " + string.Join(",", pendOwnedIds.ToArray()));
        // live truth 58 条未开工 tactic trigger0 ca0 行逐行解码
        int acc = 0, rej = 0, nm = 0;
        for (int i = 0; i < PendingRowKeys.Length; i++)
        {
            var parts = PendingRowKeys[i].Split('|'); int a = int.Parse(parts[1]), l = int.Parse(parts[2]);
            var t = Truth(parts[0]); var lgP = t != null && t.abilities != null && a < t.abilities.Length && t.abilities[a].logic != null && l < t.abilities[a].logic.Length ? t.abilities[a].logic[l] : null;
            if (lgP == null || lgP.chosenAbility != 0) { R.Ok(false, "data.pendingRowMissing." + PendingRowKeys[i], "missing"); continue; }
            string why; string d = Dec(lgP, out why);
            if (d.StartsWith("Accepted|", StringComparison.Ordinal)) acc++; else if (d == "Rejected") rej++; else if (d == "NotMine") nm++; else R.Ok(false, "data.unexpectedDecode." + PendingRowKeys[i], d + " why=" + why);
        }
        R.Ok(PendingRowKeys.Length == 58 && acc == 24 && rej == 32 && nm == 2 && acc + rej + nm == 58, "data.liveTruth58.decodePartition", "rows=" + PendingRowKeys.Length + " accepted=" + acc + " rejected=" + rej + " notmine=" + nm);
        R.Ok(RuleCore.StructuredAtomRowComposerDrawExpandedRowsForTest == 0 && XRows == 0 && XTop == 0 && XTutor == 0, "data.decodeOnly.noExecutionCounters.noRng", "xRows=" + XRows + " xTop=" + XTop + " xTutor=" + XTutor + " rndIdx=" + Now());
        // 24 条 Accepted 真行：逐行 mode/count 精确
        for (int i = 0; i < AcceptedTruth.Length; i++)
        {
            var e = AcceptedTruth[i]; string why; string d = TruthDec(e.Id, e.Ab, e.Lg, out why);
            bool ok = Acc(d, why, "mode=" + e.Mode + ";", "count=" + e.Count + ";");
            R.Ok(ok, "data.truthAccepted." + e.Id + "." + e.Ab + "." + e.Lg + "." + e.Mode + "." + e.Count, d + (why != null ? " why=" + why : ""));
        }
        // 32 条 Rejected 真行：逐行原因关键词
        for (int i = 0; i < RejectedTruth.Length; i++)
        {
            var e = RejectedTruth[i]; string why; string d = TruthDec(e[0], int.Parse(e[1]), int.Parse(e[2]), out why);
            R.Ok(Rej(d, why, e[3]), "data.truthRejected." + e[0] + "." + e[1] + "." + e[2] + "." + e[3], d + " :: " + why);
        }
        // 2 条旧 LineA.Draw 自有纯抽牌行：新 handler 让路 NotMine
        for (int i = 0; i < OldOwnedTruth.Length; i++)
        {
            var e = OldOwnedTruth[i]; string why; string d = TruthDec(e[0], int.Parse(e[1]), int.Parse(e[2]), out why);
            R.Ok(Nm(d, why), "data.oldPureDrawRow.newHandlerNotMine." + e[0], d + " :: " + (why ?? ""));
        }
        string w; R.Ok(Nm(Dec(null, out w), w), "data.nullLogic.notMine", w ?? "");
        // 旧 v23 卡 EC37 仍由旧 LineA.Draw 携带；旧 owner UM36 表仍在
        var ec37 = Get("EC37"); var snap = RuleCore.StructuredAtomRowComposerSnapshotForTest(ec37);
        R.Ok(snap != null && snap.Length == 1 && snap[0].StepKinds != null && string.Join("/", snap[0].StepKinds) == "LineA.FixedDamage/LineA.Draw", "data.regress.EC37.v23StillOwns.oldKindsUnchanged", snap != null && snap.Length == 1 ? string.Join("/", snap[0].StepKinds) : "none");
        string ew; string ed = TruthDec("EC37", 0, 1, out ew);
        R.Ok(Nm(ed, ew), "data.regress.EC37.drawRow.delegatedToOldHandler", ed);
        var um36 = Get("UM36");
        R.Ok(um36 != null && RuleCore.StructuredDrawDeckOwnsTacticForTest(um36), "data.regress.UM36.oldDrawDeckOwnerTableIntact", "UM36=" + (um36 != null));
        R.Ok(KnownBoundaryDrift2Only(Now()), "data.decodeAndScan.noNewCountersNoNewOwnCounters.onlyKnownBoundaryDrift2Kernel", KD(kit0, Now()));
        // Reset 联动
        R.Ok(RuleCore.StructuredAtomRowComposerDrawExpandedRowsForTest == 0, "data.resetCounters.hookPresent", "xRows=" + XRows);
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    //  TOP：牌库顶固定 N 张（fm>0?fm:1）Self / Enemy / Both + 边界
    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    static void TopSelfCase(OwnerAssertReporter R, int seed, int fm, int expectCount, string name)
    {
        ResetMine(); var ctx = Ctx(seed); DeckUnits(ctx, 0, 8); int rng0 = ctx.RandomNumbersIndex; var k0 = Now(); string why;
        int fired = ExecSynth(ctx, 0, TopLg(10, fm), out why); var k1 = Now();
        bool ok = why == null && fired == expectCount && ctx.Players[0].Hand.Count == expectCount && ctx.Players[0].Deck.Count == 8 - expectCount
            && ctx.RandomNumbersIndex == rng0 && Names(ctx.Players[0].Hand) == TopList(0, 8, expectCount) && ctx.Players[1].Hand.Count == 0 && ctx.Players[1].Deck.Count == 0;
        R.Ok(ok, "top.self." + name, "fm=" + fm + " fired=" + fired + " hand=" + Names(ctx.Players[0].Hand) + " deck=" + ctx.Players[0].Deck.Count + " rnd=" + rng0 + "→" + ctx.RandomNumbersIndex + " why=" + why);
        R.Ok(XDelta(k0, k1, 1, expectCount, 0) && KernelSame(k0, k1), "top.self." + name + ".counters", KD(k0, k1));
        R.Ok(KernelZero(k0) && k0.Runs == 0, "top.self." + name + ".directHook.kernelUntouched", KD(k0, k1));
    }
    static string TopList(int side, int deckN, int take)
    {
        var sb = new StringBuilder();
        for (int i = 0; i < take; i++) { if (i > 0) sb.Append(','); sb.Append("B552_D" + side + "_" + (deckN - 1 - i)); }
        return sb.ToString();
    }
    static void SectionTop(OwnerAssertReporter R)
    {
        TopSelfCase(R, SeedBase + 1, 2, 2, "fm2.draw2TopDown");
        TopSelfCase(R, SeedBase + 2, 3, 3, "fm3.draw3TopDown");
        TopSelfCase(R, SeedBase + 3, 5, 5, "fm5.draw5TopDown");
        TopSelfCase(R, SeedBase + 4, 1, 1, "fm1.oneCard");
        // Both（pa=0）：先施放方后另一方，各 fm 张；RNG 不动
        {
            ResetMine(); var ctx = Ctx(SeedBase + 10); DeckBottomToTop(ctx, 0, Unit("A0", 5), Unit("A1", 5), Unit("A2", 5), Unit("A3", 5), Unit("A4", 5)); DeckBottomToTop(ctx, 1, Unit("B0", 5), Unit("B1", 5), Unit("B2", 5), Unit("B3", 5));
            int rng0 = ctx.RandomNumbersIndex; var k0 = Now(); string why;
            int fired = ExecSynth(ctx, 0, TopLg(0, 2), out why); var k1 = Now();
            bool ok = why == null && fired == 4 && Names(ctx.Players[0].Hand) == "A4,A3" && Names(ctx.Players[1].Hand) == "B3,B2" && ctx.Players[0].Deck.Count == 3 && ctx.Players[1].Deck.Count == 2 && ctx.RandomNumbersIndex == rng0;
            R.Ok(ok, "top.both.pa0.fm2.eachSide2.selfThenEnemy", "fired=" + fired + " h0=" + Names(ctx.Players[0].Hand) + " h1=" + Names(ctx.Players[1].Hand) + " why=" + why);
            R.Ok(XDelta(k0, k1, 1, 4, 0) && KernelSame(k0, k1), "top.both.fm2.counters", KD(k0, k1));
        }
        // Both fm=0（新形：旧 handler 只收 pa=10）⇒ 每侧固定 1 张
        {
            ResetMine(); var ctx = Ctx(SeedBase + 11); DeckBottomToTop(ctx, 0, Unit("A0", 5), Unit("A1", 5)); DeckBottomToTop(ctx, 1, Unit("B0", 5), Unit("B1", 5));
            int rng0 = ctx.RandomNumbersIndex; string why;
            int fired = ExecSynth(ctx, 0, TopLg(0, 0), out why);
            R.Ok(why == null && fired == 2 && Names(ctx.Players[0].Hand) == "A1" && Names(ctx.Players[1].Hand) == "B1" && ctx.RandomNumbersIndex == rng0, "top.both.pa0.fm0.eachSide1", "fired=" + fired + " h0=" + Names(ctx.Players[0].Hand) + " h1=" + Names(ctx.Players[1].Hand) + " why=" + why);
        }
        // Enemy（pa=20）：只另一方抽，施放方不动；owner=1 时对称
        {
            ResetMine(); var ctx = Ctx(SeedBase + 12); DeckBottomToTop(ctx, 0, Unit("A0", 5), Unit("A1", 5), Unit("A2", 5)); DeckBottomToTop(ctx, 1, Unit("B0", 5), Unit("B1", 5), Unit("B2", 5));
            int rng0 = ctx.RandomNumbersIndex; var k0 = Now(); string why;
            int fired = ExecSynth(ctx, 0, TopLg(20, 2), out why); var k1 = Now();
            R.Ok(why == null && fired == 2 && ctx.Players[0].Hand.Count == 0 && ctx.Players[0].Deck.Count == 3 && Names(ctx.Players[1].Hand) == "B2,B1" && ctx.RandomNumbersIndex == rng0, "top.enemy.pa20.owner0.enemyDraws2.ownerUntouched", "fired=" + fired + " h0=" + Names(ctx.Players[0].Hand) + " h1=" + Names(ctx.Players[1].Hand) + " why=" + why);
            R.Ok(XDelta(k0, k1, 1, 2, 0) && KernelSame(k0, k1), "top.enemy.counters", KD(k0, k1));
            ResetMine(); var ctx2 = Ctx(SeedBase + 13); DeckUnits(ctx2, 0, 3); DeckUnits(ctx2, 1, 3);
            fired = ExecSynth(ctx2, 1, TopLg(20, 1), out why);
            R.Ok(why == null && fired == 1 && ctx2.Players[0].Hand.Count == 1 && ctx2.Players[1].Hand.Count == 0 && Names(ctx2.Players[0].Hand) == "B552_D0_2", "top.enemy.pa20.owner1.drawsSeat0", "fired=" + fired + " h0=" + Names(ctx2.Players[0].Hand) + " h1=" + Names(ctx2.Players[1].Hand) + " why=" + why);
        }
        // ta==any 带残格（旧适配器不认）：仍按牌库顶抽；残格不筛牌、不掷骰
        {
            ResetMine(); var ctx = Ctx(SeedBase + 14); DeckUnits(ctx, 0, 5); int rng0 = ctx.RandomNumbersIndex; string why;
            var tc = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 0, friendlyUnits = 1, includeMinions = 1, conditionsFilter = 221 };
            int fired = ExecSynth(ctx, 0, TopLg(10, 2, tc), out why);
            R.Ok(why == null && fired == 2 && Names(ctx.Players[0].Hand) == "B552_D0_4,B552_D0_3" && ctx.RandomNumbersIndex == rng0, "top.anyResidualFilters.ta0.stillPlainTopDraw.notFiltered", "fired=" + fired + " hand=" + Names(ctx.Players[0].Hand) + " why=" + why);
        }
        // 手牌上限：满手溢出进弃牌堆，手牌一张不动，牌库照常减少
        {
            ResetMine(); var ctx = Ctx(SeedBase + 20); ctx.Vars.handLimit = 3; DeckBottomToTop(ctx, 0, Unit("H0", 5), Unit("H1", 5), Unit("H2", 5), Unit("H3", 5), Unit("H4", 5));
            ctx.Players[0].Hand.Add(ctx.NewInstance(Unit("PRE0", 5))); ctx.Players[0].Hand.Add(ctx.NewInstance(Unit("PRE1", 5))); int rng0 = ctx.RandomNumbersIndex; int f0 = ctx.Players[0].Fatigue; string why;
            int fired = ExecSynth(ctx, 0, TopLg(10, 3), out why);
            bool ok = why == null && fired == 3 && ctx.Players[0].Hand.Count == 3 && Names(ctx.Players[0].Hand) == "PRE0,PRE1,H4" && Names(ctx.Players[0].Discard) == "H3,H2" && ctx.Players[0].Deck.Count == 2 && ctx.Players[0].Fatigue == f0 && ctx.RandomNumbersIndex == rng0;
            R.Ok(ok, "top.handFull.overflowNewDrawsToDiscard.handUntouched", "fired=" + fired + " hand=" + Names(ctx.Players[0].Hand) + " discard=" + Names(ctx.Players[0].Discard) + " why=" + why);
        }
        // 牌库短于 N：先抽到真牌，再空库疲劳 1、2；手牌 1、疲劳 2、督军 30→27
        {
            ResetMine(); var ctx = Ctx(SeedBase + 21); DeckBottomToTop(ctx, 0, Unit("ONLY", 5)); int hp0 = ctx.Players[0].Warlord.Health; int f0 = ctx.Players[0].Fatigue; string why;
            int fired = ExecSynth(ctx, 0, TopLg(10, 3), out why);
            bool ok = why == null && fired == 3 && Names(ctx.Players[0].Hand) == "ONLY" && ctx.Players[0].Deck.Count == 0 && ctx.Players[0].Fatigue == f0 + 2 && ctx.Players[0].Warlord.Health == hp0 - ((f0 + 1) + (f0 + 2));
            R.Ok(ok, "top.deckShorterThanN.cardThenFatigue12", "fired=" + fired + " hand=" + Names(ctx.Players[0].Hand) + " deck=" + ctx.Players[0].Deck.Count + " fatigue=" + ctx.Players[0].Fatigue + " hp=" + hp0 + "→" + ctx.Players[0].Warlord.Health + " why=" + why);
        }
        // 空牌库：只疲劳，不抽；fm2 ⇒ 疲劳1+2=3 伤害；手牌0
        {
            ResetMine(); var ctx = Ctx(SeedBase + 22); int hp0 = ctx.Players[0].Warlord.Health; int f0 = ctx.Players[0].Fatigue; string why;
            int fired = ExecSynth(ctx, 0, TopLg(10, 2), out why);
            R.Ok(why == null && fired == 2 && ctx.Players[0].Hand.Count == 0 && ctx.Players[0].Deck.Count == 0 && ctx.Players[0].Fatigue == f0 + 2 && ctx.Players[0].Warlord.Health == hp0 - ((f0 + 1) + (f0 + 2)), "top.emptyDeck.fatigue12.noCards", "fired=" + fired + " hand=" + Names(ctx.Players[0].Hand) + " fatigue=" + f0 + "→" + ctx.Players[0].Fatigue + " hp=" + hp0 + "→" + ctx.Players[0].Warlord.Health + " why=" + why);
        }
        // 疲劳致死 ⇒ ctx.IsOver：后续张不再 Draw、不计命中（fm3：只第1张生效；疲劳1 杀 1 血督军）
        {
            ResetMine(); var ctx = Ctx(SeedBase + 23); ctx.Players[0].Warlord.Health = 1; int from = ctx.Events.Count; int f0 = ctx.Players[0].Fatigue; string why;
            int fired = ExecSynth(ctx, 0, TopLg(10, 3), out why);
            bool ok = why == null && fired == 1 && ctx.IsOver && ctx.Players[0].Fatigue == f0 + 1 && ctx.Players[0].Hand.Count == 0 && LogIdx(ctx, from, "ctx.IsOver 已终局，跳过 RuleCore.Draw") >= 0;
            R.Ok(ok, "top.fatigueKills.ctxIsOver.stopsRemainingDraws", "fired=" + fired + " isOver=" + ctx.IsOver + " fatigue=" + ctx.Players[0].Fatigue + " why=" + why);
            var k1 = Now(); R.Ok(XRows == 1 && XTop == 1, "top.fatigueKills.countersOnlyActualDraws", "xRows=" + XRows + " xTop=" + XTop);
        }
        // Both 中施放方疲劳致死：另一方不再抽（已终局）
        {
            ResetMine(); var ctx = Ctx(SeedBase + 24); ctx.Players[0].Warlord.Health = 1; DeckUnits(ctx, 1, 3); string why;
            int fired = ExecSynth(ctx, 0, TopLg(0, 2), out why);
            R.Ok(why == null && fired == 1 && ctx.IsOver && ctx.Players[1].Hand.Count == 0 && ctx.Players[1].Deck.Count == 3, "top.both.selfDiesFirst.enemySideSkipped", "fired=" + fired + " isOver=" + ctx.IsOver + " h1=" + ctx.Players[1].Hand.Count + " why=" + why);
        }
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    //  TOP 真行执行：13 条 Accepted top live truth 行逐行真跑（相同 handler，不经内核 Dispatch）
    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    static void SectionTopTruth(OwnerAssertReporter R)
    {
        for (int i = 0; i < AcceptedTruth.Length; i++)
        {
            var e = AcceptedTruth[i]; if (e.Mode != "top") continue;
            ResetMine(); var ctx = Ctx(SeedBase + 100 + i); DeckUnits(ctx, 0, 10); int rng0 = ctx.RandomNumbersIndex; var k0 = Now(); string why;
            var card = Get(e.Id); if (card == null) { R.Ok(false, "topTruth." + e.Id + ".absentFromPool", e.Id); continue; }
            int fired = ExecTruth(ctx, 0, card, e.Ab, e.Lg, out why); var k1 = Now();
            bool ok = why == null && fired == e.Count && ctx.Players[0].Hand.Count == e.Count && ctx.Players[0].Deck.Count == 10 - e.Count && ctx.RandomNumbersIndex == rng0 && Names(ctx.Players[0].Hand) == TopList(0, 10, e.Count);
            R.Ok(ok, "topTruth." + e.Id + "." + e.Ab + "." + e.Lg + ".fired" + e.Count, "fired=" + fired + " hand=" + Names(ctx.Players[0].Hand) + " rnd=" + rng0 + "→" + ctx.RandomNumbersIndex + " why=" + why);
            R.Ok(XDelta(k0, k1, 1, e.Count, 0) && KernelSame(k0, k1), "topTruth." + e.Id + ".counters", KD(k0, k1));
        }
        // 真行 UM45：fm3 + ta0 残格 maxTargets3 ⇒ 仍 3 张顶抽（不裁、不掷骰）
        { ResetMine(); var ctx = Ctx(SeedBase + 160); DeckUnits(ctx, 0, 10); int rng0 = ctx.RandomNumbersIndex; string why; int f = ExecTruth(ctx, 0, Get("UM45"), 0, 0, out why); R.Ok(f == 3 && ctx.RandomNumbersIndex == rng0 && ctx.Players[0].Hand.Count == 3, "topTruth.UM45.fm3.ta0ResidualMaxTargets3.noCropNoRng", "fired=" + f + " rnd=" + rng0 + "→" + ctx.RandomNumbersIndex + " why=" + why); }
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    //  TUTOR：ta65 己方牌库定点抽
    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    static void SectionTutor(OwnerAssertReporter R)
    {
        // 基本：includeMinions=1 只抽随从；唯一候选 ⇒ 不掷骰
        {
            ResetMine(); var ctx = Ctx(SeedBase + 200); var t0 = Tactic("T0"); var u = Unit("UMIN", 5); var t1 = Tactic("T1");
            DeckBottomToTop(ctx, 0, t0, u, t1); int rng0 = ctx.RandomNumbersIndex; var k0 = Now(); string why;
            int fired = ExecSynth(ctx, 0, TutorLg(10, 0, 1, 1, 0, 0), out why); var k1 = Now();
            R.Ok(why == null && fired == 1 && Names(ctx.Players[0].Hand) == "UMIN" && TopDownIds(ctx, 0) == "T1,T0" && ctx.RandomNumbersIndex == rng0 && ctx.Players[1].Hand.Count == 0, "tutor.minionsOnly.oneCandidate.noRng.removesOnlyPick", "fired=" + fired + " hand=" + Names(ctx.Players[0].Hand) + " deck=" + TopDownIds(ctx, 0) + " rnd=" + rng0 + "→" + ctx.RandomNumbersIndex + " why=" + why);
            R.Ok(XDelta(k0, k1, 1, 0, 1) && KernelSame(k0, k1), "tutor.minionsOnly.counters", KD(k0, k1));
        }
        // includeSpells=1 只抽战术类；随从留库
        {
            ResetMine(); var ctx = Ctx(SeedBase + 201); DeckBottomToTop(ctx, 0, Unit("U0", 5), Tactic("SPELLX"), Unit("U1", 5)); int rng0 = ctx.RandomNumbersIndex; string why;
            int fired = ExecSynth(ctx, 0, TutorLg(10, 0, 1, 0, 1, 0), out why);
            R.Ok(why == null && fired == 1 && Names(ctx.Players[0].Hand) == "SPELLX" && TopDownIds(ctx, 0) == "U1,U0" && ctx.RandomNumbersIndex == rng0, "tutor.spellsOnly.drawsTacticAmongUnits", "fired=" + fired + " hand=" + Names(ctx.Players[0].Hand) + " deck=" + TopDownIds(ctx, 0) + " why=" + why);
        }
        // keywordFilter：只抽 vehicle(10)；同族其它单位不中
        {
            ResetMine(); var ctx = Ctx(SeedBase + 202); DeckBottomToTop(ctx, 0, Unit("INF", 5), Unit("TANK", 10), Unit("BEAST", 35)); int rng0 = ctx.RandomNumbersIndex; string why;
            int fired = ExecSynth(ctx, 0, TutorLg(10, 0, 1, 1, 0, 10), out why);
            R.Ok(why == null && fired == 1 && Names(ctx.Players[0].Hand) == "TANK" && TopDownIds(ctx, 0) == "BEAST,INF" && ctx.RandomNumbersIndex == rng0, "tutor.keywordFilter10.onlyVehicle", "fired=" + fired + " hand=" + Names(ctx.Players[0].Hand) + " deck=" + TopDownIds(ctx, 0) + " why=" + why);
        }
        {
            ResetMine(); var ctx = Ctx(SeedBase + 203); DeckBottomToTop(ctx, 0, Unit("INF", 5), Unit("FOO35", 35), Unit("TANK", 10)); string why;
            int fired = ExecSynth(ctx, 0, TutorLg(10, 0, 1, 1, 0, 35), out why);
            R.Ok(why == null && fired == 1 && Names(ctx.Players[0].Hand) == "FOO35", "tutor.keywordFilter35.onlyNumericEqual", "fired=" + fired + " hand=" + Names(ctx.Players[0].Hand) + " why=" + why);
        }
        // 候选数==maxTargets：原样全取、不掷骰；顺序=牌库顶→底
        {
            ResetMine(); var ctx = Ctx(SeedBase + 204); DeckBottomToTop(ctx, 0, Unit("U1", 5), Unit("U2", 5)); DeckBottomToTop(ctx, 1, Unit("E0", 5), Unit("E1", 5)); int rng0 = ctx.RandomNumbersIndex; string why;
            int fired = ExecSynth(ctx, 0, TutorLg(10, 0, 2, 1, 0, 0), out why);
            R.Ok(why == null && fired == 2 && Names(ctx.Players[0].Hand) == "U2,U1" && ctx.Players[0].Deck.Count == 0 && ctx.RandomNumbersIndex == rng0 && ctx.Players[1].Hand.Count == 0 && ctx.Players[1].Deck.Count == 2, "tutor.candidatesEqualsMax.allTaken.noRng.topDownOrder", "fired=" + fired + " hand=" + Names(ctx.Players[0].Hand) + " rnd=" + rng0 + "→" + ctx.RandomNumbersIndex + " why=" + why);
        }
        // 候选数>maxTargets：默认支无放回 GetRandomInt(0,当前个数)；逐格对照预烧表 + 游标 +2；未中牌留库保序
        {
            ResetMine(); var ctx = Ctx(SeedBase + 205); DeckBottomToTop(ctx, 0, Unit("U0", 5), Unit("U1", 5), Unit("U2", 5), Unit("U3", 5), Unit("U4", 5));
            int rng0 = ctx.RandomNumbersIndex; var cand = new List<string> { "U4", "U3", "U2", "U1", "U0" }; var expect = new List<string>();
            for (int i = 0; i < 2; i++) { int idx = ctx.RandomNumbers[(rng0 + i) % ctx.RandomNumbers.Length] % cand.Count; expect.Add(cand[idx]); cand.RemoveAt(idx); }
            var k0 = Now(); string why;
            int fired = ExecSynth(ctx, 0, TutorLg(10, 0, 2, 1, 0, 0), out why); var k1 = Now();
            string expHand = string.Join(",", expect.ToArray());
            bool ok = why == null && fired == 2 && Names(ctx.Players[0].Hand) == expHand && ctx.RandomNumbersIndex == rng0 + 2 && ctx.Players[0].Deck.Count == 3 && ctx.Players[0].Discard.Count == 0;
            R.Ok(ok, "tutor.crop.max2of5.withoutReplacement.rngCursorPlus2.matchesTable", "fired=" + fired + " hand=" + Names(ctx.Players[0].Hand) + " expect=" + expHand + " rnd=" + rng0 + "→" + ctx.RandomNumbersIndex + " deckLeft=" + TopDownIds(ctx, 0) + " why=" + why);
            R.Ok(XDelta(k0, k1, 1, 0, 2) && KernelSame(k0, k1), "tutor.crop.counters", KD(k0, k1));
        }
        // 随机裁剪 maxTargets=1 of 3：只取1，游标+1（默认无放回公式）
        {
            ResetMine(); var ctx = Ctx(SeedBase + 206); DeckBottomToTop(ctx, 0, Unit("U0", 5), Unit("U1", 5), Unit("U2", 5)); int rng0 = ctx.RandomNumbersIndex;
            var cand = new List<string> { "U2", "U1", "U0" }; int idx = ctx.RandomNumbers[(rng0) % ctx.RandomNumbers.Length] % cand.Count; string exp = cand[idx]; string why;
            int fired = ExecSynth(ctx, 0, TutorLg(10, 0, 1, 1, 0, 0), out why);
            R.Ok(why == null && fired == 1 && Names(ctx.Players[0].Hand) == exp && ctx.RandomNumbersIndex == rng0 + 1 && ctx.Players[0].Deck.Count == 2, "tutor.crop.max1of3.rngCursorPlus1.matchesTable", "fired=" + fired + " hand=" + Names(ctx.Players[0].Hand) + " expect=" + exp + " rnd=" + rng0 + "→" + ctx.RandomNumbersIndex + " why=" + why);
        }
        // 无合格牌：有牌库也不抽、不疲劳、不掷骰、牌库不动
        {
            ResetMine(); var ctx = Ctx(SeedBase + 210); DeckBottomToTop(ctx, 0, Tactic("T0"), Tactic("T1"), Tactic("T2")); int rng0 = ctx.RandomNumbersIndex; int from = ctx.Events.Count; int f0 = ctx.Players[0].Fatigue; int hp0 = ctx.Players[0].Warlord.Health; string why;
            int fired = ExecSynth(ctx, 0, TutorLg(10, 0, 1, 1, 0, 0), out why);
            R.Ok(why == null && fired == 0 && ctx.Players[0].Hand.Count == 0 && ctx.Players[0].Deck.Count == 3 && ctx.Players[0].Fatigue == f0 && ctx.RandomNumbersIndex == rng0 && ctx.Players[0].Warlord.Health == hp0 && LogIdx(ctx, from, "候选 0") >= 0, "tutor.noCandidate.noDraw.noFatigue.noRng.deckUntouched", "fired=" + fired + " hand=" + ctx.Players[0].Hand.Count + " rnd=" + rng0 + "→" + ctx.RandomNumbersIndex + " why=" + why);
        }
        // 牌库空：候选0 ⇒ 不抽不疲劳（原版没有 target 就不调 AddDrawSpecificCard）
        {
            ResetMine(); var ctx = Ctx(SeedBase + 211); int rng0 = ctx.RandomNumbersIndex; int f0 = ctx.Players[0].Fatigue; int hp0 = ctx.Players[0].Warlord.Health; string why;
            int fired = ExecSynth(ctx, 0, TutorLg(10, 0, 1, 1, 0, 0), out why);
            R.Ok(why == null && fired == 0 && ctx.Players[0].Hand.Count == 0 && ctx.Players[0].Fatigue == f0 && ctx.Players[0].Warlord.Health == hp0 && ctx.RandomNumbersIndex == rng0, "tutor.emptyDeck.noFatigue.noDraw", "fired=" + fired + " fatigue=" + ctx.Players[0].Fatigue + " hp=" + ctx.Players[0].Warlord.Health + " why=" + why);
        }
        // fm 不参与指定牌支张数：fm3、maxTargets=0（不裁）候选2 ⇒ 抽2 不抽6；不掷骰
        {
            ResetMine(); var ctx = Ctx(SeedBase + 212); DeckBottomToTop(ctx, 0, Unit("U1", 5), Unit("U2", 5)); int rng0 = ctx.RandomNumbersIndex; string why;
            int fired = ExecSynth(ctx, 0, TutorLg(10, 3, 0, 1, 0, 0), out why);
            R.Ok(why == null && fired == 2 && Names(ctx.Players[0].Hand) == "U2,U1" && ctx.Players[0].Deck.Count == 0 && ctx.RandomNumbersIndex == rng0, "tutor.fm3.max0.twoCandidates.draw2Not6", "fired=" + fired + " hand=" + Names(ctx.Players[0].Hand) + " why=" + why);
        }
        // 定向抽满手：选中牌进弃牌堆，手牌一张不动，仍算一次 AddDrawSpecificCard 命中
        {
            ResetMine(); var ctx = Ctx(SeedBase + 213); ctx.Vars.handLimit = 1; ctx.Players[0].Hand.Add(ctx.NewInstance(Unit("PRE", 5))); DeckBottomToTop(ctx, 0, Unit("UPD", 5), Tactic("T0"));
            int rng0 = ctx.RandomNumbersIndex; int f0 = ctx.Players[0].Fatigue; string why;
            int fired = ExecSynth(ctx, 0, TutorLg(10, 0, 1, 1, 0, 0), out why);
            R.Ok(why == null && fired == 1 && Names(ctx.Players[0].Hand) == "PRE" && Names(ctx.Players[0].Discard) == "UPD" && ctx.Players[0].Deck.Count == 1 && ctx.Players[0].Fatigue == f0 && ctx.RandomNumbersIndex == rng0, "tutor.handFull.pickGoesDiscard.handUntouched", "fired=" + fired + " hand=" + Names(ctx.Players[0].Hand) + " discard=" + Names(ctx.Players[0].Discard) + " why=" + why);
        }
        // includeMinions+includeSpells 混合池取全部（max2）：顶→底序，既有随从又有战术
        {
            ResetMine(); var ctx = Ctx(SeedBase + 214); DeckBottomToTop(ctx, 0, Tactic("T1"), Unit("U1", 5)); int rng0 = ctx.RandomNumbersIndex; string why;
            int fired = ExecSynth(ctx, 0, TutorLg(10, 0, 2, 1, 1, 0), out why);
            R.Ok(why == null && fired == 2 && Names(ctx.Players[0].Hand) == "U1,T1" && ctx.Players[0].Deck.Count == 0 && ctx.RandomNumbersIndex == rng0, "tutor.minionsAndSpells.bothDrawn.topDown", "fired=" + fired + " hand=" + Names(ctx.Players[0].Hand) + " why=" + why);
        }
        // pa=0 Both + friendly 候选 ⇒ 只施放方抽（第二段敌方侧筛不出 target）
        {
            ResetMine(); var ctx = Ctx(SeedBase + 215); DeckBottomToTop(ctx, 0, Unit("U1", 5)); DeckUnits(ctx, 1, 3); int rng0 = ctx.RandomNumbersIndex; string why;
            int fired = ExecSynth(ctx, 0, TutorLg(0, 0, 1, 1, 0, 0), out why);
            R.Ok(why == null && fired == 1 && Names(ctx.Players[0].Hand) == "U1" && ctx.Players[1].Hand.Count == 0 && ctx.Players[1].Deck.Count == 3 && ctx.RandomNumbersIndex == rng0, "tutor.pa0Both.friendlyCandidates.onlyCasterDraws", "fired=" + fired + " h0=" + Names(ctx.Players[0].Hand) + " h1=" + Names(ctx.Players[1].Hand) + " why=" + why);
        }
        // 定向抽：Hero/Whispers 型不进候选（构造 hero 卡扔牌库，includeMinions+Spells 都不收）
        {
            ResetMine(); var ctx = Ctx(SeedBase + 216); DeckBottomToTop(ctx, 0, Hero("DECKHERO"), Tactic("T0")); string why;
            int fired = ExecSynth(ctx, 0, TutorLg(10, 0, 2, 1, 1, 0), out why);
            R.Ok(why == null && fired == 1 && Names(ctx.Players[0].Hand) == "T0" && TopDownIds(ctx, 0) == "DECKHERO", "tutor.heroInDeck.neverCandidate", "fired=" + fired + " hand=" + Names(ctx.Players[0].Hand) + " deck=" + TopDownIds(ctx, 0) + " why=" + why);
        }
    }

    // ── TUTOR 真行执行：11 条 Accepted tutor live truth 行逐行真跑 ─────────────────────────────────────
    static void SectionTutorTruth(OwnerAssertReporter R)
    {
        for (int i = 0; i < AcceptedTruth.Length; i++)
        {
            var e = AcceptedTruth[i]; if (e.Mode != "tutor") continue;
            ResetMine(); var ctx = Ctx(SeedBase + 300 + i);
            // 每行按其筛选格准备候选；DA56（fm3,max1）给 3 个随从测裁剪为 1 + 1 格随机。
            bool veh = e.Id == "AM58" || e.Id == "UM62"; bool kw35 = e.Id == "GOF102"; int want = (e.Id == "TAU47" || e.Id == "GOF39") ? 2 : (e.Id == "DA56" ? 3 : 1);
            if (veh) { DeckBottomToTop(ctx, 0, Unit("INF", 5), Unit("VEH", 10), Tactic("T0")); want = 1; }
            else if (kw35) { DeckBottomToTop(ctx, 0, Unit("INF", 5), Unit("FOO35", 35), Tactic("T0")); want = 1; }
            else if (want == 1) { DeckBottomToTop(ctx, 0, Tactic("T0"), Unit("UMIN", 5), Tactic("T1")); }
            else { DeckBottomToTop(ctx, 0, Unit("U1", 5), Unit("U2", 5), Tactic("T0")); }
            int rng0 = ctx.RandomNumbersIndex; int expectFired = (e.Id == "DA56") ? 1 : want; var k0 = Now(); string why;
            var card = Get(e.Id); if (card == null) { R.Ok(false, "tutorTruth." + e.Id + ".absentFromPool", e.Id); continue; }
            int fired = ExecTruth(ctx, 0, card, e.Ab, e.Lg, out why); var k1 = Now();
            bool ok = why == null && fired == expectFired && ctx.Players[0].Hand.Count == expectFired && ctx.Players[0].Fatigue == 3 && ctx.RandomNumbersIndex == rng0 + ((e.Id == "DA56") ? 1 : 0);
            if (veh) ok = ok && Names(ctx.Players[0].Hand) == "VEH";
            if (kw35) ok = ok && Names(ctx.Players[0].Hand) == "FOO35";
            R.Ok(ok, "tutorTruth." + e.Id + "." + e.Ab + "." + e.Lg + ".fired" + expectFired, "fired=" + fired + " hand=" + Names(ctx.Players[0].Hand) + " deckLeft=" + TopDownIds(ctx, 0) + " rnd=" + rng0 + "→" + ctx.RandomNumbersIndex + " why=" + why);
            R.Ok(XDelta(k0, k1, 1, 0, expectFired) && KernelSame(k0, k1), "tutorTruth." + e.Id + ".counters", KD(k0, k1));
        }
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    //  NEG：合成 DTO 形状闸（NotMine / Rejected；零计数零状态）
    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    static void RejCase(OwnerAssertReporter R, string name, CardAbilitiesTruth.LogicDto lg, string needle)
    {
        string why; string d = Dec(lg, out why);
        R.Ok(Rej(d, why, needle), "neg.decode." + name, d + " :: " + (why ?? ""));
    }
    static void SectionNegDecode(OwnerAssertReporter R)
    {
        ResetMine(); var k0 = Now(); string why; string d;
        d = Dec(new CardAbilitiesTruth.LogicDto { chosenAbility = 10, playersAffected = 10 }, out why); R.Ok(Nm(d, why), "neg.decode.ca10.notMine", d + " " + why);
        d = Dec(new CardAbilitiesTruth.LogicDto { chosenAbility = 30, playersAffected = 10, furtherMultiplier = 2 }, out why); R.Ok(Nm(d, why), "neg.decode.ca30.notMine", d + " " + why);
        d = Dec(TopLg(10, 2, new CardAbilitiesTruth.CriteriaDto { targetsAffected = 30 }), out why); R.Ok(Nm(d, why), "neg.decode.ta30.noAdapter.notMine", d + " " + why);
        d = Dec(TopLg(10, 2, new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, includeMinions = 1 }), out why); R.Ok(Nm(d, why), "neg.decode.ta10.noAdapter.notMine", d + " " + why);
        RejCase(R, "pa100.notIn012", TopLg(100, 0), "playersAffected");
        RejCase(R, "pa30.notIn012", TopLg(30, 2), "playersAffected");
        RejCase(R, "fmNegative", TopLg(10, -1), "furtherMultiplier");
        RejCase(R, "chance50.needsRoll", new CardAbilitiesTruth.LogicDto { chosenAbility = 0, playersAffected = 10, furtherMultiplier = 2, chanceOfHappening = 50 }, "chanceOfHappening");
        RejCase(R, "casterInPlayGate", new CardAbilitiesTruth.LogicDto { chosenAbility = 0, playersAffected = 10, furtherMultiplier = 2, checkIfCasterInPlay = 1 }, "checkIfCasterInPlay");
        RejCase(R, "multiplierNonNeutral.ta150Count", new CardAbilitiesTruth.LogicDto { chosenAbility = 0, playersAffected = 10, multiplier = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 150, friendlyUnits = 1, includeMinions = 1 } }, "multiplier");
        RejCase(R, "multiplierTraitSum220", new CardAbilitiesTruth.LogicDto { chosenAbility = 0, playersAffected = 10, multiplier = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 220, traitsFilter = 330 } }, "multiplier");
        RejCase(R, "siblingDamage", new CardAbilitiesTruth.LogicDto { chosenAbility = 0, playersAffected = 10, furtherMultiplier = 2, damage = new CardAbilitiesTruth.DamageDto { minDamage = 1, maxDamage = 1, damageType = 0, valueOptions = 0 } }, "damage");
        RejCase(R, "siblingHeal", new CardAbilitiesTruth.LogicDto { chosenAbility = 0, playersAffected = 10, furtherMultiplier = 2, heal = new CardAbilitiesTruth.HealDto { minValue = 1, maxValue = 1, valueOptions = 0 } }, "heal");
        RejCase(R, "siblingBuff", new CardAbilitiesTruth.LogicDto { chosenAbility = 0, playersAffected = 10, furtherMultiplier = 2, buff = new CardAbilitiesTruth.BuffDto { buffType = 1, armourChange = 1 } }, "buff");
        RejCase(R, "siblingHandBuff", new CardAbilitiesTruth.LogicDto { chosenAbility = 0, playersAffected = 10, furtherMultiplier = 2, handBuff = new CardAbilitiesTruth.HandBuffDto { limitedUses = 1, numberOfUses = 1, cardEffect = new CardAbilitiesTruth.BuffDto { buffType = 2, untilEndOfTurn = 1, costChange = -1 } } }, "handBuff");
        RejCase(R, "siblingManaBuff", new CardAbilitiesTruth.LogicDto { chosenAbility = 0, playersAffected = 10, furtherMultiplier = 2, manaBuff = new CardAbilitiesTruth.ManaBuffDto { manaAmount = 1, friendlyPlayer = 1, refillMana = 1 } }, "manaBuff");
        RejCase(R, "siblingSummon", new CardAbilitiesTruth.LogicDto { chosenAbility = 0, playersAffected = 10, furtherMultiplier = 2, summon = new CardAbilitiesTruth.SummonDto { chooseCardInPlay = 1 } }, "summon");
        // tutor 形状闸
        var tcChoose = TutorCrit(1, 1, 0, 0); tcChoose.selectFromChooseResolution = 1; RejCase(R, "tutor.chooseResolution.d1", new CardAbilitiesTruth.LogicDto { chosenAbility = 0, playersAffected = 10, targetCriteria = tcChoose }, "selectFromChooseResolution");
        var tcMethod7 = TutorCrit(1, 1, 0, 0); tcMethod7.targetSelectMethod = 7; RejCase(R, "tutor.selectMethod7", new CardAbilitiesTruth.LogicDto { chosenAbility = 0, playersAffected = 10, targetCriteria = tcMethod7 }, "targetSelectMethod");
        var tcEnemy = TutorCrit(1, 1, 0, 0); tcEnemy.friendlyUnits = 0; tcEnemy.enemyUnits = 1; RejCase(R, "tutor.enemyUnits.unproven", new CardAbilitiesTruth.LogicDto { chosenAbility = 0, playersAffected = 10, targetCriteria = tcEnemy }, "friendlyUnits=1");
        RejCase(R, "tutor.noKind", new CardAbilitiesTruth.LogicDto { chosenAbility = 0, playersAffected = 10, targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 65, friendlyUnits = 1, maxTargets = 1 } }, "includeMinions/includeSpells");
        var tcH = TutorCrit(1, 1, 0, 0); tcH.includeHero = 1; RejCase(R, "tutor.includeHero", new CardAbilitiesTruth.LogicDto { chosenAbility = 0, playersAffected = 10, targetCriteria = tcH }, "include/exclude");
        var tcK = TutorCrit(1, 1, 0, 0); tcK.keywordFilter = -1; RejCase(R, "tutor.keywordNegative", new CardAbilitiesTruth.LogicDto { chosenAbility = 0, playersAffected = 10, targetCriteria = tcK }, "keywordFilter");
        var tcT = TutorCrit(1, 1, 0, 0); tcT.traitsFilter = 330; RejCase(R, "tutor.traitsFilter", new CardAbilitiesTruth.LogicDto { chosenAbility = 0, playersAffected = 10, targetCriteria = tcT }, "阵营/特性/条件");
        var tcS = TutorCrit(1, 1, 0, 0); tcS.spellType = 90; RejCase(R, "tutor.spellType", new CardAbilitiesTruth.LogicDto { chosenAbility = 0, playersAffected = 10, targetCriteria = tcS }, "spellType");
        var tcW = TutorCrit(1, 1, 0, 0); tcW.filterSpecificCards = new[] { "x" }; RejCase(R, "tutor.whitelist", new CardAbilitiesTruth.LogicDto { chosenAbility = 0, playersAffected = 10, targetCriteria = tcW }, "filterSpecificCards");
        RejCase(R, "tutor.pa20.friendlyCandidatesNeverMatch", TutorLg(20, 0, 1, 1, 0, 0), "pa∈{0,10}");
        RejCase(R, "tutor.maxTargetsNegative", new CardAbilitiesTruth.LogicDto { chosenAbility = 0, playersAffected = 10, targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 65, friendlyUnits = 1, includeMinions = 1, maxTargets = -1 } }, "maxTargets");
        RejCase(R, "tutor.dormantBuff", new CardAbilitiesTruth.LogicDto { chosenAbility = 0, playersAffected = 10, targetCriteria = TutorCrit(1, 1, 0, 0), buff = new CardAbilitiesTruth.BuffDto { buffType = 12, trait = 70 } }, "buff");
        // 正形状：chance100 必中不掷骰 Accepted；fm1 Accepted count1
        d = Dec(new CardAbilitiesTruth.LogicDto { chosenAbility = 0, playersAffected = 10, furtherMultiplier = 2, chanceOfHappening = 100 }, out why); R.Ok(Acc(d, why, "mode=top;count=2;pa=10"), "neg.decode.chance100.guaranteedAcceptedNoRoll", d + " " + why);
        var k1 = Now();
        R.Ok(XDelta(k0, k1, 0, 0, 0) && KernelSame(k0, k1), "neg.decode.zeroCountersZeroKernelDrift", KD(k0, k1));
        // 被拒 DTO 真调 Execute 合成口：0 命中、手牌/牌库/游标/状态全不动
        ResetMine(); var ctx = Ctx(SeedBase + 400); DeckUnits(ctx, 0, 4); int rng0 = ctx.RandomNumbersIndex; int h0 = ctx.Players[0].Hand.Count, d0 = ctx.Players[0].Deck.Count;
        string why2; int f1 = ExecSynth(ctx, 0, new CardAbilitiesTruth.LogicDto { chosenAbility = 0, playersAffected = 10, furtherMultiplier = 2, chanceOfHappening = 50 }, out why2);
        R.Ok(f1 == 0 && why2 != null && why2.IndexOf("chanceOfHappening", StringComparison.Ordinal) >= 0 && ctx.Players[0].Hand.Count == h0 && ctx.Players[0].Deck.Count == d0 && ctx.RandomNumbersIndex == rng0, "neg.exec.rejectedSynthetic.zeroHitsZeroState.zeroRng", "f1=" + f1 + " why=" + why2);
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    //  REGRESS：旧 v23 卡 EC37 真执行（旧 LineA.Draw 仍工作）；新独立计数 0；旧封闭形合成交旧 handler NotMine
    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    static void SectionRegress(OwnerAssertReporter R)
    {
        ResetMine();
        string why; string d = Dec(TopLg(10, 0), out why);
        R.Ok(Nm(d, why), "regress.oldClosedShape.fm0.pa10.neutral.strictAny.newHandlerNotMine", d + " " + (why ?? ""));
        var ctx = Ctx(SeedBase + 500); DeckUnits(ctx, 0, 4);
        var foe = Place(ctx, 1, 5, Unit("B552_FOE", 5));
        var ec37 = Get("EC37"); int hp0 = foe != null ? foe.Health : -1; int rng0 = ctx.RandomNumbersIndex; var k0 = Now(); int fired;
        bool ret = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, ec37, foe, out fired); var k1 = Now();
        bool ok = ret && fired == 2 && ctx.Players[0].Hand.Count == 1 && Names(ctx.Players[0].Hand) == "B552_D0_3" && ctx.Players[0].Deck.Count == 3 && foe != null && foe.Health == hp0 - 1 && ctx.RandomNumbersIndex == rng0;
        R.Ok(ok, "regress.EC37.realKernel.oldFixedDamage1.oldDraw1.fired2", "ret=" + ret + " fired=" + fired + " hand=" + Names(ctx.Players[0].Hand) + " hp=" + hp0 + "→" + (foe != null ? foe.Health : -9) + " rnd=" + rng0 + "→" + ctx.RandomNumbersIndex);
        R.Ok(k1.Runs - k0.Runs == 1 && k1.Steps - k0.Steps == 2 && k1.Hits - k0.Hits == 2 && k1.Declined == k0.Declined && k1.Drift == k0.Drift, "regress.EC37.kernelNineCounters.runs1.steps2.hits2", KD(k0, k1));
        R.Ok(XDelta(k0, k1, 0, 0, 0), "regress.EC37.newIndependentCountersStayZero", KD(k0, k1));
    }

    public static void Run()
    {
        var R = new OwnerAssertReporter(Tag);
        try
        {
            _pool = CardDatabase.Load(); CardAbilitiesTruth.WarmUp();
            R.Ok(_pool != null && _pool.Count >= 1142, "host.pool.loaded", "pool=" + (_pool == null ? -1 : _pool.Count));
            R.Ok(CardAbilitiesTruth.IsLoaded && CardAbilitiesTruth.Count >= 1351, "host.truth.loaded", "count=" + CardAbilitiesTruth.Count);
            _caster = Tactic("B552_CASTER");
            if (_pool == null || _pool.Count == 0) { R.Finish(); return; }
            R.Section("DATA", delegate { SectionData(R); });
            R.Section("TOP", delegate { SectionTop(R); });
            R.Section("TOP_TRUTH", delegate { SectionTopTruth(R); });
            R.Section("TUTOR", delegate { SectionTutor(R); });
            R.Section("TUTOR_TRUTH", delegate { SectionTutorTruth(R); });
            R.Section("NEG_DECODE", delegate { SectionNegDecode(R); });
            R.Section("REGRESS", delegate { SectionRegress(R); });
            ResetMine();
        }
        catch (Exception e) { R.Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace); }
        finally { try { ResetMine(); } catch { } }
        R.Finish();
    }
}
