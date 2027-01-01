// B541_AtomTriggerFrames_Assert.cs — 会话511 · Wave3 线 frames「通用触发帧注册表」Editor 断言
//
// 被测：Core/StructuredAbility_AtomComposer_EntryFrames_EventTriggers.cs（新）+ Core/StructuredAbility_AtomEngine_V24_LineC.cs（槽尾 +RegisterRowComposerTriggerFrames()）。
// 口径：本轮 = 注册表骨架 + 只读分诊（L1 实现级；未接线 RuleCore/Pilot，未重建 Player，未原版动态对拍）。
//   A REG      两个 AtomRowEntryFrame 已在内核注册（Order=100，ParticipatesInTacticBodyCompile=false ⇒ 不进战术正文门/快照）。
//   B DATA690  全 live truth trigger690 = 7 卡：3 卡旧关键词 lane 优先（DA17/DA30/DA67）；会话512续起载体作用域 ta10 适配器使 DA37/DA65 自然 ACCEPTED（kinds 归 B551）；DA25/DA32 仍封闭拒绝。
//   C DATA240  全 live truth trigger240 = 33 卡（会话511原注32为笔误，scan实测33）：帧一律 SKELETON 永不认领；会话514 costchange 起 UM18/GSC30/GSC71 行级可被现有适配器/原子解码（仍不认领：持续重算≠一次性事件）。
//   D ROUTE    真实关键词派发入口 RuleCore.FireTriggerAtForTest(…,"teleport",…) 对 7 卡：会话512续后 DA37/DA65 handles=true 且真触发各 fired5/6；其余5卡（旧lane3+封闭拒2）仍 handles=false/零计数零状态；旧 DA30 照常执行；
//              DA30 旧 owner StructuredStatCostBuff 仍照常执行（旧 lane 优先/零回归）。240 代表卡 handles false。
//   E SYNTH    内存 truth 突变（夹具，不是自然认领）：DA37 去掉 row1 includeSelf=1 → 整卡 ACCEPTED 2 行；真执行 → 敌方 3 点固定伤、友方 +2 近战永久、0 RNG；
//              DA65 同法去 includeSelf → ACCEPTED（证明两卡唯一缺口=载体作用域 ta10 适配器）。负例：头闸 triggerValue/priority/randomAbilityChoice/abilityContext 非零、
//              ability 级 criteria 非缺席、去 teleport 印刷特性、非 teleport 卡/关键词 → 全部 NOTMINE。原 truth 每例后恢复。
// 注意：合成正例只证明「解码/执行机制在现有原语上可闭合」，不代表 live 自然认领；台账/落账建议见报告。
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using RuleEngine;

public static class B541_AtomTriggerFrames_Assert
{
    const string Tag = "[B541ATOMTRIG]";

    // ── 基础夹具（与 B473 同形）────────────────────────────────────────────────────────────────────────────
    static CardDef Get(List<CardDef> pool, string id)
    {
        if (pool == null) return null;
        for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].Id == id) return pool[i];
        return null;
    }
    static CardDef PreyCard(string id, int hp)
    {
        return new CardDef(id, id, "unit", "", "common", "Test", 1, 0, hp, 0);
    }
    static UnitState PlaceReady(BattleContext ctx, int p, int slot, CardDef card)
    {
        if (ctx == null || card == null || !BoardSpec.IsValid(slot) || ctx.Players[p].Board[slot] != null) return null;
        var u = new UnitState(ctx.NewInstance(card), false) { Exhausted = false };
        u.DeployedTurn = ctx.Turn; u.PlayOrder = ctx.TakePlayOrder(); u.SetOwnerSeat(p);
        ctx.Players[p].Board[slot] = u;
        return u;
    }
    static BattleContext Ctx(List<CardDef> pool, int seed)
    {
        var d0 = new List<CardDef> { new CardDef("B541_HERO0", "Hero0", "hero", "", null, "Test", 0, 2, 30, 0) };
        var d1 = new List<CardDef> { new CardDef("B541_HERO1", "Hero1", "hero", "", null, "Test", 0, 2, 30, 0) };
        var ctx = RuleCore.NewBattle(d0, d1, seed: seed, shuffle: false, cardPool: pool);
        RuleCore.PumpActionQueues(ctx);
        for (int p = 0; p < 2; p++)
        {
            ctx.Players[p].Hand.Clear(); ctx.Players[p].Deck.Clear(); ctx.Players[p].Discard.Clear();
            ctx.Players[p].Energy = 10; ctx.Players[p].MaxEnergy = 10;
        }
        return ctx;
    }
    static void ResetAll()
    {
        RuleCore.ResetAtomTriggerFramesForTest();
        RuleCore.ResetStructuredAtomRowComposerForTest();
        RuleCore.ResetStructuredStatCostBuffForTest();
        RuleCore.ResetStructuredPilotForTest();
        RuleCore.ResetStructuredDamageHealForTest();
    }
    static bool FramesZero()
    {
        return RuleCore.AtomTriggerFramesAttemptsForTest == 0 && RuleCore.AtomTriggerFramesRunsForTest == 0 && RuleCore.AtomTriggerFramesStepsForTest == 0
            && RuleCore.AtomTriggerFramesHitsForTest == 0 && RuleCore.AtomTriggerFramesDeclinedForTest == 0 && RuleCore.AtomTriggerFramesDriftForTest == 0;
    }
    static bool ComposerZero()
    {
        return RuleCore.StructuredAtomRowComposerRunsForTest == 0 && RuleCore.StructuredAtomRowComposerStepsForTest == 0 && RuleCore.StructuredAtomRowComposerHitsForTest == 0
            && RuleCore.StructuredAtomRowComposerDeclinedForTest == 0 && RuleCore.StructuredAtomRowComposerDriftForTest == 0 && RuleCore.StructuredAtomRowComposerHealsForTest == 0
            && RuleCore.StructuredAtomRowComposerHealActualForTest == 0 && RuleCore.StructuredAtomRowComposerStatHitsForTest == 0 && RuleCore.StructuredAtomRowComposerTraitHitsForTest == 0;
    }
    static string FramesText()
    {
        return "att=" + RuleCore.AtomTriggerFramesAttemptsForTest + " runs=" + RuleCore.AtomTriggerFramesRunsForTest + " steps=" + RuleCore.AtomTriggerFramesStepsForTest + " hits=" + RuleCore.AtomTriggerFramesHitsForTest
            + " declined=" + RuleCore.AtomTriggerFramesDeclinedForTest + " drift=" + RuleCore.AtomTriggerFramesDriftForTest;
    }
    static string ComposerText()
    {
        return "runs=" + RuleCore.StructuredAtomRowComposerRunsForTest + " steps=" + RuleCore.StructuredAtomRowComposerStepsForTest + " hits=" + RuleCore.StructuredAtomRowComposerHitsForTest + " declined=" + RuleCore.StructuredAtomRowComposerDeclinedForTest
            + " drift=" + RuleCore.StructuredAtomRowComposerDriftForTest + " heals=" + RuleCore.StructuredAtomRowComposerHealsForTest + " healActual=" + RuleCore.StructuredAtomRowComposerHealActualForTest + " statHits=" + RuleCore.StructuredAtomRowComposerStatHitsForTest + " traitHits=" + RuleCore.StructuredAtomRowComposerTraitHitsForTest;
    }
    static string BoardState(BattleContext ctx, params UnitState[] us)
    {
        var sb = new StringBuilder();
        for (int i = 0; i < us.Length; i++)
        {
            var u = us[i];
            if (u == null) { sb.Append("null;"); continue; }
            sb.Append(u.Name).Append(':').Append(u.Attack).Append('/').Append(u.RangedAttack).Append('/').Append(u.Armor).Append('/').Append(u.Health).Append('/').Append(u.MaxHealth).Append("/tb").Append(u.TempBuffs == null ? -1 : u.TempBuffs.Count).Append(';');
        }
        sb.Append("rng=").Append(ctx.RandomNumbersIndex);
        return sb.ToString();
    }

    // ── truth 内存突变夹具（只改内存 DTO；每例后恢复原文）──────────────────────────────────────────────────────
    static string ReplaceInCard(string json, string id, string find, string replace)
    {
        if (string.IsNullOrEmpty(json) || string.IsNullOrEmpty(id) || string.IsNullOrEmpty(find)) return null;
        string key = "\"id\":\"" + id + "\"";
        int start = json.IndexOf(key, StringComparison.Ordinal);
        if (start < 0) return null;
        int end = json.IndexOf("{\"id\":\"", start + key.Length, StringComparison.Ordinal);
        if (end < 0) end = json.Length;
        int k = json.IndexOf(find, start, end - start, StringComparison.Ordinal);
        if (k < 0 || k + find.Length > end) return null;
        return json.Substring(0, k) + replace + json.Substring(k + find.Length);
    }

    // ── A · 注册表 ─────────────────────────────────────────────────────────────────────────────────────────
    static void SectionReg(OwnerAssertReporter R, List<CardDef> pool)
    {
        var regs = RuleCore.AtomTriggerFramesRegisteredForTest();
        string all = regs == null ? "null" : string.Join(" | ", regs);
        R.Ok(regs != null && regs.Length == 2, "REG.count2", all);
        R.Ok(Array.IndexOf(regs, "trigger690_teleport#690#order100#tacticBody=0") >= 0, "REG.690.registered.order100.notTacticBody", all);
        R.Ok(Array.IndexOf(regs, "trigger240_whileinplayvariable#240#order100#tacticBody=0") >= 0, "REG.240.registered.order100.notTacticBody", all);
        var saw = new HashSet<string>(StringComparer.Ordinal);
        var s690 = RuleCore.AtomTriggerFramesScanForTest(pool, 690);
        foreach (var l in s690) { var parts = l.Split('\t'); if (parts.Length > 0) saw.Add(parts[0]); }
        R.Ok(saw.Count == 7 && !saw.Contains("UM82") && !saw.Contains("TL43"), "REG.scan690.membersExactly7", "n=" + saw.Count);
        var s240 = RuleCore.AtomTriggerFramesScanForTest(pool, 240);
        R.Ok(s240.Length == 33, "REG.scan240.members33", "n=" + s240.Length);
        R.Ok(RuleCore.AtomTriggerFramesScanForTest(pool, 0).Length == 0 && RuleCore.AtomTriggerFramesScanForTest(pool, 999).Length == 0, "REG.scan.otherTriggerKindsEmpty", "");
        R.Ok(RuleCore.AtomTriggerFramesScanForTest(null, 690).Length == 0, "REG.scan.nullPoolEmpty", "");
    }

    // ── B · live truth trigger690 分诊 ────────────────────────────────────────────────────────────────────────
    static Dictionary<string, string> ScanMap(List<CardDef> pool, int trig)
    {
        var map = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var l in RuleCore.AtomTriggerFramesScanForTest(pool, trig))
        {
            var p = l.Split('\t');
            if (p.Length >= 3) map[p[0]] = p[2];
        }
        return map;
    }
    static void SectionData690(OwnerAssertReporter R, List<CardDef> pool)
    {
        var m = ScanMap(pool, 690);
        string[] ids = { "DA17", "DA25", "DA30", "DA32", "DA37", "DA65", "DA67" };
        R.Ok(m.Count == 7, "D690.count7", "n=" + m.Count);
        foreach (var id in ids) R.Ok(m.ContainsKey(id), "D690.has." + id, m.ContainsKey(id) ? m[id] : "missing");
        int acc = 0, pre = 0, nm = 0;
        foreach (var kv in m) { if (kv.Value.StartsWith("ACCEPTED", StringComparison.Ordinal)) acc++; else if (kv.Value.StartsWith("LEGACY_PREEMPT", StringComparison.Ordinal)) pre++; else if (kv.Value.StartsWith("NOTMINE", StringComparison.Ordinal)) nm++; }
        R.Ok(acc == 2 && pre == 3 && nm == 2, "D690.statusCounts.accepted2.legacyPreempt3.notMine2", "acc=" + acc + " pre=" + pre + " nm=" + nm);
        // 旧关键词 lane 冻结优先：三张已落账旧 owner 的卡必须被让路且点名 owner
        string v;
        v = m.ContainsKey("DA17") ? m["DA17"] : "";
        R.Ok(v.StartsWith("LEGACY_PREEMPT", StringComparison.Ordinal) && v.Contains("StructuredDamageHeal"), "D690.DA17.legacyPreempt.StructuredDamageHeal", v);
        v = m.ContainsKey("DA30") ? m["DA30"] : "";
        R.Ok(v.StartsWith("LEGACY_PREEMPT", StringComparison.Ordinal) && v.Contains("StructuredStatCostBuff"), "D690.DA30.legacyPreempt.StructuredStatCostBuff", v);
        v = m.ContainsKey("DA67") ? m["DA67"] : "";
        R.Ok(v.StartsWith("LEGACY_PREEMPT", StringComparison.Ordinal) && v.Contains("StructuredControl"), "D690.DA67.legacyPreempt.StructuredControl", v);
        // 其余 4 张：内核已注册适配器/原子三态分派逐卡根因（见报告 §未闭合根因）
        v = m.ContainsKey("DA32") ? m["DA32"] : "";
        R.Ok(v.StartsWith("NOTMINE", StringComparison.Ordinal) && v.Contains("ca40 buffSelf addStats") && v.Contains("playersAffected=10"), "D690.DA32.reject.playerAffected10.ca40Handler", v);
        v = m.ContainsKey("DA37") ? m["DA37"] : "";
        R.Ok(v.StartsWith("ACCEPTED", StringComparison.Ordinal) && v.Contains("steps=2"), "D690.DA37.accepted2Rows.lg0Clean.lg1CarrierTa10", v);
        v = m.ContainsKey("DA65") ? m["DA65"] : "";
        R.Ok(v.StartsWith("ACCEPTED", StringComparison.Ordinal) && v.Contains("steps=2"), "D690.DA65.accepted2Rows.bothCarrierTa10", v);
        v = m.ContainsKey("DA25") ? m["DA25"] : "";
        R.Ok(v.StartsWith("NOTMINE", StringComparison.Ordinal) && v.Contains("logic[0]") && v.Contains("ta=0"), "D690.DA25.reject.logic0.ta0Ca40NoCriteria", v);
        // 非 teleport 卡 / null：不属本帧（纯读零计数）
        R.Ok(RuleCore.AtomTrigger690DecodeWhyForTest(null).StartsWith("NOTMINE", StringComparison.Ordinal), "D690.nullCard.notMine", RuleCore.AtomTrigger690DecodeWhyForTest(null));
        var other = RuleCore.AtomTrigger690DecodeWhyForTest(Get(pool, "UM82"));
        R.Ok(other.StartsWith("NOTMINE", StringComparison.Ordinal) && other.Contains("IsEligible=false"), "D690.nonTeleportCard.UM82.notMine", other);
        var tac = RuleCore.AtomTrigger690DecodeWhyForTest(Get(pool, "TL43"));
        R.Ok(tac.StartsWith("NOTMINE", StringComparison.Ordinal) && tac.Contains("IsEligible=false"), "D690.tacticCard.TL43.notMine", tac);
        R.Ok(FramesZero() && ComposerZero(), "D690.triagePureRead.noCounters", FramesText() + " | " + ComposerText());
    }

    // ── C · live truth trigger240 分诊（骨架永不认领）─────────────────────────────────────────────────────────
    static void SectionData240(OwnerAssertReporter R, List<CardDef> pool)
    {
        var lines = RuleCore.AtomTriggerFramesScanForTest(pool, 240);
        R.Ok(lines.Length == 33, "D240.count33", "n=" + lines.Length);
        int skel = 0, decodable = 0, notDecodable = 0; string decId = "";
        var m = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var l in lines)
        {
            var p = l.Split('\t');
            if (p.Length < 3) continue;
            m[p[0]] = p[2];
            if (p[2].StartsWith("SKELETON|", StringComparison.Ordinal)) skel++;
            if (p[2].Contains("rows=DECODABLE")) { decodable++; decId = p[0]; }
            if (p[2].Contains("rows=NOTDECODABLE")) notDecodable++;
        }
        R.Ok(skel == 33, "D240.allSkeleton.neverClaimed", "skeleton=" + skel);
        // 会话514 最小原位适配（仅只读分诊行级解码读数；trigger240 帧仍一律 SKELETON 永不认领、零计数）：costchange 新帧注册的全局目标适配器 costchange_card_zones（ca30 ta50/51/65 Subject=Player）与行原子 TacticCostChange.BuffEffectCost 让 ta50 友方随从 bt2 costChange 行可解码 ⇒ 行级 DECODABLE 由仅 UM18 1 张 → UM18(Company Ancient) + GSC30(Metamorph Leader，ca30 ta50 friendly minions bt2 −1) + GSC71(Atalan Leader，同形带 keywordFilter10) 共 3 张；其余 30 张仍 NOTDECODABLE。仍精确硬钉。
        R.Ok(decodable == 3 && decId == "UM18" && notDecodable == 30, "D240.rowDecodable.onlyUM18_GSC30_GSC71.30notDecodable.skeletonNeverClaimed", "dec=" + decodable + " id=" + decId + " notDec=" + notDecodable);
        string v;
        v = m.ContainsKey("BL18") ? m["BL18"] : "";
        R.Ok(v.Contains("rows=NOTDECODABLE") && v.Contains("bt3 夹带旗标"), "D240.BL18.extrinsicTraitFlag.reject", v);
        v = m.ContainsKey("EC27") ? m["EC27"] : "";
        R.Ok(v.Contains("rows=NOTDECODABLE") && v.Contains("bt1 夹带旗标"), "D240.EC27.extrinsicVariableStatsFlag.reject", v);
        v = m.ContainsKey("SAU30") ? m["SAU30"] : "";
        R.Ok(v.Contains("rows=NOTDECODABLE") && v.Contains("bt1 夹带旗标"), "D240.SAU30.reject", v);
        v = m.ContainsKey("UM104") ? m["UM104"] : "";
        R.Ok(v.Contains("rows=NOTDECODABLE") && v.Contains("bt1 夹带旗标"), "D240.UM104.reject", v);
        v = m.ContainsKey("UM107") ? m["UM107"] : "";
        R.Ok(v.Contains("rows=NOTDECODABLE") && v.Contains("trait=1280 未映射"), "D240.UM107.unmappedTrait.reject", v);
        v = m.ContainsKey("ASH85") ? m["ASH85"] : "";
        R.Ok(v.Contains("ab0 type20 ctx10") && v.Contains("+boardGate") && v.Contains("chosenAbility=40"), "D240.ASH85.handCtx10.boardGate.ca40", v);
        v = m.ContainsKey("SW58") ? m["SW58"] : "";
        R.Ok(v.Contains("ab1 type20 ctx10") && v.Contains("chosenAbility=40"), "D240.SW58.handCtx10.ca40", v);
        v = m.ContainsKey("BL52") ? m["BL52"] : "";
        R.Ok(v.Contains("ab1 type20 ctx10") && v.Contains("ta=20"), "D240.BL52.handCtx10.ta20", v);
        v = m.ContainsKey("GSC37") ? m["GSC37"] : "";
        R.Ok(v.Contains("ab2 type0 ctx10") && v.Contains("ta=20"), "D240.GSC37.handCtx10.ta20", v);
        v = m.ContainsKey("SAU27") ? m["SAU27"] : "";
        R.Ok(v.Contains("chosenAbility=40"), "D240.SAU27.ca40Bt70.noHandler", v);
        v = m.ContainsKey("UM18") ? m["UM18"] : "";
        R.Ok(v.StartsWith("SKELETON|", StringComparison.Ordinal) && v.Contains("rows=DECODABLE(1)"), "D240.UM18.rowDecodableButFrameStillSkeleton", v);
        v = m.ContainsKey("AM15") ? m["AM15"] : "";
        // 会话514 最小原位适配：ta50 适配器已由 costchange 注册，AM15(Minka Lesk) 行不再停在「目标形状未注册」，而是过目标识别后由行原子拒在同行休眠 summon（非中性）＋extrinsicVariable 修正；仍 SKELETON/NOTDECODABLE 零认领。
        R.Ok(v.StartsWith("SKELETON|", StringComparison.Ordinal) && v.Contains("rows=NOTDECODABLE") && v.Contains("summon 非中性"), "D240.AM15.ta50NowRegistered.rejectedLaterAtDormantSummonNonNeutral.stillNotOwned", v);
        v = m.ContainsKey("AM38") ? m["AM38"] : "";
        R.Ok(v.Contains("ta=100"), "D240.AM38.ta100.notRegistered", v);
        v = m.ContainsKey("EC15") ? m["EC15"] : "";
        R.Ok(v.Contains("ta=52"), "D240.EC15.ta52.notRegistered", v);
        v = m.ContainsKey("GSC30") ? m["GSC30"] : "";
        // 会话514 最小原位适配：GSC30(Metamorph Leader) 的 trigger240 行 ca30 ta50 friendly minions bt2 costChange−1 现被全局 costchange_card_zones 适配器 + TacticCostChange.BuffEffectCost 行原子解出 rows=DECODABLE(1)；但骨架帧永不认领（skel==33/零计数逐项仍真），非执行回归。
        R.Ok(v.StartsWith("SKELETON|", StringComparison.Ordinal) && v.Contains("rows=DECODABLE(1)"), "D240.GSC30.rowDecodableViaCostChangeAtomButFrameStillSkeleton", v);
        R.Ok(FramesZero() && ComposerZero(), "D240.triagePureRead.noCounters", FramesText() + " | " + ComposerText());
    }

    // ── D · 真实关键词派发入口：注册但惰性；旧 lane 零回归 ────────────────────────────────────────────────────
    static void SectionRoute(OwnerAssertReporter R, List<CardDef> pool)
    {
        string[] ids = { "DA17", "DA25", "DA30", "DA32", "DA37", "DA65", "DA67" };
        foreach (var id in ids)
        {
            ResetAll();
            var ctx = Ctx(pool, seed: 541);
            var carrier = PlaceReady(ctx, 0, 2, Get(pool, id));
            var ally = PlaceReady(ctx, 0, 3, PreyCard("B541_ALLY_" + id, 20));
            var foe = PlaceReady(ctx, 1, 2, PreyCard("B541_FOE_" + id, 20));
            if (carrier == null) { R.Ok(false, "ROUTE.690." + id + ".carrierPlaced", "null"); continue; }
            string s0 = BoardState(ctx, carrier, ally, foe, ctx.Players[0].Warlord, ctx.Players[1].Warlord);
            bool handles = RuleCore.AtomTriggerFramesHandlesKeywordForTest(ctx, carrier, "teleport", null);
            bool shouldOwn = id == "DA37" || id == "DA65";                 // 会话512续：载体作用域 ta10 适配器后自然闭合的两卡
            int wantFired = id == "DA37" ? 5 : (id == "DA65" ? 6 : 0);  // DA37: FixedDamage2目标+AddStats3目标；DA65: AddStats3+AddTrait3
            int wantStat = shouldOwn ? 3 : 0, wantTrait = id == "DA65" ? 3 : 0;
            bool owned; int fired;
            int ret = RuleCore.AtomTrigger690TryExecuteForTest(ctx, 0, carrier, out owned, out fired);
            RuleCore.PumpActionQueues(ctx);
            string s1 = BoardState(ctx, carrier, ally, foe, ctx.Players[0].Warlord, ctx.Players[1].Warlord);
            if (!shouldOwn)
            {
                R.Ok(!handles, "ROUTE.690." + id + ".handlesFalse", "handles=" + handles);
                R.Ok(ret == 0 && !owned && fired == 0 && FramesZero() && ComposerZero() && s0 == s1, "ROUTE.690." + id + ".directExecuteNotOwned.zeroCountersZeroStateZeroRng", "ret=" + ret + " owned=" + owned + " fired=" + fired + " " + FramesText() + " | " + ComposerText() + " fpSame=" + (s0 == s1));
                // 真实关键词派发入口（原版 690 的引擎等价口）：旧路照走；新帧绝不被调用/计数/漂移
                RuleCore.ResetStructuredStatCostBuffForTest();
                bool firedLegacy = RuleCore.FireTriggerAtForTest(ctx, carrier, "teleport", 0, 2);
                RuleCore.PumpActionQueues(ctx);
                R.Ok(FramesZero() && ComposerZero(), "ROUTE.690." + id + ".realFireTrigger.leavesFramesInert", "firedLegacy=" + firedLegacy + " " + FramesText() + " | " + ComposerText());
                if (id == "DA30") R.Ok(firedLegacy && RuleCore.StructuredStatCostBuffExecutionsForTest == 1, "ROUTE.690.DA30.oldOwnerStillExecutes", "firedLegacy=" + firedLegacy + " scb=" + RuleCore.StructuredStatCostBuffExecutionsForTest);
            }
            else
            {
                R.Ok(handles, "ROUTE.690." + id + ".handlesTrue.naturalCarrierScope", "handles=" + handles);
                R.Ok(ret == wantFired && owned && fired == wantFired && RuleCore.AtomTriggerFramesAttemptsForTest == 1 && RuleCore.AtomTriggerFramesRunsForTest == 1 && RuleCore.AtomTriggerFramesStepsForTest == 2 && RuleCore.AtomTriggerFramesHitsForTest == wantFired && RuleCore.AtomTriggerFramesDeclinedForTest == 0 && RuleCore.AtomTriggerFramesDriftForTest == 0
                    && RuleCore.StructuredAtomRowComposerRunsForTest == 1 && RuleCore.StructuredAtomRowComposerStepsForTest == 2 && RuleCore.StructuredAtomRowComposerHitsForTest == wantFired && RuleCore.StructuredAtomRowComposerStatHitsForTest == wantStat && RuleCore.StructuredAtomRowComposerTraitHitsForTest == wantTrait && s0 != s1,
                    "ROUTE.690." + id + ".directExecuteOwned.fired" + wantFired + ".countersExact.stateChanged", "ret=" + ret + " owned=" + owned + " fired=" + fired + " " + FramesText() + " | " + ComposerText() + " fpChanged=" + (s0 != s1));
                // 真实关键词派发入口本次自己跑帧（先清计数再走 FireTriggerAtForTest；不靠直调包装）
                RuleCore.ResetAtomTriggerFramesForTest(); RuleCore.ResetStructuredAtomRowComposerForTest();
                bool firedLegacy = RuleCore.FireTriggerAtForTest(ctx, carrier, "teleport", 0, 2);
                RuleCore.PumpActionQueues(ctx);
                R.Ok(firedLegacy && RuleCore.AtomTriggerFramesAttemptsForTest == 1 && RuleCore.AtomTriggerFramesRunsForTest == 1 && RuleCore.AtomTriggerFramesStepsForTest == 2 && RuleCore.AtomTriggerFramesHitsForTest == wantFired && RuleCore.AtomTriggerFramesDriftForTest == 0
                    && RuleCore.StructuredAtomRowComposerRunsForTest == 1 && RuleCore.StructuredAtomRowComposerHitsForTest == wantFired && RuleCore.StructuredAtomRowComposerStatHitsForTest == wantStat && RuleCore.StructuredAtomRowComposerTraitHitsForTest == wantTrait,
                    "ROUTE.690." + id + ".realFireTrigger.executesFrame.fired" + wantFired, "firedLegacy=" + firedLegacy + " " + FramesText() + " | " + ComposerText());
            }
        }
        // 其它关键词/240：新帧一律不认领（即便 UM18 行级可解码）
        ResetAll();
        var c2 = Ctx(pool, seed: 542);
        var da37 = PlaceReady(c2, 0, 2, Get(pool, "DA37"));
        R.Ok(!RuleCore.AtomTriggerFramesHandlesKeywordForTest(c2, da37, "rally", null), "ROUTE.690.wrongKeywordRally.false", "");
        R.Ok(!RuleCore.AtomTriggerFramesHandlesKeywordForTest(c2, da37, "whileinplayvariable", null), "ROUTE.690.carrierAsked240.false", "");
        R.Ok(!RuleCore.AtomTriggerFramesHandlesKeywordForTest(c2, da37, null, null), "ROUTE.690.keywordNull.false", "");
        R.Ok(!RuleCore.AtomTriggerFramesHandlesKeywordForTest(null, null, "teleport", null), "ROUTE.690.argsNull.false", "");
        var um18 = PlaceReady(c2, 0, 3, Get(pool, "UM18"));
        R.Ok(!RuleCore.AtomTriggerFramesHandlesKeywordForTest(c2, um18, "whileinplayvariable", null), "ROUTE.240.UM18.handlesFalse.despiteRowDecodable", "");
        var gof11 = PlaceReady(c2, 0, 4, Get(pool, "GOF11"));
        R.Ok(!RuleCore.AtomTriggerFramesHandlesKeywordForTest(c2, gof11, "whileinplayvariable", null), "ROUTE.240.GOF11.handlesFalse", "");
        R.Ok(FramesZero() && ComposerZero(), "ROUTE.handlesPureRead.noCounters", FramesText() + " | " + ComposerText());
    }

    // ── E · 合成夹具：现有适配器/原子可闭合的「去掉 includeSelf」形 ─────────────────────────────────────────────
    const string Da37Row1Head = "\"includeMinions\":1,\"includeSelf\":1},\"damage\":{\"minDamage\":3,\"maxDamage\":3,\"damageType\":0,\"valueOptions\":0},\"buff\":{\"buffType\":1,\"meleeAttackChange\":2}";
    const string Da37Row1Fix = "\"includeMinions\":1},\"damage\":{\"minDamage\":3,\"maxDamage\":3,\"damageType\":0,\"valueOptions\":0},\"buff\":{\"buffType\":1,\"meleeAttackChange\":2}";
    const string Da65Row0Head = "\"includeMinions\":1,\"includeSelf\":1},\"buff\":{\"untilEndOfTurn\":1,\"buffType\":1,\"meleeAttackChange\":3}";
    const string Da65Row0Fix = "\"includeMinions\":1},\"buff\":{\"untilEndOfTurn\":1,\"buffType\":1,\"meleeAttackChange\":3}";
    const string Da65Row1Head = "\"includeMinions\":1,\"includeSelf\":1},\"buff\":{\"untilEndOfTurn\":1,\"buffType\":3,\"trait\":310}";
    const string Da65Row1Fix = "\"includeMinions\":1},\"buff\":{\"untilEndOfTurn\":1,\"buffType\":3,\"trait\":310}";

    static void SectionSynth(OwnerAssertReporter R, List<CardDef> pool, string original)
    {
        var da37 = Get(pool, "DA37"); var da65 = Get(pool, "DA65");
        R.Ok(da37 != null && da65 != null, "SYNTH.cardsInPool", "da37=" + (da37 != null) + " da65=" + (da65 != null));
        if (da37 == null || da65 == null) return;

        // 1) DA37 合成形 → ACCEPTED（整卡 2 行）
        string fix37 = ReplaceInCard(original, "DA37", Da37Row1Head, Da37Row1Fix);
        R.Ok(!string.IsNullOrEmpty(fix37) && fix37 != original, "SYNTH.DA37.mutationLocated", "len=" + (fix37 == null ? -1 : fix37.Length));
        if (!string.IsNullOrEmpty(fix37) && fix37 != original)
        {
            RuleCore.ResetAtomTriggerFramesForTest(); RuleCore.ResetStructuredAtomRowComposerForTest();
            try
            {
                bool inst = CardAbilitiesTruth.InstallFromJson(fix37);
                string why = RuleCore.AtomTrigger690DecodeWhyForTest(da37);
                R.Ok(inst && why.StartsWith("ACCEPTED|", StringComparison.Ordinal), "SYNTH.DA37.noIncludeSelf.accepted2Rows", why);
                // 旧 owner 卡不受突变影响（仍 LEGACY_PREEMPT）；其它 live 690 卡仍不被新帧认领
                string pre30 = RuleCore.AtomTrigger690DecodeWhyForTest(Get(pool, "DA30"));
                string still25 = RuleCore.AtomTrigger690DecodeWhyForTest(Get(pool, "DA25"));
                R.Ok(pre30.StartsWith("LEGACY_PREEMPT", StringComparison.Ordinal) && still25.StartsWith("NOTMINE", StringComparison.Ordinal), "SYNTH.DA37.mutantDoesNotLeakToOtherCards", "DA30=" + pre30.Substring(0, Math.Min(30, pre30.Length)) + " DA25=" + still25.Substring(0, Math.Min(30, still25.Length)));
                R.Ok(FramesZero() && ComposerZero(), "SYNTH.DA37.decodePureRead.noCounters", FramesText() + " | " + ComposerText());

                // 2) DA37 合成形真执行：敌方固定 3 点、友方 +2 近战永久、零 RNG
                ResetAll();
                var ctx = Ctx(pool, seed: 543);
                var carrier = PlaceReady(ctx, 0, 2, da37);
                var ally = PlaceReady(ctx, 0, 3, PreyCard("B541_SYN_ALLY", 20));
                var foe = PlaceReady(ctx, 1, 2, PreyCard("B541_SYN_FOE", 20));
                var ownW = ctx.Players[0].Warlord; var foeW = ctx.Players[1].Warlord;
                int cA0 = carrier.Attack, aA0 = ally.Attack, wA0 = ownW.Attack, fH0 = foe.Health, wH0 = foeW.Health, fA0 = foe.Attack, wAtk0 = foeW.Attack, rng0 = ctx.RandomNumbersIndex;
                ResetAll();
                int rng1 = ctx.RandomNumbersIndex;
                bool owned; int fired;
                int ret = RuleCore.AtomTrigger690TryExecuteForTest(ctx, 0, carrier, out owned, out fired);
                RuleCore.PumpActionQueues(ctx);
                bool deltas = carrier.Attack == cA0 + 2 && ally.Attack == aA0 + 2 && ownW.Attack == wA0 + 2 && carrier.RangedAttack == 0 && carrier.Armor == 2 && carrier.MaxHealth == 9
                    && foe.Health == fH0 - 3 && foeW.Health == wH0 - 3 && foe.Attack == fA0 && foeW.Attack == wAtk0;
                R.Ok(owned && ret == fired && fired == 5 && deltas, "SYNTH.DA37.execute.accepted.enemyMinionAndHero3.friendlyCarrierAllyHeroMeleePlus2.permanent", "owned=" + owned + " ret=" + ret + " fired=" + fired + " carrier.atk=" + carrier.Attack + " ally.atk=" + ally.Attack + " ownW.atk=" + ownW.Attack + " foe.hp=" + foe.Health + "/" + fH0 + " foeW.hp=" + foeW.Health + "/" + wH0 + " foe.atk=" + foe.Attack + " foeW.atk=" + foeW.Attack);
                R.Ok(ctx.RandomNumbersIndex == rng0 && ctx.RandomNumbersIndex == rng1, "SYNTH.DA37.execute.zeroRng", "rng0=" + rng0 + " rngAfter=" + ctx.RandomNumbersIndex);
                R.Ok(RuleCore.AtomTriggerFramesAttemptsForTest == 1 && RuleCore.AtomTriggerFramesRunsForTest == 1 && RuleCore.AtomTriggerFramesStepsForTest == 2 && RuleCore.AtomTriggerFramesHitsForTest == fired && RuleCore.AtomTriggerFramesDeclinedForTest == 0 && RuleCore.AtomTriggerFramesDriftForTest == 0,
                    "SYNTH.DA37.execute.frameCounters.att1.runs1.steps2.hits5.declined0.drift0", FramesText());
                R.Ok(RuleCore.StructuredAtomRowComposerRunsForTest == 1 && RuleCore.StructuredAtomRowComposerStepsForTest == 2 && RuleCore.StructuredAtomRowComposerHitsForTest == fired && RuleCore.StructuredAtomRowComposerDeclinedForTest == 0 && RuleCore.StructuredAtomRowComposerDriftForTest == 0
                    && RuleCore.StructuredAtomRowComposerStatHitsForTest == 3 && RuleCore.StructuredAtomRowComposerTraitHitsForTest == 0 && RuleCore.StructuredAtomRowComposerHealsForTest == 0,
                    "SYNTH.DA37.execute.sharedComposerCounters.runs1.steps2.hits5.statHits3.others0", ComposerText());
                // 永久性：对 carrier/ally 扫全部到期档不撤 AddStats
                int rev = carrier.RevertBuffs(true, 0) + carrier.RevertBuffs(true, 1) + carrier.RevertBuffs(false, 0) + carrier.RevertBuffs(false, 1);
                R.Ok(rev == 0 && carrier.Attack == cA0 + 2 && ally.Attack == aA0 + 2, "SYNTH.DA37.addStatsPermanent.sweepRemoves0", "rev=" + rev + " carrier.atk=" + carrier.Attack + " ally.atk=" + ally.Attack);
                // 已认领后再次直接调用：每次新施放再结算一次（同帧重复触发语义先沿既有 v23 逐次结算口径；未做原版多次触发动态对拍）
                ResetAll();
                bool owned2; int fired2;
                int ret2 = RuleCore.AtomTrigger690TryExecuteForTest(ctx, 0, carrier, out owned2, out fired2);
                R.Ok(owned2 && ret2 == fired2 && fired2 == 5 && carrier.Attack == cA0 + 4 && ally.Attack == aA0 + 4 && foe.Health == fH0 - 6 && foeW.Health == wH0 - 6, "SYNTH.DA37.execute.secondTriggerAccumulates", "ret2=" + ret2 + " fired2=" + fired2 + " carrier.atk=" + carrier.Attack + " ally.atk=" + ally.Attack + " foe.hp=" + foe.Health + " foeW.hp=" + foeW.Health);
            }
            finally { CardAbilitiesTruth.InstallFromJson(original); ResetAll(); }
        }

        // 3) DA65 合成形（两行各去 includeSelf）→ ACCEPTED
        string fix65 = ReplaceInCard(original, "DA65", Da65Row0Head, Da65Row0Fix);
        fix65 = ReplaceInCard(fix65, "DA65", Da65Row1Head, Da65Row1Fix);
        R.Ok(!string.IsNullOrEmpty(fix65) && fix65 != original, "SYNTH.DA65.mutationLocated", "len=" + (fix65 == null ? -1 : fix65.Length));
        if (!string.IsNullOrEmpty(fix65) && fix65 != original)
        {
            ResetAll();
            try
            {
                bool inst = CardAbilitiesTruth.InstallFromJson(fix65);
                string why = RuleCore.AtomTrigger690DecodeWhyForTest(da65);
                R.Ok(inst && why.StartsWith("ACCEPTED|", StringComparison.Ordinal), "SYNTH.DA65.noIncludeSelf.accepted", why);
                R.Ok(FramesZero() && ComposerZero(), "SYNTH.DA65.decodePureRead.noCounters", FramesText() + " | " + ComposerText());
            }
            finally { CardAbilitiesTruth.InstallFromJson(original); ResetAll(); }
        }

        // 4) 头闸/资格负例（在 DA37 合成形上逐项破坏）
        if (!string.IsNullOrEmpty(fix37) && fix37 != original)
        {
            string trig = "\"trigger\":690,\"logic\"";
            MutantNotMine(R, fix37, original, da37, trig, "\"trigger\":690,\"triggerValue\":1,\"logic\"", "triggerValueNonZero", "triggerValue/priority/randomAbilityChoice/abilityContext=1/0/0/0");
            MutantNotMine(R, fix37, original, da37, trig, "\"trigger\":690,\"priority\":1,\"logic\"", "priorityNonZero", "=0/1/0/0");
            MutantNotMine(R, fix37, original, da37, trig, "\"trigger\":690,\"randomAbilityChoice\":1,\"logic\"", "randomAbilityChoiceNonZero", "=0/0/1/0");
            MutantNotMine(R, fix37, original, da37, trig, "\"trigger\":690,\"abilityContext\":10,\"logic\"", "abilityContextHandNonZero", "=0/0/0/10");
            MutantNotMine(R, fix37, original, da37, trig, "\"trigger\":690,\"actingCardCriteria\":{\"targetsAffected\":10},\"logic\"", "actingGatePresent", "acting/target/board/multiCount");
            MutantNotMine(R, fix37, original, da37, trig, "\"trigger\":690,\"targetCriteria\":{\"targetsAffected\":20},\"logic\"", "targetGatePresent", "acting/target/board/multiCount");
            MutantNotMine(R, fix37, original, da37, trig, "\"trigger\":690,\"boardCriteria\":{\"referenceValue\":1},\"logic\"", "boardGatePresent", "acting/target/board/multiCount");
            MutantNotMine(R, fix37, original, da37, trig, "\"trigger\":690,\"multiCountCriteria\":{\"targetsAffected\":10},\"logic\"", "multiCountGatePresent", "acting/target/board/multiCount");
            MutantNotMine(R, fix37, original, da37, "\"teleport\",\"_trait\":1230", "\"rally\",\"_trait\":10", "teleportTraitMissing", "IsEligible=false");
            // 行级负例：把 row0 固定伤害改成区间 → LineA.FixedDamage Rejected → 整卡 NOTMINE（零半执行）
            MutantNotMine(R, fix37, original, da37, "\"minDamage\":3,\"maxDamage\":3,\"damageType\":0,\"valueOptions\":0", "\"minDamage\":2,\"maxDamage\":3,\"damageType\":0,\"valueOptions\":0", "row0DamageRangeRejected", "非固定正整数");
            // 行级负例：row1 加回 includeSelf → 目标适配器 NotMine → 整卡 NOTMINE（原 live 形状）
            MutantNotMine(R, fix37, original, da37, "\"targetsAffected\":10,\"friendlyUnits\":1,\"includeHero\":1,\"includeMinions\":1},\"damage\":{\"minDamage\":3", "\"targetsAffected\":10,\"friendlyUnits\":1,\"includeHero\":1,\"includeMinions\":1,\"keywordFilter\":10},\"damage\":{\"minDamage\":3", "row1KeywordFilterInjected.notMine", "ta=10");
            R.Ok(FramesZero() && ComposerZero(), "SYNTH.negatives.noCounters", FramesText() + " | " + ComposerText());
        }
    }
    static void MutantNotMine(OwnerAssertReporter R, string baseMutated, string original, CardDef card, string find, string replace, string label, string expectSub)
    {
        string mutated = ReplaceInCard(baseMutated, card.Id, find, replace);
        if (string.IsNullOrEmpty(mutated) || mutated == baseMutated) { R.Ok(false, "SYNTH.NEG." + label + ".mutationLocated", "mutation not found: " + find); return; }
        try
        {
            bool inst = CardAbilitiesTruth.InstallFromJson(mutated);
            string why = RuleCore.AtomTrigger690DecodeWhyForTest(card);
            bool ok = inst && why.StartsWith("NOTMINE", StringComparison.Ordinal) && why.IndexOf(expectSub, StringComparison.Ordinal) >= 0;
            R.Ok(ok, "SYNTH.NEG." + label + ".notMine." + expectSub.Replace(' ', '_'), why);
            R.Ok(FramesZero() && ComposerZero(), "SYNTH.NEG." + label + ".zeroCounters", FramesText() + " | " + ComposerText());
        }
        finally { CardAbilitiesTruth.InstallFromJson(baseMutated); }
        // 还原后合成正形仍可解码（恢复生效）
        string back = RuleCore.AtomTrigger690DecodeWhyForTest(card);
        R.Ok(back.StartsWith("ACCEPTED|", StringComparison.Ordinal), "SYNTH.NEG." + label + ".restoredStillAccepted", back);
    }

    public static void Run()
    {
        var R = new OwnerAssertReporter(Tag);
        List<CardDef> pool = null;
        string originalTruth = null;
        try
        {
            pool = CardDatabase.Load();
            CardAbilitiesTruth.WarmUp();
            var raw = Resources.Load<TextAsset>("cards_truth");
            originalTruth = raw != null ? raw.text : null;
        }
        catch (Exception e) { R.Ok(false, "setup.loadPoolOrTruth", e.GetType().Name + ": " + e.Message); }
        R.Ok(pool != null && pool.Count > 1000 && CardAbilitiesTruth.IsLoaded, "setup.poolAndTruthLoaded", "pool=" + (pool == null ? -1 : pool.Count) + " truth=" + CardAbilitiesTruth.Count);
        R.Ok(!string.IsNullOrEmpty(originalTruth), "setup.truthRawText", "len=" + (originalTruth == null ? -1 : originalTruth.Length));
        ResetAll();
        if (pool != null && CardAbilitiesTruth.IsLoaded)
        {
            R.Section("A.REG.registry", () => SectionReg(R, pool));
            R.Section("B.DATA690.liveTriage", () => SectionData690(R, pool));
            R.Section("C.DATA240.liveTriage", () => SectionData240(R, pool));
            R.Section("D.ROUTE.realTeleportEntry.inert.oldOwnerStillRuns", () => SectionRoute(R, pool));
            if (!string.IsNullOrEmpty(originalTruth))
            {
                R.Section("E.SYNTH.existingAdaptersAtomsClosure", () => SectionSynth(R, pool, originalTruth));
                try { CardAbilitiesTruth.InstallFromJson(originalTruth); } catch { }
            }
        }
        ResetAll();
        R.Finish();
    }
}
