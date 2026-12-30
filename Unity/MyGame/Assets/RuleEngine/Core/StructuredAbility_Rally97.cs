// StructuredAbility_Rally97.cs — 会话 482 · B482-B「GOF97 Gargantuan Squiggoth · abilities[1] trigger0 ThisCardPlayed(Rally) → ca130 stun ×2」结构化 owner（仅 1 卡 / 1 ability / 2 行）
//
// ── 范围（只认 abilities[1] 的两条 logic；同卡 ab0 空占位 / ab2 Mob 不归本 owner）────────────────────────────────
//   row_uid GOF97|normal|1|0 · Gargantuan Squiggoth / 巨大的跳跳恐龙 · Goff · unit(cardType0 Minion) · Epic · cost10 · melee10 / range7 / health13 / armour0 · targeted=1 · maxTargets=0
//   卡面 EN：Stomp. Rally: Stun an enemy and adjacent units. Mob: Deal 1 damage to all enemies
//   cardTraits: stomp(1240) + rally(10) + mob(920)（静态特性；rally 只是 ThisCardPlayed 的卡面写法，不另生 logic 行）
//   truth GOF97.abilities 恰 3 条：
//     abilities[0]：trigger=0 · priority=0 · logic 为空 —— 空占位（不进台账；本 owner 只纳入形状闸，不执行）
//     abilities[1]（本 owner 唯一执行对象）：trigger=0 ThisCardPlayed · 无 ability 级 criteria/logic 之外字段 · logic 两条，按序：
//       logic[0]（GOF97|normal|1|0）：chosenAbility=130 stun · targetCriteria = {targetsAffected=30 target}（其余全 0）· 无倍率/概率/载荷
//       logic[1]（GOF97|normal|1|1）：chosenAbility=130 stun · targetCriteria = {targetsAffected=110 adjacentToTargetIfMeetsCriteria · enemyUnits=1 includeHero=1 includeMinions=1 includeRemnants=1}（其余全 0）
//     abilities[2]：trigger=300 Mob → ca10 伤害 1 —— 由既有 owner `StructuredAbility_Mob97.cs`（会话480）接管；本文件只把它纳入整卡 canonical 形状闸，⛔ 不执行、不动其表/计数/白名单。
//
// ── 原版第一权威（本轮实读；G=d:/2/tools/decomp_full Ghidra 伪 C；I=d:/2/tools/cpp2il/out_il2csharp 可读 C# 仅作对照，两处均标）──────────────
//   【Rally 怎么走到 abilities[1]（trigger0 ThisCardPlayed）】
//     · 从手牌打出单位：`CardScript__ResolveCardPlayed.c`（可读 I `CardScript.cs:7970-7975`）→ `raw.OnCardPlayedWithTarget(BattleMgr, this(打出的单位), this, targetCard)`。
//       G `RawCardScript__OnCardPlayedWithTarget.c:20-43`：`param_3==param_4`（thisCard == cardPlayed）才进「本卡被打出」支；`param_1+0x268` 是 raw.targeted。
//       本卡 targeted=1：只有 `param_5`（targetCard=玩家点定的目标）非空才 `RawCardScript__TriggerAbilities(param_1, 0 /*ThisCardPlayed*/, param_2, param_3, param_4, param_5, …)`（`:43`）；
//       targeted 且 targetCard==null ⇒ `:26-31` LogWarning "OnCardPlayedWith null Target …" 后**不调 trigger0**（终点 LAB_18094a2e6 只走非自身/OtherCardPlayed 段）。非 targeted 的卡 targetCard 可为空仍进（本卡 targeted=1）。
//       ⇒ 没有「必须带 rally trait」的额外分支：trigger0 是所有被打出卡牌的通用能力入口，rally 只是该 ability 在卡面上的写法（引擎 `TriggerNameOfKeyword(rally)=ThisCardPlayed(0)`）。
//     · G `RawCardScript__TriggerAbilities.c:42-48`：thisCard 带 jam(130) 时跳过自身 cardAbilities；本卡正常打出不带 jam ⇒ 进 `:200-232` 自身 ability 循环：
//       `CardAbility__CanTriggerAbility(ability, trigger=0, bm, thisCard, cardPlayed, targetCard, …)`（`:207-208`）为真才 `RawCardScript__TriggerAbility(raw, ability, bm, thisCard, cardPlayed, targetCard, …)`（`:231-232`）。
//     · G `CardAbility__CanTriggerAbility.c:66-142`：先比 `ability.trigger == param_2`；trigger0 落 `:66` 的短路白名单（0/80/145/220/500）⇒ **不判 IsRightContext**；随后 acting/target/board 三道 criteria 对本卡 abilities[1] 全缺省 ⇒ 通过。
//       （GOF97 truth abilities[1] 无 actingCardCriteria/targetCriteria/boardCriteria/multiCountCriteria；abilities[0] 空占位 trigger0 也会过闸，但 logic 空 ⇒ TriggerAbility 内无行可跑，无效果。）
//     · G `RawCardScript__TriggerAbility.c:28-32`：`AbilityData.SetNewData(abilityData, thisCard=param_4, actingCard=param_5, targetCard=param_6, isPlayerTurn, priority, …)` ⇒ 本卡从手牌打出时 **thisCard=actingCard=GOF97 自己 · targetCard=玩家点定的那一张**。
//       `:75-104`：ability.randomAbilityChoice(+0x48)==0 ⇒ 不抽签，`for i in ability.logic: AbilityLogic.PlayAbility(logic[i], bm, abilityData, trigger, 0)` **按 abilityLogic 原序逐行**调用（本卡两行 ca130）。
//       ⇒ 两行共用同一个 targetCard（玩家点定）；第一行只入队 stun 动作、不改 targetCard / 不挪动棋盘，第二行仍以同一 targetCard 建相邻池。
//     · 引擎落点：`RuleCore.PlayCardCore` 正常出牌路径 `RuleCore.cs:4221` 在单位已入棋盘之后 `FireTriggerOnBoard(ctx, unit, KeywordTable.Rally, chosen)`（chosen=玩家点定目标）；
//       `autoPlayFromHand` 支 `RuleCore.cs:5063` `if (fromHand) FireTriggerOnBoard(ctx, unit, KeywordTable.Rally)` **不带 chosen**（=targetCard null）。
//       效果付费部署/效果召唤不走 Rally（同处注释：`_ResolveSummonUnit_d__510` shouldTriggerSummon=0；只有 fromHand 的自动打出 _d__511 传 1）。本 owner 只在既有 Rally 关键词派发链上接管，不改触发时机/广播。
//     · 引擎 `RuleCore.cs:4221` 同拍还有 `DispatchCardAbilityRows(trigger=0)`；它只派 ca 325/360/380/480（及战术路 320），ca130 属「正文 op 负责」B6 ⇒ 不会与本 owner 双执行（见 CardAbilityDispatch_B116.cs:70-91,123-164）。
//   【ca130 stun：做什么】
//     · G `AbilityLogic__PlayAbility.c:642-657`（case 0x82=130）：遍历本行 possibleTargets（GetTargets 结果，param_1+0x78 列表），逐目标
//       `BattleManager__AddStun(bm, target, priority=abilityData+0x44, checkIfCasterInPlay=logic+0x74, thisCard=abilityData+0x10, block=abilityData+0x48)`；不读数值/伤害/buff/probability，无 GetRandomInt。
//     · G `BattleManager__AddStun.c:32,91`：构造 `BattleAction(actionType 0x11, …)` 后 `AddAutoActionToQueue(bm, action, priority)` —— **只入队**；随后 ResolveAction case 0x11 才调 `CardScript.Stun(target, IsPlayerTurn(), …)`，返回真才 `BroadcastUnitStunned`（G ResolveAction.c:1837,1926）。
//     · G `CardScript__Stun.c:41-48,98,122-132`：① raw.IsUnit（Minion/Hero）；② cardState ∈ {2 inPlay,15 inPlayTransforming,3 inPlayAttacking,17 inPlayAminingAttack}；③ `HasCurrentTrait(param_1,0xfa=250 unstunnable)` ⇒ 不施加、仅警告+免疫表现、返回 0（`:137-149` 支）；④ `AddTraitSilently(100 stun)`（同 id 已在不叠层，仍继续）；⑤ 清 +0x55 stunnedAtStartOfTurn、清 canAct/canAttack 位、若正处 3/17 则 CancelAttack、DisplayStatusAnim(100)、RemoveActiveEffects(4,100)，返回 1（**已晕再施加仍返回真**）。
//     · 时限（G `CardScript__OnTurnStart.c:119-122` / `CardScript__OnTurnEnd.c:124-129`）：单位**自己一方回合开始**时仍带 stun(100) ⇒ +0x55=1；该回合末若 +0x55 且仍带 stun ⇒ RemoveTrait(100)+RemoveActiveEffect(100)+清 +0x55。⇒ 眩晕废掉受害者自己的下一个回合，到该回合末摘除；不是永久、不叠层。
//     · 引擎唯一原语 = 同文件族 `StructuredAbility_Control.cs` 的 `CtlStunOne`（B477 Editor 绿）：逐条照 Stun.c —— IsUnit 卡种 + `IsUnitInPlay`(cardState 2/15/3/17) + `StunBlockedByTraits`(unstunnable) ⇒ AddKeyword(stun)+EmitStatusApplied / 已晕 reapply + 清 `StunnedAtStartOfTurn` + `BroadcastKeywordEvent(GetsStun)`；生命周期由既有 `RuleCore.BeginTurnCore:2187` 置位、`EndTurn:2802-2807` 摘除（与 OnTurnStart/OnTurnEnd 对应）。本 owner **不复制、不改写**该原语。
//   【logic[0] 目标池 ta30 target】
//     · G `AbilityLogic__GetTargets.c:192-206`（锚点 A079）：iVar6==0x1e(30) 或 0xdc(220) ⇒ 只在 param_5(targetCard)!=null 时把它加入结果表，随后 `goto LAB_180818474` 直接返回（`bVar16=op_Inequality(param_5,0)` 真；**不走** :1084-1098 的逐候选 CheckIfMeetsCriteria）。⇒ 池=[玩家点定的那一张]，不筛侧/卡种/状态；空则空。
//     · 与原版一致：row0 对 chosen 的判定全部留给 `CtlStunOne`（非单位/不在场/不可晕由 CardScript.Stun 自己拒）。
//   【logic[1] 目标池 ta110 adjacentToTargetIfMeetsCriteria】
//     · G `AbilityLogic__GetTargets.c:1046-1060`（锚点 A078）：criteria.targetsAffected==0x6e(110) ⇒ `if (param_5(targetCard)!=null) pooled = BattleManager__GetAdjacentUnits(bm, param_5)`（`:1050-1053`）；param_5==null 时该池保持空（不回落 thisCard/actingCard）。
//       随后与常规档同一尾段 `:1084-1098`（锚点 A030）：从池尾向前逐候选 `FilterMethods__CheckIfMeetsCriteria(thisCard=param_3, candidate, targetCard=param_5, criteria, 0)`，不合格者从表中移除 ⇒ 输出序 = 相邻表原序去掉不合格者（不重排、无随机）。
//       `maxTargets`(+0x40)=0 / `targetSelectMethod`=0 / `selectFromChooseResolution`=0 / filterSpecificCards 空 ⇒ `:1164-1273` 的裁剪与随机不执行 ⇒ **本条两行全程 RNG 0 次**。
//     · 相邻表 G `BattleManager__GetAdjacentUnits.c:5-22` + I `BattleManager.cs:20554-20558`：按被查询卡自己的 isPlayer 取该方的 MinionManager，再 `MinionManager.GetAdjacentUnits(referenceCard)`。
//       I `MinionManager.cs:1283-1331`（真实方法体；G `MinionManager__GetAdjacentUnits.c:29-115` 伪 C 同构，混淆变量名但分支/调用一致）：
//         · referenceCard == 该方督军（GetHero(isPlayer)）：先 leftMinions[0]（贴督军格，非空才加）再 rightMinions[0]（非空才加）—— 两翼最内格，顺序 left→right；**不含督军自己、不含更外格**。
//         · referenceCard 是随从：在该翼 List 里找到下标 i ⇒ 先 `list[i+1]`（外侧邻格，若存在），再 `(i>0 ? list[i-1] : GetHero(isPlayer))`（内侧邻格；i==0 时是己方督军本身）。只扫它所在的那一翼（两翼各扫一遍找相等引用）；**不含自己**。
//         · 两条 List 只看成员，不在此处滤死活/残骸/将死（过滤交给其后 CheckIfMeetsCriteria 与本 row 的 ca130 Stun 自身闸）。
//         ⇒ 引擎唯一等价枚举 = 既有 `MobEvent300Rules.AdjacentUnits(ctx, card)`（StructuredMobEvent300.cs:231-278，B479 Editor 绿；督军→左[0]、右[0]；随从→外侧 i+1、内侧 i-1 或督军；残骸占格照算）。本 owner 直接调用它，**以 targetCard 为入参**（不是 carrier）——A078 的锚点即 targetCard。
//     · 36 格筛选：本行 truth = enemyUnits=1 · includeHero=1 · includeMinions=1 · includeRemnants=1，其余 0/空。引擎唯一求值器 `TargetCriteriaEval.Matches`（CheckIfMeetsCriteria 全量复刻；本 owner 用 `EnvActingCriteriaFromTruth(truth criteria)` 映射后调用，不另写筛选）：
//         · ② 阵营：候选与 thisCard(GOF97/owner 座位) 同侧看 friendlyUnits(=0) ⇒ 淘汰；异侧看 enemyUnits(=1) ⇒ 保留。被点定目标是敌方时其相邻者全在敌侧 ⇒ 全过；若调用方塞了友方目标（非 UI 合法路径）⇒ row1 相邻池全被阵营闸淘汰，row0 仍照 ta30 不筛（原版字面行为）。
//         · ⑤ includeRemnants=1 ⇒ 残骸不被剔；⑥ includeHero=1 收督军、includeMinions=1 收部队（含残骸的卡种仍是单位）；其余筛选项全 0/缺省不参与。cond 缺省 ⇒ 无条件。
//       ⇒ row1 实际命中集合 = 「被点定目标的真正邻居」中敌方督军（仅当目标为贴督军随从 idx0，或目标是敌方督军时的两翼最内格——后者是邻接表里的随从而非督军）+ 敌方部队（含残骸）。不含目标自己、不含隔一格/另一翼/施放方任何单位。
//   【先后与归属】
//     · TriggerAbility 顺序调 PlayAbility(logic0) 再 PlayAbility(logic1)。原版两行各自把若干 AddStun(action 0x11, 优先级=ability.priority=0) 入队；同一优先级队列按入队序（row0 的点定目标先，其后 row1 相邻表序）被 ResolveAction 依次施加。
//     · stun 不改变棋盘归属/位置/血量/属性，也不杀单位（更不触发 Mob/Stomp/死亡广播）；故「逐目标入队再依次晕」与本 owner「row0 同步 CtlStunOne → row1 同步 CtlStunOne（相邻表序）」的终态与每次 Stun 的返回值一一对应；仅动作队列中间拍未逐拍建模（同 Control/Mob97 既有口径，Editor 不宣称动作级逐拍对拍）。
//     · 两次 Stun 的 `thisCard` 参数均=GOF97（abilityData.thisCard）；CardScript.Stun 不读来源，无击杀/伤害归属。
//
// ── 为什么另立本 owner（不改 StructuredAbility_Control.cs / Mob97）──────────────────────────────
//   · B05 既有 `StructuredAbility_Control.cs` 只收「整卡单 ability 单 logic」的 ta30 rally stun（ASH15/DA35）；GOF97 truth 有 3 ability、ab1 两行 logic，塞进其 `_structuredControlRows` 形状闸永远不成立，且会动其 7 行计数/旧断言。⛔ 不改旧表/旧断言。
//   · Mob97 只认关键词 "mob"/ability[2]，其 Editor 断言明列 "Rally 两行完全未动"；本 owner 只认关键词 "rally"+ abilities[1]，整卡 canonical 快照与 Mob97 的整卡快照同源同值（ab1 两串与其 RallyLogic0/1Canon 逐字一致）。
//   · 两 owner 互斥：Mob97 只在 keyword=="mob" 认领；本 owner 只在 keyword=="rally" 且形状成立认领。同卡任一真值/运行期投影漂移时各自整条返回 false 回落旧路，不半执行。
//
// ── 接线（热改仅两处，均最小插入；本环境未跑 Unity，由主对话合并实跑裁决）────────────────────────────
//   · `RuleCore.FireTriggerAt` 两处 OR 谓词（`return false` 早闸 与 `structuredPilotOwned`）各尾追 `|| StructuredRally97OwnsKeyword(u.Card, keyword)`：
//       为真 ⇒ structuredPilotOwned=true ⇒ 泵点 `FireTriggerDeferred` 只走 `ExecuteStructuredPilotKeyword`，旧 `ResolveOps`/`ResolveEffect` 不跑（⛔ 同通道不双跑）；
//       为假（非本卡 / 非 rally / truth 或运行期形状漂移）⇒ 原样回落旧路。
//   · `StructuredAbilityPilot.ExecuteStructuredPilotKeyword` 最前（carrier null 检查之后、Codex145 之前）加 3 行问 `TryExecuteStructuredRally97Keyword(ctx, carrier, keyword, chosen, out rally97Fired)`；命中即 return fired，不再落其它 owner / 旧正文。
//   · 本 owner 在 `ExecuteStructuredPilotTrigger`（数值触发口）不插行：GOF97 Rally 的自然入口是关键词 "rally"（`FireTriggerOnBoard`），同 Control 的 rally 行；不声明 trigger0 的数值入口，避免任何潜在第二条派发。
//
// ── 选择：chosen==null（无点定目标）时本 owner 仍认领并 0 效果 ─────────────────────────────────────
//   · 原版 targeted 卡 targetCard==null 时 OnCardPlayedWithTarget 不发 trigger0（见上），ta30/ta110 在 targetCard==null 时也都产出空池。
//   · 引擎 `autoPlayFromHand` 的 fromHand 支不传 chosen（RuleCore.cs:5063），若交回旧正文近似可能替它「自动挑一个敌人晕」——与原版 targeted 无目标不触发不符。
//   · 故 shape+keyword 成立即认领：row0/row1 目标池皆空 ⇒ 不施加任何 stun、不掷随机；计数 Executions+1、NullTargetExecutions+1。旧正文不再跑。同理 chosen 为非法/离场对象：row0 由 CtlStunOne 的 IsUnitInPlay 拒，row1 AdjacentUnits 查不到席位/棋盘项 ⇒ 空池。
using System;
using System.Collections.Generic;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        internal const int Rally97TriggerNumber = 0;
        internal const int Rally97CaStun = 130;
        internal const int Rally97RallyAbilityIndex = 1;
        internal const string Rally97Location = "GOF97|normal|1|0 + GOF97|normal|1|1";

        /// <summary>GOF97 abilities[1] Rally 两行的审计快照（值机读自 cards_truth.json / cards_engine.json；⛔ 不按名字/前缀通配，只此一卡一 ability）。</summary>
        sealed class StructuredRally97Row
        {
            public string CardId, Name;
            public int Cost, CardType;
            public int RallyAbilityIndex, TriggerNumber, Ca, LogicCount;
            public string RallyLogic0Canon, RallyLogic1Canon;
            public int R0TargetsAffected;
            public int R1TargetsAffected, R1EnemyUnits, R1IncludeHero, R1IncludeMinions, R1IncludeRemnants;
            public string MobAbilityCanon, MobLogicCanon;
        }

        sealed class StructuredRally97Plan
        {
            public StructuredRally97Row Row;
            public CardAbilitiesTruth.CardDto Truth;
            public CardAbilitiesTruth.AbilityDto Ability;
            public CardAbilitiesTruth.LogicDto Logic0, Logic1;
            public string CardId;
        }

        /// <summary>Edit-only readout for DATA assertions (never participates in gameplay decisions).</summary>
        public sealed class Rally97Snapshot
        {
            public string CardId, Name, RallyLogic0Canon, RallyLogic1Canon, MobAbilityCanon, MobLogicCanon;
            public int Cost, CardType, RallyAbilityIndex, TriggerNumber, Ca, LogicCount;
            public int R0TargetsAffected, R1TargetsAffected, R1EnemyUnits, R1IncludeHero, R1IncludeMinions, R1IncludeRemnants;
        }

        // 真值快照：cards_truth.json（md5 2e1f9bb681231077120474fcf98f5ab7）；canon 串逐字抄自 wf_rulecard.py v0.4.0 show GOF97（GtCanonAbility/GtCanonLogic 同算法）。
        static readonly StructuredRally97Row[] _structuredRally97Rows =
        {
            new StructuredRally97Row
            {
                CardId = "GOF97", Name = "Gargantuan Squiggoth", Cost = 10, CardType = 0,
                RallyAbilityIndex = 1, TriggerNumber = 0, Ca = 130, LogicCount = 2,
                RallyLogic0Canon = "chosenAbility=130;targetCriteria=targetsAffected=30",
                RallyLogic1Canon = "chosenAbility=130;targetCriteria=enemyUnits=1;includeHero=1;includeMinions=1;includeRemnants=1;targetsAffected=110",
                R0TargetsAffected = 30,
                R1TargetsAffected = 110, R1EnemyUnits = 1, R1IncludeHero = 1, R1IncludeMinions = 1, R1IncludeRemnants = 1,
                MobAbilityCanon = "trigger=300",
                MobLogicCanon = "chosenAbility=10;damage=maxDamage=1;minDamage=1;targetCriteria=enemyUnits=1;includeHero=1;includeMinions=1;includeRemnants=1;targetsAffected=10",
            },
        };

        internal static int _b482Rally97Executions;
        internal static int _b482Rally97NullTargetExecutions;
        internal static int _b482Rally97Row0Applied;
        internal static int _b482Rally97Row1Pooled;
        internal static int _b482Rally97Row1Eligible;
        internal static int _b482Rally97Row1Applied;
        /// <summary>诊断读数（只增；Reset 仅供断言）：Executions=本 owner 认领（走到执行体）的次数；Null/Row0/Row1 见名。</summary>
        public static int StructuredRally97ExecutionsForTest { get { return _b482Rally97Executions; } }
        public static int StructuredRally97NullTargetExecutionsForTest { get { return _b482Rally97NullTargetExecutions; } }
        public static int StructuredRally97Row0AppliedForTest { get { return _b482Rally97Row0Applied; } }
        public static int StructuredRally97Row1PooledForTest { get { return _b482Rally97Row1Pooled; } }
        public static int StructuredRally97Row1EligibleForTest { get { return _b482Rally97Row1Eligible; } }
        public static int StructuredRally97Row1AppliedForTest { get { return _b482Rally97Row1Applied; } }

        public static void ResetStructuredRally97ForTest()
        {
            _b482Rally97Executions = 0;
            _b482Rally97NullTargetExecutions = 0;
            _b482Rally97Row0Applied = 0;
            _b482Rally97Row1Pooled = 0;
            _b482Rally97Row1Eligible = 0;
            _b482Rally97Row1Applied = 0;
            _b482Rally97DriftNoted.Clear();
        }

        public static int StructuredRally97CountForTest { get { return _structuredRally97Rows.Length; } }
        public static string[] StructuredRally97IdsForTest()
        {
            var ids = new string[_structuredRally97Rows.Length];
            for (int i = 0; i < ids.Length; i++) ids[i] = _structuredRally97Rows[i].CardId;
            return ids;
        }

        static StructuredRally97Row FindStructuredRally97Row(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < _structuredRally97Rows.Length; i++)
                if (string.Equals(_structuredRally97Rows[i].CardId, id, StringComparison.Ordinal)) return _structuredRally97Rows[i];
            return null;
        }

        static readonly HashSet<string> _b482Rally97DriftNoted = new HashSet<string>(StringComparer.Ordinal);
        static void NoteStructuredRally97Drift(string cardId, string why)
        {
            if (string.IsNullOrEmpty(cardId) || !_b482Rally97DriftNoted.Add(cardId + "|" + why)) return;
            UnityEngine.Debug.LogWarning("[B482-RALLY97] 白名单卡「" + cardId + "」的整卡/Rally ability 形状与审计快照不符（" + why + "）⇒ 本卡 Rally 两行整条回落旧路（⛔ 不半执行、不猜）。");
        }

        static bool Rally97KeywordMatches(string keyword)
        {
            if (string.IsNullOrEmpty(keyword) || !string.Equals(keyword, KeywordTable.Rally, StringComparison.OrdinalIgnoreCase)) return false;
            string req = TriggerNameOfKeyword(keyword), rowName;
            return req != null && CardDef.TryAbilityTriggerNameOfNumber(Rally97TriggerNumber, out rowName) && string.Equals(req, rowName, StringComparison.OrdinalIgnoreCase);
        }

        // ==========================================================================================
        //  truth DTO 形状闸（36 格 + 载荷；缺席对象在 Unity JsonUtility 下可能物化为全 0，全 0 视同缺席）
        // ==========================================================================================
        /// <summary>其余 36 格 + board-only 标量 + 嵌套 countCriteria 必须全 0/空。</summary>
        static bool Rally97TruthCriteriaOtherZero(CardAbilitiesTruth.CriteriaDto c)
        {
            if (c.friendlyUnits != 0 || c.includeSpells != 0 || c.includeWhispers != 0 || c.includeWeapons != 0 || c.includeHeroParts != 0) return false;
            if (c.includeSelf != 0 || c.excludeNotSelf != 0 || c.excludeSimilarCards != 0 || c.excludeTargetted != 0) return false;
            if (c.excludeFriendlyHero != 0 || c.excludeEnemyHero != 0) return false;
            if (c.chosenArmy != 0 || c.armyFilter != 0 || c.keywordFilter != 0 || c.excludeRace != 0) return false;
            if (c.traitsFilter != 0 || c.excludeTrait != 0) return false;
            if (c.conditionsFilter != 0 || c.excludeCondition != 0) return false;
            if (c.maxTargets != 0 || c.targetSelectMethod != 0) return false;
            if (c.attackFilter != 0 || c.attackFilterOption != 0 || c.currentHealthFilter != 0 || c.currentHealthFilterOption != 0) return false;
            if (c.manaCostFilter != 0 || c.manaCostFilterOption != 0 || c.rarityFilter != 0 || c.rarityFilterOption != 0) return false;
            if (c.spellType != 0 || c.selectFromChooseResolution != 0) return false;
            if (c.filterSpecificCards != null && c.filterSpecificCards.Length > 0) return false;
            if (c.excludeEnchantments != null && c.excludeEnchantments.Length > 0) return false;
            if (c.playerTurn != 0 || c.countOptions != 0 || c.triggerIf != 0 || c.referenceValue != 0) return false;
            // ⚠️ 坑16：JsonUtility 把缺席的嵌套 CountCriteriaDto 物化成非 null 全 0；复用唯一 TruthCriteriaAbsent，全 0 视缺席，真非零才拒。
            if (c.countCriteria != null && !TruthCriteriaAbsent(c.countCriteria.ToCriteriaDto())) return false;
            return true;
        }

        /// <summary>logic[0]：恰好 {targetsAffected=30}，其余全 0。</summary>
        static bool Rally97TruthCriteriaRow0(CardAbilitiesTruth.CriteriaDto c, StructuredRally97Row w)
        {
            if (c == null || w == null) return false;
            if (c.targetsAffected != w.R0TargetsAffected) return false;
            if (c.enemyUnits != 0 || c.includeHero != 0 || c.includeMinions != 0 || c.includeRemnants != 0) return false;
            return Rally97TruthCriteriaOtherZero(c);
        }

        /// <summary>logic[1]：恰好 {targetsAffected=110, enemyUnits=1, includeHero=1, includeMinions=1, includeRemnants=1}，其余全 0。</summary>
        static bool Rally97TruthCriteriaRow1(CardAbilitiesTruth.CriteriaDto c, StructuredRally97Row w)
        {
            if (c == null || w == null) return false;
            if (c.targetsAffected != w.R1TargetsAffected || c.enemyUnits != w.R1EnemyUnits) return false;
            if (c.includeHero != w.R1IncludeHero || c.includeMinions != w.R1IncludeMinions || c.includeRemnants != w.R1IncludeRemnants) return false;
            return Rally97TruthCriteriaOtherZero(c);
        }

        /// <summary>ca130 stun 行不消费的载荷列必须全中性（damage/heal/buff/handBuff/manaBuff/summon 缺席或全 0）。</summary>
        static bool Rally97LogicPayloadNeutral(CardAbilitiesTruth.LogicDto lg)
        {
            if (lg == null) return false;
            if (!PilotTruthDamageNeutral(lg.damage) || !PilotTruthHealNeutral(lg.heal) || !PilotTruthBuffNeutral(lg.buff)) return false;
            if (!PilotTruthHandBuffNeutral(lg.handBuff) || !PilotTruthManaNeutral(lg.manaBuff) || !PilotTruthSummonNeutral(lg.summon)) return false;
            return true;
        }

        // ==========================================================================================
        //  运行期投影（cards_engine abilityTargetCriteria / triggerAbilityIndices / abilityDamage）
        // ==========================================================================================
        static bool Rally97RuntimeCriteriaOtherZero(CardDef.CountSetSpec s)
        {
            if (s.FriendlyUnits != 0 || s.IncludeSpells != 0 || s.IncludeWhispers != 0 || s.IncludeWeapons != 0 || s.IncludeHeroParts != 0) return false;
            if (s.IncludeSelf != 0 || s.ExcludeNotSelf != 0 || s.ExcludeSimilarCards != 0 || s.ExcludeTargetted != 0) return false;
            if (s.ExcludeFriendlyHero != 0 || s.ExcludeEnemyHero != 0) return false;
            if (s.ChosenArmy != 0 || s.ArmyFilter != 0 || s.KeywordFilter != 0 || s.ExcludeRace != 0) return false;
            if (s.TraitsFilter != 0 || s.ExcludeTrait != 0) return false;
            if (s.MaxTargets != 0 || s.TargetSelectMethod != 0 || s.SelectFromChooseResolution != 0) return false;
            if (s.AttackFilter != 0 || s.AttackFilterOption != 0 || s.CurrentHealthFilter != 0 || s.CurrentHealthFilterOption != 0) return false;
            if (s.ManaCostFilter != 0 || s.ManaCostFilterOption != 0 || s.RarityFilter != 0 || s.RarityFilterOption != 0) return false;
            if (s.SpellType != 0) return false;
            if (s.FilterSpecificCardIds != null && s.FilterSpecificCardIds.Length > 0) return false;
            if (s.ExcludeEnchantmentIds != null && s.ExcludeEnchantmentIds.Length > 0) return false;
            return true;
        }

        static bool Rally97RuntimeCriteriaRow0(CardDef.CountSetSpec s, StructuredRally97Row w)
        {
            if (s == null || w == null) return false;
            if (s.TargetsAffected != w.R0TargetsAffected) return false;
            if (s.EnemyUnits != 0 || s.IncludeHero != 0 || s.IncludeMinions != 0 || s.IncludeRemnants != 0) return false;
            return Rally97RuntimeCriteriaOtherZero(s);
        }

        static bool Rally97RuntimeCriteriaRow1(CardDef.CountSetSpec s, StructuredRally97Row w)
        {
            if (s == null || w == null) return false;
            if (s.TargetsAffected != w.R1TargetsAffected || s.EnemyUnits != w.R1EnemyUnits) return false;
            if (s.IncludeHero != w.R1IncludeHero || s.IncludeMinions != w.R1IncludeMinions || s.IncludeRemnants != w.R1IncludeRemnants) return false;
            return Rally97RuntimeCriteriaOtherZero(s);
        }

        static bool Rally97RuntimeConditionNeutral(CardDef.ConditionSpec cond)
        {
            return cond == null || (cond.Condition == 0 && !cond.Exclude);
        }

        /// <summary>ca130 行不读 abilityDamage；运行期该列应是缺省全 0（若列存在）。</summary>
        static bool Rally97RuntimeDamageNeutral(CardDef.AbilityDamageSpec rd)
        {
            return rd == null || (rd.Min == 0 && rd.Max == 0 && rd.Type == 0 && rd.ValueOptions == 0);
        }

        /// <summary>
        /// 整卡严格形状闸：白名单 id + 运行期卡面字段 + live truth 三 ability canonical/逐格复核 + 运行期 trigger0 三行/两行 36 格/条件/伤害列中性。
        /// 任一不符 ⇒ false（Rally 两行整条回落旧路）。不看局面、不写状态、不触计数。
        /// </summary>
        static bool TryGetStructuredRally97Plan(CardDef card, out StructuredRally97Plan plan)
        {
            plan = null;
            if (card == null || string.IsNullOrEmpty(card.Id)) return false;
            var w = FindStructuredRally97Row(card.Id);
            if (w == null) return false;
            if (card.CardType != w.CardType || !card.IsUnit || card.Cost != w.Cost || !string.Equals(card.Name, w.Name, StringComparison.Ordinal))
            { NoteStructuredRally97Drift(card.Id, "运行期卡面字段漂移 cardType=" + card.CardType + " isUnit=" + card.IsUnit + " cost=" + card.Cost + " name=" + (card.Name ?? "null")); return false; }
            var tc = CardAbilitiesTruth.Find(w.CardId);
            if (tc == null || tc.abilities == null || tc.abilities.Length != 3)
            { NoteStructuredRally97Drift(card.Id, "truth 缺卡或 abilities 条数≠3"); return false; }
            if (tc.cardType != w.CardType)
            { NoteStructuredRally97Drift(card.Id, "truth cardType=" + tc.cardType + "（只收 unit=0）"); return false; }

            // abilities[0]：空占位（trigger0 / priority0 / 无 logic / 无 criteria）——不执行，只纳入整卡快照
            var ab0 = tc.abilities[0];
            if (ab0 == null || ab0.trigger != 0 || ab0.triggerValue != 0 || ab0.priority != 0 || ab0.abilityContext != 0 || ab0.randomAbilityChoice != 0
                || !TruthCriteriaAbsent(ab0.actingCardCriteria) || !TruthCriteriaAbsent(ab0.targetCriteria) || !TruthCriteriaAbsent(ab0.boardCriteria) || !TruthCriteriaAbsent(ab0.multiCountCriteria)
                || (ab0.logic != null && ab0.logic.Length != 0))
            { NoteStructuredRally97Drift(card.Id, "abilities[0] 不再是空占位（trigger0/priority0/logic空）"); return false; }

            // abilities[1]：本 owner 唯一执行对象（Rally · trigger0 · 两行 ca130）
            var rally = tc.abilities[1];
            if (rally == null) { NoteStructuredRally97Drift(card.Id, "abilities[1] 缺失"); return false; }
            if (rally.trigger != w.TriggerNumber || rally.triggerValue != 0 || rally.priority != 0 || rally.abilityContext != 0 || rally.randomAbilityChoice != 0)
            { NoteStructuredRally97Drift(card.Id, "abilities[1] 头字段漂移 trigger=" + rally.trigger + " tv=" + rally.triggerValue + " priority=" + rally.priority + " ctx=" + rally.abilityContext + " rac=" + rally.randomAbilityChoice); return false; }
            if (!TruthCriteriaAbsent(rally.actingCardCriteria) || !TruthCriteriaAbsent(rally.targetCriteria) || !TruthCriteriaAbsent(rally.boardCriteria) || !TruthCriteriaAbsent(rally.multiCountCriteria))
            { NoteStructuredRally97Drift(card.Id, "abilities[1] ability 级 criteria 非空（Rally 形状仅 trigger0 + 两条 logic）"); return false; }
            if (rally.logic == null || rally.logic.Length != w.LogicCount || rally.logic[0] == null || rally.logic[1] == null)
            { NoteStructuredRally97Drift(card.Id, "abilities[1] logic 行数≠2 或行为空"); return false; }
            var lg0 = rally.logic[0];
            var lg1 = rally.logic[1];
            string c0 = GtCanonLogic(lg0), c1 = GtCanonLogic(lg1);
            if (!string.Equals(c0, w.RallyLogic0Canon, StringComparison.Ordinal))
            { NoteStructuredRally97Drift(card.Id, "abilities[1].logic[0] canonical 漂移 live=[" + (c0 ?? "null") + "]"); return false; }
            if (!string.Equals(c1, w.RallyLogic1Canon, StringComparison.Ordinal))
            { NoteStructuredRally97Drift(card.Id, "abilities[1].logic[1] canonical 漂移 live=[" + (c1 ?? "null") + "]"); return false; }

            // 显式语义复核（不单靠 canon 实现）
            if (lg0.chosenAbility != w.Ca || lg1.chosenAbility != w.Ca)
            { NoteStructuredRally97Drift(card.Id, "abilities[1].logic[*].chosenAbility≠130（本 owner 只接 ca130 stun）"); return false; }
            if (lg0.playersAffected != 0 || lg0.furtherMultiplier != 0 || lg0.chanceOfHappening != 0 || lg0.checkIfCasterInPlay != 0)
            { NoteStructuredRally97Drift(card.Id, "logic[0] playersAffected/furtherMultiplier/chanceOfHappening/checkIfCasterInPlay 非 0"); return false; }
            if (lg1.playersAffected != 0 || lg1.furtherMultiplier != 0 || lg1.chanceOfHappening != 0 || lg1.checkIfCasterInPlay != 0)
            { NoteStructuredRally97Drift(card.Id, "logic[1] playersAffected/furtherMultiplier/chanceOfHappening/checkIfCasterInPlay 非 0"); return false; }
            if (!TruthCriteriaAbsent(lg0.multiplier) || !TruthCriteriaAbsent(lg1.multiplier))
            { NoteStructuredRally97Drift(card.Id, "logic[*].multiplier 非空（出现动态轮数，不归本形状）"); return false; }
            if (!Rally97TruthCriteriaRow0(lg0.targetCriteria, w))
            { NoteStructuredRally97Drift(card.Id, "logic[0].targetCriteria 不是恰好 {ta30}（其余必须全 0/空）"); return false; }
            if (!Rally97TruthCriteriaRow1(lg1.targetCriteria, w))
            { NoteStructuredRally97Drift(card.Id, "logic[1].targetCriteria 不是恰好 {ta110, enemyUnits=1, includeHero/Minions/Remnants=1}（其余全 0/空）"); return false; }
            if (!Rally97LogicPayloadNeutral(lg0) || !Rally97LogicPayloadNeutral(lg1))
            { NoteStructuredRally97Drift(card.Id, "Rally 某行夹带 damage/heal/buff/handBuff/manaBuff/summon（ca130 stun 纯控制形状被破坏）"); return false; }

            // abilities[2]：Mob（由 StructuredAbility_Mob97 执行）—— 只纳入整卡 canonical 快照；漂移 ⇒ 本 owner 也整条让位
            var mob = tc.abilities[2];
            if (mob == null || mob.trigger != 300 || mob.logic == null || mob.logic.Length != 1 || mob.logic[0] == null)
            { NoteStructuredRally97Drift(card.Id, "abilities[2] 不再是 trigger300 单行 Mob"); return false; }
            string mc = GtCanonLogic(mob.logic[0]);
            if (!string.Equals(GtCanonAbility(mob), w.MobAbilityCanon, StringComparison.Ordinal) || !string.Equals(mc, w.MobLogicCanon, StringComparison.Ordinal) || mob.logic[0].chosenAbility != 10)
            { NoteStructuredRally97Drift(card.Id, "abilities[2] Mob canonical 漂移 live=[" + (GtCanonAbility(mob) ?? "null") + " | " + (mc ?? "null") + "]"); return false; }

            // 运行期投影：triggerAbilityIndices 的 trigger0 恰 3 行 = ab0/lg-1 空占位（ca-1）+ ab1/lg0、ab1/lg1 两行 ca130
            var rows = card.TriggerAbilityRowsOf(w.TriggerNumber);
            if (rows == null || rows.Length != 3)
            { NoteStructuredRally97Drift(card.Id, "运行时 trigger0 行数≠3（rows=" + (rows == null ? "null" : rows.Length.ToString()) + "）"); return false; }
            CardDef.TriggerAbilityIndexSpec r0 = null, r1 = null, ph = null;
            for (int i = 0; i < rows.Length; i++)
            {
                var r = rows[i];
                if (r == null) continue;
                if (r.Ab == w.RallyAbilityIndex && r.Lg == 0) r0 = r;
                else if (r.Ab == w.RallyAbilityIndex && r.Lg == 1) r1 = r;
                else if (r.Ab == 0 && r.Lg == -1) ph = r;
            }
            if (r0 == null || r1 == null || ph == null)
            { NoteStructuredRally97Drift(card.Id, "运行时 trigger0 三行不是 {ab0/lg-1占位, ab1/lg0, ab1/lg1}"); return false; }
            if (r0.Ca != w.Ca || r0.Trigger != w.TriggerNumber || r0.TriggerValue != 0 || r1.Ca != w.Ca || r1.Trigger != w.TriggerNumber || r1.TriggerValue != 0 || ph.Ca != -1 || ph.Trigger != w.TriggerNumber)
            { NoteStructuredRally97Drift(card.Id, "运行时 trigger0 行字段漂移 r0(ca=" + r0.Ca + ",tv=" + r0.TriggerValue + ") r1(ca=" + r1.Ca + ",tv=" + r1.TriggerValue + ") ph(ca=" + ph.Ca + ")"); return false; }
            // ⚠️ 坑15：普通卡运行期行 Ta/Fm/Mult 恒 -1（MapTriggerAbilityIndices 不写）⇒ 语义一律取真值 DTO；运行期只核这 36 格投影。
            var set0 = card.AbilityTargetCriteriaAt(w.RallyAbilityIndex, 0);
            var set1 = card.AbilityTargetCriteriaAt(w.RallyAbilityIndex, 1);
            if (!Rally97RuntimeCriteriaRow0(set0, w)) { NoteStructuredRally97Drift(card.Id, "运行时 abilityTargetCriteria(1,0) 36 格与 truth {ta30} 不一致"); return false; }
            if (!Rally97RuntimeCriteriaRow1(set1, w)) { NoteStructuredRally97Drift(card.Id, "运行时 abilityTargetCriteria(1,1) 36 格与 truth {ta110,enemyUnits,hero,minions,remnants} 不一致"); return false; }
            if (!Rally97RuntimeConditionNeutral(card.AbilityTargetConditionAt(w.RallyAbilityIndex, 0)) || !Rally97RuntimeConditionNeutral(card.AbilityTargetConditionAt(w.RallyAbilityIndex, 1)))
            { NoteStructuredRally97Drift(card.Id, "运行时 abilityTargetCondition(1,0/1) 非空（conditionsFilter 漂移）"); return false; }
            if (!Rally97RuntimeDamageNeutral(card.AbilityDamageAt(w.RallyAbilityIndex, 0)) || !Rally97RuntimeDamageNeutral(card.AbilityDamageAt(w.RallyAbilityIndex, 1)))
            { NoteStructuredRally97Drift(card.Id, "运行时 abilityDamage(1,0/1) 非零（ca130 行不应带伤害列数据）"); return false; }

            plan = new StructuredRally97Plan { Row = w, Truth = tc, Ability = rally, Logic0 = lg0, Logic1 = lg1, CardId = card.Id };
            return true;
        }

        /// <summary>纯形状/白名单所有权：唯一白名单卡 + live truth 整卡/ab1 两行 canonical + 运行期触发0三行与两行 36 格一致 + 关键词映射到 ThisCardPlayed(0)。不读局面。</summary>
        internal static bool StructuredRally97OwnsKeyword(CardDef card, string keyword)
        {
            if (!Rally97KeywordMatches(keyword)) return false;
            StructuredRally97Plan p;
            return TryGetStructuredRally97Plan(card, out p);
        }

        // ==========================================================================================
        //  目标解算（唯一求值器 = 既有 AdjacentUnits + TargetCriteriaEval.Matches）
        // ==========================================================================================
        /// <summary>
        /// logic[1] ta110：候选池 = `MobEvent300Rules.AdjacentUnits(ctx, targetCard)`（原版 GetAdjacentUnits(bm,targetCard)，只取 targetCard 同侧 MinionManager，不含 targetCard 自己），
        /// 按原序逐候选 `TargetCriteriaEval.Matches`（CheckIfMeetsCriteria 全量复刻；owner=施放方座位，thisCard=carrier GOF97，targetCard=被点定目标）。maxTargets=0 不裁剪、无随机。
        /// 返回 null = 某候选判不了（gap）⇒ 调用方该行不结算（⛔ 不猜）；空表 = 无合格相邻者。
        /// </summary>
        static List<UnitState> Rally97ResolveAdjacentTargets(BattleContext ctx, int owner, UnitState carrier, UnitState targetCard, CardAbilitiesTruth.CriteriaDto tc, out int rawPooled, out string gap)
        {
            rawPooled = 0; gap = null;
            if (ctx == null || ctx.Players == null || ctx.Players.Length < 2 || carrier == null || targetCard == null || tc == null) { gap = "缺 ctx/carrier/targetCard/criteria"; return null; }
            if (owner < 0 || owner > 1) { gap = "owner 非法(" + owner + ")"; return null; }
            var set = EnvActingCriteriaFromTruth(tc);
            if (set == null) { gap = "criteria 映射不出 CountSetSpec"; return null; }
            int targetSeat = MobEvent300Rules.SeatOf(ctx, targetCard);
            var raw = MobEvent300Rules.AdjacentUnits(ctx, targetCard);
            if (raw == null) return new List<UnitState>(0);
            rawPooled = raw.Count;
            var kept = new List<UnitState>(raw.Count);
            for (int i = 0; i < raw.Count; i++)
            {
                var u = raw[i];
                if (u == null) continue;
                string g;
                bool? ok = TargetCriteriaEval.Matches(ctx, owner, set, u, null, carrier, targetCard, out g, sideOverride: targetSeat >= 0 ? (int?)targetSeat : null, actingCard: null);
                if (ok == null) { gap = string.IsNullOrEmpty(g) ? "TargetCriteriaEval.Matches 返回 null" : g; return null; }
                if (ok.Value) kept.Add(u);
            }
            return kept;
        }

        // ==========================================================================================
        //  执行体：row0 ta30 → row1 ta110（相邻表序），逐目标复用唯一 stun 原语 CtlStunOne（其内部照 CardScript.Stun）
        // ==========================================================================================
        static int RunStructuredRally97(BattleContext ctx, int owner, UnitState carrier, StructuredRally97Plan plan, UnitState chosen, string by)
        {
            if (ctx == null || plan == null || plan.Row == null || carrier == null) return 0;
            string source = plan.CardId;

            // ── logic[0]：ca130 stun · ta30 target = 玩家点定的那一张（null ⇒ 空；不筛侧/卡种/状态，闸全在 CtlStunOne）──
            int r0 = 0;
            if (chosen != null)
            {
                if (CtlStunOne(ctx, chosen, by + "·row0", source)) r0++;
            }
            _b482Rally97Row0Applied += r0;
            ctx.Log(by + "：[GOF97|normal|1|0] chosenAbility 130 stun · ta30 target ⇒ " + r0 + "/" + (chosen != null ? 1 : 0) + " 结算（targetCard=" + (chosen != null ? chosen.Name : "null") + "；原版 GetTargets ta30 原样返回点定者，不筛）");

            // ── logic[1]：ca130 stun · ta110 adjacentToTargetIfMeetsCriteria · enemyUnits=1 includeHero=1 includeMinions=1 includeRemnants=1 ──
            int r1 = 0;
            if (chosen == null)
            {
                _b482Rally97NullTargetExecutions++;
                ctx.Log(by + "：[GOF97|normal|1|1] targetCard=null ⇒ 原版 GetTargets ta110 `if (targetCard != null)` 不成立、相邻池空；row0 空 ⇒ 本次打出两行皆 0 效果（仍归本 owner；⛔ 旧正文不补跑）");
                return r0;
            }
            int rawPooled; string gap;
            var targets = Rally97ResolveAdjacentTargets(ctx, owner, carrier, chosen, plan.Logic1.targetCriteria, out rawPooled, out gap);
            _b482Rally97Row1Pooled += rawPooled;
            if (targets == null)
            {
                ctx.Log(by + "：[GOF97|normal|1|1] ta110 相邻池判不了（" + (gap ?? "null") + "）⇒ 本行不结算（⛔ 不半执行、不猜）");
                return r0;
            }
            _b482Rally97Row1Eligible += targets.Count;
            for (int i = 0; i < targets.Count; i++)
            {
                if (CtlStunOne(ctx, targets[i], by + "·row1", source)) r1++;
            }
            _b482Rally97Row1Applied += r1;
            ctx.Log(by + "：[GOF97|normal|1|1] chosenAbility 130 stun · ta110 相邻（target=" + chosen.Name + "，相邻表 " + rawPooled + " 个 → 过 36 格 " + targets.Count + " 个）⇒ " + r1 + "/" + targets.Count + " 结算（原版 GetAdjacentUnits(bm,targetCard) 先外侧后内侧/督军先左后右 · 不含目标自己 · includeHero/Minions/Remnants · RNG0）");
            return r0 + r1;
        }

        /// <summary>
        /// 关键词路（FireTriggerAt 的 rally）执行入口。返回 false = 非本卡/非 rally/形状漂移（交回旧链旧正文）；true = 认领（fired=两行 CtlStunOne 返回真的次数；空目标/非法目标时 0，仍不回退旧路）。
        /// 与 OR 谓词同源：谓词为真 ⇔ 本函数认领（同上检查）。ctx/carrier 为空时返回 false（OR 谓词在 u==null 时不成立，两者一致）。
        /// </summary>
        internal static bool TryExecuteStructuredRally97Keyword(BattleContext ctx, UnitState carrier, string keyword, UnitState chosen, out int fired)
        {
            fired = 0;
            if (ctx == null || carrier == null || carrier.Card == null) return false;
            if (!Rally97KeywordMatches(keyword)) return false;
            StructuredRally97Plan plan;
            if (!TryGetStructuredRally97Plan(carrier.Card, out plan)) return false;
            _b482Rally97Executions++;
            int owner = -1;
            if (carrier.OwnerSeat >= 0) owner = carrier.OwnerSeat; else FindUnit(ctx, carrier, out owner, out _);
            string by = "结构化Rally97·" + plan.CardId + "·" + keyword;
            if (owner < 0 || owner > 1)
            {
                ctx.Log(by + "：找不到 GOF97 的归属座位（owner=" + owner + "）⇒ 认领但两行皆 0 效果（旧路不补跑）");
                return true;
            }
            fired = RunStructuredRally97(ctx, owner, carrier, plan, chosen, by);
            return true;
        }

        // ==========================================================================================
        //  Editor 自检口（只读/调用同一实现；产品判断不读）
        // ==========================================================================================
        public static Rally97Snapshot[] StructuredRally97SnapshotsForTest()
        {
            var arr = new Rally97Snapshot[_structuredRally97Rows.Length];
            for (int i = 0; i < arr.Length; i++)
            {
                var w = _structuredRally97Rows[i];
                arr[i] = new Rally97Snapshot
                {
                    CardId = w.CardId, Name = w.Name, Cost = w.Cost, CardType = w.CardType,
                    RallyAbilityIndex = w.RallyAbilityIndex, TriggerNumber = w.TriggerNumber, Ca = w.Ca, LogicCount = w.LogicCount,
                    RallyLogic0Canon = w.RallyLogic0Canon, RallyLogic1Canon = w.RallyLogic1Canon, MobAbilityCanon = w.MobAbilityCanon, MobLogicCanon = w.MobLogicCanon,
                    R0TargetsAffected = w.R0TargetsAffected, R1TargetsAffected = w.R1TargetsAffected, R1EnemyUnits = w.R1EnemyUnits,
                    R1IncludeHero = w.R1IncludeHero, R1IncludeMinions = w.R1IncludeMinions, R1IncludeRemnants = w.R1IncludeRemnants,
                };
            }
            return arr;
        }
        public static bool StructuredRally97OwnsKeywordForTest(CardDef card, string keyword) { return StructuredRally97OwnsKeyword(card, keyword); }
        public static bool StructuredRally97TryExecuteKeywordForTest(BattleContext ctx, UnitState carrier, string keyword, UnitState chosen, out int fired)
        {
            return TryExecuteStructuredRally97Keyword(ctx, carrier, keyword, chosen, out fired);
        }
    }
}
