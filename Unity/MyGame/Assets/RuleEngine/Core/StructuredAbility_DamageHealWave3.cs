// StructuredAbility_DamageHealWave3.cs — 会话 473 · B02「伤害与治疗族」波 3（普通 ability 行 · 剩余无架构阻断的 10 行）
//
// 范围：`_tmp_view/s469_b02/notes.md` §3 的 268 行 legacy_unowned 里，**全部原因不含**
//   `sibling_payload` / `card_multi_ability_or_multi_logic` / `ability_gate_extras` 的 11 行中，
//   走现有三条普通 ability 入口（兵种关键词路 · 兵种数值触发路 · 战术/防御正文路）可接管的 **10 行 / 10 卡**：
//     · BL42  Traitors' Hate（战术）          Deal 2 damage to all units                      · truth targetCriteria 缺席=全零=any(0)
//     · AM53  Artillery Strike（战术）         Deal 3-5 damage to two random enemies           · type5/vo90 逐目标掷 + 随机取 2 + cond220 排除将死
//     · DA24  Company Champion（Slay 120）     Deal 3 damage to the enemy with highest Attack   · 条件筛 + targetSelectMethod=1 highestAttack
//     · GOF60 Tankbusta（Rally 0）             Deal 4 damage to a random enemy Vehicle          · keywordFilter=10(Vehicle) + 随机取 1
//     · SAU73 Annihilation Barge（Artifice 560）Deal 3 damage to the enemy with lowest Health   · ta=240 lowestHealth（GetLowestHealthUnit）
//     · UM72  Predator Annihilator（Codex 145） Deal 3 damage to the enemy with highest Attack   · 同 DA24 + includeRemnants=1
//     · UM79  Primaris Eradicator（Codex 145）  Deal 4 damage to a random enemy with Armour     · conditionsFilter=244 hasArmour + 随机取 1
//     · SW30  Terminator Rune Priest（Rally 0） Deal 2-3 damage to all enemies with Hunt Mark   · traitsFilter=1260 + type5/vo90 逐目标掷（无 maxTargets）
//     · BL31  Maulerfiend（Strike 580）        Deal 1 damage to all enemies for each Dark Pact   · valueOptions=202（己方在场非残骸随从的 markOfChaos 求和）
//     · SOR14 Amalia Novena（Rally 0）          Deal damage to an enemy troop equal to your Faith · valueOptions=204（施放方当前 Faith）
//   **未纳**：AM67 Aquilon Servo-Sentry（notes 唯一原因只剩 target:ta10_filtered_or_random 的那一行）—— 它的 truth trigger=40 `TurnEnd`，
//   引擎里 TurnEnd 走的是 `EffectResolver.ResolveAtTurn` 的 **at-turn 文本 job**（`AtTurnUnitJobDeferred → ResolveOps`），
//   不是现有 ca10 的三个结构化入口（关键词/数值触发/战术正文）；本波⛔ 不为它新开第四条架构通道，留旧路并登记（_tmp_view/s473_battle/b02w3/notes.md）。
//   其余 257 行命中架构阻断（multi ability/logic 197 · ability_gate_extras 113 · sibling_payload 106，非互斥），一律不碰。
//
// ── 原版第一权威（均本轮现读；`out_il2csharp` = `d:/2/tools/cpp2il/out_il2csharp/Assembly-CSharp/`，`decomp_full` = `d:/2/tools/decomp_full/`）──
//   · ca10 doDamage：`AbilityLogic__PlayAbility.c:1461-1508`（case 10/13；`out_il2csharp/AbilityLogic.cs:452-476`）
//       damageCriteria(min/max/valueOptions/type) → `GetValueFromCriteria(...)` 算一次 → 建一个 DamageInfo → `DealMultiDamage(...)` 打整张目标表。
//       `valueOptions != RandomizedOnResolution(90) && damageType == Random(5)` ⇒ LogError + 把类型清 0（只影响不合法的 type5；本波两条 type5 都是 vo90）。
//   · GetValueFromCriteria（`AbilityLogic__GetValueFromCriteria.c`；`out_il2csharp/AbilityLogic.cs:5061-5436`）：
//       vo0（`:32-36`）min==max ⇒ 直接返回 min；vo90（`:130-132`）返回 min（`out_il2csharp:5207-5212`）；
//       vo202 = 0xca（`:288-320`；out:5366-5391）：`GetUnitsInPlayPooledList(inclHero:false, inclMinions:true, inclHeroParts:false, inclWeapons:0,
//          inclRemnants:0, inclPlayer:thisCard.isPlayer, inclEnemy:!thisCard.isPlayer, includeDying:0)` → 逐单位 `GetCurrentTraitValueWithModifiers(0x14a=330 markOfChaos)`
//          求和 `sum` → 返回 `minValue + sum * maxValue`（⇒ BL31 = 0 + sum×1）；只数**己方在场、非残骸随从**（不含督军/残骸/敌方；`BattleManager.cs:19739` 的 incl 闸）。
//       vo204 = 0xcc（`:325-333`；out:5401-5405）：`manager.GetPlayerManager(thisCard.isPlayer).GetCurrentFaith()` **直接 return**（不乘 min、不看 max；我方 `PlayerState.GetCurrentFaith()` = `Faith`）。
//   · CardScript.GetAdjustedDamage（`CardScript__GetAdjustedDamage.c:23-30`；out_il2csharp/CardScript.cs）：damageType ∈ 掩码 `0x1420`（bit5/10/12）⇒ 每目标
//       `GetRandomInt(damageValue, secondaryValue+1)`；type5 → 最终归一 0。ca10 建 DamageInfo 时 damageValue=GetValueFromCriteria 结果（vo90=min）、secondary=maxDamage
//       ⇒ **每个目标独立掷 [min,max] 双闭**（与波 2b 同一条已用公式）。
//   · 目标池/裁剪 `AbilityLogic__GetTargets.c`（out_il2csharp/AbilityLogic.cs:3171-4200）：
//       ta10 allFiltered（`:972-989`；out:3865-3866）→ `GetUnitsInPlayList(inclHero, inclMinions, inclHeroParts, inclWeapons, inclRemnants, 本方?, 异方?, 0)`
//         → 逐候选 `FilterMethods.CheckIfMeetsCriteria` → 末尾 `maxTargets` 裁剪。
//       ta30 target（`:192-207`；out:3199-3209）→ 只放 `targetCard`（非 null 时）；其余 criteria 不筛不裁。
//       ta0 any（`:884-892`；out:3824-3827）→ `GetUnitsInPlayList(false, inclHero:true, inclMinions:1, inclHeroParts:1, inclWeapons:1, inclRemnants:1, inclPlayer:1, inclEnemy:1, includeDying:1)`
//         = 双方在场全部单位（含双方督军/残骸/将死），之后 `CheckIfMeetsCriteria` 对 ta=any 恒 true（`TargetCriteriaEval.Matches` case 0）。
//       ta240 lowestHealth（`:835-843`；out:3788-3793）→ 候选只一个 `BattleManager.GetLowestHealthUnit(flag2)`：flag2 = thisCard.isPlayer ? friendlyUnits!=0 : enemyUnits!=0
//         （out:3229-3258）。`BattleManager__GetLowestHealthUnit.c`（out_il2csharp/BattleManager.cs:20764-20836）：遍历 `unitsInPlay`（= 进场追加序 = 我方 `UnitState.PlayOrder`）
//         取该侧「在场 ∧ 非 Tactic/Whispers ∧ 非残骸 ∧ !EnoughPendingDamageToDie」的随从；初始 best = 该侧督军；逐个 `candidate.Health < best.Health`（严格小于）才替换
//         ⇒ 并列督军优先、随从间先进场者优先；没有任何随从低于督军时返回督军。
//       maxTargets 裁剪（`:1164-1365`；out:4015-4140）：仅当 `maxTargets>=1 ∧ 候选数>maxTargets` 才裁：
//         · selectMethod=0 random（default；`:1252-1273`）：循环 maxTargets 次 `GetRandomInt(0,Count)` 取一个并 RemoveAt（单次抽取；沿用波 2a 已用算式）；
//         · selectMethod=1 highestAttack（`:1171-1214`；out:4044-4062）：`OrderBy(unit => unit.isRemnant)`（非残骸在前）`ThenByDescending(unit => unit.GetHighestAttackValue())`，
//           `GetHighestAttackValue = max(CurrentMeleeAttack, CurrentRangeAttack)`（`CardScript__GetHighestAttackValue.c:5-13`；out_il2csharp/CardScript.cs:13702-13709），稳定排序（并列保持池序=PlayOrder）→ `Take(maxTargets)`。
//   · 条件筛（复用 `TargetCriteriaEval.Matches` / `ConditionEval.MeetsUnit`，本轮未改它们）：
//       conditionsFilter=220 excludeCondition=1 → 排除 dealtKillDmg（= 将死 `EnoughPendingDamageToDie`）；244 hasArmour → `u.Armor > 0`；
//       keywordFilter=10 → `CardDef.KeywordId == Keyword.Vehicle(10)`；traitsFilter=1260 → `u.Has("huntmark")`（DefinedTrait.huntMark=1260）。
//
// ── 实现边界（⛔ 不另造公式）────────────────────────────────────────────────────────────────────
//   · 数值：vo0 固定值（min==max）；vo90 type5 每目标 `ctx.GetRandomInt(min,max+1)`；vo202 `Amount + Σ己方在场非残骸随从 KwValue(markOfChaos) × MaxAmount`；
//     vo204 `ctx.Players[owner].GetCurrentFaith()`。前者复用波 2b 已入表的同一算式；后两者按上面 out_il2csharp 原文逐句。
//   · 伤害逐目标 → 唯一口 `RuleCore.Hurt`（参数口径同波 1/2：deathType = `DeathTypeOfSource(ctx, DamageType)` · kind=Spell · actingCard=载体或 null）。
//   · 波 3 的候选池次序 = 原版 `unitsInPlay` 追加序：筛选完 `StableSortByPlayOrder(kept, u => u.PlayOrder)`；随机抽取/highestAttack 的并列都以它为池序。
//   · 不改波 1/2a/2b 三张表与其执行体；未命中/形状漂移 ⇒ 返回 false/null，由旧路 `ResolveOps` 接管（⛔ 不半执行）。
//   · 与旧路单 owner：`FireTriggerAt` 的 `structuredPilotOwned`、`PlayTacticBodyDeferred` 的 `RunTacticBodyOpsWithDamageHealOwner` 已在会话 469 接好；
//     本文件只把原 `StructuredDamageHealOwns*` 的口径经 `|| StructuredDamageHealWave3Owns*` 扩进来，命中即整行结构化、旧 `ResolveOps` 不跑。
using System;
using System.Collections.Generic;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        /// <summary>波 3 一行：truth 形状 + 入口通道的审计快照（字段含义同 `StructuredDamageHealRow`，另加 keyword/trait 筛选四格）。</summary>
        sealed class StructuredDamageHealWave3Row
        {
            public string CardId;
            public int TriggerNumber;
            /// <summary>关键词路的关键词；`null` = 战术/防御正文路。</summary>
            public string Keyword;
            public int Ca;
            public int Ta;
            public int Amount, MaxAmount;
            public int DamageType, ValueOptions;
            public int FriendlyUnits, EnemyUnits, IncludeHero, IncludeMinions, IncludeRemnants;
            public int ConditionsFilter, ExcludeCondition, MaxTargets, TargetSelectMethod;
            public int KeywordFilter, ExcludeRace, TraitsFilter, ExcludeTrait;
        }

        sealed class StructuredDamageHealWave3Plan
        {
            public StructuredDamageHealWave3Row Row;
            public string CardId;
            public int TriggerNumber;
            public int Ca;
            public int Ta;
            public string Keyword;
            public bool TacticLane;
            public CardAbilitiesTruth.LogicDto Logic;
        }

        static StructuredDamageHealWave3Row DhW3Row(string id, int trigger, string keyword, int ca, int ta, int amount,
                                                    int enemy = 0, int hero = 0, int minions = 0, int remnants = 0,
                                                    int cond = 0, int excludeCond = 0, int maxTargets = 0, int selectMethod = 0,
                                                    int keywordFilter = 0, int traitsFilter = 0, int excludeTrait = 0, int excludeRace = 0,
                                                    int maxAmount = -1, int damageType = 0, int valueOptions = 0)
        {
            return new StructuredDamageHealWave3Row
            {
                CardId = id, TriggerNumber = trigger, Keyword = keyword, Ca = ca, Ta = ta, Amount = amount,
                MaxAmount = maxAmount < 0 ? amount : maxAmount, DamageType = damageType, ValueOptions = valueOptions,
                FriendlyUnits = 0, EnemyUnits = enemy, IncludeHero = hero, IncludeMinions = minions, IncludeRemnants = remnants,
                ConditionsFilter = cond, ExcludeCondition = excludeCond, MaxTargets = maxTargets, TargetSelectMethod = selectMethod,
                KeywordFilter = keywordFilter, ExcludeRace = excludeRace, TraitsFilter = traitsFilter, ExcludeTrait = excludeTrait,
            };
        }

        /// <summary>
        /// 波 3 白名单（10 行 / 10 卡）。逐行 = live cards_truth 的审计快照 + 入口通道；⛔ 别按名字/前缀批量放行。
        /// 形状漂移（多/少任一字段、值变了、目标筛变了）⇒ `TryGetStructuredDamageHealWave3Plan` 返回 false ⇒ 整条回落旧路并出声。
        /// </summary>
        static readonly StructuredDamageHealWave3Row[] _structuredDamageHealWave3Rows =
        {
            // ── 战术正文路（Keyword=null；TriggerNumber 仍是 truth trigger=0）────────────────────────────
            DhW3Row("BL42", trigger: 0, keyword: null, ca: 10, ta: 0, amount: 2),
                // Traitors' Hate · Deal 2 damage to all units —— truth 省略 targetCriteria（= 全零 DTO = ta any(0)；raw full_raw.cardAbilities[0].targetCriteria 存在且逐格 0）
            DhW3Row("AM53", trigger: 0, keyword: null, ca: 10, ta: 10, amount: 3, maxAmount: 5, damageType: 5, valueOptions: 90,
                    enemy: 1, hero: 1, minions: 1, remnants: 1, cond: 220, excludeCond: 1, maxTargets: 2),
                // Artillery Strike · Deal 3-5 damage to two random enemies —— type5/vo90 每目标独立掷 + 随机取 2（排除将死）

            // ── 兵种关键词路（FireTriggerAt → ExecuteStructuredPilotKeyword → 本文件）────────────────────
            DhW3Row("DA24", trigger: 120, keyword: KeywordTable.Slay, ca: 10, ta: 10, amount: 3,
                    enemy: 1, hero: 1, minions: 1, cond: 220, excludeCond: 1, maxTargets: 1, selectMethod: 1),
                // Company Champion · Slay: Deal 3 damage to the enemy with highest Attack —— 随机池先条件筛，再按攻击最高取 1
            DhW3Row("GOF60", trigger: 0, keyword: KeywordTable.Rally, ca: 10, ta: 10, amount: 4,
                    enemy: 1, minions: 1, keywordFilter: 10, maxTargets: 1),
                // Tankbusta · Rally: Deal 4 damage to a random enemy Vehicle —— keywordFilter=10 Vehicle，仅敌方随从，随机取 1
            DhW3Row("SAU73", trigger: 560, keyword: KeywordTable.Artifice, ca: 10, ta: 240, amount: 3, enemy: 1),
                // Annihilation Barge · Artifice: Deal 3 damage to the enemy with lowest Health —— ta240 GetLowestHealthUnit（敌侧）
            DhW3Row("UM72", trigger: 145, keyword: KeywordTable.Codex, ca: 10, ta: 10, amount: 3,
                    enemy: 1, hero: 1, minions: 1, remnants: 1, cond: 220, excludeCond: 1, maxTargets: 1, selectMethod: 1),
                // Predator Annihilator · Codex: Deal 3 damage to the enemy with highest Attack —— 同 DA24，候选含残骸（残骸排在非残骸之后）
            DhW3Row("UM79", trigger: 145, keyword: KeywordTable.Codex, ca: 10, ta: 10, amount: 4,
                    enemy: 1, hero: 1, minions: 1, cond: 244, maxTargets: 1),
                // Primaris Eradicator · Codex: Deal 4 damage to a random enemy with Armour —— conditionsFilter=244 hasArmour，随机取 1
            DhW3Row("SW30", trigger: 0, keyword: KeywordTable.Rally, ca: 10, ta: 10, amount: 2, maxAmount: 3, damageType: 5, valueOptions: 90,
                    enemy: 1, hero: 1, minions: 1, traitsFilter: 1260),
                // Terminator Rune Priest · Deal 2-3 damage to all enemies with Hunt Mark —— traitsFilter=1260，全部合格目标逐个独立掷 [2,3]
            DhW3Row("BL31", trigger: 580, keyword: KeywordTable.Strike, ca: 10, ta: 10, amount: 0, maxAmount: 1, valueOptions: 202,
                    enemy: 1, hero: 1, minions: 1, remnants: 1),
                // Maulerfiend · Strike: Deal 1 damage to all enemies for each Dark Pact on your troops —— vo202：0 + Σ己方在场非残骸随从 markOfChaos × 1
            DhW3Row("SOR14", trigger: 0, keyword: KeywordTable.Rally, ca: 10, ta: 30, amount: 0, maxAmount: 0, valueOptions: 204),
                // Amalia Novena · Rally: Deal damage to an enemy troop equal to your Faith —— ta30 点定目标；vo204 = 施放方当前 Faith
        };

        /// <summary>波 3 结构化执行次数（只增；Editor 单 owner 灭自证用；⛔ 不参与规则）。</summary>
        public static int StructuredDamageHealWave3ExecutionsForTest { get; private set; }
        public static void ResetStructuredDamageHealWave3ForTest() { StructuredDamageHealWave3ExecutionsForTest = 0; }
        public static int StructuredDamageHealWave3CountForTest { get { return _structuredDamageHealWave3Rows.Length; } }
        /// <summary>波1+2a+2b+3 合计（旧三表的 43 口径另见 `StructuredDamageHealTotalCountForTest`，保持 43 不动）。</summary>
        public static int StructuredDamageHealOverallCountForTest { get { return _structuredDamageHealRows.Length + _structuredDamageHealWave2Rows.Length + _structuredDamageHealWave2BRows.Length + _structuredDamageHealWave3Rows.Length; } }
        public static string[] StructuredDamageHealWave3IdsForTest()
        {
            var ids = new string[_structuredDamageHealWave3Rows.Length];
            for (int i = 0; i < ids.Length; i++) ids[i] = _structuredDamageHealWave3Rows[i].CardId;
            return ids;
        }

        static StructuredDamageHealWave3Row FindStructuredDamageHealWave3Row(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < _structuredDamageHealWave3Rows.Length; i++)
                if (string.Equals(_structuredDamageHealWave3Rows[i].CardId, id, StringComparison.Ordinal)) return _structuredDamageHealWave3Rows[i];
            return null;
        }

        /// <summary>波3 truth 形状闸：targetCriteria 逐格等于审计快照（含 keywordFilter/excludeRace/traitsFilter/excludeTrait 四格）。</summary>
        static bool DhW3CriteriaMatchesRow(CardAbilitiesTruth.CriteriaDto c, StructuredDamageHealWave3Row w)
        {
            if (c == null) return false;
            if (c.targetsAffected != w.Ta) return false;
            if (c.friendlyUnits != w.FriendlyUnits || c.enemyUnits != w.EnemyUnits) return false;
            if (c.includeHero != w.IncludeHero || c.includeMinions != w.IncludeMinions || c.includeRemnants != w.IncludeRemnants) return false;
            if (c.includeSpells != 0 || c.includeWhispers != 0 || c.includeWeapons != 0 || c.includeHeroParts != 0) return false;
            if (c.includeSelf != 0 || c.excludeNotSelf != 0 || c.excludeSimilarCards != 0 || c.excludeTargetted != 0) return false;
            if (c.excludeFriendlyHero != 0 || c.excludeEnemyHero != 0) return false;
            if (c.chosenArmy != 0 || c.armyFilter != 0 || c.excludeRace != w.ExcludeRace) return false;
            if (c.keywordFilter != w.KeywordFilter || c.traitsFilter != w.TraitsFilter || c.excludeTrait != w.ExcludeTrait) return false;
            if (c.conditionsFilter != w.ConditionsFilter || c.excludeCondition != w.ExcludeCondition) return false;
            if (c.maxTargets != w.MaxTargets || c.targetSelectMethod != w.TargetSelectMethod) return false;
            if (c.attackFilter != 0 || c.attackFilterOption != 0 || c.currentHealthFilter != 0 || c.currentHealthFilterOption != 0) return false;
            if (c.manaCostFilter != 0 || c.manaCostFilterOption != 0 || c.rarityFilter != 0 || c.rarityFilterOption != 0) return false;
            if (c.spellType != 0 || c.selectFromChooseResolution != 0) return false;
            if (c.filterSpecificCards != null && c.filterSpecificCards.Length > 0) return false;
            if (c.excludeEnchantments != null && c.excludeEnchantments.Length > 0) return false;
            return true;
        }

        static readonly HashSet<string> _structuredDamageHealWave3DriftNoted = new HashSet<string>(StringComparer.Ordinal);

        static void NoteStructuredDamageHealWave3Drift(string cardId, string why)
        {
            if (string.IsNullOrEmpty(cardId) || !_structuredDamageHealWave3DriftNoted.Add(cardId)) return;
            UnityEngine.Debug.LogWarning("[B02-DH-W3] 波3白名单卡「" + cardId + "」的 truth 形状与审计快照不符（" + why
                + "）⇒ 本卡整条回落旧路（⛔ 不半执行、不猜）。");
        }

        /// <summary>波3 严格形状闸：白名单卡 + live truth 逐字段等于审计快照才返回 true；否则 false（旧路接管）。</summary>
        static bool TryGetStructuredDamageHealWave3Plan(CardDef card, out StructuredDamageHealWave3Plan plan)
        {
            plan = null;
            if (card == null || string.IsNullOrEmpty(card.Id)) return false;
            var w = FindStructuredDamageHealWave3Row(card.Id);
            if (w == null) return false;
            var tc = CardAbilitiesTruth.Find(card.Id);
            if (tc == null || tc.abilities == null || tc.abilities.Length != 1) { NoteStructuredDamageHealWave3Drift(card.Id, "truth 缺卡 / abilities 不唯一"); return false; }
            var ab = tc.abilities[0];
            if (ab == null) { NoteStructuredDamageHealWave3Drift(card.Id, "ability[0] 空"); return false; }
            if (ab.trigger != w.TriggerNumber || ab.triggerValue != 0 || ab.priority != 0 || ab.abilityContext != 0 || ab.randomAbilityChoice != 0)
            { NoteStructuredDamageHealWave3Drift(card.Id, "ability 头字段漂移 trig=" + ab.trigger + " tv=" + ab.triggerValue + " prio=" + ab.priority + " ctx=" + ab.abilityContext + " rac=" + ab.randomAbilityChoice); return false; }
            if (!TruthCriteriaAbsent(ab.actingCardCriteria) || !TruthCriteriaAbsent(ab.targetCriteria)
                || !TruthCriteriaAbsent(ab.boardCriteria) || !TruthCriteriaAbsent(ab.multiCountCriteria))
            { NoteStructuredDamageHealWave3Drift(card.Id, "ability 级 criteria 非空（带闸门条件的行不归本表）"); return false; }
            if (ab.logic == null || ab.logic.Length != 1) { NoteStructuredDamageHealWave3Drift(card.Id, "logic 行数≠1"); return false; }
            var lg = ab.logic[0];
            if (lg == null) { NoteStructuredDamageHealWave3Drift(card.Id, "logic[0] 空"); return false; }
            if (lg.chosenAbility != w.Ca) { NoteStructuredDamageHealWave3Drift(card.Id, "ca 漂移 " + lg.chosenAbility); return false; }
            if (lg.playersAffected != 0 || lg.furtherMultiplier != 0 || lg.chanceOfHappening != 0 || lg.checkIfCasterInPlay != 0)
            { NoteStructuredDamageHealWave3Drift(card.Id, "pa/fm/chance/checkIfCasterInPlay 非零"); return false; }
            if (!TruthCriteriaAbsent(lg.multiplier)) { NoteStructuredDamageHealWave3Drift(card.Id, "multiplier 非空"); return false; }
            if (w.Ta == 0)
            {
                // BL42：truth 省略 targetCriteria；Unity JsonUtility 物化为非 null 全 0 DTO（= 原版 SO 上那把全 0 的 TargetCriteria 对象）⇒ 必须是「全零缺席」语义，不接受任何真筛选。
                if (!TruthCriteriaAbsent(lg.targetCriteria)) { NoteStructuredDamageHealWave3Drift(card.Id, "ta=0(any) 但 targetCriteria 非全零"); return false; }
            }
            else if (!DhW3CriteriaMatchesRow(lg.targetCriteria, w)) { NoteStructuredDamageHealWave3Drift(card.Id, "targetCriteria 与快照不一致"); return false; }
            if (!PilotTruthBuffNeutral(lg.buff) || !PilotTruthHandBuffNeutral(lg.handBuff) || !PilotTruthManaNeutral(lg.manaBuff) || !PilotTruthSummonNeutral(lg.summon))
            { NoteStructuredDamageHealWave3Drift(card.Id, "附带非本族载荷（buff/handBuff/manaBuff/summon）"); return false; }
            var d = lg.damage;
            if (d == null || d.valueOptions != w.ValueOptions || d.damageType != w.DamageType || d.minDamage != w.Amount || d.maxDamage != w.MaxAmount || !PilotTruthHealNeutral(lg.heal))
            { NoteStructuredDamageHealWave3Drift(card.Id, "damage 载荷与快照不一致（type=" + w.DamageType + " vo=" + w.ValueOptions + " min/max=" + w.Amount + "/" + w.MaxAmount + "）"); return false; }
            plan = new StructuredDamageHealWave3Plan
            {
                Row = w, CardId = card.Id, TriggerNumber = w.TriggerNumber, Ca = w.Ca, Ta = w.Ta, Keyword = w.Keyword,
                TacticLane = w.Keyword == null, Logic = lg,
            };
            return true;
        }

        static bool DhW3KeywordMatchesPlan(string keyword, StructuredDamageHealWave3Plan plan)
        {
            if (plan == null || plan.TacticLane || string.IsNullOrEmpty(plan.Keyword) || string.IsNullOrEmpty(keyword)) return false;
            string reqName = TriggerNameOfKeyword(keyword);
            string rowName;
            if (reqName == null || !CardDef.TryAbilityTriggerNameOfNumber(plan.TriggerNumber, out rowName)) return false;
            return string.Equals(reqName, rowName, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>波3 关键词入口 owner：白名单卡 + 该关键词映射到的原版 trigger 名 == 该行 truth trigger。</summary>
        internal static bool StructuredDamageHealWave3OwnsKeyword(CardDef card, string keyword)
        {
            StructuredDamageHealWave3Plan p;
            return TryGetStructuredDamageHealWave3Plan(card, out p) && DhW3KeywordMatchesPlan(keyword, p);
        }

        /// <summary>波3 数值触发入口 owner：白名单卡 + 非战术行 + triggerNumber == 该行 truth trigger。</summary>
        internal static bool StructuredDamageHealWave3OwnsTriggerNumber(CardDef card, int triggerNumber)
        {
            StructuredDamageHealWave3Plan p;
            return TryGetStructuredDamageHealWave3Plan(card, out p) && !p.TacticLane && p.TriggerNumber == triggerNumber;
        }

        /// <summary>波3 战术/防御正文入口 owner：白名单里的战术/防御卡（Keyword=null）。</summary>
        internal static bool StructuredDamageHealWave3OwnsTacticCard(CardDef card)
        {
            StructuredDamageHealWave3Plan p;
            return TryGetStructuredDamageHealWave3Plan(card, out p) && p.TacticLane;
        }

        // ==========================================================================================
        //  目标解算（只在形状闸通过后调用；与波1/2 的 ResolveStructuredDamageHealTargets 分开：波3 新增 ta0/ta240/selectMethod1/PlayOrder 池序）
        // ==========================================================================================

        static int DhW3HighestAttackKey(UnitState u)
        {
            if (u == null) return int.MinValue;
            int melee = u.CurrentMeleeAttack, ranged = u.CurrentRangeAttack;
            return melee >= ranged ? melee : ranged;            // CardScript.GetHighestAttackValue（out_il2csharp/CardScript.cs:13702-13709）
        }

        /// <summary>vo202 = AllFriendlyMarkOfChaos：min + Σ(己方在场、**非残骸随从**的当前 markOfChaos 值) × max。
        /// 判据 out_il2csharp/AbilityLogic.cs:5366-5391 + BattleManager.cs:19739（inclHero=false, inclMinions=true, inclRemnants=false, inclPlayer=thisCard.isPlayer, inclEnemy=!isPlayer, includeDying=false）。
        /// 我方等价：`ctx.Players[owner].Board` 是整张棋盘数组 —— **督军也在 `Board[WarlordSlot]` 上**（见本类旧波注释与 `BoardSpec.WarlordSlot`），
        /// 而原版这一支 `inclHero:false` 只收随从 ⇒ 必须显式跳过该侧督军（以及任何非 unit 卡）；否则督军身上的印记会被多算。
        /// 其余闸：存活∧!残骸∧!将死（IsInPlay）；`KwValue(markofchaos)` = GetCurrentTraitValueWithModifiers(0x14a) 夹 0 读口。</summary>
        static int DhW3Value202(BattleContext ctx, int owner, StructuredDamageHealWave3Plan plan)
        {
            int sum = 0;
            var ps = ctx.Players[owner];
            var board = ps != null ? ps.Board : null;
            if (board != null)
            {
                for (int s = 0; s < board.Length; s++)
                {
                    var u = board[s];
                    if (u == null || !u.IsAlive) continue;       // IsInPlay
                    if (ReferenceEquals(u, ps.Warlord)) continue; // inclHero=false：督军在 Board[WarlordSlot] 上，不计
                    if (u.Card == null || !string.Equals(u.Card.Type, "unit", StringComparison.OrdinalIgnoreCase)) continue;   // inclMinions=true：只收随从（hero/tactic 等都不计）
                    if (u.IsRemnant) continue;                   // inclRemnants=false
                    if (ctx.IsPendingDeath(u)) continue;         // waitingToDie 不在 IsInPlay 四档内
                    sum += u.KwValue(KeywordTable.MarkOfChaos);
                }
            }
            return plan.Row.Amount + sum * plan.Row.MaxAmount;   // minValue + sum × maxValue（BL31: 0 + sum×1）
        }

        /// <summary>ta=240 lowestHealth：GetLowestHealthUnit(isPlayerSide) 的等价物（out_il2csharp/BattleManager.cs:20764-20836；decomp_full/BattleManager__GetLowestHealthUnit.c）。</summary>
        static List<UnitState> DhW3ResolveLowestHealth(BattleContext ctx, int owner, StructuredDamageHealWave3Plan plan)
        {
            var w = plan.Row;
            // GetTargets.c:204-212 / out_il2csharp:3229-3258：flag2 = thisCard.isPlayer ? friendlyUnits!=0 : enemyUnits!=0；flag2=true ⇒ this.playerManager（座位 0），否则 enemyManager（座位 1）。
            bool isPlayerCard = owner == 0;
            bool flag2 = isPlayerCard ? (w.FriendlyUnits != 0) : (w.EnemyUnits != 0);
            int sideIdx = flag2 ? 0 : 1;
            var ps = ctx.Players[sideIdx];
            if (ps == null) { NoteStructuredDamageHealTargetGap(plan.CardId, "ta240 目标侧 PlayerState 为空"); return null; }
            var hero = WarlordOfSide(ctx, sideIdx);
            if (hero == null) { NoteStructuredDamageHealTargetGap(plan.CardId, "ta240 初始 best = 该侧督军，但本刻取不到督军"); return null; }
            var cand = new List<UnitState>(8);
            var board = ps.Board;
            if (board != null)
            {
                for (int s = 0; s < board.Length; s++)
                {
                    var u = board[s];
                    if (u == null) continue;
                    if (u.Card != null)
                    {
                        // 原版收集闸：cardType ∉ {Tactic(20), Whispers(40)}（我们的 Board 只放 unit，此处照判据写明）
                        string ty = u.Card.Type ?? "";
                        if (string.Equals(ty, "tactic", StringComparison.OrdinalIgnoreCase) || string.Equals(ty, "whispers", StringComparison.OrdinalIgnoreCase)) continue;
                    }
                    if (u.IsRemnant) continue;                       // !__field_isRemnant
                    if (!u.IsAlive || ctx.IsPendingDeath(u)) continue; // IsInPlay()
                    if (EnoughPendingDamageToDie(u)) continue;       // :127 第二道判死闸
                    cand.Add(u);
                }
            }
            // 原版遍历 this.unitsInPlay（进场追加序）；我方等价 = PlayOrder 升序（-1 排末尾）。
            StableSortByPlayOrder(cand, u => u.PlayOrder);
            UnitState best = hero;
            int bestHp = hero.Health;
            for (int i = 0; i < cand.Count; i++)
            {
                var u = cand[i];
                if (u.Health < bestHp) { best = u; bestHp = u.Health; }   // 严格小于：并列督军优先、随从间先进场者优先
            }
            var list = new List<UnitState>(1);
            if (best != null) list.Add(best);
            return list;
        }

        /// <summary>
        /// 波3 目标解算。返回 `null` = 判不了/本刻不结算（⛔ 不半打）。
        /// ta=0 any（全单位）· ta=10 逐候选 TargetCriteriaEval.Matches + PlayOrder 池序 + maxTargets 裁剪（random / highestAttack）·
        /// ta=30 调用方点定 · ta=240 GetLowestHealthUnit。
        /// </summary>
        static List<UnitState> ResolveStructuredDamageHealWave3Targets(BattleContext ctx, int owner, UnitState carrier, UnitState chosen, StructuredDamageHealWave3Plan plan)
        {
            if (ctx == null || ctx.Players == null || ctx.Players.Length < 2 || plan == null || plan.Row == null || plan.Logic == null) return null;
            var w = plan.Row;
            int ta = w.Ta;
            if (ta == 30) return chosen != null ? new List<UnitState>(1) { chosen } : new List<UnitState>();   // GetTargets.c:192-207：只放 targetCard
            if (ta == 240) return DhW3ResolveLowestHealth(ctx, owner, plan);

            var kept = new List<UnitState>(8);
            if (ta == 0)
            {
                // GetTargets.c:884-892 / out_il2csharp:3824-3827：ta any ⇒ 双方 unitsInPlay 全部单位（含督军/残骸/将死）；CheckIfMeetsCriteria 对 any 恒 true。
                for (int si = 0; si < 2; si++)
                {
                    var ps = ctx.Players[si];
                    var b = ps != null ? ps.Board : null;
                    if (b != null)
                        for (int s = 0; s < b.Length; s++)
                        {
                            var u = b[s];
                            if (u != null && (u.IsAlive || ctx.IsPendingDeath(u))) kept.Add(u);
                        }
                }
                for (int si = 0; si < 2; si++)
                {
                    var hw = WarlordOfSide(ctx, si);
                    if (hw != null && !kept.Contains(hw) && (hw.IsAlive || ctx.IsPendingDeath(hw))) kept.Add(hw);
                }
                StableSortByPlayOrder(kept, u => u.PlayOrder);       // 原版池序 = unitsInPlay 追加序
                return kept;
            }
            if (ta != 10) { NoteStructuredDamageHealTargetGap(plan.CardId, "ta=" + ta + " 不在波3形状闸"); return null; }

            var tc = plan.Logic.targetCriteria;
            var set = EnvActingCriteriaFromTruth(tc);
            if (set == null) { NoteStructuredDamageHealTargetGap(plan.CardId, "criteria 映射为空"); return null; }
            CardDef.ConditionSpec cond = null;
            if (w.ConditionsFilter != 0 || w.ExcludeCondition != 0)
                cond = new CardDef.ConditionSpec { Ability = 0, Logic = 0, Role = "target", Condition = w.ConditionsFilter, Exclude = w.ExcludeCondition != 0 };
            var seen = new List<UnitState>(12);
            bool unable = false; string gap = null;
            int[] seats = { owner, 1 - owner };
            for (int si = 0; si < 2 && !unable; si++)
            {
                var ps = ctx.Players[seats[si]];
                var board = ps != null ? ps.Board : null;
                if (board == null) continue;
                for (int s = 0; s < board.Length; s++)
                {
                    var u = board[s];
                    if (u == null || !u.IsAlive || seen.Contains(u)) continue;
                    seen.Add(u);
                    string g;
                    bool? ok = TargetCriteriaEval.Matches(ctx, owner, set, u, cond, carrier, chosen, out g, sideOverride: seats[si], actingCard: null);
                    if (ok == null) { unable = true; gap = g; break; }
                    if (ok.Value) kept.Add(u);
                }
            }
            for (int si = 0; si < 2 && !unable; si++)
            {
                var hw = WarlordOfSide(ctx, seats[si]);
                if (hw == null || !hw.IsAlive || seen.Contains(hw)) continue;
                seen.Add(hw);
                string g;
                bool? ok = TargetCriteriaEval.Matches(ctx, owner, set, hw, cond, carrier, chosen, out g, sideOverride: seats[si], actingCard: null);
                if (ok == null) { unable = true; gap = g; break; }
                if (ok.Value) kept.Add(hw);
            }
            if (unable) { NoteStructuredDamageHealTargetGap(plan.CardId, gap ?? "TargetCriteriaEval.Matches 返回 null"); return null; }

            // 波3：池序 = 原版 unitsInPlay 追加序（PlayOrder 升序；-1 排末尾）。
            StableSortByPlayOrder(kept, u => u.PlayOrder);

            int maxT = w.MaxTargets;
            if (maxT > 0 && kept.Count > maxT)                   // GetTargets.c:1164-1170：仅超出才裁
            {
                if (w.TargetSelectMethod == 0)
                {
                    // default random（GetTargets.c:1252-1273）：循环 maxT 次 GetRandomInt(0,当前个数) 取一个并移除（与波2a同一算式）。
                    var copy = new List<UnitState>(kept);
                    kept.Clear();
                    for (int i = 0; i < maxT && copy.Count > 0; i++)
                    {
                        int idx = ctx.GetRandomInt(0, copy.Count);
                        kept.Add(copy[idx]);
                        copy.RemoveAt(idx);
                    }
                }
                else if (w.TargetSelectMethod == 1)
                {
                    // highestAttack（GetTargets.c:1171-1214）：OrderBy(isRemnant) 非残骸在前 → ThenByDescending(GetHighestAttackValue) → 稳定（并列保持池序）→ Take(maxT)。
                    var pool = new List<UnitState>(kept);
                    for (int i = 1; i < pool.Count; i++)        // 稳定插入排序：键 = (isRemnant asc, HighestAttackKey desc)；并列不动 ⇒ 保持池序（PlayOrder）
                    {
                        var x = pool[i];
                        int rx = (x != null && x.IsRemnant) ? 1 : 0;
                        int kx = DhW3HighestAttackKey(x);
                        int j = i - 1;
                        while (j >= 0)
                        {
                            var y = pool[j];
                            int ry = (y != null && y.IsRemnant) ? 1 : 0;
                            int ky = DhW3HighestAttackKey(y);
                            bool yAfterX = ry > rx || (ry == rx && ky < kx);   // y 应排在 x 之后？
                            if (!yAfterX) break;
                            pool[j + 1] = y;
                            j--;
                        }
                        pool[j + 1] = x;
                    }
                    kept.Clear();
                    for (int i = 0; i < maxT && i < pool.Count; i++) kept.Add(pool[i]);
                }
                else
                {
                    NoteStructuredDamageHealTargetGap(plan.CardId, "maxTargets=" + maxT + " 且 targetSelectMethod=" + w.TargetSelectMethod + " 不在波3形状闸");
                    return null;
                }
            }
            return kept;
        }

        // ==========================================================================================
        //  执行体
        // ==========================================================================================

        /// <summary>单位关键词路 fallback（由 ExecuteStructuredDamageHealKeyword 在旧三表未命中时转来）。</summary>
        internal static int ExecuteStructuredDamageHealWave3Keyword(BattleContext ctx, UnitState carrier, string keyword, UnitState chosen)
        {
            if (ctx == null || carrier == null || carrier.Card == null) return 0;
            StructuredDamageHealWave3Plan plan;
            if (!TryGetStructuredDamageHealWave3Plan(carrier.Card, out plan) || !DhW3KeywordMatchesPlan(keyword, plan)) return 0;
            return RunStructuredDamageHealWave3Plan(ctx, carrier, plan, chosen, "结构化W3·" + plan.CardId + "·" + keyword);
        }

        /// <summary>单位数值触发路 fallback（由 ExecuteStructuredDamageHealTrigger 在旧三表未命中时转来）。</summary>
        internal static int ExecuteStructuredDamageHealWave3Trigger(BattleContext ctx, UnitState carrier, int triggerNumber, UnitState acting, UnitState target)
        {
            if (ctx == null || carrier == null || carrier.Card == null) return 0;
            StructuredDamageHealWave3Plan plan;
            if (!TryGetStructuredDamageHealWave3Plan(carrier.Card, out plan) || plan.TacticLane || plan.TriggerNumber != triggerNumber) return 0;
            return RunStructuredDamageHealWave3Plan(ctx, carrier, plan, target, "结构化W3·" + plan.CardId + "·trigger" + triggerNumber);
        }

        /// <summary>战术/防御卡的结构化伤害执行：没有载体 UnitState（carrier=null、actingCard=null）；规则原语同兵种行。</summary>
        internal static int RunStructuredDamageHealWave3TacticBody(BattleContext ctx, int owner, CardDef card, UnitState chosen, string by)
        {
            if (ctx == null || card == null || owner < 0 || owner > 1) return 0;
            StructuredDamageHealWave3Plan plan;
            if (!TryGetStructuredDamageHealWave3Plan(card, out plan) || !plan.TacticLane) return 0;
            StructuredDamageHealWave3ExecutionsForTest++;
            return RunStructuredDamageHealWave3Row(ctx, owner, null, plan, chosen, actingCard: null, by: by);
        }

        static int RunStructuredDamageHealWave3Plan(BattleContext ctx, UnitState carrier, StructuredDamageHealWave3Plan plan, UnitState chosen, string by)
        {
            if (ctx == null || carrier == null || plan == null || carrier.Card == null) return 0;
            int owner = -1;
            if (carrier.OwnerSeat >= 0) owner = carrier.OwnerSeat; else FindUnit(ctx, carrier, out owner, out _);
            if (owner < 0) { ctx.Log("⚠️ B02 波3结构化：" + carrier.Name + " 找不到 owner ⇒ 本行不结算"); return 0; }
            StructuredDamageHealWave3ExecutionsForTest++;
            return RunStructuredDamageHealWave3Row(ctx, owner, carrier, plan, chosen, actingCard: carrier, by: by);
        }

        /// <summary>波3 普通 ability 行执行体：值按 vo 取原版公式（一次）→ 逐目标走唯一 `Hurt`。</summary>
        static int RunStructuredDamageHealWave3Row(BattleContext ctx, int owner, UnitState carrier, StructuredDamageHealWave3Plan plan, UnitState chosen, UnitState actingCard, string by)
        {
            var w = plan.Row;
            var targets = ResolveStructuredDamageHealWave3Targets(ctx, owner, carrier, chosen, plan);
            if (targets == null || targets.Count == 0) return 0;
            bool rollPerTarget = w.DamageType == 5 && w.ValueOptions == 90;
            int lo = w.Amount, hi = w.MaxAmount; if (hi < lo) hi = lo;
            int amount = lo; string valueWhy;
            if (rollPerTarget) { valueWhy = "type5/vo90 随机区间 [" + lo + "," + hi + "] 每目标独立掷"; }
            else if (w.ValueOptions == 0) { amount = w.Amount; valueWhy = "固定值 " + amount; }
            else if (w.ValueOptions == 202)
            {
                amount = DhW3Value202(ctx, owner, plan);
                valueWhy = "vo202 AllFriendlyMarkOfChaos = " + w.Amount + " + Σ己方在场非残骸随从 markOfChaos × " + w.MaxAmount + " = " + amount;
            }
            else if (w.ValueOptions == 204)
            {
                amount = ctx.Players[owner].GetCurrentFaith();
                valueWhy = "vo204 FaithValue = 施放方当前 Faith = " + amount;
            }
            else { NoteStructuredDamageHealTargetGap(plan.CardId, "valueOptions=" + w.ValueOptions + " 不在波3形状闸"); return 0; }

            int hits = 0;
            for (int i = 0; i < targets.Count; i++)
            {
                var t = targets[i];
                if (t == null || !t.IsAlive) continue;
                int v = (rollPerTarget && hi > lo) ? ctx.GetRandomInt(lo, hi + 1) : amount;
                Hurt(ctx, t, v, by + "·伤害", actingCard: actingCard, deathType: DeathTypeOfSource(ctx, w.DamageType), kind: DamageKind.Spell);
                hits++;
            }
            ctx.Log(by + "：`chosenAbility 10`（doDamage，truth 结构化波3·" + valueWhy + "）⇒ 对 " + hits + "/" + targets.Count + " 张结算"
                  + "（原版 `AbilityLogic__PlayAbility.c:1461-1508` + `AbilityLogic__GetValueFromCriteria.c`；伤害口 = `RuleCore.Hurt`）");
            return hits;
        }
    }
}
