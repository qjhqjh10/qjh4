// TruthAbilityGate.cs — 会话 477 · W8「通用 ability 级闸门评估层」（纯只读，不写任何状态）
//
// 目标：把 truth `CardAbilitiesTruth.AbilityDto` 上的 ability 级字段统一翻译成「这次触发过不过闸」的三态结论，
// 供任意 Structured 执行体在**入队/派发之前**调用；本文件自身不施加效果、不动计数、不发事件、不掷随机（随机只会经
// CountEval.MeetsBoardCriteria 的既有 ctx.GetRandomInt 口，在 triggerIf=RandomChance 的 board 闸里发生）。
//
// ── 原版第一权威（本轮现读，非猜测）──────────────────────────────────────────────────────────────
// G = d:/2/tools/decomp_full/ ；I = d:/2/tools/cpp2il/out_cpp2il_dev_ilspy/ ；W = d:/2/Warpforge_code/Scripts/Assembly-CSharp/
//   · 入口 `RawCardScript.TriggerAbilities`（G RawCardScript__TriggerAbilities.c）：对卡上每条 ability 调
//     `CardAbility.CanTriggerAbility(trigger, manager, thisCard, actingCard, targetCard, ignoreRandomTrigger)`；
//     返回真才 `RawCardScript.TriggerAbility` → 逐条 `AbilityLogic.PlayAbility`。
//   · `CardAbility.CanTriggerAbility`（G CardAbility__CanTriggerAbility.c:71-141；I CardAbility.cs:30-166；W CardAbility.cs 字段）：
//       1) `ability.trigger(+0x10) != 传入 trigger` ⇒ false。
//       2) trigger 600 UseSpiritStone / 605 UseFaith：先 IsRightContext(thisCard)；再取该卡主玩家当前灵石/信仰；
//          **仅当 thisCard == actingCard** 时要求 `current > 0 && triggerValue(+0x20) <= current`（否则 false）。
//       3) 其余 trigger：**skip 表** {0 ThisCardPlayed, 80 ThisUnitDeath, 145 Codex, 220 Sacrifice, 500 TriggerEnchantment}
//          整段不判 abilityContext；其它（含默认 abilityContext=Play(0)）一律 `IsRightContext(thisCard)`，假 ⇒ false。
//          IsRightContext 六档（G CardAbility__IsRightContext.c）：Play(0)=在场 ∧ 非将死 ∧ 非残骸；Hand(10)=在手；
//          Deck(20)=在牌库；Cemetery(30)=在墓地；InPlayOrDying(40)=在场或本动作待死；InPlayOrCemetery(50)=在场(不含待死)或墓地。
//          本引擎现成实现 = ActionPump.IsRightContext(ctx, owner, slot, context, instance)。
//       4) 之后是**一条短路 && 链**（顺序固定）：acting(+0x28) → target(+0x30) → board(+0x38)，任一假 ⇒ false：
//          `FilterMethods.CheckIfMeetsCriteria(thisCard, actingCard, targetCard, ability.actingCardCriteria)`；
//          `FilterMethods.CheckIfMeetsCriteria(thisCard, targetCard, targetCard, ability.targetCriteria)`；
//          `BoardAnalysis.MeetsCriteria(manager, ability.boardCriteria, thisCard, actingCard, targetCard, ignoreRandomTrigger)`。
//          CheckIfMeetsCriteria 的逐候选语义 = 引擎唯一实现 TargetCriteriaEval.Matches（含 ta=any 直接真、ta=self/target 身份、
//          ta=10 常规 15 步 AND、ta=30 只比身份、conditionsFilter/excludeCondition → ConditionEval）。
//   · `BoardAnalysis.MeetsCriteria`（G BoardAnalysis__MeetsCriteria.c；引擎唯一实现 CountEval.MeetsBoardCriteria）：
//       boardCriteria==null 或 countCriteria 指针为 null ⇒ true；playerTurn：10(Self) 要求 IsPlayerTurn()==thisCard.isPlayer，
//       20(Enemy) 要求二者不等；随后若 !ignoreRandomTrigger ∧ triggerIf==8(RandomChance) ∧ referenceValue>0 ⇒ GetRandomInt(0,100) < ref；
//       否则 countCriteria.targetsAffected!=0 ⇒ GetTargets(thisCard, actingCard, targetCard) 数个数（countOptions=10 时同方 −1/异方 +1），
//       triggerIf 1 EqualTo / 2 EqualOrHigher / 3 EqualOrLower 与 referenceValue 比较。
//       ⚠️ truth 的紧凑导出把「非 null 但全 0 的嵌套对象」写成缺键：仅带 playerTurn 的 boardCriteria（TAU7/TAU10 等）在 truth 里没有
//       countCriteria 键，但原版对象/引擎卡表（cards_engine.unitConditions.countSet：playerTurn=10,targetsAffected=0）按全 0 对象处理
//       ⇒ playerTurn 是**活的**闸，之后 ta=0(any) 直接真。本评估器对 boardCriteria 的缺省 countCriteria 按全 0 CriteriaDto 补齐后再交 CountEval。
//   · 不是闸、但同在 ability 头的字段：
//       · `priority`（W AbilityData.priority / ActionPriority）：只决定触发动作用哪条队列道/排序，不参与 CanTriggerAbility 真假 ⇒ 忽略，仅记入 NonGateFields。
//       · `randomAbilityChoice`（W CardAbility.cs；G RawCardScript__TriggerAbility.c:75-94）：为真时 TriggerAbility 在 abilityLogic.Count>1 里
//         随机抽一条 PlayAbility；Count<=1 时照常落到逐条循环 ⇒ 单 logic 行上不改变真假（记 NonGate）；多 logic 时是「选哪条 logic」而非布尔闸 ⇒ Unsupported。
//       · `multiCountCriteria`（G RawCardScript__TriggerAbilities.c:230-250）：非空且 targetsAffected!=0 时先 GetTargets 再对每个目标重复触发整条 ability
//         ⇒ 是「触发 N 遍」的放大器，不是真假闸 ⇒ 本层返回 Unsupported（不猜一遍/不吞掉）。
//       · `triggerValue`：CanTriggerAbility 只在 600/605 当门槛读（见上）；其它 trigger 下它是执行体/表现参数，不改真假 ⇒ NonGate。
//   · 队列体 `TriggerAbility` 末尾另有：trigger 600 且 thisCard==actingCard 时扣灵石（PlayerManager.UseMana(thisCard.isPlayer, triggerValue, 5)）；
//     本文件只评估闸、不扣费；扣费/支付仍归触发入口原语。
//
// ── 三态契约 ─────────────────────────────────────────────────────────────────────────────────
//   Pass        = 原版这条 && 链会返回 true。
//   Reject      = 原版会返回 false（确定不满足：trigger 错 / 上下文错 / 门槛不够 / criteria 假 / board 假）。
//   Unsupported = 本层拒绝猜测：缺判定输入（有 criteria 却没有 actingCard/targetCard、有 triggerValue 门槛却没给资源）、
//                 或字段语义不是布尔闸/本版未实现（multiCountCriteria 非空、randomAbilityChoice 且多 logic、board countCriteria.excludeCondition≠0、
//                 TargetCriteriaEval / CountEval 返回 null 的未实现维度）。**调用方在 Unsupported 时必须整行走旧路**，⛔ 不得当 Pass 或 Reject。
//
// 本文件只读；不修改 DTO、UnitState、BattleContext。可安全用于 Editor 静态单测（传合成 AbilityDto 即可）。
using System;
using System.Collections.Generic;

namespace RuleEngine
{
    public enum GateVerdict
    {
        Unsupported = -1,
        Reject = 0,
        Pass = 1,
    }

    /// <summary>触发上下文：对应原版 `CardAbility.CanTriggerAbility(trigger, manager, thisCard, actingCard, targetCard, ignoreRandomTrigger)` 的实参。</summary>
    public sealed class TruthAbilityTriggerContext
    {
        /// <summary>本次派发的 trigger 数值（AbilityTrigger）；-1 = 调用方未指定（不先比 trigger）。</summary>
        public int TriggerNumber = -1;
        /// <summary>引擎关键词通道（诊断用；真正比较的是 TriggerNumber，不靠字符串猜）。</summary>
        public string Keyword;
        /// <summary>thisCard.isPlayer → 0/1；-1 = 未知。</summary>
        public int OwnerSeat = -1;
        /// <summary>thisCard 当前所在棋盘格（-1 = 不在棋盘/未知；供 IsRightContext 的 Play/InPlay* 档）。</summary>
        public int Slot = -1;
        /// <summary>原版 actingCard（第一道闸的候选）。本引擎关键词路没有可靠 acting 时传 null ⇒ 有 actingCardCriteria 的闸返回 Unsupported。</summary>
        public UnitState ActingCard;
        /// <summary>原版 targetCard（第二道闸的候选；也是 acting 闸里的 targetCard 形参、board count 的 target 备用）。</summary>
        public UnitState TargetCard;
        /// <summary>🆕 会话478 · W8-R2：actingCard 在哪一方（0/1；null = 由引擎按棋盘现查）。
        /// 原版 `FilterMethods.CheckIfMeetsCriteria` 读候选的 `isPlayer(+0x40)`，死亡/离场后照样读得到；
        /// 监听者路（播报→出队）里死者可能已摘出棋盘（`TargetCriteriaEval.SideOf` 只扫棋盘 ⇒ -1），
        /// 故由派发点把卡对象归属的快照带进来（与既有 legacy `abilityTargetSide` 同一格证据：`CleanupDeaths` 先摘棋盘再发死讯）。</summary>
        public int? ActingSide;
        /// <summary>🆕 会话478 · W8-R2：targetCard 在哪一方（0/1；null = 现查棋盘）。语义同 <see cref="ActingSide"/>。</summary>
        public int? TargetSide;
        /// <summary>trigger 600 的当前灵魂石数；拿不到传 null（有门槛时 Unsupported）。</summary>
        public int? CurrentSpiritStone;
        /// <summary>trigger 605 的当前信仰。</summary>
        public int? CurrentFaith;
    }

    /// <summary>只读评估结果。FieldsRead = 真正参与判定的 truth 字段；NonGateFields = 读到但按原版不是布尔闸的字段。</summary>
    public sealed class GateResult
    {
        public GateVerdict Verdict;
        public string Reason;
        readonly List<string> _fields = new List<string>(4);
        readonly List<string> _nonGate = new List<string>(3);
        public bool Decidable { get { return Verdict != GateVerdict.Unsupported; } }
        /// <summary>true=通过 / false=明确不通过 / null=判不了（Unsupported）。</summary>
        public bool? Passed
        {
            get
            {
                if (Verdict == GateVerdict.Unsupported) return null;
                return Verdict == GateVerdict.Pass;
            }
        }
        public string[] FieldsRead { get { return _fields.ToArray(); } }
        public string[] NonGateFields { get { return _nonGate.ToArray(); } }
        internal void Read(string field) { if (!string.IsNullOrEmpty(field) && !_fields.Contains(field)) _fields.Add(field); }
        internal void Ignore(string field) { if (!string.IsNullOrEmpty(field) && !_nonGate.Contains(field)) _nonGate.Add(field); }
        public override string ToString()
        {
            return Verdict + (Reason == null ? "" : "(" + Reason + ")") + " read=[" + string.Join(",", _fields.ToArray()) + "] nonGate=[" + string.Join(",", _nonGate.ToArray()) + "]";
        }
    }

    public static class TruthAbilityGate
    {
        // AbilityTrigger 数值（W AbilityTrigger.cs；与 CardDef.AbilityTriggerNumberOfName 同值）。
        public const int ThisCardPlayed = 0;
        public const int ThisUnitDeath = 80;
        public const int Codex = 145;
        public const int Sacrifice = 220;
        public const int TriggerEnchantment = 500;
        public const int UseSpiritStone = 600;
        public const int UseFaith = 605;

        /// <summary>原版 CanTriggerAbility 对这几档触发**整段跳过** abilityContext（G CardAbility__CanTriggerAbility.c:69-95）。</summary>
        public static bool IsContextSkippedTrigger(int trigger)
        {
            return trigger == ThisCardPlayed || trigger == ThisUnitDeath || trigger == Codex || trigger == Sacrifice || trigger == TriggerEnchantment;
        }

        static GateResult Finish(GateResult r, GateVerdict v, string why)
        {
            r.Verdict = v;
            r.Reason = why;
            return r;
        }

        static bool CriteriaActive(CardAbilitiesTruth.CriteriaDto c)
        {
            return !RuleCore.TruthCriteriaAbsent(c);
        }

        /// <summary>
        /// 只读评估一条 truth ability 的 ability 级闸。ctx 只被读（Active/棋盘/条件）；不写 ctx、不写单位、不发事件。
        /// </summary>
        public static GateResult Evaluate(BattleContext ctx, UnitState thisCard, CardAbilitiesTruth.AbilityDto ability, TruthAbilityTriggerContext trig)
        {
            var r = new GateResult();
            if (ability == null) return Finish(r, GateVerdict.Unsupported, "ability 为 null");
            if (trig == null) trig = new TruthAbilityTriggerContext();

            // ---- 0) trigger 必须与 ability 声明一致（短路最先）----
            if (trig.TriggerNumber >= 0 && ability.trigger != trig.TriggerNumber)
                return Finish(r, GateVerdict.Reject, "trigger 不符：ability.trigger=" + ability.trigger + " ≠ 请求 " + trig.TriggerNumber);

            // ---- 1) 非闸头字段：priority / randomAbilityChoice / multiCountCriteria ----
            if (ability.priority != 0) r.Ignore("priority(⇒ActionPriority 队列道/排序，不是真假闸)");
            if (ability.randomAbilityChoice != 0)
            {
                int logicCount = ability.logic == null ? 0 : ability.logic.Length;
                if (logicCount > 1)
                    return Finish(r, GateVerdict.Unsupported, "randomAbilityChoice=1 且 logic 行数=" + logicCount + "：原版在 TriggerAbility 里随机抽一条 logic，属于执行分派而非布尔闸");
                r.Ignore("randomAbilityChoice(single-logic ⇒ 原版落回逐条循环，不改变本次是否执行)");
            }
            if (!RuleCore.TruthCriteriaAbsent(ability.multiCountCriteria))
                return Finish(r, GateVerdict.Unsupported, "multiCountCriteria 非空：原版按 GetTargets(该 criteria) 逐目标重复触发整条 ability  N 遍，不是真假闸；本层不接管");

            // ---- 2) triggerValue：只有 600/605 是门槛（且仅当 actingCard==thisCard）----
            if (ability.triggerValue != 0)
            {
                if (ability.trigger == UseSpiritStone)
                {
                    r.Read("triggerValue");
                    bool actingIsSelf = thisCard != null && ReferenceEquals(trig.ActingCard, thisCard);
                    if (actingIsSelf)
                    {
                        if (!trig.CurrentSpiritStone.HasValue)
                            return Finish(r, GateVerdict.Unsupported, "triggerValue(600) 是灵魂石门槛，但上下文没给 CurrentSpiritStone");
                        int have = trig.CurrentSpiritStone.Value;
                        if (have <= 0 || ability.triggerValue > have)
                            return Finish(r, GateVerdict.Reject, "triggerValue(600)=" + ability.triggerValue + " > 当前灵魂石 " + have + "（或当前为 0）");
                    }
                }
                else if (ability.trigger == UseFaith)
                {
                    r.Read("triggerValue");
                    bool actingIsSelf = thisCard != null && ReferenceEquals(trig.ActingCard, thisCard);
                    if (actingIsSelf)
                    {
                        if (!trig.CurrentFaith.HasValue)
                            return Finish(r, GateVerdict.Unsupported, "triggerValue(605) 是信仰门槛，但上下文没给 CurrentFaith");
                        int have = trig.CurrentFaith.Value;
                        if (have <= 0 || ability.triggerValue > have)
                            return Finish(r, GateVerdict.Reject, "triggerValue(605)=" + ability.triggerValue + " > 当前信仰 " + have + "（或当前为 0）");
                    }
                }
                else
                {
                    r.Ignore("triggerValue(非 600/605 ⇒ CanTriggerAbility 不当门槛；是执行/表现参数)");
                }
            }

            // ---- 3) abilityContext（skip 表外一律判；truth 缺省=0=Play 也是活的）----
            int context = ability.abilityContext;
            if (IsContextSkippedTrigger(ability.trigger))
            {
                if (context != 0) r.Ignore("abilityContext=" + context + "(原版 CanTriggerAbility 对 trigger=" + ability.trigger + " 整段跳过)");
            }
            else
            {
                r.Read("abilityContext");
                if (context < 0 || context > 50 || (context != 0 && context != 10 && context != 20 && context != 30 && context != 40 && context != 50))
                    return Finish(r, GateVerdict.Reject, "abilityContext=" + context + " 非法：原版 IsRightContext 记警告后 return false");
                if (trig.OwnerSeat < 0 || trig.OwnerSeat > 1)
                    return Finish(r, GateVerdict.Unsupported, "abilityContext=" + context + " 需要载体所属座位 owner（本次没给）");
                bool right = RuleCore.IsRightContext(ctx, trig.OwnerSeat, trig.Slot, context, thisCard != null ? thisCard.Instance : null);
                if (!right)
                    return Finish(r, GateVerdict.Reject, "abilityContext=" + context + " 不满足：载体不在原版 IsRightContext 要求的区域/状态（owner=" + trig.OwnerSeat + " slot=" + trig.Slot + "）");
            }

            // ---- 4) actingCardCriteria（候选 = actingCard；targetCard 形参 = 本次 targetCard）----
            if (CriteriaActive(ability.actingCardCriteria))
            {
                r.Read("actingCardCriteria");
                if (trig.OwnerSeat < 0) return Finish(r, GateVerdict.Unsupported, "actingCardCriteria 需要 owner 判友/敌（本次没给）");
                if (trig.ActingCard == null) return Finish(r, GateVerdict.Unsupported, "actingCardCriteria 非空但上下文没有 actingCard（⛔ 不拿 target/carrier 顶）");
                string why;
                var v = EvalCriteria(ctx, trig.OwnerSeat, thisCard, ability.actingCardCriteria, trig.ActingCard, trig.TargetCard, trig.ActingCard, trig.ActingSide, out why);
                if (v != GateVerdict.Pass) return Finish(r, v, "actingCardCriteria: " + why);
            }

            // ---- 5) targetCriteria（候选 = targetCard；targetCard 形参同一个）----
            if (CriteriaActive(ability.targetCriteria))
            {
                r.Read("targetCriteria");
                if (trig.OwnerSeat < 0) return Finish(r, GateVerdict.Unsupported, "targetCriteria 需要 owner 判友/敌（本次没给）");
                if (trig.TargetCard == null) return Finish(r, GateVerdict.Unsupported, "targetCriteria 非空但上下文没有 targetCard（⛔ 不拿 carrier/acting 顶）");
                string why;
                var v = EvalCriteria(ctx, trig.OwnerSeat, thisCard, ability.targetCriteria, trig.TargetCard, trig.TargetCard, trig.ActingCard, trig.TargetSide, out why);
                if (v != GateVerdict.Pass) return Finish(r, v, "targetCriteria: " + why);
            }

            // ---- 6) boardCriteria ----
            var bc = ability.boardCriteria;
            bool countActive = bc != null && bc.countCriteria != null && !RuleCore.TruthCriteriaAbsent(bc.countCriteria.ToCriteriaDto());
            bool boardVacuous = bc == null
                || (bc.playerTurn == 0 && bc.countOptions == 0 && bc.triggerIf == 0 && bc.referenceValue == 0
                    && !countActive);
            if (!boardVacuous)
            {
                r.Read("boardCriteria");
                if (bc.countCriteria != null && bc.countCriteria.excludeCondition != 0)
                    return Finish(r, GateVerdict.Unsupported, "boardCriteria.countCriteria.excludeCondition≠0：CountEval.MeetsBoardCriteria 只收未取反的 cond，⛔ 不静默忽略");
                string why;
                var v = EvalBoard(ctx, trig.OwnerSeat, thisCard, bc, trig, out why);
                if (v != GateVerdict.Pass) return Finish(r, v, "boardCriteria: " + why);
            }

            return Finish(r, GateVerdict.Pass, null);
        }

        /// <summary>🆕 会话510 · 线 C C1-b：**从手牌打出的战术牌自身的付费 ability 闸**（trigger600 UseSpiritStone / trigger605 UseFaith）。
        /// 原版 `RawCardScript__OnCardPlayedWithTarget.c:59-79`：打出牌的 `thisCard == actingCard == 被打出的那张牌`，`targetCard = 玩家点定目标`；
        /// 因此 `CardAbility__CanTriggerAbility.c:103-111` 的门槛分支**恒走**：当前灵石/信仰须 ≥1 且 ≥ ability.triggerValue(+0x20)。
        /// 与 <see cref="Evaluate"/> 的差别只有两处（都是原版事实，不改 Evaluate 一字节）：① 载体是战术牌本身、不是棋盘 UnitState —— 本重载按「thisCard==actingCard 恒成立」直接读 trig.CurrentFaith/CurrentSpiritStone；
        /// ② abilityContext=50(InPlayOrCemetery)：原版在「正在结算的这张打出牌」回调里视为在场/墓地成员（recon A189；`IsRightContext.c:52-77`），不查棋盘格或弃牌堆（引擎入弃牌在正文/付费拍之后）。
        /// ⛔ 只服务 LineC 付费战术帧的封闭形：trigger∈{600,605}、abilityContext==50、triggerValue&gt;0、ability 级 acting/target/board/multiCount 闸全缺席、priority==0、randomAbilityChoice==0。
        /// 其余形状一律 Unsupported（调用方整卡不认领回旧路）。纯只读，不扣费、不写状态、不掷骰；扣费仍归 ResolveOne(payOnly:true)。
        /// 战术付费**没有免付/强制档**：原版 600 扣款与 605 门槛的唯一发起点是 OnCardPlayedWithTarget（thisCard==actingCard），77 号强制动作只针对在场单位。</summary>
        public static GateResult EvaluateForPlayedCard(BattleContext ctx, TruthAbilityTriggerContext trig, CardAbilitiesTruth.AbilityDto ability)
        {
            var r = new GateResult();
            if (ability == null) return Finish(r, GateVerdict.Unsupported, "ability 为 null");
            if (trig == null) trig = new TruthAbilityTriggerContext();
            if (trig.TriggerNumber >= 0 && ability.trigger != trig.TriggerNumber)
                return Finish(r, GateVerdict.Reject, "trigger 不符：ability.trigger=" + ability.trigger + " ≠ 请求 " + trig.TriggerNumber);
            if (ability.trigger != UseSpiritStone && ability.trigger != UseFaith)
                return Finish(r, GateVerdict.Unsupported, "EvaluateForPlayedCard 只判 trigger600/605 付费 ability（实得 " + ability.trigger + "）");
            if (ability.priority != 0 || ability.randomAbilityChoice != 0)
                return Finish(r, GateVerdict.Unsupported, "priority/randomAbilityChoice≠0：本重载只收封闭无闸形");
            if (!RuleCore.AtomRowComposerCriteriaStrictNeutral(ability.multiCountCriteria))
                return Finish(r, GateVerdict.Unsupported, "multiCountCriteria 非空：多次触发放大器，不在付费门槛重载内");
            // 与付费战术帧 TryDecodeTruth 同一份严格中性判据（比 CriteriaActive/TruthCriteriaAbsent 多覆盖 BoardCriteria 自有标量 playerTurn/countOptions/triggerIf/referenceValue 与嵌套 countCriteria）。
            if (!RuleCore.AtomRowComposerCriteriaStrictNeutral(ability.actingCardCriteria) || !RuleCore.AtomRowComposerCriteriaStrictNeutral(ability.targetCriteria) || !RuleCore.AtomRowComposerCriteriaStrictNeutral(ability.boardCriteria))
                return Finish(r, GateVerdict.Unsupported, "ability 级 acting/target/board criteria 非缺席：本重载只收封闭无闸形");
            if (ability.abilityContext != 50)
                return Finish(r, GateVerdict.Unsupported, "abilityContext=" + ability.abilityContext + "≠50：本重载只服务正在结算的打出手牌（InPlayOrCemetery）");
            if (trig.OwnerSeat < 0 || trig.OwnerSeat > 1)
                return Finish(r, GateVerdict.Unsupported, "需要施放方座位 owner（本次没给）");
            r.Read("triggerValue"); r.Read("abilityContext");
            int tv = ability.triggerValue;
            if (tv <= 0) return Finish(r, GateVerdict.Unsupported, "triggerValue=" + tv + "≤0：只收正整数门槛");
            if (ability.trigger == UseSpiritStone)
            {
                if (!trig.CurrentSpiritStone.HasValue) return Finish(r, GateVerdict.Unsupported, "triggerValue(600) 是灵魂石门槛，但上下文没给 CurrentSpiritStone");
                int have = trig.CurrentSpiritStone.Value;
                if (have <= 0 || tv > have) return Finish(r, GateVerdict.Reject, "triggerValue(600)=" + tv + " > 当前灵魂石 " + have + "（或当前为 0）");
            }
            else
            {
                if (!trig.CurrentFaith.HasValue) return Finish(r, GateVerdict.Unsupported, "triggerValue(605) 是信仰门槛，但上下文没给 CurrentFaith");
                int have = trig.CurrentFaith.Value;
                if (have <= 0 || tv > have) return Finish(r, GateVerdict.Reject, "triggerValue(605)=" + tv + " > 当前信仰 " + have + "（或当前为 0）");
            }
            return Finish(r, GateVerdict.Pass, null);
        }

        static GateVerdict EvalCriteria(BattleContext ctx, int owner, UnitState thisCard, CardAbilitiesTruth.CriteriaDto c,
                                        UnitState candidate, UnitState targetCard, UnitState actingCard, int? sideOverride, out string why)
        {
            why = null;
            var set = RuleCore.EnvActingCriteriaFromTruth(c);
            if (set == null) { why = "criteria DTO 为 null（映射不出 36 格）"; return GateVerdict.Unsupported; }
            CardDef.ConditionSpec cond = null;
            if (c.conditionsFilter != 0 || c.excludeCondition != 0)
                cond = new CardDef.ConditionSpec { Condition = c.conditionsFilter, Exclude = c.excludeCondition != 0, Role = "truth-gate" };
            string gap;
            // 🆕 会话478 · W8-R2：sideOverride 默认 null（R1 既有调用逐字不变）；监听者路把候选卡对象的归属带进来，
            // 与原版读 `candidate.isPlayer` 同格（候选已离开棋盘也能判友/敌）。
            bool? ok = TargetCriteriaEval.Matches(ctx, owner, set, candidate, cond, thisCard, targetCard, out gap, sideOverride: sideOverride, actingCard: actingCard);
            if (ok == null) { why = string.IsNullOrEmpty(gap) ? "TargetCriteriaEval 判不了（未给原因）" : gap; return GateVerdict.Unsupported; }
            if (!ok.Value)
            {
                why = "候选「" + (candidate != null ? candidate.Name : "null") + "」不满足 criteria（ta=" + c.targetsAffected
                    + (cond != null ? " cond=" + cond.Condition + " ex=" + (cond.Exclude ? 1 : 0) : "")
                    + (string.IsNullOrEmpty(gap) ? "" : "；" + gap) + "）";
                return GateVerdict.Reject;
            }
            return GateVerdict.Pass;
        }

        static GateVerdict EvalBoard(BattleContext ctx, int owner, UnitState thisCard, CardAbilitiesTruth.CriteriaDto bc, TruthAbilityTriggerContext trig, out string why)
        {
            why = null;
            if (owner < 0 || owner > 1) { why = "boardCriteria 需要 owner（playerTurn / 数友敌都要）"; return GateVerdict.Unsupported; }
            // truth 紧凑导出省略全 0 子对象：缺 countCriteria 时按全 0 CriteriaDto 补（原版实例/引擎 countSet 即如此，见文件头）。
            // bc.countCriteria 是独立的非递归 CountCriteriaDto（CriteriaDto 自引用字段 Unity JsonUtility 不装载）⇒ 值拷贝转回共享 CriteriaDto 再交唯一映射。
            var c = bc.countCriteria != null ? bc.countCriteria.ToCriteriaDto() : new CardAbilitiesTruth.CriteriaDto();
            var set = RuleCore.EnvActingCriteriaFromTruth(c);
            if (set == null) { why = "countCriteria 映射不出 CountSetSpec"; return GateVerdict.Unsupported; }
            set.PlayerTurn = bc.playerTurn;
            var gate = new CardDef.BoardGateSpec
            {
                CountOption = bc.countOptions,
                StatOption = bc.triggerIf,
                ReferenceValue = bc.referenceValue,
                CountSet = set,
            };
            string gap;
            bool? ok = CountEval.MeetsBoardCriteria(ctx, owner, gate, thisCard, out gap, ignoreRandom: false,
                                                     cond: c.conditionsFilter, target: trig.TargetCard, targetKnown: trig.TargetCard != null);
            if (ok == null) { why = string.IsNullOrEmpty(gap) ? "CountEval.MeetsBoardCriteria 判不了（未给原因）" : gap; return GateVerdict.Unsupported; }
            if (!ok.Value)
            {
                why = "不成立（playerTurn=" + bc.playerTurn + " countOptions=" + bc.countOptions + " triggerIf=" + bc.triggerIf + " referenceValue=" + bc.referenceValue
                    + (string.IsNullOrEmpty(gap) ? "" : "；" + gap) + "）";
                return GateVerdict.Reject;
            }
            return GateVerdict.Pass;
        }
    }
}
