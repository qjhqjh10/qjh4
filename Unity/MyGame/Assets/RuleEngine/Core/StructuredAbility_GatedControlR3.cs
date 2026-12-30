// StructuredAbility_GatedControlR3.cs — 会话 479 · W8-R3a「B05 带闸控场」结构化 owner（3 行 / 3 卡）
//
// ── 范围（只认下面三行；任何漂移/非本表/闸判不了一律整条交回旧路，⛔ 不半执行）─────────────────────────────
//   BL50 Execution   tactic : trigger 0 ThisCardPlayed → ca110 destroy；死因 Tactic(30)
//       truth: ability { trigger:0, targetCriteria:{targetsAffected:30} }
//              logic[0] { chosenAbility:110, targetCriteria:{targetsAffected:30, conditionsFilter:40} }
//       「Destroy a damaged enemy troop」。
//   GSC25 Sanctus    unit ambush(670) → ca110 destroy；死因 Unknown(0)；acting = carrier
//       truth: ability { trigger:670, abilityContext:40 }
//              logic[0] { chosenAbility:110, targetCriteria:{ta10, enemyUnits:1, includeMinions:1, conditionsFilter:220, excludeCondition:1, maxTargets:1} }
//       「Destroy a random enemy troop」：敌方、仅随从（includeHero 省略=0、includeRemnants 省略=0）、不在将死态、随机 1 个。
//   TL17 Deathleaper unit strike(580) → ca130 stun
//       truth: ability { trigger:580, abilityContext:40 }
//              logic[0] { chosenAbility:130, targetCriteria:{ta10, enemyUnits:1, includeHero:1, includeMinions:1,
//                                                              traitsFilter:100, excludeTrait:1, conditionsFilter:220, excludeCondition:1, maxTargets:1} }
//       「Stun a random enemy」：敌方督军或随从、当前不带 stun(100)、不在将死态、随机 1 个。
//
// ── 原版第一权威（本轮实读；G=d:/2/tools/decomp_full · I=d:/2/tools/cpp2il/out_il2csharp/Assembly-CSharp）──────
//   · 闸：RawCardScript.TriggerAbilities → CardAbility.CanTriggerAbility（I CardAbility.cs:30-166）→ 本引擎唯一只读实现
//     TruthAbilityGate.Evaluate。GSC25/TL17 的闸 = abilityContext 40 InPlayOrDying（非 skip 表）；BL50 trigger0 在 skip 表内，
//     唯一闸 = ability.targetCriteria ta30：原始对象 targetCard 身份比对（FilterMethods.CheckIfMeetsCriteria.c:76-94）。
//   · BL50 的 conditionsFilter=40（damaged）在哪里生效（核实结论，⛔ 不硬塞进 PlayAbility）：
//       - RawCardScript.IsValidTarget（I RawCardScript.cs:2167-2206）末句 = CheckIfMeetsCriteria(thisCard, target, target, **this.cardTargetCriteria**)；
//         BattleManager.IsValidSpellTarget（I :23869-23930）先过 IsInPlay / 己方回合 / targeted / 潜行·ward·camo，再调 IsValidTarget。
//       - 原版 SO 投影（cards_engine.json BL50）cardTargetCriteriaSet = { ta10, enemyUnits:1, includeMinions:1, traitsFilter:310, excludeTrait:1 }，
//         unitConditions 两条 cond40 damaged（role=cardtarget / role=target）。
//       ⇒ cond40 是**点选派牌时**的合法目标筛（本引擎现成 EffectResolver.CanPlayTactic → IsLegalPick → ApplyTargetFilters(structuredCondition cond40)
//         + ApplyCardTargetCriteriaFilter，:2058-2125 / :21269-21377）；PlayAbility 的 ca110 只对 GetTargets(logic.targetCriteria ta30) 给出的
//         targetCard 执行 DestroyUnit，不再复验 cond40（targetCard 在 GetTargets.c ta30 支原样返回）。本 owner 只在正文队列体里接管，
//         点选闸仍由同一真实入口 PlayTacticCore→CanPlayTactic 先判；⛔ 不在执行体里另加原版没有的第二次受伤复验。
//       - TruthAbilityGate 对 BL50 只评 ability.targetCriteria（ta30 ⇒ 候选=chosen、targetCard=chosen）；chosen==null ⇒ Unsupported（缺判定输入）。
//   · ca110：AbilityLogic.PlayAbility ca110 支逐目标：actingCard 为 tactic ⇒ cardEffect1=30；单位且 trigger∉{50,60} ⇒ 0；
//     HasCurrentTrait(invulnerable 310) 跳过；否则 DestroyUnit 直接置死（不经伤害/护甲/幸存者）。全部复用 W6 既有 CtlDestroyDeathType /
//     RunCtlDestroy → CtlResolveTargets + CtlDestroyOne（同一批原语，不另写规则）。
//   · ca130：AbilityLogic.PlayAbility ca130 → AddStun → CardScript.Stun（IsUnit/InPlay/unstunnable 免疫/AddTraitSilently(100)/重施加广播）。
//     复用 W6 RunCtlStun → CtlResolveTargets + CtlStunOne。
//   · ta10 目标解算：复用 W6 CtlResolveTargets → B02 波3 ResolveStructuredDamageHealWave3Targets（TargetCriteriaEval.Matches 36 格 +
//     ConditionsFilter/ExcludeCondition → ConditionEval + PlayOrder 池序 + maxTargets=1 selectMethod=0 随机 ctx.GetRandomInt）。
//     本轮复核：Wave3 解析器的 set 取 `plan.Logic.targetCriteria` 经 EnvActingCriteriaFromTruth 全量映射（含 traitsFilter/excludeTrait/keywordFilter/
//     excludeRace），⇒ TL17 的 traitsFilter=100 + excludeTrait=1 真生效；W6 私有 CtlAsWave3ResolverView 的 Row 投影不含这两格，本文件不改 W6 原表/原投影，
//     而是在给 W6 的适配视图（Gcr3AsControlPlan）里把全部快照格填满；若日后 Wave3 解析器开始读 Row.TraitsFilter 亦已齐备。
//
// ── 与既有 owner 的边界 ──────────────────────────────────────────────────────────────────────────────
//   · 自有行快照 `_structuredGatedControlR3Rows`、自有计数、自有日志前缀「结构化W8R3·」/漂移告警「[B479-GCR3]」。
//   · ⛔ 不动 W6 `_structuredControlRows` / `TryGetStructuredControlPlan` / `B477_Control_Assert` 负例名单；W6 `StructuredControlExecutionsForTest` 不计本族。
//   · ⛔ 不动 R1/R2 `_structuredGatedTraitRows` / `_structuredGatedTraitR2Rows`；关键词链 R1 先问，未命中再由 Pilot 问本族；
//     战术链 R2 wrapper 未命中后先问本族，再转回 SpecialBuff→…→旧路。
//   · 仅 R3b 四行（trigger50 UnitAttack：GOF65/GOF78/TL11/EC2）不在本表；本轮只读审计，未接。
using System;
using System.Collections.Generic;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        /// <summary>一行已审计的 W8-R3a 带闸控场 truth 形状快照（值机读自 cards_truth.json；canon 串为 GtCanonAbility/GtCanonLogic 同算法输出）。</summary>
        sealed class StructuredGatedControlR3Row
        {
            public string CardId, Name, Lane, Keyword;
            /// <summary>关键词兵种的原版 DefinedTrait 号（ambush 1200 / strike 1110）；战术行 0。</summary>
            public int KeywordTrait;
            /// <summary>truth.cardType（0 unit / 20 tactic）。</summary>
            public int CardType;
            public int TriggerNumber, AbilityContext, Ca, Pa, LogicTa;
            /// <summary>logic[0].targetCriteria 非零格快照；未列出的格必须全 0、两张引用表必须空。</summary>
            public int FriendlyUnits, EnemyUnits, IncludeHero, IncludeMinions, IncludeRemnants;
            public int TraitsFilter, ConditionsFilter, ExcludeTrait, ExcludeCondition, MaxTargets, TargetSelectMethod;
            public string GateCanon, LogicCanon;
        }

        sealed class StructuredGatedControlR3Plan
        {
            public StructuredGatedControlR3Row Row;
            public CardAbilitiesTruth.AbilityDto Ability;
            public CardAbilitiesTruth.LogicDto Logic;
            public CardDef Card;
            public string CardId, Keyword;
            public bool TacticLane;
            public int TriggerNumber, Ca, Pa, LogicTa;
        }

        /// <summary>Editor 只读快照（DATA 断言对账用）。</summary>
        public sealed class GatedControlR3Snapshot
        {
            public string CardId, Name, Lane, Keyword, GateCanon, LogicCanon;
            public int KeywordTrait, CardType, TriggerNumber, AbilityContext, Ca, Pa, LogicTa;
            public int FriendlyUnits, EnemyUnits, IncludeHero, IncludeMinions, IncludeRemnants;
            public int TraitsFilter, ConditionsFilter, ExcludeTrait, ExcludeCondition, MaxTargets, TargetSelectMethod;
        }

        static StructuredGatedControlR3Row Gcr3Row(string id, string name, string lane, string keyword, int keywordTrait, int cardType,
            int trigger, int abilityContext, int ca, int logicTa,
            int friendly = 0, int enemy = 0, int hero = 0, int minions = 0, int remnants = 0, int traits = 0, int cond = 0,
            int exTrait = 0, int exCond = 0, int maxTargets = 0, int selectMethod = 0, string gateCanon = null, string logicCanon = null)
        {
            return new StructuredGatedControlR3Row
            {
                CardId = id, Name = name, Lane = lane, Keyword = keyword, KeywordTrait = keywordTrait, CardType = cardType,
                TriggerNumber = trigger, AbilityContext = abilityContext, Ca = ca, Pa = 0, LogicTa = logicTa,
                FriendlyUnits = friendly, EnemyUnits = enemy, IncludeHero = hero, IncludeMinions = minions, IncludeRemnants = remnants,
                TraitsFilter = traits, ConditionsFilter = cond, ExcludeTrait = exTrait, ExcludeCondition = exCond,
                MaxTargets = maxTargets, TargetSelectMethod = selectMethod, GateCanon = gateCanon, LogicCanon = logicCanon,
            };
        }

        /// <summary>W8-R3a 三行白名单（顺序固定；truth sha1 280ec672a5f9c73890d97d660a9775ce65ee6c53 现读）。</summary>
        static readonly StructuredGatedControlR3Row[] _structuredGatedControlR3Rows =
        {
            Gcr3Row("BL50", "Execution", "tactic", null, 0, 20, 0, 0, 110, 30,
                cond: 40,
                gateCanon: "targetCriteria=targetsAffected=30",
                logicCanon: "chosenAbility=110;targetCriteria=conditionsFilter=40;targetsAffected=30"),
            Gcr3Row("GSC25", "Sanctus", "kw", "ambush", 1200, 0, 670, 40, 110, 10,
                enemy: 1, minions: 1, cond: 220, exCond: 1, maxTargets: 1,
                gateCanon: "abilityContext=40;trigger=670",
                logicCanon: "chosenAbility=110;targetCriteria=conditionsFilter=220;enemyUnits=1;excludeCondition=1;includeMinions=1;maxTargets=1;targetsAffected=10"),
            Gcr3Row("TL17", "Deathleaper", "kw", "strike", 1110, 0, 580, 40, 130, 10,
                enemy: 1, hero: 1, minions: 1, traits: 100, cond: 220, exTrait: 1, exCond: 1, maxTargets: 1,
                gateCanon: "abilityContext=40;trigger=580",
                logicCanon: "chosenAbility=130;targetCriteria=conditionsFilter=220;enemyUnits=1;excludeCondition=1;excludeTrait=1;includeHero=1;includeMinions=1;maxTargets=1;targetsAffected=10;traitsFilter=100"),
        };

        // ── 自有独立计数（只给自检；不参与规则）──────────────────────────────────────────────
        public static int StructuredGatedControlR3ExecutionsForTest { get; private set; }
        public static int StructuredGatedControlR3RejectedForTest { get; private set; }
        public static int StructuredGatedControlR3UnsupportedForTest { get; private set; }
        public static int StructuredGatedControlR3AppliedTargetsForTest { get; private set; }
        /// <summary>本 owner 最近一次走 ca110 摧毁时交给 W6 `CtlDestroyDeathType` 算出的死因码（观察；-1=尚未摧毁）。</summary>
        public static int StructuredGatedControlR3LastDestroyDeathTypeForTest { get; private set; }
        static readonly HashSet<string> _structuredGatedControlR3DriftNoted = new HashSet<string>(StringComparer.Ordinal);

        public static void ResetStructuredGatedControlR3ForTest()
        {
            StructuredGatedControlR3ExecutionsForTest = 0;
            StructuredGatedControlR3RejectedForTest = 0;
            StructuredGatedControlR3UnsupportedForTest = 0;
            StructuredGatedControlR3AppliedTargetsForTest = 0;
            StructuredGatedControlR3LastDestroyDeathTypeForTest = -1;
            _structuredGatedControlR3DriftNoted.Clear();
        }
        public static int StructuredGatedControlR3CountForTest { get { return _structuredGatedControlR3Rows.Length; } }
        public static string[] StructuredGatedControlR3IdsForTest()
        {
            var ids = new string[_structuredGatedControlR3Rows.Length];
            for (int i = 0; i < ids.Length; i++) ids[i] = _structuredGatedControlR3Rows[i].CardId;
            return ids;
        }
        public static GatedControlR3Snapshot[] StructuredGatedControlR3SnapshotsForTest()
        {
            var a = new GatedControlR3Snapshot[_structuredGatedControlR3Rows.Length];
            for (int i = 0; i < a.Length; i++)
            {
                var w = _structuredGatedControlR3Rows[i];
                a[i] = new GatedControlR3Snapshot
                {
                    CardId = w.CardId, Name = w.Name, Lane = w.Lane, Keyword = w.Keyword, KeywordTrait = w.KeywordTrait, CardType = w.CardType,
                    TriggerNumber = w.TriggerNumber, AbilityContext = w.AbilityContext, Ca = w.Ca, Pa = w.Pa, LogicTa = w.LogicTa,
                    FriendlyUnits = w.FriendlyUnits, EnemyUnits = w.EnemyUnits, IncludeHero = w.IncludeHero, IncludeMinions = w.IncludeMinions,
                    IncludeRemnants = w.IncludeRemnants, TraitsFilter = w.TraitsFilter, ConditionsFilter = w.ConditionsFilter,
                    ExcludeTrait = w.ExcludeTrait, ExcludeCondition = w.ExcludeCondition, MaxTargets = w.MaxTargets,
                    TargetSelectMethod = w.TargetSelectMethod, GateCanon = w.GateCanon, LogicCanon = w.LogicCanon,
                };
            }
            return a;
        }

        static StructuredGatedControlR3Row FindStructuredGatedControlR3Row(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < _structuredGatedControlR3Rows.Length; i++)
                if (string.Equals(_structuredGatedControlR3Rows[i].CardId, id, StringComparison.Ordinal)) return _structuredGatedControlR3Rows[i];
            return null;
        }

        static void NoteStructuredGatedControlR3Drift(string cardId, string why)
        {
            if (string.IsNullOrEmpty(cardId) || !_structuredGatedControlR3DriftNoted.Add(cardId + "|" + why)) return;
            UnityEngine.Debug.LogWarning("[B479-GCR3] 带闸控场白名单卡「" + cardId + "」的 truth/入口形状与审计快照不符（" + why
                + "）⇒ 本卡整条回落旧路（⛔ 不半执行、不猜）。");
        }

        /// <summary>truth 36 格 criteria 逐格对快照：行里列出的格取快照值，其余标量必须全 0，两张引用表必须空。</summary>
        static bool Gcr3CriteriaMatches(CardAbilitiesTruth.CriteriaDto c, StructuredGatedControlR3Row w)
        {
            if (c == null || w == null) return false;
            if (c.targetsAffected != w.LogicTa || c.friendlyUnits != w.FriendlyUnits || c.enemyUnits != w.EnemyUnits) return false;
            if (c.includeHero != w.IncludeHero || c.includeMinions != w.IncludeMinions || c.includeRemnants != w.IncludeRemnants) return false;
            if (c.traitsFilter != w.TraitsFilter || c.conditionsFilter != w.ConditionsFilter) return false;
            if (c.excludeTrait != w.ExcludeTrait || c.excludeCondition != w.ExcludeCondition) return false;
            if (c.chosenArmy != 0 || c.armyFilter != 0 || c.keywordFilter != 0 || c.excludeRace != 0) return false;
            if (c.maxTargets != w.MaxTargets || c.targetSelectMethod != w.TargetSelectMethod || c.selectFromChooseResolution != 0) return false;
            return c.includeSpells == 0 && c.includeWhispers == 0 && c.includeWeapons == 0 && c.includeHeroParts == 0
                && c.includeSelf == 0 && c.excludeNotSelf == 0 && c.excludeSimilarCards == 0 && c.excludeTargetted == 0
                && c.excludeFriendlyHero == 0 && c.excludeEnemyHero == 0
                && c.attackFilter == 0 && c.attackFilterOption == 0 && c.currentHealthFilter == 0 && c.currentHealthFilterOption == 0
                && c.manaCostFilter == 0 && c.manaCostFilterOption == 0 && c.rarityFilter == 0 && c.rarityFilterOption == 0
                && c.spellType == 0 && c.playerTurn == 0 && c.countOptions == 0 && c.triggerIf == 0 && c.referenceValue == 0
                && Gcr3CountCriteriaAbsent(c.countCriteria) && CtlStrArrayEmpty(c.filterSpecificCards) && CtlIntArrayEmpty(c.excludeEnchantments);
        }

        /// <summary>JsonUtility 可能把省略的 countCriteria 物化成全 0 默认实例 ⇒ 按「null 或全 0」判缺席（非 0 仍由规范串抓出）。</summary>
        static bool Gcr3CountCriteriaAbsent(CardAbilitiesTruth.CountCriteriaDto cc)
        {
            if (cc == null) return true;
            return cc.targetsAffected == 0 && cc.friendlyUnits == 0 && cc.enemyUnits == 0 && cc.includeHero == 0 && cc.includeMinions == 0
                && cc.includeSpells == 0 && cc.includeWhispers == 0 && cc.includeWeapons == 0 && cc.includeRemnants == 0 && cc.includeHeroParts == 0
                && cc.includeSelf == 0 && cc.excludeNotSelf == 0 && cc.excludeSimilarCards == 0 && cc.excludeTargetted == 0 && cc.excludeFriendlyHero == 0
                && cc.excludeEnemyHero == 0 && cc.chosenArmy == 0 && cc.armyFilter == 0 && cc.keywordFilter == 0 && cc.excludeRace == 0
                && cc.traitsFilter == 0 && cc.conditionsFilter == 0 && cc.excludeTrait == 0 && cc.excludeCondition == 0 && cc.maxTargets == 0
                && cc.targetSelectMethod == 0 && cc.attackFilter == 0 && cc.attackFilterOption == 0 && cc.currentHealthFilter == 0 && cc.currentHealthFilterOption == 0
                && cc.manaCostFilter == 0 && cc.manaCostFilterOption == 0 && cc.rarityFilter == 0 && cc.rarityFilterOption == 0 && cc.spellType == 0
                && (cc.filterSpecificCards == null || cc.filterSpecificCards.Length == 0) && (cc.excludeEnchantments == null || cc.excludeEnchantments.Length == 0)
                && cc.selectFromChooseResolution == 0;
        }

        /// <summary>严格形状闸：白名单 + 车道/卡型 + 整条 truth ability/logic 规范串 == 快照 + 显式闸/载荷语义。任一不符 ⇒ false（回旧路）。</summary>
        static bool TryBuildStructuredGatedControlR3Plan(CardDef card, StructuredGatedControlR3Row w, out StructuredGatedControlR3Plan plan)
        {
            plan = null;
            bool tactic = w.Lane == "tactic";
            if (tactic)
            {
                if (w.Keyword != null || w.CardType != 20 || w.Ca != 110 || w.LogicTa != 30 || w.KeywordTrait != 0)
                { NoteStructuredGatedControlR3Drift(w.CardId, "白名单战术行语义非法"); return false; }
                if (!string.Equals(card.Type, "tactic", StringComparison.OrdinalIgnoreCase))
                { NoteStructuredGatedControlR3Drift(w.CardId, "战术行引擎卡型非 tactic（" + card.Type + "）"); return false; }
            }
            else
            {
                if (w.Keyword == null || w.CardType != 0 || w.KeywordTrait <= 0 || (w.Ca != 110 && w.Ca != 130) || w.LogicTa != 10 || w.Pa != 0)
                { NoteStructuredGatedControlR3Drift(w.CardId, "白名单关键词行语义非法"); return false; }
                if (!string.Equals(card.Type, "unit", StringComparison.OrdinalIgnoreCase))
                { NoteStructuredGatedControlR3Drift(w.CardId, "关键词行引擎卡型非 unit（" + card.Type + "）"); return false; }
            }
            var tc = CardAbilitiesTruth.Find(card.Id);
            if (tc == null) { NoteStructuredGatedControlR3Drift(w.CardId, "truth 缺卡"); return false; }
            if (tc.cardType != w.CardType) { NoteStructuredGatedControlR3Drift(w.CardId, "truth.cardType=" + tc.cardType + " 与快照 " + w.CardType + " 不一致"); return false; }
            if (tc.hasActiveAbility != 0 || tc.hasAlternativeAbility != 0) { NoteStructuredGatedControlR3Drift(w.CardId, "truth.hasActiveAbility/hasAlternativeAbility 非零"); return false; }
            if (tc.abilities == null || tc.abilities.Length != 1) { NoteStructuredGatedControlR3Drift(w.CardId, "truth.abilities 数≠1"); return false; }
            var ab = tc.abilities[0];
            if (ab == null) { NoteStructuredGatedControlR3Drift(w.CardId, "ability[0] 空"); return false; }
            if (ab.trigger != w.TriggerNumber || ab.triggerValue != 0 || ab.priority != 0 || ab.abilityContext != w.AbilityContext || ab.randomAbilityChoice != 0)
            { NoteStructuredGatedControlR3Drift(w.CardId, "ability 头字段漂移 trigger=" + ab.trigger + " tv=" + ab.triggerValue + " priority=" + ab.priority + " ctx=" + ab.abilityContext + " rac=" + ab.randomAbilityChoice); return false; }
            if (!TruthCriteriaAbsent(ab.actingCardCriteria) || !TruthCriteriaAbsent(ab.boardCriteria) || !TruthCriteriaAbsent(ab.multiCountCriteria))
            { NoteStructuredGatedControlR3Drift(w.CardId, "ability.acting/board/multiCount criteria 非空"); return false; }
            if (tactic)
            {
                // 原版目标闸：ability.targetCriteria = ta30 only（CheckIfMeetsCriteria ta30 只比候选==targetCard；其余格/表必须空）。
                if (ab.targetCriteria == null || TruthCriteriaAbsent(ab.targetCriteria) || ab.targetCriteria.targetsAffected != 30)
                { NoteStructuredGatedControlR3Drift(w.CardId, "战术行 ability.targetCriteria 不是 ta30 点定闸"); return false; }
            }
            else
            {
                if (!TruthCriteriaAbsent(ab.targetCriteria))
                { NoteStructuredGatedControlR3Drift(w.CardId, "关键词行 ability.targetCriteria 非空（本表两行闸只有 abilityContext）"); return false; }
                if (!CtlTruthHasTrait(tc, w.KeywordTrait))
                { NoteStructuredGatedControlR3Drift(w.CardId, "truth.cardTraits 缺关键词 trait(" + w.KeywordTrait + ")"); return false; }
            }
            if (ab.logic == null || ab.logic.Length != 1 || ab.logic[0] == null) { NoteStructuredGatedControlR3Drift(w.CardId, "ability.logic 行数≠1"); return false; }
            var lg = ab.logic[0];
            if (lg.chosenAbility != w.Ca || lg.playersAffected != w.Pa || lg.furtherMultiplier != 0 || lg.chanceOfHappening != 0 || lg.checkIfCasterInPlay != 0)
            { NoteStructuredGatedControlR3Drift(w.CardId, "logic 头字段漂移 ca=" + lg.chosenAbility + " pa=" + lg.playersAffected + " fm=" + lg.furtherMultiplier + " chance=" + lg.chanceOfHappening + " casterInPlay=" + lg.checkIfCasterInPlay); return false; }
            if (!TruthCriteriaAbsent(lg.multiplier)) { NoteStructuredGatedControlR3Drift(w.CardId, "logic.multiplier 非空（动态倍率不归本波）"); return false; }
            if (!PilotTruthDamageNeutral(lg.damage) || !PilotTruthHealNeutral(lg.heal) || !PilotTruthBuffNeutral(lg.buff)
                || !PilotTruthHandBuffNeutral(lg.handBuff) || !PilotTruthManaNeutral(lg.manaBuff) || !PilotTruthSummonNeutral(lg.summon))
            { NoteStructuredGatedControlR3Drift(w.CardId, "附带非本族载荷（damage/heal/buff/handBuff/manaBuff/summon 非中性）"); return false; }
            if (!Gcr3CriteriaMatches(lg.targetCriteria, w)) { NoteStructuredGatedControlR3Drift(w.CardId, "logic.targetCriteria 与快照不一致"); return false; }

            string gc = GtCanonAbility(ab), lc = GtCanonLogic(lg);
            if (!string.Equals(gc, w.GateCanon, StringComparison.Ordinal))
            { NoteStructuredGatedControlR3Drift(w.CardId, "ability 级字段规范快照漂移 live=[" + (gc ?? "null") + "]"); return false; }
            if (!string.Equals(lc, w.LogicCanon, StringComparison.Ordinal))
            { NoteStructuredGatedControlR3Drift(w.CardId, "logic 规范快照漂移 live=[" + (lc ?? "null") + "]"); return false; }

            plan = new StructuredGatedControlR3Plan
            {
                Row = w, Ability = ab, Logic = lg, Card = card, CardId = card.Id, Keyword = w.Keyword, TacticLane = tactic,
                TriggerNumber = w.TriggerNumber, Ca = w.Ca, Pa = w.Pa, LogicTa = w.LogicTa,
            };
            return true;
        }

        static bool TryGetStructuredGatedControlR3KeywordPlan(CardDef card, string keyword, out StructuredGatedControlR3Plan plan)
        {
            plan = null;
            if (card == null || string.IsNullOrEmpty(card.Id) || string.IsNullOrEmpty(keyword)) return false;
            var w = FindStructuredGatedControlR3Row(card.Id);
            if (w == null || w.Lane != "kw" || string.IsNullOrEmpty(w.Keyword)) return false;
            if (!string.Equals(keyword, w.Keyword, StringComparison.OrdinalIgnoreCase)) return false;
            string reqName = TriggerNameOfKeyword(keyword), rowName = null;
            if (reqName == null || !CardDef.TryAbilityTriggerNameOfNumber(w.TriggerNumber, out rowName) || !string.Equals(reqName, rowName, StringComparison.Ordinal))
            {
                NoteStructuredGatedControlR3Drift(card.Id, "关键词通道与原版 trigger 名不符 kw=" + keyword + " req=" + reqName + " rowTrig=" + rowName);
                return false;
            }
            return TryBuildStructuredGatedControlR3Plan(card, w, out plan);
        }

        static bool TryGetStructuredGatedControlR3TacticPlan(CardDef card, out StructuredGatedControlR3Plan plan)
        {
            plan = null;
            if (card == null || string.IsNullOrEmpty(card.Id)) return false;
            var w = FindStructuredGatedControlR3Row(card.Id);
            if (w == null || w.Lane != "tactic") return false;
            return TryBuildStructuredGatedControlR3Plan(card, w, out plan);
        }

        /// <summary>仅供自检：静态形状闸（不看运行时闸门结果、不触计数）。</summary>
        public static bool StructuredGatedControlR3OwnsKeywordForTest(CardDef card, string keyword)
        {
            StructuredGatedControlR3Plan p;
            return TryGetStructuredGatedControlR3KeywordPlan(card, keyword, out p);
        }
        public static bool StructuredGatedControlR3OwnsTacticForTest(CardDef card)
        {
            StructuredGatedControlR3Plan p;
            return TryGetStructuredGatedControlR3TacticPlan(card, out p);
        }

        // ==================================================================================================
        //  闸门评估（keyword lane）—— 与 R1/R2 同一把 TruthAbilityGate；只读
        // ==================================================================================================
        static GateResult Gcr3EvaluateKeyword(BattleContext ctx, UnitState carrier, string keyword, UnitState chosen,
                                              out StructuredGatedControlR3Plan plan, out int owner)
        {
            plan = null; owner = -1;
            if (ctx == null || carrier == null || carrier.Card == null) return null;
            if (!TryGetStructuredGatedControlR3KeywordPlan(carrier.Card, keyword, out plan)) return null;
            int slot;
            GtResolveSeat(ctx, carrier, out owner, out slot);
            // 关键词入口（FireTriggerAt）只携 carrier/keyword/chosen：两行 truth 的 ability 闸只有 abilityContext40（无 acting/target criteria）。
            var trig = new TruthAbilityTriggerContext
            {
                TriggerNumber = plan.TriggerNumber, Keyword = keyword, OwnerSeat = owner, Slot = slot,
                ActingCard = null, TargetCard = chosen,
            };
            return TruthAbilityGate.Evaluate(ctx, carrier, plan.Ability, trig);
        }

        /// <summary>
        /// RuleCore.FireTriggerAt 两处 OR 的运行时所有权谓词（早期闸 + structuredPilotOwned 共用）：本表关键词行/形状成立且 gate 可判定
        /// （Pass 或 Reject）⇒ true。Reject 仍认领并 0 效果（旧 ResolveOps 不跑）；Unsupported（如缺 owner）⇒ false，交回旧路。
        /// </summary>
        internal static bool StructuredGatedControlR3HandlesKeyword(BattleContext ctx, UnitState carrier, string keyword, UnitState chosen)
        {
            StructuredGatedControlR3Plan p; int owner;
            var g = Gcr3EvaluateKeyword(ctx, carrier, keyword, chosen, out p, out owner);
            return g != null && g.Decidable;
        }

        public static bool StructuredGatedControlR3HandlesKeywordForTest(BattleContext ctx, UnitState carrier, string keyword, UnitState chosen)
        {
            return StructuredGatedControlR3HandlesKeyword(ctx, carrier, keyword, chosen);
        }
        public static GateResult StructuredGatedControlR3EvaluateKeywordForTest(BattleContext ctx, UnitState carrier, string keyword, UnitState chosen)
        {
            StructuredGatedControlR3Plan p; int owner;
            return Gcr3EvaluateKeyword(ctx, carrier, keyword, chosen, out p, out owner);
        }
        public static bool StructuredGatedControlR3ExecuteKeywordProbeForTest(BattleContext ctx, UnitState carrier, string keyword, UnitState chosen, out int fired)
        {
            return TryExecuteStructuredGatedControlR3Keyword(ctx, carrier, keyword, chosen, out fired);
        }
        public static bool StructuredGatedControlR3TacticBodyProbeForTest(BattleContext ctx, int owner, CardDef card, UnitState chosen, out int fired)
        {
            fired = 0;
            int before = StructuredGatedControlR3AppliedTargetsForTest;
            bool claimed = TryExecuteStructuredGatedControlR3Tactic(ctx, owner, card, chosen);
            fired = StructuredGatedControlR3AppliedTargetsForTest - before;
            return claimed;
        }

        // ==================================================================================================
        //  执行体：把本族只读计划适配成 W6 的私有计划视图，直接复用 W6 RunCtlDestroy / RunCtlStun
        //  （CtlResolveTargets / CtlDestroyOne / CtlStunOne / CtlDestroyDeathType 唯一那份，不复制规则）。
        //  ⚠️ W6 的计数只在它自己的两个入口自增，这里调用它私有的 Runner 不会写 W6 计数 ⇒ R3 只记自己的计数。
        // ==================================================================================================
        static StructuredControlPlan Gcr3AsControlPlan(StructuredGatedControlR3Plan p)
        {
            var w = p.Row;
            return new StructuredControlPlan
            {
                Row = new StructuredControlRow
                {
                    CardId = p.CardId, Name = w.Name, Lane = w.Lane, Keyword = w.Keyword, KeywordTrait = w.KeywordTrait, CardType = w.CardType,
                    TriggerNumber = w.TriggerNumber, Ca = w.Ca, Ta = w.LogicTa,
                    FriendlyUnits = w.FriendlyUnits, EnemyUnits = w.EnemyUnits, IncludeHero = w.IncludeHero, IncludeMinions = w.IncludeMinions,
                    IncludeRemnants = w.IncludeRemnants, TraitsFilter = w.TraitsFilter, ConditionsFilter = w.ConditionsFilter,
                    ExcludeTrait = w.ExcludeTrait, ExcludeCondition = w.ExcludeCondition, MaxTargets = w.MaxTargets, TargetSelectMethod = w.TargetSelectMethod,
                },
                Card = p.Card, CardId = p.CardId, Keyword = w.Keyword, TacticLane = p.TacticLane,
                TriggerNumber = w.TriggerNumber, Ca = w.Ca, Ta = w.LogicTa, Logic = p.Logic,
            };
        }

        // ==================================================================================================
        //  入口一：关键词派发（FireTriggerAt → ExecuteStructuredPilotKeyword → 本函数；R1 未命中后才轮到本族）
        // ==================================================================================================
        internal static bool TryExecuteStructuredGatedControlR3Keyword(BattleContext ctx, UnitState carrier, string keyword, UnitState chosen, out int fired)
        {
            fired = 0;
            StructuredGatedControlR3Plan plan; int owner;
            var g = Gcr3EvaluateKeyword(ctx, carrier, keyword, chosen, out plan, out owner);
            if (g == null) return false;
            string by = "结构化W8R3·" + plan.CardId + "·" + keyword;
            if (!g.Decidable)
            {
                StructuredGatedControlR3UnsupportedForTest++;
                ctx.Log(by + "：ability 闸判不了（" + g.Reason + "）⇒ 本 owner 不认领，整条交回旧路");
                return false;
            }
            StructuredGatedControlR3ExecutionsForTest++;
            if (g.Verdict == GateVerdict.Reject)
            {
                StructuredGatedControlR3RejectedForTest++;
                ctx.Log(by + "：ability 闸拒绝（" + g.Reason + "；读字段 " + string.Join(",", g.FieldsRead) + "）⇒ 触发了但不执行，旧路亦不跑");
                return true;
            }
            var ctl = Gcr3AsControlPlan(plan);
            int n = 0;
            if (plan.Ca == 110)
            {
                int deathType = CtlDestroyDeathType(ctx, carrier, plan.Card, plan.TriggerNumber);
                StructuredGatedControlR3LastDestroyDeathTypeForTest = deathType;
                n = RunCtlDestroy(ctx, owner, carrier, plan.Card, ctl, chosen, by);
            }
            else if (plan.Ca == 130)
            {
                n = RunCtlStun(ctx, owner, carrier, ctl, chosen, by);
            }
            StructuredGatedControlR3AppliedTargetsForTest += n;
            fired = n;
            ctx.Log(by + "：闸通过（trigger " + plan.TriggerNumber + " · abilityContext " + plan.Row.AbilityContext + (plan.Row.AbilityContext == 40 ? " InPlayOrDying" : "")
                + "；truth 结构化，W8-R3a）⇒ chosenAbility " + plan.Ca + " 生效 " + n + "/1");
            return true;
        }

        // ==================================================================================================
        //  入口二：战术正文（EffectResolver.PlayTacticBodyDeferred → R2 wrapper 未命中后 → 本函数）
        // ==================================================================================================
        internal static bool TryExecuteStructuredGatedControlR3Tactic(BattleContext ctx, int owner, CardDef card, UnitState chosen)
        {
            if (ctx == null || card == null || owner < 0 || owner > 1) return false;
            StructuredGatedControlR3Plan plan;
            if (!TryGetStructuredGatedControlR3TacticPlan(card, out plan)) return false;
            // 与 W6/R2 战术行同口径：chosen 带 Synapse 时整条让回旧路（旧突触复读只认 ResolveOps）。
            if (chosen != null && chosen.Has(KeywordTable.Synapse)) return false;
            // 战术牌无 UnitState 载体 ⇒ thisCard=null；唯一闸 = ability.targetCriteria ta30，候选=chosen、targetCard=chosen。
            // chosen==null ⇒ TruthAbilityGate 缺 targetCard ⇒ Unsupported ⇒ 不认领（回既有正文链），⛔ 不拿载体/别的对象顶。
            var trig = new TruthAbilityTriggerContext
            {
                TriggerNumber = plan.TriggerNumber, Keyword = "tactic", OwnerSeat = owner, Slot = -1,
                ActingCard = chosen, TargetCard = chosen,
            };
            var g = TruthAbilityGate.Evaluate(ctx, null, plan.Ability, trig);
            string by = "结构化W8R3·" + plan.CardId + "·tactic";
            if (g == null || !g.Decidable)
            {
                StructuredGatedControlR3UnsupportedForTest++;
                ctx.Log(by + "：ability 闸判不了（" + (g != null ? g.Reason : "gate null") + "）⇒ 本 owner 不认领，转回既有正文链");
                return false;
            }
            StructuredGatedControlR3ExecutionsForTest++;
            if (g.Verdict == GateVerdict.Reject)
            {
                StructuredGatedControlR3RejectedForTest++;
                ctx.Log(by + "：ability 闸拒绝（" + g.Reason + "；读字段 " + string.Join(",", g.FieldsRead) + "）⇒ 0 效果，旧正文不跑");
                return true;
            }
            var ctl = Gcr3AsControlPlan(plan);
            int deathType = CtlDestroyDeathType(ctx, null, card, plan.TriggerNumber);
            StructuredGatedControlR3LastDestroyDeathTypeForTest = deathType;
            int destroyed = RunCtlDestroy(ctx, owner, null, card, ctl, chosen, by);
            StructuredGatedControlR3AppliedTargetsForTest += destroyed;
            ctx.Log(by + "：闸通过（trigger 0 · ability.targetCriteria ta30 点定 chosen=" + (chosen != null ? chosen.Name : "null")
                + "；W8-R3a 战术）⇒ chosenAbility 110 destroy 生效 " + destroyed + "/1 · deathType=" + deathType + "（Tactic=30）");
            return true;
        }
    }
}
