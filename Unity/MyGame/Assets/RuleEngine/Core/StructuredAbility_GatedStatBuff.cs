// StructuredAbility_GatedStatBuff.cs — 会话 479 · W8-R3 · B03-spirit600「带 ability 级闸门的永久 addStats（buffType1）」5 行竖切
//
// 范围（台账 ability_rows_v50.tsv：B03_stat_cost_buff · trigger 600 UseSpiritStone · 未开工待批 5 行 / 5 卡）：
//   ASH83 Autarch      1 石 · ca30 buffOthers · ta10 friendlyUnits=1 includeMinions=1 includeSelf=1 · +1 近战 +1 远程 +1 生命（永久）
//   ASH8  Warlock      1 石 · ca30 buffOthers · ta10 friendlyUnits=1 includeMinions=1 includeSelf=1 · +1 远程 +1 生命（永久）
//   ASH14 Wraithblade  1 石 · ca40 buffSelf    · ta20 self · 护甲 +2（永久）
//   ASH20 Wraithguard  1 石 · ca40 buffSelf    · ta20 self · +2 远程 +2 生命（永久）
//   ASH32 Wraithlord   3 石 · ca40 buffSelf    · ta20 self · +4 近战 +4 远程 +2 生命（永久）
//   逐行核自 live cards_truth.json（会话479 本轮现读，非照抄盘点）：五张都是「整卡单 ability=trigger600 · 单 logic · buffType1 · 无时长旗标」；
//   triggerValue 分别 1/1/1/1/3；abilityContext/priority/randomAbilityChoice/acting/target/board/multiCount 全缺席(=0)；
//   buff 只含 buffType=1 与上列 *Change（valueOptions/randomValueChange/costChange/extrinsic/doNotStack/effectText/enchantment 全空）。
//
// ── 原版语义（与 R2 的 W8-R2 spirit600 同一把闸、同一条路；本文件不另造规则）──────────────────────────────────
//   · 入口：`RuleCore.PlayCard` 部署时 `ResolveSpiritAbility(ctx,p,unit)` → `EffectResolver.SpiritAbilityDeferred` →
//     `ResolveSpiritGroupWithGatedTraitR2`（`StructuredAbility_GatedTrait.cs` 唯一分叉）→ R2 未命中后**唯一一处委派**到本文件
//     `TryExecuteStructuredGatedStatBuffSpirit`。`ResolveSpiritAbilityForced`（ASH52 Cosmic Serpent 免付触发）同走此 wrapper（waived 档）。
//   · 闸：`TruthAbilityGate.Evaluate`（只读）。trigger600 的 `triggerValue` 门槛只在本卡==actingCard 时读（原版 `CardAbility.CanTriggerAbility`）；
//     abilityContext=Play(0) 要求载体在场（IsRightContext）。Pass ⇒ 付费+施加；Reject ⇒ 认领但 0 效果、不扣石、旧 ResolveOps 不跑；
//     Unsupported/未命中/形状漂移 ⇒ 不认领，整个触发落回旧文本路。
//   · 支付：仍走旧路唯一扣款口 `ResolveOne(..., payOnly:true)`（`ResolveOneCore` 付费支：余额/扣款/日志/BroadcastUnitSpiritStone；
//     forced 免付档只记免付+广播）。⛔ 不另写扣石算式；本 owner 不调旧 `ResolveOps`，无任何双跑/双加。
//   · 载荷：原版 `AbilityLogic.PlayAbility` ca30/ca40 → `GetTargets(logic.targetCriteria)` → buffType1 经 `AdjustCardEffect/NewBuffStat`
//     （valueOptions=0、randomValueChange=0、multiplier 空、furtherMultiplier=0 ⇒ 每目标 = truth *Change × 1）→ `BattleManager.AddEffect`
//     → `CardScript.AddEffect case 1`：攻/远/生命上限入 `AddStatMod`（永久）、正生命同时加当前生命、护甲走 `AddKeyword(Armour,n)`。
//     本文件**只复用** B03 波1（`StructuredAbility_StatCostBuff.cs`）已验证的 `ScbResolveTargets` + `ScbApplyAddStats(ctx,target,w1row,fold:1,by)`；
//     不新造第二套数值公式、不写 CostMods、不建 TempBuff（无时长 ⇒ 不经回合末/回合开始到期扫描）。
//       - ca40 buffSelf：原版把 targetCriteria 换成 thisCard、只对载体自己结算 ⇒ 目标=[carrier]（ASH14/ASH20/ASH32）。
//       - ca30 buffOthers + ta10：复用 B02 波3 唯一 ta10 解析器（`ResolveStructuredDamageHealWave3Targets`：逐候选 TargetCriteriaEval.Matches /
//         友方闸 friendlyUnits=1 / includeMinions=1 / includeSelf=1 / includeHero=0 / includeRemnants=0 / PlayOrder 池序 / 无 maxTargets 裁剪）
//         ⇒ 己方在场随从（含载体自己；不含督军/敌方/残骸）（ASH83/ASH8）。chosen 在该解析器里仅 ta30 使用；ca30 ta10 无点定目标。
//
// 形状闸（`TryGetStructuredGatedStatBuffPlan`）：显式 5 行白名单 + 卡型 unit + live truth ability/logic 规范串 == 内嵌快照（canonical 算法 =
//   `StructuredAbility_GatedTrait.cs` 的 GtCanonAbility/GtCanonLogic：字段名排序、0/空省略；快照串由 cards_truth.json 只读实算、与 R2 spirit 五条
//   已实跑快照逐字节同法校验）+ 显式 buffType1/ca-ta/数值/无时长/无 extrinsic/无 valueOptions/无附魔文本/无兄弟载荷。任一漂移 ⇒ 出声一次并拒收（整条回旧路）。
//   ⛔ 不改 truth / 旧 ResolveOps / ApplyAbilityBuff / W1 原表 / R2 原表；不改 R1/R2 断言。计数仅供 Editor 自检，不参与规则。
using System;
using System.Collections.Generic;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        const int GsbPerm = 0;   // 无任何时长旗标（永久 addStats）；仅作快照可读性，执行体不建 TempBuff

        /// <summary>一行白名单：入口/闸/目标/载荷审计快照 + 整条 truth ability 头与 logic 的规范串。</summary>
        sealed class StructuredGatedStatBuffRow
        {
            public string CardId, Name, GateCanon, LogicCanon;
            public int TriggerNumber, TriggerValue, AbilityContext, Ca, Pa, Ta, FriendlyUnits, IncludeMinions, IncludeSelf, Melee, Ranged, Armour, Health;
        }

        sealed class StructuredGatedStatBuffPlan
        {
            public StructuredGatedStatBuffRow Row;
            public CardAbilitiesTruth.AbilityDto Ability;
            public CardAbilitiesTruth.LogicDto Logic;
            /// <summary>复用 W1 `ScbResolveTargets` / `ScbApplyAddStats` 的只读载荷视图（四格增量与本行快照逐项相等）。</summary>
            public StructuredStatCostBuffRow ApplyRow;
            public string CardId;
            public int TriggerNumber, TriggerValue, Ca, Pa, Ta, Melee, Ranged, Armour, Health;
        }

        /// <summary>Editor 只读快照（DATA 断言用）。</summary>
        public sealed class GatedStatBuffSnapshot
        {
            public string CardId, Name, GateCanon, LogicCanon;
            public int TriggerNumber, TriggerValue, AbilityContext, Ca, Pa, Ta, FriendlyUnits, IncludeMinions, IncludeSelf, Melee, Ranged, Armour, Health, Expiry;
        }

        static StructuredGatedStatBuffRow GsbRow(string id, string name, int triggerValue, int ca, int pa, int ta,
                                                 int friendly, int minions, int self, int melee, int ranged, int armour, int health,
                                                 string gateCanon, string logicCanon)
        {
            return new StructuredGatedStatBuffRow
            {
                CardId = id, Name = name, TriggerNumber = TruthAbilityGate.UseSpiritStone, TriggerValue = triggerValue, AbilityContext = 0,
                Ca = ca, Pa = pa, Ta = ta, FriendlyUnits = friendly, IncludeMinions = minions, IncludeSelf = self,
                Melee = melee, Ranged = ranged, Armour = armour, Health = health, GateCanon = gateCanon, LogicCanon = logicCanon,
            };
        }

        /// <summary>
        /// W8-R3 · B03-spirit600 的 5 行白名单（顺序固定；GateCanon/LogicCanon 由 live cards_truth.json 按 GtCanon* 同算法只读实算；⛔ 别手改/通配）。
        /// </summary>
        static readonly StructuredGatedStatBuffRow[] _structuredGatedStatBuffRows =
        {
            GsbRow("ASH83", "Autarch", 1, 30, 0, 10, friendly: 1, minions: 1, self: 1, melee: 1, ranged: 1, armour: 0, health: 1,
                   "trigger=600;triggerValue=1",
                   "buff=buffType=1;healthChange=1;meleeAttackChange=1;rangeAttackChange=1;chosenAbility=30;targetCriteria=friendlyUnits=1;includeMinions=1;includeSelf=1;targetsAffected=10"),
            GsbRow("ASH8", "Warlock", 1, 30, 0, 10, friendly: 1, minions: 1, self: 1, melee: 0, ranged: 1, armour: 0, health: 1,
                   "trigger=600;triggerValue=1",
                   "buff=buffType=1;healthChange=1;rangeAttackChange=1;chosenAbility=30;targetCriteria=friendlyUnits=1;includeMinions=1;includeSelf=1;targetsAffected=10"),
            GsbRow("ASH14", "Wraithblade", 1, 40, 0, 20, friendly: 0, minions: 0, self: 0, melee: 0, ranged: 0, armour: 2, health: 0,
                   "trigger=600;triggerValue=1",
                   "buff=armourChange=2;buffType=1;chosenAbility=40;targetCriteria=targetsAffected=20"),
            GsbRow("ASH20", "Wraithguard", 1, 40, 0, 20, friendly: 0, minions: 0, self: 0, melee: 0, ranged: 2, armour: 0, health: 2,
                   "trigger=600;triggerValue=1",
                   "buff=buffType=1;healthChange=2;rangeAttackChange=2;chosenAbility=40;targetCriteria=targetsAffected=20"),
            GsbRow("ASH32", "Wraithlord", 3, 40, 0, 20, friendly: 0, minions: 0, self: 0, melee: 4, ranged: 4, armour: 0, health: 2,
                   "trigger=600;triggerValue=3",
                   "buff=buffType=1;healthChange=2;meleeAttackChange=4;rangeAttackChange=4;chosenAbility=40;targetCriteria=targetsAffected=20"),
        };

        // ── 独立计数（只给自检；不参与规则；与 R1/R2/W1/B02 计数互不复用）────────────────────────────────
        public static int StructuredGatedStatBuffExecutionsForTest { get; private set; }
        public static int StructuredGatedStatBuffRejectedForTest { get; private set; }
        public static int StructuredGatedStatBuffUnsupportedForTest { get; private set; }
        public static int StructuredGatedStatBuffAppliedTargetsForTest { get; private set; }
        public static void ResetStructuredGatedStatBuffForTest()
        {
            StructuredGatedStatBuffExecutionsForTest = 0;
            StructuredGatedStatBuffRejectedForTest = 0;
            StructuredGatedStatBuffUnsupportedForTest = 0;
            StructuredGatedStatBuffAppliedTargetsForTest = 0;
            _structuredGatedStatBuffDriftNoted.Clear();
        }
        public static int StructuredGatedStatBuffCountForTest { get { return _structuredGatedStatBuffRows.Length; } }
        public static string[] StructuredGatedStatBuffIdsForTest()
        {
            var ids = new string[_structuredGatedStatBuffRows.Length];
            for (int i = 0; i < ids.Length; i++) ids[i] = _structuredGatedStatBuffRows[i].CardId;
            return ids;
        }
        public static GatedStatBuffSnapshot[] StructuredGatedStatBuffSnapshotsForTest()
        {
            var a = new GatedStatBuffSnapshot[_structuredGatedStatBuffRows.Length];
            for (int i = 0; i < a.Length; i++)
            {
                var w = _structuredGatedStatBuffRows[i];
                a[i] = new GatedStatBuffSnapshot
                {
                    CardId = w.CardId, Name = w.Name, TriggerNumber = w.TriggerNumber, TriggerValue = w.TriggerValue, AbilityContext = w.AbilityContext,
                    Ca = w.Ca, Pa = w.Pa, Ta = w.Ta, FriendlyUnits = w.FriendlyUnits, IncludeMinions = w.IncludeMinions, IncludeSelf = w.IncludeSelf,
                    Melee = w.Melee, Ranged = w.Ranged, Armour = w.Armour, Health = w.Health, Expiry = GsbPerm,
                    GateCanon = w.GateCanon, LogicCanon = w.LogicCanon,
                };
            }
            return a;
        }

        static StructuredGatedStatBuffRow FindStructuredGatedStatBuffRow(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < _structuredGatedStatBuffRows.Length; i++)
                if (string.Equals(_structuredGatedStatBuffRows[i].CardId, id, StringComparison.Ordinal)) return _structuredGatedStatBuffRows[i];
            return null;
        }

        /// <summary>仅供自检：truth 规范串直接暴露给 DATA 断言对账（与 R2 的 GtCanon* 同一实现）。</summary>
        public static string StructuredGatedStatBuffGateCanonForTest(CardAbilitiesTruth.AbilityDto ab) { return GtCanonAbility(ab); }
        public static string StructuredGatedStatBuffLogicCanonForTest(CardAbilitiesTruth.LogicDto lg) { return GtCanonLogic(lg); }

        static readonly HashSet<string> _structuredGatedStatBuffDriftNoted = new HashSet<string>(StringComparer.Ordinal);

        static void NoteStructuredGatedStatBuffDrift(string cardId, string why)
        {
            if (string.IsNullOrEmpty(cardId) || !_structuredGatedStatBuffDriftNoted.Add(cardId)) return;
            UnityEngine.Debug.LogWarning("[B479-GSB] 白名单卡「" + cardId + "」的 truth/入口形状与审计快照不符（" + why
                + "）⇒ 本卡整条回落旧路（⛔ 不半执行、不猜）。");
        }

        /// <summary>boardCriteria 语义为空（含 playerTurn/countOptions/triggerIf/referenceValue/countCriteria；TruthCriteriaAbsent 不看这四个闸头字段，这里另判）。</summary>
        static bool GsbBoardAbsent(CardAbilitiesTruth.CriteriaDto bc)
        {
            if (bc == null) return true;
            if (bc.playerTurn != 0 || bc.countOptions != 0 || bc.triggerIf != 0 || bc.referenceValue != 0) return false;
            if (!TruthCriteriaAbsent(bc)) return false;
            if (bc.countCriteria != null && !TruthCriteriaAbsent(bc.countCriteria.ToCriteriaDto())) return false;
            return true;
        }

        /// <summary>
        /// 严格形状闸：白名单卡 + unit + live truth 整行规范串 == 快照 + 显式纯 buffType1 固定永久 addStats 形状 + ca/ta 自证。
        /// 非白名单（不查 truth、不出声）或任一漂移（出声一次）⇒ false（整条回旧路）。只读、不触计数。
        /// </summary>
        static bool TryGetStructuredGatedStatBuffPlan(CardDef card, out StructuredGatedStatBuffPlan plan)
        {
            plan = null;
            if (card == null || string.IsNullOrEmpty(card.Id)) return false;
            var w = FindStructuredGatedStatBuffRow(card.Id);
            if (w == null) return false;

            // ① 白名单行自洽（防表被误改）
            if (w.TriggerNumber != TruthAbilityGate.UseSpiritStone || w.TriggerValue <= 0 || w.AbilityContext != 0)
            { NoteStructuredGatedStatBuffDrift(card.Id, "白名单入口形状非法（应为 trigger600/triggerValue>0/abilityContext0）"); return false; }
            if (!string.Equals(card.Type, "unit", StringComparison.OrdinalIgnoreCase))
            { NoteStructuredGatedStatBuffDrift(card.Id, "入口卡型应为 unit，实为 " + card.Type); return false; }
            if (w.Melee < 0 || w.Ranged < 0 || w.Armour < 0 || w.Health < 0 || (w.Melee == 0 && w.Ranged == 0 && w.Armour == 0 && w.Health == 0))
            { NoteStructuredGatedStatBuffDrift(card.Id, "白名单 addStats 四格非法（负值或全 0）"); return false; }
            if (w.Ca == 40)
            {
                if (w.Ta != 20 || w.FriendlyUnits != 0 || w.IncludeMinions != 0 || w.IncludeSelf != 0 || w.Pa != 0)
                { NoteStructuredGatedStatBuffDrift(card.Id, "ca40 行只认 ta20 self / 无目标筛选 / pa0"); return false; }
            }
            else if (w.Ca == 30)
            {
                if (w.Ta != 10 || w.FriendlyUnits != 1 || w.IncludeMinions != 1 || w.IncludeSelf != 1 || w.Pa != 0)
                { NoteStructuredGatedStatBuffDrift(card.Id, "ca30 行只认 ta10 friendlyUnits1/includeMinions1/includeSelf1 / pa0"); return false; }
            }
            else { NoteStructuredGatedStatBuffDrift(card.Id, "白名单 ca 非 30/40"); return false; }

            // ② live truth：整行规范快照（任何闸头/目标/载荷字段增删改都逃不过）
            var tc = CardAbilitiesTruth.Find(card.Id);
            if (tc == null || tc.abilities == null || tc.abilities.Length != 1)
            { NoteStructuredGatedStatBuffDrift(card.Id, "truth 缺卡 / abilities 不唯一"); return false; }
            var ab = tc.abilities[0];
            if (ab == null) { NoteStructuredGatedStatBuffDrift(card.Id, "ability[0] 空"); return false; }
            if (ab.trigger != w.TriggerNumber || ab.triggerValue != w.TriggerValue || ab.priority != 0 || ab.abilityContext != w.AbilityContext || ab.randomAbilityChoice != 0)
            { NoteStructuredGatedStatBuffDrift(card.Id, "trigger/triggerValue/priority/abilityContext/randomAbilityChoice 与快照不符 trig=" + ab.trigger + " tv=" + ab.triggerValue + " prio=" + ab.priority + " ctx=" + ab.abilityContext + " rac=" + ab.randomAbilityChoice); return false; }
            if (!TruthCriteriaAbsent(ab.actingCardCriteria) || !TruthCriteriaAbsent(ab.targetCriteria) || !TruthCriteriaAbsent(ab.multiCountCriteria) || !GsbBoardAbsent(ab.boardCriteria))
            { NoteStructuredGatedStatBuffDrift(card.Id, "ability 级 criteria（acting/target/board/multiCount）非空：带闸条件的行不归本表"); return false; }
            if (ab.logic == null || ab.logic.Length != 1) { NoteStructuredGatedStatBuffDrift(card.Id, "logic 行数≠1"); return false; }
            var lg = ab.logic[0];
            if (lg == null) { NoteStructuredGatedStatBuffDrift(card.Id, "logic[0] 空"); return false; }
            if (lg.chosenAbility != w.Ca || lg.playersAffected != w.Pa)
            { NoteStructuredGatedStatBuffDrift(card.Id, "ca/pa 与快照不符 ca=" + lg.chosenAbility + " pa=" + lg.playersAffected); return false; }
            string gc = GtCanonAbility(ab), lc = GtCanonLogic(lg);
            if (!string.Equals(gc, w.GateCanon, StringComparison.Ordinal))
            { NoteStructuredGatedStatBuffDrift(card.Id, "ability 级字段规范快照漂移 live=[" + (gc ?? "null") + "]"); return false; }
            if (!string.Equals(lc, w.LogicCanon, StringComparison.Ordinal))
            { NoteStructuredGatedStatBuffDrift(card.Id, "logic 规范快照漂移 live=[" + (lc ?? "null") + "]"); return false; }

            // ③ 显式形状（canonical 已覆盖；逐项写明语义，防 canonical 将来被改坏）
            if (lg.furtherMultiplier != 0 || lg.chanceOfHappening != 0 || lg.checkIfCasterInPlay != 0 || !TruthCriteriaAbsent(lg.multiplier))
            { NoteStructuredGatedStatBuffDrift(card.Id, "fm/chance/checkIfCasterInPlay/multiplier 非空（动态倍率不归本表）"); return false; }
            if (!PilotTruthDamageNeutral(lg.damage) || !PilotTruthHealNeutral(lg.heal) || !PilotTruthHandBuffNeutral(lg.handBuff)
                || !PilotTruthManaNeutral(lg.manaBuff) || !PilotTruthSummonNeutral(lg.summon))
            { NoteStructuredGatedStatBuffDrift(card.Id, "夹带非本族载荷（damage/heal/handBuff/manaBuff/summon）"); return false; }
            var b = lg.buff;
            if (b == null || b.buffType != 1) { NoteStructuredGatedStatBuffDrift(card.Id, "buff 空 / buffType≠1（本表只做 addStats）"); return false; }
            if (b.meleeAttackChange != w.Melee || b.rangeAttackChange != w.Ranged || b.armourChange != w.Armour || b.healthChange != w.Health)
            { NoteStructuredGatedStatBuffDrift(card.Id, "addStats 四格增量与快照不一致（m=" + b.meleeAttackChange + " r=" + b.rangeAttackChange + " a=" + b.armourChange + " h=" + b.healthChange + "）"); return false; }
            if (b.costChange != 0 || b.costValueOptions != 0 || b.meleeAttackValueOptions != 0 || b.rangeAttackValueOptions != 0 || b.armourValueOptions != 0 || b.healthValueOptions != 0
                || b.randomValueChange != 0) { NoteStructuredGatedStatBuffDrift(card.Id, "valueOptions/randomValueChange/costChange 非零（动态值或费用臂不归本表）"); return false; }
            if (b.untilEndOfTurn != 0 || b.untilPlayerTurnStart != 0 || b.untilEnemyTurnStart != 0 || b.untilFollowingPlayerTurnStart != 0 || b.untilNextAttack != 0)
            { NoteStructuredGatedStatBuffDrift(card.Id, "带 until* 时长旗标（本表只认无时长永久 addStats）"); return false; }
            if (b.extrinsic != 0 || b.extrinsicVariable != 0) { NoteStructuredGatedStatBuffDrift(card.Id, "extrinsic/extrinsicVariable 非零（while-in-play 光环不归本表）"); return false; }
            if (b.doNotStack != 0 || b.markOfChaosType != 0 || b.permanentBuff != 0 || b.trait != 0 || b.traitValue != 0 || b.newRace != 0
                || b.daemonHostType != 0 || b.mutationType != 0 || b.triggerEnchantAnim != 0)
            { NoteStructuredGatedStatBuffDrift(card.Id, "doNotStack/markOfChaos/permanentBuff/trait/newRace/daemonHost/mutation/triggerEnchantAnim 非零（特殊分类不归本表）"); return false; }
            if (!string.IsNullOrEmpty(b.effectName) || !string.IsNullOrEmpty(b.effectText)
                || (b.enchantment != null && (b.enchantment.m_FileID != 0 || b.enchantment.m_PathID != 0)))
            { NoteStructuredGatedStatBuffDrift(card.Id, "buff 引用附魔/自定义文本非空"); return false; }

            // ④ 目标 criteria 逐格等于审计快照（复用 W1 的 36 格 + 两数组全量比对；本案只有两形：ta20 self 或 ta10 己方随从含自己）
            var applyRow = new StructuredStatCostBuffRow
            {
                CardId = w.CardId, TriggerNumber = w.TriggerNumber, Keyword = null, Ca = w.Ca, Pa = w.Pa,
                Melee = w.Melee, Ranged = w.Ranged, Armour = w.Armour, Health = w.Health,
                Ta = w.Ta, FriendlyUnits = w.FriendlyUnits, EnemyUnits = 0, IncludeHero = 0,
                IncludeMinions = w.IncludeMinions, IncludeSelf = w.IncludeSelf, KeywordFilter = 0, TraitsFilter = 0,
            };
            if (!ScbCriteriaMatchesRow(lg.targetCriteria, applyRow))
            { NoteStructuredGatedStatBuffDrift(card.Id, "logic.targetCriteria 与快照不一致（只认 ca40 ta20 self 或 ca30 ta10 friendly/minions/includeSelf）"); return false; }

            plan = new StructuredGatedStatBuffPlan
            {
                Row = w, Ability = ab, Logic = lg, ApplyRow = applyRow, CardId = card.Id,
                TriggerNumber = w.TriggerNumber, TriggerValue = w.TriggerValue, Ca = w.Ca, Pa = w.Pa, Ta = w.Ta,
                Melee = w.Melee, Ranged = w.Ranged, Armour = w.Armour, Health = w.Health,
            };
            return true;
        }

        /// <summary>仅供自检：静态形状闸（不看闸门结果、不触计数）。</summary>
        public static bool StructuredGatedStatBuffOwnsSpiritForTest(CardDef card)
        {
            StructuredGatedStatBuffPlan p;
            return TryGetStructuredGatedStatBuffPlan(card, out p);
        }

        static string GsbBy(StructuredGatedStatBuffPlan plan, string tag)
        {
            return "结构化W8R3-GSB·" + plan.CardId + "·" + tag;
        }

        static string GsbSigned(int v) { return v.ToString("+#;-#;0"); }

        /// <summary>
        /// 生产唯一入口（由 `ResolveSpiritGroupWithGatedTraitR2` 在 R2 spirit600 未命中处委派）。
        /// 返回 false = 非本表/形状漂移/闸判不了/旧付费前缀对不上 ⇒ 不认领（调用方落回旧 ResolveGroupUnderScratchSink）；
        /// 返回 true = 本 owner 已处理本次 spirit600：Reject ⇒ activated=false、不扣石、不施加；Pass ⇒ 走旧支付口扣石（或 forced 免付），
        /// 并按 truth 目标落永久 addStats；activated=paid（与 R2 spirit600 同一契约，供 SpiritAbilityDeferred 发 UseSpiritStone 触发拍）。
        /// </summary>
        internal static bool TryExecuteStructuredGatedStatBuffSpirit(BattleContext ctx, int owner, UnitState unit, IReadOnlyList<EffectOp> ops, out bool activated, out BattleEvent scratch)
        {
            activated = false; scratch = new BattleEvent();
            if (ctx == null || unit == null || unit.Card == null || owner < 0 || owner > 1) return false;
            StructuredGatedStatBuffPlan plan;
            if (!TryGetStructuredGatedStatBuffPlan(unit.Card, out plan)) return false;
            var w = plan.Row;

            // 付款原语仍是旧正文那条付费前缀 op（CostKind=spirit、Cost=triggerValue）；拿不到/对不上 ⇒ 不认领（不猜、不另造算法）。
            EffectOp payOp = null;
            if (ops != null) for (int i = 0; i < ops.Count; i++) { var o = ops[i]; if (o != null && o.Cost > 0 && !o.CostShared) { payOp = o; break; } }
            if (payOp == null || EffectText.CostKindOf(payOp.CostKind) != "spirit" || payOp.Cost != w.TriggerValue)
            {
                StructuredGatedStatBuffUnsupportedForTest++;
                ctx.Log("结构化W8R3-GSB·" + plan.CardId + "·spirit600：旧付费前缀缺失/不是 spirit/数额≠triggerValue(" + w.TriggerValue + ") ⇒ 不认领，回旧路");
                return false;
            }

            bool waived = ctx.SuppressCostDepth > 0;   // ResolveSpiritAbilityForced（ASH52 等）：原版触发路径不查余额不扣石；acting≠this ⇒ 门槛不读
            int fo, slot;
            if (!FindSlot(ctx, unit, out fo, out slot)) slot = -1;
            var trig = new TruthAbilityTriggerContext
            {
                TriggerNumber = w.TriggerNumber, Keyword = "spirit", OwnerSeat = owner, Slot = slot,
                ActingCard = waived ? null : unit, TargetCard = unit,
                CurrentSpiritStone = ctx.Players[owner].SpiritStones,
            };
            var g = TruthAbilityGate.Evaluate(ctx, unit, plan.Ability, trig);
            string by = GsbBy(plan, "spirit600");
            if (g == null || !g.Decidable)
            {
                StructuredGatedStatBuffUnsupportedForTest++;
                ctx.Log(by + "：ability 闸判不了（" + (g != null ? g.Reason : "gate null") + "）⇒ 本 owner 不认领，整条交回旧路");
                return false;
            }
            StructuredGatedStatBuffExecutionsForTest++;
            if (g.Verdict == GateVerdict.Reject)
            {
                StructuredGatedStatBuffRejectedForTest++;
                ctx.Log(by + "：ability 闸拒绝（" + g.Reason + "；读字段 " + string.Join(",", g.FieldsRead) + "）⇒ 不扣灵魂石、不施加；旧路亦不跑");
                return true;
            }

            // Pass：支付走原版唯一扣款口 ResolveOneCore 的 payOnly 支（普通路：SpiritStones -= Cost + BroadcastUnitSpiritStone；forced 免付档：只记免付+广播）。
            // 余额门槛已由 TruthAbilityGate 按 truth.triggerValue 判过；这里若仍付不成（理论不可达）⇒ 认领但 activated=false、0 效果（不半执行）。
            var unpaid = new List<string>();
            bool paid = ResolveOne(ctx, owner, unit, "灵魂石能力", payOp, null, unpaid, payOnly: true);
            if (!paid)
            {
                ctx.Log(by + "：闸通过但旧付费前缀未能支付 ⇒ 0 效果（不半执行）");
                return true;
            }

            // 目标解算：复用 W1 的 ScbResolveTargets（ca40 → [carrier]；ca30 ta10 → B02 波3 唯一 ta10 解析器，carrier=unit 供 includeSelf 判定）。
            var scbPlan = new StructuredStatCostBuffPlan
            {
                Row = plan.ApplyRow, Logic = plan.Logic, CardId = plan.CardId, TriggerNumber = w.TriggerNumber, Ca = w.Ca, Keyword = null, TacticLane = false,
            };
            var targets = ScbResolveTargets(ctx, owner, unit, null, scbPlan);
            if (targets == null)
            {
                ctx.Log(by + "：truth 目标解算判不了 ⇒ 已付费但不施加（⛔ 不半执行）");
                activated = paid;
                return true;
            }

            // 落状态：复用 W1 ScbApplyAddStats（buffType1 永久固定值：AddStatMod attack/ranged/health + 正生命同加当前生命 + Armour 走 AddKeyword）。
            // scratch 目标写回与 R2 spirit600 同口径（SpiritAbilityDeferred 把返回的 scratch 三位组抄进 UseSpiritStone 触发拍）。
            int hit = 0;
            ResolveWithTriggerTargetSink(ctx, scratch, () =>
            {
                for (int i = 0; i < targets.Count; i++)
                    if (ScbApplyAddStats(ctx, targets[i], plan.ApplyRow, 1, by)) hit++;
                if (hit > 0) NoteTriggerTargetSink(ctx, targets);
            });
            StructuredGatedStatBuffAppliedTargetsForTest += hit;
            activated = paid;
            var names = new List<string>(targets.Count);
            for (int i = 0; i < targets.Count; i++) if (targets[i] != null) names.Add(targets[i].Name ?? "?");
            ctx.Log(by + "：trigger " + w.TriggerNumber + " · triggerValue=" + w.TriggerValue + " 灵魂石门槛通过并已支付" + (waived ? "（免付档）" : "")
                + " ⇒ chosenAbility " + w.Ca + "（" + (w.Ca == 40 ? "buffSelf→carrier" : "buffOthers→truth ta10 己方随从含自己") + "）· addStats(1) 固定永久值 近战 "
                + GsbSigned(w.Melee) + " · 远程 " + GsbSigned(w.Ranged) + " · 护甲 " + GsbSigned(w.Armour) + " · 生命 " + GsbSigned(w.Health)
                + "（fold=1：无 multiplier/furtherMultiplier/valueOptions/随机/时长/extrinsic）⇒ 命中 " + hit + "/" + targets.Count + " [" + string.Join(",", names.ToArray())
                + "]（W8-R3 B03-spirit600 灵魂石 owner；旧正文不跑）");
            return true;
        }
    }
}
