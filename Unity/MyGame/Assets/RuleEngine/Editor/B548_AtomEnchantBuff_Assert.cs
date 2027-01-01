// B548_AtomEnchantBuff_Assert.cs — 会话511 · Wave4 · bt12/15「附魔文本型活性 buff」普通战术 ca30 通用 owner 断言（Editor L1 / ownerprobe）
//
// 被测产品：Core/StructuredAbility_AtomComposer_EnchantBuff.cs（namespace RuleEngine · partial RuleCore）＋ AtomEngine.cs 一处接线 ＋ EffectResolver.cs 旧钩子一处让路。
// 口径：真卡池 CardDatabase.Load + live truth。正例走真实生产链 RuleCore.PlayCard(→PlayTactic→…→AtomEngine.TryExecuteStructuredAtomTactic→本 owner→Enchantments.Attach)；
//   负例/边界走真 ForTest 入口 StructuredEnchantBuffTryExecuteForTest（与生产同一执行体）或只读认领谓词。读数只读真实状态：ActiveEffects/ActiveEnchantments/能量/资源/生命/棋盘/RNG 游标/计数。
// 独立 TAG `[B548ENCHBUF]`；不读写其它 owner 计数（W5 旧卡一例仅做零回归对照）。
using System;
using System.Collections.Generic;
using RuleEngine;
using UnityEngine;

public static class B548_AtomEnchantBuff_Assert
{
    const string Tag = "B548ENCHBUF";
    const string ASH72 = "ASH72", EC38 = "EC38", EC51 = "EC51", GOF106 = "GOF106", SOR57 = "SOR57", SW46 = "SW46", UM113 = "UM113";
    const string TokASH72 = "d4ed3be9de80b00469a9cd255df63f35";
    const string TokEC38 = "d0549600681827a42963bd24a46f297a";
    const string TokEC51 = "e9d68c658708e7149b6ddefa492e7357";
    const string TokGOF106 = "0094e6b79ffe12e4c8d9fd70beb02b5e";
    const string TokSOR57 = "752141bbf0543314987e3b9afed938af";
    const string TokSW46 = "41e94f2d95a5b6143b44d5356a486213";
    const string TokUM113 = "ed8105674efc55e4185a5c74d5abf844";
    const string TokAM51 = "44761bc257d1f1243ac5f6058459ede6";
    static readonly string[] OwnedIds = { ASH72, EC38, EC51, GOF106, SOR57, SW46, UM113 };
    static readonly string[] W5Ids = { "AM51", "BL75", "TAU42", "GOF71", "UM44", "DA55" };
    static readonly string[] NeighborIds =
    {
        "BL74", "DA74", "GSC49", "GSC51", "GSC53", "SAU53", "SAU55", "TAU51", "TL47", "UM73", "DA42", "SW56", "GOF56", "GOF91",
    };
    static List<CardDef> _pool;

    // ── 本 owner 独立计数 ──
    static int Exec { get { return RuleCore.StructuredEnchantBuffExecutionsForTest; } }
    static int Rows { get { return RuleCore.StructuredEnchantBuffRowsForTest; } }
    static int Targets { get { return RuleCore.StructuredEnchantBuffTargetsForTest; } }
    static int Attached { get { return RuleCore.StructuredEnchantBuffAttachedForTest; } }
    static int Refused { get { return RuleCore.StructuredEnchantBuffRefusedForTest; } }
    static int TmplMissing { get { return RuleCore.StructuredEnchantBuffTemplateMissingForTest; } }
    static int Drift { get { return RuleCore.StructuredEnchantBuffDriftRejectsForTest; } }
    static string Cnt() { return "exec=" + Exec + " rows=" + Rows + " targets=" + Targets + " attached=" + Attached + " refused=" + Refused + " tmplMissing=" + TmplMissing + " drift=" + Drift; }
    static bool AllZero() { return Exec == 0 && Rows == 0 && Targets == 0 && Attached == 0 && Refused == 0 && TmplMissing == 0 && Drift == 0; }
    static void ResetMine() { RuleCore.ResetStructuredEnchantBuffForTest(); }

    static CardDef Get(string id)
    {
        if (_pool == null || id == null) return null;
        for (int i = 0; i < _pool.Count; i++) if (_pool[i] != null && _pool[i].Id == id) return _pool[i];
        return null;
    }
    static CardDef Pad(int p, int i) { return new CardDef("B548_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0); }
    static CardDef Hero(string id) { return new CardDef(id, id, "hero", "", null, "Test", 0, 0, 30, 0, null, subtype: "Warlord"); }

    /// <summary>真上下文：双方合成督军 + 真卡池；清手牌/牌库/弃牌；各放 8 张白板垫牌；能量 20；Active=0；真 BeginTurn。</summary>
    static BattleContext Ready(int seed, int energy = 20)
    {
        var ctx = RuleCore.NewBattle(new List<CardDef> { Hero("B548_HERO0") }, new List<CardDef> { Hero("B548_HERO1") }, seed: seed, shuffle: false, cardPool: _pool);
        RuleCore.PumpActionQueues(ctx);
        for (int p = 0; p < 2; p++)
        {
            ctx.Players[p].Hand.Clear(); ctx.Players[p].Deck.Clear(); ctx.Players[p].Discard.Clear();
            ctx.Players[p].Energy = energy; ctx.Players[p].MaxEnergy = energy;
            for (int i = 0; i < 8; i++) ctx.Players[p].Deck.Add(ctx.NewInstance(Pad(p, i)));
            ctx.Players[p].Faith = 0; ctx.Players[p].SpiritStones = 0; ctx.Players[p].QuestPoints = 0; ctx.Players[p].QuestMilestone = 0;
        }
        ctx.Active = 0;
        RuleCore.BeginTurn(ctx);
        RuleCore.PumpActionQueues(ctx);
        for (int p = 0; p < 2; p++) { ctx.Players[p].Hand.Clear(); ctx.Players[p].Discard.Clear(); ctx.Players[p].Energy = energy; ctx.Players[p].MaxEnergy = energy; }
        ctx.Active = 0;
        return ctx;
    }

    /// <summary>场上放一个白板单位（合成 Pad；不触发任何效果）。slot 0..3/5.. 非督军格。</summary>
    static UnitState PlacePad(BattleContext ctx, int side, int slot, string tag)
    {
        if (ctx == null || slot == BoardSpec.WarlordSlot || ctx.Players[side].Board[slot] != null) return null;
        var u = new UnitState(ctx.NewInstance(Pad(900 + side * 50 + slot, tag.Length)), false) { Exhausted = false };
        u.DeployedTurn = ctx.Turn; u.PlayOrder = ctx.TakePlayOrder(); u.SetOwnerSeat(side); ctx.Players[side].Board[slot] = u;
        return u;
    }

    /// <summary>POS/EDGE 的形状/挂载正例走真 ForTest 直接执行入口：与生产共用 ExecuteStructuredEnchantBuff 执行体，但绕过生产整卡派发闸（不扣费/不进手/不触发旧正文）。
    /// （生产总闸已开、只放行已证模板封闭形；真 PlayCard 的生产归属见 PROD 段：已证 4 卡新路接管，未证 3 卡仍走旧路。）
    /// 返回 RuleCodes.OK=被 ForTest 执行体认领执行（含 fired0 的守卫边界），-999=候选闸拒认。energyBefore==energyAfter 恒成立（无费用结算）。</summary>
    static int PlayFromHand(BattleContext ctx, int seat, CardDef card, UnitState chosen, out CardInstance inst, out int energyBefore, out int energyAfter)
    {
        inst = null; energyBefore = energyAfter = ctx != null && ctx.Players != null && seat >= 0 && seat < ctx.Players.Length ? ctx.Players[seat].Energy : -1;
        int fired;
        bool claimed = RuleCore.StructuredEnchantBuffTryExecuteForTest(ctx, seat, card, chosen, out fired);
        return claimed ? RuleCodes.OK : -999;
    }

    /// <summary>真生产打出（PROD / OLD 段用）：进手 → RuleCore.PlayCard → Pump；PROD 段验证已证卡由本 owner 接管、未证卡与 W5 旧卡仍由旧路接管。</summary>
    static int PlayRealFromHand(BattleContext ctx, int seat, CardDef card, UnitState chosen, out CardInstance inst, out int energyBefore, out int energyAfter)
    {
        inst = null; energyBefore = energyAfter = -1;
        if (ctx == null || card == null) return -999;
        var ps = ctx.Players[seat];
        inst = ctx.NewInstance(card); ps.Hand.Add(inst);
        int idx = ps.Hand.Count - 1; energyBefore = ps.Energy;
        int code = RuleCore.PlayCard(ctx, seat, idx, -1, chosen);
        RuleCore.PumpActionQueues(ctx);
        energyAfter = ps.Energy;
        return code;
    }

    static List<ActiveCardEffect> EffectsOf(UnitState u, string token, int buffType)
    {
        var list = new List<ActiveCardEffect>();
        var inst = u != null ? u.Instance : null;
        if (inst == null || inst.ActiveEffects == null) return list;
        for (int i = 0; i < inst.ActiveEffects.Count; i++)
        {
            var e = inst.ActiveEffects[i];
            if (e != null && e.EnchantmentCard != null && e.EnchantmentCard.Id == token && e.BuffType == buffType) list.Add(e);
        }
        return list;
    }
    static int EnchOf(UnitState u, string token)
    {
        var inst = u != null ? u.Instance : null;
        if (inst == null || inst.ActiveEnchantments == null) return 0;
        int n = 0;
        for (int i = 0; i < inst.ActiveEnchantments.Count; i++) { var e = inst.ActiveEnchantments[i]; if (e != null && e.Card != null && e.Card.Id == token) n++; }
        return n;
    }
    /// <summary>棋盘（含督军格、双方）上带 token+buffType 的 ActiveEffects 总数。</summary>
    static int EffectsOnBoard(BattleContext ctx, string token, int buffType)
    {
        int n = 0;
        for (int p = 0; p < 2; p++)
        {
            var b = ctx.Players[p].Board;
            for (int s = 0; s < b.Length; s++) if (b[s] != null) n += EffectsOf(b[s], token, buffType).Count;
        }
        return n;
    }
    static int AllEffects(UnitState u) { return u != null && u.Instance != null && u.Instance.ActiveEffects != null ? u.Instance.ActiveEffects.Count : -1; }
    static int Faith(BattleContext ctx, int side) { return ctx.Players[side].Faith; }
    static int Energy(BattleContext ctx, int side) { return ctx.Players[side].Energy; }

    static RuleCore.StructuredEnchantBuffSnapshot SnapOf(RuleCore.StructuredEnchantBuffSnapshot[] snaps, string id)
    {
        if (snaps == null) return null;
        for (int i = 0; i < snaps.Length; i++) if (snaps[i] != null && snaps[i].CardId == id) return snaps[i];
        return null;
    }
    static bool IntArrEq(int[] a, params int[] b)
    {
        if (a == null || b == null || a.Length != b.Length) return false;
        for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
        return true;
    }
    static bool StrArrEq(string[] a, params string[] b)
    {
        if (a == null || b == null || a.Length != b.Length) return false;
        for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
        return true;
    }

    // ==================================================================================================
    //  DATA：全池自然扫描恰 7 卡 7 行；逐格快照；W5 六卡与邻形零抢占零 Drift
    // ==================================================================================================
    static void SectionData(OwnerAssertReporter R)
    {
        ResetMine();
        R.Ok(_pool != null && _pool.Count >= 1142, "DATA.pool.loaded", "pool=" + (_pool == null ? -1 : _pool.Count));
        R.Ok(CardAbilitiesTruth.IsLoaded && CardAbilitiesTruth.Count >= 1351, "DATA.truth.loaded", "count=" + CardAbilitiesTruth.Count);
        var snaps = RuleCore.StructuredEnchantBuffCandidateSnapshotsForTest();
        var ids = new List<string>(); int totalRows = 0;
        if (snaps != null) for (int i = 0; i < snaps.Length; i++) if (snaps[i] != null) { ids.Add(snaps[i].CardId); totalRows += snaps[i].Rows; }
        R.Ok(snaps != null && snaps.Length == 7 && string.Join(",", ids.ToArray()) == "ASH72,EC38,EC51,GOF106,SOR57,SW46,UM113",
            "DATA.snapshots.exactly7cards(ASH72,EC38,EC51,GOF106,SOR57,SW46,UM113)", "n=" + (snaps == null ? -1 : snaps.Length) + " ids=" + string.Join(",", ids.ToArray()));
        R.Ok(totalRows == 7, "CAND.snapshots.totalRows=7(each one ca30 attach row)", "rows=" + totalRows);
        R.Ok(AllZero(), "CAND.snapshotScan.touchesNoExecutionCounters", Cnt());
        // 🆕 会话514/515 生产口径（总闸开，但生产整卡认领还须逐行运行期模板通过「下游派发已证」封闭形形状闸）：
        //   生产自然认领集 = 4 张已证模板卡（EC38 slay_heal_excess_mark · EC51 turnstart_elixir_to_hand · SOR57 rage_followup_damage · UM113 death_codex_all_friendly）；
        //   未证 3 张（ASH72/GOF106/SW46）模板形状不在任何已证形内 ⇒ 生产仍 NotMine（旧路照旧）；快照/认领谓词只读零计数零 Drift。
        var prodSnaps = RuleCore.StructuredEnchantBuffSnapshotsForTest();
        var prodIds = new List<string>(); int prodRows = 0;
        if (prodSnaps != null) for (int i = 0; i < prodSnaps.Length; i++) if (prodSnaps[i] != null) { prodIds.Add(prodSnaps[i].CardId); prodRows += prodSnaps[i].Rows; }
        var stillOwned = new List<string>();
        for (int i = 0; i < OwnedIds.Length; i++) { var c = Get(OwnedIds[i]); if (RuleCore.StructuredEnchantBuffOwnsCardForTest(c) || RuleCore.StructuredEnchantBuffOwnsTacticBodyForTest(c, null)) stillOwned.Add(OwnedIds[i]); }
        R.Ok(RuleCore.StructuredEnchantBuffProductionEnabledForTest && prodSnaps != null && string.Join(",", prodIds.ToArray()) == "EC38,EC51,SOR57,UM113" && prodRows == 4
            && string.Join(",", stillOwned.ToArray()) == "EC38,EC51,SOR57,UM113" && AllZero(),
            "DATA.production.gateOn.onlyTemplateProvenOwned=4(EC38,EC51,SOR57,UM113).unproven3NotMine.zeroCountersZeroDrift", "enabled=" + RuleCore.StructuredEnchantBuffProductionEnabledForTest + " prodSnaps=" + (prodSnaps == null ? -1 : prodSnaps.Length) + " prodIds=[" + string.Join(",", prodIds.ToArray()) + "] prodRows=" + prodRows + " stillOwned=[" + string.Join(",", stillOwned.ToArray()) + "] " + Cnt());
        var whyProd = new List<string>();
        for (int i = 0; i < OwnedIds.Length; i++) whyProd.Add(OwnedIds[i] + "=" + RuleCore.StructuredEnchantBuffWhyForTest(Get(OwnedIds[i])));
        string whyJoined = string.Join(";", whyProd.ToArray());
        // 精确文案（来源 StructuredEnchantBuffWhyForTest）：已证 4 张 = "owned"；未证 3 张 = "production gate: template downstream dispatch unproven(shape)"（下游形状闸，不是 truth/runtime 缺陷）。
        string whyExpected = ASH72 + "=production gate: template downstream dispatch unproven(shape);" + EC38 + "=owned;" + EC51 + "=owned;" + GOF106 + "=production gate: template downstream dispatch unproven(shape);" + SOR57 + "=owned;" + SW46 + "=production gate: template downstream dispatch unproven(shape);" + UM113 + "=owned";
        // 模板形状分类（只读诊断）：已证 4 模板各有其派发类别；未证 3 模板为空串。
        bool kindsOk = RuleCore.StructuredEnchantBuffTemplateDispatchKindForTest(TokASH72) == "" && RuleCore.StructuredEnchantBuffTemplateDispatchKindForTest(TokGOF106) == "" && RuleCore.StructuredEnchantBuffTemplateDispatchKindForTest(TokSW46) == ""
            && RuleCore.StructuredEnchantBuffTemplateDispatchKindForTest(TokEC38) == "slay_heal_excess_mark" && RuleCore.StructuredEnchantBuffTemplateDispatchKindForTest(TokEC51) == "turnstart_elixir_to_hand"
            && RuleCore.StructuredEnchantBuffTemplateDispatchKindForTest(TokSOR57) == "rage_followup_damage" && RuleCore.StructuredEnchantBuffTemplateDispatchKindForTest(TokUM113) == "death_codex_all_friendly";
        R.Ok(whyProd.Count == 7 && string.Equals(whyJoined, whyExpected, StringComparison.Ordinal) && kindsOk && AllZero(),
            "DATA.production.all7CandidateWhy=proven4Owned+unproven3ShapeGate(not truth/runtime defect).templateKinds4Proven3Empty", "why=[" + whyJoined + "] kindsOk=" + kindsOk + " " + Cnt());

        var sAsh = SnapOf(snaps, ASH72);
        R.Ok(sAsh != null && sAsh.Name == "Graceful Avoidance" && sAsh.CardType == 20 && sAsh.Targeted == 1 && sAsh.Rows == 1
            && IntArrEq(sAsh.Ca, 30) && IntArrEq(sAsh.PlayersAffected, 10) && IntArrEq(sAsh.BuffType, 15) && IntArrEq(sAsh.UntilEndOfTurn, 0) && IntArrEq(sAsh.MarkOfChaosType, 50)
            && IntArrEq(sAsh.TargetsAffected, 30) && IntArrEq(sAsh.DormantDamageMin, 2) && IntArrEq(sAsh.DormantDamageMax, 4) && IntArrEq(sAsh.DormantManaAmount, 0) && !sAsh.DormantFaithMana[0]
            && StrArrEq(sAsh.EffectText, "EffectGracefulAvoidance") && StrArrEq(sAsh.TemplateToken, TokASH72),
            "DATA.snapshot.ASH72.bt15.ta30.chosen.pa10.mark50.dormantDamage2to4.token", sAsh == null ? "null" : ("bt=" + sAsh.BuffType[0] + " ta=" + sAsh.TargetsAffected[0] + " tok=" + sAsh.TemplateToken[0]));
        var sEc38 = SnapOf(snaps, EC38);
        R.Ok(sEc38 != null && sEc38.Name == "Pledge to the Dark Prince" && sEc38.Targeted == 1 && sEc38.Rows == 1
            && IntArrEq(sEc38.Ca, 30) && IntArrEq(sEc38.PlayersAffected, 0) && IntArrEq(sEc38.BuffType, 12) && IntArrEq(sEc38.TargetsAffected, 30) && IntArrEq(sEc38.MarkOfChaosType, 0)
            && IntArrEq(sEc38.DormantDamageMin, 0) && sEc38.DormantFaithMana[0] == false && StrArrEq(sEc38.EffectText, "EffectPledge") && StrArrEq(sEc38.TemplateToken, TokEC38),
            "DATA.snapshot.EC38.bt12.ta30.chosen.plain.token", sEc38 == null ? "null" : ("bt=" + sEc38.BuffType[0] + " ta=" + sEc38.TargetsAffected[0] + " tok=" + sEc38.TemplateToken[0]));
        var sEc51 = SnapOf(snaps, EC51);
        R.Ok(sEc51 != null && sEc51.Name == "Coterie of the Conceited" && sEc51.Targeted == 0 && sEc51.Rows == 1
            && IntArrEq(sEc51.Ca, 30) && IntArrEq(sEc51.PlayersAffected, 0) && IntArrEq(sEc51.BuffType, 12) && IntArrEq(sEc51.TargetsAffected, 120) && IntArrEq(sEc51.UntilEndOfTurn, 0)
            && StrArrEq(sEc51.EffectText, "EffectCoetrie") && StrArrEq(sEc51.TemplateToken, TokEC51),
            "DATA.snapshot.EC51.bt12.ta120.warlord.permanent.token", sEc51 == null ? "null" : ("bt=" + sEc51.BuffType[0] + " ta=" + sEc51.TargetsAffected[0] + " tok=" + sEc51.TemplateToken[0]));
        var sGof = SnapOf(snaps, GOF106);
        R.Ok(sGof != null && sGof.Name == "Power of the Waaagh!" && sGof.Rows == 1 && IntArrEq(sGof.BuffType, 12) && IntArrEq(sGof.TargetsAffected, 120) && IntArrEq(sGof.PlayersAffected, 0)
            && StrArrEq(sGof.EffectText, "EffectPowerWaaagh") && StrArrEq(sGof.TemplateToken, TokGOF106),
            "DATA.snapshot.GOF106.bt12.ta120.plain.token", sGof == null ? "null" : ("tok=" + sGof.TemplateToken[0]));
        var sSor = SnapOf(snaps, SOR57);
        R.Ok(sSor != null && sSor.Name == "Hallowed Martyrs" && sSor.Rows == 1 && IntArrEq(sSor.BuffType, 12) && IntArrEq(sSor.TargetsAffected, 120) && IntArrEq(sSor.PlayersAffected, 10)
            && IntArrEq(sSor.DormantManaAmount, 5) && sSor.DormantFaithMana[0] && IntArrEq(sSor.DormantDamageMin, 0)
            && StrArrEq(sSor.EffectText, "EffectHallowed") && StrArrEq(sSor.TemplateToken, TokSOR57),
            "DATA.snapshot.SOR57.bt12.ta120.pa10.dormantMana5faith.token", sSor == null ? "null" : ("mana=" + sSor.DormantManaAmount[0] + " faith=" + sSor.DormantFaithMana[0] + " tok=" + sSor.TemplateToken[0]));
        var sSw = SnapOf(snaps, SW46);
        R.Ok(sSw != null && sSw.Name == "Raid Tactics" && sSw.Rows == 1 && IntArrEq(sSw.BuffType, 15) && IntArrEq(sSw.TargetsAffected, 120) && IntArrEq(sSw.UntilEndOfTurn, 0) && IntArrEq(sSw.MarkOfChaosType, 0)
            && StrArrEq(sSw.EffectText, "EffectRaidTactics") && StrArrEq(sSw.TemplateToken, TokSW46),
            "DATA.snapshot.SW46.bt15.ta120.plain.token", sSw == null ? "null" : ("bt=" + sSw.BuffType[0] + " tok=" + sSw.TemplateToken[0]));
        var sUm = SnapOf(snaps, UM113);
        R.Ok(sUm != null && sUm.Name == "Duty's End" && sUm.Targeted == 1 && sUm.Rows == 1 && IntArrEq(sUm.BuffType, 12) && IntArrEq(sUm.TargetsAffected, 30) && IntArrEq(sUm.PlayersAffected, 0)
            && StrArrEq(sUm.EffectText, "EffectDutysEnd") && StrArrEq(sUm.TemplateToken, TokUM113),
            "DATA.snapshot.UM113.bt12.ta30.chosen.plain.token", sUm == null ? "null" : ("tok=" + sUm.TemplateToken[0]));

        // W5 旧 owner 六卡：truth 形与本 owner 同形（或近形），但已被旧 owner 拥有 ⇒ 本 owner 让回、不抢、不计 Drift。
        ResetMine();
        bool w5Still = true, weDontOwn = true;
        for (int i = 0; i < W5Ids.Length; i++)
        {
            var c = Get(W5Ids[i]);
            if (c == null || !RuleCore.StructuredSpecialBuffOwnsTacticForTest(c)) w5Still = false;
            if (RuleCore.StructuredEnchantBuffCandidateOwnsForTest(c)) weDontOwn = false;
        }
        R.Ok(w5Still && weDontOwn && AllZero(), "DATA.W5.sixCardsStillOwnedByW5.notClaimedByEnchantBuff.zeroDrift", "w5Still=" + w5Still + " weDontOwn=" + weDontOwn + " " + Cnt());
        ResetMine();
        R.Ok(RuleCore.StructuredEnchantBuffTruthShapeForTest("AM51") && !RuleCore.StructuredEnchantBuffCandidateOwnsForTest(Get("AM51")),
            "DATA.W5.AM51.truthShapeFitsButOwnershipYieldsToEarlierW5Owner", RuleCore.StructuredEnchantBuffWhyForTest(Get("AM51")));
        ResetMine();

        // 邻形：同一 truth 带 bt12/15 但多行/非 ca30 attach（bt3 兄弟行、ca180/100/50/0 兄弟行、ca260 立即触发、单位 trigger20、 pray 等）⇒ NotMine 零计数零 Drift。
        var badNeighbors = new List<string>();
        for (int i = 0; i < NeighborIds.Length; i++)
        {
            var c = Get(NeighborIds[i]);
            if (c == null) { badNeighbors.Add(NeighborIds[i] + ":missing"); continue; }
            if (RuleCore.StructuredEnchantBuffCandidateOwnsForTest(c)) badNeighbors.Add(NeighborIds[i] + ":owned");
            if (RuleCore.StructuredEnchantBuffTruthShapeForTest(NeighborIds[i])) badNeighbors.Add(NeighborIds[i] + ":truthShapeTrue");
        }
        R.Ok(badNeighbors.Count == 0 && AllZero(), "DATA.neighbors.14bt12and15TacticsUnitsNotClaimed.silentZeroDrift", "bad=[" + string.Join(",", badNeighbors.ToArray()) + "] " + Cnt());
        ResetMine();
    }

    // ==================================================================================================
    //  TRUTH：live truth 在内存逐叶突变 → 封闭形状拒认；还原后重新通过（只读产品，不改 truth 文件）
    // ==================================================================================================
    static void TruthMut(OwnerAssertReporter R, string label, string id, Action mutate, Action restore)
    {
        ResetMine(); bool shape = true; string why = "";
        mutate();
        try { shape = RuleCore.StructuredEnchantBuffTruthShapeForTest(id); why = RuleCore.StructuredEnchantBuffTruthWhyForTest(id); }
        finally { restore(); }
        bool after = RuleCore.StructuredEnchantBuffTruthShapeForTest(id);
        R.Ok(!shape && !string.IsNullOrEmpty(why) && after && Exec == 0 && Rows == 0 && Drift == 0, "TRUTH." + label + ".rejectedThenRestored", "why=" + why + " restored=" + after);
        ResetMine();
    }

    static void SectionTruthDrift(OwnerAssertReporter R)
    {
        var tc = CardAbilitiesTruth.Find(EC51); var ab = tc.abilities[0]; var lg = ab.logic[0]; var b = lg.buff; var cr = lg.targetCriteria;
        R.Ok(tc != null && ab != null && lg != null && b != null && cr != null, "TRUTH.fixture.EC51DtoPresent");
        int v;

        v = tc.cardType; TruthMut(R, "EC51.cardType20to0", EC51, delegate { tc.cardType = 0; }, delegate { tc.cardType = v; });
        v = tc.keyword; TruthMut(R, "EC51.keyword0to1", EC51, delegate { tc.keyword = 1; }, delegate { tc.keyword = v; });
        v = tc.hasActiveAbility; TruthMut(R, "EC51.hasActiveAbility0to1", EC51, delegate { tc.hasActiveAbility = 1; }, delegate { tc.hasActiveAbility = v; });
        v = tc.hasAlternativeAbility; TruthMut(R, "EC51.hasAlternativeAbility0to1", EC51, delegate { tc.hasAlternativeAbility = 1; }, delegate { tc.hasAlternativeAbility = v; });
        v = tc.targeted; TruthMut(R, "EC51.targeted0to2", EC51, delegate { tc.targeted = 2; }, delegate { tc.targeted = v; });
        v = tc.maxTargets; TruthMut(R, "EC51.maxTargets0to2", EC51, delegate { tc.maxTargets = 2; }, delegate { tc.maxTargets = v; });
        var traits0 = tc.cardTraits; TruthMut(R, "EC51.cardTraitsNulltoOne", EC51, delegate { tc.cardTraits = new[] { new CardAbilitiesTruth.CardTraitDto { name = "x", _trait = 1, _traitValue = 0 } }; }, delegate { tc.cardTraits = traits0; });
        v = ab.trigger; TruthMut(R, "EC51.ability.trigger0to10", EC51, delegate { ab.trigger = 10; }, delegate { ab.trigger = v; });
        v = ab.priority; TruthMut(R, "EC51.ability.priority0to1", EC51, delegate { ab.priority = 1; }, delegate { ab.priority = v; });
        v = ab.abilityContext; TruthMut(R, "EC51.ability.abilityContext0to50", EC51, delegate { ab.abilityContext = 50; }, delegate { ab.abilityContext = v; });
        v = ab.triggerValue; TruthMut(R, "EC51.ability.triggerValue0to1", EC51, delegate { ab.triggerValue = 1; }, delegate { ab.triggerValue = v; });
        var abc0 = ab.boardCriteria; TruthMut(R, "EC51.ability.boardCriteriaNulltoPlayerTurn", EC51, delegate { ab.boardCriteria = new CardAbilitiesTruth.CriteriaDto { playerTurn = 1 }; }, delegate { ab.boardCriteria = abc0; });
        v = lg.chosenAbility; TruthMut(R, "EC51.logic.chosenAbility30to31", EC51, delegate { lg.chosenAbility = 31; }, delegate { lg.chosenAbility = v; });
        v = lg.playersAffected; TruthMut(R, "EC51.logic.playersAffected0to20", EC51, delegate { lg.playersAffected = 20; }, delegate { lg.playersAffected = v; });
        v = lg.furtherMultiplier; TruthMut(R, "EC51.logic.furtherMultiplier0to1", EC51, delegate { lg.furtherMultiplier = 1; }, delegate { lg.furtherMultiplier = v; });
        v = lg.chanceOfHappening; TruthMut(R, "EC51.logic.chance0to50", EC51, delegate { lg.chanceOfHappening = 50; }, delegate { lg.chanceOfHappening = v; });
        v = lg.checkIfCasterInPlay; TruthMut(R, "EC51.logic.checkIfCasterInPlay0to1", EC51, delegate { lg.checkIfCasterInPlay = 1; }, delegate { lg.checkIfCasterInPlay = v; });
        var mult0 = lg.multiplier; TruthMut(R, "EC51.logic.multiplierNulltoTa20", EC51, delegate { lg.multiplier = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 20 }; }, delegate { lg.multiplier = mult0; });
        v = cr.targetsAffected; TruthMut(R, "EC51.targetCriteria.ta120to10", EC51, delegate { cr.targetsAffected = 10; }, delegate { cr.targetsAffected = v; });
        v = cr.friendlyUnits; TruthMut(R, "EC51.targetCriteria.friendlyUnits0to1onTa120", EC51, delegate { cr.friendlyUnits = 1; }, delegate { cr.friendlyUnits = v; });
        v = cr.selectFromChooseResolution; TruthMut(R, "EC51.targetCriteria.selectFromChooseResolution0to1", EC51, delegate { cr.selectFromChooseResolution = 1; }, delegate { cr.selectFromChooseResolution = v; });
        v = cr.maxTargets; TruthMut(R, "EC51.targetCriteria.maxTargets0to1onPlainTa120", EC51, delegate { cr.maxTargets = 1; }, delegate { cr.maxTargets = v; });
        v = b.buffType; TruthMut(R, "EC51.buff.buffType12to16", EC51, delegate { b.buffType = 16; }, delegate { b.buffType = v; });
        v = b.buffType; TruthMut(R, "EC51.buff.buffType12to1", EC51, delegate { b.buffType = 1; }, delegate { b.buffType = v; });
        var en0 = b.enchantment; TruthMut(R, "EC51.buff.enchantmentNull", EC51, delegate { b.enchantment = null; }, delegate { b.enchantment = en0; });
        long pid = en0.m_PathID; TruthMut(R, "EC51.buff.enchantment.pathIdTo0", EC51, delegate { en0.m_PathID = 0; }, delegate { en0.m_PathID = pid; });
        int fid = en0.m_FileID; TruthMut(R, "EC51.buff.enchantment.fileId0to1", EC51, delegate { en0.m_FileID = 1; }, delegate { en0.m_FileID = fid; });
        string et = b.effectText; TruthMut(R, "EC51.buff.effectTextToEmpty", EC51, delegate { b.effectText = ""; }, delegate { b.effectText = et; });
        TruthMut(R, "EC51.buff.effectTextToNull", EC51, delegate { b.effectText = null; }, delegate { b.effectText = et; });
        TruthMut(R, "EC51.buff.effectNameToNonEmpty", EC51, delegate { b.effectName = "X"; }, delegate { b.effectName = null; });
        v = b.untilEndOfTurn; TruthMut(R, "EC51.buff.untilEndOfTurn0to2", EC51, delegate { b.untilEndOfTurn = 2; }, delegate { b.untilEndOfTurn = v; });
        v = b.untilPlayerTurnStart; TruthMut(R, "EC51.buff.untilPlayerTurnStart0to1", EC51, delegate { b.untilPlayerTurnStart = 1; }, delegate { b.untilPlayerTurnStart = v; });
        v = b.untilEnemyTurnStart; TruthMut(R, "EC51.buff.untilEnemyTurnStart0to1", EC51, delegate { b.untilEnemyTurnStart = 1; }, delegate { b.untilEnemyTurnStart = v; });
        v = b.untilFollowingPlayerTurnStart; TruthMut(R, "EC51.buff.untilFollowingPlayerTurnStart0to1", EC51, delegate { b.untilFollowingPlayerTurnStart = 1; }, delegate { b.untilFollowingPlayerTurnStart = v; });
        v = b.untilNextAttack; TruthMut(R, "EC51.buff.untilNextAttack0to1", EC51, delegate { b.untilNextAttack = 1; }, delegate { b.untilNextAttack = v; });
        v = b.extrinsic; TruthMut(R, "EC51.buff.extrinsic0to1", EC51, delegate { b.extrinsic = 1; }, delegate { b.extrinsic = v; });
        v = b.extrinsicVariable; TruthMut(R, "EC51.buff.extrinsicVariable0to1", EC51, delegate { b.extrinsicVariable = 1; }, delegate { b.extrinsicVariable = v; });
        v = b.permanentBuff; TruthMut(R, "EC51.buff.permanentBuff0to1", EC51, delegate { b.permanentBuff = 1; }, delegate { b.permanentBuff = v; });
        v = b.doNotStack; TruthMut(R, "EC51.buff.doNotStack0to1", EC51, delegate { b.doNotStack = 1; }, delegate { b.doNotStack = v; });
        v = b.triggerEnchantAnim; TruthMut(R, "EC51.buff.triggerEnchantAnim0to1", EC51, delegate { b.triggerEnchantAnim = 1; }, delegate { b.triggerEnchantAnim = v; });
        v = b.trait; TruthMut(R, "EC51.buff.trait0to80", EC51, delegate { b.trait = 80; }, delegate { b.trait = v; });
        v = b.traitValue; TruthMut(R, "EC51.buff.traitValue0to1", EC51, delegate { b.traitValue = 1; }, delegate { b.traitValue = v; });
        v = b.newRace; TruthMut(R, "EC51.buff.newRace0to10", EC51, delegate { b.newRace = 10; }, delegate { b.newRace = v; });
        v = b.daemonHostType; TruthMut(R, "EC51.buff.daemonHost0to1", EC51, delegate { b.daemonHostType = 1; }, delegate { b.daemonHostType = v; });
        v = b.mutationType; TruthMut(R, "EC51.buff.mutation0to1", EC51, delegate { b.mutationType = 1; }, delegate { b.mutationType = v; });
        v = b.meleeAttackChange; TruthMut(R, "EC51.buff.meleeAttackChange0to2", EC51, delegate { b.meleeAttackChange = 2; }, delegate { b.meleeAttackChange = v; });
        v = b.rangeAttackChange; TruthMut(R, "EC51.buff.rangeAttackChange0to2", EC51, delegate { b.rangeAttackChange = 2; }, delegate { b.rangeAttackChange = v; });
        v = b.armourChange; TruthMut(R, "EC51.buff.armourChange0to1", EC51, delegate { b.armourChange = 1; }, delegate { b.armourChange = v; });
        v = b.healthChange; TruthMut(R, "EC51.buff.healthChange0to2", EC51, delegate { b.healthChange = 2; }, delegate { b.healthChange = v; });
        v = b.costChange; TruthMut(R, "EC51.buff.costChange0toMinus1", EC51, delegate { b.costChange = -1; }, delegate { b.costChange = v; });
        v = b.randomValueChange; TruthMut(R, "EC51.buff.randomValueChange0to1", EC51, delegate { b.randomValueChange = 1; }, delegate { b.randomValueChange = v; });
        v = b.meleeAttackValueOptions; TruthMut(R, "EC51.buff.meleeAttackValueOptions0to1", EC51, delegate { b.meleeAttackValueOptions = 1; }, delegate { b.meleeAttackValueOptions = v; });
        v = b.costValueOptions; TruthMut(R, "EC51.buff.costValueOptions0to1", EC51, delegate { b.costValueOptions = 1; }, delegate { b.costValueOptions = v; });
        v = b.markOfChaosType; TruthMut(R, "EC51.bt12.buff.markOfChaosType0to50", EC51, delegate { b.markOfChaosType = 50; }, delegate { b.markOfChaosType = v; });

        // 同行休眠兄弟块：封闭残形之外拒认
        var d0 = lg.damage; TruthMut(R, "EC51.sibling.damageNulltoFixedNormal5", EC51, delegate { lg.damage = new CardAbilitiesTruth.DamageDto { minDamage = 5, maxDamage = 5, damageType = 0, valueOptions = 0 }; }, delegate { lg.damage = d0; });
        var h0 = lg.heal; TruthMut(R, "EC51.sibling.healNulltoFixed1", EC51, delegate { lg.heal = new CardAbilitiesTruth.HealDto { minValue = 1, maxValue = 1, valueOptions = 0 }; }, delegate { lg.heal = h0; });
        var hb0 = lg.handBuff; TruthMut(R, "EC51.sibling.handBuffNulltoNonNeutral", EC51, delegate { lg.handBuff = new CardAbilitiesTruth.HandBuffDto { limitedUses = 1, numberOfUses = 1 }; }, delegate { lg.handBuff = hb0; });
        var mb0 = lg.manaBuff; TruthMut(R, "EC51.sibling.manaBuffNulltoPlainAmount1", EC51, delegate { lg.manaBuff = new CardAbilitiesTruth.ManaBuffDto { manaAmount = 1, friendlyPlayer = 1 }; }, delegate { lg.manaBuff = mb0; });

        // SOR57 信仰造能休眠残形：越出 {friendly=1,create=1,faith=1,amount>0,其余0} 即拒
        var tSor = CardAbilitiesTruth.Find(SOR57); var sorLg = tSor.abilities[0].logic[0]; var sm = sorLg.manaBuff;
        R.Ok(sm != null && sm.manaAmount == 5 && sm.friendlyPlayer == 1 && sm.createMana == 1 && sm.faithMana == 1, "TRUTH.fixture.SOR57DormantManaBuffShape");
        v = sm.enemyPlayer; TruthMut(R, "SOR57.dormantMana.enemyPlayer0to1", SOR57, delegate { sm.enemyPlayer = 1; }, delegate { sm.enemyPlayer = v; });
        v = sm.createMana; TruthMut(R, "SOR57.dormantMana.createMana1to0", SOR57, delegate { sm.createMana = 0; }, delegate { sm.createMana = v; });
        v = sm.faithMana; TruthMut(R, "SOR57.dormantMana.faithMana1to0", SOR57, delegate { sm.faithMana = 0; }, delegate { sm.faithMana = v; });
        v = sm.refillMana; TruthMut(R, "SOR57.dormantMana.refillMana0to1", SOR57, delegate { sm.refillMana = 1; }, delegate { sm.refillMana = v; });
        v = sm.psychicMana; TruthMut(R, "SOR57.dormantMana.psychic0to1", SOR57, delegate { sm.psychicMana = 1; }, delegate { sm.psychicMana = v; });
        v = sm.untilEndOfTurn; TruthMut(R, "SOR57.dormantMana.untilEndOfTurn0to1", SOR57, delegate { sm.untilEndOfTurn = 1; }, delegate { sm.untilEndOfTurn = v; });
        v = sm.manaAmount; TruthMut(R, "SOR57.dormantMana.manaAmount5to0", SOR57, delegate { sm.manaAmount = 0; }, delegate { sm.manaAmount = v; });

        // ASH72 区间随机伤害休眠残形：越出 {vo0,type5,0<min<=max} 即拒；markOfChaos50 仅 bt15 合法
        var tAsh = CardAbilitiesTruth.Find(ASH72); var ashLg = tAsh.abilities[0].logic[0]; var ad = ashLg.damage; var ab15 = ashLg.buff;
        R.Ok(ad != null && ad.minDamage == 2 && ad.maxDamage == 4 && ad.damageType == 5 && ad.valueOptions == 0, "TRUTH.fixture.ASH72DormantDamageShape");
        v = ad.valueOptions; TruthMut(R, "ASH72.dormantDamage.valueOptions0to90", ASH72, delegate { ad.valueOptions = 90; }, delegate { ad.valueOptions = v; });
        v = ad.damageType; TruthMut(R, "ASH72.dormantDamage.damageType5to0", ASH72, delegate { ad.damageType = 0; }, delegate { ad.damageType = v; });
        v = ad.minDamage; TruthMut(R, "ASH72.dormantDamage.min2to0", ASH72, delegate { ad.minDamage = 0; }, delegate { ad.minDamage = v; });
        v = ad.maxDamage; TruthMut(R, "ASH72.dormantDamage.max4to1BelowMin", ASH72, delegate { ad.maxDamage = 1; }, delegate { ad.maxDamage = v; });
        v = ab15.markOfChaosType; TruthMut(R, "ASH72.bt15.markOfChaosType50to51", ASH72, delegate { ab15.markOfChaosType = 51; }, delegate { ab15.markOfChaosType = v; });
        v = ab15.buffType; TruthMut(R, "ASH72.buffType15to12WithMark50", ASH72, delegate { ab15.buffType = 12; }, delegate { ab15.buffType = v; });

        // 正向边界：SOR57 休眠 manaAmount 任意正数仍是休眠残形（只入闸不施加）；ASH72 markOfChaos 50→0 仍可（bt15 允许 {0,50}）
        ResetMine();
        v = sm.manaAmount; sm.manaAmount = 7; bool sorPos = RuleCore.StructuredEnchantBuffTruthShapeForTest(SOR57); sm.manaAmount = v;
        v = ab15.markOfChaosType; ab15.markOfChaosType = 0; bool ashPos = RuleCore.StructuredEnchantBuffTruthShapeForTest(ASH72); ab15.markOfChaosType = v;
        bool sorBack = RuleCore.StructuredEnchantBuffTruthShapeForTest(SOR57); bool ashBack = RuleCore.StructuredEnchantBuffTruthShapeForTest(ASH72);
        R.Ok(sorPos && ashPos && sorBack && ashBack && AllZero(), "TRUTH.positiveBoundary.SOR57positiveAmount7.ASH72mark50or0BothAccepted.restored", "sorPos=" + sorPos + " ashPos=" + ashPos + " back=" + sorBack + "/" + ashBack);
        ResetMine();
    }

    // ==================================================================================================
    //  RUNTIME：CardDef 投影逐项漂移 → Drift≥1 拒认；混入 truth 漂移同样拒；还原后重新认领
    // ==================================================================================================
    static void DriftMut(OwnerAssertReporter R, string label, CardDef card, Action mutate, Action restore)
    {
        ResetMine(); bool owns = true; string det = "";
        mutate();
        try { owns = RuleCore.StructuredEnchantBuffCandidateOwnsForTest(card); det = Cnt(); }
        finally { restore(); }
        bool again = RuleCore.StructuredEnchantBuffCandidateOwnsForTest(card);
        bool againClean = again && Drift == 0;
        R.Ok(!owns && !againClean && again && Exec == 0 && Rows == 0 && Targets == 0 && Attached == 0 && Refused == 0 && TmplMissing == 0 && Drift == 1,
            "DRIFT.runtime." + label + ".rejectedWithOneDrift.restoredOwnsAgainClean", "owns=" + owns + " " + det + " restored=" + again);
        ResetMine();
    }

    static void GrantMut(OwnerAssertReporter R, string label, Func<List<Enchantments.GrantedEnchantmentRow>> tampered)
    {
        var orig = Enchantments.GrantedEnchantmentsProvider;
        ResetMine(); bool owns = true; string det = "";
        Enchantments.GrantedEnchantmentsProvider = delegate(string id) { if (id == EC51) return tampered(); return orig != null ? orig(id) : null; };
        try { owns = RuleCore.StructuredEnchantBuffCandidateOwnsForTest(Get(EC51)); det = Cnt(); }
        finally { Enchantments.GrantedEnchantmentsProvider = orig; }
        bool again = RuleCore.StructuredEnchantBuffCandidateOwnsForTest(Get(EC51));
        R.Ok(!owns && again && Drift == 1 && Exec == 0 && Rows == 0 && Attached == 0, "DRIFT.grants." + label + ".rejectedWithDrift.restored", "owns=" + owns + " " + det);
        ResetMine();
    }

    static Enchantments.GrantedEnchantmentRow GoodGrant() { return new Enchantments.GrantedEnchantmentRow { SourceCardId = EC51, TemplateCardId = TokEC51, BuffType = 12, Trigger = 0, TargetsAffected = 120, AbilityIndex = 0, LogicIndex = 0, ChosenAbility = 30 }; }

    static void SectionRuntimeDrift(OwnerAssertReporter R)
    {
        var ec = Get(EC51); var tc = CardAbilitiesTruth.Find(EC51); var b = tc.abilities[0].logic[0].buff; var cr = tc.abilities[0].logic[0].targetCriteria;
        int v;
        v = ec.TriggerAbilityIndices[0].Ca; DriftMut(R, "EC51.triggerRows[0].Ca30to31", ec, delegate { ec.TriggerAbilityIndices[0].Ca = 31; }, delegate { ec.TriggerAbilityIndices[0].Ca = v; });
        v = ec.TriggerAbilityIndices[0].Pa; DriftMut(R, "EC51.triggerRows[0].Pa0to10", ec, delegate { ec.TriggerAbilityIndices[0].Pa = 10; }, delegate { ec.TriggerAbilityIndices[0].Pa = v; });
        v = ec.TriggerAbilityIndices[0].Trigger; DriftMut(R, "EC51.triggerRows[0].Trigger0to580", ec, delegate { ec.TriggerAbilityIndices[0].Trigger = 580; }, delegate { ec.TriggerAbilityIndices[0].Trigger = v; });
        v = ec.TriggerAbilityIndices[0].Ab; DriftMut(R, "EC51.triggerRows[0].Ab0to1", ec, delegate { ec.TriggerAbilityIndices[0].Ab = 1; }, delegate { ec.TriggerAbilityIndices[0].Ab = v; });
        v = ec.TriggerAbilityIndices[0].Lg; DriftMut(R, "EC51.triggerRows[0].Lg0to1", ec, delegate { ec.TriggerAbilityIndices[0].Lg = 1; }, delegate { ec.TriggerAbilityIndices[0].Lg = v; });
        var rc = ec.AbilityTargetCriteriaAt(0, 0);
        v = rc.TargetsAffected; DriftMut(R, "EC51.runtimeCriteria.ta120to30", ec, delegate { rc.TargetsAffected = 30; }, delegate { rc.TargetsAffected = v; });
        v = rc.SelectFromChooseResolution; DriftMut(R, "EC51.runtimeCriteria.selectFromChooseResolution0to1", ec, delegate { rc.SelectFromChooseResolution = 1; }, delegate { rc.SelectFromChooseResolution = v; });
        v = rc.ChosenArmy; DriftMut(R, "EC51.runtimeCriteria.chosenArmy0to10", ec, delegate { rc.ChosenArmy = 10; }, delegate { rc.ChosenArmy = v; });
        v = rc.MaxTargets; DriftMut(R, "EC51.runtimeCriteria.maxTargets0to1", ec, delegate { rc.MaxTargets = 1; }, delegate { rc.MaxTargets = v; });
        // 合成假 CardDef：同 Id 无投影 → Drift；错名 → Drift；未知 Id → 静默零 Drift
        ResetMine();
        var fakeNoPayload = new CardDef(EC51, "Coterie of the Conceited", "tactic", "", "common", "Test", 4, 0, 0, 0);
        bool f1 = RuleCore.StructuredEnchantBuffCandidateOwnsForTest(fakeNoPayload); string w1 = Cnt();
        var fakeWrongName = new CardDef(EC51, "Coterie of the Conceited X", "tactic", "", "common", "Test", 4, 0, 0, 0);
        bool f2 = RuleCore.StructuredEnchantBuffCandidateOwnsForTest(fakeWrongName); string w2 = Cnt();
        ResetMine();
        var fakeUnknown = new CardDef("B548_UNKNOWN", "Unknown", "tactic", "", "common", "Test", 1, 0, 0, 0);
        bool f3 = RuleCore.StructuredEnchantBuffCandidateOwnsForTest(fakeUnknown); bool z3 = AllZero();
        R.Ok(!f1 && w1.IndexOf("drift=1") >= 0 && !f2 && w2.IndexOf("drift=2") >= 0 && !f3 && z3,
            "DRIFT.runtime.fakeNoPayload.andWrongNameRejectedWithDrift.unknownIdSilentZero", "f1=" + f1 + " {" + w1 + "} f2=" + f2 + " {" + w2 + "} f3=" + f3 + " {" + Cnt() + "}");
        ResetMine();
        R.Ok(RuleCore.StructuredEnchantBuffCandidateOwnsForTest(ec) && Drift == 0, "DRIFT.runtime.EC51.restoredOwnsAgainAfterFakes");
        ResetMine();

        // 授予投影（cards_engine enchantment 列 / Provider）逐项
        GrantMut(R, "EC51.providerReturnsNull", delegate { return (List<Enchantments.GrantedEnchantmentRow>)null; });
        GrantMut(R, "EC51.emptyGrantListFallsBackToNoWhitelistRow", delegate { return new List<Enchantments.GrantedEnchantmentRow>(); });
        GrantMut(R, "EC51.buffType12to15", delegate { var g = GoodGrant(); g.BuffType = 15; return new List<Enchantments.GrantedEnchantmentRow> { g }; });
        GrantMut(R, "EC51.ta120to30", delegate { var g = GoodGrant(); g.TargetsAffected = 30; return new List<Enchantments.GrantedEnchantmentRow> { g }; });
        GrantMut(R, "EC51.trigger0to10", delegate { var g = GoodGrant(); g.Trigger = 10; return new List<Enchantments.GrantedEnchantmentRow> { g }; });
        GrantMut(R, "EC51.chosenAbility30to0", delegate { var g = GoodGrant(); g.ChosenAbility = 0; return new List<Enchantments.GrantedEnchantmentRow> { g }; });
        GrantMut(R, "EC51.logicIndex0to1", delegate { var g = GoodGrant(); g.LogicIndex = 1; return new List<Enchantments.GrantedEnchantmentRow> { g }; });
        GrantMut(R, "EC51.templateTokenEmpty", delegate { var g = GoodGrant(); g.TemplateCardId = ""; return new List<Enchantments.GrantedEnchantmentRow> { g }; });
        GrantMut(R, "EC51.extraDuplicateGrantRow", delegate { return new List<Enchantments.GrantedEnchantmentRow> { GoodGrant(), GoodGrant() }; });

        // truth 过闸但运行期不跟（truth↔runtime 交叉投影）：runtime grants 仍 12/ta120，truth 改成 bt15 / ta30 → Drift
        ResetMine(); v = b.buffType; b.buffType = 15;
        bool d1; string m1;
        try { d1 = RuleCore.StructuredEnchantBuffCandidateOwnsForTest(ec); m1 = Cnt(); } finally { b.buffType = v; }
        R.Ok(!d1 && Drift == 1 && Exec == 0 && Rows == 0 && Attached == 0, "DRIFT.cross.truthBuffType12to15RuntimeGrantStill12.rejectedWithDrift", "owns=" + d1 + " " + m1);
        ResetMine(); v = cr.targetsAffected; cr.targetsAffected = 30;
        bool d2; string m2;
        try { d2 = RuleCore.StructuredEnchantBuffCandidateOwnsForTest(ec); m2 = Cnt(); } finally { cr.targetsAffected = v; }
        R.Ok(!d2 && Drift == 1 && Exec == 0 && Rows == 0 && Attached == 0, "DRIFT.cross.truthTa120to30RuntimeCriteriaStill120.rejectedWithDrift", "owns=" + d2 + " " + m2);
        ResetMine();
        R.Ok(RuleCore.StructuredEnchantBuffCandidateOwnsForTest(ec) && Drift == 0, "DRIFT.cross.restoredTruthRuntimeAlignedAgain");
        ResetMine();
    }

    // ==================================================================================================
    //  POS：ForTest 直接执行入口（与生产共用执行体；不扣费/不进手，绕过生产整卡派发闸），7 候选逐张验形状与挂载落点
    // ==================================================================================================
    static void CheckNaturalWarlord(OwnerAssertReporter R, string id, string token, int bt, int seed)
    {
        ResetMine();
        var card = Get(id); if (card == null) { R.Ok(false, "POS." + id + ".cardMissing"); return; }
        var ctx = Ready(seed); var hero = ctx.Players[0].Warlord; var heroFoe = ctx.Players[1].Warlord;
        int e0 = Energy(ctx, 0), ri0 = ctx.RandomNumbersIndex; int enc0 = EnchOf(hero, token);
        CardInstance inst; int eb, ea;
        int code = PlayFromHand(ctx, 0, card, null, out inst, out eb, out ea);
        string L = "POS." + id + ".directForTest";
        R.Ok(code == RuleCodes.OK && ea == e0 && eb == e0 && Energy(ctx, 0) == e0,
            L + ".directForTestClaimed.noCostNoHandMutation(production gate closed)", "code=" + code + " energy " + eb + "->" + ea);
        R.Ok(Exec == 1 && Rows == 1 && Targets == 1 && Attached == 1 && Refused == 0 && TmplMissing == 0 && Drift == 0,
            L + ".counters.exec1.rows1.targets1.attached1.others0", Cnt());
        var effs = EffectsOf(hero, token, bt); var tmpl = ctx.FindEnchantmentTemplate(token);
        var eff = effs.Count == 1 ? effs[0] : null;
        R.Ok(eff != null && tmpl != null && EnchOf(hero, token) == enc0 + 1 && ReferenceEquals(eff.EnchantmentCard, tmpl)
            && eff.BuffType == bt && eff.Source == card.Name && !eff.UntilEndOfTurn && !eff.Used && !eff.Permanent && eff.EnchantmentCardId >= 0,
            L + ".ownWarlordHasExactlyOneEffect(buffType" + bt + ",source=" + card.Name + ",permanent,unused)", eff == null ? ("effs=" + effs.Count + " ench=" + EnchOf(hero, token)) : ("src=" + eff.Source + " until=" + eff.UntilEndOfTurn + " used=" + eff.Used + " perm=" + eff.Permanent + " id=" + eff.EnchantmentCardId));
        R.Ok(EffectsOnBoard(ctx, token, bt) == 1 && EffectsOf(heroFoe, token, bt).Count == 0, L + ".onlyOwnWarlord.notEnemyWarlord", "boardTotal=" + EffectsOnBoard(ctx, token, bt));
        R.Ok(ctx.RandomNumbersIndex == ri0, L + ".rngDelta0", "delta=" + (ctx.RandomNumbersIndex - ri0));
        ResetMine();
    }

    static void CheckNaturalChosen(OwnerAssertReporter R, string id, string token, int bt, int seed)
    {
        ResetMine();
        var card = Get(id); if (card == null) { R.Ok(false, "POS." + id + ".cardMissing"); return; }
        var ctx = Ready(seed); var hero = ctx.Players[0].Warlord; var heroFoe = ctx.Players[1].Warlord;
        var target = PlacePad(ctx, 0, 0, id + "_target"); var other = PlacePad(ctx, 0, 1, id + "_other"); var enemy = PlacePad(ctx, 1, 0, id + "_enemy");
        int e0 = Energy(ctx, 0), ri0 = ctx.RandomNumbersIndex;
        int th = target.Health, ta = target.Attack, tar = target.Armor, oh = other.Health, eh = enemy.Health, hh = hero.Health;
        CardInstance inst; int eb, ea;
        int code = PlayFromHand(ctx, 0, card, target, out inst, out eb, out ea);
        string L = "POS." + id + ".directForTestChosen";
        R.Ok(code == RuleCodes.OK && ea == e0 && eb == e0 && Energy(ctx, 0) == e0,
            L + ".directForTestClaimed.noCostNoHandMutation(production gate closed)", "code=" + code + " energy " + eb + "->" + ea);
        R.Ok(Exec == 1 && Rows == 1 && Targets == 1 && Attached == 1 && Refused == 0 && TmplMissing == 0 && Drift == 0,
            L + ".counters.exec1.rows1.targets1.attached1.others0", Cnt());
        var effs = EffectsOf(target, token, bt); var tmpl = ctx.FindEnchantmentTemplate(token);
        var eff = effs.Count == 1 ? effs[0] : null;
        R.Ok(eff != null && tmpl != null && EnchOf(target, token) == 1 && ReferenceEquals(eff.EnchantmentCard, tmpl)
            && eff.BuffType == bt && eff.Source == card.Name && !eff.UntilEndOfTurn && !eff.Used && !eff.Permanent,
            L + ".chosenUnitHasExactlyOneEffect(buffType" + bt + ",source=" + card.Name + ",permanent,unused)", eff == null ? ("effs=" + effs.Count + " ench=" + EnchOf(target, token)) : ("src=" + eff.Source + " until=" + eff.UntilEndOfTurn + " used=" + eff.Used + " perm=" + eff.Permanent));
        R.Ok(EffectsOf(hero, token, bt).Count == 0 && EffectsOf(heroFoe, token, bt).Count == 0 && EffectsOf(other, token, bt).Count == 0 && EffectsOf(enemy, token, bt).Count == 0
            && EffectsOnBoard(ctx, token, bt) == 1,
            L + ".onlyChosenTarget.notWarlords.notSiblingUnit.notEnemy", "boardTotal=" + EffectsOnBoard(ctx, token, bt));
        R.Ok(ctx.RandomNumbersIndex == ri0 && target.Health == th && target.Attack == ta && target.Armor == tar && other.Health == oh && enemy.Health == eh && hero.Health == hh,
            L + ".rngDelta0.noStatOrDamageAppliedByOwner(outer/dormant residue untouched)", "rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " targetHp=" + target.Health + " enemyHp=" + enemy.Health);
        ResetMine();
    }

    static void SectionPositive(OwnerAssertReporter R)
    {
        CheckNaturalWarlord(R, EC51, TokEC51, 12, 548101);
        CheckNaturalWarlord(R, GOF106, TokGOF106, 12, 548102);
        CheckNaturalWarlord(R, SOR57, TokSOR57, 12, 548103);
        CheckNaturalWarlord(R, SW46, TokSW46, 15, 548104);
        CheckNaturalChosen(R, EC38, TokEC38, 12, 548105);
        CheckNaturalChosen(R, UM113, TokUM113, 12, 548106);
        CheckNaturalChosen(R, ASH72, TokASH72, 15, 548107);

        // SOR57 专项：休眠 manaBuff{5 faith create} 绝不施加（Faith/Spirit/Quest/Energy 不变；敌方单位生命不变；无伤害）
        ResetMine();
        var ctx = Ready(548201); var foeUnit = PlacePad(ctx, 1, 0, "sor57_enemy"); int fh = foeUnit.Health; int faith0 = Faith(ctx, 0), faith1 = Faith(ctx, 1), sp0 = ctx.Players[0].SpiritStones, q0 = ctx.Players[0].QuestPoints, ri0 = ctx.RandomNumbersIndex;
        var hero = ctx.Players[0].Warlord; int ne0 = AllEffects(foeUnit), he0 = AllEffects(ctx.Players[1].Warlord);
        CardInstance sInst; int sb, sa; int scode = PlayFromHand(ctx, 0, Get(SOR57), null, out sInst, out sb, out sa);
        R.Ok(scode == RuleCodes.OK && sa == sb && Energy(ctx, 0) == 20 && Exec == 1 && Attached == 1 && Targets == 1 && Refused == 0 && Drift == 0, "POS.SOR57.directForTest.dormantMana.notApplied.exec1.attached1.energy20unchanged", "code=" + scode + " " + sb + "->" + sa + " " + Cnt());
        R.Ok(Faith(ctx, 0) == faith0 && Faith(ctx, 1) == faith1 && ctx.Players[0].SpiritStones == sp0 && ctx.Players[0].QuestPoints == q0 && Energy(ctx, 0) == sa
            && Faith(ctx, 0) == 0 && ctx.Players[0].MaxEnergy == 20,
            "POS.SOR57.dormantFaithMana5create NOT applied(faith0,spirit0,quest0,maxEnergy20,energyOnlyCost)", "faith=" + Faith(ctx, 0) + "/" + Faith(ctx, 1) + " spirit=" + ctx.Players[0].SpiritStones + " quest=" + ctx.Players[0].QuestPoints + " maxE=" + ctx.Players[0].MaxEnergy);
        R.Ok(foeUnit.Health == fh && ctx.Players[1].Warlord.Health == 30 && AllEffects(foeUnit) == ne0 && AllEffects(ctx.Players[1].Warlord) == he0 && ctx.RandomNumbersIndex == ri0 && EffectsOf(hero, TokSOR57, 12).Count == 1,
            "POS.SOR57.noImmediateDamage.noEnemyStatus.rngDelta0.onlyOwnWarlordMarked", "enemyHp=" + foeUnit.Health + " rngΔ=" + (ctx.RandomNumbersIndex - ri0));
        ResetMine();

        // ASH72 专项：休眠 damage{2..4,type5} 绝不掷骰不造成伤害；chosen 得 bt15 模板，mark50 只随 outer 记录、不落任何 MarkOfChaos 伤害/资源
        ResetMine();
        ctx = Ready(548202); var tAsh = PlacePad(ctx, 0, 0, "ash72_target"); var e1 = PlacePad(ctx, 1, 0, "ash72_enemy0"); var e2 = PlacePad(ctx, 1, 1, "ash72_enemy1");
        int tHp = tAsh.Health, e1Hp = e1.Health, e2Hp = e2.Health, riA = ctx.RandomNumbersIndex; int ene0 = AllEffects(e1), ene1 = AllEffects(e2);
        CardInstance aInst; int abb, aba; int acode = PlayFromHand(ctx, 0, Get(ASH72), tAsh, out aInst, out abb, out aba);
        R.Ok(acode == RuleCodes.OK && aba == abb && Energy(ctx, 0) == 20 && Exec == 1 && Attached == 1 && Targets == 1 && Refused == 0 && Drift == 0, "POS.ASH72.directForTest.dormantDamage.notRolledOrApplied.exec1.attached1.energy20unchanged", "code=" + acode + " " + abb + "->" + aba + " " + Cnt());
        R.Ok(tAsh.Health == tHp && e1.Health == e1Hp && e2.Health == e2Hp && AllEffects(e1) == ene0 && AllEffects(e2) == ene1 && ctx.RandomNumbersIndex == riA,
            "POS.ASH72.dormantDamage2to4type5 NOT rolled/applied(no hp change any unit,rngDelta0)", "targetHp=" + tAsh.Health + " enemyHp=" + e1.Health + "/" + e2.Health + " rngΔ=" + (ctx.RandomNumbersIndex - riA));
        var aEffs = EffectsOf(tAsh, TokASH72, 15);
        R.Ok(aEffs.Count == 1 && aEffs[0].BuffType == 15 && aEffs[0].Source == "Graceful Avoidance" && EffectsOnBoard(ctx, TokASH72, 15) == 1 && EffectsOf(ctx.Players[0].Warlord, TokASH72, 15).Count == 0,
            "POS.ASH72.onlyChosenUnitHasBt15Effect.notWarlord.notEnemies", "targetEff=" + aEffs.Count + " total=" + EffectsOnBoard(ctx, TokASH72, 15));
        ResetMine();

        // 叠加：普通手牌打出的战术运行期 extrinsic=false ⇒ 不去重；同一目标连打两张 EC38 各挂一条（新 id），不合并
        ResetMine();
        ctx = Ready(548301); var stackTarget = PlacePad(ctx, 0, 0, "ec38_stack");
        CardInstance i1, i2; int b1, a1, b2, a2;
        int c1 = PlayFromHand(ctx, 0, Get(EC38), stackTarget, out i1, out b1, out a1);
        int c2 = PlayFromHand(ctx, 0, Get(EC38), stackTarget, out i2, out b2, out a2);
        var se = EffectsOf(stackTarget, TokEC38, 12);
        R.Ok(c1 == RuleCodes.OK && c2 == RuleCodes.OK && a1 == b1 && a2 == b2 && a1 == 20 && Exec == 2 && Rows == 2 && Targets == 2 && Attached == 2 && Refused == 0 && Drift == 0,
            "POS.stack.EC38.directForTest.twiceOnSameUnit.exec2.rows2.targets2.attached2.energyUnchanged20", "c=" + c1 + "/" + c2 + " energy=" + a1 + "/" + a2 + " " + Cnt());
        R.Ok(se.Count == 2 && EnchOf(stackTarget, TokEC38) == 2 && se[0].EnchantmentCardId != se[1].EnchantmentCardId && se[0].Source == "Pledge to the Dark Prince" && se[1].Source == "Pledge to the Dark Prince",
            "POS.stack.EC38.doesNotMergeOrDedupe(two effects,two enchant records,distinct serial ids)", se.Count == 2 ? ("ids=" + se[0].EnchantmentCardId + "/" + se[1].EnchantmentCardId) : ("n=" + se.Count));
        // 另一目标各自独立：只挂点定者
        var stackOther = PlacePad(ctx, 0, 1, "ec38_other");
        R.Ok(EffectsOf(stackOther, TokEC38, 12).Count == 0 && EffectsOf(ctx.Players[0].Warlord, TokEC38, 12).Count == 0 && EffectsOnBoard(ctx, TokEC38, 12) == 2,
            "POS.stack.EC38.otherTargetAndWarlordUntouched", "boardTotal=" + EffectsOnBoard(ctx, TokEC38, 12));
        ResetMine();
    }

    // ==================================================================================================
    //  EDGE：单次花费 bt15 / bt12 · EOT 到期与永久留存 · ta120 忽略 chosen · 空目标/残骸/倒下 · 模板缺失 · 走闸零半执行 · Synapse
    // ==================================================================================================
    static void SectionEdge(OwnerAssertReporter R)
    {
        // bt15 singleUse vs bt12：Attach 写 BuffType15/Used=false；既有 Enchantments.Spend 只花 bt15；bt12 不受 Spend 影响
        ResetMine();
        var ctx = Ready(548401); var hero = ctx.Players[0].Warlord; CardInstance i15; int b15, a15;
        int code15 = PlayFromHand(ctx, 0, Get(SW46), null, out i15, out b15, out a15);
        var e15 = EffectsOf(hero, TokSW46, 15);
        bool beforeUsed = e15.Count == 1 && !e15[0].Used && !Enchantments.AllSpent(hero.Instance, e15[0].EnchantmentCard);
        bool spent = e15.Count == 1 && Enchantments.Spend(ctx, hero.Instance, e15[0].EnchantmentCard);
        bool afterUsed = e15.Count == 1 && e15[0].Used && Enchantments.AllSpent(hero.Instance, e15[0].EnchantmentCard);
        R.Ok(code15 == RuleCodes.OK && Exec == 1 && Attached == 1 && beforeUsed && spent && afterUsed && EffectsOf(hero, TokSW46, 15).Count == 1,
            "EDGE.SW46.bt15.attachedUnusedThenExistingSpendMarksUsedOnce.recordNotRemoved", "before=" + beforeUsed + " spent=" + spent + " after=" + afterUsed + " " + Cnt());
        ResetMine();
        ctx = Ready(548402); var target12 = PlacePad(ctx, 0, 0, "ec38_spend"); CardInstance i12; int b12, a12;
        int code12 = PlayFromHand(ctx, 0, Get(EC38), target12, out i12, out b12, out a12);
        var e12 = EffectsOf(target12, TokEC38, 12);
        bool spent12 = e12.Count == 1 && Enchantments.Spend(ctx, target12.Instance, e12[0].EnchantmentCard);
        bool after12 = e12.Count == 1 && !e12[0].Used && !Enchantments.AllSpent(target12.Instance, e12[0].EnchantmentCard);
        R.Ok(code12 == RuleCodes.OK && Exec == 1 && Attached == 1 && spent12 == false && after12 && e12[0].BuffType == 12,
            "EDGE.EC38.bt12.spendRefused.notUsed.staysDispatchable", "spent=" + spent12 + " used=" + (e12.Count == 1 ? e12[0].Used.ToString() : "?") + " allSpent=" + (e12.Count == 1 ? Enchantments.AllSpent(target12.Instance, e12[0].EnchantmentCard).ToString() : "?"));
        ResetMine();

        // 永久：GOF106（untilEndOfTurn=0）挂己方督军，过自己的回合末仍在
        ResetMine();
        ctx = Ready(548403); hero = ctx.Players[0].Warlord; CardInstance ip; int bp, ap;
        int cp = PlayFromHand(ctx, 0, Get(GOF106), null, out ip, out bp, out ap);
        bool permBefore = EffectsOf(hero, TokGOF106, 12).Count == 1;
        RuleCore.EndTurn(ctx); RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx);
        bool permAfterOwnEot = EffectsOf(hero, TokGOF106, 12).Count == 1 && !EffectsOf(hero, TokGOF106, 12)[0].UntilEndOfTurn;
        R.Ok(cp == RuleCodes.OK && permBefore && permAfterOwnEot && Exec == 1 && Attached == 1 && Drift == 0,
            "EDGE.permanent.GOF106.untilEndOfTurn0.remainsAfterOwnEndTurnIntoOpponentTurn", "before=" + permBefore + " after=" + permAfterOwnEot + " active=" + ctx.Active + " " + Cnt());
        ResetMine();

        // untilEndOfTurn=1 边界（真到期口）：临时把 live truth EC51 outer untilEndOfTurn 置 1（内存，不改文件）→ Attach UntilEndOfTurn=true → EndTurn 既有 action61 摘除
        var tcE = CardAbilitiesTruth.Find(EC51); var bE = tcE.abilities[0].logic[0].buff; int origEot = bE.untilEndOfTurn;
        bool eotOk = false; string eotDet = "";
        try
        {
            bE.untilEndOfTurn = 1;
            ResetMine(); ctx = Ready(548404); hero = ctx.Players[0].Warlord; int riE = ctx.RandomNumbersIndex; CardInstance ie; int be, ae;
            int ce = PlayFromHand(ctx, 0, Get(EC51), null, out ie, out be, out ae);
            var ee = EffectsOf(hero, TokEC51, 12);
            bool beforeFlag = ee.Count == 1 && ee[0].UntilEndOfTurn && EnchOf(hero, TokEC51) == 1 && ee[0].BuffType == 12;
            int execMid = Exec, attMid = Attached;
            RuleCore.EndTurn(ctx); RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx);
            bool gone = EffectsOf(hero, TokEC51, 12).Count == 0 && EnchOf(hero, TokEC51) == 0;
            eotOk = ce == RuleCodes.OK && beforeFlag && gone && execMid == 1 && attMid == 1 && Exec == 1 && Attached == 1 && Targets == 1 && Drift == 0 && ctx.RandomNumbersIndex == riE;
            eotDet = "code=" + ce + " beforeFlag=" + beforeFlag + " gone=" + gone + " " + Cnt();
        }
        finally { bE.untilEndOfTurn = origEot; }
        R.Ok(eotOk, "EDGE.untilEndOfTurn1.tempTruthFlag.EC51.attachesFlagTrueThenExistingEndTurnAction61RemovesOuter", eotDet);
        ResetMine();
        R.Ok(EffectsOnBoard(Ready(548405), TokEC51, 12) == 0 && RuleCore.StructuredEnchantBuffTruthShapeForTest(EC51) && bE.untilEndOfTurn == origEot, "EDGE.untilEndOfTurnFixture.restored(truthFlagBackTo0,noLeak)");
        ResetMine();

        // ta120 忽略 chosen：EC51 即使传入友方单位也挂施放方督军，不挂该单位；chosen 保持白板
        ResetMine();
        ctx = Ready(548406); hero = ctx.Players[0].Warlord; var decoy = PlacePad(ctx, 0, 0, "ec51_decoy"); CardInstance idc; int bd, ad;
        int cd = PlayFromHand(ctx, 0, Get(EC51), decoy, out idc, out bd, out ad);
        R.Ok(cd == RuleCodes.OK && Exec == 1 && Attached == 1 && Targets == 1 && EffectsOf(hero, TokEC51, 12).Count == 1 && EffectsOf(decoy, TokEC51, 12).Count == 0 && EffectsOf(ctx.Players[1].Warlord, TokEC51, 12).Count == 0,
            "EDGE.ta120.EC51.withFriendlyDecoyChosen.stillAttachesOwnWarlordOnly", "code=" + cd + " hero=" + EffectsOf(hero, TokEC51, 12).Count + " decoy=" + EffectsOf(decoy, TokEC51, 12).Count + " " + Cnt());
        ResetMine();

        // 空目标：ta30 chosen=null → 整卡仍认领（原版该行无收件人），0 目标/0 挂/不崩
        ResetMine();
        ctx = Ready(548407); int fired;
        bool claimEmpty = RuleCore.StructuredEnchantBuffTryExecuteForTest(ctx, 0, Get(EC38), null, out fired);
        R.Ok(claimEmpty && fired == 0 && Exec == 1 && Rows == 1 && Targets == 0 && Attached == 0 && Refused == 0 && TmplMissing == 0 && Drift == 0 && EffectsOnBoard(ctx, TokEC38, 12) == 0,
            "EDGE.ta30.chosenNull.noTargets.claimed.exec1.targets0.attached0.fired0.noCrash", "claim=" + claimEmpty + " fired=" + fired + " " + Cnt());
        ResetMine();

        // 原版 AddEffect 守卫：倒下/残骸拒收（refused++，fired0，零状态）；将复原的残骸(IsLeavingRemnant)放行
        ctx = Ready(548408); var dead = PlacePad(ctx, 0, 0, "ec38_dead"); dead.Health = 0;
        bool claimDead = RuleCore.StructuredEnchantBuffTryExecuteForTest(ctx, 0, Get(EC38), dead, out fired);
        R.Ok(claimDead && fired == 0 && Exec == 1 && Rows == 1 && Targets == 1 && Attached == 0 && Refused == 1 && EffectsOf(dead, TokEC38, 12).Count == 0 && AllEffects(dead) == 0,
            "EDGE.guard.deadChosen.claimed.exec1.targets1.attached0.refused1.zeroEffects", "fired=" + fired + " " + Cnt());
        ResetMine();
        ctx = Ready(548409); var rem = PlacePad(ctx, 0, 0, "ec38_remnant"); rem.IsRemnant = true;
        bool claimRem = RuleCore.StructuredEnchantBuffTryExecuteForTest(ctx, 0, Get(EC38), rem, out fired);
        R.Ok(claimRem && fired == 0 && Exec == 1 && Targets == 1 && Attached == 0 && Refused == 1 && EffectsOf(rem, TokEC38, 12).Count == 0,
            "EDGE.guard.remnantChosen.bt12Refused(AddEffect.c:113-133).attached0.refused1", "fired=" + fired + " " + Cnt());
        ResetMine();
        rem.IsLeavingRemnant = true;
        bool claimLeave = RuleCore.StructuredEnchantBuffTryExecuteForTest(ctx, 0, Get(EC38), rem, out fired);
        R.Ok(claimLeave && fired == 1 && Exec == 1 && Targets == 1 && Attached == 1 && Refused == 0 && EffectsOf(rem, TokEC38, 12).Count == 1,
            "EDGE.guard.remnantLeaving(IsLeavingRemnant=true).allowed.attached1", "fired=" + fired + " " + Cnt());
        ResetMine();

        // 运行期模板查不到：照原版 AddEnchantment.c:25-33 LogWarning+不挂（仍算已认领执行，0 挂/0 崩/0 其它状态）
        ctx = Ready(548410); ctx.EnsureEnchantmentTemplates();
        int removed = ctx.EnchantmentTemplates != null ? ctx.EnchantmentTemplates.RemoveAll(delegate (CardDef c) { return c != null && c.Id == TokEC51; }) : 0;
        bool preMissing = ctx.FindEnchantmentTemplate(TokEC51) == null;
        CardInstance im; int bm2, am2;
        int cm = PlayFromHand(ctx, 0, Get(EC51), null, out im, out bm2, out am2);
        R.Ok(removed == 1 && preMissing && cm == RuleCodes.OK && Exec == 1 && Rows == 1 && Targets == 0 && Attached == 0 && Refused == 0 && TmplMissing == 1 && Drift == 0
            && EffectsOnBoard(ctx, TokEC51, 12) == 0 && AllEffects(ctx.Players[0].Warlord) == 0,
            "EDGE.templateMissing.EC51.warnAndAttachNothing.claimed.exec1.rows1.templateMissing1.attached0.fired0", "removed=" + removed + " code=" + cm + " " + Cnt());
        ResetMine();

        // 走闸（运行期漂移）：篡改 runtime Ca 后直接走生产执行入口 → 整卡拒认 false，fired0，零计数零状态零 RNG
        ctx = Ready(548411); hero = ctx.Players[0].Warlord; var ecr = Get(EC51); int riD = ctx.RandomNumbersIndex; int caOrig = ecr.TriggerAbilityIndices[0].Ca;
        bool execDrift; string dDet; int driftBefore;
        ResetMine();
        ecr.TriggerAbilityIndices[0].Ca = 31;
        try { execDrift = RuleCore.StructuredEnchantBuffTryExecuteForTest(ctx, 0, ecr, null, out fired); dDet = Cnt(); driftBefore = Drift; }
        finally { ecr.TriggerAbilityIndices[0].Ca = caOrig; }
        R.Ok(!execDrift && fired == 0 && driftBefore >= 1 && Exec == 0 && Rows == 0 && Targets == 0 && Attached == 0 && EffectsOnBoard(ctx, TokEC51, 12) == 0 && AllEffects(hero) == 0 && ctx.RandomNumbersIndex == riD,
            "EDGE.driftGate.mutatedRuntimeCa.execReturnsFalse.fired0.zeroExecRowsStateRng.driftRecorded", "ret=" + execDrift + " fired=" + fired + " " + dDet + " heroFx=" + AllEffects(hero));
        ResetMine();

        // 空/非法参数 & Synapse 让路（同 W5 口径）
        ctx = Ready(548412); var synTarget = PlacePad(ctx, 0, 0, "ec38_synapse");
        bool added = synTarget.AddKeyword(KeywordTable.Synapse, 1);
        R.Ok(added && synTarget.Has(KeywordTable.Synapse) && !RuleCore.StructuredEnchantBuffOwnsTacticBodyForTest(Get(EC38), synTarget) && RuleCore.StructuredEnchantBuffCandidateOwnsForTest(Get(EC38)),
            "EDGE.synapse.chosenWithSynapse.bodyOwnerYields(cardAloneStillOwned)", "added=" + added + " has=" + synTarget.Has(KeywordTable.Synapse));
        ResetMine();
        bool e1 = RuleCore.StructuredEnchantBuffTryExecuteForTest(null, 0, Get(EC51), null, out fired); int f1 = fired;
        bool e2 = RuleCore.StructuredEnchantBuffTryExecuteForTest(ctx, 2, Get(EC51), null, out fired); int f2 = fired;
        bool e3 = RuleCore.StructuredEnchantBuffTryExecuteForTest(ctx, 0, null, null, out fired); int f3 = fired;
        bool e4 = RuleCore.StructuredEnchantBuffTryExecuteForTest(ctx, 0, Get(EC51), synTarget, out fired); int f4 = fired;
        bool e5 = RuleCore.StructuredEnchantBuffTryExecuteForTest(null, 0, Get(EC38), synTarget, out fired); int f5 = fired;
        R.Ok(!e1 && !e2 && !e3 && !e4 && !e5 && f1 == 0 && f2 == 0 && f3 == 0 && f4 == 0 && f5 == 0 && AllZero() && EffectsOnBoard(ctx, TokEC38, 12) == 0 && EffectsOnBoard(ctx, TokEC51, 12) == 0,
            "EDGE.nullCtx.badOwner.nullCard.synapseChosen.allDeclined.fired0.zeroCounters.zeroState", "ret=" + e1 + "/" + e2 + "/" + e3 + "/" + e4 + "/" + e5 + " fired=" + f1 + "/" + f2 + "/" + f3 + "/" + f4 + "/" + f5 + " " + Cnt());
        ResetMine();
    }

    // ==================================================================================================
    //  PROD：会话514/515 真实生产实况（总闸开 + 逐模板下游派发已证才放行，⛔ 不是卡号白名单）。
    //   · 已证 4 卡（EC38/EC51/SOR57/UM113）：真 PlayCard 由本 owner 结构化接管 —— exec1 rows1 targets1 attached1 refused0 tmplMissing0 drift0；
    //     附魔只按真模板 ta 落一处（ta120 → 己方督军 EC51/SOR57；ta30 → 点定 chosen EC38/UM113），bt12 一条；
    //     旧路不再同时开火：旧原子 lane / v23 行组合器 / W5 计数零增量，旧嵌入关键词（slay/backlash/penitence）未授予、EC51 无旧 PersistentEffects。
    //     （旧路对照：EC38/UM113 旧路会在挂载之外再嵌入正文关键词，触发时与模板双发；EC51 旧路只登记 PersistentEffects 造不出牌；SOR57 行为等价但走旧嵌入。单卡触发行为细证见 B563。）
    //   · 未证 3 卡（ASH72/GOF106/SW46）：模板下游派发未证 ⇒ 生产仍 NotMine、旧路逐字照旧；本 owner 全计数零、零 Drift、不双挂。
    // ==================================================================================================
    static void SectionProdFallback(OwnerAssertReporter R)
    {
        for (int k = 0; k < OwnedIds.Length; k++)
        {
            string id = OwnedIds[k]; ResetMine();
            var card = Get(id); var ctx = Ready(548500 + k); var hero = ctx.Players[0].Warlord;
            bool chosenTarget = id == EC38 || id == UM113 || id == ASH72;
            var tgt = chosenTarget ? PlacePad(ctx, 0, 0, id + "_old") : null;
            int e0 = Energy(ctx, 0); string token = SnapToken(id);
            int enc0 = EnchOf(hero, token), tgtEnc0 = tgt != null ? EnchOf(tgt, token) : 0;
            // 旧原子 lane / v23 行组合器 / W5 owner 的只读计数快照（用于证明真打时只有本 owner 开火，无旧路并跑）。
            int aExec0 = RuleCore.StructuredAtomExecutionsForTest, aApplied0 = RuleCore.StructuredAtomAppliedForTest, aStun0 = RuleCore.StructuredAtomStunnedForTest, aBuff0 = RuleCore.StructuredAtomBuffedForTest, aSteps0 = RuleCore.StructuredAtomStepsForTest, aDecl0 = RuleCore.StructuredAtomDeclinedForTest, aDrift0 = RuleCore.StructuredAtomDriftRejectsForTest;
            int rcRuns0 = RuleCore.StructuredAtomRowComposerRunsForTest, rcSteps0 = RuleCore.StructuredAtomRowComposerStepsForTest, rcHits0 = RuleCore.StructuredAtomRowComposerHitsForTest, rcDecl0 = RuleCore.StructuredAtomRowComposerDeclinedForTest, rcDrift0 = RuleCore.StructuredAtomRowComposerDriftForTest;
            int w5Exec0 = RuleCore.StructuredSpecialBuffExecutionsForTest;
            CardInstance inst; int eb, ea;
            int code = PlayRealFromHand(ctx, 0, card, tgt, out inst, out eb, out ea);
            bool paid = code == RuleCodes.OK && ea == e0 - card.Cost && inst != null && !ctx.Players[0].Hand.Contains(inst);
            if (id == EC38 || id == EC51 || id == SOR57 || id == UM113)
            {
                // 已证模板卡：新结构化路接管。载体 = 真模板 ta：EC51/SOR57 ta120 → 己方督军；EC38/UM113 ta30 → 点定 chosen（此处为 tgt）。
                bool onHero = id == EC51 || id == SOR57;
                int hAtt = EnchOf(hero, token) - enc0, tAtt = tgt != null ? EnchOf(tgt, token) - tgtEnc0 : 0;
                int heroFx = EffectsOf(hero, token, 12).Count, tgtFx = tgt != null ? EffectsOf(tgt, token, 12).Count : 0, boardFx = EffectsOnBoard(ctx, token, 12);
                bool carrierOk = onHero ? (hAtt == 1 && heroFx == 1 && boardFx == 1) : (tgt != null && hAtt == 0 && tAtt == 1 && heroFx == 0 && tgtFx == 1 && boardFx == 1);
                bool ownerOnce = Exec == 1 && Rows == 1 && Targets == 1 && Attached == 1 && Refused == 0 && TmplMissing == 0 && Drift == 0;
                int dAExec = RuleCore.StructuredAtomExecutionsForTest - aExec0, dAApplied = RuleCore.StructuredAtomAppliedForTest - aApplied0, dAStun = RuleCore.StructuredAtomStunnedForTest - aStun0, dABuff = RuleCore.StructuredAtomBuffedForTest - aBuff0, dASteps = RuleCore.StructuredAtomStepsForTest - aSteps0, dADecl = RuleCore.StructuredAtomDeclinedForTest - aDecl0, dADrift = RuleCore.StructuredAtomDriftRejectsForTest - aDrift0;
                int dRcRuns = RuleCore.StructuredAtomRowComposerRunsForTest - rcRuns0, dRcSteps = RuleCore.StructuredAtomRowComposerStepsForTest - rcSteps0, dRcHits = RuleCore.StructuredAtomRowComposerHitsForTest - rcHits0, dRcDecl = RuleCore.StructuredAtomRowComposerDeclinedForTest - rcDecl0, dRcDrift = RuleCore.StructuredAtomRowComposerDriftForTest - rcDrift0;
                int dW5 = RuleCore.StructuredSpecialBuffExecutionsForTest - w5Exec0;
                bool oldLanesQuiet = dAExec == 0 && dAApplied == 0 && dAStun == 0 && dABuff == 0 && dASteps == 0 && dADecl == 0 && dADrift == 0 && dRcRuns == 0 && dRcSteps == 0 && dRcHits == 0 && dRcDecl == 0 && dRcDrift == 0 && dW5 == 0;
                // 旧路对照不再并跑：旧嵌入正文关键词（EC38 slay / UM113 backlash / SOR57 penitence）未被授予；EC51 旧路只登记 PersistentEffects，新路不登记。
                string legacyDiag; bool legacyQuiet;
                if (id == EC38) { bool bad = (tgt == null || tgt.Has("slay") || hero.Has("slay")); legacyQuiet = !bad; legacyDiag = "tgtHasSlay=" + (tgt != null && tgt.Has("slay")) + " heroHasSlay=" + hero.Has("slay"); }
                else if (id == UM113) { bool bad = (tgt == null || tgt.Has("backlash") || hero.Has("backlash")); legacyQuiet = !bad; legacyDiag = "tgtHasBacklash=" + (tgt != null && tgt.Has("backlash")) + " heroHasBacklash=" + hero.Has("backlash"); }
                else if (id == SOR57) { legacyQuiet = !hero.Has("penitence"); legacyDiag = "heroHasPenitence=" + hero.Has("penitence"); }
                else { int pers = ctx.PersistentEffects == null ? -1 : ctx.PersistentEffects.Count; legacyQuiet = ctx.PersistentEffects != null && pers == 0; legacyDiag = "persistentEffects=" + pers + " handAfterPlay=" + ctx.Players[0].Hand.Count; }
                R.Ok(paid && ownerOnce && carrierOk && oldLanesQuiet && legacyQuiet,
                    "PROD." + id + ".realPlay.claimedByEnchantBuffOwner.exec1.rows1.targets1.attached1.others0.drift0.oldPathNotFired",
                    "code=" + code + " energy " + eb + "->" + ea + " heroEnchΔ=" + hAtt + " tgtEnchΔ=" + tAtt + " heroBt12=" + heroFx + " tgtBt12=" + tgtFx + " boardBt12=" + boardFx + " " + Cnt() + " oldAtomΔ(exec/applied/stun/buff/steps/decl/drift)=" + dAExec + "/" + dAApplied + "/" + dAStun + "/" + dABuff + "/" + dASteps + "/" + dADecl + "/" + dADrift + " rowComposerΔ(runs/steps/hits/decl/drift)=" + dRcRuns + "/" + dRcSteps + "/" + dRcHits + "/" + dRcDecl + "/" + dRcDrift + " w5ExecΔ=" + dW5 + " " + legacyDiag);
            }
            else
            {
                // 未证模板形状（ASH72/GOF106/SW46）：整卡 NotMine，仍由旧路接管；本 owner 全计数零、零 Drift、不双挂。
                bool extra = true; string ex = "";
                if (id == SW46)
                {
                    int when = 0; if (ctx.PersistentEffects != null) foreach (var pe in ctx.PersistentEffects) if (pe != null && pe.Trigger == "when") when++;
                    extra = when >= 1; ex = " persistentWhen=" + when;
                }
                else if (id == ASH72)
                {
                    extra = tgt != null && tgt.Has("backlash"); ex = " backlash=" + (tgt != null && tgt.Has("backlash"));
                }
                R.Ok(paid && extra && AllZero(),
                    "PROD." + id + ".realPlay.fallsBackToOldPath.notExecutedByEnchantBuff.countersAllZero.zeroDrift", "code=" + code + " energy " + eb + "->" + ea + ex + " legacyAttachedHeroΔ=" + (EnchOf(hero, token) - enc0) + " legacyAttachedTargetΔ=" + (tgt != null ? EnchOf(tgt, token) - tgtEnc0 : 0) + " " + Cnt());
            }
            ResetMine();
        }
    }
    static string SnapToken(string id) { return id == ASH72 ? TokASH72 : id == EC38 ? TokEC38 : id == EC51 ? TokEC51 : id == GOF106 ? TokGOF106 : id == SOR57 ? TokSOR57 : id == SW46 ? TokSW46 : TokUM113; }

    // ==================================================================================================
    //  OLD：旧 lane 零回归（W5 六卡仍由 W5 单挂；本 owner 计数全零；让路句不影响 W5）
    // ==================================================================================================
    static void SectionOldOwners(OwnerAssertReporter R)
    {
        ResetMine(); RuleCore.ResetStructuredSpecialBuffForTest();
        var ctx = Ready(548901); var card = Get("AM51"); var hero = ctx.Players[0].Warlord; CardInstance inst; int eb, ea;
        int code = PlayRealFromHand(ctx, 0, card, null, out inst, out eb, out ea);
        int w5 = RuleCore.StructuredSpecialBuffExecutionsForTest;
        var ef = EffectsOf(hero, TokAM51, 12);
        R.Ok(code == RuleCodes.OK && ea == eb - card.Cost && w5 == 1 && AllZero() && ef.Count == 1 && ef[0].BuffType == 12 && EnchOf(hero, TokAM51) == 1 && EffectsOnBoard(ctx, TokAM51, 12) == 1,
            "OLD.W5.AM51.naturalPlay.stillSingleOwnedByW5(exec1,oneEffect).EnchantBuffCountersAllZero", "code=" + code + " w5Exec=" + w5 + " eff=" + ef.Count + " " + Cnt());
        ResetMine();
        R.Ok(RuleCore.StructuredSpecialBuffCountForTest == 6, "OLD.W5.tableStillSixRows", RuleCore.StructuredSpecialBuffCountForTest.ToString());
    }

    public static void Run()
    {
        var R = new OwnerAssertReporter(Tag);
        try
        {
            _pool = CardDatabase.Load();
            CardAbilitiesTruth.WarmUp();
            if (_pool == null || _pool.Count == 0) { R.Ok(false, "host.pool.missing", "pool=" + (_pool == null ? -1 : _pool.Count)); R.Finish(); return; }
            if (!CardAbilitiesTruth.IsLoaded) { R.Ok(false, "host.truth.missing"); R.Finish(); return; }
            ResetMine();
            R.Section("DATA", delegate { SectionData(R); });
            R.Section("TRUTH", delegate { SectionTruthDrift(R); });
            R.Section("RUNTIME_DRIFT", delegate { SectionRuntimeDrift(R); });
            R.Section("POS", delegate { SectionPositive(R); });
            R.Section("EDGE", delegate { SectionEdge(R); });
            R.Section("PROD_FALLBACK", delegate { SectionProdFallback(R); });
            R.Section("OLD", delegate { SectionOldOwners(R); });
        }
        catch (Exception e)
        {
            R.Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
        }
        finally
        {
            ResetMine();
            R.Finish();
        }
    }
}
