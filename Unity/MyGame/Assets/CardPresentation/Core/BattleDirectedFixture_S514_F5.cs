// 会话514 F5：Reanimate / SummonFixed / 跨 owner 协同六卡 Player L2 定向夹具（仅测试）
//
// ── 范围（只新增本 partial 文件；不改主文件 switch / 既有 helper / 产品 / truth / 台账 / 断言 / 工具）─────────────────────────
//   被测产品（s511–s513 已合入主仓）：
//     · StructuredAbility_AtomComposer_LineA_Reanimate.cs       帧 linea_reanimate_tactic（Order40）＋ LineA.Reanimate（ca430）
//     · StructuredAbility_AtomComposer_TacticSummonVariant.cs   帧 linea_summon_variant_tactic（Order44）＋ LineA.SummonFixed（ca70）／LineA.VfxOnly（ca3）
//     · StructuredAbility_AtomComposer_TacticBuffOthers2.cs     帧 trigger0_tactic_buffothers_bulk（Order5）＋ BuffOthers2.AddStats／AddTrait（自带 Dispatch，不碰 v23 九计数）
//     · StructuredAbility_AtomComposer_TacticUtilityBulk.cs     Order100 帧本身拒收 cardTraits 非空；其行 handler TacticUtility.ResetDuty（ca475）被组合卡借调
//   六景（全部真手牌 · 真 BattleDriver.SimulatePlay → LocalAct → RuleCore.PlayCard → PlayTactic → 真扣费/离手/弃牌/正文/结算泵 + RefreshAll）：
//     ATOM_S514_F5_REANIMATE      隐藏战术 27a4b748… Reanimate（cost1 targeted=1 Ephemeral）：ca430 ta30 点定己方在场残骸 → 原地翻回
//     ATOM_S514_F5_SAU41          可见战术 SAU41 Reanimation Protocol（cost1 targeted=1）：同卡形 ca430 ta30
//     ATOM_S514_F5_SAU49          可见战术 SAU49 Resurrection Orb（cost3 targeted=0）：ca430 ta10 onlyRemnants 全量（共享 Resolver 只收己方 Sautekh 在场残骸）
//     ATOM_S514_F5_PATHOFCOMMAND  隐藏战术 9c3562ff… Path of Command（cost2 targeted=0 Ephemeral）：ca70 单模板 [ASH5] 固定召唤 1 只 Storm Guardian；休眠 damage 2-4／buff bt3 trait350 tv2 EOT 不施加
//     ATOM_S514_F5_SKYBORNE       隐藏战术 e59ac9e4… Skyborne Deployment（cost1 targeted=0 Ephemeral）：两条 trigger0 ability 各 ca70 单模板 [ASH5] all=1 → 2 只全新 ASH5；休眠 damage／buff 不施加；0 RNG
//     ATOM_S514_F5_LEADBYEXAMPLE  隐藏战术 cc118386… Lead by Example（cost2 targeted=1 Ephemeral）：BuffOthers2.AddStats(ca30 ta30 bt1 health+2 永久)＋TacticUtility.ResetDuty(ca475 ta30) 跨 owner 同帧两行
//   ⛔ 不直调任何 TryExecute*ForTest / 内部执行体；不改规则/truth/RNG/产品文件；只读 ForTest 计数与 ctx.Events 原文；仅定向 L2，不是批验收/核销。
// ── 明示夹具预备（只在本局 ctx、只读/注入，不是产品路径）────────────────────────────────────────────────────────────────────
//   · 六景同：EnsureMyTurn(drv) → RaiseEnergy(ctx, me)（仅夹具把 Energy/MaxEnergy 抬到 20/20）→ V11ClearMinions(ctx)（清双方非督军槽，不改其余）→ V18ClearOwnHand(ctx, me, out ids)
//     → 注入真 CardDatabase 见证（V11InjectEnemyUnit 建真 UnitState 直接摆盘：不走召唤/不燃触发/不发牌）→ AddToHand(ctx, me, 真 CardDef)（真 CardInstance 直接入手，不伪造抽牌事件）
//     → engineHandIdx = HandIndexOf(ctx, me, 被测牌实例) → drv.SimulatePlay(engineHandIdx, targetSlot) → RuleCore.PumpActionQueues → WaitForSeconds(1.5) → PumpActionQueues → 只读。
//   · 残骸见证（三张 Reanimate 卡）：V11InjectEnemyUnit(ctx, seat, slot, 真部队卡, armorOrNeg:-1, remnant:true, shield:false) 后由 S514F5DegradeRemnant 置成「低血残骸形态」：
//     IsRemnant=true · AttackBase=0 · RangedAttackBase=0 · MaxHealthBase=1 · Armor=0 · Health=1 · SummonSickness=true · Exhausted=true · AttacksThisTurn=1（真实翻面 RuleCore.cs:10121-10136 的面板形状）。
//     ⚠️ 与产品翻面的唯一差别：这里不调 ClearAllKeywords（保留卡面关键词）——只隔离「面板数值是否被翻回重置」；残骸资格仍由 IsRemnant 判定。
//   · 点定卡（Reanimate / SAU41 的 ta30；Lead by Example 的 ta30×2）：SimulatePlay 第二参 = 目标所在己方格号（Reanimate/SAU41 = 残骸槽；Lead = 真 Duty 部队槽）。
//     Reanimate/SAU41 的旧正文 "Reanimate a friendly Remnant." 经 EffectText.TryReanimate 解析出 Target=null ⇒ 旧选靶 spec=null ⇒ PlayTacticCore 按 side="" 取 ctx.Players[me].Board[targetSlot] 作 chosen；
//     Lead by Example 旧正文 "Give +2 Health to a friendly unit and reload its Duty ability" 由 EffectText 的 and-reload 分句显式支持（EffectText.cs:4918-4933）⇒ 旧 spec=own/unit/Count=1，chosen 同为该格真单位。
//   · Lead by Example 的 ActiveAbilityUsed／DutyUsed 置位 = 夹具明示预备（真实由该单位先后使用能力/职责置位；夹具不真用主动技能以免引入额外伤害/随机）：只置公开 bool 字段，调用的是产品同一公开字段读点。
//   · Path/Sky 召唤景：清空后不摆任何见证（双方仅督军，同 SAU46 模板 prepOk）；「敌我不相关单位」= 双方督军（面板/临时增益逐字不变）＋ 敌方无新增单位。
//   · ⚠️ 已知真实 Player 环境噪声（s514_main/STATE.md 发现 1）：SAU46 真跑时被召出的 SAU1 自带 Artifice 关键词，两只各触发旧 StructuredPilot 再召 1（legacyPilotExec+2）。本文件所选见证/被召物（ASH5 Waystone+Shuriken1／SAU23／SAU10／SAU8／AM12／SW5）均无 Artifice 等进场触发；若真 Player 仍有旧 owner 掺入，laneDeltaOk 的 legacy*Δ 会如实 False。
// ════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════
using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using CardPresentation;
using RuleEngine;
using UnityEngine;

public static partial class BattleDirectedFixture
{
    /// <summary>本文件六景的 case 标签（主对话照抄进 RunIfRequested 主 switch；本文件不改主 switch）。</summary>
    public static readonly string[] S514F5Cases =
    {
        "ATOM_S514_F5_REANIMATE", "ATOM_S514_F5_SAU41", "ATOM_S514_F5_SAU49",
        "ATOM_S514_F5_PATHOFCOMMAND", "ATOM_S514_F5_SKYBORNE", "ATOM_S514_F5_LEADBYEXAMPLE"
    };

    const string S514F5IdReanimate = "27a4b748a7bf358499f038aa09895ead";
    const string S514F5IdPath = "9c3562ffa183ede41b1626d9c9dc1e2f";
    const string S514F5IdSky = "e59ac9e46f4ea804784e954c3b820e77";
    const string S514F5IdLead = "cc11838649ff68a40b7d5d2b9fccd2bc";

    // ── 只读计数聚合（既有 S513AtomNow：v23 九计数+旧 V21/V20+mana/summon/frame/legacy；再加 会话511–513 三族独立计数）──────────
    sealed class S514F5Atom
    {
        public S513Atom Base;
        public int ReRows, ReTargets, ReReanimated, ReSkipNull, ReSkipNotRem, ReSkipOff, ReLastTa, ReLastCnt;   // LineA.Reanimate（_atomReanimate*）
        public int BuffRuns, BuffSteps, BuffHits, BuffDeclined, BuffDrift, BuffStatHits, BuffTraitHits;          // BuffOthers2 帧（_buffOthersBulk*）
        public int TuRuns, TuSteps, TuHits, TuDeclined, TuDrift, TuResetHits, TuHandBuffHits;                   // TacticUtility（_tacticUtility*；ResetDuty 行 handler 只增 ResetHits）
    }

    static S514F5Atom S514F5AtomNow()
    {
        return new S514F5Atom
        {
            Base = S513AtomNow(),
            ReRows = RuleCore.StructuredAtomReanimateRowsForTest, ReTargets = RuleCore.StructuredAtomReanimateTargetsForTest, ReReanimated = RuleCore.StructuredAtomReanimateReanimatedForTest,
            ReSkipNull = RuleCore.StructuredAtomReanimateSkippedNullForTest, ReSkipNotRem = RuleCore.StructuredAtomReanimateSkippedNotRemnantForTest, ReSkipOff = RuleCore.StructuredAtomReanimateSkippedOffBoardForTest,
            ReLastTa = RuleCore.StructuredAtomReanimateLastTaForTest, ReLastCnt = RuleCore.StructuredAtomReanimateLastTargetCountForTest,
            BuffRuns = RuleCore.StructuredBuffOthersBulkRunsForTest, BuffSteps = RuleCore.StructuredBuffOthersBulkStepsForTest, BuffHits = RuleCore.StructuredBuffOthersBulkHitsForTest,
            BuffDeclined = RuleCore.StructuredBuffOthersBulkDeclinedForTest, BuffDrift = RuleCore.StructuredBuffOthersBulkDriftRejectsForTest, BuffStatHits = RuleCore.StructuredBuffOthersBulkStatHitsForTest,
            BuffTraitHits = RuleCore.StructuredBuffOthersBulkTraitHitsForTest,
            TuRuns = RuleCore.StructuredTacticUtilityRunsForTest, TuSteps = RuleCore.StructuredTacticUtilityStepsForTest, TuHits = RuleCore.StructuredTacticUtilityHitsForTest,
            TuDeclined = RuleCore.StructuredTacticUtilityDeclinedForTest, TuDrift = RuleCore.StructuredTacticUtilityDriftRejectsForTest, TuResetHits = RuleCore.StructuredTacticUtilityResetHitsForTest,
            TuHandBuffHits = RuleCore.StructuredTacticUtilityHandBuffHitsForTest,
        };
    }

    /// <summary>扁平 k=v 文本，无方括号（供 countersBefore[..] / countersAfterPlay[..] 安全内嵌）。</summary>
    static string S514F5AtomText(S514F5Atom c)
    {
        if (c == null) return "null";
        return S513AtomText(c.Base)
             + " || reanimRows=" + c.ReRows + " reanimTargets=" + c.ReTargets + " reanimReanimated=" + c.ReReanimated
             + " reanimSkippedNull=" + c.ReSkipNull + " reanimSkippedNotRemnant=" + c.ReSkipNotRem + " reanimSkippedOffBoard=" + c.ReSkipOff
             + " reanimLastTa=" + c.ReLastTa + " reanimLastTargetCount=" + c.ReLastCnt
             + " bufRuns=" + c.BuffRuns + " bufSteps=" + c.BuffSteps + " bufHits=" + c.BuffHits + " bufDeclined=" + c.BuffDeclined + " bufDrift=" + c.BuffDrift + " bufStatHits=" + c.BuffStatHits + " bufTraitHits=" + c.BuffTraitHits
             + " tuRuns=" + c.TuRuns + " tuSteps=" + c.TuSteps + " tuHits=" + c.TuHits + " tuDeclined=" + c.TuDeclined + " tuDrift=" + c.TuDrift + " tuResetHits=" + c.TuResetHits + " tuHandBuffHits=" + c.TuHandBuffHits;
    }

    static string S514F5LaneDeltaText(S514F5Atom b, S514F5Atom a)
    {
        if (b == null || a == null) return "null";
        return S513LaneDeltaText(b.Base, a.Base)
             + " || reanimRowsDelta=" + (a.ReRows - b.ReRows) + " reanimTargetsDelta=" + (a.ReTargets - b.ReTargets) + " reanimReanimatedDelta=" + (a.ReReanimated - b.ReReanimated)
             + " reanimSkippedNullDelta=" + (a.ReSkipNull - b.ReSkipNull) + " reanimSkippedNotRemnantDelta=" + (a.ReSkipNotRem - b.ReSkipNotRem) + " reanimSkippedOffBoardDelta=" + (a.ReSkipOff - b.ReSkipOff)
             + " reanimLastTa=" + a.ReLastTa + " reanimLastTargetCount=" + a.ReLastCnt
             + " bufRunsDelta=" + (a.BuffRuns - b.BuffRuns) + " bufStepsDelta=" + (a.BuffSteps - b.BuffSteps) + " bufHitsDelta=" + (a.BuffHits - b.BuffHits) + " bufDeclinedDelta=" + (a.BuffDeclined - b.BuffDeclined) + " bufDriftDelta=" + (a.BuffDrift - b.BuffDrift)
             + " bufStatHitsDelta=" + (a.BuffStatHits - b.BuffStatHits) + " bufTraitHitsDelta=" + (a.BuffTraitHits - b.BuffTraitHits)
             + " tuRunsDelta=" + (a.TuRuns - b.TuRuns) + " tuStepsDelta=" + (a.TuSteps - b.TuSteps) + " tuHitsDelta=" + (a.TuHits - b.TuHits) + " tuDeclinedDelta=" + (a.TuDeclined - b.TuDeclined) + " tuDriftDelta=" + (a.TuDrift - b.TuDrift)
             + " tuResetHitsDelta=" + (a.TuResetHits - b.TuResetHits) + " tuHandBuffHitsDelta=" + (a.TuHandBuffHits - b.TuHandBuffHits);
    }

    /// <summary>会话511/512 的 mana／frame 独立 lane 与旧 Scb/Dh/Pilot 计数全 Δ0（不含 summon 四计数，由调用方另闸）。</summary>
    static bool S514F5ManaFrameLegacyZero(S513Atom b, S513Atom a)
    {
        if (b == null || a == null) return false;
        return a.ManaRows == b.ManaRows && a.ManaApplied == b.ManaApplied && a.ManaSpirit == b.ManaSpirit && a.ManaFaith == b.ManaFaith && a.ManaQuest == b.ManaQuest && a.ManaCreate == b.ManaCreate && a.ManaRefill == b.ManaRefill
            && a.FrameAtt == b.FrameAtt && a.FrameRuns == b.FrameRuns && a.FrameSteps == b.FrameSteps && a.FrameHits == b.FrameHits && a.FrameDeclined == b.FrameDeclined && a.FrameDrift == b.FrameDrift
            && a.ScbExec == b.ScbExec && a.DhExec == b.DhExec && a.PilotExec == b.PilotExec;
    }

    /// <summary>LineA.SummonFixed/VfxOnly 独立四计数是否恰为指定增量（rows/rounds/summoned/vfx）。</summary>
    static bool S514F5SumCountersAre(S513Atom b, S513Atom a, int rows, int rounds, int summoned, int vfx)
    {
        if (b == null || a == null) return false;
        return a.SumRows - b.SumRows == rows && a.SumRounds - b.SumRounds == rounds && a.Summoned - b.Summoned == summoned && a.SumVfx - b.SumVfx == vfx;
    }

    /// <summary>会话511–513 所有独立 lane + 旧 Scb/Dh/Pilot 全 Δ0（Lead by Example 用：只有 BuffOthers2 自有计数与 ResetHits 动）。</summary>
    static bool S514F5LaneAllZero(S513Atom b, S513Atom a)
    {
        return S514F5ManaFrameLegacyZero(b, a) && S514F5SumCountersAre(b, a, 0, 0, 0, 0);
    }

    /// <summary>LineA.Reanimate 独立计数精确闸：rows/targets/reanimated 按期望、跳过三类 Δ0、末次 ta 与目标数按期望。</summary>
    static bool S514F5ReanimDeltaOk(S514F5Atom b, S514F5Atom a, int rows, int targets, int reanimated, int lastTa, int lastCnt)
    {
        if (b == null || a == null) return false;
        return a.ReRows - b.ReRows == rows && a.ReTargets - b.ReTargets == targets && a.ReReanimated - b.ReReanimated == reanimated
            && a.ReSkipNull == b.ReSkipNull && a.ReSkipNotRem == b.ReSkipNotRem && a.ReSkipOff == b.ReSkipOff
            && a.ReLastTa == lastTa && a.ReLastCnt == lastCnt;
    }

    /// <summary>BuffOthers2 七计数 + TacticUtility 七计数全 Δ0（Reanimate/Summon 景用：本卡不归这两帧）。</summary>
    static bool S514F5BuffTuZero(S514F5Atom b, S514F5Atom a)
    {
        if (b == null || a == null) return false;
        return a.BuffRuns == b.BuffRuns && a.BuffSteps == b.BuffSteps && a.BuffHits == b.BuffHits && a.BuffDeclined == b.BuffDeclined && a.BuffDrift == b.BuffDrift && a.BuffStatHits == b.BuffStatHits && a.BuffTraitHits == b.BuffTraitHits
            && a.TuRuns == b.TuRuns && a.TuSteps == b.TuSteps && a.TuHits == b.TuHits && a.TuDeclined == b.TuDeclined && a.TuDrift == b.TuDrift && a.TuResetHits == b.TuResetHits && a.TuHandBuffHits == b.TuHandBuffHits;
    }

    static bool S514F5SnapSame(string a, string b) { return String.Equals(a, b, StringComparison.Ordinal); }

    /// <summary>夹具预备（非产品）：把 V11InjectEnemyUnit 注入的己方/敌方真卡 UnitState 置成真实残骸的面板形状。
    /// 真实翻面 RuleCore.cs:10121-10136 = AttackBase 0 / RangedAttackBase 0 / MaxHealthBase 1 / Health 1 / Exhausted true / AttacksThisTurn 随原值、关键词整本清（ClearAllKeywords）。
    /// 本夹具保关键词不调 ClearAllKeywords，只改公开面板/状态字段（Armor 归 0），以便断言翻回后 ResetToValuesInHand 把攻/远/血/上限/护甲全部恢复成卡面值。</summary>
    static UnitState S514F5DegradeRemnant(UnitState u)
    {
        if (u == null) return null;
        u.IsRemnant = true;
        u.AttackBase = 0; u.RangedAttackBase = 0; u.MaxHealthBase = 1; u.Armor = 0;
        u.Health = 1; u.SummonSickness = true; u.Exhausted = true; u.AttacksThisTurn = 1;
        return u;
    }

    sealed class S514F5SpawnScan
    {
        public List<UnitState> Tokens = new List<UnitState>();
        public List<int> Slots = new List<int>();
        public List<string> StrayOwn = new List<string>();
        public List<string> StrayFoe = new List<string>();
    }

    /// <summary>只读扫描：after − before 的新增棋盘对象里，Card.Id==tokenId 的收集（升序槽），其余记 stray。只读，不改棋盘。</summary>
    static S514F5SpawnScan S514F5ScanSpawns(BattleContext ctx, int me, List<UnitState> beforeOwn, List<UnitState> beforeFoe, string tokenId)
    {
        var r = new S514F5SpawnScan();
        var ps = ctx.Players[me]; var os = ctx.Players[1 - me];
        for (int s = 0; s < BoardSpec.Size; s++)
        {
            var bu = ps.Board[s];
            if (bu == null || beforeOwn.Contains(bu)) continue;
            if (bu.Card != null && bu.Card.Id == tokenId) { r.Tokens.Add(bu); r.Slots.Add(s); }
            else r.StrayOwn.Add(s + ":" + (bu.Card != null ? bu.Card.Id : "?"));
        }
        for (int s = 0; s < BoardSpec.Size; s++)
        {
            var bu = os.Board[s];
            if (bu != null && !beforeFoe.Contains(bu)) r.StrayFoe.Add(s + ":" + (bu.Card != null ? bu.Card.Id : "?"));
        }
        return r;
    }

    /// <summary>新召 token 逐格闸：新实例（InstanceId &gt; 战前 ctx.InstanceCount）、存活、非残骸、属施放方、真卡 ASH5、面板为卡面值（2/1/0/2-2）、无 TempBuff（休眠 buff 不施加）。</summary>
    static bool S514F5TokenOk(UnitState t, int me, string tokenId, int expAtk, int expRng, int expArm, int expHp, int instBefore)
    {
        return t != null && t.IsAlive && !t.IsRemnant && t.OwnerSeat == me && t.Card != null && t.Card.Id == tokenId
            && t.InstanceId > instBefore && t.Attack == expAtk && t.RangedAttack == expRng && t.Armor == expArm && t.Health == expHp && t.MaxHealth == expHp && S513TmpN(t) == 0;
    }

    static string S514F5TokenBrief(UnitState t)
    {
        if (t == null) return "null";
        return V23Snap(t) + " ownerSeat=" + t.OwnerSeat + " instanceId=" + t.InstanceId + " sick=" + (t.SummonSickness ? 1 : 0) + " exhausted=" + (t.Exhausted ? 1 : 0);
    }

    // ════════════════════════════════════════════════════════════════════════════════════════════════════
    //  ATOM_S514_F5_REANIMATE（隐藏 27a4b748… Reanimate）／ATOM_S514_F5_SAU41（可见 SAU41 Reanimation Protocol）
    //   真手牌真打：cost1 → energy 20→19；targeted=1（旧正文 Target=null ⇒ chosen 由 PlayTacticCore 取我方 Board[targetSlot]）。
    //   truth：单 ability trigger0 [ca430 reanimate ta30]，无同行载荷。帧 linea_reanimate_tactic（Order40）。
    //   盘面（夹具低血残骸形态，全为真 CardDatabase 卡）：己方 slot3 = SAU23 Lychguard 残骸（被点定；卡面 5/0/2/5，含 Armour 2 关键词）；
    //        己方 slot5 = SAU10 Triarch Praetorian 残骸（非目标，须不动）；己方 slot6 = SAU8 Gauss Immortal 存活非残骸（须不动）；
    //        己方 slot2 = ASH5 Storm Guardian 残骸（异阵营 Waystone，须不动）；敌方 slot3 = SAU10 残骸（须不动）；敌方 slot5 = SAU8 存活（须不动）；双方督军天然在场。
    //   期望（B546 NaturalSolo natural.Reanimate / natural.SAU41 + 源码 LineAReanimateHandler）：playCode=0；energy20→19；手牌1→0；弃牌+1、inDiscard、inHand=False；不入场为棋盘单位；不结束回合。
    //        被点定残骸 = 同一对象同槽：IsRemnant=False、IsLeavingRemnant=False、IsAlive=True、Attack=5、RangedAttack=0、Armor=2（Armour 2 关键词恢复）、Health=5、MaxHealth=5、TempBuffs=0、
    //        DeployedTurn=ctx.Turn、SummonSickness=True、Exhausted=True、AttacksThisTurn=0（ResetToValuesInHand ⑤ 复位）。
    //        其余全部逐字不变（另一残骸/异阵营残骸/存活旁观/敌方残骸/敌方存活/双方督军）；敌方手/牌库/弃牌与本方牌库不变；RNG 不变；ctx.Tally.ReanimatedOf(me)+1、敌座不变。
    //        v23：runs+1 steps+1 hits+1 declined+0 drift+0 heals+0 healActual+0 statHits+0 traitHits+0；旧 V21/V20 全0；
    //        LineA.Reanimate：rows+1 targets+1 reanimated+1 skippedNull/NotRemnant/OffBoard 全0 lastTa=30 lastTargetCount=1；mana/summon/frame/legacy Scb·Dh·Pilot 与 BuffOthers2/TacticUtility 计数全 Δ0。
    //        原子日志含 原子引擎[RowComposer]·id、LineA.Reanimate、ca430 reanimate、ta30_chosen、实际翻回 1、从**残骸**翻回来（槽 3）；无旧「战术卡：「」→ noLegacyLog。
    // ════════════════════════════════════════════════════════════════════════════════════════════════════
    static IEnumerator RunS514F5Reanimate(BattleDriver drv) { return S514F5RunReanimateTargeted(drv, S514F5IdReanimate, "ATOM_S514_F5_REANIMATE"); }
    static IEnumerator RunS514F5Sau41(BattleDriver drv) { return S514F5RunReanimateTargeted(drv, "SAU41", "ATOM_S514_F5_SAU41"); }

    static IEnumerator S514F5RunReanimateTargeted(BattleDriver drv, string cardId, string fx)
    {
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx == null || ctx.IsOver) { E(fx + ": battle over/null ctx before setup"); yield break; }
        var def = FindCard(cardId); var remDef = FindCard("SAU23"); var otherDef = FindCard("SAU10"); var liveDef = FindCard("SAU8"); var foreignDef = FindCard("ASH5");
        if (def == null || remDef == null || otherDef == null || liveDef == null || foreignDef == null) { E(fx + ": CardDatabase 缺真卡 " + cardId + "/SAU23/SAU10/SAU8/ASH5 ⇒ 如实中止"); yield break; }
        RaiseEnergy(ctx, me);
        int cleared = V11ClearMinions(ctx);
        string removedIds; int removedHand = V18ClearOwnHand(ctx, me, out removedIds);
        var ps = ctx.Players[me]; var os = ctx.Players[foe];
        var wMy = ps.Warlord; var wFoe = os.Warlord;
        if (wMy == null || wFoe == null) { E(fx + "_NOT_HIT_SETUP: 缺督军"); yield break; }

        int sT = BoardSlots.SlotOf(BoardSlots.Left, 0);        // 3：被点定残骸
        int sO = BoardSlots.SlotOf(BoardSlots.Right, 0);       // 5：己方另一残骸（非目标）
        int sL = BoardSlots.SlotOf(BoardSlots.Right, 1);       // 6：己方存活旁观
        int sX = BoardSlots.SlotOf(BoardSlots.Left, 1);        // 2：己方异阵营残骸（ASH5 Waystone）
        int sER = BoardSlots.SlotOf(BoardSlots.Left, 0);       // 3（敌方）：敌方残骸见证
        int sEL = BoardSlots.SlotOf(BoardSlots.Right, 0);      // 5（敌方）：敌方存活见证
        var chosen = V11InjectEnemyUnit(ctx, me, sT, remDef, -1, true, false);
        var otherRem = V11InjectEnemyUnit(ctx, me, sO, otherDef, -1, true, false);
        var ownLive = V11InjectEnemyUnit(ctx, me, sL, liveDef);
        var ownForeignRem = V11InjectEnemyUnit(ctx, me, sX, foreignDef, -1, true, false);
        var foeRem = V11InjectEnemyUnit(ctx, foe, sER, otherDef, -1, true, false);
        var foeLive = V11InjectEnemyUnit(ctx, foe, sEL, liveDef);
        if (chosen == null || otherRem == null || ownLive == null || ownForeignRem == null || foeRem == null || foeLive == null)
        { E(fx + "_NOT_HIT_SETUP: 见证注入失败 slots chosen=" + sT + " otherRem=" + sO + " ownLive=" + sL + " foreignRem=" + sX + " foeRem=" + sER + " foeLive=" + sEL); yield break; }
        S514F5DegradeRemnant(chosen); S514F5DegradeRemnant(otherRem); S514F5DegradeRemnant(ownForeignRem); S514F5DegradeRemnant(foeRem);

        int remExpAtk = remDef.Attack, remExpRng = remDef.RangedAttack, remExpArm = remDef.KwValue("armour"), remExpHp = remDef.Health;
        bool prepOk = cleared >= 0 && wMy.IsAlive && wFoe.IsAlive && def.Cost == 1 && def.CardType == 20 && def.Targeted == 1
            && chosen.IsRemnant && chosen.OwnerSeat == me && chosen.Health == 1 && chosen.MaxHealth == 1 && chosen.Attack == 0 && chosen.RangedAttack == 0 && chosen.Armor == 0 && chosen.Exhausted && chosen.SummonSickness && chosen.AttacksThisTurn == 1
            && otherRem.IsRemnant && otherRem.OwnerSeat == me && otherRem.Health == 1 && otherRem.Attack == 0
            && ownLive.IsAlive && !ownLive.IsRemnant && ownLive.OwnerSeat == me
            && ownForeignRem.IsRemnant && ownForeignRem.OwnerSeat == me && ownForeignRem.Health == 1
            && foeRem.IsRemnant && foeRem.OwnerSeat == foe && foeRem.Health == 1
            && foeLive.IsAlive && !foeLive.IsRemnant && foeLive.OwnerSeat == foe
            && ReferenceEquals(ps.Board[sT], chosen) && ReferenceEquals(ps.Board[sO], otherRem) && ReferenceEquals(ps.Board[sL], ownLive) && ReferenceEquals(ps.Board[sX], ownForeignRem)
            && ReferenceEquals(os.Board[sER], foeRem) && ReferenceEquals(os.Board[sEL], foeLive)
            && remExpAtk == 5 && remExpRng == 0 && remExpArm == 2 && remExpHp == 5 && remDef.KwValue("armour") == 2;
        string wMy0 = V23Snap(wMy), wFoe0 = V23Snap(wFoe), chosen0 = V23Snap(chosen), otherRem0 = V23Snap(otherRem), ownLive0 = V23Snap(ownLive), ownForeign0 = V23Snap(ownForeignRem), foeRem0 = V23Snap(foeRem), foeLive0 = V23Snap(foeLive);

        var inst = AddToHand(ctx, me, def); int engineHandIdx = HandIndexOf(ctx, me, inst);
        int e0 = ps.Energy, h0 = ps.Hand.Count, d0 = ps.Discard.Count, deck0 = ps.Deck.Count;
        int foeHand0 = os.Hand.Count, foeDeck0 = os.Deck.Count, foeDiscard0 = os.Discard.Count;
        int rngIdx0 = ctx.RandomNumbersIndex, evPlay = ctx.Events.Count, ownUnitsBefore = V15UnitCount(ctx, me), foeUnitsBefore = V15UnitCount(ctx, foe);
        int tallyMe0 = ctx.Tally.ReanimatedOf(me), tallyFoe0 = ctx.Tally.ReanimatedOf(foe);
        S514F5Atom c0 = S514F5AtomNow();
        L(fx + " def: id=" + def.Id + " name=" + def.Name + " cost=" + def.Cost + " type=" + (def.Type ?? "?") + " isUnit=" + def.IsUnit + " cardType=" + def.CardType + " spellType=" + def.SpellType + " targeted=" + def.Targeted + " desc=" + (def.Desc ?? ""));
        L(fx + " planReadOnly: " + V23Plan(def));
        L(fx + " setup: clearedMinions=" + cleared + " clearedOwnHand=" + removedHand + " removedIds=(" + removedIds + ") chosenSlot=" + sT + " otherRemnantSlot=" + sO + " ownLiveSlot=" + sL + " ownForeignRemnantSlot=" + sX + " foeRemnantSlot=" + sER + " foeLiveSlot=" + sEL + " prepOk=" + prepOk + " energyBeforePlay=" + e0 + " handIndex=" + engineHandIdx + " handCount=" + h0 + " turn=" + ctx.Turn + " active=" + ctx.Active);
        L(fx + " fixturePrep: remnantShape=IsRemnant+AttackBase0+RangedAttackBase0+MaxHealthBase1+Armor0+Health1+SummonSickness+Exhausted+AttacksThisTurn1 (keywords kept; not ClearAllKeywords); chosenCard=" + remDef.Id + " base=" + remExpAtk + "/" + remExpRng + "/" + remExpArm + "/" + remExpHp + "; flagsActiveAbilityUsedSet=false");
        L(fx + " baselineSnaps: chosen[" + chosen0 + "] otherRemnant[" + otherRem0 + "] ownLive[" + ownLive0 + "] ownForeignRemnant[" + ownForeign0 + "] foeRemnant[" + foeRem0 + "] foeLive[" + foeLive0 + "] myWarlord[" + wMy0 + "] foeWarlord[" + wFoe0 + "]");
        if (engineHandIdx < 0) { E(fx + "_NOT_HIT_NO_ENGINE_HAND_INDEX: AddToHand(" + cardId + ") 后 Hand.IndexOf(inst)<0"); yield break; }
        L(fx + " play: card=" + cardId + " handIdx=" + engineHandIdx + " energy=" + e0 + " targetSlot=" + sT + " chosenIsRemnant=" + chosen.IsRemnant + " countersBefore[" + S514F5AtomText(c0) + "]");
        int playCode = drv.SimulatePlay(engineHandIdx, sT);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        S514F5Atom c1 = S514F5AtomNow();

        int eAfter = ps.Energy, hAfter = ps.Hand.Count, dAfter = ps.Discard.Count, rngIdx1 = ctx.RandomNumbersIndex;
        bool inHand = Gof72UiInHand(ctx, me, inst), inDiscard = Gof72UiInDiscard(ctx, me, inst);
        int tallyMe1 = ctx.Tally.ReanimatedOf(me), tallyFoe1 = ctx.Tally.ReanimatedOf(foe);
        int costPaid = e0 - eAfter;
        bool playOk = playCode == RuleCodes.OK;
        bool energyOk = costPaid == def.Cost && eAfter >= 0;
        bool handDiscardOk = h0 == 1 && hAfter == 0 && dAfter == d0 + 1 && !inHand && inDiscard;
        bool noUnitAdded = V15UnitCount(ctx, me) == ownUnitsBefore && V15UnitCount(ctx, foe) == foeUnitsBefore && FindOnBoard(ctx, me, cardId) == null;
        bool sideZonesOk = os.Hand.Count == foeHand0 && os.Deck.Count == foeDeck0 && os.Discard.Count == foeDiscard0 && ps.Deck.Count == deck0;

        string wMy1 = V23Snap(wMy), wFoe1 = V23Snap(wFoe), chosen1 = V23Snap(chosen), otherRem1 = V23Snap(otherRem), ownLive1 = V23Snap(ownLive), ownForeign1 = V23Snap(ownForeignRem), foeRem1 = V23Snap(foeRem), foeLive1 = V23Snap(foeLive);
        bool chosenRefOk = ReferenceEquals(ps.Board[sT], chosen) && chosen.OwnerSeat == me;
        bool chosenAliveOk = chosen.IsAlive && !chosen.IsRemnant && !chosen.IsLeavingRemnant;
        int cAtk = chosen.Attack, cRng = chosen.RangedAttack, cArm = chosen.Armor, cHp = chosen.Health, cMhp = chosen.MaxHealth, cTmp = S513TmpN(chosen);
        bool chosenStatsOk = chosenAliveOk && cAtk == remExpAtk && cRng == remExpRng && cArm == remExpArm && cHp == remExpHp && cMhp == remExpHp && cTmp == 0;
        bool chosenEnterOk = chosen.DeployedTurn == ctx.Turn && chosen.SummonSickness && chosen.Exhausted && chosen.AttacksThisTurn == 0;
        bool targetOk = chosenRefOk && chosenAliveOk && chosenStatsOk && chosenEnterOk;
        bool otherRemOk = S514F5SnapSame(otherRem1, otherRem0) && otherRem.IsRemnant && otherRem.Health == 1 && otherRem.Attack == 0;
        bool ownLiveOk = S514F5SnapSame(ownLive1, ownLive0) && ownLive.IsAlive && !ownLive.IsRemnant;
        bool ownForeignOk = S514F5SnapSame(ownForeign1, ownForeign0) && ownForeignRem.IsRemnant && ownForeignRem.Health == 1;
        bool foeRemOk = S514F5SnapSame(foeRem1, foeRem0) && foeRem.IsRemnant && foeRem.Health == 1;
        bool foeLiveOk = S514F5SnapSame(foeLive1, foeLive0) && foeLive.IsAlive && !foeLive.IsRemnant;
        bool wMyOk = S514F5SnapSame(wMy1, wMy0), wFoeOk = S514F5SnapSame(wFoe1, wFoe0);
        bool othersOk = otherRemOk && ownLiveOk && ownForeignOk && foeRemOk && foeLiveOk && wMyOk && wFoeOk;
        bool tallyOk = tallyMe1 - tallyMe0 == 1 && tallyFoe1 == tallyFoe0;
        bool rngSame = rngIdx1 == rngIdx0;

        bool v23DeltaOk = V23AtomDeltaOk(c0.Base.V23, c1.Base.V23, 1, 1, 1, 0, 0, 0, 0, 0);
        bool laneZeroOk = S514F5LaneAllZero(c0.Base, c1.Base);
        bool reanimDeltaOk = S514F5ReanimDeltaOk(c0, c1, 1, 1, 1, 30, 1);
        bool buffTuZero = S514F5BuffTuZero(c0, c1);
        bool countersOk = v23DeltaOk && laneZeroOk && reanimDeltaOk && buffTuZero;

        string atomCast = AtomEngineEvents(ctx, evPlay);
        int rowComposerLogs = V13Occurrences(atomCast, "原子引擎[RowComposer]");
        int reanimLineLogs = V13Occurrences(atomCast, "LineA.Reanimate");
        int reanimVerbLogs = V13Occurrences(atomCast, "ca430 reanimate");
        int ta30Logs = V13Occurrences(atomCast, "ta30_chosen");
        int flippedOneLogs = V13Occurrences(atomCast, "实际翻回 1");
        int flipLogs = V13Occurrences(atomCast, "从**残骸**翻回来");
        bool atomTextOk = rowComposerLogs > 0 && reanimLineLogs > 0 && reanimVerbLogs > 0 && ta30Logs > 0 && flippedOneLogs > 0 && flipLogs >= 1 && atomCast.IndexOf(cardId, StringComparison.Ordinal) >= 0;
        bool noLegacyLog = !V18HasEventText(ctx, evPlay, "战术卡：「");
        bool afterPlayOk = prepOk && playOk && energyOk && handDiscardOk && noUnitAdded && sideZonesOk && targetOk && othersOk && tallyOk && rngSame && countersOk && atomTextOk && noLegacyLog;

        L(fx + "_AFTER_PLAY_STATE chosen[" + chosen1 + "] otherRemnant[" + otherRem1 + "] ownLive[" + ownLive1 + "] ownForeignRemnant[" + ownForeign1 + "] foeRemnant[" + foeRem1 + "] foeLive[" + foeLive1 + "] myWarlord[" + wMy1 + "] foeWarlord[" + wFoe1 + "]");
        L(fx + "_RESULT fixture=" + fx + " scenario=" + (cardId == "SAU41" ? "SAU41_REANIMATION_PROTOCOL_TA30_CHOSEN_REMNANT" : "REANIMATE_HIDDEN_TACTIC_TA30_CHOSEN_REMNANT") + " card=" + cardId + " cardName=" + (def.Name ?? "?") + " cost=" + def.Cost + " targeted=" + def.Targeted + " directSimulatePlay=1 simSlot=" + sT
            + " countersBefore[" + S514F5AtomText(c0) + "]"
            + " playCode=" + playCode + " energyBefore=" + e0 + " energyAfter=" + eAfter + " costPaid=" + costPaid + " handCountBefore=" + h0 + " handCountAfter=" + hAfter + " discardBefore=" + d0 + " discardAfter=" + dAfter + " inDiscard=" + inDiscard + " inHand=" + inHand + " tacticOnBoard=" + (FindOnBoard(ctx, me, cardId) != null) + " ownUnitsBefore=" + ownUnitsBefore + " ownUnitsAfter=" + V15UnitCount(ctx, me) + " foeUnitsBefore=" + foeUnitsBefore + " foeUnitsAfter=" + V15UnitCount(ctx, foe)
            + " chosenSlot=" + sT + " chosenCard=" + remDef.Id + " chosenSameObject=" + ReferenceEquals(ps.Board[sT], chosen) + " chosenOwnerSeat=" + chosen.OwnerSeat + " chosenIsAlive=" + chosen.IsAlive + " chosenIsRemnant=" + chosen.IsRemnant + " chosenIsLeavingRemnant=" + chosen.IsLeavingRemnant
            + " chosenAttackBefore=" + 0 + " chosenAttackAfter=" + cAtk + " chosenRangedAfter=" + cRng + " chosenArmourAfter=" + cArm + " chosenHpBefore=1/1" + " chosenHpAfter=" + cHp + "/" + cMhp + " chosenTempBuffsAfter=" + cTmp
            + " chosenDeployedTurn=" + chosen.DeployedTurn + " turn=" + ctx.Turn + " chosenSummonSickness=" + chosen.SummonSickness + " chosenExhausted=" + chosen.Exhausted + " chosenAttacksThisTurnAfter=" + chosen.AttacksThisTurn + " chosenActiveAbilityUsedSet=false"
            + " otherRemnantCard=" + otherDef.Id + " otherRemnantSlot=" + sO + " otherRemnantUntouched=" + otherRemOk + " otherRemnantIsRemnantAfter=" + otherRem.IsRemnant + " otherRemnantHpAfter=" + otherRem.Health
            + " ownLiveCard=" + liveDef.Id + " ownLiveSlot=" + sL + " ownLiveUntouched=" + ownLiveOk + " ownForeignRemnantCard=" + foreignDef.Id + " ownForeignRemnantSlot=" + sX + " ownForeignRemnantUntouched=" + ownForeignOk + " ownForeignRemnantIsRemnantAfter=" + ownForeignRem.IsRemnant + " ownForeignRemnantFaction=" + (foreignDef.Faction ?? "?")
            + " foeRemnantCard=" + otherDef.Id + " foeRemnantSlot=" + sER + " foeRemnantUntouched=" + foeRemOk + " foeRemnantIsRemnantAfter=" + foeRem.IsRemnant + " foeLiveCard=" + liveDef.Id + " foeLiveSlot=" + sEL + " foeLiveUntouched=" + foeLiveOk
            + " myWarlordUntouched=" + wMyOk + " foeWarlordUntouched=" + wFoeOk + " sideZonesOk=" + sideZonesOk + " tallyReanimatedMeBefore=" + tallyMe0 + " tallyReanimatedMeAfter=" + tallyMe1 + " tallyReanimatedFoeBefore=" + tallyFoe0 + " tallyReanimatedFoeAfter=" + tallyFoe1 + " tallyOk=" + tallyOk + " rngBeforeIdx=" + rngIdx0 + " rngAfterIdx=" + rngIdx1 + " rngSame=" + rngSame
            + " rowComposerLogs=" + rowComposerLogs + " reanimLineLogs=" + reanimLineLogs + " reanimVerbLogs=" + reanimVerbLogs + " ta30Logs=" + ta30Logs + " flippedOneLogs=" + flippedOneLogs + " flipLogs=" + flipLogs
            + " prepOk=" + prepOk + " playOk=" + playOk + " energyOk=" + energyOk + " handDiscardOk=" + handDiscardOk + " noUnitAdded=" + noUnitAdded + " sideZonesOk=" + sideZonesOk + " chosenRefOk=" + chosenRefOk + " chosenAliveOk=" + chosenAliveOk + " chosenStatsOk=" + chosenStatsOk + " chosenEnterOk=" + chosenEnterOk + " targetOk=" + targetOk
            + " otherRemOk=" + otherRemOk + " ownLiveOk=" + ownLiveOk + " ownForeignOk=" + ownForeignOk + " foeRemOk=" + foeRemOk + " foeLiveOk=" + foeLiveOk + " wMyOk=" + wMyOk + " wFoeOk=" + wFoeOk + " othersOk=" + othersOk + " tallyOk=" + tallyOk + " rngSame=" + rngSame
            + " v23DeltaOk=" + v23DeltaOk + " laneZeroOk=" + laneZeroOk + " reanimDeltaOk=" + reanimDeltaOk + " buffTuZero=" + buffTuZero + " countersOk=" + countersOk + " atomTextOk=" + atomTextOk + " noLegacyLog=" + noLegacyLog + " afterPlayOk=" + afterPlayOk
            + " countersAfterPlay[" + S514F5AtomText(c1) + "] deltaAfterPlay[" + V23AtomDelta(c0.Base.V23, c1.Base.V23) + "] laneDeltaAfterPlay[" + S514F5LaneDeltaText(c0, c1) + "]"
            + " atomEventsAfterPlay=[" + atomCast + "]"
            + " NOTE=" + (cardId == "SAU41" ? "S514_F5_SAU41_realHand_realSimulatePlay_targetSlot3_ta30_chosenRemnant_inPlaceRestore_fullPanel_armour2_sick_tallyPlus1_otherAndEnemyUntouched_v23runs1steps1hits1_reanimRows1Targets1Reanim1_lastTa30_zeroRng" : "S514_F5_REANIMATE_hiddenRealHand_realSimulatePlay_targetSlot3_ta30_chosenRemnant_inPlaceRestore_fullPanel_armour2_sick_tallyPlus1_otherAndEnemyUntouched_v23runs1steps1hits1_reanimRows1Targets1Reanim1_lastTa30_zeroRng"));
        L(fx + " atomCountersTextAfter=" + V23AtomText(V23AtomNow()));
        L(fx + " boardAfter:" + AtomBoardSnap(ctx));
        L(fx + " events:" + EventsSince(ctx, evPlay));
    }

    // ════════════════════════════════════════════════════════════════════════════════════════════════════
    //  ATOM_S514_F5_SAU49 · Resurrection Orb（可见战术，runtime type=tactic cost3 targeted=0，非 Ephemeral）
    //   truth：单 ability trigger0 [ca430 reanimate ta10 friendlyUnits=1 includeMinions=1 includeRemnants=1 includeHero=0 conditionsFilter=340 onlyRemnants maxTargets=0]；帧 linea_reanimate_tactic → 目标适配器 linea_ta10_only_remnants → 共享 ResolveUnitTargets（friendly 侧 ta10 池按 PlayOrder 升序 → TargetCriteriaEval.Matches → ConditionEval case340 IsRemnant ∧ card.Faction=="Sautekh"）；maxTargets=0 ⇒ 不裁剪、0 RNG、chosen 不参与。
    //   盘面（全真卡，残骸为夹具低血形态）：己方 slot3 = SAU23 Lychguard 残骸（Armour 2 关键词；应翻回）、slot5 = SAU10 Triarch Praetorian 残骸（应翻回）、slot2 = ASH5 Storm Guardian 残骸（SaimHann/Waystone 异阵营 → onlyRemnants 拒收，须不动）、slot6 = SAU8 Gauss Immortal 存活（非残骸，须不动）；敌方 slot3 = SAU10 残骸（敌座，须不动）、slot5 = SAU8 存活（须不动）；双方督军天然在场。
    //   期望：playCode=0；energy20→17（付3）；手牌1→0、弃牌+1、inDiscard、inHand=False、不落场、不新增单位；两具己方 Sautekh 残骸均原地同对象翻回：SAU23→5/0/2/5-5、SAU10→3/3/0/4-4、TempBuffs0、DeployedTurn=ctx.Turn、SummonSickness=True、Exhausted=True、AttacksThisTurn=0、IsRemnant=False、IsLeavingRemnant=False、IsAlive=True；
    //        异阵营残骸/存活旁观/敌方残骸/敌方存活/双方督军逐字不变；敌方手/牌库/弃牌与本方牌库不变；RNG 不变；ctx.Tally.ReanimatedOf(me)+2、敌座不变。
    //        v23：runs+1 steps+1 hits+2 declined+0 drift+0 heals+0 healActual+0 statHits+0 traitHits+0；旧 V21/V20 全0；
    //        LineA.Reanimate：rows+1 targets+2 reanimated+2 skippedNull/NotRemnant/OffBoard 全0 lastTa=10 lastTargetCount=2；mana/summon/frame/legacy 与 BuffOthers2/TacticUtility 全 Δ0。
    //        日志：原子引擎[RowComposer]·SAU49、LineA.Reanimate、linea_ta10_only_remnants、ta10、ca430 reanimate、实际翻回 2、从**残骸**翻回来 ×2；ta30_chosen 0 次；noLegacyLog。
    // ════════════════════════════════════════════════════════════════════════════════════════════════════
    static IEnumerator RunS514F5Sau49(BattleDriver drv)
    {
        string fx = "ATOM_S514_F5_SAU49", cardId = "SAU49";
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx == null || ctx.IsOver) { E(fx + ": battle over/null ctx before setup"); yield break; }
        var def = FindCard(cardId); var remADef = FindCard("SAU23"); var remBDef = FindCard("SAU10"); var liveDef = FindCard("SAU8"); var foreignDef = FindCard("ASH5");
        if (def == null || remADef == null || remBDef == null || liveDef == null || foreignDef == null) { E(fx + ": CardDatabase 缺真卡 SAU49/SAU23/SAU10/SAU8/ASH5 ⇒ 如实中止"); yield break; }
        RaiseEnergy(ctx, me);
        int cleared = V11ClearMinions(ctx);
        string removedIds; int removedHand = V18ClearOwnHand(ctx, me, out removedIds);
        var ps = ctx.Players[me]; var os = ctx.Players[foe];
        var wMy = ps.Warlord; var wFoe = os.Warlord;
        if (wMy == null || wFoe == null) { E(fx + "_NOT_HIT_SETUP: 缺督军"); yield break; }

        int sA = BoardSlots.SlotOf(BoardSlots.Left, 0);        // 3：己方 Sautekh 残骸 A（SAU23，先注入 → PlayOrder 较小）
        int sB = BoardSlots.SlotOf(BoardSlots.Right, 0);       // 5：己方 Sautekh 残骸 B（SAU10）
        int sX = BoardSlots.SlotOf(BoardSlots.Left, 1);        // 2：己方异阵营残骸（ASH5 Waystone）
        int sL = BoardSlots.SlotOf(BoardSlots.Right, 1);       // 6：己方存活 Sautekh（SAU8）
        int sER = BoardSlots.SlotOf(BoardSlots.Left, 0);       // 3（敌方）：敌方 Sautekh 残骸
        int sEL = BoardSlots.SlotOf(BoardSlots.Right, 0);      // 5（敌方）：敌方存活 Sautekh
        var ownA = V11InjectEnemyUnit(ctx, me, sA, remADef, -1, true, false);
        var ownB = V11InjectEnemyUnit(ctx, me, sB, remBDef, -1, true, false);
        var ownForeignRem = V11InjectEnemyUnit(ctx, me, sX, foreignDef, -1, true, false);
        var ownLive = V11InjectEnemyUnit(ctx, me, sL, liveDef);
        var enemyRem = V11InjectEnemyUnit(ctx, foe, sER, remBDef, -1, true, false);
        var enemyLive = V11InjectEnemyUnit(ctx, foe, sEL, liveDef);
        if (ownA == null || ownB == null || ownForeignRem == null || ownLive == null || enemyRem == null || enemyLive == null)
        { E(fx + "_NOT_HIT_SETUP: 见证注入失败 slots ownA=" + sA + " ownB=" + sB + " foreignRem=" + sX + " ownLive=" + sL + " enemyRem=" + sER + " enemyLive=" + sEL); yield break; }
        S514F5DegradeRemnant(ownA); S514F5DegradeRemnant(ownB); S514F5DegradeRemnant(ownForeignRem); S514F5DegradeRemnant(enemyRem);

        int aAtkExp = remADef.Attack, aRngExp = remADef.RangedAttack, aArmExp = remADef.KwValue("armour"), aHpExp = remADef.Health;
        int bAtkExp = remBDef.Attack, bRngExp = remBDef.RangedAttack, bArmExp = remBDef.KwValue("armour"), bHpExp = remBDef.Health;
        bool prepOk = cleared >= 0 && wMy.IsAlive && wFoe.IsAlive && def.Cost == 3 && def.CardType == 20 && def.Targeted == 0
            && ownA.IsRemnant && ownA.OwnerSeat == me && ownA.Health == 1 && ownA.Attack == 0 && ownA.Exhausted && ownA.SummonSickness && ownA.AttacksThisTurn == 1
            && ownB.IsRemnant && ownB.OwnerSeat == me && ownB.Health == 1 && ownB.Attack == 0 && ownB.Exhausted && ownB.SummonSickness && ownB.AttacksThisTurn == 1
            && ownForeignRem.IsRemnant && ownForeignRem.OwnerSeat == me && ownForeignRem.Health == 1 && (foreignDef.Faction ?? "") != "Sautekh"
            && ownLive.IsAlive && !ownLive.IsRemnant && ownLive.OwnerSeat == me
            && enemyRem.IsRemnant && enemyRem.OwnerSeat == foe && enemyRem.Health == 1
            && enemyLive.IsAlive && !enemyLive.IsRemnant && enemyLive.OwnerSeat == foe
            && ReferenceEquals(ps.Board[sA], ownA) && ReferenceEquals(ps.Board[sB], ownB) && ReferenceEquals(ps.Board[sX], ownForeignRem) && ReferenceEquals(ps.Board[sL], ownLive) && ReferenceEquals(os.Board[sER], enemyRem) && ReferenceEquals(os.Board[sEL], enemyLive)
            && ownA.PlayOrder < ownB.PlayOrder && aAtkExp == 5 && aRngExp == 0 && aArmExp == 2 && aHpExp == 5 && bAtkExp == 3 && bRngExp == 3 && bArmExp == 0 && bHpExp == 4;
        string wMy0 = V23Snap(wMy), wFoe0 = V23Snap(wFoe), ownA0 = V23Snap(ownA), ownB0 = V23Snap(ownB), ownForeign0 = V23Snap(ownForeignRem), ownLive0 = V23Snap(ownLive), enemyRem0 = V23Snap(enemyRem), enemyLive0 = V23Snap(enemyLive);

        var inst = AddToHand(ctx, me, def); int engineHandIdx = HandIndexOf(ctx, me, inst);
        int e0 = ps.Energy, h0 = ps.Hand.Count, d0 = ps.Discard.Count, deck0 = ps.Deck.Count;
        int foeHand0 = os.Hand.Count, foeDeck0 = os.Deck.Count, foeDiscard0 = os.Discard.Count;
        int rngIdx0 = ctx.RandomNumbersIndex, evPlay = ctx.Events.Count, ownUnitsBefore = V15UnitCount(ctx, me), foeUnitsBefore = V15UnitCount(ctx, foe);
        int tallyMe0 = ctx.Tally.ReanimatedOf(me), tallyFoe0 = ctx.Tally.ReanimatedOf(foe);
        S514F5Atom c0 = S514F5AtomNow();
        L(fx + " def: id=" + def.Id + " name=" + def.Name + " cost=" + def.Cost + " type=" + (def.Type ?? "?") + " isUnit=" + def.IsUnit + " cardType=" + def.CardType + " spellType=" + def.SpellType + " targeted=" + def.Targeted + " desc=" + (def.Desc ?? ""));
        L(fx + " planReadOnly: " + V23Plan(def));
        L(fx + " setup: clearedMinions=" + cleared + " clearedOwnHand=" + removedHand + " removedIds=(" + removedIds + ") ownRemnantA=" + remADef.Id + "@" + sA + " ownRemnantB=" + remBDef.Id + "@" + sB + " ownForeignRemnant=" + foreignDef.Id + "@" + sX + " ownLive=" + liveDef.Id + "@" + sL + " enemyRemnant=" + remBDef.Id + "@" + sER + " enemyLive=" + liveDef.Id + "@" + sEL + " prepOk=" + prepOk + " energyBeforePlay=" + e0 + " handIndex=" + engineHandIdx + " handCount=" + h0 + " turn=" + ctx.Turn + " active=" + ctx.Active);
        L(fx + " fixturePrep: allRemnantWitnesses=IsRemnant+AttackBase0+RangedAttackBase0+MaxHealthBase1+Armor0+Health1+SummonSickness+Exhausted+AttacksThisTurn1 (keywords kept); ownA=SAU23[Sautekh] ownB=SAU10[Sautekh] foreign=ASH5[SaimHann,Waystone keyword,forced remnant -> onlyRemnants Sautekh gate must exclude]; ownLive=SAU8[not remnant]; enemyRem=SAU10[Sautekh,enemy seat]; flagsActiveAbilityUsedSet=false");
        L(fx + " baselineSnaps: ownA[" + ownA0 + "] ownB[" + ownB0 + "] ownForeignRemnant[" + ownForeign0 + "] ownLive[" + ownLive0 + "] enemyRemnant[" + enemyRem0 + "] enemyLive[" + enemyLive0 + "] myWarlord[" + wMy0 + "] foeWarlord[" + wFoe0 + "]");
        if (engineHandIdx < 0) { E(fx + "_NOT_HIT_NO_ENGINE_HAND_INDEX: AddToHand(SAU49) 后 Hand.IndexOf(inst)<0"); yield break; }
        L(fx + " play: card=" + cardId + " handIdx=" + engineHandIdx + " energy=" + e0 + " targetSlot=-1 chosenProvided=false countersBefore[" + S514F5AtomText(c0) + "]");
        int playCode = drv.SimulatePlay(engineHandIdx, -1);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        S514F5Atom c1 = S514F5AtomNow();

        int eAfter = ps.Energy, hAfter = ps.Hand.Count, dAfter = ps.Discard.Count, rngIdx1 = ctx.RandomNumbersIndex;
        bool inHand = Gof72UiInHand(ctx, me, inst), inDiscard = Gof72UiInDiscard(ctx, me, inst);
        int tallyMe1 = ctx.Tally.ReanimatedOf(me), tallyFoe1 = ctx.Tally.ReanimatedOf(foe);
        int costPaid = e0 - eAfter;
        bool playOk = playCode == RuleCodes.OK;
        bool energyOk = costPaid == def.Cost && eAfter >= 0;
        bool handDiscardOk = h0 == 1 && hAfter == 0 && dAfter == d0 + 1 && !inHand && inDiscard;
        bool noUnitAdded = V15UnitCount(ctx, me) == ownUnitsBefore && V15UnitCount(ctx, foe) == foeUnitsBefore && FindOnBoard(ctx, me, cardId) == null;
        bool sideZonesOk = os.Hand.Count == foeHand0 && os.Deck.Count == foeDeck0 && os.Discard.Count == foeDiscard0 && ps.Deck.Count == deck0;

        string wMy1 = V23Snap(wMy), wFoe1 = V23Snap(wFoe), ownA1 = V23Snap(ownA), ownB1 = V23Snap(ownB), ownForeign1 = V23Snap(ownForeignRem), ownLive1 = V23Snap(ownLive), enemyRem1 = V23Snap(enemyRem), enemyLive1 = V23Snap(enemyLive);
        bool aRefOk = ReferenceEquals(ps.Board[sA], ownA) && ownA.OwnerSeat == me;
        bool bRefOk = ReferenceEquals(ps.Board[sB], ownB) && ownB.OwnerSeat == me;
        int aAtk = ownA.Attack, aRng = ownA.RangedAttack, aArm = ownA.Armor, aHp = ownA.Health, aMhp = ownA.MaxHealth, aTmp = S513TmpN(ownA);
        int bAtk = ownB.Attack, bRng = ownB.RangedAttack, bArm = ownB.Armor, bHp = ownB.Health, bMhp = ownB.MaxHealth, bTmp = S513TmpN(ownB);
        bool aAliveOk = ownA.IsAlive && !ownA.IsRemnant && !ownA.IsLeavingRemnant;
        bool bAliveOk = ownB.IsAlive && !ownB.IsRemnant && !ownB.IsLeavingRemnant;
        bool aStatsOk = aAliveOk && aAtk == aAtkExp && aRng == aRngExp && aArm == aArmExp && aHp == aHpExp && aMhp == aHpExp && aTmp == 0;
        bool bStatsOk = bAliveOk && bAtk == bAtkExp && bRng == bRngExp && bArm == bArmExp && bHp == bHpExp && bMhp == bHpExp && bTmp == 0;
        bool aEnterOk = ownA.DeployedTurn == ctx.Turn && ownA.SummonSickness && ownA.Exhausted && ownA.AttacksThisTurn == 0;
        bool bEnterOk = ownB.DeployedTurn == ctx.Turn && ownB.SummonSickness && ownB.Exhausted && ownB.AttacksThisTurn == 0;
        bool aOk = aRefOk && aAliveOk && aStatsOk && aEnterOk;
        bool bOk = bRefOk && bAliveOk && bStatsOk && bEnterOk;
        bool foreignOk = S514F5SnapSame(ownForeign1, ownForeign0) && ownForeignRem.IsRemnant && ownForeignRem.Health == 1 && ownForeignRem.Attack == 0;
        bool ownLiveOk = S514F5SnapSame(ownLive1, ownLive0) && ownLive.IsAlive && !ownLive.IsRemnant;
        bool enemyRemOk = S514F5SnapSame(enemyRem1, enemyRem0) && enemyRem.IsRemnant && enemyRem.Health == 1 && enemyRem.Attack == 0;
        bool enemyLiveOk = S514F5SnapSame(enemyLive1, enemyLive0) && enemyLive.IsAlive && !enemyLive.IsRemnant;
        bool wMyOk = S514F5SnapSame(wMy1, wMy0), wFoeOk = S514F5SnapSame(wFoe1, wFoe0);
        bool othersOk = foreignOk && ownLiveOk && enemyRemOk && enemyLiveOk && wMyOk && wFoeOk;
        bool tallyOk = tallyMe1 - tallyMe0 == 2 && tallyFoe1 == tallyFoe0;
        bool rngSame = rngIdx1 == rngIdx0;

        bool v23DeltaOk = V23AtomDeltaOk(c0.Base.V23, c1.Base.V23, 1, 1, 2, 0, 0, 0, 0, 0);
        bool laneZeroOk = S514F5LaneAllZero(c0.Base, c1.Base);
        bool reanimDeltaOk = S514F5ReanimDeltaOk(c0, c1, 1, 2, 2, 10, 2);
        bool buffTuZero = S514F5BuffTuZero(c0, c1);
        bool countersOk = v23DeltaOk && laneZeroOk && reanimDeltaOk && buffTuZero;

        string atomCast = AtomEngineEvents(ctx, evPlay);
        int rowComposerLogs = V13Occurrences(atomCast, "原子引擎[RowComposer]");
        int reanimLineLogs = V13Occurrences(atomCast, "LineA.Reanimate");
        int ta10ShapeLogs = V13Occurrences(atomCast, "linea_ta10_only_remnants");
        int ta30Logs = V13Occurrences(atomCast, "ta30_chosen");
        int reanimVerbLogs = V13Occurrences(atomCast, "ca430 reanimate");
        int flippedTwoLogs = V13Occurrences(atomCast, "实际翻回 2");
        int flipLogs = V13Occurrences(atomCast, "从**残骸**翻回来");
        bool atomTextOk = rowComposerLogs > 0 && reanimLineLogs > 0 && ta10ShapeLogs > 0 && ta30Logs == 0 && reanimVerbLogs > 0 && flippedTwoLogs > 0 && flipLogs >= 2 && atomCast.IndexOf(cardId, StringComparison.Ordinal) >= 0;
        bool noLegacyLog = !V18HasEventText(ctx, evPlay, "战术卡：「");
        bool afterPlayOk = prepOk && playOk && energyOk && handDiscardOk && noUnitAdded && sideZonesOk && aOk && bOk && othersOk && tallyOk && rngSame && countersOk && atomTextOk && noLegacyLog;

        L(fx + "_AFTER_PLAY_STATE ownA[" + ownA1 + "] ownB[" + ownB1 + "] ownForeignRemnant[" + ownForeign1 + "] ownLive[" + ownLive1 + "] enemyRemnant[" + enemyRem1 + "] enemyLive[" + enemyLive1 + "] myWarlord[" + wMy1 + "] foeWarlord[" + wFoe1 + "]");
        L(fx + "_RESULT fixture=" + fx + " scenario=SAU49_RESURRECTION_ORB_REANIMATE_ALL_FRIENDLY_SAUTEKH_REMNANTS card=" + cardId + " cardName=" + (def.Name ?? "?") + " cost=" + def.Cost + " targeted=" + def.Targeted + " directSimulatePlay=1 simSlot=-1 chosenProvided=false"
            + " countersBefore[" + S514F5AtomText(c0) + "]"
            + " playCode=" + playCode + " energyBefore=" + e0 + " energyAfter=" + eAfter + " costPaid=" + costPaid + " handCountBefore=" + h0 + " handCountAfter=" + hAfter + " discardBefore=" + d0 + " discardAfter=" + dAfter + " inDiscard=" + inDiscard + " inHand=" + inHand + " tacticOnBoard=" + (FindOnBoard(ctx, me, cardId) != null) + " ownUnitsBefore=" + ownUnitsBefore + " ownUnitsAfter=" + V15UnitCount(ctx, me) + " foeUnitsBefore=" + foeUnitsBefore + " foeUnitsAfter=" + V15UnitCount(ctx, foe)
            + " ownASlot=" + sA + " ownACard=" + remADef.Id + " ownASameObject=" + ReferenceEquals(ps.Board[sA], ownA) + " ownAIsAlive=" + ownA.IsAlive + " ownAIsRemnant=" + ownA.IsRemnant + " ownAIsLeavingRemnant=" + ownA.IsLeavingRemnant + " ownAAttackBefore=0 ownAAttackAfter=" + aAtk + " ownARangedAfter=" + aRng + " ownAArmourBefore=0 ownAArmourAfter=" + aArm + " ownAHpBefore=1/1 ownAHpAfter=" + aHp + "/" + aMhp + " ownATempBuffsAfter=" + aTmp + " ownADeployedTurn=" + ownA.DeployedTurn + " ownASummonSickness=" + ownA.SummonSickness + " ownAExhausted=" + ownA.Exhausted + " ownAAttacksThisTurnAfter=" + ownA.AttacksThisTurn
            + " ownBSlot=" + sB + " ownBCard=" + remBDef.Id + " ownBSameObject=" + ReferenceEquals(ps.Board[sB], ownB) + " ownBIsAlive=" + ownB.IsAlive + " ownBIsRemnant=" + ownB.IsRemnant + " ownBIsLeavingRemnant=" + ownB.IsLeavingRemnant + " ownBAttackBefore=0 ownBAttackAfter=" + bAtk + " ownBRangedAfter=" + bRng + " ownBArmourAfter=" + bArm + " ownBHpBefore=1/1 ownBHpAfter=" + bHp + "/" + bMhp + " ownBTempBuffsAfter=" + bTmp + " ownBDeployedTurn=" + ownB.DeployedTurn + " ownBSummonSickness=" + ownB.SummonSickness + " ownBExhausted=" + ownB.Exhausted + " ownBAttacksThisTurnAfter=" + ownB.AttacksThisTurn + " turn=" + ctx.Turn
            + " ownForeignRemnantCard=" + foreignDef.Id + " ownForeignRemnantSlot=" + sX + " ownForeignRemnantFaction=" + (foreignDef.Faction ?? "?") + " ownForeignRemnantUntouched=" + foreignOk + " ownForeignRemnantIsRemnantAfter=" + ownForeignRem.IsRemnant + " ownForeignRemnantHpAfter=" + ownForeignRem.Health
            + " ownLiveCard=" + liveDef.Id + " ownLiveSlot=" + sL + " ownLiveUntouched=" + ownLiveOk + " enemyRemnantCard=" + remBDef.Id + " enemyRemnantSlot=" + sER + " enemyRemnantUntouched=" + enemyRemOk + " enemyRemnantIsRemnantAfter=" + enemyRem.IsRemnant + " enemyLiveCard=" + liveDef.Id + " enemyLiveSlot=" + sEL + " enemyLiveUntouched=" + enemyLiveOk
            + " myWarlordUntouched=" + wMyOk + " foeWarlordUntouched=" + wFoeOk + " sideZonesOk=" + sideZonesOk + " tallyReanimatedMeBefore=" + tallyMe0 + " tallyReanimatedMeAfter=" + tallyMe1 + " tallyReanimatedFoeBefore=" + tallyFoe0 + " tallyReanimatedFoeAfter=" + tallyFoe1 + " tallyOk=" + tallyOk + " rngBeforeIdx=" + rngIdx0 + " rngAfterIdx=" + rngIdx1 + " rngSame=" + rngSame
            + " rowComposerLogs=" + rowComposerLogs + " reanimLineLogs=" + reanimLineLogs + " ta10ShapeLogs=" + ta10ShapeLogs + " ta30Logs=" + ta30Logs + " reanimVerbLogs=" + reanimVerbLogs + " flippedTwoLogs=" + flippedTwoLogs + " flipLogs=" + flipLogs
            + " prepOk=" + prepOk + " playOk=" + playOk + " energyOk=" + energyOk + " handDiscardOk=" + handDiscardOk + " noUnitAdded=" + noUnitAdded + " sideZonesOk=" + sideZonesOk + " aRefOk=" + aRefOk + " aAliveOk=" + aAliveOk + " aStatsOk=" + aStatsOk + " aEnterOk=" + aEnterOk + " aOk=" + aOk + " bRefOk=" + bRefOk + " bAliveOk=" + bAliveOk + " bStatsOk=" + bStatsOk + " bEnterOk=" + bEnterOk + " bOk=" + bOk
            + " foreignOk=" + foreignOk + " ownLiveOk=" + ownLiveOk + " enemyRemOk=" + enemyRemOk + " enemyLiveOk=" + enemyLiveOk + " wMyOk=" + wMyOk + " wFoeOk=" + wFoeOk + " othersOk=" + othersOk + " tallyOk=" + tallyOk + " rngSame=" + rngSame
            + " v23DeltaOk=" + v23DeltaOk + " laneZeroOk=" + laneZeroOk + " reanimDeltaOk=" + reanimDeltaOk + " buffTuZero=" + buffTuZero + " countersOk=" + countersOk + " atomTextOk=" + atomTextOk + " noLegacyLog=" + noLegacyLog + " afterPlayOk=" + afterPlayOk
            + " countersAfterPlay[" + S514F5AtomText(c1) + "] deltaAfterPlay[" + V23AtomDelta(c0.Base.V23, c1.Base.V23) + "] laneDeltaAfterPlay[" + S514F5LaneDeltaText(c0, c1) + "]"
            + " atomEventsAfterPlay=[" + atomCast + "]"
            + " NOTE=S514_F5_SAU49_realHand_realSimulatePlay_idx-1_paid3_20to17_ta10OnlyRemnants_twoOwnSautekhRemnantsInPlaceRestored_armour2Restored_foreignWaystoneRemnantAndEnemyRemnantAndLiveUntouched_tallyPlus2_v23runs1steps1hits2_reanimRows1Targets2Reanim2_lastTa10_zeroRng");
        L(fx + " atomCountersTextAfter=" + V23AtomText(V23AtomNow()));
        L(fx + " boardAfter:" + AtomBoardSnap(ctx));
        L(fx + " events:" + EventsSince(ctx, evPlay));
    }

    // ════════════════════════════════════════════════════════════════════════════════════════════════════
    //  ATOM_S514_F5_PATHOFCOMMAND（隐藏 9c3562ff…）／ATOM_S514_F5_SKYBORNE（隐藏 e59ac9e4…）
    //   真手牌真打，runtime targeted=0 ⇒ SimulatePlay(engineHandIdx,-1)。双方清空后仅督军（同 SAU46 模板）。
    //   truth：
    //     Path of Command：cost2 Ephemeral；abilityTriggers=[0]；恰 1 ability trigger0，logic[0] ca70 ta120 休眠；summon.unitsToSummon=[ASH5] all=0 isForEnemy=0 createAtPos=0；同行休眠 damage{min2,max4,type5}＋buffEffect{bt3 addTrait trait350 tv2 untilEndOfTurn1}；unitConditions role=nontarget cond10。
    //     Skyborne：cost1（卡面 traits Ephemeral）；两条 ability 均 trigger0，各 1 行 ca70 ta120 休眠；两条 summon.unitsToSummon=[ASH5] all=1 isForEnemy=0 createAtPos=0；两条同行休眠 damage{2,4,type5}＋buffEffect{bt3 trait350 tv2 untilEndOfTurn1}；unitConditions cardtarget cond275＋nontarget cond10。
    //   帧 linea_summon_variant_tactic（Order44，整卡全部行 ∈ {LineA.SummonFixed,LineA.VfxOnly}）→ 逐 ability/行 单模板 [ASH5] 每行 rounds=max(1,fm=0)=1 → B115 RunSummonUnitRowOfEnchantment → 单模板 GetRandomInt(0,1) 不耗游标、all=1 对单模板仍恰 1 张 → 己方侧新实例 ASH5。
    //   期望（B553 exec.Path / exec.Sky 逐项；truth cards_engine.json）：playCode=0；
    //     Path：energy20→18（付2）；Sky：energy20→19（付1）；手牌1→0、弃牌+1、inDiscard、inHand=False、不落场为棋盘单位；
    //     新增 token 数：Path 恰 1 只、Sky 恰 2 只，全在己方棋盘非督军槽、升序槽记录（按 SAU46 的 L1/L2 先例预计先落 5；Sky 预计 5,3 → 升序 3,5；本夹具只硬闸「合法己方非督军槽/互异/Board 引用一致」，槽序作读数记录不参与 afterPlayOk）；
    //     每只均为全新不同实例：Card.Id=ASH5、OwnerSeat=me、IsAlive、非残骸、InstanceId &gt; 战前 ctx.InstanceCount 且互异、TempBuffs=0、面板 Attack2 / RangedAttack1 / Armour0 / Health2 / MaxHealth2（卡面值，无任何休眠伤害/增益痕迹）；
    //     无敌方新增、无其它杂项新增；双方督军面板/Attack/Ranged/Armour/Health/MaxHealth/TempBuffs 逐字不变（休眠 damage 2-4 与 bt3 trait350 tv2 未施于任何督军或召唤物）；敌方手/牌库/弃牌与本方牌库不变；
    //     RNG 不变；v23：Path runs+1 steps+1 hits+1；Sky runs+1 steps+2 hits+2；两者 declined0 drift0 heals0 healActual0 statHits0 traitHits0，旧 V21/V20 全0；
    //     LineA.SummonFixed/VfxOnly：Path rows+1 rounds+1 summoned+1 vfx+0；Sky rows+2 rounds+2 summoned+2 vfx+0；mana/frame/legacy Scb·Dh·Pilot 与 BuffOthers2/TacticUtility 全 Δ0；
    //     日志：原子引擎[RowComposer]·id；`LineA.SummonFixed · 单模板 [ASH5]` 次数=token 数；`休眠目标型=纯ta120` 次数=行数；`dormantDamage 2`／`dormantBuff bt3 trait350 tv2`／只入闸不施加 各≥行数；`LineA.VfxOnly` 0 次；final `fired=1`（Path）／`fired=2`（Sky）；noLegacyLog。
    // ════════════════════════════════════════════════════════════════════════════════════════════════════
    static IEnumerator RunS514F5PathOfCommand(BattleDriver drv) { return S514F5RunSummonFixed(drv, "ATOM_S514_F5_PATHOFCOMMAND", S514F5IdPath, true); }
    static IEnumerator RunS514F5Skyborne(BattleDriver drv) { return S514F5RunSummonFixed(drv, "ATOM_S514_F5_SKYBORNE", S514F5IdSky, false); }

    static IEnumerator S514F5RunSummonFixed(BattleDriver drv, string fx, string cardId, bool isPath)
    {
        int expTokens = isPath ? 1 : 2, expSteps = isPath ? 1 : 2, expSummoned = isPath ? 1 : 2;
        string tokId = "ASH5";
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx == null || ctx.IsOver) { E(fx + ": battle over/null ctx before setup"); yield break; }
        var def = FindCard(cardId); var tokDef = FindCard(tokId);
        if (def == null || tokDef == null) { E(fx + ": CardDatabase 缺真卡 " + cardId + "/ASH5 ⇒ 如实中止"); yield break; }
        RaiseEnergy(ctx, me);
        int cleared = V11ClearMinions(ctx);
        string removedIds; int removedHand = V18ClearOwnHand(ctx, me, out removedIds);
        var ps = ctx.Players[me]; var os = ctx.Players[foe];
        var wMy = ps.Warlord; var wFoe = os.Warlord;
        if (wMy == null || wFoe == null) { E(fx + "_NOT_HIT_SETUP: 缺督军"); yield break; }
        var beforeOwn = new List<UnitState>(); var beforeFoe = new List<UnitState>();
        for (int s = 0; s < BoardSpec.Size; s++) { if (ps.Board[s] != null) beforeOwn.Add(ps.Board[s]); if (os.Board[s] != null) beforeFoe.Add(os.Board[s]); }
        int expCost = isPath ? 2 : 1;
        int tokAtk = tokDef.Attack, tokRng = tokDef.RangedAttack, tokArm = tokDef.KwValue("armour"), tokHp = tokDef.Health;
        bool prepOk = cleared >= 0 && wMy.IsAlive && wFoe.IsAlive && beforeOwn.Count == 1 && ReferenceEquals(beforeOwn[0], wMy) && beforeFoe.Count == 1 && ReferenceEquals(beforeFoe[0], wFoe)
            && def.Cost == expCost && def.CardType == 20 && def.Targeted == 0 && !string.IsNullOrEmpty(def.Type) && def.Type == "tactic"
            && tokDef.CardType == 0 && tokDef.IsUnit && tokAtk == 2 && tokRng == 1 && tokArm == 0 && tokHp == 2;
        string wMy0 = V23Snap(wMy), wFoe0 = V23Snap(wFoe);
        int wMyHp0 = wMy.Health, wMyAtk0 = wMy.Attack, wMyRng0 = wMy.RangedAttack, wMyArm0 = wMy.Armor, wMyMhp0 = wMy.MaxHealth, wMyTmp0 = S513TmpN(wMy);
        int wFoeHp0 = wFoe.Health, wFoeAtk0 = wFoe.Attack, wFoeRng0 = wFoe.RangedAttack, wFoeArm0 = wFoe.Armor, wFoeMhp0 = wFoe.MaxHealth, wFoeTmp0 = S513TmpN(wFoe);

        var inst = AddToHand(ctx, me, def); int engineHandIdx = HandIndexOf(ctx, me, inst);
        int e0 = ps.Energy, h0 = ps.Hand.Count, d0 = ps.Discard.Count, deck0 = ps.Deck.Count;
        int foeHand0 = os.Hand.Count, foeDeck0 = os.Deck.Count, foeDiscard0 = os.Discard.Count;
        int rngIdx0 = ctx.RandomNumbersIndex, evPlay = ctx.Events.Count, ownUnitsBefore = V15UnitCount(ctx, me), foeUnitsBefore = V15UnitCount(ctx, foe);
        int instBefore = ctx.InstanceCount;
        S514F5Atom c0 = S514F5AtomNow();
        L(fx + " def: id=" + def.Id + " name=" + def.Name + " cost=" + def.Cost + " type=" + (def.Type ?? "?") + " isUnit=" + def.IsUnit + " cardType=" + def.CardType + " spellType=" + def.SpellType + " targeted=" + def.Targeted + " hasTraitEphemeral=" + def.HasTrait("ephemeral") + " desc=" + (def.Desc ?? ""));
        L(fx + " planReadOnly: " + V23Plan(def));
        L(fx + " tokenDef: id=" + tokDef.Id + " name=" + tokDef.Name + " cardType=" + tokDef.CardType + " cost=" + tokDef.Cost + " attack=" + tokAtk + " ranged=" + tokRng + " armour=" + tokArm + " health=" + tokHp);
        L(fx + " setup: clearedMinions=" + cleared + " clearedOwnHand=" + removedHand + " removedIds=(" + removedIds + ") boardsAfterClear=own:" + beforeOwn.Count + ",foe:" + beforeFoe.Count + " (warlords only, SAU46 template) prepOk=" + prepOk + " energyBeforePlay=" + e0 + " handIndex=" + engineHandIdx + " handCount=" + h0 + " turn=" + ctx.Turn + " active=" + ctx.Active + " instanceCountBefore=" + instBefore);
        L(fx + " fixturePrep: noMinionWitnesses (both boards warlords only -> deterministic empty-board summon slots; unrelated units = both warlords verified untouched + no stray new board object)");
        L(fx + " baselineSnaps: myWarlord[" + wMy0 + "] foeWarlord[" + wFoe0 + "]");
        if (engineHandIdx < 0) { E(fx + "_NOT_HIT_NO_ENGINE_HAND_INDEX: AddToHand(" + cardId + ") 后 Hand.IndexOf(inst)<0"); yield break; }
        L(fx + " play: card=" + cardId + " handIdx=" + engineHandIdx + " energy=" + e0 + " expectedTokens=" + expTokens + " targetSlot=-1 countersBefore[" + S514F5AtomText(c0) + "]");
        int playCode = drv.SimulatePlay(engineHandIdx, -1);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        S514F5Atom c1 = S514F5AtomNow();

        int eAfter = ps.Energy, hAfter = ps.Hand.Count, dAfter = ps.Discard.Count, rngIdx1 = ctx.RandomNumbersIndex;
        bool inHand = Gof72UiInHand(ctx, me, inst), inDiscard = Gof72UiInDiscard(ctx, me, inst);
        int costPaid = e0 - eAfter;
        bool playOk = playCode == RuleCodes.OK;
        bool energyOk = costPaid == def.Cost && eAfter >= 0;
        bool handDiscardOk = h0 == 1 && hAfter == 0 && dAfter == d0 + 1 && !inHand && inDiscard;
        bool noTacticOnBoard = FindOnBoard(ctx, me, cardId) == null;
        bool rngSame = rngIdx1 == rngIdx0;

        var scan = S514F5ScanSpawns(ctx, me, beforeOwn, beforeFoe, tokId);
        bool countOk = scan.Tokens.Count == expTokens;
        bool tok0Ok = S514F5TokenOk(countOk ? scan.Tokens[0] : null, me, tokId, tokAtk, tokRng, tokArm, tokHp, instBefore);
        bool tok1Ok = true; if (expTokens == 2) tok1Ok = S514F5TokenOk(countOk ? scan.Tokens[1] : null, me, tokId, tokAtk, tokRng, tokArm, tokHp, instBefore);
        bool distinct = countOk;
        if (countOk)
        {
            for (int i = 0; i < scan.Tokens.Count && distinct; i++)
                for (int j = i + 1; j < scan.Tokens.Count; j++)
                    if (ReferenceEquals(scan.Tokens[i], scan.Tokens[j]) || scan.Tokens[i].InstanceId == scan.Tokens[j].InstanceId) { distinct = false; break; }
        }
        bool slotsOk = countOk && scan.Slots.Count == scan.Tokens.Count && distinct;
        if (slotsOk)
        {
            for (int i = 0; i < scan.Tokens.Count && slotsOk; i++)
            {
                int s = scan.Slots[i];
                if (s < 0 || s >= BoardSpec.Size || s == BoardSpec.WarlordSlot || !ReferenceEquals(ps.Board[s], scan.Tokens[i]) || scan.Tokens[i].OwnerSeat != me) slotsOk = false;
                for (int j = i + 1; j < scan.Slots.Count && slotsOk; j++) if (scan.Slots[j] == s) slotsOk = false;
            }
        }
        bool summonedOk = prepOk && countOk && tok0Ok && tok1Ok && distinct && slotsOk && scan.StrayOwn.Count == 0 && scan.StrayFoe.Count == 0
            && V15UnitCount(ctx, me) == ownUnitsBefore + expTokens && V15UnitCount(ctx, foe) == foeUnitsBefore;
        string wMy1 = V23Snap(wMy), wFoe1 = V23Snap(wFoe);
        bool warlordSnapSame = S514F5SnapSame(wMy1, wMy0) && S514F5SnapSame(wFoe1, wFoe0);
        bool warlordStatsExplicit = wMy.Health == wMyHp0 && wMy.Attack == wMyAtk0 && wMy.RangedAttack == wMyRng0 && wMy.Armor == wMyArm0 && wMy.MaxHealth == wMyMhp0 && S513TmpN(wMy) == wMyTmp0
            && wFoe.Health == wFoeHp0 && wFoe.Attack == wFoeAtk0 && wFoe.RangedAttack == wFoeRng0 && wFoe.Armor == wFoeArm0 && wFoe.MaxHealth == wFoeMhp0 && S513TmpN(wFoe) == wFoeTmp0;
        bool zonesOk = os.Hand.Count == foeHand0 && os.Deck.Count == foeDeck0 && os.Discard.Count == foeDiscard0 && ps.Deck.Count == deck0;
        bool othersOk = warlordSnapSame && warlordStatsExplicit && zonesOk && V15UnitCount(ctx, foe) == foeUnitsBefore;

        bool v23DeltaOk = V23AtomDeltaOk(c0.Base.V23, c1.Base.V23, 1, expSteps, expSummoned, 0, 0, 0, 0, 0);
        bool manaFrameLegacyZero = S514F5ManaFrameLegacyZero(c0.Base, c1.Base);
        bool summonDeltaOk = S514F5SumCountersAre(c0.Base, c1.Base, expTokens, expTokens, expTokens, 0);
        bool buffTuZero = S514F5BuffTuZero(c0, c1);
        bool laneDeltaOk = manaFrameLegacyZero && summonDeltaOk && buffTuZero;
        bool countersOk = v23DeltaOk && laneDeltaOk;

        string atomCast = AtomEngineEvents(ctx, evPlay);
        int rowComposerLogs = V13Occurrences(atomCast, "原子引擎[RowComposer]");
        int summonFixedLogs = V13Occurrences(atomCast, "LineA.SummonFixed · 单模板 [ASH5]");
        int ta120DormantLogs = V13Occurrences(atomCast, "休眠目标型=纯ta120");
        int dormantDamageLogs = V13Occurrences(atomCast, "dormantDamage 2");
        int dormantBuffLogs = V13Occurrences(atomCast, "dormantBuff bt3 trait350 tv2");
        int dormantNotAppliedLogs = V13Occurrences(atomCast, "只入闸/投影、⛔不施加");
        int vfxOnlyLogs = V13Occurrences(atomCast, "LineA.VfxOnly");
        int finalFiredLogs = V13Occurrences(atomCast, "fired=" + expTokens + " runs=1");
        bool atomTextOk = rowComposerLogs > 0 && summonFixedLogs == expTokens && ta120DormantLogs == expTokens && dormantDamageLogs >= expTokens && dormantBuffLogs >= expTokens && dormantNotAppliedLogs >= expTokens && vfxOnlyLogs == 0 && finalFiredLogs >= 1 && atomCast.IndexOf(cardId, StringComparison.Ordinal) >= 0;
        bool noLegacyLog = !V18HasEventText(ctx, evPlay, "战术卡：「");
        bool afterPlayOk = prepOk && playOk && energyOk && handDiscardOk && noTacticOnBoard && rngSame && summonedOk && othersOk && v23DeltaOk && laneDeltaOk && atomTextOk && noLegacyLog;

        string tok0Snap = countOk ? S514F5TokenBrief(scan.Tokens[0]) : "unit=null";
        string tok1Snap = countOk && scan.Tokens.Count > 1 ? S514F5TokenBrief(scan.Tokens[1]) : "unit=null";
        string slotsAsc = S513Slots(scan.Slots);
        string expectedSlotPattern = isPath ? "5" : "3,5";
        L(fx + "_AFTER_PLAY_STATE myWarlord[" + wMy1 + "] foeWarlord[" + wFoe1 + "] boardAfter:" + AtomBoardSnap(ctx));
        L(fx + "_RESULT fixture=" + fx + " scenario=" + (isPath ? "PATH_OF_COMMAND_HIDDEN_EPHEMERAL_ONE_SUMMONFIXED_ASH5_DORMANT_NOT_APPLIED" : "SKYBORNE_DEPLOYMENT_HIDDEN_EPHEMERAL_TWO_TRIGGER0_ABILITIES_TWO_SUMMONFIXED_ASH5_ZERO_RNG") + " card=" + cardId + " cardName=" + (def.Name ?? "?") + " cost=" + def.Cost + " targeted=" + def.Targeted + " directSimulatePlay=1 simSlot=-1"
            + " countersBefore[" + S514F5AtomText(c0) + "]"
            + " playCode=" + playCode + " energyBefore=" + e0 + " energyAfter=" + eAfter + " costPaid=" + costPaid + " handCountBefore=" + h0 + " handCountAfter=" + hAfter + " discardBefore=" + d0 + " discardAfter=" + dAfter + " inDiscard=" + inDiscard + " inHand=" + inHand + " tacticOnBoard=" + !noTacticOnBoard + " ownUnitsBefore=" + ownUnitsBefore + " ownUnitsAfter=" + V15UnitCount(ctx, me) + " foeUnitsBefore=" + foeUnitsBefore + " foeUnitsAfter=" + V15UnitCount(ctx, foe)
            + " expectedTokens=" + expTokens + " summonedCount=" + scan.Tokens.Count + " spawnedSlotsAsc=" + slotsAsc + " expectedSlotPatternBySAU46L1L2=" + expectedSlotPattern + " strayNew=[" + string.Join(",", scan.StrayOwn.ToArray()) + "] strayFoe=[" + string.Join(",", scan.StrayFoe.ToArray()) + "]"
            + " instanceCountBefore=" + instBefore + " tok0Ok=" + tok0Ok + " tok1Ok=" + tok1Ok + " distinct=" + distinct + " slotsOk=" + slotsOk + " summonedOk=" + summonedOk + " othersOk=" + othersOk + " warlordSnapSame=" + warlordSnapSame + " warlordStatsExplicit=" + warlordStatsExplicit + " zonesOk=" + zonesOk
            + " tok0[" + tok0Snap + "] tok1[" + tok1Snap + "] myWarlordAfter[" + wMy1 + "] foeWarlordAfter[" + wFoe1 + "]"
            + " v23RunsDelta=" + (c1.Base.V23.Runs - c0.Base.V23.Runs) + " v23StepsDelta=" + (c1.Base.V23.Steps - c0.Base.V23.Steps) + " v23HitsDelta=" + (c1.Base.V23.Hits - c0.Base.V23.Hits) + " v23DeclinedDelta=" + (c1.Base.V23.Declined - c0.Base.V23.Declined) + " v23DriftDelta=" + (c1.Base.V23.Drift - c0.Base.V23.Drift) + " v23HealsDelta=" + (c1.Base.V23.Heals - c0.Base.V23.Heals) + " v23HealActualDelta=" + (c1.Base.V23.HealActual - c0.Base.V23.HealActual) + " v23StatHitsDelta=" + (c1.Base.V23.StatHits - c0.Base.V23.StatHits) + " v23TraitHitsDelta=" + (c1.Base.V23.TraitHits - c0.Base.V23.TraitHits)
            + " sumRowsDelta=" + (c1.Base.SumRows - c0.Base.SumRows) + " sumRoundsDelta=" + (c1.Base.SumRounds - c0.Base.SumRounds) + " summonedDelta=" + (c1.Base.Summoned - c0.Base.Summoned) + " sumVfxDelta=" + (c1.Base.SumVfx - c0.Base.SumVfx)
            + " expectedV23Delta=runs1,steps" + expSteps + ",hits" + expSummoned + ",declined0,drift0,heals0,healActual0,statHits0,traitHits0;lane=sumRows" + expTokens + ",sumRounds" + expTokens + ",summoned" + expSummoned + ",sumVfx0,mana/frame/legacyAll0;buffTuAll0"
            + " rngBeforeIdx=" + rngIdx0 + " rngAfterIdx=" + rngIdx1 + " rngSame=" + rngSame + " rowComposerLogs=" + rowComposerLogs + " summonFixedLogs=" + summonFixedLogs + " ta120DormantLogs=" + ta120DormantLogs + " dormantDamageLogs=" + dormantDamageLogs + " dormantBuffLogs=" + dormantBuffLogs + " dormantNotAppliedLogs=" + dormantNotAppliedLogs + " vfxOnlyLogs=" + vfxOnlyLogs + " finalFiredLogs=" + finalFiredLogs
            + " prepOk=" + prepOk + " playOk=" + playOk + " energyOk=" + energyOk + " handDiscardOk=" + handDiscardOk + " noTacticOnBoard=" + noTacticOnBoard + " rngSame=" + rngSame + " countOk=" + countOk + " tok0Ok=" + tok0Ok + " tok1Ok=" + tok1Ok + " distinct=" + distinct + " slotsOk=" + slotsOk + " summonedOk=" + summonedOk + " othersOk=" + othersOk + " v23DeltaOk=" + v23DeltaOk + " manaFrameLegacyZero=" + manaFrameLegacyZero + " summonDeltaOk=" + summonDeltaOk + " buffTuZero=" + buffTuZero + " laneDeltaOk=" + laneDeltaOk + " countersOk=" + countersOk + " atomTextOk=" + atomTextOk + " noLegacyLog=" + noLegacyLog + " afterPlayOk=" + afterPlayOk
            + " countersAfterPlay[" + S514F5AtomText(c1) + "] deltaAfterPlay[" + V23AtomDelta(c0.Base.V23, c1.Base.V23) + "] laneDeltaAfterPlay[" + S514F5LaneDeltaText(c0, c1) + "]"
            + " atomEventsAfterPlay=[" + atomCast + "]"
            + " NOTE=" + (isPath ? "S514_F5_PATHOFCOMMAND_hiddenRealHand_realSimulatePlay_idx-1_paid2_20to18_SummonFixed_singleTemplate_ASH5_x1_fresh_base_2_1_0_2_of_2_zeroRng_dormantDamage2to4_buffBt3Trait350Tv2_NOT_applied_v23runs1steps1hits1_sumRows1Rounds1Summoned1Vfx0" : "S514_F5_SKYBORNE_hiddenRealHand_realSimulatePlay_idx-1_paid1_20to19_twoTrigger0Abilities_SummonFixed_ASH5_x2_twoFreshDistinct_base_2_1_0_2_of_2_zeroRng_dormantDamageAndBuff_NOT_applied_v23runs1steps2hits2_sumRows2Rounds2Summoned2Vfx0"));
        L(fx + " atomCountersTextAfter=" + V23AtomText(V23AtomNow()));
        L(fx + " boardAfter:" + AtomBoardSnap(ctx));
        L(fx + " events:" + EventsSince(ctx, evPlay));
    }

    // ════════════════════════════════════════════════════════════════════════════════════════════════════
    //  ATOM_S514_F5_LEADBYEXAMPLE · Lead by Example（隐藏 cc118386…，runtime type=tactic cost2 targeted=1 Ephemeral，faction AstraMilitarum）
    //   truth（cards_engine.json + 台账 ability_rows_v50.tsv）：恰 1 ability trigger0，两行：
    //     ab0 lg0：ca30 buffOthers ta30 · buffEffect bt1 addStats healthChange=+2（melee/ranged/armour 0）· 全部 until*=0 ⇒ 永久；
    //     ab0 lg1：ca475 resetDuty ta30（同行 buffEffect bt1 health+2 为死载荷/休眠）。
    //   owner 协同：BuffOthers2 帧（Order5）整卡认领（cardTraits=[ephemeral] 惰性放行；TacticUtility Order100 帧卡级 cardTraits 非空明确拒收且更晚）→ 路径 A 用内核 AtomComposerDecodeRowList 解两行，
    //     ca30 行由内置 AddStats 换成 BuffOthers2.AddStats handler，ca475 行沿用已注册的 TacticUtility.ResetDuty handler；帧自有 Dispatch 逐行调用两个 handler（不碰 v23 九计数）。
    //   ca30 ExecuteRow：仅当 expiry=永久 → ScbApplyAddStats(ctx,target,row,fold:1,by)（+2 Health 同时抬当前与上限；无 TempBuff）；返回 1/成功。
    //   ca475 ExecuteRow：逐目标 RuleCore.AddResetDuty(ctx,t,Instant) → 入自动队列 BattleAction(87) → Pump 出队 ResolveResetDuty 无条件清 ActiveAbilityUsed（原版 +0x4c）；不清 DutyUsed/Exhausted/AttacksThisTurn/属性/TempBuff；返回 1 入队。
    //   盘面（全真卡，直接摆盘）：己方 slot3 = AM12 Flamer Trooper（AstraMilitarum，Duty 真单位：2/3/0/3-3；被点定目标）；己方 slot5 = SAU10 Triarch Praetorian（非点定友方旁观）；敌方 slot6 = SW5 Hunting Wolf（敌方旁观）；双方督军天然在场。
    //   明示预备（只置公开状态位，不真用主动技能以免额外伤害/随机）：AM12.ActiveAbilityUsed=true DutyUsed=true；SAU10.ActiveAbilityUsed=true DutyUsed=true；己方督军 ActiveAbilityUsed=true DutyUsed=true；SW5.ActiveAbilityUsed=true DutyUsed=true；敌方督军 ActiveAbilityUsed=true DutyUsed=true。
    //   期望（B560 POS_LIVE A natural AM47 同口径 + B558 POS_LIVE Spirit Leech 永久 health+2 读数 + 源码 ExecuteRow）：
    //     playCode=0；energy20→18（付2）；手牌1→0、弃牌+1、inDiscard、inHand=False、不落场；RNG 不变；
    //     被点定 AM12：Health 3/3→5/5（当前与上限各+2，永久无 TempBuff：TempBuffs 0→0）、Attack2/Ranged3/Armour0 不变；ActiveAbilityUsed true→false；DutyUsed 保持 true（原语只清 +0x4c）；仍存活；
    //     非点定 SAU10：V23Snap 逐字不变且 ActiveAbilityUsed/DutyUsed 仍 true；己方督军：V23Snap 逐字不变且 ActiveAbilityUsed/DutyUsed 仍 true；
    //     敌方 SW5、敌方督军：V23Snap 逐字不变且 ActiveAbilityUsed/DutyUsed 仍 true；敌方手/牌库/弃牌与本方牌库不变；不新增单位；
    //     v23 内置九计数全 Δ0（runs/steps/hits/declined/drift/heals/healActual/statHits/traitHits）；旧 V21/V20 全 Δ0；S513 mana/summon/frame 与 legacy Scb/Dh/Pilot 全 Δ0；
    //     BuffOthers2 七计数：runs+1 steps+2 hits+2 declined+0 drift+0 statHits+1 traitHits+0；
    //     TacticUtility 七计数：resetDutyHits+1（行 handler _tacticUtilityResetHits++），而帧级 runs/steps/hits/declined/drift/handBuffHits 全 Δ0（本卡由 BuffOthers2 帧 dispatch，TacticUtility Order100 帧未执行）；
    //     日志：原子引擎[BuffOthers2]·id（step0 含 addStats health+2 永久；step1 TacticUtility.ResetDuty ca475 resetDuty AddResetDuty 已受理 wasUsed=True）＋ final fired=2 计数[runs=1 steps=2 hits=2 ... statHits=1 traitHits=0]；另有 ResolveResetDuty 的「数值被刷新一次」事件（resetResolvedLogSeen）；noLegacyLog。
    // ════════════════════════════════════════════════════════════════════════════════════════════════════
    static IEnumerator RunS514F5LeadByExample(BattleDriver drv)
    {
        string fx = "ATOM_S514_F5_LEADBYEXAMPLE", cardId = S514F5IdLead;
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx == null || ctx.IsOver) { E(fx + ": battle over/null ctx before setup"); yield break; }
        var def = FindCard(cardId); var chDef = FindCard("AM12"); var otherDef = FindCard("SAU10"); var enDef = FindCard("SW5");
        if (def == null || chDef == null || otherDef == null || enDef == null) { E(fx + ": CardDatabase 缺真卡 " + cardId + "/AM12/SAU10/SW5 ⇒ 如实中止"); yield break; }
        RaiseEnergy(ctx, me);
        int cleared = V11ClearMinions(ctx);
        string removedIds; int removedHand = V18ClearOwnHand(ctx, me, out removedIds);
        var ps = ctx.Players[me]; var os = ctx.Players[foe];
        var wMy = ps.Warlord; var wFoe = os.Warlord;
        if (wMy == null || wFoe == null) { E(fx + "_NOT_HIT_SETUP: 缺督军"); yield break; }

        int sT = BoardSlots.SlotOf(BoardSlots.Left, 0);        // 3：被点定 Duty 单位
        int sOther = BoardSlots.SlotOf(BoardSlots.Right, 0);   // 5：非点定友方旁观
        int sEnemy = BoardSlots.SlotOf(BoardSlots.Right, 1);   // 6（敌方）：敌方旁观
        var chosen = V11InjectEnemyUnit(ctx, me, sT, chDef);
        var other = V11InjectEnemyUnit(ctx, me, sOther, otherDef);
        var enemy = V11InjectEnemyUnit(ctx, foe, sEnemy, enDef);
        if (chosen == null || other == null || enemy == null) { E(fx + "_NOT_HIT_SETUP: 见证注入失败 slots chosen=" + sT + " other=" + sOther + " enemy=" + sEnemy); yield break; }

        // 明示预备：只置公开状态位（真实由使用主动能力/职责置位；夹具不真用主动技能）。
        chosen.ActiveAbilityUsed = true; chosen.DutyUsed = true;
        other.ActiveAbilityUsed = true; other.DutyUsed = true;
        wMy.ActiveAbilityUsed = true; wMy.DutyUsed = true;
        enemy.ActiveAbilityUsed = true; enemy.DutyUsed = true;
        wFoe.ActiveAbilityUsed = true; wFoe.DutyUsed = true;

        int cAtk0 = chosen.Attack, cRng0 = chosen.RangedAttack, cArm0 = chosen.Armor, cHp0 = chosen.Health, cMhp0 = chosen.MaxHealth, cTmp0 = S513TmpN(chosen);
        bool prepOk = cleared >= 0 && wMy.IsAlive && wFoe.IsAlive && def.Cost == 2 && def.CardType == 20 && def.Targeted == 1 && def.SpellType == 0
            && chDef.CardType == 0 && chosen.IsAlive && !chosen.IsRemnant && chosen.OwnerSeat == me && cAtk0 == 2 && cRng0 == 3 && cArm0 == 0 && cHp0 == 3 && cMhp0 == 3 && cTmp0 == 0
            && chosen.ActiveAbilityUsed && chosen.DutyUsed && other.IsAlive && !other.IsRemnant && other.OwnerSeat == me && other.ActiveAbilityUsed && other.DutyUsed
            && enemy.IsAlive && !enemy.IsRemnant && enemy.OwnerSeat == foe && enemy.ActiveAbilityUsed && enemy.DutyUsed
            && wMy.ActiveAbilityUsed && wMy.DutyUsed && wFoe.ActiveAbilityUsed && wFoe.DutyUsed
            && ReferenceEquals(ps.Board[sT], chosen) && ReferenceEquals(ps.Board[sOther], other) && ReferenceEquals(os.Board[sEnemy], enemy);
        string wMy0 = V23Snap(wMy), wFoe0 = V23Snap(wFoe), chosen0 = V23Snap(chosen), other0 = V23Snap(other), enemy0 = V23Snap(enemy);

        var inst = AddToHand(ctx, me, def); int engineHandIdx = HandIndexOf(ctx, me, inst);
        int e0 = ps.Energy, h0 = ps.Hand.Count, d0 = ps.Discard.Count, deck0 = ps.Deck.Count;
        int foeHand0 = os.Hand.Count, foeDeck0 = os.Deck.Count, foeDiscard0 = os.Discard.Count;
        int rngIdx0 = ctx.RandomNumbersIndex, evPlay = ctx.Events.Count, ownUnitsBefore = V15UnitCount(ctx, me), foeUnitsBefore = V15UnitCount(ctx, foe);
        S514F5Atom c0 = S514F5AtomNow();
        L(fx + " def: id=" + def.Id + " name=" + def.Name + " cost=" + def.Cost + " type=" + (def.Type ?? "?") + " isUnit=" + def.IsUnit + " cardType=" + def.CardType + " spellType=" + def.SpellType + " targeted=" + def.Targeted + " hasTraitEphemeral=" + def.HasTrait("ephemeral") + " desc=" + (def.Desc ?? ""));
        L(fx + " planReadOnly: " + V23Plan(def));
        L(fx + " chosenDef: id=" + chDef.Id + " name=" + chDef.Name + " faction=" + (chDef.Faction ?? "?") + " cardType=" + chDef.CardType + " base=" + cAtk0 + "/" + cRng0 + "/" + cArm0 + "/" + cHp0 + " chosenHasDuty=" + chosen.Has("duty") + " desc=" + (chDef.Desc ?? ""));
        L(fx + " setup: clearedMinions=" + cleared + " clearedOwnHand=" + removedHand + " removedIds=(" + removedIds + ") chosenSlot=" + sT + " otherFriendlySlot=" + sOther + " enemySlot=" + sEnemy + " prepOk=" + prepOk + " energyBeforePlay=" + e0 + " handIndex=" + engineHandIdx + " handCount=" + h0 + " turn=" + ctx.Turn + " active=" + ctx.Active);
        L(fx + " fixturePrep: flagsSetTrue: chosen(AM12).ActiveAbilityUsed+DutyUsed; other(SAU10).ActiveAbilityUsed+DutyUsed; myWarlord.ActiveAbilityUsed+DutyUsed; enemy(SW5).ActiveAbilityUsed+DutyUsed; foeWarlord.ActiveAbilityUsed+DutyUsed (only public bool fields; no active ability was really used; no HP/damage/RNG side effects)");
        L(fx + " baselineSnaps: chosen[AM12 " + chosen0 + " flags used=" + (chosen.ActiveAbilityUsed ? 1 : 0) + " duty=" + (chosen.DutyUsed ? 1 : 0) + "] other[SAU10 " + other0 + "] enemy[SW5 " + enemy0 + "] myWarlord[" + wMy0 + "] foeWarlord[" + wFoe0 + "]");
        if (engineHandIdx < 0) { E(fx + "_NOT_HIT_NO_ENGINE_HAND_INDEX: AddToHand(" + cardId + ") 后 Hand.IndexOf(inst)<0"); yield break; }
        L(fx + " play: card=" + cardId + " handIdx=" + engineHandIdx + " energy=" + e0 + " targetSlot=" + sT + " chosenIsAM12=" + (chosen.Card != null && chosen.Card.Id == "AM12") + " countersBefore[" + S514F5AtomText(c0) + "]");
        int playCode = drv.SimulatePlay(engineHandIdx, sT);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        S514F5Atom c1 = S514F5AtomNow();

        int eAfter = ps.Energy, hAfter = ps.Hand.Count, dAfter = ps.Discard.Count, rngIdx1 = ctx.RandomNumbersIndex;
        bool inHand = Gof72UiInHand(ctx, me, inst), inDiscard = Gof72UiInDiscard(ctx, me, inst);
        int costPaid = e0 - eAfter;
        bool playOk = playCode == RuleCodes.OK;
        bool energyOk = costPaid == def.Cost && eAfter >= 0;
        bool handDiscardOk = h0 == 1 && hAfter == 0 && dAfter == d0 + 1 && !inHand && inDiscard;
        bool noUnitAdded = V15UnitCount(ctx, me) == ownUnitsBefore && V15UnitCount(ctx, foe) == foeUnitsBefore && FindOnBoard(ctx, me, cardId) == null;
        bool sideZonesOk = os.Hand.Count == foeHand0 && os.Deck.Count == foeDeck0 && os.Discard.Count == foeDiscard0 && ps.Deck.Count == deck0;

        int cAtk1 = chosen.Attack, cRng1 = chosen.RangedAttack, cArm1 = chosen.Armor, cHp1 = chosen.Health, cMhp1 = chosen.MaxHealth, cTmp1 = S513TmpN(chosen);
        bool chosenAliveOk = chosen.IsAlive && !chosen.IsRemnant;
        bool chosenStatsOk = chosenAliveOk && cAtk1 == cAtk0 && cRng1 == cRng0 && cArm1 == cArm0 && cHp1 == cHp0 + 2 && cMhp1 == cMhp0 + 2 && cTmp1 == cTmp0 && cTmp1 == 0;
        bool activeCleared = !chosen.ActiveAbilityUsed;
        bool dutyKept = chosen.DutyUsed;
        bool dutyOk = activeCleared && dutyKept;
        bool chosenTargetOk = ReferenceEquals(ps.Board[sT], chosen) && chosen.OwnerSeat == me && chosenStatsOk && dutyOk;

        string wMy1 = V23Snap(wMy), wFoe1 = V23Snap(wFoe), chosen1 = V23Snap(chosen), other1 = V23Snap(other), enemy1 = V23Snap(enemy);
        bool otherOk = S514F5SnapSame(other1, other0) && other.ActiveAbilityUsed && other.DutyUsed;
        bool myWarlordOk = S514F5SnapSame(wMy1, wMy0) && wMy.ActiveAbilityUsed && wMy.DutyUsed;
        bool enemyOk = S514F5SnapSame(enemy1, enemy0) && enemy.ActiveAbilityUsed && enemy.DutyUsed;
        bool foeWarlordOk = S514F5SnapSame(wFoe1, wFoe0) && wFoe.ActiveAbilityUsed && wFoe.DutyUsed;
        bool othersOk = otherOk && myWarlordOk && enemyOk && foeWarlordOk;
        bool rngSame = rngIdx1 == rngIdx0;

        bool v23DeltaOk = V23AtomDeltaOk(c0.Base.V23, c1.Base.V23, 0, 0, 0, 0, 0, 0, 0, 0);
        bool laneZeroOk = S514F5LaneAllZero(c0.Base, c1.Base);
        bool buffDeltaOk = (c1.BuffRuns - c0.BuffRuns) == 1 && (c1.BuffSteps - c0.BuffSteps) == 2 && (c1.BuffHits - c0.BuffHits) == 2 && (c1.BuffDeclined - c0.BuffDeclined) == 0 && (c1.BuffDrift - c0.BuffDrift) == 0 && (c1.BuffStatHits - c0.BuffStatHits) == 1 && (c1.BuffTraitHits - c0.BuffTraitHits) == 0;
        bool tuDeltaOk = c1.TuRuns == c0.TuRuns && c1.TuSteps == c0.TuSteps && c1.TuHits == c0.TuHits && c1.TuDeclined == c0.TuDeclined && c1.TuDrift == c0.TuDrift && (c1.TuResetHits - c0.TuResetHits) == 1 && c1.TuHandBuffHits == c0.TuHandBuffHits;
        bool countersOk = v23DeltaOk && laneZeroOk && buffDeltaOk && tuDeltaOk;

        string atomCast = AtomEngineEvents(ctx, evPlay);
        int buffOthersLogs = V13Occurrences(atomCast, "原子引擎[BuffOthers2]");
        int addStatsLogs = V13Occurrences(atomCast, "addStats");
        int healthPlus2Logs = V13Occurrences(atomCast, "health+2");
        int resetDutyLogs = V13Occurrences(atomCast, "ca475 resetDuty");
        int addResetLogs = V13Occurrences(atomCast, "AddResetDuty");
        int firedTwoLogs = V13Occurrences(atomCast, "fired=2");
        bool resetResolvedLogSeen = V18HasEventText(ctx, evPlay, "数值被刷新一次");
        bool atomTextOk = buffOthersLogs > 0 && addStatsLogs > 0 && healthPlus2Logs > 0 && resetDutyLogs > 0 && addResetLogs > 0 && firedTwoLogs > 0 && atomCast.IndexOf(cardId, StringComparison.Ordinal) >= 0;
        bool noLegacyLog = !V18HasEventText(ctx, evPlay, "战术卡：「");
        bool afterPlayOk = prepOk && playOk && energyOk && handDiscardOk && noUnitAdded && sideZonesOk && chosenTargetOk && othersOk && rngSame && countersOk && atomTextOk && noLegacyLog;

        L(fx + "_AFTER_PLAY_STATE chosen[AM12 " + chosen1 + " flags used=" + (chosen.ActiveAbilityUsed ? 1 : 0) + " duty=" + (chosen.DutyUsed ? 1 : 0) + "] other[SAU10 " + other1 + " flags used=" + (other.ActiveAbilityUsed ? 1 : 0) + " duty=" + (other.DutyUsed ? 1 : 0) + "] enemy[SW5 " + enemy1 + " flags used=" + (enemy.ActiveAbilityUsed ? 1 : 0) + " duty=" + (enemy.DutyUsed ? 1 : 0) + "] myWarlord[" + wMy1 + " flags used=" + (wMy.ActiveAbilityUsed ? 1 : 0) + " duty=" + (wMy.DutyUsed ? 1 : 0) + "] foeWarlord[" + wFoe1 + " flags used=" + (wFoe.ActiveAbilityUsed ? 1 : 0) + " duty=" + (wFoe.DutyUsed ? 1 : 0) + "]");
        L(fx + "_RESULT fixture=" + fx + " scenario=LEAD_BY_EXAMPLE_CROSS_OWNER_BUFFOTHERS2_ADDSTATS_HEALTH2_PERM_PLUS_TACTICUTILITY_RESETDUTY_TA30 card=" + cardId + " cardName=" + (def.Name ?? "?") + " cost=" + def.Cost + " targeted=" + def.Targeted + " directSimulatePlay=1 simSlot=" + sT + " chosenProvided=false"
            + " countersBefore[" + S514F5AtomText(c0) + "]"
            + " playCode=" + playCode + " energyBefore=" + e0 + " energyAfter=" + eAfter + " costPaid=" + costPaid + " handCountBefore=" + h0 + " handCountAfter=" + hAfter + " discardBefore=" + d0 + " discardAfter=" + dAfter + " inDiscard=" + inDiscard + " inHand=" + inHand + " tacticOnBoard=" + (FindOnBoard(ctx, me, cardId) != null) + " ownUnitsBefore=" + ownUnitsBefore + " ownUnitsAfter=" + V15UnitCount(ctx, me) + " foeUnitsBefore=" + foeUnitsBefore + " foeUnitsAfter=" + V15UnitCount(ctx, foe)
            + " chosenSlot=" + sT + " chosenCard=" + chDef.Id + " chosenOwnerSeat=" + chosen.OwnerSeat + " chosenIsAlive=" + chosen.IsAlive + " chosenAttackBefore=" + cAtk0 + " chosenAttackAfter=" + cAtk1 + " chosenRangedBefore=" + cRng0 + " chosenRangedAfter=" + cRng1 + " chosenArmourBefore=" + cArm0 + " chosenArmourAfter=" + cArm1 + " chosenHpBefore=" + cHp0 + "/" + cMhp0 + " chosenHpAfter=" + cHp1 + "/" + cMhp1 + " chosenTempBuffsBefore=" + cTmp0 + " chosenTempBuffsAfter=" + cTmp1
            + " chosenActiveAbilityUsedBefore=true chosenActiveAbilityUsedAfter=" + chosen.ActiveAbilityUsed + " chosenDutyUsedBefore=true chosenDutyUsedAfter=" + chosen.DutyUsed + " chosenExhaustedAfter=" + chosen.Exhausted
            + " otherFriendlySlot=" + sOther + " otherFriendlyCard=" + otherDef.Id + " otherFriendlyUntouched=" + otherOk + " otherFriendlyActiveAbilityUsedAfter=" + other.ActiveAbilityUsed + " otherFriendlyDutyUsedAfter=" + other.DutyUsed
            + " myWarlordUntouched=" + myWarlordOk + " myWarlordActiveAbilityUsedAfter=" + wMy.ActiveAbilityUsed + " myWarlordDutyUsedAfter=" + wMy.DutyUsed
            + " enemySlot=" + sEnemy + " enemyCard=" + enDef.Id + " enemyUntouched=" + enemyOk + " enemyActiveAbilityUsedAfter=" + enemy.ActiveAbilityUsed + " enemyDutyUsedAfter=" + enemy.DutyUsed + " foeWarlordUntouched=" + foeWarlordOk + " foeWarlordActiveAbilityUsedAfter=" + wFoe.ActiveAbilityUsed + " foeWarlordDutyUsedAfter=" + wFoe.DutyUsed
            + " othersOk=" + othersOk + " sideZonesOk=" + sideZonesOk + " rngBeforeIdx=" + rngIdx0 + " rngAfterIdx=" + rngIdx1 + " rngSame=" + rngSame
            + " v23RunsDelta=" + (c1.Base.V23.Runs - c0.Base.V23.Runs) + " v23StepsDelta=" + (c1.Base.V23.Steps - c0.Base.V23.Steps) + " v23HitsDelta=" + (c1.Base.V23.Hits - c0.Base.V23.Hits) + " v23DeclinedDelta=" + (c1.Base.V23.Declined - c0.Base.V23.Declined) + " v23DriftDelta=" + (c1.Base.V23.Drift - c0.Base.V23.Drift) + " v23HealsDelta=" + (c1.Base.V23.Heals - c0.Base.V23.Heals) + " v23HealActualDelta=" + (c1.Base.V23.HealActual - c0.Base.V23.HealActual) + " v23StatHitsDelta=" + (c1.Base.V23.StatHits - c0.Base.V23.StatHits) + " v23TraitHitsDelta=" + (c1.Base.V23.TraitHits - c0.Base.V23.TraitHits)
            + " bufRunsDelta=" + (c1.BuffRuns - c0.BuffRuns) + " bufStepsDelta=" + (c1.BuffSteps - c0.BuffSteps) + " bufHitsDelta=" + (c1.BuffHits - c0.BuffHits) + " bufDeclinedDelta=" + (c1.BuffDeclined - c0.BuffDeclined) + " bufDriftDelta=" + (c1.BuffDrift - c0.BuffDrift) + " bufStatHitsDelta=" + (c1.BuffStatHits - c0.BuffStatHits) + " bufTraitHitsDelta=" + (c1.BuffTraitHits - c0.BuffTraitHits)
            + " tuRunsDelta=" + (c1.TuRuns - c0.TuRuns) + " tuStepsDelta=" + (c1.TuSteps - c0.TuSteps) + " tuHitsDelta=" + (c1.TuHits - c0.TuHits) + " tuDeclinedDelta=" + (c1.TuDeclined - c0.TuDeclined) + " tuDriftDelta=" + (c1.TuDrift - c0.TuDrift) + " tuResetHitsDelta=" + (c1.TuResetHits - c0.TuResetHits) + " tuHandBuffHitsDelta=" + (c1.TuHandBuffHits - c0.TuHandBuffHits)
            + " expectedBuffDelta=runs1,steps2,hits2,declined0,drift0,statHits1,traitHits0;expectedTuDelta=resetHits1,allOtherTuFrameCounters0;expectedV23Delta=all0;expectedS513LaneDelta=all0"
            + " buffOthersLogs=" + buffOthersLogs + " addStatsLogs=" + addStatsLogs + " healthPlus2Logs=" + healthPlus2Logs + " resetDutyLogs=" + resetDutyLogs + " addResetLogs=" + addResetLogs + " firedTwoLogs=" + firedTwoLogs + " resetResolvedLogSeen=" + resetResolvedLogSeen
            + " prepOk=" + prepOk + " playOk=" + playOk + " energyOk=" + energyOk + " handDiscardOk=" + handDiscardOk + " noUnitAdded=" + noUnitAdded + " sideZonesOk=" + sideZonesOk + " chosenAliveOk=" + chosenAliveOk + " chosenStatsOk=" + chosenStatsOk + " activeCleared=" + activeCleared + " dutyKept=" + dutyKept + " dutyOk=" + dutyOk + " chosenTargetOk=" + chosenTargetOk + " otherOk=" + otherOk + " myWarlordOk=" + myWarlordOk + " enemyOk=" + enemyOk + " foeWarlordOk=" + foeWarlordOk + " othersOk=" + othersOk + " rngSame=" + rngSame
            + " v23DeltaOk=" + v23DeltaOk + " laneZeroOk=" + laneZeroOk + " buffDeltaOk=" + buffDeltaOk + " tuDeltaOk=" + tuDeltaOk + " countersOk=" + countersOk + " atomTextOk=" + atomTextOk + " noLegacyLog=" + noLegacyLog + " afterPlayOk=" + afterPlayOk
            + " countersAfterPlay[" + S514F5AtomText(c1) + "] deltaAfterPlay[" + V23AtomDelta(c0.Base.V23, c1.Base.V23) + "] laneDeltaAfterPlay[" + S514F5LaneDeltaText(c0, c1) + "]"
            + " atomEventsAfterPlay=[" + atomCast + "]"
            + " NOTE=S514_F5_LEADBYEXAMPLE_hiddenRealHand_realSimulatePlay_targetSlot3_paid2_20to18_BuffOthers2FrameOwnsWholeCard_AddStatsHealthPlus2PermOnChosenDutyUnit_3of3to5of5_noTempBuff_plus_TacticUtilityResetDutyHandlerClearsActiveAbilityUsedOnly_DutyUsedStaysTrue_othersEnemyUntouched_v23NineDelta0_BuffCountersRuns1Steps2Hits2StatHits1_TuResetHits1_TuFrameCounters0_zeroRng");
        L(fx + " atomCountersTextAfter=" + V23AtomText(V23AtomNow()));
        L(fx + " boardAfter:" + AtomBoardSnap(ctx));
        L(fx + " events:" + EventsSince(ctx, evPlay));
    }
}
