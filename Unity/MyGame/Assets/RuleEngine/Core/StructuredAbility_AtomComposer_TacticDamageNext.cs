// StructuredAbility_AtomComposer_TacticDamageNext.cs — 会话516 · 线 damage_next · 普通战术 trigger0 伤害族下一波（trigger0_tactic_damage_next）
//
// ── 定位（⛔ 不改任何旧帧/旧原子/旧 owner；本帧 Order=130 严格晚于内置(0)/damage2(5)/buffothers(5,6)/utility(100)/costchange/atom_mix(120)）──
//   只接「普通战术(cardType20 · runtime tactic · SpellType0) · 整卡恰 1 条 ability[0] · trigger0 正文」且前面所有帧都不认领的残余；
//   整卡必须至少含 1 行由本帧新原子处理（否则不重复认领既有 handler 可解形）。两类新原子（均不注册进全局表，只由本帧绑定）：
//     · TacticDamageNext.HandScaledDamage（ca10 · vo80 MinPlusMaxTimesMultiplier）：伤害 = minDamage + maxDamage × multiplierFactor，
//       multiplierFactor = 行 multiplier 条件在原版 GetTargets 下的目标数（本帧只收 ta50 inHandFiltered · enemyUnits=1 · includeMinions=1 · includeSpells=1，
//       即「敌方手牌张数」）；furtherMultiplier∈{0,1}；damageType=0 Normal；无任何休眠兄弟载荷。实卡代表：GSC59 Day of Ascension（单 ability 单行 → 整卡闭合）。
//     · TacticDamageNext.StunDormant（ca130 Stun）：只收被既有 LineA.Stun 拒掉的「带 fm=1 / 休眠 damage/buff 残块」同形；执行体只调既有唯一原语 CtlStunOne，
//       ⛔ 不读取/不施加 rows 的 damage/buff（原版 case0x82 只对 possibleTargets 逐个 AddStun，不读 damageCriteria/buff/local_178）。实卡代表：GOF30 Attack Squig 的 ca130 行。
//   ca10 行若为既有封闭形（固定 Normal / vo90 type5 随机区间 / fm∈{0,1}）则**逐字委托既有 TacticDamageBulkHandler**（s513 damage2 的 TacticDamageBulk.Damage，不复制逻辑）。
//   ⇒ GOF30 Attack Squig（单 ability 两行：ca10 固定1 + ca130 眩晕）整卡闭合；GSC59 Day of Ascension（单 ability 单行 vo80）整卡闭合。
//
// ── 原版第一权威（d:/2/tools/decomp_full/，本轮只读实读；不改锚点表）─────────────────────────────────────────────────────────────
//   R1 AbilityLogic__GetValueFromCriteria.c:113-116：case 0x50(80) ⇒ `return (param_3 + param_4 * param_8);`（minDamage + maxDamage × multiplierFactor；确定值不掷骰）。
//   R2 AbilityLogic__PlayAbility.c:181-192：uVar12=ability.logic.multiplier(+0x30)；GetTargets(multiplier,checkMaxTargets=1) 得表；targetsAffected==0(any) ⇒ local_178=1；否则 local_178=表长。
//      :234-236 `if (0 < *(int*)(logic+0x38)) local_178 = local_178 * fm`。
//   R3 AbilityLogic__PlayAbility.c:1461-1508（既有 ca10 锚点）：只读 damageCriteria(+0x40) → GetValueFromCriteria(…, local_178, …) → 建一个 DamageInfo → DealMultiDamage(目标表)。不读兄弟 buff/heal/handBuff/manaBuff/summon。
//   R4 AbilityLogic__PlayAbility.c:642-658：case 0x82(130) ⇒ `while(targets)` 逐个 `BattleManager__AddStun(...)`；**不读** damageCriteria、buff、local_178/fm（这些在 ca130 行均为休眠残块/无效果修饰）。
//   R5 既有唯一原语：RuleCore.Hurt（ca10 伤害；护甲/护盾/免疫/致死/死亡广播全归原语；战术正文 actingCard=null、kind=Spell 同 damage2）；RuleCore.CtlStunOne（ca130；免疫/重施加/时限归原语，同 LineA.Stun）。
//   R6 手牌计数唯一原语：CountEval.CountTargets(ctx, owner, MultiplierSet, cond, actor, out gap)（既有 ta50/inHandFiltered 手牌计数，公开已验证；⛔ 本帧不另写手牌遍历）。
//      运行期 multiplier 行 = 既有 CardDef.TryGetCondition(abilityIndex, logicIndex, "mult", out spec).MultiplierSet（旧 EffectResolver.ApplyMinPlusMaxTimesMultiplier 同源；已实测 GSC59 multRow=True ta50 enemy=1 minions=1 spells=1 cond=0 exclude=False）。
//
// ── 封闭形状（无卡号白名单；live truth 严格闸；任一不符 ⇒ NotMine/Rejected 零计数零 Drift 零半执行）────────────────────────────────────
//   · 卡级：truth cardType==20；runtime Type=="tactic" 且 SpellType==0；hasActive/hasAlternative==0；keyword==0；targeted∈{0,1}；maxTargets∈[0,16]；
//     cardTraits 缺席/空 或 仅惰性 ephemeral(5,0)；abilities.Length==1；ability[0]：trigger0/triggerValue0/priority0/abilityContext0/randomAbilityChoice0，
//     ability 级 target/acting/board/multiCount criteria 全严格中性；logic≥1。
//   · 旧 owner 让路（只调既有只读谓词）：TacticAtomMixLegacyOwnerWhy / StructuredDamageHealOwnsTacticCard。
//   · 行处理：
//       ca10 → 先问既有 TacticDamageBulkHandler.TryDecodeRow（固定/区间形逐字沿用）；拒绝/非其形时再问 HandScaledDamage：
//              playersAffected=0/chance=0/checkIfCasterInPlay=0；furtherMultiplier∈{0,1}；multiplier 封闭 ta50 enemyUnits=1 includeMinions=1 includeSpells=1 其余全零；
//              damage{vo=80, damageType=0, min>=0, max>=1}；兄弟 buff/summon/heal/handBuff/manaBuff 全中性（⛔ 不接受 vo80 行的休眠残块）。
//       ca130 → 只走 StunDormant：playersAffected=0/chance=0/checkIfCasterInPlay=0；multiplier 缺席/中性；fm∈{0,1}；
//              damage 中性 或 封闭固定正整数{min==max>0,type0,vo0}；buff **必须**是封闭 stun 序列化残块{buffType3,trait100(PTS),其余全零,healthValueOptions=17(已证无规则效果)}（只带 dormant damage 或仅 fm=1 的旧 [伤害+眩晕] 形 ASH45/AM42/BL73 归旧 v2 lane，本帧不截胡，truth 漂移时也不接手）；
//              heal/handBuff/manaBuff/summon 全中性；须至少一项「旧 LineA.Stun 会拒」的休眠/fm 痕迹（纯中性 fm0 形仍归既有 LineA.Stun，不重复认领）；
//              目标只收已注册封闭单位适配器（Unit）；执行只调 CtlStunOne，⛔ 不施加 damage/buff。实卡 GOF30 row1：fm=1 damage{1..1} buff{+0x8 bt3 trait100 untilPlayerTurnStart}。
//   · 其余 ca → 本帧不接。整卡至少 1 行由本帧新原子（HandScaledDamage / StunDormant）处理，否则 NotMine。
//   · 投影：复用 TacticDamageBulkRuntimeProjectionWhy（逐格审计 ability[0] 行 + 全卡索引 + abilityBuffs 休眠旁表镜像）；不一致 ⇒ 本帧独立 Drift+1、整卡 false、零计数零状态。
//   · 计数：自有 Runs/Steps/Hits/Declined/DriftRejects/CastSeq/HandScaledRows/StunRows（随内核 Reset 一并归零）；⛔ 不碰内核九计数与旧 _atomKit/v21/damage2 帧计数；被委托的既有 handler 仍各自计自身计数（如 TacticDamageBulkHandler._rolls）。
//   · 执行前守卫：chosen 带 Synapse ⇒ 让回旧路（同 damage2/AtomMix 口径，零计数零状态）。
// =====================================================================================================================================================
using System;
using System.Collections.Generic;
using System.Text;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        internal const string TacticDamageNextFrameKey = "trigger0_tactic_damage_next";
        internal const string TacticDamageNextKindHandScaled = "TacticDamageNext.HandScaledDamage";
        internal const string TacticDamageNextKindStunDormant = "TacticDamageNext.StunDormant";
        internal const string TacticDamageNextLogRoot = "原子引擎[TacticDamageNext]";

        // ── 私有载荷（只读值，不写回 truth/CardDef）────────────────────────────────────────────────────────────
        internal sealed class TacticDamageNextHandScaledPayload : AtomRowPayload
        {
            internal int Min, Max, DamageType, ValueOptions, FurtherMultiplier;
        }
        internal sealed class TacticDamageNextStunPayload : AtomRowPayload
        {
            internal int Ca, FurtherMultiplier, DormantFixedDamage, DormantStunBuff;
        }

        // ── 独立计数（只经本文件读写；不触碰内核/旧 lane/damage2 帧计数）──────────────────────────────────────────
        // M1-02：计数/令牌/去重全部落在内核台账通道（Id=AtomExecChannels.TacticDamageNext；历史令牌前缀 atomtdn 由描述符声明）；旧名只是只读兼容投影。
        static AtomExecChannel TacticDamageNextLedger { get { return AtomExecLedger.Channel(AtomExecChannels.TacticDamageNext); } }
        internal const string TacticDamageNextExtraHandScaledRows = "handScaledRows";
        internal const string TacticDamageNextExtraStunRows = "stunRows";
        internal const string TacticDamageNextExtraHurtCalls = "hurtCalls";
        internal const string TacticDamageNextExtraStunCalls = "stunCalls";

        public static int StructuredTacticDamageNextRunsForTest { get { return TacticDamageNextLedger.Runs; } }
        public static int StructuredTacticDamageNextStepsForTest { get { return TacticDamageNextLedger.Steps; } }
        public static int StructuredTacticDamageNextHitsForTest { get { return TacticDamageNextLedger.Hits; } }
        public static int StructuredTacticDamageNextDeclinedForTest { get { return TacticDamageNextLedger.Declined; } }
        public static int StructuredTacticDamageNextDriftRejectsForTest { get { return TacticDamageNextLedger.Drift; } }
        public static int StructuredTacticDamageNextHandScaledRowsForTest { get { return TacticDamageNextLedger.Extra(TacticDamageNextExtraHandScaledRows); } }
        public static int StructuredTacticDamageNextStunRowsForTest { get { return TacticDamageNextLedger.Extra(TacticDamageNextExtraStunRows); } }
        public static int StructuredTacticDamageNextHurtCallsForTest { get { return TacticDamageNextLedger.Extra(TacticDamageNextExtraHurtCalls); } }
        public static int StructuredTacticDamageNextStunCallsForTest { get { return TacticDamageNextLedger.Extra(TacticDamageNextExtraStunCalls); } }
        public static void ResetStructuredTacticDamageNextForTest() { ResetTacticDamageNextCounters(); }

        internal static void ResetTacticDamageNextCounters()
        {
            TacticDamageNextLedger.Reset();
        }
        static void TacticDamageNextNoteDrift(string cardId, string why)
        {
            if (!TacticDamageNextLedger.NoteDrift(cardId, why)) return;
            UnityEngine.Debug.LogWarning("[B569DMGN] 原子引擎 " + TacticDamageNextFrameKey + " 「" + (cardId ?? "?") + "」拒认（" + why + "）⇒ 整卡回落旧路（⛔ 不半执行、不计 runs/steps、不改状态）。");
        }
        static string TacticDamageNextCountersText()
        {
            var ch = TacticDamageNextLedger;
            return "runs=" + ch.Runs + " steps=" + ch.Steps + " hits=" + ch.Hits + " declined=" + ch.Declined + " drift=" + ch.Drift
                + " handScaledRows=" + ch.Extra(TacticDamageNextExtraHandScaledRows) + " stunRows=" + ch.Extra(TacticDamageNextExtraStunRows) + " hurtCalls=" + ch.Extra(TacticDamageNextExtraHurtCalls) + " stunCalls=" + ch.Extra(TacticDamageNextExtraStunCalls);
        }

        /// <summary>内核接线（仅由 AtomComposerEnsureKernel 在 RegisterRowComposerTacticAtomMix 之后调用一次）：只注册本帧（Order=130，战术正文帧链末位之后）。</summary>
        internal static void RegisterRowComposerTacticDamageNext()
        {
            AtomComposerRegisterEntryFrame(TacticDamageNextTrigger0Frame.Instance);
        }

        // ── 原版读取口径的纯函数解码（无状态无 RNG）──────────────────────────────────────────────────────────────
        /// <summary>vo80 行的 multiplier 条件：只收 ta50 inHandFiltered · 敌方(enemyUnits=1, friendlyUnits=0) · includeMinions=1 · includeSpells=1 · 其余池旗/排除旗/筛选/裁剪全零。</summary>
        internal static string TacticDamageNextHandCountCriteriaWhy(CardAbilitiesTruth.CriteriaDto c)
        {
            if (c == null) return "multiplier 缺席（vo80 必须有被数集合）";
            if (c.targetsAffected != 50) return "multiplier.targetsAffected=" + c.targetsAffected + "≠50(inHandFiltered)";
            if (c.friendlyUnits != 0) return "multiplier.friendlyUnits≠0（只收敌方手牌）";
            if (c.enemyUnits != 1) return "multiplier.enemyUnits≠1";
            if (c.includeMinions != 1) return "multiplier.includeMinions≠1";
            if (c.includeSpells != 1) return "multiplier.includeSpells≠1";
            if (c.includeHero != 0 || c.includeRemnants != 0 || c.includeWhispers != 0 || c.includeWeapons != 0 || c.includeHeroParts != 0 || c.includeSelf != 0) return "multiplier 池旗非封闭形（hero/remnants/whispers/weapons/heroParts/self 须全 0）";
            if (c.excludeNotSelf != 0 || c.excludeSimilarCards != 0 || c.excludeTargetted != 0 || c.excludeFriendlyHero != 0 || c.excludeEnemyHero != 0) return "multiplier 排除旗非零";
            if (c.chosenArmy != 0 || c.armyFilter != 0 || c.keywordFilter != 0 || c.excludeRace != 0 || c.traitsFilter != 0 || c.excludeTrait != 0) return "multiplier 阵营/关键词/特性筛选非零";
            if (c.conditionsFilter != 0 || c.excludeCondition != 0) return "multiplier 条件筛选非零";
            if (c.attackFilter != 0 || c.attackFilterOption != 0 || c.currentHealthFilter != 0 || c.currentHealthFilterOption != 0 || c.manaCostFilter != 0 || c.manaCostFilterOption != 0 || c.rarityFilter != 0 || c.rarityFilterOption != 0) return "multiplier 数值筛选非零";
            if (c.spellType != 0 || c.selectFromChooseResolution != 0) return "multiplier spellType/selectFromChooseResolution 非零";
            if (c.filterSpecificCards != null && c.filterSpecificCards.Length > 0) return "multiplier filterSpecificCards 非空";
            if (c.excludeEnchantments != null && c.excludeEnchantments.Length > 0) return "multiplier excludeEnchantments 非空";
            if (c.maxTargets != 0) return "multiplier.maxTargets=" + c.maxTargets + "≠0（只收全手牌不裁剪）";
            if (c.targetSelectMethod != 0) return "multiplier.targetSelectMethod≠0";
            return null;
        }

        /// <summary>HandScaledDamage 行解码（ca10 · vo80）。只收纯 Normal 确定值公式；兄弟载荷须全中性。</summary>
        internal static bool TacticDamageNextDecodeHandScaled(CardAbilitiesTruth.LogicDto lg, out TacticDamageNextHandScaledPayload payload, out string why)
        {
            payload = null; why = null;
            if (lg == null) { why = "logic 为 null"; return false; }
            if (lg.chosenAbility != 10) { why = "chosenAbility=" + lg.chosenAbility + "≠10"; return false; }
            if (lg.playersAffected != 0) { why = "playersAffected=" + lg.playersAffected + "≠0"; return false; }
            if (lg.chanceOfHappening != 0) { why = "chanceOfHappening=" + lg.chanceOfHappening + "≠0"; return false; }
            if (lg.checkIfCasterInPlay != 0) { why = "checkIfCasterInPlay≠0"; return false; }
            int fm = lg.furtherMultiplier;
            if (fm != 0 && fm != 1) { why = "furtherMultiplier=" + fm + "∉{0,1}"; return false; }
            string mw = TacticDamageNextHandCountCriteriaWhy(lg.multiplier);
            if (mw != null) { why = mw; return false; }
            var d = lg.damage;
            if (d == null) { why = "damage 缺席"; return false; }
            if (d.valueOptions != 80) { why = "valueOptions=" + d.valueOptions + "≠80"; return false; }
            if (d.damageType != 0) { why = "vo80 damageType=" + d.damageType + "≠0(Normal)"; return false; }
            if (d.minDamage < 0 || d.maxDamage < 1) { why = "vo80 damage{" + d.minDamage + ".." + d.maxDamage + "} 须 min>=0,max>=1"; return false; }
            if (!PilotTruthBuffNeutral(lg.buff) || !PilotTruthSummonNeutral(lg.summon) || !PilotTruthHealNeutral(lg.heal) || !AtomRowComposerHandBuffNeutral(lg.handBuff) || !PilotTruthManaNeutral(lg.manaBuff))
            { why = "vo80 行带非中性兄弟载荷（本原子只收纯伤害形；休眠残块不接受）"; return false; }
            payload = new TacticDamageNextHandScaledPayload { Min = d.minDamage, Max = d.maxDamage, DamageType = 0, ValueOptions = 80, FurtherMultiplier = fm };
            return true;
        }

        /// <summary>ca130 行里唯一的休眠 stun 序列化残块封闭形：buffType3(addTrait) · trait100(stun) · untilPlayerTurnStart=1 · 其余变更全零（healthValueOptions=17 已证无规则效果）。</summary>
        internal static bool TacticDamageNextIsDormantStunBuff(CardAbilitiesTruth.BuffDto b)
        {
            if (b == null) return false;
            return b.buffType == 3 && b.trait == 100 && b.traitValue == 0 && b.untilPlayerTurnStart == 1 && b.untilEndOfTurn == 0 && b.untilEnemyTurnStart == 0 && b.untilFollowingPlayerTurnStart == 0 && b.untilNextAttack == 0
                && b.triggerEnchantAnim == 0 && b.extrinsic == 0 && b.extrinsicVariable == 0 && b.newRace == 0
                && b.meleeAttackChange == 0 && b.meleeAttackValueOptions == 0 && b.rangeAttackChange == 0 && b.rangeAttackValueOptions == 0
                && b.armourChange == 0 && b.armourValueOptions == 0 && b.healthChange == 0 && b.healthValueOptions == 17
                && b.costChange == 0 && b.costValueOptions == 0 && b.randomValueChange == 0 && b.permanentBuff == 0 && b.doNotStack == 0 && b.markOfChaosType == 0 && b.daemonHostType == 0 && b.mutationType == 0
                && string.IsNullOrEmpty(b.effectName) && string.IsNullOrEmpty(b.effectText) && (b.enchantment == null || (b.enchantment.m_FileID == 0 && b.enchantment.m_PathID == 0));
        }

        /// <summary>StunDormant 行解码（ca130）。只收带 fm=1 或封闭休眠 damage/buff 残块、且被既有 LineA.Stun 拒掉的同形；纯中立 fm0 形不重复认领。</summary>
        internal static bool TacticDamageNextDecodeStunDormant(CardAbilitiesTruth.LogicDto lg, out TacticDamageNextStunPayload payload, out string why)
        {
            payload = null; why = null;
            if (lg == null) { why = "logic 为 null"; return false; }
            if (lg.chosenAbility != 130) { why = "chosenAbility=" + lg.chosenAbility + "≠130"; return false; }
            if (lg.playersAffected != 0) { why = "playersAffected=" + lg.playersAffected + "≠0"; return false; }
            if (lg.chanceOfHappening != 0) { why = "chanceOfHappening=" + lg.chanceOfHappening + "≠0"; return false; }
            if (lg.checkIfCasterInPlay != 0) { why = "checkIfCasterInPlay≠0"; return false; }
            int fm = lg.furtherMultiplier;
            if (fm != 0 && fm != 1) { why = "furtherMultiplier=" + fm + "∉{0,1}"; return false; }
            if (!AtomRowComposerCriteriaStrictNeutral(lg.multiplier)) { why = "multiplier 非缺席（stun 支不读 local_178 倍率表；封闭形只收缺席）"; return false; }
            bool dmgNeutral = PilotTruthDamageNeutral(lg.damage);
            bool dmgFixed = !dmgNeutral && lg.damage != null && lg.damage.valueOptions == 0 && lg.damage.damageType == 0 && lg.damage.minDamage > 0 && lg.damage.minDamage == lg.damage.maxDamage;
            if (!dmgNeutral && !dmgFixed) { why = "ca130 休眠 damage 非封闭形（只收中性或固定正整数 min==max>0/type0/vo0）"; return false; }
            bool buffNeutral = PilotTruthBuffNeutral(lg.buff);
            bool buffStunDormant = !buffNeutral && TacticDamageNextIsDormantStunBuff(lg.buff);
            if (!buffNeutral && !buffStunDormant) { why = "ca130 休眠 buff 非封闭 stun 残块形"; return false; }
            if (!PilotTruthHealNeutral(lg.heal) || !AtomRowComposerHandBuffNeutral(lg.handBuff) || !PilotTruthManaNeutral(lg.manaBuff) || !PilotTruthSummonNeutral(lg.summon))
            { why = "ca130 兄弟载荷 heal/handBuff/manaBuff/summon 非中性（本原子只收休眠 stun 残块形）"; return false; }
            if (fm == 0 && dmgNeutral && buffNeutral) { why = "纯中立 ca130 眩晕形归既有 LineA.Stun（本帧只收被其拒掉的 fm=1/休眠残块同形）"; return false; }
            // 封闭锚点：必须是带「休眠 stun 序列化残块」的形（GOF30 row1 实证）。dormant fixed damage 单独出现/仅 fm=1 的 [伤害+眩晕] 形是旧 v2 lane 的领地
            // （ASH45/AM42/BL73：ca130 带固定 damage、buff 中性），⛔ 本帧不接手旧 lane 在 truth 漂移时落下来的同类行。
            if (!buffStunDormant) { why = "ca130 无休眠 stun 序列化残块（只收 bt3/trait100/PTS 形；dormant-damage-only/fm1-only 的旧 [伤害+眩晕] lane 形让回旧 owner，漂移时也不截胡）"; return false; }
            payload = new TacticDamageNextStunPayload { Ca = 130, FurtherMultiplier = fm, DormantFixedDamage = dmgFixed ? 1 : 0, DormantStunBuff = buffStunDormant ? 1 : 0 };
            return true;
        }

        // ── 新行原子（⛔ 不注册进全局 _atomRowHandlersByKind：只由本帧绑定/调度）────────────────────────────────────────
        /// <summary>vo80 求值（原版 GetValueFromCriteria.c:113-116 + PlayAbility.c:234-236）：min + max × (目标数 × fm)，fm=0 视为不乘。</summary>
        internal static int TacticDamageNextHandScaledAmount(int min, int max, int count, int furtherMultiplier)
        {
            int fm = furtherMultiplier > 0 ? furtherMultiplier : 1;
            return min + max * (count * fm);
        }
        /// <summary>只读纯函数门（断言用）：直接验证 vo80 公式的算术口径。</summary>
        public static int TacticDamageNextHandScaledAmountForTest(int min, int max, int count, int furtherMultiplier) { return TacticDamageNextHandScaledAmount(min, max, count, furtherMultiplier); }

        internal sealed class TacticDamageNextHandScaledHandler : AtomRowHandler
        {
            internal static readonly TacticDamageNextHandScaledHandler Instance = new TacticDamageNextHandScaledHandler();
            TacticDamageNextHandScaledHandler() { }
            internal override string Kind { get { return TacticDamageNextKindHandScaled; } }
            internal override TargetPayloadRole TargetRole { get { return TargetPayloadRole.Damage; } }
            internal override AtomRowDecodeOutcome TryDecodeRow(AtomRowDecodeContext dc, AtomRowComposerRowPlan row, out string why)
            {
                why = null;
                if (row == null || row.Logic == null || row.Logic.chosenAbility != 10) return AtomRowDecodeOutcome.NotMine;
                TacticDamageNextHandScaledPayload pl;
                if (!TacticDamageNextDecodeHandScaled(row.Logic, out pl, out why)) return AtomRowDecodeOutcome.Rejected;
                row.Payload = pl;
                return AtomRowDecodeOutcome.Accepted;
            }
            internal override string RuntimeProjectionWhy(AtomRowProjectionContext pc)
            {
                if (pc == null || pc.Card == null) return "HandScaled 投影上下文为空";
                var pl = pc.Step != null ? pc.Step.Payload as TacticDamageNextHandScaledPayload : null;
                if (pl == null) return "HandScaled 载荷缺失";
                CardDef.ConditionSpec ms;
                if (!pc.Card.TryGetCondition(pc.AbilityIndex, pc.LogicIndex, "mult", out ms) || ms == null || ms.MultiplierSet == null) return "HandScaled runtime mult 条件行缺失（CardDef.TryGetCondition）";
                if (ms.Exclude) return "HandScaled runtime mult 行 Exclude=true（truth 无排除）";
                var set = ms.MultiplierSet;
                if (set.TargetsAffected != 50 || set.FriendlyUnits != 0 || set.EnemyUnits != 1 || set.IncludeMinions != 1 || set.IncludeSpells != 1 || set.IncludeHero != 0 || set.IncludeRemnants != 0 || set.MaxTargets != 0)
                    return "HandScaled runtime mult 集合与 truth ta50 敌方手牌(minions+spells) 投影不一致";
                return null;
            }
            internal override int ExecuteRow(AtomRowExecuteContext ec)
            {
                var p = (TacticDamageNextHandScaledPayload)ec.Step.Payload;
                var ctx = ec.Ctx; var targets = ec.Targets; string by = ec.By;
                TacticDamageNextLedger.AddExtra(TacticDamageNextExtraHandScaledRows, 1);
                CardDef.ConditionSpec ms; string gap = null; int? cnt = null;
                if (ec.Card != null && ec.Card.TryGetCondition(0, ec.Step.LogicIndex, "mult", out ms) && ms != null && ms.MultiplierSet != null && !ms.Exclude)
                    cnt = CountEval.CountTargets(ctx, ec.Owner, ms.MultiplierSet, ms.Condition, null, out gap);
                if (!cnt.HasValue)
                {
                    ctx.Log(by + "：ca10 vo80 HandScaledDamage 数不出 multiplier 目标数（" + (gap ?? "runtime mult 条件行缺失") + "）⇒ 本行不造成伤害、不掷骰");
                    return 0;
                }
                int fm = p.FurtherMultiplier > 0 ? p.FurtherMultiplier : 1;
                int amount = TacticDamageNextHandScaledAmount(p.Min, p.Max, cnt.Value, fm);
                ctx.Log(by + "：ca10 vo80 HandScaledDamage 公式 min + max × 目标数 = " + p.Min + " + " + p.Max + " × " + cnt.Value + (fm != 1 ? (" × fm " + fm) : "") + " = " + amount + "（敌方手牌计数经既有 CountEval.CountTargets · ta50 enemy hand · Normal 确定值不掷骰）");
                int stepHits = 0, deadSkipped = 0;
                for (int k = 0; k < targets.Count; k++)
                {
                    var t = targets[k];
                    if (t == null) continue;
                    if (!t.IsAlive)
                    {
                        deadSkipped++;
                        ctx.Log(by + "：「" + (t.Name ?? "?") + "」 vo80 " + amount + " 点 ⇒ 目标已死/已离场，跳过 Hurt（不计命中、不掷骰）");
                        continue;
                    }
                    int hp0 = t.Health, mhp0 = t.MaxHealth;
                    TacticDamageNextLedger.AddExtra(TacticDamageNextExtraHurtCalls, 1);
                    Hurt(ctx, t, amount, by + "·伤害", actingCard: null, deathType: DeathTypeOfSource(ctx, p.DamageType), kind: DamageKind.Spell);
                    stepHits++;
                    ctx.Log(by + "：「" + (t.Name ?? "?") + "」 ca10 vo80 动态伤害 " + amount + " 点 Normal（min" + p.Min + "+max" + p.Max + "×敌方手牌" + cnt.Value + "）⇒ 唯一原语 Hurt(actingCard=null, kind=Spell) HP " + hp0 + "/" + mhp0 + "→" + t.Health + "/" + t.MaxHealth + (t.IsAlive ? "" : " ☠") + "（存活 " + (t.IsAlive ? 1 : 0) + "）");
                }
                ctx.Log(by + "：ca10 vo80 HandScaledDamage 汇总（shape=" + (ec.Step.TargetShape ?? "?") + " · 目标 " + targets.Count + " · 命中 " + stepHits + " · 已死跳过 " + deadSkipped + " · 掷骰 0 · 计数[" + TacticDamageNextCountersText() + "]）");
                return stepHits;
            }
        }

        internal sealed class TacticDamageNextStunDormantHandler : AtomRowHandler
        {
            internal static readonly TacticDamageNextStunDormantHandler Instance = new TacticDamageNextStunDormantHandler();
            TacticDamageNextStunDormantHandler() { }
            internal override string Kind { get { return TacticDamageNextKindStunDormant; } }
            internal override TargetPayloadRole TargetRole { get { return TargetPayloadRole.Stun; } }
            internal override AtomRowDecodeOutcome TryDecodeRow(AtomRowDecodeContext dc, AtomRowComposerRowPlan row, out string why)
            {
                why = null;
                if (row == null || row.Logic == null || row.Logic.chosenAbility != 130) return AtomRowDecodeOutcome.NotMine;
                if (dc == null || dc.Target == null || dc.Target.Subject != AtomRowTargetSubject.Unit) { why = "StunDormant 只收由已注册封闭单位目标适配器提供目标的单位行"; return AtomRowDecodeOutcome.Rejected; }
                TacticDamageNextStunPayload pl;
                if (!TacticDamageNextDecodeStunDormant(row.Logic, out pl, out why)) return AtomRowDecodeOutcome.Rejected;
                row.Payload = pl;
                return AtomRowDecodeOutcome.Accepted;
            }
            internal override int ExecuteRow(AtomRowExecuteContext ec)
            {
                var p = (TacticDamageNextStunPayload)ec.Step.Payload;
                var ctx = ec.Ctx; var targets = ec.Targets; string by = ec.By; string source = ec.SourceName;
                TacticDamageNextLedger.AddExtra(TacticDamageNextExtraStunRows, 1);
                int stepHits = 0;
                for (int k = 0; k < targets.Count; k++)
                {
                    var t = targets[k];
                    if (t == null) continue;
                    bool already = t.Has(KeywordTable.Stun);
                    TacticDamageNextLedger.AddExtra(TacticDamageNextExtraStunCalls, 1);
                    bool ok = CtlStunOne(ctx, t, by, source);
                    if (ok) stepHits++;
                    ctx.Log(by + "：「" + (t.Name ?? "?") + "」 ca130 Stun（TacticDamageNext.StunDormant · " + (ec.Step.TargetShape ?? "?") + " · fm=" + p.FurtherMultiplier + " · 休眠残块只入闸不施加 damage=" + p.DormantFixedDamage + " buff=" + p.DormantStunBuff + "）⇒ 唯一原语 CtlStunOne " + (ok ? "返回真：已施加/重施加" : "返回假（非单位/不在场/unstunnable 免疫等）") + "（施加前已眩晕 " + (already ? 1 : 0) + "）");
                }
                ctx.Log(by + "：ca130 Stun（TacticDamageNext.StunDormant · " + (ec.Step.TargetShape ?? "?") + " · 只调 CtlStunOne，不读/不施加 damage·buff·fm）⇒ 目标 " + targets.Count + " 个 · 成功 " + stepHits + "；计数[" + TacticDamageNextCountersText() + "]");
                return stepHits;
            }
        }

        // ── 卡级真值形状（纯读，无状态无 RNG）────────────────────────────────────────────────────────────────
        internal static string TacticDamageNextCardGateWhy(CardAbilitiesTruth.CardDto tc)
        {
            if (tc == null) return "truth 为空";
            if (tc.cardType != 20) return "cardType=" + tc.cardType + "≠20(Tactic)";
            if (tc.hasActiveAbility != 0 || tc.hasAlternativeAbility != 0) return "hasActiveAbility/hasAlternativeAbility 非零";
            if (tc.keyword != 0) return "keyword=" + tc.keyword + "≠0（卡级静态关键词层不归本帧）";
            if (tc.targeted != 0 && tc.targeted != 1) return "targeted=" + tc.targeted + "∉{0,1}";
            if (tc.maxTargets < 0 || tc.maxTargets > 16) return "卡级 maxTargets=" + tc.maxTargets + " 越界（只收 0..16 展示元数据）";
            if (tc.cardTraits != null && tc.cardTraits.Length != 0)
            {
                for (int i = 0; i < tc.cardTraits.Length; i++)
                {
                    if (TacticAtomMixIsInertEphemeral(tc.cardTraits[i])) continue;
                    var t = tc.cardTraits[i];
                    return "cardTraits[" + i + "]=" + (t != null ? ((t.name ?? "null") + "(" + t._trait + "," + t._traitValue + ")") : "null") + " 不在封闭集 {ephemeral(5,0)}（静态特性层不归本帧）";
                }
            }
            var abils = tc.abilities;
            if (abils == null || abils.Length < 1 || abils[0] == null) return "truth 无 abilities[0]";
            if (abils.Length != 1) return "abilities.Length=" + abils.Length + "≠1（本帧只收单 ability 整卡闭合；多 ability 后续段不归本帧）";
            var ab = abils[0];
            if (ab.trigger != 0 || ab.triggerValue != 0 || ab.priority != 0 || ab.abilityContext != 0 || ab.randomAbilityChoice != 0)
                return "ability[0] 头 trigger/triggerValue/priority/abilityContext/randomAbilityChoice 非全零（只收普通打出 trigger0 正文）";
            if (!AtomRowComposerCriteriaStrictNeutral(ab.targetCriteria) || !AtomRowComposerCriteriaStrictNeutral(ab.actingCardCriteria) || !AtomRowComposerCriteriaStrictNeutral(ab.boardCriteria) || !AtomRowComposerCriteriaStrictNeutral(ab.multiCountCriteria))
                return "ability[0] 级 target/acting/board/multiCount criteria 闸非中性";
            if (ab.logic == null || ab.logic.Length < 1) return "ability[0].logic 为空";
            return null;
        }

        /// <summary>单行解码（只读；与 TryDecodeTruth 同一路由）。返回 null=成功；否则 why。ca10 先既有 TacticDamageBulkHandler，再本帧 HandScaled；ca130 仅本帧 StunDormant。</summary>
        static string TacticDamageNextDecodeOneRow(CardDef card, CardAbilitiesTruth.CardDto tc, int li, out AtomRowComposerRowPlan row, out bool ownAtom)
        {
            row = null; ownAtom = false;
            var ab = tc.abilities[0];
            var lg = ab.logic[li];
            AtomRowTargetSpec spec = null; AtomRowTargetAdapter adapter = null;
            for (int a = 0; a < _atomRowTargetAdapterOrder.Count; a++)
            {
                var ad = _atomRowTargetAdapterOrder[a];
                AtomRowTargetSpec s; string aw;
                if (!ad.TryClassify(tc, 0, li, lg, out s, out aw)) continue;
                if (s == null) continue;
                spec = s; adapter = ad; break;
            }
            if (spec == null || adapter == null) return "logic[" + li + "] targetCriteria 非已注册封闭目标形状（ta=" + (lg.targetCriteria != null ? lg.targetCriteria.targetsAffected : -1) + "）";
            var r = new AtomRowComposerRowPlan
            {
                AbilityIndex = 0, LogicIndex = li, Ca = lg.chosenAbility, Target = spec, TargetAdapter = adapter,
                Modifiers = AtomRowModifiers.FromLogic(lg), Logic = lg,
            };
            string cid = tc.id ?? "?"; string display = string.IsNullOrEmpty(tc.name) ? cid : tc.name;
            var dc = new AtomRowDecodeContext { Card = card, Truth = tc, Ability = ab, AbilityIndex = 0, LogicIndex = li, CardId = cid, DisplayName = display, Target = spec };
            string d2why = null;
            if (lg.chosenAbility == 10)
            {
                AtomRowDecodeOutcome oc = TacticDamageBulkHandler.Instance.TryDecodeRow(dc, r, out d2why);
                if (oc == AtomRowDecodeOutcome.Accepted && r.Payload != null)
                {
                    r.Handler = TacticDamageBulkHandler.Instance; r.Kind = r.Handler.Kind; row = r; return null;
                }
                string hw;
                AtomRowDecodeOutcome hc = TacticDamageNextHandScaledHandler.Instance.TryDecodeRow(dc, r, out hw);
                if (hc == AtomRowDecodeOutcome.Accepted && r.Payload != null)
                {
                    r.Handler = TacticDamageNextHandScaledHandler.Instance; r.Kind = r.Handler.Kind; ownAtom = true; row = r; return null;
                }
                return "logic[" + li + "] ca10 不被既有 TacticDamageBulk（" + (d2why ?? oc.ToString()) + "）与本帧 HandScaled（" + (hw ?? hc.ToString()) + "）接受";
            }
            if (lg.chosenAbility == 130)
            {
                string sw;
                AtomRowDecodeOutcome sc = TacticDamageNextStunDormantHandler.Instance.TryDecodeRow(dc, r, out sw);
                if (sc == AtomRowDecodeOutcome.Accepted && r.Payload != null)
                {
                    r.Handler = TacticDamageNextStunDormantHandler.Instance; r.Kind = r.Handler.Kind; ownAtom = true; row = r; return null;
                }
                return "logic[" + li + "] ca130 不被本帧 StunDormant 接受（" + (sw ?? sc.ToString()) + "）";
            }
            return "logic[" + li + "] chosenAbility=" + lg.chosenAbility + " 不在本帧封闭集 {10(既有TacticDamageBulk / HandScaled vo80), 130(StunDormant)}";
        }

        /// <summary>运行期投影：复用 TacticDamageBulkRuntimeProjectionWhy 的 ①–⑥（卡级/索引/逐行 criteria·damage·heal·mana·buffs·summon 镜像），
        /// 仅对 ⑦ unitConditions 追加本帧 vo80 必需的 role="mult" 投影行：每个 HandScaled 行须恰有一条 Ab=0/Lg=li 的 mult 行；其它非评分行仍按旧口径判漂移。</summary>
        internal static string TacticDamageNextRuntimeProjectionWhy(CardDef card, CardAbilitiesTruth.CardDto tc, AtomRowComposerPlan plan)
        {
            string baseWhy = TacticDamageBulkRuntimeProjectionWhy(card, tc, plan);
            if (baseWhy == null) return null;
            if (!baseWhy.StartsWith("runtime unitConditions[", StringComparison.Ordinal) || baseWhy.IndexOf("role=mult", StringComparison.Ordinal) < 0) return baseWhy;
            if (card == null || tc == null || tc.abilities == null || tc.abilities.Length != 1 || tc.abilities[0] == null || tc.abilities[0].logic == null || plan == null || plan.Steps == null) return baseWhy;
            if (!card.ConditionsVersioned || card.Conditions == null) return baseWhy;
            int n = plan.Steps.Count;
            var isHand = new bool[n]; int expMult = 0;
            for (int i = 0; i < n; i++) { var st = plan.Steps[i]; if (st != null && st.Handler == TacticDamageNextHandScaledHandler.Instance) { isHand[i] = true; expMult++; } }
            var seenMult = new bool[n];
            var targetCondRows = new List<CardDef.ConditionSpec>();
            for (int i = 0; i < card.Conditions.Count; i++)
            {
                var cnd = card.Conditions[i];
                if (cnd == null) return "runtime unitConditions[" + i + "] 为空";
                if (AtomRowComposerIsScoringMetadata(cnd)) continue;
                if (cnd.Ability != 0) continue;
                if (string.Equals(cnd.Role, "target", StringComparison.Ordinal)) { targetCondRows.Add(cnd); continue; }
                if (string.Equals(cnd.Role, "mult", StringComparison.Ordinal))
                {
                    int li = cnd.Logic;
                    if (li < 0 || li >= n || !isHand[li]) return "runtime unitConditions[" + i + "] role=mult logic=" + li + " 不是本帧 HandScaled(vo80) 行 ⇒ 疑执行闸漂移";
                    if (seenMult[li]) return "runtime unitConditions[" + i + "] role=mult logic=" + li + " 重复 ⇒ 疑执行闸漂移";
                    if (cnd.MultiplierSet == null) return "runtime unitConditions[" + i + "] role=mult logic=" + li + " 缺 MultiplierSet ⇒ 疑执行闸漂移";
                    if (cnd.Condition != 0 || cnd.Exclude) return "runtime unitConditions[" + i + "] role=mult logic=" + li + " 带非零 cond/exclude（truth multiplier 不带条件筛选）⇒ 疑执行闸漂移";
                    seenMult[li] = true; continue;
                }
                return "runtime unitConditions[" + i + "] ability[0] 非评分元数据行（role=" + (cnd.Role ?? "null") + " logic=" + cnd.Logic + " cond=" + cnd.Condition + "）⇒ 疑执行闸漂移";
            }
            for (int li = 0; li < n; li++) if (isHand[li] && !seenMult[li]) return "runtime unitConditions 缺 HandScaled logic=" + li + " 的 role=mult 投影行 ⇒ 疑执行闸漂移";
            var tc0 = new CardAbilitiesTruth.CardDto { abilities = new[] { tc.abilities[0] } };
            string tcw = AtomRowComposerRuntimeTargetConditionsWhy(tc0, targetCondRows);
            if (tcw != null) return tcw;
            return null;
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════
        //  入口帧 · trigger0_tactic_damage_next（Order=130；严格晚于全部既有战术正文帧）
        // ════════════════════════════════════════════════════════════════════════════════════════════════
        internal sealed class TacticDamageNextTrigger0Frame : AtomRowEntryFrame
        {
            internal static readonly TacticDamageNextTrigger0Frame Instance = new TacticDamageNextTrigger0Frame();
            TacticDamageNextTrigger0Frame() { }
            internal override string FrameKey { get { return TacticDamageNextFrameKey; } }
            /// <summary>Order=130：严格晚于内置(0)/SelfBuff(-10)/BuffOthers2/3(5,6)/CostChange(-20)/DamageBulk(5)/Utility(100)/AtomMix(120) 等全部既有正文帧；只在它们都不认领的残余上工作。</summary>
            internal override int Order { get { return 130; } }
            internal override int TriggerKind { get { return 0; } }
            internal override bool RequiresPayment { get { return false; } }
            internal override bool IsEligible(CardDef card, CardAbilitiesTruth.CardDto tc) { return card != null && tc != null && !string.IsNullOrEmpty(card.Id); }

            internal override bool TryDecodeTruth(CardDef card, CardAbilitiesTruth.CardDto tc, out AtomRowComposerPlan plan, out string why)
            {
                plan = null; why = null;
                if (card == null || string.IsNullOrEmpty(card.Id)) { why = "card 为空"; return false; }
                if (tc == null) { why = "truth 为空"; return false; }
                if (!string.Equals(card.Type, "tactic", StringComparison.OrdinalIgnoreCase)) { why = "runtime card.Type=" + (card.Type ?? "null") + "≠tactic（非普通战术不归本帧）"; return false; }
                if (card.SpellType != 0) { why = "runtime SpellType=" + card.SpellType + "≠0（只收普通战术 spellType0； Defence210/Other90/260 等另族不归本帧）"; return false; }
                string gw = TacticDamageNextCardGateWhy(tc);
                if (gw != null) { why = gw; return false; }
                // M1-03：集中守卫（第一道=原 TacticAtomMixLegacyOwnerWhy 同表同串；第二道=StructuredDamageHeal 旧文案）。
                string lw = AtomLegacyOwnerGuard.Why(AtomLegacyOwnerScope.TacticAtomMix, card);
                if (lw != null) { why = lw; return false; }
                string dh = AtomLegacyOwnerGuard.Why(AtomLegacyOwnerScope.DamageHealYield, card);
                if (dh != null) { why = dh; return false; }
                var ab = tc.abilities[0];
                var lgs = ab.logic;
                var steps = new List<AtomRowComposerRowPlan>(lgs.Length);
                bool anyOwn = false;
                for (int li = 0; li < lgs.Length; li++)
                {
                    if (lgs[li] == null) { why = "logic[" + li + "] 为 null"; return false; }
                    AtomRowComposerRowPlan row; bool own; string rw = TacticDamageNextDecodeOneRow(card, tc, li, out row, out own);
                    if (rw != null || row == null) { why = rw ?? ("logic[" + li + "] 行解码失败"); return false; }
                    if (row.Target == null || row.Target.Subject != AtomRowTargetSubject.Unit) { why = "logic[" + li + "] 目标适配器 " + (row.TargetAdapter != null ? row.TargetAdapter.Shape : "?") + " 非单位 Subject"; return false; }
                    if (own) anyOwn = true;
                    steps.Add(row);
                }
                if (!anyOwn) { why = "全部行均可由既有 handler 解（无 HandScaled/StunDormant 新原子行）⇒ 不重复认领"; return false; }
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

            internal override string RuntimeProjectionWhy(CardDef card, CardAbilitiesTruth.CardDto tc, AtomRowComposerPlan plan)
            {
                string why = TacticDamageNextRuntimeProjectionWhy(card, tc, plan);
                if (why != null) TacticDamageNextNoteDrift(plan != null ? plan.CardId : (card != null ? card.Id : "?"), why);
                return why;
            }

            internal string RuntimeProjectionWhyScratchForTest(CardDef card, CardAbilitiesTruth.CardDto tc, AtomRowComposerPlan plan)
            {
                return TacticDamageNextRuntimeProjectionWhy(card, tc, plan);
            }

            internal override bool PreExecutionGuard(AtomRowExecutionRequest req, AtomRowComposerPlan plan)
            {
                if (req == null || req.Ctx == null || plan == null) return false;
                var chosen = req.Chosen;
                if (chosen != null && chosen.Has(KeywordTable.Synapse))
                {
                    req.Ctx.Log("原子引擎[" + TacticDamageNextFrameKey + "]·" + plan.CardId + "：chosen 带突触（Synapse）⇒ 不认领、让回旧复读路（零计数、零状态）");
                    return false;
                }
                return true;
            }

            /// <summary>自有调度（⛔ 不调用 base.Dispatch ⇒ 不增减内置 v23 九计数/damage2 帧计数）：runs++ → 逐行 steps++ → handler.ExecuteRow（Hurt / CtlStunOne 唯一原语）→ hits/declined。</summary>
            internal override bool Dispatch(AtomRowExecutionRequest req, AtomRowComposerPlan plan, List<UnitState>[] resolved, out int fired)
            {
                fired = 0;
                if (req == null || req.Ctx == null || plan == null || plan.Steps == null) return false;
                var ctx = req.Ctx;
                int n = plan.Steps.Count;
                var run = AtomExecLedger.BeginRun(AtomExecChannels.TacticDamageNext, plan.CardId);
                string sourceName = string.IsNullOrEmpty(req.Card != null ? req.Card.Name : null) ? plan.CardId : req.Card.Name;
                string byRoot = TacticDamageNextLogRoot + "·" + plan.CardId;
                string castToken = run.CastToken;
                int totalHits = 0;
                for (int i = 0; i < n; i++)
                {
                    var st = plan.Steps[i];
                    if (st == null || st.Handler == null) return false;
                    var targets = resolved != null && i < resolved.Length && resolved[i] != null ? resolved[i] : new List<UnitState>();
                    string atomKind = run.Step(AtomExecAtomKindOf(st));
                    string by = byRoot + "·step" + i;
                    var ec = new AtomRowExecuteContext
                    {
                        Ctx = ctx, Owner = req.Owner, Card = req.Card, Plan = plan, Step = st, StepIndex = i, Targets = targets, By = by, ByRoot = byRoot,
                        SourceName = sourceName, CastToken = castToken, Frame = plan.Frame, Binding = plan.Binding,
                    };
                    int stepHits = st.Handler.ExecuteRow(ec);
                    run.StepDone(atomKind, stepHits);
                    totalHits += stepHits;
                }
                fired = totalHits;
                run.Finish(totalHits);
                ctx.Log(byRoot + "·tactic：" + TacticDamageNextFrameKey + " 普通战术 trigger0 整卡闭合结算完成 " + n + " 步（逐行委托既有唯一原语；fired=" + fired + "）；计数[" + TacticDamageNextCountersText() + "]");
                return true;
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════
        //  ForTest（只读诊断；与生产同一份帧/解码/调度/原语）
        // ════════════════════════════════════════════════════════════════════════════════════════════════
        public sealed class TacticDamageNextSnapshot
        {
            public string CardId, Name, FrameKey;
            public int RowCount, CardMaxTargets, Targeted, CardType, Keyword;
            public string[] Kind, Shape;
            public int[] Ca, Ta, Amount, MaxAmount, DamageType, ValueOptions, FurtherMultiplier;
        }

        static TacticDamageNextSnapshot TacticDamageNextSnapshotOf(AtomRowComposerPlan p)
        {
            var tc = p.Truth; int n = p.Steps.Count;
            var s = new TacticDamageNextSnapshot
            {
                CardId = p.CardId, Name = p.Name, FrameKey = p.FrameKey, RowCount = n, CardMaxTargets = tc.maxTargets, Targeted = tc.targeted, CardType = tc.cardType, Keyword = tc.keyword,
                Kind = new string[n], Shape = new string[n], Ca = new int[n], Ta = new int[n], Amount = new int[n], MaxAmount = new int[n], DamageType = new int[n], ValueOptions = new int[n], FurtherMultiplier = new int[n],
            };
            for (int i = 0; i < n; i++)
            {
                var st = p.Steps[i];
                s.Kind[i] = st.Kind; s.Ca[i] = st.Ca; s.Shape[i] = st.Target != null ? st.Target.Shape : null; s.Ta[i] = st.Target != null ? st.Target.Ta : -1;
                s.FurtherMultiplier[i] = st.Logic != null ? st.Logic.furtherMultiplier : 0;
                var hp = st.Payload as TacticDamageNextHandScaledPayload;
                if (hp != null) { s.Amount[i] = hp.Min; s.MaxAmount[i] = hp.Max; s.DamageType[i] = hp.DamageType; s.ValueOptions[i] = hp.ValueOptions; s.FurtherMultiplier[i] = hp.FurtherMultiplier; }
                var sp = st.Payload as TacticDamageNextStunPayload;
                
                var bp = st.Payload as TacticDamageBulkPayload;
                if (bp != null) { s.Amount[i] = bp.Amount; s.MaxAmount[i] = bp.MaxAmount; s.DamageType[i] = bp.DamageType; s.ValueOptions[i] = bp.ValueOptions; }
            }
            return s;
        }

        /// <summary>纯 truth 解码诊断（占位 CardDef 只承载 id/name/type=tactic/SpellType0）。返回 null=NotMine/Rejected（why=原因），不计数不改状态。</summary>
        public static TacticDamageNextSnapshot TacticDamageNextDecodeTruthForTest(CardAbilitiesTruth.CardDto tc, out string why)
        {
            why = null;
            AtomComposerEnsureKernel();
            if (tc == null) { why = "truth 为空"; return null; }
            var ph = new CardDef(tc.id ?? "?", tc.name ?? tc.id ?? "?", "tactic", "", "common", "Test", 0, 0, 0, 0, spellType: 0);
            AtomRowComposerPlan plan;
            if (!TacticDamageNextTrigger0Frame.Instance.TryDecodeTruth(ph, tc, out plan, out why) || plan == null) return null;
            return TacticDamageNextSnapshotOf(plan);
        }

        /// <summary>对真 CardDef 跑生产同一帧解码+投影（只读）：返回 "PLAN rows=N projection=ok ..." / "NOTMINE: why" / "DRIFT: why"。</summary>
        public static string TacticDamageNextFrameDiagForTest(CardDef card)
        {
            AtomComposerEnsureKernel();
            var tc = card != null ? CardAbilitiesTruth.Find(card != null ? card.Id : null) : null;
            if (tc == null) return "NOTRUTH";
            AtomRowComposerPlan plan; string why;
            if (!TacticDamageNextTrigger0Frame.Instance.TryDecodeTruth(card, tc, out plan, out why) || plan == null) return "NOTMINE: " + why;
            string pj = TacticDamageNextTrigger0Frame.Instance.RuntimeProjectionWhyScratchForTest(card, tc, plan);
            if (pj != null) return "DRIFT: " + pj;
            var sb = new StringBuilder("PLAN rows=" + plan.Steps.Count + " projection=ok");
            for (int i = 0; i < plan.Steps.Count; i++) { var st = plan.Steps[i]; sb.Append(" | step").Append(i).Append('=').Append(st.Kind).Append('@').Append(st.TargetShape); }
            return sb.ToString();
        }

        /// <summary>真执行诊断：与生产 TryExecuteStructuredAtomTactic 同一帧路径（decode → 投影 → 守卫 → 预解 → Dispatch）。返回 true=本帧已整卡结算。</summary>
        public static bool TacticDamageNextTryExecuteForTest(BattleContext ctx, int owner, CardDef card, CardAbilitiesTruth.CardDto tc, UnitState chosen, out int fired)
        {
            fired = 0;
            AtomComposerEnsureKernel();
            if (ctx == null || card == null || tc == null || owner < 0 || owner > 1) return false;
            AtomRowComposerPlan plan; string why;
            if (!TacticDamageNextTrigger0Frame.Instance.TryDecodeTruth(card, tc, out plan, out why) || plan == null) return false;
            string pj = TacticDamageNextTrigger0Frame.Instance.RuntimeProjectionWhy(card, tc, plan);
            if (pj != null) return false;
            var req = new AtomRowExecutionRequest { Ctx = ctx, Owner = owner, Card = card, Chosen = chosen };
            if (!TacticDamageNextTrigger0Frame.Instance.PreExecutionGuard(req, plan)) return false;
            List<UnitState>[] resolved;
            if (!TacticDamageNextTrigger0Frame.Instance.PreResolveTargets(req, plan, out resolved)) return false;
            plan.CardId = card.Id; plan.Name = string.IsNullOrEmpty(card.Name) ? (string.IsNullOrEmpty(tc.name) ? card.Id : tc.name) : card.Name; plan.Truth = tc; plan.Frame = TacticDamageNextTrigger0Frame.Instance; plan.FrameKey = TacticDamageNextFrameKey; plan.Lane = AtomLaneRowComposer;
            return TacticDamageNextTrigger0Frame.Instance.Dispatch(req, plan, resolved, out fired);
        }

        /// <summary>只读：本帧在全局帧序中的位置（登记核验）。</summary>
        public static string TacticDamageNextRegisteredForTest()
        {
            AtomComposerEnsureKernel();
            var sb = new StringBuilder();
            for (int i = 0; i < _atomRowEntryFrameOrder.Count; i++) { var f = _atomRowEntryFrameOrder[i]; if (!f.ParticipatesInTacticBodyCompile) continue; if (sb.Length > 0) sb.Append('>'); sb.Append(f.FrameKey).Append('@').Append(f.Order); }
            return sb.ToString();
        }
    }
}
