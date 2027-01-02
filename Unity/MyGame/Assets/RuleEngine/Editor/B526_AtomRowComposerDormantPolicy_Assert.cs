// B526_AtomRowComposerDormantPolicy_Assert.cs — 会话507 · 内置 ca20/ca30 原子「同行休眠残块封闭闸」策略（UM54 Light Cover 1 卡 2 行）
//
// 被测 = StructuredAbility_AtomComposer_BuiltinAtoms.cs（AtomBuiltinDormantDamageWhy / AtomBuiltinDormantHandBuffWhy / AtomBuiltinDormantManaBuffWhy +
//        AtomBuiltinRowPreambleWhy + AtomBuiltinRuntimeBuffsTableWhy 的 handBuff 镜像行审计）。内核/帧/LineA/LineB/LineC 均未改一字。
// 原版依据（Ghidra 伪 C d:/2/tools/decomp_full/）：
//   · AbilityLogic__PlayAbility.c:1178/1262/1295/1303  chosenAbility==0x14(20) 只读 +0x48 healCriteria → HealOneCharacter/HealMultipleCharacters；不读 damage(+0x40)/buff(+0x50)/handBuff(+0x60)/manaBuff(+0x68)/summon(+0x58)。
//   · AbilityLogic__PlayAbility.c:1179/1186-1188  chosenAbility==0x1e(30)（及 0x1f）只读 +0x50 buffEffect → GetNewInstanceOfThisEffect → AdjustCardEffect → BattleManager.AddEffect；不读 damage/heal/handBuff/manaBuff/summon。
//   · AbilityLogic__PlayAbility.c:685-686 `if (iVar8 == 0x3c)` 才读 +0x68 manaBuff（ca60）；:1377 `if (iVar8 != 0x32) return;` 之后 :1393 才读 +0x60 handBuff（ca50 buffHand）。字段偏移 clean AbilityLogic.cs:14-28。
//   · furtherMultiplier 不是死字段：PlayAbility 前导把 local_178 基准（multiplier 条件命中数；any⇒1）在 fm>0 时乘 furtherMultiplier(+0x38)，经 AdjustCardEffect(param_4=local_178) → NewBuffStat（AbilityLogic__NewBuffStat.c:66-68 vo0 `param_4 = param_4 * param_6`）参与活性 bt1 数值。
//     会话508：ca30 bt1 AddStats 放行 fm（fm>0 才乘，否则×1；公式/执行见 B529）；Heal/AddTrait（含 bt3 休眠属性）仍拒 fm≠0。
// 口径：真池 CardDatabase.Load + live truth；POS = 真手牌 RuleCore.PlayCard(ctx,0,handIdx,targetSlot) 自然出牌；EDGE 用同一原子分派公共入口 RuleCore.StructuredAtomTryExecuteTacticForTest。
//       ⛔ 不按卡号认领（认领面由 live truth 形状 + 运行期投影 + 旧 lane 优先决定）；本文件只钉策略封闭边界与真读数。仅 Editor/ownerprobe L1 实现级自测，不是原版动态对拍/批验收。
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using RuleEngine;

public static class B526_AtomRowComposerDormantPolicy_Assert
{
    const string Tag = "B526AROWDP";
    const int SeedBase = 526000;
    const string Lane = "tactic_body_row_composer";
    const string IdTl43 = "TL43";
    const string IdAsh50 = "ASH50";
    const string IdTl45 = "TL45";
    const string IdUm42 = "UM42";
    const string IdUm54 = "UM54";

    // 会话507 认领面 = 会话506 的 9 卡 + 本轮新增 1 卡 UM54 Light Cover（AddStats/AddTrait）= 10 卡。
    // 会话508 最小原位适配：线 B 新增 ta90 适配器后 SOR46（AddTrait/AddTrait）由 v23 整卡自然认领 ⇒ 10→11 卡（+SOR46）。
    // 会话509 最小原位适配（四线合并实测）：11→16 卡。+ASH39/+DA41/+DA59，以及 Destroy 与 ta110/ca60 同时合入后才闭合的隐藏 24fcaf45…(Must Know: Destroy/Stun) 与 DA58(Destroy/BuffMana×2)；仍精确硬钉。
    // 会话511 最小原位适配（Wave4 合并世界实测）：16→20 卡。+SOR60（圣火：ta113 督军相邻适配器闭合，AddStats/AddStats/LineA.BuffMana）、+27a4b748…（隐藏 Reanimate）、+SAU41、+SAU49（LineA.Reanimate）；kind 期望同步重算（排序 Ordinal）。仍精确硬钉。
    // 会话512 最小原位适配（Wave4 summonbuff 合并实测）：20→23 卡（+9c3562ff…/SAU46/e59ac9e4…）；kind 期望同步重算（Ordinal）。仍精确硬钉。
    // 会话513 最小原位适配（s512 三线合并实测）：23→50 卡；kind 期望按实测重算（Ordinal）。仍精确硬钉。
    // 会话514 最小原位适配（最终合并实测）：50→55 卡（新增 5 张详见下方 ExpectedKindInfo 注释；8901e35c… 多 ability 让路旧路不在集内）；原 50 卡 kinds 逐字不变。仍精确硬钉。
    static readonly string[] ClaimIdsSorted = { "24fcaf45556573549b922c06cad3aa2c", "27a4b748a7bf358499f038aa09895ead", "3e99603a7b7b2c54c8f1ad40250ee2ae", "453b0e8f88e094a17866a6979f389ef5", "461354d98aa5e3142afa4eb4922e5456", "468db99b4b10d0745bab346df37d3fb2", "508002f5d7ee54f4686aefa2e6adce41", "55b8e3d2040f86d4190ffb1a91abb5ed", "708c0306e73fd494eb0f718ddaeea48a", "760bd3afde513774d96d6492f995fd37", "7c45a641ec845994097d185af58715f6", "8425b809e9e64e24f9035f709f5aaee4", "9c3562ffa183ede41b1626d9c9dc1e2f", "9e0eecf8cb9a8df49bf18cc5d9051109", "9f4e1b7ea9f00da458c6a859a4e958c8", "9f75a6fe11922eb409ffbad4ecdeb405", "AM39", "AM47", "ASH36", "ASH39", "ASH49", "ASH50", "ASH53", "BL44", "BL52", "DA41", "DA58", "DA59", "EC37", "EC40", "GOF30", "GOF32", "GOF35", "GOF36", "GOF44", "GOF53", "GOF99", "GSC40", "GSC59", "SAU41", "SAU43", "SAU46", "SAU49", "SAU56", "SAU58", "SOR46", "SOR52", "SOR58", "SOR60", "SOR61", "SOR75", "TAU45", "TL43", "TL45", "TL46", "UM34", "UM37", "UM39", "UM42", "UM54", "UM62", "a84a5b49f0ca9144585058db6987c2a0", "b14d1db2b0730d649b3bec35af100363", "b3dce3f10cc118541910156ec8da1d9b", "c4ff279078605aa42942c8dd16b77147", "cbc9d98e39cc7fb4fa6f94c7e69bda18", "cc11838649ff68a40b7d5d2b9fccd2bc", "d3e99cb18b8cbba4081486f57f510f75", "dcbd28525888ce54aaa93a47ba4de1e6", "e3b5735d801fcbd49aa8d3975a5b0c31", "e3d67d86f73f7564eb0bf886ec848af6", "e59ac9e46f4ea804784e954c3b820e77", "e874c2bd84895e64694daa44bd5fd5c2", "ef596edae1828bd46bfc4348535a3acc", "f45dd53721b645b4ab45d334edb986af", "f8260229254a09746af6d9ff7a9b0b54" };
    // 会话514 最小原位适配（最终合并实测，damage2b 只收单 ability 整卡后）：50→55 卡，kind 期望按实测重算（Ordinal）；新增 5 张：SAU56[LineA.Destroy/TacticDamageBulk.Damage]、GOF99[TacticDamageBulk.Damage/LineA.RemoveTrait]（damage2b）；ASH36[LineA.Recall/TacticCostChange.BuffEffectCost]、隐藏 7c45a641…[LineA.Recall/TacticCostChange.BuffEffectCost]、UM62[TacticCostChange.BuffEffectCost/LineA.DrawExpanded]（costchange）；原 50 卡 kinds 逐字不变。8901e35c… 多 ability 让路旧路已不在认领集。
    // 会话517 Wave2 最小原位适配（P-DRAW/P-DMG/P-SELF 三试点合并实测）：认领仍 76 卡；仅 6 卡 kinds 换主——ASH53/SOR58/dcbd2852…/c4ff2790… [LineA.DrawExpanded]→[Draw]（P-DRAW）；GSC59 [TacticDamageNext.HandScaledDamage]→[Damage]、GOF30 [TacticDamageBulk.Damage/TacticDamageNext.StunDormant]→[Damage/Stun]（P-DMG）；其余 70 卡逐字不变。
    static readonly string[] ExpectedKindInfo = {
        "24fcaf45556573549b922c06cad3aa2c[LineA.Destroy/LineA.Stun]", "27a4b748a7bf358499f038aa09895ead[LineA.Reanimate]", "3e99603a7b7b2c54c8f1ad40250ee2ae[LineA.DrawExpanded/TacticCostChange.PrevFilteredCost]", "453b0e8f88e094a17866a6979f389ef5[TacticDamageBulk.Damage]",
        "461354d98aa5e3142afa4eb4922e5456[BuffOthers3.AddStats/BuffOthers3.AddStats]", "468db99b4b10d0745bab346df37d3fb2[TacticDamageBulk.Damage]", "508002f5d7ee54f4686aefa2e6adce41[BuffOthers3.AddStats/BuffOthers3.AddTrait]", "55b8e3d2040f86d4190ffb1a91abb5ed[BuffOthers3.AddTrait/BuffOthers3.AddStats]",
        "708c0306e73fd494eb0f718ddaeea48a[TacticDamageBulk.Damage]", "760bd3afde513774d96d6492f995fd37[LineA.FixedDamage/BuffOthers2.AddStats]", "7c45a641ec845994097d185af58715f6[LineA.Recall/TacticCostChange.BuffEffectCost]", "8425b809e9e64e24f9035f709f5aaee4[BuffOthers3.AddStats/BuffOthers3.AddTrait/BuffOthers3.AddStats]",
        "9c3562ffa183ede41b1626d9c9dc1e2f[LineA.SummonFixed]", "9e0eecf8cb9a8df49bf18cc5d9051109[BuffOthers2.AddStats/BuffOthers2.AddStats]", "9f4e1b7ea9f00da458c6a859a4e958c8[BuffOthers3.AddStats/BuffOthers3.AddTrait]", "9f75a6fe11922eb409ffbad4ecdeb405[BuffOthers2.AddStats/BuffOthers2.AddTrait]",
        "AM39[TacticDamageBulk.Damage]", "AM47[TacticUtility.ResetDuty/LineA.DrawExpanded]", "ASH36[LineA.Recall/TacticCostChange.BuffEffectCost]", "ASH39[AddTrait/LineA.Stun]",
        "ASH49[TacticDamageBulk.Damage]", "ASH50[Heal/AddTrait]", "ASH53[Draw]", "BL44[AddTrait/AddTrait]",
        "BL52[TacticDamageBulk.Damage]", "DA41[Heal/LineA.BuffMana]", "DA58[LineA.Destroy/LineA.BuffMana/LineA.BuffMana]", "DA59[LineA.BuffMana/LineA.BuffMana]",
        "EC37[LineA.FixedDamage/LineA.Draw]", "EC40[LineA.FixedDamage/EventCtx.FollowUpSchedule]", "GOF30[Damage/Stun]", "GOF32[TacticDamageBulk.Damage]",
        "GOF35[BuffOthers2.AddTrait/BuffOthers2.AddStats]", "GOF36[BuffOthers3.AddTrait/BuffOthers3.AddTrait]", "GOF44[TacticDamageBulk.Damage]", "GOF53[TacticUtility.HandBuffCost]",
        "GOF99[TacticDamageBulk.Damage/LineA.RemoveTrait]", "GSC40[TacticDamageBulk.Damage]", "GSC59[Damage]", "SAU41[LineA.Reanimate]",
        "SAU43[AddTrait/LineA.RemoveTrait/LineA.RemoveTrait]", "SAU46[LineA.SummonFixed/LineA.SummonFixed/LineA.VfxOnly]", "SAU49[LineA.Reanimate]", "SAU56[LineA.Destroy/TacticDamageBulk.Damage]",
        "SAU58[TacticCostChange.BuffEffectCost/LineA.DrawExpanded]", "SOR46[AddTrait/AddTrait]", "SOR52[TacticDamageBulk.Damage]", "SOR58[Draw]",
        "SOR60[AddStats/AddStats/LineA.BuffMana]", "SOR61[TacticUtility.HandBuffCost]", "SOR75[AddTrait/Heal]", "TAU45[LineA.Stun/AddTrait]",
        "TL43[Heal/AddStats]", "TL45[AddTrait/AddStats]", "TL46[TacticDamageBulk.Damage]", "UM34[TacticDamageBulk.Damage]",
        "UM37[TacticDamageBulk.Damage]", "UM39[EventCtx.FollowUpSchedule]", "UM42[AddTrait/AddStats]", "UM54[AddStats/AddTrait]",
        "UM62[TacticCostChange.BuffEffectCost/LineA.DrawExpanded]", "a84a5b49f0ca9144585058db6987c2a0[TacticDamageBulk.Damage]", "b14d1db2b0730d649b3bec35af100363[BuffOthers3.AddTrait]", "b3dce3f10cc118541910156ec8da1d9b[LineA.DrawExpanded/TacticCostChange.BuffEffectCost]",
        "c4ff279078605aa42942c8dd16b77147[Draw]", "cbc9d98e39cc7fb4fa6f94c7e69bda18[LineA.CreateFixed/TacticCostChange.HandBuffCost]", "cc11838649ff68a40b7d5d2b9fccd2bc[BuffOthers2.AddStats/TacticUtility.ResetDuty]", "d3e99cb18b8cbba4081486f57f510f75[TacticDamageBulk.Damage]",
        "dcbd28525888ce54aaa93a47ba4de1e6[Draw]", "e3b5735d801fcbd49aa8d3975a5b0c31[LineA.FixedDamage/BuffOthers2.AddTrait]", "e3d67d86f73f7564eb0bf886ec848af6[LineA.FixedDamage/BuffOthers2.AddStats]", "e59ac9e46f4ea804784e954c3b820e77[LineA.SummonFixed/LineA.SummonFixed]",
        "e874c2bd84895e64694daa44bd5fd5c2[BuffOthers3.AddStats]", "ef596edae1828bd46bfc4348535a3acc[BuffOthers3.AddTrait/BuffOthers3.AddStats]", "f45dd53721b645b4ab45d334edb986af[TacticDamageBulk.Damage]", "f8260229254a09746af6d9ff7a9b0b54[BuffOthers2.AddStats/BuffOthers2.AddStats/LineA.CreateFixed]"
        };
    // 会话506 基线 9 卡（旧四内置 + 并行线 A/B/C 的 5 卡）：本文件只做认领/种类/旧例回归；完整行为矩阵仍由 B520/B521/B522/B523/B524/B525 钉住。
    static readonly string[] Baseline506Ids = { "ASH50", "BL44", "EC37", "SAU43", "SOR75", "TAU45", "TL43", "TL45", "UM42" };
    // 旧 owner 不抢（通用形状依据，非卡号白名单）：v21/v18 事实分流 + v6/v7/v10/v15 等旧 atom lane + 内置 ta30/ta10 同形旧卡。逐个 gate 必须 false、快照空、v23 计数/Drift 0。
    static readonly string[] OldOwnerProbes =
    {
        "SOR41", "SAU54", "GOF42", "7831725387c8a774dbdf5b6492d928e0", "TAU40", "TAU51",
        "DA50", "SAU44", "TAU73", "AM50", "AM74", "GOF101", "GOF72", "GOF98", "TAU74", "AM45", "UM33", "SOR40", "TL44", "TAU43", "e01e8e933ad574b44bce5473ae486667", "GOF18", "TAU12", "TL27"
    };
    // 邻形仍拒认（真池未开工卡；逐个 gate 必须 false、快照空、零计数零 Drift）：
    //   GOF36/GOF74 = 休眠 damage 属封闭族但 furtherMultiplier=1（活性数值修饰；GOF35 原同族，但会话513 buffothers2 扩面帧已正当整卡认领它：kinds=BuffOthers2.AddTrait/BuffOthers2.AddStats，见 B558/B529）；
    //   SW40/SW59/SW61/SOR59/UM73/BL74/DA73/DA74/GSC53/SAU53/26d4… = 活性载荷/目标/修饰/别 ca 不合；ASH56 = 单行；ASH72 = maxTargets≠0。
    //   会话508 最小原位适配：SOR46 已由线 B ta90 适配器真归属 v23（不再属拒认环；正例见 B530）；改用仍静默不认领的 SW43（双 ability ta90 邻形）保持探针数 18。
    //   会话511 最小原位适配：SOR60（圣火）已由 ta113 督军相邻适配器 + ca60 LineA.BuffMana 整卡自然闭合为 v23 第 20 张认领卡（正例见 B549/B532），移出拒认环；
    //   原位换仍未收编的真池邻卡 SOR48（abilities=2 / maxTargets=3 ⇒ 非单 ability 单 trigger0 帧形，实测 gate=false 快照空，B532 负例同卡），探针数仍 18。
    //   会话513 最小原位适配：GOF35 已由 buffothers2 正当认领（入实测 50 集），移出拒认环；原位换仍未收编的真池卡 SOR31（ca60 行 ta30 非中性且 abilities=3；B532 负例同卡实测 gate=false 快照空），探针数仍 18。
    static readonly string[] RingRejected =
    {
        // 会话515 最小原位适配：GOF36(Scrag ’Em) 现由 buffothers3 新帧 trigger0_tactic_buffothers3_bulk 正当整卡认领（kinds=BuffOthers3.AddTrait/BuffOthers3.AddTrait，正例见 B566），移出拒认环；原位换仍未收编真卡 SAU58（B513 负例实测未认领）。
        "SOR31", "GOF43", "GOF74", "SOR48", "SW59", "SW61", "SW40", "SOR59", "UM73", "BL74", "DA73", "DA74", "GSC53", "SAU53", "26d4ded12b28a3742b5c8fc155e29803", "SW43", "ASH56", "ASH72"
    };

    // ── 计数访问器（v23 自有 9 计数 + 旧 _atomKit / v21 对照；全只读 ForTest）────────────────────────────────
    static int Runs { get { return RuleCore.StructuredAtomRowComposerRunsForTest; } }
    static int Steps { get { return RuleCore.StructuredAtomRowComposerStepsForTest; } }
    static int Hits { get { return RuleCore.StructuredAtomRowComposerHitsForTest; } }
    static int Declined { get { return RuleCore.StructuredAtomRowComposerDeclinedForTest; } }
    static int Drift { get { return RuleCore.StructuredAtomRowComposerDriftForTest; } }
    static int Heals { get { return RuleCore.StructuredAtomRowComposerHealsForTest; } }
    static int HealActual { get { return RuleCore.StructuredAtomRowComposerHealActualForTest; } }
    static int StatHits { get { return RuleCore.StructuredAtomRowComposerStatHitsForTest; } }
    static int TraitHits { get { return RuleCore.StructuredAtomRowComposerTraitHitsForTest; } }
    static void ResetMine()
    {
        RuleCore.ResetStructuredAtomForTest(); RuleCore.ResetStructuredAtomHealFixedForTest(); RuleCore.ResetStructuredAtomEcForTest();
        RuleCore.ResetStructuredAtomHealBuffForTest(); RuleCore.ResetStructuredAtomRowComposerForTest();
    }
    sealed class Kit
    {
        public int Runs, Steps, Hits, Declined, Drift, Heals, HealActual, StatHits, TraitHits;
        public int OE, OA, OS, OB, OStep, OD, ODr;
        public int V21Runs, V21Steps, V21Hits, V21Declined, V21HealCalls, V21HealActual, V21Stat, V21Trait;
    }
    static Kit Now()
    {
        return new Kit
        {
            Runs = Runs, Steps = Steps, Hits = Hits, Declined = Declined, Drift = Drift, Heals = Heals, HealActual = HealActual, StatHits = StatHits, TraitHits = TraitHits,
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
    static bool OldZero(Kit a) { return a.OE == 0 && a.OA == 0 && a.OS == 0 && a.OB == 0 && a.OStep == 0 && a.OD == 0 && a.ODr == 0 && a.V21Runs == 0 && a.V21Steps == 0 && a.V21Hits == 0 && a.V21Declined == 0 && a.V21HealCalls == 0 && a.V21HealActual == 0 && a.V21Stat == 0 && a.V21Trait == 0; }
    static bool MineZero(Kit a) { return a.Runs == 0 && a.Steps == 0 && a.Hits == 0 && a.Declined == 0 && a.Drift == 0 && a.Heals == 0 && a.HealActual == 0 && a.StatHits == 0 && a.TraitHits == 0; }
    static bool AllZero(Kit a) { return MineZero(a) && OldZero(a); }

    // 会话513 最小原位适配：s512 三线合并后，全池 Owns 只读扫描会问到的两张真卡 3a52026b…(Cadian Honour) 与 GOF38(Proper Killy) 形状可解但运行期投影不符 ⇒ 新帧如实记 Drift 各1（共 Drift=2，owns=false 不认领、零执行）。旧「全池扫描 Drift 必为0」期望过时；本 helper 钉：恰此已知边界 Drift=2、其余九计数及旧计数全零。
    static bool KnownBoundaryDrift2Only(Kit a) { return a.Drift == 2 && a.Runs == 0 && a.Steps == 0 && a.Hits == 0 && a.Declined == 0 && a.Heals == 0 && a.HealActual == 0 && a.StatHits == 0 && a.TraitHits == 0 && OldZero(a); }
    static bool SameKit(Kit a, Kit b) { return a.Runs == b.Runs && a.Steps == b.Steps && a.Hits == b.Hits && a.Declined == b.Declined && a.Drift == b.Drift && a.Heals == b.Heals && a.HealActual == b.HealActual && a.StatHits == b.StatHits && a.TraitHits == b.TraitHits && OldSame(a, b); }
    static string Signed(int d) { return (d >= 0 ? "+" : "") + d; }
    static string KD(Kit b, Kit a) { return "runs" + Signed(a.Runs - b.Runs) + " steps" + Signed(a.Steps - b.Steps) + " hits" + Signed(a.Hits - b.Hits) + " declined" + Signed(a.Declined - b.Declined) + " drift" + Signed(a.Drift - b.Drift) + " heals" + Signed(a.Heals - b.Heals) + " healActual" + Signed(a.HealActual - b.HealActual) + " statHits" + Signed(a.StatHits - b.StatHits) + " traitHits" + Signed(a.TraitHits - b.TraitHits) + " oldSame=" + OldSame(a, b) + " old[exec" + Signed(a.OE - b.OE) + " applied" + Signed(a.OA - b.OA) + " v21runs" + Signed(a.V21Runs - b.V21Runs) + " v21hits" + Signed(a.V21Hits - b.V21Hits) + "]"; }
    /// <summary>本 lane 一次/多次执行相对基线：9 计数里 runs/steps/hits/declined/heals/healActual/statHits/traitHits 逐项 == 期望，Drift delta 0，旧 _atomKit / v21 逐项 delta 0。</summary>
    static bool Delta(Kit b, Kit a, int runs, int steps, int hits, int declined, int heals, int actual, int stat, int trait)
    {
        return a.Runs - b.Runs == runs && a.Steps - b.Steps == steps && a.Hits - b.Hits == hits && a.Declined - b.Declined == declined && a.Heals - b.Heals == heals && a.HealActual - b.HealActual == actual
            && a.StatHits - b.StatHits == stat && a.TraitHits - b.TraitHits == trait && a.Drift - b.Drift == 0 && OldSame(a, b);
    }
    static bool DriftOnly(Kit b, Kit a)
    {
        return a.Drift - b.Drift == 1 && a.Runs == b.Runs && a.Steps == b.Steps && a.Hits == b.Hits && a.Declined == b.Declined && a.Heals == b.Heals && a.HealActual == b.HealActual && a.StatHits == b.StatHits && a.TraitHits == b.TraitHits && OldSame(a, b);
    }

    // ── 夹具（同 B520/B523 口径：真池 + 合成督军/部队；不跑 Unity/游戏）────────────────────────────────────────
    static CardDef Get(List<CardDef> pool, string id) { if (pool == null) return null; for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].Id == id) return pool[i]; return null; }
    static CardDef Pad(int p, int i) { return new CardDef("B526_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0); }
    static CardDef Hero(string id) { return new CardDef(id, id, "hero", "", null, "Test", 0, 0, 30, 0, null, subtype: "Warlord"); }
    /// <summary>合成普通部队（Infantry keyword5），白板 attack/health/ranged 指定；护甲 0、无静态特性。</summary>
    static CardDef Troop(string id, int attack, int health, int range)
    {
        var c = new CardDef(id, id, "unit", "", "common", "Test", 1, attack, health, range, null, subtype: "Infantry");
        c.AttachKeywordId(5);
        return c;
    }
    static BattleContext Ctx(List<CardDef> pool, int seed)
    {
        var ctx = RuleCore.NewBattle(new List<CardDef> { Hero("B526_HERO0") }, new List<CardDef> { Hero("B526_HERO1") }, seed: seed, shuffle: false, cardPool: pool);
        RuleCore.PumpActionQueues(ctx);
        for (int p = 0; p < 2; p++) { ctx.Players[p].Hand.Clear(); ctx.Players[p].Deck.Clear(); ctx.Players[p].Discard.Clear(); ctx.Players[p].Energy = 20; ctx.Players[p].MaxEnergy = 20; }
        for (int p = 0; p < 2; p++) for (int i = 0; i < 26; i++) ctx.Players[p].Deck.Add(ctx.NewInstance(Pad(p, i)));
        ctx.Active = 0; return ctx;
    }
    /// <summary>放到棋盘非督军格（BoardSpec.WarlordSlot=4 不可放；放那里会顶掉 Board[4] 的督军引用）。</summary>
    static UnitState Place(BattleContext ctx, int p, int slot, CardDef card)
    {
        if (ctx == null || card == null || !BoardSpec.IsValid(slot) || slot == BoardSpec.WarlordSlot || ctx.Players[p].Board[slot] != null) return null;
        var u = new UnitState(ctx.NewInstance(card), false) { Exhausted = false };
        u.DeployedTurn = ctx.Turn; u.PlayOrder = ctx.TakePlayOrder(); u.SetOwnerSeat(p); ctx.Players[p].Board[slot] = u; return u;
    }
    /// <summary>真手牌自然打出点定战术：手牌→扣费→离手→PlayTacticCore→PlayTacticBodyDeferred→…→TryExecuteStructuredAtomTactic→v23；chosen=targetSlot 单位。</summary>
    static int PlayTacticAt(BattleContext ctx, CardDef card, int targetSlot)
    {
        if (ctx == null || card == null) return -999;
        ctx.Players[0].Hand.Add(ctx.NewInstance(card)); int idx = ctx.Players[0].Hand.Count - 1;
        int placed;
        int code = RuleCore.PlayCard(ctx, 0, idx, targetSlot, out placed);
        RuleCore.PumpActionQueues(ctx); return code;
    }
    static bool DirectTactic(BattleContext ctx, int owner, CardDef card, UnitState chosen, out int fired) { return RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, owner, card, chosen, out fired); }
    static void EndAndPump(BattleContext ctx) { RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx); }
    static void BeginAndPump(BattleContext ctx) { RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx); }

    static int TempCount(UnitState u) { return u != null && u.TempBuffs != null ? u.TempBuffs.Count : -1; }
    static int TraitCount(UnitState u) { return u != null && u.TraitEffects != null ? u.TraitEffects.Count : -1; }
    static UnitState.TraitEffectRecord RecT(UnitState u, string key, int timingBits)
    {
        if (u == null || u.TraitEffects == null) return null;
        for (int i = 0; i < u.TraitEffects.Count; i++)
        {
            var r = u.TraitEffects[i];
            if (r != null && r.Trait == key && r.TimingBits == timingBits && r.BuffType == UnitState.BuffTypeAddTrait && !r.Extrinsic) return r;
        }
        return null;
    }
    static int RecCountT(UnitState u, string key, int timingBits)
    {
        int n = 0;
        if (u == null || u.TraitEffects == null) return 0;
        for (int i = 0; i < u.TraitEffects.Count; i++) { var r = u.TraitEffects[i]; if (r != null && r.Trait == key && r.BuffType == UnitState.BuffTypeAddTrait && r.TimingBits == timingBits && !r.Extrinsic) n++; }
        return n;
    }
    static bool RecOkT(UnitState u, string key, int value, int timingBits)
    {
        var r = RecT(u, key, timingBits);
        return r != null && r.Trait == key && r.BuffType == UnitState.BuffTypeAddTrait && r.TraitValue == value && r.TimingBits == timingBits && r.StructuredW2 && !r.Extrinsic && !r.Permanent && r.MarkOfChaosType == 0 && r.DaemonHostType == 0;
    }
    static string TraitDump(UnitState u)
    {
        if (u == null) return "null";
        var sb = new StringBuilder(); var list = u.TraitEffects;
        if (list != null) for (int i = 0; i < list.Count; i++) { var r = list[i]; if (r == null) continue; sb.Append(r.Trait).Append('=').Append(r.TraitValue).Append('@').Append(r.TimingBits).Append(r.Extrinsic ? "X" : "").Append(r.StructuredW2 ? "W" : "").Append(';'); }
        var tb = new StringBuilder();
        if (u.TempBuffs != null) for (int i = 0; i < u.TempBuffs.Count; i++) { var b = u.TempBuffs[i]; if (b == null) continue; tb.Append(b.IsKeyword ? "K:" : "N:").Append(b.Name).Append('=').Append(b.Value).Append(';'); }
        return "recs[" + sb + "] temp" + TempCount(u) + "[" + tb + "]";
    }
    /// <summary>属性/血量全貌（休眠 damage 若误施加会减 Health/触发 Hit/Death；休眠 manaBuff 不改这些；休眠 handBuff 不改这些）。</summary>
    static string CoreStats(UnitState u) { return u == null ? "null" : ("atk=" + u.Attack + " rng=" + u.RangedAttack + " arm=" + u.Armor + " hp=" + u.Health + "/" + u.MaxHealth + " alive=" + (u.IsAlive ? 1 : 0)); }
    static int EvtCount(BattleContext ctx, int from, EvtKind k) { int n = 0; for (int i = Math.Max(0, from); i < ctx.ActionLog.Count; i++) { var e = ctx.ActionLog[i]; if (e != null && e.Kind == k) n++; } return n; }
    static string EvtTail(BattleContext ctx, int from) { var sb = new StringBuilder(); for (int i = Math.Max(0, from); i < ctx.ActionLog.Count; i++) { var e = ctx.ActionLog[i]; if (e != null) sb.Append(e.Kind).Append(':' + e.Amount.ToString()).Append(' '); } return sb.ToString(); }
    static int LogIdx(BattleContext ctx, int from, string needle) { for (int i = Math.Max(0, from); i < ctx.Events.Count; i++) { string s = ctx.Events[i]; if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) return i; } return -1; }
    static int CountLog(BattleContext ctx, int from, string needle) { int n = 0; for (int i = Math.Max(0, from); i < ctx.Events.Count; i++) { string s = ctx.Events[i]; if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) n++; } return n; }
    static string LogAt(BattleContext ctx, int i) { return i >= 0 && i < ctx.Events.Count ? (ctx.Events[i] ?? "") : ""; }
    static string Tail(BattleContext ctx, int from, int max = 10) { var sb = new StringBuilder(); for (int i = Math.Max(0, from); i < ctx.Events.Count && i < from + max; i++) { string s = ctx.Events[i] ?? ""; if (s.Length > 260) s = s.Substring(0, 260); sb.Append(" || E").Append(i).Append(' ').Append(s); } return sb.ToString(); }
    static bool Empty(RuleCore.AtomRowComposerSnapshot[] a) { return a == null || a.Length == 0; }
    static string Arr(int[] a) { return a == null ? "null" : string.Join("/", Array.ConvertAll(a, x => x.ToString())); }
    static string ArrS(string[] a) { return a == null ? "null" : string.Join("/", a); }

    // ── 反射（只读内部纯函数；钉封闭白名单/真实 truth 闸位；保持 Unity Editor 程序集可编译）────────────────────────
    static readonly MethodInfo DamageWhyMi = typeof(RuleCore).GetMethod("AtomBuiltinDormantDamageWhy", BindingFlags.NonPublic | BindingFlags.Static);
    static readonly MethodInfo HandWhyMi = typeof(RuleCore).GetMethod("AtomBuiltinDormantHandBuffWhy", BindingFlags.NonPublic | BindingFlags.Static);
    static readonly MethodInfo ManaWhyMi = typeof(RuleCore).GetMethod("AtomBuiltinDormantManaBuffWhy", BindingFlags.NonPublic | BindingFlags.Static);
    static readonly MethodInfo PreambleMi = typeof(RuleCore).GetMethod("AtomBuiltinRowPreambleWhy", BindingFlags.NonPublic | BindingFlags.Static);
    static string InvokeWhy(MethodInfo mi, object arg)
    {
        try { return (string)mi.Invoke(null, new object[] { arg }); }
        catch (TargetInvocationException e) { return "<invoke-ex> " + (e.InnerException != null ? e.InnerException.GetType().Name + ": " + e.InnerException.Message : e.Message); }
        catch (Exception e) { return "<invoke-ex> " + e.GetType().Name + ": " + e.Message; }
    }
    static string DamageWhy(CardAbilitiesTruth.DamageDto d) { return DamageWhyMi == null ? "<missing DamageWhy>" : InvokeWhy(DamageWhyMi, d); }
    static string HandWhy(CardAbilitiesTruth.HandBuffDto h) { return HandWhyMi == null ? "<missing HandWhy>" : InvokeWhy(HandWhyMi, h); }
    static string ManaWhy(CardAbilitiesTruth.ManaBuffDto m) { return ManaWhyMi == null ? "<missing ManaWhy>" : InvokeWhy(ManaWhyMi, m); }
    static string Preamble(CardAbilitiesTruth.LogicDto lg) { return PreambleMi == null ? "<missing Preamble>" : InvokeWhy(PreambleMi, lg); }

    // ==================================================================================================
    //  DATA：全池认领面（10 卡精确集合/种类）/ UM54 快照逐格 / 运行期投影读数 / 旧 owner 不抢 / 邻形仍拒认
    // ==================================================================================================
    static void SectionData(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var laneIds = new List<string>(); var kindInfo = new List<string>();
        for (int i = 0; i < pool.Count; i++)
        {
            var c = pool[i]; if (c == null) continue;
            if (!RuleCore.StructuredAtomOwnsRowComposerTacticForTest(c)) continue;
            laneIds.Add(c.Id);
            var sn = RuleCore.StructuredAtomRowComposerSnapshotForTest(c);
            string ks = sn != null && sn.Length == 1 && sn[0].StepKinds != null ? string.Join("/", sn[0].StepKinds) : "?";
            kindInfo.Add(c.Id + "[" + ks + "]");
        }
        laneIds.Sort(StringComparer.Ordinal); kindInfo.Sort(StringComparer.Ordinal);
        R.Ok(laneIds.Count == 76 && string.Join(",", laneIds.ToArray()) == string.Join(",", ClaimIdsSorted), "data.pool.exactClaimSet.s515merge58Cards", "n=" + laneIds.Count + " ids=" + string.Join(",", laneIds.ToArray()));
        R.Ok(kindInfo.Count == ExpectedKindInfo.Length && string.Join(" ", kindInfo.ToArray()) == string.Join(" ", ExpectedKindInfo), "data.pool.claimKinds.exact.s515merge58Cards", string.Join(" ", kindInfo.ToArray()));
        R.Ok(KnownBoundaryDrift2Only(Now()), "data.poolScan.readonly.noCountersNoDrift", KD(Now(), Now()));

        // 会话506 基线 9 卡逐卡仍在（旧 owner 未被新策略扰动）
        int baseOk = 0; var baseBad = new List<string>();
        for (int i = 0; i < Baseline506Ids.Length; i++)
        {
            var c = Get(pool, Baseline506Ids[i]); bool owns = c != null && RuleCore.StructuredAtomOwnsRowComposerTacticForTest(c); var sn = owns ? RuleCore.StructuredAtomRowComposerSnapshotForTest(c) : null;
            if (owns && sn != null && sn.Length == 1) baseOk++; else baseBad.Add(Baseline506Ids[i]);
        }
        R.Ok(baseOk == 9 && baseBad.Count == 0, "data.baseline506.nineCards.stillOwned.snapshot1", "ok=" + baseOk + "/9 bad=" + string.Join(",", baseBad.ToArray()));

        // UM54 快照逐格：两行 ca30；row0 AddStats 永久 armour+1；row1 AddTrait camouflage(985) tv0 永久；休眠 handBuff/manaBuff 不入 row.Dormant（只入闸）⇒ Dormant 仅 bt3 的 BuffType/BuffTrait 被填。
        var um54 = Get(pool, IdUm54);
        var s = um54 != null ? RuleCore.StructuredAtomRowComposerSnapshotForTest(um54) : null;
        R.Ok(s != null && s.Length == 1, "data.UM54.snapshot1", "len=" + (s == null ? -1 : s.Length));
        if (s != null && s.Length == 1)
        {
            var x = s[0];
            R.Ok(x.CardId == IdUm54 && x.Name == "Light Cover" && x.Lane == Lane && x.CardType == 20 && x.Keyword == 0 && x.Targeted == 1 && x.MaxTargets == 0 && x.HasActiveAbility == 0 && x.HasAlternativeAbility == 0 && x.StepKinds.Length == 2 && x.LogicCanons.Length == 2,
                "data.UM54.snapshot.header", "id=" + x.CardId + " name=" + x.Name + " lane=" + x.Lane + " ct=" + x.CardType + " targeted=" + x.Targeted + " maxTargets=" + x.MaxTargets);
            R.Ok(ArrS(x.StepKinds) == "AddStats/AddTrait" && Arr(x.StepCa) == "30/30", "data.UM54.snapshot.steps.AddStats_then_AddTrait.ca30both", ArrS(x.StepKinds) + " ca=" + Arr(x.StepCa));
            R.Ok(Arr(x.StepAmount) == "0/0" && Arr(x.StepMelee) == "0/0" && Arr(x.StepRanged) == "0/0" && Arr(x.StepArmour) == "1/0" && Arr(x.StepHealth) == "0/0" && Arr(x.StepTraits) == "0/985" && Arr(x.StepTraitValues) == "0/0" && Arr(x.StepExpiry) == "0/0",
                "data.UM54.snapshot.payload.armour1perm_trait985tv0perm", "arm=" + Arr(x.StepArmour) + " traits=" + Arr(x.StepTraits) + " tv=" + Arr(x.StepTraitValues) + " exp=" + Arr(x.StepExpiry));
            R.Ok(Arr(x.StepDormantBuffType) == "0/3" && Arr(x.StepDormantBuffTrait) == "0/985" && Arr(x.StepDormantBuffTraitValue) == "0/0" && Arr(x.StepDormantBuffMelee) == "0/0" && Arr(x.StepDormantBuffRanged) == "0/0" && Arr(x.StepDormantBuffArmour) == "0/0" && Arr(x.StepDormantBuffHealth) == "0/0" && Arr(x.StepDormantBuffExpiry) == "0/0" && Arr(x.StepDormantHeal) == "0/0",
                "data.UM54.snapshot.dormantOnlyBt3Meta.handBuffManaBuffNotStoredInRowDormant", "bt=" + Arr(x.StepDormantBuffType) + " tr=" + Arr(x.StepDormantBuffTrait) + " heal=" + Arr(x.StepDormantHeal));
        }
        // 运行期投影读数（真 CardDef/CardDatabase）：abilityBuffs 4 行 = 每行 buffEffect 行 + handBuff 休眠镜像行（IsHandBuff=true）；abilityMana 不落 ca30 残块 ⇒ 两行 null。
        var bs = um54 != null ? CardDatabase.AbilityBuffsOf(um54) : null;
        R.Ok(bs != null && bs.Count == 4, "data.UM54.runtimeBuffs.count4.buffAndHandPerRow", "n=" + (bs == null ? -1 : bs.Count));
        if (bs != null && bs.Count == 4)
        {
            bool pat = bs[0] != null && bs[0].Ab == 0 && bs[0].Lg == 0 && !bs[0].IsHandBuff && bs[0].BuffType == 1 && bs[0].ArmourChange == 1 && bs[0].UntilEndOfTurn == 0
                && bs[1] != null && bs[1].Ab == 0 && bs[1].Lg == 0 && bs[1].IsHandBuff && bs[1].BuffType == 2 && bs[1].UntilEndOfTurn == 1 && bs[1].CostChange == -1 && bs[1].CostValueOptions == 0 && bs[1].PlayersAffected == 0 && bs[1].LimitedUses == 1 && bs[1].NumberOfUses == 1
                && bs[2] != null && bs[2].Ab == 0 && bs[2].Lg == 1 && !bs[2].IsHandBuff && bs[2].BuffType == 3 && bs[2].Trait == 985 && bs[2].TraitValue == 0 && bs[2].UntilEndOfTurn == 0
                && bs[3] != null && bs[3].Ab == 0 && bs[3].Lg == 1 && bs[3].IsHandBuff && bs[3].BuffType == 2 && bs[3].UntilEndOfTurn == 1 && bs[3].CostChange == -1 && bs[3].PlayersAffected == 0 && bs[3].LimitedUses == 1 && bs[3].NumberOfUses == 1;
            R.Ok(pat, "data.UM54.runtimeBuffs.pattern.buffRow0bt1arm1perm_handRow0bt2costm1eot_buffRow1bt3trait985_handRow1", "n=" + bs.Count);
            var c1 = bs[1] != null ? bs[1].Criteria : null; var c3 = bs[3] != null ? bs[3].Criteria : null;
            R.Ok(c1 != null && c1.TargetsAffected == 50 && c1.FriendlyUnits == 1 && c1.EnemyUnits == 0 && c1.IncludeMinions == 1 && c1.IncludeSpells == 1 && c1.IncludeHero == 0 && c1.PlayerTurn == -1
                && c3 != null && c3.TargetsAffected == 50 && c3.FriendlyUnits == 1 && c3.EnemyUnits == 0 && c3.IncludeMinions == 1 && c3.IncludeSpells == 1 && c3.IncludeHero == 0,
                "data.UM54.runtimeHandBuff.criteria.ta50_friendly1_minions1_spells1_restNeutral", "c1.ta=" + (c1 == null ? -1 : c1.TargetsAffected) + " c3.ta=" + (c3 == null ? -1 : c3.TargetsAffected) + " c1.playerTurn=" + (c1 == null ? -2 : c1.PlayerTurn));
        }
        R.Ok(um54 != null && um54.AbilityManaBuffAt(0, 0) == null && um54.AbilityManaBuffAt(0, 1) == null && um54.AbilityManaBuffSole() == null && um54.HasAbilityManaBuff, "data.UM54.runtimeMana.ca30dormantManaBuffNotProjected.bothRowsNull.columnKnown", "m0=" + (um54 != null && um54.AbilityManaBuffAt(0, 0) != null) + " m1=" + (um54 != null && um54.AbilityManaBuffAt(0, 1) != null));
        R.Ok(um54 != null && um54.AbilityHealAt(0, 0) == null && um54.AbilityHealAt(0, 1) == null && um54.HasAbilityHeal && um54.AbilityDamageAt(0, 0) != null && um54.AbilityDamageAt(0, 1) != null && um54.AbilityDamageAt(0, 0).Min == 0 && um54.AbilityDamageAt(0, 0).Max == 0 && um54.AbilityDamageAt(0, 0).Type == 0 && um54.AbilityDamageAt(0, 0).ValueOptions == 0, "data.UM54.runtimeHealDamage.healRowsNull.damageZeroRowsProjected", "heal0=" + (um54 != null && um54.AbilityHealAt(0, 0) != null));
        R.Ok(KnownBoundaryDrift2Only(Now()), "data.UM54.reads.readonly.noCountersNoDrift", KD(Now(), Now()));

        // 旧 owner 不抢：逐个 gate=false + 快照空
        var oldBad = new List<string>();
        for (int i = 0; i < OldOwnerProbes.Length; i++)
        {
            var c = Get(pool, OldOwnerProbes[i]);
            bool ok = c != null && !RuleCore.StructuredAtomOwnsRowComposerTacticForTest(c) && Empty(RuleCore.StructuredAtomRowComposerSnapshotForTest(c));
            if (!ok) oldBad.Add(OldOwnerProbes[i] + "(present=" + (c != null) + ")");
        }
        R.Ok(oldBad.Count == 0, "data.oldOwners.v21v18factAndOlderAtomLane.notStolen.gateFalse.snapshotEmpty", "probes=" + OldOwnerProbes.Length + " bad=" + string.Join(",", oldBad.ToArray()));
        R.Ok(KnownBoundaryDrift2Only(Now()), "data.oldOwners.zeroCountersZeroDrift", KD(Now(), Now()));

        // 邻形仍拒认
        var ringBad = new List<string>();
        for (int i = 0; i < RingRejected.Length; i++)
        {
            var c = Get(pool, RingRejected[i]);
            bool ok = c != null && !RuleCore.StructuredAtomOwnsRowComposerTacticForTest(c) && Empty(RuleCore.StructuredAtomRowComposerSnapshotForTest(c));
            if (!ok) ringBad.Add(RingRejected[i] + "(present=" + (c != null) + ")");
        }
        R.Ok(ringBad.Count == 0, "data.ringRejected.stillNotClaimed.gateFalse.snapshotEmpty", "probes=" + RingRejected.Length + " bad=" + string.Join(",", ringBad.ToArray()));
        R.Ok(KnownBoundaryDrift2Only(Now()), "data.ringRejected.onlyKnownBoundaryDrift2NoExecCounters", KD(Now(), Now()));
        ResetMine();
    }

    // ==================================================================================================
    //  SHAPE：三个封闭休眠解码器的白名单逐格（直接调内部纯函数）；真实 truth 的闸位读数
    // ==================================================================================================
    static void SectionShape(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        R.Ok(DamageWhyMi != null && HandWhyMi != null && ManaWhyMi != null && PreambleMi != null, "shape.reflection.fourHelpersLocated", "dmg=" + (DamageWhyMi != null) + " hand=" + (HandWhyMi != null) + " mana=" + (ManaWhyMi != null) + " preamble=" + (PreambleMi != null));
        if (DamageWhyMi == null || HandWhyMi == null || ManaWhyMi == null || PreambleMi == null) return;
        var tc54 = CardAbilitiesTruth.Find(IdUm54); var tc35 = CardAbilitiesTruth.Find("GOF35"); var tc36 = CardAbilitiesTruth.Find("GOF36"); var tc74 = CardAbilitiesTruth.Find("GOF74"); var tc60 = CardAbilitiesTruth.Find("SOR60");
        R.Ok(tc54 != null && tc35 != null && tc36 != null && tc74 != null && tc60 != null, "shape.truth.located.UM54_GOF35_GOF36_GOF74_SOR60", "ok");
        if (tc54 == null) return;
        // ① damage 封闭族：中性/固定正等值 Normal vo0 放行；区间/非 Normal/动态 vo/非正 拒认
        R.Ok(DamageWhy(null) == null && DamageWhy(new CardAbilitiesTruth.DamageDto()) == null && DamageWhy(new CardAbilitiesTruth.DamageDto { minDamage = 1, maxDamage = 1, damageType = 0, valueOptions = 0 }) == null && DamageWhy(new CardAbilitiesTruth.DamageDto { minDamage = 7, maxDamage = 7, damageType = 0, valueOptions = 0 }) == null,
            "shape.damage.accept.neutral_and_fixedPositiveEqualNormalVo0", "d1=" + (DamageWhy(new CardAbilitiesTruth.DamageDto { minDamage = 1, maxDamage = 1 }) ?? "null"));
        string dRange = DamageWhy(new CardAbilitiesTruth.DamageDto { minDamage = 1, maxDamage = 2, damageType = 0, valueOptions = 0 });
        string dType = DamageWhy(new CardAbilitiesTruth.DamageDto { minDamage = 1, maxDamage = 1, damageType = 5, valueOptions = 0 });
        string dVo = DamageWhy(new CardAbilitiesTruth.DamageDto { minDamage = 3, maxDamage = 5, damageType = 5, valueOptions = 8 });
        string dNeg = DamageWhy(new CardAbilitiesTruth.DamageDto { minDamage = -1, maxDamage = -1, damageType = 0, valueOptions = 0 });
        string dZeroMin = DamageWhy(new CardAbilitiesTruth.DamageDto { minDamage = 0, maxDamage = 2, damageType = 0, valueOptions = 0 });
        R.Ok(dRange != null && dType != null && dVo != null && dNeg != null && dZeroMin != null && dRange.IndexOf("<invoke-ex>", StringComparison.Ordinal) < 0, "shape.damage.reject.range_nonNormal_randomDice_vo8_negative_zeroRange", "range=" + dRange + " type=" + dType + " vo=" + dVo + " neg=" + dNeg);
        // ② handBuff 封闭族：真值（UM54 两行）放行；中性放行；每格越界逐项拒认
        R.Ok(HandWhy(null) == null && HandWhy(new CardAbilitiesTruth.HandBuffDto()) == null && HandWhy(tc54.abilities[0].logic[0].handBuff) == null && HandWhy(tc54.abilities[0].logic[1].handBuff) == null, "shape.handBuff.accept.neutral_and_realUM54BothRows", "r0=" + (HandWhy(tc54.abilities[0].logic[0].handBuff) ?? "null"));
        CardAbilitiesTruth.BuffDto ce0 = tc54.abilities[0].logic[0].handBuff.cardEffect; CardAbilitiesTruth.CriteriaDto hc0 = tc54.abilities[0].logic[0].handBuff.targetCriteria;
        int oCost = ce0.costChange, oBt = ce0.buffType, oEot = ce0.untilEndOfTurn, oPts = ce0.untilPlayerTurnStart, oCvo = ce0.costValueOptions, oRnd = ce0.randomValueChange, oDns = ce0.doNotStack, oPerm = ce0.permanentBuff;
        string oEtext = ce0.effectText;
        int oLim = tc54.abilities[0].logic[0].handBuff.limitedUses, oNou = tc54.abilities[0].logic[0].handBuff.numberOfUses, oPa = tc54.abilities[0].logic[0].handBuff.playersAffected;
        int oTa = hc0.targetsAffected, oFu = hc0.friendlyUnits, oEu = hc0.enemyUnits, oEh = hc0.includeHero, oEm = hc0.includeMinions, oEs = hc0.includeSpells, oKw = hc0.keywordFilter, oMax = hc0.maxTargets, oCond = hc0.conditionsFilter;
        string badHb = null; var hbFail = new List<string>();
        Action<string> HB = delegate(string name) { if (HandWhy(tc54.abilities[0].logic[0].handBuff) == null || HandWhy(tc54.abilities[0].logic[0].handBuff).StartsWith("<invoke-ex>", StringComparison.Ordinal)) hbFail.Add(name); };
        ce0.costChange = -2; HB("cost-2"); ce0.costChange = oCost;
        ce0.costChange = 0; HB("cost0"); ce0.costChange = oCost;
        ce0.buffType = 1; HB("bt1"); ce0.buffType = oBt;
        ce0.untilEndOfTurn = 0; HB("eot0"); ce0.untilEndOfTurn = oEot;
        ce0.untilPlayerTurnStart = 1; HB("pts1"); ce0.untilPlayerTurnStart = oPts;
        ce0.costValueOptions = 1; HB("costVo1"); ce0.costValueOptions = oCvo;
        ce0.randomValueChange = 1; HB("random1"); ce0.randomValueChange = oRnd;
        ce0.doNotStack = 1; HB("doNotStack1"); ce0.doNotStack = oDns;
        ce0.permanentBuff = 1; HB("permanent1"); ce0.permanentBuff = oPerm;
        ce0.effectText = "B526"; HB("effectText"); ce0.effectText = oEtext;
        ce0.untilNextAttack = 1; HB("untilNextAttack"); ce0.untilNextAttack = 0;
        tc54.abilities[0].logic[0].handBuff.limitedUses = 2; HB("limitedUses2"); tc54.abilities[0].logic[0].handBuff.limitedUses = oLim;
        tc54.abilities[0].logic[0].handBuff.numberOfUses = 0; HB("numberOfUses0"); tc54.abilities[0].logic[0].handBuff.numberOfUses = oNou;
        tc54.abilities[0].logic[0].handBuff.playersAffected = 10; HB("playersAffected10"); tc54.abilities[0].logic[0].handBuff.playersAffected = oPa;
        hc0.targetsAffected = 30; HB("ta30"); hc0.targetsAffected = oTa;
        hc0.friendlyUnits = 0; HB("friendly0"); hc0.friendlyUnits = oFu;
        hc0.enemyUnits = 1; HB("enemy1"); hc0.enemyUnits = oEu;
        hc0.includeHero = 1; HB("includeHero1"); hc0.includeHero = oEh;
        hc0.includeMinions = 0; HB("includeMinions0"); hc0.includeMinions = oEm;
        hc0.includeSpells = 0; HB("includeSpells0"); hc0.includeSpells = oEs;
        hc0.keywordFilter = 5; HB("keywordFilter5"); hc0.keywordFilter = oKw;
        hc0.maxTargets = 1; HB("maxTargets1"); hc0.maxTargets = oMax;
        hc0.conditionsFilter = 243; HB("conditionsFilter243"); hc0.conditionsFilter = oCond;
        var savedCe = tc54.abilities[0].logic[0].handBuff.cardEffect; tc54.abilities[0].logic[0].handBuff.cardEffect = null; HB("cardEffectNull"); tc54.abilities[0].logic[0].handBuff.cardEffect = savedCe;
        var savedTc = tc54.abilities[0].logic[0].handBuff.targetCriteria; tc54.abilities[0].logic[0].handBuff.targetCriteria = null; HB("targetCriteriaNull"); tc54.abilities[0].logic[0].handBuff.targetCriteria = savedTc;
        badHb = string.Join(",", hbFail.ToArray());
        R.Ok(HandWhy(tc54.abilities[0].logic[0].handBuff) == null && hbFail.Count == 0, "shape.handBuff.reject.eachLeafOutsideClosedFamily", "fail=" + (badHb.Length == 0 ? "-" : badHb));
        // ③ manaBuff 封闭族：中性/真值放行；每格越界逐项拒认
        var mb0 = tc54.abilities[0].logic[0].manaBuff;
        R.Ok(ManaWhy(null) == null && ManaWhy(new CardAbilitiesTruth.ManaBuffDto()) == null && ManaWhy(mb0) == null && ManaWhy(tc54.abilities[0].logic[1].manaBuff) == null, "shape.manaBuff.accept.neutral_and_realUM54BothRows", "r0=" + (ManaWhy(mb0) ?? "null"));
        int mA = mb0.manaAmount, mF = mb0.friendlyPlayer, mR = mb0.refillMana, mE = mb0.enemyPlayer, mC = mb0.createMana, mT = mb0.untilEndOfTurn, mP = mb0.psychicMana, mPl = mb0.plasmaMana, mS = mb0.spiritStoneMana, mFa = mb0.faithMana, mQ = mb0.questPoints;
        var mbFail = new List<string>();
        Action<string> MB = delegate(string name) { string w = ManaWhy(mb0); if (w == null || w.StartsWith("<invoke-ex>", StringComparison.Ordinal)) mbFail.Add(name); };
        mb0.manaAmount = 2; MB("amount2"); mb0.manaAmount = mA;
        mb0.manaAmount = 0; MB("amount0"); mb0.manaAmount = mA;
        mb0.friendlyPlayer = 0; MB("friendly0"); mb0.friendlyPlayer = mF;
        mb0.refillMana = 0; MB("refill0"); mb0.refillMana = mR;
        mb0.enemyPlayer = 1; MB("enemy1"); mb0.enemyPlayer = mE;
        mb0.createMana = 1; MB("create1"); mb0.createMana = mC;
        mb0.untilEndOfTurn = 1; MB("eot1"); mb0.untilEndOfTurn = mT;
        mb0.psychicMana = 1; MB("psychic1"); mb0.psychicMana = mP;
        mb0.plasmaMana = 1; MB("plasma1"); mb0.plasmaMana = mPl;
        mb0.spiritStoneMana = 1; MB("spiritStone1"); mb0.spiritStoneMana = mS;
        mb0.faithMana = 1; MB("faith1"); mb0.faithMana = mFa;
        mb0.questPoints = 1; MB("quest1"); mb0.questPoints = mQ;
        R.Ok(ManaWhy(mb0) == null && mbFail.Count == 0, "shape.manaBuff.reject.eachLeafOutsideClosedFamily", "fail=" + (mbFail.Count == 0 ? "-" : string.Join(",", mbFail.ToArray())));
        // ④ 真实 truth 闸位：SOR60 row0（ca30 bt1 EOT melee+2 ta10 + 休眠固定 damage{1..1} Normal vo0）现能过 preamble（随后被 row1 ta113/row2 ca60 挡住整卡）；GOF35/GOF36/GOF74 的 furtherMultiplier=1 仍在 preamble 被拒（修饰不放宽）。
        R.Ok(tc60 != null && Preamble(tc60.abilities[0].logic[0]) == null, "shape.realTruth.SOR60.row0.ca30DormantDamageFixedNormal_passesPreamble", "why=" + (tc60 == null ? "no-truth" : (Preamble(tc60.abilities[0].logic[0]) ?? "null")));
        string p35a = tc35 != null ? Preamble(tc35.abilities[0].logic[0]) : null, p35b = tc35 != null ? Preamble(tc35.abilities[0].logic[1]) : null, p36 = tc36 != null ? Preamble(tc36.abilities[0].logic[0]) : null, p74 = tc74 != null ? Preamble(tc74.abilities[0].logic[1]) : null;
        R.Ok(p35a != null && p35a.IndexOf("furtherMultiplier=1", StringComparison.Ordinal) >= 0 && p35b != null && p35b.IndexOf("furtherMultiplier=1", StringComparison.Ordinal) >= 0 && p36 != null && p36.IndexOf("furtherMultiplier=1", StringComparison.Ordinal) >= 0 && p74 != null && p74.IndexOf("furtherMultiplier=1", StringComparison.Ordinal) >= 0,
            "shape.realTruth.GOF35_GOF36_GOF74.furtherMultiplierNotRelaxed.preambleRejects", "GOF35r0=" + p35a + " | GOF35r1=" + p35b + " | GOF36r0=" + p36 + " | GOF74r1=" + p74);
        R.Ok(DamageWhy(tc35.abilities[0].logic[0].damage) == null && HandWhy(tc54.abilities[0].logic[0].handBuff) == null && ManaWhy(tc54.abilities[0].logic[0].manaBuff) == null && AllZero(Now()), "shape.helpers.pureRead.noCountersNoDrift", KD(Now(), Now()));
        ResetMine();
    }

    // ==================================================================================================
    //  POS：UM54 Light Cover 真手牌自然出牌（0 费；目标己方 Infantry）——活性 bt1 护甲+1 永久 + bt3 隐蔽 985 永久；
    //       同行休眠 handBuff（手牌减费 bt2 cost-1 EOT）/ manaBuff（+1 能量/补能）⛔ 不施加；休眠 damage 测试见 NEG/EDGE。
    // ==================================================================================================
    static void PosUm54NaturalMain(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 10); var p0 = ctx.Players[0]; var p1 = ctx.Players[1]; var h0 = p0.Warlord; var h1 = p1.Warlord; var card = Get(pool, IdUm54);
        var target = Place(ctx, 0, 2, Troop("B526_UM54_TARGET_INFANTRY", 2, 5, 1));
        var ally = Place(ctx, 0, 6, Troop("B526_UM54_ALLY_OTHER", 3, 6, 2));
        var enemy = Place(ctx, 1, 0, Troop("B526_UM54_ENEMY_A", 2, 4, 1));
        var enemy2 = Place(ctx, 1, 2, Troop("B526_UM54_ENEMY_B", 4, 7, 3));
        if (card == null || target == null || ally == null || enemy == null || enemy2 == null || h0 == null || h1 == null) { R.Ok(false, "pos.UM54.main.setup", "missing card/units"); return; }
        // 能量不设满：20/20 会掩盖「休眠 manaBuff 若被误施加」；设 p0=10/20、p1=7/20，打出 0 费后必须原样 10/7（既不 -cost 也不 +1/refill/create）。
        p0.Energy = 10; p0.MaxEnergy = 20; p1.Energy = 7; p1.MaxEnergy = 20;
        string stT = CoreStats(target), stA = CoreStats(ally), stE = CoreStats(enemy), stE2 = CoreStats(enemy2), stH0 = CoreStats(h0), stH1 = CoreStats(h1);
        int handEff0 = p0.HandEffectRecords.Count, handEff1 = p1.HandEffectRecords.Count;
        int deck0 = p0.Deck.Count, disc0 = p0.Discard.Count, hand1 = p1.Hand.Count, ri0 = ctx.RandomNumbersIndex, al0 = ctx.ActionLog.Count, ev0 = ctx.Events.Count; Kit k0 = Now();
        int code = PlayTacticAt(ctx, card, 2);
        string p = "pos.UM54.main.";
        R.Ok(code == RuleCodes.OK && p0.Energy == 10 && p0.MaxEnergy == 20 && p1.Energy == 7 && p1.MaxEnergy == 20 && p0.Hand.Count == 0 && p0.Discard.Count == disc0 + 1 && p0.Deck.Count == deck0 && p1.Hand.Count == hand1 && p0.Board[BoardSpec.WarlordSlot] == h0,
            p + "naturalPlayCard.OK.cost0.energyStays10_noDormantManaGainOrRefill.noCostReductionEffect.leftHand.discard1.deckUntouched", "code=" + code + " p0 energy=" + p0.Energy + "/" + p0.MaxEnergy + " p1 energy=" + p1.Energy + " hand=" + p0.Hand.Count + " discard=" + p0.Discard.Count + " deck=" + p0.Deck.Count + " " + Tail(ctx, ev0, 4));
        R.Ok(p0.HandEffectRecords.Count == handEff0 && p1.HandEffectRecords.Count == handEff1 && handEff0 == 0 && handEff1 == 0, p + "dormantHandBuffNotApplied.handEffectRecordsStay0BothPlayers", "p0=" + p0.HandEffectRecords.Count + " p1=" + p1.HandEffectRecords.Count);
        // row0 ca30 bt1 armour+1 永久：只改护甲；攻/远/血/上限全不动、无 TempBuff；记录只有 row1 的 1 条 camouflage。
        R.Ok(target.IsAlive && target.Armor == 1 && target.Attack == 2 && target.RangedAttack == 1 && target.Health == 5 && target.MaxHealth == 5 && TempCount(target) == 0 && TraitCount(target) == 1,
            p + "row0.addStats.armour0to1Permanent.attackRangeHealthMaxHealthUnchanged.onlyOneTraitRecordFromRow1", CoreStats(target) + " " + TraitDump(target));
        // row1 ca30 bt3 camouflage(985) tv0 永久：KwValue=1、记录 timing0 / StructuredW2 / 非 extrinsic / 无 TempBuff、恰 1 条；331 stealthOrCamouflage 判真。
        R.Ok(target.Has("camouflage") && target.KwValue("camouflage") == 1 && RecOkT(target, "camouflage", 1, 0) && RecCountT(target, "camouflage", 0) == 1 && RecCountT(target, "camouflage", 2) == 0 && ConditionEval.MeetsUnit(ctx, target, 331) == true,
            p + "row1.addTrait.camouflage985tv0Permanent.kw1.recTiming0.W2.noTemp.meets331", TraitDump(target) + " meets331=" + ConditionEval.MeetsUnit(ctx, target, 331));
        // 休眠 damage/handBuff/manaBuff 未施加：其余单位/双方督军属性与血量逐字不变；目标血量也未变（无伤害/无治疗）；无敌方/友方第二人获得护甲或隐蔽。
        R.Ok(CoreStats(ally) == stA && CoreStats(h0) == stH0 && CoreStats(enemy) == stE && CoreStats(enemy2) == stE2 && CoreStats(h1) == stH1 && target.Health == 5,
            p + "dormantBlocksNotApplied.otherAllyHeroEnemiesAndTargetHealthUntouched", CoreStats(ally) + " | " + CoreStats(h0) + " | " + CoreStats(enemy) + " | " + CoreStats(enemy2) + " | " + CoreStats(h1));
        R.Ok(ally.Armor == 0 && h0.Armor == 0 && enemy.Armor == 0 && enemy2.Armor == 0 && h1.Armor == 0 && !ally.Has("camouflage") && !h0.Has("camouflage") && !enemy.Has("camouflage") && !enemy2.Has("camouflage") && !h1.Has("camouflage") && TempCount(ally) == 0 && TempCount(h0) == 0 && TempCount(enemy) == 0 && TempCount(enemy2) == 0 && TempCount(h1) == 0 && TraitCount(enemy) == 0 && TraitCount(enemy2) == 0 && TraitCount(ally) == 0 && TraitCount(h0) == 0 && TraitCount(h1) == 0,
            p + "ta30Chosen.onlyChosenTargetAffected.noArmourOrCamouflageElsewhere.noTempAnywhere", "ally arm=" + ally.Armor + " h0 arm=" + h0.Armor + " enemy arm=" + enemy.Armor + " h1 arm=" + h1.Armor);
        // ActionLog 无伤害/阵亡/召唤/抽牌/治疗/资源事件（休眠 damage/handBuff/manaBuff/summon 均未走任何结算口）；只有打出的 Play 事件。
        R.Ok(EvtCount(ctx, al0, EvtKind.Hit) == 0 && EvtCount(ctx, al0, EvtKind.Death) == 0 && EvtCount(ctx, al0, EvtKind.Attack) == 0 && EvtCount(ctx, al0, EvtKind.Deploy) == 0 && EvtCount(ctx, al0, EvtKind.Draw) == 0 && EvtCount(ctx, al0, EvtKind.Heal) == 0 && EvtCount(ctx, al0, EvtKind.GainFaith) == 0 && EvtCount(ctx, al0, EvtKind.GainSpirit) == 0 && EvtCount(ctx, al0, EvtKind.GainQuest) == 0,
            p + "actionLog.noHitNoDeathNoAttackNoDeployNoDrawNoHealNoFactionGain.dormantBlocksProducedNoEvents", EvtTail(ctx, al0));
        // v23 九计数：runs1 steps2 hits2(stat1+trait1) declined0 drift0 heals0 healActual0 statHits1 traitHits1；旧 _atomKit / v21 全 0 delta。
        R.Ok(Delta(k0, Now(), 1, 2, 2, 0, 0, 0, 1, 1), p + "counters.runs1_steps2_hits2_declined0_drift0_heals0_healActual0_statHits1_traitHits1.oldZero", KD(k0, Now()));
        R.Ok(ctx.RandomNumbersIndex == ri0 && Drift == 0, p + "zeroRng.noDrift", "ri " + ri0 + "→" + ctx.RandomNumbersIndex + " drift=" + Drift);
        // 日志：恰 5 行本 lane（row0 target+summary、row1 target+summary、final），无旧正文日志「战术卡：「」。
        int i0 = LogIdx(ctx, ev0, "原子引擎[RowComposer]·UM54·step0：「" + target.Name + "」");
        int i0s = LogIdx(ctx, ev0, "原子引擎[RowComposer]·UM54·step0：ca30 buffOthers 永久 addStats");
        int i1 = LogIdx(ctx, ev0, "原子引擎[RowComposer]·UM54·step1：「" + target.Name + "」");
        int i1s = LogIdx(ctx, ev0, "原子引擎[RowComposer]·UM54·step1：ca30 buffOthers 永久 addTrait(3) camouflage(985)");
        int iF = LogIdx(ctx, ev0, "原子引擎[RowComposer]·UM54·tactic：v23 通用行序列组合结算完成 2 步");
        R.Ok(i0 >= 0 && i0s > i0 && i1 > i0s && i1s > i1 && iF > i1s && CountLog(ctx, ev0, "原子引擎[RowComposer]") == 5 && CountLog(ctx, ev0, "原子引擎[") == 5 && CountLog(ctx, ev0, "战术卡：「") == 0,
            p + "logs.truthOrder.step0Target_step0Summary_step1Target_step1Summary_final.5linesOnlyOurs.noLegacyBody", "i0@" + i0 + " i0s@" + i0s + " i1@" + i1 + " i1s@" + i1s + " final@" + iF + " ours=" + CountLog(ctx, ev0, "原子引擎[RowComposer]") + " legacy=" + CountLog(ctx, ev0, "战术卡：「"));
        string L0 = LogAt(ctx, i0), L0s = LogAt(ctx, i0s), L1 = LogAt(ctx, i1), L1s = LogAt(ctx, i1s), LF = LogAt(ctx, iF);
        R.Ok(L0.Contains("ca30 buffOthers 永久 addStats melee+0 ranged+0 armour+1 health+0 ⇒ 已施加") && L0.Contains("arm 0→1") && L0.Contains("hp 5/5→5/5") && L0.Contains("永久无 TempBuff") && L0.Contains("唯一原语 ScbApplyAddStats") && !L0.Contains("休眠 manaBuff 已施加"),
            p + "log.step0.addStats.armourPlus1Permanent.scb.hpUnchanged", L0);
        R.Ok(L0s.Contains("ca30 buffOthers 永久 addStats（ta30_chosen · 固定值 fold=1 · 休眠残键只入闸/投影、⛔不施放）⇒ 目标 1 个 · 成功 1"), p + "log.step0.summary.targets1success1.dormantWording", L0s);
        R.Ok(L1.Contains("ca30 buffOthers addTrait(3) camouflage(985) traitValue=0（写入层数 1）永久 ⇒ 已施加 KwValue 0→1 永久无 TempBuff（唯一原语 TbApplyTrait）"), p + "log.step1.addTrait.camouflage985.tv0Perm.kw0to1.tbApplyTrait", L1);
        R.Ok(L1s.Contains("ca30 buffOthers 永久 addTrait(3) camouflage(985) traitValue=0（写入层数 1 · ta30_chosen · 休眠属性残键只入闸/投影、⛔不施加）⇒ 目标 1 个 · 成功 1"), p + "log.step1.summary.targets1success1", L1s);
        R.Ok(LF.Contains("fired=2 runs=1 steps=2 hits=2 declined=0 drift=0 heals=0 healActual=0 statHits=1 traitHits=1"), p + "log.finalCounters", LF);
        R.Ok(L0.IndexOf("1 damage", StringComparison.Ordinal) < 0 && L0.IndexOf("Hit", StringComparison.Ordinal) < 0 && CountLog(ctx, ev0, "LineA.FixedDamage") == 0 && CountLog(ctx, ev0, "HealUnit") == 0, p + "logs.noDamageNoHealNoLineAHandlers", L0);
        // 永久：己方回合末 → 敌方回合开始 → 敌方回合末 → 施放者下回合开始：护甲+1 与隐蔽仍在、属性/血量不变、无 TempBuff、计数冻结。
        Kit kAfter = Now();
        EndAndPump(ctx);
        R.Ok(ctx.Active == 1 && target.Armor == 1 && target.Attack == 2 && target.RangedAttack == 1 && target.Health == 5 && target.MaxHealth == 5 && target.KwValue("camouflage") == 1 && RecOkT(target, "camouflage", 1, 0) && TempCount(target) == 0 && SameKit(kAfter, Now()), p + "ownEndTurn.armourAndCamouflageKeptPerm.attackRangeHealthUnchanged.countersFrozen", "active=" + ctx.Active + " " + CoreStats(target) + " " + TraitDump(target));
        BeginAndPump(ctx);
        R.Ok(ctx.Active == 1 && target.Armor == 1 && target.KwValue("camouflage") == 1 && TempCount(target) == 0 && SameKit(kAfter, Now()), p + "opponentTurnStart.kept.noTempBuff", "active=" + ctx.Active + " " + CoreStats(target));
        EndAndPump(ctx);
        R.Ok(ctx.Active == 0 && target.Armor == 1 && target.KwValue("camouflage") == 1 && TempCount(target) == 0 && SameKit(kAfter, Now()), p + "opponentEndTurn.kept", "active=" + ctx.Active + " " + CoreStats(target));
        BeginAndPump(ctx);
        R.Ok(ctx.Active == 0 && target.IsAlive && target.Armor == 1 && target.Attack == 2 && target.RangedAttack == 1 && target.Health == 5 && target.MaxHealth == 5 && target.Has("camouflage") && target.KwValue("camouflage") == 1 && RecOkT(target, "camouflage", 1, 0) && RecCountT(target, "camouflage", 0) == 1 && TempCount(target) == 0 && TraitCount(target) == 1
            && CoreStats(ally) == stA && CoreStats(h0) == stH0 && CoreStats(enemy) == stE && CoreStats(enemy2) == stE2 && CoreStats(h1) == stH1 && EvtCount(ctx, al0, EvtKind.Hit) == 0 && EvtCount(ctx, al0, EvtKind.Heal) == 0 && ctx.RandomNumbersIndex == ri0 && SameKit(kAfter, Now()),
            p + "afterFullCycle.noSecondLayerNoStatDriftNoDamageNoHeal.othersUntouched.zeroRng.countersFrozen", "active=" + ctx.Active + " " + CoreStats(target) + " " + TraitDump(target));
        ResetMine();
    }

    /// <summary>EDGE：无点选目标（chosen=null）直调原子公共入口 ⇒ ta30 Empty；两行仍按 truth 行序执行但 0 目标：runs+1 steps+2 hits0 declined+1，零状态零 RNG。</summary>
    static void PosUm54NoChosenTarget(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 20); var p0 = ctx.Players[0]; var p1 = ctx.Players[1]; var card = Get(pool, IdUm54);
        var target = Place(ctx, 0, 2, Troop("B526_UM54_NOCHOSEN_TARGET", 2, 5, 1));
        if (card == null || target == null) { R.Ok(false, "edge.UM54.noChosen.setup", "missing"); return; }
        p0.Energy = 10; p1.Energy = 7; string stT = CoreStats(target), stH0 = CoreStats(p0.Warlord), stH1 = CoreStats(p1.Warlord); int ri0 = ctx.RandomNumbersIndex, al0 = ctx.ActionLog.Count, ev0 = ctx.Events.Count, he0 = p0.HandEffectRecords.Count; Kit k0 = Now();
        int fired = -1; bool claimed = DirectTactic(ctx, 0, card, null, out fired);
        var p = "edge.UM54.noChosen.";
        R.Ok(claimed && fired == 0 && Delta(k0, Now(), 1, 2, 0, 1, 0, 0, 0, 0), p + "claimed.fired0.declined1.runs1_steps2_hits0.oldZero", "claimed=" + claimed + " fired=" + fired + " " + KD(k0, Now()));
        R.Ok(CoreStats(target) == stT && target.Armor == 0 && !target.Has("camouflage") && CoreStats(p0.Warlord) == stH0 && CoreStats(p1.Warlord) == stH1 && p0.Energy == 10 && p1.Energy == 7 && p0.HandEffectRecords.Count == he0 && EvtCount(ctx, al0, EvtKind.Hit) == 0 && EvtCount(ctx, al0, EvtKind.Heal) == 0 && ctx.RandomNumbersIndex == ri0 && Drift == 0,
            p + "zeroState.zeroEnergyChange.zeroHandEffects.zeroEvents.zeroRng.noDrift", CoreStats(target) + " energy=" + p0.Energy + "/" + p1.Energy + " " + EvtTail(ctx, al0));
        R.Ok(CountLog(ctx, ev0, "原子引擎[RowComposer]·UM54·tactic：") == 1 && CountLog(ctx, ev0, "fired=0 runs=1 steps=2 hits=0 declined=1 drift=0 heals=0 healActual=0 statHits=0 traitHits=0") == 1 && CountLog(ctx, ev0, "目标 0 个 · 成功 0") == 2 && CountLog(ctx, ev0, "原子引擎[RowComposer]") == 3,
            p + "logs.twoEmptyRowSummaries_plusFinal.fired0declined1", "ours=" + CountLog(ctx, ev0, "原子引擎[RowComposer]") + " tail=" + Tail(ctx, ev0, 5));
        ResetMine();
    }

    // ==================================================================================================
    //  NEG_TRUTH：UM54 live truth DTO 逐叶突变（休眠各块越界 / 修饰非中性 / 活性载荷改 / 运行期投影漂移）→ 还原
    // ==================================================================================================
    delegate Action TruthMut(CardAbilitiesTruth.CardDto tc);
    static void TruthDriftCase(OwnerAssertReporter R, List<CardDef> pool, string name, string id, bool expectDrift, TruthMut mutate)
    {
        ResetMine(); var card = Get(pool, id); var tc = CardAbilitiesTruth.Find(id);
        bool before = card != null && tc != null && RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card);
        ResetMine();
        string err = null; bool claimed = true; int snapLen = -1; Action undo = null; bool restored = false;
        try
        {
            undo = mutate(tc); if (undo == null) throw new InvalidOperationException("mutate returned null undo");
            claimed = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card);
            bool second = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card);
            snapLen = RuleCore.StructuredAtomRowComposerSnapshotForTest(card).Length;
            if (second || snapLen != 0) claimed = true;
        }
        catch (Exception e) { err = e.GetType().Name + ": " + e.Message; }
        finally { if (undo != null) try { undo(); } catch (Exception e2) { err = (err ?? "") + " restore:" + e2.Message; } }
        try { restored = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card); } catch (Exception e3) { err = (err ?? "") + " recheck:" + e3.Message; }
        var k = Now(); int wantDrift = expectDrift ? 1 : 0;
        bool countersOk = k.Drift == wantDrift && k.Runs == 0 && k.Steps == 0 && k.Hits == 0 && k.Declined == 0 && k.Heals == 0 && k.HealActual == 0 && k.StatHits == 0 && k.TraitHits == 0 && OldZero(k);
        if (err == null && before && !claimed && snapLen == 0 && restored && countersOk)
        {
            R.Ok(true, "neg.truth." + name + (expectDrift ? ".acceptedByDormantShape_runtimeProjectionDriftOnce.zeroRunsZeroState.restored" : ".rejectedAsNotClosedDormantShape_zeroDriftZeroCounters.restored"), "drift=" + k.Drift + " " + KD(k, k));
        }
        else
        {
            R.Ok(false, "neg.truth." + name + (expectDrift ? ".expectedDriftOnceOnly" : ".expectedSilentRejectZeroDrift"), "err=" + (err ?? "-") + " before=" + before + " mutatedClaimed=" + claimed + " snap=" + snapLen + " restored=" + restored + " " + KD(Now(), k));
        }
        ResetMine();
    }

    /// <summary>会话508 正向期望：ca30 bt1 AddStats 的 furtherMultiplier>0 是原版活性倍率（PlayAbility:185-237 → AdjustCardEffect → NewBuffStat vo0；见 B529）。
    /// UM54 row0 fm 0→1 ⇒ 形状仍被认领且快照1条；有效倍率=1、实加仍只 armour+1；runs1/steps2/hits2/statHits1/traitHits1；还原后仍认领。</summary>
    static void TruthBt1ScalingAcceptCase(OwnerAssertReporter R, List<CardDef> pool, string name, string id)
    {
        ResetMine(); var card = Get(pool, id); var tc = CardAbilitiesTruth.Find(id);
        bool before = card != null && tc != null && RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card);
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 560); var target = Place(ctx, 0, 2, Troop("B526_FM1_TARGET_INFANTRY", 2, 5, 1));
        var lg = tc != null ? tc.abilities[0].logic[0] : null; int o = 0; string err = null; bool claimed = false, second = false, executed = false, restored = false; int snapLen = -1, fired = -1, ri0 = ctx.RandomNumbersIndex; Kit k0 = new Kit();
        try
        {
            if (lg == null || target == null) throw new InvalidOperationException("missing truth logic/target");
            o = lg.furtherMultiplier; lg.furtherMultiplier = 1;
            claimed = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card);
            second = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card);
            var snap = RuleCore.StructuredAtomRowComposerSnapshotForTest(card); snapLen = snap == null ? -1 : snap.Length;
            ResetMine(); k0 = Now();
            executed = DirectTactic(ctx, 0, card, target, out fired);
        }
        catch (Exception e) { err = e.GetType().Name + ": " + e.Message; }
        finally { if (lg != null) lg.furtherMultiplier = o; }
        try { restored = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card); } catch (Exception e3) { err = (err ?? "") + " recheck:" + e3.Message; }
        var k = Now();
        bool ok = err == null && before && claimed && second && executed && snapLen == 1 && fired == 2 && Um54Fm1StateOk(target, ctx.RandomNumbersIndex == ri0) && Delta(k0, k, 1, 2, 2, 0, 0, 0, 1, 1) && restored;
        R.Ok(ok, "pos.truthScaling." + name + ".bt1Fm1Accepted.claimedAgain.snapshot1.armourStillPlus1Only.camouflagePermTemp0.noRng.runs1_steps2_hits2_stat1_trait1.restored",
            "err=" + (err ?? "-") + " before=" + before + " claimed=" + claimed + "/" + second + " executed=" + executed + " snap=" + snapLen + " fired=" + fired + " " + CoreStats(target) + " " + TraitDump(target) + " " + KD(k0, k) + " restored=" + restored);
        ResetMine();
    }
    static bool Um54Fm1StateOk(UnitState target, bool rngSame)
    {
        return rngSame && target != null && target.Armor == 1 && target.Attack == 2 && target.RangedAttack == 1 && target.Health == 5 && target.MaxHealth == 5 && TempCount(target) == 0 && target.KwValue("camouflage") == 1 && RecOkT(target, "camouflage", 1, 0) && RecCountT(target, "camouflage", 0) == 1;
    }

    static void SectionNegTruth(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        // ① 休眠 handBuff（UM54 两行同为该残形；row0 逐叶）—— 越出「手牌减费 bt2 cost-1 EOT · ta50 友方随从+法术 · lim=nou=1 · pa=0」一律 Rejected 零 Drift
        TruthDriftCase(R, pool, "UM54.r0.handBuff.costChange-1to-2", IdUm54, false, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[0].handBuff.cardEffect; var o = b.costChange; b.costChange = -2; return delegate { b.costChange = o; }; });
        TruthDriftCase(R, pool, "UM54.r0.handBuff.costChange-1to0", IdUm54, false, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[0].handBuff.cardEffect; var o = b.costChange; b.costChange = 0; return delegate { b.costChange = o; }; });
        TruthDriftCase(R, pool, "UM54.r0.handBuff.costChange-1toPlus1", IdUm54, false, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[0].handBuff.cardEffect; var o = b.costChange; b.costChange = 1; return delegate { b.costChange = o; }; });
        TruthDriftCase(R, pool, "UM54.r0.handBuff.buffType2to1", IdUm54, false, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[0].handBuff.cardEffect; var o = b.buffType; b.buffType = 1; return delegate { b.buffType = o; }; });
        TruthDriftCase(R, pool, "UM54.r0.handBuff.untilEndOfTurn1to0", IdUm54, false, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[0].handBuff.cardEffect; var o = b.untilEndOfTurn; b.untilEndOfTurn = 0; return delegate { b.untilEndOfTurn = o; }; });
        TruthDriftCase(R, pool, "UM54.r0.handBuff.untilPlayerTurnStart0to1", IdUm54, false, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[0].handBuff.cardEffect; var o = b.untilPlayerTurnStart; b.untilPlayerTurnStart = 1; return delegate { b.untilPlayerTurnStart = o; }; });
        TruthDriftCase(R, pool, "UM54.r0.handBuff.untilNextAttack0to1", IdUm54, false, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[0].handBuff.cardEffect; var o = b.untilNextAttack; b.untilNextAttack = 1; return delegate { b.untilNextAttack = o; }; });
        TruthDriftCase(R, pool, "UM54.r0.handBuff.costValueOptions0to1", IdUm54, false, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[0].handBuff.cardEffect; var o = b.costValueOptions; b.costValueOptions = 1; return delegate { b.costValueOptions = o; }; });
        TruthDriftCase(R, pool, "UM54.r0.handBuff.randomValueChange0to1", IdUm54, false, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[0].handBuff.cardEffect; var o = b.randomValueChange; b.randomValueChange = 1; return delegate { b.randomValueChange = o; }; });
        TruthDriftCase(R, pool, "UM54.r0.handBuff.doNotStack0to1", IdUm54, false, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[0].handBuff.cardEffect; var o = b.doNotStack; b.doNotStack = 1; return delegate { b.doNotStack = o; }; });
        TruthDriftCase(R, pool, "UM54.r0.handBuff.permanentBuff0to1", IdUm54, false, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[0].handBuff.cardEffect; var o = b.permanentBuff; b.permanentBuff = 1; return delegate { b.permanentBuff = o; }; });
        TruthDriftCase(R, pool, "UM54.r0.handBuff.meleeAttackChange0to1", IdUm54, false, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[0].handBuff.cardEffect; var o = b.meleeAttackChange; b.meleeAttackChange = 1; return delegate { b.meleeAttackChange = o; }; });
        TruthDriftCase(R, pool, "UM54.r0.handBuff.effectTextInjected", IdUm54, false, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[0].handBuff.cardEffect; var o = b.effectText; b.effectText = "B526_INJECT"; return delegate { b.effectText = o; }; });
        TruthDriftCase(R, pool, "UM54.r0.handBuff.enchantmentInjected", IdUm54, false, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[0].handBuff.cardEffect; var o = b.enchantment; b.enchantment = new CardAbilitiesTruth.PPtrDto { m_FileID = 1, m_PathID = 526 }; return delegate { b.enchantment = o; }; });
        TruthDriftCase(R, pool, "UM54.r0.handBuff.limitedUses1to2", IdUm54, false, delegate(CardAbilitiesTruth.CardDto tc) { var h = tc.abilities[0].logic[0].handBuff; var o = h.limitedUses; h.limitedUses = 2; return delegate { h.limitedUses = o; }; });
        TruthDriftCase(R, pool, "UM54.r0.handBuff.limitedUses1to0", IdUm54, false, delegate(CardAbilitiesTruth.CardDto tc) { var h = tc.abilities[0].logic[0].handBuff; var o = h.limitedUses; h.limitedUses = 0; return delegate { h.limitedUses = o; }; });
        TruthDriftCase(R, pool, "UM54.r0.handBuff.numberOfUses1to0", IdUm54, false, delegate(CardAbilitiesTruth.CardDto tc) { var h = tc.abilities[0].logic[0].handBuff; var o = h.numberOfUses; h.numberOfUses = 0; return delegate { h.numberOfUses = o; }; });
        TruthDriftCase(R, pool, "UM54.r0.handBuff.playersAffected0to10", IdUm54, false, delegate(CardAbilitiesTruth.CardDto tc) { var h = tc.abilities[0].logic[0].handBuff; var o = h.playersAffected; h.playersAffected = 10; return delegate { h.playersAffected = o; }; });
        TruthDriftCase(R, pool, "UM54.r0.handBuff.targetCriteria.ta50to30", IdUm54, false, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[0].handBuff.targetCriteria; var o = c.targetsAffected; c.targetsAffected = 30; return delegate { c.targetsAffected = o; }; });
        TruthDriftCase(R, pool, "UM54.r0.handBuff.targetCriteria.ta50to10", IdUm54, false, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[0].handBuff.targetCriteria; var o = c.targetsAffected; c.targetsAffected = 10; return delegate { c.targetsAffected = o; }; });
        TruthDriftCase(R, pool, "UM54.r0.handBuff.targetCriteria.friendlyUnits1to0", IdUm54, false, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[0].handBuff.targetCriteria; var o = c.friendlyUnits; c.friendlyUnits = 0; return delegate { c.friendlyUnits = o; }; });
        TruthDriftCase(R, pool, "UM54.r0.handBuff.targetCriteria.includeMinions1to0", IdUm54, false, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[0].handBuff.targetCriteria; var o = c.includeMinions; c.includeMinions = 0; return delegate { c.includeMinions = o; }; });
        TruthDriftCase(R, pool, "UM54.r0.handBuff.targetCriteria.includeSpells1to0", IdUm54, false, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[0].handBuff.targetCriteria; var o = c.includeSpells; c.includeSpells = 0; return delegate { c.includeSpells = o; }; });
        TruthDriftCase(R, pool, "UM54.r0.handBuff.targetCriteria.includeHero0to1", IdUm54, false, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[0].handBuff.targetCriteria; var o = c.includeHero; c.includeHero = 1; return delegate { c.includeHero = o; }; });
        TruthDriftCase(R, pool, "UM54.r0.handBuff.targetCriteria.enemyUnits0to1", IdUm54, false, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[0].handBuff.targetCriteria; var o = c.enemyUnits; c.enemyUnits = 1; return delegate { c.enemyUnits = o; }; });
        TruthDriftCase(R, pool, "UM54.r0.handBuff.targetCriteria.conditionsFilter0to243", IdUm54, false, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[0].handBuff.targetCriteria; var o = c.conditionsFilter; c.conditionsFilter = 243; return delegate { c.conditionsFilter = o; }; });
        TruthDriftCase(R, pool, "UM54.r0.handBuff.targetCriteria.maxTargets0to1", IdUm54, false, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[0].handBuff.targetCriteria; var o = c.maxTargets; c.maxTargets = 1; return delegate { c.maxTargets = o; }; });
        TruthDriftCase(R, pool, "UM54.r0.handBuff.targetCriteria.keywordFilter0to5", IdUm54, false, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[0].handBuff.targetCriteria; var o = c.keywordFilter; c.keywordFilter = 5; return delegate { c.keywordFilter = o; }; });
        TruthDriftCase(R, pool, "UM54.r0.handBuff.cardEffectNull", IdUm54, false, delegate(CardAbilitiesTruth.CardDto tc) { var h = tc.abilities[0].logic[0].handBuff; var o = h.cardEffect; h.cardEffect = null; return delegate { h.cardEffect = o; }; });
        TruthDriftCase(R, pool, "UM54.r0.handBuff.targetCriteriaNull", IdUm54, false, delegate(CardAbilitiesTruth.CardDto tc) { var h = tc.abilities[0].logic[0].handBuff; var o = h.targetCriteria; h.targetCriteria = null; return delegate { h.targetCriteria = o; }; });
        TruthDriftCase(R, pool, "UM54.r1.handBuff.numberOfUses1to2_secondRowAlsoGated", IdUm54, false, delegate(CardAbilitiesTruth.CardDto tc) { var h = tc.abilities[0].logic[1].handBuff; var o = h.numberOfUses; h.numberOfUses = 2; return delegate { h.numberOfUses = o; }; });
        TruthDriftCase(R, pool, "UM54.r0.handBuffRemoved_truthNeutralButRuntimeStillHasHandRows_drift", IdUm54, true, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[0]; var o = lg.handBuff; lg.handBuff = null; return delegate { lg.handBuff = o; }; });
        // ② 休眠 manaBuff —— 只收 {amount1, friendly1, refill1, 其余 8 格 0}
        TruthDriftCase(R, pool, "UM54.r0.manaBuff.manaAmount1to2", IdUm54, false, delegate(CardAbilitiesTruth.CardDto tc) { var m = tc.abilities[0].logic[0].manaBuff; var o = m.manaAmount; m.manaAmount = 2; return delegate { m.manaAmount = o; }; });
        TruthDriftCase(R, pool, "UM54.r0.manaBuff.manaAmount1to0", IdUm54, false, delegate(CardAbilitiesTruth.CardDto tc) { var m = tc.abilities[0].logic[0].manaBuff; var o = m.manaAmount; m.manaAmount = 0; return delegate { m.manaAmount = o; }; });
        TruthDriftCase(R, pool, "UM54.r0.manaBuff.friendlyPlayer1to0", IdUm54, false, delegate(CardAbilitiesTruth.CardDto tc) { var m = tc.abilities[0].logic[0].manaBuff; var o = m.friendlyPlayer; m.friendlyPlayer = 0; return delegate { m.friendlyPlayer = o; }; });
        TruthDriftCase(R, pool, "UM54.r0.manaBuff.refillMana1to0", IdUm54, false, delegate(CardAbilitiesTruth.CardDto tc) { var m = tc.abilities[0].logic[0].manaBuff; var o = m.refillMana; m.refillMana = 0; return delegate { m.refillMana = o; }; });
        TruthDriftCase(R, pool, "UM54.r0.manaBuff.enemyPlayer0to1", IdUm54, false, delegate(CardAbilitiesTruth.CardDto tc) { var m = tc.abilities[0].logic[0].manaBuff; var o = m.enemyPlayer; m.enemyPlayer = 1; return delegate { m.enemyPlayer = o; }; });
        TruthDriftCase(R, pool, "UM54.r0.manaBuff.createMana0to1", IdUm54, false, delegate(CardAbilitiesTruth.CardDto tc) { var m = tc.abilities[0].logic[0].manaBuff; var o = m.createMana; m.createMana = 1; return delegate { m.createMana = o; }; });
        TruthDriftCase(R, pool, "UM54.r0.manaBuff.untilEndOfTurn0to1", IdUm54, false, delegate(CardAbilitiesTruth.CardDto tc) { var m = tc.abilities[0].logic[0].manaBuff; var o = m.untilEndOfTurn; m.untilEndOfTurn = 1; return delegate { m.untilEndOfTurn = o; }; });
        TruthDriftCase(R, pool, "UM54.r0.manaBuff.psychicMana0to1", IdUm54, false, delegate(CardAbilitiesTruth.CardDto tc) { var m = tc.abilities[0].logic[0].manaBuff; var o = m.psychicMana; m.psychicMana = 1; return delegate { m.psychicMana = o; }; });
        TruthDriftCase(R, pool, "UM54.r0.manaBuff.plasmaMana0to1", IdUm54, false, delegate(CardAbilitiesTruth.CardDto tc) { var m = tc.abilities[0].logic[0].manaBuff; var o = m.plasmaMana; m.plasmaMana = 1; return delegate { m.plasmaMana = o; }; });
        TruthDriftCase(R, pool, "UM54.r0.manaBuff.spiritStoneMana0to1", IdUm54, false, delegate(CardAbilitiesTruth.CardDto tc) { var m = tc.abilities[0].logic[0].manaBuff; var o = m.spiritStoneMana; m.spiritStoneMana = 1; return delegate { m.spiritStoneMana = o; }; });
        TruthDriftCase(R, pool, "UM54.r0.manaBuff.faithMana0to1", IdUm54, false, delegate(CardAbilitiesTruth.CardDto tc) { var m = tc.abilities[0].logic[0].manaBuff; var o = m.faithMana; m.faithMana = 1; return delegate { m.faithMana = o; }; });
        TruthDriftCase(R, pool, "UM54.r0.manaBuff.questPoints0to1", IdUm54, false, delegate(CardAbilitiesTruth.CardDto tc) { var m = tc.abilities[0].logic[0].manaBuff; var o = m.questPoints; m.questPoints = 1; return delegate { m.questPoints = o; }; });
        TruthDriftCase(R, pool, "UM54.r1.manaBuff.manaAmount1to0_secondRowAlsoGated", IdUm54, false, delegate(CardAbilitiesTruth.CardDto tc) { var m = tc.abilities[0].logic[1].manaBuff; var o = m.manaAmount; m.manaAmount = 0; return delegate { m.manaAmount = o; }; });
        // ③ 休眠 damage（合成注入）：固定正等值 Normal vo0 属封闭族 → 形状可解码，但运行期 abilityDamage 列仍 0、truth 非 0 ⇒ 内置帧投影漂移 Drift+1；其余形状解码即拒。
        TruthDriftCase(R, pool, "UM54.r0.damageInjectedFixed1Normal_truthVsRuntimeDamageColumnMismatch_drift", IdUm54, true, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[0]; var o = lg.damage; lg.damage = new CardAbilitiesTruth.DamageDto { minDamage = 1, maxDamage = 1, damageType = 0, valueOptions = 0 }; return delegate { lg.damage = o; }; });
        TruthDriftCase(R, pool, "UM54.r1.damageInjectedFixed2Normal_drift", IdUm54, true, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[1]; var o = lg.damage; lg.damage = new CardAbilitiesTruth.DamageDto { minDamage = 2, maxDamage = 2, damageType = 0, valueOptions = 0 }; return delegate { lg.damage = o; }; });
        TruthDriftCase(R, pool, "TL43.r0.ca20damageInjectedFixed1Normal_drift", IdTl43, true, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[0]; var o = lg.damage; lg.damage = new CardAbilitiesTruth.DamageDto { minDamage = 1, maxDamage = 1, damageType = 0, valueOptions = 0 }; return delegate { lg.damage = o; }; });
        TruthDriftCase(R, pool, "UM54.r0.damageRange1to2_rejected", IdUm54, false, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[0]; var o = lg.damage; lg.damage = new CardAbilitiesTruth.DamageDto { minDamage = 1, maxDamage = 2, damageType = 0, valueOptions = 0 }; return delegate { lg.damage = o; }; });
        TruthDriftCase(R, pool, "UM54.r0.damageTypeRandom5_rejected", IdUm54, false, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[0]; var o = lg.damage; lg.damage = new CardAbilitiesTruth.DamageDto { minDamage = 1, maxDamage = 1, damageType = 5, valueOptions = 0 }; return delegate { lg.damage = o; }; });
        TruthDriftCase(R, pool, "UM54.r0.damageRandomDiceType5vo8_rejected", IdUm54, false, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[0]; var o = lg.damage; lg.damage = new CardAbilitiesTruth.DamageDto { minDamage = 3, maxDamage = 5, damageType = 5, valueOptions = 8 }; return delegate { lg.damage = o; }; });
        TruthDriftCase(R, pool, "UM54.r0.damageNegative_rejected", IdUm54, false, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[0]; var o = lg.damage; lg.damage = new CardAbilitiesTruth.DamageDto { minDamage = -1, maxDamage = -1, damageType = 0, valueOptions = 0 }; return delegate { lg.damage = o; }; });
        TruthDriftCase(R, pool, "UM54.r0.damageZeroMinMax2_rejected", IdUm54, false, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[0]; var o = lg.damage; lg.damage = new CardAbilitiesTruth.DamageDto { minDamage = 0, maxDamage = 2, damageType = 0, valueOptions = 0 }; return delegate { lg.damage = o; }; });
        TruthDriftCase(R, pool, "TL43.r0.ca20damageRange1to2_rejected", IdTl43, false, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[0]; var o = lg.damage; lg.damage = new CardAbilitiesTruth.DamageDto { minDamage = 1, maxDamage = 2, damageType = 0, valueOptions = 0 }; return delegate { lg.damage = o; }; });
        // ④ 修饰字段：会话508 起仅 ca30 bt1 AddStats 放行 furtherMultiplier（原版倍率，B529 钉公式/执行）；其余修饰仍全拒、bt3 的 fm 仍拒。
        TruthBt1ScalingAcceptCase(R, pool, "UM54.r0.furtherMultiplier0to1", IdUm54);
        TruthDriftCase(R, pool, "UM54.r1.furtherMultiplier0to2_rejected", IdUm54, false, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[1]; var o = lg.furtherMultiplier; lg.furtherMultiplier = 2; return delegate { lg.furtherMultiplier = o; }; });
        TruthDriftCase(R, pool, "UM54.r0.playersAffected0to10_rejected", IdUm54, false, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[0]; var o = lg.playersAffected; lg.playersAffected = 10; return delegate { lg.playersAffected = o; }; });
        TruthDriftCase(R, pool, "UM54.r0.chanceOfHappening0to50_rejected", IdUm54, false, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[0]; var o = lg.chanceOfHappening; lg.chanceOfHappening = 50; return delegate { lg.chanceOfHappening = o; }; });
        TruthDriftCase(R, pool, "UM54.r0.checkIfCasterInPlay0to1_rejected", IdUm54, false, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[0]; var o = lg.checkIfCasterInPlay; lg.checkIfCasterInPlay = 1; return delegate { lg.checkIfCasterInPlay = o; }; });
        TruthDriftCase(R, pool, "UM54.r0.multiplierInjected_rejected", IdUm54, false, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[0]; var o = lg.multiplier; lg.multiplier = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1 }; return delegate { lg.multiplier = o; }; });
        TruthDriftCase(R, pool, "UM54.r0.summonInjected_rejected", IdUm54, false, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[0]; var o = lg.summon; lg.summon = new CardAbilitiesTruth.SummonDto { unitsToSummon = new[] { "B526_DRIFT" } }; return delegate { lg.summon = o; }; });
        // ⑤ 活性载荷：可解码但运行期 Buffs 投影不符 ⇒ Drift+1；越出封闭活性形状 ⇒ 拒认
        TruthDriftCase(R, pool, "UM54.r0.buff.armourChange1to2_runtimeBuffsMismatch_drift", IdUm54, true, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[0].buff; var o = b.armourChange; b.armourChange = 2; return delegate { b.armourChange = o; }; });
        TruthDriftCase(R, pool, "UM54.r0.buff.untilEndOfTurn0to1_truthTimedVsRuntimePermanent_drift", IdUm54, true, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[0].buff; var o = b.untilEndOfTurn; b.untilEndOfTurn = 1; return delegate { b.untilEndOfTurn = o; }; });
        TruthDriftCase(R, pool, "UM54.r1.buff.trait985to980mapped_vsRuntimeMismatch_drift", IdUm54, true, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[1].buff; var o = b.trait; b.trait = 980; return delegate { b.trait = o; }; });
        TruthDriftCase(R, pool, "UM54.r1.buff.untilEndOfTurn0to1_truthTimedVsRuntimePermanent_drift", IdUm54, true, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[1].buff; var o = b.untilEndOfTurn; b.untilEndOfTurn = 1; return delegate { b.untilEndOfTurn = o; }; });
        TruthDriftCase(R, pool, "UM54.r0.buff.armourChange1to0_bt1allZero_rejected", IdUm54, false, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[0].buff; var o = b.armourChange; b.armourChange = 0; return delegate { b.armourChange = o; }; });
        TruthDriftCase(R, pool, "UM54.r0.buff.armourChange1toNegative1_rejected", IdUm54, false, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[0].buff; var o = b.armourChange; b.armourChange = -1; return delegate { b.armourChange = o; }; });
        TruthDriftCase(R, pool, "UM54.r0.buff.buffType1to2_noBuiltinHandler_rejected", IdUm54, false, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[0].buff; var o = b.buffType; b.buffType = 2; return delegate { b.buffType = o; }; });
        // 会话511 最小原位适配（闸 I · doNotStack 语义；原版 CardScript.AddEffect:376 + B539 钉住）：UM54 r0 = 内置 ca30 bt1 永久 armour+1（主动 AddStats 行，activeRow），
        // 只改 truth doNotStack 0→1（运行期缓存仍 0）现形状可解码，但运行期投影逐格比较 DoNotStack 不符 ⇒ Drift 恰 +1、仍 NotOwned 零执行零原语零状态、还原恢复认领。
        // 旧期望「静默拒零 Drift」过时；按同文件 *_drift 口径改 expectDrift=true 并更名（本行是主动行，不是休眠残形）。同卡 handBuff.cardEffect.doNotStack 注入仍严格静默拒（见上 UM54.r0.handBuff.doNotStack0to1）。
        TruthDriftCase(R, pool, "UM54.r0.buff.doNotStack0to1_truthOnly_runtimeStillZero_drift", IdUm54, true, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[0].buff; var o = b.doNotStack; b.doNotStack = 1; return delegate { b.doNotStack = o; }; });
        TruthDriftCase(R, pool, "UM54.r0.buff.effectTextInjected_rejected", IdUm54, false, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[0].buff; var o = b.effectText; b.effectText = "B526"; return delegate { b.effectText = o; }; });
        TruthDriftCase(R, pool, "UM54.r0.buff.enchantmentInjected_rejected", IdUm54, false, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[0].buff; var o = b.enchantment; b.enchantment = new CardAbilitiesTruth.PPtrDto { m_FileID = 1, m_PathID = 526 }; return delegate { b.enchantment = o; }; });
        TruthDriftCase(R, pool, "UM54.r1.buff.trait985to999unmapped_rejected", IdUm54, false, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[1].buff; var o = b.trait; b.trait = 999; return delegate { b.trait = o; }; });
        TruthDriftCase(R, pool, "UM54.r1.buff.traitValue0to1_pureExistenceWord_rejected", IdUm54, false, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[1].buff; var o = b.traitValue; b.traitValue = 1; return delegate { b.traitValue = o; }; });
        TruthDriftCase(R, pool, "UM54.r0.healRange1to3_ca30DormantHealNotWhitelisted_rejected", IdUm54, false, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[0]; var o = lg.heal; lg.heal = new CardAbilitiesTruth.HealDto { minValue = 1, maxValue = 3, valueOptions = 0 }; return delegate { lg.heal = o; }; });
        TruthDriftCase(R, pool, "UM54.r0.healFixed5vo8_ca30DormantHealNotWhitelisted_rejected", IdUm54, false, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[0]; var o = lg.heal; lg.heal = new CardAbilitiesTruth.HealDto { minValue = 5, maxValue = 5, valueOptions = 8 }; return delegate { lg.heal = o; }; });
        TruthDriftCase(R, pool, "UM54.r1.buff.negativeHealthChange_rejected", IdUm54, false, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[1].buff; var o = b.healthChange; b.healthChange = -1; return delegate { b.healthChange = o; }; });
        TruthDriftCase(R, pool, "UM54.cardType20to10_rejected", IdUm54, false, delegate(CardAbilitiesTruth.CardDto tc) { var o = tc.cardType; tc.cardType = 10; return delegate { tc.cardType = o; }; });
        TruthDriftCase(R, pool, "UM54.logicOrderSwapped_runtimeOrderMismatch_drift", IdUm54, true, delegate(CardAbilitiesTruth.CardDto tc) { var o = tc.abilities[0].logic; tc.abilities[0].logic = new[] { o[1], o[0] }; return delegate { tc.abilities[0].logic = o; }; });
        ResetMine();
    }

    // ==================================================================================================
    //  NEG_RUNTIME：运行期 abilityBuffs 旁表篡改（共享缓存对象，改后必还原）⇒ Drift+1 零执行/零计数；还原后重新认领
    // ==================================================================================================
    delegate Action BuffRowMut(CardDatabase.AbilityBuffSpec b);
    static CardDatabase.AbilityBuffSpec RuntimeBufRow(IReadOnlyList<CardDatabase.AbilityBuffSpec> list, int lg, bool isHand)
    {
        if (list == null) return null;
        for (int i = 0; i < list.Count; i++) { var b = list[i]; if (b != null && b.Ab == 0 && b.Lg == lg && b.IsHandBuff == isHand) return b; }
        return null;
    }
    static void RuntimeBuffsDriftCase(OwnerAssertReporter R, List<CardDef> pool, string name, int lg, bool isHand, BuffRowMut mutate)
    {
        ResetMine(); var card = Get(pool, IdUm54); var list = card != null ? CardDatabase.AbilityBuffsOf(card) : null; var b = RuntimeBufRow(list, lg, isHand);
        if (card == null || b == null) { R.Ok(false, "neg.runtime." + name + ".setup", "missing card/buff row lg=" + lg + " hand=" + isHand); return; }
        bool before = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card);
        ResetMine();
        string err = null; bool claimed = true; int snapLen = -1; Action undo = null; bool restored = false;
        try
        {
            undo = mutate(b); if (undo == null) throw new InvalidOperationException("mutate returned null undo");
            claimed = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card);
            bool second = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card);
            snapLen = RuleCore.StructuredAtomRowComposerSnapshotForTest(card).Length;
            if (second || snapLen != 0) claimed = true;
        }
        catch (Exception e) { err = e.GetType().Name + ": " + e.Message; }
        finally { if (undo != null) try { undo(); } catch (Exception e2) { err = (err ?? "") + " restore:" + e2.Message; } }
        try { restored = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card); } catch (Exception e3) { err = (err ?? "") + " recheck:" + e3.Message; }
        var k = Now();
        R.Ok(err == null && before && !claimed && snapLen == 0 && restored && DriftOnly(new Kit(), k),
            "neg.runtime." + name + ".projectionDriftOnce.zeroRunsZeroStepsZeroHits.oldZero.restoredClaimsAgain", "err=" + (err ?? "-") + " before=" + before + " mutatedClaimed=" + claimed + " snap=" + snapLen + " restored=" + restored + " " + KD(new Kit(), k));
        ResetMine();
    }
    static void SectionNegRuntime(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var c0 = Get(pool, IdUm54); var l0 = c0 != null ? CardDatabase.AbilityBuffsOf(c0) : null;
        R.Ok(l0 != null && l0.Count == 4 && RuntimeBufRow(l0, 0, false) != null && RuntimeBufRow(l0, 0, true) != null && RuntimeBufRow(l0, 1, false) != null && RuntimeBufRow(l0, 1, true) != null, "neg.runtime.host.locateFourRows", "n=" + (l0 == null ? -1 : l0.Count));
        if (l0 == null || l0.Count != 4) return;
        // 运行期 handBuff 镜像行（truth 非中性 handBuff 的投影）逐格篡改 ⇒ 新审计 AtomBuiltinRuntimeHandBuffRowWhy 抓 Drift
        RuntimeBuffsDriftCase(R, pool, "UM54.handRow.lg0.costChange-1to-2", 0, true, delegate(CardDatabase.AbilityBuffSpec b) { var o = b.CostChange; b.CostChange = -2; return delegate { b.CostChange = o; }; });
        RuntimeBuffsDriftCase(R, pool, "UM54.handRow.lg0.limitedUses1to2", 0, true, delegate(CardDatabase.AbilityBuffSpec b) { var o = b.LimitedUses; b.LimitedUses = 2; return delegate { b.LimitedUses = o; }; });
        RuntimeBuffsDriftCase(R, pool, "UM54.handRow.lg0.untilEndOfTurn1to0", 0, true, delegate(CardDatabase.AbilityBuffSpec b) { var o = b.UntilEndOfTurn; b.UntilEndOfTurn = 0; return delegate { b.UntilEndOfTurn = o; }; });
        RuntimeBuffsDriftCase(R, pool, "UM54.handRow.lg0.criteriaTa50to51", 0, true, delegate(CardDatabase.AbilityBuffSpec b) { var o = b.Criteria.TargetsAffected; b.Criteria.TargetsAffected = 51; return delegate { b.Criteria.TargetsAffected = o; }; });
        RuntimeBuffsDriftCase(R, pool, "UM54.handRow.lg0.criteriaIncludeMinions1to0", 0, true, delegate(CardDatabase.AbilityBuffSpec b) { var o = b.Criteria.IncludeMinions; b.Criteria.IncludeMinions = 0; return delegate { b.Criteria.IncludeMinions = o; }; });
        RuntimeBuffsDriftCase(R, pool, "UM54.handRow.lg1.playersAffected0to10", 1, true, delegate(CardDatabase.AbilityBuffSpec b) { var o = b.PlayersAffected; b.PlayersAffected = 10; return delegate { b.PlayersAffected = o; }; });
        RuntimeBuffsDriftCase(R, pool, "UM54.handRow.lg1.buffType2to1", 1, true, delegate(CardDatabase.AbilityBuffSpec b) { var o = b.BuffType; b.BuffType = 1; return delegate { b.BuffType = o; }; });
        RuntimeBuffsDriftCase(R, pool, "UM54.handRow.lg1.handFlagTrueToFalse_extraMissingAudit", 1, true, delegate(CardDatabase.AbilityBuffSpec b) { var o = b.IsHandBuff; b.IsHandBuff = false; return delegate { b.IsHandBuff = o; }; });
        // 运行期 buffEffect 行篡改 ⇒ 原 AtomSingleAddTraitRuntimeDormantBuffWhy 审计照旧抓 Drift（旧行为不回归）
        RuntimeBuffsDriftCase(R, pool, "UM54.buffRow.lg0.armourChange1to2", 0, false, delegate(CardDatabase.AbilityBuffSpec b) { var o = b.ArmourChange; b.ArmourChange = 2; return delegate { b.ArmourChange = o; }; });
        RuntimeBuffsDriftCase(R, pool, "UM54.buffRow.lg1.trait985to980", 1, false, delegate(CardDatabase.AbilityBuffSpec b) { var o = b.Trait; b.Trait = 980; return delegate { b.Trait = o; }; });
        ResetMine();
    }

    /// <summary>自然出牌遇 truth 休眠 damage 注入（形状合封闭族但运行期投影不符）：v23 记 Drift 一次、零执行零状态；牌不被 v23 半执行（DirectTactic=false fired0）；还原后 gate 重新认领，新局自然出牌完整生效。</summary>
    static void NegNaturalDriftZeroExecUm54(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var card = Get(pool, IdUm54); var tc = CardAbilitiesTruth.Find(IdUm54);
        if (card == null || tc == null) { R.Ok(false, "neg.naturalDrift.UM54.setup", "missing card/truth"); return; }
        var ctx = Ctx(pool, SeedBase + 900); var p0 = ctx.Players[0]; var target = Place(ctx, 0, 2, Troop("B526_NAT_DRIFT_TARGET", 2, 5, 1));
        if (target == null) { R.Ok(false, "neg.naturalDrift.UM54.setup2", "missing target"); return; }
        string stT = CoreStats(target), stH0 = CoreStats(p0.Warlord); int ri0 = ctx.RandomNumbersIndex, al0 = ctx.ActionLog.Count, ev0 = ctx.Events.Count, he0 = p0.HandEffectRecords.Count; p0.Energy = 10;
        ResetMine();
        var lg = tc.abilities[0].logic[0]; var orig = lg.damage; lg.damage = new CardAbilitiesTruth.DamageDto { minDamage = 1, maxDamage = 1, damageType = 0, valueOptions = 0 };
        int fired = -1; bool ret = true; string ex = null; Kit k0 = Now();
        try { ret = DirectTactic(ctx, 0, card, target, out fired); } catch (Exception e) { ex = e.GetType().Name + ": " + e.Message; } finally { lg.damage = orig; }
        var k1 = Now();
        R.Ok(ex == null && !ret && fired == 0 && DriftOnly(k0, k1) && ctx.RandomNumbersIndex == ri0, "neg.naturalDrift.UM54.dormantDamageTruthInjected.runtimeProjectionDriftOnce.notExecuted.fired0.zeroRunsStepsHits.zeroRng", "ex=" + (ex ?? "-") + " ret=" + ret + " fired=" + fired + " " + KD(k0, k1));
        R.Ok(CoreStats(target) == stT && target.Armor == 0 && !target.Has("camouflage") && CoreStats(p0.Warlord) == stH0 && p0.Energy == 10 && p0.HandEffectRecords.Count == he0 && EvtCount(ctx, al0, EvtKind.Hit) == 0 && EvtCount(ctx, al0, EvtKind.Heal) == 0 && CountLog(ctx, ev0, "原子引擎[RowComposer]") == 0,
            "neg.naturalDrift.UM54.zeroState.noArmourNoCamouflageNoDamageNoHeal.zeroV23Logs.dormantDamageNotApplied", CoreStats(target) + " " + EvtTail(ctx, al0) + " ours=" + CountLog(ctx, ev0, "原子引擎[RowComposer]"));
        ResetMine();
        R.Ok(RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card), "neg.naturalDrift.UM54.fixtureRestored.gateClaimsAgain", "drift after restore=" + Now().Drift);
        // 还原后新局自然出牌：v23 重新认领整卡并完整执行（runs1 steps2 hits2 statHits1 traitHits1）
        ResetMine();
        var ctx2 = Ctx(pool, SeedBase + 901); var p02 = ctx2.Players[0]; var t2 = Place(ctx2, 0, 2, Troop("B526_NAT_RESTORED_TARGET", 2, 5, 1)); p02.Energy = 10;
        if (t2 == null) { R.Ok(false, "neg.naturalDrift.UM54.restored.setup", "missing"); return; }
        int ri2 = ctx2.RandomNumbersIndex, ev2 = ctx2.Events.Count; Kit k2 = Now(); int code2 = PlayTacticAt(ctx2, card, 2);
        R.Ok(code2 == RuleCodes.OK && t2.Armor == 1 && t2.Has("camouflage") && t2.KwValue("camouflage") == 1 && t2.Health == 5 && p02.Energy == 10 && Delta(k2, Now(), 1, 2, 2, 0, 0, 0, 1, 1) && ctx2.RandomNumbersIndex == ri2 && Drift == 0 && CountLog(ctx2, ev2, "原子引擎[RowComposer]") == 5,
            "neg.naturalDrift.UM54.restored.claimsAgainViaV23.fullCard.armour1_camouflage.runs1_steps2_hits2_statHits1_traitHits1", "code=" + code2 + " " + CoreStats(t2) + " " + KD(k2, Now()) + " ours=" + CountLog(ctx2, ev2, "原子引擎[RowComposer]"));
        ResetMine();
    }

    // ==================================================================================================
    //  REG：旧四卡真手牌自然出牌回归（成本/活性/计数/日志终值）+ 旧计数全 0（完整矩阵见 B520/B523/B525）
    // ==================================================================================================
    static void RegOldFourNatural(OwnerAssertReporter R, List<CardDef> pool)
    {
        // TL43 Augmented Ferocity（3 费）：ca20 heal3 满血实际 0 → ca30 bt1 EOT melee+2；休眠 bt1 health+3 未施加
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 30); var p0 = ctx.Players[0]; var card = Get(pool, IdTl43); var t = Place(ctx, 0, 2, Troop("B526_REG_TL43_TARGET", 2, 5, 1));
            int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; Kit k0 = Now();
            if (card == null || t == null) { R.Ok(false, "reg.TL43.setup", "missing"); return; }
            int hp0 = t.Health, mhp0 = t.MaxHealth, code = PlayTacticAt(ctx, card, 2);
            R.Ok(code == RuleCodes.OK && p0.Energy == 17 && t.Health == hp0 && t.MaxHealth == mhp0 && t.Attack == 4 && t.RangedAttack == 1 && t.Armor == 0 && TempCount(t) == 1 && TraitCount(t) == 0 && Delta(k0, Now(), 1, 2, 1, 0, 1, 0, 1, 0) && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[RowComposer]") == 5,
                "reg.TL43.natural.cost3.heal3actual0.meleePlus2EOT.dormantHealth3NotApplied.runs1_steps2_hits1_heals1_healActual0_statHits1", "code=" + code + " " + CoreStats(t) + " " + KD(k0, Now()));
            R.Ok(CountLog(ctx, ev0, "fired=1 runs=1 steps=2 hits=1 declined=0 drift=0 heals=1 healActual=0 statHits=1 traitHits=0") == 1 && CountLog(ctx, ev0, "原子引擎[RowComposer]·TL43·step0：ca20 doHeal 固定治疗 3") == 1, "reg.TL43.logs.finalCountersAndLegacyHealLine", LogAt(ctx, LogIdx(ctx, ev0, "·TL43·tactic：")));
        }
        // ASH50（4 费）：ca20 heal5 1→6 → ca30 bt3 camouflage 永久；休眠 heal5 未二次治疗
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 31); var p0 = ctx.Players[0]; var card = Get(pool, IdAsh50); var t = Place(ctx, 0, 2, Troop("B526_REG_ASH50_TARGET", 1, 12, 0));
            int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; Kit k0 = Now();
            if (card == null || t == null) { R.Ok(false, "reg.ASH50.setup", "missing"); return; }
            t.Health = 1; int code = PlayTacticAt(ctx, card, 2);
            R.Ok(code == RuleCodes.OK && p0.Energy == 16 && t.Health == 6 && t.MaxHealth == 12 && t.Attack == 1 && t.Armor == 0 && t.Has("camouflage") && t.KwValue("camouflage") == 1 && RecOkT(t, "camouflage", 1, 0) && TempCount(t) == 0 && TraitCount(t) == 1 && Delta(k0, Now(), 1, 2, 2, 0, 1, 5, 0, 1) && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[RowComposer]") == 5,
                "reg.ASH50.natural.cost4.heal5actual5.camouflage985Permanent.dormantHeal5NotHealedTwice.runs1_steps2_hits2_heals1_healActual5_traitHits1", "code=" + code + " " + CoreStats(t) + " " + KD(k0, Now()));
            R.Ok(CountLog(ctx, ev0, "fired=2 runs=1 steps=2 hits=2 declined=0 drift=0 heals=1 healActual=5 statHits=0 traitHits=1") == 1, "reg.ASH50.logs.finalCounters", LogAt(ctx, LogIdx(ctx, ev0, "·ASH50·tactic：")));
        }
        // TL45（4 费）：ca30 bt3 invulnerable EOT → ca30 bt1 ranged+3 EOT；两 TempBuff
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 32); var p0 = ctx.Players[0]; var card = Get(pool, IdTl45); var t = Place(ctx, 0, 2, Troop("B526_REG_TL45_TARGET", 2, 6, 1));
            int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; Kit k0 = Now();
            if (card == null || t == null) { R.Ok(false, "reg.TL45.setup", "missing"); return; }
            int code = PlayTacticAt(ctx, card, 2);
            R.Ok(code == RuleCodes.OK && p0.Energy == 16 && t.Attack == 2 && t.RangedAttack == 4 && t.Armor == 0 && t.Health == 6 && t.MaxHealth == 6 && t.Has("invulnerable") && t.KwValue("invulnerable") == 1 && RecOkT(t, "invulnerable", 1, 1) && TempCount(t) == 2 && TraitCount(t) == 1 && Delta(k0, Now(), 1, 2, 2, 0, 0, 0, 1, 1) && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[RowComposer]") == 5,
                "reg.TL45.natural.cost4.invulnerableEOT.rangedPlus3EOT.twoTempBuffs.runs1_steps2_hits2_statHits1_traitHits1", "code=" + code + " " + CoreStats(t) + " " + TraitDump(t) + " " + KD(k0, Now()));
            R.Ok(CountLog(ctx, ev0, "fired=2 runs=1 steps=2 hits=2 declined=0 drift=0 heals=0 healActual=0 statHits=1 traitHits=1") == 1, "reg.TL45.logs.finalCounters", LogAt(ctx, LogIdx(ctx, ev0, "·TL45·tactic：")));
        }
        // UM42（2 费）：ca30 bt3 flank 永久（休眠 range+2 不施加）→ ca30 bt1 melee+1 ranged+1 永久；无 TempBuff
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 33); var p0 = ctx.Players[0]; var card = Get(pool, IdUm42); var t = Place(ctx, 0, 2, Troop("B526_REG_UM42_TARGET", 2, 5, 1));
            int ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; Kit k0 = Now();
            if (card == null || t == null) { R.Ok(false, "reg.UM42.setup", "missing"); return; }
            int code = PlayTacticAt(ctx, card, 2);
            R.Ok(code == RuleCodes.OK && p0.Energy == 18 && t.Has("flank") && t.KwValue("flank") == 1 && RecOkT(t, "flank", 1, 0) && t.Attack == 3 && t.RangedAttack == 2 && t.Armor == 0 && t.Health == 5 && t.MaxHealth == 5 && TempCount(t) == 0 && TraitCount(t) == 1 && Delta(k0, Now(), 1, 2, 2, 0, 0, 0, 1, 1) && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[RowComposer]") == 5,
                "reg.UM42.natural.cost2.flankPermanent.dormantRange2NotApplied.melee1ranged1Permanent.noTemp.runs1_steps2_hits2_statHits1_traitHits1", "code=" + code + " " + CoreStats(t) + " " + TraitDump(t) + " " + KD(k0, Now()));
            R.Ok(CountLog(ctx, ev0, "fired=2 runs=1 steps=2 hits=2 declined=0 drift=0 heals=0 healActual=0 statHits=1 traitHits=1") == 1, "reg.UM42.logs.finalCounters", LogAt(ctx, LogIdx(ctx, ev0, "·UM42·tactic：")));
        }
        ResetMine();
        R.Ok(AllZero(Now()), "reg.afterReset.noResidualCountersNoDrift", KD(Now(), Now()));
    }

    // ==================================================================================================
    //  Run
    // ==================================================================================================
    public static void Run()
    {
        var R = new OwnerAssertReporter(Tag);
        try
        {
            var pool = CardDatabase.Load(); CardAbilitiesTruth.WarmUp();
            R.Ok(pool != null && pool.Count >= 1142, "host.pool.loaded", "pool=" + (pool == null ? -1 : pool.Count));
            R.Ok(CardAbilitiesTruth.IsLoaded && CardAbilitiesTruth.Count >= 1351, "host.truth.loaded", "count=" + CardAbilitiesTruth.Count);
            if (pool == null || pool.Count == 0) { R.Finish(); return; }
            R.Section("DATA", delegate { SectionData(R, pool); });
            R.Section("SHAPE", delegate { SectionShape(R, pool); });
            R.Section("POS", delegate { PosUm54NaturalMain(R, pool); PosUm54NoChosenTarget(R, pool); });
            R.Section("NEG_TRUTH", delegate { SectionNegTruth(R, pool); });
            R.Section("NEG_RUNTIME", delegate { SectionNegRuntime(R, pool); NegNaturalDriftZeroExecUm54(R, pool); });
            R.Section("REG", delegate { RegOldFourNatural(R, pool); });
        }
        catch (Exception e) { R.Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace); }
        R.Finish();
    }
}
