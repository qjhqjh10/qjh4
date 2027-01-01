// 会话514 F4：v23 RowComposer 六卡 Player L2 定向夹具（仅测试）
// ════════════════════════════════════════════════════════════════════════════════════════════════════════════
// 范围：只新建本 partial 文件（public static partial class BattleDirectedFixture 的另一半）；⛔ 不改主文件/产品/truth/台账/
//       断言/工具/RNG；不手写 .meta。case 标签全部登记在 S514F4Cases（主 switch 由主对话照抄）。
//
// 六张卡在「s513 组合世界」（内置 trigger0_tactic Order=0 + s513 BuffOthersBulk/DamageBulk/UtilityBulk/SelfBuff 全注册）
// 的真实 owner 预期（以源码/ForTest 为准；未实跑前是静态预测，RESULT 的 v23*Delta / atomEventsAfterPlay 给实测真值）：
//   1) 24fcaf45556573549b922c06cad3aa2c「None Must Know」(隐藏战术 subtype=Secret spellType150 cost2 targeted1)：
//        内置帧 trigger0_tactic（Order 0）认领；kinds=[LineA.Destroy(ca110,ta30_chosen), LineA.Stun(ca130,ta110_adjacent_to_chosen)]。
//   2) ASH39「Deadly Ambush」(可见战术 cost2 targeted1)：内置帧认领；kinds=[AddTrait(ca30 bt3 trait460 flank 永久 ta90 己方), LineA.Stun(ca130 ta90 敌方)]。
//        ⚠ 两行由 chosen 归属互斥择一（选友方仅 flank、选敌方仅 stun）。旧正文解析把它当随机 chooseone ⇒ TacticPickTarget/PickSide 为 null/""，
//          drv.SimulatePlay(idx,slot) 的 chosen 只能回查 own.Board[slot] ⇒ 主场景 ATOM_S514_F4_ASH39 真 SimulatePlay 只走友方 flank 支；
//          ATOM_S514_F4_ASH39_STUN 为补充场景：同一真手牌走产品 RuleCore.PlayCard(ctx,p,idx,slot,out landed,chosen) 显式对象目标（真实点击 pickedByPlayer 同口径）走敌方 stun 支。
//   3) DA41「Martial Superiority」(可见战术 cost1 targeted1)：内置帧认领；kinds=[Heal(ca20 ta30 固定2), LineA.BuffMana(ca60 quest+1 friendly)]。
//   4) DA58「Fury of the Unforgiven」(可见战术 cost7 targeted1)：内置帧认领；kinds=[LineA.Destroy(ca110 ta30), LineA.BuffMana(ca60 quest+1), LineA.BuffMana(ca60 quest+1)]。
//   5) DA59「Grim Effigy」(防御卡 cardType20 spellType210 targeted0 cost0)：内置帧认领；kinds=[LineA.BuffMana(ca60 quest+1), LineA.BuffMana(ca60 quest+1)]；
//        同行 damage2/handBuff 减费是 ca60 原版不读的休眠残键（只入闸/投影，⛔不施加）。
//   6) SOR46「Furious Reprisal」(可见战术 cost2 targeted1)：内置帧认领；kinds=[AddTrait(ca30 bt3 trait460 flank 永久 ta30), AddTrait(ca30 bt3 trait350 blast value3 untilEndOfTurn ta90 friendly damaged)]。
//        ATOM_S514_F4_SOR46 = 受伤友军（两行都命中：flank 永久 + blast3 EOT，EndTurn 到期）；ATOM_S514_F4_SOR46_HEALTHY = 健康友军（row1 ta90 cond40 空表，只 flank）。
//
// 真入口：EnsureMyTurn → RaiseEnergy(20/20 仅夹具给足费用) → V11ClearMinions + V18ClearOwnHand → V11InjectEnemyUnit 摆真 CardDatabase 真卡见证
//         → AddToHand 真 CardInstance → 取 HandIndexOf → drv.SimulatePlay(engineHandIdx, slot)（ASH39_STUN 例外，见上）
//         → RuleCore.PumpActionQueues → WaitForSeconds(1.5) → PumpActionQueues → 只读快照/RESULT。EOT/永久检查另用生产 RuleCore.EndTurn+Pump 同步读。
// 夹具预备（明示）：RaiseEnergy；直接摆盘见证（不走真实召唤/部署/抽牌）；DA41 把 ASH68 的生命设为 MaxHealth-2 造「已受伤」；SOR46 把 BL2 生命设为 MaxHealth-1 造 damaged；
//         DA41/DA58/DA59 的任务点按 truth friendly quest +1 逐行走 DoFactionResource/QuestPointThreshold（阈值用公共 RuleCore.QuestPointStepFor(ctx) 复核）。
// 见证选卡：BL2 Black Legionary(3/3/0/2，无关键词/无触发)、SW5 Hunting Wolf(2/0/0/2，仅静态 Ferocity)、ASH68 Night Spinner(2/6/0/8，静态 Flying/Sniper/Blast3)；
//         ⛔ 不用 DA5 Apothecary 当任务点三景的见证（它带 trigger695「友方获得任务点则治疗2」会合法改写盘面）。
// 只读：UnitState 公开面板/关键词/TempBuffs/TraitEffects、ctx.Events 原文（AtomEngineEvents）、ctx.DeadUnits、PlayerState 资源字段、RuleCore.*ForTest。
// ⛔ 不直调任何 TryExecute*ForTest/内部执行体当 L2 证据（ASH39_STUN 只调公开产品入口 RuleCore.PlayCard）；不改规则/truth/RNG；仅定向 L2，不是批验收/核销。
// ════════════════════════════════════════════════════════════════════════════════════════════════════════════
using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using CardPresentation;
using RuleEngine;
using UnityEngine;

public static partial class BattleDirectedFixture
{
    /// <summary>本文件全部 case 标签（主对话照抄进主 switch；本文件不改主 switch）。</summary>
    public static readonly string[] S514F4Cases = new string[]
    {
        "ATOM_S514_F4_MUSTKNOW",
        "ATOM_S514_F4_ASH39",
        "ATOM_S514_F4_ASH39_STUN",
        "ATOM_S514_F4_DA41",
        "ATOM_S514_F4_DA58",
        "ATOM_S514_F4_DA59",
        "ATOM_S514_F4_SOR46",
        "ATOM_S514_F4_SOR46_HEALTHY",
    };

    // ── 只读聚合快照：S513AtomNow（v23 九计数 + v21/v20/旧 _atomKit + Mana/SummonVariant/Frames/legacy Scb·Dh·Pilot）＋ 会话509 Destroy 独立计数 ＋ s512/s513 其它新帧计数 ──
    sealed class S514F4Atom
    {
        public S513Atom Core;
        public int DRows, DCalls, DDestroyed, DDead, DInvuln, DRemnant, DOther;
        public int BobRuns, BobSteps, BobHits, BobStat, BobTrait;
        public int DmgRuns, DmgHits, DmgRolls;
        public int SelfRuns, SelfHits;
        public int UtilRuns, UtilHits;
    }

    static S514F4Atom S514F4AtomNow()
    {
        return new S514F4Atom
        {
            Core = S513AtomNow(),
            DRows = RuleCore.StructuredAtomDestroyRowsForTest, DCalls = RuleCore.StructuredAtomDestroyCallsForTest, DDestroyed = RuleCore.StructuredAtomDestroyedForTest,
            DDead = RuleCore.StructuredAtomDestroySkippedDeadForTest, DInvuln = RuleCore.StructuredAtomDestroySkippedInvulnerableForTest,
            DRemnant = RuleCore.StructuredAtomDestroyedRemnantForTest, DOther = RuleCore.StructuredAtomDestroySkippedOtherForTest,
            BobRuns = RuleCore.StructuredBuffOthersBulkRunsForTest, BobSteps = RuleCore.StructuredBuffOthersBulkStepsForTest, BobHits = RuleCore.StructuredBuffOthersBulkHitsForTest,
            BobStat = RuleCore.StructuredBuffOthersBulkStatHitsForTest, BobTrait = RuleCore.StructuredBuffOthersBulkTraitHitsForTest,
            DmgRuns = RuleCore.StructuredTacticDamageBulkRunsForTest, DmgHits = RuleCore.StructuredTacticDamageBulkHitsForTest, DmgRolls = RuleCore.StructuredTacticDamageBulkRollsForTest,
            SelfRuns = RuleCore.StructuredTacticSelfBuffRunsForTest, SelfHits = RuleCore.StructuredTacticSelfBuffHitsForTest,
            UtilRuns = RuleCore.StructuredTacticUtilityRunsForTest, UtilHits = RuleCore.StructuredTacticUtilityHitsForTest,
        };
    }

    static string S514F4AtomText(S514F4Atom c)
    {
        if (c == null) return "null";
        return S513AtomText(c.Core)
             + " || destroyRows=" + c.DRows + " destroyCalls=" + c.DCalls + " destroyed=" + c.DDestroyed + " destroySkippedDead=" + c.DDead + " destroySkippedInvulnerable=" + c.DInvuln + " destroyedRemnant=" + c.DRemnant + " destroySkippedOther=" + c.DOther
             + " bobRuns=" + c.BobRuns + " bobSteps=" + c.BobSteps + " bobHits=" + c.BobHits + " bobStatHits=" + c.BobStat + " bobTraitHits=" + c.BobTrait
             + " dmgRuns=" + c.DmgRuns + " dmgHits=" + c.DmgHits + " dmgRolls=" + c.DmgRolls + " selfRuns=" + c.SelfRuns + " selfHits=" + c.SelfHits + " utilRuns=" + c.UtilRuns + " utilHits=" + c.UtilHits;
    }

    static string S514F4DeltaText(S514F4Atom b, S514F4Atom a)
    {
        if (b == null || a == null) return "null";
        return "destroyRowsDelta=" + (a.DRows - b.DRows) + " destroyCallsDelta=" + (a.DCalls - b.DCalls) + " destroyedDelta=" + (a.DDestroyed - b.DDestroyed)
             + " destroySkippedDeadDelta=" + (a.DDead - b.DDead) + " destroySkippedInvulnerableDelta=" + (a.DInvuln - b.DInvuln) + " destroyedRemnantDelta=" + (a.DRemnant - b.DRemnant) + " destroySkippedOtherDelta=" + (a.DOther - b.DOther)
             + " bobRunsDelta=" + (a.BobRuns - b.BobRuns) + " bobStepsDelta=" + (a.BobSteps - b.BobSteps) + " bobHitsDelta=" + (a.BobHits - b.BobHits) + " bobStatHitsDelta=" + (a.BobStat - b.BobStat) + " bobTraitHitsDelta=" + (a.BobTrait - b.BobTrait)
             + " dmgRunsDelta=" + (a.DmgRuns - b.DmgRuns) + " dmgHitsDelta=" + (a.DmgHits - b.DmgHits) + " dmgRollsDelta=" + (a.DmgRolls - b.DmgRolls)
             + " selfRunsDelta=" + (a.SelfRuns - b.SelfRuns) + " selfHitsDelta=" + (a.SelfHits - b.SelfHits) + " utilRunsDelta=" + (a.UtilRuns - b.UtilRuns) + " utilHitsDelta=" + (a.UtilHits - b.UtilHits);
    }

    /// <summary>会话509 Destroy 原子独立计数增量闸（rows/calls/destroyed/skippedDead/skippedInvulnerable/destroyedRemnant/skippedOther）。</summary>
    static bool S514F4DestroyDeltaIs(S514F4Atom b, S514F4Atom a, int rows, int calls, int destroyed, int dead, int invuln, int remnant, int other)
    {
        if (b == null || a == null) return false;
        return a.DRows - b.DRows == rows && a.DCalls - b.DCalls == calls && a.DDestroyed - b.DDestroyed == destroyed && a.DDead - b.DDead == dead
            && a.DInvuln - b.DInvuln == invuln && a.DRemnant - b.DRemnant == remnant && a.DOther - b.DOther == other;
    }

    /// <summary>s512/s513 其它新帧（BuffOthers2 / TacticDamageBulk / TacticSelfBuff / TacticUtilityBulk）计数全 Δ0。</summary>
    static bool S514F4OtherFramesZero(S514F4Atom b, S514F4Atom a)
    {
        if (b == null || a == null) return false;
        return a.BobRuns == b.BobRuns && a.BobSteps == b.BobSteps && a.BobHits == b.BobHits && a.BobStat == b.BobStat && a.BobTrait == b.BobTrait
            && a.DmgRuns == b.DmgRuns && a.DmgHits == b.DmgHits && a.DmgRolls == b.DmgRolls
            && a.SelfRuns == b.SelfRuns && a.SelfHits == b.SelfHits && a.UtilRuns == b.UtilRuns && a.UtilHits == b.UtilHits;
    }

    /// <summary>LineA.BuffMana 独立七计数精确增量闸（rows/applied/spirit/faith/quest/create/refill）。</summary>
    static bool S514F4ManaDeltaIs(S513Atom b, S513Atom a, int rows, int applied, int spirit, int faith, int quest, int create, int refill)
    {
        if (b == null || a == null) return false;
        return a.ManaRows - b.ManaRows == rows && a.ManaApplied - b.ManaApplied == applied && a.ManaSpirit - b.ManaSpirit == spirit && a.ManaFaith - b.ManaFaith == faith
            && a.ManaQuest - b.ManaQuest == quest && a.ManaCreate - b.ManaCreate == create && a.ManaRefill - b.ManaRefill == refill;
    }

    /// <summary>非 mana 的独立 lane 全冻结：SummonVariant 四计数、TriggerFrames 六计数、旧 owner Scb/Dh/Pilot 三计数。</summary>
    static bool S514F4NonManaLanesZero(S513Atom b, S513Atom a)
    {
        if (b == null || a == null) return false;
        return a.SumRows == b.SumRows && a.SumRounds == b.SumRounds && a.Summoned == b.Summoned && a.SumVfx == b.SumVfx
            && a.FrameAtt == b.FrameAtt && a.FrameRuns == b.FrameRuns && a.FrameSteps == b.FrameSteps && a.FrameHits == b.FrameHits && a.FrameDeclined == b.FrameDeclined && a.FrameDrift == b.FrameDrift
            && a.ScbExec == b.ScbExec && a.DhExec == b.DhExec && a.PilotExec == b.PilotExec;
    }

    /// <summary>无 BuffMana 卡用：mana 七计数 + 其它所有独立 lane 均不变。</summary>
    static bool S514F4CoreOtherZero(S513Atom b, S513Atom a)
    {
        return S514F4ManaDeltaIs(b, a, 0, 0, 0, 0, 0, 0, 0) && S514F4NonManaLanesZero(b, a);
    }

    /// <summary>跨 EndTurn 的原子 composer 计数冻结：v23 自有九计数 + Mana/SummonVariant/Frames 独立计数 + Destroy + s513 其它新帧（旧 Scb/Dh/Pilot 不设闸，只由 laneDeltaEndTurn 如实打印）。</summary>
    static bool S514F4Frozen(S514F4Atom b, S514F4Atom a)
    {
        if (b == null || a == null || b.Core == null || a.Core == null) return false;
        // 只钉原子 composer 自己的计数（v23 九计数 + Mana/SummonVariant/Frames 独立计数 + Destroy + s513 其它新帧）；旧 Scb/Dh/Pilot 与 v21 在回合机制里可能被别的产品路径推动，只如实打印不设闸。
        var bc = b.Core; var ac = a.Core;
        bool coreFrozen = ac.V23 != null && bc.V23 != null && S514F4ManaDeltaIs(bc, ac, 0, 0, 0, 0, 0, 0, 0)
            && ac.SumRows == bc.SumRows && ac.SumRounds == bc.SumRounds && ac.Summoned == bc.Summoned && ac.SumVfx == bc.SumVfx
            && ac.FrameAtt == bc.FrameAtt && ac.FrameRuns == bc.FrameRuns && ac.FrameSteps == bc.FrameSteps && ac.FrameHits == bc.FrameHits && ac.FrameDeclined == bc.FrameDeclined && ac.FrameDrift == bc.FrameDrift;
        return V23OwnDeltaZero(bc.V23, ac.V23) && coreFrozen && S514F4DestroyDeltaIs(b, a, 0, 0, 0, 0, 0, 0, 0) && S514F4OtherFramesZero(b, a);
    }

    /// <summary>BL2 等真实见证是否仍在 seat 的 Board 任一槽（引用相等）。</summary>
    static bool S514F4BoardHas(BattleContext ctx, int seat, UnitState u)
    {
        if (ctx == null || ctx.Players == null || u == null || seat < 0 || seat > 1) return false;
        var b = ctx.Players[seat].Board;
        for (int s = 0; s < b.Length; s++) if (ReferenceEquals(b[s], u)) return true;
        return false;
    }

    /// <summary>ctx.DeadUnits 是否有该实例的死亡记录且 IsRemnant == want。</summary>
    static bool S514F4DeadMark(BattleContext ctx, UnitState u, bool wantRemnant)
    {
        if (ctx == null || u == null || u.Instance == null || ctx.DeadUnits == null) return false;
        for (int i = 0; i < ctx.DeadUnits.Count; i++)
        {
            var d = ctx.DeadUnits[i];
            if (d != null && ReferenceEquals(d.Instance, u.Instance)) return d.IsRemnant == wantRemnant;
        }
        return false;
    }

    /// <summary>动态 TraitEffects 条数：null 表按 0 计（V18TraitRecCount 对 null 返 -1）。只读基线用；施加后实际条数仍用原始 V18TraitRecCount（应 ≥0）。</summary>
    static int S514F4TrN(UnitState u) { int n = V18TraitRecCount(u); return n < 0 ? 0 : n; }

    /// <summary>List&lt;CardInstance&gt; 是否按引用含该实例（同 B531 HasInst 口径）。</summary>
    static bool S514F4HasInst(List<CardInstance> list, CardInstance inst)
    {
        if (list == null || inst == null) return false;
        for (int i = 0; i < list.Count; i++) if (ReferenceEquals(list[i], inst)) return true;
        return false;
    }

    /// <summary>按 RuleCore.QuestPointStepFor(ctx) 的阈值口径，逐次 +1（每次是独立 BuffMana 行的独立 AddQuestPoints 调用，每次最多减一次阈值），返回结算后余数；milestones=减阈次数。</summary>
    static int S514F4QuestAfter(int q0, int step, int gains, out int milestones)
    {
        int q = q0, m = 0;
        for (int i = 0; i < gains; i++)
        {
            q += 1;
            if (q >= step) { q -= step; m++; }
        }
        milestones = m;
        return q;
    }

    // ════════════════════════════════════════════════════════════════════════════════════════════════════
    //  ATOM_S514_F4_MUSTKNOW：None Must Know（隐藏战术 24fcaf45556573549b922c06cad3aa2c，费2，targeted=1，subtype Secret spellType150）
    //  真见证摆盘（直接摆盘）：敌方 BL2 选点(chosen)在 slot6；相邻两侧 = slot7(BL2 外侧) 与 slot5(SW5 内侧)；slot8(SW5) 非相邻；己方 slot3(SW5) 友方旁观；双方督军在 slot4。
    //  truth 两行：lg0 ca110 ta30 Destroy（选点 BL2）；lg1 ca130 ta110 enemyUnits1 includeHero1 includeMinions1 Stun（锚点=chosen；AdjacentUnits 对 slot6 取 [外侧 slot7, 内侧 slot5]，不含督军）。
    //  期望：playCode=0；energy 20→18 付2；手牌1→0 进弃牌；不新增/不落场；己方单位数不变；敌方 −1（chosen 离场：IsAlive=false Health=0 Armor 不变、不在棋盘、进敌方弃牌、DeadUnits.IsRemnant=false、无 Hurt 直接摧毁）；
    //        slot7/slot5 二者存活、面板不变、Has("stun")=true IsStunned=true KwValue("stun")>=1；slot8、己方 SW5、双方督军逐字不变且未晕；RNG 不变；
    //        v23：runs+1 steps+2 hits+3(=Destroy 1 + Stun 2) declined0 drift0 heals0 healActual0 statHits0 traitHits0；旧 v21/v20 全0；
    //        Destroy 独立：rows+1 calls+1 destroyed+1，skippedDead/Invulnerable/Remnant/Other 0；LastDeathType=30 Tactic、Decidable=1、Trigger=0、ActingSource=0(None)；
    //        Mana/SummonVariant/Frames/旧 Scb·Dh·Pilot/其它新帧全 Δ0；日志走 原子引擎[RowComposer]·<id>·step0(Destroy)/step1(Stun)/tactic。
    // ════════════════════════════════════════════════════════════════════════════════════════════════════
    static IEnumerator RunS514F4MustKnow(BattleDriver drv)
    {
        string fx = "ATOM_S514_F4_MUSTKNOW", cardId = "24fcaf45556573549b922c06cad3aa2c";
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx == null || ctx.IsOver) { E(fx + ": battle over/null ctx before setup"); yield break; }
        var def = FindCard(cardId); var wolfDef = FindCard("SW5"); var legionDef = FindCard("BL2");
        if (def == null || wolfDef == null || legionDef == null) { E(fx + ": CardDatabase 缺真卡 " + cardId + "/SW5/BL2 ⇒ 如实中止"); yield break; }
        RaiseEnergy(ctx, me);
        int cleared = V11ClearMinions(ctx);
        string removedIds; int removedHand = V18ClearOwnHand(ctx, me, out removedIds);
        var ps = ctx.Players[me]; var os = ctx.Players[foe];
        var wMy = ps.Warlord; var wFoe = os.Warlord;
        if (wMy == null || wFoe == null) { E(fx + "_NOT_HIT_SETUP: 缺督军"); yield break; }
        int sInner = BoardSlots.SlotOf(BoardSlots.Right, 0);   // 5：锚点内侧邻（SW5）
        int sChosen = BoardSlots.SlotOf(BoardSlots.Right, 1);  // 6：被点定摧毁的敌方 BL2
        int sOuter = BoardSlots.SlotOf(BoardSlots.Right, 2);   // 7：锚点外侧邻（BL2）
        int sFar = BoardSlots.SlotOf(BoardSlots.Right, 3);     // 8：非相邻敌方 SW5
        int sAlly = BoardSlots.SlotOf(BoardSlots.Left, 0);     // 3：己方 SW5 旁观
        var inner = V11InjectEnemyUnit(ctx, foe, sInner, wolfDef);
        var chosen = V11InjectEnemyUnit(ctx, foe, sChosen, legionDef);
        var outer = V11InjectEnemyUnit(ctx, foe, sOuter, legionDef);
        var far = V11InjectEnemyUnit(ctx, foe, sFar, wolfDef);
        var ally = V11InjectEnemyUnit(ctx, me, sAlly, wolfDef);
        if (inner == null || chosen == null || outer == null || far == null || ally == null) { E(fx + "_NOT_HIT_SETUP: 见证注入失败 slots inner=" + sInner + " chosen=" + sChosen + " outer=" + sOuter + " far=" + sFar + " ally=" + sAlly); yield break; }
        int chAtk0 = chosen.Attack, chRng0 = chosen.RangedAttack, chArm0 = chosen.Armor, chHp0 = chosen.Health, chMhp0 = chosen.MaxHealth;
        int inAtk0 = inner.Attack, inRng0 = inner.RangedAttack, inArm0 = inner.Armor, inHp0 = inner.Health, inMhp0 = inner.MaxHealth;
        int ouAtk0 = outer.Attack, ouRng0 = outer.RangedAttack, ouArm0 = outer.Armor, ouHp0 = outer.Health, ouMhp0 = outer.MaxHealth;
        string wMy0 = V23Snap(wMy), wFoe0 = V23Snap(wFoe), chosen0 = V23Snap(chosen), inner0 = V23Snap(inner), outer0 = V23Snap(outer), far0 = V23Snap(far), ally0 = V23Snap(ally);
        bool prepOk = cleared >= 0 && wMy.IsAlive && wFoe.IsAlive && inner.IsAlive && chosen.IsAlive && outer.IsAlive && far.IsAlive && ally.IsAlive
            && inner.OwnerSeat == foe && chosen.OwnerSeat == foe && outer.OwnerSeat == foe && far.OwnerSeat == foe && ally.OwnerSeat == me
            && ReferenceEquals(os.Board[sInner], inner) && ReferenceEquals(os.Board[sChosen], chosen) && ReferenceEquals(os.Board[sOuter], outer) && ReferenceEquals(os.Board[sFar], far) && ReferenceEquals(ps.Board[sAlly], ally)
            && !inner.Has("stun") && !chosen.Has("stun") && !outer.Has("stun") && !far.Has("stun") && !ally.Has("stun") && !wFoe.Has("stun") && !wMy.Has("stun")
            && chosen.Health > 0 && inner.Health > 0 && outer.Health > 0;
        var inst = AddToHand(ctx, me, def); int engineHandIdx = HandIndexOf(ctx, me, inst);
        int e0 = ps.Energy, h0 = ps.Hand.Count, d0 = ps.Discard.Count, foeDiscard0 = os.Discard.Count, foeHand0 = os.Hand.Count, foeDeck0 = os.Deck.Count, deck0 = ps.Deck.Count;
        int rngIdx0 = ctx.RandomNumbersIndex, evPlay = ctx.Events.Count, ownUnitsBefore = V15UnitCount(ctx, me), foeUnitsBefore = V15UnitCount(ctx, foe);
        S514F4Atom c0 = S514F4AtomNow();
        L(fx + " def: id=" + def.Id + " name=" + def.Name + " cost=" + def.Cost + " type=" + (def.Type ?? "?") + " isUnit=" + def.IsUnit + " cardType=" + def.CardType + " spellType=" + def.SpellType + " subtype=" + (def.Subtype ?? "null") + " faction=" + (def.Faction ?? "?") + " targeted=" + def.Targeted + " desc=" + (def.Desc ?? ""));
        L(fx + " planReadOnly: " + V23Plan(def));
        L(fx + " setup: clearedMinions=" + cleared + " clearedOwnHand=" + removedHand + " chosenSlot=" + sChosen + " chosenCard=BL2 innerSlot=" + sInner + " outerSlot=" + sOuter + " farSlot=" + sFar + " allySlot=" + sAlly + " prepOk=" + prepOk + " energyBeforePlay=" + e0 + " handIndex=" + engineHandIdx + " handCount=" + h0 + " turn=" + ctx.Turn + " active=" + ctx.Active);
        L(fx + " baselineSnaps: chosen[" + chosen0 + "] inner[" + inner0 + "] outer[" + outer0 + "] far[" + far0 + "] ally[" + ally0 + "] myWarlord[" + wMy0 + "] foeWarlord[" + wFoe0 + "]");
        if (engineHandIdx < 0) { E(fx + "_NOT_HIT_NO_ENGINE_HAND_INDEX: AddToHand(" + cardId + ") 后 Hand.IndexOf(inst)<0"); yield break; }
        L(fx + " play: card=" + cardId + " handIdx=" + engineHandIdx + " energy=" + e0 + " targetSlot=" + sChosen + " mode=drv.SimulatePlay countersBefore[" + S514F4AtomText(c0) + "]");
        int playCode = drv.SimulatePlay(engineHandIdx, sChosen);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        S514F4Atom c1 = S514F4AtomNow();
        int eAfter = ps.Energy, hAfter = ps.Hand.Count, dAfter = ps.Discard.Count, rngIdx1 = ctx.RandomNumbersIndex;
        bool inHand = Gof72UiInHand(ctx, me, inst), inDiscard = Gof72UiInDiscard(ctx, me, inst);
        int costPaid = e0 - eAfter;
        bool playOk = playCode == RuleCodes.OK;
        bool energyOk = e0 == 20 && costPaid == def.Cost && costPaid == 2 && eAfter == 18;
        bool handDiscardOk = h0 == 1 && hAfter == 0 && dAfter == d0 + 1 && !inHand && inDiscard;
        bool ownUnitsOk = V15UnitCount(ctx, me) == ownUnitsBefore && FindOnBoard(ctx, me, cardId) == null;
        bool foeUnitsOk = V15UnitCount(ctx, foe) == foeUnitsBefore - 1;
        bool rngSame = rngIdx1 == rngIdx0;
        // ── Destroy（chosen）：IsAlive=false / Health=0 / Armor 不参与 / 离场 / 进敌方弃牌 / DeadUnits.IsRemnant=false ──
        bool chosenOnBoard = S514F4BoardHas(ctx, foe, chosen);
        bool chosenInDiscard = S514F4HasInst(os.Discard, chosen.Instance);
        bool chosenDeadMark = S514F4DeadMark(ctx, chosen, false);
        bool destroyedOk = !chosen.IsAlive && chosen.Health == 0 && chosen.Armor == chArm0 && chosen.Attack == chAtk0 && chosen.RangedAttack == chRng0 && chosen.MaxHealth == chMhp0
            && !chosenOnBoard && chosenInDiscard && chosenDeadMark;
        // ── Stun（外侧 slot7、内侧 slot5）：存活、面板不变、已晕 ──
        bool innerStunned = inner.IsAlive && inner.Has("stun") && inner.IsStunned && inner.KwValue("stun") >= 1 && inner.Attack == inAtk0 && inner.RangedAttack == inRng0 && inner.Armor == inArm0 && inner.Health == inHp0 && inner.MaxHealth == inMhp0;
        bool outerStunned = outer.IsAlive && outer.Has("stun") && outer.IsStunned && outer.KwValue("stun") >= 1 && outer.Attack == ouAtk0 && outer.RangedAttack == ouRng0 && outer.Armor == ouArm0 && outer.Health == ouHp0 && outer.MaxHealth == ouMhp0;
        bool stunnedOk = innerStunned && outerStunned;
        string wMy1 = V23Snap(wMy), wFoe1 = V23Snap(wFoe), inner1 = V23Snap(inner), outer1 = V23Snap(outer), far1 = V23Snap(far), ally1 = V23Snap(ally), chosen1 = V23Snap(chosen);
        bool farUntouched = String.Equals(far1, far0, StringComparison.Ordinal) && !far.Has("stun") && !far.IsStunned && far.KwValue("stun") == 0;
        bool allyUntouched = String.Equals(ally1, ally0, StringComparison.Ordinal) && !ally.Has("stun") && !ally.IsStunned && ally.KwValue("stun") == 0;
        bool warlordsUntouched = String.Equals(wMy1, wMy0, StringComparison.Ordinal) && String.Equals(wFoe1, wFoe0, StringComparison.Ordinal) && !wMy.Has("stun") && !wFoe.Has("stun");
        bool untouchedOk = farUntouched && allyUntouched && warlordsUntouched && os.Hand.Count == foeHand0 && os.Deck.Count == foeDeck0 && ps.Deck.Count == deck0;
        int dRuns = c1.Core.V23.Runs - c0.Core.V23.Runs, dSteps = c1.Core.V23.Steps - c0.Core.V23.Steps, dHits = c1.Core.V23.Hits - c0.Core.V23.Hits, dDeclined = c1.Core.V23.Declined - c0.Core.V23.Declined, dDrift = c1.Core.V23.Drift - c0.Core.V23.Drift;
        int dHeals = c1.Core.V23.Heals - c0.Core.V23.Heals, dHealActual = c1.Core.V23.HealActual - c0.Core.V23.HealActual, dStat = c1.Core.V23.StatHits - c0.Core.V23.StatHits, dTrait = c1.Core.V23.TraitHits - c0.Core.V23.TraitHits;
        bool v23DeltaOk = V23AtomDeltaOk(c0.Core.V23, c1.Core.V23, 1, 2, 3, 0, 0, 0, 0, 0);
        bool destroyDeltaOk = S514F4DestroyDeltaIs(c0, c1, 1, 1, 1, 0, 0, 0, 0);
        int lastDt = RuleCore.StructuredAtomDestroyLastDeathTypeForTest, lastDec = RuleCore.StructuredAtomDestroyLastDeathDecidableForTest, lastTrig = RuleCore.StructuredAtomDestroyLastTriggerForTest, lastSrc = RuleCore.StructuredAtomDestroyLastActingSourceForTest;
        bool destroyLastOk = lastDt == 30 && lastDec == 1 && lastTrig == 0 && lastSrc == 0;
        bool laneDeltaOk = destroyDeltaOk && destroyLastOk && S514F4CoreOtherZero(c0.Core, c1.Core) && S514F4OtherFramesZero(c0, c1);
        string atomCast = AtomEngineEvents(ctx, evPlay);
        int rowComposerLogs = V13Occurrences(atomCast, "原子引擎[RowComposer]");
        int step0Logs = V13Occurrences(atomCast, "原子引擎[RowComposer]·" + cardId + "·step0：");
        int step1Logs = V13Occurrences(atomCast, "原子引擎[RowComposer]·" + cardId + "·step1：");
        int destroyLogs = V13Occurrences(atomCast, "LineA.Destroy");
        int destroyPrimLogs = V13Occurrences(atomCast, "CtlDestroyOne");
        int stunLogs = V13Occurrences(atomCast, "LineA.Stun");
        int stunPrimLogs = V13Occurrences(atomCast, "CtlStunOne");
        bool atomTextOk = rowComposerLogs > 0 && step0Logs > 0 && step1Logs > 0 && destroyLogs > 0 && destroyPrimLogs > 0 && stunLogs > 0 && stunPrimLogs > 0;
        bool noLegacyLog = !V18HasEventText(ctx, evPlay, "战术卡：「");
        bool afterPlayOk = prepOk && playOk && energyOk && handDiscardOk && ownUnitsOk && foeUnitsOk && destroyedOk && stunnedOk && untouchedOk && rngSame && v23DeltaOk && laneDeltaOk && atomTextOk && noLegacyLog;
        L(fx + "_AFTER_PLAY_STATE chosen[" + chosen1 + "] inner[" + inner1 + "] outer[" + outer1 + "] far[" + far1 + "] ally[" + ally1 + "] myWarlord[" + wMy1 + "] foeWarlord[" + wFoe1 + "]");
        L(fx + "_RESULT fixture=" + fx + " scenario=MUSTKNOW_HIDDEN_TACTIC_DESTROY_CHOSEN_THEN_STUN_TWO_ADJACENT card=" + cardId + " cardName=" + (def.Name ?? "?") + " cost=" + def.Cost + " targeted=" + def.Targeted + " directSimulatePlay=1 simSlot=" + sChosen
            + " countersBefore[" + S514F4AtomText(c0) + "]"
            + " playCode=" + playCode + " energyBefore=" + e0 + " energyAfter=" + eAfter + " costPaid=" + costPaid + " handCountBefore=" + h0 + " handCountAfter=" + hAfter + " discardBefore=" + d0 + " discardAfter=" + dAfter + " inDiscard=" + inDiscard + " inHand=" + inHand + " tacticOnBoard=" + (FindOnBoard(ctx, me, cardId) != null) + " ownUnitsBefore=" + ownUnitsBefore + " ownUnitsAfter=" + V15UnitCount(ctx, me) + " foeUnitsBefore=" + foeUnitsBefore + " foeUnitsAfter=" + V15UnitCount(ctx, foe)
            + " chosenSlot=" + sChosen + " chosenCard=BL2 chosenHpBefore=" + chHp0 + "/" + chMhp0 + " chosenAttackBefore=" + chAtk0 + " chosenRangedBefore=" + chRng0 + " chosenArmourBefore=" + chArm0 + " chosenAliveAfter=" + chosen.IsAlive + " chosenHealthAfter=" + chosen.Health + " chosenArmourAfter=" + chosen.Armor + " chosenAttackAfterDestroy=" + chosen.Attack + " chosenMaxHpAfterDestroy=" + chosen.MaxHealth + " chosenOnBoardAfter=" + chosenOnBoard + " chosenInDiscard=" + chosenInDiscard + " chosenDeadMarkRemnantFalse=" + chosenDeadMark
            + " innerSlot=" + sInner + " innerCard=SW5 innerAttackBefore=" + inAtk0 + " innerAttackAfter=" + inner.Attack + " innerHpBefore=" + inHp0 + "/" + inMhp0 + " innerHpAfter=" + inner.Health + "/" + inner.MaxHealth + " innerStunKwBefore=0 innerStunKwAfter=" + inner.KwValue("stun") + " innerHasStun=" + inner.Has("stun") + " innerIsStunned=" + inner.IsStunned + " innerStunnedOk=" + innerStunned
            + " outerSlot=" + sOuter + " outerCard=BL2 outerAttackBefore=" + ouAtk0 + " outerAttackAfter=" + outer.Attack + " outerHpBefore=" + ouHp0 + "/" + ouMhp0 + " outerHpAfter=" + outer.Health + "/" + outer.MaxHealth + " outerStunKwBefore=0 outerStunKwAfter=" + outer.KwValue("stun") + " outerHasStun=" + outer.Has("stun") + " outerIsStunned=" + outer.IsStunned + " outerStunnedOk=" + outerStunned
            + " farSlot=" + sFar + " farCard=SW5 farUntouched=" + farUntouched + " farHasStun=" + far.Has("stun") + " allySlot=" + sAlly + " allyCard=SW5 allyUntouched=" + allyUntouched + " allyHasStun=" + ally.Has("stun") + " warlordsUntouched=" + warlordsUntouched + " untouchedOk=" + untouchedOk
            + " v23RunsDelta=" + dRuns + " v23StepsDelta=" + dSteps + " v23HitsDelta=" + dHits + " v23DeclinedDelta=" + dDeclined + " v23DriftDelta=" + dDrift + " v23HealsDelta=" + dHeals + " v23HealActualDelta=" + dHealActual + " v23StatHitsDelta=" + dStat + " v23TraitHitsDelta=" + dTrait
            + " expectedV23Delta=runs1,steps2,hits3,declined0,drift0,heals0,healActual0,statHits0,traitHits0;destroy=rows1,calls1,destroyed1,skippedDead0,skippedInvulnerable0,destroyedRemnant0,skippedOther0,lastDeathType30,decidable1,trigger0,actingSource0;otherLanes0"
            + " destroyRowsDelta=" + (c1.DRows - c0.DRows) + " destroyCallsDelta=" + (c1.DCalls - c0.DCalls) + " destroyedDelta=" + (c1.DDestroyed - c0.DDestroyed) + " destroySkippedDeadDelta=" + (c1.DDead - c0.DDead) + " destroySkippedInvulnerableDelta=" + (c1.DInvuln - c0.DInvuln) + " destroyedRemnantDelta=" + (c1.DRemnant - c0.DRemnant) + " destroySkippedOtherDelta=" + (c1.DOther - c0.DOther) + " destroyLastDeathType=" + lastDt + " destroyLastDecidable=" + lastDec + " destroyLastTrigger=" + lastTrig + " destroyLastActingSource=" + lastSrc
            + " rngBeforeIdx=" + rngIdx0 + " rngAfterIdx=" + rngIdx1 + " rngSame=" + rngSame + " rowComposerLogs=" + rowComposerLogs + " step0Logs=" + step0Logs + " step1Logs=" + step1Logs + " destroyLogs=" + destroyLogs + " destroyPrimLogs=" + destroyPrimLogs + " stunLogs=" + stunLogs + " stunPrimLogs=" + stunPrimLogs
            + " prepOk=" + prepOk + " playOk=" + playOk + " energyOk=" + energyOk + " handDiscardOk=" + handDiscardOk + " ownUnitsOk=" + ownUnitsOk + " foeUnitsOk=" + foeUnitsOk + " destroyedOk=" + destroyedOk + " stunnedOk=" + stunnedOk + " untouchedOk=" + untouchedOk + " v23DeltaOk=" + v23DeltaOk + " destroyDeltaOk=" + destroyDeltaOk + " destroyLastOk=" + destroyLastOk + " laneDeltaOk=" + laneDeltaOk + " atomTextOk=" + atomTextOk + " noLegacyLog=" + noLegacyLog + " afterPlayOk=" + afterPlayOk + " fullOk=" + afterPlayOk
            + " countersAfterPlay[" + S514F4AtomText(c1) + "] deltaAfterPlay[" + V23AtomDelta(c0.Core.V23, c1.Core.V23) + "] laneDeltaAfterPlay[" + S514F4DeltaText(c0, c1) + "]"
            + " chosenSnapAfterCast[" + chosen1 + "] innerSnapAfterCast[" + inner1 + "] outerSnapAfterCast[" + outer1 + "] farSnapAfterCast[" + far1 + "] allySnapAfterCast[" + ally1 + "] myWarlordSnapAfterCast[" + wMy1 + "] foeWarlordSnapAfterCast[" + wFoe1 + "]"
            + " atomEventsAfterPlay=[" + atomCast + "]"
            + " NOTE=S514F4_MUSTKNOW_realHiddenHand_realSimulatePlay_slot6_paid2_20to18_destroyChosenBL2_directNoHurt_deadToDiscard_then_stunAdjacentOuterSlot7InnerSlot5_bothAliveStunned_warlordAndFarSlot8Untouched_v23Hits3");
        L(fx + " atomCountersTextAfter=" + S514F4AtomText(S514F4AtomNow()));
        L(fx + " boardAfter:" + AtomBoardSnap(ctx));
        L(fx + " events:" + EventsSince(ctx, evPlay));
    }

    // ════════════════════════════════════════════════════════════════════════════════════════════════════
    //  ATOM_S514_F4_ASH39：Deadly Ambush（可见战术 ASH39，费2，targeted=1）—— 主场景：drv.SimulatePlay(idx, 友方 BL2 槽位)
    //  truth 两行：lg0 ca30 bt3 trait460 flank 永久（ta90 friendlyUnits1 includeMinions1）；lg1 ca130 Stun（ta90 enemyUnits1 includeMinions1）。两行以 chosen 归属互斥。
    //  旧正文把「A or B」解析为随机 chooseone（PickTarget=null/PickSide=""）⇒ PlayTacticCore 的 chosen 回查 own.Board[slot]；本场景点定己方 BL2(slot6)：
    //  期望：playCode=0；energy 20→18 付2；手牌1→0进弃牌；不落场/不增单位；己方 BL2 存活、面板(3/3/0/2)不变、flank KwValue 0→1 Has=true、TraitRec +1 为永久(timingBits0)、TempBuffs 不变、未带 stun（row1 对友方 Empty）；
    //        友方旁观 SW5、敌方见证、双方督军逐字不变；RNG 不变；v23 runs+1 steps+2 hits+1 declined0 drift0 heals0 healActual0 statHits0 traitHits+1；旧计数/其它新帧/独立 lane 全 Δ0；
    //        生产 RuleCore.EndTurn+Pump 后 flank 仍在（永久）、计数冻结。
    // ════════════════════════════════════════════════════════════════════════════════════════════════════
    static IEnumerator RunS514F4Ash39(BattleDriver drv)
    {
        string fx = "ATOM_S514_F4_ASH39", cardId = "ASH39";
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx == null || ctx.IsOver) { E(fx + ": battle over/null ctx before setup"); yield break; }
        var def = FindCard(cardId); var wolfDef = FindCard("SW5"); var legionDef = FindCard("BL2");
        if (def == null || wolfDef == null || legionDef == null) { E(fx + ": CardDatabase 缺真卡 ASH39/SW5/BL2 ⇒ 如实中止"); yield break; }
        RaiseEnergy(ctx, me);
        int cleared = V11ClearMinions(ctx);
        string removedIds; int removedHand = V18ClearOwnHand(ctx, me, out removedIds);
        var ps = ctx.Players[me]; var os = ctx.Players[foe];
        var wMy = ps.Warlord; var wFoe = os.Warlord;
        if (wMy == null || wFoe == null) { E(fx + "_NOT_HIT_SETUP: 缺督军"); yield break; }
        int sTarget = BoardSlots.SlotOf(BoardSlots.Right, 1);   // 6：己方 BL2（被点定/友方 troop）
        int sAlly = BoardSlots.SlotOf(BoardSlots.Right, 0);     // 5：己方 SW5 旁观
        int sEnemy = BoardSlots.SlotOf(BoardSlots.Left, 0);     // 3：敌方 SW5 见证
        var target = V11InjectEnemyUnit(ctx, me, sTarget, legionDef);
        var ally = V11InjectEnemyUnit(ctx, me, sAlly, wolfDef);
        var enemy = V11InjectEnemyUnit(ctx, foe, sEnemy, wolfDef);
        if (target == null || ally == null || enemy == null) { E(fx + "_NOT_HIT_SETUP: 见证注入失败 target=" + sTarget + " ally=" + sAlly + " enemy=" + sEnemy); yield break; }
        int atk0 = target.Attack, rng0 = target.RangedAttack, arm0 = target.Armor, hp0 = target.Health, mhp0 = target.MaxHealth, tmp0 = S513TmpN(target), tr0 = S514F4TrN(target);
        bool prepOk = cleared >= 0 && target.IsAlive && ally.IsAlive && enemy.IsAlive && wMy.IsAlive && wFoe.IsAlive && target.OwnerSeat == me && ally.OwnerSeat == me && enemy.OwnerSeat == foe
            && ReferenceEquals(ps.Board[sTarget], target) && ReferenceEquals(ps.Board[sAlly], ally) && ReferenceEquals(os.Board[sEnemy], enemy)
            && !target.Has("flank") && target.KwValue("flank") == 0 && !target.Has("stun") && !ally.Has("flank") && !enemy.Has("stun") && !enemy.Has("flank");
        string target0 = V23Snap(target), ally0 = V23Snap(ally), enemy0 = V23Snap(enemy), wMy0 = V23Snap(wMy), wFoe0 = V23Snap(wFoe);
        int ownUnitsBefore = V15UnitCount(ctx, me), foeUnitsBefore = V15UnitCount(ctx, foe);
        var inst = AddToHand(ctx, me, def); int engineHandIdx = HandIndexOf(ctx, me, inst);
        int e0 = ps.Energy, h0 = ps.Hand.Count, d0 = ps.Discard.Count, rngIdx0 = ctx.RandomNumbersIndex, evPlay = ctx.Events.Count;
        S514F4Atom c0 = S514F4AtomNow();
        L(fx + " def: id=" + def.Id + " name=" + def.Name + " cost=" + def.Cost + " type=" + (def.Type ?? "?") + " isUnit=" + def.IsUnit + " cardType=" + def.CardType + " spellType=" + def.SpellType + " faction=" + (def.Faction ?? "?") + " targeted=" + def.Targeted + " desc=" + (def.Desc ?? ""));
        L(fx + " planReadOnly: " + V23Plan(def));
        L(fx + " setup: clearedMinions=" + cleared + " clearedOwnHand=" + removedHand + " targetSlot=" + sTarget + " targetCard=BL2 allySlot=" + sAlly + " enemySlot=" + sEnemy + " prepOk=" + prepOk + " targetBase atk=" + atk0 + " rng=" + rng0 + " arm=" + arm0 + " hp=" + hp0 + "/" + mhp0 + " temp=" + tmp0 + " traitRecs=" + tr0 + " energyBeforePlay=" + e0 + " handIndex=" + engineHandIdx + " turn=" + ctx.Turn + " active=" + ctx.Active);
        L(fx + " baselineSnaps: target[" + target0 + "] ally[" + ally0 + "] enemy[" + enemy0 + "] myWarlord[" + wMy0 + "] foeWarlord[" + wFoe0 + "]");
        if (engineHandIdx < 0) { E(fx + "_NOT_HIT_NO_ENGINE_HAND_INDEX: AddToHand(ASH39) 后 Hand.IndexOf(inst)<0"); yield break; }
        L(fx + " play: card=" + cardId + " handIdx=" + engineHandIdx + " energy=" + e0 + " targetSlot=" + sTarget + " mode=drv.SimulatePlay(legacyChooseOnePickSideEmpty->ownBoardSlot) countersBefore[" + S514F4AtomText(c0) + "]");
        int playCode = drv.SimulatePlay(engineHandIdx, sTarget);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        S514F4Atom c1 = S514F4AtomNow();
        int eAfter = ps.Energy, hAfter = ps.Hand.Count, dAfter = ps.Discard.Count, rngIdx1 = ctx.RandomNumbersIndex;
        bool inHand = Gof72UiInHand(ctx, me, inst), inDiscard = Gof72UiInDiscard(ctx, me, inst);
        int costPaid = e0 - eAfter;
        bool playOk = playCode == RuleCodes.OK;
        bool energyOk = e0 == 20 && costPaid == def.Cost && costPaid == 2 && eAfter == 18;
        bool handDiscardOk = h0 == 1 && hAfter == 0 && dAfter == d0 + 1 && !inHand && inDiscard;
        bool noUnitAdded = V15UnitCount(ctx, me) == ownUnitsBefore && V15UnitCount(ctx, foe) == foeUnitsBefore && FindOnBoard(ctx, me, cardId) == null;
        int flankKw1 = target.KwValue("flank"), targetTmp1 = S513TmpN(target), targetTr1 = V18TraitRecCount(target);
        bool flankApplied = target.IsAlive && target.Has("flank") && flankKw1 == 1 && targetTr1 == tr0 + 1 && V21RecOkT(target, "flank", 1, 0) && targetTmp1 == tmp0;
        bool statsUnchanged = target.Attack == atk0 && target.RangedAttack == rng0 && target.Armor == arm0 && target.Health == hp0 && target.MaxHealth == mhp0;
        bool stunRowNotOnFriendly = !target.Has("stun") && !target.IsStunned && target.KwValue("stun") == 0;
        bool targetOk = flankApplied && statsUnchanged && stunRowNotOnFriendly;
        string target1 = V23Snap(target), ally1 = V23Snap(ally), enemy1 = V23Snap(enemy), wMy1 = V23Snap(wMy), wFoe1 = V23Snap(wFoe);
        bool othersOk = String.Equals(ally1, ally0, StringComparison.Ordinal) && String.Equals(enemy1, enemy0, StringComparison.Ordinal) && String.Equals(wMy1, wMy0, StringComparison.Ordinal) && String.Equals(wFoe1, wFoe0, StringComparison.Ordinal)
            && !ally.Has("flank") && !ally.Has("stun") && !enemy.Has("flank") && !enemy.Has("stun");
        bool rngSame = rngIdx1 == rngIdx0;
        int dRuns = c1.Core.V23.Runs - c0.Core.V23.Runs, dSteps = c1.Core.V23.Steps - c0.Core.V23.Steps, dHits = c1.Core.V23.Hits - c0.Core.V23.Hits, dDeclined = c1.Core.V23.Declined - c0.Core.V23.Declined, dDrift = c1.Core.V23.Drift - c0.Core.V23.Drift;
        int dHeals = c1.Core.V23.Heals - c0.Core.V23.Heals, dHealActual = c1.Core.V23.HealActual - c0.Core.V23.HealActual, dStat = c1.Core.V23.StatHits - c0.Core.V23.StatHits, dTrait = c1.Core.V23.TraitHits - c0.Core.V23.TraitHits;
        bool v23DeltaOk = V23AtomDeltaOk(c0.Core.V23, c1.Core.V23, 1, 2, 1, 0, 0, 0, 0, 1);
        bool laneDeltaOk = S514F4DestroyDeltaIs(c0, c1, 0, 0, 0, 0, 0, 0, 0) && S514F4CoreOtherZero(c0.Core, c1.Core) && S514F4OtherFramesZero(c0, c1);
        string atomCast = AtomEngineEvents(ctx, evPlay);
        int rowComposerLogs = V13Occurrences(atomCast, "原子引擎[RowComposer]");
        int step0Logs = V13Occurrences(atomCast, "原子引擎[RowComposer]·ASH39·step0：");
        int step1Logs = V13Occurrences(atomCast, "原子引擎[RowComposer]·ASH39·step1：");
        int addTraitLogs = V13Occurrences(atomCast, "addTrait");
        int flankTextLogs = V13Occurrences(atomCast, "flank(460)");
        int stunLogs = V13Occurrences(atomCast, "LineA.Stun");
        bool zeroStunTargetsLogged = atomCast.IndexOf("目标 0 个 · 成功 0", StringComparison.Ordinal) >= 0;
        bool atomTextOk = rowComposerLogs > 0 && step0Logs > 0 && step1Logs > 0 && flankTextLogs > 0 && stunLogs > 0 && zeroStunTargetsLogged;
        bool noLegacyLog = !V18HasEventText(ctx, evPlay, "战术卡：「");
        bool afterCastOk = prepOk && playOk && energyOk && handDiscardOk && noUnitAdded && targetOk && othersOk && rngSame && v23DeltaOk && laneDeltaOk && atomTextOk && noLegacyLog;
        L(fx + "_AFTER_PLAY_STATE target[" + target1 + "] ally[" + ally1 + "] enemy[" + enemy1 + "] myWarlord[" + wMy1 + "] foeWarlord[" + wFoe1 + "]");
        // ── 永久：生产 RuleCore.EndTurn+Pump 同步读（不跑 AI）──
        S514F4Atom cBeforeEnd = S514F4AtomNow();
        RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx);
        S514F4Atom c2 = S514F4AtomNow();
        int activeAfterEnd = ctx.Active;
        string targetEnd = V23Snap(target);
        bool permOk = ctx.Active == foe && target.IsAlive && target.Has("flank") && target.KwValue("flank") == 1 && V21RecOkT(target, "flank", 1, 0) && V18TraitRecCount(target) == tr0 + 1 && S513TmpN(target) == tmp0
            && target.Attack == atk0 && target.RangedAttack == rng0 && target.Armor == arm0 && target.Health == hp0 && target.MaxHealth == mhp0 && !target.Has("stun");
        bool countersFrozen = S514F4Frozen(cBeforeEnd, c2);
        bool afterEndOk = permOk && countersFrozen;
        bool fullOk = afterCastOk && afterEndOk;
        L(fx + "_AFTER_ENDTURN active=" + activeAfterEnd + " turn=" + ctx.Turn + " target[" + targetEnd + "] flankKw=" + target.KwValue("flank") + " traitRecs=" + V18TraitRecCount(target) + " temp=" + S513TmpN(target) + " permOk=" + permOk + " countersFrozen=" + countersFrozen);
        L(fx + "_RESULT fixture=" + fx + " scenario=ASH39_SIMULATEPLAY_FRIENDLY_CHOSEN_FLANK_PERMANENT_STUN_ROW_EMPTY card=" + cardId + " cardName=" + (def.Name ?? "?") + " cost=" + def.Cost + " targeted=" + def.Targeted + " directSimulatePlay=1 simSlot=" + sTarget + " chosenVia=ownBoardSlot"
            + " countersBefore[" + S514F4AtomText(c0) + "]"
            + " playCode=" + playCode + " energyBefore=" + e0 + " energyAfter=" + eAfter + " costPaid=" + costPaid + " handCountBefore=" + h0 + " handCountAfter=" + hAfter + " discardBefore=" + d0 + " discardAfter=" + dAfter + " inDiscard=" + inDiscard + " inHand=" + inHand + " tacticOnBoard=" + (FindOnBoard(ctx, me, cardId) != null) + " ownUnitsBefore=" + ownUnitsBefore + " ownUnitsAfter=" + V15UnitCount(ctx, me) + " foeUnitsBefore=" + foeUnitsBefore + " foeUnitsAfter=" + V15UnitCount(ctx, foe)
            + " targetSlot=" + sTarget + " targetCard=BL2 targetAttackBefore=" + atk0 + " targetAttackAfterCast=" + target.Attack + " targetRangedBefore=" + rng0 + " targetRangedAfterCast=" + target.RangedAttack + " targetArmourBefore=" + arm0 + " targetArmourAfterCast=" + target.Armor + " targetHpBefore=" + hp0 + "/" + mhp0 + " targetHpAfterCast=" + target.Health + "/" + target.MaxHealth + " flankKwBefore=0 flankKwAfterCast=" + flankKw1 + " flankHasAfterCast=" + target.Has("flank") + " flankTraitRecsBefore=" + tr0 + " flankTraitRecsAfterCast=" + targetTr1 + " flankPermanentRec=" + V21RecOkT(target, "flank", 1, 0) + " flankRecTiming1Count=" + V21RecCountT(target, "flank", 1) + " targetTempBuffsBefore=" + tmp0 + " targetTempBuffsAfterCast=" + targetTmp1
            + " targetHasStunAfterCast=" + target.Has("stun") + " targetIsStunnedAfterCast=" + target.IsStunned + " targetStunKwAfterCast=" + target.KwValue("stun") + " flankApplied=" + flankApplied + " statsUnchanged=" + statsUnchanged + " stunRowNotOnFriendly=" + stunRowNotOnFriendly
            + " allySlot=" + sAlly + " allyUntouched=" + String.Equals(ally1, ally0, StringComparison.Ordinal) + " enemySlot=" + sEnemy + " enemyUntouched=" + String.Equals(enemy1, enemy0, StringComparison.Ordinal) + " othersOk=" + othersOk
            + " v23RunsDelta=" + dRuns + " v23StepsDelta=" + dSteps + " v23HitsDelta=" + dHits + " v23DeclinedDelta=" + dDeclined + " v23DriftDelta=" + dDrift + " v23HealsDelta=" + dHeals + " v23HealActualDelta=" + dHealActual + " v23StatHitsDelta=" + dStat + " v23TraitHitsDelta=" + dTrait
            + " expectedV23Delta=runs1,steps2,hits1,declined0,drift0,heals0,healActual0,statHits0,traitHits1;otherLanes0"
            + " rngBeforeIdx=" + rngIdx0 + " rngAfterIdx=" + rngIdx1 + " rngSame=" + rngSame + " rowComposerLogs=" + rowComposerLogs + " step0Logs=" + step0Logs + " step1Logs=" + step1Logs + " addTraitLogs=" + addTraitLogs + " flankTextLogs=" + flankTextLogs + " stunLogs=" + stunLogs + " zeroStunTargetsLogged=" + zeroStunTargetsLogged
            + " prepOk=" + prepOk + " playOk=" + playOk + " energyOk=" + energyOk + " handDiscardOk=" + handDiscardOk + " noUnitAdded=" + noUnitAdded + " targetOk=" + targetOk + " othersOk=" + othersOk + " v23DeltaOk=" + v23DeltaOk + " laneDeltaOk=" + laneDeltaOk + " atomTextOk=" + atomTextOk + " noLegacyLog=" + noLegacyLog + " afterCastOk=" + afterCastOk
            + " activeAfterEnd=" + activeAfterEnd + " flankKwAfterEnd=" + target.KwValue("flank") + " flankRecAfterEnd=" + V21RecOkT(target, "flank", 1, 0) + " traitRecsAfterEnd=" + V18TraitRecCount(target) + " tempAfterEnd=" + S513TmpN(target) + " permOk=" + permOk + " countersFrozenAfterEnd=" + countersFrozen + " afterEndOk=" + afterEndOk + " afterPlayOk=" + fullOk + " fullOk=" + fullOk
            + " countersAfterPlay[" + S514F4AtomText(c1) + "] deltaAfterPlay[" + V23AtomDelta(c0.Core.V23, c1.Core.V23) + "] laneDeltaAfterPlay[" + S514F4DeltaText(c0, c1) + "] countersAfterEndTurn[" + S514F4AtomText(c2) + "] laneDeltaEndTurn[" + S514F4DeltaText(cBeforeEnd, c2) + "]"
            + " targetSnapAfterCast[" + target1 + "] targetSnapAfterEnd[" + targetEnd + "] allySnapAfterCast[" + ally1 + "] enemySnapAfterCast[" + enemy1 + "] myWarlordSnapAfterCast[" + wMy1 + "] foeWarlordSnapAfterCast[" + wFoe1 + "]"
            + " atomEventsAfterPlay=[" + atomCast + "]"
            + " NOTE=S514F4_ASH39_primary_realVisibleHand_realSimulatePlay_ownedSlot6_onlyFlankRowApplies_permanentTrait460_stunRowEmpty_friendlyNotStunned_v23Hits1_traitHits1;ENEMY_STUN_BRANCH=ATOM_S514_F4_ASH39_STUN");
        L(fx + " atomCountersTextAfter=" + S514F4AtomText(S514F4AtomNow()));
        L(fx + " boardAfter:" + AtomBoardSnap(ctx));
        L(fx + " events:" + EventsSince(ctx, evPlay));
    }

    // ════════════════════════════════════════════════════════════════════════════════════════════════════
    //  ATOM_S514_F4_ASH39_STUN：Deadly Ambush 敌方分支（补充场景，入口与主场景不同，如实标注）
    //  入口：同一张真手牌（AddToHand）→ 产品公开 RuleCore.PlayCard(ctx, me, engineHandIdx, sChosenEnemy, out landed, chosenEnemy)（显式对象目标 = 真实点击 pickedByPlayer 的同一实参；
    //        ⛔ 不是 drv.SimulatePlay —— 因旧正文 chooseone 使 SimulatePlay 的按槽回查只能落到己方盘面）。→ Pump → Wait1.5 → Pump。
    //  摆盘：敌方 BL2 选点在 foe slot6；敌方 SW5 旁观 foe slot5；己方 BL2 友方旁观 me slot6（证明不被 flank）。
    //  期望：playCode=0；energy 20→18 付2；手牌1→0进弃牌；敌方 BL2 存活、面板不变、Has("stun")=true IsStunned=true KwValue("stun")>=1；敌方 SW5/己方 BL2/双方督军逐字不变；
    //        无任何单位获得 flank（row0 ta90 friendly 对敌方 chosen → Empty）；RNG 不变；v23 runs+1 steps+2 hits+1 declined0 traitHits+0 statHits+0；其余独立 lane 全 Δ0；日志 step0 addTrait 目标0 / step1 LineA.Stun 命中敌方。
    // ════════════════════════════════════════════════════════════════════════════════════════════════════
    static IEnumerator RunS514F4Ash39Stun(BattleDriver drv)
    {
        string fx = "ATOM_S514_F4_ASH39_STUN", cardId = "ASH39";
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx == null || ctx.IsOver) { E(fx + ": battle over/null ctx before setup"); yield break; }
        var def = FindCard(cardId); var wolfDef = FindCard("SW5"); var legionDef = FindCard("BL2");
        if (def == null || wolfDef == null || legionDef == null) { E(fx + ": CardDatabase 缺真卡 ASH39/SW5/BL2 ⇒ 如实中止"); yield break; }
        RaiseEnergy(ctx, me);
        int cleared = V11ClearMinions(ctx);
        string removedIds; int removedHand = V18ClearOwnHand(ctx, me, out removedIds);
        var ps = ctx.Players[me]; var os = ctx.Players[foe];
        var wMy = ps.Warlord; var wFoe = os.Warlord;
        if (wMy == null || wFoe == null) { E(fx + "_NOT_HIT_SETUP: 缺督军"); yield break; }
        int sChosen = BoardSlots.SlotOf(BoardSlots.Right, 1);   // 6：敌方 BL2（显式 chosen）
        int sEnemyAlly = BoardSlots.SlotOf(BoardSlots.Right, 0); // 5：敌方 SW5 旁观
        int sOwn = BoardSlots.SlotOf(BoardSlots.Right, 1);       // 6：己方 BL2 旁观（同格号另一侧）
        var chosen = V11InjectEnemyUnit(ctx, foe, sChosen, legionDef);
        var enemyAlly = V11InjectEnemyUnit(ctx, foe, sEnemyAlly, wolfDef);
        var ownBystander = V11InjectEnemyUnit(ctx, me, sOwn, legionDef);
        if (chosen == null || enemyAlly == null || ownBystander == null) { E(fx + "_NOT_HIT_SETUP: 见证注入失败 chosen=" + sChosen + " enemyAlly=" + sEnemyAlly + " ownBystander=" + sOwn); yield break; }
        int chAtk0 = chosen.Attack, chRng0 = chosen.RangedAttack, chArm0 = chosen.Armor, chHp0 = chosen.Health, chMhp0 = chosen.MaxHealth, chTmp0 = S513TmpN(chosen);
        bool prepOk = cleared >= 0 && chosen.IsAlive && enemyAlly.IsAlive && ownBystander.IsAlive && wMy.IsAlive && wFoe.IsAlive && chosen.OwnerSeat == foe && enemyAlly.OwnerSeat == foe && ownBystander.OwnerSeat == me
            && ReferenceEquals(os.Board[sChosen], chosen) && ReferenceEquals(os.Board[sEnemyAlly], enemyAlly) && ReferenceEquals(ps.Board[sOwn], ownBystander)
            && !chosen.Has("stun") && !chosen.Has("flank") && !enemyAlly.Has("stun") && !ownBystander.Has("flank") && !ownBystander.Has("stun");
        string chosen0 = V23Snap(chosen), enemyAlly0 = V23Snap(enemyAlly), own0 = V23Snap(ownBystander), wMy0 = V23Snap(wMy), wFoe0 = V23Snap(wFoe);
        int ownUnitsBefore = V15UnitCount(ctx, me), foeUnitsBefore = V15UnitCount(ctx, foe);
        var inst = AddToHand(ctx, me, def); int engineHandIdx = HandIndexOf(ctx, me, inst);
        int e0 = ps.Energy, h0 = ps.Hand.Count, d0 = ps.Discard.Count, rngIdx0 = ctx.RandomNumbersIndex, evPlay = ctx.Events.Count;
        S514F4Atom c0 = S514F4AtomNow();
        L(fx + " def: id=" + def.Id + " name=" + def.Name + " cost=" + def.Cost + " type=" + (def.Type ?? "?") + " isUnit=" + def.IsUnit + " cardType=" + def.CardType + " targeted=" + def.Targeted + " desc=" + (def.Desc ?? ""));
        L(fx + " planReadOnly: " + V23Plan(def));
        L(fx + " setup: clearedMinions=" + cleared + " clearedOwnHand=" + removedHand + " chosenEnemySlot=" + sChosen + " chosenCard=BL2 enemyAllySlot=" + sEnemyAlly + " ownBystanderSlot=" + sOwn + " prepOk=" + prepOk + " chosenBase atk=" + chAtk0 + " rng=" + chRng0 + " arm=" + chArm0 + " hp=" + chHp0 + "/" + chMhp0 + " temp=" + chTmp0 + " energyBeforePlay=" + e0 + " handIndex=" + engineHandIdx + " turn=" + ctx.Turn + " active=" + ctx.Active);
        L(fx + " baselineSnaps: chosen[" + chosen0 + "] enemyAlly[" + enemyAlly0 + "] ownBystander[" + own0 + "] myWarlord[" + wMy0 + "] foeWarlord[" + wFoe0 + "]");
        if (engineHandIdx < 0) { E(fx + "_NOT_HIT_NO_ENGINE_HAND_INDEX: AddToHand(ASH39) 后 Hand.IndexOf(inst)<0"); yield break; }
        L(fx + " play: card=" + cardId + " handIdx=" + engineHandIdx + " energy=" + e0 + " targetSlot=" + sChosen + " mode=RuleCore.PlayCard_explicitChosenEnemy(supplementary;notSimulatePlay) countersBefore[" + S514F4AtomText(c0) + "]");
        int landedDummy = -1;
        int playCode = RuleCore.PlayCard(ctx, me, engineHandIdx, sChosen, out landedDummy, chosen);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        S514F4Atom c1 = S514F4AtomNow();
        int eAfter = ps.Energy, hAfter = ps.Hand.Count, dAfter = ps.Discard.Count, rngIdx1 = ctx.RandomNumbersIndex;
        bool inHand = Gof72UiInHand(ctx, me, inst), inDiscard = Gof72UiInDiscard(ctx, me, inst);
        int costPaid = e0 - eAfter;
        bool playOk = playCode == RuleCodes.OK;
        bool energyOk = e0 == 20 && costPaid == def.Cost && costPaid == 2 && eAfter == 18;
        bool handDiscardOk = h0 == 1 && hAfter == 0 && dAfter == d0 + 1 && !inHand && inDiscard;
        bool noUnitAdded = V15UnitCount(ctx, me) == ownUnitsBefore && V15UnitCount(ctx, foe) == foeUnitsBefore && FindOnBoard(ctx, me, cardId) == null;
        int stunKw1 = chosen.KwValue("stun");
        bool stunApplied = chosen.IsAlive && chosen.Has("stun") && chosen.IsStunned && stunKw1 >= 1 && chosen.Attack == chAtk0 && chosen.RangedAttack == chRng0 && chosen.Armor == chArm0 && chosen.Health == chHp0 && chosen.MaxHealth == chMhp0 && S513TmpN(chosen) == chTmp0;
        string chosen1 = V23Snap(chosen), enemyAlly1 = V23Snap(enemyAlly), own1 = V23Snap(ownBystander), wMy1 = V23Snap(wMy), wFoe1 = V23Snap(wFoe);
        bool noFlankApplied = !chosen.Has("flank") && chosen.KwValue("flank") == 0 && !ownBystander.Has("flank") && ownBystander.KwValue("flank") == 0 && !enemyAlly.Has("flank") && enemyAlly.KwValue("flank") == 0
            && !chosen.Has("blast") && !ownBystander.Has("blast") && !enemyAlly.Has("blast");
        bool untouchedOk = String.Equals(enemyAlly1, enemyAlly0, StringComparison.Ordinal) && String.Equals(own1, own0, StringComparison.Ordinal) && String.Equals(wMy1, wMy0, StringComparison.Ordinal) && String.Equals(wFoe1, wFoe0, StringComparison.Ordinal) && !enemyAlly.Has("stun") && !ownBystander.Has("stun");
        bool rngSame = rngIdx1 == rngIdx0;
        int dRuns = c1.Core.V23.Runs - c0.Core.V23.Runs, dSteps = c1.Core.V23.Steps - c0.Core.V23.Steps, dHits = c1.Core.V23.Hits - c0.Core.V23.Hits, dDeclined = c1.Core.V23.Declined - c0.Core.V23.Declined, dDrift = c1.Core.V23.Drift - c0.Core.V23.Drift;
        int dHeals = c1.Core.V23.Heals - c0.Core.V23.Heals, dHealActual = c1.Core.V23.HealActual - c0.Core.V23.HealActual, dStat = c1.Core.V23.StatHits - c0.Core.V23.StatHits, dTrait = c1.Core.V23.TraitHits - c0.Core.V23.TraitHits;
        bool v23DeltaOk = V23AtomDeltaOk(c0.Core.V23, c1.Core.V23, 1, 2, 1, 0, 0, 0, 0, 0);
        bool laneDeltaOk = S514F4DestroyDeltaIs(c0, c1, 0, 0, 0, 0, 0, 0, 0) && S514F4CoreOtherZero(c0.Core, c1.Core) && S514F4OtherFramesZero(c0, c1);
        string atomCast = AtomEngineEvents(ctx, evPlay);
        int rowComposerLogs = V13Occurrences(atomCast, "原子引擎[RowComposer]");
        int step0Logs = V13Occurrences(atomCast, "原子引擎[RowComposer]·ASH39·step0：");
        int step1Logs = V13Occurrences(atomCast, "原子引擎[RowComposer]·ASH39·step1：");
        int flankTextLogs = V13Occurrences(atomCast, "flank(460)");
        int stunLogs = V13Occurrences(atomCast, "LineA.Stun");
        int stunPrimLogs = V13Occurrences(atomCast, "CtlStunOne");
        bool zeroAddTraitLogged = atomCast.IndexOf("目标 0 个 · 成功 0", StringComparison.Ordinal) >= 0;
        bool atomTextOk = rowComposerLogs > 0 && step0Logs > 0 && step1Logs > 0 && flankTextLogs > 0 && stunLogs > 0 && stunPrimLogs > 0 && zeroAddTraitLogged;
        bool noLegacyLog = !V18HasEventText(ctx, evPlay, "战术卡：「");
        bool afterPlayOk = prepOk && playOk && energyOk && handDiscardOk && noUnitAdded && stunApplied && noFlankApplied && untouchedOk && rngSame && v23DeltaOk && laneDeltaOk && atomTextOk && noLegacyLog;
        L(fx + "_AFTER_PLAY_STATE chosen[" + chosen1 + "] enemyAlly[" + enemyAlly1 + "] ownBystander[" + own1 + "] myWarlord[" + wMy1 + "] foeWarlord[" + wFoe1 + "]");
        L(fx + "_RESULT fixture=" + fx + " scenario=ASH39_EXPLICIT_CHOSEN_ENEMY_STUN_BRANCH_SUPPLEMENTARY card=" + cardId + " cardName=" + (def.Name ?? "?") + " cost=" + def.Cost + " targeted=" + def.Targeted + " directSimulatePlay=0 directRuleCorePlayCardExplicitChosen=1 simSlot=" + sChosen + " chosenVia=explicitUnitStateArgument"
            + " countersBefore[" + S514F4AtomText(c0) + "]"
            + " playCode=" + playCode + " energyBefore=" + e0 + " energyAfter=" + eAfter + " costPaid=" + costPaid + " handCountBefore=" + h0 + " handCountAfter=" + hAfter + " discardBefore=" + d0 + " discardAfter=" + dAfter + " inDiscard=" + inDiscard + " inHand=" + inHand + " tacticOnBoard=" + (FindOnBoard(ctx, me, cardId) != null) + " ownUnitsBefore=" + ownUnitsBefore + " ownUnitsAfter=" + V15UnitCount(ctx, me) + " foeUnitsBefore=" + foeUnitsBefore + " foeUnitsAfter=" + V15UnitCount(ctx, foe)
            + " chosenEnemySlot=" + sChosen + " chosenCard=BL2 chosenAttackBefore=" + chAtk0 + " chosenAttackAfterCast=" + chosen.Attack + " chosenRangedAfterCast=" + chosen.RangedAttack + " chosenArmourAfterCast=" + chosen.Armor + " chosenHpBefore=" + chHp0 + "/" + chMhp0 + " chosenHpAfterCast=" + chosen.Health + "/" + chosen.MaxHealth + " chosenAliveAfterCast=" + chosen.IsAlive + " chosenStunKwBefore=0 chosenStunKwAfterCast=" + stunKw1 + " chosenHasStun=" + chosen.Has("stun") + " chosenIsStunned=" + chosen.IsStunned + " chosenTempBuffsBefore=" + chTmp0 + " chosenTempBuffsAfterCast=" + S513TmpN(chosen) + " stunApplied=" + stunApplied
            + " chosenHasFlankAfterCast=" + chosen.Has("flank") + " chosenHasBlastAfterCast=" + chosen.Has("blast") + " ownBystanderSlot=" + sOwn + " ownBystanderCard=BL2 ownBystanderUntouched=" + String.Equals(own1, own0, StringComparison.Ordinal) + " ownBystanderHasFlank=" + ownBystander.Has("flank") + " enemyAllySlot=" + sEnemyAlly + " enemyAllyCard=SW5 enemyAllyUntouched=" + String.Equals(enemyAlly1, enemyAlly0, StringComparison.Ordinal) + " enemyAllyHasStun=" + enemyAlly.Has("stun") + " noFlankApplied=" + noFlankApplied + " untouchedOk=" + untouchedOk
            + " v23RunsDelta=" + dRuns + " v23StepsDelta=" + dSteps + " v23HitsDelta=" + dHits + " v23DeclinedDelta=" + dDeclined + " v23DriftDelta=" + dDrift + " v23HealsDelta=" + dHeals + " v23HealActualDelta=" + dHealActual + " v23StatHitsDelta=" + dStat + " v23TraitHitsDelta=" + dTrait
            + " expectedV23Delta=runs1,steps2,hits1,declined0,drift0,heals0,healActual0,statHits0,traitHits0;otherLanes0"
            + " rngBeforeIdx=" + rngIdx0 + " rngAfterIdx=" + rngIdx1 + " rngSame=" + rngSame + " rowComposerLogs=" + rowComposerLogs + " step0Logs=" + step0Logs + " step1Logs=" + step1Logs + " flankTextLogs=" + flankTextLogs + " stunLogs=" + stunLogs + " stunPrimLogs=" + stunPrimLogs + " zeroAddTraitLogged=" + zeroAddTraitLogged
            + " prepOk=" + prepOk + " playOk=" + playOk + " energyOk=" + energyOk + " handDiscardOk=" + handDiscardOk + " noUnitAdded=" + noUnitAdded + " stunApplied=" + stunApplied + " noFlankApplied=" + noFlankApplied + " untouchedOk=" + untouchedOk + " v23DeltaOk=" + v23DeltaOk + " laneDeltaOk=" + laneDeltaOk + " atomTextOk=" + atomTextOk + " noLegacyLog=" + noLegacyLog + " afterPlayOk=" + afterPlayOk + " fullOk=" + afterPlayOk
            + " countersAfterPlay[" + S514F4AtomText(c1) + "] deltaAfterPlay[" + V23AtomDelta(c0.Core.V23, c1.Core.V23) + "] laneDeltaAfterPlay[" + S514F4DeltaText(c0, c1) + "]"
            + " chosenSnapAfterCast[" + chosen1 + "] enemyAllySnapAfterCast[" + enemyAlly1 + "] ownBystanderSnapAfterCast[" + own1 + "] myWarlordSnapAfterCast[" + wMy1 + "] foeWarlordSnapAfterCast[" + wFoe1 + "]"
            + " atomEventsAfterPlay=[" + atomCast + "]"
            + " NOTE=S514F4_ASH39_STUN_supplementary_realHand_RuleCorePlayCard_explicitChosenEnemyObject_paid2_20to18_row0FlankEmpty_row1StunApplied_hasStun_true_isStunned_true_v23Hits1_traitHits0_NOT_drvSimulatePlay");
        L(fx + " atomCountersTextAfter=" + S514F4AtomText(S514F4AtomNow()));
        L(fx + " boardAfter:" + AtomBoardSnap(ctx));
        L(fx + " events:" + EventsSince(ctx, evPlay));
    }

    // ════════════════════════════════════════════════════════════════════════════════════════════════════
    //  ATOM_S514_F4_DA41：Martial Superiority（可见战术 DA41，费1，targeted=1，DarkAngels）
    //  truth 两行：lg0 ca20 Heal 固定2 vo0（ta30_chosen，唯一原语 HealUnit）；lg1 ca60 playersAffected10 targetCriteria ta20 manaBuff{amount1,friendly1,quest1}（同行 heal2 是 ca60 不读的休眠残键）。
    //  摆盘：己方 ASH68 Night Spinner(2/6/0/8，静态 Flying/Sniper/Blast3 无触发) 在 slot6；夹具把其 Health 设为 MaxHealth−2=6（damaged 预备）；
    //        己方 BL2 旁观 slot5；敌方 SW5 见证 foe slot6；⛔ 不放 DA5（其 trigger695 会在任务点获得时治疗，污染读数）。
    //  期望：playCode=0；energy 20→19 付1；手牌1→0进弃牌；不落场/单位数不变；目标 Health 6→8（上限8不变、实际治疗2）、Attack/Ranged/Armour/Temp/TraitRec 不变；
    //        旁观/敌/双方督军逐字不变；QuestPoints q0→q0+1（未到阈值时 +1；到阈值则按 RuleCore.QuestPointStepFor 减阈值并记 QuestMilestone，公式给期望）；
    //        Faith/SpiritStones/UntilEndOfTurnMana/MaxEnergy 不变（BuffMana 生效支 quest，不是普通法力）；RNG 不变（未触发阈值时）；
    //        v23：runs+1 steps+2 hits+2(Heal实际命中1 + BuffMana applied1) declined0 drift0 heals+1 healActual+2 statHits0 traitHits0；旧 v21/v20 全0；
    //        LineA.BuffMana 独立：manaRows+1 manaApplied+1 manaQuest+1，Spirit/Faith/Create/Refill 0；SummonVariant/Frames/旧 Scb·Dh·Pilot/Destroy/其它新帧全 Δ0；日志经 RowComposer step0 doHeal + step1 buffMana(生效支=quest)。
    // ════════════════════════════════════════════════════════════════════════════════════════════════════
    static IEnumerator RunS514F4Da41(BattleDriver drv)
    {
        string fx = "ATOM_S514_F4_DA41", cardId = "DA41";
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx == null || ctx.IsOver) { E(fx + ": battle over/null ctx before setup"); yield break; }
        var def = FindCard(cardId); var healDef = FindCard("ASH68"); var bystanderDef = FindCard("BL2"); var enemyDef = FindCard("SW5");
        if (def == null || healDef == null || bystanderDef == null || enemyDef == null) { E(fx + ": CardDatabase 缺真卡 DA41/ASH68/BL2/SW5 ⇒ 如实中止"); yield break; }
        RaiseEnergy(ctx, me);
        int cleared = V11ClearMinions(ctx);
        string removedIds; int removedHand = V18ClearOwnHand(ctx, me, out removedIds);
        var ps = ctx.Players[me]; var os = ctx.Players[foe];
        var wMy = ps.Warlord; var wFoe = os.Warlord;
        if (wMy == null || wFoe == null) { E(fx + "_NOT_HIT_SETUP: 缺督军"); yield break; }
        int sTarget = BoardSlots.SlotOf(BoardSlots.Right, 1);   // 6：己方 ASH68
        int sAlly = BoardSlots.SlotOf(BoardSlots.Right, 0);     // 5：己方 BL2 旁观
        int sEnemy = BoardSlots.SlotOf(BoardSlots.Right, 1);    // 6：敌方 SW5 见证（另一侧同格号）
        var target = V11InjectEnemyUnit(ctx, me, sTarget, healDef);
        var ally = V11InjectEnemyUnit(ctx, me, sAlly, bystanderDef);
        var enemy = V11InjectEnemyUnit(ctx, foe, sEnemy, enemyDef);
        if (target == null || ally == null || enemy == null) { E(fx + "_NOT_HIT_SETUP: 见证注入失败 target=" + sTarget + " ally=" + sAlly + " enemy=" + sEnemy); yield break; }
        int mhp0 = target.MaxHealth;
        int hpInj = mhp0 - 2;
        if (hpInj <= 0) { E(fx + "_NOT_HIT_SETUP: ASH68 MaxHealth=" + mhp0 + " 不足以造受伤2点见证"); yield break; }
        target.Health = hpInj;   // 夹具预备（明示）：仅把当前生命调成已受伤（少2点），不经过伤害事件
        int atk0 = target.Attack, rng0 = target.RangedAttack, arm0 = target.Armor, tmp0 = S513TmpN(target), tr0 = V18TraitRecCount(target);
        bool prepOk = cleared >= 0 && target.IsAlive && ally.IsAlive && enemy.IsAlive && wMy.IsAlive && wFoe.IsAlive && target.OwnerSeat == me && ally.OwnerSeat == me && enemy.OwnerSeat == foe
            && ReferenceEquals(ps.Board[sTarget], target) && ReferenceEquals(ps.Board[sAlly], ally) && ReferenceEquals(os.Board[sEnemy], enemy) && hpInj < mhp0 && hpInj > 0;
        string target0 = V23Snap(target), ally0 = V23Snap(ally), enemy0 = V23Snap(enemy), wMy0 = V23Snap(wMy), wFoe0 = V23Snap(wFoe);
        int ownUnitsBefore = V15UnitCount(ctx, me), foeUnitsBefore = V15UnitCount(ctx, foe);
        int faith0 = ps.Faith, spirit0 = ps.SpiritStones, q0 = ps.QuestPoints, qm0 = ps.QuestMilestone, ue0 = ps.UntilEndOfTurnMana, maxE0 = ps.MaxEnergy, deck0 = ps.Deck.Count;
        int questStep = RuleCore.QuestPointStepFor(ctx); int expM; int expQ = S514F4QuestAfter(q0, questStep, 1, out expM);
        var inst = AddToHand(ctx, me, def); int engineHandIdx = HandIndexOf(ctx, me, inst);
        int e0 = ps.Energy, h0 = ps.Hand.Count, d0 = ps.Discard.Count, rngIdx0 = ctx.RandomNumbersIndex, evPlay = ctx.Events.Count, tally0 = ctx.Tally.HealDoneOf(me);
        S514F4Atom c0 = S514F4AtomNow();
        L(fx + " def: id=" + def.Id + " name=" + def.Name + " cost=" + def.Cost + " type=" + (def.Type ?? "?") + " isUnit=" + def.IsUnit + " cardType=" + def.CardType + " spellType=" + def.SpellType + " faction=" + (def.Faction ?? "?") + " targeted=" + def.Targeted + " desc=" + (def.Desc ?? ""));
        L(fx + " planReadOnly: " + V23Plan(def));
        L(fx + " setup: clearedMinions=" + cleared + " clearedOwnHand=" + removedHand + " targetSlot=" + sTarget + " targetCard=ASH68 allySlot=" + sAlly + " enemySlot=" + sEnemy + " prepOk=" + prepOk + " targetAtk=" + atk0 + " rng=" + rng0 + " arm=" + arm0 + " fixturePrepDamaged=true hpInjured=" + hpInj + "/" + mhp0 + " temp=" + tmp0 + " traitRecs=" + tr0 + " energyBeforePlay=" + e0 + " handIndex=" + engineHandIdx + " turn=" + ctx.Turn + " active=" + ctx.Active);
        L(fx + " baselineSnaps: targetDamaged[" + target0 + "] ally[" + ally0 + "] enemy[" + enemy0 + "] myWarlord[" + wMy0 + "] foeWarlord[" + wFoe0 + "] resourcesBefore faith=" + faith0 + " spirit=" + spirit0 + " quest=" + q0 + " questMilestone=" + qm0 + " questStep=" + questStep + " untilEotMana=" + ue0 + " maxEnergy=" + maxE0);
        if (engineHandIdx < 0) { E(fx + "_NOT_HIT_NO_ENGINE_HAND_INDEX: AddToHand(DA41) 后 Hand.IndexOf(inst)<0"); yield break; }
        L(fx + " play: card=" + cardId + " handIdx=" + engineHandIdx + " energy=" + e0 + " targetSlot=" + sTarget + " mode=drv.SimulatePlay countersBefore[" + S514F4AtomText(c0) + "]");
        int playCode = drv.SimulatePlay(engineHandIdx, sTarget);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        S514F4Atom c1 = S514F4AtomNow();
        int eAfter = ps.Energy, hAfter = ps.Hand.Count, dAfter = ps.Discard.Count, rngIdx1 = ctx.RandomNumbersIndex;
        bool inHand = Gof72UiInHand(ctx, me, inst), inDiscard = Gof72UiInDiscard(ctx, me, inst);
        int costPaid = e0 - eAfter;
        bool playOk = playCode == RuleCodes.OK;
        bool energyOk = e0 == 20 && costPaid == def.Cost && costPaid == 1 && eAfter == 19 && ps.MaxEnergy == maxE0;
        bool handDiscardOk = h0 == 1 && hAfter == 0 && dAfter == d0 + 1 && !inHand && inDiscard;
        bool noUnitAdded = V15UnitCount(ctx, me) == ownUnitsBefore && V15UnitCount(ctx, foe) == foeUnitsBefore && FindOnBoard(ctx, me, cardId) == null;
        int actualHeal = target.Health - hpInj; int tallyDelta = ctx.Tally.HealDoneOf(me) - tally0;
        bool targetOk = target.IsAlive && target.Health == hpInj + 2 && target.Health == mhp0 && target.MaxHealth == mhp0 && actualHeal == 2 && target.Attack == atk0 && target.RangedAttack == rng0 && target.Armor == arm0 && S513TmpN(target) == tmp0 && V18TraitRecCount(target) == tr0 && tallyDelta == 2;
        string target1 = V23Snap(target), ally1 = V23Snap(ally), enemy1 = V23Snap(enemy), wMy1 = V23Snap(wMy), wFoe1 = V23Snap(wFoe);
        bool othersOk = String.Equals(ally1, ally0, StringComparison.Ordinal) && String.Equals(enemy1, enemy0, StringComparison.Ordinal) && String.Equals(wMy1, wMy0, StringComparison.Ordinal) && String.Equals(wFoe1, wFoe0, StringComparison.Ordinal);
        int q1 = ps.QuestPoints, qm1 = ps.QuestMilestone, faith1 = ps.Faith, spirit1 = ps.SpiritStones, ue1 = ps.UntilEndOfTurnMana;
        bool questOk = q1 == expQ && (qm1 - qm0) == expM;
        bool otherResOk = faith1 == faith0 && spirit1 == spirit0 && ue1 == ue0 && ps.MaxEnergy == maxE0;
        bool rngSame = rngIdx1 == rngIdx0;
        bool rngOk = rngSame || expM > 0;
        bool deckOk = expM > 0 || ps.Deck.Count == deck0;
        int dRuns = c1.Core.V23.Runs - c0.Core.V23.Runs, dSteps = c1.Core.V23.Steps - c0.Core.V23.Steps, dHits = c1.Core.V23.Hits - c0.Core.V23.Hits, dDeclined = c1.Core.V23.Declined - c0.Core.V23.Declined, dDrift = c1.Core.V23.Drift - c0.Core.V23.Drift;
        int dHeals = c1.Core.V23.Heals - c0.Core.V23.Heals, dHealActual = c1.Core.V23.HealActual - c0.Core.V23.HealActual, dStat = c1.Core.V23.StatHits - c0.Core.V23.StatHits, dTrait = c1.Core.V23.TraitHits - c0.Core.V23.TraitHits;
        bool v23DeltaOk = V23AtomDeltaOk(c0.Core.V23, c1.Core.V23, 1, 2, 2, 0, 1, 2, 0, 0);
        bool manaDeltaOk = S514F4ManaDeltaIs(c0.Core, c1.Core, 1, 1, 0, 0, 1, 0, 0);
        bool laneDeltaOk = manaDeltaOk && S514F4NonManaLanesZero(c0.Core, c1.Core) && S514F4DestroyDeltaIs(c0, c1, 0, 0, 0, 0, 0, 0, 0) && S514F4OtherFramesZero(c0, c1);
        string atomCast = AtomEngineEvents(ctx, evPlay);
        int rowComposerLogs = V13Occurrences(atomCast, "原子引擎[RowComposer]");
        int step0Logs = V13Occurrences(atomCast, "原子引擎[RowComposer]·DA41·step0：");
        int step1Logs = V13Occurrences(atomCast, "原子引擎[RowComposer]·DA41·step1：");
        int doHealLogs = V13Occurrences(atomCast, "doHeal");
        int buffManaLogs = V13Occurrences(atomCast, "LineA.BuffMana");
        int branchQuestLogs = V13Occurrences(atomCast, "生效支=quest");
        bool atomTextOk = rowComposerLogs > 0 && step0Logs > 0 && step1Logs > 0 && doHealLogs > 0 && buffManaLogs > 0 && branchQuestLogs > 0;
        bool noLegacyLog = !V18HasEventText(ctx, evPlay, "战术卡：「");
        bool afterPlayOk = prepOk && playOk && energyOk && handDiscardOk && noUnitAdded && targetOk && othersOk && questOk && otherResOk && rngOk && deckOk && v23DeltaOk && laneDeltaOk && atomTextOk && noLegacyLog;
        L(fx + "_AFTER_PLAY_STATE target[" + target1 + "] ally[" + ally1 + "] enemy[" + enemy1 + "] myWarlord[" + wMy1 + "] foeWarlord[" + wFoe1 + "]");
        L(fx + "_RESULT fixture=" + fx + " scenario=DA41_MARTIAL_SUPERIORITY_HEAL2_FRIENDLY_THEN_QUEST_PLUS1 card=" + cardId + " cardName=" + (def.Name ?? "?") + " cost=" + def.Cost + " targeted=" + def.Targeted + " directSimulatePlay=1 simSlot=" + sTarget
            + " countersBefore[" + S514F4AtomText(c0) + "]"
            + " playCode=" + playCode + " energyBefore=" + e0 + " energyAfter=" + eAfter + " costPaid=" + costPaid + " handCountBefore=" + h0 + " handCountAfter=" + hAfter + " discardBefore=" + d0 + " discardAfter=" + dAfter + " inDiscard=" + inDiscard + " inHand=" + inHand + " tacticOnBoard=" + (FindOnBoard(ctx, me, cardId) != null) + " ownUnitsBefore=" + ownUnitsBefore + " ownUnitsAfter=" + V15UnitCount(ctx, me) + " foeUnitsBefore=" + foeUnitsBefore + " foeUnitsAfter=" + V15UnitCount(ctx, foe)
            + " targetSlot=" + sTarget + " targetCard=ASH68 fixturePrepTargetInjured=true declaredHeal=2 targetMaxHp=" + mhp0 + " targetHpBeforeCast=" + hpInj + " targetHpAfterCast=" + target.Health + " actualHeal=" + actualHeal + " tallyHealDoneDelta=" + tallyDelta + " targetAttackBefore=" + atk0 + " targetAttackAfterCast=" + target.Attack + " targetRangedBefore=" + rng0 + " targetRangedAfterCast=" + target.RangedAttack + " targetArmourAfterCast=" + target.Armor + " targetTempBuffsBefore=" + tmp0 + " targetTempBuffsAfterCast=" + S513TmpN(target) + " targetTraitRecsBefore=" + tr0 + " targetTraitRecsAfterCast=" + V18TraitRecCount(target) + " targetOk=" + targetOk + " othersOk=" + othersOk
            + " questPointsBefore=" + q0 + " questPointsAfter=" + q1 + " questPointsExpected=" + expQ + " questMilestoneBefore=" + qm0 + " questMilestoneAfter=" + qm1 + " questMilestoneExpectedDelta=" + expM + " questStep=" + questStep + " questOk=" + questOk + " faithBefore=" + faith0 + " faithAfter=" + faith1 + " spiritBefore=" + spirit0 + " spiritAfter=" + spirit1 + " untilEotManaBefore=" + ue0 + " untilEotManaAfter=" + ue1 + " maxEnergyBefore=" + maxE0 + " maxEnergyAfter=" + ps.MaxEnergy + " otherResOk=" + otherResOk
            + " v23RunsDelta=" + dRuns + " v23StepsDelta=" + dSteps + " v23HitsDelta=" + dHits + " v23DeclinedDelta=" + dDeclined + " v23DriftDelta=" + dDrift + " v23HealsDelta=" + dHeals + " v23HealActualDelta=" + dHealActual + " v23StatHitsDelta=" + dStat + " v23TraitHitsDelta=" + dTrait
            + " expectedV23Delta=runs1,steps2,hits2,declined0,drift0,heals1,healActual2,statHits0,traitHits0;mana=rows1,applied1,spirit0,faith0,quest1,create0,refill0;otherLanes0"
            + " manaRowsDelta=" + (c1.Core.ManaRows - c0.Core.ManaRows) + " manaAppliedDelta=" + (c1.Core.ManaApplied - c0.Core.ManaApplied) + " manaSpiritDelta=" + (c1.Core.ManaSpirit - c0.Core.ManaSpirit) + " manaFaithDelta=" + (c1.Core.ManaFaith - c0.Core.ManaFaith) + " manaQuestDelta=" + (c1.Core.ManaQuest - c0.Core.ManaQuest) + " manaCreateDelta=" + (c1.Core.ManaCreate - c0.Core.ManaCreate) + " manaRefillDelta=" + (c1.Core.ManaRefill - c0.Core.ManaRefill)
            + " rngBeforeIdx=" + rngIdx0 + " rngAfterIdx=" + rngIdx1 + " rngSame=" + rngSame + " rngOk=" + rngOk + " deckCountBefore=" + deck0 + " deckCountAfter=" + ps.Deck.Count + " deckOk=" + deckOk
            + " rowComposerLogs=" + rowComposerLogs + " step0Logs=" + step0Logs + " step1Logs=" + step1Logs + " doHealLogs=" + doHealLogs + " buffManaLogs=" + buffManaLogs + " branchQuestLogs=" + branchQuestLogs
            + " prepOk=" + prepOk + " playOk=" + playOk + " energyOk=" + energyOk + " handDiscardOk=" + handDiscardOk + " noUnitAdded=" + noUnitAdded + " targetOk=" + targetOk + " othersOk=" + othersOk + " questOk=" + questOk + " otherResOk=" + otherResOk + " rngOk=" + rngOk + " v23DeltaOk=" + v23DeltaOk + " manaDeltaOk=" + manaDeltaOk + " laneDeltaOk=" + laneDeltaOk + " atomTextOk=" + atomTextOk + " noLegacyLog=" + noLegacyLog + " afterPlayOk=" + afterPlayOk + " fullOk=" + afterPlayOk
            + " countersAfterPlay[" + S514F4AtomText(c1) + "] deltaAfterPlay[" + V23AtomDelta(c0.Core.V23, c1.Core.V23) + "] laneDeltaAfterPlay[" + S514F4DeltaText(c0, c1) + "]"
            + " targetSnapBeforeCast[" + target0 + "] targetSnapAfterCast[" + target1 + "] allySnapAfterCast[" + ally1 + "] enemySnapAfterCast[" + enemy1 + "] myWarlordSnapAfterCast[" + wMy1 + "] foeWarlordSnapAfterCast[" + wFoe1 + "]"
            + " atomEventsAfterPlay=[" + atomCast + "]"
            + " NOTE=S514F4_DA41_realVisibleHand_realSimulatePlay_targetOwnSlot6_paid1_20to19_heal2Actual2OnInjuredASH68_6to8_dormantHeal2OfCa60NotReapplied_questPlus1_branchQuest_v23Hits2_heals1_healActual2_manaRows1_quest1");
        L(fx + " atomCountersTextAfter=" + S514F4AtomText(S514F4AtomNow()));
        L(fx + " boardAfter:" + AtomBoardSnap(ctx));
        L(fx + " events:" + EventsSince(ctx, evPlay));
    }

    // ════════════════════════════════════════════════════════════════════════════════════════════════════
    //  ATOM_S514_F4_DA58：Fury of the Unforgiven（可见战术 DA58，费7，targeted=1，DarkAngels）
    //  truth 三行：lg0 ca110 ta30_chosen Destroy（LineA.Destroy）；lg1 ca60 playersAffected10 manaBuff{amount1,friendly1,quest1}（LineA.BuffMana · quest）；lg2 同 lg1。
    //  摆盘：敌方 BL2 选点(slot6)、敌方 SW5 旁观(foe slot5)、己方 BL2 旁观(own slot3)；双方督军。⛔ 不放 DA5（任务点监听者）。
    //  期望：playCode=0；energy 20→13 付7；手牌1→0进弃牌；不落场；己方单位数不变；敌方 −1；chosen 被直接摧毁（IsAlive=false Health=0 Armor 不变、离场、进敌方弃牌、DeadUnits.IsRemnant=false、无 Hurt）；
    //        敌方 SW5、己方 BL2、双方督军逐字不变；QuestPoints 两次独立 +1（逐次阈值）按公式期望；Faith/Spirit/MaxEnergy/UntilEotMana 不变；RNG 不变（未到阈值时）；
    //        v23：runs+1 steps+3 hits+3(Destroy1 + BuffMana applied1 + applied1) declined0 drift0 heals0 healActual0 statHits0 traitHits0；旧计数全0；
    //        LineA.BuffMana 独立：manaRows+2 manaApplied+2 manaQuest+2 其余0；Destroy 独立 rows+1 calls+1 destroyed+1 其余0、lastDeathType30 decidable1 trigger0 actingSource0；其它 lane/新帧全 Δ0。
    // ════════════════════════════════════════════════════════════════════════════════════════════════════
    static IEnumerator RunS514F4Da58(BattleDriver drv)
    {
        string fx = "ATOM_S514_F4_DA58", cardId = "DA58";
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx == null || ctx.IsOver) { E(fx + ": battle over/null ctx before setup"); yield break; }
        var def = FindCard(cardId); var wolfDef = FindCard("SW5"); var legionDef = FindCard("BL2");
        if (def == null || wolfDef == null || legionDef == null) { E(fx + ": CardDatabase 缺真卡 DA58/SW5/BL2 ⇒ 如实中止"); yield break; }
        RaiseEnergy(ctx, me);
        int cleared = V11ClearMinions(ctx);
        string removedIds; int removedHand = V18ClearOwnHand(ctx, me, out removedIds);
        var ps = ctx.Players[me]; var os = ctx.Players[foe];
        var wMy = ps.Warlord; var wFoe = os.Warlord;
        if (wMy == null || wFoe == null) { E(fx + "_NOT_HIT_SETUP: 缺督军"); yield break; }
        int sAlly = BoardSlots.SlotOf(BoardSlots.Left, 0);     // 3：己方 BL2 旁观
        int sEnemyAlly = BoardSlots.SlotOf(BoardSlots.Right, 0); // 5：敌方 SW5 旁观
        int sChosen = BoardSlots.SlotOf(BoardSlots.Right, 1);  // 6：敌方 BL2 被点定摧毁
        var ally = V11InjectEnemyUnit(ctx, me, sAlly, legionDef);
        var other = V11InjectEnemyUnit(ctx, foe, sEnemyAlly, wolfDef);
        var chosen = V11InjectEnemyUnit(ctx, foe, sChosen, legionDef);
        if (ally == null || other == null || chosen == null) { E(fx + "_NOT_HIT_SETUP: 见证注入失败 ally=" + sAlly + " other=" + sEnemyAlly + " chosen=" + sChosen); yield break; }
        int chAtk0 = chosen.Attack, chRng0 = chosen.RangedAttack, chArm0 = chosen.Armor, chHp0 = chosen.Health, chMhp0 = chosen.MaxHealth;
        bool prepOk = cleared >= 0 && ally.IsAlive && other.IsAlive && chosen.IsAlive && wMy.IsAlive && wFoe.IsAlive && ally.OwnerSeat == me && other.OwnerSeat == foe && chosen.OwnerSeat == foe
            && ReferenceEquals(ps.Board[sAlly], ally) && ReferenceEquals(os.Board[sEnemyAlly], other) && ReferenceEquals(os.Board[sChosen], chosen) && !chosen.Has("stun");
        string chosen0 = V23Snap(chosen), other0 = V23Snap(other), ally0 = V23Snap(ally), wMy0 = V23Snap(wMy), wFoe0 = V23Snap(wFoe);
        int ownUnitsBefore = V15UnitCount(ctx, me), foeUnitsBefore = V15UnitCount(ctx, foe);
        int faith0 = ps.Faith, spirit0 = ps.SpiritStones, q0 = ps.QuestPoints, qm0 = ps.QuestMilestone, ue0 = ps.UntilEndOfTurnMana, maxE0 = ps.MaxEnergy, deck0 = ps.Deck.Count;
        int questStep = RuleCore.QuestPointStepFor(ctx); int expM; int expQ = S514F4QuestAfter(q0, questStep, 2, out expM);
        var inst = AddToHand(ctx, me, def); int engineHandIdx = HandIndexOf(ctx, me, inst);
        int e0 = ps.Energy, h0 = ps.Hand.Count, d0 = ps.Discard.Count, foeHand0 = os.Hand.Count, foeDeck0 = os.Deck.Count, rngIdx0 = ctx.RandomNumbersIndex, evPlay = ctx.Events.Count;
        S514F4Atom c0 = S514F4AtomNow();
        L(fx + " def: id=" + def.Id + " name=" + def.Name + " cost=" + def.Cost + " type=" + (def.Type ?? "?") + " isUnit=" + def.IsUnit + " cardType=" + def.CardType + " spellType=" + def.SpellType + " faction=" + (def.Faction ?? "?") + " targeted=" + def.Targeted + " desc=" + (def.Desc ?? ""));
        L(fx + " planReadOnly: " + V23Plan(def));
        L(fx + " setup: clearedMinions=" + cleared + " clearedOwnHand=" + removedHand + " chosenSlot=" + sChosen + " chosenCard=BL2 otherEnemySlot=" + sEnemyAlly + " allySlot=" + sAlly + " prepOk=" + prepOk + " chosenBase atk=" + chAtk0 + " rng=" + chRng0 + " arm=" + chArm0 + " hp=" + chHp0 + "/" + chMhp0 + " energyBeforePlay=" + e0 + " handIndex=" + engineHandIdx + " turn=" + ctx.Turn + " active=" + ctx.Active);
        L(fx + " baselineSnaps: chosen[" + chosen0 + "] otherEnemy[" + other0 + "] ally[" + ally0 + "] myWarlord[" + wMy0 + "] foeWarlord[" + wFoe0 + "] resourcesBefore faith=" + faith0 + " spirit=" + spirit0 + " quest=" + q0 + " questMilestone=" + qm0 + " questStep=" + questStep + " untilEotMana=" + ue0 + " maxEnergy=" + maxE0);
        if (engineHandIdx < 0) { E(fx + "_NOT_HIT_NO_ENGINE_HAND_INDEX: AddToHand(DA58) 后 Hand.IndexOf(inst)<0"); yield break; }
        L(fx + " play: card=" + cardId + " handIdx=" + engineHandIdx + " energy=" + e0 + " targetSlot=" + sChosen + " mode=drv.SimulatePlay countersBefore[" + S514F4AtomText(c0) + "]");
        int playCode = drv.SimulatePlay(engineHandIdx, sChosen);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        S514F4Atom c1 = S514F4AtomNow();
        int eAfter = ps.Energy, hAfter = ps.Hand.Count, dAfter = ps.Discard.Count, rngIdx1 = ctx.RandomNumbersIndex;
        bool inHand = Gof72UiInHand(ctx, me, inst), inDiscard = Gof72UiInDiscard(ctx, me, inst);
        int costPaid = e0 - eAfter;
        bool playOk = playCode == RuleCodes.OK;
        bool energyOk = e0 == 20 && costPaid == def.Cost && costPaid == 7 && eAfter == 13 && ps.MaxEnergy == maxE0;
        bool handDiscardOk = h0 == 1 && hAfter == 0 && dAfter == d0 + 1 && !inHand && inDiscard;
        bool ownUnitsOk = V15UnitCount(ctx, me) == ownUnitsBefore && FindOnBoard(ctx, me, cardId) == null;
        bool foeUnitsOk = V15UnitCount(ctx, foe) == foeUnitsBefore - 1;
        bool chosenOnBoard = S514F4BoardHas(ctx, foe, chosen);
        bool chosenInDiscard = S514F4HasInst(os.Discard, chosen.Instance);
        bool chosenDeadMark = S514F4DeadMark(ctx, chosen, false);
        bool destroyedOk = !chosen.IsAlive && chosen.Health == 0 && chosen.Armor == chArm0 && chosen.Attack == chAtk0 && chosen.RangedAttack == chRng0 && chosen.MaxHealth == chMhp0 && !chosenOnBoard && chosenInDiscard && chosenDeadMark;
        string chosen1 = V23Snap(chosen), other1 = V23Snap(other), ally1 = V23Snap(ally), wMy1 = V23Snap(wMy), wFoe1 = V23Snap(wFoe);
        bool othersOk = String.Equals(other1, other0, StringComparison.Ordinal) && String.Equals(ally1, ally0, StringComparison.Ordinal) && String.Equals(wMy1, wMy0, StringComparison.Ordinal) && String.Equals(wFoe1, wFoe0, StringComparison.Ordinal)
            && !other.Has("stun") && !ally.Has("stun") && !wMy.Has("stun") && !wFoe.Has("stun") && os.Hand.Count == foeHand0 && os.Deck.Count == foeDeck0;
        int q1 = ps.QuestPoints, qm1 = ps.QuestMilestone, faith1 = ps.Faith, spirit1 = ps.SpiritStones, ue1 = ps.UntilEndOfTurnMana;
        bool questOk = q1 == expQ && (qm1 - qm0) == expM;
        bool otherResOk = faith1 == faith0 && spirit1 == spirit0 && ue1 == ue0 && ps.MaxEnergy == maxE0;
        bool rngSame = rngIdx1 == rngIdx0;
        bool rngOk = rngSame || expM > 0;
        bool deckOk = expM > 0 || ps.Deck.Count == deck0;
        int dRuns = c1.Core.V23.Runs - c0.Core.V23.Runs, dSteps = c1.Core.V23.Steps - c0.Core.V23.Steps, dHits = c1.Core.V23.Hits - c0.Core.V23.Hits, dDeclined = c1.Core.V23.Declined - c0.Core.V23.Declined, dDrift = c1.Core.V23.Drift - c0.Core.V23.Drift;
        int dHeals = c1.Core.V23.Heals - c0.Core.V23.Heals, dHealActual = c1.Core.V23.HealActual - c0.Core.V23.HealActual, dStat = c1.Core.V23.StatHits - c0.Core.V23.StatHits, dTrait = c1.Core.V23.TraitHits - c0.Core.V23.TraitHits;
        bool v23DeltaOk = V23AtomDeltaOk(c0.Core.V23, c1.Core.V23, 1, 3, 3, 0, 0, 0, 0, 0);
        bool manaDeltaOk = S514F4ManaDeltaIs(c0.Core, c1.Core, 2, 2, 0, 0, 2, 0, 0);
        bool destroyDeltaOk = S514F4DestroyDeltaIs(c0, c1, 1, 1, 1, 0, 0, 0, 0);
        int lastDt = RuleCore.StructuredAtomDestroyLastDeathTypeForTest, lastDec = RuleCore.StructuredAtomDestroyLastDeathDecidableForTest, lastTrig = RuleCore.StructuredAtomDestroyLastTriggerForTest, lastSrc = RuleCore.StructuredAtomDestroyLastActingSourceForTest;
        bool destroyLastOk = lastDt == 30 && lastDec == 1 && lastTrig == 0 && lastSrc == 0;
        bool laneDeltaOk = manaDeltaOk && destroyDeltaOk && destroyLastOk && S514F4NonManaLanesZero(c0.Core, c1.Core) && S514F4OtherFramesZero(c0, c1);
        string atomCast = AtomEngineEvents(ctx, evPlay);
        int rowComposerLogs = V13Occurrences(atomCast, "原子引擎[RowComposer]");
        int step0Logs = V13Occurrences(atomCast, "原子引擎[RowComposer]·DA58·step0：");
        int step1Logs = V13Occurrences(atomCast, "原子引擎[RowComposer]·DA58·step1：");
        int step2Logs = V13Occurrences(atomCast, "原子引擎[RowComposer]·DA58·step2：");
        int destroyLogs = V13Occurrences(atomCast, "LineA.Destroy");
        int destroyPrimLogs = V13Occurrences(atomCast, "CtlDestroyOne");
        int buffManaLogs = V13Occurrences(atomCast, "LineA.BuffMana");
        int branchQuestLogs = V13Occurrences(atomCast, "生效支=quest");
        bool atomTextOk = rowComposerLogs > 0 && step0Logs > 0 && step1Logs > 0 && step2Logs > 0 && destroyLogs > 0 && destroyPrimLogs > 0 && buffManaLogs >= 2 && branchQuestLogs >= 2;
        bool noLegacyLog = !V18HasEventText(ctx, evPlay, "战术卡：「");
        bool afterPlayOk = prepOk && playOk && energyOk && handDiscardOk && ownUnitsOk && foeUnitsOk && destroyedOk && othersOk && questOk && otherResOk && rngOk && deckOk && v23DeltaOk && laneDeltaOk && atomTextOk && noLegacyLog;
        L(fx + "_AFTER_PLAY_STATE chosen[" + chosen1 + "] otherEnemy[" + other1 + "] ally[" + ally1 + "] myWarlord[" + wMy1 + "] foeWarlord[" + wFoe1 + "]");
        L(fx + "_RESULT fixture=" + fx + " scenario=DA58_FURY_OF_THE_UNFORGIVEN_DESTROY_CHOSEN_THEN_QUEST_PLUS2 card=" + cardId + " cardName=" + (def.Name ?? "?") + " cost=" + def.Cost + " targeted=" + def.Targeted + " directSimulatePlay=1 simSlot=" + sChosen
            + " countersBefore[" + S514F4AtomText(c0) + "]"
            + " playCode=" + playCode + " energyBefore=" + e0 + " energyAfter=" + eAfter + " costPaid=" + costPaid + " handCountBefore=" + h0 + " handCountAfter=" + hAfter + " discardBefore=" + d0 + " discardAfter=" + dAfter + " inDiscard=" + inDiscard + " inHand=" + inHand + " tacticOnBoard=" + (FindOnBoard(ctx, me, cardId) != null) + " ownUnitsBefore=" + ownUnitsBefore + " ownUnitsAfter=" + V15UnitCount(ctx, me) + " foeUnitsBefore=" + foeUnitsBefore + " foeUnitsAfter=" + V15UnitCount(ctx, foe)
            + " chosenSlot=" + sChosen + " chosenCard=BL2 chosenHpBefore=" + chHp0 + "/" + chMhp0 + " chosenAttackBefore=" + chAtk0 + " chosenRangedBefore=" + chRng0 + " chosenArmourBefore=" + chArm0 + " chosenAliveAfter=" + chosen.IsAlive + " chosenHealthAfter=" + chosen.Health + " chosenArmourAfter=" + chosen.Armor + " chosenAttackAfterDestroy=" + chosen.Attack + " chosenMaxHpAfterDestroy=" + chosen.MaxHealth + " chosenOnBoardAfter=" + chosenOnBoard + " chosenInDiscard=" + chosenInDiscard + " chosenDeadMarkRemnantFalse=" + chosenDeadMark + " destroyedOk=" + destroyedOk
            + " otherEnemySlot=" + sEnemyAlly + " otherEnemyCard=SW5 otherEnemyUntouched=" + String.Equals(other1, other0, StringComparison.Ordinal) + " allySlot=" + sAlly + " allyCard=BL2 allyUntouched=" + String.Equals(ally1, ally0, StringComparison.Ordinal) + " othersOk=" + othersOk
            + " questPointsBefore=" + q0 + " questPointsAfter=" + q1 + " questPointsExpected=" + expQ + " questMilestoneBefore=" + qm0 + " questMilestoneAfter=" + qm1 + " questMilestoneExpectedDelta=" + expM + " questStep=" + questStep + " questOk=" + questOk + " faithBefore=" + faith0 + " faithAfter=" + faith1 + " spiritBefore=" + spirit0 + " spiritAfter=" + spirit1 + " untilEotManaBefore=" + ue0 + " untilEotManaAfter=" + ue1 + " maxEnergyBefore=" + maxE0 + " maxEnergyAfter=" + ps.MaxEnergy + " otherResOk=" + otherResOk
            + " v23RunsDelta=" + dRuns + " v23StepsDelta=" + dSteps + " v23HitsDelta=" + dHits + " v23DeclinedDelta=" + dDeclined + " v23DriftDelta=" + dDrift + " v23HealsDelta=" + dHeals + " v23HealActualDelta=" + dHealActual + " v23StatHitsDelta=" + dStat + " v23TraitHitsDelta=" + dTrait
            + " expectedV23Delta=runs1,steps3,hits3,declined0,drift0,heals0,healActual0,statHits0,traitHits0;mana=rows2,applied2,spirit0,faith0,quest2,create0,refill0;destroy=rows1,calls1,destroyed1,others0,lastDeathType30,decidable1,trigger0,actingSource0;otherLanes0"
            + " manaRowsDelta=" + (c1.Core.ManaRows - c0.Core.ManaRows) + " manaAppliedDelta=" + (c1.Core.ManaApplied - c0.Core.ManaApplied) + " manaSpiritDelta=" + (c1.Core.ManaSpirit - c0.Core.ManaSpirit) + " manaFaithDelta=" + (c1.Core.ManaFaith - c0.Core.ManaFaith) + " manaQuestDelta=" + (c1.Core.ManaQuest - c0.Core.ManaQuest) + " manaCreateDelta=" + (c1.Core.ManaCreate - c0.Core.ManaCreate) + " manaRefillDelta=" + (c1.Core.ManaRefill - c0.Core.ManaRefill)
            + " destroyRowsDelta=" + (c1.DRows - c0.DRows) + " destroyCallsDelta=" + (c1.DCalls - c0.DCalls) + " destroyedDelta=" + (c1.DDestroyed - c0.DDestroyed) + " destroySkippedDeadDelta=" + (c1.DDead - c0.DDead) + " destroySkippedInvulnerableDelta=" + (c1.DInvuln - c0.DInvuln) + " destroyedRemnantDelta=" + (c1.DRemnant - c0.DRemnant) + " destroySkippedOtherDelta=" + (c1.DOther - c0.DOther) + " destroyLastDeathType=" + lastDt + " destroyLastDecidable=" + lastDec + " destroyLastTrigger=" + lastTrig + " destroyLastActingSource=" + lastSrc
            + " rngBeforeIdx=" + rngIdx0 + " rngAfterIdx=" + rngIdx1 + " rngSame=" + rngSame + " rngOk=" + rngOk + " deckCountBefore=" + deck0 + " deckCountAfter=" + ps.Deck.Count + " deckOk=" + deckOk
            + " rowComposerLogs=" + rowComposerLogs + " step0Logs=" + step0Logs + " step1Logs=" + step1Logs + " step2Logs=" + step2Logs + " destroyLogs=" + destroyLogs + " destroyPrimLogs=" + destroyPrimLogs + " buffManaLogs=" + buffManaLogs + " branchQuestLogs=" + branchQuestLogs
            + " prepOk=" + prepOk + " playOk=" + playOk + " energyOk=" + energyOk + " handDiscardOk=" + handDiscardOk + " ownUnitsOk=" + ownUnitsOk + " foeUnitsOk=" + foeUnitsOk + " destroyedOk=" + destroyedOk + " othersOk=" + othersOk + " questOk=" + questOk + " otherResOk=" + otherResOk + " rngOk=" + rngOk + " v23DeltaOk=" + v23DeltaOk + " manaDeltaOk=" + manaDeltaOk + " destroyDeltaOk=" + destroyDeltaOk + " destroyLastOk=" + destroyLastOk + " laneDeltaOk=" + laneDeltaOk + " atomTextOk=" + atomTextOk + " noLegacyLog=" + noLegacyLog + " afterPlayOk=" + afterPlayOk + " fullOk=" + afterPlayOk
            + " countersAfterPlay[" + S514F4AtomText(c1) + "] deltaAfterPlay[" + V23AtomDelta(c0.Core.V23, c1.Core.V23) + "] laneDeltaAfterPlay[" + S514F4DeltaText(c0, c1) + "]"
            + " chosenSnapAfterCast[" + chosen1 + "] otherEnemySnapAfterCast[" + other1 + "] allySnapAfterCast[" + ally1 + "] myWarlordSnapAfterCast[" + wMy1 + "] foeWarlordSnapAfterCast[" + wFoe1 + "]"
            + " atomEventsAfterPlay=[" + atomCast + "]"
            + " NOTE=S514F4_DA58_realVisibleHand_realSimulatePlay_targetEnemySlot6_paid7_20to13_destroyChosenBL2_directNoHurt_deadToEnemyDiscard_then_twoBuffManaRowsQuestPlus2_branchQuest_v23Runs1_steps3_hits3_manaRows2_quest2_destroyDestroyed1");
        L(fx + " atomCountersTextAfter=" + S514F4AtomText(S514F4AtomNow()));
        L(fx + " boardAfter:" + AtomBoardSnap(ctx));
        L(fx + " events:" + EventsSince(ctx, evPlay));
    }

    // ════════════════════════════════════════════════════════════════════════════════════════════════════
    //  ATOM_S514_F4_DA59：Grim Effigy（防御卡 DA59，运行期 type=defence cardType=20 spellType=210，费0，targeted=0，DarkAngels）
    //  truth 两行均为 ca60 playersAffected10 targetCriteria ta20 manaBuff{amount1,friendly1,quest1}；同行 damage{2,2,Normal,vo0} 与 handBuff{bt2 cost-1 EOT ta50 友方随从+法术 limitedUses1} 是 ca60 原版不读的休眠残键（只入闸/投影，⛔不施加、不二次结算）。
    //  入口：drv.SimulatePlay(idx, -1)（非单位→PlayTactic；SOR60 已实证防御卡走同一路）。摆盘：己方 BL2(slot3)、敌方 SW5(foe slot6) + 双方督军，仅作「休眠伤害2未施加」见证。
    //  期望：playCode=0；energy 20→20 付0（不上涨：生效支=quest 不走 create/refill 普通法力）；手牌1→0进弃牌；不落场/不新增单位；盘面所有单位 V23Snap 逐字不变（无 2 点休眠伤害、无减费手牌效果、无新关键词/治疗/召唤）；RNG 不变（未到阈值时）；
    //        QuestPoints 两次独立 +1 按公式期望；Faith/Spirit/MaxEnergy/UntilEndOfMana 不变；
    //        v23：runs+1 steps+2 hits+2(applied1+1) declined0 drift0 heals0 healActual0 statHits0 traitHits0；旧 v21/v20 全0；
    //        LineA.BuffMana 独立：manaRows+2 manaApplied+2 manaQuest+2 其余0；SummonVariant/Frames/旧 Scb·Dh·Pilot/Destroy/其它新帧全 Δ0；日志 RowComposer step0/step1 buffMana(生效支=quest，同行休眠残键 damage=2)。
    // ════════════════════════════════════════════════════════════════════════════════════════════════════
    static IEnumerator RunS514F4Da59(BattleDriver drv)
    {
        string fx = "ATOM_S514_F4_DA59", cardId = "DA59";
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx == null || ctx.IsOver) { E(fx + ": battle over/null ctx before setup"); yield break; }
        var def = FindCard(cardId); var legionDef = FindCard("BL2"); var wolfDef = FindCard("SW5");
        if (def == null || legionDef == null || wolfDef == null) { E(fx + ": CardDatabase 缺真卡 DA59/BL2/SW5 ⇒ 如实中止"); yield break; }
        RaiseEnergy(ctx, me);
        int cleared = V11ClearMinions(ctx);
        string removedIds; int removedHand = V18ClearOwnHand(ctx, me, out removedIds);
        var ps = ctx.Players[me]; var os = ctx.Players[foe];
        var wMy = ps.Warlord; var wFoe = os.Warlord;
        if (wMy == null || wFoe == null) { E(fx + "_NOT_HIT_SETUP: 缺督军"); yield break; }
        int sOwn = BoardSlots.SlotOf(BoardSlots.Left, 0);       // 3：己方 BL2 旁观
        int sEnemy = BoardSlots.SlotOf(BoardSlots.Right, 1);    // 6：敌方 SW5 旁观
        var ownMinion = V11InjectEnemyUnit(ctx, me, sOwn, legionDef);
        var enemyMinion = V11InjectEnemyUnit(ctx, foe, sEnemy, wolfDef);
        if (ownMinion == null || enemyMinion == null) { E(fx + "_NOT_HIT_SETUP: 见证注入失败 own=" + sOwn + " enemy=" + sEnemy); yield break; }
        bool prepOk = cleared >= 0 && ownMinion.IsAlive && enemyMinion.IsAlive && wMy.IsAlive && wFoe.IsAlive && ownMinion.OwnerSeat == me && enemyMinion.OwnerSeat == foe
            && ReferenceEquals(ps.Board[sOwn], ownMinion) && ReferenceEquals(os.Board[sEnemy], enemyMinion) && def.Cost == 0 && def.Targeted == 0;
        string wMy0 = V23Snap(wMy), wFoe0 = V23Snap(wFoe), own0 = V23Snap(ownMinion), enemy0 = V23Snap(enemyMinion);
        int ownUnitsBefore = V15UnitCount(ctx, me), foeUnitsBefore = V15UnitCount(ctx, foe);
        int faith0 = ps.Faith, spirit0 = ps.SpiritStones, q0 = ps.QuestPoints, qm0 = ps.QuestMilestone, ue0 = ps.UntilEndOfTurnMana, maxE0 = ps.MaxEnergy, deck0 = ps.Deck.Count;
        int questStep = RuleCore.QuestPointStepFor(ctx); int expM; int expQ = S514F4QuestAfter(q0, questStep, 2, out expM);
        var inst = AddToHand(ctx, me, def); int engineHandIdx = HandIndexOf(ctx, me, inst);
        int e0 = ps.Energy, h0 = ps.Hand.Count, d0 = ps.Discard.Count, rngIdx0 = ctx.RandomNumbersIndex, evPlay = ctx.Events.Count;
        S514F4Atom c0 = S514F4AtomNow();
        L(fx + " def: id=" + def.Id + " name=" + def.Name + " cost=" + def.Cost + " type=" + (def.Type ?? "?") + " isUnit=" + def.IsUnit + " cardType=" + def.CardType + " spellType=" + def.SpellType + " subtype=" + (def.Subtype ?? "null") + " faction=" + (def.Faction ?? "?") + " targeted=" + def.Targeted + " desc=" + (def.Desc ?? ""));
        L(fx + " planReadOnly: " + V23Plan(def));
        L(fx + " setup: clearedMinions=" + cleared + " clearedOwnHand=" + removedHand + " ownWitnessSlot=" + sOwn + " ownWitness=BL2 enemyWitnessSlot=" + sEnemy + " enemyWitness=SW5 prepOk=" + prepOk + " energyBeforePlay=" + e0 + " handIndex=" + engineHandIdx + " handCount=" + h0 + " turn=" + ctx.Turn + " active=" + ctx.Active);
        L(fx + " baselineSnaps: ownMinion[" + own0 + "] enemyMinion[" + enemy0 + "] myWarlord[" + wMy0 + "] foeWarlord[" + wFoe0 + "] resourcesBefore faith=" + faith0 + " spirit=" + spirit0 + " quest=" + q0 + " questMilestone=" + qm0 + " questStep=" + questStep + " untilEotMana=" + ue0 + " maxEnergy=" + maxE0);
        if (engineHandIdx < 0) { E(fx + "_NOT_HIT_NO_ENGINE_HAND_INDEX: AddToHand(DA59) 后 Hand.IndexOf(inst)<0"); yield break; }
        L(fx + " play: card=" + cardId + " handIdx=" + engineHandIdx + " energy=" + e0 + " targetSlot=-1 mode=drv.SimulatePlay(defenceCard) countersBefore[" + S514F4AtomText(c0) + "]");
        int playCode = drv.SimulatePlay(engineHandIdx, -1);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        S514F4Atom c1 = S514F4AtomNow();
        int eAfter = ps.Energy, hAfter = ps.Hand.Count, dAfter = ps.Discard.Count, rngIdx1 = ctx.RandomNumbersIndex;
        bool inHand = Gof72UiInHand(ctx, me, inst), inDiscard = Gof72UiInDiscard(ctx, me, inst);
        int costPaid = e0 - eAfter;
        bool playOk = playCode == RuleCodes.OK;
        bool energyOk = e0 == 20 && costPaid == def.Cost && costPaid == 0 && eAfter == 20 && ps.MaxEnergy == maxE0;
        bool handDiscardOk = h0 == 1 && hAfter == 0 && dAfter == d0 + 1 && !inHand && inDiscard;
        bool noUnitAdded = V15UnitCount(ctx, me) == ownUnitsBefore && V15UnitCount(ctx, foe) == foeUnitsBefore && FindOnBoard(ctx, me, cardId) == null;
        string wMy1 = V23Snap(wMy), wFoe1 = V23Snap(wFoe), own1 = V23Snap(ownMinion), enemy1 = V23Snap(enemyMinion);
        bool ownUntouched = String.Equals(own1, own0, StringComparison.Ordinal), enemyUntouched = String.Equals(enemy1, enemy0, StringComparison.Ordinal), myWarlordUntouched = String.Equals(wMy1, wMy0, StringComparison.Ordinal), foeWarlordUntouched = String.Equals(wFoe1, wFoe0, StringComparison.Ordinal);
        bool boardUntouched = ownUntouched && enemyUntouched && myWarlordUntouched && foeWarlordUntouched && ownMinion.IsAlive && enemyMinion.IsAlive && ReferenceEquals(ps.Board[sOwn], ownMinion) && ReferenceEquals(os.Board[sEnemy], enemyMinion) && !ownMinion.Has("stun") && !enemyMinion.Has("stun");
        int q1 = ps.QuestPoints, qm1 = ps.QuestMilestone, faith1 = ps.Faith, spirit1 = ps.SpiritStones, ue1 = ps.UntilEndOfTurnMana;
        bool questOk = q1 == expQ && (qm1 - qm0) == expM;
        bool otherResOk = faith1 == faith0 && spirit1 == spirit0 && ue1 == ue0 && ps.MaxEnergy == maxE0;
        bool rngSame = rngIdx1 == rngIdx0;
        bool rngOk = rngSame || expM > 0;
        bool deckOk = expM > 0 || ps.Deck.Count == deck0;
        int dRuns = c1.Core.V23.Runs - c0.Core.V23.Runs, dSteps = c1.Core.V23.Steps - c0.Core.V23.Steps, dHits = c1.Core.V23.Hits - c0.Core.V23.Hits, dDeclined = c1.Core.V23.Declined - c0.Core.V23.Declined, dDrift = c1.Core.V23.Drift - c0.Core.V23.Drift;
        int dHeals = c1.Core.V23.Heals - c0.Core.V23.Heals, dHealActual = c1.Core.V23.HealActual - c0.Core.V23.HealActual, dStat = c1.Core.V23.StatHits - c0.Core.V23.StatHits, dTrait = c1.Core.V23.TraitHits - c0.Core.V23.TraitHits;
        bool v23DeltaOk = V23AtomDeltaOk(c0.Core.V23, c1.Core.V23, 1, 2, 2, 0, 0, 0, 0, 0);
        bool manaDeltaOk = S514F4ManaDeltaIs(c0.Core, c1.Core, 2, 2, 0, 0, 2, 0, 0);
        bool laneDeltaOk = manaDeltaOk && S514F4NonManaLanesZero(c0.Core, c1.Core) && S514F4DestroyDeltaIs(c0, c1, 0, 0, 0, 0, 0, 0, 0) && S514F4OtherFramesZero(c0, c1);
        string atomCast = AtomEngineEvents(ctx, evPlay);
        int rowComposerLogs = V13Occurrences(atomCast, "原子引擎[RowComposer]");
        int step0Logs = V13Occurrences(atomCast, "原子引擎[RowComposer]·DA59·step0：");
        int step1Logs = V13Occurrences(atomCast, "原子引擎[RowComposer]·DA59·step1：");
        int buffManaLogs = V13Occurrences(atomCast, "LineA.BuffMana");
        int branchQuestLogs = V13Occurrences(atomCast, "生效支=quest");
        int dormantDamage2Logs = V13Occurrences(atomCast, "休眠残键 damage=2");
        bool atomTextOk = rowComposerLogs > 0 && step0Logs > 0 && step1Logs > 0 && buffManaLogs >= 2 && branchQuestLogs >= 2 && dormantDamage2Logs >= 2;
        bool noLegacyLog = !V18HasEventText(ctx, evPlay, "战术卡：「");
        bool afterPlayOk = prepOk && playOk && energyOk && handDiscardOk && noUnitAdded && boardUntouched && questOk && otherResOk && rngOk && deckOk && v23DeltaOk && laneDeltaOk && atomTextOk && noLegacyLog;
        L(fx + "_AFTER_PLAY_STATE ownMinion[" + own1 + "] enemyMinion[" + enemy1 + "] myWarlord[" + wMy1 + "] foeWarlord[" + wFoe1 + "]");
        L(fx + "_RESULT fixture=" + fx + " scenario=DA59_GRIM_EFFIGY_DEFENCE_CARD_QUEST_PLUS2_DORMANT_DAMAGE_AND_HANDBUFF_NOT_APPLIED card=" + cardId + " cardName=" + (def.Name ?? "?") + " cost=" + def.Cost + " targeted=" + def.Targeted + " runtimeType=" + (def.Type ?? "?") + " spellType=" + def.SpellType + " directSimulatePlay=1 simSlot=-1"
            + " countersBefore[" + S514F4AtomText(c0) + "]"
            + " playCode=" + playCode + " energyBefore=" + e0 + " energyAfter=" + eAfter + " costPaid=" + costPaid + " maxEnergyAfter=" + ps.MaxEnergy + " handCountBefore=" + h0 + " handCountAfter=" + hAfter + " discardBefore=" + d0 + " discardAfter=" + dAfter + " inDiscard=" + inDiscard + " inHand=" + inHand + " tacticOnBoard=" + (FindOnBoard(ctx, me, cardId) != null) + " ownUnitsBefore=" + ownUnitsBefore + " ownUnitsAfter=" + V15UnitCount(ctx, me) + " foeUnitsBefore=" + foeUnitsBefore + " foeUnitsAfter=" + V15UnitCount(ctx, foe)
            + " ownWitnessSlot=" + sOwn + " ownWitnessCard=BL2 ownWitnessUntouched=" + ownUntouched + " ownWitnessHpAfter=" + ownMinion.Health + "/" + ownMinion.MaxHealth + " enemyWitnessSlot=" + sEnemy + " enemyWitnessCard=SW5 enemyWitnessUntouched=" + enemyUntouched + " enemyWitnessHpAfter=" + enemyMinion.Health + "/" + enemyMinion.MaxHealth + " myWarlordUntouched=" + myWarlordUntouched + " foeWarlordUntouched=" + foeWarlordUntouched + " boardUntouched=" + boardUntouched + " boardVerbatimUnchanged=" + boardUntouched
            + " questPointsBefore=" + q0 + " questPointsAfter=" + q1 + " questPointsExpected=" + expQ + " questMilestoneBefore=" + qm0 + " questMilestoneAfter=" + qm1 + " questMilestoneExpectedDelta=" + expM + " questStep=" + questStep + " questOk=" + questOk + " faithBefore=" + faith0 + " faithAfter=" + faith1 + " spiritBefore=" + spirit0 + " spiritAfter=" + spirit1 + " untilEotManaBefore=" + ue0 + " untilEotManaAfter=" + ue1 + " maxEnergyBefore=" + maxE0 + " maxEnergyAfter=" + ps.MaxEnergy + " otherResOk=" + otherResOk
            + " v23RunsDelta=" + dRuns + " v23StepsDelta=" + dSteps + " v23HitsDelta=" + dHits + " v23DeclinedDelta=" + dDeclined + " v23DriftDelta=" + dDrift + " v23HealsDelta=" + dHeals + " v23HealActualDelta=" + dHealActual + " v23StatHitsDelta=" + dStat + " v23TraitHitsDelta=" + dTrait
            + " expectedV23Delta=runs1,steps2,hits2,declined0,drift0,heals0,healActual0,statHits0,traitHits0;mana=rows2,applied2,spirit0,faith0,quest2,create0,refill0;otherLanes0"
            + " manaRowsDelta=" + (c1.Core.ManaRows - c0.Core.ManaRows) + " manaAppliedDelta=" + (c1.Core.ManaApplied - c0.Core.ManaApplied) + " manaSpiritDelta=" + (c1.Core.ManaSpirit - c0.Core.ManaSpirit) + " manaFaithDelta=" + (c1.Core.ManaFaith - c0.Core.ManaFaith) + " manaQuestDelta=" + (c1.Core.ManaQuest - c0.Core.ManaQuest) + " manaCreateDelta=" + (c1.Core.ManaCreate - c0.Core.ManaCreate) + " manaRefillDelta=" + (c1.Core.ManaRefill - c0.Core.ManaRefill) + " manaEffectiveBranch=quest"
            + " rngBeforeIdx=" + rngIdx0 + " rngAfterIdx=" + rngIdx1 + " rngSame=" + rngSame + " rngOk=" + rngOk + " deckCountBefore=" + deck0 + " deckCountAfter=" + ps.Deck.Count + " deckOk=" + deckOk
            + " rowComposerLogs=" + rowComposerLogs + " step0Logs=" + step0Logs + " step1Logs=" + step1Logs + " buffManaLogs=" + buffManaLogs + " branchQuestLogs=" + branchQuestLogs + " dormantDamage2Logs=" + dormantDamage2Logs
            + " prepOk=" + prepOk + " playOk=" + playOk + " energyOk=" + energyOk + " handDiscardOk=" + handDiscardOk + " noUnitAdded=" + noUnitAdded + " boardUntouched=" + boardUntouched + " questOk=" + questOk + " otherResOk=" + otherResOk + " rngOk=" + rngOk + " v23DeltaOk=" + v23DeltaOk + " manaDeltaOk=" + manaDeltaOk + " laneDeltaOk=" + laneDeltaOk + " atomTextOk=" + atomTextOk + " noLegacyLog=" + noLegacyLog + " afterPlayOk=" + afterPlayOk + " fullOk=" + afterPlayOk
            + " countersAfterPlay[" + S514F4AtomText(c1) + "] deltaAfterPlay[" + V23AtomDelta(c0.Core.V23, c1.Core.V23) + "] laneDeltaAfterPlay[" + S514F4DeltaText(c0, c1) + "]"
            + " ownMinionSnapAfterCast[" + own1 + "] enemyMinionSnapAfterCast[" + enemy1 + "] myWarlordSnapAfterCast[" + wMy1 + "] foeWarlordSnapAfterCast[" + wFoe1 + "]"
            + " atomEventsAfterPlay=[" + atomCast + "]"
            + " NOTE=S514F4_DA59_realDefenceHand_realSimulatePlay_idx-1_paidCost0_20to20_twoBuffManaRowsQuestPlus2_branchQuest_energyNotRaised_dormantDamage2NotApplied_dormantHandBuffNotApplied_boardVerbatimUnchanged_v23Runs1_steps2_hits2_manaRows2_quest2");
        L(fx + " atomCountersTextAfter=" + S514F4AtomText(S514F4AtomNow()));
        L(fx + " boardAfter:" + AtomBoardSnap(ctx));
        L(fx + " events:" + EventsSince(ctx, evPlay));
    }

    // ════════════════════════════════════════════════════════════════════════════════════════════════════
    //  ATOM_S514_F4_SOR46：Furious Reprisal（可见战术 SOR46，费2，targeted=1，Sororitas）—— 主场景：点定「已受伤」的友方 BL2
    //  truth 两行：lg0 ca30 bt3 trait460 flank 永久（ta30_chosen）；lg1 ca30 bt3 trait350 blast traitValue3 untilEndOfTurn=1（ta90 friendlyUnits1 includeMinions1 conditionsFilter=40 damaged；原版「If it is damaged」条件目标形）。
    //  摆盘：己方 BL2 在 slot6；夹具把其 Health 设为 MaxHealth−1=1（damaged 预备，2 血少 1）；己方 SW5 旁观 slot5；敌方 SW5 foe slot6；双方督军。
    //  期望（AFTER_PLAY）：playCode=0；energy 20→18 付2；手牌1→0进弃牌；不落场/单位数不变；目标存活 Health=1/2（未受伤/未治疗）、Attack3/Ranged3/Armour0 不变；
    //        row0：flank KwValue 0→1 Has=true、TraitRec 永久 timingBits0（V21RecOkT flank,1,0）；row1：blast KwValue 0→3 Has=true、TraitRec 限时 timingBits1（V21RecCountT blast,1 ==1）、
    //        TempBuff 恰 +1 且 V23HasTemp(IsKeyword=true,"blast",value=3,owner=me,UntilMyNextTurn=false,TraitRec有,Src含"B476|SOR46")；TraitRec 总 +2；旁观/敌/督军逐字不变；RNG 不变；
    //        v23：runs+1 steps+2 hits+2 declined0 drift0 heals0 healActual0 statHits0 traitHits+2；旧计数/其它 lane/新帧全 Δ0；
    //  期望（AFTER_ENDTURN，生产 RuleCore.EndTurn+Pump 同步读）：active=foe；blast 到期（Has=false KwValue0 timingBits1 记录0 TempBuff 无）；flank 永久仍在（KwValue1 永久记录仍在）；TraitRec 只剩 flank 1 条、TempBuffs 回 0；
    //        四属性保持（Attack3/Ranged3/Armour0/Health1/Max2）；v23 与所有独立 lane 冻结不再增。
    // ════════════════════════════════════════════════════════════════════════════════════════════════════
    static IEnumerator RunS514F4Sor46(BattleDriver drv)
    {
        string fx = "ATOM_S514_F4_SOR46", cardId = "SOR46";
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx == null || ctx.IsOver) { E(fx + ": battle over/null ctx before setup"); yield break; }
        var def = FindCard(cardId); var targetDef = FindCard("BL2"); var wolfDef = FindCard("SW5");
        if (def == null || targetDef == null || wolfDef == null) { E(fx + ": CardDatabase 缺真卡 SOR46/BL2/SW5 ⇒ 如实中止"); yield break; }
        RaiseEnergy(ctx, me);
        int cleared = V11ClearMinions(ctx);
        string removedIds; int removedHand = V18ClearOwnHand(ctx, me, out removedIds);
        var ps = ctx.Players[me]; var os = ctx.Players[foe];
        var wMy = ps.Warlord; var wFoe = os.Warlord;
        if (wMy == null || wFoe == null) { E(fx + "_NOT_HIT_SETUP: 缺督军"); yield break; }
        int sTarget = BoardSlots.SlotOf(BoardSlots.Right, 1);   // 6：己方 BL2 目标（受损）
        int sBystander = BoardSlots.SlotOf(BoardSlots.Right, 0); // 5：己方 SW5 旁观（健康）
        int sEnemy = BoardSlots.SlotOf(BoardSlots.Right, 1);    // 6：敌方 SW5 见证（另一侧同格号）
        var target = V11InjectEnemyUnit(ctx, me, sTarget, targetDef);
        var bystander = V11InjectEnemyUnit(ctx, me, sBystander, wolfDef);
        var enemy = V11InjectEnemyUnit(ctx, foe, sEnemy, wolfDef);
        if (target == null || bystander == null || enemy == null) { E(fx + "_NOT_HIT_SETUP: 见证注入失败 target=" + sTarget + " bystander=" + sBystander + " enemy=" + sEnemy); yield break; }
        int mhp0 = target.MaxHealth;
        int hpInj = mhp0 - 1;
        if (hpInj <= 0) { E(fx + "_NOT_HIT_SETUP: BL2 MaxHealth=" + mhp0 + " 不足以造受伤1点见证"); yield break; }
        target.Health = hpInj;   // 夹具预备（明示）：仅把当前生命调成已受伤（少1点）
        int atk0 = target.Attack, rng0 = target.RangedAttack, arm0 = target.Armor, tmp0 = S513TmpN(target), tr0 = S514F4TrN(target);
        bool prepOk = cleared >= 0 && target.IsAlive && bystander.IsAlive && enemy.IsAlive && wMy.IsAlive && wFoe.IsAlive && target.OwnerSeat == me && bystander.OwnerSeat == me && enemy.OwnerSeat == foe
            && ReferenceEquals(ps.Board[sTarget], target) && ReferenceEquals(ps.Board[sBystander], bystander) && ReferenceEquals(os.Board[sEnemy], enemy)
            && hpInj < mhp0 && hpInj > 0 && !target.Has("flank") && target.KwValue("flank") == 0 && !target.Has("blast") && target.KwValue("blast") == 0 && !target.Has("stun") && !bystander.Has("flank") && !bystander.Has("blast");
        string target0 = V23Snap(target), bystander0 = V23Snap(bystander), enemy0 = V23Snap(enemy), wMy0 = V23Snap(wMy), wFoe0 = V23Snap(wFoe);
        int ownUnitsBefore = V15UnitCount(ctx, me), foeUnitsBefore = V15UnitCount(ctx, foe);
        var inst = AddToHand(ctx, me, def); int engineHandIdx = HandIndexOf(ctx, me, inst);
        int e0 = ps.Energy, h0 = ps.Hand.Count, d0 = ps.Discard.Count, rngIdx0 = ctx.RandomNumbersIndex, evPlay = ctx.Events.Count;
        S514F4Atom c0 = S514F4AtomNow();
        L(fx + " def: id=" + def.Id + " name=" + def.Name + " cost=" + def.Cost + " type=" + (def.Type ?? "?") + " isUnit=" + def.IsUnit + " cardType=" + def.CardType + " spellType=" + def.SpellType + " faction=" + (def.Faction ?? "?") + " targeted=" + def.Targeted + " desc=" + (def.Desc ?? ""));
        L(fx + " planReadOnly: " + V23Plan(def));
        L(fx + " setup: clearedMinions=" + cleared + " clearedOwnHand=" + removedHand + " targetSlot=" + sTarget + " targetCard=BL2 fixturePrepDamaged=true targetHpInjured=" + hpInj + "/" + mhp0 + " targetAttack=" + atk0 + " targetRanged=" + rng0 + " targetArmour=" + arm0 + " temp=" + tmp0 + " traitRecs=" + tr0 + " bystanderSlot=" + sBystander + " enemySlot=" + sEnemy + " prepOk=" + prepOk + " energyBeforePlay=" + e0 + " handIndex=" + engineHandIdx + " turn=" + ctx.Turn + " active=" + ctx.Active);
        L(fx + " baselineSnaps: targetDamaged[" + target0 + "] bystander[" + bystander0 + "] enemy[" + enemy0 + "] myWarlord[" + wMy0 + "] foeWarlord[" + wFoe0 + "]");
        if (engineHandIdx < 0) { E(fx + "_NOT_HIT_NO_ENGINE_HAND_INDEX: AddToHand(SOR46) 后 Hand.IndexOf(inst)<0"); yield break; }
        L(fx + " play: card=" + cardId + " handIdx=" + engineHandIdx + " energy=" + e0 + " targetSlot=" + sTarget + " mode=drv.SimulatePlay(damagedFriendlyChosen) countersBefore[" + S514F4AtomText(c0) + "]");
        int playCode = drv.SimulatePlay(engineHandIdx, sTarget);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        S514F4Atom c1 = S514F4AtomNow();
        int eAfter = ps.Energy, hAfter = ps.Hand.Count, dAfter = ps.Discard.Count, rngIdx1 = ctx.RandomNumbersIndex;
        bool inHand = Gof72UiInHand(ctx, me, inst), inDiscard = Gof72UiInDiscard(ctx, me, inst);
        int costPaid = e0 - eAfter;
        bool playOk = playCode == RuleCodes.OK;
        bool energyOk = e0 == 20 && costPaid == def.Cost && costPaid == 2 && eAfter == 18;
        bool handDiscardOk = h0 == 1 && hAfter == 0 && dAfter == d0 + 1 && !inHand && inDiscard;
        bool noUnitAdded = V15UnitCount(ctx, me) == ownUnitsBefore && V15UnitCount(ctx, foe) == foeUnitsBefore && FindOnBoard(ctx, me, cardId) == null;
        int flankKw1 = target.KwValue("flank"), blastKw1 = target.KwValue("blast"), tmp1 = S513TmpN(target), tr1 = V18TraitRecCount(target);
        bool flankRecPerm = V21RecOkT(target, "flank", 1, 0);
        bool blastRecTimed = V21RecCountT(target, "blast", 1) == 1;
        bool blastTemp = V23HasTemp(target, true, "blast", 3, me, false, true, "B476|SOR46");
        bool statsCast = target.Attack == atk0 && target.RangedAttack == rng0 && target.Armor == arm0 && target.Health == hpInj && target.MaxHealth == mhp0;
        bool targetOk = target.IsAlive && statsCast && target.Has("flank") && flankKw1 == 1 && flankRecPerm && target.Has("blast") && blastKw1 == 3 && blastRecTimed && tr1 == tr0 + 2 && tmp1 == tmp0 + 1 && blastTemp;
        string target1 = V23Snap(target), bystander1 = V23Snap(bystander), enemy1 = V23Snap(enemy), wMy1 = V23Snap(wMy), wFoe1 = V23Snap(wFoe);
        bool othersOk = String.Equals(bystander1, bystander0, StringComparison.Ordinal) && String.Equals(enemy1, enemy0, StringComparison.Ordinal) && String.Equals(wMy1, wMy0, StringComparison.Ordinal) && String.Equals(wFoe1, wFoe0, StringComparison.Ordinal)
            && !bystander.Has("flank") && !bystander.Has("blast") && !bystander.Has("stun") && !enemy.Has("flank") && !enemy.Has("blast") && !enemy.Has("stun");
        bool rngSame = rngIdx1 == rngIdx0;
        int dRuns = c1.Core.V23.Runs - c0.Core.V23.Runs, dSteps = c1.Core.V23.Steps - c0.Core.V23.Steps, dHits = c1.Core.V23.Hits - c0.Core.V23.Hits, dDeclined = c1.Core.V23.Declined - c0.Core.V23.Declined, dDrift = c1.Core.V23.Drift - c0.Core.V23.Drift;
        int dHeals = c1.Core.V23.Heals - c0.Core.V23.Heals, dHealActual = c1.Core.V23.HealActual - c0.Core.V23.HealActual, dStat = c1.Core.V23.StatHits - c0.Core.V23.StatHits, dTrait = c1.Core.V23.TraitHits - c0.Core.V23.TraitHits;
        bool v23DeltaOk = V23AtomDeltaOk(c0.Core.V23, c1.Core.V23, 1, 2, 2, 0, 0, 0, 0, 2);
        bool laneDeltaOk = S514F4DestroyDeltaIs(c0, c1, 0, 0, 0, 0, 0, 0, 0) && S514F4CoreOtherZero(c0.Core, c1.Core) && S514F4OtherFramesZero(c0, c1);
        string atomCast = AtomEngineEvents(ctx, evPlay);
        int rowComposerLogs = V13Occurrences(atomCast, "原子引擎[RowComposer]");
        int step0Logs = V13Occurrences(atomCast, "原子引擎[RowComposer]·SOR46·step0：");
        int step1Logs = V13Occurrences(atomCast, "原子引擎[RowComposer]·SOR46·step1：");
        int addTraitLogs = V13Occurrences(atomCast, "addTrait");
        int flankTextLogs = V13Occurrences(atomCast, "flank(460)");
        int blastValue3Logs = V13Occurrences(atomCast, "blast(350) traitValue=3");
        int blastPrimLogs = V13Occurrences(atomCast, "TbApplyTrait");
        int flankPermTextLogs = V13Occurrences(atomCast, "永久 addTrait(3) flank(460)");
        int blastEotTextLogs = V13Occurrences(atomCast, "untilEndOfTurn(本回合末撤) addTrait(3) blast(350) traitValue=3");
        bool atomTextOk = rowComposerLogs > 0 && step0Logs > 0 && step1Logs > 0 && addTraitLogs > 0 && flankTextLogs > 0 && blastValue3Logs > 0 && blastPrimLogs > 0 && flankPermTextLogs > 0 && blastEotTextLogs > 0;
        bool noLegacyLog = !V18HasEventText(ctx, evPlay, "战术卡：「");
        bool afterCastOk = prepOk && playOk && energyOk && handDiscardOk && noUnitAdded && targetOk && othersOk && rngSame && v23DeltaOk && laneDeltaOk && atomTextOk && noLegacyLog;
        L(fx + "_AFTER_PLAY_STATE target[" + target1 + "] bystander[" + bystander1 + "] enemy[" + enemy1 + "] myWarlord[" + wMy1 + "] foeWarlord[" + wFoe1 + "]");
        // ── 到期：本回合末 blast(350,3,EOT) 撤；flank(460) 永久保留。生产 RuleCore.EndTurn+Pump 同步读（不跑 AI）──
        S514F4Atom cBeforeEnd = S514F4AtomNow();
        RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx);
        S514F4Atom c2 = S514F4AtomNow();
        int activeAfterEnd = ctx.Active;
        int flankKwEnd = target.KwValue("flank"), blastKwEnd = target.KwValue("blast"), tmpEnd = S513TmpN(target), trEnd = V18TraitRecCount(target);
        int blastTimedRecsEnd = V21RecCountT(target, "blast", 1);
        bool blastTempEnd = V23HasTemp(target, true, "blast", 3, me, false, true, null);
        bool flankKept = target.IsAlive && target.Has("flank") && flankKwEnd == 1 && V21RecOkT(target, "flank", 1, 0);
        bool blastExpired = !target.Has("blast") && blastKwEnd == 0 && blastTimedRecsEnd == 0 && !blastTempEnd;
        bool tempCleared = tmpEnd == tmp0;
        bool traitRecsOnlyFlank = trEnd == tr0 + 1;
        bool statsEnd = target.Attack == atk0 && target.RangedAttack == rng0 && target.Armor == arm0 && target.Health == hpInj && target.MaxHealth == mhp0;
        bool expiryOk = target.IsAlive && flankKept && blastExpired && tempCleared && traitRecsOnlyFlank && statsEnd && ctx.Active == foe;
        bool countersFrozen = S514F4Frozen(cBeforeEnd, c2);
        bool afterEndOk = expiryOk && countersFrozen;
        bool fullOk = afterCastOk && afterEndOk;
        string targetEnd = V23Snap(target);
        L(fx + "_AFTER_ENDTURN active=" + activeAfterEnd + " turn=" + ctx.Turn + " target[" + targetEnd + "] flankKw=" + flankKwEnd + " blastKw=" + blastKwEnd + " temp=" + tmpEnd + " traitRecs=" + trEnd + " blastTimedRecs=" + blastTimedRecsEnd + " flankKept=" + flankKept + " blastExpired=" + blastExpired + " countersFrozen=" + countersFrozen + " expiryOk=" + expiryOk);
        L(fx + "_RESULT fixture=" + fx + " scenario=SOR46_FURIOUS_REPRISAL_DAMAGED_FRIENDLY_FLANK_PERMANENT_THEN_BLAST3_EOT card=" + cardId + " cardName=" + (def.Name ?? "?") + " cost=" + def.Cost + " targeted=" + def.Targeted + " directSimulatePlay=1 simSlot=" + sTarget + " fixturePrepTargetDamaged=true"
            + " countersBefore[" + S514F4AtomText(c0) + "]"
            + " playCode=" + playCode + " energyBefore=" + e0 + " energyAfter=" + eAfter + " costPaid=" + costPaid + " handCountBefore=" + h0 + " handCountAfter=" + hAfter + " discardBefore=" + d0 + " discardAfter=" + dAfter + " inDiscard=" + inDiscard + " inHand=" + inHand + " tacticOnBoard=" + (FindOnBoard(ctx, me, cardId) != null) + " ownUnitsBefore=" + ownUnitsBefore + " ownUnitsAfter=" + V15UnitCount(ctx, me) + " foeUnitsBefore=" + foeUnitsBefore + " foeUnitsAfter=" + V15UnitCount(ctx, foe)
            + " targetSlot=" + sTarget + " targetCard=BL2 targetMaxHp=" + mhp0 + " targetHpBeforeCast=" + hpInj + " targetAttackBefore=" + atk0 + " targetAttackAfterCast=" + target.Attack + " targetRangedBefore=" + rng0 + " targetRangedAfterCast=" + target.RangedAttack + " targetArmourBefore=" + arm0 + " targetArmourAfterCast=" + target.Armor + " targetTempBuffsBefore=" + tmp0 + " targetTempBuffsAfterCast=" + tmp1 + " targetTraitRecsBefore=" + tr0 + " targetTraitRecsAfterCast=" + tr1
            + " flankKwBefore=0 flankKwAfterCast=" + flankKw1 + " flankHasAfterCast=" + target.Has("flank") + " flankPermanentRecAfterCast=" + flankRecPerm + " flankRecTiming1CountAfterCast=" + V21RecCountT(target, "flank", 1) + " blastKwBefore=0 blastKwAfterCast=" + blastKw1 + " blastHasAfterCast=" + target.Has("blast") + " blastTimedRecCountAfterCast=" + V21RecCountT(target, "blast", 1) + " blastTempBuffEotAfterCast=" + blastTemp + " blastTempBuffSrc=B476|SOR46 statsUnchangedAfterCast=" + statsCast + " targetOk=" + targetOk
            + " bystanderSlot=" + sBystander + " bystanderCard=SW5 bystanderUntouched=" + String.Equals(bystander1, bystander0, StringComparison.Ordinal) + " enemySlot=" + sEnemy + " enemyCard=SW5 enemyUntouched=" + String.Equals(enemy1, enemy0, StringComparison.Ordinal) + " othersOk=" + othersOk
            + " v23RunsDelta=" + dRuns + " v23StepsDelta=" + dSteps + " v23HitsDelta=" + dHits + " v23DeclinedDelta=" + dDeclined + " v23DriftDelta=" + dDrift + " v23HealsDelta=" + dHeals + " v23HealActualDelta=" + dHealActual + " v23StatHitsDelta=" + dStat + " v23TraitHitsDelta=" + dTrait
            + " expectedV23Delta=runs1,steps2,hits2,declined0,drift0,heals0,healActual0,statHits0,traitHits2;otherLanes0"
            + " rngBeforeIdx=" + rngIdx0 + " rngAfterIdx=" + rngIdx1 + " rngSame=" + rngSame + " rowComposerLogs=" + rowComposerLogs + " step0Logs=" + step0Logs + " step1Logs=" + step1Logs + " addTraitLogs=" + addTraitLogs + " flankTextLogs=" + flankTextLogs + " blastValue3Logs=" + blastValue3Logs + " tbApplyLogs=" + blastPrimLogs + " flankPermTextLogs=" + flankPermTextLogs + " blastEotTextLogs=" + blastEotTextLogs
            + " prepOk=" + prepOk + " playOk=" + playOk + " energyOk=" + energyOk + " handDiscardOk=" + handDiscardOk + " noUnitAdded=" + noUnitAdded + " targetOk=" + targetOk + " othersOk=" + othersOk + " v23DeltaOk=" + v23DeltaOk + " laneDeltaOk=" + laneDeltaOk + " atomTextOk=" + atomTextOk + " noLegacyLog=" + noLegacyLog + " afterCastOk=" + afterCastOk
            + " activeAfterEnd=" + activeAfterEnd + " flankKwAfterEnd=" + flankKwEnd + " blastKwAfterEnd=" + blastKwEnd + " tempAfterEnd=" + tmpEnd + " traitRecsAfterEnd=" + trEnd + " blastTimedRecsAfterEnd=" + blastTimedRecsEnd + " blastTempBuffAnyAfterEnd=" + blastTempEnd + " flankKeptAfterEnd=" + flankKept + " blastExpiredAtEnd=" + blastExpired + " statsUnchangedAfterEnd=" + statsEnd + " countersFrozenAfterEnd=" + countersFrozen + " expiryOk=" + expiryOk + " afterEndOk=" + afterEndOk + " afterPlayOk=" + fullOk + " fullOk=" + fullOk
            + " countersAfterPlay[" + S514F4AtomText(c1) + "] deltaAfterPlay[" + V23AtomDelta(c0.Core.V23, c1.Core.V23) + "] laneDeltaAfterPlay[" + S514F4DeltaText(c0, c1) + "] countersAfterEndTurn[" + S514F4AtomText(c2) + "] laneDeltaEndTurn[" + S514F4DeltaText(cBeforeEnd, c2) + "]"
            + " targetSnapBeforeCast[" + target0 + "] targetSnapAfterCast[" + target1 + "] targetSnapAfterEnd[" + targetEnd + "] bystanderSnapAfterCast[" + bystander1 + "] enemySnapAfterCast[" + enemy1 + "] myWarlordSnapAfterCast[" + wMy1 + "] foeWarlordSnapAfterCast[" + wFoe1 + "]"
            + " atomEventsAfterPlay=[" + atomCast + "]"
            + " NOTE=S514F4_SOR46_primary_realVisibleHand_realSimulatePlay_targetDamagedOwnSlot6_paid2_20to18_row0AddTraitFlank460Permanent_row1Ta90Cond40Damaged_AddTraitBlast350Value3EOT_tmp1_rec2_v23Hits2_traitHits2_EndTurn_blastExpired_flankKept");
        L(fx + " atomCountersTextAfter=" + S514F4AtomText(S514F4AtomNow()));
        L(fx + " boardAfter:" + AtomBoardSnap(ctx));
        L(fx + " events:" + EventsSince(ctx, evPlay));
    }

    // ════════════════════════════════════════════════════════════════════════════════════════════════════
    //  ATOM_S514_F4_SOR46_HEALTHY：Furious Reprisal 条件分支（补充场景）—— 真手牌点定「未受伤」的友方 BL2（满血 2/2）
    //  入口同主场景 drv.SimulatePlay(idx, sTarget)；row0 ta30 flank 永久仍命中；row1 ta90 conditionsFilter=40（damaged）对满血 chosen 返回 Empty ⇒ 不施加 blast。
    //  期望：playCode=0；energy 20→18；手牌1→0进弃牌；目标存活 Health=MaxHealth=2、面板不变、flank KwValue0→1 Has=true 永久记录、TraitRec 只 +1（flank）、TempBuffs 不变(0)、无 blast（Has=false KwValue0、timingBits1 记录0）；
    //        旁观/敌/督军不变；RNG 不变；v23 runs+1 steps+2 hits+1 declined0 drift0 traitHits+1 statHits0 heals0；其余 lane 全 Δ0。
    // ════════════════════════════════════════════════════════════════════════════════════════════════════
    static IEnumerator RunS514F4Sor46Healthy(BattleDriver drv)
    {
        string fx = "ATOM_S514_F4_SOR46_HEALTHY", cardId = "SOR46";
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx == null || ctx.IsOver) { E(fx + ": battle over/null ctx before setup"); yield break; }
        var def = FindCard(cardId); var targetDef = FindCard("BL2"); var wolfDef = FindCard("SW5");
        if (def == null || targetDef == null || wolfDef == null) { E(fx + ": CardDatabase 缺真卡 SOR46/BL2/SW5 ⇒ 如实中止"); yield break; }
        RaiseEnergy(ctx, me);
        int cleared = V11ClearMinions(ctx);
        string removedIds; int removedHand = V18ClearOwnHand(ctx, me, out removedIds);
        var ps = ctx.Players[me]; var os = ctx.Players[foe];
        var wMy = ps.Warlord; var wFoe = os.Warlord;
        if (wMy == null || wFoe == null) { E(fx + "_NOT_HIT_SETUP: 缺督军"); yield break; }
        int sTarget = BoardSlots.SlotOf(BoardSlots.Right, 1);   // 6：己方 BL2（满血健康）
        int sBystander = BoardSlots.SlotOf(BoardSlots.Right, 0); // 5：己方 SW5 旁观
        int sEnemy = BoardSlots.SlotOf(BoardSlots.Right, 1);    // 6：敌方 SW5 见证
        var target = V11InjectEnemyUnit(ctx, me, sTarget, targetDef);
        var bystander = V11InjectEnemyUnit(ctx, me, sBystander, wolfDef);
        var enemy = V11InjectEnemyUnit(ctx, foe, sEnemy, wolfDef);
        if (target == null || bystander == null || enemy == null) { E(fx + "_NOT_HIT_SETUP: 见证注入失败 target=" + sTarget + " bystander=" + sBystander + " enemy=" + sEnemy); yield break; }
        int atk0 = target.Attack, rng0 = target.RangedAttack, arm0 = target.Armor, hp0 = target.Health, mhp0 = target.MaxHealth, tmp0 = S513TmpN(target), tr0 = S514F4TrN(target);
        bool prepOk = cleared >= 0 && target.IsAlive && bystander.IsAlive && enemy.IsAlive && wMy.IsAlive && wFoe.IsAlive && target.OwnerSeat == me && bystander.OwnerSeat == me && enemy.OwnerSeat == foe
            && ReferenceEquals(ps.Board[sTarget], target) && ReferenceEquals(ps.Board[sBystander], bystander) && ReferenceEquals(os.Board[sEnemy], enemy)
            && hp0 == mhp0 && hp0 > 0 && !target.Has("flank") && target.KwValue("flank") == 0 && !target.Has("blast") && target.KwValue("blast") == 0 && !target.Has("stun");
        string target0 = V23Snap(target), bystander0 = V23Snap(bystander), enemy0 = V23Snap(enemy), wMy0 = V23Snap(wMy), wFoe0 = V23Snap(wFoe);
        int ownUnitsBefore = V15UnitCount(ctx, me), foeUnitsBefore = V15UnitCount(ctx, foe);
        var inst = AddToHand(ctx, me, def); int engineHandIdx = HandIndexOf(ctx, me, inst);
        int e0 = ps.Energy, h0 = ps.Hand.Count, d0 = ps.Discard.Count, rngIdx0 = ctx.RandomNumbersIndex, evPlay = ctx.Events.Count;
        S514F4Atom c0 = S514F4AtomNow();
        L(fx + " def: id=" + def.Id + " name=" + def.Name + " cost=" + def.Cost + " targeted=" + def.Targeted + " desc=" + (def.Desc ?? ""));
        L(fx + " planReadOnly: " + V23Plan(def));
        L(fx + " setup: clearedMinions=" + cleared + " clearedOwnHand=" + removedHand + " targetSlot=" + sTarget + " targetCard=BL2 healthy=true targetHp=" + hp0 + "/" + mhp0 + " targetAttack=" + atk0 + " targetRanged=" + rng0 + " targetArmour=" + arm0 + " temp=" + tmp0 + " traitRecs=" + tr0 + " bystanderSlot=" + sBystander + " enemySlot=" + sEnemy + " prepOk=" + prepOk + " energyBeforePlay=" + e0 + " handIndex=" + engineHandIdx + " turn=" + ctx.Turn + " active=" + ctx.Active);
        L(fx + " baselineSnaps: targetHealthy[" + target0 + "] bystander[" + bystander0 + "] enemy[" + enemy0 + "] myWarlord[" + wMy0 + "] foeWarlord[" + wFoe0 + "]");
        if (engineHandIdx < 0) { E(fx + "_NOT_HIT_NO_ENGINE_HAND_INDEX: AddToHand(SOR46) 后 Hand.IndexOf(inst)<0"); yield break; }
        L(fx + " play: card=" + cardId + " handIdx=" + engineHandIdx + " energy=" + e0 + " targetSlot=" + sTarget + " mode=drv.SimulatePlay(healthyFriendlyChosen) countersBefore[" + S514F4AtomText(c0) + "]");
        int playCode = drv.SimulatePlay(engineHandIdx, sTarget);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        S514F4Atom c1 = S514F4AtomNow();
        int eAfter = ps.Energy, hAfter = ps.Hand.Count, dAfter = ps.Discard.Count, rngIdx1 = ctx.RandomNumbersIndex;
        bool inHand = Gof72UiInHand(ctx, me, inst), inDiscard = Gof72UiInDiscard(ctx, me, inst);
        int costPaid = e0 - eAfter;
        bool playOk = playCode == RuleCodes.OK;
        bool energyOk = e0 == 20 && costPaid == def.Cost && costPaid == 2 && eAfter == 18;
        bool handDiscardOk = h0 == 1 && hAfter == 0 && dAfter == d0 + 1 && !inHand && inDiscard;
        bool noUnitAdded = V15UnitCount(ctx, me) == ownUnitsBefore && V15UnitCount(ctx, foe) == foeUnitsBefore && FindOnBoard(ctx, me, cardId) == null;
        int flankKw1 = target.KwValue("flank"), blastKw1 = target.KwValue("blast"), tmp1 = S513TmpN(target), tr1 = V18TraitRecCount(target);
        bool flankRecPerm = V21RecOkT(target, "flank", 1, 0);
        int blastTimedRecs = V21RecCountT(target, "blast", 1);
        bool blastTemp = V23HasTemp(target, true, "blast", 3, me, false, true, null);
        bool statsUnchanged = target.Attack == atk0 && target.RangedAttack == rng0 && target.Armor == arm0 && target.Health == hp0 && target.MaxHealth == mhp0;
        bool flankOk = target.IsAlive && target.Has("flank") && flankKw1 == 1 && flankRecPerm && tr1 == tr0 + 1 && tmp1 == tmp0;
        bool blastNotApplied = !target.Has("blast") && blastKw1 == 0 && blastTimedRecs == 0 && !blastTemp && !target.Has("stun");
        bool targetOk = flankOk && blastNotApplied && statsUnchanged;
        string target1 = V23Snap(target), bystander1 = V23Snap(bystander), enemy1 = V23Snap(enemy), wMy1 = V23Snap(wMy), wFoe1 = V23Snap(wFoe);
        bool othersOk = String.Equals(bystander1, bystander0, StringComparison.Ordinal) && String.Equals(enemy1, enemy0, StringComparison.Ordinal) && String.Equals(wMy1, wMy0, StringComparison.Ordinal) && String.Equals(wFoe1, wFoe0, StringComparison.Ordinal)
            && !bystander.Has("flank") && !bystander.Has("blast") && !bystander.Has("stun") && !enemy.Has("flank") && !enemy.Has("blast") && !enemy.Has("stun");
        bool rngSame = rngIdx1 == rngIdx0;
        int dRuns = c1.Core.V23.Runs - c0.Core.V23.Runs, dSteps = c1.Core.V23.Steps - c0.Core.V23.Steps, dHits = c1.Core.V23.Hits - c0.Core.V23.Hits, dDeclined = c1.Core.V23.Declined - c0.Core.V23.Declined, dDrift = c1.Core.V23.Drift - c0.Core.V23.Drift;
        int dHeals = c1.Core.V23.Heals - c0.Core.V23.Heals, dHealActual = c1.Core.V23.HealActual - c0.Core.V23.HealActual, dStat = c1.Core.V23.StatHits - c0.Core.V23.StatHits, dTrait = c1.Core.V23.TraitHits - c0.Core.V23.TraitHits;
        bool v23DeltaOk = V23AtomDeltaOk(c0.Core.V23, c1.Core.V23, 1, 2, 1, 0, 0, 0, 0, 1);
        bool laneDeltaOk = S514F4DestroyDeltaIs(c0, c1, 0, 0, 0, 0, 0, 0, 0) && S514F4CoreOtherZero(c0.Core, c1.Core) && S514F4OtherFramesZero(c0, c1);
        string atomCast = AtomEngineEvents(ctx, evPlay);
        int rowComposerLogs = V13Occurrences(atomCast, "原子引擎[RowComposer]");
        int step0Logs = V13Occurrences(atomCast, "原子引擎[RowComposer]·SOR46·step0：");
        int step1Logs = V13Occurrences(atomCast, "原子引擎[RowComposer]·SOR46·step1：");
        int flankPermTextLogs = V13Occurrences(atomCast, "永久 addTrait(3) flank(460)");
        int zeroTargetLogs = V13Occurrences(atomCast, "目标 0 个 · 成功 0");
        bool atomTextOk = rowComposerLogs > 0 && step0Logs > 0 && step1Logs > 0 && flankPermTextLogs > 0 && zeroTargetLogs > 0;
        bool noLegacyLog = !V18HasEventText(ctx, evPlay, "战术卡：「");
        bool afterPlayOk = prepOk && playOk && energyOk && handDiscardOk && noUnitAdded && targetOk && othersOk && rngSame && v23DeltaOk && laneDeltaOk && atomTextOk && noLegacyLog;
        L(fx + "_AFTER_PLAY_STATE target[" + target1 + "] bystander[" + bystander1 + "] enemy[" + enemy1 + "] myWarlord[" + wMy1 + "] foeWarlord[" + wFoe1 + "]");
        L(fx + "_RESULT fixture=" + fx + " scenario=SOR46_HEALTHY_CHOSEN_ROW1_COND40_DAMAGED_EMPTY_ONLY_FLANK_APPLIED card=" + cardId + " cardName=" + (def.Name ?? "?") + " cost=" + def.Cost + " targeted=" + def.Targeted + " directSimulatePlay=1 simSlot=" + sTarget
            + " countersBefore[" + S514F4AtomText(c0) + "]"
            + " playCode=" + playCode + " energyBefore=" + e0 + " energyAfter=" + eAfter + " costPaid=" + costPaid + " handCountBefore=" + h0 + " handCountAfter=" + hAfter + " discardBefore=" + d0 + " discardAfter=" + dAfter + " inDiscard=" + inDiscard + " inHand=" + inHand + " tacticOnBoard=" + (FindOnBoard(ctx, me, cardId) != null) + " ownUnitsBefore=" + ownUnitsBefore + " ownUnitsAfter=" + V15UnitCount(ctx, me) + " foeUnitsBefore=" + foeUnitsBefore + " foeUnitsAfter=" + V15UnitCount(ctx, foe)
            + " targetSlot=" + sTarget + " targetCard=BL2 targetHealthy=true targetHpBeforeCast=" + hp0 + "/" + mhp0 + " targetHpAfterCast=" + target.Health + "/" + target.MaxHealth + " targetAttackBefore=" + atk0 + " targetAttackAfterCast=" + target.Attack + " targetRangedAfterCast=" + target.RangedAttack + " targetArmourAfterCast=" + target.Armor + " targetTempBuffsBefore=" + tmp0 + " targetTempBuffsAfterCast=" + tmp1 + " targetTraitRecsBefore=" + tr0 + " targetTraitRecsAfterCast=" + tr1 + " flankKwAfterCast=" + flankKw1 + " flankHasAfterCast=" + target.Has("flank") + " flankPermanentRecAfterCast=" + flankRecPerm
            + " blastKwAfterCast=" + blastKw1 + " blastHasAfterCast=" + target.Has("blast") + " blastTimedRecCountAfterCast=" + blastTimedRecs + " blastTempBuffAfterCast=" + blastTemp + " blastNotApplied=" + blastNotApplied + " statsUnchanged=" + statsUnchanged + " targetOk=" + targetOk
            + " bystanderSlot=" + sBystander + " bystanderUntouched=" + String.Equals(bystander1, bystander0, StringComparison.Ordinal) + " enemySlot=" + sEnemy + " enemyUntouched=" + String.Equals(enemy1, enemy0, StringComparison.Ordinal) + " othersOk=" + othersOk
            + " v23RunsDelta=" + dRuns + " v23StepsDelta=" + dSteps + " v23HitsDelta=" + dHits + " v23DeclinedDelta=" + dDeclined + " v23DriftDelta=" + dDrift + " v23HealsDelta=" + dHeals + " v23HealActualDelta=" + dHealActual + " v23StatHitsDelta=" + dStat + " v23TraitHitsDelta=" + dTrait
            + " expectedV23Delta=runs1,steps2,hits1,declined0,drift0,heals0,healActual0,statHits0,traitHits1;otherLanes0"
            + " rngBeforeIdx=" + rngIdx0 + " rngAfterIdx=" + rngIdx1 + " rngSame=" + rngSame + " rowComposerLogs=" + rowComposerLogs + " step0Logs=" + step0Logs + " step1Logs=" + step1Logs + " flankPermTextLogs=" + flankPermTextLogs + " zeroTargetLogs=" + zeroTargetLogs
            + " prepOk=" + prepOk + " playOk=" + playOk + " energyOk=" + energyOk + " handDiscardOk=" + handDiscardOk + " noUnitAdded=" + noUnitAdded + " targetOk=" + targetOk + " othersOk=" + othersOk + " v23DeltaOk=" + v23DeltaOk + " laneDeltaOk=" + laneDeltaOk + " atomTextOk=" + atomTextOk + " noLegacyLog=" + noLegacyLog + " afterPlayOk=" + afterPlayOk + " fullOk=" + afterPlayOk
            + " countersAfterPlay[" + S514F4AtomText(c1) + "] deltaAfterPlay[" + V23AtomDelta(c0.Core.V23, c1.Core.V23) + "] laneDeltaAfterPlay[" + S514F4DeltaText(c0, c1) + "]"
            + " targetSnapBeforeCast[" + target0 + "] targetSnapAfterCast[" + target1 + "] bystanderSnapAfterCast[" + bystander1 + "] enemySnapAfterCast[" + enemy1 + "] myWarlordSnapAfterCast[" + wMy1 + "] foeWarlordSnapAfterCast[" + wFoe1 + "]"
            + " atomEventsAfterPlay=[" + atomCast + "]"
            + " NOTE=S514F4_SOR46_HEALTHY_supplementary_realVisibleHand_realSimulatePlay_healthyOwnSlot6_paid2_20to18_row0FlankApplied_row1Ta90Cond40DamagedEmpty_noBlast_noTempBuff_traitRecsPlus1_v23Hits1_traitHits1");
        L(fx + " atomCountersTextAfter=" + S514F4AtomText(S514F4AtomNow()));
        L(fx + " boardAfter:" + AtomBoardSnap(ctx));
        L(fx + " events:" + EventsSince(ctx, evPlay));
    }
}
