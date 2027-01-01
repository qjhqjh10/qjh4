// StructuredAbility_AtomComposer_TacticDamageBulk.cs — 会话513 · 线 damage2 · 普通战术正文 trigger0 ca10 doDamage 批量扩容（TacticDamageBulk.Damage）
//
// ── 目标形状（全部取自 truth，⛔ 无卡号白名单）──────────────────────────────────────────────────────────────────────
//   普通战术（cardType=20）的**普通打出正文 ability[0]**（调用方打出即 trigger0 ThisCardPlayed）：
//   · 卡级：hasActiveAbility/hasAlternativeAbility==0、keyword==0、targeted∈{0,1}；cardTraits 缺席/空 或 仅 ephemeral(5,0)（静态离场层仍归既有静态特性路，本帧不施加/不摘除）；
//     card-level maxTargets∈[0,16] 只作展示/可点上限元数据，不进入 ca10 正文数值/目标（实际裁剪只看行 targetCriteria.maxTargets，交 ResolveUnitTargets）。
//   · ability[0]：trigger==0、triggerValue==0、priority==0、abilityContext==0、randomAbilityChoice==0；ability 级 target/acting/board/multiCount criteria 全严格中性。
//   · ability[0].logic[0..N-1]：**全部**行 chosenAbility==10（整段正文纯伤害；任一非 ca10 行 ⇒ NotMine 整段不认领，交旧路/其它 lane）。
//     ⛔ 只看 abilities[0]；整卡其余 abilities（trigger90/410/600/605/0ctx50/240… 的后续/付费/条件能力）由它们在各自触发时点的既有 owner 负责，
//        本帧既不执行也不宣称其闭合；整卡是否整卡认领由主对话按行归属裁定。
//     （会话512 之前 v23 内置 trigger0_tactic 只收整卡恰 1 条 ability；本帧 Order=5 排在内置(0)之后：内置先挑，内置拒/不属其形才轮到本帧。）
//
// ── 原版第一权威（d:/2/tools/decomp_full/，本轮只读实读；不改锚点表）────────────────────────────────────────────────────
//   · AbilityLogic__PlayAbility.c:1461-1508（case 10/0xd，既有 ca10 锚点）：lVar11=logical.damageCriteria(+0x40)；
//       min=*(int*)(lVar11+0x14)、max=*(int*)(lVar11+0x18)、valueOptions=*(int*)(lVar11+0x10)；GetValueFromCriteria 只算一次；
//       建一个 DamageInfo（值/类型/上限）→ BattleManager.DealMultiDamage(…, targets, …, thisCard, …, fast, 0)。整段只读 damageCriteria 与 GetTargets 目标表；
//       **不读** playersAffected 以外的兄弟 buff/heal/handBuff/manaBuff/summon（它们只作休眠残键入闸/投影/日志，⛔ 不施加）。
//   · AbilityLogic__PlayAbility.c:185-237：local_178 = 1（multiplier 缺席）或 GetTargets(multiplier).Count；`if (0 < fm) local_178 *= fm`。
//       local_178 在 case10 只传给 GetValueFromCriteria；固定/随机档不读它 ⇒ fm==1 对 vo0/vo90 数值恒等（fm==0/1 封闭放行，其余仍拒）。
//   · AbilityLogic__GetValueFromCriteria.c:32-46,121-126：param_7==0 → min==max 直接返回 min（不掷骰）；param_7==90(0x5a) → 返回 min（DamageInfo 另带 max）。
//       其它 vo（80/101/140/202/204…动态公式）不归本批 ⇒ Rejected 零执行。
//   · CardScript__GetAdjustedDamage.c:18-58：damageType(+0x1c)==5 且 <13 落在掩码 0x1420 ⇒ 每目标 `GetRandomInt(damageInfo+0x18, damageInfo.max+1)`（[min,max] 双闭独立掷），
//       然后 type5→0（Normal）再进护甲/护盾/免疫。type5 只有在 vo90 时原版才保留（PlayAbility :1489-1494：vo≠90 ∧ type==5 ⇒ LogError + 清 0）⇒ 本批随机区间只收 vo90∧type5∧0<min<max。
//   · BattleManager__DealMultiDamage.c:20-110：BattleAction(9) 入队整张目标表 + 同一 DamageInfo；不二次筛选/不按 ta 重挑。
//   · 既有唯一原语：RuleCore.Hurt（护甲/护盾/免疫/易伤/致死/死亡广播）；本帧 ⛔ 不另写扣血。随机游标 = 既有 ctx.GetRandomInt（旧 wave2b 同式每存活目标一次）。
//
// ── 覆盖（live truth 普查，证据 _tmp_view/s513_agents/damage2/附件_损伤族普查.tsv / 报告.md）────────────────────────────
//   · 固定 Normal（vo0/type0/min==max>0）与随机区间（vo90/type5/0<min<max）两类；目标只走已注册封闭单位适配器（内置 ta30/线B clean/ta90/ta110…）
//     或本帧私有 ta10_enemy_all_random_crop（敌方 督军+随从+残骸全池 maxTargets≥1 随机裁剪；含 cond220 exclude）。
//   · 同行休眠残键（buff/summon/heal…）只入闸/投影日志不施放；独立计数不触碰内置 v23 九计数/旧 _atomKit/v21；0 新存储。
// =====================================================================================================================
using System;
using System.Collections.Generic;
using System.Text;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        internal const string TacticDamageBulkFrameKey = "trigger0_tactic_damage_bulk";
        internal const string TacticDamageBulkKind = "TacticDamageBulk.Damage";
        internal const string TacticDamageBulkLogRoot = "原子引擎[TacticDamageBulk]";
        internal const string TacticDamageBulkShapeTa10EnemyAllCrop = "ta10_enemy_all_random_crop";

        // ── 私有载荷（只读值，不写回 truth/CardDef）────────────────────────────────────────────────────────────
        internal sealed class TacticDamageBulkPayload : AtomRowPayload
        {
            internal int Amount;        // 固定：伤害值；区间：下界 min
            internal int MaxAmount;     // 固定：=Amount；区间：上界 max
            internal int DamageType;    // 0 Normal（固定）｜5 Random（区间，原版 GetAdjustedDamage 逐目标掷后归一 0）
            internal int ValueOptions;  // 0 固定｜90 RandomizedOnResolution
            internal bool Range;        // vo90 ∧ type5 ∧ max>min ⇒ 每存活目标 ctx.GetRandomInt(min,max+1)
            internal int DormantBuff, DormantSummon, DormantHeal;   // 只作诊断/日志：同行非 ca10 载荷不施加
        }

        // ── 独立计数（只经本文件读写；不触碰内置 v23 九计数/旧 _atomKit/v21）────────────────────────────────────
        static int _tacticDamageBulkRuns, _tacticDamageBulkSteps, _tacticDamageBulkHits, _tacticDamageBulkDeclined, _tacticDamageBulkDriftRejects, _tacticDamageBulkRolls, _tacticDamageBulkCastSeq;
        static readonly HashSet<string> _tacticDamageBulkDriftNoted = new HashSet<string>(StringComparer.Ordinal);

        internal static void ResetTacticDamageBulkCounters()
        {
            _tacticDamageBulkRuns = _tacticDamageBulkSteps = _tacticDamageBulkHits = _tacticDamageBulkDeclined = _tacticDamageBulkDriftRejects = _tacticDamageBulkRolls = _tacticDamageBulkCastSeq = 0;
            _tacticDamageBulkDriftNoted.Clear();
        }
        static void TacticDamageBulkNoteDrift(string cardId, string why)
        {
            string key = (cardId ?? "?") + "|" + (why ?? "?");
            if (!_tacticDamageBulkDriftNoted.Add(key)) return;
            _tacticDamageBulkDriftRejects++;
            UnityEngine.Debug.LogWarning("[B559DMGBULK] 原子引擎 " + TacticDamageBulkFrameKey + " 「" + (cardId ?? "?") + "」拒认（" + why + "）⇒ 整段回落旧路（⛔ 不半执行、不计 runs/steps、不掷随机、不改状态）。");
        }
        static string TacticDamageBulkCountersText()
        {
            return "runs=" + _tacticDamageBulkRuns + " steps=" + _tacticDamageBulkSteps + " hits=" + _tacticDamageBulkHits + " declined=" + _tacticDamageBulkDeclined + " drift=" + _tacticDamageBulkDriftRejects + " rolls=" + _tacticDamageBulkRolls;
        }

        // ── 真值形状（纯读，无状态无 RNG）────────────────────────────────────────────────────────────────────
        /// <summary>卡级 + ability[0] 头闸。返回 null=属本帧候选；非 null=不属本帧（NotMine，零 Drift）。</summary>
        internal static string TacticDamageBulkCardGateWhy(CardAbilitiesTruth.CardDto tc)
        {
            if (tc == null) return "truth 为空";
            if (tc.cardType != 20) return "cardType=" + tc.cardType + "≠20(Tactic)";
            if (tc.hasActiveAbility != 0 || tc.hasAlternativeAbility != 0) return "hasActiveAbility/hasAlternativeAbility 非零";
            if (tc.keyword != 0) return "keyword=" + tc.keyword + "≠0（卡级静态关键词层不归本帧）";
            if (tc.targeted != 0 && tc.targeted != 1) return "targeted=" + tc.targeted + "∉{0,1}";
            if (tc.maxTargets < 0 || tc.maxTargets > 16) return "卡级 maxTargets=" + tc.maxTargets + " 越界（只收 0..16 展示元数据）";
            if (tc.cardTraits != null && tc.cardTraits.Length != 0)
            {
                for (int i = 0; i < tc.cardTraits.Length; i++)
                {
                    var t = tc.cardTraits[i];
                    if (t == null || t._trait != 5 || t._traitValue != 0 || !string.Equals(t.name, "ephemeral", StringComparison.OrdinalIgnoreCase))
                        return "cardTraits[" + i + "]=" + (t != null ? ((t.name ?? "null") + "(" + t._trait + "," + t._traitValue + ")") : "null") + " 不在封闭集 {ephemeral(5,0)}（静态特性层不归本帧）";
                }
            }
            var abils = tc.abilities;
            if (abils == null || abils.Length < 1 || abils[0] == null) return "truth 无 abilities[0]";
            var ab = abils[0];
            if (ab.trigger != 0 || ab.triggerValue != 0 || ab.priority != 0 || ab.abilityContext != 0 || ab.randomAbilityChoice != 0)
                return "ability[0] 头 trigger/triggerValue/priority/abilityContext/randomAbilityChoice 非全零（只收普通打出 trigger0 正文）";
            if (!AtomRowComposerCriteriaStrictNeutral(ab.targetCriteria) || !AtomRowComposerCriteriaStrictNeutral(ab.actingCardCriteria) || !AtomRowComposerCriteriaStrictNeutral(ab.boardCriteria) || !AtomRowComposerCriteriaStrictNeutral(ab.multiCountCriteria))
                return "ability[0] 级 target/acting/board/multiCount criteria 闸非中性";
            if (ab.logic == null || ab.logic.Length < 1) return "ability[0].logic 为空";
            // 只收「ability[0] 是本卡唯一 ThisCardPlayed 正文」的形：后续 abilities 若也有 trigger==0（含 ctx50/boardCriteria/多段计数等条件播放段），
            // 播放时点正文跨多条 ability，本帧只执行 ability[0] ⇒ 无法证明不丢行，整卡 NotMine 交旧路（零计数零 Drift）。
            for (int ai = 1; ai < abils.Length; ai++)
            {
                if (abils[ai] == null) continue;
                if (abils[ai].trigger == 0) return "abilities[" + ai + "] 也是 trigger==0（多段播放正文不归本帧，只收唯一 trigger0 正文）";
            }
            return null;
        }

        /// <summary>旧通用原子 lane 的固定归属（⛔ 不是正例白名单，只是让路判据）：v11 定值伤害用其私有事实表 `AtomFixedDamageCanonOf` 直接判；
        /// v9 多行战术伤害四卡以整卡 canon 快照登记（无 id 表）⇒ 此处按它的四个已落账卡号做旧 owner 优先排除，保证旧 lane 的 truth 漂移回落不被本帧截胡。</summary>
        internal static bool TacticDamageBulkLegacyAtomOwner(CardDef card)
        {
            if (card == null || string.IsNullOrEmpty(card.Id)) return false;
            if (AtomFixedDamageCanonOf(card.Id) != null) return true;
            string id = card.Id;
            return string.Equals(id, "SOR43", StringComparison.Ordinal) || string.Equals(id, "DA47", StringComparison.Ordinal)
                || string.Equals(id, "TAU55", StringComparison.Ordinal) || string.Equals(id, "SW54", StringComparison.Ordinal);
        }

        /// <summary>ca10 doDamage 行载荷解码（handler 级）。只收固定 Normal 与随机区间 type5/vo90；同行休眠残键只记录不施加。</summary>
        internal static bool TacticDamageBulkDecodeDamage(CardAbilitiesTruth.LogicDto lg, out TacticDamageBulkPayload payload, out string why)
        {
            payload = null; why = null;
            if (lg == null) { why = "logic 为 null"; return false; }
            if (lg.chosenAbility != 10) { why = "chosenAbility=" + lg.chosenAbility + "≠10 doDamage"; return false; }
            if (lg.playersAffected != 0) { why = "playersAffected=" + lg.playersAffected + "≠0（ca10 正文不按 pa 选边）"; return false; }
            if (lg.chanceOfHappening != 0) { why = "chanceOfHappening=" + lg.chanceOfHappening + "≠0（概率闸不归本批）"; return false; }
            if (lg.checkIfCasterInPlay != 0) { why = "checkIfCasterInPlay=" + lg.checkIfCasterInPlay + "≠0"; return false; }
            if (!AtomRowComposerCriteriaStrictNeutral(lg.multiplier)) { why = "multiplier 非缺席（动态计数不归固定/区间形）"; return false; }
            int fm = lg.furtherMultiplier;
            if (fm != 0 && fm != 1) { why = "furtherMultiplier=" + fm + "∉{0,1}（>1 放大 local_178，不归本批）"; return false; }
            var d = lg.damage;
            if (d == null) { why = "ca10 damage 缺席"; return false; }
            if (d.valueOptions == 0)
            {
                if (d.damageType != 0) { why = "固定形 damageType=" + d.damageType + "≠0(Normal)"; return false; }
                if (d.minDamage <= 0 || d.maxDamage <= 0 || d.minDamage != d.maxDamage) { why = "固定形 damage{" + d.minDamage + ".." + d.maxDamage + "} 非固定正整数"; return false; }
                payload = new TacticDamageBulkPayload { Amount = d.minDamage, MaxAmount = d.maxDamage, DamageType = 0, ValueOptions = 0, Range = false };
            }
            else if (d.valueOptions == 90)
            {
                if (d.damageType != 5) { why = "vo90 随机区间形 damageType=" + d.damageType + "≠5(Random)"; return false; }
                if (d.minDamage <= 0 || d.maxDamage <= d.minDamage) { why = "vo90 区间{" + d.minDamage + ".." + d.maxDamage + "} 非正整数且 min<max"; return false; }
                payload = new TacticDamageBulkPayload { Amount = d.minDamage, MaxAmount = d.maxDamage, DamageType = 5, ValueOptions = 90, Range = true };
            }
            else { why = "damage.valueOptions=" + d.valueOptions + "∉{0,90}（动态公式/枚举不归本批）"; return false; }
            if (lg.buff != null && !PilotTruthBuffNeutral(lg.buff)) payload.DormantBuff = 1;
            if (lg.summon != null && !PilotTruthSummonNeutral(lg.summon)) payload.DormantSummon = 1;
            if (lg.heal != null && !PilotTruthHealNeutral(lg.heal)) payload.DormantHeal = 1;
            return true;
        }

        // ── 本帧私有目标适配器：ta10 敌方全池（督军+随从+残骸）maxTargets≥1 随机裁剪（GOF32/GOF44/BL52/GSC56…；⛔ 不注册进全局注册表，不改旧帧）──
        internal sealed class TacticDamageBulkTa10EnemyAllCropAdapter : AtomUnitTargetAdapterBase
        {
            internal static readonly TacticDamageBulkTa10EnemyAllCropAdapter Instance = new TacticDamageBulkTa10EnemyAllCropAdapter();
            TacticDamageBulkTa10EnemyAllCropAdapter() { }
            internal override string Shape { get { return TacticDamageBulkShapeTa10EnemyAllCrop; } }
            internal override bool TryClassify(CardAbilitiesTruth.CardDto tc, int abilityIndex, int logicIndex, CardAbilitiesTruth.LogicDto lg, out AtomRowTargetSpec spec, out string why)
            {
                spec = null; why = null;
                if (lg == null || lg.chosenAbility != 10) return false;
                string cw = TacticDamageBulkEnemyAllCropCriteriaWhy(lg.targetCriteria);
                if (cw != null) { why = cw; return false; }
                spec = AtomRowTargetSpec.FromCriteria(Shape, AtomRowTargetSubject.Unit, lg.targetCriteria);
                return true;
            }
            // Resolve：基类默认 BuildRequest（CasterSeat=owner, ThisCard=null, ActingCard=null, Chosen=rc.Chosen, CriteriaRow=行 truth, Role=Damage, CommitRandom=rc.CommitRandom）→ 唯一共享契约 ResolveUnitTargets。
        }

        /// <summary>ta10 敌方全池随机裁剪封闭形：SOR12 纯随从裁剪（旧 ta10_enemy_random_crop）之外的新形状 —— 含督军+随从+残骸 · maxTargets∈[1,16] · method∈{0,4} · 无任何筛选或仅 cond220(将死)±exclude。返回 null=符合。</summary>
        internal static string TacticDamageBulkEnemyAllCropCriteriaWhy(CardAbilitiesTruth.CriteriaDto c)
        {
            if (c == null) return "targetCriteria 缺席";
            if (c.targetsAffected != 10) return "targetsAffected=" + c.targetsAffected + "≠10";
            if (c.friendlyUnits != 0) return "friendlyUnits≠0（只收纯敌方池）";
            if (c.enemyUnits != 1) return "enemyUnits≠1";
            if (c.includeHero != 1) return "includeHero≠1（敌方全池形须含督军）";
            if (c.includeMinions != 1) return "includeMinions≠1";
            if (c.includeRemnants != 1) return "includeRemnants≠1（敌方全池形须含残骸）";
            if (c.includeSpells != 0) return "includeSpells≠0";
            if (c.includeWhispers != 0) return "includeWhispers≠0";
            if (c.includeWeapons != 0) return "includeWeapons≠0";
            if (c.includeHeroParts != 0) return "includeHeroParts≠0";
            if (c.includeSelf != 0) return "includeSelf≠0";
            if (c.excludeNotSelf != 0) return "excludeNotSelf≠0";
            if (c.excludeSimilarCards != 0) return "excludeSimilarCards≠0";
            if (c.excludeTargetted != 0) return "excludeTargetted≠0";
            if (c.excludeFriendlyHero != 0) return "excludeFriendlyHero≠0";
            if (c.excludeEnemyHero != 0) return "excludeEnemyHero≠0";
            if (c.chosenArmy != 0 || c.armyFilter != 0 || c.keywordFilter != 0 || c.excludeRace != 0 || c.traitsFilter != 0 || c.excludeTrait != 0) return "阵营/关键词/特性筛选非零";
            if (c.conditionsFilter == 0)
            {
                if (c.excludeCondition != 0) return "excludeCondition≠0 但 conditionsFilter=0";
            }
            else
            {
                // 只开放 cond220（EnoughPendingDamageToDie，将死；枚举名 dealtKillDmg 误导，既有锚点 A035–A037）：Matches/ConditionEval 有确定求值分支。
                if (c.conditionsFilter != 220) return "conditionsFilter=" + c.conditionsFilter + "∉{0,220}";
                if (c.excludeCondition != 0 && c.excludeCondition != 1) return "excludeCondition=" + c.excludeCondition + "∉{0,1}";
            }
            if (c.attackFilter != 0 || c.attackFilterOption != 0 || c.currentHealthFilter != 0 || c.currentHealthFilterOption != 0 || c.manaCostFilter != 0 || c.manaCostFilterOption != 0 || c.rarityFilter != 0 || c.rarityFilterOption != 0) return "数值筛选非零";
            if (c.spellType != 0 || c.selectFromChooseResolution != 0) return "spellType/selectFromChooseResolution 非零";
            if (c.filterSpecificCards != null && c.filterSpecificCards.Length > 0) return "filterSpecificCards 非空";
            if (c.excludeEnchantments != null && c.excludeEnchantments.Length > 0) return "excludeEnchantments 非空";
            if (c.playerTurn != 0 || c.countOptions != 0 || c.triggerIf != 0 || c.referenceValue != 0) return "BoardCriteria 标量非零";
            if (c.countCriteria != null && !TruthCriteriaAbsent(c.countCriteria.ToCriteriaDto())) return "countCriteria 非中性";
            if (c.maxTargets < 1 || c.maxTargets > 16) return "maxTargets=" + c.maxTargets + "∉[1,16]（须真正裁剪）";
            if (c.targetSelectMethod != 0 && c.targetSelectMethod != 4) return "targetSelectMethod=" + c.targetSelectMethod + "∉{0,4}（只收随机无放回档）";
            return null;
        }

        // ── 本帧自有运行期投影（逐格只读；按 abilities[0] 正文行审计；其它 abilities 不由本帧执行，只核全卡索引/旁表镜像）──────
        internal static string TacticDamageBulkRuntimeProjectionWhy(CardDef card, CardAbilitiesTruth.CardDto tc, AtomRowComposerPlan plan)
        {
            if (card == null || tc == null || tc.abilities == null || plan == null || plan.Steps == null) return "内部 truth/steps 为空";
            var steps = plan.Steps;
            if (tc.abilities.Length == 0 || tc.abilities[0] == null || tc.abilities[0].logic == null) return "内部 truth/steps 为空";
            int ownRows = tc.abilities[0].logic.Length;
            if (steps.Count != ownRows) return "内部 steps 数≠truth ability[0] 行数";
            // ① 卡级：卡种 / 目标旗 / 静态 trait（逐格与 truth 一致）
            if (card.CardType != 20 || card.IsUnit) return "runtime 卡种 cardType=" + card.CardType + " isUnit=" + card.IsUnit + " 与 truth 20/tactic 不一致";
            if (!string.Equals(card.Type, "tactic", StringComparison.OrdinalIgnoreCase)) return "runtime card.Type=" + (card.Type ?? "null") + "≠tactic";
            if (card.Targeted != tc.targeted) return "runtime Targeted=" + card.Targeted + "≠truth " + tc.targeted;
            if (!card.CardTraitsKnown || card.CardTraits == null) return "runtime cardTraits 未知";
            int expTraitCount = tc.cardTraits != null ? tc.cardTraits.Length : 0;
            if (card.CardTraits.Count != expTraitCount) return "runtime cardTraits 条数=" + card.CardTraits.Count + "≠truth " + expTraitCount;
            for (int i = 0; i < expTraitCount; i++)
            {
                var tt = tc.cardTraits[i]; var rt = card.CardTraits[i];
                if (tt == null || rt == null) return "runtime cardTraits[" + i + "] 空项";
                if (!string.Equals(tt.name ?? "", rt.Name ?? "", StringComparison.OrdinalIgnoreCase)) return "runtime cardTraits[" + i + "] name=" + (rt.Name ?? "null") + "≠truth " + (tt.name ?? "null");
                if (rt.Value != tt._traitValue) return "runtime cardTraits[" + i + "] value=" + rt.Value + "≠truth " + tt._traitValue;
            }
            // ② TriggerAbilityIndices 整卡逐行 = truth 全部 (Ab:Lg:Trigger:TriggerValue:Ca:Pa)（全卡运行期镜像一致性，纯读）
            var all = card.TriggerAbilityIndices;
            if (all == null) return "runtime TriggerAbilityIndices 未知（旧表）";
            var expIdx = new List<string>(16);
            for (int ai = 0; ai < tc.abilities.Length; ai++)
            {
                var ab0 = tc.abilities[ai];
                if (ab0 == null || ab0.logic == null) return "truth abilities[" + ai + "] 结构异常";
                for (int li = 0; li < ab0.logic.Length; li++)
                {
                    var lg0 = ab0.logic[li];
                    if (lg0 == null) return "truth abilities[" + ai + "].logic[" + li + "] 为 null";
                    expIdx.Add(ai + ":" + li + ":" + ab0.trigger + ":" + ab0.triggerValue + ":" + lg0.chosenAbility + ":" + lg0.playersAffected);
                }
            }
            if (all.Length != expIdx.Count) return "runtime TriggerAbilityIndices 行数=" + all.Length + "≠truth " + expIdx.Count;
            for (int i = 0; i < expIdx.Count; i++)
            {
                var ar = all[i];
                if (ar == null) return "runtime TriggerAbilityIndices[" + i + "] 为空";
                string sig = ar.Ab + ":" + ar.Lg + ":" + ar.Trigger + ":" + ar.TriggerValue + ":" + ar.Ca + ":" + ar.Pa;
                if (!string.Equals(sig, expIdx[i], StringComparison.Ordinal)) return "runtime TriggerAbilityIndices[" + i + "]=" + sig + "≠truth " + expIdx[i];
            }
            // ③ TriggerAbilityRowsOf(0) = truth 全部 trigger0 行（运行期镜像一致性）
            var rows = card.TriggerAbilityRowsOf(0);
            var expRows = new List<string>(8);
            for (int ai = 0; ai < tc.abilities.Length; ai++)
            {
                var ab0 = tc.abilities[ai];
                if (ab0.trigger != 0) continue;
                for (int li = 0; li < ab0.logic.Length; li++)
                {
                    var lg0 = ab0.logic[li];
                    expRows.Add(ai + ":" + li + ":" + ab0.trigger + ":" + ab0.triggerValue + ":" + lg0.chosenAbility + ":" + lg0.playersAffected);
                }
            }
            if (rows == null || rows.Length != expRows.Count) return "runtime TriggerAbilityRowsOf(0) 行数=" + (rows == null ? "null" : rows.Length.ToString()) + "≠truth " + expRows.Count;
            for (int i = 0; i < expRows.Count; i++)
            {
                var rr = rows[i];
                if (rr == null) return "runtime TriggerAbilityRowsOf(0)[" + i + "] 为空";
                string rsig = rr.Ab + ":" + rr.Lg + ":" + rr.Trigger + ":" + rr.TriggerValue + ":" + rr.Ca + ":" + rr.Pa;
                if (!string.Equals(rsig, expRows[i], StringComparison.Ordinal)) return "runtime TriggerAbilityRowsOf(0)[" + i + "]=" + rsig + "≠truth " + expRows[i];
            }
            // ④ 本帧拥有的 abilities[0] 行：36 格 criteria / abilityDamage / heal / mana 逐格与 truth 一致；本帧行之外 (0,li) 不得多出
            if (!card.AbilityTargetCriteriaVersioned) return "runtime abilityTargetCriteria 未知（旧表）";
            if (!card.HasAbilityDamage || !card.HasAbilityHeal || !card.HasAbilityManaBuff || !card.HasAbilitySummon) return "runtime 载荷列未知（旧表）";
            for (int li = 0; li < ownRows; li++)
            {
                var lgD = tc.abilities[0].logic[li];
                if (lgD == null) return "truth abilities[0].logic[" + li + "] 为 null";
                var cs = card.AbilityTargetCriteriaAt(0, li);
                string cw = AtomCodex145RuntimeCriteriaWhy(cs, lgD.targetCriteria, 0, li);
                if (cw != null) return cw;
                var rd = card.AbilityDamageAt(0, li);
                var d = lgD.damage;
                int emin = d != null ? d.minDamage : 0, emax = d != null ? d.maxDamage : 0, etype = d != null ? d.damageType : 0, evo = d != null ? d.valueOptions : 0;
                if (rd == null || rd.Ab != 0 || rd.Lg != li || rd.Min != emin || rd.Max != emax || rd.Type != etype || rd.ValueOptions != evo)
                    return "runtime abilityDamage(0," + li + ") 与 truth 投影不一致";
                var st = steps[li];
                if (st == null || st.Handler == null) return "runtime 行(0," + li + ") 无已绑定原子 handler";
                var pc = new AtomRowProjectionContext { Card = card, Truth = tc, Plan = plan, Step = st, AbilityIndex = 0, LogicIndex = li };
                string hp = st.Handler.RuntimeProjectionWhy(pc);
                if (hp != null) return hp;
                if (st.TargetAdapter != null) { string ap = st.TargetAdapter.RuntimeProjectionWhy(pc); if (ap != null) return ap; }
                string mp = st.Handler.RuntimeManaProjectionWhy(pc);
                if (mp != null) return mp;
            }
            for (int li = ownRows; li < 8; li++)
            {
                if (card.AbilityTargetCriteriaAt(0, li) != null) return "runtime 多出 abilityTargetCriteria(0," + li + ")（truth 无此行）";
                if (card.AbilityDamageAt(0, li) != null) return "runtime 多出 abilityDamage(0," + li + ")（truth 无此行）";
                if (card.AbilityHealAt(0, li) != null) return "runtime abilityHeal(0," + li + ") 非空（truth 无此行）";
                if (card.AbilityManaBuffAt(0, li) != null) return "runtime abilityMana(0," + li + ") 非空（truth 无此行）";
            }
            // ⑤ abilityBuffs 旁表镜像（只核本帧 ability[0] 行；其它 abilities 的旁表归各自 owner；休眠残键只投影不施加）
            string bw = TacticDamageBulkRuntimeRowBuffsWhy(card, tc);
            if (bw != null) return bw;
            // ⑥ 逐行 summon 投影（本帧行：休眠 summon 只投影不召唤）
            for (int li = 0; li < ownRows; li++)
            {
                string sw = AtomSingleAddTraitRuntimeSummonWhy(card.AbilitySummonAt(0, li), tc.abilities[0].logic[li].summon, 0, li);
                if (sw != null) return "TacticDamageBulk " + sw;
            }
            // ⑦ 闸列 / 条件行投影（只核本帧 ability[0]：acting/level(0) 为空；unitConditions 中属于 ability 0 的行与 truth ability[0] 投影双向吻合；其它 abilities 的条件行不归本帧）
            if (!card.AbilityActingCriteriaVersioned) return "runtime abilityActingCriteria 未知（旧表）";
            if (card.AbilityActingCriteriaAt(0) != null) return "runtime abilityActingCriteria(0) 非空（本帧 ability[0] 正文不读 acting 条件）";
            if (!card.AbilityLevelCriteriaVersioned) return "runtime abilityLevelCriteria 未知（旧表）";
            if (card.AbilityLevelCriteriaAt(0) != null) return "runtime abilityLevelCriteria(0) 非空（本帧 ability[0] 正文不读 level 条件）";
            if (!card.ConditionsVersioned || card.Conditions == null) return "runtime unitConditions 未知/空引用";
            var targetCondRows = new List<CardDef.ConditionSpec>();
            for (int i = 0; i < card.Conditions.Count; i++)
            {
                var cnd = card.Conditions[i];
                if (cnd == null) return "runtime unitConditions[" + i + "] 为空";
                if (AtomRowComposerIsScoringMetadata(cnd)) continue;
                if (cnd.Ability != 0) continue;   // 其它 abilities 的条件投影归各自 owner，本帧不宣称不审计
                if (string.Equals(cnd.Role, "target", StringComparison.Ordinal)) { targetCondRows.Add(cnd); continue; }
                return "runtime unitConditions[" + i + "] ability[0] 非评分元数据行（role=" + (cnd.Role ?? "null") + " logic=" + cnd.Logic + " cond=" + cnd.Condition + "）⇒ 疑执行闸漂移";
            }
            var tc0 = new CardAbilitiesTruth.CardDto { abilities = new[] { tc.abilities[0] } };
            string tcw = AtomRowComposerRuntimeTargetConditionsWhy(tc0, targetCondRows);
            if (tcw != null) return tcw;
            return null;
        }

        /// <summary>本帧 ability[0] 行的 abilityBuffs/handBuff 旁表镜像核对（与内置 AddStats 整卡审计同一套逐格函数，但只统计 Ab==0 行；其它 abilities 的旁表不计入）。</summary>
        internal static string TacticDamageBulkRuntimeRowBuffsWhy(CardDef card, CardAbilitiesTruth.CardDto tc)
        {
            var buffs = CardDatabase.AbilityBuffsOf(card);
            if (buffs == null) return "runtime abilityBuffs 未知（旧表）";
            var own = tc.abilities[0].logic;
            int eb = 0;
            var seen = new bool[buffs.Count];
            for (int k0 = 0; k0 < buffs.Count; k0++) { var bb = buffs[k0]; if (bb != null && bb.Ab != 0) seen[k0] = true; }   // 其它 abilities：不归本帧
            for (int li = 0; li < own.Length; li++)
            {
                var lg = own[li];
                bool nn = lg.buff != null && !PilotTruthBuffNeutral(lg.buff);
                bool hn = !AtomRowComposerHandBuffNeutral(lg.handBuff);
                if (nn) eb++;
                if (hn) eb++;
                int found = -1, foundHand = -1;
                for (int k = 0; k < buffs.Count; k++) { var b = buffs[k]; if (b == null || b.Ab != 0 || b.Lg != li) continue; if (b.IsHandBuff) { if (foundHand < 0) foundHand = k; } else if (found < 0) found = k; }
                if (!nn) { if (found >= 0) return "runtime abilityBuffs 多出 (0," + li + ")（truth 该行 buff 中性）"; }
                else
                {
                    if (found < 0) return "runtime abilityBuffs 缺 truth(0," + li + ")";
                    string bw = AtomSingleAddTraitRuntimeDormantBuffWhy(buffs[found], 0, li, lg.buff);
                    if (bw != null) return "TacticDamageBulk " + bw;
                    seen[found] = true;
                }
                if (!hn) { if (foundHand >= 0) return "runtime abilityBuffs 多出 (0," + li + ") handBuff 行（truth 该行 handBuff 中性）"; }
                else
                {
                    if (foundHand < 0) return "runtime abilityBuffs 缺 truth(0," + li + ") handBuff 行";
                    string hw = AtomBuiltinRuntimeHandBuffRowWhy(buffs[foundHand], 0, li, lg.handBuff);
                    if (hw != null) return "TacticDamageBulk " + hw;
                    seen[foundHand] = true;
                }
            }
            int ownCount = 0; for (int k = 0; k < buffs.Count; k++) { var bb = buffs[k]; if (bb != null && bb.Ab == 0) ownCount++; }
            if (ownCount != eb) return "runtime abilityBuffs(Ab=0) 行数=" + ownCount + "≠truth ability[0] 非中性 buff " + eb;
            for (int k = 0; k < seen.Length; k++) if (!seen[k]) return "runtime abilityBuffs[" + k + "] 无对应 truth 行";
            return null;
        }

        // ── 行原子：TacticDamageBulk.Damage（⛔ 不注册进全局 _atomRowHandlersByKind：只由本帧绑定/调度，旧帧毫发无伤）──
        internal sealed class TacticDamageBulkHandler : AtomRowHandler
        {
            internal static readonly TacticDamageBulkHandler Instance = new TacticDamageBulkHandler();
            TacticDamageBulkHandler() { }
            internal override string Kind { get { return TacticDamageBulkKind; } }
            internal override TargetPayloadRole TargetRole { get { return TargetPayloadRole.Damage; } }
            internal override AtomRowDecodeOutcome TryDecodeRow(AtomRowDecodeContext dc, AtomRowComposerRowPlan row, out string why)
            {
                why = null;
                if (row == null || row.Logic == null || row.Logic.chosenAbility != 10) return AtomRowDecodeOutcome.NotMine;
                TacticDamageBulkPayload pl; string dw;
                if (!TacticDamageBulkDecodeDamage(row.Logic, out pl, out dw)) { why = "TacticDamageBulk " + dw; return AtomRowDecodeOutcome.Rejected; }
                row.Payload = pl;
                return AtomRowDecodeOutcome.Accepted;
            }

            internal override int ExecuteRow(AtomRowExecuteContext ec)
            {
                var p = (TacticDamageBulkPayload)ec.Step.Payload;
                var ctx = ec.Ctx; var targets = ec.Targets; string by = ec.By;
                int stepHits = 0, deadSkipped = 0, rolled = 0;
                for (int k = 0; k < targets.Count; k++)
                {
                    var t = targets[k];
                    if (t == null) continue;
                    if (!t.IsAlive)
                    {
                        deadSkipped++;
                        ctx.Log(by + "：「" + (t.Name ?? "?") + "」 ca10 doDamage " + (p.Range ? ("随机区间[" + p.Amount + "," + p.MaxAmount + "]") : ("固定 " + p.Amount + " 点")) + " Normal ⇒ 目标已死/已离场，跳过 Hurt（不计命中、不掷骰）");
                        continue;
                    }
                    int hp0 = t.Health, mhp0 = t.MaxHealth;
                    bool wasRemnant = t.IsRemnant;
                    int amount = p.Amount;
                    if (p.Range && p.MaxAmount > p.Amount)
                    {
                        amount = ctx.GetRandomInt(p.Amount, p.MaxAmount + 1);   // 原版 CardScript.GetAdjustedDamage :23-30 [min,max] 双闭，每目标独立掷
                        rolled++;
                    }
                    // 唯一伤害口：Hurt（护甲/护盾/免疫/易伤/致死/死亡广播全归原语）；战术正文 actingCard=null、kind=Spell；deathType 口径同旧 DamageHeal wave2b。
                    Hurt(ctx, t, amount, by + "·伤害", actingCard: null, deathType: DeathTypeOfSource(ctx, p.DamageType), kind: DamageKind.Spell);
                    stepHits++;
                    ctx.Log(by + "：「" + (t.Name ?? "?") + "」 ca10 doDamage " + (p.Range ? ("随机区间[" + p.Amount + "," + p.MaxAmount + "] 掷出 " + amount) : ("固定 " + p.Amount + " 点")) + " Normal（vo" + p.ValueOptions + "/type" + p.DamageType + (p.Range ? " 每目标独立掷" : " 不掷骰") + (wasRemnant ? " · 残骸" : "") + "）⇒ 唯一原语 Hurt(actingCard=null, kind=Spell) HP " + hp0 + "/" + mhp0 + "→" + t.Health + "/" + t.MaxHealth + (t.IsAlive ? "" : " ☠") + "（存活 " + (t.IsAlive ? 1 : 0) + "）");
                }
                _tacticDamageBulkRolls += rolled;
                ctx.Log(by + "：ca10 doDamage（TacticDamageBulk · " + (ec.Step.TargetShape ?? "?") + " · " + (p.Range ? ("随机区间 vo90/type5 [" + p.Amount + "," + p.MaxAmount + "]") : ("固定 Normal vo0/type0 " + p.Amount)) + " · 兄弟休眠残键只入闸不施加 buff=" + p.DormantBuff + " summon=" + p.DormantSummon + " heal=" + p.DormantHeal + "）⇒ 目标 " + targets.Count + " 个 · 命中(调用 Hurt) " + stepHits + " · 已死跳过 " + deadSkipped + " · 掷骰 " + rolled + " 次；计数[" + TacticDamageBulkCountersText() + "]");
                return stepHits;
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════
        //  入口帧 · trigger0_tactic_damage_bulk（Order=5；内置 trigger0_tactic(0) 之后、付费/关键词帧之前）
        // ════════════════════════════════════════════════════════════════════════════════════════════════
        internal sealed class TacticDamageBulkTrigger0Frame : AtomRowEntryFrame
        {
            internal static readonly TacticDamageBulkTrigger0Frame Instance = new TacticDamageBulkTrigger0Frame();
            TacticDamageBulkTrigger0Frame() { }
            internal override string FrameKey { get { return TacticDamageBulkFrameKey; } }
            /// <summary>Order=5：内置 trigger0_tactic(0) 先评估；内置已认领的整卡（含 widening 后新认领）逐字归内置；内置拒/不属其形才到本帧。</summary>
            internal override int Order { get { return 5; } }
            internal override int TriggerKind { get { return 0; } }
            internal override bool RequiresPayment { get { return false; } }
            internal override bool IsEligible(CardDef card, CardAbilitiesTruth.CardDto tc) { return card != null && tc != null && !string.IsNullOrEmpty(card.Id); }

            internal override bool TryDecodeTruth(CardDef card, CardAbilitiesTruth.CardDto tc, out AtomRowComposerPlan plan, out string why)
            {
                plan = null; why = null;
                if (card == null || string.IsNullOrEmpty(card.Id)) { why = "card 为空"; return false; }
                if (!string.Equals(card.Type, "tactic", StringComparison.OrdinalIgnoreCase)) { why = "runtime card.Type=" + (card.Type ?? "null") + "≠tactic（防御/武器/环境等非普通战术不归本帧）"; return false; }
                if (card.SpellType == 210) { why = "runtime SpellType=210(Defence)（防御卡手牌陷阱路不归本帧）"; return false; }
                string gw = TacticDamageBulkCardGateWhy(tc);
                if (gw != null) { why = gw; return false; }
                // 旧 owner 优先（调度顺序：v23/本帧 → 线 C 付费战术帧 → 旧结构化 DamageHeal → 旧正文）：旧 lane 已认领的卡逐字让回，⛔ 不抢旧 owner（纯只读事实闸）。
                if (StructuredDamageHealOwnsTacticCard(card)) { why = "旧结构化 DamageHeal 战术 owner 优先（让回旧 lane）"; return false; }
                if (LineCPaidTacticFrameOwnsForTest(card)) { why = "旧线 C 付费战术帧 owner 优先（让回旧 lane）"; return false; }
                if (TacticDamageBulkLegacyAtomOwner(card)) { why = "旧通用原子 lane（v9 多行战术伤害 / v11 定值伤害事实表）owner 优先（让回旧 lane，truth 漂移时也不接手）"; return false; }
                var ab = tc.abilities[0];
                var lgs = ab.logic;
                var steps = new List<AtomRowComposerRowPlan>(lgs.Length);
                for (int li = 0; li < lgs.Length; li++)
                {
                    var lg = lgs[li];
                    if (lg == null) { why = "logic[" + li + "] 为 null"; return false; }
                    if (lg.chosenAbility != 10) { why = "logic[" + li + "] chosenAbility=" + lg.chosenAbility + "≠10 doDamage（ability[0] 正文须全为纯伤害行）"; return false; }
                    AtomRowTargetSpec spec = null; AtomRowTargetAdapter adapter = null;
                    for (int a = 0; a < _atomRowTargetAdapterOrder.Count; a++)
                    {
                        var ad = _atomRowTargetAdapterOrder[a];
                        AtomRowTargetSpec s; string aw;
                        if (!ad.TryClassify(tc, 0, li, lg, out s, out aw)) continue;
                        if (s == null) continue;
                        spec = s; adapter = ad; break;
                    }
                    if (spec == null)
                    {
                        AtomRowTargetSpec s2; string aw2;
                        if (TacticDamageBulkTa10EnemyAllCropAdapter.Instance.TryClassify(tc, 0, li, lg, out s2, out aw2) && s2 != null) { spec = s2; adapter = TacticDamageBulkTa10EnemyAllCropAdapter.Instance; }
                    }
                    if (spec == null || adapter == null) { why = "logic[" + li + "] targetCriteria 非已注册/本帧封闭单位目标形状（ta=" + (lg.targetCriteria != null ? lg.targetCriteria.targetsAffected : -1) + "）"; return false; }
                    if (spec.Subject != AtomRowTargetSubject.Unit) { why = "logic[" + li + "] 目标适配器 " + adapter.Shape + " 非单位 Subject=" + spec.Subject; return false; }
                    TacticDamageBulkPayload pl; string dw;
                    if (!TacticDamageBulkDecodeDamage(lg, out pl, out dw)) { why = "logic[" + li + "] " + dw; return false; }
                    var row = new AtomRowComposerRowPlan
                    {
                        AbilityIndex = 0, LogicIndex = li, Ca = 10, Kind = TacticDamageBulkKind, Target = spec, Modifiers = AtomRowModifiers.FromLogic(lg),
                        Payload = pl, Logic = lg, Handler = TacticDamageBulkHandler.Instance, TargetAdapter = adapter,
                    };
                    steps.Add(row);
                }
                if (steps.Count != lgs.Length) { why = "内部 steps 数≠truth 行数"; return false; }
                string cardName = string.IsNullOrEmpty(card.Name) ? (string.IsNullOrEmpty(tc.name) ? card.Id : tc.name) : card.Name;
                plan = new AtomRowComposerPlan
                {
                    CardId = card.Id, Name = cardName, Lane = AtomLaneRowComposer, FrameKey = FrameKey, Frame = this, Steps = steps, Truth = tc,
                    Binding = new AtomRowEntryBinding
                    {
                        Trigger = ab.trigger, TriggerValue = ab.triggerValue, AbilityIndex = 0, RequiresPayment = false, PaymentAmount = 0,
                        Caster = AtomRowActorSource.OwnerSeat, ThisCard = AtomRowActorSource.None, ActingCard = AtomRowActorSource.None,
                    },
                };
                return true;
            }

            /// <summary>运行期投影：复用内置 trigger0_tactic 的同一套只读审计体（逐格 abilityTargetCriteria/abilityDamage/heal/mana/summon/abilityBuffs 镜像/条件行），
            /// 不符 ⇒ 记本帧独立 Drift 并返回原因（内核据此整卡 false、零计数零状态）。</summary>
            internal override string RuntimeProjectionWhy(CardDef card, CardAbilitiesTruth.CardDto tc, AtomRowComposerPlan plan)
            {
                string why = TacticDamageBulkRuntimeProjectionWhy(card, tc, plan);
                if (why != null) TacticDamageBulkNoteDrift(plan != null ? plan.CardId : (card != null ? card.Id : "?"), why);
                return why;
            }

            /// <summary>只读诊断用：复用内置投影但不记 Drift、不改任何计数。</summary>
            internal string RuntimeProjectionWhyScratchForTest(CardDef card, CardAbilitiesTruth.CardDto tc, AtomRowComposerPlan plan)
            {
                return TacticDamageBulkRuntimeProjectionWhy(card, tc, plan);
            }

            /// <summary>执行前守卫：与内置帧同口径，点定目标带 Synapse(突触) ⇒ 让回旧复读路（零计数零状态）。</summary>
            internal override bool PreExecutionGuard(AtomRowExecutionRequest req, AtomRowComposerPlan plan)
            {
                if (req == null || req.Ctx == null || plan == null) return false;
                var chosen = req.Chosen;
                if (chosen != null && chosen.Has(KeywordTable.Synapse))
                {
                    req.Ctx.Log("原子引擎[" + TacticDamageBulkFrameKey + "]·" + plan.CardId + "：chosen 带突触（Synapse）⇒ 不认领、让回旧复读路（零计数、零状态）");
                    return false;
                }
                return true;
            }

            /// <summary>自有调度（⛔ 不调用 base.Dispatch ⇒ 不增减内置 v23 九计数）：runs++ → 逐行 steps++ → handler.ExecuteRow（唯一原语 Hurt）→ hits/declined。</summary>
            internal override bool Dispatch(AtomRowExecutionRequest req, AtomRowComposerPlan plan, List<UnitState>[] resolved, out int fired)
            {
                fired = 0;
                if (req == null || req.Ctx == null || plan == null || plan.Steps == null) return false;
                var ctx = req.Ctx;
                int n = plan.Steps.Count;
                _tacticDamageBulkRuns++;
                string sourceName = string.IsNullOrEmpty(req.Card != null ? req.Card.Name : null) ? plan.CardId : req.Card.Name;
                string byRoot = TacticDamageBulkLogRoot + "·" + plan.CardId;
                string castToken = "atomtdb:" + plan.CardId + "#" + (++_tacticDamageBulkCastSeq);
                int totalHits = 0;
                for (int i = 0; i < n; i++)
                {
                    var st = plan.Steps[i];
                    if (st == null || st.Handler == null) return false;
                    var targets = resolved != null && i < resolved.Length && resolved[i] != null ? resolved[i] : new List<UnitState>();
                    _tacticDamageBulkSteps++;
                    string by = byRoot + "·step" + i;
                    var ec = new AtomRowExecuteContext
                    {
                        Ctx = ctx, Owner = req.Owner, Card = req.Card, Plan = plan, Step = st, StepIndex = i, Targets = targets, By = by, ByRoot = byRoot,
                        SourceName = sourceName, CastToken = castToken, Frame = plan.Frame, Binding = plan.Binding,
                    };
                    totalHits += st.Handler.ExecuteRow(ec);
                }
                fired = totalHits;
                _tacticDamageBulkHits += totalHits;
                if (totalHits == 0) _tacticDamageBulkDeclined++;
                ctx.Log(byRoot + "·tactic：" + TacticDamageBulkFrameKey + " 普通战术 trigger0 正文 ca10 doDamage 结算完成 " + n + " 步（唯一原语 Hurt；fired=" + fired + "）；计数[" + TacticDamageBulkCountersText() + "]");
                return true;
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════
        //  ForTest（只读诊断；与生产同一份帧/解码/调度/原语）
        // ════════════════════════════════════════════════════════════════════════════════════════════════
        public static int StructuredTacticDamageBulkRunsForTest { get { return _tacticDamageBulkRuns; } }
        public static int StructuredTacticDamageBulkStepsForTest { get { return _tacticDamageBulkSteps; } }
        public static int StructuredTacticDamageBulkHitsForTest { get { return _tacticDamageBulkHits; } }
        public static int StructuredTacticDamageBulkDeclinedForTest { get { return _tacticDamageBulkDeclined; } }
        public static int StructuredTacticDamageBulkDriftRejectsForTest { get { return _tacticDamageBulkDriftRejects; } }
        public static int StructuredTacticDamageBulkRollsForTest { get { return _tacticDamageBulkRolls; } }
        public static void ResetStructuredTacticDamageBulkForTest() { ResetTacticDamageBulkCounters(); }

        public sealed class TacticDamageBulkSnapshot
        {
            public string CardId, Name, FrameKey;
            public int RowCount, CardMaxTargets, Targeted, CardType, Keyword;
            public string[] Kind, Shape, RowLogicCanons;
            public int[] Ca, Ta, Amount, MaxAmount, DamageType, ValueOptions, Range, DormantBuff, DormantSummon, DormantHeal;
        }

        static TacticDamageBulkSnapshot TacticDamageBulkSnapshotOf(AtomRowComposerPlan p)
        {
            var tc = p.Truth; int n = p.Steps.Count;
            var s = new TacticDamageBulkSnapshot
            {
                CardId = p.CardId, Name = p.Name, FrameKey = p.FrameKey, RowCount = n, CardMaxTargets = tc.maxTargets, Targeted = tc.targeted, CardType = tc.cardType, Keyword = tc.keyword,
                Kind = new string[n], Shape = new string[n], RowLogicCanons = new string[n], Ca = new int[n], Ta = new int[n], Amount = new int[n], MaxAmount = new int[n], DamageType = new int[n], ValueOptions = new int[n], Range = new int[n], DormantBuff = new int[n], DormantSummon = new int[n], DormantHeal = new int[n],
            };
            for (int i = 0; i < n; i++)
            {
                var st = p.Steps[i]; var pl = st.Payload as TacticDamageBulkPayload;
                s.Kind[i] = st.Kind; s.Ca[i] = st.Ca; s.Shape[i] = st.Target != null ? st.Target.Shape : null; s.Ta[i] = st.Target != null ? st.Target.Ta : -1; s.RowLogicCanons[i] = GtCanonLogic(st.Logic) ?? "";
                if (pl != null) { s.Amount[i] = pl.Amount; s.MaxAmount[i] = pl.MaxAmount; s.DamageType[i] = pl.DamageType; s.ValueOptions[i] = pl.ValueOptions; s.Range[i] = pl.Range ? 1 : 0; s.DormantBuff[i] = pl.DormantBuff; s.DormantSummon[i] = pl.DormantSummon; s.DormantHeal[i] = pl.DormantHeal; }
            }
            return s;
        }

        /// <summary>纯 truth 解码诊断（占位 CardDef 只承载 id/name）。返回 null=NotMine/Rejected（why=原因），不计数不改状态。</summary>
        public static TacticDamageBulkSnapshot TacticDamageBulkDecodeTruthForTest(CardAbilitiesTruth.CardDto tc, out string why)
        {
            why = null;
            AtomComposerEnsureKernel();
            if (tc == null) { why = "truth 为空"; return null; }
            var ph = new CardDef(tc.id ?? "?", tc.name ?? tc.id ?? "?", "tactic", "", "common", "Test", 0, 0, 0, 0);
            AtomRowComposerPlan plan;
            if (!TacticDamageBulkTrigger0Frame.Instance.TryDecodeTruth(ph, tc, out plan, out why) || plan == null) return null;
            return TacticDamageBulkSnapshotOf(plan);
        }

        /// <summary>对真 CardDef 跑生产同一帧解码：返回 "PLAN rows=N" 或 "NOTMINE: why"；不计数不改状态。</summary>
        public static string TacticDamageBulkFrameDiagForTest(CardDef card)
        {
            AtomComposerEnsureKernel();
            var tc = card != null ? CardAbilitiesTruth.Find(card.Id) : null;
            if (tc == null) return "NOTRUTH";
            AtomRowComposerPlan plan; string why;
            if (!TacticDamageBulkTrigger0Frame.Instance.TryDecodeTruth(card, tc, out plan, out why) || plan == null) return "NOTMINE: " + why;
            string pj = TacticDamageBulkTrigger0Frame.Instance.RuntimeProjectionWhyScratchForTest(card, tc, plan);
            return "PLAN rows=" + plan.Steps.Count + " projection=" + (pj ?? "ok");
        }

        /// <summary>行级载荷/目标解码诊断（只读；不看整帧卡级闸）。返回 "Accepted:kind:shape" / "Rejected: why" / "NotMine"。</summary>
        public static string TacticDamageBulkRowDecodeForTest(CardDef card, int abilityIndex, int logicIndex, out string why)
        {
            why = null;
            AtomComposerEnsureKernel();
            if (card == null) { why = "card 为空"; return "Rejected"; }
            var tc = CardAbilitiesTruth.Find(card.Id);
            if (tc == null || tc.abilities == null || abilityIndex < 0 || abilityIndex >= tc.abilities.Length) { why = "truth ability 不存在"; return "Rejected"; }
            var ab = tc.abilities[abilityIndex]; var lg = ab != null && ab.logic != null && logicIndex >= 0 && logicIndex < ab.logic.Length ? ab.logic[logicIndex] : null;
            if (lg == null) { why = "truth logic 不存在"; return "Rejected"; }
            if (lg.chosenAbility != 10) return "NotMine";
            TacticDamageBulkPayload pl; string dw;
            if (!TacticDamageBulkDecodeDamage(lg, out pl, out dw)) { why = dw; return "Rejected"; }
            AtomRowTargetSpec spec = null; AtomRowTargetAdapter adapter = null;
            for (int a = 0; a < _atomRowTargetAdapterOrder.Count && spec == null; a++)
            {
                var ad = _atomRowTargetAdapterOrder[a]; AtomRowTargetSpec s; string aw;
                if (ad.TryClassify(tc, abilityIndex, logicIndex, lg, out s, out aw) && s != null) { spec = s; adapter = ad; }
            }
            if (spec == null)
            {
                AtomRowTargetSpec s2; string aw2;
                if (TacticDamageBulkTa10EnemyAllCropAdapter.Instance.TryClassify(tc, abilityIndex, logicIndex, lg, out s2, out aw2) && s2 != null) { spec = s2; adapter = TacticDamageBulkTa10EnemyAllCropAdapter.Instance; }
            }
            if (spec == null || adapter == null) { why = "targetCriteria 非已注册/本帧封闭单位目标形状（ta=" + (lg.targetCriteria != null ? lg.targetCriteria.targetsAffected : -1) + "）"; return "Rejected"; }
            if (spec.Subject != AtomRowTargetSubject.Unit) { why = "非单位 Subject=" + spec.Subject; return "Rejected"; }
            why = null;
            return "Accepted:" + TacticDamageBulkKind + ":" + adapter.Shape + ":" + (pl.Range ? ("range[" + pl.Amount + "," + pl.MaxAmount + "]") : ("fixed" + pl.Amount));
        }

        /// <summary>单行载荷解码诊断（合成 DTO 用，只读）：返回 "fixed N" / "range[min,max]" / null（why 给原因）。</summary>
        public static string TacticDamageBulkDecodeLogicForTest(CardAbilitiesTruth.LogicDto lg, out string why)
        {
            TacticDamageBulkPayload pl;
            if (!TacticDamageBulkDecodeDamage(lg, out pl, out why)) return null;
            why = null;
            return pl.Range ? ("range[" + pl.Amount + "," + pl.MaxAmount + "]") : ("fixed" + pl.Amount);
        }

        /// <summary>真执行诊断：与生产 TryExecuteStructuredAtomTactic 同一帧路径（PreExecutionGuard→PreResolve→Dispatch）。返回 true=本帧已整段结算。</summary>
        public static bool TacticDamageBulkTryExecuteForTest(BattleContext ctx, int owner, CardDef card, CardAbilitiesTruth.CardDto tc, UnitState chosen, out int fired)
        {
            fired = 0;
            AtomComposerEnsureKernel();
            if (ctx == null || card == null || tc == null || owner < 0 || owner > 1) return false;
            AtomRowComposerPlan plan; string why;
            if (!TacticDamageBulkTrigger0Frame.Instance.TryDecodeTruth(card, tc, out plan, out why) || plan == null) return false;
            string pj = TacticDamageBulkTrigger0Frame.Instance.RuntimeProjectionWhy(card, tc, plan);
            if (pj != null) return false;
            var req = new AtomRowExecutionRequest { Ctx = ctx, Owner = owner, Card = card, Chosen = chosen };
            if (!TacticDamageBulkTrigger0Frame.Instance.PreExecutionGuard(req, plan)) return false;
            List<UnitState>[] resolved;
            if (!TacticDamageBulkTrigger0Frame.Instance.PreResolveTargets(req, plan, out resolved)) return false;
            plan.CardId = card.Id; plan.Name = string.IsNullOrEmpty(card.Name) ? (string.IsNullOrEmpty(tc.name) ? card.Id : tc.name) : card.Name; plan.Truth = tc; plan.Frame = TacticDamageBulkTrigger0Frame.Instance; plan.FrameKey = TacticDamageBulkFrameKey; plan.Lane = AtomLaneRowComposer;
            return TacticDamageBulkTrigger0Frame.Instance.Dispatch(req, plan, resolved, out fired);
        }
    }
}
