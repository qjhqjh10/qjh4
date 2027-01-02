// StructuredAbility_AtomComposer_AtomCardEffectSelf.cs — 会话517 · 基础框架 Wave2 · 线 P-SELF · M2-02
//   全局通用原子 `CardEffect` 的自身通道（self）：普通战术 trigger0 正文里 ca40 buffSelf 的 bt1 属性增益 / bt3 特性增益。
//   它按 K 的 M1-04 接口登记进全局原子表（manifest 描述符 `atom.card_effect`，8 参构造 ⇒ UnifiedBodyAtoms=true / UnifiedBodyCore=false），
//   由唯一普通正文帧 `AtomThisCardPlayedFrame`（注册键 trigger0_tactic / Order0）经基类默认 PreResolveTargets → DispatchRows 调用。
//   ⛔ 本文件不建入口帧、不建目标适配器（复用既有 ta20_ca40_self）、不建计数/令牌/Dispatch、不写卡号白名单、不碰任何旧 lane 私有逻辑。
//   ⛔ 不读写旧帧 `TacticSelfBuff` 的私有载荷/计数/解码 helper；旧帧文件（StructuredAbility_AtomComposer_TacticSelfBuff.cs）源码留作回退，
//      manifest 不再登记 `frame.tactic_selfbuff`（Order -10 的 trigger0_tactic_selfbuff 帧及其旧 handler 一并退役）。
//
// ── 一个原子，多参数（为后续 bt2/bt4/bt8/bt12/bt15… 与其它作用域留统一入口）────────────────────────────────────────────
//   · handler Kind 恒为 "CardEffect"（全局唯一 CardEffect 入口）。
//   · 载荷 `AtomCardEffectPayload` = 通道 Channel（当前仅 Self；后续 buffOthers/手牌/站场/附魔… 同入口扩通道）
//     + BuffType（1 addStats / 3 addTrait；后续 bt2 改费、bt4 去特性、bt8 印记、bt12/15 附魔… 同入口扩参数分支）
//     + Expiry（永久 / untilEndOfTurn / untilPlayerTurnStart）+ 各 bt 自己的值（bt1 四属性/doNotStack/effectName；bt3 trait/traitValue/traitKey）
//     + 休眠残块审计列。ExecuteRow 只按 Channel 分派，再按 BuffType 调唯一原语；解码/执行/日志均为参数化表，不按卡号、不按族开壳。
//   · 后续扩面只需在本 handler 里加一个 Channel/BuffType 参数分支（或把同 Kind 的实现拆 partial 方法），不再新起原子家族/新帧。
//
// ── 形状（封闭形全部取自原版锚点 + live truth 实读；无卡号白名单）──────────────────────────────────────────────────────────
//   卡/时机头闸由唯一正文帧负责（cardType20 tactic、abilities[0] trigger0、无主动/替代、头全零…）；本 handler 只管行：
//     · chosenAbility == 40（ca40 buffSelf）。其它 ca → NotMine（不归 CardEffect-self）。
//     · buff 非中性（PilotTruthBuffNeutral=false）且 buffType∈{1,3}；其它 buffType（2/4/8/12/15/…）→ Rejected（未支持参数，整卡不认领）。
//     · 行修饰严格中性（LineCPaidRowModifiersWhy：playersAffected/furtherMultiplier/chanceOfHappening/checkIfCasterInPlay=0，multiplier 严格缺席）。
//     · 目标必须被全局适配器解为既有 `ta20_ca40_self`（载体=本次施放 chosen；LineCPaidSelfTargetWhy）。
//   bt1 addStats（原版 AbilityLogic__PlayAbility.c:1310-1376 锚点 A180 → AdjustCardEffect → AddEffect case1）：
//     · 固定 vo0、非负且至少一项>0 的增量（melee/range/armour/health）；负增量/全零/动态 vo/夹带 trait·cost·random·旗标/effectText/附魔引用 → Rejected。
//     · effectName 任意非空只是表现标签（CardEffectItem/GameStaticData 显示层读；规则层不读）→ 放行、只入日志。
//     · doNotStack=1 经既有闸 I `AtomGateStackCriteria.EvaluateDoNotStackBuff`（仅 bt1∧dns==1）放行：原版 AddEffect.c:376/436 跳过合并、新记录 List.Add、增量仍全额；
//       Scb 原语本就逐条独立施加 ⇒ 两次施放各加一次。bt1 dns=0 走原严格中性集合。
//     · 时限：AtomRowComposerDecodeExpiry 只收 永久 / untilEndOfTurn / untilPlayerTurnStart；其余时限或组合 → Rejected。
//     · 倍率：live truth trigger0 ca40 tactic 21 行全部 fm=0/multiplier 缺席 ⇒ 封闭形 fold=1；furtherMultiplier≠0 由行修饰闸拒认（不猜缩放）。
//   bt3 addTrait（原版 AbilityLogic__PlayAbility.c ca40 → AddEffect case3 锚点 A147/A186）：
//     · 已映射 trait>0（TbTraitKeyOfNumber）；数值词 tv>0 / 纯存在词 tv==0（TbIsValuedTrait）；其它 → Rejected。
//     · 四属性增量（melee/range/armour/health）是 case3 不读的休眠残键：只收非负常数、只记录（row.Dormant + payload），⛔ 不施加；负值/动态 vo/cost/random/旗标 → Rejected（沿用旧帧已过锚点语义）。
//     · 时限同 bt1（永久/EOT/PTS）；数值词写入层数 TbInternalValue(tv) 由原语决定。
//   · 休眠兄弟块（ca40 不读的 damage/heal/summon/handBuff/manaBuff）：按 M1-04 口径**只记录不拒认**——任何形状都记入载荷审计列/日志，
//     ⛔ ExecuteRow 不读不施加、不掷骰；旧 TacticSelfBuff 用 LineCPaidDormantResiduesWhy 对非封闭残形拒认，是旧分族帧的私有严格闸；新主路不继承该拒认
//     （真实 truth 15 张可解卡里这些兄弟块全为空，bt3 仅带休眠 armour+1，故对真实卡零行为差异）。
//
// ── 唯一原语（E 线 M1-06 已中性化到 RuleCore.Primitives_AddStats/AddTrait；⛔ 不另写加减/到期/合并算式）──────────────────────
//   bt1 永久 → ScbApplyAddStats(ctx, t, StatRow, fold:1, by)；bt1 EOT/PTS → TsbApplyAddStats(ctx, t, TimedRow, ec.Owner, ec.CastToken, by)；
//   bt3 → TbApplyTrait(ctx, t, TraitRow, ec.Owner, ec.SourceName, by)。
//
// ── 计数/令牌/调度（全部走 K 的统一执行上下文，⛔ 无自有静态计数）─────────────────────────────────────────────────────────
//   runs/steps/hits/declined/drift 与逐原子统计由基类 `AtomComposerDispatchRows` 记入 `AtomExecLedger` 的 kernel.v23 通道：
//   令牌 `atomv23:<CardId>#<seq>`（Tsb 的 Src 标签 B03W2|<CardId>|E|atomv23:<CardId>#<seq>）；逐原子 `CardEffect(runs/steps/hits/declined)`。
//   旧 `frame.tactic_selfbuff` 通道（atomtsb）随旧帧退役不再被内核写入；其旧 ForTest 只读投影仍在 AtomExecLedger 声明表里（值恒 0，除非旧帧 ForTest 直调）。
// =====================================================================================================================
using System;
using System.Collections.Generic;
using System.Text;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        internal const string AtomCardEffectKind = "CardEffect";
        internal const string AtomCardEffectLogRoot = "原子引擎[CardEffect]";

        /// <summary>CardEffect 的作用通道（当前仅自身 Self；后续 buffOthers / 手牌 / 站场等加枚举值，同一 handler 分派）。</summary>
        internal enum AtomCardEffectChannel { Self = 0 }

        /// <summary>CardEffect 通用载荷（只读值，不写回 truth/CardDef）。Dormant* 只作审计/日志，⛔ ExecuteRow 不施加。</summary>
        sealed class AtomCardEffectPayload : AtomRowPayload
        {
            internal AtomCardEffectChannel Channel;
            internal int BuffType;                 // 1 addStats, 3 addTrait（后续 bt2/bt4/bt8/bt12/bt15… 加分支）
            internal int Expiry;                   // TbPerm / TbUntilEndOfTurn / TbUntilPlayerTurnStart
            internal string EffectName;            // 仅表现标签（规则层不读）
            // ── bt1 ──
            internal int Melee, Ranged, Armour, Health, DoNotStack;
            internal StructuredStatCostBuffRow StatRow;     // 永久 → ScbApplyAddStats(fold:1)
            internal StructuredTimedStatBuffRow TimedRow;   // EOT/PTS → TsbApplyAddStats
            // ── bt3 ──
            internal int TraitNumber, TraitValue;
            internal string TraitKey;
            internal int DormantAttrMelee, DormantAttrRanged, DormantAttrArmour, DormantAttrHealth;   // bt3 内休眠属性残键（只记录不施加）
            internal StructuredTraitBuffRow TraitRow;       // → TbApplyTrait
            // ── 休眠兄弟块审计（ca40 不读；只记录，不施加、不拒认）──
            internal int DormantDamageMin, DormantDamageMax, DormantDamageType, DormantHealMin, DormantHealMax, DormantSummonCount, DormantHandBuff, DormantManaBuff;
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════════
        //  登记（仅由 manifest 描述符 atom.card_effect 在 Boot 内调用一次）：只登记 handler；⛔ 不登记帧/适配器
        // ════════════════════════════════════════════════════════════════════════════════════════════════════════
        internal static void RegisterRowComposerAtomCardEffect()
        {
            AtomComposerRegisterHandler(AtomCardEffectHandler.Instance);
        }

        /// <summary>只读：plan 是否含由全局 CardEffect handler 承担的步（供 BuiltinAtoms 的旧 v23-v13 休眠旁表钩精确让路；其它 plan 不受影响）。</summary>
        internal static bool AtomCardEffectPlanHasEffectStep(AtomRowComposerPlan plan)
        {
            if (plan == null || plan.Steps == null) return false;
            for (int i = 0; i < plan.Steps.Count; i++)
            {
                var st = plan.Steps[i];
                if (st != null && ReferenceEquals(st.Handler, AtomCardEffectHandler.Instance)) return true;
            }
            return false;
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════════
        //  解码（纯读；NotMine=不归本原子 / Accepted=载荷已填 / Rejected=归本原子但形状不在封闭形 ⇒ 整卡不认领）
        // ════════════════════════════════════════════════════════════════════════════════════════════════════════
        /// <summary>buff 旗标/文本/附魔引用中性闸（doNotStack 由调用方按闸 I 另行放行；effectName 是表现标签、不在此闸）。</summary>
        static bool AtomCardEffectBuffFieldsNeutralForName(CardAbilitiesTruth.BuffDto b, bool allowDoNotStack)
        {
            if (b == null) return false;
            if (b.triggerEnchantAnim != 0 || b.extrinsic != 0 || b.extrinsicVariable != 0 || b.newRace != 0) return false;
            if (b.permanentBuff != 0 || b.markOfChaosType != 0 || b.daemonHostType != 0 || b.mutationType != 0) return false;
            if (!allowDoNotStack && b.doNotStack != 0) return false;
            if (!string.IsNullOrEmpty(b.effectText)) return false;
            if (b.enchantment != null && (b.enchantment.m_FileID != 0 || b.enchantment.m_PathID != 0)) return false;
            return true;
        }

        /// <summary>bt1 addStats 参数解码（ca40 buffSelf 自身通道封闭形；与旧 TacticSelfBuff 已过锚点语义逐条等价，独立实现在新原子内）。返回 null=吻合。</summary>
        internal static string AtomCardEffectSelfDecodeAddStats(CardAbilitiesTruth.BuffDto b, out int melee, out int ranged, out int armour, out int health, out int expiry, out int doNotStack, out string effectName)
        {
            melee = ranged = armour = health = 0; expiry = TbPerm; doNotStack = 0; effectName = null;
            if (b == null) return "buff 缺席";
            if (b.buffType != 1) return "buffType=" + b.buffType + "≠1(addStats)";
            if (b.doNotStack != 0)
            {
                var dns = AtomGateStackCriteria.EvaluateDoNotStackBuff(b);
                if (!dns.Passed) return "bt1 doNotStack 闸未放行（" + dns.Code + "：" + dns.Reason + "）";
                if (!AtomCardEffectBuffFieldsNeutralForName(b, true)) return "bt1 夹带其它旗标/文本/附魔（effectName 以外的文本须空、permanentBuff/extrinsic/markOfChaos/… 须中性）";
                doNotStack = 1;
            }
            else if (!AtomCardEffectBuffFieldsNeutralForName(b, false)) return "bt1 夹带旗标/文本/附魔（doNotStack/permanentBuff/extrinsic/markOfChaos/…/effectText/enchantment 须全中性）";
            if (b.trait != 0 || b.traitValue != 0) return "bt1 活动行夹带 trait/traitValue";
            if (b.meleeAttackValueOptions != 0 || b.rangeAttackValueOptions != 0 || b.armourValueOptions != 0 || b.healthValueOptions != 0) return "bt1 动态取值选项≠0（只收固定值）";
            if (b.costChange != 0 || b.costValueOptions != 0 || b.randomValueChange != 0) return "bt1 夹带 cost/random";
            int ex; string ew = AtomRowComposerDecodeExpiry(b, out ex);
            if (ew != null) return "bt1 " + ew;
            expiry = ex;
            melee = b.meleeAttackChange; ranged = b.rangeAttackChange; armour = b.armourChange; health = b.healthChange;
            if (melee < 0 || ranged < 0 || armour < 0 || health < 0) return "bt1 负增量不归本原子（只收增益；live truth 无负增量形）";
            if (melee == 0 && ranged == 0 && armour == 0 && health == 0) return "bt1 全零增量";
            effectName = b.effectName;
            return null;
        }

        /// <summary>bt3 addTrait 参数解码（ca40 buffSelf 自身通道；已映射 trait、数值词/存在词、旗标/动态值/cost/random 中性、永久/EOT/PTS；四属性增量=休眠残键只记录）。返回 null=吻合。</summary>
        internal static string AtomCardEffectSelfDecodeAddTrait(CardAbilitiesTruth.BuffDto b, out int traitNumber, out int traitValue, out int expiry, out int dormantMelee, out int dormantRanged, out int dormantArmour, out int dormantHealth, out string effectName)
        {
            traitNumber = traitValue = 0; expiry = TbPerm; dormantMelee = dormantRanged = dormantArmour = dormantHealth = 0; effectName = null;
            if (b == null) return "buff 缺席";
            if (b.buffType != 3) return "buffType=" + b.buffType + "≠3(addTrait)";
            if (!AtomCardEffectBuffFieldsNeutralForName(b, false)) return "bt3 夹带旗标/文本/附魔（doNotStack/permanentBuff/extrinsic/markOfChaos/…/effectText/enchantment 须全中性）";
            if (b.meleeAttackValueOptions != 0 || b.rangeAttackValueOptions != 0 || b.armourValueOptions != 0 || b.healthValueOptions != 0) return "bt3 动态属性选项≠0（休眠属性残键只收固定常数）";
            if (b.costChange != 0 || b.costValueOptions != 0 || b.randomValueChange != 0) return "bt3 夹带 cost/random";
            int ex; string ew = AtomRowComposerDecodeExpiry(b, out ex);
            if (ew != null) return "bt3 " + ew;
            expiry = ex;
            int tn = b.trait, tv = b.traitValue;
            if (tn <= 0) return "bt3 trait=" + tn + "≤0";
            string key = TbTraitKeyOfNumber(tn);
            if (string.IsNullOrEmpty(key)) return "bt3 trait=" + tn + " 未映射（TbTraitKeyOfNumber=null）";
            if (TbIsValuedTrait(key)) { if (tv <= 0) return "bt3 数值词 " + key + "(" + tn + ") traitValue=" + tv + "≤0"; }
            else { if (tv != 0) return "bt3 纯存在词 " + key + "(" + tn + ") traitValue=" + tv + "≠0"; }
            int dm = b.meleeAttackChange, dr = b.rangeAttackChange, da = b.armourChange, dh = b.healthChange;
            if (dm < 0 || dr < 0 || da < 0 || dh < 0) return "bt3 休眠属性残键出现负增量（只收非负残键）";
            traitNumber = tn; traitValue = tv; dormantMelee = dm; dormantRanged = dr; dormantArmour = da; dormantHealth = dh;
            effectName = b.effectName;
            return null;
        }

        /// <summary>同行休眠兄弟块审计：ca40 只读 buffEffect，damage/heal/summon/handBuff/manaBuff 一律不读 ⇒ 只记数值，⛔ 不施加、⛔ 不作拒认理由。</summary>
        static void AtomCardEffectRecordDormantSiblings(CardAbilitiesTruth.LogicDto lg, AtomCardEffectPayload p)
        {
            if (lg == null || p == null) return;
            var d = lg.damage;
            if (d != null && !PilotTruthDamageNeutral(d)) { p.DormantDamageMin = d.minDamage; p.DormantDamageMax = d.maxDamage; p.DormantDamageType = d.damageType; }
            var h = lg.heal;
            if (h != null && !PilotTruthHealNeutral(h)) { p.DormantHealMin = h.minValue; p.DormantHealMax = h.maxValue; }
            var sm = lg.summon;
            if (sm != null && !PilotTruthSummonNeutral(sm)) p.DormantSummonCount = sm.unitsToSummon != null ? sm.unitsToSummon.Length : 0;
            if (lg.handBuff != null && !AtomRowComposerHandBuffNeutral(lg.handBuff)) p.DormantHandBuff = 1;
            if (lg.manaBuff != null && !PilotTruthManaNeutral(lg.manaBuff)) p.DormantManaBuff = 1;
        }

        /// <summary>ca40 buffSelf 行解码（CardEffect 自身通道）。dc/row 来自统一帧通用路径；纯读、零计数。</summary>
        static AtomRowDecodeOutcome AtomCardEffectDecodeSelfRow(AtomRowDecodeContext dc, AtomRowComposerRowPlan row, out string why)
        {
            why = null;
            var lg = row != null ? row.Logic : null;
            if (lg == null || dc == null || dc.Truth == null) return AtomRowDecodeOutcome.NotMine;
            if (lg.chosenAbility != 40) return AtomRowDecodeOutcome.NotMine;
            var b = lg.buff;
            // 无活性载荷 / 非 {bt1,bt3}：本原子尚不支持该参数（bt2/bt4/bt8/bt12/bt15/bt70…）⇒ NotMine（不是「归我但拒认」）。
            // 留给同一 CardEffect 入口以后扩参数分支 / 其它原子；当前无 handler 认领 ⇒ 统一帧整卡 DECLINE（零执行不半跑；旧诊断文案保持 generic「chosenAbility=40 不在已注册原子」）。
            if (b == null || PilotTruthBuffNeutral(b)) return AtomRowDecodeOutcome.NotMine;
            if (b.buffType != 1 && b.buffType != 3) return AtomRowDecodeOutcome.NotMine;
            string mw = LineCPaidRowModifiersWhy(row);
            if (mw != null) { why = "ca40 buffSelf CardEffect-self 行修饰/倍率非中性：" + mw; return AtomRowDecodeOutcome.Rejected; }
            CardAbilitiesTruth.CriteriaDto c;
            string tw = LineCPaidSelfTargetWhy(row, dc.Target, out c);
            if (tw != null) { why = "CardEffect-self " + tw; return AtomRowDecodeOutcome.Rejected; }
            string cid = dc.CardId ?? "?"; string display = string.IsNullOrEmpty(dc.DisplayName) ? cid : dc.DisplayName;
            if (b.buffType == 1)
            {
                int m, r, a, hp, ex, dns; string ename;
                string dw = AtomCardEffectSelfDecodeAddStats(b, out m, out r, out a, out hp, out ex, out dns, out ename);
                if (dw != null) { why = "ca40 buffSelf " + dw; return AtomRowDecodeOutcome.Rejected; }
                var payload = new AtomCardEffectPayload
                {
                    Channel = AtomCardEffectChannel.Self, BuffType = 1, Expiry = ex, EffectName = ename,
                    Melee = m, Ranged = r, Armour = a, Health = hp, DoNotStack = dns,
                };
                AtomCardEffectRecordDormantSiblings(lg, payload);
                if (ex == TbPerm)
                {
                    payload.StatRow = new StructuredStatCostBuffRow
                    {
                        CardId = cid, TriggerNumber = 0, Keyword = null, Ca = 40, Pa = 0, Melee = m, Ranged = r, Armour = a, Health = hp,
                        Ta = 20, FriendlyUnits = c.friendlyUnits, EnemyUnits = c.enemyUnits, IncludeHero = c.includeHero, IncludeMinions = c.includeMinions, IncludeSelf = c.includeSelf,
                        KeywordFilter = c.keywordFilter, TraitsFilter = c.traitsFilter,
                    };
                }
                else
                {
                    payload.TimedRow = new StructuredTimedStatBuffRow
                    {
                        CardId = cid, Name = display, Tactic = true, Keyword = null, TriggerNumber = 0, Ca = 40, Pa = 0, Melee = m, Ranged = r, Armour = a, Health = hp,
                        Expiry = ex == TbUntilEndOfTurn ? TtbUntilEndOfTurn : TtbUntilPlayerTurnStart,
                        Ta = 20, FriendlyUnits = c.friendlyUnits, EnemyUnits = c.enemyUnits, IncludeHero = c.includeHero, IncludeMinions = c.includeMinions, IncludeSelf = c.includeSelf,
                        KeywordFilter = c.keywordFilter, TraitsFilter = c.traitsFilter,
                    };
                }
                row.Payload = payload;
                return AtomRowDecodeOutcome.Accepted;
            }
            else
            {
                int tn, tv, ex, dm, dr, da, dh; string ename;
                string dw = AtomCardEffectSelfDecodeAddTrait(b, out tn, out tv, out ex, out dm, out dr, out da, out dh, out ename);
                if (dw != null) { why = "ca40 buffSelf " + dw; return AtomRowDecodeOutcome.Rejected; }
                string key = TbTraitKeyOfNumber(tn);
                var payload = new AtomCardEffectPayload
                {
                    Channel = AtomCardEffectChannel.Self, BuffType = 3, Expiry = ex, EffectName = ename,
                    TraitNumber = tn, TraitValue = tv, TraitKey = key,
                    DormantAttrMelee = dm, DormantAttrRanged = dr, DormantAttrArmour = da, DormantAttrHealth = dh,
                    TraitRow = new StructuredTraitBuffRow
                    {
                        CardId = cid, Name = display, Tactic = true, Keyword = null, TriggerNumber = 0, Ca = 40, Pa = 0, TraitNumber = tn, TraitValue = tv, Expiry = ex,
                        Ta = 20, FriendlyUnits = c.friendlyUnits, EnemyUnits = c.enemyUnits, IncludeHero = c.includeHero, IncludeMinions = c.includeMinions, IncludeSelf = c.includeSelf,
                        KeywordFilter = c.keywordFilter, TraitsFilter = c.traitsFilter, ExcludeTrait = c.excludeTrait, MaxTargets = c.maxTargets, TargetSelectMethod = c.targetSelectMethod,
                    },
                };
                AtomCardEffectRecordDormantSiblings(lg, payload);
                // 休眠残键只入审计（同旧帧快照口径：row.Dormant 记 bt3 活动载荷 + bt3 内休眠属性增量）；⛔ ExecuteRow 不读 row.Dormant。
                var d = row.Dormant;
                d.BuffType = 3; d.BuffTrait = tn; d.BuffTraitValue = tv; d.BuffMelee = dm; d.BuffRanged = dr; d.BuffArmour = da; d.BuffHealth = dh; d.BuffExpiry = ex;
                if (payload.DormantHealMin != 0 || payload.DormantHealMax != 0) d.HealAmount = payload.DormantHealMax != 0 ? payload.DormantHealMax : payload.DormantHealMin;
                row.Payload = payload;
                return AtomRowDecodeOutcome.Accepted;
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════════
        //  全局通用原子 handler · CardEffect（Kind="CardEffect"；当前实现自身通道 Self）
        // ════════════════════════════════════════════════════════════════════════════════════════════════════════
        internal sealed class AtomCardEffectHandler : AtomRowHandler
        {
            internal static readonly AtomCardEffectHandler Instance = new AtomCardEffectHandler();
            AtomCardEffectHandler() { }

            internal override string Kind { get { return AtomCardEffectKind; } }

            internal override AtomRowDecodeOutcome TryDecodeRow(AtomRowDecodeContext dc, AtomRowComposerRowPlan row, out string why)
            {
                return AtomCardEffectDecodeSelfRow(dc, row, out why);
            }

            /// <summary>行级运行期投影（只读）：truth 行本身必须仍是本原子可解的 ca40 封闭形，且载荷各值与 truth 一致；abilityHeal 列须空。</summary>
            internal override string RuntimeProjectionWhy(AtomRowProjectionContext pc)
            {
                if (pc == null || pc.Card == null || pc.Truth == null) return "CardEffect 运行期投影上下文为空";
                string hw = AtomBuiltinRuntimeRowHealColumnWhy(pc.Card, pc.Truth, pc.AbilityIndex, pc.LogicIndex);
                if (hw != null) return hw;
                var st = pc.Step;
                var p = st != null ? st.Payload as AtomCardEffectPayload : null;
                if (p == null) return "CardEffect 运行期投影：行载荷缺失/类型不符";
                if (p.Channel != AtomCardEffectChannel.Self) return "CardEffect 运行期投影：通道 " + p.Channel + " 未被本投影覆盖";
                var tc = pc.Truth;
                if (tc.abilities == null || pc.AbilityIndex < 0 || pc.AbilityIndex >= tc.abilities.Length || tc.abilities[pc.AbilityIndex] == null) return "CardEffect 运行期投影：truth ability[" + pc.AbilityIndex + "] 缺失";
                var ab = tc.abilities[pc.AbilityIndex];
                if (ab.logic == null || pc.LogicIndex < 0 || pc.LogicIndex >= ab.logic.Length || ab.logic[pc.LogicIndex] == null) return "CardEffect 运行期投影：truth logic[" + pc.LogicIndex + "] 缺失";
                var lg = ab.logic[pc.LogicIndex]; var b = lg.buff;
                if (lg.chosenAbility != 40 || b == null || PilotTruthBuffNeutral(b)) return "CardEffect 运行期投影：truth 行不再是 ca40 活性 buffSelf";
                if (b.buffType != p.BuffType) return "CardEffect 运行期投影：buffType truth=" + b.buffType + " ≠ 载荷=" + p.BuffType;
                if (p.BuffType == 1)
                {
                    int m, r, a, hp, ex, dns; string ename;
                    string dw = AtomCardEffectSelfDecodeAddStats(b, out m, out r, out a, out hp, out ex, out dns, out ename);
                    if (dw != null) return "CardEffect 运行期投影：truth bt1 已漂移（" + dw + "）";
                    if (m != p.Melee || r != p.Ranged || a != p.Armour || hp != p.Health || ex != p.Expiry || dns != p.DoNotStack) return "CardEffect 运行期投影：bt1 增量/时限/doNotStack 与 truth 不一致";
                    return null;
                }
                if (p.BuffType == 3)
                {
                    int tn, tv, ex, dm, dr, da, dh; string ename;
                    string dw = AtomCardEffectSelfDecodeAddTrait(b, out tn, out tv, out ex, out dm, out dr, out da, out dh, out ename);
                    if (dw != null) return "CardEffect 运行期投影：truth bt3 已漂移（" + dw + "）";
                    if (tn != p.TraitNumber || tv != p.TraitValue || ex != p.Expiry || dm != p.DormantAttrMelee || dr != p.DormantAttrRanged || da != p.DormantAttrArmour || dh != p.DormantAttrHealth) return "CardEffect 运行期投影：bt3 trait/时限/休眠属性残键与 truth 不一致";
                    return null;
                }
                return "CardEffect 运行期投影：buffType=" + p.BuffType + " 未支持";
            }

            /// <summary>整卡级运行期投影（只读；仅 M1-04 通用接管路径且本卡 plan 含 CardEffect 步时生效）：
            /// 对每条归 CardEffect 的 truth 行核对运行期 `abilityBuffs` 机械旁表（CardDatabase.AbilityBuffsOf）恰在 (ab0,lg_i) 有一行且逐格一致。
            /// effectName/effectText 是表现文本（AbilityBuffSpec 机械旁表不落这两列），不参与规则/不比较；旧 v23-v13 把活性 bt1/bt3 误当休眠残键的
            /// 「休眠 buff 行不得带表现/文本载荷」审计对通用路径不适用（见 BuiltinAtoms.RuntimeCardProjectionWhy 的一行通用路径让路）。</summary>
            internal override string RuntimeCardProjectionWhy(AtomRowCardProjectionContext pc)
            {
                if (pc == null || pc.Plan == null || !pc.Plan.UnifiedGenericPath) return null;      // 旧窄形/其它路径不归本钩子
                if (pc.Card == null || pc.Truth == null || pc.Plan.Steps == null) return null;
                bool mine = false;
                for (int i = 0; i < pc.Plan.Steps.Count; i++) { var st = pc.Plan.Steps[i]; if (st != null && ReferenceEquals(st.Handler, AtomCardEffectHandler.Instance)) { mine = true; break; } }
                if (!mine) return null;                                                              // 其它新原子的 plan 由它们自己的钩子负责
                var tc = pc.Truth;
                if (tc.abilities == null || tc.abilities.Length == 0 || tc.abilities[0] == null || tc.abilities[0].logic == null) return "CardEffect 整卡投影：truth abilities[0].logic 为空";
                var lgs = tc.abilities[0].logic;
                var rows = CardDatabase.AbilityBuffsOf(pc.Card);
                if (rows == null) return "CardEffect 整卡投影：runtime abilityBuffs 未知（无卡表/旁表行）";
                for (int i = 0; i < pc.Plan.Steps.Count && i < lgs.Length; i++)
                {
                    var st = pc.Plan.Steps[i];
                    if (st == null || !ReferenceEquals(st.Handler, AtomCardEffectHandler.Instance)) continue;
                    var lg = lgs[i]; var b = lg != null ? lg.buff : null;
                    if (lg == null || lg.chosenAbility != 40 || b == null) return "CardEffect 整卡投影：runtime 行(0," + i + ") truth 不再是 ca40 活性 buff";
                    CardDatabase.AbilityBuffSpec hit = null;
                    for (int k = 0; k < rows.Count; k++) { var r = rows[k]; if (r != null && !r.IsHandBuff && r.Ab == 0 && r.Lg == i) { hit = r; break; } }
                    if (hit == null) return "CardEffect 整卡投影：runtime abilityBuffs 缺 truth(0," + i + ")";
                    string bw = AtomCardEffectRuntimeBuffRowWhy(hit, b, 0, i);
                    if (bw != null) return bw;
                }
                return null;
            }

            internal override int ExecuteRow(AtomRowExecuteContext ec)
            {
                if (ec == null || ec.Step == null) return 0;
                var p = ec.Step.Payload as AtomCardEffectPayload;
                if (p == null) return 0;
                switch (p.Channel)
                {
                    case AtomCardEffectChannel.Self: return AtomCardEffectExecuteSelf(ec, p);
                    default: return 0;
                }
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════════
        //  执行 · 自身通道（只调唯一原语；逐目标一致；休眠残块只进日志不施加）
        // ════════════════════════════════════════════════════════════════════════════════════════════════════════
        static int AtomCardEffectExecuteSelf(AtomRowExecuteContext ec, AtomCardEffectPayload p)
        {
            var ctx = ec.Ctx; var targets = ec.Targets; string by = ec.By;
            int stepHits = 0;
            if (p.BuffType == 1)
            {
                bool timed = p.Expiry != TbPerm;
                string expiryLabel = p.Expiry == TbUntilEndOfTurn ? "untilEndOfTurn(本回合末撤)" : (p.Expiry == TbUntilPlayerTurnStart ? "untilPlayerTurnStart(施放者下个回合开始撤)" : "永久");
                if (targets != null) for (int k = 0; k < targets.Count; k++)
                {
                    var t = targets[k];
                    if (t == null) continue;
                    int atk0 = t.Attack, rng0 = t.RangedAttack, arm0 = t.Armor, hp0 = t.Health, mhp0 = t.MaxHealth;
                    int tb0 = t.TempBuffs != null ? t.TempBuffs.Count : -1;
                    // 唯一原语：永久 ScbApplyAddStats(fold:1) / 限时 TsbApplyAddStats(owner, 本次统一令牌)；⛔ 不另写加减算式。
                    bool ok = timed ? TsbApplyAddStats(ctx, t, p.TimedRow, ec.Owner, ec.CastToken, by) : ScbApplyAddStats(ctx, t, p.StatRow, 1, by);
                    int tb1 = t.TempBuffs != null ? t.TempBuffs.Count : -1;
                    if (ok) stepHits++;
                    ctx.Log(by + "：「" + (t.Name ?? "?") + "」 CardEffect[self] ca40 buffSelf(trigger0) " + expiryLabel + " addStats(1) melee+" + p.Melee + " ranged+" + p.Ranged + " armour+" + p.Armour + " health+" + p.Health
                        + (p.DoNotStack != 0 ? " doNotStack=1(独立记录，全长施加)" : "") + " ⇒ " + (ok ? "已施加" : "未施加（已死/残骸/无可变属性等）") + " atk " + atk0 + "→" + t.Attack + " rng " + rng0 + "→" + t.RangedAttack + " arm " + arm0 + "→" + t.Armor
                        + " hp " + hp0 + "/" + mhp0 + "→" + t.Health + "/" + t.MaxHealth + (timed ? " TempBuffs " + tb0 + "→" + tb1 + " src=" + ec.CastToken : " 永久无 TempBuff")
                        + "（唯一原语 " + (timed ? "TsbApplyAddStats" : "ScbApplyAddStats") + "；effectName=" + (string.IsNullOrEmpty(p.EffectName) ? "<空>" : p.EffectName) + " 仅表现标签不参与规则；休眠残块只记录/不施加[dormantDamage=" + p.DormantDamageMin + ".." + p.DormantDamageMax + " type=" + p.DormantDamageType + " dormantHeal=" + p.DormantHealMin + ".." + p.DormantHealMax + " dormantSummon=" + p.DormantSummonCount + " dormantHand=" + p.DormantHandBuff + " dormantMana=" + p.DormantManaBuff + "]）");
                }
                ctx.Log(by + "：CardEffect[self] ca40 buffSelf trigger0 " + expiryLabel + " addStats(1)（固定值 fold=1 · ta20_ca40_self=载体 · 休眠残块只记录不施加）⇒ 目标 " + (targets != null ? targets.Count : 0) + " 个 · 成功 " + stepHits + "；计数[" + AtomRowComposerCountersText() + "]");
                return stepHits;
            }
            if (p.BuffType == 3)
            {
                string keyword = p.TraitKey ?? TbTraitKeyOfNumber(p.TraitNumber) ?? "?";
                int writeVal = TbInternalValue(p.TraitValue);
                int timingBits = TbTimingBits(p.Expiry);
                bool timed = p.Expiry != TbPerm;
                string expiryLabel = p.Expiry == TbUntilEndOfTurn ? "untilEndOfTurn(本回合末撤)" : (p.Expiry == TbUntilPlayerTurnStart ? "untilPlayerTurnStart(施放者下个回合开始撤)" : "永久");
                if (targets != null) for (int k = 0; k < targets.Count; k++)
                {
                    var t = targets[k];
                    if (t == null) continue;
                    int kv0 = t.KwValue(keyword), tb0 = t.TempBuffs != null ? t.TempBuffs.Count : -1;
                    // 唯一原语：TbApplyTrait（永久/限时到期机、记录合并、拒收全在原语内）。
                    bool ok = TbApplyTrait(ctx, t, p.TraitRow, ec.Owner, ec.SourceName, by);
                    int kv1 = t.KwValue(keyword), tb1 = t.TempBuffs != null ? t.TempBuffs.Count : -1;
                    if (ok) stepHits++;
                    ctx.Log(by + "：「" + (t.Name ?? "?") + "」 CardEffect[self] ca40 buffSelf(trigger0) addTrait(3) " + keyword + "(" + p.TraitNumber + ") traitValue=" + p.TraitValue + "（写入层数 " + writeVal + "）" + expiryLabel
                        + " ⇒ " + (ok ? "已施加" : "未施加（已死/残骸/拒收等）") + " KwValue " + kv0 + "→" + kv1 + (timed ? " 限时TempBuff " + tb0 + "→" + tb1 + " timingBits=" + timingBits : " 永久无 TempBuff")
                        + "（唯一原语 TbApplyTrait；ta20_ca40_self=载体；effectName=" + (string.IsNullOrEmpty(p.EffectName) ? "<空>" : p.EffectName) + " 仅表现标签不参与规则；休眠残块只记录/不施加[dormant attr m=" + p.DormantAttrMelee + " r=" + p.DormantAttrRanged + " a=" + p.DormantAttrArmour + " h=" + p.DormantAttrHealth + " damage=" + p.DormantDamageMin + ".." + p.DormantDamageMax + " type=" + p.DormantDamageType + " heal=" + p.DormantHealMin + ".." + p.DormantHealMax + " summon=" + p.DormantSummonCount + " dormantHand=" + p.DormantHandBuff + " dormantMana=" + p.DormantManaBuff + "]）");
                }
                ctx.Log(by + "：CardEffect[self] ca40 buffSelf trigger0 " + expiryLabel + " addTrait(3) " + keyword + "(" + p.TraitNumber + ") traitValue=" + p.TraitValue + "（写入层数 " + writeVal + " · ta20_ca40_self · 休眠残块只记录不施加）⇒ 目标 " + (targets != null ? targets.Count : 0) + " 个 · 成功 " + stepHits + "；计数[" + AtomRowComposerCountersText() + "]");
                return stepHits;
            }
            return 0;
        }

        /// <summary>通用路径整卡投影：运行期 abilityBuffs 机械行 ⇄ truth buff 逐格（只比机械列；effectName/effectText 为表现文本不落机械旁表、不比）。返回 null=吻合。</summary>
        static string AtomCardEffectRuntimeBuffRowWhy(CardDatabase.AbilityBuffSpec r, CardAbilitiesTruth.BuffDto b, int ai, int li)
        {
            string at = "CardEffect 整卡投影：runtime abilityBuffs(" + ai + "," + li + ") ";
            if (r == null || b == null) return at + "映射缺失";
            if (r.Ab != ai || r.Lg != li || r.IsHandBuff) return at + "Ab/Lg/hand 标记不符";
            if (r.BuffType != b.buffType) return at + "buffType truth=" + b.buffType + " ≠ runtime=" + r.BuffType;
            if (r.Trait != b.trait || r.TraitValue != b.traitValue || r.NewRace != b.newRace) return at + "trait/traitValue/newRace 与 truth 不一致";
            if (r.MeleeAttackChange != b.meleeAttackChange || r.MeleeAttackValueOptions != b.meleeAttackValueOptions || r.RangeAttackChange != b.rangeAttackChange || r.RangeAttackValueOptions != b.rangeAttackValueOptions) return at + "melee/range 与 truth 不一致";
            if (r.ArmourChange != b.armourChange || r.ArmourValueOptions != b.armourValueOptions || r.HealthChange != b.healthChange || r.HealthValueOptions != b.healthValueOptions) return at + "armour/health 与 truth 不一致";
            if (r.CostChange != b.costChange || r.CostValueOptions != b.costValueOptions || r.RandomValueChange != b.randomValueChange) return at + "cost/random 与 truth 不一致";
            if (r.PermanentBuff != b.permanentBuff || r.DoNotStack != b.doNotStack || r.MarkOfChaosType != b.markOfChaosType || r.DaemonHostType != b.daemonHostType || r.MutationType != b.mutationType) return at + "旗标与 truth 不一致";
            if (r.Extrinsic != b.extrinsic || r.ExtrinsicVariable != b.extrinsicVariable) return at + "extrinsic 与 truth 不一致";
            if (r.UntilEndOfTurn != b.untilEndOfTurn || r.UntilPlayerTurnStart != b.untilPlayerTurnStart || r.UntilEnemyTurnStart != b.untilEnemyTurnStart || r.UntilFollowingPlayerTurnStart != b.untilFollowingPlayerTurnStart || r.UntilNextAttack != b.untilNextAttack) return at + "until* 与 truth 不一致";
            if (!string.IsNullOrEmpty(r.EnchantmentId) || r.EnchantmentPathId != 0) return at + "夹带附魔引用";
            return null;
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════════
        //  ForTest（仅供 B577/诊断驱动真实统一正文帧；⛔ 生产路径不调用、不改变任何形状闸/原语/计数口径）
        //    · AtomCardEffectDecodeGenericForTest：用同一统一帧 AtomThisCardPlayedFrame 对给定 truth DTO 通用路径解码，返回只读描述。
        //    · AtomCardEffectTryExecuteUnifiedForTest：同帧 TryDecodeTruth →（仅通用路径）逐行只读投影钩 → PreExecutionGuard → PreResolveTargets → TryPayGate → Dispatch。
        //      与生产 AtomComposerExecuteTactic 的唯一差别：不调用整卡 `AtomComposerRunCardProjectionHooks`（内置 AddStats 的 abilityBuffs 旁表审计要 runtime 卡表行；
        //      合成 DTO 夹具无卡表行，与旧 B556 TryExecuteForTest 同属 L1 实现级驱动）。真实 truth 卡的执行一律走生产入口 StructuredAtomTryExecuteTacticForTest，不经本门。
        // ════════════════════════════════════════════════════════════════════════════════════════════════════════
        /// <summary>ForTest：纯解码描述。返回 "OK|frame|kind+kind|targets:shape+shape" 或 "DECLINE|理由"。不计数、不投影、不执行。</summary>
        public static string AtomCardEffectDecodeGenericForTest(CardDef card, CardAbilitiesTruth.CardDto tc)
        {
            if (card == null || tc == null) return "DECLINE|card/truth 为空";
            AtomComposerEnsureKernel();
            var frame = AtomThisCardPlayedFrame.Instance;
            AtomRowComposerPlan plan; string why;
            // 直接问通用接管路径（TryDecodeTruthGeneric）：报通用路径自己的拒因（不被旧窄形 why 覆盖），也不受旧窄形「logic≥2 且全员可解即接管」截胡。
            if (!frame.TryDecodeTruthGeneric(card, tc, out plan, out why) || plan == null) return "DECLINE|" + (why ?? "?");
            var k = new StringBuilder(); var t = new StringBuilder(); var sg = new StringBuilder();
            for (int i = 0; i < plan.Steps.Count; i++)
            {
                if (i > 0) { k.Append('+'); t.Append('+'); sg.Append('+'); }
                var st = plan.Steps[i];
                k.Append(AtomExecAtomKindOf(st));
                t.Append(st.Target != null ? st.Target.Shape : "?");
                sg.Append(st.TargetAdapter != null ? st.TargetAdapter.GetType().Name : "?");
            }
            return "OK|" + plan.FrameKey + "|" + (plan.UnifiedGenericPath ? "generic" : "legacy") + "|" + k + "|targets:" + t + "|adapters:" + sg;
        }

        /// <summary>ForTest：用真实统一正文帧驱动给定 truth DTO（含合成 DTO）整卡执行；只收通用路径 plan（旧窄形/其它帧认领一律 false 不执行）。</summary>
        public static bool AtomCardEffectTryExecuteUnifiedForTest(BattleContext ctx, int owner, CardDef card, CardAbilitiesTruth.CardDto tc, UnitState chosen, out int fired)
        {
            fired = 0;
            if (ctx == null || card == null || tc == null || owner < 0 || owner > 1) return false;
            AtomComposerEnsureKernel();
            var frame = AtomThisCardPlayedFrame.Instance;
            AtomRowComposerPlan plan; string why;
            // 直接问通用接管路径（与生产 TryDecodeTruth 的路径②同一实现/同一注册表；合成夹具不经路径①旧窄形，避免 logic≥2 合成形被旧窄形用 LineC 原子截胡）。
            if (!frame.TryDecodeTruthGeneric(card, tc, out plan, out why) || plan == null) return false;
            if (!plan.UnifiedGenericPath || plan.Frame == null) return false;      // ⛔ 本 ForTest 只驱动 M1-04 通用接管路径
            // 行级只读投影钩（与 AtomUnifiedBodyRuntimeProjectionWhy 同行循环同口径；整卡旁表钩见本段头注）。
            for (int i = 0; i < plan.Steps.Count; i++)
            {
                var st = plan.Steps[i];
                if (st == null || st.Handler == null) return false;
                var pc = new AtomRowProjectionContext { Card = card, Truth = tc, Plan = plan, Step = st, AbilityIndex = 0, LogicIndex = i };
                if (st.Handler.RuntimeProjectionWhy(pc) != null) return false;
                if (st.TargetAdapter != null && st.TargetAdapter.RuntimeProjectionWhy(pc) != null) return false;
                if (st.Handler.RuntimeManaProjectionWhy(pc) != null) return false;
            }
            var req = new AtomRowExecutionRequest { Ctx = ctx, Owner = owner, Card = card, Chosen = chosen };
            if (!frame.PreExecutionGuard(req, plan)) return false;
            List<UnitState>[] resolved;
            if (!frame.PreResolveTargets(req, plan, out resolved)) return false;
            string deny;
            if (!frame.TryPayGate(req, plan, out deny)) return false;
            return frame.Dispatch(req, plan, resolved, out fired);
        }
    }
}
