// B514_AtomControl_Assert.cs — 会话501 · 原子引擎 v19：独立 lane `control_stun_targeted`（family control_atoms · Stun 扩认领）
//   GSC21 Clamavus（可见 Genestealers 部队 · Rally trigger0 ab1 · ca130 stun ta30 点定；同行 ab0 Talent 归既有 TalentGrant；整卡 canon 锁定）
//   SAU17 Psychomancer（可见 Sautekh 部队 · Rally trigger0 ab0 · ca130 stun ta30 点定；truth buff{buffType3,trait100} 为休眠残键只入闸/投影）
// 口径：真池 CardDatabase.Load + live truth；POS/EDGE 全部走真手牌 RuleCore.PlayCard 自然打出（真部署 → FireTriggerOnBoard(rally) → 本 lane → CtlStunOne → 真 BeginTurn/EndTurn 到期）。
//       仅 supplementary 的 DirectKeyword/DirectTactic 用于 fired 读数与错入口负例，不冒充自然全链。
// 原版：ta30 GetTargets 只回 [chosen] 不筛 → 打出点选资格由卡级 cardTargetCriteria（RawCardScript.IsValidTarget）决定（敌方督军+非残骸部队、在Play四档、非异侧ward/stealth；camouflaged 闸只对 Tactic 不适用）；
//       ca130 → AddStun → CardScript.Stun（单位/在Play四档/unstunnable 免疫；已晕不叠层仍返回真重播；无敌护盾照晕；自己回合开始置位、该回合末摘除）。
// 计数：v19 独立 5 计数 runs/calls/applied/declined/drift；⛔ 不读写旧 _atomKit/v14/v15/v16/v17/Control/Rally97/TalentGrant 计数（本文件每段都断言旧计数恒 0 或不被本 lane 触碰）。
// 仅 Editor L1 实现级自测；ownerprobe 绿只是内环快测，Unity 权威由主对话复跑。0 RNG / 0 新存储 / 不改旧 v1–v17 断言。
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using RuleEngine;

public static class B514_AtomControl_Assert
{
    const string Tag = "B514ATOMCTL";
    const int SeedBase = 514000;
    const string Lane = "control_stun_targeted";
    const string IdG = "GSC21";
    const string IdS = "SAU17";

    static int Runs { get { return RuleCore.StructuredAtomControlStunRunsForTest; } }
    static int Calls { get { return RuleCore.StructuredAtomControlStunCallsForTest; } }
    static int Applied { get { return RuleCore.StructuredAtomControlStunAppliedForTest; } }
    static int Declined { get { return RuleCore.StructuredAtomControlStunDeclinedForTest; } }
    static int Drift { get { return RuleCore.StructuredAtomControlStunDriftRejectsForTest; } }
    static int OldExec { get { return RuleCore.StructuredAtomExecutionsForTest; } }
    static int OldApplied { get { return RuleCore.StructuredAtomAppliedForTest; } }
    static int OldStunned { get { return RuleCore.StructuredAtomStunnedForTest; } }
    static int OldBuffed { get { return RuleCore.StructuredAtomBuffedForTest; } }
    static int OldSteps { get { return RuleCore.StructuredAtomStepsForTest; } }
    static int OldDeclined { get { return RuleCore.StructuredAtomDeclinedForTest; } }
    static int OldDrift { get { return RuleCore.StructuredAtomDriftRejectsForTest; } }
    static int OldHealCalls { get { return RuleCore.StructuredAtomHealFixedCallsForTest; } }
    static int OldHealActual { get { return RuleCore.StructuredAtomHealFixedActualForTest; } }
    static int OldEcCalls { get { return RuleCore.StructuredAtomEcHealCallsForTest; } }
    static int OldEcActual { get { return RuleCore.StructuredAtomEcHealActualForTest; } }
    static int OldEcMultiCalls { get { return RuleCore.StructuredAtomEcMultiHealCallsForTest; } }
    static int OldEcMultiActual { get { return RuleCore.StructuredAtomEcMultiHealActualForTest; } }
    static int OldSummonRuns { get { return RuleCore.StructuredAtomSummonFixedRunsForTest; } }
    static int OldSummoned { get { return RuleCore.StructuredAtomSummonFixedSummonedForTest; } }
    static int OldControlExec { get { return RuleCore.StructuredControlExecutionsForTest; } }
    static int OldRally97Exec { get { return RuleCore.StructuredRally97ExecutionsForTest; } }
    static int OldTalentExec { get { return RuleCore.StructuredTalentGrantExecutionsForTest; } }

    static string Counters() { return "runs=" + Runs + " calls=" + Calls + " applied=" + Applied + " declined=" + Declined + " drift=" + Drift + " || old[atomExec=" + OldExec + " atomStunned=" + OldStunned + " atomSteps=" + OldSteps + " atomDeclined=" + OldDeclined + " atomDrift=" + OldDrift + " heal=" + OldHealCalls + "/" + OldHealActual + " ec=" + OldEcCalls + "/" + OldEcActual + " ecm=" + OldEcMultiCalls + "/" + OldEcMultiActual + " summon=" + OldSummonRuns + "/" + OldSummoned + " ctl=" + OldControlExec + " rally97=" + OldRally97Exec + " talent=" + OldTalentExec + "]"; }
    static void ResetAll()
    {
        RuleCore.ResetStructuredAtomControlStunForTest();
        RuleCore.ResetStructuredAtomForTest();
        RuleCore.ResetStructuredAtomHealFixedForTest();
        RuleCore.ResetStructuredAtomEcForTest();
        RuleCore.ResetStructuredAtomEcMultiForTest();
        RuleCore.ResetStructuredAtomSummonFixedForTest();
        RuleCore.ResetStructuredRally97ForTest();
        RuleCore.ResetStructuredControlForTest();
        RuleCore.ResetStructuredTalentGrantForTest();
    }
    static bool ZeroOwn() { return Runs == 0 && Calls == 0 && Applied == 0 && Declined == 0 && Drift == 0; }
    static bool OldZero()
    {
        return OldExec == 0 && OldApplied == 0 && OldStunned == 0 && OldBuffed == 0 && OldSteps == 0 && OldDeclined == 0 && OldDrift == 0
            && OldHealCalls == 0 && OldHealActual == 0 && OldEcCalls == 0 && OldEcActual == 0 && OldEcMultiCalls == 0 && OldEcMultiActual == 0
            && OldSummonRuns == 0 && OldSummoned == 0 && OldControlExec == 0 && OldRally97Exec == 0 && OldTalentExec == 0;
    }
    static bool ZeroAll() { return ZeroOwn() && OldZero(); }
    sealed class Kit { public int Runs, Calls, Applied, Declined, Drift; public bool OldClean; }
    static Kit Now() { return new Kit { Runs = Runs, Calls = Calls, Applied = Applied, Declined = Declined, Drift = Drift, OldClean = OldZero() }; }
    static string Signed(int d) { return (d >= 0 ? "+" : "") + d; }
    static string KitDelta(Kit b, Kit a) { return "runs" + Signed(a.Runs - b.Runs) + " calls" + Signed(a.Calls - b.Calls) + " applied" + Signed(a.Applied - b.Applied) + " declined" + Signed(a.Declined - b.Declined) + " drift" + Signed(a.Drift - b.Drift) + " oldClean=" + a.OldClean; }
    /// <summary>本 lane 自上次快照以来的精确增量；Drift 恒 0、旧计数仍全 0。</summary>
    static bool Delta(Kit b, Kit a, int runs, int calls, int applied, int declined)
    {
        return a.Runs - b.Runs == runs && a.Calls - b.Calls == calls && a.Applied - b.Applied == applied && a.Declined - b.Declined == declined && a.Drift - b.Drift == 0 && a.OldClean;
    }

    static CardDef Get(List<CardDef> pool, string id) { if (pool == null) return null; for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].Id == id) return pool[i]; return null; }
    static CardDef Pad(int p, int i) { return new CardDef("B514_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0); }
    static CardDef Hero(string id) { return new CardDef(id, id, "hero", "", null, "Test", 0, 0, 30, 0, null, subtype: "Warlord"); }
    static CardDef Prey(string id, int hp) { return new CardDef(id, id, "unit", "", "common", "Test", 1, 1, hp, 0); }
    static BattleContext Ctx(List<CardDef> pool, int seed)
    {
        var ctx = RuleCore.NewBattle(new List<CardDef> { Hero("B514_HERO0") }, new List<CardDef> { Hero("B514_HERO1") }, seed: seed, shuffle: false, cardPool: pool);
        RuleCore.PumpActionQueues(ctx);
        for (int p = 0; p < 2; p++) { ctx.Players[p].Hand.Clear(); ctx.Players[p].Deck.Clear(); ctx.Players[p].Discard.Clear(); ctx.Players[p].Energy = 20; ctx.Players[p].MaxEnergy = 20; }
        for (int p = 0; p < 2; p++) for (int i = 0; i < 26; i++) ctx.Players[p].Deck.Add(ctx.NewInstance(Pad(p, i)));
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
    static int FirstFreeSlot(PlayerState p) { for (int s = 0; s < BoardSpec.Size; s++) { if (s == BoardSpec.WarlordSlot) continue; if (p.Board[s] == null) return s; } return -1; }
    /// <summary>真手牌自然打出点定单位：RuleCore.PlayCard 部署 → PlayCardCore 对单位自身发 Rally(chosen) → FireTriggerOnBoard(kw=rally) → 本 lane。</summary>
    static int PlayUnit(BattleContext ctx, CardDef card, UnitState chosen, out int placed)
    {
        placed = -1; if (ctx == null || card == null) return -999;
        int slot = FirstFreeSlot(ctx.Players[0]); if (slot < 0) return -998;
        ctx.Players[0].Hand.Add(ctx.NewInstance(card)); int idx = ctx.Players[0].Hand.Count - 1;
        int code = RuleCore.PlayCard(ctx, 0, idx, slot, out placed, chosen); RuleCore.PumpActionQueues(ctx); return code;
    }
    static void EndAndPump(BattleContext ctx) { RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx); }
    static void BeginAndPump(BattleContext ctx) { RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx); }
    static int TempCount(UnitState u) { return u != null && u.TempBuffs != null ? u.TempBuffs.Count : -1; }
    static int TraitCount(UnitState u) { return u != null && u.TraitEffects != null ? u.TraitEffects.Count : -1; }
    static int StunLayer(UnitState u) { if (u == null || u.Keywords == null) return -2; int v; return u.Keywords.TryGetValue("stun", out v) ? v : -1; }
    static int KwLayer(UnitState u, string k) { if (u == null || u.Keywords == null) return -2; int v; return u.Keywords.TryGetValue(k, out v) ? v : -1; }
    static string KwText(UnitState u) { if (u == null || u.Keywords == null) return "null"; var sb = new StringBuilder(); foreach (var kv in u.Keywords) sb.Append(kv.Key).Append('=').Append(kv.Value).Append(','); return sb.ToString(); }
    static string Stats(UnitState u)
    {
        if (u == null) return "null";
        return (u.Name ?? "?") + " atk=" + u.Attack + " rng=" + u.RangedAttack + " arm=" + u.Armor + " hp=" + u.Health + "/" + u.MaxHealth + " alive=" + (u.IsAlive ? 1 : 0) + " rem=" + (u.IsRemnant ? 1 : 0)
            + " stun=" + (u.Has("stun") ? 1 : 0) + " layer=" + StunLayer(u) + " isStunned=" + (u.IsStunned ? 1 : 0) + " atStart=" + (u.StunnedAtStartOfTurn ? 1 : 0)
            + " tmp=" + TempCount(u) + " tr=" + TraitCount(u) + " kw[" + KwText(u) + "]";
    }
    /// <summary>物理/关键词状态（不含 stun 三态字段）：用于「只多了 stun、其它什么都没变」的逐字对比。</summary>
    static string Phys(UnitState u)
    {
        if (u == null) return "null";
        var sb = new StringBuilder();
        sb.Append(u.Name ?? "?").Append(" atk=").Append(u.Attack).Append(" rng=").Append(u.RangedAttack).Append(" arm=").Append(u.Armor).Append(" hp=").Append(u.Health).Append('/').Append(u.MaxHealth).Append(" alive=").Append(u.IsAlive ? 1 : 0).Append(" rem=").Append(u.IsRemnant ? 1 : 0).Append(" tmp=").Append(TempCount(u)).Append(" tr=").Append(TraitCount(u)).Append(" kw[");
        if (u.Keywords != null) foreach (var kv in u.Keywords) { if (string.Equals(kv.Key, "stun", StringComparison.Ordinal)) continue; sb.Append(kv.Key).Append('=').Append(kv.Value).Append(','); }
        sb.Append(']'); return sb.ToString();
    }
    static bool ZeroRuns() { return Runs == 0 && Calls == 0 && Applied == 0 && Declined == 0; }
    static int BoardCount(BattleContext ctx, int p) { int n = 0; foreach (var u in ctx.Players[p].Board) if (u != null) n++; return n; }
    static int StunnedCount(BattleContext ctx, int p) { int n = 0; foreach (var u in ctx.Players[p].Board) if (u != null && u.Has("stun")) n++; return n; }
    static int LogIdx(BattleContext ctx, int from, string needle) { for (int i = Math.Max(0, from); i < ctx.Events.Count; i++) { string s = ctx.Events[i]; if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) return i; } return -1; }
    static int CountLog(BattleContext ctx, int from, string needle) { int n = 0; for (int i = Math.Max(0, from); i < ctx.Events.Count; i++) { string s = ctx.Events[i]; if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) n++; } return n; }
    static bool EmptySnap(RuleCore.AtomCtlStunSnapshot[] a) { return a == null || a.Length == 0; }
    static bool EmptyOldGen(RuleCore.AtomEngineSnapshot[] a) { return a == null || a.Length == 0; }
    static bool DirectKeyword(BattleContext ctx, UnitState carrier, string keyword, UnitState chosen, out int fired) { return RuleCore.StructuredAtomTryExecuteKeywordForTest(ctx, carrier, keyword, chosen, out fired); }
    static bool DirectTactic(BattleContext ctx, int owner, CardDef card, UnitState chosen, out int fired) { return RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, owner, card, chosen, out fired); }

    // ==================================================================================================
    //  DATA：全池精确认领面=仅两卡；旧 v1–v17 快照/谓词/owner 不被抢；绑定表不扩；快照逐格
    // ==================================================================================================
    static void SectionData(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetAll();
        R.Ok(RuleCore.StructuredAtomTriggerBindingCountForTest == 6, "data.bindings.count6", "n=" + RuleCore.StructuredAtomTriggerBindingCountForTest);
        R.Ok(RuleCore.StructuredAtomTriggerOfKeywordForTest("rally") == -1 && RuleCore.StructuredAtomTriggerOfKeywordForTest("regiment") == 301 && RuleCore.StructuredAtomTriggerOfKeywordForTest("ambush") == 670 && RuleCore.StructuredAtomTriggerOfKeywordForTest("ecstasy") == 715 && RuleCore.StructuredAtomTriggerOfKeywordForTest("stimulation") == 710 && RuleCore.StructuredAtomTriggerOfKeywordForTest("cruelty") == 720 && RuleCore.StructuredAtomTriggerOfKeywordForTest("strike") == -1 && RuleCore.StructuredAtomTriggerOfKeywordForTest("artifice") == -1 && RuleCore.StructuredAtomTriggerOfKeywordForTest("codex") == -1,
            "data.bindings.rallyStillUnboundOldSixUnchanged.v19NewPrefixNotInTable", "rally=" + RuleCore.StructuredAtomTriggerOfKeywordForTest("rally"));
        foreach (var id in new[] { IdG, IdS })
        {
            var c = Get(pool, id);
            bool owns = RuleCore.StructuredAtomOwnsControlStunForTest(c);
            var snap = RuleCore.StructuredAtomControlStunSnapshotForTest(c);
            R.Ok(c != null && owns && snap != null && snap.Length == 1, "data." + id + ".ownedByV19OnlySnapshot1", "owns=" + owns + " snap=" + (snap == null ? -1 : snap.Length) + " " + Counters());
            R.Ok(EmptyOldGen(RuleCore.StructuredAtomSnapshotForTest(c)), "data." + id + ".genericV1toV5SnapshotFrozenEmpty", "generic=" + RuleCore.StructuredAtomSnapshotForTest(c).Length);
            R.Ok(EmptyOldGen(RuleCore.StructuredAtomBuffOnlySnapshotForTest(c)) && EmptyOldGen(RuleCore.StructuredAtomBuffOnlyTimedSnapshotForTest(c)) && EmptyOldGen(RuleCore.StructuredAtomUnitAddTraitSnapshotForTest(c)) && EmptyOldGen(RuleCore.StructuredAtomKeywordUnitPositiveStatsSnapshotForTest(c)) && EmptyOldGen(RuleCore.StructuredAtomBodySingleAddTraitSnapshotForTest(c)) && EmptyOldGen(RuleCore.StructuredAtomKeywordUnitEcActionsSnapshotForTest(c)) && EmptyOldGen(RuleCore.StructuredAtomHealFixedSnapshotForTest(c)) && EmptyOldGen(RuleCore.StructuredAtomTacticDamageRowsSnapshotForTest(c)) && EmptyOldGen(RuleCore.StructuredAtomPositiveStatsSnapshotForTest(c)) && EmptyOldGen(RuleCore.StructuredAtomFixedDamageBodySnapshotForTest(c)) && RuleCore.StructuredAtomSummonFixedSnapshotForTest(c, "artifice").Length == 0 && EmptyOldGen(RuleCore.StructuredAtomEcMultiAbilitySnapshotForTest(c, "ecstasy")),
                "data." + id + ".oldLaneSpecificSnapshotsAllEmpty", "v6/v7/v8/v9/v10/v11/v12/v13/v14/v15/v16/v17 empty");
            R.Ok(!RuleCore.StructuredAtomOwnsKeywordForTest(c, "rally") && !RuleCore.StructuredAtomOwnsKeywordForTest(c, "ecstasy") && !RuleCore.StructuredAtomOwnsKeywordForTest(c, "stimulation") && !RuleCore.StructuredAtomOwnsBodySingleAddTraitForTest(c) && !RuleCore.StructuredAtomOwnsKeywordUnitEcActionsForTest(c) && !RuleCore.StructuredAtomOwnsKeywordUnitPositiveStatsForTest(c)
                && !RuleCore.StructuredAtomOwnsFriendlyAddStatsKeywordForTest(c) && !RuleCore.StructuredAtomOwnsUnitAddTraitKeywordForTest(c) && !RuleCore.StructuredAtomOwnsTacticBodyForTest(c) && !RuleCore.StructuredAtomOwnsBuffOnlyTacticForTest(c) && !RuleCore.StructuredAtomOwnsTimedBuffTacticForTest(c) && !RuleCore.StructuredAtomOwnsTacticDamageRowsForTest(c)
                && !RuleCore.StructuredAtomOwnsPositiveStatsTacticForTest(c) && !RuleCore.StructuredAtomOwnsFixedDamageBodyForTest(c) && !RuleCore.StructuredAtomOwnsDamageStunTa90TacticForTest(c) && !RuleCore.StructuredAtomOwnsHealFixedForTest(c) && !RuleCore.StructuredAtomOwnsEcMultiAbilityForTest(c, "ecstasy") && !RuleCore.StructuredAtomOwnsSummonFixedForTest(c, "rally") && !RuleCore.StructuredAtomOwnsSummonFixedForTest(c, "strike") && !RuleCore.StructuredAtomOwnsSummonFixedForTest(c, "codex"),
                "data." + id + ".oldV1toV17AtomPredicatesAllReject", "old atom lanes must not claim v19 card " + Counters());
            R.Ok(!RuleCore.StructuredControlOwnsCardForTest(c) && !RuleCore.StructuredControlOwnsKeywordForTest(c, KeywordTable.Rally) && !RuleCore.StructuredControlClaimsKeywordForTest(c, KeywordTable.Rally, null) && !RuleCore.StructuredRally97OwnsKeywordForTest(c, KeywordTable.Rally),
                "data." + id + ".oldControlAndRally97PredicatesReject.v19DoesNotTouchControlTable", "old owners still disown these two");
            R.Ok(RuleCore.StructuredAtomControlStunSnapshotForTest(null) != null && EmptySnap(RuleCore.StructuredAtomControlStunSnapshotForTest(null)) && !RuleCore.StructuredAtomOwnsControlStunForTest(null), "data.nullCard.rejected", "ok");
        }
        var sg = RuleCore.StructuredAtomControlStunSnapshotForTest(Get(pool, IdG))[0];
        R.Ok(sg.CardId == IdG && sg.Name == "Clamavus" && sg.Lane == Lane && sg.Atom == "Stun" && sg.Keyword == "rally" && sg.TriggerNumber == 0 && sg.CardType == 0 && sg.AbilityIndex == 1 && sg.LogicIndex == 0 && sg.AbilityContext == 0 && sg.Ca == 130 && sg.Ta == 30,
            "data.GSC21.snapshot.header.ab1RallyTrigger0Ca130Ta30", "id=" + sg.CardId + " name=" + sg.Name + " lane=" + sg.Lane + " atom=" + sg.Atom + " kw=" + sg.Keyword + " trig=" + sg.TriggerNumber + " ab/lg=" + sg.AbilityIndex + "/" + sg.LogicIndex + " ca/ta=" + sg.Ca + "/" + sg.Ta);
        R.Ok(sg.EnemyUnits == 1 && sg.FriendlyUnits == 0 && sg.IncludeHero == 1 && sg.IncludeMinions == 1 && sg.IncludeRemnants == 1 && sg.TraitsFilter == 100 && sg.ExcludeTrait == 1 && sg.MaxTargets == 1 && sg.ConditionsFilter == 0 && sg.ExcludeCondition == 0,
            "data.GSC21.snapshot.logicCriteria.enemyHeroMinionsRemnantsNotStunnedFilter", "en=" + sg.EnemyUnits + " hero=" + sg.IncludeHero + " min=" + sg.IncludeMinions + " rem=" + sg.IncludeRemnants + " tr=" + sg.TraitsFilter + " exTr=" + sg.ExcludeTrait + " maxT=" + sg.MaxTargets + " cond=" + sg.ConditionsFilter + "/" + sg.ExcludeCondition);
        R.Ok(sg.DormantBuffType == 0 && sg.DormantTrait == 0 && sg.DormantTraitValue == 0, "data.GSC21.snapshot.noDormantBuff", "bt=" + sg.DormantBuffType + " tr=" + sg.DormantTrait);
        R.Ok(sg.PickTargetsAffected == 10 && sg.PickFriendlyUnits == 0 && sg.PickEnemyUnits == 1 && sg.PickIncludeHero == 1 && sg.PickIncludeMinions == 1 && sg.PickIncludeRemnants == 0, "data.GSC21.snapshot.cardLevelPickCriteria.enemyHeroAndMinionsNoRemnants", "ta=" + sg.PickTargetsAffected + " en=" + sg.PickEnemyUnits + " hero=" + sg.PickIncludeHero + " min=" + sg.PickIncludeMinions + " rem=" + sg.PickIncludeRemnants);
        R.Ok(sg.OwnedLogicCanon == "chosenAbility=130;targetCriteria=enemyUnits=1;excludeTrait=1;includeHero=1;includeMinions=1;includeRemnants=1;maxTargets=1;targetsAffected=30;traitsFilter=100", "data.GSC21.snapshot.ownedLogicCanonExact", sg.OwnedLogicCanon ?? "null");
        var ss = RuleCore.StructuredAtomControlStunSnapshotForTest(Get(pool, IdS))[0];
        R.Ok(ss.CardId == IdS && ss.Name == "Psychomancer" && ss.Lane == Lane && ss.Atom == "Stun" && ss.Keyword == "rally" && ss.TriggerNumber == 0 && ss.CardType == 0 && ss.AbilityIndex == 0 && ss.LogicIndex == 0 && ss.AbilityContext == 0 && ss.Ca == 130 && ss.Ta == 30,
            "data.SAU17.snapshot.header.ab0RallyTrigger0Ca130Ta30", "id=" + ss.CardId + " name=" + ss.Name + " lane=" + ss.Lane + " atom=" + ss.Atom + " kw=" + ss.Keyword + " trig=" + ss.TriggerNumber + " ab/lg=" + ss.AbilityIndex + "/" + ss.LogicIndex + " ca/ta=" + ss.Ca + "/" + ss.Ta);
        R.Ok(ss.EnemyUnits == 1 && ss.FriendlyUnits == 0 && ss.IncludeHero == 0 && ss.IncludeMinions == 1 && ss.IncludeRemnants == 0 && ss.TraitsFilter == 100 && ss.ExcludeTrait == 1 && ss.MaxTargets == 1 && ss.ConditionsFilter == 220 && ss.ExcludeCondition == 1,
            "data.SAU17.snapshot.logicCriteria.enemyMinionsOnlyCond220Ex", "en=" + ss.EnemyUnits + " hero=" + ss.IncludeHero + " min=" + ss.IncludeMinions + " rem=" + ss.IncludeRemnants + " tr=" + ss.TraitsFilter + " exTr=" + ss.ExcludeTrait + " maxT=" + ss.MaxTargets + " cond=" + ss.ConditionsFilter + "/" + ss.ExcludeCondition);
        R.Ok(ss.DormantBuffType == 3 && ss.DormantTrait == 100 && ss.DormantTraitValue == 0, "data.SAU17.snapshot.dormantBuffType3Trait100", "bt=" + ss.DormantBuffType + " tr=" + ss.DormantTrait + " tv=" + ss.DormantTraitValue);
        R.Ok(ss.PickTargetsAffected == 10 && ss.PickFriendlyUnits == 0 && ss.PickEnemyUnits == 1 && ss.PickIncludeHero == 1 && ss.PickIncludeMinions == 1 && ss.PickIncludeRemnants == 0, "data.SAU17.snapshot.cardLevelPickCriteria.enemyHeroAndMinionsNoRemnants", "ta=" + ss.PickTargetsAffected + " en=" + ss.PickEnemyUnits + " hero=" + ss.PickIncludeHero + " min=" + ss.PickIncludeMinions + " rem=" + ss.PickIncludeRemnants);
        R.Ok(ss.OwnedLogicCanon == "buff=buffType=3;trait=100;chosenAbility=130;targetCriteria=conditionsFilter=220;enemyUnits=1;excludeCondition=1;excludeTrait=1;includeMinions=1;maxTargets=1;targetsAffected=30;traitsFilter=100", "data.SAU17.snapshot.ownedLogicCanonExact", ss.OwnedLogicCanon ?? "null");
        // 兄弟行仍归旧 owner：GSC21 ab0 Talent → TalentGrant；SAU17 无 talent
        R.Ok(RuleCore.StructuredTalentGrantOwnsForTest(Get(pool, IdG)) && RuleCore.StructuredTalentGrantOwnsTriggerForTest(Get(pool, IdG), 46) && !RuleCore.StructuredTalentGrantOwnsForTest(Get(pool, IdS)), "data.GSC21.siblingTalentStillOwnedByOldTalentGrant.SAU17none", "talent owner untouched");
        // 全池精确认领集合 = {GSC21, SAU17}
        int laneCount = 0; var laneIds = new List<string>();
        for (int i = 0; i < pool.Count; i++) if (pool[i] != null && RuleCore.StructuredAtomOwnsControlStunForTest(pool[i])) { laneCount++; laneIds.Add(pool[i].Id); }
        laneIds.Sort(StringComparer.Ordinal);
        R.Ok(laneCount == 2 && string.Join(",", laneIds.ToArray()) == IdG + "," + IdS, "data.pool.exactClaimSet.onlyGSC21AndSAU17", "n=" + laneCount + " ids=" + string.Join(",", laneIds.ToArray()));
        // 邻形/旧 owner/未闭合控制行一律不认
        string[] neighbors = { "ASH15", "DA35", "UM21", "ASH13", "DA67", "GOF40", "GOF47", "GOF97", "BL73", "ASH45", "AM42", "GSC28", "EC7", "GOF18", "6e6d14006d8e9514b83a6c99e572081c", "EC21", "SAU28", "SAU34", "GOF61", "UM17", "GOF26", "GOF30", "GOF52", "SOR48", "TAU45", "TL71", "ASH39", "BL50", "EC2", "GSC25", "TL17", "TL11", "GOF65", "GOF78", "GSC17", "GSC75", "EC1", "851f73daf747eb642934a16429b391db", "AM49", "DA58", "SAU56", "SOR74", "SOR51", "36892cd906b0e5e4c9bbbe249db009b8", "24fcaf45556573549b922c06cad3aa2c", "TL37", "SW26", "SW53", "TAU58", "ASH36", "GSC39", "TAU68", "7c45a641ec845994097d185af58715f6", "SAU39", "UM110", "GOF80", "GOF2", "SOR66", "DA51", "ASH82", "TL16", "UM61", "09bcb1b3b8794c4429d82d4b2e68fa1f" };
        int stolen = 0; var stolenIds = new List<string>();
        for (int i = 0; i < neighbors.Length; i++) { var c = Get(pool, neighbors[i]); if (c != null && (RuleCore.StructuredAtomOwnsControlStunForTest(c) || !EmptySnap(RuleCore.StructuredAtomControlStunSnapshotForTest(c)))) { stolen++; stolenIds.Add(neighbors[i]); } }
        R.Ok(stolen == 0, "data.neighborsOldOwnersAndUnclosedControlRows.notClaimedByV19", "stolen=" + string.Join(",", stolenIds.ToArray()));
        // 旧 owner 仍持有自身样本（抽查）
        var ash15 = Get(pool, "ASH15"); var gof97 = Get(pool, "GOF97"); var gof18 = Get(pool, "GOF18"); var sau28 = Get(pool, "SAU28"); var bl73 = Get(pool, "BL73");
        R.Ok(ash15 != null && RuleCore.StructuredControlOwnsKeywordForTest(ash15, KeywordTable.Rally) && !RuleCore.StructuredAtomOwnsControlStunForTest(ash15), "data.old.ASH15.stillOldControlRally", "ASH15 control owner untouched");
        R.Ok(gof97 != null && RuleCore.StructuredRally97OwnsKeywordForTest(gof97, KeywordTable.Rally) && !RuleCore.StructuredAtomOwnsControlStunForTest(gof97), "data.old.GOF97.stillRally97.notV19", "GOF97 untouched");
        R.Ok(gof18 != null && RuleCore.StructuredAtomOwnsHealFixedForTest(gof18) && !RuleCore.StructuredAtomOwnsControlStunForTest(gof18), "data.old.GOF18.stillV15Heal.notV19", "GOF18 untouched");
        R.Ok(sau28 != null && RuleCore.StructuredAtomOwnsSummonFixedForTest(sau28, "artifice") && !RuleCore.StructuredAtomOwnsControlStunForTest(sau28), "data.old.SAU28.stillV17Summon.notV19", "SAU28 untouched");
        R.Ok(bl73 != null && RuleCore.StructuredAtomOwnsDamageStunTa90TacticForTest(bl73) && !RuleCore.StructuredAtomOwnsControlStunForTest(bl73), "data.old.BL73.stillV5DamageStunTa90.notV19", "BL73 untouched");
        R.Ok(ZeroAll(), "data.scan.noCountersNoDriftNoOldPollution", Counters());
    }

    // ==================================================================================================
    //  POS：真手牌自然 PlayCard（两卡 × 敌方部队 / 敌方督军）
    // ==================================================================================================
    static void PosNaturalLegal(OwnerAssertReporter R, List<CardDef> pool, string id, int seed, bool heroTarget)
    {
        ResetAll();
        var ctx = Ctx(pool, seed); var p0 = ctx.Players[0]; var p1 = ctx.Players[1]; var h0 = p0.Warlord;
        var card = Get(pool, id); var enemy = heroTarget ? p1.Warlord : Place(ctx, 1, BoardSlots.Right, 1, Get(pool, "SW5"));
        string tag = "pos." + id + (heroTarget ? ".enemyHero" : ".enemyMinion");
        if (card == null || enemy == null) { R.Ok(false, tag + ".setup", "missing"); return; }
        string chosen0 = Stats(enemy), chosenPhys0 = Phys(enemy), h00 = Stats(h0), h10 = Stats(p1.Warlord); int cost = card.Cost;
        int energy0 = p0.Energy, ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, board0 = BoardCount(ctx, 0); Kit k0 = Now();
        int placed; int code = PlayUnit(ctx, card, enemy, out placed);
        var carrier = placed >= 0 && placed < BoardSpec.Size ? p0.Board[placed] : null;
        R.Ok(code == RuleCodes.OK && placed >= 0 && placed != BoardSpec.WarlordSlot && carrier != null && carrier.Card != null && carrier.Card.Id == id && p0.Energy == energy0 - cost && p0.Hand.Count == 0 && p0.Discard.Count == 0 && BoardCount(ctx, 0) == board0 + 1,
            tag + ".naturalPlayCard.deploysCost" + cost, "code=" + code + " placed=" + placed + " energy=" + energy0 + "→" + p0.Energy + " hand=" + p0.Hand.Count + " discard=" + p0.Discard.Count + " board=" + BoardCount(ctx, 0));
        if (carrier == null) { R.Ok(false, tag + ".carrierMissing", "placed=" + placed); return; }
        R.Ok(carrier.IsAlive && !carrier.IsRemnant && carrier.Attack == 4 && carrier.RangedAttack == 3 && carrier.Armor == 0 && carrier.Health == 5 && carrier.MaxHealth == 5 && TempCount(carrier) == 0 && TraitCount(carrier) == 0 && carrier.Has(KeywordTable.Rally) && !carrier.Has("stun") && carrier.OwnerSeat == 0,
            tag + ".carrier.base4_3_0_5.staticRallyOnly.noStunOnSelf", Stats(carrier));
        R.Ok(enemy.Has("stun") && enemy.IsStunned && StunLayer(enemy) == 1 && !enemy.StunnedAtStartOfTurn && enemy.IsAlive && enemy.OwnerSeat == 1,
            tag + ".chosenStunned.layer1.isStunned.atStartFalse.alive", Stats(enemy));
        R.Ok(Phys(enemy) == chosenPhys0 && enemy.Health == (heroTarget ? 30 : 2) && enemy.MaxHealth == (heroTarget ? 40 : 2) && StunLayer(enemy) == 1 && KwLayer(enemy, "stun") == 1,
            tag + ".chosenOnlyStunKeywordAdded.statsHealthAttackRngArmourTempTraitOtherKeywordsUnchanged", "beforePhys=" + chosenPhys0 + " afterPhys=" + Phys(enemy) + " | before=" + chosen0 + " after=" + Stats(enemy));
        R.Ok(Stats(h0) == h00 && (heroTarget || Stats(p1.Warlord) == h10) && StunnedCount(ctx, 0) == 0 && (heroTarget || StunnedCount(ctx, 1) == 1), tag + ".bystandersUntouched.friendlyWarlordUnchanged.onlyChosenStunned", "h0=" + Stats(h0) + " || enemySideStunned=" + StunnedCount(ctx, 1));
        R.Ok(Delta(k0, Now(), 1, 1, 1, 0) && Runs == 1 && Calls == 1 && Applied == 1 && Declined == 0 && Drift == 0, tag + ".counters.runs1_calls1_applied1_declined0_drift0.oldCountersZero", KitDelta(k0, Now()) + " " + Counters());
        R.Ok(ctx.RandomNumbersIndex == ri0, tag + ".zeroRng", "ri " + ri0 + "→" + ctx.RandomNumbersIndex);
        R.Ok(CountLog(ctx, ev0, "原子引擎[Stun]·" + id + "·rally") >= 3 && LogIdx(ctx, ev0, "v19 点定眩晕结算完成 1 步（fired=1") > 0 && LogIdx(ctx, ev0, "唯一原语 CtlStunOne 返回真：" + enemy.Name) > 0, tag + ".atomLogs.claimedExecutedOnce", "atomLogs=" + CountLog(ctx, ev0, "原子引擎[Stun]·" + id));
        R.Ok(CountLog(ctx, ev0, "RALLY：「Stun an enemy」眩晕了") == 0 && CountLog(ctx, ev0, "按原版 `targetCriteria` 36 格筛") == 0, tag + ".oldTextRouteNotRun.noDoubleExecution", "oldTextLogs=" + CountLog(ctx, ev0, "RALLY：「Stun an enemy」眩晕了") + " old36=" + CountLog(ctx, ev0, "按原版 `targetCriteria` 36 格筛"));
        ResetAll();
    }

    static void PosRepeatReapply(OwnerAssertReporter R, List<CardDef> pool, string id, int seed)
    {
        ResetAll();
        var ctx = Ctx(pool, seed); var p0 = ctx.Players[0]; var card = Get(pool, id); var enemy = Place(ctx, 1, BoardSlots.Right, 1, Get(pool, "SW5"));
        if (card == null || enemy == null) { R.Ok(false, "pos." + id + ".repeat.setup", "missing"); return; }
        string enemy0 = Stats(enemy), enemyPhys0 = Phys(enemy); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; Kit k0 = Now(); int placed1, placed2;
        int c1 = PlayUnit(ctx, card, enemy, out placed1); Kit k1 = Now();
        R.Ok(c1 == RuleCodes.OK && placed1 >= 0 && enemy.Has("stun") && StunLayer(enemy) == 1 && Delta(k0, k1, 1, 1, 1, 0) && p0.Energy == 20 - card.Cost, "pos." + id + ".repeat.firstPlay.stuns.runs1_calls1_applied1", Stats(enemy) + " | " + KitDelta(k0, k1));
        int ev1 = ctx.Events.Count;
        int c2 = PlayUnit(ctx, card, enemy, out placed2); Kit k2 = Now();
        R.Ok(c2 == RuleCodes.OK && placed2 >= 0 && placed2 != placed1 && enemy.Has("stun") && StunLayer(enemy) == 1 && enemy.IsStunned && !enemy.StunnedAtStartOfTurn && Delta(k1, k2, 1, 1, 1, 0) && p0.Energy == 20 - 2 * card.Cost,
            "pos." + id + ".repeat.secondPlayOnAlreadyStunned.noStack.layerStill1.calls1_applied1ReturnsTrue", Stats(enemy) + " | " + KitDelta(k1, k2));
        R.Ok(Delta(k0, k2, 2, 2, 2, 0) && Runs == 2 && Calls == 2 && Applied == 2 && Declined == 0 && Drift == 0 && OldZero(), "pos." + id + ".repeat.cumulative.runs2_calls2_applied2_declined0.oldZero", KitDelta(k0, k2) + " " + Counters());
        R.Ok(Phys(enemy) == enemyPhys0 && StunLayer(enemy) == 1 && TempCount(enemy) == 0 && TraitCount(enemy) == 0, "pos." + id + ".repeat.reattachDidNotStackKeywordOrTempOrTraitRecord", "beforePhys=" + enemyPhys0 + " afterPhys=" + Phys(enemy));
        R.Ok(ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev1, "（已眩晕：不叠层、重播广播）") >= 1 && LogIdx(ctx, ev1, "唯一原语 CtlStunOne 返回真：" + enemy.Name + "（已眩晕") > 0 && CountLog(ctx, ev1, "RALLY：「Stun an enemy」眩晕了") == 0,
            "pos." + id + ".repeat.secondReapplyBroadcastLogged.oldTextNotRun", "reapplyLogs=" + CountLog(ctx, ev1, "（已眩晕：不叠层、重播广播）") + " ctlLogs=" + CountLog(ctx, ev1, "仍返回真并重播广播"));
        ResetAll();
    }

    // ==================================================================================================
    //  EDGE：跨回合到期 / unstunnable / invulnerable / shield / 点选资格不过 / null / 已死 / 将死 / 满场
    // ==================================================================================================
    static void EdgeCrossTurnLifecycle(OwnerAssertReporter R, List<CardDef> pool, string id, int seed)
    {
        ResetAll();
        var ctx = Ctx(pool, seed); var p0 = ctx.Players[0]; var card = Get(pool, id); var enemy = Place(ctx, 1, BoardSlots.Right, 1, Get(pool, "SW5"));
        if (card == null || enemy == null) { R.Ok(false, "edge." + id + ".lifecycle.setup", "missing"); return; }
        string enemy0 = Stats(enemy); int ri0 = ctx.RandomNumbersIndex; int placed;
        int code = PlayUnit(ctx, card, enemy, out placed); Kit k1 = Now();
        R.Ok(code == RuleCodes.OK && enemy.Has("stun") && StunLayer(enemy) == 1 && enemy.IsStunned && !enemy.StunnedAtStartOfTurn && ctx.Active == 0 && ctx.Turn == 0 && Runs == 1 && Applied == 1 && ctx.RandomNumbersIndex == ri0,
            "edge." + id + ".lifecycle.afterPlay.stunnedDuringOwnTurn.atStartNotYetSet", Stats(enemy) + " active=" + ctx.Active + " turn=" + ctx.Turn);
        EndAndPump(ctx);
        R.Ok(ctx.Active == 1 && enemy.Has("stun") && StunLayer(enemy) == 1 && enemy.IsStunned && !enemy.StunnedAtStartOfTurn, "edge." + id + ".lifecycle.afterMyEndTurn.enemyActive1.stillStunned.atStartFalse", "active=" + ctx.Active + " " + Stats(enemy));
        BeginAndPump(ctx);
        R.Ok(ctx.Active == 1 && ctx.Turn == 1 && enemy.Has("stun") && StunLayer(enemy) == 1 && enemy.IsStunned && enemy.StunnedAtStartOfTurn, "edge." + id + ".lifecycle.enemyOwnTurnStart.atStartTrue.stillStunnedNotRemovedYet", "active=" + ctx.Active + " turn=" + ctx.Turn + " " + Stats(enemy));
        EndAndPump(ctx);
        R.Ok(ctx.Active == 0 && !enemy.Has("stun") && StunLayer(enemy) == -1 && !enemy.IsStunned && !enemy.StunnedAtStartOfTurn && enemy.IsAlive && enemy.Health == 2 && TempCount(enemy) == 0 && TraitCount(enemy) == 0,
            "edge." + id + ".lifecycle.enemyOwnTurnEnd.removedByExistingOnTurnEnd.statsRestoredNotPermanent", "active=" + ctx.Active + " " + Stats(enemy));
        BeginAndPump(ctx);
        R.Ok(ctx.Active == 0 && ctx.Turn == 2 && !enemy.Has("stun") && StunLayer(enemy) == -1 && !enemy.IsStunned && !enemy.StunnedAtStartOfTurn && TempCount(enemy) == 0 && TraitCount(enemy) == 0 && Stats(enemy) == enemy0,
            "edge." + id + ".lifecycle.afterFullRound.backToMyTurn2.noStunResidue.statsIdenticalToBefore", "active=" + ctx.Active + " turn=" + ctx.Turn + " " + Stats(enemy));
        Kit k2 = Now();
        R.Ok(k2.Runs - k1.Runs == 0 && k2.Calls - k1.Calls == 0 && k2.Applied - k1.Applied == 0 && k2.Declined - k1.Declined == 0 && k2.Drift - k1.Drift == 0 && Runs == 1 && Calls == 1 && Applied == 1 && Declined == 0 && Drift == 0 && OldExec == 0 && OldStunned == 0 && OldSteps == 0 && OldDeclined == 0 && OldDrift == 0 && OldControlExec == 0 && OldHealCalls == 0 && OldEcCalls == 0 && OldEcMultiCalls == 0 && OldSummonRuns == 0 && OldRally97Exec == 0 && ctx.RandomNumbersIndex == ri0, "edge." + id + ".lifecycle.expiryDoesNotInvokeLaneAgain.noExtraV19OrAtomCountersNoRng", KitDelta(k1, Now()) + " " + Counters());
        // 跨回合里旧 owner 兄弟行照常运转：GSC21 ab0 Talent(46) 在自己下回合开始由旧 TalentGrant 发一次（不计入 v19）；SAU17 无兄弟行
        R.Ok(id == IdG ? OldTalentExec == 1 : OldTalentExec == 0, "edge." + id + ".lifecycle.siblingOldOwnerTalentDeltaOnOwnNextTurnStart", "talentExec=" + OldTalentExec + " (GSC21 expects 1 old-owner TalentGrant; SAU17 none)");
        ResetAll();
    }

    static void EdgeSingleTargetStatus(OwnerAssertReporter R, List<CardDef> pool, string id, int seed, string name, Action<UnitState> prep, bool expectStun, int expRuns, int expCalls, int expApplied, int expDeclined, string what)
    {
        ResetAll();
        var ctx = Ctx(pool, seed); var card = Get(pool, id); var enemy = Place(ctx, 1, BoardSlots.Right, 1, Get(pool, "SW5"));
        if (card == null || enemy == null) { R.Ok(false, "edge." + id + "." + name + ".setup", "missing"); return; }
        if (prep != null) prep(enemy);
        string before = Stats(enemy), beforePhys = Phys(enemy); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; Kit k0 = Now(); int placed;
        int code = PlayUnit(ctx, card, enemy, out placed); Kit k1 = Now();
        bool stunned = enemy.Has("stun");
        R.Ok(code == RuleCodes.OK && placed >= 0 && stunned == expectStun && Delta(k0, k1, expRuns, expCalls, expApplied, expDeclined), "edge." + id + "." + name + ".outcome", what + " | code=" + code + " placed=" + placed + " " + Stats(enemy) + " | " + KitDelta(k0, k1));
        R.Ok(enemy.IsAlive && enemy.Health == 2 && enemy.MaxHealth == 2 && enemy.Attack == 2 && enemy.RangedAttack == 0 && enemy.Armor == 0 && TempCount(enemy) == 0 && TraitCount(enemy) == 0 && Phys(enemy) == beforePhys && ctx.RandomNumbersIndex == ri0,
            "edge." + id + "." + name + ".noDamageNoStatChange.noTempNoTraitRecord.otherKeywordsPreserved.zeroRng", "beforePhys=" + beforePhys + " afterPhys=" + Phys(enemy) + " | before=" + before + " after=" + Stats(enemy) + " rng " + ri0 + "→" + ctx.RandomNumbersIndex);
        R.Ok(CountLog(ctx, ev0, "RALLY：「Stun an enemy」眩晕了") == 0, "edge." + id + "." + name + ".oldTextRouteNotRun", "oldText=" + CountLog(ctx, ev0, "RALLY：「Stun an enemy」眩晕了"));
        ResetAll();
    }

    static void EdgeIneligiblePick(OwnerAssertReporter R, List<CardDef> pool, string id, int seed, string name)
    {
        ResetAll();
        var ctx = Ctx(pool, seed); var p0 = ctx.Players[0]; var card = Get(pool, id); UnitState chosen;
        if (name == "friendlyMinion") chosen = Place(ctx, 0, BoardSlots.Left, 2, Get(pool, "AM12"));
        else if (name == "friendlyHero") chosen = p0.Warlord;
        else if (name == "enemyRemnant") { chosen = Place(ctx, 1, BoardSlots.Right, 1, Get(pool, "SW5")); if (chosen != null) chosen.IsRemnant = true; }
        else if (name == "enemyWard") { chosen = Place(ctx, 1, BoardSlots.Right, 1, Get(pool, "SW5")); if (chosen != null) chosen.AddKeyword(ConditionEval.Ward, 1); }
        else if (name == "enemyWardWb") { chosen = Place(ctx, 1, BoardSlots.Right, 1, Get(pool, "SW5")); if (chosen != null) chosen.AddKeyword(ConditionEval.WardWb, 1); }
        else { chosen = Place(ctx, 1, BoardSlots.Right, 1, Get(pool, "SW5")); if (chosen != null) chosen.AddKeyword(KeywordTable.Stealth, 1); }
        string tag = "edge." + id + ".pickRejected." + name;
        if (card == null || chosen == null) { R.Ok(false, tag + ".setup", "missing"); return; }
        string chosen0 = Stats(chosen); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; Kit k0 = Now(); int placed;
        int code = PlayUnit(ctx, card, chosen, out placed); Kit k1 = Now();
        R.Ok(code == RuleCodes.OK && placed >= 0 && p0.Board[placed] != null && p0.Board[placed].Card.Id == id && !chosen.Has("stun") && !chosen.IsStunned && StunLayer(chosen) == -1 && Stats(chosen) == chosen0 && Delta(k0, k1, 1, 0, 0, 1),
            tag + ".claimedThenDeclinedNoCtlStunOneCall.targetUnchanged", "code=" + code + " placed=" + placed + " " + KitDelta(k0, k1) + " | chosen=" + Stats(chosen));
        R.Ok(ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "点选资格不过") >= 1 && CountLog(ctx, ev0, "原子引擎[Stun]·" + id + "·rally：`chosenAbility 130`") == 0 && CountLog(ctx, ev0, "RALLY：「Stun an enemy」眩晕了") == 0,
            tag + ".zeroRng.loggedIneligible.noPrimitiveNoOldText", "ineligibleLogs=" + CountLog(ctx, ev0, "点选资格不过") + " ctlLogs=" + CountLog(ctx, ev0, "`chosenAbility 130`") + " oldText=" + CountLog(ctx, ev0, "RALLY：「Stun an enemy」眩晕了"));
        ResetAll();
    }

    static void EdgeNullDeadDying(OwnerAssertReporter R, List<CardDef> pool, string id, int seed, string mode)
    {
        ResetAll();
        var ctx = Ctx(pool, seed); var card = Get(pool, id); UnitState chosen = null;
        string tag = "edge." + id + "." + mode;
        if (mode == "deadRemoved")
        {
            chosen = Place(ctx, 1, BoardSlots.Right, 1, Get(pool, "SW5"));
            if (chosen == null) { R.Ok(false, tag + ".setup", "missing"); return; }
            RuleCore.HurtWithSourceForTest(ctx, chosen, 9, "B514_KILL");
            if (chosen.IsAlive || ctx.Players[1].Board[BoardSlots.SlotOf(BoardSlots.Right, 1)] == chosen) { R.Ok(false, tag + ".killSetup", Stats(chosen)); return; }
        }
        else if (mode == "pendingDying")
        {
            chosen = Place(ctx, 1, BoardSlots.Right, 1, Get(pool, "SW5"));
            if (chosen == null) { R.Ok(false, tag + ".setup", "missing"); return; }
            ctx.AddPendingDeath(1, BoardSlots.SlotOf(BoardSlots.Right, 1), 0);
            if (!ctx.IsPendingDeath(chosen) || chosen.CardStateOf(ctx) != CardStateOptions.waitingToDie) { R.Ok(false, tag + ".pendingSetup", "state=" + chosen.CardStateOf(ctx)); return; }
        }
        if (card == null) { R.Ok(false, tag + ".cardMissing", "missing"); return; }
        string chosen0 = chosen != null ? Stats(chosen) : "null"; int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; Kit k0 = Now(); int placed;
        int code = PlayUnit(ctx, card, chosen, out placed); Kit k1 = Now();
        bool noStun = chosen == null || (!chosen.Has("stun") && StunLayer(chosen) == -1);
        R.Ok(code == RuleCodes.OK && placed >= 0 && noStun && (chosen == null || Stats(chosen) == chosen0) && Delta(k0, k1, 1, 0, 0, 1),
            tag + ".claimedFired0.runs1_calls0_applied0_declined1.noStun", "code=" + code + " placed=" + placed + " " + KitDelta(k0, k1) + " | chosen=" + (chosen != null ? Stats(chosen) : "null"));
        R.Ok(ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "RALLY：「Stun an enemy」眩晕了") == 0 && CountLog(ctx, ev0, "v19 点定眩晕结算完成 1 步（fired=0") >= 1, tag + ".zeroRng.oldTextNotRun.atomSummaryFired0", "oldText=" + CountLog(ctx, ev0, "RALLY：「Stun an enemy」眩晕了"));
        ResetAll();
    }

    static void EdgeBoardFull(OwnerAssertReporter R, List<CardDef> pool, string id, int seed)
    {
        // 敌方满场（8 个非督军槽全占 + 督军）：仍可点选其中一个敌方部队并正常眩晕；其余 7 个友敌不误晕
        ResetAll();
        { var ctx = Ctx(pool, seed); var p1 = ctx.Players[1]; var card = Get(pool, id); UnitState chosen = null; int n = 0;
          for (int s = 0; s < BoardSpec.Size; s++) { if (s == BoardSpec.WarlordSlot || p1.Board[s] != null) continue; var u = new UnitState(ctx.NewInstance(Get(pool, "SW5")), false) { Exhausted = false }; u.DeployedTurn = ctx.Turn; u.PlayOrder = ctx.TakePlayOrder(); u.SetOwnerSeat(1); p1.Board[s] = u; n++; if (chosen == null) chosen = u; }
          if (card == null || chosen == null || n != BoardSpec.Size - 1) { R.Ok(false, "edge." + id + ".enemyBoardFull.setup", "n=" + n); return; }
          int ri0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int placed; int code = PlayUnit(ctx, card, chosen, out placed); Kit k1 = Now();
          R.Ok(code == RuleCodes.OK && placed >= 0 && BoardCount(ctx, 1) == BoardSpec.Size && n == 8 && chosen.Has("stun") && StunLayer(chosen) == 1 && StunnedCount(ctx, 1) == 1 && Delta(k0, k1, 1, 1, 1, 0) && ctx.RandomNumbersIndex == ri0,
              "edge." + id + ".enemyBoardFull8.enemySideFull.onlyChosenStunned.runs1_calls1_applied1", "n=" + n + " p1Board=" + BoardCount(ctx, 1) + " enemyStunned=" + StunnedCount(ctx, 1) + " " + Stats(chosen) + " " + KitDelta(k0, k1)); }
        ResetAll();
        // 己方满场（8 个非督军槽全占）：真 PlayCard 无空格拒落（code≠OK / placed=-1），本 lane 零计数零状态零 RNG
        { var ctx = Ctx(pool, seed + 1); var p0 = ctx.Players[0]; var card = Get(pool, id); var enemy = Place(ctx, 1, BoardSlots.Right, 1, Get(pool, "SW5")); int n = 0;
          for (int s = 0; s < BoardSpec.Size; s++) { if (s == BoardSpec.WarlordSlot || p0.Board[s] != null) continue; var u = new UnitState(ctx.NewInstance(Pad(0, 100 + s)), false); u.SetOwnerSeat(0); p0.Board[s] = u; n++; }
          if (card == null || enemy == null || n != BoardSpec.Size - 1) { R.Ok(false, "edge." + id + ".ownBoardFull.setup", "n=" + n); return; }
          int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; Kit k0 = Now();
          p0.Hand.Add(ctx.NewInstance(card)); int hi = p0.Hand.Count - 1; int placed = -7;
          int code = RuleCore.PlayCard(ctx, 0, hi, -1, out placed, enemy); RuleCore.PumpActionQueues(ctx); Kit k1 = Now();
          R.Ok(code != RuleCodes.OK && placed < 0 && !enemy.Has("stun") && Delta(k0, k1, 0, 0, 0, 0) && ZeroOwn() && OldZero() && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[") == 0 && p0.Energy == 20,
              "edge." + id + ".ownBoardFull8.playRejectedByEngine.noAtomRun.zeroCountersZeroStateZeroRng", "n=" + n + " code=" + code + " placed=" + placed + " enemyStun=" + enemy.Has("stun") + " " + Counters()); }
        ResetAll();
    }

    static void PosOldOwnerUntouched(OwnerAssertReporter R, List<CardDef> pool, int seed)
    {
        // 旧 Control owner 的 rally 行（ASH15）仍由旧路结算：ControlExecutions +1、本 lane 全 0、旧 Atom kit 全 0
        ResetAll();
        var ctx = Ctx(pool, seed); var p0 = ctx.Players[0]; var ashy = Get(pool, "ASH15"); var enemy = Place(ctx, 1, BoardSlots.Right, 1, Get(pool, "SW5"));
        if (ashy == null || enemy == null) { R.Ok(false, "pos.old.ASH15.setup", "missing"); return; }
        int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; int placed; int code = PlayUnit(ctx, ashy, enemy, out placed);
        R.Ok(code == RuleCodes.OK && placed >= 0 && enemy.Has("stun") && StunLayer(enemy) == 1 && OldControlExec == 1 && ZeroOwn() && OldExec == 0 && OldStunned == 0 && OldDrift == 0 && ctx.RandomNumbersIndex == ri0,
            "pos.old.ASH15.controlOwnerStillClaimsItsRallyRow.controlDelta1.v19Zero.drift0", "code=" + code + " placed=" + placed + " ctl=" + OldControlExec + " " + Counters());
        R.Ok(CountLog(ctx, ev0, "原子引擎[") == 0, "pos.old.ASH15.noV19AtomLog", "atomLogs=" + CountLog(ctx, ev0, "原子引擎["));
        ResetAll();
    }

    // ==================================================================================================
    //  NEG：错入口/错词、truth 漂移矩阵、运行期投影漂移矩阵、还原后再认领、真 PlayCard 回落旧路
    // ==================================================================================================
    static void NegDirectEntrances(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetAll();
        var ctx = Ctx(pool, SeedBase + 90); var cg = Place(ctx, 0, BoardSlots.Left, 0, Get(pool, IdG)); var cs = Place(ctx, 0, BoardSlots.Right, 0, Get(pool, IdS)); var dummy = Place(ctx, 0, BoardSlots.Left, 1, Prey("B514_DUMMY", 3)); var enemy = Place(ctx, 1, BoardSlots.Right, 1, Get(pool, "SW5"));
        var cardG = Get(pool, IdG); var cardS = Get(pool, IdS);
        if (cg == null || cs == null || dummy == null || enemy == null || cardG == null || cardS == null) { R.Ok(false, "neg.entrances.setup", "missing"); return; }
        string before = Stats(cg) + " || " + Stats(cs) + " || " + Stats(dummy) + " || " + Stats(enemy); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count;
        string[] wrong = { "strike", "codex", "artifice", "regiment", "ambush", "ecstasy", "stimulation", "cruelty", "mob", "penitence", "teleport", "rage", "slay", "" };
        bool any = false; int fired;
        for (int i = 0; i < wrong.Length; i++)
        {
            fired = -7; if (DirectKeyword(ctx, cg, wrong[i], enemy, out fired)) any = true; R.Ok(fired == 0 || fired == -1, "neg.GSC21.wrongKeyword." + (wrong[i] == "" ? "empty" : wrong[i]) + ".notClaimedNoFired", "kw=" + wrong[i] + " fired=" + fired);
            fired = -7; if (DirectKeyword(ctx, cs, wrong[i], enemy, out fired)) any = true; R.Ok(fired == 0 || fired == -1, "neg.SAU17.wrongKeyword." + (wrong[i] == "" ? "empty" : wrong[i]) + ".notClaimedNoFired", "kw=" + wrong[i] + " fired=" + fired);
        }
        fired = -7; if (DirectKeyword(ctx, cg, null, enemy, out fired)) any = true; R.Ok(fired == 0 || fired == -1, "neg.GSC21.nullKeyword.notClaimed", "fired=" + fired);
        fired = -7; if (DirectKeyword(ctx, cs, null, enemy, out fired)) any = true; R.Ok(fired == 0 || fired == -1, "neg.SAU17.nullKeyword.notClaimed", "fired=" + fired);
        fired = -7; if (DirectKeyword(ctx, dummy, "rally", enemy, out fired)) any = true; R.Ok(fired == 0 || fired == -1, "neg.plainDummy.ownRally.notClaimedNoOldAtom", "fired=" + fired);
        fired = -7; if (DirectKeyword(ctx, null, "rally", enemy, out fired)) any = true; R.Ok(fired == 0 || fired == -1, "neg.nullCarrier.notClaimed", "fired=" + fired);
        fired = -7; bool tg = DirectTactic(ctx, 0, cardG, enemy, out fired); R.Ok(!tg && fired == 0, "neg.tacticEntryRejectsUnitGSC21", "claimed=" + tg + " fired=" + fired);
        fired = -7; bool ts = DirectTactic(ctx, 0, cardS, enemy, out fired); R.Ok(!ts && fired == 0, "neg.tacticEntryRejectsUnitSAU17", "claimed=" + ts + " fired=" + fired);
        R.Ok(!any && ZeroAll() && Stats(cg) + " || " + Stats(cs) + " || " + Stats(dummy) + " || " + Stats(enemy) == before && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[") == 0 && !enemy.Has("stun"),
            "neg.wrongEntrances.all.notClaimed.zeroCountsZeroDriftZeroStateZeroRngZeroLogs", "anyWrong=" + any + " " + Counters());
        // sanity：负例之后正确入口仍只执行一次
        fired = -7; bool ok = DirectKeyword(ctx, cg, "rally", enemy, out fired);
        R.Ok(ok && fired == 1 && Runs == 1 && Calls == 1 && Applied == 1 && Declined == 0 && Drift == 0 && OldZero() && enemy.Has("stun") && StunLayer(enemy) == 1, "neg.sanity.afterNegativesDirectCorrectKeywordClaimsExactlyOnce", "claimed=" + ok + " fired=" + fired + " " + Counters());
        ResetAll();
    }

    delegate Action TruthMut(CardAbilitiesTruth.CardDto tc);
    static void TruthDriftCase(OwnerAssertReporter R, List<CardDef> pool, string name, string id, TruthMut mutate)
    {
        ResetAll(); var card = Get(pool, id); var tc = CardAbilitiesTruth.Find(id);
        bool before = RuleCore.StructuredAtomOwnsControlStunForTest(card);
        Action undo = null; bool claimed = false; int snapLen = -1; string err = null;
        try { undo = mutate(tc); if (undo == null) throw new InvalidOperationException("mutate returned null undo"); claimed = RuleCore.StructuredAtomOwnsControlStunForTest(card); snapLen = RuleCore.StructuredAtomControlStunSnapshotForTest(card).Length; }
        catch (Exception e) { err = e.GetType().Name + ": " + e.Message; }
        finally { if (undo != null) try { undo(); } catch (Exception e2) { err = (err ?? "") + " restore:" + e2.Message; } }
        bool restored = RuleCore.StructuredAtomOwnsControlStunForTest(card);
        R.Ok(err == null && before && !claimed && snapLen == 0 && restored && ZeroAll(), "neg.truthDrift." + name + ".silentRejectZeroCountersZeroDrift.restoredClaimsAgain",
            "err=" + (err ?? "-") + " before=" + before + " claimed=" + claimed + " snap=" + snapLen + " restored=" + restored + " " + Counters());
        ResetAll();
    }
    static void NegTruthDrift(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetAll();
        foreach (var id in new[] { IdG, IdS })
        {
            var card = Get(pool, id);
            var bad = OwnerDriftMatrix.Run(id, delegate { return RuleCore.StructuredAtomOwnsControlStunForTest(card); }, delegate(string path) { ResetAll(); });
            R.Ok(bad.Count == 0 && ZeroAll(), "neg.truthMatrix." + id + ".allAbilityTreeLeavesRejectedSilently.zeroDrift", "bad=" + OwnerDriftMatrix.Join(bad, 8) + " " + Counters());
        }
        ResetAll();
        // 矩阵不覆盖的卡级字段/数组元素与关键语义格：手工逐例（突变→静默 false→还原→再认领）
        TruthDriftCase(R, pool, "GSC21.summon.unitsToSummon0Changed", IdG, delegate(CardAbilitiesTruth.CardDto tc) { var arr = tc.abilities[0].logic[0].summon.unitsToSummon; var old = arr[0]; arr[0] = "X"; return delegate { arr[0] = old; }; });
        TruthDriftCase(R, pool, "GSC21.summon.unitsToSummonEmptied", IdG, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[0]; var old = lg.summon.unitsToSummon; lg.summon.unitsToSummon = new string[0]; return delegate { lg.summon.unitsToSummon = old; }; });
        TruthDriftCase(R, pool, "GSC21.targeted1to0", IdG, delegate(CardAbilitiesTruth.CardDto tc) { var old = tc.targeted; tc.targeted = 0; return delegate { tc.targeted = old; }; });
        TruthDriftCase(R, pool, "GSC21.cardType0to20", IdG, delegate(CardAbilitiesTruth.CardDto tc) { var old = tc.cardType; tc.cardType = 20; return delegate { tc.cardType = old; }; });
        TruthDriftCase(R, pool, "GSC21.hasActiveAbility0to1", IdG, delegate(CardAbilitiesTruth.CardDto tc) { var old = tc.hasActiveAbility; tc.hasActiveAbility = 1; return delegate { tc.hasActiveAbility = old; }; });
        TruthDriftCase(R, pool, "GSC21.hasAlternativeAbility0to1", IdG, delegate(CardAbilitiesTruth.CardDto tc) { var old = tc.hasAlternativeAbility; tc.hasAlternativeAbility = 1; return delegate { tc.hasAlternativeAbility = old; }; });
        TruthDriftCase(R, pool, "GSC21.talentTrigger46to45", IdG, delegate(CardAbilitiesTruth.CardDto tc) { var old = tc.abilities[0].trigger; tc.abilities[0].trigger = 45; return delegate { tc.abilities[0].trigger = old; }; });
        TruthDriftCase(R, pool, "GSC21.talentChosenAbility100to101", IdG, delegate(CardAbilitiesTruth.CardDto tc) { var old = tc.abilities[0].logic[0].chosenAbility; tc.abilities[0].logic[0].chosenAbility = 101; return delegate { tc.abilities[0].logic[0].chosenAbility = old; }; });
        TruthDriftCase(R, pool, "GSC21.rallyTrigger0to1", IdG, delegate(CardAbilitiesTruth.CardDto tc) { var old = tc.abilities[1].trigger; tc.abilities[1].trigger = 1; return delegate { tc.abilities[1].trigger = old; }; });
        TruthDriftCase(R, pool, "GSC21.rallyChosenAbility130to110", IdG, delegate(CardAbilitiesTruth.CardDto tc) { var old = tc.abilities[1].logic[0].chosenAbility; tc.abilities[1].logic[0].chosenAbility = 110; return delegate { tc.abilities[1].logic[0].chosenAbility = old; }; });
        TruthDriftCase(R, pool, "GSC21.crit.enemyUnits1to0", IdG, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[1].logic[0].targetCriteria; var old = c.enemyUnits; c.enemyUnits = 0; return delegate { c.enemyUnits = old; }; });
        TruthDriftCase(R, pool, "GSC21.crit.includeHero1to0", IdG, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[1].logic[0].targetCriteria; var old = c.includeHero; c.includeHero = 0; return delegate { c.includeHero = old; }; });
        TruthDriftCase(R, pool, "GSC21.crit.includeMinions1to0", IdG, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[1].logic[0].targetCriteria; var old = c.includeMinions; c.includeMinions = 0; return delegate { c.includeMinions = old; }; });
        TruthDriftCase(R, pool, "GSC21.crit.includeRemnants1to0", IdG, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[1].logic[0].targetCriteria; var old = c.includeRemnants; c.includeRemnants = 0; return delegate { c.includeRemnants = old; }; });
        TruthDriftCase(R, pool, "GSC21.crit.traitsFilter100to0", IdG, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[1].logic[0].targetCriteria; var old = c.traitsFilter; c.traitsFilter = 0; return delegate { c.traitsFilter = old; }; });
        TruthDriftCase(R, pool, "GSC21.crit.excludeTrait1to0", IdG, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[1].logic[0].targetCriteria; var old = c.excludeTrait; c.excludeTrait = 0; return delegate { c.excludeTrait = old; }; });
        TruthDriftCase(R, pool, "GSC21.crit.maxTargets1to0", IdG, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[1].logic[0].targetCriteria; var old = c.maxTargets; c.maxTargets = 0; return delegate { c.maxTargets = old; }; });
        TruthDriftCase(R, pool, "GSC21.crit.targetsAffected30to10", IdG, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[1].logic[0].targetCriteria; var old = c.targetsAffected; c.targetsAffected = 10; return delegate { c.targetsAffected = old; }; });
        TruthDriftCase(R, pool, "GSC21.crit.conditionsFilter0to220", IdG, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[1].logic[0].targetCriteria; var old = c.conditionsFilter; c.conditionsFilter = 220; return delegate { c.conditionsFilter = old; }; });
        TruthDriftCase(R, pool, "GSC21.buff.injectedBt1", IdG, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[1].logic[0]; var old = lg.buff; lg.buff = new CardAbilitiesTruth.BuffDto { buffType = 1, meleeAttackChange = 2 }; return delegate { lg.buff = old; }; });
        TruthDriftCase(R, pool, "SAU17.targeted1to0", IdS, delegate(CardAbilitiesTruth.CardDto tc) { var old = tc.targeted; tc.targeted = 0; return delegate { tc.targeted = old; }; });
        TruthDriftCase(R, pool, "SAU17.cardType0to20", IdS, delegate(CardAbilitiesTruth.CardDto tc) { var old = tc.cardType; tc.cardType = 20; return delegate { tc.cardType = old; }; });
        TruthDriftCase(R, pool, "SAU17.hasActiveAbility0to1", IdS, delegate(CardAbilitiesTruth.CardDto tc) { var old = tc.hasActiveAbility; tc.hasActiveAbility = 1; return delegate { tc.hasActiveAbility = old; }; });
        TruthDriftCase(R, pool, "SAU17.hasAlternativeAbility0to1", IdS, delegate(CardAbilitiesTruth.CardDto tc) { var old = tc.hasAlternativeAbility; tc.hasAlternativeAbility = 1; return delegate { tc.hasAlternativeAbility = old; }; });
        TruthDriftCase(R, pool, "SAU17.trigger0to1", IdS, delegate(CardAbilitiesTruth.CardDto tc) { var old = tc.abilities[0].trigger; tc.abilities[0].trigger = 1; return delegate { tc.abilities[0].trigger = old; }; });
        TruthDriftCase(R, pool, "SAU17.triggerValue0to1", IdS, delegate(CardAbilitiesTruth.CardDto tc) { var old = tc.abilities[0].triggerValue; tc.abilities[0].triggerValue = 1; return delegate { tc.abilities[0].triggerValue = old; }; });
        TruthDriftCase(R, pool, "SAU17.priority0to1", IdS, delegate(CardAbilitiesTruth.CardDto tc) { var old = tc.abilities[0].priority; tc.abilities[0].priority = 1; return delegate { tc.abilities[0].priority = old; }; });
        TruthDriftCase(R, pool, "SAU17.abilityContext0to40", IdS, delegate(CardAbilitiesTruth.CardDto tc) { var old = tc.abilities[0].abilityContext; tc.abilities[0].abilityContext = 40; return delegate { tc.abilities[0].abilityContext = old; }; });
        TruthDriftCase(R, pool, "SAU17.randomAbilityChoice0to1", IdS, delegate(CardAbilitiesTruth.CardDto tc) { var old = tc.abilities[0].randomAbilityChoice; tc.abilities[0].randomAbilityChoice = 1; return delegate { tc.abilities[0].randomAbilityChoice = old; }; });
        TruthDriftCase(R, pool, "SAU17.chosenAbility130to110", IdS, delegate(CardAbilitiesTruth.CardDto tc) { var old = tc.abilities[0].logic[0].chosenAbility; tc.abilities[0].logic[0].chosenAbility = 110; return delegate { tc.abilities[0].logic[0].chosenAbility = old; }; });
        TruthDriftCase(R, pool, "SAU17.buff.buffType3to1", IdS, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[0].buff; var old = b.buffType; b.buffType = 1; return delegate { b.buffType = old; }; });
        TruthDriftCase(R, pool, "SAU17.buff.trait100to101", IdS, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[0].buff; var old = b.trait; b.trait = 101; return delegate { b.trait = old; }; });
        TruthDriftCase(R, pool, "SAU17.buff.traitValue0to1", IdS, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[0].buff; var old = b.traitValue; b.traitValue = 1; return delegate { b.traitValue = old; }; });
        TruthDriftCase(R, pool, "SAU17.buff.untilEndOfTurn0to1", IdS, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[0].buff; var old = b.untilEndOfTurn; b.untilEndOfTurn = 1; return delegate { b.untilEndOfTurn = old; }; });
        TruthDriftCase(R, pool, "SAU17.buff.meleeAttackChange0to1", IdS, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[0].buff; var old = b.meleeAttackChange; b.meleeAttackChange = 1; return delegate { b.meleeAttackChange = old; }; });
        TruthDriftCase(R, pool, "SAU17.crit.friendlyUnits0to1", IdS, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[0].targetCriteria; var old = c.friendlyUnits; c.friendlyUnits = 1; return delegate { c.friendlyUnits = old; }; });
        TruthDriftCase(R, pool, "SAU17.crit.enemyUnits1to0", IdS, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[0].targetCriteria; var old = c.enemyUnits; c.enemyUnits = 0; return delegate { c.enemyUnits = old; }; });
        TruthDriftCase(R, pool, "SAU17.crit.includeHero0to1", IdS, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[0].targetCriteria; var old = c.includeHero; c.includeHero = 1; return delegate { c.includeHero = old; }; });
        TruthDriftCase(R, pool, "SAU17.crit.includeMinions1to0", IdS, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[0].targetCriteria; var old = c.includeMinions; c.includeMinions = 0; return delegate { c.includeMinions = old; }; });
        TruthDriftCase(R, pool, "SAU17.crit.includeRemnants0to1", IdS, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[0].targetCriteria; var old = c.includeRemnants; c.includeRemnants = 1; return delegate { c.includeRemnants = old; }; });
        TruthDriftCase(R, pool, "SAU17.crit.traitsFilter100to0", IdS, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[0].targetCriteria; var old = c.traitsFilter; c.traitsFilter = 0; return delegate { c.traitsFilter = old; }; });
        TruthDriftCase(R, pool, "SAU17.crit.excludeTrait1to0", IdS, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[0].targetCriteria; var old = c.excludeTrait; c.excludeTrait = 0; return delegate { c.excludeTrait = old; }; });
        TruthDriftCase(R, pool, "SAU17.crit.conditionsFilter220to0", IdS, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[0].targetCriteria; var old = c.conditionsFilter; c.conditionsFilter = 0; return delegate { c.conditionsFilter = old; }; });
        TruthDriftCase(R, pool, "SAU17.crit.excludeCondition1to0", IdS, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[0].targetCriteria; var old = c.excludeCondition; c.excludeCondition = 0; return delegate { c.excludeCondition = old; }; });
        TruthDriftCase(R, pool, "SAU17.crit.maxTargets1to0", IdS, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[0].targetCriteria; var old = c.maxTargets; c.maxTargets = 0; return delegate { c.maxTargets = old; }; });
        TruthDriftCase(R, pool, "SAU17.crit.targetSelectMethod0to1", IdS, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[0].targetCriteria; var old = c.targetSelectMethod; c.targetSelectMethod = 1; return delegate { c.targetSelectMethod = old; }; });
        TruthDriftCase(R, pool, "SAU17.crit.targetsAffected30to10", IdS, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[0].targetCriteria; var old = c.targetsAffected; c.targetsAffected = 10; return delegate { c.targetsAffected = old; }; });
        TruthDriftCase(R, pool, "SAU17.logic.playersAffected0to10", IdS, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[0]; var old = lg.playersAffected; lg.playersAffected = 10; return delegate { lg.playersAffected = old; }; });
        TruthDriftCase(R, pool, "SAU17.logic.furtherMultiplier0to1", IdS, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[0]; var old = lg.furtherMultiplier; lg.furtherMultiplier = 1; return delegate { lg.furtherMultiplier = old; }; });
        TruthDriftCase(R, pool, "SAU17.logic.chanceOfHappening0to50", IdS, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[0]; var old = lg.chanceOfHappening; lg.chanceOfHappening = 50; return delegate { lg.chanceOfHappening = old; }; });
        TruthDriftCase(R, pool, "SAU17.logic.checkIfCasterInPlay0to1", IdS, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[0]; var old = lg.checkIfCasterInPlay; lg.checkIfCasterInPlay = 1; return delegate { lg.checkIfCasterInPlay = old; }; });
        ResetAll();
    }

    delegate Action RuntimeMut(CardDef c);
    static readonly FieldInfo AbilityBuffsField = typeof(CardDatabase).GetField("_abilityBuffsById", BindingFlags.NonPublic | BindingFlags.Static);
    static readonly FieldInfo ConditionsField = typeof(CardDef).GetField("_conditions", BindingFlags.NonPublic | BindingFlags.Instance);
    static readonly FieldInfo HealsField = typeof(CardDef).GetField("_abilityHeals", BindingFlags.NonPublic | BindingFlags.Instance);
    static readonly FieldInfo ManasField = typeof(CardDef).GetField("_abilityManaBuffs", BindingFlags.NonPublic | BindingFlags.Instance);
    static RuntimeMut RM_Targeted(int v) { return c => { var pi = typeof(CardDef).GetProperty("Targeted"); var set = pi.GetSetMethod(true); int old = c.Targeted; set.Invoke(c, new object[] { v }); return () => set.Invoke(c, new object[] { old }); }; }
    static RuntimeMut RM_Index(int i, string field, int v) { return c => { var r = c.TriggerAbilityIndices[i]; var fi = typeof(CardDef.TriggerAbilityIndexSpec).GetField(field); int old = (int)fi.GetValue(r); fi.SetValue(r, v); return () => fi.SetValue(r, old); }; }
    static RuntimeMut RM_Crit(int ab, int lg, string field, int v) { return c => { var s = c.AbilityTargetCriteriaAt(ab, lg); if (s == null) throw new InvalidOperationException("criteria row missing " + ab + "/" + lg); var fi = typeof(CardDef.CountSetSpec).GetField(field); int old = (int)fi.GetValue(s); fi.SetValue(s, v); return () => fi.SetValue(s, old); }; }
    static RuntimeMut RM_Pick(string field, int v) { return c => { var s = c.CardTargetCriteria; if (s == null) throw new InvalidOperationException("cardTargetCriteria missing"); var fi = typeof(CardDef.CountSetSpec).GetField(field); int old = (int)fi.GetValue(s); fi.SetValue(s, v); return () => fi.SetValue(s, old); }; }
    static RuntimeMut RM_Dmg(int ab, int lg, string field, int v) { return c => { var d = c.AbilityDamageAt(ab, lg); if (d == null) throw new InvalidOperationException("damage row missing " + ab + "/" + lg); var fi = typeof(CardDef.AbilityDamageSpec).GetField(field); int old = (int)fi.GetValue(d); fi.SetValue(d, v); return () => fi.SetValue(d, old); }; }
    static RuntimeMut RM_HealReplace(CardDef.AbilityHealSpec[] rows) { return c => { var old = (CardDef.AbilityHealSpec[])HealsField.GetValue(c); HealsField.SetValue(c, rows); return () => HealsField.SetValue(c, old); }; }
    static RuntimeMut RM_ManaInject(int ab, int lg) { return c => { var old = (CardDef.AbilityManaBuffSpec[])ManasField.GetValue(c); ManasField.SetValue(c, new[] { new CardDef.AbilityManaBuffSpec { Ab = ab, Lg = lg, ManaAmount = 1, FriendlyPlayer = 1 } }); return () => ManasField.SetValue(c, old); }; }
    static RuntimeMut RM_CondAdd(CardDef.ConditionSpec row) { return c => { if (ConditionsField == null) throw new InvalidOperationException("_conditions not found"); var list = (List<CardDef.ConditionSpec>)ConditionsField.GetValue(c); list.Add(row); return () => list.RemoveAt(list.Count - 1); }; }
    static RuntimeMut RM_CondClear() { return c => { var list = (List<CardDef.ConditionSpec>)ConditionsField.GetValue(c); if (list.Count == 0) throw new InvalidOperationException("conditions fixture expected non-empty"); var old = list.ToArray(); list.Clear(); return () => { list.Clear(); list.AddRange(old); }; }; }
    static RuntimeMut RM_CondField(int idx, string field, object v) { return c => { var list = (List<CardDef.ConditionSpec>)ConditionsField.GetValue(c); if (idx < 0 || idx >= list.Count) throw new InvalidOperationException("cond idx missing"); var fi = typeof(CardDef.ConditionSpec).GetField(field); object old = fi.GetValue(list[idx]); fi.SetValue(list[idx], v); return () => fi.SetValue(list[idx], old); }; }
    static RuntimeMut RM_BuffMapReplace(CardDatabase.AbilityBuffSpec[] rows) { return c => { if (AbilityBuffsField == null) throw new InvalidOperationException("_abilityBuffsById not found"); var map = (Dictionary<string, CardDatabase.AbilityBuffSpec[]>)AbilityBuffsField.GetValue(null); CardDatabase.AbilityBuffSpec[] old; bool had = map.TryGetValue(c.Id, out old); map[c.Id] = rows; return () => { if (had) map[c.Id] = old; else map.Remove(c.Id); }; }; }
    static RuntimeMut RM_BuffMapRemove() { return c => { if (AbilityBuffsField == null) throw new InvalidOperationException("_abilityBuffsById not found"); var map = (Dictionary<string, CardDatabase.AbilityBuffSpec[]>)AbilityBuffsField.GetValue(null); CardDatabase.AbilityBuffSpec[] old; bool had = map.TryGetValue(c.Id, out old); map.Remove(c.Id); return () => { if (had) map[c.Id] = old; }; }; }
    static RuntimeMut RM_BuffField(int idx, string field, object v) { return c => { var list = CardDatabase.AbilityBuffsOf(c); if (list == null || idx < 0 || idx >= list.Count) throw new InvalidOperationException("buff idx missing"); var fi = typeof(CardDatabase.AbilityBuffSpec).GetField(field); if (fi == null) throw new InvalidOperationException("buff field missing " + field); object boxed = list[idx]; object old = fi.GetValue(boxed); fi.SetValue(boxed, v); return () => fi.SetValue(boxed, old); }; }
    static RuntimeMut RM_SummonIds(int idx, string[] ids) { return c => { var arr = c.AbilitySummons; if (arr == null || idx < 0 || idx >= arr.Length) throw new InvalidOperationException("summon row missing idx=" + idx); var old = arr[idx].UnitsToSummon; arr[idx].UnitsToSummon = ids; return () => arr[idx].UnitsToSummon = old; }; }
    static RuntimeMut RM_SummonFlag(int idx, string field, int v) { return c => { var arr = c.AbilitySummons; if (arr == null || idx < 0 || idx >= arr.Length) throw new InvalidOperationException("summon row missing idx=" + idx); var fi = typeof(CardDef.AbilitySummonSpec).GetField(field); int old = (int)fi.GetValue(arr[idx]); fi.SetValue(arr[idx], v); return () => fi.SetValue(arr[idx], old); }; }
    static CardDatabase.AbilityBuffSpec BuffRow(int ab, int lg) { return new CardDatabase.AbilityBuffSpec { Ab = ab, Lg = lg, BuffType = 3, Trait = 100, TraitValue = 0 }; }

    static void RuntimeDriftCase(OwnerAssertReporter R, List<CardDef> pool, int seed, string name, string id, RuntimeMut mutate)
    {
        ResetAll(); var ctx = Ctx(pool, seed); var card = Get(pool, id);
        var carrier = Place(ctx, 0, BoardSlots.Left, 0, card); var target = Place(ctx, 1, BoardSlots.Right, 1, Get(pool, "SW5"));
        if (card == null || carrier == null || target == null) { R.Ok(false, "neg.runtimeDrift." + name + ".setup", "missing " + id); return; }
        string before = Stats(carrier) + " || " + Stats(target); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count;
        bool claimed = false; int fired = -7; string err = null; Action undo = null;
        try
        {
            undo = mutate(card); if (undo == null) throw new InvalidOperationException("mutate returned null undo");
            claimed = DirectKeyword(ctx, carrier, "rally", target, out fired);
        }
        catch (Exception e) { err = e.GetType().Name + ": " + e.Message; }
        finally { if (undo != null) try { undo(); } catch (Exception e2) { err = (err ?? "") + " restore:" + e2.Message; } }
        string after = Stats(carrier) + " || " + Stats(target);
        R.Ok(err == null && !claimed && fired == 0 && ZeroRuns() && OldZero() && Drift == 1 && after == before && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[") == 0,
            "neg.runtimeDrift." + name, "err=" + (err ?? "-") + " claimed=" + claimed + " fired=" + fired + " " + Counters() + " stateSame=" + (after == before) + (after == before ? "" : " before=" + before + " after=" + after));
        bool restored = RuleCore.StructuredAtomOwnsControlStunForTest(card);
        R.Ok(restored && Drift == 1 && Runs == 0 && Calls == 0 && Applied == 0 && Declined == 0 && after == before && OldZero(), "neg.runtimeDrift." + name + ".restoredClaimsAgain.zeroRunCounters", Counters() + " restored=" + restored);
        ResetAll();
    }
    static void NegRuntimeDrift(OwnerAssertReporter R, List<CardDef> pool)
    {
        int s = SeedBase + 100;
        // ── GSC21（Rally 部队入口 · 2 abilities）──
        RuntimeDriftCase(R, pool, s++, "GSC21.targeted1to0", IdG, RM_Targeted(0));
        RuntimeDriftCase(R, pool, s++, "GSC21.index.row0(talent).Trigger46to47", IdG, RM_Index(0, "Trigger", 47));
        RuntimeDriftCase(R, pool, s++, "GSC21.index.row0(talent).Ca100to101", IdG, RM_Index(0, "Ca", 101));
        RuntimeDriftCase(R, pool, s++, "GSC21.index.row1.rally.Ca130to110", IdG, RM_Index(1, "Ca", 110));
        RuntimeDriftCase(R, pool, s++, "GSC21.index.row1.rally.Trigger0to1", IdG, RM_Index(1, "Trigger", 1));
        RuntimeDriftCase(R, pool, s++, "GSC21.index.row1.rally.TriggerValue0to1", IdG, RM_Index(1, "TriggerValue", 1));
        RuntimeDriftCase(R, pool, s++, "GSC21.index.row1.rally.Pa0to1", IdG, RM_Index(1, "Pa", 1));
        RuntimeDriftCase(R, pool, s++, "GSC21.index.row1.rally.Ab1to0", IdG, RM_Index(1, "Ab", 0));
        RuntimeDriftCase(R, pool, s++, "GSC21.crit.sibling(0,0).TargetsAffected0to10", IdG, RM_Crit(0, 0, "TargetsAffected", 10));
        RuntimeDriftCase(R, pool, s++, "GSC21.crit.owned.TargetsAffected30to10", IdG, RM_Crit(1, 0, "TargetsAffected", 10));
        RuntimeDriftCase(R, pool, s++, "GSC21.crit.owned.FriendlyUnits0to1", IdG, RM_Crit(1, 0, "FriendlyUnits", 1));
        RuntimeDriftCase(R, pool, s++, "GSC21.crit.owned.EnemyUnits1to0", IdG, RM_Crit(1, 0, "EnemyUnits", 0));
        RuntimeDriftCase(R, pool, s++, "GSC21.crit.owned.IncludeHero1to0", IdG, RM_Crit(1, 0, "IncludeHero", 0));
        RuntimeDriftCase(R, pool, s++, "GSC21.crit.owned.IncludeMinions1to0", IdG, RM_Crit(1, 0, "IncludeMinions", 0));
        RuntimeDriftCase(R, pool, s++, "GSC21.crit.owned.IncludeRemnants1to0", IdG, RM_Crit(1, 0, "IncludeRemnants", 0));
        RuntimeDriftCase(R, pool, s++, "GSC21.crit.owned.TraitsFilter100to0", IdG, RM_Crit(1, 0, "TraitsFilter", 0));
        RuntimeDriftCase(R, pool, s++, "GSC21.crit.owned.ExcludeTrait1to0", IdG, RM_Crit(1, 0, "ExcludeTrait", 0));
        RuntimeDriftCase(R, pool, s++, "GSC21.crit.owned.MaxTargets1to0", IdG, RM_Crit(1, 0, "MaxTargets", 0));
        RuntimeDriftCase(R, pool, s++, "GSC21.crit.owned.TargetSelectMethod0to1", IdG, RM_Crit(1, 0, "TargetSelectMethod", 1));
        RuntimeDriftCase(R, pool, s++, "GSC21.crit.owned.PlayerTurn-1to1", IdG, RM_Crit(1, 0, "PlayerTurn", 1));
        RuntimeDriftCase(R, pool, s++, "GSC21.pick.TargetsAffected10to30", IdG, RM_Pick("TargetsAffected", 30));
        RuntimeDriftCase(R, pool, s++, "GSC21.pick.EnemyUnits1to0", IdG, RM_Pick("EnemyUnits", 0));
        RuntimeDriftCase(R, pool, s++, "GSC21.pick.FriendlyUnits0to1", IdG, RM_Pick("FriendlyUnits", 1));
        RuntimeDriftCase(R, pool, s++, "GSC21.pick.IncludeHero1to0", IdG, RM_Pick("IncludeHero", 0));
        RuntimeDriftCase(R, pool, s++, "GSC21.pick.IncludeMinions1to0", IdG, RM_Pick("IncludeMinions", 0));
        RuntimeDriftCase(R, pool, s++, "GSC21.pick.IncludeRemnants0to1", IdG, RM_Pick("IncludeRemnants", 1));
        RuntimeDriftCase(R, pool, s++, "GSC21.pick.TraitsFilter0to100", IdG, RM_Pick("TraitsFilter", 100));
        RuntimeDriftCase(R, pool, s++, "GSC21.pick.MaxTargets0to1", IdG, RM_Pick("MaxTargets", 1));
        RuntimeDriftCase(R, pool, s++, "GSC21.buffs.extraRow", IdG, RM_BuffMapReplace(new[] { new CardDatabase.AbilityBuffSpec { Ab = 1, Lg = 0, BuffType = 1, MeleeAttackChange = 1 } }));
        RuntimeDriftCase(R, pool, s++, "GSC21.buffs.mapMissing", IdG, RM_BuffMapRemove());
        RuntimeDriftCase(R, pool, s++, "GSC21.dmg.row0(talent).Min0to1", IdG, RM_Dmg(0, 0, "Min", 1));
        RuntimeDriftCase(R, pool, s++, "GSC21.dmg.row1.rally.Max0to1", IdG, RM_Dmg(1, 0, "Max", 1));
        RuntimeDriftCase(R, pool, s++, "GSC21.dmg.row1.rally.Type0to3", IdG, RM_Dmg(1, 0, "Type", 3));
        RuntimeDriftCase(R, pool, s++, "GSC21.heal.extraAt(1,0)", IdG, RM_HealReplace(new[] { new CardDef.AbilityHealSpec { Ab = 1, Lg = 0, Min = 1, Max = 1, ValueOptions = 0 } }));
        RuntimeDriftCase(R, pool, s++, "GSC21.heal.extraAt(0,0)", IdG, RM_HealReplace(new[] { new CardDef.AbilityHealSpec { Ab = 0, Lg = 0, Min = 1, Max = 1, ValueOptions = 0 } }));
        RuntimeDriftCase(R, pool, s++, "GSC21.mana.injectAt(1,0)", IdG, RM_ManaInject(1, 0));
        RuntimeDriftCase(R, pool, s++, "GSC21.mana.injectAt(0,0)", IdG, RM_ManaInject(0, 0));
        RuntimeDriftCase(R, pool, s++, "GSC21.summon.row0(talent)IdsVoxHackerChanged", IdG, RM_SummonIds(0, new[] { "X" }));
        RuntimeDriftCase(R, pool, s++, "GSC21.summon.row0(talent)IdsEmptied", IdG, RM_SummonIds(0, new string[0]));
        RuntimeDriftCase(R, pool, s++, "GSC21.summon.row0(talent)IsForEnemy0to1", IdG, RM_SummonFlag(0, "IsForEnemy", 1));
        RuntimeDriftCase(R, pool, s++, "GSC21.summon.row1(rally).isForEnemy0to1", IdG, RM_SummonFlag(1, "IsForEnemy", 1));
        RuntimeDriftCase(R, pool, s++, "GSC21.conditions.injectTargetRow", IdG, RM_CondAdd(new CardDef.ConditionSpec { Ability = 1, Logic = 0, Role = "target", Condition = 220, Name = "dealtKillDmg", Exclude = true, CountOption = -1, StatOption = -1, ReferenceValue = -1 }));
        RuntimeDriftCase(R, pool, s++, "GSC21.conditions.injectCardtargetRow", IdG, RM_CondAdd(new CardDef.ConditionSpec { Ability = -3, Logic = -1, Role = "cardtarget", Condition = 276, Name = "isBattlesuitOrVehicle", Exclude = false, CountOption = -1, StatOption = -1, ReferenceValue = -1 }));
        // ── SAU17（Rally 部队入口 · 单 ability · 休眠 buff/条件行）──
        RuntimeDriftCase(R, pool, s++, "SAU17.targeted1to0", IdS, RM_Targeted(0));
        RuntimeDriftCase(R, pool, s++, "SAU17.index.row0.Ca130to110", IdS, RM_Index(0, "Ca", 110));
        RuntimeDriftCase(R, pool, s++, "SAU17.index.row0.Trigger0to1", IdS, RM_Index(0, "Trigger", 1));
        RuntimeDriftCase(R, pool, s++, "SAU17.index.row0.TriggerValue0to1", IdS, RM_Index(0, "TriggerValue", 1));
        RuntimeDriftCase(R, pool, s++, "SAU17.index.row0.Pa0to1", IdS, RM_Index(0, "Pa", 1));
        RuntimeDriftCase(R, pool, s++, "SAU17.index.row0.Ab0to1", IdS, RM_Index(0, "Ab", 1));
        RuntimeDriftCase(R, pool, s++, "SAU17.crit.TargetsAffected30to10", IdS, RM_Crit(0, 0, "TargetsAffected", 10));
        RuntimeDriftCase(R, pool, s++, "SAU17.crit.FriendlyUnits0to1", IdS, RM_Crit(0, 0, "FriendlyUnits", 1));
        RuntimeDriftCase(R, pool, s++, "SAU17.crit.EnemyUnits1to0", IdS, RM_Crit(0, 0, "EnemyUnits", 0));
        RuntimeDriftCase(R, pool, s++, "SAU17.crit.IncludeHero0to1", IdS, RM_Crit(0, 0, "IncludeHero", 1));
        RuntimeDriftCase(R, pool, s++, "SAU17.crit.IncludeMinions1to0", IdS, RM_Crit(0, 0, "IncludeMinions", 0));
        RuntimeDriftCase(R, pool, s++, "SAU17.crit.IncludeRemnants0to1", IdS, RM_Crit(0, 0, "IncludeRemnants", 1));
        RuntimeDriftCase(R, pool, s++, "SAU17.crit.TraitsFilter100to0", IdS, RM_Crit(0, 0, "TraitsFilter", 0));
        RuntimeDriftCase(R, pool, s++, "SAU17.crit.ExcludeTrait1to0", IdS, RM_Crit(0, 0, "ExcludeTrait", 0));
        RuntimeDriftCase(R, pool, s++, "SAU17.crit.MaxTargets1to0", IdS, RM_Crit(0, 0, "MaxTargets", 0));
        RuntimeDriftCase(R, pool, s++, "SAU17.crit.TargetSelectMethod0to1", IdS, RM_Crit(0, 0, "TargetSelectMethod", 1));
        RuntimeDriftCase(R, pool, s++, "SAU17.crit.PlayerTurn-1to1", IdS, RM_Crit(0, 0, "PlayerTurn", 1));
        RuntimeDriftCase(R, pool, s++, "SAU17.crit.KeywordFilter0to5", IdS, RM_Crit(0, 0, "KeywordFilter", 5));
        RuntimeDriftCase(R, pool, s++, "SAU17.pick.TargetsAffected10to30", IdS, RM_Pick("TargetsAffected", 30));
        RuntimeDriftCase(R, pool, s++, "SAU17.pick.EnemyUnits1to0", IdS, RM_Pick("EnemyUnits", 0));
        RuntimeDriftCase(R, pool, s++, "SAU17.pick.FriendlyUnits0to1", IdS, RM_Pick("FriendlyUnits", 1));
        RuntimeDriftCase(R, pool, s++, "SAU17.pick.IncludeHero1to0", IdS, RM_Pick("IncludeHero", 0));
        RuntimeDriftCase(R, pool, s++, "SAU17.pick.IncludeMinions1to0", IdS, RM_Pick("IncludeMinions", 0));
        RuntimeDriftCase(R, pool, s++, "SAU17.pick.IncludeRemnants0to1", IdS, RM_Pick("IncludeRemnants", 1));
        RuntimeDriftCase(R, pool, s++, "SAU17.pick.TraitsFilter0to100", IdS, RM_Pick("TraitsFilter", 100));
        RuntimeDriftCase(R, pool, s++, "SAU17.pick.MaxTargets0to1", IdS, RM_Pick("MaxTargets", 1));
        // 休眠 buff 投影：缺失 / 空表 / 额外行 / 内容漂移
        RuntimeDriftCase(R, pool, s++, "SAU17.buffs.mapMissing", IdS, RM_BuffMapRemove());
        RuntimeDriftCase(R, pool, s++, "SAU17.buffs.emptied", IdS, RM_BuffMapReplace(new CardDatabase.AbilityBuffSpec[0]));
        RuntimeDriftCase(R, pool, s++, "SAU17.buffs.extraSecondRow", IdS, RM_BuffMapReplace(new[] { BuffRow(0, 0), BuffRow(0, 0) }));
        RuntimeDriftCase(R, pool, s++, "SAU17.buffs.BuffType3to1", IdS, RM_BuffField(0, "BuffType", 1));
        RuntimeDriftCase(R, pool, s++, "SAU17.buffs.BuffType3to0", IdS, RM_BuffField(0, "BuffType", 0));
        RuntimeDriftCase(R, pool, s++, "SAU17.buffs.Trait100to101", IdS, RM_BuffField(0, "Trait", 101));
        RuntimeDriftCase(R, pool, s++, "SAU17.buffs.TraitValue0to1", IdS, RM_BuffField(0, "TraitValue", 1));
        RuntimeDriftCase(R, pool, s++, "SAU17.buffs.Ab0to1", IdS, RM_BuffField(0, "Ab", 1));
        RuntimeDriftCase(R, pool, s++, "SAU17.buffs.Lg0to1", IdS, RM_BuffField(0, "Lg", 1));
        RuntimeDriftCase(R, pool, s++, "SAU17.buffs.IsHandBuffFalseToTrue", IdS, RM_BuffField(0, "IsHandBuff", true));
        RuntimeDriftCase(R, pool, s++, "SAU17.buffs.MeleeAttackChange0to1", IdS, RM_BuffField(0, "MeleeAttackChange", 1));
        RuntimeDriftCase(R, pool, s++, "SAU17.buffs.NewRace0to5", IdS, RM_BuffField(0, "NewRace", 5));
        RuntimeDriftCase(R, pool, s++, "SAU17.buffs.UntilEndOfTurn0to1", IdS, RM_BuffField(0, "UntilEndOfTurn", 1));
        RuntimeDriftCase(R, pool, s++, "SAU17.buffs.Extrinsic0to1", IdS, RM_BuffField(0, "Extrinsic", 1));
        RuntimeDriftCase(R, pool, s++, "SAU17.buffs.DoNotStack0to1", IdS, RM_BuffField(0, "DoNotStack", 1));
        RuntimeDriftCase(R, pool, s++, "SAU17.buffs.wrongRowBt1AddStats", IdS, RM_BuffMapReplace(new[] { new CardDatabase.AbilityBuffSpec { Ab = 0, Lg = 0, BuffType = 1, HealthChange = 3 } }));
        // unitConditions（SAU17 恰一行 cond220 ex=true；GSC21 必须 0 行已由上面 inject 覆盖）
        RuntimeDriftCase(R, pool, s++, "SAU17.conditions.removed", IdS, RM_CondClear());
        RuntimeDriftCase(R, pool, s++, "SAU17.conditions.Condition220to221", IdS, RM_CondField(0, "Condition", 221));
        RuntimeDriftCase(R, pool, s++, "SAU17.conditions.Condition220to40", IdS, RM_CondField(0, "Condition", 40));
        RuntimeDriftCase(R, pool, s++, "SAU17.conditions.ExcludeTrueToFalse", IdS, RM_CondField(0, "Exclude", false));
        RuntimeDriftCase(R, pool, s++, "SAU17.conditions.RoleTargetToCardtarget", IdS, RM_CondField(0, "Role", "cardtarget"));
        RuntimeDriftCase(R, pool, s++, "SAU17.conditions.RoleTargetToCount", IdS, RM_CondField(0, "Role", "count"));
        RuntimeDriftCase(R, pool, s++, "SAU17.conditions.Ab0to1", IdS, RM_CondField(0, "Ability", 1));
        RuntimeDriftCase(R, pool, s++, "SAU17.conditions.Lg0to1", IdS, RM_CondField(0, "Logic", 1));
        RuntimeDriftCase(R, pool, s++, "SAU17.conditions.extraSecondRow", IdS, RM_CondAdd(new CardDef.ConditionSpec { Ability = 0, Logic = 0, Role = "target", Condition = 220, Name = "dealtKillDmg", Exclude = true, CountOption = -1, StatOption = -1, ReferenceValue = -1 }));
        RuntimeDriftCase(R, pool, s++, "SAU17.dmg.row0.Min0to1", IdS, RM_Dmg(0, 0, "Min", 1));
        RuntimeDriftCase(R, pool, s++, "SAU17.dmg.row0.Max0to1", IdS, RM_Dmg(0, 0, "Max", 1));
        RuntimeDriftCase(R, pool, s++, "SAU17.dmg.row0.Type0to3", IdS, RM_Dmg(0, 0, "Type", 3));
        RuntimeDriftCase(R, pool, s++, "SAU17.dmg.row0.ValueOptions0to90", IdS, RM_Dmg(0, 0, "ValueOptions", 90));
        RuntimeDriftCase(R, pool, s++, "SAU17.heal.injectAt(0,0)", IdS, RM_HealReplace(new[] { new CardDef.AbilityHealSpec { Ab = 0, Lg = 0, Min = 2, Max = 2, ValueOptions = 0 } }));
        RuntimeDriftCase(R, pool, s++, "SAU17.mana.injectAt(0,0)", IdS, RM_ManaInject(0, 0));
        RuntimeDriftCase(R, pool, s++, "SAU17.summon.neutral.idsEmptiedToX", IdS, RM_SummonIds(0, new[] { "X" }));
        RuntimeDriftCase(R, pool, s++, "SAU17.summon.neutral.createAtPos0to1", IdS, RM_SummonFlag(0, "CreateAtPos", 1));
        RuntimeDriftCase(R, pool, s++, "SAU17.summon.neutral.moveToPos0to1", IdS, RM_SummonFlag(0, "MoveToPos", 1));
        RuntimeDriftCase(R, pool, s++, "SAU17.summon.neutral.isForEnemy0to1", IdS, RM_SummonFlag(0, "IsForEnemy", 1));
        ResetAll();
    }

    // ── 真手牌 PlayCard 下的整卡回落旧路（运行期漂移记一次 Drift；truth 漂移静默；旧路照既有行为执行；还原后 Atom 重新认领）──
    static void NegNaturalFallback(OwnerAssertReporter R, List<CardDef> pool)
    {
        // (a) truth 漂移 GSC21：旧正文 generic 仍眩晕一次；v19 全零（含 Drift=0）；还原后新局 Atom 认领、旧正文不再跑
        ResetAll();
        { var ctx = Ctx(pool, SeedBase + 300); var p0 = ctx.Players[0]; var card = Get(pool, IdG); var enemy = Place(ctx, 1, BoardSlots.Right, 1, Get(pool, "SW5")); var tc = CardAbilitiesTruth.Find(IdG); var crit = tc.abilities[1].logic[0].targetCriteria; int old = crit.traitsFilter;
          if (card == null || enemy == null) { R.Ok(false, "neg.naturalFallback.truthGSC21.setup", "missing"); return; }
          int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; crit.traitsFilter = 0; int placed = -1; int code; string err = null; try { code = PlayUnit(ctx, card, enemy, out placed); } catch (Exception e) { code = -999; err = e.Message; } finally { crit.traitsFilter = old; }
          R.Ok(err == null && code == RuleCodes.OK && placed >= 0 && ZeroAll() && enemy.Has("stun") && StunLayer(enemy) == 1 && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "RALLY：「Stun an enemy」眩晕了 1 个单位") >= 1 && CountLog(ctx, ev0, "原子引擎[") == 0,
              "neg.naturalFallback.truthDrift.GSC21.wholeCardRejectsSilently.zeroCountersZeroDrift.oldRouteRunsOnce", "err=" + (err ?? "-") + " code=" + code + " placed=" + placed + " " + Counters() + " " + Stats(enemy) + " oldText=" + CountLog(ctx, ev0, "RALLY：「Stun an enemy」眩晕了")); }
        ResetAll();
        { var ctx = Ctx(pool, SeedBase + 301); var card = Get(pool, IdG); var enemy = Place(ctx, 1, BoardSlots.Right, 1, Get(pool, "SW5")); int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; int placed; int code = PlayUnit(ctx, card, enemy, out placed);
          R.Ok(code == RuleCodes.OK && placed >= 0 && Delta(new Kit { OldClean = true }, Now(), 1, 1, 1, 0) && Runs == 1 && Calls == 1 && Applied == 1 && Declined == 0 && Drift == 0 && enemy.Has("stun") && StunLayer(enemy) == 1 && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "RALLY：「Stun an enemy」眩晕了") == 0 && CountLog(ctx, ev0, "原子引擎[Stun]·GSC21·rally") >= 3,
              "neg.naturalFallback.truthDrift.GSC21.afterRestore.atomClaimsAgain.oldTextNotRun", "code=" + code + " placed=" + placed + " " + Counters() + " oldText=" + CountLog(ctx, ev0, "RALLY：「Stun an enemy」眩晕了")); }
        ResetAll();
        // (b) truth 漂移 SAU17（休眠 buff trait 突变）：静默拒认；旧路按既有近似仍眩晕敌方部队；还原后 Atom 认领
        { var ctx = Ctx(pool, SeedBase + 302); var p0 = ctx.Players[0]; var card = Get(pool, IdS); var enemy = Place(ctx, 1, BoardSlots.Right, 1, Get(pool, "SW5")); var tc = CardAbilitiesTruth.Find(IdS); var buff = tc.abilities[0].logic[0].buff; int old = buff.trait;
          if (card == null || enemy == null) { R.Ok(false, "neg.naturalFallback.truthSAU17.setup", "missing"); return; }
          int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; buff.trait = 101; int placed = -1; int code; string err = null; try { code = PlayUnit(ctx, card, enemy, out placed); } catch (Exception e) { code = -999; err = e.Message; } finally { buff.trait = old; }
          R.Ok(err == null && code == RuleCodes.OK && placed >= 0 && ZeroAll() && enemy.Has("stun") && StunLayer(enemy) == 1 && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "RALLY：「Stun an enemy」眩晕了 1 个单位") >= 1 && CountLog(ctx, ev0, "原子引擎[") == 0,
              "neg.naturalFallback.truthDrift.SAU17.dormantBuffTraitChanged.rejectsSilently.zeroCountersZeroDrift.oldRouteRunsOnce", "err=" + (err ?? "-") + " code=" + code + " placed=" + placed + " " + Counters() + " " + Stats(enemy)); }
        ResetAll();
        // (c) 运行期漂移 SAU17 本行 36 格（TraitsFilter）：只记一次 Drift=1、零 runs；旧路回落仍眩晕；还原后 Atom 认领
        { var ctx = Ctx(pool, SeedBase + 303); var card = Get(pool, IdS); var enemy = Place(ctx, 1, BoardSlots.Right, 1, Get(pool, "SW5")); var cs = card.AbilityTargetCriteriaAt(0, 0); var fi = typeof(CardDef.CountSetSpec).GetField("TraitsFilter"); int oldf = (int)fi.GetValue(cs);
          int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; fi.SetValue(cs, 101); int placed = -1; int code; string err = null; try { code = PlayUnit(ctx, card, enemy, out placed); } catch (Exception e) { code = -999; err = e.Message; } finally { fi.SetValue(cs, oldf); }
          R.Ok(err == null && code == RuleCodes.OK && placed >= 0 && Runs == 0 && Calls == 0 && Applied == 0 && Declined == 0 && Drift == 1 && OldZero() && enemy.Has("stun") && StunLayer(enemy) == 1 && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "RALLY：「Stun an enemy」眩晕了 1 个单位") >= 1 && CountLog(ctx, ev0, "原子引擎[") == 0,
              "neg.naturalFallback.runtimeDrift.SAU17.criteria36.driftExactly1.zeroV19State.oldRouteRunsOnce", "err=" + (err ?? "-") + " code=" + code + " placed=" + placed + " " + Counters() + " " + Stats(enemy)); }
        ResetAll();
        { var ctx = Ctx(pool, SeedBase + 304); var card = Get(pool, IdS); var enemy = Place(ctx, 1, BoardSlots.Right, 1, Get(pool, "SW5")); int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; int placed; int code = PlayUnit(ctx, card, enemy, out placed);
          R.Ok(code == RuleCodes.OK && placed >= 0 && Delta(new Kit { OldClean = true }, Now(), 1, 1, 1, 0) && Runs == 1 && Calls == 1 && Applied == 1 && Declined == 0 && Drift == 0 && enemy.Has("stun") && StunLayer(enemy) == 1 && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "RALLY：「Stun an enemy」眩晕了") == 0 && CountLog(ctx, ev0, "按原版 `targetCriteria` 36 格筛") == 0,
              "neg.naturalFallback.runtimeDrift.SAU17.afterRestore.atomClaimsAgain.old36RouteNotRun", "code=" + code + " placed=" + placed + " " + Counters() + " old36=" + CountLog(ctx, ev0, "按原版 `targetCriteria` 36 格筛")); }
        ResetAll();
        // (d) 运行期漂移 GSC21 卡级点选投影：只记一次 Drift=1、零 runs；旧 generic 回落仍眩晕；还原后 Atom 认领
        { var ctx = Ctx(pool, SeedBase + 305); var card = Get(pool, IdG); var enemy = Place(ctx, 1, BoardSlots.Right, 1, Get(pool, "SW5")); var ctc = card.CardTargetCriteria; var fi = typeof(CardDef.CountSetSpec).GetField("IncludeHero"); int oldh = (int)fi.GetValue(ctc);
          int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; fi.SetValue(ctc, 0); int placed = -1; int code; string err = null; try { code = PlayUnit(ctx, card, enemy, out placed); } catch (Exception e) { code = -999; err = e.Message; } finally { fi.SetValue(ctc, oldh); }
          R.Ok(err == null && code == RuleCodes.OK && placed >= 0 && Runs == 0 && Calls == 0 && Applied == 0 && Declined == 0 && Drift == 1 && OldZero() && enemy.Has("stun") && StunLayer(enemy) == 1 && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "RALLY：「Stun an enemy」眩晕了 1 个单位") >= 1 && CountLog(ctx, ev0, "原子引擎[") == 0,
              "neg.naturalFallback.runtimeDrift.GSC21.cardTargetCriteria.driftExactly1.zeroV19State.oldRouteRunsOnce", "err=" + (err ?? "-") + " code=" + code + " placed=" + placed + " " + Counters() + " " + Stats(enemy)); }
        ResetAll();
        { var ctx = Ctx(pool, SeedBase + 306); var card = Get(pool, IdG); var enemy = Place(ctx, 1, BoardSlots.Right, 1, Get(pool, "SW5")); int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; int placed; int code = PlayUnit(ctx, card, enemy, out placed);
          R.Ok(code == RuleCodes.OK && placed >= 0 && Delta(new Kit { OldClean = true }, Now(), 1, 1, 1, 0) && Runs == 1 && Calls == 1 && Applied == 1 && Declined == 0 && Drift == 0 && enemy.Has("stun") && StunLayer(enemy) == 1 && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "RALLY：「Stun an enemy」眩晕了") == 0,
              "neg.naturalFallback.runtimeDrift.GSC21.afterRestore.atomClaimsAgain.oldTextNotRun", "code=" + code + " placed=" + placed + " " + Counters() + " oldText=" + CountLog(ctx, ev0, "RALLY：「Stun an enemy」眩晕了")); }
        ResetAll();
    }

    public static void Run()
    {
        var R = new OwnerAssertReporter(Tag);
        try
        {
            var pool = CardDatabase.Load(); CardAbilitiesTruth.WarmUp();
            R.Ok(pool != null && pool.Count >= 1142, "host.pool.loaded", "pool=" + (pool == null ? -1 : pool.Count));
            R.Ok(CardAbilitiesTruth.IsLoaded && CardAbilitiesTruth.Count >= 1351, "host.truth.loaded", "count=" + CardAbilitiesTruth.Count);
            R.Ok(AbilityBuffsField != null && ConditionsField != null && HealsField != null && ManasField != null, "host.reflection.mutators.ready", "buff=" + (AbilityBuffsField != null) + " cond=" + (ConditionsField != null) + " heal=" + (HealsField != null) + " mana=" + (ManasField != null));
            if (pool == null || pool.Count == 0) { R.Finish(); return; }
            R.Section("DATA", delegate { SectionData(R, pool); });
            R.Section("POS", delegate
            {
                PosNaturalLegal(R, pool, IdG, SeedBase + 10, false);
                PosNaturalLegal(R, pool, IdG, SeedBase + 11, true);
                PosNaturalLegal(R, pool, IdS, SeedBase + 12, false);
                PosNaturalLegal(R, pool, IdS, SeedBase + 13, true);
                PosRepeatReapply(R, pool, IdG, SeedBase + 20);
                PosRepeatReapply(R, pool, IdS, SeedBase + 21);
                PosOldOwnerUntouched(R, pool, SeedBase + 22);
            });
            R.Section("EDGE", delegate
            {
                EdgeCrossTurnLifecycle(R, pool, IdG, SeedBase + 30);
                EdgeCrossTurnLifecycle(R, pool, IdS, SeedBase + 31);
                int sd = SeedBase + 40;
                foreach (var id in new[] { IdG, IdS })
                {
                    EdgeSingleTargetStatus(R, pool, id, sd++, "unstunnableImmune", u => u.AddKeyword(RuleCore.Unstunnable, 1), false, 1, 1, 0, 1, "unstunnable 免疫：CtlStunOne 返回假，不加 stun、不改其它关键词");
                    EdgeSingleTargetStatus(R, pool, id, sd++, "invulnerableStillStunned", u => u.AddKeyword(ConditionEval.Invulnerable, 1), true, 1, 1, 1, 0, "invulnerable 不挡 ca130 眩晕：照晕且保留 invulnerable");
                    EdgeSingleTargetStatus(R, pool, id, sd++, "shieldStillStunned", u => u.AddKeyword("shield", 1), true, 1, 1, 1, 0, "shield 不挡 ca130 眩晕：护盾/血量不变、照晕");
                    EdgeSingleTargetStatus(R, pool, id, sd++, "alreadyStunnedReapplyReturnsTrue", u => u.AddKeyword(KeywordTable.Stun, 1), true, 1, 1, 1, 0, "已眩晕：不叠层、层数仍1、CtlStunOne 仍返回真 ⇒ applied1");
                    foreach (var nm in new[] { "friendlyMinion", "friendlyHero", "enemyRemnant", "enemyWard", "enemyWardWb", "enemyStealth" }) EdgeIneligiblePick(R, pool, id, sd++, nm);
                    EdgeNullDeadDying(R, pool, id, sd++, "nullChosen");
                    EdgeNullDeadDying(R, pool, id, sd++, "deadRemoved");
                    EdgeNullDeadDying(R, pool, id, sd++, "pendingDying");
                    EdgeBoardFull(R, pool, id, sd++);
                }
            });
            R.Section("NEG", delegate
            {
                NegDirectEntrances(R, pool);
                NegTruthDrift(R, pool);
                NegRuntimeDrift(R, pool);
                NegNaturalFallback(R, pool);
            });
        }
        catch (Exception e) { R.Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace); }
        finally { ResetAll(); }
        R.Finish();
    }
}
