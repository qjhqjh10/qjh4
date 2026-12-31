// B512_AtomSummonFixed_Assert.cs — 会话500 · 原子引擎 v17：部队关键词路固定模板召唤 lane `keyword_unit_summon_fixed`
//   SAU28 Ghost Ark（ab0 Artifice560→ca70→[SAU5 Necron Warrior]；ab1 Talent 归 TalentGrant）
//   SAU34 Monolith（ab1 Artifice560→ca70→[SAU5]；ab0 Talent 归 TalentGrant）
//   GOF61 Rukkatrukk Squigbuggy（ab0 Strike580→ca70→[GOF3 Bomb Squig]；ab1 Unstable 归 Unstable81）
//   UM17 Primaris Impulsor（唯一 ability Codex145→ca70→[UM6 Primaris Intercessor]）
// 口径：真池 CardDatabase.Load + live truth。POS 全走真实生产链：真 PlayCard 从手牌部署施法者 → 真 ASH56 战术触发 Artifice / 真 DeclareAttack 近战触发 Strike / 真花光法力 CheckCodex 触发 Codex145；
//   实际落场由 B115 RunSummonUnitRowOfEnchantment → DeployFree 唯一原语完成；未直调私有执行体冒充全链。
// 计数：_atomKit 旧字段语义不变：executions 每次认领执行1 · steps 每 summon 行1 · buffed/applied/stunned 恒0（只属于 Scb/Tb/Hurt 原子）· declined 仅 fired==0（满场）· drift 仅运行期投影不符。
//   fired = 实际新单位落地张数（成功1；满场0）。v17 专属：Runs=B115 调用次数；Summoned=实际新单位数之和（ResetStructuredAtomSummonFixedForTest）；⛔不读写 v14/v15/v16 Heal 计数。
//   0 RNG / 0 新存储 / 不写 PersistentEffects；兄弟 ability 的行为/计数由各自旧 owner 保持，本 lane 只执行 owned ca70 行。
// 仅 Editor L1 实现级自测；ownerprobe 绿是内环快测，Unity 权威由主对话复跑。0 动态对拍、0 验收、0 核销。
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using RuleEngine;

public static class B512_AtomSummonFixed_Assert
{
    const string Tag = "B512ATOMSUMMON";
    const int SeedBase = 512000;
    const string Lane = "keyword_unit_summon_fixed";
    const string OwnerTag = "atom_summon_fixed";
    const string AtomName = "SummonUnit";
    const string KArt = "artifice", KStrike = "strike", KCodex = "codex";
    const string GOF61 = "GOF61", SAU28 = "SAU28", SAU34 = "SAU34", UM17 = "UM17";
    const string TGOF3 = "GOF3", TSAU5 = "SAU5", TUM6 = "UM6";

    static int Exec { get { return RuleCore.StructuredAtomExecutionsForTest; } }
    static int Applied { get { return RuleCore.StructuredAtomAppliedForTest; } }
    static int Stunned { get { return RuleCore.StructuredAtomStunnedForTest; } }
    static int Buffed { get { return RuleCore.StructuredAtomBuffedForTest; } }
    static int Steps { get { return RuleCore.StructuredAtomStepsForTest; } }
    static int Declined { get { return RuleCore.StructuredAtomDeclinedForTest; } }
    static int Drift { get { return RuleCore.StructuredAtomDriftRejectsForTest; } }
    static int Runs { get { return RuleCore.StructuredAtomSummonFixedRunsForTest; } }
    static int Summoned { get { return RuleCore.StructuredAtomSummonFixedSummonedForTest; } }
    static int HCalls { get { return RuleCore.StructuredAtomHealFixedCallsForTest; } }
    static int HActual { get { return RuleCore.StructuredAtomHealFixedActualForTest; } }
    static int ECalls { get { return RuleCore.StructuredAtomEcHealCallsForTest; } }
    static int EActual { get { return RuleCore.StructuredAtomEcHealActualForTest; } }
    static int MCalls { get { return RuleCore.StructuredAtomEcMultiHealCallsForTest; } }
    static int MActual { get { return RuleCore.StructuredAtomEcMultiHealActualForTest; } }
    static int UExec { get { return RuleCore.StructuredUnstable81ExecutionsForTest; } }
    static int TExec { get { return RuleCore.StructuredTalentGrantExecutionsForTest; } }
    static int CExec { get { return RuleCore.StructuredCodex145ExecutionsForTest; } }

    static void ResetMine()
    {
        RuleCore.ResetStructuredAtomForTest();
        RuleCore.ResetStructuredAtomSummonFixedForTest();
        RuleCore.ResetStructuredAtomHealFixedForTest();
        RuleCore.ResetStructuredAtomEcForTest();
        RuleCore.ResetStructuredAtomEcMultiForTest();
        RuleCore.ResetStructuredUnstable81ForTest();
        RuleCore.ResetStructuredTalentGrantForTest();
        RuleCore.ResetStructuredCodex145ForTest();
    }
    static bool ZeroAll() { return Exec == 0 && Steps == 0 && Applied == 0 && Stunned == 0 && Buffed == 0 && Declined == 0 && Drift == 0 && Runs == 0 && Summoned == 0 && HCalls == 0 && HActual == 0 && ECalls == 0 && EActual == 0 && MCalls == 0 && MActual == 0 && UExec == 0 && TExec == 0 && CExec == 0; }
    static string Counters() { return "exec=" + Exec + " steps=" + Steps + " applied=" + Applied + " stunned=" + Stunned + " buffed=" + Buffed + " declined=" + Declined + " drift=" + Drift + " runs=" + Runs + " summoned=" + Summoned + " hCalls=" + HCalls + " hActual=" + HActual + " ecCalls=" + ECalls + " ecActual=" + EActual + " mCalls=" + MCalls + " mActual=" + MActual + " uExec=" + UExec + " tExec=" + TExec + " cExec=" + CExec; }
    sealed class Kit { public int Exec, Applied, Stunned, Buffed, Steps, Declined, Drift, Runs, Summoned, HCalls, HActual, ECalls, EActual, MCalls, MActual, UExec, TExec, CExec; }
    static Kit Now() { return new Kit { Exec = Exec, Applied = Applied, Stunned = Stunned, Buffed = Buffed, Steps = Steps, Declined = Declined, Drift = Drift, Runs = Runs, Summoned = Summoned, HCalls = HCalls, HActual = HActual, ECalls = ECalls, EActual = EActual, MCalls = MCalls, MActual = MActual, UExec = UExec, TExec = TExec, CExec = CExec }; }
    static bool SameKit(Kit a, Kit b) { return a.Exec == b.Exec && a.Applied == b.Applied && a.Stunned == b.Stunned && a.Buffed == b.Buffed && a.Steps == b.Steps && a.Declined == b.Declined && a.Drift == b.Drift && a.Runs == b.Runs && a.Summoned == b.Summoned && a.HCalls == b.HCalls && a.HActual == b.HActual && a.ECalls == b.ECalls && a.EActual == b.EActual && a.MCalls == b.MCalls && a.MActual == b.MActual && a.UExec == b.UExec && a.TExec == b.TExec && a.CExec == b.CExec; }
    static string Signed(int d) { return (d >= 0 ? "+" : "") + d; }
    static string KitDelta(Kit b, Kit a) { return "exec" + Signed(a.Exec - b.Exec) + " steps" + Signed(a.Steps - b.Steps) + " buffed" + Signed(a.Buffed - b.Buffed) + " applied" + Signed(a.Applied - b.Applied) + " stunned" + Signed(a.Stunned - b.Stunned) + " declined" + Signed(a.Declined - b.Declined) + " drift" + Signed(a.Drift - b.Drift) + " runs" + Signed(a.Runs - b.Runs) + " summoned" + Signed(a.Summoned - b.Summoned) + " oldAtom(healFixed/ec/ecMulti)=" + (a.HCalls - b.HCalls) + "/" + (a.ECalls - b.ECalls) + "/" + (a.MCalls - b.MCalls) + " oldOwners(u/t/c)=" + (a.UExec - b.UExec) + "/" + (a.TExec - b.TExec) + "/" + (a.CExec - b.CExec); }
    /// <summary>本 lane 一次执行的计数增量：旧 Atom 字段 buffed/applied/stunned 恒 0；旧 Heal 计数与兄弟 owner(u/t/c) 不变。</summary>
    static bool Delta(Kit b, Kit a, int ex, int st, int dec, int runs, int summoned)
    {
        return a.Exec - b.Exec == ex && a.Steps - b.Steps == st && a.Runs - b.Runs == runs && a.Summoned - b.Summoned == summoned && a.Declined - b.Declined == dec
            && a.Applied - b.Applied == 0 && a.Stunned - b.Stunned == 0 && a.Buffed - b.Buffed == 0 && a.Drift - b.Drift == 0
            && a.HCalls - b.HCalls == 0 && a.HActual - b.HActual == 0 && a.ECalls - b.ECalls == 0 && a.EActual - b.EActual == 0 && a.MCalls - b.MCalls == 0 && a.MActual - b.MActual == 0
            && a.UExec - b.UExec == 0 && a.TExec - b.TExec == 0 && a.CExec - b.CExec == 0;
    }

    static CardDef Get(List<CardDef> pool, string id) { if (pool == null) return null; for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].Id == id) return pool[i]; return null; }
    static CardDef Pad(int p, int i) { return new CardDef("B512_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0); }
    static CardDef Hero(string id) { return new CardDef(id, id, "hero", "", null, "Test", 0, 0, 30, 0, null, subtype: "Warlord"); }
    static CardDef Prey(string id, int hp) { return new CardDef(id, id, "unit", "", "common", "Test", 1, 1, hp, 0); }
    static BattleContext Ctx(List<CardDef> pool, int seed)
    {
        var ctx = RuleCore.NewBattle(new List<CardDef> { Hero("B512_HERO0") }, new List<CardDef> { Hero("B512_HERO1") }, seed: seed, shuffle: false, cardPool: pool);
        RuleCore.PumpActionQueues(ctx);
        for (int p = 0; p < 2; p++) { ctx.Players[p].Hand.Clear(); ctx.Players[p].Deck.Clear(); ctx.Players[p].Discard.Clear(); ctx.Players[p].Energy = 20; ctx.Players[p].MaxEnergy = 20; }
        for (int p = 0; p < 2; p++) for (int i = 0; i < 26; i++) ctx.Players[p].Deck.Add(ctx.NewInstance(Pad(p, i)));
        ctx.Active = 0; return ctx;
    }
    static BattleContext Ready(List<CardDef> pool, int seed)
    {
        var ctx = Ctx(pool, seed);
        RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx);
        for (int p = 0; p < 2; p++) { ctx.Players[p].Energy = 20; ctx.Players[p].MaxEnergy = 20; }
        ctx.Active = 0; return ctx;
    }
    static UnitState Place(BattleContext ctx, int p, int side, int idx, CardDef card)
    {
        if (ctx == null || card == null) return null;
        int slot = BoardSlots.SlotOf(side, idx);
        if (!BoardSpec.IsValid(slot) || slot == BoardSpec.WarlordSlot || ctx.Players[p].Board[slot] != null) return null;
        var u = new UnitState(ctx.NewInstance(card), false) { Exhausted = false };
        u.DeployedTurn = ctx.Turn; u.PlayOrder = ctx.TakePlayOrder(); u.SetOwnerSeat(p); ctx.Players[p].Board[slot] = u; return u;
    }
    static int PlayFromHand(BattleContext ctx, CardDef card, int targetSlot, out int placedSlot)
    {
        placedSlot = -1; if (ctx == null || card == null) return -999;
        ctx.Players[0].Hand.Add(ctx.NewInstance(card)); int idx = ctx.Players[0].Hand.Count - 1;
        int code = RuleCore.PlayCard(ctx, 0, idx, targetSlot, out placedSlot); RuleCore.PumpActionQueues(ctx); return code;
    }
    static int PlayTacticHand(BattleContext ctx, CardDef card, UnitState chosen)
    {
        if (ctx == null || card == null) return -999;
        ctx.Players[0].Hand.Add(ctx.NewInstance(card)); int idx = ctx.Players[0].Hand.Count - 1;
        int code = RuleCore.PlayCard(ctx, 0, idx, -1, out _, chosen); RuleCore.PumpActionQueues(ctx); return code;
    }
    static bool DirectKeyword(BattleContext ctx, UnitState carrier, string keyword, UnitState chosen, out int fired) { return RuleCore.StructuredAtomTryExecuteKeywordForTest(ctx, carrier, keyword, chosen, out fired); }
    static bool DirectTactic(BattleContext ctx, int owner, CardDef card, UnitState chosen, out int fired) { return RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, owner, card, chosen, out fired); }
    static void EndAndPump(BattleContext ctx) { RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx); }
    static void BeginAndPump(BattleContext ctx) { RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx); }
    static void FullRound(BattleContext ctx) { EndAndPump(ctx); BeginAndPump(ctx); EndAndPump(ctx); BeginAndPump(ctx); }
    static int BoardUnits(BattleContext ctx, int p) { int n = 0; foreach (var u in ctx.Players[p].Board) if (u != null && !u.IsWarlord) n++; return n; }
    static int CountCardUnits(BattleContext ctx, int p, string id) { int n = 0; foreach (var u in ctx.Players[p].Board) if (u != null && !u.IsWarlord && u.Card != null && u.Card.Id == id) n++; return n; }
    static List<int> SlotsOfCard(BattleContext ctx, int p, string id) { var l = new List<int>(); for (int s = 0; s < ctx.Players[p].Board.Length; s++) { var u = ctx.Players[p].Board[s]; if (u != null && !u.IsWarlord && u.Card != null && u.Card.Id == id) l.Add(s); } return l; }
    static string Stats(UnitState u)
    {
        if (u == null) return "null";
        return (u.Name ?? "?") + "(" + (u.Card != null ? u.Card.Id : "?") + ") atk=" + u.Attack + " rng=" + u.RangedAttack + " arm=" + u.Armor + " hp=" + u.Health + "/" + u.MaxHealth + " alive=" + (u.IsAlive ? 1 : 0) + " rem=" + (u.IsRemnant ? 1 : 0) + " ex=" + (u.Exhausted ? 1 : 0) + " ss=" + (u.SummonSickness ? 1 : 0) + " owner=" + u.OwnerSeat + " warlord=" + (u.IsWarlord ? 1 : 0) + " face=" + (u.FaceDown ? 1 : 0);
    }
    static string BoardText(BattleContext ctx)
    {
        var sb = new StringBuilder();
        for (int p = 0; p < 2; p++) for (int s = 0; s < ctx.Players[p].Board.Length; s++) { var u = ctx.Players[p].Board[s]; if (u != null && !u.IsWarlord) sb.Append("p").Append(p).Append("s").Append(s).Append("=").Append(Stats(u)).Append(" | "); }
        return sb.ToString();
    }
    static int LogIdx(BattleContext ctx, int from, string needle) { for (int i = Math.Max(0, from); i < ctx.Events.Count; i++) { string s = ctx.Events[i]; if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) return i; } return -1; }
    static int CountLog(BattleContext ctx, int from, string needle) { int n = 0; for (int i = Math.Max(0, from); i < ctx.Events.Count; i++) { string s = ctx.Events[i]; if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) n++; } return n; }
    static string Tail(BattleContext ctx, int from, int max = 8) { var sb = new StringBuilder(); for (int i = Math.Max(0, from); i < ctx.Events.Count && i < from + max; i++) { string s = ctx.Events[i] ?? ""; if (s.Length > 320) s = s.Substring(0, 320) + "…"; sb.Append("[").Append(i).Append("]").Append(s).Append(" ; "); } return sb.ToString(); }
    static bool Empty(RuleCore.AtomEngineSnapshot[] a) { return a == null || a.Length == 0; }
    static bool Empty(RuleCore.AtomSummonFixedSnapshot[] a) { return a == null || a.Length == 0; }

    // 四张事实卡期望：(cardId, keyword, templateId, abilityIndex, trigger, playersAffected, name, cost, atk, rng, hp, arm)
    sealed class Row { public string Id, Kw, Tmpl, Name; public int Ab, Trig, Pa, Cost, Atk, Rng, Hp, Arm; }
    static readonly Row[] Rows =
    {
        new Row { Id = GOF61, Kw = KStrike, Tmpl = TGOF3, Ab = 0, Trig = 580, Pa = 10, Name = "Rukkatrukk Squigbuggy", Cost = 6, Atk = 3, Rng = 5, Hp = 5, Arm = 1 },
        new Row { Id = SAU28, Kw = KArt,    Tmpl = TSAU5, Ab = 0, Trig = 560, Pa = 0,  Name = "Ghost Ark",            Cost = 7, Atk = 5, Rng = 5, Hp = 9, Arm = 0 },
        new Row { Id = SAU34, Kw = KArt,    Tmpl = TSAU5, Ab = 1, Trig = 560, Pa = 0,  Name = "Monolith",             Cost = 10, Atk = 8, Rng = 10, Hp = 10, Arm = 3 },
        new Row { Id = UM17,  Kw = KCodex,  Tmpl = TUM6,  Ab = 0, Trig = 145, Pa = 0,  Name = "Primaris Impulsor",    Cost = 5, Atk = 3, Rng = 3, Hp = 6, Arm = 0 },
    };
    static Row RowOf(string id) { foreach (var r in Rows) if (r.Id == id) return r; return null; }
    static readonly string[] AllWords = { KArt, KStrike, KCodex };

    // ==================================================================================================
    //  DATA：全池恰认领 4 卡 4 行；旧 v1–v16 面/绑定不抢；兄弟旧 owner 仍在
    // ==================================================================================================
    static void SectionData(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        R.Ok(RuleCore.StructuredAtomTriggerBindingCountForTest == 6, "data.bindings.count6", "n=" + RuleCore.StructuredAtomTriggerBindingCountForTest);
        R.Ok(RuleCore.StructuredAtomTriggerOfKeywordForTest(KArt) == -1 && RuleCore.StructuredAtomTriggerOfKeywordForTest(KStrike) == -1 && RuleCore.StructuredAtomTriggerOfKeywordForTest(KCodex) == -1, "data.bindings.artificeStrikeCodexStillUnbound", "art=" + RuleCore.StructuredAtomTriggerOfKeywordForTest(KArt) + " strike=" + RuleCore.StructuredAtomTriggerOfKeywordForTest(KStrike) + " codex=" + RuleCore.StructuredAtomTriggerOfKeywordForTest(KCodex));
        R.Ok(RuleCore.StructuredAtomTriggerOfKeywordForTest("penitence") == 130 && RuleCore.StructuredAtomTriggerOfKeywordForTest("regiment") == 301 && RuleCore.StructuredAtomTriggerOfKeywordForTest("ambush") == 670 && RuleCore.StructuredAtomTriggerOfKeywordForTest("ecstasy") == 715 && RuleCore.StructuredAtomTriggerOfKeywordForTest("stimulation") == 710 && RuleCore.StructuredAtomTriggerOfKeywordForTest("cruelty") == 720 && RuleCore.StructuredAtomTriggerOfKeywordForTest("rally") == -1, "data.bindings.oldSixAndRallyUnchanged", "old maps intact");

        foreach (var e in Rows)
        {
            var c = Get(pool, e.Id);
            R.Ok(c != null && c.Name == e.Name && c.Cost == e.Cost && c.CardType == 0 && c.Targeted == 0 && c.Attack == e.Atk && c.RangedAttack == e.Rng && c.Health == e.Hp && c.KwValue("armour") == e.Arm, "data." + e.Id + ".basePrinted", c == null ? "null" : Stats(new UnitState(c, false)));
            bool owns = RuleCore.StructuredAtomOwnsSummonFixedForTest(c, e.Kw);
            bool ownsUpper = RuleCore.StructuredAtomOwnsSummonFixedForTest(c, e.Kw.ToUpperInvariant());
            var snaps = RuleCore.StructuredAtomSummonFixedSnapshotForTest(c, e.Kw);
            R.Ok(owns && ownsUpper && snaps != null && snaps.Length == 1, "data." + e.Id + ".ownedByV17AndSnapshot1.caseInsensitive", "owns=" + owns + " upper=" + ownsUpper + " n=" + (snaps == null ? -1 : snaps.Length));
            if (snaps != null && snaps.Length == 1)
            {
                var s = snaps[0];
                R.Ok(s.CardId == e.Id && s.Name == e.Name && s.Owner == OwnerTag && s.Atom == AtomName && s.Keyword == e.Kw && s.Lane == Lane && s.Shape == "single_fixed_self" && s.TemplateId == e.Tmpl && s.TriggerNumber == e.Trig && s.AbilityIndex == e.Ab && s.LogicIndex == 0 && s.Ca == 70 && s.PlayersAffected == e.Pa && s.CreateAtPos == 0 && s.MoveToPos == 0 && s.SummonAllTargets == 0 && s.IsForEnemy == 0 && s.ChooseCardInPlay == 0 && s.KeepEffects == 0 && s.ShouldRemoveFromCemetery == 0 && s.FurtherMultiplier == 0 && s.Repeats == 1, "data." + e.Id + ".snapshotExact", "id=" + s.CardId + " kw=" + s.Keyword + " tmpl=" + s.TemplateId + " trig=" + s.TriggerNumber + " ab=" + s.AbilityIndex + " pa=" + s.PlayersAffected + " repeats=" + s.Repeats);
            }
            string[] wrongs = { KArt, KStrike, KCodex, "rally", "regiment", "penitence", "ambush", "cruelty", "ecstasy", "", null };
            bool anyWrong = false;
            foreach (var w in wrongs) if (!string.Equals(w, e.Kw, StringComparison.OrdinalIgnoreCase)) { if (RuleCore.StructuredAtomOwnsSummonFixedForTest(c, w) || !Empty(RuleCore.StructuredAtomSummonFixedSnapshotForTest(c, w))) anyWrong = true; }
            R.Ok(!anyWrong, "data." + e.Id + ".wrongKeywordsRejectedSilently", "anyWrong=" + anyWrong);
            // 旧 v1–v16 认领面/快照面不抢本卡
            bool oldOwns = RuleCore.StructuredAtomOwnsKeywordForTest(c, e.Kw) || RuleCore.StructuredAtomOwnsKeywordUnitEcActionsForTest(c) || RuleCore.StructuredAtomOwnsHealFixedForTest(c) || RuleCore.StructuredAtomOwnsKeywordUnitPositiveStatsForTest(c) || RuleCore.StructuredAtomOwnsBodySingleAddTraitForTest(c) || RuleCore.StructuredAtomOwnsUnitAddTraitKeywordForTest(c) || RuleCore.StructuredAtomOwnsFriendlyAddStatsKeywordForTest(c) || RuleCore.StructuredAtomOwnsEcMultiAbilityForTest(c, "ecstasy") || RuleCore.StructuredAtomOwnsEcMultiAbilityForTest(c, "stimulation");
            bool oldSnap = !Empty(RuleCore.StructuredAtomSnapshotForTest(c)) || !Empty(RuleCore.StructuredAtomBuffOnlySnapshotForTest(c)) || !Empty(RuleCore.StructuredAtomBuffOnlyTimedSnapshotForTest(c)) || !Empty(RuleCore.StructuredAtomUnitAddTraitSnapshotForTest(c)) || !Empty(RuleCore.StructuredAtomKeywordUnitPositiveStatsSnapshotForTest(c)) || !Empty(RuleCore.StructuredAtomBodySingleAddTraitSnapshotForTest(c)) || !Empty(RuleCore.StructuredAtomKeywordUnitEcActionsSnapshotForTest(c)) || !Empty(RuleCore.StructuredAtomHealFixedSnapshotForTest(c)) || !Empty(RuleCore.StructuredAtomEcMultiAbilitySnapshotForTest(c, "ecstasy")) || !Empty(RuleCore.StructuredAtomEcMultiAbilitySnapshotForTest(c, "stimulation"));
            R.Ok(!oldOwns && !oldSnap && RuleCore.StructuredAtomKeywordForCardForTest(c) == null, "data." + e.Id + ".oldV1toV16PredicatesAndSnapshotsAllReject", "oldOwns=" + oldOwns + " oldSnap=" + oldSnap + " keywordForCard=" + (RuleCore.StructuredAtomKeywordForCardForTest(c) ?? "null"));
        }
        R.Ok(!RuleCore.StructuredAtomOwnsSummonFixedForTest(null, KStrike) && Empty(RuleCore.StructuredAtomSummonFixedSnapshotForTest(null, KStrike)), "data.nullCardRejected", Counters());
        var sw5 = Get(pool, "SW5"); bool dummy = false; foreach (var w in AllWords) { if (RuleCore.StructuredAtomOwnsSummonFixedForTest(sw5, w) || !Empty(RuleCore.StructuredAtomSummonFixedSnapshotForTest(sw5, w))) dummy = true; }
        R.Ok(sw5 != null && !dummy, "data.nonFactCardSW5.allWordsRejected", "dummy=" + dummy);
        int total = 0; var ids = new List<string>();
        for (int i = 0; i < pool.Count; i++)
        {
            var x = pool[i]; if (x == null) continue;
            foreach (var w in AllWords) if (RuleCore.StructuredAtomOwnsSummonFixedForTest(x, w)) { total++; ids.Add(x.Id + ":" + w); }
        }
        ids.Sort(StringComparer.Ordinal);
        R.Ok(total == 4 && string.Join(",", ids.ToArray()) == GOF61 + ":" + KStrike + "," + SAU28 + ":" + KArt + "," + SAU34 + ":" + KArt + "," + UM17 + ":" + KCodex, "data.pool.exactClaimSet.fourRowsFourCards", "total=" + total + " ids=" + string.Join(",", ids.ToArray()));
        // 兄弟/旧 owner 未受扰动
        var um82 = Get(pool, "UM82"); var sau1 = Get(pool, "SAU1"); var um69 = Get(pool, "UM69"); var gof18 = Get(pool, "GOF18"); var ec21 = Get(pool, "EC21"); var gof3 = Get(pool, TGOF3); var sau5 = Get(pool, TSAU5); var um6 = Get(pool, TUM6);
        R.Ok(um82 != null && RuleCore.StructuredCodex145OwnsKeywordForTest(um82, KCodex) && !RuleCore.StructuredAtomOwnsSummonFixedForTest(um82, KCodex), "data.oldOwner.UM82.codexStillOldCodex145NotV17", Counters());
        R.Ok(sau1 != null && RuleCore.StructuredPilotOwnsKeywordForTest(sau1, KArt) && !RuleCore.StructuredAtomOwnsSummonFixedForTest(sau1, KArt) && um69 != null && RuleCore.StructuredPilotOwnsKeywordForTest(um69, KStrike) && !RuleCore.StructuredAtomOwnsSummonFixedForTest(um69, KStrike), "data.oldOwner.SAU1Artifice_UM69StrikeStillWhitelistNotV17", Counters());
        R.Ok(gof18 != null && RuleCore.StructuredAtomOwnsHealFixedForTest(gof18) && ec21 != null && RuleCore.StructuredAtomOwnsEcMultiAbilityForTest(ec21, "ecstasy") && RuleCore.StructuredAtomOwnsEcMultiAbilityForTest(ec21, "stimulation"), "data.oldAtom.v15GOF18.v16EC21StillOwned", Counters());
        R.Ok(RuleCore.StructuredUnstable81OwnsForTest(Get(pool, GOF61)) && RuleCore.StructuredUnstable81CountForTest == 18, "data.sibling.GOF61.Unstable81StillOwns18Cards", "count=" + RuleCore.StructuredUnstable81CountForTest);
        R.Ok(RuleCore.StructuredTalentGrantOwnsForTest(Get(pool, SAU28)) && RuleCore.StructuredTalentGrantOwnsForTest(Get(pool, SAU34)) && RuleCore.StructuredTalentGrantAbilityIndexForTest(SAU28) == 1 && RuleCore.StructuredTalentGrantAbilityIndexForTest(SAU34) == 0, "data.sibling.SAU28ab1_SAU34ab0.TalentGrantStillOwns", "idx28=" + RuleCore.StructuredTalentGrantAbilityIndexForTest(SAU28) + " idx34=" + RuleCore.StructuredTalentGrantAbilityIndexForTest(SAU34));
        R.Ok(gof3 != null && sau5 != null && um6 != null && !RuleCore.StructuredAtomOwnsSummonFixedForTest(gof3, KStrike) && !RuleCore.StructuredAtomOwnsSummonFixedForTest(sau5, KArt) && !RuleCore.StructuredAtomOwnsSummonFixedForTest(um6, KCodex), "data.templateUnitsAreNotCastersRejected", Counters());
        R.Ok(ZeroAll(), "data.allReadsNoCountersNoDriftNoOldOwners", Counters());
    }

    // ==================================================================================================
    //  POS：真实手牌部署 + 真触发链（Artifice=零费战术 ASH56；Strike=真 DeclareAttack；Codex=恰好花光法力）
    // ==================================================================================================
    static void PosArtifice(OwnerAssertReporter R, List<CardDef> pool, Row e, int seed)
    {
        ResetMine();
        var ctx = Ready(pool, seed); var ps = ctx.Players[0]; var card = Get(pool, e.Id); var tmpl = Get(pool, e.Tmpl); var tactic = Get(pool, "ASH56");
        if (ctx == null || card == null || tmpl == null || tactic == null) { R.Ok(false, "pos.artifice." + e.Id + ".setup", "missing"); return; }
        int deck0 = ps.Deck.Count; int riPlay = ctx.RandomNumbersIndex;
        int code = PlayFromHand(ctx, card, 3, out int placed);
        var caster = placed >= 0 ? ps.Board[placed] : null;
        R.Ok(code == RuleCodes.OK && placed == 3 && caster != null && caster.Card.Id == e.Id && ps.Energy == 20 - e.Cost && caster.OwnerSeat == 0 && caster.Attack == e.Atk && caster.RangedAttack == e.Rng && caster.Health == e.Hp && caster.MaxHealth == e.Hp && caster.Armor == e.Arm && caster.IsAlive, "pos.artifice." + e.Id + ".realHandPlayCard.printedStatsCost", "code=" + code + " slot=" + placed + " energy=" + ps.Energy + " " + Stats(caster));
        R.Ok(Exec == 0 && Steps == 0 && Runs == 0 && Summoned == 0 && Declined == 0 && Drift == 0 && CountCardUnits(ctx, 0, e.Tmpl) == 0 && BoardUnits(ctx, 0) == 1, "pos.artifice." + e.Id + ".unitPlayAloneDoesNotFireArtificeOrSummon", Counters() + " board=" + BoardText(ctx));
        int expected = RuleCore.NextSlotToCard(ctx, 0, caster);
        Kit k0 = Now(); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, al0 = ctx.ActionLog.Count, hand0 = ps.Hand.Count;
        int code2 = PlayTacticHand(ctx, tactic, caster);
        var summoned = expected >= 0 && expected < ps.Board.Length ? ps.Board[expected] : null;
        R.Ok(code2 == RuleCodes.OK && ps.Energy == 20 - e.Cost && ps.Hand.Count == hand0 && ps.Deck.Count == deck0, "pos.artifice." + e.Id + ".realZeroCostASH56TacticPlayed.handAndDeckUnchanged", "code2=" + code2 + " energy=" + ps.Energy + " hand=" + ps.Hand.Count + "/" + hand0 + " deck=" + ps.Deck.Count + "/" + deck0);
        R.Ok(ReferenceEquals(ps.Board[placed], caster) && caster.IsAlive && caster.Attack == e.Atk && caster.RangedAttack == e.Rng && caster.Health == e.Hp && caster.MaxHealth == e.Hp && caster.Armor == e.Arm && expected == 2, "pos.artifice." + e.Id + ".casterUntouched.adjacentSlotExpected2", Stats(caster) + " expected=" + expected);
        R.Ok(summoned != null && summoned.Card != null && summoned.Card.Id == e.Tmpl && summoned.OwnerSeat == 0 && !summoned.IsWarlord && summoned.IsAlive && !summoned.IsRemnant && !summoned.FaceDown && summoned.Attack == tmpl.Attack && summoned.RangedAttack == tmpl.RangedAttack && summoned.Health == tmpl.Health && summoned.MaxHealth == tmpl.Health && summoned.Armor == tmpl.KwValue("armour") && summoned.InstanceId != caster.InstanceId, "pos.artifice." + e.Id + ".newInstanceOnBoardAdjacentToCaster.ownerStatsTemplate", "summoned=" + Stats(summoned) + " template=" + Stats(new UnitState(tmpl, false)));
        R.Ok(CountCardUnits(ctx, 0, e.Tmpl) == 1 && CountCardUnits(ctx, 1, e.Tmpl) == 0 && BoardUnits(ctx, 0) == 2 && BoardUnits(ctx, 1) == 0, "pos.artifice." + e.Id + ".oneNewUnitExactlyOnOwnSide", "p0=" + BoardUnits(ctx, 0) + " p1=" + BoardUnits(ctx, 1) + " board=" + BoardText(ctx));
        R.Ok(Delta(k0, Now(), 1, 1, 0, 1, 1) && ctx.RandomNumbersIndex == ri0, "pos.artifice." + e.Id + ".counters.exec1_steps1_runs1_summoned1_declined0.zeroRng.oldCountersZero", KitDelta(k0, Now()) + " ri=" + ri0 + "→" + ctx.RandomNumbersIndex);
        int iStep = LogIdx(ctx, ev0, "原子引擎[SummonUnit]·" + e.Id + "·artifice·step0"); int iSum = LogIdx(ctx, ev0, "原子引擎[SummonUnit]·" + e.Id + "·artifice：v17 summon_fixed");
        R.Ok(iStep >= 0 && iSum > iStep && CountLog(ctx, ev0, "原子引擎[") == 2 && CountLog(ctx, ev0, "原子引擎[SummonUnit]·" + e.Id + "·artifice") == 2, "pos.artifice." + e.Id + ".logs.stepThenSummaryOnly", Tail(ctx, ev0, 8));
        string L = iStep >= 0 ? ctx.Events[iStep] : "";
        R.Ok(L.IndexOf("chosenAbility 70", StringComparison.Ordinal) >= 0 && L.IndexOf("召出 1 个", StringComparison.Ordinal) >= 0 && L.IndexOf("1 轮", StringComparison.Ordinal) >= 0 && L.IndexOf("己方侧", StringComparison.Ordinal) >= 0 && L.IndexOf("createAtPos = 0", StringComparison.Ordinal) >= 0, "pos.artifice." + e.Id + ".b115StepLog.ownSide1RoundCap0", L);
        string S = iSum >= 0 ? ctx.Events[iSum] : "";
        R.Ok(S.IndexOf("v17 summon_fixed 固定模板 " + e.Tmpl, StringComparison.Ordinal) >= 0 && S.IndexOf("trigger " + e.Trig, StringComparison.Ordinal) >= 0 && S.IndexOf("实际召出 1 个", StringComparison.Ordinal) >= 0 && S.IndexOf("executions=1", StringComparison.Ordinal) >= 0 && S.IndexOf("steps=1", StringComparison.Ordinal) >= 0, "pos.artifice." + e.Id + ".v17SummaryLog.templateTriggerActual1Counters", S);
        ResetMine();
    }
    static void PosArtificePair(OwnerAssertReporter R, List<CardDef> pool)
    {
        PosArtifice(R, pool, RowOf(SAU28), SeedBase + 10);
        PosArtifice(R, pool, RowOf(SAU34), SeedBase + 11);
    }

    static void PosStrikeGof61(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var e = RowOf(GOF61); var ctx = Ready(pool, SeedBase + 20); var ps = ctx.Players[0]; var card = Get(pool, GOF61); var tmpl = Get(pool, TGOF3);
        if (ctx == null || card == null || tmpl == null) { R.Ok(false, "pos.strike.GOF61.setup", "missing"); return; }
        int code = PlayFromHand(ctx, card, 3, out int placed); var caster = placed >= 0 ? ps.Board[placed] : null;
        R.Ok(code == RuleCodes.OK && placed == 3 && caster != null && caster.Card.Id == GOF61 && ps.Energy == 14 && caster.Attack == 3 && caster.RangedAttack == 5 && caster.Health == 5 && caster.MaxHealth == 5 && caster.Armor == 1 && caster.IsAlive && caster.Has(KeywordTable.Strike), "pos.strike.GOF61.realHandPlayCard.printed3_5_5_1.cost6.energy14.Strike", "code=" + code + " slot=" + placed + " energy=" + ps.Energy + " " + Stats(caster));
        R.Ok(Exec == 0 && Steps == 0 && Runs == 0 && Summoned == 0 && UExec == 0 && CountCardUnits(ctx, 0, TGOF3) == 0 && BoardUnits(ctx, 0) == 1, "pos.strike.GOF61.deployAloneDoesNotSummonOrRunUnstable", Counters() + " board=" + BoardText(ctx));
        FullRound(ctx);
        R.Ok(ctx.Active == 0 && ReferenceEquals(ps.Board[3], caster) && caster.IsAlive && !caster.Exhausted && caster.Health == 5 && UExec == 0 && Runs == 0, "pos.strike.GOF61.afterFullRoundReadyAliveNoTriggerYet", "active=" + ctx.Active + " " + Stats(caster) + " " + Counters());
        var enemySlot = BoardSlots.SlotOf(BoardSlots.Right, 0); var prey = Place(ctx, 1, BoardSlots.Right, 0, Prey("B512_PREY", 8));
        if (prey == null) { R.Ok(false, "pos.strike.GOF61.enemySetup", "prey missing"); return; }
        int expected = RuleCore.NextSlotToCard(ctx, 0, caster);
        Kit k0 = Now(); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count;
        int rc = RuleCore.DeclareAttack(ctx, 0, placed, 1, enemySlot, false); RuleCore.PumpActionQueues(ctx);
        var summoned = expected >= 0 && expected < ps.Board.Length ? ps.Board[expected] : null;
        R.Ok(rc == RuleCodes.OK && prey.IsAlive && prey.Health == 5 && caster.IsAlive && caster.Health == 4 && caster.MaxHealth == 5 && caster.Has(KeywordTable.Strike) && ReferenceEquals(ps.Board[3], caster) && expected == 2, "pos.strike.GOF61.realDeclareAttackMeleeResolved3.counter1.caster4of5Alive.expectedAdjacent2", "rc=" + rc + " prey=" + Stats(prey) + " caster=" + Stats(caster) + " expected=" + expected + " ev=" + Tail(ctx, ev0, 10));
        R.Ok(summoned != null && summoned.Card != null && summoned.Card.Id == TGOF3 && summoned.OwnerSeat == 0 && !summoned.IsWarlord && summoned.IsAlive && !summoned.FaceDown && summoned.Attack == tmpl.Attack && summoned.RangedAttack == tmpl.RangedAttack && summoned.Health == tmpl.Health && summoned.MaxHealth == tmpl.Health && summoned.Armor == tmpl.KwValue("armour") && summoned.InstanceId != caster.InstanceId, "pos.strike.GOF61.newBombSquigOnBoardAdjacent.ownerStats.distinctInstance", "summoned=" + Stats(summoned) + " template=" + Stats(new UnitState(tmpl, false)));
        R.Ok(CountCardUnits(ctx, 0, TGOF3) == 1 && CountCardUnits(ctx, 1, TGOF3) == 0 && BoardUnits(ctx, 0) == 2 && BoardUnits(ctx, 1) == 1 && prey.Health == 5 && prey.OwnerSeat == 1, "pos.strike.GOF61.oneSummonOwnSide.enemyPreyIntactAt5", "p0=" + BoardUnits(ctx, 0) + " p1=" + BoardUnits(ctx, 1) + " board=" + BoardText(ctx));
        R.Ok(Delta(k0, Now(), 1, 1, 0, 1, 1) && ctx.RandomNumbersIndex == ri0, "pos.strike.GOF61.counters.exec1_steps1_runs1_summoned1_declined0.zeroRng.siblingUnstableExecStays0", KitDelta(k0, Now()) + " ri=" + ri0 + "→" + ctx.RandomNumbersIndex);
        int iStep = LogIdx(ctx, ev0, "原子引擎[SummonUnit]·GOF61·strike·step0"); int iSum = LogIdx(ctx, ev0, "原子引擎[SummonUnit]·GOF61·strike：v17 summon_fixed");
        R.Ok(iStep >= 0 && iSum > iStep && CountLog(ctx, ev0, "原子引擎[") == 2 && CountLog(ctx, ev0, "原子引擎[SummonUnit]·GOF61·strike") == 2, "pos.strike.GOF61.logs.stepThenSummaryOnly", Tail(ctx, ev0, 10));
        string S = iSum >= 0 ? ctx.Events[iSum] : "";
        R.Ok(S.IndexOf("固定模板 GOF3", StringComparison.Ordinal) >= 0 && S.IndexOf("trigger 580", StringComparison.Ordinal) >= 0 && S.IndexOf("实际召出 1 个", StringComparison.Ordinal) >= 0 && S.IndexOf("executions=1", StringComparison.Ordinal) >= 0, "pos.strike.GOF61.summary.templateGOF3.trigger580.actual1", S);
        ResetMine();
    }

    static void PosCodexUm17(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var e = RowOf(UM17); var ctx = Ready(pool, SeedBase + 30); var ps = ctx.Players[0]; var card = Get(pool, UM17); var tmpl = Get(pool, TUM6);
        if (ctx == null || card == null || tmpl == null) { R.Ok(false, "pos.codex.UM17.setup", "missing"); return; }
        ps.Energy = 5; ps.MaxEnergy = 20; int hand0 = ps.Hand.Count; Kit k0 = Now(); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, deck0 = ps.Deck.Count;
        int code = PlayFromHand(ctx, card, 3, out int placed); var caster = placed >= 0 ? ps.Board[placed] : null;
        int expected = caster != null ? RuleCore.NextSlotToCard(ctx, 0, caster) : -99;
        var summoned = expected >= 0 && expected < ps.Board.Length ? ps.Board[expected] : null;
        R.Ok(code == RuleCodes.OK && placed == 3 && ps.Energy == 0 && caster != null && caster.Card.Id == UM17 && caster.OwnerSeat == 0 && caster.Attack == 3 && caster.RangedAttack == 3 && caster.Health == 6 && caster.MaxHealth == 6 && caster.Armor == 0 && caster.IsAlive && caster.Has(KeywordTable.Codex) && caster.Health == 6, "pos.codex.UM17.realHandPlayCard.exactCost5.energy20to5to0.printedStats.codex", "code=" + code + " slot=" + placed + " energy=" + ps.Energy + " " + Stats(caster));
        R.Ok(caster != null && ps.Hand.Count == hand0 && ps.Deck.Count == deck0 && ReferenceEquals(ps.Board[3], caster) && expected == 2, "pos.codex.UM17.casterRemainsAt3.onlyPlayedCopyConsumed.handOtherwiseUnchanged.deckIntact.expectedAdjacent2", "hand=" + ps.Hand.Count + "/" + hand0 + " deck=" + ps.Deck.Count + "/" + deck0 + " expected=" + expected);
        R.Ok(summoned != null && summoned.Card != null && summoned.Card.Id == TUM6 && summoned.OwnerSeat == 0 && !summoned.IsWarlord && summoned.IsAlive && !summoned.FaceDown && summoned.Attack == tmpl.Attack && summoned.RangedAttack == tmpl.RangedAttack && summoned.Health == tmpl.Health && summoned.MaxHealth == tmpl.Health && summoned.Armor == tmpl.KwValue("armour") && summoned.InstanceId != caster.InstanceId, "pos.codex.UM17.newIntercessorOnBoardAdjacent.ownerStats.distinctInstance", "summoned=" + Stats(summoned) + " template=" + Stats(new UnitState(tmpl, false)));
        R.Ok(CountCardUnits(ctx, 0, TUM6) == 1 && CountCardUnits(ctx, 1, TUM6) == 0 && BoardUnits(ctx, 0) == 2 && BoardUnits(ctx, 1) == 0, "pos.codex.UM17.oneNewUnitExactlyOnOwnSide", "p0=" + BoardUnits(ctx, 0) + " p1=" + BoardUnits(ctx, 1) + " board=" + BoardText(ctx));
        R.Ok(Delta(k0, Now(), 1, 1, 0, 1, 1) && ctx.RandomNumbersIndex == ri0, "pos.codex.UM17.counters.exec1_steps1_runs1_summoned1_declined0.zeroRng.oldCodex145Exec0", KitDelta(k0, Now()) + " ri=" + ri0 + "→" + ctx.RandomNumbersIndex);
        int iStep = LogIdx(ctx, ev0, "原子引擎[SummonUnit]·UM17·codex·step0"); int iSum = LogIdx(ctx, ev0, "原子引擎[SummonUnit]·UM17·codex：v17 summon_fixed");
        R.Ok(iStep >= 0 && iSum > iStep && CountLog(ctx, ev0, "原子引擎[") == 2 && CountLog(ctx, ev0, "原子引擎[SummonUnit]·UM17·codex") == 2, "pos.codex.UM17.logs.stepThenSummaryOnly", Tail(ctx, ev0, 10));
        string S = iSum >= 0 ? ctx.Events[iSum] : "";
        R.Ok(S.IndexOf("固定模板 UM6", StringComparison.Ordinal) >= 0 && S.IndexOf("trigger 145", StringComparison.Ordinal) >= 0 && S.IndexOf("实际召出 1 个", StringComparison.Ordinal) >= 0 && S.IndexOf("executions=1", StringComparison.Ordinal) >= 0, "pos.codex.UM17.summary.templateUM6.trigger145.actual1", S);
        ResetMine();
    }

    // ==================================================================================================
    //  EDGE：两侧贴邻/占用退回不覆盖/敌方载体归其主/满场认领但0张/重复叠数量/过回合持久/Codex非花光不触发
    // ==================================================================================================
    static void EdgeBoardPositionsOwnerAndOccupancy(OwnerAssertReporter R, List<CardDef> pool)
    {
        // ① right 侧：施法者 p0 Right[0]→slot5，同名模板不得误放默认其他侧；右侧相邻应为 slot6
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 40); var caster = Place(ctx, 0, BoardSlots.Right, 0, Get(pool, SAU28)); var ally = Place(ctx, 0, BoardSlots.Left, 0, Get(pool, "SW5"));
            if (caster == null || ally == null) { R.Ok(false, "edge.rightSide.setup", "missing"); return; }
            string b0 = Stats(ally) + " || " + Stats(caster); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; Kit k0 = Now(); int fired = -7;
            int exp = RuleCore.NextSlotToCard(ctx, 0, caster);
            bool claimed = DirectKeyword(ctx, caster, KArt, null, out fired);
            var born = exp >= 0 && exp < ctx.Players[0].Board.Length ? ctx.Players[0].Board[exp] : null;
            R.Ok(claimed && fired == 1 && exp == 6 && born != null && born.Card.Id == TSAU5 && born.OwnerSeat == 0 && born.Health == 2 && born.Attack == 2 && born.RangedAttack == 2 && ReferenceEquals(ctx.Players[0].Board[3], ally) && ReferenceEquals(ctx.Players[0].Board[5], caster) && Stats(ally) + " || " + Stats(caster) == b0 && BoardUnits(ctx, 0) == 3 && BoardUnits(ctx, 1) == 0, "edge.rightSideCaster.existingLeftAllyUntouched.newAtAdjacentRight6", "claimed=" + claimed + " fired=" + fired + " exp=" + exp + " board=" + BoardText(ctx));
            R.Ok(Delta(k0, Now(), 1, 1, 0, 1, 1) && ctx.RandomNumbersIndex == ri0, "edge.rightSideCaster.countersAndZeroRng", KitDelta(k0, Now()) + " ri=" + ri0 + "→" + ctx.RandomNumbersIndex);
        }
        // ② 相邻格被友军占用：不覆盖/不挤走占位者，实际落到另一合法空格（引擎 DeployFree 请求格不可用→该侧最外空格）
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 41); var caster = Place(ctx, 0, BoardSlots.Left, 0, Get(pool, SAU28)); var blocker = Place(ctx, 0, BoardSlots.Left, 1, Prey("B512_BLOCKER", 7));
            if (caster == null || blocker == null) { R.Ok(false, "edge.adjacentOccupied.setup", "missing"); return; }
            int adj = RuleCore.NextSlotToCard(ctx, 0, caster); string blockerBefore = Stats(blocker), casterBefore = Stats(caster); int ri0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int fired = -7;
            bool claimed = DirectKeyword(ctx, caster, KArt, null, out fired);
            var slots = SlotsOfCard(ctx, 0, TSAU5); var born = slots.Count == 1 ? ctx.Players[0].Board[slots[0]] : null;
            R.Ok(claimed && fired == 1 && adj == 2 && slots.Count == 1 && slots[0] != 2 && slots[0] != 3 && born != null && born.OwnerSeat == 0 && born.Health == 2 && born.Attack == 2 && ReferenceEquals(ctx.Players[0].Board[2], blocker) && ReferenceEquals(ctx.Players[0].Board[3], caster) && Stats(blocker) == blockerBefore && Stats(caster) == casterBefore && BoardUnits(ctx, 0) == 3 && BoardUnits(ctx, 1) == 0, "edge.adjacentOccupied.noOverwriteNoDisplace.blockerAndCasterIntact.oneSau5Elsewhere", "claimed=" + claimed + " fired=" + fired + " adj=" + adj + " slots=" + string.Join("/", slots.ConvertAll(x => x.ToString()).ToArray()) + " board=" + BoardText(ctx));
            R.Ok(Delta(k0, Now(), 1, 1, 0, 1, 1) && ctx.RandomNumbersIndex == ri0, "edge.adjacentOccupied.countersAndZeroRng", KitDelta(k0, Now()) + " ri=" + ri0 + "→" + ctx.RandomNumbersIndex);
        }
        // ③ 敌方载体的 artice：归属看 carrier.OwnerSeat（p1）→ 给敌方侧贴邻；不按 Active/行动方猜
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 42); var enemyCaster = Place(ctx, 1, BoardSlots.Right, 0, Get(pool, SAU28));
            if (enemyCaster == null) { R.Ok(false, "edge.enemyOwner.setup", "missing"); return; }
            int exp = RuleCore.NextSlotToCard(ctx, 1, enemyCaster); int ri0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int fired = -7;
            bool claimed = DirectKeyword(ctx, enemyCaster, KArt, null, out fired);
            var born = exp >= 0 && exp < ctx.Players[1].Board.Length ? ctx.Players[1].Board[exp] : null;
            R.Ok(ctx.Active == 0 && claimed && fired == 1 && exp == 6 && born != null && born.Card.Id == TSAU5 && born.OwnerSeat == 1 && BoardUnits(ctx, 1) == 2 && BoardUnits(ctx, 0) == 0 && CountCardUnits(ctx, 0, TSAU5) == 0 && CountCardUnits(ctx, 1, TSAU5) == 1, "edge.enemyOwnedCaster.summonedToOwnerSeat1NotActivePlayer", "active=" + ctx.Active + " claimed=" + claimed + " fired=" + fired + " exp=" + exp + " board=" + BoardText(ctx));
            R.Ok(Delta(k0, Now(), 1, 1, 0, 1, 1) && ctx.RandomNumbersIndex == ri0, "edge.enemyOwnedCaster.countersAndZeroRng", KitDelta(k0, Now()) + " ri=" + ri0 + "→" + ctx.RandomNumbersIndex);
        }
        ResetMine();
    }

    static void EdgeFullBoardClaimsButZero(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 50); var caster = Place(ctx, 0, BoardSlots.Left, 0, Get(pool, SAU28));
        if (caster == null) { R.Ok(false, "edge.fullBoard.setup", "missing"); return; }
        int filler = 0;
        for (int s = 0; s < ctx.Players[0].Board.Length; s++)
        {
            if (s == BoardSpec.WarlordSlot || ctx.Players[0].Board[s] != null) continue;
            var u = new UnitState(ctx.NewInstance(Prey("B512_FILL_" + filler, 4)), false) { Exhausted = false }; u.PlayOrder = ctx.TakePlayOrder(); u.SetOwnerSeat(0); ctx.Players[0].Board[s] = u; filler++;
        }
        string b0 = BoardText(ctx); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; Kit k0 = Now(); int fired = -7;
        bool claimed = DirectKeyword(ctx, caster, KArt, null, out fired);
        R.Ok(BoardUnits(ctx, 0) == 8 && filler == 7, "edge.fullBoard.premise8UnitsOnOwnSide", "filler=" + filler + " units=" + BoardUnits(ctx, 0));
        R.Ok(claimed && fired == 0 && CountCardUnits(ctx, 0, TSAU5) == 0 && BoardUnits(ctx, 0) == 8 && BoardText(ctx) == b0, "edge.fullBoard.claimedTrueFired0.noNewUnitNoStateChange", "claimed=" + claimed + " fired=" + fired + " board=" + BoardText(ctx));
        R.Ok(Delta(k0, Now(), 1, 1, 1, 1, 0) && ctx.RandomNumbersIndex == ri0, "edge.fullBoard.exec1_steps1_runs1_summoned0_declined1.zeroRng", KitDelta(k0, Now()) + " ri=" + ri0 + "→" + ctx.RandomNumbersIndex);
        int iStep = LogIdx(ctx, ev0, "原子引擎[SummonUnit]·SAU28·artifice·step0"); int iSum = LogIdx(ctx, ev0, "原子引擎[SummonUnit]·SAU28·artifice：v17 summon_fixed");
        string S = iSum >= 0 ? ctx.Events[iSum] : "";
        R.Ok(iStep >= 0 && iSum > iStep && CountLog(ctx, ev0, "原子引擎[") == 3 && CountLog(ctx, ev0, "原子引擎[SummonUnit]·SAU28·artifice") == 3 && S.IndexOf("实际召出 0 个", StringComparison.Ordinal) >= 0 && S.IndexOf("declined=1", StringComparison.Ordinal) >= 0, "edge.fullBoard.b115StepFailPlusStepResultPlusSummary3.actual0Declined1", Tail(ctx, ev0, 8));
        ResetMine();
    }

    static void EdgeRepeatStackAndTurnPassage(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ready(pool, SeedBase + 60); var ps = ctx.Players[0]; var card = Get(pool, SAU28); var tmpl = Get(pool, TSAU5); var tactic = Get(pool, "ASH56");
        if (ctx == null || card == null || tmpl == null || tactic == null) { R.Ok(false, "edge.repeat.setup", "missing"); return; }
        int code = PlayFromHand(ctx, card, 3, out int placed); var caster = placed >= 0 ? ps.Board[placed] : null;
        if (caster == null) { R.Ok(false, "edge.repeat.casterSetup", "missing"); return; }
        Kit k0 = Now(); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count;
        int c1 = PlayTacticHand(ctx, tactic, caster); var slots1 = SlotsOfCard(ctx, 0, TSAU5); Kit k1 = Now();
        R.Ok(c1 == RuleCodes.OK && slots1.Count == 1 && slots1[0] == 2 && ps.Board[2] != null && ps.Board[2].Card.Id == TSAU5 && Delta(k0, k1, 1, 1, 0, 1, 1) && ctx.RandomNumbersIndex == ri0, "edge.repeat.firstTactic.oneSau5At2.counters1.rng0", KitDelta(k0, k1) + " board=" + BoardText(ctx));
        int ev1 = ctx.Events.Count; int c2 = PlayTacticHand(ctx, tactic, caster); var slots2 = SlotsOfCard(ctx, 0, TSAU5); Kit k2 = Now();
        bool bothOk = slots2.Count == 2 && slots2[0] != slots2[1];
        foreach (int sl in slots2) { var u = ps.Board[sl]; bothOk &= u != null && u.Card != null && u.Card.Id == TSAU5 && u.OwnerSeat == 0 && u.IsAlive && u.Health == tmpl.Health && u.MaxHealth == tmpl.Health && u.Attack == tmpl.Attack && u.RangedAttack == tmpl.RangedAttack && u.Armor == tmpl.KwValue("armour"); }
        R.Ok(c2 == RuleCodes.OK && bothOk && ps.Board[3] == caster && caster.IsAlive && caster.Health == 9 && caster.Attack == 5 && caster.RangedAttack == 5 && caster.Armor == 0 && CountCardUnits(ctx, 0, TSAU5) == 2 && BoardUnits(ctx, 0) == 3 && BoardUnits(ctx, 1) == 0, "edge.repeat.secondTactic.stacksTwoNewSau5.distinctSlots.casterIntact", "c2=" + c2 + " slots=" + string.Join("/", slots2.ConvertAll(x => x.ToString()).ToArray()) + " board=" + BoardText(ctx) + " ev=" + Tail(ctx, ev1, 6));
        R.Ok(Delta(k1, k2, 1, 1, 0, 1, 1) && ctx.RandomNumbersIndex == ri0, "edge.repeat.secondTactic.increment.exec1_steps1_runs1_summoned1.zeroRng", KitDelta(k1, k2) + " ri=" + ri0 + "→" + ctx.RandomNumbersIndex);
        R.Ok(Exec == 2 && Steps == 2 && Runs == 2 && Summoned == 2 && Declined == 0 && Drift == 0 && CountLog(ctx, ev0, "原子引擎[SummonUnit]·SAU28·artifice") == 4, "edge.repeat.cumulative.exec2_steps2_runs2_summoned2.4Logs", Counters());
        Kit kBeforeRound = Now(); int evRound = ctx.Events.Count, alRound = ctx.ActionLog.Count;
        FullRound(ctx);
        bool persist = ctx.Active == 0 && ReferenceEquals(ps.Board[3], caster) && caster.IsAlive && caster.Health == 9 && CountCardUnits(ctx, 0, TSAU5) == 2;
        foreach (int sl in slots2) { var u = ps.Board[sl]; persist &= u != null && u.Card != null && u.Card.Id == TSAU5 && u.OwnerSeat == 0 && u.IsAlive && u.Health == tmpl.Health && u.MaxHealth == tmpl.Health && u.Attack == tmpl.Attack && u.RangedAttack == tmpl.RangedAttack; }
        Kit kAfterRound = Now(); bool ownSame = kAfterRound.Exec == kBeforeRound.Exec && kAfterRound.Steps == kBeforeRound.Steps && kAfterRound.Runs == kBeforeRound.Runs && kAfterRound.Summoned == kBeforeRound.Summoned && kAfterRound.Declined == kBeforeRound.Declined && kAfterRound.Drift == kBeforeRound.Drift && kAfterRound.Applied == 0 && kAfterRound.Stunned == 0 && kAfterRound.Buffed == 0 && kAfterRound.HCalls == kBeforeRound.HCalls && kAfterRound.ECalls == kBeforeRound.ECalls && kAfterRound.MCalls == kBeforeRound.MCalls;
        R.Ok(persist && ownSame && CountLog(ctx, evRound, "原子引擎[") == 0, "edge.repeat.afterFullRound.bothSau5PersistPrintedStats.casterAlive.ownCountersUnchanged.noExtraAtomLogs", Stats(caster) + " | " + KitDelta(kBeforeRound, kAfterRound) + " | oldOwnerTalentMayLegitimatelyRun tExec=" + TExec + " | " + BoardText(ctx));
        ResetMine();
    }

    static void EdgeCodexNotExhaustedDoesNotFire(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ready(pool, SeedBase + 70); var ps = ctx.Players[0]; var card = Get(pool, UM17);
        if (ctx == null || card == null) { R.Ok(false, "edge.codexNotExhausted.setup", "missing"); return; }
        ps.Energy = 6; ps.MaxEnergy = 20; int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; Kit k0 = Now();
        int code = PlayFromHand(ctx, card, 3, out int placed); var caster = placed >= 0 ? ps.Board[placed] : null;
        R.Ok(code == RuleCodes.OK && caster != null && caster.Card.Id == UM17 && ps.Energy == 1 && BoardUnits(ctx, 0) == 1 && CountCardUnits(ctx, 0, TUM6) == 0, "edge.codexNotExhausted.energy6to1.realUM17EntersNoSummon", "code=" + code + " energy=" + ps.Energy + " board=" + BoardText(ctx));
        R.Ok(SameKit(k0, Now()) && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[") == 0, "edge.codexNotExhausted.zeroLaneCountersZeroLogsZeroSummon", KitDelta(k0, Now()) + " ri=" + ri0 + "→" + ctx.RandomNumbersIndex);
        ResetMine();
    }

    // ==================================================================================================
    //  NEG：错词/错入口/非事实卡零认领零状态；runtime Drift 逐键（四卡）；truth OwnerDriftMatrix + 手工数组/头字段
    // ==================================================================================================
    static void NegWrongEntrances(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 90);
        var gof = Place(ctx, 0, BoardSlots.Right, 0, Get(pool, GOF61)); var g28 = Place(ctx, 0, BoardSlots.Right, 1, Get(pool, SAU28)); var g34 = Place(ctx, 0, BoardSlots.Right, 2, Get(pool, SAU34)); var um = Place(ctx, 0, BoardSlots.Left, 0, Get(pool, UM17)); var dummy = Place(ctx, 0, BoardSlots.Left, 1, Get(pool, "SW5"));
        if (gof == null || g28 == null || g34 == null || um == null || dummy == null) { R.Ok(false, "neg.entrances.setup", "missing"); return; }
        string b0 = BoardText(ctx); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, al0 = ctx.ActionLog.Count; bool any = false; int fired;
        var cases = new[] { new { C = gof, Own = KStrike, Id = GOF61 }, new { C = g28, Own = KArt, Id = SAU28 }, new { C = g34, Own = KArt, Id = SAU34 }, new { C = um, Own = KCodex, Id = UM17 } };
        foreach (var cs in cases)
        {
            string[] wrong = { KArt, KStrike, KCodex, "rally", "regiment", "penitence", "ambush", "cruelty", "stimulation", "", "STRIKEISH" };
            foreach (var w in wrong)
            {
                if (string.Equals(w, cs.Own, StringComparison.OrdinalIgnoreCase)) continue;
                fired = -7; bool claimed = DirectKeyword(ctx, cs.C, w, null, out fired); if (claimed || fired != 0) any = true;
                R.Ok(!claimed && fired == 0, "neg.wrongKeyword." + cs.Id + "." + (w == "" ? "empty" : w) + ".notClaimedFired0", "claimed=" + claimed + " fired=" + fired);
            }
            fired = -7; bool nullKw = DirectKeyword(ctx, cs.C, null, null, out fired); if (nullKw || fired != 0) any = true;
            R.Ok(!nullKw && fired == 0, "neg.wrongKeyword." + cs.Id + ".null.notClaimed", "fired=" + fired);
            fired = -7; bool tac = DirectTactic(ctx, 0, cs.C.Card, null, out fired); if (tac || fired != 0) any = true;
            R.Ok(!tac && fired == 0, "neg.wrongEntry.tacticBodyOn." + cs.Id + ".notClaimed", "fired=" + fired);
        }
        fired = -7; bool onDummy = false; foreach (var w in AllWords) { fired = -7; if (DirectKeyword(ctx, dummy, w, null, out fired) || fired != 0) onDummy = true; }
        R.Ok(!onDummy, "neg.wrongCarrier.SW5.allThreeWordsNotClaimed", "any=" + onDummy);
        fired = -7; bool nullCarrier = DirectKeyword(ctx, null, KStrike, null, out fired); R.Ok(!nullCarrier && fired == 0, "neg.nullCarrier.notClaimed", "fired=" + fired);
        R.Ok(!any && ZeroAll() && BoardText(ctx) == b0 && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[") == 0 && ctx.ActionLog.Count == al0, "neg.allWrongEntrances.zeroCountersZeroStateZeroRngZeroLogs", "any=" + any + " " + Counters() + " board=" + BoardText(ctx));
        ResetMine();
    }

    delegate Action RuntimeMut(CardDef c);
    static readonly FieldInfo AbilityBuffsField = typeof(CardDatabase).GetField("_abilityBuffsById", BindingFlags.NonPublic | BindingFlags.Static);
    static RuntimeMut RM_Targeted(int v) { return c => { var pi = typeof(CardDef).GetProperty("Targeted"); var set = pi.GetSetMethod(true); int old = c.Targeted; set.Invoke(c, new object[] { v }); return () => set.Invoke(c, new object[] { old }); }; }
    static RuntimeMut RM_Index(int i, string field, int v) { return c => { var r = c.TriggerAbilityIndices[i]; var fi = typeof(CardDef.TriggerAbilityIndexSpec).GetField(field); int old = (int)fi.GetValue(r); fi.SetValue(r, v); return () => fi.SetValue(r, old); }; }
    static RuntimeMut RM_Crit(int ab, int lg, string field, int v) { return c => { var s = c.AbilityTargetCriteriaAt(ab, lg); if (s == null) throw new InvalidOperationException("criteria row missing " + ab + "/" + lg); var fi = typeof(CardDef.CountSetSpec).GetField(field); int old = (int)fi.GetValue(s); fi.SetValue(s, v); return () => fi.SetValue(s, old); }; }
    static RuntimeMut RM_Dmg(int ab, int lg, string field, int v) { return c => { var d = c.AbilityDamageAt(ab, lg); if (d == null) throw new InvalidOperationException("damage row missing " + ab + "/" + lg); var fi = typeof(CardDef.AbilityDamageSpec).GetField(field); int old = (int)fi.GetValue(d); fi.SetValue(d, v); return () => fi.SetValue(d, old); }; }
    static RuntimeMut RM_SummonIds(int idx, string[] ids) { return c => { var arr = c.AbilitySummons; if (arr == null || idx < 0 || idx >= arr.Length) throw new InvalidOperationException("summon row missing idx=" + idx); var old = arr[idx].UnitsToSummon; arr[idx].UnitsToSummon = ids; return () => arr[idx].UnitsToSummon = old; }; }
    static RuntimeMut RM_SummonFlag(int idx, string field, int v) { return c => { var arr = c.AbilitySummons; if (arr == null || idx < 0 || idx >= arr.Length) throw new InvalidOperationException("summon row missing idx=" + idx); var fi = typeof(CardDef.AbilitySummonSpec).GetField(field); int old = (int)fi.GetValue(arr[idx]); fi.SetValue(arr[idx], v); return () => fi.SetValue(arr[idx], old); }; }
    static RuntimeMut RM_BuffMapReplace(CardDatabase.AbilityBuffSpec[] rows) { return c => { if (AbilityBuffsField == null) throw new InvalidOperationException("_abilityBuffsById not found"); var map = (Dictionary<string, CardDatabase.AbilityBuffSpec[]>)AbilityBuffsField.GetValue(null); CardDatabase.AbilityBuffSpec[] old; bool had = map.TryGetValue(c.Id, out old); map[c.Id] = rows; return () => { if (had) map[c.Id] = old; else map.Remove(c.Id); }; }; }
    static RuntimeMut RM_BuffMapRemove() { return c => { if (AbilityBuffsField == null) throw new InvalidOperationException("_abilityBuffsById not found"); var map = (Dictionary<string, CardDatabase.AbilityBuffSpec[]>)AbilityBuffsField.GetValue(null); CardDatabase.AbilityBuffSpec[] old; bool had = map.TryGetValue(c.Id, out old); map.Remove(c.Id); return () => { if (had) map[c.Id] = old; }; }; }

    static void RuntimeDriftCase(OwnerAssertReporter R, List<CardDef> pool, int seed, string name, string id, string keyword, RuntimeMut mutate)
    {
        ResetMine(); var ctx = Ctx(pool, seed); var card = Get(pool, id); var carrier = Place(ctx, 0, BoardSlots.Right, 0, card);
        if (card == null || carrier == null) { R.Ok(false, "neg.runtimeDrift." + name + ".setup", "missing " + id); return; }
        string before = BoardText(ctx) + " || carrier=" + Stats(carrier); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, al0 = ctx.ActionLog.Count;
        bool claimed = false; int fired = -7; string err = null; Action undo = null;
        try
        {
            undo = mutate(card); if (undo == null) throw new InvalidOperationException("mutate returned null undo");
            claimed = DirectKeyword(ctx, carrier, keyword, null, out fired);
        }
        catch (Exception e) { err = e.GetType().Name + ": " + e.Message; }
        finally { if (undo != null) try { undo(); } catch (Exception e2) { err = (err ?? "") + " restore:" + e2.Message; } }
        string after = BoardText(ctx) + " || carrier=" + Stats(carrier);
        R.Ok(err == null && !claimed && fired == 0 && Exec == 0 && Steps == 0 && Applied == 0 && Stunned == 0 && Buffed == 0 && Declined == 0 && Drift == 1 && Runs == 0 && Summoned == 0 && HCalls == 0 && HActual == 0 && ECalls == 0 && EActual == 0 && MCalls == 0 && MActual == 0 && UExec == 0 && TExec == 0 && CExec == 0 && after == before && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[") == 0 && ctx.ActionLog.Count == al0, "neg.runtimeDrift." + name, "err=" + (err ?? "-") + " claimed=" + claimed + " fired=" + fired + " " + Counters() + " stateSame=" + (after == before) + (after == before ? "" : " before=" + before + " after=" + after));
        bool restored = RuleCore.StructuredAtomOwnsSummonFixedForTest(card, keyword);
        R.Ok(restored && Drift == 1 && Exec == 0 && Steps == 0 && Declined == 0 && Runs == 0 && Summoned == 0 && after == before && !Empty(RuleCore.StructuredAtomSummonFixedSnapshotForTest(card, keyword)), "neg.runtimeDrift." + name + ".restoredClaimsAgain.zeroRunCounters", Counters() + " restored=" + restored);
        ResetMine();
    }
    static void NegRuntimeDrift(OwnerAssertReporter R, List<CardDef> pool)
    {
        int s = SeedBase + 100;
        // ── GOF61 · strike · owned ab0 / sibling ab1 ──
        RuntimeDriftCase(R, pool, s++, "GOF61.targeted0to1", GOF61, KStrike, RM_Targeted(1));
        RuntimeDriftCase(R, pool, s++, "GOF61.index.row0(owned).Ca70to71", GOF61, KStrike, RM_Index(0, "Ca", 71));
        RuntimeDriftCase(R, pool, s++, "GOF61.index.row0(owned).Trigger580to581", GOF61, KStrike, RM_Index(0, "Trigger", 581));
        RuntimeDriftCase(R, pool, s++, "GOF61.index.row0(owned).Pa10to9", GOF61, KStrike, RM_Index(0, "Pa", 9));
        RuntimeDriftCase(R, pool, s++, "GOF61.index.row1(siblingUnstable).Ca10to11", GOF61, KStrike, RM_Index(1, "Ca", 11));
        RuntimeDriftCase(R, pool, s++, "GOF61.index.row1(siblingUnstable).Trigger81to82", GOF61, KStrike, RM_Index(1, "Trigger", 82));
        RuntimeDriftCase(R, pool, s++, "GOF61.summon.row0.idsGof3ToX", GOF61, KStrike, RM_SummonIds(0, new[] { "X" }));
        RuntimeDriftCase(R, pool, s++, "GOF61.summon.row0.idsEmptied", GOF61, KStrike, RM_SummonIds(0, new string[0]));
        RuntimeDriftCase(R, pool, s++, "GOF61.summon.row0.idsExtraTwo", GOF61, KStrike, RM_SummonIds(0, new[] { TGOF3, TGOF3 }));
        RuntimeDriftCase(R, pool, s++, "GOF61.summon.row0.isForEnemy0to1", GOF61, KStrike, RM_SummonFlag(0, "IsForEnemy", 1));
        RuntimeDriftCase(R, pool, s++, "GOF61.summon.row0.createAtPos0to1", GOF61, KStrike, RM_SummonFlag(0, "CreateAtPos", 1));
        RuntimeDriftCase(R, pool, s++, "GOF61.summon.row0.moveToPos0to1", GOF61, KStrike, RM_SummonFlag(0, "MoveToPos", 1));
        RuntimeDriftCase(R, pool, s++, "GOF61.summon.row0.summonAllTargets0to1", GOF61, KStrike, RM_SummonFlag(0, "SummonAllTargets", 1));
        RuntimeDriftCase(R, pool, s++, "GOF61.summon.row0.chooseCardInPlay0to1", GOF61, KStrike, RM_SummonFlag(0, "ChooseCardInPlay", 1));
        RuntimeDriftCase(R, pool, s++, "GOF61.summon.row0.keepEffects0to1", GOF61, KStrike, RM_SummonFlag(0, "KeepEffects", 1));
        RuntimeDriftCase(R, pool, s++, "GOF61.summon.row0.shouldRemoveFromCemetery0to1", GOF61, KStrike, RM_SummonFlag(0, "ShouldRemoveFromCemetery", 1));
        RuntimeDriftCase(R, pool, s++, "GOF61.summon.row1(sibling).idsNeutralToX", GOF61, KStrike, RM_SummonIds(1, new[] { "X" }));
        RuntimeDriftCase(R, pool, s++, "GOF61.damage.row0(ownedDormant).Min0to1", GOF61, KStrike, RM_Dmg(0, 0, "Min", 1));
        RuntimeDriftCase(R, pool, s++, "GOF61.damage.row1(siblingUnstable).Min1to2", GOF61, KStrike, RM_Dmg(1, 0, "Min", 2));
        RuntimeDriftCase(R, pool, s++, "GOF61.damage.row1(siblingUnstable).Type5to0", GOF61, KStrike, RM_Dmg(1, 0, "Type", 0));
        RuntimeDriftCase(R, pool, s++, "GOF61.crit.row0(owned).TargetsAffected0to10", GOF61, KStrike, RM_Crit(0, 0, "TargetsAffected", 10));
        RuntimeDriftCase(R, pool, s++, "GOF61.crit.row0(owned).EnemyUnits0to1", GOF61, KStrike, RM_Crit(0, 0, "EnemyUnits", 1));
        RuntimeDriftCase(R, pool, s++, "GOF61.buffs.removed", GOF61, KStrike, RM_BuffMapRemove());
        // ── SAU28 · artifice · owned ab0 / sibling Talent ab1 ──
        RuntimeDriftCase(R, pool, s++, "SAU28.targeted0to1", SAU28, KArt, RM_Targeted(1));
        RuntimeDriftCase(R, pool, s++, "SAU28.index.row0(owned).Ca70to71", SAU28, KArt, RM_Index(0, "Ca", 71));
        RuntimeDriftCase(R, pool, s++, "SAU28.index.row0(owned).Trigger560to561", SAU28, KArt, RM_Index(0, "Trigger", 561));
        RuntimeDriftCase(R, pool, s++, "SAU28.index.row1(siblingTalent).Ca100to101", SAU28, KArt, RM_Index(1, "Ca", 101));
        RuntimeDriftCase(R, pool, s++, "SAU28.summon.row0.idsSau5ToX", SAU28, KArt, RM_SummonIds(0, new[] { "X" }));
        RuntimeDriftCase(R, pool, s++, "SAU28.summon.row0.idsSwappedSiblingTemplate", SAU28, KArt, RM_SummonIds(0, new[] { "27a4b748a7bf358499f038aa09895ead" }));
        RuntimeDriftCase(R, pool, s++, "SAU28.summon.row0.isForEnemy0to1", SAU28, KArt, RM_SummonFlag(0, "IsForEnemy", 1));
        RuntimeDriftCase(R, pool, s++, "SAU28.summon.row0.createAtPos0to14", SAU28, KArt, RM_SummonFlag(0, "CreateAtPos", 14));
        RuntimeDriftCase(R, pool, s++, "SAU28.summon.row0.moveToPos0to14", SAU28, KArt, RM_SummonFlag(0, "MoveToPos", 14));
        RuntimeDriftCase(R, pool, s++, "SAU28.summon.row0.summonAllTargets0to1", SAU28, KArt, RM_SummonFlag(0, "SummonAllTargets", 1));
        RuntimeDriftCase(R, pool, s++, "SAU28.summon.row0.chooseCardInPlay0to1", SAU28, KArt, RM_SummonFlag(0, "ChooseCardInPlay", 1));
        RuntimeDriftCase(R, pool, s++, "SAU28.summon.row0.keepEffects0to1", SAU28, KArt, RM_SummonFlag(0, "KeepEffects", 1));
        RuntimeDriftCase(R, pool, s++, "SAU28.summon.row0.cem0to1", SAU28, KArt, RM_SummonFlag(0, "ShouldRemoveFromCemetery", 1));
        RuntimeDriftCase(R, pool, s++, "SAU28.summon.row1(siblingTalent).idsEmptied", SAU28, KArt, RM_SummonIds(1, new string[0]));
        RuntimeDriftCase(R, pool, s++, "SAU28.summon.row1(siblingTalent).idsChanged", SAU28, KArt, RM_SummonIds(1, new[] { "X" }));
        RuntimeDriftCase(R, pool, s++, "SAU28.damage.row0.Min0to1", SAU28, KArt, RM_Dmg(0, 0, "Min", 1));
        RuntimeDriftCase(R, pool, s++, "SAU28.damage.row1(siblingTalent).Max0to1", SAU28, KArt, RM_Dmg(1, 0, "Max", 1));
        RuntimeDriftCase(R, pool, s++, "SAU28.crit.row0(owned).TargetsAffected0to10", SAU28, KArt, RM_Crit(0, 0, "TargetsAffected", 10));
        RuntimeDriftCase(R, pool, s++, "SAU28.crit.row0(owned).MaxTargets0to1", SAU28, KArt, RM_Crit(0, 0, "MaxTargets", 1));
        RuntimeDriftCase(R, pool, s++, "SAU28.buffs.injectedExtra", SAU28, KArt, RM_BuffMapReplace(new[] { new CardDatabase.AbilityBuffSpec { Ab = 0, Lg = 0, BuffType = 1, MeleeAttackChange = 1 } }));
        // ── SAU34 · artifice · owned ab1 / sibling Talent ab0 ──
        RuntimeDriftCase(R, pool, s++, "SAU34.targeted0to1", SAU34, KArt, RM_Targeted(1));
        RuntimeDriftCase(R, pool, s++, "SAU34.index.row0(siblingTalent).Ca100to101", SAU34, KArt, RM_Index(0, "Ca", 101));
        RuntimeDriftCase(R, pool, s++, "SAU34.index.row0(siblingTalent).Trigger46to47", SAU34, KArt, RM_Index(0, "Trigger", 47));
        RuntimeDriftCase(R, pool, s++, "SAU34.index.row1(owned).Ca70to71", SAU34, KArt, RM_Index(1, "Ca", 71));
        RuntimeDriftCase(R, pool, s++, "SAU34.index.row1(owned).Trigger560to561", SAU34, KArt, RM_Index(1, "Trigger", 561));
        RuntimeDriftCase(R, pool, s++, "SAU34.summon.row0(siblingTalent).idsEmptied", SAU34, KArt, RM_SummonIds(0, new string[0]));
        RuntimeDriftCase(R, pool, s++, "SAU34.summon.row0(siblingTalent).idsChanged", SAU34, KArt, RM_SummonIds(0, new[] { "X" }));
        RuntimeDriftCase(R, pool, s++, "SAU34.summon.row1.idsSau5ToX", SAU34, KArt, RM_SummonIds(1, new[] { "X" }));
        RuntimeDriftCase(R, pool, s++, "SAU34.summon.row1.isForEnemy0to1", SAU34, KArt, RM_SummonFlag(1, "IsForEnemy", 1));
        RuntimeDriftCase(R, pool, s++, "SAU34.summon.row1.createAtPos0to14", SAU34, KArt, RM_SummonFlag(1, "CreateAtPos", 14));
        RuntimeDriftCase(R, pool, s++, "SAU34.summon.row1.moveToPos0to14", SAU34, KArt, RM_SummonFlag(1, "MoveToPos", 14));
        RuntimeDriftCase(R, pool, s++, "SAU34.summon.row1.summonAllTargets0to1", SAU34, KArt, RM_SummonFlag(1, "SummonAllTargets", 1));
        RuntimeDriftCase(R, pool, s++, "SAU34.summon.row1.chooseCardInPlay0to1", SAU34, KArt, RM_SummonFlag(1, "ChooseCardInPlay", 1));
        RuntimeDriftCase(R, pool, s++, "SAU34.summon.row1.keepEffects0to1", SAU34, KArt, RM_SummonFlag(1, "KeepEffects", 1));
        RuntimeDriftCase(R, pool, s++, "SAU34.summon.row1.cem0to1", SAU34, KArt, RM_SummonFlag(1, "ShouldRemoveFromCemetery", 1));
        RuntimeDriftCase(R, pool, s++, "SAU34.damage.row0(siblingTalent).Min0to1", SAU34, KArt, RM_Dmg(0, 0, "Min", 1));
        RuntimeDriftCase(R, pool, s++, "SAU34.damage.row1(owned).Max0to1", SAU34, KArt, RM_Dmg(1, 0, "Max", 1));
        RuntimeDriftCase(R, pool, s++, "SAU34.crit.row1(owned).TargetsAffected0to10", SAU34, KArt, RM_Crit(1, 0, "TargetsAffected", 10));
        RuntimeDriftCase(R, pool, s++, "SAU34.crit.row1(owned).FriendlyUnits0to1", SAU34, KArt, RM_Crit(1, 0, "FriendlyUnits", 1));
        // ── UM17 · codex · single owned row ──
        RuntimeDriftCase(R, pool, s++, "UM17.targeted0to1", UM17, KCodex, RM_Targeted(1));
        RuntimeDriftCase(R, pool, s++, "UM17.index.row0.Ca70to71", UM17, KCodex, RM_Index(0, "Ca", 71));
        RuntimeDriftCase(R, pool, s++, "UM17.index.row0.Trigger145to146", UM17, KCodex, RM_Index(0, "Trigger", 146));
        RuntimeDriftCase(R, pool, s++, "UM17.summon.row0.idsUm6ToX", UM17, KCodex, RM_SummonIds(0, new[] { "X" }));
        RuntimeDriftCase(R, pool, s++, "UM17.summon.row0.idsEmptied", UM17, KCodex, RM_SummonIds(0, new string[0]));
        RuntimeDriftCase(R, pool, s++, "UM17.summon.row0.isForEnemy0to1", UM17, KCodex, RM_SummonFlag(0, "IsForEnemy", 1));
        RuntimeDriftCase(R, pool, s++, "UM17.summon.row0.createAtPos0to14", UM17, KCodex, RM_SummonFlag(0, "CreateAtPos", 14));
        RuntimeDriftCase(R, pool, s++, "UM17.summon.row0.moveToPos0to14", UM17, KCodex, RM_SummonFlag(0, "MoveToPos", 14));
        RuntimeDriftCase(R, pool, s++, "UM17.summon.row0.summonAllTargets0to1", UM17, KCodex, RM_SummonFlag(0, "SummonAllTargets", 1));
        RuntimeDriftCase(R, pool, s++, "UM17.summon.row0.chooseCardInPlay0to1", UM17, KCodex, RM_SummonFlag(0, "ChooseCardInPlay", 1));
        RuntimeDriftCase(R, pool, s++, "UM17.summon.row0.keepEffects0to1", UM17, KCodex, RM_SummonFlag(0, "KeepEffects", 1));
        RuntimeDriftCase(R, pool, s++, "UM17.summon.row0.cem0to1", UM17, KCodex, RM_SummonFlag(0, "ShouldRemoveFromCemetery", 1));
        RuntimeDriftCase(R, pool, s++, "UM17.damage.row0.Min0to1", UM17, KCodex, RM_Dmg(0, 0, "Min", 1));
        RuntimeDriftCase(R, pool, s++, "UM17.damage.row0.Type0to3", UM17, KCodex, RM_Dmg(0, 0, "Type", 3));
        RuntimeDriftCase(R, pool, s++, "UM17.crit.row0.TargetsAffected0to10", UM17, KCodex, RM_Crit(0, 0, "TargetsAffected", 10));
        RuntimeDriftCase(R, pool, s++, "UM17.crit.row0.FriendlyUnits0to1", UM17, KCodex, RM_Crit(0, 0, "FriendlyUnits", 1));
        RuntimeDriftCase(R, pool, s++, "UM17.crit.row0.PlayerTurn-1to1", UM17, KCodex, RM_Crit(0, 0, "PlayerTurn", 1));
        RuntimeDriftCase(R, pool, s++, "UM17.buffs.injectedExtra", UM17, KCodex, RM_BuffMapReplace(new[] { new CardDatabase.AbilityBuffSpec { Ab = 0, Lg = 0, BuffType = 1, HealthChange = 1 } }));
        ResetMine();
    }

    delegate Action TruthMut(CardAbilitiesTruth.CardDto tc);
    static void TruthDriftCase(OwnerAssertReporter R, List<CardDef> pool, string name, string id, string keyword, TruthMut mutate)
    {
        ResetMine(); var card = Get(pool, id); var tc = CardAbilitiesTruth.Find(id);
        bool before = RuleCore.StructuredAtomOwnsSummonFixedForTest(card, keyword);
        Action undo = null; bool claimed = false; string err = null;
        try { undo = mutate(tc); if (undo == null) throw new InvalidOperationException("mutate returned null undo"); claimed = RuleCore.StructuredAtomOwnsSummonFixedForTest(card, keyword); }
        catch (Exception e) { err = e.GetType().Name + ": " + e.Message; }
        finally { if (undo != null) try { undo(); } catch (Exception e2) { err = (err ?? "") + " restore:" + e2.Message; } }
        bool restored = RuleCore.StructuredAtomOwnsSummonFixedForTest(card, keyword);
        R.Ok(err == null && before && !claimed && restored && ZeroAll() && !Empty(RuleCore.StructuredAtomSummonFixedSnapshotForTest(card, keyword)), "neg.truthDrift." + name + ".silentRejectZeroCountersZeroDrift.restoredClaimsAgain", "err=" + (err ?? "-") + " before=" + before + " claimed=" + claimed + " restored=" + restored + " " + Counters());
        ResetMine();
    }
    static void NegTruthDrift(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        foreach (var e in Rows)
        {
            ResetMine(); var card = Get(pool, e.Id); string kw = e.Kw;
            var bad = OwnerDriftMatrix.Run(e.Id, delegate { return RuleCore.StructuredAtomOwnsSummonFixedForTest(card, kw); }, delegate(string path) { ResetMine(); });
            R.Ok(bad.Count == 0 && ZeroAll(), "neg.truthMatrix." + e.Id + "." + kw + ".allAbilityTreeLeavesRejectedSilently", "bad=" + OwnerDriftMatrix.Join(bad, 8) + " " + Counters());
        }
        ResetMine();
        TruthDriftCase(R, pool, "GOF61.ownedSummonIdGof3ToX", GOF61, KStrike, delegate(CardAbilitiesTruth.CardDto tc) { var arr = tc.abilities[0].logic[0].summon.unitsToSummon; var old = arr[0]; arr[0] = "X"; return delegate { arr[0] = old; }; });
        TruthDriftCase(R, pool, "GOF61.ownedPlayersAffected10to0", GOF61, KStrike, delegate(CardAbilitiesTruth.CardDto tc) { var l = tc.abilities[0].logic[0]; var old = l.playersAffected; l.playersAffected = 0; return delegate { l.playersAffected = old; }; });
        TruthDriftCase(R, pool, "GOF61.targeted0to1", GOF61, KStrike, delegate(CardAbilitiesTruth.CardDto tc) { var old = tc.targeted; tc.targeted = 1; return delegate { tc.targeted = old; }; });
        TruthDriftCase(R, pool, "GOF61.cardType0to10", GOF61, KStrike, delegate(CardAbilitiesTruth.CardDto tc) { var old = tc.cardType; tc.cardType = 10; return delegate { tc.cardType = old; }; });
        TruthDriftCase(R, pool, "GOF61.hasActiveAbility0to1", GOF61, KStrike, delegate(CardAbilitiesTruth.CardDto tc) { var old = tc.hasActiveAbility; tc.hasActiveAbility = 1; return delegate { tc.hasActiveAbility = old; }; });
        TruthDriftCase(R, pool, "GOF61.siblingUnstableTrait40to41", GOF61, KStrike, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[1].logic[0].buff; var old = b.trait; b.trait = 41; return delegate { b.trait = old; }; });
        TruthDriftCase(R, pool, "SAU28.ownedSummonIdSau5ToX", SAU28, KArt, delegate(CardAbilitiesTruth.CardDto tc) { var arr = tc.abilities[0].logic[0].summon.unitsToSummon; var old = arr[0]; arr[0] = "X"; return delegate { arr[0] = old; }; });
        TruthDriftCase(R, pool, "SAU28.ownedTrigger560to561", SAU28, KArt, delegate(CardAbilitiesTruth.CardDto tc) { var a = tc.abilities[0]; var old = a.trigger; a.trigger = 561; return delegate { a.trigger = old; }; });
        TruthDriftCase(R, pool, "SAU28.siblingTalentCreatedIdChanged", SAU28, KArt, delegate(CardAbilitiesTruth.CardDto tc) { var arr = tc.abilities[1].logic[0].summon.unitsToSummon; var old = arr[0]; arr[0] = "X"; return delegate { arr[0] = old; }; });
        TruthDriftCase(R, pool, "SAU28.abilitiesOrderSwapped", SAU28, KArt, delegate(CardAbilitiesTruth.CardDto tc) { var a = tc.abilities[0]; tc.abilities[0] = tc.abilities[1]; tc.abilities[1] = a; return delegate { var b = tc.abilities[0]; tc.abilities[0] = tc.abilities[1]; tc.abilities[1] = b; }; });
        TruthDriftCase(R, pool, "SAU34.ownedSummonIdSau5ToX", SAU34, KArt, delegate(CardAbilitiesTruth.CardDto tc) { var arr = tc.abilities[1].logic[0].summon.unitsToSummon; var old = arr[0]; arr[0] = "X"; return delegate { arr[0] = old; }; });
        TruthDriftCase(R, pool, "SAU34.ownedTrigger560to561", SAU34, KArt, delegate(CardAbilitiesTruth.CardDto tc) { var a = tc.abilities[1]; var old = a.trigger; a.trigger = 561; return delegate { a.trigger = old; }; });
        TruthDriftCase(R, pool, "SAU34.siblingTalentCreatedIdChanged", SAU34, KArt, delegate(CardAbilitiesTruth.CardDto tc) { var arr = tc.abilities[0].logic[0].summon.unitsToSummon; var old = arr[0]; arr[0] = "X"; return delegate { arr[0] = old; }; });
        TruthDriftCase(R, pool, "SAU34.abilitiesOrderSwapped", SAU34, KArt, delegate(CardAbilitiesTruth.CardDto tc) { var a = tc.abilities[0]; tc.abilities[0] = tc.abilities[1]; tc.abilities[1] = a; return delegate { var b = tc.abilities[0]; tc.abilities[0] = tc.abilities[1]; tc.abilities[1] = b; }; });
        TruthDriftCase(R, pool, "UM17.ownedSummonIdUm6ToX", UM17, KCodex, delegate(CardAbilitiesTruth.CardDto tc) { var arr = tc.abilities[0].logic[0].summon.unitsToSummon; var old = arr[0]; arr[0] = "X"; return delegate { arr[0] = old; }; });
        TruthDriftCase(R, pool, "UM17.ownedTrigger145to144", UM17, KCodex, delegate(CardAbilitiesTruth.CardDto tc) { var a = tc.abilities[0]; var old = a.trigger; a.trigger = 144; return delegate { a.trigger = old; }; });
        TruthDriftCase(R, pool, "UM17.cardType0to20", UM17, KCodex, delegate(CardAbilitiesTruth.CardDto tc) { var old = tc.cardType; tc.cardType = 20; return delegate { tc.cardType = old; }; });
        TruthDriftCase(R, pool, "UM17.targeted0to1", UM17, KCodex, delegate(CardAbilitiesTruth.CardDto tc) { var old = tc.targeted; tc.targeted = 1; return delegate { tc.targeted = old; }; });
        TruthDriftCase(R, pool, "UM17.hasActiveAbility0to1", UM17, KCodex, delegate(CardAbilitiesTruth.CardDto tc) { var old = tc.hasActiveAbility; tc.hasActiveAbility = 1; return delegate { tc.hasActiveAbility = old; }; });
        TruthDriftCase(R, pool, "UM17.hasAlternativeAbility0to1", UM17, KCodex, delegate(CardAbilitiesTruth.CardDto tc) { var old = tc.hasAlternativeAbility; tc.hasAlternativeAbility = 1; return delegate { tc.hasAlternativeAbility = old; }; });
        ResetMine();
    }

    public static void Run()
    {
        var R = new OwnerAssertReporter(Tag);
        try
        {
            var pool = CardDatabase.Load(); CardAbilitiesTruth.WarmUp();
            R.Ok(pool != null && pool.Count >= 1142, "host.pool.loaded", "pool=" + (pool == null ? -1 : pool.Count));
            R.Ok(CardAbilitiesTruth.IsLoaded && CardAbilitiesTruth.Count >= 1351, "host.truth.loaded", "count=" + CardAbilitiesTruth.Count);
            R.Ok(AbilityBuffsField != null, "host.reflection.buffMap.ready", "buffField=" + (AbilityBuffsField != null));
            if (pool == null || pool.Count == 0) { R.Finish(); return; }
            R.Section("DATA", delegate { SectionData(R, pool); });
            R.Section("POS", delegate { PosArtificePair(R, pool); PosStrikeGof61(R, pool); PosCodexUm17(R, pool); });
            R.Section("EDGE", delegate { EdgeBoardPositionsOwnerAndOccupancy(R, pool); EdgeFullBoardClaimsButZero(R, pool); EdgeRepeatStackAndTurnPassage(R, pool); EdgeCodexNotExhaustedDoesNotFire(R, pool); });
            R.Section("NEG", delegate { NegWrongEntrances(R, pool); NegRuntimeDrift(R, pool); NegTruthDrift(R, pool); });
        }
        catch (Exception e) { R.Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace); }
        finally { ResetMine(); }
        R.Finish();
    }
}
