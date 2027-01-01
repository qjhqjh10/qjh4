// StructuredChoice_DynamicPool.cs — 会话509 · D2b · 普通战术正文 ca70 / ca100「动态池纯随机」通用执行 owner（第一版）
//
// ── 定位（无卡号白名单；只认 truth/runtime 封闭形状）───────────────────────────────────────────────────────
//   普通战术（cardType=20 · 唯一 normal ability trigger=0 ThisCardPlayed）的全部 logic 行都是
//   `chosenAbility=70 summonUnit` 或 `chosenAbility=100 createCardInHand`，且 `summonCriteria.unitsToSummon` 缺席/为空、
//   `summonAllTargets==0`、`chooseCardInPlay==0`、`selectFromChooseResolution==0`、`multiplier` 为 any（非动态次数）、
//   过滤只落 `logic.targetCriteria`（36 格）已审计的卡面筛选字段。整卡由本 owner 一次接管，逐行委派既有唯一行执行器（B115）：
//     · ca70  → `RuleCore.RunSummonUnitRowOfEnchantment`：`GetCardsToSummon` 支④ → `ScanCollectionForSummon` →
//               `ctx.GetRandomInt(0,候选数)` 取 1 张 → `ctx.NewInstance` → `DeployFree(..., DeploySource.Summon, req)`；
//     · ca100 → `RuleCore.RunCreateCardInHandRowOfEnchantment`：同一份支④取 1 张 → `ctx.NewInstance` → `AddCardToHandWithinLimit`。
//   本文件**不另写** RNG / 候选池扫描 / 落场 / 进手 / 满手状态机；只做：truth 封闭形状闸 + 运行期投影闸 + 整卡逐行派发 + 独立计数。
//   入口只接在 `StructuredAbility_AtomEngine.cs` 的 `TryExecuteStructuredAtomTactic`（旧 v1–v23 行组合器与 D2a 多模板都未认领之后）。
//   不接关键词队列、不接 active/alternative、不接多 ability 卡、不接 boardCriteria/actingCardCriteria 闸（一律 NotMine）。
//
// ── 原版语义（第一权威 d:/2/tools/decomp_full；ILSpy clean：d:/2/tools/cpp2il/out_cpp2il_dev_ilspy/AbilityLogic.cs）──
//   · `AbilityLogic__PlayAbility.c:182-237`：轮数 `local_178 = 1`（multiplier.targetsAffected==0 any）；`furtherMultiplier(+0x38)>0` 才乘。
//     ⇒ 本 owner 只放行 multiplier 中性（any）；fm>=0 原样交 B115 `TryRepeatsOfEnchantment`（fm>0 ⇒ repeats=fm；fm==0 ⇒ 1）。
//   · `AbilityLogic__PlayAbility.c:723-877`（case 0x46 = ca70）：`do { GetCardToSummon(...) } while (++i < local_178)`；
//     对返回表逐张取 raw → `AddSummonUnit(raw, slot, side, priority, …, thisCard.raw, 0, flags)`。**普通 ca70 直接用 raw**；
//     只有 ca72/75/77 才 `GetNewInstanceOfThisEffect`+`AdjustCardEffect`。同行 damage/buff/heal 等不被该分支读取（休眠残值）。
//     收件侧：`bVar22 = thisCard.isPlayer != summonCriteria.isForEnemy` → 对侧/己侧棋盘；落点由 `createAtPos` 四档算请求格
//     （`:759-793`；默认 `GetNextSlotWithoutDisplacing`）。新单位在结算时由 `_ResolveSummonUnit` 新建实例并把 createdBy 记成能力属主。
//   · `AbilityLogic__PlayAbility.c:986-1037`（case 0x64 = ca100）：循环 local_178 轮 → 每轮 `GetCardToSummon` → 返回模板逐张
//     `AddNewCardToHand(bm, raw, thisCard, thisCard.isPlayer != acting.isPlayer, …)`；不读同行 damage/heal/buff/handBuff/manaBuff/pa。
//     收牌方：原版 `AddNewCardToHand.c:46-53` 的第 4 实参 = `thisCard.isPlayer != summonCriteria.isForEnemy`（施放方 isPlayer=true ⇒
//     isForEnemy=0 给自己、=1 给对手）。B115 `side = IsForEnemy!=0 ? 1-owner : owner` 与此同口径（isForEnemy=0 的 EC52 进施放方手已实机钉住；
//     本文件 B534 EDGE 再用 truth+runtime 同步合成 isForEnemy=1 钉反向去处：单位进对手棋盘、新牌进对手手）。
//   · `AbilityLogic__GetCardToSummon.c:42-101`（unitsToSummon 明确为空 ∧ chooseCardInPlay==0 ⇒ 动态池支④）：
//       正序遍历 `PlayerDataManager.fullCardCollection` → 每张 raw：
//         `FilterMethods.CheckIfRawCardMeetsCriteria(raw, abilityLogic.targetCriteria(+0x28), manager, thisCard.isPlayer)` 真（`.c:71-73`）
//         ∧ `raw.cantBeRandomlyCreated(+0x44)==0`（`.c:80`）
//         ∧ `!raw.IsHidden()`（虚表 +0x2a8 → `PlayerItem.IsHidden` → `FeatureConfig.IsItemHidden`，`.c:88`）
//         ⇒ 追加候选（**保持集合顺序**，不去重、不排序）。
//   · `AbilityLogic__GetCardToSummon.c:150-187`（`LAB_1808171c0` 共同收尾）：候选空 ⇒ 空表（不耗 RNG）；`summonAllTargets!=0` ⇒ 整表原序；
//        否则 `BattleManager.GetRandomInt(manager, 0, 候选数)` 恰好一次取下标 → 返回**该 1 张**（新表）。
//     `MatchData__GetRandomInt.c:18-25`：`max<=min+1` 直接返 min（**不耗游标**）；否则 `raw[cursor++ % len] % (max-min)` = `ctx.GetRandomInt`。
//     ⇒ 每次 `GetCardsToSummon` 调用：候选数 N>=2 耗 1 枚游标；N==1 不耗；N==0 不耗且该轮无动作。每轮重新扫池重新抽（不是一次抽完）。
//   · ca70 满场（🆕 会话511 · d2bfix 已订正为原版口径）：原版 `PlayAbility.c:733-875` 固定跑 `local_178` 轮（`do{}while(++i < local_178)`），
//     每轮先 `GetCardToSummon`（候选 N≥2 耗 1 枚游标，`MatchData__GetRandomInt.c:18-25`）；`AddSummonUnit` 只入队，出队时满场才失败
//     （`_ResolveSummonUnit_d__510__MoveNext.c:64,256`）。B115 `RunSummonUnitRowOfEnchantment` 已改：`boardFull` 只闩住后续 `DeployFree`、**不再当循环条件**
//     ⇒ GOF48（单行 fm8）满场/半满 rngΔ 仍 8，落地数仍只有真实空格那么多；fm≤1 各卡（每行 1 轮）消耗不变。本 owner `summoned` 计数仍 = B115 返回的真落地数。
//     （旧注「停余下轮次 / B115 既有取舍」作废。）
//   · ca100 满手：`PlayerHand._AddCardNotDrawnToHand` 见 `Count<MaxCardsInHand` 才入手，满手 ⇒ 刚造的实例 `SendToCemetery`（= `AddCardToHandWithinLimit`
//     → `AddToCemetery`）。原版 `_ResolveCreateHandCard…MoveNext.c:114-128` state3 `:117 BroadcastCardCreated` **无条件**（溢出实例已送墓地也发手牌+棋盘两跳）；
//     raw.SpellType==230 另有破坏预广播（state1，进手前）。🆕 会话511 · d2bfix：本 owner 真进手与溢出实例**都**发两跳（与 LineA.CreateFixed 同口径）。
//   · `BattleContext.NewInstance`：`createdBy = ActingUnit?.Card ?? CreationSource`。本 owner 战术入口与 D2a 同：`CreationSource=card`、`ActingUnit=null`。
//
// ── ⚠️ 候选域/顺序（本次实读的硬事实；未证部分如实标，不静默换序）────────────────────────────────────────────
//   · 原版 `fullCardCollection`（clean ILSpy `PlayerDataManager.cs:5547` → `CollectionManager.FullCardCollection`）由
//     `AssetBundleManager.ProcessBundleCardlist(AssetBundleManager.cs:2269)` 逐个 cardlist 资产 `Add` 填充；遍历顺序 =
//     `ExtractAssetsDataFromBundle` 里 `assetBundle.GetAllAssetNames()` 的顺序（按名含 "cardlist" 筛）+ 外层异步加载束的次序；
//     已存在同 uniqueId 则原位替换（`set_Item`）。**不是按 uniqueId 排序，也不是本仓 cards_engine.json 的文件序**。
//     allcards 包 raw 导出（truth 源）按 uniqueId 排序过（`export_allcards.py:229`），同样不能反推原版运行序。
//   · 本仓唯一原语 `B115.ScanCollectionForSummon` 实际扫描 `CardDef.RawCardPool`（cards_engine.json 的 1,142 张主可玩池序，
//     含 13 张自设 TRANSFORM_*、不含 222 张池外隐藏 SO）；`IsHiddenCard` 是「卡名含 (tutorial)」代理，而非原版 `FeatureConfig.IsItemHidden`
//     的远端配置。⇒ **本 owner 的候选集/顺序 = B115/RawCardPool 既有代理域**，与原版 `fullCardCollection` 的域/序**未对拍**。
//     这是全组的已知头号风险：RNG 下标分布/种子对位不能据此声称与原版逐位一致；本 owner 不另写第二套池序/洗牌，复用唯一原语并在此明示。
//     要升级为可落账原版口径，需另有原版运行期 `fullCardCollection` 域/序读数（L0a 动态）或 B115 换域，均不在本文件范围。
//
// ── 形状闸（整卡；任一不符 ⇒ truth 不符静默拒认零计数零 Drift；运行期投影不符 ⇒ kit.Drift 一次并拒认，零状态零 RNG）──
//   truth（live CardAbilitiesTruth.Find）：
//     · cardType==20 战术；hasActiveAbility/hasAlternativeAbility/targeted==0；activeAbility/alternativeAbility 全中性；恰 1 条 ability；
//     · ability.trigger==0、triggerValue==0、priority==0、abilityContext==0、randomAbilityChoice==0；
//       actingCardCriteria/targetCriteria/boardCriteria/multiCountCriteria 全中性（无闸/无条件）；
//     · logic 行数>=1；每行 chosenAbility∈{70,100}；playersAffected==0（原版 ca70/ca100 分支不读，沉睡值，仅收观测到的 0）；
//       furtherMultiplier>=0；chanceOfHappening==0；checkIfCasterInPlay==0；multiplier 全中性（any ⇒ 1 轮，不接受动态次数）；
//     · 每行 targetCriteria 必须是**实际参与卡面筛选**的封闭形：
//         targetsAffected==10、friendlyUnits==1、includeMinions==1、maxTargets==1（观测到的固定格；friendlyUnits/maxTargets 原版卡面筛选不读，仅作已审计残值）；
//         selectFromChooseResolution==0；conditionsFilter/excludeCondition/playerTurn/countOptions/triggerIf/referenceValue/countCriteria 全中性；
//         filterSpecificCards/excludeEnchantments 皆空；enemyUnits/includeHero/includeSpells/includeWhispers/includeWeapons/includeRemnants/
//         includeHeroParts/includeSelf/excludeNotSelf/excludeSimilarCards/excludeTargetted/excludeFriendlyHero/excludeEnemyHero/targetSelectMethod 全 0；
//         其余只允许 `TargetCriteriaEval.MatchesRawCard` 确已消费的卡面筛选格取任意值：chosenArmy/armyFilter/keywordFilter/excludeRace/
//         traitsFilter/excludeTrait/spellType/attackFilter(+Option)/currentHealthFilter(+Option)/manaCostFilter(+Option)/rarityFilter(+Option)；
//     · 每行 summon（缺席≡全 0）：unitsToSummon 缺席或空；summonAllTargets==0；chooseCardInPlay==0；keepEffects==0；shouldRemoveFromCemetery==0；
//       isForEnemy∈{0,1}；ca70 时 createAtPos∈{0,14}、moveToPos∈{0,14}（池内观测两档；其余档原版 LogWarning 退默认，未纳入封闭形）；
//       ca100 时 createAtPos==0、moveToPos==0（观察到的唯一休眠形）；
//     · 同行休眠残值：ca100 行 damage/heal/buff/handBuff/manaBuff 必须全中性；ca70 行 heal/handBuff/manaBuff 全中性，damage 与 buff 要么都中性，
//       要么恰是审计到的 GOF48 组合 `damage{min3,max5,damageType5,valueOptions8}` + `buff{buffType3,trait930,其余全0}`（原版 ca70 不读，只入闸不施放）。
//   runtime（CardDef；逐项与 truth 对账）：
//     · Id/Name 与 truth 一致；CardType==20、IsUnit==false、SpellType==0、HasActiveAbility==0、HasAlternativeAbility==0；
//     · TriggerAbilityIndices 非空且全列恰为 truth 行序 (Ab=0,Lg=i,Trigger=0,TriggerValue=0,Ca=行 Ca,Pa=行 playersAffected)；
//     · HasAbilitySummon && AbilitySummons.Length==行数；每行 AbilitySummonAt(0,i) 与 truth 逐格一致（Ab/Lg/IsForEnemy/CreateAtPos/MoveToPos，
//       all/choose/keep/cem 全 0，UnitsToSummon null 或空）；
//     · AbilityMultipliersVersioned==true && AbilityTargets 恰一行 Trigger==0：FurtherMultiplier 数组长度=行数且逐行 == truth furtherMultiplier（轮数投影，
//       防 truth fm 被改成另一个合法正整数而静默改 RNG 轮数）；TargetsAffected 数组逐行 == truth targetsAffected(10)；
//     · AbilityTargetCriteriaVersioned==true；每行 AbilityTargetCriteriaAt(0,i) 非空、SelectFromChooseResolution==0、且与 truth targetCriteria
//       逐格一致（复用 D2a `Chd2aRuntimeCriteriaMatches`：36 格 + 两引用表；真值 PlayerTurn 0≡运行期 -1 any）。
//
// ── 计数（独立 OwnerAuditKit，tag B534DYPOOL；不读写 _atomKit / D2a / v1–v23 计数）──
//   executions=整卡认领执行次数 · rows=已执行 logic 行数 · summoned=ca70 真落地新单位数（B115 返回）· created=ca100 真进手新实例数 ·
//   overflow=ca100 满手进收牌方弃牌堆的新实例数；drift=truth 封闭形通过但运行期投影漂移的拒认次数（truth 不符静默拒绝不记）。
using System;
using System.Collections.Generic;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        internal const string ChoiceDynTag = "B534DYPOOL";
        internal const int ChoiceDynCaSummonUnit = 70;
        internal const int ChoiceDynCaCreateCardInHand = 100;
        internal const int ChoiceDynCardTypeTactic = 20;
        internal const int ChoiceDynSpellTypeSabotage = 230;

        static readonly OwnerAuditKit _choiceDynKit = new OwnerAuditKit(ChoiceDynTag, "*", "executions", "rows", "summoned", "created", "overflow");

        public static int StructuredChoiceDynExecutionsForTest { get { return _choiceDynKit.Get("executions"); } }
        public static int StructuredChoiceDynRowsForTest { get { return _choiceDynKit.Get("rows"); } }
        public static int StructuredChoiceDynSummonedForTest { get { return _choiceDynKit.Get("summoned"); } }
        public static int StructuredChoiceDynCreatedForTest { get { return _choiceDynKit.Get("created"); } }
        public static int StructuredChoiceDynOverflowForTest { get { return _choiceDynKit.Get("overflow"); } }
        public static int StructuredChoiceDynDriftRejectsForTest { get { return _choiceDynKit.DriftRejects; } }
        public static string StructuredChoiceDynCountersForTest() { return _choiceDynKit.CountersText(); }
        public static void ResetStructuredChoiceDynForTest() { _choiceDynKit.Reset(); }

        internal sealed class StructuredChoiceDynRow
        {
            public int AbilityIndex, LogicIndex, Ca, PlayersAffected, FurtherMultiplier, IsForEnemy, CreateAtPos, MoveToPos;
            public int PlannedRounds;
        }

        internal sealed class StructuredChoiceDynPlan
        {
            public string CardId, Name;
            public int CardType, Trigger;
            public StructuredChoiceDynRow[] Rows;
        }

        /// <summary>只读快照（DATA 断言用；不参与执行、不触计数）。</summary>
        public sealed class StructuredChoiceDynSnapshot
        {
            public string CardId, Name;
            public int CardType, Trigger, Rows, TriggerValue;
            public int[] Ca, PlayersAffected, FurtherMultiplier, IsForEnemy, CreateAtPos, MoveToPos, PlannedRounds;
            public int[] TargetsAffected, ChosenArmy, ArmyFilter, KeywordFilter, TraitsFilter, ManaCostFilter, ManaCostFilterOption;
        }

        // ── truth 中性 / 残值判定（逐字段；Unity JsonUtility 把缺席对象物化成全零对象 ⇒ 一律按字段值判）──

        static bool DypStrArrayEmpty(string[] a) { return a == null || a.Length == 0; }
        static bool DypIntArrayEmpty(int[] a) { return a == null || a.Length == 0; }

        static bool DypActiveAbilityNeutral(CardAbilitiesTruth.ActiveAbilityDto a)
        {
            if (a == null) return true;
            if (a.manaCost != 0 || a.plasmaCost != 0 || a.psychicCost != 0 || a.targeted != 0 || a.playAnim != 0 || a.needsLoading != 0) return false;
            if (a.logic != null && a.logic.Length > 0) return false;
            return Chd2aCriteriaAbsent(a.targetCriteria);
        }

        /// <summary>truth 行 targetCriteria：卡面级动态扫描已审计封闭形（见文件头）。</summary>
        static bool DypTruthTargetFilterOk(CardAbilitiesTruth.CriteriaDto c)
        {
            if (c == null) return false;
            if (!DypStrArrayEmpty(c.filterSpecificCards) || !DypIntArrayEmpty(c.excludeEnchantments)) return false;
            // 固定格（ta10 = 随机友方单位；后两格原版卡面筛选不读，仅作观测到的残值）
            if (c.targetsAffected != 10 || c.friendlyUnits != 1 || c.includeMinions != 1 || c.maxTargets != 1) return false;
            if (c.selectFromChooseResolution != 0) return false;
            // board 自有四格 + countCriteria：绝不是动态池筛选读取的格
            if (c.playerTurn != 0 || c.countOptions != 0 || c.triggerIf != 0 || c.referenceValue != 0) return false;
            if (!Chd2aCountCriteriaNeutral(c.countCriteria)) return false;
            // 条件格：原版 CheckIfRawCardMeetsCriteria 不读它们 ⇒ 非零即未映射形状，拒收
            if (c.conditionsFilter != 0 || c.excludeCondition != 0) return false;
            // 未消费/未观测的棋盘格全 0
            if (c.enemyUnits != 0 || c.includeHero != 0 || c.includeSpells != 0 || c.includeWhispers != 0 || c.includeWeapons != 0
                || c.includeRemnants != 0 || c.includeHeroParts != 0 || c.includeSelf != 0 || c.excludeNotSelf != 0 || c.excludeSimilarCards != 0
                || c.excludeTargetted != 0 || c.excludeFriendlyHero != 0 || c.excludeEnemyHero != 0 || c.targetSelectMethod != 0) return false;
            // 其余允许取任意值的格 = MatchesRawCard 确已消费：chosenArmy/armyFilter/keywordFilter/excludeRace/traitsFilter/excludeTrait/spellType/
            // attackFilter(+Option)/currentHealthFilter(+Option)/manaCostFilter(+Option)/rarityFilter(+Option)。
            return true;
        }

        /// <summary>truth buff 恰为 GOF48 休眠残值 {buffType:3 addTrait, trait:930, 其余全 0}。</summary>
        static bool DypGof48BuffExact(CardAbilitiesTruth.BuffDto b)
        {
            if (b == null) return false;
            if (b.enchantment != null && (b.enchantment.m_FileID != 0 || b.enchantment.m_PathID != 0)) return false;
            if (b.triggerEnchantAnim != 0 || b.extrinsic != 0 || b.extrinsicVariable != 0 || b.untilEndOfTurn != 0 || b.untilPlayerTurnStart != 0
                || b.untilEnemyTurnStart != 0 || b.untilFollowingPlayerTurnStart != 0 || b.untilNextAttack != 0) return false;
            if (!string.IsNullOrEmpty(b.effectName) || !string.IsNullOrEmpty(b.effectText)) return false;
            if (b.traitValue != 0 || b.newRace != 0 || b.meleeAttackValueOptions != 0 || b.rangeAttackValueOptions != 0 || b.armourChange != 0
                || b.armourValueOptions != 0 || b.healthChange != 0 || b.healthValueOptions != 0 || b.costChange != 0 || b.costValueOptions != 0
                || b.randomValueChange != 0 || b.permanentBuff != 0 || b.doNotStack != 0 || b.markOfChaosType != 0 || b.daemonHostType != 0
                || b.mutationType != 0 || b.meleeAttackChange != 0 || b.rangeAttackChange != 0) return false;
            return b.buffType == 3 && b.trait == 930;
        }

        /// <summary>truth damage 恰为 GOF48 休眠残值 {min3,max5,damageType5,valueOptions8}。</summary>
        static bool DypGof48DamageExact(CardAbilitiesTruth.DamageDto d)
        {
            return d != null && d.minDamage == 3 && d.maxDamage == 5 && d.damageType == 5 && d.valueOptions == 8;
        }

        /// <summary>ca70 行休眠残值：全中性，或恰为审计到的 GOF48 damage+buff 成对残值；heal/handBuff/manaBuff 恒中性。</summary>
        static bool DypCa70ResidueOk(CardAbilitiesTruth.LogicDto lg)
        {
            if (!PilotTruthHealNeutral(lg.heal) || !Chd2aHandBuffNeutral(lg.handBuff) || !PilotTruthManaNeutral(lg.manaBuff)) return false;
            bool dNeutral = PilotTruthDamageNeutral(lg.damage), bNeutral = PilotTruthBuffNeutral(lg.buff);
            if (dNeutral && bNeutral) return true;
            return DypGof48DamageExact(lg.damage) && DypGof48BuffExact(lg.buff);
        }

        /// <summary>ca100 行休眠残值：damage/heal/buff/handBuff/manaBuff 必须全中性（原版 ca100 分支一个都不读；非中性形未审计 ⇒ 拒收）。</summary>
        static bool DypCa100ResidueOk(CardAbilitiesTruth.LogicDto lg)
        {
            return PilotTruthDamageNeutral(lg.damage) && PilotTruthBuffNeutral(lg.buff) && PilotTruthHealNeutral(lg.heal)
                && Chd2aHandBuffNeutral(lg.handBuff) && PilotTruthManaNeutral(lg.manaBuff);
        }

        // ── truth 整卡封闭形状（纯函数；失败静默 false；不触计数、不读局面）──

        static bool DypTryRowFromTruth(CardAbilitiesTruth.LogicDto lg, int index, out StructuredChoiceDynRow row, out string why)
        {
            row = null; why = null;
            if (lg == null) { why = "logic[" + index + "] 空"; return false; }
            int ca = lg.chosenAbility;
            if (ca != ChoiceDynCaSummonUnit && ca != ChoiceDynCaCreateCardInHand) { why = "logic[" + index + "] chosenAbility=" + ca + " 不属本案"; return false; }
            if (lg.playersAffected != 0) { why = "logic[" + index + "] playersAffected=" + lg.playersAffected + "≠0（未审计残值）"; return false; }
            if (lg.furtherMultiplier < 0) { why = "logic[" + index + "] furtherMultiplier=" + lg.furtherMultiplier + "<0"; return false; }
            if (lg.chanceOfHappening != 0 || lg.checkIfCasterInPlay != 0) { why = "logic[" + index + "] chance/checkIfCasterInPlay 非零（閘/概率未映射）"; return false; }
            if (!Chd2aCriteriaAbsent(lg.multiplier)) { why = "logic[" + index + "] multiplier 非中性（动态次数未支持）"; return false; }
            if (!DypTruthTargetFilterOk(lg.targetCriteria)) { why = "logic[" + index + "] targetCriteria 不在动态池已审计筛选形"; return false; }
            if (ca == ChoiceDynCaSummonUnit) { if (!DypCa70ResidueOk(lg)) { why = "logic[" + index + "] ca70 同行残值不在已审计形（GOF48 damage+buff 或全中性）"; return false; } }
            else { if (!DypCa100ResidueOk(lg)) { why = "logic[" + index + "] ca100 同行残值非中性（未审计）"; return false; } }

            var sm = lg.summon;
            int isForEnemy = 0, cap = 0, mv = 0, all = 0, choose = 0, keep = 0, cem = 0;
            if (sm != null)
            {
                isForEnemy = sm.isForEnemy; cap = sm.createAtPos; mv = sm.moveToPos; all = sm.summonAllTargets;
                choose = sm.chooseCardInPlay; keep = sm.keepEffects; cem = sm.shouldRemoveFromCemetery;
                if (sm.unitsToSummon != null && sm.unitsToSummon.Length > 0) { why = "logic[" + index + "] unitsToSummon 非空（非动态池：多模板/固定模板不属本案）"; return false; }
            }
            if (isForEnemy != 0 && isForEnemy != 1) { why = "logic[" + index + "] summon.isForEnemy=" + isForEnemy + " 不在 {0,1}"; return false; }
            if (all != 0) { why = "logic[" + index + "] summonAllTargets≠0（整池全取非纯随机；未纳入第一版）"; return false; }
            if (choose != 0) { why = "logic[" + index + "] chooseCardInPlay≠0（支③场上/墓地目标取牌不属本案）"; return false; }
            if (keep != 0 || cem != 0) { why = "logic[" + index + "] keepEffects/shouldRemoveFromCemetery 非零（未审计）"; return false; }
            if (ca == ChoiceDynCaSummonUnit)
            {
                if (cap != 0 && cap != 14) { why = "logic[" + index + "] ca70 createAtPos=" + cap + " 不在已审计 {0,14}"; return false; }
                if (mv != 0 && mv != 14) { why = "logic[" + index + "] ca70 moveToPos=" + mv + " 不在已审计 {0,14}"; return false; }
            }
            else
            {
                if (cap != 0 || mv != 0) { why = "logic[" + index + "] ca100 createAtPos/moveToPos 非零（未审计休眠形）"; return false; }
            }
            int fm = lg.furtherMultiplier;
            row = new StructuredChoiceDynRow
            {
                AbilityIndex = 0, LogicIndex = index, Ca = ca, PlayersAffected = 0, FurtherMultiplier = fm,
                IsForEnemy = isForEnemy, CreateAtPos = cap, MoveToPos = mv, PlannedRounds = fm > 0 ? fm : 1,
            };
            return true;
        }

        static bool TryBuildDypPlanFromTruth(CardAbilitiesTruth.CardDto tc, out StructuredChoiceDynPlan plan, out string why)
        {
            plan = null; why = null;
            if (tc == null || string.IsNullOrEmpty(tc.id) || string.IsNullOrEmpty(tc.name)) { why = "truth 缺卡/缺 id/缺 name"; return false; }
            if (tc.hasActiveAbility != 0 || tc.hasAlternativeAbility != 0 || tc.targeted != 0) { why = "truth 卡带 active/alternative/targeted"; return false; }
            if (tc.cardType != ChoiceDynCardTypeTactic) { why = "truth cardType=" + tc.cardType + "≠20 战术"; return false; }
            if (!DypActiveAbilityNeutral(tc.activeAbility) || !DypActiveAbilityNeutral(tc.alternativeAbility)) { why = "truth activeAbility/alternativeAbility 带载荷（虽旗标 0）"; return false; }
            if (tc.abilities == null || tc.abilities.Length != 1) { why = "truth abilities 数≠1（多 ability 整卡不属本案）"; return false; }
            var ab = tc.abilities[0];
            if (ab == null) { why = "truth ability[0] 空"; return false; }
            if (ab.trigger != 0) { why = "truth trigger=" + ab.trigger + "≠0（非战术正文/关键词/主动不属本案）"; return false; }
            if (ab.triggerValue != 0 || ab.priority != 0 || ab.abilityContext != 0 || ab.randomAbilityChoice != 0) { why = "truth ability 头字段非默认（triggerValue/priority/abilityContext/randomAbilityChoice）"; return false; }
            if (!Chd2aCriteriaAbsent(ab.actingCardCriteria) || !Chd2aCriteriaAbsent(ab.targetCriteria) || !Chd2aCriteriaAbsent(ab.boardCriteria) || !Chd2aCriteriaAbsent(ab.multiCountCriteria))
            { why = "truth ability 级 criteria 非中性（带闸/触发条件不属本案）"; return false; }
            if (ab.logic == null || ab.logic.Length == 0) { why = "truth ability.logic 空"; return false; }
            var rows = new StructuredChoiceDynRow[ab.logic.Length];
            for (int i = 0; i < ab.logic.Length; i++)
            {
                StructuredChoiceDynRow r; string rw;
                if (!DypTryRowFromTruth(ab.logic[i], i, out r, out rw)) { why = rw; return false; }
                rows[i] = r;
            }
            plan = new StructuredChoiceDynPlan { CardId = tc.id, Name = tc.name, CardType = ChoiceDynCardTypeTactic, Trigger = 0, Rows = rows };
            return true;
        }

        // ── 运行期投影闸（truth 通过后逐项核对；不符 ⇒ kit.Drift）──

        static bool DypRuntimeSummonExact(CardDef.AbilitySummonSpec s, int ab, int lg, StructuredChoiceDynRow r)
        {
            if (s == null || s.Ab != ab || s.Lg != lg) return false;
            if (s.IsForEnemy != r.IsForEnemy || s.CreateAtPos != r.CreateAtPos || s.MoveToPos != r.MoveToPos) return false;
            if (s.SummonAllTargets != 0 || s.ChooseCardInPlay != 0 || s.KeepEffects != 0 || s.ShouldRemoveFromCemetery != 0) return false;
            return s.UnitsToSummon == null || s.UnitsToSummon.Length == 0;
        }

        static bool DypRuntimeMatches(CardDef card, CardAbilitiesTruth.CardDto tc, StructuredChoiceDynPlan draft, out string why)
        {
            why = null;
            if (!string.Equals(card.Id, tc.id, StringComparison.Ordinal)) { why = "运行期 Id 与 truth.id 不一致"; return false; }
            if (!string.Equals(card.Name, tc.name, StringComparison.Ordinal)) { why = "运行期 Name 与 truth 不一致"; return false; }
            if (card.CardType != ChoiceDynCardTypeTactic) { why = "运行期 CardType=" + card.CardType + "≠20"; return false; }
            if (card.IsUnit) { why = "运行期 IsUnit=true（truth 为战术）"; return false; }
            if (card.SpellType != 0) { why = "运行期 SpellType=" + card.SpellType + "≠0"; return false; }
            if (card.HasActiveAbility != 0 || card.HasAlternativeAbility != 0) { why = "运行期 HasActiveAbility/HasAlternativeAbility≠0（truth 无主动/替代）"; return false; }
            int n = draft.Rows.Length;
            var idx = card.TriggerAbilityIndices;
            if (idx == null) { why = "运行期 triggerAbilityIndices 列未知"; return false; }
            if (idx.Length != n) { why = "运行期 triggerAbilityIndices 行数=" + idx.Length + "≠" + n; return false; }
            for (int i = 0; i < n; i++)
            {
                var got = idx[i]; var r = draft.Rows[i];
                if (got == null || got.Ab != r.AbilityIndex || got.Lg != r.LogicIndex || got.Trigger != 0 || got.TriggerValue != 0 || got.Ca != r.Ca || got.Pa != r.PlayersAffected)
                { why = "运行期 triggerAbilityIndices[" + i + "] 与 truth 行不符（Ab/Lg/Trigger/TriggerValue/Ca/Pa）"; return false; }
            }
            if (!card.HasAbilitySummon || card.AbilitySummons == null) { why = "运行期 abilitySummon 列未知"; return false; }
            if (card.AbilitySummons.Length != n) { why = "运行期 abilitySummon 行数=" + card.AbilitySummons.Length + "≠" + n; return false; }
            for (int i = 0; i < n; i++)
            {
                var r = draft.Rows[i];
                var sum = card.AbilitySummonAt(r.AbilityIndex, r.LogicIndex);
                if (!DypRuntimeSummonExact(sum, r.AbilityIndex, r.LogicIndex, r)) { why = "运行期 abilitySummon(" + r.AbilityIndex + "," + r.LogicIndex + ") 与 truth 不一致（isForEnemy/createAtPos/moveToPos/旗标/unitsToSummon 须为动态空表）"; return false; }
            }
            if (!card.AbilityTargetCriteriaVersioned) { why = "运行期 abilityTargetCriteria 列未知"; return false; }
            // 轮数投影：原版 local_178 的另一半 = furtherMultiplier(+0x38)。运行期在 abilityTargets/abilityMultipliers 并表后的 AbilityTargets[].FurtherMultiplier；
            // 这一列未落（旧表）/ 长度错位 / 任一格与 truth 不等 ⇒ 运行期漂移（否则 truth fm 被改成别的合法正整数会静默改轮数/RNG 次数）。
            if (!card.AbilityMultipliersVersioned) { why = "运行期 abilityMultipliers 列未知（旧表无 fm）"; return false; }
            var ats = card.AbilityTargets;
            if (ats == null || ats.Count != 1 || ats[0] == null) { why = "运行期 abilityTargets 行数=" + (ats == null ? -1 : ats.Count) + "≠1"; return false; }
            var at = ats[0];
            if (at.Trigger != 0) { why = "运行期 abilityTargets[0].Trigger=" + at.Trigger + "≠0"; return false; }
            if (at.FurtherMultiplier == null) { why = "运行期 abilityTargets[0].FurtherMultiplier 未知（null）"; return false; }
            if (at.FurtherMultiplier.Length != n) { why = "运行期 abilityMultipliers.fm 长度=" + at.FurtherMultiplier.Length + "≠" + n; return false; }
            if (at.TargetsAffected == null || at.TargetsAffected.Length != n) { why = "运行期 abilityTargets.ta 长度≠" + n; return false; }
            var truthRows = tc.abilities[0].logic;
            for (int i = 0; i < n; i++)
            {
                var r = draft.Rows[i];
                var crit = card.AbilityTargetCriteriaAt(r.AbilityIndex, r.LogicIndex);
                if (crit == null) { why = "运行期 abilityTargetCriteria(" + r.AbilityIndex + "," + r.LogicIndex + ") 缺行"; return false; }
                if (crit.SelectFromChooseResolution != 0) { why = "运行期 targetCriteria.selectFromChooseResolution=" + crit.SelectFromChooseResolution + "≠0（B115 会先走支⑤）"; return false; }
                if (!Chd2aRuntimeCriteriaMatches(crit, truthRows[r.LogicIndex] != null ? truthRows[r.LogicIndex].targetCriteria : null)) { why = "运行期 abilityTargetCriteria(" + r.AbilityIndex + "," + r.LogicIndex + ") 与 truth targetCriteria 投影不一致"; return false; }
                if (at.FurtherMultiplier[i] != r.FurtherMultiplier) { why = "运行期 abilityMultipliers.fm[" + i + "]=" + at.FurtherMultiplier[i] + "≠truth furtherMultiplier " + r.FurtherMultiplier; return false; }
                if (at.TargetsAffected[i] != 10) { why = "运行期 abilityTargets.ta[" + i + "]=" + at.TargetsAffected[i] + "≠truth targetsAffected 10"; return false; }
            }
            return true;
        }

        /// <summary>整卡闸：live truth 封闭形状 + 运行期投影。truth 不符静默 false；truth 通过而运行期漂移 ⇒ kit.Drift 一次并 false。只读，零状态零计数（Drift 除外）。</summary>
        internal static bool TryGetStructuredChoiceDynPlan(CardDef card, out StructuredChoiceDynPlan plan)
        {
            plan = null;
            if (card == null || string.IsNullOrEmpty(card.Id)) return false;
            var tc = CardAbilitiesTruth.Find(card.Id);
            if (tc == null) return false;
            StructuredChoiceDynPlan draft; string truthWhy;
            if (!TryBuildDypPlanFromTruth(tc, out draft, out truthWhy)) return false;
            string runtimeWhy;
            if (!DypRuntimeMatches(card, tc, draft, out runtimeWhy)) { _choiceDynKit.Drift(draft.CardId + "：" + runtimeWhy); return false; }
            plan = draft;
            return true;
        }

        internal static bool StructuredChoiceDynOwnsCard(CardDef card)
        {
            StructuredChoiceDynPlan p;
            return TryGetStructuredChoiceDynPlan(card, out p);
        }

        public static bool StructuredChoiceDynOwnsCardForTest(CardDef card) { return StructuredChoiceDynOwnsCard(card); }

        /// <summary>只读诊断：为什么拒认（"owned" / "truth: …" / "runtime: …" / "truth missing"）。仅供断言/排查。</summary>
        public static string StructuredChoiceDynWhyForTest(CardDef card)
        {
            if (card == null || string.IsNullOrEmpty(card.Id)) return "null card";
            var tc = CardAbilitiesTruth.Find(card.Id);
            if (tc == null) return "truth missing";
            StructuredChoiceDynPlan draft; string why;
            if (!TryBuildDypPlanFromTruth(tc, out draft, out why)) return "truth: " + why;
            string rwhy;
            if (!DypRuntimeMatches(card, tc, draft, out rwhy)) return "runtime: " + rwhy;
            return "owned";
        }

        /// <summary>只读诊断（全 truth 枚举用）：某 id 的 truth 是否通过本 owner 的封闭形状闸（不看运行期 CardDef、不计入任何计数）。
        /// 说明：truth 通过 ≠ 自然认领；自然认领还要求 CardDef.RawCardPool 里有同 id 的完整运行期投影卡。</summary>
        public static bool StructuredChoiceDynTruthShapeForTest(string cardId)
        {
            if (string.IsNullOrEmpty(cardId)) return false;
            var tc = CardAbilitiesTruth.Find(cardId);
            if (tc == null) return false;
            StructuredChoiceDynPlan draft; string why;
            return TryBuildDypPlanFromTruth(tc, out draft, out why);
        }

        /// <summary>全池枚举（只读）：经 CardDef.RawCardPool 逐个过闸；按 CardId 排序返回快照。不触执行计数（运行期漂移会记 Drift）。</summary>
        public static StructuredChoiceDynSnapshot[] StructuredChoiceDynSnapshotsForTest()
        {
            var ids = new List<string>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            var pool = CardDef.RawCardPool;
            if (pool != null)
                for (int i = 0; i < pool.Count; i++)
                {
                    var c = pool[i]; if (c == null || string.IsNullOrEmpty(c.Id)) continue;
                    StructuredChoiceDynPlan p;
                    if (TryGetStructuredChoiceDynPlan(c, out p) && seen.Add(p.CardId)) ids.Add(p.CardId);
                }
            ids.Sort(StringComparer.Ordinal);
            var arr = new StructuredChoiceDynSnapshot[ids.Count];
            for (int k = 0; k < ids.Count; k++)
            {
                var tc = CardAbilitiesTruth.Find(ids[k]); StructuredChoiceDynPlan p;
                if (tc == null || !TryBuildDypPlanFromTruth(tc, out p, out _)) continue;
                int n = p.Rows.Length;
                var s = new StructuredChoiceDynSnapshot
                {
                    CardId = p.CardId, Name = p.Name, CardType = p.CardType, Trigger = p.Trigger, TriggerValue = 0, Rows = n,
                    Ca = new int[n], PlayersAffected = new int[n], FurtherMultiplier = new int[n], IsForEnemy = new int[n], CreateAtPos = new int[n], MoveToPos = new int[n], PlannedRounds = new int[n],
                    TargetsAffected = new int[n], ChosenArmy = new int[n], ArmyFilter = new int[n], KeywordFilter = new int[n], TraitsFilter = new int[n], ManaCostFilter = new int[n], ManaCostFilterOption = new int[n],
                };
                for (int r = 0; r < n; r++)
                {
                    var row = p.Rows[r]; var t = tc.abilities[0].logic[r].targetCriteria;
                    s.Ca[r] = row.Ca; s.PlayersAffected[r] = row.PlayersAffected; s.FurtherMultiplier[r] = row.FurtherMultiplier; s.IsForEnemy[r] = row.IsForEnemy;
                    s.CreateAtPos[r] = row.CreateAtPos; s.MoveToPos[r] = row.MoveToPos; s.PlannedRounds[r] = row.PlannedRounds;
                    s.TargetsAffected[r] = t != null ? t.targetsAffected : 0; s.ChosenArmy[r] = t != null ? t.chosenArmy : 0; s.ArmyFilter[r] = t != null ? t.armyFilter : 0;
                    s.KeywordFilter[r] = t != null ? t.keywordFilter : 0; s.TraitsFilter[r] = t != null ? t.traitsFilter : 0;
                    s.ManaCostFilter[r] = t != null ? t.manaCostFilter : 0; s.ManaCostFilterOption[r] = t != null ? t.manaCostFilterOption : 0;
                }
                arr[k] = s;
            }
            return arr;
        }

        // ── 执行体（唯一生产入口：AtomEngine.TryExecuteStructuredAtomTactic 末端；旧 owner 全部未认领之后）──

        /// <summary>普通战术正文 trigger0 · ca70/ca100 动态池纯随机整卡执行。false = 不归本 owner（零状态零计数零 RNG；truth 通过但运行期漂移只记 Drift）。</summary>
        internal static bool TryExecuteStructuredChoiceDynamicPoolTactic(BattleContext ctx, int owner, CardDef card, UnitState chosen, out int fired)
        {
            fired = 0;
            if (ctx == null || card == null || owner < 0 || owner > 1 || ctx.Players == null || ctx.Players.Length <= owner || ctx.Players[owner] == null) return false;
            StructuredChoiceDynPlan plan;
            if (!TryGetStructuredChoiceDynPlan(card, out plan)) return false;
            if (plan.Trigger != 0 || plan.CardType != ChoiceDynCardTypeTactic) return false;
            // B115 行执行器要求非空 carrier 形参（ca100 支④不读它；ca70 `createAtPos=0` 把它当 self 锚点 → 督军是 Hero，NextSlotToCard 直接回默认落点，
            // 与原版「战术卡不在 minion area ⇒ 默认落点」同结果）。同 D2a/GSC45 先例借本座督军作非空句柄；极早无督军夹具 ⇒ 不认领、零计数、原样回落旧链。
            var carrier = ctx.Players[owner].Warlord;
            if (carrier == null) return false;
            return ExecuteStructuredChoiceDyn(ctx, owner, carrier, card, plan, chosen, out fired);
        }

        /// <summary>整卡执行：按 truth 行序逐行调既有 B115 行执行器（不复制取牌/落场/进手逻辑）。</summary>
        static bool ExecuteStructuredChoiceDyn(BattleContext ctx, int owner, UnitState carrier, CardDef card, StructuredChoiceDynPlan plan, UnitState chosen, out int fired)
        {
            fired = 0;
            _choiceDynKit.Inc("executions");
            string by = "B534·动态池·" + plan.CardId;
            int summonedTotal = 0, landedTotal = 0, spillTotal = 0, plannedTotal = 0;
            var prevActing = ctx.ActingUnit;
            var prevSource = ctx.PushCreationSource(card);
            // 战术正文：原版 abilityData.thisCard = 刚打出的战术牌本身（ActingUnit 空，靠 CreationSource 盖 createdBy）。作用域结束原样还原。
            ctx.ActingUnit = null;
            try
            {
                for (int i = 0; i < plan.Rows.Length; i++)
                {
                    var r = plan.Rows[i];
                    _choiceDynKit.Inc("rows");
                    plannedTotal += r.PlannedRounds;
                    var rowSpec = new CardDef.TriggerAbilityIndexSpec
                    {
                        Ab = r.AbilityIndex, Lg = r.LogicIndex, Trigger = 0, TriggerValue = 0, Ca = r.Ca,
                        Pa = r.PlayersAffected, Fm = r.FurtherMultiplier, Mult = 0, Ta = -1,
                    };
                    if (r.Ca == ChoiceDynCaSummonUnit)
                    {
                        // 委派 B115：GetCardsToSummon 支④（ScanCollectionForSummon → ctx.GetRandomInt(0,N)）→ NewInstance → DeployFree（落场/新实例/归属/summon 广播全由既有原语）。
                        int summoned = RunSummonUnitRowOfEnchantment(ctx, owner, carrier, card, rowSpec, chosen, chosen, by + "·row" + i);
                        summonedTotal += summoned;
                        _choiceDynKit.Inc("summoned", summoned);
                        if (summoned < r.PlannedRounds)
                            ctx.Log($"{by}·row{i}：ca70 计划 {r.PlannedRounds} 轮、实落地 {summoned} 个（B115：轮数固定照掷；棋盘满后余下轮次只取牌掷骰、不再落场；或候选池为空）");
                    }
                    else
                    {
                        int side = r.IsForEnemy != 0 ? 1 - owner : owner;      // 原版 ca100 isForEnemy=0 ⇒ 自己手；1 ⇒ 对手手（EC52/GSC45/D2a 同口径）
                        var receiver = ctx.Players[side];
                        int handBefore = receiver != null && receiver.Hand != null ? receiver.Hand.Count : 0;
                        int discardBefore = receiver != null && receiver.Discard != null ? receiver.Discard.Count : 0;
                        // 委派 B115：GetCardsToSummon 支④ → NewInstance → AddCardToHandWithinLimit（满手进收牌方弃牌堆）。
                        int createdByPrimitive = RunCreateCardInHandRowOfEnchantment(ctx, owner, carrier, card, rowSpec, chosen, chosen, by + "·row" + i);
                        int landedHere = 0, spillHere = 0;
                        if (receiver != null && receiver.Hand != null)
                        {
                            for (int h = handBefore; h < receiver.Hand.Count; h++)
                            {
                                var m = receiver.Hand[h];
                                if (m == null || m.Card == null) continue;
                                landedHere++;
                                DypAfterCreatedInstance(ctx, owner, side, m, true, by);
                            }
                        }
                        if (receiver != null && receiver.Discard != null)
                        {
                            for (int d = discardBefore; d < receiver.Discard.Count; d++)
                            {
                                var m = receiver.Discard[d];
                                if (m == null || m.Card == null) continue;
                                spillHere++;
                                DypAfterCreatedInstance(ctx, owner, side, m, false, by);
                            }
                        }
                        landedTotal += landedHere; spillTotal += spillHere;
                        if (createdByPrimitive != landedHere)
                            ctx.Log($"{by}·row{i}：⚠️ B115 原语返 created={createdByPrimitive} 与实测新进手 {landedHere} 张不一致（如实按实测记账）");
                    }
                }
            }
            finally
            {
                ctx.ActingUnit = prevActing;
                ctx.CreationSource = prevSource;
            }
            fired = summonedTotal + landedTotal;
            ctx.Log($"{by}：整卡结构化 ca70/ca100 动态池纯随机 · {plan.Rows.Length} 行 · 计划取牌 {plannedTotal} 轮（每轮 B115 支④扫代理域 CardDef.RawCardPool → ctx.GetRandomInt(0,候选数) 取 1 张；N≤1 不耗游标）"
                  + $" · ca70 新单位落地 {summonedTotal} 个 · ca100 新实例进手 {landedTotal} 张"
                  + (spillTotal > 0 ? $"（另 {spillTotal} 张因手牌已满进收牌方弃牌堆）" : "")
                  + $" · 载体「{card.Name}」trigger 0 · 旧正文不跑");
            return true;
        }

        /// <summary>ca100 造牌入手后处理（既有唯一口；与 GSC45/D2a/LineA.CreateFixed 同口径，计数走本 owner 独立 kit）：
        /// raw.SpellType==230 ⇒ 破坏广播/计数/信号（无论是否满手，原版 state1 在进手前发）；
        /// 真进手 / 满手溢出**都**发 CardCreated 手牌+棋盘两跳（🆕 会话511 · d2bfix：原版 `_ResolveCreateHandCard…MoveNext.c:114-128` state3 `:117 BroadcastCardCreated` 无条件）。
        /// 计数语义不变：created = 真进手新实例数，overflow = 满手进弃牌堆新实例数（广播次数 ≠ created）。</summary>
        static void DypAfterCreatedInstance(BattleContext ctx, int owner, int side, CardInstance made, bool landedInHand, string by)
        {
            if (ctx == null || made == null || made.Card == null) return;
            if (made.Card.SpellType == ChoiceDynSpellTypeSabotage)
            {
                BroadcastCreatedCardWithWarlordPreCall(ctx, WhenEventKind.CreatesSabotage, owner, made.Card, by, side);
                ctx.Tally.AddSabotage(owner);
                ctx.Emit(EvtKind.SabotageCreated, owner, -1, made.Card.Name, targetPlayer: side, targetCardId: made.Card.Name);
            }
            if (landedInHand) _choiceDynKit.Inc("created");
            else _choiceDynKit.Inc("overflow");
            // 🆕 会话511 · d2bfix：原版 state3 `:117 BroadcastCardCreated(manager, card)` 在 AddCardNotDrawnToHand 协程结束后**无条件** —
            // 满手溢出实例已被 SendToCemetery 送进收牌方弃牌堆，两跳照发（不查 created 所在区）；计数已按 landed/overflow 记完，不因广播数改变。
            BroadcastCardCreatedHandHops(ctx, made);
            BroadcastCardCreatedBoardHop(ctx, made);
        }
    }
}
