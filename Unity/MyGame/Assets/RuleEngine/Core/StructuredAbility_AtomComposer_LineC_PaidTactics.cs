// StructuredAbility_AtomComposer_LineC_PaidTactics.cs — 会话510 · 线 C C1-b「付费战术复合帧」：trigger0 正文 ＋ trigger605 UseFaith / trigger600 UseSpiritStone 付费 ability 的整卡结构化入口
//
// ── 原版第一权威（d:/2/tools/decomp_full/，只读；本轮实读/复核；不改锚点表）──────────────────────────────────────────────
//   · RawCardScript__OnCardPlayedWithTarget.c:43/:59-79：从手牌打出的牌 `thisCard==actingCard==cardPlayed`，`targetCard=param_5`（玩家点定目标）。
//       顺序：TriggerAbilities(0 ThisCardPlayed) → （CanUseSpiritStone 广播）→ TriggerAbilities(600) → 仅当被打出牌 cardType∈{0x14 Tactic,0x28 Whispers} → TriggerAbilities(605)。
//       因此一张战术的真值 ability 顺序是 abilities[0]=trigger0 正文，其后是同 trigger 的 600 或 605 追加 ability（truth：605 战术 14 张、600 战术 13 张，全部 0 后只跟一种付费 trigger）。
//   · CardAbility__CanTriggerAbility.c:86-141：600/605 先 IsRightContext(thisCard)（战术结算回调里视为在场/墓地 → truth abilityContext=50），
//       取 thisCard.isPlayer 侧玩家资源；**仅当 thisCard==actingCard** 时要求 当前值 ≥1 且 ≥ ability.triggerValue(+0x20)。战术正常打出恒 thisCard==actingCard ⇒ 门槛恒生效。
//       之后 acting/target/board criteria 闸仍判 —— 本帧只收这些闸严格缺席的封闭形。
//   · RawCardScript__TriggerAbility.c:42-104：trigger==600 且 thisCard==actingCard → 先 PlayerManager.UseMana(pm, triggerValue, 5=SpiritStone,0,0) 扣一次，再逐条 AbilityLogic.PlayAbility；
//       trigger==605 **没有任何扣款分支**：信仰是门槛（A1453）——够则生效、一分不扣；多条 605 各自按同一当前信仰独立判（SOR56 tv4/tv7，≥7 两条都跑）。
//   · 战术付费**没有免付/强制档**：77 号 AddTriggerSpiritStone 只对在场单位（acting≠this）；本帧遇 ctx.SuppressCostDepth>0 ⇒ NotMine 让回旧路（不吞成免付）。
//
// ── 本文件做什么（不认卡号；按 truth 封闭形状通用解码；整卡接管：正文 + 所有付费 ability；任一形状不认/运行期漂移 ⇒ 整卡 NotMine 零状态回旧文本路）──────
//   · 两个入口帧（AtomRowEntryFrame 子类；Order=100；ParticipatesInTacticBodyCompile=false ⇒ 不进内置 trigger0_tactic 的正文只读门/快照；由本文件 runner 在真实战术正文队列体里调用）：
//       LineCTrigger605TacticFrame  FrameKey="trigger605_tactic_faith"       TriggerKind=605 RequiresPayment=false Resource="faith"
//       LineCTrigger600TacticFrame  FrameKey="trigger600_tactic_spiritstone" TriggerKind=600 RequiresPayment=true  Resource="spirit"
//   · TryDecodeTruth（纯读 truth）：cardType==20(Tactic)；hasActiveAbility/hasAlternativeAbility==0；keyword==0；targeted∈{0,1}；maxTargets==0；
//       cardTraits 缺席或仅 ephemeral(5, tv0)（静态牌面特性，由战术外围处理，不入 ability 行）；
//       abilities.Length≥2；abilities[0]：trigger==0、triggerValue==0、priority==0、abilityContext==0、randomAbilityChoice==0、四组 ability 级 criteria 严格缺席、logic 非空；
//       abilities[1..]：trigger 全等于本帧 TriggerKind（600 或 605，不可混）、triggerValue>0、priority==0、abilityContext==50、randomAbilityChoice==0、四组 ability 级 criteria 严格缺席、logic 非空。
//       整卡每一条 ability 的每一行交内核 AtomComposerDecodeRowList（既有 handler/适配器三态解码），再逐行过本帧白名单 LineCPaidTacticRowOwnershipWhy：
//         · 内置 AddStats(ca30 bt1 固定增量 永久/EOT/PTS) / Heal(ca20 固定治疗) / AddTrait(ca30 bt3 已映射特性) —— 目标适配器只收 ta30_chosen 或 ta10_allfiltered_clean；
//         · 线 A LineA.FixedDamage(ca10 固定正整数 Normal vo0) —— 只收 ta30_chosen 或 ta110_adjacent_to_chosen；
//         · 线 A LineA.Draw(ca0 抽施放方 1 张) —— 只收 linea_ca0_draw_any。
//       其它 handler/适配器（Stun/Destroy/BuffMana/RemoveTrait/ta10 crop/ta120/ta90/ca40…）一律不属于本帧 ⇒ 整卡 NotMine（⛔ 不半执行）。
//       ＞ 于是：ca70 召唤/送牌、ca100 多模板、ca110 destroy、ca120/130/440、bt2 改费、bt4 摘特性、带休眠随机伤害/负属性残键、带 board/multiCount/priority 闸的付费战术全部自然拒认留旧路。
//   · RuntimeProjectionWhy（只读 CardDef/truth）：卡种/卡级旗标/cardTraits 与 truth 相等；TriggerAbilityIndices 整卡逐行＝truth；TriggerAbilityRowsOf(TriggerKind)＝truth 付费行；
//       36 格 criteria / abilityDamage / abilityHeal / abilityMana / abilitySummon 投影、handler 行级钩、abilityBuffs 旁表、acting/level criteria、unitConditions role 与内置正文帧同口径逐项核对。不符 ⇒ Drift 一次 + NotMine。
//   · 执行（LineCPaidTacticExecuteCore；三态：NotMine / Executed；认领即整卡）：
//       ① 先只读判完所有付费 ability 的闸（TruthAbilityGate.EvaluateForPlayedCard）：任一 Unsupported ⇒ 整帧 NotMine（零状态、零 RNG、零计数 runs）；全 Reject 仍认领（只跑正文）。
//       ② 正文 ability[0]：所有行先经各自适配器预解目标（Chosen=玩家点定目标；ta10 确定性池筛选、ta30 点定、ta110 锚点邻居、Draw 玩家行）→ 全 Ok/Empty 才执行；== 内置 trigger0_tactic 的「先解齐后逐行」口径。
//       ③ 付费 ability 按 truth 顺序逐条独立：Reject ⇒ 本条不施放不扣费（其它通过的门照跑）；Pass ⇒（600 先走唯一扣款原语 ResolveOne(ctx, owner, null, "灵魂石能力", payOp, null, unpaid, payOnly:true) 扣 triggerValue 石；605 只记门槛）
//          → 本 ability 的行预解 → 逐行 handler.ExecuteRow（唯一原语 Hurt/HealUnit/Scb·TsbApplyAddStats/TbApplyTrait/Draw）。付费行目标归属同原版：thisCard=打出的战术牌、targetCard=Chosen。
//       ④ 表现事件：真实入口 LineCPaidTacticTryExecuteTactic 在结算后按原版粒度发既有事件 —— 600 已激活 ⇒ EmitAbilityUseTrigger(...,UseSpiritStone,600)；605 每个 Pass ability 一组 ⇒ EmitFaithAbilityUseTriggers（单组建卡旧行为；多组按门槛配 AbilityIndex）。
//          随后 PlayTacticBodyDeferred 自己的 EmitTacticAbilityUseTriggers 因 paidFlags 全 false 不再重发（⛔ 不双发）。
//   · 独立计数（⛔ 不读写旧 9 计数中的 runs/steps/hits/declined/drift、旧 `_lineCPaid*` 单位付费计数、旧 lane 计数）：LineCPaidTactic{Attempts,Runs,Drift,BodyRows,BodyHits,PaidAbilitiesPassed,PaidAbilitiesRejected,PaidAbilitiesUnsupported,PaidRows,PaidSteps,PaidHits,PaidSpirit,FaithChecked,FaithRejected}。
//       ⚠️ 被复用的内置 handler ExecuteRow 仍按其原口径累加各自 handler 计数（heals/healActual/statHits/traitHits）——那是原子命中计数，不是本帧计数。
//   · 接线：EffectResolver.RunTacticBodyOpsWithDamageHealOwner 顶部（旧结构化战术 owner 链末端、旧 ResolveOps 之前）一行调用；未命中逐字旧路。旧 R2/R3a/T9/SAU52/GOF31/GSC45/ASH73/…/v23/D2b 优先级不变（实测 27 张付费战术当前无一被旧结构化 lane 认领）。
// ⛔ 不做：防御卡（truth cardType10 66 张中带 600/605 者 = 0，原版发出点仅 Tactic/Whispers；无实读依据 ⇒ 不收）、Whispers 未证、概率/动态/选牌、费用支付（卡费仍由 PlayTacticCore 旧路收）、非 trigger0 正文组合。
// =====================================================================================================================
using System;
using System.Collections.Generic;
using System.Text;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        internal const string LineCPaidTacticFrameKey605 = "trigger605_tactic_faith";
        internal const string LineCPaidTacticFrameKey600 = "trigger600_tactic_spiritstone";
        internal const int LineCPaidTacticPaidContext = 50;

        // ── 运行结果 ───────────────────────────────────────────────────────────────────────────────────────
        internal sealed class LineCPaidTacticResult
        {
            internal LineCPaidOutcome Outcome = LineCPaidOutcome.NotMine;
            internal int BodyFired, PaidFired, Fired;
            internal int PaidAbilitiesActivated;
            internal bool SpiritActivated;
            internal readonly List<EffectOp> ActivatedFaithGroups = new List<EffectOp>();
            internal readonly List<BattleEvent> FaithScratches = new List<BattleEvent>();
            internal readonly BattleEvent SpiritScratch = new BattleEvent();
            internal bool Claimed { get { return Outcome != LineCPaidOutcome.NotMine; } }
        }

        // ── ForTest 快照（只读）────────────────────────────────────────────────────────────────────────────
        public sealed class LineCPaidTacticRowSnapshot
        {
            public int AbilityIndex, LogicIndex, Ca, Ta, BuffType, Expiry, TraitNumber, TraitValue;
            public string Kind, TargetShape, TraitKey;
        }
        public sealed class LineCPaidTacticAbilitySnapshot
        {
            public int AbilityIndex, Trigger, TriggerValue, Context;
            public bool IsBody, IsPaid;
            public int RowCount;
            public LineCPaidTacticRowSnapshot[] Rows;
        }
        public sealed class LineCPaidTacticSnapshot
        {
            public string CardId, Name, FrameKey, Resource;
            public int TriggerKind, AbilityCount, PaidAbilityCount, RowCount;
            public bool RequiresPayment;
            public int[] PaidAbilityIndices, PaidTriggerValues;
            public LineCPaidTacticAbilitySnapshot[] Abilities;
            public LineCPaidTacticRowSnapshot[] Rows;
        }

        // ── 独立计数（只经本文件读写；ResetLineCPaidTacticsForTest 清零）─────────────────────────────────────
        static int _lineCTacAttempts, _lineCTacRuns, _lineCTacDrift, _lineCTacBodyRows, _lineCTacBodyHits, _lineCTacPaidPassed, _lineCTacPaidRejected, _lineCTacPaidUnsupported;
        static int _lineCTacPaidRows, _lineCTacPaidSteps, _lineCTacPaidHits, _lineCTacPaidSpirit, _lineCTacFaithChecked, _lineCTacFaithRejected, _lineCTacCastSeq;
        static readonly HashSet<string> _lineCTacDriftNoted = new HashSet<string>(StringComparer.Ordinal);

        public static int LineCPaidTacticAttemptsForTest { get { return _lineCTacAttempts; } }
        public static int LineCPaidTacticRunsForTest { get { return _lineCTacRuns; } }
        public static int LineCPaidTacticDriftForTest { get { return _lineCTacDrift; } }
        public static int LineCPaidTacticBodyRowsForTest { get { return _lineCTacBodyRows; } }
        public static int LineCPaidTacticBodyHitsForTest { get { return _lineCTacBodyHits; } }
        public static int LineCPaidTacticPaidAbilitiesPassedForTest { get { return _lineCTacPaidPassed; } }
        public static int LineCPaidTacticPaidAbilitiesRejectedForTest { get { return _lineCTacPaidRejected; } }
        public static int LineCPaidTacticPaidAbilitiesUnsupportedForTest { get { return _lineCTacPaidUnsupported; } }
        public static int LineCPaidTacticPaidRowsForTest { get { return _lineCTacPaidRows; } }
        public static int LineCPaidTacticPaidStepsForTest { get { return _lineCTacPaidSteps; } }
        public static int LineCPaidTacticPaidHitsForTest { get { return _lineCTacPaidHits; } }
        public static int LineCPaidTacticPaidSpiritForTest { get { return _lineCTacPaidSpirit; } }
        public static int LineCPaidTacticFaithCheckedForTest { get { return _lineCTacFaithChecked; } }
        public static int LineCPaidTacticFaithRejectedForTest { get { return _lineCTacFaithRejected; } }
        public static int LineCPaidTacticHitsForTest { get { return _lineCTacBodyHits + _lineCTacPaidHits; } }
        public static void ResetLineCPaidTacticsForTest()
        {
            _lineCTacAttempts = 0; _lineCTacRuns = 0; _lineCTacDrift = 0; _lineCTacBodyRows = 0; _lineCTacBodyHits = 0; _lineCTacPaidPassed = 0; _lineCTacPaidRejected = 0; _lineCTacPaidUnsupported = 0;
            _lineCTacPaidRows = 0; _lineCTacPaidSteps = 0; _lineCTacPaidHits = 0; _lineCTacPaidSpirit = 0; _lineCTacFaithChecked = 0; _lineCTacFaithRejected = 0; _lineCTacCastSeq = 0;
            _lineCTacDriftNoted.Clear();
        }
        internal static string LineCPaidTacticCountersText()
        {
            return "tac attempts=" + _lineCTacAttempts + " runs=" + _lineCTacRuns + " drift=" + _lineCTacDrift + " bodyRows=" + _lineCTacBodyRows + " bodyHits=" + _lineCTacBodyHits
                + " paidPassed=" + _lineCTacPaidPassed + " paidRejected=" + _lineCTacPaidRejected + " paidUnsupported=" + _lineCTacPaidUnsupported + " paidRows=" + _lineCTacPaidRows + " paidSteps=" + _lineCTacPaidSteps
                + " paidHits=" + _lineCTacPaidHits + " paidSpirit=" + _lineCTacPaidSpirit + " faithChecked=" + _lineCTacFaithChecked + " faithRejected=" + _lineCTacFaithRejected;
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  行白名单（TryDecodeTruth / RuntimeProjectionWhy 共用；只读；不筛目标不掷骰不认卡号）
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        internal static string LineCPaidTacticRowOwnershipWhy(AtomRowComposerRowPlan st)
        {
            if (st == null || st.Handler == null || st.TargetAdapter == null || st.Logic == null || st.Target == null) return "未绑定 handler/adapter/logic/target";
            if (st.Payload == null) return "行载荷缺失";
            if (st.Handler is AtomAddStatsHandler)
            {
                if (!ReferenceEquals(st.Handler, AtomAddStatsHandler.Instance)) return "AddStats handler 实例不符";
                if (!(st.Payload is AtomAddStatsPayload)) return "AddStats 载荷类型不符";
                if (st.Ca != 30) return "AddStats 行 ca=" + st.Ca + "≠30";
                if (st.Target.Subject != AtomRowTargetSubject.Unit) return "AddStats 行目标不是单位行";
                if (!ReferenceEquals(st.TargetAdapter, AtomTa30ChosenTargetAdapter.Instance) && !ReferenceEquals(st.TargetAdapter, LineBTa10AllFilteredCleanAdapter.Instance))
                    return "AddStats 行目标适配器 " + (st.TargetShape ?? "?") + " 不在封闭集 {ta30_chosen, ta10_allfiltered_clean}";
                if (!string.Equals(st.TargetShape, st.TargetAdapter.Shape, StringComparison.Ordinal)) return "AddStats 行 shape 与绑定适配器不一致";
                return null;
            }
            if (st.Handler is AtomHealHandler)
            {
                if (!ReferenceEquals(st.Handler, AtomHealHandler.Instance)) return "Heal handler 实例不符";
                if (!(st.Payload is AtomHealPayload)) return "Heal 载荷类型不符";
                if (st.Ca != 20) return "Heal 行 ca=" + st.Ca + "≠20";
                if (st.Target.Subject != AtomRowTargetSubject.Unit) return "Heal 行目标不是单位行";
                if (!ReferenceEquals(st.TargetAdapter, AtomTa30ChosenTargetAdapter.Instance) && !ReferenceEquals(st.TargetAdapter, LineBTa10AllFilteredCleanAdapter.Instance))
                    return "Heal 行目标适配器 " + (st.TargetShape ?? "?") + " 不在封闭集 {ta30_chosen, ta10_allfiltered_clean}";
                if (!string.Equals(st.TargetShape, st.TargetAdapter.Shape, StringComparison.Ordinal)) return "Heal 行 shape 与绑定适配器不一致";
                return null;
            }
            if (st.Handler is AtomAddTraitHandler)
            {
                if (!ReferenceEquals(st.Handler, AtomAddTraitHandler.Instance)) return "AddTrait handler 实例不符";
                if (!(st.Payload is AtomAddTraitPayload)) return "AddTrait 载荷类型不符";
                if (st.Ca != 30) return "AddTrait 行 ca=" + st.Ca + "≠30";
                if (st.Target.Subject != AtomRowTargetSubject.Unit) return "AddTrait 行目标不是单位行";
                if (!ReferenceEquals(st.TargetAdapter, AtomTa30ChosenTargetAdapter.Instance) && !ReferenceEquals(st.TargetAdapter, LineBTa10AllFilteredCleanAdapter.Instance))
                    return "AddTrait 行目标适配器 " + (st.TargetShape ?? "?") + " 不在封闭集 {ta30_chosen, ta10_allfiltered_clean}";
                if (!string.Equals(st.TargetShape, st.TargetAdapter.Shape, StringComparison.Ordinal)) return "AddTrait 行 shape 与绑定适配器不一致";
                return null;
            }
            if (st.Handler is LineAFixedDamageHandler)
            {
                if (!ReferenceEquals(st.Handler, LineAFixedDamageHandler.Instance)) return "FixedDamage handler 实例不符";
                if (!(st.Payload is LineAFixedDamagePayload)) return "FixedDamage 载荷类型不符";
                if (st.Ca != 10) return "FixedDamage 行 ca=" + st.Ca + "≠10";
                if (st.Target.Subject != AtomRowTargetSubject.Unit) return "FixedDamage 行目标不是单位行";
                if (!ReferenceEquals(st.TargetAdapter, AtomTa30ChosenTargetAdapter.Instance) && !ReferenceEquals(st.TargetAdapter, LineBTa110AdjacentToChosenAdapter.Instance))
                    return "FixedDamage 行目标适配器 " + (st.TargetShape ?? "?") + " 不在封闭集 {ta30_chosen, ta110_adjacent_to_chosen}";
                if (!string.Equals(st.TargetShape, st.TargetAdapter.Shape, StringComparison.Ordinal)) return "FixedDamage 行 shape 与绑定适配器不一致";
                return null;
            }
            if (st.Handler is LineADrawHandler)
            {
                if (!ReferenceEquals(st.Handler, LineADrawHandler.Instance)) return "Draw handler 实例不符";
                if (!(st.Payload is LineADrawPayload)) return "Draw 载荷类型不符";
                if (st.Ca != 0) return "Draw 行 ca=" + st.Ca + "≠0";
                if (st.Target.Subject != AtomRowTargetSubject.Player) return "Draw 行目标不是施放方玩家行";
                if (!ReferenceEquals(st.TargetAdapter, LineACa0DrawAnyAdapter.Instance)) return "Draw 行目标适配器 " + (st.TargetShape ?? "?") + " 非 linea_ca0_draw_any";
                if (!string.Equals(st.TargetShape, st.TargetAdapter.Shape, StringComparison.Ordinal)) return "Draw 行 shape 与绑定适配器不一致";
                return null;
            }
            return "行原子 " + (st.Kind ?? "?") + " 不属付费战术帧封闭集 {AddStats, Heal, AddTrait, LineA.FixedDamage, LineA.Draw}";
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  付费战术帧基类（两个具体帧只差 FrameKey/TriggerKind/ResourceName）
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        internal abstract class LineCPaidTacticFrameBase : AtomRowEntryFrame
        {
            internal abstract string ResourceName { get; }          // "faith" / "spirit"
            internal override int Order { get { return 100; } }
            /// <summary>⛔ 不是普通正文帧：不进 AtomComposerDecodeAnyFrame / 内置正文只读门 / 快照；由 LineCPaidTacticExecuteCore 在真实战术正文队列体里调用。</summary>
            internal override bool ParticipatesInTacticBodyCompile { get { return false; } }
            internal override bool RequiresPayment { get { return TriggerKind == 600; } }
            internal override bool IsEligible(CardDef card, CardAbilitiesTruth.CardDto tc) { return card != null && tc != null && !string.IsNullOrEmpty(card.Id); }

            /// <summary>truth 卡级 traits 封闭形：缺席/空，或仅 ephemeral(5) 且 _traitValue==0（Righteous Repugnance 等牌面静态特性；由战术外围处理，本帧不施加特性）。</summary>
            static string LineCPaidTacticTruthTraitsWhy(CardAbilitiesTruth.CardDto tc)
            {
                if (tc == null || tc.cardTraits == null || tc.cardTraits.Length == 0) return null;
                for (int i = 0; i < tc.cardTraits.Length; i++)
                {
                    var t = tc.cardTraits[i];
                    if (t == null) return "cardTraits[" + i + "] 为空";
                    if (!string.Equals(t.name, "ephemeral", StringComparison.OrdinalIgnoreCase) || t._trait != 5 || t._traitValue != 0)
                        return "cardTraits[" + i + "]=" + (t.name ?? "null") + "(" + t._trait + "," + t._traitValue + ") 不在封闭集 {ephemeral(5,0)}";
                }
                return null;
            }

            internal override bool TryDecodeTruth(CardDef card, CardAbilitiesTruth.CardDto tc, out AtomRowComposerPlan plan, out string why)
            {
                plan = null; why = null;
                if (card == null || string.IsNullOrEmpty(card.Id)) { why = "card 为空"; return false; }
                if (tc == null) { why = "truth 为空"; return false; }
                if (tc.cardType != 20) { why = "cardType=" + tc.cardType + "≠20(Tactic)（本帧只收战术；truth 防御卡无 600/605 实例）"; return false; }
                if (tc.hasActiveAbility != 0 || tc.hasAlternativeAbility != 0) { why = "hasActiveAbility/hasAlternativeAbility 非零"; return false; }
                if (tc.keyword != 0) { why = "keyword=" + tc.keyword + "≠0"; return false; }
                if (tc.targeted != 0 && tc.targeted != 1) { why = "targeted=" + tc.targeted + "∉{0,1}"; return false; }
                if (tc.maxTargets != 0) { why = "maxTargets=" + tc.maxTargets + "≠0（战术级选靶上限裁剪不归本帧）"; return false; }
                string tw = LineCPaidTacticTruthTraitsWhy(tc);
                if (tw != null) { why = tw; return false; }
                var abils = tc.abilities;
                if (abils == null || abils.Length < 2) { why = "整卡 abilities 不足 2 条（须 trigger0 正文 + ≥1 付费 ability）"; return false; }
                string cid = !string.IsNullOrEmpty(tc.id) ? tc.id : (card.Id ?? "?");
                string display = string.IsNullOrEmpty(tc.name) ? cid : tc.name;
                var allSteps = new List<AtomRowComposerRowPlan>();
                for (int ai = 0; ai < abils.Length; ai++)
                {
                    var ab = abils[ai];
                    if (ab == null) { why = "abilities[" + ai + "] 为空"; return false; }
                    if (ai == 0)
                    {
                        if (ab.trigger != 0 || ab.triggerValue != 0 || ab.priority != 0 || ab.abilityContext != 0 || ab.randomAbilityChoice != 0)
                        { why = "abilities[0] 非普通正文 trigger0（trigger=" + ab.trigger + " tv=" + ab.triggerValue + " priority=" + ab.priority + " ctx=" + ab.abilityContext + " random=" + ab.randomAbilityChoice + "）"; return false; }
                    }
                    else
                    {
                        if (ab.trigger != TriggerKind) { why = "abilities[" + ai + "] trigger=" + ab.trigger + "≠" + TriggerKind + "（付费战术只收 trigger0 正文 + 同一种 trigger " + TriggerKind + " 追加 ability）"; return false; }
                        if (ab.triggerValue <= 0) { why = "abilities[" + ai + "] triggerValue=" + ab.triggerValue + "≤0（只收正整数门槛）"; return false; }
                        if (ab.priority != 0) { why = "abilities[" + ai + "] priority=" + ab.priority + "≠0（优先级车道不归本帧）"; return false; }
                        if (ab.abilityContext != LineCPaidTacticPaidContext) { why = "abilities[" + ai + "] abilityContext=" + ab.abilityContext + "≠50(InPlayOrCemetery)（打出的战术付费 ability 原版上下文）"; return false; }
                        if (ab.randomAbilityChoice != 0) { why = "abilities[" + ai + "] randomAbilityChoice=" + ab.randomAbilityChoice + "≠0（随机抽 logic 不归本帧）"; return false; }
                    }
                    // 🆕 会话511 · 闸 I：只放宽**正文 ability[0]** 的 ability 级 targetCriteria（由独立闸判：中性/ta0 any 恒真 Pass，其余 Unsupported）。
                    // 付费 ability(ai>0, trigger600/605) 仍要求严格中性：运行时 TruthAbilityGate.EvaluateForPlayedCard 只收无闸付费形，两侧口径保持一致。
                    bool tcGateOk = AtomRowComposerCriteriaStrictNeutral(ab.targetCriteria);
                    if (ai == 0) tcGateOk = AtomGateStackCriteria.EvaluateAbilityTargetCriteria(ab.targetCriteria).Passed;
                    if (!AtomRowComposerCriteriaStrictNeutral(ab.actingCardCriteria) || !tcGateOk
                        || !AtomRowComposerCriteriaStrictNeutral(ab.boardCriteria) || !AtomRowComposerCriteriaStrictNeutral(ab.multiCountCriteria))
                    { why = "abilities[" + ai + "] ability 级 acting/target/board/multiCount criteria 闸非严格缺席（带闸 ability 不归本帧）"; return false; }
                    if (ab.logic == null || ab.logic.Length == 0) { why = "abilities[" + ai + "] logic 为空"; return false; }
                    List<AtomRowComposerRowPlan> steps; string rw;
                    if (!AtomComposerDecodeRowList(card, tc, ai, cid, display, out steps, out rw) || steps == null)
                    { why = "ab" + ai + " 行解码失败（" + (rw ?? "?") + "）"; return false; }
                    if (steps.Count != ab.logic.Length) { why = "ab" + ai + " 解出行数=" + steps.Count + "≠truth 行数 " + ab.logic.Length; return false; }
                    for (int j = 0; j < steps.Count; j++)
                    {
                        var st = steps[j];
                        if (st == null) { why = "ab" + ai + " logic[" + j + "] 为空"; return false; }
                        string ownWhy = LineCPaidTacticRowOwnershipWhy(st);
                        if (ownWhy != null) { why = "ab" + ai + " logic[" + j + "] " + ownWhy; return false; }
                        if (st.AbilityIndex != ai || st.LogicIndex != j) { why = "ab" + ai + " logic[" + j + "] 行元数据不一致"; return false; }
                        if (st.Dormant == null) { why = "ab" + ai + " logic[" + j + "] Dormant 记录缺失"; return false; }
                        allSteps.Add(st);
                    }
                }
                if (allSteps.Count == 0) { why = "内部 steps 为空"; return false; }
                int firstTv = abils[1].triggerValue;
                string cardName = string.IsNullOrEmpty(card.Name) ? (string.IsNullOrEmpty(tc.name) ? card.Id : tc.name) : card.Name;
                plan = new AtomRowComposerPlan
                {
                    CardId = card.Id, Name = cardName, Lane = AtomLaneRowComposer, FrameKey = FrameKey, Frame = this, Steps = allSteps, Truth = tc,
                    Binding = new AtomRowEntryBinding
                    {
                        Trigger = TriggerKind, TriggerValue = firstTv, AbilityIndex = 1, RequiresPayment = RequiresPayment, PaymentAmount = firstTv,
                        Caster = AtomRowActorSource.OwnerSeat, ThisCard = AtomRowActorSource.None, ActingCard = AtomRowActorSource.None,
                    },
                };
                return true;
            }

            /// <summary>运行期 unitConditions 的只读 AI 评分元数据（本帧口径；不改内置帧 predicate）：除内置已放行的 ab=-3 role="targetscore"（cardTargetScoringCriteria[]）外，
            /// 多 ability 战术的运行期投影还会落 ab=-3 role="nontarget"（= cards_engine `unitConditions` 里卡级 `nonTargetScoringCriteria[]` 的 AI 评分条件，CardDef.cs 头注「十个位置」表；引擎规则结算不消费它）。
            /// truth 的 attackScoringCriteria/nonTargetScoringCriteria 是 AI 评分、不入规则；这里只允许这一种额外只读元数据，其它 role（acting/count/multi/mult/avail/choice/cardtarget）与任何 ability 级条件行一律仍算漂移。</summary>
            static bool LineCPaidTacticIsScoringMetadata(CardDef.ConditionSpec c)
            {
                if (c == null) return false;
                if (AtomRowComposerIsScoringMetadata(c)) return true;
                return c.Ability == -3 && string.Equals(c.Role, "nontarget", StringComparison.Ordinal);
            }

            /// <summary>整卡运行期投影（只读）。与内置正文帧同口径：卡级 / TriggerAbilityIndices / RowsOf(T) / 36 格+载荷列逐行 / handler 钩 / abilityBuffs / summon / 条件投影。</summary>
            internal override string RuntimeProjectionWhy(CardDef card, CardAbilitiesTruth.CardDto tc, AtomRowComposerPlan plan)
            {
                if (card == null || tc == null || plan == null || plan.Steps == null) return "内部 truth/steps 为空";
                var abils = tc.abilities;
                if (abils == null || abils.Length < 2) return "truth abilities 不足 2 条";
                if (tc.cardType != 20) return "truth cardType=" + tc.cardType + "≠20";
                if (abils[0] == null || abils[0].logic == null) return "truth abilities[0] 结构异常";
                if (plan.Steps.Count == 0) return "内部 steps 为空";
                // ① 卡级
                if (card.CardType != 20 || card.IsUnit) return "runtime 卡种 cardType=" + card.CardType + " isUnit=" + card.IsUnit + " 与 truth 20/tactic 不一致";
                if (card.Targeted != tc.targeted) return "runtime Targeted=" + card.Targeted + "≠truth " + tc.targeted;
                string tw = LineCPaidTacticTruthTraitsWhy(tc);
                if (tw != null) return "truth " + tw;
                if (!card.CardTraitsKnown || card.CardTraits == null) return "runtime cardTraits 未知";
                int expTraitCount = tc.cardTraits != null ? tc.cardTraits.Length : 0;
                if (card.CardTraits.Count != expTraitCount) return "runtime cardTraits 条数=" + card.CardTraits.Count + "≠truth " + expTraitCount;
                for (int i = 0; i < expTraitCount; i++)
                {
                    var tt = tc.cardTraits[i]; var rt = card.CardTraits[i];
                    if (rt == null) return "runtime cardTraits[" + i + "] 为空";
                    if (!string.Equals(tt.name ?? "", rt.Name ?? "", StringComparison.OrdinalIgnoreCase)) return "runtime cardTraits[" + i + "] name=" + (rt.Name ?? "null") + "≠truth " + (tt.name ?? "null");
                    if (rt.Value != tt._traitValue) return "runtime cardTraits[" + i + "] value=" + rt.Value + "≠truth " + tt._traitValue;
                }
                // ② TriggerAbilityIndices 整卡逐行 = truth 全部 (Ab:Lg:Trigger:TriggerValue:Ca:Pa)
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
                // ③ TriggerAbilityRowsOf(TriggerKind) = truth 付费行；RowsOf(0) = truth 正文行
                if (!LineCPaidTacticRowsOfTriggerWhy(card, tc, TriggerKind)) return "runtime TriggerAbilityRowsOf(" + TriggerKind + ") 与 truth 付费行不一致";
                if (!LineCPaidTacticRowsOfTriggerWhy(card, tc, 0)) return "runtime TriggerAbilityRowsOf(0) 与 truth 正文行不一致";
                // ④ 逐行投影
                if (!card.AbilityTargetCriteriaVersioned) return "runtime abilityTargetCriteria 未知（旧表）";
                if (!card.HasAbilityDamage || !card.HasAbilityHeal || !card.HasAbilityManaBuff || !card.HasAbilitySummon) return "runtime 载荷列未知（旧表）";
                var steps = plan.Steps;
                for (int ai = 0; ai <= abils.Length; ai++)
                {
                    for (int li = 0; li < 8; li++)
                    {
                        bool truthHas = ai < abils.Length && abils[ai] != null && abils[ai].logic != null && li < abils[ai].logic.Length && abils[ai].logic[li] != null;
                        var cs = card.AbilityTargetCriteriaAt(ai, li);
                        if (!truthHas)
                        {
                            if (cs != null) return "runtime 多出 abilityTargetCriteria(" + ai + "," + li + ")（truth 无此行）";
                            var rd0 = card.AbilityDamageAt(ai, li);
                            if (rd0 != null) return "runtime 多出 abilityDamage(" + ai + "," + li + ")（truth 无此行）";
                            var rh0 = card.AbilityHealAt(ai, li);
                            if (rh0 != null) return "runtime abilityHeal(" + ai + "," + li + ") 非空（truth 该行非 ca20 固定治疗读点）";
                            if (card.AbilityManaBuffAt(ai, li) != null) return "runtime abilityMana(" + ai + "," + li + ") 非空（truth 无能量载荷）";
                            continue;
                        }
                        string cw = AtomCodex145RuntimeCriteriaWhy(cs, abils[ai].logic[li].targetCriteria, ai, li);
                        if (cw != null) return cw;
                        var rd = card.AbilityDamageAt(ai, li);
                        var lgD = abils[ai].logic[li];
                        var d = lgD.damage;
                        int emin = d != null ? d.minDamage : 0, emax = d != null ? d.maxDamage : 0, etype = d != null ? d.damageType : 0, evo = d != null ? d.valueOptions : 0;
                        if (rd == null || rd.Ab != ai || rd.Lg != li || rd.Min != emin || rd.Max != emax || rd.Type != etype || rd.ValueOptions != evo)
                            return "runtime abilityDamage(" + ai + "," + li + ") 与 truth 投影不一致";
                        var st = AtomBuiltinFrameFindStep(steps, ai, li);
                        if (st == null || st.Handler == null) return "runtime 行(" + ai + "," + li + ") 无已绑定原子 handler";
                        var pc = new AtomRowProjectionContext { Card = card, Truth = tc, Plan = plan, Step = st, AbilityIndex = ai, LogicIndex = li };
                        string hp = st.Handler.RuntimeProjectionWhy(pc);
                        if (hp != null) return hp;
                        if (st.TargetAdapter != null) { string ap = st.TargetAdapter.RuntimeProjectionWhy(pc); if (ap != null) return ap; }
                        string mp = st.Handler.RuntimeManaProjectionWhy(pc);
                        if (mp != null) return mp;
                    }
                }
                // ⑤ abilityBuffs 旁表（handler 整卡钩；内置 AddStats 兼管）
                string bw = AtomComposerRunCardProjectionHooks(card, tc, plan);
                if (bw != null) return bw;
                // ⑥ 逐行 summon 投影
                for (int ai = 0; ai < abils.Length; ai++)
                {
                    var ab2 = abils[ai];
                    for (int li = 0; li < ab2.logic.Length; li++)
                    {
                        string sw = AtomSingleAddTraitRuntimeSummonWhy(card.AbilitySummonAt(ai, li), ab2.logic[li].summon, ai, li);
                        if (sw != null) return "付费战术帧 " + sw;
                    }
                }
                // ⑦ 闸列 / unitConditions 投影
                if (!card.AbilityActingCriteriaVersioned || card.AbilityActingCriteriaRowCount != 0 || card.AbilityActingCriteriaAt(0) != null) return "runtime abilityActingCriteria 非空/未知";
                if (!card.AbilityLevelCriteriaVersioned || card.AbilityLevelCriteriaRowCount != 0 || card.AbilityLevelCriteriaAt(0) != null) return "runtime abilityLevelCriteria 非空/未知";
                if (!card.ConditionsVersioned || card.Conditions == null) return "runtime unitConditions 未知/空引用";
                var targetCondRows = new List<CardDef.ConditionSpec>();
                for (int i = 0; i < card.Conditions.Count; i++)
                {
                    var cnd = card.Conditions[i];
                    if (cnd == null) return "runtime unitConditions[" + i + "] 为空";
                    if (LineCPaidTacticIsScoringMetadata(cnd)) continue;
                    if (string.Equals(cnd.Role, "target", StringComparison.Ordinal)) { targetCondRows.Add(cnd); continue; }
                    return "runtime unitConditions[" + i + "] 非评分元数据行（ability=" + cnd.Ability + " logic=" + cnd.Logic + " role=" + (cnd.Role ?? "null") + " cond=" + cnd.Condition + "）⇒ 疑执行闸漂移";
                }
                string tcw = AtomRowComposerRuntimeTargetConditionsWhy(tc, targetCondRows);
                if (tcw != null) return tcw;
                return null;
            }

            static bool LineCPaidTacticRowsOfTriggerWhy(CardDef card, CardAbilitiesTruth.CardDto tc, int trigger)
            {
                var rows = card.TriggerAbilityRowsOf(trigger);
                var exp = new List<string>(4);
                var abils = tc.abilities;
                for (int ai = 0; ai < abils.Length; ai++)
                {
                    var ab = abils[ai];
                    if (ab == null || ab.logic == null || ab.trigger != trigger) continue;
                    for (int li = 0; li < ab.logic.Length; li++)
                    {
                        var lg = ab.logic[li];
                        exp.Add(ai + ":" + li + ":" + ab.trigger + ":" + ab.triggerValue + ":" + lg.chosenAbility + ":" + lg.playersAffected);
                    }
                }
                if (rows == null || rows.Length != exp.Count) return false;
                for (int i = 0; i < exp.Count; i++)
                {
                    var rr = rows[i];
                    if (rr == null) return false;
                    string rsig = rr.Ab + ":" + rr.Lg + ":" + rr.Trigger + ":" + rr.TriggerValue + ":" + rr.Ca + ":" + rr.Pa;
                    if (!string.Equals(rsig, exp[i], StringComparison.Ordinal)) return false;
                }
                return true;
            }
        }

        internal sealed class LineCTrigger605TacticFrame : LineCPaidTacticFrameBase
        {
            internal static readonly LineCTrigger605TacticFrame Instance = new LineCTrigger605TacticFrame();
            LineCTrigger605TacticFrame() { }
            internal override string FrameKey { get { return LineCPaidTacticFrameKey605; } }
            internal override int TriggerKind { get { return 605; } }
            internal override string ResourceName { get { return "faith"; } }
        }

        internal sealed class LineCTrigger600TacticFrame : LineCPaidTacticFrameBase
        {
            internal static readonly LineCTrigger600TacticFrame Instance = new LineCTrigger600TacticFrame();
            LineCTrigger600TacticFrame() { }
            internal override string FrameKey { get { return LineCPaidTacticFrameKey600; } }
            internal override int TriggerKind { get { return 600; } }
            internal override string ResourceName { get { return "spirit"; } }
        }

        static LineCPaidTacticFrameBase LineCPaidTacticFrameFor(int triggerKind)
        {
            if (triggerKind == 605) return LineCTrigger605TacticFrame.Instance;
            if (triggerKind == 600) return LineCTrigger600TacticFrame.Instance;
            return null;
        }

        /// <summary>truth 是否战术卡且带 ≥1 条 trigger600/605 ability（只读快速门；不看形状）。</summary>
        static bool LineCPaidTacticTruthPaidTrigger(CardAbilitiesTruth.CardDto tc, out int triggerKind)
        {
            triggerKind = -1;
            if (tc == null || tc.cardType != 20 || tc.abilities == null) return false;
            for (int i = 0; i < tc.abilities.Length; i++)
            {
                var a = tc.abilities[i];
                if (a != null && (a.trigger == 600 || a.trigger == 605)) { triggerKind = a.trigger; return true; }
            }
            return false;
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  行预解 / 行执行辅助
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        static bool LineCPaidTacticPreResolveAbility(BattleContext ctx, int owner, CardDef card, UnitState chosen, AtomRowComposerPlan plan, LineCPaidTacticFrameBase frame,
                                                     int abilityIndex, string abTag, bool logFailure, out List<AtomRowComposerRowPlan> steps, out List<int> stepIndices, out List<UnitState>[] resolved)
        {
            steps = new List<AtomRowComposerRowPlan>(2); stepIndices = new List<int>(2);
            for (int s = 0; s < plan.Steps.Count; s++) { var st0 = plan.Steps[s]; if (st0 != null && st0.AbilityIndex == abilityIndex) { steps.Add(st0); stepIndices.Add(s); } }
            int n = steps.Count;
            resolved = new List<UnitState>[n];
            if (n == 0) { if (logFailure) ctx.Log(abTag + "：内部无行 ⇒ 本条不施放"); return false; }
            for (int q = 0; q < n; q++)
            {
                var st = steps[q]; var adapter = st.TargetAdapter;
                var rc = new AtomRowTargetResolveContext
                {
                    Ctx = ctx, Owner = owner, Card = card, Plan = plan, Step = st, StepIndex = stepIndices[q],
                    Chosen = chosen, Binding = plan.Binding, Role = st.Handler != null ? st.Handler.TargetRole : TargetPayloadRole.Buff,
                    CommitRandom = true, Resolved = resolved,
                };
                AtomRowTargetResolution tr = adapter.Resolve(rc);
                if (tr == null || !adapter.AcceptsTargetStatus(tr.Status))
                {
                    if (logFailure) ctx.Log(abTag + "·lg" + st.LogicIndex + "：" + (st.TargetShape ?? "?") + " 目标预解失败（状态=" + (tr == null ? "null" : tr.Status.ToString()) + "）⇒ 本条不再施放");
                    return false;
                }
                resolved[q] = tr.Targets ?? new List<UnitState>();
            }
            return true;
        }

        static int LineCPaidTacticRunRows(BattleContext ctx, int owner, CardDef card, AtomRowComposerPlan plan, LineCPaidTacticFrameBase frame, List<AtomRowComposerRowPlan> steps, List<int> stepIndices,
                                          List<UnitState>[] resolved, string abTag, string rootTag, string castToken, bool paid)
        {
            int hits = 0;
            for (int q = 0; q < steps.Count; q++)
            {
                var st = steps[q];
                var targets = resolved[q] != null ? resolved[q] : new List<UnitState>();
                string by = abTag + "·lg" + st.LogicIndex;
                var ec = new AtomRowExecuteContext
                {
                    Ctx = ctx, Owner = owner, Card = card, Plan = plan, Step = st, StepIndex = stepIndices[q], Targets = targets,
                    By = by, ByRoot = rootTag, SourceName = plan.Name, CastToken = castToken, Frame = frame, Binding = plan.Binding,
                };
                int h = st.Handler.ExecuteRow(ec);
                hits += h;
                if (paid) { _lineCTacPaidRows++; _lineCTacPaidSteps++; _lineCTacPaidHits += h; }
                else { _lineCTacBodyRows++; _lineCTacBodyHits += h; }
            }
            return hits;
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  唯一执行体（整卡：正文 + 付费；真实入口与 ForTest 共用）
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        static LineCPaidTacticResult LineCPaidTacticExecuteCore(BattleContext ctx, int owner, CardDef card, UnitState chosen)
        {
            var res = new LineCPaidTacticResult();
            if (ctx == null || card == null || owner < 0 || owner > 1) return res;
            var tc = CardAbilitiesTruth.Find(card.Id);
            int triggerKind;
            if (!LineCPaidTacticTruthPaidTrigger(tc, out triggerKind)) return res;   // 非付费战术：零计数零日志噪声，原样旧路
            if (chosen != null && chosen.Has(KeywordTable.Synapse))
            {
                ctx.Log("原子引擎[PaidTactic" + triggerKind + "]·" + card.Id + "：chosen 带突触（Synapse）⇒ 整卡让回旧复读路（零计数、零状态）");
                return res;
            }
            var frame = LineCPaidTacticFrameFor(triggerKind);
            if (frame == null) return res;
            AtomComposerEnsureKernel();
            _lineCTacAttempts++;
            string tag = "原子引擎[PaidTactic" + triggerKind + "]·" + card.Id;
            AtomRowComposerPlan plan; string why;
            if (!frame.TryDecodeTruth(card, tc, out plan, out why) || plan == null)
            {
                ctx.Log(tag + "：truth 形状不归付费战术帧（" + (why ?? "?") + "）⇒ 整卡不认领，交回旧路（零状态、零扣费；计数[" + LineCPaidTacticCountersText() + "]）");
                return res;
            }
            string rwhy = frame.RuntimeProjectionWhy(card, tc, plan);
            if (rwhy != null)
            {
                _lineCTacDrift++;
                string dk = (card.Id ?? "?") + "|" + (rwhy ?? "?");
                if (_lineCTacDriftNoted.Add(dk))
                    UnityEngine.Debug.LogWarning("[B535PTAC] 原子引擎 线 C 付费战术帧 " + (card.Id ?? "?") + " 拒认（" + rwhy + "）⇒ 整卡不认领、回落旧路（⛔ 不半执行、不计 runs/steps、不掷随机、不改状态）。");
                ctx.Log(tag + "：运行期投影漂移（" + rwhy + "）⇒ 整卡不认领，交回旧路（零状态、零扣费；计数[" + LineCPaidTacticCountersText() + "]）");
                return res;
            }
            if (ctx.SuppressCostDepth > 0)
            {
                ctx.Log(tag + "：ctx.SuppressCostDepth=" + ctx.SuppressCostDepth + ">0（单位强制免付档）—— 战术付费无免付/强制口径（原版 OnCardPlayedWithTarget 恒 thisCard==actingCard）⇒ 整卡不认领，交回旧路（零状态；计数[" + LineCPaidTacticCountersText() + "]）");
                return res;
            }

            var abils = tc.abilities;
            // 付费 ability 下标（truth 升序；TryDecodeTruth 已保证 = 1..n-1 且 trigger 全等）
            var paidIdx = new List<int>(2);
            for (int i = 1; i < abils.Length; i++) if (abils[i] != null && abils[i].trigger == triggerKind) paidIdx.Add(i);
            int n = paidIdx.Count;
            if (n == 0) return res;

            // ① 只读判完全部付费门（零 RNG、零状态）：任一 Unsupported ⇒ 整帧 NotMine（正文也不跑，交旧路）。
            var verdicts = new GateVerdict[n];
            int faithNow = ctx.Players[owner].Faith, spiritNow = ctx.Players[owner].SpiritStones;
            for (int k = 0; k < n; k++)
            {
                int ai = paidIdx[k]; var ab = abils[ai];
                var trig = new TruthAbilityTriggerContext
                {
                    TriggerNumber = triggerKind, Keyword = triggerKind == 605 ? "faith" : "spirit", OwnerSeat = owner, Slot = -1,
                    ActingCard = null, TargetCard = chosen,
                    CurrentFaith = triggerKind == 605 ? (int?)faithNow : (int?)null,
                    CurrentSpiritStone = triggerKind == 600 ? (int?)spiritNow : (int?)null,
                };
                var g = TruthAbilityGate.EvaluateForPlayedCard(ctx, trig, ab);
                if (g == null || !g.Decidable)
                {
                    _lineCTacPaidUnsupported++;
                    ctx.Log(tag + "·ab" + ai + "：付费门判不了（" + (g != null ? g.Reason : "gate null") + "）⇒ 整卡不认领，交回旧路（零状态、零扣费；计数[" + LineCPaidTacticCountersText() + "]）");
                    return res;
                }
                verdicts[k] = g.Verdict;
            }

            // ② 正文 ability[0] 目标预解（在执行任何状态之前；失败 ⇒ 整卡 NotMine 零状态回旧路）。
            string rootTag = tag;
            string castToken = "atomv23:" + plan.CardId + "#" + (++_lineCTacCastSeq);
            List<AtomRowComposerRowPlan> bSteps; List<int> bIdx; List<UnitState>[] bResolved;
            string bodyTag = rootTag + "·ab0";
            if (!LineCPaidTacticPreResolveAbility(ctx, owner, card, chosen, plan, frame, 0, bodyTag, true, out bSteps, out bIdx, out bResolved))
            {
                ctx.Log(tag + "：正文 ability[0] 目标预解未接受 ⇒ 整卡不认领，交回旧路（零状态、零扣费；计数[" + LineCPaidTacticCountersText() + "]）");
                return res;
            }

            // ③ 认领：正文先结算（原版 TriggerAbilities(0) 最先）。
            res.Outcome = LineCPaidOutcome.Executed;
            _lineCTacRuns++;
            int bodyHits = LineCPaidTacticRunRows(ctx, owner, card, plan, frame, bSteps, bIdx, bResolved, bodyTag, rootTag, castToken, false);
            res.BodyFired = bodyHits;
            ctx.Log(bodyTag + "：trigger0 正文完成 ⇒ 行 " + bSteps.Count + " 步 · 命中 " + bodyHits + "（PaidTactic 帧 " + frame.FrameKey + "；计数[" + LineCPaidTacticCountersText() + "]）");

            // ④ 付费 ability 按 truth 顺序逐条独立结算。
            int paidHits = 0;
            for (int k = 0; k < n; k++)
            {
                int ai = paidIdx[k]; var ab = abils[ai];
                string abTag = rootTag + "·ab" + ai;
                if (verdicts[k] == GateVerdict.Reject)
                {
                    _lineCTacPaidRejected++;
                    if (triggerKind == 605) { _lineCTacFaithChecked++; _lineCTacFaithRejected++; }
                    ctx.Log(abTag + "：付费门 Reject（triggerValue=" + ab.triggerValue + "，当前" + (triggerKind == 605 ? "信仰 " + ctx.Players[owner].Faith : "灵魂石 " + ctx.Players[owner].SpiritStones) + "）⇒ 本条不施放、不扣费；其余门独立结算，旧路不跑；计数[" + LineCPaidTacticCountersText() + "]");
                    continue;
                }

                // Pass ⇒ 600 先扣一次 triggerValue 石（唯一扣款原语）；605 只记门槛不扣。
                if (triggerKind == 600)
                {
                    EffectOp payOp = LineCPaidPickSpiritPayOp(card, ab.triggerValue, plan.CardId);
                    int stonesBefore = ctx.Players[owner].SpiritStones;
                    var unpaid = new List<string>();
                    bool paid = ResolveOne(ctx, owner, null, "灵魂石能力", payOp, null, unpaid, payOnly: true);
                    int stonesAfter = ctx.Players[owner].SpiritStones;
                    if (!paid)
                    {
                        ctx.Log(abTag + "：付费门 Pass 但唯一扣款原语 ResolveOne(payOnly:true) 返回 false ⇒ 本条 0 效果、不施放（⛔ 不半执行、不回旧路；计数[" + LineCPaidTacticCountersText() + "]）");
                        continue;
                    }
                    int delta = stonesBefore - stonesAfter;
                    _lineCTacPaidSpirit += delta;
                    _lineCTacPaidPassed++;
                    res.SpiritActivated = true; res.PaidAbilitiesActivated++;
                    ctx.Log(abTag + "：triggerValue=" + ab.triggerValue + " 灵魂石门槛通过（触发前 " + stonesBefore + " ≥ " + ab.triggerValue + "）⇒ 唯一原语 ResolveOne(payOnly:true) 已扣 " + delta + " 石（" + stonesBefore + "→" + stonesAfter + "）· 先扣费后解目标；计数[" + LineCPaidTacticCountersText() + "]");
                }
                else
                {
                    _lineCTacPaidPassed++; _lineCTacFaithChecked++;
                    res.PaidAbilitiesActivated++;
                    ctx.Log(abTag + "：triggerValue=" + ab.triggerValue + " 信仰门槛通过（当前信仰 " + ctx.Players[owner].Faith + "）⇒ 只记门槛、一分不扣，施加全部行；计数[" + LineCPaidTacticCountersText() + "]");
                }

                // 本条 ability 的行预解（扣费之后；失败：已扣不退、本条不再施放、其它 ability 继续）。
                List<AtomRowComposerRowPlan> pSteps; List<int> pIdx; List<UnitState>[] pResolved;
                if (!LineCPaidTacticPreResolveAbility(ctx, owner, card, chosen, plan, frame, ai, abTag, true, out pSteps, out pIdx, out pResolved))
                {
                    ctx.Log(abTag + "：本条目标预解未接受 ⇒ 本条不再施放（已扣费不退、不半执行、不回旧路；计数[" + LineCPaidTacticCountersText() + "]");
                    continue;
                }
                if (pSteps.Count == 0) continue;

                int abHits = 0;
                Action runRows = () => { abHits = LineCPaidTacticRunRows(ctx, owner, card, plan, frame, pSteps, pIdx, pResolved, abTag, rootTag, castToken, true); };
                if (triggerKind == 600)
                {
                    // scratch 交既有 SpiritAbilityDeferred 口径的 EmitAbilityUseTrigger(UseSpiritStone,600)（真实入口发）
                    ResolveWithTriggerTargetSink(ctx, res.SpiritScratch, runRows);
                }
                else
                {
                    var scratch = new BattleEvent();
                    ResolveWithTriggerTargetSink(ctx, scratch, runRows);
                    res.ActivatedFaithGroups.Add(LineCPaidPickFaithGroupOp(card, ab.triggerValue, plan.CardId));
                    res.FaithScratches.Add(scratch);
                }
                paidHits += abHits;
                ctx.Log(abTag + "：付费 ability 完成 ⇒ 行 " + pSteps.Count + " 步 · 命中 " + abHits + "；计数[" + LineCPaidTacticCountersText() + "]");
            }
            res.PaidFired = paidHits;
            res.Fired = bodyHits + paidHits;
            ctx.Log(rootTag + "：" + frame.FrameKey + " 付费战术帧结算完成 ⇒ 正文命中=" + bodyHits + " · 付费 ability 激活=" + res.PaidAbilitiesActivated + "/" + n + " · 付费命中=" + paidHits + " · fired=" + res.Fired + " · 旧文本路未跑；计数[" + LineCPaidTacticCountersText() + "]");
            return res;
        }

        // ── 真实入口（EffectResolver.RunTacticBodyOpsWithDamageHealOwner 顶部调用）────────────────────────────────
        /// <summary>付费战术整卡入口：返回 true = 已认领并由本帧结算正文 + 付费（旧文本 ResolveOps 不再跑）；false = NotMine，原样回旧路（零状态）。
        /// 认领后在结算完成时按原版粒度发既有表现事件（600 一条；605 每个 Pass ability 一组）。</summary>
        internal static bool LineCPaidTacticTryExecuteTactic(BattleContext ctx, int owner, CardDef card, UnitState chosen, out int fired)
        {
            fired = 0;
            var r = LineCPaidTacticExecuteCore(ctx, owner, card, chosen);
            if (!r.Claimed) return false;
            fired = r.Fired;
            if (r.SpiritActivated)
            {
                var ev = EmitAbilityUseTrigger(ctx, card, owner, null, TN_UseSpiritStone, 600);
                CopySinkTarget(r.SpiritScratch, ev);
            }
            if (r.ActivatedFaithGroups.Count > 0)
                EmitFaithAbilityUseTriggers(ctx, card, owner, null, r.ActivatedFaithGroups, r.FaithScratches);
            return true;
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  ForTest（只读认领门 / 快照 / 诊断 / 直调同一执行体；⛔ 生产侧别调）
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        static bool LineCPaidTacticTryCompileForGate(CardDef card, out LineCPaidTacticFrameBase frame, out AtomRowComposerPlan plan)
        {
            frame = null; plan = null;
            if (card == null || string.IsNullOrEmpty(card.Id)) return false;
            var tc = CardAbilitiesTruth.Find(card.Id);
            int kind;
            if (!LineCPaidTacticTruthPaidTrigger(tc, out kind)) return false;
            var f = LineCPaidTacticFrameFor(kind);
            if (f == null) return false;
            AtomComposerEnsureKernel();
            AtomRowComposerPlan p; string why;
            if (!f.TryDecodeTruth(card, tc, out p, out why) || p == null) return false;
            if (f.RuntimeProjectionWhy(card, tc, p) != null) return false;
            frame = f; plan = p; return true;
        }

        /// <summary>ForTest 只读认领门：该 CardDef 是否由线 C 付费战术帧整卡认领（truth 严格形状 + 运行期投影）。零计数零 Drift。</summary>
        public static bool LineCPaidTacticFrameOwnsForTest(CardDef card)
        {
            LineCPaidTacticFrameBase f; AtomRowComposerPlan p;
            return LineCPaidTacticTryCompileForGate(card, out f, out p);
        }

        /// <summary>ForTest 只读诊断：返回 "Owned:…" 或 "NotMine:…" / "Drift:…" + 原因（逐卡根因；零计数零副作用）。</summary>
        public static string LineCPaidTacticDecodeWhyForTest(CardDef card)
        {
            if (card == null || string.IsNullOrEmpty(card.Id)) return "NotMine:card 为空";
            var tc = CardAbilitiesTruth.Find(card.Id);
            if (tc == null) return "NotMine:truth 缺失";
            if (tc.cardType != 20) return "NotMine:cardType=" + tc.cardType + "≠20";
            int kind;
            if (!LineCPaidTacticTruthPaidTrigger(tc, out kind)) return "NotMine:没有 trigger600/605 ability";
            var f = LineCPaidTacticFrameFor(kind);
            AtomComposerEnsureKernel();
            AtomRowComposerPlan p; string why;
            if (!f.TryDecodeTruth(card, tc, out p, out why) || p == null) return "NotMine:" + (why ?? "?");
            string r = f.RuntimeProjectionWhy(card, tc, p);
            if (r != null) return "Drift:" + r;
            return "Owned:" + f.FrameKey + "/rows=" + p.Steps.Count;
        }

        static LineCPaidTacticRowSnapshot LineCPaidTacticRowSnap(AtomRowComposerRowPlan st)
        {
            var r = new LineCPaidTacticRowSnapshot { AbilityIndex = st.AbilityIndex, LogicIndex = st.LogicIndex, Ca = st.Ca, Ta = st.Target != null ? st.Target.Ta : -1, Kind = st.Kind, TargetShape = st.TargetShape };
            var sp = st.Payload as AtomAddStatsPayload; if (sp != null) { r.BuffType = 1; r.Expiry = sp.Expiry; }
            var tp = st.Payload as AtomAddTraitPayload; if (tp != null) { r.BuffType = 3; r.Expiry = tp.Expiry; r.TraitNumber = tp.TraitNumber; r.TraitValue = tp.TraitValue; r.TraitKey = tp.TraitKey; }
            return r;
        }

        static LineCPaidTacticSnapshot LineCPaidTacticBuildSnapshot(AtomRowComposerPlan plan, LineCPaidTacticFrameBase frame)
        {
            var tc = plan.Truth; var abils = tc.abilities;
            var snaps = new LineCPaidTacticAbilitySnapshot[abils.Length];
            var paidIdx = new List<int>(); var paidTv = new List<int>();
            var flat = new List<LineCPaidTacticRowSnapshot>();
            for (int ai = 0; ai < abils.Length; ai++)
            {
                var ab = abils[ai];
                var rows = new List<LineCPaidTacticRowSnapshot>();
                for (int s = 0; s < plan.Steps.Count; s++) { var st0 = plan.Steps[s]; if (st0 != null && st0.AbilityIndex == ai) rows.Add(LineCPaidTacticRowSnap(st0)); }
                bool paid = ai > 0 && ab.trigger == frame.TriggerKind;
                snaps[ai] = new LineCPaidTacticAbilitySnapshot { AbilityIndex = ai, Trigger = ab.trigger, TriggerValue = ab.triggerValue, Context = ab.abilityContext, IsBody = ai == 0, IsPaid = paid, RowCount = rows.Count, Rows = rows.ToArray() };
                flat.AddRange(rows);
                if (paid) { paidIdx.Add(ai); paidTv.Add(ab.triggerValue); }
            }
            return new LineCPaidTacticSnapshot
            {
                CardId = plan.CardId, Name = plan.Name, FrameKey = frame.FrameKey, TriggerKind = frame.TriggerKind, Resource = frame.ResourceName, RequiresPayment = frame.RequiresPayment,
                AbilityCount = snaps.Length, PaidAbilityCount = paidIdx.Count, RowCount = flat.Count, PaidAbilityIndices = paidIdx.ToArray(), PaidTriggerValues = paidTv.ToArray(), Abilities = snaps, Rows = flat.ToArray(),
            };
        }

        /// <summary>ForTest 只读快照：认领 ⇒ 整卡逐 ability（正文/付费/行 Ca/Kind/TargetShape/Expiry…）；不认领 ⇒ null。零计数。</summary>
        public static LineCPaidTacticSnapshot LineCPaidTacticFrameSnapshotForTest(CardDef card)
        {
            LineCPaidTacticFrameBase f; AtomRowComposerPlan p;
            if (!LineCPaidTacticTryCompileForGate(card, out f, out p)) return null;
            return LineCPaidTacticBuildSnapshot(p, f);
        }

        /// <summary>ForTest：直调与真实入口的同一执行体（⚠ 不走队列、不发表现事件；仅断言用）。返回 0=NotMine（零状态）/ 2=Executed（认领并已结算整卡；正文 + 通过门槛的付费 ability）。</summary>
        public static int LineCPaidTacticTryExecuteForTest(BattleContext ctx, int owner, CardDef card, UnitState chosen, out bool spiritActivated, out int paidAbilitiesActivated, out int fired, out int bodyFired)
        {
            spiritActivated = false; paidAbilitiesActivated = 0; fired = 0; bodyFired = 0;
            var r = LineCPaidTacticExecuteCore(ctx, owner, card, chosen);
            spiritActivated = r.SpiritActivated; paidAbilitiesActivated = r.PaidAbilitiesActivated; fired = r.Fired; bodyFired = r.BodyFired;
            return (int)r.Outcome;
        }
    }
}
