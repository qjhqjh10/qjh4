// StructuredAbility_AtomComposer_BuiltinFrames.cs — 会话505 · 扩展内核内置入口帧：trigger0_tactic（普通打出的战术牌正文，truth trigger=0 ThisCardPlayed）
//
// 来源 = 会话504 V23 的整卡闸 / 运行期投影 / Synapse 让路，逐字迁移到 AtomRowEntryFrame 适配器：
//   · TryDecodeTruth（整卡形状，纯 truth）：卡级 + ability 级封闭闸（原样），行列表交内核 AtomComposerDecodeRowList（目标适配器 + 原子 handler 三态分派）。
//       Binding：Trigger=0、TriggerValue=0、AbilityIndex=0、RequiresPayment=false、PaymentAmount=0、Caster=OwnerSeat、ThisCard=None、ActingCard=None（战术牌不在场，ta30 预解传 null）。
//   · RuntimeProjectionWhy（只读 CardDef/CardDatabase/truth）：① 卡级 ② TriggerAbilityIndices ③ TriggerAbilityRowsOf(0) ④ 逐行 36 格 criteria / damage / heal(→handler 钩) / mana
//       ⑤ abilityBuffs 旁表（→handler 整卡钩）⑥ 逐行 summon ⑦ acting/level criteria/unitConditions 闸（评分 targetscore 元数据 +
//       会话506 起：role=target 条件行须与 truth targetCriteria.conditionsFilter/excludeCondition 投影逐行双向吻合）。检查项与顺序同 V23 + 该最小扩展。
//       原子相关列委托 handler：每行 truth 行调 step.Handler.RuntimeProjectionWhy（及 TargetAdapter.RuntimeProjectionWhy），逐行循环后调 AtomComposerRunCardProjectionHooks。
//   · PreExecutionGuard：chosen 带 Synapse ⇒ 打一条让路日志并返回 false（零计数零状态，让回旧复读路）。
//   · PreResolveTargets / TryPayGate / Dispatch：用 AtomRowEntryFrame 基类默认（内核通用预解 / no-op / 通用行执行器）。
//   · 不变量：ta30 由 AtomOnlyTaWhy(c,30) 严格判定；mute/休眠残键只入闸/投影不施加；0 RNG / 0 新存储 / 0 新到期器。
// ⛔ 线 C 新入口帧（trigger605 UseFaith / trigger600 UseSpiritStone / 关键词触发…）放自己的 Core 模块并注册进 LineC 槽；⛔ 不改本文件。
using System;
using System.Collections.Generic;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        /// <summary>内置入口帧注册（仅由内核初始化调用）。</summary>
        internal static void AtomComposerRegisterBuiltinFrames()
        {
            // M1-04：登记键仍为 trigger0_tactic / Order0（键集与顺序逐字不变），实现升级为唯一通用正文执行体 AtomThisCardPlayedFrame。
            // AtomTrigger0TacticFrame 留作只读兼容（旧 ForTest 直调与旧窄形路径委托）。
            AtomComposerRegisterEntryFrame(AtomThisCardPlayedFrame.Instance);
        }

        /// <summary>criteria 严格缺席：TruthCriteriaAbsent（36 格 + 两引用表）之外，BoardCriteria 自有标量与非嵌套 countCriteria 也必须全 0/缺席。⛔ 不能只用 TruthCriteriaAbsent：它按 36 格口径会忽略 playerTurn/countOptions/triggerIf/referenceValue。</summary>
        internal static bool AtomRowComposerCriteriaStrictNeutral(CardAbilitiesTruth.CriteriaDto c)
        {
            if (c == null) return true;
            if (!TruthCriteriaAbsent(c)) return false;
            if (c.playerTurn != 0 || c.countOptions != 0 || c.triggerIf != 0 || c.referenceValue != 0) return false;
            if (c.countCriteria != null && !TruthCriteriaAbsent(c.countCriteria.ToCriteriaDto())) return false;
            return true;
        }

        /// <summary>handBuff 严格中性：PilotTruthHandBuffNeutral（cardEffect 全 26 格 + uses/playersAffected）之外，其 targetCriteria 连同 BoardCriteria 自有标量/嵌套 countCriteria 也必须全缺席。</summary>
        internal static bool AtomRowComposerHandBuffNeutral(CardAbilitiesTruth.HandBuffDto h)
        {
            if (h == null) return true;
            if (!PilotTruthHandBuffNeutral(h)) return false;
            if (h.targetCriteria != null && !AtomRowComposerCriteriaStrictNeutral(h.targetCriteria)) return false;
            return true;
        }

        /// <summary>运行期能力条件行：只放行卡级 AI 评分 role=targetscore（ab=-3；TL45/UM42 有）。执行闸（target/acting/count/multi/mult）与 active/alt/其它卡级行一律视为漂移。</summary>
        static bool AtomRowComposerIsScoringMetadata(CardDef.ConditionSpec c)
        {
            if (c == null) return false;
            return c.Ability == -3 && string.Equals(c.Role, "targetscore", StringComparison.Ordinal);
        }

        /// <summary>原版 `UnitConditions` 枚举名（仅用于核对运行期 role=target 条件行的只读显示列 `Name`；数值→真伪见 `ConditionEval`，⚠️ 枚举名≠语义）。
        /// 唯一的名字来源 = 签名桩 `d:/2/Warpforge_code/Scripts/Assembly-CSharp/UnitConditions.cs`（与生成器 `load_unit_conditions_names` 同一份；CardDef.UnitConditionValues 同源）。未知值返回 null。</summary>
        static string AtomRowComposerUnitConditionName(int cond)
        {
            switch (cond)
            {
                case 0: return "none";
                case 10: return "canAttack";
                case 20: return "mightAttack";
                case 40: return "damaged";
                case 50: return "flying";
                case 100: return "protectedFromDamage";
                case 110: return "protectedFromAttackDamage";
                case 120: return "protectedFromDamageOrSurvivor";
                case 190: return "hasAbility";
                case 220: return "dealtKillDmg";
                case 221: return "diedThisTurn";
                case 222: return "diedSinceLastTurn";
                case 230: return "stealthAndNotDealtKillDmg";
                case 240: return "hasSecretOrder";
                case 241: return "hasUseSpiritStone";
                case 242: return "hasUseFaith";
                case 243: return "isPraying";
                case 244: return "hasArmour";
                case 245: return "hasAttackValues";
                case 250: return "hasQuests";
                case 260: return "costEqualToAvailableEnergy";
                case 270: return "isWarlordEquivalent";
                case 275: return "isWarlordOrVehicle";
                case 276: return "isBattlesuitOrVehicle";
                case 277: return "isInfrantryOrBeast";
                case 280: return "siege";
                case 290: return "bloodAngelsOrUltramarines";
                case 300: return "mutation";
                case 310: return "specialQuest";
                case 320: return "hasQuestCompleted";
                case 330: return "stealthOrWardOrDuplicitous";
                case 331: return "stealthOrCamouflage";
                case 340: return "onlyRemnants";
                case 341: return "canUseDuty";
                case 342: return "summonSickness";
                default: return null;
            }
        }

        /// <summary>truth 投影出的一条 role=target 运行期条件行（生成器 `condition_rows_of`：每个 ability 的 targetCriteria 记 (ab,-1)，每条 logic 的记 (ab,lg)；只落 conditionsFilter≠0 的格）。</summary>
        sealed class AtomRowExpectedTargetCondition
        {
            internal int Ability, Logic, Condition;
            internal bool Exclude;
            internal string Name;
        }

        static void AtomRowComposerCollectTargetConditions(CardAbilitiesTruth.CriteriaDto cr, int ai, int li, List<AtomRowExpectedTargetCondition> exp)
        {
            if (cr == null) return;
            int cond = cr.conditionsFilter;
            if (cond == 0) return;   // 生成器只对 mult/multi/avail/choice 落 cond=0 行；role=target 的 none 不落行（excludeCondition 单独置位也无可判条件值）
            exp.Add(new AtomRowExpectedTargetCondition { Ability = ai, Logic = li, Condition = cond, Exclude = cr.excludeCondition != 0, Name = AtomRowComposerUnitConditionName(cond) });
        }

        /// <summary>运行期 role="target" 条件行 ⇄ truth `targetCriteria.conditionsFilter/excludeCondition` 投影的双向逐行核对（只读；会话506 线 B · SOR75）。
        /// 口径 = 生成器 `condition_rows_of` + `CardDatabase.MapUnitConditions`：truth 每个非零 conditionsFilter 格（ability 级 lg=-1 与各 logic 级）恰投影一行
        /// { Ability=ai, Logic=li, Role="target", Condition=conditionsFilter, Name=枚举名, Exclude=excludeCondition!=0 }，其余格为默认 -1/null。
        /// 返回 null=逐行吻合；否则=漂移原因（缺行 / 多出行或重复 / 字段不符 / truth 中性却有运行期行）。评分元数据行不归本函数。</summary>
        internal static string AtomRowComposerRuntimeTargetConditionsWhy(CardAbilitiesTruth.CardDto tc, List<CardDef.ConditionSpec> runtimeTargets)
        {
            var exp = new List<AtomRowExpectedTargetCondition>();
            if (tc != null && tc.abilities != null)
            {
                for (int ai = 0; ai < tc.abilities.Length; ai++)
                {
                    var ab = tc.abilities[ai];
                    if (ab == null) continue;
                    AtomRowComposerCollectTargetConditions(ab.targetCriteria, ai, -1, exp);
                    if (ab.logic == null) continue;
                    for (int li = 0; li < ab.logic.Length; li++)
                    {
                        var lg = ab.logic[li];
                        if (lg == null) continue;
                        AtomRowComposerCollectTargetConditions(lg.targetCriteria, ai, li, exp);
                    }
                }
            }
            var rt = runtimeTargets ?? new List<CardDef.ConditionSpec>();
            var used = new bool[exp.Count];
            for (int k = 0; k < rt.Count; k++)
            {
                var r = rt[k];
                if (r == null) return "runtime role=target 条件集合[" + k + "] 为空";
                if (!string.Equals(r.Role, "target", StringComparison.Ordinal)) return "runtime unitConditions role=" + (r.Role ?? "null") + "≠target";
                int hit = -1;
                for (int e = 0; e < exp.Count; e++)
                {
                    if (used[e]) continue;
                    if (exp[e].Ability == r.Ability && exp[e].Logic == r.Logic) { hit = e; break; }
                }
                if (hit < 0)
                {
                    bool dupKey = false;
                    for (int e = 0; e < exp.Count; e++) if (exp[e].Ability == r.Ability && exp[e].Logic == r.Logic) { dupKey = true; break; }
                    return "runtime unitConditions[" + k + "] role=target (ability=" + r.Ability + " logic=" + r.Logic + " cond=" + r.Condition + " ex=" + (r.Exclude ? 1 : 0) + ") "
                        + (dupKey ? "重复多出（truth 投影每个 (ab,lg) 只落一行）" : "在 truth 投影中无对应格（truth 该 (ab,lg) 无 conditionsFilter 条件或不存在该行）")
                        + " ⇒ 疑执行闸漂移";
                }
                var x = exp[hit];
                string at = "runtime unitConditions[" + k + "] role=target (ability=" + r.Ability + " logic=" + r.Logic + ") ";
                if (r.Condition != x.Condition) return at + "Condition=" + r.Condition + "≠truth conditionsFilter " + x.Condition + " ⇒ 疑执行闸漂移";
                if (r.Exclude != x.Exclude) return at + "Exclude=" + (r.Exclude ? 1 : 0) + "≠truth excludeCondition 投影 " + (x.Exclude ? 1 : 0) + " ⇒ 疑执行闸漂移";
                if (x.Name == null) return at + "truth conditionsFilter=" + x.Condition + " 无权威 UnitConditions 枚举名可核 ⇒ 疑执行闸漂移";
                if (!string.Equals(r.Name, x.Name, StringComparison.Ordinal)) return at + "Name=" + (r.Name ?? "null") + "≠投影 " + x.Name + " ⇒ 疑执行闸漂移";
                if (r.CountOption != -1 || r.StatOption != -1 || r.ReferenceValue != -1)
                    return at + "非投影格 CountOption/StatOption/ReferenceValue=" + r.CountOption + "/" + r.StatOption + "/" + r.ReferenceValue + "≠默认 -1/-1/-1 ⇒ 疑执行闸漂移";
                if (r.CountSet != null || r.MultiplierSet != null || r.MultiSet != null || r.AvailSet != null || r.ChoiceSet != null)
                    return at + "role=target 行夹带 count/mult/multi/avail/choice 集合（投影应为 null）⇒ 疑执行闸漂移";
                used[hit] = true;
            }
            for (int e = 0; e < exp.Count; e++)
            {
                if (used[e]) continue;
                return "runtime unitConditions 缺 truth (ability=" + exp[e].Ability + " logic=" + exp[e].Logic + " role=target cond=" + exp[e].Condition + " ex=" + (exp[e].Exclude ? 1 : 0) + ") 投影行 ⇒ 疑执行闸漂移";
            }
            return null;
        }

        static AtomRowComposerRowPlan AtomBuiltinFrameFindStep(List<AtomRowComposerRowPlan> steps, int ai, int li)
        {
            for (int s = 0; s < steps.Count; s++) { var st = steps[s]; if (st != null && st.AbilityIndex == ai && st.LogicIndex == li) return st; }
            return null;
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  内置入口帧 · trigger0_tactic（Order 0；普通打出战术正文；恰 1 ability trigger0）
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        internal sealed class AtomTrigger0TacticFrame : AtomRowEntryFrame
        {
            internal static readonly AtomTrigger0TacticFrame Instance = new AtomTrigger0TacticFrame();
            AtomTrigger0TacticFrame() { }

            internal override string FrameKey { get { return AtomRowComposerFrameTrigger0Tactic; } }
            internal override int Order { get { return 0; } }
            internal override int TriggerKind { get { return 0; } }
            internal override bool RequiresPayment { get { return false; } }

            // ── 整卡形状校验（V23 AtomRowComposerDecodeTruth 的卡级/ability 级闸逐字迁入；行闸在 handler/适配器内）──────────────
            internal override bool TryDecodeTruth(CardDef card, CardAbilitiesTruth.CardDto tc, out AtomRowComposerPlan plan, out string why)
            {
                plan = null; why = null;
                if (card == null || string.IsNullOrEmpty(card.Id)) { why = "card 为空"; return false; }
                if (tc == null) { why = "truth 为空"; return false; }
                if (tc.cardType != 20) { why = "cardType=" + tc.cardType + "≠20(Tactic)"; return false; }
                if (tc.hasActiveAbility != 0 || tc.hasAlternativeAbility != 0) { why = "hasActiveAbility/hasAlternativeAbility 非零"; return false; }
                if (tc.keyword != 0) { why = "keyword=" + tc.keyword + "≠0"; return false; }
                if (tc.targeted != 0 && tc.targeted != 1) { why = "targeted=" + tc.targeted + "∉{0,1}"; return false; }
                if (tc.maxTargets != 0) { why = "maxTargets=" + tc.maxTargets + "≠0"; return false; }
                if (tc.cardTraits != null && tc.cardTraits.Length != 0) { why = "卡级 cardTraits 非空（静态特性层不归本 composer）"; return false; }
                var abils = tc.abilities;
                if (abils == null || abils.Length != 1 || abils[0] == null) { why = "整卡 abilities 不是恰 1 条"; return false; }
                var ab = abils[0];
                if (ab.trigger != 0 || ab.triggerValue != 0 || ab.priority != 0 || ab.abilityContext != 0 || ab.randomAbilityChoice != 0)
                { why = "ability 头 trigger/triggerValue/priority/abilityContext/randomAbilityChoice 非全零（只收普通打出 trigger0）"; return false; }
                // 🆕 会话511 · 闸 I：ability 级 targetCriteria 交独立闸（原版 CanTriggerAbility 第二道 FilterMethods(thisCard,targetCard,targetCard,ab+0x30)）：
                // 仅「中性/ta0 any 恒真」放行；ta≠0 筛选/棋盘标量污染/来源错位一律 Unsupported ⇒ 本帧 NotMine（零计数）。acting/board/multiCount 闸本版不动（仍严格中性）。
                var tcGate = AtomGateStackCriteria.EvaluateAbilityTargetCriteria(ab.targetCriteria);
                if (!AtomRowComposerCriteriaStrictNeutral(ab.actingCardCriteria) || !tcGate.Passed || !AtomRowComposerCriteriaStrictNeutral(ab.boardCriteria) || !AtomRowComposerCriteriaStrictNeutral(ab.multiCountCriteria))
                { why = "ability 级 acting/target/board/multiCount criteria 闸非缺席（含 BoardCriteria 自有标量/嵌套 countCriteria）" + (tcGate.Passed ? "" : "；targetCriteria 闸 I=" + tcGate.Code); return false; }
                var lgs = ab.logic;
                if (lgs == null || lgs.Length < 2) { why = "logic 行数<2（单行留给既有单原子 lane）"; return false; }
                string cid = tc.id ?? "?";
                string display = string.IsNullOrEmpty(tc.name) ? cid : tc.name;
                List<AtomRowComposerRowPlan> steps;
                if (!AtomComposerDecodeRowList(card, tc, 0, cid, display, out steps, out why) || steps == null) return false;
                if (steps.Count != lgs.Length) { why = "内部 steps 数≠truth 行数"; return false; }
                string cardName = string.IsNullOrEmpty(card.Name) ? (string.IsNullOrEmpty(tc.name) ? card.Id : tc.name) : card.Name;
                plan = new AtomRowComposerPlan
                {
                    CardId = card.Id, Name = cardName, Lane = AtomLaneRowComposer, FrameKey = FrameKey, Frame = this, Steps = steps, Truth = tc,
                    Binding = new AtomRowEntryBinding
                    {
                        Trigger = ab.trigger, TriggerValue = ab.triggerValue, AbilityIndex = 0, RequiresPayment = false, PaymentAmount = 0,
                        Caster = AtomRowActorSource.OwnerSeat, ThisCard = AtomRowActorSource.None, ActingCard = AtomRowActorSource.None,
                    },
                };
                return true;
            }

            // ── 运行期投影（V23 AtomRowComposerRuntimeProjectionWhy 逐字迁入；heal 列与 abilityBuffs 表交 handler 钩）──────────────
            internal override string RuntimeProjectionWhy(CardDef card, CardAbilitiesTruth.CardDto tc, AtomRowComposerPlan plan)
            {
                return RuntimeProjectionCore(card, tc, plan, false);
            }

            /// <summary>会话516 buffothers3b：同体只读审计，额外放行 ab=-3 的只读 UI/AI 元数据 role="nontarget"（卡级 nonTargetScoringCriteria 的 AI 评分条件）与 role="avail"
            /// （RawCardScript.targetsAvailableCounter(+0x298)；唯一消费者 BattleCardUI__ShowAvailableTargets = UI 可点目标提示）。先例 = TacticUtilityBulk / TacticCostChange 帧的私有 IsScoringMetadata。
            /// ⛔ 仅 BuffOthers3 帧显式走本入口；内置/其它旧 owner 的 RuntimeProjectionWhy 仍走 core(false)，口径逐字不变。</summary>
            internal static string RuntimeProjectionCoreForBuffOthers3(CardDef card, CardAbilitiesTruth.CardDto tc, AtomRowComposerPlan plan)
            {
                return RuntimeProjectionCore(card, tc, plan, true);
            }

            /// <summary>M1-04：唯一通用正文帧复用同一套只读运行期投影审计（口径同内置窄形 core(false)；逐行 handler/适配器钩子照常生效）。</summary>
            internal static string RuntimeProjectionCoreForUnified(CardDef card, CardAbilitiesTruth.CardDto tc, AtomRowComposerPlan plan)
            {
                return RuntimeProjectionCore(card, tc, plan, false);
            }

            static string RuntimeProjectionCore(CardDef card, CardAbilitiesTruth.CardDto tc, AtomRowComposerPlan plan, bool allowBuffOthers3AiMeta)
            {
                if (card == null || tc == null || tc.abilities == null || plan == null || plan.Steps == null) return "内部 truth/steps 为空";
                var steps = plan.Steps;
                if (tc.abilities.Length == 0 || tc.abilities[0] == null || tc.abilities[0].logic == null) return "内部 truth/steps 为空";
                if (steps.Count != tc.abilities[0].logic.Length) return "内部 steps 数≠truth 行数";
                // ① 卡级：卡种 / 目标旗 / 静态 trait
                if (card.CardType != 20 || card.IsUnit) return "runtime 卡种 cardType=" + card.CardType + " isUnit=" + card.IsUnit + " 与 truth 20/tactic 不一致";
                if (card.Targeted != tc.targeted) return "runtime Targeted=" + card.Targeted + "≠truth " + tc.targeted;
                if (!card.CardTraitsKnown || card.CardTraits == null) return "runtime cardTraits 未知";
                int expTraitCount = tc.cardTraits != null ? tc.cardTraits.Length : 0;
                if (card.CardTraits.Count != expTraitCount) return "runtime cardTraits 条数=" + card.CardTraits.Count + "≠truth " + expTraitCount;
                for (int i = 0; i < expTraitCount; i++)
                {
                    var tt = tc.cardTraits[i]; var rt = card.CardTraits[i];
                    if (tt == null || rt == null) return "runtime cardTraits[" + i + "] 空项";
                    if (!string.Equals(tt.name ?? "", rt.Name ?? "", StringComparison.OrdinalIgnoreCase)) return "runtime cardTraits[" + i + "] name=" + (rt.Name ?? "null") + "≠truth " + (tt.name ?? "null");
                    if (rt.Value != tt._traitValue) return "runtime cardTraits[" + i + "] value=" + rt.Value + "≠truth " + tt._traitValue;
                }
                // ② TriggerAbilityIndices 整卡逐行 = truth 全部 (Ab:Lg:Trigger:TriggerValue:Ca:Pa)
                var all = card.TriggerAbilityIndices;
                if (all == null) return "runtime TriggerAbilityIndices 未知（旧表）";
                var expIdx = new List<string>(8);
                for (int ai = 0; ai < tc.abilities.Length; ai++)
                {
                    var ab0 = tc.abilities[ai];
                    if (ab0 == null || ab0.logic == null) return "truth abilities[" + ai + "] 结构异常";
                    for (int li = 0; li < ab0.logic.Length; li++)
                    {
                        var lg0 = ab0.logic[li];
                        if (lg0 == null) return "truth abilities[" + ai + "].logic[" + li + "] 为 null";
                        expIdx.Add(ai + ":" + li + ":" + ab0.trigger + ":" + ab0.triggerValue + ":" + lg0.chosenAbility + ":" + lg0.playersAffected);
                    }
                }
                if (all.Length != expIdx.Count) return "runtime TriggerAbilityIndices 行数=" + all.Length + "≠truth " + expIdx.Count;
                for (int i = 0; i < expIdx.Count; i++)
                {
                    var ar = all[i];
                    if (ar == null) return "runtime TriggerAbilityIndices[" + i + "] 为空";
                    string sig = ar.Ab + ":" + ar.Lg + ":" + ar.Trigger + ":" + ar.TriggerValue + ":" + ar.Ca + ":" + ar.Pa;
                    if (!string.Equals(sig, expIdx[i], StringComparison.Ordinal)) return "runtime TriggerAbilityIndices[" + i + "]=" + sig + "≠truth " + expIdx[i];
                }
                // ③ TriggerAbilityRowsOf(0) = truth 全部 trigger0 行（本形状全部 trigger0）
                var rows = card.TriggerAbilityRowsOf(0);
                var expRows = new List<string>(8);
                for (int ai = 0; ai < tc.abilities.Length; ai++)
                {
                    var ab0 = tc.abilities[ai];
                    if (ab0.trigger != 0) continue;
                    for (int li = 0; li < ab0.logic.Length; li++)
                    {
                        var lg0 = ab0.logic[li];
                        expRows.Add(ai + ":" + li + ":" + ab0.trigger + ":" + ab0.triggerValue + ":" + lg0.chosenAbility + ":" + lg0.playersAffected);
                    }
                }
                if (rows == null || rows.Length != expRows.Count) return "runtime TriggerAbilityRowsOf(0) 行数=" + (rows == null ? "null" : rows.Length.ToString()) + "≠truth " + expRows.Count;
                for (int i = 0; i < expRows.Count; i++)
                {
                    var rr = rows[i];
                    if (rr == null) return "runtime TriggerAbilityRowsOf(0)[" + i + "] 为空";
                    string rsig = rr.Ab + ":" + rr.Lg + ":" + rr.Trigger + ":" + rr.TriggerValue + ":" + rr.Ca + ":" + rr.Pa;
                    if (!string.Equals(rsig, expRows[i], StringComparison.Ordinal)) return "runtime TriggerAbilityRowsOf(0)[" + i + "]=" + rsig + "≠truth " + expRows[i];
                }
                // ④ 36 格逐行 + damage/heal/mana 逐行（含 truth 之外不得多出行）
                if (!card.AbilityTargetCriteriaVersioned) return "runtime abilityTargetCriteria 未知（旧表）";
                if (!card.HasAbilityDamage || !card.HasAbilityHeal || !card.HasAbilityManaBuff || !card.HasAbilitySummon) return "runtime 载荷列未知（旧表）";
                // 🆕 会话509：旧早退闸 `AbilityManaBuffSole()!=null ⇒ Drift` 删除——合法的 ca60 buffMana 行运行期必有 abilityMana 投影（长度可恰为 1，如 DA41）。
                //   该列的核对全部下沉到下面逐行 `st.Handler.RuntimeManaProjectionWhy(pc)`（默认实现保持「非能量原子行 runtime mana 非空 ⇒ Drift」旧口径；
                //   LineA.BuffMana 覆盖为 truth⇔runtime 十一格逐格核对）＋ !truthHas 分支的「多出行」直判；非 ca60 卡逐字同旧行为。
                for (int ai = 0; ai <= tc.abilities.Length; ai++)
                {
                    for (int li = 0; li < 8; li++)
                    {
                        bool truthHas = ai < tc.abilities.Length && tc.abilities[ai] != null && tc.abilities[ai].logic != null && li < tc.abilities[ai].logic.Length && tc.abilities[ai].logic[li] != null;
                        var cs = card.AbilityTargetCriteriaAt(ai, li);
                        if (!truthHas)
                        {
                            // truth 无此行 ⇒ 运行期各列必须为空/不投影
                            if (cs != null) return "runtime 多出 abilityTargetCriteria(" + ai + "," + li + ")（truth 无此行）";
                            var rd0 = card.AbilityDamageAt(ai, li);
                            if (rd0 != null) return "runtime 多出 abilityDamage(" + ai + "," + li + ")（truth 无此行）";
                            var rh0 = card.AbilityHealAt(ai, li);
                            if (rh0 != null) return "runtime abilityHeal(" + ai + "," + li + ") 非空（truth 该行非 ca20 固定治疗读点）";
                            if (card.AbilityManaBuffAt(ai, li) != null) return "runtime abilityMana(" + ai + "," + li + ") 非空（truth 无能量载荷）";
                            continue;
                        }
                        string cw = AtomCodex145RuntimeCriteriaWhy(cs, tc.abilities[ai].logic[li].targetCriteria, ai, li);
                        if (cw != null) return cw;
                        // damage：truth 每行都有投影行（全零也落），逐格相等
                        var rd = card.AbilityDamageAt(ai, li);
                        var lgD = tc.abilities[ai].logic[li];
                        var d = lgD.damage;
                        int emin = d != null ? d.minDamage : 0, emax = d != null ? d.maxDamage : 0, etype = d != null ? d.damageType : 0, evo = d != null ? d.valueOptions : 0;
                        if (rd == null || rd.Ab != ai || rd.Lg != li || rd.Min != emin || rd.Max != emax || rd.Type != etype || rd.ValueOptions != evo)
                            return "runtime abilityDamage(" + ai + "," + li + ") 与 truth 投影不一致";
                        // heal：运行期 abilityHeal 只落 chosenAbility==20 且 heal 非零的行（ca30 休眠 heal 残键运行期不落行）→ handler 所有的行级投影钩
                        var st = AtomBuiltinFrameFindStep(steps, ai, li);
                        if (st == null || st.Handler == null) return "runtime 行(" + ai + "," + li + ") 无已绑定原子 handler";
                        var pc = new AtomRowProjectionContext { Card = card, Truth = tc, Plan = plan, Step = st, AbilityIndex = ai, LogicIndex = li };
                        string hp = st.Handler.RuntimeProjectionWhy(pc);
                        if (hp != null) return hp;
                        if (st.TargetAdapter != null) { string ap = st.TargetAdapter.RuntimeProjectionWhy(pc); if (ap != null) return ap; }
                        // 🆕 会话509：abilityMana 列交 handler 行级投影钩（旧直判 = 本钩默认实现；ca60 buffMana handler 认领自己的投影行并逐格核对）。
                        string mp = st.Handler.RuntimeManaProjectionWhy(pc);
                        if (mp != null) return mp;
                    }
                }
                // ⑤ abilityBuffs：truth 每行非中性 buff（含 ca20 休眠残键 / bt3 休眠属性残键携带者）在运行期旁表恰一行且逐格相等；只投影不施加 → handler 整卡投影钩（内置 AddStats 兼管）
                string bw = AtomComposerRunCardProjectionHooks(card, tc, plan);
                if (bw != null) return bw;
                // ⑥ 逐行 summon 投影（本形状全中性占位）
                for (int ai = 0; ai < tc.abilities.Length; ai++)
                {
                    var ab2 = tc.abilities[ai];
                    for (int li = 0; li < ab2.logic.Length; li++)
                    {
                        string sw = AtomSingleAddTraitRuntimeSummonWhy(card.AbilitySummonAt(ai, li), ab2.logic[li].summon, ai, li);
                        if (sw != null) return "v23 " + sw;
                    }
                }
                // ⑦ 闸列 / 条件：abilityActingCriteria & abilityLevelCriteria 必须为空；unitConditions 放行两类，其余一律漂移：
                //    · 卡级 AI 评分 targetscore 元数据（ab=-3 role=targetscore）：不参与规则结算，只读元数据放行（原口径）。
                //    · 🆕 会话506：role=target 的条件投影行（truth targetCriteria.conditionsFilter≠0 的运行期镜像；如 SOR75 lg1 cond243 isPraying）——
                //      必须与 truth 投影逐行双向吻合（缺行/多行/重复/字段不符/truth 中性却有运行期行 ⇒ 仍漂移）；⛔ 不是无条件放行所有 role=target。
                //      （执行语义仍由目标 Resolver 用 truth criteria 判；这里只核运行期 card.Conditions 未偏离 truth 投影。）
                if (!card.AbilityActingCriteriaVersioned || card.AbilityActingCriteriaRowCount != 0 || card.AbilityActingCriteriaAt(0) != null) return "runtime abilityActingCriteria 非空/未知";
                if (!card.AbilityLevelCriteriaVersioned || card.AbilityLevelCriteriaRowCount != 0 || card.AbilityLevelCriteriaAt(0) != null) return "runtime abilityLevelCriteria 非空/未知";
                if (!card.ConditionsVersioned || card.Conditions == null) return "runtime unitConditions 未知/空引用";
                var targetCondRows = new List<CardDef.ConditionSpec>();
                for (int i = 0; i < card.Conditions.Count; i++)
                {
                    var cnd = card.Conditions[i];
                    if (cnd == null) return "runtime unitConditions[" + i + "] 为空";
                    if (AtomRowComposerIsScoringMetadata(cnd)) continue;   // 卡级 AI 评分（ab=-3 role=targetscore）：不参与规则结算，只作只读元数据放行
                    // 会话516 buffothers3b：仅 BuffOthers3 帧放行的只读 AI 评分 / UI 可用目标元数据（ab=-3）：nontarget=卡级 nonTargetScoringCriteria；avail=targetsAvailableCounter(UI 提示)。
                    if (allowBuffOthers3AiMeta && cnd.Ability == -3 && (string.Equals(cnd.Role, "nontarget", StringComparison.Ordinal) || string.Equals(cnd.Role, "avail", StringComparison.Ordinal))) continue;
                    if (string.Equals(cnd.Role, "target", StringComparison.Ordinal)) { targetCondRows.Add(cnd); continue; }   // 执行闸投影行：下面按 truth 逐行核
                    return "runtime unitConditions[" + i + "] 非评分元数据行（ability=" + cnd.Ability + " logic=" + cnd.Logic + " role=" + (cnd.Role ?? "null") + " cond=" + cnd.Condition + "）⇒ 疑执行闸漂移";
                }
                string tcw = AtomRowComposerRuntimeTargetConditionsWhy(tc, targetCondRows);
                if (tcw != null) return tcw;
                return null;
            }

            // ── 执行前守卫：Synapse 让回旧复读路（与 v4/v6/v7/v21 同口径，计数与施加之前，零计数零状态）──────────────
            internal override bool PreExecutionGuard(AtomRowExecutionRequest req, AtomRowComposerPlan plan)
            {
                if (req == null || req.Ctx == null || plan == null) return false;
                var chosen = req.Chosen;
                if (chosen != null && chosen.Has(KeywordTable.Synapse))
                {
                    req.Ctx.Log("原子引擎[" + AtomRowComposerName + "]·" + plan.CardId + "：chosen 带突触（Synapse）⇒ 整卡不认领、让回旧复读路（零计数、零状态）");
                    return false;
                }
                return true;
            }

            // PreResolveTargets / TryPayGate / Dispatch：基类默认（内核 AtomComposerPreResolveTargetsByRow / no-op / AtomComposerDispatchRows）。
        }
    }
}
