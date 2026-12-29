// StructuredAbility_CostBuff.cs — 会话 475 · B03「属性/费用数值增益族」buffType2 / changeCost 子波（手牌费用修饰）
//
// 范围（只读筛选 → d:/4/_tmp_view/s475_battle/b03cost/{rows57.json,cards_full.txt,classify.py,disposition_cost.tsv,notes.md}）：
//   台账 ability_rows_v50.tsv 的 batch_id=B03_stat_cost_buff 355 行里，ca30/ca40 · buffType==2（changeCost）共 **57 行 / 53 张卡**。
//   本文件只接管其中 **4 行 / 4 卡**——整张卡的 truth 只有这一条 ability/一条 logic，且 buff 只有 {buffType:2, costChange:N}：
//     · AM4   Faeburn Vanquisher   unit   trigger 0(Rally 关键词) ca30 ta50 friendly troops(maxTargets1,selectFromChooseResolution1) costChange −1
//     · GSC67 Jackal Scout         unit   trigger 0(Rally 关键词) ca30 ta50 enemy hand(minions+spells+whispers,maxTargets1,selectFromChooseResolution1) costChange +1
//     · TAU20 Piranha              unit   trigger 20(WhileInPlay) ca30 pa10 ta50 friendly hand minions keywordFilter=30(Drone) costChange −1（运行期 extrinsic 光环）
//     · UM74  Rapid Deployment     tactic trigger 0(ThisCardPlayed) ca30 ta50 friendly troops(maxTargets1,selectFromChooseResolution1) costChange −2
//   其余 **53 行 / 49 卡**一律不碰、整条留旧路（逐行阻断字段见 disposition_cost.tsv；非互斥频次与归类见 notes.md §3）：
//     multi_logic 29 · multi_ability 27 · 同 logic 兄弟载荷 14 · buff 带时长/extrinsic/动态值/doNotStack/trait 12 · logic 级 multiplier/fm/chance 5 ·
//     ability 级 criteria/头字段 19；另外 5 行虽单 ability 单 logic（AM31/DA28/TL70/UM20/0544…）也各有触发上下文/目标筛选/兄弟载荷，未达本波形状。
//     ⛔ 不抽单行：57 行里只有上述 4 张卡没有任何兄弟 truth 行/载荷；其余行要么同 logic 还带兄弟效果，要么整卡还有别的 ability/logic。
//
// ── 原版费用语义（第一权威，本轮现读：d:/2/tools/decomp_full/ 简称 G · d:/2/tools/cpp2il/out_il2csharp/Assembly-CSharp/ 简称 I）──────────
//   【记录结构】I `CardEffect.cs:6-46`（字段声明带偏移注释；G `CardEffect__GetNewInstanceOfThisEffect` 同布局）：
//     enchantingCard +0x18 · extrinsic +0x30(bool) · extrinsicVariable +0x31 · untilEndOfTurn +0x32 · untilPlayerTurnStart +0x33 ·
//     untilEnemyTurnStart +0x34 · untilFollowingPlayerTurnStart +0x35 · untilNextAttack +0x36 · buffType +0x38 ·
//     meleeAttackChange +0x48/valueOptions +0x4c · rangeAttackChange +0x50/+0x54 · armourChange +0x58/+0x5c · healthChange +0x60/+0x64 ·
//     **costChange +0x68 / costValueOptions +0x6c** · randomValueChange +0x70 · permanentBuff +0x74 · **doNotStack +0x75** ·
//     markOfChaosType +0x78 · daemonHostType +0x7c · mutationType +0x80 · enchantment +0x88 · originalIsPlayer +0xa0 · enchantmentCardId +0xa4 · isHandBuff +0xa8。
//     truth `buff` 是同一结构（CardAbilitiesTruth.BuffDto）；本波 4 行只有 buffType=2 + costChange（−1/+1/−1/−2），其余数值/旗标全 0。
//   【施加】G `AbilityLogic__PlayAbility.c:1176-1260`（ca30/31 支，I `AbilityLogic.cs:~811-850`）：
//     遍历 possibleTargets；每个目标 `buffEffect.GetNewInstanceOfThisEffect()` → `AdjustCardEffect(eff, abilityData, local_178, bm)` →
//     eff.extrinsic = abilityData.whileInPlay || abilityData.whileInPlayVariable；eff.extrinsicVariable = abilityData.whileInPlayVariable；
//     eff.enchantingCard = abilityData.thisCard；eff.originalIsPlayer = thisCard.isPlayer；eff.enchantmentCardId = abilityData.enchantmentCardId →
//     extrinsic 为假直接 `BattleManager.AddEffect(target, eff, …)`；为真先 `CardScript__AlreadyContainsEffect` 去重再加。
//     ca30/ca40 的倍率 local_178 来自 `this.multiplier(+0x30)` 目标表（空表 ⇒ 1）再 × furtherMultiplier（见波 1 notes [VAL]，G `PlayAbility.c:181-237`）。
//     本波 4 行 truth multiplier/furtherMultiplier 均省略 ⇒ local_178 = 1。
//   【折算】G `AbilityLogic__AdjustCardEffect.c:1-59`：buffType ∈ {1,3,90,2,10,70,85,95} 才折；cost 格固定用
//     `NewBuffStat(valueOptions = +0x6c, change = +0x68, abilityData, multiplier = local_178, randomValueChange = +0x70)` 的返回值写回 +0x68。
//     G `AbilityLogic__NewBuffStat.c:60-67`：令 uVar10 = change×multiplier（change==0 时留 multiplier）；valueOptions==0（Normal）⇒ `:66-67` 返回 **change × multiplier**（不取绝对值、不改符号：负=降费、正=加费）；
//     valueOptions==80（0x50，MinPlusMaxTimesMultiplier）走 `:156-158` 直接返回同一个 uVar10=change×multiplier（BL52/GSC37/SW58 的动态逐标记降费走这里，未接管）。
//     本波 4 行 valueOptions=0、randomValueChange=0、multiplier=1 ⇒ 落到目标记录的 costChange 就是 truth 的 −1/+1/−1/−2。
//   【挂在哪】记录挂在**被选中的那张手牌实体**（`CardScript`/`EntityScript`）自己的 `activeEffects(+0x108)` 上（G `AddEffect` 的 param_1=target）。
//     G `CardScript__AddEffect.c:331-457`（I `CardScript.cs:10728-10850`）`case 1/2/10` 同组：
//       · 正序扫既有 activeEffects：仅当 同一 enchantingCard(+0x18) ∧ 同 enchantingCardId(+0xa4) ∧ 同 buffType(+0x38) ∧ 同 markOfChaosType(+0x78) ∧
//         旧.daemonHostType(+0x7c)==0 ∧ 旧.mutationType(+0x80)==0 ∧ **新.doNotStack(+0x75)==0** ∧ `CardEffect.SameTimingAsEffect`（五个 until 旗标 + 来源侧口径相同）
//         ⇒ 把 melee/range/health/**cost(+0x68)** 增量并进旧记录；否则 `List.Add(new)`。⇒ 不同来源/不同时刻各一条记录；同来源重复施加合并成一条，但 get_CurrentCost 只求和 ⇒ 数值等价。
//       · 随后 healthChange/armourChange 的后处理与本族无关（本波 health/armour=0），末尾 `UpdateFigures()` 刷费用/攻血文字。
//     doNotStack 在本组唯一作用 = 阻止并进旧记录（新开一条）；get_CurrentCost 仍把每条 type2 的 costChange 全加上 ⇒ 单看费用它不阻止叠层；permanentBuff 是 RemoveEffect 拒绝摘除的旗标。本波 4 行二者皆 0。
//   【读费】G `EntityScript__get_CurrentCost.c:30-92`：正序扫 `activeEffects(+0x108)`：buffType(+0x38)==2 ⇒ `sum += costChange(+0x68)`；
//     若遇 buffType==95(setCost)：先取它的绝对值、再重扫全表把**所有** type2 的 costChange 加一遍，clamp0 后**直接 return（不加印价）**；
//     一趟无 setCost ⇒ `sum += rawCardData(+0x28).manaCost(+0x78)`，`sum<0 ? 0 : sum`。⇒ 净算式 `clamp0(印价 + Σ changeCost)`（有 setCost 时基底换成 setCost 值）。
//     ⇒ 没有别的上下限、没有乘数、不改印刷 cost、不看 extrinsic（清理由生命周期负责）。多来源叠加 = 各记录相加后统一夹 0。
//   【付费】G `BattleManager__PayCardCost.c:15-41`：`EntityScript__get_CurrentCost(card)` → `PlayerManager__UseMana(hero, v, …)` → 余下法力 `BoardAnalysis__GetManaLeft` 并 `CheckIfCodexTriggered`。
//     即实际扣能量 = 折后现价（夹 0 后）；本引擎的同一判据 = `RuleCore.CostOf(ctx, owner, inst)`，两处扣费点 `RuleCore.PlayCardCore`（单位）/`EffectResolver.PlayTacticCore`（战术）均读它并走 `SpendNormalMana`。
//   【生命周期】
//     · 销毁式离手：G `_ResolveDiscardFromHand_d__544__MoveNext.c:144-158` 与 `_ResolveDisappearFromHand_d__545__MoveNext.c:132` 在销毁前调 `CardScript__RemoveCostEffects`
//       （G `CardScript__RemoveCostEffects.c`：倒序扫 activeEffects，buffType==2 的逐条 `RemoveEffect`；一条没删早退）。⇒ 弃掉/消失的牌不再带着费用修正。
//     · 回手/回牌库/偷/变身：G `CardScript__ResetToValuesInHand.c:45-70` 把 `activeEffects(+0x108)` 与 `activeEnchantments(+0x110)` 整表清空并从 raw 重取基础数值；
//       调用点（grep 全量）`_ResolveDrawCard:98`（初始牌库回填）· `_ResolveRecallToDeck:108/177/276` · `_ResolveRecallToHand:188/255` · `_ResolveStealFromDeck:243` ·
//       `_ResolveStealFromHand:159` · `_ResolveTransformUnit` · `GoToCemetery`（单位）等 ⇒ 回到手牌/牌库/被偷走/变身时旧费用记录一律清零，要再降价须由当次效果重新施加（ASh36/Master of Manoeuvre 等）。
//     · 回合到期：G `CardScript__ClearEndOfTurnEffects.c` 摘 untilEndOfTurn(+0x32)；G `CardScript__OnTurnSetup.c` 按 originalIsPlayer(+0xa0) 摘 untilPlayerTurnStart(+0x33)/untilEnemyTurnStart(+0x34)，
//       untilFollowingPlayerTurnStart(+0x35) 命中时清己位并置 untilEndOfTurn。**本波 4 行这些旗标全 0 ⇒ 不过期，直到离开手牌或 Reset**。
//     · 静态 WhileInPlay（仅 TAU20）：G `RawCardScript__UpdateWhileInPlay.c` 在每次 `BroadcastWhileInPlay` 对场上带 WhileInPlay 能力的卡 `TriggerAbilities(0x14=20)`，
//       G `_ResolvePlayCardFromHand_d__447`/`FinishResolvingAction`/`NextTurn` 等都会广播 ⇒ PlayAbility ca30 给当前手牌里合格的每张牌挂一条 **extrinsic=true** 的 type2 记录；
//       新抽到的 Drone 在下一次广播补挂；来源离场/死亡由 `BattleManagerSupport__BroadcastRemoveEffectsFrom.c`
//       对两方手牌逐张 `CardScript__RemoveExtrinsicEffectsFrom(手牌, 来源)`：摘掉 `extrinsic(+0x30)!=0 ∧ enchantingCard(+0x18)==来源` 的记录（G 该文件三处调用 `:29` 场上 / `:39` 当前行动方手牌 / `:51` 另一方手牌）。
//       `CardScript__RemoveBuffHandCostEffects.c` 只摘 enchantingCard 是双方英雄的临时费（另一支，别混）。
//   【本引擎对应物】`RuleCore.CostOf(ctx, owner, CardInstance)`（RuleCore.cs:949-1057）就是 get_CurrentCost：印价 + CostIfControls/CostPerEnemyHandCard/CostPerKeywords 现算 → 累加 `ctx.CostMods` 里 `CostModApplies` 的记录（`ExpireTurn>=0 && ctx.Turn>ExpireTurn` 过期；`HandInstanceId!=0` 只认那一份；`HandOf>=0` 认手牌主人；`Key=="*"` 或卡 id；`Criteria` 可筛）→ `Math.Max(0, …)`。
//     手牌实例 = `CardInstance`（`Id` 由 `ctx.NewInstance` 发号，`PlayerState.Hand` 是 `List<CardInstance>`）。本文件的落法照既有 `DoLowerCost`/`GSC67 inccost`：**不改 CardDef、不加第二套费率**，
//     只在 `ctx.CostMods` 加一条 `CostMod { Player=handOwner, HandOf=handOwner, Key="*", HandInstanceId=目标份.Id, Delta=costChange, ExpireTurn=-1, Tag=StructuredCostBuffTag }` ⇒ 只影响那一份实例，显示/CanPlay/实际扣费全走同一个 CostOf。
//     "同来源合并成一条 / doNotStack / permanentBuff"：本波 4 行 doNotStack=0、permanentBuff=0、来源都各只触发一次 ⇒ 每条施加一条 CostMod（多条求和）与原版数值等价；⛔ 未实现按来源整条摘除/永久旗标的通用记录模型（留给后续波，见 notes 风险）。
//     TAU20：引擎现有静态费用登记点 = `Auras.Recompose` ②（Aura.cs:668-688）：旧层从卡面文字解析出 `AuraSpec.CostLess`，按在场来源登记 `Tag=Auras.GrantTag("光环")` 的 `CostMod { Key="*", Delta=-1, Criteria={KindWord="drone"} }`，重算时先整份撤 GrantTag 再重加。
//     本文件把 **TAU20 这一张** 的登记改由 truth 行驱动：`Auras.Recompose` 在本波 owner 在场时跳过它的旧 AuraSpec 费用登记、改调 `StructuredCostBuffRegisterAuraCostMods` 加同形记录（仍用 Tag=GrantTag 以便同一份「撤了再加」生命周期）。
//     保留 `Auras.TryParse`/`CardDef.AuraSpecs` 原样（RuleEngineTest.TestAuraParse 等旧断言仍查 AuraSpecs）；truth 未装/漂移时 owner 返回 false ⇒ 旧 Aura 路照旧，不半执行。
//   【选靶】AM4/GSC67/UM74 的 truth targetCriteria = ta50(inHandFiltered) + maxTargets=1 + selectFromChooseResolution=1；TAU20 = ta50 + keywordFilter=30、无 maxTargets（全体合格者）。
//     G `AbilityLogic__GetTargets.c:893-904`：ta50 ⇒ `BattleManager__GetCardsInHandList(...)` 取手牌再按 criteria/friendly/enemy 标志筛（G `BattleManager__GetCardsInHandList.c`）。
//     selectFromChooseResolution=1 表示目标在「选择解析」面板里已由玩家点定（I `AbilityLogic.cs` 里该旗标分支读 `manager.cardChosenInSelection`；对应 G PlayAbility 里 `chosenAbility 360` 消费 `BattleManager.cardChosenInSelection(+0x2E8)` 的同一槽）。
//     本引擎单机面板通道 = `PlayerChooseOps(card)` 产生 ask → 表现层弹面板 → `ctx.ChoosePicks` / `ctx.ChooseCardIds` → `TakePickCard`（无队列时按既有单机口径取 options[0]/等概率）。本文件直接复用这一份 `TakePickCard` + `FindZoneInstance`，并把原版选中槽的三个对应物写全：
//     `ctx.LastCreated=[那一份]` · `ctx.LastChosenCard=那一份` · `ctx.CardChosenInSelection=那张卡`；敌方手牌选中另发 `EvtKind.Draw(effect:"display")`（与旧 `DoChooseCard` 同）。
//     候选：AM4/UM74 = 己方手牌 Type=="unit"（troop；督军不在手牌）；GSC67 = 敌方手牌 unit/tactic/defence（minions+spells+whispers 的并集；无武器/残骸/英雄件在手）；TAU20 = 己方手牌中 Drone（见下）。
//   【Drone 判据】truth `keywordFilter=30` = `Keyword.Drone`（CardDef.cs:6351 的枚举表 · TargetCriteriaEval.cs:705 `30→"drone"` · `KeywordHas` 比 `Card.KeywordId`）。
//     `CostMod.Criteria` 是 `CardCriteria`，其 KindWord="drone" 走 `CreatePool.MatchesKind` → subtype=="Drone"；实盘 `cards_engine.json` 现读：keyword==30 与 subtype=="Drone" 是**同一组 7 张**（TAU4/6/7/8/15/10/13，全是 type=unit、cost 1/2/2/2/3/2/3）⇒ 两种写法可观测等价；形状闸锁 keywordFilter==30，漂移即回落。
//
// ── 实现边界 / 如实标 ───────────────────────────────────────────────────────────────────────────────
//   · 只做 costChange；buffType2 以外、valueOptions≠0、until*/extrinsic 真值位/extrinsicVariable/doNotStack/trait/fm/multiplier/兄弟载荷一律不收（形状闸拒 → 旧路）。
//   · `StructuredCostBuffClearPinnedForInstance` 只在两处清**本文件 Tag** 的按份记录：(a) 真实出牌扣费后（PlayCardCore / PlayTacticCore，紧跟 ConsumeOnceCostMods）——离手后不再随实例残留；(b) `ResetHandCardToValuesInHand`（偷/变身/牌库回填）——对齐 ResetToValuesInHand 清 activeEffects。
//     销毁式离手不需要另加：既有 `RuleCore.RemoveCostEffects` 已摘掉全部 HandInstanceId==该份 的记录（含本 Tag）。旧 `lowercost`/`inccost` 的按份记录与 `RemoveCostEffects`/Reset 的既有行为一字不改。
//   · TAU20 的按来源整条撤除用引擎既有 `Auras.Recompose` 整份重算（Tag=GrantTag），不去改 `ctx.CostMods` 其他记录；来源不在棋盘即不再登记并在 ① 被撤。
//   · 计数 `StructuredCostBuffExecutionsForTest`：关键词/战术每次真实进入执行体 +1；TAU20 光环每实际登记一条（每个在场 owner 来源 +1）。⛔ 不参与规则；与 B03 波1 `StructuredStatCostBuffExecutionsForTest`、旧 pilot/B02/B06 计数分开。
//   · 未接管 53 行的原因、阻断字段计数、后续波建议 → notes.md §3/§8；本文件不触碰旧 `ResolveOps`/`EffectText`/`ApplyAbilityBuff`。
using System;
using System.Collections.Generic;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        /// <summary>本族按份费用记录在 `ctx.CostMods` 里的归属标记（与 `Auras.GrantTag` 不同：那些是模板级/光环级，重算时整份撤；本 Tag 是按手牌实例的）。</summary>
        public const string StructuredCostBuffTag = "B03结构化费用";

        /// <summary>B03 费用子波一行：truth 形状审计快照 + 通道。</summary>
        sealed class StructuredCostBuffRow
        {
            public string CardId;
            public string Lane;              // "kw"(Rally 关键词) · "tactic"(战术正文) · "aura"(WhileInPlay 静态手牌降费)
            public int TriggerNumber;
            public string Keyword;
            public int Ca, Pa;
            // targetCriteria 逐格快照（未列字段一律要求 0/空）
            public int Ta, FriendlyUnits, EnemyUnits, IncludeHero, IncludeMinions, IncludeSelf, IncludeSpells, IncludeWhispers;
            public int KeywordFilter, TraitsFilter, MaxTargets, SelectFromChooseResolution;
            public int CostChange;
        }

        sealed class StructuredCostBuffPlan
        {
            public StructuredCostBuffRow Row;
            public CardDef Card;
            public string CardId;
            public string Lane;
            public int CostChange;
        }

        static StructuredCostBuffRow StcRow(string id, string lane, int trigger, string keyword, int ca, int pa, int costChange,
                                            int ta, int friendly = 0, int enemy = 0, int hero = 0, int minions = 0, int self = 0,
                                            int spells = 0, int whispers = 0, int keywordFilter = 0, int maxTargets = 0, int selectFromChooseResolution = 0)
        {
            return new StructuredCostBuffRow
            {
                CardId = id, Lane = lane, TriggerNumber = trigger, Keyword = keyword, Ca = ca, Pa = pa, CostChange = costChange,
                Ta = ta, FriendlyUnits = friendly, EnemyUnits = enemy, IncludeHero = hero, IncludeMinions = minions, IncludeSelf = self,
                IncludeSpells = spells, IncludeWhispers = whispers, KeywordFilter = keywordFilter, TraitsFilter = 0,
                MaxTargets = maxTargets, SelectFromChooseResolution = selectFromChooseResolution,
            };
        }

        /// <summary>
        /// 费用子波白名单（4 行 / 4 卡）。逐行 = live cards_truth.json 该卡唯一 ability[0].logic[0] 的逐字段审计快照（selfcheck.py 对账）。
        /// ⛔ 别按名字/前缀通配放行；新增一行须同等取证（原版施加/折算/读费/生命周期 + 选靶口径）。任一字段漂移 ⇒ 整卡回落旧路。
        /// </summary>
        static readonly StructuredCostBuffRow[] _structuredCostBuffRows =
        {
            // AM4 Faeburn Vanquisher · Rally：己方手牌里选 1 支 troop，费用 −1
            StcRow("AM4",   "kw",     0,  "rally", 30, 0,  -1, ta: 50, friendly: 1, minions: 1, maxTargets: 1, selectFromChooseResolution: 1),
            // GSC67 Jackal Scout · Rally：敌方手牌里选 1 张牌（troop / spell / whisper），费用 +1
            StcRow("GSC67", "kw",     0,  "rally", 30, 0,  +1, ta: 50, enemy: 1, minions: 1, spells: 1, whispers: 1, maxTargets: 1, selectFromChooseResolution: 1),
            // TAU20 Piranha · WhileInPlay（运行期 extrinsic）：己方手牌中所有 Drone 费用 −1
            StcRow("TAU20", "aura",  20,  null,    30, 10, -1, ta: 50, friendly: 1, minions: 1, keywordFilter: 30),
            // UM74 Rapid Deployment · 战术正文：己方手牌里选 1 支 troop，费用 −2
            StcRow("UM74",  "tactic", 0,  null,    30, 0,  -2, ta: 50, friendly: 1, minions: 1, maxTargets: 1, selectFromChooseResolution: 1),
        };

        /// <summary>B03 费用子波真实生效次数（关键词/战术每次入口 +1；TAU20 每登记一条在场光环记录 +1）。只增；⛔ 不参与规则。</summary>
        public static int StructuredCostBuffExecutionsForTest { get; private set; }
        public static void ResetStructuredCostBuffForTest() { StructuredCostBuffExecutionsForTest = 0; }
        public static int StructuredCostBuffCountForTest { get { return _structuredCostBuffRows.Length; } }
        public static string[] StructuredCostBuffIdsForTest()
        {
            var ids = new string[_structuredCostBuffRows.Length];
            for (int i = 0; i < ids.Length; i++) ids[i] = _structuredCostBuffRows[i].CardId;
            return ids;
        }

        static StructuredCostBuffRow FindStructuredCostBuffRow(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < _structuredCostBuffRows.Length; i++)
                if (string.Equals(_structuredCostBuffRows[i].CardId, id, StringComparison.Ordinal)) return _structuredCostBuffRows[i];
            return null;
        }

        static readonly HashSet<string> _structuredCostBuffDriftNoted = new HashSet<string>(StringComparer.Ordinal);
        static void NoteStructuredCostBuffDrift(string cardId, string why)
        {
            if (string.IsNullOrEmpty(cardId) || !_structuredCostBuffDriftNoted.Add(cardId)) return;
            UnityEngine.Debug.LogWarning("[B03-SCB-COST] 白名单卡「" + cardId + "」的 truth 形状与审计快照不符（" + why
                + "）⇒ 本卡整条回落旧路（⛔ 不半执行、不猜）。");
        }

        /// <summary>targetCriteria 逐格等于费用族快照（36 格 + 两引用表；只允许快照里写明的非零格）。</summary>
        static bool StcCriteriaMatchesRow(CardAbilitiesTruth.CriteriaDto c, StructuredCostBuffRow w)
        {
            if (c == null) return false;
            if (c.targetsAffected != w.Ta) return false;
            if (c.friendlyUnits != w.FriendlyUnits || c.enemyUnits != w.EnemyUnits) return false;
            if (c.includeHero != w.IncludeHero || c.includeMinions != w.IncludeMinions || c.includeSelf != w.IncludeSelf) return false;
            if (c.includeSpells != w.IncludeSpells || c.includeWhispers != w.IncludeWhispers) return false;
            if (c.includeWeapons != 0 || c.includeRemnants != 0 || c.includeHeroParts != 0) return false;
            if (c.excludeNotSelf != 0 || c.excludeSimilarCards != 0 || c.excludeTargetted != 0 || c.excludeFriendlyHero != 0 || c.excludeEnemyHero != 0) return false;
            if (c.chosenArmy != 0 || c.armyFilter != 0 || c.keywordFilter != w.KeywordFilter || c.excludeRace != 0) return false;
            if (c.traitsFilter != 0 || c.conditionsFilter != 0 || c.excludeTrait != 0 || c.excludeCondition != 0) return false;
            if (c.maxTargets != w.MaxTargets || c.targetSelectMethod != 0) return false;
            if (c.attackFilter != 0 || c.attackFilterOption != 0 || c.currentHealthFilter != 0 || c.currentHealthFilterOption != 0) return false;
            if (c.manaCostFilter != 0 || c.manaCostFilterOption != 0 || c.rarityFilter != 0 || c.rarityFilterOption != 0) return false;
            if (c.spellType != 0 || c.selectFromChooseResolution != w.SelectFromChooseResolution) return false;
            if (c.filterSpecificCards != null && c.filterSpecificCards.Length > 0) return false;
            if (c.excludeEnchantments != null && c.excludeEnchantments.Length > 0) return false;
            return true;
        }

        /// <summary>
        /// B03 费用子波严格形状闸：白名单 id + live truth 恰 1 ability / 1 logic + 头字段/四 criteria 全默认 + ca30 + 固定 pa +
        /// targetCriteria 逐格等快照 + 无任何兄弟载荷/动态倍率/时长/extrinsic 真值位 + buffType==2 且只有 costChange==快照。
        /// 任一不符 ⇒ 记一次 warning + false（整卡回落旧路）。
        /// </summary>
        static bool TryGetStructuredCostBuffPlan(CardDef card, out StructuredCostBuffPlan plan)
        {
            plan = null;
            if (card == null || string.IsNullOrEmpty(card.Id)) return false;
            var w = FindStructuredCostBuffRow(card.Id);
            if (w == null) return false;
            var tc = CardAbilitiesTruth.Find(card.Id);
            if (tc == null || tc.abilities == null || tc.abilities.Length != 1) { NoteStructuredCostBuffDrift(card.Id, "truth 缺卡 / abilities 不唯一"); return false; }
            var ab = tc.abilities[0];
            if (ab == null) { NoteStructuredCostBuffDrift(card.Id, "ability[0] 空"); return false; }
            if (ab.trigger != w.TriggerNumber || ab.triggerValue != 0 || ab.priority != 0 || ab.abilityContext != 0 || ab.randomAbilityChoice != 0)
            { NoteStructuredCostBuffDrift(card.Id, "ability 头字段漂移 trig=" + ab.trigger + " tv=" + ab.triggerValue + " prio=" + ab.priority + " ctx=" + ab.abilityContext + " rac=" + ab.randomAbilityChoice); return false; }
            if (!TruthCriteriaAbsent(ab.actingCardCriteria) || !TruthCriteriaAbsent(ab.targetCriteria)
                || !TruthCriteriaAbsent(ab.boardCriteria) || !TruthCriteriaAbsent(ab.multiCountCriteria))
            { NoteStructuredCostBuffDrift(card.Id, "ability 级 criteria 非空（带闸门/事件筛选的触发不归费用子波）"); return false; }
            if (ab.logic == null || ab.logic.Length != 1) { NoteStructuredCostBuffDrift(card.Id, "logic 行数≠1（同 ability 还有兄弟 logic）"); return false; }
            var lg = ab.logic[0];
            if (lg == null) { NoteStructuredCostBuffDrift(card.Id, "logic[0] 空"); return false; }
            if (lg.chosenAbility != w.Ca) { NoteStructuredCostBuffDrift(card.Id, "ca 漂移 " + lg.chosenAbility); return false; }
            if (lg.playersAffected != w.Pa) { NoteStructuredCostBuffDrift(card.Id, "playersAffected 漂移 " + lg.playersAffected + "≠" + w.Pa); return false; }
            if (lg.furtherMultiplier != 0 || lg.chanceOfHappening != 0 || lg.checkIfCasterInPlay != 0)
            { NoteStructuredCostBuffDrift(card.Id, "fm/chance/checkIfCasterInPlay 非零（fm=" + lg.furtherMultiplier + " chance=" + lg.chanceOfHappening + " caster=" + lg.checkIfCasterInPlay + "）"); return false; }
            if (!TruthCriteriaAbsent(lg.multiplier)) { NoteStructuredCostBuffDrift(card.Id, "multiplier 非空（动态倍率不归本波）"); return false; }
            if (!StcCriteriaMatchesRow(lg.targetCriteria, w)) { NoteStructuredCostBuffDrift(card.Id, "targetCriteria 与快照不一致"); return false; }
            if (!PilotTruthDamageNeutral(lg.damage) || !PilotTruthHealNeutral(lg.heal) || !PilotTruthHandBuffNeutral(lg.handBuff)
                || !PilotTruthManaNeutral(lg.manaBuff) || !PilotTruthSummonNeutral(lg.summon))
            { NoteStructuredCostBuffDrift(card.Id, "附带非本族载荷（damage/heal/handBuff/manaBuff/summon）"); return false; }
            var b = lg.buff;
            if (b == null) { NoteStructuredCostBuffDrift(card.Id, "buff 空"); return false; }
            if (b.buffType != 2) { NoteStructuredCostBuffDrift(card.Id, "buffType=" + b.buffType + "（费用子波只做 changeCost=2）"); return false; }
            if (b.costChange != w.CostChange || w.CostChange == 0) { NoteStructuredCostBuffDrift(card.Id, "costChange 漂移 " + b.costChange + "≠" + w.CostChange); return false; }
            if (b.meleeAttackChange != 0 || b.rangeAttackChange != 0 || b.armourChange != 0 || b.healthChange != 0)
            { NoteStructuredCostBuffDrift(card.Id, "buff 带 addStats 增量（m/r/a/h=" + b.meleeAttackChange + "/" + b.rangeAttackChange + "/" + b.armourChange + "/" + b.healthChange + "）"); return false; }
            if (b.costValueOptions != 0 || b.meleeAttackValueOptions != 0 || b.rangeAttackValueOptions != 0 || b.armourValueOptions != 0 || b.healthValueOptions != 0 || b.randomValueChange != 0)
            { NoteStructuredCostBuffDrift(card.Id, "valueOptions/randomValueChange 非零（动态值不归本波）"); return false; }
            if (b.untilEndOfTurn != 0 || b.untilPlayerTurnStart != 0 || b.untilEnemyTurnStart != 0 || b.untilFollowingPlayerTurnStart != 0 || b.untilNextAttack != 0)
            { NoteStructuredCostBuffDrift(card.Id, "带 until* 时长旗标（限时费不归本波）"); return false; }
            // ⚠️ TAU20：truth buff 的 extrinsic/extrinsicVariable 两位都是 0（快照照真值严格核对）；原版 PlayAbility ca30 在运行期按 abilityData.whileInPlay 置 eff.extrinsic=true（trigger 20 才触发），
            //    那一位由 Auras.Recompose 的在场/离场生命周期承载，不写回 truth DTO。truth 若把这两位之一改成非零 ⇒ 不是本波已取证形状 ⇒ 整卡回落。
            if (b.extrinsic != 0 || b.extrinsicVariable != 0)
            { NoteStructuredCostBuffDrift(card.Id, "extrinsic/extrinsicVariable 非零（真值静态光环/可变光环不归本波）"); return false; }
            if (b.doNotStack != 0 || b.markOfChaosType != 0 || b.permanentBuff != 0 || b.trait != 0 || b.traitValue != 0 || b.newRace != 0
                || b.daemonHostType != 0 || b.mutationType != 0 || b.triggerEnchantAnim != 0)
            { NoteStructuredCostBuffDrift(card.Id, "doNotStack/markOfChaos/trait/enchantment/permanentBuff 等非零（特殊分类不归本波）"); return false; }
            if (!string.IsNullOrEmpty(b.effectName) || !string.IsNullOrEmpty(b.effectText)
                || (b.enchantment != null && (b.enchantment.m_FileID != 0 || b.enchantment.m_PathID != 0)))
            { NoteStructuredCostBuffDrift(card.Id, "buff 引用附魔/自定义文本非空"); return false; }
            // 通道与快照自洽（防表行写错通道）
            if (w.Lane == "tactic" && (w.Keyword != null || w.TriggerNumber != 0 || w.Ca != 30)) { NoteStructuredCostBuffDrift(card.Id, "表行通道自相矛盾（tactic）"); return false; }
            if (w.Lane == "kw" && (string.IsNullOrEmpty(w.Keyword) || w.TriggerNumber != 0 || w.Ca != 30)) { NoteStructuredCostBuffDrift(card.Id, "表行通道自相矛盾（kw）"); return false; }
            if (w.Lane == "aura" && (w.Keyword != null || w.TriggerNumber != 20 || w.Ca != 30 || w.KeywordFilter == 0)) { NoteStructuredCostBuffDrift(card.Id, "表行通道自相矛盾（aura）"); return false; }
            plan = new StructuredCostBuffPlan { Row = w, Card = card, CardId = card.Id, Lane = w.Lane, CostChange = b.costChange };
            return true;
        }

        static bool StcKeywordMatchesPlan(string keyword, StructuredCostBuffPlan plan)
        {
            if (plan == null || plan.Lane != "kw" || string.IsNullOrEmpty(plan.Row.Keyword) || string.IsNullOrEmpty(keyword)) return false;
            string reqName = TriggerNameOfKeyword(keyword);
            string rowName;
            if (reqName == null || !CardDef.TryAbilityTriggerNameOfNumber(plan.Row.TriggerNumber, out rowName)) return false;
            return string.Equals(reqName, rowName, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>关键词入口 owner：白名单 kw 行（AM4/GSC67）+ 该关键词映射到的原版 trigger 名 == 该行 truth trigger（0=Rally）。</summary>
        internal static bool StructuredCostBuffOwnsKeyword(CardDef card, string keyword)
        {
            StructuredCostBuffPlan p;
            return TryGetStructuredCostBuffPlan(card, out p) && StcKeywordMatchesPlan(keyword, p);
        }

        /// <summary>数值触发入口 owner：只认 kw 行的 trigger 0（TAU20 走 Aura 层、不在这条路，否则会双跑）。</summary>
        internal static bool StructuredCostBuffOwnsTriggerNumber(CardDef card, int triggerNumber)
        {
            StructuredCostBuffPlan p;
            return TryGetStructuredCostBuffPlan(card, out p) && p.Lane == "kw" && p.Row.TriggerNumber == triggerNumber;
        }

        /// <summary>战术正文入口 owner：白名单 tactic 行（UM74）。</summary>
        internal static bool StructuredCostBuffOwnsTacticCard(CardDef card)
        {
            StructuredCostBuffPlan p;
            return TryGetStructuredCostBuffPlan(card, out p) && p.Lane == "tactic";
        }

        /// <summary>战术正文 body owner：白名单 tactic 行；chosen 带 Synapse 时与波1 同口径整条让回旧路（避免半结构化/双 owner）。</summary>
        internal static bool StructuredCostBuffOwnsTacticBody(CardDef card, UnitState chosen)
        {
            if (!StructuredCostBuffOwnsTacticCard(card)) return false;
            if (chosen != null && chosen.Has(KeywordTable.Synapse)) return false;
            return true;
        }

        /// <summary>静态 WhileInPlay 费用光环 owner：白名单 aura 行（TAU20）。由 Auras.Recompose ② 查询；ta50 无 maxTargets ⇒ 不是选牌，是对全体合格手牌的持续筛选。</summary>
        internal static bool StructuredCostBuffOwnsInPlayAura(CardDef card)
        {
            StructuredCostBuffPlan p;
            return TryGetStructuredCostBuffPlan(card, out p) && p.Lane == "aura";
        }

        public static bool StructuredCostBuffOwnsKeywordForTest(CardDef card, string keyword) { return StructuredCostBuffOwnsKeyword(card, keyword); }
        public static bool StructuredCostBuffOwnsTriggerForTest(CardDef card, int triggerNumber) { return StructuredCostBuffOwnsTriggerNumber(card, triggerNumber); }
        public static bool StructuredCostBuffOwnsTacticForTest(CardDef card) { return StructuredCostBuffOwnsTacticCard(card); }
        public static bool StructuredCostBuffOwnsTacticBodyForTest(CardDef card, UnitState chosen) { return StructuredCostBuffOwnsTacticBody(card, chosen); }
        public static bool StructuredCostBuffOwnsInPlayAuraForTest(CardDef card) { return StructuredCostBuffOwnsInPlayAura(card); }

        // ==========================================================================================
        //  账本：ctx.CostMods（唯一费率读点 RuleCore.CostOf）
        // ==========================================================================================
        static void StcRegisterPinned(BattleContext ctx, int handOwner, CardInstance inst, int delta, string by)
        {
            ctx.CostMods.Add(new CostMod
            {
                Player = handOwner,
                HandOf = handOwner,
                Key = "*",                      // ⛔ 别写卡 id：那样手里同名副本会被连坐
                HandInstanceId = inst.Id,
                Delta = delta,
                ExpireTurn = -1,                // 原版这 4 行无 until*/extrinsic ⇒ 一直挂到离开手牌/Reset
                Tag = StructuredCostBuffTag,
            });
            ctx.Log(by + "：原版 `CardScript__AddEffect.c:331-457` case 2（buffType2 changeCost=" + (delta > 0 ? "+" : "") + delta
                  + "）→ 挂到手牌实体「" + inst.Card.Name + "」#" + inst.Id + "（钉该份；现价 " + CostOf(ctx, handOwner, inst) + "，印价 " + inst.Card.Cost
                  + "；原版 `EntityScript__get_CurrentCost.c:30-92` = clamp0(印价+Σ costChange)）");
        }

        /// <summary>
        /// 清掉**本文件 Tag** 钉在这一份实例上的费用记录（别的来源/旧 lowercost/inccost 的 CostMod 一条不动）。
        /// 调用点：① 真实出牌扣费之后（PlayCardCore/PlayTacticCore）：对应原版离手后不再作为手牌计费，随后回手/重置亦不带回；② ResetHandCardToValuesInHand：对齐 ResetToValuesInHand 清 activeEffects。
        /// 销毁式离手（弃/消失）走既有 RuleCore.RemoveCostEffects（按 HandInstanceId 全摘，已含本 Tag）。
        /// </summary>
        internal static int StructuredCostBuffClearPinnedForInstance(BattleContext ctx, CardInstance inst)
        {
            if (ctx == null || inst == null) return 0;
            int removed = 0;
            for (int i = ctx.CostMods.Count - 1; i >= 0; i--)
            {
                var m = ctx.CostMods[i];
                if (m == null) continue;
                if (!string.Equals(m.Tag, StructuredCostBuffTag, StringComparison.Ordinal)) continue;
                if (m.HandInstanceId != inst.Id) continue;
                ctx.CostMods.RemoveAt(i);
                removed++;
            }
            return removed;
        }

        // ==========================================================================================
        //  选牌（ta50 + maxTargets1 + selectFromChooseResolution）：复用旧单机面板通道 TakePickCard / FindZoneInstance
        // ==========================================================================================
        static bool StcIsFriendlyHandTroop(CardInstance h)
        {
            return h != null && h.Card != null && string.Equals(h.Card.Type, "unit", StringComparison.Ordinal);
        }

        static bool StcIsAnyHandCard(CardInstance h)
        {
            if (h == null || h.Card == null) return false;
            string t = h.Card.Type;
            return string.Equals(t, "unit", StringComparison.Ordinal) || string.Equals(t, "tactic", StringComparison.Ordinal) || string.Equals(t, "defence", StringComparison.Ordinal);
        }

        static List<CardInstance> StcCandidates(BattleContext ctx, StructuredCostBuffPlan plan, int owner, out int handOwner, out string srcKind)
        {
            var list = new List<CardInstance>();
            handOwner = owner; srcKind = "hand";
            if (plan.CardId == "GSC67") { handOwner = 1 - owner; srcKind = "enemyhand"; }
            var ps = ctx.Players[handOwner];
            if (ps == null || ps.Hand == null) return list;
            bool any = plan.CardId == "GSC67";
            for (int i = 0; i < ps.Hand.Count; i++)
            {
                var h = ps.Hand[i];
                if (any ? StcIsAnyHandCard(h) : StcIsFriendlyHandTroop(h)) list.Add(h);
            }
            return list;
        }

        static CardInstance StcPickOne(BattleContext ctx, int owner, string srcKind, List<CardInstance> cands, CardDef card, string by)
        {
            var candsDef = new List<CardDef>(cands.Count);
            for (int i = 0; i < cands.Count; i++) candsDef.Add(cands[i].Card);
            // 面板 ask op：与旧路同一份 `PlayerChooseOps(card)`（解析自卡面 ask 文本）；找不到才用等价最小 op（peek 键可能对不上 ⇒ 只是不走预烧）。
            EffectOp ask = null;
            var asks = PlayerChooseOps(card);
            if (asks != null)
                for (int i = 0; i < asks.Count; i++)
                {
                    var o = asks[i];
                    if (o != null && o.Verb == "choosecard") { ask = o; break; }
                }
            if (ask == null) ask = new EffectOp { Verb = "choosecard", ChooseSrc = srcKind, ChooseWhat = "", Source = card != null ? (card.Desc ?? "") : "" };
            // 旧 DoChooseCard / ResolveOps 的「一条能力一个窗口」：先清代词槽，选中后三个槽都写。
            ctx.LastChosenCard = null;
            ctx.LastCreated.Clear();
            var unresolved = new List<string>();
            var pick = TakePickCard(ctx, owner, ask, candsDef, by, "选牌", unresolved);
            if (pick == null) return null;
            var pickedInst = FindZoneInstance(ctx, owner, srcKind, pick);
            if (pickedInst == null) return null;
            ctx.LastCreated.Clear();
            ctx.LastCreated.Add(pickedInst);
            ctx.LastChosenCard = pickedInst;
            ctx.CardChosenInSelection = pick;
            if (srcKind == "enemyhand") ctx.Emit(EvtKind.Draw, owner, -1, pick.Id, effect: "display");
            return pickedInst;
        }

        // ==========================================================================================
        //  执行体：关键词（AM4/GSC67 Rally）· 战术正文（UM74）· 静态光环登记（TAU20）
        // ==========================================================================================
        /// <summary>关键词队列体内调用（StructuredAbilityPilot.ExecuteStructuredPilotKeyword 转来）。返回本次生效的份数（0/1）。</summary>
        internal static int ExecuteStructuredCostBuffKeyword(BattleContext ctx, UnitState carrier, string keyword, UnitState chosen)
        {
            if (ctx == null || carrier == null || carrier.Card == null) return 0;
            StructuredCostBuffPlan plan;
            if (!TryGetStructuredCostBuffPlan(carrier.Card, out plan) || !StcKeywordMatchesPlan(keyword, plan)) return 0;
            int owner = -1;
            if (carrier.OwnerSeat >= 0) owner = carrier.OwnerSeat; else FindUnit(ctx, carrier, out owner, out _);
            if (owner < 0 || owner > 1) { ctx.Log("⚠️ B03 费用结构化：" + carrier.Name + " 找不到 owner ⇒ 本行不结算"); return 0; }
            return RunStructuredCostBuffRow(ctx, owner, plan, "结构化B03费用·" + plan.CardId + "·" + keyword);
        }

        /// <summary>数值触发路（StructuredAbilityPilot.ExecuteStructuredPilotTrigger 转来）：只认 kw 行的 trigger 0。</summary>
        internal static int ExecuteStructuredCostBuffTrigger(BattleContext ctx, UnitState carrier, int triggerNumber, UnitState acting, UnitState target)
        {
            if (ctx == null || carrier == null || carrier.Card == null) return 0;
            StructuredCostBuffPlan plan;
            if (!TryGetStructuredCostBuffPlan(carrier.Card, out plan) || plan.Lane != "kw" || plan.Row.TriggerNumber != triggerNumber) return 0;
            int owner = -1;
            if (carrier.OwnerSeat >= 0) owner = carrier.OwnerSeat; else FindUnit(ctx, carrier, out owner, out _);
            if (owner < 0 || owner > 1) { ctx.Log("⚠️ B03 费用结构化：" + carrier.Name + " 找不到 owner ⇒ 本行不结算"); return 0; }
            return RunStructuredCostBuffRow(ctx, owner, plan, "结构化B03费用·" + plan.CardId + "·trigger" + triggerNumber);
        }

        static int RunStructuredCostBuffRow(BattleContext ctx, int owner, StructuredCostBuffPlan plan, string by)
        {
            if (ctx == null || plan == null || plan.Row == null || (plan.Lane != "kw" && plan.Lane != "tactic")) return 0;
            StructuredCostBuffExecutionsForTest++;
            // 一条 ability 一个代词窗口（与旧 ResolveOps 入口 / DoChooseCard 同口径）：本次没选到就留空，⛔ 不让上一张卡的选牌/造牌残值漏给后续分句。
            ctx.LastChosenCard = null;
            ctx.LastCreated.Clear();
            int handOwner; string srcKind;
            var cands = StcCandidates(ctx, plan, owner, out handOwner, out srcKind);
            if (cands.Count == 0)
            {
                // 原版 GetTargets ta50 返回空表 ⇒ PlayAbility 循环 0 次：不生效、不报错（成本：选牌动作本身已结算）。
                ctx.Log(by + "：原版 `AbilityLogic__PlayAbility.c:1176-1260` 目标表为空（" + srcKind + " 里没有合格的"
                      + (plan.CardId == "GSC67" ? "牌" : "troop") + "）⇒ 本次无目标、不登记费用修正");
                return 0;
            }
            var inst = StcPickOne(ctx, owner, srcKind, cands, plan.Card, by);
            if (inst == null) { ctx.Log(by + "：选牌未得到合法实例 ⇒ 本次不登记费用修正（⛔ 不猜）"); return 0; }
            StcRegisterPinned(ctx, handOwner, inst, plan.CostChange, by);
            return 1;
        }

        /// <summary>战术正文执行体（UM74）：owner=出牌方，目标=己方手牌一支 troop。</summary>
        internal static int RunStructuredCostBuffTacticBody(BattleContext ctx, int owner, CardDef card, UnitState chosen, string by)
        {
            if (ctx == null || card == null || owner < 0 || owner > 1) return 0;
            StructuredCostBuffPlan plan;
            if (!TryGetStructuredCostBuffPlan(card, out plan) || plan.Lane != "tactic") return 0;
            if (chosen != null && chosen.Has(KeywordTable.Synapse)) return 0;
            return RunStructuredCostBuffRow(ctx, owner, plan, by);
        }

        /// <summary>
        /// 战术/防御正文队列体的分叉点（EffectResolver.PlayTacticBodyDeferred 由调波1包装改为先调本方法）：
        /// 命中本费用子波（UM74）→ 结构化登记并 return（旧 ResolveOps 不跑）；否则原样转回波1包装（其内再转 B06/B02/旧路）。
        /// </summary>
        internal static void RunTacticBodyOpsWithCostBuffOwner(BattleContext ctx, int p, CardDef card, List<EffectOp> ops, UnitState chosen,
                                                               List<string> unresolvedSink, bool[] paidFlags, List<BattleEvent> groupSinks, int[] groupOfOp)
        {
            if (StructuredCostBuffOwnsTacticBody(card, chosen))
            {
                RunStructuredCostBuffTacticBody(ctx, p, card, chosen, "结构化B03费用·" + (card != null ? (card.Id ?? card.Name) : "?") + "·tactic");
                return;
            }
            RunTacticBodyOpsWithStatCostBuffOwner(ctx, p, card, ops, chosen, unresolvedSink, paidFlags, groupSinks, groupOfOp);
        }

        /// <summary>truth keywordFilter（CardDef.cs:6351 Keyword 枚举）→ CreatePool.KindWords 的兵种词。只列本波需要且经数据核对的档。</summary>
        static string StcKindWordOfKeyword(int keywordFilter)
        {
            switch (keywordFilter)
            {
                case 30: return "drone";
                default: return null;
            }
        }

        /// <summary>
        /// TAU20 等 aura 行的 truth 驱动登记（由 Auras.Recompose ② 在旧 AuraSpec 循环前调用；旧循环对 owned 来源跳过其 CostLess 登记）。
        /// 每个在场来源登记一条模板级 `CostMod { Tag=Auras.GrantTag }`（Player=p · Key="*" · Criteria.KindWord="drone" · Delta=costChange）：
        /// 由 `RuleCore.CostOf` 每次现算筛**手牌**；Recompose ① 已把所有 GrantTag 撤掉 ⇒ 来源离场即失效、同场多张来源各自一条叠加（与原版每个 Piranha 源各挂一条 extrinsic 记录、离场 BroadcastRemoveEffectsFrom 整份撤同形）。
        /// </summary>
        internal static void StructuredCostBuffRegisterAuraCostMods(BattleContext ctx, int p)
        {
            if (ctx == null || p < 0 || p > 1) return;
            var ps = ctx.Players[p];
            if (ps == null || ps.Board == null) return;
            for (int s = 0; s < BoardSpec.Size; s++)
            {
                var src = ps.Board[s];
                if (src == null || src.Card == null) continue;
                StructuredCostBuffPlan plan;
                if (!TryGetStructuredCostBuffPlan(src.Card, out plan) || plan.Lane != "aura") continue;
                string kw = StcKindWordOfKeyword(plan.Row.KeywordFilter);
                if (kw == null) continue;
                ctx.CostMods.Add(new CostMod
                {
                    Player = p,
                    Key = "*",
                    Delta = plan.CostChange,
                    Criteria = new CardCriteria { KindWord = kw },
                    Tag = Auras.GrantTag,
                });
                StructuredCostBuffExecutionsForTest++;
                ctx.Log("结构化B03费用·" + plan.CardId + "·WhileInPlay：原版 `PlayAbility.c:1176-1260` + `RawCardScript__UpdateWhileInPlay.c`（trigger 20 运行期 extrinsic）⇒ 己方手牌中 keywordFilter="
                      + plan.Row.KeywordFilter + "（" + kw + "）各 " + (plan.CostChange > 0 ? "+" : "") + plan.CostChange + " 费，直到来源离场（`BroadcastRemoveEffectsFrom` + `RemoveExtrinsicEffectsFrom`）");
            }
        }
    }
}
