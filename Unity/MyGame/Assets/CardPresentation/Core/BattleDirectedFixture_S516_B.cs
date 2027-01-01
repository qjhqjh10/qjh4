// 会话516 · 线 l2b：s514 新落账 5 卡 + GOF53/SOR61 限次减费 R1/R1b 回原价 · Player L2 定向夹具（仅测试）
// ════════════════════════════════════════════════════════════════════════════════════════════════════════════
// 状态：只写夹具源码；本线未编译、未实跑（Unity / Player / 游戏 / ownerprobe / typecheck 均未运行）。以下「期望」来自
//       主仓产品源码 + 运行期 cards_engine.json + Editor L1 断言（B561/B562/B565）+ s514/s515 真 Player 既有日志，不是本次实跑结果。
// 范围：只新增本 partial 文件（public static partial class BattleDirectedFixture）；不改主文件/主 switch/产品/truth/台账/旧断言/工具/RNG；
//       不手写 .meta；不直调任何 TryExecute*ForTest / 内部执行体当 L2 证据；只读 UnitState 公开面板/关键词、ctx 公开规则状态、
//       ctx.Events 原文（AtomEngineEvents）、RuleCore.*ForTest 只读计数。仅定向 L2，不是批验收/核销。
//
// ── 七景（全部真手牌 · 真 BattleDriver.SimulatePlay → LocalAct → RuleCore.PlayCard → 真扣费/离手/入弃牌/正文/结算泵 → RefreshAll）──
//   任务 A · s514 新落账 5 卡（s515 收尾按 Editor L1 落账；无本卡 Player L2）：
//     ATOM_S516_B_SAU56                 Methodical Destruction（SAU56 可见普通战术 7费 targeted=1）
//        产品 Core/StructuredAbility_AtomComposer_TacticAtomMix.cs（帧 trigger0_tactic_atom_mix Order=120；runs/steps/hits/declined/drift 独立计数）
//        truth：logic[0] ca110 destroy ta30（点定一名敌方单位 → LineA.Destroy → 唯一原语 CtlDestroyOne，deathType=Tactic(30)，不经 Hurt）
//               logic[1] ca10 doDamage ta110 enemyUnits=1 includeHero/Minions/Remnants=1，min2 max3 type5 vo90（每目标独立掷 [2,3] → 唯一原语 Hurt）
//        入口：drv.SimulatePlay(idx, 敌方锚点槽6)。期望：energy 20→13（付7）；锚点 BL2 被摧毁（非伤害）；相邻两格 ASH68 各 −1 次随机 2..3 伤害（存活）；
//              远处 SW5 / 己方 SW5 / 双方督军不动；RNG 游标 +2；mix runs+1 steps+2 hits+3(摧毁1+伤害2) declined0 drift0；
//              D2 rolls+2（TacticDamageBulk 自身 runs/steps/hits/declined/drift 不增）；Destroy rows+1 calls+1 destroyed+1 lastDeathType30；
//              内核 v23 九计数 / 旧 v21/v20/_atomKit / 旧 lane / 其它帧（Recall/CostChange/DrawExpanded/Utility）全 Δ0；日志 step0(Destroy) 先于 step1(Damage)。
//     ATOM_S516_B_GOF99                 Skrag Every Stash!（GOF99 可见普通战术 3费 targeted=0）
//        同帧 TacticAtomMix。truth：logic[0] ca10 固定 Normal 1 点 vo0 type0，ta10 enemyUnits=1 includeHero/Minions/Remnants=1；
//                                  logic[1] ca30 buffOthers buffType4 removeTrait trait70 stealth，ta10 enemyUnits=1 includeHero/Minions/Remnants=1 traitsFilter=70。
//        入口：drv.SimulatePlay(idx, -1)。摆盘（全真卡）：敌督军 wFoe 明示 AddKeyword("stealth",1)；敌 TL13(天然 Stealth,5/5) 存活者；敌 TAU10(天然 Stealth,1/1) 将被 1 伤打死；
//              敌 SW5(残骸 IsRemnant=true + 明示 AddKeyword("stealth",1),2/2)；敌 ASH68(天然无 Stealth,8/8)；己方 TL13(天然 Stealth,5/5) 旁观。
//        期望：energy 20→17（付3）；行0 先对 5 个敌方目标（敌督军+4 随从）各 Hurt 1（warlord hp0−1、TL13 5→4、TAU10 死、残骸 SW5 2→1、ASH68 8→7）；
//              行1 只摘「仍带 stealth 的敌方」：敌督军/TL13 整条移除并写 HasRemovedTrait；已死的 TAU10 跳过（不计命中、不写已移除簿记）；残骸 SW5 跳过（仍带 stealth）；
//              无 stealth 的 ASH68 不进目标表；己方 TL13 血量/stealth 不动；RNG Δ0；
//              mix runs+1 steps+2 hits+7(伤害5+摘除2) declined0 drift0；D2 rolls Δ0、runs/steps/hits/declined/drift Δ0；Destroy 全字段不变；
//              内核 v23 九计数 / 旧 lane / 其它帧全 Δ0；日志 step0(Damage) 先于 step1(RemoveTrait)，remove 逐目标「整条移除（不论层数）」×2 /「目标已死/已离场，跳过（不计命中）」×1 /「是残骸」×1。
//     ATOM_S516_B_ASH36                 Fire and Fade（ASH36 可见普通战术 1费 targeted=1）
//     ATOM_S516_B_MASTER_OF_MANOEUVRE   Master of Manoeuvre（隐藏 7c45a641ec845994097d185af58715f6，1费 targeted=1，Ephemeral）
//        产品 Core/StructuredAbility_AtomComposer_TacticCostChange.cs（帧 trigger0_tactic_costchange_bulk Order=-20；runs/steps/hits/declined/drift/cardsPinned 独立计数）
//              + 既有 LineA.Recall（ca140 ta30_chosen → 唯一原语 DoReturn 回属主手牌，沿用同一 CardInstance）。
//        truth：logic[0] ca140 recallToOwnerHand ta30；logic[1] ca30 buffOthers buffType2 changeCost／ASH36 −2、7c45 −4，ta30（同行前序 ca140 回手后的同一实体；永久）。
//        入口：drv.SimulatePlay(idx, 己方目标槽3)。摆盘：己方槽3 真 ASH81(载具,印4) 作目标（直接摆盘）；手牌另有同名另一份 ASH81#other(4)、ASH62(步兵4)、AM47(战术3)、被测牌。
//        期望（两卡同形，差额只在 −2→现价2 / −4→夹0）：energy 20→19（付1）；打出的战术离手（ASH36 非 ephemeral：入弃牌 d0+1；隐藏 ephemeral 只闸离手，弃牌去向只读诊断不断言）；
//              目标回手 = 同一 CardInstance（ReferenceEquals 同一实例进己方手牌；原单位离场、己方单位数 −1）；回手那张现价 ASH36 4→2 / 7c45 4→0（夹 0），印价仍 4；
//              同手同名另一份 ASH81 仍 4、ASH62 仍 4、AM47 仍 3；ctx.CostMods 恰一条钉在该实例（Tag=B03结构化费用 StructuredCostBuffTag、Delta −2/−4、ExpireTurn −1 永久、Once=false）；
//              不登记 HandEffectRecords（数不变）；RNG Δ0；costchange runs+1 steps+2 hits+2(Recall moved1 + Cost pinned1) declined0 drift0 cardsPinned+1；
//              LineA.Recall rows+1 targets+1 handLanded+1（overflow/deckRandom/deckTop/deckRolls/skipped 全 Δ0）；其它帧/内核 v23 九计数/旧 lane 全 Δ0。
//        兄弟边界（同一自然局继续）：把回手的那一张再经 drv.SimulatePlay(idx, 原槽) 真打出 —— ASH36 按折后价真扣 2（19→17）；隐藏件夹 0 真扣 0（19→19）；
//              该实例落场成为己方单位；其按份 CostMod 被既有出牌清点摘除（该实例 pin 数 1→0，棋盘实例现价恢复印价 4）；其它手牌仍 4/4/3、无 pin；该阶段各帧计数冻结。
//     ATOM_S516_B_UM62                  Battlefield Supremacy（UM62 可见普通战术 4费 targeted=0，maxTargets=1）
//        产品 TacticCostChange（同上帧，本卡两行都由它调度：行0 本族 handler；行1 既有 LineA.DrawExpanded）。
//        truth：logic[0] ca30 buffOthers buffType2 changeCost −1，ta51 inHandAndDeck friendlyUnits=1 includeMinions=1 keywordFilter=10(Vehicle)；logic[1] ca0 drawCard pa10 ta65 inDeckFiltered friendlyUnits=1 includeMinions=1 keywordFilter=10 maxTargets=1。
//        入口：drv.SimulatePlay(idx, -1)。摆盘（明示预备）：
//          · 己方手牌真实例 [ASH81#A(载具4), ASH81#B(载具4), ASH62(步兵4), AM47(战术3), UM62(被测4)]；敌方手牌追加真 ASH81(Vehicle) 作「只改己方」对照。
//          · 己方牌库按 S514_F3 AM47 同口径清空后放 3 张真实例（牌库顶=列表末尾）：[底 deckVeh=ASH81#D(载具4), deckInf=ASH62(步兵4), 顶 deckTac=AM47(战术3)] —— 唯一载具在底，顶部两张非载具；
//            定向抽必须跳过顶部战术/步兵抽到牌库唯一载具 #D（若退化成普通抽顶会抽到战术 ⇒ 读数立即失败）。敌方牌库/弃牌/手牌数捕获后不动。
//        期望：energy 20→16（付4）；手牌 5→5（UM62 离手入弃牌 +1，牌库载具 #D 入手 +1，同一实例）；出牌后 己方 ASH81#A 4→3、#B 4→3；步兵 ASH62 4→4、战术 AM47 3→3；牌库底载具 #D 4→3 并被定向抽到仍同一实例、手中仍 3；
//              牌库剩 [deckInf, deckTac] 原引用顺序不变，费用仍 4/3；印价 ASH81 仍 4、ASH62 4、AM47 3；敌方手牌 ASH81 仍 4/在敌方手且无 pin/无 HandEffects；
//              ctx.CostMods 恰三条 Tag=B03结构化费用、Delta −1、ExpireTurn −1：分别钉 #A/#B/#D；步兵/战术/UM62/敌方均无 pin；HandEffectRecords 不变（ca30 不登记）；RNG Δ0；
//              costchange runs+1 steps+2 hits+4(钉费3 + 定向抽1) declined0 drift0 cardsPinned+3；DrawExpanded rows+1 tutorDraws+1 topDraws+0；Recall/Mix/D2/Destroy/Utility 全 Δ0；内核 v23 九计数/旧 lane 全 Δ0；日志 step0(Cost) 先于 step1(DrawExpanded 候选1选中1随机裁剪0)。
//        兄弟边界（同一自然局继续）：把刚抽到、仍带 −1 pin 的 #D 真打出（drv.SimulatePlay(idx, 槽0)）—— 折后真扣 3（16→13）；#D 落场为同一实例；
//              其按份记录被既有 Tag 清点摘除（#D pin 1→0，棋盘实例现价恢复 4）；手牌 #A/#B 仍各 3 且各留一条 pin；ASH62 4 / AM47 3 / 敌方 4 / 牌库两张 4、3 均不变；无新 RNG；该阶段各帧计数冻结。
//
//   任务 B · GOF53 / SOR61 限次减费第二只回原价（s515 handbufffix R1/R1b 的 Player 证据；扩写 S514_F3 的 GOF53/SOR61 当刻折价景，不改旧文件/旧断言）
//     ATOM_S516_B_GOF53_LIMITED  Extractor Rig（GOF53 可见防御 cardType20 spellType210 cost0 targeted=0）：ca50 buffHand buffType2 costChange −2 永久，pa=0，limitedUses/numberOfUses=1/1，keywordFilter=10 Vehicle，ta50。
//     ATOM_S516_B_SOR61_LIMITED  Guidance of the Saints（SOR61 同形）：keywordFilter=5 Infantry。
//        产品：Core/StructuredAbility_AtomComposer_TacticUtilityBulk.cs（TacticUtility.HandBuffCost → 既有唯一原语 RunHandBuffRowOfEnchantment B115_W20）
//              + s515 Core/RuleCorePartial_B115W20.cs R1（限次记录钉出的 CostMod.Tag=B115手牌费用#<RecordId>；次数耗尽 RemoveHandEffectFromHand 撤该 rid 名下全部 tagged CostMod）
//              + R1b（手牌 ta 筛选按被评牌与施放者同/异侧读 friendlyUnits/enemyUnits：GOF53/SOR61 friendlyUnits=1 enemyUnits=0 ⇒ 只折施放者己方合格手牌；敌方手牌登记死记录但不命中任何牌）。
//        入口/摆盘（明示预备）：EnsureMyTurn → RaiseEnergy(20/20) → V11ClearMinions → V18ClearOwnHand(me) → AddToHand 真实例：
//          GOF53：己方 [ASH81#A(Vehicle 印4), ASH65#B(Vehicle 印3), ASH62(Infantry 印4), AM47(tactic 印3), GOF53(被测 0)]；敌方手牌追加真 ASH81(Vehicle 印4，合格对照)。
//          SOR61：己方 [ASH62#A(Infantry 印4), AM12#B(Infantry 印3), ASH81(载具 印4), AM47(tactic 印3), SOR61(被测 0)]；敌方手牌追加真 ASH62(Infantry 印4，合格对照；s514 s515 旧景只放敌方载具，本景补真正合格对照)。
//        阶段① 自然打出防御牌 drv.SimulatePlay(idx,-1)：energy 20→20（付0）；手牌 5→4、被测牌入弃牌；#A 4→2、#B 3→1（GOF53#A=ASH81#B=ASH65；SOR61#A=ASH62#B=AM12）；己方非目标（步兵/载具与战术）原价；敌方合格对照原价且仍在敌方手、无 HandEffects、无 pin；
//          HandEffectRecords 恰新增 1 条（Op=null，Spec bt2 / costChange −2 / limitedUses=1 / numberOfUses=1；Uses Limited Left=1 Max=1；CasterSide=me；Expire Never / ExpireTurn 0）；#A/#B 各 HandEffects 恰 1 条且为同一记录对象；
//          ctx.CostMods 的 B115手牌费用# 前缀条数 +2：Tag="B115手牌费用#"+rid、Delta −2、ExpireTurn −1、Player=HandOf=me、Key="*"、Once=false，分别钉 #A/#B；敌方实例 pin=0；
//          utility runs+1 steps+1 hits+2(只数己方合格) declined0 drift0 resetDutyHits+0 handBuffHits+2；DrawExpanded/Mix/D2/Destroy/Recall/CostChange 全 Δ0；内核 v23 九计数/旧 lane Δ0；RNG Δ0。
//        阶段② 打出第一只吃折价的部队 #A（drv.SimulatePlay(idx,#A槽0)）：真扣折后 2（energy 20→18）；#A 落场同实例；次数盒 1→0、记录被既有 RemoveHandEffectFromHand 摘除：HandEffectRecords 回到基线、B115 tagged CostMod 总数回到基线（+2→0）；
//          第二只 #B 显示价立刻回印价 3（旧 bug 为仍 1）；#B HandEffects=0、pin=0；刚落场的 #A 棋盘实例现价恢复印价 4、HandEffects=0、pin=0；己方非目标仍原价；敌方对照仍原价、无条目无 pin；RNG Δ0；各帧计数冻结（Utility 等与阶段①后逐项相等）。
//        阶段③ 新抽到的合格牌不再折价：清空己方牌库放入 1 张真实例（GOF53=ASH81 新实例；SOR61=ASH62 新实例）→ RuleCore.Draw(ctx, me) + Pump（正常抽牌原语；真实 Draw 事件）→ 该新牌进手；其现价=印价 4（不是 2）、HandEffects=0、pin=0、B115 tagged 总数仍基线、记录数仍基线；#B 仍 3。
//        阶段④ 再打第二只 #B（drv.SimulatePlay(idx,#B槽1)）：真按原价扣 3（energy 18→15；旧 bug 此处实扣 1）；#B 落场同实例、棋盘实例现价恢复 3；记录/pinned 清点仍基线；新抽牌仍 4 无条目无 pin；非目标原价；敌方对照全程（①②③④四拍）原价 4、仍在敌方手、无 HandEffects、pin=0、敌方手/牌库/弃牌数不变；阶段②③④各帧计数冻结；最终 energy=20−0−2−3=15。
//        （阶段①②③④为同一局顺序自然动作；s515 Player L2 只跑到阶段①当刻折价，本夹具补②④限次耗尽回原价与③新进手。）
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
    /// <summary>会话516 l2b 全部 case 标签（主对话照抄进 RunIfRequested 主 switch；本文件不改主 switch）。</summary>
    public static readonly string[] S516BCases = new string[]
    {
        "ATOM_S516_B_SAU56",
        "ATOM_S516_B_GOF99",
        "ATOM_S516_B_ASH36",
        "ATOM_S516_B_MASTER_OF_MANOEUVRE",
        "ATOM_S516_B_UM62",
        "ATOM_S516_B_GOF53_LIMITED",
        "ATOM_S516_B_SOR61_LIMITED",
    };

    // truth / 运行时真卡 id（隐藏件用全文 32 位 id）。
    const string S516BSau56Id = "SAU56";
    const string S516BGof99Id = "GOF99";
    const string S516BAsh36Id = "ASH36";
    const string S516BMasterId = "7c45a641ec845994097d185af58715f6";
    const string S516BUm62Id = "UM62";

    // ── 只读计数聚合：既有 S513AtomNow（内置 v23 九计数 + v21/v20/旧 _atomKit + mana/summon/frame/旧 owner Scb·Dh·Pilot）
    //    ＋ 会话514/515 各新帧自有只读计数（全部 RuleCore.*ForTest；不写任何状态）──────────────────────────────────────
    sealed class S516BAtom
    {
        public S513Atom Base;
        public int MixRuns, MixSteps, MixHits, MixDeclined, MixDrift;                                   // TacticAtomMix（trigger0_tactic_atom_mix）
        public int D2Runs, D2Steps, D2Hits, D2Declined, D2Drift, D2Rolls;                               // TacticDamageBulk handler 自身计数（仅 rolls 由 ExecuteRow 递增）
        public int DsRows, DsCalls, DsDestroyed, DsDead, DsInvuln, DsRemnant, DsOther, DsLastDt, DsLastDec, DsLastTrig, DsLastSrc;   // LineA.Destroy 自身计数
        public int RcRows, RcTargets, RcLanded, RcOverflow, RcDeckRandom, RcDeckTop, RcDeckRolls, RcSkipped;                          // LineA.Recall 自身计数
        public int CcRuns, CcSteps, CcHits, CcDeclined, CcDrift, CcPinned;                              // TacticCostChange（trigger0_tactic_costchange_bulk）
        public int DrRows, DrTop, DrTutor;                                                              // LineA.DrawExpanded 自身计数
        public int UtRuns, UtSteps, UtHits, UtDeclined, UtDrift, UtReset, UtHandBuff;                   // TacticUtility（trigger0_tactic_utility_bulk）
    }

    static S516BAtom S516BAtomNow()
    {
        return new S516BAtom
        {
            Base = S513AtomNow(),
            MixRuns = RuleCore.StructuredTacticAtomMixRunsForTest, MixSteps = RuleCore.StructuredTacticAtomMixStepsForTest, MixHits = RuleCore.StructuredTacticAtomMixHitsForTest,
            MixDeclined = RuleCore.StructuredTacticAtomMixDeclinedForTest, MixDrift = RuleCore.StructuredTacticAtomMixDriftRejectsForTest,
            D2Runs = RuleCore.StructuredTacticDamageBulkRunsForTest, D2Steps = RuleCore.StructuredTacticDamageBulkStepsForTest, D2Hits = RuleCore.StructuredTacticDamageBulkHitsForTest,
            D2Declined = RuleCore.StructuredTacticDamageBulkDeclinedForTest, D2Drift = RuleCore.StructuredTacticDamageBulkDriftRejectsForTest, D2Rolls = RuleCore.StructuredTacticDamageBulkRollsForTest,
            DsRows = RuleCore.StructuredAtomDestroyRowsForTest, DsCalls = RuleCore.StructuredAtomDestroyCallsForTest, DsDestroyed = RuleCore.StructuredAtomDestroyedForTest,
            DsDead = RuleCore.StructuredAtomDestroySkippedDeadForTest, DsInvuln = RuleCore.StructuredAtomDestroySkippedInvulnerableForTest, DsRemnant = RuleCore.StructuredAtomDestroyedRemnantForTest,
            DsOther = RuleCore.StructuredAtomDestroySkippedOtherForTest, DsLastDt = RuleCore.StructuredAtomDestroyLastDeathTypeForTest, DsLastDec = RuleCore.StructuredAtomDestroyLastDeathDecidableForTest,
            DsLastTrig = RuleCore.StructuredAtomDestroyLastTriggerForTest, DsLastSrc = RuleCore.StructuredAtomDestroyLastActingSourceForTest,
            RcRows = RuleCore.StructuredAtomRowComposerRecallRowsForTest, RcTargets = RuleCore.StructuredAtomRowComposerRecallTargetsForTest, RcLanded = RuleCore.StructuredAtomRowComposerRecallHandLandedForTest,
            RcOverflow = RuleCore.StructuredAtomRowComposerRecallHandOverflowForTest, RcDeckRandom = RuleCore.StructuredAtomRowComposerRecallDeckRandomForTest, RcDeckTop = RuleCore.StructuredAtomRowComposerRecallDeckTopForTest,
            RcDeckRolls = RuleCore.StructuredAtomRowComposerRecallDeckRollsForTest, RcSkipped = RuleCore.StructuredAtomRowComposerRecallSkippedForTest,
            CcRuns = RuleCore.StructuredTacticCostChangeRunsForTest, CcSteps = RuleCore.StructuredTacticCostChangeStepsForTest, CcHits = RuleCore.StructuredTacticCostChangeHitsForTest,
            CcDeclined = RuleCore.StructuredTacticCostChangeDeclinedForTest, CcDrift = RuleCore.StructuredTacticCostChangeDriftRejectsForTest, CcPinned = RuleCore.StructuredTacticCostChangeCardsPinnedForTest,
            DrRows = RuleCore.StructuredAtomRowComposerDrawExpandedRowsForTest, DrTop = RuleCore.StructuredAtomRowComposerDrawExpandedTopDrawsForTest, DrTutor = RuleCore.StructuredAtomRowComposerDrawExpandedTutorDrawsForTest,
            UtRuns = RuleCore.StructuredTacticUtilityRunsForTest, UtSteps = RuleCore.StructuredTacticUtilityStepsForTest, UtHits = RuleCore.StructuredTacticUtilityHitsForTest,
            UtDeclined = RuleCore.StructuredTacticUtilityDeclinedForTest, UtDrift = RuleCore.StructuredTacticUtilityDriftRejectsForTest, UtReset = RuleCore.StructuredTacticUtilityResetHitsForTest, UtHandBuff = RuleCore.StructuredTacticUtilityHandBuffHitsForTest,
        };
    }

    /// <summary>扁平 k=v 文本（无方括号，供 countersBefore[..] / countersAfterCast[..] 安全内嵌）。</summary>
    static string S516BAtomText(S516BAtom c)
    {
        if (c == null) return "null";
        return S513AtomText(c.Base)
             + " || mixRuns=" + c.MixRuns + " mixSteps=" + c.MixSteps + " mixHits=" + c.MixHits + " mixDeclined=" + c.MixDeclined + " mixDrift=" + c.MixDrift
             + " d2Runs=" + c.D2Runs + " d2Steps=" + c.D2Steps + " d2Hits=" + c.D2Hits + " d2Declined=" + c.D2Declined + " d2Drift=" + c.D2Drift + " d2Rolls=" + c.D2Rolls
             + " destroyRows=" + c.DsRows + " destroyCalls=" + c.DsCalls + " destroyed=" + c.DsDestroyed + " destroySkippedDead=" + c.DsDead + " destroySkippedInvuln=" + c.DsInvuln
             + " destroyedRemnant=" + c.DsRemnant + " destroySkippedOther=" + c.DsOther + " destroyLastDeathType=" + c.DsLastDt + " destroyLastDecidable=" + c.DsLastDec + " destroyLastTrigger=" + c.DsLastTrig + " destroyLastActingSource=" + c.DsLastSrc
             + " recallRows=" + c.RcRows + " recallTargets=" + c.RcTargets + " recallHandLanded=" + c.RcLanded + " recallHandOverflow=" + c.RcOverflow + " recallDeckRandom=" + c.RcDeckRandom + " recallDeckTop=" + c.RcDeckTop + " recallDeckRolls=" + c.RcDeckRolls + " recallSkipped=" + c.RcSkipped
             + " costChangeRuns=" + c.CcRuns + " costChangeSteps=" + c.CcSteps + " costChangeHits=" + c.CcHits + " costChangeDeclined=" + c.CcDeclined + " costChangeDrift=" + c.CcDrift + " costChangeCardsPinned=" + c.CcPinned
             + " drawExpandedRows=" + c.DrRows + " drawExpandedTopDraws=" + c.DrTop + " drawExpandedTutorDraws=" + c.DrTutor
             + " utilityRuns=" + c.UtRuns + " utilitySteps=" + c.UtSteps + " utilityHits=" + c.UtHits + " utilityDeclined=" + c.UtDeclined + " utilityDrift=" + c.UtDrift + " utilityResetDutyHits=" + c.UtReset + " utilityHandBuffHits=" + c.UtHandBuff;
    }

    /// <summary>各新帧计数逐项差值（诊断用，带正负号）。</summary>
    static string S516BAtomDeltaText(S516BAtom b, S516BAtom a)
    {
        if (b == null || a == null) return "null";
        return "mixRuns" + Gof72UiSigned(a.MixRuns - b.MixRuns) + " mixSteps" + Gof72UiSigned(a.MixSteps - b.MixSteps) + " mixHits" + Gof72UiSigned(a.MixHits - b.MixHits) + " mixDeclined" + Gof72UiSigned(a.MixDeclined - b.MixDeclined) + " mixDrift" + Gof72UiSigned(a.MixDrift - b.MixDrift)
             + " d2Runs" + Gof72UiSigned(a.D2Runs - b.D2Runs) + " d2Steps" + Gof72UiSigned(a.D2Steps - b.D2Steps) + " d2Hits" + Gof72UiSigned(a.D2Hits - b.D2Hits) + " d2Declined" + Gof72UiSigned(a.D2Declined - b.D2Declined) + " d2Drift" + Gof72UiSigned(a.D2Drift - b.D2Drift) + " d2Rolls" + Gof72UiSigned(a.D2Rolls - b.D2Rolls)
             + " destroyRows" + Gof72UiSigned(a.DsRows - b.DsRows) + " destroyCalls" + Gof72UiSigned(a.DsCalls - b.DsCalls) + " destroyed" + Gof72UiSigned(a.DsDestroyed - b.DsDestroyed) + " destroySkippedDead" + Gof72UiSigned(a.DsDead - b.DsDead) + " destroySkippedInvuln" + Gof72UiSigned(a.DsInvuln - b.DsInvuln) + " destroyedRemnant" + Gof72UiSigned(a.DsRemnant - b.DsRemnant) + " destroySkippedOther" + Gof72UiSigned(a.DsOther - b.DsOther)
             + " recallRows" + Gof72UiSigned(a.RcRows - b.RcRows) + " recallTargets" + Gof72UiSigned(a.RcTargets - b.RcTargets) + " recallHandLanded" + Gof72UiSigned(a.RcLanded - b.RcLanded) + " recallHandOverflow" + Gof72UiSigned(a.RcOverflow - b.RcOverflow) + " recallDeckRandom" + Gof72UiSigned(a.RcDeckRandom - b.RcDeckRandom) + " recallDeckTop" + Gof72UiSigned(a.RcDeckTop - b.RcDeckTop) + " recallDeckRolls" + Gof72UiSigned(a.RcDeckRolls - b.RcDeckRolls) + " recallSkipped" + Gof72UiSigned(a.RcSkipped - b.RcSkipped)
             + " costChangeRuns" + Gof72UiSigned(a.CcRuns - b.CcRuns) + " costChangeSteps" + Gof72UiSigned(a.CcSteps - b.CcSteps) + " costChangeHits" + Gof72UiSigned(a.CcHits - b.CcHits) + " costChangeDeclined" + Gof72UiSigned(a.CcDeclined - b.CcDeclined) + " costChangeDrift" + Gof72UiSigned(a.CcDrift - b.CcDrift) + " costChangeCardsPinned" + Gof72UiSigned(a.CcPinned - b.CcPinned)
             + " drawExpandedRows" + Gof72UiSigned(a.DrRows - b.DrRows) + " drawExpandedTopDraws" + Gof72UiSigned(a.DrTop - b.DrTop) + " drawExpandedTutorDraws" + Gof72UiSigned(a.DrTutor - b.DrTutor)
             + " utilityRuns" + Gof72UiSigned(a.UtRuns - b.UtRuns) + " utilitySteps" + Gof72UiSigned(a.UtSteps - b.UtSteps) + " utilityHits" + Gof72UiSigned(a.UtHits - b.UtHits) + " utilityDeclined" + Gof72UiSigned(a.UtDeclined - b.UtDeclined) + " utilityDrift" + Gof72UiSigned(a.UtDrift - b.UtDrift) + " utilityResetDutyHits" + Gof72UiSigned(a.UtReset - b.UtReset) + " utilityHandBuffHits" + Gof72UiSigned(a.UtHandBuff - b.UtHandBuff);
    }

    /// <summary>会话511/512 旧独立 lane（mana/summon/frame）与旧 Scb/Dh/Pilot 计数全 Δ0（S514_F3 同口径）。</summary>
    static bool S516BLegacyLaneZero(S513Atom b, S513Atom a)
    {
        if (b == null || a == null) return false;
        return a.ManaRows == b.ManaRows && a.ManaApplied == b.ManaApplied && a.ManaSpirit == b.ManaSpirit && a.ManaFaith == b.ManaFaith && a.ManaQuest == b.ManaQuest && a.ManaCreate == b.ManaCreate && a.ManaRefill == b.ManaRefill
            && a.SumRows == b.SumRows && a.SumRounds == b.SumRounds && a.Summoned == b.Summoned && a.SumVfx == b.SumVfx
            && a.FrameAtt == b.FrameAtt && a.FrameRuns == b.FrameRuns && a.FrameSteps == b.FrameSteps && a.FrameHits == b.FrameHits && a.FrameDeclined == b.FrameDeclined && a.FrameDrift == b.FrameDrift
            && a.ScbExec == b.ScbExec && a.DhExec == b.DhExec && a.PilotExec == b.PilotExec;
    }

    /// <summary>内核 v23 自有九计数 + v21/v20/旧 _atomKit + 旧 lane 全零增量（0 RNG 帧/纯调度帧用）。</summary>
    static bool S516BCoreZero(S516BAtom b, S516BAtom a)
    {
        if (b == null || a == null) return false;
        return V23AtomDeltaOk(b.Base.V23, a.Base.V23, 0, 0, 0, 0, 0, 0, 0, 0) && S516BLegacyLaneZero(b.Base, a.Base);
    }

    /// <summary>TacticAtomMix 自有五计数精确增量（drift 必 0）。</summary>
    static bool S516BMixIs(S516BAtom b, S516BAtom a, int runs, int steps, int hits, int declined)
    {
        if (b == null || a == null) return false;
        return a.MixRuns - b.MixRuns == runs && a.MixSteps - b.MixSteps == steps && a.MixHits - b.MixHits == hits && a.MixDeclined - b.MixDeclined == declined && a.MixDrift - b.MixDrift == 0;
    }

    /// <summary>LineA.Destroy 全字段零增量（Gor99/ASH36/UM62/Utility 等不该碰 destroy 的帧用）。</summary>
    static bool S516BDestroySame(S516BAtom b, S516BAtom a)
    {
        if (b == null || a == null) return false;
        return a.DsRows == b.DsRows && a.DsCalls == b.DsCalls && a.DsDestroyed == b.DsDestroyed && a.DsDead == b.DsDead && a.DsInvuln == b.DsInvuln && a.DsRemnant == b.DsRemnant && a.DsOther == b.DsOther
            && a.DsLastDt == b.DsLastDt && a.DsLastDec == b.DsLastDec && a.DsLastTrig == b.DsLastTrig && a.DsLastSrc == b.DsLastSrc;
    }

    /// <summary>LineA.Recall 全字段零增量。</summary>
    static bool S516BRecallSame(S516BAtom b, S516BAtom a)
    {
        if (b == null || a == null) return false;
        return a.RcRows == b.RcRows && a.RcTargets == b.RcTargets && a.RcLanded == b.RcLanded && a.RcOverflow == b.RcOverflow && a.RcDeckRandom == b.RcDeckRandom && a.RcDeckTop == b.RcDeckTop && a.RcDeckRolls == b.RcDeckRolls && a.RcSkipped == b.RcSkipped;
    }

    /// <summary>TacticCostChange 全六计数零增量。</summary>
    static bool S516BCostChangeSame(S516BAtom b, S516BAtom a)
    {
        if (b == null || a == null) return false;
        return a.CcRuns == b.CcRuns && a.CcSteps == b.CcSteps && a.CcHits == b.CcHits && a.CcDeclined == b.CcDeclined && a.CcDrift == b.CcDrift && a.CcPinned == b.CcPinned;
    }

    /// <summary>LineA.DrawExpanded 三计数零增量。</summary>
    static bool S516BDrawExpandedSame(S516BAtom b, S516BAtom a)
    {
        if (b == null || a == null) return false;
        return a.DrRows == b.DrRows && a.DrTop == b.DrTop && a.DrTutor == b.DrTutor;
    }

    /// <summary>TacticUtility 七计数零增量。</summary>
    static bool S516BUtilitySame(S516BAtom b, S516BAtom a)
    {
        if (b == null || a == null) return false;
        return a.UtRuns == b.UtRuns && a.UtSteps == b.UtSteps && a.UtHits == b.UtHits && a.UtDeclined == b.UtDeclined && a.UtDrift == b.UtDrift && a.UtReset == b.UtReset && a.UtHandBuff == b.UtHandBuff;
    }

    /// <summary>TacticDamageBulk handler 自身 runs/steps/hits/declined/drift 零增量（rolls 单独按卡核）。</summary>
    static bool S516BD2CoreSame(S516BAtom b, S516BAtom a)
    {
        if (b == null || a == null) return false;
        return a.D2Runs == b.D2Runs && a.D2Steps == b.D2Steps && a.D2Hits == b.D2Hits && a.D2Declined == b.D2Declined && a.D2Drift == b.D2Drift;
    }

    /// <summary>TacticAtomMix 五计数零增量。</summary>
    static bool S516BMixSame(S516BAtom b, S516BAtom a) { return S516BMixIs(b, a, 0, 0, 0, 0); }

    /// <summary>全部会话514/515 新帧自有计数零增量（普通部队出牌/抽牌等非战术动作的冻结闸；不约束回合机制自身可能推动的其它旧计数）。</summary>
    static bool S516BAllNewFramesSame(S516BAtom b, S516BAtom a)
    {
        if (b == null || a == null) return false;
        return S516BMixSame(b, a) && S516BD2CoreSame(b, a) && a.D2Rolls == b.D2Rolls && S516BDestroySame(b, a) && S516BRecallSame(b, a) && S516BCostChangeSame(b, a) && S516BDrawExpandedSame(b, a) && S516BUtilitySame(b, a);
    }

    // ── 只读状态 helpers ─────────────────────────────────────────────────────────────────────────────────────
    static bool S516BBoardHas(BattleContext ctx, int seat, UnitState u)
    {
        if (ctx == null || ctx.Players == null || u == null || seat < 0 || seat > 1) return false;
        var b = ctx.Players[seat].Board;
        for (int s = 0; s < b.Length; s++) if (ReferenceEquals(b[s], u)) return true;
        return false;
    }

    /// <summary>在 seat 的 Board 槽里按「同一 CardInstance 引用」找在场 UnitState（落场 / 回手后原单位是否还在）。</summary>
    static UnitState S516BFindBoardUnit(BattleContext ctx, int seat, CardInstance inst)
    {
        if (ctx == null || ctx.Players == null || inst == null || seat < 0 || seat > 1) return null;
        var b = ctx.Players[seat].Board;
        for (int s = 0; s < b.Length; s++)
        {
            var u = b[s];
            if (u != null && ReferenceEquals(u.Instance, inst)) return u;
        }
        return null;
    }

    static bool S516BHasInst(List<CardInstance> list, CardInstance inst)
    {
        if (list == null || inst == null) return false;
        for (int i = 0; i < list.Count; i++) if (ReferenceEquals(list[i], inst)) return true;
        return false;
    }

    /// <summary>ctx.DeadUnits 是否有该实例的死亡记录且 IsRemnant == want。</summary>
    static bool S516BDeadMark(BattleContext ctx, UnitState u, bool wantRemnant)
    {
        if (ctx == null || u == null || u.Instance == null || ctx.DeadUnits == null) return false;
        for (int i = 0; i < ctx.DeadUnits.Count; i++)
        {
            var d = ctx.DeadUnits[i];
            if (d != null && ReferenceEquals(d.Instance, u.Instance)) return d.IsRemnant == wantRemnant;
        }
        return false;
    }

    static bool S516BSameRefs(List<CardInstance> now, List<CardInstance> baseline)
    {
        if (now == null || baseline == null || now.Count != baseline.Count) return false;
        for (int i = 0; i < baseline.Count; i++) if (!ReferenceEquals(now[i], baseline[i])) return false;
        return true;
    }

    static string S516BZoneIds(List<CardInstance> zone)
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

    static string S516BCostBrief(BattleContext ctx, int seat, CardInstance inst)
    {
        if (inst == null) return "null";
        int cost = RuleCore.CostOf(ctx, seat, inst);
        int printed = inst.Card != null ? inst.Card.Cost : -1;
        return (inst.Card != null ? inst.Card.Id : "?") + "#" + inst.Id + " cost=" + cost + " printed=" + printed;
    }

    static int S516BPinCount(BattleContext ctx, CardInstance inst)
    {
        if (ctx == null || ctx.CostMods == null || inst == null) return -1;
        int n = 0;
        for (int i = 0; i < ctx.CostMods.Count; i++)
        {
            var m = ctx.CostMods[i];
            if (m != null && m.HandInstanceId == inst.Id) n++;
        }
        return n;
    }

    /// <summary>TacticCostChange / 旧 B03 同款按份钉费：恰一条 Tag==StructuredCostBuffTag、钉在该实例、Delta/ExpireTurn(-1 永久) 对上、Player==HandOf==owner、Key="*"、非 Once、非 SetTo。</summary>
    static bool S516BStructuredPinOk(BattleContext ctx, int owner, CardInstance inst, int delta)
    {
        if (ctx == null || ctx.CostMods == null || inst == null || owner < 0 || owner > 1) return false;
        int n = 0;
        for (int i = 0; i < ctx.CostMods.Count; i++)
        {
            var m = ctx.CostMods[i];
            if (m == null) continue;
            if (m.HandInstanceId != inst.Id) continue;
            if (m.Delta != delta || m.ExpireTurn != -1 || m.Player != owner || m.HandOf != owner || m.Key != "*" || m.Once || m.SetTo != -1) continue;
            if (!string.Equals(m.Tag, RuleCore.StructuredCostBuffTag, StringComparison.Ordinal)) continue;
            n++;
        }
        return n == 1;
    }

    // ── R1/R1b（B115 限次手牌减费）只读 helpers ───────────────────────────────────────────────────────────────
    static List<int> S516BRecIds(List<CardInstance.HandEffect> recs)
    {
        var l = new List<int>();
        if (recs == null) return l;
        for (int i = 0; i < recs.Count; i++) if (recs[i] != null) l.Add(recs[i].RecordId);
        return l;
    }

    /// <summary>recs 里 RecordId 不在 baseIds 的新记录（按出现序）。</summary>
    static List<CardInstance.HandEffect> S516BNewRecords(List<CardInstance.HandEffect> recs, List<int> baseIds)
    {
        var l = new List<CardInstance.HandEffect>();
        if (recs == null) return l;
        for (int i = 0; i < recs.Count; i++)
        {
            var r = recs[i];
            if (r == null) continue;
            if (baseIds != null && baseIds.Contains(r.RecordId)) continue;
            l.Add(r);
        }
        return l;
    }

    static bool S516BIsHandBuffTag(string tag)
    {
        return !string.IsNullOrEmpty(tag) && tag.StartsWith(RuleCore.HandBuffCostTagPrefix, StringComparison.Ordinal);
    }

    /// <summary>ctx.CostMods 里 Tag 以 B115手牌费用# 开头的条数（只读总账，用于 delta 对照）。</summary>
    static int S516BHandBuffTaggedTotal(BattleContext ctx)
    {
        if (ctx == null || ctx.CostMods == null) return -1;
        int n = 0;
        for (int i = 0; i < ctx.CostMods.Count; i++) { var m = ctx.CostMods[i]; if (m != null && S516BIsHandBuffTag(m.Tag)) n++; }
        return n;
    }

    static int S516BCountByTag(BattleContext ctx, string tag)
    {
        if (ctx == null || ctx.CostMods == null || string.IsNullOrEmpty(tag)) return -1;
        int n = 0;
        for (int i = 0; i < ctx.CostMods.Count; i++) { var m = ctx.CostMods[i]; if (m != null && string.Equals(m.Tag, tag, StringComparison.Ordinal)) n++; }
        return n;
    }

    /// <summary>由记录 rid 钉出、钉在 instId 上的一条 B115 限次 CostMod：Tag==前缀+rid、Delta/ExpireTurn 对上、Player==HandOf==owner、Key="*"、非 Once。</summary>
    static int S516BOwnedByRecord(BattleContext ctx, int rid, int instId, int delta, int expireTurn, int owner)
    {
        if (ctx == null || ctx.CostMods == null || rid <= 0) return 0;
        string tag = RuleCore.HandBuffCostTagPrefix + rid;
        int n = 0;
        for (int i = 0; i < ctx.CostMods.Count; i++)
        {
            var m = ctx.CostMods[i];
            if (m == null) continue;
            if (!string.Equals(m.Tag, tag, StringComparison.Ordinal)) continue;
            if (m.HandInstanceId != instId || m.Delta != delta || m.ExpireTurn != expireTurn || m.Player != owner || m.HandOf != owner || m.Key != "*" || m.Once) continue;
            n++;
        }
        return n;
    }

    static string S516BModsBrief(BattleContext ctx)
    {
        if (ctx == null || ctx.CostMods == null) return "mods=null";
        var sb = new StringBuilder();
        for (int i = 0; i < ctx.CostMods.Count; i++)
        {
            var m = ctx.CostMods[i];
            if (i > 0) sb.Append(" | ");
            if (m == null) { sb.Append("null"); continue; }
            sb.Append("pin=").Append(m.HandInstanceId).Append(" d=").Append(m.Delta).Append(" exp=").Append(m.ExpireTurn).Append(" once=").Append(m.Once).Append(" setTo=").Append(m.SetTo).Append(" pl=").Append(m.Player).Append(" of=").Append(m.HandOf).Append(" key=").Append(m.Key ?? "null").Append(" tag=").Append(m.Tag ?? "null");
        }
        return "mods=" + ctx.CostMods.Count + " [" + sb + "]";
    }

    static string S516BRecBrief(CardInstance.HandEffect rec)
    {
        if (rec == null) return "null";
        string spec = rec.Spec == null ? "null" : ("bt" + rec.Spec.BuffType + "/d" + rec.Spec.CostChange + "/pa" + rec.Spec.PlayersAffected + "/lim" + rec.Spec.LimitedUses + "/n" + rec.Spec.NumberOfUses);
        string uses = rec.Uses == null ? "null" : ("Limited=" + rec.Uses.Limited + ":" + rec.Uses.Left + "/" + rec.Uses.Max);
        return "rid=" + rec.RecordId + " src=" + (rec.Source ?? "null") + " op=" + (rec.Op == null ? "null" : "nonNull") + " spec=" + spec + " uses=" + uses + " exp=" + rec.Expire + "/" + rec.ExpireTurn + " casterSide=" + rec.CasterSide + " actingUnit=" + (rec.ActingUnit == null ? "null" : "set");
    }

    static string S516BRecsBrief(BattleContext ctx, int seat)
    {
        if (ctx == null || ctx.Players == null || ctx.Players[seat] == null) return "recs=null";
        var rs = ctx.Players[seat].HandEffectRecords;
        var sb = new StringBuilder();
        for (int i = 0; i < rs.Count; i++) { if (i > 0) sb.Append(" ; "); sb.Append(S516BRecBrief(rs[i])); }
        return "recs" + seat + "=" + rs.Count + " {" + sb + "}";
    }

    /// <summary>只读诊断：运行期 CardDef.Desc 过旧 EffectText 解析器的结果（IsFullyParsed / ops 数 / 旧选靶侧 / unparsed 原文）。⛔ 纯读，不执行任何 op。</summary>
    static string S516BParseInfo(CardDef def)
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

    // ════════════════════════════════════════════════════════════════════════════════════════════════════
    //  1) ATOM_S516_B_SAU56 — Methodical Destruction（SAU56 可见普通战术 7费 targeted=1）
    //     帧 TacticAtomMix（Order=120）：行0 ca110 destroy ta30 → LineA.Destroy（CtlDestroyOne，deathType=Tactic(30)，不经 Hurt）；
    //     行1 ca10 ta110_adjacent_to_chosen 随机区间 [2,3] vo90/type5 → TacticDamageBulk.Damage（Hurt ×2，每目标独立掷）。
    //     盘面：敌 inner=ASH68(HP8/Arm0)@槽5 · chosen=BL2@槽6 · outer=ASH68@槽7 · far=SW5@槽8；己方 ally=SW5@槽3；双方督军天然在场。
    //     入口：drv.SimulatePlay(idx, 敌方锚点槽 sChosen)。PlayTacticCore 由旧正文 "Destroy an enemy troop …" 取 side=enemy（B562 L1 S2 已证同文同槽击毁敌锚点）。
    // ════════════════════════════════════════════════════════════════════════════════════════════════════
    static IEnumerator RunS516BSau56(BattleDriver drv)
    {
        string fx = "ATOM_S516_B_SAU56", cardId = S516BSau56Id;
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx == null || ctx.IsOver) { E(fx + ": battle over/null ctx before setup"); yield break; }
        var def = FindCard(cardId); var defSturdy = FindCard("ASH68"); var defAnchor = FindCard("BL2"); var defWolf = FindCard("SW5");
        if (def == null || defSturdy == null || defAnchor == null || defWolf == null) { E(fx + ": CardDatabase 缺真卡 " + cardId + "/ASH68/BL2/SW5 ⇒ 如实中止"); yield break; }
        RaiseEnergy(ctx, me);
        int cleared = V11ClearMinions(ctx);
        string removedIds; int removedHand = V18ClearOwnHand(ctx, me, out removedIds);
        var ps = ctx.Players[me]; var os = ctx.Players[foe];
        var wMy = ps.Warlord; var wFoe = os.Warlord;
        if (wMy == null || wFoe == null) { E(fx + "_NOT_HIT_SETUP: 缺督军"); yield break; }
        int sInner = BoardSlots.SlotOf(BoardSlots.Right, 0);   // 5：锚点内侧邻（ASH68）
        int sChosen = BoardSlots.SlotOf(BoardSlots.Right, 1);  // 6：被点定摧毁的敌方锚点（BL2）
        int sOuter = BoardSlots.SlotOf(BoardSlots.Right, 2);   // 7：锚点外侧邻（ASH68）
        int sFar = BoardSlots.SlotOf(BoardSlots.Right, 3);     // 8：不与锚点相邻的远处敌方 SW5
        int sAlly = BoardSlots.SlotOf(BoardSlots.Left, 0);     // 3：己方旁观 SW5
        var inner = V11InjectEnemyUnit(ctx, foe, sInner, defSturdy);
        var chosen = V11InjectEnemyUnit(ctx, foe, sChosen, defAnchor);
        var outer = V11InjectEnemyUnit(ctx, foe, sOuter, defSturdy);
        var far = V11InjectEnemyUnit(ctx, foe, sFar, defWolf);
        var ally = V11InjectEnemyUnit(ctx, me, sAlly, defWolf);
        if (inner == null || chosen == null || outer == null || far == null || ally == null) { E(fx + "_NOT_HIT_SETUP: 见证注入失败 slots inner=" + sInner + " chosen=" + sChosen + " outer=" + sOuter + " far=" + sFar + " ally=" + sAlly); yield break; }
        int iAtk0 = inner.Attack, iRng0 = inner.RangedAttack, iArm0 = inner.Armor, iHp0 = inner.Health, iMhp0 = inner.MaxHealth, iTmp0 = S513TmpN(inner), iTr0 = V18TraitRecCount(inner);
        int oAtk0 = outer.Attack, oRng0 = outer.RangedAttack, oArm0 = outer.Armor, oHp0 = outer.Health, oMhp0 = outer.MaxHealth, oTmp0 = S513TmpN(outer), oTr0 = V18TraitRecCount(outer);
        int chAtk0 = chosen.Attack, chRng0 = chosen.RangedAttack, chArm0 = chosen.Armor, chMhp0 = chosen.MaxHealth;
        string wMy0 = V23Snap(wMy), wFoe0 = V23Snap(wFoe), inner0 = V23Snap(inner), outer0 = V23Snap(outer), chosen0 = V23Snap(chosen), far0 = V23Snap(far), ally0 = V23Snap(ally);
        var inst = AddToHand(ctx, me, def); int engineHandIdx = HandIndexOf(ctx, me, inst);
        int e0 = ps.Energy, h0 = ps.Hand.Count, d0 = ps.Discard.Count;
        int rngIdx0 = ctx.RandomNumbersIndex, evPlay = ctx.Events.Count, ownUnitsBefore = V15UnitCount(ctx, me), foeUnitsBefore = V15UnitCount(ctx, foe);
        S516BAtom c0 = S516BAtomNow();
        bool prepOk = cleared >= 0 && wMy.IsAlive && wFoe.IsAlive && inner.IsAlive && chosen.IsAlive && outer.IsAlive && far.IsAlive && ally.IsAlive
            && inner.OwnerSeat == foe && chosen.OwnerSeat == foe && outer.OwnerSeat == foe && far.OwnerSeat == foe && ally.OwnerSeat == me
            && ReferenceEquals(os.Board[sInner], inner) && ReferenceEquals(os.Board[sChosen], chosen) && ReferenceEquals(os.Board[sOuter], outer) && ReferenceEquals(os.Board[sFar], far) && ReferenceEquals(ps.Board[sAlly], ally)
            && def.Cost == 7 && def.Targeted == 1 && def.CardType == 20 && string.Equals(def.Type, "tactic", StringComparison.OrdinalIgnoreCase)
            && iMhp0 == 8 && iArm0 == 0 && iHp0 > 3 && iTmp0 == 0 && oMhp0 == 8 && oArm0 == 0 && oHp0 > 3 && oTmp0 == 0 && chArm0 == 0
            && e0 == 20 && h0 == 1 && engineHandIdx == 0 && Gof72UiInHand(ctx, me, inst) && wFoe.Health > 1 && !def.IsUnit;
        L(fx + " def: id=" + def.Id + " name=" + def.Name + " cost=" + def.Cost + " type=" + (def.Type ?? "?") + " isUnit=" + def.IsUnit + " cardType=" + def.CardType + " spellType=" + def.SpellType + " targeted=" + def.Targeted + " desc=" + (def.Desc ?? ""));
        L(fx + " parseReadOnly: " + S516BParseInfo(def));
        L(fx + " setup: clearedMinions=" + cleared + " clearedOwnHand=" + removedHand + " innerSlot=" + sInner + "(ASH68) chosenSlot=" + sChosen + "(BL2) outerSlot=" + sOuter + "(ASH68) farSlot=" + sFar + "(SW5) allySlot=" + sAlly + "(SW5) prepOk=" + prepOk + " energyBeforePlay=" + e0 + " handIndex=" + engineHandIdx + " handCount=" + h0 + " turn=" + ctx.Turn + " active=" + ctx.Active);
        L(fx + " baselineSnaps: inner[" + inner0 + "] chosen[" + chosen0 + "] outer[" + outer0 + "] far[" + far0 + "] ally[" + ally0 + "] myWarlord[" + wMy0 + "] foeWarlord[" + wFoe0 + "]");
        if (engineHandIdx < 0) { E(fx + "_NOT_HIT_NO_ENGINE_HAND_INDEX: AddToHand(" + cardId + ") 后 Hand.IndexOf(inst)<0"); yield break; }
        L(fx + " play: card=" + cardId + " handIdx=" + engineHandIdx + " energy=" + e0 + " targetSlot=" + sChosen + " via=drv.SimulatePlay countersBefore[" + S516BAtomText(c0) + "]");
        int playCode = drv.SimulatePlay(engineHandIdx, sChosen);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        S516BAtom c1 = S516BAtomNow();
        int eAfter = ps.Energy, hAfter = ps.Hand.Count, dAfter = ps.Discard.Count, rngIdx1 = ctx.RandomNumbersIndex;
        bool inHand = Gof72UiInHand(ctx, me, inst), inDiscard = Gof72UiInDiscard(ctx, me, inst);
        int costPaid = e0 - eAfter;
        bool playOk = playCode == RuleCodes.OK;
        bool energyOk = e0 == 20 && costPaid == 7 && eAfter == 13;
        bool handDiscardOk = h0 == 1 && hAfter == 0 && dAfter == d0 + 1 && !inHand && inDiscard;
        bool ownUnitsOk = V15UnitCount(ctx, me) == ownUnitsBefore && FindOnBoard(ctx, me, cardId) == null;
        bool foeUnitsOk = V15UnitCount(ctx, foe) == foeUnitsBefore - 1;
        bool rngOk = rngIdx1 - rngIdx0 == 2;
        // ── 行0 摧毁锚点：非伤害（Health<=0/离场/进敌方弃牌/死亡记录非残骸），护甲/攻/远/最大生命不被伤害式改动 ──
        bool chosenOnBoard = S516BBoardHas(ctx, foe, chosen);
        bool chosenInDiscard = S516BHasInst(os.Discard, chosen.Instance);
        bool chosenDeadMark = S516BDeadMark(ctx, chosen, false);
        bool chosenDestroyedOk = !chosen.IsAlive && chosen.Health <= 0 && !chosenOnBoard && chosenInDiscard && chosenDeadMark
            && chosen.Armor == chArm0 && chosen.Attack == chAtk0 && chosen.RangedAttack == chRng0 && chosen.MaxHealth == chMhp0;
        // ── 行1 随机区间 [2,3] 火焰伤害：两相邻各恰一次 2..3、存活、其余面板不变 ──
        int dIn = iHp0 - inner.Health, dOut = oHp0 - outer.Health;
        bool innerOk = inner.IsAlive && dIn >= 2 && dIn <= 3 && inner.MaxHealth == iMhp0 && inner.Attack == iAtk0 && inner.RangedAttack == iRng0 && inner.Armor == iArm0 && S513TmpN(inner) == iTmp0 && V18TraitRecCount(inner) == iTr0 && S516BBoardHas(ctx, foe, inner);
        bool outerOk = outer.IsAlive && dOut >= 2 && dOut <= 3 && outer.MaxHealth == oMhp0 && outer.Attack == oAtk0 && outer.RangedAttack == oRng0 && outer.Armor == oArm0 && S513TmpN(outer) == oTmp0 && V18TraitRecCount(outer) == oTr0 && S516BBoardHas(ctx, foe, outer);
        string inner1 = V23Snap(inner), outer1 = V23Snap(outer), far1 = V23Snap(far), ally1 = V23Snap(ally), wMy1 = V23Snap(wMy), wFoe1 = V23Snap(wFoe), chosen1 = V23Snap(chosen);
        bool farOk = String.Equals(far1, far0, StringComparison.Ordinal);
        bool allyOk = String.Equals(ally1, ally0, StringComparison.Ordinal);
        bool wMyOk = String.Equals(wMy1, wMy0, StringComparison.Ordinal);
        bool wFoeOk = String.Equals(wFoe1, wFoe0, StringComparison.Ordinal);
        bool untouchedOk = farOk && allyOk && wMyOk && wFoeOk;
        // ── 计数 ──
        bool mixDeltaOk = S516BMixIs(c0, c1, 1, 2, 3, 0);
        int d2Rolls = c1.D2Rolls - c0.D2Rolls;
        bool d2CoreSame = S516BD2CoreSame(c0, c1);
        bool d2Ok = d2CoreSame && d2Rolls == 2;
        bool destroyCountersOk = c1.DsRows - c0.DsRows == 1 && c1.DsCalls - c0.DsCalls == 1 && c1.DsDestroyed - c0.DsDestroyed == 1
            && c1.DsDead - c0.DsDead == 0 && c1.DsInvuln - c0.DsInvuln == 0 && c1.DsRemnant - c0.DsRemnant == 0 && c1.DsOther - c0.DsOther == 0
            && c1.DsLastDt == 30 && c1.DsLastDec == 1 && c1.DsLastTrig == 0 && c1.DsLastSrc == 0;
        bool baseZero = S516BCoreZero(c0, c1);
        bool othersZero = S516BRecallSame(c0, c1) && S516BCostChangeSame(c0, c1) && S516BDrawExpandedSame(c0, c1) && S516BUtilitySame(c0, c1);
        // ── 日志：step0 Destroy 先于 step1 Damage；仅两相邻经 Hurt（恰好 2 次），摧毁走 CtlDestroyOne 不经 Hurt ──
        string atomCast = AtomEngineEvents(ctx, evPlay);
        string mStep0 = "原子引擎[TacticAtomMix]·SAU56·step0：ca110 Destroy（LineA.Destroy";
        string mStep1 = "原子引擎[TacticAtomMix]·SAU56·step1：ca10 doDamage（TacticDamageBulk · ta110_adjacent_to_chosen";
        int iStep0 = atomCast.IndexOf(mStep0, StringComparison.Ordinal);
        int iStep1 = atomCast.IndexOf(mStep1, StringComparison.Ordinal);
        int iPrimDestroy = atomCast.IndexOf("唯一原语 CtlDestroyOne", StringComparison.Ordinal);
        int iPrimHurt = atomCast.IndexOf("唯一原语 Hurt", StringComparison.Ordinal);
        int mixSummaryLogs = V13Occurrences(atomCast, "原子引擎[TacticAtomMix]·SAU56·tactic：trigger0_tactic_atom_mix");
        int hurtLogs = V13Occurrences(atomCast, "唯一原语 Hurt");
        int ctlDestroyLogs = V13Occurrences(atomCast, "唯一原语 CtlDestroyOne");
        int firedLogs = V13Occurrences(atomCast, "fired=3）");
        bool finalCountsOk = atomCast.IndexOf("计数[runs=1 steps=2 hits=3 declined=0 drift=0]", StringComparison.Ordinal) >= 0;
        bool atomTextOk = iStep0 >= 0 && iStep1 > iStep0 && iPrimDestroy >= 0 && iPrimHurt > iPrimDestroy && hurtLogs == 2 && ctlDestroyLogs >= 1 && mixSummaryLogs == 1 && firedLogs >= 1 && finalCountsOk;
        bool noLegacyLog = !V18HasEventText(ctx, evPlay, "战术卡：「");
        bool afterPlayOk = prepOk && playOk && energyOk && handDiscardOk && ownUnitsOk && foeUnitsOk && rngOk && chosenDestroyedOk && innerOk && outerOk && untouchedOk
            && mixDeltaOk && d2Ok && destroyCountersOk && baseZero && othersZero && atomTextOk && noLegacyLog;
        bool fullOk = afterPlayOk;
        L(fx + "_AFTER_PLAY_STATE inner[" + inner1 + "] chosen[" + chosen1 + "] outer[" + outer1 + "] far[" + far1 + "] ally[" + ally1 + "] myWarlord[" + wMy1 + "] foeWarlord[" + wFoe1 + "]");
        L(fx + "_DAMAGE_ROLLS innerHp=" + iHp0 + "→" + inner.Health + "(dmg=" + dIn + ") outerHp=" + oHp0 + "→" + outer.Health + "(dmg=" + dOut + ") rngCursor=" + rngIdx0 + "→" + rngIdx1 + "(Δ" + (rngIdx1 - rngIdx0) + ") d2RollsΔ=" + d2Rolls);
        L(fx + "_RESULT fixture=" + fx + " scenario=SAU56_TACTIC_ATOM_MIX_DESTROY_CHOSEN_THEN_RANDOM_2_3_DAMAGE_TO_TWO_ADJACENT card=" + cardId + " cardName=" + (def.Name ?? "?") + " cost=" + def.Cost + " type=" + (def.Type ?? "?") + " cardType=" + def.CardType + " targeted=" + def.Targeted + " directSimulatePlay=1 simSlot=" + sChosen + " via=drv.SimulatePlay"
            + " countersBefore[" + S516BAtomText(c0) + "]"
            + " playCode=" + playCode + " energyBefore=" + e0 + " energyAfter=" + eAfter + " costPaid=" + costPaid + " handCountBefore=" + h0 + " handCountAfter=" + hAfter + " discardBefore=" + d0 + " discardAfter=" + dAfter + " inDiscard=" + inDiscard + " inHand=" + inHand + " tacticOnBoard=" + (FindOnBoard(ctx, me, cardId) != null)
            + " ownUnitsBefore=" + ownUnitsBefore + " ownUnitsAfter=" + V15UnitCount(ctx, me) + " foeUnitsBefore=" + foeUnitsBefore + " foeUnitsAfter=" + V15UnitCount(ctx, foe)
            + " anchorSlot=" + sChosen + " anchorCard=BL2 anchorAliveAfter=" + chosen.IsAlive + " anchorHealthAfter=" + chosen.Health + " anchorArmourBeforeAfter=" + chArm0 + "/" + chosen.Armor + " anchorAttackBeforeAfter=" + chAtk0 + "/" + chosen.Attack + " anchorMaxHpBeforeAfter=" + chMhp0 + "/" + chosen.MaxHealth + " anchorOnBoardAfter=" + chosenOnBoard + " anchorInDiscard=" + chosenInDiscard + " anchorDeadMarkRemnantFalse=" + chosenDeadMark + " anchorDestroyedOk=" + chosenDestroyedOk
            + " innerSlot=" + sInner + " innerCard=ASH68 innerHpBefore=" + iHp0 + "/" + iMhp0 + " innerHpAfter=" + inner.Health + "/" + inner.MaxHealth + " innerDamage=" + dIn + " innerAlive=" + inner.IsAlive + " innerOk=" + innerOk
            + " outerSlot=" + sOuter + " outerCard=ASH68 outerHpBefore=" + oHp0 + "/" + oMhp0 + " outerHpAfter=" + outer.Health + "/" + outer.MaxHealth + " outerDamage=" + dOut + " outerAlive=" + outer.IsAlive + " outerOk=" + outerOk
            + " farSlot=" + sFar + "(SW5) farUntouched=" + farOk + " allySlot=" + sAlly + "(SW5) allyUntouched=" + allyOk + " myWarlordUntouched=" + wMyOk + " foeWarlordUntouched=" + wFoeOk + " untouchedOk=" + untouchedOk
            + " rngBeforeIdx=" + rngIdx0 + " rngAfterIdx=" + rngIdx1 + " rngDelta=" + (rngIdx1 - rngIdx0) + " rngOk=" + rngOk
            + " mixRunsDelta=" + (c1.MixRuns - c0.MixRuns) + " mixStepsDelta=" + (c1.MixSteps - c0.MixSteps) + " mixHitsDelta=" + (c1.MixHits - c0.MixHits) + " mixDeclinedDelta=" + (c1.MixDeclined - c0.MixDeclined) + " mixDriftDelta=" + (c1.MixDrift - c0.MixDrift)
            + " expectedMixDelta=(runs+1,steps+2,hits+3=destroy1+hurt2,declined+0,drift+0)"
            + " d2RunsDelta=" + (c1.D2Runs - c0.D2Runs) + " d2StepsDelta=" + (c1.D2Steps - c0.D2Steps) + " d2HitsDelta=" + (c1.D2Hits - c0.D2Hits) + " d2DeclinedDelta=" + (c1.D2Declined - c0.D2Declined) + " d2DriftDelta=" + (c1.D2Drift - c0.D2Drift) + " d2RollsDelta=" + d2Rolls
            + " destroyRowsDelta=" + (c1.DsRows - c0.DsRows) + " destroyCallsDelta=" + (c1.DsCalls - c0.DsCalls) + " destroyedDelta=" + (c1.DsDestroyed - c0.DsDestroyed) + " destroySkippedDeadDelta=" + (c1.DsDead - c0.DsDead) + " destroySkippedInvulnDelta=" + (c1.DsInvuln - c0.DsInvuln) + " destroyedRemnantDelta=" + (c1.DsRemnant - c0.DsRemnant) + " destroySkippedOtherDelta=" + (c1.DsOther - c0.DsOther)
            + " destroyLastDeathType=" + c1.DsLastDt + " destroyLastDecidable=" + c1.DsLastDec + " destroyLastTrigger=" + c1.DsLastTrig + " destroyLastActingSource=" + c1.DsLastSrc
            + " expectedD2=(runs+0,steps+0,hits+0,declined+0,drift+0,rolls+2);expectedDestroy=(rows+1,calls+1,destroyed+1,others+0,lastDeathType30,decidable1,trigger0,actingSource0);otherFramesAll0;builtinV23Nine0;legacyLane0"
            + " atomText: step0DestroyLogIdx=" + iStep0 + " step1DamageLogIdx=" + iStep1 + " primDestroyIdx=" + iPrimDestroy + " primHurtIdx=" + iPrimHurt + " mixSummaryLogs=" + mixSummaryLogs + " hurtPrimitiveLogs=" + hurtLogs + " ctlDestroyOneLogs=" + ctlDestroyLogs + " fired3Logs=" + firedLogs + " finalCountsOk=" + finalCountsOk
            + " prepOk=" + prepOk + " playOk=" + playOk + " energyOk=" + energyOk + " handDiscardOk=" + handDiscardOk + " ownUnitsOk=" + ownUnitsOk + " foeUnitsOk=" + foeUnitsOk + " rngOk=" + rngOk + " chosenDestroyedOk=" + chosenDestroyedOk + " innerOk=" + innerOk + " outerOk=" + outerOk + " untouchedOk=" + untouchedOk
            + " mixDeltaOk=" + mixDeltaOk + " d2Ok=" + d2Ok + " destroyCountersOk=" + destroyCountersOk + " baseZero=" + baseZero + " othersZero=" + othersZero + " atomTextOk=" + atomTextOk + " noLegacyLog=" + noLegacyLog + " afterPlayOk=" + afterPlayOk + " fullOk=" + fullOk
            + " countersAfterPlay[" + S516BAtomText(c1) + "] deltaAfterPlay[" + V23AtomDelta(c0.Base.V23, c1.Base.V23) + " || " + S516BAtomDeltaText(c0, c1) + "]"
            + " atomEventsAfterPlay=[" + atomCast + "]"
            + " NOTE=S516_B_SAU56_realHand_realSimulatePlay_slot6_paid7_20to13_destroyAnchorBL2_CtlDestroyOneDeathType30_noHurt_then_HurtTwoAdjacentASH68_eachRandom2or3_rngDelta2_mixRuns1Steps2Hits3_d2Rolls2_othersZero");
        L(fx + " atomCountersTextAfter=" + S516BAtomText(S516BAtomNow()));
        L(fx + " boardAfter:" + AtomBoardSnap(ctx));
        L(fx + " events:" + EventsSince(ctx, evPlay));
    }

    // ════════════════════════════════════════════════════════════════════════════════════════════════════
    //  2) ATOM_S516_B_GOF99 — Skrag Every Stash!（GOF99 可见普通战术 3费 targeted=0）
    //     帧 TacticAtomMix：行0 ca10 固定 Normal 1 ta10_allfiltered_clean（敌督军+全部敌方随从/残骸）→ Hurt ×5；行1 ca30 buffOthers bt4 removeTrait stealth(70)
    //     私有适配器 ta10_enemy_all_trait70_nocrop（敌 pool 里 traitsFilter=70 的督军/随从/残骸）→ LineA.RemoveTrait（预解于行0前，执行时逐个再判死活/残骸）。
    //     盘面（全真卡）：敌督军 wFoe 明示 AddKeyword("stealth",1)；敌 TL13(天然静态 Stealth,4/4/0/5)@槽5 存活被摘；
    //                   敌 TAU10(天然静态 Stealth,1/1)@槽6 被 1 伤打死 → 行1 死跳；敌 SW5(残骸 IsRemnant=true + 明示 stealth,2/2)@槽7 → 行1 残骸跳过仍带 stealth；
    //                   敌 ASH68(天然无 stealth,8/8)@槽8 只吃 1 伤不写已移除簿记；己方 TL13(天然静态 Stealth,5/5)@槽3 旁观不动；己方督军天然在场。
    // ════════════════════════════════════════════════════════════════════════════════════════════════════
    static IEnumerator RunS516BGof99(BattleDriver drv)
    {
        string fx = "ATOM_S516_B_GOF99", cardId = S516BGof99Id;
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx == null || ctx.IsOver) { E(fx + ": battle over/null ctx before setup"); yield break; }
        var def = FindCard(cardId); var defStealth = FindCard("TL13"); var defDrone = FindCard("TAU10"); var defWolf = FindCard("SW5"); var defPlain = FindCard("ASH68");
        if (def == null || defStealth == null || defDrone == null || defWolf == null || defPlain == null) { E(fx + ": CardDatabase 缺真卡 " + cardId + "/TL13/TAU10/SW5/ASH68 ⇒ 如实中止"); yield break; }
        RaiseEnergy(ctx, me);
        int cleared = V11ClearMinions(ctx);
        string removedIds; int removedHand = V18ClearOwnHand(ctx, me, out removedIds);
        var ps = ctx.Players[me]; var os = ctx.Players[foe];
        var wMy = ps.Warlord; var wFoe = os.Warlord;
        if (wMy == null || wFoe == null) { E(fx + "_NOT_HIT_SETUP: 缺督军"); yield break; }
        int s1 = BoardSlots.SlotOf(BoardSlots.Right, 0);   // 5：敌方 TL13 stealth 存活者
        int s2 = BoardSlots.SlotOf(BoardSlots.Right, 1);   // 6：敌方 TAU10 stealth 1 血将被伤害打死
        int s3 = BoardSlots.SlotOf(BoardSlots.Right, 2);   // 7：敌方 SW5 残骸 + stealth
        int s4 = BoardSlots.SlotOf(BoardSlots.Right, 3);   // 8：敌方 ASH68 无 stealth 普通见证
        int sAlly = BoardSlots.SlotOf(BoardSlots.Left, 0); // 3：己方 TL13 天然 stealth 旁观
        var eSurv = V11InjectEnemyUnit(ctx, foe, s1, defStealth);
        var eDie = V11InjectEnemyUnit(ctx, foe, s2, defDrone);
        var eRem = V11InjectEnemyUnit(ctx, foe, s3, defWolf, -1, true, false);
        var ePlain = V11InjectEnemyUnit(ctx, foe, s4, defPlain);
        var fAlly = V11InjectEnemyUnit(ctx, me, sAlly, defStealth);
        if (eSurv == null || eDie == null || eRem == null || ePlain == null || fAlly == null) { E(fx + "_NOT_HIT_SETUP: 见证注入失败 slots enemy=" + s1 + "/" + s2 + "/" + s3 + "/" + s4 + " ally=" + sAlly); yield break; }
        // 夹具预备（明示；与 SAU43 Player 夹具同口径，只用 public UnitState.AddKeyword）：给敌督军与残骸 SW5 挂 stealth 基线（不计入任何原子计数，不改属性/RNG）。
        bool addOk = wFoe.AddKeyword("stealth", 1) && eRem.AddKeyword("stealth", 1);
        int hpFoe0 = wFoe.Health, mhpFoe0 = wFoe.MaxHealth, atkFoe0 = wFoe.Attack, rngFoe0 = wFoe.RangedAttack, armFoe0 = wFoe.Armor, tmpFoe0 = S513TmpN(wFoe);
        int hpS0 = eSurv.Health, mhpS0 = eSurv.MaxHealth, atkS0 = eSurv.Attack, rngS0 = eSurv.RangedAttack, armS0 = eSurv.Armor, tmpS0 = S513TmpN(eSurv);
        int hpR0 = eRem.Health, mhpR0 = eRem.MaxHealth, atkR0 = eRem.Attack, rngR0 = eRem.RangedAttack, armR0 = eRem.Armor;
        int hpP0 = ePlain.Health, mhpP0 = ePlain.MaxHealth, atkP0 = ePlain.Attack, rngP0 = ePlain.RangedAttack, armP0 = ePlain.Armor, tmpP0 = S513TmpN(ePlain), trP0 = V18TraitRecCount(ePlain);
        int hpA0 = fAlly.Health, mhpA0 = fAlly.MaxHealth;
        string wMy0 = V23Snap(wMy), ally0 = V23Snap(fAlly);
        var inst = AddToHand(ctx, me, def); int engineHandIdx = HandIndexOf(ctx, me, inst);
        int e0 = ps.Energy, h0 = ps.Hand.Count, d0 = ps.Discard.Count, foeHand0 = os.Hand.Count, foeDeck0 = os.Deck.Count, foeDiscard0 = os.Discard.Count;
        int rngIdx0 = ctx.RandomNumbersIndex, evPlay = ctx.Events.Count, ownUnitsBefore = V15UnitCount(ctx, me), foeUnitsBefore = V15UnitCount(ctx, foe);
        S516BAtom c0 = S516BAtomNow();
        bool prepOk = cleared >= 0 && wMy.IsAlive && wFoe.IsAlive && addOk
            && eSurv.OwnerSeat == foe && eDie.OwnerSeat == foe && eRem.OwnerSeat == foe && ePlain.OwnerSeat == foe && fAlly.OwnerSeat == me
            && ReferenceEquals(os.Board[s1], eSurv) && ReferenceEquals(os.Board[s2], eDie) && ReferenceEquals(os.Board[s3], eRem) && ReferenceEquals(os.Board[s4], ePlain) && ReferenceEquals(ps.Board[sAlly], fAlly)
            && def.Cost == 3 && def.Targeted == 0 && def.CardType == 20 && string.Equals(def.Type, "tactic", StringComparison.OrdinalIgnoreCase) && !def.IsUnit
            && wFoe.Has("stealth") && wFoe.KwValue("stealth") == 1 && !wFoe.HasRemovedTrait("stealth") && hpFoe0 > 1
            && eSurv.IsAlive && eSurv.Has("stealth") && eSurv.KwValue("stealth") == 1 && !eSurv.HasRemovedTrait("stealth") && hpS0 == 5 && mhpS0 == 5 && armS0 == 0
            && eDie.IsAlive && eDie.Has("stealth") && eDie.KwValue("stealth") == 1 && hpS0 > 0 && eDie.Health == 1 && eDie.MaxHealth == 1 && eDie.Armor == 0 && !eDie.HasRemovedTrait("stealth")
            && eRem.IsAlive && eRem.IsRemnant && eRem.Has("stealth") && eRem.KwValue("stealth") == 1 && !eRem.HasRemovedTrait("stealth") && hpR0 == 2 && mhpR0 == 2 && armR0 == 0
            && ePlain.IsAlive && !ePlain.Has("stealth") && ePlain.KwValue("stealth") == 0 && !ePlain.HasRemovedTrait("stealth") && hpP0 == 8 && mhpP0 == 8 && armP0 == 0
            && fAlly.IsAlive && fAlly.Has("stealth") && fAlly.KwValue("stealth") == 1 && !fAlly.HasRemovedTrait("stealth") && hpA0 == 5 && mhpA0 == 5
            && e0 == 20 && h0 == 1 && engineHandIdx == 0 && Gof72UiInHand(ctx, me, inst);
        L(fx + " def: id=" + def.Id + " name=" + def.Name + " cost=" + def.Cost + " type=" + (def.Type ?? "?") + " isUnit=" + def.IsUnit + " cardType=" + def.CardType + " spellType=" + def.SpellType + " targeted=" + def.Targeted + " desc=" + (def.Desc ?? ""));
        L(fx + " parseReadOnly: " + S516BParseInfo(def));
        L(fx + " setup: clearedMinions=" + cleared + " clearedOwnHand=" + removedHand + " slots[s1=" + s1 + " TL13 surv][s2=" + s2 + " TAU10 hp1][s3=" + s3 + " SW5 remnant][s4=" + s4 + " ASH68 plain][ally=" + sAlly + " TL13] keywordAddOk=" + addOk + " prepOk=" + prepOk + " energyBeforePlay=" + e0 + " handIndex=" + engineHandIdx + " handCount=" + h0 + " turn=" + ctx.Turn + " active=" + ctx.Active);
        L(fx + " baselineSnaps: myWarlord[" + wMy0 + "] ally[" + ally0 + "] foeWarlord[" + V23Snap(wFoe) + "] eSurv[" + V23Snap(eSurv) + "] eDie[" + V23Snap(eDie) + "] eRem[" + V23Snap(eRem) + "] ePlain[" + V23Snap(ePlain) + "]");
        if (engineHandIdx < 0) { E(fx + "_NOT_HIT_NO_ENGINE_HAND_INDEX: AddToHand(" + cardId + ") 后 Hand.IndexOf(inst)<0"); yield break; }
        L(fx + " play: card=" + cardId + " handIdx=" + engineHandIdx + " energy=" + e0 + " targetSlot=-1 via=drv.SimulatePlay countersBefore[" + S516BAtomText(c0) + "]");
        int playCode = drv.SimulatePlay(engineHandIdx, -1);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        S516BAtom c1 = S516BAtomNow();
        int eAfter = ps.Energy, hAfter = ps.Hand.Count, dAfter = ps.Discard.Count, rngIdx1 = ctx.RandomNumbersIndex;
        bool inHand = Gof72UiInHand(ctx, me, inst), inDiscard = Gof72UiInDiscard(ctx, me, inst);
        int costPaid = e0 - eAfter;
        bool playOk = playCode == RuleCodes.OK;
        bool energyOk = e0 == 20 && costPaid == 3 && eAfter == 17;
        bool handDiscardOk = h0 == 1 && hAfter == 0 && dAfter == d0 + 1 && !inHand && inDiscard;
        bool ownUnitsOk = V15UnitCount(ctx, me) == ownUnitsBefore && FindOnBoard(ctx, me, cardId) == null;
        bool foeUnitsOk = V15UnitCount(ctx, foe) == foeUnitsBefore - 1;   // 仅 TAU10 被 1 伤打死
        bool rngSame = rngIdx1 == rngIdx0;
        // ── 行0 伤害（先）：全部 5 个敌方目标各恰 −1；友方/己方督军不动 ──
        bool wFoeHitOk = wFoe.IsAlive && wFoe.Health == hpFoe0 - 1 && wFoe.MaxHealth == mhpFoe0 && wFoe.Attack == atkFoe0 && wFoe.RangedAttack == rngFoe0 && wFoe.Armor == armFoe0 && S513TmpN(wFoe) == tmpFoe0;
        bool wFoeStripOk = !wFoe.Has("stealth") && wFoe.KwValue("stealth") == 0 && wFoe.HasRemovedTrait("stealth");
        bool wFoeOk = wFoeHitOk && wFoeStripOk && S516BBoardHas(ctx, foe, wFoe);
        bool survHitOk = eSurv.IsAlive && eSurv.Health == hpS0 - 1 && eSurv.MaxHealth == mhpS0 && eSurv.Attack == atkS0 && eSurv.RangedAttack == rngS0 && eSurv.Armor == armS0 && S513TmpN(eSurv) == tmpS0 && S516BBoardHas(ctx, foe, eSurv);
        bool survStripOk = !eSurv.Has("stealth") && eSurv.KwValue("stealth") == 0 && eSurv.HasRemovedTrait("stealth");
        bool survOk = survHitOk && survStripOk;
        bool dieOk = !eDie.IsAlive && eDie.Health <= 0 && !S516BBoardHas(ctx, foe, eDie) && !eDie.HasRemovedTrait("stealth");
        bool dieDeadMark = S516BDeadMark(ctx, eDie, false);
        bool remOk = eRem.IsAlive && eRem.IsRemnant && eRem.Health == hpR0 - 1 && eRem.MaxHealth == mhpR0 && eRem.Attack == atkR0 && eRem.RangedAttack == rngR0 && eRem.Armor == armR0 && S516BBoardHas(ctx, foe, eRem)
            && eRem.Has("stealth") && eRem.KwValue("stealth") == 1 && !eRem.HasRemovedTrait("stealth");
        bool plainOk = ePlain.IsAlive && ePlain.Health == hpP0 - 1 && ePlain.MaxHealth == mhpP0 && ePlain.Attack == atkP0 && ePlain.RangedAttack == rngP0 && ePlain.Armor == armP0 && S513TmpN(ePlain) == tmpP0 && V18TraitRecCount(ePlain) == trP0 && S516BBoardHas(ctx, foe, ePlain)
            && !ePlain.Has("stealth") && ePlain.KwValue("stealth") == 0 && !ePlain.HasRemovedTrait("stealth");
        bool allyOk = String.Equals(V23Snap(fAlly), ally0, StringComparison.Ordinal) && fAlly.IsAlive && fAlly.Health == hpA0 && fAlly.MaxHealth == mhpA0 && fAlly.Has("stealth") && fAlly.KwValue("stealth") == 1 && !fAlly.HasRemovedTrait("stealth");
        bool wMyOk = String.Equals(V23Snap(wMy), wMy0, StringComparison.Ordinal);
        bool foeZonesOk = os.Hand.Count == foeHand0 && os.Deck.Count == foeDeck0;   // 被 1 伤打死的 TAU10 会进敌方弃牌（数量只读诊断，不断言弃牌不变）
        // ── 计数 ──
        bool mixDeltaOk = S516BMixIs(c0, c1, 1, 2, 7, 0);
        int d2Rolls = c1.D2Rolls - c0.D2Rolls;
        bool d2Ok = S516BD2CoreSame(c0, c1) && d2Rolls == 0;
        bool destroySame = S516BDestroySame(c0, c1);
        bool baseZero = S516BCoreZero(c0, c1);
        bool othersZero = S516BRecallSame(c0, c1) && S516BCostChangeSame(c0, c1) && S516BDrawExpandedSame(c0, c1) && S516BUtilitySame(c0, c1);
        // ── 日志：行0 Damage 全部先于行1 RemoveTrait；remove 逐个：整条移除 ×2、死跳 ×1、残骸跳过 ×1；Hurt ×5 ──
        string atomCast = AtomEngineEvents(ctx, evPlay);
        string mStep0 = "原子引擎[TacticAtomMix]·GOF99·step0：ca10 doDamage（TacticDamageBulk · ta10_allfiltered_clean · 固定 Normal vo0/type0 1";
        string mStep1 = "原子引擎[TacticAtomMix]·GOF99·step1：ca30 buffOthers removeTrait(4) stealth(70)（LineA.RemoveTrait";
        int iStep0 = atomCast.IndexOf(mStep0, StringComparison.Ordinal);
        int iStep1 = atomCast.IndexOf(mStep1, StringComparison.Ordinal);
        int mixSummaryLogs = V13Occurrences(atomCast, "原子引擎[TacticAtomMix]·GOF99·tactic：trigger0_tactic_atom_mix");
        int hurtLogs = V13Occurrences(atomCast, "唯一原语 Hurt");
        int strippedLogs = V13Occurrences(atomCast, "整条移除（不论层数）");
        int deadSkipLogs = V13Occurrences(atomCast, "目标已死/已离场，跳过（不计命中）");
        int remSkipLogs = V13Occurrences(atomCast, "是残骸");
        int removeSummaryLogs = V13Occurrences(atomCast, "真正移除 2 · 未带/跳过 2");
        int firedLogs = V13Occurrences(atomCast, "fired=7）");
        bool finalCountsOk = atomCast.IndexOf("计数[runs=1 steps=2 hits=7 declined=0 drift=0]", StringComparison.Ordinal) >= 0;
        bool atomTextOk = iStep0 >= 0 && iStep1 > iStep0 && mixSummaryLogs == 1 && hurtLogs == 5 && strippedLogs == 2 && deadSkipLogs == 1 && remSkipLogs == 1 && removeSummaryLogs == 1 && firedLogs >= 1 && finalCountsOk;
        bool noLegacyLog = !V18HasEventText(ctx, evPlay, "战术卡：「");
        bool afterPlayOk = prepOk && playOk && energyOk && handDiscardOk && ownUnitsOk && foeUnitsOk && rngSame && wFoeOk && survOk && dieOk && remOk && plainOk && allyOk && wMyOk && foeZonesOk
            && mixDeltaOk && d2Ok && destroySame && baseZero && othersZero && atomTextOk && noLegacyLog;
        bool fullOk = afterPlayOk;
        L(fx + "_AFTER_PLAY_STATE myWarlord[" + V23Snap(wMy) + "] ally[" + V23Snap(fAlly) + "] foeWarlord[" + V23Snap(wFoe) + "] eSurv[" + V23Snap(eSurv) + "] eDie[" + V23Snap(eDie) + "] eRem[" + V23Snap(eRem) + "] ePlain[" + V23Snap(ePlain) + "]");
        L(fx + "_HITS_ORDER damageFirst: foeWarlordHp=" + hpFoe0 + "→" + wFoe.Health + " TL13(5→" + eSurv.Health + ",stealth " + eSurv.KwValue("stealth") + ",removedBook=" + eSurv.HasRemovedTrait("stealth") + ") TAU10(alive=" + eDie.IsAlive + ",hp=" + eDie.Health + ",removedBook=" + eDie.HasRemovedTrait("stealth") + ",kw=" + eDie.KwValue("stealth") + ") SW5remnant(hp=" + eRem.Health + ",alive=" + eRem.IsAlive + ",stealth=" + eRem.KwValue("stealth") + ",removedBook=" + eRem.HasRemovedTrait("stealth") + ") ASH68(hp=" + ePlain.Health + ",removedBook=" + ePlain.HasRemovedTrait("stealth") + ") friendlyTL13(hp=" + fAlly.Health + ",stealth=" + fAlly.KwValue("stealth") + ",removedBook=" + fAlly.HasRemovedTrait("stealth") + ")");
        L(fx + "_RESULT fixture=" + fx + " scenario=GOF99_TACTIC_ATOM_MIX_DAMAGE1_ALL_ENEMIES_THEN_REMOVE_STEALTH_SURVIVING_ENEMIES card=" + cardId + " cardName=" + (def.Name ?? "?") + " cost=" + def.Cost + " type=" + (def.Type ?? "?") + " cardType=" + def.CardType + " targeted=" + def.Targeted + " directSimulatePlay=1 simSlot=-1 via=drv.SimulatePlay"
            + " countersBefore[" + S516BAtomText(c0) + "]"
            + " playCode=" + playCode + " energyBefore=" + e0 + " energyAfter=" + eAfter + " costPaid=" + costPaid + " handCountBefore=" + h0 + " handCountAfter=" + hAfter + " discardBefore=" + d0 + " discardAfter=" + dAfter + " inDiscard=" + inDiscard + " inHand=" + inHand + " tacticOnBoard=" + (FindOnBoard(ctx, me, cardId) != null)
            + " ownUnitsBefore=" + ownUnitsBefore + " ownUnitsAfter=" + V15UnitCount(ctx, me) + " foeUnitsBefore=" + foeUnitsBefore + " foeUnitsAfter=" + V15UnitCount(ctx, foe)
            + " keywordAddOk=" + addOk + " foeWarlordWasStealth=1 foeWarlordHpBefore=" + hpFoe0 + "/" + mhpFoe0 + " foeWarlordHpAfter=" + wFoe.Health + "/" + wFoe.MaxHealth + " foeWarlordAttackRangedArmourBefore=" + atkFoe0 + "/" + rngFoe0 + "/" + armFoe0 + " After=" + wFoe.Attack + "/" + wFoe.RangedAttack + "/" + wFoe.Armor + " foeWarlordStealthAfter=kw" + wFoe.KwValue("stealth") + "/has" + wFoe.Has("stealth") + "/removedBook" + wFoe.HasRemovedTrait("stealth") + " foeWarlordTmpBeforeAfter=" + tmpFoe0 + "/" + S513TmpN(wFoe) + " wFoeOk=" + wFoeOk
            + " eSurvSlot=" + s1 + " eSurv=TL13 hpBefore=" + hpS0 + "/" + mhpS0 + " hpAfter=" + eSurv.Health + "/" + eSurv.MaxHealth + " atkRngArmBefore=" + atkS0 + "/" + rngS0 + "/" + armS0 + " After=" + eSurv.Attack + "/" + eSurv.RangedAttack + "/" + eSurv.Armor + " stealthAfter=kw" + eSurv.KwValue("stealth") + "/has" + eSurv.Has("stealth") + "/removedBook" + eSurv.HasRemovedTrait("stealth") + " alive=" + eSurv.IsAlive + " survOk=" + survOk
            + " eDieSlot=" + s2 + " eDie=TAU10 hpBefore=1/1 hpAfter=" + eDie.Health + " aliveAfter=" + eDie.IsAlive + " onBoardAfter=" + S516BBoardHas(ctx, foe, eDie) + " deadMarkRemnantFalse=" + dieDeadMark + " stealthKwAfter=" + eDie.KwValue("stealth") + " removedBook=" + eDie.HasRemovedTrait("stealth") + " dieOk=" + dieOk
            + " eRemSlot=" + s3 + " eRem=SW5 remnant=True hpBefore=" + hpR0 + "/" + mhpR0 + " hpAfter=" + eRem.Health + "/" + eRem.MaxHealth + " alive=" + eRem.IsAlive + " isRemnantAfter=" + eRem.IsRemnant + " stealthAfter=kw" + eRem.KwValue("stealth") + "/has" + eRem.Has("stealth") + "/removedBook" + eRem.HasRemovedTrait("stealth") + " remOk=" + remOk
            + " ePlainSlot=" + s4 + " ePlain=ASH68 hpBefore=" + hpP0 + "/" + mhpP0 + " hpAfter=" + ePlain.Health + "/" + ePlain.MaxHealth + " atkRngArmBefore=" + atkP0 + "/" + rngP0 + "/" + armP0 + " After=" + ePlain.Attack + "/" + ePlain.RangedAttack + "/" + ePlain.Armor + " stealthHasAfter=" + ePlain.Has("stealth") + " removedBook=" + ePlain.HasRemovedTrait("stealth") + " plainOk=" + plainOk
            + " allySlot=" + sAlly + " ally=TL13 hpBeforeAfter=" + hpA0 + "/" + fAlly.Health + "/" + mhpA0 + "/" + fAlly.MaxHealth + " stealthAfter=kw" + fAlly.KwValue("stealth") + "/has" + fAlly.Has("stealth") + "/removedBook" + fAlly.HasRemovedTrait("stealth") + " allyUntouched=" + allyOk + " myWarlordUntouched=" + wMyOk
            + " rngBeforeIdx=" + rngIdx0 + " rngAfterIdx=" + rngIdx1 + " rngSame=" + rngSame
            + " mixRunsDelta=" + (c1.MixRuns - c0.MixRuns) + " mixStepsDelta=" + (c1.MixSteps - c0.MixSteps) + " mixHitsDelta=" + (c1.MixHits - c0.MixHits) + " mixDeclinedDelta=" + (c1.MixDeclined - c0.MixDeclined) + " mixDriftDelta=" + (c1.MixDrift - c0.MixDrift)
            + " expectedMixDelta=(runs+1,steps+2,hits+7=hurt5+remove2,declined+0,drift+0)"
            + " d2RunsDelta=" + (c1.D2Runs - c0.D2Runs) + " d2StepsDelta=" + (c1.D2Steps - c0.D2Steps) + " d2HitsDelta=" + (c1.D2Hits - c0.D2Hits) + " d2DeclinedDelta=" + (c1.D2Declined - c0.D2Declined) + " d2DriftDelta=" + (c1.D2Drift - c0.D2Drift) + " d2RollsDelta=" + d2Rolls
            + " destroySameAllFields=" + destroySame + " expectedD2=(all core+0,rolls+0);expectedDestroy=(untouched all fields);otherFramesAll0;builtinV23Nine0;legacyLane0"
            + " atomText: step0DamageLogIdx=" + iStep0 + " step1RemoveLogIdx=" + iStep1 + " mixSummaryLogs=" + mixSummaryLogs + " hurtPrimitiveLogs=" + hurtLogs + " strippedLogs=" + strippedLogs + " deadSkipLogs=" + deadSkipLogs + " remnantSkipLogs=" + remSkipLogs + " removeSummaryLogs=" + removeSummaryLogs + " fired7Logs=" + firedLogs + " finalCountsOk=" + finalCountsOk
            + " prepOk=" + prepOk + " playOk=" + playOk + " energyOk=" + energyOk + " handDiscardOk=" + handDiscardOk + " ownUnitsOk=" + ownUnitsOk + " foeUnitsOk=" + foeUnitsOk + " rngSame=" + rngSame + " wFoeOk=" + wFoeOk + " survOk=" + survOk + " dieOk=" + dieOk + " remOk=" + remOk + " plainOk=" + plainOk + " allyOk=" + allyOk + " wMyOk=" + wMyOk + " foeZonesAfter(hand/deck/discard)=" + os.Hand.Count + "/" + os.Deck.Count + "/" + os.Discard.Count + " foeZonesBefore(hand/deck/discard)=" + foeHand0 + "/" + foeDeck0 + "/" + foeDiscard0 + " foeZonesOk(hand+deckOnly)=" + foeZonesOk
            + " mixDeltaOk=" + mixDeltaOk + " d2Ok=" + d2Ok + " destroySame=" + destroySame + " baseZero=" + baseZero + " othersZero=" + othersZero + " atomTextOk=" + atomTextOk + " noLegacyLog=" + noLegacyLog + " afterPlayOk=" + afterPlayOk + " fullOk=" + fullOk
            + " countersAfterPlay[" + S516BAtomText(c1) + "] deltaAfterPlay[" + V23AtomDelta(c0.Base.V23, c1.Base.V23) + " || " + S516BAtomDeltaText(c0, c1) + "]"
            + " atomEventsAfterPlay=[" + atomCast + "]"
            + " NOTE=S516_B_GOF99_realHand_realSimulatePlay_idx-1_paid3_20to17_fixed1_allEnemiesThenRemoveStealth_survTL13+foeWarlordStripped_deadTAU10Skipped_remnantSW5Skipped_friendlyTL13Untouched_mixRuns1Steps2Hits7_zeroRng");
        L(fx + " atomCountersTextAfter=" + S516BAtomText(S516BAtomNow()));
        L(fx + " boardAfter:" + AtomBoardSnap(ctx));
        L(fx + " events:" + EventsSince(ctx, evPlay));
    }

    // ════════════════════════════════════════════════════════════════════════════════════════════════════
    //  3) ATOM_S516_B_ASH36 — Fire and Fade（ASH36 可见普通战术 1费 targeted=1）· recall −2 永久
    //  4) ATOM_S516_B_MASTER_OF_MANOEUVRE — Master of Manoeuvre（隐藏 7c45a641… 1费 targeted=1 Ephemeral）· recall −4 永久（4→0 夹 0）
    //     帧 TacticCostChange（Order=-20）：行0 LineA.Recall（ca140 ta30_chosen → DoReturn 回属主手牌同一 CardInstance）→ 行1 TacticCostChange.BuffEffectCost
    //     （ca30 bt2 changeCost 固定负增量 · ta30_chosen 且同行前序有 ca140 回手 → ctx.CostMods 按份钉该实例 Tag=B03结构化费用、ExpireTurn -1）。
    //     两卡共用本方法；入口 drv.SimulatePlay(idx, 己方目标槽 sTarget)。打完自然局再打回手那张：验证折后真扣与既有 Tag 清点。
    // ════════════════════════════════════════════════════════════════════════════════════════════════════
    static IEnumerator RunS516BAsh36(BattleDriver drv) { return S516BRunRecallCost(drv, false); }
    static IEnumerator RunS516BMasterOfManoeuvre(BattleDriver drv) { return S516BRunRecallCost(drv, true); }

    static IEnumerator S516BRunRecallCost(BattleDriver drv, bool isHidden)
    {
        bool hidden = isHidden;
        string cardId = hidden ? S516BMasterId : S516BAsh36Id;
        string fx = hidden ? "ATOM_S516_B_MASTER_OF_MANOEUVRE" : "ATOM_S516_B_ASH36";
        int delta = hidden ? -4 : -2;              // truth buff.costChange
        int expectedCost = hidden ? 0 : 2;         // 印价4 + delta，夹0：ASH36 4→2；7c45 4→0
        const int printedVeh = 4;
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx == null || ctx.IsOver) { E(fx + ": battle over/null ctx before setup"); yield break; }
        var def = FindCard(cardId); var defVeh = FindCard("ASH81"); var defInf = FindCard("ASH62"); var defTac = FindCard("AM47");
        if (def == null || defVeh == null || defInf == null || defTac == null) { E(fx + ": CardDatabase 缺真卡 " + cardId + "/ASH81/ASH62/AM47 ⇒ 如实中止"); yield break; }
        RaiseEnergy(ctx, me);
        int cleared = V11ClearMinions(ctx);
        string removedIds; int removedHand = V18ClearOwnHand(ctx, me, out removedIds);
        var ps = ctx.Players[me]; var os = ctx.Players[foe];
        var wMy = ps.Warlord; var wFoe = os.Warlord;
        if (wMy == null || wFoe == null) { E(fx + "_NOT_HIT_SETUP: 缺督军"); yield break; }
        int sTarget = BoardSlots.SlotOf(BoardSlots.Left, 0);   // 3：己方目标载具 ASH81 所在槽（回手后该槽空出）
        var targetUnit = V11InjectEnemyUnit(ctx, me, sTarget, defVeh);
        if (targetUnit == null || targetUnit.Instance == null) { E(fx + "_NOT_HIT_SETUP: 己方目标 ASH81 注入失败 slot=" + sTarget); yield break; }
        var targetInst = targetUnit.Instance;
        string targetUnit0 = V23Snap(targetUnit);
        // 希牌：另一份同名 ASH81 + 步兵 ASH62 + 战术 AM47 + 被测牌（最后 = engineHandIdx）。
        var instSame = AddToHand(ctx, me, defVeh);   // 同手同名另一份 ASH81（印4）
        var instInf = AddToHand(ctx, me, defInf);    // ASH62 步兵（印4）
        var instTac = AddToHand(ctx, me, defTac);    // AM47 战术（印3）
        var inst = AddToHand(ctx, me, def);          // 被测牌（印1）
        int engineHandIdx = HandIndexOf(ctx, me, inst);
        int e0 = ps.Energy, h0 = ps.Hand.Count, d0 = ps.Discard.Count, recBase = ps.HandEffectRecords.Count;
        int rngIdx0 = ctx.RandomNumbersIndex, evPlay = ctx.Events.Count, ownUnitsBefore = V15UnitCount(ctx, me), foeUnitsBefore = V15UnitCount(ctx, foe);
        int costSame0 = RuleCore.CostOf(ctx, me, instSame), costInf0 = RuleCore.CostOf(ctx, me, instInf), costTac0 = RuleCore.CostOf(ctx, me, instTac), costSelf0 = RuleCore.CostOf(ctx, me, inst);
        S516BAtom c0 = S516BAtomNow();
        bool prepOk = cleared >= 0 && wMy.IsAlive && wFoe.IsAlive && targetUnit.IsAlive && targetUnit.OwnerSeat == me && ReferenceEquals(ps.Board[sTarget], targetUnit) && targetInst != null && targetInst.Card != null && targetInst.Card.Id == "ASH81"
            && def.Cost == 1 && def.Targeted == 1 && def.CardType == 20 && string.Equals(def.Type, "tactic", StringComparison.OrdinalIgnoreCase) && !def.IsUnit
            && defVeh.Cost == printedVeh && defInf.Cost == 4 && defTac.Cost == 3
            && e0 == 20 && h0 == 4 && engineHandIdx == 3 && Gof72UiInHand(ctx, me, inst) && Gof72UiInHand(ctx, me, instSame) && Gof72UiInHand(ctx, me, instInf) && Gof72UiInHand(ctx, me, instTac)
            && costSame0 == 4 && costInf0 == 4 && costTac0 == 3 && costSelf0 == 1 && !instSame.Equals(targetInst) && instSame.Id != targetInst.Id
            && S516BPinCount(ctx, targetInst) == 0 && S516BPinCount(ctx, instSame) == 0 && S516BPinCount(ctx, instInf) == 0 && S516BPinCount(ctx, instTac) == 0 && S516BPinCount(ctx, inst) == 0;
        L(fx + " def: id=" + def.Id + " name=" + def.Name + " cost=" + def.Cost + " type=" + (def.Type ?? "?") + " isUnit=" + def.IsUnit + " cardType=" + def.CardType + " spellType=" + def.SpellType + " subtype=" + (def.Subtype ?? "null") + " faction=" + (def.Faction ?? "?") + " targeted=" + def.Targeted + " desc=" + (def.Desc ?? ""));
        L(fx + " parseReadOnly: " + S516BParseInfo(def));
        L(fx + " planReadOnly: " + V23Plan(def));
        L(fx + " setup: clearedMinions=" + cleared + " clearedOwnHand=" + removedHand + " targetSlot=" + sTarget + " targetUnit=ASH81#" + targetInst.Id + " prepOk=" + prepOk + " energyBeforePlay=" + e0 + " handIndex=" + engineHandIdx + " handCount=" + h0 + " turn=" + ctx.Turn + " active=" + ctx.Active);
        L(fx + " fixturePrep: ownHand=[" + S516BZoneIds(ps.Hand) + "] ownBoardTarget=ASH81#" + targetInst.Id + "@" + sTarget + " (only public V11InjectEnemyUnit/AddToHand prep; expectedDelta=" + delta + " expectedCost=" + expectedCost + ")");
        L(fx + " baselineSnaps: targetUnit[" + targetUnit0 + "] myWarlord[" + V23Snap(wMy) + "] foeWarlord[" + V23Snap(wFoe) + "]");
        if (engineHandIdx < 0) { E(fx + "_NOT_HIT_NO_ENGINE_HAND_INDEX: AddToHand(" + cardId + ") 后 Hand.IndexOf(inst)<0"); yield break; }
        L(fx + " play: card=" + cardId + " handIdx=" + engineHandIdx + " energy=" + e0 + " targetSlot=" + sTarget + " via=drv.SimulatePlay countersBefore[" + S516BAtomText(c0) + "]");
        int playCode = drv.SimulatePlay(engineHandIdx, sTarget);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        S516BAtom c1 = S516BAtomNow();
        int eAfter = ps.Energy, hAfter = ps.Hand.Count, dAfter = ps.Discard.Count, rngIdx1 = ctx.RandomNumbersIndex;
        bool castInHand = Gof72UiInHand(ctx, me, inst), castInDiscard = Gof72UiInDiscard(ctx, me, inst);
        int costPaid = e0 - eAfter;
        bool playOk = playCode == RuleCodes.OK;
        bool energyOk = e0 == 20 && costPaid == 1 && eAfter == 19;
        bool handLeftOk = h0 == 4 && hAfter == 4 && !castInHand;                         // −1 打出 +1 目标回手
        bool discardInfoOk = dAfter == d0 + 1 && castInDiscard;                          // ASH36 非 ephemeral：入弃牌；隐藏 ephemeral：只读诊断
        bool castCardModeOk = hidden || discardInfoOk;
        bool targetOnBoardAfter = S516BBoardHas(ctx, me, targetUnit);
        bool targetReturnedOk = Gof72UiInHand(ctx, me, targetInst) && !targetOnBoardAfter && !Gof72UiInDiscard(ctx, me, targetInst) && targetInst.Card != null && targetInst.Card.Id == "ASH81";
        bool ownUnitsOk = V15UnitCount(ctx, me) == ownUnitsBefore - 1 && FindOnBoard(ctx, me, cardId) == null;
        bool foeUnitsOk = V15UnitCount(ctx, foe) == foeUnitsBefore;
        int costReturned1 = RuleCore.CostOf(ctx, me, targetInst), costSame1 = RuleCore.CostOf(ctx, me, instSame), costInf1 = RuleCore.CostOf(ctx, me, instInf), costTac1 = RuleCore.CostOf(ctx, me, instTac);
        bool returnedCostOk = costReturned1 == expectedCost;
        bool sameNameOtherOk = costSame1 == printedVeh;
        bool othersCostOk = costInf1 == 4 && costTac1 == 3;
        bool printedOk = defVeh.Cost == printedVeh && defInf.Cost == 4 && defTac.Cost == 3 && RuleCore.CostOf(ctx, me, defVeh) == printedVeh && RuleCore.CostOf(ctx, me, defInf) == 4 && RuleCore.CostOf(ctx, me, defTac) == 3;
        bool pinReturnedOk = S516BStructuredPinOk(ctx, me, targetInst, delta);
        bool pinOthersZero = S516BPinCount(ctx, instSame) == 0 && S516BPinCount(ctx, instInf) == 0 && S516BPinCount(ctx, instTac) == 0 && S516BPinCount(ctx, inst) == 0 && S516BPinCount(ctx, targetInst) == 1;
        bool recordsUnchanged = ps.HandEffectRecords.Count == recBase;
        bool entriesZeroOk = targetInst.HandEffects.Count == 0 && instSame.HandEffects.Count == 0 && instInf.HandEffects.Count == 0 && instTac.HandEffects.Count == 0;
        bool rngSame = rngIdx1 == rngIdx0;
        // ── 计数：本帧 1 次、2 步、命中 2（Recall moved1 + Cost pinned1）、Pinned +1；Recall 行+1/目标+1/入手+1；其它帧与内核全零 ──
        bool ccDeltaOk = c1.CcRuns - c0.CcRuns == 1 && c1.CcSteps - c0.CcSteps == 2 && c1.CcHits - c0.CcHits == 2 && c1.CcDeclined - c0.CcDeclined == 0 && c1.CcDrift - c0.CcDrift == 0 && c1.CcPinned - c0.CcPinned == 1;
        bool recallDeltaOk = c1.RcRows - c0.RcRows == 1 && c1.RcTargets - c0.RcTargets == 1 && c1.RcLanded - c0.RcLanded == 1 && c1.RcOverflow - c0.RcOverflow == 0 && c1.RcDeckRandom - c0.RcDeckRandom == 0 && c1.RcDeckTop - c0.RcDeckTop == 0 && c1.RcDeckRolls - c0.RcDeckRolls == 0 && c1.RcSkipped - c0.RcSkipped == 0;
        bool drawZero = S516BDrawExpandedSame(c0, c1);
        bool utilityZero = S516BUtilitySame(c0, c1);
        bool mixZero = S516BMixSame(c0, c1);
        bool d2Zero = S516BD2CoreSame(c0, c1) && c1.D2Rolls == c0.D2Rolls;
        bool destroySame = S516BDestroySame(c0, c1);
        bool baseZero = S516BCoreZero(c0, c1);
        // ── 日志（产品 root=原子引擎[TacticCostChange]·<id>；step0 Recall → step1 Cost；fired=2；cardsPinned=1）──
        string root = "原子引擎[TacticCostChange]·" + cardId;
        string atomCast = AtomEngineEvents(ctx, evPlay);
        int rootLogs = V13Occurrences(atomCast, root);
        int step0Logs = V13Occurrences(atomCast, root + "·step0：ca140 recallToOwnerHand（LineA.Recall · ta30_chosen 点定单位");
        int step1Logs = V13Occurrences(atomCast, root + "·step1：「");
        string pinLine = "ca30 changeCost（ta30_chosen 回手后续 · 唯一落点 ctx.CostMods 按份钉该实例）⇒ 费用 " + delta + "（永久） · 现价 " + expectedCost + " / 印价 " + printedVeh;
        bool pinLogOk = atomCast.IndexOf(pinLine, StringComparison.Ordinal) >= 0;
        int moveLogs = V13Occurrences(atomCast, "唯一原语 DoReturn 实移 1/1 张");
        int summaryLogs = V13Occurrences(atomCast, root + "·tactic：trigger0_tactic_costchange_bulk");
        int firedLogs = V13Occurrences(atomCast, "fired=2）");
        bool finalCountsOk = atomCast.IndexOf("计数[runs=1 steps=2 hits=2 declined=0 drift=0 cardsPinned=1]", StringComparison.Ordinal) >= 0;
        bool atomTextOk = rootLogs > 0 && step0Logs == 1 && step1Logs == 1 && pinLogOk && moveLogs >= 1 && summaryLogs == 1 && firedLogs >= 1 && finalCountsOk;
        bool noLegacyLog = !V18HasEventText(ctx, evPlay, "战术卡：「") && V13Occurrences(atomCast, "lowercost") == 0;
        bool afterCastOk = prepOk && playOk && energyOk && handLeftOk && castCardModeOk && targetReturnedOk && ownUnitsOk && foeUnitsOk && returnedCostOk && sameNameOtherOk && othersCostOk && printedOk && pinReturnedOk && pinOthersZero && recordsUnchanged && entriesZeroOk && rngSame
            && ccDeltaOk && recallDeltaOk && drawZero && utilityZero && mixZero && d2Zero && destroySame && baseZero && atomTextOk && noLegacyLog;
        L(fx + "_AFTER_CAST_STATE targetInstInHand=" + Gof72UiInHand(ctx, me, targetInst) + " targetOnBoardAfter=" + targetOnBoardAfter + " hand=[" + S516BZoneIds(ps.Hand) + "] costs[target=" + S516BCostBrief(ctx, me, targetInst) + " sameNameOther=" + S516BCostBrief(ctx, me, instSame) + " inf=" + S516BCostBrief(ctx, me, instInf) + " tac=" + S516BCostBrief(ctx, me, instTac) + "] " + S516BModsBrief(ctx) + " recs0=" + ps.HandEffectRecords.Count);
        // ── 兄弟边界：把回手的那一张按原槽再真打出 —— 折后价真扣（ASH36 2 / 7c45 0）；既有 Tag 清点摘掉该份 pin、棋盘实例回印价 4；其它手牌不动 ──
        int replayCode = -999; bool replayOk = false; int eBeforeReplay = eAfter, eAfterReplay = eAfter, paidReplay = -1; bool placedOk = false, pinCleared = false, othersStillOk = false, boardCostRestored = false, framesFrozen = false, replayRngSame = false, replayHandOk = false; int costOnBoard = -1;
        S516BAtom c2 = S516BAtomNow();
        string replayState = "(skipped: afterCastOk=False)";
        if (afterCastOk)
        {
            int idxR = HandIndexOf(ctx, me, targetInst);
            int slotR = sTarget;
            eBeforeReplay = ps.Energy;
            replayCode = idxR >= 0 ? drv.SimulatePlay(idxR, slotR) : -999;
            RuleCore.PumpActionQueues(ctx);
            if (idxR >= 0) yield return new WaitForSeconds(1.5f);
            RuleCore.PumpActionQueues(ctx);
            c2 = S516BAtomNow();
            eAfterReplay = ps.Energy; paidReplay = eBeforeReplay - eAfterReplay;
            var placed = S516BFindBoardUnit(ctx, me, targetInst);
            placedOk = placed != null && placed.IsAlive && placed.Card != null && placed.Card.Id == "ASH81" && S516BBoardHas(ctx, me, placed);
            bool paidOk = replayCode == RuleCodes.OK && idxR >= 0 && paidReplay == expectedCost;
            replayHandOk = !Gof72UiInHand(ctx, me, targetInst) && Gof72UiInHand(ctx, me, instSame) && Gof72UiInHand(ctx, me, instInf) && Gof72UiInHand(ctx, me, instTac) && ps.Hand.Count == hAfter - 1;
            pinCleared = S516BPinCount(ctx, targetInst) == 0;
            costOnBoard = RuleCore.CostOf(ctx, me, targetInst);
            boardCostRestored = costOnBoard == printedVeh;
            othersStillOk = RuleCore.CostOf(ctx, me, instSame) == printedVeh && RuleCore.CostOf(ctx, me, instInf) == 4 && RuleCore.CostOf(ctx, me, instTac) == 3 && S516BPinCount(ctx, instSame) == 0 && S516BPinCount(ctx, instInf) == 0 && S516BPinCount(ctx, instTac) == 0
                && S516BStructuredPinOk(ctx, me, targetInst, delta) == false;
            framesFrozen = S516BAllNewFramesSame(c1, c2);
            replayRngSame = ctx.RandomNumbersIndex == rngIdx1;
            bool recStill = ps.HandEffectRecords.Count == recBase;
            replayOk = paidOk && placedOk && replayHandOk && pinCleared && boardCostRestored && othersStillOk && framesFrozen && replayRngSame && recStill;
            replayState = "replayCode=" + replayCode + " energy=" + eBeforeReplay + "→" + eAfterReplay + " paid=" + paidReplay + " expectedPaid=" + expectedCost + " placedOnBoard=" + placedOk + " costOnBoardAfter=" + costOnBoard + " pinCountAfter=" + S516BPinCount(ctx, targetInst) + " sameNameOtherCost=" + RuleCore.CostOf(ctx, me, instSame) + " infCost=" + RuleCore.CostOf(ctx, me, instInf) + " tacCost=" + RuleCore.CostOf(ctx, me, instTac) + " handCount=" + ps.Hand.Count + " recs0=" + ps.HandEffectRecords.Count;
        }
        bool afterPlayOk = afterCastOk && replayOk;
        bool fullOk = afterPlayOk;
        L(fx + "_AFTER_REPLAY " + replayState);
        L(fx + "_RESULT fixture=" + fx + " scenario=" + (hidden ? "MASTER_OF_MANOEUVRE_HIDDEN_EPHEMERAL_RECALL_ASH81_SAME_INSTANCE_COST_MINUS4_CLAMP0_THEN_REPLAY_FREE" : "FIRE_AND_FADE_RECALL_ASH81_SAME_INSTANCE_COST_MINUS2_THEN_REPLAY_PAYS2") + " card=" + cardId + " cardName=" + (def.Name ?? "?") + " cost=" + def.Cost + " type=" + (def.Type ?? "?") + " cardType=" + def.CardType + " spellType=" + def.SpellType + " subtype=" + (def.Subtype ?? "null") + " targeted=" + def.Targeted + " hidden=" + hidden + " ephemeral=" + (def.CardTraits != null && def.CardTraits.Count > 0) + " directSimulatePlay=1 simSlot=" + sTarget + " via=drv.SimulatePlay"
            + " countersBefore[" + S516BAtomText(c0) + "]"
            + " playCode=" + playCode + " energyBefore=" + e0 + " energyAfter=" + eAfter + " costPaid=" + costPaid + " handCountBefore=" + h0 + " handCountAfter=" + hAfter + " handAfterIds=(" + S516BZoneIds(ps.Hand) + ") discardBefore=" + d0 + " discardAfter=" + dAfter + " castCardInDiscard=" + castInDiscard + " castCardInHand=" + castInHand
            + " ownUnitsBefore=" + ownUnitsBefore + " ownUnitsAfter=" + V15UnitCount(ctx, me) + " foeUnitsBefore=" + foeUnitsBefore + " foeUnitsAfter=" + V15UnitCount(ctx, foe) + " castTacticOnBoard=" + (FindOnBoard(ctx, me, cardId) != null)
            + " targetCard=ASH81 targetInstId=" + targetInst.Id + " targetSlot=" + sTarget + " targetReturnedSameInstanceToHand=" + targetReturnedOk + " targetStillOnBoard=" + targetOnBoardAfter + " targetPrintedBefore=" + printedVeh + " targetCostBefore(unit)=" + printedVeh + " targetCostAfter=" + costReturned1 + " expectedDiscountedCost=" + expectedCost
            + " costSameNameOtherBefore=" + costSame0 + " costSameNameOtherAfter=" + costSame1 + " costASH62Before=" + costInf0 + " costASH62After=" + costInf1 + " costAM47Before=" + costTac0 + " costAM47After=" + costTac1 + " printedASH81After=" + RuleCore.CostOf(ctx, me, defVeh) + " printedASH62After=" + RuleCore.CostOf(ctx, me, defInf) + " printedAM47After=" + RuleCore.CostOf(ctx, me, defTac) + " castCardCostBefore=" + costSelf0
            + " structuredPinTag=" + RuleCore.StructuredCostBuffTag + " pinReturnedOk=" + pinReturnedOk + " pinOthersZero=" + pinOthersZero + " modsAfterCast[" + S516BModsBrief(ctx) + "] handEffectRecordsBeforeAfter=" + recBase + "/" + ps.HandEffectRecords.Count
            + " rngBeforeIdx=" + rngIdx0 + " rngAfterIdx=" + rngIdx1 + " rngSame=" + rngSame
            + " costChangeRunsDelta=" + (c1.CcRuns - c0.CcRuns) + " costChangeStepsDelta=" + (c1.CcSteps - c0.CcSteps) + " costChangeHitsDelta=" + (c1.CcHits - c0.CcHits) + " costChangeDeclinedDelta=" + (c1.CcDeclined - c0.CcDeclined) + " costChangeDriftDelta=" + (c1.CcDrift - c0.CcDrift) + " costChangeCardsPinnedDelta=" + (c1.CcPinned - c0.CcPinned)
            + " expectedCostChangeDelta=(runs+1,steps+2,hits+2=recall1+cost1,declined+0,drift+0,cardsPinned+1)"
            + " recallRowsDelta=" + (c1.RcRows - c0.RcRows) + " recallTargetsDelta=" + (c1.RcTargets - c0.RcTargets) + " recallHandLandedDelta=" + (c1.RcLanded - c0.RcLanded) + " recallHandOverflowDelta=" + (c1.RcOverflow - c0.RcOverflow) + " recallDeckRandomDelta=" + (c1.RcDeckRandom - c0.RcDeckRandom) + " recallDeckTopDelta=" + (c1.RcDeckTop - c0.RcDeckTop) + " recallDeckRollsDelta=" + (c1.RcDeckRolls - c0.RcDeckRolls) + " recallSkippedDelta=" + (c1.RcSkipped - c0.RcSkipped)
            + " expectedRecallDelta=(rows+1,targets+1,handLanded+1,others+0);drawExpandedAll0;utilityAll0;mixAll0;d2All0;destroyAll0;builtinV23Nine0;legacyLane0"
            + " atomText: rootLogs=" + rootLogs + " step0RecallLogs=" + step0Logs + " step1CostLogs=" + step1Logs + " pinLineOk=" + pinLogOk + " doReturnMovedLogs=" + moveLogs + " summaryLogs=" + summaryLogs + " fired2Logs=" + firedLogs + " finalCountsOk=" + finalCountsOk
            + " prepOk=" + prepOk + " playOk=" + playOk + " energyOk=" + energyOk + " handLeftOk=" + handLeftOk + " discardInfoOk=" + discardInfoOk + " castCardModeOk=" + castCardModeOk + " targetReturnedOk=" + targetReturnedOk + " ownUnitsOk=" + ownUnitsOk + " foeUnitsOk=" + foeUnitsOk + " returnedCostOk=" + returnedCostOk + " sameNameOtherOk=" + sameNameOtherOk + " othersCostOk=" + othersCostOk + " printedOk=" + printedOk + " pinReturnedOk=" + pinReturnedOk + " pinOthersZero=" + pinOthersZero + " recordsUnchanged=" + recordsUnchanged + " entriesZeroOk=" + entriesZeroOk + " rngSame=" + rngSame
            + " ccDeltaOk=" + ccDeltaOk + " recallDeltaOk=" + recallDeltaOk + " drawZero=" + drawZero + " utilityZero=" + utilityZero + " mixZero=" + mixZero + " d2Zero=" + d2Zero + " destroySame=" + destroySame + " baseZero=" + baseZero + " atomTextOk=" + atomTextOk + " noLegacyLog=" + noLegacyLog + " afterCastOk=" + afterCastOk
            + " REPLAY replayCode=" + replayCode + " replayEnergyBefore=" + eBeforeReplay + " replayEnergyAfter=" + eAfterReplay + " replayPaid=" + paidReplay + " replayExpectedPaid=" + expectedCost + " placedOk=" + placedOk + " replayHandOk=" + replayHandOk + " pinCleared=" + pinCleared + " costOnBoardAfter=" + costOnBoard + " boardCostRestored=" + boardCostRestored + " othersStillOk=" + othersStillOk + " framesFrozen=" + framesFrozen + " replayRngSame=" + replayRngSame + " replayOk=" + replayOk
            + " countersAfterCast[" + S516BAtomText(c1) + "] countersAfterReplay[" + S516BAtomText(c2) + "] deltaAfterCast[" + V23AtomDelta(c0.Base.V23, c1.Base.V23) + " || " + S516BAtomDeltaText(c0, c1) + "] deltaReplay[" + V23AtomDelta(c1.Base.V23, c2.Base.V23) + " || " + S516BAtomDeltaText(c1, c2) + "]"
            + " afterPlayOk=" + afterPlayOk + " fullOk=" + fullOk
            + " atomEventsAfterCast=[" + atomCast + "]"
            + " NOTE=" + (hidden ? "S516_B_MASTER_OF_MANOEUVRE_hidden_7c45_realHand_realSimulatePlay_ownSlot3_paid1_20to19_recallSameASH81Instance_4to0clamp_pinDelta-4_permanent_replayAtCost0_energy19to19_pinCleared_mods0" : "S516_B_ASH36_realHand_realSimulatePlay_ownSlot3_paid1_20to19_recallSameASH81Instance_4to2_otherSameNameStill4_pinDelta-2_permanent_replayAtCost2_energy19to17_pinCleared_mods0"));
        L(fx + " atomCountersTextAfter=" + S516BAtomText(S516BAtomNow()));
        L(fx + " boardAfter:" + AtomBoardSnap(ctx));
        L(fx + " events:" + EventsSince(ctx, evPlay));
    }

    // ════════════════════════════════════════════════════════════════════════════════════════════════════
    //  5) ATOM_S516_B_UM62 — Battlefield Supremacy（UM62 可见普通战术 4费 targeted=0）
    //     帧 TacticCostChange（Order=-20）：行0 TacticCostChange.BuffEffectCost（ca30 bt2 costChange −1 永久 · ta51 inHandAndDeck friendly includeMinions keywordFilter=10 Vehicle
    //     → 己方手牌 + 己方牌库逐张 CountEval.CardPoolCandidatePasses → ctx.CostMods 按份钉 #A/#B/#D）
    //     → 行1 LineA.DrawExpanded（ca0 pa10 ta65 inDeckFiltered friendly includeMinions keywordFilter=10 maxTargets=1 → 候选唯一载具 #D 不裁剪 → Dd2DrawSpecificInstance 同一实例入手）。
    //     摆盘（明示预备）：己方手牌 [ASH81#A, ASH81#B, ASH62(步), AM47(战术), UM62]；敌方手牌追加 ASH81 对照；己方牌库清空后 [底 deckVeh=ASH81#D, deckInf=ASH62, 顶 deckTac=AM47]（顶=列表末尾）。
    //     先验当刻：手牌两张+牌库唯一载具 4→3，步兵/战术不动，定向抽到 #D 仍 3；再验兄弟边界：真打出 #D 按折后 3 扣费（16→13）、其 pin 被既有清点摘除、手牌两张仍 3。
    // ════════════════════════════════════════════════════════════════════════════════════════════════════
    static IEnumerator RunS516BUm62(BattleDriver drv)
    {
        string fx = "ATOM_S516_B_UM62", cardId = S516BUm62Id;
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx == null || ctx.IsOver) { E(fx + ": battle over/null ctx before setup"); yield break; }
        var def = FindCard(cardId); var defVeh = FindCard("ASH81"); var defInf = FindCard("ASH62"); var defTac = FindCard("AM47");
        if (def == null || defVeh == null || defInf == null || defTac == null) { E(fx + ": CardDatabase 缺真卡 " + cardId + "/ASH81/ASH62/AM47 ⇒ 如实中止"); yield break; }
        RaiseEnergy(ctx, me);
        int cleared = V11ClearMinions(ctx);
        string removedIds; int removedHand = V18ClearOwnHand(ctx, me, out removedIds);
        var ps = ctx.Players[me]; var os = ctx.Players[foe];
        var wMy = ps.Warlord; var wFoe = os.Warlord;
        if (wMy == null || wFoe == null) { E(fx + "_NOT_HIT_SETUP: 缺督军"); yield break; }
        // 己方手牌真实例 + 敌方手牌载具对照 + 被测牌最后。
        var hA = AddToHand(ctx, me, defVeh);    // ASH81#A Vehicle 印4
        var hB = AddToHand(ctx, me, defVeh);    // ASH81#B Vehicle 印4
        var hInf = AddToHand(ctx, me, defInf);  // ASH62 Infantry 印4
        var hTac = AddToHand(ctx, me, defTac);  // AM47 tactic 印3
        var enemyVeh = AddToHand(ctx, foe, defVeh);   // 敌方手牌载具对照（只改己方，敌方应原价）
        var inst = AddToHand(ctx, me, def);     // UM62 被测 印4
        int engineHandIdx = HandIndexOf(ctx, me, inst);
        // 己方牌库明示预备（S514_F3 AM47 同口径：记录原牌库后 Clear + 真 CardInstance）：唯一载具放底，顶部两张非载具。
        int origDeckCount = ps.Deck.Count;
        ps.Deck.Clear();
        var deckVeh = ctx.NewInstance(defVeh);  // ASH81#D Vehicle 印4（唯一候选，放列表下标0=底）
        var deckInf = ctx.NewInstance(defInf);  // ASH62 Infantry 印4（诱饵）
        var deckTac = ctx.NewInstance(defTac);  // AM47 tactic 印3（诱饵，列表末尾=顶）
        ps.Deck.Add(deckVeh); ps.Deck.Add(deckInf); ps.Deck.Add(deckTac);
        var decoyRefs0 = new List<CardInstance> { deckInf, deckTac };
        // 基线读数
        int e0 = ps.Energy, h0 = ps.Hand.Count, d0 = ps.Discard.Count, deckN0 = ps.Deck.Count;
        int foeHand0 = os.Hand.Count, foeDeck0 = os.Deck.Count, foeDiscard0 = os.Discard.Count, recBase = ps.HandEffectRecords.Count, foeRecBase = os.HandEffectRecords.Count;
        int rngIdx0 = ctx.RandomNumbersIndex, evPlay = ctx.Events.Count, ownUnitsBefore = V15UnitCount(ctx, me), foeUnitsBefore = V15UnitCount(ctx, foe);
        int costA0 = RuleCore.CostOf(ctx, me, hA), costB0 = RuleCore.CostOf(ctx, me, hB), costInf0 = RuleCore.CostOf(ctx, me, hInf), costTac0 = RuleCore.CostOf(ctx, me, hTac), costSelf0 = RuleCore.CostOf(ctx, me, inst);
        int costEnemy0 = RuleCore.CostOf(ctx, foe, enemyVeh);
        int costDeckVeh0 = RuleCore.CostOf(ctx, me, deckVeh), costDeckInf0 = RuleCore.CostOf(ctx, me, deckInf), costDeckTac0 = RuleCore.CostOf(ctx, me, deckTac);
        S516BAtom c0 = S516BAtomNow();
        bool prepOk = cleared >= 0 && wMy.IsAlive && wFoe.IsAlive
            && def.Cost == 4 && def.CardType == 20 && def.Targeted == 0 && string.Equals(def.Type, "tactic", StringComparison.OrdinalIgnoreCase) && !def.IsUnit
            && defVeh.Cost == 4 && defInf.Cost == 4 && defTac.Cost == 3
            && e0 == 20 && h0 == 5 && engineHandIdx == 4 && deckN0 == 3
            && Gof72UiInHand(ctx, me, hA) && Gof72UiInHand(ctx, me, hB) && Gof72UiInHand(ctx, me, hInf) && Gof72UiInHand(ctx, me, hTac) && Gof72UiInHand(ctx, me, inst) && Gof72UiInHand(ctx, foe, enemyVeh)
            && costA0 == 4 && costB0 == 4 && costInf0 == 4 && costTac0 == 3 && costSelf0 == 4 && costEnemy0 == 4 && costDeckVeh0 == 4 && costDeckInf0 == 4 && costDeckTac0 == 3
            && S516BSameRefs(ps.Deck, new List<CardInstance> { deckVeh, deckInf, deckTac })
            && RuleCore.CostOf(ctx, me, defVeh) == 4 && RuleCore.CostOf(ctx, me, defInf) == 4 && RuleCore.CostOf(ctx, me, defTac) == 3
            && S516BPinCount(ctx, hA) == 0 && S516BPinCount(ctx, hB) == 0 && S516BPinCount(ctx, hInf) == 0 && S516BPinCount(ctx, hTac) == 0 && S516BPinCount(ctx, inst) == 0 && S516BPinCount(ctx, enemyVeh) == 0 && S516BPinCount(ctx, deckVeh) == 0 && S516BPinCount(ctx, deckInf) == 0 && S516BPinCount(ctx, deckTac) == 0
            && hA.Id != hB.Id && hA.Id != deckVeh.Id && hB.Id != deckVeh.Id && hA.HandEffects.Count == 0 && hB.HandEffects.Count == 0 && enemyVeh.HandEffects.Count == 0 && deckVeh.HandEffects.Count == 0;
        L(fx + " def: id=" + def.Id + " name=" + def.Name + " cost=" + def.Cost + " type=" + (def.Type ?? "?") + " isUnit=" + def.IsUnit + " cardType=" + def.CardType + " spellType=" + def.SpellType + " targeted=" + def.Targeted + " maxTargets=" + def.ChoicesMaxTargets + " desc=" + (def.Desc ?? ""));
        L(fx + " parseReadOnly: " + S516BParseInfo(def));
        L(fx + " planReadOnly: " + V23Plan(def));
        L(fx + " setup: clearedMinions=" + cleared + " clearedOwnHand=" + removedHand + " prepOk=" + prepOk + " energyBeforePlay=" + e0 + " handIndex=" + engineHandIdx + " handCount=" + h0 + " turn=" + ctx.Turn + " active=" + ctx.Active);
        L(fx + " fixturePrep: ownHand=[" + S516BZoneIds(ps.Hand) + "] foeHandAdded=ASH81#" + enemyVeh.Id + " ownDeck origCount=" + origDeckCount + " → replacedByRealInstances=[" + S516BZoneIds(ps.Deck) + "] (index0=bottom deckVeh, last=top deckTac; top=end; only Vehicle=deckVeh)");
        L(fx + " baselineCosts: handA[" + S516BCostBrief(ctx, me, hA) + "] handB[" + S516BCostBrief(ctx, me, hB) + "] handInf[" + S516BCostBrief(ctx, me, hInf) + "] handTac[" + S516BCostBrief(ctx, me, hTac) + "] handSelf[" + S516BCostBrief(ctx, me, inst) + "] enemyHand[" + S516BCostBrief(ctx, foe, enemyVeh) + "] deckVeh[" + S516BCostBrief(ctx, me, deckVeh) + "] deckInf[" + S516BCostBrief(ctx, me, deckInf) + "] deckTac[" + S516BCostBrief(ctx, me, deckTac) + "]");
        L(fx + " baselineSnaps: myWarlord[" + V23Snap(wMy) + "] foeWarlord[" + V23Snap(wFoe) + "]");
        if (engineHandIdx < 0) { E(fx + "_NOT_HIT_NO_ENGINE_HAND_INDEX: AddToHand(" + cardId + ") 后 Hand.IndexOf(inst)<0"); yield break; }
        L(fx + " play: card=" + cardId + " handIdx=" + engineHandIdx + " energy=" + e0 + " targetSlot=-1 via=drv.SimulatePlay countersBefore[" + S516BAtomText(c0) + "]");
        int playCode = drv.SimulatePlay(engineHandIdx, -1);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        S516BAtom c1 = S516BAtomNow();
        int eAfter = ps.Energy, hAfter = ps.Hand.Count, dAfter = ps.Discard.Count, rngIdx1 = ctx.RandomNumbersIndex;
        bool inHand = Gof72UiInHand(ctx, me, inst), inDiscard = Gof72UiInDiscard(ctx, me, inst);
        int costPaid = e0 - eAfter;
        bool playOk = playCode == RuleCodes.OK;
        bool energyOk = e0 == 20 && costPaid == 4 && eAfter == 16;
        bool castHandOk = h0 == 5 && hAfter == 5 && !inHand && inDiscard && dAfter == d0 + 1;   // 离手 −1、定向抽入手 +1
        bool castBoardOk = V15UnitCount(ctx, me) == ownUnitsBefore && V15UnitCount(ctx, foe) == foeUnitsBefore && FindOnBoard(ctx, me, cardId) == null;
        bool drawnInHand = Gof72UiInHand(ctx, me, deckVeh);
        bool drawnLeftDeck = !S516BHasInst(ps.Deck, deckVeh);
        bool drawnSameInstanceOk = drawnInHand && drawnLeftDeck;                                  // deckVeh 就是那条钉过费的同一对象引用
        bool deckDecoysOk = ps.Deck.Count == 2 && S516BSameRefs(ps.Deck, decoyRefs0);
        bool handMembersOk = Gof72UiInHand(ctx, me, hA) && Gof72UiInHand(ctx, me, hB) && Gof72UiInHand(ctx, me, hInf) && Gof72UiInHand(ctx, me, hTac) && drawnInHand;
        int costA1 = RuleCore.CostOf(ctx, me, hA), costB1 = RuleCore.CostOf(ctx, me, hB), costInf1 = RuleCore.CostOf(ctx, me, hInf), costTac1 = RuleCore.CostOf(ctx, me, hTac), costDrawn1 = RuleCore.CostOf(ctx, me, deckVeh);
        int costDeckInf1 = RuleCore.CostOf(ctx, me, deckInf), costDeckTac1 = RuleCore.CostOf(ctx, me, deckTac), costEnemy1 = RuleCore.CostOf(ctx, foe, enemyVeh);
        bool handCostsOk = costA1 == 3 && costB1 == 3 && costInf1 == 4 && costTac1 == 3;
        bool deckCostsOk = costDeckInf1 == 4 && costDeckTac1 == 3;
        bool drawnCostOk = costDrawn1 == 3;
        bool enemyOk = costEnemy1 == 4 && Gof72UiInHand(ctx, foe, enemyVeh) && enemyVeh.HandEffects.Count == 0 && S516BPinCount(ctx, enemyVeh) == 0 && os.Hand.Count == foeHand0 && os.Deck.Count == foeDeck0 && os.Discard.Count == foeDiscard0;
        bool printedOk = defVeh.Cost == 4 && defInf.Cost == 4 && defTac.Cost == 3 && RuleCore.CostOf(ctx, me, defVeh) == 4 && RuleCore.CostOf(ctx, me, defInf) == 4 && RuleCore.CostOf(ctx, me, defTac) == 3;
        bool pinA = S516BStructuredPinOk(ctx, me, hA, -1), pinB = S516BStructuredPinOk(ctx, me, hB, -1), pinD = S516BStructuredPinOk(ctx, me, deckVeh, -1);
        bool pinOthersZero = S516BPinCount(ctx, hInf) == 0 && S516BPinCount(ctx, hTac) == 0 && S516BPinCount(ctx, inst) == 0 && S516BPinCount(ctx, enemyVeh) == 0 && S516BPinCount(ctx, deckInf) == 0 && S516BPinCount(ctx, deckTac) == 0
            && S516BPinCount(ctx, hA) == 1 && S516BPinCount(ctx, hB) == 1 && S516BPinCount(ctx, deckVeh) == 1;
        bool recOk = ps.HandEffectRecords.Count == recBase && os.HandEffectRecords.Count == foeRecBase && hA.HandEffects.Count == 0 && hB.HandEffects.Count == 0 && deckVeh.HandEffects.Count == 0 && hInf.HandEffects.Count == 0 && hTac.HandEffects.Count == 0 && enemyVeh.HandEffects.Count == 0;
        bool rngSame = rngIdx1 == rngIdx0;
        // ── 计数 ──
        bool ccDeltaOk = c1.CcRuns - c0.CcRuns == 1 && c1.CcSteps - c0.CcSteps == 2 && c1.CcHits - c0.CcHits == 4 && c1.CcDeclined - c0.CcDeclined == 0 && c1.CcDrift - c0.CcDrift == 0 && c1.CcPinned - c0.CcPinned == 3;
        bool drawDeltaOk = c1.DrRows - c0.DrRows == 1 && c1.DrTutor - c0.DrTutor == 1 && c1.DrTop - c0.DrTop == 0;
        bool recallZero = S516BRecallSame(c0, c1);
        bool utilityZero = S516BUtilitySame(c0, c1);
        bool mixZero = S516BMixSame(c0, c1);
        bool d2Zero = S516BD2CoreSame(c0, c1) && c1.D2Rolls == c0.D2Rolls;
        bool destroySame = S516BDestroySame(c0, c1);
        bool baseZero = S516BCoreZero(c0, c1);
        // ── 日志：step0 成本钉 3 张（−1 永久，现价 3/印价 4）→ step1 定向抽 候选 1 · 选中 1 · 随机裁剪 0 → 同一实例入手 specific=True → fired=4 ──
        string root = "原子引擎[TacticCostChange]·UM62";
        string atomCast = AtomEngineEvents(ctx, evPlay);
        string mStep0 = root + "·step0：ca30 changeCost buffEffect bt2 costChange=-1（ta51 牌区域";
        string mStep1 = root + "·step1：ca0 drawCard（LineA.DrawExpanded · 定向抽 ta65 inDeckFiltered";
        int iStep0 = atomCast.IndexOf(mStep0, StringComparison.Ordinal);
        int iStep1 = atomCast.IndexOf(mStep1, StringComparison.Ordinal);
        int step0Logs = V13Occurrences(atomCast, mStep0);
        int step1Logs = V13Occurrences(atomCast, mStep1);
        int pinCardLogs = V13Occurrences(atomCast, "ca30 changeCost（ta51 牌区域 · ctx.CostMods 按份钉该实例）⇒ 费用 -1（永久） · 现价 3 / 印价 4");
        int pinSummaryLogs = V13Occurrences(atomCast, "⇒ 命中 3 张 · 钉费 3；计数[");
        int drawSummaryLogs = V13Occurrences(atomCast, "候选 1（includeMinions=1 includeSpells=0 keywordFilter=10 maxTargets=1）→ 选中 1 · 随机裁剪消耗 0 格");
        int dd2SummaryLogs = V13Occurrences(atomCast, "Dd2DrawSpecificInstance 成功 1/1 次");
        int specificLogs = V13Occurrences(atomCast, "进手牌（specific=True）");
        int summaryLogs = V13Occurrences(atomCast, root + "·tactic：trigger0_tactic_costchange_bulk");
        int firedLogs = V13Occurrences(atomCast, "fired=4）");
        bool finalCountsOk = atomCast.IndexOf("计数[runs=1 steps=2 hits=4 declined=0 drift=0 cardsPinned=3]", StringComparison.Ordinal) >= 0;
        bool atomTextOk = iStep0 >= 0 && iStep1 > iStep0 && step0Logs == 1 && step1Logs == 1 && pinCardLogs == 3 && pinSummaryLogs == 1 && drawSummaryLogs == 1 && dd2SummaryLogs == 1 && specificLogs == 1 && summaryLogs == 1 && firedLogs >= 1 && finalCountsOk;
        bool noLegacyLog = !V18HasEventText(ctx, evPlay, "战术卡：「") && V13Occurrences(atomCast, "lowercost") == 0;
        bool afterCastOk = prepOk && playOk && energyOk && castHandOk && castBoardOk && drawnSameInstanceOk && deckDecoysOk && handMembersOk && handCostsOk && deckCostsOk && drawnCostOk && enemyOk && printedOk && pinA && pinB && pinD && pinOthersZero && recOk && rngSame
            && ccDeltaOk && drawDeltaOk && recallZero && utilityZero && mixZero && d2Zero && destroySame && baseZero && atomTextOk && noLegacyLog;
        L(fx + "_AFTER_CAST_STATE hand=[" + S516BZoneIds(ps.Hand) + "] deck=[" + S516BZoneIds(ps.Deck) + "] costs[handA=" + S516BCostBrief(ctx, me, hA) + " handB=" + S516BCostBrief(ctx, me, hB) + " drawnDeckVeh=" + S516BCostBrief(ctx, me, deckVeh) + " inf=" + S516BCostBrief(ctx, me, hInf) + " tac=" + S516BCostBrief(ctx, me, hTac) + "] " + S516BModsBrief(ctx) + " printed[ASH81=" + RuleCore.CostOf(ctx, me, defVeh) + " ASH62=" + RuleCore.CostOf(ctx, me, defInf) + " AM47=" + RuleCore.CostOf(ctx, me, defTac) + "]");
        // ── 兄弟边界：真打出牌库定向抽到、仍带 −1 pin 的同一实例 #D → 折后真扣 3；该份 pin 被既有 Tag 清点摘除；手牌两张仍各 3 各留一条 pin ──
        int replayCode = -999; bool replayOk = false; int eBeforeReplay = eAfter, eAfterReplay = eAfter, paidReplay = -1; bool placedOk = false, pinDrawnCleared = false, pinABStill = false, replayHandOk = false, replayCostsOk = false, replayRngSame = false, framesFrozen = false, replayDeckOk = false, replayRecOk = false; int costOnBoard = -1;
        S516BAtom c2 = S516BAtomNow();
        string replayState = "(skipped: afterCastOk=False)";
        int costA2 = -1, costB2 = -1, costInf2 = -1, costTac2 = -1, costEnemy2 = -1, costDeckInf2 = -1, costDeckTac2 = -1;
        if (afterCastOk)
        {
            int idxD = HandIndexOf(ctx, me, deckVeh);
            int slotD = 0;
            eBeforeReplay = ps.Energy;
            replayCode = idxD >= 0 ? drv.SimulatePlay(idxD, slotD) : -999;
            RuleCore.PumpActionQueues(ctx);
            if (idxD >= 0) yield return new WaitForSeconds(1.5f);
            RuleCore.PumpActionQueues(ctx);
            c2 = S516BAtomNow();
            eAfterReplay = ps.Energy; paidReplay = eBeforeReplay - eAfterReplay;
            var placedD = S516BFindBoardUnit(ctx, me, deckVeh);
            placedOk = placedD != null && placedD.IsAlive && placedD.Card != null && placedD.Card.Id == "ASH81" && S516BBoardHas(ctx, me, placedD);
            bool paidOk = replayCode == RuleCodes.OK && idxD >= 0 && paidReplay == 3 && eAfterReplay == eBeforeReplay - 3 && eAfterReplay == 13;
            pinDrawnCleared = S516BPinCount(ctx, deckVeh) == 0;
            costOnBoard = RuleCore.CostOf(ctx, me, deckVeh);
            costA2 = RuleCore.CostOf(ctx, me, hA); costB2 = RuleCore.CostOf(ctx, me, hB); costInf2 = RuleCore.CostOf(ctx, me, hInf); costTac2 = RuleCore.CostOf(ctx, me, hTac); costEnemy2 = RuleCore.CostOf(ctx, foe, enemyVeh); costDeckInf2 = RuleCore.CostOf(ctx, me, deckInf); costDeckTac2 = RuleCore.CostOf(ctx, me, deckTac);
            pinABStill = S516BStructuredPinOk(ctx, me, hA, -1) && S516BStructuredPinOk(ctx, me, hB, -1) && S516BPinCount(ctx, hA) == 1 && S516BPinCount(ctx, hB) == 1;
            replayHandOk = Gof72UiInHand(ctx, me, hA) && Gof72UiInHand(ctx, me, hB) && Gof72UiInHand(ctx, me, hInf) && Gof72UiInHand(ctx, me, hTac) && !Gof72UiInHand(ctx, me, deckVeh) && ps.Hand.Count == 4;
            replayCostsOk = costA2 == 3 && costB2 == 3 && costInf2 == 4 && costTac2 == 3 && costEnemy2 == 4 && costDeckInf2 == 4 && costDeckTac2 == 3 && costOnBoard == 4 && RuleCore.CostOf(ctx, me, defVeh) == 4;
            replayDeckOk = ps.Deck.Count == 2 && S516BSameRefs(ps.Deck, decoyRefs0) && Gof72UiInHand(ctx, foe, enemyVeh) && os.Hand.Count == foeHand0 && os.Deck.Count == foeDeck0 && os.Discard.Count == foeDiscard0;
            replayRecOk = ps.HandEffectRecords.Count == recBase && os.HandEffectRecords.Count == foeRecBase && hA.HandEffects.Count == 0 && hB.HandEffects.Count == 0 && deckVeh.HandEffects.Count == 0;
            framesFrozen = S516BCostChangeSame(c1, c2) && S516BDrawExpandedSame(c1, c2) && S516BRecallSame(c1, c2) && S516BMixSame(c1, c2) && S516BD2CoreSame(c1, c2) && c2.D2Rolls == c1.D2Rolls && S516BDestroySame(c1, c2) && S516BUtilitySame(c1, c2);
            replayRngSame = ctx.RandomNumbersIndex == rngIdx1;
            replayOk = paidOk && placedOk && pinDrawnCleared && pinABStill && replayHandOk && replayCostsOk && replayDeckOk && replayRecOk && framesFrozen && replayRngSame;
            replayState = "replayCode=" + replayCode + " energy=" + eBeforeReplay + "→" + eAfterReplay + " paid=" + paidReplay + " expectedPaid=3 placedOnBoard=" + placedOk + " costOnBoardAfter=" + costOnBoard + " pinDrawnAfter=" + S516BPinCount(ctx, deckVeh) + " pinA=" + S516BPinCount(ctx, hA) + " pinB=" + S516BPinCount(ctx, hB) + " costA=" + costA2 + " costB=" + costB2 + " costInf=" + costInf2 + " costTac=" + costTac2 + " costEnemy=" + costEnemy2 + " costDeckInf=" + costDeckInf2 + " costDeckTac=" + costDeckTac2 + " handCount=" + ps.Hand.Count + " deck=[" + S516BZoneIds(ps.Deck) + "] modsAfterReplay[" + S516BModsBrief(ctx) + "]";
        }
        bool afterPlayOk = afterCastOk && replayOk;
        bool fullOk = afterPlayOk;
        L(fx + "_AFTER_REPLAY " + replayState);
        L(fx + "_RESULT fixture=" + fx + " scenario=UM62_COSTCHANGE_HAND_AND_DECK_VEHICLES_MINUS1_PERMANENT_THEN_TUTOR_SAME_VEHICLE_INSTANCE_REMAINS3_AND_REPLAY_PAYS3 card=" + cardId + " cardName=" + (def.Name ?? "?") + " cost=" + def.Cost + " type=" + (def.Type ?? "?") + " cardType=" + def.CardType + " targeted=" + def.Targeted + " maxTargets=" + def.ChoicesMaxTargets + " directSimulatePlay=1 simSlot=-1 via=drv.SimulatePlay"
            + " countersBefore[" + S516BAtomText(c0) + "]"
            + " playCode=" + playCode + " energyBefore=" + e0 + " energyAfter=" + eAfter + " costPaid=" + costPaid + " handCountBefore=" + h0 + " handCountAfter=" + hAfter + " handAfterIds=(" + S516BZoneIds(ps.Hand) + ") discardBefore=" + d0 + " discardAfter=" + dAfter + " castCardInDiscard=" + inDiscard + " castCardInHand=" + inHand
            + " ownUnitsBefore=" + ownUnitsBefore + " ownUnitsAfter=" + V15UnitCount(ctx, me) + " foeUnitsBefore=" + foeUnitsBefore + " foeUnitsAfter=" + V15UnitCount(ctx, foe) + " castTacticOnBoard=" + (FindOnBoard(ctx, me, cardId) != null)
            + " handA_ASH81_Before=" + costA0 + " After=" + costA1 + " handB_ASH81_Before=" + costB0 + " After=" + costB1 + " handASH62_Infantry_Before=" + costInf0 + " After=" + costInf1 + " handAM47_Tactic_Before=" + costTac0 + " After=" + costTac1 + " castUM62_Before=" + costSelf0
            + " deckVehId=" + deckVeh.Id + " deckVeh_Before=" + costDeckVeh0 + " deckVeh_AfterTutor=" + costDrawn1 + " deckInfId=" + deckInf.Id + " deckInf_Before=" + costDeckInf0 + " After=" + costDeckInf1 + " deckTacId=" + deckTac.Id + " deckTac_Before=" + costDeckTac0 + " After=" + costDeckTac1
            + " drawnSameInstanceInHand=" + drawnSameInstanceOk + " drewOnlyVehicleNotTopDecoy=" + (drawnInHand && S516BSameRefs(ps.Deck, decoyRefs0)) + " ownDeckBeforeAfter=" + deckN0 + "/" + ps.Deck.Count + " printedASH81After=" + RuleCore.CostOf(ctx, me, defVeh) + " printedASH62After=" + RuleCore.CostOf(ctx, me, defInf) + " printedAM47After=" + RuleCore.CostOf(ctx, me, defTac)
            + " enemyHandASH81_Before=" + costEnemy0 + " After=" + costEnemy1 + " stillInEnemyHand=" + Gof72UiInHand(ctx, foe, enemyVeh) + " enemyPin=" + S516BPinCount(ctx, enemyVeh) + " enemyHandDeckDiscardBefore=" + foeHand0 + "/" + foeDeck0 + "/" + foeDiscard0 + " After=" + os.Hand.Count + "/" + os.Deck.Count + "/" + os.Discard.Count
            + " structuredPinTag=" + RuleCore.StructuredCostBuffTag + " pinA=" + pinA + " pinB=" + pinB + " pinDrawnDeckVeh=" + pinD + " pinOthersZero=" + pinOthersZero + " handEffectRecordsBeforeAfter=" + recBase + "/" + ps.HandEffectRecords.Count + " foeHandEffectRecordsBeforeAfter=" + foeRecBase + "/" + os.HandEffectRecords.Count
            + " modsAfterCast[" + S516BModsBrief(ctx) + "]"
            + " rngBeforeIdx=" + rngIdx0 + " rngAfterIdx=" + rngIdx1 + " rngSame=" + rngSame
            + " costChangeRunsDelta=" + (c1.CcRuns - c0.CcRuns) + " costChangeStepsDelta=" + (c1.CcSteps - c0.CcSteps) + " costChangeHitsDelta=" + (c1.CcHits - c0.CcHits) + " costChangeDeclinedDelta=" + (c1.CcDeclined - c0.CcDeclined) + " costChangeDriftDelta=" + (c1.CcDrift - c0.CcDrift) + " costChangeCardsPinnedDelta=" + (c1.CcPinned - c0.CcPinned)
            + " expectedCostChangeDelta=(runs+1,steps+2,hits+4=pin3+draw1,declined+0,drift+0,cardsPinned+3)"
            + " drawExpandedRowsDelta=" + (c1.DrRows - c0.DrRows) + " drawExpandedTopDrawsDelta=" + (c1.DrTop - c0.DrTop) + " drawExpandedTutorDrawsDelta=" + (c1.DrTutor - c0.DrTutor) + " expectedDrawExpandedDelta=(rows+1,tutorDraws+1,topDraws+0);recallAll0;utilityAll0;mixAll0;d2All0;destroyAll0;builtinV23Nine0;legacyLane0"
            + " atomText: step0CostLogIdx=" + iStep0 + " step1DrawLogIdx=" + iStep1 + " step0Logs=" + step0Logs + " step1Logs=" + step1Logs + " pinCardLogs=" + pinCardLogs + " pinSummaryLogs=" + pinSummaryLogs + " drawSummaryLogs=" + drawSummaryLogs + " dd2SummaryLogs=" + dd2SummaryLogs + " specificLogs=" + specificLogs + " summaryLogs=" + summaryLogs + " fired4Logs=" + firedLogs + " finalCountsOk=" + finalCountsOk
            + " prepOk=" + prepOk + " playOk=" + playOk + " energyOk=" + energyOk + " castHandOk=" + castHandOk + " castBoardOk=" + castBoardOk + " drawnSameInstanceOk=" + drawnSameInstanceOk + " deckDecoysOk=" + deckDecoysOk + " handMembersOk=" + handMembersOk + " handCostsOk=" + handCostsOk + " deckCostsOk=" + deckCostsOk + " drawnCostOk=" + drawnCostOk + " enemyOk=" + enemyOk + " printedOk=" + printedOk + " pinA=" + pinA + " pinB=" + pinB + " pinD=" + pinD + " pinOthersZero=" + pinOthersZero + " recOk=" + recOk + " rngSame=" + rngSame
            + " ccDeltaOk=" + ccDeltaOk + " drawDeltaOk=" + drawDeltaOk + " recallZero=" + recallZero + " utilityZero=" + utilityZero + " mixZero=" + mixZero + " d2Zero=" + d2Zero + " destroySame=" + destroySame + " baseZero=" + baseZero + " atomTextOk=" + atomTextOk + " noLegacyLog=" + noLegacyLog + " afterCastOk=" + afterCastOk
            + " REPLAY replayCode=" + replayCode + " replayEnergyBefore=" + eBeforeReplay + " replayEnergyAfter=" + eAfterReplay + " replayPaid=" + paidReplay + " replayExpectedPaid=3 placedOk=" + placedOk + " pinDrawnCleared=" + pinDrawnCleared + " pinABStill=" + pinABStill + " costOnBoardAfter=" + costOnBoard + " costA=" + costA2 + " costB=" + costB2 + " costInf=" + costInf2 + " costTac=" + costTac2 + " costEnemy=" + costEnemy2 + " replayHandOk=" + replayHandOk + " replayCostsOk=" + replayCostsOk + " replayDeckOk=" + replayDeckOk + " replayRecOk=" + replayRecOk + " framesFrozen=" + framesFrozen + " replayRngSame=" + replayRngSame + " replayOk=" + replayOk
            + " countersAfterCast[" + S516BAtomText(c1) + "] countersAfterReplay[" + S516BAtomText(c2) + "] deltaAfterCast[" + V23AtomDelta(c0.Base.V23, c1.Base.V23) + " || " + S516BAtomDeltaText(c0, c1) + "] deltaReplay[" + V23AtomDelta(c1.Base.V23, c2.Base.V23) + " || " + S516BAtomDeltaText(c1, c2) + "]"
            + " afterPlayOk=" + afterPlayOk + " fullOk=" + fullOk
            + " atomEventsAfterCast=[" + atomCast + "]"
            + " NOTE=S516_B_UM62_realHand_realSimulatePlay_idx-1_paid4_20to16_ownHandASH81x2_4to3_deckUniqueASH81_tutoredSameInstanceRemains3_infantryASH62_and_tacticAM47_and_enemyUntouched_pin3_deltaMinus1_permanent_then_replayDeckVehPaid3_16to13_pinSwept_handTwoStill3");
        L(fx + " atomCountersTextAfter=" + S516BAtomText(S516BAtomNow()));
        L(fx + " boardAfter:" + AtomBoardSnap(ctx));
        L(fx + " events:" + EventsSince(ctx, evPlay));
    }

    // ════════════════════════════════════════════════════════════════════════════════════════════════════
    //  6) ATOM_S516_B_GOF53_LIMITED — Extractor Rig（Vehicle −2 · 限次 1/1）
    //  7) ATOM_S516_B_SOR61_LIMITED — Guidance of the Saints（Infantry −2 · 限次 1/1）
    //     s515 handbufffix R1/R1b 的 Player L2：①真打防御牌当刻只折己方合格手牌（敌方合格对照原价）；②打出第一只吃折价部队（真扣 2）→ 次数耗尽：
    //     记录/条目/该记录钉出的 tagged CostMod 同步消失，第二只显示价立刻回印价 3；③之后新抽到的合格牌不再折价（原价 4、无条目无 pin）；④再打第二只为原价 3（旧 bug 此处实扣 1）。
    //     全程敌方合格手牌原价 4、无 HandEffects、无 pin。四阶段同一自然局顺序动作；只读 ForTest/状态/events；不直调内部执行体。
    // ════════════════════════════════════════════════════════════════════════════════════════════════════
    static IEnumerator RunS516BGof53Limited(BattleDriver drv) { return S516BRunHandBuffLimited(drv, true); }
    static IEnumerator RunS516BSor61Limited(BattleDriver drv) { return S516BRunHandBuffLimited(drv, false); }

    static IEnumerator S516BRunHandBuffLimited(BattleDriver drv, bool isGof)
    {
        bool gof = isGof;
        string cardId = gof ? "GOF53" : "SOR61";
        string fx = gof ? "ATOM_S516_B_GOF53_LIMITED" : "ATOM_S516_B_SOR61_LIMITED";
        int kwExpected = gof ? 10 : 5;   // GOF53 Vehicle(10) / SOR61 Infantry(5)
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx == null || ctx.IsOver) { E(fx + ": battle over/null ctx before setup"); yield break; }
        var def = FindCard(cardId);
        var defA = FindCard(gof ? "ASH81" : "ASH62");       // 第一只合格部队：印 4（GOF53 Vehicle ASH81 / SOR61 Infantry ASH62）
        var defB = FindCard(gof ? "ASH65" : "AM12");        // 第二只合格部队：印 3（GOF53 Vehicle ASH65 / SOR61 Infantry AM12）
        var defOff = FindCard(gof ? "ASH62" : "ASH81");     // 己方非目标对照：GOF53 步兵 ASH62(4) / SOR61 载具 ASH81(4)
        var defTac = FindCard("AM47");                      // 己方战术对照 AM47(3)
        var defEnemy = FindCard(gof ? "ASH81" : "ASH62");   // 敌方合格手牌对照：GOF53 载具 ASH81(4) / SOR61 步兵 ASH62(4)
        if (def == null || defA == null || defB == null || defOff == null || defTac == null || defEnemy == null) { E(fx + ": CardDatabase 缺真卡 " + cardId + "/ASH81/ASH65/ASH62/AM12/AM47 ⇒ 如实中止"); yield break; }
        RaiseEnergy(ctx, me);
        int cleared = V11ClearMinions(ctx);
        string removedIds; int removedHand = V18ClearOwnHand(ctx, me, out removedIds);
        var ps = ctx.Players[me]; var os = ctx.Players[foe];
        var wMy = ps.Warlord; var wFoe = os.Warlord;
        if (wMy == null || wFoe == null) { E(fx + "_NOT_HIT_SETUP: 缺督军"); yield break; }
        // 明示预备：真卡实例入手。己方正例在前、被测防御牌最后；敌方追加一张「合格」载具/步兵作 R1b 侧别对照。
        var cA = AddToHand(ctx, me, defA);
        var cB = AddToHand(ctx, me, defB);
        var cOff = AddToHand(ctx, me, defOff);
        var cTac = AddToHand(ctx, me, defTac);
        var cEnemy = AddToHand(ctx, foe, defEnemy);
        var inst = AddToHand(ctx, me, def);
        int engineHandIdx = HandIndexOf(ctx, me, inst);
        var baseRecIds = S516BRecIds(ps.HandEffectRecords);
        int recBase = ps.HandEffectRecords.Count, foeRecBase = os.HandEffectRecords.Count, tagBase = S516BHandBuffTaggedTotal(ctx);
        int e0 = ps.Energy, h0 = ps.Hand.Count, d0 = ps.Discard.Count, deck0 = ps.Deck.Count;
        int foeHand0 = os.Hand.Count, foeDeck0 = os.Deck.Count, foeDiscard0 = os.Discard.Count;
        int costA0 = RuleCore.CostOf(ctx, me, cA), costB0 = RuleCore.CostOf(ctx, me, cB), costOff0 = RuleCore.CostOf(ctx, me, cOff), costTac0 = RuleCore.CostOf(ctx, me, cTac), costSelf0 = RuleCore.CostOf(ctx, me, inst), costEnemy0 = RuleCore.CostOf(ctx, foe, cEnemy);
        int rngIdx0 = ctx.RandomNumbersIndex, evPlay = ctx.Events.Count, ownUnitsBefore = V15UnitCount(ctx, me), foeUnitsBefore = V15UnitCount(ctx, foe);
        S516BAtom c0 = S516BAtomNow();
        bool prepOk = cleared >= 0 && wMy.IsAlive && wFoe.IsAlive
            && def.Cost == 0 && def.CardType == 20 && def.Targeted == 0 && string.Equals(def.Type, "defence", StringComparison.OrdinalIgnoreCase)
            && defA.Cost == 4 && defB.Cost == 3 && defOff.Cost == 4 && defTac.Cost == 3 && defEnemy.Cost == 4
            && e0 == 20 && h0 == 5 && engineHandIdx == 4 && Gof72UiInHand(ctx, me, inst)
            && costA0 == 4 && costB0 == 3 && costOff0 == 4 && costTac0 == 3 && costSelf0 == 0 && costEnemy0 == 4
            && Gof72UiInHand(ctx, me, cA) && Gof72UiInHand(ctx, me, cB) && Gof72UiInHand(ctx, me, cOff) && Gof72UiInHand(ctx, me, cTac) && Gof72UiInHand(ctx, foe, cEnemy)
            && RuleCore.CostOf(ctx, me, defA) == 4 && RuleCore.CostOf(ctx, me, defB) == 3 && RuleCore.CostOf(ctx, me, defOff) == 4 && RuleCore.CostOf(ctx, me, defTac) == 3 && RuleCore.CostOf(ctx, foe, defEnemy) == 4
            && S516BPinCount(ctx, cA) == 0 && S516BPinCount(ctx, cB) == 0 && S516BPinCount(ctx, cOff) == 0 && S516BPinCount(ctx, cTac) == 0 && S516BPinCount(ctx, inst) == 0 && S516BPinCount(ctx, cEnemy) == 0
            && cA.HandEffects.Count == 0 && cB.HandEffects.Count == 0 && cOff.HandEffects.Count == 0 && cTac.HandEffects.Count == 0 && cEnemy.HandEffects.Count == 0 && cA.Id != cB.Id && tagBase >= 0;
        L(fx + " def: id=" + def.Id + " name=" + def.Name + " cost=" + def.Cost + " type=" + (def.Type ?? "?") + " isUnit=" + def.IsUnit + " cardType=" + def.CardType + " spellType=" + def.SpellType + " subtype=" + (def.Subtype ?? "null") + " targeted=" + def.Targeted + " desc=" + (def.Desc ?? ""));
        L(fx + " setup: clearedMinions=" + cleared + " clearedOwnHand=" + removedHand + " keywordFilterExpected=" + kwExpected + " prepOk=" + prepOk + " energyBeforePlay=" + e0 + "/" + ps.MaxEnergy + " handIndex=" + engineHandIdx + " handCount=" + h0 + " turn=" + ctx.Turn + " active=" + ctx.Active + " recBase=" + recBase + " foeRecBase=" + foeRecBase + " tagBase=" + tagBase);
        L(fx + " fixturePrep: ownHand=[" + S516BZoneIds(ps.Hand) + "] roleA(first discounted)=" + defA.Id + "#" + cA.Id + " roleB(second eligible)=" + defB.Id + "#" + cB.Id + " off=" + defOff.Id + "#" + cOff.Id + " tac=AM47#" + cTac.Id + " foeWitness(qualifying)=" + defEnemy.Id + "#" + cEnemy.Id + " (all real CardInstances via AddToHand; real CardDefs via FindCard)");
        L(fx + " baselineCosts: ownA[" + S516BCostBrief(ctx, me, cA) + "] ownB[" + S516BCostBrief(ctx, me, cB) + "] ownOff[" + S516BCostBrief(ctx, me, cOff) + "] ownTac[" + S516BCostBrief(ctx, me, cTac) + "] self[" + S516BCostBrief(ctx, me, inst) + "] enemyWitness[" + S516BCostBrief(ctx, foe, cEnemy) + "] printed[A=" + RuleCore.CostOf(ctx, me, defA) + " B=" + RuleCore.CostOf(ctx, me, defB) + " off=" + RuleCore.CostOf(ctx, me, defOff) + " tac=" + RuleCore.CostOf(ctx, me, defTac) + " enemy=" + RuleCore.CostOf(ctx, foe, defEnemy) + "]");
        L(fx + " baselineSnaps: myWarlord[" + V23Snap(wMy) + "] foeWarlord[" + V23Snap(wFoe) + "] " + S516BRecsBrief(ctx, me));
        if (engineHandIdx < 0) { E(fx + "_NOT_HIT_NO_ENGINE_HAND_INDEX: AddToHand(" + cardId + ") 后 Hand.IndexOf(inst)<0"); yield break; }
        L(fx + " play: card=" + cardId + " handIdx=" + engineHandIdx + " energy=" + e0 + " targetSlot=-1 via=drv.SimulatePlay countersBefore[" + S516BAtomText(c0) + "]");

        // ── 阶段①：自然打出防御牌（真 PlayTactic → TacticUtility.HandBuffCost → 唯一原语 RunHandBuffRowOfEnchantment）──
        int playCode = drv.SimulatePlay(engineHandIdx, -1);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        S516BAtom c1 = S516BAtomNow();
        int e1 = ps.Energy, h1 = ps.Hand.Count, d1 = ps.Discard.Count, rng1 = ctx.RandomNumbersIndex;
        bool castInHand = Gof72UiInHand(ctx, me, inst), castInDiscard = Gof72UiInDiscard(ctx, me, inst);
        int paidCast = e0 - e1;
        bool castPlayOk = playCode == RuleCodes.OK;
        bool castEnergyOk = paidCast == 0 && e1 == e0 && e0 == 20;
        bool castHandOk = h1 == 4 && !castInHand && castInDiscard && d1 == d0 + 1 && FindOnBoard(ctx, me, cardId) == null && Gof72UiInHand(ctx, me, cA) && Gof72UiInHand(ctx, me, cB) && Gof72UiInHand(ctx, me, cOff) && Gof72UiInHand(ctx, me, cTac) && Gof72UiInHand(ctx, foe, cEnemy);
        bool castBoardOk = V15UnitCount(ctx, me) == ownUnitsBefore && V15UnitCount(ctx, foe) == foeUnitsBefore && os.Hand.Count == foeHand0 && os.Deck.Count == foeDeck0 && os.Discard.Count == foeDiscard0;
        int costA1 = RuleCore.CostOf(ctx, me, cA), costB1 = RuleCore.CostOf(ctx, me, cB), costOff1 = RuleCore.CostOf(ctx, me, cOff), costTac1 = RuleCore.CostOf(ctx, me, cTac), costEnemy1 = RuleCore.CostOf(ctx, foe, cEnemy);
        bool castCostsOk = costA1 == 2 && costB1 == 1 && costOff1 == 4 && costTac1 == 3 && costEnemy1 == 4 && defA.Cost == 4 && defB.Cost == 3 && defOff.Cost == 4 && defTac.Cost == 3 && defEnemy.Cost == 4;
        bool castPrintedOk = RuleCore.CostOf(ctx, me, defA) == 4 && RuleCore.CostOf(ctx, me, defB) == 3 && RuleCore.CostOf(ctx, me, defOff) == 4 && RuleCore.CostOf(ctx, me, defTac) == 3 && RuleCore.CostOf(ctx, foe, defEnemy) == 4;
        var newRecs = S516BNewRecords(ps.HandEffectRecords, baseRecIds);
        CardInstance.HandEffect rec = newRecs.Count == 1 ? newRecs[0] : null;
        int rid = rec != null ? rec.RecordId : -1;
        bool recOk = rec != null && newRecs.Count == 1 && rec.Op == null && rec.Spec != null && rec.Spec.BuffType == 2 && rec.Spec.CostChange == -2 && rec.Spec.LimitedUses == 1 && rec.Spec.NumberOfUses == 1
            && rec.Uses != null && rec.Uses.Limited && rec.Uses.Left == 1 && rec.Uses.Max == 1 && rec.CasterSide == me && rec.Expire == CardInstance.HandBuffExpiry.Never && rec.ExpireTurn == 0;
        string recTag = rid > 0 ? (RuleCore.HandBuffCostTagPrefix + rid) : null;
        int ownedA = S516BOwnedByRecord(ctx, rid, cA.Id, -2, -1, me), ownedB = S516BOwnedByRecord(ctx, rid, cB.Id, -2, -1, me);
        int taggedAfterCast = S516BHandBuffTaggedTotal(ctx);
        bool castModsOk = recTag != null && taggedAfterCast - tagBase == 2 && S516BCountByTag(ctx, recTag) == 2 && ownedA == 1 && ownedB == 1 && S516BPinCount(ctx, cA) == 1 && S516BPinCount(ctx, cB) == 1
            && S516BPinCount(ctx, cOff) == 0 && S516BPinCount(ctx, cTac) == 0 && S516BPinCount(ctx, inst) == 0 && S516BPinCount(ctx, cEnemy) == 0;
        bool castEntriesOk = rec != null && cA.HandEffects.Count == 1 && cB.HandEffects.Count == 1 && ReferenceEquals(cA.HandEffects[0], rec) && ReferenceEquals(cB.HandEffects[0], rec) && cOff.HandEffects.Count == 0 && cTac.HandEffects.Count == 0 && cEnemy.HandEffects.Count == 0;
        bool enemyCastOk = costEnemy1 == 4 && Gof72UiInHand(ctx, foe, cEnemy) && cEnemy.HandEffects.Count == 0 && S516BPinCount(ctx, cEnemy) == 0 && os.HandEffectRecords.Count == foeRecBase + 1;   // pa=0 原版两手各登记记录；敌方那条不命中任何牌（死记录）
        bool castUtilityOk = c1.UtRuns - c0.UtRuns == 1 && c1.UtSteps - c0.UtSteps == 1 && c1.UtHits - c0.UtHits == 2 && c1.UtDeclined - c0.UtDeclined == 0 && c1.UtDrift - c0.UtDrift == 0 && c1.UtReset - c0.UtReset == 0 && c1.UtHandBuff - c0.UtHandBuff == 2;
        bool castOthersZero = S516BMixSame(c0, c1) && S516BD2CoreSame(c0, c1) && c1.D2Rolls == c0.D2Rolls && S516BDestroySame(c0, c1) && S516BRecallSame(c0, c1) && S516BCostChangeSame(c0, c1) && S516BDrawExpandedSame(c0, c1);
        bool castBaseZero = S516BCoreZero(c0, c1);
        bool castRngSame = rng1 == rngIdx0;
        string atomCast = AtomEngineEvents(ctx, evPlay);
        int tuLogs = V13Occurrences(atomCast, "原子引擎[TacticUtilityBulk]");
        int tuRootLogs = V13Occurrences(atomCast, "原子引擎[TacticUtilityBulk]·" + cardId);
        int tuSummaryLogs = V13Occurrences(atomCast, "原子引擎[TacticUtilityBulk]·" + cardId + "·tactic：trigger0_tactic_utility_bulk");
        int rowComposerLogs = V13Occurrences(atomCast, "原子引擎[RowComposer]");
        bool castAtomTextOk = tuLogs > 0 && tuRootLogs > 0 && tuSummaryLogs == 1 && rowComposerLogs == 0
            && atomCast.IndexOf("TacticUtility.HandBuffCost", StringComparison.Ordinal) >= 0
            && atomCast.IndexOf("changeCost=-2", StringComparison.Ordinal) >= 0
            && atomCast.IndexOf("keywordFilter=" + kwExpected, StringComparison.Ordinal) >= 0
            && atomCast.IndexOf("limitedUses/numberOfUses=1/1", StringComparison.Ordinal) >= 0
            && atomCast.IndexOf("落到手牌 2 张", StringComparison.Ordinal) >= 0
            && atomCast.IndexOf("fired=2", StringComparison.Ordinal) >= 0
            && atomCast.IndexOf(cardId, StringComparison.Ordinal) >= 0;
        bool noLegacyLog = !V18HasEventText(ctx, evPlay, "战术卡：「") && V13Occurrences(atomCast, "lowercost") == 0;
        bool castOk = prepOk && castPlayOk && castEnergyOk && castHandOk && castBoardOk && castCostsOk && castPrintedOk && recOk && castModsOk && castEntriesOk && enemyCastOk && castUtilityOk && castOthersZero && castBaseZero && castRngSame && castAtomTextOk && noLegacyLog;
        L(fx + "_AFTER_CAST playCode=" + playCode + " energy=" + e0 + "→" + e1 + " paid=" + paidCast + " handCount=" + h0 + "→" + h1 + " hand=[" + S516BZoneIds(ps.Hand) + "] discard=" + d0 + "→" + d1 + " costs[ownA=" + S516BCostBrief(ctx, me, cA) + " ownB=" + S516BCostBrief(ctx, me, cB) + " ownOff=" + S516BCostBrief(ctx, me, cOff) + " ownTac=" + S516BCostBrief(ctx, me, cTac) + " enemyWitness=" + S516BCostBrief(ctx, foe, cEnemy) + "]");
        L(fx + "_AFTER_CAST_MODS recBase=" + recBase + " recNow=" + ps.HandEffectRecords.Count + " foeRecBase=" + foeRecBase + " foeRecNow=" + os.HandEffectRecords.Count + " newRecs=" + newRecs.Count + " rec={" + S516BRecBrief(rec) + "} recTag=" + (recTag ?? "null") + " taggedTotalBase=" + tagBase + " taggedTotalNow=" + taggedAfterCast + " ownedA=" + ownedA + " ownedB=" + ownedB + " " + S516BModsBrief(ctx));
        L(fx + "_AFTER_CAST_RECS " + S516BRecsBrief(ctx, me) + " || " + S516BRecsBrief(ctx, foe));

        // ── 阶段②：打出第一只吃折价的合格部队 #A（自然部队出牌，真扣折后 2）→ 次数耗尽，第二只 #B 回印价 3，记录/条目/tagged CostMod 同步消失 ──
        int slotA = 0, slotB = 1;
        int idxA = HandIndexOf(ctx, me, cA);
        int eFirst0 = e1;
        int evFirst = ctx.Events.Count;
        int codeA = idxA >= 0 ? drv.SimulatePlay(idxA, slotA) : -999;
        RuleCore.PumpActionQueues(ctx);
        if (idxA >= 0) yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        S516BAtom c2 = S516BAtomNow();
        int eFirst1 = ps.Energy, hFirst1 = ps.Hand.Count, rngFirst1 = ctx.RandomNumbersIndex;
        int paidFirst = eFirst0 - eFirst1;
        var placedA = S516BFindBoardUnit(ctx, me, cA);
        int costAOnBoard = RuleCore.CostOf(ctx, me, cA);
        int costB2 = RuleCore.CostOf(ctx, me, cB), costOff2 = RuleCore.CostOf(ctx, me, cOff), costTac2 = RuleCore.CostOf(ctx, me, cTac), costEnemy2 = RuleCore.CostOf(ctx, foe, cEnemy);
        int taggedAfterFirst = S516BHandBuffTaggedTotal(ctx), recsAfterFirst = ps.HandEffectRecords.Count;
        string sweepText = EventsSince(ctx, evFirst);
        int sweepLogs = V13Occurrences(sweepText, "同步摘除它钉在牌上的 2 条费用修正");
        bool firstPlayOk = idxA >= 0 && codeA == RuleCodes.OK;
        bool firstPaidOk = paidFirst == 2 && eFirst1 == eFirst0 - 2 && eFirst1 == 18;
        bool placedAOk = placedA != null && placedA.IsAlive && placedA.Card != null && placedA.Card.Id == defA.Id && S516BBoardHas(ctx, me, placedA);
        bool firstHandOk = hFirst1 == h1 - 1 && hFirst1 == 3 && !Gof72UiInHand(ctx, me, cA) && Gof72UiInHand(ctx, me, cB) && Gof72UiInHand(ctx, me, cOff) && Gof72UiInHand(ctx, me, cTac);
        bool firstSweepOk = recsAfterFirst == recBase && taggedAfterFirst == tagBase && S516BPinCount(ctx, cA) == 0 && S516BPinCount(ctx, cB) == 0 && S516BPinCount(ctx, cOff) == 0 && S516BPinCount(ctx, cTac) == 0 && S516BPinCount(ctx, cEnemy) == 0;
        bool firstEntriesOk = cA.HandEffects.Count == 0 && cB.HandEffects.Count == 0 && cOff.HandEffects.Count == 0 && cTac.HandEffects.Count == 0 && cEnemy.HandEffects.Count == 0;
        bool secondRestoredOk = costB2 == 3 && costB2 == defB.Cost;                   // R1 核心：第二只立刻回印价 3（旧 bug 仍 1）
        bool firstBoardCostOk = costAOnBoard == 4;                                      // 打出的那一份不再带 −2：棋盘实例回印价 4
        bool firstOthersOk = costOff2 == 4 && costTac2 == 3 && Gof72UiInHand(ctx, me, cB) && Gof72UiInHand(ctx, me, cOff) && Gof72UiInHand(ctx, me, cTac);
        bool firstEnemyOk = costEnemy2 == 4 && Gof72UiInHand(ctx, foe, cEnemy) && cEnemy.HandEffects.Count == 0 && S516BPinCount(ctx, cEnemy) == 0 && os.Hand.Count == foeHand0 && os.Deck.Count == foeDeck0 && os.Discard.Count == foeDiscard0;
        bool firstRngOk = rngFirst1 == rng1;
        bool firstFramesFrozen = S516BAllNewFramesSame(c1, c2);
        bool afterExhaustOk = firstPlayOk && firstPaidOk && placedAOk && firstHandOk && firstSweepOk && firstEntriesOk && secondRestoredOk && firstBoardCostOk && firstOthersOk && firstEnemyOk && firstRngOk && firstFramesFrozen;
        L(fx + "_AFTER_FIRST_PLAY paid=" + paidFirst + " energy=" + eFirst0 + "→" + eFirst1 + " handCount=" + hFirst1 + " hand=[" + S516BZoneIds(ps.Hand) + "] placedA_alive=" + (placedA != null && placedA.IsAlive) + " costAOnBoard=" + costAOnBoard + " ownB_cost=" + S516BCostBrief(ctx, me, cB) + "(discounted was 1, printed 3) ownOff_cost=" + costOff2 + " ownTac_cost=" + costTac2 + " enemyWitness_cost=" + costEnemy2 + " recNow=" + recsAfterFirst + " taggedTotalNow=" + taggedAfterFirst + " sweepLogs=" + sweepLogs + " " + S516BModsBrief(ctx));

        // ── 阶段③：新抽到的合格牌不再折价（清空己方牌库 → 放 1 张真同条件新实例 → 生产 RuleCore.Draw + Pump 真抽入手）──
        ps.Deck.Clear();
        var newCard = ctx.NewInstance(defA);     // GOF53 → 新 ASH81(Vehicle,印4)；SOR61 → 新 ASH62(Infantry,印4)
        ps.Deck.Add(newCard);
        int costNewBeforeDraw = RuleCore.CostOf(ctx, me, newCard);
        int hBeforeDraw = ps.Hand.Count, deckBeforeDraw = ps.Deck.Count, rngBeforeDraw = ctx.RandomNumbersIndex;
        RuleCore.Draw(ctx, me);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(0.6f);
        RuleCore.PumpActionQueues(ctx);
        drv.RefreshAll();
        S516BAtom c3 = S516BAtomNow();
        int hAfterDraw = ps.Hand.Count, rngAfterDraw = ctx.RandomNumbersIndex;
        bool newInHand = Gof72UiInHand(ctx, me, newCard) && !S516BHasInst(ps.Deck, newCard);
        int costNewAfterDraw = RuleCore.CostOf(ctx, me, newCard);
        int taggedAfterDraw = S516BHandBuffTaggedTotal(ctx), recsAfterDraw = ps.HandEffectRecords.Count;
        int costB3 = RuleCore.CostOf(ctx, me, cB), costEnemy3 = RuleCore.CostOf(ctx, foe, cEnemy);
        bool newNotDiscounted = newInHand && costNewBeforeDraw == 4 && costNewAfterDraw == 4 && newCard.Card != null && newCard.Card.Cost == 4;
        bool newNoEntries = newCard.HandEffects.Count == 0 && S516BPinCount(ctx, newCard) == 0;
        bool newNoTag = taggedAfterDraw == tagBase && recsAfterDraw == recBase;
        bool drawHandCountOk = hAfterDraw == hBeforeDraw + 1 && hAfterDraw == 4 && deckBeforeDraw == 1 && ps.Deck.Count == 0;
        bool bStillRestored = costB3 == 3 && cB.HandEffects.Count == 0 && S516BPinCount(ctx, cB) == 0;
        bool enemyAfterDraw = costEnemy3 == 4 && Gof72UiInHand(ctx, foe, cEnemy) && cEnemy.HandEffects.Count == 0 && S516BPinCount(ctx, cEnemy) == 0 && os.Hand.Count == foeHand0 && os.Deck.Count == foeDeck0 && os.Discard.Count == foeDiscard0;
        bool drawFramesFrozen = S516BAllNewFramesSame(c1, c3);
        bool newDrawOk = newNotDiscounted && newNoEntries && newNoTag && drawHandCountOk && bStillRestored && enemyAfterDraw && drawFramesFrozen;
        L(fx + "_AFTER_NEW_DRAW newCard=" + defA.Id + "#" + newCard.Id + " inHand=" + newInHand + " costBeforeDraw=" + costNewBeforeDraw + " costAfterDraw=" + costNewAfterDraw + "(printed4) handEffects=" + newCard.HandEffects.Count + " pin=" + S516BPinCount(ctx, newCard) + " handCount=" + hBeforeDraw + "→" + hAfterDraw + " hand=[" + S516BZoneIds(ps.Hand) + "] recNow=" + recsAfterDraw + " taggedTotalNow=" + taggedAfterDraw + " ownB_cost=" + costB3 + " rngDraw=" + rngBeforeDraw + "→" + rngAfterDraw);

        // ── 阶段④：再打第二只 #B —— 次数已耗尽，按原价 3 真扣（旧 bug 此处实扣 1）──
        int idxB = HandIndexOf(ctx, me, cB);
        int eSecond0 = ps.Energy;
        int evSecond = ctx.Events.Count;
        int codeB = idxB >= 0 ? drv.SimulatePlay(idxB, slotB) : -999;
        RuleCore.PumpActionQueues(ctx);
        if (idxB >= 0) yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        S516BAtom c4 = S516BAtomNow();
        int eSecond1 = ps.Energy, hSecond1 = ps.Hand.Count, rngSecond1 = ctx.RandomNumbersIndex;
        int paidSecond = eSecond0 - eSecond1;
        var placedB = S516BFindBoardUnit(ctx, me, cB);
        int costBOnBoard = RuleCore.CostOf(ctx, me, cB);
        int costNewAfterReplay = RuleCore.CostOf(ctx, me, newCard), costOff4 = RuleCore.CostOf(ctx, me, cOff), costTac4 = RuleCore.CostOf(ctx, me, cTac), costEnemy4 = RuleCore.CostOf(ctx, foe, cEnemy);
        int taggedAfterReplay = S516BHandBuffTaggedTotal(ctx), recsAfterReplay = ps.HandEffectRecords.Count;
        bool secondPlayOk = idxB >= 0 && codeB == RuleCodes.OK;
        bool secondPaidOk = paidSecond == 3 && eSecond1 == eSecond0 - 3 && eSecond0 == 18 && eSecond1 == 15 && eSecond1 == e0 - 2 - 3;
        bool placedBOk = placedB != null && placedB.IsAlive && placedB.Card != null && placedB.Card.Id == defB.Id && S516BBoardHas(ctx, me, placedB);
        bool finalHandOk = hSecond1 == hAfterDraw - 1 && hSecond1 == 3 && !Gof72UiInHand(ctx, me, cB) && Gof72UiInHand(ctx, me, cOff) && Gof72UiInHand(ctx, me, cTac) && Gof72UiInHand(ctx, me, newCard);
        bool finalRecOk = recsAfterReplay == recBase && taggedAfterReplay == tagBase && S516BPinCount(ctx, cB) == 0 && cB.HandEffects.Count == 0;
        bool bBoardCostOk = costBOnBoard == 3;
        bool newStillFull = Gof72UiInHand(ctx, me, newCard) && costNewAfterReplay == 4 && newCard.HandEffects.Count == 0 && S516BPinCount(ctx, newCard) == 0;
        bool offStill = Gof72UiInHand(ctx, me, cOff) && costOff4 == 4 && cOff.HandEffects.Count == 0 && S516BPinCount(ctx, cOff) == 0;
        bool tacStill = Gof72UiInHand(ctx, me, cTac) && costTac4 == 3 && cTac.HandEffects.Count == 0 && S516BPinCount(ctx, cTac) == 0;
        bool enemyFinal = costEnemy4 == 4 && Gof72UiInHand(ctx, foe, cEnemy) && cEnemy.HandEffects.Count == 0 && S516BPinCount(ctx, cEnemy) == 0 && os.Hand.Count == foeHand0 && os.Deck.Count == foeDeck0 && os.Discard.Count == foeDiscard0;
        bool replayFramesFrozen = S516BAllNewFramesSame(c1, c4);
        bool replayOk = secondPlayOk && secondPaidOk && placedBOk && finalHandOk && finalRecOk && bBoardCostOk && newStillFull && offStill && tacStill && enemyFinal && replayFramesFrozen;
        bool afterPlayOk = castOk && afterExhaustOk && newDrawOk && replayOk;
        bool fullOk = afterPlayOk;
        L(fx + "_AFTER_SECOND_PLAY playCode=" + codeB + " paid=" + paidSecond + "(expected original 3; old-bug would be 1) energy=" + eSecond0 + "→" + eSecond1 + " handCount=" + hSecond1 + " hand=[" + S516BZoneIds(ps.Hand) + "] placedB_alive=" + (placedB != null && placedB.IsAlive) + " costBOnBoard=" + costBOnBoard + " costNewDrawn=" + costNewAfterReplay + " costOff=" + costOff4 + " costTac=" + costTac4 + " costEnemy=" + costEnemy4 + " recNow=" + recsAfterReplay + " taggedTotalNow=" + taggedAfterReplay + " rng=" + rngSecond1 + " " + S516BModsBrief(ctx));
        L(fx + "_RESULT fixture=" + fx + " scenario=" + (gof ? "GOF53_EXTRACTOR_RIG_LIMITED_USES_1_OF_1_R1_EXHAUST_RESTORES_SECOND_AND_NEW_DRAW_R1B_ENEMY_UNTOUCHED" : "SOR61_GUIDANCE_OF_THE_SAINTS_LIMITED_USES_1_OF_1_R1_EXHAUST_RESTORES_SECOND_AND_NEW_DRAW_R1B_ENEMY_UNTOUCHED") + " card=" + cardId + " cardName=" + (def.Name ?? "?") + " cost=" + def.Cost + " type=" + (def.Type ?? "?") + " cardType=" + def.CardType + " spellType=" + def.SpellType + " targeted=" + def.Targeted + " keywordFilterExpected=" + kwExpected + " directSimulatePlay=1 simSlot=-1 via=drv.SimulatePlay"
            + " countersBefore[" + S516BAtomText(c0) + "]"
            + " prepOk=" + prepOk + " castOk=" + castOk + " afterExhaustOk=" + afterExhaustOk + " newDrawOk=" + newDrawOk + " replayOk=" + replayOk + " afterPlayOk=" + afterPlayOk + " fullOk=" + fullOk
            + " CAST playCode=" + playCode + " energy=" + e0 + "→" + e1 + " paid=" + paidCast + " handCount=" + h0 + "→" + h1 + " discard=" + d0 + "→" + d1 + " castCardInDiscard=" + castInDiscard + " castCardInHand=" + castInHand + " roleA=" + defA.Id + "#" + cA.Id + " roleB=" + defB.Id + "#" + cB.Id
            + " costA_Before=" + costA0 + " AfterCast=" + costA1 + " costB_Before=" + costB0 + " AfterCast=" + costB1 + " costOff_Before=" + costOff0 + " AfterCast=" + costOff1 + " costTac_Before=" + costTac0 + " AfterCast=" + costTac1 + " costEnemyQualifyingBefore=" + costEnemy0 + " AfterCast=" + costEnemy1
            + " recBase=" + recBase + " foeRecBase=" + foeRecBase + " newRecs=" + newRecs.Count + " rec={" + S516BRecBrief(rec) + "} recTag=" + (recTag ?? "null") + " taggedTotalBase=" + tagBase + " taggedTotalAfterCast=" + taggedAfterCast + " ownedA=" + ownedA + " ownedB=" + ownedB + " cA_HandEffects=" + cA.HandEffects.Count + " cB_HandEffects=" + cB.HandEffects.Count + " foeWitness_HandEffects=" + cEnemy.HandEffects.Count
            + " castUtilityDelta[runs+" + (c1.UtRuns - c0.UtRuns) + ",steps+" + (c1.UtSteps - c0.UtSteps) + ",hits+" + (c1.UtHits - c0.UtHits) + ",declined+" + (c1.UtDeclined - c0.UtDeclined) + ",drift+" + (c1.UtDrift - c0.UtDrift) + ",resetDutyHits+" + (c1.UtReset - c0.UtReset) + ",handBuffHits+" + (c1.UtHandBuff - c0.UtHandBuff) + "] expected[runs+1,steps+1,hits+2(own qualifying only),declined+0,drift+0,resetDutyHits+0,handBuffHits+2];otherFramesAll0;builtinV23Nine0;legacyLane0"
            + " castRngSame=" + castRngSame + " castAtomLogs: tuLogs=" + tuLogs + " tuRootLogs=" + tuRootLogs + " tuSummaryLogs=" + tuSummaryLogs + " rowComposerLogs=" + rowComposerLogs + " castAtomTextOk=" + castAtomTextOk
            + " castFlags: playOk=" + castPlayOk + " energyOk=" + castEnergyOk + " handOk=" + castHandOk + " boardOk=" + castBoardOk + " costsOk=" + castCostsOk + " printedOk=" + castPrintedOk + " recOk=" + recOk + " modsOk=" + castModsOk + " entriesOk=" + castEntriesOk + " enemyUnchanged=" + enemyCastOk + " utilityOk=" + castUtilityOk + " othersZero=" + castOthersZero + " baseZero=" + castBaseZero + " rngSame=" + castRngSame + " atomTextOk=" + castAtomTextOk + " noLegacyLog=" + noLegacyLog + " castModsAfterCast[" + S516BModsBrief(ctx) + "]"
            + " EXHAUST firstPlayCode=" + codeA + " paidFirst=" + paidFirst + " expectedFirstPaid=2 energy=" + eFirst0 + "→" + eFirst1 + " handCountAfterFirst=" + hFirst1 + " placedAOk=" + placedAOk + " costAOnBoardAfter=" + costAOnBoard + " secondCardCostAfterExhaust=" + costB2 + " expectedSecondCost=3(original;was1) secondRestoredOk=" + secondRestoredOk + " costOffAfterFirst=" + costOff2 + " costTacAfterFirst=" + costTac2 + " enemyWitnessCostAfterFirst=" + costEnemy2 + " recNow=" + recsAfterFirst + " taggedTotalNow=" + taggedAfterFirst + " sweepLogs=" + sweepLogs + " rngFirstSame=" + firstRngOk + " framesFrozenFirst=" + firstFramesFrozen + " firstFlags: playOk=" + firstPlayOk + " paidOk=" + firstPaidOk + " placedOk=" + placedAOk + " handOk=" + firstHandOk + " sweepOk=" + firstSweepOk + " entriesOk=" + firstEntriesOk + " boardCostOk=" + firstBoardCostOk + " othersOk=" + firstOthersOk + " enemyOk=" + firstEnemyOk + " modsAfterFirst[" + S516BModsBrief(ctx) + "]"
            + " NEWDRAW newCard=" + defA.Id + "#" + newCard.Id + " inHand=" + newInHand + " costBeforeDraw=" + costNewBeforeDraw + " costAfterDraw=" + costNewAfterDraw + " expectedCost=4(printed;not2) costBStillRestored=" + costB3 + " handEffects=" + newCard.HandEffects.Count + " pin=" + S516BPinCount(ctx, newCard) + " taggedTotalNow=" + taggedAfterDraw + " recNow=" + recsAfterDraw + " handCount=" + hBeforeDraw + "→" + hAfterDraw + " deckAfter=" + ps.Deck.Count + " costEnemyAfterDraw=" + costEnemy3 + " drawFramesFrozen=" + drawFramesFrozen
            + " REPLAY secondPlayCode=" + codeB + " paidSecond=" + paidSecond + " expectedSecondPaid=3(original;old-bug1) energy=" + eSecond0 + "→" + eSecond1 + " finalEnergyExpected=20-0-2-3=15 placedBOk=" + placedBOk + " costBOnBoardAfter=" + costBOnBoard + " costNewDrawnAfter=" + costNewAfterReplay + " costOffAfter=" + costOff4 + " costTacAfter=" + costTac4 + " costEnemyAfter=" + costEnemy4 + " handCountAfterSecond=" + hSecond1 + " recNow=" + recsAfterReplay + " taggedTotalNow=" + taggedAfterReplay + " replayFramesFrozen=" + replayFramesFrozen + " rngAfterSecond=" + rngSecond1 + " replayFlags: playOk=" + secondPlayOk + " paidOk=" + secondPaidOk + " handOk=" + finalHandOk + " recOk=" + finalRecOk + " newStillFull=" + newStillFull + " offStill=" + offStill + " tacStill=" + tacStill + " enemyFinal=" + enemyFinal + " modsAfterSecond[" + S516BModsBrief(ctx) + "]"
            + " ENEMY_WITNESS qualifying=" + defEnemy.Id + "#" + cEnemy.Id + " costBase=" + costEnemy0 + " AfterCast=" + costEnemy1 + " AfterFirst=" + costEnemy2 + " AfterDraw=" + costEnemy3 + " AfterSecond=" + costEnemy4 + " printed=" + RuleCore.CostOf(ctx, foe, defEnemy) + " handEffects=" + cEnemy.HandEffects.Count + " pin=" + S516BPinCount(ctx, cEnemy) + " inEnemyHand=" + Gof72UiInHand(ctx, foe, cEnemy) + " foeZonesHandDeckDiscard=" + os.Hand.Count + "/" + os.Deck.Count + "/" + os.Discard.Count + " expectedZones=" + foeHand0 + "/" + foeDeck0 + "/" + foeDiscard0 + " foeRecsBaseNow=" + foeRecBase + "/" + os.HandEffectRecords.Count
            + " countersAfterCast[" + S516BAtomText(c1) + "] countersAfterFirst[" + S516BAtomText(c2) + "] countersAfterDraw[" + S516BAtomText(c3) + "] countersAfterSecond[" + S516BAtomText(c4) + "] deltaCast[" + V23AtomDelta(c0.Base.V23, c1.Base.V23) + " || " + S516BAtomDeltaText(c0, c1) + "] deltaFirst[" + S516BAtomDeltaText(c1, c2) + "] deltaDraw[" + S516BAtomDeltaText(c3, c2) + "] deltaSecond[" + S516BAtomDeltaText(c3, c4) + "]"
            + " atomEventsAfterCast=[" + atomCast + "]"
            + " NOTE=" + (gof ? "S516_B_GOF53_LIMITED_realHand_realSimulatePlay_idx-1_defenceCost0_paid0_20to20_ownVehicles_ASH81_4to2_ASH65_3to1_infantryASH62_4_tacticAM47_3_enemyHandVehicleASH81_4untouched_R1b_hits2_then_playASH81_paid2_20to18_exhaust_sweepsRecordAndTaggedMods_secondASH65_restored1to3_newDrawnASH81_notDiscounted4_replayASH65_paidOriginal3_18to15" : "S516_B_SOR61_LIMITED_realHand_realSimulatePlay_idx-1_defenceCost0_paid0_20to20_ownInfantry_ASH62_4to2_AM12_3to1_vehicleASH81_4_tacticAM47_3_enemyHandInfantryASH62_4untouched_R1b_hits2_then_playASH62_paid2_20to18_exhaust_sweepsRecordAndTaggedMods_secondAM12_restored1to3_newDrawnASH62_notDiscounted4_replayAM12_paidOriginal3_18to15"));
        L(fx + " atomCountersTextAfter=" + S516BAtomText(S516BAtomNow()));
        L(fx + " boardAfter:" + AtomBoardSnap(ctx));
        L(fx + " eventsAfterCast:" + atomCast);
    }

}
