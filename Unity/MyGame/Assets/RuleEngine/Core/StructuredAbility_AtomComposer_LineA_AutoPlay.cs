// StructuredAbility_AtomComposer_LineA_AutoPlay.cs — 会话511 · Wave4 原子补全 · 线 A「正文原子」：ca250 autoPlayFromHand（Kind = "LineA.AutoPlayFromHand"）
//
// ── 范围（只注册进 LineA 槽；⛔ 不改内核调度 / Builtin* / V23 / AtomEngine / truth / 旧 lane / D1 / DeployFree 既有行为）──
//   live truth 普查（cards_truth.json 全 1351 张；abilities[] 全部 trigger0 行 + active/alternative）：
//     chosenAbility==250 共 13 行 / 4 卡：AM58(ab0.lg1,ab1.lg1) · BL55(ab0..3.lg1) · GOF93(ab0.lg0) · SW57(ab0..5.lg1)。
//     卡级/ability 级/logic 级全部字段名普查：没有任何 autoPlay/playFromHand/freeCast 旗标 —— 唯一载体就是 ca250。
//   本原子只收其中「ta140 previousAbilityTargets 直接携带」的闭形（live = BL55 ab0..3 lg1 四行）：
//     · ca250 支（AbilityLogic__PlayAbility）对 possibleTargets 逐张 AddAutoPlayFromHand；
//     · ta140 的 possibleTargets（GetTargets）= 静态表 BattleManager.previousAbilityTargets 整表 AddRange；
//       逐候选 CheckIfMeetsCriteria 对 ta140 **只做 List.Contains（成员）**、不落 36 格；再按 maxTargets 裁剪（见下）。
//   ⛔ 不认（NotMine → 整行进旧路，零计数零 Drift）：
//       · ta150 previousAbilityFiltered（AM58 ab0.lg1/ab1.lg1、SW57 ab0..5.lg1）—— 静态表后还要走整条 36 格筛 + 多轮 fm；
//       · ta50 inHandFiltered + selectFromChooseResolution=1（GOF93 ab0.lg0）—— 敌方手牌选择窗属 D1，且单位 Rally 入口不在本 composer；
//       · 非 ca250 行、ca250 但 selectFromChooseResolution!=0（选择窗裁剪支）。
//     ⛔ 不认 fm>1（SW57 fm=3 多轮）、multiplier 非中性（动态轮数）、maxTargets>1、targetSelectMethod!=0、非零 summon 残块、越形休眠块 ⇒ Rejected。
//
// ── 原版语义（第一权威 Ghidra d:/2/tools/decomp_full/ + 可读 C# d:/2/tools/cpp2il/out_il2csharp/Assembly-CSharp；本会话实读）──
//   · AbilityLogic__PlayAbility.c:2797-2813（case 0xfa；clean AbilityLogic.cs:2167-2185 同）：
//       for each card in logic.possibleTargets（GetTargets(logic.targetCriteria)，PlayAbility 开头 :185/:262 预解一次）：
//         BattleManager.AddAutoPlayFromHand(bm, card, abilityData.priority(+0x44), false, abilityData.actingCard(+0x18), abilityData.blockPlayerActions(+0x48))；
//       `checkIfCasterInPlay` 实参硬编码 0；本支不读 summonCriteria / damage / heal / buff / handBuff / manaBuff / playersAffected。
//   · BattleManager__AddAutoPlayFromHand.c:44-104（clean :18197-18245）：
//       资格 = targetCard.IsInHand()（clean CardScript.cs:13609-13614：cardState∈{waitingToBePlayed4,inHand1,inHandShowing8,inHandMoving9,inHandPlaying10,inHandJustCreated12}）
//              或 targetCard.cardState(+0x228)==0x10(inDeckDrawing，仅入队时)；
//       否则只 CustomDebug.LogWarning("Can't autoplay from hand because not in hand …")，不入队 ⇒ 零动作。
//       入队 BattleAction(actionType=autoPlayFromHand(46), checkIfCasterInPlay, casterCard=actingCard, blockPlayerActions)；targetCard=该手牌。
//   · BattleManager._ResolveCardAutoSummoned_d__511__MoveNext.c（动作 46 结算协程；clean BattleManager.cs:34053-34280）：
//       state0：targetCard==null ⇒ LogError 取消；minionMgr = targetCard.isPlayer(+0x40)==0 ? enemyMinionManager(+0xe8) : playerMinionManager(+0xe0)
//               ⇒ **牌在谁手里就落到谁（牌主）的棋盘**，不是施放方的棋盘（GOF93/敌方手牌同一判据）；
//               `IsAvailableSlot(1)`（MinionManager.cs:1257-1262：左右翼空位和≥1）为假 ⇒ Log("No room available. Cancelling auto summon")、Finish(false)
//               ⇒ **整张动作取消：牌不离手、不扣费、不上场**；
//               `IsInHand()` 为假（例如排队后已离手）⇒ 警告 + Finish(false)；
//               isPlayer==0 ⇒ CardScript.PlayEnemyCard 协程（state1）；否则 PlayPlayerCard（state2）＝纯演出；
//       state1/2：HasCurrentTrait(ambush=0x4b0) ⇒ SetAmbush(true)；GetNextSlotWithoutDisplacing()（人少翼最外格，平手右；= 本仓 BoardSlots.NextFreeWithoutDisplacing）；
//               handMgr.RemoveCardFromHand(card)（isPlayer==0 → +0xd8 敌方手，否则 +0xd0 我方手）；MinionManager.PlayMinionFromHand(…, globalVars.timeToScaleIntoMoving, 0)；等转换时长；
//       state3：CardScript.MinionPlayedIntoField(timeToScaleIntoMoving, unitInPlayCounter, 1 /*shouldTriggerSummon*/, 0, 0) 协程；
//       state4：unitInPlayCounter++；unitsInPlay.Add(card)；PlayerHand.CardPlayedWithEffects(card.GetCopyOfCardEffects())（兑现手牌加成）；
//               card.UpdateWhileInPlay(true)；BattleManagerSupport.BroadcastUnitSummoned(bm, card, 0)；ChallengeLogMgr.LogPlayTroop(action)（打出的部队计数）；
//               CustomDebug.Log("Finished auto play from hand …")；FinishResolvingAction(action, true)。
//       ⇒ 全链**没有** UseMana/PayCardCost（免费）、没有 BroadcastCardPlayed/ThisCardPlayed(0)/OtherCardPlayed(10)（不是普通打出）、没有点选目标、没有 RNG。
//   · GetTargets（clean AbilityLogic.cs:3171+；ta140 分支 :634-643）：pool = BattleManager.previousAbilityTargets 整表；逐候选 CheckIfMeetsCriteria；
//       ta140 的 CheckIfMeetsCriteria 只返回 List.Contains（TargetCriteriaEval.cs:873-880 同口径）；随后 maxTargets 裁剪（:835-900）：maxTargets<=0 或 pool.Count<=maxTargets 不裁；
//       超出且 targetSelectMethod=0 走随机裁剪并 GetRandomInt。⇒ 本原子只收「pool.Count<=maxTargets 或 maxTargets==0」无需裁剪的档；需裁剪 ⇒ 运行期判 Indeterminate（零计数零 RNG 交旧路）。
//   · AddAutoPlayFromHand 是**每目标一个独立动作**、FIFO 结算；同一目标重复出现时第二次 IsInHand()==false 自然跳过。
//
// ── 形状闸（整行；truth 不符 ⇒ NotMine/Rejected 静默零计数零 Drift；运行期前置闸不符 ⇒ 整行不执行零状态）──────────
//   adapter linea_ca250_autoplay_ta140（Subject=Player；非单位行，Resolve 不调 ResolveUnitTargets）：
//     TryClassify = chosenAbility==250 ∧ targetCriteria.targetsAffected==140 ∧ selectFromChooseResolution==0。
//   handler Rejected（归我但越形）：targetSelectMethod!=0；maxTargets∉{0,1}；friendlyUnits/includeMinions∉{0,1}；其余 36 格任一非默认/非空；
//     playersAffected∉{0,10,20}；furtherMultiplier∉{0,1}（>1 多轮未建模、<0 未映射）；multiplier 非严格中性；chanceOfHappening∉{0,100}；
//     checkIfCasterInPlay!=0；summon 非严格中性（unitsToSummon 非空或任一标量非零）；同行休眠 damage/heal/handBuff/manaBuff/buff 不在既有封闭残形。
//   handler 运行期（ExecuteRow 入口、任何状态修改之前）：
//     · previousAbilityTargets.Count > maxTargets>0 ⇒ 需原版随机裁剪 ⇒ 整行零动作、外加独立 Unsupported 计数、0 RNG；adapter.Resolve 也回 Indeterminate（内核路径在 runs++ 之前拦下）。
//     · 任一「仍在手牌」的目标 cardType!=0(Minion) ⇒ 原版对非部队走 PlayMinionFromHand/MinionPlayedIntoField 未建模 ⇒ 整行零动作、Unsupported++。
//
// ── 执行（⛔ 不另写部署/手牌加成/Rally/事件）────────────────────────────────────────────────────────────────────
//   snapshot = ctx.PreviousAbilityTargets 原序拷贝；逐项：
//     inst==null 或不在 ctx.Players[0/1].Hand 任何一手牌（ReferenceEquals）⇒ NotInHand++、日志警告跳过（= AddAutoPlayFromHand 不入队 / 协程 IsInHand 失败）；
//     否则 side=持有手牌方（牌主）；hand.RemoveAt(idx) → 既有唯一原语 RuleCore.DeployFree(ctx, side, inst, out slot, fromHand:true)
//       （= _ResolveCardAutoSummoned：兑现手牌加成 ApplyHandBuffs、Deploy 事件 DeploySource.AutoPlayFromHand、部署广播、Rally 195 → 信仰 605、起义 680、PlayOrder…）；
//       成功 ⇒ deployed++、ctx.TroopsPlayed[side]++（ChallengeLog.LogPlayTroop）、日志；失败（满场/无空格）⇒ Full++、按原下标插回手牌（牌不吞、顺序不变）、日志取消。
//   返回 fired = deployed（整卡接入时由内核 Dispatch 计入 hits；全 0 ⇒ declined++，属合法行使不是拒认）。
//   计费/牌手能量/PlayedCards 一律不碰（免费、非 Play）。
//
// ── 独立计数（不读写内核 9 计数 / 旧 lane 计数）────────────────────────────────────────────────────────────────
//   autoRows=ExecuteRow 实际开跑行数 · autoTargets=snapshot 项数 · autoDeployed=实际上场张数 · autoFull=满场/无空格取消次数 ·
//   autoNotInHand=非在手/非实例跳过次数 · autoUnsupported=运行期越出已证域整行中止次数。
// =====================================================================================================================
using System;
using System.Collections.Generic;
using System.Text;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        internal const string LineAAutoPlayKind = "LineA.AutoPlayFromHand";
        internal const string LineAAutoPlayShapeCa250Ta140 = "linea_ca250_autoplay_ta140";
        internal const int LineAAutoPlayCa = 250;
        internal const int LineAAutoPlayTaPreviousAbilityTargets = 140;

        // ── 载荷（handler 私有只读视图；不写回 truth/CardDef）────────────────────────────────────────────────
        sealed class LineAAutoPlayPayload : AtomRowPayload
        {
            internal int MaxTargets, FriendlyUnits, IncludeMinions;      // ta140 行：maxTargets∈{0,1} 有效；friendlyUnits/includeMinions 为原版 ta140 不读的休眠格（仅入闸）
            internal int PlayersAffected, FurtherMultiplier, ChanceOfHappening;   // pa 休眠（实参硬编码 false）；fm∈{0,1} 单轮；chance∈{0,100}
            internal int DormantDamage, DormantHeal, DormantHandBuff, DormantManaBuff, DormantBuffType;   // 同行不读残键只读诊断（⛔ 不施加）
        }

        // ── 独立计数 ───────────────────────────────────────────────────────────────────────────────────────
        static int _atomRowComposerAutoPlayRows;
        static int _atomRowComposerAutoPlayTargets;
        static int _atomRowComposerAutoPlayDeployed;
        static int _atomRowComposerAutoPlayFull;
        static int _atomRowComposerAutoPlayNotInHand;
        static int _atomRowComposerAutoPlayUnsupported;
        public static int StructuredAtomRowComposerAutoPlayRowsForTest { get { return _atomRowComposerAutoPlayRows; } }
        public static int StructuredAtomRowComposerAutoPlayTargetsForTest { get { return _atomRowComposerAutoPlayTargets; } }
        public static int StructuredAtomRowComposerAutoPlayDeployedForTest { get { return _atomRowComposerAutoPlayDeployed; } }
        public static int StructuredAtomRowComposerAutoPlayFullForTest { get { return _atomRowComposerAutoPlayFull; } }
        public static int StructuredAtomRowComposerAutoPlayNotInHandForTest { get { return _atomRowComposerAutoPlayNotInHand; } }
        public static int StructuredAtomRowComposerAutoPlayUnsupportedForTest { get { return _atomRowComposerAutoPlayUnsupported; } }
        internal static void ResetLineAAutoPlayCounters()
        {
            _atomRowComposerAutoPlayRows = 0; _atomRowComposerAutoPlayTargets = 0; _atomRowComposerAutoPlayDeployed = 0;
            _atomRowComposerAutoPlayFull = 0; _atomRowComposerAutoPlayNotInHand = 0; _atomRowComposerAutoPlayUnsupported = 0;
        }
        public static void ResetStructuredAtomRowComposerAutoPlayForTest() { ResetLineAAutoPlayCounters(); }
        static string LineAAutoPlayCountersText()
        {
            return "autoRows=" + _atomRowComposerAutoPlayRows + " autoTargets=" + _atomRowComposerAutoPlayTargets + " autoDeployed=" + _atomRowComposerAutoPlayDeployed
                + " autoFull=" + _atomRowComposerAutoPlayFull + " autoNotInHand=" + _atomRowComposerAutoPlayNotInHand + " autoUnsupported=" + _atomRowComposerAutoPlayUnsupported;
        }

        /// <summary>本原子形状判定（adapter/handler 共用同一份）：ca250 ∧ logic.targetCriteria 为 ta140 previousAbilityTargets ∧ 非选择窗裁剪支。
        /// 返回 false ⇒ NotMine（交旧路 / D1 / 后续目标适配器）；why=原因。纯读 truth 行。</summary>
        static bool LineAAutoPlayIsTa140CarryRow(CardAbilitiesTruth.LogicDto lg, out string why)
        {
            why = null;
            if (lg == null) { why = "logic=null"; return false; }
            if (lg.chosenAbility != LineAAutoPlayCa) { why = "chosenAbility=" + lg.chosenAbility + "≠250(autoPlayFromHand)"; return false; }
            var c = lg.targetCriteria;
            if (c == null) { why = "targetCriteria 缺席（无目标列表，不属 ta140 直接携带闭形）"; return false; }
            if (c.targetsAffected != LineAAutoPlayTaPreviousAbilityTargets) { why = "targetsAffected=" + c.targetsAffected + "≠140(previousAbilityTargets)（ta" + c.targetsAffected + " 不属本原子闭形：ta150 过滤/多轮、ta50 手牌选择窗均交旧路/D1）"; return false; }
            if (c.selectFromChooseResolution != 0) { why = "targetCriteria.selectFromChooseResolution=" + c.selectFromChooseResolution + "≠0（原版该旗跳过 maxTargets 裁剪走选择窗支，不属 ta140 直接携带闭形，交 D1/旧路）"; return false; }
            return true;
        }

        // ═══════════════════════════════════════════════════════════════════════════════�
        //  线 A 非单位目标适配器 · linea_ca250_autoplay_ta140
        //    · 原版 GetTargets(ta140) 的池 = BattleManager.previousAbilityTargets（静态表整表），不扫棋盘/手牌/牌库；Resolve 不调 ResolveUnitTargets。
        //    · 预解阶段只做「运行期前置闸」：裁剪需求 / 在手非部队 ⇒ Indeterminate（内核在 runs++/steps++/任意状态修改之前整行不认领，零计数零 RNG 交旧路）。
        //      通过 ⇒ Ok + 空表；真正的牌实例由 handler.ExecuteRow 在轮到本行时按 ctx.PreviousAbilityTargets 现读（前序行可能刚写入该表）。
        //    · 注册在列尾（线 A 槽内、线 B/C 之前）：只接 ca250∧ta140，不抢任何既有形状。
        // ═══════════════════════════════════════════════════════════════════════════════�
        internal sealed class LineACa250AutoPlayAdapter : AtomRowTargetAdapter
        {
            internal static readonly LineACa250AutoPlayAdapter Instance = new LineACa250AutoPlayAdapter();
            LineACa250AutoPlayAdapter() { }

            internal override string Shape { get { return LineAAutoPlayShapeCa250Ta140; } }
            internal override AtomRowTargetSubject Subject { get { return AtomRowTargetSubject.Player; } }   // 非单位行（目标是一/多张手牌实例，不是棋盘 UnitState）

            internal override bool TryClassify(CardAbilitiesTruth.CardDto tc, int abilityIndex, int logicIndex, CardAbilitiesTruth.LogicDto lg, out AtomRowTargetSpec spec, out string why)
            {
                spec = null; why = null;
                string dw;
                if (!LineAAutoPlayIsTa140CarryRow(lg, out dw)) { why = dw; return false; }
                var c = lg.targetCriteria;
                spec = new AtomRowTargetSpec { Shape = LineAAutoPlayShapeCa250Ta140, Ta = c.targetsAffected, Subject = AtomRowTargetSubject.Player, Criteria = c };
                return true;
            }

            internal override AtomRowTargetResolution Resolve(AtomRowTargetResolveContext rc)
            {
                if (rc == null || rc.Ctx == null) return new AtomRowTargetResolution { Status = TargetStatus.Indeterminate, Error = "ctx=null" };
                var p = rc.Step != null ? rc.Step.Payload as LineAAutoPlayPayload : null;
                if (p == null) return new AtomRowTargetResolution { Status = TargetStatus.Indeterminate, Error = "LineAAutoPlayPayload 缺失" };
                string blocker = LineAAutoPlayRuntimeBlocker(rc.Ctx, p, rc.Ctx.PreviousAbilityTargets);
                if (blocker != null) return new AtomRowTargetResolution { Status = TargetStatus.Indeterminate, Error = blocker };
                return new AtomRowTargetResolution { Status = TargetStatus.Ok, Targets = new List<UnitState>() };
            }
        }

        // ═══════════════════════════════════════════════════════════════════════════════�
        //  truth 行封闭形解码（纯函数；只读 DTO，不写回）
        // ═══════════════════════════════════════════════════════════════════════════════�
        static bool LineAAutoPlayFlag01(int v) { return v == 0 || v == 1; }

        /// <summary>criteria 其余格必须全默认（ta140 只读成员身份 + maxTargets 裁剪；friendlyUnits/includeMinions 为 live 行休眠值，只入闸不施加）。返回 null=全中性。</summary>
        static string LineAAutoPlayCriteriaResidueWhy(CardAbilitiesTruth.CriteriaDto c)
        {
            if (c.enemyUnits != 0) return "targetCriteria.enemyUnits=" + c.enemyUnits + "≠0（ta140 不按敌我筛；只收 live ta140 行的休眠残形）";
            if (c.includeHero != 0) return "targetCriteria.includeHero=" + c.includeHero + "≠0（ta140 不走 36 格卡种筛）";
            if (c.includeSpells != 0) return "targetCriteria.includeSpells=" + c.includeSpells + "≠0（ta140 不筛）";
            if (c.includeWhispers != 0) return "targetCriteria.includeWhispers=" + c.includeWhispers + "≠0（ta140 不筛）";
            if (c.includeWeapons != 0) return "targetCriteria.includeWeapons=" + c.includeWeapons + "≠0（ta140 不筛）";
            if (c.includeRemnants != 0) return "targetCriteria.includeRemnants=" + c.includeRemnants + "≠0（ta140 不筛）";
            if (c.includeHeroParts != 0) return "targetCriteria.includeHeroParts=" + c.includeHeroParts + "≠0（ta140 不筛）";
            if (c.includeSelf != 0) return "targetCriteria.includeSelf=" + c.includeSelf + "≠0（ta140 不筛）";
            if (c.excludeNotSelf != 0) return "targetCriteria.excludeNotSelf=" + c.excludeNotSelf + "≠0（ta140 不筛）";
            if (c.excludeSimilarCards != 0) return "targetCriteria.excludeSimilarCards=" + c.excludeSimilarCards + "≠0（ta140 不筛）";
            if (c.excludeTargetted != 0) return "targetCriteria.excludeTargetted=" + c.excludeTargetted + "≠0（ta140 不筛）";
            if (c.excludeFriendlyHero != 0) return "targetCriteria.excludeFriendlyHero=" + c.excludeFriendlyHero + "≠0（ta140 不筛）";
            if (c.excludeEnemyHero != 0) return "targetCriteria.excludeEnemyHero=" + c.excludeEnemyHero + "≠0（ta140 不筛）";
            if (c.chosenArmy != 0) return "targetCriteria.chosenArmy=" + c.chosenArmy + "≠0（ta140 不走 36 格阵营筛）";
            if (c.armyFilter != 0) return "targetCriteria.armyFilter=" + c.armyFilter + "≠0（ta140 不走 36 格阵营筛）";
            if (c.keywordFilter != 0) return "targetCriteria.keywordFilter=" + c.keywordFilter + "≠0（ta140 不筛；带关键词筛的是 ta150 交旧路）";
            if (c.excludeRace != 0) return "targetCriteria.excludeRace=" + c.excludeRace + "≠0（ta140 不筛）";
            if (c.traitsFilter != 0) return "targetCriteria.traitsFilter=" + c.traitsFilter + "≠0（ta140 不筛）";
            if (c.conditionsFilter != 0) return "targetCriteria.conditionsFilter=" + c.conditionsFilter + "≠0（ta140 不筛）";
            if (c.excludeTrait != 0) return "targetCriteria.excludeTrait=" + c.excludeTrait + "≠0（ta140 不筛）";
            if (c.excludeCondition != 0) return "targetCriteria.excludeCondition=" + c.excludeCondition + "≠0（ta140 不筛）";
            if (c.attackFilter != 0 || c.attackFilterOption != 0) return "targetCriteria.attackFilter/Option=" + c.attackFilter + "/" + c.attackFilterOption + "≠0（ta140 不筛）";
            if (c.currentHealthFilter != 0 || c.currentHealthFilterOption != 0) return "targetCriteria.currentHealthFilter/Option=" + c.currentHealthFilter + "/" + c.currentHealthFilterOption + "≠0（ta140 不筛）";
            if (c.manaCostFilter != 0 || c.manaCostFilterOption != 0) return "targetCriteria.manaCostFilter/Option=" + c.manaCostFilter + "/" + c.manaCostFilterOption + "≠0（ta140 不筛）";
            if (c.rarityFilter != 0 || c.rarityFilterOption != 0) return "targetCriteria.rarityFilter/Option=" + c.rarityFilter + "/" + c.rarityFilterOption + "≠0（ta140 不筛）";
            if (c.spellType != 0) return "targetCriteria.spellType=" + c.spellType + "≠0（ta140 不筛）";
            if (c.filterSpecificCards != null && c.filterSpecificCards.Length != 0) return "targetCriteria.filterSpecificCards 非空（ta140 不筛白名单）";
            if (c.excludeEnchantments != null && c.excludeEnchantments.Length != 0) return "targetCriteria.excludeEnchantments 非空（ta140 不筛附魔）";
            if (c.playerTurn != 0 || c.countOptions != 0 || c.triggerIf != 0 || c.referenceValue != 0) return "targetCriteria 夹带 BoardCriteria 自有标量（ta140 不读）";
            // Unity JsonUtility / 共享 DTO 会把省略的嵌套 countCriteria 物化成非 null 全零对象 ⇒ 只有非中性才算夹带（同 TruthCriteriaAbsent 口径）。
            if (c.countCriteria != null && !TruthCriteriaAbsent(c.countCriteria.ToCriteriaDto())) return "targetCriteria 夹带非中性 BoardCriteria.countCriteria（ta140 不读）";
            return null;
        }

        /// <summary>summon 块严格中性（ca250 全程不读 summonCriteria；live BL55 ta140 行 summon 缺席）。返回 null=中性。</summary>
        static string LineAAutoPlayDormantSummonWhy(CardAbilitiesTruth.SummonDto sm)
        {
            if (sm == null) return null;
            if (sm.unitsToSummon != null && sm.unitsToSummon.Length != 0) return "summon.unitsToSummon 非空（ca250 支不读 summonCriteria，只收缺席/空）";
            if (sm.summonAllTargets != 0) return "summon.summonAllTargets=" + sm.summonAllTargets + "≠0（ca250 支不读 summonCriteria）";
            if (sm.createAtPos != 0) return "summon.createAtPos=" + sm.createAtPos + "≠0（ca250 落点恒 GetNextSlotWithoutDisplacing，不读 createAtPos）";
            if (sm.moveToPos != 0) return "summon.moveToPos=" + sm.moveToPos + "≠0（ca250 不读 summonCriteria）";
            if (sm.isForEnemy != 0) return "summon.isForEnemy=" + sm.isForEnemy + "≠0（ca250 落点只看牌主 isPlayer，不读 isForEnemy）";
            if (sm.chooseCardInPlay != 0) return "summon.chooseCardInPlay=" + sm.chooseCardInPlay + "≠0（ca250 不读 summonCriteria）";
            if (sm.keepEffects != 0) return "summon.keepEffects=" + sm.keepEffects + "≠0（ca250 不读 summonCriteria）";
            if (sm.shouldRemoveFromCemetery != 0) return "summon.shouldRemoveFromCemetery=" + sm.shouldRemoveFromCemetery + "≠0（ca250 不读 summonCriteria）";
            return null;
        }

        /// <summary>ca250 ta140 封闭形解码。返回 null=Accepted（payload 已填）；非 null=Rejected 原因。</summary>
        static string LineAAutoPlayDecode(CardAbilitiesTruth.LogicDto lg, LineAAutoPlayPayload p)
        {
            var c = lg.targetCriteria;
            if (c.targetsAffected != LineAAutoPlayTaPreviousAbilityTargets) return "targetCriteria.targetsAffected=" + c.targetsAffected + "≠140";
            if (c.selectFromChooseResolution != 0) return "targetCriteria.selectFromChooseResolution=" + c.selectFromChooseResolution + "≠0（选择窗支 NotMine）";
            if (c.targetSelectMethod != 0) return "targetCriteria.targetSelectMethod=" + c.targetSelectMethod + "≠0（只收默认 0；确定性排序裁剪未建模）";
            if (!LineAAutoPlayFlag01(c.maxTargets)) return "targetCriteria.maxTargets=" + c.maxTargets + "∉{0,1}（只收不裁剪(0)或单张上限(1)的直接携带闭形；>1 随机裁剪未建模）";
            if (!LineAAutoPlayFlag01(c.friendlyUnits)) return "targetCriteria.friendlyUnits=" + c.friendlyUnits + "∉{0,1}";
            if (!LineAAutoPlayFlag01(c.includeMinions)) return "targetCriteria.includeMinions=" + c.includeMinions + "∉{0,1}";
            string rw = LineAAutoPlayCriteriaResidueWhy(c);
            if (rw != null) return rw;

            // 以下为原版 ca250 支不读的行级修饰/残键封闭闸（只入闸/投影/诊断，⛔ 不施加）。
            if (lg.playersAffected != 0 && lg.playersAffected != 10 && lg.playersAffected != 20) return "playersAffected=" + lg.playersAffected + "∉{0,10,20}（休眠值仅收现池三档）";
            if (lg.furtherMultiplier < 0 || lg.furtherMultiplier > 1) return "furtherMultiplier=" + lg.furtherMultiplier + "∉{0,1}（fm>1 原版多轮重跑本行，轮间 possibleTargets 刷新/残留未整段实读 ⇒ 不硬收；fm<0 未映射）";
            if (!AtomRowComposerCriteriaStrictNeutral(lg.multiplier)) return "multiplier 非中性（原版轮数 = GetTargets(multiplier).Count × fm ⇒ 动态多轮，不归本原子单轮闭形）";
            int ch = lg.chanceOfHappening;
            if (ch != 0 && ch != 100) return "chanceOfHappening=" + ch + "（1..99 概率掷骰未映射；原版仅 0/100 必中不掷骰）";
            if (lg.checkIfCasterInPlay != 0) return "checkIfCasterInPlay=" + lg.checkIfCasterInPlay + "≠0（ca250 实参硬编码 false；truth 非零未映射）";
            string sw = LineAAutoPlayDormantSummonWhy(lg.summon);
            if (sw != null) return sw;

            string dmw = AtomBuiltinDormantDamageWhy(lg.damage);
            if (dmw != null) return "同行休眠 damage 不在封闭残形：" + dmw;
            int dh;
            string hw = AtomBuiltinDormantHealWhy(lg, out dh);
            if (hw != null) return "同行休眠 heal 不在封闭残形：" + hw;
            string hbw = AtomBuiltinDormantHandBuffWhy(lg.handBuff);
            if (hbw != null) return "同行休眠 handBuff 不在封闭残形：" + hbw;
            string mw = AtomBuiltinDormantManaBuffWhy(lg.manaBuff);
            if (mw != null) return "同行休眠 manaBuff 不在封闭残形：" + mw;
            int dbt = 0;
            if (lg.buff != null && !PilotTruthBuffNeutral(lg.buff))
            {
                int bt, tn, tv, d1, d2, d3, d4, d5;
                string fw = AtomRowComposerDecodeDormantBuff(lg.buff, out bt, out tn, out tv, out d1, out d2, out d3, out d4, out d5);
                if (fw != null) return "同行休眠 buff 不在封闭残形：" + fw;
                dbt = bt;
            }

            p.MaxTargets = c.maxTargets; p.FriendlyUnits = c.friendlyUnits; p.IncludeMinions = c.includeMinions;
            p.PlayersAffected = lg.playersAffected; p.FurtherMultiplier = lg.furtherMultiplier; p.ChanceOfHappening = ch;
            p.DormantDamage = !PilotTruthDamageNeutral(lg.damage) ? lg.damage.minDamage : 0;
            p.DormantHeal = dh;
            p.DormantHandBuff = !AtomRowComposerHandBuffNeutral(lg.handBuff) ? 1 : 0;
            p.DormantManaBuff = !PilotTruthManaNeutral(lg.manaBuff) ? 1 : 0;
            p.DormantBuffType = dbt;
            return null;
        }

        // ═══════════════════════════════════════════════════════════════════════════════�
        //  线 A 原子 6 · AutoPlayFromHand（ca250 autoPlayFromHand · ta140 直接携带闭形 → 唯一原语 DeployFree(fromHand:true)）
        // ═══════════════════════════════════════════════════════════════════════════════�
        internal sealed class LineAAutoPlayHandler : AtomRowHandler
        {
            internal static readonly LineAAutoPlayHandler Instance = new LineAAutoPlayHandler();
            LineAAutoPlayHandler() { }

            internal override string Kind { get { return LineAAutoPlayKind; } }
            internal override TargetPayloadRole TargetRole { get { return TargetPayloadRole.Other; } }

            internal override AtomRowDecodeOutcome TryDecodeRow(AtomRowDecodeContext dc, AtomRowComposerRowPlan row, out string why)
            {
                why = null;
                var lg = row != null ? row.Logic : null;
                if (lg == null || lg.chosenAbility != LineAAutoPlayCa) return AtomRowDecodeOutcome.NotMine;
                string shapeWhy;
                if (!LineAAutoPlayIsTa140CarryRow(lg, out shapeWhy)) { why = shapeWhy; return AtomRowDecodeOutcome.NotMine; }
                var t = dc != null ? dc.Target : null;
                if (t == null || t.Subject != AtomRowTargetSubject.Player || !string.Equals(t.Shape, LineAAutoPlayShapeCa250Ta140, StringComparison.Ordinal))
                {
                    why = "LineA.AutoPlayFromHand ca250 ta140 只收本模块非单位适配器行(" + LineAAutoPlayShapeCa250Ta140 + ")（当前 " + (t != null ? t.Subject + "/" + (t.Shape ?? "null") + "/ta" + t.Ta : "null") + "）";
                    return AtomRowDecodeOutcome.Rejected;
                }
                var p = new LineAAutoPlayPayload();
                string w = LineAAutoPlayDecode(lg, p);
                if (w != null) { why = "LineA.AutoPlayFromHand " + w; return AtomRowDecodeOutcome.Rejected; }
                row.Payload = p;
                return AtomRowDecodeOutcome.Accepted;
            }

            /// <summary>行级投影（既有钩）：ca250 不是 ca20 固定治疗读点 ⇒ 运行期 abilityHeal(ai,li) 必须为空。</summary>
            internal override string RuntimeProjectionWhy(AtomRowProjectionContext pc)
            {
                return AtomBuiltinRuntimeRowHealColumnWhy(pc != null ? pc.Card : null, pc != null ? pc.Truth : null, pc != null ? pc.AbilityIndex : -1, pc != null ? pc.LogicIndex : -1);
            }

            internal override int ExecuteRow(AtomRowExecuteContext ec)
            {
                var p = ec != null && ec.Step != null ? ec.Step.Payload as LineAAutoPlayPayload : null;
                if (p == null || ec.Ctx == null) return 0;
                var ctx = ec.Ctx; string by = ec.By ?? "LineA.AutoPlayFromHand";
                if (ctx.Players == null || ctx.Players.Length < 2 || ctx.Players[0] == null || ctx.Players[1] == null || ctx.TroopsPlayed == null || ctx.TroopsPlayed.Length < 2)
                {
                    ctx.Log(by + "：LineA.AutoPlayFromHand 上下文缺玩家座位 ⇒ 不自动打出（零状态）");
                    return 0;
                }
                // snapshot = 原版 possibleTargets = GetTargets(ta140) 的整表 AddRange 副本（结算期间不受监听器/后续动作改写）。
                var snap = new List<CardRef>();
                if (ctx.PreviousAbilityTargets != null) for (int k = 0; k < ctx.PreviousAbilityTargets.Count; k++) snap.Add(ctx.PreviousAbilityTargets[k]);

                // 运行期前置闸：整行先判，未过 ⇒ 零动作零状态零 RNG（⛔ 不半执行）；内核路径 adapter.Resolve 已在 runs++ 之前回 Indeterminate。
                string blocker = LineAAutoPlayRuntimeBlocker(ctx, p, snap);
                if (blocker != null)
                {
                    _atomRowComposerAutoPlayUnsupported++;
                    ctx.Log(by + "：⛔ " + blocker + " ⇒ 本行不自动打出任何牌（整行零状态零 RNG，交旧路）；计数[" + LineAAutoPlayCountersText() + "]");
                    return 0;
                }

                _atomRowComposerAutoPlayRows++;
                _atomRowComposerAutoPlayTargets += snap.Count;
                int deployed = 0, full = 0, notInHand = 0;
                for (int k = 0; k < snap.Count; k++)
                {
                    var r = snap[k];
                    var inst = r.Inst;
                    string nm = (inst != null && inst.Card != null) ? (inst.Card.Name ?? inst.Card.Id ?? "?") : (r.Name ?? "?");
                    if (inst == null)
                    {
                        notInHand++;
                        ctx.Log(by + "：autoPlayFromHand 目标[" + k + "]「" + nm + "」不是实例（空/仅模板）⇒ 原版 IsInHand()==false 且非 inDeckDrawing ⇒ AddAutoPlayFromHand 只警告不入队（零动作）");
                        continue;
                    }
                    int side, idx;
                    if (!LineAAutoPlayTryLocateInHand(ctx, inst, out side, out idx))
                    {
                        notInHand++;
                        ctx.Log(by + "：autoPlayFromHand 目标[" + k + "]「" + nm + "」不在任何一方手牌（已在场/牌库/弃牌/已离手）⇒ 原版不入队或协程 IsInHand()==false 警告取消（零动作、不吞牌、不挪牌）");
                        continue;
                    }
                    var hand = ctx.Players[side].Hand;
                    // 原版 state1/2：RemoveCardFromHand → MinionManager.PlayMinionFromHand → MinionPlayedIntoField；本仓唯一等价原语 = DeployFree(fromHand:true)。
                    hand.RemoveAt(idx);
                    int slot;
                    bool ok = DeployFree(ctx, side, inst, out slot, fromHand: true);
                    if (ok)
                    {
                        deployed++;
                        ctx.TroopsPlayed[side]++;   // 原版 state4 ChallengeLogMgr.LogPlayTroop（打出的部队卡张数）
                        ctx.Log(by + "：ca250 autoPlayFromHand「" + nm + "」从座位" + side + "手牌[" + idx + "] 免费自动上场→槽 " + slot
                            + "（牌主=isPlayer→该方棋盘；fromHand=true：兑现手牌加成/DeploySource=AutoPlayFromHand/Rally；0 法力消耗 0 RNG；原版 _ResolveCardAutoSummoned_d__511）");
                    }
                    else
                    {
                        full++;
                        int at = idx < 0 ? 0 : (idx > hand.Count ? hand.Count : idx);
                        hand.Insert(at, inst);   // 满场取消：原版从未 RemoveCardFromHand ⇒ 原位保留、顺序不变
                        ctx.Log(by + "：autoPlayFromHand「" + nm + "」座位" + side + " 无可用格（原版 IsAvailableSlot(1)==false → No room available. Cancelling auto summon）⇒ 取消：牌原位留在手牌[" + at + "]，不扣费不上场");
                    }
                }
                _atomRowComposerAutoPlayDeployed += deployed;
                _atomRowComposerAutoPlayFull += full;
                _atomRowComposerAutoPlayNotInHand += notInHand;
                ctx.Log(by + "：ca250 autoPlayFromHand 行结算（ta140 直接携带 previousAbilityTargets " + snap.Count + " 项 · maxTargets=" + p.MaxTargets + "（0/池≤上限 ⇒ 不裁剪）· fm=" + p.FurtherMultiplier + " 单轮 · pa=" + p.PlayersAffected + " 休眠 · summon 无 · 免费 0 RNG 0 裁剪）⇒ 实际上场 "
                    + deployed + "、满场取消 " + full + "、不在手牌跳过 " + notInHand + "；计数[" + LineAAutoPlayCountersText() + "]");
                return deployed;
            }
        }

        /// <summary>在 ctx.Players[0/1].Hand 中按引用定位实例；返回 false=不在任何一方手牌。</summary>
        static bool LineAAutoPlayTryLocateInHand(BattleContext ctx, CardInstance inst, out int side, out int index)
        {
            side = -1; index = -1;
            if (ctx == null || ctx.Players == null || inst == null) return false;
            for (int s = 0; s < ctx.Players.Length && s < 2; s++)
            {
                var ps = ctx.Players[s];
                if (ps == null || ps.Hand == null) continue;
                for (int i = 0; i < ps.Hand.Count; i++)
                {
                    if (ReferenceEquals(ps.Hand[i], inst)) { side = s; index = i; return true; }
                }
            }
            return false;
        }

        /// <summary>运行期前置闸（adapter 预解与 handler 入口共用同一判据）：返回 null=可执行；非 null=整行不归本原子确定域（交旧路）。
        /// ① maxTargets>0 且静态表条数 > maxTargets ⇒ 原版随机裁剪（2×GetRandomInt/张）未建模；
        /// ② 任一仍在手牌的目标 cardType!=0 ⇒ 非部队自动上场（PlayMinionFromHand 对战术/其他类型的原始行为）未证。</summary>
        static string LineAAutoPlayRuntimeBlocker(BattleContext ctx, LineAAutoPlayPayload p, IList<CardRef> refs)
        {
            if (ctx == null || ctx.Players == null || ctx.Players.Length < 2 || ctx.Players[0] == null || ctx.Players[1] == null) return "上下文缺玩家座位";
            if (refs == null) return null;
            if (p.MaxTargets > 0 && refs.Count > p.MaxTargets)
                return "previousAbilityTargets.Count=" + refs.Count + " > maxTargets=" + p.MaxTargets + " ⇒ 原版 GetTargets 随机裁剪(maxTargets,targetSelectMethod=0)未建模（零 RNG 交旧路）";
            for (int k = 0; k < refs.Count; k++)
            {
                var inst = refs[k].Inst;
                if (inst == null || inst.Card == null) continue;
                int side, idx;
                if (!LineAAutoPlayTryLocateInHand(ctx, inst, out side, out idx)) continue;
                if (inst.Card.CardType != 0)
                    return "在手的 previousAbilityTargets[" + k + "]「" + (inst.Card.Name ?? inst.Card.Id ?? "?") + "」cardType=" + inst.Card.CardType + "≠0(Minion) ⇒ 非部队 Autoplay 原始行为未证（整行零动作交旧路）";
            }
            return null;
        }

        // ═══════════════════════════════════════════════════════════════════════════════�
        //  只读/合成 ForTest 诊断口（仅供 B547；⛔ 生产侧别调；不改变旧计数含义）
        // ═══════════════════════════════════════════════════════════════════════════════�
        /// <summary>合成/真读 truth 行只读解码：同一 adapter.TryClassify + 同一 handler.TryDecodeRow。
        /// 返回 "NotMine"（非 ca250 / ta150 / ta50 / 选择窗支）· "Rejected"（ca250 ta140 但越形，why=原因）· "Accepted|max=..;friendly=..;minions=..;pa=..;fm=..;chance=..;dormantDiscount…"。零计数零状态。</summary>
        public static string StructuredAtomRowComposerAutoPlayDecodeForTest(CardAbilitiesTruth.LogicDto lg, out string why)
        {
            why = null;
            AtomComposerEnsureKernel();
            if (lg == null) { why = "logic=null"; return "NotMine"; }
            var row = new AtomRowComposerRowPlan { AbilityIndex = 0, LogicIndex = 0, Ca = lg.chosenAbility, Logic = lg, Modifiers = AtomRowModifiers.FromLogic(lg) };
            AtomRowTargetSpec spec = null; string aw;
            if (!LineACa250AutoPlayAdapter.Instance.TryClassify(null, 0, 0, lg, out spec, out aw)) { why = aw; return "NotMine"; }
            var dc = new AtomRowDecodeContext { Card = null, Truth = null, Ability = null, AbilityIndex = 0, LogicIndex = 0, CardId = "B547_SYNTH", DisplayName = "B547_SYNTH", Target = spec };
            AtomRowDecodeOutcome oc = LineAAutoPlayHandler.Instance.TryDecodeRow(dc, row, out why);
            if (oc == AtomRowDecodeOutcome.NotMine) return "NotMine";
            if (oc == AtomRowDecodeOutcome.Rejected) return "Rejected";
            var p = (LineAAutoPlayPayload)row.Payload;
            return "Accepted|max=" + p.MaxTargets + ";friendly=" + p.FriendlyUnits + ";minions=" + p.IncludeMinions + ";pa=" + p.PlayersAffected + ";fm=" + p.FurtherMultiplier + ";chance=" + p.ChanceOfHappening
                + ";dormantDamage=" + p.DormantDamage + ";dormantHeal=" + p.DormantHeal + ";dormantHandBuff=" + p.DormantHandBuff + ";dormantManaBuff=" + p.DormantManaBuff + ";dormantBuffType=" + p.DormantBuffType;
        }

        /// <summary>只读诊断：直接问内置 trigger0_tactic 帧 TryDecodeTruth / RuntimeProjectionWhy，返回 "ok:&lt;kinds&gt;" / "decodeFail: …" / "runtimeDrift: …"。零计数零状态。</summary>
        public static string StructuredAtomRowComposerAutoPlayFrameDiagForTest(CardDef card)
        {
            if (card == null || string.IsNullOrEmpty(card.Id)) return "null card";
            var tc = CardAbilitiesTruth.Find(card.Id);
            if (tc == null) return "truth missing";
            AtomComposerEnsureKernel();
            AtomRowComposerPlan p; string why;
            if (!AtomTrigger0TacticFrame.Instance.TryDecodeTruth(card, tc, out p, out why) || p == null) return "decodeFail: " + (why ?? "?");
            var kinds = new List<string>();
            for (int i = 0; i < p.Steps.Count; i++) kinds.Add(p.Steps[i].Kind + "/" + p.Steps[i].TargetShape);
            string rw = AtomTrigger0TacticFrame.Instance.RuntimeProjectionWhy(card, tc, p);
            return rw == null ? "ok: " + string.Join(" ", kinds.ToArray()) : "runtimeDrift: " + rw;
        }

        // 内部：取 live 行并走同一 adapter + handler 解码为 row（供以下 ForTest 共用）。零副作用。
        static bool LineAAutoPlayPrepareTruthRow(CardDef card, int abilityIndex, int logicIndex, out CardAbilitiesTruth.CardDto tc, out AtomRowComposerRowPlan row, out AtomRowTargetSpec spec, out string why)
        {
            tc = null; row = null; spec = null; why = null;
            var t = CardAbilitiesTruth.Find(card.Id);
            var lg = t != null && t.abilities != null && abilityIndex >= 0 && abilityIndex < t.abilities.Length && t.abilities[abilityIndex] != null && t.abilities[abilityIndex].logic != null && logicIndex >= 0 && logicIndex < t.abilities[abilityIndex].logic.Length ? t.abilities[abilityIndex].logic[logicIndex] : null;
            if (lg == null) { why = "truth 行不存在"; return false; }
            string aw;
            if (!LineACa250AutoPlayAdapter.Instance.TryClassify(t, abilityIndex, logicIndex, lg, out spec, out aw)) { why = "NotMine: " + (aw ?? "?"); return false; }
            row = new AtomRowComposerRowPlan { AbilityIndex = abilityIndex, LogicIndex = logicIndex, Ca = lg.chosenAbility, Logic = lg, Modifiers = AtomRowModifiers.FromLogic(lg), Target = spec, TargetAdapter = LineACa250AutoPlayAdapter.Instance, Handler = LineAAutoPlayHandler.Instance, Kind = LineAAutoPlayKind };
            var dc = new AtomRowDecodeContext { Card = card, Truth = t, Ability = t.abilities[abilityIndex], AbilityIndex = abilityIndex, LogicIndex = logicIndex, CardId = t.id ?? card.Id, DisplayName = string.IsNullOrEmpty(t.name) ? card.Id : t.name, Target = spec };
            AtomRowDecodeOutcome oc = LineAAutoPlayHandler.Instance.TryDecodeRow(dc, row, out why);
            if (oc != AtomRowDecodeOutcome.Accepted) { if (oc == AtomRowDecodeOutcome.NotMine) why = "NotMine: " + (why ?? "?"); return false; }
            tc = t;
            return true;
        }

        /// <summary>合成直调：真读 truth 行 (ab,lg) 走同一 adapter+handler 解码 + 同一 ExecuteRow（不经内核 Dispatch ⇒ 只动本原子独立计数；runs/steps/hits 不动）。
        /// 返回 fired = 实际上场张数；非 Accepted ⇒ 0 + why；运行期前置闸未过 ⇒ 0 + why（零动作零状态）。</summary>
        public static int StructuredAtomRowComposerAutoPlayExecuteTruthRowForTest(BattleContext ctx, int owner, CardDef card, int abilityIndex, int logicIndex, out string why)
        {
            why = null;
            if (ctx == null || card == null) { why = "ctx/card=null"; return 0; }
            AtomComposerEnsureKernel();
            CardAbilitiesTruth.CardDto tc; AtomRowComposerRowPlan row; AtomRowTargetSpec spec;
            if (!LineAAutoPlayPrepareTruthRow(card, abilityIndex, logicIndex, out tc, out row, out spec, out why)) return 0;
            var rc = new AtomRowTargetResolveContext { Ctx = ctx, Owner = owner, Card = card, Step = row, StepIndex = logicIndex, Binding = new AtomRowEntryBinding { Trigger = 0, TriggerValue = 0, AbilityIndex = abilityIndex, RequiresPayment = false, PaymentAmount = 0 }, Role = LineAAutoPlayHandler.Instance.TargetRole, CommitRandom = true };
            var res = LineACa250AutoPlayAdapter.Instance.Resolve(rc);
            if (res == null || res.Status != TargetStatus.Ok) { why = "adapter." + (res == null ? "Null" : res.Status + ": " + res.Error); return 0; }
            var binding = new AtomRowEntryBinding { Trigger = 0, TriggerValue = 0, AbilityIndex = abilityIndex, RequiresPayment = false, PaymentAmount = 0 };
            var ec = new AtomRowExecuteContext
            {
                Ctx = ctx, Owner = owner, Card = card, Step = row, StepIndex = logicIndex, Targets = new List<UnitState>(), By = "B547合成·" + card.Id + "·row(" + abilityIndex + "," + logicIndex + ")",
                ByRoot = "B547合成", SourceName = string.IsNullOrEmpty(card.Name) ? card.Id : card.Name, CastToken = "b547:truth", Binding = binding, Frame = null,
            };
            return LineAAutoPlayHandler.Instance.ExecuteRow(ec);
        }

        /// <summary>合成 DTO 直调（不改 truth）：合成 ta140 行经同一 adapter+handler 解码 + 同一 ExecuteRow；adapter 预解也走同一前置闸。
        /// caster = 调用方给的上场卡定义（仅作上下文/日志；ca250 不读其运行期模板列）。返回 fired=实际上场张数；NotMine/Rejected/前置闸未过 ⇒ 0 + why，零动作零状态。</summary>
        public static int StructuredAtomRowComposerAutoPlayExecuteSyntheticForTest(BattleContext ctx, int owner, CardDef caster, CardAbilitiesTruth.LogicDto lg, out string why)
        {
            why = null;
            if (ctx == null || caster == null) { why = "ctx/caster=null"; return 0; }
            if (lg == null) { why = "logic=null"; return 0; }
            AtomComposerEnsureKernel();
            var row = new AtomRowComposerRowPlan { AbilityIndex = 0, LogicIndex = 0, Ca = lg.chosenAbility, Logic = lg, Modifiers = AtomRowModifiers.FromLogic(lg) };
            AtomRowTargetSpec spec = null; string aw;
            if (!LineACa250AutoPlayAdapter.Instance.TryClassify(null, 0, 0, lg, out spec, out aw)) { why = aw ?? "NotMine"; return 0; }
            var dc = new AtomRowDecodeContext { Card = caster, Truth = null, Ability = null, AbilityIndex = 0, LogicIndex = 0, CardId = caster.Id ?? "B547_SYNTH", DisplayName = caster.Name ?? "B547_SYNTH", Target = spec };
            AtomRowDecodeOutcome oc = LineAAutoPlayHandler.Instance.TryDecodeRow(dc, row, out why);
            if (oc != AtomRowDecodeOutcome.Accepted) { if (oc == AtomRowDecodeOutcome.NotMine) why = why ?? "NotMine"; return 0; }
            row.Handler = LineAAutoPlayHandler.Instance; row.Kind = LineAAutoPlayKind; row.Target = spec; row.TargetAdapter = LineACa250AutoPlayAdapter.Instance;
            var binding = new AtomRowEntryBinding { Trigger = 0, TriggerValue = 0, AbilityIndex = 0, RequiresPayment = false, PaymentAmount = 0 };
            // ⚠️ 本合成口故意**不**经 adapter.Resolve 预解：直调 handler.ExecuteRow，用来单独钉住 handler 入口的运行期前置闸（整行零动作 + 独立 Unsupported 计数）。
            //    内核真实路径（先 PreResolve 再 Dispatch）的「runs++ 之前拦下」由 ExecuteTruthRowForTest / PreResolveForTest 钉住。
            var ec = new AtomRowExecuteContext
            {
                Ctx = ctx, Owner = owner, Card = caster, Step = row, StepIndex = 0, Targets = new List<UnitState>(), By = "B547合成DTO·" + (caster.Id ?? "?"), ByRoot = "B547合成DTO", SourceName = caster.Name ?? caster.Id ?? "?", CastToken = "b547:synthdto", Binding = binding,
            };
            return LineAAutoPlayHandler.Instance.ExecuteRow(ec);
        }

        /// <summary>只读诊断：直接调本 handler 的行级运行期投影钩 RuntimeProjectionWhy（同一 LineAAutoPlayHandler.Instance；不改任何状态/计数）。
        /// 返回 null=吻合；非 null=Drift 原因（例如运行期 abilityHeal(ai,li) 非空 —— ca250 行 truth 非 ca20 治疗读点）。</summary>
        public static string StructuredAtomRowComposerAutoPlayProjectionForTest(CardDef runtimeCard, string truthCardId, int abilityIndex, int logicIndex)
        {
            AtomComposerEnsureKernel();
            var tc = string.IsNullOrEmpty(truthCardId) ? null : CardAbilitiesTruth.Find(truthCardId);
            var pc = new AtomRowProjectionContext { Card = runtimeCard, Truth = tc, AbilityIndex = abilityIndex, LogicIndex = logicIndex };
            return LineAAutoPlayHandler.Instance.RuntimeProjectionWhy(pc);
        }

        /// <summary>只读诊断：对 live truth 行 (ab,lg) 只跑 adapter.Resolve 的运行期前置闸，返回 "Ok"/"Indeterminate"/"NotMine"/"Rejected"（why=原因）。零状态零计数零 RNG。</summary>
        public static string StructuredAtomRowComposerAutoPlayPreResolveForTest(BattleContext ctx, int owner, CardDef card, int abilityIndex, int logicIndex, out string why)
        {
            why = null;
            if (ctx == null || card == null) { why = "ctx/card=null"; return "Indeterminate"; }
            AtomComposerEnsureKernel();
            CardAbilitiesTruth.CardDto tc; AtomRowComposerRowPlan row; AtomRowTargetSpec spec;
            if (!LineAAutoPlayPrepareTruthRow(card, abilityIndex, logicIndex, out tc, out row, out spec, out why)) return why != null && why.StartsWith("NotMine", StringComparison.Ordinal) ? "NotMine" : "Rejected";
            var binding = new AtomRowEntryBinding { Trigger = 0, TriggerValue = 0, AbilityIndex = abilityIndex, RequiresPayment = false, PaymentAmount = 0 };
            var rc = new AtomRowTargetResolveContext { Ctx = ctx, Owner = owner, Card = card, Step = row, StepIndex = logicIndex, Binding = binding, Role = LineAAutoPlayHandler.Instance.TargetRole, CommitRandom = true };
            var res = LineACa250AutoPlayAdapter.Instance.Resolve(rc);
            if (res == null) { why = "null"; return "Null"; }
            why = res.Error ?? res.Detail;
            return res.Status.ToString();
        }
    }
}
