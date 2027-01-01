// StructuredAbility_AtomComposer_GateStackCriteria.cs — 会话511 · Wave3 · 闸 I：doNotStack 与 ability 级 targetCriteria（独立 Gate 模型 + 封闭放行）
//
// ── 定位 ────────────────────────────────────────────────────────────────────────────────────────────────────────────
//   本文件是一个**只读、纯函数、三态**的独立闸模型（不读写 BattleContext/UnitState/CardDef、不掷骰、不记计数、不落存储）。
//   它在「能力 / 行放行前」回答两个问题，供 AtomRowEntryFrame / 原子 handler 的封闭形状闸调用：
//     A. ability 级 targetCriteria（原版 `CardAbility.targetCriteria` +0x30）这次能不能**无条件放行**？
//     B. 行内 CardEffect 的 `doNotStack`（原版 `CardEffect.doNotStack` +0x75）这次能不能放行给既有原子原语？
//   三态：Pass = 原版语义已实读且与既有原语等价，可放行；Reject = 原版确定不过闸（本版无自然落点）；Unsupported = 未映射/动态/越形/本轮未开放
//         ⇒ 调用方必须当 NotMine（整卡回落旧路，零计数零状态零 Drift、零半执行）。
//   ⛔ 不做 actingCardCriteria / boardCriteria / multiCountCriteria / logic 级 targetCriteria / countCriteria / 任意候选筛选或随机裁剪。
//
// ── A. ability 级 targetCriteria（+0x30）──────────────────────────────────────────────────────────────────────────────
//   原版第一权威（d:/2/tools/decomp_full）：
//     · CardAbility__CanTriggerAbility.c:131-138：`FilterMethods.CheckIfMeetsCriteria(thisCard /*param_4*/, targetCard /*param_5=param_6*/,
//       targetCard /*param_6*/, ability.targetCriteria /*ability+0x30*/)`，是 acting → target → board 短路 && 链的第二道；
//       任一假整条 ability 不触发（RawCardScript.TriggerAbilities 只在 CanTriggerAbility 为真时进 TriggerAbility）。
//       clean 旁证 CardAbility.cs CanTriggerAbility：`FilterMethods.CheckIfMeetsCriteria(thisCard, targetCard, targetCard, this.targetCriteria)`。
//     · FilterMethods__CheckIfMeetsCriteria.c:56-58：`iVar17 = *(int *)(param_4 + 0x10); if (iVar17 == 0) { return 1; }`
//       ⇒ targetsAffected==0(any) 在读取任何筛选格/任何 CardScript 指针之前直接返回真 —— 其余 36 格即使非零也一律被忽略
//       （README§六.3 Tooltip: 'Any' disregards all other filters；TargetCriteriaEval.cs:1089 `if (ta == 0) return true;` 同口径）。
//       ⇒ truth 里 `targetCriteria` 省略(默认对象)/全零 = any = 恒真；`targetsAffected` 缺省而夹带 friendlyUnits/includeMinions/
//         conditionsFilter/filterSpecificCards… 的「残格」也同样是 any 恒真（原版短路在前，残格不参与真假）。
//     · 其余 targetsAffected（10/20/30/55/90…）要读候选 targetCard 及各筛选格（ta30 还要求候选非空、ta10 走 15 步 AND…），
//       本版**不开放** ⇒ Unsupported（不是「假」，只是不归本闸；调用方整卡 NotMine 回旧路）。
//   已接生产的封闭放行（仅两处、仅原版同一调用的同一语义）：
//     · BuiltinFrames AtomTrigger0TacticFrame.TryDecodeTruth：trigger0 战术正文 ability[0]（CanTriggerAbility(ThisCardPlayed,…)）。
//     · LineC_PaidTactics 两个付费战术帧：只放宽**正文 ability[0]**（trigger0）；付费 ability(600/605) 仍走 TruthAbilityGate.EvaluateForPlayedCard 的严格中性，不动。
//     · LineC_PaidFrames 两个单位付费帧：TruthAbilityGate.Evaluate 以 TargetCriteriaEval.Matches 执行同一 FilterMethods 语义（ta0 早退恒真）⇒ 同步放宽一致。
//     · 旧 atom lane V20/V21/V22 的 `TruthCriteriaAbsent(ab.targetCriteria)` 及其它旧 owner 一律未改（它们更严，仍不让残格过）。
//
// ── B. doNotStack（+0x75，只在 CardEffect 上；truth 出现层级实测）────────────────────────────────────────────────────────
//   全 live truth（cards_truth.json 1351 张，会话511 实测）：只在 `abilities[].logic[].buff`（21 处）与
//   `abilities[].logic[].handBuff.cardEffect`（1 处，GOF2）出现；卡级 / ability 级 / activeAbility / alternativeAbility / logic 顶层均无。
//   clean C# + Ghidra 全库：唯一语义读点 = CardScript__AddEffect.c:376 `(*(char *)(param_2 + 0x75) == '\0')`（在 switch(buffType) 的 case 1/2/10 公共合并循环内）；
//   唯一写点 = PlayerHand__AddHandEffect.c:89 `*(undefined1 *)(*(longlong *)(param_2 + 0x10) + 0x75) = 1;`（手牌效果无条件强制置 1）；
//   GetNewInstanceOfThisEffect 只拷贝不判定。⇒ 它**不是「已有就不施加」的否决闸**，而是「不并入既有 activeEffects 记录」的合并策略位。
//     · bt∈{1 addStats, 2 changeCost, 10 changeAbilityCost}：合并必要条件含 newEffect.doNotStack==0；为 1 时跳过合并、循环后 List.Add 新记录。
//       随后新效果照常全额施加：healthChange 照改上限/当前血、armourChange 照 AddArmour、melee/range/cost 由 Current* 投影逐条累加
//       ⇒ 立即总增量与合并完全相同，差别只在「按记录摘」的粒度（doNotStack=1 每条独立到期/摘除）。
//     · 其它 buffType（bt3 addTrait、bt4 removeTrait、bt12 附魔、bt15…）：AddEffect 走各自 case，从不读 +0x75 ⇒ truth 上这些行带的 doNotStack 是**休眠旗标**（原版不读）；
//       但既有 AddTrait 等 handler 仍以全中性为封闭形，本轮不放开（Unsupported/notOpened，避免顺手扩大旧 owner 认领面）。
//     · handBuff.cardEffect（GOF2）：原版 AddHandEffect 无论 truth 值都先强制 +0x75=1 再 AddEffect；手牌路 bt2 归旧 B07/B115 账本，本轮不接（Unsupported/notOpened）。
//   已接生产的封闭放行（只开内置 ca30 主动 AddStats 行的 bt1）：
//     · BuiltinAtoms.AtomAddStatsHandler.TryDecodeRow → AtomRowComposerDecodeAddStats(activeRow:true) 先问本闸：bt1 ∧ doNotStack==1 ∧ 其余旗标全中性 ⇒ Pass：
//       我们的唯一原语 ScbApplyAddStats/TsbApplyAddStats → UnitState.AddStatMod **从不按来源合并**（UnitState.cs StatMod 文档：永远等价 doNotStack=true），
//       每次施放独立一条记录、摘哪条掉哪条 ⇒ 与原版 doNotStack=1「不合并、独立记录、全额施加」等价（sum 逐字节相同）。
//       doNotStack==0 仍走原 AtomCodex145BuffOtherFieldsZero 旧路逐字不变。
//     · ca20 休眠 buff（AtomRowComposerDecodeDormantBuff → DecodeAddStats(activeRow:false)）**不放行** doNotStack：休眠残形保持旧严格集合（不顺手扩）。
//     · 线 C 付费帧（PaidRows ca40 buffSelf）同样不传 activeRow ⇒ 保持旧严格中性：其 RunTryCompileForGate 的运行期投影不审计 abilityBuffs.DoNotStack（实测只改 truth 注入时仍会认领执行），
//       不把该形状接到投影缺口上；纯模型对它仍给 Pass separate（语义结论），是否开放留给主对话。
//     · bt2/bt10/bt3/bt4/bt12…、handBuff、doNotStack∉{0,1}（越界值如 2/-1）一律 Unsupported → 整行/整卡 NotMine 回旧路。
//   说明：UnitState.AddStatMod 的旧注释称「truth 那 22 条 doNotStack 是序列化残留、运行时才由 AddHandEffect 覆盖」——
//     其中 handBuff 一条确实由 AddHandEffect 强制覆盖；但 `buff` 上的 21 条走 AbilityLogic→AddEffect 直达，clean 全库无第二处清零/改写，
//     GetNewInstanceOfThisEffect 原样拷贝 ⇒ 对 bt∈{1,2,10} 是活的合并策略位（对 bt3 等分支才是不读的休眠旗标）。本闸按此实读实现，不改旧注释/旧原语。
using System;

namespace RuleEngine
{
    /// <summary>闸 I 独立三态结论。Unsupported=-1 未开放/判不了 ⇒ 调用方整卡 NotMine 回落旧路（⛔ 不当 Reject/Pass）。</summary>
    public enum AtomGateStackCriteriaVerdict
    {
        Unsupported = -1,
        Reject = 0,
        Pass = 1,
    }

    /// <summary>闸 I 只读判决（纯数据；字段只读语义，供生产闸与 Editor/ownerprobe 断言共用）。</summary>
    public sealed class AtomGateStackCriteriaDecision
    {
        public AtomGateStackCriteriaVerdict Verdict;
        public string Code;          // 机器可读结论码（AtomGateStackCriteria.Code* 常量）
        public string Reason;        // 人读原因（含实读口径）
        public int TargetsAffected = -1;   // A 闸：truth ability.targetCriteria.targetsAffected（缺席按 0=any；非 A 闸为 -1）
        public int BuffType = -1;          // B 闸：truth buff.buffType（非 B 闸为 -1）
        public bool DoNotStack;            // B 闸：truth 原值 !=0
        public bool Passed { get { return Verdict == AtomGateStackCriteriaVerdict.Pass; } }
        public override string ToString()
        {
            return Verdict + " " + (Code ?? "") + (string.IsNullOrEmpty(Reason) ? "" : " (" + Reason + ")");
        }
    }

    /// <summary>闸 I 独立模型（纯只读静态；不持有状态、不记计数、不写任何对象）。</summary>
    public static class AtomGateStackCriteria
    {
        // ── 结论码 ─────────────────────────────────────────────────────────────────────────────────────────────
        public const string CodeTcNeutral = "ability.targetCriteria.neutral";
        public const string CodeTcAnyVacuous = "ability.targetCriteria.any_vacuous";
        public const string CodeTcFiltered = "ability.targetCriteria.filtered_notOpened";
        public const string CodeTcBoardContaminated = "ability.targetCriteria.boardScalars_notTargetCriteria";

        public const string CodeDnsNeutral = "doNotStack.neutral";
        public const string CodeDnsBt1Separate = "doNotStack.bt1_addStats.separateEntry_equivalent";
        public const string CodeDnsBt2Bt10 = "doNotStack.bt2_or_bt10.notOpened";
        public const string CodeDnsBranchUnread = "doNotStack.branchUnread_byOriginal.notOpened";
        public const string CodeDnsHandForced = "doNotStack.handBuff.forcedByAddHandEffect.notOpened";
        public const string CodeDnsBadValue = "doNotStack.value_outOfDomain";
        public const string CodeDnsBuffAbsent = "doNotStack.buffAbsent";
        public const string CodeRowNull = "row.null";

        static AtomGateStackCriteriaDecision Make(AtomGateStackCriteriaVerdict v, string code, string reason)
        {
            return new AtomGateStackCriteriaDecision { Verdict = v, Code = code, Reason = reason };
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  A · ability 级 targetCriteria（CardAbility.targetCriteria +0x30；CanTriggerAbility 第二道）
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        /// 只读判定一条 truth ability 的 ability 级 targetCriteria 是否「无条件恒真 ⇒ 可放行」。
        /// Pass 仅两形：① 全 36 格缺席/全零（默认 TargetCriteria = ta0 any）；② targetsAffected==0 且残留任意 36 格/两表（any 短路先于一切筛选，恒真）。
        /// 其余一律 Unsupported（不判候选；ta≠0 的原版语义需 targetCard，本闸不替调用方猜）。
        /// ⛔ CriteriaDto 同时被 boardCriteria 复用：若带棋盘自有标量(playerTurn/countOptions/triggerIf/referenceValue)或 countCriteria → 不是纯 TargetCriteria，Unsupported。
        /// </summary>
        public static AtomGateStackCriteriaDecision EvaluateAbilityTargetCriteria(CardAbilitiesTruth.CriteriaDto c)
        {
            if (c == null)
            {
                var dn = Make(AtomGateStackCriteriaVerdict.Pass, CodeTcNeutral, "targetCriteria 缺席 = 原版默认 TargetCriteria ta0(any)，FilterMethods 首判 return 1");
                dn.TargetsAffected = 0; return dn;
            }
            bool boardScalar = c.playerTurn != 0 || c.countOptions != 0 || c.triggerIf != 0 || c.referenceValue != 0;
            bool nestedCount = c.countCriteria != null && !RuleCore.TruthCriteriaAbsent(c.countCriteria.ToCriteriaDto());
            if (boardScalar || nestedCount)
            {
                var db = Make(AtomGateStackCriteriaVerdict.Unsupported, CodeTcBoardContaminated,
                    "ability.targetCriteria 带棋盘自有标量/嵌套 countCriteria（非纯 TargetCriteria；疑来源错位/漂移）⇒ 不放行");
                db.TargetsAffected = c.targetsAffected; return db;
            }
            bool absent36 = RuleCore.TruthCriteriaAbsent(c);
            if (absent36)
            {
                var dn = Make(AtomGateStackCriteriaVerdict.Pass, CodeTcNeutral, "36 格全零/缺席 = default TargetCriteria ta0(any) 恒真");
                dn.TargetsAffected = 0; return dn;
            }
            if (c.targetsAffected == 0)
            {
                // ta==0：原版 iVar17==0 立即 return 1；残格（friendlyUnits/includeMinions/conditionsFilter/filterSpecificCards/maxTargets/…）一概不读。
                var da = Make(AtomGateStackCriteriaVerdict.Pass, CodeTcAnyVacuous,
                    "targetsAffected=0(any)：FilterMethods 在读取任何筛选前 return 1（残格被忽略，天然恒真；不做条件判断）");
                da.TargetsAffected = 0; return da;
            }
            var df = Make(AtomGateStackCriteriaVerdict.Unsupported, CodeTcFiltered,
                "targetsAffected=" + c.targetsAffected + "≠0：需按原版 FilterMethods 逐格判候选 targetCard（ta10 15 步 AND / ta20 self 身份 / ta30 target 身份 / ta90 targetIfMeetsCriteria…），本版不开放 ⇒ 交旧路");
            df.TargetsAffected = c.targetsAffected; return df;
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  B · doNotStack（CardEffect.doNotStack +0x75）
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        /// 活动行 `logic.buff` 的 doNotStack 放行判定（只判合并策略位；其它旗标/取值选项/时限由既有 handler 解码器照旧核）。
        /// Pass：flag==0（中性，不关本闸事，走旧路）或 flag==1 ∧ buffType==1(addStats)（原版不合并+全额施加；既有 AddStatMod 从不合并 ⇒ 等价）。
        /// Unsupported：flag∉{0,1}、bt2/bt10、bt∉{1,2,10}（原版该 branch 不读该位，但本轮不放开其 handler）。
        /// </summary>
        public static AtomGateStackCriteriaDecision EvaluateDoNotStackBuff(CardAbilitiesTruth.BuffDto b)
        {
            var d = new AtomGateStackCriteriaDecision();
            if (b == null) { d.Verdict = AtomGateStackCriteriaVerdict.Unsupported; d.Code = CodeDnsBuffAbsent; d.Reason = "buff DTO 缺席"; return d; }
            d.BuffType = b.buffType; d.DoNotStack = b.doNotStack != 0;
            if (b.doNotStack == 0) { d.Verdict = AtomGateStackCriteriaVerdict.Pass; d.Code = CodeDnsNeutral; d.Reason = "doNotStack=0：未置位，按既有封闭形旧路（合并策略不归本闸）"; return d; }
            if (b.doNotStack != 1)
            {
                d.Verdict = AtomGateStackCriteriaVerdict.Unsupported; d.Code = CodeDnsBadValue; d.Reason = "doNotStack=" + b.doNotStack + "∉{0,1}（bool 域外值不猜）"; return d;
            }
            if (b.buffType == 1)
            {
                d.Verdict = AtomGateStackCriteriaVerdict.Pass; d.Code = CodeDnsBt1Separate;
                d.Reason = "bt1 addStats ∧ doNotStack=1：AddEffect.c:376 跳过合并、新记录 List.Add、增量照常全额施加；AddStatMod 从不合并按条独立 ⇒ 数值/摘除粒度均等价";
                return d;
            }
            if (b.buffType == 2 || b.buffType == 10)
            {
                d.Verdict = AtomGateStackCriteriaVerdict.Unsupported; d.Code = CodeDnsBt2Bt10;
                d.Reason = "bt" + b.buffType + " ∈{changeCost,changeAbilityCost} ∧ doNotStack=1：原版同为不合并独立记录，但费用原子/旧手牌账本轮未接该策略 ⇒ 不开放";
                return d;
            }
            d.Verdict = AtomGateStackCriteriaVerdict.Unsupported; d.Code = CodeDnsBranchUnread;
            d.Reason = "bt" + b.buffType + " 非 {1,2,10}：AddEffect 该分支从不读 +0x75 ⇒ 原版是休眠旗标（不否决、不生效）；但既有 AddTrait/其它 handler 仍以中性为封闭形，本轮不放开";
            return d;
        }

        /// <summary>行内 `logic.handBuff.cardEffect` 的 doNotStack 放行判定。原版 PlayerHand.AddHandEffect 无条件强制 cardEffect.doNotStack=1 再走 AddEffect（手牌路 bt2 独立记录）；
        /// 该路由旧 B07/B115 手牌账本承接，本轮不接本闸 ⇒ 只要 truth 非零就 Unsupported/notOpened；flag==0 视中性。</summary>
        public static AtomGateStackCriteriaDecision EvaluateDoNotStackHandBuff(CardAbilitiesTruth.HandBuffDto h)
        {
            var ce = h != null ? h.cardEffect : null;
            if (ce == null) return Make(AtomGateStackCriteriaVerdict.Unsupported, CodeDnsBuffAbsent, "handBuff.cardEffect 缺席");
            if (ce.doNotStack == 0) return Make(AtomGateStackCriteriaVerdict.Pass, CodeDnsNeutral, "handBuff.cardEffect.doNotStack=0：未置位；手牌路是否强制由既有旧账本口径决定，不关本闸");
            if (ce.doNotStack != 1) return Make(AtomGateStackCriteriaVerdict.Unsupported, CodeDnsBadValue, "handBuff.cardEffect.doNotStack=" + ce.doNotStack + "∉{0,1}");
            return Make(AtomGateStackCriteriaVerdict.Unsupported, CodeDnsHandForced,
                "handBuff.cardEffect.doNotStack=1（原版 AddHandEffect 仍无条件强制置 1 后走手牌 bt2 路）：旧手牌账本未接本闸 ⇒ 不开放");
        }

        /// <summary>一行（logic.buff + logic.handBuff.cardEffect）的行级放行判定：仅当两处都 Pass 才 Pass；任一 Unsupported ⇒ 取该 Unsupported；无 Reject 自然落点。</summary>
        public static AtomGateStackCriteriaDecision EvaluateRow(CardAbilitiesTruth.LogicDto lg)
        {
            if (lg == null) return Make(AtomGateStackCriteriaVerdict.Unsupported, CodeRowNull, "logic DTO 为 null");
            bool hasBuff = lg.buff != null && lg.buff.doNotStack != 0;
            bool hasHand = lg.handBuff != null && lg.handBuff.cardEffect != null && lg.handBuff.cardEffect.doNotStack != 0;
            if (!hasBuff && !hasHand) return Make(AtomGateStackCriteriaVerdict.Pass, CodeDnsNeutral, "本行 buff/handBuff.cardEffect 均未置 doNotStack（中性）");
            if (hasBuff)
            {
                var db = EvaluateDoNotStackBuff(lg.buff);
                if (!db.Passed) return db;
                if (!hasHand) return db;
            }
            if (hasHand)
            {
                var dh = EvaluateDoNotStackHandBuff(lg.handBuff);
                if (!dh.Passed) return dh;
                if (!hasBuff) return dh;
            }
            return Make(AtomGateStackCriteriaVerdict.Pass, CodeDnsBt1Separate, "buff bt1 doNotStack=1 放行；handBuff 未置位");
        }

        // ── 生产接线辅助（仅被 BuiltinAtoms 的 bt1 活动行解码调用）──────────────────────────────────────────────
        /// <summary>AtomCodex145BuffOtherFieldsZero 去掉 doNotStack 一格后的同一张旗标/文本/附魔中性表（供 doNotStack 已由本闸放行的 bt1 行继续严查其余旗标）。</summary>
        public static bool BuffOtherFieldsNeutralExceptDoNotStack(CardAbilitiesTruth.BuffDto b)
        {
            if (b == null) return false;
            return b.triggerEnchantAnim == 0 && b.extrinsic == 0 && b.extrinsicVariable == 0 && b.newRace == 0
                && b.permanentBuff == 0 && b.markOfChaosType == 0 && b.daemonHostType == 0 && b.mutationType == 0
                && string.IsNullOrEmpty(b.effectName) && string.IsNullOrEmpty(b.effectText)
                && (b.enchantment == null || (b.enchantment.m_FileID == 0 && b.enchantment.m_PathID == 0));
        }

        /// <summary>ForTest（Unity Editor 断言程序集不能访问 internal）：只读转交内置帧 criteria 严格中性口径，零写零 RNG。</summary>
        public static bool AtomGateCriteriaStrictNeutralForTest(CardAbilitiesTruth.CriteriaDto c) { return RuleCore.AtomRowComposerCriteriaStrictNeutral(c); }
    }
}
