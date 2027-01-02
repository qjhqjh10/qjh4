// StructuredAbility_AtomComposer_BuiltinAtoms.cs — 会话505 · 扩展内核内置原子 handler：Heal（ca20 固定治疗）/ AddStats（ca30 bt1 固定非负正增量，永久·EOT·PTS）/ AddTrait（ca30 bt3 已映射特性，永久·EOT·PTS）
//
// 来源 = 会话504 V23 的一体式解码/执行/投影，逐字迁移；语义、日志、计数口径、休眠残键处理全部不变。
//   · TryDecodeRow：truth 行解码（三态）。ca20 → 仅 HealHandler 认领；ca30 bt1 → AddStatsHandler；ca30 bt3 → AddTraitHandler（AddStats 对非 bt1 返回 NotMine 让位）。
//       "preamble"（修饰/兄弟载荷中性闸）从旧通用行闸迁入本模块，三 handler 共用；休眠残键只入 row.Dormant，⛔ ExecuteRow 绝不读取施加。
//   · RuntimeProjectionWhy（行级）：三者都调用 AtomBuiltinRuntimeRowHealColumnWhy —— abilityHeal 投影列只落 ca20 非中性 heal 行（Heal 验等值；其它内置原子验该列必须为空）。
//   · RuntimeCardProjectionWhy（整卡级）：AddStatsHandler 兼管整卡 abilityBuffs 旁表审计（含休眠残键携带者；原 V23 投影 ⑤ 逐字迁入）——每卡只跑一次（AddTrait/Heal 返回 null）。
//   · ExecuteRow：逐目标调用既有唯一原语 HealUnit / ScbApplyAddStats / TsbApplyAddStats / TbApplyTrait；逐字日志 + 计数（_atomRowComposerHealCalls/HealActual/StatHits/TraitHits）。
//       日志里的 "ta30_chosen" 字样是 v23 内置三原子的既有口径（内置 ta30 适配器专用），新原子请写自己的日志文案。
//   · 🆕 会话507 · 同行休眠残块封闭闸（`AtomBuiltinDormantDamageWhy` / `AtomBuiltinDormantHandBuffWhy` / `AtomBuiltinDormantManaBuffWhy`，由 `AtomBuiltinRowPreambleWhy` 统一调用）：
//       原版 AbilityLogic.PlayAbility ca20(0x14) 支只读 healCriteria、ca30(0x1e) 支只读 buffEffect；同行 damage/handBuff/manaBuff（及 ca20 的 buff / ca30 的 heal）是死数据残块。
//       只把「已实读封闭族」放行入闸（damage 固定正等值 Normal vo0；handBuff 手牌减费残形；manaBuff amt1/friendly1/refill1），⛔ 不写 row.Dormant、⛔ ExecuteRow 不读不施加；修饰（含 furtherMultiplier）仍必须全中性。
//       运行期投影：`AtomBuiltinRuntimeBuffsTableWhy` 追加审计 truth 非中性 handBuff 的运行期镜像行（IsHandBuff=true）；abilityMana 投影本就不落 ca30 行（实测 AbilityManaBuffAt==null）。其余投影（damage/heal/summon/条件/Buffs buff 行）逐字不变。
//   · 🆕 会话508 · ca30 bt1 AddStats 原版倍率（PlayAbility 前导 local_178 × fm>0 → AdjustCardEffect → NewBuffStat vo0 raw×mult）：详见 StructuredAbility_AtomComposer_AddStatsScaling.cs 头注。
//       仅 bt1 AddStats 解码放行 furtherMultiplier（fm>0 才乘，否则基准 1；本封闭形 multiplier=any ⇒ 基准 1）；ExecuteRow 以 有效倍率=raw×(fm>0?fm:1) 施加，永久/限时同口径、四属性同倍率。
//       Heal/AddTrait（含 bt3 休眠属性）仍拒 fm≠0；休眠残键仍只入闸/投影。
// ⛔ 后续并行线不要改本文件（线 A 新原子放自己的 Core 模块 + 自己的槽注册；线 B 目标是新适配器，不改内置 handler）。
using System;
using System.Collections.Generic;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        // ── 内置原子载荷（handler 私有；只读视图交给既有原语）────────────────────────────────────────────────
        sealed class AtomHealPayload : AtomRowPayload
        {
            internal int Amount;
        }

        sealed class AtomAddStatsPayload : AtomRowPayload
        {
            internal int Melee, Ranged, Armour, Health, Expiry;              // Expiry: TbPerm(0) / TbUntilEndOfTurn(1) / TbUntilPlayerTurnStart(2)
            internal StructuredStatCostBuffRow StatRow;                      // 永久 AddStats 交给 ScbApplyAddStats（限时行 null）
            internal StructuredTimedStatBuffRow TimedRow;                    // 限时 AddStats 交给 TsbApplyAddStats（永久行 null）
            internal int FurtherMultiplier;                                  // 会话508：truth fm(+0x38) 原值；有效倍率=fm>0?fm:1（payload 数值列仍存 truth 原始增量，⛔ 不写成缩放值）
        }

        sealed class AtomAddTraitPayload : AtomRowPayload
        {
            internal int TraitNumber, TraitValue, Expiry;
            internal string TraitKey;                                        // TbTraitKeyOfNumber 规范键
            internal StructuredTraitBuffRow TraitRow;                        // 交给 TbApplyTrait
        }

        /// <summary>内置原子注册（固定顺序 Heal → AddStats → AddTrait；仅由内核初始化调用）。</summary>
        internal static void AtomComposerRegisterBuiltinAtoms()
        {
            AtomComposerRegisterHandler(AtomHealHandler.Instance);
            AtomComposerRegisterHandler(AtomAddStatsHandler.Instance);
            AtomComposerRegisterHandler(AtomAddTraitHandler.Instance);
        }

        // ── truth 严格解码辅助（逐字来自 V23）──────────────────────────────────────────────────────────────
        /// <summary>活动 BuffDto 时限解码：恰为 永久(五旗全0) / untilEndOfTurn=1 / untilPlayerTurnStart=1 之一；其余三档或组合拒认。返回 null=吻合。</summary>
        static string AtomRowComposerDecodeExpiry(CardAbilitiesTruth.BuffDto b, out int expiry)
        {
            expiry = TbPerm;
            if (b == null) return "buff 缺席";
            int eot = b.untilEndOfTurn, pts = b.untilPlayerTurnStart;
            if (b.untilEnemyTurnStart != 0 || b.untilFollowingPlayerTurnStart != 0 || b.untilNextAttack != 0)
                return "untilEnemyTurnStart/untilFollowingPlayerTurnStart/untilNextAttack 非零（时限只收 永久/EOT/PTS 三档）";
            if (eot != 0 && eot != 1) return "untilEndOfTurn=" + eot + "∉{0,1}";
            if (pts != 0 && pts != 1) return "untilPlayerTurnStart=" + pts + "∉{0,1}";
            if (eot == 1 && pts == 1) return "untilEndOfTurn 与 untilPlayerTurnStart 同时置位";
            expiry = eot == 1 ? TbUntilEndOfTurn : (pts == 1 ? TbUntilPlayerTurnStart : TbPerm);
            return null;
        }

        /// <summary>活动 AddStats(bt1) 解码：固定 vo0 非负且至少一项>0 的增量、无 trait/cost/random/旗标/文本/附魔；时限 永久/EOT/PTS。返回 null=吻合。
        /// 🆕 会话511 · 闸 I：只有内置 ca30 主动行显式传 `activeRow=true` 时，`doNotStack` 才交独立闸 `AtomGateStackCriteria.EvaluateDoNotStackBuff`：
        ///   仅 bt1 ∧ doNotStack==1（原版 AddEffect.c:376 跳过合并、新记录 List.Add、增量照常全额施加；AddStatMod 从不合并按条独立 ⇒ 等价）可放行，其余旗标仍须中性；
        ///   doNotStack==0 走原 `AtomCodex145BuffOtherFieldsZero` 逐字旧路。默认 `activeRow=false`：ca20 休眠 buff 残形与线 C 付费 ca40 buffSelf 行都不放开，保持旧严格中性集合
        ///   （线 C 付费帧的运行期投影不审计 abilityBuffs.DoNotStack，本轮不把该形状接到那里）。</summary>
        static string AtomRowComposerDecodeAddStats(CardAbilitiesTruth.BuffDto b, out int melee, out int ranged, out int armour, out int health, out int expiry, bool activeRow = false)
        {
            melee = ranged = armour = health = 0; expiry = TbPerm;
            if (b == null) return "buff 缺席";
            if (b.buffType != 1) return "buffType=" + b.buffType + "≠1(addStats)";
            if (b.doNotStack != 0 && activeRow)
            {
                var dns = AtomGateStackCriteria.EvaluateDoNotStackBuff(b);
                if (!dns.Passed) return "bt1 doNotStack 闸未放行（" + dns.Code + "：" + dns.Reason + "）";
                if (!AtomGateStackCriteria.BuffOtherFieldsNeutralExceptDoNotStack(b)) return "bt1 夹带旗标/文本/附魔（permanentBuff/extrinsic/markOfChaos/…/effectText/enchantment 须全中性；doNotStack 已由闸 I 单独放行）";
            }
            else if (!AtomCodex145BuffOtherFieldsZero(b)) return "bt1 夹带旗标/文本/附魔（permanentBuff/doNotStack/extrinsic/markOfChaos/…/effectText/enchantment 须全中性）";
            if (b.trait != 0 || b.traitValue != 0) return "bt1 活动行夹带 trait/traitValue";
            if (b.meleeAttackValueOptions != 0 || b.rangeAttackValueOptions != 0 || b.armourValueOptions != 0 || b.healthValueOptions != 0) return "bt1 动态取值选项≠0（只收固定值）";
            if (b.costChange != 0 || b.costValueOptions != 0 || b.randomValueChange != 0) return "bt1 夹带 cost/random";
            int ex; string ew = AtomRowComposerDecodeExpiry(b, out ex);
            if (ew != null) return "bt1 " + ew;
            expiry = ex;
            melee = b.meleeAttackChange; ranged = b.rangeAttackChange; armour = b.armourChange; health = b.healthChange;
            if (melee < 0 || ranged < 0 || armour < 0 || health < 0) return "bt1 负增量不归本 composer（只收增益）";
            if (melee == 0 && ranged == 0 && armour == 0 && health == 0) return "bt1 全零增量";
            return null;
        }

        /// <summary>活动 AddTrait(bt3) 解码：已映射 trait>0、数值词 tv>0 / 纯存在词 tv=0、旗标中性、时限 永久/EOT/PTS；四属性增量是休眠残键（要求非负，只入闸/投影）。返回 null=吻合。</summary>
        static string AtomRowComposerDecodeAddTrait(CardAbilitiesTruth.BuffDto b, out int traitNumber, out int traitValue, out int expiry, out int dormantMelee, out int dormantRanged, out int dormantArmour, out int dormantHealth)
        {
            traitNumber = traitValue = 0; expiry = TbPerm; dormantMelee = dormantRanged = dormantArmour = dormantHealth = 0;
            if (b == null) return "buff 缺席";
            if (b.buffType != 3) return "buffType=" + b.buffType + "≠3(addTrait)";
            if (!AtomCodex145BuffOtherFieldsZero(b)) return "bt3 夹带旗标/文本/附魔（doNotStack/permanentBuff/extrinsic/markOfChaos/…/effectText/enchantment 须全中性）";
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
            if (dm < 0 || dr < 0 || da < 0 || dh < 0) return "bt3 休眠属性残键出现负增量（本 composer 只收非负残键）";
            traitNumber = tn; traitValue = tv; dormantMelee = dm; dormantRanged = dr; dormantArmour = da; dormantHealth = dh;
            return null;
        }

        /// <summary>ca20 行休眠 buff 残键解码：只认「本身可按 AddStats 或 AddTrait 活动解码器严格解码」的残形；只入闸/快照/投影，⛔ 绝不施加。</summary>
        static string AtomRowComposerDecodeDormantBuff(CardAbilitiesTruth.BuffDto b, out int buffType, out int traitNumber, out int traitValue, out int melee, out int ranged, out int armour, out int health, out int expiry)
        {
            buffType = traitNumber = traitValue = melee = ranged = armour = health = 0; expiry = TbPerm;
            if (b == null) return "buff 缺席";
            if (b.buffType == 1)
            {
                int dm, dr, da, dh, dex; string w = AtomRowComposerDecodeAddStats(b, out dm, out dr, out da, out dh, out dex, false);   // 会话511：休眠残形不接 doNotStack 闸（保持旧严格中性集合）
                if (w != null) return "ca20 休眠 buff(bt1) 不在封闭残形：" + w;
                buffType = 1; melee = dm; ranged = dr; armour = da; health = dh; expiry = dex; return null;
            }
            if (b.buffType == 3)
            {
                int tn, tv, dex, dm, dr, da, dh; string w = AtomRowComposerDecodeAddTrait(b, out tn, out tv, out dex, out dm, out dr, out da, out dh);
                if (w != null) return "ca20 休眠 buff(bt3) 不在封闭残形：" + w;
                buffType = 3; traitNumber = tn; traitValue = tv; melee = dm; ranged = dr; armour = da; health = dh; expiry = dex; return null;
            }
            return "ca20 休眠 buff buffType=" + b.buffType + " 不在已核残键形状 {bt1 addStats, bt3 addTrait}";
        }

        // ── 🆕 会话507 · ca20/ca30 同行休眠残块封闭闸（只入闸，⛔ 不存储、不施加、不二次结算）────────────────────────────
        // 原版 `AbilityLogic.PlayAbility`（Ghidra 伪 C `d:/2/tools/decomp_full/AbilityLogic__PlayAbility.c`；字段偏移见 clean `AbilityLogic.cs:14-28`）：
        //   · chosenAbility==0x14(20) 支（:1178 `if (iVar8 != 0x14)` → :1262 读 `EffectLogic +0x48` healCriteria → :1295/:1303 HealOneCharacter/HealMultipleCharacters → goto LAB_18081cc80 → LAB_18081cc87 SetPreviousAbilityTargets → return）：
        //       只读 healCriteria（min/max/valueOptions → GetValueFromCriteria）。
        //       同行的 damageCriteria(+0x40) / buffEffect(+0x50) / summonCriteria(+0x58) / handBuff(+0x60) / manaBuff(+0x68) 一概不读。
        //   · chosenAbility==0x1e(30)（及 0x1f）支（:1179 `if (1 < iVar8 - 0x1eU)` → :1186-1188）：只读 `EffectLogic +0x50` = buffEffect（GetNewInstanceOfThisEffect → AdjustCardEffect → BattleManager.AddEffect）。
        //       同行的 damageCriteria(+0x40) / healCriteria(+0x48) / summonCriteria(+0x58) / handBuff(+0x60) / manaBuff(+0x68) 一概不读。
        //   · 全函数唯一读 `+0x60` handBuff 的是 ca50 buffHand 支（:1377 `if (iVar8 != 0x32) return;` 之后 :1393 读 +0x60）；唯一读 `+0x68` manaBuff 的是 ca60 支（:685 `if (iVar8 == 0x3c)` → :686 读 +0x68）。
        //       clean 反编译全仓 `.handBuff` 只出现在 AbilityLogic.cs（同一 chosenAbility switch 的 buffHand 支），`.manaBuff` 读取只在 AbilityLogic.cs 的 manaBuff 支与 BattleManager 的 BattleAction.manaBuff 运行时字段。
        //   ⇒ ca20/ca30 行里这些兄弟块是**原版死数据/残块**：本引擎只做「封闭形状闸」，绝不当活性载荷施加；活性块仍各归各 handler（ca20 只认 heal；ca30 只认 buff 的 bt1/bt3）。
        // 开放集合（其余形状一律 Rejected 整卡回旧路）：
        //   · damage   ：中性，或「固定正等值 Normal vo0」（min==max>0 · damageType==0 · valueOptions==0；同线C ca40 SOR38 先例）。区间/类型≠Normal/动态取值/零负值拒认。
        //   · handBuff ：中性，或「手牌减费残形」= playersAffected==0 ∧ limitedUses==1 ∧ numberOfUses==1 ∧ cardEffect{ buffType==2, untilEndOfTurn==1, costChange==-1, 其余全中性 }
        //                ∧ targetCriteria{ targetsAffected==50, friendlyUnits==1, includeMinions==1, includeSpells==1, 其余筛选格/条件/白名单/countCriteria 全中性 }。
        //   · manaBuff ：中性，或 { manaAmount==1, friendlyPlayer==1, refillMana==1, 其余 8 格全 0 }。
        //   · summon   ：仍只收中性（无收货卡；不放开）。
        //   · 修饰 playersAffected/furtherMultiplier/chanceOfHappening/checkIfCasterInPlay/multiplier：仍必须全中性（furtherMultiplier 经 PlayAbility 前导 local_178 → AdjustCardEffect → NewBuffStat 参与活性 buff 数值，⛔ 不是死字段）。
        /// <summary>ca20/ca30 休眠 damage 残块闸：只收固定正等值 Normal vo0；返回 null=中性/封闭残形，非 null=拒认原因。</summary>
        static string AtomBuiltinDormantDamageWhy(CardAbilitiesTruth.DamageDto d)
        {
            if (PilotTruthDamageNeutral(d)) return null;
            if (d == null) return null;
            if (d.valueOptions != 0) return "休眠 damage.valueOptions=" + d.valueOptions + "≠0（只收固定不掷骰 vo0）";
            if (d.minDamage <= 0 || d.minDamage != d.maxDamage) return "休眠 damage{" + d.minDamage + ".." + d.maxDamage + "} 非固定正等值（区间/零/负值拒认）";
            if (d.damageType != 0) return "休眠 damage.damageType=" + d.damageType + "≠0(Normal)（只收 Normal）";
            return null;
        }

        /// <summary>ca20/ca30 休眠 handBuff 残块闸：只收「手牌减费 bt2 cost-1 EOT · ta50 友方随从+法术 · limitedUses=1/numberOfUses=1/playersAffected=0」封闭残形；返回 null=中性/吻合。</summary>
        static string AtomBuiltinDormantHandBuffWhy(CardAbilitiesTruth.HandBuffDto h)
        {
            if (AtomRowComposerHandBuffNeutral(h)) return null;
            if (h == null) return null;
            if (h.playersAffected != 0) return "休眠 handBuff.playersAffected=" + h.playersAffected + "≠0";
            if (h.limitedUses != 1 || h.numberOfUses != 1) return "休眠 handBuff limitedUses/numberOfUses=" + h.limitedUses + "/" + h.numberOfUses + "∉{1,1}";
            var ce = h.cardEffect;
            if (ce == null) return "休眠 handBuff.cardEffect 缺席";
            if (ce.buffType != 2) return "休眠 handBuff.cardEffect.buffType=" + ce.buffType + "≠2";
            if (ce.untilEndOfTurn != 1) return "休眠 handBuff.cardEffect.untilEndOfTurn=" + ce.untilEndOfTurn + "≠1";
            if (ce.costChange != -1) return "休眠 handBuff.cardEffect.costChange=" + ce.costChange + "≠-1";
            if (ce.untilPlayerTurnStart != 0 || ce.untilEnemyTurnStart != 0 || ce.untilFollowingPlayerTurnStart != 0 || ce.untilNextAttack != 0) return "休眠 handBuff.cardEffect 夹带其它 until* 时限旗标";
            if (ce.triggerEnchantAnim != 0 || ce.extrinsic != 0 || ce.extrinsicVariable != 0 || ce.newRace != 0 || ce.trait != 0 || ce.traitValue != 0) return "休眠 handBuff.cardEffect 夹带表现/trait/newRace 格";
            if (ce.meleeAttackChange != 0 || ce.meleeAttackValueOptions != 0 || ce.rangeAttackChange != 0 || ce.rangeAttackValueOptions != 0 || ce.armourChange != 0 || ce.armourValueOptions != 0 || ce.healthChange != 0 || ce.healthValueOptions != 0) return "休眠 handBuff.cardEffect 夹带属性增量";
            if (ce.costValueOptions != 0 || ce.randomValueChange != 0 || ce.permanentBuff != 0 || ce.doNotStack != 0 || ce.markOfChaosType != 0 || ce.daemonHostType != 0 || ce.mutationType != 0) return "休眠 handBuff.cardEffect 夹带 cost值选项/random/permanent/doNotStack/mark/daemon/mutation";
            if (!string.IsNullOrEmpty(ce.effectName) || !string.IsNullOrEmpty(ce.effectText) || (ce.enchantment != null && (ce.enchantment.m_FileID != 0 || ce.enchantment.m_PathID != 0))) return "休眠 handBuff.cardEffect 夹带文本/附魔引用";
            var c = h.targetCriteria;
            if (c == null) return "休眠 handBuff.targetCriteria 缺席";
            if (c.targetsAffected != 50) return "休眠 handBuff.targetCriteria.targetsAffected=" + c.targetsAffected + "≠50";
            if (c.friendlyUnits != 1 || c.includeMinions != 1 || c.includeSpells != 1) return "休眠 handBuff.targetCriteria 非 {friendlyUnits=1,includeMinions=1,includeSpells=1}";
            if (c.enemyUnits != 0 || c.includeHero != 0 || c.includeWhispers != 0 || c.includeWeapons != 0 || c.includeRemnants != 0 || c.includeHeroParts != 0 || c.includeSelf != 0 || c.excludeNotSelf != 0 || c.excludeSimilarCards != 0 || c.excludeTargetted != 0 || c.excludeFriendlyHero != 0 || c.excludeEnemyHero != 0) return "休眠 handBuff.targetCriteria 夹带其它卡种/排除旗标";
            if (c.chosenArmy != 0 || c.armyFilter != 0 || c.keywordFilter != 0 || c.excludeRace != 0 || c.traitsFilter != 0 || c.conditionsFilter != 0 || c.excludeTrait != 0 || c.excludeCondition != 0 || c.maxTargets != 0 || c.targetSelectMethod != 0) return "休眠 handBuff.targetCriteria 夹带阵营/关键词/特性/条件/裁剪格";
            if (c.attackFilter != 0 || c.attackFilterOption != 0 || c.currentHealthFilter != 0 || c.currentHealthFilterOption != 0 || c.manaCostFilter != 0 || c.manaCostFilterOption != 0 || c.rarityFilter != 0 || c.rarityFilterOption != 0) return "休眠 handBuff.targetCriteria 夹带数值筛选格";
            if (c.spellType != 0 || c.selectFromChooseResolution != 0 || c.playerTurn != 0 || c.countOptions != 0 || c.triggerIf != 0 || c.referenceValue != 0) return "休眠 handBuff.targetCriteria 夹带 spellType/选择集/棋盘标量";
            if ((c.filterSpecificCards != null && c.filterSpecificCards.Length > 0) || (c.excludeEnchantments != null && c.excludeEnchantments.Length > 0)) return "休眠 handBuff.targetCriteria 夹带白名单/排除附魔表";
            if (c.countCriteria != null && !TruthCriteriaAbsent(c.countCriteria.ToCriteriaDto())) return "休眠 handBuff.targetCriteria 夹带 countCriteria";
            return null;
        }

        /// <summary>ca20/ca30 休眠 manaBuff 残块闸：只收 {manaAmount=1, friendlyPlayer=1, refillMana=1, 其余 8 格全 0}；返回 null=中性/吻合。</summary>
        static string AtomBuiltinDormantManaBuffWhy(CardAbilitiesTruth.ManaBuffDto m)
        {
            if (PilotTruthManaNeutral(m)) return null;
            if (m == null) return null;
            if (m.manaAmount != 1 || m.friendlyPlayer != 1 || m.refillMana != 1) return "休眠 manaBuff 不在 {manaAmount=1,friendlyPlayer=1,refillMana=1}（实际 " + m.manaAmount + "/" + m.friendlyPlayer + "/" + m.refillMana + "）";
            if (m.enemyPlayer != 0 || m.createMana != 0 || m.untilEndOfTurn != 0 || m.psychicMana != 0 || m.plasmaMana != 0 || m.spiritStoneMana != 0 || m.faithMana != 0 || m.questPoints != 0) return "休眠 manaBuff 夹带其它能量格（enemy/create/untilEndOfTurn/psychic/plasma/spiritStone/faith/quest）";
            return null;
        }

        /// <summary>内置三原子的 truth 行前置闸（会话507 起 = 修饰全中性 + ca20/ca30 休眠兄弟块封闭闸）。活性块 buff/heal 仍由各 handler 自行解码；
        /// 休眠块只过闸：⛔ 不写入 row.Dormant（内核结构不动）、⛔ ExecuteRow 不读、不施加、不二次结算。</summary>
        static string AtomBuiltinRowPreambleWhy(CardAbilitiesTruth.LogicDto lg)
        {
            return AtomBuiltinRowPreambleCore(lg, false);
        }

        /// <summary>会话508：原版 PlayAbility 前导（:185-237）只在 fm&gt;0 时把 local_178 乘 fm；ca30 bt1 AddStats 固定增量经 AdjustCardEffect→NewBuffStat vo0 实受其缩放。
        /// 故只对 ca30 bt1 行放行 furtherMultiplier（allowAddStatsScaling=true；fm&lt;=0 视为不乘=基准 1，fm&gt;0 乘原值）。其余修饰/休眠闸逐字不变；
        /// 单参 AtomBuiltinRowPreambleWhy = core(false)：Heal / AddTrait 等仍拒 fm≠0。</summary>
        static string AtomBuiltinRowPreambleCore(CardAbilitiesTruth.LogicDto lg, bool allowAddStatsScaling)
        {
            if (lg.playersAffected != 0) return "playersAffected=" + lg.playersAffected + "≠0";
            if (!allowAddStatsScaling && lg.furtherMultiplier != 0) return "furtherMultiplier=" + lg.furtherMultiplier + "≠0";
            if (lg.chanceOfHappening != 0) return "chanceOfHappening=" + lg.chanceOfHappening + "≠0（概率/随机不归本 composer）";
            if (lg.checkIfCasterInPlay != 0) return "checkIfCasterInPlay≠0";
            if (!AtomRowComposerCriteriaStrictNeutral(lg.multiplier)) return "multiplier 非缺席（动态倍率/重复不归本 composer）";
            string dw = AtomBuiltinDormantDamageWhy(lg.damage);
            if (dw != null) return dw;
            string hw = AtomBuiltinDormantHandBuffWhy(lg.handBuff);
            if (hw != null) return hw;
            string mw = AtomBuiltinDormantManaBuffWhy(lg.manaBuff);
            if (mw != null) return mw;
            if (!PilotTruthSummonNeutral(lg.summon)) return "summon 非中性（ca20/ca30 休眠口径不收 summon）";
            return null;
        }

        /// <summary>ca30 buffOthers 的休眠 heal 残键闸（只认固定正等值 vo0；只入闸/投影，⛔ 不二次治疗）。返回 null=吻合/中性；dormantHeal=残键额。</summary>
        static string AtomBuiltinDormantHealWhy(CardAbilitiesTruth.LogicDto lg, out int dormantHeal)
        {
            dormantHeal = 0;
            if (lg.heal == null || PilotTruthHealNeutral(lg.heal)) return null;
            if (lg.heal.valueOptions != 0 || lg.heal.minValue <= 0 || lg.heal.minValue != lg.heal.maxValue) return "buffOthers 夹带非白名单休眠 heal（只认固定正等值 vo0）";
            dormantHeal = lg.heal.minValue;
            return null;
        }

        // ── 运行期投影（handler 所有）──────────────────────────────────────────────────────────────────────
        /// <summary>abilityHeal 投影列核对（行级）：运行期 abilityHeal 只落 chosenAbility==20 且 heal 非中性行；truth 该行非 ca20 固定治疗读点 ⇒ 运行期必须为空。
        /// 内置三 handler 都调用本函数（Heal 行验等值；AddStats/AddTrait 行验该列必须为空），与原 V23 ④ 的 heal 分支逐字一致。</summary>
        internal static string AtomBuiltinRuntimeRowHealColumnWhy(CardDef card, CardAbilitiesTruth.CardDto tc, int ai, int li)
        {
            bool truthHas = tc != null && tc.abilities != null && ai >= 0 && ai < tc.abilities.Length && tc.abilities[ai] != null && tc.abilities[ai].logic != null && li >= 0 && li < tc.abilities[ai].logic.Length && tc.abilities[ai].logic[li] != null;
            bool healExpected = truthHas && tc.abilities[ai].logic[li].chosenAbility == 20 && tc.abilities[ai].logic[li].heal != null && !PilotTruthHealNeutral(tc.abilities[ai].logic[li].heal);
            var rh = card.AbilityHealAt(ai, li);
            if (!healExpected) { if (rh != null) return "runtime abilityHeal(" + ai + "," + li + ") 非空（truth 该行非 ca20 固定治疗读点）"; }
            else
            {
                var h = tc.abilities[ai].logic[li].heal;
                if (rh == null || rh.Ab != ai || rh.Lg != li || rh.Min != h.minValue || rh.Max != h.maxValue || rh.ValueOptions != h.valueOptions)
                    return "runtime abilityHeal(" + ai + "," + li + ") 与 truth heal 投影不一致";
            }
            return null;
        }

        /// <summary>整卡 abilityBuffs 旁表审计（原 V23 投影 ⑤ 逐字；🆕 会话507：同时审计 truth 非中性 handBuff 的运行期镜像行 IsHandBuff=true）。
        /// truth 每行非中性 buff（含 ca20 休眠残键 / bt3 休眠属性残键携带者）在运行期旁表恰一行 buffEffect 行且逐格相等；
        /// truth 每行非中性 handBuff（ca30 UM54 类「手牌减费残形」休眠块）在运行期旁表恰一行 handBuff 行且逐格相等。只投影不施加：运行期行只是 cards_engine 投影镜像，执行体不读。</summary>
        internal static string AtomBuiltinRuntimeBuffsTableWhy(CardDef card, CardAbilitiesTruth.CardDto tc)
        {
            var buffs = CardDatabase.AbilityBuffsOf(card);
            if (buffs == null) return "runtime abilityBuffs 未知（旧表）";
            int eb = 0;
            var seen = new bool[buffs.Count];
            for (int ai = 0; ai < tc.abilities.Length; ai++)
            {
                var ab2 = tc.abilities[ai];
                for (int li = 0; li < ab2.logic.Length; li++)
                {
                    var lg = ab2.logic[li];
                    bool nn = lg.buff != null && !PilotTruthBuffNeutral(lg.buff);
                    bool hn = !AtomRowComposerHandBuffNeutral(lg.handBuff);
                    if (nn) eb++;
                    if (hn) eb++;
                    int found = -1, foundHand = -1;
                    for (int k = 0; k < buffs.Count; k++) { var b = buffs[k]; if (b == null || b.Ab != ai || b.Lg != li) continue; if (b.IsHandBuff) { if (foundHand < 0) foundHand = k; } else if (found < 0) found = k; }
                    if (!nn) { if (found >= 0) return "runtime abilityBuffs 多出 (" + ai + "," + li + ")（truth 该行 buff 中性）"; }
                    else
                    {
                        if (found < 0) return "runtime abilityBuffs 缺 truth(" + ai + "," + li + ")";
                        string bw = AtomSingleAddTraitRuntimeDormantBuffWhy(buffs[found], ai, li, lg.buff);
                        if (bw != null) return "v23 " + bw;
                        seen[found] = true;
                    }
                    if (!hn) { if (foundHand >= 0) return "runtime abilityBuffs 多出 (" + ai + "," + li + ") handBuff 行（truth 该行 handBuff 中性）"; }
                    else
                    {
                        if (foundHand < 0) return "runtime abilityBuffs 缺 truth(" + ai + "," + li + ") handBuff 行";
                        string hw = AtomBuiltinRuntimeHandBuffRowWhy(buffs[foundHand], ai, li, lg.handBuff);
                        if (hw != null) return "v23 " + hw;
                        seen[foundHand] = true;
                    }
                }
            }
            if (buffs.Count != eb) return "runtime abilityBuffs 行数=" + buffs.Count + "≠truth 非中性 buff " + eb;
            for (int k = 0; k < seen.Length; k++) if (!seen[k]) return "runtime abilityBuffs[" + k + "] 无对应 truth 行";
            return null;
        }

        /// <summary>会话507：运行期 abilityBuffs 的 handBuff 行（IsHandBuff=true）⇄ truth `logic.handBuff`（cardEffect + playersAffected/limitedUses/numberOfUses/targetCriteria）逐格核对。返回 null=逐格吻合。</summary>
        static string AtomBuiltinRuntimeHandBuffRowWhy(CardDatabase.AbilityBuffSpec b, int ab, int lg, CardAbilitiesTruth.HandBuffDto h)
        {
            if (b == null || h == null) return "runtime abilityBuffs(ab" + ab + ",lg" + lg + ") handBuff 映射缺失";
            if (b.Ab != ab || b.Lg != lg || !b.IsHandBuff) return "runtime abilityBuffs(ab" + ab + ",lg" + lg + ") handBuff Ab/Lg/hand 标记不符";
            var t = h.cardEffect;
            if (t == null) return "truth handBuff(ab" + ab + ",lg" + lg + ") cardEffect 缺席";
            if (b.PlayersAffected != h.playersAffected || b.LimitedUses != h.limitedUses || b.NumberOfUses != h.numberOfUses) return "runtime abilityBuffs(ab" + ab + ",lg" + lg + ") handBuff playersAffected/limitedUses/numberOfUses 与 truth 不一致";
            if (b.BuffType != t.buffType || b.Trait != t.trait || b.TraitValue != t.traitValue || b.NewRace != t.newRace) return "runtime abilityBuffs(ab" + ab + ",lg" + lg + ") handBuff 类型/trait 与 truth 不一致";
            if (b.MeleeAttackChange != t.meleeAttackChange || b.MeleeAttackValueOptions != t.meleeAttackValueOptions || b.RangeAttackChange != t.rangeAttackChange || b.RangeAttackValueOptions != t.rangeAttackValueOptions) return "runtime abilityBuffs(ab" + ab + ",lg" + lg + ") handBuff melee/range 与 truth 不一致";
            if (b.ArmourChange != t.armourChange || b.ArmourValueOptions != t.armourValueOptions || b.HealthChange != t.healthChange || b.HealthValueOptions != t.healthValueOptions) return "runtime abilityBuffs(ab" + ab + ",lg" + lg + ") handBuff armour/health 与 truth 不一致";
            if (b.CostChange != t.costChange || b.CostValueOptions != t.costValueOptions || b.RandomValueChange != t.randomValueChange) return "runtime abilityBuffs(ab" + ab + ",lg" + lg + ") handBuff cost/random 与 truth 不一致";
            if (b.PermanentBuff != t.permanentBuff || b.DoNotStack != t.doNotStack || b.MarkOfChaosType != t.markOfChaosType || b.DaemonHostType != t.daemonHostType || b.MutationType != t.mutationType) return "runtime abilityBuffs(ab" + ab + ",lg" + lg + ") handBuff 旗标与 truth 不一致";
            if (b.Extrinsic != t.extrinsic || b.ExtrinsicVariable != t.extrinsicVariable) return "runtime abilityBuffs(ab" + ab + ",lg" + lg + ") handBuff extrinsic 与 truth 不一致";
            if (b.UntilEndOfTurn != t.untilEndOfTurn || b.UntilPlayerTurnStart != t.untilPlayerTurnStart || b.UntilEnemyTurnStart != t.untilEnemyTurnStart || b.UntilFollowingPlayerTurnStart != t.untilFollowingPlayerTurnStart || b.UntilNextAttack != t.untilNextAttack) return "runtime abilityBuffs(ab" + ab + ",lg" + lg + ") handBuff until* 与 truth 不一致";
            if (!string.IsNullOrEmpty(b.EnchantmentId) || b.EnchantmentPathId != 0) return "runtime abilityBuffs(ab" + ab + ",lg" + lg + ") handBuff 夹带附魔引用";
            if (t.triggerEnchantAnim != 0 || !string.IsNullOrEmpty(t.effectName) || !string.IsNullOrEmpty(t.effectText)) return "truth handBuff 残形行带不该有的表现/文本载荷";
            var c = h.targetCriteria;
            if (c == null) return "truth handBuff(ab" + ab + ",lg" + lg + ") targetCriteria 缺席";
            var rc = b.Criteria;
            if (rc == null) return "runtime abilityBuffs(ab" + ab + ",lg" + lg + ") handBuff 缺 targetCriteria 投影";
            if (rc.PlayerTurn != -1) return "runtime abilityBuffs(ab" + ab + ",lg" + lg + ") handBuff targetCriteria.PlayerTurn=" + rc.PlayerTurn + "≠-1（纯 TargetCriteria 无此格）";
            if (rc.TargetsAffected != c.targetsAffected || rc.FriendlyUnits != c.friendlyUnits || rc.EnemyUnits != c.enemyUnits || rc.IncludeHero != c.includeHero || rc.IncludeMinions != c.includeMinions || rc.IncludeSpells != c.includeSpells) return "runtime abilityBuffs(ab" + ab + ",lg" + lg + ") handBuff targetCriteria ta/友敌/含卡种 与 truth 不一致";
            if (rc.IncludeWhispers != c.includeWhispers || rc.IncludeWeapons != c.includeWeapons || rc.IncludeRemnants != c.includeRemnants || rc.IncludeHeroParts != c.includeHeroParts || rc.IncludeSelf != c.includeSelf || rc.ExcludeNotSelf != c.excludeNotSelf || rc.ExcludeSimilarCards != c.excludeSimilarCards || rc.ExcludeTargetted != c.excludeTargetted || rc.ExcludeFriendlyHero != c.excludeFriendlyHero || rc.ExcludeEnemyHero != c.excludeEnemyHero) return "runtime abilityBuffs(ab" + ab + ",lg" + lg + ") handBuff targetCriteria 排除/卡种旗标 与 truth 不一致";
            if (rc.ChosenArmy != c.chosenArmy || rc.ArmyFilter != c.armyFilter || rc.KeywordFilter != c.keywordFilter || rc.ExcludeRace != c.excludeRace || rc.TraitsFilter != c.traitsFilter || rc.ExcludeTrait != c.excludeTrait) return "runtime abilityBuffs(ab" + ab + ",lg" + lg + ") handBuff targetCriteria 阵营/关键词/特性筛选 与 truth 不一致";
            if (rc.MaxTargets != c.maxTargets || rc.TargetSelectMethod != c.targetSelectMethod || rc.AttackFilter != c.attackFilter || rc.AttackFilterOption != c.attackFilterOption || rc.CurrentHealthFilter != c.currentHealthFilter || rc.CurrentHealthFilterOption != c.currentHealthFilterOption || rc.ManaCostFilter != c.manaCostFilter || rc.ManaCostFilterOption != c.manaCostFilterOption || rc.RarityFilter != c.rarityFilter || rc.RarityFilterOption != c.rarityFilterOption || rc.SpellType != c.spellType || rc.SelectFromChooseResolution != c.selectFromChooseResolution) return "runtime abilityBuffs(ab" + ab + ",lg" + lg + ") handBuff targetCriteria 裁剪/数值筛选/选择集 与 truth 不一致";
            if ((rc.FilterSpecificCardIds != null && rc.FilterSpecificCardIds.Length != 0) || (rc.ExcludeEnchantmentIds != null && rc.ExcludeEnchantmentIds.Length != 0)) return "runtime abilityBuffs(ab" + ab + ",lg" + lg + ") handBuff targetCriteria 夹带白名单/排除附魔表";
            return null;
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  内置原子 1 · Heal（ca20 doHeal：ta30_chosen，固定 vo0 min==max>0 → HealUnit(ctx,target,amount,false)）
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        internal sealed class AtomHealHandler : AtomRowHandler
        {
            internal static readonly AtomHealHandler Instance = new AtomHealHandler();
            AtomHealHandler() { }

            internal override string Kind { get { return AtomRowComposerKindHeal; } }
            internal override TargetPayloadRole TargetRole { get { return TargetPayloadRole.Heal; } }

            internal override AtomRowDecodeOutcome TryDecodeRow(AtomRowDecodeContext dc, AtomRowComposerRowPlan row, out string why)
            {
                why = null;
                var lg = row.Logic;
                if (lg.chosenAbility != 20) return AtomRowDecodeOutcome.NotMine;
                string pw = AtomBuiltinRowPreambleWhy(lg);
                if (pw != null) { why = pw; return AtomRowDecodeOutcome.Rejected; }
                if (dc.Target == null || dc.Target.Subject != AtomRowTargetSubject.Unit) { why = "ca20 doHeal 只收单位目标行（当前目标适配器 " + (dc.Target != null ? dc.Target.Shape : "null") + "）"; return AtomRowDecodeOutcome.Rejected; }
                // ca20 doHeal：只读 healCriteria（固定 vo0 min==max>0）；同行 buff 是 ca20 不读残键（只认严格可解码残形）。
                var h = lg.heal;
                if (h == null || h.valueOptions != 0 || h.minValue <= 0 || h.minValue != h.maxValue) { why = "ca20 doHeal heal 非固定正等值 vo0"; return AtomRowDecodeOutcome.Rejected; }
                if (lg.buff != null && !PilotTruthBuffNeutral(lg.buff))
                {
                    int bt, tn, tv, dm, dr, da, dh, dex;
                    string dw = AtomRowComposerDecodeDormantBuff(lg.buff, out bt, out tn, out tv, out dm, out dr, out da, out dh, out dex);
                    if (dw != null) { why = dw; return AtomRowDecodeOutcome.Rejected; }
                    var d = row.Dormant;
                    d.BuffType = bt; d.BuffTrait = tn; d.BuffTraitValue = tv; d.BuffMelee = dm; d.BuffRanged = dr; d.BuffArmour = da; d.BuffHealth = dh; d.BuffExpiry = dex;
                }
                row.Payload = new AtomHealPayload { Amount = h.minValue };
                return AtomRowDecodeOutcome.Accepted;
            }

            internal override string RuntimeProjectionWhy(AtomRowProjectionContext pc)
            {
                if (pc == null || pc.Card == null || pc.Truth == null) return "runtime abilityHeal 核对上下文为空";
                return AtomBuiltinRuntimeRowHealColumnWhy(pc.Card, pc.Truth, pc.AbilityIndex, pc.LogicIndex);
            }

            internal override int ExecuteRow(AtomRowExecuteContext ec)
            {
                var st = ec.Step; var payload = (AtomHealPayload)st.Payload; int amount = payload.Amount;
                var ctx = ec.Ctx; var targets = ec.Targets; string by = ec.By;
                int declared = 0, stepActual = 0, stepHits = 0;
                for (int k = 0; k < targets.Count; k++)
                {
                    var t = targets[k];
                    if (t == null) continue;
                    AtomExecKernel.AddExtra(AtomExecKernelExtraHealCalls, 1);
                    int before = t.Health;
                    int actual = HealUnit(ctx, t, amount, false);
                    declared += amount;
                    stepActual += actual;
                    if (actual > 0) { AtomExecKernel.AddExtra(AtomExecKernelExtraHealActual, actual); stepHits++; }
                    ctx.Log(by + "：「" + (t.Name ?? "?") + "」 ca20 doHeal 固定 " + amount + "（ta30_chosen 点定目标）⇒ HealUnit 声明 " + amount + " 实际治疗=" + actual + "（Health " + before + "/" + t.MaxHealth + "→" + t.Health + "/" + t.MaxHealth + (t.IsRemnant ? "（残骸）" : "") + "）");
                }
                ctx.Log(by + "：ca20 doHeal 固定治疗 " + amount + " · ta30_chosen 点定 chosen · ca20 只读 healCriteria（vo0 固定不掷骰）⇒ 目标 " + targets.Count + " 个 · 成功回血 " + stepHits + " · 声明总量 " + declared + " · 实际治疗=" + stepActual + "（休眠残键只入闸/投影、⛔不施放）；计数[" + AtomRowComposerCountersText() + "]");
                return stepHits;
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  内置原子 2 · AddStats（ca30 buffOthers · bt1 addStats：固定非负正增量，永久 Scb / EOT·PTS Tsb）
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        internal sealed class AtomAddStatsHandler : AtomRowHandler
        {
            internal static readonly AtomAddStatsHandler Instance = new AtomAddStatsHandler();
            AtomAddStatsHandler() { }

            internal override string Kind { get { return AtomRowComposerKindAddStats; } }

            internal override AtomRowDecodeOutcome TryDecodeRow(AtomRowDecodeContext dc, AtomRowComposerRowPlan row, out string why)
            {
                why = null;
                var lg = row.Logic;
                if (lg.chosenAbility != 30) return AtomRowDecodeOutcome.NotMine;
                // 会话508：仅 bt1 AddStats 放行 furtherMultiplier（原版倍率）；bt3 等仍走原全中性 preamble（AddTrait 自己再拒 fm≠0）。
                string pw = AtomBuiltinRowPreambleCore(lg, lg.buff != null && lg.buff.buffType == 1);
                if (pw != null) { why = pw; return AtomRowDecodeOutcome.Rejected; }
                // ca30 buffOthers：只读 buffEffect；同行 heal 是 ca30 不读残键（只认固定正等值 vo0，只入闸/投影）。
                if (lg.buff == null || PilotTruthBuffNeutral(lg.buff)) { why = "buffOthers buff 缺席/中性"; return AtomRowDecodeOutcome.Rejected; }
                int dormantHeal; string hw = AtomBuiltinDormantHealWhy(lg, out dormantHeal);
                if (hw != null) { why = hw; return AtomRowDecodeOutcome.Rejected; }
                var b = lg.buff;
                if (b.buffType != 1) return AtomRowDecodeOutcome.NotMine;   // bt1 归本 handler；其它 buffType 交后续 handler（bt3 → AddTrait）
                int m, r, a, hp, ex; string dw = AtomRowComposerDecodeAddStats(b, out m, out r, out a, out hp, out ex, true);   // 会话511 · 闸 I：仅此内置 ca30 active AddStats 行接 doNotStack bt1 封闭放行
                if (dw != null) { why = "buffOthers " + dw; return AtomRowDecodeOutcome.Rejected; }
                if (dc.Target == null || dc.Target.Subject != AtomRowTargetSubject.Unit) { why = "ca30 buffOthers addStats 只收单位目标行（当前目标适配器 " + (dc.Target != null ? dc.Target.Shape : "null") + "）"; return AtomRowDecodeOutcome.Rejected; }
                var c = lg.targetCriteria;
                string cid = dc.CardId; string display = dc.DisplayName;
                int ta = dc.Target.Ta;
                var payload = new AtomAddStatsPayload { Melee = m, Ranged = r, Armour = a, Health = hp, Expiry = ex, FurtherMultiplier = lg.furtherMultiplier };
                if (ex == TbPerm)
                {
                    payload.StatRow = new StructuredStatCostBuffRow
                    {
                        CardId = cid, TriggerNumber = 0, Keyword = null, Ca = 30, Pa = 0, Melee = m, Ranged = r, Armour = a, Health = hp,
                        Ta = ta, FriendlyUnits = c.friendlyUnits, EnemyUnits = c.enemyUnits, IncludeHero = c.includeHero, IncludeMinions = c.includeMinions, IncludeSelf = c.includeSelf,
                        KeywordFilter = c.keywordFilter, TraitsFilter = c.traitsFilter,
                    };
                }
                else
                {
                    payload.TimedRow = new StructuredTimedStatBuffRow
                    {
                        CardId = cid, Name = display, Tactic = true, Keyword = null, TriggerNumber = 0, Ca = 30, Pa = 0, Melee = m, Ranged = r, Armour = a, Health = hp,
                        Expiry = ex == TbUntilEndOfTurn ? TtbUntilEndOfTurn : TtbUntilPlayerTurnStart,
                        Ta = ta, FriendlyUnits = c.friendlyUnits, EnemyUnits = c.enemyUnits, IncludeHero = c.includeHero, IncludeMinions = c.includeMinions, IncludeSelf = c.includeSelf,
                        KeywordFilter = c.keywordFilter, TraitsFilter = c.traitsFilter,
                    };
                }
                row.Dormant.HealAmount = dormantHeal;
                row.Payload = payload;
                return AtomRowDecodeOutcome.Accepted;
            }

            internal override string RuntimeProjectionWhy(AtomRowProjectionContext pc)
            {
                if (pc == null || pc.Card == null || pc.Truth == null) return "runtime abilityHeal 核对上下文为空";
                return AtomBuiltinRuntimeRowHealColumnWhy(pc.Card, pc.Truth, pc.AbilityIndex, pc.LogicIndex);
            }

            /// <summary>整卡投影钩：内置 AddStats 兼管 abilityBuffs 旁表审计（含其它行的休眠残键；与原 V23 投影 ⑤ 逐字一致）。</summary>
            internal override string RuntimeCardProjectionWhy(AtomRowCardProjectionContext pc)
            {
                // 会话517 Wave2 · P-SELF · M2-02 最小共享扩展（理由见 P-SELF/报告.md §共享扩展）：本钩子的 abilityBuffs 旁表审计是旧 v23/v13 口径
                // （把非内置原子的 buff 行当「休眠残键」要求 runtime 行无 effectName/文本）。当 M1-04 通用接管路径的 plan 含全局 CardEffect 原子的活性 bt1/bt3 步时
                // 该旧假设不适用（effectName 是表现标签、新原子自己持有整卡投影钩 RuntimeCardProjectionWhy 逐格核对机械列）。
                // 仅此条件让路：旧窄形路径 / 其它新原子的通用 plan 逐字仍走原审计。
                if (pc != null && pc.Plan != null && pc.Plan.UnifiedGenericPath && AtomCardEffectPlanHasEffectStep(pc.Plan)) return null;
                if (pc == null || pc.Card == null || pc.Truth == null || pc.Truth.abilities == null) return "内部 truth/steps 为空";
                return AtomBuiltinRuntimeBuffsTableWhy(pc.Card, pc.Truth);
            }

            internal override int ExecuteRow(AtomRowExecuteContext ec)
            {
                var st = ec.Step; var payload = (AtomAddStatsPayload)st.Payload;
                var ctx = ec.Ctx; var targets = ec.Targets; string by = ec.By;
                int stepHits = 0;
                bool timed = payload.Expiry != TbPerm;
                // 会话508 · 原版 PlayAbility:185-237 → AdjustCardEffect → NewBuffStat vo0（见 StructuredAbility_AtomComposer_AddStatsScaling.cs 头注）：
                //   local_178 基准来自 multiplier 条件（本封闭形严格中性 any ⇒ 1），仅 fm>0 时 ×fm；ca30 每个目标同一倍率，永久/限时同口径，四属性同倍率。
                //   ⛔ 不按 targets.Count / 实际命中数缩放；已死/残骸/空项由唯一原语各自拒收，不影响倍数。
                int scale = AtomAddStatsEffectiveMultiplier(payload.FurtherMultiplier);
                int effMelee = AtomAddStatsScaleValue(payload.Melee, scale), effRanged = AtomAddStatsScaleValue(payload.Ranged, scale), effArmour = AtomAddStatsScaleValue(payload.Armour, scale), effHealth = AtomAddStatsScaleValue(payload.Health, scale);
                StructuredTimedStatBuffRow timedRow = timed && scale != 1 ? AtomAddStatsScaledTimedRow(payload.TimedRow, scale) : payload.TimedRow;
                string scaleNote = scale == 1 ? "" : " ×" + scale + "（原版倍率 fold=" + scale + "：furtherMultiplier=" + payload.FurtherMultiplier + ">0，multiplier=any 基准1；truth raw×" + scale + "）";
                string expiryLabel = payload.Expiry == TbUntilEndOfTurn ? "untilEndOfTurn(本回合末撤)" : (payload.Expiry == TbUntilPlayerTurnStart ? "untilPlayerTurnStart(施放者下个回合开始撤)" : "永久");
                for (int k = 0; k < targets.Count; k++)
                {
                    var t = targets[k];
                    if (t == null) continue;
                    int atk0 = t.Attack, rng0 = t.RangedAttack, arm0 = t.Armor, hp0 = t.Health, mhp0 = t.MaxHealth;
                    int tb0 = t.TempBuffs != null ? t.TempBuffs.Count : -1;
                    // 永久：既有唯一原语 ScbApplyAddStats(…, fold) 直接把四项 ×fold（fold 恒 ≥1：>0 为 fm 原值，否则 1）。限时：唯一原语 TsbApplyAddStats 无 fold 形参 ⇒ 传同倍率缩放后的行副本。
                    bool ok = timed ? TsbApplyAddStats(ctx, t, timedRow, ec.Owner, ec.CastToken, by) : ScbApplyAddStats(ctx, t, payload.StatRow, scale, by);
                    int tb1 = t.TempBuffs != null ? t.TempBuffs.Count : -1;
                    if (ok) { AtomExecKernel.AddExtra(AtomExecKernelExtraStatHits, 1); stepHits++; }
                    ctx.Log(by + "：「" + (t.Name ?? "?") + "」 ca30 buffOthers " + expiryLabel + " addStats melee+" + effMelee + " ranged+" + effRanged + " armour+" + effArmour + " health+" + effHealth + scaleNote + " ⇒ " + (ok ? "已施加" : "未施加（已死/残骸/无可变属性等）") + " atk " + atk0 + "→" + t.Attack + " rng " + rng0 + "→" + t.RangedAttack + " arm " + arm0 + "→" + t.Armor + " hp " + hp0 + "/" + mhp0 + "→" + t.Health + "/" + t.MaxHealth + (timed ? " TempBuffs " + tb0 + "→" + tb1 + " src=" + ec.CastToken : " 永久无 TempBuff") + "（唯一原语 " + (timed ? "TsbApplyAddStats" : "ScbApplyAddStats") + "）");
                }
                ctx.Log(by + "：ca30 buffOthers " + expiryLabel + " addStats（ta30_chosen · 固定值 fold=" + scale + scaleNote + " · 休眠残键只入闸/投影、⛔不施放）⇒ 目标 " + targets.Count + " 个 · 成功 " + stepHits + "；计数[" + AtomRowComposerCountersText() + "]");
                return stepHits;
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  内置原子 3 · AddTrait（ca30 buffOthers · bt3 addTrait：已映射 trait，永久·EOT·PTS → TbApplyTrait）
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        internal sealed class AtomAddTraitHandler : AtomRowHandler
        {
            internal static readonly AtomAddTraitHandler Instance = new AtomAddTraitHandler();
            AtomAddTraitHandler() { }

            internal override string Kind { get { return AtomRowComposerKindAddTrait; } }

            internal override AtomRowDecodeOutcome TryDecodeRow(AtomRowDecodeContext dc, AtomRowComposerRowPlan row, out string why)
            {
                why = null;
                var lg = row.Logic;
                if (lg.chosenAbility != 30) return AtomRowDecodeOutcome.NotMine;
                string pw = AtomBuiltinRowPreambleWhy(lg);
                if (pw != null) { why = pw; return AtomRowDecodeOutcome.Rejected; }
                if (lg.buff == null || PilotTruthBuffNeutral(lg.buff)) { why = "buffOthers buff 缺席/中性"; return AtomRowDecodeOutcome.Rejected; }
                int dormantHeal; string hw = AtomBuiltinDormantHealWhy(lg, out dormantHeal);
                if (hw != null) { why = hw; return AtomRowDecodeOutcome.Rejected; }
                var b = lg.buff;
                if (b.buffType != 3) return AtomRowDecodeOutcome.NotMine;   // bt3 归本 handler（bt1 已由 AddStats 先认领）
                int tn, tv, ex, dm, dr, da, dh; string dw = AtomRowComposerDecodeAddTrait(b, out tn, out tv, out ex, out dm, out dr, out da, out dh);
                if (dw != null) { why = "buffOthers " + dw; return AtomRowDecodeOutcome.Rejected; }
                if (dc.Target == null || dc.Target.Subject != AtomRowTargetSubject.Unit) { why = "ca30 buffOthers addTrait 只收单位目标行（当前目标适配器 " + (dc.Target != null ? dc.Target.Shape : "null") + "）"; return AtomRowDecodeOutcome.Rejected; }
                string key = TbTraitKeyOfNumber(tn);
                var c = lg.targetCriteria;
                string cid = dc.CardId; string display = dc.DisplayName;
                int ta = dc.Target.Ta;
                var payload = new AtomAddTraitPayload
                {
                    TraitNumber = tn, TraitValue = tv, TraitKey = key, Expiry = ex,
                    TraitRow = new StructuredTraitBuffRow
                    {
                        CardId = cid, Name = display, Tactic = true, Keyword = null, TriggerNumber = 0, Ca = 30, Pa = 0, TraitNumber = tn, TraitValue = tv, Expiry = ex,
                        Ta = ta, FriendlyUnits = c.friendlyUnits, EnemyUnits = c.enemyUnits, IncludeHero = c.includeHero, IncludeMinions = c.includeMinions, IncludeSelf = c.includeSelf,
                        KeywordFilter = c.keywordFilter, TraitsFilter = c.traitsFilter, ExcludeTrait = c.excludeTrait, MaxTargets = c.maxTargets, TargetSelectMethod = c.targetSelectMethod,
                    },
                };
                // 休眠残键：ca30 bt3 活动 buff 的属性增量（UM42 行0 ranged+2 等）与同行休眠 heal（ASH50 行1 heal5）只入闸/快照/投影。
                var d = row.Dormant;
                d.BuffType = 3; d.BuffTrait = tn; d.BuffTraitValue = tv; d.BuffMelee = dm; d.BuffRanged = dr; d.BuffArmour = da; d.BuffHealth = dh; d.BuffExpiry = ex;
                d.HealAmount = dormantHeal;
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
                var st = ec.Step; var payload = (AtomAddTraitPayload)st.Payload;
                var ctx = ec.Ctx; var targets = ec.Targets; string by = ec.By;
                int stepHits = 0;
                string keyword = payload.TraitKey ?? TbTraitKeyOfNumber(payload.TraitNumber) ?? "?";
                int writeVal = TbInternalValue(payload.TraitValue);
                int timingBits = TbTimingBits(payload.Expiry);
                bool timed = payload.Expiry != TbPerm;
                string expiryLabel = payload.Expiry == TbUntilEndOfTurn ? "untilEndOfTurn(本回合末撤)" : (payload.Expiry == TbUntilPlayerTurnStart ? "untilPlayerTurnStart(施放者下个回合开始撤)" : "永久");
                for (int k = 0; k < targets.Count; k++)
                {
                    var t = targets[k];
                    if (t == null) continue;
                    int kv0 = t.KwValue(keyword), tb0 = t.TempBuffs != null ? t.TempBuffs.Count : -1;
                    bool ok = TbApplyTrait(ctx, t, payload.TraitRow, ec.Owner, ec.SourceName, by);
                    int kv1 = t.KwValue(keyword), tb1 = t.TempBuffs != null ? t.TempBuffs.Count : -1;
                    if (ok) { AtomExecKernel.AddExtra(AtomExecKernelExtraTraitHits, 1); stepHits++; }
                    ctx.Log(by + "：「" + (t.Name ?? "?") + "」 ca30 buffOthers addTrait(3) " + keyword + "(" + payload.TraitNumber + ") traitValue=" + payload.TraitValue + "（写入层数 " + writeVal + "）" + expiryLabel + " ⇒ " + (ok ? "已施加" : "未施加（已死/残骸/拒收等）") + " KwValue " + kv0 + "→" + kv1 + (timed ? " 限时TempBuff " + tb0 + "→" + tb1 + " timingBits=" + timingBits : " 永久无 TempBuff") + "（唯一原语 TbApplyTrait）");
                }
                ctx.Log(by + "：ca30 buffOthers " + expiryLabel + " addTrait(3) " + keyword + "(" + payload.TraitNumber + ") traitValue=" + payload.TraitValue + "（写入层数 " + writeVal + " · ta30_chosen · 休眠属性残键只入闸/投影、⛔不施加）⇒ 目标 " + targets.Count + " 个 · 成功 " + stepHits + "；计数[" + AtomRowComposerCountersText() + "]");
                return stepHits;
            }
        }
    }
}
