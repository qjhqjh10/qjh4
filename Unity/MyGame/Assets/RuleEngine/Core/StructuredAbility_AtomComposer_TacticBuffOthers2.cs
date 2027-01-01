// StructuredAbility_AtomComposer_TacticBuffOthers2.cs — 会话513 · 线 buffothers2 · 普通战术正文「ephemeral 静态层不再挡正文 + 单行正文 + bt3 的 furtherMultiplier==1 恒等」扩面帧
//
// ── 定位（为什么需要这一帧；⛔ 不改内置 trigger0_tactic / 内置 handler / 旧 lane）────────────────────────────────────────────
//   live truth 未开工最大族 = 普通战术 trigger0 ca30 buffOthers 202 行/150 卡。逐行用现有原子解码（ownerprobe 只读诊断 rowdiag.tsv）：
//     70/202 行本身已能被现有原子+目标适配器接受；其中 24 卡的每一行都能被现有原子逐行接受，7 卡已有主（v23 2 + 付费战术 5），
//     余 17 卡被「帧级/卡级」条件挡住而非正文语义缺失。最大一块 = 卡级 cardTraits=[ephemeral]（内置帧 `tc.cardTraits 非空` 一票否决；6 卡/9 个未开工 ca30 行/全卡 13 行，且这 6 张卡正文已可由既有原子整卡解码）；
//     其次 = 单行正文被 `logic 行数<2（单行留给既有单原子 lane）` 挡住；再次 = bt3 行带 furtherMultiplier=1（内置 AddTrait 一律拒 fm≠0）。
//   本帧只放开这三处**已证不改变正文语义**的封闭格，正文原子/目标适配器全部沿用既有唯一实现；其它一切形状仍 NotMine/Rejected 静默交回，零计数零 Drift 零半执行。
//
// ── 封闭形状（纯 truth，无卡号白名单）────────────────────────────────────────────────────────────────────────────────
//   卡级：cardType==20、hasActiveAbility/hasAlternativeAbility==0、keyword==0、targeted∈{0,1}、maxTargets==0；
//         cardTraits 缺席/空，或每一项都是 `ephemeral` 惰性标记（name=="ephemeral" ∧ _trait==5 ∧ _traitValue==0）；
//         abilities 恰 1 条；ability 头 trigger/triggerValue/priority/abilityContext/randomAbilityChoice 全 0；
//         ability 级 acting/target/board/multiCount criteria 过与内置帧同一道闸（闸 I `AtomGateStackCriteria.EvaluateAbilityTargetCriteria` + 严格中性）；
//         logic 行数 ≥1；整卡至少含一条 ca30 ∧ buff 非中性 ∧ buffType∈{1 addStats, 3 addTrait} 的 buffOthers 行。
//   行级（ca30 行一律由本帧自己的两个 handler 解码/执行，独立计数；其它 ca* 行沿用内核已注册的既有 handler，例如 LineA.FixedDamage / LineA.CreateFixed）：
//     · 路径 A（内核行解码 AtomComposerDecodeRowList 整卡成功，内置 AddStats/AddTrait 认领的 ca30 行换成本帧 handler）：覆盖 ephemeral 6 卡（含 ca10/ca100 兄弟行）与任意既有原子可解的兄弟行。
//     · 路径 B（整卡每行都是 ca30 bt1/bt3 的纯增益卡，逐行用同一批已注册单位目标适配器 + 本帧 handler 解码）：覆盖 bt3 furtherMultiplier==1 的 GOF35 / GOF38（内置 AddTrait 首行即拒 fm≠0，路径 A 到不了）。
//     · 两路径解码完都做一次白名单复核：ca30 行必须由本帧 handler 认领；其它行必须是内核 AtomComposerDecodeRowList 已接受的既有 handler。
//   修饰：playersAffected==0、chanceOfHappening==0、checkIfCasterInPlay==0、multiplier 严格缺席（⛔ 动态倍率/重复/概率不归本帧）；
//         furtherMultiplier∈{0,1}（0=未设；1=恒等 ×1，与内置 AddStats 的 fm>0 有效倍率语义一致 ⇒ 本帧 fold 恒 1）。fm≥2 / 负值 ⇒ Rejected。
//   休眠块：与内置帧**同一份** `AtomBuiltinRowPreambleCore(lg, allowAddStatsScaling:true)` 闸（damage/heal/handBuff/manaBuff/summon 的封闭残形逐字沿用）；
//         本帧不新增任何休眠放行；休眠残键只入闸/日志，⛔ ExecuteRow 不读取施加（GOF38 的休眠 melee+2 不施加；GOF35 的休眠 damage1 不施加）。
//
// ── 原版第一权威（d:/2/tools/decomp_full/，只读；沿用既有锚点，不改锚点表）────────────────────────────────────────────────
//   A1. ephemeral：CardTraits 是卡面静态关键词层；已落地旧 owner `atom_tactic_body_positive_stats`(v10 现役认领 ephemeral+maxTargets=1 的 Ramshackle) /
//       `atom_body_single_addtrait`(Flickerjump/Path of the Warrior) / `atom_tactic_body_fixed_damage`(Particle Whip) / `structured_traitbuff_wave1` /
//       `structured_timedstatbuff_wave1` 等 23 行 ephemeral 战术正文均由各自 lane 只执行 truth 正文行，ephemeral 的「打出后离场进放逐区」由外层打出/送墓管线按 cardTraits 处理，
//       body executor 不模拟该静态层 ⇒ v23 内置帧的 `tc.cardTraits 非空` 是 composer 自设的保守闸，不是原版正文语义的一部分。操作者回合结束不影响正文结算。
//   A2. 单行正文：body 行序执行器对 1..N 行同构（truth abilities[0].logic[] 逐行）；内置帧 `len<2` 只为把单行让给旧单原子 lane（v4/v6/v7/v13…），
//       这些旧 lane 未认领的单行纯增益卡在本帧按同一原版 PlayAbility 逐行链执行，无新增语义。
//   A3. furtherMultiplier（既有锚点 A052/A068；s508 AddStatsScaling 头注）：AbilityLogic__PlayAbility.c:185-237 前导只在 fm>0 时 local_178 *= fm；
//       fm==1 ⇒ ×1 恒等，随后 AdjustCardEffect(multiplierFactor=1) 与 fm==0 基准（基准 1）逐字段相同。对 bt1/bt3 皆恒等；fm≥2 对 bt3(Range/Health/Trait) 的缩放口径未逐步实读 ⇒ 本帧不收。
//   A4. ca30 buffOthers 只读 buffEffect(+0x50)（锚点/内置 BuiltinAtoms 头注 PlayAbility.c:1179-1188；ca20/ca30 的 damage/heal/summon/handBuff/manaBuff 兄弟块是原版不读的残键）。
//   A5. 唯一原语（逐字复用，不另写算式）：bt1 永久 ScbApplyAddStats(ctx,target,row,fold:1,by)；bt1 EOT/PTS TsbApplyAddStats(ctx,target,row,owner,castToken,by)；
//       bt3 TbApplyTrait(ctx,target,row,owner,sourceName,by)。doNotStack：仅 bt1 交闸 I `AtomGateStackCriteria.EvaluateDoNotStackBuff`（已实读 bt1 ∧ dns==1 ⇒ 独立记录、增量全额施加；等价 AddStatMod 从不合并）。
//
// ── 计数（独立；⛔ 不读写内置 v23 九计数 / _atomKit / v21）──────────────────────────────────────────────────────────────────
//   _buffOthersBulkRuns/Steps/Hits/Declined/DriftRejects/StatHits/TraitHits + CastSeq；ForTest 只读属性；Reset 随内核 Reset。
//   非 ca30 兄弟行由既有 LineA 等 handler.ExecuteRow 执行时，它们只增各自既有计数（与在任何帧里执行同口径）；本帧不增内置 v23 九计数。
//   运行期投影不符：本帧独立 DriftRejects++（同卡同因去重）+ 警告 [B558BUFFO2]；内核按框架口径另记一次通用 Drift。
// =====================================================================================================================
using System;
using System.Collections.Generic;
using System.Text;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        internal const string BuffOthersBulkFrameKey = "trigger0_tactic_buffothers_bulk";
        internal const string BuffOthersBulkKindStats = "BuffOthers2.AddStats";
        internal const string BuffOthersBulkKindTrait = "BuffOthers2.AddTrait";
        internal const string BuffOthersBulkLogRoot = "原子引擎[BuffOthers2]";
        internal const int BuffOthersBulkEphemeralTraitNumber = 5;

        // ── 私有载荷（只读值，不写回 truth/CardDef）───────────────────────────────────────────────────────────
        sealed class BuffOthersBulkStatsPayload : AtomRowPayload
        {
            internal int Melee, Ranged, Armour, Health, Expiry, DoNotStack, FurtherMultiplier;
            internal string EffectName;
            internal int DormantDamage, DormantHeal;
            internal StructuredStatCostBuffRow StatRow;       // 永久 → ScbApplyAddStats(fold:1)
            internal StructuredTimedStatBuffRow TimedRow;     // EOT/PTS → TsbApplyAddStats
        }

        sealed class BuffOthersBulkTraitPayload : AtomRowPayload
        {
            internal int TraitNumber, TraitValue, Expiry, FurtherMultiplier;
            internal string TraitKey, EffectName;
            internal int DormantMelee, DormantRanged, DormantArmour, DormantHealth;   // bt3 内休眠属性残键（只入闸/日志，⛔ 不施加）
            internal int DormantDamage, DormantHeal;
            internal StructuredTraitBuffRow TraitRow;                                 // → TbApplyTrait
        }

        // ── 独立计数（只经本文件读写）──────────────────────────────────────────────────────────────────────
        static int _buffOthersBulkRuns, _buffOthersBulkSteps, _buffOthersBulkHits, _buffOthersBulkDeclined, _buffOthersBulkDriftRejects, _buffOthersBulkStatHits, _buffOthersBulkTraitHits, _buffOthersBulkCastSeq;
        static readonly HashSet<string> _buffOthersBulkDriftNoted = new HashSet<string>(StringComparer.Ordinal);

        public static int StructuredBuffOthersBulkRunsForTest { get { return _buffOthersBulkRuns; } }
        public static int StructuredBuffOthersBulkStepsForTest { get { return _buffOthersBulkSteps; } }
        public static int StructuredBuffOthersBulkHitsForTest { get { return _buffOthersBulkHits; } }
        public static int StructuredBuffOthersBulkDeclinedForTest { get { return _buffOthersBulkDeclined; } }
        public static int StructuredBuffOthersBulkDriftRejectsForTest { get { return _buffOthersBulkDriftRejects; } }
        public static int StructuredBuffOthersBulkStatHitsForTest { get { return _buffOthersBulkStatHits; } }
        public static int StructuredBuffOthersBulkTraitHitsForTest { get { return _buffOthersBulkTraitHits; } }
        public static void ResetStructuredBuffOthersBulkForTest() { ResetBuffOthersBulkCounters(); }
        internal static void ResetBuffOthersBulkCounters()
        {
            _buffOthersBulkRuns = 0; _buffOthersBulkSteps = 0; _buffOthersBulkHits = 0; _buffOthersBulkDeclined = 0; _buffOthersBulkDriftRejects = 0;
            _buffOthersBulkStatHits = 0; _buffOthersBulkTraitHits = 0; _buffOthersBulkCastSeq = 0;
            _buffOthersBulkDriftNoted.Clear();
        }
        static string BuffOthersBulkCountersText()
        {
            return "runs=" + _buffOthersBulkRuns + " steps=" + _buffOthersBulkSteps + " hits=" + _buffOthersBulkHits + " declined=" + _buffOthersBulkDeclined
                + " drift=" + _buffOthersBulkDriftRejects + " statHits=" + _buffOthersBulkStatHits + " traitHits=" + _buffOthersBulkTraitHits;
        }
        static void BuffOthersBulkNoteDrift(string cardId, string why)
        {
            string key = (cardId ?? "?") + "|" + (why ?? "?");
            if (!_buffOthersBulkDriftNoted.Add(key)) return;
            _buffOthersBulkDriftRejects++;
            UnityEngine.Debug.LogWarning("[B558BUFFO2] " + BuffOthersBulkFrameKey + "「" + (cardId ?? "?") + "」运行期投影漂移（" + why + "）⇒ 整卡回落旧路（⛔ 不半执行、不计 runs/steps/hits）。");
        }

        /// <summary>内核接线（仅由 AtomComposerEnsureKernel 在 RegisterRowComposerTacticSelfBuff 之后调用一次）：注册两个行原子 + 本帧（Order=5，内置 trigger0_tactic 之后）。</summary>
        internal static void RegisterRowComposerBuffOthersBulk()
        {
            AtomComposerRegisterHandler(BuffOthersBulkStatsHandler.Instance);
            AtomComposerRegisterHandler(BuffOthersBulkTraitHandler.Instance);
            AtomComposerRegisterEntryFrame(BuffOthersBulkTrigger0Frame.Instance);
        }

        /// <summary>旧结构化战术正文 owner 让路（这些旧 owner 在 EffectResolver.PlayTacticBodyDeferred 更外层链上先于原子引擎被询问；
        /// 本帧 Order=5 在内核帧表里比内置 trigger0_tactic 晚、但比它们早 ⇒ 必须逐一声明让路，否则会抢走已落账旧 owner 的卡：ASH42/ASH37/SW39/…）。
        /// 只调用旧 owner 自己的既有只读归属谓词（⛔ 不复制它们的表、不按卡号）；任一为真 ⇒ 本帧 NotMine 零计数零 Drift。</summary>
        internal static string BuffOthersBulkLegacyOwnerWhy(CardDef card)
        {
            if (card == null) return null;
            if (StructuredTraitBuffOwnsTacticCard(card)) return "旧 owner structured_traitbuff_wave1(B04W2)";
            if (StructuredTimedStatBuffOwnsTacticCard(card)) return "旧 owner structured_timedstatbuff_wave1";
            if (StructuredStatCostBuffOwnsTacticCard(card)) return "旧 owner structured_statcostbuff_wave1";
            if (StructuredCostBuffOwnsTacticCard(card)) return "旧 owner structured_costbuff_wave1";
            if (StructuredControlOwnsTacticCard(card)) return "旧 owner structured_control_wave1";
            if (StructuredDamageHealOwnsTacticCard(card)) return "旧 owner structured_damageheal";
            if (StructuredDamageHealWave3OwnsTacticCard(card)) return "旧 owner structured_damageheal_wave3";
            if (StructuredDrawDeckOwnsTacticCard(card)) return "旧 owner structured_drawdeck";
            if (StructuredManaHandBuffOwnsTacticCard(card)) return "旧 owner structured_manahandbuff";
            if (StructuredSpecialBuffOwnsTacticCard(card)) return "旧 owner structured_specialbuff(W5)";
            if (StructuredGsc45OwnsTactic(card)) return "旧 owner structured_gsc45";
            return null;
        }

        // ── 真值形状（纯读）────────────────────────────────────────────────────────────────────────────────────
        /// <summary>ephemeral 惰性标记：truth cardTraits 每一项须为 {name=="ephemeral", _trait==5, _traitValue==0}。</summary>
        internal static bool BuffOthersBulkIsInertEphemeral(CardAbilitiesTruth.CardTraitDto t)
        {
            return t != null && string.Equals(t.name ?? "", "ephemeral", StringComparison.Ordinal) && t._trait == BuffOthersBulkEphemeralTraitNumber && t._traitValue == 0;
        }

        /// <summary>卡级 + ability 头 + ability 级 criteria 闸（与内置 trigger0_tactic 同一口径；唯一放宽 = cardTraits 允许全为惰性 ephemeral）。返回 null=通过。</summary>
        internal static string BuffOthersBulkCardGateWhy(CardAbilitiesTruth.CardDto tc)
        {
            if (tc == null) return "truth 为空";
            if (tc.cardType != 20) return "cardType=" + tc.cardType + "≠20(Tactic)";
            if (tc.hasActiveAbility != 0 || tc.hasAlternativeAbility != 0) return "hasActiveAbility/hasAlternativeAbility 非零";
            if (tc.keyword != 0) return "keyword=" + tc.keyword + "≠0（卡级静态关键词层不归本帧）";
            if (tc.targeted != 0 && tc.targeted != 1) return "targeted=" + tc.targeted + "∉{0,1}";
            if (tc.maxTargets != 0) return "maxTargets=" + tc.maxTargets + "≠0";
            if (tc.cardTraits != null)
            {
                for (int i = 0; i < tc.cardTraits.Length; i++)
                {
                    if (BuffOthersBulkIsInertEphemeral(tc.cardTraits[i])) continue;
                    var t = tc.cardTraits[i];
                    return "卡级 cardTraits[" + i + "]=" + (t == null ? "null" : ((t.name ?? "null") + "/" + t._trait + "/" + t._traitValue)) + " 非惰性 ephemeral 标记（其它静态特性不归本帧）";
                }
            }
            var abils = tc.abilities;
            if (abils == null || abils.Length != 1 || abils[0] == null) return "整卡 abilities 不是恰 1 条";
            var ab = abils[0];
            if (ab.trigger != 0 || ab.triggerValue != 0 || ab.priority != 0 || ab.abilityContext != 0 || ab.randomAbilityChoice != 0)
                return "ability 头 trigger/triggerValue/priority/abilityContext/randomAbilityChoice 非全零（只收普通打出 trigger0）";
            var tcGate = AtomGateStackCriteria.EvaluateAbilityTargetCriteria(ab.targetCriteria);
            if (!AtomRowComposerCriteriaStrictNeutral(ab.actingCardCriteria) || !tcGate.Passed || !AtomRowComposerCriteriaStrictNeutral(ab.boardCriteria) || !AtomRowComposerCriteriaStrictNeutral(ab.multiCountCriteria))
                return "ability 级 acting/target/board/multiCount criteria 闸非缺席" + (tcGate.Passed ? "" : "；targetCriteria 闸 I=" + tcGate.Code);
            var lgs = ab.logic;
            if (lgs == null || lgs.Length < 1) return "logic 行数为空";
            bool hasBuffOthers = false;
            for (int i = 0; i < lgs.Length; i++)
            {
                var lg = lgs[i];
                if (lg == null) return "logic[" + i + "] 为 null";
                if (lg.chosenAbility != 30) continue;
                var b = lg.buff;
                if (b == null || PilotTruthBuffNeutral(b)) continue;
                if (b.buffType == 1 || b.buffType == 3) hasBuffOthers = true;
            }
            if (!hasBuffOthers) return "整卡无 ca30 buffOthers bt1/bt3 活动行（非本帧族）";
            return null;
        }

        /// <summary>bt1 addStats 解码（封闭形与内置 AtomRowComposerDecodeAddStats 一致；fm 只收 {0,1}；doNotStack=1 仅在 bt1 经闸 I）。</summary>
        internal static string BuffOthersBulkDecodeStats(CardAbilitiesTruth.LogicDto lg, CardAbilitiesTruth.BuffDto b, out int melee, out int ranged, out int armour, out int health, out int expiry, out int doNotStack, out int furtherMultiplier, out string effectName)
        {
            melee = ranged = armour = health = 0; expiry = TbPerm; doNotStack = 0; furtherMultiplier = 0; effectName = null;
            if (b == null) return "buff 缺席";
            if (b.buffType != 1) return "buffType=" + b.buffType + "≠1(addStats)";
            int fm = lg != null ? lg.furtherMultiplier : 0;
            if (fm != 0 && fm != 1) return "furtherMultiplier=" + fm + "∉{0,1}（本帧只收恒等 ×1；≥2/负值交内置或旧路）";
            if (b.doNotStack != 0)
            {
                var dns = AtomGateStackCriteria.EvaluateDoNotStackBuff(b);
                if (!dns.Passed) return "bt1 doNotStack 闸未放行（" + dns.Code + "：" + dns.Reason + "）";
                if (!AtomGateStackCriteria.BuffOtherFieldsNeutralExceptDoNotStack(b)) return "bt1 夹带其它旗标/文本/附魔（effectName 以外的文本须空、permanentBuff/extrinsic/markOfChaos/… 须中性）";
                doNotStack = 1;
            }
            else if (!AtomCodex145BuffOtherFieldsZero(b)) return "bt1 夹带旗标/文本/附魔（permanentBuff/doNotStack/extrinsic/markOfChaos/…/effectText/enchantment 须全中性）";
            if (b.trait != 0 || b.traitValue != 0) return "bt1 活动行夹带 trait/traitValue";
            if (b.meleeAttackValueOptions != 0 || b.rangeAttackValueOptions != 0 || b.armourValueOptions != 0 || b.healthValueOptions != 0) return "bt1 动态取值选项≠0（只收固定值）";
            if (b.costChange != 0 || b.costValueOptions != 0 || b.randomValueChange != 0) return "bt1 夹带 cost/random";
            if (b.newRace != 0) return "bt1 夹带 newRace";
            int ex; string ew = AtomRowComposerDecodeExpiry(b, out ex);
            if (ew != null) return "bt1 " + ew;
            expiry = ex;
            melee = b.meleeAttackChange; ranged = b.rangeAttackChange; armour = b.armourChange; health = b.healthChange;
            if (melee < 0 || ranged < 0 || armour < 0 || health < 0) return "bt1 负增量不归本帧（只收增益）";
            if (melee == 0 && ranged == 0 && armour == 0 && health == 0) return "bt1 全零增量";
            furtherMultiplier = fm;
            effectName = b.effectName;
            return null;
        }

        /// <summary>bt3 addTrait 解码（封闭形与内置 AddTrait 一致 + furtherMultiplier∈{0,1} 恒等；休眠属性残键只入闸/日志，⛔ 不施加）。</summary>
        internal static string BuffOthersBulkDecodeTrait(CardAbilitiesTruth.LogicDto lg, CardAbilitiesTruth.BuffDto b, out int traitNumber, out int traitValue, out int expiry, out int dormantMelee, out int dormantRanged, out int dormantArmour, out int dormantHealth, out int furtherMultiplier, out string effectName)
        {
            traitNumber = traitValue = 0; expiry = TbPerm; dormantMelee = dormantRanged = dormantArmour = dormantHealth = 0; furtherMultiplier = 0; effectName = null;
            if (b == null) return "buff 缺席";
            if (b.buffType != 3) return "buffType=" + b.buffType + "≠3(addTrait)";
            int fm = lg != null ? lg.furtherMultiplier : 0;
            if (fm != 0 && fm != 1) return "furtherMultiplier=" + fm + "∉{0,1}（本帧只收恒等 ×1；≥2/负值交内置或旧路）";
            if (!AtomCodex145BuffOtherFieldsZero(b)) return "bt3 夹带旗标/文本/附魔（doNotStack/permanentBuff/extrinsic/markOfChaos/…/effectText/enchantment 须全中性）";
            if (b.meleeAttackValueOptions != 0 || b.rangeAttackValueOptions != 0 || b.armourValueOptions != 0 || b.healthValueOptions != 0) return "bt3 动态属性选项≠0（休眠属性残键只收固定常数）";
            if (b.costChange != 0 || b.costValueOptions != 0 || b.randomValueChange != 0) return "bt3 夹带 cost/random";
            if (b.newRace != 0) return "bt3 夹带 newRace";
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
            furtherMultiplier = fm;
            effectName = b.effectName;
            return null;
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  行原子 1 · BuffOthers2.AddStats（ca30 buffOthers · bt1 · 唯一原语 ScbApplyAddStats(fold:1) / TsbApplyAddStats）
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        internal sealed class BuffOthersBulkStatsHandler : AtomRowHandler
        {
            internal static readonly BuffOthersBulkStatsHandler Instance = new BuffOthersBulkStatsHandler();
            BuffOthersBulkStatsHandler() { }

            internal override string Kind { get { return BuffOthersBulkKindStats; } }

            /// <summary>仅由本帧 TryDecodeTruth 调用（注册仅为登记 Kind；内核其它帧先问内置 AddStats/AddTrait，到不了这里）。</summary>
            internal override AtomRowDecodeOutcome TryDecodeRow(AtomRowDecodeContext dc, AtomRowComposerRowPlan row, out string why)
            {
                why = null;
                var lg = row != null ? row.Logic : null;
                if (lg == null || dc == null || dc.Truth == null) return AtomRowDecodeOutcome.NotMine;
                if (lg.chosenAbility != 30) return AtomRowDecodeOutcome.NotMine;
                var b = lg.buff;
                if (b == null || PilotTruthBuffNeutral(b)) return AtomRowDecodeOutcome.NotMine;
                if (b.buffType != 1) return AtomRowDecodeOutcome.NotMine;
                string pw = AtomBuiltinRowPreambleCore(lg, true);                                     // 休眠兄弟块封闭闸与内置逐字同源；fm 由下面收紧到 {0,1}
                if (pw != null) { why = "ca30 buffOthers " + pw; return AtomRowDecodeOutcome.Rejected; }
                int m, r, a, hp, ex, dns, fm; string ename;
                string dw = BuffOthersBulkDecodeStats(lg, b, out m, out r, out a, out hp, out ex, out dns, out fm, out ename);
                if (dw != null) { why = "buffOthers " + dw; return AtomRowDecodeOutcome.Rejected; }
                if (dc.Target == null || dc.Target.Subject != AtomRowTargetSubject.Unit) { why = "ca30 buffOthers addStats 只收单位目标行（当前目标适配器 " + (dc.Target != null ? dc.Target.Shape : "null") + "）"; return AtomRowDecodeOutcome.Rejected; }
                int dormantHeal; string hw = AtomBuiltinDormantHealWhy(lg, out dormantHeal);
                if (hw != null) { why = hw; return AtomRowDecodeOutcome.Rejected; }
                var c = lg.targetCriteria;
                int ta = dc.Target.Ta;
                var payload = new BuffOthersBulkStatsPayload { Melee = m, Ranged = r, Armour = a, Health = hp, Expiry = ex, DoNotStack = dns, FurtherMultiplier = fm, EffectName = ename, DormantHeal = dormantHeal, DormantDamage = lg.damage != null ? lg.damage.minDamage : 0 };
                if (ex == TbPerm)
                {
                    payload.StatRow = new StructuredStatCostBuffRow
                    {
                        CardId = dc.CardId, TriggerNumber = 0, Keyword = null, Ca = 30, Pa = 0, Melee = m, Ranged = r, Armour = a, Health = hp,
                        Ta = ta, FriendlyUnits = c.friendlyUnits, EnemyUnits = c.enemyUnits, IncludeHero = c.includeHero, IncludeMinions = c.includeMinions, IncludeSelf = c.includeSelf,
                        KeywordFilter = c.keywordFilter, TraitsFilter = c.traitsFilter,
                    };
                }
                else
                {
                    payload.TimedRow = new StructuredTimedStatBuffRow
                    {
                        CardId = dc.CardId, Name = dc.DisplayName, Tactic = true, Keyword = null, TriggerNumber = 0, Ca = 30, Pa = 0, Melee = m, Ranged = r, Armour = a, Health = hp,
                        Expiry = ex == TbUntilEndOfTurn ? TtbUntilEndOfTurn : TtbUntilPlayerTurnStart,
                        Ta = ta, FriendlyUnits = c.friendlyUnits, EnemyUnits = c.enemyUnits, IncludeHero = c.includeHero, IncludeMinions = c.includeMinions, IncludeSelf = c.includeSelf,
                        KeywordFilter = c.keywordFilter, TraitsFilter = c.traitsFilter,
                    };
                }
                row.Payload = payload;
                return AtomRowDecodeOutcome.Accepted;
            }

            internal override string RuntimeProjectionWhy(AtomRowProjectionContext pc)
            {
                if (pc == null || pc.Card == null || pc.Truth == null) return "runtime abilityHeal 核对上下文为空";
                return AtomBuiltinRuntimeRowHealColumnWhy(pc.Card, pc.Truth, pc.AbilityIndex, pc.LogicIndex);
            }

            internal override int ExecuteRow(AtomRowExecuteContext ec)
            {
                var p = (BuffOthersBulkStatsPayload)ec.Step.Payload;
                var ctx = ec.Ctx; var targets = ec.Targets; string by = ec.By;
                int stepHits = 0;
                bool timed = p.Expiry != TbPerm;
                string expiryLabel = p.Expiry == TbUntilEndOfTurn ? "untilEndOfTurn(本回合末撤)" : (p.Expiry == TbUntilPlayerTurnStart ? "untilPlayerTurnStart(施放者下个回合开始撤)" : "永久");
                for (int k = 0; k < targets.Count; k++)
                {
                    var t = targets[k];
                    if (t == null) continue;
                    int atk0 = t.Attack, rng0 = t.RangedAttack, arm0 = t.Armor, hp0 = t.Health, mhp0 = t.MaxHealth;
                    int tb0 = t.TempBuffs != null ? t.TempBuffs.Count : -1;
                    // 唯一原语：永久 ScbApplyAddStats(fold:1) / 限时 TsbApplyAddStats(owner, 本帧 castToken)。fm∈{0,1} ⇒ 有效倍率恒 1。
                    bool ok = timed ? TsbApplyAddStats(ctx, t, p.TimedRow, ec.Owner, ec.CastToken, by) : ScbApplyAddStats(ctx, t, p.StatRow, 1, by);
                    int tb1 = t.TempBuffs != null ? t.TempBuffs.Count : -1;
                    if (ok) { _buffOthersBulkStatHits++; stepHits++; }
                    ctx.Log(by + "：「" + (t.Name ?? "?") + "」 ca30 buffOthers(trigger0·BuffOthers2) " + expiryLabel + " addStats(1) melee+" + p.Melee + " ranged+" + p.Ranged + " armour+" + p.Armour + " health+" + p.Health
                        + " fm=" + p.FurtherMultiplier + "(恒等×1 fold=1)" + (p.DoNotStack != 0 ? " doNotStack=1(独立记录，全额施加)" : "") + " ⇒ " + (ok ? "已施加" : "未施加（已死/残骸/无可变属性等）") + " atk " + atk0 + "→" + t.Attack + " rng " + rng0 + "→" + t.RangedAttack + " arm " + arm0 + "→" + t.Armor
                        + " hp " + hp0 + "/" + mhp0 + "→" + t.Health + "/" + t.MaxHealth + (timed ? " TempBuffs " + tb0 + "→" + tb1 + " src=" + ec.CastToken : " 永久无 TempBuff")
                        + "（唯一原语 " + (timed ? "TsbApplyAddStats" : "ScbApplyAddStats") + "；effectName=" + (string.IsNullOrEmpty(p.EffectName) ? "<空>" : p.EffectName) + " 仅表现标签不参与规则；休眠残键只入闸/日志、⛔不施放[dormantDamage=" + p.DormantDamage + " dormantHeal=" + p.DormantHeal + "]）");
                }
                ctx.Log(by + "：ca30 buffOthers trigger0 " + expiryLabel + " addStats(1)（固定值 fold=1 · 休眠残键只入闸/日志、⛔不施放）⇒ 目标 " + targets.Count + " 个 · 成功 " + stepHits + "；计数[" + BuffOthersBulkCountersText() + "]");
                return stepHits;
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  行原子 2 · BuffOthers2.AddTrait（ca30 buffOthers · bt3 · 唯一原语 TbApplyTrait；fm∈{0,1} 恒等）
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        internal sealed class BuffOthersBulkTraitHandler : AtomRowHandler
        {
            internal static readonly BuffOthersBulkTraitHandler Instance = new BuffOthersBulkTraitHandler();
            BuffOthersBulkTraitHandler() { }

            internal override string Kind { get { return BuffOthersBulkKindTrait; } }

            internal override AtomRowDecodeOutcome TryDecodeRow(AtomRowDecodeContext dc, AtomRowComposerRowPlan row, out string why)
            {
                why = null;
                var lg = row != null ? row.Logic : null;
                if (lg == null || dc == null || dc.Truth == null) return AtomRowDecodeOutcome.NotMine;
                if (lg.chosenAbility != 30) return AtomRowDecodeOutcome.NotMine;
                var b = lg.buff;
                if (b == null || PilotTruthBuffNeutral(b)) return AtomRowDecodeOutcome.NotMine;
                if (b.buffType != 3) return AtomRowDecodeOutcome.NotMine;
                string pw = AtomBuiltinRowPreambleCore(lg, true);                                     // 休眠兄弟块封闭闸与内置逐字同源；fm 由下面收紧到 {0,1}
                if (pw != null) { why = "ca30 buffOthers " + pw; return AtomRowDecodeOutcome.Rejected; }
                int tn, tv, ex, dm, dr, da, dh, fm; string ename;
                string dw = BuffOthersBulkDecodeTrait(lg, b, out tn, out tv, out ex, out dm, out dr, out da, out dh, out fm, out ename);
                if (dw != null) { why = "buffOthers " + dw; return AtomRowDecodeOutcome.Rejected; }
                if (dc.Target == null || dc.Target.Subject != AtomRowTargetSubject.Unit) { why = "ca30 buffOthers addTrait 只收单位目标行（当前目标适配器 " + (dc.Target != null ? dc.Target.Shape : "null") + "）"; return AtomRowDecodeOutcome.Rejected; }
                int dormantHeal; string hw = AtomBuiltinDormantHealWhy(lg, out dormantHeal);
                if (hw != null) { why = hw; return AtomRowDecodeOutcome.Rejected; }
                string key = TbTraitKeyOfNumber(tn);
                var c = lg.targetCriteria;
                int ta = dc.Target.Ta;
                var payload = new BuffOthersBulkTraitPayload
                {
                    TraitNumber = tn, TraitValue = tv, TraitKey = key, Expiry = ex, FurtherMultiplier = fm, EffectName = ename,
                    DormantMelee = dm, DormantRanged = dr, DormantArmour = da, DormantHealth = dh, DormantHeal = dormantHeal, DormantDamage = lg.damage != null ? lg.damage.minDamage : 0,
                    TraitRow = new StructuredTraitBuffRow
                    {
                        CardId = dc.CardId, Name = dc.DisplayName, Tactic = true, Keyword = null, TriggerNumber = 0, Ca = 30, Pa = 0, TraitNumber = tn, TraitValue = tv, Expiry = ex,
                        Ta = ta, FriendlyUnits = c.friendlyUnits, EnemyUnits = c.enemyUnits, IncludeHero = c.includeHero, IncludeMinions = c.includeMinions, IncludeSelf = c.includeSelf,
                        KeywordFilter = c.keywordFilter, TraitsFilter = c.traitsFilter, ExcludeTrait = c.excludeTrait, MaxTargets = c.maxTargets, TargetSelectMethod = c.targetSelectMethod,
                    },
                };
                row.Payload = payload;
                return AtomRowDecodeOutcome.Accepted;
            }

            internal override string RuntimeProjectionWhy(AtomRowProjectionContext pc)
            {
                if (pc == null || pc.Card == null || pc.Truth == null) return "runtime abilityHeal 核对上下文为空";
                return AtomBuiltinRuntimeRowHealColumnWhy(pc.Card, pc.Truth, pc.AbilityIndex, pc.LogicIndex);
            }

            internal override int ExecuteRow(AtomRowExecuteContext ec)
            {
                var p = (BuffOthersBulkTraitPayload)ec.Step.Payload;
                var ctx = ec.Ctx; var targets = ec.Targets; string by = ec.By;
                int stepHits = 0;
                string keyword = p.TraitKey ?? TbTraitKeyOfNumber(p.TraitNumber) ?? "?";
                int writeVal = TbInternalValue(p.TraitValue);
                int timingBits = TbTimingBits(p.Expiry);
                bool timed = p.Expiry != TbPerm;
                string expiryLabel = p.Expiry == TbUntilEndOfTurn ? "untilEndOfTurn(本回合末撤)" : (p.Expiry == TbUntilPlayerTurnStart ? "untilPlayerTurnStart(施放者下个回合开始撤)" : "永久");
                for (int k = 0; k < targets.Count; k++)
                {
                    var t = targets[k];
                    if (t == null) continue;
                    int kv0 = t.KwValue(keyword), tb0 = t.TempBuffs != null ? t.TempBuffs.Count : -1;
                    // 唯一原语：TbApplyTrait（永久/限时到期机、记录合并、拒收全在原语内）。fm∈{0,1} ⇒ 恒等 ×1，不缩放 traitValue。
                    bool ok = TbApplyTrait(ctx, t, p.TraitRow, ec.Owner, ec.SourceName, by);
                    int kv1 = t.KwValue(keyword), tb1 = t.TempBuffs != null ? t.TempBuffs.Count : -1;
                    if (ok) { _buffOthersBulkTraitHits++; stepHits++; }
                    ctx.Log(by + "：「" + (t.Name ?? "?") + "」 ca30 buffOthers addTrait(3) " + keyword + "(" + p.TraitNumber + ") traitValue=" + p.TraitValue + "（写入层数 " + writeVal + "）fm=" + p.FurtherMultiplier + "(恒等×1) " + expiryLabel
                        + " ⇒ " + (ok ? "已施加" : "未施加（已死/残骸/拒收等）") + " KwValue " + kv0 + "→" + kv1 + (timed ? " 限时TempBuff " + tb0 + "→" + tb1 + " timingBits=" + timingBits : " 永久无 TempBuff")
                        + "（唯一原语 TbApplyTrait；effectName=" + (string.IsNullOrEmpty(p.EffectName) ? "<空>" : p.EffectName) + " 仅表现标签不参与规则；休眠残键只入闸/日志、⛔不施加[dormant attr m=" + p.DormantMelee + " r=" + p.DormantRanged + " a=" + p.DormantArmour + " h=" + p.DormantHealth + " damage=" + p.DormantDamage + " heal=" + p.DormantHeal + "]）");
                }
                ctx.Log(by + "：ca30 buffOthers trigger0 " + expiryLabel + " addTrait(3) " + keyword + "(" + p.TraitNumber + ") traitValue=" + p.TraitValue + "（写入层数 " + writeVal + " · 休眠残键只入闸/日志、⛔不施加）⇒ 目标 " + targets.Count + " 个 · 成功 " + stepHits + "；计数[" + BuffOthersBulkCountersText() + "]");
                return stepHits;
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  入口帧 · trigger0_tactic_buffothers_bulk（Order=5：内置 trigger0_tactic 之后；只接内置拒认的封闭扩面形）
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        internal sealed class BuffOthersBulkTrigger0Frame : AtomRowEntryFrame
        {
            internal static readonly BuffOthersBulkTrigger0Frame Instance = new BuffOthersBulkTrigger0Frame();
            BuffOthersBulkTrigger0Frame() { }

            internal override string FrameKey { get { return BuffOthersBulkFrameKey; } }
            /// <summary>5：内置 trigger0_tactic(0) 先评估并优先认领其 23 卡原集合（行为/归属/kinds 逐字不变）；内置拒认后才轮到本帧。</summary>
            internal override int Order { get { return 5; } }
            internal override int TriggerKind { get { return 0; } }
            internal override bool RequiresPayment { get { return false; } }

            internal override bool IsEligible(CardDef card, CardAbilitiesTruth.CardDto tc) { return card != null && tc != null && !string.IsNullOrEmpty(card.Id); }

            static AtomRowDecodeContext MakeDecodeContext(CardDef card, CardAbilitiesTruth.CardDto tc, AtomRowComposerRowPlan st, string cid, string display)
            {
                return new AtomRowDecodeContext
                {
                    Card = card, Truth = tc, Ability = tc.abilities[0], AbilityIndex = 0, LogicIndex = st.LogicIndex,
                    CardId = cid, DisplayName = string.IsNullOrEmpty(display) ? cid : display, Target = st.Target,
                };
            }

            /// <summary>路径 B 的单位目标适配器询问序（与内核注册序同向：ta30 内置最先；其余只列 ca30 buffOthers 行可能命中的已注册单位适配器；⛔ 不新建适配器）。</summary>
            static AtomRowTargetAdapter BuffOthersBulkClassifyUnit(CardAbilitiesTruth.CardDto tc, int li, CardAbilitiesTruth.LogicDto lg, out AtomRowTargetSpec spec, out string why)
            {
                spec = null; why = null;
                AtomRowTargetSpec s; string w;
                if (AtomTa30ChosenTargetAdapter.Instance.TryClassify(tc, 0, li, lg, out s, out w)) { spec = s; return AtomTa30ChosenTargetAdapter.Instance; }
                if (LineBTa120FriendlyHeroAdapter.Instance.TryClassify(tc, 0, li, lg, out s, out w)) { spec = s; return LineBTa120FriendlyHeroAdapter.Instance; }
                if (LineBTa10AllFilteredCleanAdapter.Instance.TryClassify(tc, 0, li, lg, out s, out w)) { spec = s; return LineBTa10AllFilteredCleanAdapter.Instance; }
                if (LineBTa90TargetIfMeetsCriteriaAdapter.Instance.TryClassify(tc, 0, li, lg, out s, out w)) { spec = s; return LineBTa90TargetIfMeetsCriteriaAdapter.Instance; }
                if (LineBTa110AdjacentToChosenAdapter.Instance.TryClassify(tc, 0, li, lg, out s, out w)) { spec = s; return LineBTa110AdjacentToChosenAdapter.Instance; }
                if (LineBTa113AdjacentToFriendlyWarlordAdapter.Instance.TryClassify(tc, 0, li, lg, out s, out w)) { spec = s; return LineBTa113AdjacentToFriendlyWarlordAdapter.Instance; }
                if (LineBTa115AdjacentToEnemyWarlordAdapter.Instance.TryClassify(tc, 0, li, lg, out s, out w)) { spec = s; return LineBTa115AdjacentToEnemyWarlordAdapter.Instance; }
                why = "targetCriteria 非已注册单位适配器封闭形（ta=" + (lg.targetCriteria != null ? lg.targetCriteria.targetsAffected : -1) + "）";
                return null;
            }

            /// <summary>把内核已解出的计划里的 ca30 行换成本帧 handler（独立计数 + 统一 fm/policy 复核）；非 ca30 行保留既有 handler。返回 null=全部复核通过。</summary>
            static string BuffOthersBulkAdoptSteps(CardDef card, CardAbilitiesTruth.CardDto tc, string cid, string display, List<AtomRowComposerRowPlan> steps)
            {
                if (steps == null) return "steps 为空";
                for (int i = 0; i < steps.Count; i++)
                {
                    var st = steps[i];
                    if (st == null || st.Logic == null || st.Handler == null) return "step" + i + " 结构异常";
                    if (st.Logic.chosenAbility != 30) continue;   // 既有原子（LineA.* 等）原样保留
                    AtomRowHandler mine = null;
                    if (st.Handler == AtomAddStatsHandler.Instance) mine = BuffOthersBulkStatsHandler.Instance;
                    else if (st.Handler == AtomAddTraitHandler.Instance) mine = BuffOthersBulkTraitHandler.Instance;
                    else return "step" + i + " ca30 行由非预期 handler " + (st.Kind ?? "?") + " 认领";
                    var dc = MakeDecodeContext(card, tc, st, cid, display);
                    string why;
                    AtomRowDecodeOutcome oc = mine.TryDecodeRow(dc, st, out why);
                    if (oc != AtomRowDecodeOutcome.Accepted) return "step" + i + " 本帧复核未通过：" + (why ?? oc.ToString());
                    st.Handler = mine; st.Kind = mine.Kind;
                }
                return null;
            }

            /// <summary>路径 B：整卡每行皆 ca30 bt1/bt3 的纯增益卡逐行解码（含 fm==1 的 bt3）；任一不合返回 false。</summary>
            static bool BuffOthersBulkDecodePureCa30(CardDef card, CardAbilitiesTruth.CardDto tc, string cid, string display, out List<AtomRowComposerRowPlan> steps, out string why)
            {
                steps = null; why = null;
                var lgs = tc.abilities[0].logic;
                for (int i = 0; i < lgs.Length; i++)
                {
                    var g = lgs[i];
                    if (g.chosenAbility != 30) { why = "路径 B 只收整卡全 ca30（logic[" + i + "] ca=" + g.chosenAbility + "）"; return false; }
                    var b = g.buff;
                    if (b == null || PilotTruthBuffNeutral(b) || (b.buffType != 1 && b.buffType != 3)) { why = "路径 B 只收整卡 ca30 bt1/bt3（logic[" + i + "]）"; return false; }
                }
                var list = new List<AtomRowComposerRowPlan>(lgs.Length);
                for (int li = 0; li < lgs.Length; li++)
                {
                    var lg = lgs[li];
                    var row = new AtomRowComposerRowPlan { AbilityIndex = 0, LogicIndex = li, Ca = 30, Logic = lg, Modifiers = AtomRowModifiers.FromLogic(lg) };
                    AtomRowTargetSpec spec; string aw;
                    AtomRowTargetAdapter adapter = BuffOthersBulkClassifyUnit(tc, li, lg, out spec, out aw);
                    if (adapter == null || spec == null) { why = "logic[" + li + "] " + (aw ?? "目标适配器未命中"); return false; }
                    row.Target = spec; row.TargetAdapter = adapter;
                    var dc = new AtomRowDecodeContext { Card = card, Truth = tc, Ability = tc.abilities[0], AbilityIndex = 0, LogicIndex = li, CardId = cid, DisplayName = string.IsNullOrEmpty(display) ? cid : display, Target = spec };
                    AtomRowHandler mine = lg.buff.buffType == 1 ? (AtomRowHandler)BuffOthersBulkStatsHandler.Instance : BuffOthersBulkTraitHandler.Instance;
                    string dw;
                    AtomRowDecodeOutcome oc = mine.TryDecodeRow(dc, row, out dw);
                    if (oc != AtomRowDecodeOutcome.Accepted || row.Payload == null) { why = "logic[" + li + "] " + (dw ?? oc.ToString()); return false; }
                    row.Handler = mine; row.Kind = mine.Kind;
                    list.Add(row);
                }
                steps = list;
                return true;
            }

            internal override bool TryDecodeTruth(CardDef card, CardAbilitiesTruth.CardDto tc, out AtomRowComposerPlan plan, out string why)
            {
                plan = null; why = null;
                if (card == null || string.IsNullOrEmpty(card.Id)) { why = "card 为空"; return false; }
                string lw = BuffOthersBulkLegacyOwnerWhy(card);
                if (lw != null) { why = "让路 " + lw + "（已落账旧结构化战术 owner 优先）"; return false; }
                // 普通战术 = 运行期 SpellType==0（与既有 StructuredEnchantBuff 的普通战术闸同口径；truth CardDto 不含 spellType）。
                // 台账 card_type=tactic 的 297 行全为 spellType0；card_type=defence 的 16 行（ASH56/TL55 等）为 210 ⇒ Defense 另族，本帧不认领。
                if (card.SpellType != 0) { why = "运行期 SpellType=" + card.SpellType + "≠0（只收普通战术 spellType0；防御卡 Defence=210 另族不归本帧）"; return false; }
                string gw = BuffOthersBulkCardGateWhy(tc);
                if (gw != null) { why = gw; return false; }
                var ab = tc.abilities[0];
                var lgs = ab.logic;
                string cid = tc.id ?? "?";
                string display = string.IsNullOrEmpty(tc.name) ? cid : tc.name;
                List<AtomRowComposerRowPlan> steps = null; string whyA;
                bool okA = AtomComposerDecodeRowList(card, tc, 0, cid, display, out steps, out whyA);
                if (okA && steps != null)
                {
                    string sw = BuffOthersBulkAdoptSteps(card, tc, cid, display, steps);
                    if (sw != null) { why = sw; return false; }
                }
                else
                {
                    // 路径 A 失败：只有「单行被内置 <2 拒」或「fm==1 的 bt3 被内置 AddTrait 拒」等纯 ca30 形才交路径 B 逐行自解。
                    string whyB;
                    if (!BuffOthersBulkDecodePureCa30(card, tc, cid, display, out steps, out whyB))
                    {
                        why = "路径A:" + (whyA ?? "?") + "；路径B:" + (whyB ?? "?");
                        return false;
                    }
                }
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

            /// <summary>运行期投影：复用内置 trigger0_tactic 的通用审计体（CardDef 行/条件/载荷列/abilityBuffs 旁表审计/逐行 handler 钩）。不符 ⇒ 本帧独立 DriftRejects++ 并整卡 false。</summary>
            internal override string RuntimeProjectionWhy(CardDef card, CardAbilitiesTruth.CardDto tc, AtomRowComposerPlan plan)
            {
                string why = AtomTrigger0TacticFrame.Instance.RuntimeProjectionWhy(card, tc, plan);
                if (why != null) BuffOthersBulkNoteDrift(plan != null ? plan.CardId : (card != null ? card.Id : "?"), why);
                return why;
            }

            /// <summary>Synapse 让路：与内置帧同一守卫（chosen 带突触 ⇒ 零计数零状态让回旧复读路）。</summary>
            internal override bool PreExecutionGuard(AtomRowExecutionRequest req, AtomRowComposerPlan plan)
            {
                return AtomTrigger0TacticFrame.Instance.PreExecutionGuard(req, plan);
            }

            /// <summary>本帧自有调度（⛔ 不调用 base.Dispatch ⇒ 不增减内置 v23 九计数）：runs++ → 逐行 steps++ → handler.ExecuteRow（本帧原子/既有 LineA 原子）→ hits/declined；令牌 atombob:&lt;CardId&gt;#seq 只作 Tsb Src 标签。</summary>
            internal override bool Dispatch(AtomRowExecutionRequest req, AtomRowComposerPlan plan, List<UnitState>[] resolved, out int fired)
            {
                fired = 0;
                if (req == null || req.Ctx == null || plan == null || plan.Steps == null) return false;
                var ctx = req.Ctx;
                int n = plan.Steps.Count;
                _buffOthersBulkRuns++;
                string sourceName = string.IsNullOrEmpty(req.Card != null ? req.Card.Name : null) ? plan.CardId : req.Card.Name;
                string byRoot = BuffOthersBulkLogRoot + "·" + plan.CardId;
                string castToken = "atombob:" + plan.CardId + "#" + (++_buffOthersBulkCastSeq);
                int totalHits = 0;
                for (int i = 0; i < n; i++)
                {
                    var st = plan.Steps[i];
                    if (st == null || st.Handler == null) return false;
                    var targets = resolved != null && i < resolved.Length && resolved[i] != null ? resolved[i] : new List<UnitState>();
                    _buffOthersBulkSteps++;
                    string by = byRoot + "·step" + i;
                    var ec = new AtomRowExecuteContext
                    {
                        Ctx = ctx, Owner = req.Owner, Card = req.Card, Plan = plan, Step = st, StepIndex = i, Targets = targets, By = by, ByRoot = byRoot,
                        SourceName = sourceName, CastToken = castToken, Frame = plan.Frame, Binding = plan.Binding,
                    };
                    totalHits += st.Handler.ExecuteRow(ec);
                }
                fired = totalHits;
                _buffOthersBulkHits += totalHits;
                if (totalHits == 0) _buffOthersBulkDeclined++;
                ctx.Log(byRoot + "·tactic：" + BuffOthersBulkFrameKey + " 普通战术 trigger0 buffOthers 扩面结算完成 " + n + " 步（逐行唯一原语；fired=" + fired + "）；计数[" + BuffOthersBulkCountersText() + "]");
                return true;
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  ForTest（仅供断言/诊断；与生产共用同一帧/解码/调度/原语，⛔ 生产侧别调）
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        public sealed class BuffOthersBulkSnapshot
        {
            public string CardId, Name, FrameKey;
            public int RowCount, Keyword, Targeted, MaxTargets, CardType, EphemeralTraits;
            public string[] Kind, TraitKey, EffectName, RowLogicCanons;
            public int[] Ca, Ta, BuffType, Expiry, Melee, Ranged, Armour, Health, DoNotStack, FurtherMultiplier, TraitNumber, TraitValue, DormantMelee, DormantRanged, DormantArmour, DormantHealth, DormantDamage, DormantHeal;
        }

        static BuffOthersBulkSnapshot BuffOthersBulkSnapshotOf(AtomRowComposerPlan p)
        {
            var tc = p.Truth; int n = p.Steps.Count;
            int eph = 0; if (tc.cardTraits != null) for (int i = 0; i < tc.cardTraits.Length; i++) if (BuffOthersBulkIsInertEphemeral(tc.cardTraits[i])) eph++;
            var s = new BuffOthersBulkSnapshot
            {
                CardId = p.CardId, Name = p.Name, FrameKey = p.FrameKey, RowCount = n, Keyword = tc.keyword, Targeted = tc.targeted, MaxTargets = tc.maxTargets, CardType = tc.cardType, EphemeralTraits = eph,
                Kind = new string[n], TraitKey = new string[n], EffectName = new string[n], RowLogicCanons = new string[n], Ca = new int[n], Ta = new int[n], BuffType = new int[n], Expiry = new int[n],
                Melee = new int[n], Ranged = new int[n], Armour = new int[n], Health = new int[n], DoNotStack = new int[n], FurtherMultiplier = new int[n], TraitNumber = new int[n], TraitValue = new int[n],
                DormantMelee = new int[n], DormantRanged = new int[n], DormantArmour = new int[n], DormantHealth = new int[n], DormantDamage = new int[n], DormantHeal = new int[n],
            };
            for (int i = 0; i < n; i++)
            {
                var st = p.Steps[i];
                s.Kind[i] = st.Kind; s.Ca[i] = st.Ca; s.RowLogicCanons[i] = GtCanonLogic(st.Logic) ?? "";
                s.Ta[i] = st.Target != null ? st.Target.Ta : -1; s.BuffType[i] = st.Logic != null && st.Logic.buff != null ? st.Logic.buff.buffType : 0;
                s.EffectName[i] = st.Logic != null && st.Logic.buff != null ? st.Logic.buff.effectName : null;
                var sp = st.Payload as BuffOthersBulkStatsPayload;
                if (sp != null) { s.Expiry[i] = sp.Expiry; s.Melee[i] = sp.Melee; s.Ranged[i] = sp.Ranged; s.Armour[i] = sp.Armour; s.Health[i] = sp.Health; s.DoNotStack[i] = sp.DoNotStack; s.FurtherMultiplier[i] = sp.FurtherMultiplier; s.DormantDamage[i] = sp.DormantDamage; s.DormantHeal[i] = sp.DormantHeal; }
                var tp = st.Payload as BuffOthersBulkTraitPayload;
                if (tp != null) { s.Expiry[i] = tp.Expiry; s.TraitNumber[i] = tp.TraitNumber; s.TraitValue[i] = tp.TraitValue; s.TraitKey[i] = tp.TraitKey; s.FurtherMultiplier[i] = tp.FurtherMultiplier; s.DormantMelee[i] = tp.DormantMelee; s.DormantRanged[i] = tp.DormantRanged; s.DormantArmour[i] = tp.DormantArmour; s.DormantHealth[i] = tp.DormantHealth; s.DormantDamage[i] = tp.DormantDamage; s.DormantHeal[i] = tp.DormantHeal; }
            }
            return s;
        }

        /// <summary>ForTest 纯 truth 解码：与生产 TryDecodeTruth 同一实现（占位 CardDef 只承载 id/name，无运行期作用）。返回 null=NotMine/Rejected（why 为原因），不计数。</summary>
        public static BuffOthersBulkSnapshot BuffOthersBulkDecodeSnapshotForTest(CardAbilitiesTruth.CardDto tc, out string why)
        {
            why = null;
            AtomComposerEnsureKernel();
            if (tc == null) { why = "truth 为空"; return null; }
            var placeholder = new CardDef(tc.id ?? "?", string.IsNullOrEmpty(tc.name) ? (tc.id ?? "?") : tc.name, "tactic", "", "common", "Test", 0, 0, 0, 0, spellType: 0);
            AtomRowComposerPlan plan;
            if (!BuffOthersBulkTrigger0Frame.Instance.TryDecodeTruth(placeholder, tc, out plan, out why) || plan == null) return null;
            return BuffOthersBulkSnapshotOf(plan);
        }

        /// <summary>ForTest：直接以给定 truth DTO 驱动同一帧执行体（不查 CardAbilitiesTruth.Find/不写 truth 文件/不绕过任何形状闸或唯一原语）。仅 Editor/ownerprobe L1。</summary>
        public static bool BuffOthersBulkTryExecuteForTest(BattleContext ctx, int owner, CardDef card, CardAbilitiesTruth.CardDto tc, UnitState chosen, out int fired)
        {
            fired = 0;
            if (ctx == null || card == null || tc == null || owner < 0 || owner > 1) return false;
            AtomComposerEnsureKernel();
            var frame = BuffOthersBulkTrigger0Frame.Instance;
            AtomRowComposerPlan plan; string why;
            if (!frame.TryDecodeTruth(card, tc, out plan, out why) || plan == null) return false;
            var req = new AtomRowExecutionRequest { Ctx = ctx, Owner = owner, Card = card, Chosen = chosen };
            if (!frame.PreExecutionGuard(req, plan)) return false;
            List<UnitState>[] resolved;
            if (!frame.PreResolveTargets(req, plan, out resolved)) return false;
            string deny;
            if (!frame.TryPayGate(req, plan, out deny)) return false;
            return frame.Dispatch(req, plan, resolved, out fired);
        }

        /// <summary>ForTest：对给定真值 DTO 解出 plan 后调用与生产同一 RuntimeProjectionWhy（含本帧独立 Drift 记账）。返回 null=吻合；planWhy 非空=truth 不属本帧。</summary>
        public static string BuffOthersBulkRuntimeProbeForTest(CardDef card, CardAbilitiesTruth.CardDto tc, out string planWhy)
        {
            planWhy = null;
            if (card == null || tc == null) { planWhy = "card/truth 为空"; return null; }
            AtomComposerEnsureKernel();
            var frame = BuffOthersBulkTrigger0Frame.Instance;
            AtomRowComposerPlan plan;
            if (!frame.TryDecodeTruth(card, tc, out plan, out planWhy) || plan == null) return null;
            return frame.RuntimeProjectionWhy(card, tc, plan);
        }
    }
}
