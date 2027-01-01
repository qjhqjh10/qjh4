// StructuredAbility_Gsc45.cs — 会话482 · B482-A · GSC45 Underground Network / 地下网络 整卡（truth abilities[0] 两行：ca100 + ca50）
//
// ── 认领范围（唯一白名单：GSC45 这一张战术卡的 exact shape；不认任何别的卡 / 不认通配）──────────────────────────────────
//   row_uid `GSC45|normal|0|0`（B09，账本 GAP登记/B09-I001）：trigger0 ThisCardPlayed · ability[0].logic[0]
//       chosenAbility=100 createCardInHand · playersAffected=20（ca100 分支不读它，见下）· furtherMultiplier 缺省0 ·
//       summon{unitsToSummon=[7c666a04… Cult Propaganda, 334a32d1… Improvised Barricade, 68909cf0… Jammed Communications,
//       a7bb2335… Poisoned Supplies]（4 张 token，均为 tactic / spellType 230 Sabotage / rarity None）, isForEnemy=1}。
//   row_uid `GSC45|normal|0|1`（B07，同 ability[0].logic[1]）：chosenAbility=50 buffHand · playersAffected=20 ·
//       handBuff{cardEffect{buffType=2 changeCost, costChange=+1, effectText="EffectUndergroudndNetwork"},
//                playersAffected=20, targetCriteria{targetsAffected=10 allFiltered, enemyUnits=1, includeSpells=1, spellType=230}}。
//   两行在同一个 ability 上、按 truth logic[] 顺序（先 ca100 后 ca50）整卡认领；任一形状/运行时数据漂移 ⇒ 整卡回落旧正文链（不半执行）。
//
// ── 原版语义（第一权威 d:/2/tools/decomp_full；本次实读行号见 REPORT §3）────────────────────────────────────────────────
//   【派发】trigger0 ThisCardPlayed：RawCardScript 按 abilities[].trigger 选 ability → CanTriggerAbility（本卡 ability 级 acting/target/
//     board/multiCount 闸全缺省）→ AbilityLogic.PlayAbility 按 abilityLogic 顺序逐条。GSC45 = 单 ability 两 logic：先 ca100 再 ca50。
//   【ca100】AbilityLogic__PlayAbility.c:986-1037：重数 local_178 = multiplier(any→1) × furtherMultiplier(0→1) = 1；
//     每轮调用 AbilityLogic__GetCardToSummon（.c:2-282）取「本轮要造的卡列表」→ 对列表中每张调用 BattleManager.AddNewCardToHand。
//     本卡 unitsToSummon 有 4 个 id、summonAllTargets=0 ⇒ GetCardToSummon.c:191-208 走「unitsToSummon 非空且不整表全给」支：
//     BattleManager__GetRandomInt(manager, 0, 4) 恰好 1 次，取下标 → 返回只含那 1 张 raw 的列表（4 个 PPtr 的顺序就是下标序）。
//     收牌方：AddNewCardToHand 第 4 实参 = `*(char*)(card+0x40) != *(char*)(casterCard+0x10)`（isPlayer 取反）⇒ ca100 分支全程不读
//     playersAffected（truth 的 pa=20 是 SO 休眠值，⛔ 不当有效载荷）；本卡 isForEnemy=1 ⇒ 进施放者对手的手牌（owner=0→座位1；owner=1→座位0）。
//     ca100 分支只调 AddNewCardToHand 入队；实际落牌在协程 BattleManager._ResolveCreateHandCard_d__512__MoveNext.c：
//       :90-108 新卡 raw SpellType(+0x90)==0xe6(230) ⇒ Signal Raise + BroadcastSabotageCreated(GetHero(新卡isPlayer)) + DisplayEnemyCardInCenter；
//       :134-136 PlayerHand.AddCardNotDrawnToHand；:117 之后 BroadcastCardCreated。
//     PlayerHand._AddCardNotDrawnToHand_d__39__MoveNext.c:26-30/63-65：Count<MaxCardsInHand 才进手（SetupCardInHand），满手 ⇒ 新卡送墓地。
//   【ca50】AbilityLogic__PlayAbility.c:1377-1437：取本行 handBuff 实例；playersAffected==20 ⇒ BattleManager.AddHandEffect(…, 敌方手, …)；
//     PlayerHand__AddHandEffect.c:88-110 先把 HandEffect 收进 activeEffects（并给 cardEffect.doNotStack 置 1），:111-139 再遍历当前手牌
//     逐张 FilterMethods.CheckIfMeetsCriteria(card, handEffect.targetCriteria) 命中即 CardScript.AddEffect(card, cardEffect, -1)；
//     PlayerHand__SetupCardInHand.c:38/58 让之后进该方手牌的牌也吃同一批 activeEffects。
//   【顺序】先造 1 张 Sabotage 进敌方手牌，再挂「敌方手牌中 Sabotage 费用 +1」⇒ 刚造的 token 与敌方手里原有 Sabotage 都吃 +1，本场有效（until* 全 0）。
//
// ── 本引擎怎么落（复用既有唯一原语；不另造第二套）──────────────────────────────────────────────────────────────────────
//   · 入口 = `StructuredAbility_GatedTrait.RunTacticBodyOpsWithGatedTraitR2Owner`：R2 / W8-R3a / T9 / SAU52 / GOF31 全部未命中之后、旧正文链之前
//     追加一行 `if (TryExecuteStructuredGsc45Tactic(ctx, p, card, chosen)) return;`（唯一热文件改动，+1 物理行）。
//     命中 ⇒ 返回 true ⇒ PlayTacticBodyDeferred 不再调 RunTacticBodyOpsWithSpecialBuffOwner / 旧 ResolveOps：旧正文的 create + costmore 两 op 都不跑（无双发）。
//     未命中/漂移 ⇒ false（不触计数、不掷随机、不改状态）⇒ 整卡原样走旧正文链。
//   · 严格形状闸 `TryGetStructuredGsc45Plan`：白名单 id GSC45 + 运行时卡面（tactic/非单位/cost5/name/SpellType0）+ live truth
//     abilities.Length==1、ability canon==null 且头字段全默认、ability 级四组 criteria 缺席、logic.Length==2 且两条 canon 与逐格载荷全等；
//     再核运行时 trigger0 两行 (ab0,lg0,ca100,pa20)/(ab0,lg1,ca50,pa20)、运行时 abilitySummon(0,0) 四 id/顺序/isForEnemy=1/其余0、
//     运行时 abilityTargetCriteria(0,0)/(0,1) 全中性、运行时 abilityBuffs 唯一 ab0/lg1 handBuff(buffType2 costChange+1 pa20 … 准则 ta10/enemyUnits1/includeSpells1/spellType230)。
//   · ca100 = `RunCreateCardInHandRowOfEnchantment(ctx, owner, carrier, card, row0, chosen, chosen, by)`（B115 ca100 唯一行执行器：GetCardToSummon 支① → ctx.GetRandomInt(0,4) 一次 → ctx.NewInstance → AddCardToHandWithinLimit）。
//     carrier 仅用于该执行器的非空入参（支①不读它）⇒ 传 ctx.Players[owner].Warlord；无督军（极早合成夹具）⇒ 不认领、零计数回落旧链（不 new UnitState；A1990 守卫）。
//     该共享原语只做「取牌+进手/满手进墓+SetupCardInHand」，不含原版协程的造牌广播/成就计数/入手后 BroadcastCardCreated ⇒ 本 owner 在它返回后按
//     原版协程实际造出的那一份实例，调用**既有唯一口**补齐：SpellType==230 ⇒ BroadcastCreatedCardWithWarlordPreCall(CreatesSabotage, …, subjectSide=收牌方)
//     + ctx.Tally.AddSabotage(owner) + ctx.Emit(EvtKind.SabotageCreated, owner, -1, name, targetPlayer=收牌方, targetCardId=name)（同旧 DoCreate）；
//     真进手 / 满手溢出（made 取自杀牌堆尾）都调 BroadcastCardCreatedHandHops / BroadcastCardCreatedBoardHop（🆕 会话511 · d2bfix：
//     原版 `_ResolveCreateHandCard…MoveNext.c:114-128` state3 `:117 BroadcastCardCreated` **无条件**，溢出已 SendToCemetery 也发两跳；计数 `_b482Gsc45Created` 仍只记原语返的真进手数）。
//     ⚠️ 如实标边界：原版协程是「广播 → 进手 → BroadcastCardCreated」，B115 共享原语返回时已进手 ⇒ 本 owner 的广播/计数发生在落手**之后**（同一同步拍内），
//        监听 701 若读手牌张数会看到含新卡的敌方手牌（旧正文 DoCreate 是先广播后进手）。不改 B115 / DoCreate 以保其它 owner 零变化。
//   · ca50 = `RunHandBuffRowOfEnchantment(ctx, owner, carrier, card, row1, by)`（B115_W20 唯一 ca50 行执行器）：读 live card 的 CardDatabase.AbilityBuffsOf
//     唯一 handBuff 行 → AttachHandAbilityBuff(pa20 ⇒ side=1-owner) → 先登记 HandEffectRecords(Spec=…, Source="Underground Network", Expire=Never) → 再遍历该方
//     当前手牌逐张 HandCardMatchesAbilityBuff(TargetCriteriaEval.MatchesRawCard 同一 36 格) 命中 → ApplyAbilityBuffToHandCard(buffType2 changeCost:+1 → ctx.CostMods
//     钉 HandInstanceId=inst.Id, HandOf=side, Delta=+1, ExpireTurn=-1) 并把同一条记录挂到 inst.HandEffects。后进该方手牌的牌由既有 SetupCardInHand/HandEffectRegistry 补给。
//   · ⛔ 不改 EnchantmentExecutor_B115 / RuleCorePartial_B115W20 / EffectResolver / CardAbilityDispatch_B116 / RuleEngineTest / truth / 台账 / 旧 owner 表。
//   · ⛔ 不声称数值 fallback `EffectResolver.FireTriggerRowsByChosenAbility` 的 ca100 gap 被修：自然 PlayTactic 从不走那条数值兜底（B123_E1 A50 证 ops 空路只服务单位载体）；
//     本 owner 只在自然战术链接管。旧 B123_E1（ForTest 直调数值兜底 ca50）完全不动。
using System;
using System.Collections.Generic;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        internal const int Gsc45TriggerThisCardPlayed = 0;
        internal const int Gsc45CaCreateCardInHand = 100;
        internal const int Gsc45CaBuffHand = 50;
        internal const int Gsc45PaEnemy = 20;
        internal const int Gsc45SpellTypeSabotage = 230;
        internal const string Gsc45CardId = "GSC45";
        internal const string Gsc45CardName = "Underground Network";
        internal const string Gsc45EffectTextKey = "EffectUndergroudndNetwork";   // truth/engine 原拼写（EffectUndergroudndNetwork）

        internal static readonly string[] Gsc45SabotageTokenIds =
        {
            "7c666a04c1b9e8b4e9a96247e9fe115a",   // 0 Cult Propaganda   (cost 2)
            "334a32d196d46ed4387bf3740cce069b",   // 1 Improvised Barricade (cost 3)
            "68909cf02f472734ea391665e0d28e15",   // 2 Jammed Communications (cost 2)
            "a7bb23355a30d344e9d2decf976d91e1",   // 3 Poisoned Supplies (cost 2)
        };

        sealed class StructuredGsc45Row
        {
            public string CardId, Name;
            public int Cost, CardType;
            public string Ability0Canon, Logic00Canon, Logic01Canon;
        }

        sealed class StructuredGsc45Plan
        {
            public StructuredGsc45Row Row;
            public CardAbilitiesTruth.CardDto Truth;
            public CardAbilitiesTruth.AbilityDto Ability0;
            public CardAbilitiesTruth.LogicDto Logic00, Logic01;
            public CardDef.TriggerAbilityIndexSpec[] RowsTrigger0;
            public CardDef.AbilitySummonSpec Summon;
            public CardDatabase.AbilityBuffSpec HandBuff;
            public string CardId;
        }

        /// <summary>Edit-only readout for DATA assertions (never participates in gameplay decisions).</summary>
        public sealed class Gsc45Snapshot
        {
            public string CardId, Name, Ability0Canon, Logic00Canon, Logic01Canon;
            public int Cost, CardType;
            public string Token0, Token1, Token2, Token3;
        }

        // 真值快照：cards_truth.json live 实读经 GtCanonAbility/GtCanonLogic（同规则卡 wf_rulecard v0.4.0 · _tmp_view/s482_rulecard/GSC45.md:28-29）。
        static readonly StructuredGsc45Row[] _structuredGsc45Rows =
        {
            new StructuredGsc45Row
            {
                CardId = Gsc45CardId, Name = Gsc45CardName, Cost = 5, CardType = 20,
                Ability0Canon = null,
                Logic00Canon = "chosenAbility=100;playersAffected=20;summon=isForEnemy=1;unitsToSummon=[\"7c666a04c1b9e8b4e9a96247e9fe115a\",\"334a32d196d46ed4387bf3740cce069b\",\"68909cf02f472734ea391665e0d28e15\",\"a7bb23355a30d344e9d2decf976d91e1\"]",
                Logic01Canon = "chosenAbility=50;handBuff=cardEffect=buffType=2;costChange=1;effectText=\"EffectUndergroudndNetwork\";playersAffected=20;targetCriteria=enemyUnits=1;includeSpells=1;spellType=230;targetsAffected=10;playersAffected=20",
            },
        };

        internal static int _b482Gsc45Executions;
        internal static int _b482Gsc45Ca100Runs;
        internal static int _b482Gsc45HandBuffRuns;
        internal static int _b482Gsc45Created;
        internal static int _b482Gsc45HandBuffHits;
        internal static int _b482Gsc45DriftRejects;

        /// <summary>诊断读数：本 owner 在战术正文入口认领并跑完 GSC45 整卡（ability[0] 两行）的次数（只增；Reset 仅供断言）。</summary>
        public static int StructuredGsc45ExecutionsForTest { get { return _b482Gsc45Executions; } }
        /// <summary>诊断读数：调用 B115 ca100 唯一行执行器的次数。</summary>
        public static int StructuredGsc45Ca100RunsForTest { get { return _b482Gsc45Ca100Runs; } }
        /// <summary>诊断读数：调用 B115_W20 ca50 唯一行执行器的次数。</summary>
        public static int StructuredGsc45HandBuffRunsForTest { get { return _b482Gsc45HandBuffRuns; } }
        /// <summary>诊断读数：ca100 原语返回值「真进手」的累计张数（满手进墓不计）。</summary>
        public static int StructuredGsc45CreatedForTest { get { return _b482Gsc45Created; } }
        /// <summary>诊断读数：ca50 原语返回值「命中的当前手牌」累计张数。</summary>
        public static int StructuredGsc45HandBuffHitsForTest { get { return _b482Gsc45HandBuffHits; } }
        /// <summary>诊断读数：白名单 id 命中但 live truth / 运行时载荷形状漂移而被拒（整卡回落旧路）的累计次数。</summary>
        public static int StructuredGsc45DriftRejectsForTest { get { return _b482Gsc45DriftRejects; } }

        public static void ResetStructuredGsc45ForTest()
        {
            _b482Gsc45Executions = 0; _b482Gsc45Ca100Runs = 0; _b482Gsc45HandBuffRuns = 0;
            _b482Gsc45Created = 0; _b482Gsc45HandBuffHits = 0; _b482Gsc45DriftRejects = 0;
            _b482Gsc45DriftNoted.Clear();
        }

        static readonly HashSet<string> _b482Gsc45DriftNoted = new HashSet<string>(StringComparer.Ordinal);
        static void NoteStructuredGsc45Drift(string cardId, string why)
        {
            _b482Gsc45DriftRejects++;
            string key = (cardId ?? "?") + "|" + (why ?? "");
            if (_b482Gsc45DriftNoted.Add(key))
                UnityEngine.Debug.LogWarning("[B482-GSC45] 「" + (cardId ?? "?") + "」整卡形状与审计快照不符（" + why + "）⇒ 整卡回落旧正文路（⛔ 不半执行、不掷随机、不改状态）。");
        }

        static StructuredGsc45Row FindStructuredGsc45Row(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < _structuredGsc45Rows.Length; i++)
                if (string.Equals(_structuredGsc45Rows[i].CardId, id, StringComparison.Ordinal)) return _structuredGsc45Rows[i];
            return null;
        }

        public static Gsc45Snapshot[] StructuredGsc45SnapshotsForTest()
        {
            var arr = new Gsc45Snapshot[_structuredGsc45Rows.Length];
            for (int i = 0; i < _structuredGsc45Rows.Length; i++)
            {
                var w = _structuredGsc45Rows[i];
                arr[i] = new Gsc45Snapshot
                {
                    CardId = w.CardId, Name = w.Name, Cost = w.Cost, CardType = w.CardType,
                    Ability0Canon = w.Ability0Canon, Logic00Canon = w.Logic00Canon, Logic01Canon = w.Logic01Canon,
                    Token0 = Gsc45SabotageTokenIds[0], Token1 = Gsc45SabotageTokenIds[1], Token2 = Gsc45SabotageTokenIds[2], Token3 = Gsc45SabotageTokenIds[3],
                };
            }
            return arr;
        }

        public static string[] StructuredGsc45IdsForTest() { return new string[] { Gsc45CardId }; }

        // ── truth DTO 逐格判定（JsonUtility 会把缺席的嵌套 [Serializable] 物化成非 null 全零对象 ⇒ 一律按字段值判，⛔ 不用 != null 当存在）──

        static bool Gsc45ArrayEmpty(string[] a) { return a == null || a.Length == 0; }

        static bool Gsc45CountCriteriaNeutral(CardAbilitiesTruth.CountCriteriaDto c)
        {
            if (c == null) return true;
            if (!Gsc45ArrayEmpty(c.filterSpecificCards) || (c.excludeEnchantments != null && c.excludeEnchantments.Length > 0)) return false;
            return c.targetsAffected == 0 && c.friendlyUnits == 0 && c.enemyUnits == 0 && c.includeHero == 0 && c.includeMinions == 0
                && c.includeSpells == 0 && c.includeWhispers == 0 && c.includeWeapons == 0 && c.includeRemnants == 0 && c.includeHeroParts == 0
                && c.includeSelf == 0 && c.excludeNotSelf == 0 && c.excludeSimilarCards == 0 && c.excludeTargetted == 0
                && c.excludeFriendlyHero == 0 && c.excludeEnemyHero == 0 && c.chosenArmy == 0 && c.armyFilter == 0 && c.keywordFilter == 0
                && c.excludeRace == 0 && c.traitsFilter == 0 && c.conditionsFilter == 0 && c.excludeTrait == 0 && c.excludeCondition == 0
                && c.maxTargets == 0 && c.targetSelectMethod == 0 && c.attackFilter == 0 && c.attackFilterOption == 0
                && c.currentHealthFilter == 0 && c.currentHealthFilterOption == 0 && c.manaCostFilter == 0 && c.manaCostFilterOption == 0
                && c.rarityFilter == 0 && c.rarityFilterOption == 0 && c.spellType == 0 && c.selectFromChooseResolution == 0;
        }

        /// <summary>truth CriteriaDto 语义缺席：36 格全零/空 且 board 自有标量全零、countCriteria 缺席或全零。</summary>
        static bool Gsc45CriteriaAbsent(CardAbilitiesTruth.CriteriaDto c)
        {
            if (c == null) return true;
            if (!TruthCriteriaAbsent(c)) return false;
            if (c.playerTurn != 0 || c.countOptions != 0 || c.triggerIf != 0 || c.referenceValue != 0) return false;
            return Gsc45CountCriteriaNeutral(c.countCriteria);
        }

        /// <summary>truth handBuff.targetCriteria 精确形状：ta10 allFiltered，只选敌方手牌里的 Sabotage（enemyUnits=1 includeSpells=1 spellType=230），其余全 0/空。</summary>
        static bool Gsc45HandBuffCriteriaExact(CardAbilitiesTruth.CriteriaDto c)
        {
            if (c == null) return false;
            if (!Gsc45ArrayEmpty(c.filterSpecificCards) || (c.excludeEnchantments != null && c.excludeEnchantments.Length > 0)) return false;
            return c.targetsAffected == 10 && c.enemyUnits == 1 && c.includeSpells == 1 && c.spellType == Gsc45SpellTypeSabotage
                && c.friendlyUnits == 0 && c.includeHero == 0 && c.includeMinions == 0 && c.includeWhispers == 0 && c.includeWeapons == 0
                && c.includeRemnants == 0 && c.includeHeroParts == 0 && c.includeSelf == 0 && c.excludeNotSelf == 0 && c.excludeSimilarCards == 0
                && c.excludeTargetted == 0 && c.excludeFriendlyHero == 0 && c.excludeEnemyHero == 0 && c.chosenArmy == 0 && c.armyFilter == 0
                && c.keywordFilter == 0 && c.excludeRace == 0 && c.traitsFilter == 0 && c.conditionsFilter == 0 && c.excludeTrait == 0 && c.excludeCondition == 0
                && c.maxTargets == 0 && c.targetSelectMethod == 0 && c.attackFilter == 0 && c.attackFilterOption == 0
                && c.currentHealthFilter == 0 && c.currentHealthFilterOption == 0 && c.manaCostFilter == 0 && c.manaCostFilterOption == 0
                && c.rarityFilter == 0 && c.rarityFilterOption == 0 && c.selectFromChooseResolution == 0
                && c.playerTurn == 0 && c.countOptions == 0 && c.triggerIf == 0 && c.referenceValue == 0 && Gsc45CountCriteriaNeutral(c.countCriteria);
        }

        /// <summary>truth CardEffect 精确形状：buffType2 changeCost scope costChange=+1 effectText="EffectUndergroudndNetwork"，其余全 0/空/无附魔。</summary>
        static bool Gsc45BuffIsCostPlusOneNetwork(CardAbilitiesTruth.BuffDto b)
        {
            if (b == null) return false;
            bool enchantAbsent = b.enchantment == null || (b.enchantment.m_FileID == 0 && b.enchantment.m_PathID == 0);
            return enchantAbsent && b.triggerEnchantAnim == 0 && b.extrinsic == 0 && b.extrinsicVariable == 0
                && b.untilEndOfTurn == 0 && b.untilPlayerTurnStart == 0 && b.untilEnemyTurnStart == 0
                && b.untilFollowingPlayerTurnStart == 0 && b.untilNextAttack == 0
                && b.buffType == 2 && b.trait == 0 && b.traitValue == 0 && b.newRace == 0
                && b.meleeAttackChange == 0 && b.meleeAttackValueOptions == 0 && b.rangeAttackChange == 0 && b.rangeAttackValueOptions == 0
                && b.armourChange == 0 && b.armourValueOptions == 0 && b.healthChange == 0 && b.healthValueOptions == 0
                && b.costChange == 1 && b.costValueOptions == 0 && b.randomValueChange == 0
                && b.permanentBuff == 0 && b.doNotStack == 0 && b.markOfChaosType == 0 && b.daemonHostType == 0 && b.mutationType == 0
                && string.IsNullOrEmpty(b.effectName) && string.Equals(b.effectText, Gsc45EffectTextKey, StringComparison.Ordinal);
        }

        /// <summary>truth handBuff 精确形状：cardEffect=changeCost+1/effectText；playersAffected=20(Enemy)；limitedUses=numberOfUses=0；targetCriteria=enemy Sabotage(230) allFiltered。</summary>
        static bool Gsc45HandBuffExact(CardAbilitiesTruth.HandBuffDto h)
        {
            if (h == null) return false;
            if (h.playersAffected != Gsc45PaEnemy || h.limitedUses != 0 || h.numberOfUses != 0) return false;
            if (!Gsc45BuffIsCostPlusOneNetwork(h.cardEffect)) return false;
            return Gsc45HandBuffCriteriaExact(h.targetCriteria);
        }

        static bool Gsc45TruthSummonNeutral(CardAbilitiesTruth.SummonDto sm) { return PilotTruthSummonNeutral(sm); }

        /// <summary>truth summon 精确形状（ca100）：4 个 token id 按 truth 顺序；isForEnemy=1；其余 summon 旗标全 0。</summary>
        static bool Gsc45SummonExact(CardAbilitiesTruth.SummonDto sm)
        {
            if (sm == null) return false;
            if (sm.isForEnemy != 1 || sm.createAtPos != 0 || sm.moveToPos != 0 || sm.summonAllTargets != 0) return false;
            if (sm.chooseCardInPlay != 0 || sm.keepEffects != 0 || sm.shouldRemoveFromCemetery != 0) return false;
            var ids = sm.unitsToSummon;
            if (ids == null || ids.Length != 4) return false;
            for (int i = 0; i < 4; i++) if (!string.Equals(ids[i], Gsc45SabotageTokenIds[i], StringComparison.Ordinal)) return false;
            return true;
        }

        /// <summary>该行不消费的旁块必须中性：ca100 行要求 handBuff 中性（summon 另由 Gsc45SummonExact 精确核，不在此判中性）；ca50 行要求 summon 中性（handBuff 另由 Gsc45HandBuffExact 精确核）。</summary>
        static bool Gsc45OtherBlocksNeutral(CardAbilitiesTruth.LogicDto lg, bool checkHandBuff, bool checkSummon)
        {
            if (lg == null) return false;
            if (!PilotTruthDamageNeutral(lg.damage) || !PilotTruthHealNeutral(lg.heal) || !PilotTruthBuffNeutral(lg.buff)
                || !PilotTruthManaNeutral(lg.manaBuff)) return false;
            if (checkHandBuff && !PilotTruthHandBuffNeutral(lg.handBuff)) return false;
            return !checkSummon || Gsc45TruthSummonNeutral(lg.summon);
        }

        // ── 运行时 36 格 / 附魔旁表 / abilitySummon 逐格判定 ──

        static bool Gsc45RuntimeCriteriaNeutral(CardDef.CountSetSpec s)
        {
            if (s == null) return true;      // 缺席 = 全默认（truth 本行无 targetCriteria）
            if (!Gsc45ArrayEmpty(s.FilterSpecificCardIds) || (s.ExcludeEnchantmentIds != null && s.ExcludeEnchantmentIds.Length > 0)) return false;
            return s.TargetsAffected == 0 && s.FriendlyUnits == 0 && s.EnemyUnits == 0 && s.IncludeHero == 0 && s.IncludeMinions == 0
                && s.IncludeRemnants == 0 && s.IncludeSpells == 0 && s.IncludeWhispers == 0 && s.IncludeWeapons == 0 && s.IncludeHeroParts == 0
                && s.IncludeSelf == 0 && s.ExcludeNotSelf == 0 && s.ExcludeSimilarCards == 0 && s.ExcludeTargetted == 0
                && s.ExcludeFriendlyHero == 0 && s.ExcludeEnemyHero == 0 && s.ExcludeRace == 0 && s.KeywordFilter == 0 && s.TraitsFilter == 0 && s.ExcludeTrait == 0
                && s.ChosenArmy == 0 && s.ArmyFilter == 0 && s.MaxTargets == 0 && s.TargetSelectMethod == 0
                && s.AttackFilter == 0 && s.AttackFilterOption == 0 && s.CurrentHealthFilter == 0 && s.CurrentHealthFilterOption == 0
                && s.ManaCostFilter == 0 && s.ManaCostFilterOption == 0 && s.RarityFilter == 0 && s.RarityFilterOption == 0 && s.SpellType == 0
                && s.SelectFromChooseResolution == 0;
        }

        static bool Gsc45RuntimeSummonExact(CardDef.AbilitySummonSpec s)
        {
            if (s == null || s.Ab != 0 || s.Lg != 0) return false;
            if (s.IsForEnemy != 1 || s.CreateAtPos != 0 || s.MoveToPos != 0 || s.SummonAllTargets != 0) return false;
            if (s.ChooseCardInPlay != 0 || s.KeepEffects != 0 || s.ShouldRemoveFromCemetery != 0) return false;
            var ids = s.UnitsToSummon;
            if (ids == null || ids.Length != 4) return false;
            for (int i = 0; i < 4; i++) if (!string.Equals(ids[i], Gsc45SabotageTokenIds[i], StringComparison.Ordinal)) return false;
            return true;
        }

        /// <summary>运行时 abilityBuffs（live card 旁表）唯一 handBuff 行：ab0/lg1 · buffType2 changeCost+1 · pa20 · limitedUses/numberOfUses 0 · 其余增量/时限全 0 · criteria ta10 enemyUnits1 includeSpells1 spellType230。</summary>
        static bool Gsc45RuntimeHandBuffExact(CardDatabase.AbilityBuffSpec b)
        {
            if (b == null) return false;
            if (b.Ab != 0 || b.Lg != 1 || !b.IsHandBuff) return false;
            if (b.BuffType != 2 || b.CostChange != 1 || b.CostValueOptions != 0) return false;
            if (b.PlayersAffected != Gsc45PaEnemy || b.LimitedUses != 0 || b.NumberOfUses != 0) return false;
            if (b.Trait != 0 || b.TraitValue != 0 || b.NewRace != 0 || b.MeleeAttackChange != 0 || b.MeleeAttackValueOptions != 0
                || b.RangeAttackChange != 0 || b.RangeAttackValueOptions != 0 || b.ArmourChange != 0 || b.ArmourValueOptions != 0
                || b.HealthChange != 0 || b.HealthValueOptions != 0 || b.RandomValueChange != 0 || b.PermanentBuff != 0 || b.DoNotStack != 0
                || b.MarkOfChaosType != 0 || b.DaemonHostType != 0 || b.MutationType != 0 || b.Extrinsic != 0 || b.ExtrinsicVariable != 0
                || b.UntilEndOfTurn != 0 || b.UntilPlayerTurnStart != 0 || b.UntilEnemyTurnStart != 0 || b.UntilFollowingPlayerTurnStart != 0 || b.UntilNextAttack != 0) return false;
            if (b.EnchantmentPathId != 0 || !string.IsNullOrEmpty(b.EnchantmentId)) return false;
            var c = b.Criteria;
            if (c == null) return false;
            if (!Gsc45ArrayEmpty(c.FilterSpecificCardIds) || (c.ExcludeEnchantmentIds != null && c.ExcludeEnchantmentIds.Length > 0)) return false;
            return c.TargetsAffected == 10 && c.EnemyUnits == 1 && c.IncludeSpells == 1 && c.SpellType == Gsc45SpellTypeSabotage
                && c.FriendlyUnits == 0 && c.IncludeHero == 0 && c.IncludeMinions == 0 && c.IncludeWhispers == 0 && c.IncludeWeapons == 0
                && c.IncludeRemnants == 0 && c.IncludeHeroParts == 0 && c.IncludeSelf == 0 && c.ExcludeNotSelf == 0 && c.ExcludeSimilarCards == 0
                && c.ExcludeTargetted == 0 && c.ExcludeFriendlyHero == 0 && c.ExcludeEnemyHero == 0 && c.ExcludeRace == 0 && c.KeywordFilter == 0 && c.TraitsFilter == 0
                && c.ExcludeTrait == 0 && c.ChosenArmy == 0 && c.ArmyFilter == 0 && c.MaxTargets == 0 && c.TargetSelectMethod == 0
                && c.AttackFilter == 0 && c.AttackFilterOption == 0 && c.CurrentHealthFilter == 0 && c.CurrentHealthFilterOption == 0
                && c.ManaCostFilter == 0 && c.ManaCostFilterOption == 0 && c.RarityFilter == 0 && c.RarityFilterOption == 0 && c.SelectFromChooseResolution == 0;
        }

        /// <summary>严格形状闸：白名单 id + 运行时卡面 + live truth 整卡 canon/显式逐格 + 运行时 trigger0 两行 / abilitySummon / 36 格 / abilityBuffs。任一不符 ⇒ false ⇒ 整卡回落旧路。不读局面、不触计数、不掷随机。</summary>
        static bool TryGetStructuredGsc45Plan(CardDef card, out StructuredGsc45Plan plan)
        {
            plan = null;
            if (card == null || string.IsNullOrEmpty(card.Id)) return false;
            var w = FindStructuredGsc45Row(card.Id);
            if (w == null) return false;
            if (card.CardType != w.CardType || card.IsUnit || card.Cost != w.Cost || !string.Equals(card.Name, w.Name, StringComparison.Ordinal) || card.SpellType != 0)
            { NoteStructuredGsc45Drift(card.Id, "运行时卡面漂移 cardType=" + card.CardType + " isUnit=" + card.IsUnit + " cost=" + card.Cost + " name=" + (card.Name ?? "null") + " spellType=" + card.SpellType); return false; }

            var tc = CardAbilitiesTruth.Find(w.CardId);
            if (tc == null || tc.abilities == null || tc.abilities.Length != 1) { NoteStructuredGsc45Drift(card.Id, "truth 缺卡或 abilities 数≠1"); return false; }
            if (!string.Equals(tc.name, w.Name, StringComparison.Ordinal) || tc.cardType != w.CardType || tc.keyword != 0 || tc.targeted != 0
                || tc.hasActiveAbility != 0 || tc.hasAlternativeAbility != 0 || tc.maxTargets != 0 || (tc.cardTraits != null && tc.cardTraits.Length > 0))
            { NoteStructuredGsc45Drift(card.Id, "truth 卡级字段漂移 name=" + (tc.name ?? "null") + " cardType=" + tc.cardType + " keyword=" + tc.keyword + " targeted=" + tc.targeted); return false; }

            var ab0 = tc.abilities[0];
            if (ab0 == null || ab0.logic == null || ab0.logic.Length != 2) { NoteStructuredGsc45Drift(card.Id, "truth ability[0] 不是两 logic"); return false; }
            if (!string.Equals(GtCanonAbility(ab0), w.Ability0Canon, StringComparison.Ordinal)) { NoteStructuredGsc45Drift(card.Id, "ability[0] canonical 漂移 live=[" + (GtCanonAbility(ab0) ?? "null") + "]"); return false; }
            if (ab0.trigger != Gsc45TriggerThisCardPlayed || ab0.triggerValue != 0 || ab0.priority != 0 || ab0.abilityContext != 0 || ab0.randomAbilityChoice != 0)
            { NoteStructuredGsc45Drift(card.Id, "ability[0] 头字段非默认"); return false; }
            if (!Gsc45CriteriaAbsent(ab0.actingCardCriteria) || !Gsc45CriteriaAbsent(ab0.targetCriteria) || !Gsc45CriteriaAbsent(ab0.boardCriteria) || !Gsc45CriteriaAbsent(ab0.multiCountCriteria))
            { NoteStructuredGsc45Drift(card.Id, "ability[0] 级 criteria 非缺席"); return false; }

            var lg00 = ab0.logic[0]; var lg01 = ab0.logic[1];
            if (lg00 == null || lg01 == null) { NoteStructuredGsc45Drift(card.Id, "ability[0].logic 空"); return false; }

            // ---- logic[0]：ca100 createCardInHand ----
            if (!string.Equals(GtCanonLogic(lg00), w.Logic00Canon, StringComparison.Ordinal)) { NoteStructuredGsc45Drift(card.Id, "logic[0][0] canonical 漂移 live=[" + (GtCanonLogic(lg00) ?? "null") + "]"); return false; }
            if (lg00.chosenAbility != Gsc45CaCreateCardInHand || lg00.playersAffected != Gsc45PaEnemy || lg00.furtherMultiplier != 0 || lg00.chanceOfHappening != 0 || lg00.checkIfCasterInPlay != 0)
            { NoteStructuredGsc45Drift(card.Id, "logic[0][0] ca/pa/fm/chance/check 非快照"); return false; }
            if (!Gsc45CriteriaAbsent(lg00.targetCriteria) || !Gsc45CriteriaAbsent(lg00.multiplier) || !Gsc45OtherBlocksNeutral(lg00, true, false))
            { NoteStructuredGsc45Drift(card.Id, "logic[0][0] targetCriteria/multiplier 或旁块非中性"); return false; }
            if (!Gsc45SummonExact(lg00.summon)) { NoteStructuredGsc45Drift(card.Id, "logic[0][0] summon 不是 4-token unitsToSummon + isForEnemy=1 快照"); return false; }

            // ---- logic[1]：ca50 buffHand ----
            if (!string.Equals(GtCanonLogic(lg01), w.Logic01Canon, StringComparison.Ordinal)) { NoteStructuredGsc45Drift(card.Id, "logic[0][1] canonical 漂移 live=[" + (GtCanonLogic(lg01) ?? "null") + "]"); return false; }
            if (lg01.chosenAbility != Gsc45CaBuffHand || lg01.playersAffected != Gsc45PaEnemy || lg01.furtherMultiplier != 0 || lg01.chanceOfHappening != 0 || lg01.checkIfCasterInPlay != 0)
            { NoteStructuredGsc45Drift(card.Id, "logic[0][1] ca/pa/fm/chance/check 非快照"); return false; }
            if (!Gsc45CriteriaAbsent(lg01.targetCriteria) || !Gsc45CriteriaAbsent(lg01.multiplier) || !Gsc45OtherBlocksNeutral(lg01, false, true))
            { NoteStructuredGsc45Drift(card.Id, "logic[0][1] targetCriteria/multiplier 或旁块非中性"); return false; }
            if (!Gsc45HandBuffExact(lg01.handBuff)) { NoteStructuredGsc45Drift(card.Id, "logic[0][1] handBuff 不是 changeCost+1/EffectUndergroudndNetwork/pa20/enemy Sabotage(230) 快照"); return false; }

            // ---- 运行时卡表（普通卡 v50；Ta/Fm/Mult 对普通卡恒 -1，⛔ 不当 truth 读）----
            var rows0 = card.TriggerAbilityRowsOf(Gsc45TriggerThisCardPlayed);
            if (rows0 == null || rows0.Length != 2) { NoteStructuredGsc45Drift(card.Id, "运行时 trigger0 行数≠2 rows=" + (rows0 == null ? "null" : rows0.Length.ToString())); return false; }
            var r00 = rows0[0]; var r01 = rows0[1];
            if (r00 == null || r01 == null
                || r00.Ab != 0 || r00.Lg != 0 || r00.Trigger != 0 || r00.TriggerValue != 0 || r00.Ca != Gsc45CaCreateCardInHand || r00.Pa != Gsc45PaEnemy
                || r01.Ab != 0 || r01.Lg != 1 || r01.Trigger != 0 || r01.TriggerValue != 0 || r01.Ca != Gsc45CaBuffHand || r01.Pa != Gsc45PaEnemy)
            { NoteStructuredGsc45Drift(card.Id, "运行时 trigger0 行不是 (ab0,lg0,ca100,pa20)/(ab0,lg1,ca50,pa20)"); return false; }
            if (!Gsc45RuntimeCriteriaNeutral(card.AbilityTargetCriteriaAt(0, 0)) || !Gsc45RuntimeCriteriaNeutral(card.AbilityTargetCriteriaAt(0, 1)))
            { NoteStructuredGsc45Drift(card.Id, "运行时 abilityTargetCriteria(0,0)/(0,1) 36 格不是全中性"); return false; }
            var cond0 = card.AbilityTargetConditionAt(0, 0); var cond1 = card.AbilityTargetConditionAt(0, 1);
            if ((cond0 != null && (cond0.Condition != 0 || cond0.Exclude)) || (cond1 != null && (cond1.Condition != 0 || cond1.Exclude)))
            { NoteStructuredGsc45Drift(card.Id, "运行时 abilityTargetCondition 非缺席"); return false; }
            var sum = card.AbilitySummonAt(0, 0);
            if (!Gsc45RuntimeSummonExact(sum)) { NoteStructuredGsc45Drift(card.Id, "运行时 abilitySummon(0,0) 不是 4-token/isForEnemy=1 快照"); return false; }
            var buffs = CardDatabase.AbilityBuffsOf(card);
            if (buffs == null) { NoteStructuredGsc45Drift(card.Id, "运行时 abilityBuffs 列缺失(未知)"); return false; }
            if (buffs.Count != 1 || !Gsc45RuntimeHandBuffExact(buffs[0]))
            { NoteStructuredGsc45Drift(card.Id, "运行时 abilityBuffs 不是唯一 ab0/lg1 handBuff(changeCost+1/pa20/Sabotage230) 快照 count=" + buffs.Count); return false; }

            plan = new StructuredGsc45Plan
            {
                Row = w, Truth = tc, Ability0 = ab0, Logic00 = lg00, Logic01 = lg01, RowsTrigger0 = rows0,
                Summon = sum, HandBuff = buffs[0], CardId = card.Id,
            };
            return true;
        }

        internal static bool StructuredGsc45OwnsTactic(CardDef card)
        {
            StructuredGsc45Plan p;
            return TryGetStructuredGsc45Plan(card, out p);
        }

        public static bool StructuredGsc45OwnsTacticForTest(CardDef card) { return StructuredGsc45OwnsTactic(card); }

        /// <summary>战术正文最外层分叉里被询问（唯一生产入口）；命中 ⇒ 整卡 GSC45（ca100→ca50）由本 owner 跑完并返回 true（旧正文 ops 不跑）；未命中/漂移 ⇒ false 原样下落旧路。</summary>
        internal static bool TryExecuteStructuredGsc45Tactic(BattleContext ctx, int owner, CardDef card, UnitState chosen)
        {
            if (ctx == null || card == null || owner < 0 || owner > 1 || ctx.Players == null || ctx.Players.Length <= owner) return false;
            StructuredGsc45Plan plan;
            if (!TryGetStructuredGsc45Plan(card, out plan)) return false;

            // 共用原语的 carrier 形参：ca100 的支①（unitsToSummon 非空且不整表全给）不读 carrier；战术没有 UnitState ⇒ 借本座督军作非空句柄。
            // 会话482 主对话：原来无督军时 new UnitState 临时壳会被 A1990「没有清单外的新单位落地入口」守卫拦下（新增宿主方法不得 new UnitState）；
            // 改为无督军（只在极早合成夹具）直接不认领、零计数，原样回落旧链。生产每局双方必有督军，不受影响。
            var carrier = ctx.Players[owner] != null ? ctx.Players[owner].Warlord : null;
            if (carrier == null) return false;

            _b482Gsc45Executions++;
            string by = "B482·GSC45·" + card.Id;

            // truth 两行（ab0/lg0 ca100 pa20；ab0/lg1 ca50 pa20）。Fm=0（原版 furtherMultiplier 0 缺省不放大）、Mult=0（any ⇒ repeats=1）、Ta=-1（普通卡不读）。
            var row0 = new CardDef.TriggerAbilityIndexSpec { Ab = 0, Lg = 0, Trigger = Gsc45TriggerThisCardPlayed, TriggerValue = 0, Ca = Gsc45CaCreateCardInHand, Pa = Gsc45PaEnemy, Fm = 0, Mult = 0, Ta = -1 };
            var row1 = new CardDef.TriggerAbilityIndexSpec { Ab = 0, Lg = 1, Trigger = Gsc45TriggerThisCardPlayed, TriggerValue = 0, Ca = Gsc45CaBuffHand, Pa = Gsc45PaEnemy, Fm = 0, Mult = 0, Ta = -1 };

            int side = 1 - owner;                        // isForEnemy=1：进施放者对手的手牌（原版 AddNewCardToHand 的 isPlayer 取反；不读 truth pa）
            var foe = ctx.Players[side];

            // ── 第 1 行：ca100 createCardInHand（唯一原语：B115 行执行器）──
            int handBefore = foe != null ? foe.Hand.Count : 0;
            int discardBefore = foe != null ? foe.Discard.Count : 0;
            _b482Gsc45Ca100Runs++;
            int created = RunCreateCardInHandRowOfEnchantment(ctx, owner, carrier, card, row0, chosen, chosen, by);
            _b482Gsc45Created += created;

            // 找出原语实际造出的那一份实例（真进手 ⇒ 手牌尾；满手 ⇒ AddCardToHandWithinLimit 送进收牌方弃牌尾），补齐原版协程的造牌广播/计数（既有唯一口，同 DoCreate）。
            CardInstance made = null; bool landedInHand = false;
            if (foe != null)
            {
                if (created > 0 && foe.Hand.Count > handBefore && foe.Hand[foe.Hand.Count - 1] != null) { made = foe.Hand[foe.Hand.Count - 1]; landedInHand = true; }
                else if (foe.Discard.Count > discardBefore && foe.Discard[foe.Discard.Count - 1] != null) { made = foe.Discard[foe.Discard.Count - 1]; }
            }
            if (made != null && made.Card != null)
            {
                if (made.Card.SpellType == Gsc45SpellTypeSabotage)
                {
                    BroadcastCreatedCardWithWarlordPreCall(ctx, WhenEventKind.CreatesSabotage, owner, made.Card, by, side);
                    ctx.Tally.AddSabotage(owner);
                    ctx.Emit(EvtKind.SabotageCreated, owner, -1, made.Card.Name, targetPlayer: side, targetCardId: made.Card.Name);
                }
                // 🆕 会话511 · d2bfix：原版 state3 `:117 BroadcastCardCreated(manager, card)` 无条件 — 真进手 / 满手溢出（已进收牌方弃牌堆）都发两跳。
                // 与 LineA.CreateFixed / D2a / D2b 同口径；SpellType==230 的破坏预广播仍在其前（原版 state1 在进手之前）。
                BroadcastCardCreatedHandHops(ctx, made);
                BroadcastCardCreatedBoardHop(ctx, made);
            }

            // ── 第 2 行：ca50 buffHand（唯一原语：B115_W20 行执行器；先登记 HandEffectRecords、再贴当前敌方手牌、后进手牌由 SetupCardInHand 补给）──
            _b482Gsc45HandBuffRuns++;
            int hits = RunHandBuffRowOfEnchantment(ctx, owner, carrier, card, row1, by);
            _b482Gsc45HandBuffHits += hits;

            ctx.Log($"{by}：整卡结构化（原版 trigger0 ability[0] 按序两行）⇒ ca100 造出 {created} 张 Sabotage 进座位{side}手牌（isForEnemy=1；GetRandomInt(0,4) 一次）"
                  + $" → ca50 buffHand 命中座位{side}手牌 {hits} 张费用 +1（playersAffected=20；本场有效）；旧正文 ResolveOps 不跑");
            return true;
        }
    }
}
