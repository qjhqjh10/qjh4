// StructuredAbility_AtomComposer_LineC_PaidFrames.cs — 会话506 · 线 C「付费触发帧」：trigger605 UseFaith（信仰=门槛、够则生效、一分不扣）
//                                                                    ＋ trigger600 UseSpiritStone（先判余额≥1且≥triggerValue → 唯一原语扣 triggerValue → 再逐行结算）
//
// ── 原版第一权威（d:/2/tools/decomp_full/，只读；本轮只复核锚点，不改锚点表）──────────────────────────────────────────────
//   · CardAbility__CanTriggerAbility.c:86-141：trigger 必须等于 ability.trigger；600/605 先 IsRightContext(thisCard)，取 thisCard.isPlayer 侧玩家资源；
//       仅当 thisCard==actingCard 时要求 当前值 ≥1 且 ≥ ability.triggerValue(+0x20)；之后仍过 acting/target/board criteria。acting≠thisCard（强制触发）不读门槛。
//   · RawCardScript__TriggerAbility.c:42-104：trigger==600 且 thisCard==actingCard → 先 PlayerManager.UseMana(pm, triggerValue, 5=SpiritStone, 0, 0) 扣一次，
//       随后才按原版顺序逐条 AbilityLogic.PlayAbility（每条各自 GetTargets → 施效）；605 无任何扣款分支。
//   · PlayerManager__AddFaithMana.c:16-45 / GetCurrentFaith.c：信仰只增不扣。PlayerManager__UseMana.c:23-76：类型 5 = spiritStoneMana。
//   · RawCardScript__OnCardPlayedWithTarget.c:59-79：打出牌顺序 0(ThisCardPlayed) → 600 → (Tactic/Whispers) 605；CardScript__ResolveUnitSummoned.c:40-52：单位入场发 605。
//   · AbilityLogic__PlayAbility.c ca40 buffSelf：只对 thisCard（载体自己）施加 buffEffect；同行其它载荷块原版不读（休眠残键，只入闸/投影，⛔ 不施加）。
//
// ── 本文件做什么（不认卡号；一切按 truth 封闭形状通用解码；只做单位卡 paid-only 或 付费 ability + 其余 ability 归旧 owner）──────────────
//   · 两个入口帧（Order=100；ParticipatesInTacticBodyCompile=false ⇒ 不进 TryExecuteStructuredAtomTactic / 只读门 / 快照）：
//       LineCTrigger605FaithFrame      FrameKey="trigger605_faith"      TriggerKind=605 RequiresPayment=false Resource="faith"
//       LineCTrigger600SpiritStoneFrame FrameKey="trigger600_spiritstone" TriggerKind=600 RequiresPayment=true  Resource="spirit"
//     共性 TryDecodeTruth（纯 truth）：cardType==0(unit)；选出卡上全部 trigger==TriggerKind 的 ability；至少一条；
//       每条：triggerValue>0、priority==0、randomAbilityChoice==0、abilityContext==0(Play)、ability 级 acting/target/board/multiCount 闸严格缺席、
//       logic 非空且每行均被 AtomComposerDecodeRowList 解出，且每行经 LineCPaidRowOwnershipWhy 白名单：
//         首波（s506）目标适配器=ta20_ca40_self；原子=线 C 的 LineC.BuffSelfStats / LineC.BuffSelfTrait（ca40 buffSelf）；
//         第二档（s507）目标适配器=已注册干净 ta10（ta10_allfiltered_clean 无裁剪敌方全池 / ta10_enemy_random_crop 敌方随从随机裁剪）；原子=线 A 既有 LineA.FixedDamage（ca10 固定正整数 Normal → Hurt）。
//       其它 trigger 的 ability（Talent46 / trigger0 / trigger655 …）不归本帧，由各自旧 owner 处理。任一选中 ability 不认识 ⇒ 整组 NotMine（⛔ 不半执行）。
//     RuntimeProjectionWhy：运行期 CardDef 必须仍是 unit；TriggerAbilityIndices 全行与 TriggerAbilityRowsOf(TriggerKind) 与 truth 逐项相等；plan 行归属本帧。
//   · 三态执行（LineCPaidExecuteCore）：NotMine/Unsupported（形状不认/闸判不了/投影漂移）⇒ 原样回旧路（零状态、零扣费、零 RNG）；
//       Rejected（认领：同 trigger 的全部 ability 闸均明确 Reject）⇒ 零效果、零扣费、⛔ 绝不回旧文本补跑；
//       Executed（认领且至少一条 ability Pass）⇒ 逐 ability 按 truth 顺序：闸 Pass →（600：先 ResolveOne(payOnly:true) 扣 triggerValue）→ 逐行目标预解（交各行已绑定适配器：ta20 self / 共享 ResolveUnitTargets ta10；CommitRandom=true，随机裁剪只由 Resolver 掷骰）→ 逐行 handler.ExecuteRow（只调唯一原语）。
//   · 600 扣款只调既有唯一扣款原语 ResolveOne(ctx, owner, unit, "灵魂石能力", payOp, null, unpaid, payOnly:true)（内部 ps.SpiritStones -= Cost + 日志 + BroadcastUnitSpiritStone）；
//       payOp 优先取 CardDef.SpiritOps 中首条非共享、Cost==triggerValue、kind=="spirit" 的旧正文付费前缀；没有时由 truth triggerValue 合成同形 EffectOp（仅日志 Source 文案不同，见报告）。
//       ⛔ 本文件不直接写 ps.SpiritStones。强制免付档 ctx.SuppressCostDepth>0：照 R2/GSB 口径 ActingCard=null（不读门槛）仍调 ResolveOne → 免付分支（不扣石+广播），激活返回 activated=true。
//   · 605：TruthAbilityGate.Evaluate 判门槛（CurrentFaith=ps.Faith，ActingCard=unit）；Pass 只记日志不扣；多条 605 各自按同一当前信仰独立判。
//   · 表现事件：600 由既有 SpiritAbilityDeferred 在 activated 时发 UseSpiritStone(600)（scratch 目标由本帧 ResolveWithTriggerTargetSink 记入）；
//       605 由 EffectResolver.FaithAbilityDeferred 在认领后调既有 EmitFaithAbilityUseTriggers（activatedGroups=每个 Pass 的组首 op / 对齐 scratch；单组/多组 AbilityIndex 口径沿用既有发射器）。
//   · 独立计数（⛔ 不动内置 9 计数/旧 _atomKit/v21/v22）：LineCPaid{Attempts,Runs,AbilitiesPassed,AbilitiesRejected,AbilitiesUnsupported,Rows,Steps,Hits,Drift,PaidSpirit,Waived,FaithChecked,FaithRejected}。
//   · 日志前缀：原子引擎[PaidFrame605]·<CardId>·ab<i>·lg<j> / 原子引擎[PaidFrame600]·<CardId>·ab<i>·lg<j>。
// ⛔ 不做战术付费行（C1-b）、不做关键词/时点帧、不改 truth/CardDef/DTO、不另造成熟原语。
// =====================================================================================================================
using System;
using System.Collections.Generic;
using System.Text;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        // ── 三态 / 运行结果 ───────────────────────────────────────────────────────────────────────────────
        internal enum LineCPaidOutcome { NotMine = 0, Rejected = 1, Executed = 2 }

        internal sealed class LineCPaidExecutionResult
        {
            internal LineCPaidOutcome Outcome;
            internal bool Activated;
            internal int Fired;
            internal readonly List<EffectOp> ActivatedFaithGroups = new List<EffectOp>();
            internal readonly List<BattleEvent> FaithScratches = new List<BattleEvent>();
            internal readonly BattleEvent SpiritScratch = new BattleEvent();
            internal bool Claimed { get { return Outcome != LineCPaidOutcome.NotMine; } }
        }

        // ── ForTest 快照（逐 ability：TriggerValue/Resource/Rows[AbilityIndex,LogicIndex,Ca,Kind,Ta,BuffType,…]）──────────────────
        public sealed class LineCPaidAbilitySnapshot
        {
            public int AbilityIndex, TriggerValue, LogicCount;
            public int[] RowAbilityIndex, RowLogicIndex, RowCa, RowTa, RowBuffType, RowExpiry, RowTraitNumber, RowTraitValue;
            public string[] RowKind, RowTargetShape, RowTraitKey;
        }

        public sealed class LineCPaidSnapshot
        {
            public string CardId, Name, FrameKey, Resource;
            public int TriggerKind, AbilityCount, RowCount;
            public bool RequiresPayment;
            public LineCPaidAbilitySnapshot[] Abilities;
            public int[] RowAbilityIndex, RowLogicIndex, RowCa, RowTa, RowBuffType;
            public string[] RowKind;
        }

        // ── 独立计数（全部只经本文件读写；ResetLineCPaidForTest 清零）──────────────────────────────────────────
        static int _lineCPaidAttempts, _lineCPaidRuns, _lineCPaidAbilitiesPassed, _lineCPaidAbilitiesRejected, _lineCPaidAbilitiesUnsupported;
        static int _lineCPaidRows, _lineCPaidSteps, _lineCPaidHits, _lineCPaidDrift, _lineCPaidPaidSpirit, _lineCPaidWaived, _lineCPaidFaithChecked, _lineCPaidFaithRejected;
        static int _lineCPaidCastSeq;
        static readonly HashSet<string> _lineCPaidDriftNoted = new HashSet<string>(StringComparer.Ordinal);

        public static int LineCPaidAttemptsForTest { get { return _lineCPaidAttempts; } }
        public static int LineCPaidRunsForTest { get { return _lineCPaidRuns; } }
        public static int LineCPaidAbilitiesPassedForTest { get { return _lineCPaidAbilitiesPassed; } }
        public static int LineCPaidAbilitiesRejectedForTest { get { return _lineCPaidAbilitiesRejected; } }
        public static int LineCPaidAbilitiesUnsupportedForTest { get { return _lineCPaidAbilitiesUnsupported; } }
        public static int LineCPaidRowsForTest { get { return _lineCPaidRows; } }
        public static int LineCPaidStepsForTest { get { return _lineCPaidSteps; } }
        public static int LineCPaidHitsForTest { get { return _lineCPaidHits; } }
        public static int LineCPaidDriftForTest { get { return _lineCPaidDrift; } }
        public static int LineCPaidPaidSpiritForTest { get { return _lineCPaidPaidSpirit; } }
        public static int LineCPaidWaivedForTest { get { return _lineCPaidWaived; } }
        public static int LineCPaidFaithCheckedForTest { get { return _lineCPaidFaithChecked; } }
        public static int LineCPaidFaithRejectedForTest { get { return _lineCPaidFaithRejected; } }
        public static void ResetLineCPaidForTest()
        {
            _lineCPaidAttempts = 0; _lineCPaidRuns = 0; _lineCPaidAbilitiesPassed = 0; _lineCPaidAbilitiesRejected = 0; _lineCPaidAbilitiesUnsupported = 0;
            _lineCPaidRows = 0; _lineCPaidSteps = 0; _lineCPaidHits = 0; _lineCPaidDrift = 0; _lineCPaidPaidSpirit = 0; _lineCPaidWaived = 0; _lineCPaidFaithChecked = 0; _lineCPaidFaithRejected = 0;
            _lineCPaidCastSeq = 0;
            _lineCPaidDriftNoted.Clear();
        }
        internal static string LineCPaidCountersText()
        {
            return "paid attempts=" + _lineCPaidAttempts + " runs=" + _lineCPaidRuns + " passed=" + _lineCPaidAbilitiesPassed + " rejected=" + _lineCPaidAbilitiesRejected + " unsupported=" + _lineCPaidAbilitiesUnsupported
                + " rows=" + _lineCPaidRows + " steps=" + _lineCPaidSteps + " hits=" + _lineCPaidHits + " paidSpirit=" + _lineCPaidPaidSpirit + " waived=" + _lineCPaidWaived
                + " faithChecked=" + _lineCPaidFaithChecked + " faithRejected=" + _lineCPaidFaithRejected + " drift=" + _lineCPaidDrift;
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  付费单位帧基类（两个具体帧只差 FrameKey/TriggerKind/Resource）
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        internal abstract class LineCPaidUnitFrameBase : AtomRowEntryFrame
        {
            internal abstract string ResourceName { get; }          // "faith" / "spirit"
            internal override int Order { get { return 100; } }
            /// <summary>⛔ 不是战术正文帧：内核 AtomComposerDecodeAnyFrame 只服务战术正文编译/只读门/快照，跳过本帧。</summary>
            internal override bool ParticipatesInTacticBodyCompile { get { return false; } }
            internal override bool RequiresPayment { get { return TriggerKind == 600; } }
            internal override bool IsEligible(CardDef card, CardAbilitiesTruth.CardDto tc) { return card != null && tc != null && !string.IsNullOrEmpty(card.Id); }

            /// <summary>会话507 · 付费帧行白名单（TryDecodeTruth / RuntimeProjectionWhy 共用同一判定；只读、不筛目标不掷骰）。返回 null=属于本帧；非 null=让回旧路原因。
            ///   · 首波（s506）：线 C 自有 ca40 buffSelf 两原子（LineC.BuffSelfStats / LineC.BuffSelfTrait）+ ta20_ca40_self 适配器；
            ///   · 第二档（s507）：线 A 既有 ca10 固定伤害 LineA.FixedDamage + 线 B 既有 ta10_allfiltered_clean（SOR36 形）或线 C 新 ta10_enemy_random_crop（SOR12 形）。
            ///     目标筛选/裁剪/随机全在唯一共享 ResolveUnitTargets；此处只核「handler 实例 + 适配器实例 + ca + 目标规格 + truth 封闭形」（复用 handler 自己的同一份闸）。
            ///     ⛔ 其它线 A/B 原子（Stun/Draw/RemoveTrait…）、未知/未注册适配器、ca40 以外非固定伤害行一律不归本帧。</summary>
            static string LineCPaidRowOwnershipWhy(AtomRowComposerRowPlan st)
            {
                if (st == null || st.Handler == null || st.TargetAdapter == null || st.Logic == null) return "未绑定 handler/adapter/logic";
                bool stats = string.Equals(st.Kind, LineCPaidKindBuffSelfStats, StringComparison.Ordinal);
                bool trait = string.Equals(st.Kind, LineCPaidKindBuffSelfTrait, StringComparison.Ordinal);
                if (stats || trait)
                {
                    if (!(st.TargetAdapter is LineCTa20Ca40SelfAdapter)) return "目标适配器 " + (st.TargetShape ?? "?") + " 非 ta20_ca40_self（ca40 buffSelf 行）";
                    if (st.Ca != 40) return "ca40 buffSelf 行 ca=" + st.Ca + "≠40";
                    return null;
                }
                if (string.Equals(st.Kind, LineCPaidKindFixedDamage, StringComparison.Ordinal))
                {
                    if (!ReferenceEquals(st.Handler, LineAFixedDamageHandler.Instance)) return "kind=" + st.Kind + " 但 handler 实例不是 LineAFixedDamageHandler";
                    if (st.Ca != 10) return "FixedDamage 行 ca=" + st.Ca + "≠10";
                    if (!(st.Payload is LineAFixedDamagePayload)) return "FixedDamage 行载荷不是 LineAFixedDamagePayload";
                    if (st.Target == null || st.Target.Subject != AtomRowTargetSubject.Unit) return "FixedDamage 行目标不是单位行（" + (st.Target != null ? st.Target.Subject + "/" + st.TargetShape : "null") + "）";
                    string tw = LineAFixedDamageHandler.LineAFixedDamageTa10TargetWhy(st, st.Target);
                    if (tw != null) return "FixedDamage 目标不在已证 ta10 封闭形（" + tw + "）";
                    return null;
                }
                return "由非线 C 付费行原子 " + (st.Kind ?? "?") + " 解码（本帧只收 ca40 buffSelf 两原子 或 ca10 LineA.FixedDamage+干净 ta10 适配器）";
            }

            internal override bool TryDecodeTruth(CardDef card, CardAbilitiesTruth.CardDto tc, out AtomRowComposerPlan plan, out string why)
            {
                plan = null; why = null;
                if (card == null || string.IsNullOrEmpty(card.Id)) { why = "card 为空"; return false; }
                if (tc == null) { why = "truth 为空"; return false; }
                if (tc.cardType != 0) { why = "cardType=" + tc.cardType + "≠0(unit)（本帧只做单位卡；战术付费行 C1-b 不做）"; return false; }
                var abils = tc.abilities;
                if (abils == null || abils.Length == 0) { why = "truth abilities 为空"; return false; }
                var paid = new List<int>();
                for (int i = 0; i < abils.Length; i++) { var a = abils[i]; if (a != null && a.trigger == TriggerKind) paid.Add(i); }
                if (paid.Count == 0) { why = "卡上无 trigger=" + TriggerKind + " 的 ability"; return false; }
                string cid = !string.IsNullOrEmpty(tc.id) ? tc.id : (card.Id ?? "?");
                string display = string.IsNullOrEmpty(tc.name) ? cid : tc.name;
                var allSteps = new List<AtomRowComposerRowPlan>();
                int firstAi = -1, firstTv = 0;
                for (int k = 0; k < paid.Count; k++)
                {
                    int ai = paid[k]; var ab = abils[ai];
                    if (ab.trigger != TriggerKind) { why = "内部 ability 下标错位"; return false; }
                    if (ab.triggerValue <= 0) { why = "ab" + ai + " triggerValue=" + ab.triggerValue + "≤0（付费门槛只收正整数；0/负不归本帧）"; return false; }
                    if (ab.priority != 0) { why = "ab" + ai + " priority=" + ab.priority + "≠0（优先级车道不归本帧）"; return false; }
                    if (ab.abilityContext != 0) { why = "ab" + ai + " abilityContext=" + ab.abilityContext + "≠0(Play)（本帧只收单位在场上下文）"; return false; }
                    if (ab.randomAbilityChoice != 0) { why = "ab" + ai + " randomAbilityChoice=" + ab.randomAbilityChoice + "≠0（随机抽 logic 不归本帧）"; return false; }
                    // 🆕 会话511 · 闸 I：ability 级 targetCriteria 交独立闸（中性/ta0 any 恒真 Pass；ta≠0 筛选/棋盘标量污染 Unsupported）。
                    // 运行时 TruthAbilityGate.Evaluate → TargetCriteriaEval.Matches 对 ta0 早退 return true，与本闸同口径；acting/board/multiCount 仍未动。
                    var tcGate = AtomGateStackCriteria.EvaluateAbilityTargetCriteria(ab.targetCriteria);
                    if (!AtomRowComposerCriteriaStrictNeutral(ab.actingCardCriteria) || !tcGate.Passed
                        || !AtomRowComposerCriteriaStrictNeutral(ab.boardCriteria) || !AtomRowComposerCriteriaStrictNeutral(ab.multiCountCriteria))
                    { why = "ab" + ai + " ability 级 acting/target/board/multiCount criteria 闸非严格缺席（带闸付费 ability 不归本帧）" + (tcGate.Passed ? "" : "；targetCriteria 闸 I=" + tcGate.Code); return false; }
                    if (ab.logic == null || ab.logic.Length == 0) { why = "ab" + ai + " logic 为空"; return false; }
                    List<AtomRowComposerRowPlan> steps; string rw;
                    if (!AtomComposerDecodeRowList(card, tc, ai, cid, display, out steps, out rw) || steps == null)
                    { why = "ab" + ai + " 行解码失败（" + (rw ?? "?") + "）"; return false; }
                    if (steps.Count != ab.logic.Length) { why = "ab" + ai + " 解出行数=" + steps.Count + "≠truth 行数 " + ab.logic.Length; return false; }
                    for (int j = 0; j < steps.Count; j++)
                    {
                        var st = steps[j];
                        if (st == null || st.Handler == null || st.TargetAdapter == null) { why = "ab" + ai + " logic[" + j + "] 未绑定 handler/adapter"; return false; }
                        // 行白名单（首波 ca40 buffSelf 两原子 + ta20_ca40_self；🆕 会话507 第二档加 ca10 LineA.FixedDamage + 已注册干净 ta10 适配器）：其它线 handler/适配器/形状不归本帧，整帧让回旧路（⛔ 不半执行）。
                        string ownWhy = LineCPaidRowOwnershipWhy(st);
                        if (ownWhy != null) { why = "ab" + ai + " logic[" + j + "] " + ownWhy; return false; }
                        if (st.AbilityIndex != ai || st.LogicIndex != j) { why = "ab" + ai + " logic[" + j + "] 行元数据不一致"; return false; }
                        allSteps.Add(st);
                    }
                    if (firstAi < 0) { firstAi = ai; firstTv = ab.triggerValue; }
                }
                if (allSteps.Count == 0 || firstAi < 0) { why = "内部 steps 为空"; return false; }
                string cardName = string.IsNullOrEmpty(card.Name) ? (string.IsNullOrEmpty(tc.name) ? card.Id : tc.name) : card.Name;
                plan = new AtomRowComposerPlan
                {
                    CardId = card.Id, Name = cardName, Lane = AtomLaneRowComposer, FrameKey = FrameKey, Frame = this, Steps = allSteps, Truth = tc,
                    Binding = new AtomRowEntryBinding
                    {
                        Trigger = TriggerKind, TriggerValue = firstTv, AbilityIndex = firstAi, RequiresPayment = RequiresPayment, PaymentAmount = firstTv,
                        Caster = AtomRowActorSource.OwnerSeat, ThisCard = AtomRowActorSource.CarrierUnit, ActingCard = AtomRowActorSource.CarrierUnit,
                    },
                };
                return true;
            }

            internal override string RuntimeProjectionWhy(CardDef card, CardAbilitiesTruth.CardDto tc, AtomRowComposerPlan plan)
            {
                if (card == null || tc == null || plan == null || plan.Steps == null) return "内部 truth/steps 为空";
                if (tc.cardType != 0) return "truth cardType=" + tc.cardType + "≠0";
                if (!card.IsUnit || card.CardType != 0 || !string.Equals(card.Type, "unit", StringComparison.OrdinalIgnoreCase))
                    return "runtime 卡种不是单位（CardType=" + card.CardType + " Type=" + (card.Type ?? "null") + " IsUnit=" + card.IsUnit + "）";
                var abils = tc.abilities;
                if (abils == null || abils.Length == 0) return "truth abilities 为空";
                if (plan.Steps.Count == 0) return "内部 steps 为空";
                var all = card.TriggerAbilityIndices;
                if (all == null) return "runtime TriggerAbilityIndices 未知（旧表）";
                var expAll = new List<string>(8);
                for (int ai = 0; ai < abils.Length; ai++)
                {
                    var ab = abils[ai];
                    if (ab == null || ab.logic == null) return "truth abilities[" + ai + "] 结构异常";
                    for (int li = 0; li < ab.logic.Length; li++)
                    {
                        var lg = ab.logic[li];
                        if (lg == null) return "truth abilities[" + ai + "].logic[" + li + "] 为 null";
                        expAll.Add(ai + ":" + li + ":" + ab.trigger + ":" + ab.triggerValue + ":" + lg.chosenAbility + ":" + lg.playersAffected);
                    }
                }
                if (all.Length != expAll.Count) return "runtime TriggerAbilityIndices 行数=" + all.Length + "≠truth " + expAll.Count;
                for (int i = 0; i < expAll.Count; i++)
                {
                    var ar = all[i];
                    if (ar == null) return "runtime TriggerAbilityIndices[" + i + "] 为空";
                    string sig = ar.Ab + ":" + ar.Lg + ":" + ar.Trigger + ":" + ar.TriggerValue + ":" + ar.Ca + ":" + ar.Pa;
                    if (!string.Equals(sig, expAll[i], StringComparison.Ordinal)) return "runtime TriggerAbilityIndices[" + i + "]=" + sig + "≠truth " + expAll[i];
                }
                var rows = card.TriggerAbilityRowsOf(TriggerKind);
                var expRows = new List<string>(4);
                for (int ai = 0; ai < abils.Length; ai++)
                {
                    var ab = abils[ai];
                    if (ab.trigger != TriggerKind) continue;
                    for (int li = 0; li < ab.logic.Length; li++)
                    {
                        var lg = ab.logic[li];
                        expRows.Add(ai + ":" + li + ":" + ab.trigger + ":" + ab.triggerValue + ":" + lg.chosenAbility + ":" + lg.playersAffected);
                    }
                }
                if (rows == null || rows.Length != expRows.Count) return "runtime TriggerAbilityRowsOf(" + TriggerKind + ") 行数=" + (rows == null ? "null" : rows.Length.ToString()) + "≠truth " + expRows.Count;
                for (int i = 0; i < expRows.Count; i++)
                {
                    var rr = rows[i];
                    if (rr == null) return "runtime TriggerAbilityRowsOf(" + TriggerKind + ")[" + i + "] 为空";
                    string rsig = rr.Ab + ":" + rr.Lg + ":" + rr.Trigger + ":" + rr.TriggerValue + ":" + rr.Ca + ":" + rr.Pa;
                    if (!string.Equals(rsig, expRows[i], StringComparison.Ordinal)) return "runtime TriggerAbilityRowsOf(" + TriggerKind + ")[" + i + "]=" + rsig + "≠truth " + expRows[i];
                }
                for (int i = 0; i < plan.Steps.Count; i++)
                {
                    var st = plan.Steps[i];
                    if (st == null || st.Logic == null) return "内部 step[" + i + "] 为空";
                    if (st.AbilityIndex < 0 || st.AbilityIndex >= abils.Length || abils[st.AbilityIndex] == null || abils[st.AbilityIndex].trigger != TriggerKind)
                        return "step[" + i + "] ability=" + st.AbilityIndex + " 不是 truth trigger " + TriggerKind + " 的 ability";
                    string ownWhy = LineCPaidRowOwnershipWhy(st);
                    if (ownWhy != null) return "step[" + i + "] " + ownWhy;
                    if (st.Dormant == null) return "step[" + i + "] Dormant 记录缺失";
                }
                return null;
            }
        }

        internal sealed class LineCTrigger605FaithFrame : LineCPaidUnitFrameBase
        {
            internal static readonly LineCTrigger605FaithFrame Instance = new LineCTrigger605FaithFrame();
            LineCTrigger605FaithFrame() { }
            internal override string FrameKey { get { return "trigger605_faith"; } }
            internal override int TriggerKind { get { return 605; } }
            internal override string ResourceName { get { return "faith"; } }
        }

        internal sealed class LineCTrigger600SpiritStoneFrame : LineCPaidUnitFrameBase
        {
            internal static readonly LineCTrigger600SpiritStoneFrame Instance = new LineCTrigger600SpiritStoneFrame();
            LineCTrigger600SpiritStoneFrame() { }
            internal override string FrameKey { get { return "trigger600_spiritstone"; } }
            internal override int TriggerKind { get { return 600; } }
            internal override string ResourceName { get { return "spirit"; } }
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  接线辅助 / 旧 owner 优先
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        /// <summary>该 CardDef 的 truth 是否有 cardType==0 且 trigger==triggerKind 的 ability（供 ResolveSpiritAbility / ResolveFaithAbility 的早退闸放行：旧正文解析失败也要能到新帧）。只读。</summary>
        internal static bool LineCPaidTruthHasTrigger(CardDef card, int triggerKind)
        {
            if (card == null || string.IsNullOrEmpty(card.Id)) return false;
            if (triggerKind != 600 && triggerKind != 605) return false;
            var tc = CardAbilitiesTruth.Find(card.Id);
            if (tc == null || tc.cardType != 0 || tc.abilities == null) return false;
            for (int i = 0; i < tc.abilities.Length; i++) { var a = tc.abilities[i]; if (a != null && a.trigger == triggerKind) return true; }
            return false;
        }

        /// <summary>旧结构化 owner 优先（原则同 v23 的「既有 atom lane 优先」）：R2 spirit600 五行 + GSB B03-spirit600 五行仍归旧 owner（由真实入口在旧 owner 之后才问线 C）。
        /// 直接读旧 owner 自己的表（不复制卡号）；被它们认领的卡线 C 永不计数/不认领。</summary>
        internal static bool LineCPaidLegacySpiritOwnerPreempts(CardDef card)
        {
            if (card == null || string.IsNullOrEmpty(card.Id)) return false;
            for (int i = 0; i < _structuredGatedTraitR2Rows.Length; i++)
            {
                var w = _structuredGatedTraitR2Rows[i];
                if (w != null && string.Equals(w.Channel, "spirit", StringComparison.Ordinal) && string.Equals(w.CardId, card.Id, StringComparison.Ordinal)) return true;
            }
            for (int i = 0; i < _structuredGatedStatBuffRows.Length; i++)
            {
                var w = _structuredGatedStatBuffRows[i];
                if (w != null && string.Equals(w.CardId, card.Id, StringComparison.Ordinal)) return true;
            }
            return false;
        }

        /// <summary>600 付费前缀 op：优先旧正文解析出的首条非共享 spirit 前缀（Cost==triggerValue）；没有则由 truth triggerValue 合成同形 EffectOp 交给同一唯一原语。</summary>
        static EffectOp LineCPaidPickSpiritPayOp(CardDef card, int triggerValue, string cardId)
        {
            var ops = card != null ? card.SpiritOps : null;
            if (ops != null)
            {
                for (int i = 0; i < ops.Count; i++)
                {
                    var o = ops[i];
                    if (o != null && o.Cost > 0 && !o.CostShared && o.Cost == triggerValue && EffectText.CostKindOf(o.CostKind) == "spirit") return o;
                }
            }
            return new EffectOp { Verb = "gain", Source = "truth spirit ability " + (cardId ?? "?") + " (" + triggerValue + ")", Cost = triggerValue, CostKind = "spirit", CostShared = false };
        }

        /// <summary>605 表现事件用组首 op：优先旧正文 FaithOps 中同门槛的付费组首；没有则合成同形（EmitFaithAbilityUseTriggers 只读 Cost）。</summary>
        static EffectOp LineCPaidPickFaithGroupOp(CardDef card, int triggerValue, string cardId)
        {
            var ops = card != null ? card.FaithOps : null;
            if (ops != null)
            {
                for (int i = 0; i < ops.Count; i++)
                {
                    var o = ops[i];
                    if (o != null && o.Cost > 0 && !o.CostShared && o.Cost == triggerValue && EffectText.CostKindOf(o.CostKind) == "faith") return o;
                }
            }
            return new EffectOp { Verb = "gain", Source = "truth faith ability " + (cardId ?? "?") + " (" + triggerValue + ")", Cost = triggerValue, CostKind = "faith", CostShared = false };
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  唯一执行体（三态；真实触发入口与 ForTest 共用）
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        static LineCPaidExecutionResult LineCPaidExecuteCore(BattleContext ctx, int owner, UnitState unit, int triggerKind)
        {
            var res = new LineCPaidExecutionResult();
            if (triggerKind != 600 && triggerKind != 605) return res;
            var frame = triggerKind == 605 ? (LineCPaidUnitFrameBase)LineCTrigger605FaithFrame.Instance : LineCTrigger600SpiritStoneFrame.Instance;
            if (ctx == null || unit == null || unit.Card == null || owner < 0 || owner > 1) return res;
            var card = unit.Card;
            var tc = CardAbilitiesTruth.Find(card.Id);
            if (tc == null || tc.abilities == null || tc.cardType != 0) return res;
            // 非本帧卡（truth 无此 trigger）：零计数、零日志噪声、原样回旧路。
            bool hasTrigger = false;
            for (int i = 0; i < tc.abilities.Length; i++) { var a = tc.abilities[i]; if (a != null && a.trigger == triggerKind) { hasTrigger = true; break; } }
            if (!hasTrigger) return res;
            // 旧结构化 owner 优先（仅 600 有旧 spirit600 结构化 owner）：线 C 不触碰、零计数。
            if (triggerKind == 600 && LineCPaidLegacySpiritOwnerPreempts(card)) return res;

            // 付费触发入口不在 AtomEngine.TryExecuteStructuredAtomTactic 路径上 ⇒ 本帧必须自己确保内核已初始化（注册内置 + 三槽；幂等）。
            AtomComposerEnsureKernel();
            _lineCPaidAttempts++;
            string tag = "原子引擎[PaidFrame" + triggerKind + "]·" + card.Id;
            AtomRowComposerPlan plan; string why;
            if (!frame.TryDecodeTruth(card, tc, out plan, out why) || plan == null)
            {
                ctx.Log(tag + "：truth 形状不归本帧（" + (why ?? "?") + "）⇒ 不认领，交回旧路（零状态、零扣费；计数[" + LineCPaidCountersText() + "]）");
                return res;
            }
            string rwhy = frame.RuntimeProjectionWhy(card, tc, plan);
            if (rwhy != null)
            {
                _lineCPaidDrift++;
                string dk = (card.Id ?? "?") + "|" + (rwhy ?? "?");
                if (_lineCPaidDriftNoted.Add(dk))
                    UnityEngine.Debug.LogWarning("[B524AROWC] 原子引擎 线 C 付费帧 " + (card.Id ?? "?") + " 拒认（" + rwhy + "）⇒ 整帧不认领、回落旧路（⛔ 不半执行、不计 runs/steps、不掷随机、不改状态）。");
                ctx.Log(tag + "：运行期投影漂移（" + rwhy + "）⇒ 不认领，交回旧路（零状态、零扣费；计数[" + LineCPaidCountersText() + "]）");
                return res;
            }

            // 选中的 ability 下标（与 TryDecodeTruth 同一口径：全部 trigger==TriggerKind，按 truth 顺序）
            var sel = new List<int>(2);
            for (int i = 0; i < tc.abilities.Length; i++) { var a = tc.abilities[i]; if (a != null && a.trigger == triggerKind) sel.Add(i); }
            int n = sel.Count;
            if (n == 0) return res;

            // ① 先只读评估全部选中 ability 的闸（纯读、零 RNG、零状态）：任一 Unsupported ⇒ 整帧 NotMine（不半执行）。
            bool waived = ctx.SuppressCostDepth > 0;
            var verdicts = new GateVerdict[n];
            int fo, slot;
            if (!FindSlot(ctx, unit, out fo, out slot)) slot = -1;
            int faithNow = ctx.Players[owner].Faith;
            int spiritNow = ctx.Players[owner].SpiritStones;
            for (int k = 0; k < n; k++)
            {
                int ai = sel[k]; var ab = tc.abilities[ai];
                var trig = new TruthAbilityTriggerContext
                {
                    TriggerNumber = triggerKind, Keyword = triggerKind == 605 ? "faith" : "spirit", OwnerSeat = owner, Slot = slot,
                    ActingCard = waived ? null : unit, TargetCard = unit,
                    CurrentFaith = triggerKind == 605 ? (int?)faithNow : (int?)null,
                    CurrentSpiritStone = triggerKind == 600 ? (int?)spiritNow : (int?)null,
                };
                var g = TruthAbilityGate.Evaluate(ctx, unit, ab, trig);
                if (g == null || !g.Decidable)
                {
                    _lineCPaidAbilitiesUnsupported++;
                    ctx.Log(tag + "·ab" + ai + "：ability 闸判不了（" + (g != null ? g.Reason : "gate null") + "）⇒ 整帧不认领，交回旧路（零状态、零扣费；计数[" + LineCPaidCountersText() + "]）");
                    return res;
                }
                verdicts[k] = g.Verdict;
            }

            // ② 全 Reject ⇒ 认领但零效果、零扣费（⛔ 绝不回旧文本补跑）。
            bool anyPass = false;
            for (int k = 0; k < n; k++) if (verdicts[k] == GateVerdict.Pass) { anyPass = true; break; }
            if (!anyPass)
            {
                for (int k = 0; k < n; k++)
                {
                    _lineCPaidAbilitiesRejected++;
                    if (triggerKind == 605 && !waived) { _lineCPaidFaithChecked++; _lineCPaidFaithRejected++; }
                }
                res.Outcome = LineCPaidOutcome.Rejected; res.Activated = false; res.Fired = 0;
                ctx.Log(tag + "：triggerValue/当前" + (triggerKind == 605 ? "信仰 " + faithNow : "灵魂石 " + spiritNow) + " 未达门槛（" + n + " 条 ability 全 Reject）⇒ 认领但零效果、零扣费、旧路不跑（⛔ 不回旧文本补跑；计数[" + LineCPaidCountersText() + "]）");
                return res;
            }

            // ③ 逐 ability（truth 顺序）独立结算：闸 Pass →（600 先扣费）→ ta20 self 预解 → 逐行 handler.ExecuteRow。
            res.Outcome = LineCPaidOutcome.Executed;
            string castToken = "atomv23:" + plan.CardId + "#" + (++_lineCPaidCastSeq);
            string rootTag = tag;
            int totalHits = 0; bool anyRows = false;
            for (int k = 0; k < n; k++)
            {
                int ai = sel[k]; var ab = tc.abilities[ai];
                string abTag = rootTag + "·ab" + ai;
                if (verdicts[k] == GateVerdict.Reject)
                {
                    _lineCPaidAbilitiesRejected++;
                    if (triggerKind == 605 && !waived) { _lineCPaidFaithChecked++; _lineCPaidFaithRejected++; }
                    ctx.Log(abTag + "：闸 Reject（triggerValue=" + ab.triggerValue + "，当前" + (triggerKind == 605 ? "信仰 " + ctx.Players[owner].Faith : "灵魂石 " + ctx.Players[owner].SpiritStones) + "）⇒ 本条 ability 不施放、不扣费；其它通过的门各自独立结算");
                    continue;
                }
                _lineCPaidAbilitiesPassed++;
                if (triggerKind == 605 && !waived) _lineCPaidFaithChecked++;

                if (triggerKind == 600)
                {
                    // 原版 TriggerAbility：先扣一次 triggerValue 石，再逐条 PlayAbility。扣款只走既有唯一原语 ResolveOne(payOnly:true)。
                    EffectOp payOp = LineCPaidPickSpiritPayOp(card, ab.triggerValue, plan.CardId);
                    int stonesBefore = ctx.Players[owner].SpiritStones;
                    var unpaid = new List<string>();
                    bool paid = ResolveOne(ctx, owner, unit, "灵魂石能力", payOp, null, unpaid, payOnly: true);
                    int stonesAfter = ctx.Players[owner].SpiritStones;
                    if (!paid)
                    {
                        ctx.Log(abTag + "：闸 Pass 但唯一扣款原语 ResolveOne(payOnly:true) 返回 false ⇒ 本条 0 效果（⛔ 不半执行、不回旧路；计数[" + LineCPaidCountersText() + "]）");
                        continue;
                    }
                    if (waived)
                    {
                        _lineCPaidWaived++;
                        ctx.Log(abTag + "：triggerValue=" + ab.triggerValue + " 强制免付档（ctx.SuppressCostDepth>0，acting≠this）⇒ 不读门槛、不扣石（" + stonesBefore + "→" + stonesAfter + "），仍施加全部行");
                    }
                    else
                    {
                        int delta = stonesBefore - stonesAfter;
                        _lineCPaidPaidSpirit += delta;
                        ctx.Log(abTag + "：triggerValue=" + ab.triggerValue + " 灵魂石门槛通过（触发前 " + stonesBefore + " ≥ " + ab.triggerValue + "）⇒ 唯一原语 ResolveOne(payOnly:true) 已扣 " + delta + " 石（" + stonesBefore + "→" + stonesAfter + "）· 先扣费后解目标");
                    }
                    res.Activated = true;   // paid==true（含免付档）；供 SpiritAbilityDeferred 发 UseSpiritStone(600) 表现事件
                }
                else
                {
                    ctx.Log(abTag + "：triggerValue=" + ab.triggerValue + " 信仰门槛通过（当前信仰 " + ctx.Players[owner].Faith + "）⇒ 只记门槛、一分不扣，施加全部行");
                    res.Activated = true;
                }

                // 该 ability 的行（truth logic 顺序）
                var steps = new List<AtomRowComposerRowPlan>(2);
                var stepIndices = new List<int>(2);
                for (int s = 0; s < plan.Steps.Count; s++)
                {
                    var st0 = plan.Steps[s];
                    if (st0 != null && st0.AbilityIndex == ai) { steps.Add(st0); stepIndices.Add(s); }
                }
                if (steps.Count == 0) { ctx.Log(abTag + "：内部无行 ⇒ 本条不施放"); continue; }

                // 目标预解（在扣费之后；每行交编译期绑定的适配器）：ta20_ca40_self → rc.Chosen 传载体 unit，契约返回 [载体]；ta10 → 唯一共享 ResolveUnitTargets（ta10_allfiltered_clean / ta10_enemy_random_crop；筛选/裁剪/随机全在 Resolver，CommitRandom=true）。
                var resolved = new List<UnitState>[steps.Count];
                bool resolveOk = true;
                for (int q = 0; q < steps.Count; q++)
                {
                    var st = steps[q]; var adapter = st.TargetAdapter;
                    var rc = new AtomRowTargetResolveContext
                    {
                        Ctx = ctx, Owner = owner, Card = card, Plan = plan, Step = st, StepIndex = stepIndices[q],
                        Chosen = unit, Binding = plan.Binding, Role = st.Handler != null ? st.Handler.TargetRole : TargetPayloadRole.Buff,
                        CommitRandom = true, Resolved = resolved,
                    };
                    AtomRowTargetResolution tr = adapter.Resolve(rc);
                    if (tr == null || !adapter.AcceptsTargetStatus(tr.Status))
                    {
                        resolveOk = false;
                        ctx.Log(abTag + "·lg" + st.LogicIndex + "：" + (st.TargetShape ?? "?") + " 目标预解失败（状态=" + (tr == null ? "null" : tr.Status.ToString()) + "）⇒ 本条不再施放（已扣费不退、不半执行、不回旧路；计数[" + LineCPaidCountersText() + "]）");
                        break;
                    }
                    resolved[q] = tr.Targets ?? new List<UnitState>();
                }
                if (!resolveOk) continue;

                // 逐行执行（truth logic 顺序；每行只调 handler.ExecuteRow → 唯一原语）
                int abHits = 0;
                Action runRows = () =>
                {
                    for (int q = 0; q < steps.Count; q++)
                    {
                        var st = steps[q];
                        var targets = resolved[q] != null ? resolved[q] : new List<UnitState>();
                        _lineCPaidRows++; _lineCPaidSteps++;
                        string by = abTag + "·lg" + st.LogicIndex;
                        var ec = new AtomRowExecuteContext
                        {
                            Ctx = ctx, Owner = owner, Card = card, Plan = plan, Step = st, StepIndex = stepIndices[q], Targets = targets,
                            By = by, ByRoot = rootTag, SourceName = plan.Name, CastToken = castToken, Frame = frame, Binding = plan.Binding,
                        };
                        int h = st.Handler.ExecuteRow(ec);
                        abHits += h; _lineCPaidHits += h;
                    }
                };
                // 执行期 actingCard=thisCard=载体：与旧 ResolveOne 同一 save/restore 口径（NoteTriggerTargetSink 判据②据此跳过自指目标；行原子/广播也能读到正确施放者）。
                Action runRowsWithActing = () =>
                {
                    var prevActing = ctx.ActingUnit;
                    ctx.ActingUnit = unit;
                    try { runRows(); if (abHits > 0) NoteTriggerTargetSink(ctx, new List<UnitState> { unit }); }
                    finally { ctx.ActingUnit = prevActing; }
                };
                if (triggerKind == 600)
                {
                    // scratch 交给既有 SpiritAbilityDeferred → CopySinkTarget(EmitAbilityUseTrigger(..., UseSpiritStone,600))（同 R2/GSB 口径；自指目标按判据②留空）
                    ResolveWithTriggerTargetSink(ctx, res.SpiritScratch, runRowsWithActing);
                }
                else
                {
                    // 605：每个 Pass 的 ability 一份 scratch + 组首 op，交给既有 EmitFaithAbilityUseTriggers（单组/多组 AbilityIndex 口径沿用原发射器）
                    var scratch = new BattleEvent();
                    ResolveWithTriggerTargetSink(ctx, scratch, runRowsWithActing);
                    res.ActivatedFaithGroups.Add(LineCPaidPickFaithGroupOp(card, ab.triggerValue, plan.CardId));
                    res.FaithScratches.Add(scratch);
                }
                totalHits += abHits; anyRows = true;
                ctx.Log(abTag + "：ability 完成 ⇒ 行 " + steps.Count + " 步 · 命中 " + abHits + "；计数[" + LineCPaidCountersText() + "]");
            }
            res.Fired = totalHits;
            if (anyRows) _lineCPaidRuns++;
            ctx.Log(rootTag + "：" + frame.FrameKey + " 付费触发帧结算完成 ⇒ abilities=" + n + " · activated=" + res.Activated + " · fired=" + totalHits + " · 旧文本路未跑；计数[" + LineCPaidCountersText() + "]");
            return res;
        }

        // ── 真实触发入口（EffectResolver.EffectResolver.cs / GatedTrait 调用）────────────────────────────────
        /// <summary>605 信仰：在 FaithAbilityDeferred 队列入队后、旧 ResolveFaithGroupsUnderSink 之前调用。返回结果的 Claimed=false ⇒ 原样回旧路。</summary>
        internal static LineCPaidExecutionResult LineCPaidTryExecuteFaith(BattleContext ctx, int owner, UnitState unit)
        {
            return LineCPaidExecuteCore(ctx, owner, unit, 605);
        }

        /// <summary>600 灵魂石：在 ResolveSpiritGroupWithGatedTraitR2 里旧 R2→GSB 之后、旧 ResolveGroupUnderScratchSink 之前调用。
        /// 返回 true=本帧认领（Rejected 或 Executed；旧文本不跑）；false=NotMine 原样回旧路。activated=是否有 ability 真正激活（供 UseSpiritStone 事件）；scratch=目标写回事件。</summary>
        internal static bool LineCPaidTryExecuteSpirit(BattleContext ctx, int owner, UnitState unit, out bool activated, out BattleEvent scratch)
        {
            var r = LineCPaidExecuteCore(ctx, owner, unit, 600);
            activated = r.Activated;
            scratch = r.SpiritScratch ?? new BattleEvent();
            return r.Claimed;
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  ForTest（只读认领门 / 快照 / 直调同一执行体；⛔ 生产侧别调）
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        static LineCPaidUnitFrameBase LineCPaidFrameFor(int triggerKind)
        {
            if (triggerKind == 605) return LineCTrigger605FaithFrame.Instance;
            if (triggerKind == 600) return LineCTrigger600SpiritStoneFrame.Instance;
            return null;
        }

        /// <summary>只读编译（认领门/快照用）：旧 spirit600 结构化 owner 优先；truth 上 trigger 605/600 已被本帧严格解码且运行期投影吻合 ⇒ 返回 true + frame/plan。零计数。</summary>
        static bool LineCPaidTryCompileForGate(CardDef card, out LineCPaidUnitFrameBase frame, out AtomRowComposerPlan plan)
        {
            frame = null; plan = null;
            if (card == null || string.IsNullOrEmpty(card.Id)) return false;
            var tc = CardAbilitiesTruth.Find(card.Id);
            if (tc == null || tc.cardType != 0 || tc.abilities == null) return false;
            bool has605 = false, has600 = false;
            for (int i = 0; i < tc.abilities.Length; i++) { var a = tc.abilities[i]; if (a == null) continue; if (a.trigger == 605) has605 = true; else if (a.trigger == 600) has600 = true; }
            if (!has605 && !has600) return false;
            AtomComposerEnsureKernel();
            int[] kinds = has605 && has600 ? new[] { 605, 600 } : (has605 ? new[] { 605 } : new[] { 600 });
            for (int k = 0; k < kinds.Length; k++)
            {
                int kind = kinds[k];
                var f = LineCPaidFrameFor(kind);
                if (kind == 600 && LineCPaidLegacySpiritOwnerPreempts(card)) continue;
                AtomRowComposerPlan p; string why;
                if (!f.TryDecodeTruth(card, tc, out p, out why) || p == null) continue;
                if (f.RuntimeProjectionWhy(card, tc, p) != null) continue;
                frame = f; plan = p; return true;
            }
            return false;
        }

        /// <summary>ForTest 只读认领门：该 CardDef 是否由线 C 付费帧（605/600）在真实触发路径上认领（truth 严格形状 + 运行期投影；旧 R2/GSB 10 张让旧 owner）。零计数零 Drift。</summary>
        public static bool LineCPaidFrameOwnsForTest(CardDef card)
        {
            LineCPaidUnitFrameBase f; AtomRowComposerPlan p;
            return LineCPaidTryCompileForGate(card, out f, out p);
        }

        static LineCPaidSnapshot LineCPaidBuildSnapshot(AtomRowComposerPlan plan, LineCPaidUnitFrameBase frame)
        {
            var tc = plan.Truth;
            var abIdx = new List<int>();
            for (int i = 0; i < tc.abilities.Length; i++) { var a = tc.abilities[i]; if (a != null && a.trigger == frame.TriggerKind) abIdx.Add(i); }
            var snaps = new LineCPaidAbilitySnapshot[abIdx.Count];
            int total = 0;
            for (int k = 0; k < abIdx.Count; k++)
            {
                int ai = abIdx[k]; var ab = tc.abilities[ai];
                var rows = new List<AtomRowComposerRowPlan>();
                for (int s = 0; s < plan.Steps.Count; s++) if (plan.Steps[s] != null && plan.Steps[s].AbilityIndex == ai) rows.Add(plan.Steps[s]);
                int m = rows.Count; total += m;
                var sa = new LineCPaidAbilitySnapshot
                {
                    AbilityIndex = ai, TriggerValue = ab.triggerValue, LogicCount = m,
                    RowAbilityIndex = new int[m], RowLogicIndex = new int[m], RowCa = new int[m], RowTa = new int[m], RowBuffType = new int[m],
                    RowExpiry = new int[m], RowTraitNumber = new int[m], RowTraitValue = new int[m], RowKind = new string[m], RowTargetShape = new string[m], RowTraitKey = new string[m],
                };
                for (int r = 0; r < m; r++)
                {
                    var st = rows[r];
                    sa.RowAbilityIndex[r] = st.AbilityIndex; sa.RowLogicIndex[r] = st.LogicIndex; sa.RowCa[r] = st.Ca; sa.RowTa[r] = st.Target != null ? st.Target.Ta : -1;
                    sa.RowKind[r] = st.Kind; sa.RowTargetShape[r] = st.TargetShape;
                    var sp = st.Payload as LineCBuffSelfStatsPayload;
                    if (sp != null) { sa.RowBuffType[r] = 1; sa.RowExpiry[r] = sp.Expiry; }
                    var tp = st.Payload as LineCBuffSelfTraitPayload;
                    if (tp != null) { sa.RowBuffType[r] = 3; sa.RowExpiry[r] = tp.Expiry; sa.RowTraitNumber[r] = tp.TraitNumber; sa.RowTraitValue[r] = tp.TraitValue; sa.RowTraitKey[r] = tp.TraitKey; }
                }
                snaps[k] = sa;
            }
            var snap = new LineCPaidSnapshot
            {
                CardId = plan.CardId, Name = plan.Name, FrameKey = frame.FrameKey, TriggerKind = frame.TriggerKind, Resource = frame.ResourceName, RequiresPayment = frame.RequiresPayment,
                AbilityCount = snaps.Length, RowCount = total, Abilities = snaps,
                RowAbilityIndex = new int[total], RowLogicIndex = new int[total], RowCa = new int[total], RowTa = new int[total], RowBuffType = new int[total], RowKind = new string[total],
            };
            int at = 0;
            for (int k = 0; k < snaps.Length; k++)
            {
                var sa = snaps[k];
                for (int r = 0; r < sa.LogicCount; r++, at++)
                {
                    snap.RowAbilityIndex[at] = sa.RowAbilityIndex[r]; snap.RowLogicIndex[at] = sa.RowLogicIndex[r]; snap.RowCa[at] = sa.RowCa[r]; snap.RowTa[at] = sa.RowTa[r];
                    snap.RowBuffType[at] = sa.RowBuffType[r]; snap.RowKind[at] = sa.RowKind[r];
                }
            }
            return snap;
        }

        /// <summary>ForTest 只读快照：认领 ⇒ 逐 ability（TriggerValue/Resource/Rows[AbilityIndex,LogicIndex,Ca,Kind,Ta,BuffType,…]）；不认领 ⇒ null。零计数。</summary>
        public static LineCPaidSnapshot LineCPaidFrameSnapshotForTest(CardDef card)
        {
            LineCPaidUnitFrameBase f; AtomRowComposerPlan p;
            if (!LineCPaidTryCompileForGate(card, out f, out p)) return null;
            return LineCPaidBuildSnapshot(p, f);
        }

        /// <summary>ForTest：直调与真实入口完全相同的三态执行体（⚠ 不走队列/不发表演事件；仅断言用）。返回 0=NotMine / 1=Rejected（认领零效果）/ 2=Executed。</summary>
        public static int LineCPaidTryExecuteForTest(BattleContext ctx, int owner, UnitState unit, int triggerKind, out bool activated, out int fired)
        {
            activated = false; fired = 0;
            if (triggerKind != 600 && triggerKind != 605) return (int)LineCPaidOutcome.NotMine;
            var r = LineCPaidExecuteCore(ctx, owner, unit, triggerKind);
            activated = r.Activated; fired = r.Fired;
            return (int)r.Outcome;
        }
    }
}
