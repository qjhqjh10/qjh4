// StructuredAbility_AtomComposer_LineA_DrawExpanded.cs — 会话512 · 线 draw2 · 原子引擎 v24 线 A「正文抽牌扩容」：
//   Kind = "LineA.DrawExpanded"（新 handler；旧 LineA.Draw 原样保留、先于本 handler 处理全部旧封闭形）。
//
// ── 范围（只注册进 LineA 槽；不认卡号；不改内核/旧 handler/旧断言/truth/Resources）──────────────────────────────
//   普通战术正文 trigger0 里 chosenAbility==0（drawCard）的两条原版分支（Ghidra `d:/2/tools/decomp_full/` 实读）：
//     · 牌库顶普通抽（`AbilityLogic__AddDrawCard.c:19-40` 的 ta==any 支）：`targetCriteria.targetsAffected(+0x10)==0`
//       ⇒ 对 `local_178` 张逐次 `BattleManager__AddDrawCard`（入队抽牌动作）；`targetCriteria` 其余残格在 ta==any 时不改抽法
//       （`AbilityLogic__GetTargets.c` 对 ta=0 无收集分支 ⇒ possibleTargets 空表，AddDrawCard 只按 param_5 抽牌库顶）。
//     · 牌库定向抽（`AbilityLogic__AddDrawCard.c:42-68` 的 else 支 + `AbilityLogic__GetTargets.c:961-971/1080-1095/1160-1388`）：
//       ta==65(inDeckFiltered) ⇒ 候选 = 施放者己方牌库（顶→底，只收 inDeck 的随从/战术类），按 includeMinions/includeSpells/keywordFilter 过滤；
//       `checkMaxTargets=1 ∧ maxTargets>=1 ∧ 候选数>maxTargets` 才按 targetSelectMethod==0 逐次 `GetRandomInt(0,当前个数)` 无放回取；
//       否则原样全取不掷骰；每个被选中的具体牌调 `BattleManager__AddDrawSpecificCard`（指定牌本身离库进手；无合格牌 ⇒ 不抽、不疲劳）。
//       实读与既有 B06 波2 owner（StructuredAbility_DrawDeckWave2.cs）同源；本文件复用其唯一「定向抽指定实例」原语 `Dd2DrawSpecificInstance`
//       （内部仍走 RuleCore.Draw 的同一批 AddCardToHandWithinLimit/DrawCore/广播原语），⛔ 不另写第二套抽牌/疲劳/满手进墓规则。
//   张数（`AbilityLogic__PlayAbility.c:178-237` 前导 local_178）：`multiplier(+0x30)` 严格缺席/any ⇒ 基数 1；`furtherMultiplier(+0x38)>0` ⇒ 乘 fm。
//       本文件只收 multiplier 严格中性 ⇒ 顶抽张数 = fm>0 ? fm : 1；定向抽走 else 支，不使用 param_5（fm 不改变被选张数）。
//       非中性 multiplier（按 GetTargets(multiplier) 计数的动态张数 / ta210·220 特性和）⇒ Rejected（未建模，交旧路）。
//   归属（`AbilityLogic__PlayAbility.c:1439-1454` case 0）：pa(+0x20)∈{10 Self}: 对施放方；{20 Enemy}: 对另一方；{0 Both}: 先施放方、后另一方（各 local_178 张）。
//       其它 pa ⇒ Rejected。定向抽支里 possibleTargets 全属施放方牌库（friendlyUnits=1），原版第二次 AddDrawCard 按 target 归属筛不出任何一张
//       ⇒ pa=0 与 pa=10 等价（只施放方抽）；本文件定向抽只收 pa∈{0,10}，pa=20 一律 Rejected。
//   概率闸：chanceOfHappening∈{0,100} 必中不掷骰（`:130-184`）；0<ch<100 需掷骰提交 ⇒ Rejected。checkIfCasterInPlay≠0 未建模 ⇒ Rejected。
//   同行兄弟载荷：原版 ca0 支只调 AddDrawCard 后 `SetPreviousAbilityTargets` 返回，不读 damage/heal/buff/handBuff/manaBuff/summon
//       （同 ca20/ca30 休眠块口径）。本 handler 只收「中性 或 既有封闭残形解码器可严格解码」的休眠残块（只入闸，⛔ 不施加、不二次结算）：
//       damage=AtomBuiltinDormantDamageWhy · heal=AtomBuiltinDormantHealWhy · buff=AtomRowComposerDecodeDormantBuff ·
//       handBuff=AtomBuiltinDormantHandBuffWhy · manaBuff=AtomBuiltinDormantManaBuffWhy；summon 只收中性。其余 ⇒ Rejected 整卡回落旧路。
//   旧 lane 零回归：旧 LineA.Draw 认领的封闭形（旧形状 linea_ca0_draw_any + pa=10 + multiplier 中性 + fm=0 + 全部兄弟中性）本 handler 返回 NotMine，
//       由注册在其后的旧 handler 逐字处理；旧断言/旧计数/旧日志不动。新计数独立（Rows/TopDraws/TutorDraws），随内核 Reset 归零。
//   运行期投影：由内置 trigger0_tactic 帧统一核对；本 handler 行级钩 = 非 ca20 行运行期 abilityHeal 列必须为空（同 LineA.Draw 口径）。
using System;
using System.Collections.Generic;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        internal const string LineADrawExpandedShape = "linea_ca0_draw_expanded";
        internal const string LineADrawExpandedKind = "LineA.DrawExpanded";
        internal const string LineADrawExpandedModeTop = "top";
        internal const string LineADrawExpandedModeTutor = "tutor";

        sealed class LineADrawExpandedPayload : AtomRowPayload
        {
            internal string Mode;            // top / tutor
            internal int DrawCount;          // top：fm>0?fm:1（每侧张数）；tutor：选中张数（运行时 picks.Count）
            internal int PlayersAffected;    // 0 Both / 10 Self / 20 Enemy（top）；tutor 只 0/10
            internal int FurtherMultiplier;  // 原值（只读诊断；tutor 不参与张数）
            internal int MaxTargets;         // tutor：裁剪上限（0=不裁）
            internal int IncludeMinions;
            internal int IncludeSpells;
            internal int KeywordFilter;
            internal int DormantDamage;      // 只读诊断（休眠残键额；⛔ 不施加）
            internal int DormantHeal;
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  非单位目标适配器 · linea_ca0_draw_expanded（ca0 的 ta==any 带残格 / ta==65 定向抽；排在旧 linea_ca0_draw_any 之后）
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        internal sealed class LineACa0DrawExpandedAdapter : AtomRowTargetAdapter
        {
            internal static readonly LineACa0DrawExpandedAdapter Instance = new LineACa0DrawExpandedAdapter();
            LineACa0DrawExpandedAdapter() { }

            internal override string Shape { get { return LineADrawExpandedShape; } }
            internal override AtomRowTargetSubject Subject { get { return AtomRowTargetSubject.Player; } }

            /// <summary>只认 ca0 且（targetCriteria.targetsAffected==65，或 ta==any(0) 且带残格＋旧适配器不认领的严格中性形不进本适配器）。其它 ca / 其它 ta → NotMine。</summary>
            internal override bool TryClassify(CardAbilitiesTruth.CardDto tc, int abilityIndex, int logicIndex, CardAbilitiesTruth.LogicDto lg, out AtomRowTargetSpec spec, out string why)
            {
                spec = null; why = null;
                if (lg == null || lg.chosenAbility != 0) return false;
                var c = lg.targetCriteria;
                int ta = c != null ? c.targetsAffected : 0;
                if (ta != 0 && ta != 65) return false;
                if (ta == 0 && AtomRowComposerCriteriaStrictNeutral(c)) return false;   // 严格中性 any 由旧 linea_ca0_draw_any 先认领（本适配器不抢）
                spec = new AtomRowTargetSpec { Shape = LineADrawExpandedShape, Ta = ta, Subject = AtomRowTargetSubject.Player, Criteria = c };
                return true;
            }

            /// <summary>非单位行：不调 ResolveUnitTargets、不掷骰；直接 Ok + 空表（抽牌方/张数全由 handler 从 ec.Owner/ec.Step.Payload 取）。</summary>
            internal override AtomRowTargetResolution Resolve(AtomRowTargetResolveContext rc)
            {
                return new AtomRowTargetResolution { Status = TargetStatus.Ok, Targets = new List<UnitState>() };
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  LineA.DrawExpanded（ca0 drawCard · 牌库顶固定 N 张（可 Self/Enemy/Both）· ta65 己方牌库定向抽）
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        internal sealed class LineADrawExpandedHandler : AtomRowHandler
        {
            internal static readonly LineADrawExpandedHandler Instance = new LineADrawExpandedHandler();
            LineADrawExpandedHandler() { }

            internal override string Kind { get { return LineADrawExpandedKind; } }
            internal override TargetPayloadRole TargetRole { get { return TargetPayloadRole.Other; } }

            static bool OldDrawHandlerOwns(CardAbilitiesTruth.LogicDto lg, AtomRowTargetSpec t)
            {
                if (lg == null || t == null) return false;
                if (lg.chosenAbility != 0) return false;
                if (t.Subject != AtomRowTargetSubject.Player || !string.Equals(t.Shape, LineACa0DrawAnyAdapter.ShapeKey, StringComparison.Ordinal)) return false;
                if (!AtomRowComposerCriteriaStrictNeutral(lg.targetCriteria)) return false;
                if (lg.playersAffected != 10) return false;
                if (!AtomRowComposerCriteriaStrictNeutral(lg.multiplier)) return false;
                if (lg.furtherMultiplier != 0 || lg.chanceOfHappening != 0 || lg.checkIfCasterInPlay != 0) return false;
                if (!PilotTruthDamageNeutral(lg.damage) || !PilotTruthHealNeutral(lg.heal) || !PilotTruthBuffNeutral(lg.buff)) return false;
                if (!AtomRowComposerHandBuffNeutral(lg.handBuff) || !PilotTruthManaNeutral(lg.manaBuff) || !PilotTruthSummonNeutral(lg.summon)) return false;
                return true;
            }

            /// <summary>会话512 生产闸：同行兄弟载荷必须全中性（同旧 LineA.Draw）。非中性休眠残块本批一律 Rejected（分诊，不拉 defence 卡 SW61）。</summary>
            static string LineADrawExpandedSiblingNeutralWhy(CardAbilitiesTruth.LogicDto lg)
            {
                if (!PilotTruthDamageNeutral(lg.damage)) return "同行 damage 非中性（休眠残块本批不收）";
                if (!PilotTruthHealNeutral(lg.heal)) return "同行 heal 非中性（休眠残块本批不收）";
                if (!PilotTruthBuffNeutral(lg.buff)) return "同行 buff 非中性（休眠残块本批不收）";
                if (!AtomRowComposerHandBuffNeutral(lg.handBuff)) return "同行 handBuff 非中性（休眠残块本批不收）";
                if (!PilotTruthManaNeutral(lg.manaBuff)) return "同行 manaBuff 非中性（休眠残块本批不收）";
                if (!PilotTruthSummonNeutral(lg.summon)) return "同行 summon 非中性（本批不收 summon 残块）";
                return null;
            }

            /// <summary>ca0 同行休眠残键封闭闸（只入闸；⛔ 不施加）。返回 null=中性或既有封闭残形；非 null=Rejected 原因。</summary>
            static string LineADrawExpandedDormantWhy(CardAbilitiesTruth.LogicDto lg, out int dormantDamage, out int dormantHeal)
            {
                dormantDamage = 0; dormantHeal = 0;
                string dw = AtomBuiltinDormantDamageWhy(lg.damage);
                if (dw != null) return "同行休眠 damage：" + dw;
                string hw = AtomBuiltinDormantHealWhy(lg, out dormantHeal);
                if (hw != null) return "同行休眠 heal：" + hw;
                string hbw = AtomBuiltinDormantHandBuffWhy(lg.handBuff);
                if (hbw != null) return "同行休眠 handBuff：" + hbw;
                string mw = AtomBuiltinDormantManaBuffWhy(lg.manaBuff);
                if (mw != null) return "同行休眠 manaBuff：" + mw;
                if (lg.buff != null && !PilotTruthBuffNeutral(lg.buff))
                {
                    int bt, tn, tv, dm, dr, da, dh, bex;
                    string bw = AtomRowComposerDecodeDormantBuff(lg.buff, out bt, out tn, out tv, out dm, out dr, out da, out dh, out bex);
                    if (bw != null) return "同行休眠 buff：" + bw;
                }
                if (!PilotTruthSummonNeutral(lg.summon)) return "同行 summon 非中性（ca0 休眠口径不收 summon 残块）";
                if (!PilotTruthDamageNeutral(lg.damage)) dormantDamage = lg.damage != null ? lg.damage.minDamage : 0;
                return null;
            }

            /// <summary>ta65 定向抽 filters 封闭闸：只开放持盾牌库过滤用到的格（friendlyUnits=1 / enemyUnits=0 / includeMinions / includeSpells / keywordFilter / maxTargets / targetSelectMethod=0），其余非中性一律拒认。</summary>
            static string LineADrawExpandedTutorCriteriaWhy(CardAbilitiesTruth.CriteriaDto c)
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

            internal override AtomRowDecodeOutcome TryDecodeRow(AtomRowDecodeContext dc, AtomRowComposerRowPlan row, out string why)
            {
                why = null;
                var lg = row.Logic;
                if (lg.chosenAbility != 0) return AtomRowDecodeOutcome.NotMine;
                var t = dc.Target;
                if (t == null || t.Subject != AtomRowTargetSubject.Player) { why = "LineA.DrawExpanded 只收非单位玩家行（当前 " + (t != null ? t.Subject + "/" + t.Shape : "null") + "）"; return AtomRowDecodeOutcome.Rejected; }
                if (!string.Equals(t.Shape, LineADrawExpandedShape, StringComparison.Ordinal) && !string.Equals(t.Shape, LineACa0DrawAnyAdapter.ShapeKey, StringComparison.Ordinal)) { why = "LineA.DrawExpanded 目标形状=" + (t.Shape ?? "null") + "∉{" + LineADrawExpandedShape + "," + LineACa0DrawAnyAdapter.ShapeKey + "}"; return AtomRowDecodeOutcome.Rejected; }
                if (OldDrawHandlerOwns(lg, t)) return AtomRowDecodeOutcome.NotMine;   // 旧 LineA.Draw 封闭形：交旧 handler 逐字处理
                int ta = t.Criteria != null ? t.Criteria.targetsAffected : 0;
                if (ta != t.Ta) { why = "LineA.DrawExpanded spec.Ta=" + t.Ta + "≠criteria.targetsAffected " + ta; return AtomRowDecodeOutcome.Rejected; }
                if (ta != 0 && ta != 65) { why = "LineA.DrawExpanded targetsAffected=" + ta + "∉{0(any牌库顶),65(inDeckFiltered定向抽)}"; return AtomRowDecodeOutcome.Rejected; }
                // ① 共同前导：归属/倍率/概率/在场闸
                if (lg.playersAffected != 0 && lg.playersAffected != 10 && lg.playersAffected != 20) { why = "LineA.DrawExpanded playersAffected=" + lg.playersAffected + "∉{0 Both,10 Self,20 Enemy}"; return AtomRowDecodeOutcome.Rejected; }
                if (!AtomRowComposerCriteriaStrictNeutral(lg.multiplier)) { why = "LineA.DrawExpanded multiplier 非严格中性（动态张数/特性和不归本形）"; return AtomRowDecodeOutcome.Rejected; }
                if (lg.furtherMultiplier < 0) { why = "LineA.DrawExpanded furtherMultiplier=" + lg.furtherMultiplier + "<0"; return AtomRowDecodeOutcome.Rejected; }
                if (lg.chanceOfHappening != 0 && lg.chanceOfHappening != 100) { why = "LineA.DrawExpanded chanceOfHappening=" + lg.chanceOfHappening + "∉{0,100}（需掷骰概率不归本形）"; return AtomRowDecodeOutcome.Rejected; }
                if (lg.checkIfCasterInPlay != 0) { why = "LineA.DrawExpanded checkIfCasterInPlay=" + lg.checkIfCasterInPlay + "≠0（在场条件闸未建模）"; return AtomRowDecodeOutcome.Rejected; }
                // ② 同行休眠残键封闭闸（只入闸；⛔ 不施加）
                //    会话512 口径：本批只收兄弟载荷全中性（与旧 LineA.Draw 同界）。休眠残块封闭闸虽可解码部分残形，但会顺带把未列入本线的
                //    defence 卡 SW61（Halls of Legend：ca30 AddTrait + ca0 带 buff/handBuff/manaBuff 残块）拉进 v23 自然认领 ⇒ 本批不开放，交主对话裁定。
                int dormantDamage = 0, dormantHeal = 0;
                string nw = LineADrawExpandedSiblingNeutralWhy(lg);
                if (nw != null) { why = "LineA.DrawExpanded " + nw; return AtomRowDecodeOutcome.Rejected; }
                // ③ 分支
                if (ta == 65)
                {
                    if (lg.playersAffected != 0 && lg.playersAffected != 10) { why = "LineA.DrawExpanded 定向抽只收 pa∈{0,10}（possibleTargets 只含施放方己方牌库；pa=" + lg.playersAffected + "）"; return AtomRowDecodeOutcome.Rejected; }
                    string cw = LineADrawExpandedTutorCriteriaWhy(t.Criteria);
                    if (cw != null) { why = "LineA.DrawExpanded 定向抽 " + cw; return AtomRowDecodeOutcome.Rejected; }
                    var cp = new LineADrawExpandedPayload
                    {
                        Mode = LineADrawExpandedModeTutor, DrawCount = 0, PlayersAffected = lg.playersAffected, FurtherMultiplier = lg.furtherMultiplier,
                        MaxTargets = t.Criteria.maxTargets, IncludeMinions = t.Criteria.includeMinions, IncludeSpells = t.Criteria.includeSpells, KeywordFilter = t.Criteria.keywordFilter,
                        DormantDamage = dormantDamage, DormantHeal = dormantHeal,
                    };
                    row.Payload = cp;
                    return AtomRowDecodeOutcome.Accepted;
                }
                // ta==0(any)：牌库顶普通抽；张数 = (fm>0 ? fm : 1)（基 1）。目标残格不参与抽法（AddDrawCard ta==any 支）。
                var p = new LineADrawExpandedPayload
                {
                    Mode = LineADrawExpandedModeTop, DrawCount = lg.furtherMultiplier > 0 ? lg.furtherMultiplier : 1, PlayersAffected = lg.playersAffected, FurtherMultiplier = lg.furtherMultiplier,
                    DormantDamage = dormantDamage, DormantHeal = dormantHeal,
                };
                row.Payload = p;
                return AtomRowDecodeOutcome.Accepted;
            }

            internal override string RuntimeProjectionWhy(AtomRowProjectionContext pc)
            {
                return LineARuntimeRowHealColumnWhy(pc);   // 与原 LineA.Draw 同口径：非 ca20 行运行期 abilityHeal 列必须为空
            }

            internal override int ExecuteRow(AtomRowExecuteContext ec)
            {
                var p = (LineADrawExpandedPayload)ec.Step.Payload;
                _lineADrawExpandedRows++;
                if (string.Equals(p.Mode, LineADrawExpandedModeTutor, StringComparison.Ordinal)) return LineADrawExpandedExecuteTutor(ec, p);
                return LineADrawExpandedExecuteTop(ec, p);
            }
        }

        static int _lineADrawExpandedRows;
        static int _lineADrawExpandedTopDraws;
        static int _lineADrawExpandedTutorDraws;
        public static int StructuredAtomRowComposerDrawExpandedRowsForTest { get { return _lineADrawExpandedRows; } }
        public static int StructuredAtomRowComposerDrawExpandedTopDrawsForTest { get { return _lineADrawExpandedTopDraws; } }
        public static int StructuredAtomRowComposerDrawExpandedTutorDrawsForTest { get { return _lineADrawExpandedTutorDraws; } }
        public static void ResetLineADrawExpandedCounters() { _lineADrawExpandedRows = 0; _lineADrawExpandedTopDraws = 0; _lineADrawExpandedTutorDraws = 0; }

        /// <summary>ta==any 牌库顶普通抽：pa∈{0 Both,10 Self,20 Enemy}；每侧 DrawCount 张，唯一原语 RuleCore.Draw(ctx, side) 逐张（手牌上限/满手进墓/牌库空疲劳+洗回/广播/本回合抽到记账全在原语）。</summary>
        static int LineADrawExpandedExecuteTop(AtomRowExecuteContext ec, LineADrawExpandedPayload p)
        {
            var ctx = ec.Ctx; int owner = ec.Owner; string by = ec.By;
            int other = 1 - owner; int count = p.DrawCount;
            int[] sides;
            if (p.PlayersAffected == 10) sides = new[] { owner };
            else if (p.PlayersAffected == 20) sides = new[] { other };
            else sides = new[] { owner, other };   // Both：原版先施放方所在侧、后另一方（各 local_178 张）
            int h0 = ctx.Players[owner].Hand.Count, d0 = ctx.Players[owner].Deck.Count, f0 = ctx.Players[owner].Fatigue;
            int h1 = ctx.Players[other].Hand.Count, d1 = ctx.Players[other].Deck.Count, f1 = ctx.Players[other].Fatigue;
            int hits = 0;
            for (int s = 0; s < sides.Length; s++)
            {
                int side = sides[s];
                var ps = ctx.Players[side];
                for (int n = 0; n < count; n++)
                {
                    if (ctx.IsOver)
                    {
                        ctx.Log(by + "：ca0 drawCard（LineA.DrawExpanded · 牌库顶 · 玩家 " + side + " · 第 " + (n + 1) + "/" + count + " 张）⇒ ctx.IsOver 已终局，跳过 RuleCore.Draw（不计命中）");
                        break;
                    }
                    RuleCore.Draw(ctx, side);
                    hits++; _lineADrawExpandedTopDraws++;
                }
            }
            var po = ctx.Players[owner]; var pe = ctx.Players[other];
            ctx.Log(by + "：ca0 drawCard（LineA.DrawExpanded · 牌库顶普通抽 · playersAffected=" + p.PlayersAffected + " · 每侧固定 " + count + " 张 · fm=" + p.FurtherMultiplier + " · multiplier=any · 目标残格不参与 ta==any 支）⇒ 唯一原语 RuleCore.Draw 调用 " + hits + "/" + (sides.Length * count) + " 次 · 玩家" + owner + " 手牌 " + h0 + "→" + po.Hand.Count + " 牌库 " + d0 + "→" + po.Deck.Count + " 疲劳 " + f0 + "→" + po.Fatigue + " · 玩家" + other + " 手牌 " + h1 + "→" + pe.Hand.Count + " 牌库 " + d1 + "→" + pe.Deck.Count + " 疲劳 " + f1 + "→" + pe.Fatigue + " · 休眠残键(只入闸不施加) damage=" + p.DormantDamage + " heal=" + p.DormantHeal + "；新计数[rows=" + _lineADrawExpandedRows + " topDraws=" + _lineADrawExpandedTopDraws + " tutorDraws=" + _lineADrawExpandedTutorDraws + "]");
            return hits;
        }

        /// <summary>ta65 inDeckFiltered 定点抽：候选=施放方己方牌库顶→底满足 includeMinions/includeSpells/keywordFilter 的牌；裁剪只在候选数>maxTargets 时无放回随机；逐张复用 Dd2DrawSpecificInstance（既定唯一指定牌抽牌口）。</summary>
        static int LineADrawExpandedExecuteTutor(AtomRowExecuteContext ec, LineADrawExpandedPayload p)
        {
            var ctx = ec.Ctx; int owner = ec.Owner; string by = ec.By;
            var ps = ctx.Players[owner];
            if (ctx.IsOver) { ctx.Log(by + "：ca0 drawCard（LineA.DrawExpanded · 定向抽 ta65）⇒ ctx.IsOver 已终局，跳过（不计命中、不掷骰）"); return 0; }
            var candidates = new List<CardInstance>();
            string unknownGap = null;
            if (ps.Deck != null)
            {
                for (int i = ps.Deck.Count - 1; i >= 0; i--)   // 我方 Deck 末尾 = 牌库顶；原版 GetCardsInDeck 顶→底
                {
                    var inst = ps.Deck[i];
                    if (inst == null || inst.Card == null) continue;
                    var c = inst.Card;
                    string type = c.Type ?? "";
                    if (type == "hero" || type == "whispers") continue;
                    bool isMinion = type == "unit";
                    bool isTacticLike = type == "tactic" || type == "defence" || type == "enchantment";
                    if (isMinion && p.IncludeMinions == 0) continue;
                    if (isTacticLike && p.IncludeSpells == 0) continue;
                    if (!isMinion && !isTacticLike) continue;
                    if (p.KeywordFilter != 0)
                    {
                        string gap;
                        bool? kw = TargetCriteriaEval.KeywordHas(c, p.KeywordFilter, out gap);
                        if (kw == null) { unknownGap = gap ?? "?"; break; }
                        if (!kw.Value) continue;
                    }
                    candidates.Add(inst);
                }
            }
            if (unknownGap != null)
            {
                ctx.Log(by + "：ca0 drawCard（LineA.DrawExpanded · 定向抽 ta65）候选卡 keyword 判不了（" + unknownGap + "）⇒ 整行不结算、零抽牌零随机（不猜）");
                return 0;
            }
            var picks = new List<CardInstance>();
            int rngDraws = 0;
            if (candidates.Count > 0)
            {
                if (p.MaxTargets <= 0 || candidates.Count <= p.MaxTargets) picks.AddRange(candidates);   // 不裁不掷骰
                else
                {
                    var copy = new List<CardInstance>(candidates);
                    for (int i = 0; i < p.MaxTargets && copy.Count > 0; i++)
                    {
                        int idx = ctx.GetRandomInt(0, copy.Count);   // 原版 AbilityLogic__GetTargets 默认支逐次 GetRandomInt(0,当前个数)
                        picks.Add(copy[idx]);
                        copy.RemoveAt(idx);
                        rngDraws++;
                    }
                }
            }
            int n = 0;
            for (int i = 0; i < picks.Count && !ctx.IsOver; i++)
            {
                if (Dd2DrawSpecificInstance(ctx, owner, picks[i], by)) { n++; _lineADrawExpandedTutorDraws++; }
            }
            ctx.Log(by + "：ca0 drawCard（LineA.DrawExpanded · 定向抽 ta65 inDeckFiltered · pa=" + p.PlayersAffected + " · 己方牌库 " + (ps.Deck == null ? 0 : ps.Deck.Count) + " 张 → 候选 " + candidates.Count + "（includeMinions=" + p.IncludeMinions + " includeSpells=" + p.IncludeSpells + " keywordFilter=" + p.KeywordFilter + " maxTargets=" + p.MaxTargets + "）→ 选中 " + picks.Count + " · 随机裁剪消耗 " + rngDraws + " 格 · fm=" + p.FurtherMultiplier + " 不参与指定牌支张数 · 休眠残键 damage=" + p.DormantDamage + " heal=" + p.DormantHeal + "）⇒ Dd2DrawSpecificInstance 成功 " + n + "/" + picks.Count + " 次；新计数[rows=" + _lineADrawExpandedRows + " topDraws=" + _lineADrawExpandedTopDraws + " tutorDraws=" + _lineADrawExpandedTutorDraws + "]");
            return n;
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  只读/合成 ForTest 诊断口（仅供 B552；⛔ 生产侧别调；不改旧计数含义）
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        static bool LineADrawExpandedClassifyForTest(CardAbilitiesTruth.CardDto tc, int abilityIndex, int logicIndex, CardAbilitiesTruth.LogicDto lg, out AtomRowTargetSpec spec, out AtomRowTargetAdapter adapter, out string why)
        {
            spec = null; adapter = null; why = null;
            if (lg == null) { why = "logic=null"; return false; }
            // 内核注册顺序：旧 linea_ca0_draw_any 先问，其后本适配器。
            if (LineACa0DrawAnyAdapter.Instance.TryClassify(tc, abilityIndex, logicIndex, lg, out spec, out why) && spec != null) { adapter = LineACa0DrawAnyAdapter.Instance; return true; }
            if (LineACa0DrawExpandedAdapter.Instance.TryClassify(tc, abilityIndex, logicIndex, lg, out spec, out why) && spec != null) { adapter = LineACa0DrawExpandedAdapter.Instance; return true; }
            return false;
        }

        /// <summary>合成/真读 truth 行只读解码：同一 adapter.TryClassify + 本 handler.TryDecodeRow。返回 "NotMine" / "Rejected" / "Accepted|mode=..;…"。零计数零状态。</summary>
        public static string StructuredAtomRowComposerDrawExpandedDecodeForTest(CardAbilitiesTruth.LogicDto lg, out string why)
        {
            why = null; AtomComposerEnsureKernel();
            if (lg == null) { why = "logic=null"; return "NotMine"; }
            var row = new AtomRowComposerRowPlan { AbilityIndex = 0, LogicIndex = 0, Ca = lg.chosenAbility, Logic = lg, Modifiers = AtomRowModifiers.FromLogic(lg) };
            AtomRowTargetSpec spec; AtomRowTargetAdapter adapter;
            if (!LineADrawExpandedClassifyForTest(null, 0, 0, lg, out spec, out adapter, out why)) { why = why ?? "目标形状非 ca0 any/ta65（NotMine）"; return "NotMine"; }
            var dc = new AtomRowDecodeContext { Card = null, Truth = null, Ability = null, AbilityIndex = 0, LogicIndex = 0, CardId = "B552_SYNTH", DisplayName = "B552_SYNTH", Target = spec };
            AtomRowDecodeOutcome oc = LineADrawExpandedHandler.Instance.TryDecodeRow(dc, row, out why);
            if (oc == AtomRowDecodeOutcome.NotMine) return "NotMine";
            if (oc == AtomRowDecodeOutcome.Rejected) return "Rejected";
            var p = (LineADrawExpandedPayload)row.Payload;
            return "Accepted|mode=" + p.Mode + ";count=" + p.DrawCount + ";pa=" + p.PlayersAffected + ";fm=" + p.FurtherMultiplier + ";max=" + p.MaxTargets + ";minions=" + p.IncludeMinions + ";spells=" + p.IncludeSpells + ";kw=" + p.KeywordFilter + ";dormantDamage=" + p.DormantDamage + ";dormantHeal=" + p.DormantHeal;
        }

        static bool LineADrawExpandedPrepareTruthRow(CardDef card, int abilityIndex, int logicIndex, out CardAbilitiesTruth.CardDto tc, out AtomRowComposerRowPlan row, out AtomRowTargetSpec spec, out AtomRowTargetAdapter adapter, out string why)
        {
            tc = null; row = null; spec = null; adapter = null; why = null;
            if (card == null) { why = "card=null"; return false; }
            var t = CardAbilitiesTruth.Find(card.Id);
            tc = t;
            var lg = t != null && t.abilities != null && abilityIndex >= 0 && abilityIndex < t.abilities.Length && t.abilities[abilityIndex] != null && t.abilities[abilityIndex].logic != null && logicIndex >= 0 && logicIndex < t.abilities[abilityIndex].logic.Length ? t.abilities[abilityIndex].logic[logicIndex] : null;
            if (lg == null) { why = "truth 行不存在"; return false; }
            if (!LineADrawExpandedClassifyForTest(t, abilityIndex, logicIndex, lg, out spec, out adapter, out why)) return false;
            row = new AtomRowComposerRowPlan { AbilityIndex = abilityIndex, LogicIndex = logicIndex, Ca = lg.chosenAbility, Logic = lg, Modifiers = AtomRowModifiers.FromLogic(lg), Target = spec, TargetAdapter = adapter, Handler = LineADrawExpandedHandler.Instance, Kind = LineADrawExpandedKind };
            var dc = new AtomRowDecodeContext { Card = card, Truth = t, Ability = t.abilities[abilityIndex], AbilityIndex = abilityIndex, LogicIndex = logicIndex, CardId = t.id ?? card.Id, DisplayName = string.IsNullOrEmpty(t.name) ? card.Id : t.name, Target = spec };
            AtomRowDecodeOutcome oc = LineADrawExpandedHandler.Instance.TryDecodeRow(dc, row, out why);
            if (oc != AtomRowDecodeOutcome.Accepted) { if (oc == AtomRowDecodeOutcome.NotMine) why = "NotMine: " + (why ?? "旧封闭形归旧 LineA.Draw"); return false; }
            return true;
        }

        /// <summary>合成直调（真读 truth 行）：同一 adapter+handler 解码 + 同一 ExecuteRow（不经内核 Dispatch ⇒ 只动本原子独立计数；内核 runs/steps/hits 不动）。返回 fired=实际调用抽牌原语次数；非 Accepted ⇒ 0+why。</summary>
        public static int StructuredAtomRowComposerDrawExpandedExecuteTruthRowForTest(BattleContext ctx, int owner, CardDef card, int abilityIndex, int logicIndex, out string why)
        {
            why = null;
            if (ctx == null || card == null) { why = "ctx/card=null"; return 0; }
            AtomComposerEnsureKernel();
            CardAbilitiesTruth.CardDto tc; AtomRowComposerRowPlan row; AtomRowTargetSpec spec; AtomRowTargetAdapter adapter;
            if (!LineADrawExpandedPrepareTruthRow(card, abilityIndex, logicIndex, out tc, out row, out spec, out adapter, out why)) return 0;
            var binding = new AtomRowEntryBinding { Trigger = 0, TriggerValue = 0, AbilityIndex = abilityIndex, RequiresPayment = false, PaymentAmount = 0 };
            var ec = new AtomRowExecuteContext
            {
                Ctx = ctx, Owner = owner, Card = card, Step = row, StepIndex = logicIndex, Targets = new List<UnitState>(), By = "B552合成·" + card.Id + "·row(" + abilityIndex + "," + logicIndex + ")",
                ByRoot = "B552合成", SourceName = string.IsNullOrEmpty(card.Name) ? card.Id : card.Name, CastToken = "b552:truth", Binding = binding, Frame = null,
            };
            return LineADrawExpandedHandler.Instance.ExecuteRow(ec);
        }

        /// <summary>合成 DTO 直调（不改 truth）：合成 LogicDto 经同一 adapter+handler 解码 + 同一 ExecuteRow。返回 fired；NotMine/Rejected ⇒ 0+why。</summary>
        public static int StructuredAtomRowComposerDrawExpandedExecuteSyntheticForTest(BattleContext ctx, int owner, CardDef caster, CardAbilitiesTruth.LogicDto lg, out string why)
        {
            why = null;
            if (ctx == null || caster == null) { why = "ctx/caster=null"; return 0; }
            if (lg == null) { why = "logic=null"; return 0; }
            AtomComposerEnsureKernel();
            var row = new AtomRowComposerRowPlan { AbilityIndex = 0, LogicIndex = 0, Ca = lg.chosenAbility, Logic = lg, Modifiers = AtomRowModifiers.FromLogic(lg) };
            AtomRowTargetSpec spec; AtomRowTargetAdapter adapter;
            if (!LineADrawExpandedClassifyForTest(null, 0, 0, lg, out spec, out adapter, out why)) { why = why ?? "NotMine"; return 0; }
            var dc = new AtomRowDecodeContext { Card = caster, Truth = null, Ability = null, AbilityIndex = 0, LogicIndex = 0, CardId = caster.Id ?? "B552_SYNTH", DisplayName = caster.Name ?? "B552_SYNTH", Target = spec };
            AtomRowDecodeOutcome oc = LineADrawExpandedHandler.Instance.TryDecodeRow(dc, row, out why);
            if (oc != AtomRowDecodeOutcome.Accepted) { if (oc == AtomRowDecodeOutcome.NotMine) why = why ?? "NotMine"; return 0; }
            row.Handler = LineADrawExpandedHandler.Instance; row.Kind = LineADrawExpandedKind; row.Target = spec; row.TargetAdapter = adapter;
            var binding = new AtomRowEntryBinding { Trigger = 0, TriggerValue = 0, AbilityIndex = 0, RequiresPayment = false, PaymentAmount = 0 };
            var ec = new AtomRowExecuteContext
            {
                Ctx = ctx, Owner = owner, Card = caster, Step = row, StepIndex = 0, Targets = new List<UnitState>(), By = "B552合成DTO·" + (caster.Id ?? "?"), ByRoot = "B552合成DTO", SourceName = caster.Name ?? caster.Id ?? "?", CastToken = "b552:synthdto", Binding = binding,
            };
            return LineADrawExpandedHandler.Instance.ExecuteRow(ec);
        }

        /// <summary>只读诊断：直接问内置 trigger0_tactic 帧 TryDecodeTruth / RuntimeProjectionWhy，返回 "ok:&lt;kinds&gt;" / "decodeFail: …" / "runtimeDrift: …"。零计数零状态（投影失败不改 Drift 计数）。</summary>
        public static string StructuredAtomRowComposerDrawExpandedFrameDiagForTest(CardDef card)
        {
            if (card == null || string.IsNullOrEmpty(card.Id)) return "null card";
            var tc = CardAbilitiesTruth.Find(card.Id);
            if (tc == null) return "truth missing";
            AtomComposerEnsureKernel();
            AtomRowComposerPlan p; string why;
            if (!AtomTrigger0TacticFrame.Instance.TryDecodeTruth(card, tc, out p, out why) || p == null) return "decodeFail: " + (why ?? "?");
            var kinds = new List<string>();
            for (int i = 0; i < p.Steps.Count; i++) kinds.Add(p.Steps[i].Kind + "/" + p.Steps[i].TargetShape);
            string rw = AtomTrigger0TacticFrame.Instance.RuntimeProjectionWhy(card, tc, p);
            return rw == null ? "ok: " + string.Join(" ", kinds.ToArray()) : "runtimeDrift: " + rw;
        }
    }
}
