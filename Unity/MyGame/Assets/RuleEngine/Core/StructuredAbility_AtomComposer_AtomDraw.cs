// StructuredAbility_AtomComposer_AtomDraw.cs — 会话517 · Wave2 P-DRAW · M2-01：生产级通用原子 Draw（顶抽 N / ta65 定向抽）
//
// ── 一句话 ────────────────────────────────────────────────────────────────────────────────────────────────────
//   全局原子表里新增一个普通原子 Kind="Draw"：handler 只做三件事——① 封闭形状解码（truth 行 → AtomDrawPayload，休眠残块只记录不施加）；
//   ② 行级只读投影钩（非治疗行 runtime abilityHeal 必须为空；mana 列由默认钩核对）；③ 执行只调两个既有唯一原语：
//   顶抽 = RuleCore.Draw(ctx, side) 逐张；ta65 定向抽 = Dd2DrawSpecificInstance(ctx, owner, inst, by)。
//   ⛔ 不新建入口帧、不新建目标适配器、不持有私有计数/令牌/Dispatch、不按卡号白名单。计数/令牌/Drift 全部走基类 AtomComposerDispatchRows
//   → AtomExecLedger 通道 kernel.v23（令牌 atomv23:<CardId>#<seq>；逐原子统计 "Draw(runs/…/hits/…)"）。
//   登记：manifest 追加 8 参描述符 "atom.draw"（Category=Atom，UnifiedBodyAtoms=true / UnifiedBodyCore=false 由默认值给出），
//   委托只调 AtomComposerRegisterHandler(AtomDrawHandler.Instance)。唯一正文帧 AtomThisCardPlayedFrame 的通用接管路径自动询问到本原子。
//
// ── 覆盖的两类参数模式（会话517 · 原版第一权威 d:/2/tools/decomp_full/AbilityLogic__PlayAbility.c:1439-1454 / AbilityLogic__AddDrawCard.c:19-68）──
//   ① 牌库顶普通抽（ta==any(0)）：PlayAbility.c:1439-1454 case0 → AddDrawCard.c:19-40 `ta==0 ⇒ 循环 local_178 次 AddDrawCard`；
//      local_178 = 1 × (furtherMultiplier>0 ? fm : 1)（PlayAbility.c:185-237；本原子只收 multiplier 严格中性）。
//      pa(playersAffected)∈{0 Both 先施放方后另一方, 10 Self 施放方, 20 Enemy 另一方}，每侧 DrawCount=fm>0?fm:1 张。
//      手牌上限/满手进墓/牌库空疲劳+洗回/抽到广播/本回合抽到记账全在 RuleCore.Draw 原语内；ctx.IsOver 后不再调原语、不计命中。
//      ta==0 时 targetCriteria 其余残格不参与抽法（GetTargets 对 ta0 无收集分支）。
//   ② ta==65 inDeckFiltered 定向抽（tutor）：AddDrawCard.c:42-68 else 支遍历 possibleTargets（施放方己方牌库顶→底的合格牌）逐张 AddDrawSpecificCard；
//      fm(param_5) 不参与指定牌张数。候选=施放方牌库顶→底、排除 hero/whispers、按 includeMinions/includeSpells/keywordFilter 过滤；
//      maxTargets<=0 或 候选数<=maxTargets ⇒ 全取、不掷骰；仅 候选数>maxTargets 时逐次 ctx.GetRandomInt(0,当前个数) 无放回裁剪（原版 GetTargets 默认支）。
//      每个选中实例交 Dd2DrawSpecificInstance（内部同走 RuleCore.Draw 的 AddCardToHandWithinLimit/DrawCore/广播；满手进墓、无合格牌不抽不疲劳）。
//      只收 pa∈{0,10}（possibleTargets 只含施放方己方牌库）；ta∉{0,65} 不归本原子。
//
// ── 封闭形状（与退役旧帧 TacticDrawNext 同一范围；⛔ 不扩面、不借内核核心原子顺带认领混合正文）──────────────────────────
//   · 时机/整卡头闸由唯一正文帧 AtomUnifiedBodyHeadWhy 负责（cardType20 / trigger0 / 无主动替代 / 仅惰性 ephemeral / maxTargets 0..16 …）。
//   · 本 handler 只认 chosenAbility==0 的行；整段 ability[0].logic **每一行** chosenAbility==0（纯抽牌正文）才接管；混入其它 ca 行 ⇒ Rejected 整卡不认领。
//   · 目标适配器复用全局表既有两件：linea_ca0_draw_any（ta0 严格中性）与 linea_ca0_draw_expanded（ta65 / ta0 带残格）；Subject 必须 Player。
//   · 共同前导：multiplier 严格中性；fm≥0；pa∈{0,10,20}（tutor 再收窄 {0,10}）；chanceOfHappening∈{0,100} 必中不掷骰；checkIfCasterInPlay==0。
//   · 同行兄弟块（ca0 只调 AddDrawCard 后返回，兄弟块原版不读）封闭闸：damage=中性或固定正等值 Normal vo0；heal=中性或固定正等值 vo0；
//     buff=中性或 bt1 静态属性残键（增量可负）/ bt3 既有封闭 AddTrait 残形；handBuff/manaBuff/summon 必须中性。不合 ⇒ Rejected 整卡零计数零状态。
//     休眠残块只写入 row.Dormant / payload 诊断字段并入闸日志，⛔ ExecuteRow 绝不读取施加（c4ff：damage{2..2 Normal} + buff{bt1 untilPlayerTurnStart rangeAttackChange=-2}）。
//   · ta65 filters 封闭闸：friendlyUnits=1 ∧ enemyUnits=0；includeMinions/includeSpells∈{0,1} 且不同时为 0；keywordFilter≥0；maxTargets≥0；
//     targetSelectMethod=0；selectFromChooseResolution=0（交互选牌窗不归本原子）；其余牌种/阵营/特性/数值筛选/白名单/countCriteria 全中性。
//
// ── 运行期投影（唯一正文帧通用审计逐行调用）────────────────────────────────────────────────────────────────────
//   RuntimeProjectionWhy：本原子只认非治疗抽牌行 ⇒ 运行期 abilityHeal(0,li) 必须为空（复用既有 AtomBuiltinRuntimeRowHealColumnWhy，与 LineA 抽牌原子同口径）；
//   RuntimeManaProjectionWhy 用基类默认（运行期 abilityMana(0,li) 必须为空）；整卡闭合（卡种/行数/行序/ca）由 AtomUnifiedBodyRuntimeProjectionWhy 核对。
//   旧 TacticDrawNext 帧专用的 36 格 / unitConditions / 旁表镜像审计不随原子迁移（通用路径口径，见 K 报告 §6.4）；真卡四张均投影干净。
//
// ── 退役 ────────────────────────────────────────────────────────────────────────────────────────────────────────
//   StructuredAbility_AtomRegistryManifest.cs 不再登记旧帧 trigger0_tactic_draw_next（旧源码文件留作回退，不注册、不参与任何路径）；
//   旧私有通道 frame.tactic_draw_next 不会被任何生产路径写入；其独立计数/Reset 不再随 manifest Boot/Reset（旧 B570 预期过时，由主对话适配）。
// =====================================================================================================================

using System;
using System.Collections.Generic;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        internal const string AtomDrawKind = "Draw";
        internal const string AtomDrawModuleId = "atom.draw";
        internal const string AtomDrawModeTop = "top";
        internal const string AtomDrawModeTutor = "tutor";
        internal const string AtomDrawLogTag = "Atom.Draw";

        /// <summary>Draw 原子私有载荷（只读值；不写回 truth/CardDef）。</summary>
        internal sealed class AtomDrawPayload : AtomRowPayload
        {
            internal string Mode;             // top / tutor
            internal int DrawCount;           // top：每侧张数 fm>0?fm:1；tutor：0（选中张数运行时由 picks.Count 决定，不吃 fm）
            internal int PlayersAffected;     // 0 Both / 10 Self / 20 Enemy（top）；tutor 只 0/10
            internal int FurtherMultiplier;   // truth 原值（只读诊断；tutor 不参与张数）
            internal int MaxTargets;          // tutor：裁剪上限（0=不裁）
            internal int IncludeMinions;
            internal int IncludeSpells;
            internal int KeywordFilter;
            internal int DormantDamage;       // 只读诊断（休眠残键额；⛔ 不施加）
            internal int DormantHeal;
            internal int DormantBuffType, DormantBuffMelee, DormantBuffRanged, DormantBuffArmour, DormantBuffHealth, DormantBuffTrait, DormantBuffTraitValue, DormantBuffExpiry;
        }

        /// <summary>内核接线（仅由 manifest 描述符 atom.draw 的 Register 委托调用一次）：只登记通用原子 handler「Draw」到全局原子表。</summary>
        internal static void RegisterRowComposerAtomDraw()
        {
            AtomComposerRegisterHandler(AtomDrawHandler.Instance);
        }

        // ── 同行休眠 buff 残键封闭闸（只记录，⛔ 不施加）：bt1 静态属性残键（增量可负；ca0 不读 buff，符号无意义）或 bt3 既有封闭 AddTrait 残形 ──
        static string AtomDrawDormantBuffWhy(CardAbilitiesTruth.BuffDto b, out int buffType, out int traitNumber, out int traitValue, out int melee, out int ranged, out int armour, out int health, out int expiry)
        {
            buffType = traitNumber = traitValue = melee = ranged = armour = health = 0; expiry = 0;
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
                buffType = 1; melee = b.meleeAttackChange; ranged = b.rangeAttackChange; armour = b.armourChange; health = b.healthChange; expiry = ex;
                return null;
            }
            if (b.buffType == 3)
            {
                int tn, tv, dm, dr, da, dh, ex;
                string w = AtomRowComposerDecodeDormantBuff(b, out _, out tn, out tv, out dm, out dr, out da, out dh, out ex);
                if (w != null) return "休眠 buff(bt3)：" + w;
                buffType = 3; traitNumber = tn; traitValue = tv; melee = dm; ranged = dr; armour = da; health = dh; expiry = ex;
                return null;
            }
            return "休眠 buff buffType=" + b.buffType + " 不在已核残键形状 {bt1 静态属性残键, bt3 addTrait}";
        }

        /// <summary>ta65 定向抽 filters 封闭闸（与既有 LineA.DrawExpanded / 退役 DrawNext 同口径逐格）。返回 null=符合。</summary>
        static string AtomDrawTutorCriteriaWhy(CardAbilitiesTruth.CriteriaDto c)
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
            if (c.selectFromChooseResolution != 0) return "selectFromChooseResolution=" + c.selectFromChooseResolution + "≠0（交互选牌窗不归本原子）";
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

        /// <summary>Draw 原子纯 truth 行解码（不改 truth）：ca0 drawCard → AtomDrawPayload。返回 false=该行归本原子但形状不合（整卡 Rejected）。</summary>
        static bool AtomDrawDecodeRow(CardAbilitiesTruth.LogicDto lg, int logicIndex, out AtomDrawPayload payload, out string why)
        {
            payload = null; why = null;
            if (lg == null) { why = "logic[" + logicIndex + "] 为 null"; return false; }
            if (lg.chosenAbility != 0) { why = "logic[" + logicIndex + "] chosenAbility=" + lg.chosenAbility + "≠0 drawCard"; return false; }
            // ① 共同前导（PlayAbility.c:185-237）
            if (!AtomRowComposerCriteriaStrictNeutral(lg.multiplier)) { why = "drawCard multiplier 非严格中性（动态张数/特性和不归本形）"; return false; }
            if (lg.furtherMultiplier < 0) { why = "drawCard furtherMultiplier=" + lg.furtherMultiplier + "<0"; return false; }
            if (lg.playersAffected != 0 && lg.playersAffected != 10 && lg.playersAffected != 20) { why = "drawCard playersAffected=" + lg.playersAffected + "∉{0 Both,10 Self,20 Enemy}"; return false; }
            if (lg.chanceOfHappening != 0 && lg.chanceOfHappening != 100) { why = "drawCard chanceOfHappening=" + lg.chanceOfHappening + "∉{0,100}（需掷骰概率不归本形）"; return false; }
            if (lg.checkIfCasterInPlay != 0) { why = "drawCard checkIfCasterInPlay=" + lg.checkIfCasterInPlay + "≠0（在场条件闸未建模）"; return false; }
            // ② 同行休眠残键封闭闸（只入闸/记录；⛔ 不施加）：damage/heal/buff 封闭残形；handBuff/manaBuff/summon 只收中性。
            string dw = AtomBuiltinDormantDamageWhy(lg.damage);
            if (dw != null) { why = "drawCard 同行休眠 damage：" + dw; return false; }
            int dh = 0;
            string hw = AtomBuiltinDormantHealWhy(lg, out dh);
            if (hw != null) { why = "drawCard 同行休眠 heal：" + hw; return false; }
            int bt, tn, tv, dm, dr, da, dhp, bex;
            string bw = AtomDrawDormantBuffWhy(lg.buff, out bt, out tn, out tv, out dm, out dr, out da, out dhp, out bex);
            if (bw != null) { why = "drawCard 同行" + bw; return false; }
            if (!AtomRowComposerHandBuffNeutral(lg.handBuff)) { why = "drawCard 同行 handBuff 非中性（休眠残块只收 damage/heal/buff）"; return false; }
            if (!PilotTruthManaNeutral(lg.manaBuff)) { why = "drawCard 同行 manaBuff 非中性（休眠残块只收 damage/heal/buff）"; return false; }
            if (!PilotTruthSummonNeutral(lg.summon)) { why = "drawCard 同行 summon 非中性（休眠残块只收 damage/heal/buff）"; return false; }
            int dormantDamage = !PilotTruthDamageNeutral(lg.damage) && lg.damage != null ? lg.damage.minDamage : 0;
            var c = lg.targetCriteria;
            int ta = c != null ? c.targetsAffected : 0;
            // ③ 分支一：ta==any(0) 牌库顶普通抽（AddDrawCard.c:19-40）；残格在 ta==any 支不改抽法。
            if (ta == 0)
            {
                payload = new AtomDrawPayload
                {
                    Mode = AtomDrawModeTop, DrawCount = lg.furtherMultiplier > 0 ? lg.furtherMultiplier : 1, PlayersAffected = lg.playersAffected, FurtherMultiplier = lg.furtherMultiplier,
                    DormantDamage = dormantDamage, DormantHeal = dh,
                    DormantBuffType = bt, DormantBuffTrait = tn, DormantBuffTraitValue = tv, DormantBuffMelee = dm, DormantBuffRanged = dr, DormantBuffArmour = da, DormantBuffHealth = dhp, DormantBuffExpiry = bex,
                };
                return true;
            }
            // ④ 分支二：ta==65 inDeckFiltered 己方牌库定向抽（AddDrawCard.c:42-68）；fm 不改指定牌支张数。
            if (ta != 65) { why = "drawCard targetsAffected=" + ta + "∉{0(any 顶抽),65(inDeckFiltered 定向抽)}"; return false; }
            if (lg.playersAffected != 0 && lg.playersAffected != 10) { why = "定向抽只收 pa∈{0,10}（possibleTargets 只含施放方己方牌库；pa=" + lg.playersAffected + "）"; return false; }
            string cw = AtomDrawTutorCriteriaWhy(c);
            if (cw != null) { why = "定向抽 " + cw; return false; }
            payload = new AtomDrawPayload
            {
                Mode = AtomDrawModeTutor, DrawCount = 0, PlayersAffected = lg.playersAffected, FurtherMultiplier = lg.furtherMultiplier,
                MaxTargets = c.maxTargets, IncludeMinions = c.includeMinions, IncludeSpells = c.includeSpells, KeywordFilter = c.keywordFilter,
                DormantDamage = dormantDamage, DormantHeal = dh,
                DormantBuffType = bt, DormantBuffTrait = tn, DormantBuffTraitValue = tv, DormantBuffMelee = dm, DormantBuffRanged = dr, DormantBuffArmour = da, DormantBuffHealth = dhp, DormantBuffExpiry = bex,
            };
            return true;
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════
        //  通用原子 · Draw（Kind="Draw"；登记来源 atom.draw，UnifiedBodyAtoms=true / Core=false）
        // ════════════════════════════════════════════════════════════════════════════════════════════════
        internal sealed class AtomDrawHandler : AtomRowHandler
        {
            internal static readonly AtomDrawHandler Instance = new AtomDrawHandler();
            AtomDrawHandler() { }

            internal override string Kind { get { return AtomDrawKind; } }
            internal override TargetPayloadRole TargetRole { get { return TargetPayloadRole.Other; } }

            internal override AtomRowDecodeOutcome TryDecodeRow(AtomRowDecodeContext dc, AtomRowComposerRowPlan row, out string why)
            {
                why = null;
                var lg = row != null ? row.Logic : null;
                if (lg == null) return AtomRowDecodeOutcome.NotMine;
                if (lg.chosenAbility != 0) return AtomRowDecodeOutcome.NotMine;   // 非 ca0 行不归 Draw（交后续原子/旧路）
                // ① 试点封闭形：只收「整段 ability[0] 正文全部是 ca0 抽牌行」的纯抽牌正文（与退役旧帧同界；混排正文不归本原子，⛔ 不借内核核心原子扩面）。
                var body = dc != null ? dc.Ability : null;
                if (body != null && body.logic != null)
                {
                    for (int i = 0; i < body.logic.Length; i++)
                    {
                        var sib = body.logic[i];
                        if (sib == null || sib.chosenAbility != 0)
                        {
                            why = "Draw 只收整段纯抽牌正文（每行 chosenAbility==0 drawCard）：logic[" + i + "] chosenAbility=" + (sib != null ? sib.chosenAbility.ToString() : "null") + "≠0，混排正文不归 Draw（交旧路/其它原子）";
                            return AtomRowDecodeOutcome.Rejected;
                        }
                    }
                }
                // ② 目标规格必须来自全局已注册的两个抽牌适配器（纯形状识别；本原子不新建适配器）。
                var t = dc != null ? dc.Target : null;
                if (t == null || t.Subject != AtomRowTargetSubject.Player)
                {
                    why = "Draw 只收非单位玩家行（当前 " + (t != null ? t.Subject + "/" + t.Shape : "null") + "）";
                    return AtomRowDecodeOutcome.Rejected;
                }
                if (!string.Equals(t.Shape, LineACa0DrawAnyAdapter.ShapeKey, StringComparison.Ordinal) && !string.Equals(t.Shape, LineADrawExpandedShape, StringComparison.Ordinal))
                {
                    why = "Draw 目标形状=" + (t.Shape ?? "null") + "∉{" + LineACa0DrawAnyAdapter.ShapeKey + "," + LineADrawExpandedShape + "}";
                    return AtomRowDecodeOutcome.Rejected;
                }
                int ta = t.Criteria != null ? t.Criteria.targetsAffected : 0;
                if (ta != t.Ta) { why = "Draw spec.Ta=" + t.Ta + "≠criteria.targetsAffected " + ta; return AtomRowDecodeOutcome.Rejected; }
                // ③ 纯 truth 行解码（封闭前导/休眠闸/两分支）。
                AtomDrawPayload pl; string dw;
                if (!AtomDrawDecodeRow(lg, row.LogicIndex, out pl, out dw)) { why = "Draw " + dw; return AtomRowDecodeOutcome.Rejected; }
                row.Payload = pl;
                // ④ 休眠残块只写入行记录（只读诊断/投影；⛔ ExecuteRow 不读不施加）。
                if (row.Dormant != null)
                {
                    if (pl.DormantHeal > 0) row.Dormant.HealAmount = pl.DormantHeal;
                    if (pl.DormantBuffType != 0)
                    {
                        row.Dormant.BuffType = pl.DormantBuffType; row.Dormant.BuffTrait = pl.DormantBuffTrait; row.Dormant.BuffTraitValue = pl.DormantBuffTraitValue;
                        row.Dormant.BuffMelee = pl.DormantBuffMelee; row.Dormant.BuffRanged = pl.DormantBuffRanged; row.Dormant.BuffArmour = pl.DormantBuffArmour; row.Dormant.BuffHealth = pl.DormantBuffHealth; row.Dormant.BuffExpiry = pl.DormantBuffExpiry;
                    }
                }
                return AtomRowDecodeOutcome.Accepted;
            }

            /// <summary>行级运行期投影：非治疗抽牌行 ⇒ 运行期 abilityHeal 列必须为空（与 LineA 抽牌原子同一既有钩子）；mana 列由基类默认钩核对。</summary>
            internal override string RuntimeProjectionWhy(AtomRowProjectionContext pc)
            {
                return LineARuntimeRowHealColumnWhy(pc);
            }

            internal override int ExecuteRow(AtomRowExecuteContext ec)
            {
                var p = ec != null && ec.Step != null ? ec.Step.Payload as AtomDrawPayload : null;
                if (p == null) return 0;
                if (string.Equals(p.Mode, AtomDrawModeTutor, StringComparison.Ordinal)) return AtomDrawExecuteTutor(ec, p);
                return AtomDrawExecuteTop(ec, p);
            }
        }

        /// <summary>顶抽分支：pa∈{0 Both,10 Self,20 Enemy}；每侧 DrawCount 张，逐张调唯一原语 RuleCore.Draw(ctx, side)。返回实际调用次数（命中数）。</summary>
        static int AtomDrawExecuteTop(AtomRowExecuteContext ec, AtomDrawPayload p)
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
                for (int n = 0; n < count; n++)
                {
                    if (ctx.IsOver)
                    {
                        ctx.Log(by + "：ca0 drawCard（" + AtomDrawLogTag + " · 牌库顶 · 玩家 " + side + " · 第 " + (n + 1) + "/" + count + " 张）⇒ ctx.IsOver 已终局，跳过 RuleCore.Draw（不计命中）");
                        break;
                    }
                    RuleCore.Draw(ctx, side);
                    hits++;
                }
            }
            var po = ctx.Players[owner]; var pe = ctx.Players[other];
            ctx.Log(by + "：ca0 drawCard（" + AtomDrawLogTag + " · 牌库顶普通抽 · playersAffected=" + p.PlayersAffected + " · 每侧固定 " + count + " 张 · fm=" + p.FurtherMultiplier + " · multiplier=any · 目标残格不参与 ta==any 支）⇒ 唯一原语 RuleCore.Draw 调用 " + hits + "/" + (sides.Length * count) + " 次 · 玩家" + owner + " 手牌 " + h0 + "→" + po.Hand.Count + " 牌库 " + d0 + "→" + po.Deck.Count + " 疲劳 " + f0 + "→" + po.Fatigue + " · 玩家" + other + " 手牌 " + h1 + "→" + pe.Hand.Count + " 牌库 " + d1 + "→" + pe.Deck.Count + " 疲劳 " + f1 + "→" + pe.Fatigue + " · 休眠残键(只记录不施加) damage=" + p.DormantDamage + " heal=" + p.DormantHeal + " buffType=" + p.DormantBuffType + " buffRangeChange=" + p.DormantBuffRanged);
            return hits;
        }

        /// <summary>ta65 定向抽分支：候选=施放方己方牌库顶→底满足 includeMinions/includeSpells/keywordFilter 的牌；仅在候选数>maxTargets 时无放回随机裁剪；
        /// 逐张调唯一指定牌原语 Dd2DrawSpecificInstance。返回成功张数（命中数）。fm 不参与指定牌支张数。</summary>
        static int AtomDrawExecuteTutor(AtomRowExecuteContext ec, AtomDrawPayload p)
        {
            var ctx = ec.Ctx; int owner = ec.Owner; string by = ec.By;
            var ps = ctx.Players[owner];
            if (ctx.IsOver) { ctx.Log(by + "：ca0 drawCard（" + AtomDrawLogTag + " · 定向抽 ta65）⇒ ctx.IsOver 已终局，跳过（不计命中、不掷骰）"); return 0; }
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
                ctx.Log(by + "：ca0 drawCard（" + AtomDrawLogTag + " · 定向抽 ta65）候选卡 keyword 判不了（" + unknownGap + "）⇒ 整行不结算、零抽牌零随机（不猜）");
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
                if (Dd2DrawSpecificInstance(ctx, owner, picks[i], by)) n++;
            }
            ctx.Log(by + "：ca0 drawCard（" + AtomDrawLogTag + " · 定向抽 ta65 inDeckFiltered · pa=" + p.PlayersAffected + " · 己方牌库 " + (ps.Deck == null ? 0 : ps.Deck.Count) + " 张 → 候选 " + candidates.Count + "（includeMinions=" + p.IncludeMinions + " includeSpells=" + p.IncludeSpells + " keywordFilter=" + p.KeywordFilter + " maxTargets=" + p.MaxTargets + "）→ 选中 " + picks.Count + " · 随机裁剪消耗 " + rngDraws + " 格 · fm=" + p.FurtherMultiplier + " 不参与指定牌支张数 · 休眠残键(只记录不施加) damage=" + p.DormantDamage + " heal=" + p.DormantHeal + " buffType=" + p.DormantBuffType + " buffRangeChange=" + p.DormantBuffRanged + "）⇒ Dd2DrawSpecificInstance 成功 " + n + "/" + picks.Count + " 次");
            return n;
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════
        //  公共 ForTest 门面（只读/合成探针；与生产共用同一帧/解码/handler/原语；⛔ 生产侧别调）
        // ════════════════════════════════════════════════════════════════════════════════════════════════
        public sealed class AtomDrawSnapshot
        {
            public string CardId, Name, FrameKey, AbilityCanon;
            public bool UnifiedGenericPath;
            public int RowCount, CardType, Keyword, Targeted, MaxTargets, AbilityCount;
            public string[] RowLogicCanons, Kind, Mode, TargetShape;
            public int[] Ca, Ta, DrawCount, PlayersAffected, FurtherMultiplier, MaxTargetsRow, IncludeMinions, IncludeSpells, KeywordFilter, TutorMaxTargets, DormantDamage, DormantHeal;
            public int[] DormantBuffType, DormantBuffMelee, DormantBuffRanged, DormantBuffArmour, DormantBuffHealth, DormantBuffTrait, DormantBuffTraitValue, DormantBuffExpiry;
        }

        static AtomDrawSnapshot AtomDrawSnapshotOf(AtomRowComposerPlan p)
        {
            var tc = p.Truth; int n = p.Steps.Count;
            var s = new AtomDrawSnapshot
            {
                CardId = p.CardId, Name = p.Name, FrameKey = p.FrameKey, RowCount = n, CardType = tc.cardType, Keyword = tc.keyword, Targeted = tc.targeted, MaxTargets = tc.maxTargets,
                AbilityCount = tc.abilities != null ? tc.abilities.Length : 0, AbilityCanon = tc.abilities != null && tc.abilities.Length > 0 ? GtCanonAbility(tc.abilities[0]) : null,
                UnifiedGenericPath = p.UnifiedGenericPath,
                RowLogicCanons = new string[n], Kind = new string[n], Mode = new string[n], TargetShape = new string[n], Ca = new int[n], Ta = new int[n], DrawCount = new int[n], PlayersAffected = new int[n],
                FurtherMultiplier = new int[n], MaxTargetsRow = new int[n], IncludeMinions = new int[n], IncludeSpells = new int[n], KeywordFilter = new int[n], TutorMaxTargets = new int[n], DormantDamage = new int[n], DormantHeal = new int[n],
                DormantBuffType = new int[n], DormantBuffMelee = new int[n], DormantBuffRanged = new int[n], DormantBuffArmour = new int[n], DormantBuffHealth = new int[n], DormantBuffTrait = new int[n], DormantBuffTraitValue = new int[n], DormantBuffExpiry = new int[n],
            };
            for (int i = 0; i < n; i++)
            {
                var st = p.Steps[i];
                s.Kind[i] = AtomExecAtomKindOf(st); s.Ca[i] = st.Ca; s.Ta[i] = st.Target != null ? st.Target.Ta : -1; s.TargetShape[i] = st.Target != null ? st.Target.Shape : null;
                s.RowLogicCanons[i] = GtCanonLogic(st.Logic) ?? "";
                var pl = st.Payload as AtomDrawPayload;
                if (pl != null)
                {
                    s.Mode[i] = pl.Mode; s.DrawCount[i] = pl.DrawCount; s.PlayersAffected[i] = pl.PlayersAffected; s.FurtherMultiplier[i] = pl.FurtherMultiplier; s.MaxTargetsRow[i] = pl.MaxTargets;
                    s.IncludeMinions[i] = pl.IncludeMinions; s.IncludeSpells[i] = pl.IncludeSpells; s.KeywordFilter[i] = pl.KeywordFilter; s.TutorMaxTargets[i] = pl.MaxTargets;
                    s.DormantDamage[i] = pl.DormantDamage; s.DormantHeal[i] = pl.DormantHeal;
                    s.DormantBuffType[i] = pl.DormantBuffType; s.DormantBuffMelee[i] = pl.DormantBuffMelee; s.DormantBuffRanged[i] = pl.DormantBuffRanged; s.DormantBuffArmour[i] = pl.DormantBuffArmour; s.DormantBuffHealth[i] = pl.DormantBuffHealth;
                    s.DormantBuffTrait[i] = pl.DormantBuffTrait; s.DormantBuffTraitValue[i] = pl.DormantBuffTraitValue; s.DormantBuffExpiry[i] = pl.DormantBuffExpiry;
                }
            }
            return s;
        }

        /// <summary>ForTest 纯 truth 解码（与生产同一入口帧 AtomThisCardPlayedFrame.TryDecodeTruth；占位 CardDef 只承载 id/name/tactic）。返回 null=未被统一帧经 Draw 原子认领（why=原因），零计数。</summary>
        public static AtomDrawSnapshot AtomDrawDecodeTruthForTest(CardAbilitiesTruth.CardDto tc, out string why)
        {
            why = null;
            if (tc == null) { why = "truth 为空"; return null; }
            var placeholder = TacticUtilitySynthCard(tc);
            AtomComposerEnsureKernel();
            var frame = AtomThisCardPlayedFrame.Instance;
            AtomRowComposerPlan plan;
            if (!frame.TryDecodeTruth(placeholder, tc, out plan, out why) || plan == null)
            {
                AtomRowComposerPlan gplan; string gwhy;
                frame.TryDecodeTruthGeneric(placeholder, tc, out gplan, out gwhy);
                why = gwhy ?? why;
                return null;
            }
            bool hasDraw = false;
            if (plan.Steps != null) for (int i = 0; i < plan.Steps.Count; i++) if (plan.Steps[i] != null && ReferenceEquals(plan.Steps[i].Handler, AtomDrawHandler.Instance)) hasDraw = true;
            if (!hasDraw) { why = "统一帧解码未命中 Draw 原子（旧窄形路径或其他原子）"; return null; }
            return AtomDrawSnapshotOf(plan);
        }

        /// <summary>ForTest：以给定 truth DTO 驱动生产帧 AtomThisCardPlayedFrame 的真实执行体（TryDecodeTruth → PreExecutionGuard → PreResolveTargets → TryPayGate → Dispatch；同一 handler/原语/台账）。只驱动统一帧通用路径的新原子 plan；不查 truth 文件、不绕过形状闸。</summary>
        public static bool AtomDrawTryExecuteForTest(BattleContext ctx, int owner, CardDef card, CardAbilitiesTruth.CardDto tc, UnitState chosen, out int fired)
        {
            fired = 0;
            if (ctx == null || card == null || tc == null || owner < 0 || owner > 1) return false;
            AtomComposerEnsureKernel();
            var frame = AtomThisCardPlayedFrame.Instance;
            AtomRowComposerPlan plan; string why;
            if (!frame.TryDecodeTruth(card, tc, out plan, out why) || plan == null) return false;
            if (!plan.UnifiedGenericPath || !AtomUnifiedPlanUsesNewAtom(plan)) return false;
            var req = new AtomRowExecutionRequest { Ctx = ctx, Owner = owner, Card = card, Chosen = chosen };
            if (!frame.PreExecutionGuard(req, plan)) return false;
            List<UnitState>[] resolved;
            if (!frame.PreResolveTargets(req, plan, out resolved)) return false;
            string deny;
            if (!frame.TryPayGate(req, plan, out deny)) return false;
            return frame.Dispatch(req, plan, resolved, out fired);
        }

        /// <summary>ForTest 只读诊断：对给定 live CardDef/CardAbilitiesTruth.Find(card.Id) 走生产唯一帧解码并调用同一 RuntimeProjectionWhy（不记 Drift、不改计数/状态）。返回 null=吻合（planWhy 也 null）；否则为漂移原因或 planWhy=不属本帧。</summary>
        public static string AtomDrawRuntimeProbeScratchForTest(CardDef card, out string planWhy)
        {
            planWhy = null;
            if (card == null || string.IsNullOrEmpty(card.Id)) { planWhy = "card 为空"; return null; }
            var tc = CardAbilitiesTruth.Find(card.Id);
            if (tc == null) { planWhy = "truth 缺失"; return null; }
            AtomComposerEnsureKernel();
            var frame = AtomThisCardPlayedFrame.Instance;
            AtomRowComposerPlan plan;
            if (!frame.TryDecodeTruth(card, tc, out plan, out planWhy) || plan == null) return null;
            if (!plan.UnifiedGenericPath) { planWhy = "plan 非统一帧通用路径"; return null; }
            return frame.RuntimeProjectionWhy(card, tc, plan);
        }
    }
}
