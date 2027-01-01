// StructuredAbility_AtomComposer_LineC_PaidRows.cs — 会话506 · 线 C「付费触发帧」行侧三件套：ta20/ca40 自身适配器 + ca40 buffSelf 行原子（AddStats bt1 / AddTrait bt3）
//
// ── 范围（只在 LineC 槽注册；⛔ 不改 Builtin* / V23 / AtomEngine / truth / 旧 lane；不按卡号白名单）──────────────────────────
//   原版第一权威（d:/2/tools/decomp_full/，只读；详细锚点见报告）：
//     · AbilityLogic__PlayAbility.c ca40(buffSelf) 支：把 targetCriteria 换成 thisCard 自己 → 只对载体自己施加 buffEffect（AddEffect）；
//       GetTargets ta20(AutoSelf)（AbilityLogic__GetTargets.c:184-191 池=[thisCard]）⇒ 本文件 LineCTa20Ca40SelfAdapter 把 ThisCard=载体，
//       经共享契约 ResolveUnitTargets（RuleCore.TargetContracts.cs:849-850）返回 [载体]；不筛、不裁、不掷骰。
//     · CardScript__AddEffect.c case 1（buffType1 addStats）：永久固定值 → 唯一原语 ScbApplyAddStats（攻/远/生命上限入 AddStatMod、正生命同加当前生命、护甲走 AddKeyword）；
//       限时 EOT/PTS → 唯一原语 TsbApplyAddStats。case 3（buffType3 addTrait）：已映射 trait（TbTraitKeyOfNumber）数值词/存在词 → 唯一原语 TbApplyTrait（永久 / EOT / PTS 到期由原语自带）。
//     · 本行其它载荷块（damage / summon / heal / handBuff / manaBuff）ca40 不读 = 休眠残键：⛔ 绝不施加、⛔ ExecuteRow 不读 row.Dormant；
//       只做「严格封闭残形」闸并记入载荷/row.Dormant 供日志与投影（已核残形见 LineCPaidDormantResiduesWhy）。
//
// ── 形状（全部取自 truth 字段，不认卡号）────────────────────────────────────────────────────────────────────────────
//   · LineCTa20Ca40SelfAdapter（Shape="ta20_ca40_self"）：只认 chosenAbility==40 且 targetCriteria 为已核 ta20 形
//       {裸 targetsAffected=20} 或 {targetsAffected=20, friendlyUnits=1, includeMinions=1, includeSelf=1}；其余 36 格/闸头标量/两引用表须严格中性。
//       只绑 ca40 行 ⇒ 内置 trigger0_tactic 对既有战术的认领面逐字不变（truth 扫描：无一条 trigger0 单 ability 战术含 ca40 行）。
//   · LineCBuffSelfStatsHandler（Kind="LineC.BuffSelfStats"）：chosenAbility==40 · buff.buffType==1 · 入参修饰/倍率全中性 ·
//       AtomRowComposerDecodeAddStats（固定 vo0 非负且至少一项>0、无 trait/cost/random/旗标/附魔/文本、时限 永久/EOT/PTS）·
//       目标适配器=ta20_ca40_self。bt1 以外 buffType 返回 NotMine（让给 Trait handler / 其它）。
//   · LineCBuffSelfTraitHandler（Kind="LineC.BuffSelfTrait"）：chosenAbility==40 · buff.buffType==3 · 入参修饰/倍率全中性 ·
//       AtomRowComposerDecodeAddTrait（trait 已映射、数值词 tv>0 / 存在词 tv==0、旗标/动态值/cost/random 全 0、时限 永久/EOT/PTS；
//       bt3 内的 melee/range/armour/health 增量按原版 case3 是休眠残键，只收非负常数并只入 row.Dormant）· 目标适配器=ta20_ca40_self。
//   · 休眠残键封闭形（LineCPaidDormantResiduesWhy；Stats/Trait 共用）：damage 中性，或固定正等值 Normal vo0（SOR38 残形）；
//       summon 中性，或默认落位（isForEnemy/createAtPos/moveToPos/summonAllTargets/chooseCardInPlay/keepEffects/shouldRemoveFromCemetery 全 0）
//       且 unitsToSummon 为非空 id 列表（SOR9 残形）；heal / handBuff / manaBuff 只收严格中性（本批无已核非中性残例）。
//       任一不合 ⇒ Rejected ⇒ 帧解码失败 ⇒ NotMine 回旧路（⛔ 不半执行）。
// =====================================================================================================================
using System;
using System.Collections.Generic;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        internal const string LineCPaidShapeTa20Ca40Self = "ta20_ca40_self";
        internal const string LineCPaidKindBuffSelfStats = "LineC.BuffSelfStats";
        internal const string LineCPaidKindBuffSelfTrait = "LineC.BuffSelfTrait";

        // ── 线 C 私有载荷（只读值，不写回 truth/CardDef；Dormant* 字段只作日志/诊断，⛔ ExecuteRow 不施加它们）──────────────
        sealed class LineCBuffSelfStatsPayload : AtomRowPayload
        {
            internal int Melee, Ranged, Armour, Health, Expiry;             // Expiry: TbPerm(0) / TbUntilEndOfTurn(1) / TbUntilPlayerTurnStart(2)
            internal int DormantDamage, DormantSummonCount;                 // 仅记录（同 ability 行内 ca40 不读的残块）；⛔ 不施加
            internal StructuredStatCostBuffRow StatRow;                     // 永久 → ScbApplyAddStats
            internal StructuredTimedStatBuffRow TimedRow;                   // EOT/PTS → TsbApplyAddStats
        }

        sealed class LineCBuffSelfTraitPayload : AtomRowPayload
        {
            internal int TraitNumber, TraitValue, Expiry;
            internal string TraitKey;
            internal int DormantMelee, DormantRanged, DormantArmour, DormantHealth;   // bt3 内部属性增量残键（只入闸/投影，⛔ 不施加）
            internal int DormantDamage, DormantSummonCount;                           // 同行兄弟块残键（只记录，⛔ 不施加）
            internal StructuredTraitBuffRow TraitRow;                                 // → TbApplyTrait
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  线 C 目标适配器 · ta20_ca40_self（ca40 buffSelf：只对载体自己）
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        internal sealed class LineCTa20Ca40SelfAdapter : AtomUnitTargetAdapterBase
        {
            internal static readonly LineCTa20Ca40SelfAdapter Instance = new LineCTa20Ca40SelfAdapter();
            LineCTa20Ca40SelfAdapter() { }

            internal override string Shape { get { return LineCPaidShapeTa20Ca40Self; } }

            /// <summary>只认 chosenAbility==40（ca40 buffSelf）且 targetCriteria 严格属两条已核 ta20 形之一的行；其它一律 NotMine。</summary>
            internal override bool TryClassify(CardAbilitiesTruth.CardDto tc, int abilityIndex, int logicIndex, CardAbilitiesTruth.LogicDto lg, out AtomRowTargetSpec spec, out string why)
            {
                spec = null; why = null;
                if (lg == null || lg.chosenAbility != 40) return false;
                string cw = LineCPaidTa20Ca40CriteriaWhy(lg.targetCriteria);
                if (cw != null) { why = cw; return false; }
                spec = AtomRowTargetSpec.FromCriteria(LineCPaidShapeTa20Ca40Self, AtomRowTargetSubject.Unit, lg.targetCriteria);
                return true;
            }

            /// <summary>ta20 直接档：ThisCard = 载体（线 C runner 的约定：把「本次触发/在场的该单位」经 rc.Chosen 传入本适配器）。
            /// 交给共享契约 ResolveUnitTargets（ta20 → Ok [ThisCard]；不筛不裁不掷骰），⛔ 不另写平行解算器。</summary>
            internal override UnitTargetRequest BuildRequest(AtomRowTargetResolveContext rc)
            {
                return new UnitTargetRequest
                {
                    Ctx = rc != null ? rc.Ctx : null,
                    CasterSeat = rc != null ? rc.Owner : -1,
                    ThisCard = rc != null ? rc.Chosen : null,
                    ActingCard = rc != null ? rc.Chosen : null,
                    Chosen = null,
                    CriteriaRow = rc != null && rc.Step != null && rc.Step.Logic != null ? rc.Step.Logic.targetCriteria : null,
                    Role = rc != null ? rc.Role : TargetPayloadRole.Buff,
                    CommitRandom = rc != null && rc.CommitRandom,
                };
            }
        }

        /// <summary>ta20 + ca40 buffSelf 的已核封闭 criteria 形：返回 null=可交契约；非 null=不属本适配器（NotMine）。</summary>
        internal static string LineCPaidTa20Ca40CriteriaWhy(CardAbilitiesTruth.CriteriaDto c)
        {
            if (c == null) return "targetCriteria 缺席";
            if (c.targetsAffected != 20) return "targetsAffected=" + c.targetsAffected + "≠20";
            // 已核两形：① 裸 ta20（{targetsAffected:20}）；② friendlyUnits=includeMinions=includeSelf=1（ASH12/24/34 的 truth 写法；ca40 仍只对载体自己）。
            bool bare = c.friendlyUnits == 0 && c.includeMinions == 0 && c.includeSelf == 0;
            bool selfPool = c.friendlyUnits == 1 && c.includeMinions == 1 && c.includeSelf == 1;
            if (!bare && !selfPool) return "ta20 附加旗标不在已核封闭形 {裸 ta20, friendlyUnits=includeMinions=includeSelf=1}（实得 friendly=" + c.friendlyUnits + " includeMinions=" + c.includeMinions + " includeSelf=" + c.includeSelf + "）";
            if (c.enemyUnits != 0 || c.includeHero != 0 || c.includeSpells != 0 || c.includeWhispers != 0 || c.includeWeapons != 0 || c.includeRemnants != 0 || c.includeHeroParts != 0)
                return "ta20 夹带其它池旗标（enemyUnits/includeHero/includeSpells/includeWhispers/includeWeapons/includeRemnants/includeHeroParts）";
            if (c.excludeNotSelf != 0 || c.excludeSimilarCards != 0 || c.excludeTargetted != 0 || c.excludeFriendlyHero != 0 || c.excludeEnemyHero != 0) return "ta20 夹带排除旗标";
            if (c.chosenArmy != 0 || c.armyFilter != 0 || c.keywordFilter != 0 || c.excludeRace != 0 || c.traitsFilter != 0) return "ta20 夹带阵营/关键词/特性筛选";
            if (c.conditionsFilter != 0 || c.excludeCondition != 0) return "ta20 夹带条件筛选";
            if (c.excludeTrait != 0) return "ta20 夹带 excludeTrait";
            if (c.maxTargets != 0 || c.targetSelectMethod != 0) return "ta20 夹带裁剪（maxTargets/targetSelectMethod）";
            if (c.attackFilter != 0 || c.attackFilterOption != 0 || c.currentHealthFilter != 0 || c.currentHealthFilterOption != 0 || c.manaCostFilter != 0 || c.manaCostFilterOption != 0 || c.rarityFilter != 0 || c.rarityFilterOption != 0)
                return "ta20 夹带数值筛选四组";
            if (c.spellType != 0 || c.selectFromChooseResolution != 0) return "ta20 夹带 spellType/selectFromChooseResolution";
            if (c.filterSpecificCards != null && c.filterSpecificCards.Length > 0) return "ta20 夹带 filterSpecificCards";
            if (c.excludeEnchantments != null && c.excludeEnchantments.Length > 0) return "ta20 夹带 excludeEnchantments";
            if (c.playerTurn != 0 || c.countOptions != 0 || c.triggerIf != 0 || c.referenceValue != 0) return "ta20 夹带 BoardCriteria 标量";
            if (c.countCriteria != null && !TruthCriteriaAbsent(c.countCriteria.ToCriteriaDto())) return "ta20 夹带非中性 countCriteria";
            return null;
        }

        // ── 共用严格闸 ───────────────────────────────────────────────────────────────────────────────────
        /// <summary>行级入参修饰/倍率严格中性（ca40 buffSelf 固定原语路径只收无闸形）。返回 null=中性。</summary>
        internal static string LineCPaidRowModifiersWhy(AtomRowComposerRowPlan row)
        {
            if (row == null || row.Logic == null) return "行/Logic 为空";
            var lg = row.Logic;
            if (lg.playersAffected != 0) return "playersAffected=" + lg.playersAffected + "≠0";
            if (row.Modifiers == null || !row.Modifiers.IsNeutral)
                return "修饰非中性（playersAffected=" + lg.playersAffected + " furtherMultiplier=" + lg.furtherMultiplier + " chanceOfHappening=" + lg.chanceOfHappening + " checkIfCasterInPlay=" + lg.checkIfCasterInPlay + "）";
            if (!AtomRowComposerCriteriaStrictNeutral(lg.multiplier)) return "multiplier 非严格缺席（动态数量/倍率不归本帧）";
            return null;
        }

        /// <summary>ca40 行内 ca40 不读的兄弟载荷块（休眠残键）封闭形闸：返回 null=在已核封闭形内（dormantDamage/dormantSummonCount 仅供记录）；
        /// 非 null=残形不在封闭集 ⇒ handler Rejected ⇒ 整帧 NotMine 回旧路。⛔ 本函数只读不施加。</summary>
        internal static string LineCPaidDormantResiduesWhy(CardAbilitiesTruth.LogicDto lg, out int dormantDamage, out int dormantSummonCount)
        {
            dormantDamage = 0; dormantSummonCount = 0;
            if (lg == null) return "Logic 为空";
            // ① damage：ca40 不读伤害。中性；或已核固定正等值 Normal vo0（SOR38 truth 残键 {4..4,type0,vo0}）。
            var d = lg.damage;
            if (!PilotTruthDamageNeutral(d))
            {
                if (d == null) return "休眠 damage 对象为空";
                if (d.valueOptions != 0 || d.damageType != 0 || d.minDamage <= 0 || d.minDamage != d.maxDamage)
                    return "休眠 damage 残键不在封闭残形（只收固定正等值 Normal vo0；实得 min=" + d.minDamage + " max=" + d.maxDamage + " type=" + d.damageType + " vo=" + d.valueOptions + "）";
                dormantDamage = d.minDamage;
            }
            // ② heal：本批无已核非中性残例 ⇒ 只收严格中性。
            if (!PilotTruthHealNeutral(lg.heal)) return "休眠 heal 非中性（本帧只收中性残形）";
            // ③ handBuff / manaBuff：无已核非中性残例 ⇒ 只收严格中性（handBuff 用线 C 的严格版本：含 targetCriteria 标量）。
            if (!AtomRowComposerHandBuffNeutral(lg.handBuff)) return "休眠 handBuff 非中性（本帧只收中性残形）";
            if (!PilotTruthManaNeutral(lg.manaBuff)) return "休眠 manaBuff 非中性（本帧只收中性残形）";
            // ④ summon：ca40 不读召唤。中性；或已核默认落位名单残形（SOR9 truth 残键 {unitsToSummon:["4d34…"]}，其余落位旗标全缺省）。
            var sm = lg.summon;
            if (!PilotTruthSummonNeutral(sm))
            {
                if (sm == null) return "休眠 summon 对象为空";
                if (sm.isForEnemy != 0 || sm.createAtPos != 0 || sm.moveToPos != 0 || sm.summonAllTargets != 0 || sm.chooseCardInPlay != 0 || sm.keepEffects != 0 || sm.shouldRemoveFromCemetery != 0)
                    return "休眠 summon 残键不在封闭残形（只收默认落位：isForEnemy/createAtPos/moveToPos/summonAllTargets/chooseCardInPlay/keepEffects/shouldRemoveFromCemetery 全 0）";
                if (sm.unitsToSummon == null || sm.unitsToSummon.Length == 0) return "休眠 summon 残形缺 unitsToSummon 名单";
                for (int i = 0; i < sm.unitsToSummon.Length; i++)
                    if (string.IsNullOrEmpty(sm.unitsToSummon[i])) return "休眠 summon 残形 unitsToSummon[" + i + "] 为空";
                dormantSummonCount = sm.unitsToSummon.Length;
            }
            return null;
        }

        /// <summary>行目标必须是线 C 的 ta20_ca40_self 单位目标规格；否则返回原因。</summary>
        static string LineCPaidSelfTargetWhy(AtomRowComposerRowPlan row, AtomRowTargetSpec t, out CardAbilitiesTruth.CriteriaDto c)
        {
            c = null;
            if (t == null || t.Subject != AtomRowTargetSubject.Unit || t.Ta != 20 || !string.Equals(t.Shape, LineCPaidShapeTa20Ca40Self, StringComparison.Ordinal))
                return "ca40 buffSelf 只收 ta20_ca40_self 单位目标行（当前 " + (t != null ? t.Subject + "/" + t.Shape + "/ta" + t.Ta : "null") + "）";
            c = row != null && row.Logic != null ? row.Logic.targetCriteria : null;
            if (c == null) return "ca40 buffSelf targetCriteria 缺席";
            return null;
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  线 C 原子 1 · LineC.BuffSelfStats（ca40 buffSelf · bt1 addStats · 唯一原语 ScbApplyAddStats / TsbApplyAddStats）
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        internal sealed class LineCBuffSelfStatsHandler : AtomRowHandler
        {
            internal static readonly LineCBuffSelfStatsHandler Instance = new LineCBuffSelfStatsHandler();
            LineCBuffSelfStatsHandler() { }

            internal override string Kind { get { return LineCPaidKindBuffSelfStats; } }

            internal override AtomRowDecodeOutcome TryDecodeRow(AtomRowDecodeContext dc, AtomRowComposerRowPlan row, out string why)
            {
                why = null;
                var lg = row != null ? row.Logic : null;
                if (lg == null) return AtomRowDecodeOutcome.NotMine;
                if (lg.chosenAbility != 40) return AtomRowDecodeOutcome.NotMine;          // 只认 ca40 buffSelf；ca20/ca30/ca10… 归内置/线 A
                var b = lg.buff;
                if (b == null || PilotTruthBuffNeutral(b)) return AtomRowDecodeOutcome.NotMine;   // ca40 无活性 buff：不归本 handler（Trait 同样 NotMine → 行无主 → 帧不认）
                if (b.buffType != 1) return AtomRowDecodeOutcome.NotMine;               // bt3 让给 LineC.BuffSelfTrait；其它 buffType 无人认领
                string mw = LineCPaidRowModifiersWhy(row);
                if (mw != null) { why = "ca40 buffSelf addStats 修饰非中性：" + mw; return AtomRowDecodeOutcome.Rejected; }
                int m, r, a, hp, ex;
                string dw = AtomRowComposerDecodeAddStats(b, out m, out r, out a, out hp, out ex);
                if (dw != null) { why = "ca40 buffSelf " + dw; return AtomRowDecodeOutcome.Rejected; }
                CardAbilitiesTruth.CriteriaDto c;
                string tw = LineCPaidSelfTargetWhy(row, dc.Target, out c);
                if (tw != null) { why = tw; return AtomRowDecodeOutcome.Rejected; }
                int dd, ds;
                string rw = LineCPaidDormantResiduesWhy(lg, out dd, out ds);
                if (rw != null) { why = "ca40 buffSelf addStats " + rw; return AtomRowDecodeOutcome.Rejected; }
                string cid = dc.CardId; string display = dc.DisplayName;
                var payload = new LineCBuffSelfStatsPayload { Melee = m, Ranged = r, Armour = a, Health = hp, Expiry = ex, DormantDamage = dd, DormantSummonCount = ds };
                if (ex == TbPerm)
                {
                    payload.StatRow = new StructuredStatCostBuffRow
                    {
                        CardId = cid, TriggerNumber = 0, Keyword = null, Ca = 40, Pa = 0, Melee = m, Ranged = r, Armour = a, Health = hp,
                        Ta = 20, FriendlyUnits = c.friendlyUnits, EnemyUnits = c.enemyUnits, IncludeHero = c.includeHero, IncludeMinions = c.includeMinions, IncludeSelf = c.includeSelf,
                        KeywordFilter = c.keywordFilter, TraitsFilter = c.traitsFilter,
                    };
                }
                else
                {
                    payload.TimedRow = new StructuredTimedStatBuffRow
                    {
                        CardId = cid, Name = display, Tactic = true, Keyword = null, TriggerNumber = 0, Ca = 40, Pa = 0, Melee = m, Ranged = r, Armour = a, Health = hp,
                        Expiry = ex == TbUntilEndOfTurn ? TtbUntilEndOfTurn : TtbUntilPlayerTurnStart,
                        Ta = 20, FriendlyUnits = c.friendlyUnits, EnemyUnits = c.enemyUnits, IncludeHero = c.includeHero, IncludeMinions = c.includeMinions, IncludeSelf = c.includeSelf,
                        KeywordFilter = c.keywordFilter, TraitsFilter = c.traitsFilter,
                    };
                }
                row.Payload = payload;
                return AtomRowDecodeOutcome.Accepted;
            }

            internal override int ExecuteRow(AtomRowExecuteContext ec)
            {
                var p = (LineCBuffSelfStatsPayload)ec.Step.Payload;
                var ctx = ec.Ctx; var targets = ec.Targets; string by = ec.By;
                int stepHits = 0;
                bool timed = p.Expiry != TbPerm;
                string expiryLabel = p.Expiry == TbUntilEndOfTurn ? "untilEndOfTurn(本回合末撤)" : (p.Expiry == TbUntilPlayerTurnStart ? "untilPlayerTurnStart(施放者下个回合开始撤)" : "永久");
                for (int k = 0; k < targets.Count; k++)
                {
                    var t = targets[k];
                    if (t == null) continue;
                    int atk0 = t.Attack, rng0 = t.RangedAttack, arm0 = t.Armor, hp0 = t.Health, mhp0 = t.MaxHealth;
                    int tb0 = t.TempBuffs != null ? t.TempBuffs.Count : -1;
                    // 唯一原语：永久 → ScbApplyAddStats(…, fold:1, …)；限时 → TsbApplyAddStats(…, owner, 令牌, …)；⛔ 不另写加减属性/护甲/生命算式。
                    bool ok = timed ? TsbApplyAddStats(ctx, t, p.TimedRow, ec.Owner, ec.CastToken, by) : ScbApplyAddStats(ctx, t, p.StatRow, 1, by);
                    int tb1 = t.TempBuffs != null ? t.TempBuffs.Count : -1;
                    if (ok) stepHits++;
                    ctx.Log(by + "：「" + (t.Name ?? "?") + "」 ca40 buffSelf " + expiryLabel + " addStats(1) melee+" + p.Melee + " ranged+" + p.Ranged + " armour+" + p.Armour + " health+" + p.Health
                        + " ⇒ " + (ok ? "已施加" : "未施加（已死/残骸/无可变属性等）") + " atk " + atk0 + "→" + t.Attack + " rng " + rng0 + "→" + t.RangedAttack + " arm " + arm0 + "→" + t.Armor
                        + " hp " + hp0 + "/" + mhp0 + "→" + t.Health + "/" + t.MaxHealth + (timed ? " TempBuffs " + tb0 + "→" + tb1 + " src=" + ec.CastToken : " 永久无 TempBuff")
                        + "（唯一原语 " + (timed ? "TsbApplyAddStats" : "ScbApplyAddStats") + "；ta20 self=载体自己；休眠残键只入闸/投影、⛔不施放[dormantDamage=" + p.DormantDamage + " dormantSummon=" + p.DormantSummonCount + "]）");
                }
                ctx.Log(by + "：ca40 buffSelf " + expiryLabel + " addStats(1)（ta20_ca40_self · 固定值 fold=1 · 休眠残键只入闸/投影、⛔不施放）⇒ 目标 " + targets.Count + " 个 · 成功 " + stepHits + "；计数[" + LineCPaidCountersText() + "]");
                return stepHits;
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  线 C 原子 2 · LineC.BuffSelfTrait（ca40 buffSelf · bt3 addTrait · 唯一原语 TbApplyTrait）
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        internal sealed class LineCBuffSelfTraitHandler : AtomRowHandler
        {
            internal static readonly LineCBuffSelfTraitHandler Instance = new LineCBuffSelfTraitHandler();
            LineCBuffSelfTraitHandler() { }

            internal override string Kind { get { return LineCPaidKindBuffSelfTrait; } }

            internal override AtomRowDecodeOutcome TryDecodeRow(AtomRowDecodeContext dc, AtomRowComposerRowPlan row, out string why)
            {
                why = null;
                var lg = row != null ? row.Logic : null;
                if (lg == null) return AtomRowDecodeOutcome.NotMine;
                if (lg.chosenAbility != 40) return AtomRowDecodeOutcome.NotMine;
                var b = lg.buff;
                if (b == null || PilotTruthBuffNeutral(b)) return AtomRowDecodeOutcome.NotMine;
                if (b.buffType != 3) return AtomRowDecodeOutcome.NotMine;               // bt1 已由 LineC.BuffSelfStats 先认领；其它 buffType 无人认领
                string mw = LineCPaidRowModifiersWhy(row);
                if (mw != null) { why = "ca40 buffSelf addTrait 修饰非中性：" + mw; return AtomRowDecodeOutcome.Rejected; }
                int tn, tv, ex, dm, dr, da, dh;
                string dw = AtomRowComposerDecodeAddTrait(b, out tn, out tv, out ex, out dm, out dr, out da, out dh);
                if (dw != null) { why = "ca40 buffSelf " + dw; return AtomRowDecodeOutcome.Rejected; }
                CardAbilitiesTruth.CriteriaDto c;
                string tw = LineCPaidSelfTargetWhy(row, dc.Target, out c);
                if (tw != null) { why = tw; return AtomRowDecodeOutcome.Rejected; }
                int dd, ds;
                string rw = LineCPaidDormantResiduesWhy(lg, out dd, out ds);
                if (rw != null) { why = "ca40 buffSelf addTrait " + rw; return AtomRowDecodeOutcome.Rejected; }
                string key = TbTraitKeyOfNumber(tn);
                var payload = new LineCBuffSelfTraitPayload
                {
                    TraitNumber = tn, TraitValue = tv, TraitKey = key, Expiry = ex,
                    DormantMelee = dm, DormantRanged = dr, DormantArmour = da, DormantHealth = dh, DormantDamage = dd, DormantSummonCount = ds,
                    TraitRow = new StructuredTraitBuffRow
                    {
                        CardId = dc.CardId, Name = dc.DisplayName, Tactic = true, Keyword = null, TriggerNumber = 0, Ca = 40, Pa = 0, TraitNumber = tn, TraitValue = tv, Expiry = ex,
                        Ta = 20, FriendlyUnits = c.friendlyUnits, EnemyUnits = c.enemyUnits, IncludeHero = c.includeHero, IncludeMinions = c.includeMinions, IncludeSelf = c.includeSelf,
                        KeywordFilter = c.keywordFilter, TraitsFilter = c.traitsFilter, ExcludeTrait = c.excludeTrait, MaxTargets = c.maxTargets, TargetSelectMethod = c.targetSelectMethod,
                    },
                };
                // 休眠残键只入闸/投影（同内置 AddTrait 口径）：bt3 内属性增量增量只记录，⛔ ExecuteRow 不读 row.Dormant。
                var d = row.Dormant;
                d.BuffType = 3; d.BuffTrait = tn; d.BuffTraitValue = tv; d.BuffMelee = dm; d.BuffRanged = dr; d.BuffArmour = da; d.BuffHealth = dh; d.BuffExpiry = ex;
                row.Payload = payload;
                return AtomRowDecodeOutcome.Accepted;
            }

            internal override int ExecuteRow(AtomRowExecuteContext ec)
            {
                var p = (LineCBuffSelfTraitPayload)ec.Step.Payload;
                var ctx = ec.Ctx; var targets = ec.Targets; string by = ec.By;
                int stepHits = 0;
                string keyword = p.TraitKey ?? TbTraitKeyOfNumber(p.TraitNumber) ?? "?";
                int writeVal = TbInternalValue(p.TraitValue);
                int timingBits = TbTimingBits(p.Expiry);
                bool timed = p.Expiry != TbPerm;
                string expiryLabel = p.Expiry == TbUntilEndOfTurn ? "untilEndOfTurn(本回合末撤)" : (p.Expiry == TbUntilPlayerTurnStart ? "untilPlayerTurnStart(施放者下个回合开始撤)" : "永久");
                for (int k = 0; k < targets.Count; k++)
                {
                    var t = targets[k];
                    if (t == null) continue;
                    int kv0 = t.KwValue(keyword), tb0 = t.TempBuffs != null ? t.TempBuffs.Count : -1;
                    // 唯一原语：TbApplyTrait（永久 / EOT / PTS 到期机、记录合并、拒收全在原语内）。
                    bool ok = TbApplyTrait(ctx, t, p.TraitRow, ec.Owner, ec.SourceName, by);
                    int kv1 = t.KwValue(keyword), tb1 = t.TempBuffs != null ? t.TempBuffs.Count : -1;
                    if (ok) stepHits++;
                    ctx.Log(by + "：「" + (t.Name ?? "?") + "」 ca40 buffSelf addTrait(3) " + keyword + "(" + p.TraitNumber + ") traitValue=" + p.TraitValue + "（写入层数 " + writeVal + "）" + expiryLabel
                        + " ⇒ " + (ok ? "已施加" : "未施加（已死/残骸/拒收等）") + " KwValue " + kv0 + "→" + kv1 + (timed ? " 限时TempBuff " + tb0 + "→" + tb1 + " timingBits=" + timingBits : " 永久无 TempBuff")
                        + "（唯一原语 TbApplyTrait；ta20_ca40_self=载体自己；休眠残键只入闸/投影、⛔不施加[dormant attr m=" + p.DormantMelee + " r=" + p.DormantRanged + " a=" + p.DormantArmour + " h=" + p.DormantHealth + " damage=" + p.DormantDamage + " summon=" + p.DormantSummonCount + "]）");
                }
                ctx.Log(by + "：ca40 buffSelf " + expiryLabel + " addTrait(3) " + keyword + "(" + p.TraitNumber + ") traitValue=" + p.TraitValue + "（写入层数 " + writeVal + " · ta20_ca40_self · 休眠残键只入闸/投影、⛔不施加）⇒ 目标 " + targets.Count + " 个 · 成功 " + stepHits + "；计数[" + LineCPaidCountersText() + "]");
                return stepHits;
            }
        }
    }
}
