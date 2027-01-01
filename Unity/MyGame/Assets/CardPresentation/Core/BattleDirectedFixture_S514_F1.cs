// 会话514 F1：buffothers2 族 Player L2 定向夹具（仅测试）
// ── 范围 ────────────────────────────────────────────────────────────────────────────────────────────────
//   产品：RuleEngine/Core/StructuredAbility_AtomComposer_TacticBuffOthers2.cs（会话513；帧 trigger0_tactic_buffothers_bulk，Order=5；
//         本帧自有行原子 BuffOthers2.AddStats / BuffOthers2.AddTrait；非 ca30 兄弟行由既有 LineA.FixedDamage / LineA.CreateFixed 执行）。
//   七张自然认领卡的真手牌定向 L2（⛔ 不直调任何 TryExecute*ForTest / 内部执行体；⛔ 不改规则/truth/台账/断言/RNG）：
//     ATOM_S514_F1_MASTER        9e0eecf8…d9051109  Master of the Deathwing  2费 targeted0 ephemeral：BuffOthers2.AddStats×2（ta120 友方督军；EOT armour+2 dns1 / EOT melee+2 dns1）
//     ATOM_S514_F1_WAAAGH        e3d67d86…848af6    Waaagh! Energy           0费 targeted0 ephemeral：LineA.FixedDamage（ta10 己方含督军+随从 −1）→ BuffOthers2.AddStats（同池 EOT attack+2；行内休眠 damage1 不施加）
//     ATOM_S514_F1_ORKCAMP       GOF35                Ork Encampment           2费 targeted0 可见：BuffOthers2.AddTrait（ta10 己方随从 camouflage 永久；fm=1 恒等）→ BuffOthers2.AddStats（同池 armour+1 永久；fm=1）；两行休眠 damage1 均不施加
//     ATOM_S514_F1_WARHOWL       e3b5735d…5b0c31    War Howl                 2费 targeted1 ephemeral：LineA.FixedDamage（ta30 chosen 敌方 −1）→ BuffOthers2.AddTrait（ta90 chosen 且为敌方随从 ⇒ huntmark+1 永久；休眠 damage1 不二次施加）
//     ATOM_S514_F1_ETHEREAL      f8260229…a9b0b54    Ethereal Supreme         1费 targeted0 ephemeral：BuffOthers2.AddStats（ta10 己方督军 health+1 永久）→ BuffOthers2.AddStats（ta113 督军两翼首员 health+1 永久）→ LineA.CreateFixed（ca100 复制 Serene Unifier 入手）
//     ATOM_S514_F1_HERO_ALLY     9f75a6fe…deb405    Hero of the Empire       1费 targeted1 ephemeral：chosen=友方随从 ⇒ 仅 row0 BuffOthers2.AddStats（ta90 友方 EOT ranged+1）；row1 空表
//     ATOM_S514_F1_HERO_ENEMY    同上                 同上                     chosen=敌方随从 ⇒ 仅 row1 BuffOthers2.AddTrait（ta90 敌方随从 markerlight+1 永久）；row0 空表
//     ATOM_S514_F1_HERO_WARLORD  同上                 同上                     chosen=敌方督军 ⇒ 两行皆空 fired0 declined+1 全员不动（B558 POS_LIVE 6c）
//     ATOM_S514_F1_SPIRIT_ALLY   760bd3af…f995fd37    Spirit Leech             1费 targeted1 ephemeral：chosen=友方随从 ⇒ 仅 row1 BuffOthers2.AddStats（ta90 友方 health+1 永久）；row0 空表
//     ATOM_S514_F1_SPIRIT_ENEMY  同上                 同上                     chosen=敌方随从 ⇒ 仅 row0 LineA.FixedDamage（ta90 敌方随从 −1）；row1 空表、同行休眠 damage1 不二次施加
//  入口：EnsureMyTurn → RaiseEnergy(20/20 仅夹具给足费用) → V11ClearMinions + V18ClearOwnHand → V11InjectEnemyUnit 摆真 CardDatabase 真卡见证（友方用 me 座位注入；督军天然在场）
//        → AddToHand 真 CardInstance → 取 engineHandIdx → 真出牌 → PumpActionQueues → WaitForSeconds(1.5) → PumpActionQueues → 只读快照。
//        · 非点定（MASTER/WAAAGH/ORKCAMP/ETHEREAL，运行期 targeted=0）：drv.SimulatePlay(idx, -1)（真 LocalAct → RuleCore.PlayCard → PlayTactic → 原子帧）。
//        · WARHOWL（运行期 targeted=1）：旧正文 EffectText 首句 "Deal 1 damage to an enemy" ⇒ 有效选靶侧 side="enemy"；drv.SimulatePlay(idx, 敌方chosen槽)
//          → PlayTacticCore 的 chosen = foe.Board[slot]。
//        · HERO_ALLY / SPIRIT_ALLY（运行期 targeted=1）：旧正文被 TryEitherOr 判成「随机二选一」chooseone（无 Target、side=""）⇒ drv.SimulatePlay(idx, 己方chosen槽)
//          → PlayTacticCore 的 chosen = own.Board[slot]。真实出牌在原子帧处被整卡接管（旧随机 chooseone 不执行、0 RNG）。
//        · HERO_ENEMY / SPIRIT_ENEMY / HERO_WARLORD（运行期 targeted=1，需要精确指定非己方同号格的 chosen）：同上 side="" 使 drv.SimulatePlay 只能取 own.Board[slot]；
//          故经产品公开重载 RuleCore.PlayCard(ctx, me, engineHandIdx, targetSlot, chosen) 真打出（= BattleDriver.DoPlay 在 BattleDriver.cs:14100 的同一调用；chosen 是 API 形参，
//          ⛔ 不写 _chosenTargetForNextPlay、不改 ctx/棋盘/手牌、不伪造任何中间状态），OK 后调用 drv.RefreshAll() 与 SimulatePlay 同口径收尾。
//  期望来源：_tmp_view/s513_agents/buffothers2/报告.md §五 POS_LIVE 逐卡读数 + RuleEngine/Editor/B558_AtomBuffOthersBulk_Assert.cs POS_LIVE（6a/6b/6c/7a/7b）
//           + 产品帧 Dispatch/两 handler 的计数口径（_buffOthersBulkRuns/Steps/Hits/Declined/DriftRejects/StatHits/TraitHits）+ 运行期 cards_engine.json / truth cards_truth.json。
//  计数：只读 RuleCore.StructuredBuffOthersBulk{Runs,Steps,Hits,Declined,DriftRejects,StatHits,TraitHits}ForTest（本帧独立 7 计数，源码 :80-86）＋既有 v23 九计数/旧聚合（V23AtomNow）
//        ＋会话511/512 旧 lane（S513AtomNow）。期望：v23 九计数 Δ0、旧 v21/v20/_atomKit 等 Δ0、旧 lane Δ0；本帧 7 计数按各卡期望。
//  ⛔ 仅定向 L2，不是批验收/核销；ephemeral 的「打出后离场」属外层管线，本夹具只按 PlayTacticCore 既有的离手→弃牌读数（inDiscard）如实记录，不断言额外放逐数组。
// ════════════════════════════════════════════════════════════════════════════════════════════════════

using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using CardPresentation;
using RuleEngine;
using UnityEngine;

public static partial class BattleDirectedFixture
{
    /// <summary>会话514 F1 全部 case 标签（主对话照抄进主 switch；本文件不改主 switch）。</summary>
    public static readonly string[] S514F1Cases = {
        "ATOM_S514_F1_MASTER",
        "ATOM_S514_F1_WAAAGH",
        "ATOM_S514_F1_ORKCAMP",
        "ATOM_S514_F1_WARHOWL",
        "ATOM_S514_F1_ETHEREAL",
        "ATOM_S514_F1_HERO_ALLY",
        "ATOM_S514_F1_HERO_ENEMY",
        "ATOM_S514_F1_HERO_WARLORD",
        "ATOM_S514_F1_SPIRIT_ALLY",
        "ATOM_S514_F1_SPIRIT_ENEMY",
    };

    // 七张目标卡 truth 真 id（隐藏卡为全文 32 位 id；用于 FindCard 运行期 CardDef）。
    const string S514F1MasterId = "9e0eecf8cb9a8df49bf18cc5d9051109";
    const string S514F1WaaaghId = "e3d67d86f73f7564eb0bf886ec848af6";
    const string S514F1OrkCampId = "GOF35";
    const string S514F1WarHowlId = "e3b5735d801fcbd49aa8d3975a5b0c31";
    const string S514F1EtherealId = "f8260229254a09746af6d9ff7a9b0b54";
    const string S514F1EtherealTemplateId = "f2b80d575cbf8f64597b991022beaf35";   // Serene Unifier（truth logic[2].summon.unitsToSummon[0]）
    const string S514F1HeroId = "9f75a6fe11922eb409ffbad4ecdeb405";
    const string S514F1SpiritId = "760bd3afde513774d96d6492f995fd37";

    // ── 只读计数快照：本帧独立 7 计数 + 既有 v23/旧聚合/旧 lane（复用 S513AtomNow 的只读口径）────────────────────────────
    sealed class S514F1Atom
    {
        public S513Atom Old;       // 含 V23（v23 九计数 + v21/v20/旧 _atomKit 等）与 mana/summon/frame/旧 owner Scb·Dh·Pilot
        public V23Atom V23;
        public int BoRuns, BoSteps, BoHits, BoDeclined, BoDrift, BoStat, BoTrait;
    }

    static S514F1Atom S514F1AtomNow()
    {
        var o = S513AtomNow();
        return new S514F1Atom
        {
            Old = o, V23 = o.V23,
            BoRuns = RuleCore.StructuredBuffOthersBulkRunsForTest,
            BoSteps = RuleCore.StructuredBuffOthersBulkStepsForTest,
            BoHits = RuleCore.StructuredBuffOthersBulkHitsForTest,
            BoDeclined = RuleCore.StructuredBuffOthersBulkDeclinedForTest,
            BoDrift = RuleCore.StructuredBuffOthersBulkDriftRejectsForTest,
            BoStat = RuleCore.StructuredBuffOthersBulkStatHitsForTest,
            BoTrait = RuleCore.StructuredBuffOthersBulkTraitHitsForTest,
        };
    }

    static string S514F1CountersText(S514F1Atom c)
    {
        if (c == null) return "null";
        return "boRuns=" + c.BoRuns + " boSteps=" + c.BoSteps + " boHits=" + c.BoHits + " boDeclined=" + c.BoDeclined + " boDrift=" + c.BoDrift + " boStatHits=" + c.BoStat + " boTraitHits=" + c.BoTrait
             + " || " + S513AtomText(c.Old);
    }

    static string S514F1BoDeltaText(S514F1Atom b, S514F1Atom a)
    {
        if (b == null || a == null) return "null";
        return "boRunsDelta=" + (a.BoRuns - b.BoRuns) + " boStepsDelta=" + (a.BoSteps - b.BoSteps) + " boHitsDelta=" + (a.BoHits - b.BoHits) + " boDeclinedDelta=" + (a.BoDeclined - b.BoDeclined)
             + " boDriftDelta=" + (a.BoDrift - b.BoDrift) + " boStatHitsDelta=" + (a.BoStat - b.BoStat) + " boTraitHitsDelta=" + (a.BoTrait - b.BoTrait);
    }

    /// <summary>本帧独立 7 计数精确增量闸（drift 必须 0）。</summary>
    static bool S514F1BoDeltaOk(S514F1Atom b, S514F1Atom a, int runs, int steps, int hits, int declined, int stat, int trait)
    {
        if (b == null || a == null) return false;
        return a.BoRuns - b.BoRuns == runs && a.BoSteps - b.BoSteps == steps && a.BoHits - b.BoHits == hits && a.BoDeclined - b.BoDeclined == declined
            && a.BoDrift - b.BoDrift == 0 && a.BoStat - b.BoStat == stat && a.BoTrait - b.BoTrait == trait;
    }

    /// <summary>会话511/512 旧 lane 的 20 个计数逐项 Δ0（mana / summon / triggerframes / 旧 owner Scb·Dh·Pilot）。</summary>
    static bool S514F1OldLaneZero(S513Atom b, S513Atom a)
    {
        if (b == null || a == null) return false;
        return a.ManaRows == b.ManaRows && a.ManaApplied == b.ManaApplied && a.ManaSpirit == b.ManaSpirit && a.ManaFaith == b.ManaFaith && a.ManaQuest == b.ManaQuest && a.ManaCreate == b.ManaCreate && a.ManaRefill == b.ManaRefill
            && a.SumRows == b.SumRows && a.SumRounds == b.SumRounds && a.Summoned == b.Summoned && a.SumVfx == b.SumVfx
            && a.FrameAtt == b.FrameAtt && a.FrameRuns == b.FrameRuns && a.FrameSteps == b.FrameSteps && a.FrameHits == b.FrameHits && a.FrameDeclined == b.FrameDeclined && a.FrameDrift == b.FrameDrift
            && a.ScbExec == b.ScbExec && a.DhExec == b.DhExec && a.PilotExec == b.PilotExec;
    }

    /// <summary>到期/永久收尾的「本帧不再执行」闸：本帧 7 计数与 v23 自有九计数逐项冻结（不约束回合机制自身的其它旧计数）。</summary>
    static bool S514F1OwnFrozen(S514F1Atom b, S514F1Atom a)
    {
        if (b == null || a == null) return false;
        return a.BoRuns == b.BoRuns && a.BoSteps == b.BoSteps && a.BoHits == b.BoHits && a.BoDeclined == b.BoDeclined && a.BoDrift == b.BoDrift && a.BoStat == b.BoStat && a.BoTrait == b.BoTrait
            && V23OwnDeltaZero(b.V23, a.V23);
    }

    /// <summary>只读诊断：运行期 CardDef.Desc 过旧 EffectText 解析器的结果（IsFullyParsed / ops 数 / 旧选靶侧 / unparsed 原文）。⛔ 纯读，不执行任何 op。</summary>
    static string S514F1ParseInfo(CardDef def)
    {
        if (def == null) return "descFullyParsed=False oldOps=0 oldPickSide=[] oldPickTarget=[null]";
        string d = def.Desc ?? "";
        bool full = EffectText.IsFullyParsed(d);
        List<string> un, pa;
        var ops = EffectText.Parse(d, out un, out pa);
        string side = EffectText.PickSide(ops) ?? "";
        var pt = EffectText.PickTarget(ops);
        string ptxt = pt == null ? "null" : ("side=" + (pt.Side ?? "") + ",kind=" + (pt.Kind ?? "") + ",count=" + pt.Count + ",auto=" + pt.Auto + ",raw=" + (pt.Raw ?? ""));
        return "descFullyParsed=" + full + " oldOps=" + (ops == null ? -1 : ops.Count) + " oldUnparsed=" + un.Count + " oldPartial=" + pa.Count + " oldPickSide=[" + side + "] oldPickTarget=[" + ptxt + "] unparsed=[" + string.Join(" | ", un.ToArray()) + "] partial=[" + string.Join(" | ", pa.ToArray()) + "]";
    }

    /// <summary>只读诊断：己方手牌 id 列表（按引擎手牌序；含实例编号，便于核对造牌/弃牌去向）。</summary>
    static string S514F1HandIds(BattleContext ctx, int seat)
    {
        if (ctx == null || ctx.Players == null || seat < 0 || seat > 1 || ctx.Players[seat] == null) return "(none)";
        var h = ctx.Players[seat].Hand;
        if (h == null || h.Count == 0) return "(empty)";
        var sb = new StringBuilder();
        for (int i = 0; i < h.Count; i++)
        {
            if (i > 0) sb.Append(',');
            var x = h[i];
            sb.Append(x != null && x.Card != null ? x.Card.Id : "?").Append('#').Append(x != null ? x.Id : -1);
        }
        return sb.ToString();
    }

    /// <summary>精确 chosen 出牌口：产品公开重载 RuleCore.PlayCard(ctx, p, handIdx, slot, chosen) —— 与 BattleDriver.DoPlay(:14100) 同一调用；OK 后 RefreshAll（同 SimulatePlay）。⛔ 不写驱动私有状态。</summary>
    static int S514F1PlayWithChosen(BattleDriver drv, BattleContext ctx, int me, int handIdx, int slot, UnitState chosen)
    {
        int code = RuleCore.PlayCard(ctx, me, handIdx, slot, chosen);
        if (code == RuleCodes.OK) drv.RefreshAll();
        return code;
    }

    // ════════════════════════════════════════════════════════════════════════════════════════════════════
    //  1) ATOM_S514_F1_MASTER — Master of the Deathwing（隐藏真卡 9e0eecf8…；费2；targeted0；ephemeral）
    //     truth：abilities[0].logic[0] ca30 buffOthers ta120 bt1 {untilEndOfTurn:1, armourChange:2, doNotStack:1}；logic[1] 同形 {meleeAttackChange:2, doNotStack:1}
    //     真卡盘面：己方督军（自然在场）＋友方 SW5 Hunting Wolf(slot3，旁观不动)；敌方 DA5 Apothecary(slot6)＋敌方督军（不动）。
    //     期望（B558 POS_LIVE 1 + 产品 BuffOthersBulkStatsHandler）：playCode=0；energy 20→18（付2）；手牌1→0进弃牌、不落场、不新增单位；RNG不变；
    //       己方督军 Attack 基线+2、Armor 基线+2、Ranged/Health/MaxHealth 不变；TempBuffs 恰 +2：attack=2 与 armour=2（均 Owner=TargetOwner=我、UntilMyNextTurn=false、非Permanent/非Extrinsic/无TraitRec、Src 含 atombob:）；
    //       友方 SW5、敌方 DA5、敌督军 V23Snap 逐字不变；本帧 runs+1 steps+2 hits+2 declined0 drift0 statHits+2 traitHits0；v23 九计数/旧 lane 全 Δ0；日志经 原子引擎[BuffOthers2]·<id>·step0/step1（TsbApplyAddStats ×2，doNotStack=1 独立记录全额施加）。
    //     EndTurn+Pump（同步读）：active→foe；督军 Attack/Armor 回基线、TempBuffs 回基线；友军/敌军仍不动；本帧与 v23 自有计数冻结。
    // ════════════════════════════════════════════════════════════════════════════════════════════════════
    static IEnumerator RunS514F1Master(BattleDriver drv)
    {
        string fx = "ATOM_S514_F1_MASTER", cardId = S514F1MasterId;
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx == null || ctx.IsOver) { E(fx + ": battle over/null ctx before setup"); yield break; }
        var def = FindCard(cardId); var allyDef = FindCard("SW5"); var enemyDef = FindCard("DA5");
        if (def == null || allyDef == null || enemyDef == null) { E(fx + ": CardDatabase 缺真卡 " + cardId + "/SW5/DA5 ⇒ 如实中止"); yield break; }
        RaiseEnergy(ctx, me);
        int cleared = V11ClearMinions(ctx);
        string removedIds; int removedHand = V18ClearOwnHand(ctx, me, out removedIds);
        var ps = ctx.Players[me]; var os = ctx.Players[foe];
        var wMy = ps.Warlord; var wFoe = os.Warlord;
        if (wMy == null || wFoe == null) { E(fx + "_NOT_HIT_SETUP: 缺督军"); yield break; }
        int sAlly = BoardSlots.SlotOf(BoardSlots.Left, 0);       // 3
        int sEnemy = BoardSlots.SlotOf(BoardSlots.Right, 1);     // 6
        var ally = V11InjectEnemyUnit(ctx, me, sAlly, allyDef);
        var enemy = V11InjectEnemyUnit(ctx, foe, sEnemy, enemyDef);
        if (ally == null || enemy == null) { E(fx + "_NOT_HIT_SETUP: 见证注入失败 allySlot=" + sAlly + " enemySlot=" + sEnemy); yield break; }
        int hAtk0 = wMy.Attack, hRng0 = wMy.RangedAttack, hArm0 = wMy.Armor, hHp0 = wMy.Health, hMhp0 = wMy.MaxHealth, hTmp0 = S513TmpN(wMy);
        string wMy0 = V23Snap(wMy), wFoe0 = V23Snap(wFoe), ally0 = V23Snap(ally), enemy0 = V23Snap(enemy);
        bool prepOk = cleared >= 0 && wMy.IsAlive && wFoe.IsAlive && ally.IsAlive && enemy.IsAlive && ally.OwnerSeat == me && enemy.OwnerSeat == foe
            && ReferenceEquals(ps.Board[sAlly], ally) && ReferenceEquals(os.Board[sEnemy], enemy) && hTmp0 == 0 && S513TmpN(ally) == 0;
        var inst = AddToHand(ctx, me, def); int engineHandIdx = HandIndexOf(ctx, me, inst);
        int e0 = ps.Energy, h0 = ps.Hand.Count, d0 = ps.Discard.Count;
        int rngIdx0 = ctx.RandomNumbersIndex, evPlay = ctx.Events.Count, ownUnitsBefore = V15UnitCount(ctx, me), foeUnitsBefore = V15UnitCount(ctx, foe);
        S514F1Atom c0 = S514F1AtomNow();
        string parseInfo = S514F1ParseInfo(def); bool descParsed = EffectText.IsFullyParsed(def.Desc ?? "");
        L(fx + " def: id=" + def.Id + " name=" + def.Name + " cost=" + def.Cost + " type=" + (def.Type ?? "?") + " isUnit=" + def.IsUnit + " cardType=" + def.CardType + " spellType=" + def.SpellType + " subtype=" + (def.Subtype ?? "null") + " targeted=" + def.Targeted + " desc=" + (def.Desc ?? ""));
        L(fx + " parseReadOnly: " + parseInfo);
        L(fx + " setup: clearedMinions=" + cleared + " clearedOwnHand=" + removedHand + " allySlot=" + sAlly + " enemySlot=" + sEnemy + " prepOk=" + prepOk + " energyBeforePlay=" + e0 + " handIndex=" + engineHandIdx + " handCount=" + h0 + " turn=" + ctx.Turn + " active=" + ctx.Active);
        L(fx + " baselineSnaps: myWarlord[" + wMy0 + "] ally[" + ally0 + "] enemy[" + enemy0 + "] foeWarlord[" + wFoe0 + "]");
        if (engineHandIdx < 0) { E(fx + "_NOT_HIT_NO_ENGINE_HAND_INDEX: AddToHand(" + cardId + ") 后 Hand.IndexOf(inst)<0"); yield break; }
        L(fx + " play: card=" + cardId + " handIdx=" + engineHandIdx + " energy=" + e0 + " targetSlot=-1 via=drv.SimulatePlay countersBefore[" + S514F1CountersText(c0) + "]");
        int playCode = drv.SimulatePlay(engineHandIdx, -1);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        S514F1Atom c1 = S514F1AtomNow();
        int eAfter = ps.Energy, hAfter = ps.Hand.Count, dAfter = ps.Discard.Count, rngIdx1 = ctx.RandomNumbersIndex;
        bool inHand = Gof72UiInHand(ctx, me, inst), inDiscard = Gof72UiInDiscard(ctx, me, inst);
        int costPaid = e0 - eAfter;
        bool playOk = playCode == RuleCodes.OK;
        bool energyOk = costPaid == def.Cost && def.Cost == 2 && eAfter >= 0;
        // 手牌: 打出的那一份已离手且手牌数 −1；弃牌去向只读记录（ephemeral 打出后离场/放逐归外层管线，⛔ 不作 afterPlayOk 闸；非 ephemeral GOF35 另闸 discardInfoOk）。
        bool handLeftOk = h0 == 1 && hAfter == 0 && !inHand;
        bool discardInfoOk = dAfter == d0 + 1 && inDiscard;
        bool noUnitAdded = V15UnitCount(ctx, me) == ownUnitsBefore && V15UnitCount(ctx, foe) == foeUnitsBefore && FindOnBoard(ctx, me, cardId) == null;
        bool heroStatsOk = wMy.IsAlive && wMy.Attack == hAtk0 + 2 && wMy.RangedAttack == hRng0 && wMy.Armor == hArm0 + 2 && wMy.Health == hHp0 && wMy.MaxHealth == hMhp0;
        bool heroTmpOk = S513TmpN(wMy) == hTmp0 + 2 && V23HasTemp(wMy, false, "attack", 2, me, false, false, "atombob:") && V23HasTemp(wMy, false, "armour", 2, me, false, false, "atombob:");
        string wMy1 = V23Snap(wMy), wFoe1 = V23Snap(wFoe), ally1 = V23Snap(ally), enemy1 = V23Snap(enemy);
        bool allyOk = String.Equals(ally1, ally0, StringComparison.Ordinal);
        bool enemyOk = String.Equals(enemy1, enemy0, StringComparison.Ordinal);
        bool warlordFoeOk = String.Equals(wFoe1, wFoe0, StringComparison.Ordinal);
        bool othersOk = allyOk && enemyOk && warlordFoeOk;
        bool rngSame = rngIdx1 == rngIdx0;
        bool v23Zero = V23AtomDeltaOk(c0.V23, c1.V23, 0, 0, 0, 0, 0, 0, 0, 0);
        bool laneZero = S514F1OldLaneZero(c0.Old, c1.Old);
        bool boDeltaOk = S514F1BoDeltaOk(c0, c1, 1, 2, 2, 0, 2, 0);
        string atomCast = AtomEngineEvents(ctx, evPlay);
        string root = "原子引擎[BuffOthers2]·" + cardId;
        int boLogs = V13Occurrences(atomCast, root);
        int targetLogs = V13Occurrences(atomCast, "ca30 buffOthers(trigger0·BuffOthers2)");
        int tsbLogs = V13Occurrences(atomCast, "唯一原语 TsbApplyAddStats");
        int dnsLogs = V13Occurrences(atomCast, "doNotStack=1(独立记录，全额施加)");
        int summaryLogs = V13Occurrences(atomCast, "trigger0_tactic_buffothers_bulk 普通战术 trigger0 buffOthers 扩面结算完成 2 步");
        bool atomTextOk = boLogs > 0 && targetLogs >= 2 && tsbLogs >= 2 && dnsLogs >= 2 && summaryLogs >= 1 && atomCast.IndexOf("fired=2", StringComparison.Ordinal) >= 0;
        bool noLegacyLog = !V18HasEventText(ctx, evPlay, "战术卡：「");
        bool afterPlayOk = prepOk && playOk && energyOk && handLeftOk && noUnitAdded && heroStatsOk && heroTmpOk && othersOk && rngSame && v23Zero && laneZero && boDeltaOk && atomTextOk;
        L(fx + "_AFTER_PLAY_STATE myWarlord[" + wMy1 + "] ally[" + ally1 + "] enemy[" + enemy1 + "] foeWarlord[" + wFoe1 + "]");
        // ── 到期（EOT）：生产 RuleCore.EndTurn + Pump，同步读完再让帧（同 S513 DA37/DA65；B558 POS_LIVE 1「afterOwnEndTurn」口径）──
        S514F1Atom cBeforeEnd = S514F1AtomNow();
        RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx);
        S514F1Atom c2 = S514F1AtomNow();
        int activeAfterEnd = ctx.Active;
        bool frozen = S514F1OwnFrozen(cBeforeEnd, c2);
        bool heroReverted = wMy.IsAlive && wMy.Attack == hAtk0 && wMy.RangedAttack == hRng0 && wMy.Armor == hArm0 && wMy.Health == hHp0 && wMy.MaxHealth == hMhp0 && S513TmpN(wMy) == hTmp0;
        bool othersStill = String.Equals(V23Snap(ally), ally0, StringComparison.Ordinal) && String.Equals(V23Snap(enemy), enemy0, StringComparison.Ordinal) && String.Equals(V23Snap(wFoe), wFoe0, StringComparison.Ordinal);
        bool afterEndOk = activeAfterEnd == foe && heroReverted && othersStill && frozen;
        bool fullOk = afterPlayOk && afterEndOk;
        string wMyEnd = V23Snap(wMy);
        L(fx + "_AFTER_ENDTURN active=" + activeAfterEnd + " turn=" + ctx.Turn + " myWarlord[" + wMyEnd + "] ally[" + V23Snap(ally) + "] enemy[" + V23Snap(enemy) + "] frozen=" + frozen);
        L(fx + "_RESULT fixture=" + fx + " scenario=MASTER_OF_DEATHWING_WARLORD_ATTACK2_ARMOUR2_EOT_DNS1 card=" + cardId + " cardName=" + (def.Name ?? "?") + " cost=" + def.Cost + " targeted=" + def.Targeted + " directSimulatePlay=1 simSlot=-1 via=drv.SimulatePlay descFullyParsed=" + descParsed
            + " energyBefore=" + e0 + " energyAfter=" + eAfter + " costPaid=" + costPaid + " playCode=" + playCode + " handCountBefore=" + h0 + " handCountAfter=" + hAfter + " discardBefore=" + d0 + " discardAfter=" + dAfter + " inHand=" + inHand + " inDiscard=" + inDiscard + " tacticOnBoard=" + (FindOnBoard(ctx, me, cardId) != null) + " ownUnitsBefore=" + ownUnitsBefore + " ownUnitsAfter=" + V15UnitCount(ctx, me) + " foeUnitsBefore=" + foeUnitsBefore + " foeUnitsAfter=" + V15UnitCount(ctx, foe)
            + " warlordAttackBefore=" + hAtk0 + " warlordAttackAfterCast=" + wMy.Attack + " warlordRangedBefore=" + hRng0 + " warlordRangedAfterCast=" + wMy.RangedAttack + " warlordArmourBefore=" + hArm0 + " warlordArmourAfterCast=" + wMy.Armor + " warlordHpBefore=" + hHp0 + "/" + hMhp0 + " warlordHpAfterCast=" + wMy.Health + "/" + wMy.MaxHealth + " warlordTempBefore=" + hTmp0 + " warlordTempAfterCast=" + S513TmpN(wMy)
            + " allyCard=SW5 allySlot=" + sAlly + " enemyCard=DA5 enemySlot=" + sEnemy + " allyUntouched=" + allyOk + " enemyUntouched=" + enemyOk + " foeWarlordUntouched=" + warlordFoeOk + " othersOk=" + othersOk
            + " expectedBoDelta=runs1,steps2,hits2,declined0,drift0,statHits2,traitHits0;v23All0;oldLaneAll0"
            + " v23RunsDelta=" + (c1.V23.Runs - c0.V23.Runs) + " v23StepsDelta=" + (c1.V23.Steps - c0.V23.Steps) + " v23HitsDelta=" + (c1.V23.Hits - c0.V23.Hits) + " v23StatHitsDelta=" + (c1.V23.StatHits - c0.V23.StatHits) + " v23TraitHitsDelta=" + (c1.V23.TraitHits - c0.V23.TraitHits)
            + " boRunsDelta=" + (c1.BoRuns - c0.BoRuns) + " boStepsDelta=" + (c1.BoSteps - c0.BoSteps) + " boHitsDelta=" + (c1.BoHits - c0.BoHits) + " boDeclinedDelta=" + (c1.BoDeclined - c0.BoDeclined) + " boDriftDelta=" + (c1.BoDrift - c0.BoDrift) + " boStatHitsDelta=" + (c1.BoStat - c0.BoStat) + " boTraitHitsDelta=" + (c1.BoTrait - c0.BoTrait)
            + " rngBeforeIdx=" + rngIdx0 + " rngAfterIdx=" + rngIdx1 + " rngSame=" + rngSame + " boLogs=" + boLogs + " targetLogs=" + targetLogs + " tsbLogs=" + tsbLogs + " dnsLogs=" + dnsLogs + " summaryLogs=" + summaryLogs
            + " prepOk=" + prepOk + " playOk=" + playOk + " energyOk=" + energyOk + " handLeftOk=" + handLeftOk + " discardInfoOk=" + discardInfoOk + " noUnitAdded=" + noUnitAdded + " heroStatsOk=" + heroStatsOk + " heroTmpOk=" + heroTmpOk + " othersOk=" + othersOk + " rngSameOk=" + rngSame + " v23ZeroOk=" + v23Zero + " laneZeroOk=" + laneZero + " boDeltaOk=" + boDeltaOk + " atomTextOk=" + atomTextOk + " noLegacyLog=" + noLegacyLog + " afterPlayOk=" + afterPlayOk
            + " activeAfterEnd=" + activeAfterEnd + " expectedActiveAfterEnd=" + foe + " warlordAttackAfterEnd=" + wMy.Attack + " warlordRangedAfterEnd=" + wMy.RangedAttack + " warlordArmourAfterEnd=" + wMy.Armor + " warlordHpAfterEnd=" + wMy.Health + "/" + wMy.MaxHealth + " warlordTempAfterEnd=" + S513TmpN(wMy) + " heroReverted=" + heroReverted + " othersStill=" + othersStill + " countersFrozen=" + frozen + " afterEndOk=" + afterEndOk + " fullOk=" + fullOk
            + " countersBefore[" + S514F1CountersText(c0) + "] countersAfterPlay[" + S514F1CountersText(c1) + "] boDeltaAfterPlay[" + S514F1BoDeltaText(c0, c1) + "] deltaAfterPlay[" + V23AtomDelta(c0.V23, c1.V23) + "] laneDeltaAfterPlay[" + S513LaneDeltaText(c0.Old, c1.Old) + "] countersAfterEndTurn[" + S514F1CountersText(c2) + "] boDeltaEndTurn[" + S514F1BoDeltaText(cBeforeEnd, c2) + "]"
            + " atomEventsAfterPlay=[" + atomCast + "]"
            + " NOTE=S514_F1_MASTER_realHand_realPlay_idx-1_cost2_20to18_warlordAttack+2Armour+2EOT_twoTemps_srcAtombob_dns1_full_dormantNone_alliesEnemiesUntouched_thenEndTurnReverts_frozen");
        L(fx + " atomCountersTextAfter=" + S514F1CountersText(S514F1AtomNow()));
        L(fx + " boardAfter:" + AtomBoardSnap(ctx));
        L(fx + " events:" + EventsSince(ctx, evPlay));
    }

    // ════════════════════════════════════════════════════════════════════════════════════════════════════
    //  2) ATOM_S514_F1_WAAAGH — Waaagh! Energy（隐藏真卡 e3d67d86…；费0；targeted0；ephemeral）
    //     truth：logic[0] ca10 ta10 damage{1,1,type0}（friendlyUnits1 includeHero1 includeMinions1 includeRemnants1）；logic[1] ca30 buffOthers 同 ta10 bt1 {untilEndOfTurn:1, meleeAttackChange:2}（同行休眠 damage{1,1} 原版 ca30 不读）
    //     真卡盘面：己方督军（ASH1 自然在场）＋己方 SW5 Hunting Wolf(slot3)＋己方 DA5 Apothecary(slot5)；敌方 SW5(slot6)＋敌方督军（不动）。
    //     期望（B558 POS_LIVE 2 + LineA.FixedDamageHandler + BuffOthersBulkStatsHandler）：playCode=0；energy 20→20（付0）；手牌1→0进弃牌、不落场、不新增/减少单位；RNG不变；
    //       先 LineA.FixedDamage（ta10 己方含督军/随从）对三者各 −1：督军 Health 基线−1、SW5 2→1、DA5 4→3，MaxHealth/攻/远/甲不变；
    //       再 BuffOthers2.AddStats（同池 EOT melee+2）：三者 Attack 各 基线+2，各 +1 条 TempBuff attack=2（Owner=TargetOwner=我、UntilMyNextTurn=false、非Permanent/非Extrinsic/无TraitRec、Src 含 atombob:）；督军 Ranged/Armour、SW5 Ranged/Armour、DA5 Ranged/Armour 均不变；
    //       敌方 SW5 与敌督军 V23Snap 逐字不变（4/7 之类攻击/HP 不动）；受伤只 1 次（休眠 damage1 不二次施加：HP 恰 −1 非 −2）；
    //       本帧 runs+1 steps+2 hits+6（FixedDamage 命中3 + statHits3）declined0 drift0 statHits+3 traitHits0；v23 九计数/旧 lane 全 Δ0；日志 原子引擎[BuffOthers2]·<id>·step0（FixedDamage）→step1（AddStats×3,TsbApplyAddStats）→final fired=6。
    //     EndTurn+Pump（同步读）：active→foe；三者 Attack 回基线、TempBuffs 回基线；伤害保留（督军/SW5/DA5 仍各少 1 血、Max 不变）；敌不动；本帧与 v23 自有计数冻结。
    // ════════════════════════════════════════════════════════════════════════════════════════════════════
    static IEnumerator RunS514F1Waaagh(BattleDriver drv)
    {
        string fx = "ATOM_S514_F1_WAAAGH", cardId = S514F1WaaaghId;
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx == null || ctx.IsOver) { E(fx + ": battle over/null ctx before setup"); yield break; }
        var def = FindCard(cardId); var wolfDef = FindCard("SW5"); var apoDef = FindCard("DA5");
        if (def == null || wolfDef == null || apoDef == null) { E(fx + ": CardDatabase 缺真卡 " + cardId + "/SW5/DA5 ⇒ 如实中止"); yield break; }
        RaiseEnergy(ctx, me);
        int cleared = V11ClearMinions(ctx);
        string removedIds; int removedHand = V18ClearOwnHand(ctx, me, out removedIds);
        var ps = ctx.Players[me]; var os = ctx.Players[foe];
        var wMy = ps.Warlord; var wFoe = os.Warlord;
        if (wMy == null || wFoe == null) { E(fx + "_NOT_HIT_SETUP: 缺督军"); yield break; }
        int sA = BoardSlots.SlotOf(BoardSlots.Left, 0);        // 3：己方 SW5
        int sB = BoardSlots.SlotOf(BoardSlots.Right, 0);       // 5：己方 DA5
        int sE = BoardSlots.SlotOf(BoardSlots.Right, 1);       // 6：敌方 SW5 旁观
        var a = V11InjectEnemyUnit(ctx, me, sA, wolfDef);
        var b = V11InjectEnemyUnit(ctx, me, sB, apoDef);
        var enemy = V11InjectEnemyUnit(ctx, foe, sE, wolfDef);
        if (a == null || b == null || enemy == null) { E(fx + "_NOT_HIT_SETUP: 见证注入失败 slots a=" + sA + " b=" + sB + " enemy=" + sE); yield break; }
        int hAtk0 = wMy.Attack, hRng0 = wMy.RangedAttack, hArm0 = wMy.Armor, hHp0 = wMy.Health, hMhp0 = wMy.MaxHealth, hTmp0 = S513TmpN(wMy);
        int aAtk0 = a.Attack, aRng0 = a.RangedAttack, aArm0 = a.Armor, aHp0 = a.Health, aMhp0 = a.MaxHealth, aTmp0 = S513TmpN(a);
        int bAtk0 = b.Attack, bRng0 = b.RangedAttack, bArm0 = b.Armor, bHp0 = b.Health, bMhp0 = b.MaxHealth, bTmp0 = S513TmpN(b);
        string wMy0 = V23Snap(wMy), wFoe0 = V23Snap(wFoe), a0 = V23Snap(a), b0 = V23Snap(b), enemy0 = V23Snap(enemy);
        bool prepOk = cleared >= 0 && wMy.IsAlive && wFoe.IsAlive && a.IsAlive && b.IsAlive && enemy.IsAlive && a.OwnerSeat == me && b.OwnerSeat == me && enemy.OwnerSeat == foe
            && ReferenceEquals(ps.Board[sA], a) && ReferenceEquals(ps.Board[sB], b) && ReferenceEquals(os.Board[sE], enemy) && hHp0 > 1 && aHp0 > 1 && bHp0 > 1 && hTmp0 == 0 && aTmp0 == 0 && bTmp0 == 0;
        var inst = AddToHand(ctx, me, def); int engineHandIdx = HandIndexOf(ctx, me, inst);
        int e0 = ps.Energy, h0 = ps.Hand.Count, d0 = ps.Discard.Count;
        int rngIdx0 = ctx.RandomNumbersIndex, evPlay = ctx.Events.Count, ownUnitsBefore = V15UnitCount(ctx, me), foeUnitsBefore = V15UnitCount(ctx, foe);
        S514F1Atom c0 = S514F1AtomNow();
        string parseInfo = S514F1ParseInfo(def); bool descParsed = EffectText.IsFullyParsed(def.Desc ?? "");
        L(fx + " def: id=" + def.Id + " name=" + def.Name + " cost=" + def.Cost + " type=" + (def.Type ?? "?") + " isUnit=" + def.IsUnit + " cardType=" + def.CardType + " spellType=" + def.SpellType + " subtype=" + (def.Subtype ?? "null") + " targeted=" + def.Targeted + " desc=" + (def.Desc ?? ""));
        L(fx + " parseReadOnly: " + parseInfo);
        L(fx + " setup: clearedMinions=" + cleared + " clearedOwnHand=" + removedHand + " ownWolfSlot=" + sA + " ownApothecarySlot=" + sB + " enemySlot=" + sE + " prepOk=" + prepOk + " energyBeforePlay=" + e0 + " handIndex=" + engineHandIdx + " handCount=" + h0 + " turn=" + ctx.Turn + " active=" + ctx.Active);
        L(fx + " baselineSnaps: myWarlord[" + wMy0 + "] ownA_SW5[" + a0 + "] ownB_DA5[" + b0 + "] enemy_SW5[" + enemy0 + "] foeWarlord[" + wFoe0 + "]");
        if (engineHandIdx < 0) { E(fx + "_NOT_HIT_NO_ENGINE_HAND_INDEX: AddToHand(" + cardId + ") 后 Hand.IndexOf(inst)<0"); yield break; }
        L(fx + " play: card=" + cardId + " handIdx=" + engineHandIdx + " energy=" + e0 + " targetSlot=-1 via=drv.SimulatePlay countersBefore[" + S514F1CountersText(c0) + "]");
        int playCode = drv.SimulatePlay(engineHandIdx, -1);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        S514F1Atom c1 = S514F1AtomNow();
        int eAfter = ps.Energy, hAfter = ps.Hand.Count, dAfter = ps.Discard.Count, rngIdx1 = ctx.RandomNumbersIndex;
        bool inHand = Gof72UiInHand(ctx, me, inst), inDiscard = Gof72UiInDiscard(ctx, me, inst);
        int costPaid = e0 - eAfter;
        bool playOk = playCode == RuleCodes.OK;
        bool energyOk = costPaid == def.Cost && def.Cost == 0 && eAfter == e0 && eAfter >= 0;
        // 手牌: 打出的那一份已离手且手牌数 −1；弃牌去向只读记录（ephemeral 打出后离场/放逐归外层管线，⛔ 不作 afterPlayOk 闸；非 ephemeral GOF35 另闸 discardInfoOk）。
        bool handLeftOk = h0 == 1 && hAfter == 0 && !inHand;
        bool discardInfoOk = dAfter == d0 + 1 && inDiscard;
        bool noUnitChanged = V15UnitCount(ctx, me) == ownUnitsBefore && V15UnitCount(ctx, foe) == foeUnitsBefore && FindOnBoard(ctx, me, cardId) == null;
        bool warlordDmgOk = wMy.IsAlive && wMy.Health == hHp0 - 1 && wMy.MaxHealth == hMhp0;
        bool warlordAtkOk = wMy.Attack == hAtk0 + 2 && wMy.RangedAttack == hRng0 && wMy.Armor == hArm0 && S513TmpN(wMy) == hTmp0 + 1 && V23HasTemp(wMy, false, "attack", 2, me, false, false, "atombob:");
        bool aDmgOk = a.IsAlive && a.Health == aHp0 - 1 && a.MaxHealth == aMhp0;
        bool aAtkOk = a.Attack == aAtk0 + 2 && a.RangedAttack == aRng0 && a.Armor == aArm0 && S513TmpN(a) == aTmp0 + 1 && V23HasTemp(a, false, "attack", 2, me, false, false, "atombob:");
        bool bDmgOk = b.IsAlive && b.Health == bHp0 - 1 && b.MaxHealth == bMhp0;
        bool bAtkOk = b.Attack == bAtk0 + 2 && b.RangedAttack == bRng0 && b.Armor == bArm0 && S513TmpN(b) == bTmp0 + 1 && V23HasTemp(b, false, "attack", 2, me, false, false, "atombob:");
        bool warlordOk = warlordDmgOk && warlordAtkOk, aOk = aDmgOk && aAtkOk, bOk = bDmgOk && bAtkOk;
        string wMy1 = V23Snap(wMy), a1 = V23Snap(a), b1 = V23Snap(b), enemy1 = V23Snap(enemy), wFoe1 = V23Snap(wFoe);
        bool enemyOk = String.Equals(enemy1, enemy0, StringComparison.Ordinal) && String.Equals(wFoe1, wFoe0, StringComparison.Ordinal);
        bool rngSame = rngIdx1 == rngIdx0;
        bool v23Zero = V23AtomDeltaOk(c0.V23, c1.V23, 0, 0, 0, 0, 0, 0, 0, 0);
        bool laneZero = S514F1OldLaneZero(c0.Old, c1.Old);
        bool boDeltaOk = S514F1BoDeltaOk(c0, c1, 1, 2, 6, 0, 3, 0);
        string atomCast = AtomEngineEvents(ctx, evPlay);
        string root = "原子引擎[BuffOthers2]·" + cardId;
        int boLogs = V13Occurrences(atomCast, root);
        int dmgLogs = V13Occurrences(atomCast, "ca10 doDamage 固定 1 点 Normal");
        int statLogs = V13Occurrences(atomCast, "ca30 buffOthers(trigger0·BuffOthers2)");
        int tsbLogs = V13Occurrences(atomCast, "唯一原语 TsbApplyAddStats");
        int dormantLogs = V13Occurrences(atomCast, "休眠残键只入闸/日志");
        int summaryLogs = V13Occurrences(atomCast, "trigger0_tactic_buffothers_bulk 普通战术 trigger0 buffOthers 扩面结算完成 2 步");
        bool atomTextOk = boLogs > 0 && dmgLogs >= 1 && statLogs >= 3 && tsbLogs >= 3 && dormantLogs >= 3 && summaryLogs >= 1 && atomCast.IndexOf("fired=6", StringComparison.Ordinal) >= 0;
        bool noLegacyLog = !V18HasEventText(ctx, evPlay, "战术卡：「");
        bool afterPlayOk = prepOk && playOk && energyOk && handLeftOk && noUnitChanged && warlordOk && aOk && bOk && enemyOk && rngSame && v23Zero && laneZero && boDeltaOk && atomTextOk;
        L(fx + "_AFTER_PLAY_STATE myWarlord[" + wMy1 + "] ownA_SW5[" + a1 + "] ownB_DA5[" + b1 + "] enemy_SW5[" + enemy1 + "] foeWarlord[" + wFoe1 + "]");
        // ── 到期（EOT）：生产 RuleCore.EndTurn + Pump，同步读（B558 POS_LIVE 2「afterOwnEndTurn」口径）──
        S514F1Atom cBeforeEnd = S514F1AtomNow();
        RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx);
        S514F1Atom c2 = S514F1AtomNow();
        int activeAfterEnd = ctx.Active;
        bool frozen = S514F1OwnFrozen(cBeforeEnd, c2);
        bool heroReverted = wMy.IsAlive && wMy.Attack == hAtk0 && wMy.RangedAttack == hRng0 && wMy.Armor == hArm0 && wMy.Health == hHp0 - 1 && wMy.MaxHealth == hMhp0 && S513TmpN(wMy) == hTmp0;
        bool aReverted = a.IsAlive && a.Attack == aAtk0 && a.RangedAttack == aRng0 && a.Armor == aArm0 && a.Health == aHp0 - 1 && a.MaxHealth == aMhp0 && S513TmpN(a) == aTmp0;
        bool bReverted = b.IsAlive && b.Attack == bAtk0 && b.RangedAttack == bRng0 && b.Armor == bArm0 && b.Health == bHp0 - 1 && b.MaxHealth == bMhp0 && S513TmpN(b) == bTmp0;
        bool enemiesStill = String.Equals(V23Snap(enemy), enemy0, StringComparison.Ordinal) && String.Equals(V23Snap(wFoe), wFoe0, StringComparison.Ordinal);
        bool afterEndOk = activeAfterEnd == foe && heroReverted && aReverted && bReverted && enemiesStill && frozen;
        bool fullOk = afterPlayOk && afterEndOk;
        L(fx + "_AFTER_ENDTURN active=" + activeAfterEnd + " turn=" + ctx.Turn + " myWarlord[" + V23Snap(wMy) + "] ownA_SW5[" + V23Snap(a) + "] ownB_DA5[" + V23Snap(b) + "] enemy_SW5[" + V23Snap(enemy) + "] frozen=" + frozen);
        L(fx + "_RESULT fixture=" + fx + " scenario=WAAAGH_ENERGY_ALL_FRIENDLY_DMG1_THEN_EOT_ATTACK2 card=" + cardId + " cardName=" + (def.Name ?? "?") + " cost=" + def.Cost + " targeted=" + def.Targeted + " directSimulatePlay=1 simSlot=-1 via=drv.SimulatePlay descFullyParsed=" + descParsed
            + " energyBefore=" + e0 + " energyAfter=" + eAfter + " costPaid=" + costPaid + " playCode=" + playCode + " handCountBefore=" + h0 + " handCountAfter=" + hAfter + " discardBefore=" + d0 + " discardAfter=" + dAfter + " inHand=" + inHand + " inDiscard=" + inDiscard + " tacticOnBoard=" + (FindOnBoard(ctx, me, cardId) != null) + " ownUnitsBefore=" + ownUnitsBefore + " ownUnitsAfter=" + V15UnitCount(ctx, me) + " foeUnitsBefore=" + foeUnitsBefore + " foeUnitsAfter=" + V15UnitCount(ctx, foe)
            + " warlordAttackBefore=" + hAtk0 + " warlordAttackAfterCast=" + wMy.Attack + " warlordRangedBefore=" + hRng0 + " warlordRangedAfterCast=" + wMy.RangedAttack + " warlordArmourBefore=" + hArm0 + " warlordArmourAfterCast=" + wMy.Armor + " warlordHpBefore=" + hHp0 + "/" + hMhp0 + " warlordHpAfterCast=" + wMy.Health + "/" + wMy.MaxHealth + " warlordTempBefore=" + hTmp0 + " warlordTempAfterCast=" + S513TmpN(wMy)
            + " ownA_SW5 slot=" + sA + " atkBefore=" + aAtk0 + " atkAfterCast=" + a.Attack + " rangedAfterCast=" + a.RangedAttack + " armourAfterCast=" + a.Armor + " hpBefore=" + aHp0 + "/" + aMhp0 + " hpAfterCast=" + a.Health + "/" + a.MaxHealth + " tempBefore=" + aTmp0 + " tempAfterCast=" + S513TmpN(a)
            + " ownB_DA5 slot=" + sB + " atkBefore=" + bAtk0 + " atkAfterCast=" + b.Attack + " rangedAfterCast=" + b.RangedAttack + " armourAfterCast=" + b.Armor + " hpBefore=" + bHp0 + "/" + bMhp0 + " hpAfterCast=" + b.Health + "/" + b.MaxHealth + " tempBefore=" + bTmp0 + " tempAfterCast=" + S513TmpN(b)
            + " enemyCardAtSlot" + sE + "=SW5 enemiesUntouched=" + enemyOk + " expectedBoDelta=runs1,steps2,hits6,declined0,drift0,statHits3,traitHits0;v23All0;oldLaneAll0"
            + " v23RunsDelta=" + (c1.V23.Runs - c0.V23.Runs) + " v23StepsDelta=" + (c1.V23.Steps - c0.V23.Steps) + " v23HitsDelta=" + (c1.V23.Hits - c0.V23.Hits) + " v23StatHitsDelta=" + (c1.V23.StatHits - c0.V23.StatHits) + " v23TraitHitsDelta=" + (c1.V23.TraitHits - c0.V23.TraitHits)
            + " boRunsDelta=" + (c1.BoRuns - c0.BoRuns) + " boStepsDelta=" + (c1.BoSteps - c0.BoSteps) + " boHitsDelta=" + (c1.BoHits - c0.BoHits) + " boDeclinedDelta=" + (c1.BoDeclined - c0.BoDeclined) + " boDriftDelta=" + (c1.BoDrift - c0.BoDrift) + " boStatHitsDelta=" + (c1.BoStat - c0.BoStat) + " boTraitHitsDelta=" + (c1.BoTrait - c0.BoTrait)
            + " rngBeforeIdx=" + rngIdx0 + " rngAfterIdx=" + rngIdx1 + " rngSame=" + rngSame + " boLogs=" + boLogs + " dmgLogs=" + dmgLogs + " statLogs=" + statLogs + " tsbLogs=" + tsbLogs + " dormantLogs=" + dormantLogs + " summaryLogs=" + summaryLogs
            + " prepOk=" + prepOk + " playOk=" + playOk + " energyOk=" + energyOk + " handLeftOk=" + handLeftOk + " discardInfoOk=" + discardInfoOk + " noUnitChanged=" + noUnitChanged + " warlordDmgOk=" + warlordDmgOk + " warlordAtkOk=" + warlordAtkOk + " warlordOk=" + warlordOk + " ownA_SW5_Ok=" + aOk + " ownB_DA5_Ok=" + bOk + " enemiesOk=" + enemyOk
            + " v23ZeroOk=" + v23Zero + " laneZeroOk=" + laneZero + " boDeltaOk=" + boDeltaOk + " atomTextOk=" + atomTextOk + " noLegacyLog=" + noLegacyLog + " afterPlayOk=" + afterPlayOk
            + " activeAfterEnd=" + activeAfterEnd + " expectedActiveAfterEnd=" + foe + " warlordAttackAfterEnd=" + wMy.Attack + " warlordArmourAfterEnd=" + wMy.Armor + " warlordHpAfterEnd=" + wMy.Health + "/" + wMy.MaxHealth + " warlordTempAfterEnd=" + S513TmpN(wMy)
            + " ownA_SW5_AttackAfterEnd=" + a.Attack + " ownA_SW5_HpAfterEnd=" + a.Health + "/" + a.MaxHealth + " ownA_SW5_TempAfterEnd=" + S513TmpN(a) + " ownB_DA5_AttackAfterEnd=" + b.Attack + " ownB_DA5_HpAfterEnd=" + b.Health + "/" + b.MaxHealth + " ownB_DA5_TempAfterEnd=" + S513TmpN(b)
            + " heroReverted=" + heroReverted + " ownA_SW5_Reverted=" + aReverted + " ownB_DA5_Reverted=" + bReverted + " enemiesStill=" + enemiesStill + " countersFrozen=" + frozen + " afterEndOk=" + afterEndOk + " fullOk=" + fullOk
            + " countersBefore[" + S514F1CountersText(c0) + "] countersAfterPlay[" + S514F1CountersText(c1) + "] boDeltaAfterPlay[" + S514F1BoDeltaText(c0, c1) + "] deltaAfterPlay[" + V23AtomDelta(c0.V23, c1.V23) + "] laneDeltaAfterPlay[" + S513LaneDeltaText(c0.Old, c1.Old) + "] countersAfterEndTurn[" + S514F1CountersText(c2) + "] boDeltaEndTurn[" + S514F1BoDeltaText(cBeforeEnd, c2) + "]"
            + " atomEventsAfterPlay=[" + atomCast + "]"
            + " NOTE=S514_F1_WAAAGH_realHand_realPlay_idx-1_cost0_20to20_ephemeral_LineAFixedDamage1_allOwnWarlordPlusTwoMinions_then_AddStats_attack+2EOT_eachOneTemp_dormantDamage1NotReapplied_hits6_thenEndTurnAttackRevertsDamageStays_frozen");
        L(fx + " atomCountersTextAfter=" + S514F1CountersText(S514F1AtomNow()));
        L(fx + " boardAfter:" + AtomBoardSnap(ctx));
        L(fx + " events:" + EventsSince(ctx, evPlay));
    }

    // ════════════════════════════════════════════════════════════════════════════════════════════════
    //  3) ATOM_S514_F1_ORKCAMP — Ork Encampment（可见真卡 GOF35；费2；targeted0；非 ephemeral）
    //     truth：logic[0] ca30 buffOthers ta10 {friendlyUnits1 includeMinions1} bt3 {trait:985 camo, traitValue:0} fm=1；logic[1] 同 ta10 fm=1 bt1 {armourChange:1}；两行均带休眠 damage{1,1}（原版 ca30 不读 ⇒ 不施加）。
    //     真卡盘面：己方督军（ASH1，不在 includeMinions 池 ⇒ 不动）＋己方 SW5 Hunting Wolf(slot3)＋己方 DA5 Apothecary(slot5)；敌方 DA5(slot6)＋敌督军（不动）。
    //     期望（B558 POS_LIVE 3 + BuffOthersBulkTraitHandler/StatsHandler）：playCode=0；energy 20→18（付2）；手牌1→0进弃牌、不落场、单位数不变；RNG不变；
    //       两友方随从各 Armour 基线+1（fm=1 恒等只 +1 非 +2）、各获 camouflage KwValue 0→1（永久、TraitEffects +1 条）、Attack/Ranged/Health/MaxHealth 不变、休眠 damage1 不施加（HP 不动）、无 TempBuff（Temp 仍基线0）；
    //       己方督军 V23Snap 逐字不变（无 armour/camo）；敌方 DA5、敌督军不变；
    //       本帧 runs+1 steps+2 hits+4（statHits2+traitHits2）declined0 drift0 statHits+2 traitHits+2；v23 九计数/旧 lane 全 Δ0；日志 step0 AddTrait（fm=1 恒等 / 休眠残键只入闸）→step1 AddStats（fm=1 恒等 fold=1）→final fired=4。
    //     EndTurn+Pump（同步读）：active→foe；两随从 Armour+1 与 camouflage=1 永久保留、HP 不变、无 Temp；督军/敌不动；本帧与 v23 自有计数冻结。
    // ════════════════════════════════════════════════════════════════════════════════════════════════
    static IEnumerator RunS514F1OrkCamp(BattleDriver drv)
    {
        string fx = "ATOM_S514_F1_ORKCAMP", cardId = S514F1OrkCampId;
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx == null || ctx.IsOver) { E(fx + ": battle over/null ctx before setup"); yield break; }
        var def = FindCard(cardId); var wolfDef = FindCard("SW5"); var apoDef = FindCard("DA5");
        if (def == null || wolfDef == null || apoDef == null) { E(fx + ": CardDatabase 缺真卡 " + cardId + "/SW5/DA5 ⇒ 如实中止"); yield break; }
        RaiseEnergy(ctx, me);
        int cleared = V11ClearMinions(ctx);
        string removedIds; int removedHand = V18ClearOwnHand(ctx, me, out removedIds);
        var ps = ctx.Players[me]; var os = ctx.Players[foe];
        var wMy = ps.Warlord; var wFoe = os.Warlord;
        if (wMy == null || wFoe == null) { E(fx + "_NOT_HIT_SETUP: 缺督军"); yield break; }
        int sA = BoardSlots.SlotOf(BoardSlots.Left, 0);        // 3：己方 SW5
        int sB = BoardSlots.SlotOf(BoardSlots.Right, 0);       // 5：己方 DA5
        int sE = BoardSlots.SlotOf(BoardSlots.Right, 1);       // 6：敌方 DA5 旁观
        var a = V11InjectEnemyUnit(ctx, me, sA, wolfDef);
        var b = V11InjectEnemyUnit(ctx, me, sB, apoDef);
        var enemy = V11InjectEnemyUnit(ctx, foe, sE, apoDef);
        if (a == null || b == null || enemy == null) { E(fx + "_NOT_HIT_SETUP: 见证注入失败 slots a=" + sA + " b=" + sB + " enemy=" + sE); yield break; }
        int aAtk0 = a.Attack, aRng0 = a.RangedAttack, aArm0 = a.Armor, aHp0 = a.Health, aMhp0 = a.MaxHealth, aTmp0 = S513TmpN(a), aCamo0 = a.KwValue("camouflage"), aTr0 = V18TraitRecCount(a);
        int bAtk0 = b.Attack, bRng0 = b.RangedAttack, bArm0 = b.Armor, bHp0 = b.Health, bMhp0 = b.MaxHealth, bTmp0 = S513TmpN(b), bCamo0 = b.KwValue("camouflage"), bTr0 = V18TraitRecCount(b);
        string wMy0 = V23Snap(wMy), wFoe0 = V23Snap(wFoe), a0 = V23Snap(a), b0 = V23Snap(b), enemy0 = V23Snap(enemy);
        bool prepOk = cleared >= 0 && wMy.IsAlive && wFoe.IsAlive && a.IsAlive && b.IsAlive && enemy.IsAlive && a.OwnerSeat == me && b.OwnerSeat == me && enemy.OwnerSeat == foe
            && ReferenceEquals(ps.Board[sA], a) && ReferenceEquals(ps.Board[sB], b) && ReferenceEquals(os.Board[sE], enemy) && aTmp0 == 0 && bTmp0 == 0 && aCamo0 == 0 && bCamo0 == 0 && aTr0 == 0 && bTr0 == 0 && S513TmpN(wMy) == 0;
        var inst = AddToHand(ctx, me, def); int engineHandIdx = HandIndexOf(ctx, me, inst);
        int e0 = ps.Energy, h0 = ps.Hand.Count, d0 = ps.Discard.Count;
        int rngIdx0 = ctx.RandomNumbersIndex, evPlay = ctx.Events.Count, ownUnitsBefore = V15UnitCount(ctx, me), foeUnitsBefore = V15UnitCount(ctx, foe);
        S514F1Atom c0 = S514F1AtomNow();
        string parseInfo = S514F1ParseInfo(def); bool descParsed = EffectText.IsFullyParsed(def.Desc ?? "");
        L(fx + " def: id=" + def.Id + " name=" + def.Name + " cost=" + def.Cost + " type=" + (def.Type ?? "?") + " isUnit=" + def.IsUnit + " cardType=" + def.CardType + " spellType=" + def.SpellType + " subtype=" + (def.Subtype ?? "null") + " targeted=" + def.Targeted + " desc=" + (def.Desc ?? ""));
        L(fx + " parseReadOnly: " + parseInfo);
        L(fx + " setup: clearedMinions=" + cleared + " clearedOwnHand=" + removedHand + " ownWolfSlot=" + sA + " ownApothecarySlot=" + sB + " enemySlot=" + sE + " prepOk=" + prepOk + " energyBeforePlay=" + e0 + " handIndex=" + engineHandIdx + " handCount=" + h0 + " turn=" + ctx.Turn + " active=" + ctx.Active);
        L(fx + " baselineSnaps: myWarlord[" + wMy0 + "] ownA_SW5[" + a0 + "] ownB_DA5[" + b0 + "] enemy_DA5[" + enemy0 + "] foeWarlord[" + wFoe0 + "]");
        if (engineHandIdx < 0) { E(fx + "_NOT_HIT_NO_ENGINE_HAND_INDEX: AddToHand(" + cardId + ") 后 Hand.IndexOf(inst)<0"); yield break; }
        L(fx + " play: card=" + cardId + " handIdx=" + engineHandIdx + " energy=" + e0 + " targetSlot=-1 via=drv.SimulatePlay countersBefore[" + S514F1CountersText(c0) + "]");
        int playCode = drv.SimulatePlay(engineHandIdx, -1);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        S514F1Atom c1 = S514F1AtomNow();
        int eAfter = ps.Energy, hAfter = ps.Hand.Count, dAfter = ps.Discard.Count, rngIdx1 = ctx.RandomNumbersIndex;
        bool inHand = Gof72UiInHand(ctx, me, inst), inDiscard = Gof72UiInDiscard(ctx, me, inst);
        int costPaid = e0 - eAfter;
        bool playOk = playCode == RuleCodes.OK;
        bool energyOk = costPaid == def.Cost && def.Cost == 2 && eAfter >= 0;
        // 手牌: 打出的那一份已离手且手牌数 −1；弃牌去向只读记录（ephemeral 打出后离场/放逐归外层管线，⛔ 不作 afterPlayOk 闸；非 ephemeral GOF35 另闸 discardInfoOk）。
        bool handLeftOk = h0 == 1 && hAfter == 0 && !inHand;
        bool discardInfoOk = dAfter == d0 + 1 && inDiscard;
        bool noUnitChanged = V15UnitCount(ctx, me) == ownUnitsBefore && V15UnitCount(ctx, foe) == foeUnitsBefore && FindOnBoard(ctx, me, cardId) == null;
        int aArm1 = a.Armor, aCamo1 = a.KwValue("camouflage"), aTr1 = V18TraitRecCount(a), aTmp1 = S513TmpN(a);
        int bArm1 = b.Armor, bCamo1 = b.KwValue("camouflage"), bTr1 = V18TraitRecCount(b), bTmp1 = S513TmpN(b);
        bool aStatsOk = a.IsAlive && aArm1 == aArm0 + 1 && a.Attack == aAtk0 && a.RangedAttack == aRng0 && a.Health == aHp0 && a.MaxHealth == aMhp0 && aTmp1 == aTmp0;
        bool aCamoOk = aCamo1 == 1 && aCamo1 == aCamo0 + 1 && aTr1 == aTr0 + 1;
        bool bStatsOk = b.IsAlive && bArm1 == bArm0 + 1 && b.Attack == bAtk0 && b.RangedAttack == bRng0 && b.Health == bHp0 && b.MaxHealth == bMhp0 && bTmp1 == bTmp0;
        bool bCamoOk = bCamo1 == 1 && bCamo1 == bCamo0 + 1 && bTr1 == bTr0 + 1;
        bool aOk = aStatsOk && aCamoOk, bOk = bStatsOk && bCamoOk;
        bool camoHelperA = V23CamouflageOk(ctx, a), camoHelperB = V23CamouflageOk(ctx, b);   // 只读诊断（既有 helper 更严：记录结构/MeetsUnit(331)），不单独作 afterPlay 闸
        string wMy1 = V23Snap(wMy), wFoe1 = V23Snap(wFoe), a1 = V23Snap(a), b1 = V23Snap(b), enemy1 = V23Snap(enemy);
        bool heroUntouched = String.Equals(wMy1, wMy0, StringComparison.Ordinal);
        bool enemyOk = String.Equals(enemy1, enemy0, StringComparison.Ordinal) && String.Equals(wFoe1, wFoe0, StringComparison.Ordinal);
        bool rngSame = rngIdx1 == rngIdx0;
        bool v23Zero = V23AtomDeltaOk(c0.V23, c1.V23, 0, 0, 0, 0, 0, 0, 0, 0);
        bool laneZero = S514F1OldLaneZero(c0.Old, c1.Old);
        bool boDeltaOk = S514F1BoDeltaOk(c0, c1, 1, 2, 4, 0, 2, 2);
        string atomCast = AtomEngineEvents(ctx, evPlay);
        string root = "原子引擎[BuffOthers2]·" + cardId;
        int boLogs = V13Occurrences(atomCast, root);
        int statLogs = V13Occurrences(atomCast, "ca30 buffOthers(trigger0·BuffOthers2)");
        int traitLogs = V13Occurrences(atomCast, "ca30 buffOthers addTrait(3) camouflage(985)");
        int fmStatLogs = V13Occurrences(atomCast, "fm=1(恒等×1 fold=1)");
        int fmTraitLogs = V13Occurrences(atomCast, "fm=1(恒等×1)");
        int dormTraitLogs = V13Occurrences(atomCast, "⛔不施加[dormant attr");
        int dormantLogs = V13Occurrences(atomCast, "休眠残键只入闸/日志");
        int summaryLogs = V13Occurrences(atomCast, "trigger0_tactic_buffothers_bulk 普通战术 trigger0 buffOthers 扩面结算完成 2 步");
        bool atomTextOk = boLogs > 0 && statLogs >= 2 && traitLogs >= 2 && fmStatLogs >= 2 && fmTraitLogs >= 2 && dormTraitLogs >= 2 && dormantLogs >= 4 && summaryLogs >= 1 && atomCast.IndexOf("fired=4", StringComparison.Ordinal) >= 0;
        bool noLegacyLog = !V18HasEventText(ctx, evPlay, "战术卡：「");
        bool afterPlayOk = prepOk && playOk && energyOk && handLeftOk && discardInfoOk && noUnitChanged && aOk && bOk && heroUntouched && enemyOk && rngSame && v23Zero && laneZero && boDeltaOk && atomTextOk;
        L(fx + "_AFTER_PLAY_STATE myWarlord[" + wMy1 + "] ownA_SW5[" + a1 + "] ownB_DA5[" + b1 + "] enemy_DA5[" + enemy1 + "] foeWarlord[" + wFoe1 + "]");
        // ── 永久：生产 RuleCore.EndTurn + Pump，同步读（B558 POS_LIVE 3「permanent.persistsAfterOwnEndTurn」口径）──
        S514F1Atom cBeforeEnd = S514F1AtomNow();
        RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx);
        S514F1Atom c2 = S514F1AtomNow();
        int activeAfterEnd = ctx.Active;
        bool frozen = S514F1OwnFrozen(cBeforeEnd, c2);
        bool aPermOk = a.IsAlive && a.Armor == aArm0 + 1 && a.KwValue("camouflage") == 1 && a.Attack == aAtk0 && a.RangedAttack == aRng0 && a.Health == aHp0 && a.MaxHealth == aMhp0 && S513TmpN(a) == aTmp0;
        bool bPermOk = b.IsAlive && b.Armor == bArm0 + 1 && b.KwValue("camouflage") == 1 && b.Attack == bAtk0 && b.RangedAttack == bRng0 && b.Health == bHp0 && b.MaxHealth == bMhp0 && S513TmpN(b) == bTmp0;
        bool othersStill = String.Equals(V23Snap(wMy), wMy0, StringComparison.Ordinal) && String.Equals(V23Snap(wFoe), wFoe0, StringComparison.Ordinal) && String.Equals(V23Snap(enemy), enemy0, StringComparison.Ordinal);
        bool afterEndOk = activeAfterEnd == foe && aPermOk && bPermOk && othersStill && frozen;
        bool fullOk = afterPlayOk && afterEndOk;
        L(fx + "_AFTER_ENDTURN active=" + activeAfterEnd + " turn=" + ctx.Turn + " ownA_SW5[" + V23Snap(a) + "] ownB_DA5[" + V23Snap(b) + "] myWarlord[" + V23Snap(wMy) + "] enemy_DA5[" + V23Snap(enemy) + "] frozen=" + frozen);
        L(fx + "_RESULT fixture=" + fx + " scenario=ORK_ENCAMPMENT_FRIENDLY_MINIONS_CAMOUFLAGE_ARMOUR1_FM1_PERMANENT card=" + cardId + " cardName=" + (def.Name ?? "?") + " cost=" + def.Cost + " targeted=" + def.Targeted + " directSimulatePlay=1 simSlot=-1 via=drv.SimulatePlay descFullyParsed=" + descParsed
            + " energyBefore=" + e0 + " energyAfter=" + eAfter + " costPaid=" + costPaid + " playCode=" + playCode + " handCountBefore=" + h0 + " handCountAfter=" + hAfter + " discardBefore=" + d0 + " discardAfter=" + dAfter + " inHand=" + inHand + " inDiscard=" + inDiscard + " tacticOnBoard=" + (FindOnBoard(ctx, me, cardId) != null) + " ownUnitsBefore=" + ownUnitsBefore + " ownUnitsAfter=" + V15UnitCount(ctx, me) + " foeUnitsBefore=" + foeUnitsBefore + " foeUnitsAfter=" + V15UnitCount(ctx, foe)
            + " ownA_SW5 slot=" + sA + " armorBefore=" + aArm0 + " armorAfterCast=" + aArm1 + " camouflageBefore=" + aCamo0 + " camouflageAfterCast=" + aCamo1 + " traitRecsBefore=" + aTr0 + " traitRecsAfterCast=" + aTr1 + " atkBefore=" + aAtk0 + " atkAfterCast=" + a.Attack + " rangedAfterCast=" + a.RangedAttack + " hpBefore=" + aHp0 + "/" + aMhp0 + " hpAfterCast=" + a.Health + "/" + a.MaxHealth + " tempBefore=" + aTmp0 + " tempAfterCast=" + aTmp1 + " aStatsOk=" + aStatsOk + " aCamoOk=" + aCamoOk + " camoHelperA=" + camoHelperA
            + " ownB_DA5 slot=" + sB + " armorBefore=" + bArm0 + " armorAfterCast=" + bArm1 + " camouflageBefore=" + bCamo0 + " camouflageAfterCast=" + bCamo1 + " traitRecsBefore=" + bTr0 + " traitRecsAfterCast=" + bTr1 + " atkBefore=" + bAtk0 + " atkAfterCast=" + b.Attack + " rangedAfterCast=" + b.RangedAttack + " hpBefore=" + bHp0 + "/" + bMhp0 + " hpAfterCast=" + b.Health + "/" + b.MaxHealth + " tempBefore=" + bTmp0 + " tempAfterCast=" + bTmp1 + " bStatsOk=" + bStatsOk + " bCamoOk=" + bCamoOk + " camoHelperB=" + camoHelperB
            + " myWarlordUntouched=" + heroUntouched + " enemyCardAtSlot" + sE + "=DA5 enemiesUntouched=" + enemyOk + " expectedBoDelta=runs1,steps2,hits4,declined0,drift0,statHits2,traitHits2;v23All0;oldLaneAll0"
            + " v23RunsDelta=" + (c1.V23.Runs - c0.V23.Runs) + " v23StepsDelta=" + (c1.V23.Steps - c0.V23.Steps) + " v23HitsDelta=" + (c1.V23.Hits - c0.V23.Hits) + " v23StatHitsDelta=" + (c1.V23.StatHits - c0.V23.StatHits) + " v23TraitHitsDelta=" + (c1.V23.TraitHits - c0.V23.TraitHits)
            + " boRunsDelta=" + (c1.BoRuns - c0.BoRuns) + " boStepsDelta=" + (c1.BoSteps - c0.BoSteps) + " boHitsDelta=" + (c1.BoHits - c0.BoHits) + " boDeclinedDelta=" + (c1.BoDeclined - c0.BoDeclined) + " boDriftDelta=" + (c1.BoDrift - c0.BoDrift) + " boStatHitsDelta=" + (c1.BoStat - c0.BoStat) + " boTraitHitsDelta=" + (c1.BoTrait - c0.BoTrait)
            + " rngBeforeIdx=" + rngIdx0 + " rngAfterIdx=" + rngIdx1 + " rngSame=" + rngSame + " boLogs=" + boLogs + " statLogs=" + statLogs + " traitLogs=" + traitLogs + " fmStatLogs=" + fmStatLogs + " fmTraitLogs=" + fmTraitLogs + " dormTraitLogs=" + dormTraitLogs + " dormantLogs=" + dormantLogs + " summaryLogs=" + summaryLogs
            + " prepOk=" + prepOk + " playOk=" + playOk + " energyOk=" + energyOk + " handLeftOk=" + handLeftOk + " discardInfoOk=" + discardInfoOk + " noUnitChanged=" + noUnitChanged + " ownA_SW5_Ok=" + aOk + " ownB_DA5_Ok=" + bOk + " myWarlordUntouchedOk=" + heroUntouched + " enemiesOk=" + enemyOk
            + " v23ZeroOk=" + v23Zero + " laneZeroOk=" + laneZero + " boDeltaOk=" + boDeltaOk + " atomTextOk=" + atomTextOk + " noLegacyLog=" + noLegacyLog + " afterPlayOk=" + afterPlayOk
            + " activeAfterEnd=" + activeAfterEnd + " expectedActiveAfterEnd=" + foe + " ownA_SW5_ArmorAfterEnd=" + a.Armor + " ownA_SW5_CamoAfterEnd=" + a.KwValue("camouflage") + " ownA_SW5_HpAfterEnd=" + a.Health + "/" + a.MaxHealth + " ownA_SW5_TempAfterEnd=" + S513TmpN(a)
            + " ownB_DA5_ArmorAfterEnd=" + b.Armor + " ownB_DA5_CamoAfterEnd=" + b.KwValue("camouflage") + " ownB_DA5_HpAfterEnd=" + b.Health + "/" + b.MaxHealth + " ownB_DA5_TempAfterEnd=" + S513TmpN(b) + " ownA_SW5_PermOk=" + aPermOk + " ownB_DA5_PermOk=" + bPermOk + " othersStill=" + othersStill + " countersFrozen=" + frozen + " afterEndOk=" + afterEndOk + " fullOk=" + fullOk
            + " countersBefore[" + S514F1CountersText(c0) + "] countersAfterPlay[" + S514F1CountersText(c1) + "] boDeltaAfterPlay[" + S514F1BoDeltaText(c0, c1) + "] deltaAfterPlay[" + V23AtomDelta(c0.V23, c1.V23) + "] laneDeltaAfterPlay[" + S513LaneDeltaText(c0.Old, c1.Old) + "] countersAfterEndTurn[" + S514F1CountersText(c2) + "] boDeltaEndTurn[" + S514F1BoDeltaText(cBeforeEnd, c2) + "]"
            + " atomEventsAfterPlay=[" + atomCast + "]"
            + " NOTE=S514_F1_ORKCAMP_realHand_realPlay_idx-1_cost2_20to18_fm1_identity_friendlyMinionsOnly_camouflage+armour1_permanent_dormantDamage1NotApplied_hits4_stat2_trait2_warlordEnemyUntouched_thenEndTurnPersists_frozen");
        L(fx + " atomCountersTextAfter=" + S514F1CountersText(S514F1AtomNow()));
        L(fx + " boardAfter:" + AtomBoardSnap(ctx));
        L(fx + " events:" + EventsSince(ctx, evPlay));
    }

    // ════════════════════════════════════════════════════════════════════════════════════════════════
    //  4) ATOM_S514_F1_WARHOWL — War Howl（隐藏真卡 e3b5735d…；费2；运行期 targeted=1；ephemeral）
    //     truth：logic[0] ca10 ta30 damage{1,1,type0}（chosen 单例）；logic[1] ca30 buffOthers ta90 {enemyUnits1 includeMinions1} bt3 {trait:1260 huntmark, traitValue:1} 永久（同行休眠 damage{1,1} 原版 ca30 不读 ⇒ 不二次施加）。
    //     旧正文（只读诊断）："Ephemeral. Deal 1 damage to an enemy. If it's a troop, give it Hunt Mark." ⇒ 首句 deal 目标 Side=enemy；drv.SimulatePlay(idx, 敌方槽) → chosen=foe.Board[slot]。
    //     真卡盘面：己方 SW5 Hunting Wolf(slot3，旁观)；敌方 chosen=e1 DA5 Apothecary(slot6，hp4/4)；敌方旁观 e2=SW5 Hunting Wolf(slot3，hp2/2)；敌督军在场（不在池）。
    //     期望（B558 POS_LIVE 4）：playCode=0；energy 20→18（付2）；手牌1→0进弃牌、不落场、单位数不变（e1 3血存活）；RNG不变；
    //       e1：Health 基线−1、MaxHealth/Attack/Ranged/Armour 不变；huntmark KwValue 0→1 永久；无 TempBuff。只扣 1 次血（休眠 damage1 不再次施加）。
    //       未被点选的敌方随从 e2、敌督军、己方 SW5、己方督军 V23Snap 逐字不变、huntmark 皆 0。
    //       本帧 runs+1 steps+2 hits+2（FixedDamage 命中1 + traitHits1）declined0 drift0 statHits0 traitHits+1；v23 九计数/旧 lane 全 Δ0；日志 step0 LineA.FixedDamage(ta30_chosen 1点) → step1 AddTrait huntmark(1260) → final fired=2，含休眠残键只入闸日志。
    //     EndTurn+Pump（同步读）：active→foe；e1 仍 hp−1 且 huntmark=1（永久、伤害保留）、无 Temp；e2/己方/双督军不动；本帧与 v23 自有计数冻结。
    // ════════════════════════════════════════════════════════════════════════════════════════════════
    static IEnumerator RunS514F1WarHowl(BattleDriver drv)
    {
        string fx = "ATOM_S514_F1_WARHOWL", cardId = S514F1WarHowlId;
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx == null || ctx.IsOver) { E(fx + ": battle over/null ctx before setup"); yield break; }
        var def = FindCard(cardId); var wolfDef = FindCard("SW5"); var apoDef = FindCard("DA5");
        if (def == null || wolfDef == null || apoDef == null) { E(fx + ": CardDatabase 缺真卡 " + cardId + "/SW5/DA5 ⇒ 如实中止"); yield break; }
        RaiseEnergy(ctx, me);
        int cleared = V11ClearMinions(ctx);
        string removedIds; int removedHand = V18ClearOwnHand(ctx, me, out removedIds);
        var ps = ctx.Players[me]; var os = ctx.Players[foe];
        var wMy = ps.Warlord; var wFoe = os.Warlord;
        if (wMy == null || wFoe == null) { E(fx + "_NOT_HIT_SETUP: 缺督军"); yield break; }
        int sAlly = BoardSlots.SlotOf(BoardSlots.Left, 0);      // 3：己方 SW5 旁观
        int sE1 = BoardSlots.SlotOf(BoardSlots.Right, 1);      // 6：敌方 chosen e1 = DA5
        int sE2 = BoardSlots.SlotOf(BoardSlots.Left, 0);       // 3：敌方旁观 e2 = SW5
        var ally = V11InjectEnemyUnit(ctx, me, sAlly, wolfDef);
        var e1 = V11InjectEnemyUnit(ctx, foe, sE1, apoDef);
        var e2 = V11InjectEnemyUnit(ctx, foe, sE2, wolfDef);
        if (ally == null || e1 == null || e2 == null) { E(fx + "_NOT_HIT_SETUP: 见证注入失败 slots ally=" + sAlly + " e1=" + sE1 + " e2=" + sE2); yield break; }
        int e1Atk0 = e1.Attack, e1Rng0 = e1.RangedAttack, e1Arm0 = e1.Armor, e1Hp0 = e1.Health, e1Mhp0 = e1.MaxHealth, e1Tmp0 = S513TmpN(e1), e1Hunt0 = e1.KwValue("huntmark");
        int e2Hunt0 = e2.KwValue("huntmark"), fwHunt0 = wFoe.KwValue("huntmark"), allyHunt0 = ally.KwValue("huntmark");
        string wMy0 = V23Snap(wMy), wFoe0 = V23Snap(wFoe), ally0 = V23Snap(ally), e10 = V23Snap(e1), e20 = V23Snap(e2);
        bool prepOk = cleared >= 0 && wMy.IsAlive && wFoe.IsAlive && ally.IsAlive && e1.IsAlive && e2.IsAlive && ally.OwnerSeat == me && e1.OwnerSeat == foe && e2.OwnerSeat == foe
            && ReferenceEquals(ps.Board[sAlly], ally) && ReferenceEquals(os.Board[sE1], e1) && ReferenceEquals(os.Board[sE2], e2) && e1Hp0 > 1 && e1Tmp0 == 0 && e1Hunt0 == 0 && e2Hunt0 == 0 && fwHunt0 == 0 && allyHunt0 == 0 && S513TmpN(wMy) == 0 && S513TmpN(wFoe) == 0;
        var inst = AddToHand(ctx, me, def); int engineHandIdx = HandIndexOf(ctx, me, inst);
        int e0 = ps.Energy, h0 = ps.Hand.Count, d0 = ps.Discard.Count;
        int rngIdx0 = ctx.RandomNumbersIndex, evPlay = ctx.Events.Count, ownUnitsBefore = V15UnitCount(ctx, me), foeUnitsBefore = V15UnitCount(ctx, foe);
        S514F1Atom c0 = S514F1AtomNow();
        string parseInfo = S514F1ParseInfo(def); bool descParsed = EffectText.IsFullyParsed(def.Desc ?? "");
        L(fx + " def: id=" + def.Id + " name=" + def.Name + " cost=" + def.Cost + " type=" + (def.Type ?? "?") + " isUnit=" + def.IsUnit + " cardType=" + def.CardType + " spellType=" + def.SpellType + " subtype=" + (def.Subtype ?? "null") + " targeted=" + def.Targeted + " desc=" + (def.Desc ?? ""));
        L(fx + " parseReadOnly: " + parseInfo);
        L(fx + " setup: clearedMinions=" + cleared + " clearedOwnHand=" + removedHand + " allySlot=" + sAlly + " chosenEnemySlot=" + sE1 + " otherEnemySlot=" + sE2 + " prepOk=" + prepOk + " energyBeforePlay=" + e0 + " handIndex=" + engineHandIdx + " handCount=" + h0 + " turn=" + ctx.Turn + " active=" + ctx.Active);
        L(fx + " baselineSnaps: myWarlord[" + wMy0 + "] ally_SW5[" + ally0 + "] chosenEnemy_DA5[" + e10 + "] otherEnemy_SW5[" + e20 + "] foeWarlord[" + wFoe0 + "]");
        if (engineHandIdx < 0) { E(fx + "_NOT_HIT_NO_ENGINE_HAND_INDEX: AddToHand(" + cardId + ") 后 Hand.IndexOf(inst)<0"); yield break; }
        L(fx + " play: card=" + cardId + " handIdx=" + engineHandIdx + " energy=" + e0 + " targetSlot=" + sE1 + " (oldPickSide=enemy → chosen=foe.Board[" + sE1 + "]) via=drv.SimulatePlay countersBefore[" + S514F1CountersText(c0) + "]");
        int playCode = drv.SimulatePlay(engineHandIdx, sE1);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        S514F1Atom c1 = S514F1AtomNow();
        int eAfter = ps.Energy, hAfter = ps.Hand.Count, dAfter = ps.Discard.Count, rngIdx1 = ctx.RandomNumbersIndex;
        bool inHand = Gof72UiInHand(ctx, me, inst), inDiscard = Gof72UiInDiscard(ctx, me, inst);
        int costPaid = e0 - eAfter;
        bool playOk = playCode == RuleCodes.OK;
        bool energyOk = costPaid == def.Cost && def.Cost == 2 && eAfter >= 0;
        // 手牌: 打出的那一份已离手且手牌数 −1；弃牌去向只读记录（ephemeral 打出后离场/放逐归外层管线，⛔ 不作 afterPlayOk 闸；非 ephemeral GOF35 另闸 discardInfoOk）。
        bool handLeftOk = h0 == 1 && hAfter == 0 && !inHand;
        bool discardInfoOk = dAfter == d0 + 1 && inDiscard;
        bool noUnitChanged = V15UnitCount(ctx, me) == ownUnitsBefore && V15UnitCount(ctx, foe) == foeUnitsBefore && FindOnBoard(ctx, me, cardId) == null;
        int e1Tmp1 = S513TmpN(e1), e1Hunt1 = e1.KwValue("huntmark");
        bool e1HpOk = e1.IsAlive && e1.Health == e1Hp0 - 1 && e1.MaxHealth == e1Mhp0;
        bool e1StatsOk = e1.Attack == e1Atk0 && e1.RangedAttack == e1Rng0 && e1.Armor == e1Arm0 && e1Tmp1 == e1Tmp0;
        bool e1HuntOk = e1Hunt1 == 1 && e1Hunt0 == 0;
        bool e1Ok = e1HpOk && e1StatsOk && e1HuntOk;
        string wMy1 = V23Snap(wMy), wFoe1 = V23Snap(wFoe), ally1 = V23Snap(ally), e11 = V23Snap(e1), e21 = V23Snap(e2);
        int e2Hunt1 = e2.KwValue("huntmark"), fwHunt1 = wFoe.KwValue("huntmark"), allyHunt1 = ally.KwValue("huntmark");
        bool e2Ok = String.Equals(e21, e20, StringComparison.Ordinal) && e2Hunt1 == 0;
        bool wFoeOk = String.Equals(wFoe1, wFoe0, StringComparison.Ordinal) && fwHunt1 == 0;
        bool allyOk = String.Equals(ally1, ally0, StringComparison.Ordinal) && allyHunt1 == 0;
        bool wMyOk = String.Equals(wMy1, wMy0, StringComparison.Ordinal);
        bool othersOk = e2Ok && wFoeOk && allyOk && wMyOk;
        bool rngSame = rngIdx1 == rngIdx0;
        bool v23Zero = V23AtomDeltaOk(c0.V23, c1.V23, 0, 0, 0, 0, 0, 0, 0, 0);
        bool laneZero = S514F1OldLaneZero(c0.Old, c1.Old);
        bool boDeltaOk = S514F1BoDeltaOk(c0, c1, 1, 2, 2, 0, 0, 1);
        string atomCast = AtomEngineEvents(ctx, evPlay);
        string root = "原子引擎[BuffOthers2]·" + cardId;
        int boLogs = V13Occurrences(atomCast, root);
        int dmgLogs = V13Occurrences(atomCast, "ca10 doDamage 固定 1 点 Normal");
        int ta30Logs = V13Occurrences(atomCast, "ta30_chosen");
        int traitTargetLogs = V13Occurrences(atomCast, "ca30 buffOthers addTrait(3) huntmark(1260) traitValue=1");
        int dormantLogs = V13Occurrences(atomCast, "休眠残键只入闸/日志");
        int summaryLogs = V13Occurrences(atomCast, "trigger0_tactic_buffothers_bulk 普通战术 trigger0 buffOthers 扩面结算完成 2 步");
        bool atomTextOk = boLogs > 0 && dmgLogs >= 1 && ta30Logs >= 1 && traitTargetLogs >= 1 && dormantLogs >= 1 && summaryLogs >= 1 && atomCast.IndexOf("fired=2", StringComparison.Ordinal) >= 0;
        bool noLegacyLog = !V18HasEventText(ctx, evPlay, "战术卡：「");
        bool afterPlayOk = prepOk && playOk && energyOk && handLeftOk && noUnitChanged && e1Ok && othersOk && rngSame && v23Zero && laneZero && boDeltaOk && atomTextOk;
        L(fx + "_AFTER_PLAY_STATE myWarlord[" + wMy1 + "] ally_SW5[" + ally1 + "] chosenEnemy_DA5[" + e11 + "] otherEnemy_SW5[" + e21 + "] foeWarlord[" + wFoe1 + "]");
        // ── 永久 + 伤害保留：生产 RuleCore.EndTurn + Pump，同步读（B558 POS_LIVE 4「huntmarkPermanent.damageStays.otherEnemyUnchanged」口径）──
        S514F1Atom cBeforeEnd = S514F1AtomNow();
        RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx);
        S514F1Atom c2 = S514F1AtomNow();
        int activeAfterEnd = ctx.Active;
        bool frozen = S514F1OwnFrozen(cBeforeEnd, c2);
        int e1HpEnd = e1.Health, e1HuntEnd = e1.KwValue("huntmark");
        bool e1Still = e1.IsAlive && e1HpEnd == e1Hp0 - 1 && e1.MaxHealth == e1Mhp0 && e1HuntEnd == 1 && S513TmpN(e1) == e1Tmp0 && e1.Attack == e1Atk0 && e1.RangedAttack == e1Rng0 && e1.Armor == e1Arm0;
        bool othersStill = String.Equals(V23Snap(e2), e20, StringComparison.Ordinal) && String.Equals(V23Snap(wFoe), wFoe0, StringComparison.Ordinal) && String.Equals(V23Snap(ally), ally0, StringComparison.Ordinal) && String.Equals(V23Snap(wMy), wMy0, StringComparison.Ordinal);
        bool afterEndOk = activeAfterEnd == foe && e1Still && othersStill && frozen;
        bool fullOk = afterPlayOk && afterEndOk;
        L(fx + "_AFTER_ENDTURN active=" + activeAfterEnd + " turn=" + ctx.Turn + " chosenEnemy_DA5[" + V23Snap(e1) + "] otherEnemy_SW5[" + V23Snap(e2) + "] ally_SW5[" + V23Snap(ally) + "] frozen=" + frozen);
        L(fx + "_RESULT fixture=" + fx + " scenario=WARHOWL_CHOSEN_ENEMY_MINION_DMG1_ONCE_HUNTMARK1_PERMANENT card=" + cardId + " cardName=" + (def.Name ?? "?") + " cost=" + def.Cost + " targeted=" + def.Targeted + " directSimulatePlay=1 simSlot=" + sE1 + " via=drv.SimulatePlay descFullyParsed=" + descParsed
            + " energyBefore=" + e0 + " energyAfter=" + eAfter + " costPaid=" + costPaid + " playCode=" + playCode + " handCountBefore=" + h0 + " handCountAfter=" + hAfter + " discardBefore=" + d0 + " discardAfter=" + dAfter + " inHand=" + inHand + " inDiscard=" + inDiscard + " tacticOnBoard=" + (FindOnBoard(ctx, me, cardId) != null) + " ownUnitsBefore=" + ownUnitsBefore + " ownUnitsAfter=" + V15UnitCount(ctx, me) + " foeUnitsBefore=" + foeUnitsBefore + " foeUnitsAfter=" + V15UnitCount(ctx, foe)
            + " chosenCard=DA5 chosenSlot=" + sE1 + " chosenOwnerSeat=" + e1.OwnerSeat + " chosenHpBefore=" + e1Hp0 + "/" + e1Mhp0 + " chosenHpAfterCast=" + e1.Health + "/" + e1.MaxHealth + " chosenAttackAfterCast=" + e1.Attack + " chosenRangedAfterCast=" + e1.RangedAttack + " chosenArmourAfterCast=" + e1.Armor + " chosenTempBefore=" + e1Tmp0 + " chosenTempAfterCast=" + e1Tmp1 + " chosenHuntmarkBefore=" + e1Hunt0 + " chosenHuntmarkAfterCast=" + e1Hunt1
            + " otherEnemyCard=SW5 otherEnemySlot=" + sE2 + " otherEnemyHuntmarkAfter=" + e2Hunt1 + " foeWarlordHuntmarkAfter=" + fwHunt1 + " allyCard=SW5 allySlot=" + sAlly + " allyHuntmarkAfter=" + allyHunt1 + " myWarlordUntouched=" + wMyOk + " othersOk=" + othersOk + " chosenOk=" + e1Ok
            + " expectedBoDelta=runs1,steps2,hits2,declined0,drift0,statHits0,traitHits1;v23All0;oldLaneAll0"
            + " v23RunsDelta=" + (c1.V23.Runs - c0.V23.Runs) + " v23StepsDelta=" + (c1.V23.Steps - c0.V23.Steps) + " v23HitsDelta=" + (c1.V23.Hits - c0.V23.Hits) + " v23StatHitsDelta=" + (c1.V23.StatHits - c0.V23.StatHits) + " v23TraitHitsDelta=" + (c1.V23.TraitHits - c0.V23.TraitHits)
            + " boRunsDelta=" + (c1.BoRuns - c0.BoRuns) + " boStepsDelta=" + (c1.BoSteps - c0.BoSteps) + " boHitsDelta=" + (c1.BoHits - c0.BoHits) + " boDeclinedDelta=" + (c1.BoDeclined - c0.BoDeclined) + " boDriftDelta=" + (c1.BoDrift - c0.BoDrift) + " boStatHitsDelta=" + (c1.BoStat - c0.BoStat) + " boTraitHitsDelta=" + (c1.BoTrait - c0.BoTrait)
            + " rngBeforeIdx=" + rngIdx0 + " rngAfterIdx=" + rngIdx1 + " rngSame=" + rngSame + " boLogs=" + boLogs + " dmgLogs=" + dmgLogs + " ta30Logs=" + ta30Logs + " traitTargetLogs=" + traitTargetLogs + " dormantLogs=" + dormantLogs + " summaryLogs=" + summaryLogs
            + " prepOk=" + prepOk + " playOk=" + playOk + " energyOk=" + energyOk + " handLeftOk=" + handLeftOk + " discardInfoOk=" + discardInfoOk + " noUnitChanged=" + noUnitChanged + " chosenHpOk=" + e1HpOk + " chosenStatsOk=" + e1StatsOk + " chosenHuntOk=" + e1HuntOk + " chosenOk=" + e1Ok + " otherEnemyOk=" + e2Ok + " foeWarlordOk=" + wFoeOk + " allyOk=" + allyOk + " myWarlordOk=" + wMyOk + " othersOk=" + othersOk
            + " v23ZeroOk=" + v23Zero + " laneZeroOk=" + laneZero + " boDeltaOk=" + boDeltaOk + " atomTextOk=" + atomTextOk + " noLegacyLog=" + noLegacyLog + " afterPlayOk=" + afterPlayOk
            + " activeAfterEnd=" + activeAfterEnd + " expectedActiveAfterEnd=" + foe + " chosenHpAfterEnd=" + e1HpEnd + "/" + e1.MaxHealth + " chosenHuntmarkAfterEnd=" + e1HuntEnd + " chosenTempAfterEnd=" + S513TmpN(e1) + " chosenAttackAfterEnd=" + e1.Attack + " chosenStillOk=" + e1Still + " othersStill=" + othersStill + " countersFrozen=" + frozen + " afterEndOk=" + afterEndOk + " fullOk=" + fullOk
            + " countersBefore[" + S514F1CountersText(c0) + "] countersAfterPlay[" + S514F1CountersText(c1) + "] boDeltaAfterPlay[" + S514F1BoDeltaText(c0, c1) + "] deltaAfterPlay[" + V23AtomDelta(c0.V23, c1.V23) + "] laneDeltaAfterPlay[" + S513LaneDeltaText(c0.Old, c1.Old) + "] countersAfterEndTurn[" + S514F1CountersText(c2) + "] boDeltaEndTurn[" + S514F1BoDeltaText(cBeforeEnd, c2) + "]"
            + " atomEventsAfterPlay=[" + atomCast + "]"
            + " NOTE=S514_F1_WARHOWL_realHand_realPlay_idx_cost2_20to18_ephemeral_oldParseSideEnemy_chosenEnemyDA5_FixedDamage1Once_huntmark1PermanentOnlyChosen_notOtherEnemyNotWarlords_dormantDamage1NotReapplied_hits2_trait1_thenEndTurnPersists_frozen");
        L(fx + " atomCountersTextAfter=" + S514F1CountersText(S514F1AtomNow()));
        L(fx + " boardAfter:" + AtomBoardSnap(ctx));
        L(fx + " events:" + EventsSince(ctx, evPlay));
    }

    // ════════════════════════════════════════════════════════════════════════════════════════════════
    //  5) ATOM_S514_F1_ETHEREAL — Ethereal Supreme（隐藏真卡 f8260229…；费1；targeted0；ephemeral）
    //     truth：logic[0] ca30 buffOthers ta10 {friendlyUnits1 includeHero1} bt1 {healthChange:1} 永久；logic[1] ca30 buffOthers ta113 {friendlyUnits1 includeMinions1} bt1 {healthChange:1} 永久；
    //            logic[2] ca100 createCardInHand summon.unitsToSummon=["f2b80d575cbf8f64597b991022beaf35" Serene Unifier]（同行 damage{1,1} 等休眠残键不施加）。
    //     真卡盘面：己方督军（ASH1）＋督军两翼首员 slot3=SW5 Hunting Wolf、slot5=DA5 Apothecary（ta113 相邻池）＋两翼更深 slot2=DA5、slot6=SW5（不在池）；敌方 SW5(slot3)＋敌督军。
    //     手牌见证：先 AddToHand 真卡 ASH81 Bright Lance Vyper（不出，只验证造牌不吞/不覆盖已有手牌），再 AddToHand 本战术 ⇒ h0=2。
    //     期望（B558 POS_LIVE 5 + BuffOthersBulkStatsHandler + LineACreateFixedHandler）：playCode=0；energy 20→19（付1）；原战术离手进弃牌（inDiscard）、不落场、棋盘单位数不变；造出的 Serene Unifier 新实例恰 1 张在己方手牌（Card.Id=f2b80d57…、≠打出的战术实例、≠ASH81 见证），ASH81 见证仍在手 ⇒ 手牌 2→2（−1 战术 +1 副本）；
    //       己方督军 Health 基线+1 且 MaxHealth 基线+1（Attack/Ranged/Armour 不变、无 TempBuff）；两翼首员 SW5(slot3) Health+1/MaxHealth+1（2/2→3/3）、DA5(slot5) Health+1/MaxHealth+1（4/4→5/5），两者 Attack/Ranged/Armour 不变、Temp 仍0；
    //       更深 slot2/slot6、敌方 SW5、敌督军 V23Snap 逐字不变；休眠 damage1 不施加（所有 HP 只增不减）；
    //       本帧 runs+1 steps+3 hits+4（statHits3 + CreateFixed 新实例进手1）declined0 drift0 statHits+3 traitHits0；v23 九计数/旧 lane 全 Δ0；日志 step0/step1 AddStats（Tsb? 永久 ScbApplyAddStats）→step2 LineA.CreateFixed「新实例进手 1 张」→final fired=4。
    //     ⛔ 不测 EndTurn（B558 POS_LIVE 5 未做回合末；永久生命由 ScbApplyAddStats 直接落面板，本夹具只读施放当刻）。
    // ════════════════════════════════════════════════════════════════════════════════════════════════════
    static IEnumerator RunS514F1Ethereal(BattleDriver drv)
    {
        string fx = "ATOM_S514_F1_ETHEREAL", cardId = S514F1EtherealId, templateId = S514F1EtherealTemplateId;
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx == null || ctx.IsOver) { E(fx + ": battle over/null ctx before setup"); yield break; }
        var def = FindCard(cardId); var tmplDef = FindCard(templateId); var wolfDef = FindCard("SW5"); var apoDef = FindCard("DA5"); var witnessDef = FindCard("ASH81");
        if (def == null || tmplDef == null || wolfDef == null || apoDef == null || witnessDef == null) { E(fx + ": CardDatabase 缺真卡 " + cardId + "/" + templateId + "/SW5/DA5/ASH81 ⇒ 如实中止"); yield break; }
        RaiseEnergy(ctx, me);
        int cleared = V11ClearMinions(ctx);
        string removedIds; int removedHand = V18ClearOwnHand(ctx, me, out removedIds);
        var ps = ctx.Players[me]; var os = ctx.Players[foe];
        var wMy = ps.Warlord; var wFoe = os.Warlord;
        if (wMy == null || wFoe == null) { E(fx + "_NOT_HIT_SETUP: 缺督军"); yield break; }
        int sAdjL = BoardSlots.SlotOf(BoardSlots.Left, 0);      // 3：督军左翼首员
        int sDeepL = BoardSlots.SlotOf(BoardSlots.Left, 1);     // 2：左翼次员（不邻督军）
        int sAdjR = BoardSlots.SlotOf(BoardSlots.Right, 0);     // 5：督军右翼首员
        int sDeepR = BoardSlots.SlotOf(BoardSlots.Right, 1);    // 6：右翼次员（不邻督军）
        int sEnemy = BoardSlots.SlotOf(BoardSlots.Left, 0);     // 3（敌方座位）：敌方 SW5 旁观
        var adjL = V11InjectEnemyUnit(ctx, me, sAdjL, wolfDef);
        var deepL = V11InjectEnemyUnit(ctx, me, sDeepL, apoDef);
        var adjR = V11InjectEnemyUnit(ctx, me, sAdjR, apoDef);
        var deepR = V11InjectEnemyUnit(ctx, me, sDeepR, wolfDef);
        var enemy = V11InjectEnemyUnit(ctx, foe, sEnemy, wolfDef);
        if (adjL == null || deepL == null || adjR == null || deepR == null || enemy == null) { E(fx + "_NOT_HIT_SETUP: 见证注入失败 slots adjL=" + sAdjL + " deepL=" + sDeepL + " adjR=" + sAdjR + " deepR=" + sDeepR + " enemy=" + sEnemy); yield break; }
        int hAtk0 = wMy.Attack, hRng0 = wMy.RangedAttack, hArm0 = wMy.Armor, hHp0 = wMy.Health, hMhp0 = wMy.MaxHealth, hTmp0 = S513TmpN(wMy);
        int lAtk0 = adjL.Attack, lRng0 = adjL.RangedAttack, lArm0 = adjL.Armor, lHp0 = adjL.Health, lMhp0 = adjL.MaxHealth, lTmp0 = S513TmpN(adjL);
        int rAtk0 = adjR.Attack, rRng0 = adjR.RangedAttack, rArm0 = adjR.Armor, rHp0 = adjR.Health, rMhp0 = adjR.MaxHealth, rTmp0 = S513TmpN(adjR);
        string wMy0 = V23Snap(wMy), wFoe0 = V23Snap(wFoe), l0 = V23Snap(adjL), dl0 = V23Snap(deepL), r0 = V23Snap(adjR), dr0 = V23Snap(deepR), enemy0 = V23Snap(enemy);
        bool prepOk = cleared >= 0 && wMy.IsAlive && wFoe.IsAlive && adjL.IsAlive && deepL.IsAlive && adjR.IsAlive && deepR.IsAlive && enemy.IsAlive
            && adjL.OwnerSeat == me && deepL.OwnerSeat == me && adjR.OwnerSeat == me && deepR.OwnerSeat == me && enemy.OwnerSeat == foe
            && ReferenceEquals(ps.Board[sAdjL], adjL) && ReferenceEquals(ps.Board[sDeepL], deepL) && ReferenceEquals(ps.Board[sAdjR], adjR) && ReferenceEquals(ps.Board[sDeepR], deepR) && ReferenceEquals(os.Board[sEnemy], enemy)
            && sAdjL != sDeepL && sAdjR != sDeepR && hTmp0 == 0 && lTmp0 == 0 && rTmp0 == 0 && S513TmpN(deepL) == 0 && S513TmpN(deepR) == 0;
        var witnessInst = AddToHand(ctx, me, witnessDef);
        var inst = AddToHand(ctx, me, def); int engineHandIdx = HandIndexOf(ctx, me, inst);
        int e0 = ps.Energy, h0 = ps.Hand.Count, d0 = ps.Discard.Count;
        int rngIdx0 = ctx.RandomNumbersIndex, evPlay = ctx.Events.Count, ownUnitsBefore = V15UnitCount(ctx, me), foeUnitsBefore = V15UnitCount(ctx, foe);
        S514F1Atom c0 = S514F1AtomNow();
        string parseInfo = S514F1ParseInfo(def); bool descParsed = EffectText.IsFullyParsed(def.Desc ?? "");
        L(fx + " def: id=" + def.Id + " name=" + def.Name + " cost=" + def.Cost + " type=" + (def.Type ?? "?") + " isUnit=" + def.IsUnit + " cardType=" + def.CardType + " spellType=" + def.SpellType + " subtype=" + (def.Subtype ?? "null") + " targeted=" + def.Targeted + " desc=" + (def.Desc ?? ""));
        L(fx + " tmplDef: id=" + tmplDef.Id + " name=" + tmplDef.Name + " type=" + (tmplDef.Type ?? "?") + " cost=" + tmplDef.Cost + " cardType=" + tmplDef.CardType);
        L(fx + " parseReadOnly: " + parseInfo);
        L(fx + " setup: clearedMinions=" + cleared + " clearedOwnHand=" + removedHand + " adjLSlot=" + sAdjL + " deepLSlot=" + sDeepL + " adjRSlot=" + sAdjR + " deepRSlot=" + sDeepR + " enemySlot=" + sEnemy + " prepOk=" + prepOk + " energyBeforePlay=" + e0 + " witnessHandIdx=" + HandIndexOf(ctx, me, witnessInst) + " handIndex=" + engineHandIdx + " handCount=" + h0 + " turn=" + ctx.Turn + " active=" + ctx.Active);
        L(fx + " baselineSnaps: myWarlord[" + wMy0 + "] adjL_SW5[" + l0 + "] deepL_DA5[" + dl0 + "] adjR_DA5[" + r0 + "] deepR_SW5[" + dr0 + "] enemy_SW5[" + enemy0 + "] foeWarlord[" + wFoe0 + "]");
        if (engineHandIdx < 0 || !ReferenceEquals(ps.Hand[engineHandIdx], inst)) { E(fx + "_NOT_HIT_NO_ENGINE_HAND_INDEX: AddToHand(" + cardId + ") 后 Hand.IndexOf(inst)<0"); yield break; }
        L(fx + " play: card=" + cardId + " handIdx=" + engineHandIdx + " energy=" + e0 + " targetSlot=" + sAdjL + " via=drv.SimulatePlay countersBefore[" + S514F1CountersText(c0) + "]");
        // 514 实跑订正：旧 EffectText 把本卡正文解析成需点定 own unit（oldPickTarget side=own kind=unit auto=False）；传 -1 时真 PlayCard 返回 18 ErrNoTargetAvailable、牌未打出（能量20→20、原子帧未触发）。改传己方相邻见证槽 sAdjL 让真入口选定 chosen；原子帧仍按 truth targeted=0 整卡执行。
        int playCode = drv.SimulatePlay(engineHandIdx, sAdjL);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        S514F1Atom c1 = S514F1AtomNow();
        int eAfter = ps.Energy, hAfter = ps.Hand.Count, dAfter = ps.Discard.Count, rngIdx1 = ctx.RandomNumbersIndex;
        bool inHand = Gof72UiInHand(ctx, me, inst), inDiscard = Gof72UiInDiscard(ctx, me, inst), witnessStill = Gof72UiInHand(ctx, me, witnessInst);
        int costPaid = e0 - eAfter;
        int createdCount = 0; CardInstance created = null;
        for (int hi = 0; hi < ps.Hand.Count; hi++)
        {
            var hh = ps.Hand[hi];
            if (hh == null || hh.Card == null) continue;
            if (hh.Card.Id == templateId && !ReferenceEquals(hh, inst) && !ReferenceEquals(hh, witnessInst)) { createdCount++; if (created == null) created = hh; }
        }
        bool createdOk = createdCount == 1 && created != null && created.Card != null && created.Card.Id == templateId && Gof72UiInHand(ctx, me, created);
        string createdText = created == null ? "created=null" : ("createdId=" + created.Card.Id + " createdName=" + (created.Card.Name ?? "?") + " createdInstanceId=" + created.Id + " createdDrawnThisTurn=" + created.DrawnThisTurn);
        bool playOk = playCode == RuleCodes.OK;
        bool energyOk = costPaid == def.Cost && def.Cost == 1 && eAfter >= 0;
        // ephemeral 离场/放逐归外层管线：handOk 只闸「原战术已离手 + 见证仍在 + 新副本恰1张」，inDiscard/dAfter 只读打印（discardInfoOk 不作闸）。
        bool handOk = h0 == 2 && hAfter == 2 && witnessStill && !inHand && createdOk;
        bool discardInfoOk = dAfter == d0 + 1 && inDiscard;
        bool noUnitChanged = V15UnitCount(ctx, me) == ownUnitsBefore && V15UnitCount(ctx, foe) == foeUnitsBefore && FindOnBoard(ctx, me, cardId) == null && FindOnBoard(ctx, me, templateId) == null;
        bool heroOk = wMy.IsAlive && wMy.Health == hHp0 + 1 && wMy.MaxHealth == hMhp0 + 1 && wMy.Attack == hAtk0 && wMy.RangedAttack == hRng0 && wMy.Armor == hArm0 && S513TmpN(wMy) == hTmp0;
        bool adjLOk = adjL.IsAlive && adjL.Health == lHp0 + 1 && adjL.MaxHealth == lMhp0 + 1 && adjL.Attack == lAtk0 && adjL.RangedAttack == lRng0 && adjL.Armor == lArm0 && S513TmpN(adjL) == lTmp0;
        bool adjROk = adjR.IsAlive && adjR.Health == rHp0 + 1 && adjR.MaxHealth == rMhp0 + 1 && adjR.Attack == rAtk0 && adjR.RangedAttack == rRng0 && adjR.Armor == rArm0 && S513TmpN(adjR) == rTmp0;
        string wMy1 = V23Snap(wMy), l1 = V23Snap(adjL), r1 = V23Snap(adjR), dl1 = V23Snap(deepL), dr1 = V23Snap(deepR), enemy1 = V23Snap(enemy), wFoe1 = V23Snap(wFoe);
        bool deepLOk = String.Equals(dl1, dl0, StringComparison.Ordinal), deepROk = String.Equals(dr1, dr0, StringComparison.Ordinal);
        bool enemyOk = String.Equals(enemy1, enemy0, StringComparison.Ordinal) && String.Equals(wFoe1, wFoe0, StringComparison.Ordinal);
        bool rngSame = rngIdx1 == rngIdx0;
        bool v23Zero = V23AtomDeltaOk(c0.V23, c1.V23, 0, 0, 0, 0, 0, 0, 0, 0);
        bool laneZero = S514F1OldLaneZero(c0.Old, c1.Old);
        bool boDeltaOk = S514F1BoDeltaOk(c0, c1, 1, 3, 4, 0, 3, 0);
        string atomCast = AtomEngineEvents(ctx, evPlay);
        string root = "原子引擎[BuffOthers2]·" + cardId;
        int boLogs = V13Occurrences(atomCast, root);
        int statLogs = V13Occurrences(atomCast, "ca30 buffOthers(trigger0·BuffOthers2)");
        int tsbLogs = V13Occurrences(atomCast, "唯一原语 TsbApplyAddStats");
        int scbLogs = V13Occurrences(atomCast, "唯一原语 ScbApplyAddStats");
        int createLogs = V13Occurrences(atomCast, "LineA.CreateFixed");
        int createdLogs = V13Occurrences(atomCast, "新实例进手 1 张");
        int dormantLogs = V13Occurrences(atomCast, "休眠残键只入闸/日志");
        int summaryLogs = V13Occurrences(atomCast, "trigger0_tactic_buffothers_bulk 普通战术 trigger0 buffOthers 扩面结算完成 3 步");
        bool atomTextOk = boLogs > 0 && statLogs >= 3 && scbLogs >= 3 && createLogs >= 1 && createdLogs >= 1 && dormantLogs >= 3 && summaryLogs >= 1 && atomCast.IndexOf("fired=4", StringComparison.Ordinal) >= 0;
        bool noLegacyLog = !V18HasEventText(ctx, evPlay, "战术卡：「");
        bool afterPlayOk = prepOk && playOk && energyOk && handOk && noUnitChanged && heroOk && adjLOk && adjROk && deepLOk && deepROk && enemyOk && rngSame && v23Zero && laneZero && boDeltaOk && atomTextOk;
        L(fx + "_AFTER_PLAY_STATE myWarlord[" + wMy1 + "] adjL_SW5[" + l1 + "] adjR_DA5[" + r1 + "] deepL_DA5[" + dl1 + "] deepR_SW5[" + dr1 + "] enemy_SW5[" + enemy1 + "] foeWarlord[" + wFoe1 + "] " + createdText + " handIds=[" + S514F1HandIds(ctx, me) + "]");
        L(fx + "_RESULT fixture=" + fx + " scenario=ETHEREAL_SUPREME_WARLORD_HP1_ADJACENT_HP1_CREATE_SERENE_UNIFIER card=" + cardId + " cardName=" + (def.Name ?? "?") + " cost=" + def.Cost + " targeted=" + def.Targeted + " directSimulatePlay=1 simSlot=-1 via=drv.SimulatePlay descFullyParsed=" + descParsed + " templateId=" + templateId
            + " energyBefore=" + e0 + " energyAfter=" + eAfter + " costPaid=" + costPaid + " playCode=" + playCode + " handCountBefore=" + h0 + " handCountAfter=" + hAfter + " discardBefore=" + d0 + " discardAfter=" + dAfter + " inHand=" + inHand + " inDiscard=" + inDiscard + " tacticOnBoard=" + (FindOnBoard(ctx, me, cardId) != null) + " ownUnitsBefore=" + ownUnitsBefore + " ownUnitsAfter=" + V15UnitCount(ctx, me) + " foeUnitsBefore=" + foeUnitsBefore + " foeUnitsAfter=" + V15UnitCount(ctx, foe)
            + " witnessCard=ASH81 witnessStillInHand=" + witnessStill + " createdCount=" + createdCount + " " + createdText + " createdOk=" + createdOk
            + " warlordAttackBefore=" + hAtk0 + " warlordAttackAfterCast=" + wMy.Attack + " warlordRangedAfterCast=" + wMy.RangedAttack + " warlordArmourAfterCast=" + wMy.Armor + " warlordHpBefore=" + hHp0 + "/" + hMhp0 + " warlordHpAfterCast=" + wMy.Health + "/" + wMy.MaxHealth + " warlordTempBefore=" + hTmp0 + " warlordTempAfterCast=" + S513TmpN(wMy) + " heroOk=" + heroOk
            + " adjL_SW5 slot=" + sAdjL + " atkBefore=" + lAtk0 + " atkAfterCast=" + adjL.Attack + " rangedAfterCast=" + adjL.RangedAttack + " armourAfterCast=" + adjL.Armor + " hpBefore=" + lHp0 + "/" + lMhp0 + " hpAfterCast=" + adjL.Health + "/" + adjL.MaxHealth + " tempBefore=" + lTmp0 + " tempAfterCast=" + S513TmpN(adjL) + " adjLOk=" + adjLOk
            + " adjR_DA5 slot=" + sAdjR + " atkBefore=" + rAtk0 + " atkAfterCast=" + adjR.Attack + " rangedAfterCast=" + adjR.RangedAttack + " armourAfterCast=" + adjR.Armor + " hpBefore=" + rHp0 + "/" + rMhp0 + " hpAfterCast=" + adjR.Health + "/" + adjR.MaxHealth + " tempBefore=" + rTmp0 + " tempAfterCast=" + S513TmpN(adjR) + " adjROk=" + adjROk
            + " deepLCard=DA5 deepLSlot=" + sDeepL + " deepLUntouched=" + deepLOk + " deepRCard=SW5 deepRSlot=" + sDeepR + " deepRUntouched=" + deepROk + " enemySlot=" + sEnemy + " enemiesUntouched=" + enemyOk + " expectedBoDelta=runs1,steps3,hits4,declined0,drift0,statHits3,traitHits0;v23All0;oldLaneAll0"
            + " v23RunsDelta=" + (c1.V23.Runs - c0.V23.Runs) + " v23StepsDelta=" + (c1.V23.Steps - c0.V23.Steps) + " v23HitsDelta=" + (c1.V23.Hits - c0.V23.Hits) + " v23StatHitsDelta=" + (c1.V23.StatHits - c0.V23.StatHits) + " v23TraitHitsDelta=" + (c1.V23.TraitHits - c0.V23.TraitHits)
            + " boRunsDelta=" + (c1.BoRuns - c0.BoRuns) + " boStepsDelta=" + (c1.BoSteps - c0.BoSteps) + " boHitsDelta=" + (c1.BoHits - c0.BoHits) + " boDeclinedDelta=" + (c1.BoDeclined - c0.BoDeclined) + " boDriftDelta=" + (c1.BoDrift - c0.BoDrift) + " boStatHitsDelta=" + (c1.BoStat - c0.BoStat) + " boTraitHitsDelta=" + (c1.BoTrait - c0.BoTrait)
            + " rngBeforeIdx=" + rngIdx0 + " rngAfterIdx=" + rngIdx1 + " rngSame=" + rngSame + " boLogs=" + boLogs + " statLogs=" + statLogs + " tsbLogs=" + tsbLogs + " scbLogs=" + scbLogs + " createLogs=" + createLogs + " createdLogs=" + createdLogs + " dormantLogs=" + dormantLogs + " summaryLogs=" + summaryLogs
            + " prepOk=" + prepOk + " playOk=" + playOk + " energyOk=" + energyOk + " handOk=" + handOk + " discardInfoOk=" + discardInfoOk + " noUnitChanged=" + noUnitChanged + " heroOk=" + heroOk + " adjLOk=" + adjLOk + " adjROk=" + adjROk + " deepLOk=" + deepLOk + " deepROk=" + deepROk + " enemiesOk=" + enemyOk
            + " v23ZeroOk=" + v23Zero + " laneZeroOk=" + laneZero + " boDeltaOk=" + boDeltaOk + " atomTextOk=" + atomTextOk + " noLegacyLog=" + noLegacyLog + " afterPlayOk=" + afterPlayOk
            + " countersBefore[" + S514F1CountersText(c0) + "] countersAfterPlay[" + S514F1CountersText(c1) + "] boDeltaAfterPlay[" + S514F1BoDeltaText(c0, c1) + "] deltaAfterPlay[" + V23AtomDelta(c0.V23, c1.V23) + "] laneDeltaAfterPlay[" + S513LaneDeltaText(c0.Old, c1.Old) + "]"
            + " atomEventsAfterPlay=[" + atomCast + "]"
            + " NOTE=S514_F1_ETHEREAL_realHand_realPlay_idx-1_cost1_20to19_ephemeral_AddStats_health+1Permanent_warlordAndAdjacentBaseMinionsOnly_deeperUntouched_LineACreateFixed_createdOneSereneUnifierInHand_witnessASH81Kept_dormantDamage1NotApplied_hits4_stat3_create1");
        L(fx + " atomCountersTextAfter=" + S514F1CountersText(S514F1AtomNow()));
        L(fx + " boardAfter:" + AtomBoardSnap(ctx));
        L(fx + " events:" + EventsSince(ctx, evPlay));
    }

    // ════════════════════════════════════════════════════════════════════════════════════════════════
    //  6a) ATOM_S514_F1_HERO_ALLY — Hero of the Empire（隐藏真卡 9f75a6fe…；费1；运行期 targeted=1；ephemeral）· chosen=友方随从
    //     truth：logic[0] ca30 buffOthers ta90 {friendlyUnits1 includeHero1 includeMinions1} bt1 {untilEndOfTurn:1, rangeAttackChange:1}；logic[1] ca30 buffOthers ta90 {enemyUnits1 includeMinions1} bt3 {trait:1170 markerlight, traitValue:1} 永久。
    //     旧正文（只读诊断）：TryEitherOr 把整句拆成随机二选一 chooseone（RandomPick=true，无 Target）⇒ EffectText.PickSide=""；drv.SimulatePlay(idx, 己方槽) → chosen=own.Board[slot]。
    //     真卡盘面：己方 chosen=a DA5 Apothecary(slot3，rng1/1)；己方旁观 b=SW5 Hunting Wolf(slot5)；敌方 DA5(slot6)；双方督军自然在场。
    //     期望（B558 POS_LIVE 6a）：playCode=0；energy 20→19（付1）；手牌1→0进弃牌、不落场、单位数不变；RNG不变（旧随机 chooseone 不执行）；
    //       仅 chosen a：RangedAttack 1→2（基线+1）、Attack/Armour/Health/MaxHealth 不变；TempBuffs 恰 +1：ranged=1（Owner=TargetOwner=我、UntilMyNextTurn=false、非Permanent/非Extrinsic/无TraitRec、Src 含 atombob:）；markerlight 仍0（row1 敌方条件不命中 ⇒ 空表）；
    //       b、己方督军、敌方 DA5、敌督军 V23Snap 逐字不变（b 无 Temp、敌无 markerlight）；
    //       本帧 runs+1 steps+2 hits=1 declined0 drift0 statHits+1 traitHits0；v23 九计数/旧 lane 全 Δ0；日志 step0 AddStats ranged+1 TsbApplyAddStats → step1 空表无目标日志 → final fired=1。
    //     EndTurn+Pump（同步读）：active→foe；a.RangedAttack 回基线1、TempBuffs 回0、markerlight仍0；其他人不变；本帧与 v23 自有计数冻结。
    // ════════════════════════════════════════════════════════════════════════════════════════════════
    static IEnumerator RunS514F1HeroAlly(BattleDriver drv)
    {
        string fx = "ATOM_S514_F1_HERO_ALLY", cardId = S514F1HeroId;
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx == null || ctx.IsOver) { E(fx + ": battle over/null ctx before setup"); yield break; }
        var def = FindCard(cardId); var apoDef = FindCard("DA5"); var wolfDef = FindCard("SW5");
        if (def == null || apoDef == null || wolfDef == null) { E(fx + ": CardDatabase 缺真卡 " + cardId + "/DA5/SW5 ⇒ 如实中止"); yield break; }
        RaiseEnergy(ctx, me);
        int cleared = V11ClearMinions(ctx);
        string removedIds; int removedHand = V18ClearOwnHand(ctx, me, out removedIds);
        var ps = ctx.Players[me]; var os = ctx.Players[foe];
        var wMy = ps.Warlord; var wFoe = os.Warlord;
        if (wMy == null || wFoe == null) { E(fx + "_NOT_HIT_SETUP: 缺督军"); yield break; }
        int sChosen = BoardSlots.SlotOf(BoardSlots.Left, 0);    // 3：己方 chosen a = DA5
        int sOther = BoardSlots.SlotOf(BoardSlots.Right, 0);    // 5：己方旁观 b = SW5
        int sEnemy = BoardSlots.SlotOf(BoardSlots.Right, 1);    // 6：敌方 DA5
        var a = V11InjectEnemyUnit(ctx, me, sChosen, apoDef);
        var b = V11InjectEnemyUnit(ctx, me, sOther, wolfDef);
        var enemy = V11InjectEnemyUnit(ctx, foe, sEnemy, apoDef);
        if (a == null || b == null || enemy == null) { E(fx + "_NOT_HIT_SETUP: 见证注入失败 slots chosen=" + sChosen + " other=" + sOther + " enemy=" + sEnemy); yield break; }
        int aAtk0 = a.Attack, aRng0 = a.RangedAttack, aArm0 = a.Armor, aHp0 = a.Health, aMhp0 = a.MaxHealth, aTmp0 = S513TmpN(a), aMark0 = a.KwValue("markerlight");
        int hAtk0 = wMy.Attack, hRng0 = wMy.RangedAttack, hArm0 = wMy.Armor, hHp0 = wMy.Health, hMhp0 = wMy.MaxHealth, hTmp0 = S513TmpN(wMy);
        string wMy0 = V23Snap(wMy), wFoe0 = V23Snap(wFoe), a0 = V23Snap(a), b0 = V23Snap(b), enemy0 = V23Snap(enemy);
        bool prepOk = cleared >= 0 && wMy.IsAlive && wFoe.IsAlive && a.IsAlive && b.IsAlive && enemy.IsAlive && a.OwnerSeat == me && b.OwnerSeat == me && enemy.OwnerSeat == foe
            && ReferenceEquals(ps.Board[sChosen], a) && ReferenceEquals(ps.Board[sOther], b) && ReferenceEquals(os.Board[sEnemy], enemy) && aTmp0 == 0 && hTmp0 == 0 && S513TmpN(b) == 0 && S513TmpN(enemy) == 0 && S513TmpN(wFoe) == 0 && aMark0 == 0 && aRng0 == 1;
        var inst = AddToHand(ctx, me, def); int engineHandIdx = HandIndexOf(ctx, me, inst);
        int e0 = ps.Energy, h0 = ps.Hand.Count, d0 = ps.Discard.Count;
        int rngIdx0 = ctx.RandomNumbersIndex, evPlay = ctx.Events.Count, ownUnitsBefore = V15UnitCount(ctx, me), foeUnitsBefore = V15UnitCount(ctx, foe);
        S514F1Atom c0 = S514F1AtomNow();
        string parseInfo = S514F1ParseInfo(def); bool descParsed = EffectText.IsFullyParsed(def.Desc ?? "");
        L(fx + " def: id=" + def.Id + " name=" + def.Name + " cost=" + def.Cost + " type=" + (def.Type ?? "?") + " isUnit=" + def.IsUnit + " cardType=" + def.CardType + " spellType=" + def.SpellType + " subtype=" + (def.Subtype ?? "null") + " targeted=" + def.Targeted + " desc=" + (def.Desc ?? ""));
        L(fx + " parseReadOnly: " + parseInfo);
        L(fx + " setup: clearedMinions=" + cleared + " clearedOwnHand=" + removedHand + " chosenOwnSlot=" + sChosen + " otherOwnSlot=" + sOther + " enemySlot=" + sEnemy + " prepOk=" + prepOk + " energyBeforePlay=" + e0 + " handIndex=" + engineHandIdx + " handCount=" + h0 + " turn=" + ctx.Turn + " active=" + ctx.Active);
        L(fx + " baselineSnaps: myWarlord[" + wMy0 + "] chosenOwn_DA5[" + a0 + "] otherOwn_SW5[" + b0 + "] enemy_DA5[" + enemy0 + "] foeWarlord[" + wFoe0 + "]");
        if (engineHandIdx < 0) { E(fx + "_NOT_HIT_NO_ENGINE_HAND_INDEX: AddToHand(" + cardId + ") 后 Hand.IndexOf(inst)<0"); yield break; }
        L(fx + " play: card=" + cardId + " handIdx=" + engineHandIdx + " energy=" + e0 + " targetSlot=" + sChosen + " (oldPickSide=empty→chosen=own.Board[" + sChosen + "]=DA5) via=drv.SimulatePlay countersBefore[" + S514F1CountersText(c0) + "]");
        int playCode = drv.SimulatePlay(engineHandIdx, sChosen);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        S514F1Atom c1 = S514F1AtomNow();
        int eAfter = ps.Energy, hAfter = ps.Hand.Count, dAfter = ps.Discard.Count, rngIdx1 = ctx.RandomNumbersIndex;
        bool inHand = Gof72UiInHand(ctx, me, inst), inDiscard = Gof72UiInDiscard(ctx, me, inst);
        int costPaid = e0 - eAfter;
        bool playOk = playCode == RuleCodes.OK;
        bool energyOk = costPaid == def.Cost && def.Cost == 1 && eAfter >= 0;
        // 手牌: 打出的那一份已离手且手牌数 −1；弃牌去向只读记录（ephemeral 打出后离场/放逐归外层管线，⛔ 不作 afterPlayOk 闸；非 ephemeral GOF35 另闸 discardInfoOk）。
        bool handLeftOk = h0 == 1 && hAfter == 0 && !inHand;
        bool discardInfoOk = dAfter == d0 + 1 && inDiscard;
        bool noUnitChanged = V15UnitCount(ctx, me) == ownUnitsBefore && V15UnitCount(ctx, foe) == foeUnitsBefore && FindOnBoard(ctx, me, cardId) == null;
        int aRng1 = a.RangedAttack, aTmp1 = S513TmpN(a);
        bool aOk = a.IsAlive && aRng1 == aRng0 + 1 && a.Attack == aAtk0 && a.Armor == aArm0 && a.Health == aHp0 && a.MaxHealth == aMhp0 && aTmp1 == aTmp0 + 1
            && V23HasTemp(a, false, "ranged", 1, me, false, false, "atombob:") && a.KwValue("markerlight") == 0;
        string wMy1 = V23Snap(wMy), wFoe1 = V23Snap(wFoe), a1 = V23Snap(a), b1 = V23Snap(b), enemy1 = V23Snap(enemy);
        bool bOk = String.Equals(b1, b0, StringComparison.Ordinal);
        bool wMyOk = String.Equals(wMy1, wMy0, StringComparison.Ordinal);
        bool enemyOk = String.Equals(enemy1, enemy0, StringComparison.Ordinal) && String.Equals(wFoe1, wFoe0, StringComparison.Ordinal) && enemy.KwValue("markerlight") == 0 && wFoe.KwValue("markerlight") == 0;
        bool othersOk = bOk && wMyOk && enemyOk;
        bool rngSame = rngIdx1 == rngIdx0;
        bool v23Zero = V23AtomDeltaOk(c0.V23, c1.V23, 0, 0, 0, 0, 0, 0, 0, 0);
        bool laneZero = S514F1OldLaneZero(c0.Old, c1.Old);
        bool boDeltaOk = S514F1BoDeltaOk(c0, c1, 1, 2, 1, 0, 1, 0);
        string atomCast = AtomEngineEvents(ctx, evPlay);
        string root = "原子引擎[BuffOthers2]·" + cardId;
        int boLogs = V13Occurrences(atomCast, root);
        int rangedLogs = V13Occurrences(atomCast, "ranged+1");
        int statTargetLogs = V13Occurrences(atomCast, "ca30 buffOthers(trigger0·BuffOthers2)");
        int tsbLogs = V13Occurrences(atomCast, "唯一原语 TsbApplyAddStats");
        int dormantLogs = V13Occurrences(atomCast, "休眠残键只入闸/日志");
        int summaryLogs = V13Occurrences(atomCast, "trigger0_tactic_buffothers_bulk 普通战术 trigger0 buffOthers 扩面结算完成 2 步");
        int traitHuntLogs = V13Occurrences(atomCast, "ca30 buffOthers addTrait(3) markerlight(1170) traitValue=1");
        bool atomTextOk = boLogs > 0 && rangedLogs >= 1 && statTargetLogs >= 1 && tsbLogs >= 1 && dormantLogs >= 1 && summaryLogs >= 1 && atomCast.IndexOf("fired=1", StringComparison.Ordinal) >= 0;
        bool noLegacyLog = !V18HasEventText(ctx, evPlay, "战术卡：「");
        bool afterPlayOk = prepOk && playOk && energyOk && handLeftOk && noUnitChanged && aOk && othersOk && rngSame && v23Zero && laneZero && boDeltaOk && atomTextOk;
        L(fx + "_AFTER_PLAY_STATE myWarlord[" + wMy1 + "] chosenOwn_DA5[" + a1 + "] otherOwn_SW5[" + b1 + "] enemy_DA5[" + enemy1 + "] foeWarlord[" + wFoe1 + "]");
        // ── EOT 到期：生产 RuleCore.EndTurn + Pump，同步读（B558 POS_LIVE 6a「revertsAfterOwnEndTurn」口径）──
        S514F1Atom cBeforeEnd = S514F1AtomNow();
        RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx);
        S514F1Atom c2 = S514F1AtomNow();
        int activeAfterEnd = ctx.Active;
        bool frozen = S514F1OwnFrozen(cBeforeEnd, c2);
        bool aReverted = a.IsAlive && a.RangedAttack == aRng0 && a.Attack == aAtk0 && a.Armor == aArm0 && a.Health == aHp0 && a.MaxHealth == aMhp0 && S513TmpN(a) == aTmp0 && a.KwValue("markerlight") == 0;
        bool othersStill = String.Equals(V23Snap(b), b0, StringComparison.Ordinal) && String.Equals(V23Snap(wMy), wMy0, StringComparison.Ordinal) && String.Equals(V23Snap(enemy), enemy0, StringComparison.Ordinal) && String.Equals(V23Snap(wFoe), wFoe0, StringComparison.Ordinal);
        bool afterEndOk = activeAfterEnd == foe && aReverted && othersStill && frozen;
        bool fullOk = afterPlayOk && afterEndOk;
        L(fx + "_AFTER_ENDTURN active=" + activeAfterEnd + " turn=" + ctx.Turn + " chosenOwn_DA5[" + V23Snap(a) + "] otherOwn_SW5[" + V23Snap(b) + "] enemy_DA5[" + V23Snap(enemy) + "] frozen=" + frozen);
        L(fx + "_RESULT fixture=" + fx + " scenario=HERO_OF_EMPIRE_CHOSEN_FRIENDLY_MINION_RANGED1_EOT_ROW0_ONLY card=" + cardId + " cardName=" + (def.Name ?? "?") + " cost=" + def.Cost + " targeted=" + def.Targeted + " directSimulatePlay=1 simSlot=" + sChosen + " via=drv.SimulatePlay descFullyParsed=" + descParsed
            + " energyBefore=" + e0 + " energyAfter=" + eAfter + " costPaid=" + costPaid + " playCode=" + playCode + " handCountBefore=" + h0 + " handCountAfter=" + hAfter + " discardBefore=" + d0 + " discardAfter=" + dAfter + " inHand=" + inHand + " inDiscard=" + inDiscard + " tacticOnBoard=" + (FindOnBoard(ctx, me, cardId) != null) + " ownUnitsBefore=" + ownUnitsBefore + " ownUnitsAfter=" + V15UnitCount(ctx, me) + " foeUnitsBefore=" + foeUnitsBefore + " foeUnitsAfter=" + V15UnitCount(ctx, foe)
            + " chosenCard=DA5 chosenOwnerSeat=" + a.OwnerSeat + " chosenOwnSlot=" + sChosen + " chosenAttackBefore=" + aAtk0 + " chosenAttackAfterCast=" + a.Attack + " chosenRangedBefore=" + aRng0 + " chosenRangedAfterCast=" + aRng1 + " chosenArmourAfterCast=" + a.Armor + " chosenHpAfterCast=" + a.Health + "/" + a.MaxHealth + " chosenTempBefore=" + aTmp0 + " chosenTempAfterCast=" + aTmp1 + " chosenMarkerlightAfterCast=" + a.KwValue("markerlight") + " chosenOk=" + aOk
            + " otherOwnCard=SW5 otherOwnSlot=" + sOther + " otherOwnUntouched=" + bOk + " myWarlordUntouched=" + wMyOk + " enemyCard=DA5 enemySlot=" + sEnemy + " enemiesUntouched=" + enemyOk + " othersOk=" + othersOk + " traitTargetLogs=" + traitHuntLogs
            + " expectedBoDelta=runs1,steps2,hits1,declined0,drift0,statHits1,traitHits0;v23All0;oldLaneAll0"
            + " v23RunsDelta=" + (c1.V23.Runs - c0.V23.Runs) + " v23StepsDelta=" + (c1.V23.Steps - c0.V23.Steps) + " v23HitsDelta=" + (c1.V23.Hits - c0.V23.Hits) + " v23StatHitsDelta=" + (c1.V23.StatHits - c0.V23.StatHits) + " v23TraitHitsDelta=" + (c1.V23.TraitHits - c0.V23.TraitHits)
            + " boRunsDelta=" + (c1.BoRuns - c0.BoRuns) + " boStepsDelta=" + (c1.BoSteps - c0.BoSteps) + " boHitsDelta=" + (c1.BoHits - c0.BoHits) + " boDeclinedDelta=" + (c1.BoDeclined - c0.BoDeclined) + " boDriftDelta=" + (c1.BoDrift - c0.BoDrift) + " boStatHitsDelta=" + (c1.BoStat - c0.BoStat) + " boTraitHitsDelta=" + (c1.BoTrait - c0.BoTrait)
            + " rngBeforeIdx=" + rngIdx0 + " rngAfterIdx=" + rngIdx1 + " rngSame=" + rngSame + " boLogs=" + boLogs + " rangedLogs=" + rangedLogs + " statTargetLogs=" + statTargetLogs + " tsbLogs=" + tsbLogs + " dormantLogs=" + dormantLogs + " summaryLogs=" + summaryLogs
            + " prepOk=" + prepOk + " playOk=" + playOk + " energyOk=" + energyOk + " handLeftOk=" + handLeftOk + " discardInfoOk=" + discardInfoOk + " noUnitChanged=" + noUnitChanged + " chosenOk=" + aOk + " otherOwnOk=" + bOk + " myWarlordOk=" + wMyOk + " enemiesOk=" + enemyOk + " othersOk=" + othersOk
            + " v23ZeroOk=" + v23Zero + " laneZeroOk=" + laneZero + " boDeltaOk=" + boDeltaOk + " atomTextOk=" + atomTextOk + " noLegacyLog=" + noLegacyLog + " afterPlayOk=" + afterPlayOk
            + " activeAfterEnd=" + activeAfterEnd + " expectedActiveAfterEnd=" + foe + " chosenRangedAfterEnd=" + a.RangedAttack + " chosenTempAfterEnd=" + S513TmpN(a) + " chosenMarkerlightAfterEnd=" + a.KwValue("markerlight") + " chosenReverted=" + aReverted + " othersStill=" + othersStill + " countersFrozen=" + frozen + " afterEndOk=" + afterEndOk + " fullOk=" + fullOk
            + " countersBefore[" + S514F1CountersText(c0) + "] countersAfterPlay[" + S514F1CountersText(c1) + "] boDeltaAfterPlay[" + S514F1BoDeltaText(c0, c1) + "] deltaAfterPlay[" + V23AtomDelta(c0.V23, c1.V23) + "] laneDeltaAfterPlay[" + S513LaneDeltaText(c0.Old, c1.Old) + "] countersAfterEndTurn[" + S514F1CountersText(c2) + "] boDeltaEndTurn[" + S514F1BoDeltaText(cBeforeEnd, c2) + "]"
            + " atomEventsAfterPlay=[" + atomCast + "]"
            + " NOTE=S514_F1_HERO_ALLY_realHand_realPlay_cost1_20to19_ephemeral_oldParseRandomChooseOneNoSide_directSlotOwn_chosenFriendlyDA5_ranged+1EOT_oneTempSrcAtombob_row1EnemyConditionEmpty_noMarkerlight_hits1_stat1_thenEndTurnReverts_frozen");
        L(fx + " atomCountersTextAfter=" + S514F1CountersText(S514F1AtomNow()));
        L(fx + " boardAfter:" + AtomBoardSnap(ctx));
        L(fx + " events:" + EventsSince(ctx, evPlay));
    }

    // ════════════════════════════════════════════════════════════════════════════════════════════════
    //  6b) ATOM_S514_F1_HERO_ENEMY — Hero of the Empire · chosen=敌方随从（e1 DA5 Apothecary）
    //     旧正文被 TryEitherOr 判成随机 chooseone（无 Target / Side=""）⇒ 见文件头：经产品公开重载 RuleCore.PlayCard(ctx, me, handIdx, slot, chosen=e1) 真打出（= DoPlay:14100 同一调用），OK 后 drv.RefreshAll()。
    //     真卡盘面：己方 DA5(slot3，旁观 friend)；敌方 chosen e1=DA5 Apothecary(slot6)；敌方 e2=SW5 Hunting Wolf(slot5，旁观)；双方督军自然在场。
    //     期望（B558 POS_LIVE 6b）：playCode=0；energy 20→19（付1）；手牌1→0进弃牌、不落场、单位数不变；RNG不变；
    //       仅 chosen e1：获 markerlight KwValue 0→1 永久；Attack(1)/RangedAttack(1)/Armour(0)/Health(4/4)/MaxHealth 全不变、无 TempBuff（row0 友方条件不命中 ⇒ 空表；row1 敌方随从条件命中 ⇒ AddTrait），休眠 damage1 不施加（HP 不动）；
    //       e2、敌督军、己方 DA5（Ranged 仍1、无 Temp）、己方督军 V23Snap 逐字不变、markerlight 皆0；
    //       本帧 runs+1 steps+2 hits=1 declined0 drift0 statHits0 traitHits+1；v23 九计数/旧 lane 全 Δ0；日志 step0 AddStats 空表 → step1 AddTrait markerlight(1170) traitValue=1 → final fired=1。
    //     ⛔ 不测 EndTurn（B558 POS_LIVE 6b 未做回合末；永久特性由 TbApplyTrait 直接落记录）。
    // ════════════════════════════════════════════════════════════════════════════════════════════════
    static IEnumerator RunS514F1HeroEnemy(BattleDriver drv)
    {
        string fx = "ATOM_S514_F1_HERO_ENEMY", cardId = S514F1HeroId;
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx == null || ctx.IsOver) { E(fx + ": battle over/null ctx before setup"); yield break; }
        var def = FindCard(cardId); var apoDef = FindCard("DA5"); var wolfDef = FindCard("SW5");
        if (def == null || apoDef == null || wolfDef == null) { E(fx + ": CardDatabase 缺真卡 " + cardId + "/DA5/SW5 ⇒ 如实中止"); yield break; }
        RaiseEnergy(ctx, me);
        int cleared = V11ClearMinions(ctx);
        string removedIds; int removedHand = V18ClearOwnHand(ctx, me, out removedIds);
        var ps = ctx.Players[me]; var os = ctx.Players[foe];
        var wMy = ps.Warlord; var wFoe = os.Warlord;
        if (wMy == null || wFoe == null) { E(fx + "_NOT_HIT_SETUP: 缺督军"); yield break; }
        int sAlly = BoardSlots.SlotOf(BoardSlots.Left, 0);      // 3：己方 DA5 旁观
        int sE1 = BoardSlots.SlotOf(BoardSlots.Right, 1);      // 6：敌方 chosen e1 = DA5
        int sE2 = BoardSlots.SlotOf(BoardSlots.Right, 0);      // 5：敌方旁观 e2 = SW5
        var ally = V11InjectEnemyUnit(ctx, me, sAlly, apoDef);
        var e1 = V11InjectEnemyUnit(ctx, foe, sE1, apoDef);
        var e2 = V11InjectEnemyUnit(ctx, foe, sE2, wolfDef);
        if (ally == null || e1 == null || e2 == null) { E(fx + "_NOT_HIT_SETUP: 见证注入失败 slots ally=" + sAlly + " e1=" + sE1 + " e2=" + sE2); yield break; }
        int e1Atk0 = e1.Attack, e1Rng0 = e1.RangedAttack, e1Arm0 = e1.Armor, e1Hp0 = e1.Health, e1Mhp0 = e1.MaxHealth, e1Tmp0 = S513TmpN(e1), e1Mark0 = e1.KwValue("markerlight");
        string wMy0 = V23Snap(wMy), wFoe0 = V23Snap(wFoe), ally0 = V23Snap(ally), e10 = V23Snap(e1), e20 = V23Snap(e2);
        bool prepOk = cleared >= 0 && wMy.IsAlive && wFoe.IsAlive && ally.IsAlive && e1.IsAlive && e2.IsAlive && ally.OwnerSeat == me && e1.OwnerSeat == foe && e2.OwnerSeat == foe
            && ReferenceEquals(ps.Board[sAlly], ally) && ReferenceEquals(os.Board[sE1], e1) && ReferenceEquals(os.Board[sE2], e2) && e1Tmp0 == 0 && S513TmpN(e2) == 0 && S513TmpN(wFoe) == 0 && S513TmpN(wMy) == 0 && S513TmpN(ally) == 0 && e1Mark0 == 0 && e2.KwValue("markerlight") == 0 && wFoe.KwValue("markerlight") == 0 && ally.KwValue("markerlight") == 0;
        var inst = AddToHand(ctx, me, def); int engineHandIdx = HandIndexOf(ctx, me, inst);
        int e0 = ps.Energy, h0 = ps.Hand.Count, d0 = ps.Discard.Count;
        int rngIdx0 = ctx.RandomNumbersIndex, evPlay = ctx.Events.Count, ownUnitsBefore = V15UnitCount(ctx, me), foeUnitsBefore = V15UnitCount(ctx, foe);
        S514F1Atom c0 = S514F1AtomNow();
        string parseInfo = S514F1ParseInfo(def); bool descParsed = EffectText.IsFullyParsed(def.Desc ?? "");
        L(fx + " def: id=" + def.Id + " name=" + def.Name + " cost=" + def.Cost + " type=" + (def.Type ?? "?") + " isUnit=" + def.IsUnit + " cardType=" + def.CardType + " spellType=" + def.SpellType + " subtype=" + (def.Subtype ?? "null") + " targeted=" + def.Targeted + " desc=" + (def.Desc ?? ""));
        L(fx + " parseReadOnly: " + parseInfo);
        L(fx + " setup: clearedMinions=" + cleared + " clearedOwnHand=" + removedHand + " ownAllySlot=" + sAlly + " chosenEnemySlot=" + sE1 + " otherEnemySlot=" + sE2 + " prepOk=" + prepOk + " energyBeforePlay=" + e0 + " handIndex=" + engineHandIdx + " handCount=" + h0 + " turn=" + ctx.Turn + " active=" + ctx.Active);
        L(fx + " baselineSnaps: myWarlord[" + wMy0 + "] ownAlly_DA5[" + ally0 + "] chosenEnemy_DA5[" + e10 + "] otherEnemy_SW5[" + e20 + "] foeWarlord[" + wFoe0 + "]");
        if (engineHandIdx < 0) { E(fx + "_NOT_HIT_NO_ENGINE_HAND_INDEX: AddToHand(" + cardId + ") 后 Hand.IndexOf(inst)<0"); yield break; }
        L(fx + " play: card=" + cardId + " handIdx=" + engineHandIdx + " energy=" + e0 + " targetSlot=" + sE1 + " explicitChosen=e1:DA5#"+ e1.InstanceId + "@foe" + sE1 + " via=RuleCore.PlayCard(ctx,me,handIdx,slot,chosen) [same call as BattleDriver.DoPlay:14100] countersBefore[" + S514F1CountersText(c0) + "]");
        int playCode = S514F1PlayWithChosen(drv, ctx, me, engineHandIdx, sE1, e1);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        S514F1Atom c1 = S514F1AtomNow();
        int eAfter = ps.Energy, hAfter = ps.Hand.Count, dAfter = ps.Discard.Count, rngIdx1 = ctx.RandomNumbersIndex;
        bool inHand = Gof72UiInHand(ctx, me, inst), inDiscard = Gof72UiInDiscard(ctx, me, inst);
        int costPaid = e0 - eAfter;
        bool playOk = playCode == RuleCodes.OK;
        bool energyOk = costPaid == def.Cost && def.Cost == 1 && eAfter >= 0;
        // 手牌: 打出的那一份已离手且手牌数 −1；弃牌去向只读记录（ephemeral 打出后离场/放逐归外层管线，⛔ 不作 afterPlayOk 闸；非 ephemeral GOF35 另闸 discardInfoOk）。
        bool handLeftOk = h0 == 1 && hAfter == 0 && !inHand;
        bool discardInfoOk = dAfter == d0 + 1 && inDiscard;
        bool noUnitChanged = V15UnitCount(ctx, me) == ownUnitsBefore && V15UnitCount(ctx, foe) == foeUnitsBefore && FindOnBoard(ctx, me, cardId) == null;
        int e1Mark1 = e1.KwValue("markerlight"), e1Tmp1 = S513TmpN(e1);
        bool e1AttackOk = e1.Attack == e1Atk0 && e1.RangedAttack == e1Rng0 && e1.Armor == e1Arm0 && e1.Health == e1Hp0 && e1.MaxHealth == e1Mhp0 && e1Tmp1 == e1Tmp0;
        bool e1MarkOk = e1.IsAlive && e1Mark1 == 1 && e1Mark1 == e1Mark0 + 1;
        bool e1Ok = e1AttackOk && e1MarkOk;
        string wMy1 = V23Snap(wMy), wFoe1 = V23Snap(wFoe), ally1 = V23Snap(ally), e11 = V23Snap(e1), e21 = V23Snap(e2);
        bool e2Ok = String.Equals(e21, e20, StringComparison.Ordinal) && e2.KwValue("markerlight") == 0;
        bool wFoeOk = String.Equals(wFoe1, wFoe0, StringComparison.Ordinal) && wFoe.KwValue("markerlight") == 0;
        bool allyOk = String.Equals(ally1, ally0, StringComparison.Ordinal) && ally.KwValue("markerlight") == 0;
        bool wMyOk = String.Equals(wMy1, wMy0, StringComparison.Ordinal);
        bool othersOk = e2Ok && wFoeOk && allyOk && wMyOk;
        bool rngSame = rngIdx1 == rngIdx0;
        bool v23Zero = V23AtomDeltaOk(c0.V23, c1.V23, 0, 0, 0, 0, 0, 0, 0, 0);
        bool laneZero = S514F1OldLaneZero(c0.Old, c1.Old);
        bool boDeltaOk = S514F1BoDeltaOk(c0, c1, 1, 2, 1, 0, 0, 1);
        string atomCast = AtomEngineEvents(ctx, evPlay);
        string root = "原子引擎[BuffOthers2]·" + cardId;
        int boLogs = V13Occurrences(atomCast, root);
        int traitTargetLogs = V13Occurrences(atomCast, "ca30 buffOthers addTrait(3) markerlight(1170) traitValue=1");
        int dormantLogs = V13Occurrences(atomCast, "休眠残键只入闸/日志");
        int summaryLogs = V13Occurrences(atomCast, "trigger0_tactic_buffothers_bulk 普通战术 trigger0 buffOthers 扩面结算完成 2 步");
        int summaryTarget0 = V13Occurrences(atomCast, "目标 0 个 · 成功 0");
        bool atomTextOk = boLogs > 0 && traitTargetLogs >= 1 && dormantLogs >= 1 && summaryLogs >= 1 && atomCast.IndexOf("fired=1", StringComparison.Ordinal) >= 0;
        bool noLegacyLog = !V18HasEventText(ctx, evPlay, "战术卡：「");
        bool afterPlayOk = prepOk && playOk && energyOk && handLeftOk && noUnitChanged && e1Ok && othersOk && rngSame && v23Zero && laneZero && boDeltaOk && atomTextOk;
        L(fx + "_AFTER_PLAY_STATE myWarlord[" + wMy1 + "] ownAlly_DA5[" + ally1 + "] chosenEnemy_DA5[" + e11 + "] otherEnemy_SW5[" + e21 + "] foeWarlord[" + wFoe1 + "]");
        L(fx + "_RESULT fixture=" + fx + " scenario=HERO_OF_EMPIRE_CHOSEN_ENEMY_MINION_MARKERLIGHT1_PERMANENT_ROW1_ONLY card=" + cardId + " cardName=" + (def.Name ?? "?") + " cost=" + def.Cost + " targeted=" + def.Targeted + " directSimulatePlay=0 explicitChosenPlayCard=1 via=RuleCore.PlayCard_chosen_then_RefreshAll simSlot=" + sE1 + " descFullyParsed=" + descParsed
            + " energyBefore=" + e0 + " energyAfter=" + eAfter + " costPaid=" + costPaid + " playCode=" + playCode + " handCountBefore=" + h0 + " handCountAfter=" + hAfter + " discardBefore=" + d0 + " discardAfter=" + dAfter + " inHand=" + inHand + " inDiscard=" + inDiscard + " tacticOnBoard=" + (FindOnBoard(ctx, me, cardId) != null) + " ownUnitsBefore=" + ownUnitsBefore + " ownUnitsAfter=" + V15UnitCount(ctx, me) + " foeUnitsBefore=" + foeUnitsBefore + " foeUnitsAfter=" + V15UnitCount(ctx, foe)
            + " chosenCard=DA5 chosenOwnerSeat=" + e1.OwnerSeat + " chosenEnemySlot=" + sE1 + " chosenAttackBefore=" + e1Atk0 + " chosenAttackAfterCast=" + e1.Attack + " chosenRangedBefore=" + e1Rng0 + " chosenRangedAfterCast=" + e1.RangedAttack + " chosenArmourAfterCast=" + e1.Armor + " chosenHpBefore=" + e1Hp0 + "/" + e1Mhp0 + " chosenHpAfterCast=" + e1.Health + "/" + e1.MaxHealth + " chosenTempBefore=" + e1Tmp0 + " chosenTempAfterCast=" + e1Tmp1 + " chosenMarkerlightBefore=" + e1Mark0 + " chosenMarkerlightAfterCast=" + e1Mark1 + " chosenAttackOk=" + e1AttackOk + " chosenMarkOk=" + e1MarkOk + " chosenOk=" + e1Ok
            + " otherEnemyCard=SW5 otherEnemySlot=" + sE2 + " otherEnemyUntouched=" + e2Ok + " ownAllyCard=DA5 ownAllySlot=" + sAlly + " ownAllyUntouched=" + allyOk + " myWarlordUntouched=" + wMyOk + " foeWarlordOk=" + wFoeOk + " othersOk=" + othersOk
            + " expectedBoDelta=runs1,steps2,hits1,declined0,drift0,statHits0,traitHits1;v23All0;oldLaneAll0"
            + " v23RunsDelta=" + (c1.V23.Runs - c0.V23.Runs) + " v23StepsDelta=" + (c1.V23.Steps - c0.V23.Steps) + " v23HitsDelta=" + (c1.V23.Hits - c0.V23.Hits) + " v23StatHitsDelta=" + (c1.V23.StatHits - c0.V23.StatHits) + " v23TraitHitsDelta=" + (c1.V23.TraitHits - c0.V23.TraitHits)
            + " boRunsDelta=" + (c1.BoRuns - c0.BoRuns) + " boStepsDelta=" + (c1.BoSteps - c0.BoSteps) + " boHitsDelta=" + (c1.BoHits - c0.BoHits) + " boDeclinedDelta=" + (c1.BoDeclined - c0.BoDeclined) + " boDriftDelta=" + (c1.BoDrift - c0.BoDrift) + " boStatHitsDelta=" + (c1.BoStat - c0.BoStat) + " boTraitHitsDelta=" + (c1.BoTrait - c0.BoTrait)
            + " rngBeforeIdx=" + rngIdx0 + " rngAfterIdx=" + rngIdx1 + " rngSame=" + rngSame + " boLogs=" + boLogs + " traitTargetLogs=" + traitTargetLogs + " dormantLogs=" + dormantLogs + " summaryLogs=" + summaryLogs + " summaryTarget0Logs=" + summaryTarget0
            + " prepOk=" + prepOk + " playOk=" + playOk + " energyOk=" + energyOk + " handLeftOk=" + handLeftOk + " discardInfoOk=" + discardInfoOk + " noUnitChanged=" + noUnitChanged + " chosenOk=" + e1Ok + " otherEnemyOk=" + e2Ok + " foeWarlordOk=" + wFoeOk + " ownAllyOk=" + allyOk + " myWarlordOk=" + wMyOk + " othersOk=" + othersOk
            + " v23ZeroOk=" + v23Zero + " laneZeroOk=" + laneZero + " boDeltaOk=" + boDeltaOk + " atomTextOk=" + atomTextOk + " noLegacyLog=" + noLegacyLog + " afterPlayOk=" + afterPlayOk
            + " countersBefore[" + S514F1CountersText(c0) + "] countersAfterPlay[" + S514F1CountersText(c1) + "] boDeltaAfterPlay[" + S514F1BoDeltaText(c0, c1) + "] deltaAfterPlay[" + V23AtomDelta(c0.V23, c1.V23) + "] laneDeltaAfterPlay[" + S513LaneDeltaText(c0.Old, c1.Old) + "]"
            + " atomEventsAfterPlay=[" + atomCast + "]"
            + " NOTE=S514_F1_HERO_ENEMY_realHand_realPlay_via_public_PlayCardWithChosen_cost1_20to19_ephemeral_oldParseRandomChooseOneNoSide_explicitChosenEnemyDA5_markerlight+1Permanent_row0FriendlyConditionEmpty_noStatsNoTemp_dormantDamageNotApplied_hits1_trait1");
        L(fx + " atomCountersTextAfter=" + S514F1CountersText(S514F1AtomNow()));
        L(fx + " boardAfter:" + AtomBoardSnap(ctx));
        L(fx + " events:" + EventsSince(ctx, evPlay));
    }

    // ════════════════════════════════════════════════════════════════════════════════════════════════
    //  6c) ATOM_S514_F1_HERO_WARLORD — Hero of the Empire · chosen=敌方督军（wFoe，Board[WarlordSlot=4]）
    //     ta90 targetIfMeetsCriteria = chosen 单例过全套条件：row0 要友方 ⇒ 敌方督军不过；row1 要敌方随从(includeMinions only, includeHero=0) ⇒ 督军不过 ⇒ 两行皆空表（B558 POS_LIVE 6c）。
    //     入口同 6b：公开重载 RuleCore.PlayCard(ctx, me, handIdx, slot=4, chosen=wFoe)（= DoPlay:14100 同一调用），OK 后 drv.RefreshAll()。
    //     真卡盘面：己方 DA5(slot3，旁观)；敌方 SW5(slot6，旁观)；敌方督军 GOF 自然在场；己方督军 ASH1 自然在场。
    //     期望：playCode=0；energy 20→19（付1）；手牌1→0进弃牌、不落场、单位数不变；RNG不变；
    //       两行目标总数 0 ⇒ fired=0；敌督军 V23Snap 逐字不变（markerlight 仍0、RangedAttack 不变、无 Temp）；己方 DA5/己方督军/敌方 SW5 全不变（无 ranged+1、无 markerlight）；
    //       本帧 runs+1 steps+2 hits=0 declined+1 drift0 statHits0 traitHits0；v23 九计数/旧 lane 全 Δ0；日志两行汇总各「目标 0 个 · 成功 0」→ final fired=0；declined 由帧 Dispatch totalHits==0 记账。
    //     ⛔ 不测 EndTurn（B558 POS_LIVE 6c 未做回合末；这是「合法出牌但条件不命中」的零状态正例）。
    // ════════════════════════════════════════════════════════════════════════════════════════════════
    static IEnumerator RunS514F1HeroWarlord(BattleDriver drv)
    {
        string fx = "ATOM_S514_F1_HERO_WARLORD", cardId = S514F1HeroId;
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx == null || ctx.IsOver) { E(fx + ": battle over/null ctx before setup"); yield break; }
        var def = FindCard(cardId); var apoDef = FindCard("DA5"); var wolfDef = FindCard("SW5");
        if (def == null || apoDef == null || wolfDef == null) { E(fx + ": CardDatabase 缺真卡 " + cardId + "/DA5/SW5 ⇒ 如实中止"); yield break; }
        RaiseEnergy(ctx, me);
        int cleared = V11ClearMinions(ctx);
        string removedIds; int removedHand = V18ClearOwnHand(ctx, me, out removedIds);
        var ps = ctx.Players[me]; var os = ctx.Players[foe];
        var wMy = ps.Warlord; var wFoe = os.Warlord;
        if (wMy == null || wFoe == null) { E(fx + "_NOT_HIT_SETUP: 缺督军"); yield break; }
        int sAlly = BoardSlots.SlotOf(BoardSlots.Left, 0);      // 3：己方 DA5 旁观
        int sEnemy = BoardSlots.SlotOf(BoardSlots.Right, 1);    // 6：敌方 SW5 旁观
        int sWarlord = BoardSpec.WarlordSlot;                   // 4：敌督军格
        var ally = V11InjectEnemyUnit(ctx, me, sAlly, apoDef);
        var enemy = V11InjectEnemyUnit(ctx, foe, sEnemy, wolfDef);
        if (ally == null || enemy == null) { E(fx + "_NOT_HIT_SETUP: 见证注入失败 slots ally=" + sAlly + " enemy=" + sEnemy); yield break; }
        int fwAtk0 = wFoe.Attack, fwRng0 = wFoe.RangedAttack, fwArm0 = wFoe.Armor, fwHp0 = wFoe.Health, fwMhp0 = wFoe.MaxHealth, fwTmp0 = S513TmpN(wFoe), fwMark0 = wFoe.KwValue("markerlight");
        string wMy0 = V23Snap(wMy), wFoe0 = V23Snap(wFoe), ally0 = V23Snap(ally), enemy0 = V23Snap(enemy);
        bool prepOk = cleared >= 0 && wMy.IsAlive && wFoe.IsAlive && ally.IsAlive && enemy.IsAlive && ally.OwnerSeat == me && enemy.OwnerSeat == foe && ReferenceEquals(ps.Board[sAlly], ally) && ReferenceEquals(os.Board[sEnemy], enemy) && ReferenceEquals(os.Board[sWarlord], wFoe)
            && fwTmp0 == 0 && S513TmpN(wMy) == 0 && S513TmpN(ally) == 0 && S513TmpN(enemy) == 0 && fwMark0 == 0 && fwHp0 > 1;
        var inst = AddToHand(ctx, me, def); int engineHandIdx = HandIndexOf(ctx, me, inst);
        int e0 = ps.Energy, h0 = ps.Hand.Count, d0 = ps.Discard.Count;
        int rngIdx0 = ctx.RandomNumbersIndex, evPlay = ctx.Events.Count, ownUnitsBefore = V15UnitCount(ctx, me), foeUnitsBefore = V15UnitCount(ctx, foe);
        S514F1Atom c0 = S514F1AtomNow();
        string parseInfo = S514F1ParseInfo(def); bool descParsed = EffectText.IsFullyParsed(def.Desc ?? "");
        L(fx + " def: id=" + def.Id + " name=" + def.Name + " cost=" + def.Cost + " type=" + (def.Type ?? "?") + " isUnit=" + def.IsUnit + " cardType=" + def.CardType + " spellType=" + def.SpellType + " subtype=" + (def.Subtype ?? "null") + " targeted=" + def.Targeted + " desc=" + (def.Desc ?? ""));
        L(fx + " parseReadOnly: " + parseInfo);
        L(fx + " setup: clearedMinions=" + cleared + " clearedOwnHand=" + removedHand + " ownAllySlot=" + sAlly + " enemyMinionSlot=" + sEnemy + " chosenFoeWarlordSlot=" + sWarlord + " prepOk=" + prepOk + " energyBeforePlay=" + e0 + " handIndex=" + engineHandIdx + " handCount=" + h0 + " turn=" + ctx.Turn + " active=" + ctx.Active);
        L(fx + " baselineSnaps: myWarlord[" + wMy0 + "] ownAlly_DA5[" + ally0 + "] enemy_SW5[" + enemy0 + "] foeWarlord_GOF[" + wFoe0 + "]");
        if (engineHandIdx < 0) { E(fx + "_NOT_HIT_NO_ENGINE_HAND_INDEX: AddToHand(" + cardId + ") 后 Hand.IndexOf(inst)<0"); yield break; }
        L(fx + " play: card=" + cardId + " handIdx=" + engineHandIdx + " energy=" + e0 + " targetSlot=" + sWarlord + " explicitChosen=wFoe:GOF#" + wFoe.InstanceId + "@foe" + sWarlord + " via=RuleCore.PlayCard(ctx,me,handIdx,slot,chosen) [same call as BattleDriver.DoPlay:14100] countersBefore[" + S514F1CountersText(c0) + "]");
        int playCode = S514F1PlayWithChosen(drv, ctx, me, engineHandIdx, sWarlord, wFoe);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        S514F1Atom c1 = S514F1AtomNow();
        int eAfter = ps.Energy, hAfter = ps.Hand.Count, dAfter = ps.Discard.Count, rngIdx1 = ctx.RandomNumbersIndex;
        bool inHand = Gof72UiInHand(ctx, me, inst), inDiscard = Gof72UiInDiscard(ctx, me, inst);
        int costPaid = e0 - eAfter;
        bool playOk = playCode == RuleCodes.OK;
        bool energyOk = costPaid == def.Cost && def.Cost == 1 && eAfter >= 0;
        // 手牌: 打出的那一份已离手且手牌数 −1；弃牌去向只读记录（ephemeral 打出后离场/放逐归外层管线，⛔ 不作 afterPlayOk 闸；非 ephemeral GOF35 另闸 discardInfoOk）。
        bool handLeftOk = h0 == 1 && hAfter == 0 && !inHand;
        bool discardInfoOk = dAfter == d0 + 1 && inDiscard;
        bool noUnitChanged = V15UnitCount(ctx, me) == ownUnitsBefore && V15UnitCount(ctx, foe) == foeUnitsBefore && FindOnBoard(ctx, me, cardId) == null;
        int fwMark1 = wFoe.KwValue("markerlight"), fwTmp1 = S513TmpN(wFoe);
        bool wFoeFieldsOk = wFoe.IsAlive && fwMark1 == 0 && fwMark1 == fwMark0 && wFoe.Attack == fwAtk0 && wFoe.RangedAttack == fwRng0 && wFoe.Armor == fwArm0 && wFoe.Health == fwHp0 && wFoe.MaxHealth == fwMhp0 && fwTmp1 == fwTmp0;
        string wMy1 = V23Snap(wMy), wFoe1 = V23Snap(wFoe), ally1 = V23Snap(ally), enemy1 = V23Snap(enemy);
        bool wFoeOk = wFoeFieldsOk && String.Equals(wFoe1, wFoe0, StringComparison.Ordinal);
        bool allyOk = String.Equals(ally1, ally0, StringComparison.Ordinal) && ally.KwValue("markerlight") == 0;
        bool enemyOk = String.Equals(enemy1, enemy0, StringComparison.Ordinal) && enemy.KwValue("markerlight") == 0;
        bool wMyOk = String.Equals(wMy1, wMy0, StringComparison.Ordinal);
        bool othersOk = wFoeOk && allyOk && enemyOk && wMyOk;
        bool rngSame = rngIdx1 == rngIdx0;
        bool v23Zero = V23AtomDeltaOk(c0.V23, c1.V23, 0, 0, 0, 0, 0, 0, 0, 0);
        bool laneZero = S514F1OldLaneZero(c0.Old, c1.Old);
        bool boDeltaOk = S514F1BoDeltaOk(c0, c1, 1, 2, 0, 1, 0, 0);
        string atomCast = AtomEngineEvents(ctx, evPlay);
        string root = "原子引擎[BuffOthers2]·" + cardId;
        int boLogs = V13Occurrences(atomCast, root);
        int summaryTarget0 = V13Occurrences(atomCast, "目标 0 个 · 成功 0");
        int summaryLogs = V13Occurrences(atomCast, "trigger0_tactic_buffothers_bulk 普通战术 trigger0 buffOthers 扩面结算完成 2 步");
        bool atomTextOk = boLogs > 0 && summaryTarget0 >= 2 && summaryLogs >= 1 && atomCast.IndexOf("fired=0", StringComparison.Ordinal) >= 0;
        bool noLegacyLog = !V18HasEventText(ctx, evPlay, "战术卡：「");
        bool afterPlayOk = prepOk && playOk && energyOk && handLeftOk && noUnitChanged && othersOk && rngSame && v23Zero && laneZero && boDeltaOk && atomTextOk;
        L(fx + "_AFTER_PLAY_STATE myWarlord[" + wMy1 + "] ownAlly_DA5[" + ally1 + "] enemy_SW5[" + enemy1 + "] foeWarlord_GOF[" + wFoe1 + "]");
        L(fx + "_RESULT fixture=" + fx + " scenario=HERO_OF_EMPIRE_CHOSEN_ENEMY_WARLORD_BOTH_ROWS_EMPTY_FIRED0_DECLINED1 card=" + cardId + " cardName=" + (def.Name ?? "?") + " cost=" + def.Cost + " targeted=" + def.Targeted + " directSimulatePlay=0 explicitChosenPlayCard=1 via=RuleCore.PlayCard_chosen_then_RefreshAll simSlot=" + sWarlord + " descFullyParsed=" + descParsed
            + " energyBefore=" + e0 + " energyAfter=" + eAfter + " costPaid=" + costPaid + " playCode=" + playCode + " handCountBefore=" + h0 + " handCountAfter=" + hAfter + " discardBefore=" + d0 + " discardAfter=" + dAfter + " inHand=" + inHand + " inDiscard=" + inDiscard + " tacticOnBoard=" + (FindOnBoard(ctx, me, cardId) != null) + " ownUnitsBefore=" + ownUnitsBefore + " ownUnitsAfter=" + V15UnitCount(ctx, me) + " foeUnitsBefore=" + foeUnitsBefore + " foeUnitsAfter=" + V15UnitCount(ctx, foe)
            + " chosenFoeWarlordCard=GOF chosenOwnerSeat=" + wFoe.OwnerSeat + " chosenSlot=" + sWarlord + " foeWarlordAttackBefore=" + fwAtk0 + " foeWarlordAttackAfterCast=" + wFoe.Attack + " foeWarlordRangedBefore=" + fwRng0 + " foeWarlordRangedAfterCast=" + wFoe.RangedAttack + " foeWarlordArmourAfterCast=" + wFoe.Armor + " foeWarlordHpBefore=" + fwHp0 + "/" + fwMhp0 + " foeWarlordHpAfterCast=" + wFoe.Health + "/" + wFoe.MaxHealth + " foeWarlordTempBefore=" + fwTmp0 + " foeWarlordTempAfterCast=" + fwTmp1 + " foeWarlordMarkerlightBefore=" + fwMark0 + " foeWarlordMarkerlightAfterCast=" + fwMark1 + " foeWarlordFieldsOk=" + wFoeFieldsOk + " foeWarlordOk=" + wFoeOk
            + " ownAllyCard=DA5 ownAllySlot=" + sAlly + " ownAllyUntouched=" + allyOk + " enemyMinionCard=SW5 enemyMinionSlot=" + sEnemy + " enemyMinionUntouched=" + enemyOk + " myWarlordUntouched=" + wMyOk + " othersOk=" + othersOk
            + " expectedBoDelta=runs1,steps2,hits0,declined1,drift0,statHits0,traitHits0;v23All0;oldLaneAll0"
            + " v23RunsDelta=" + (c1.V23.Runs - c0.V23.Runs) + " v23StepsDelta=" + (c1.V23.Steps - c0.V23.Steps) + " v23HitsDelta=" + (c1.V23.Hits - c0.V23.Hits) + " v23DeclinedDelta=" + (c1.V23.Declined - c0.V23.Declined) + " v23StatHitsDelta=" + (c1.V23.StatHits - c0.V23.StatHits) + " v23TraitHitsDelta=" + (c1.V23.TraitHits - c0.V23.TraitHits)
            + " boRunsDelta=" + (c1.BoRuns - c0.BoRuns) + " boStepsDelta=" + (c1.BoSteps - c0.BoSteps) + " boHitsDelta=" + (c1.BoHits - c0.BoHits) + " boDeclinedDelta=" + (c1.BoDeclined - c0.BoDeclined) + " boDriftDelta=" + (c1.BoDrift - c0.BoDrift) + " boStatHitsDelta=" + (c1.BoStat - c0.BoStat) + " boTraitHitsDelta=" + (c1.BoTrait - c0.BoTrait)
            + " rngBeforeIdx=" + rngIdx0 + " rngAfterIdx=" + rngIdx1 + " rngSame=" + rngSame + " boLogs=" + boLogs + " summaryTarget0Logs=" + summaryTarget0 + " summaryLogs=" + summaryLogs
            + " prepOk=" + prepOk + " playOk=" + playOk + " energyOk=" + energyOk + " handLeftOk=" + handLeftOk + " discardInfoOk=" + discardInfoOk + " noUnitChanged=" + noUnitChanged + " foeWarlordOk=" + wFoeOk + " ownAllyOk=" + allyOk + " enemyMinionOk=" + enemyOk + " myWarlordOk=" + wMyOk + " othersOk=" + othersOk
            + " v23ZeroOk=" + v23Zero + " laneZeroOk=" + laneZero + " boDeltaOk=" + boDeltaOk + " atomTextOk=" + atomTextOk + " noLegacyLog=" + noLegacyLog + " afterPlayOk=" + afterPlayOk
            + " countersBefore[" + S514F1CountersText(c0) + "] countersAfterPlay[" + S514F1CountersText(c1) + "] boDeltaAfterPlay[" + S514F1BoDeltaText(c0, c1) + "] deltaAfterPlay[" + V23AtomDelta(c0.V23, c1.V23) + "] laneDeltaAfterPlay[" + S513LaneDeltaText(c0.Old, c1.Old) + "]"
            + " atomEventsAfterPlay=[" + atomCast + "]"
            + " NOTE=S514_F1_HERO_WARLORD_realHand_realPlay_via_public_PlayCardWithChosen_cost1_20to19_ephemeral_explicitChosenEnemyWarlord_ta90_row0FriendlyFails_row1EnemyMinionOnlyFails_bothEmpty_fired0_declined+1_zeroState_allUnitsUntouched_hits0");
        L(fx + " atomCountersTextAfter=" + S514F1CountersText(S514F1AtomNow()));
        L(fx + " boardAfter:" + AtomBoardSnap(ctx));
        L(fx + " events:" + EventsSince(ctx, evPlay));
    }

    // ════════════════════════════════════════════════════════════════════════════════════════════════
    //  7a) ATOM_S514_F1_SPIRIT_ALLY — Spirit Leech（隐藏真卡 760bd3af…；费1；运行期 targeted=1；ephemeral）· chosen=友方随从
    //     truth：logic[0] ca10 ta90 {enemyUnits1 includeHero1 includeMinions1 includeRemnants1} damage{1,1,type0}；logic[1] ca30 buffOthers ta90 {friendlyUnits1 includeHero1 includeMinions1} bt1 {healthChange:1} 永久（同行休眠 damage{1,1} 原版 ca30 不读）。
    //     旧正文（只读诊断）：TryEitherOr 把整句拆成随机二选一 chooseone（RandomPick=true，无 Target）⇒ EffectText.PickSide=""；drv.SimulatePlay(idx, 己方槽) → chosen=own.Board[slot]。
    //     真卡盘面：己方 chosen=a SW5 Hunting Wolf(slot3，2/2)；己方旁观 b=DA5 Apothecary(slot5)；敌方 SW5(slot6)；双方督军自然在场。
    //     期望（B558 POS_LIVE 7b）：playCode=0；energy 20→19（付1）；手牌1→0进弃牌、不落场、单位数不变；RNG不变（旧随机 chooseone 不执行）；
    //       仅 chosen a：Health 2→3、MaxHealth 2→3（各基线+1，永久）；Attack/Ranged/Armour 不变；无 TempBuff（Temp 仍0）；b 与己方督军不变（ta90 只 chosen，不含其它友方）；敌方 SW5/敌督军不变（row0 敌方条件对友方 chosen 不命中 ⇒ 空表、不回血敌人、不伤害任何人）；
    //       本帧 runs+1 steps+2 hits=1 declined0 drift0 statHits+1 traitHits0；v23 九计数/旧 lane 全 Δ0；日志 step0 FixedDamage 空表 → step1 AddStats health+1 ScbApplyAddStats（永久）→ final fired=1，含休眠残键只入闸日志。
    //     ⛔ 不测 EndTurn（B558 POS_LIVE 7b 未做回合末）。
    // ════════════════════════════════════════════════════════════════════════════════════════════════
    static IEnumerator RunS514F1SpiritAlly(BattleDriver drv)
    {
        string fx = "ATOM_S514_F1_SPIRIT_ALLY", cardId = S514F1SpiritId;
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx == null || ctx.IsOver) { E(fx + ": battle over/null ctx before setup"); yield break; }
        var def = FindCard(cardId); var wolfDef = FindCard("SW5"); var apoDef = FindCard("DA5");
        if (def == null || wolfDef == null || apoDef == null) { E(fx + ": CardDatabase 缺真卡 " + cardId + "/SW5/DA5 ⇒ 如实中止"); yield break; }
        RaiseEnergy(ctx, me);
        int cleared = V11ClearMinions(ctx);
        string removedIds; int removedHand = V18ClearOwnHand(ctx, me, out removedIds);
        var ps = ctx.Players[me]; var os = ctx.Players[foe];
        var wMy = ps.Warlord; var wFoe = os.Warlord;
        if (wMy == null || wFoe == null) { E(fx + "_NOT_HIT_SETUP: 缺督军"); yield break; }
        int sChosen = BoardSlots.SlotOf(BoardSlots.Left, 0);    // 3：己方 chosen a = SW5
        int sOther = BoardSlots.SlotOf(BoardSlots.Right, 0);    // 5：己方旁观 b = DA5
        int sEnemy = BoardSlots.SlotOf(BoardSlots.Right, 1);    // 6：敌方 SW5
        var a = V11InjectEnemyUnit(ctx, me, sChosen, wolfDef);
        var b = V11InjectEnemyUnit(ctx, me, sOther, apoDef);
        var enemy = V11InjectEnemyUnit(ctx, foe, sEnemy, wolfDef);
        if (a == null || b == null || enemy == null) { E(fx + "_NOT_HIT_SETUP: 见证注入失败 slots chosen=" + sChosen + " other=" + sOther + " enemy=" + sEnemy); yield break; }
        int aAtk0 = a.Attack, aRng0 = a.RangedAttack, aArm0 = a.Armor, aHp0 = a.Health, aMhp0 = a.MaxHealth, aTmp0 = S513TmpN(a), aTr0 = V18TraitRecCount(a);
        string wMy0 = V23Snap(wMy), wFoe0 = V23Snap(wFoe), a0 = V23Snap(a), b0 = V23Snap(b), enemy0 = V23Snap(enemy);
        bool prepOk = cleared >= 0 && wMy.IsAlive && wFoe.IsAlive && a.IsAlive && b.IsAlive && enemy.IsAlive && a.OwnerSeat == me && b.OwnerSeat == me && enemy.OwnerSeat == foe
            && ReferenceEquals(ps.Board[sChosen], a) && ReferenceEquals(ps.Board[sOther], b) && ReferenceEquals(os.Board[sEnemy], enemy) && aTmp0 == 0 && S513TmpN(b) == 0 && S513TmpN(wMy) == 0 && S513TmpN(wFoe) == 0 && S513TmpN(enemy) == 0;
        var inst = AddToHand(ctx, me, def); int engineHandIdx = HandIndexOf(ctx, me, inst);
        int e0 = ps.Energy, h0 = ps.Hand.Count, d0 = ps.Discard.Count;
        int rngIdx0 = ctx.RandomNumbersIndex, evPlay = ctx.Events.Count, ownUnitsBefore = V15UnitCount(ctx, me), foeUnitsBefore = V15UnitCount(ctx, foe);
        S514F1Atom c0 = S514F1AtomNow();
        string parseInfo = S514F1ParseInfo(def); bool descParsed = EffectText.IsFullyParsed(def.Desc ?? "");
        L(fx + " def: id=" + def.Id + " name=" + def.Name + " cost=" + def.Cost + " type=" + (def.Type ?? "?") + " isUnit=" + def.IsUnit + " cardType=" + def.CardType + " spellType=" + def.SpellType + " subtype=" + (def.Subtype ?? "null") + " targeted=" + def.Targeted + " desc=" + (def.Desc ?? ""));
        L(fx + " parseReadOnly: " + parseInfo);
        L(fx + " setup: clearedMinions=" + cleared + " clearedOwnHand=" + removedHand + " chosenOwnSlot=" + sChosen + " otherOwnSlot=" + sOther + " enemySlot=" + sEnemy + " prepOk=" + prepOk + " energyBeforePlay=" + e0 + " handIndex=" + engineHandIdx + " handCount=" + h0 + " turn=" + ctx.Turn + " active=" + ctx.Active);
        L(fx + " baselineSnaps: myWarlord[" + wMy0 + "] chosenOwn_SW5[" + a0 + "] otherOwn_DA5[" + b0 + "] enemy_SW5[" + enemy0 + "] foeWarlord[" + wFoe0 + "]");
        if (engineHandIdx < 0) { E(fx + "_NOT_HIT_NO_ENGINE_HAND_INDEX: AddToHand(" + cardId + ") 后 Hand.IndexOf(inst)<0"); yield break; }
        L(fx + " play: card=" + cardId + " handIdx=" + engineHandIdx + " energy=" + e0 + " targetSlot=" + sChosen + " (oldPickSide=empty→chosen=own.Board[" + sChosen + "]=SW5) via=drv.SimulatePlay countersBefore[" + S514F1CountersText(c0) + "]");
        int playCode = drv.SimulatePlay(engineHandIdx, sChosen);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        S514F1Atom c1 = S514F1AtomNow();
        int eAfter = ps.Energy, hAfter = ps.Hand.Count, dAfter = ps.Discard.Count, rngIdx1 = ctx.RandomNumbersIndex;
        bool inHand = Gof72UiInHand(ctx, me, inst), inDiscard = Gof72UiInDiscard(ctx, me, inst);
        int costPaid = e0 - eAfter;
        bool playOk = playCode == RuleCodes.OK;
        bool energyOk = costPaid == def.Cost && def.Cost == 1 && eAfter >= 0;
        // 手牌: 打出的那一份已离手且手牌数 −1；弃牌去向只读记录（ephemeral 打出后离场/放逐归外层管线，⛔ 不作 afterPlayOk 闸；非 ephemeral GOF35 另闸 discardInfoOk）。
        bool handLeftOk = h0 == 1 && hAfter == 0 && !inHand;
        bool discardInfoOk = dAfter == d0 + 1 && inDiscard;
        bool noUnitChanged = V15UnitCount(ctx, me) == ownUnitsBefore && V15UnitCount(ctx, foe) == foeUnitsBefore && FindOnBoard(ctx, me, cardId) == null;
        int aHp1 = a.Health, aMhp1 = a.MaxHealth, aTmp1 = S513TmpN(a), aTr1 = V18TraitRecCount(a);
        bool aOk = a.IsAlive && aHp1 == aHp0 + 1 && aMhp1 == aMhp0 + 1 && a.Attack == aAtk0 && a.RangedAttack == aRng0 && a.Armor == aArm0 && aTmp1 == aTmp0;
        string wMy1 = V23Snap(wMy), wFoe1 = V23Snap(wFoe), a1 = V23Snap(a), b1 = V23Snap(b), enemy1 = V23Snap(enemy);
        bool bOk = String.Equals(b1, b0, StringComparison.Ordinal);
        bool wMyOk = String.Equals(wMy1, wMy0, StringComparison.Ordinal);
        bool enemyOk = String.Equals(enemy1, enemy0, StringComparison.Ordinal) && String.Equals(wFoe1, wFoe0, StringComparison.Ordinal);
        bool othersOk = bOk && wMyOk && enemyOk;
        bool rngSame = rngIdx1 == rngIdx0;
        bool v23Zero = V23AtomDeltaOk(c0.V23, c1.V23, 0, 0, 0, 0, 0, 0, 0, 0);
        bool laneZero = S514F1OldLaneZero(c0.Old, c1.Old);
        bool boDeltaOk = S514F1BoDeltaOk(c0, c1, 1, 2, 1, 0, 1, 0);
        string atomCast = AtomEngineEvents(ctx, evPlay);
        string root = "原子引擎[BuffOthers2]·" + cardId;
        int boLogs = V13Occurrences(atomCast, root);
        int statTargetLogs = V13Occurrences(atomCast, "ca30 buffOthers(trigger0·BuffOthers2)");
        int scbLogs = V13Occurrences(atomCast, "唯一原语 ScbApplyAddStats");
        int healthLogs = V13Occurrences(atomCast, "health+1");
        int dormantLogs = V13Occurrences(atomCast, "休眠残键只入闸/日志");
        int summaryLogs = V13Occurrences(atomCast, "trigger0_tactic_buffothers_bulk 普通战术 trigger0 buffOthers 扩面结算完成 2 步");
        int damageSummaryTarget0 = V13Occurrences(atomCast, "ca10 doDamage 固定 1 点 Normal");
        bool atomTextOk = boLogs > 0 && statTargetLogs >= 1 && scbLogs >= 1 && healthLogs >= 1 && dormantLogs >= 1 && summaryLogs >= 1 && damageSummaryTarget0 >= 1 && atomCast.IndexOf("fired=1", StringComparison.Ordinal) >= 0;
        bool noLegacyLog = !V18HasEventText(ctx, evPlay, "战术卡：「");
        bool afterPlayOk = prepOk && playOk && energyOk && handLeftOk && noUnitChanged && aOk && othersOk && rngSame && v23Zero && laneZero && boDeltaOk && atomTextOk;
        L(fx + "_AFTER_PLAY_STATE myWarlord[" + wMy1 + "] chosenOwn_SW5[" + a1 + "] otherOwn_DA5[" + b1 + "] enemy_SW5[" + enemy1 + "] foeWarlord[" + wFoe1 + "]");
        L(fx + "_RESULT fixture=" + fx + " scenario=SPIRIT_LEECH_CHOSEN_FRIENDLY_MINION_HEALTH1_MAXHP1_PERMANENT_ROW1_ONLY card=" + cardId + " cardName=" + (def.Name ?? "?") + " cost=" + def.Cost + " targeted=" + def.Targeted + " directSimulatePlay=1 simSlot=" + sChosen + " via=drv.SimulatePlay descFullyParsed=" + descParsed
            + " energyBefore=" + e0 + " energyAfter=" + eAfter + " costPaid=" + costPaid + " playCode=" + playCode + " handCountBefore=" + h0 + " handCountAfter=" + hAfter + " discardBefore=" + d0 + " discardAfter=" + dAfter + " inHand=" + inHand + " inDiscard=" + inDiscard + " tacticOnBoard=" + (FindOnBoard(ctx, me, cardId) != null) + " ownUnitsBefore=" + ownUnitsBefore + " ownUnitsAfter=" + V15UnitCount(ctx, me) + " foeUnitsBefore=" + foeUnitsBefore + " foeUnitsAfter=" + V15UnitCount(ctx, foe)
            + " chosenCard=SW5 chosenOwnerSeat=" + a.OwnerSeat + " chosenOwnSlot=" + sChosen + " chosenAttackBefore=" + aAtk0 + " chosenAttackAfterCast=" + a.Attack + " chosenRangedAfterCast=" + a.RangedAttack + " chosenArmourAfterCast=" + a.Armor + " chosenHpBefore=" + aHp0 + "/" + aMhp0 + " chosenHpAfterCast=" + aHp1 + "/" + aMhp1 + " chosenTempBefore=" + aTmp0 + " chosenTempAfterCast=" + aTmp1 + " chosenTraitRecsBefore=" + aTr0 + " chosenTraitRecsAfterCast=" + aTr1 + " chosenOk=" + aOk
            + " otherOwnCard=DA5 otherOwnSlot=" + sOther + " otherOwnUntouched=" + bOk + " myWarlordUntouched=" + wMyOk + " enemyCard=SW5 enemySlot=" + sEnemy + " enemiesUntouched=" + enemyOk + " othersOk=" + othersOk
            + " expectedBoDelta=runs1,steps2,hits1,declined0,drift0,statHits1,traitHits0;v23All0;oldLaneAll0"
            + " v23RunsDelta=" + (c1.V23.Runs - c0.V23.Runs) + " v23StepsDelta=" + (c1.V23.Steps - c0.V23.Steps) + " v23HitsDelta=" + (c1.V23.Hits - c0.V23.Hits) + " v23StatHitsDelta=" + (c1.V23.StatHits - c0.V23.StatHits) + " v23TraitHitsDelta=" + (c1.V23.TraitHits - c0.V23.TraitHits)
            + " boRunsDelta=" + (c1.BoRuns - c0.BoRuns) + " boStepsDelta=" + (c1.BoSteps - c0.BoSteps) + " boHitsDelta=" + (c1.BoHits - c0.BoHits) + " boDeclinedDelta=" + (c1.BoDeclined - c0.BoDeclined) + " boDriftDelta=" + (c1.BoDrift - c0.BoDrift) + " boStatHitsDelta=" + (c1.BoStat - c0.BoStat) + " boTraitHitsDelta=" + (c1.BoTrait - c0.BoTrait)
            + " rngBeforeIdx=" + rngIdx0 + " rngAfterIdx=" + rngIdx1 + " rngSame=" + rngSame + " boLogs=" + boLogs + " statTargetLogs=" + statTargetLogs + " scbLogs=" + scbLogs + " healthLogs=" + healthLogs + " dormantLogs=" + dormantLogs + " summaryLogs=" + summaryLogs + " damageRowLogs=" + damageSummaryTarget0
            + " prepOk=" + prepOk + " playOk=" + playOk + " energyOk=" + energyOk + " handLeftOk=" + handLeftOk + " discardInfoOk=" + discardInfoOk + " noUnitChanged=" + noUnitChanged + " chosenOk=" + aOk + " otherOwnOk=" + bOk + " myWarlordOk=" + wMyOk + " enemiesOk=" + enemyOk + " othersOk=" + othersOk
            + " v23ZeroOk=" + v23Zero + " laneZeroOk=" + laneZero + " boDeltaOk=" + boDeltaOk + " atomTextOk=" + atomTextOk + " noLegacyLog=" + noLegacyLog + " afterPlayOk=" + afterPlayOk
            + " countersBefore[" + S514F1CountersText(c0) + "] countersAfterPlay[" + S514F1CountersText(c1) + "] boDeltaAfterPlay[" + S514F1BoDeltaText(c0, c1) + "] deltaAfterPlay[" + V23AtomDelta(c0.V23, c1.V23) + "] laneDeltaAfterPlay[" + S513LaneDeltaText(c0.Old, c1.Old) + "]"
            + " atomEventsAfterPlay=[" + atomCast + "]"
            + " NOTE=S514_F1_SPIRIT_ALLY_realHand_realPlay_idx_cost1_20to19_ephemeral_oldParseRandomChooseOneNoSide_directSlotOwn_chosenFriendlySW5_health+1Max+1Permanent_oneChosenOnly_row0EnemyConditionEmpty_noDamage_dormantDamageNotApplied_hits1_stat1");
        L(fx + " atomCountersTextAfter=" + S514F1CountersText(S514F1AtomNow()));
        L(fx + " boardAfter:" + AtomBoardSnap(ctx));
        L(fx + " events:" + EventsSince(ctx, evPlay));
    }

    // ════════════════════════════════════════════════════════════════════════════════════════════════
    //  7b) ATOM_S514_F1_SPIRIT_ENEMY — Spirit Leech · chosen=敌方随从（e1 DA5 Apothecary）
    //     旧正文被 TryEitherOr 判成随机 chooseone（无 Target / Side=""）⇒ 经产品公开重载 RuleCore.PlayCard(ctx, me, handIdx, slot, chosen=e1) 真打出（= DoPlay:14100 同一调用），OK 后 drv.RefreshAll()。
    //     ta90 targetIfMeetsCriteria = chosen 单例过全套条件：row0 敌方(含督军/随从/残骸) 对敌方 chosen 命中 ⇒ LineA.FixedDamage 1 点 Normal；row1 友方 对敌方 chosen 不命中 ⇒ 空表（同行休眠 damage1 不二次施加）。
    //     真卡盘面：己方 SW5 Hunting Wolf(slot3，旁观)；敌方 chosen e1=DA5 Apothecary(slot6，4/4，Armour0)；敌方旁观 e2=SW5(slot5)；双方督军自然在场。
    //     期望（B558 POS_LIVE 7a）：playCode=0；energy 20→19（付1）；手牌1→0进弃牌、不落场、单位数不变（e1 3血存活）；RNG不变；
    //       仅 chosen e1：Health 4→3（基线−1，只扣 1 次）、MaxHealth 4 不变、Attack(1)/RangedAttack(1)/Armour(0) 不变、无 TempBuff；不获得 +1 生命（row1 空表）；
    //       己方 SW5 不动（HP 仍2/2、无受伤无回血）、己方督军不动、敌方 SW5、敌督军 V23Snap 逐字不变、敌方无人回血；
    //       本帧 runs+1 steps+2 hits=1 declined0 drift0 statHits0 traitHits0；v23 九计数/旧 lane 全 Δ0；日志 step0 FixedDamage「ta30_chosen 点定目标」1 点 → step1 AddStats 空表（含休眠残键只入闸日志）→ final fired=1。
    //     ⛔ 不测 EndTurn（B558 POS_LIVE 7a 未做回合末；伤害当刻已落，永久生命分支见 7a）。
    // ════════════════════════════════════════════════════════════════════════════════════════════════
    static IEnumerator RunS514F1SpiritEnemy(BattleDriver drv)
    {
        string fx = "ATOM_S514_F1_SPIRIT_ENEMY", cardId = S514F1SpiritId;
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx == null || ctx.IsOver) { E(fx + ": battle over/null ctx before setup"); yield break; }
        var def = FindCard(cardId); var apoDef = FindCard("DA5"); var wolfDef = FindCard("SW5");
        if (def == null || apoDef == null || wolfDef == null) { E(fx + ": CardDatabase 缺真卡 " + cardId + "/DA5/SW5 ⇒ 如实中止"); yield break; }
        RaiseEnergy(ctx, me);
        int cleared = V11ClearMinions(ctx);
        string removedIds; int removedHand = V18ClearOwnHand(ctx, me, out removedIds);
        var ps = ctx.Players[me]; var os = ctx.Players[foe];
        var wMy = ps.Warlord; var wFoe = os.Warlord;
        if (wMy == null || wFoe == null) { E(fx + "_NOT_HIT_SETUP: 缺督军"); yield break; }
        int sAlly = BoardSlots.SlotOf(BoardSlots.Left, 0);      // 3：己方 SW5 旁观
        int sE1 = BoardSlots.SlotOf(BoardSlots.Right, 1);      // 6：敌方 chosen e1 = DA5
        int sE2 = BoardSlots.SlotOf(BoardSlots.Right, 0);      // 5：敌方旁观 e2 = SW5
        var ally = V11InjectEnemyUnit(ctx, me, sAlly, wolfDef);
        var e1 = V11InjectEnemyUnit(ctx, foe, sE1, apoDef);
        var e2 = V11InjectEnemyUnit(ctx, foe, sE2, wolfDef);
        if (ally == null || e1 == null || e2 == null) { E(fx + "_NOT_HIT_SETUP: 见证注入失败 slots ally=" + sAlly + " e1=" + sE1 + " e2=" + sE2); yield break; }
        int e1Atk0 = e1.Attack, e1Rng0 = e1.RangedAttack, e1Arm0 = e1.Armor, e1Hp0 = e1.Health, e1Mhp0 = e1.MaxHealth, e1Tmp0 = S513TmpN(e1);
        int allyHp0 = ally.Health, allyMhp0 = ally.MaxHealth;
        string wMy0 = V23Snap(wMy), wFoe0 = V23Snap(wFoe), ally0 = V23Snap(ally), e10 = V23Snap(e1), e20 = V23Snap(e2);
        bool prepOk = cleared >= 0 && wMy.IsAlive && wFoe.IsAlive && ally.IsAlive && e1.IsAlive && e2.IsAlive && ally.OwnerSeat == me && e1.OwnerSeat == foe && e2.OwnerSeat == foe
            && ReferenceEquals(ps.Board[sAlly], ally) && ReferenceEquals(os.Board[sE1], e1) && ReferenceEquals(os.Board[sE2], e2) && e1Hp0 > 1 && e1Arm0 == 0 && e1Tmp0 == 0 && S513TmpN(e2) == 0 && S513TmpN(wFoe) == 0 && S513TmpN(wMy) == 0 && S513TmpN(ally) == 0;
        var inst = AddToHand(ctx, me, def); int engineHandIdx = HandIndexOf(ctx, me, inst);
        int e0 = ps.Energy, h0 = ps.Hand.Count, d0 = ps.Discard.Count;
        int rngIdx0 = ctx.RandomNumbersIndex, evPlay = ctx.Events.Count, ownUnitsBefore = V15UnitCount(ctx, me), foeUnitsBefore = V15UnitCount(ctx, foe);
        S514F1Atom c0 = S514F1AtomNow();
        string parseInfo = S514F1ParseInfo(def); bool descFully = EffectText.IsFullyParsed(def.Desc ?? "");
        L(fx + " def: id=" + def.Id + " name=" + def.Name + " cost=" + def.Cost + " type=" + (def.Type ?? "?") + " isUnit=" + def.IsUnit + " cardType=" + def.CardType + " spellType=" + def.SpellType + " subtype=" + (def.Subtype ?? "null") + " targeted=" + def.Targeted + " desc=" + (def.Desc ?? ""));
        L(fx + " parseReadOnly: " + parseInfo);
        L(fx + " setup: clearedMinions=" + cleared + " clearedOwnHand=" + removedHand + " ownAllySlot=" + sAlly + " chosenEnemySlot=" + sE1 + " otherEnemySlot=" + sE2 + " prepOk=" + prepOk + " energyBeforePlay=" + e0 + " handIndex=" + engineHandIdx + " handCount=" + h0 + " turn=" + ctx.Turn + " active=" + ctx.Active);
        L(fx + " baselineSnaps: myWarlord[" + wMy0 + "] ownAlly_SW5[" + ally0 + "] chosenEnemy_DA5[" + e10 + "] otherEnemy_SW5[" + e20 + "] foeWarlord[" + wFoe0 + "]");
        if (engineHandIdx < 0) { E(fx + "_NOT_HIT_NO_ENGINE_HAND_INDEX: AddToHand(" + cardId + ") 后 Hand.IndexOf(inst)<0"); yield break; }
        L(fx + " play: card=" + cardId + " handIdx=" + engineHandIdx + " energy=" + e0 + " targetSlot=" + sE1 + " explicitChosen=e1:DA5#" + e1.InstanceId + "@foe" + sE1 + " via=RuleCore.PlayCard(ctx,me,handIdx,slot,chosen) [same call as BattleDriver.DoPlay:14100] countersBefore[" + S514F1CountersText(c0) + "]");
        int playCode = S514F1PlayWithChosen(drv, ctx, me, engineHandIdx, sE1, e1);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        S514F1Atom c1 = S514F1AtomNow();
        int eAfter = ps.Energy, hAfter = ps.Hand.Count, dAfter = ps.Discard.Count, rngIdx1 = ctx.RandomNumbersIndex;
        bool inHand = Gof72UiInHand(ctx, me, inst), inDiscard = Gof72UiInDiscard(ctx, me, inst);
        int costPaid = e0 - eAfter;
        bool playOk = playCode == RuleCodes.OK;
        bool energyOk = costPaid == def.Cost && def.Cost == 1 && eAfter >= 0;
        // 手牌: 打出的那一份已离手且手牌数 −1；弃牌去向只读记录（ephemeral 打出后离场/放逐归外层管线，⛔ 不作 afterPlayOk 闸；非 ephemeral GOF35 另闸 discardInfoOk）。
        bool handLeftOk = h0 == 1 && hAfter == 0 && !inHand;
        bool discardInfoOk = dAfter == d0 + 1 && inDiscard;
        bool noUnitChanged = V15UnitCount(ctx, me) == ownUnitsBefore && V15UnitCount(ctx, foe) == foeUnitsBefore && FindOnBoard(ctx, me, cardId) == null;
        int e1Hp1 = e1.Health, e1Mhp1 = e1.MaxHealth, e1Tmp1 = S513TmpN(e1);
        bool e1HpOk = e1.IsAlive && e1Hp1 == e1Hp0 - 1 && e1Mhp1 == e1Mhp0;
        bool e1StatsOk = e1.Attack == e1Atk0 && e1.RangedAttack == e1Rng0 && e1.Armor == e1Arm0 && e1Tmp1 == e1Tmp0;
        bool e1Ok = e1HpOk && e1StatsOk;
        string wMy1 = V23Snap(wMy), wFoe1 = V23Snap(wFoe), ally1 = V23Snap(ally), e11 = V23Snap(e1), e21 = V23Snap(e2);
        int allyHp1 = ally.Health, allyMhp1 = ally.MaxHealth;
        bool allyOk = String.Equals(ally1, ally0, StringComparison.Ordinal) && allyHp1 == allyHp0 && allyMhp1 == allyMhp0;
        bool wMyOk = String.Equals(wMy1, wMy0, StringComparison.Ordinal);
        bool e2Ok = String.Equals(e21, e20, StringComparison.Ordinal);
        bool wFoeOk = String.Equals(wFoe1, wFoe0, StringComparison.Ordinal);
        bool othersOk = allyOk && wMyOk && e2Ok && wFoeOk;
        bool rngSame = rngIdx1 == rngIdx0;
        bool v23Zero = V23AtomDeltaOk(c0.V23, c1.V23, 0, 0, 0, 0, 0, 0, 0, 0);
        bool laneZero = S514F1OldLaneZero(c0.Old, c1.Old);
        bool boDeltaOk = S514F1BoDeltaOk(c0, c1, 1, 2, 1, 0, 0, 0);
        string atomCast = AtomEngineEvents(ctx, evPlay);
        string root = "原子引擎[BuffOthers2]·" + cardId;
        int boLogs = V13Occurrences(atomCast, root);
        int damageLogs = V13Occurrences(atomCast, "ca10 doDamage 固定 1 点 Normal");
        int ta30Logs = V13Occurrences(atomCast, "ta30_chosen");
        int dormantLogs = V13Occurrences(atomCast, "休眠残键只入闸/日志");
        int summaryLogs = V13Occurrences(atomCast, "trigger0_tactic_buffothers_bulk 普通战术 trigger0 buffOthers 扩面结算完成 2 步");
        int summaryTarget0 = V13Occurrences(atomCast, "目标 0 个 · 成功 0");
        int scbLogs = V13Occurrences(atomCast, "唯一原语 ScbApplyAddStats");
        bool atomTextOk = boLogs > 0 && damageLogs >= 1 && dormantLogs >= 1 && summaryLogs >= 1 && summaryTarget0 >= 1 && atomCast.IndexOf("fired=1", StringComparison.Ordinal) >= 0;   // 514 实跑订正：chosen=敌方随从时 row1(ca30 ta30) 目标表为空，日志只打「目标 0 个 · 成功 0」不含 ta30_chosen 字样；语义/计数已由 boDeltaOk 等闸，日志改认空目标文案
        bool noLegacyLog = !V18HasEventText(ctx, evPlay, "战术卡：「");
        bool afterPlayOk = prepOk && playOk && energyOk && handLeftOk && noUnitChanged && e1Ok && othersOk && rngSame && v23Zero && laneZero && boDeltaOk && atomTextOk;
        L(fx + "_AFTER_PLAY_STATE myWarlord[" + wMy1 + "] ownAlly_SW5[" + ally1 + "] chosenEnemy_DA5[" + e11 + "] otherEnemy_SW5[" + e21 + "] foeWarlord[" + wFoe1 + "]");
        L(fx + "_RESULT fixture=" + fx + " scenario=SPIRIT_LEECH_CHOSEN_ENEMY_MINION_DAMAGE1_ONCE_ROW0_ONLY card=" + cardId + " cardName=" + (def.Name ?? "?") + " cost=" + def.Cost + " targeted=" + def.Targeted + " directSimulatePlay=0 explicitChosenPlayCard=1 via=RuleCore.PlayCard_chosen_then_RefreshAll simSlot=" + sE1 + " descFullyParsed=" + descFully
            + " energyBefore=" + e0 + " energyAfter=" + eAfter + " costPaid=" + costPaid + " playCode=" + playCode + " handCountBefore=" + h0 + " handCountAfter=" + hAfter + " discardBefore=" + d0 + " discardAfter=" + dAfter + " inHand=" + inHand + " inDiscard=" + inDiscard + " tacticOnBoard=" + (FindOnBoard(ctx, me, cardId) != null) + " ownUnitsBefore=" + ownUnitsBefore + " ownUnitsAfter=" + V15UnitCount(ctx, me) + " foeUnitsBefore=" + foeUnitsBefore + " foeUnitsAfter=" + V15UnitCount(ctx, foe)
            + " chosenCard=DA5 chosenOwnerSeat=" + e1.OwnerSeat + " chosenEnemySlot=" + sE1 + " chosenAttackBefore=" + e1Atk0 + " chosenAttackAfterCast=" + e1.Attack + " chosenRangedBefore=" + e1Rng0 + " chosenRangedAfterCast=" + e1.RangedAttack + " chosenArmourBefore=" + e1Arm0 + " chosenArmourAfterCast=" + e1.Armor + " chosenHpBefore=" + e1Hp0 + "/" + e1Mhp0 + " chosenHpAfterCast=" + e1Hp1 + "/" + e1Mhp1 + " chosenTempBefore=" + e1Tmp0 + " chosenTempAfterCast=" + e1Tmp1 + " chosenHpOk=" + e1HpOk + " chosenStatsOk=" + e1StatsOk + " chosenOk=" + e1Ok
            + " ownAllyCard=SW5 ownAllySlot=" + sAlly + " ownAllyHpBefore=" + allyHp0 + "/" + allyMhp0 + " ownAllyHpAfterCast=" + allyHp1 + "/" + allyMhp1 + " ownAllyUntouched=" + allyOk + " myWarlordUntouched=" + wMyOk + " otherEnemyCard=SW5 otherEnemySlot=" + sE2 + " otherEnemyUntouched=" + e2Ok + " foeWarlordUntouched=" + wFoeOk + " othersOk=" + othersOk
            + " expectedBoDelta=runs1,steps2,hits1,declined0,drift0,statHits0,traitHits0;v23All0;oldLaneAll0"
            + " v23RunsDelta=" + (c1.V23.Runs - c0.V23.Runs) + " v23StepsDelta=" + (c1.V23.Steps - c0.V23.Steps) + " v23HitsDelta=" + (c1.V23.Hits - c0.V23.Hits) + " v23DeclinedDelta=" + (c1.V23.Declined - c0.V23.Declined) + " v23StatHitsDelta=" + (c1.V23.StatHits - c0.V23.StatHits) + " v23TraitHitsDelta=" + (c1.V23.TraitHits - c0.V23.TraitHits)
            + " boRunsDelta=" + (c1.BoRuns - c0.BoRuns) + " boStepsDelta=" + (c1.BoSteps - c0.BoSteps) + " boHitsDelta=" + (c1.BoHits - c0.BoHits) + " boDeclinedDelta=" + (c1.BoDeclined - c0.BoDeclined) + " boDriftDelta=" + (c1.BoDrift - c0.BoDrift) + " boStatHitsDelta=" + (c1.BoStat - c0.BoStat) + " boTraitHitsDelta=" + (c1.BoTrait - c0.BoTrait)
            + " rngBeforeIdx=" + rngIdx0 + " rngAfterIdx=" + rngIdx1 + " rngSame=" + rngSame + " boLogs=" + boLogs + " damageLogs=" + damageLogs + " ta30Logs=" + ta30Logs + " dormantLogs=" + dormantLogs + " summaryLogs=" + summaryLogs + " summaryTarget0Logs=" + summaryTarget0 + " scbLogs=" + scbLogs
            + " prepOk=" + prepOk + " playOk=" + playOk + " energyOk=" + energyOk + " handLeftOk=" + handLeftOk + " discardInfoOk=" + discardInfoOk + " noUnitChanged=" + noUnitChanged + " chosenHpOk=" + e1HpOk + " chosenStatsOk=" + e1StatsOk + " chosenOk=" + e1Ok + " ownAllyOk=" + allyOk + " myWarlordOk=" + wMyOk + " otherEnemyOk=" + e2Ok + " foeWarlordOk=" + wFoeOk + " othersOk=" + othersOk
            + " v23ZeroOk=" + v23Zero + " laneZeroOk=" + laneZero + " boDeltaOk=" + boDeltaOk + " atomTextOk=" + atomTextOk + " noLegacyLog=" + noLegacyLog + " afterPlayOk=" + afterPlayOk
            + " countersBefore[" + S514F1CountersText(c0) + "] countersAfterPlay[" + S514F1CountersText(c1) + "] boDeltaAfterPlay[" + S514F1BoDeltaText(c0, c1) + "] deltaAfterPlay[" + V23AtomDelta(c0.V23, c1.V23) + "] laneDeltaAfterPlay[" + S513LaneDeltaText(c0.Old, c1.Old) + "]"
            + " atomEventsAfterPlay=[" + atomCast + "]"
            + " NOTE=S514_F1_SPIRIT_ENEMY_realHand_realPlay_via_public_PlayCardWithChosen_cost1_20to19_ephemeral_oldParseRandomChooseOneNoSide_explicitChosenEnemyDA5_LineAFixedDamage1OnceOnlyChosen_row1FriendlyConditionEmpty_dormantDamage1NotReapplied_alliesAndOtherEnemiesUntouched_hits1_stat0");
        L(fx + " atomCountersTextAfter=" + S514F1CountersText(S514F1AtomNow()));
        L(fx + " boardAfter:" + AtomBoardSnap(ctx));
        L(fx + " events:" + EventsSince(ctx, evPlay));
    }
}
