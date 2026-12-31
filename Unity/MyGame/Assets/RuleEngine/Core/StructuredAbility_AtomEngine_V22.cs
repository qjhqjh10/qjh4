// StructuredAbility_AtomEngine_V22.cs — 会话503 · 原子引擎 v22：独立 lane `keyword_unit_ec19_noise_marine`（owner `atom_ec19_threnodic`）
//
// ── 范围（现算整卡可闭合：EC19 恰 1 ability / 2 行，normal 两行均未开工）────────────────────────────────────────────────
//   · EC19 Threnodic Noise Marine（可见 EmperorsChildren 部队 · 3费 近战1 远程4 血4 甲0 · 印 ecstasy=2 · 无 active/alternative）
//       abilities[0] trigger=715 Ecstasy · abilityContext=40 InPlayOrDying · triggerValue/priority/randomAbilityChoice=0 ·
//       actingCardCriteria/targetCriteria/boardCriteria/multiCountCriteria 全缺席；logic 恰 2 行（按 truth 行序结算）：
//         logic[0] ca40 buffSelf · playersAffected=0 · ta20 self · buff{buffType=3 addTrait, trait=220 bloodThirst, traitValue=0, 无 until*/属性增量/旗标}
//           ⇒ 永久（无 until 到期旗标）+ 可叠加（非 permanentBuff/非 doNotStack）：对载体自身 AddEffect → 得到「嗜血」；traitValue 0 是纯存在词，内部层数 1。
//         logic[1] ca20 doHeal · playersAffected=0 · ta20 self · heal{minValue=1,maxValue=1,valueOptions=0} 固定治 1；
//           同行残留 buff{buffType=3,trait=220,traitValue=0} 是 ca20 不读的休眠残键：只入闸/投影，⛔ 绝不二次施加嗜血。
//   · 不认卡号做执行：`_atomEc19Facts` 只是 EC19 的整卡机读 canon 事实表（wf_rulecard.py show EC19 原样登记）；执行体对所有事实卡同一套。
//
// ── 原版证据（会话503 实读；Ghidra 伪 C 第一权威，cpp2il clean C# 对照）────────────────────────────────────────────────
//   【谁触发/何时】RuleCore.CheckEcstasyCrossing（RuleCore.cs:9230-9240，HurtCore:9368 无条件调用）：
//     EnoughPendingDamageToDie(u)==false ∧ u.Card.Has(ecstasy) ∧ hpBefore > X ∧ Health <= X ⇒ FireTriggerOnBoard(ctx,u,"ecstasy")。
//     原版 ShouldTriggerEcastasy（锚点 A145 已订正）：HasDefaultTrait(0x4e2=1250 ecstasy) ∧ !EnoughPendingDamageToDie ∧ X < hpBefore ∧ finalHealth<=X；
//     ResolveDamageDealt 的 IsPlayerTurn()==isPlayer 块只包 Cruelty(720)，Ecstasy 在块外（A150）⇒ 伤者本人越线即发、与哪方回合无关、无一次性标记（治好再掉下去会再发）。
//     本 lane 不动该触发链；Active=0/1 都走同一条 FireTriggerOnBoard。
//   【请求关键词】KeywordTable.Ecstasy == "ecstasy"；_atomTriggerBindings 已登记 {715, ecstasy}（v14 追加 710/720 时保留）。本 lane 不扩表。
//   【ca40 buffSelf 读什么】Ghidra AbilityLogic__PlayAbility.c:1310-1376（iVar8==0x28）；clean AbilityLogic.cs:649-707：
//     只从 abilityLogic.buffEffect(+0x50) 取新实例，targetCard/enchantingCard/originalIsPlayer 都写 thisCard，AdjustCardEffect 后 AddEffect(thisCard, effect, …)。
//     不遍历 possibleTargets、不读 damage/heal/summon/mana/handBuff/targetCriteria。⇒ 目标恒载体自己；truth 其余块皆中性（无休眠）。
//   【buffType3 addTrait 怎么落】Ghidra CardScript__AddEffect.c:461-560（case3）：CardTraitCollection.GetTrait(trait) → 清旧同 trait 记录(RemoveActiveEffects(4)) →
//     按 trait/traitValue/timing(五 until 位+isPlayer)/extrinsic 合并同刻记录（add：TraitValue += incoming；count：+1；replace：max）→ AddTraitSilently(trait)（AddKeyword）。
//     truth buff 五 until* 全 0、extrinsic/permanentBuff/doNotStack 全 0 ⇒ timingBits 0 的普通 addTrait：永久（不登记 TempBuff 到期）+ 每次重新越线再叠一层。
//     trait=220 → DefinedTrait.bloodThirst；traitValue 0（纯存在词）→ 引擎内部层数 1（TbInternalValue；ActionQuota 只看 Has(bloodthirst) ⇒ 每回合行动额度 1→2）。
//   【ca20 doHeal 读什么】Ghidra AbilityLogic__PlayAbility.c:1262-1306；clean AbilityLogic.cs:816,906-960：
//     只读 healCriteria(+0x48) 的 valueOptions/minValue/maxValue，经 GetValueFromCriteria 算一次（vo0 且 min==max ⇒ 固定 1，不掷骰）；
//     上游 GetTargets 给出目标表（ta20 self ⇒ 仅载体自己）；目标数<2 走 HealOneCharacter 否则 HealMultipleCharacters；同 logic 的 buff 等块不读（休眠残键）。
//     HealUnit 唯一口（RuleCore.cs:9489-9535）：!IsAlive ⇒ 0；heal = min(MaxHealth, Health+amount)-Health（满血/溢疗实际 0）；corrupt 拒收；成功才发 Heal 事件。
//   【行序】FireTriggerDeferred → ExecuteStructuredPilotKeyword → Atom：同 ability.logic 按 truth 行序逐行 PlayAbility ⇒ 先 ca40 得嗜血，再 ca20 治 1。
//   【0 RNG】ca40/ca20 固定值路径均无 GetRandomInt；本 lane 不掷、不建存储、不建到期器。
//   【唯一原语】ca40 → 既有 TbApplyTrait(ctx, carrier, StructuredTraitBuffRow, owner, sourceName, by)（StructuredAbility_TraitBuff.cs:561-604；内部 ApplyTraitEffect/AddKeyword + 既有附带广播）；
//     ca20 → RuleCore.HealUnit(ctx, carrier, 1, false)。⛔ 不复制施加/治疗逻辑、不写第二套关键词账、不触碰 PersistentEffects/旧日志。
//
// ── 整卡封闭闸 ────────────────────────────────────────────────────────────────────────────────────────────────────
//   ① 事实快筛 AtomEc19RequestEntry：仅 card.Id=="EC19" × requested keyword 规范化后=="ecstasy"（AtomKeywordOf 大小写不敏感；其它词/其它卡立即 null 零编译零计数）。
//   ② truth 整卡：CardDto 实载卡级字段（id/name/cardType/keyword/targeted/maxTargets/hasActiveAbility/hasAlternativeAbility/cardTraits 唯一 ecstasy=2）
//      + GtCanonAbility/GtCanonLogic 两行逐字等于事实表；ability 头 + 两行显式解码（chosenAbility/playersAffected/fm/chance/checkCaster/multiplier/
//      damage/handBuff/mana/summon/ta20 criteria/buff 全字段/heal）逐格。truth 漂移：静默 false（零 Drift、零计数、零状态；与 v16/v19 同族口径）。
//   ③ 运行期投影（只读 CardDef/CardDatabase/truth）：卡种/IsUnit/Targeted/印刷关键词恰 {ecstasy} 且 EcstasyX=2（印刷战斗数值 Cost/攻/远/血/甲只进 DATA/快照，不进闸——与 v16/v20 一致）；
//      TriggerAbilityIndices 与 TriggerAbilityRowsOf(715) 恰两行 {0:0:715:0:40:0, 0:1:715:0:20:0}；两行 36 格皆纯 ta20 self 且 truth 外无行；
//      abilityBuffs 恰两行 {ab0,lg0} 与 {ab0,lg1} 均 bt3/trait220/tv0 其余全中性（lg1 只投影不施放）；abilityHeal 全卡唯一一行 {ab0,lg1,min1,max1,vo0} 且 (0,0) 无；
//      abilityDamage 两行全零、abilityMana 空、abilitySummon 两行中性、acting/level criteria 空、unitConditions 空。
//     任一不符 ⇒ AtomEc19NoteDrift（DriftRejects+1；同卡同因警告一次）并整卡拒认 false：零 runs/steps/原语/状态/RNG/日志，旧路原样接管（与 v16/v14 同口径）。
//
// ── 计数（全独立；⛔ 不读写旧 `_atomKit` / v14 _atomEcHeal* / v15 _atomHealFixed* / v16 _atomEcMulti* / v17 / v18 / v19 / v20 计数）──
//   _atomEc19Runs：认领并进入执行体的触发次数（编译通过后 +1；含满血/残骸/已死等防御边界）。
//   _atomEc19Steps：执行的行步数（每次 runs 恒 +2：step0 ca40、step1 ca20）。
//   _atomEc19TraitApplied：TbApplyTrait 返回 true 的次数（每触发 0/1；残骸/已死/拒收不计）。
//   _atomEc19HealCalls：调 RuleCore.HealUnit 的次数（每次 runs 恒 +1，含满血/已死/残骸/corrupt 实际 0）。
//   _atomEc19HealActual：HealUnit 返回的实际回血点数之和（0 或 1）。
//   _atomEc19Declined：一次执行结束 fired==0 的次数（fired = TraitApplied 次数 + 实际回血>0 的行数；满血但已上嗜血 ⇒ fired1 不 declined）。
//   _atomEc19DriftRejects：运行期投影不符导致编译拒认的次数（每次 +1；同卡同因警告去重）。
//   0 RNG / 0 新游戏状态 / 0 新存储。只读 ForTest：StructuredAtomOwnsEc19ForTest / StructuredAtomEc19OwnsKeywordForTest / StructuredAtomEc19SnapshotForTest /
//   StructuredAtomEc19RunsForTest / StepsForTest / TraitAppliedForTest / HealCallsForTest / HealActualForTest / DeclinedForTest / DriftRejectsForTest / CountersForTest /
//   ResetStructuredAtomEc19ForTest。
// =====================================================================================================================

using System;
using System.Collections.Generic;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        internal const string AtomLaneEc19 = "keyword_unit_ec19_noise_marine";
        internal const string AtomEc19Owner = "atom_ec19_threnodic";
        internal const string AtomEc19Name = "Ec19";
        internal const string AtomEc19KeywordEcstasy = "ecstasy";
        internal const int AtomEc19Trigger = 715;
        internal const int AtomEc19TraitBloodThirst = 220;
        internal const int AtomEc19TraitNumberExpected = 220;
        internal const int AtomEc19TraitValueExpected = 0;
        internal const int AtomEc19HealAmount = 1;

        /// <summary>v22 一行真值规格（只读；执行只按真值字段，不认标签）。</summary>
        sealed class AtomEc19RowSpec
        {
            public string Kind;                       // "AddTrait"（step0 ca40）/ "Heal"（step1 ca20）
            public int Ca, Ta, TraitNumber, TraitValue, Expiry, HealAmount;
            public int HealMin, HealMax, HealValueOptions;
            // step1 同行休眠 buff 残键（只入闸/投影，⛔ 不施放）：bt3 / trait220 / tv0
            public int DormantBuffType, DormantTrait, DormantTraitValue;
        }

        /// <summary>v22 每卡机读 canon 事实表（wf_rulecard.py show EC19 原样登记；⛔ 不手改字面量、不写执行分支）。仅 EC19 一张。</summary>
        sealed class AtomEc19FactEntry
        {
            public string CardId, Name;
            // 卡级 truth 事实（CardAbilitiesTruth.CardDto 实载列）
            public int CardType, Keyword, Targeted, MaxTargets, HasActiveAbility, HasAlternativeAbility;
            public int TraitId, TraitValue;
            public string TraitName;
            // 原版印刷战斗数值（只进 DATA/快照核对；运行期闸只卡结构/触发印刷事实，与 v16/v20 同口径）
            public int Cost, Melee, Range, Health, Armour, EcstasyX;
            public string[] AbilityCanons;
            public string[][] LogicCanons;
        }

        // 逐字抄自 wf_rulecard.py v0.7.1 show EC19（truth cards_truth.json md5 2e1f9bb681231077120474fcf98f5ab7）。
        //   canon.ability[0] = abilityContext=40;trigger=715
        //   canon.logic[0]   = buff=buffType=3;trait=220;chosenAbility=40;targetCriteria=targetsAffected=20
        //   canon.logic[1]   = buff=buffType=3;trait=220;chosenAbility=20;heal=maxValue=1;minValue=1;targetCriteria=targetsAffected=20
        static readonly AtomEc19FactEntry[] _atomEc19Facts =
        {
            new AtomEc19FactEntry
            {
                CardId = "EC19", Name = "Threnodic Noise Marine",
                CardType = 0, Keyword = 5, Targeted = 0, MaxTargets = 0, HasActiveAbility = 0, HasAlternativeAbility = 0,
                TraitId = 1250, TraitValue = 2, TraitName = "ecstasy",
                Cost = 3, Melee = 1, Range = 4, Health = 4, Armour = 0, EcstasyX = 2,
                AbilityCanons = new[] { "abilityContext=40;trigger=715" },
                LogicCanons = new[]
                {
                    // 唯一 ability ab0 的 logic[0..1]（外层 = ability 数 1，内层 = 该 ability 的 logic 行数 2）
                    new[] { "buff=buffType=3;trait=220;chosenAbility=40;targetCriteria=targetsAffected=20", "buff=buffType=3;trait=220;chosenAbility=20;heal=maxValue=1;minValue=1;targetCriteria=targetsAffected=20" },
                },
            },
        };

        sealed class AtomEc19Plan
        {
            public string CardId, Name, Keyword, Lane, Owner;
            public int TriggerNumber, AbilityIndex, AbilityContext;
            public AtomEc19FactEntry Fact;
            public AtomEc19RowSpec Row0, Row1;
            public StructuredTraitBuffRow TraitRow;     // step0 交给既有 TbApplyTrait 的只读视图（永久 addTrait，TraitNumber=220, TraitValue=0, Expiry=TbPerm）
        }

        static int _atomEc19Runs;
        static int _atomEc19Steps;
        static int _atomEc19TraitApplied;
        static int _atomEc19HealCalls;
        static int _atomEc19HealActual;
        static int _atomEc19Declined;
        static int _atomEc19DriftRejects;
        static readonly HashSet<string> _atomEc19DriftNoted = new HashSet<string>(StringComparer.Ordinal);

        /// <summary>v22 只读诊断：认领并进入执行体的次数（含满血/残骸/已死等防御边界；累计，Reset 清零；⛔ 与旧 lane 计数互不相干）。</summary>
        public static int StructuredAtomEc19RunsForTest { get { return _atomEc19Runs; } }
        /// <summary>v22 只读诊断：执行的行步数（每次 runs +2：ca40 addTrait、ca20 doHeal）。</summary>
        public static int StructuredAtomEc19StepsForTest { get { return _atomEc19Steps; } }
        /// <summary>v22 只读诊断：TbApplyTrait 返回真的次数（每触发 0/1；残骸/已死/拒收不计）。</summary>
        public static int StructuredAtomEc19TraitAppliedForTest { get { return _atomEc19TraitApplied; } }
        /// <summary>v22 只读诊断：调 RuleCore.HealUnit 的次数（每次 runs +1；含满血/残骸/已死/corrupt 实际 0）。</summary>
        public static int StructuredAtomEc19HealCallsForTest { get { return _atomEc19HealCalls; } }
        /// <summary>v22 只读诊断：HealUnit 实际回血返回值之和（满血/溢疗/corrupt/已死为 0）。</summary>
        public static int StructuredAtomEc19HealActualForTest { get { return _atomEc19HealActual; } }
        /// <summary>v22 只读诊断：一次执行结束 fired==0 的次数（fired = TraitApplied + 实际回血>0 的行数）。</summary>
        public static int StructuredAtomEc19DeclinedForTest { get { return _atomEc19Declined; } }
        /// <summary>v22 只读诊断：运行期投影漂移导致整卡拒认的次数（每次编译失败 +1；同卡同因警告去重）。</summary>
        public static int StructuredAtomEc19DriftRejectsForTest { get { return _atomEc19DriftRejects; } }
        public static string StructuredAtomEc19CountersForTest { get { return AtomEc19CountersText(); } }

        public static void ResetStructuredAtomEc19ForTest()
        {
            _atomEc19Runs = 0; _atomEc19Steps = 0; _atomEc19TraitApplied = 0; _atomEc19HealCalls = 0; _atomEc19HealActual = 0; _atomEc19Declined = 0; _atomEc19DriftRejects = 0;
            _atomEc19DriftNoted.Clear();
        }

        static string AtomEc19CountersText()
        {
            return "runs=" + _atomEc19Runs + " steps=" + _atomEc19Steps + " traitApplied=" + _atomEc19TraitApplied + " healCalls=" + _atomEc19HealCalls + " healActual=" + _atomEc19HealActual + " declined=" + _atomEc19Declined + " drift=" + _atomEc19DriftRejects;
        }

        static void AtomEc19NoteDrift(string cardId, string why)
        {
            _atomEc19DriftRejects++;
            string key = (cardId ?? "?") + "|" + (why ?? "?");
            if (_atomEc19DriftNoted.Add(key))
                UnityEngine.Debug.LogWarning("[B519ATOMEC19] 原子引擎 v22 " + AtomLaneEc19 + " 「" + (cardId ?? "?") + "」运行期投影漂移（" + why + "）⇒ 整卡拒认回落旧路（⛔ 不半执行、不掷随机、不改状态、不计 runs）。");
        }

        static AtomEc19FactEntry AtomEc19FactOf(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < _atomEc19Facts.Length; i++)
                if (string.Equals(_atomEc19Facts[i].CardId, id, StringComparison.Ordinal)) return _atomEc19Facts[i];
            return null;
        }

        /// <summary>v22 事实快筛（不编译、不计数、不记 Drift）：仅 EC19 事实卡 × requested keyword 规范化(AtomKeywordOf)==ecstasy。非本 lane 立即 null。</summary>
        static AtomEc19FactEntry AtomEc19RequestEntry(CardDef card, string keyword)
        {
            if (card == null || string.IsNullOrEmpty(card.Id) || string.IsNullOrEmpty(keyword)) return null;
            string k = AtomKeywordOf(keyword);
            if (!string.Equals(k, AtomEc19KeywordEcstasy, StringComparison.Ordinal)) return null;
            return AtomEc19FactOf(card.Id);
        }

        // ── truth 整卡 canon + 卡级事实 + 逐格 ───────────────────────────────────────────────────────────
        static bool AtomEc19WholeTruthMatches(CardAbilitiesTruth.CardDto tc, AtomEc19FactEntry entry)
        {
            if (tc == null || entry == null) return false;
            if (!string.Equals(tc.id ?? "", entry.CardId, StringComparison.Ordinal)) return false;
            if (!string.Equals(tc.name ?? "", entry.Name, StringComparison.Ordinal)) return false;
            if (tc.cardType != entry.CardType || tc.keyword != entry.Keyword || tc.targeted != entry.Targeted || tc.maxTargets != entry.MaxTargets) return false;
            if (tc.hasActiveAbility != entry.HasActiveAbility || tc.hasAlternativeAbility != entry.HasAlternativeAbility) return false;
            var trs = tc.cardTraits;
            if (trs == null || trs.Length != 1 || trs[0] == null) return false;
            if (trs[0]._trait != entry.TraitId || trs[0]._traitValue != entry.TraitValue) return false;
            if (!string.Equals(trs[0].name ?? "", entry.TraitName, StringComparison.Ordinal)) return false;
            var abils = tc.abilities;
            if (abils == null || entry.AbilityCanons == null || entry.LogicCanons == null || abils.Length != entry.AbilityCanons.Length || abils.Length != entry.LogicCanons.Length) return false;
            for (int a = 0; a < abils.Length; a++)
            {
                var ab = abils[a];
                if (ab == null) return false;
                if (!string.Equals(GtCanonAbility(ab) ?? "", entry.AbilityCanons[a] ?? "", StringComparison.Ordinal)) return false;
                var lgs = ab.logic; var want = entry.LogicCanons[a];
                if (lgs == null || want == null || lgs.Length != want.Length) return false;
                for (int l = 0; l < lgs.Length; l++)
                {
                    if (lgs[l] == null) return false;
                    if (!string.Equals(GtCanonLogic(lgs[l]) ?? "", want[l] ?? "", StringComparison.Ordinal)) return false;
                }
            }
            return true;
        }

        /// <summary>truth addTrait 载荷：除 buffType/trait/traitValue 外其余全字段默认（含五 until* 位/extrinsic/permanentBuff/doNotStack/属性增量/附魔/文本）。</summary>
        static bool AtomEc19BuffOtherFieldsZero(CardAbilitiesTruth.BuffDto b)
        {
            if (b == null) return false;
            return b.triggerEnchantAnim == 0 && b.extrinsic == 0 && b.extrinsicVariable == 0
                && b.untilEndOfTurn == 0 && b.untilPlayerTurnStart == 0 && b.untilEnemyTurnStart == 0 && b.untilFollowingPlayerTurnStart == 0 && b.untilNextAttack == 0
                && b.newRace == 0
                && b.meleeAttackChange == 0 && b.meleeAttackValueOptions == 0 && b.rangeAttackChange == 0 && b.rangeAttackValueOptions == 0
                && b.armourChange == 0 && b.armourValueOptions == 0 && b.healthChange == 0 && b.healthValueOptions == 0
                && b.costChange == 0 && b.costValueOptions == 0 && b.randomValueChange == 0 && b.permanentBuff == 0 && b.doNotStack == 0
                && b.markOfChaosType == 0 && b.daemonHostType == 0 && b.mutationType == 0
                && string.IsNullOrEmpty(b.effectName) && string.IsNullOrEmpty(b.effectText)
                && (b.enchantment == null || (b.enchantment.m_FileID == 0 && b.enchantment.m_PathID == 0));
        }

        /// <summary>truth 两行共同的 buff 载荷：bt3 addTrait · trait=220 bloodThirst · traitValue=0 · 无任何 until*/旗标/增量。返回 null=吻合。</summary>
        static string AtomEc19TruthAddTraitWhy(CardAbilitiesTruth.BuffDto b, string where)
        {
            if (b == null) return where + " buff 缺席（truth 应为 buffType=3, trait=220, traitValue=0）";
            if (b.buffType != 3) return where + " buffType=" + b.buffType + "≠3(addTrait)";
            if (b.trait != AtomEc19TraitNumberExpected) return where + " trait=" + b.trait + "≠220(bloodThirst)";
            if (b.traitValue != AtomEc19TraitValueExpected) return where + " traitValue=" + b.traitValue + "≠0";
            if (!AtomEc19BuffOtherFieldsZero(b)) return where + " buff 夹带属性增量/until* 时限/extrinsic/permanent/doNotStack/附魔/文本字段";
            return null;
        }

        /// <summary>v22 step0（lg0）truth 逐格解码：ca40 buffSelf · ta20 self · buff bt3 trait220 tv0 无 until*。返回 null=吻合。</summary>
        static string AtomEc19DecodeBuffSelfTraitTruth(CardAbilitiesTruth.LogicDto lg, out AtomEc19RowSpec spec)
        {
            spec = null;
            if (lg == null) return "logic[0] 缺席";
            if (lg.chosenAbility != 40) return "logic[0] chosenAbility=" + lg.chosenAbility + "≠40(buffSelf)";
            if (lg.playersAffected != 0) return "logic[0] playersAffected=" + lg.playersAffected + "≠0（ca40 不读）";
            if (lg.furtherMultiplier != 0) return "logic[0] furtherMultiplier=" + lg.furtherMultiplier + "≠0";
            if (lg.chanceOfHappening != 0) return "logic[0] chanceOfHappening=" + lg.chanceOfHappening + "≠0";
            if (lg.checkIfCasterInPlay != 0) return "logic[0] checkIfCasterInPlay=" + lg.checkIfCasterInPlay + "≠0";
            if (!TruthCriteriaAbsent(lg.multiplier)) return "logic[0] multiplier 非缺席（动态倍率不归本 lane）";
            if (!PilotTruthDamageNeutral(lg.damage)) return "logic[0] damage 非中性（ca40 只读 buffEffect）";
            if (!PilotTruthHealNeutral(lg.heal)) return "logic[0] heal 非中性（truth lg0 无治疗载荷）";
            if (!PilotTruthHandBuffNeutral(lg.handBuff)) return "logic[0] handBuff 非中性";
            if (!PilotTruthManaNeutral(lg.manaBuff)) return "logic[0] manaBuff 非中性";
            if (!AtomSummonNeutral(lg.summon)) return "logic[0] summon 非中性";
            string cwhy = AtomOnlyTaWhy(lg.targetCriteria, 20); if (cwhy != null) return "logic[0] criteria：" + cwhy;
            string bwhy = AtomEc19TruthAddTraitWhy(lg.buff, "logic[0]"); if (bwhy != null) return bwhy;
            spec = new AtomEc19RowSpec
            {
                Kind = AtomAddTraitName, Ca = 40, Ta = 20, TraitNumber = AtomEc19TraitNumberExpected, TraitValue = AtomEc19TraitValueExpected, Expiry = TbPerm, HealAmount = 0,
            };
            return null;
        }

        /// <summary>v22 step1（lg1）truth 逐格解码：ca20 doHeal · ta20 self · heal 固定 {1,1,vo0}；同行 buff{bt3,trait220,tv0} 是休眠残键（登记入闸/投影，⛔不施放）。</summary>
        static string AtomEc19DecodeHealSelfTruth(CardAbilitiesTruth.LogicDto lg, out AtomEc19RowSpec spec)
        {
            spec = null;
            if (lg == null) return "logic[1] 缺席";
            if (lg.chosenAbility != 20) return "logic[1] chosenAbility=" + lg.chosenAbility + "≠20(doHeal)";
            if (lg.playersAffected != 0) return "logic[1] playersAffected=" + lg.playersAffected + "≠0（ca20 不读）";
            if (lg.furtherMultiplier != 0) return "logic[1] furtherMultiplier=" + lg.furtherMultiplier + "≠0";
            if (lg.chanceOfHappening != 0) return "logic[1] chanceOfHappening=" + lg.chanceOfHappening + "≠0";
            if (lg.checkIfCasterInPlay != 0) return "logic[1] checkIfCasterInPlay=" + lg.checkIfCasterInPlay + "≠0";
            if (!TruthCriteriaAbsent(lg.multiplier)) return "logic[1] multiplier 非缺席（动态倍率不归本 lane）";
            if (!PilotTruthDamageNeutral(lg.damage)) return "logic[1] damage 非中性（ca20 只读 healCriteria）";
            if (!PilotTruthHandBuffNeutral(lg.handBuff)) return "logic[1] handBuff 非中性";
            if (!PilotTruthManaNeutral(lg.manaBuff)) return "logic[1] manaBuff 非中性";
            if (!AtomSummonNeutral(lg.summon)) return "logic[1] summon 非中性";
            string cwhy = AtomOnlyTaWhy(lg.targetCriteria, 20); if (cwhy != null) return "logic[1] criteria：" + cwhy;
            var h = lg.heal;
            if (h == null || h.valueOptions != 0 || h.minValue != AtomEc19HealAmount || h.maxValue != AtomEc19HealAmount)
                return "logic[1] heal 不是固定 1（须 vo0 且 min==max==1；实得 min=" + (h != null ? h.minValue : 0) + " max=" + (h != null ? h.maxValue : 0) + " vo=" + (h != null ? h.valueOptions : 0) + "）";
            string bwhy = AtomEc19TruthAddTraitWhy(lg.buff, "logic[1](休眠残键)"); if (bwhy != null) return bwhy;
            spec = new AtomEc19RowSpec
            {
                Kind = AtomHealFixedName, Ca = 20, Ta = 20, TraitNumber = 0, TraitValue = 0, Expiry = TbPerm, HealAmount = AtomEc19HealAmount,
                HealMin = h.minValue, HealMax = h.maxValue, HealValueOptions = h.valueOptions,
                DormantBuffType = 3, DormantTrait = AtomEc19TraitNumberExpected, DormantTraitValue = AtomEc19TraitValueExpected,
            };
            return null;
        }

        // ── 运行期投影（只读 CardDef/CardDatabase/truth；整卡/36 格/载荷列逐行逐格）────────────────────────────
        static bool AtomEc19StrArrEmpty(string[] a) { return a == null || a.Length == 0; }

        /// <summary>运行期 abilityBuffs 单行（step0 活动 ca40 行 或 step1 只投影的休眠行）：{Ab0,Lg,bt3,trait220,tv0} 其余全 0 且非 handBuff。</summary>
        static string AtomEc19RuntimeBuffWhy(CardDatabase.AbilityBuffSpec b, int ab, int lg)
        {
            if (b == null) return "runtime abilityBuffs(ab" + ab + ",lg" + lg + ") 行为 null";
            if (b.Ab != ab || b.Lg != lg || b.IsHandBuff) return "runtime abilityBuffs(ab" + ab + ",lg" + lg + ") 占位不符 ab=" + b.Ab + " lg=" + b.Lg + " hand=" + b.IsHandBuff;
            if (b.BuffType != 3 || b.Trait != AtomEc19TraitNumberExpected || b.TraitValue != AtomEc19TraitValueExpected)
                return "runtime abilityBuffs(ab" + ab + ",lg" + lg + ") 内容漂移 bt=" + b.BuffType + " trait=" + b.Trait + " tv=" + b.TraitValue + "（应 bt3/trait220/tv0）";
            if (b.NewRace != 0 || b.MeleeAttackChange != 0 || b.MeleeAttackValueOptions != 0 || b.RangeAttackChange != 0 || b.RangeAttackValueOptions != 0
                || b.ArmourChange != 0 || b.ArmourValueOptions != 0 || b.HealthChange != 0 || b.HealthValueOptions != 0
                || b.CostChange != 0 || b.CostValueOptions != 0 || b.RandomValueChange != 0 || b.PermanentBuff != 0 || b.DoNotStack != 0
                || b.MarkOfChaosType != 0 || b.DaemonHostType != 0 || b.MutationType != 0 || b.Extrinsic != 0 || b.ExtrinsicVariable != 0
                || b.UntilEndOfTurn != 0 || b.UntilPlayerTurnStart != 0 || b.UntilEnemyTurnStart != 0 || b.UntilFollowingPlayerTurnStart != 0 || b.UntilNextAttack != 0
                || !string.IsNullOrEmpty(b.EnchantmentId) || b.EnchantmentPathId != 0)
                return "runtime abilityBuffs(ab" + ab + ",lg" + lg + ") 夹带属性增量/时限/extrinsic/permanent/doNotStack/附魔字段（只允许 bt3/trait220/tv0）";
            return null;
        }

        /// <summary>v22 运行期投影闸（只读 CardDef/CardDatabase/truth）。返回 null=全符；否则 Drift 原因。</summary>
        static string AtomEc19RuntimeProjectionWhy(CardDef card, CardAbilitiesTruth.CardDto tc, AtomEc19FactEntry e, AtomEc19RowSpec s0, AtomEc19RowSpec s1)
        {
            if (card == null || tc == null || e == null || s0 == null || s1 == null) return "v22 内部事实/规格为空";
            if (tc.abilities == null || tc.abilities.Length != 1 || tc.abilities[0] == null || tc.abilities[0].logic == null || tc.abilities[0].logic.Length != 2
                || tc.abilities[0].logic[0] == null || tc.abilities[0].logic[1] == null) return "v22 truth abilities 形状异常";
            // ① 卡级结构/印刷触发事实（CardDef 运行期只读）：卡种/目标标记/印刷关键词只恰 ecstasy 且 X=2（印刷战斗数值由 DATA/快照核对，不进闸）
            if (card.CardType != e.CardType || !card.IsUnit) return "v22 runtime 不是部队 cardType=" + card.CardType + " isUnit=" + card.IsUnit + " 与事实表 " + e.CardType + " 不一致";
            if (card.Targeted != e.Targeted) return "v22 runtime Targeted=" + card.Targeted + " 与事实表 targeted=" + e.Targeted + " 不一致";
            if (!card.Has(KeywordTable.Ecstasy) || card.EcstasyX != e.EcstasyX) return "v22 runtime 印刷 ecstasy 缺失或 X≠2（Has=" + card.Has(KeywordTable.Ecstasy) + " X=" + card.EcstasyX + "）";
            if (card.Keywords == null || card.Keywords.Count != 1 || card.Has(KeywordTable.BloodThirst)) return "v22 runtime 印刷关键词集不是恰 {ecstasy}（count=" + (card.Keywords == null ? -1 : card.Keywords.Count) + " hasBloodThirst=" + card.Has(KeywordTable.BloodThirst) + "）";
            // ② TriggerAbilityIndices 整卡逐行 = truth 全部 (Ab:Lg:Trigger:TriggerValue:Ca:Pa)
            var all = card.TriggerAbilityIndices;
            if (all == null) return "v22 runtime TriggerAbilityIndices 未知（旧表）";
            var expIdx = new List<string>(8);
            for (int ai = 0; ai < tc.abilities.Length; ai++)
            {
                var ab0 = tc.abilities[ai];
                for (int li = 0; li < ab0.logic.Length; li++)
                {
                    var lg0 = ab0.logic[li];
                    expIdx.Add(ai + ":" + li + ":" + ab0.trigger + ":" + ab0.triggerValue + ":" + lg0.chosenAbility + ":" + lg0.playersAffected);
                }
            }
            if (all.Length != expIdx.Count) return "v22 runtime TriggerAbilityIndices 行数=" + all.Length + "≠truth " + expIdx.Count;
            for (int i = 0; i < expIdx.Count; i++)
            {
                var ar = all[i];
                if (ar == null) return "v22 runtime TriggerAbilityIndices[" + i + "] 为空";
                string sig = ar.Ab + ":" + ar.Lg + ":" + ar.Trigger + ":" + ar.TriggerValue + ":" + ar.Ca + ":" + ar.Pa;
                if (!string.Equals(sig, expIdx[i], StringComparison.Ordinal)) return "v22 runtime TriggerAbilityIndices[" + i + "]=" + sig + " 与 truth " + expIdx[i] + " 不一致";
            }
            // ③ TriggerAbilityRowsOf(715) = truth 全部 trigger715 行（两行同属唯一 ability ab0）
            var rows = card.TriggerAbilityRowsOf(AtomEc19Trigger);
            var expRows = new List<string>(8);
            for (int ai = 0; ai < tc.abilities.Length; ai++)
            {
                var ab0 = tc.abilities[ai];
                if (ab0.trigger != AtomEc19Trigger) continue;
                for (int li = 0; li < ab0.logic.Length; li++)
                {
                    var lg0 = ab0.logic[li];
                    expRows.Add(ai + ":" + li + ":" + ab0.trigger + ":" + ab0.triggerValue + ":" + lg0.chosenAbility + ":" + lg0.playersAffected);
                }
            }
            if (rows == null || rows.Length != expRows.Count) return "v22 runtime TriggerAbilityRowsOf(715) 行数=" + (rows == null ? "null" : rows.Length.ToString()) + "≠truth " + expRows.Count;
            for (int i = 0; i < expRows.Count; i++)
            {
                var rr = rows[i];
                if (rr == null) return "v22 runtime TriggerAbilityRowsOf(715)[" + i + "] 为空";
                string rsig = rr.Ab + ":" + rr.Lg + ":" + rr.Trigger + ":" + rr.TriggerValue + ":" + rr.Ca + ":" + rr.Pa;
                if (!string.Equals(rsig, expRows[i], StringComparison.Ordinal)) return "v22 runtime TriggerAbilityRowsOf(715)[" + i + "]=" + rsig + " 与 truth " + expRows[i] + " 不一致";
            }
            if (expRows.Count != 2 || !string.Equals(expRows[0], "0:0:715:0:40:0", StringComparison.Ordinal) || !string.Equals(expRows[1], "0:1:715:0:20:0", StringComparison.Ordinal))
                return "v22 truth trigger715 行序不是 {ab0/lg0/ca40, ab0/lg1/ca20}";
            // ④ 36 格逐行：truth 每一行都必须有运行期行且为纯 ta20 self；truth 之外不得多出行
            if (!card.AbilityTargetCriteriaVersioned) return "v22 runtime abilityTargetCriteria 未知（旧表）";
            for (int ai = 0; ai <= tc.abilities.Length; ai++)
            {
                for (int li = 0; li < 8; li++)
                {
                    bool truthHas = ai < tc.abilities.Length && tc.abilities[ai] != null && tc.abilities[ai].logic != null && li < tc.abilities[ai].logic.Length && tc.abilities[ai].logic[li] != null;
                    var cs = card.AbilityTargetCriteriaAt(ai, li);
                    if (!truthHas) { if (cs != null) return "v22 runtime 多出 abilityTargetCriteria(" + ai + "," + li + ")（truth 无此行）"; continue; }
                    if (cs == null) return "v22 runtime abilityTargetCriteria(" + ai + "," + li + ") 缺失/未知";
                    if (!AtomUnitAddTraitRuntimeCriteriaSelfOk(cs)) return "v22 runtime AbilityTargetCriteriaAt(" + ai + "," + li + ") 不是纯 ta20 self 投影（truth targetsAffected=20）";
                }
            }
            // ⑤ abilityBuffs：恰 {ab0,lg0} 活动 ca40 行与 {ab0,lg1} 只投影的休眠行；两行 bt3 trait220 tv0 其余全中性
            var buffs = CardDatabase.AbilityBuffsOf(card);
            if (buffs == null) return "v22 runtime abilityBuffs 未知（旧表）";
            if (buffs.Count != 2) return "v22 runtime abilityBuffs 行数=" + buffs.Count + "≠2（truth lg0/lg1 各一行 bt3 trait220）";
            bool seen0 = false, seen1 = false;
            for (int k = 0; k < buffs.Count; k++)
            {
                var b = buffs[k];
                if (b == null) return "v22 runtime abilityBuffs[" + k + "] 为空";
                if (b.Ab != 0) return "v22 runtime abilityBuffs[" + k + "] Ab=" + b.Ab + "≠0";
                if (b.Lg == 0) { if (seen0) return "v22 runtime abilityBuffs lg0 重复"; seen0 = true; string w0 = AtomEc19RuntimeBuffWhy(b, 0, 0); if (w0 != null) return "v22 " + w0; }
                else if (b.Lg == 1) { if (seen1) return "v22 runtime abilityBuffs lg1 重复"; seen1 = true; string w1 = AtomEc19RuntimeBuffWhy(b, 0, 1); if (w1 != null) return "v22 " + w1; }
                else return "v22 runtime abilityBuffs[" + k + "] Lg=" + b.Lg + " 无对应 truth 行";
            }
            if (!seen0 || !seen1) return "v22 runtime abilityBuffs 缺 truth 行（lg0=" + seen0 + " lg1=" + seen1 + "）";
            // ⑥ damage/heal/mana/summon 整卡逐行投影（休眠载荷只入闸/投影，⛔ 不施放）；行外多出的投影也算漂移
            if (!card.HasAbilityDamage || !card.HasAbilityHeal || !card.HasAbilityManaBuff || !card.HasAbilitySummon) return "v22 runtime 载荷列未知（旧表）";
            if (card.AbilityManaBuffSole() != null || card.AbilityManaBuffAt(0, 0) != null || card.AbilityManaBuffAt(0, 1) != null || card.AbilityManaBuffAt(1, 0) != null || card.AbilityManaBuffAt(0, 2) != null) return "v22 runtime abilityMana 有行（truth 两行均无能量载荷）";
            for (int ai = 0; ai < tc.abilities.Length; ai++)
            {
                var ab2 = tc.abilities[ai];
                for (int li = 0; li < ab2.logic.Length; li++)
                {
                    var lg = ab2.logic[li];
                    var dg = lg.damage;
                    int emin = dg != null ? dg.minDamage : 0, emax = dg != null ? dg.maxDamage : 0, etype = dg != null ? dg.damageType : 0, evo = dg != null ? dg.valueOptions : 0;
                    var d = card.AbilityDamageAt(ai, li);
                    if (d == null || d.Ab != ai || d.Lg != li || d.Min != emin || d.Max != emax || d.Type != etype || d.ValueOptions != evo) return "v22 runtime abilityDamage(" + ai + "," + li + ") 与 truth 投影不一致（truth 两行 damage 全中性）";
                    var rh = card.AbilityHealAt(ai, li);
                    if (li == 0)
                    {
                        if (rh != null) return "v22 runtime abilityHeal(0,0) 非空（truth lg0 ca40 无治疗载荷）";
                    }
                    else
                    {
                        if (rh == null || rh.Ab != 0 || rh.Lg != 1 || rh.Min != AtomEc19HealAmount || rh.Max != AtomEc19HealAmount || rh.ValueOptions != 0)
                            return "v22 runtime abilityHeal(0,1) 与 truth 固定 {min1,max1,vo0} 不一致";
                    }
                    if (card.AbilityManaBuffAt(ai, li) != null) return "v22 runtime abilityMana(" + ai + "," + li + ") 非空（truth 无能量载荷）";
                    string sw = AtomSingleAddTraitRuntimeSummonWhy(card.AbilitySummonAt(ai, li), lg.summon, ai, li);
                    if (sw != null) return "v22 " + sw;
                }
            }
            var soleHeal = card.AbilityHealSole();
            if (soleHeal == null || soleHeal.Ab != 0 || soleHeal.Lg != 1 || soleHeal.Min != AtomEc19HealAmount || soleHeal.Max != AtomEc19HealAmount || soleHeal.ValueOptions != 0)
                return "v22 runtime abilityHeal 不是唯一一行 {ab0,lg1,min1,max1,vo0}（truth lg1 固定治1）";
            if (card.AbilityDamageAt(1, 0) != null || card.AbilityDamageAt(0, 2) != null) return "v22 runtime abilityDamage 多出 truth 之外的行";
            if (card.AbilityHealAt(1, 0) != null || card.AbilityHealAt(0, 2) != null) return "v22 runtime abilityHeal 多出 truth 之外的行";
            if (card.AbilityManaBuffAt(1, 1) != null || card.AbilityManaBuffAt(0, 2) != null) return "v22 runtime abilityMana 多出 truth 之外的行";
            if (card.AbilitySummonAt(1, 0) != null || card.AbilitySummonAt(0, 2) != null) return "v22 runtime abilitySummon 多出 truth 之外的行";
            // ⑦ 闸列/隐藏条件：无 ability acting/level criteria 行、无 unitConditions
            if (!card.AbilityActingCriteriaVersioned || card.AbilityActingCriteriaRowCount != 0 || card.AbilityActingCriteriaAt(0) != null) return "v22 runtime abilityActingCriteria 非空/未知";
            if (!card.AbilityLevelCriteriaVersioned || card.AbilityLevelCriteriaRowCount != 0 || card.AbilityLevelCriteriaAt(0) != null) return "v22 runtime abilityLevelCriteria 非空/未知";
            if (!card.ConditionsVersioned || card.Conditions == null || card.Conditions.Count != 0) return "v22 runtime unitConditions 非空/未知（truth 无条件行）";
            CardDef.ConditionSpec csDrop;
            if (card.TryGetCondition(0, 0, "target", out csDrop) || card.TryGetCondition(0, 1, "target", out csDrop)) return "v22 runtime unitConditions 多出 (ab0,lg0/1,target) 行";
            return null;
        }

        /// <summary>v22 编译：事实快筛 → truth 整卡 canon/卡级事实 → ability 头/两行逐格 → 运行期投影。truth 不符静默 false 零计数零 Drift（v16/v19 口径）；仅运行期投影不符记一次 Drift。</summary>
        static bool TryCompileAtomEc19Plan(CardDef card, string keyword, out AtomEc19Plan plan)
        {
            plan = null;
            var entry = AtomEc19RequestEntry(card, keyword);
            if (entry == null) return false;                                   // 非事实卡/非 ecstasy：静默 false 零编译
            var tc = CardAbilitiesTruth.Find(card.Id);
            if (tc == null) return false;                                      // truth 缺失：静默 false 零计数零 Drift
            if (!AtomEc19WholeTruthMatches(tc, entry)) return false;           // truth 整卡 canon/卡级事实漂移：静默 false
            var abils = tc.abilities;
            if (abils == null || abils.Length != 1) return false;
            var ab = abils[0];
            if (ab == null || ab.logic == null || ab.logic.Length != 2 || ab.logic[0] == null || ab.logic[1] == null) return false;
            if (ab.trigger != AtomEc19Trigger || ab.abilityContext != 40 || ab.triggerValue != 0 || ab.priority != 0 || ab.randomAbilityChoice != 0) return false;
            if (!TruthCriteriaAbsent(ab.actingCardCriteria) || !TruthCriteriaAbsent(ab.targetCriteria) || !TruthCriteriaAbsent(ab.boardCriteria) || !TruthCriteriaAbsent(ab.multiCountCriteria)) return false;
            AtomEc19RowSpec s0, s1;
            if (AtomEc19DecodeBuffSelfTraitTruth(ab.logic[0], out s0) != null || s0 == null) return false;
            if (AtomEc19DecodeHealSelfTruth(ab.logic[1], out s1) != null || s1 == null) return false;
            string rwhy = AtomEc19RuntimeProjectionWhy(card, tc, entry, s0, s1);
            if (rwhy != null) { AtomEc19NoteDrift(card.Id, rwhy); return false; }
            var traitRow = new StructuredTraitBuffRow
            {
                CardId = entry.CardId, Name = entry.Name, Tactic = false, Keyword = AtomEc19KeywordEcstasy,
                TriggerNumber = AtomEc19Trigger, Ca = 40, Pa = 0,
                TraitNumber = AtomEc19TraitNumberExpected, TraitValue = AtomEc19TraitValueExpected, Expiry = TbPerm,
                Ta = 20, FriendlyUnits = 0, EnemyUnits = 0, IncludeHero = 0, IncludeMinions = 0, IncludeSelf = 0, KeywordFilter = 0, TraitsFilter = 0, ExcludeTrait = 0, MaxTargets = 0, TargetSelectMethod = 0,
            };
            plan = new AtomEc19Plan
            {
                CardId = entry.CardId, Name = card.Name ?? tc.name ?? entry.Name, Keyword = AtomEc19KeywordEcstasy, Lane = AtomLaneEc19, Owner = AtomEc19Owner,
                TriggerNumber = AtomEc19Trigger, AbilityIndex = 0, AbilityContext = 40, Fact = entry, Row0 = s0, Row1 = s1, TraitRow = traitRow,
            };
            return true;
        }

        // ── 执行（唯一原语：step0 TbApplyTrait；step1 RuleCore.HealUnit；目标恒载体自己 ta20 self；0 RNG/0 新存储）──────────
        /// <summary>v22 关键词执行体（关键词入口最前独立分支；非本 lane 立即 false 零计数零状态）。返回 true=已认领；fired = TraitApplied(0/1) + 实际回血>0 的行数(0/1)。</summary>
        static bool TryExecuteStructuredAtomEc19Keyword(BattleContext ctx, UnitState carrier, string keyword, UnitState chosen, out int fired)
        {
            fired = 0;
            if (ctx == null || carrier == null || carrier.Card == null) return false;
            if (AtomEc19RequestEntry(carrier.Card, keyword) == null) return false;   // 非 EC19/非 ecstasy：静默 false 零计数零编译
            AtomEc19Plan plan;
            if (!TryCompileAtomEc19Plan(carrier.Card, keyword, out plan) || plan == null || plan.Lane != AtomLaneEc19) return false;   // 漂移：编译已记一次 Drift，整卡零计数零状态零 RNG
            int owner = -1;
            if (carrier.OwnerSeat >= 0) owner = carrier.OwnerSeat; else FindUnit(ctx, carrier, out owner, out _);
            if (owner < 0 || owner > 1) return false;
            _atomEc19Runs++;
            string sourceName = string.IsNullOrEmpty(carrier.Name) ? plan.CardId : carrier.Name;
            string byRoot = "原子引擎[" + AtomEc19Name + "]·" + plan.CardId + "·" + plan.Keyword;
            int totalHits = 0;

            // ---- step0 → truth lg0：ca40 buffSelf addTrait trait220 bloodthirst（永久、可叠层）→ TbApplyTrait ----
            _atomEc19Steps++;
            string by0 = byRoot + "·step0";
            int layerBefore = carrier.KwValue(KeywordTable.BloodThirst);
            int traitsBefore = carrier.TraitEffects != null ? carrier.TraitEffects.Count : -1;
            int tmpBefore = carrier.TempBuffs != null ? carrier.TempBuffs.Count : -1;
            bool okTrait = TbApplyTrait(ctx, carrier, plan.TraitRow, owner, sourceName, by0);
            if (okTrait) { _atomEc19TraitApplied++; totalHits++; }
            int layerAfter = carrier.KwValue(KeywordTable.BloodThirst);
            ctx.Log(by0 + "：trigger " + plan.TriggerNumber + " → ca40 buffSelf（" + plan.Lane + " · ta20 self · truth 解码；只读 buffEffect 对载体自身 AddEffect）addTrait trait=" + plan.Row0.TraitNumber + "（" + (TbTraitKeyOfNumber(plan.Row0.TraitNumber) ?? "?") + "）tv=" + plan.Row0.TraitValue + " → 内部层数 +" + (plan.Row0.TraitValue > 0 ? plan.Row0.TraitValue : 1) + " · 到期=永久（truth 五个 until* 全 0，不登记 TempBuff）⇒ 唯一原语 TbApplyTrait " + (okTrait ? "返回真：已施加到载体自身 " : "返回假（未施加：已死/残骸/拒收等）：") + (carrier.Name ?? "?") + "（嗜血层数 " + layerBefore + "→" + layerAfter + "；TraitEffects " + traitsBefore + "→" + (carrier.TraitEffects != null ? carrier.TraitEffects.Count : -1) + "；TempBuffs " + tmpBefore + "→" + (carrier.TempBuffs != null ? carrier.TempBuffs.Count : -1) + "；ActionQuota 现 " + ActionQuota(carrier) + "）；计数[" + AtomEc19CountersText() + "]");

            // ---- step1 → truth lg1：ca20 doHeal 固定 1 → RuleCore.HealUnit；同行休眠 buff{bt3,trait220} 只入闸/投影，⛔ 不二次施放 ----
            _atomEc19Steps++;
            string by1 = byRoot + "·step1";
            int h0 = carrier.Health, mh0 = carrier.MaxHealth;
            _atomEc19HealCalls++;
            int actual = HealUnit(ctx, carrier, plan.Row1.HealAmount, false);
            int healHits = 0;
            if (actual > 0) { _atomEc19HealActual += actual; healHits = 1; totalHits++; }
            ctx.Log(by1 + "：trigger " + plan.TriggerNumber + " → ca20 doHeal 固定 " + plan.Row1.HealAmount + "（" + plan.Lane + " · ta20 self · truth 解码；同行残留 buff{buffType=" + plan.Row1.DormantBuffType + ",trait=" + plan.Row1.DormantTrait + "} 是 ca20 不读的休眠残键：只入闸/投影、⛔不二次施加）⇒ 唯一口 RuleCore.HealUnit 声明 " + plan.Row1.HealAmount + " 实际回血 " + actual + "（Health " + h0 + "/" + mh0 + "→" + carrier.Health + "/" + carrier.MaxHealth + "）；计数[" + AtomEc19CountersText() + "]");

            fired = totalHits;
            if (totalHits == 0) _atomEc19Declined++;
            ctx.Log(byRoot + "：v22 EC19 整卡结算完成 2 步（fired=" + fired + " traitHits=" + (okTrait ? 1 : 0) + " healHits=" + healHits + " healDeclared=" + plan.Row1.HealAmount + " healActual=" + actual + " " + AtomEc19CountersText() + "）；计数[" + AtomEc19CountersText() + "]");
            return true;
        }

        // ── 只读 ForTest（仅供断言/诊断；⛔ 生产侧别调）──────────────────────────────────────────────
        /// <summary>v22 只读审计快照（仅供断言/诊断，不参与执行）。</summary>
        public sealed class AtomEc19Snapshot
        {
            public string Owner, CardId, Name, Lane, Atom, Keyword;
            public string[] AbilityCanons;
            public string[][] LogicCanons;
            public string[] StepKinds;
            public int[] StepCa, StepTa, StepTraitNumber, StepTraitValue, StepExpiry, StepHealAmount;
            public int TriggerNumber, AbilityIndex, AbilityContext, CardType, LogicCount;
            public int TraitKeyNumber, TraitKeyInternalValue;
            public string TraitKey, HealTargetShape;
            public int HealMin, HealMax, HealValueOptions, HealRows;
            public int DormantBuffType, DormantTrait, DormantTraitValue;
            public int CardCost, CardMelee, CardRange, CardHealth, CardArmour, CardEcstasyX;
        }

        static AtomEc19Snapshot AtomEc19SnapshotOf(AtomEc19Plan p)
        {
            var e = p.Fact; var s0 = p.Row0; var s1 = p.Row1;
            return new AtomEc19Snapshot
            {
                Owner = p.Owner, CardId = p.CardId, Name = p.Name, Lane = p.Lane, Atom = AtomEc19Name, Keyword = p.Keyword,
                AbilityCanons = e.AbilityCanons, LogicCanons = e.LogicCanons,
                StepKinds = new[] { s0.Kind, s1.Kind }, StepCa = new[] { s0.Ca, s1.Ca }, StepTa = new[] { s0.Ta, s1.Ta },
                StepTraitNumber = new[] { s0.TraitNumber, s1.TraitNumber }, StepTraitValue = new[] { s0.TraitValue, s1.TraitValue },
                StepExpiry = new[] { s0.Expiry, s1.Expiry }, StepHealAmount = new[] { s0.HealAmount, s1.HealAmount },
                TriggerNumber = p.TriggerNumber, AbilityIndex = p.AbilityIndex, AbilityContext = p.AbilityContext, CardType = e.CardType, LogicCount = 2,
                TraitKeyNumber = s0.TraitNumber, TraitKey = TbTraitKeyOfNumber(s0.TraitNumber), TraitKeyInternalValue = s0.TraitValue > 0 ? s0.TraitValue : 1,
                HealTargetShape = "ta20_self", HealMin = s1.HealMin, HealMax = s1.HealMax, HealValueOptions = s1.HealValueOptions, HealRows = 1,
                DormantBuffType = s1.DormantBuffType, DormantTrait = s1.DormantTrait, DormantTraitValue = s1.DormantTraitValue,
                CardCost = e.Cost, CardMelee = e.Melee, CardRange = e.Range, CardHealth = e.Health, CardArmour = e.Armour, CardEcstasyX = e.EcstasyX,
            };
        }

        /// <summary>v22 只读自检门：是否命中 keyword_unit_ec19_noise_marine lane（事实卡 EC19 × ecstasy + truth canon + 两行解码 + 运行期投影全符）。</summary>
        public static bool StructuredAtomOwnsEc19ForTest(CardDef card)
        {
            AtomEc19Plan plan;
            return TryCompileAtomEc19Plan(card, AtomEc19KeywordEcstasy, out plan) && plan != null && plan.Lane == AtomLaneEc19;
        }

        /// <summary>v22 只读自检门（带请求关键词）：仅事实卡 EC19 × 规范化 ecstasy 命中；其它关键词/非事实卡静默 false 不计 Drift。</summary>
        public static bool StructuredAtomEc19OwnsKeywordForTest(CardDef card, string keyword)
        {
            if (AtomEc19RequestEntry(card, keyword) == null) return false;
            AtomEc19Plan plan;
            return TryCompileAtomEc19Plan(card, keyword, out plan) && plan != null && plan.Lane == AtomLaneEc19;
        }

        /// <summary>v22 只读审计快照：仅当卡命中 keyword_unit_ec19_noise_marine lane 返回 1 条，否则空数组（⛔ 不含旧 v1–v20 lane）。</summary>
        public static AtomEc19Snapshot[] StructuredAtomEc19SnapshotForTest(CardDef card)
        {
            AtomEc19Plan p;
            if (!TryCompileAtomEc19Plan(card, AtomEc19KeywordEcstasy, out p) || p == null || p.Lane != AtomLaneEc19) return new AtomEc19Snapshot[0];
            return new[] { AtomEc19SnapshotOf(p) };
        }
    }
}
