// StructuredAbility_AtomComposer_TacticDrawNext.cs — 会话516 · 线 draw_next：普通战术 trigger0「纯抽牌正文」扩面帧（B570）
//
// ── 范围（只认 live truth 形状，⛔ 无卡号白名单；不改旧 owner/旧断言/truth/Resources）────────────────────────────────
//   只收「整段普通打出正文全部是 ca0 drawCard 行」的普通战术：cardType=20、runtime Type=tactic 且非 Defence(SpellType210)、
//   card-level maxTargets∈[0,16] 仅展示元数据（真裁只看行 targetCriteria.maxTargets）；cardTraits 缺席/空 或仅 ephemeral(5,0)；
//   ability[0] trigger==0 头全零、ability 级 target/acting/board/multiCount criteria 全中性、logic 非空且**每一行** chosenAbility==0；
//   其余 abilities 若存在必须不是 trigger0（如 trigger600/605/145 的后续/付费能力，由各自触发时点的既有 owner 负责；本帧不执行也不宣称闭合）。
//   ⛔ 不认任何含非 ca0 行的正文（ca30 buffOthers/ca10/ca20/ca60/ca100/ca250/ca320/ca300…一律让回各自 lane）；⛔ 不碰选择窗（selectFromChooseResolution=1 即 D1 拒认）。
//
// ── 原版第一权威（d:/2/tools/decomp_full/，只读实读；s512 draw2 已读，本轮复核）────────────────────────────────────────
//   · AbilityLogic__PlayAbility.c:1439-1454（case 0）：chosenAbility==0 → AbilityLogic__AddDrawCard(thisCard, bm, EffectLogic, isPlayer, local_178, possibleTargets, &abilityTargetsToSave)；
//       随后走公共出口 LAB_18081cc87 → SetPreviousAbilityTargets(abilityTargetsToSave) → return；**不读**同行 damage/heal/buff/handBuff/manaBuff/summon。
//   · AbilityLogic__AddDrawCard.c:19-40（ta==any 支）：`*(int*)(targetCriteria+0x10)==0` ⇒ 循环 param_5(local_178) 次 BattleManager__AddDrawCard；
//       再 GetNextCardsInDeck(isPlayer, param_5) → AddRange 进目标表（抽到的牌成为 previous targets）；param_5<1 或 bm/card 空走 FUN_1803f47a0 抛出（不静默）。
//   · AbilityLogic__AddDrawCard.c:42-68（else 支）：遍历 possibleTargets（ta65 己方牌库过滤候选），target.isPlayer==param_4 的逐张 AddDrawSpecificCard 并入目标表；param_5(fm) 不参与张数。
//   · AbilityLogic__PlayAbility.c:185-237：local_178 = multiplier 中性时 1；`if (0<fm) local_178 *= fm`。本帧只收 multiplier 严格中性 ⇒ 顶抽张数 = fm>0?fm:1。
//   · AbilityLogic__SetPreviousAbilityTargets.c：静态表整表覆盖；本帧正文仅 ca0 行、执行后由既有 handler 处理抽牌动作（不额外写 previous targets：本帧不认领任何消费 previous targets 的后续行）。
//   抽牌/定向抽/手牌上限/满手进墓/牌库空疲劳/洗回/广播/独立计数：**全部复用既有已验证原子** LineA.DrawExpanded（payload = LineADrawExpandedPayload，执行 = LineADrawExpandedHandler.ExecuteRow）：
//       · 顶抽 → RuleCore.Draw(ctx, side) 逐张（唯一抽牌原语）；pa∈{0 Both 先施放方后另一方,10 Self,20 Enemy}。
//       · 定向抽 ta65 → Dd2DrawSpecificInstance 唯一指定牌原语（内部仍走 RuleCore.Draw 同批原语）；候选=施放方己方牌库顶→底 includeMinions/includeSpells/keywordFilter/maxTargets；
//         候选≤上限不裁不掷骰；超过时逐次 ctx.GetRandomInt(0,当前个数) 无放回；无合格牌不抽不疲劳。
//   本帧与旧 LineA.DrawExpanded 的差别只在**入口帧的封闭形状**：
//       (1) 允许卡级 maxTargets≠0（ASH53=5/SOR58=1/c4ff=1；旧内置/SelfBuff 等把 maxTargets≠0 当卡级闸直接拒）；
//       (2) 允许整卡除唯一 trigger0 正文外带非 trigger0 兄弟 ability（ASH53 ab1 trigger600、SOR58 ab1 trigger605、dcbd ab1 trigger145）；
//       (3) 允许 cardTraits 仅 ephemeral(5,0)（dcbd/c4ff；静态离场层仍归既有静态特性路，本帧不施加/不摘除）；
//       (4) 允许 held-back 休眠残键（ca0 支不读的兄弟块）里「静态 buff 残形」与既有封闭 damage 残形：只入闸/日志/投影核对，⛔ 绝不施加（c4ff：damage{2..2 Normal vo0} + buff{bt1 untilPlayerTurnStart=1 rangeAttackChange=-2}）。
//           bt1 残形允许负增量（ca0 根本不读 buff；休眠残键的符号无意义），其余旗标/valueOptions/文本/附魔仍须中性；bt3 沿用既有休眠解码器；bt2 等其它 buffType 本帧仍拒（TAU57 的 bt2 costChange 残键 ⇒ 留分诊）。
//       旧 LineA.DrawExpanded 生产闸/旧 LineA.Draw/内置帧**零改动**：它们仍按原口径处理自己的卡；本帧 Order=110 只认纯抽牌正文（既有帧都不认领的形状），AtomMix(120) 仍为末帧（保留旧诊断串）。
//   运行期投影：复用 TacticDamageBulkRuntimeProjectionWhy（同一份只读审计：runtime 卡种/Targeted/CardTraits、整卡 TriggerAbilityIndices、TriggerAbilityRowsOf(0)、
//       ability[0] 每行 36 格 criteria、abilityDamage 逐格、行 handler 投影钩、abilityBuffs/handBuff 旁表镜像、逐行 summon 镜像、闸列/unitConditions）；
//       本帧 handler=LineADrawExpandedHandler，其行级钩核对 abilityHeal 列必须为空；默认 RuntimeManaProjectionWhy 核对 runtime abilityMana 为空。任一不符 ⇒ 本帧独立 Drift++（同卡同因去重）+ 内核 NoteDrift ⇒ 整卡 false 零计数零状态。
//   执行：自有 Dispatch（⛔ 不调用 base.Dispatch ⇒ 不增减内置 v23 九计数/旧 _atomKit/旧 lane 计数）：runs++ → 逐行 steps++ → handler.ExecuteRow（唯一原语）→ hits/declined。
//       fired = 抽牌命中计数：顶抽记实际调用 RuleCore.Draw 次数（ctx.IsOver 后跳过不再计）；定向抽记 Dd2DrawSpecificInstance 成功张数。
//   接线：AtomComposer.AtomComposerEnsureKernel 末尾 +1 行 RegisterRowComposerTacticDrawNext()；ResetStructuredAtomRowComposerForTest 尾 +1 行 ResetTacticDrawNextCounters()。
// =====================================================================================================================
using System;
using System.Collections.Generic;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        internal const string TacticDrawNextFrameKey = "trigger0_tactic_draw_next";
        internal const string TacticDrawNextLogRoot = "原子引擎[DrawNext]";
        internal const string TacticDrawNextShape = "drawnext_ca0_draw";
        internal const string TacticDrawNextModeTop = "top";
        internal const string TacticDrawNextModeTutor = "tutor";

        /// <summary>本帧私有载荷：直接复用既有抽牌原子 LineADrawExpandedPayload（同 partial 可访问）。</summary>
        // （不另立平行 payload 类型；行绑定 handler = LineADrawExpandedHandler.Instance。）

        // ── 独立计数（只经本文件读写；不触碰内置 v23 九计数 / 旧 _atomKit / v21 / 旧原子计数）──────────────────────
        static int _tacticDrawNextRuns, _tacticDrawNextSteps, _tacticDrawNextHits, _tacticDrawNextDeclined, _tacticDrawNextDriftRejects, _tacticDrawNextCastSeq;
        static readonly HashSet<string> _tacticDrawNextDriftNoted = new HashSet<string>(StringComparer.Ordinal);

        public static int StructuredTacticDrawNextRunsForTest { get { return _tacticDrawNextRuns; } }
        public static int StructuredTacticDrawNextStepsForTest { get { return _tacticDrawNextSteps; } }
        public static int StructuredTacticDrawNextHitsForTest { get { return _tacticDrawNextHits; } }
        public static int StructuredTacticDrawNextDeclinedForTest { get { return _tacticDrawNextDeclined; } }
        public static int StructuredTacticDrawNextDriftRejectsForTest { get { return _tacticDrawNextDriftRejects; } }
        public static bool StructuredTacticDrawNextFrameRegisteredForTest { get { AtomComposerEnsureKernel(); return _atomRowEntryFramesByKey.ContainsKey(TacticDrawNextFrameKey); } }

        public static void ResetStructuredTacticDrawNextForTest() { ResetTacticDrawNextCounters(); }
        internal static void ResetTacticDrawNextCounters()
        {
            _tacticDrawNextRuns = 0; _tacticDrawNextSteps = 0; _tacticDrawNextHits = 0; _tacticDrawNextDeclined = 0; _tacticDrawNextDriftRejects = 0; _tacticDrawNextCastSeq = 0;
            _tacticDrawNextDriftNoted.Clear();
        }
        static string TacticDrawNextCountersText()
        {
            return "runs=" + _tacticDrawNextRuns + " steps=" + _tacticDrawNextSteps + " hits=" + _tacticDrawNextHits + " declined=" + _tacticDrawNextDeclined + " drift=" + _tacticDrawNextDriftRejects;
        }
        static void TacticDrawNextNoteDrift(string cardId, string why)
        {
            string key = (cardId ?? "?") + "|" + (why ?? "?");
            if (!_tacticDrawNextDriftNoted.Add(key)) return;
            _tacticDrawNextDriftRejects++;
            UnityEngine.Debug.LogWarning("[B570DRAWN] " + TacticDrawNextFrameKey + "「" + (cardId ?? "?") + "」运行期投影漂移（" + why + "）⇒ 整卡回落旧路（⛔ 不半执行、不计 runs/steps/hits）。");
        }

        /// <summary>内核接线（仅由 AtomComposerEnsureKernel 末尾调用一次）：只追加注册本帧；⛔ 不注册/不改任何 handler/目标适配器（零全局表改动）。</summary>
        internal static void RegisterRowComposerTacticDrawNext()
        {
            AtomComposerRegisterEntryFrame(TacticDrawNextTrigger0Frame.Instance);
        }

        // ── 休眠残键封闭闸（只入闸/日志/投影，⛔ 绝不施加；ca0 支不读兄弟块，见 PlayAbility.c:1439-1454）──────────────
        /// <summary>ca0 行休眠 buff 残形：bt1 静态属性残键（增量可为负；⛔ 非活动 AddStats，绝不交给 Scb/Tsb），或既有 bt3 休眠解码器；其余 buffType 拒认。</summary>
        internal static string TacticDrawNextDormantBuffWhy(CardAbilitiesTruth.BuffDto b)
        {
            if (b == null || PilotTruthBuffNeutral(b)) return null;
            if (b.buffType == 1)
            {
                if (!AtomCodex145BuffOtherFieldsZero(b)) return "休眠 buff(bt1) 夹带旗标/文本/附魔（doNotStack/permanentBuff/extrinsic/markOfChaos/…/effectText/enchantment 须全中性）";
                if (b.trait != 0 || b.traitValue != 0) return "休眠 buff(bt1) 夹带 trait/traitValue";
                if (b.meleeAttackValueOptions != 0 || b.rangeAttackValueOptions != 0 || b.armourValueOptions != 0 || b.healthValueOptions != 0) return "休眠 buff(bt1) 动态取值选项≠0（只收固定常数残键）";
                if (b.costChange != 0 || b.costValueOptions != 0 || b.randomValueChange != 0) return "休眠 buff(bt1) 夹带 cost/random";
                int ex; string ew = AtomRowComposerDecodeExpiry(b, out ex);
                if (ew != null) return "休眠 buff(bt1) " + ew;
                if (b.meleeAttackChange == 0 && b.rangeAttackChange == 0 && b.armourChange == 0 && b.healthChange == 0) return "休眠 buff(bt1) 全零增量（既非中性也非残形）";
                return null;   // 只入闸；⛔ 不施加
            }
            if (b.buffType == 3)
            {
                int tn, tv, dm, dr, da, dh, ex;
                string w = AtomRowComposerDecodeDormantBuff(b, out _, out tn, out tv, out dm, out dr, out da, out dh, out ex);
                return w == null ? null : ("休眠 buff(bt3)：" + w);
            }
            return "休眠 buff buffType=" + b.buffType + " 不在已核残键形状 {bt1 静态属性残键, bt3 addTrait}";
        }

        /// <summary>ta65 定向抽 filters 封闭闸（与既有 LineADrawExpandedHandler 同一口径，逐格；因该私有方法在嵌套类内不可从外层直调，此处同口径复述并独立冻结）。
        /// 只开放盾牌牌库过滤用到的格：friendlyUnits=1 / enemyUnits=0 / includeMinions / includeSpells / keywordFilter / maxTargets / targetSelectMethod=0；其余非中性一律拒认。</summary>
        static string TacticDrawNextTutorCriteriaWhy(CardAbilitiesTruth.CriteriaDto c)
        {
            if (c == null) return "targetCriteria 缺席（ta65 必须有过滤格）";
            if (c.targetsAffected != 65) return "targetsAffected=" + c.targetsAffected + "≠65";
            if (c.friendlyUnits != 1 || c.enemyUnits != 0) return "定向抽只收 friendlyUnits=1∧enemyUnits=0（己方牌库）；实际 " + c.friendlyUnits + "/" + c.enemyUnits;
            if (c.includeMinions != 0 && c.includeMinions != 1) return "includeMinions=" + c.includeMinions + "∉{0,1}";
            if (c.includeSpells != 0 && c.includeSpells != 1) return "includeSpells=" + c.includeSpells + "∉{0,1}";
            if (c.includeMinions == 0 && c.includeSpells == 0) return "includeMinions/includeSpells 同为 0（无候选卡种类）";
            if (c.keywordFilter < 0) return "keywordFilter=" + c.keywordFilter + "<0";
            if (c.maxTargets < 0) return "maxTargets=" + c.maxTargets + "<0";
            if (c.targetSelectMethod != 0) return "targetSelectMethod=" + c.targetSelectMethod + "≠0（只收默认无放回随机裁剪）";
            if (c.selectFromChooseResolution != 0) return "selectFromChooseResolution=" + c.selectFromChooseResolution + "≠0（交互选牌窗 D1 不归本原子）";
            if (c.includeHero != 0 || c.includeWhispers != 0 || c.includeWeapons != 0 || c.includeRemnants != 0 || c.includeHeroParts != 0 || c.includeSelf != 0
                || c.excludeNotSelf != 0 || c.excludeSimilarCards != 0 || c.excludeTargetted != 0 || c.excludeFriendlyHero != 0 || c.excludeEnemyHero != 0)
                return "夹带其它 include/exclude 牌种旗标";
            if (c.chosenArmy != 0 || c.armyFilter != 0 || c.excludeRace != 0 || c.traitsFilter != 0 || c.excludeTrait != 0 || c.conditionsFilter != 0 || c.excludeCondition != 0)
                return "夹带阵营/特性/条件筛选（未在 ta65 牌库卡上实读建模）";
            if (c.attackFilter != 0 || c.attackFilterOption != 0 || c.currentHealthFilter != 0 || c.currentHealthFilterOption != 0 || c.manaCostFilter != 0 || c.manaCostFilterOption != 0 || c.rarityFilter != 0 || c.rarityFilterOption != 0)
                return "夹带数值/稀有度筛选";
            if (c.spellType != 0) return "spellType=" + c.spellType + "≠0";
            if (c.playerTurn != 0 || c.countOptions != 0 || c.triggerIf != 0 || c.referenceValue != 0) return "夹带 board-only 标量";
            if (c.filterSpecificCards != null && c.filterSpecificCards.Length > 0) return "filterSpecificCards 非空";
            if (c.excludeEnchantments != null && c.excludeEnchantments.Length > 0) return "excludeEnchantments 非空";
            if (c.countCriteria != null && !AtomRowComposerCriteriaStrictNeutral(c.countCriteria.ToCriteriaDto())) return "夹带 countCriteria";
            return null;
        }

        /// <summary>本帧纯 truth 行解码（不改 truth；输出既有 LineADrawExpandedPayload，由既有 handler 执行）。</summary>
        static bool TacticDrawNextDecodeRow(CardAbilitiesTruth.CardDto tc, int logicIndex, CardAbilitiesTruth.LogicDto lg, out LineADrawExpandedPayload payload, out string why)
        {
            payload = null; why = null;
            if (lg == null) { why = "logic[" + logicIndex + "] 为 null"; return false; }
            if (lg.chosenAbility != 0) { why = "logic[" + logicIndex + "] chosenAbility=" + lg.chosenAbility + "≠0 drawCard（正文须全为 ca0 抽牌行）"; return false; }
            // ① 共同前导（PlayAbility.c:185-237）：只收 multiplier 严格中性；fm 只可 ≥0；概率 0/100 必中不掷骰；checkIfCasterInPlay 不建模。
            if (!AtomRowComposerCriteriaStrictNeutral(lg.multiplier)) { why = "drawCard multiplier 非严格中性（动态张数/特性和不归本形）"; return false; }
            if (lg.furtherMultiplier < 0) { why = "drawCard furtherMultiplier=" + lg.furtherMultiplier + "<0"; return false; }
            if (lg.playersAffected != 0 && lg.playersAffected != 10 && lg.playersAffected != 20) { why = "drawCard playersAffected=" + lg.playersAffected + "∉{0 Both,10 Self,20 Enemy}"; return false; }
            if (lg.chanceOfHappening != 0 && lg.chanceOfHappening != 100) { why = "drawCard chanceOfHappening=" + lg.chanceOfHappening + "∉{0,100}（需掷骰概率不归本形）"; return false; }
            if (lg.checkIfCasterInPlay != 0) { why = "drawCard checkIfCasterInPlay=" + lg.checkIfCasterInPlay + "≠0（在场条件闸未建模）"; return false; }
            // ② 同行休眠残键封闭闸（只入闸；⛔ 不施加）：damage/heal 沿用既有封闭残形；buff 用本帧 TacticDrawNextDormantBuffWhy；handBuff/manaBuff/summon 仍只收中性。
            string dw = AtomBuiltinDormantDamageWhy(lg.damage);
            if (dw != null) { why = "drawCard 同行休眠 damage：" + dw; return false; }
            int dh = 0;
            string hw = AtomBuiltinDormantHealWhy(lg, out dh);
            if (hw != null) { why = "drawCard 同行休眠 heal：" + hw; return false; }
            string bw = TacticDrawNextDormantBuffWhy(lg.buff);
            if (bw != null) { why = "drawCard 同行" + bw; return false; }
            if (!AtomRowComposerHandBuffNeutral(lg.handBuff)) { why = "drawCard 同行 handBuff 非中性（休眠残块本帧只收 damage/buff）"; return false; }
            if (!PilotTruthManaNeutral(lg.manaBuff)) { why = "drawCard 同行 manaBuff 非中性（休眠残块本帧只收 damage/buff）"; return false; }
            if (!PilotTruthSummonNeutral(lg.summon)) { why = "drawCard 同行 summon 非中性（休眠残块本帧只收 damage/buff）"; return false; }
            int dormantDamage = !PilotTruthDamageNeutral(lg.damage) ? lg.damage.minDamage : 0;
            var c = lg.targetCriteria;
            int ta = c != null ? c.targetsAffected : 0;
            // ③ 分支一：ta==any(0) 牌库顶普通抽（AddDrawCard.c:19-40）；残格在 ta==any 支不改抽法（GetTargets 不收集、只按 param_5 抽顶）。
            if (ta == 0)
            {
                payload = new LineADrawExpandedPayload
                {
                    Mode = TacticDrawNextModeTop, DrawCount = lg.furtherMultiplier > 0 ? lg.furtherMultiplier : 1, PlayersAffected = lg.playersAffected, FurtherMultiplier = lg.furtherMultiplier,
                    DormantDamage = dormantDamage, DormantHeal = dh,
                };
                return true;
            }
            // ④ 分支二：ta==65 inDeckFiltered 己方牌库定向抽（AddDrawCard.c:42-68）；只收既有已验证封闭 filters；fm 不改指定牌支张数。
            if (ta != 65) { why = "drawCard targetsAffected=" + ta + "∉{0(any 顶抽),65(inDeckFiltered 定向抽)}"; return false; }
            if (lg.playersAffected != 0 && lg.playersAffected != 10) { why = "定向抽只收 pa∈{0,10}（possibleTargets 只含施放方己方牌库；pa=" + lg.playersAffected + "）"; return false; }
            string cw = TacticDrawNextTutorCriteriaWhy(c);
            if (cw != null) { why = "定向抽 " + cw; return false; }
            payload = new LineADrawExpandedPayload
            {
                Mode = TacticDrawNextModeTutor, DrawCount = 0, PlayersAffected = lg.playersAffected, FurtherMultiplier = lg.furtherMultiplier,
                MaxTargets = c.maxTargets, IncludeMinions = c.includeMinions, IncludeSpells = c.includeSpells, KeywordFilter = c.keywordFilter,
                DormantDamage = dormantDamage, DormantHeal = dh,
            };
            return true;
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════
        //  入口帧 · trigger0_tactic_draw_next（Order=110：晚于内置/伤害/BuffOthers/Utility 等既有帧，早于 AtomMix=120；只兜底纯抽牌正文）
        //  Order 选 110 而非 130：AtomComposerDecodeAnyFrame 把「最后一帧的 why」当诊断输出；若本帧排最后，会把 SW54/EC41 等与本帧无关卡的旧诊断串盖掉（B533 两条纯诊断回归）。
        //  排 110 让 AtomMix(120) 仍是最后一帧，旧诊断逐字保留；本帧只接受纯抽牌正文，既有任何帧能认领的卡都不会被本帧截走（真执行顺序只取首个解码成功的帧）。
        // ════════════════════════════════════════════════════════════════════════════════════════════════
        internal sealed class TacticDrawNextTrigger0Frame : AtomRowEntryFrame
        {
            internal static readonly TacticDrawNextTrigger0Frame Instance = new TacticDrawNextTrigger0Frame();
            TacticDrawNextTrigger0Frame() { }
            internal override string FrameKey { get { return TacticDrawNextFrameKey; } }
            internal override int Order { get { return 110; } }
            internal override int TriggerKind { get { return 0; } }
            internal override bool RequiresPayment { get { return false; } }
            internal override bool IsEligible(CardDef card, CardAbilitiesTruth.CardDto tc) { return card != null && tc != null && !string.IsNullOrEmpty(card.Id); }

            internal override bool TryDecodeTruth(CardDef card, CardAbilitiesTruth.CardDto tc, out AtomRowComposerPlan plan, out string why)
            {
                plan = null; why = null;
                if (card == null || string.IsNullOrEmpty(card.Id)) { why = "card 为空"; return false; }
                if (tc == null) { why = "truth 为空"; return false; }
                if (!string.Equals(card.Type, "tactic", StringComparison.OrdinalIgnoreCase)) { why = "runtime card.Type=" + (card.Type ?? "null") + "≠tactic（非普通战术不归本帧）"; return false; }
                if (card.SpellType == 210) { why = "runtime SpellType=210(Defence)（防御卡不归本帧）"; return false; }
                // 卡级 + ability[0] 头闸复用既有封闭 gate（cardType20 / hasActive,hasAlt=0 / keyword0 / targeted∈{0,1} / maxTargets∈[0,16] / cardTraits仅ephemeral(5,0) /
                //   ability[0] trigger0 头全零 + ability 级四 criteria 中性 / 其它 ability 不得也是 trigger0）。任何一条不符 ⇒ NotMine 静默让回旧路/其它 lane。
                string gw = TacticDamageBulkCardGateWhy(tc);
                if (gw != null) { why = gw; return false; }
                // 旧 owner 优先：旧结构化 DrawDeck 波1（B06）已认领的纯抽牌战术（UM36 Hero's Respite：trigger0 单行 ca0 pa10 fm2）逐字让回旧 lane，⛔ 不抢旧 owner。
                if (StructuredDrawDeckOwnsTacticCard(card)) { why = "旧结构化 DrawDeck owner 优先（让回旧 lane：UM36 等旧白名单卡）"; return false; }
                var ab = tc.abilities[0];
                var lgs = ab.logic;
                if (lgs.Length < 1) { why = "ability[0].logic 为空"; return false; }
                var steps = new List<AtomRowComposerRowPlan>(lgs.Length);
                for (int li = 0; li < lgs.Length; li++)
                {
                    var lg = lgs[li];
                    LineADrawExpandedPayload pl; string dw;
                    if (!TacticDrawNextDecodeRow(tc, li, lg, out pl, out dw)) { why = dw; return false; }
                    var c = lg.targetCriteria;
                    var spec = new AtomRowTargetSpec { Shape = LineADrawExpandedShape, Ta = c != null ? c.targetsAffected : 0, Subject = AtomRowTargetSubject.Player, Criteria = c };
                    var row = new AtomRowComposerRowPlan
                    {
                        AbilityIndex = 0, LogicIndex = li, Ca = 0, Kind = LineADrawExpandedKind, Target = spec, Modifiers = AtomRowModifiers.FromLogic(lg),
                        Payload = pl, Logic = lg, Handler = LineADrawExpandedHandler.Instance, TargetAdapter = LineACa0DrawExpandedAdapter.Instance,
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

            /// <summary>运行期投影（只读）：复用 TacticDamageBulkRuntimeProjectionWhy 同一套整卡/逐行审计体（本帧 trigger0 正文恒在 ability[0]，handler=LineADrawExpandedHandler 走其行级钩）。
            /// 不符 ⇒ 本帧独立 Drift++（去重）+ 内核 NoteDrift + 整卡 false 零计数零状态零 RNG。</summary>
            internal override string RuntimeProjectionWhy(CardDef card, CardAbilitiesTruth.CardDto tc, AtomRowComposerPlan plan)
            {
                string why = TacticDamageBulkRuntimeProjectionWhy(card, tc, plan);
                if (why != null) TacticDrawNextNoteDrift(plan != null ? plan.CardId : (card != null ? card.Id : "?"), why);
                return why;
            }

            /// <summary>只读诊断用：同一审计但不记 Drift、不改任何计数。</summary>
            internal string RuntimeProjectionWhyScratchForTest(CardDef card, CardAbilitiesTruth.CardDto tc, AtomRowComposerPlan plan)
            {
                return TacticDamageBulkRuntimeProjectionWhy(card, tc, plan);
            }

            /// <summary>执行前守卫（同内置帧口径）：点定目标带 Synapse(突触) ⇒ 让回旧复读路（零计数零状态）。</summary>
            internal override bool PreExecutionGuard(AtomRowExecutionRequest req, AtomRowComposerPlan plan)
            {
                if (req == null || req.Ctx == null || plan == null) return false;
                var chosen = req.Chosen;
                if (chosen != null && chosen.Has(KeywordTable.Synapse))
                {
                    req.Ctx.Log("原子引擎[" + TacticDrawNextFrameKey + "]·" + plan.CardId + "：chosen 带突触（Synapse）⇒ 不认领、让回旧复读路（零计数、零状态）");
                    return false;
                }
                return true;
            }

            /// <summary>自有调度（⛔ 不调用 base.Dispatch ⇒ 不增减内置 v23 九计数）：runs++ → 逐行 steps++ → 既有 LineADrawExpandedHandler.ExecuteRow（唯一原语）→ hits/declined。</summary>
            internal override bool Dispatch(AtomRowExecutionRequest req, AtomRowComposerPlan plan, List<UnitState>[] resolved, out int fired)
            {
                fired = 0;
                if (req == null || req.Ctx == null || plan == null || plan.Steps == null) return false;
                var ctx = req.Ctx;
                int n = plan.Steps.Count;
                _tacticDrawNextRuns++;
                string sourceName = string.IsNullOrEmpty(req.Card != null ? req.Card.Name : null) ? plan.CardId : req.Card.Name;
                string byRoot = TacticDrawNextLogRoot + "·" + plan.CardId;
                string castToken = "atomdrn:" + plan.CardId + "#" + (++_tacticDrawNextCastSeq);
                int totalHits = 0;
                for (int i = 0; i < n; i++)
                {
                    var st = plan.Steps[i];
                    if (st == null || st.Handler == null) return false;
                    var targets = resolved != null && i < resolved.Length && resolved[i] != null ? resolved[i] : new List<UnitState>();
                    _tacticDrawNextSteps++;
                    string by = byRoot + "·step" + i;
                    var ec = new AtomRowExecuteContext
                    {
                        Ctx = ctx, Owner = req.Owner, Card = req.Card, Plan = plan, Step = st, StepIndex = i, Targets = targets, By = by, ByRoot = byRoot,
                        SourceName = sourceName, CastToken = castToken, Frame = plan.Frame, Binding = plan.Binding,
                    };
                    totalHits += st.Handler.ExecuteRow(ec);
                }
                fired = totalHits;
                _tacticDrawNextHits += totalHits;
                if (totalHits == 0) _tacticDrawNextDeclined++;
                ctx.Log(byRoot + "·tactic：" + TacticDrawNextFrameKey + " 普通战术 trigger0 纯抽牌正文结算完成 " + n + " 步（复用既有唯一抽牌原子 LineA.DrawExpanded：顶抽→RuleCore.Draw；ta65→Dd2DrawSpecificInstance；fired=" + fired + "）；计数[" + TacticDrawNextCountersText() + "]");
                return true;
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════
        //  ForTest（只读/诊断；与生产共用同一帧/解码/投影/调度/原语，⛔ 生产侧别调）
        // ════════════════════════════════════════════════════════════════════════════════════════════════
        public sealed class TacticDrawNextSnapshot
        {
            public string CardId, Name, FrameKey, AbilityCanon;
            public int RowCount, CardType, Keyword, Targeted, MaxTargets, AbilityCount;
            public string[] RowLogicCanons, Mode, Kind;
            public int[] Ca, Ta, DrawCount, PlayersAffected, FurtherMultiplier, IncludeMinions, IncludeSpells, KeywordFilter, TutorMaxTargets, DormantDamage, DormantHeal;
        }

        static TacticDrawNextSnapshot TacticDrawNextSnapshotOf(AtomRowComposerPlan p)
        {
            var tc = p.Truth; int n = p.Steps.Count;
            var s = new TacticDrawNextSnapshot
            {
                CardId = p.CardId, Name = p.Name, FrameKey = p.FrameKey, RowCount = n, CardType = tc.cardType, Keyword = tc.keyword, Targeted = tc.targeted, MaxTargets = tc.maxTargets,
                AbilityCount = tc.abilities != null ? tc.abilities.Length : 0, AbilityCanon = tc.abilities != null && tc.abilities.Length > 0 ? GtCanonAbility(tc.abilities[0]) : null,
                RowLogicCanons = new string[n], Mode = new string[n], Kind = new string[n], Ca = new int[n], Ta = new int[n], DrawCount = new int[n], PlayersAffected = new int[n],
                FurtherMultiplier = new int[n], IncludeMinions = new int[n], IncludeSpells = new int[n], KeywordFilter = new int[n], TutorMaxTargets = new int[n], DormantDamage = new int[n], DormantHeal = new int[n],
            };
            for (int i = 0; i < n; i++)
            {
                var st = p.Steps[i];
                s.Kind[i] = st.Kind; s.Ca[i] = st.Ca; s.Ta[i] = st.Target != null ? st.Target.Ta : -1; s.RowLogicCanons[i] = GtCanonLogic(st.Logic) ?? "";
                var pl = st.Payload as LineADrawExpandedPayload;
                if (pl != null)
                {
                    s.Mode[i] = pl.Mode; s.DrawCount[i] = pl.DrawCount; s.PlayersAffected[i] = pl.PlayersAffected; s.FurtherMultiplier[i] = pl.FurtherMultiplier;
                    s.IncludeMinions[i] = pl.IncludeMinions; s.IncludeSpells[i] = pl.IncludeSpells; s.KeywordFilter[i] = pl.KeywordFilter; s.TutorMaxTargets[i] = pl.MaxTargets;
                    s.DormantDamage[i] = pl.DormantDamage; s.DormantHeal[i] = pl.DormantHeal;
                }
            }
            return s;
        }

        /// <summary>ForTest 纯 truth 解码（同一 TryDecodeTruth；占位 CardDef 只承载 id/name/tactic 类型）。返回 null=NotMine/Rejected（why 为原因），零计数零 Drift。</summary>
        public static TacticDrawNextSnapshot TacticDrawNextDecodeTruthForTest(CardAbilitiesTruth.CardDto tc, out string why)
        {
            why = null;
            if (tc == null) { why = "truth 为空"; return null; }
            var placeholder = TacticUtilitySynthCard(tc);
            AtomComposerEnsureKernel();
            AtomRowComposerPlan plan;
            if (!TacticDrawNextTrigger0Frame.Instance.TryDecodeTruth(placeholder, tc, out plan, out why) || plan == null) return null;
            return TacticDrawNextSnapshotOf(plan);
        }

        /// <summary>ForTest：以给定 truth DTO 驱动同一帧真实执行体（TryDecodeTruth → PreExecutionGuard → PreResolveTargets → TryPayGate → Dispatch；同一 handler/原语/计数）。不查 truth 文件、不绕过形状闸。</summary>
        public static bool TacticDrawNextTryExecuteForTest(BattleContext ctx, int owner, CardDef card, CardAbilitiesTruth.CardDto tc, UnitState chosen, out int fired)
        {
            fired = 0;
            if (ctx == null || card == null || tc == null || owner < 0 || owner > 1) return false;
            AtomComposerEnsureKernel();
            var frame = TacticDrawNextTrigger0Frame.Instance;
            AtomRowComposerPlan plan; string why;
            if (!frame.TryDecodeTruth(card, tc, out plan, out why) || plan == null) return false;
            var req = new AtomRowExecutionRequest { Ctx = ctx, Owner = owner, Card = card, Chosen = chosen };
            if (!frame.PreExecutionGuard(req, plan)) return false;
            List<UnitState>[] resolved;
            if (!frame.PreResolveTargets(req, plan, out resolved)) return false;
            string deny;
            if (!frame.TryPayGate(req, plan, out deny)) return false;
            return frame.Dispatch(req, plan, resolved, out fired);
        }

        /// <summary>ForTest：对给定 live truth DTO 解出 plan 后调用与生产同一 RuntimeProjectionWhy（含本帧独立 Drift 记账）。返回 null=吻合；planWhy 非空=truth 不属本帧。</summary>
        public static string TacticDrawNextRuntimeProbeForTest(CardDef card, CardAbilitiesTruth.CardDto tc, out string planWhy)
        {
            planWhy = null;
            if (card == null || tc == null) { planWhy = "card/truth 为空"; return null; }
            AtomComposerEnsureKernel();
            var frame = TacticDrawNextTrigger0Frame.Instance;
            AtomRowComposerPlan plan;
            if (!frame.TryDecodeTruth(card, tc, out plan, out planWhy) || plan == null) return null;
            return frame.RuntimeProjectionWhy(card, tc, plan);
        }

        /// <summary>只读诊断：不记 Drift 的投影探针（断言/排查用）。</summary>
        public static string TacticDrawNextRuntimeProbeScratchForTest(CardDef card, CardAbilitiesTruth.CardDto tc, out string planWhy)
        {
            planWhy = null;
            if (card == null || tc == null) { planWhy = "card/truth 为空"; return null; }
            AtomComposerEnsureKernel();
            var frame = TacticDrawNextTrigger0Frame.Instance;
            AtomRowComposerPlan plan;
            if (!frame.TryDecodeTruth(card, tc, out plan, out planWhy) || plan == null) return null;
            return frame.RuntimeProjectionWhyScratchForTest(card, tc, plan);
        }
    }
}
