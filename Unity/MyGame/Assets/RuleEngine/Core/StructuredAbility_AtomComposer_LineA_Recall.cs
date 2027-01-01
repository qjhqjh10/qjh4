// StructuredAbility_AtomComposer_LineA_Recall.cs — 会话511 · Wave4 原子补全 · 线 A「正文原子」：Recall / 回手·回牌库（Kind = "LineA.Recall"）
//
// ── 范围（只注册进 LineA 槽；⛔ 不改内核调度 / Builtin* / V23 / AtomEngine / truth / 旧 lane / 旧 owner 表）──────────────
//   只解 `chosenAbility ∈ {140 recallToOwnerHand, 150 recallToCasterHand, 300 recallToDeck, 301 recallToDeckToTop}` 的
//   **战场单位 → 其所有者手牌/牌库** 封闭形：目标行必须是内置 `ta30_chosen`（点定单位；纯 ta30，由内置适配器先分类）。
//   · ca140 / ca150 → 目标属主手牌（Dest="hand"）。
//   · ca300　　　　→ 目标属主牌库随机位插入（Dest="deck"；原版单次 GetRandomInt 取位）。
//   · ca301　　　　→ 目标属主牌库顶（Dest="decktop"；原版仍先吃一格随机再忽略、落顶）。
//   ⛔ 不认（本 handler 返回 NotMine，交旧 owner / 留分诊）：
//       ta50 手牌域（ASH82 / DA75 active / Path of the Seer 的「手牌→牌库」）、ta60 墓地域 + selectFromChooseResolution 选择窗
//       （SAU39 / UM61）、ta20 载体自指（ASH13 旧 owner structured_control_wave1 已认领；TL16 / GOF80 / SOR66 / GOF2）、
//       ta10 筛选（DA51 ab1）。它们的目标不是「已解出的战场 UnitState」，本原子不越域硬凑。
//   ⛔ 不认任何非纯 ta30 的 targetCriteria（friendlyUnits/includeSelf 等额外筛选；由内置 ta30_chosen 的 AtomOnlyTaWhy 判）。
//   注册序：LineA 槽尾（内置 ta30_chosen 最先；旧 v1–v22 / 事实表在调度里先于 v23；D2a/D2b 在 v23 之后）。
//
// ── 原版语义（第一权威 Ghidra d:/2/tools/decomp_full/；本会话实读）────────────────────────────────────────────────
//   · `AbilityLogic__PlayAbility.c:541-566`（case 0x8c = ca140 recallToOwnerHand）：
//       逐目标（possibleTargets 原序）`AddRecallToHand(manager, target, target.isPlayer(+0x40), abilityData.priority(+0x44),
//       thisCard.checkIfCasterInPlay(+0x74), abilityData.thisCard(+0x10), abilityData.blockPlayerActions(+0x48), 0)`。
//   · `AbilityLogic__PlayAbility.c:568-583`（case 0x96 = ca150 recallToCasterHand）：
//       同形，但第 3 实参 = `actingCard.isPlayer(+0x40)`（施放者/行动卡那一方）而非 target.isPlayer。
//   · `AbilityLogic__PlayAbility.c:2160-2180`（case 300 recallToDeck）：逐目标 `AddRecallToDeck(manager, target, target.isPlayer,
//       onTop=0, priority, checkIfCaster, thisCard, block, shouldCheckIfDead=0)`；`:2181-2194`（case 301）同形但 **onTop=1**。
//       四个 case 都只读「目标表 + 目标/施放者归属 + priority/thisCard/block 动作队列参数」；同行 damage/heal/buff/handBuff/
//       manaBuff/summon/playersAffected/furtherMultiplier 一概不读（休眠残键，只入闸/日志，⛔ 不施加）。
//       前导（`:130-237`）仅 chanceOfHappening∈(0,100) 掷概率骰、multiplier 非 any 走 GetTargets(multiplier)（可能耗随机）⇒ 本原子只收必中/中性。
//   · `BattleManager__AddRecallToHand.c:24-101`：new BattleAction(0x1a=26, checkIfCasterInPlay, thisCard, block, 0)；targetCard=目标；
//       isPlayer=第 3 实参；AddAutoActionToQueue(queue, action, priority, 0)；Minion 目标入队即 SetAsUnitDestroyed（waitingToDie）。
//   · `BattleManager._ResolveRecallToHand_d__542__MoveNext.c:65-140`（动作 26 结算协程；clean `BattleManager.cs:37856+` 同构）：
//       target.IsWarlordEquivalent ⇒ LogError + FinishResolvingAction(false)（不回手）；从战场（IsInPlayOrDying）：ResetToValuesInHand(true)
//       → MinionManager.RemoveMinion（连续棋盘内侧补位）→ unitsInPlay.Remove → TransformUnitInPlayToCard → 进 **target.isPlayer 自己的手牌**
//       （`AddCardNotDrawnToHand`；满手 ⇒ 该份直接进弃牌堆，手牌不动）→ UpdateCardEffects(双手)/UpdateFigures/BroadcastCardCreated。
//       从墓地另有支（本原子不认 ta60）；从战场支 ca150 与 ca140 **逐字同路**（只用 target.isPlayer；施放者方仅用于墓地复归归属）。
//   · `BattleManager._ResolveRecallToDeck_d__543__MoveNext.c:44-140,300-365`（动作 0x33=51）：先判 WarlordEquivalent ⇒ 取消；
//       `EntityScript.HasCurrentTrait(5 ephemeral)` ⇒「Trying to recall reflectedCopy to deck!!」取消（**只对回牌库两 case**）；
//       从战场：ResetToValuesInHand(true) → RemoveMinion → TransformUnitInPlayToCard → UndissolveToDeck/MoveToDeck → state3
//       `AddCardInPlayToDeck(manager, target, battleAction.extraValue=onTop)`；之后 AddReassembleMinionsOrder / BroadcastUnitJammed /
//       BroadcastCardReturnedDeck / 双方 PlayerHand.UpdateCardEffects(false) / UpdateFigures；**无** BroadcastCardCreated。
//       另两支：从手牌（IsInHand → Reset → RemoveCardFromHand → MoveToDeck）、从墓地（Reset → isPlayer=battleAction.isPlayer → …）本原子不认。
//   · `BattleManager__AddCardInPlayToDeck.c:24-70`：按 target.isPlayer 选 mgr+0x310/0x318 牌库表；`Count>0` **无条件先**
//       `GetRandomInt(0, Count+1)`；`onTop!=0` ⇒ 插入原列表下标 0（顶）；`onTop==0` ⇒ 插入下标 = 该随机值。列表 Insert 后
//       SetAsDeck(card, idx) / 仅 idx==0 激活 ⇒ 原版下标 0=顶。⇒ **ca300 = 一次随机取位插回；ca301 = 仍吃一格随机但固定落顶**。
//
// ── 本引擎唯一原语（⛔ 不另写挪棋盘/复位/满手/洗牌状态机）────────────────────────────────────────────────────────────
//   · `RuleCore.DoReturn`（EffectResolver.cs:6720；旧正文 "return" 与 B115 ca140 / StructuredAbility_Control ca140 的共同原语）：
//       BoardSlots.RemoveAt 补位 → ResetToValuesInHand(true) → inst.ActiveEffects/ActiveEnchantments.Clear → Auras.Recompose →
//       hand: AddCardToHandWithinLimit（满手进弃牌堆） / decktop: Deck.Add / deck: Deck.Add+Shuffle →
//       Emit(Return) + RecordCardReturnedEvent + hand 支 BroadcastCardCreated 两跳 + SweepHandEffectsOnRemoval + LastCreated 记账。
//   · 🆕 会话511 唯一原语修正（DoReturn 新增可选形参 `originalRecallInsert`，缺省 false ⇒ 旧正文路逐字不变）：
//       truth 驱动的 ca300/ca301 传 true ⇒ 牌库落位改照 `AddCardInPlayToDeck`：单次 `ctx.GetRandomInt(0, Count+1)`（仅 Count>0）
//       取随机槽插回；decktop 同样先吃这一格再落顶。旧 `Deck.Add+Shuffle(整副)` 的随机消耗与落位分布都不是原版 recall 口径。
//   · 本原子在调 DoReturn 前只做原版资格闸：null / !IsAlive / WarlordEquivalent 跳过；ca300/ca301 另跳 ephemeral（`t.Has("ephemeral")`）。
//     费用/能量/抽牌节奏由外层 PlayTactic 照旧（本原子不碰）。
//   · 已知边界（与 StructuredAbility_Control.RunCtlRecall 同口径，本原子不改旧原语语义）：同步执行 DoReturn（原版经动作队列协程）；
//     DoReturn 未发 BroadcastUnitJammed / AddReassembleMinionsOrder（表现/清外来效果面）；AddAutoActionToQueue 入队即 SetAsUnitDestroyed 的中间态未建模。
//
// ── 形状闸（整卡视角；单行 truth 不符 ⇒ NotMine/Rejected 静默零计数零 Drift；运行期投影不符 ⇒ 帧 Drift+整卡 false 零执行零 RNG）──
//   truth：chosenAbility∈{140,150,300,301}；目标行 = 内置 ta30_chosen（Subject=Unit）；
//     playersAffected∈{0,10,20}（原版四 case 不读；现池休眠值仅这三档）；furtherMultiplier==0；chanceOfHappening∈{0,100}；
//     checkIfCasterInPlay==0；multiplier 严格中性（any）；summon 中性（PilotTruthSummonNeutral）；
//     休眠残键（⛔ 不施加、不写 row.Dormant）：damage=既有 AtomBuiltinDormantDamageWhy 封闭残形；heal=AtomBuiltinDormantHealWhy；
//       handBuff=AtomBuiltinDormantHandBuffWhy；manaBuff=AtomBuiltinDormantManaBuffWhy；buff=AtomRowComposerDecodeDormantBuff（bt1/bt3）；其余非零 ⇒ Rejected。
//   运行期（CardDef）投影：内置帧统一核 TriggerAbilityIndices / 36 格 criteria / abilityDamage / abilityMana(默认钩) / abilityBuffs 旁表 / abilitySummon；
//     本 handler 的 RuntimeProjectionWhy = 既有 AtomBuiltinRuntimeRowHealColumnWhy（ca140/150/300/301 非 ca20 ⇒ runtime abilityHeal(ai,li) 必须为空）。
//
// ── 计数（独立；不读写内核 heals/healActual/statHits/traitHits / lineA mana·create / _atomKit / 旧 owner）────────────────────
//   recallRows=ExecuteRow 进入次数 · recallTargets=逐个看过的目标槽 · recallHandLanded=真进手牌 · recallHandOverflow=满手⇒直进弃牌堆 ·
//   recallDeckRandom=ca300 随机槽插入张数 · recallDeckTop=ca301 落顶张数 · recallDeckRolls=回牌库时实际消耗的随机游标格数 ·
//   recallSkipped=被资格闸跳过或原语未移动的目标槽。ExecuteRow 返回 fired = 真被移出战场的目标数（含满手溢出进弃牌堆）。
// =====================================================================================================================
using System;
using System.Collections.Generic;
using System.Text;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        internal const string LineARecallKind = "LineA.Recall";
        internal const int LineARecallCaOwnerHand = 140;
        internal const int LineARecallCaCasterHand = 150;
        internal const int LineARecallCaDeck = 300;
        internal const int LineARecallCaDeckTop = 301;

        // ── 载荷（handler 私有只读视图；不写回 truth/CardDef）────────────────────────────────────────────────
        sealed class LineARecallPayload : AtomRowPayload
        {
            internal int Ca;                                      // 140/150/300/301
            internal string Dest;                                 // DoReturn 目的地键：hand / deck / decktop
            internal string Verb;                                 // 日志用原版枚举名
            internal int PlayersAffected, ChanceOfHappening;      // 原版四 case 不读 pa；chance∈{0,100}
            internal int DormantDamage, DormantHeal, DormantHandBuff, DormantManaBuff, DormantBuffType;   // 同行不读残键只读诊断（⛔ 不施加）
        }

        // ── 独立计数（本原子自有；不读写内核九计数 / 旧 lane 计数）──────────────────────────────────────────────
        static int _atomRowComposerRecallRows;
        static int _atomRowComposerRecallTargets;
        static int _atomRowComposerRecallHandLanded;
        static int _atomRowComposerRecallHandOverflow;
        static int _atomRowComposerRecallDeckRandom;
        static int _atomRowComposerRecallDeckTop;
        static int _atomRowComposerRecallDeckRolls;
        static int _atomRowComposerRecallSkipped;
        public static int StructuredAtomRowComposerRecallRowsForTest { get { return _atomRowComposerRecallRows; } }
        public static int StructuredAtomRowComposerRecallTargetsForTest { get { return _atomRowComposerRecallTargets; } }
        public static int StructuredAtomRowComposerRecallHandLandedForTest { get { return _atomRowComposerRecallHandLanded; } }
        public static int StructuredAtomRowComposerRecallHandOverflowForTest { get { return _atomRowComposerRecallHandOverflow; } }
        public static int StructuredAtomRowComposerRecallDeckRandomForTest { get { return _atomRowComposerRecallDeckRandom; } }
        public static int StructuredAtomRowComposerRecallDeckTopForTest { get { return _atomRowComposerRecallDeckTop; } }
        public static int StructuredAtomRowComposerRecallDeckRollsForTest { get { return _atomRowComposerRecallDeckRolls; } }
        public static int StructuredAtomRowComposerRecallSkippedForTest { get { return _atomRowComposerRecallSkipped; } }
        internal static void ResetLineARecallCounters()
        {
            _atomRowComposerRecallRows = 0; _atomRowComposerRecallTargets = 0; _atomRowComposerRecallHandLanded = 0; _atomRowComposerRecallHandOverflow = 0;
            _atomRowComposerRecallDeckRandom = 0; _atomRowComposerRecallDeckTop = 0; _atomRowComposerRecallDeckRolls = 0; _atomRowComposerRecallSkipped = 0;
        }
        public static void ResetStructuredAtomRowComposerRecallForTest() { ResetLineARecallCounters(); }
        static string LineARecallCountersText()
        {
            return "recallRows=" + _atomRowComposerRecallRows + " recallTargets=" + _atomRowComposerRecallTargets + " recallHandLanded=" + _atomRowComposerRecallHandLanded
                + " recallHandOverflow=" + _atomRowComposerRecallHandOverflow + " recallDeckRandom=" + _atomRowComposerRecallDeckRandom + " recallDeckTop=" + _atomRowComposerRecallDeckTop
                + " recallDeckRolls=" + _atomRowComposerRecallDeckRolls + " recallSkipped=" + _atomRowComposerRecallSkipped;
        }

        public static bool LineARecallIsChosenAbility(int ca)
        {
            return ca == LineARecallCaOwnerHand || ca == LineARecallCaCasterHand || ca == LineARecallCaDeck || ca == LineARecallCaDeckTop;
        }

        static string LineARecallDestOf(int ca)
        {
            if (ca == LineARecallCaOwnerHand || ca == LineARecallCaCasterHand) return "hand";
            if (ca == LineARecallCaDeck) return "deck";
            if (ca == LineARecallCaDeckTop) return "decktop";
            return null;
        }

        static string LineARecallVerbOf(int ca)
        {
            if (ca == LineARecallCaOwnerHand) return "recallToOwnerHand";
            if (ca == LineARecallCaCasterHand) return "recallToCasterHand";
            if (ca == LineARecallCaDeck) return "recallToDeck";
            if (ca == LineARecallCaDeckTop) return "recallToDeckToTop";
            return "?";
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  truth 封闭形解码（纯函数；只读 DTO，不写回）。只在已确认「ca 属本族 + 目标行=内置 ta30_chosen」后调用。
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        static string LineARecallDecode(CardAbilitiesTruth.LogicDto lg, LineARecallPayload p)
        {
            if (lg == null) return "logic=null";
            int ca = lg.chosenAbility;
            string dest = LineARecallDestOf(ca);
            if (dest == null) return "chosenAbility=" + ca + " 不属 recall 族 {140,150,300,301}";
            // 以下为原版四 case 不读的修饰/残键封闭闸（只入闸/投影/日志，⛔ 不施加）。
            int pa = lg.playersAffected;
            if (pa != 0 && pa != 10 && pa != 20) return "playersAffected=" + pa + "∉{0,10,20}（recall 四 case 不读 pa；同行休眠值只收现池三档）";
            if (lg.furtherMultiplier != 0) return "furtherMultiplier=" + lg.furtherMultiplier + "≠0（recall 四 case 不读 fm；未建模休眠值拒认）";
            int ch = lg.chanceOfHappening;
            if (ch != 0 && ch != 100) return "chanceOfHappening=" + ch + "（1..99 概率掷骰未映射；原版仅 0/100 必中不掷骰）";
            if (lg.checkIfCasterInPlay != 0) return "checkIfCasterInPlay=" + lg.checkIfCasterInPlay + "≠0（动作队列参数未建模）";
            if (!AtomRowComposerCriteriaStrictNeutral(lg.multiplier)) return "multiplier 非中性（原版前导 GetTargets(multiplier) 可能耗随机/动态次数，不归本原子）";
            if (!PilotTruthSummonNeutral(lg.summon)) return "同行 summon 非中性（recall 四 case 不读 summon；只收中性休眠）";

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

            p.Ca = ca; p.Dest = dest; p.Verb = LineARecallVerbOf(ca);
            p.PlayersAffected = pa; p.ChanceOfHappening = ch;
            p.DormantDamage = !PilotTruthDamageNeutral(lg.damage) ? lg.damage.minDamage : 0;
            p.DormantHeal = dh;
            p.DormantHandBuff = !AtomRowComposerHandBuffNeutral(lg.handBuff) ? 1 : 0;
            p.DormantManaBuff = !PilotTruthManaNeutral(lg.manaBuff) ? 1 : 0;
            p.DormantBuffType = dbt;
            return null;
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  线 A 原子 6 · Recall（ca140/150/300/301 · 战场单位 → 属主手牌/牌库 · 唯一原语 DoReturn）
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        internal sealed class LineARecallHandler : AtomRowHandler
        {
            internal static readonly LineARecallHandler Instance = new LineARecallHandler();
            LineARecallHandler() { }

            internal override string Kind { get { return LineARecallKind; } }

            internal override AtomRowDecodeOutcome TryDecodeRow(AtomRowDecodeContext dc, AtomRowComposerRowPlan row, out string why)
            {
                why = null;
                var lg = row != null ? row.Logic : null;
                if (lg == null || !LineARecallIsChosenAbility(lg.chosenAbility)) return AtomRowDecodeOutcome.NotMine;
                var t = dc != null ? dc.Target : null;
                bool builtinTa30 = t != null && t.Subject == AtomRowTargetSubject.Unit && string.Equals(t.Shape, AtomRowComposerShapeTa30, StringComparison.Ordinal);
                if (!builtinTa30)
                {
                    // 非点定单位域（ta20 载体自指 / ta10 筛选 / ta50 手牌 / ta60 墓地+选择窗 …）：不归本原子，交旧 owner（NotMine，不拒整卡）。
                    why = "LineA.Recall ca" + lg.chosenAbility + "（" + LineARecallVerbOf(lg.chosenAbility) + "）只收内置 ta30_chosen 单位目标行（当前 "
                        + (t != null ? t.Subject + "/" + t.Shape + "/ta" + t.Ta : "null") + "）；其它目标域交旧 owner / 留分诊";
                    return AtomRowDecodeOutcome.NotMine;
                }
                var p = new LineARecallPayload();
                string w = LineARecallDecode(lg, p);
                if (w != null) { why = "LineA.Recall " + w; return AtomRowDecodeOutcome.Rejected; }
                row.Payload = p;
                return AtomRowDecodeOutcome.Accepted;
            }

            /// <summary>行级投影（既有钩）：本原子只认 ca140/150/300/301（均非 ca20 固定治疗读点）⇒ 运行期 abilityHeal(ai,li) 必须为空（同行 truth heal 只是休眠残键）。</summary>
            internal override string RuntimeProjectionWhy(AtomRowProjectionContext pc)
            {
                return AtomBuiltinRuntimeRowHealColumnWhy(pc != null ? pc.Card : null, pc != null ? pc.Truth : null, pc != null ? pc.AbilityIndex : -1, pc != null ? pc.LogicIndex : -1);
            }

            internal override int ExecuteRow(AtomRowExecuteContext ec)
            {
                var p = ec != null && ec.Step != null ? ec.Step.Payload as LineARecallPayload : null;
                if (p == null || ec.Ctx == null || ec.Card == null) return 0;
                var ctx = ec.Ctx; int owner = ec.Owner; string by = ec.By ?? "LineA.Recall";
                _atomRowComposerRecallRows++;
                var targets = ec.Targets ?? new List<UnitState>();
                string source = string.IsNullOrEmpty(ec.SourceName) ? (ec.Card.Id ?? "LineA.Recall") : ec.SourceName;
                bool toHand = p.Dest == "hand";
                bool toDeckTop = p.Dest == "decktop";
                int moved = 0, landed = 0, overflow = 0, deckRandom = 0, deckTop = 0, rolls = 0, skipped = 0;
                for (int k = 0; k < targets.Count; k++)
                {
                    var t = targets[k];
                    _atomRowComposerRecallTargets++;
                    if (t == null || t.Card == null) { skipped++; continue; }
                    if (!t.IsAlive) { skipped++; ctx.Log(by + "：LineA.Recall ca" + p.Ca + " 目标「" + (t.Name ?? "?") + "」已不在场/已死 ⇒ 跳过（不出手牌/牌库）"); continue; }
                    // 原版 _ResolveRecallToHand:65-70 / _ResolveRecallToDeck 同判：IsWarlordEquivalent ⇒ 报错并取消这一张（不回手/不回牌库）。
                    if (t.IsWarlord || (t.Card != null && string.Equals(t.Card.Type, "hero", StringComparison.OrdinalIgnoreCase)))
                    {
                        skipped++; ctx.Log(by + "：LineA.Recall ca" + p.Ca + " 目标「" + (t.Name ?? "?") + "」是督军/英雄（原版 IsWarlordEquivalent ⇒ 取消该张）⇒ 不移动"); continue;
                    }
                    // 原版 _ResolveRecallToDeck:77-90：HasCurrentTrait(ephemeral 5) ⇒「Trying to recall reflectedCopy to deck!!」取消（只限回牌库两 case；回手不设此闸）。
                    if (!toHand && t.Has("ephemeral"))
                    {
                        skipped++; ctx.Log(by + "：LineA.Recall ca" + p.Ca + " 目标「" + (t.Name ?? "?") + "」带 ephemeral（原版 reflectedCopy 不许回牌库 ⇒ 取消该张；回手不设此闸）⇒ 不移动"); continue;
                    }
                    int recvSeat = t.OwnerSeat;
                    bool seatOk = ctx.Players != null && recvSeat >= 0 && recvSeat < ctx.Players.Length && ctx.Players[recvSeat] != null;
                    int handBefore = seatOk && ctx.Players[recvSeat].Hand != null ? ctx.Players[recvSeat].Hand.Count : 0;
                    int handLimit = ctx.Vars != null ? ctx.Vars.handLimit : 0;
                    int rngBefore = ctx.RandomNumbersIndex;
                    // 唯一原语 DoReturn：op.Dest ∈ hand/deck/decktop；SubjectTargetsAffected=30 + chosen=t ⇒ 只取这一张 t；回的是 FindUnit 得到的目标属主座位。
                    // originalRecallInsert=true ⇒ 牌库落位照原版 AddCardInPlayToDeck（ca300 单次随机槽 / ca301 吃一格随机后落顶）；回手支不受该形参影响。
                    var op = new EffectOp
                    {
                        Verb = "return", Dest = p.Dest, Source = source,
                        SubjectTargetsAffected = 30,
                        Target = new EffectTargetSpec { Raw = "(LineA.Recall ca" + p.Ca + " " + p.Verb + ")", Side = "any", Kind = "unit", Count = 1 },
                    };
                    var unresolved = new List<string>(1);
                    bool ok = DoReturn(ctx, owner, by, op, t, unresolved, true);
                    if (!ok)
                    {
                        skipped++;
                        if (unresolved.Count > 0) ReportUnresolved(ctx, by, unresolved);
                        continue;
                    }
                    int rngDelta = ctx.RandomNumbersIndex - rngBefore;
                    moved++;
                    if (toHand)
                    {
                        if (handBefore < handLimit) landed++; else overflow++;
                    }
                    else
                    {
                        if (toDeckTop) deckTop++; else deckRandom++;
                        rolls += rngDelta;
                    }
                }
                _atomRowComposerRecallHandLanded += landed; _atomRowComposerRecallHandOverflow += overflow; _atomRowComposerRecallDeckRandom += deckRandom;
                _atomRowComposerRecallDeckTop += deckTop; _atomRowComposerRecallDeckRolls += rolls; _atomRowComposerRecallSkipped += skipped;
                string destText = toHand ? "属主手牌" : (toDeckTop ? "属主牌库顶（原版 ca301：先吃一格随机再落顶）" : "属主牌库随机槽（原版 ca300：单次 GetRandomInt(0, 牌库数+1) 取位插入；空牌库不掷）");
                ctx.Log(by + "：ca" + p.Ca + " " + p.Verb + "（LineA.Recall · ta30_chosen 点定单位 → " + destText + " · pa=" + p.PlayersAffected + " 仅休眠 × fm=0 · chance=" + p.ChanceOfHappening
                    + " · 同行休眠残键 dormantDamage=" + p.DormantDamage + " dormantHeal=" + p.DormantHeal + " dormantHandBuff=" + p.DormantHandBuff + " dormantManaBuff=" + p.DormantManaBuff + " dormantBuffType=" + p.DormantBuffType + " 只入闸/投影、⛔不施加）"
                    + " ⇒ 唯一原语 DoReturn 实移 " + moved + "/" + targets.Count + " 张（回手真入手 " + landed + "、满手直进弃牌堆 " + overflow + "；回牌库·随机槽 " + deckRandom + "、落顶 " + deckTop + "、耗随机游标 " + rolls + " 格；资格闸跳过 " + skipped + "）；计数[" + LineARecallCountersText() + "]");
                return moved;
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  只读/合成 ForTest 诊断口（仅供 B545；⛔ 生产侧别调；不改变旧计数含义）
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        static string LineARecallPayloadText(LineARecallPayload p)
        {
            return "Accepted|ca=" + p.Ca + ";verb=" + p.Verb + ";dest=" + p.Dest + ";pa=" + p.PlayersAffected + ";chance=" + p.ChanceOfHappening
                + ";dormantDamage=" + p.DormantDamage + ";dormantHeal=" + p.DormantHeal + ";dormantHandBuff=" + p.DormantHandBuff + ";dormantManaBuff=" + p.DormantManaBuff + ";dormantBuffType=" + p.DormantBuffType;
        }

        /// <summary>合成/真读 truth 行只读解码（走与真实编译相同的顺序：先问内置 ta30_chosen 适配器，再问本 handler）：
        /// 返回 "NotMine"（非 recall 族 / 非纯 ta30 行；why=原因）/ "Rejected"（recall 族 ta30 行但修饰/残键越形）/ "Accepted|ca=..;dest=..;…"。零计数零状态。</summary>
        public static string StructuredAtomRowComposerRecallDecodeForTest(CardAbilitiesTruth.LogicDto lg, out string why)
        {
            why = null;
            AtomComposerEnsureKernel();
            if (lg == null) { why = "logic=null"; return "NotMine"; }
            if (!LineARecallIsChosenAbility(lg.chosenAbility)) { why = "chosenAbility=" + lg.chosenAbility + " 非 recall 族"; return "NotMine"; }
            var row = new AtomRowComposerRowPlan { AbilityIndex = 0, LogicIndex = 0, Ca = lg.chosenAbility, Logic = lg, Modifiers = AtomRowModifiers.FromLogic(lg) };
            AtomRowTargetSpec spec = null; string aw;
            if (!AtomTa30ChosenTargetAdapter.Instance.TryClassify(null, 0, 0, lg, out spec, out aw) || spec == null) { why = "内置 ta30_chosen 不认领：" + (aw ?? "非纯 ta30"); return "NotMine"; }
            var dc = new AtomRowDecodeContext { Card = null, Truth = null, Ability = null, AbilityIndex = 0, LogicIndex = 0, CardId = "B545_SYNTH", DisplayName = "B545_SYNTH", Target = spec };
            AtomRowDecodeOutcome oc = LineARecallHandler.Instance.TryDecodeRow(dc, row, out why);
            if (oc == AtomRowDecodeOutcome.NotMine) return "NotMine";
            if (oc == AtomRowDecodeOutcome.Rejected) return "Rejected";
            return LineARecallPayloadText((LineARecallPayload)row.Payload);
        }

        /// <summary>合成/真读 truth 行：指定「已被适配器解出的目标行形状」直问本 handler 三态（用于证明外来 adapter 形状 → NotMine 不抢）。零计数零状态。</summary>
        public static string StructuredAtomRowComposerRecallDecodeWithShapeForTest(CardAbilitiesTruth.LogicDto lg, string shape, out string why)
        {
            why = null;
            AtomComposerEnsureKernel();
            if (lg == null) { why = "logic=null"; return "NotMine"; }
            var row = new AtomRowComposerRowPlan { AbilityIndex = 0, LogicIndex = 0, Ca = lg.chosenAbility, Logic = lg, Modifiers = AtomRowModifiers.FromLogic(lg) };
            AtomRowTargetSpec spec = string.Equals(shape, AtomRowComposerShapeTa30, StringComparison.Ordinal)
                ? new AtomRowTargetSpec { Shape = AtomRowComposerShapeTa30, Ta = 30, Subject = AtomRowTargetSubject.Unit, Criteria = lg.targetCriteria }
                : new AtomRowTargetSpec { Shape = shape ?? "null", Ta = lg.targetCriteria != null ? lg.targetCriteria.targetsAffected : 0, Subject = AtomRowTargetSubject.Unit, Criteria = lg.targetCriteria };
            var dc = new AtomRowDecodeContext { Card = null, Truth = null, Ability = null, AbilityIndex = 0, LogicIndex = 0, CardId = "B545_SYNTH", DisplayName = "B545_SYNTH", Target = spec };
            AtomRowDecodeOutcome oc = LineARecallHandler.Instance.TryDecodeRow(dc, row, out why);
            if (oc == AtomRowDecodeOutcome.NotMine) return "NotMine";
            if (oc == AtomRowDecodeOutcome.Rejected) return "Rejected";
            return LineARecallPayloadText((LineARecallPayload)row.Payload);
        }

        static int LineARecallRunSynthetic(BattleContext ctx, int owner, CardDef caster, CardAbilitiesTruth.LogicDto lg, List<UnitState> targets, string byRoot, string castTag, out string why)
        {
            why = null;
            if (ctx == null || caster == null) { why = "ctx/caster=null"; return 0; }
            if (lg == null) { why = "logic=null"; return 0; }
            var row = new AtomRowComposerRowPlan { AbilityIndex = 0, LogicIndex = 0, Ca = lg.chosenAbility, Logic = lg, Modifiers = AtomRowModifiers.FromLogic(lg) };
            AtomRowTargetSpec spec = null; string aw;
            if (!AtomTa30ChosenTargetAdapter.Instance.TryClassify(null, 0, 0, lg, out spec, out aw) || spec == null) { why = "内置 ta30_chosen 不认领：" + (aw ?? "非纯 ta30"); return 0; }
            var dc = new AtomRowDecodeContext { Card = caster, Truth = null, Ability = null, AbilityIndex = 0, LogicIndex = 0, CardId = caster.Id ?? "B545_SYNTH", DisplayName = caster.Name ?? "B545_SYNTH", Target = spec };
            AtomRowDecodeOutcome oc = LineARecallHandler.Instance.TryDecodeRow(dc, row, out why);
            if (oc != AtomRowDecodeOutcome.Accepted) { if (oc == AtomRowDecodeOutcome.NotMine && why == null) why = "chosenAbility=" + lg.chosenAbility + " 非 recall 族"; return 0; }
            row.Handler = LineARecallHandler.Instance; row.Kind = LineARecallKind; row.Target = spec; row.TargetAdapter = AtomTa30ChosenTargetAdapter.Instance;
            var binding = new AtomRowEntryBinding { Trigger = 0, TriggerValue = 0, AbilityIndex = 0, RequiresPayment = false, PaymentAmount = 0 };
            var ec = new AtomRowExecuteContext
            {
                Ctx = ctx, Owner = owner, Card = caster, Step = row, StepIndex = 0, Targets = targets ?? new List<UnitState>(), By = byRoot, ByRoot = byRoot,
                SourceName = string.IsNullOrEmpty(caster.Name) ? (caster.Id ?? "?") : caster.Name, CastToken = castTag, Binding = binding,
            };
            return LineARecallHandler.Instance.ExecuteRow(ec);
        }

        /// <summary>合成 DTO 直调：对合成 truth 行（ca140/150/300/301 + 纯 ta30）走同一内置 ta30 分类 + 同一 handler.TryDecodeRow + 同一 ExecuteRow。
        /// caster 只作日志/来源标签；targets = PreResolve 已解出的点定单位表（通常 1 个）。不经内核 Dispatch/帧 ⇒ 只动本原子独立计数。返回 fired；NotMine/Rejected ⇒ 0 + why。</summary>
        public static int StructuredAtomRowComposerRecallExecuteSyntheticForTest(BattleContext ctx, int owner, CardDef caster, CardAbilitiesTruth.LogicDto lg, List<UnitState> targets, out string why)
        {
            AtomComposerEnsureKernel();
            return LineARecallRunSynthetic(ctx, owner, caster, lg, targets, "B545合成DTO·" + (caster != null ? (caster.Id ?? "?") : "?"), "b545:synthdto", out why);
        }

        /// <summary>真 live truth 行直调：对 (abilityIndex, logicIndex) 的真行走同一内置 ta30 分类 + 本 handler 解码 + ExecuteRow（真卡 CardDef、真实目标 UnitState）。
        /// 不经内核 Dispatch ⇒ 只动本原子独立计数。非 recall 族 / 非纯 ta30 行 ⇒ 0 + why；Rejected ⇒ 0 + why。返回 fired。</summary>
        public static int StructuredAtomRowComposerRecallExecuteTruthRowForTest(BattleContext ctx, int owner, CardDef card, int abilityIndex, int logicIndex, UnitState chosen, out string why)
        {
            why = null;
            if (ctx == null || card == null) { why = "ctx/card=null"; return 0; }
            AtomComposerEnsureKernel();
            var tc = CardAbilitiesTruth.Find(card.Id);
            var lg = tc != null && tc.abilities != null && abilityIndex >= 0 && abilityIndex < tc.abilities.Length && tc.abilities[abilityIndex] != null && tc.abilities[abilityIndex].logic != null && logicIndex >= 0 && logicIndex < tc.abilities[abilityIndex].logic.Length ? tc.abilities[abilityIndex].logic[logicIndex] : null;
            if (lg == null) { why = "truth 行不存在"; return 0; }
            if (!LineARecallIsChosenAbility(lg.chosenAbility)) { why = "chosenAbility=" + lg.chosenAbility + " 非 recall 族"; return 0; }
            var row = new AtomRowComposerRowPlan { AbilityIndex = abilityIndex, LogicIndex = logicIndex, Ca = lg.chosenAbility, Logic = lg, Modifiers = AtomRowModifiers.FromLogic(lg) };
            AtomRowTargetSpec spec = null; string aw;
            if (!AtomTa30ChosenTargetAdapter.Instance.TryClassify(tc, abilityIndex, logicIndex, lg, out spec, out aw) || spec == null) { why = "内置 ta30_chosen 不认领：" + (aw ?? "非纯 ta30"); return 0; }
            var dc = new AtomRowDecodeContext { Card = card, Truth = tc, Ability = tc.abilities[abilityIndex], AbilityIndex = abilityIndex, LogicIndex = logicIndex, CardId = tc.id ?? card.Id, DisplayName = string.IsNullOrEmpty(tc.name) ? card.Id : tc.name, Target = spec };
            AtomRowDecodeOutcome oc = LineARecallHandler.Instance.TryDecodeRow(dc, row, out why);
            if (oc != AtomRowDecodeOutcome.Accepted) { if (oc == AtomRowDecodeOutcome.NotMine && why == null) why = "chosenAbility=" + lg.chosenAbility + " 非 recall 族"; return 0; }
            row.Handler = LineARecallHandler.Instance; row.Kind = LineARecallKind; row.Target = spec; row.TargetAdapter = AtomTa30ChosenTargetAdapter.Instance;
            var targets = new List<UnitState>(1);
            if (chosen != null) targets.Add(chosen);
            var binding = new AtomRowEntryBinding { Trigger = 0, TriggerValue = 0, AbilityIndex = abilityIndex, RequiresPayment = false, PaymentAmount = 0 };
            var ec = new AtomRowExecuteContext
            {
                Ctx = ctx, Owner = owner, Card = card, Step = row, StepIndex = logicIndex, Targets = targets,
                By = "B545真实行·" + card.Id + "·row(" + abilityIndex + "," + logicIndex + ")", ByRoot = "B545真实行·" + card.Id,
                SourceName = string.IsNullOrEmpty(card.Name) ? card.Id : card.Name, CastToken = "b545:truth", Binding = binding,
            };
            return LineARecallHandler.Instance.ExecuteRow(ec);
        }

        /// <summary>只读诊断（整卡行表）：直接问内置 trigger0_tactic 帧的 TryDecodeTruth / RuntimeProjectionWhy，返回 "ok:&lt;kinds&gt;" / "decodeFail: …" / "runtimeDrift: …"。
        /// 仅用于断言/排查一张卡为什么没被 v23 认领（零计数零状态；不改任何表）。</summary>
        public static string StructuredAtomRowComposerRecallFrameDiagForTest(CardDef card)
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
    }
}
