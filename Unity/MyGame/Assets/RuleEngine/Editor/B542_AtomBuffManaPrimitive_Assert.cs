// B542_AtomBuffManaPrimitive_Assert.cs — 会话511 · Wave3 · 线 manaprim：BuffMana 原语补齐（AddNewMana filled=true / untilEndOfTurn 限时法力槽）+ LineA.BuffMana 解冻封闭形
//
// 被测（产品；全部在 RuleEngine 内）：
//   · EffectResolver.cs 新增 `DoAddNewMana(ctx, owner, by, op, filledMana, untilEndOfTurn, unresolved)` = 原版 `PlayerManager.AddNewMana(bool filledMana, bool untilEndOfTurn)` 的逐点唯一原语。
//   · EnchantmentExecutor_B115.cs `ProcessManaBuffForSide`：`createMana≠0` 支由旧 `DoEnergy`（只抬永久上限）改调 `DoAddNewMana(filled=refillMana>0, untilEot=untilEndOfTurn>0)`。
//   · PlayerState.cs 新字段 `UntilEndOfTurnMana`（原版 `PlayerManager.untilEndOfTurnMana +0x60`）；RuleCore.BeginTurnCore 重算 MaxEnergy 时加回未到期的限时槽；
//     RuleCore.EndTurnCore 同步段（ExpireHandBuffs 之前）调 `ExpireUntilEndOfTurnMana(ctx, 行动方)`；`ExpireUntilEndOfTurnManaForTest` 只读/合成自测口。
//   · StructuredAbility_AtomComposer_LineA_Mana.cs `LineAManaDecodeBuff`：放开 (a) 普通法力 create=1 ∧ refill=1（filled=true）；(b) untilEndOfTurn∈{0,1}（create 支为真实实参；spirit/faith/quest/refill-only 支原版不读 = 惰性）。
// 原版依据（第一权威 Ghidra d:/2/tools/decomp_full/；clean 旁证 d:/2/tools/cpp2il/out_il2csharp/Assembly-CSharp/）：
//   · BattleManager__ProcessManaBuff.c:27-48（循环 :30-48；clean BattleManager.cs:15131-15212，AddNewMana 调用 :15186 / RefillOneMana 调用 :15199）：for i<manaAmount：createMana(+0x16)≠0 → PlayerManager.AddNewMana(filledMana=refillMana(+0x17), untilEndOfTurn=untilEndOfTurn(+0x18))；否则 refillMana≠0 → RefillOneMana()（不传 untilEot）；否则空转。
//     spirit(+0x1b)/faith(+0x1c)/quest(+0x1d) 先判先返回；psychic/plasma 从不读。
//   · PlayerManager__AddNewMana.c:25-44 totalMana(+0x38)++ 无条件；:45-66 param_3(untilEndOfTurn)≠0 → untilEndOfTurnMana(+0x60)++；:67-106 param_2(filledMana)≠0 且 unusedMana(+0x4c) < totalMana(+0x38)（已 +1）→ unusedMana++。
//     clean PlayerManager.cs:139-232 `AddNewMana(bool filledMana, bool untilEndOfTurn=false)` 同序。
//   · PlayerManager__RefillOneMana.c:63 全文无 +0x60 访问（`if (unused != total) unused++`）；PlayerManager__TurnStart.c:81 `AddNewMana(param_1,1,0,0)`（每回合增长 = filled=true、永久）。
//   · PlayerManager__OnTurnEnd.c:40 `if (isPlayer(+0x20) == param_2)`；:41-95 `while (i < untilEndOfTurnMana(+0x60)) { if (totalMana(+0x38) > 0) totalMana--; i++; }`；:108-122 `if (unusedMana(+0x4c) > totalMana) unusedMana = totalMana`；:123-136 `untilEndOfTurnMana = 0`；末尾 SetMana。
//     调用点 BattleManager__ResolveEndTurn.c:623/672 对 playerManager/enemyManager 各调一次 OnTurnEnd(同一 isPlayerTurn) ⇒ 只有「正在结束自己回合」的那一方到期（对方回合给的限时槽留到持有方自己的回合末）。
//   · PlayerManager__TurnStart.c:19 `if (param_2 == '\0') return` ⇒ 只为行动方；:26 `unusedMana(+0x4c) = totalMana(+0x38)`（totalMana 已含未到期限时槽）。
// 夹具（同 B532 口径：真池 CardDatabase.Load + 合成督军/部队；只在内存临时改 DA61/ASH55 的 truth DTO 与运行期 AbilityManaBuffSpec 再 finally 还原；不写 truth/台账/Resources/旧断言）：
//   A) LIVE：引擎池 51 行/44 卡 ca60 的 create/refill/untilEot 组合分布、Accepted/Rejected 计数、自然认领集合/带 BuffMana 卡数（Δ0）。
//   B) DECODE_SYNTH：新放开形状正例 + 仍冻结负例 + 非 ca60 NotMine（纯 DTO，零计数）。
//   C) PRIM_BOUNDARY：逐点原语边界（filled 在/非在满上限、amount 多点、仅 create、仅 refill、直到本回合、双方收件）。
//   D) EXPIRE：ExpireUntilEndOfTurnManaForTest 直接边界表（上限逐点 −1 至 0 / 当前只往下夹 / 槽清 0 / 对方与 ManaBonus 不动 / 0 槽不触碰 / 0 RNG）。
//   E) CROSSTURN：真 EndTurn/BeginTurn——本方回合给自己（create+refill+eot=1）当回合末到期；给对方（enemy=1）留到对方回合开始（重算含 +1）→ 对方回合末到期归零 → 再下回合不复现；对照 ctx 逐值相等。
// 仅 Editor/ownerprobe L1 实现级自测；不是原版动态对拍/批验收。
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using RuleEngine;

public static class B542_AtomBuffManaPrimitive_Assert
{
    const string Tag = "B542MANAPRIM";
    const int SeedBase = 542000;
    const string IdDa61 = "DA61", IdAsh55 = "ASH55", IdAsh51 = "ASH51", IdAm46 = "AM46", IdUm32 = "UM32", IdDa41 = "DA41", IdDa59 = "DA59";
    const string IdPathOfSeer = "09bcb1b3b8794c4429d82d4b2e68fa1f";

    // ── 计数访问器（v23 九计数 + 本原子独立计数 + 旧 _atomKit / v21 对照；全只读 ForTest）────────────────────────
    static int Runs { get { return RuleCore.StructuredAtomRowComposerRunsForTest; } }
    static int Steps { get { return RuleCore.StructuredAtomRowComposerStepsForTest; } }
    static int Hits { get { return RuleCore.StructuredAtomRowComposerHitsForTest; } }
    static int Declined { get { return RuleCore.StructuredAtomRowComposerDeclinedForTest; } }
    static int Drift { get { return RuleCore.StructuredAtomRowComposerDriftForTest; } }
    static int Heals { get { return RuleCore.StructuredAtomRowComposerHealsForTest; } }
    static int HealActual { get { return RuleCore.StructuredAtomRowComposerHealActualForTest; } }
    static int StatHits { get { return RuleCore.StructuredAtomRowComposerStatHitsForTest; } }
    static int TraitHits { get { return RuleCore.StructuredAtomRowComposerTraitHitsForTest; } }
    static int MRows { get { return RuleCore.StructuredAtomRowComposerManaRowsForTest; } }
    static int MApplied { get { return RuleCore.StructuredAtomRowComposerManaAppliedForTest; } }
    static int MSpirit { get { return RuleCore.StructuredAtomRowComposerManaSpiritSidesForTest; } }
    static int MFaith { get { return RuleCore.StructuredAtomRowComposerManaFaithSidesForTest; } }
    static int MQuest { get { return RuleCore.StructuredAtomRowComposerManaQuestSidesForTest; } }
    static int MCreate { get { return RuleCore.StructuredAtomRowComposerManaCreateSidesForTest; } }
    static int MRefill { get { return RuleCore.StructuredAtomRowComposerManaRefillSidesForTest; } }
    static void ResetMine() { RuleCore.ResetStructuredAtomRowComposerManaForTest(); }

    sealed class Kit
    {
        public int Runs, Steps, Hits, Declined, Drift, Heals, HealActual, StatHits, TraitHits, MRows, MApplied, MSpirit, MFaith, MQuest, MCreate, MRefill;
        public int OE, OA, OS, OB, OStep, OD, ODr, V21Runs, V21Steps, V21Hits, V21Declined, V21HealCalls, V21HealActual, V21Stat, V21Trait;
    }
    static Kit Now()
    {
        return new Kit
        {
            Runs = Runs, Steps = Steps, Hits = Hits, Declined = Declined, Drift = Drift, Heals = Heals, HealActual = HealActual, StatHits = StatHits, TraitHits = TraitHits,
            MRows = MRows, MApplied = MApplied, MSpirit = MSpirit, MFaith = MFaith, MQuest = MQuest, MCreate = MCreate, MRefill = MRefill,
            OE = RuleCore.StructuredAtomExecutionsForTest, OA = RuleCore.StructuredAtomAppliedForTest, OS = RuleCore.StructuredAtomStunnedForTest, OB = RuleCore.StructuredAtomBuffedForTest,
            OStep = RuleCore.StructuredAtomStepsForTest, OD = RuleCore.StructuredAtomDeclinedForTest, ODr = RuleCore.StructuredAtomDriftRejectsForTest,
            V21Runs = RuleCore.StructuredAtomHealBuffRunsForTest, V21Steps = RuleCore.StructuredAtomHealBuffStepsForTest, V21Hits = RuleCore.StructuredAtomHealBuffHitsForTest, V21Declined = RuleCore.StructuredAtomHealBuffDeclinedForTest,
            V21HealCalls = RuleCore.StructuredAtomHealBuffHealsForTest, V21HealActual = RuleCore.StructuredAtomHealBuffHealActualForTest, V21Stat = RuleCore.StructuredAtomHealBuffStatHitsForTest, V21Trait = RuleCore.StructuredAtomHealBuffTraitHitsForTest,
        };
    }
    static bool OldSame(Kit a, Kit b)
    {
        return a.OE == b.OE && a.OA == b.OA && a.OS == b.OS && a.OB == b.OB && a.OStep == b.OStep && a.OD == b.OD && a.ODr == b.ODr
            && a.V21Runs == b.V21Runs && a.V21Steps == b.V21Steps && a.V21Hits == b.V21Hits && a.V21Declined == b.V21Declined && a.V21HealCalls == b.V21HealCalls && a.V21HealActual == b.V21HealActual && a.V21Stat == b.V21Stat && a.V21Trait == b.V21Trait;
    }
    static string Signed(int d) { return (d >= 0 ? "+" : "") + d; }
    static string KD(Kit b, Kit a)
    {
        return "runs" + Signed(a.Runs - b.Runs) + " steps" + Signed(a.Steps - b.Steps) + " hits" + Signed(a.Hits - b.Hits) + " declined" + Signed(a.Declined - b.Declined) + " drift" + Signed(a.Drift - b.Drift)
            + " manaRows" + Signed(a.MRows - b.MRows) + " manaApplied" + Signed(a.MApplied - b.MApplied) + " [spirit" + Signed(a.MSpirit - b.MSpirit) + " faith" + Signed(a.MFaith - b.MFaith) + " quest" + Signed(a.MQuest - b.MQuest) + " create" + Signed(a.MCreate - b.MCreate) + " refill" + Signed(a.MRefill - b.MRefill) + "] oldSame=" + OldSame(a, b);
    }
    /// <summary>直接 handler 执行（不经 Dispatch）：只允许本原子独立计数 ++；内核九计数（含 hits）与旧计数一律不动；旧 15 个计数与 v21 对照原样。</summary>
    static bool ManaOnly(Kit b, Kit a, int mRows, int mApplied, int spirit, int faith, int quest, int create, int refill)
    {
        return a.MRows - b.MRows == mRows && a.MApplied - b.MApplied == mApplied && a.MSpirit - b.MSpirit == spirit && a.MFaith - b.MFaith == faith && a.MQuest - b.MQuest == quest && a.MCreate - b.MCreate == create && a.MRefill - b.MRefill == refill
            && a.Runs == b.Runs && a.Steps == b.Steps && a.Hits == b.Hits && a.Declined == b.Declined && a.Drift == b.Drift && a.Heals == b.Heals && a.HealActual == b.HealActual && a.StatHits == b.StatHits && a.TraitHits == b.TraitHits && OldSame(a, b);
    }
    static bool AllZero(Kit a) { return a.Runs == 0 && a.Steps == 0 && a.Hits == 0 && a.Declined == 0 && a.Drift == 0 && a.Heals == 0 && a.HealActual == 0 && a.StatHits == 0 && a.TraitHits == 0 && a.MRows == 0 && a.MApplied == 0 && a.MSpirit == 0 && a.MFaith == 0 && a.MQuest == 0 && a.MCreate == 0 && a.MRefill == 0
        && a.OE == 0 && a.OA == 0 && a.OS == 0 && a.OB == 0 && a.OStep == 0 && a.OD == 0 && a.ODr == 0 && a.V21Runs == 0 && a.V21Steps == 0 && a.V21Hits == 0 && a.V21Declined == 0 && a.V21HealCalls == 0 && a.V21HealActual == 0 && a.V21Stat == 0 && a.V21Trait == 0; }

    // 会话513 最小原位适配：全池 Owns 扫描的已知边界 Drift=2（3a52026b… Cadian Honour / GOF38 Proper Killy 投影不符各1，owns=false 零执行），其余内核/旧/本原子计数全零。
    static bool KnownBoundaryDrift2Only(Kit a) { return a.Drift == 2 && a.Runs == 0 && a.Steps == 0 && a.Hits == 0 && a.Declined == 0 && a.Heals == 0 && a.HealActual == 0 && a.StatHits == 0 && a.TraitHits == 0 && a.MRows == 0 && a.MApplied == 0 && a.MSpirit == 0 && a.MFaith == 0 && a.MQuest == 0 && a.MCreate == 0 && a.MRefill == 0 && a.OE == 0 && a.OA == 0 && a.OS == 0 && a.OB == 0 && a.OStep == 0 && a.OD == 0 && a.ODr == 0 && a.V21Runs == 0 && a.V21Steps == 0 && a.V21Hits == 0 && a.V21Declined == 0 && a.V21HealCalls == 0 && a.V21HealActual == 0 && a.V21Stat == 0 && a.V21Trait == 0; }

    // ── 夹具（同 B532：真池 CardDatabase.Load + 合成督军/部队；不跑 Unity/游戏）────────────────────────────
    static CardDef Get(List<CardDef> pool, string id) { if (pool == null) return null; for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].Id == id) return pool[i]; return null; }
    static CardDef Pad(int p, int i) { return new CardDef("B542_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0); }
    static CardDef Hero(string id) { return new CardDef(id, id, "hero", "", null, "Test", 0, 0, 30, 0, null, subtype: "Warlord"); }
    static BattleContext Ctx(List<CardDef> pool, int seed)
    {
        var ctx = RuleCore.NewBattle(new List<CardDef> { Hero("B542_HERO0") }, new List<CardDef> { Hero("B542_HERO1") }, seed: seed, shuffle: false, cardPool: pool);
        RuleCore.PumpActionQueues(ctx);
        for (int p = 0; p < 2; p++) { ctx.Players[p].Hand.Clear(); ctx.Players[p].Deck.Clear(); ctx.Players[p].Discard.Clear(); ctx.Players[p].Energy = 20; ctx.Players[p].MaxEnergy = 20; }
        for (int p = 0; p < 2; p++) for (int i = 0; i < 26; i++) ctx.Players[p].Deck.Add(ctx.NewInstance(Pad(p, i)));
        ctx.Active = 0; return ctx;
    }
    static string E(PlayerState p) { return "E=" + p.Energy + "/" + p.MaxEnergy + " until=" + p.UntilEndOfTurnMana + " faith=" + p.Faith + " spirit=" + p.SpiritStones + " quest=" + p.QuestPoints + " ms=" + p.QuestMilestone; }
    static string Pools(BattleContext ctx) { return "p0{" + E(ctx.Players[0]) + " bonus=" + ctx.Vars.ManaBonus(0) + "} p1{" + E(ctx.Players[1]) + " bonus=" + ctx.Vars.ManaBonus(1) + "}"; }
    static int LogIdx(BattleContext ctx, int from, string needle) { for (int i = Math.Max(0, from); i < ctx.Events.Count; i++) { string s = ctx.Events[i]; if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) return i; } return -1; }
    static int CountLog(BattleContext ctx, int from, string needle) { int n = 0; for (int i = Math.Max(0, from); i < ctx.Events.Count; i++) { string s = ctx.Events[i]; if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) n++; } return n; }
    static string Tail(BattleContext ctx, int from, int max = 8) { var sb = new StringBuilder(); for (int i = Math.Max(0, from); i < ctx.Events.Count && i < from + max; i++) { string s = ctx.Events[i] ?? ""; if (s.Length > 300) s = s.Substring(0, 300); sb.Append(" || E").Append(i).Append(' ').Append(s); } return sb.ToString(); }
    static bool Empty(RuleCore.AtomRowComposerSnapshot[] a) { return a == null || a.Length == 0; }

    // ── 合成 truth DTO（不写 truth 文件；只给 handler 纯解码）────────────────────────────────────────────────
    static CardAbilitiesTruth.ManaBuffDto M(int amount, int friendly, int enemy, int create, int refill, int eot, int psychic, int plasma, int spirit, int faith, int quest)
    {
        return new CardAbilitiesTruth.ManaBuffDto { manaAmount = amount, friendlyPlayer = friendly, enemyPlayer = enemy, createMana = create, refillMana = refill, untilEndOfTurn = eot, psychicMana = psychic, plasmaMana = plasma, spiritStoneMana = spirit, faithMana = faith, questPoints = quest };
    }
    static CardAbilitiesTruth.LogicDto L(CardAbilitiesTruth.ManaBuffDto m)
    {
        return new CardAbilitiesTruth.LogicDto { chosenAbility = 60, playersAffected = 10, targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 20 }, manaBuff = m };
    }
    static string Dec(CardAbilitiesTruth.LogicDto lg, out string why) { return RuleCore.StructuredAtomRowComposerManaDecodeForTest(lg, out why); }
    static bool Acc(string dec, string why, string head)
    {
        return dec != null && dec.StartsWith("Accepted|", StringComparison.Ordinal) && (head == null || dec.IndexOf(head, StringComparison.Ordinal) >= 0);
    }
    static bool Rej(string dec, string why, string whyNeedle)
    {
        return dec == "Rejected" && why != null && (whyNeedle == null || why.IndexOf(whyNeedle, StringComparison.Ordinal) >= 0);
    }
    static CardAbilitiesTruth.LogicDto TruthLg(string id, int ab, int lg)
    {
        var tc = CardAbilitiesTruth.Find(id);
        return tc != null && tc.abilities != null && ab >= 0 && ab < tc.abilities.Length && tc.abilities[ab] != null && tc.abilities[ab].logic != null && lg >= 0 && lg < tc.abilities[ab].logic.Length ? tc.abilities[ab].logic[lg] : null;
    }

    /// <summary>在内存临时把一张真卡 (0,0) 的 truth DTO 与运行期 AbilityManaBuffSpec 同时改成给定旗标 → 走产品同一 truth 解码 + handler.ExecuteRow → finally 逐字段还原。
    /// 返回原语 fired（已结算侧数）；restored=还原核对（truth 与 runtime 都回到调用前值且二者相等）。</summary>
    static int SynMut(BattleContext ctx, int owner, CardDef card, CardAbilitiesTruth.LogicDto lg, int amount, int fr, int en, int cr, int rf, int eot, out string why, out bool restored)
    {
        why = null; restored = false;
        var t = lg != null ? lg.manaBuff : null; var r = card != null ? card.AbilityManaBuffAt(0, 0) : null;
        if (t == null || r == null) { why = "fixture missing truth/runtime manaBuff"; return -1; }
        int tA = t.manaAmount, tF = t.friendlyPlayer, tE = t.enemyPlayer, tC = t.createMana, tR = t.refillMana, tO = t.untilEndOfTurn;
        int rA = r.ManaAmount, rF = r.FriendlyPlayer, rE = r.EnemyPlayer, rC = r.CreateMana, rR = r.RefillMana, rO = r.UntilEndOfTurn;
        int fired;
        try
        {
            t.manaAmount = amount; t.friendlyPlayer = fr; t.enemyPlayer = en; t.createMana = cr; t.refillMana = rf; t.untilEndOfTurn = eot;
            r.ManaAmount = amount; r.FriendlyPlayer = fr; r.EnemyPlayer = en; r.CreateMana = cr; r.RefillMana = rf; r.UntilEndOfTurn = eot;
            fired = RuleCore.StructuredAtomRowComposerManaExecuteTruthRowForTest(ctx, owner, card, 0, 0, out why);
        }
        finally
        {
            t.manaAmount = tA; t.friendlyPlayer = tF; t.enemyPlayer = tE; t.createMana = tC; t.refillMana = tR; t.untilEndOfTurn = tO;
            r.ManaAmount = rA; r.FriendlyPlayer = rF; r.EnemyPlayer = rE; r.CreateMana = rC; r.RefillMana = rR; r.UntilEndOfTurn = rO;
        }
        restored = t.manaAmount == tA && t.friendlyPlayer == tF && t.enemyPlayer == tE && t.createMana == tC && t.refillMana == tR && t.untilEndOfTurn == tO
                && r.ManaAmount == rA && r.FriendlyPlayer == rF && r.EnemyPlayer == rE && r.CreateMana == rC && r.RefillMana == rR && r.UntilEndOfTurn == rO;
        return fired;
    }

    // ==================================================================================================
    //  A · LIVE：引擎池 ca60 行 create/refill/untilEot 组合分布 · Accepted/Rejected 不变 · 自然认领 Δ0
    // ==================================================================================================
    static void SectionLive(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        int rows = 0, acc = 0, rej = 0, other = 0;
        int cr1 = 0, rf1 = 0, eot1 = 0, crRf = 0, crRfNoHigher = 0, energyBranch = 0, energyCrOnly = 0, energyCrRf = 0, energyRfOnly = 0, energyEot = 0, higherCrRf = 0, higherCrOnly = 0, higherRfOnly = 0;
        int nSpirit = 0, nFaith = 0, nQuest = 0, nCrOnly = 0, nCrRf = 0, nRfOnly = 0;
        var acceptedCards = new HashSet<string>(); var rejReasons = new List<string>();
        for (int i = 0; i < pool.Count; i++)
        {
            var c = pool[i]; if (c == null) continue;
            var tc = CardAbilitiesTruth.Find(c.Id); if (tc == null || tc.abilities == null) continue;
            for (int ai = 0; ai < tc.abilities.Length; ai++)
            {
                var ab = tc.abilities[ai]; if (ab == null || ab.logic == null) continue;
                for (int li = 0; li < ab.logic.Length; li++)
                {
                    var lg = ab.logic[li]; if (lg == null || lg.chosenAbility != 60) continue;
                    var mb = lg.manaBuff ?? new CardAbilitiesTruth.ManaBuffDto();
                    rows++;
                    string why; string dec = Dec(lg, out why);
                    if (dec.StartsWith("Accepted|", StringComparison.Ordinal)) { acc++; acceptedCards.Add(c.Id); }
                    else if (dec == "Rejected") { rej++; rejReasons.Add(c.Id + "(" + ai + "," + li + ")"); }
                    else other++;
                    bool higher = mb.spiritStoneMana != 0 || mb.faithMana != 0 || mb.questPoints != 0;
                    if (mb.spiritStoneMana != 0) nSpirit++; if (mb.faithMana != 0) nFaith++; if (mb.questPoints != 0) nQuest++;
                    if (mb.createMana != 0) cr1++; if (mb.refillMana != 0) rf1++; if (mb.untilEndOfTurn != 0) eot1++;
                    if (mb.createMana != 0 && mb.refillMana != 0) { crRf++; if (!higher) crRfNoHigher++; else higherCrRf++; }
                    if (!higher)
                    {
                        energyBranch++;
                        if (mb.createMana != 0 && mb.refillMana != 0) energyCrRf++;
                        else if (mb.createMana != 0) energyCrOnly++;
                        else if (mb.refillMana != 0) energyRfOnly++;
                        if (mb.untilEndOfTurn != 0) energyEot++;
                    }
                    else if (mb.createMana != 0) higherCrOnly++;
                    else if (mb.refillMana != 0) higherRfOnly++;
                    if (higher) { }
                    else if (mb.createMana != 0 && mb.refillMana != 0) nCrRf++;
                    else if (mb.createMana != 0) nCrOnly++;
                    else if (mb.refillMana != 0) nRfOnly++;
                }
            }
        }
        R.Ok(rows == 51 && acc == 36 && rej == 15 && other == 0 && acceptedCards.Count == 32, "live.pool.ca60Rows51.cards44.accepted36.rejected15.notMine0.acceptedCards32.sameAsS509",
            "rows=" + rows + " acc=" + acc + " rej=" + rej + " other=" + other + " accCards=" + acceptedCards.Count + " rejected=" + string.Join(",", rejReasons.ToArray()));
        R.Ok(cr1 == 15 && rf1 == 10 && eot1 == 0 && crRf == 3 && crRfNoHigher == 0 && higherCrRf == 3 && nSpirit == 4 && nFaith == 13 && nQuest == 26,
            "live.pool.flagDistribution.create15.refill10.untilEot0.createAndRefill3(allSpiritDominant).spirit4.faith13.quest26", "cr=" + cr1 + " rf=" + rf1 + " eot=" + eot1 + " cr&rf=" + crRf + " noHigher=" + crRfNoHigher + " higher=" + higherCrRf + " spi=" + nSpirit + " fai=" + nFaith + " que=" + nQuest);
        R.Ok(energyBranch == 8 && energyCrOnly == 1 && energyCrRf == 0 && energyRfOnly == 7 && energyEot == 0 && higherCrOnly == 14 && higherRfOnly == 0,
            "live.pool.ordinaryEnergyBranch.rows8.createOnly1.createAndRefill0.refillOnly7.untilEot0.higherDominantCreateOnly14", "energy=" + energyBranch + " crOnly=" + energyCrOnly + " crRf=" + energyCrRf + " rfOnly=" + energyRfOnly + " eot=" + energyEot + " higherCrOnly=" + higherCrOnly + " higherRfOnly=" + higherRfOnly);
        // 关键 Δ0：池内 (create=1∧refill=1 且无更高资源) 与 untilEot≠0 的活性行都是 0 行；新放开的形状在 live truth 无一行命中 ⇒ 没有任何行的 Accepted/Rejected 归类改变。
        R.Ok(crRfNoHigher == 0 && eot1 == 0, "live.delta0.noLiveRowInNewlyUnfrozenShapes.energyCreateAndRefill0.untilEotNonzero0", "energyCrRf=" + energyCrRf + " eot1=" + eot1);
        // 唯一带 create∧refill 的 3 行（ASH55/ASH51/PathOfTheSeer）都在 spiritStoneMana 主导支：原版该支先返回不读 create/refill；改前改后 Accepted 与否逐行相同（前二 Accepted；第三仍因 targetCriteria ta0+flags 被拒）。
        string w; string d55 = RuleCore.StructuredAtomRowComposerManaDecodeForTest(TruthLg(IdAsh55, 0, 0), out w);
        string d51 = RuleCore.StructuredAtomRowComposerManaDecodeForTest(TruthLg(IdAsh51, 0, 0), out w);
        string dp = RuleCore.StructuredAtomRowComposerManaDecodeForTest(TruthLg(IdPathOfSeer, 0, 2), out w); string wp = w;
        R.Ok(Acc(d55, null, "create=1;refill=1;eot=0;") && d55.Contains("branch=spirit") && Acc(d51, null, "create=1;refill=1;eot=0;") && d51.Contains("branch=spirit") && Rej(dp, wp, "targetCriteria 不在"),
            "live.createAndRefillRows3.allSpiritDominant.inertBits.ASH55_ASH51AcceptedAsBefore.PathOfTheSeerStillRejectedTargetCriteria", "ASH55=" + d55 + " | ASH51=" + d51 + " | PathOfTheSeer=" + dp + " why=" + wp);
        R.Ok(AllZero(Now()), "live.poolScan.readonly.zeroCountersZeroDrift", KD(Now(), Now()));

        // 会话511 最小原位适配（Wave4 合并世界实测）：自然认领集合 16→20 卡（+SOR60 圣火[AddStats/AddStats/LineA.BuffMana]、+27a4b748…/SAU41/SAU49[LineA.Reanimate]）；
        // 带 LineA.BuffMana 卡 3→4：DA41[Heal/BuffMana]、DA58[Destroy/BuffMana×2]、DA59[BuffMana×2]、SOR60[AddStats/AddStats/BuffMana]（SOR60 由 ta113 督军相邻适配器合入后整卡闭合）。本线原语只改执行语义（filled=true / untilEndOfTurn 槽），不改认领面。
        var ids = new List<string>(); var infos = new List<string>(); int carriers = 0;
        for (int i = 0; i < pool.Count; i++)
        {
            var c = pool[i]; if (c == null) continue;
            if (!RuleCore.StructuredAtomOwnsRowComposerTacticForTest(c)) continue;
            ids.Add(c.Id);
            var sn = RuleCore.StructuredAtomRowComposerSnapshotForTest(c);
            string ks = sn != null && sn.Length == 1 && sn[0].StepKinds != null ? string.Join("/", sn[0].StepKinds) : "?";
            infos.Add(c.Id + "[" + ks + "]");
            if (ks.IndexOf("LineA.BuffMana", StringComparison.Ordinal) >= 0) carriers++;
        }
        ids.Sort(StringComparer.Ordinal); infos.Sort(StringComparer.Ordinal);
        // 会话512 最小原位适配（Wave4 summonbuff 合并实测）：自然认领 20→23 卡（+9c3562ff…/SAU46/e59ac9e4…）；带 LineA.BuffMana 卡仍 4（DA41/DA58/DA59/SOR60，新 3 卡不带 BuffMana）。
        // 会话513 最小原位适配（s512 三线合并实测）：自然认领 23→50 卡；带 LineA.BuffMana 卡仍 4（DA41/DA58/DA59/SOR60）。
        // 会话514 最小原位适配（最终合并实测，damage2b 卡闸只收单 ability 整卡后）：自然认领 50→55 卡（+SAU56/GOF99/ASH36/7c45a641…/UM62，见 B520 注释；8901e35c… 多 ability 让路旧路不在集内）；5 张新卡 kinds 均不含 LineA.BuffMana，携带者仍 DA41/DA58/DA59/SOR60 恰 4 张（carriers==4 逐格不变）。仍精确硬钉。
        string[] claim = { "24fcaf45556573549b922c06cad3aa2c", "27a4b748a7bf358499f038aa09895ead", "3e99603a7b7b2c54c8f1ad40250ee2ae", "453b0e8f88e094a17866a6979f389ef5", "461354d98aa5e3142afa4eb4922e5456", "468db99b4b10d0745bab346df37d3fb2", "508002f5d7ee54f4686aefa2e6adce41", "55b8e3d2040f86d4190ffb1a91abb5ed", "708c0306e73fd494eb0f718ddaeea48a", "760bd3afde513774d96d6492f995fd37", "7c45a641ec845994097d185af58715f6", "8425b809e9e64e24f9035f709f5aaee4", "9c3562ffa183ede41b1626d9c9dc1e2f", "9e0eecf8cb9a8df49bf18cc5d9051109", "9f4e1b7ea9f00da458c6a859a4e958c8", "9f75a6fe11922eb409ffbad4ecdeb405", "AM39", "AM47", "ASH36", "ASH39", "ASH49", "ASH50", "ASH53", "BL44", "BL52", "DA41", "DA58", "DA59", "EC37", "EC40", "GOF30", "GOF32", "GOF35", "GOF36", "GOF44", "GOF53", "GOF99", "GSC40", "GSC59", "SAU41", "SAU43", "SAU46", "SAU49", "SAU56", "SAU58", "SOR46", "SOR52", "SOR58", "SOR60", "SOR61", "SOR75", "TAU45", "TL43", "TL45", "TL46", "UM34", "UM37", "UM39", "UM42", "UM54", "UM62", "a84a5b49f0ca9144585058db6987c2a0", "b14d1db2b0730d649b3bec35af100363", "b3dce3f10cc118541910156ec8da1d9b", "c4ff279078605aa42942c8dd16b77147", "cbc9d98e39cc7fb4fa6f94c7e69bda18", "cc11838649ff68a40b7d5d2b9fccd2bc", "d3e99cb18b8cbba4081486f57f510f75", "dcbd28525888ce54aaa93a47ba4de1e6", "e3b5735d801fcbd49aa8d3975a5b0c31", "e3d67d86f73f7564eb0bf886ec848af6", "e59ac9e46f4ea804784e954c3b820e77", "e874c2bd84895e64694daa44bd5fd5c2", "ef596edae1828bd46bfc4348535a3acc", "f45dd53721b645b4ab45d334edb986af", "f8260229254a09746af6d9ff7a9b0b54" };
        R.Ok(ids.Count == claim.Length && string.Join(",", ids.ToArray()) == string.Join(",", claim) && carriers == 4, "live.naturalClaim.exact58InS515MergeWorld.buffManaCarriersStill4DA41_DA58_DA59_SOR60", "n=" + ids.Count + " carriers=" + carriers + " ids=" + string.Join(",", ids.ToArray()));
        R.Ok(KnownBoundaryDrift2Only(Now()), "live.naturalClaimScan.readonly.zeroCountersZeroDrift", KD(Now(), Now()));
    }

    // ==================================================================================================
    //  B · DECODE_SYNTH：新放开形状正例 · 仍冻结负例 · 非 ca60 NotMine（纯 DTO；零计数）
    // ==================================================================================================
    static void SectionDecode(OwnerAssertReporter R)
    {
        ResetMine();
        string w, d;
        // NotMine：非 ca60 永不归本 handler（含带 create/refill/eot 的合成载荷）
        int[] notMine = { 0, 10, 20, 30, 40, 50, 70, 100, 110, 130, 340 };
        int nmOk = 0; var nmBad = new List<string>();
        foreach (int ca in notMine) { var lg = L(M(1, 1, 0, 1, 1, 1, 0, 0, 0, 0, 0)); lg.chosenAbility = ca; d = Dec(lg, out w); if (d == "NotMine") nmOk++; else nmBad.Add(ca + "=" + d); }
        R.Ok(nmOk == notMine.Length, "synth.notMine.nonCa60.allOtherCaValuesYieldNotMine", "ok=" + nmOk + "/" + notMine.Length + " bad=" + string.Join(",", nmBad.ToArray()));

        // 新放开 ①：普通法力 create=1 ∧ refill=1（filledMana=true）——friendly / enemy / both / amount 多点
        d = Dec(L(M(1, 1, 0, 1, 1, 0, 0, 0, 0, 0, 0)), out w); R.Ok(Acc(d, w, "amount=1;friendly=1;enemy=0;create=1;refill=1;eot=0;") && d.Contains("branch=create") && d.Contains("spirit=0;faith=0;quest=0"), "synth.acc.create1Refill1.eot0.friendlyOnly.energyCreateBranch", d + " | " + w);
        d = Dec(L(M(1, 0, 1, 1, 1, 0, 0, 0, 0, 0, 0)), out w); R.Ok(Acc(d, w, "friendly=0;enemy=1;create=1;refill=1;eot=0;") && d.Contains("branch=create"), "synth.acc.create1Refill1.eot0.enemyOnly", d + " | " + w);
        d = Dec(L(M(2, 1, 1, 1, 1, 0, 0, 0, 0, 0, 0)), out w); R.Ok(Acc(d, w, "amount=2;friendly=1;enemy=1;create=1;refill=1;eot=0;") && d.Contains("branch=create"), "synth.acc.amount2.create1Refill1.eot0.bothSides", d + " | " + w);
        // 新放开 ②：untilEndOfTurn=1 —— create 支四种 (refill,eot) 组合全收；refill-only / spirit / faith / quest 支惰性收
        d = Dec(L(M(1, 1, 0, 1, 0, 1, 0, 0, 0, 0, 0)), out w); R.Ok(Acc(d, w, "amount=1;friendly=1;enemy=0;create=1;refill=0;eot=1;") && d.Contains("branch=create"), "synth.acc.create1Refill0.eot1.friendly.tempSlotNotFilled", d + " | " + w);
        d = Dec(L(M(1, 1, 0, 1, 1, 1, 0, 0, 0, 0, 0)), out w); R.Ok(Acc(d, w, "amount=1;friendly=1;enemy=0;create=1;refill=1;eot=1;") && d.Contains("branch=create"), "synth.acc.create1Refill1.eot1.friendly.tempSlotFilled", d + " | " + w);
        d = Dec(L(M(1, 0, 1, 1, 1, 1, 0, 0, 0, 0, 0)), out w); R.Ok(Acc(d, w, "friendly=0;enemy=1;create=1;refill=1;eot=1;") && d.Contains("branch=create"), "synth.acc.create1Refill1.eot1.enemyOnly", d + " | " + w);
        d = Dec(L(M(2, 1, 1, 1, 0, 1, 0, 0, 0, 0, 0)), out w); R.Ok(Acc(d, w, "amount=2;friendly=1;enemy=1;create=1;refill=0;eot=1;") && d.Contains("branch=create"), "synth.acc.amount2.create1Refill0.eot1.bothSides", d + " | " + w);
        d = Dec(L(M(3, 1, 1, 1, 1, 1, 0, 0, 0, 0, 0)), out w); R.Ok(Acc(d, w, "amount=3;friendly=1;enemy=1;create=1;refill=1;eot=1;") && d.Contains("branch=create"), "synth.acc.amount3.create1Refill1.eot1.bothSides", d + " | " + w);
        d = Dec(L(M(1, 1, 0, 0, 1, 1, 0, 0, 0, 0, 0)), out w); R.Ok(Acc(d, w, "create=0;refill=1;eot=1;") && d.Contains("branch=refill"), "synth.acc.refillOnly.eot1.friendly.inertUntilEotNotReadByRefillOneMana", d + " | " + w);
        d = Dec(L(M(2, 0, 1, 0, 1, 1, 0, 0, 0, 0, 0)), out w); R.Ok(Acc(d, w, "amount=2;friendly=0;enemy=1;create=0;refill=1;eot=1;") && d.Contains("branch=refill"), "synth.acc.refillOnly2.eot1.enemyOnly", d + " | " + w);
        d = Dec(L(M(1, 1, 0, 0, 1, 1, 0, 0, 1, 0, 0)), out w); R.Ok(Acc(d, w, "create=0;refill=1;eot=1;") && d.Contains("spirit=1") && d.Contains("branch=spirit"), "synth.acc.spiritDominant.eot1.inertStoredNotApplied", d + " | " + w);
        d = Dec(L(M(1, 1, 0, 1, 1, 1, 0, 0, 1, 0, 0)), out w); R.Ok(Acc(d, w, "create=1;refill=1;eot=1;") && d.Contains("spirit=1") && d.Contains("branch=spirit"), "synth.acc.spiritDominant.create1Refill1Eot1.allLowerBitsInert", d + " | " + w);
        d = Dec(L(M(1, 1, 0, 1, 0, 1, 0, 0, 0, 1, 0)), out w); R.Ok(Acc(d, w, "create=1;refill=0;eot=1;") && d.Contains("faith=1") && d.Contains("branch=faith"), "synth.acc.faithDominant.create1Eot1.lowerBitsInert", d + " | " + w);
        d = Dec(L(M(1, 0, 1, 0, 0, 1, 0, 0, 0, 0, 1)), out w); R.Ok(Acc(d, w, "friendly=0;enemy=1;create=0;refill=0;eot=1;") && d.Contains("quest=1;branch=quest"), "synth.acc.questDominant.eot1OnlyLowerBit.inert", d + " | " + w);

        // 仍冻结负例（原版不读的死位 psychic/plasma 仍保守拒认；旗标域/无活性位/收件方/数量边界全保持）
        d = Dec(L(M(1, 1, 0, 1, 1, 0, 1, 0, 0, 0, 0)), out w); R.Ok(Rej(d, w, "psychicMana/plasmaMana"), "synth.rej.psychic1.withCreateRefill.stillFrozenDeadBit", d + " | " + w);
        d = Dec(L(M(1, 1, 0, 1, 1, 1, 0, 1, 0, 0, 0)), out w); R.Ok(Rej(d, w, "psychicMana/plasmaMana"), "synth.rej.plasma1.withCreateRefillEot.stillFrozenDeadBit", d + " | " + w);
        d = Dec(L(M(1, 1, 0, 1, 0, 2, 0, 0, 0, 0, 0)), out w); R.Ok(Rej(d, w, "∉{0,1}"), "synth.rej.untilEot2.notBool", d + " | " + w);
        d = Dec(L(M(1, 1, 0, 1, 2, 0, 0, 0, 0, 0, 0)), out w); R.Ok(Rej(d, w, "∉{0,1}"), "synth.rej.refill2.notBool", d + " | " + w);
        d = Dec(L(M(1, 1, 0, 2, 1, 0, 0, 0, 0, 0, 0)), out w); R.Ok(Rej(d, w, "∉{0,1}"), "synth.rej.create2.notBool", d + " | " + w);
        d = Dec(L(M(1, 1, 0, 0, 0, 1, 0, 0, 0, 0, 0)), out w); R.Ok(Rej(d, w, "无生效位"), "synth.rej.noActiveBit.untilEot1AloneNoOpNeverRead", d + " | " + w);
        d = Dec(L(M(1, 0, 0, 1, 1, 1, 0, 0, 0, 0, 0)), out w); R.Ok(Rej(d, w, "无收件方"), "synth.rej.noRecipient.createRefillEot.friendly0Enemy0", d + " | " + w);
        d = Dec(L(M(0, 1, 0, 1, 1, 1, 0, 0, 0, 0, 0)), out w); R.Ok(Rej(d, w, "≤0"), "synth.rej.amountZero.createRefillEot.notInFixedPositiveAtom", d + " | " + w);
        d = Dec(L(M(-1, 1, 0, 1, 1, 1, 0, 0, 0, 0, 0)), out w); R.Ok(Rej(d, w, "≤0"), "synth.rej.amountNegative.createRefillEot.decrementLoopNotInFixedPositiveAtom", d + " | " + w);
        d = Dec(L(null), out w); R.Ok(Rej(d, w, "缺席/全中性"), "synth.rej.manaBuffNull", d + " | " + w);
        d = Dec(L(M(0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0)), out w); R.Ok(Rej(d, w, "缺席/全中性"), "synth.rej.manaBuffAllZero", d + " | " + w);
        var lgFm = L(M(1, 1, 0, 1, 1, 1, 0, 0, 0, 0, 0)); lgFm.furtherMultiplier = 1; d = Dec(lgFm, out w); R.Ok(Rej(d, w, "furtherMultiplier=1"), "synth.rej.furtherMultiplier1.withNewShape.dynamicAmountStillFrozen", d + " | " + w);
        var lgMul = L(M(1, 1, 0, 1, 1, 1, 0, 0, 0, 0, 0)); lgMul.multiplier = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 150, friendlyUnits = 1, includeMinions = 1 }; d = Dec(lgMul, out w); R.Ok(Rej(d, w, "multiplier 非缺席"), "synth.rej.multiplierTa150.withNewShape.dynamicCountStillFrozen", d + " | " + w);
        var lgCh = L(M(1, 1, 0, 1, 1, 1, 0, 0, 0, 0, 0)); lgCh.chanceOfHappening = 50; d = Dec(lgCh, out w); R.Ok(Rej(d, w, "chanceOfHappening"), "synth.rej.chance50.withNewShape.stillFrozen", d + " | " + w);
        var lgTa = L(M(1, 1, 0, 1, 1, 1, 0, 0, 0, 0, 0)); lgTa.targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 30 }; d = Dec(lgTa, out w); R.Ok(Rej(d, w, "targetCriteria 不在"), "synth.rej.targetCriteriaTa30.withNewShape.stillFrozen", d + " | " + w);

        // 旧正例不回归（live truth 代表：refill-only / create-only / spirit>faith>quest / 休眠残键只读）
        var lgR = L(M(1, 1, 0, 0, 1, 0, 0, 0, 0, 0, 0)); lgR.damage = new CardAbilitiesTruth.DamageDto { minDamage = 2, maxDamage = 2, damageType = 0, valueOptions = 0 };
        d = Dec(lgR, out w); R.Ok(Acc(d, w, "create=0;refill=1;eot=0;") && d.Contains("branch=refill") && d.Contains("dormantDamage=2;"), "synth.old.refillOnlyWithDormantDamage.readonlyStillAccepted", d + " | " + w);
        R.Ok(KnownBoundaryDrift2Only(Now()), "decodeSynth.zeroCountersZeroDrift", KD(Now(), Now()));
    }

    // ==================================================================================================
    //  C · PRIM_BOUNDARY：新原语逐点边界（真卡 DA61 真读真执行；内存改旗标 finally 还原）
    // ==================================================================================================
    static void SectionPrimitive(OwnerAssertReporter R, List<CardDef> pool)
    {
        var da61 = Get(pool, IdDa61); var t61 = TruthLg(IdDa61, 0, 0); var ash55 = Get(pool, IdAsh55); var t55 = TruthLg(IdAsh55, 0, 0);
        if (da61 == null || t61 == null || t61.manaBuff == null || da61.AbilityManaBuffAt(0, 0) == null || ash55 == null || t55 == null || t55.manaBuff == null || ash55.AbilityManaBuffAt(0, 0) == null)
        { R.Ok(false, "prim.fixture.present", "DA61/ASH55 truth/runtime missing"); return; }
        string why; bool restored;

        // S1 create=1 refill=1 eot=0 friendly：filled=true → 上限 +1 且当前 +1；永久（ManaBonus +1）；槽 0
        ResetMine(); var ctx = Ctx(pool, SeedBase + 1); var p0 = ctx.Players[0]; var p1 = ctx.Players[1];
        p0.Energy = 2; p0.MaxEnergy = 3; p0.UntilEndOfTurnMana = 0; p1.Energy = 4; p1.MaxEnergy = 6; p1.UntilEndOfTurnMana = 0;
        int b0 = ctx.Vars.ManaBonus(0), b1 = ctx.Vars.ManaBonus(1), ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; Kit k0 = Now();
        int fired = SynMut(ctx, 0, da61, t61, 1, 1, 0, 1, 1, 0, out why, out restored); var k1 = Now();
        R.Ok(restored && fired == 1 && why == null && p0.Energy == 3 && p0.MaxEnergy == 4 && p0.UntilEndOfTurnMana == 0 && ctx.Vars.ManaBonus(0) == b0 + 1 && p1.Energy == 4 && p1.MaxEnergy == 6 && p1.UntilEndOfTurnMana == 0 && ctx.Vars.ManaBonus(1) == b1,
            "prim.S1.create1Refill1.eot0.friendly.E2of3.to3of4.maxPlus1currentPlus1.permanentBonusPlus1.slot0.enemyUntouched.truthRuntimeRestored", "fired=" + fired + " why=" + why + " restored=" + restored + " " + Pools(ctx));
        R.Ok(ManaOnly(k0, k1, 1, 1, 0, 0, 0, 1, 0) && ctx.RandomNumbersIndex == ri0 && LogIdx(ctx, ev0, "AddNewMana ×1（filledMana=True · untilEndOfTurn=False）") >= 0 && CountLog(ctx, ev0, "LineA.BuffMana") >= 1 && CountLog(ctx, ev0, "`chosenAbility 60`（buffMana）⇒ 1 侧结算") >= 1,
            "prim.S1.counters.manaRows1Applied1CreateSides1.kernelNineAndOldZero.createBranchNotRefill.zeroRng.viaHandlerAndB115ToNewPrimitive", KD(k0, k1) + " logHit=" + LogIdx(ctx, ev0, "AddNewMana ×1（filledMana=True · untilEndOfTurn=False）") + " rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " tail=" + Tail(ctx, ev0, 6));

        // S2 满上限时 filled=true 仍 +1（totalMana 先 ++ 再比较 unused < total ⇒ E=oldTotal < oldTotal+1 恒真）
        ResetMine(); ctx = Ctx(pool, SeedBase + 2); p0 = ctx.Players[0]; p0.Energy = 3; p0.MaxEnergy = 3; p0.UntilEndOfTurnMana = 0; b0 = ctx.Vars.ManaBonus(0); ri0 = ctx.RandomNumbersIndex; k0 = Now();
        fired = SynMut(ctx, 0, da61, t61, 1, 1, 0, 1, 1, 0, out why, out restored); k1 = Now();
        R.Ok(restored && fired == 1 && p0.Energy == 4 && p0.MaxEnergy == 4 && p0.UntilEndOfTurnMana == 0 && ctx.Vars.ManaBonus(0) == b0 + 1 && ManaOnly(k0, k1, 1, 1, 0, 0, 0, 1, 0) && ctx.RandomNumbersIndex == ri0,
            "prim.S2.create1Refill1.eot0.atCap.E3of3.to4of4.filledRaisesCurrentEvenWhenWasFull", "fired=" + fired + " why=" + why + " restored=" + restored + " " + Pools(ctx) + " " + KD(k0, k1));

        // S3 create=1 refill=0 eot=0 friendly（旧 live DA61 形状回归）：上限 +1 永久、当前不动、槽 0
        ResetMine(); ctx = Ctx(pool, SeedBase + 3); p0 = ctx.Players[0]; p0.Energy = 2; p0.MaxEnergy = 3; p0.UntilEndOfTurnMana = 0; b0 = ctx.Vars.ManaBonus(0); ri0 = ctx.RandomNumbersIndex; k0 = Now();
        fired = SynMut(ctx, 0, da61, t61, 1, 1, 0, 1, 0, 0, out why, out restored); k1 = Now();
        R.Ok(restored && fired == 1 && why == null && p0.Energy == 2 && p0.MaxEnergy == 4 && p0.UntilEndOfTurnMana == 0 && ctx.Vars.ManaBonus(0) == b0 + 1 && ManaOnly(k0, k1, 1, 1, 0, 0, 0, 1, 0) && ctx.RandomNumbersIndex == ri0,
            "prim.S3.create1Refill0.eot0.friendly.deltaUnchanged.E2of3.stays2of4.permanentBonusPlus1", "fired=" + fired + " why=" + why + " restored=" + restored + " " + Pools(ctx) + " " + KD(k0, k1));

        // S4 create=1 refill=0 eot=1 friendly：临时槽不填充 → 上限 +1、当前不动；UntilEotMana=1；ManaBonus 不动（限时，不是永久）
        ResetMine(); ctx = Ctx(pool, SeedBase + 4); p0 = ctx.Players[0]; p1 = ctx.Players[1]; p0.Energy = 2; p0.MaxEnergy = 3; p0.UntilEndOfTurnMana = 0; p1.Energy = 4; p1.MaxEnergy = 6; b0 = ctx.Vars.ManaBonus(0); b1 = ctx.Vars.ManaBonus(1); ri0 = ctx.RandomNumbersIndex; ev0 = ctx.Events.Count; k0 = Now();
        fired = SynMut(ctx, 0, da61, t61, 1, 1, 0, 1, 0, 1, out why, out restored); k1 = Now();
        R.Ok(restored && fired == 1 && why == null && p0.Energy == 2 && p0.MaxEnergy == 4 && p0.UntilEndOfTurnMana == 1 && ctx.Vars.ManaBonus(0) == b0 && p1.Energy == 4 && p1.MaxEnergy == 6 && p1.UntilEndOfTurnMana == 0 && ctx.Vars.ManaBonus(1) == b1 && ManaOnly(k0, k1, 1, 1, 0, 0, 0, 1, 0) && ctx.RandomNumbersIndex == ri0,
            "prim.S4.create1Refill0.eot1.friendly.E2of3.stays2of4.untilEotMana0to1.ManaBonusUnchanged.notPermanent", "fired=" + fired + " why=" + why + " restored=" + restored + " " + Pools(ctx) + " " + KD(k0, k1));
        R.Ok(LogIdx(ctx, ev0, "AddNewMana ×1（filledMana=False · untilEndOfTurn=True）") >= 0, "prim.S4.log.filledFalseUntilEotTrue", Tail(ctx, ev0, 5));

        // S5 create=1 refill=1 eot=1 friendly：filled=true + 限时 → 当前 +1、上限 +1、槽 +1、ManaBonus 不动
        ResetMine(); ctx = Ctx(pool, SeedBase + 5); p0 = ctx.Players[0]; p0.Energy = 2; p0.MaxEnergy = 3; p0.UntilEndOfTurnMana = 0; b0 = ctx.Vars.ManaBonus(0); ri0 = ctx.RandomNumbersIndex; k0 = Now();
        fired = SynMut(ctx, 0, da61, t61, 1, 1, 0, 1, 1, 1, out why, out restored); k1 = Now();
        R.Ok(restored && fired == 1 && why == null && p0.Energy == 3 && p0.MaxEnergy == 4 && p0.UntilEndOfTurnMana == 1 && ctx.Vars.ManaBonus(0) == b0 && ManaOnly(k0, k1, 1, 1, 0, 0, 0, 1, 0) && ctx.RandomNumbersIndex == ri0,
            "prim.S5.create1Refill1.eot1.friendly.E2of3.to3of4.untilEotMana1.ManaBonusUnchanged", "fired=" + fired + " why=" + why + " restored=" + restored + " " + Pools(ctx) + " " + KD(k0, k1));

        // S6 amount=3 create=1 refill=1 eot=0：逐点三拍（每点 total++ 后比较）E1/M3 → 4/6，ManaBonus +3
        ResetMine(); ctx = Ctx(pool, SeedBase + 6); p0 = ctx.Players[0]; p0.Energy = 1; p0.MaxEnergy = 3; p0.UntilEndOfTurnMana = 0; b0 = ctx.Vars.ManaBonus(0); ri0 = ctx.RandomNumbersIndex; k0 = Now();
        fired = SynMut(ctx, 0, da61, t61, 3, 1, 0, 1, 1, 0, out why, out restored); k1 = Now();
        R.Ok(restored && fired == 1 && why == null && p0.Energy == 4 && p0.MaxEnergy == 6 && p0.UntilEndOfTurnMana == 0 && ctx.Vars.ManaBonus(0) == b0 + 3 && ManaOnly(k0, k1, 1, 1, 0, 0, 0, 1, 0) && ctx.RandomNumbersIndex == ri0,
            "prim.S6.amount3.create1Refill1.eot0.friendly.E1of3.to4of6.threePoints.maxPlus3currentPlus3.bonusPlus3.onerowOneside", "fired=" + fired + " why=" + why + " restored=" + restored + " " + Pools(ctx) + " " + KD(k0, k1));

        // S7 amount=2 create=1 refill=1 eot=1：两点都记槽 → 上限 +2、当前 +2、UntilEot=2、ManaBonus 不动
        ResetMine(); ctx = Ctx(pool, SeedBase + 7); p0 = ctx.Players[0]; p0.Energy = 1; p0.MaxEnergy = 3; p0.UntilEndOfTurnMana = 0; b0 = ctx.Vars.ManaBonus(0); ri0 = ctx.RandomNumbersIndex; k0 = Now();
        fired = SynMut(ctx, 0, da61, t61, 2, 1, 0, 1, 1, 1, out why, out restored); k1 = Now();
        R.Ok(restored && fired == 1 && why == null && p0.Energy == 3 && p0.MaxEnergy == 5 && p0.UntilEndOfTurnMana == 2 && ctx.Vars.ManaBonus(0) == b0 && ManaOnly(k0, k1, 1, 1, 0, 0, 0, 1, 0) && ctx.RandomNumbersIndex == ri0,
            "prim.S7.amount2.create1Refill1.eot1.friendly.E1of3.to3of5.untilEotMana2.ManaBonusUnchanged", "fired=" + fired + " why=" + why + " restored=" + restored + " " + Pools(ctx) + " " + KD(k0, k1));

        // S8 enemy-only create=1 refill=1 eot=0：施放方 seat0，收件人 = 1-owner = p1；p0 完全不动；p1 上限+1 当前+1 永久 ManaBonus+1
        ResetMine(); ctx = Ctx(pool, SeedBase + 8); p0 = ctx.Players[0]; p1 = ctx.Players[1]; p0.Energy = 2; p0.MaxEnergy = 3; p0.UntilEndOfTurnMana = 0; p1.Energy = 4; p1.MaxEnergy = 6; p1.UntilEndOfTurnMana = 0; b0 = ctx.Vars.ManaBonus(0); b1 = ctx.Vars.ManaBonus(1); ri0 = ctx.RandomNumbersIndex; k0 = Now();
        fired = SynMut(ctx, 0, da61, t61, 1, 0, 1, 1, 1, 0, out why, out restored); k1 = Now();
        R.Ok(restored && fired == 1 && why == null && p0.Energy == 2 && p0.MaxEnergy == 3 && p0.UntilEndOfTurnMana == 0 && ctx.Vars.ManaBonus(0) == b0 && p1.Energy == 5 && p1.MaxEnergy == 7 && p1.UntilEndOfTurnMana == 0 && ctx.Vars.ManaBonus(1) == b1 + 1 && ManaOnly(k0, k1, 1, 1, 0, 0, 0, 1, 0) && ctx.RandomNumbersIndex == ri0,
            "prim.S8.enemyOnly.create1Refill1.eot0.recipientIsP1.p1E4of6to5of7.bonus1Plus1.casterP0Untouched", "fired=" + fired + " why=" + why + " restored=" + restored + " " + Pools(ctx) + " " + KD(k0, k1));

        // S9 refill-only + untilEot=1（create=0）：原版 RefillOneMana 不读 untilEot ⇒ 只补当前、不建槽、不动上限/ManaBonus
        ResetMine(); ctx = Ctx(pool, SeedBase + 9); p0 = ctx.Players[0]; p1 = ctx.Players[1]; p0.Energy = 2; p0.MaxEnergy = 5; p0.UntilEndOfTurnMana = 0; p1.Energy = 1; p1.MaxEnergy = 4; b0 = ctx.Vars.ManaBonus(0); ri0 = ctx.RandomNumbersIndex; ev0 = ctx.Events.Count; k0 = Now();
        fired = SynMut(ctx, 0, da61, t61, 1, 1, 0, 0, 1, 1, out why, out restored); k1 = Now();
        R.Ok(restored && fired == 1 && why == null && p0.Energy == 3 && p0.MaxEnergy == 5 && p0.UntilEndOfTurnMana == 0 && ctx.Vars.ManaBonus(0) == b0 && p1.Energy == 1 && p1.MaxEnergy == 4 && ManaOnly(k0, k1, 1, 1, 0, 0, 0, 0, 1) && ctx.RandomNumbersIndex == ri0,
            "prim.S9.refillOnly.create0Refill1.eot1.E2of5to3of5.untilEotInert_slotStays0.maxAndBonusUnchanged.refillSides1.createSides0", "fired=" + fired + " why=" + why + " restored=" + restored + " " + Pools(ctx) + " " + KD(k0, k1));

        // S10 spirit-dominant + untilEot=1（ASH55 真行真卡仅把 untilEndOfTurn 改 1）：只加灵魂石；能量/上限/槽/ManaBonus 不动；无 AddNewMana 日志
        ResetMine(); ctx = Ctx(pool, SeedBase + 10); p0 = ctx.Players[0]; p1 = ctx.Players[1]; p0.SpiritStones = 1; p1.SpiritStones = 3; p0.Energy = 2; p0.MaxEnergy = 5; p0.UntilEndOfTurnMana = 0; p1.Energy = 1; p1.MaxEnergy = 2; b0 = ctx.Vars.ManaBonus(0); ri0 = ctx.RandomNumbersIndex; ev0 = ctx.Events.Count; k0 = Now();
        fired = SynMut(ctx, 0, ash55, t55, 2, 1, 0, 1, 1, 1, out why, out restored); k1 = Now();
        R.Ok(restored && fired == 1 && why == null && p0.SpiritStones == 3 && p1.SpiritStones == 3 && p0.Energy == 2 && p0.MaxEnergy == 5 && p0.UntilEndOfTurnMana == 0 && ctx.Vars.ManaBonus(0) == b0 && p1.Energy == 1 && p1.MaxEnergy == 2 && ManaOnly(k0, k1, 1, 1, 1, 0, 0, 0, 0) && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "AddNewMana ×") == 0,
            "prim.S10.spiritDominant.ASH55withEot1.onlySpirit1to3.untilEotInert_notCreative.noAddNewMana.noEnergyChange", "fired=" + fired + " why=" + why + " restored=" + restored + " " + Pools(ctx) + " " + KD(k0, k1) + " addLogs=" + CountLog(ctx, ev0, "AddNewMana ×"));
    }

    // ==================================================================================================
    //  D · EXPIRE：ExpireUntilEndOfTurnManaForTest 直接边界表（原版 OnTurnEnd 三笔：total-- / unused 夹到新上限 / untilEot=0）
    // ==================================================================================================
    static void SectionExpire(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        // a) 当前=上限=3、槽 2 → 上限 1、当前夹到 1、槽 0
        var ctx = Ctx(pool, SeedBase + 20); var p0 = ctx.Players[0]; var p1 = ctx.Players[1];
        p0.MaxEnergy = 3; p0.Energy = 3; p0.UntilEndOfTurnMana = 2; p1.MaxEnergy = 8; p1.Energy = 6; p1.UntilEndOfTurnMana = 1;
        int b0 = ctx.Vars.ManaBonus(0), b1 = ctx.Vars.ManaBonus(1), ri0 = ctx.RandomNumbersIndex; Kit k0 = Now();
        RuleCore.ExpireUntilEndOfTurnManaForTest(ctx, 0); var k1 = Now();
        R.Ok(p0.MaxEnergy == 1 && p0.Energy == 1 && p0.UntilEndOfTurnMana == 0 && p1.MaxEnergy == 8 && p1.Energy == 6 && p1.UntilEndOfTurnMana == 1 && ctx.Vars.ManaBonus(0) == b0 && ctx.Vars.ManaBonus(1) == b1 && ctx.RandomNumbersIndex == ri0 && ManaOnly(k0, k1, 0, 0, 0, 0, 0, 0, 0),
            "expire.a.max3cur3slot2.toMax1cur1slot0.unusedClampedDownToNewTotal.otherSideUntouched.bonusUntouched.zeroRng.zeroCounters", Pools(ctx) + " rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " " + KD(k0, k1));
        // b) 当前 1 < 新上限 3 → 当前保持 1（只往下夹、不跟着减）
        ctx = Ctx(pool, SeedBase + 21); p0 = ctx.Players[0]; p0.MaxEnergy = 5; p0.Energy = 1; p0.UntilEndOfTurnMana = 2;
        RuleCore.ExpireUntilEndOfTurnManaForTest(ctx, 0);
        R.Ok(p0.MaxEnergy == 3 && p0.Energy == 1 && p0.UntilEndOfTurnMana == 0, "expire.b.max5cur1slot2.toMax3curStays1slot0.unusedNotReduced", Pools(ctx));
        // c) 槽 5 > 上限 2：上限逐点 −1 到 0 即止（不再负）；当前 0；槽仍清 0
        ctx = Ctx(pool, SeedBase + 22); p0 = ctx.Players[0]; p0.MaxEnergy = 2; p0.Energy = 0; p0.UntilEndOfTurnMana = 5;
        RuleCore.ExpireUntilEndOfTurnManaForTest(ctx, 0);
        R.Ok(p0.MaxEnergy == 0 && p0.Energy == 0 && p0.UntilEndOfTurnMana == 0, "expire.c.slot5GtMax2.maxFloorsAt0.neverNegative.slotClearedFully", Pools(ctx));
        // d) 槽 0：恒等（不触碰旧值；旧流程零变化）
        ctx = Ctx(pool, SeedBase + 23); p0 = ctx.Players[0]; p0.MaxEnergy = 7; p0.Energy = 4; p0.UntilEndOfTurnMana = 0; b0 = ctx.Vars.ManaBonus(0);
        int ev0 = ctx.Events.Count; RuleCore.ExpireUntilEndOfTurnManaForTest(ctx, 0);
        R.Ok(p0.MaxEnergy == 7 && p0.Energy == 4 && p0.UntilEndOfTurnMana == 0 && ctx.Vars.ManaBonus(0) == b0 && ctx.Events.Count == ev0, "expire.d.slot0.noOp.identity.noLog", Pools(ctx) + " logsΔ=" + (ctx.Events.Count - ev0));
        // e) 槽 1、当前 5、上限 7 → 上限 6、当前 5 不越界
        ctx = Ctx(pool, SeedBase + 24); p0 = ctx.Players[0]; p0.MaxEnergy = 7; p0.Energy = 5; p0.UntilEndOfTurnMana = 1;
        RuleCore.ExpireUntilEndOfTurnManaForTest(ctx, 0);
        R.Ok(p0.MaxEnergy == 6 && p0.Energy == 5 && p0.UntilEndOfTurnMana == 0, "expire.e.max7cur5slot1.toMax6cur5slot0", Pools(ctx));
        // f) 槽 1、当前=上限 6 → 6/6 → 5/5
        ctx = Ctx(pool, SeedBase + 25); p0 = ctx.Players[0]; p0.MaxEnergy = 6; p0.Energy = 6; p0.UntilEndOfTurnMana = 1;
        RuleCore.ExpireUntilEndOfTurnManaForTest(ctx, 0);
        R.Ok(p0.MaxEnergy == 5 && p0.Energy == 5 && p0.UntilEndOfTurnMana == 0, "expire.f.max6cur6slot1.toMax5cur5slot0.dropsBoth", Pools(ctx));
        // g) 永久 ManaBonus 与限时槽分离：+2 永久 + 1 限时 = 当前上限含两笔；到期只收限时那 1 点，永久 2 点仍在，不重复扣
        ctx = Ctx(pool, SeedBase + 26); p0 = ctx.Players[0]; p0.MaxEnergy = 10; p0.Energy = 10; ctx.Vars.AddManaBonus(0, 2); p0.UntilEndOfTurnMana = 1;
        RuleCore.ExpireUntilEndOfTurnManaForTest(ctx, 0);
        R.Ok(p0.MaxEnergy == 9 && p0.Energy == 9 && p0.UntilEndOfTurnMana == 0 && ctx.Vars.ManaBonus(0) == 2, "expire.g.permanentBonus2PlusTemp1.expireRemovesOnlyTemp1.bonusStays2.max10to9", Pools(ctx));
        // h) 对 seat1 调用只动 seat1；seat0 的槽保留
        ctx = Ctx(pool, SeedBase + 27); p0 = ctx.Players[0]; p1 = ctx.Players[1]; p0.MaxEnergy = 4; p0.Energy = 2; p0.UntilEndOfTurnMana = 1; p1.MaxEnergy = 9; p1.Energy = 7; p1.UntilEndOfTurnMana = 3;
        RuleCore.ExpireUntilEndOfTurnManaForTest(ctx, 1);
        R.Ok(p0.MaxEnergy == 4 && p0.Energy == 2 && p0.UntilEndOfTurnMana == 1 && p1.MaxEnergy == 6 && p1.Energy == 6 && p1.UntilEndOfTurnMana == 0, "expire.h.seat1Only.p1Max9to6cur7clamped6.slot0.p0Untouched", Pools(ctx));
        R.Ok(KnownBoundaryDrift2Only(Now()), "expire.directTable.zeroCountersZeroDrift", KD(Now(), Now()));
    }

    // ==================================================================================================
    //  E · CROSSTURN：真 EndTurn / BeginTurn · 自己回合给的当回合末到期 · 对方回合给的留到对方回合末
    // ==================================================================================================
    static void SectionCrossTurn(OwnerAssertReporter R, List<CardDef> pool)
    {
        var da61 = Get(pool, IdDa61); var t61 = TruthLg(IdDa61, 0, 0);
        if (da61 == null || t61 == null || t61.manaBuff == null || da61.AbilityManaBuffAt(0, 0) == null) { R.Ok(false, "crossturn.fixture.present", "DA61 truth/runtime missing"); return; }
        string why; bool restored;
        int seed = SeedBase + 40;

        // ── E1 双方收件 friendly=1 enemy=1 create=1 refill=1 untilEot=1 amount=1（语义 = ResolveManaBuff 两旗各跑一次 ProcessManaBuff）──
        ResetMine();
        var ctx = Ctx(pool, seed); var cc = Ctx(pool, seed);     // cc = 对照局：同一 seed、同一回合序列、不发限时槽
        var p0 = ctx.Players[0]; var p1 = ctx.Players[1];
        p0.Energy = 2; p0.MaxEnergy = 3; p0.UntilEndOfTurnMana = 0; p1.Energy = 4; p1.MaxEnergy = 6; p1.UntilEndOfTurnMana = 0;
        // 对照局同样从 p0=2/3、p1=4/6 出发（不发任何限时槽）⇒ 可逐值比较两次 EndTurn 与随后的 BeginTurn。
        cc.Players[0].Energy = 2; cc.Players[0].MaxEnergy = 3; cc.Players[1].Energy = 4; cc.Players[1].MaxEnergy = 6;
        int b00 = ctx.Vars.ManaBonus(0), b10 = ctx.Vars.ManaBonus(1), ri0 = ctx.RandomNumbersIndex; Kit k0 = Now();
        int fired = SynMut(ctx, 0, da61, t61, 1, 1, 1, 1, 1, 1, out why, out restored); var k1 = Now();
        R.Ok(restored && fired == 2 && why == null && p0.Energy == 3 && p0.MaxEnergy == 4 && p0.UntilEndOfTurnMana == 1 && p1.Energy == 5 && p1.MaxEnergy == 7 && p1.UntilEndOfTurnMana == 1 && ctx.Vars.ManaBonus(0) == b00 && ctx.Vars.ManaBonus(1) == b10 && ctx.RandomNumbersIndex == ri0,
            "crossturn.E1.grantBothSides.friendlyAndEnemy.create1Refill1Eot1.fired2.p0E2of3to3of4slot1.p1E4of6to5of7slot1.bothBonusUnchanged.freeFilledTemp.zeroRng", "fired=" + fired + " why=" + why + " restored=" + restored + " " + Pools(ctx) + " rngΔ=" + (ctx.RandomNumbersIndex - ri0));
        R.Ok(ManaOnly(k0, k1, 1, 2, 0, 0, 0, 2, 0), "crossturn.E1.counters.manaRows1Applied2CreateSides2.kernelNineOldZero", KD(k0, k1));

        // ── E2 p0 自己的回合结束：p0 的限时槽（自己回合得的）当回合末到期；p1 的（对方回合得的）保留 ──
        RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx);
        RuleCore.EndTurn(cc); RuleCore.PumpActionQueues(cc);
        R.Ok(ctx.Active == 1 && p0.MaxEnergy == 3 && p0.UntilEndOfTurnMana == 0 && p0.Energy == 0 && ctx.Vars.ManaBonus(0) == b00 && p1.MaxEnergy == 7 && p1.Energy == 5 && p1.UntilEndOfTurnMana == 1 && ctx.Vars.ManaBonus(1) == b10 && cc.Players[0].MaxEnergy == 3,
            "crossturn.E2.afterP0EndTurn.p0ExpiredBackTo3of0slot0.bonus0.p1Still7of5slot1.controlP0Max3", Pools(ctx) + " active=" + ctx.Active + " controlP0Max=" + cc.Players[0].MaxEnergy + " tail=" + Tail(ctx, Math.Max(0, ctx.Events.Count - 8), 8));

        // ── E3 p1 回合开始：BeginTurnCore 重算带上未到期的 +1（对照局 Max+1），且被充满 Energy==MaxEnergy ──
        RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx);
        RuleCore.BeginTurn(cc); RuleCore.PumpActionQueues(cc);
        int ctrlM1 = cc.Players[1].MaxEnergy;
        R.Ok(ctx.Active == 1 && ctx.Players[1].UntilEndOfTurnMana == 1 && ctx.Players[1].MaxEnergy == ctrlM1 + 1 && ctx.Players[1].Energy == ctx.Players[1].MaxEnergy && ctx.Vars.ManaBonus(1) == 0 && cc.Players[1].UntilEndOfTurnMana == 0 && ctx.RandomNumbersIndex >= 0,
            "crossturn.E3.p1BeginTurn.tempSlotSurvivesOpponentGrant.MaxEnergy=control+1.EnergyFilledToMax.includesUntilEotMana1.bonusStill0", "p1{" + E(ctx.Players[1]) + "} controlMax=" + ctrlM1 + " p0{" + E(ctx.Players[0]) + "}");

        // ── E4 p1 自己的回合结束：留到现在的 +1 到期（Max 回到对照值、槽清 0、ManaBonus 不动），p0 不再受影响 ──
        RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx);
        RuleCore.EndTurn(cc); RuleCore.PumpActionQueues(cc);
        R.Ok(ctx.Active == 0 && ctx.Players[1].UntilEndOfTurnMana == 0 && ctx.Players[1].MaxEnergy == cc.Players[1].MaxEnergy && ctx.Players[1].MaxEnergy == ctrlM1 && ctx.Vars.ManaBonus(1) == 0 && ctx.Vars.ManaBonus(0) == 0 && ctx.Players[0].UntilEndOfTurnMana == 0 && ctx.Players[0].MaxEnergy == cc.Players[0].MaxEnergy,
            "crossturn.E4.afterP1EndTurn.tempExpired.MaxBackToControlValue(ctrlM1).slot0.bonus0.p0Unaffected", "p1{" + E(ctx.Players[1]) + "} maxBefore=" + ctrlM1 + " controlP1Max=" + cc.Players[1].MaxEnergy + " p0{" + E(ctx.Players[0]) + "} controlP0Max=" + cc.Players[0].MaxEnergy);

        // ── E5 再走完 p0 一整个回合 → p1 下一个自己的回合开始：限时槽不再复现（Max 与对照相等、Energy=Max、槽 0）──
        RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx);
        RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx);
        RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx);
        RuleCore.BeginTurn(cc); RuleCore.PumpActionQueues(cc);
        RuleCore.EndTurn(cc); RuleCore.PumpActionQueues(cc);
        RuleCore.BeginTurn(cc); RuleCore.PumpActionQueues(cc);
        R.Ok(ctx.Active == 1 && ctx.Players[1].UntilEndOfTurnMana == 0 && ctx.Players[1].MaxEnergy == cc.Players[1].MaxEnergy && ctx.Players[1].Energy == ctx.Players[1].MaxEnergy && ctx.Vars.ManaBonus(1) == 0 && ctx.Vars.ManaBonus(0) == 0,
            "crossturn.E5.p1SecondOwnTurn.noResurrection.tempGone.MaxEqualsControl.EnergyFilled.bonus0", "p1{" + E(ctx.Players[1]) + "} control{" + E(cc.Players[1]) + "} bonus=" + ctx.Vars.ManaBonus(0) + "/" + ctx.Vars.ManaBonus(1));

        // ── E6 对照（无槽旧行为）：对照局全程 Until 恒 0、ManaBonus 恒 0；第二回合 p1 Max == ctrlM1（对照自身第 1→2 个自己回合自然 +1 到 ctrlM1+1，没有任何限时残留把它抬成 +2）；A 局与对照逐值相等 ──
        R.Ok(cc.Players[1].MaxEnergy == ctrlM1 + 1 && cc.Players[1].MaxEnergy == ctx.Players[1].MaxEnergy && cc.Players[1].Energy == cc.Players[1].MaxEnergy && ctx.Players[1].Energy == ctx.Players[1].MaxEnergy
            && cc.Players[0].MaxEnergy == ctx.Players[0].MaxEnergy && cc.Players[0].UntilEndOfTurnMana == 0 && cc.Players[1].UntilEndOfTurnMana == 0 && ctx.Vars.ManaBonus(0) == 0 && ctx.Vars.ManaBonus(1) == 0,
            "crossturn.E6.controlNoSlot.identity.secondTurnP1Max=ctrlFirstTurnMax+1.noTempResidue.bothSidesUntil0.equalToCtx", "control p0{" + E(cc.Players[0]) + "} p1{" + E(cc.Players[1]) + "} ctrlM1=" + ctrlM1 + " | ctx p0{" + E(ctx.Players[0]) + "} p1{" + E(ctx.Players[1]) + "}");

        // ── E7 自己回合给自己 create=1 refill=1 eot=1：当回合末就到期（不跨回合），下一回合 Max 回到对照、不复活 ──
        ResetMine();
        seed = SeedBase + 41;
        ctx = Ctx(pool, seed); cc = Ctx(pool, seed); p0 = ctx.Players[0]; p1 = ctx.Players[1];
        p0.Energy = 2; p0.MaxEnergy = 3; p0.UntilEndOfTurnMana = 0; p1.Energy = 4; p1.MaxEnergy = 6; p1.UntilEndOfTurnMana = 0;
        b00 = ctx.Vars.ManaBonus(0); ri0 = ctx.RandomNumbersIndex; k0 = Now();
        fired = SynMut(ctx, 0, da61, t61, 1, 1, 0, 1, 1, 1, out why, out restored); k1 = Now();
        R.Ok(restored && fired == 1 && why == null && p0.Energy == 3 && p0.MaxEnergy == 4 && p0.UntilEndOfTurnMana == 1 && ctx.Vars.ManaBonus(0) == b00 && ManaOnly(k0, k1, 1, 1, 0, 0, 0, 1, 0) && ctx.RandomNumbersIndex == ri0,
            "crossturn.E7.selfGrant.create1Refill1Eot1.friendly.E2of3to3of4slot1.bonusUnchanged.zeroRng", "fired=" + fired + " why=" + why + " restored=" + restored + " " + Pools(ctx) + " " + KD(k0, k1));
        RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx);
        RuleCore.EndTurn(cc); RuleCore.PumpActionQueues(cc);
        R.Ok(ctx.Active == 1 && p0.MaxEnergy == 3 && p0.UntilEndOfTurnMana == 0 && ctx.Vars.ManaBonus(0) == b00 && p1.MaxEnergy == 6 && p1.UntilEndOfTurnMana == 0,
            "crossturn.E7b.afterOwnerEndTurn.sameTurnTempExpired.p0Max4to3.slot0.bonus0.opponentUntouched", Pools(ctx) + " active=" + ctx.Active);
        // p1 一回合（Begin→End）→ p0 自己的下一回合开始：Max == 对照、不带残留 +1、Energy 充满
        RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx); RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx); RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx);
        RuleCore.BeginTurn(cc); RuleCore.PumpActionQueues(cc); RuleCore.EndTurn(cc); RuleCore.PumpActionQueues(cc); RuleCore.BeginTurn(cc); RuleCore.PumpActionQueues(cc);
        R.Ok(ctx.Active == 0 && p0.UntilEndOfTurnMana == 0 && p0.MaxEnergy == cc.Players[0].MaxEnergy && p0.Energy == p0.MaxEnergy && ctx.Vars.ManaBonus(0) == 0 && ctx.Players[1].UntilEndOfTurnMana == 0,
            "crossturn.E7c.p0NextOwnTurnAfterOwnGrant.tempDoesNotReturn.MaxEqualsControl.EnergyFilled.slot0.bonus0", "p0{" + E(p0) + "} control{" + E(cc.Players[0]) + "} p1{" + E(p1) + "}");
    }

    public static void Run()
    {
        var R = new OwnerAssertReporter(Tag);
        try
        {
            var pool = CardDatabase.Load(); CardAbilitiesTruth.WarmUp();
            R.Ok(pool != null && pool.Count >= 1142, "host.pool.loaded", "pool=" + (pool == null ? -1 : pool.Count));
            R.Ok(CardAbilitiesTruth.IsLoaded && CardAbilitiesTruth.Count >= 1351, "host.truth.loaded", "count=" + CardAbilitiesTruth.Count);
            var c61 = Get(pool, IdDa61); var c55 = Get(pool, IdAsh55);
            R.Ok(c61 != null && c55 != null && c61.AbilityManaBuffAt(0, 0) != null && c55.AbilityManaBuffAt(0, 0) != null, "host.probeCards.presentWithRuntimeManaSpec.DA61_ASH55", "");
            if (pool == null || pool.Count == 0) { R.Finish(); return; }
            R.Section("LIVE", delegate { SectionLive(R, pool); });
            R.Section("DECODE_SYNTH", delegate { SectionDecode(R); });
            R.Section("PRIM_BOUNDARY", delegate { SectionPrimitive(R, pool); });
            R.Section("EXPIRE", delegate { SectionExpire(R, pool); });
            R.Section("CROSSTURN", delegate { SectionCrossTurn(R, pool); });
        }
        catch (Exception e) { R.Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace); }
        finally { ResetMine(); }
        R.Finish();
    }
}
