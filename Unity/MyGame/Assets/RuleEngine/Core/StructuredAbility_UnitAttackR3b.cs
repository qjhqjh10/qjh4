// StructuredAbility_UnitAttackR3b.cs — 会话 479 · W8-R3b「trigger50 UnitAttack 带闸控场」结构化 owner（4 行 / 4 卡）
//
// ── 范围（只认下面四行；任何漂移/非本表/闸判不了一律整条交回旧路，⛔ 不半执行）─────────────────────────────
//   GOF65 Stikkbomb Boy  unit trigger50 UnitAttack abilityContext40 → ca130 stun
//       truth: ability { trigger:50, abilityContext:40, actingCardCriteria:{targetsAffected:20} }
//              logic[0] { chosenAbility:130, targetCriteria:{targetsAffected:30} }
//       「Stun enemies attacked」：接收者=攻击者本人、候选(actingCard=攻击者)==thisCard；chosen = logic ta30 = targetCard = 被攻击者。
//   GOF78 Snakebite Grot  unit trigger50 UnitAttack abilityContext40 → ca130 stun
//       truth: ability { trigger:50, abilityContext:40, actingCardCriteria:{targetsAffected:20},
//                        targetCriteria:{targetsAffected:10, enemyUnits:1, includeMinions:1} }
//              logic[0] { chosenAbility:130, targetCriteria:{targetsAffected:30} }
//       「Stun troops attacked」：额外 ability 级目标闸 — targetCard 必须是敌方、非残骸的随从（includeHero=0 / includeRemnants=0）。
//   TL11 Venomthrope     unit trigger50 UnitAttack abilityContext40 → ca110 destroy（死因 = 战斗支）
//       truth: ability { trigger:50, abilityContext:40, actingCardCriteria:{targetsAffected:20},
//                        targetCriteria:{targetsAffected:10, enemyUnits:1, includeMinions:1, includeRemnants:1, traitsFilter:310, excludeTrait:1} }
//              logic[0] { chosenAbility:110, targetCriteria:{targetsAffected:30} }
//       「Destroy any troop attacked by this unit」：目标闸 = 敌方、随从或残骸、**不带 invulnerable(310)**（excludeTrait=1 排除带该 trait 者）。
//   EC2 Blastmaster Noise Marine  unit trigger50 UnitAttack abilityContext40 → ca110 destroy（死因 = 战斗支；会话479 T8 第二批补入）
//       truth: ability { trigger:50, abilityContext:40, actingCardCriteria:{targetsAffected:20} }（无 ability.targetCriteria / boardCriteria）
//              logic[0] { chosenAbility:110, playersAffected:0, targetCriteria:{targetsAffected:90, enemyUnits:1, includeMinions:1, conditionsFilter:244} }
//              （truth 无 maxTargets / chosen / targetSelectMethod；本行逐格快照 = logicTa90 + 3 个常规格）
//       「Destroy any enemy troop with Armour attacked by this unit」：acting 闸同前三行（ta20 self，只有攻击者本人接收那一次通过）；
//       logic 取靶 = ta90 targetIfMeetsCriteria 的**单例池**（G AbilityLogic__GetTargets.c:747-759 `0x5a` 支 + 尾部共用筛 :1086-1095；TargetCriteriaEval.Matches case 90）：
//         · 池先清空；targetCard（被攻击者）非空则先加入池 ⇒ 池 ⊆ { targetCard }，最多 1 个（⛔ 不是扫全场的 ta10）；
//         · 随后与 ta10 共用尾部 `FilterMethods.CheckIfMeetsCriteria(thisCard, 候选, targetCard, criteria)`：
//           ta90 身份相符（候选 == targetCard）后**继续走常规格**（TargetCriteriaEval.Matches case 90 `break` → 常规 36 格）——
//           本行实际出现：② 阵营 enemyUnits=1（敌方）· ⑤ includeRemnants=0（残骸淘汰）· ⑥ 卡种白名单 includeMinions=1/includeHero=0（必须随从、督军淘汰）·
//           ⑧ conditionsFilter=244 → ConditionEval.MeetsUnit case 244 hasArmour = `u.Armor > 0`；其余格缺席(=0) 不参与。
//         ⇒ 池 = [被攻击者] 当且仅当「被攻击者是敌方、非残骸、随从前台、Armor>0」；否则空表。**只有被攻击者本人可能被毁，绝不波及其它带甲单位。**
//         · 池解析 = 本文件 R3b 内可复用 helper `Gur3bResolveTa90SingletonPool`（唯一实现；全部判断交共享 TargetCriteriaEval.Matches / ConditionEval，⛔ 不另写一套）。
//         · 载荷 = W6 同一批原语 `CtlDestroyDeathType` + 逐池目标 `CtlDestroyOne`（同 TL11 的 ca110 CombatDefender15/CombatAttacker10；不改 W6 CtlResolveTargets）。
//         · ⚠️ 闸结论 ≠ 有目标：原版 CanTriggerAbility（派发前）只判 ability 级闸（本行 acting ta20 过、无 ability.targetCriteria、board 空）；
//           PlayAbility 随后才 GetTargets。池空 ⇒ 循环 0 次、什么也不毁，但这条 ability 确实触发并执行过了 ⇒ 本 owner 记 **Pass-empty**
//           （Executions+1、Rejected 不增、Applied+0、LastDestroyDeathType 保持 -1），⛔ 不是 Reject；旧 AttackedOps 仍不跑（认领语义同 W6 ta10 空池 0/N 先例）。
//
// ── 原版第一权威（本轮实读；G=d:/2/tools/decomp_full · I=d:/2/tools/cpp2il/out_il2csharp/Assembly-CSharp）──────────────
//   · 广播/接收者：G BattleManagerSupport__BroadcastUnitAttacked.c —— `:22 ResolveUnitAttacked(target, attacker, target, atkType)`（被打者先收）、
//     `:29 ResolveUnitAttacked(attacker, attacker, target, atkType)`（攻击者本人）、棋盘其余与双方手牌各一张，实参恒 actingCard=攻击者 / targetCard=被攻击者。
//     G CardScript__ResolveUnitAttacked.c:28-30：接收者 `RawCardScript.OnTrigger(raw, 0x32=UnitAttack=50, bm, thisCard=接收者, actingCard=param_2=攻击者, targetCard=param_3=被攻击者, 0)`。
//     I RawCardScript.TriggerAbility（:1264-1268）：`pooledAbilityData.SetNewData(thisCard, cardPlayed, targetCard, …)` ⇒ AbilityData.thisCard=接收者、actingCard=攻击者、targetCard=被攻击者。
//   · 闸：I CardAbility.CanTriggerAbility（:21-330）—— trigger 相等 → IsRightContext(thisCard)（UnitAttack 不在 skip 表；truth 四行 abilityContext=40 InPlayOrDying）
//     → `CheckIfMeetsCriteria(thisCard, actingCard, targetCard, ability.actingCardCriteria)` → `CheckIfMeetsCriteria(thisCard, targetCard, targetCard, ability.targetCriteria)`
//     → BoardAnalysis.MeetsCriteria。本引擎唯一只读实现 = TruthAbilityGate.Evaluate；G FilterMethods__CheckIfMeetsCriteria.c 的 ta20 self = 候选 == thisCard ⇒
//     acting 闸候选是 actingCard(攻击者)：只有「接收者 = 攻击者本人」那一次触发通过；被打者、其余在场者、双方手牌接收者一律被 ta20 拒。
//     ta10 常规格：enemyUnits=1 / friendlyUnits=0 判候选阵营；includeMinions=1 要求随从、includeRemnants=0 排除残骸；traitsFilter=310 + excludeTrait=1
//     经 G FilterMethods__MeetsTraitCriteria.c 末段 `if (trait!=0 && excludeTrait!=0 && !hasTrait) return 1; else return (excludeTrait^1)&hasTrait`
//     ⇒ **带 invulnerable 的候选被淘汰**（不是「必须有 invulnerable」）；不带者通过。
//     ta90（EC2，logic 级）：G AbilityLogic__GetTargets.c:747-759 —— `cVar3 = UnityEngine.Object.op_Inequality(param_5=targetCard, 0)`；真则 `List.Add(targetCard)`；
//     随后 `:747` 的 `if/else` 链落空、跳过 40/80/70 早返、`c9/f0/…` 等建池支不命中 ⇒ 一路到函数尾 `:1082-1100` 倒序遍历该池逐候选
//     `FilterMethods.CheckIfMeetsCriteria(param_3=thisCard, 候选, param_5=targetCard, param_2=criteria, 0)`（原版参数位移见 G 函数签名 `param_1=bm`, `param_2=criteria`, `param_3=thisCard`, `param_5=targetCard`）。
//     `FilterMethods__CheckIfMeetsCriteria.c:193-201`（`0x5a`）只做「候选 != targetCard ⇒ return 0；相符继续 `:203` 常规格」；EC2 的常规格见本文件头。
//     本引擎 `TargetCriteriaEval.Matches` case 90 已逐句复刻（同 ta100 的 break 落常规格），本 owner 只负责「建单例池 + 调它」。
//   · 载荷：G AbilityLogic__PlayAbility.c ca110（I :1184-1225）：actingCard 为 SpellType ⇒ 30；单位且 trigger∈{50,60} ⇒
//     `actingCard.isPlayer == IsPlayerTurn() ? 15 : 10`；循环内 `!target.HasCurrentTrait(invulnerable)` 才 DestroyUnit。ca130（I :1519）→ AddStun → CardScript.Stun。
//     全部复用 W6 既有 CtlDestroyDeathType / CtlDestroyOne / CtlStunOne（ta30 行经 RunCtlDestroy / RunCtlStun；ta90 行经同一批 CtlDestroyOne / CtlStunOne 直接对单例池逐目标；不另写规则）。
//   · 入口：现役引擎 trigger50 唯一落点 = Core/RuleCore.cs `DeclareAttack` 的「ResolveUnitAttacked 那一族排在主伤害之前」块（原版 _ResolveAttack:988 →
//     BroadcastUnitAttacked(:22/:29)）：`ctx.Players[p].Board[atkSlot] == attacker` 且 truth/卡面有 UnitAttack 正文时发 EvtKind.Trigger "attacked" 并入队。
//     本 owner 只在那一块里被问：白名单行(静态形状) + 闸可判定（Pass/Reject）⇒ 认领，走本结构化体（Reject 亦认领：0 效果、旧 ops 不跑）；
//     Unsupported（缺入参/缺 owner 等）/非白名单/形状漂移 ⇒ 不认领，旧 AttackedOpsDeferred 照旧。
//     队列道/出队时机保持原样：EnqueueAbility(ListenerLane(card), actor=attacker, abilityContext=40) → 泵点（ActionScope 退出）出队；
//     出队复核与原旧路同一套（context40 只在载体变残骸时取消；哨戒反杀的攻击者待死/已死不取消 ⇒ 本体照跑，同原版 BroadcastUnitAttacked :29 无条件预调）。
//
// ── 与既有 owner 的边界 ──────────────────────────────────────────────────────────────────────────────
//   · 自有行快照 `_structuredUnitAttackR3bRows`、自有计数、自有日志前缀「结构化W8R3b·」/漂移告警「[B479-UAR3B]」。
//   · ⛔ 不动 W6 `_structuredControlRows` / `TryGetStructuredControlPlan` / `B477_Control_Assert`；W6 的计数/Runner 归 W6，这里只调其私有 Ctl* 原语。
//     ta90 也不改 W6 `CtlResolveTargets`（它只认 ta0/10/20/30/240）；单例池 helper 只在本文件内，出 R3b 的 ta30 行路径逐字不变。
//   · ⛔ 不动 R3a `_structuredGatedControlR3Rows` / R1 / R2 表；不在 Pilot / FireTriggerAt / FireTriggerByNumberWithSink 里加分支（trigger50 不走那几条链）。
//   · 不改 cards_truth / RuleEngineTest / 既有断言；本文件只读 truth DTO。
using System;
using System.Collections.Generic;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        /// <summary>一行已审计的 W8-R3b UnitAttack truth 形状快照（值机读自 cards_truth.json；canon 串 = GtCanonAbility/GtCanonLogic 同算法输出）。</summary>
        sealed class StructuredUnitAttackR3bRow
        {
            public string CardId, Name;
            /// <summary>truth.cardType（四行均 0 = Minion/unit）。</summary>
            public int CardType;
            public int TriggerNumber, AbilityContext, Ca, Pa, LogicTa, ActingTa;
            /// <summary>ability 级 targetCriteria 的形状：0 = 该行没有 AB target 闸（GOF65/EC2）；10 = enemyUnits/includeMinions/includeRemnants/traitsFilter/excludeTrait 快照。</summary>
            public int GateTargetTa, GateEnemyUnits, GateIncludeMinions, GateIncludeRemnants, GateTraitsFilter, GateExcludeTrait;
            /// <summary>🆕 T8 · EC2：logic 级 targetCriteria 的形状（ta30 三行全 0；ta90 行快照 = enemyUnits/includeMinions/conditionsFilter）。
            /// 其余格由 Gur3bCriteriaEquals 要求为 0 + 规范串兜底。</summary>
            public int LogicEnemyUnits, LogicIncludeMinions, LogicConditionsFilter;
            public string GateCanon, LogicCanon;
        }

        sealed class StructuredUnitAttackR3bPlan
        {
            public StructuredUnitAttackR3bRow Row;
            public CardAbilitiesTruth.AbilityDto Ability;
            public CardAbilitiesTruth.LogicDto Logic;
            public CardDef Card;
            public string CardId;
            public int TriggerNumber, Ca, LogicTa;
        }

        /// <summary>一次已认领（形状成立且闸可判定）的触发：派发时评估一次，出队体据此 Pass 结算 / Reject 0 效果（同原版 CanTriggerAbility 在入队前判）。</summary>
        sealed class StructuredUnitAttackR3bClaim
        {
            public StructuredUnitAttackR3bPlan Plan;
            public GateVerdict Verdict;
            public string Reason, By;
            public string[] FieldsRead;
            public int Owner, Slot;
        }

        /// <summary>Editor 只读快照（DATA 断言对账用）。</summary>
        public sealed class UnitAttackR3bSnapshot
        {
            public string CardId, Name, GateCanon, LogicCanon;
            public int CardType, TriggerNumber, AbilityContext, Ca, Pa, LogicTa, ActingTa;
            public int GateTargetTa, GateEnemyUnits, GateIncludeMinions, GateIncludeRemnants, GateTraitsFilter, GateExcludeTrait;
            /// <summary>🆕 T8 · EC2：logic.targetCriteria 快照格（ta30 行全 0；ta90 行 = 字段名对应的常规格）。</summary>
            public int LogicEnemyUnits, LogicIncludeMinions, LogicConditionsFilter;
        }

        static StructuredUnitAttackR3bRow Gur3bRow(string id, string name, int ca, int logicTa, int gateTargetTa,
            int gateEnemy, int gateMinions, int gateRemnants, int gateTraits, int gateExTrait,
            int logicEnemy, int logicMinions, int logicConditionsFilter, string gateCanon, string logicCanon)
        {
            return new StructuredUnitAttackR3bRow
            {
                CardId = id, Name = name, CardType = 0, TriggerNumber = 50, AbilityContext = 40, Ca = ca, Pa = 0, LogicTa = logicTa, ActingTa = 20,
                GateTargetTa = gateTargetTa, GateEnemyUnits = gateEnemy, GateIncludeMinions = gateMinions, GateIncludeRemnants = gateRemnants,
                GateTraitsFilter = gateTraits, GateExcludeTrait = gateExTrait,
                LogicEnemyUnits = logicEnemy, LogicIncludeMinions = logicMinions, LogicConditionsFilter = logicConditionsFilter,
                GateCanon = gateCanon, LogicCanon = logicCanon,
            };
        }

        /// <summary>W8-R3b 四行白名单（顺序固定；truth sha1 280ec672a5f9c73890d97d660a9775ce65ee6c53 现读）。
        /// GOF65/GOF78/TL11 = logic ta30 点定；EC2（会话479 T8 补入）= logic ta90 targetIfMeetsCriteria 单例池（无 AB target 闸）。</summary>
        static readonly StructuredUnitAttackR3bRow[] _structuredUnitAttackR3bRows =
        {
            Gur3bRow("GOF65", "Stikkbomb Boy", 130, 30, 0,
                0, 0, 0, 0, 0,
                0, 0, 0,
                "abilityContext=40;actingCardCriteria=targetsAffected=20;trigger=50",
                "chosenAbility=130;targetCriteria=targetsAffected=30"),
            Gur3bRow("GOF78", "Snakebite Grot", 130, 30, 10,
                1, 1, 0, 0, 0,
                0, 0, 0,
                "abilityContext=40;actingCardCriteria=targetsAffected=20;targetCriteria=enemyUnits=1;includeMinions=1;targetsAffected=10;trigger=50",
                "chosenAbility=130;targetCriteria=targetsAffected=30"),
            Gur3bRow("TL11", "Venomthrope", 110, 30, 10,
                1, 1, 1, 310, 1,
                0, 0, 0,
                "abilityContext=40;actingCardCriteria=targetsAffected=20;targetCriteria=enemyUnits=1;excludeTrait=1;includeMinions=1;includeRemnants=1;targetsAffected=10;traitsFilter=310;trigger=50",
                "chosenAbility=110;targetCriteria=targetsAffected=30"),
            // EC2 Blastmaster Noise Marine（truth 无 AB targetCriteria；logic ta90 + enemyUnits1 + includeMinions1 + conditionsFilter244 hasArmour；无 maxTargets/chosen）
            Gur3bRow("EC2", "Blastmaster Noise Marine", 110, 90, 0,
                0, 0, 0, 0, 0,
                1, 1, 244,
                "abilityContext=40;actingCardCriteria=targetsAffected=20;trigger=50",
                "chosenAbility=110;targetCriteria=conditionsFilter=244;enemyUnits=1;includeMinions=1;targetsAffected=90"),
        };

        // ── 自有独立计数（只给自检；不参与规则）──────────────────────────────────────────────
        public static int StructuredUnitAttackR3bExecutionsForTest { get; private set; }
        public static int StructuredUnitAttackR3bRejectedForTest { get; private set; }
        public static int StructuredUnitAttackR3bUnsupportedForTest { get; private set; }
        public static int StructuredUnitAttackR3bAppliedTargetsForTest { get; private set; }
        /// <summary>本 owner 最近一次走 ca110 摧毁时交给 W6 `CtlDestroyDeathType` 算出的死因码（观察；-1=尚未摧毁）。</summary>
        public static int StructuredUnitAttackR3bLastDestroyDeathTypeForTest { get; private set; }

        static readonly HashSet<string> _structuredUnitAttackR3bDriftNoted = new HashSet<string>(StringComparer.Ordinal);

        public static void ResetStructuredUnitAttackR3bForTest()
        {
            StructuredUnitAttackR3bExecutionsForTest = 0;
            StructuredUnitAttackR3bRejectedForTest = 0;
            StructuredUnitAttackR3bUnsupportedForTest = 0;
            StructuredUnitAttackR3bAppliedTargetsForTest = 0;
            StructuredUnitAttackR3bLastDestroyDeathTypeForTest = -1;
            _structuredUnitAttackR3bDriftNoted.Clear();
        }
        public static int StructuredUnitAttackR3bCountForTest { get { return _structuredUnitAttackR3bRows.Length; } }
        public static string[] StructuredUnitAttackR3bIdsForTest()
        {
            var ids = new string[_structuredUnitAttackR3bRows.Length];
            for (int i = 0; i < ids.Length; i++) ids[i] = _structuredUnitAttackR3bRows[i].CardId;
            return ids;
        }
        public static UnitAttackR3bSnapshot[] StructuredUnitAttackR3bSnapshotsForTest()
        {
            var a = new UnitAttackR3bSnapshot[_structuredUnitAttackR3bRows.Length];
            for (int i = 0; i < a.Length; i++)
            {
                var w = _structuredUnitAttackR3bRows[i];
                a[i] = new UnitAttackR3bSnapshot
                {
                    CardId = w.CardId, Name = w.Name, CardType = w.CardType, TriggerNumber = w.TriggerNumber, AbilityContext = w.AbilityContext,
                    Ca = w.Ca, Pa = w.Pa, LogicTa = w.LogicTa, ActingTa = w.ActingTa, GateTargetTa = w.GateTargetTa,
                    GateEnemyUnits = w.GateEnemyUnits, GateIncludeMinions = w.GateIncludeMinions, GateIncludeRemnants = w.GateIncludeRemnants,
                    GateTraitsFilter = w.GateTraitsFilter, GateExcludeTrait = w.GateExcludeTrait, GateCanon = w.GateCanon, LogicCanon = w.LogicCanon,
                    LogicEnemyUnits = w.LogicEnemyUnits, LogicIncludeMinions = w.LogicIncludeMinions, LogicConditionsFilter = w.LogicConditionsFilter,
                };
            }
            return a;
        }

        static StructuredUnitAttackR3bRow FindStructuredUnitAttackR3bRow(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < _structuredUnitAttackR3bRows.Length; i++)
                if (string.Equals(_structuredUnitAttackR3bRows[i].CardId, id, StringComparison.Ordinal)) return _structuredUnitAttackR3bRows[i];
            return null;
        }

        static void NoteStructuredUnitAttackR3bDrift(string cardId, string why)
        {
            if (string.IsNullOrEmpty(cardId) || !_structuredUnitAttackR3bDriftNoted.Add(cardId + "|" + why)) return;
            UnityEngine.Debug.LogWarning("[B479-UAR3B] UnitAttack 白名单卡「" + cardId + "」的 truth/入口形状与审计快照不符（" + why
                + "）⇒ 本卡整条回落旧路（⛔ 不半执行、不猜）。");
        }

        /// <summary>Unity JsonUtility 可能把省略的 countCriteria 物化成全 0 默认实例 ⇒ 按「null 或全 0」判缺席（非 0 由逐格/规范串抓出）。</summary>
        static bool Gur3bCountCriteriaAbsent(CardAbilitiesTruth.CountCriteriaDto cc)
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

        /// <summary>
        /// truth criteria 逐格对快照：只允许传入的那几格非零，其余 36 格 + 4 个 BoardCriteria 自有标量全 0、两张引用表空、countCriteria 缺席。
        /// 三处调用：actingCardCriteria(ta20 self 单格) · ability.targetCriteria(GOF65/EC2 全 0 缺席 / GOF78·TL11 快照格) ·
        /// logic.targetCriteria(ta30 三行单格 / 🆕 EC2 ta90 + 快照的 enemyUnits/includeMinions/conditionsFilter 格)，
        /// 以及 board/multiCount/multiplier 的全 0 缺席判定。
        /// </summary>
        static bool Gur3bCriteriaEquals(CardAbilitiesTruth.CriteriaDto c,
            int ta, int enemyUnits, int includeMinions, int includeRemnants, int traitsFilter, int excludeTrait,
            int conditionsFilter, int excludeCondition, int maxTargets, int targetSelectMethod)
        {
            bool specAllZero = ta == 0 && enemyUnits == 0 && includeMinions == 0 && includeRemnants == 0 && traitsFilter == 0 && excludeTrait == 0
                && conditionsFilter == 0 && excludeCondition == 0 && maxTargets == 0 && targetSelectMethod == 0;
            if (c == null) return specAllZero;
            return c.targetsAffected == ta && c.friendlyUnits == 0 && c.enemyUnits == enemyUnits
                && c.includeHero == 0 && c.includeMinions == includeMinions && c.includeSpells == 0 && c.includeWhispers == 0
                && c.includeWeapons == 0 && c.includeRemnants == includeRemnants && c.includeHeroParts == 0 && c.includeSelf == 0
                && c.excludeNotSelf == 0 && c.excludeSimilarCards == 0 && c.excludeTargetted == 0 && c.excludeFriendlyHero == 0
                && c.excludeEnemyHero == 0 && c.chosenArmy == 0 && c.armyFilter == 0 && c.keywordFilter == 0 && c.excludeRace == 0
                && c.traitsFilter == traitsFilter && c.conditionsFilter == conditionsFilter && c.excludeTrait == excludeTrait
                && c.excludeCondition == excludeCondition && c.maxTargets == maxTargets && c.targetSelectMethod == targetSelectMethod
                && c.attackFilter == 0 && c.attackFilterOption == 0 && c.currentHealthFilter == 0 && c.currentHealthFilterOption == 0
                && c.manaCostFilter == 0 && c.manaCostFilterOption == 0 && c.rarityFilter == 0 && c.rarityFilterOption == 0
                && c.spellType == 0 && (c.filterSpecificCards == null || c.filterSpecificCards.Length == 0)
                && (c.excludeEnchantments == null || c.excludeEnchantments.Length == 0) && c.selectFromChooseResolution == 0
                && c.playerTurn == 0 && c.countOptions == 0 && c.triggerIf == 0 && c.referenceValue == 0
                && Gur3bCountCriteriaAbsent(c.countCriteria);
        }

        static bool Gur3bCriteriaIsZero(CardAbilitiesTruth.CriteriaDto c)
        {
            return Gur3bCriteriaEquals(c, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);
        }

        /// <summary>严格形状闸：白名单 + 引擎卡型 unit + truth 单 ability/单 logic + 整条 truth ability/logic 规范串 == 快照 + 显式逐格语义。任一不符 ⇒ false（回旧路）。</summary>
        static bool TryGetStructuredUnitAttackR3bPlan(CardDef card, out StructuredUnitAttackR3bPlan plan)
        {
            plan = null;
            if (card == null || string.IsNullOrEmpty(card.Id)) return false;
            var w = FindStructuredUnitAttackR3bRow(card.Id);
            if (w == null) return false;
            if (w.CardType != 0 || w.TriggerNumber != 50 || w.AbilityContext != 40 || w.Pa != 0 || w.ActingTa != 20
                || (w.Ca != 110 && w.Ca != 130) || (w.GateTargetTa != 0 && w.GateTargetTa != 10) || (w.LogicTa != 30 && w.LogicTa != 90))
            { NoteStructuredUnitAttackR3bDrift(w.CardId, "白名单行语义非法 LogicTa=" + w.LogicTa + " Ca=" + w.Ca + " GateTargetTa=" + w.GateTargetTa); return false; }
            // ta30 行（GOF65/GOF78/TL11）logic 形状快照三格必须全 0；ta90 行（EC2）三格必须与 truth 快照一致（enemyUnits/includeMinions/conditionsFilter 皆非 0）。
            if (w.LogicTa == 30 && (w.LogicEnemyUnits != 0 || w.LogicIncludeMinions != 0 || w.LogicConditionsFilter != 0))
            { NoteStructuredUnitAttackR3bDrift(w.CardId, "ta30 白名单行 logic 形状快照应全 0"); return false; }
            if (w.LogicTa == 90 && (w.LogicEnemyUnits == 0 || w.LogicIncludeMinions == 0 || w.LogicConditionsFilter == 0))
            { NoteStructuredUnitAttackR3bDrift(w.CardId, "ta90 白名单行 logic 形状快照非法（enemyUnits/includeMinions/conditionsFilter 应非 0）"); return false; }
            if (!string.Equals(card.Type, "unit", StringComparison.OrdinalIgnoreCase))
            { NoteStructuredUnitAttackR3bDrift(w.CardId, "引擎卡型非 unit（" + card.Type + "）"); return false; }

            var tc = CardAbilitiesTruth.Find(card.Id);
            if (tc == null) { NoteStructuredUnitAttackR3bDrift(w.CardId, "truth 缺卡"); return false; }
            if (tc.cardType != w.CardType) { NoteStructuredUnitAttackR3bDrift(w.CardId, "truth.cardType=" + tc.cardType + " 与快照 " + w.CardType + " 不一致"); return false; }
            if (tc.hasActiveAbility != 0 || tc.hasAlternativeAbility != 0) { NoteStructuredUnitAttackR3bDrift(w.CardId, "truth.hasActiveAbility/hasAlternativeAbility 非零"); return false; }
            if (tc.abilities == null || tc.abilities.Length != 1) { NoteStructuredUnitAttackR3bDrift(w.CardId, "truth.abilities 数≠1"); return false; }
            var ab = tc.abilities[0];
            if (ab == null) { NoteStructuredUnitAttackR3bDrift(w.CardId, "ability[0] 空"); return false; }
            if (ab.trigger != w.TriggerNumber || ab.triggerValue != 0 || ab.priority != 0 || ab.abilityContext != w.AbilityContext || ab.randomAbilityChoice != 0)
            { NoteStructuredUnitAttackR3bDrift(w.CardId, "ability 头字段漂移 trigger=" + ab.trigger + " tv=" + ab.triggerValue + " priority=" + ab.priority + " ctx=" + ab.abilityContext + " rac=" + ab.randomAbilityChoice); return false; }

            // acting 闸：四行逐格同形 = { targetsAffected: 20 } 单格（ta20 self）。
            if (!Gur3bCriteriaEquals(ab.actingCardCriteria, 20, 0, 0, 0, 0, 0, 0, 0, 0, 0))
            { NoteStructuredUnitAttackR3bDrift(w.CardId, "ability.actingCardCriteria 不是 ta20 self 单格"); return false; }
            // ability 级目标闸：GOF65/EC2 整格缺席（全 0）；GOF78/TL11 = ta10 + 快照的敌侧/随从/残骸/特性排除格。
            if (w.GateTargetTa == 0)
            {
                if (!Gur3bCriteriaIsZero(ab.targetCriteria))
                { NoteStructuredUnitAttackR3bDrift(w.CardId, "ability.targetCriteria 应缺席（全 0）却非空"); return false; }
            }
            else
            {
                if (!Gur3bCriteriaEquals(ab.targetCriteria, 10, w.GateEnemyUnits, w.GateIncludeMinions, w.GateIncludeRemnants, w.GateTraitsFilter, w.GateExcludeTrait, 0, 0, 0, 0))
                { NoteStructuredUnitAttackR3bDrift(w.CardId, "ability.targetCriteria 与快照不一致"); return false; }
            }
            if (!Gur3bCriteriaIsZero(ab.boardCriteria)) { NoteStructuredUnitAttackR3bDrift(w.CardId, "ability.boardCriteria 非空（本表四行无 board 闸）"); return false; }
            if (!Gur3bCriteriaIsZero(ab.multiCountCriteria)) { NoteStructuredUnitAttackR3bDrift(w.CardId, "ability.multiCountCriteria 非空"); return false; }

            if (ab.logic == null || ab.logic.Length != 1 || ab.logic[0] == null) { NoteStructuredUnitAttackR3bDrift(w.CardId, "ability.logic 行数≠1"); return false; }
            var lg = ab.logic[0];
            if (lg.chosenAbility != w.Ca || lg.playersAffected != w.Pa || lg.furtherMultiplier != 0 || lg.chanceOfHappening != 0 || lg.checkIfCasterInPlay != 0)
            { NoteStructuredUnitAttackR3bDrift(w.CardId, "logic 头字段漂移 ca=" + lg.chosenAbility + " pa=" + lg.playersAffected + " fm=" + lg.furtherMultiplier + " chance=" + lg.chanceOfHappening + " casterInPlay=" + lg.checkIfCasterInPlay); return false; }
            if (!Gur3bCriteriaIsZero(lg.multiplier)) { NoteStructuredUnitAttackR3bDrift(w.CardId, "logic.multiplier 非空（动态倍率不归本波）"); return false; }
            if (!PilotTruthDamageNeutral(lg.damage) || !PilotTruthHealNeutral(lg.heal) || !PilotTruthBuffNeutral(lg.buff)
                || !PilotTruthHandBuffNeutral(lg.handBuff) || !PilotTruthManaNeutral(lg.manaBuff) || !PilotTruthSummonNeutral(lg.summon))
            { NoteStructuredUnitAttackR3bDrift(w.CardId, "附带非本族载荷（damage/heal/buff/handBuff/manaBuff/summon 非中性）"); return false; }
            // logic 取靶：
            //   ta30 点定单格（GOF65/GOF78/TL11）：AbilityLogic.GetTargets ta30 原样返回 targetCard；不再筛。
            //   ta90 单例筛（EC2）：targetCard 先入池再走常规格；truth 逐格 == 快照（ta90 + enemyUnits/includeMinions/conditionsFilter），其余全 0、无 maxTargets/chosen。
            if (w.LogicTa == 30)
            {
                if (!Gur3bCriteriaEquals(lg.targetCriteria, 30, 0, 0, 0, 0, 0, 0, 0, 0, 0))
                { NoteStructuredUnitAttackR3bDrift(w.CardId, "logic.targetCriteria 不是 ta30 chosen 点定单格"); return false; }
            }
            else
            {
                if (!Gur3bCriteriaEquals(lg.targetCriteria, 90, w.LogicEnemyUnits, w.LogicIncludeMinions, 0, 0, 0, w.LogicConditionsFilter, 0, 0, 0))
                { NoteStructuredUnitAttackR3bDrift(w.CardId, "logic.targetCriteria 不是快照的 ta90 单例筛（enemyUnits=" + w.LogicEnemyUnits + " includeMinions=" + w.LogicIncludeMinions + " conditionsFilter=" + w.LogicConditionsFilter + "，其余格应全 0）"); return false; }
            }

            string gc = GtCanonAbility(ab), lc = GtCanonLogic(lg);
            if (!string.Equals(gc, w.GateCanon, StringComparison.Ordinal))
            { NoteStructuredUnitAttackR3bDrift(w.CardId, "ability 级字段规范快照漂移 live=[" + (gc ?? "null") + "]"); return false; }
            if (!string.Equals(lc, w.LogicCanon, StringComparison.Ordinal))
            { NoteStructuredUnitAttackR3bDrift(w.CardId, "logic 规范快照漂移 live=[" + (lc ?? "null") + "]"); return false; }

            plan = new StructuredUnitAttackR3bPlan { Row = w, Ability = ab, Logic = lg, Card = card, CardId = card.Id, TriggerNumber = w.TriggerNumber, Ca = w.Ca, LogicTa = w.LogicTa };
            return true;
        }

        /// <summary>仅供自检：静态形状闸（不看运行时闸门结果、不触计数）。</summary>
        public static bool StructuredUnitAttackR3bOwnsCardForTest(CardDef card)
        {
            StructuredUnitAttackR3bPlan p;
            return TryGetStructuredUnitAttackR3bPlan(card, out p);
        }

        // ==================================================================================================
        //  闸门评估：入参 —— receiver=接收者(thisCard) · attacker=攻击者载体(actingCard) · target=被攻击者(targetCard)。
        //  生产入口里 receiver 恒 = attacker（RuleCore.DeclareAttack 的 trigger50 块）；非攻击者接收由本 API 直接评估/探针证 ta20 拒。
        //  TruthAbilityTriggerContext：ActingCard=attacker · TargetCard=target · OwnerSeat/Slot=接收者所在棋盘格（= 攻击者所在格）。
        // ==================================================================================================
        static GateResult Gur3bGate(BattleContext ctx, UnitState receiver, UnitState attacker, UnitState target,
                                    out StructuredUnitAttackR3bPlan plan, out int owner, out int slot)
        {
            plan = null; owner = -1; slot = -1;
            if (ctx == null || receiver == null || receiver.Card == null) return null;
            if (!TryGetStructuredUnitAttackR3bPlan(receiver.Card, out plan)) return null;
            GtResolveSeat(ctx, receiver, out owner, out slot);
            if (attacker == null || target == null)
            {
                // 简报：入参必须给 ActingCard=攻击者载体、TargetCard=被攻击者。缺任一 ⇒ 判不了（不拿 carrier/别的对象顶）⇒ Unsupported ⇒ 不认领。
                var u = new GateResult();
                u.Verdict = GateVerdict.Unsupported;
                u.Reason = "W8-R3b UnitAttack 缺入参：必须提供 ActingCard=攻击者载体、TargetCard=被攻击者（attacker=" + (attacker != null ? "有" : "null") + " target=" + (target != null ? "有" : "null") + "）";
                return u;
            }
            var trig = new TruthAbilityTriggerContext
            {
                TriggerNumber = plan.TriggerNumber, Keyword = "attacked", OwnerSeat = owner, Slot = slot,
                ActingCard = attacker, TargetCard = target,
            };
            return TruthAbilityGate.Evaluate(ctx, receiver, plan.Ability, trig);
        }

        /// <summary>生产同一评估的直接读数（无 plan ⇒ null；不触计数）。缺 attacker/target ⇒ 返回 Unsupported 的 GateResult。</summary>
        public static GateResult StructuredUnitAttackR3bEvaluateForTest(BattleContext ctx, UnitState receiver, UnitState attacker, UnitState target)
        {
            StructuredUnitAttackR3bPlan plan; int owner, slot;
            return Gur3bGate(ctx, receiver, attacker, target, out plan, out owner, out slot);
        }

        /// <summary>运行时所有权谓词（只读、不触计数）：形状成立且闸可判定（Pass/Reject）⇒ true；Unsupported/非白名单/漂移 ⇒ false。</summary>
        public static bool StructuredUnitAttackR3bHandlesForTest(BattleContext ctx, UnitState receiver, UnitState attacker, UnitState target)
        {
            var g = StructuredUnitAttackR3bEvaluateForTest(ctx, receiver, attacker, target);
            return g != null && g.Decidable;
        }

        /// <summary>
        /// RuleCore trigger50 块的认领口：白名单行 + 形状成立 + 闸可判定 ⇒ 返回 true 并给出 claim（Pass 执行 / Reject 仍认领 0 效果，旧 ops 不跑）。
        /// Unsupported ⇒ Unsupported++、日志、返回 false（旧路照旧）；非白名单 / 形状漂移 ⇒ 返回 false、不触任何计数。
        /// </summary>
        static bool StructuredUnitAttackR3bTryClaim(BattleContext ctx, UnitState receiver, UnitState attacker, UnitState target, out StructuredUnitAttackR3bClaim claim)
        {
            claim = null;
            StructuredUnitAttackR3bPlan plan; int owner, slot;
            var g = Gur3bGate(ctx, receiver, attacker, target, out plan, out owner, out slot);
            if (g == null) return false;
            string by = "结构化W8R3b·" + plan.CardId + "·attacked";
            if (!g.Decidable)
            {
                StructuredUnitAttackR3bUnsupportedForTest++;
                ctx.Log(by + "：ability 闸判不了（" + g.Reason + "）⇒ 本 owner 不认领，整条交回旧路");
                return false;
            }
            var fields = g.FieldsRead;
            claim = new StructuredUnitAttackR3bClaim
            {
                Plan = plan, Verdict = g.Verdict, Reason = g.Reason, By = by, Owner = owner, Slot = slot,
                FieldsRead = fields == null ? new string[0] : fields,
            };
            return true;
        }

        // ==================================================================================================
        //  🆕 会话479 T8 · ta90（targetIfMeetsCriteria）单例池解析 —— R3b 内可复用 helper（供其它 ta90 行；现接 EC2）
        //
        //  原版第一权威：G AbilityLogic__GetTargets.c
        //    · :747-759  `if (iVar6 == 0x5a)`：`cVar3 = UnityEngine.Object__op_Inequality(param_5 /*targetCard*/, 0)`；
        //                真 ⇒ `List.Add(**(out list), param_5)`；之后不落任何早返 ⇒ 到函数尾与 ta10 共用同一段逐候选筛。
        //    · :1082-1100 尾部倒序循环：`FilterMethods__CheckIfMeetsCriteria(param_3 /*thisCard*/, 候选, param_5 /*targetCard*/, param_2 /*criteria*/, 0)`。
        //    · G FilterMethods__CheckIfMeetsCriteria.c:193-201（0x5a）：候选 ≠ targetCard ⇒ return 0；相符 ⇒ 继续 :203.. 常规格（阵营/卡种/条件/…）。
        //    ⇒ ta90 池 = 「targetCard 一个候选先入池（为空则不加入）→ 共享常规筛」；结果 ⊆ { targetCard }，最多 1 个。
        //  本引擎唯一常规筛 = TargetCriteriaEval.Matches（case 90 逐句同上；常规格全走它，⛔ 不在此另写阵营/卡种/条件判断）；
        //  条件格 conditionsFilter/excludeCondition 由 Matches 交 ConditionEval.MeetsUnit；truth DTO → 36 格用唯一映射 EnvActingCriteriaFromTruth。
        //
        //  契约（与 W3 ta10 解析器同款）：返回 null = 判不了（why 给原因；调用方整行不结算、出声）；空表 = 本刻无合格目标（原版循环 0 次）；非空 = 唯一目标即 targetCard。
        // ==================================================================================================
        /// <summary>ta90 单例池（只读：不写单位/ctx/计数）。owner = 这条 ability 的归属座位（= 接收者/攻击者所在方）；carrier = thisCard（原版 FilterMethods 的 thisCard，本 owner 生产入口 receiver==attacker）；target = targetCard（被攻击者）；tc = truth logic.targetCriteria。</summary>
        internal static List<UnitState> Gur3bResolveTa90SingletonPool(BattleContext ctx, int owner, UnitState carrier, UnitState target,
            CardAbilitiesTruth.CriteriaDto tc, out string why)
        {
            why = null;
            if (ctx == null) { why = "ctx 为空"; return null; }
            if (tc == null) { why = "logic.targetCriteria 为 null"; return null; }
            if (tc.targetsAffected != 90) { why = "targetsAffected=" + tc.targetsAffected + " ≠ 90（不是 ta90 单例筛）"; return null; }
            if (owner < 0 || owner > 1) { why = "owner=" + owner + " 非法（无法判友/敌）"; return null; }
            var pool = new List<UnitState>(1);
            // GetTargets.c:747-759：只有 targetCard 非空才加入；targetCard 为空 ⇒ 池保持空表（尾筛空表仍空）。这里 target 由 R3b 闸保证非空，仍照原版写。
            if (target == null) return pool;
            var set = EnvActingCriteriaFromTruth(tc);
            if (set == null) { why = "logic.targetCriteria 映射不出 36 格"; return null; }
            CardDef.ConditionSpec cond = null;
            if (tc.conditionsFilter != 0 || tc.excludeCondition != 0)
                cond = new CardDef.ConditionSpec { Condition = tc.conditionsFilter, Exclude = tc.excludeCondition != 0, Role = "truth-ta90" };
            string gap;
            // 原版尾筛实参：evaluatedCard = 池内唯一候选 targetCard；targetCard 形参 = 同一 targetCard；thisCard = carrier（攻击者/接收者）。
            // sideOverride：原版读候选卡对象自己的 isPlayer(+0x40)（死亡/离场后仍读得到）；本引擎对应 = UnitState.OwnerSeat（出队时被攻击者可能已死于主伤害被摘出棋盘），
            // 给得出 0/1 就直接用；ownerSeat 未知(-1) ⇒ null，交 Matches 照常 SideOf(ctx, 候选) 现查棋盘（查不到 ⇒ null 判不了，出声）。
            // actingCard=carrier：同 AbilityData.actingCard（本行常规格不含 40/70/80，不参与；给上以备同 helper 其它行）。
            int? candSide = (target.OwnerSeat == 0 || target.OwnerSeat == 1) ? (int?)target.OwnerSeat : null;
            bool? ok = TargetCriteriaEval.Matches(ctx, owner, set, target, cond, carrier, target, out gap, sideOverride: candSide, actingCard: carrier);
            if (ok == null) { why = gap ?? "TargetCriteriaEval.Matches 返回 null（判不了）"; return null; }
            if (ok.Value) pool.Add(target);
            return pool;
        }

        /// <summary>仅供自检：直读 ta90 单例池（只读、不触计数、不改状态）。非本表/非 ta90/判不了 ⇒ null + why；空数组 = 池空；唯一元素 = targetCard。</summary>
        public static UnitState[] StructuredUnitAttackR3bTa90PoolForTest(BattleContext ctx, int owner, UnitState carrier, UnitState target, out string why)
        {
            why = null;
            StructuredUnitAttackR3bPlan plan;
            if (!TryGetStructuredUnitAttackR3bPlan(carrier != null ? carrier.Card : null, out plan)) { why = "carrier 不是本 owner 白名单行"; return null; }
            if (plan.LogicTa != 90) { why = plan.CardId + " logicTa=" + plan.LogicTa + " 非 ta90"; return null; }
            var pool = Gur3bResolveTa90SingletonPool(ctx, owner, carrier, target, plan.Logic.targetCriteria, out why);
            return pool == null ? null : pool.ToArray();
        }

        // ==================================================================================================
        //  执行体：把本族只读计划适配成 W6 的私有计划视图，直接复用 W6 RunCtlStun / RunCtlDestroy
        //  （CtlResolveTargets ta30 → chosen=targetCard；CtlStunOne / CtlDestroyOne / CtlDestroyDeathType 唯一那份，不复制规则）。
        //  🆕 ta90 行（EC2）：不经过 W6 CtlResolveTargets（它只认 ta0/10/20/30/240，不改它）—— 单例池走 Gur3bResolveTa90SingletonPool，
        //  载荷仍走上面同一批 W6 原语（CtlDestroyDeathType + CtlDestroyOne / CtlStunOne）。ta30 三行路径逐字未动。
        // ==================================================================================================
        static StructuredControlPlan Gur3bAsControlPlan(StructuredUnitAttackR3bPlan p)
        {
            var w = p.Row;
            return new StructuredControlPlan
            {
                Row = new StructuredControlRow
                {
                    CardId = p.CardId, Name = w.Name, Lane = "unitattack", Keyword = null, KeywordTrait = 0, CardType = w.CardType,
                    TriggerNumber = w.TriggerNumber, Ca = w.Ca, Ta = w.LogicTa,
                    FriendlyUnits = 0, EnemyUnits = 0, IncludeHero = 0, IncludeMinions = 0, IncludeRemnants = 0,
                    TraitsFilter = 0, ConditionsFilter = 0, ExcludeTrait = 0, ExcludeCondition = 0, MaxTargets = 0, TargetSelectMethod = 0,
                },
                Card = p.Card, CardId = p.CardId, Keyword = null, TacticLane = false,
                TriggerNumber = w.TriggerNumber, Ca = w.Ca, Ta = w.LogicTa, Logic = p.Logic,
            };
        }

        static void ExecuteStructuredUnitAttackR3bNow(BattleContext ctx, StructuredUnitAttackR3bClaim claim, UnitState attacker, UnitState target)
        {
            if (ctx == null || claim == null || claim.Plan == null) return;
            var plan = claim.Plan;
            var w = plan.Row;
            string by = claim.By;
            StructuredUnitAttackR3bExecutionsForTest++;
            if (claim.Verdict == GateVerdict.Reject)
            {
                StructuredUnitAttackR3bRejectedForTest++;
                ctx.Log(by + "：ability 闸拒绝（" + claim.Reason + "；读字段 " + string.Join(",", claim.FieldsRead ?? new string[0])
                    + "）⇒ 触发了但不执行，旧 AttackedOps 亦不跑");
                return;
            }
            if (claim.Verdict != GateVerdict.Pass) return;   // 防御：TryClaim 只放 Pass/Reject

            if (plan.LogicTa == 90)
            {
                // 🆕 T8 · EC2：logic ta90 targetIfMeetsCriteria 单例池行（池空亦属 Pass-empty：Executions+1、Rejected 不增、Applied+0、LastDestroyDeathType 不变）。
                int n90 = ExecuteStructuredUnitAttackR3bTa90Payload(ctx, claim, attacker, target, by);
                StructuredUnitAttackR3bAppliedTargetsForTest += n90;
                return;
            }

            var ctl = Gur3bAsControlPlan(plan);
            int n = 0;
            if (plan.Ca == 110)
            {
                // ca110 死因：actingCard=攻击者（unit）且 trigger=50 ⇒ actingCard.isPlayer==IsPlayerTurn() ? 15 CombatDefender : 10 CombatAttacker。
                int deathType = CtlDestroyDeathType(ctx, attacker, plan.Card, plan.TriggerNumber);
                StructuredUnitAttackR3bLastDestroyDeathTypeForTest = deathType;
                n = RunCtlDestroy(ctx, claim.Owner, attacker, plan.Card, ctl, target, by);
                ctx.Log(by + "：闸通过（trigger 50 UnitAttack · abilityContext 40 InPlayOrDying；actingCard=攻击者「" + (attacker != null ? attacker.Name : "null")
                    + "」· targetCard/chosen=被攻击者「" + (target != null ? target.Name : "null") + "」；truth 结构化 W8-R3b）⇒ chosenAbility 110 destroy 生效 " + n + "/1 · deathType=" + deathType
                    + "（" + (deathType == UnitDeathType.CombatDefender ? "CombatDefender=15（攻击者在当前回合方）" : (deathType == UnitDeathType.CombatAttacker ? "CombatAttacker=10（攻击者不在当前回合方）" : "非战斗支")) + "）");
            }
            else if (plan.Ca == 130)
            {
                n = RunCtlStun(ctx, claim.Owner, attacker, ctl, target, by);
                ctx.Log(by + "：闸通过（trigger 50 UnitAttack · abilityContext 40 InPlayOrDying；actingCard=攻击者「" + (attacker != null ? attacker.Name : "null")
                    + "」· targetCard/chosen=被攻击者「" + (target != null ? target.Name : "null") + "」；truth 结构化 W8-R3b）⇒ chosenAbility 130 stun 生效 " + n + "/1");
            }
            StructuredUnitAttackR3bAppliedTargetsForTest += n;
        }

        // ==================================================================================================
        //  🆕 会话479 T8 · ta90 行载荷：单例池（Gur3bResolveTa90SingletonPool）+ W6 同一批载荷原语（CtlDestroyOne / CtlStunOne / CtlDestroyDeathType）。
        //  · 闸已在派发前由 TruthAbilityGate 判 Pass（ability 级：acting ta20 self；本行无 ability.targetCriteria/board）；
        //    原版 PlayAbility 随后才 GetTargets：池空 ⇒ foreach 0 次 ⇒ 无目标可施；仍属「触发了、执行了、0 个目标」——
        //    ⛔ 不是 Reject（Rejected 计数只在 ability 闸 Reject 时加）；旧 AttackedOps 仍不跑（认领语义同 W6 ta10 空池 0/N 先例）。
        //  · 池解析判不了（null）⇒ 与原版/引擎判不了口径一致：整行不结算、出声、Applied 0、不改 LastDestroyDeathType（⛔ 不半执行、不猜）。
        //  · ca110 死因 = 与 ta30 行/RunCtlDestroy 同一函数 CtlDestroyDeathType(ctx, attacker, plan.Card, 50)：
        //      attacker.OwnerSeat == ctx.Active ? CombatDefender(15) : CombatAttacker(10)；同一 W6 CtlDestroyOne（invulnerable 跳过 / 置 0 血 / CleanupDeaths / TryCreditKill）。
        //  · ca130 同 RunCtlStun：同一 W6 CtlStunOne（unstunnable 免疫 → Applied 0 等）。
        // ==================================================================================================
        static int ExecuteStructuredUnitAttackR3bTa90Payload(BattleContext ctx, StructuredUnitAttackR3bClaim claim, UnitState attacker, UnitState target, string by)
        {
            var plan = claim.Plan;
            var w = plan.Row;
            string why;
            var pool = Gur3bResolveTa90SingletonPool(ctx, claim.Owner, attacker, target, plan.Logic.targetCriteria, out why);
            string who = "trigger 50 UnitAttack · abilityContext 40 InPlayOrDying；actingCard=攻击者「" + (attacker != null ? attacker.Name : "null")
                + "」· targetCard=被攻击者「" + (target != null ? target.Name : "null") + "」；truth 结构化 W8-R3b · logic ta" + plan.LogicTa + " targetIfMeetsCriteria 单例池";
            if (pool == null)
            {
                ctx.Log(by + "：闸通过（" + who + "）但目标池判不了（" + why + "）⇒ 整行不结算（⛔ 不半执行、不猜）");
                return 0;
            }
            string source = plan.Card != null ? plan.Card.Name : plan.CardId;
            string gatePass = "闸通过（" + who + "）";
            if (plan.Ca == 110)
            {
                if (pool.Count == 0)
                {
                    ctx.Log(by + "：" + gatePass + " ⇒ targetCard 未过 ta90 常规筛（enemyUnits=" + w.LogicEnemyUnits + " includeMinions=" + w.LogicIncludeMinions
                        + " includeHero=0 includeRemnants=0 conditionsFilter=" + w.LogicConditionsFilter + "（244=hasArmour：UnitState.Armor>0））⇒ 单例池空 0/0，chosenAbility 110 destroy 无可摧毁目标"
                        + "（原版 GetTargets 返回空表 → PlayAbility 循环 0 次；闸仍 Pass，非 Reject）");
                    return 0;
                }
                // ca110 死因：actingCard=攻击者（unit）且 trigger=50 ⇒ actingCard.isPlayer==IsPlayerTurn() ? 15 CombatDefender : 10 CombatAttacker（同 RunCtlDestroy）。
                int deathType = CtlDestroyDeathType(ctx, attacker, plan.Card, plan.TriggerNumber);
                StructuredUnitAttackR3bLastDestroyDeathTypeForTest = deathType;
                int destroyed = 0;
                for (int i = 0; i < pool.Count; i++)
                    if (CtlDestroyOne(ctx, attacker, deathType, pool[i], by, source)) destroyed++;
                ctx.Log(by + "：" + gatePass + " ⇒ 单例池 " + pool.Count + "/1 = [被攻击者「" + pool[0].Name + "」]（常规筛命中）⇒ chosenAbility 110 destroy 生效 "
                    + destroyed + "/" + pool.Count + " · deathType=" + deathType
                    + "（" + (deathType == UnitDeathType.CombatDefender ? "CombatDefender=15（攻击者在当前回合方）" : (deathType == UnitDeathType.CombatAttacker ? "CombatAttacker=10（攻击者不在当前回合方）" : "非战斗支")) + "）");
                return destroyed;
            }
            if (plan.Ca == 130)
            {
                if (pool.Count == 0)
                {
                    ctx.Log(by + "：" + gatePass + " ⇒ targetCard 未过 ta90 常规筛 ⇒ 单例池空 0/0，chosenAbility 130 stun 无可眩晕目标"
                        + "（原版 GetTargets 返回空表 → PlayAbility 循环 0 次；闸仍 Pass，非 Reject）");
                    return 0;
                }
                int stunned = 0;
                for (int i = 0; i < pool.Count; i++)
                    if (CtlStunOne(ctx, pool[i], by, source)) stunned++;
                ctx.Log(by + "：" + gatePass + " ⇒ 单例池 " + pool.Count + "/1 = [被攻击者「" + pool[0].Name + "」]（常规筛命中）⇒ chosenAbility 130 stun 生效 " + stunned + "/" + pool.Count);
                return stunned;
            }
            ctx.Log(by + "：" + gatePass + " ⇒ chosenAbility " + plan.Ca + " 不在 ta90 载荷闸（110/130）⇒ 0 效果");
            return 0;
        }

        /// <summary>RuleCore trigger50 块入队的队列体（与旧 AttackedOpsDeferred 同口径：EffectChain++ 包住整条结算，finally 还原）。</summary>
        static void StructuredUnitAttackR3bDeferred(BattleContext ctx, StructuredUnitAttackR3bClaim claim, UnitState attacker, UnitState target)
        {
            ctx.EffectChain++;
            try { ExecuteStructuredUnitAttackR3bNow(ctx, claim, attacker, target); }
            finally { ctx.EffectChain--; }
        }

        /// <summary>仅供自检：绕开 DeclareAttack 合法性/真攻击流程，直接走本 owner 的「认领 → 同步执行」探针（Reject 亦返回 true 且 0 效果）。</summary>
        public static bool StructuredUnitAttackR3bExecuteProbeForTest(BattleContext ctx, UnitState receiver, UnitState attacker, UnitState target, out int fired)
        {
            fired = 0;
            StructuredUnitAttackR3bClaim claim;
            if (!StructuredUnitAttackR3bTryClaim(ctx, receiver, attacker, target, out claim)) return false;
            int before = StructuredUnitAttackR3bAppliedTargetsForTest;
            ExecuteStructuredUnitAttackR3bNow(ctx, claim, attacker, target);
            fired = StructuredUnitAttackR3bAppliedTargetsForTest - before;
            return true;
        }
    }
}
