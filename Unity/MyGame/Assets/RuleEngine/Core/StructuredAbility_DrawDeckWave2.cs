// StructuredAbility_DrawDeckWave2.cs — 会话 474 · B06「抽牌/牌库流转族」波 2（牌库定向抽牌 AddDrawSpecificCard · 关键词路 3 行）
//
// ── 这一波做了什么（严格限定：ca0 drawCard + targetCriteria.targetsAffected=65 + 整条 ability 只有这一行 + 无任何载荷）──
//   波 1 只接管了「普通抽牌顶」（targetCriteria 空）。本波接管的是**另一条原版分支**：
//   `AbilityLogic__AddDrawCard.c:42-68` 的 else 支 —— `targetCriteria.ta == 65 (inDeckFiltered)` 时**不是抽牌库顶**，
//   而是对 GetTargets 选出的「牌库里的某张具体卡」逐个调 `BattleManager__AddDrawSpecificCard`（`BattleManager__AddDrawSpecificCard.c:27-32`）：
//   建 type 3 抽牌动作、对**那张具体卡** `CardScript__SetAsDeckDrawing`、入队；结算协程 `BattleManager._ResolveDrawCard_d__432__MoveNext.c:183-200`
//   把这具体卡带给 `DrawCardFromDeck`；`BattleManager__DrawCardFromDeck.c:31-62`：**目标在牌库且不是顶牌（IndexOf>=1）就抽它本身**；
//   目标为空 / 不在牌库 / 就是顶牌 ⇒ 返回牌库顶（那张顶牌）。之后与普通抽牌完全同一条 `_ResolveDrawCard`：
//   `case 5`（`:271-295`）`RemoveCardFromDeck`（按引用 Remove）→ 广播抽到 → draw trap → SetCardTurnDrawn；手牌上限/满手进墓地由
//   `PlayerHand._AddDrawnCardToHand_d__37__MoveNext.c:110-142` 承担，牌库空才走 `ResolveFatigue`（`:70-80` 等）。
//   ⇒ **定向抽牌不洗牌、不从顶顺抽、不会因为「牌库里没有合格牌」而改抽顶或吃疲劳**（没有 target 就没有 AddDrawSpecificCard 调用）。
//
// ── 原版判据（第一权威 `d:/2/tools/decomp_full/`；`d:/2/tools/cpp2il/out_il2csharp/Assembly-CSharp/AbilityLogic.cs` 可读版交叉）──
//   · 入口 `AbilityLogic__PlayAbility.c:1439-1454`（case 0 drawCard）：pa(+0x20) ∈{0,10} → `AddDrawCard(…, side=actingCard.isPlayer, local_178, targets=possibleTargets, …)`；
//       pa ∈{0,20} → 再对 `side=(actingCard.isPlayer==0)` 调一次。**两次传的是同一份 `possibleTargets`**（前面按施放者视角的 targetCriteria 算出）。
//       ⇒ 对 `friendlyUnits=1` 的定向抽牌，possibleTargets 全是施放者自己牌库里的卡；第二次（若有）按 `target.__field_isPlayer == 另一侧` 筛，
//         一张都不过 ⇒ 实际只从**施放者自己牌库**抽（本表 pa=0 的 DA2/EC15 与 pa=10 的 AM36 同一结果）。见 `AbilityLogic__AddDrawCard.c:50` 的 `*(char*)(target+0x40)==param_4`。
//   · 目标池 `AbilityLogic__GetTargets.c:961-971`（ta=0x41）：`GetCardsInDeck(includeMinions(+0x17), includeSpells(+0x18), includeWeapons(+0x1a), own, other)`；
//       `BattleManager__GetCardsInDeck.c`：只收 `cardState==inDeck`；先己方牌库（原版 List 下标 0→末尾 = 顶→底）再对方；排除 Hero / Whispers / Remnant；
//       `includeMinions` 关 ⇒ 排除 Minion；`includeSpells` 关 ⇒ 排除 Tactic；本表只用「只要随从」或「只要法术(战术)」两档。
//   · 过滤 `AbilityLogic__GetTargets.c:1080-1095`：对池中每张跑 `FilterMethods__CheckIfMeetsCriteria(actor, card, 0, criteria)`：
//       `:230-238` 同侧才要 `friendlyUnits(+0x14)`（本表=1；候选来自自己牌库）；`:271-282` 卡种：Minion(0) 要 `+0x17`、Tactic(20) 要 `+0x18`；
//       `:289-300` `keywordFilter(+0x2c)` 与 `excludeRace(+0x30==0)` ⇒ `RawCardScript.IsKeyword(rawCard, keywordFilter)` 数值全等（= 我们 `CardDef.KeywordId`）。
//       其余格（army/traits/stats/spellType/conditions）本表全 0，原版在这一行对它们是 no-op。
//   · 取几张 `AbilityLogic__GetTargets.c:1160-1388`：only `checkMaxTargets` 且 `maxTargets>=1` 且「候选数 > maxTargets」才裁；否则**原样返回全部候选（不掷随机）**。
//       本表 maxTargets 全 = 1：
//         - `targetSelectMethod == 0`（缺省）：`:1249-1273` default 支 —— 循环 maxTargets 次：`idx=GetRandomInt(0,list.Count)` → 取 `list[idx]` → `RemoveAt(idx)`；
//           只取 1 张时 = **一次 `GetRandomInt(0,候选数)`，均匀随机挑 1 张**。（`out_il2csharp` 的可读版把同一次调用印成两处；以机器码反编译 `.c:1258-1266` 的单次调用为准，
//           与 B469/B473 伤害族波 2a 已采用的算式 `ctx.GetRandomInt(0, count)` 同一个原语/同一张预烧表 `BattleContextRandom`。）
//         - `targetSelectMethod == 7`（DA2）：`:1330-1368` case 7 —— 新表按 `iVar15 = 0,1,…` 依次收 `min(maxTargets,count)` 张不掷骰 ⇒ **取候选表最前 1 张**。
//           候选表序 = GetCardsInDeck 的顶→底，过滤只做原地 Remove 不改幸存者相对序 ⇒ **牌库从顶往下第一张合格牌**（= 卡面 `Draw the next troop in your deck`）。
//       ⚠️ 只有在「候选数 > 1」时随机支才消耗一格随机表；候选 0/1 张不掷骰（`AbilityLogic__GetTargets.c:1160-1168` 的 `count <= maxTargets` 早退）。
//   · 把谁抽上来 `AbilityLogic__AddDrawCard.c:42-68` + `BattleManager__AddDrawSpecificCard.c:27-32`：`AddDrawSpecificCard(manager, 施放者side, 优先级, specific=possibleTargets[i], …)`
//       （specific 不是 targets[i] 的再查表，而是 `this.possibleTargets` 同下标的卡 —— 两者都是 GetTargets 的产物，等值；本文件候选表即这份可能目标表）。
//       `AddDrawSpecificCard` 入队前对 specific `SetAsDeckDrawing`（cardState 16）；本文件在抽它之前给该实例打 `DeckDrawingInstanceIds` 并在离库时清（与 `RuleCore.Draw` 同口径）。
//   · **本表只接管「关键词触发路」的 3 行**：`RuleCore.FireTriggerAt` 的 `structuredPilotOwned` 扩入 `StructuredDrawDeckOwnsKeyword` →
//       `FireTriggerDeferred` → `ExecuteStructuredPilotKeyword` →（pilot15/B02 都未命中后）`ExecuteStructuredDrawDeckKeyword`（本文件）。
//       命中 ⇒ FireTriggerDeferred 不再跑旧 `ResolveOps`；未命中/漂移 ⇒ 旧路原样。
//   · 单 owner：`chosen` 只对「打到谁」有意义，本族是自身关键词触发（无点定目标）；所有权按「卡 × 关键词→原版 trigger 名 == 该行 truth trigger」判，与 B02 同形。
//       带 Synapse 的重复触发等由既有 `FireTriggerAt` 外层处理；本文件不碰。
//   · 本波不接 `StructuredPilotOwnsKeyword/TriggerNumber`（旧 pilot15 的 ForTest 判据保持原样），也不改 B02/B03/B14。
//
// ── 表（3 行 / 3 卡；均：truth 该 trigger 的 ability 恰一条、logic 恰一行、ca0、ta65、friendlyUnits=1、maxTargets=1、无任何载荷、无其它条件）──
//   AM36  梅隆·德罗斯特 / Maelon Dhrost    unit  关键词 regiment（Regiment 301）  ab0 lg0  pa=10  includeSpells            随机抽牌库 1 张战术（Stratagem）
//         truth: abilities:[{trigger:301, abilityContext:40, logic:[{chosenAbility:0, playersAffected:10, targetCriteria:{targetsAffected:65, friendlyUnits:1, includeSpells:1, maxTargets:1}}]}]（另有 activeAbility，是督军主动能力另一条路，不归本文件）
//   DA2   贝利亚 / Belial, Master of the Deathwing  hero  关键词 slay（Slay 120） ab2 lg0  pa=0   includeMinions  targetSelectMethod=7  抽牌库顶往下第一张随从
//         truth: abilities[2]={trigger:120, logic:[{chosenAbility:0, targetCriteria:{targetsAffected:65, friendlyUnits:1, includeMinions:1, maxTargets:1, targetSelectMethod:7}}]}（ab0 Agenda490 / ab1 Talent46 是别的通道，不归本文件）
//   EC15  翼魔王子 / Winged Daemon Prince  unit  关键词 cruelty（Cruelty 720）  ab0 lg0  pa=0   includeMinions keywordFilter=40  随机抽牌库 1 张 Daemon（keyword=40）
//         truth: abilities[0]={trigger:720, logic:[{chosenAbility:0, targetCriteria:{targetsAffected:65, friendlyUnits:1, includeMinions:1, keywordFilter:40, maxTargets:1}}]}（ab1 trigger240 是 WhileInPlay/Aura 另一条路）
//   ⛔ 别按名字/前缀批量放行；新增一行必须先给出同等形状证据并更新 `d:/4/_tmp_view/s474_battle/b06w2/notes.md`。
//   ⛔ 同族里「带载荷」的 SW19 Iron Priest（buff 残留）/ Scryer's Gaze（damage+buff 残留）本波**不纳**：虽原版 ca0 分支不读这些格，
//      但旧正文路是否另有消费未取证，按「不确定不接管」留旧路。带 selectFromChooseResolution=1 的（交互选牌窗）/ 多 logic 行的全部留旧路。
//
// ── 灭自证（改哪一句会红 → Editor/B473_DrawDeck_Wave2_Assert.cs）──────────────────────────────────────
//   · 删表行 / 改 Keyword / 改 Pa ⇒ DATA 或正例红；
//   · 把随机支换成「取顶」或「取底」⇒ AM36/EC15 的选牌断言（按预烧表算出的期望实例）红；把候选表序反了 ⇒ DA2 取到最底那张 ⇒ 红；
//   · 候选数 1 或 0 仍调用 GetRandomInt ⇒ RNG 游标断言红；多余洗牌 ⇒ 牌库余牌相对序断言红；
//   · 命中后仍走旧 ResolveOps ⇒ 手牌/牌库/计数翻倍或旧路 DoDrawType 的洗牌 ⇒ 红；
//   · 恒 true 乱抢 ⇒ NEG（同族未接管 AM47/ASH41/SW19/EC15 的别的关键词）红；
//   · RuleCore 两处闸删掉 `|| StructuredDrawDeckOwnsKeyword` ⇒ 正例 Exec=0 红（宿主不派给本文件）。
using System;
using System.Collections.Generic;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        /// <summary>波 2 关键词路一行：卡 × truth trigger × 审计快照的整行形状。字段值来自 live cards_truth（会话 474 现读）。</summary>
        sealed class StructuredDrawDeckWave2KeywordRow
        {
            public string CardId;
            public int TriggerNumber;
            public string Keyword;
            public int AbilityIndex;
            public int AbilityContext;
            public int Ca;
            public int Pa;
            public int Ta;
            public int FriendlyUnits;
            public int IncludeMinions;
            public int IncludeSpells;
            public int KeywordFilter;
            public int MaxTargets;
            public int TargetSelectMethod;
        }

        internal sealed class StructuredDrawDeckWave2KeywordPlan
        {
            public string CardId;
            public int TriggerNumber;
            public string Keyword;
            public int AbilityIndex;
            public int LogicIndex;
            public int Ca;
            public int Pa;
            public int IncludeMinions;
            public int IncludeSpells;
            public int KeywordFilter;
            public int MaxTargets;
            public int TargetSelectMethod;
            public CardAbilitiesTruth.LogicDto Logic;
        }

        static StructuredDrawDeckWave2KeywordRow Dd2KwRow(string id, int trigger, string keyword, int abilityIndex, int abilityContext,
                                                          int pa, int includeMinions, int includeSpells, int keywordFilter, int targetSelectMethod)
        {
            return new StructuredDrawDeckWave2KeywordRow
            {
                CardId = id, TriggerNumber = trigger, Keyword = keyword, AbilityIndex = abilityIndex, AbilityContext = abilityContext,
                Ca = 0, Pa = pa, Ta = 65, FriendlyUnits = 1, IncludeMinions = includeMinions, IncludeSpells = includeSpells,
                KeywordFilter = keywordFilter, MaxTargets = 1, TargetSelectMethod = targetSelectMethod,
            };
        }

        /// <summary>
        /// 会话 474 · B06 波 2 白名单（唯一一份，3 行 / 3 卡；全部走关键词触发路）。⛔ 别按名字/前缀/通配批量放行。
        /// </summary>
        static readonly StructuredDrawDeckWave2KeywordRow[] _structuredDrawDeckWave2KeywordRows =
        {
            // 梅隆·德罗斯特 / Maelon Dhrost · Regiment(301)：随机抽牌库 1 张战术（Stratagem）
            Dd2KwRow("AM36", 301, KeywordTable.Regiment, 0, 40, pa: 10, includeMinions: 0, includeSpells: 1, keywordFilter: 0, targetSelectMethod: 0),
            // 贝利亚 / Belial, Master of the Deathwing · Slay(120)：抽牌库顶往下第一张随从（targetSelectMethod=7，不掷骰）
            Dd2KwRow("DA2", 120, KeywordTable.Slay, 2, 0, pa: 0, includeMinions: 1, includeSpells: 0, keywordFilter: 0, targetSelectMethod: 7),
            // 翼魔王子 / Winged Daemon Prince · Cruelty(720)：随机抽牌库 1 张 Daemon（keywordFilter=40）
            Dd2KwRow("EC15", 720, KeywordTable.Cruelty, 0, 0, pa: 0, includeMinions: 1, includeSpells: 0, keywordFilter: 40, targetSelectMethod: 0),
        };

        /// <summary>波 2 关键词表白名单张数（Editor/B473_DrawDeck_Wave2_Assert 用；⛔ 不参与规则）。</summary>
        public static int StructuredDrawDeckWave2KeywordWhitelistCountForTest { get { return _structuredDrawDeckWave2KeywordRows.Length; } }

        /// <summary>波 2 关键词表白名单卡 id 快照（Editor 用；⛔ 不参与规则）。</summary>
        public static string[] StructuredDrawDeckWave2KeywordIdsForTest()
        {
            var ids = new string[_structuredDrawDeckWave2KeywordRows.Length];
            for (int i = 0; i < ids.Length; i++) ids[i] = _structuredDrawDeckWave2KeywordRows[i].CardId;
            return ids;
        }

        static StructuredDrawDeckWave2KeywordRow FindStructuredDrawDeckWave2KeywordRow(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < _structuredDrawDeckWave2KeywordRows.Length; i++)
                if (string.Equals(_structuredDrawDeckWave2KeywordRows[i].CardId, id, StringComparison.Ordinal)) return _structuredDrawDeckWave2KeywordRows[i];
            return null;
        }

        static readonly HashSet<string> _structuredDrawDeckWave2Noted = new HashSet<string>(StringComparer.Ordinal);

        static void NoteStructuredDrawDeckWave2ShapeDrift(string cardId, string why)
        {
            if (string.IsNullOrEmpty(cardId) || !_structuredDrawDeckWave2Noted.Add(cardId)) return;
            UnityEngine.Debug.LogWarning("[B06-DD2] 波2 定向抽牌白名单卡「" + cardId + "」的 truth 形状与审计快照不符（" + why
                + "）⇒ 本卡整条回落旧路（⛔ 不半执行、不猜）。");
        }

        /// <summary>truth CriteriaDto 与波 2 快照逐格全等（本表只允许这 7 格非零：ta/friendly/includeMinions/includeSpells/keywordFilter/maxTargets/targetSelectMethod）。</summary>
        static bool Dd2TruthCriteriaEquals(CardAbilitiesTruth.CriteriaDto c, StructuredDrawDeckWave2KeywordRow w)
        {
            if (c == null || w == null) return false;
            return c.targetsAffected == w.Ta && c.friendlyUnits == w.FriendlyUnits && c.enemyUnits == 0
                && c.includeHero == 0 && c.includeMinions == w.IncludeMinions && c.includeSpells == w.IncludeSpells
                && c.includeWhispers == 0 && c.includeWeapons == 0 && c.includeRemnants == 0 && c.includeHeroParts == 0
                && c.includeSelf == 0 && c.excludeNotSelf == 0 && c.excludeSimilarCards == 0 && c.excludeTargetted == 0
                && c.excludeFriendlyHero == 0 && c.excludeEnemyHero == 0 && c.chosenArmy == 0 && c.armyFilter == 0
                && c.keywordFilter == w.KeywordFilter && c.excludeRace == 0 && c.traitsFilter == 0 && c.conditionsFilter == 0
                && c.excludeTrait == 0 && c.excludeCondition == 0 && c.maxTargets == w.MaxTargets && c.targetSelectMethod == w.TargetSelectMethod
                && c.attackFilter == 0 && c.attackFilterOption == 0 && c.currentHealthFilter == 0 && c.currentHealthFilterOption == 0
                && c.manaCostFilter == 0 && c.manaCostFilterOption == 0 && c.rarityFilter == 0 && c.rarityFilterOption == 0
                && c.spellType == 0 && (c.filterSpecificCards == null || c.filterSpecificCards.Length == 0)
                && (c.excludeEnchantments == null || c.excludeEnchantments.Length == 0) && c.selectFromChooseResolution == 0;
        }

        /// <summary>
        /// 严格形状闸：白名单卡 + live truth 该 trigger 的 ability 整条与快照逐字段相等才 true；否则 false（旧路接管并出声一次）。
        /// 任何字段漂移（多一行 logic / 多一个载荷 / 概率 / 条件 / 换 trigger / 换目标筛）都整条拒绝。
        /// </summary>
        static bool TryGetStructuredDrawDeckWave2KeywordPlan(CardDef card, out StructuredDrawDeckWave2KeywordPlan plan)
        {
            plan = null;
            if (card == null || string.IsNullOrEmpty(card.Id)) return false;
            var w = FindStructuredDrawDeckWave2KeywordRow(card.Id);
            if (w == null) return false;
            var tc = CardAbilitiesTruth.Find(card.Id);
            if (tc == null || tc.abilities == null || tc.abilities.Length == 0 || w.AbilityIndex < 0 || w.AbilityIndex >= tc.abilities.Length)
            { NoteStructuredDrawDeckWave2ShapeDrift(card.Id, "truth 缺卡 / 无该下标 ability"); return false; }

            // 该 truth trigger 在这张卡上必须恰一条 ability、且就是快照那一格（防「同 trigger 两条兄弟」的组合正文）。
            int same = 0;
            for (int i = 0; i < tc.abilities.Length; i++)
                if (tc.abilities[i] != null && tc.abilities[i].trigger == w.TriggerNumber) same++;
            var ab = tc.abilities[w.AbilityIndex];
            if (ab == null || same != 1 || ab.trigger != w.TriggerNumber)
            { NoteStructuredDrawDeckWave2ShapeDrift(card.Id, "trigger" + w.TriggerNumber + " ability 数=" + same + " 或下标不符（快照 ab" + w.AbilityIndex + "）"); return false; }

            if (ab.triggerValue != 0 || ab.priority != 0 || ab.abilityContext != w.AbilityContext || ab.randomAbilityChoice != 0)
            { NoteStructuredDrawDeckWave2ShapeDrift(card.Id, "ability 头字段漂移（triggerValue/priority/abilityContext/randomAbilityChoice）"); return false; }
            if (!PilotTruthCriteriaNeutral(ab.actingCardCriteria) || !PilotTruthCriteriaNeutral(ab.targetCriteria)
                || !PilotTruthCriteriaNeutral(ab.boardCriteria) || !PilotTruthCriteriaNeutral(ab.multiCountCriteria))
            { NoteStructuredDrawDeckWave2ShapeDrift(card.Id, "ability 级 criteria/条件非空（条件触发不归本波）"); return false; }
            if (ab.logic == null || ab.logic.Length != 1)
            { NoteStructuredDrawDeckWave2ShapeDrift(card.Id, "该 ability 的 logic 行数≠1（组合正文不归本波）"); return false; }
            var lg = ab.logic[0];
            if (lg == null) { NoteStructuredDrawDeckWave2ShapeDrift(card.Id, "logic[0] 空"); return false; }

            if (lg.chosenAbility != w.Ca) { NoteStructuredDrawDeckWave2ShapeDrift(card.Id, "chosenAbility 漂移 " + lg.chosenAbility); return false; }
            if (lg.playersAffected != w.Pa) { NoteStructuredDrawDeckWave2ShapeDrift(card.Id, "playersAffected 漂移 " + lg.playersAffected + "（快照 " + w.Pa + "）"); return false; }
            if (lg.furtherMultiplier != 0) { NoteStructuredDrawDeckWave2ShapeDrift(card.Id, "furtherMultiplier 非零 " + lg.furtherMultiplier); return false; }
            if (lg.chanceOfHappening != 0 || lg.checkIfCasterInPlay != 0) { NoteStructuredDrawDeckWave2ShapeDrift(card.Id, "chanceOfHappening/checkIfCasterInPlay 非零"); return false; }
            if (!Dd2TruthCriteriaEquals(lg.targetCriteria, w)) { NoteStructuredDrawDeckWave2ShapeDrift(card.Id, "logic.targetCriteria 与快照不全等（目标池/筛选/上限/选法漂移）"); return false; }
            if (!PilotTruthCriteriaNeutral(lg.multiplier)) { NoteStructuredDrawDeckWave2ShapeDrift(card.Id, "logic.multiplier 非空（动态张数不归本波）"); return false; }
            if (!PilotTruthDamageNeutral(lg.damage) || !PilotTruthHealNeutral(lg.heal) || !PilotTruthBuffNeutral(lg.buff)
                || !PilotTruthHandBuffNeutral(lg.handBuff) || !PilotTruthManaNeutral(lg.manaBuff) || !PilotTruthSummonNeutral(lg.summon))
            { NoteStructuredDrawDeckWave2ShapeDrift(card.Id, "同行带非默认载荷（damage/heal/buff/handBuff/manaBuff/summon）—— 带载荷行本波一律不纳"); return false; }

            plan = new StructuredDrawDeckWave2KeywordPlan
            {
                CardId = card.Id, TriggerNumber = w.TriggerNumber, Keyword = w.Keyword, AbilityIndex = w.AbilityIndex, LogicIndex = 0,
                Ca = w.Ca, Pa = w.Pa, IncludeMinions = w.IncludeMinions, IncludeSpells = w.IncludeSpells, KeywordFilter = w.KeywordFilter,
                MaxTargets = w.MaxTargets, TargetSelectMethod = w.TargetSelectMethod, Logic = lg,
            };
            return true;
        }

        /// <summary>请求的关键词是不是这一行 truth trigger 对应的那个原版触发名（rally→ThisCardPlayed / slay→Slay / regiment→Regiment / cruelty→Cruelty …）。</summary>
        static bool Dd2KeywordMatchesPlan(string keyword, StructuredDrawDeckWave2KeywordPlan plan)
        {
            if (string.IsNullOrEmpty(keyword) || plan == null) return false;
            if (!string.Equals(keyword, plan.Keyword, StringComparison.OrdinalIgnoreCase)) return false;
            string req = TriggerNameOfKeyword(keyword);
            if (req == null) return false;
            string rowName;
            if (!CardDef.TryAbilityTriggerNameOfNumber(plan.TriggerNumber, out rowName)) return false;
            return string.Equals(req, rowName, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>关键词入口 owner（RuleCore.FireTriggerAt 两处闸 OR 进来）：白名单卡 + 形状闸全过 + 关键词正是该行通道。</summary>
        internal static bool StructuredDrawDeckOwnsKeyword(CardDef card, string keyword)
        {
            StructuredDrawDeckWave2KeywordPlan p;
            return TryGetStructuredDrawDeckWave2KeywordPlan(card, out p) && Dd2KeywordMatchesPlan(keyword, p);
        }

        public static bool StructuredDrawDeckOwnsKeywordForTest(CardDef card, string keyword) { return StructuredDrawDeckOwnsKeyword(card, keyword); }

        /// <summary>
        /// 单位关键词路 fallback（由 `StructuredAbilityPilot.ExecuteStructuredPilotKeyword` 在 pilot15 / B02 都未命中后转来）。
        /// 命中 ⇒ 结构化定向抽牌并返回实际抽到的张数；否则返回 0（不碰任何状态）。
        /// </summary>
        internal static int ExecuteStructuredDrawDeckKeyword(BattleContext ctx, UnitState carrier, string keyword, UnitState chosen)
        {
            if (ctx == null || carrier == null || carrier.Card == null) return 0;
            StructuredDrawDeckWave2KeywordPlan plan;
            if (!TryGetStructuredDrawDeckWave2KeywordPlan(carrier.Card, out plan)) return 0;
            if (!Dd2KeywordMatchesPlan(keyword, plan)) return 0;
            int owner = -1;
            if (carrier.OwnerSeat >= 0) owner = carrier.OwnerSeat; else FindUnit(ctx, carrier, out owner, out _);
            if (owner < 0 || owner > 1 || ctx.Players == null || ctx.Players[owner] == null)
            {
                ctx.Log("⚠️ B06 波2 定向抽牌：「" + carrier.Name + "」找不到 owner ⇒ 本行不结算");
                return 0;
            }
            StructuredDrawDeckExecutionsForTest++;
            return RunStructuredDrawDeckWave2Keyword(ctx, owner, plan, "结构化B06波2·" + plan.CardId + "·" + plan.Keyword);
        }

        /// <summary>
        /// 原版 `AbilityLogic__PlayAbility.c:1439-1454` + `AbilityLogic__AddDrawCard.c:19-68` + `AbilityLogic__GetTargets.c:961-971/1080-1095/1160-1388` +
        /// `BattleManager__AddDrawSpecificCard.c` / `DrawCardFromDeck.c` 的等价结构化执行体（只处理本表白名单形状）。
        /// </summary>
        static int RunStructuredDrawDeckWave2Keyword(BattleContext ctx, int owner, StructuredDrawDeckWave2KeywordPlan plan, string by)
        {
            if (ctx == null || plan == null || ctx.Players == null || ctx.Players[owner] == null) return 0;
            int pa = plan.Pa;
            if (pa != 0 && pa != 10 && pa != 20)
            {
                ctx.Log(by + "：playersAffected=" + pa + " 不在原版 {0 Both,10 Self,20 Enemy} ⇒ 不结算");
                return 0;
            }
            var ps = ctx.Players[owner];
            // ① 候选池：施放者自己牌库、原版下标 0→末尾（= 顶→底；我们 Deck 末尾为顶 ⇒ 从 Count-1 递减）。
            var candidates = new List<CardInstance>();
            if (ps.Deck != null)
            {
                for (int i = ps.Deck.Count - 1; i >= 0; i--)
                {
                    var inst = ps.Deck[i];
                    if (inst == null || inst.Card == null) continue;
                    if (Dd2DeckCardPasses(inst.Card, plan, by)) candidates.Add(inst);
                }
            }
            // ② 取 maxTargets 张：候选数 <= maxTargets 原样全取（不掷骰）；否则按 targetSelectMethod 裁（本表只 0 随机 / 7 取最前）。
            var picks = Dd2PickTargets(ctx, candidates, plan);
            // ③ 原版两次 AddDrawCard 调用：targets 全属施放者一侧，只有「抽牌方 == 施放者」那一次会真的调用 AddDrawSpecificCard。
            int attempts = 0;
            if (pa == 0 || pa == 10) attempts += Dd2DrawSpecificForSide(ctx, owner, picks, by);
            // pa==0/20 的第二次调用：同一份 targets（施放者牌库里的友方卡）里没有属于另一侧的卡 ⇒ 原版 `AddDrawCard.c:50` 一张都不过；这里不碰对手任何区域。
            ctx.Log(by + "：`chosenAbility 0`（drawCard·牌库定向抽牌 ta=65）pa=" + pa + " 从己方牌库 " + (ps.Deck == null ? 0 : ps.Deck.Count) + " 张里筛出 " + candidates.Count
                + " 张候选（includeMinions=" + plan.IncludeMinions + " includeSpells=" + plan.IncludeSpells + " keywordFilter=" + plan.KeywordFilter + " maxTargets=" + plan.MaxTargets
                + " selectMethod=" + plan.TargetSelectMethod + "）⇒ 选中 " + picks.Count + " 张、调用 AddDrawSpecificCard " + attempts + " 次（原版 `AbilityLogic__AddDrawCard.c:42-68`；抽牌口 = DrawCardFromDeck 的 specific 支）");
            return attempts;
        }

        /// <summary>
        /// 候选筛：`BattleManager__GetCardsInDeck.c` 的卡种/状态门 + `FilterMethods__CheckIfMeetsCriteria.c` 对牌库卡的 friendly/卡种/keywordFilter 格。
        /// 本表形状闸保证其余 criteria 格全 0（原版对这些格是 no-op），这里逐格只做已钉死的几项。
        /// </summary>
        static bool Dd2DeckCardPasses(CardDef c, StructuredDrawDeckWave2KeywordPlan plan, string by)
        {
            if (c == null) return false;
            string type = c.Type ?? "";
            // GetCardsInDeck：Hero 永远不收；Whispers 永远不收（本池 0 张；Remnant 实例不进 Deck 列表）。
            if (type == "hero" || type == "whispers") return false;
            bool isMinion = type == "unit";
            bool isTacticLike = type == "tactic" || type == "defence" || type == "enchantment";
            if (isMinion && plan.IncludeMinions == 0) return false;
            if (isTacticLike && plan.IncludeSpells == 0) return false;
            if (!isMinion && !isTacticLike) return false;   // 本池 truth cardType 只有 0/10/20；其它类型不在本表审计范围
            // CheckIfMeetsCriteria：Minion(0) 要 includeMinions、Tactic(20) 要 includeSpells（已在上面判）；keywordFilter 数值全等。
            if (plan.KeywordFilter != 0)
            {
                string gap;
                bool? kw = TargetCriteriaEval.KeywordHas(c, plan.KeywordFilter, out gap);
                if (kw == null) { NoteStructuredDrawDeckWave2ShapeDrift(plan.CardId, "候选卡 keyword 判不了：" + (gap ?? "?")); return false; }
                if (!kw.Value) return false;
            }
            return true;
        }

        /// <summary>原版 `AbilityLogic__GetTargets.c:1160-1388` 的裁剪（本表 maxTargets=1；目标池已按顶→底序排好）。</summary>
        static List<CardInstance> Dd2PickTargets(BattleContext ctx, List<CardInstance> candidates, StructuredDrawDeckWave2KeywordPlan plan)
        {
            var picks = new List<CardInstance>();
            if (candidates == null || candidates.Count == 0) return picks;
            int maxT = plan.MaxTargets;
            if (maxT <= 0 || candidates.Count <= maxT) { picks.AddRange(candidates); return picks; }   // 不裁、不掷骰
            if (plan.TargetSelectMethod == 7)
            {
                // `AbilityLogic__GetTargets.c` case 7：按候选表序取前 maxTargets 张（不掷骰）⇒ 从顶往下第一张合格牌。
                for (int i = 0; i < maxT && i < candidates.Count; i++) picks.Add(candidates[i]);
                return picks;
            }
            // default（targetSelectMethod==0）：每次 GetRandomInt(0, 当前个数) 取一张并从候选移除（Ghidra `.c:1249-1273` 的单次调用；同 ctx 预烧随机表）。
            var copy = new List<CardInstance>(candidates);
            for (int i = 0; i < maxT && copy.Count > 0; i++)
            {
                int idx = ctx.GetRandomInt(0, copy.Count);
                picks.Add(copy[idx]);
                copy.RemoveAt(idx);
            }
            return picks;
        }

        /// <summary>逐张调原版 `AddDrawSpecificCard` 等价的抽牌（本表 maxTargets=1 ⇒ 最多 1 张）。</summary>
        static int Dd2DrawSpecificForSide(BattleContext ctx, int side, List<CardInstance> picks, string by)
        {
            int n = 0;
            if (picks == null) return 0;
            for (int i = 0; i < picks.Count && !ctx.IsOver; i++)
            {
                if (Dd2DrawSpecificInstance(ctx, side, picks[i], by)) n++;
            }
            return n;
        }

        /// <summary>
        /// 原版 `BattleManager__AddDrawSpecificCard.c` + `_ResolveDrawCard_d__432__MoveNext.c:183-200/271-295` + `BattleManager__DrawCardFromDeck.c:20-62`：
        ///   · 目标在牌库（含顶牌）⇒ 抽的就是目标；目标为空/不在牌库（理论到不了）⇒ 抽牌库顶；
        ///   · 入队时对目标置 `cardState 16 (inDeckDrawing)`；离库清；离库后的手牌上限/满手进墓地/抽到广播/draw trap 记账/本回合抽到记账全部复用
        ///     `RuleCore.Draw` 的同一批内部原语（`AddCardToHandWithinLimit` / `DrawReferentScope` / `BeginAction` / `DrawCore`），⛔ 不另写第二套抽牌规则。
        ///   · 牌库空 ⇒ 与 `RuleCore.Draw`/原版 `_ResolveDrawCard` 牌库空支一致走疲劳（本表候选来自牌库：空库时候选必为 0，根本不会调到这里）。
        /// </summary>
        static bool Dd2DrawSpecificInstance(BattleContext ctx, int side, CardInstance specific, string by)
        {
            var ps = ctx.Players[side];
            if (ps == null) return false;
            if (ps.Deck == null || ps.Deck.Count == 0) { Draw(ctx, side); return true; }   // 原版空库 → ResolveFatigue；RuleCore.Draw 等价
            CardInstance inst = (specific != null && ps.Deck.Contains(specific)) ? specific : ps.Deck[ps.Deck.Count - 1];
            if (inst == null) return false;
            // 原版 AddDrawSpecificCard.c:32 对目标 SetAsDeckDrawing（cardState 16）；我们同一张旁表 `DeckDrawingInstanceIds`。
            ctx.DeckDrawingInstanceIds.Add(inst.Id);
            ps.Deck.Remove(inst);                               // 原版 case 5 RemoveCardFromDeck（按引用 Remove，其余牌相对序不变、不洗牌）
            bool landed = AddCardToHandWithinLimit(ctx, side, inst);   // 原版 _AddDrawnCardToHand：Count < Max 才进手，否则刚抽的这张 SendToCemetery
            ClearDeckDrawingMark(ctx, inst);
            if (!landed) ctx.Emit(EvtKind.Draw, side, -1, inst.Card.Name, effect: "handFull", instanceId: inst.Id);
            using (DrawReferentScope.Seed(ctx, inst))
            using (BeginAction(ctx))
            {
                DrawCore(ctx, side, inst, true);                 // asDraw=true：广播 Draw / EvtKind.Draw（非换牌期）/ DrawnThisTurn=true，与 RuleCore.Draw 逐句相同
            }
            ctx.Log(by + "：定向抽到「" + inst.Card.Name + "」" + (landed ? "进手牌" : "手牌已满 ⇒ 进墓地") + "（specific=" + (specific != null && ReferenceEquals(inst, specific)) + "）");
            return true;
        }
    }
}
