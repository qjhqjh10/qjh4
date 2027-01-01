// StructuredChoice_Ca100MultiTemplate.cs — 会话507 · W3-D2a · ca100 createCardInHand「多模板随机池」普通卡通用执行 owner
//
// ── 定位（无卡号白名单；只认 truth/runtime 封闭形状）───────────────────────────────────────────────────────
//   普通卡某条 ability 的全部 logic 行都是 `chosenAbility=100 createCardInHand`，且每行 `summon.unitsToSummon`
//   是**多个模板 id（长度>1）**、`summonAllTargets==0`（每轮 `GetRandomInt(0,Count)` 取一张）。整卡由本 owner 一次接管，
//   逐行委派既有唯一行执行器 `RuleCore.RunCreateCardInHandRowOfEnchantment`（B115）：不复制第二套取牌/造牌/落区逻辑。
//   入口只接在 `StructuredAbility_AtomEngine.cs`（两处，均为旧 owner 之后）：
//     · 战术正文：`TryExecuteStructuredAtomTactic` 末尾（旧通用原子编译 false、旧 drift 未增、v23 行组合器未认领之后）；
//     · 部队关键词：`StructuredAtomHandlesKeyword`（在旧 Atom 事实表/v13–v22 分流之后、旧通用原子编译之前）
//       + `TryExecuteStructuredAtomKeyword`（同上位置）。`FireTriggerAt` / `ExecuteStructuredPilotKeyword` 经既有
//       `StructuredAtomHandlesKeyword → ExecuteStructuredPilotKeyword → TryExecuteStructuredAtomKeyword` 原链到达，无需改 RuleCore.cs。
//
// ── 原版语义（第一权威 d:/2/tools/decomp_full；本会话实读，行号见 REPORT §原版证据）──
//   · `AbilityLogic__PlayAbility.c:182-236`：`local_178 = 1`（multiplier.targetsAffected==0 any）；若 furtherMultiplier>0 才乘。
//   · `AbilityLogic__PlayAbility.c:986-1037`（case 100）：循环 local_178 轮 → 每轮 `GetCardToSummon`；对返回的每个模板 raw：
//       `AddNewCardToHand(bm, raw, thisCard, thisCard.isPlayer != actingCard.isPlayer, …, blockPlayerActions)`，并入队动作 0x17；
//       本分支不读 damage/heal/buff/handBuff/manaBuff/playersAffected。
//   · `AbilityLogic__GetCardToSummon.c:191-236`：`summonCriteria.unitsToSummon` 非空：
//       - `summonAllTargets(+0x28)==0`：`uVar13 = BattleManager__GetRandomInt(bm, 0, unitsToSummon.Count, 0)` → 返回**恰好那 1 个** PPtr 指向的 raw；
//       - `summonAllTargets!=0`：按数组原序逐个加（保留重复）。本 owner 形状闸只收 all==0（现池无 multi-template all!=0 卡；见 CENSUS）。
//       unitsToSummon 的 PPtr 顺序就是随机下标序；`isForEnemy` 不参与取牌。GetRandomInt 只由 `BattleManager.GetRandomInt → MatchData.GetRandomInt` 一次调用消耗，
//       `MatchData__GetRandomInt.c`：max<=min+1 直接返 min（不耗游标）；否则按预烧表 cursor++ 取模。= 本仓 `ctx.GetRandomInt(0,Count)`。
//   · `BattleManager__AddNewCardToHand.c:47-170`：按 isPlayer 选该方手牌根（+0xd0/+0xd8）→ `BattleCardManager.CreateCard` **Instantiate 新实例**（不搬被选实体）
//       → 非 PostBattle 入队 0x17 → 新卡 `+0x268 = actingCard`（createdBy）。= `ctx.NewInstance(template)` + `ctx.AddCardToHandWithinLimit`。
//   · `BattleManager_<ResolveCreateHandCard>d__512__MoveNext.c:81-118`：新卡 raw SpellType(+0x90)==230(0xE6) ⇒ Signal.Raise + BroadcastSabotageCreated(GetHero(收牌方))
//       + DisplayEnemyCardInCenter；随后 AddCardNotDrawnToHand；完成后 BroadcastCardCreated（手牌/棋盘两跳）。SpellType≠230 无破坏广播。
//   · `PlayerHand_<AddCardNotDrawnToHand>d__39__MoveNext.c:24-35/58-66`：Count<MaxCardsInHand ⇒ Add+SetupCardInHand；满手 ⇒ 刚造的这张 SendToCemetery
//       （本族模板 cardTraits 无 ephemeral ⇒ 进收牌方弃牌堆；手牌一张不动）。= 既有 `AddCardToHandWithinLimit` 口径。
//   · 归属：`isPlayer = thisCard.isPlayer != actingCard.isPlayer`；本族触发/施放时 thisCard 与 actingCard 同一张 ⇒ false（对方手牌根）。
//       `isForEnemy=0`（EC52）⇒ 回施放方自己手牌；`isForEnemy=1`（GSC 部队）⇒ 对方手牌。= B115 `side = IsForEnemy!=0 ? 1-owner : owner`。
//   · trigger 映射：0 ThisCardPlayed（战术正文）；670 Ambush、580 Strike、680 Uprising（部队关键词，经 FireTriggerAt 既有触发点）。
//
// ── 形状闸（整卡；任一不符 ⇒ 静默拒认/运行期 Drift，零状态零 RNG，交回旧路，不半执行）──
//   truth（live CardAbilitiesTruth.Find）：
//     · cardType∈{20 战术,0 部队}，hasActiveAbility/hasAlternativeAbility/targeted=0；恰 1 条 ability；
//     · ability.trigger∈{0,580,670,680} 且与卡型/abilityContext 配对（0↔战术+ctx0；580/670↔部队+ctx40；680↔部队+ctx0）；
//       triggerValue/priority/randomAbilityChoice=0；四组 ability 级 criteria 全中性；
//     · logic 行数≥1 且**全部** chosenAbility=100、playersAffected∈{10,20}、furtherMultiplier=0、chanceOfHappening=0、checkIfCasterInPlay=0、
//       multiplier 全中性（any⇒repeats=1）、targetCriteria 只允许已审计的休眠残值形状（全零 / {targetsAffected:20} /
//       {friendlyUnits:1,includeSpells:1,maxTargets:1,spellType:230} / 同前 spellType:260）且 selectFromChooseResolution=0；
//       buff 只允许休眠残值（全零 / {buffType:3,trait:460} / {buffType:1,melee+2,range+2}）；damage/heal/handBuff/manaBuff 全中性；
//       summon.unitsToSummon 非空且长度>1、ids 全非空；isForEnemy∈{0,1}；summonAllTargets=0；createAtPos/moveToPos/chooseCardInPlay/
//       keepEffects/shouldRemoveFromCemetery=0。
//     · 「休眠残值」的依据：ca100 分支（PlayAbility.c:986-1037）不读 buff/damage/…，GetCardToSummon 支①也不读 targetCriteria；
//       但运行期投影仍逐字段与 truth 对齐，避免把未知形状吞进来。
//   运行期（CardDef）：
//     · Name/CardType/IsUnit/SpellType(=0) 与 truth 一致；`TriggerAbilityIndices` 全列恰为 truth 行序 (Ab,Lg,Trigger,TriggerValue=0,Ca=100,Pa)；
//     · `AbilitySummons` 全列恰 R 行且逐行 (Ab,Lg,IsForEnemy,UnitsToSummon 序列, 其余旗标=0) 与 truth 一致；
//     · `AbilityTargetCriteriaVersioned` 且每行 criteria 非空、`SelectFromChooseResolution==0`（否则 B115 会先走支⑤）。
//
// ── 计数（独立 OwnerAuditKit，tag B528CHD2A；不读写 _atomKit/旧 owner 计数）──
//   executions=整卡认领执行次数 · rows=执行 ca100 行数 · created=真进手新实例数 · overflow=满手进弃牌堆新实例数；
//   drift=**truth 封闭形状通过、但运行期投影漂移**的拒认次数（truth 形状本就不符的邻形静默拒认，不记 drift、不告警）。
using System;
using System.Collections.Generic;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        internal const string ChoiceCa100Tag = "B528CHD2A";
        internal const int ChoiceCa100ChosenAbility = 100;
        internal const int ChoiceCa100TriggerThisCardPlayed = 0;
        internal const int ChoiceCa100TriggerStrike = 580;
        internal const int ChoiceCa100TriggerAmbush = 670;
        internal const int ChoiceCa100TriggerUprising = 680;
        internal const int ChoiceCa100CardTypeUnit = 0;
        internal const int ChoiceCa100CardTypeTactic = 20;
        internal const int ChoiceCa100SpellTypeSabotage = 230;

        static readonly OwnerAuditKit _choiceCa100Kit = new OwnerAuditKit(ChoiceCa100Tag, "*", "executions", "rows", "created", "overflow");

        public static int StructuredChoiceCa100ExecutionsForTest { get { return _choiceCa100Kit.Get("executions"); } }
        public static int StructuredChoiceCa100RowsForTest { get { return _choiceCa100Kit.Get("rows"); } }
        public static int StructuredChoiceCa100CreatedForTest { get { return _choiceCa100Kit.Get("created"); } }
        public static int StructuredChoiceCa100OverflowForTest { get { return _choiceCa100Kit.Get("overflow"); } }
        public static int StructuredChoiceCa100DriftRejectsForTest { get { return _choiceCa100Kit.DriftRejects; } }
        public static string StructuredChoiceCa100CountersForTest() { return _choiceCa100Kit.CountersText(); }
        public static void ResetStructuredChoiceCa100ForTest() { _choiceCa100Kit.Reset(); }

        internal sealed class StructuredChoiceCa100Row
        {
            public int AbilityIndex, LogicIndex, PlayersAffected, FurtherMultiplier, IsForEnemy;
            public string[] UnitsToSummon;
        }

        internal sealed class StructuredChoiceCa100Plan
        {
            public string CardId, Name, Keyword;
            public int CardType, Trigger;
            public bool IsUnit;
            public StructuredChoiceCa100Row[] Rows;
        }

        /// <summary>只读快照（DATA 断言用；不参与执行）。</summary>
        public sealed class StructuredChoiceCa100Snapshot
        {
            public string CardId, Name, Keyword;
            public int CardType, Trigger, Rows;
            public string[] TemplateIds;
            public int[] PlayersAffected, IsForEnemy, FurtherMultiplier;
        }

        internal static bool StructuredChoiceCa100KeywordTriggerOf(string keyword, out int trigger, out string canonical)
        {
            trigger = -1; canonical = null;
            if (string.IsNullOrEmpty(keyword)) return false;
            if (string.Equals(keyword, KeywordTable.Ambush, StringComparison.OrdinalIgnoreCase)) { trigger = ChoiceCa100TriggerAmbush; canonical = KeywordTable.Ambush; return true; }
            if (string.Equals(keyword, KeywordTable.Strike, StringComparison.OrdinalIgnoreCase)) { trigger = ChoiceCa100TriggerStrike; canonical = KeywordTable.Strike; return true; }
            if (string.Equals(keyword, KeywordTable.Uprising, StringComparison.OrdinalIgnoreCase)) { trigger = ChoiceCa100TriggerUprising; canonical = KeywordTable.Uprising; return true; }
            return false;
        }

        // ── truth 中性/残值判定（逐字段；JsonUtility 把缺席对象物化成全零对象 ⇒ 一律按字段值判，⛔ 不用 != null 当存在）──

        static bool Chd2aArrayEmpty(string[] a) { return a == null || a.Length == 0; }
        static bool Chd2aIntArrayEmpty(int[] a) { return a == null || a.Length == 0; }

        static bool Chd2aCountCriteriaNeutral(CardAbilitiesTruth.CountCriteriaDto c)
        {
            if (c == null) return true;
            if (!Chd2aArrayEmpty(c.filterSpecificCards) || !Chd2aIntArrayEmpty(c.excludeEnchantments)) return false;
            return c.targetsAffected == 0 && c.friendlyUnits == 0 && c.enemyUnits == 0 && c.includeHero == 0 && c.includeMinions == 0
                && c.includeSpells == 0 && c.includeWhispers == 0 && c.includeWeapons == 0 && c.includeRemnants == 0 && c.includeHeroParts == 0
                && c.includeSelf == 0 && c.excludeNotSelf == 0 && c.excludeSimilarCards == 0 && c.excludeTargetted == 0
                && c.excludeFriendlyHero == 0 && c.excludeEnemyHero == 0 && c.chosenArmy == 0 && c.armyFilter == 0 && c.keywordFilter == 0
                && c.excludeRace == 0 && c.traitsFilter == 0 && c.conditionsFilter == 0 && c.excludeTrait == 0 && c.excludeCondition == 0
                && c.maxTargets == 0 && c.targetSelectMethod == 0 && c.attackFilter == 0 && c.attackFilterOption == 0
                && c.currentHealthFilter == 0 && c.currentHealthFilterOption == 0 && c.manaCostFilter == 0 && c.manaCostFilterOption == 0
                && c.rarityFilter == 0 && c.rarityFilterOption == 0 && c.spellType == 0 && c.selectFromChooseResolution == 0;
        }

        /// <summary>truth CriteriaDto 全中性：36 格全零/空 + board 自有四标量零 + countCriteria 中性。</summary>
        static bool Chd2aCriteriaAbsent(CardAbilitiesTruth.CriteriaDto c)
        {
            if (c == null) return true;
            if (!TruthCriteriaAbsent(c)) return false;
            if (c.playerTurn != 0 || c.countOptions != 0 || c.triggerIf != 0 || c.referenceValue != 0) return false;
            return Chd2aCountCriteriaNeutral(c.countCriteria);
        }

        /// <summary>truth targetCriteria 精确等于给定休眠形状（36 格除列出的五格全 0；board 附加零；数组空；countCriteria 中性）。</summary>
        static bool Chd2aCriteriaIs(CardAbilitiesTruth.CriteriaDto c, int targetsAffected, int friendlyUnits, int includeSpells, int maxTargets, int spellType)
        {
            if (c == null) return targetsAffected == 0 && friendlyUnits == 0 && includeSpells == 0 && maxTargets == 0 && spellType == 0;
            if (!Chd2aArrayEmpty(c.filterSpecificCards) || !Chd2aIntArrayEmpty(c.excludeEnchantments)) return false;
            if (c.playerTurn != 0 || c.countOptions != 0 || c.triggerIf != 0 || c.referenceValue != 0 || !Chd2aCountCriteriaNeutral(c.countCriteria)) return false;
            return c.targetsAffected == targetsAffected && c.friendlyUnits == friendlyUnits && c.enemyUnits == 0
                && c.includeHero == 0 && c.includeMinions == 0 && c.includeSpells == includeSpells && c.includeWhispers == 0
                && c.includeWeapons == 0 && c.includeRemnants == 0 && c.includeHeroParts == 0 && c.includeSelf == 0
                && c.excludeNotSelf == 0 && c.excludeSimilarCards == 0 && c.excludeTargetted == 0 && c.excludeFriendlyHero == 0
                && c.excludeEnemyHero == 0 && c.chosenArmy == 0 && c.armyFilter == 0 && c.keywordFilter == 0 && c.excludeRace == 0
                && c.traitsFilter == 0 && c.conditionsFilter == 0 && c.excludeTrait == 0 && c.excludeCondition == 0
                && c.maxTargets == maxTargets && c.targetSelectMethod == 0 && c.attackFilter == 0 && c.attackFilterOption == 0
                && c.currentHealthFilter == 0 && c.currentHealthFilterOption == 0 && c.manaCostFilter == 0 && c.manaCostFilterOption == 0
                && c.rarityFilter == 0 && c.rarityFilterOption == 0 && c.spellType == spellType && c.selectFromChooseResolution == 0;
        }

        /// <summary>ca100 行的 truth targetCriteria 只作休眠残值：必须恰是已审计的四形之一（全零 / ta20 / 友方 spell230 / 友方 spell260）。</summary>
        static bool Chd2aTargetCriteriaResidueOk(CardAbilitiesTruth.CriteriaDto c)
        {
            if (Chd2aCriteriaIs(c, 0, 0, 0, 0, 0)) return true;
            if (Chd2aCriteriaIs(c, 20, 0, 0, 0, 0)) return true;
            if (Chd2aCriteriaIs(c, 0, 1, 1, 1, 230)) return true;
            if (Chd2aCriteriaIs(c, 0, 1, 1, 1, 260)) return true;
            return false;
        }

        /// <summary>truth buff 只作休眠残值：全中性 / {buffType:3, trait:460} / {buffType:1, melee+2, range+2}；其余任何字段非零即拒。</summary>
        static bool Chd2aBuffResidueOk(CardAbilitiesTruth.BuffDto b)
        {
            if (b == null) return true;
            if (PilotTruthBuffNeutral(b)) return true;
            if (b.enchantment != null && (b.enchantment.m_FileID != 0 || b.enchantment.m_PathID != 0)) return false;
            if (b.triggerEnchantAnim != 0 || b.extrinsic != 0 || b.extrinsicVariable != 0 || b.untilEndOfTurn != 0 || b.untilPlayerTurnStart != 0
                || b.untilEnemyTurnStart != 0 || b.untilFollowingPlayerTurnStart != 0 || b.untilNextAttack != 0) return false;
            if (!string.IsNullOrEmpty(b.effectName) || !string.IsNullOrEmpty(b.effectText)) return false;
            if (b.traitValue != 0 || b.newRace != 0 || b.meleeAttackValueOptions != 0 || b.rangeAttackValueOptions != 0 || b.armourChange != 0
                || b.armourValueOptions != 0 || b.healthChange != 0 || b.healthValueOptions != 0 || b.costChange != 0 || b.costValueOptions != 0
                || b.randomValueChange != 0 || b.permanentBuff != 0 || b.doNotStack != 0 || b.markOfChaosType != 0 || b.daemonHostType != 0
                || b.mutationType != 0) return false;
            // 休眠形 A：EC52 Mercurial Host 的 3 行各自携带的 addTrait(3) trait=460（flank）残值；ca100 不读。
            if (b.buffType == 3 && b.trait == 460 && b.meleeAttackChange == 0 && b.rangeAttackChange == 0) return true;
            // 休眠形 B：GSC15/GSC27 的 buffType=1 melee+2 range+2 残值；ca100 不读。
            if (b.buffType == 1 && b.trait == 0 && b.meleeAttackChange == 2 && b.rangeAttackChange == 2) return true;
            return false;
        }

        /// <summary>truth handBuff 中性：playersAffected/limitedUses/numberOfUses=0 · targetCriteria 36 格全中性（含 board 附加四格/countCriteria）· cardEffect 全中性。</summary>
        static bool Chd2aHandBuffNeutral(CardAbilitiesTruth.HandBuffDto h)
        {
            if (h == null) return true;
            if (h.playersAffected != 0 || h.limitedUses != 0 || h.numberOfUses != 0) return false;
            if (!Chd2aCriteriaAbsent(h.targetCriteria)) return false;
            return PilotTruthBuffNeutral(h.cardEffect);
        }

        static bool Chd2aTruthTriggerShape(int trigger, out int cardType, out int abilityContext, out string keyword)
        {
            cardType = -1; abilityContext = -1; keyword = null;
            switch (trigger)
            {
                case ChoiceCa100TriggerThisCardPlayed: cardType = ChoiceCa100CardTypeTactic; abilityContext = 0; keyword = null; return true;
                case ChoiceCa100TriggerAmbush: cardType = ChoiceCa100CardTypeUnit; abilityContext = 40; keyword = KeywordTable.Ambush; return true;
                case ChoiceCa100TriggerStrike: cardType = ChoiceCa100CardTypeUnit; abilityContext = 40; keyword = KeywordTable.Strike; return true;
                case ChoiceCa100TriggerUprising: cardType = ChoiceCa100CardTypeUnit; abilityContext = 0; keyword = KeywordTable.Uprising; return true;
                default: return false;
            }
        }

        // ── truth 整卡封闭形状（纯函数；失败静默 false；不触计数、不读局面）──

        static bool TryBuildChd2aPlanFromTruth(CardAbilitiesTruth.CardDto tc, out StructuredChoiceCa100Plan plan, out string why)
        {
            plan = null; why = null;
            if (tc == null || string.IsNullOrEmpty(tc.id) || tc.abilities == null || tc.abilities.Length != 1) { why = "truth 缺卡或 abilities 数≠1"; return false; }
            if (tc.hasActiveAbility != 0 || tc.hasAlternativeAbility != 0 || tc.targeted != 0) { why = "truth 卡带 active/alternative/targeted"; return false; }
            var ab = tc.abilities[0];
            if (ab == null) { why = "truth ability[0] 空"; return false; }
            int cardType, ctxRequired; string keyword;
            if (!Chd2aTruthTriggerShape(ab.trigger, out cardType, out ctxRequired, out keyword)) { why = "trigger 不在 {0,580,670,680}"; return false; }
            if (tc.cardType != cardType) { why = "cardType 与 trigger 不配对"; return false; }
            if (ab.triggerValue != 0 || ab.priority != 0 || ab.abilityContext != ctxRequired || ab.randomAbilityChoice != 0) { why = "ability 头字段不符（triggerValue/priority/abilityContext/randomAbilityChoice）"; return false; }
            if (!Chd2aCriteriaAbsent(ab.actingCardCriteria) || !Chd2aCriteriaAbsent(ab.targetCriteria) || !Chd2aCriteriaAbsent(ab.boardCriteria) || !Chd2aCriteriaAbsent(ab.multiCountCriteria))
            { why = "ability 级 criteria 非中性（带闸/触发条件）"; return false; }
            if (ab.logic == null || ab.logic.Length == 0) { why = "ability.logic 空"; return false; }

            var rows = new StructuredChoiceCa100Row[ab.logic.Length];
            for (int i = 0; i < ab.logic.Length; i++)
            {
                var lg = ab.logic[i];
                if (lg == null) { why = "logic[" + i + "] 空"; return false; }
                if (lg.chosenAbility != ChoiceCa100ChosenAbility) { why = "logic[" + i + "] chosenAbility=" + lg.chosenAbility + "≠100"; return false; }
                if (lg.playersAffected != 10 && lg.playersAffected != 20) { why = "logic[" + i + "] playersAffected=" + lg.playersAffected + " 不在 {10,20}"; return false; }
                if (lg.furtherMultiplier != 0) { why = "logic[" + i + "] furtherMultiplier=" + lg.furtherMultiplier + "≠0（带乘数轮数）"; return false; }
                if (lg.chanceOfHappening != 0 || lg.checkIfCasterInPlay != 0) { why = "logic[" + i + "] chance/checkIfCasterInPlay 非零"; return false; }
                if (!Chd2aCriteriaAbsent(lg.multiplier)) { why = "logic[" + i + "] multiplier 非中性（非 any）"; return false; }
                if (!Chd2aTargetCriteriaResidueOk(lg.targetCriteria)) { why = "logic[" + i + "] targetCriteria 不在已审计休眠残值形状（或 selectFromChooseResolution≠0）"; return false; }
                if (!Chd2aBuffResidueOk(lg.buff)) { why = "logic[" + i + "] buff 不在已审计休眠残值形状"; return false; }
                if (!PilotTruthDamageNeutral(lg.damage) || !PilotTruthHealNeutral(lg.heal) || !Chd2aHandBuffNeutral(lg.handBuff) || !PilotTruthManaNeutral(lg.manaBuff))
                { why = "logic[" + i + "] damage/heal/handBuff/manaBuff 非中性"; return false; }
                var sm = lg.summon;
                if (sm == null) { why = "logic[" + i + "] summon 空"; return false; }
                if (sm.isForEnemy != 0 && sm.isForEnemy != 1) { why = "logic[" + i + "] summon.isForEnemy=" + sm.isForEnemy + " 不在 {0,1}"; return false; }
                if (sm.createAtPos != 0 || sm.moveToPos != 0 || sm.summonAllTargets != 0 || sm.chooseCardInPlay != 0 || sm.keepEffects != 0 || sm.shouldRemoveFromCemetery != 0)
                { why = "logic[" + i + "] summon 旗标非默认（createAtPos/moveToPos/all/choose/keep/cem）"; return false; }
                var ids = sm.unitsToSummon;
                if (ids == null || ids.Length <= 1) { why = "logic[" + i + "] unitsToSummon 长=" + (ids == null ? -1 : ids.Length) + "（须多模板 >1）"; return false; }
                for (int k = 0; k < ids.Length; k++) if (string.IsNullOrEmpty(ids[k])) { why = "logic[" + i + "] unitsToSummon[" + k + "] 空 id"; return false; }
                rows[i] = new StructuredChoiceCa100Row
                {
                    AbilityIndex = 0, LogicIndex = i, PlayersAffected = lg.playersAffected, FurtherMultiplier = 0, IsForEnemy = sm.isForEnemy, UnitsToSummon = (string[])ids.Clone(),
                };
            }
            plan = new StructuredChoiceCa100Plan
            {
                CardId = tc.id, Name = tc.name ?? "", Keyword = keyword, CardType = cardType, Trigger = ab.trigger,
                IsUnit = cardType == ChoiceCa100CardTypeUnit, Rows = rows,
            };
            return true;
        }

        // ── 运行期投影闸（truth 通过后逐项核对；不符 ⇒ kit.Drift）──

        /// <summary>truth 行 targetCriteria（休眠残值）逐格 ↔ 运行期 CountSetSpec 投影：任一字段不符即运行期漂移。
        /// 运行期 PlayerTurn：-1 = any 编码（truth 缺席=0 等价）；其余 35 格逐格等值；两张引用表须空。</summary>
        static bool Chd2aRuntimeCriteriaMatches(CardDef.CountSetSpec s, CardAbilitiesTruth.CriteriaDto t)
        {
            if (s == null) return false;
            int pTurn = t != null ? t.playerTurn : 0;
            if (s.PlayerTurn != -1 && s.PlayerTurn != pTurn) return false;
            if (t == null)
                return s.TargetsAffected == 0 && s.ChosenArmy == 0 && s.ArmyFilter == 0 && s.KeywordFilter == 0 && s.TraitsFilter == 0 && s.MaxTargets == 0
                    && s.TargetSelectMethod == 0 && s.AttackFilter == 0 && s.AttackFilterOption == 0 && s.CurrentHealthFilter == 0 && s.CurrentHealthFilterOption == 0
                    && s.ManaCostFilter == 0 && s.ManaCostFilterOption == 0 && s.RarityFilter == 0 && s.RarityFilterOption == 0 && s.SpellType == 0
                    && s.FriendlyUnits == 0 && s.EnemyUnits == 0 && s.IncludeHero == 0 && s.IncludeMinions == 0 && s.IncludeSpells == 0 && s.IncludeWhispers == 0
                    && s.IncludeWeapons == 0 && s.IncludeRemnants == 0 && s.IncludeHeroParts == 0 && s.IncludeSelf == 0 && s.ExcludeNotSelf == 0
                    && s.ExcludeSimilarCards == 0 && s.ExcludeTargetted == 0 && s.ExcludeFriendlyHero == 0 && s.ExcludeEnemyHero == 0 && s.ExcludeRace == 0
                    && s.ExcludeTrait == 0 && s.SelectFromChooseResolution == 0 && Chd2aArrayEmpty(s.FilterSpecificCardIds) && Chd2aArrayEmpty(s.ExcludeEnchantmentIds);
            return s.TargetsAffected == t.targetsAffected && s.ChosenArmy == t.chosenArmy && s.ArmyFilter == t.armyFilter && s.KeywordFilter == t.keywordFilter
                && s.TraitsFilter == t.traitsFilter && s.MaxTargets == t.maxTargets && s.TargetSelectMethod == t.targetSelectMethod
                && s.AttackFilter == t.attackFilter && s.AttackFilterOption == t.attackFilterOption
                && s.CurrentHealthFilter == t.currentHealthFilter && s.CurrentHealthFilterOption == t.currentHealthFilterOption
                && s.ManaCostFilter == t.manaCostFilter && s.ManaCostFilterOption == t.manaCostFilterOption
                && s.RarityFilter == t.rarityFilter && s.RarityFilterOption == t.rarityFilterOption && s.SpellType == t.spellType
                && s.FriendlyUnits == t.friendlyUnits && s.EnemyUnits == t.enemyUnits && s.IncludeHero == t.includeHero && s.IncludeMinions == t.includeMinions
                && s.IncludeSpells == t.includeSpells && s.IncludeWhispers == t.includeWhispers && s.IncludeWeapons == t.includeWeapons && s.IncludeRemnants == t.includeRemnants
                && s.IncludeHeroParts == t.includeHeroParts && s.IncludeSelf == t.includeSelf && s.ExcludeNotSelf == t.excludeNotSelf && s.ExcludeSimilarCards == t.excludeSimilarCards
                && s.ExcludeTargetted == t.excludeTargetted && s.ExcludeFriendlyHero == t.excludeFriendlyHero && s.ExcludeEnemyHero == t.excludeEnemyHero
                && s.ExcludeRace == t.excludeRace && s.ExcludeTrait == t.excludeTrait && s.SelectFromChooseResolution == t.selectFromChooseResolution
                && Chd2aArrayEmpty(s.FilterSpecificCardIds) && Chd2aArrayEmpty(s.ExcludeEnchantmentIds);
        }

        static bool Chd2aRuntimeSummonExact(CardDef.AbilitySummonSpec s, StructuredChoiceCa100Row r)
        {
            if (s == null || s.Ab != r.AbilityIndex || s.Lg != r.LogicIndex) return false;
            if (s.IsForEnemy != r.IsForEnemy || s.CreateAtPos != 0 || s.MoveToPos != 0 || s.SummonAllTargets != 0) return false;
            if (s.ChooseCardInPlay != 0 || s.KeepEffects != 0 || s.ShouldRemoveFromCemetery != 0) return false;
            var ids = s.UnitsToSummon;
            if (ids == null || ids.Length != r.UnitsToSummon.Length) return false;
            for (int i = 0; i < ids.Length; i++) if (!string.Equals(ids[i], r.UnitsToSummon[i], StringComparison.Ordinal)) return false;
            return true;
        }

        static bool Chd2aRuntimeMatches(CardDef card, CardAbilitiesTruth.CardDto tc, StructuredChoiceCa100Plan draft, out string why)
        {
            why = null;
            if (!string.Equals(card.Id, tc.id, StringComparison.Ordinal)) { why = "运行期 Id 与 truth.id 不一致"; return false; }
            if (!string.Equals(card.Name, tc.name, StringComparison.Ordinal)) { why = "运行期 Name 与 truth 不一致"; return false; }
            if (card.CardType != draft.CardType) { why = "运行期 CardType=" + card.CardType + "≠truth " + draft.CardType; return false; }
            if (card.IsUnit != draft.IsUnit) { why = "运行期 IsUnit=" + card.IsUnit + " 与 truth 卡型不符"; return false; }
            if (card.SpellType != 0) { why = "运行期 SpellType=" + card.SpellType + "≠0"; return false; }
            int n = draft.Rows.Length;
            var idx = card.TriggerAbilityIndices;
            if (idx == null) { why = "运行期 triggerAbilityIndices 列未知"; return false; }
            if (idx.Length != n) { why = "运行期 triggerAbilityIndices 行数=" + idx.Length + "≠" + n; return false; }
            for (int i = 0; i < n; i++)
            {
                var got = idx[i]; var r = draft.Rows[i];
                if (got == null || got.Ab != r.AbilityIndex || got.Lg != r.LogicIndex || got.Trigger != draft.Trigger || got.TriggerValue != 0 || got.Ca != ChoiceCa100ChosenAbility || got.Pa != r.PlayersAffected)
                { why = "运行期 triggerAbilityIndices[" + i + "] 与 truth 行不符"; return false; }
            }
            if (!card.HasAbilitySummon || card.AbilitySummons == null) { why = "运行期 abilitySummon 列未知"; return false; }
            if (card.AbilitySummons.Length != n) { why = "运行期 abilitySummon 行数=" + card.AbilitySummons.Length + "≠" + n; return false; }
            for (int i = 0; i < n; i++)
            {
                var r = draft.Rows[i];
                var sum = card.AbilitySummonAt(r.AbilityIndex, r.LogicIndex);
                if (!Chd2aRuntimeSummonExact(sum, r)) { why = "运行期 abilitySummon(" + r.AbilityIndex + "," + r.LogicIndex + ") 与 truth 不一致"; return false; }
            }
            if (!card.AbilityTargetCriteriaVersioned) { why = "运行期 abilityTargetCriteria 列未知"; return false; }
            var truthRows = tc.abilities[0].logic;
            for (int i = 0; i < n; i++)
            {
                var r = draft.Rows[i];
                var crit = card.AbilityTargetCriteriaAt(r.AbilityIndex, r.LogicIndex);
                if (crit == null) { why = "运行期 abilityTargetCriteria(" + r.AbilityIndex + "," + r.LogicIndex + ") 缺行"; return false; }
                if (crit.SelectFromChooseResolution != 0) { why = "运行期 targetCriteria.selectFromChooseResolution=" + crit.SelectFromChooseResolution + "≠0（B115 会先走支⑤）"; return false; }
                if (!Chd2aRuntimeCriteriaMatches(crit, truthRows[r.LogicIndex] != null ? truthRows[r.LogicIndex].targetCriteria : null)) { why = "运行期 abilityTargetCriteria(" + r.AbilityIndex + "," + r.LogicIndex + ") 与 truth targetCriteria 残值投影不一致"; return false; }
            }
            return true;
        }

        /// <summary>严格整卡闸：live truth 封闭形状 + 运行期投影。truth 不符静默 false；truth 通过而运行期漂移 ⇒ kit.Drift 一次并 false。只读，零状态零计数（Drift 除外）。</summary>
        internal static bool TryGetStructuredChoiceCa100Plan(CardDef card, out StructuredChoiceCa100Plan plan)
        {
            plan = null;
            if (card == null || string.IsNullOrEmpty(card.Id)) return false;
            var tc = CardAbilitiesTruth.Find(card.Id);
            if (tc == null) return false;
            StructuredChoiceCa100Plan draft; string truthWhy;
            if (!TryBuildChd2aPlanFromTruth(tc, out draft, out truthWhy)) return false;
            string runtimeWhy;
            if (!Chd2aRuntimeMatches(card, tc, draft, out runtimeWhy)) { _choiceCa100Kit.Drift(draft.CardId + "：" + runtimeWhy); return false; }
            plan = draft;
            return true;
        }

        internal static bool StructuredChoiceCa100OwnsCard(CardDef card)
        {
            StructuredChoiceCa100Plan p;
            return TryGetStructuredChoiceCa100Plan(card, out p);
        }

        public static bool StructuredChoiceCa100OwnsCardForTest(CardDef card) { return StructuredChoiceCa100OwnsCard(card); }

        /// <summary>只读诊断：为什么拒认（"owned" = 认领；"truth: …" = truth 形状不符；"runtime: …" = 运行期投影漂移）。仅供断言/排查。</summary>
        public static string StructuredChoiceCa100WhyForTest(CardDef card)
        {
            if (card == null || string.IsNullOrEmpty(card.Id)) return "null card";
            var tc = CardAbilitiesTruth.Find(card.Id);
            if (tc == null) return "truth missing";
            StructuredChoiceCa100Plan draft; string why;
            if (!TryBuildChd2aPlanFromTruth(tc, out draft, out why)) return "truth: " + why;
            string rwhy;
            if (!Chd2aRuntimeMatches(card, tc, draft, out rwhy)) return "runtime: " + rwhy;
            return "owned";
        }

        /// <summary>关键词路认领：卡归本 owner 且请求的关键词正是 truth trigger 对应的入口（大小写不敏感同既有 AtomKeywordOf）。</summary>
        internal static bool StructuredChoiceCa100HandlesKeyword(CardDef card, string keyword)
        {
            if (card == null || string.IsNullOrEmpty(keyword)) return false;
            int trig; string canon;
            if (!StructuredChoiceCa100KeywordTriggerOf(keyword, out trig, out canon)) return false;
            StructuredChoiceCa100Plan p;
            if (!TryGetStructuredChoiceCa100Plan(card, out p)) return false;
            return p.IsUnit && p.Trigger == trig && p.Keyword != null && string.Equals(p.Keyword, canon, StringComparison.Ordinal);
        }

        public static bool StructuredChoiceCa100OwnsKeywordForTest(CardDef card, string keyword) { return StructuredChoiceCa100HandlesKeyword(card, keyword); }

        public static StructuredChoiceCa100Snapshot[] StructuredChoiceCa100SnapshotsForTest()
        {
            var ids = new List<string>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            // truth 表无公开遍历口 ⇒ 用 CardDatabase 登记的池钩子 RawCardPool 逐个过闸（只读；同 B528 全池扫描口径）
            var pool = CardDef.RawCardPool;
            if (pool != null)
                for (int i = 0; i < pool.Count; i++)
                {
                    var c = pool[i]; if (c == null || string.IsNullOrEmpty(c.Id)) continue;
                    StructuredChoiceCa100Plan p;
                    if (TryGetStructuredChoiceCa100Plan(c, out p) && seen.Add(p.CardId)) ids.Add(p.CardId);
                }
            ids.Sort(StringComparer.Ordinal);
            var arr = new StructuredChoiceCa100Snapshot[ids.Count];
            for (int i = 0; i < ids.Count; i++)
            {
                var tc = CardAbilitiesTruth.Find(ids[i]); StructuredChoiceCa100Plan p;
                if (tc == null || !TryBuildChd2aPlanFromTruth(tc, out p, out _)) continue;
                int n = p.Rows.Length;
                var pa = new int[n]; var en = new int[n]; var fm = new int[n]; var all = new List<string>();
                for (int r = 0; r < n; r++) { pa[r] = p.Rows[r].PlayersAffected; en[r] = p.Rows[r].IsForEnemy; fm[r] = p.Rows[r].FurtherMultiplier; all.AddRange(p.Rows[r].UnitsToSummon); }
                arr[i] = new StructuredChoiceCa100Snapshot { CardId = p.CardId, Name = p.Name, Keyword = p.Keyword, CardType = p.CardType, Trigger = p.Trigger, Rows = n, TemplateIds = all.ToArray(), PlayersAffected = pa, IsForEnemy = en, FurtherMultiplier = fm };
            }
            return arr;
        }

        // ── 执行体（唯一生产入口：战术正文 / 关键词队列体；两处都在 AtomEngine 既有分流链末端）──

        internal static bool TryExecuteStructuredChoiceCa100Tactic(BattleContext ctx, int owner, CardDef card, UnitState chosen, out int fired)
        {
            fired = 0;
            if (ctx == null || card == null || owner < 0 || owner > 1 || ctx.Players == null || ctx.Players.Length <= owner || ctx.Players[owner] == null) return false;
            StructuredChoiceCa100Plan plan;
            if (!TryGetStructuredChoiceCa100Plan(card, out plan)) return false;
            if (plan.Trigger != ChoiceCa100TriggerThisCardPlayed || plan.IsUnit) return false;
            // B115 行执行器要求非空 carrier 形参（支①不读它）；战术没有 UnitState ⇒ 同 GSC45 先例借本座督军作非空句柄。
            // 极早无督军夹具 ⇒ 不认领、零计数、原样回落旧链。
            var carrier = ctx.Players[owner].Warlord;
            if (carrier == null) return false;
            return ExecuteStructuredChoiceCa100(ctx, owner, carrier, card, plan, actingCard: chosen, chosen: chosen, fired: out fired);
        }

        internal static bool TryExecuteStructuredChoiceCa100Keyword(BattleContext ctx, UnitState carrier, string keyword, UnitState chosen, out int fired)
        {
            fired = 0;
            if (ctx == null || carrier == null || carrier.Card == null || string.IsNullOrEmpty(keyword)) return false;
            int trig; string canon;
            if (!StructuredChoiceCa100KeywordTriggerOf(keyword, out trig, out canon)) return false;
            StructuredChoiceCa100Plan plan;
            if (!TryGetStructuredChoiceCa100Plan(carrier.Card, out plan)) return false;
            if (!plan.IsUnit || plan.Trigger != trig || plan.Keyword == null || !string.Equals(plan.Keyword, canon, StringComparison.Ordinal)) return false;
            if (!carrier.IsAlive) return false;
            int owner = -1;
            if (carrier.OwnerSeat >= 0) owner = carrier.OwnerSeat; else FindUnit(ctx, carrier, out owner, out _);
            if (owner < 0 || owner > 1 || ctx.Players == null || ctx.Players.Length <= owner || ctx.Players[owner] == null) return false;
            return ExecuteStructuredChoiceCa100(ctx, owner, carrier, carrier.Card, plan, actingCard: carrier, chosen: chosen, fired: out fired);
        }

        /// <summary>整卡执行：按 truth 行序逐行调既有 B115 `RunCreateCardInHandRowOfEnchantment`（支① 随机取一张模板 → NewInstance → AddCardToHandWithinLimit），
        /// 每行返回后按原版 `_ResolveCreateHandCard` 协程补造牌广播/破坏计数（既有唯一口，同 GSC45 先例）。</summary>
        static bool ExecuteStructuredChoiceCa100(BattleContext ctx, int owner, UnitState carrier, CardDef card, StructuredChoiceCa100Plan plan,
                                                UnitState actingCard, UnitState chosen, out int fired)
        {
            fired = 0;
            _choiceCa100Kit.Inc("executions");
            string by = "B528·ca100多模板·" + plan.CardId;
            int landedTotal = 0, spillTotal = 0;
            var prevActing = ctx.ActingUnit;
            var prevSource = ctx.PushCreationSource(card);
            // 原版 AddNewCardToHand 的 createdBy(+0x268) = abilityData.thisCard：战术 = 打出的战术牌（ActingUnit 空，靠 CreationSource）；
            // 部队关键词 = 载体单位本人（ActingUnit = carrier，压过外围 CreationSource）。作用域结束原样还原。
            ctx.ActingUnit = plan.IsUnit ? carrier : null;
            try
            {
                for (int i = 0; i < plan.Rows.Length; i++)
                {
                    var r = plan.Rows[i];
                    _choiceCa100Kit.Inc("rows");
                    var rowSpec = new CardDef.TriggerAbilityIndexSpec
                    {
                        Ab = r.AbilityIndex, Lg = r.LogicIndex, Trigger = plan.Trigger, TriggerValue = 0, Ca = ChoiceCa100ChosenAbility,
                        Pa = r.PlayersAffected, Fm = r.FurtherMultiplier, Mult = 0, Ta = -1,
                    };
                    int side = r.IsForEnemy != 0 ? 1 - owner : owner;      // 原版 ca100 isPlayer = thisCard.isPlayer != actingCard.isPlayer；同卡 ⇒ false ⇒ 对方；isForEnemy=0 时给自己
                    var receiver = ctx.Players[side];
                    int handBefore = receiver != null && receiver.Hand != null ? receiver.Hand.Count : 0;
                    int discardBefore = receiver != null && receiver.Discard != null ? receiver.Discard.Count : 0;

                    int createdByPrimitive = RunCreateCardInHandRowOfEnchantment(ctx, owner, carrier, card, rowSpec, actingCard, chosen, by + "·row" + i);

                    int landedHere = 0, spillHere = 0;
                    if (receiver != null && receiver.Hand != null)
                    {
                        for (int h = handBefore; h < receiver.Hand.Count; h++)
                        {
                            var m = receiver.Hand[h];
                            if (m == null || m.Card == null) continue;
                            landedHere++;
                            Chd2aAfterCreatedInstance(ctx, owner, side, m, true, by);
                        }
                    }
                    if (receiver != null && receiver.Discard != null)
                    {
                        for (int d = discardBefore; d < receiver.Discard.Count; d++)
                        {
                            var m = receiver.Discard[d];
                            if (m == null || m.Card == null) continue;
                            spillHere++;
                            Chd2aAfterCreatedInstance(ctx, owner, side, m, false, by);
                        }
                    }
                    landedTotal += landedHere; spillTotal += spillHere;
                    if (createdByPrimitive != landedHere)
                        ctx.Log($"{by}·row{i}：⚠️ B115 原语返 created={createdByPrimitive} 与实测新进手 {landedHere} 张不一致（如实按实测记账）");
                }
            }
            finally
            {
                ctx.ActingUnit = prevActing;
                ctx.CreationSource = prevSource;
            }
            fired = landedTotal;
            ctx.Log($"{by}：整卡结构化 ca100 多模板随机池 · {plan.Rows.Length} 行 × 每轮 ctx.GetRandomInt(0,池大) 取 1 模板 → 新实例进手 {landedTotal} 张"
                  + (spillTotal > 0 ? $"（另 {spillTotal} 张因手牌已满进收牌方弃牌堆）" : "")
                  + $" · 载体「{(plan.IsUnit ? (carrier != null ? carrier.Name : "?") : card.Name)}」trigger {plan.Trigger} · 旧正文不跑");
            return true;
        }

        /// <summary>原版 `_ResolveCreateHandCard` 协程实际造出的那一份实例的后处理（既有唯一口；与 GSC45/LineA.CreateFixed 同口径）：
        /// SpellType==230 ⇒ 破坏预调/成就计数/SabotageCreated 信号（无论是否满手，原版 state1 在进手前发）；
        /// 真进手 / 满手溢出**都**发 CardCreated 手牌+棋盘两跳（🆕 会话511 · d2bfix：原版 `_ResolveCreateHandCard…MoveNext.c:114-128` state3 `:117 BroadcastCardCreated` 无条件）。
        /// 计数语义不变：created = 真进手新实例数，overflow = 满手进弃牌堆新实例数（广播次数 ≠ created）。</summary>
        static void Chd2aAfterCreatedInstance(BattleContext ctx, int owner, int side, CardInstance made, bool landedInHand, string by)
        {
            if (ctx == null || made == null || made.Card == null) return;
            if (made.Card.SpellType == ChoiceCa100SpellTypeSabotage)
            {
                BroadcastCreatedCardWithWarlordPreCall(ctx, WhenEventKind.CreatesSabotage, owner, made.Card, by, side);
                ctx.Tally.AddSabotage(owner);
                ctx.Emit(EvtKind.SabotageCreated, owner, -1, made.Card.Name, targetPlayer: side, targetCardId: made.Card.Name);
            }
            if (landedInHand) _choiceCa100Kit.Inc("created");
            else _choiceCa100Kit.Inc("overflow");
            // 🆕 会话511 · d2bfix：原版 state3 `:117 BroadcastCardCreated(manager, card)` 无条件 — 满手溢出实例已 SendToCemetery 进收牌方弃牌堆，两跳照发。
            BroadcastCardCreatedHandHops(ctx, made);
            BroadcastCardCreatedBoardHop(ctx, made);
        }
    }
}
