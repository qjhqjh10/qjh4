// StructuredAbility_AtomComposer_TacticCostChange.cs — 会话514 · 线 costchange · 普通战术正文 trigger0「改费（buffEffect.buffType=2 changeCost）」原子族（B561）
//
// ── 范围（只认 truth 形状，⛔ 无卡号白名单/逐卡事实表；新文件自带 handler + 非单位目标适配器 + 入口帧，不改旧 owner/旧断言/truth/Resources）──
//   只接「旧 owner 未认领」的普通战术（truth cardType=20，runtime tactic/defence）唯一 ability trigger0 的正文里
//   `chosenAbility==30 (buffOthers)` 且 `logic.buff.buffType==2 (changeCost)` 的活性行；该行原版只读 buffEffect：
//     `AbilityLogic__PlayAbility.c:1176-1250`（实读）：`if (1 < iVar8 - 0x1eU) return;`（仅 0x1e=30 / 0x1f=31 进）→
//       逐目标 `CardEffect.GetNewInstanceOfThisEffect(this+0x50)` → `AdjustCardEffect(this,&eff,target,local_178,bm,0)`
//       → `eff.extrinsic=whileInPlay…; eff.enchantingCard=…; eff.enchantmentCardId=…` → `BattleManager__AddEffect(target, eff, …)`
//       （doNotStack 位只在 `AlreadyContainsEffect` 去重时用到；本封闭形 doNotStack=0 ⇒ 逐目标各一条）。
//       ⇒ ca30 不读同行 damage/heal/handBuff/manaBuff/summon（只入闸）；逻辑级 playersAffected 不参与选目标（GetTargets 用 criteria 的 friendly/enemy 旗）。
//     `AbilityLogic__AdjustCardEffect.c:19-55` → `NewBuffStat(valueOptions=+0x6c, change=+0x68, …, multiplier=local_178, random=+0x70)`：
//       valueOptions==0 固定 ⇒ `change × local_178`（既有实读口径：StructuredAbility_CostBuff.cs 头注【折算】；fm>0 才乘进 local_178）。
//       本帧封闭形只收 furtherMultiplier==0（local_178 基准 1；fm>0 会乘 raw×fm 且上游内置 preamble 对 bt2 的 fm≠0 先行拒认）且 costValueOptions==0 / randomValueChange==0 ⇒ 落点增量 = truth costChange（负=减费，正=加费）。
//     `CardScript__AddEffect.c:330-457` case2（与 1/10 同组）：效果记录挂到**被选中的那张牌自己的 activeEffects(+0x108)** 上（累加 +0x68）；
//     `EntityScript__get_CurrentCost.c:30-92`：`clamp0(印价 + Σ activeEffects[buffType==2].costChange)`（无 setCost 时）——
//       正负号、夹 0 全在本引擎唯一读点 `RuleCore.CostOf`（既有口径）。
//     生命周期（既有实读口径，见 StructuredAbility_CostBuff.cs 头注【生命周期】）：离手销毁 → `RemoveCostEffects` 摘该份按份修正；
//       出牌/回手重置 → 清按份修正；`untilEndOfTurn` → 回合末清。本引擎对应物 = 既有 `ctx.CostMods` 里**钉在这一份实例**上的
//       `CostMod{Key="*", HandInstanceId=inst.Id, Tag=StructuredCostBuffTag}`：出牌/重置/销毁由既有 `StructuredCostBuffClearPinnedForInstance` /
//       `RemoveCostEffects` 清、到期由 `ExpireCostMods` + `CostOf` 的 `ExpireTurn` 判 —— ⛔ 本文件不建第二套费用账/到期器。
//
// ── 本族唯一新原语（RunTacticCostChangePin，仅本文件调用；⛔ 不复制费用表、不改 CostOf）─────────────────────────────────────
//   `CostChangePinCard(ctx, handOwner, inst, delta, untilEndOfTurn, by, source)`：向既有 `ctx.CostMods` 追加一条钉该实例的按份记录。
//   这是既有 `StcRegisterPinned`（B03 旧 owner 的 ca30 ta50 落法）同形的**通用实例版**：原版 ca30 AddEffect 的靶就是任意一张牌实体
//   （场上下来的回手牌 / 手牌 / 牌库里的牌都是同一个 CardInstance）；旧原语 `ApplyAbilityBuffToHandCard` 只覆盖 ca50 手牌那一路。
//   Tag 复用既有 `StructuredCostBuffTag` ⇒ 既有出牌/重置清点自动覆盖本族（旧 owner 仅按 HandInstanceId 清自己的实例，互不相干）。
//   0 RNG；不写 CardDef；不改白板费用；不碰 HandEffectRecords（ca30 不是 PlayerHand.AddHandEffect：⛔ 不登记后进手牌记录）。
//
// ── 入口帧 trigger0_tactic_costchange_bulk（Order=-20；先于内置 trigger0_tactic=0 / TacticSelfBuff=-10 / TacticUtility=100）──
//   为什么负序：本帧只解码含 `TacticCostChange.*` 新 kind 的整卡；这些行在本模块出现前没有任何 handler 能认（内置 AddStats/AddTrait 对 bt2 返回 NotMine），
//   所以不会抢任何旧卡的既有 owner（旧卡让路逐一声明于 CostChangeLegacyOwnerWhy + 帧内 anyOwn 硬条件）。置首是为了让「既有帧能解的行 + 本族新行」混排的卡
//   统一由本帧自己的计数/令牌/日志记账（否则会被内置帧先拿去、本族计数看不到）。
//   整卡闸（纯 truth）：cardType==20；hasActive/hasAlternative==0；keyword==0；targeted∈{0,1}；cardTraits 全为惰性 ephemeral（name=="ephemeral" ∧ _trait==5 ∧ _traitValue==0）
//     或空；abilities 恰 1 条 trigger0，头全零；ability 级 acting/target/board/multiCount 闸同内置/TacticUtility。
//     卡级 maxTargets 不参与闸（卡面选靶/AI 元数据；运行期只核 Targeted；行内 maxTargets 由本族解码器要求为 0）。
//   行解码复用内核 AtomComposerDecodeRowList：非本族行交既有适配器/handler（如 ca140 LineA.Recall、ca0 LineA.DrawExpanded、ca100 LineA.CreateFixed）；
//     任一行无人认领/拒认 ⇒ 整卡 false 零计数零状态零 RNG。
//   运行期投影复用 TacticUtilityBulkTrigger0Frame.TacticUtilityRuntimeProjectionCore（逐格核 TriggerAbilityIndices / 36 格 criteria / damage / heal / mana /
//     summon / abilityBuffs 旁表 / 条件行）；不符 ⇒ 本帧独立 DriftRejects+1（去重）+ 内核 NoteDrift + 整卡 false。
//   接线（共享文件最小追加）：AtomComposer.AtomComposerEnsureKernel 在 LineC 之后 +1 行 RegisterRowComposerTacticCostChange()；
//     ResetStructuredAtomRowComposerForTest 尾 +1 行 ResetTacticCostChangeCounters()。
// =====================================================================================================================
using System;
using System.Collections.Generic;
using System.Text;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        internal const string TacticCostChangeFrameKey = "trigger0_tactic_costchange_bulk";
        internal const string TacticCostChangeKindBuffEffectCost = "TacticCostChange.BuffEffectCost";
        internal const string TacticCostChangeShapeZones = "costchange_card_zones";
        internal const string TacticCostChangeLogRoot = "原子引擎[TacticCostChange]";
        internal const int TacticCostChangeModeZones = 0;
        internal const int TacticCostChangeModeChosenAfterRecall = 1;

        // ── 私有载荷 ───────────────────────────────────────────────────────────────────────────────────────
        sealed class TacticCostChangeBuffPayload : AtomRowPayload
        {
            internal int Delta;                 // truth buff.costChange（负=减费 / 正=加费；fm==0 基准倍率 1）
            internal int UntilEndOfTurn;        // 0 永久 / 1 本回合末（ExpireTurn=ctx.Turn）
            internal int Mode;                  // 0 = 牌区域(手牌/牌库)；1 = ta30_chosen 且同行前序有 ca140/150 回手
            internal int Ta, DormantPa, DormantFm, DormantTrait, DormantTraitValue, DormantHeal, DormantDamage, DormantHandBuff, DormantManaBuff;
        }

        // ── 独立计数（只经本文件读写；不触碰内置九计数/旧 _atomKit/v21/v22/TacticUtility 计数）─────────────────────
        static int _tacticCostChangeRuns, _tacticCostChangeSteps, _tacticCostChangeHits, _tacticCostChangeDeclined, _tacticCostChangeDriftRejects, _tacticCostChangeCardsPinned, _tacticCostChangeCastSeq;
        static readonly HashSet<string> _tacticCostChangeDriftNoted = new HashSet<string>(StringComparer.Ordinal);

        public static int StructuredTacticCostChangeRunsForTest { get { return _tacticCostChangeRuns; } }
        public static int StructuredTacticCostChangeStepsForTest { get { return _tacticCostChangeSteps; } }
        public static int StructuredTacticCostChangeHitsForTest { get { return _tacticCostChangeHits; } }
        public static int StructuredTacticCostChangeDeclinedForTest { get { return _tacticCostChangeDeclined; } }
        public static int StructuredTacticCostChangeDriftRejectsForTest { get { return _tacticCostChangeDriftRejects; } }
        public static int StructuredTacticCostChangeCardsPinnedForTest { get { return _tacticCostChangeCardsPinned; } }
        public static void ResetStructuredTacticCostChangeForTest() { ResetTacticCostChangeCounters(); }
        internal static void ResetTacticCostChangeCounters()
        {
            _tacticCostChangeRuns = 0; _tacticCostChangeSteps = 0; _tacticCostChangeHits = 0; _tacticCostChangeDeclined = 0; _tacticCostChangeDriftRejects = 0;
            _tacticCostChangeCardsPinned = 0; _tacticCostChangeCastSeq = 0;
            _tacticCostChangeDriftNoted.Clear();
            ResetTacticCostChange2Counters();   // 会话516 costchange2：第二波独立计数/运行期上一跳表随本族 Reset 一并归零
        }
        static string TacticCostChangeCountersText()
        {
            return "runs=" + _tacticCostChangeRuns + " steps=" + _tacticCostChangeSteps + " hits=" + _tacticCostChangeHits + " declined=" + _tacticCostChangeDeclined
                + " drift=" + _tacticCostChangeDriftRejects + " cardsPinned=" + _tacticCostChangeCardsPinned;
        }
        static void TacticCostChangeNoteDrift(string cardId, string why)
        {
            string key = (cardId ?? "?") + "|" + (why ?? "?");
            if (!_tacticCostChangeDriftNoted.Add(key)) return;
            _tacticCostChangeDriftRejects++;
            UnityEngine.Debug.LogWarning("[B561COSTCHG] " + TacticCostChangeFrameKey + "「" + (cardId ?? "?") + "」运行期投影漂移（" + why + "）⇒ 整卡回落旧路（⛔ 不半执行、不计 runs/steps/hits）。");
        }

        /// <summary>内核接线（仅由 AtomComposerEnsureKernel 在 LineC/TacticUtility 之后调用一次）：只追加注册本线适配器/handler/帧。</summary>
        internal static void RegisterRowComposerTacticCostChange()
        {
            AtomComposerRegisterTargetAdapter(TacticCostChangeZoneAdapter.Instance);
            AtomComposerRegisterHandler(TacticCostChangeBuffHandler.Instance);
            AtomComposerRegisterEntryFrame(TacticCostChangeTrigger0Frame.Instance);
        }

        /// <summary>旧 owner 让路（只调用旧 owner 自己的既有只读归属谓词；⛔ 不复制它们的表、不按卡号）：任一为真 ⇒ 本帧 NotMine 零计数零 Drift。</summary>
        internal static string CostChangeLegacyOwnerWhy(CardDef card)
        {
            if (card == null) return null;
            if (AtomCostReduceIsFactCard(card)) return "旧 v18 事实表 atom_cost_change_reduce(GOF37/TL41)";
            if (AtomHealBuffIsFactCard(card)) return "旧 v21 事实表";
            if (StructuredCostBuffOwnsTacticCard(card)) return "旧 owner structured_costbuff_wave1(UM74/…)";
            if (StructuredManaHandBuffOwnsTacticCard(card)) return "旧 owner structured_manahandbuff_wave1(AM40/GSC54/SAU60/TL54/UM53)";
            if (StructuredGsc45OwnsTactic(card)) return "旧 owner structured_gsc45";
            if (StructuredDamageHealOwnsTacticCard(card)) return "旧 owner structured_damageheal";
            if (StructuredDamageHealWave3OwnsTacticCard(card)) return "旧 owner structured_damageheal_wave3";
            if (StructuredControlOwnsTacticCard(card)) return "旧 owner structured_control_wave1";
            if (StructuredTraitBuffOwnsTacticCard(card)) return "旧 owner structured_traitbuff_wave1";
            if (StructuredTimedStatBuffOwnsTacticCard(card)) return "旧 owner structured_timedstatbuff_wave1";
            if (StructuredStatCostBuffOwnsTacticCard(card)) return "旧 owner structured_statcostbuff_wave1";
            if (StructuredDrawDeckOwnsTacticCard(card)) return "旧 owner structured_drawdeck";
            if (StructuredSpecialBuffOwnsTacticCard(card)) return "旧 owner structured_specialbuff(W5)";
            return null;
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  非单位目标适配器 · costchange_card_zones（ca30 buffOthers 的 ta50/ta51/ta65 牌区域目标；不调 ResolveUnitTargets）
        //    · 原版 GetTargets.c:893-971：ta50 GetCardsInHandList；ta51 手牌表 + GetCardsDeck 追加；ta65 仅 GetCardsDeck；
        //      随后统一过 CardPoolCandidatePasses 等价筛选。收件人是牌实例而不是 UnitState ⇒ Subject=Player，Resolve 直接 Ok 空表。
        //    · 排在全部既有适配器之后：ca30 ta50/51/65 此前无任何适配器认领；ca50 由 TacticUtility 适配器先管，本适配器不碰。
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        internal sealed class TacticCostChangeZoneAdapter : AtomRowTargetAdapter
        {
            internal static readonly TacticCostChangeZoneAdapter Instance = new TacticCostChangeZoneAdapter();
            TacticCostChangeZoneAdapter() { }
            internal override string Shape { get { return TacticCostChangeShapeZones; } }
            internal override AtomRowTargetSubject Subject { get { return AtomRowTargetSubject.Player; } }

            internal override bool TryClassify(CardAbilitiesTruth.CardDto tc, int abilityIndex, int logicIndex, CardAbilitiesTruth.LogicDto lg, out AtomRowTargetSpec spec, out string why)
            {
                spec = null; why = null;
                if (lg == null || lg.chosenAbility != 30) return false;
                var c = lg.targetCriteria;
                if (c == null) return false;
                if (c.targetsAffected != 50 && c.targetsAffected != 51 && c.targetsAffected != 65) return false;
                spec = new AtomRowTargetSpec { Shape = TacticCostChangeShapeZones, Ta = c.targetsAffected, Subject = AtomRowTargetSubject.Player, Criteria = c };
                return true;
            }

            internal override AtomRowTargetResolution Resolve(AtomRowTargetResolveContext rc)
            {
                return new AtomRowTargetResolution { Status = TargetStatus.Ok, Targets = new List<UnitState>() };
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  封闭解码：ca30 buffEffect bt2（固定 costChange；furtherMultiplier==0 基准倍率1；时限 永久/EOT；牌区域 criteria 封闭形）
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        /// <summary>truth targetCriteria 封闭形（ca30 ta50/51/65 己方牌区域）：只收「己方 + 含部队 + 可含战术 + keywordFilter∈{0,5,10,30} + 可带白名单」；无随机裁剪/无选择集/无动态项。返回 null=吻合。</summary>
        internal static string TacticCostChangeZoneCriteriaWhy(CardAbilitiesTruth.CriteriaDto c, int ta)
        {
            if (c == null) return "targetCriteria 缺席";
            if (ta != 50 && ta != 51 && ta != 65) return "targetsAffected=" + ta + " 不在 {50 inHand,51 inHandAndDeck,65 inDeck}";
            if (c.friendlyUnits != 1 || c.enemyUnits != 0) return "只收己方牌区域（friendlyUnits=1 enemyUnits=0；实际 " + c.friendlyUnits + "/" + c.enemyUnits + "）";
            if (c.includeMinions != 1) return "includeMinions=" + c.includeMinions + "≠1（只收含部队卡的筛选）";
            if (c.includeSpells != 0 && c.includeSpells != 1) return "includeSpells=" + c.includeSpells + "∉{0,1}";
            if (c.keywordFilter != 0 && c.keywordFilter != 5 && c.keywordFilter != 10 && c.keywordFilter != 30) return "keywordFilter=" + c.keywordFilter + " 未建模（只收 0 无 / 5 Infantry / 10 Vehicle / 30 Drone）";
            if (c.includeHero != 0 || c.includeWhispers != 0 || c.includeWeapons != 0 || c.includeRemnants != 0 || c.includeHeroParts != 0 || c.includeSelf != 0) return "夹带其它卡种/自身旗标（hero/whispers/weapons/remnants/heroParts/self）";
            if (c.excludeNotSelf != 0 || c.excludeSimilarCards != 0 || c.excludeTargetted != 0 || c.excludeFriendlyHero != 0 || c.excludeEnemyHero != 0 || c.excludeRace != 0 || c.excludeTrait != 0 || c.excludeCondition != 0) return "夹带排除旗标（exclude*）";
            if (c.chosenArmy != 0 || c.armyFilter != 0 || c.traitsFilter != 0 || c.conditionsFilter != 0) return "夹带阵营/特性/条件筛选";
            if (c.maxTargets != 0 || c.targetSelectMethod != 0) return "夹带 maxTargets/targetSelectMethod 裁剪（ta" + ta + " 只收全量施加、无随机）";
            if (c.selectFromChooseResolution != 0) return "selectFromChooseResolution≠0（交互选择窗 D1 不归本帧）";
            if (c.spellType != 0) return "spellType=" + c.spellType + "≠0";
            if (c.attackFilter != 0 || c.attackFilterOption != 0 || c.currentHealthFilter != 0 || c.currentHealthFilterOption != 0 || c.manaCostFilter != 0 || c.manaCostFilterOption != 0 || c.rarityFilter != 0 || c.rarityFilterOption != 0) return "夹带数值/稀有度筛选";
            if (c.playerTurn != 0 || c.countOptions != 0 || c.triggerIf != 0 || c.referenceValue != 0) return "夹带棋盘标量";
            if (c.countCriteria != null && !TruthCriteriaAbsent(c.countCriteria.ToCriteriaDto())) return "夹带 countCriteria";
            if (c.excludeEnchantments != null && c.excludeEnchantments.Length > 0) return "夹带 excludeEnchantments";
            // filterSpecificCards：原版 FilterMethods 白名单；MatchRawCard 统一判。非空时 id 必非空。
            if (c.filterSpecificCards != null)
            {
                for (int i = 0; i < c.filterSpecificCards.Length; i++) if (string.IsNullOrEmpty(c.filterSpecificCards[i])) return "filterSpecificCards[" + i + "] 为空";
            }
            return null;
        }

        /// <summary>ca30 bt2 固定 costChange 解码（fm==0 基准倍率1；⛔ 不读不施加同块其它载荷）。返回 null=吻合并填 p。</summary>
        static string TacticCostChangeDecodeBuff(CardAbilitiesTruth.LogicDto lg, CardAbilitiesTruth.BuffDto b, TacticCostChangeBuffPayload p)
        {
            if (b == null) return "buff 缺席";
            if (b.buffType != 2) return "buffType=" + b.buffType + "≠2(changeCost)";
            if (b.costChange == 0) return "costChange=0（无改费）";
            if (b.costValueOptions != 0) return "costValueOptions=" + b.costValueOptions + "≠0（动态取值不归本形，只收固定值）";
            if (b.randomValueChange != 0) return "randomValueChange=" + b.randomValueChange + "≠0";
            int fm = lg != null ? lg.furtherMultiplier : 0;
            if (fm != 0) return "furtherMultiplier=" + fm + "≠0（本封闭形只收缺席/0；fm>0 经 AdjustCardEffect→NewBuffStat 会乘 raw×fm，且内置 preamble 对 bt2 的 fm≠0 先行拒认）";
            if (b.untilPlayerTurnStart != 0 || b.untilEnemyTurnStart != 0 || b.untilFollowingPlayerTurnStart != 0 || b.untilNextAttack != 0) return "夹带其它 until* 时限旗标（只收永久 / untilEndOfTurn）";
            if (b.untilEndOfTurn != 0 && b.untilEndOfTurn != 1) return "untilEndOfTurn=" + b.untilEndOfTurn + "∉{0,1}";
            if (b.meleeAttackChange != 0 || b.meleeAttackValueOptions != 0 || b.rangeAttackChange != 0 || b.rangeAttackValueOptions != 0 || b.armourChange != 0 || b.armourValueOptions != 0 || b.healthChange != 0 || b.healthValueOptions != 0) return "bt2 夹带属性增量/属性动态取值（AddEffect case1/2/10 会一并施加，本形不收）";
            if (b.permanentBuff != 0) return "permanentBuff=" + b.permanentBuff + "≠0";
            if (b.doNotStack != 0) return "doNotStack=" + b.doNotStack + "≠0（本形只收不合并位=0）";
            if (b.markOfChaosType != 0 || b.daemonHostType != 0 || b.mutationType != 0) return "夹带 markOfChaos/daemonHost/mutation 旗标";
            if (b.extrinsic != 0 || b.extrinsicVariable != 0) return "extrinsic/extrinsicVariable≠0（系于来源的光环形不归本帧）";
            if (b.triggerEnchantAnim != 0) return "triggerEnchantAnim≠0";
            if (b.newRace != 0) return "newRace=" + b.newRace + "≠0";
            if (b.trait != 0 || b.traitValue != 0) return "bt2 夹带 trait/traitValue（实际 " + b.trait + "/" + b.traitValue + "；本形只收 0/0，不改种族/特性）";
            if (!string.IsNullOrEmpty(b.effectName) || !string.IsNullOrEmpty(b.effectText)) return "夹带 effectName/effectText（活动改费行只收无文本键）";
            if (b.enchantment != null && (b.enchantment.m_FileID != 0 || b.enchantment.m_PathID != 0)) return "夹带附魔模板引用";
            if (p == null) return "内部载荷为空";
            p.Delta = b.costChange; p.UntilEndOfTurn = b.untilEndOfTurn; p.DormantFm = fm; p.DormantTrait = b.trait; p.DormantTraitValue = b.traitValue;
            return null;
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  行原子 · TacticCostChange.BuffEffectCost（ca30 buffEffect bt2 → 既有 ctx.CostMods 按份钉费）
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        internal sealed class TacticCostChangeBuffHandler : AtomRowHandler
        {
            internal static readonly TacticCostChangeBuffHandler Instance = new TacticCostChangeBuffHandler();
            TacticCostChangeBuffHandler() { }
            internal override string Kind { get { return TacticCostChangeKindBuffEffectCost; } }
            internal override TargetPayloadRole TargetRole { get { return TargetPayloadRole.Other; } }

            internal override AtomRowDecodeOutcome TryDecodeRow(AtomRowDecodeContext dc, AtomRowComposerRowPlan row, out string why)
            {
                why = null;
                var lg = row != null ? row.Logic : null;
                if (lg == null) return AtomRowDecodeOutcome.NotMine;
                if (lg.chosenAbility != 30) return AtomRowDecodeOutcome.NotMine;
                var b = lg.buff;
                if (b == null || PilotTruthBuffNeutral(b)) return AtomRowDecodeOutcome.NotMine;
                if (b.buffType != 2) return AtomRowDecodeOutcome.NotMine;   // bt1/bt3 归内置/BuffOthers2；其它 buffType 交后续 handler
                // ① 行级修饰（ca30 不读逻辑级 playersAffected；chance/checkIfCaster/multiplier 为真实执行闸 ⇒ 严格）
                if (lg.playersAffected != 0 && lg.playersAffected != 10 && lg.playersAffected != 20) { why = "ca30 changeCost playersAffected=" + lg.playersAffected + "∉{0,10,20}"; return AtomRowDecodeOutcome.Rejected; }
                if (lg.chanceOfHappening != 0) { why = "ca30 changeCost chanceOfHappening=" + lg.chanceOfHappening + "≠0（概率不归本形）"; return AtomRowDecodeOutcome.Rejected; }
                if (lg.checkIfCasterInPlay != 0) { why = "ca30 changeCost checkIfCasterInPlay=" + lg.checkIfCasterInPlay + "≠0"; return AtomRowDecodeOutcome.Rejected; }
                if (!AtomRowComposerCriteriaStrictNeutral(lg.multiplier)) { why = "ca30 changeCost multiplier 非缺席/any（动态倍率不归本形）"; return AtomRowDecodeOutcome.Rejected; }
                int fm = lg.furtherMultiplier;
                if (fm != 0) { why = "ca30 changeCost furtherMultiplier=" + fm + "≠0（本封闭形只收缺席/0）"; return AtomRowDecodeOutcome.Rejected; }
                // ② 同行休眠残块（原版 ca30 支只读 +0x50 buffEffect）：只过封闭闸/诊断，⛔ 不施加
                int dd = 0, dh = 0, dHand = 0, dMana = 0;
                string dw = AtomBuiltinDormantDamageWhy(lg.damage); if (dw != null) { why = "ca30 changeCost 同行休眠 damage 不在封闭残形：" + dw; return AtomRowDecodeOutcome.Rejected; }
                if (!PilotTruthDamageNeutral(lg.damage)) dd = 1;
                string hw = AtomBuiltinDormantHealWhy(lg, out dh); if (hw != null) { why = "ca30 changeCost 同行休眠 heal 不在封闭残形：" + hw; return AtomRowDecodeOutcome.Rejected; }
                string hbw = AtomBuiltinDormantHandBuffWhy(lg.handBuff); if (hbw != null) { why = "ca30 changeCost 同行休眠 handBuff 不在封闭残形：" + hbw; return AtomRowDecodeOutcome.Rejected; }
                if (!AtomRowComposerHandBuffNeutral(lg.handBuff)) dHand = 1;
                string mbw = AtomBuiltinDormantManaBuffWhy(lg.manaBuff); if (mbw != null) { why = "ca30 changeCost 同行休眠 manaBuff 不在封闭残形：" + mbw; return AtomRowDecodeOutcome.Rejected; }
                if (!PilotTruthManaNeutral(lg.manaBuff)) dMana = 1;
                if (!PilotTruthSummonNeutral(lg.summon)) { why = "ca30 changeCost 同行休眠 summon 非中性（ca30 不读；本形不收）"; return AtomRowDecodeOutcome.Rejected; }
                // ③ 载荷 buffEffect bt2
                var payload = new TacticCostChangeBuffPayload { DormantPa = lg.playersAffected, DormantHeal = dh, DormantDamage = dd, DormantHandBuff = dHand, DormantManaBuff = dMana };
                string bw = TacticCostChangeDecodeBuff(lg, b, payload);
                if (bw != null) { why = "ca30 changeCost " + bw; return AtomRowDecodeOutcome.Rejected; }
                // ④ 目标形
                var t = dc != null ? dc.Target : null;
                if (t != null && t.Subject == AtomRowTargetSubject.Unit && string.Equals(t.Shape, AtomRowComposerShapeTa30, StringComparison.Ordinal))
                {
                    // ta30_chosen：只收「同行前序有 ca140/150 回手」之后的那张牌（原版 ca140 recallToOwnerHand/ca150 recallToCasterHand → 同一实体回手 → ca30 AddEffect）
                    string rw = TacticCostChangeEarlierRecallWhy(dc);
                    if (rw != null) { why = "ca30 changeCost ta30_chosen 只收回手后续行（" + rw + "）"; return AtomRowDecodeOutcome.Rejected; }
                    payload.Mode = TacticCostChangeModeChosenAfterRecall; payload.Ta = 30;
                }
                else if (t != null && t.Subject == AtomRowTargetSubject.Player && string.Equals(t.Shape, TacticCostChangeShapeZones, StringComparison.Ordinal))
                {
                    string cw = TacticCostChangeZoneCriteriaWhy(lg.targetCriteria, t.Ta);
                    if (cw != null) { why = "ca30 changeCost " + cw; return AtomRowDecodeOutcome.Rejected; }
                    payload.Mode = TacticCostChangeModeZones; payload.Ta = t.Ta;
                }
                else
                {
                    why = "ca30 changeCost 只收 ta30(after recall)/ta50/ta51/ta65（当前 " + (t != null ? (t.Subject + "/" + t.Shape) : "null") + " ta=" + (t != null ? t.Ta : -1) + "）";
                    return AtomRowDecodeOutcome.Rejected;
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
                var p = ec.Step != null ? ec.Step.Payload as TacticCostChangeBuffPayload : null;
                var ctx = ec.Ctx;
                if (p == null || ctx == null || ec.Card == null) return 0;
                string by = ec.By;
                int hits = 0;
                if (p.Mode == TacticCostChangeModeChosenAfterRecall)
                {
                    var targets = ec.Targets ?? new List<UnitState>();
                    for (int k = 0; k < targets.Count; k++)
                    {
                        var t = targets[k];
                        if (t == null || t.Card == null) continue;
                        var inst = t.Instance;
                        int handOwner = inst != null ? HandOwnerOf(ctx, inst) : -1;
                        if (inst == null || handOwner < 0)
                        {
                            ctx.Log(by + "：「" + (t.Name ?? "?") + "」 ca30 changeCost − 目标未落入手牌（被取消/满手进弃牌等）⇒ 不钉费（原版效果随实体离手重置/不再计费）");
                            continue;
                        }
                        if (CostChangePinCard(ctx, handOwner, inst, p.Delta, p.UntilEndOfTurn != 0, ec.By, ec.Card))
                        {
                            hits++; _tacticCostChangeCardsPinned++;
                            ctx.Log(by + "：「" + (inst.Card != null ? inst.Card.Name : "?") + "」#"+ inst.Id + " ca30 changeCost（ta30_chosen 回手后续 · 唯一落点 ctx.CostMods 按份钉该实例）⇒ 费用 " + p.Delta + (p.UntilEndOfTurn != 0 ? "（untilEndOfTurn）" : "（永久）") + " · 现价 " + CostOf(ctx, handOwner, inst) + " / 印价 " + (inst.Card != null ? inst.Card.Cost : -1));
                        }
                    }
                    ctx.Log(by + "：ca30 changeCost buffEffect bt2 costChange=" + p.Delta + "（回手后续行 · 休眠 playersAffected=" + p.DormantPa + " heal=" + p.DormantHeal + " 只入闸）⇒ 目标 " + targets.Count + " · 钉费 " + hits + "；计数[" + TacticCostChangeCountersText() + "]");
                    return hits;
                }
                // 牌区域（ta50 手牌 / ta51 手牌+牌库 / ta65 牌库）：先全量结算命中表（任一判不了 ⇒ 整行零状态），再逐张钉费
                var matched = new List<CardInstance>();
                string gapWhy;
                if (!TacticCostChangeCollectZoneTargets(ctx, ec.Owner, ec.Card, ec.Step.AbilityIndex, ec.Step.LogicIndex, p.Ta, matched, out gapWhy))
                {
                    ctx.Log(by + "：ca30 changeCost 牌区域目标判不了（" + gapWhy + "）⇒ 本行零状态零命中（⛔ 不半执行）");
                    return 0;
                }
                for (int k = 0; k < matched.Count; k++)
                {
                    var inst = matched[k];
                    // 只从施放方己方手牌/牌库收集（friendlyUnits=1）⇒ 受修方 = ec.Owner（牌库里的牌不在任何 Hand 列表，⛔ 不用 HandOwnerOf 判归属）
                    int handOwner = ec.Owner;
                    if (CostChangePinCard(ctx, handOwner, inst, p.Delta, p.UntilEndOfTurn != 0, ec.By, ec.Card))
                    {
                        hits++; _tacticCostChangeCardsPinned++;
                        ctx.Log(by + "：「" + (inst.Card != null ? inst.Card.Name : "?") + "」#"+ inst.Id + " ca30 changeCost（ta" + p.Ta + " 牌区域 · ctx.CostMods 按份钉该实例）⇒ 费用 " + p.Delta + (p.UntilEndOfTurn != 0 ? "（untilEndOfTurn）" : "（永久）") + " · 现价 " + CostOf(ctx, handOwner, inst) + " / 印价 " + (inst.Card != null ? inst.Card.Cost : -1));
                    }
                }
                ctx.Log(by + "：ca30 changeCost buffEffect bt2 costChange=" + p.Delta + "（ta" + p.Ta + " 牌区域 · 休眠残键只入闸/诊断⛔不施加[playersAffected=" + p.DormantPa + " heal=" + p.DormantHeal + " damage=" + p.DormantDamage + " handBuff=" + p.DormantHandBuff + " manaBuff=" + p.DormantManaBuff + " trait=" + p.DormantTrait + "/" + p.DormantTraitValue + " fm=" + p.DormantFm + "]）⇒ 命中 " + matched.Count + " 张 · 钉费 " + hits + "；计数[" + TacticCostChangeCountersText() + "]");
                return hits;
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  唯一新原语 & 目标枚举（内部；只本文件）
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        /// <summary>ca30 bt2 落一张牌实例：向既有 ctx.CostMods 追加一条钉该实例的按份 changeCost（Tag=既有 StructuredCostBuffTag ⇒ 既有出牌/重置/销毁/到期清点自动覆盖）。
        /// ⛔ 不登记 HandEffectRecords（ca30 不是 PlayerHand.AddHandEffect）；不改 CardDef/白板价。返回 true=已登记。</summary>
        internal static bool CostChangePinCard(BattleContext ctx, int handOwner, CardInstance inst, int delta, bool untilEndOfTurn, string by, CardDef source)
        {
            if (ctx == null || inst == null || inst.Card == null || handOwner < 0 || handOwner > 1) return false;
            ctx.CostMods.Add(new CostMod
            {
                Player = handOwner, HandOf = handOwner, Key = "*", HandInstanceId = inst.Id, Delta = delta,
                ExpireTurn = untilEndOfTurn ? ctx.Turn : -1,
                Tag = StructuredCostBuffTag,
            });
            return true;
        }

        /// <summary>同行前序是否已有回手行（ca140 recallToOwnerHand / ca150 recallToCasterHand）。返回 null=有；否则原因。</summary>
        static string TacticCostChangeEarlierRecallWhy(AtomRowDecodeContext dc)
        {
            var ab = dc != null ? dc.Ability : null;
            if (ab == null || ab.logic == null) return "无 ability.logic";
            for (int i = 0; i < dc.LogicIndex && i < ab.logic.Length; i++)
            {
                var e = ab.logic[i];
                if (e != null && (e.chosenAbility == 140 || e.chosenAbility == 150)) return null;
            }
            return "前面没有 ca140/ca150 回手行（logicalIndex=" + dc.LogicIndex + "）";
        }

        /// <summary>ta50/ta51/ta65 牌区域候选：自身手牌（ta50/51）+ 自身牌库（ta51/65），逐张交唯一判据 CountEval.CardPoolCandidatePasses（内部转 TargetCriteriaEval.MatchesRawCard）。
        /// 任一候选判不了（null/gap）⇒ 返回 false 且不输出半张表（调用方零状态）；运行期 criteria 缺列/未投影 ⇒ false。0 RNG（本形无裁剪）。</summary>
        internal static bool TacticCostChangeCollectZoneTargets(BattleContext ctx, int owner, CardDef card, int ab, int lg, int ta, List<CardInstance> output, out string why)
        {
            why = null;
            if (ctx == null || ctx.Players == null || card == null || output == null) { why = "上下文为空"; return false; }
            if (owner < 0 || owner > 1 || ctx.Players[owner] == null) { why = "座位非法"; return false; }
            var set = card.AbilityTargetCriteriaAt(ab, lg);
            if (set == null) { why = "运行期 abilityTargetCriteria(" + ab + "," + lg + ") 缺列"; return false; }
            if (set.FriendlyUnits != 1 || set.EnemyUnits != 0) { why = "运行期 criteria friendly/enemy=" + set.FriendlyUnits + "/" + set.EnemyUnits + " 非己方牌区域形"; return false; }
            if (set.MaxTargets != 0) { why = "运行期 criteria.maxTargets=" + set.MaxTargets + "≠0（本形不收裁剪）"; return false; }
            var ps = ctx.Players[owner];
            var carrier = ps.Warlord;
            var acc = new List<CardInstance>();
            bool wantHand = ta == 50 || ta == 51;
            bool wantDeck = ta == 51 || ta == 65;
            if (wantHand)
            {
                if (ps.Hand == null) { why = "手牌表为空引用"; return false; }
                for (int i = 0; i < ps.Hand.Count; i++)
                {
                    var inst = ps.Hand[i];
                    if (inst == null || inst.Card == null) continue;
                    string gap; bool? pass = CountEval.CardPoolCandidatePasses(owner, owner, set, inst.Card, carrier, inst, out gap);
                    if (pass == null) { why = "手牌「" + (inst.Card.Name ?? inst.Card.Id) + "」判不了（" + gap + "）"; return false; }
                    if (pass == true) acc.Add(inst);
                }
            }
            if (wantDeck)
            {
                if (ps.Deck == null) { why = "牌库表为空引用"; return false; }
                for (int i = ps.Deck.Count - 1; i >= 0; i--)   // 牌库顶→底（Deck 末尾=顶；原版 GetCardsInDeck 顶→底）
                {
                    var inst = ps.Deck[i];
                    if (inst == null || inst.Card == null) continue;
                    string gap; bool? pass = CountEval.CardPoolCandidatePasses(owner, owner, set, inst.Card, carrier, inst, out gap);
                    if (pass == null) { why = "牌库「" + (inst.Card.Name ?? inst.Card.Id) + "」判不了（" + gap + "）"; return false; }
                    if (pass == true) acc.Add(inst);
                }
            }
            output.AddRange(acc);
            return true;
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  入口帧 · trigger0_tactic_costchange_bulk（Order=-20）
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        internal sealed class TacticCostChangeTrigger0Frame : AtomRowEntryFrame
        {
            internal static readonly TacticCostChangeTrigger0Frame Instance = new TacticCostChangeTrigger0Frame();
            TacticCostChangeTrigger0Frame() { }
            internal override string FrameKey { get { return TacticCostChangeFrameKey; } }
            internal override int Order { get { return -20; } }
            internal override int TriggerKind { get { return 0; } }
            internal override bool RequiresPayment { get { return false; } }
            internal override bool IsEligible(CardDef card, CardAbilitiesTruth.CardDto tc) { return card != null && tc != null && !string.IsNullOrEmpty(card.Id); }

            internal static bool IsInertEphemeral(CardAbilitiesTruth.CardTraitDto t)
            {
                return t != null && string.Equals(t.name ?? "", "ephemeral", StringComparison.Ordinal) && t._trait == 5 && t._traitValue == 0;
            }
            internal static bool IsOurKind(string kind)
            {
                return string.Equals(kind, TacticCostChangeKindBuffEffectCost, StringComparison.Ordinal)
                    || string.Equals(kind, TacticCostChangeKindHandBuffCost, StringComparison.Ordinal)        // 会话516 costchange2：ca50 限次限时手牌改费
                    || string.Equals(kind, TacticCostChangeKindPrevFilteredCost, StringComparison.Ordinal);  // 会话516 costchange2：ca30 bt2 ta150 上一跳筛选
            }

            internal override bool TryDecodeTruth(CardDef card, CardAbilitiesTruth.CardDto tc, out AtomRowComposerPlan plan, out string why)
            {
                plan = null; why = null;
                if (card == null || string.IsNullOrEmpty(card.Id)) { why = "card 为空"; return false; }
                if (tc == null) { why = "truth 为空"; return false; }
                string lw = CostChangeLegacyOwnerWhy(card);
                if (lw != null) { why = "让路旧 owner：" + lw; return false; }
                if (tc.cardType != 20) { why = "cardType=" + tc.cardType + "≠20(Tactic)"; return false; }
                if (tc.hasActiveAbility != 0 || tc.hasAlternativeAbility != 0) { why = "hasActiveAbility/hasAlternativeAbility 非零"; return false; }
                if (tc.keyword != 0) { why = "keyword=" + tc.keyword + "≠0"; return false; }
                if (tc.targeted != 0 && tc.targeted != 1) { why = "targeted=" + tc.targeted + "∉{0,1}"; return false; }
                if (tc.cardTraits != null)
                {
                    for (int i = 0; i < tc.cardTraits.Length; i++)
                    {
                        if (IsInertEphemeral(tc.cardTraits[i])) continue;
                        var tt = tc.cardTraits[i];
                        why = "卡级 cardTraits[" + i + "]=" + (tt == null ? "null" : ((tt.name ?? "null") + "/" + tt._trait + "/" + tt._traitValue)) + " 非惰性 ephemeral 标记（其它静态特性不归本帧）";
                        return false;
                    }
                }
                var abils = tc.abilities;
                if (abils == null || abils.Length != 1 || abils[0] == null) { why = "整卡 abilities 不是恰 1 条"; return false; }
                var ab = abils[0];
                if (ab.trigger != 0 || ab.triggerValue != 0 || ab.priority != 0 || ab.abilityContext != 0 || ab.randomAbilityChoice != 0)
                { why = "ability 头 trigger/triggerValue/priority/abilityContext/randomAbilityChoice 非全零（只收普通打出 trigger0）"; return false; }
                var tcGate = AtomGateStackCriteria.EvaluateAbilityTargetCriteria(ab.targetCriteria);
                if (!AtomRowComposerCriteriaStrictNeutral(ab.actingCardCriteria) || !tcGate.Passed || !AtomRowComposerCriteriaStrictNeutral(ab.boardCriteria) || !AtomRowComposerCriteriaStrictNeutral(ab.multiCountCriteria))
                { why = "ability 级 acting/target/board/multiCount criteria 闸非缺席" + (tcGate.Passed ? "" : "；targetCriteria 闸 I=" + tcGate.Code); return false; }
                var lgs = ab.logic;
                if (lgs == null || lgs.Length < 1) { why = "logic 行数为空"; return false; }
                string cid = tc.id ?? "?";
                string display = string.IsNullOrEmpty(tc.name) ? cid : tc.name;
                List<AtomRowComposerRowPlan> steps;
                // 会话516 costchange2：本帧私有整卡解码 = 内核 AtomComposerDecodeRowList 同一三态口径 + 本帧私有适配器/私有优先路由/C2 封闭休眠放宽（见 TacticCostChange2.cs）
                if (!TacticCostChangeDecodeRowListFull(card, tc, 0, cid, display, out steps, out why) || steps == null) return false;
                if (steps.Count != lgs.Length) { why = "内部 steps 数≠truth 行数"; return false; }
                bool anyOwn = false;
                for (int i = 0; i < steps.Count; i++)
                {
                    var st = steps[i];
                    if (st == null || st.Handler == null) { why = "step" + i + " 未绑定原子 handler"; return false; }
                    if (IsOurKind(st.Kind)) anyOwn = true;
                }
                if (!anyOwn) { why = "整卡无 TacticCostChange.* 行（不抢既有内置/线 A/线 B/线 C/Utility 原子）"; return false; }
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
                string why = TacticCostChangeRuntimeProjectionCore(card, tc, plan);
                if (why != null) TacticCostChangeNoteDrift(plan != null ? plan.CardId : (card != null ? card.Id : "?"), why);
                return why;
            }

            /// <summary>运行期 unitConditions 的只读非规则元数据（本帧口径；同 TacticUtility/LineC 先例）：放行内置的 targetscore 与 role="nontarget"（AI 评分），
            /// 另放行 role="avail"（= 原版 RawCardScript.targetsAvailableCounter(+0x298)，CardDef.cs:2254-2278 实读：唯一消费者 BattleCardUI__ShowAvailableTargets.c:42 = UI 提示可点目标；引擎侧无规则消费点）。</summary>
            static bool IsScoringMetadata(CardDef.ConditionSpec c)
            {
                if (c == null) return false;
                if (AtomRowComposerIsScoringMetadata(c)) return true;
                if (c.Ability != -3) return false;
                return string.Equals(c.Role, "nontarget", StringComparison.Ordinal) || string.Equals(c.Role, "avail", StringComparison.Ordinal);
            }

            /// <summary>运行期投影（只读审计；口径 = TacticUtilityBulkTrigger0Frame.TacticUtilityRuntimeProjectionCore：内置 trigger0_tactic.RuntimeProjectionWhy 的 ①–⑦，
            /// ⑦ 的 AI 评分元数据放行 role="nontarget"；本帧 handler 不接非中性 summon，故无 TacticUtility 的休眠 summon 特例）。
            /// 不符 ⇒ 本帧独立 DriftRejects++（去重）并返回原因 ⇒ 内核 NoteDrift + 整卡 false 零计数零执行。⛔ 只读，不改 CardDef/truth。</summary>
            static string TacticCostChangeRuntimeProjectionCore(CardDef card, CardAbilitiesTruth.CardDto tc, AtomRowComposerPlan plan)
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
                // ③ TriggerAbilityRowsOf(0) = truth 全部 trigger0 行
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
                // ④ 36 格逐行 + damage/heal/mana/summon 逐行（含 truth 之外不得多出行）
                if (!card.AbilityTargetCriteriaVersioned) return "runtime abilityTargetCriteria 未知（旧表）";
                if (!card.HasAbilityDamage || !card.HasAbilityHeal || !card.HasAbilityManaBuff || !card.HasAbilitySummon) return "runtime 载荷列未知（旧表）";
                for (int ai = 0; ai <= tc.abilities.Length; ai++)
                {
                    for (int li = 0; li < 8; li++)
                    {
                        bool truthHas = ai < tc.abilities.Length && tc.abilities[ai] != null && tc.abilities[ai].logic != null && li < tc.abilities[ai].logic.Length && tc.abilities[ai].logic[li] != null;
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
                        var lgD = tc.abilities[ai].logic[li];
                        string cw = TacticCostChangeRuntimeCriteriaWhyExact(cs, lgD.targetCriteria, ai, li);   // 会话516 costchange2：逐格同 AtomCodex145RuntimeCriteriaWhy，另核 filterSpecificCards 运行期镜像（高王 b3dce3 ta50 白名单）
                        if (cw != null) return cw;
                        var rd = card.AbilityDamageAt(ai, li);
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
                        string sw = AtomSingleAddTraitRuntimeSummonWhy(card.AbilitySummonAt(ai, li), lgD.summon, ai, li);
                        if (sw != null) return "v23 " + sw;
                    }
                }
                // ⑤ abilityBuffs：内置 AddStats handler 的整卡钩统一审计 truth 非中性 buff/handBuff 的运行期旁表镜像
                string bw = AtomComposerRunCardProjectionHooks(card, tc, plan);
                if (bw != null) return bw;
                // ⑦ 闸列 / 条件：评分元数据（targetscore / nontarget）只读放行；role=target 条件行与 truth 双向逐行核对；其余一律漂移。
                if (!card.AbilityActingCriteriaVersioned || card.AbilityActingCriteriaRowCount != 0 || card.AbilityActingCriteriaAt(0) != null) return "runtime abilityActingCriteria 非空/未知";
                if (!card.AbilityLevelCriteriaVersioned || card.AbilityLevelCriteriaRowCount != 0 || card.AbilityLevelCriteriaAt(0) != null) return "runtime abilityLevelCriteria 非空/未知";
                if (!card.ConditionsVersioned || card.Conditions == null) return "runtime unitConditions 未知/空引用";
                var targetCondRows = new List<CardDef.ConditionSpec>();
                for (int i = 0; i < card.Conditions.Count; i++)
                {
                    var cnd = card.Conditions[i];
                    if (cnd == null) return "runtime unitConditions[" + i + "] 为空";
                    if (IsScoringMetadata(cnd)) continue;
                    if (string.Equals(cnd.Role, "target", StringComparison.Ordinal)) { targetCondRows.Add(cnd); continue; }
                    return "runtime unitConditions[" + i + "] 非评分元数据行（ability=" + cnd.Ability + " logic=" + cnd.Logic + " role=" + (cnd.Role ?? "null") + " cond=" + cnd.Condition + "）⇒ 疑执行闸漂移";
                }
                string tcw = AtomRowComposerRuntimeTargetConditionsWhy(tc, targetCondRows);
                if (tcw != null) return tcw;
                return null;
            }

            internal override bool PreExecutionGuard(AtomRowExecutionRequest req, AtomRowComposerPlan plan)
            {
                if (req == null || req.Ctx == null || plan == null) return false;
                var chosen = req.Chosen;
                if (chosen != null && chosen.Has(KeywordTable.Synapse))
                {
                    req.Ctx.Log("原子引擎[" + TacticCostChangeFrameKey + "]·" + plan.CardId + "：chosen 带突触（Synapse）⇒ 整卡不认领、让回旧复读路（零计数、零状态）");
                    return false;
                }
                return true;
            }

            internal override bool Dispatch(AtomRowExecutionRequest req, AtomRowComposerPlan plan, List<UnitState>[] resolved, out int fired)
            {
                fired = 0;
                if (req == null || req.Ctx == null || plan == null || plan.Steps == null) return false;
                var ctx = req.Ctx;
                int n = plan.Steps.Count;
                _tacticCostChangeRuns++;
                string sourceName = string.IsNullOrEmpty(req.Card != null ? req.Card.Name : null) ? plan.CardId : req.Card.Name;
                string byRoot = TacticCostChangeLogRoot + "·" + plan.CardId;
                string castToken = "atomcc:" + plan.CardId + "#" + (++_tacticCostChangeCastSeq);
                int totalHits = 0;
                // 会话516 costchange2：上一跳目标表作用域（栈式保存/还原；只在本帧 Dispatch 内可见，不写 ctx.PreviousAbilityTargets）
                var prevScopeSave = TacticCostChange2PrevScopeEnter();
                try
                {
                    for (int i = 0; i < n; i++)
                    {
                        var st = plan.Steps[i];
                        if (st == null || st.Handler == null) return false;
                        var targets = resolved != null && i < resolved.Length && resolved[i] != null ? resolved[i] : new List<UnitState>();
                        _tacticCostChangeSteps++;
                        string by = byRoot + "·step" + i;
                        var ec = new AtomRowExecuteContext
                        {
                            Ctx = ctx, Owner = req.Owner, Card = req.Card, Plan = plan, Step = st, StepIndex = i, Targets = targets, By = by, ByRoot = byRoot,
                            SourceName = sourceName, CastToken = castToken, Frame = plan.Frame, Binding = plan.Binding,
                        };
                        // 上一跳生产者（LineA.DrawExpanded 牌库顶抽）：按原版 GetNextCardsInDeck 口径在执行前快照下一跳表；执行后发布（整表覆盖）
                        List<TacticCostChangePrevEntry> predicted;
                        bool isProducer = TacticCostChange2TryPredictPreviousTargets(ctx, req.Owner, st, out predicted);
                        if (TacticCostChange2IsRelaxedDrawStep(plan, st)) _tcc2RelaxedDrawDecodes++;   // 会话516：C2 私有封闭放宽绑定的 ca0 行（仅执行期计数）
                        int stepHits = st.Handler.ExecuteRow(ec);
                        if (isProducer) TacticCostChange2PrevPublish(predicted);
                        totalHits += stepHits;
                    }
                }
                finally { TacticCostChange2PrevScopeExit(prevScopeSave); }
                fired = totalHits;
                _tacticCostChangeHits += totalHits;
                if (totalHits == 0) _tacticCostChangeDeclined++;
                ctx.Log(byRoot + "·tactic：" + TacticCostChangeFrameKey + " 普通战术 trigger0 改费结算完成 " + n + " 步（按 truth 行序逐行调用既有原子；fired=" + fired + "）；计数[" + TacticCostChangeCountersText() + "]");
                return true;
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  ForTest（仅供断言/诊断；与生产共用同一帧/解码/投影/调度/原语，⛔ 生产侧别调）
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        public sealed class TacticCostChangeSnapshot
        {
            public string CardId, Name, FrameKey;
            public int RowCount, CardType, Targeted, MaxTargets;
            public string[] Kind, TargetShape, RowLogicCanons;
            public int[] Ca, Ta, Delta, Mode, ExpireEot, DormantPa, DormantFm, DormantTrait, DormantHeal, DormantHandBuff, DormantManaBuff, DormantDamage;
            // 会话516 costchange2：TacticCostChange.HandBuffCost 行的只读快照列（其它行保持 0）
            public int[] HandCostChange, HandPlayersAffected, HandLimitedUses, HandNumberOfUses, HandUntilEot, HandLogicPa, HandLogicCriteriaTa, HandDormantBuffType, HandDormantBuffDelta, HandDormantBuffEot;
        }

        static TacticCostChangeSnapshot TacticCostChangeSnapshotOf(AtomRowComposerPlan p)
        {
            var tc = p.Truth; int n = p.Steps.Count;
            var s = new TacticCostChangeSnapshot
            {
                CardId = p.CardId, Name = p.Name, FrameKey = p.FrameKey, RowCount = n, CardType = tc.cardType, Targeted = tc.targeted, MaxTargets = tc.maxTargets,
                Kind = new string[n], TargetShape = new string[n], RowLogicCanons = new string[n], Ca = new int[n], Ta = new int[n], Delta = new int[n], Mode = new int[n], ExpireEot = new int[n],
                DormantPa = new int[n], DormantFm = new int[n], DormantTrait = new int[n], DormantHeal = new int[n], DormantHandBuff = new int[n], DormantManaBuff = new int[n], DormantDamage = new int[n],
                HandCostChange = new int[n], HandPlayersAffected = new int[n], HandLimitedUses = new int[n], HandNumberOfUses = new int[n], HandUntilEot = new int[n], HandLogicPa = new int[n], HandLogicCriteriaTa = new int[n], HandDormantBuffType = new int[n], HandDormantBuffDelta = new int[n], HandDormantBuffEot = new int[n],
            };
            for (int i = 0; i < n; i++)
            {
                var st = p.Steps[i];
                s.Kind[i] = st.Kind; s.TargetShape[i] = st.TargetShape ?? ""; s.RowLogicCanons[i] = GtCanonLogic(st.Logic) ?? ""; s.Ca[i] = st.Ca; s.Ta[i] = st.Target != null ? st.Target.Ta : -1; s.Mode[i] = -1;
                var cp = st.Payload as TacticCostChangeBuffPayload;
                if (cp != null)
                {
                    s.Delta[i] = cp.Delta; s.Mode[i] = cp.Mode; s.ExpireEot[i] = cp.UntilEndOfTurn; s.DormantPa[i] = cp.DormantPa; s.DormantFm[i] = cp.DormantFm; s.DormantTrait[i] = cp.DormantTrait;
                    s.DormantHeal[i] = cp.DormantHeal; s.DormantHandBuff[i] = cp.DormantHandBuff; s.DormantManaBuff[i] = cp.DormantManaBuff; s.DormantDamage[i] = cp.DormantDamage;
                }
                var hp = st.Payload as TacticCostChangeHandBuffPayload;
                if (hp != null)
                {
                    s.HandCostChange[i] = hp.CostChange; s.HandPlayersAffected[i] = hp.HandPlayersAffected; s.HandLimitedUses[i] = hp.LimitedUses; s.HandNumberOfUses[i] = hp.NumberOfUses; s.HandUntilEot[i] = hp.UntilEndOfTurn;
                    s.HandLogicPa[i] = hp.DormantLogicPa; s.HandLogicCriteriaTa[i] = hp.DormantLogicCriteriaTa; s.HandDormantBuffType[i] = hp.DormantBuffType; s.HandDormantBuffDelta[i] = hp.DormantBuffDelta; s.HandDormantBuffEot[i] = hp.DormantBuffEot;
                }
            }
            return s;
        }

        static CardDef TacticCostChangeSynthCard(CardAbilitiesTruth.CardDto tc)
        {
            string id = string.IsNullOrEmpty(tc.id) ? "B561_SYNTH" : tc.id;
            string name = string.IsNullOrEmpty(tc.name) ? id : tc.name;
            return new CardDef(id, name, "tactic", "", "common", "Test", 0, 0, 0, 0);
        }

        /// <summary>ForTest 纯 truth 解码：与生产 TryDecodeTruth 同一实现（占位 CardDef 只承载 id/name）。返回 null=NotMine/Rejected（why 为原因），零计数零状态。</summary>
        public static TacticCostChangeSnapshot TacticCostChangeDecodeSnapshotForTest(CardAbilitiesTruth.CardDto tc, out string why)
        {
            why = null;
            if (tc == null) { why = "truth 为空"; return null; }
            var placeholder = TacticCostChangeSynthCard(tc);
            AtomComposerEnsureKernel();
            AtomRowComposerPlan plan;
            if (!TacticCostChangeTrigger0Frame.Instance.TryDecodeTruth(placeholder, tc, out plan, out why) || plan == null) return null;
            return TacticCostChangeSnapshotOf(plan);
        }

        /// <summary>ForTest：以给定 truth DTO 驱动同一帧真实执行体（TryDecodeTruth → PreExecutionGuard → PreResolveTargets → TryPayGate → Dispatch）。不查 truth 文件、不绕过形状闸。</summary>
        public static bool TacticCostChangeTryExecuteForTest(BattleContext ctx, int owner, CardDef card, CardAbilitiesTruth.CardDto tc, UnitState chosen, out int fired)
        {
            fired = 0;
            if (ctx == null || card == null || tc == null || owner < 0 || owner > 1) return false;
            AtomComposerEnsureKernel();
            var frame = TacticCostChangeTrigger0Frame.Instance;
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

        /// <summary>ForTest：对给定 truth DTO 解出 plan 后调用与生产同一 RuntimeProjectionWhy（含本帧独立 Drift 记账）。返回 null=吻合；planWhy 非空=truth 不属本帧。</summary>
        public static string TacticCostChangeRuntimeProbeForTest(CardDef card, CardAbilitiesTruth.CardDto tc, out string planWhy)
        {
            planWhy = null;
            if (card == null || tc == null) { planWhy = "card/truth 为空"; return null; }
            AtomComposerEnsureKernel();
            var frame = TacticCostChangeTrigger0Frame.Instance;
            AtomRowComposerPlan plan;
            if (!frame.TryDecodeTruth(card, tc, out plan, out planWhy) || plan == null) return null;
            return frame.RuntimeProjectionWhy(card, tc, plan);
        }
    }
}
