// StructuredAbility_AtomComposer_AtomDamageStun.cs — 会话517 · Wave2 · M2-03 · 生产级通用原子 `Damage`（取值策略 Fixed / Range / HandScaled vo80）与 `Stun`（休眠 stun 残块只记不施加）
//
// ── 定位（M1-04 唯一正文帧的全局原子表成员；⛔ 不自建入口帧 / 不写私有 Dispatch / 不另立计数 / 不按卡号）─────────────────────
//   · 由 AtomRegistryManifest 新描述符 `atom.damage_stun`（8 参构造 ⇒ UnifiedBodyAtoms=true / UnifiedBodyCore=false）在 Boot 时把两个 handler 登记进全局表。
//     唯一普通正文帧 `AtomThisCardPlayedFrame`（trigger0_tactic）的通用接管路径经 `AtomComposerDecodeRowListUnified` 询问到本模块；执行全部走基类
//     `AtomComposerDispatchRows`：runs/steps/hits/declined/drift、逐原子计数、castToken（kernel.v23 · atomv23:<CardId>#<seq>）全部由内核唯一台账 `AtomExecLedger` 记账。
//   · 本文件零静态可变状态、零私有计数器、零私有令牌、零私有目标适配器（目标形状复用全局表：GSC59→ta10_allfiltered_clean，GOF30→ta30_chosen）。
//   · 退役 `trigger0_tactic_damage_next`＝manifest 不再登记该帧（源码/旧 ForTest 原样保留作回退）。GSC59 / GOF30 自然改由统一帧接管，全池其余卡归属不变。
//
// ── 原版锚点（只读，沿用既有 wave2/lineB 实读；本轮未新增反编译结论）────────────────────────────────────────────────────────
//   · AbilityLogic.PlayAbility case 10 doDamage：只读 damageCriteria → GetValueFromCriteria 取一次值 → 对目标表逐体 Hurt；同行 buff/heal/summon/handBuff/manaBuff 是休眠残块不读。
//   · AbilityLogic.GetValueFromCriteria：vo0=min（min==max 固定不掷）；vo80=minDamage + maxDamage × local_178；vo90 区间由 CardScript.GetAdjustedDamage 每目标独立掷 [min,max] 双闭后归 Normal。
//   · AbilityLogic.PlayAbility case 130 stun：只对 possibleTargets 逐体 AddStun；同行 damage/buff 是休眠残块不读。原版 stun 序列化残块为 bt3/trait100(stun)/untilPlayerTurnStart，仅登记审计。
//   · 唯一伤害口 = RuleCore.Hurt（护甲/护盾/免疫/易伤/致死/死亡广播全归原语；战术正文 actingCard=null、kind=Spell、deathType=DeathTypeOfSource(ctx,damageType)，与旧 TacticDamageBulk/HandScaled 逐字同口径）。
//   · 唯一眩晕口 = RuleCore.CtlStunOne（AM66 残骸可被真晕是既有裁定；本文件不加特判）。
//   · 唯一 RNG = ctx.GetRandomInt(min,max+1)（仅 Range 每存活目标一次；Fixed / HandScaled 不掷骰）；手牌计数唯一口 = CountEval.CountTargets（ta50 敌方手牌，经既有 runtime role=mult 投影行）。
//
// ── 封闭形状门（拿不准一律 Reject/NotMine ⇒ 整卡回落旧路、零计数零状态零 RNG；无卡号白名单）────────────────────────────────
//   Damage（ca10；pa=0 / chance=0 / checkIfCasterInPlay=0 / furtherMultiplier∈{0,1} / 单位目标行）：
//     ① Fixed   ：vo0 ∧ type0 ∧ min==max>0；multiplier 严格缺席。同行休眠残块只记入 Row.Dormant/payload，不施加、不拒认（GOF30 row0 实证：bt1 armour+1 health+3 vo17）。
//     ② Range   ：vo90 ∧ type5 ∧ 0<min<max；multiplier 严格缺席。每存活目标独立 ctx.GetRandomInt(min,max+1)（旧 TacticDamageBulkHandler 既有口径）。
//     ③ HandScaled：vo80 ∧ type0 ∧ min>=0 ∧ max>=1；multiplier 必须是封闭 ta50 inHandFiltered · enemyUnits=1 · includeMinions=1 · includeSpells=1 其余全零；
//                 同行 buff/summon/heal/handBuff/manaBuff 必须全中性。伤害 = min + max × (敌方手牌数 × fm)，fm=furtherMultiplier>0?fm:1（原版 GetValueFromCriteria.c:113-116 + PlayAbility.c:234-236）；确定值不掷骰。
//     其他 vo（101/140/202/204…）/ 非 Normal 固定 / fm>1 / 概率闸 / 换边 → Rejected（交后续 M3-03 全参数）。
//   Stun（ca130；只收带「休眠 stun 序列化残块」的 GOF30 同形，普通中性 ca130 仍归旧 LineA.Stun 不重复认领）：
//     pa=0 / chance=0 / checkIfCasterInPlay=0 / fm∈{0,1} / multiplier 严格中性 / damage 中性或封闭固定正整数{min==max>0,type0,vo0} /
//     buff 必须是封闭残块{buffType3,trait100,untilPlayerTurnStart=1,traitValue=0,healthValueOptions=17,其余全零} / heal·handBuff·manaBuff·summon 全中性；
//     且须有休眠/fm 痕迹（纯中性 fm0 形不认）。只调 CtlStunOne；damage/buff 只记入 Row.Dormant（BuffType/BuffTrait/BuffExpiry）与 payload 标志，⛔ 不施加第二份、不拒认。
//
// ── 运行期投影（通用审计钩子）────────────────────────────────────────────────────────────────────────────────────────────────
//   Damage/Stun 都核：runtime abilityDamage(ai,li) 与 truth damage{min,max,type,vo} 逐格一致（旧表/缺行/不符 ⇒ Drift，零执行）；HandScaled 另核 runtime role=mult 条件行存在且是封闭 ta50 敌方手牌集合。
//   mana 列由默认 RuntimeManaProjectionWhy 核对（本行 runtime abilityMana 必须为空）；abilityBuffs 旁表与其它休眠残键镜像由既有整卡钩子核对。
// =====================================================================================================================================================
using System;
using System.Collections.Generic;
using System.Text;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        internal const string AtomDamageStunModuleId = "atom.damage_stun";
        internal const string AtomDamageKind = "Damage";
        internal const string AtomStunKind = "Stun";

        /// <summary>Damage 取值策略（只算 amount；实际扣血/护甲/致死仍只经 RuleCore.Hurt）。</summary>
        internal enum AtomDamageValueMode
        {
            Fixed = 0,        // vo0/type0/min==max>0：全目标同一确定值 min
            Range = 1,        // vo90/type5/0<min<max：每存活目标 ctx.GetRandomInt(min,max+1)
            HandScaled = 2,   // vo80：min + max × (目标数 × fm)，目标数 = CountEval.CountTargets(runtime mult 行)
        }

        internal sealed class AtomDamagePayload : AtomRowPayload
        {
            internal AtomDamageValueMode Mode;
            internal int Min, Max, DamageType, ValueOptions, FurtherMultiplier;
            internal int DormantBuff, DormantSummon, DormantHeal;   // 只作审计（休眠残块存在标记）；⛔ 执行体绝不施加
            internal int DormantBuffHealthVo;                       // 休眠 buff 的动态取值选项（只审计；GOF30 row0=17）
        }

        internal sealed class AtomStunPayload : AtomRowPayload
        {
            internal int Ca, FurtherMultiplier, DormantFixedDamage, DormantStunBuff;
        }

        /// <summary>Boot 登记（由 manifest 描述符 `atom.damage_stun` 委托；只登记全局 handler，不注册帧/适配器）。</summary>
        internal static void RegisterRowComposerAtomDamageStun()
        {
            AtomComposerRegisterHandler(AtomDamageHandler.Instance);
            AtomComposerRegisterHandler(AtomStunHandler.Instance);
        }

        // ── 取值策略纯函数 ────────────────────────────────────────────────────────────────────────────────────────
        /// <summary>vo80 HandScaled 求值（原版 GetValueFromCriteria.c:113-116 + PlayAbility.c:234-236）：min + max × (目标数 × fm)，fm=0 视为 1。确定值不掷骰。</summary>
        internal static int AtomDamageHandScaledAmount(int min, int max, int count, int furtherMultiplier)
        {
            int fm = furtherMultiplier > 0 ? furtherMultiplier : 1;
            return min + max * (count * fm);
        }

        // ── 行解码（纯读 truth DTO；无状态无 RNG）──────────────────────────────────────────────────────────────────
        /// <summary>vo80 的 multiplier 计数集合封闭形：ta50 inHandFiltered · 纯敌方(enemyUnits=1,friendlyUnits=0) · includeMinions=1 · includeSpells=1 · 其余池旗/排除旗/筛选/裁剪全零（= 敌方手牌张数）。返回 null=吻合。</summary>
        internal static string AtomDamageHandScaledCountCriteriaWhy(CardAbilitiesTruth.CriteriaDto c)
        {
            if (c == null) return "vo80 multiplier 缺席（HandScaled 必须有被数集合）";
            if (c.targetsAffected != 50) return "vo80 multiplier.targetsAffected=" + c.targetsAffected + "≠50(inHandFiltered)";
            if (c.friendlyUnits != 0) return "vo80 multiplier.friendlyUnits≠0（只收敌方手牌）";
            if (c.enemyUnits != 1) return "vo80 multiplier.enemyUnits≠1";
            if (c.includeMinions != 1) return "vo80 multiplier.includeMinions≠1";
            if (c.includeSpells != 1) return "vo80 multiplier.includeSpells≠1";
            if (c.includeHero != 0 || c.includeRemnants != 0 || c.includeWhispers != 0 || c.includeWeapons != 0 || c.includeHeroParts != 0 || c.includeSelf != 0) return "vo80 multiplier 池旗非封闭形（hero/remnants/whispers/weapons/heroParts/self 须全 0）";
            if (c.excludeNotSelf != 0 || c.excludeSimilarCards != 0 || c.excludeTargetted != 0 || c.excludeFriendlyHero != 0 || c.excludeEnemyHero != 0) return "vo80 multiplier 排除旗非零";
            if (c.chosenArmy != 0 || c.armyFilter != 0 || c.keywordFilter != 0 || c.excludeRace != 0 || c.traitsFilter != 0 || c.excludeTrait != 0) return "vo80 multiplier 阵营/关键词/特性筛选非零";
            if (c.conditionsFilter != 0 || c.excludeCondition != 0) return "vo80 multiplier 条件筛选非零";
            if (c.attackFilter != 0 || c.attackFilterOption != 0 || c.currentHealthFilter != 0 || c.currentHealthFilterOption != 0 || c.manaCostFilter != 0 || c.manaCostFilterOption != 0 || c.rarityFilter != 0 || c.rarityFilterOption != 0) return "vo80 multiplier 数值筛选非零";
            if (c.spellType != 0 || c.selectFromChooseResolution != 0) return "vo80 multiplier spellType/selectFromChooseResolution 非零";
            if (c.filterSpecificCards != null && c.filterSpecificCards.Length > 0) return "vo80 multiplier filterSpecificCards 非空";
            if (c.excludeEnchantments != null && c.excludeEnchantments.Length > 0) return "vo80 multiplier excludeEnchantments 非空";
            if (c.maxTargets != 0) return "vo80 multiplier.maxTargets=" + c.maxTargets + "≠0（只收全手牌不裁剪）";
            if (c.targetSelectMethod != 0) return "vo80 multiplier.targetSelectMethod≠0";
            return null;
        }

        /// <summary>Damage 行解码（ca10 doDamage）。只收 Fixed / Range(vo90 type5) / HandScaled vo80 三种取值策略；不读兄弟载荷为活性块。</summary>
        internal static bool AtomDamageDecodeRow(CardAbilitiesTruth.LogicDto lg, out AtomDamagePayload payload, out string why)
        {
            payload = null; why = null;
            if (lg == null) { why = "logic 为 null"; return false; }
            if (lg.chosenAbility != 10) { why = "chosenAbility=" + lg.chosenAbility + "≠10 doDamage"; return false; }
            if (lg.playersAffected != 0) { why = "playersAffected=" + lg.playersAffected + "≠0（ca10 正文不按 pa 换边）"; return false; }
            if (lg.chanceOfHappening != 0) { why = "chanceOfHappening=" + lg.chanceOfHappening + "≠0（概率闸不归本原子）"; return false; }
            if (lg.checkIfCasterInPlay != 0) { why = "checkIfCasterInPlay=" + lg.checkIfCasterInPlay + "≠0"; return false; }
            int fm = lg.furtherMultiplier;
            if (fm != 0 && fm != 1) { why = "furtherMultiplier=" + fm + "∉{0,1}（>1 放大 local_178，不归本原子封闭形）"; return false; }
            var d = lg.damage;
            if (d == null) { why = "ca10 damage 缺席"; return false; }
            if (d.valueOptions == 80)
            {
                // ③ HandScaled vo80：纯确定值公式，只收纯伤害形（兄弟载荷须全中性）。
                if (d.damageType != 0) { why = "vo80 damageType=" + d.damageType + "≠0(Normal)"; return false; }
                if (d.minDamage < 0 || d.maxDamage < 1) { why = "vo80 damage{" + d.minDamage + ".." + d.maxDamage + "} 须 min>=0,max>=1"; return false; }
                string mw = AtomDamageHandScaledCountCriteriaWhy(lg.multiplier);
                if (mw != null) { why = mw; return false; }
                if (!PilotTruthBuffNeutral(lg.buff) || !PilotTruthSummonNeutral(lg.summon) || !PilotTruthHealNeutral(lg.heal) || !AtomRowComposerHandBuffNeutral(lg.handBuff) || !PilotTruthManaNeutral(lg.manaBuff))
                { why = "vo80 行带非中性兄弟载荷（HandScaled 只收纯伤害形；休眠残块不接受）"; return false; }
                payload = new AtomDamagePayload { Mode = AtomDamageValueMode.HandScaled, Min = d.minDamage, Max = d.maxDamage, DamageType = 0, ValueOptions = 80, FurtherMultiplier = fm };
                return true;
            }
            // ① Fixed / ② Range：数值只取常值/区间，不读 local_178 ⇒ multiplier 必须严格缺席（与旧 TacticDamageBulkDecodeDamage 逐条同）。
            if (!AtomRowComposerCriteriaStrictNeutral(lg.multiplier)) { why = "multiplier 非缺席（固定/区间取值不读 local_178 倍率表；封闭形只收缺席）"; return false; }
            AtomDamagePayload p;
            if (d.valueOptions == 0)
            {
                if (d.damageType != 0) { why = "固定形 damageType=" + d.damageType + "≠0(Normal)"; return false; }
                if (d.minDamage <= 0 || d.maxDamage <= 0 || d.minDamage != d.maxDamage) { why = "固定形 damage{" + d.minDamage + ".." + d.maxDamage + "} 非固定正整数"; return false; }
                p = new AtomDamagePayload { Mode = AtomDamageValueMode.Fixed, Min = d.minDamage, Max = d.maxDamage, DamageType = 0, ValueOptions = 0, FurtherMultiplier = fm };
            }
            else if (d.valueOptions == 90)
            {
                if (d.damageType != 5) { why = "vo90 随机区间形 damageType=" + d.damageType + "≠5(Random)"; return false; }
                if (d.minDamage <= 0 || d.maxDamage <= d.minDamage) { why = "vo90 区间{" + d.minDamage + ".." + d.maxDamage + "} 非正整数且 min<max"; return false; }
                p = new AtomDamagePayload { Mode = AtomDamageValueMode.Range, Min = d.minDamage, Max = d.maxDamage, DamageType = 5, ValueOptions = 90, FurtherMultiplier = fm };
            }
            else { why = "damage.valueOptions=" + d.valueOptions + "∉{0,80,90}（只收 Fixed/Range/HandScaled；其它动态公式交后续全参数任务）"; return false; }
            // 同行休眠残块：只记录存在标记（不施加、不拒认；GOF30 row0 实证 bt1 armour+1 health+3 vo17）。
            if (lg.buff != null && !PilotTruthBuffNeutral(lg.buff)) { p.DormantBuff = 1; p.DormantBuffHealthVo = lg.buff.healthValueOptions; }
            if (lg.summon != null && !PilotTruthSummonNeutral(lg.summon)) p.DormantSummon = 1;
            if (lg.heal != null && !PilotTruthHealNeutral(lg.heal)) p.DormantHeal = 1;
            payload = p;
            return true;
        }

        /// <summary>ca130 行里唯一的休眠 stun 序列化残块封闭形：buffType3(addTrait) · trait100(stun) · untilPlayerTurnStart=1 · 其余变更全零（healthValueOptions=17 已证无规则效果）。</summary>
        internal static bool AtomStunIsDormantStunBuff(CardAbilitiesTruth.BuffDto b)
        {
            if (b == null) return false;
            return b.buffType == 3 && b.trait == 100 && b.traitValue == 0 && b.untilPlayerTurnStart == 1 && b.untilEndOfTurn == 0 && b.untilEnemyTurnStart == 0 && b.untilFollowingPlayerTurnStart == 0 && b.untilNextAttack == 0
                && b.triggerEnchantAnim == 0 && b.extrinsic == 0 && b.extrinsicVariable == 0 && b.newRace == 0
                && b.meleeAttackChange == 0 && b.meleeAttackValueOptions == 0 && b.rangeAttackChange == 0 && b.rangeAttackValueOptions == 0
                && b.armourChange == 0 && b.armourValueOptions == 0 && b.healthChange == 0 && b.healthValueOptions == 17
                && b.costChange == 0 && b.costValueOptions == 0 && b.randomValueChange == 0 && b.permanentBuff == 0 && b.doNotStack == 0 && b.markOfChaosType == 0 && b.daemonHostType == 0 && b.mutationType == 0
                && string.IsNullOrEmpty(b.effectName) && string.IsNullOrEmpty(b.effectText) && (b.enchantment == null || (b.enchantment.m_FileID == 0 && b.enchantment.m_PathID == 0));
        }

        /// <summary>Stun 行解码（ca130 stun · 只收 GOF30 同形的休眠 stun 残块形）。只调 CtlStunOne；休眠 damage/buff 仅登记不施加。</summary>
        internal static bool AtomStunDecodeRow(CardAbilitiesTruth.LogicDto lg, out AtomStunPayload payload, out string why)
        {
            payload = null; why = null;
            if (lg == null) { why = "logic 为 null"; return false; }
            if (lg.chosenAbility != 130) { why = "chosenAbility=" + lg.chosenAbility + "≠130 stun"; return false; }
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
            bool buffStunDormant = !buffNeutral && AtomStunIsDormantStunBuff(lg.buff);
            if (!buffNeutral && !buffStunDormant) { why = "ca130 休眠 buff 非封闭 stun 残块形（只收 bt3/trait100/PTS/vo17）"; return false; }
            if (!PilotTruthHealNeutral(lg.heal) || !AtomRowComposerHandBuffNeutral(lg.handBuff) || !PilotTruthManaNeutral(lg.manaBuff) || !PilotTruthSummonNeutral(lg.summon))
            { why = "ca130 兄弟载荷 heal/handBuff/manaBuff/summon 非中性（本原子只收休眠 stun 残块形）"; return false; }
            if (fm == 0 && dmgNeutral && buffNeutral) { why = "纯中立 ca130 眩晕形归既有 LineA.Stun（本原子只收带休眠 stun 残块的同形，不重复认领）"; return false; }
            // 封闭锚点：必须带「休眠 stun 序列化残块」（GOF30 row1 实证）。dormant-damage-only / fm1-only 的旧 [伤害+眩晕] 形是旧 lane 领地（ASH45/AM42/BL73），⛔ 不接手。
            if (!buffStunDormant) { why = "ca130 无休眠 stun 序列化残块（只收 bt3/trait100/PTS/vo17 形；dormant-damage-only/fm1-only 的旧 [伤害+眩晕] lane 形让回旧 owner，漂移时也不截胡）"; return false; }
            payload = new AtomStunPayload { Ca = 130, FurtherMultiplier = fm, DormantFixedDamage = dmgFixed ? 1 : 0, DormantStunBuff = buffStunDormant ? 1 : 0 };
            return true;
        }

        // ── 休眠残块登记（只写 Row.Dormant 审计列；⛔ 不改变任何棋盘/资源/RNG/待施加队列）───────────────────────────────
        static void AtomDamageStunRecordDormant(AtomRowComposerRowPlan row, AtomDamagePayload p)
        {
            if (row == null || p == null || row.Logic == null) return;
            var lg = row.Logic;
            var d = row.Dormant ?? (row.Dormant = new AtomRowDormantResidue());
            if (p.Mode == AtomDamageValueMode.HandScaled) return;   // vo80 只收全中性兄弟，无残块可记
            if (p.DormantBuff == 1 && lg.buff != null)
            {
                var b = lg.buff;
                d.BuffType = b.buffType; d.BuffTrait = b.trait; d.BuffTraitValue = b.traitValue;
                d.BuffMelee = b.meleeAttackChange; d.BuffRanged = b.rangeAttackChange; d.BuffArmour = b.armourChange; d.BuffHealth = b.healthChange;
                d.BuffExpiry = b.untilEndOfTurn != 0 ? TbUntilEndOfTurn : (b.untilPlayerTurnStart != 0 ? TbUntilPlayerTurnStart : TbPerm);
            }
            if (p.DormantHeal == 1 && lg.heal != null) d.HealAmount = lg.heal.minValue;
        }

        static void AtomDamageStunRecordDormant(AtomRowComposerRowPlan row, AtomStunPayload p)
        {
            if (row == null || p == null || row.Logic == null) return;
            var lg = row.Logic;
            var d = row.Dormant ?? (row.Dormant = new AtomRowDormantResidue());
            if (p.DormantStunBuff == 1 && lg.buff != null)
            {
                var b = lg.buff;
                d.BuffType = b.buffType; d.BuffTrait = b.trait; d.BuffTraitValue = b.traitValue;
                d.BuffMelee = b.meleeAttackChange; d.BuffRanged = b.rangeAttackChange; d.BuffArmour = b.armourChange; d.BuffHealth = b.healthChange;
                d.BuffExpiry = b.untilEndOfTurn != 0 ? TbUntilEndOfTurn : (b.untilPlayerTurnStart != 0 ? TbUntilPlayerTurnStart : TbPerm);
            }
        }

        // ── 运行期投影：runtime abilityDamage 行 ⇄ truth damage{min,max,type,vo} 逐格 ─────────────────────────────────────
        static string AtomDamageStunRuntimeDamageColumnWhy(CardDef card, CardAbilitiesTruth.CardDto tc, int ai, int li)
        {
            if (card == null || tc == null || tc.abilities == null || ai < 0 || ai >= tc.abilities.Length || tc.abilities[ai] == null || tc.abilities[ai].logic == null || li < 0 || li >= tc.abilities[ai].logic.Length) return "runtime abilityDamage 核对上下文为空";
            var lg = tc.abilities[ai].logic[li];
            var d = lg != null ? lg.damage : null;
            int emin = d != null ? d.minDamage : 0, emax = d != null ? d.maxDamage : 0, etype = d != null ? d.damageType : 0, evo = d != null ? d.valueOptions : 0;
            if (!card.HasAbilityDamage) return "runtime abilityDamage 未知（旧表）";
            var rd = card.AbilityDamageAt(ai, li);
            if (rd == null || rd.Ab != ai || rd.Lg != li || rd.Min != emin || rd.Max != emax || rd.Type != etype || rd.ValueOptions != evo)
                return "runtime abilityDamage(" + ai + "," + li + ") 与 truth 投影不一致";
            return null;
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  原子 1 · Damage（ca10 doDamage；Fixed / Range / HandScaled vo80 → 只经 RuleCore.Hurt）
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        internal sealed class AtomDamageHandler : AtomRowHandler
        {
            internal static readonly AtomDamageHandler Instance = new AtomDamageHandler();
            AtomDamageHandler() { }
            internal override string Kind { get { return AtomDamageKind; } }
            internal override TargetPayloadRole TargetRole { get { return TargetPayloadRole.Damage; } }

            internal override AtomRowDecodeOutcome TryDecodeRow(AtomRowDecodeContext dc, AtomRowComposerRowPlan row, out string why)
            {
                why = null;
                if (row == null || row.Logic == null || row.Logic.chosenAbility != 10) return AtomRowDecodeOutcome.NotMine;
                AtomDamagePayload pl;
                if (!AtomDamageDecodeRow(row.Logic, out pl, out why)) return AtomRowDecodeOutcome.Rejected;
                if (dc == null || dc.Target == null || dc.Target.Subject != AtomRowTargetSubject.Unit) { why = "Damage 只收由已注册封闭单位目标适配器提供目标的单位行"; return AtomRowDecodeOutcome.Rejected; }
                row.Payload = pl;
                AtomDamageStunRecordDormant(row, pl);
                return AtomRowDecodeOutcome.Accepted;
            }

            internal override string RuntimeProjectionWhy(AtomRowProjectionContext pc)
            {
                if (pc == null || pc.Card == null || pc.Truth == null) return "Damage 投影上下文为空";
                var pl = pc.Step != null ? pc.Step.Payload as AtomDamagePayload : null;
                if (pl == null) return "Damage 载荷缺失";
                string dw = AtomDamageStunRuntimeDamageColumnWhy(pc.Card, pc.Truth, pc.AbilityIndex, pc.LogicIndex);
                if (dw != null) return dw;
                if (pl.Mode == AtomDamageValueMode.HandScaled)
                {
                    CardDef.ConditionSpec ms;
                    if (!pc.Card.TryGetCondition(pc.AbilityIndex, pc.LogicIndex, "mult", out ms) || ms == null || ms.MultiplierSet == null) return "HandScaled runtime mult 条件行缺失（CardDef.TryGetCondition）";
                    if (ms.Exclude) return "HandScaled runtime mult 行 Exclude=true（truth 无排除）";
                    var set = ms.MultiplierSet;
                    if (set.TargetsAffected != 50 || set.FriendlyUnits != 0 || set.EnemyUnits != 1 || set.IncludeMinions != 1 || set.IncludeSpells != 1 || set.IncludeHero != 0 || set.IncludeRemnants != 0 || set.MaxTargets != 0)
                        return "HandScaled runtime mult 集合与 truth ta50 敌方手牌(minions+spells) 投影不一致";
                }
                return null;
            }

            internal override int ExecuteRow(AtomRowExecuteContext ec)
            {
                var p = ec.Step != null ? ec.Step.Payload as AtomDamagePayload : null;
                if (p == null || ec.Ctx == null || ec.Targets == null) return 0;
                if (p.Mode == AtomDamageValueMode.HandScaled) return AtomDamageExecuteHandScaled(ec, p);
                return AtomDamageExecuteFixedOrRange(ec, p);
            }
        }

        /// <summary>① Fixed / ② Range：与原 TacticDamageBulkHandler.ExecuteRow 同口径（同一日志要素/同一 Hurt 参数/同一逐目标 RNG）。</summary>
        static int AtomDamageExecuteFixedOrRange(AtomRowExecuteContext ec, AtomDamagePayload p)
        {
            var ctx = ec.Ctx; var targets = ec.Targets; string by = ec.By; string cast = ec.CastToken ?? "?";
            bool range = p.Mode == AtomDamageValueMode.Range;
            int stepHits = 0, deadSkipped = 0, rolled = 0;
            for (int k = 0; k < targets.Count; k++)
            {
                var t = targets[k];
                if (t == null) continue;
                if (!t.IsAlive)
                {
                    deadSkipped++;
                    ctx.Log(by + "：「" + (t.Name ?? "?") + "」 ca10 doDamage " + (range ? ("随机区间[" + p.Min + "," + p.Max + "]") : ("固定 " + p.Min + " 点")) + " Normal ⇒ 目标已死/已离场，跳过 Hurt（不计命中、不掷骰）");
                    continue;
                }
                int hp0 = t.Health, mhp0 = t.MaxHealth;
                bool wasRemnant = t.IsRemnant;
                int amount = p.Min;
                if (range && p.Max > p.Min)
                {
                    amount = ctx.GetRandomInt(p.Min, p.Max + 1);   // 原版 CardScript.GetAdjustedDamage [min,max] 双闭，每存活目标独立掷（既有 ctx RNG）
                    rolled++;
                }
                // 唯一伤害口：Hurt（护甲/护盾/免疫/易伤/致死/死亡广播全归原语）；战术正文 actingCard=null、kind=Spell；deathType 同旧 damage2/HandScaled。
                Hurt(ctx, t, amount, by + "·伤害", actingCard: null, deathType: DeathTypeOfSource(ctx, p.DamageType), kind: DamageKind.Spell);
                stepHits++;
                ctx.Log(by + "：「" + (t.Name ?? "?") + "」 ca10 doDamage " + (range ? ("随机区间[" + p.Min + "," + p.Max + "] 掷出 " + amount) : ("固定 " + p.Min + " 点")) + " Normal（vo" + p.ValueOptions + "/type" + p.DamageType + (range ? " 每目标独立掷" : " 不掷骰") + (wasRemnant ? " · 残骸" : "") + "）⇒ 唯一原语 Hurt(actingCard=null, kind=Spell) HP " + hp0 + "/" + mhp0 + "→" + t.Health + "/" + t.MaxHealth + (t.IsAlive ? "" : " ☠") + "（存活 " + (t.IsAlive ? 1 : 0) + "）");
            }
            ctx.Log(by + "：ca10 doDamage（AtomDamage · cast " + cast + " · " + (ec.Step.TargetShape ?? "?") + " · " + (range ? ("随机区间 vo90/type5 [" + p.Min + "," + p.Max + "]") : ("固定 Normal vo0/type0 " + p.Min)) + " · fm=" + p.FurtherMultiplier + "（Fixed/Range 不读倍率）· 兄弟休眠残键只入闸不施加 buff=" + p.DormantBuff + " summon=" + p.DormantSummon + " heal=" + p.DormantHeal + "）⇒ 目标 " + targets.Count + " 个 · 命中(调用 Hurt) " + stepHits + " · 已死跳过 " + deadSkipped + " · 掷骰 " + rolled + " 次");
            return stepHits;
        }

        /// <summary>③ HandScaled vo80：与原 TacticDamageNext.HandScaledDamage 同口径（CountEval.CountTargets 数敌方手牌 → min + max × (数 × fm) → 逐存活目标 Hurt；确定值不掷骰）。</summary>
        static int AtomDamageExecuteHandScaled(AtomRowExecuteContext ec, AtomDamagePayload p)
        {
            var ctx = ec.Ctx; var targets = ec.Targets; string by = ec.By; string cast = ec.CastToken ?? "?";
            int li = ec.Step != null ? ec.Step.LogicIndex : 0;
            CardDef.ConditionSpec ms; string gap = null; int? cnt = null;
            if (ec.Card != null && ec.Card.TryGetCondition(0, li, "mult", out ms) && ms != null && ms.MultiplierSet != null && !ms.Exclude)
                cnt = CountEval.CountTargets(ctx, ec.Owner, ms.MultiplierSet, ms.Condition, null, out gap);
            if (!cnt.HasValue)
            {
                ctx.Log(by + "：ca10 vo80 HandScaledDamage 数不出 multiplier 目标数（" + (gap ?? "runtime mult 条件行缺失") + "）⇒ 本行不造成伤害、不掷骰（cast " + cast + "）");
                return 0;
            }
            int fm = p.FurtherMultiplier > 0 ? p.FurtherMultiplier : 1;
            int amount = AtomDamageHandScaledAmount(p.Min, p.Max, cnt.Value, fm);
            ctx.Log(by + "：ca10 vo80 HandScaledDamage 公式 min + max × 目标数 = " + p.Min + " + " + p.Max + " × " + cnt.Value + (fm != 1 ? (" × fm " + fm) : "") + " = " + amount + "（敌方手牌计数经既有 CountEval.CountTargets · ta50 enemy hand · Normal 确定值不掷骰 · cast " + cast + "）");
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
                // 唯一伤害口：Hurt（actingCard=null、kind=Spell、deathType=DeathTypeOfSource(ctx,0)）。
                Hurt(ctx, t, amount, by + "·伤害", actingCard: null, deathType: DeathTypeOfSource(ctx, p.DamageType), kind: DamageKind.Spell);
                stepHits++;
                ctx.Log(by + "：「" + (t.Name ?? "?") + "」 ca10 vo80 动态伤害 " + amount + " 点 Normal（min" + p.Min + "+max" + p.Max + "×敌方手牌" + cnt.Value + "）⇒ 唯一原语 Hurt(actingCard=null, kind=Spell) HP " + hp0 + "/" + mhp0 + "→" + t.Health + "/" + t.MaxHealth + (t.IsAlive ? "" : " ☠") + "（存活 " + (t.IsAlive ? 1 : 0) + "）");
            }
            ctx.Log(by + "：ca10 vo80 HandScaledDamage 汇总（cast " + cast + " · shape=" + (ec.Step.TargetShape ?? "?") + " · 目标 " + targets.Count + " · 命中 " + stepHits + " · 已死跳过 " + deadSkipped + " · 掷骰 0）");
            return stepHits;
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  原子 2 · Stun（ca130 stun 的休眠 stun 残块形 → 只调 RuleCore.CtlStunOne；休眠块只记入 Row.Dormant）
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        internal sealed class AtomStunHandler : AtomRowHandler
        {
            internal static readonly AtomStunHandler Instance = new AtomStunHandler();
            AtomStunHandler() { }
            internal override string Kind { get { return AtomStunKind; } }
            internal override TargetPayloadRole TargetRole { get { return TargetPayloadRole.Stun; } }

            internal override AtomRowDecodeOutcome TryDecodeRow(AtomRowDecodeContext dc, AtomRowComposerRowPlan row, out string why)
            {
                why = null;
                if (row == null || row.Logic == null || row.Logic.chosenAbility != 130) return AtomRowDecodeOutcome.NotMine;
                if (dc == null || dc.Target == null || dc.Target.Subject != AtomRowTargetSubject.Unit) { why = "Stun 只收由已注册封闭单位目标适配器提供目标的单位行"; return AtomRowDecodeOutcome.Rejected; }
                AtomStunPayload pl;
                if (!AtomStunDecodeRow(row.Logic, out pl, out why)) return AtomRowDecodeOutcome.Rejected;
                row.Payload = pl;
                AtomDamageStunRecordDormant(row, pl);
                return AtomRowDecodeOutcome.Accepted;
            }

            internal override string RuntimeProjectionWhy(AtomRowProjectionContext pc)
            {
                if (pc == null || pc.Card == null || pc.Truth == null) return "Stun 投影上下文为空";
                var pl = pc.Step != null ? pc.Step.Payload as AtomStunPayload : null;
                if (pl == null) return "Stun 载荷缺失";
                // ca130 行原版不读 damage/buff（休眠），runtime 镜像列仍须与 truth 一致（旧投影同口径）；buff 旁表由既有整卡钩子审计。
                return AtomDamageStunRuntimeDamageColumnWhy(pc.Card, pc.Truth, pc.AbilityIndex, pc.LogicIndex);
            }

            internal override int ExecuteRow(AtomRowExecuteContext ec)
            {
                var p = ec.Step != null ? ec.Step.Payload as AtomStunPayload : null;
                if (p == null || ec.Ctx == null || ec.Targets == null) return 0;
                var ctx = ec.Ctx; var targets = ec.Targets; string by = ec.By; string source = ec.SourceName; string cast = ec.CastToken ?? "?";
                int stepHits = 0;
                for (int k = 0; k < targets.Count; k++)
                {
                    var t = targets[k];
                    if (t == null) continue;
                    bool already = t.Has(KeywordTable.Stun);
                    // 唯一眩晕口：CtlStunOne（免疫/重施加/时限归原语；AM66 残骸由原语实判；⛔ 不施加休眠 damage/buff）。
                    bool ok = CtlStunOne(ctx, t, by, source);
                    if (ok) stepHits++;
                    ctx.Log(by + "：「" + (t.Name ?? "?") + "」 ca130 Stun（AtomStun · cast " + cast + " · " + (ec.Step.TargetShape ?? "?") + " · fm=" + p.FurtherMultiplier + " · 休眠残块只入闸不施加 damage=" + p.DormantFixedDamage + " buff=" + p.DormantStunBuff + "）⇒ 唯一原语 CtlStunOne " + (ok ? "返回真：已施加/重施加" : "返回假（非单位/不在场/unstunnable 免疫等）") + "（施加前已眩晕 " + (already ? 1 : 0) + "）");
                }
                ctx.Log(by + "：ca130 Stun（AtomStun · cast " + cast + " · " + (ec.Step.TargetShape ?? "?") + " · 只调 CtlStunOne，不读/不施加 damage·buff·fm）⇒ 目标 " + targets.Count + " 个 · 成功 " + stepHits);
                return stepHits;
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  ForTest（公共只读诊断/合成负例；与生产同一份 handler/解码/Hurt/CtlStunOne；⛔ 生产路径不调用）
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        public sealed class AtomDamageStunRowSnapshotForTest
        {
            public string Kind, Shape, Mode;
            public int Ca, Ta, Min, Max, DamageType, ValueOptions, FurtherMultiplier;
            public int DormantBuffType, DormantBuffTrait, DormantBuffTraitValue, DormantBuffMelee, DormantBuffRanged, DormantBuffArmour, DormantBuffHealth, DormantBuffExpiry, DormantHealAmount;
            public int DormantFixedDamage, DormantStunBuff;
            public string Text;
        }

        public sealed class AtomDamageStunPlanSnapshotForTest
        {
            public string CardId, FrameKey, FrameType, Why, Text;
            public bool Ok, Generic;
            public int RowCount;
            public AtomDamageStunRowSnapshotForTest[] Rows;
        }

        /// <summary>只读：该卡经唯一正文帧的**通用接管路径**解码（不经旧窄形路径）+ 通用运行期投影。返回快照（Ok=false 时 Why 为 DECLINE/DRIFT 原因）。</summary>
        public static AtomDamageStunPlanSnapshotForTest AtomDamageStunPlanForTest(CardDef card)
        {
            AtomComposerEnsureKernel();
            var s = new AtomDamageStunPlanSnapshotForTest { CardId = card != null ? card.Id : null, Rows = new AtomDamageStunRowSnapshotForTest[0] };
            var tc = card != null ? CardAbilitiesTruth.Find(card.Id) : null;
            if (tc == null) { s.Why = "TRUTH_MISSING"; s.Text = "DECLINE: TRUTH_MISSING"; return s; }
            var frame = AtomThisCardPlayedFrame.Instance;
            AtomRowComposerPlan plan; string why;
            if (!frame.TryDecodeTruthGeneric(card, tc, out plan, out why) || plan == null)
            {
                s.Why = "DECLINE: " + (why ?? "?"); s.Text = s.Why; return s;
            }
            s.Generic = plan.UnifiedGenericPath; s.FrameKey = plan.FrameKey; s.FrameType = plan.Frame != null ? plan.Frame.GetType().Name : null;
            string pj = frame.RuntimeProjectionWhy(card, tc, plan);
            if (pj != null) { s.Why = "DRIFT: " + pj; s.Text = s.Why; return s; }
            int n = plan.Steps != null ? plan.Steps.Count : 0;
            s.Rows = new AtomDamageStunRowSnapshotForTest[n]; s.RowCount = n; s.Ok = true;
            var sb = new StringBuilder("PLAN generic=" + (s.Generic ? 1 : 0) + " frame=" + (s.FrameKey ?? "?") + " rows=" + n);
            for (int i = 0; i < n; i++)
            {
                var st = plan.Steps[i]; var rs = new AtomDamageStunRowSnapshotForTest();
                rs.Kind = st.Kind; rs.Ca = st.Ca; rs.Shape = st.Target != null ? st.Target.Shape : null; rs.Ta = st.Target != null ? st.Target.Ta : -1;
                var dp = st.Payload as AtomDamagePayload; var sp = st.Payload as AtomStunPayload;
                if (dp != null)
                {
                    rs.Mode = dp.Mode.ToString(); rs.Min = dp.Min; rs.Max = dp.Max; rs.DamageType = dp.DamageType; rs.ValueOptions = dp.ValueOptions; rs.FurtherMultiplier = dp.FurtherMultiplier;
                }
                else if (sp != null)
                {
                    rs.Mode = "StunDormant"; rs.FurtherMultiplier = sp.FurtherMultiplier; rs.DormantFixedDamage = sp.DormantFixedDamage; rs.DormantStunBuff = sp.DormantStunBuff;
                }
                var d = st.Dormant ?? new AtomRowDormantResidue();
                rs.DormantBuffType = d.BuffType; rs.DormantBuffTrait = d.BuffTrait; rs.DormantBuffTraitValue = d.BuffTraitValue; rs.DormantBuffMelee = d.BuffMelee; rs.DormantBuffRanged = d.BuffRanged;
                rs.DormantBuffArmour = d.BuffArmour; rs.DormantBuffHealth = d.BuffHealth; rs.DormantBuffExpiry = d.BuffExpiry; rs.DormantHealAmount = d.HealAmount;
                rs.Text = rs.Kind + "@" + (rs.Shape ?? "?") + " ca" + rs.Ca + " " + rs.Mode + (dp != null ? (" " + rs.Min + ".." + rs.Max + " type" + rs.DamageType + " vo" + rs.ValueOptions) : "") + " fm" + rs.FurtherMultiplier
                    + " dormant{buffType=" + rs.DormantBuffType + ",trait=" + rs.DormantBuffTrait + ",traitValue=" + rs.DormantBuffTraitValue + ",melee=" + rs.DormantBuffMelee + ",ranged=" + rs.DormantBuffRanged + ",armour=" + rs.DormantBuffArmour + ",health=" + rs.DormantBuffHealth + ",expiry=" + rs.DormantBuffExpiry + ",heal=" + rs.DormantHealAmount + "}";
                s.Rows[i] = rs; sb.Append(" | step").Append(i).Append('=').Append(rs.Text);
            }
            s.Text = sb.ToString();
            return s;
        }

        /// <summary>只读行解码诊断（合成 truth LogicDto 用）：返回 "Damage|Mode|..." / "Stun|Dormant|..."；不认返回 null 并在 why 给原因。不计数不改状态。</summary>
        public static string AtomDamageStunDecodeLogicForTest(CardAbilitiesTruth.LogicDto lg, out string why)
        {
            why = null;
            if (lg == null) { why = "logic 为 null"; return null; }
            if (lg.chosenAbility == 10)
            {
                AtomDamagePayload p;
                if (!AtomDamageDecodeRow(lg, out p, out why)) return null;
                return "Damage|" + p.Mode + "|min=" + p.Min + "|max=" + p.Max + "|type=" + p.DamageType + "|vo=" + p.ValueOptions + "|fm=" + p.FurtherMultiplier + "|dormantBuff=" + p.DormantBuff + "|dormantSummon=" + p.DormantSummon + "|dormantHeal=" + p.DormantHeal;
            }
            if (lg.chosenAbility == 130)
            {
                AtomStunPayload p;
                if (!AtomStunDecodeRow(lg, out p, out why)) return null;
                return "Stun|Dormant|ca=130|fm=" + p.FurtherMultiplier + "|dormantDamage=" + p.DormantFixedDamage + "|dormantStunBuff=" + p.DormantStunBuff;
            }
            why = "NotMine: chosenAbility=" + lg.chosenAbility;
            return null;
        }

        /// <summary>只读纯函数：vo80 算术口径（min + max × (count × fm)，fm=0 视为 1）。</summary>
        public static int AtomDamageStunHandScaledAmountForTest(int min, int max, int count, int furtherMultiplier) { return AtomDamageHandScaledAmount(min, max, count, furtherMultiplier); }

        /// <summary>原子级 ForTest：对真 CardDef 的 truth 行 (0,logicIndex) 直接走本模块生产 handler（解码→休眠登记→ExecuteRow）；目标表由调用方给定。
        /// ⚠️ 只用于参数分支读数（如 Range 每目标掷骰）；生产路由/令牌/计数以 StructuredAtomTryExecuteTacticForTest 为准（本方法不记台账）。</summary>
        public static bool AtomDamageStunTryExecuteRowForTest(BattleContext ctx, int owner, CardDef card, int logicIndex, List<UnitState> targets, out int fired, out string why)
        {
            fired = 0; why = null;
            AtomComposerEnsureKernel();
            if (ctx == null || card == null || owner < 0 || owner > 1) { why = "参数无效"; return false; }
            var tc = CardAbilitiesTruth.Find(card.Id);
            if (tc == null || tc.abilities == null || tc.abilities.Length < 1 || tc.abilities[0] == null || tc.abilities[0].logic == null || logicIndex < 0 || logicIndex >= tc.abilities[0].logic.Length) { why = "truth 行不存在"; return false; }
            var ab = tc.abilities[0]; var lg = ab.logic[logicIndex];
            if (lg == null) { why = "truth logic 为 null"; return false; }
            var row = new AtomRowComposerRowPlan { AbilityIndex = 0, LogicIndex = logicIndex, Ca = lg.chosenAbility, Logic = lg, Modifiers = AtomRowModifiers.FromLogic(lg) };
            var dc = new AtomRowDecodeContext
            {
                Card = card, Truth = tc, Ability = ab, AbilityIndex = 0, LogicIndex = logicIndex, CardId = tc.id ?? "?", DisplayName = string.IsNullOrEmpty(tc.name) ? (tc.id ?? "?") : tc.name,
                Target = new AtomRowTargetSpec { Shape = "fortest_atom_direct", Ta = lg.targetCriteria != null ? lg.targetCriteria.targetsAffected : 0, Subject = AtomRowTargetSubject.Unit, Criteria = lg.targetCriteria },
            };
            row.Target = dc.Target;   // 仅日志/快照显示形状；本 ForTest 不调适配器解算（目标表由调用方给定）
            AtomRowHandler h = null; AtomRowDecodeOutcome oc = AtomDamageHandler.Instance.TryDecodeRow(dc, row, out why);
            if (oc == AtomRowDecodeOutcome.Accepted) h = AtomDamageHandler.Instance;
            else
            {
                oc = AtomStunHandler.Instance.TryDecodeRow(dc, row, out why);
                if (oc == AtomRowDecodeOutcome.Accepted) h = AtomStunHandler.Instance;
            }
            if (h == null || row.Payload == null) { why = why ?? "NotMine"; return false; }
            row.Handler = h; row.Kind = h.Kind;
            string cid = card.Id ?? "?";
            var ec = new AtomRowExecuteContext
            {
                Ctx = ctx, Owner = owner, Card = card, Plan = null, Step = row, StepIndex = logicIndex, Targets = targets ?? new List<UnitState>(),
                By = "原子引擎[RowComposer]·" + cid + "·step" + logicIndex, ByRoot = "原子引擎[RowComposer]·" + cid,
                SourceName = string.IsNullOrEmpty(card.Name) ? cid : card.Name, CastToken = "forTest:atom-level:" + cid, Frame = null, Binding = null,
            };
            fired = h.ExecuteRow(ec);
            return true;
        }

        /// <summary>合成 truth 负例 ForTest：用显式 tc 走唯一正文帧的通用接管路径（解码→投影→守卫→预解→基类 DispatchRows）。仅用于证明「缺任一行原子 ⇒ 整卡不认领、零计数零状态、不半执行」。</summary>
        public static bool AtomDamageStunTryExecuteTruthForTest(BattleContext ctx, int owner, CardDef card, CardAbilitiesTruth.CardDto tc, UnitState chosen, out int fired, out string why)
        {
            fired = 0; why = null;
            AtomComposerEnsureKernel();
            if (ctx == null || card == null || tc == null || owner < 0 || owner > 1) { why = "参数无效"; return false; }
            var frame = AtomThisCardPlayedFrame.Instance;
            AtomRowComposerPlan plan;
            if (!frame.TryDecodeTruthGeneric(card, tc, out plan, out why) || plan == null) { why = "DECLINE: " + (why ?? "?"); return false; }
            string pj = frame.RuntimeProjectionWhy(card, tc, plan);
            if (pj != null) { why = "DRIFT: " + pj; return false; }
            var req = new AtomRowExecutionRequest { Ctx = ctx, Owner = owner, Card = card, Chosen = chosen };
            if (!frame.PreExecutionGuard(req, plan)) { why = "GUARD"; return false; }
            List<UnitState>[] resolved;
            if (!frame.PreResolveTargets(req, plan, out resolved)) { why = "PRERESOLVE"; return false; }
            string deny; if (!frame.TryPayGate(req, plan, out deny)) { why = "PAYGATE: " + (deny ?? "?"); return false; }
            return frame.Dispatch(req, plan, resolved, out fired);
        }
    }
}
