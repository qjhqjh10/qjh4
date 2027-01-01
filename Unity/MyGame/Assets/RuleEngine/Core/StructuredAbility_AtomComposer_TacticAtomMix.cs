// StructuredAbility_AtomComposer_TacticAtomMix.cs — 会话514 · 线 damage2b · 普通战术 trigger0 伤害正文：晚位多原子混排帧（trigger0_tactic_atom_mix）
//
// ── 定位（⛔ 不改任何旧帧/旧原子/旧 owner；本帧 Order=120 严格晚于全部既有战术正文帧）─────────────────────────────────────
//   会话513 damage2 帧只收「ability[0] 全 ca10」的纯伤害正文（16 卡）；其阻断表第二行 = ability[0] 里 ca10 伤害行与其它 ca* 行混排。
//   本帧在**既有全部正文帧都拒认之后**才被问到，只对「普通战术 · 唯一 ThisCardPlayed(trigger0) 正文 ability[0] · 至少含一行 ca10」
//   做逐行路由：每一行都交给**既有已落账的 handler 入口**（不复制任何原子逻辑、不新建唯一原语、不改别线文件）：
//     · ca10 行           → TacticDamageBulkHandler（s513 damage2 的 TacticDamageBulk.Damage：固定 Normal / vo90 type5 随机区间 / fm∈{0,1} / 休眠残键只入闸）；
//     · 其它 ca* 行       → 与内核 AtomComposerDecodeRowList 同一份已注册 `_atomRowHandlerOrder` 三态分派（第一非 NotMine 决定）；
//                            例如 ca110 → LineA.Destroy、ca30 bt4 → LineA.RemoveTrait、ca30 bt1/bt3 → 内置 AddStats/AddTrait …。
//     目标规格：先按内核注册序询问 `_atomRowTargetAdapterOrder`；未命中时 ca10 可再问 damage2 的私有 ta10_enemy_all_random_crop（其 TryClassify 自带 ca10 限定）；
//              其余行只可由本帧两个封闭私有适配器兜底（均继承 AtomUnitTargetAdapterBase → 唯一共享契约 ResolveUnitTargets，⛔ 不注册进全局表）。
//     ⇒ 任一行解不了（无适配器 / handler Rejected / 无 handler）⇒ 整卡 NotMine，零计数零 Drift 零半执行。整卡至少一行 ca10 才归本族（防越界吃别族卡）。
//
// ── 原版第一权威（d:/2/tools/decomp_full/；本轮实读后只读引用；不改锚点表）──────────────────────────────────────────────────
//   R1  RawCardScript__TriggerAbilities.c:204-212,226-231（第二支普通循环）：遍历卡 abilities(+0x290)，先 `CanTriggerAbility(ability, trigger, …)`，
//       为真且 ability+0x40（multiCountCriteria）为空 / targetsAffected==0 ⇒ `RawCardScript__TriggerAbility` 一次。
//   R2  CardAbility__CanTriggerAbility.c:71（trigger==param_2）:131-137（FilterMethods.CheckIfMeetsCriteria(targetCriteria +0x28)、acting? +0x30、
//       BoardAnalysis.MeetsCriteria(boardCriteria +0x38) 三者全过才 true）⇒ **同在 trigger0 的后续 ability 是带自身闸门/条件的独立触发段**，不是前一行的续写。
//   R3  RawCardScript__TriggerAbilities.c:233-260：ability+0x40 非空且 targetsAffected≠0 ⇒ `AbilityLogic__GetTargets(multiCountCriteria)` 取表，
//       `for iVar8 < list.Count` 重复 TriggerAbility ⇒ multiCountCriteria 是「按条件数量重复触发次数」，不是静态行。
//   R4  RawCardScript__TriggerAbility.c:73-105：单条 ability 内读 logic 列表(+0x50) 与 randomAbilityChoice(+0x48)；非随机则按行序逐条 PlayAbility（本帧与既有帧同口径，只执行 ability[0] 的行）。
//   R5  AbilityLogic__PlayAbility.c:1461-1508（既有 ca10 锚点，damage2 已实读）：ca10 只读 damageCriteria + GetTargets → DealMultiDamage；fm 只放大 local_178（vo0/vo90 不读）。
//   R6  AbilityLogic__GetTargets.c:192-207：ta30/ta220 直接返回 param_5(targetCard)，**不读**其它筛选旗标；ta30 的合法性属于选靶阶段（PickGate）。
//   R7  AbilityLogic__GetTargets.c:943-996 建在场池 → :1095 `FilterMethods__CheckIfMeetsCriteria(…, param_2, …)`；`FilterMethods__MeetsTraitCriteria.c:1-60` 按 traitsFilter 匹配词条/排除。
//       ⇒ ta10 + traitsFilter=70(stealth) 是既有通用目标求值器（TargetCriteriaEval.Matches）已实现的格，不是新规则。
//   R8  既有唯一原子入口（逐字调用，不改不抄）：TacticDamageBulkHandler（Hurt）；LineADestroyHandler（CtlDestroyOne，不经 Hurt）；
//       LineARemoveTraitHandler（LineARemoveTraitOne → UnitState.RemoveAll/MarkTraitRemoved/EmitTraitRemoved）；其余已注册 handler 原样。
//
// ── 本帧新增的封闭口径（只读形状；无卡号白名单/事实表）──────────────────────────────────────────────────────────────────
//   · 卡级：cardType==20、运行期 Type=tactic 且 SpellType==0（只收普通战术；defence210/poison230/260/265、spell90 等一律不归本帧）；
//     hasActive/Alternative==0、keyword==0、targeted∈{0,1}、maxTargets∈[0,16]（展示元数据，同 damage2）；cardTraits 空/缺席或全为惰性 ephemeral(5,0)。
//   · ability[0]：头全零（trigger0/triggerValue0/priority0/abilityContext0/randomAbilityChoice0）；ability 级 target/acting/board/multiCount criteria 严格中性；
//     logic≥1、含≥1条 ca10；后续 abilities 一律 trigger≠0（同 damage2：另一条 trigger0 是独立条件/重复段，本帧不执行也不宣称）。
//   · 旧 owner 让路：BuffOthersBulkLegacyOwnerWhy（s513 buffothers2 已列的旧结构化 owner 全表）＋ LineC 付费战术/付费触发帧 ＋ damage2 的旧通用原子 lane（v9/v11）。
//   · 私有目标形 A `ta10_enemy_all_trait70_nocrop`（ca30 buffType4 trait70 removeTrait 专用）：ta10 · friendlyUnits=0 · enemyUnits=1 · includeHero/Minions/Remnants=1 ·
//     其余池旗/排除旗全 0 · 唯一筛选 traitsFilter=70(stealth) ∧ excludeTrait=0 · 无 conditions/数值/阵营/关键词/白名单/附魔筛选 · maxTargets=0/method=0（不裁剪）。
//     ⇒ 交给既有 ResolveUnitTargets ta10 池 + TargetCriteriaEval.Matches（含 MeetsTraitCriteria）；收件人=带 stealth 的敌方督军/随从/残骸。
//   · 私有目标形 B `ta30_enemy_unit_filtered_chosen`（伤害行专用）：ta30 · friendlyUnits=0 · enemyUnits=1 · includeHero/Minions/Remnants=1 ·
//     其余池旗/排除旗/全部筛选/conditions/maxTargets/method 全 0。⇒ 原版 GetTargets ta30 直接返回 chosen（R6）；本适配器只做形状分类，Resolve 走既有 ResolveUnitTargets 直返档。
//   · 计数：自有 Runs/Steps/Hits/Declined/DriftRejects/CastSeq（Reset 随内核 Reset）；⛔ 不碰内核 v23 九计数（runs/steps/hits/declined/drift/heals/…）与旧 _atomKit/v21。
//     被调用的既有 handler 仍按它们自己的口径累计自身计数（如 TacticDamageBulkHandler 的 rolls、LineADestroyHandler 的 destroyRows/Calls…），本帧不复写不改写。
//   · 运行期投影：单 ability 卡 → 复用内置帧整卡审计体 `AtomTrigger0TacticFrame.RuntimeProjectionWhy`（逐行列的通用核对 + handler/adapter 钩 + abilityBuffs 旁表）；
//     多 ability 卡（后续均 trigger≠0）→ 复用 damage2 的 `TacticDamageBulkRuntimeProjectionWhy`（只审计 ability[0] 正文行 + 全卡索引/旁表镜像）。任一非 null ⇒ 本帧独立 Drift+1、整卡 false、零计数零状态零 RNG。
//   · 执行前守卫：同内置帧（chosen 带 Synapse ⇒ 让回旧复读路）。预解/付费闸用基类默认（逐行 Resolve 全解齐后才 Dispatch；⛔ 不半执行）。
// =====================================================================================================================
using System;
using System.Collections.Generic;
using System.Text;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        internal const string TacticAtomMixFrameKey = "trigger0_tactic_atom_mix";
        internal const string TacticAtomMixLogRoot = "原子引擎[TacticAtomMix]";
        internal const string TacticAtomMixShapeTa10EnemyAllTrait70 = "ta10_enemy_all_trait70_nocrop";
        internal const string TacticAtomMixShapeTa30EnemyUnitFiltered = "ta30_enemy_unit_filtered_chosen";

        // ── 独立计数（只经本文件读写；不触碰内核/旧 lane 计数）────────────────────────────────────────────────────
        static int _tacticAtomMixRuns, _tacticAtomMixSteps, _tacticAtomMixHits, _tacticAtomMixDeclined, _tacticAtomMixDriftRejects, _tacticAtomMixCastSeq;
        static readonly HashSet<string> _tacticAtomMixDriftNoted = new HashSet<string>(StringComparer.Ordinal);

        public static int StructuredTacticAtomMixRunsForTest { get { return _tacticAtomMixRuns; } }
        public static int StructuredTacticAtomMixStepsForTest { get { return _tacticAtomMixSteps; } }
        public static int StructuredTacticAtomMixHitsForTest { get { return _tacticAtomMixHits; } }
        public static int StructuredTacticAtomMixDeclinedForTest { get { return _tacticAtomMixDeclined; } }
        public static int StructuredTacticAtomMixDriftRejectsForTest { get { return _tacticAtomMixDriftRejects; } }
        public static void ResetStructuredTacticAtomMixForTest() { ResetTacticAtomMixCounters(); }

        internal static void ResetTacticAtomMixCounters()
        {
            _tacticAtomMixRuns = _tacticAtomMixSteps = _tacticAtomMixHits = _tacticAtomMixDeclined = _tacticAtomMixDriftRejects = _tacticAtomMixCastSeq = 0;
            _tacticAtomMixDriftNoted.Clear();
        }
        static void TacticAtomMixNoteDrift(string cardId, string why)
        {
            string key = (cardId ?? "?") + "|" + (why ?? "?");
            if (!_tacticAtomMixDriftNoted.Add(key)) return;
            _tacticAtomMixDriftRejects++;
            UnityEngine.Debug.LogWarning("[B562MIX] 原子引擎 " + TacticAtomMixFrameKey + " 「" + (cardId ?? "?") + "」拒认（" + why + "）⇒ 整卡回落旧路（⛔ 不半执行、不计 runs/steps、不掷随机、不改状态）。");
        }
        static string TacticAtomMixCountersText()
        {
            return "runs=" + _tacticAtomMixRuns + " steps=" + _tacticAtomMixSteps + " hits=" + _tacticAtomMixHits + " declined=" + _tacticAtomMixDeclined + " drift=" + _tacticAtomMixDriftRejects;
        }

        /// <summary>内核接线（仅由 AtomComposerEnsureKernel 在 RegisterRowComposerTacticUtilityBulk 之后调用一次）：只注册本帧（Order=120，战术正文帧链末位）。</summary>
        internal static void RegisterRowComposerTacticAtomMix()
        {
            AtomComposerRegisterEntryFrame(TacticAtomMixTrigger0Frame.Instance);
        }

        // ── 旧 owner 让路（只调用各自既有只读归属谓词；任一为真 ⇒ 本帧 NotMine 零计数零 Drift）─────────────────────────
        internal static string TacticAtomMixLegacyOwnerWhy(CardDef card)
        {
            if (card == null) return null;
            string bw = BuffOthersBulkLegacyOwnerWhy(card);
            if (bw != null) return "让路 " + bw + "（已落账旧结构化战术 owner 优先）";
            if (LineCPaidTacticFrameOwnsForTest(card)) return "让路 旧线 C 付费战术帧 owner 优先（让回旧 lane）";
            if (LineCPaidFrameOwnsForTest(card)) return "让路 旧线 C 付费触发帧 owner 优先（让回旧 lane）";
            if (TacticDamageBulkLegacyAtomOwner(card)) return "让路 旧通用原子 lane（v9 多行战术伤害 / v11 定值伤害事实表）owner 优先（让回旧 lane，truth 漂移时也不接手）";
            return null;
        }

        // ── 真值形状（纯读，无状态无 RNG）────────────────────────────────────────────────────────────────────
        internal static bool TacticAtomMixIsInertEphemeral(CardAbilitiesTruth.CardTraitDto t)
        {
            return t != null && string.Equals(t.name ?? "", "ephemeral", StringComparison.Ordinal) && t._trait == 5 && t._traitValue == 0;
        }

        /// <summary>卡级 + ability[0] 头闸（与 damage2 同口径；差别只在逻辑行允许与其它 ca 混排、且至少一行 ca10）。返回 null=属本帧候选。</summary>
        internal static string TacticAtomMixCardGateWhy(CardAbilitiesTruth.CardDto tc)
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
                    if (TacticAtomMixIsInertEphemeral(tc.cardTraits[i])) continue;
                    var t = tc.cardTraits[i];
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
            bool hasDmg = false;
            for (int li = 0; li < ab.logic.Length; li++)
            {
                var lg = ab.logic[li];
                if (lg == null) return "ability[0].logic[" + li + "] 为 null";
                if (lg.chosenAbility == 10) hasDmg = true;
            }
            if (!hasDmg) return "ability[0] 正文不含 ca10 doDamage 行（非本伤害族）";
            // 只执行 ability[0] ⇒ 本帧只收「单 ability 整卡闭合」的普通战术。
            // 🔴 会话514 Unity 全量 RuleEngineTest 真实回归教训：原允许后续 abilities trigger≠0，结果认领了
            //    `8901e35c…` Fury of the Righteous（ability[0] trigger0 ca10 + ability[1] trigger605 付费/附带段），
            //    本帧只跑正文段、后续段不执行 ⇒ 旧路原本能整体结算的 36 条 [SOR1] Erika Luminas 用例退化为只掉 1 血/不眩晕。
            //    故任何额外 ability（无论 trigger 是否 0）一律让路旧路；不为「正文级」计数截胡多 ability 卡的旧 owner。
            for (int ai = 1; ai < abils.Length; ai++)
            {
                if (abils[ai] == null) continue;
                return "abilities[" + ai + "] 存在（trigger=" + abils[ai].trigger + "；本帧只跑 ability[0] ⇒ 多 ability 卡整卡让路旧路，不截胡、不半执行）";
            }
            return null;
        }

        // ── 私有封闭目标适配器 A · ta10_enemy_all_trait70_nocrop（ca30 buffType4 trait70 removeTrait 行：敌方带 stealth 的督军/随从/残骸）──
        internal static string TacticAtomMixTa10EnemyAllTrait70CriteriaWhy(CardAbilitiesTruth.CriteriaDto c)
        {
            if (c == null) return "targetCriteria 缺席";
            if (c.targetsAffected != 10) return "targetsAffected=" + c.targetsAffected + "≠10";
            if (c.friendlyUnits != 0) return "friendlyUnits=" + c.friendlyUnits + "≠0（只收纯敌方池）";
            if (c.enemyUnits != 1) return "enemyUnits=" + c.enemyUnits + "≠1";
            if (c.includeHero != 1 || c.includeMinions != 1 || c.includeRemnants != 1) return "includeHero/Minions/Remnants=" + c.includeHero + "/" + c.includeMinions + "/" + c.includeRemnants + "≠1/1/1";
            if (c.includeSpells != 0 || c.includeWhispers != 0 || c.includeWeapons != 0 || c.includeHeroParts != 0 || c.includeSelf != 0) return "池旗 includeSpells/Whispers/Weapons/HeroParts/Self 非零";
            if (c.excludeNotSelf != 0 || c.excludeSimilarCards != 0 || c.excludeTargetted != 0 || c.excludeFriendlyHero != 0 || c.excludeEnemyHero != 0) return "排除旗非零";
            if (c.chosenArmy != 0 || c.armyFilter != 0 || c.keywordFilter != 0 || c.excludeRace != 0) return "阵营/关键词筛选非零";
            if (c.traitsFilter != 70) return "traitsFilter=" + c.traitsFilter + "≠70(stealth)";
            if (c.excludeTrait != 0) return "excludeTrait=" + c.excludeTrait + "≠0";
            if (c.conditionsFilter != 0 || c.excludeCondition != 0) return "conditionsFilter/excludeCondition 非零（只收无附加条件形）";
            if (c.attackFilter != 0 || c.attackFilterOption != 0 || c.currentHealthFilter != 0 || c.currentHealthFilterOption != 0 || c.manaCostFilter != 0 || c.manaCostFilterOption != 0 || c.rarityFilter != 0 || c.rarityFilterOption != 0) return "数值筛选非零";
            if (c.spellType != 0 || c.selectFromChooseResolution != 0) return "spellType/selectFromChooseResolution 非零";
            if (c.filterSpecificCards != null && c.filterSpecificCards.Length > 0) return "filterSpecificCards 非空";
            if (c.excludeEnchantments != null && c.excludeEnchantments.Length > 0) return "excludeEnchantments 非空";
            if (c.playerTurn != 0 || c.countOptions != 0 || c.triggerIf != 0 || c.referenceValue != 0) return "BoardCriteria 标量非零";
            if (c.countCriteria != null && !TruthCriteriaAbsent(c.countCriteria.ToCriteriaDto())) return "countCriteria 非中性";
            if (c.maxTargets != 0) return "maxTargets=" + c.maxTargets + "≠0（本形不裁剪）";
            if (c.targetSelectMethod != 0) return "targetSelectMethod=" + c.targetSelectMethod + "≠0";
            return null;
        }

        internal sealed class TacticAtomMixTa10EnemyAllTrait70Adapter : AtomUnitTargetAdapterBase
        {
            internal static readonly TacticAtomMixTa10EnemyAllTrait70Adapter Instance = new TacticAtomMixTa10EnemyAllTrait70Adapter();
            TacticAtomMixTa10EnemyAllTrait70Adapter() { }
            internal override string Shape { get { return TacticAtomMixShapeTa10EnemyAllTrait70; } }
            internal override bool TryClassify(CardAbilitiesTruth.CardDto tc, int abilityIndex, int logicIndex, CardAbilitiesTruth.LogicDto lg, out AtomRowTargetSpec spec, out string why)
            {
                spec = null; why = null;
                if (lg == null || lg.chosenAbility != 30) return false;
                var b = lg.buff;
                if (b == null || b.buffType != 4 || b.trait != 70) return false;   // 只服务 removeTrait(stealth) 封闭形；其它 buff 交回既有适配器/整卡拒认
                string cw = TacticAtomMixTa10EnemyAllTrait70CriteriaWhy(lg.targetCriteria);
                if (cw != null) { why = cw; return false; }
                spec = AtomRowTargetSpec.FromCriteria(Shape, AtomRowTargetSubject.Unit, lg.targetCriteria);
                return true;
            }
            // Resolve：基类默认 BuildRequest → 唯一共享契约 ResolveUnitTargets（ta10 自动池 + TargetCriteriaEval.Matches：friendly/enemy/include 旗、traitsFilter=70 等全部格）。
        }

        // ── 私有封闭目标适配器 B · ta30_enemy_unit_filtered_chosen（伤害行点定「一名敌方单位」：督军/随从/残骸；原版 ta30 直接返回 chosen，筛选只在 PickGate）──
        internal static string TacticAtomMixTa30EnemyUnitFilteredCriteriaWhy(CardAbilitiesTruth.CriteriaDto c)
        {
            if (c == null) return "targetCriteria 缺席";
            if (c.targetsAffected != 30) return "targetsAffected=" + c.targetsAffected + "≠30";
            if (c.friendlyUnits != 0) return "friendlyUnits=" + c.friendlyUnits + "≠0（只收敌方点定）";
            if (c.enemyUnits != 1) return "enemyUnits=" + c.enemyUnits + "≠1";
            if (c.includeHero != 1 || c.includeMinions != 1 || c.includeRemnants != 1) return "includeHero/Minions/Remnants=" + c.includeHero + "/" + c.includeMinions + "/" + c.includeRemnants + "≠1/1/1";
            if (c.includeSpells != 0 || c.includeWhispers != 0 || c.includeWeapons != 0 || c.includeHeroParts != 0 || c.includeSelf != 0) return "池旗 includeSpells/Whispers/Weapons/HeroParts/Self 非零";
            if (c.excludeNotSelf != 0 || c.excludeSimilarCards != 0 || c.excludeTargetted != 0 || c.excludeFriendlyHero != 0 || c.excludeEnemyHero != 0) return "排除旗非零";
            if (c.chosenArmy != 0 || c.armyFilter != 0 || c.keywordFilter != 0 || c.excludeRace != 0 || c.traitsFilter != 0 || c.excludeTrait != 0) return "阵营/关键词/特性筛选非零";
            if (c.conditionsFilter != 0 || c.excludeCondition != 0) return "conditionsFilter/excludeCondition 非零（只收无条件筛选形）";
            if (c.attackFilter != 0 || c.attackFilterOption != 0 || c.currentHealthFilter != 0 || c.currentHealthFilterOption != 0 || c.manaCostFilter != 0 || c.manaCostFilterOption != 0 || c.rarityFilter != 0 || c.rarityFilterOption != 0) return "数值筛选非零";
            if (c.spellType != 0 || c.selectFromChooseResolution != 0) return "spellType/selectFromChooseResolution 非零";
            if (c.filterSpecificCards != null && c.filterSpecificCards.Length > 0) return "filterSpecificCards 非空";
            if (c.excludeEnchantments != null && c.excludeEnchantments.Length > 0) return "excludeEnchantments 非空";
            if (c.playerTurn != 0 || c.countOptions != 0 || c.triggerIf != 0 || c.referenceValue != 0) return "BoardCriteria 标量非零";
            if (c.countCriteria != null && !TruthCriteriaAbsent(c.countCriteria.ToCriteriaDto())) return "countCriteria 非中性";
            if (c.maxTargets != 0) return "maxTargets=" + c.maxTargets + "≠0（ta30 单点定形不收裁剪/多选）";
            if (c.targetSelectMethod != 0) return "targetSelectMethod=" + c.targetSelectMethod + "≠0";
            return null;
        }

        internal sealed class TacticAtomMixTa30EnemyUnitFilteredAdapter : AtomUnitTargetAdapterBase
        {
            internal static readonly TacticAtomMixTa30EnemyUnitFilteredAdapter Instance = new TacticAtomMixTa30EnemyUnitFilteredAdapter();
            TacticAtomMixTa30EnemyUnitFilteredAdapter() { }
            internal override string Shape { get { return TacticAtomMixShapeTa30EnemyUnitFiltered; } }
            internal override bool TryClassify(CardAbilitiesTruth.CardDto tc, int abilityIndex, int logicIndex, CardAbilitiesTruth.LogicDto lg, out AtomRowTargetSpec spec, out string why)
            {
                spec = null; why = null;
                if (lg == null || lg.chosenAbility != 10) return false;   // 只服务 ca10 伤害行
                string cw = TacticAtomMixTa30EnemyUnitFilteredCriteriaWhy(lg.targetCriteria);
                if (cw != null) { why = cw; return false; }
                spec = AtomRowTargetSpec.FromCriteria(Shape, AtomRowTargetSubject.Unit, lg.targetCriteria);
                return true;
            }
            // Resolve：基类默认 BuildRequest → 唯一共享契约 ResolveUnitTargets（ta30 直返档：chosen 非空 ⇒ Ok[chosen]，null ⇒ Empty；不筛不裁不掷骰）。
        }

        // ── 逐行路由：先注册适配器序，再 damage2 私有 crop（ca10），再本帧两个私有封闭适配器 ─────────────────────────────
        static AtomRowTargetAdapter TacticAtomMixClassify(CardAbilitiesTruth.CardDto tc, int li, CardAbilitiesTruth.LogicDto lg, out AtomRowTargetSpec spec, out string why)
        {
            spec = null; why = null;
            for (int a = 0; a < _atomRowTargetAdapterOrder.Count; a++)
            {
                var ad = _atomRowTargetAdapterOrder[a];
                AtomRowTargetSpec s; string aw;
                if (!ad.TryClassify(tc, 0, li, lg, out s, out aw)) continue;
                if (s == null) { why = "目标适配器 " + ad.Shape + " 认领但未给出规格"; return null; }
                spec = s; return ad;
            }
            AtomRowTargetSpec s2; string aw2;
            if (TacticDamageBulkTa10EnemyAllCropAdapter.Instance.TryClassify(tc, 0, li, lg, out s2, out aw2) && s2 != null) { spec = s2; return TacticDamageBulkTa10EnemyAllCropAdapter.Instance; }
            if (TacticAtomMixTa10EnemyAllTrait70Adapter.Instance.TryClassify(tc, 0, li, lg, out s2, out aw2) && s2 != null) { spec = s2; return TacticAtomMixTa10EnemyAllTrait70Adapter.Instance; }
            if (TacticAtomMixTa30EnemyUnitFilteredAdapter.Instance.TryClassify(tc, 0, li, lg, out s2, out aw2) && s2 != null) { spec = s2; return TacticAtomMixTa30EnemyUnitFilteredAdapter.Instance; }
            why = "logic[" + li + "] targetCriteria 非已注册/本帧封闭目标形状（ta=" + (lg.targetCriteria != null ? lg.targetCriteria.targetsAffected : -1) + "）";
            return null;
        }

        /// <summary>单行解码（只读；与 TryDecodeTruth 同一路由）。返回 null=成功并输出 kind/shape；否则 why。ca10 一律交既有 TacticDamageBulkHandler；其余按注册 handler 序三态分派。</summary>
        static string TacticAtomMixDecodeOneRow(CardDef card, CardAbilitiesTruth.CardDto tc, int li, out AtomRowComposerRowPlan row)
        {
            row = null;
            var ab = tc.abilities[0];
            var lg = ab.logic[li];
            AtomRowTargetSpec spec; string aw;
            AtomRowTargetAdapter adapter = TacticAtomMixClassify(tc, li, lg, out spec, out aw);
            if (adapter == null || spec == null) return aw ?? ("logic[" + li + "] 目标适配器未命中");
            var r = new AtomRowComposerRowPlan
            {
                AbilityIndex = 0, LogicIndex = li, Ca = lg.chosenAbility, Target = spec, TargetAdapter = adapter,
                Modifiers = AtomRowModifiers.FromLogic(lg), Logic = lg,
            };
            string cid = tc.id ?? "?";
            string display = string.IsNullOrEmpty(tc.name) ? cid : tc.name;
            var dc = new AtomRowDecodeContext
            {
                Card = card, Truth = tc, Ability = ab, AbilityIndex = 0, LogicIndex = li,
                CardId = cid, DisplayName = display, Target = spec,
            };
            if (lg.chosenAbility == 10)
            {
                // 既有 s513 damage2 行原子入口（不复制逻辑；固定 Normal/vo90 type5/fm∈{0,1}/休眠残键策略逐字沿用）。
                string dw; AtomRowDecodeOutcome oc = TacticDamageBulkHandler.Instance.TryDecodeRow(dc, r, out dw);
                if (oc != AtomRowDecodeOutcome.Accepted || r.Payload == null) return "logic[" + li + "] TacticDamageBulk " + (dw ?? oc.ToString());
                r.Handler = TacticDamageBulkHandler.Instance; r.Kind = r.Handler.Kind;
                row = r; return null;
            }
            // 其它 ca* 行：与内核 AtomComposerDecodeRowList 同一份注册表、同一三态分派（⛔ 不调内核 private、不改内核）。
            AtomRowHandler chosen = null; string rejectWhy = null;
            for (int h = 0; h < _atomRowHandlerOrder.Count; h++)
            {
                var handler = _atomRowHandlerOrder[h];
                string hw;
                AtomRowDecodeOutcome oc = handler.TryDecodeRow(dc, r, out hw);
                if (oc == AtomRowDecodeOutcome.NotMine) continue;
                if (oc == AtomRowDecodeOutcome.Rejected) { rejectWhy = hw ?? ("被原子 handler " + handler.Kind + " 拒认"); break; }
                chosen = handler; break;
            }
            if (chosen == null) return "logic[" + li + "] " + (rejectWhy != null ? rejectWhy : ("chosenAbility=" + lg.chosenAbility + " 不在已注册原子 {" + AtomComposerRegisteredKindList() + "}"));
            if (r.Payload == null) return "logic[" + li + "] 原子 handler " + chosen.Kind + " 接受但未产出载荷";
            r.Handler = chosen; r.Kind = chosen.Kind;
            row = r; return null;
        }

        // ── 运行期投影：单 ability 复用内置帧整卡审计；多 ability（后续均 trigger≠0）复用 damage2 只审 ability[0] 正文的投影审计 ──────────
        internal static string TacticAtomMixRuntimeProjectionWhy(CardDef card, CardAbilitiesTruth.CardDto tc, AtomRowComposerPlan plan)
        {
            if (card == null || tc == null || plan == null || tc.abilities == null) return "内部 truth/steps 为空";
            if (tc.abilities.Length == 1) return AtomTrigger0TacticFrame.Instance.RuntimeProjectionWhy(card, tc, plan);
            return TacticDamageBulkRuntimeProjectionWhy(card, tc, plan);
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════
        //  入口帧 · trigger0_tactic_atom_mix（Order=120；严格晚于全部既有战术正文帧；只接旧 owner 都不认领的混排整卡）
        // ════════════════════════════════════════════════════════════════════════════════════════════════
        internal sealed class TacticAtomMixTrigger0Frame : AtomRowEntryFrame
        {
            internal static readonly TacticAtomMixTrigger0Frame Instance = new TacticAtomMixTrigger0Frame();
            TacticAtomMixTrigger0Frame() { }
            internal override string FrameKey { get { return TacticAtomMixFrameKey; } }
            /// <summary>Order=120：内置(0)/TacticSelfBuff(-10)/BuffOthers2(5)/DamageBulk(5)/Reanimate/SummonVariant/UtilityBulk(100) 等全部先评估；本帧只在它们都不认领的残余上工作。</summary>
            internal override int Order { get { return 120; } }
            internal override int TriggerKind { get { return 0; } }
            internal override bool RequiresPayment { get { return false; } }
            internal override bool IsEligible(CardDef card, CardAbilitiesTruth.CardDto tc) { return card != null && tc != null && !string.IsNullOrEmpty(card.Id); }

            internal override bool TryDecodeTruth(CardDef card, CardAbilitiesTruth.CardDto tc, out AtomRowComposerPlan plan, out string why)
            {
                plan = null; why = null;
                if (card == null || string.IsNullOrEmpty(card.Id)) { why = "card 为空"; return false; }
                if (tc == null) { why = "truth 为空"; return false; }
                if (!string.Equals(card.Type, "tactic", StringComparison.OrdinalIgnoreCase)) { why = "runtime card.Type=" + (card.Type ?? "null") + "≠tactic（非普通战术不归本帧）"; return false; }
                if (card.SpellType != 0) { why = "runtime SpellType=" + card.SpellType + "≠0（只收普通战术 spellType0； Defence210/Poison230/Other90/260/265 另族不归本帧）"; return false; }
                string gw = TacticAtomMixCardGateWhy(tc);
                if (gw != null) { why = gw; return false; }
                string lw = TacticAtomMixLegacyOwnerWhy(card);
                if (lw != null) { why = lw; return false; }
                var ab = tc.abilities[0];
                var lgs = ab.logic;
                var steps = new List<AtomRowComposerRowPlan>(lgs.Length);
                for (int li = 0; li < lgs.Length; li++)
                {
                    AtomRowComposerRowPlan row; string rw = TacticAtomMixDecodeOneRow(card, tc, li, out row);
                    if (rw != null || row == null) { why = rw ?? ("logic[" + li + "] 行解码失败"); return false; }
                    if (row.Target == null || row.Target.Subject != AtomRowTargetSubject.Unit) { why = "logic[" + li + "] 目标适配器 " + (row.TargetAdapter != null ? row.TargetAdapter.Shape : "?") + " 非单位 Subject=" + (row.Target != null ? row.Target.Subject.ToString() : "null"); return false; }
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

            internal override string RuntimeProjectionWhy(CardDef card, CardAbilitiesTruth.CardDto tc, AtomRowComposerPlan plan)
            {
                string why = TacticAtomMixRuntimeProjectionWhy(card, tc, plan);
                if (why != null) TacticAtomMixNoteDrift(plan != null ? plan.CardId : (card != null ? card.Id : "?"), why);
                return why;
            }

            /// <summary>只读诊断用：不记 Drift、不改任何计数。</summary>
            internal string RuntimeProjectionWhyScratchForTest(CardDef card, CardAbilitiesTruth.CardDto tc, AtomRowComposerPlan plan)
            {
                return TacticAtomMixRuntimeProjectionWhy(card, tc, plan);
            }

            /// <summary>执行前守卫：与内置帧同一份（chosen 带 Synapse ⇒ 让回旧复读路；零计数零状态）。</summary>
            internal override bool PreExecutionGuard(AtomRowExecutionRequest req, AtomRowComposerPlan plan)
            {
                return AtomTrigger0TacticFrame.Instance.PreExecutionGuard(req, plan);
            }

            /// <summary>自有调度（⛔ 不调用 base.Dispatch ⇒ 不增减内置 v23 九计数）：runs++ → 逐行 steps++ → 既有 handler.ExecuteRow（按 truth 行序；ca10=Hurt / ca110=CtlDestroyOne / ca30 bt4=LineARemoveTraitOne …）→ hits/declined。</summary>
            internal override bool Dispatch(AtomRowExecutionRequest req, AtomRowComposerPlan plan, List<UnitState>[] resolved, out int fired)
            {
                fired = 0;
                if (req == null || req.Ctx == null || plan == null || plan.Steps == null) return false;
                var ctx = req.Ctx;
                int n = plan.Steps.Count;
                _tacticAtomMixRuns++;
                string sourceName = string.IsNullOrEmpty(req.Card != null ? req.Card.Name : null) ? plan.CardId : req.Card.Name;
                string byRoot = TacticAtomMixLogRoot + "·" + plan.CardId;
                string castToken = "atommix:" + plan.CardId + "#" + (++_tacticAtomMixCastSeq);
                int totalHits = 0;
                for (int i = 0; i < n; i++)
                {
                    var st = plan.Steps[i];
                    if (st == null || st.Handler == null) return false;
                    var targets = resolved != null && i < resolved.Length && resolved[i] != null ? resolved[i] : new List<UnitState>();
                    _tacticAtomMixSteps++;
                    string by = byRoot + "·step" + i;
                    var ec = new AtomRowExecuteContext
                    {
                        Ctx = ctx, Owner = req.Owner, Card = req.Card, Plan = plan, Step = st, StepIndex = i, Targets = targets, By = by, ByRoot = byRoot,
                        SourceName = sourceName, CastToken = castToken, Frame = plan.Frame, Binding = plan.Binding,
                    };
                    totalHits += st.Handler.ExecuteRow(ec);
                }
                fired = totalHits;
                _tacticAtomMixHits += totalHits;
                if (totalHits == 0) _tacticAtomMixDeclined++;
                ctx.Log(byRoot + "·tactic：" + TacticAtomMixFrameKey + " 普通战术 trigger0 正文多原子混排结算完成 " + n + " 步（truth 行序；逐行既有 handler 入口；fired=" + fired + "）；计数[" + TacticAtomMixCountersText() + "]");
                return true;
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════
        //  ForTest（只读诊断；与生产同一份帧/路由/调度/既有 handler）
        // ════════════════════════════════════════════════════════════════════════════════════════════════
        public sealed class TacticAtomMixSnapshot
        {
            public string CardId, Name, FrameKey;
            public int RowCount, CardMaxTargets, Targeted, CardType, Keyword;
            public string[] Kind, Shape, Ca, RowLogicCanons;
            public int[] CaNum, Ta, DmgAmount, DmgMax, DmgType, DmgVo, DmgRange;
        }

        static TacticAtomMixSnapshot TacticAtomMixSnapshotOf(AtomRowComposerPlan p)
        {
            var tc = p.Truth; int n = p.Steps.Count;
            var s = new TacticAtomMixSnapshot
            {
                CardId = p.CardId, Name = p.Name, FrameKey = p.FrameKey, RowCount = n, CardMaxTargets = tc.maxTargets, Targeted = tc.targeted, CardType = tc.cardType, Keyword = tc.keyword,
                Kind = new string[n], Shape = new string[n], Ca = new string[n], RowLogicCanons = new string[n], CaNum = new int[n], Ta = new int[n],
                DmgAmount = new int[n], DmgMax = new int[n], DmgType = new int[n], DmgVo = new int[n], DmgRange = new int[n],
            };
            for (int i = 0; i < n; i++)
            {
                var st = p.Steps[i];
                s.Kind[i] = st.Kind; s.Ca[i] = st.Ca.ToString() + ":" + st.Kind; s.CaNum[i] = st.Ca;
                s.Shape[i] = st.Target != null ? st.Target.Shape : null; s.Ta[i] = st.Target != null ? st.Target.Ta : -1;
                s.RowLogicCanons[i] = GtCanonLogic(st.Logic) ?? "";
                var dp = st.Payload as TacticDamageBulkPayload;
                if (dp != null) { s.DmgAmount[i] = dp.Amount; s.DmgMax[i] = dp.MaxAmount; s.DmgType[i] = dp.DamageType; s.DmgVo[i] = dp.ValueOptions; s.DmgRange[i] = dp.Range ? 1 : 0; }
            }
            return s;
        }

        /// <summary>纯 truth 解码诊断（占位 CardDef 只承载 id/name/SpellType0）。返回 null=NotMine/Rejected（why=原因），不计数不改状态。</summary>
        public static TacticAtomMixSnapshot TacticAtomMixDecodeTruthForTest(CardAbilitiesTruth.CardDto tc, out string why)
        {
            why = null;
            AtomComposerEnsureKernel();
            if (tc == null) { why = "truth 为空"; return null; }
            var ph = new CardDef(tc.id ?? "?", string.IsNullOrEmpty(tc.name) ? (tc.id ?? "?") : tc.name, "tactic", "", "common", "Test", 0, 0, 0, 0, spellType: 0);
            AtomRowComposerPlan plan;
            if (!TacticAtomMixTrigger0Frame.Instance.TryDecodeTruth(ph, tc, out plan, out why) || plan == null) return null;
            return TacticAtomMixSnapshotOf(plan);
        }

        /// <summary>对真 CardDef 跑生产同一帧解码+投影（只读）：返回 "PLAN rows=N projection=ok" 或 "NOTMINE: why"。</summary>
        public static string TacticAtomMixFrameDiagForTest(CardDef card)
        {
            AtomComposerEnsureKernel();
            var tc = card != null ? CardAbilitiesTruth.Find(card.Id) : null;
            if (tc == null) return "NOTRUTH";
            AtomRowComposerPlan plan; string why;
            if (!TacticAtomMixTrigger0Frame.Instance.TryDecodeTruth(card, tc, out plan, out why) || plan == null) return "NOTMINE: " + why;
            string pj = TacticAtomMixTrigger0Frame.Instance.RuntimeProjectionWhyScratchForTest(card, tc, plan);
            if (pj != null) return "DRIFT: " + pj;
            var sb = new StringBuilder("PLAN rows=" + plan.Steps.Count + " projection=ok");
            for (int i = 0; i < plan.Steps.Count; i++) { var st = plan.Steps[i]; sb.Append(" | step").Append(i).Append('=').Append(st.Kind).Append('@').Append(st.TargetShape); }
            return sb.ToString();
        }

        /// <summary>行级路由诊断（只读；不看卡级闸/旧 owner）：返回 "Accepted:kind:shape" 或 "Rejected: why"。ca10 只由 TacticDamageBulk 解码；其它按注册 handler 序。</summary>
        public static string TacticAtomMixRowDecodeForTest(CardDef card, int abilityIndex, int logicIndex, out string why)
        {
            why = null;
            AtomComposerEnsureKernel();
            if (card == null) { why = "card 为空"; return "Rejected"; }
            var tc = CardAbilitiesTruth.Find(card.Id);
            if (tc == null || tc.abilities == null || abilityIndex != 0 || tc.abilities[0] == null || tc.abilities[0].logic == null || logicIndex < 0 || logicIndex >= tc.abilities[0].logic.Length) { why = "只诊断 ability[0] 行"; return "Rejected"; }
            if (CardGateOnlyForRowDiag(tc) != null) { why = CardGateOnlyForRowDiag(tc); return "Rejected"; }
            AtomRowComposerRowPlan row; string rw = TacticAtomMixDecodeOneRow(card, tc, logicIndex, out row);
            if (rw != null || row == null) { why = rw; return "Rejected"; }
            return "Accepted:" + row.Kind + ":" + row.TargetShape;
        }
        static string CardGateOnlyForRowDiag(CardAbilitiesTruth.CardDto tc)
        {
            if (tc == null) return "truth 为空";
            if (tc.abilities == null || tc.abilities.Length < 1 || tc.abilities[0] == null || tc.abilities[0].logic == null || tc.abilities[0].logic.Length < 1) return "ability[0].logic 为空";
            if (tc.cardType != 20) return "cardType=" + tc.cardType + "≠20(Tactic)";
            return null;
        }

        /// <summary>真执行诊断：与生产 TryExecuteStructuredAtomTactic 同一帧路径（decode → 投影 → 守卫 → 预解 → 付费闸 → Dispatch）。返回 true=本帧已整卡结算。</summary>
        public static bool TacticAtomMixTryExecuteForTest(BattleContext ctx, int owner, CardDef card, CardAbilitiesTruth.CardDto tc, UnitState chosen, out int fired)
        {
            fired = 0;
            AtomComposerEnsureKernel();
            if (ctx == null || card == null || tc == null || owner < 0 || owner > 1) return false;
            var frame = TacticAtomMixTrigger0Frame.Instance;
            AtomRowComposerPlan plan; string why;
            if (!frame.TryDecodeTruth(card, tc, out plan, out why) || plan == null) return false;
            string pj = frame.RuntimeProjectionWhy(card, tc, plan);
            if (pj != null) return false;
            var req = new AtomRowExecutionRequest { Ctx = ctx, Owner = owner, Card = card, Chosen = chosen };
            if (!frame.PreExecutionGuard(req, plan)) return false;
            List<UnitState>[] resolved;
            if (!frame.PreResolveTargets(req, plan, out resolved)) return false;
            string deny;
            if (!frame.TryPayGate(req, plan, out deny)) return false;
            plan.CardId = card.Id; plan.Name = string.IsNullOrEmpty(card.Name) ? (string.IsNullOrEmpty(tc.name) ? card.Id : tc.name) : card.Name; plan.Truth = tc; plan.Frame = frame; plan.FrameKey = TacticAtomMixFrameKey; plan.Lane = AtomLaneRowComposer;
            return frame.Dispatch(req, plan, resolved, out fired);
        }
    }
}
