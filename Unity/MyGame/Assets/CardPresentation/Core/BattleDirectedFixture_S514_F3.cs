// 会话514 F3：TacticUtility 族（ResetDuty＋HandBuffCost）Player L2 定向夹具（仅测试）
//
// ── 范围（只新增本 partial 文件；⛔ 不改主文件 switch / 既有 helper / 产品 / truth / 台账 / 断言）────────────────────────────
//   被测产品：d:/4/Unity/MyGame/Assets/RuleEngine/Core/StructuredAbility_AtomComposer_TacticUtilityBulk.cs
//     帧 trigger0_tactic_utility_bulk（Order=100）：
//       · TacticUtility.ResetDuty（ca475 resetDuty）→ 唯一原语 RuleCore.AddResetDuty(ctx,t,Instant)（出队无条件清 ActiveAbilityUsed = 原版 +0x4c）
//       · LineA.DrawExpanded（ca0 pa10 ta65）→ 己方牌库定向抽 1 部队（既有 Dd2DrawSpecificInstance）
//       · TacticUtility.HandBuffCost（ca50 buffHand · buffType2 costChange 负固定值 · until* 全零永久 · handBuff.targetCriteria ta50 己方手牌部队按 keywordFilter）
//         → 既有唯一原语 RunHandBuffRowOfEnchantment（B115_W20）
//   三景（全部真手牌 · 真 BattleDriver.SimulatePlay → LocalAct → RuleCore.PlayCard → 真扣费/离手/入弃牌/正文/结算泵 → RefreshAll）：
//     ATOM_S514_F3_AM47   Press the Attack（可见战术，runtime type=tactic，cost3，targeted=0，truth maxTargets=1 仅展示/AI 元数据）
//                         truth：AM47|normal|0|0 ca475 ta10 friendlyUnits1 includeHero1 includeMinions1（友方督军＋全部非残骸己方部队）
//                                AM47|normal|0|1 ca0 pa10 ta65 friendlyUnits1 includeMinions1 maxTargets1（己方牌库唯一部队入手）
//                         L1 读数（healmana/报告.md §五 · B560 POS_LIVE A）：真 PlayCard 能量 20→17；己方督军＋部队 ActiveAbilityUsed true→false；
//                         敌方不动；定向抽牌库唯一部队入手（另一张战术未抽）；runs+1 steps+2 hits+4 resetDutyHits+3 declined+0 drift+0；
//                         DutyUsed/Exhausted/AttacksThisTurn/属性/TempBuffs 保持；0 RNG（单候选不裁剪）。
//     ATOM_S514_F3_GOF53  Extractor Rig（可见防御，runtime type=defence / cardType20 / spellType210，cost0，targeted=0）
//                         truth：GOF53|normal|0|0 ca50 buffHand −2 永久，keywordFilter=10(Vehicle)，limitedUses/numberOfUses=1/1，同行休眠 summon={GOF1,GOF1} 不召唤。
//                         L1 读数（B560 POS_LIVE C 真 PlayCard）：能量 20→20；手牌真池 ASH81(载具) Cost 4→2；ASH62(步兵) 4→4；AM47(战术) 3→3 不变；
//                         runs+1 steps+1 hits+1 handBuffHits+1；盘面/牌库不变（休眠 summon 不召唤 GOF1）；0 RNG。
//     ATOM_S514_F3_SOR61  Guidance of the Saints（可见防御，runtime type=defence / cardType20 / spellType210，cost0，targeted=0）
//                         truth：SOR61|normal|0|0 ca50 buffHand −2 永久，keywordFilter=5(Infantry)，limitedUses/numberOfUses=1/1，同行休眠 summon={GOF1,GOF1} 不召唤。
//                         L1 读数（B560 POS_LIVE D 直驱同帧，未验自然 PlayCard）：ASH62(步兵) 4→2、AM12(步兵) 3→1；ASH81(载具) 4→4；AM47(战术) 3→3；
//                         敌方手牌 ASH81 4→4 不变；runs+1 steps+1 hits+2 handBuffHits+2；无召唤/0 RNG。本夹具走真手牌自然 SimulatePlay，是否被产品入口接受由 RESULT playCode/afterPlayOk 实证。
//
// ── 入口/摆盘（明示预备，全部只在本夹具内、只对本局 ctx 生效）──────────────────────────────────────────────────────────────
//   三景同：EnsureMyTurn(drv) → RaiseEnergy(ctx, me)（仅夹具把 Energy/MaxEnergy 抬到 20/20，够付真卡费用）
//           → V11ClearMinions(ctx)（清双方非督军槽，得确定盘面）→ V18ClearOwnHand(ctx, me, out ids)（清本机初始手牌，得确定手牌集）
//           → AddToHand(ctx, me, 真 CardDef)（真 CardInstance 直接入手；不伪造抽牌事件；真卡取自 CardDatabase.Load()/FindCard）
//           → 取 engineHandIdx = HandIndexOf(ctx, me, 被策牌实例) → drv.SimulatePlay(engineHandIdx, -1)（三卡 runtime targeted=0）
//           → RuleCore.PumpActionQueues → WaitForSeconds(1.5) → PumpActionQueues → 只读引擎状态 / ForTest 计数 / 原子日志原文。
//   AM47 明示预备：
//     · 盘面真卡直接摆盘（V11InjectEnemyUnit 建真 UnitState，不走召唤/不燃触发）：己方 uA=SW5(slot3) · uB=AM12(slot5) · 友方残骸 uRem=ASH62(slot2, IsRemnant=true)；
//       敌方 eA=DA5(slot6) · eB=SW5(slot7)；双方督军天然在场。
//     · 直接置公开字段作见证（原版这些位由真主动能力/真攻击/回合开始/疲劳置位；夹具不真用主动技能以免引入额外伤害/随机，属明示预备）：
//       己方督军 ActiveAbilityUsed=true DutyUsed=true；uA ActiveAbilityUsed=true DutyUsed=true Exhausted=true AttacksThisTurn=2；uB ActiveAbilityUsed=true DutyUsed=true；
//       uRem ActiveAbilityUsed=true DutyUsed=true；敌方 eA ActiveAbilityUsed=true DutyUsed=true；eB ActiveAbilityUsed=true；敌方督军 ActiveAbilityUsed=true。
//       期望：己方督军/uA/uB 的 ActiveAbilityUsed true→false；上述其余位（DutyUsed/Exhausted/AttacksThisTurn/属性/TempBuffs）保持；
//             友方残骸（IsRemnant=true）不在 ta10 clean 目标池 ⇒ ActiveAbilityUsed 保持 true；敌方全部（含督军）保持 true 且逐字段不变。
//     · 牌库明示预备（主文件无既有牌库填充 helper；同 B560 L1 直接操作 ctx 公开规则状态）：记录原牌库后 ps.Deck.Clear()，用 ctx.NewInstance(真 CardDef) 填 3 张：
//       index0 ASH62(真部队 Infantry) · index1 AM40(真战术 Full Throttle) · index2/top TL41(真战术 Overwhelming Swarm)。
//       牌库顶=列表末尾；定向抽必须跳过顶部两张战术，抽到唯一部队 ASH62（若实现只抽顶会抽到战术 ⇒ drawOk=False）。单候选 maxTargets=1 不裁剪 ⇒ 0 RNG。
//   GOF53/SOR61 明示预备：
//     · 己方手牌清空后预置真 CardInstance：GOF53 = [ASH81(载具 Vehicle keyword10, 印4), ASH62(步兵 keyword5, 印4), AM47(战术, 印3), GOF53(被测, 0)]；
//       SOR61 = [ASH81, ASH62, AM12(步兵 Flamer Trooper keyword5, 印3), AM47, SOR61(被测, 0)]。最后一张 = 被测牌（HandIndexOf 取 engineHandIdx）。
//     · 敌方手牌追加 1 张真 ASH81 作对照（敌方手牌载具价打出前后必须相等；只作相对比较，不硬钉敌方绝对值——敌手可能有先前回合留下的费用修正）。
//     · 盘面/牌库/弃牌一律不动；不结束回合、不推 AI（到期/永久跨回合不在本批三景断言范围）。
//   ⛔ 不直调任何 TryExecute*ForTest / 内部执行体；不改规则/truth/RNG/产品文件；只读 ForTest 计数与 ctx.Events 原文；仅定向 L2，不是批验收/核销。
// ══════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════
using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using CardPresentation;
using RuleEngine;
using UnityEngine;

public static partial class BattleDirectedFixture
{
    /// <summary>本文件三景的 case 标签（主对话照抄进 RunIfRequested 主 switch；本文件不改主 switch）。</summary>
    public static readonly string[] S514F3Cases = { "ATOM_S514_F3_AM47", "ATOM_S514_F3_GOF53", "ATOM_S514_F3_SOR61" };

    // ── 只读计数聚合（本帧独立计数 + 既有内置 v23 九计数/旧聚合 + LineA.DrawExpanded 计数）────────────────────────────────
    sealed class S514F3Atom
    {
        public S513Atom Base;                    // 既有 S513AtomNow：内置 v23 九计数 + 旧 V21/V20 聚合 + mana/summon/frame/legacy 计数
        public int URuns, USteps, UHits, UDeclined, UDrift, UReset, UHandBuff;   // 本帧独立计数（源码 _tacticUtility*）
        public int DrawRows, DrawTop, DrawTutor;                                  // LineA.DrawExpanded 独立计数（AM47 第二行）
    }

    static S514F3Atom S514F3AtomNow()
    {
        return new S514F3Atom
        {
            Base = S513AtomNow(),
            URuns = RuleCore.StructuredTacticUtilityRunsForTest,
            USteps = RuleCore.StructuredTacticUtilityStepsForTest,
            UHits = RuleCore.StructuredTacticUtilityHitsForTest,
            UDeclined = RuleCore.StructuredTacticUtilityDeclinedForTest,
            UDrift = RuleCore.StructuredTacticUtilityDriftRejectsForTest,
            UReset = RuleCore.StructuredTacticUtilityResetHitsForTest,
            UHandBuff = RuleCore.StructuredTacticUtilityHandBuffHitsForTest,
            DrawRows = RuleCore.StructuredAtomRowComposerDrawExpandedRowsForTest,
            DrawTop = RuleCore.StructuredAtomRowComposerDrawExpandedTopDrawsForTest,
            DrawTutor = RuleCore.StructuredAtomRowComposerDrawExpandedTutorDrawsForTest,
        };
    }

    /// <summary>扁平 k=v 文本，无方括号（供 countersBefore[..] / countersAfterPlay[..] 安全内嵌）。</summary>
    static string S514F3AtomText(S514F3Atom c)
    {
        if (c == null) return "null";
        return S513AtomText(c.Base)
             + " || utilityRuns=" + c.URuns + " utilitySteps=" + c.USteps + " utilityHits=" + c.UHits + " utilityDeclined=" + c.UDeclined + " utilityDrift=" + c.UDrift
             + " utilityResetDutyHits=" + c.UReset + " utilityHandBuffHits=" + c.UHandBuff
             + " drawExpandedRows=" + c.DrawRows + " drawExpandedTopDraws=" + c.DrawTop + " drawExpandedTutorDraws=" + c.DrawTutor;
    }

    static string S514F3UtilityDelta(S514F3Atom b, S514F3Atom a)
    {
        if (b == null || a == null) return "null";
        return "uRunsDelta=" + (a.URuns - b.URuns) + " uStepsDelta=" + (a.USteps - b.USteps) + " uHitsDelta=" + (a.UHits - b.UHits) + " uDeclinedDelta=" + (a.UDeclined - b.UDeclined)
             + " uDriftDelta=" + (a.UDrift - b.UDrift) + " uResetDutyHitsDelta=" + (a.UReset - b.UReset) + " uHandBuffHitsDelta=" + (a.UHandBuff - b.UHandBuff)
             + " drawExpandedRowsDelta=" + (a.DrawRows - b.DrawRows) + " drawExpandedTopDrawsDelta=" + (a.DrawTop - b.DrawTop) + " drawExpandedTutorDrawsDelta=" + (a.DrawTutor - b.DrawTutor);
    }

    /// <summary>会话511/512 旧独立 lane（mana/summon/frame）与旧 Scb/Dh/Pilot 计数全 Δ0（本帧 Dispatch 不触碰它们）。</summary>
    static bool S514F3LegacyLaneZero(S513Atom b, S513Atom a)
    {
        if (b == null || a == null) return false;
        return a.ManaRows == b.ManaRows && a.ManaApplied == b.ManaApplied && a.ManaSpirit == b.ManaSpirit && a.ManaFaith == b.ManaFaith && a.ManaQuest == b.ManaQuest && a.ManaCreate == b.ManaCreate && a.ManaRefill == b.ManaRefill
            && a.SumRows == b.SumRows && a.SumRounds == b.SumRounds && a.Summoned == b.Summoned && a.SumVfx == b.SumVfx
            && a.FrameAtt == b.FrameAtt && a.FrameRuns == b.FrameRuns && a.FrameSteps == b.FrameSteps && a.FrameHits == b.FrameHits && a.FrameDeclined == b.FrameDeclined && a.FrameDrift == b.FrameDrift
            && a.ScbExec == b.ScbExec && a.DhExec == b.DhExec && a.PilotExec == b.PilotExec;
    }

    /// <summary>TempBuffs 条数：null 表按 0 计（只读）。</summary>
    static int S514F3TmpN(UnitState u) { int n = V18TempCount(u); return n < 0 ? 0 : n; }

    /// <summary>单位只读扁平快照：能力位/DutyUsed/Exhausted/AttacksThisTurn/TempBuffs 条数 + 面板（用于「动了哪些、没动哪些」逐字段对照）。</summary>
    static string S514F3UnitFlags(UnitState u)
    {
        if (u == null) return "unit=null";
        return "id=" + (u.Card != null ? u.Card.Id : "?") + " used=" + (u.ActiveAbilityUsed ? 1 : 0) + " dutyUsed=" + (u.DutyUsed ? 1 : 0) + " exhausted=" + (u.Exhausted ? 1 : 0) + " attacksThisTurn=" + u.AttacksThisTurn
             + " tmp=" + S514F3TmpN(u) + " atk=" + u.Attack + " rng=" + u.RangedAttack + " arm=" + u.Armor + " hp=" + u.Health + "/" + u.MaxHealth + " alive=" + (u.IsAlive ? 1 : 0) + " remnant=" + (u.IsRemnant ? 1 : 0);
    }

    /// <summary>手牌实例费用简报（只读）：RuleCore.CostOf(ctx, seat, inst) 按份现价 + CostOf(ctx, seat, def) 模板印价。</summary>
    static string S514F3CostBrief(BattleContext ctx, int seat, CardInstance inst)
    {
        if (inst == null) return "null";
        string id = inst.Card != null ? inst.Card.Id : "?";
        int cost = RuleCore.CostOf(ctx, seat, inst);
        int printed = inst.Card != null ? RuleCore.CostOf(ctx, seat, inst.Card) : -1;
        return id + "#" + inst.Id + " cost=" + cost + " printed=" + printed;
    }

    static string S514F3ZoneIds(List<CardInstance> zone)
    {
        if (zone == null || zone.Count == 0) return "(empty)";
        var sb = new StringBuilder();
        for (int i = 0; i < zone.Count; i++)
        {
            if (i > 0) sb.Append(',');
            var c = zone[i];
            sb.Append(c == null || c.Card == null ? "?" : c.Card.Id).Append('#').Append(c != null ? c.Id : 0);
        }
        return sb.ToString();
    }

    static bool S514F3SameRefs(List<CardInstance> now, List<CardInstance> baseline)
    {
        if (now == null || baseline == null || now.Count != baseline.Count) return false;
        for (int i = 0; i < baseline.Count; i++) if (!ReferenceEquals(now[i], baseline[i])) return false;
        return true;
    }

    static int S514F3CountOnBoard(BattleContext ctx, string cardId)
    {
        int n = 0;
        if (ctx == null || ctx.Players == null) return 0;
        for (int p = 0; p < 2; p++)
            for (int s = 0; s < BoardSpec.Size; s++)
            {
                var u = ctx.Players[p].Board[s];
                if (u != null && u.Card != null && u.Card.Id == cardId) n++;
            }
        return n;
    }

    // ════════════════════════════════════════════════════════════════════════════════════════════════════════
    //  ATOM_S514_F3_AM47 · Press the Attack（真手牌真打；ca475 ResetDuty ＋ ca0 pa10 ta65 定向抽部队）
    // ════════════════════════════════════════════════════════════════════════════════════════════════════════
    static IEnumerator S514F3RunAm47(BattleDriver drv)
    {
        string fx = "ATOM_S514_F3_AM47", cardId = "AM47";
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx == null || ctx.IsOver) { E(fx + ": battle over/null ctx before setup"); yield break; }
        var def = FindCard(cardId);
        var defWolf = FindCard("SW5"); var defFlamer = FindCard("AM12"); var defAvenger = FindCard("ASH62"); var defApo = FindCard("DA5");
        var defDeckTroop = FindCard("ASH62"); var defDeckTacA = FindCard("AM40"); var defDeckTacB = FindCard("TL41");
        if (def == null || defWolf == null || defFlamer == null || defAvenger == null || defApo == null || defDeckTroop == null || defDeckTacA == null || defDeckTacB == null)
        { E(fx + ": CardDatabase 缺真卡 AM47/SW5/AM12/ASH62/DA5/AM40/TL41 ⇒ 如实中止"); yield break; }
        if (drv == null || ctx == null) { E(fx + ": no driver/ctx"); yield break; }
        RaiseEnergy(ctx, me);
        int cleared = V11ClearMinions(ctx);
        string removedIds; int removedHand = V18ClearOwnHand(ctx, me, out removedIds);
        var ps = ctx.Players[me]; var os = ctx.Players[foe];
        var wMy = ps.Warlord; var wFoe = os.Warlord;
        if (wMy == null || wFoe == null) { E(fx + "_NOT_HIT_SETUP: 缺督军"); yield break; }

        // 明示预备：真卡直接摆盘（己方 2 个非残骸部队 + 1 个友方残骸 + 敌方 2 个部队；督军天然在场）。
        int sA = BoardSlots.SlotOf(BoardSlots.Left, 0);      // 3
        int sB = BoardSlots.SlotOf(BoardSlots.Right, 0);     // 5
        int sRem = BoardSlots.SlotOf(BoardSlots.Left, 1);    // 2
        int sEa = BoardSlots.SlotOf(BoardSlots.Right, 1);    // 6
        int sEb = BoardSlots.SlotOf(BoardSlots.Right, 2);    // 7
        var uA = V11InjectEnemyUnit(ctx, me, sA, defWolf);
        var uB = V11InjectEnemyUnit(ctx, me, sB, defFlamer);
        var uRem = V11InjectEnemyUnit(ctx, me, sRem, defAvenger, -1, true, false);
        var eA = V11InjectEnemyUnit(ctx, foe, sEa, defApo);
        var eB = V11InjectEnemyUnit(ctx, foe, sEb, defWolf);
        if (uA == null || uB == null || uRem == null || eA == null || eB == null)
        { E(fx + "_NOT_HIT_SETUP: 见证注入失败 sA=" + sA + " sB=" + sB + " sRem=" + sRem + " sEa=" + sEa + " sEb=" + sEb); yield break; }

        // 明示预备：直接置公开状态位（见文件头）。原版这些位由真主动能力/真攻击/回合开始置位；夹具不走真技能以免引入额外伤害/随机。
        wMy.ActiveAbilityUsed = true; wMy.DutyUsed = true;
        uA.ActiveAbilityUsed = true; uA.DutyUsed = true; uA.Exhausted = true; uA.AttacksThisTurn = 2;
        uB.ActiveAbilityUsed = true; uB.DutyUsed = true;
        uRem.ActiveAbilityUsed = true; uRem.DutyUsed = true;
        eA.ActiveAbilityUsed = true; eA.DutyUsed = true;
        eB.ActiveAbilityUsed = true;
        wFoe.ActiveAbilityUsed = true;

        string wFlags0 = S514F3UnitFlags(wMy), uAFlags0 = S514F3UnitFlags(uA), uBFlags0 = S514F3UnitFlags(uB), remFlags0 = S514F3UnitFlags(uRem);
        string eAFlags0 = S514F3UnitFlags(eA), eBFlags0 = S514F3UnitFlags(eB), wFoeFlags0 = S514F3UnitFlags(wFoe);
        bool wUsed0 = wMy.ActiveAbilityUsed, wDuty0 = wMy.DutyUsed, wExh0 = wMy.Exhausted; int wAtkTurn0 = wMy.AttacksThisTurn, wTmp0 = S514F3TmpN(wMy);
        bool uAUsed0 = uA.ActiveAbilityUsed, uADuty0 = uA.DutyUsed, uAExh0 = uA.Exhausted; int uAAtkTurn0 = uA.AttacksThisTurn, uATmp0 = S514F3TmpN(uA);
        bool uBUsed0 = uB.ActiveAbilityUsed, uBDuty0 = uB.DutyUsed, uBExh0 = uB.Exhausted; int uBAtkTurn0 = uB.AttacksThisTurn, uBTmp0 = S514F3TmpN(uB);
        bool remUsed0 = uRem.ActiveAbilityUsed, remDuty0 = uRem.DutyUsed, remExh0 = uRem.Exhausted; int remAtkTurn0 = uRem.AttacksThisTurn, remTmp0 = S514F3TmpN(uRem);
        bool eAUsed0 = eA.ActiveAbilityUsed, eADuty0 = eA.DutyUsed, eBUsed0 = eB.ActiveAbilityUsed, eBDuty0 = eB.DutyUsed, wFoeUsed0 = wFoe.ActiveAbilityUsed, wFoeDuty0 = wFoe.DutyUsed;
        int foeWarlordTmp0 = S514F3TmpN(wFoe);
        string wMy0 = V23Snap(wMy), wFoe0 = V23Snap(wFoe), uA0 = V23Snap(uA), uB0 = V23Snap(uB), uRem0 = V23Snap(uRem), eA0 = V23Snap(eA), eB0 = V23Snap(eB);

        // 明示预备：牌库重排为 [ASH62(唯一部队, index0), AM40(战术, index1), TL41(战术, 顶端 index2)]；顶端是战术、唯一部队在底部。
        string deckOriginalIds = S514F3ZoneIds(ps.Deck);
        int deckRemoved = ps.Deck.Count;
        ps.Deck.Clear();
        var deckTroopInst = ctx.NewInstance(defDeckTroop);
        var deckTacA = ctx.NewInstance(defDeckTacA);
        var deckTacB = ctx.NewInstance(defDeckTacB);
        ps.Deck.Add(deckTroopInst); ps.Deck.Add(deckTacA); ps.Deck.Add(deckTacB);
        bool deckPrepOk = ps.Deck.Count == 3 && ReferenceEquals(ps.Deck[0], deckTroopInst) && ReferenceEquals(ps.Deck[1], deckTacA) && ReferenceEquals(ps.Deck[2], deckTacB)
            && defDeckTroop.IsUnit && !defDeckTacA.IsUnit && !defDeckTacB.IsUnit && deckTroopInst.Card != null && deckTroopInst.Card.Id == "ASH62";

        bool flagsPrepOk = wUsed0 && wDuty0 && uAUsed0 && uADuty0 && uAExh0 && uAAtkTurn0 == 2 && uBUsed0 && uBDuty0 && remUsed0 && remDuty0 && eAUsed0 && eADuty0 && eBUsed0 && wFoeUsed0;
        bool prepOk = cleared >= 0 && wMy.IsAlive && wFoe.IsAlive && uA.IsAlive && uB.IsAlive && uRem.IsAlive && uRem.IsRemnant && eA.IsAlive && eB.IsAlive
            && uA.OwnerSeat == me && uB.OwnerSeat == me && uRem.OwnerSeat == me && eA.OwnerSeat == foe && eB.OwnerSeat == foe
            && ReferenceEquals(ps.Board[sA], uA) && ReferenceEquals(ps.Board[sB], uB) && ReferenceEquals(ps.Board[sRem], uRem) && ReferenceEquals(os.Board[sEa], eA) && ReferenceEquals(os.Board[sEb], eB)
            && flagsPrepOk && deckPrepOk && V15UnitCount(ctx, me) == 4 && V15UnitCount(ctx, foe) == 3;

        var inst = AddToHand(ctx, me, def); int engineHandIdx = HandIndexOf(ctx, me, inst);
        int e0 = ps.Energy, h0 = ps.Hand.Count, d0 = ps.Discard.Count;
        int foeHand0 = os.Hand.Count, foeDeck0 = os.Deck.Count, foeDiscard0 = os.Discard.Count;
        int rngIdx0 = ctx.RandomNumbersIndex, evPlay = ctx.Events.Count;
        int ownUnitsBefore = V15UnitCount(ctx, me), foeUnitsBefore = V15UnitCount(ctx, foe);
        S514F3Atom c0 = S514F3AtomNow();
        prepOk = prepOk && h0 == 1 && engineHandIdx == 0 && e0 == 20;

        L(fx + " def: id=" + def.Id + " name=" + def.Name + " cost=" + def.Cost + " type=" + (def.Type ?? "?") + " isUnit=" + def.IsUnit + " cardType=" + def.CardType + " spellType=" + def.SpellType + " subtype=" + (def.Subtype ?? "null") + " targeted=" + def.Targeted + " keywordId=" + def.KeywordId + " desc=" + (def.Desc ?? ""));
        L(fx + " planReadOnly: " + V23Plan(def));
        L(fx + " setup: clearedMinions=" + cleared + " clearedOwnHand=" + removedHand + " removedIds=(" + removedIds + ") slots(uA=" + sA + ",uB=" + sB + ",friendlyRemnant=" + sRem + ",enemyA=" + sEa + ",enemyB=" + sEb + ") prepOk=" + prepOk + " flagsPrepOk=" + flagsPrepOk + " deckPrepOk=" + deckPrepOk + " energyBeforePlay=" + e0 + "/" + ps.MaxEnergy + " handIndex=" + engineHandIdx + " handCount=" + h0 + " turn=" + ctx.Turn + " active=" + ctx.Active);
        L(fx + " fixturePrep: deckOriginalCount=" + deckRemoved + " deckOriginal=[" + deckOriginalIds + "] deckPrepared=[" + S514F3ZoneIds(ps.Deck) + "] directStateFlagsSet=wMy{ActiveAbilityUsed,DutyUsed},uA{ActiveAbilityUsed,DutyUsed,Exhausted,AttacksThisTurn=2},uB{ActiveAbilityUsed,DutyUsed},uRem{ActiveAbilityUsed,DutyUsed},eA{ActiveAbilityUsed,DutyUsed},eB{ActiveAbilityUsed},wFoe{ActiveAbilityUsed}");
        L(fx + " baselineFlags: myWarlord[" + wFlags0 + "] uA[" + uAFlags0 + "] uB[" + uBFlags0 + "] friendlyRemnant[" + remFlags0 + "] eA[" + eAFlags0 + "] eB[" + eBFlags0 + "] foeWarlord[" + wFoeFlags0 + "]");
        L(fx + " baselineSnaps: myWarlord[" + wMy0 + "] uA[" + uA0 + "] uB[" + uB0 + "] friendlyRemnant[" + uRem0 + "] eA[" + eA0 + "] eB[" + eB0 + "] foeWarlord[" + wFoe0 + "]");
        if (engineHandIdx < 0) { E(fx + "_NOT_HIT_NO_ENGINE_HAND_INDEX: AddToHand(AM47) 后 Hand.IndexOf(inst)<0"); yield break; }
        L(fx + " play: card=" + cardId + " handIdx=" + engineHandIdx + " energy=" + e0 + " targetSlot=-1 countersBefore[" + S514F3AtomText(c0) + "]");

        int playCode = drv.SimulatePlay(engineHandIdx, -1);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        S514F3Atom c1 = S514F3AtomNow();

        int eAfter = ps.Energy, hAfter = ps.Hand.Count, dAfter = ps.Discard.Count, rngIdx1 = ctx.RandomNumbersIndex;
        bool inHand = Gof72UiInHand(ctx, me, inst), inDiscard = Gof72UiInDiscard(ctx, me, inst);
        int ownUnitsAfter = V15UnitCount(ctx, me), foeUnitsAfter = V15UnitCount(ctx, foe);
        int costPaid = e0 - eAfter;

        bool playOk = playCode == RuleCodes.OK;
        bool energyOk = e0 == 20 && def.Cost == 3 && costPaid == def.Cost && eAfter == 17;
        bool playedLeftHandOk = h0 == 1 && !inHand && inDiscard && V18InDiscard(ctx, me, inst) && dAfter == d0 + 1;

        bool drawnInHand = Gof72UiInHand(ctx, me, deckTroopInst) && HandIndexOf(ctx, me, deckTroopInst) >= 0;
        bool drawnNotInDeck = !ps.Deck.Contains(deckTroopInst);
        bool handOnlyDrawn = hAfter == 1 && ps.Hand.Count == 1 && ReferenceEquals(ps.Hand[0], deckTroopInst);
        bool tacticsStillInDeck = ps.Deck.Count == 2 && ps.Deck.Contains(deckTacA) && ps.Deck.Contains(deckTacB);
        bool tacticsNotInHand = HandIndexOf(ctx, me, deckTacA) < 0 && HandIndexOf(ctx, me, deckTacB) < 0 && HandIndexOf(ctx, me, deckTroopInst) >= 0;
        bool drawnIsTroop = deckTroopInst.Card != null && deckTroopInst.Card.Id == "ASH62" && deckTroopInst.Card.IsUnit;
        bool drawOk = h0 == 1 && hAfter == 1 && drawnInHand && drawnNotInDeck && handOnlyDrawn && tacticsStillInDeck && tacticsNotInHand && drawnIsTroop;

        bool boardOk = ownUnitsAfter == ownUnitsBefore && foeUnitsAfter == foeUnitsBefore && FindOnBoard(ctx, me, cardId) == null;
        bool otherZonesOk = os.Hand.Count == foeHand0 && os.Deck.Count == foeDeck0 && os.Discard.Count == foeDiscard0;

        // ── 逐单位读后态（只读）────────────────────────────────────────────────────────────────────────
        string wMy1 = V23Snap(wMy), wFoe1 = V23Snap(wFoe), uA1 = V23Snap(uA), uB1 = V23Snap(uB), uRem1 = V23Snap(uRem), eA1 = V23Snap(eA), eB1 = V23Snap(eB);
        int wTmp1 = S514F3TmpN(wMy), uATmp1 = S514F3TmpN(uA), uBTmp1 = S514F3TmpN(uB), remTmp1 = S514F3TmpN(uRem), foeWarlordTmp1 = S514F3TmpN(wFoe);
        bool warlordSnapSame = String.Equals(wMy1, wMy0, StringComparison.Ordinal), uASnapSame = String.Equals(uA1, uA0, StringComparison.Ordinal), uBSnapSame = String.Equals(uB1, uB0, StringComparison.Ordinal);
        bool remSnapSame = String.Equals(uRem1, uRem0, StringComparison.Ordinal), eASnapSame = String.Equals(eA1, eA0, StringComparison.Ordinal), eBSnapSame = String.Equals(eB1, eB0, StringComparison.Ordinal), wFoeSnapSame = String.Equals(wFoe1, wFoe0, StringComparison.Ordinal);
        string wFlags1 = S514F3UnitFlags(wMy), uAFlags1 = S514F3UnitFlags(uA), uBFlags1 = S514F3UnitFlags(uB), remFlags1 = S514F3UnitFlags(uRem), eAFlags1 = S514F3UnitFlags(eA), eBFlags1 = S514F3UnitFlags(eB), wFoeFlags1 = S514F3UnitFlags(wFoe);

        bool warlordOk = wMy.IsAlive && !wMy.ActiveAbilityUsed && wMy.DutyUsed == wDuty0 && wDuty0 && wMy.Exhausted == wExh0 && wMy.AttacksThisTurn == wAtkTurn0 && wTmp1 == wTmp0 && warlordSnapSame;
        bool uAOk = uA.IsAlive && !uA.ActiveAbilityUsed && uA.DutyUsed == uADuty0 && uADuty0 && uA.Exhausted == uAExh0 && uAExh0 && uA.AttacksThisTurn == uAAtkTurn0 && uAAtkTurn0 == 2 && uATmp1 == uATmp0 && uASnapSame;
        bool uBOk = uB.IsAlive && !uB.ActiveAbilityUsed && uB.DutyUsed == uBDuty0 && uBDuty0 && uB.Exhausted == uBExh0 && uB.AttacksThisTurn == uBAtkTurn0 && uBTmp1 == uBTmp0 && uBSnapSame;
        bool friendlyRemnantOk = uRem.IsRemnant && uRem.IsAlive && uRem.ActiveAbilityUsed == remUsed0 && remUsed0 && uRem.DutyUsed == remDuty0 && remDuty0 && uRem.Exhausted == remExh0 && uRem.AttacksThisTurn == remAtkTurn0 && remTmp1 == remTmp0 && remSnapSame;
        bool enemiesOk = String.Equals(eAFlags1, eAFlags0, StringComparison.Ordinal) && String.Equals(eBFlags1, eBFlags0, StringComparison.Ordinal) && String.Equals(wFoeFlags1, wFoeFlags0, StringComparison.Ordinal)
            && eASnapSame && eBSnapSame && wFoeSnapSame && foeWarlordTmp1 == foeWarlordTmp0 && eA.ActiveAbilityUsed && eB.ActiveAbilityUsed && wFoe.ActiveAbilityUsed && eA.ActiveAbilityUsed == eAUsed0 && eADuty0 && eB.ActiveAbilityUsed == eBUsed0 && wFoe.ActiveAbilityUsed == wFoeUsed0 && wFoe.DutyUsed == wFoeDuty0;

        // ── 计数 Δ（本帧独立计数 + 内置 v23 九计数/旧聚合 + DrawExpanded）──────────────────────────────────
        int dRuns = c1.URuns - c0.URuns, dSteps = c1.USteps - c0.USteps, dHits = c1.UHits - c0.UHits, dDeclined = c1.UDeclined - c0.UDeclined, dDrift = c1.UDrift - c0.UDrift, dReset = c1.UReset - c0.UReset, dHandBuff = c1.UHandBuff - c0.UHandBuff;
        int dDrawRows = c1.DrawRows - c0.DrawRows, dDrawTop = c1.DrawTop - c0.DrawTop, dDrawTutor = c1.DrawTutor - c0.DrawTutor;
        int vRuns = c1.Base.V23.Runs - c0.Base.V23.Runs, vSteps = c1.Base.V23.Steps - c0.Base.V23.Steps, vHits = c1.Base.V23.Hits - c0.Base.V23.Hits, vDeclined = c1.Base.V23.Declined - c0.Base.V23.Declined, vDrift = c1.Base.V23.Drift - c0.Base.V23.Drift;
        int vHeals = c1.Base.V23.Heals - c0.Base.V23.Heals, vHealActual = c1.Base.V23.HealActual - c0.Base.V23.HealActual, vStat = c1.Base.V23.StatHits - c0.Base.V23.StatHits, vTrait = c1.Base.V23.TraitHits - c0.Base.V23.TraitHits;
        bool builtinSame = V23AtomDeltaOk(c0.Base.V23, c1.Base.V23, 0, 0, 0, 0, 0, 0, 0, 0);
        bool legacyLaneSame = S514F3LegacyLaneZero(c0.Base, c1.Base);
        bool v23DeltaOk = builtinSame && legacyLaneSame;
        bool utilityDeltaOk = dRuns == 1 && dSteps == 2 && dHits == 4 && dDeclined == 0 && dDrift == 0 && dReset == 3 && dHandBuff == 0;
        bool drawDeltaOk = dDrawRows == 1 && dDrawTop == 0 && dDrawTutor == 1;
        bool laneDeltaOk = utilityDeltaOk && drawDeltaOk;
        bool rngSame = rngIdx1 == rngIdx0;

        string atomCast = AtomEngineEvents(ctx, evPlay);
        int tuLogs = V13Occurrences(atomCast, "原子引擎[TacticUtilityBulk]");
        int rowComposerLogs = V13Occurrences(atomCast, "原子引擎[RowComposer]");
        int resetDutyLogs = V13Occurrences(atomCast, "ca475 resetDuty");
        int queuedLogs = V13Occurrences(atomCast, "唯一原语 AddResetDuty 已受理");
        int tutorLogs = V13Occurrences(atomCast, "定向抽 ta65 inDeckFiltered");
        bool atomTextOk = tuLogs > 0 && rowComposerLogs == 0 && resetDutyLogs > 0 && queuedLogs == 3 && tutorLogs >= 1
            && atomCast.IndexOf("TacticUtility.ResetDuty", StringComparison.Ordinal) >= 0
            && atomCast.IndexOf("LineA.DrawExpanded", StringComparison.Ordinal) >= 0
            && atomCast.IndexOf("fired=4", StringComparison.Ordinal) >= 0
            && atomCast.IndexOf(cardId, StringComparison.Ordinal) >= 0;
        bool noLegacyLog = !V18HasEventText(ctx, evPlay, "战术卡：「");

        bool afterPlayOk = prepOk && playOk && energyOk && playedLeftHandOk && drawOk && boardOk && otherZonesOk && warlordOk && uAOk && uBOk && friendlyRemnantOk && enemiesOk && rngSame && v23DeltaOk && laneDeltaOk && atomTextOk;

        L(fx + "_AFTER_PLAY_STATE myWarlord[" + wFlags1 + "] uA[" + uAFlags1 + "] uB[" + uBFlags1 + "] friendlyRemnant[" + remFlags1 + "] eA[" + eAFlags1 + "] eB[" + eBFlags1 + "] foeWarlord[" + wFoeFlags1 + "]");
        L(fx + "_AFTER_PLAY_ZONES ownHand=[" + S514F3ZoneIds(ps.Hand) + "] ownDeck=[" + S514F3ZoneIds(ps.Deck) + "] ownDiscard=[" + S514F3ZoneIds(ps.Discard) + "] foeHand=[" + S514F3ZoneIds(os.Hand) + "] foeDeckCount=" + os.Deck.Count + " foeDiscardCount=" + os.Discard.Count);
        L(fx + "_AFTER_PLAY_SNAPS myWarlord[" + wMy1 + "] uA[" + uA1 + "] uB[" + uB1 + "] friendlyRemnant[" + uRem1 + "] eA[" + eA1 + "] eB[" + eB1 + "] foeWarlord[" + wFoe1 + "]");

        L(fx + "_RESULT fixture=" + fx + " scenario=AM47_PRESS_THE_ATTACK_CA475_RESET_DUTY_PLUS_CA0_TA65_TUTOR_TROOP card=" + cardId + " cardName=" + (def.Name ?? "?") + " cost=" + def.Cost + " type=" + (def.Type ?? "?") + " cardType=" + def.CardType + " targeted=" + def.Targeted + " maxTargetsMetaOnly=1 directSimulatePlay=1 simSlot=-1"
            + " countersBefore[" + S514F3AtomText(c0) + "]"
            + " playCode=" + playCode + " energyBefore=" + e0 + " energyAfter=" + eAfter + " costPaid=" + costPaid + " handCountBefore=" + h0 + " handCountAfter=" + hAfter + " handAfter=(" + S514F3ZoneIds(ps.Hand) + ") discardBefore=" + d0 + " discardAfter=" + dAfter + " inDiscard=" + inDiscard + " inHand=" + inHand + " tacticOnBoard=" + (FindOnBoard(ctx, me, cardId) != null)
            + " ownUnitsBefore=" + ownUnitsBefore + " ownUnitsAfter=" + ownUnitsAfter + " foeUnitsBefore=" + foeUnitsBefore + " foeUnitsAfter=" + foeUnitsAfter
            + " deckRemovedInitial=" + deckRemoved + " deckPreparedBefore=(ASH62#" + deckTroopInst.Id + " unit index0,AM40#" + deckTacA.Id + " tactic index1,TL41#" + deckTacB.Id + " tactic top) deckBefore=3 deckAfter=" + ps.Deck.Count + " deckAfterIds=(" + S514F3ZoneIds(ps.Deck) + ") deckPrepOk=" + deckPrepOk
            + " drawnCard=" + (deckTroopInst.Card != null ? deckTroopInst.Card.Id : "?") + " drawnInstanceId=" + deckTroopInst.Id + " drawnInHand=" + drawnInHand + " drawnNotInDeck=" + drawnNotInDeck + " handOnlyDrawn=" + handOnlyDrawn + " tacticsStillInDeck=" + tacticsStillInDeck + " tacticsNotInHand=" + tacticsNotInHand + " drawnIsTroop=" + drawnIsTroop + " drawOk=" + drawOk
            + " slots(uA=" + sA + ",uB=" + sB + ",friendlyRemnant=" + sRem + ",enemyA=" + sEa + ",enemyB=" + sEb + ")"
            + " warlordFlagsBefore=(" + wFlags0 + ") warlordFlagsAfter=(" + wFlags1 + ") uAFlagsBefore=(" + uAFlags0 + ") uAFlagsAfter=(" + uAFlags1 + ") uBFlagsBefore=(" + uBFlags0 + ") uBFlagsAfter=(" + uBFlags1 + ")"
            + " friendlyRemnantFlagsBefore=(" + remFlags0 + ") friendlyRemnantFlagsAfter=(" + remFlags1 + ") enemyAFlagsBefore=(" + eAFlags0 + ") enemyAFlagsAfter=(" + eAFlags1 + ") enemyBFlagsBefore=(" + eBFlags0 + ") enemyBFlagsAfter=(" + eBFlags1 + ") foeWarlordFlagsBefore=(" + wFoeFlags0 + ") foeWarlordFlagsAfter=(" + wFoeFlags1 + ")"
            + " warlordSnapSame=" + warlordSnapSame + " uASnapSame=" + uASnapSame + " uBSnapSame=" + uBSnapSame + " remSnapSame=" + remSnapSame + " eASnapSame=" + eASnapSame + " eBSnapSame=" + eBSnapSame + " wFoeSnapSame=" + wFoeSnapSame
            + " warlordOk=" + warlordOk + " uAOk=" + uAOk + " uBOk=" + uBOk + " friendlyRemnantOk=" + friendlyRemnantOk + " enemiesOk=" + enemiesOk + " expectedResetTargets=3(ownWarlord,uA,uB)_remnantAndEnemiesUntouched"
            + " v23RunsDelta=" + vRuns + " v23StepsDelta=" + vSteps + " v23HitsDelta=" + vHits + " v23DeclinedDelta=" + vDeclined + " v23DriftDelta=" + vDrift + " v23HealsDelta=" + vHeals + " v23HealActualDelta=" + vHealActual + " v23StatHitsDelta=" + vStat + " v23TraitHitsDelta=" + vTrait
            + " utilityRunsDelta=" + dRuns + " utilityStepsDelta=" + dSteps + " utilityHitsDelta=" + dHits + " utilityDeclinedDelta=" + dDeclined + " utilityDriftDelta=" + dDrift + " utilityResetDutyHitsDelta=" + dReset + " utilityHandBuffHitsDelta=" + dHandBuff
            + " drawExpandedRowsDelta=" + dDrawRows + " drawExpandedTopDrawsDelta=" + dDrawTop + " drawExpandedTutorDrawsDelta=" + dDrawTutor
            + " expectedUtilityDelta=(runs+1,steps+2,hits+4,resetDutyHits+3,handBuffHits+0,declined+0,drift+0);drawExpanded=(rows+1,tutorDraws+1,topDraws+0);builtinV23Nine=0;oldV21V20=0;s513LaneAll=0"
            + " rngBeforeIdx=" + rngIdx0 + " rngAfterIdx=" + rngIdx1 + " rngSame=" + rngSame + " tacticUtilityLogs=" + tuLogs + " rowComposerLogs=" + rowComposerLogs + " resetDutyLogs=" + resetDutyLogs + " queuedLogs=" + queuedLogs + " tutorLogs=" + tutorLogs
            + " prepOk=" + prepOk + " playOk=" + playOk + " energyOk=" + energyOk + " playedLeftHandOk=" + playedLeftHandOk + " drawOk=" + drawOk + " boardOk=" + boardOk + " otherZonesOk=" + otherZonesOk + " warlordOk=" + warlordOk + " uAOk=" + uAOk + " uBOk=" + uBOk + " friendlyRemnantOk=" + friendlyRemnantOk + " enemiesOk=" + enemiesOk + " rngSame=" + rngSame + " v23DeltaOk=" + v23DeltaOk + " laneDeltaOk=" + laneDeltaOk + " atomTextOk=" + atomTextOk + " noLegacyLog=" + noLegacyLog + " afterPlayOk=" + afterPlayOk
            + " countersAfterPlay[" + S514F3AtomText(c1) + "] deltaAfterPlay[" + V23AtomDelta(c0.Base.V23, c1.Base.V23) + "] utilityDeltaAfterPlay[" + S514F3UtilityDelta(c0, c1) + "]"
            + " atomEventsAfterPlay=[" + atomCast + "]"
            + " NOTE=S514_F3_AM47_realHand_realSimulatePlay_idx-1_paidCost3_20to17_ownWarlordAnd2NonRemnantUnitsActiveUsedCleared_friendlyRemnantAndEnemiesStay_dutyExhaustedAttacksThisTurnStatsTempsKept_tutorSkippedTopTacticsDrewUniqueASH62_0Rng_utilityRuns1Steps2Hits4Reset3");
        L(fx + " atomCountersTextAfter=" + S514F3AtomText(S514F3AtomNow()));
        L(fx + " boardAfter:" + AtomBoardSnap(ctx));
        L(fx + " events:" + EventsSince(ctx, evPlay));
    }

    // ════════════════════════════════════════════════════════════════════════════════════════════════════════
    //  ATOM_S514_F3_GOF53 · Extractor Rig（ca50 HandBuffCost −2 永久 · keywordFilter=10 Vehicle）
    //  ATOM_S514_F3_SOR61 · Guidance of the Saints（ca50 HandBuffCost −2 永久 · keywordFilter=5 Infantry）
    //  两卡共用同一帧/同一 handler/同一原语；差异只在 truth 的 handBuff.targetCriteria.keywordFilter 与预期命中集合。
    // ════════════════════════════════════════════════════════════════════════════════════════════════════════
    static IEnumerator S514F3RunGof53(BattleDriver drv) { return S514F3RunHandBuffCost(drv, "GOF53"); }
    static IEnumerator S514F3RunSor61(BattleDriver drv) { return S514F3RunHandBuffCost(drv, "SOR61"); }

    static IEnumerator S514F3RunHandBuffCost(BattleDriver drv, string cardId)
    {
        bool isGof = cardId == "GOF53";
        string fx = "ATOM_S514_F3_" + cardId;
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx == null || ctx.IsOver) { E(fx + ": battle over/null ctx before setup"); yield break; }
        var def = FindCard(cardId); var defVeh = FindCard("ASH81"); var defInfA = FindCard("ASH62"); var defInfB = FindCard("AM12"); var defTac = FindCard("AM47"); var defGrot = FindCard("GOF1");
        if (def == null || defVeh == null || defInfA == null || defInfB == null || defTac == null || defGrot == null)
        { E(fx + ": CardDatabase 缺真卡 " + cardId + "/ASH81/ASH62/AM12/AM47/GOF1 ⇒ 如实中止"); yield break; }
        RaiseEnergy(ctx, me);
        int cleared = V11ClearMinions(ctx);
        string removedIds; int removedHand = V18ClearOwnHand(ctx, me, out removedIds);
        var ps = ctx.Players[me]; var os = ctx.Players[foe];
        var wMy = ps.Warlord; var wFoe = os.Warlord;
        if (wMy == null || wFoe == null) { E(fx + "_NOT_HIT_SETUP: 缺督军"); yield break; }

        // 明示预备：真卡实例入手。己方见证在前、被测牌最后；敌方手牌加 1 张真 ASH81 作对照（只做相对比较）。
        var cVeh = AddToHand(ctx, me, defVeh);       // ASH81 Bright Lance Vyper：Vehicle，印 4
        var cInfA = AddToHand(ctx, me, defInfA);     // ASH62 Dire Avenger：Infantry，印 4
        CardInstance cInfB = isGof ? null : AddToHand(ctx, me, defInfB);   // AM12 Flamer Trooper：Infantry（含 Duty），印 3
        var cTac = AddToHand(ctx, me, defTac);       // AM47 Press the Attack：tactic，印 3（非部队，不进手牌减费）
        var cFoeVeh = AddToHand(ctx, foe, defVeh);   // 敌方手牌载具对照
        var inst = AddToHand(ctx, me, def);          // 被测防御牌（cost0）
        int engineHandIdx = HandIndexOf(ctx, me, inst);

        int expHand = isGof ? 4 : 5;
        // 515 实跑+原版订正：ta 手牌筛选按「被评牌与施放者同/异侧」读 friendlyUnits/enemyUnits（FilterMethods__CheckIfMeetsCriteria.c:217-228；handbufffix 修 R1b）。原语虽 pa=0 两手各登记记录，但只有施放者己方手牌满足 friendlyUnits=1；敌方 ASH81 载具不再被 GOF53 折价、敌方步兵不再被 SOR61 折价。命中数只数出牌前己方手牌 keywordId==过滤器 的匹配张数（敌方起手随机不影响）。
        int kwMatch = isGof ? 10 : 5; int expHits = 0;
        for (int hi = 0; hi < ps.Hand.Count; hi++) { var hc = ps.Hand[hi]; if (hc != null && hc.Card != null && hc.Card.KeywordId == kwMatch) expHits++; }
        int e0 = ps.Energy, h0 = ps.Hand.Count, d0 = ps.Discard.Count;
        int foeHand0 = os.Hand.Count, foeDeck0 = os.Deck.Count, foeDiscard0 = os.Discard.Count;
        var deckMeRefs0 = new List<CardInstance>(ps.Deck);
        int ownUnits0 = V15UnitCount(ctx, me), foeUnits0 = V15UnitCount(ctx, foe);
        string board0 = AtomBoardSnap(ctx), wMy0 = V23Snap(wMy), wFoe0 = V23Snap(wFoe);
        int costVeh0 = RuleCore.CostOf(ctx, me, cVeh), costInfA0 = RuleCore.CostOf(ctx, me, cInfA), costInfB0 = isGof ? -1 : RuleCore.CostOf(ctx, me, cInfB);
        int costTac0 = RuleCore.CostOf(ctx, me, cTac), costFoeVeh0 = RuleCore.CostOf(ctx, foe, cFoeVeh), costSelf0 = RuleCore.CostOf(ctx, me, inst);
        int printedVeh0 = RuleCore.CostOf(ctx, me, defVeh);
        bool prepOk = cleared >= 0 && wMy.IsAlive && wFoe.IsAlive && def.Cost == 0 && costSelf0 == 0 && def.CardType == 20 && engineHandIdx >= 0
            && h0 == expHand && ps.Hand.Count == h0
            && costVeh0 == 4 && costInfA0 == 4 && (isGof || costInfB0 == 3) && costTac0 == 3 && printedVeh0 == 4
            && Gof72UiInHand(ctx, me, inst) && Gof72UiInHand(ctx, me, cVeh) && Gof72UiInHand(ctx, me, cInfA) && Gof72UiInHand(ctx, me, cTac) && (isGof || Gof72UiInHand(ctx, me, cInfB))
            && Gof72UiInHand(ctx, foe, cFoeVeh);
        int rngIdx0 = ctx.RandomNumbersIndex, evPlay = ctx.Events.Count;
        S514F3Atom c0 = S514F3AtomNow();
        prepOk = prepOk && e0 == 20;

        L(fx + " def: id=" + def.Id + " name=" + def.Name + " cost=" + def.Cost + " type=" + (def.Type ?? "?") + " isUnit=" + def.IsUnit + " cardType=" + def.CardType + " spellType=" + def.SpellType + " subtype=" + (def.Subtype ?? "null") + " targeted=" + def.Targeted + " keywordId=" + def.KeywordId + " desc=" + (def.Desc ?? ""));
        L(fx + " planReadOnly: " + V23Plan(def));
        L(fx + " setup: clearedMinions=" + cleared + " clearedOwnHand=" + removedHand + " removedIds=(" + removedIds + ") prepOk=" + prepOk + " energyBeforePlay=" + e0 + "/" + ps.MaxEnergy + " handIndex=" + engineHandIdx + " handCount=" + h0 + " turn=" + ctx.Turn + " active=" + ctx.Active);
        L(fx + " fixturePrep: ownHandPrepared=(" + S514F3ZoneIds(ps.Hand) + ") foeHandWitnessAdded=ASH81#" + cFoeVeh.Id + " (own hand cleared then real CardInstance injected via AddToHand; GOF53/SOR61 placed last; enemy hand only appended 1 vehicle witness; board cleared of non-warlords; deck/discard untouched)");
        L(fx + " baselineCosts: ownHand=(" + S514F3CostBrief(ctx, me, cVeh) + "; " + S514F3CostBrief(ctx, me, cInfA) + (isGof ? "" : "; " + S514F3CostBrief(ctx, me, cInfB)) + "; " + S514F3CostBrief(ctx, me, cTac) + "; " + S514F3CostBrief(ctx, me, inst) + ") foeHand=(" + S514F3CostBrief(ctx, foe, cFoeVeh) + ") printedASH81=" + printedVeh0 + " ownBoardUnits=" + ownUnits0 + " foeBoardUnits=" + foeUnits0 + " ownDeck=" + ps.Deck.Count + " foeDeck=" + os.Deck.Count + " ownDiscard=" + d0 + " foeHandCount=" + foeHand0 + " foeDiscard=" + foeDiscard0);
        L(fx + " baselineSnaps: myWarlord[" + wMy0 + "] foeWarlord[" + wFoe0 + "] board=[" + board0 + "]");
        if (engineHandIdx < 0) { E(fx + "_NOT_HIT_NO_ENGINE_HAND_INDEX: AddToHand(" + cardId + ") 后 Hand.IndexOf(inst)<0"); yield break; }
        L(fx + " play: card=" + cardId + " handIdx=" + engineHandIdx + " energy=" + e0 + " targetSlot=-1 countersBefore[" + S514F3AtomText(c0) + "]");

        int playCode = drv.SimulatePlay(engineHandIdx, -1);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        S514F3Atom c1 = S514F3AtomNow();

        int eAfter = ps.Energy, hAfter = ps.Hand.Count, dAfter = ps.Discard.Count, rngIdx1 = ctx.RandomNumbersIndex;
        bool inHand = Gof72UiInHand(ctx, me, inst), inDiscard = Gof72UiInDiscard(ctx, me, inst);
        int costVeh1 = RuleCore.CostOf(ctx, me, cVeh), costInfA1 = RuleCore.CostOf(ctx, me, cInfA), costInfB1 = isGof ? -1 : RuleCore.CostOf(ctx, me, cInfB);
        int costTac1 = RuleCore.CostOf(ctx, me, cTac), costFoeVeh1 = RuleCore.CostOf(ctx, foe, cFoeVeh);
        int printedVeh1 = RuleCore.CostOf(ctx, me, defVeh);
        int ownUnitsAfter = V15UnitCount(ctx, me), foeUnitsAfter = V15UnitCount(ctx, foe);
        string board1 = AtomBoardSnap(ctx), wMy1 = V23Snap(wMy), wFoe1 = V23Snap(wFoe);
        int gof1OnBoard = S514F3CountOnBoard(ctx, "GOF1");
        bool foeVehStillInHand = Gof72UiInHand(ctx, foe, cFoeVeh);

        bool playOk = playCode == RuleCodes.OK;
        int costPaid = e0 - eAfter;
        bool energyOk = e0 == 20 && def.Cost == 0 && costPaid == def.Cost && eAfter == e0;
        bool vehOk = costVeh0 == 4 && costVeh1 == (isGof ? 2 : 4);   // GOF53 载具−2；SOR61(kw5步兵) 载具不动（实跑已证 4）
        bool infAOk = costInfA0 == 4 && costInfA1 == (isGof ? 4 : 2);
        bool infBOk = isGof || (costInfB0 == 3 && costInfB1 == 1);
        bool tacOk = costTac0 == 3 && costTac1 == 3;
        bool enemyHandOk = foeVehStillInHand && costFoeVeh1 == costFoeVeh0;   // 515 R1b 修复后：敌方手牌不满足 friendlyUnits 侧别闸，GOF53/SOR61 敌方 ASH81 载具均保持 4 不动
        bool printedOk = printedVeh0 == 4 && printedVeh1 == 4;
        bool handOk = h0 == expHand && hAfter == h0 - 1 && dAfter == d0 + 1 && !inHand && inDiscard && V18InDiscard(ctx, me, inst)
            && Gof72UiInHand(ctx, me, cVeh) && Gof72UiInHand(ctx, me, cInfA) && Gof72UiInHand(ctx, me, cTac) && (isGof || Gof72UiInHand(ctx, me, cInfB));
        bool boardSame = String.Equals(board0, board1, StringComparison.Ordinal) && String.Equals(wMy1, wMy0, StringComparison.Ordinal) && String.Equals(wFoe1, wFoe0, StringComparison.Ordinal);
        bool noSummon = ownUnitsAfter == ownUnits0 && foeUnitsAfter == foeUnits0 && gof1OnBoard == 0;
        bool deckOwnSame = S514F3SameRefs(ps.Deck, deckMeRefs0);
        bool enemyZonesOk = os.Hand.Count == foeHand0 && os.Deck.Count == foeDeck0 && os.Discard.Count == foeDiscard0;
        bool zoneOk = deckOwnSame && enemyZonesOk;
        bool rngSame = rngIdx1 == rngIdx0;

        int dRuns = c1.URuns - c0.URuns, dSteps = c1.USteps - c0.USteps, dHits = c1.UHits - c0.UHits, dDeclined = c1.UDeclined - c0.UDeclined, dDrift = c1.UDrift - c0.UDrift, dReset = c1.UReset - c0.UReset, dHandBuff = c1.UHandBuff - c0.UHandBuff;
        int dDrawRows = c1.DrawRows - c0.DrawRows, dDrawTop = c1.DrawTop - c0.DrawTop, dDrawTutor = c1.DrawTutor - c0.DrawTutor;
        int vRuns = c1.Base.V23.Runs - c0.Base.V23.Runs, vSteps = c1.Base.V23.Steps - c0.Base.V23.Steps, vHits = c1.Base.V23.Hits - c0.Base.V23.Hits, vDeclined = c1.Base.V23.Declined - c0.Base.V23.Declined, vDrift = c1.Base.V23.Drift - c0.Base.V23.Drift;
        int vHeals = c1.Base.V23.Heals - c0.Base.V23.Heals, vHealActual = c1.Base.V23.HealActual - c0.Base.V23.HealActual, vStat = c1.Base.V23.StatHits - c0.Base.V23.StatHits, vTrait = c1.Base.V23.TraitHits - c0.Base.V23.TraitHits;
        bool builtinSame = V23AtomDeltaOk(c0.Base.V23, c1.Base.V23, 0, 0, 0, 0, 0, 0, 0, 0);
        bool legacyLaneSame = S514F3LegacyLaneZero(c0.Base, c1.Base);
        bool v23DeltaOk = builtinSame && legacyLaneSame;
        bool utilityDeltaOk = dRuns == 1 && dSteps == 1 && dHits == expHits && dDeclined == 0 && dDrift == 0 && dReset == 0 && dHandBuff == expHits;
        bool drawDeltaOk = dDrawRows == 0 && dDrawTop == 0 && dDrawTutor == 0;
        bool laneDeltaOk = utilityDeltaOk && drawDeltaOk;

        string atomCast = AtomEngineEvents(ctx, evPlay);
        int tuLogs = V13Occurrences(atomCast, "原子引擎[TacticUtilityBulk]");
        int rowComposerLogs = V13Occurrences(atomCast, "原子引擎[RowComposer]");
        int handBuffLogs = V13Occurrences(atomCast, "ca50 buffHand");
        int kw = isGof ? 10 : 5;
        bool atomTextOk = tuLogs > 0 && rowComposerLogs == 0 && handBuffLogs >= 1
            && atomCast.IndexOf("TacticUtility.HandBuffCost", StringComparison.Ordinal) >= 0
            && atomCast.IndexOf("changeCost=-2", StringComparison.Ordinal) >= 0
            && atomCast.IndexOf("keywordFilter=" + kw, StringComparison.Ordinal) >= 0
            && atomCast.IndexOf("落到手牌 " + expHits + " 张", StringComparison.Ordinal) >= 0
            && atomCast.IndexOf("fired=" + expHits, StringComparison.Ordinal) >= 0
            && atomCast.IndexOf(cardId, StringComparison.Ordinal) >= 0;
        bool noLegacyLog = !V18HasEventText(ctx, evPlay, "战术卡：「") && V13Occurrences(atomCast, "lowercost") == 0;

        bool afterPlayOk = prepOk && playOk && energyOk && handOk && vehOk && infAOk && infBOk && tacOk && enemyHandOk && printedOk && boardSame && noSummon && zoneOk && rngSame && v23DeltaOk && laneDeltaOk && atomTextOk;

        L(fx + "_AFTER_PLAY_COSTS ownHandAfter=(" + S514F3CostBrief(ctx, me, cVeh) + "; " + S514F3CostBrief(ctx, me, cInfA) + (isGof ? "" : "; " + S514F3CostBrief(ctx, me, cInfB)) + "; " + S514F3CostBrief(ctx, me, cTac) + "; played=" + (inDiscard ? "inDiscard" : "notInDiscard") + ") foeHandAfter=(" + S514F3CostBrief(ctx, foe, cFoeVeh) + ") printedASH81After=" + printedVeh1 + " ownHandCount=" + h0 + "→" + hAfter + " ownDiscard=" + d0 + "→" + dAfter + " energy=" + e0 + "→" + eAfter);
        L(fx + "_AFTER_PLAY_STATE myWarlord[" + wMy1 + "] foeWarlord[" + wFoe1 + "] ownUnits=" + ownUnits0 + "→" + ownUnitsAfter + " foeUnits=" + foeUnits0 + "→" + foeUnitsAfter + " gof1OnBoard=" + gof1OnBoard + " board=[" + board1 + "]");

        L(fx + "_RESULT fixture=" + fx + " scenario=" + (isGof ? "GOF53_EXTRACTOR_RIG_CA50_HANDBUFF_COST_MINUS2_PERMANENT_VEHICLE_KW10" : "SOR61_GUIDANCE_OF_THE_SAINTS_CA50_HANDBUFF_COST_MINUS2_PERMANENT_INFANTRY_KW5") + " card=" + cardId + " cardName=" + (def.Name ?? "?") + " cost=" + def.Cost + " type=" + (def.Type ?? "?") + " cardType=" + def.CardType + " spellType=" + def.SpellType + " targeted=" + def.Targeted + " keywordFilterExpected=" + kw + " directSimulatePlay=1 simSlot=-1"
            + " countersBefore[" + S514F3AtomText(c0) + "]"
            + " playCode=" + playCode + " energyBefore=" + e0 + " energyAfter=" + eAfter + " costPaid=" + costPaid + " selfCostBefore=" + costSelf0
            + " handCountBefore=" + h0 + " handCountAfter=" + hAfter + " handAfterIds=(" + S514F3ZoneIds(ps.Hand) + ") discardBefore=" + d0 + " discardAfter=" + dAfter + " inDiscard=" + inDiscard + " inHand=" + inHand
            + " costVehicleASH81Before=" + costVeh0 + " costVehicleASH81After=" + costVeh1 + " costInfantryASH62Before=" + costInfA0 + " costInfantryASH62After=" + costInfA1
            + " costInfantryAM12Before=" + (isGof ? "notInHand" : costInfB0.ToString()) + " costInfantryAM12After=" + (isGof ? "notInHand" : costInfB1.ToString())
            + " costTacticAM47Before=" + costTac0 + " costTacticAM47After=" + costTac1 + " costEnemyHandVehicleBefore=" + costFoeVeh0 + " costEnemyHandVehicleAfter=" + costFoeVeh1 + " enemyHandVehicleStillInHand=" + foeVehStillInHand
            + " printedASH81Before=" + printedVeh0 + " printedASH81After=" + printedVeh1
            + " vehOk=" + vehOk + " infAOk=" + infAOk + " infBOk=" + infBOk + " tacOk=" + tacOk + " enemyHandOk=" + enemyHandOk + " printedOk=" + printedOk
            + " expectedCosts=" + (isGof ? "ASH81(Vehicle,own)4→2;ASH62(Infantry,own)4→4;AM47(tactic,own)3→3;enemyHandASH81 4→4 (R1b 侧别闸);hits=己方匹配数;printedASH81=4" : "ASH62(Infantry,own)4→2;AM12(Infantry,own)3→1;ASH81(Vehicle,own)4→4;AM47(tactic,own)3→3;enemyHandASH81 4→4;敌方手牌步兵不折 (R1b 侧别闸);hits=己方匹配数2;printedASH81=4")
            + " ownUnitsBefore=" + ownUnits0 + " ownUnitsAfter=" + ownUnitsAfter + " foeUnitsBefore=" + foeUnits0 + " foeUnitsAfter=" + foeUnitsAfter + " gof1OnBoard=" + gof1OnBoard + " boardSame=" + boardSame + " noSummon=" + noSummon
            + " ownDeckBefore=" + deckMeRefs0.Count + " ownDeckAfter=" + ps.Deck.Count + " deckOwnSame=" + deckOwnSame + " foeHandBefore=" + foeHand0 + " foeHandAfter=" + os.Hand.Count + " foeDeckBefore=" + foeDeck0 + " foeDeckAfter=" + os.Deck.Count + " foeDiscardBefore=" + foeDiscard0 + " foeDiscardAfter=" + os.Discard.Count + " enemyZonesOk=" + enemyZonesOk + " zoneOk=" + zoneOk
            + " v23RunsDelta=" + vRuns + " v23StepsDelta=" + vSteps + " v23HitsDelta=" + vHits + " v23DeclinedDelta=" + vDeclined + " v23DriftDelta=" + vDrift + " v23HealsDelta=" + vHeals + " v23HealActualDelta=" + vHealActual + " v23StatHitsDelta=" + vStat + " v23TraitHitsDelta=" + vTrait
            + " utilityRunsDelta=" + dRuns + " utilityStepsDelta=" + dSteps + " utilityHitsDelta=" + dHits + " utilityDeclinedDelta=" + dDeclined + " utilityDriftDelta=" + dDrift + " utilityResetDutyHitsDelta=" + dReset + " utilityHandBuffHitsDelta=" + dHandBuff
            + " drawExpandedRowsDelta=" + dDrawRows + " drawExpandedTopDrawsDelta=" + dDrawTop + " drawExpandedTutorDrawsDelta=" + dDrawTutor
            + " expectedUtilityDelta=(runs+1,steps+1,hits+" + expHits + ",handBuffHits+" + expHits + ",resetDutyHits+0,declined+0,drift+0);drawExpanded=all0;builtinV23Nine=0;oldV21V20=0;s513LaneAll=0"
            + " rngBeforeIdx=" + rngIdx0 + " rngAfterIdx=" + rngIdx1 + " rngSame=" + rngSame + " tacticUtilityLogs=" + tuLogs + " rowComposerLogs=" + rowComposerLogs + " handBuffLogs=" + handBuffLogs
            + " prepOk=" + prepOk + " playOk=" + playOk + " energyOk=" + energyOk + " handOk=" + handOk + " vehOk=" + vehOk + " infAOk=" + infAOk + " infBOk=" + infBOk + " tacOk=" + tacOk + " enemyHandOk=" + enemyHandOk + " printedOk=" + printedOk + " boardSame=" + boardSame + " noSummon=" + noSummon + " zoneOk=" + zoneOk + " rngSame=" + rngSame + " v23DeltaOk=" + v23DeltaOk + " laneDeltaOk=" + laneDeltaOk + " atomTextOk=" + atomTextOk + " noLegacyLog=" + noLegacyLog + " afterPlayOk=" + afterPlayOk
            + " countersAfterPlay[" + S514F3AtomText(c1) + "] deltaAfterPlay[" + V23AtomDelta(c0.Base.V23, c1.Base.V23) + "] utilityDeltaAfterPlay[" + S514F3UtilityDelta(c0, c1) + "]"
            + " atomEventsAfterPlay=[" + atomCast + "]"
            + " NOTE=" + (isGof ? "S514_F3_GOF53_realHand_realSimulatePlay_idx-1_defenceCost0_20to20_handVehicleASH81_4to2_infantryASH62_and_tacticAM47_unchanged_enemyHandVehicleUnchanged_dormantSummonGOF1_notSummoned_0Rng_utilityRuns1Steps1Hits1HandBuff1" : "S514_F3_SOR61_realHand_realSimulatePlay_idx-1_defenceCost0_20to20_infantryASH62_4to2_AM12_3to1_vehicleASH81_and_tacticAM47_unchanged_enemyHandVehicleUnchanged_dormantSummonGOF1_notSummoned_0Rng_utilityRuns1Steps1Hits2HandBuff2"));
        L(fx + " atomCountersTextAfter=" + S514F3AtomText(S514F3AtomNow()));
        L(fx + " boardAfter:" + AtomBoardSnap(ctx));
        L(fx + " events:" + EventsSince(ctx, evPlay));
    }
}
