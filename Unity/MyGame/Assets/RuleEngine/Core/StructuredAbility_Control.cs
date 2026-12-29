// StructuredAbility_Control.cs — 会话 477 · W6 / B05-A「单 logic 控制 / 离场」结构化 owner
//
// ── 范围（roadmap §五 W6 / §四.4 B05；逐行 live truth 重算，不照抄 8）──────────────────────────────
//   台账 ability_rows_v50.tsv 的 batch_id=B05_control_leave 共 **67 行**（全部 未开工(待批)）：
//     stun 27 · destroy 25 · recallToOwnerHand 8 · resetDuty 3 · recallToCasterHand 2 · stealMinion 1 · transformUnit 1。
//   G-clean（整卡单 ability 单 logic、无 ability 闸门、无概率、无外族载荷）**8 行**：
//     ca130 stun：ASH15 Howling Banshee · DA35 Dark Talon · UM21 Primaris Judiciar
//     ca110 destroy：DA67 Assault Terminator · GOF40 No Mukkin' About · GOF47 Will of Gork
//     ca140 recallToOwnerHand：ASH13 Warp Spider · SAU39 Reconstitution Protocol
//   本文件接管其中 **7 行 / 7 卡**；**SAU39 整行留旧路**（不是形状漂移，是语义超范围）：
//     · TA60 = inCemeteryFiltered：候选 = **本场阵亡的友方部队（墓地里已不在场的牌）**；且 selectFromChooseResolution=1 +
//       数据另带 choicesDefinition（choicesTargetsAffected=60 / choicesMaxTargets=3）⇒ 原版先走 ChooseCardMethod/选牌面板，
//       选中结果写 manager.cardChosenInSelection，PlayAbility 的 GetTargets ta60 再用它把池裁成那一张；
//       `RuleCore.PlayCard(..., UnitState chosen)` 的 chosen 只表示**棋盘上**被点定的单位，表达不了墓地牌/选牌面板状态；
//       本引擎现成的 text choosecard 通道也不是 truth ta60 驱动的同一件事。⇒ SAU39 不硬凑，原样走旧路（见 disposition.tsv）。
//   另 59 行多 ability / 多 logic / 带 ability 级闸门 / 夹外族载荷，整行留旧路。逐行复核「同形无闸」候选 = 0：
//     B05 单行卡共 16 张 = 上面 8 张 + BL50/EC2/GSC25/SAU17/GOF78/GOF65/TL17/TL11，后 8 张全部带闸或夹外族（disposition 单列）。
//
// ── 原版第一权威（本轮现读；G=d:/2/tools/decomp_full/ · I=d:/2/tools/cpp2il/out_il2csharp/Assembly-CSharp/）────────────
//   【目标池】I `AbilityLogic.cs:3171+ GetTargets(manager, criteria, thisCard, actingCard, targetCard, checkMaxTargets)`：
//     · ta30 target (`:3202-3212`)：`if (targetCard != null) pooled.Add(targetCard)` —— **原样返回被点定者，不再筛侧/卡种**。
//     · ta20 self (`:3196-3201`)：`pooled.Add(thisCard)` —— 施放者/触发载体自己（不读 targetCard）。
//     · ta10 allFiltered (`:3874-3890`)：`GetUnitsInPlayList(…, includeHero, includeMinions, includeHeroParts, includeWeapons,
//       includeRemnants, flag2=己方/敌方方向, obj89=另一方向, includeDying=0)`；技能方 friendlyUnits⇒取技能方一侧、enemyUnits⇒取另一侧。
//       随后 `:3960-3993` 倒序逐候选 `FilterMethods.CheckIfMeetsCriteria`（本引擎唯一等价 = `TargetCriteriaEval.Matches` 36 格：
//       阵营/卡种白名单/残骸/includeRemnants/conditions/traits/army 等）；`:4004-4028` `maxTargets>0 && count>maxTargets` 且
//       `targetSelectMethod==random(0)` ⇒ 循环 `GetRandomInt(0,当前个数)` 取一个并移除（本引擎 `ctx.GetRandomInt` 同一算式）。
//     · ta60 inCemeteryFiltered (`:3864-3869`)：`GetCardsInCemetery(...)` —— 墓地列表，不是棋盘（本波 SAU39 未取，见上）。
//   【ca130 stun】G `AbilityLogic__PlayAbility.c:642-657`（I `:1510-1525`）：逐目标
//       `AddStun(target, priority, checkIfCasterInPlay, thisCard, block)`；`BattleManager__AddStun.c:30-82` 只入队 action 0x11；
//       `BattleManager__ResolveAction.c:1740-1926 case 0x11` → `CardScript__Stun(target, IsPlayerTurn())`，返回真才 `BroadcastUnitStunned`。
//       `CardScript__Stun.c:41-126`（I `CardScript.cs:12992+`）：
//         ① 目标 raw 必须 `IsUnit()`（`RawCardScript.cs:2384-2391`：cardType==0 Minion **或** ==10 Hero；督军算）；
//         ② `cardState ∈ {2 inPlay, 15 inPlayTransforming, 3 inPlayAttacking, 17 inPlayAminingAttack}`（= 引擎 `IsUnitInPlay`）；
//         ③ `HasCurrentTrait(250 unstunnable)` ⇒ 不施加（原版只播免疫音效，返回 false，无广播）；
//         ④ `AddTraitSilently(100 stun, …)`（`CardScript__AddTraitSilently.c:22-56`：**同 id trait 已在 ⇒ 直接 return，不再加一条**；
//            不在则新建 trait 记录并挂到 trait 表）；⑤ 当场清 `canAct(+0x230)`/`canAttack(+0x23c)`，若正处 3/17 则 `CancelAttack`；
//            ⑥ 清 `+0x55 stunnedAtStartOfTurn=0`（`:98`，Ghidra `*(byte*)(card+0x55)=0`）；⑦ `DisplayStatusAnim(100)`、
//            `RemoveActiveEffects(4,100)`（清同名 removeTrait 簿记）、UI 刷新，返回 true。**不论之前是否已晕**，只要不是 unstunnable
//            且在场是单位，函数都走完并返回 true ⇒ 重复施加：不叠层、仍是同一条 stun，但状态动画/UnitStunned 广播**再发一次**。
//         读点（G `CardScript__OnTurnStart.c:119-126` / `OnTurnEnd.c:124-134`；I `CardScript.cs:1856,10015-10023`）：
//            · 单位**自己的回合开始**且身上有 trait100 ⇒ `stunnedAtStartOfTurn(+0x55)=true`；
//            · 该回合末若 `+0x55 && Has(stun)` ⇒ `RemoveTrait(stun)` + `RemoveActiveEffect(stun)` + 清位；
//            · 行动：`CardScript.cs:344-365 mightAct`、`:982-1045 ActivateMinion`、`BattleManager__CanAttackCard.c:31`、
//              `IsValidAttackTarget.c:215-218` 全读 `HasCurrentTrait(100)` ⇒ 被晕者不能攻击/行动；它是纯状态不由伤害产生。
//            · 回手/翻回重置：`CardScript__ResetToValuesInHand.c` 摘 jam/stun/blind/stealth 并清 +0x55（引擎 `UnitState.ResetToValuesInHand` 同形）。
//       ⇒ 本引擎落点：沿用引擎既有的 `IsStunned => Has("stun")` · `StunnedAtStartOfTurn` · `RuleCore.BeginTurnCore:2187` 置位 ·
//         `RuleCore.EndTurn:2802-2807` 摘除。⚠️ 不复用 `RuleCore.ApplyStunTo`（`EffectResolverPartial_B123E1.cs:52`）：它服务的是
//         **AddEffect buffType3「give stun」**那条路，多带 `AddEffectCardStateAllows`/`AddEffectRemnantAllowsOp`（残骸拒收）与
//         `IsUnitInPlayOrDying`（含将死），并把「已晕」早退成不广播；原版 ca130 的 AddStun→CardScript.Stun 没有这些闸。
//         这里只复用同一批底层原语：`IsUnitInPlay` · `StunBlockedByTraits` · `UnitState.AddKeyword("stun")` · `EmitStatusApplied` ·
//         `BroadcastKeywordEvent(GetsStun)`，逐句照 `CardScript__Stun.c`。
//   【ca110 destroy】G `AbilityLogic__PlayAbility.c:1040-1100`（I `:1160-1220`）：按 `actingCard` 先算死因码
//       `cardEffect1`：actingCard 是 SpellType（Tactic20/Whispers40）⇒ 30；是单位（Minion/Hero）且 trigger∈{50 UnitAttack, 60} ⇒
//       `actingCard.isPlayer == IsPlayerTurn()` ? 15(combatDefender) : 10(combatAttacker)；其余（本行 DA67 trigger690 Teleport）⇒ **0**。
//       然后 `foreach target in possibleTargets: if (target.HasCurrentTrait(310 invulnerable)) continue; DestroyUnit(actingCard, target,
//       priority, cardEffect1, block)`。`BattleManager__DestroyUnit.c` 只入队 action 0x2D；`ResolveDestroyUnit` 是**直接摧毁**：
//       不减护甲、不走 Survivor（引擎 CleanupDeaths `maySurvive:false` 默认，注释已逐条核过 `_ResolveDestroyUnit` 全文无 Survivor/CheckIfDead）、
//       正常进墓地/翻残骸/死亡广播/亡语（Backlash 等）。⇒ 本文件 `CtlDestroyOne` = 既有 `DoDestroy`（EffectResolver.cs:4336-4379）同一形态：
//       `Has("invulnerable")` 跳过 → `Health=0` → `CleanupDeaths(actingCard:…, deathType:…)` → 非延后批立即 `TryCreditKill`。
//       死因码按上面 ca110 原式 `CtlDestroyDeathType` 取（计划内：GOF40/GOF47 战术 → Tactic(30)；DA67 单位 Teleport → Unknown(0)，
//       ⛔ 不是 `DeathTypeOfSource` 默认会给的 Ability(20)）。击杀归属：单位触发 actingCard = 载体 DA67；战术无单位载体 = null。
//   【ca140 recallToOwnerHand】G `AbilityLogic__PlayAbility.c:541-566`（I `:1556-1568`）：逐目标
//       `AddRecallToHand(target, target.isPlayer, priority, checkIfCasterInPlay, thisCard, block)` —— 回**目标自己的所有者**手牌。
//       `BattleManager__AddRecallToHand.c:24-80` 入队 action 0x1A，并对 Minion 目标立即 `SetAsUnitDestroyed`（cardState=waitingToDie）。
//       `BattleManager._ResolveRecallToHand_d__542__MoveNext.c`（I `BattleManager.cs:37856-38050`）：
//         ① 目标 `IsWarlordEquivalent()` ⇒ 「Trying to recall warlord to hand!!」取消（督军不回手）；
//         ② 在场上（`IsInPlayOrDying`）⇒ `ResetToValuesInHand(true)` → `MinionManager.RemoveMinion`（连续棋盘外侧内移补位）→
//            `TransformUnitInPlayToCard` → `AddCardNotDrawnToHand`（满手 ⇒ 该份直接进弃牌堆、手牌不动）；之后 `UpdateCardEffects`/
//            `UpdateFigures`/`BroadcastCardCreated`；
//         ③ 在墓地（`IsInCemetery`）⇒ Reset → 从墓地列表移除 → 回手（SAU39 走这里，本波不取）。
//       ⇒ 本引擎唯一回手原语 = `RuleCore.DoReturn`（EffectResolver.cs:6720；`BoardSlots.RemoveAt` 补位 → `u.ResetToValuesInHand(true)` →
//         `inst.ActiveEffects/ActiveEnchantments.Clear` → `Auras.Recompose` → `AddCardToHandWithinLimit`（满手进弃牌堆）→
//         Return 事件 + `RecordCardReturnedEvent` + 手牌/进场广播）。`RunCtlRecall` 直接以 op{return→hand, ta30+chosen} 逐目标调它
//         （与 `RunRecallToOwnerHandRowOfEnchantment` 同一手法），不另写「挪棋盘→进手牌」。
//   【TA30/TA20/TA10 逐行真相（live truth 快照，顺序=白名单顺序）】
//     ASH15  unit rally(10)  t0   ca130 ta30                                                          「Rally: Stun an enemy」
//     DA35   unit rally(10)  t0   ca130 ta30                                                          「Rally: Stun an enemy」
//     UM21   unit codex(1000) t145 ca130 ta10 enemy1 hero1 minions1 traitsFilter100(stun) excludeTrait1 conditionsFilter220 excludeCondition1 maxTargets1 「Stun a random enemy」
//     DA67   unit teleport(1230) t690 ca110 ta10 enemy1 minions1 maxTargets1                           「Teleport: Destroy a random enemy troop」
//     GOF40  tactic t0 ca110 ta10 enemy1 minions1 chosenArmy20(armyFilter=0 ⇒ AnyArmy 不筛) traitsFilter310(invulnerable) excludeTrait1 maxTargets1 「Destroy a random enemy troop」
//     GOF47  tactic t0 ca110 ta10 friendly1 enemy1 minions1 includeRemnants1(全部)                     「Destroy all troops in play」
//     ASH13  unit strike(1110) t580 ca140 ta20(self)                                                  「Strike: Return this troop to your hand」
//     注：GOF40 chosenArmy=20 而 armyFilter 缺省=0：原版 `MeetsArmyCriteria.c:18-47` 与引擎 `ArmyPassesFor` 均 `AnyArmy ⇒ true`，chosenArmy 不参与筛选。
//         traitsFilter310 + excludeTrait1 才是真筛：候选带 invulnerable ⇒ 淘汰（ca110 循环内还有一次同样的跳过，双层保险照原版）。
//     UM21 conditionsFilter=220 的枚举名叫 dealtKillDmg，但原版实现是 `EnoughPendingDamageToDie`（见 ConditionEval.cs:25/308-318）；
//         excludeCondition=1 ⇒ 只收「未将死」的敌人；traitsFilter100 excludeTrait1 ⇒ 只收「当前不带 stun」的敌人（避免重复白晕）。
//
// ── 灭自证（Editor/B477_Control_Assert.cs）────────────────────────────────────────────────────────────
//   · 删/改 `_structuredControlRows` 任一格 → 对应 DATA/POS 红；任一 truth 字段漂移 → 整行 owner=false + 回落旧路。
//   · 去掉 RuleCore FireTriggerAt 两处 OR → 关键词四行 CtrlExec=0、目标不变红；去掉 Pilot 链分支 → 同上。
//   · 去掉 EffectResolver 正文调用换装 → GOF40/GOF47 CtrlExec=0；去掉两处 TacticIsAutoAll → ta10 战术 req 选靶被旧路拒。
//   · CtlStunOne 改成写别的字段/漏 AddKeyword → stun 正例 IsStunned/Has("stun") 红；重复施加叠层 → raw!=1 红。
//   · CtlDestroyOne 走 Hurt/减甲 → armour 正例掉血而非离场红；不查 invulnerable → 无敌目标被摧毁红。
//   · RunCtlRecall 手写挪牌漏 Reset/满手 → 回手实例/关键词/满手弃牌断言红。
using System;
using System.Collections.Generic;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        /// <summary>一行已审计的 B05 控制/离场 truth 形状快照（值机读自 cards_truth.json；selfcheck.py 逐格对账）。</summary>
        sealed class StructuredControlRow
        {
            public string CardId, Name, Lane, Keyword;
            /// <summary>truth.cardType（0 unit / 20 tactic）。</summary>
            public int CardType;
            /// <summary>关键词行在原版 DefinedTrait 的数值（rally 10 / codex 1000 / teleport 1230 / strike 1110）；战术行 0。</summary>
            public int KeywordTrait;
            public int TriggerNumber, Ca;
            /// <summary>logic[0].targetCriteria 非零格快照；未列出的格必须全 0、两张引用表必须空。</summary>
            public int Ta, FriendlyUnits, EnemyUnits, IncludeHero, IncludeMinions, IncludeRemnants;
            public int TraitsFilter, ConditionsFilter, ExcludeTrait, ExcludeCondition, ChosenArmy, ArmyFilter;
            public int KeywordFilter, ExcludeRace, MaxTargets, TargetSelectMethod, SelectFromChooseResolution;
        }

        sealed class StructuredControlPlan
        {
            public StructuredControlRow Row;
            public CardDef Card;
            public string CardId, Keyword;
            public bool TacticLane;
            public int TriggerNumber, Ca, Ta;
            public CardAbilitiesTruth.LogicDto Logic;
        }

        static StructuredControlRow CtlRow(string id, string name, string lane, string keyword, int keywordTrait, int trigger, int ca, int ta,
            int friendly = 0, int enemy = 0, int hero = 0, int minions = 0, int remnants = 0, int traits = 0, int cond = 0,
            int exTrait = 0, int exCond = 0, int chosenArmy = 0, int armyFilter = 0, int keywordFilter = 0, int exRace = 0,
            int maxTargets = 0, int selectMethod = 0, int chooseRes = 0)
        {
            return new StructuredControlRow
            {
                CardId = id, Name = name, Lane = lane, Keyword = keyword, KeywordTrait = keywordTrait,
                CardType = lane == "tactic" ? 20 : 0, TriggerNumber = trigger, Ca = ca, Ta = ta,
                FriendlyUnits = friendly, EnemyUnits = enemy, IncludeHero = hero, IncludeMinions = minions, IncludeRemnants = remnants,
                TraitsFilter = traits, ConditionsFilter = cond, ExcludeTrait = exTrait, ExcludeCondition = exCond,
                ChosenArmy = chosenArmy, ArmyFilter = armyFilter, KeywordFilter = keywordFilter, ExcludeRace = exRace,
                MaxTargets = maxTargets, TargetSelectMethod = selectMethod, SelectFromChooseResolution = chooseRes,
            };
        }

        // 逐格来自 cards_truth.json（sha1 280ec672…）；顺序 = stun 3（ASH15/DA35/UM21）+ destroy 3（DA67/GOF40/GOF47）+ recall 1（ASH13）。
        static readonly StructuredControlRow[] _structuredControlRows =
        {
            CtlRow("ASH15", "Howling Banshee", "kw", KeywordTable.Rally, 10, 0, 130, 30),
            CtlRow("DA35", "Dark Talon", "kw", KeywordTable.Rally, 10, 0, 130, 30),
            CtlRow("UM21", "Primaris Judiciar", "kw", KeywordTable.Codex, 1000, 145, 130, 10,
                enemy: 1, hero: 1, minions: 1, traits: 100, cond: 220, exTrait: 1, exCond: 1, maxTargets: 1),
            CtlRow("DA67", "Assault Terminator", "kw", KeywordTable.Teleport, 1230, 690, 110, 10,
                enemy: 1, minions: 1, maxTargets: 1),
            CtlRow("GOF40", "No Mukkin' About", "tactic", null, 0, 0, 110, 10,
                enemy: 1, minions: 1, traits: 310, exTrait: 1, chosenArmy: 20, maxTargets: 1),
            CtlRow("GOF47", "Will of Gork", "tactic", null, 0, 0, 110, 10,
                friendly: 1, enemy: 1, minions: 1, remnants: 1),
            CtlRow("ASH13", "Warp Spider", "kw", KeywordTable.Strike, 1110, 580, 140, 20),
        };

        /// <summary>本 owner 实际走完「形状闸 + 派发到本族执行体」的次数（纯观察，不是第二本状态账）。</summary>
        public static int StructuredControlExecutionsForTest { get; private set; }
        public static void ResetStructuredControlForTest() { StructuredControlExecutionsForTest = 0; }
        public static int StructuredControlWhitelistCountForTest { get { return _structuredControlRows.Length; } }
        public static string[] StructuredControlIdsForTest()
        {
            var ids = new string[_structuredControlRows.Length];
            for (int i = 0; i < ids.Length; i++) ids[i] = _structuredControlRows[i].CardId;
            return ids;
        }
        public static int StructuredControlCaOfForTest(string cardId)
        {
            var w = FindStructuredControlRow(cardId);
            return w != null ? w.Ca : -1;
        }
        public static string StructuredControlLaneOfForTest(string cardId)
        {
            var w = FindStructuredControlRow(cardId);
            return w != null ? w.Lane : null;
        }
        public static bool StructuredControlOwnsCardForTest(CardDef card) { StructuredControlPlan p; return TryGetStructuredControlPlan(card, out p); }
        public static bool StructuredControlOwnsKeywordForTest(CardDef card, string keyword) { return StructuredControlOwnsKeyword(card, keyword); }
        public static bool StructuredControlClaimsKeywordForTest(CardDef card, string keyword, UnitState chosen) { return StructuredControlClaimsKeyword(card, keyword, chosen); }
        public static bool StructuredControlOwnsTacticForTest(CardDef card) { return StructuredControlOwnsTacticCard(card); }
        public static bool StructuredControlOwnsTacticBodyForTest(CardDef card, UnitState chosen) { return StructuredControlOwnsTacticBody(card, chosen); }
        public static bool StructuredControlTacticIsAutoAllForTest(CardDef card, UnitState chosen) { return StructuredControlTacticIsAutoAll(card, chosen); }

        static StructuredControlRow FindStructuredControlRow(string cardId)
        {
            if (string.IsNullOrEmpty(cardId)) return null;
            for (int i = 0; i < _structuredControlRows.Length; i++)
                if (string.Equals(_structuredControlRows[i].CardId, cardId, StringComparison.Ordinal)) return _structuredControlRows[i];
            return null;
        }

        static readonly HashSet<string> _structuredControlDriftNoted = new HashSet<string>(StringComparer.Ordinal);
        static void NoteStructuredControlShapeDrift(string cardId, string why)
        {
            if (string.IsNullOrEmpty(cardId) || !_structuredControlDriftNoted.Add(cardId + "|" + why)) return;
            UnityEngine.Debug.LogWarning("[B477CTL] 控制/离场白名单卡「" + cardId + "」live truth/引擎投影形状漂移（" + why
                + "）⇒ 本 owner 退出，整条回落旧路（⛔ 不半执行）。");
        }

        static bool CtlStrArrayEmpty(string[] a) { return a == null || a.Length == 0; }
        static bool CtlIntArrayEmpty(int[] a) { return a == null || a.Length == 0; }

        /// <summary>truth 36 格 criteria 逐格对快照：行里列出的格取快照值，其余标量必须全 0，两张引用表必须空。</summary>
        static bool CtlCriteriaMatches(CardAbilitiesTruth.CriteriaDto c, StructuredControlRow w)
        {
            if (c == null || w == null) return false;
            if (c.targetsAffected != w.Ta || c.friendlyUnits != w.FriendlyUnits || c.enemyUnits != w.EnemyUnits) return false;
            if (c.includeHero != w.IncludeHero || c.includeMinions != w.IncludeMinions || c.includeRemnants != w.IncludeRemnants) return false;
            if (c.traitsFilter != w.TraitsFilter || c.conditionsFilter != w.ConditionsFilter) return false;
            if (c.excludeTrait != w.ExcludeTrait || c.excludeCondition != w.ExcludeCondition) return false;
            if (c.chosenArmy != w.ChosenArmy || c.armyFilter != w.ArmyFilter) return false;
            if (c.keywordFilter != w.KeywordFilter || c.excludeRace != w.ExcludeRace) return false;
            if (c.maxTargets != w.MaxTargets || c.targetSelectMethod != w.TargetSelectMethod || c.selectFromChooseResolution != w.SelectFromChooseResolution) return false;
            return c.includeSpells == 0 && c.includeWhispers == 0 && c.includeWeapons == 0 && c.includeHeroParts == 0
                && c.includeSelf == 0 && c.excludeNotSelf == 0 && c.excludeSimilarCards == 0 && c.excludeTargetted == 0
                && c.excludeFriendlyHero == 0 && c.excludeEnemyHero == 0
                && c.attackFilter == 0 && c.attackFilterOption == 0 && c.currentHealthFilter == 0 && c.currentHealthFilterOption == 0
                && c.manaCostFilter == 0 && c.manaCostFilterOption == 0 && c.rarityFilter == 0 && c.rarityFilterOption == 0
                && c.spellType == 0 && CtlStrArrayEmpty(c.filterSpecificCards) && CtlIntArrayEmpty(c.excludeEnchantments);
        }

        static bool CtlTruthHasTrait(CardAbilitiesTruth.CardDto tc, int traitId)
        {
            if (tc == null || tc.cardTraits == null) return false;
            for (int i = 0; i < tc.cardTraits.Length; i++)
                if (tc.cardTraits[i] != null && tc.cardTraits[i]._trait == traitId) return true;
            return false;
        }

        /// <summary>严格形状闸：白名单卡 + live truth 逐字段等于审计快照 + 引擎投影（卡型）一致才返回 true。
        /// 任一不符 ⇒ false + 出声一次 ⇒ 所有入口回落旧路并整条不认本 owner（⛔ 不半执行）。</summary>
        static bool TryGetStructuredControlPlan(CardDef card, out StructuredControlPlan plan)
        {
            plan = null;
            if (card == null || string.IsNullOrEmpty(card.Id)) return false;
            var w = FindStructuredControlRow(card.Id);
            if (w == null) return false;
            var tc = CardAbilitiesTruth.Find(card.Id);
            if (tc == null) { NoteStructuredControlShapeDrift(card.Id, "truth 缺卡"); return false; }
            bool tactic = w.Lane == "tactic";
            if (tc.cardType != w.CardType) { NoteStructuredControlShapeDrift(card.Id, "truth.cardType=" + tc.cardType + " 与快照 " + w.CardType + " 不一致"); return false; }
            if (tc.hasActiveAbility != 0 || tc.hasAlternativeAbility != 0) { NoteStructuredControlShapeDrift(card.Id, "truth.hasActiveAbility/hasAlternativeAbility 非零（另有主动/替代车道）"); return false; }
            if (tc.abilities == null || tc.abilities.Length != 1) { NoteStructuredControlShapeDrift(card.Id, "truth.abilities 数≠1"); return false; }
            var ab = tc.abilities[0];
            if (ab == null) { NoteStructuredControlShapeDrift(card.Id, "ability[0] 空"); return false; }
            if (ab.trigger != w.TriggerNumber || ab.triggerValue != 0 || ab.priority != 0 || ab.abilityContext != 0 || ab.randomAbilityChoice != 0)
            { NoteStructuredControlShapeDrift(card.Id, "ability 头字段漂移 trigger=" + ab.trigger + " tv=" + ab.triggerValue + " priority=" + ab.priority + " ctx=" + ab.abilityContext + " rac=" + ab.randomAbilityChoice); return false; }
            if (!TruthCriteriaAbsent(ab.actingCardCriteria) || !TruthCriteriaAbsent(ab.targetCriteria)
                || !TruthCriteriaAbsent(ab.boardCriteria) || !TruthCriteriaAbsent(ab.multiCountCriteria))
            { NoteStructuredControlShapeDrift(card.Id, "ability 级 criteria 非空（带闸门/计数条件，不归本波）"); return false; }
            if (ab.logic == null || ab.logic.Length != 1 || ab.logic[0] == null) { NoteStructuredControlShapeDrift(card.Id, "ability.logic 行数≠1（有兄弟 logic）"); return false; }
            var lg = ab.logic[0];
            if (lg.chosenAbility != w.Ca || lg.playersAffected != 0 || lg.furtherMultiplier != 0 || lg.chanceOfHappening != 0 || lg.checkIfCasterInPlay != 0)
            { NoteStructuredControlShapeDrift(card.Id, "logic 头字段漂移 ca=" + lg.chosenAbility + " pa=" + lg.playersAffected + " fm=" + lg.furtherMultiplier + " chance=" + lg.chanceOfHappening + " casterInPlay=" + lg.checkIfCasterInPlay); return false; }
            if (!TruthCriteriaAbsent(lg.multiplier)) { NoteStructuredControlShapeDrift(card.Id, "logic.multiplier 非空（动态倍率不归本波）"); return false; }
            if (!CtlCriteriaMatches(lg.targetCriteria, w)) { NoteStructuredControlShapeDrift(card.Id, "logic.targetCriteria 与快照不一致"); return false; }
            if (!PilotTruthDamageNeutral(lg.damage) || !PilotTruthHealNeutral(lg.heal) || !PilotTruthBuffNeutral(lg.buff)
                || !PilotTruthHandBuffNeutral(lg.handBuff) || !PilotTruthManaNeutral(lg.manaBuff) || !PilotTruthSummonNeutral(lg.summon))
            { NoteStructuredControlShapeDrift(card.Id, "附带非本族载荷（damage/heal/buff/handBuff/manaBuff/summon 非中性）"); return false; }
            if (tactic)
            {
                if (w.Keyword != null || !string.Equals(card.Type, "tactic", StringComparison.OrdinalIgnoreCase)) { NoteStructuredControlShapeDrift(card.Id, "战术行车道/引擎卡型不一致"); return false; }
            }
            else
            {
                if (w.Keyword == null || !string.Equals(card.Type, "unit", StringComparison.OrdinalIgnoreCase)) { NoteStructuredControlShapeDrift(card.Id, "关键词行车道/引擎卡型不一致"); return false; }
                if (!CtlTruthHasTrait(tc, w.KeywordTrait)) { NoteStructuredControlShapeDrift(card.Id, "truth.cardTraits 缺关键词 trait(" + w.KeywordTrait + ")"); return false; }
            }
            plan = new StructuredControlPlan
            {
                Row = w, Card = card, CardId = card.Id, Keyword = w.Keyword, TacticLane = tactic,
                TriggerNumber = w.TriggerNumber, Ca = w.Ca, Ta = w.Ta, Logic = lg,
            };
            return true;
        }

        /// <summary>关键词 ↔ 行声明的 trigger 名对应（与 B04 W2 同一判据：ActionPump.TriggerNameOfKeyword + CardDef.TryAbilityTriggerNameOfNumber）。</summary>
        static bool CtlKeywordMatchesPlan(string keyword, StructuredControlPlan plan)
        {
            if (string.IsNullOrEmpty(keyword) || plan == null || plan.TacticLane || string.IsNullOrEmpty(plan.Keyword)) return false;
            if (!string.Equals(keyword, plan.Keyword, StringComparison.OrdinalIgnoreCase)) return false;
            string reqName = TriggerNameOfKeyword(keyword);
            string rowName;
            if (reqName == null || !CardDef.TryAbilityTriggerNameOfNumber(plan.TriggerNumber, out rowName)) return false;
            return string.Equals(reqName, rowName, StringComparison.Ordinal);
        }

        /// <summary>关键词入口 owner：白名单关键词行 + 请求关键词 = 该行关键词 + 关键词映射的原版 trigger 名 = truth trigger 名。</summary>
        internal static bool StructuredControlOwnsKeyword(CardDef card, string keyword)
        {
            StructuredControlPlan p;
            return TryGetStructuredControlPlan(card, out p) && CtlKeywordMatchesPlan(keyword, p);
        }

        /// <summary>
        /// 运行时派发判据（FireTriggerAt 两处 OR / Pilot 分支用）：形状 owned 之外，对 **ta30 目标点定** 的两行（ASH15/DA35 rally）
        /// 还要求调用方真带了 `chosen`。chosen==null ⇒ 本 owner **不认领**、让旧正文路原样跑（兼容既有不传 chosen 的旧 API 调用者与
        /// RuleEngineTest 的 Howling Banshee 回归；⛔ 不替玩家编一个目标，也不在这里学旧文本的自动选靶）。
        /// 真实点选出牌 `RuleCore.PlayCard(..., chosen)` 带目标 ⇒ 走 truth 结构化。ta10/ta20 行不需要 chosen。
        /// </summary>
        internal static bool StructuredControlClaimsKeyword(CardDef card, string keyword, UnitState chosen)
        {
            StructuredControlPlan p;
            if (!TryGetStructuredControlPlan(card, out p) || !CtlKeywordMatchesPlan(keyword, p)) return false;
            if (p.Ta == 30 && chosen == null) return false;
            return true;
        }

        /// <summary>战术正文入口 owner：白名单里的战术卡（GOF40 / GOF47）。</summary>
        internal static bool StructuredControlOwnsTacticCard(CardDef card)
        {
            StructuredControlPlan p;
            return TryGetStructuredControlPlan(card, out p) && p.TacticLane;
        }

        /// <summary>战术正文 body owner：与既有各族同口径，chosen 带 Synapse 时整条让回旧路（旧突触复读只认 ResolveOps）。</summary>
        internal static bool StructuredControlOwnsTacticBody(CardDef card, UnitState chosen)
        {
            if (!StructuredControlOwnsTacticCard(card)) return false;
            if (chosen != null && chosen.Has(KeywordTable.Synapse)) return false;
            return true;
        }

        /// <summary>truth ta10(allFiltered) 的本波战术行（GOF40/GOF47）：原版自动取全部合格者或随机裁剪，不需玩家点定。带 Synapse 同 OwnsTacticBody 让回旧路。</summary>
        internal static bool StructuredControlTacticIsAutoAll(CardDef card, UnitState chosen)
        {
            StructuredControlPlan p;
            if (!TryGetStructuredControlPlan(card, out p) || !p.TacticLane || p.Row == null || p.Row.Ta != 10) return false;
            if (chosen != null && chosen.Has(KeywordTable.Synapse)) return false;
            return true;
        }

        // ==========================================================================================
        //  入口一：兵种关键词派发（FireTriggerAt → ExecuteStructuredPilotKeyword → 本函数）
        // ==========================================================================================
        internal static int ExecuteStructuredControlKeyword(BattleContext ctx, UnitState carrier, string keyword, UnitState chosen)
        {
            if (ctx == null || carrier == null || carrier.Card == null) return 0;
            StructuredControlPlan plan;
            if (!TryGetStructuredControlPlan(carrier.Card, out plan)) return 0;
            if (!CtlKeywordMatchesPlan(keyword, plan)) return 0;
            if (plan.Ta == 30 && chosen == null) return 0;   // 运行时判据 StructuredControlClaimsKeyword 已把它留给旧路；此处防御直接调用
            int owner = -1;
            if (carrier.OwnerSeat >= 0) owner = carrier.OwnerSeat; else FindUnit(ctx, carrier, out owner, out _);
            if (owner < 0) { ctx.Log("⚠️ B477CTL： " + carrier.Name + " 找不到 owner ⇒ 本行不结算"); return 0; }
            StructuredControlExecutionsForTest++;
            string by = "结构化B477·" + plan.CardId + "·" + keyword;
            switch (plan.Ca)
            {
                case 130: return RunCtlStun(ctx, owner, carrier, plan, chosen, by);
                case 110: return RunCtlDestroy(ctx, owner, carrier, plan.Card, plan, chosen, by);
                case 140: return RunCtlRecall(ctx, owner, carrier, plan, chosen, by);
                default: return 0;
            }
        }

        // ==========================================================================================
        //  入口二：战术正文（EffectResolver.PlayTacticBodyDeferred 最外层 → RunTacticBodyOpsWithControlOwner）
        // ==========================================================================================
        internal static int RunStructuredControlTacticBody(BattleContext ctx, int owner, CardDef card, UnitState chosen, string by)
        {
            if (ctx == null || card == null || owner < 0 || owner > 1) return 0;
            StructuredControlPlan plan;
            if (!TryGetStructuredControlPlan(card, out plan) || !plan.TacticLane) return 0;
            StructuredControlExecutionsForTest++;
            switch (plan.Ca)
            {
                case 110: return RunCtlDestroy(ctx, owner, null, card, plan, chosen, by);
                default: return 0;
            }
        }

        /// <summary>
        /// 战术/防御正文队列体的最外层分叉（EffectResolver.PlayTacticBodyDeferred 原调 ManaHand 包装那一拍改调本方法）。
        /// 命中 B05 控制/离场 → truth 直派；未命中/漂移/chosen 带 Synapse → 原样转回 `RunTacticBodyOpsWithManaHandBuffOwner`
        /// （其再转 Trait→Timed→Cost→StatCost→Draw→旧路）。
        /// </summary>
        internal static void RunTacticBodyOpsWithControlOwner(BattleContext ctx, int p, CardDef card, CardInstance inst, List<EffectOp> ops, UnitState chosen,
                                                              List<string> unresolvedSink, bool[] paidFlags, List<BattleEvent> groupSinks, int[] groupOfOp)
        {
            if (StructuredControlOwnsTacticBody(card, chosen))
            {
                RunStructuredControlTacticBody(ctx, p, card, chosen, "结构化B477·" + (card != null ? (card.Id ?? card.Name) : "?") + "·tactic");
                return;
            }
            RunTacticBodyOpsWithManaHandBuffOwner(ctx, p, card, inst, ops, chosen, unresolvedSink, paidFlags, groupSinks, groupOfOp);
        }

        // ==========================================================================================
        //  目标解算（truth 驱动；ta10 复用 B02 波3 解析器，唯一一份 36 格判据/池序/随机裁剪）
        // ==========================================================================================

        /// <summary>把本族只读计划投影成波3解析器的行视图（ta10：TargetCriteriaEval.Matches + cond/ex + PlayOrder 池序 + random maxTargets）。</summary>
        static StructuredDamageHealWave3Plan CtlAsWave3ResolverView(StructuredControlPlan plan)
        {
            var r = plan.Row;
            return new StructuredDamageHealWave3Plan
            {
                Row = new StructuredDamageHealWave3Row
                {
                    CardId = plan.CardId, TriggerNumber = r.TriggerNumber, Keyword = r.Keyword, Ca = r.Ca, Ta = r.Ta,
                    FriendlyUnits = r.FriendlyUnits, EnemyUnits = r.EnemyUnits, IncludeHero = r.IncludeHero, IncludeMinions = r.IncludeMinions,
                    IncludeRemnants = r.IncludeRemnants, ConditionsFilter = r.ConditionsFilter, ExcludeCondition = r.ExcludeCondition,
                    MaxTargets = r.MaxTargets, TargetSelectMethod = r.TargetSelectMethod,
                },
                CardId = plan.CardId, TriggerNumber = r.TriggerNumber, Ca = r.Ca, Ta = r.Ta, Keyword = r.Keyword, TacticLane = plan.TacticLane, Logic = plan.Logic,
            };
        }

        /// <summary>
        /// truth 目标池：ta30 ⇒ [chosen]（GetTargets.c:192-207 原样返回，不再筛）；ta20 ⇒ [carrier]（thisCard 自己）；
        /// ta10 ⇒ B02 波3 `ResolveStructuredDamageHealWave3Targets`（同一份 TargetCriteriaEval.Matches / cond220 / includeRemnants /
        /// includeHero / includeMinions / traitsFilter / 残骸与卡种门 / maxTargets random 裁剪 / ctx.GetRandomInt）。
        /// 返回 null = 本版判不了（整行不结算，⛔ 不半执行、不猜）；空表 = 本刻无合法目标。
        /// </summary>
        static List<UnitState> CtlResolveTargets(BattleContext ctx, int owner, UnitState carrier, StructuredControlPlan plan, UnitState chosen, out string why)
        {
            why = null;
            if (ctx == null || plan == null || plan.Row == null || plan.Logic == null) { why = "ctx/plan 空"; return null; }
            int ta = plan.Row.Ta;
            if (ta == 30) return chosen != null ? new List<UnitState>(1) { chosen } : new List<UnitState>();
            if (ta == 20) return carrier != null ? new List<UnitState>(1) { carrier } : new List<UnitState>();
            if (ta == 10)
            {
                var got = ResolveStructuredDamageHealWave3Targets(ctx, owner, carrier, chosen, CtlAsWave3ResolverView(plan));
                if (got == null) why = "ta10 波3解析器返回 null（判不了/不在其形状）";
                return got;
            }
            why = "ta=" + ta + " 不在本 owner 形状闸";
            return null;
        }

        // ==========================================================================================
        //  ca130 stun —— 逐目标 CardScript.Stun（原版 AbilityLogic ca130 → BattleManager.AddStun → ResolveAction 0x11）
        // ==========================================================================================
        /// <summary>
        /// 对一个目标施加原版 ca130 stun。返回 true = 原版 `CardScript.Stun` 会返回 true（调用方据此计成功数/广播）。
        /// 逐闸：RawCardScript.IsUnit（Minion 或 Hero）→ cardState ∈ IsInPlay 四档（引擎 IsUnitInPlay）→ unstunnable 免疫 →
        /// AddTraitSilently(100)（已有同 trait 不叠层；仍有返回 true 并重播状态/广播）→ 清 StunnedAtStartOfTurn。
        /// </summary>
        static bool CtlStunOne(BattleContext ctx, UnitState t, string by, string source)
        {
            if (ctx == null || t == null || t.Card == null) return false;
            string ty = t.Card.Type ?? "";
            bool isUnit = string.Equals(ty, "unit", StringComparison.OrdinalIgnoreCase) || string.Equals(ty, "hero", StringComparison.OrdinalIgnoreCase);
            if (!isUnit) return false;                        // CardScript.Stun.c:42：RawCardScript.IsUnit()==false ⇒ return 0（无广播）
            if (!IsUnitInPlay(ctx, t)) return false;          // :44-45：cardState ∉ {2,15,3,17} ⇒ return 0
            if (StunBlockedByTraits(t))                       // :46-47：HasCurrentTrait(unstunnable 250) ⇒ 不施加、return 0
            {
                ctx.Log(by + "：「" + source + "」想眩晕 " + t.Name + "，但它有 unstunnable（原版 CardScript__Stun.c:46 免疫，不加 trait、不广播）");
                return false;
            }
            bool already = t.Has(KeywordTable.Stun);
            if (!already)
            {
                // :48 AddTraitSilently(100)：首次挂上（AddKeyword 同时清同名 removeTrait 簿记 = :101 RemoveActiveEffects(4,100)）。
                t.AddKeyword(KeywordTable.Stun, 1);
                EmitStatusApplied(ctx, t, KeywordTable.Stun, reapply: false);
            }
            else
            {
                // AddTraitSilently.c:45-48：同 id trait 已在 ⇒ 直接 return，不加第二层/不建第二条；但 CardScript.Stun 仍往下走并返回 true
                // ⇒ DisplayStatusAnim 重播（reapply:true）+ ResolveAction 的 BroadcastUnitStunned 再发一次。
                EmitStatusApplied(ctx, t, KeywordTable.Stun, reapply: true);
            }
            // :98 清 stunnedAtStartOfTurn（首挂/重施加都清）；原版另清 canAct/canAttack 两位，本引擎这两个口由 IsStunned 派生闸读（RuleCore 四道 ErrStunned）。
            t.StunnedAtStartOfTurn = false;
            BroadcastKeywordEvent(ctx, WhenEventKind.GetsStun, t);
            ctx.Log(by + "：`chosenAbility 130`（stun）⇒ " + t.Name + (already ? " 已经眩晕：原版 AddTraitSilently 同 id 不再加层，仍返回真并重播广播"
                : " 获得 trait stun(100)（原版 CardScript__Stun.c:48 AddTraitSilently(100)；到自己下个回合末由 OnTurnEnd 摘除）"));
            return true;
        }

        static int RunCtlStun(BattleContext ctx, int owner, UnitState carrier, StructuredControlPlan plan, UnitState chosen, string by)
        {
            string why;
            var targets = CtlResolveTargets(ctx, owner, carrier, plan, chosen, out why);
            if (targets == null) { ctx.Log(by + "：`chosenAbility 130`（stun）目标解算判不了（" + why + "）⇒ 整行不结算"); return 0; }
            string source = carrier != null && carrier.Card != null ? carrier.Card.Name : plan.CardId;
            int stunned = 0;
            for (int i = 0; i < targets.Count; i++)
                if (CtlStunOne(ctx, targets[i], by, source)) stunned++;
            ctx.Log(by + "：`chosenAbility 130`（stun，ta" + plan.Ta + "，truth 结构化）⇒ " + stunned + "/" + targets.Count + " 个目标结算（原版 PlayAbility→AddStun→CardScript.Stun）");
            return stunned;
        }

        // ==========================================================================================
        //  ca110 destroy —— 逐目标 DestroyUnit（原版 AbilityLogic ca110 → BattleManager.DestroyUnit → ResolveDestroyUnit）
        // ==========================================================================================
        /// <summary>原版 ca110 的 deathType 码（AbilityLogic PlayAbility 进入 DestroyUnit 循环前的 cardEffect1）：SpellType 卡 → 30 Tactic；
        /// 单位卡且 trigger∈{50,60} → 同当前回合方 15 / 异方 10；其余（DA67 trigger690）→ 0 Unknown。</summary>
        static int CtlDestroyDeathType(BattleContext ctx, UnitState actingCard, CardDef actingCardDef, int trigger)
        {
            var def = actingCard != null && actingCard.Card != null ? actingCard.Card : actingCardDef;
            string ty = def != null ? (def.Type ?? "") : "";
            if (string.Equals(ty, "tactic", StringComparison.OrdinalIgnoreCase) || string.Equals(ty, "defence", StringComparison.OrdinalIgnoreCase)
                || string.Equals(ty, "whispers", StringComparison.OrdinalIgnoreCase)) return UnitDeathType.Tactic;
            if (string.Equals(ty, "unit", StringComparison.OrdinalIgnoreCase) || string.Equals(ty, "hero", StringComparison.OrdinalIgnoreCase))
            {
                if (trigger == 50 || trigger == 60)
                {
                    int actor = actingCard != null ? actingCard.OwnerSeat : -1;
                    return ctx != null && actor == ctx.Active ? UnitDeathType.CombatDefender : UnitDeathType.CombatAttacker;
                }
            }
            return UnitDeathType.Unknown;
        }

        /// <summary>
        /// 直接摧毁一个目标 —— 与既有 `EffectResolver.DoDestroy`（:4336-4379）同一形态、同一批死亡原语：
        /// 原版 ca110 循环内 `HasCurrentTrait(invulnerable)` 跳过；否则置 0 血（⛔ 不走 Hurt：不减护甲、不触发伤害吸收）→
        /// `CleanupDeaths(actingCard:…, deathType:…, maySurvive:false)`（真死/残骸翻面/幸存者绕过/Backlash/死亡广播全在这一口）→
        /// 非延后批立即 `TryCreditKill`。返回 true = 已对它执行摧毁（含翻成残骸）。
        /// </summary>
        static bool CtlDestroyOne(BattleContext ctx, UnitState actingCard, int deathType, UnitState t, string by, string source)
        {
            if (ctx == null || t == null || !t.IsAlive) return false;
            if (t.Has(ConditionEval.Invulnerable))
            {
                ctx.Log(by + "：「" + source + "」想摧毁 " + t.Name + "，但它有 Invulnerable —— 挡下了（原版 AbilityLogic ca110 循环内 HasCurrentTrait(0x136) 跳过）");
                return false;
            }
            int o2, s2;
            if (!FindUnit(ctx, t, out o2, out s2)) { ctx.Log(by + "：摧毁 " + t.Name + "，但它已经不在场上"); return false; }
            t.Health = 0;                                      // 摧毁 = 直接置死（⛔ 不是伤害；护甲不参与）
            CleanupDeaths(ctx, o2, s2, actingCard: actingCard, deathType: deathType);
            if (!ctx.DeathsDeferred) TryCreditKill(ctx, actingCard, o2, t);
            return true;
        }

        static int RunCtlDestroy(BattleContext ctx, int owner, UnitState carrier, CardDef actingCardDef, StructuredControlPlan plan, UnitState chosen, string by)
        {
            string why;
            var targets = CtlResolveTargets(ctx, owner, carrier, plan, chosen, out why);
            if (targets == null) { ctx.Log(by + "：`chosenAbility 110`（destroy）目标解算判不了（" + why + "）⇒ 整行不结算"); return 0; }
            int deathType = CtlDestroyDeathType(ctx, carrier, actingCardDef, plan.TriggerNumber);
            string source = plan.Card != null ? plan.Card.Name : plan.CardId;
            int destroyed = 0;
            for (int i = 0; i < targets.Count; i++)
                if (CtlDestroyOne(ctx, carrier, deathType, targets[i], by, source)) destroyed++;
            ctx.Log(by + "：`chosenAbility 110`（destroy，ta" + plan.Ta + "，truth 结构化）⇒ " + destroyed + "/" + targets.Count
                + " 个目标摧毁（deathType=" + deathType + "；原版 PlayAbility ca110 → DestroyUnit → ResolveDestroyUnit；⛔ 不经 Hurt、不减护甲；残骸/亡语/死亡广播走既有 CleanupDeaths）");
            return destroyed;
        }

        // ==========================================================================================
        //  ca140 recallToOwnerHand —— 把场上目标回其所有者手牌（原版 AbilityLogic ca140 → AddRecallToHand → _ResolveRecallToHand）
        // ==========================================================================================
        static int RunCtlRecall(BattleContext ctx, int owner, UnitState carrier, StructuredControlPlan plan, UnitState chosen, string by)
        {
            string why;
            var targets = CtlResolveTargets(ctx, owner, carrier, plan, chosen, out why);
            if (targets == null) { ctx.Log(by + "：`chosenAbility 140`（recallToOwnerHand）目标解算判不了（" + why + "）⇒ 整行不结算"); return 0; }
            int moved = 0;
            for (int i = 0; i < targets.Count; i++)
            {
                var t = targets[i];
                if (t == null || !t.IsAlive) continue;
                // 原版 _ResolveRecallToHand:65-70：目标 IsWarlordEquivalent ⇒ 错误日志并 FinishResolvingAction(false)（不回手）。
                if (t.IsWarlord || (t.Card != null && string.Equals(t.Card.Type, "hero", StringComparison.OrdinalIgnoreCase))) continue;
                // 只复用既有唯一回手原语 DoReturn：SubjectTargetsAffected=30 + Count=1 + chosen=t ⇒ ResolveTargets 的「调用方已点定」支只取 t；
                // 回的是 FindUnit 得到的目标自己的座位 p（= 原版 target.isPlayer），满手由 AddCardToHandWithinLimit 送弃牌堆。
                var op = new EffectOp
                {
                    Verb = "return", Dest = "hand", Source = plan.Card != null ? plan.Card.Name : "ca140 recallToOwnerHand",
                    SubjectTargetsAffected = 30,
                    Target = new EffectTargetSpec { Raw = "(B477 ca140 recallToOwnerHand)", Side = "any", Kind = "unit", Count = 1 },
                };
                var unresolved = new List<string>(1);
                if (DoReturn(ctx, owner, by, op, t, unresolved)) moved++;
                else if (unresolved.Count > 0) ReportUnresolved(ctx, by, unresolved);
            }
            ctx.Log(by + "：`chosenAbility 140`（recallToOwnerHand，ta" + plan.Ta + "，truth 结构化）⇒ " + moved + "/" + targets.Count
                + " 张回其所有者手牌（原版 PlayAbility ca140 → AddRecallToHand → _ResolveRecallToHand；结算体 = RuleCore.DoReturn：补位/ResetToValuesInHand/Auras.Recompose/满手进弃牌堆）");
            return moved;
        }
    }
}
