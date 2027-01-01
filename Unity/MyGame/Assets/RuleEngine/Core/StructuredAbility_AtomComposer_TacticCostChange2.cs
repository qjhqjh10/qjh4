// StructuredAbility_AtomComposer_TacticCostChange2.cs — 会话516 · 线 costchange2 · 改费能力第二波（通用扩面；B567）
//
// ── 定位（⛔ 无卡号白名单/逐卡事实表；只在本族帧 trigger0_tactic_costchange_bulk（Order=-20）内扩面；不改内核/旧断言/truth）──
//   会话514 的 TacticCostChange.cs 只收 ca30 buffEffect bt2（ta30 回手后续 / ta50 / ta51 / ta65），且被上游内置 AddStats/Trait 的
//   `AtomBuiltinRowPreambleWhy` 先行截走 `ca30 + playersAffected≠0`。本文件在同一帧里追加三件**通用**能力（私有适配器/handler 不进全局注册表，
//   其它帧/旧 owner 看不到 ⇒ 不会把别族卡拉进内置帧/AtomMix/TacticUtility）：
//
//   A. `TacticCostChange.PrevFilteredCost`（新 kind；私有适配器 costchange_ta150_prev_filtered）
//      ca30 buffEffect bt2 固定 costChange + targetCriteria.targetsAffected==150(previousAbilityFiltered)。
//      原版（dsh 实读 d:/2/tools/decomp_full/AbilityLogic__GetTargets.c:867-890）：ta150 把静态表 previousAbilityTargets 整表 AddRange 成候选池，
//      随后**不 return**，落进 :1086 起的常规逐候选 FilterMethods.CheckIfMeetsCriteria(thisCard,candidate,targetCard,criteria)（阵营/卡种/关键词/条件…）。
//      上一跳表（AbilityLogic__SetPreviousAbilityTargets.c:19-28）= 清空后 AddRange(targets)。谁写它：AbilityLogic.PlayAbility 的 ca0 drawCard 支
//      （clean AbilityLogic.cs:380-434；Ghidra PlayAbility.c:1439-1454 只 AddDrawCard）在 AddDrawCard 后 SetPreviousAbilityTargets(abilityTargetsToSave)；
//      AddDrawCard（Ghidra AbilityLogic__AddDrawCard.c:19-40 ta==any 支 / clean :118-157）把 `manager.GetNextCardsInDeck(isPlayer, multiplierFactor)`
//      （clean BattleManager.cs:19658-19678 = 当前抽牌序前 N 张，不洗牌不掷骰）并入 abilityTargetsToSave。回合切换时 BattleManager._NextTurn 把静态表换新
//      （Ghidra BattleManager._NextTurn_d__395__MoveNext.c:244-249）。⇒ 本帧只认「同一 ability 前面有 ca0 ta==any 牌库顶抽（由既有 LineA.DrawExpanded top 执行）
//      紧跟 ca30 bt2 ta150」这一条可静态闭合的上一跳链：Dispatch 在抽牌行**执行前**按原版 GetNextCardsInDeck 口径快照抽牌序前 N 张（含所属方），
//      紧随的 ta150 行用既有唯一判据 CountEval.CardPoolCandidatePasses（→TargetCriteriaEval.MatchesRawCard）过筛，逐张复用既有唯一原语 CostChangePinCard 钉费。
//      其它写 previousAbilityTargets 的原版分支（ca100 create 等）不在本波；没有前序受支持生产者的 ta150 行整卡拒认（不读陈旧表）。
//
//   B. `TacticCostChange.HandBuffCost`（新 kind；私有适配器 costchange_timed_handbuff）
//      ca50 buffHand 且 handBuff.cardEffect bt2 changeCost −N、untilEndOfTurn=1、limitedUses=1/numberOfUses=1、playersAffected∈{0,10,20}、
//      handBuff.targetCriteria ta50 己方手牌部队（keyword∈{0 Infantry,5? 见下}）。原版 ca50 支（Ghidra AbilityLogic__PlayAbility.c:1377-1437）只读 logic.handBuff(+0x60)
//      → BattleManager__AddHandEffect；同行逻辑级 buff(+0x50)/playersAffected(+0x20)/targetCriteria 残键不参与选目标/不施加（ca50 的收件手牌由 handBuff.targetCriteria 定）。
//      与 TacticUtility.HandBuffCost 的既有封闭形（lg 级全中性 + 永久 + 不限次/仅永久限次）**互斥**：本形只收 untilEndOfTurn==1 ∧ limitedUses==1 ∧ numberOfUses==1，
//      TacticUtility 对 untilEndOfTurn≠0/非中性 lg 级残键一律 Rejected ⇒ 不抢 GOF53/SOR61 等旧认领。落点唯一原语 = 既有 RunHandBuffRowOfEnchantment（B115_W20；
//      会话515 已修限次核销 Tag 与侧别闸），本文件不复制手牌费用表/不建到期器。
//
//   C. 私有优先路由 + 同帧休眠放宽（不新增 kind，仍用既有 `TacticCostChange.BuffEffectCost` / `LineA.DrawExpanded`）：
//      C1. 内核全局 handler 顺序里内置 AtomAddStatsHandler 对 chosenAbility==30 先跑 `AtomBuiltinRowPreambleWhy`：`playersAffected!=0` ⇒ Rejected（不论 buffType），
//          使会话514 的 TacticCostChangeBuffHandler 自身 `pa∈{0,10,20}` 放行对 ca30 bt2 永不可达。原版 ca30 bt2 支只读 buffEffect、不读逻辑级 pa（既有实读锚点）。
//          本帧私有解码对 `ca30 + buff.buffType==2` 的行先问 TacticCostChangeBuffHandler（它已有严格闸），不再让内置 AddStats/Trait 的 bt1/bt3 前导误挡 bt2。
//      C2. 既有 LineA.DrawExpandedHandler 对同行休眠 buff 采取「本批不收」的保守闸（非原版语义：ca0 支只 AddDrawCard 后 SetPreviousAbilityTargets，不读 +0x50 buff）。
//          本帧对 ca0 ta65/top 行在全局拒认后追加私有封闭解码：仅当同行 damage/heal/handBuff/manaBuff/summon 全中性、且唯一非中性残块 buff 是
//          TacticCostChangeDecodeBuff 可严格解码的 bt2 固定 changeCost 时接受（只入日志/⛔ 不施加），载荷/执行仍交既有 LineADrawExpandedHandler 同一实例。
//          非 bt2/其它兄弟非中性的 ca0 行照旧拒认。
// =====================================================================================================================
using System;
using System.Collections.Generic;
using System.Text;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        internal const string TacticCostChangeKindHandBuffCost = "TacticCostChange.HandBuffCost";
        internal const string TacticCostChangeKindPrevFilteredCost = "TacticCostChange.PrevFilteredCost";
        internal const string TacticCostChangeShapeTimedHandBuff = "costchange_timed_handbuff";
        internal const string TacticCostChangeShapePrevFiltered = "costchange_ta150_prev_filtered";
        internal const int TacticCostChangeModePrevFiltered = 2;

        // ── 本波独立计数（随内核 Reset → ResetTacticCostChangeCounters → ResetTacticCostChange2Counters 归零）──────────────
        static int _tcc2HandBuffRows, _tcc2HandBuffApplied, _tcc2PrevRows, _tcc2PrevSeen, _tcc2PrevPinned, _tcc2RelaxedDrawDecodes;
        public static int StructuredTacticCostChangeHandBuffRowsForTest { get { return _tcc2HandBuffRows; } }
        public static int StructuredTacticCostChangeHandBuffAppliedForTest { get { return _tcc2HandBuffApplied; } }
        public static int StructuredTacticCostChangePrevRowsForTest { get { return _tcc2PrevRows; } }
        public static int StructuredTacticCostChangePrevSeenForTest { get { return _tcc2PrevSeen; } }
        public static int StructuredTacticCostChangePrevPinnedForTest { get { return _tcc2PrevPinned; } }
        public static int StructuredTacticCostChangeRelaxedDrawDecodesForTest { get { return _tcc2RelaxedDrawDecodes; } }
        internal static void ResetTacticCostChange2Counters()
        {
            _tcc2HandBuffRows = 0; _tcc2HandBuffApplied = 0; _tcc2PrevRows = 0; _tcc2PrevSeen = 0; _tcc2PrevPinned = 0; _tcc2RelaxedDrawDecodes = 0;
            _tacticCostChange2PrevRuntime = null;
        }

        // ── 载荷 ─────────────────────────────────────────────────────────────────────────────────────────────
        /// <summary>ca50 buffHand · 限次限时改费（bt2 EOT limited 1/1）。Dormant* 只入闸/日志，⛔ 不施加。</summary>
        sealed class TacticCostChangeHandBuffPayload : AtomRowPayload
        {
            internal int CostChange, HandPlayersAffected, LimitedUses, NumberOfUses, UntilEndOfTurn;
            internal int HandTa, HandFriendlyUnits, HandEnemyUnits, HandIncludeMinions, HandIncludeSpells, HandKeywordFilter, HandMaxTargets;
            internal int DormantLogicPa, DormantLogicCriteriaTa, DormantTargetMaxTargets, DormantBuffType, DormantBuffDelta, DormantBuffEot;
        }

        /// <summary>上一跳目标表的运行期条目：抽牌行执行前按原版 GetNextCardsInDeck 口径快照（实例 + 所属方）。</summary>
        internal sealed class TacticCostChangePrevEntry
        {
            internal CardInstance Inst;
            internal int Side;
        }
        static List<TacticCostChangePrevEntry> _tacticCostChange2PrevRuntime;

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  私有适配器（不注册进全局 _atomRowTargetAdapterOrder；仅 TacticCostChangeDecodeRowListFull 询问）
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        internal sealed class TacticCostChangeTimedHandBuffAdapter : AtomRowTargetAdapter
        {
            internal static readonly TacticCostChangeTimedHandBuffAdapter Instance = new TacticCostChangeTimedHandBuffAdapter();
            TacticCostChangeTimedHandBuffAdapter() { }
            internal override string Shape { get { return TacticCostChangeShapeTimedHandBuff; } }
            internal override AtomRowTargetSubject Subject { get { return AtomRowTargetSubject.Player; } }

            internal override bool TryClassify(CardAbilitiesTruth.CardDto tc, int abilityIndex, int logicIndex, CardAbilitiesTruth.LogicDto lg, out AtomRowTargetSpec spec, out string why)
            {
                spec = null; why = null;
                if (lg == null || lg.chosenAbility != 50) return false;
                // 让路既有 TacticUtility 适配器：逻辑级 criteria 严格中性的 ca50 行仍归全局表（GOF53/SOR61 等旧认领逐字不变）
                AtomRowTargetSpec other; string ow;
                if (TacticUtilityCa50HandBuffAdapter.Instance.TryClassify(tc, abilityIndex, logicIndex, lg, out other, out ow) && other != null) return false;
                var c = lg.targetCriteria;
                spec = new AtomRowTargetSpec { Shape = TacticCostChangeShapeTimedHandBuff, Ta = c != null ? c.targetsAffected : 0, Subject = AtomRowTargetSubject.Player, Criteria = c };
                return true;
            }

            internal override AtomRowTargetResolution Resolve(AtomRowTargetResolveContext rc)
            {
                return new AtomRowTargetResolution { Status = TargetStatus.Ok, Targets = new List<UnitState>() };
            }
        }

        internal sealed class TacticCostChangePrevFilteredAdapter : AtomRowTargetAdapter
        {
            internal static readonly TacticCostChangePrevFilteredAdapter Instance = new TacticCostChangePrevFilteredAdapter();
            TacticCostChangePrevFilteredAdapter() { }
            internal override string Shape { get { return TacticCostChangeShapePrevFiltered; } }
            internal override AtomRowTargetSubject Subject { get { return AtomRowTargetSubject.Player; } }

            internal override bool TryClassify(CardAbilitiesTruth.CardDto tc, int abilityIndex, int logicIndex, CardAbilitiesTruth.LogicDto lg, out AtomRowTargetSpec spec, out string why)
            {
                spec = null; why = null;
                if (lg == null || lg.chosenAbility != 30) return false;
                var c = lg.targetCriteria;
                if (c == null || c.targetsAffected != 150) return false;
                spec = new AtomRowTargetSpec { Shape = TacticCostChangeShapePrevFiltered, Ta = 150, Subject = AtomRowTargetSubject.Player, Criteria = c };
                return true;
            }

            internal override AtomRowTargetResolution Resolve(AtomRowTargetResolveContext rc)
            {
                // 非单位行：收件人是上一跳抽到的牌实例（运行期上下文），执行前不调 ResolveUnitTargets、不掷骰。
                return new AtomRowTargetResolution { Status = TargetStatus.Ok, Targets = new List<UnitState>() };
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  A · TacticCostChange.PrevFilteredCost（ca30 bt2 · ta150 previousAbilityFiltered）
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        /// <summary>ta150 封闭 criteria（上一跳抽到的牌再筛；只收 CountEval.CardPoolCandidatePasses 已建模的牌面筛选格）：己方、含部队/可含战术（至少一种）、keyword∈{0,5,10,30}，无裁剪/无选择集/无排除。返回 null=吻合。</summary>
        internal static string TacticCostChangePrevFilteredCriteriaWhy(CardAbilitiesTruth.CriteriaDto c, int ta)
        {
            if (c == null) return "targetCriteria 缺席";
            if (ta != 150 || c.targetsAffected != 150) return "targetsAffected=" + (c != null ? c.targetsAffected : -1) + "≠150(previousAbilityFiltered)";
            if (c.friendlyUnits != 1 || c.enemyUnits != 0) return "只收己方上一跳目标（friendlyUnits=1 enemyUnits=0；实际 " + c.friendlyUnits + "/" + c.enemyUnits + "）";
            if (c.includeMinions != 0 && c.includeMinions != 1) return "includeMinions=" + c.includeMinions + "∉{0,1}";
            if (c.includeSpells != 0 && c.includeSpells != 1) return "includeSpells=" + c.includeSpells + "∉{0,1}";
            if (c.includeMinions == 0 && c.includeSpells == 0) return "includeMinions/includeSpells 同为 0（无候选卡种类）";
            if (c.keywordFilter != 0 && c.keywordFilter != 5 && c.keywordFilter != 10 && c.keywordFilter != 30) return "keywordFilter=" + c.keywordFilter + " 未建模（只收 0 无 / 5 Infantry / 10 Vehicle / 30 Drone）";
            if (c.includeHero != 0 || c.includeWhispers != 0 || c.includeWeapons != 0 || c.includeRemnants != 0 || c.includeHeroParts != 0 || c.includeSelf != 0) return "夹带其它卡种/自身旗标（hero/whispers/weapons/remnants/heroParts/self）";
            if (c.excludeNotSelf != 0 || c.excludeSimilarCards != 0 || c.excludeTargetted != 0 || c.excludeFriendlyHero != 0 || c.excludeEnemyHero != 0 || c.excludeRace != 0 || c.excludeTrait != 0 || c.excludeCondition != 0) return "夹带排除旗标（exclude*）";
            if (c.chosenArmy != 0 || c.armyFilter != 0 || c.traitsFilter != 0 || c.conditionsFilter != 0) return "夹带阵营/特性/条件筛选";
            if (c.maxTargets != 0 || c.targetSelectMethod != 0) return "夹带 maxTargets/targetSelectMethod 裁剪（ta150 只收全量施加、无随机）";
            if (c.selectFromChooseResolution != 0) return "selectFromChooseResolution≠0（交互选择窗 D1 不归本帧）";
            if (c.spellType != 0) return "spellType=" + c.spellType + "≠0";
            if (c.attackFilter != 0 || c.attackFilterOption != 0 || c.currentHealthFilter != 0 || c.currentHealthFilterOption != 0 || c.manaCostFilter != 0 || c.manaCostFilterOption != 0 || c.rarityFilter != 0 || c.rarityFilterOption != 0) return "夹带数值/稀有度筛选";
            if (c.playerTurn != 0 || c.countOptions != 0 || c.triggerIf != 0 || c.referenceValue != 0) return "夹带棋盘标量";
            if (c.countCriteria != null && !TruthCriteriaAbsent(c.countCriteria.ToCriteriaDto())) return "夹带 countCriteria";
            if (c.filterSpecificCards != null && c.filterSpecificCards.Length > 0) return "夹带 filterSpecificCards 白名单";
            if (c.excludeEnchantments != null && c.excludeEnchantments.Length > 0) return "夹带 excludeEnchantments";
            return null;
        }

        internal sealed class TacticCostChangePrevFilteredHandler : AtomRowHandler
        {
            internal static readonly TacticCostChangePrevFilteredHandler Instance = new TacticCostChangePrevFilteredHandler();
            TacticCostChangePrevFilteredHandler() { }
            internal override string Kind { get { return TacticCostChangeKindPrevFilteredCost; } }
            internal override TargetPayloadRole TargetRole { get { return TargetPayloadRole.Other; } }

            internal override AtomRowDecodeOutcome TryDecodeRow(AtomRowDecodeContext dc, AtomRowComposerRowPlan row, out string why)
            {
                why = null;
                var lg = row != null ? row.Logic : null;
                if (lg == null) return AtomRowDecodeOutcome.NotMine;
                if (lg.chosenAbility != 30) return AtomRowDecodeOutcome.NotMine;
                var b = lg.buff;
                if (b == null || PilotTruthBuffNeutral(b) || b.buffType != 2) { why = "ca30 ta150 previousAbilityFiltered 只收 buffEffect bt2 changeCost（非中性）；当前 buff=" + (b == null ? "null" : ("bt" + b.buffType + "/cost" + b.costChange)) + "（同行 handBuff/manaBuff 不归本支）"; return AtomRowDecodeOutcome.Rejected; }
                // ① 行级活性修饰（同既有 TacticCostChangeBuffHandler：playersAffected 对 ca30 不读，只收合法枚举；chance/checkCaster/multiplier/fm 为真实前导闸）
                if (lg.playersAffected != 0 && lg.playersAffected != 10 && lg.playersAffected != 20) { why = "ca30 ta150 playersAffected=" + lg.playersAffected + "∉{0,10,20}"; return AtomRowDecodeOutcome.Rejected; }
                if (lg.chanceOfHappening != 0) { why = "ca30 ta150 chanceOfHappening=" + lg.chanceOfHappening + "≠0（概率不归本形）"; return AtomRowDecodeOutcome.Rejected; }
                if (lg.checkIfCasterInPlay != 0) { why = "ca30 ta150 checkIfCasterInPlay=" + lg.checkIfCasterInPlay + "≠0"; return AtomRowDecodeOutcome.Rejected; }
                if (!AtomRowComposerCriteriaStrictNeutral(lg.multiplier)) { why = "ca30 ta150 multiplier 非缺席/any（动态倍率不归本形）"; return AtomRowDecodeOutcome.Rejected; }
                int fm = lg.furtherMultiplier;
                if (fm != 0) { why = "ca30 ta150 furtherMultiplier=" + fm + "≠0（本封闭形只收缺席/0）"; return AtomRowDecodeOutcome.Rejected; }
                // ② 同行休眠残块（ca30 只读 +0x50 buffEffect）：只过封闭闸/诊断，⛔ 不施加
                int dd = 0, dh = 0, dHand = 0, dMana = 0;
                string dw = AtomBuiltinDormantDamageWhy(lg.damage); if (dw != null) { why = "ca30 ta150 同行休眠 damage 不在封闭残形：" + dw; return AtomRowDecodeOutcome.Rejected; }
                if (!PilotTruthDamageNeutral(lg.damage)) dd = 1;
                string hw = AtomBuiltinDormantHealWhy(lg, out dh); if (hw != null) { why = "ca30 ta150 同行休眠 heal 不在封闭残形：" + hw; return AtomRowDecodeOutcome.Rejected; }
                string hbw = AtomBuiltinDormantHandBuffWhy(lg.handBuff); if (hbw != null) { why = "ca30 ta150 同行休眠 handBuff 不在封闭残形：" + hbw; return AtomRowDecodeOutcome.Rejected; }
                if (!AtomRowComposerHandBuffNeutral(lg.handBuff)) dHand = 1;
                string mbw = AtomBuiltinDormantManaBuffWhy(lg.manaBuff); if (mbw != null) { why = "ca30 ta150 同行休眠 manaBuff 不在封闭残形：" + mbw; return AtomRowDecodeOutcome.Rejected; }
                if (!PilotTruthManaNeutral(lg.manaBuff)) dMana = 1;
                if (!PilotTruthSummonNeutral(lg.summon)) { why = "ca30 ta150 同行休眠 summon 非中性（ca30 不读；本形不收）"; return AtomRowDecodeOutcome.Rejected; }
                // ③ 载荷（固定 costChange；永久/EOT；与既有 bt2 封闭解码同一实现）
                var payload = new TacticCostChangeBuffPayload { DormantPa = lg.playersAffected, DormantHeal = dh, DormantDamage = dd, DormantHandBuff = dHand, DormantManaBuff = dMana };
                string bw = TacticCostChangeDecodeBuff(lg, b, payload);
                if (bw != null) { why = "ca30 ta150 " + bw; return AtomRowDecodeOutcome.Rejected; }
                // ④ 目标形（私有适配器 costchange_ta150_prev_filtered；Subject=Player 空表）
                var t = dc != null ? dc.Target : null;
                if (t == null || t.Subject != AtomRowTargetSubject.Player || !string.Equals(t.Shape, TacticCostChangeShapePrevFiltered, StringComparison.Ordinal))
                { why = "ca30 ta150 只收 costchange_ta150_prev_filtered 非单位目标行（当前 " + (t != null ? (t.Subject + "/" + t.Shape) : "null") + "）"; return AtomRowDecodeOutcome.Rejected; }
                // ⑤ 上一跳生产者：同一 ability 前面必须恰有受支持的 ca0 ta==any 牌库顶抽行（由 LineA.DrawExpanded top 执行 ⇒ 其目标最左原则见文件头）
                var ab = dc.Ability;
                if (ab == null || ab.logic == null) { why = "ca30 ta150 无 ability.logic"; return AtomRowDecodeOutcome.Rejected; }
                bool producer = false;
                for (int j = 0; j < dc.LogicIndex && j < ab.logic.Length; j++)
                {
                    var e = ab.logic[j];
                    if (e == null || e.chosenAbility != 0) continue;
                    int eta = e.targetCriteria != null ? e.targetCriteria.targetsAffected : 0;
                    if (eta == 0) producer = true;
                }
                if (!producer) { why = "ca30 ta150 前面没有 ca0 ta==any 牌库顶抽行（原子 composer 无上一跳目标表来源 ⇒ 不读陈旧表）"; return AtomRowDecodeOutcome.Rejected; }
                string cw = TacticCostChangePrevFilteredCriteriaWhy(lg.targetCriteria, t.Ta);
                if (cw != null) { why = "ca30 ta150 " + cw; return AtomRowDecodeOutcome.Rejected; }
                payload.Mode = TacticCostChangeModePrevFiltered; payload.Ta = 150;
                row.Payload = payload;
                return AtomRowDecodeOutcome.Accepted;
            }

            internal override string RuntimeProjectionWhy(AtomRowProjectionContext pc)
            {
                if (pc == null || pc.Card == null || pc.Truth == null) return "runtime abilityHeal 核对上下文为空";
                return AtomBuiltinRuntimeRowHealColumnWhy(pc.Card, pc.Truth, pc.AbilityIndex, pc.LogicIndex);
            }

            internal override int ExecuteRow(AtomRowExecuteContext ec)
            {
                var p = ec.Step != null ? ec.Step.Payload as TacticCostChangeBuffPayload : null;
                var ctx = ec.Ctx;
                if (p == null || ctx == null || ec.Card == null || ec.Owner < 0 || ec.Owner > 1) return 0;
                string by = ec.By;
                _tcc2PrevRows++;
                var prev = _tacticCostChange2PrevRuntime;
                if (prev == null) { ctx.Log(by + "：ca30 ta150 previousAbilityFiltered ⇒ 无上一跳上下文（整行零状态零命中）"); return 0; }
                var set = ec.Card.AbilityTargetCriteriaAt(ec.Step.AbilityIndex, ec.Step.LogicIndex);
                if (set == null) { ctx.Log(by + "：ca30 ta150 previousAbilityFiltered ⇒ 运行期 abilityTargetCriteria(" + ec.Step.AbilityIndex + "," + ec.Step.LogicIndex + ") 缺列 ⇒ 整行零状态零命中（⛔ 不半执行）"); return 0; }
                if (set.TargetsAffected != 150 || set.FriendlyUnits != 1 || set.EnemyUnits != 0 || set.MaxTargets != 0)
                { ctx.Log(by + "：ca30 ta150 previousAbilityFiltered ⇒ 运行期 criteria 非本封闭形（ta=" + set.TargetsAffected + " F/E=" + set.FriendlyUnits + "/" + set.EnemyUnits + " max=" + set.MaxTargets + "）⇒ 整行零状态零命中"); return 0; }
                var ps = ctx.Players[ec.Owner];
                var carrier = ps != null ? ps.Warlord : null;
                // ① 全量预筛（任一候选判不了 ⇒ 整行零状态，⛔ 不半执行）
                var matched = new List<TacticCostChangePrevEntry>();
                string gapWhy = null;
                for (int k = 0; k < prev.Count; k++)
                {
                    var e = prev[k];
                    if (e == null || e.Inst == null || e.Inst.Card == null) continue;
                    _tcc2PrevSeen++;
                    if (e.Side != ec.Owner) continue;   // friendlyUnits=1：上一跳里属于敌方的牌被 CheckIfMeetsCriteria 的阵营闸淘汰
                    string gap;
                    bool? pass = CountEval.CardPoolCandidatePasses(ec.Owner, e.Side, set, e.Inst.Card, carrier, e.Inst, out gap);
                    if (pass == null) { gapWhy = "「" + (e.Inst.Card.Name ?? e.Inst.Card.Id ?? "?") + "」判不了（" + gap + "）"; break; }
                    if (pass == true) matched.Add(e);
                }
                if (gapWhy != null)
                {
                    ctx.Log(by + "：ca30 ta150 previousAbilityFiltered 上一跳候选 " + gapWhy + " ⇒ 本行零状态零命中（⛔ 不半执行）");
                    return 0;
                }
                // ② 逐张钉费（唯一原语 CostChangePinCard → 既有 ctx.CostMods 按份记录，Tag=既有 StructuredCostBuffTag）
                int hits = 0;
                for (int k = 0; k < matched.Count; k++)
                {
                    var e = matched[k];
                    var inst = e.Inst;
                    if (CostChangePinCard(ctx, e.Side, inst, p.Delta, p.UntilEndOfTurn != 0, by, ec.Card))
                    {
                        hits++; _tcc2PrevPinned++;
                        ctx.Log(by + "：「" + (inst.Card != null ? inst.Card.Name : "?") + "」#" + inst.Id + " ca30 changeCost（ta150 previousAbilityFiltered · 上一跳抽牌目标再筛命中 · 唯一落点 ctx.CostMods 按份钉该实例）⇒ 费用 " + p.Delta + (p.UntilEndOfTurn != 0 ? "（untilEndOfTurn）" : "（永久）") + " · 现价 " + CostOf(ctx, e.Side, inst) + " / 印价 " + (inst.Card != null ? inst.Card.Cost : -1));
                    }
                }
                ctx.Log(by + "：ca30 changeCost buffEffect bt2 costChange=" + p.Delta + "（ta150 previousAbilityFiltered · 上一跳抽牌预测表 " + prev.Count + " 张 → 过筛命中 " + matched.Count + " 张 · 休眠残键只入闸/诊断⛔不施加[playersAffected=" + p.DormantPa + " heal=" + p.DormantHeal + " damage=" + p.DormantDamage + " handBuff=" + p.DormantHandBuff + " manaBuff=" + p.DormantManaBuff + "]）⇒ 钉费 " + hits + "；计数[" + TacticCostChangeCountersText() + "]");
                return hits;
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  B · TacticCostChange.HandBuffCost（ca50 buffHand · 限次 1/1 + untilEndOfTurn=1 固定减费 → 既有原语 RunHandBuffRowOfEnchantment）
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        internal sealed class TacticCostChangeHandBuffHandler : AtomRowHandler
        {
            internal static readonly TacticCostChangeHandBuffHandler Instance = new TacticCostChangeHandBuffHandler();
            TacticCostChangeHandBuffHandler() { }
            internal override string Kind { get { return TacticCostChangeKindHandBuffCost; } }
            internal override TargetPayloadRole TargetRole { get { return TargetPayloadRole.Other; } }

            internal override AtomRowDecodeOutcome TryDecodeRow(AtomRowDecodeContext dc, AtomRowComposerRowPlan row, out string why)
            {
                why = null;
                var lg = row != null ? row.Logic : null;
                if (lg == null) return AtomRowDecodeOutcome.NotMine;
                if (lg.chosenAbility != 50) return AtomRowDecodeOutcome.NotMine;
                // ① 前导活性修饰（ca50 支不用本地倍率计数；chance/checkCaster/multiplier/fm 保守严格）
                if (lg.chanceOfHappening != 0) { why = "ca50 timedHandBuff chanceOfHappening=" + lg.chanceOfHappening + "≠0（概率不归本形）"; return AtomRowDecodeOutcome.Rejected; }
                if (lg.checkIfCasterInPlay != 0) { why = "ca50 timedHandBuff checkIfCasterInPlay=" + lg.checkIfCasterInPlay + "≠0"; return AtomRowDecodeOutcome.Rejected; }
                if (lg.furtherMultiplier != 0) { why = "ca50 timedHandBuff furtherMultiplier=" + lg.furtherMultiplier + "≠0"; return AtomRowDecodeOutcome.Rejected; }
                if (!AtomRowComposerCriteriaStrictNeutral(lg.multiplier)) { why = "ca50 timedHandBuff multiplier 非缺席/any"; return AtomRowDecodeOutcome.Rejected; }
                // ② 逻辑级休眠残键（ca50 支只读 logic.handBuff；这些原版该支不读/不施加）
                if (lg.playersAffected != 0 && lg.playersAffected != 10 && lg.playersAffected != 20) { why = "ca50 timedHandBuff 逻辑级 playersAffected=" + lg.playersAffected + "∉{0,10,20}"; return AtomRowDecodeOutcome.Rejected; }
                int dTa = lg.targetCriteria != null ? lg.targetCriteria.targetsAffected : 0;
                if (dTa != 0) { why = "ca50 timedHandBuff 逻辑级 targetCriteria.targetsAffected=" + dTa + "≠0（原版前导 GetTargets 对非 any 档会选目标/吃裁剪随机；本形只收 ta==any 残键）"; return AtomRowDecodeOutcome.Rejected; }
                if (lg.targetCriteria != null && lg.targetCriteria.maxTargets < 0) { why = "ca50 timedHandBuff 逻辑级 targetCriteria.maxTargets<0"; return AtomRowDecodeOutcome.Rejected; }
                if (!PilotTruthDamageNeutral(lg.damage)) { why = "ca50 timedHandBuff 同行休眠 damage 非中性（不在封闭残形）"; return AtomRowDecodeOutcome.Rejected; }
                if (!PilotTruthHealNeutral(lg.heal)) { why = "ca50 timedHandBuff 同行休眠 heal 非中性（不在封闭残形）"; return AtomRowDecodeOutcome.Rejected; }
                if (!PilotTruthManaNeutral(lg.manaBuff)) { why = "ca50 timedHandBuff 同行休眠 manaBuff 非中性（不在封闭残形）"; return AtomRowDecodeOutcome.Rejected; }
                if (!PilotTruthSummonNeutral(lg.summon)) { why = "ca50 timedHandBuff 同行休眠 summon 非中性（不在封闭残形）"; return AtomRowDecodeOutcome.Rejected; }
                int dBuffType = 0, dBuffDelta = 0, dBuffEot = 0;
                if (lg.buff != null && !PilotTruthBuffNeutral(lg.buff))
                {
                    // 同行 logic.buff 是 ca50 不读的残键（ca50 支只取 +0x60 handBuff）；只收既有 bt2 固定 changeCost 封闭可解码残形，⛔ 不施加
                    var dummy = new TacticCostChangeBuffPayload();
                    string bw = TacticCostChangeDecodeBuff(lg, lg.buff, dummy);
                    if (bw != null) { why = "ca50 timedHandBuff 同行休眠 logic.buff 不在封闭残形：" + bw; return AtomRowDecodeOutcome.Rejected; }
                    dBuffType = lg.buff.buffType; dBuffDelta = dummy.Delta; dBuffEot = dummy.UntilEndOfTurn;
                }
                // ③ 活性载荷 handBuff（HandEffect）：timed + limited 1/1 + 固定减费
                var h = lg.handBuff;
                if (h == null) { why = "ca50 timedHandBuff handBuff 缺席"; return AtomRowDecodeOutcome.Rejected; }
                if (h.playersAffected != 0 && h.playersAffected != 10 && h.playersAffected != 20) { why = "ca50 timedHandBuff handBuff.playersAffected=" + h.playersAffected + "∉{0,10,20}"; return AtomRowDecodeOutcome.Rejected; }
                if (h.limitedUses != 1 || h.numberOfUses != 1) { why = "ca50 timedHandBuff 只收限次 1/1（实际 limitedUses=" + h.limitedUses + " numberOfUses=" + h.numberOfUses + "）；不限次/永久/其它次数归既有 TacticUtility/v18 或旧路"; return AtomRowDecodeOutcome.Rejected; }
                var ce = h.cardEffect;
                if (ce == null) { why = "ca50 timedHandBuff handBuff.cardEffect 缺席"; return AtomRowDecodeOutcome.Rejected; }
                if (ce.buffType != 2) { why = "ca50 timedHandBuff cardEffect.buffType=" + ce.buffType + "≠2(changeCost)"; return AtomRowDecodeOutcome.Rejected; }
                if (ce.costChange >= 0) { why = "ca50 timedHandBuff cardEffect.costChange=" + ce.costChange + "≥0（本形只收减费 costChange<0）"; return AtomRowDecodeOutcome.Rejected; }
                if (ce.costValueOptions != 0 || ce.randomValueChange != 0) { why = "ca50 timedHandBuff cardEffect 动态取值/随机值≠0"; return AtomRowDecodeOutcome.Rejected; }
                if (ce.untilEndOfTurn != 1) { why = "ca50 timedHandBuff cardEffect.untilEndOfTurn=" + ce.untilEndOfTurn + "≠1（本形只收本回合末到期的限次减费）"; return AtomRowDecodeOutcome.Rejected; }
                if (ce.untilPlayerTurnStart != 0 || ce.untilEnemyTurnStart != 0 || ce.untilFollowingPlayerTurnStart != 0 || ce.untilNextAttack != 0) { why = "ca50 timedHandBuff cardEffect 夹带其它 until* 旗标"; return AtomRowDecodeOutcome.Rejected; }
                if (ce.trait != 0 || ce.traitValue != 0 || ce.newRace != 0 || ce.markOfChaosType != 0 || ce.daemonHostType != 0 || ce.mutationType != 0) { why = "ca50 timedHandBuff cardEffect 夹带非 changeCost 载荷格（trait/newRace/mark/daemon/mutation）"; return AtomRowDecodeOutcome.Rejected; }
                if (ce.meleeAttackChange != 0 || ce.meleeAttackValueOptions != 0 || ce.rangeAttackChange != 0 || ce.rangeAttackValueOptions != 0 || ce.armourChange != 0 || ce.armourValueOptions != 0 || ce.healthChange != 0 || ce.healthValueOptions != 0) { why = "ca50 timedHandBuff cardEffect 夹带属性增量"; return AtomRowDecodeOutcome.Rejected; }
                if (ce.permanentBuff != 0 || ce.doNotStack != 0 || ce.extrinsic != 0 || ce.extrinsicVariable != 0 || ce.triggerEnchantAnim != 0) { why = "ca50 timedHandBuff cardEffect 夹带 permanent/doNotStack/extrinsic/表现旗标"; return AtomRowDecodeOutcome.Rejected; }
                if (!string.IsNullOrEmpty(ce.effectName) || !string.IsNullOrEmpty(ce.effectText) || (ce.enchantment != null && (ce.enchantment.m_FileID != 0 || ce.enchantment.m_PathID != 0))) { why = "ca50 timedHandBuff cardEffect 夹带文本/附魔引用"; return AtomRowDecodeOutcome.Rejected; }
                var c = h.targetCriteria;
                if (c == null) { why = "ca50 timedHandBuff handBuff.targetCriteria 缺席"; return AtomRowDecodeOutcome.Rejected; }
                if (c.targetsAffected != 50) { why = "ca50 timedHandBuff handBuff.targetCriteria.targetsAffected=" + c.targetsAffected + "≠50(inHandFiltered)"; return AtomRowDecodeOutcome.Rejected; }
                if (c.friendlyUnits != 1 || c.enemyUnits != 0) { why = "ca50 timedHandBuff handBuff.targetCriteria 只收 friendlyUnits=1 enemyUnits=0（实际 " + c.friendlyUnits + "/" + c.enemyUnits + "）"; return AtomRowDecodeOutcome.Rejected; }
                if (c.includeHero != 0 || c.includeMinions != 1 || c.includeSpells != 0 || c.includeWhispers != 0 || c.includeWeapons != 0 || c.includeRemnants != 0 || c.includeHeroParts != 0 || c.includeSelf != 0) { why = "ca50 timedHandBuff handBuff.targetCriteria 只收 includeMinions=1（includeSpells=0）其余卡种/自身旗标 0"; return AtomRowDecodeOutcome.Rejected; }
                if (c.excludeNotSelf != 0 || c.excludeSimilarCards != 0 || c.excludeTargetted != 0 || c.excludeFriendlyHero != 0 || c.excludeEnemyHero != 0 || c.excludeRace != 0 || c.excludeTrait != 0 || c.excludeCondition != 0) { why = "ca50 timedHandBuff handBuff.targetCriteria 夹带排除旗标"; return AtomRowDecodeOutcome.Rejected; }
                if (c.chosenArmy != 0 || c.armyFilter != 0 || c.traitsFilter != 0 || c.conditionsFilter != 0) { why = "ca50 timedHandBuff handBuff.targetCriteria 夹带阵营/特性/条件筛选（只收 keywordFilter 封闭档）"; return AtomRowDecodeOutcome.Rejected; }
                if (c.keywordFilter != 0 && c.keywordFilter != 5 && c.keywordFilter != 10) { why = "ca50 timedHandBuff handBuff.targetCriteria.keywordFilter=" + c.keywordFilter + "∉{0,5 Infantry,10 Vehicle}"; return AtomRowDecodeOutcome.Rejected; }
                if (c.maxTargets != 0 || c.targetSelectMethod != 0 || c.selectFromChooseResolution != 0) { why = "ca50 timedHandBuff handBuff.targetCriteria 夹带裁剪/选择集格"; return AtomRowDecodeOutcome.Rejected; }
                if (c.attackFilter != 0 || c.attackFilterOption != 0 || c.currentHealthFilter != 0 || c.currentHealthFilterOption != 0 || c.manaCostFilter != 0 || c.manaCostFilterOption != 0 || c.rarityFilter != 0 || c.rarityFilterOption != 0) { why = "ca50 timedHandBuff handBuff.targetCriteria 夹带数值/稀有度筛选"; return AtomRowDecodeOutcome.Rejected; }
                if (c.spellType != 0 || c.playerTurn != 0 || c.countOptions != 0 || c.triggerIf != 0 || c.referenceValue != 0) { why = "ca50 timedHandBuff handBuff.targetCriteria 夹带 spellType/棋盘标量"; return AtomRowDecodeOutcome.Rejected; }
                if ((c.filterSpecificCards != null && c.filterSpecificCards.Length > 0) || (c.excludeEnchantments != null && c.excludeEnchantments.Length > 0)) { why = "ca50 timedHandBuff handBuff.targetCriteria 夹带白名单/排除附魔表"; return AtomRowDecodeOutcome.Rejected; }
                if (c.countCriteria != null && !TruthCriteriaAbsent(c.countCriteria.ToCriteriaDto())) { why = "ca50 timedHandBuff handBuff.targetCriteria 夹带 countCriteria"; return AtomRowDecodeOutcome.Rejected; }
                row.Payload = new TacticCostChangeHandBuffPayload
                {
                    CostChange = ce.costChange, HandPlayersAffected = h.playersAffected, LimitedUses = h.limitedUses, NumberOfUses = h.numberOfUses, UntilEndOfTurn = ce.untilEndOfTurn,
                    HandTa = c.targetsAffected, HandFriendlyUnits = c.friendlyUnits, HandEnemyUnits = c.enemyUnits, HandIncludeMinions = c.includeMinions, HandIncludeSpells = c.includeSpells, HandKeywordFilter = c.keywordFilter, HandMaxTargets = c.maxTargets,
                    DormantLogicPa = lg.playersAffected, DormantLogicCriteriaTa = dTa, DormantTargetMaxTargets = lg.targetCriteria != null ? lg.targetCriteria.maxTargets : 0,
                    DormantBuffType = dBuffType, DormantBuffDelta = dBuffDelta, DormantBuffEot = dBuffEot,
                };
                return AtomRowDecodeOutcome.Accepted;
            }

            internal override string RuntimeProjectionWhy(AtomRowProjectionContext pc)
            {
                if (pc == null || pc.Card == null || pc.Truth == null) return "runtime abilityHeal 核对上下文为空";
                return AtomBuiltinRuntimeRowHealColumnWhy(pc.Card, pc.Truth, pc.AbilityIndex, pc.LogicIndex);
            }

            internal override int ExecuteRow(AtomRowExecuteContext ec)
            {
                var p = ec.Step != null ? ec.Step.Payload as TacticCostChangeHandBuffPayload : null;
                var ctx = ec.Ctx;
                if (p == null || ctx == null || ec.Card == null) return 0;
                string by = ec.By;
                _tcc2HandBuffRows++;
                // 唯一已验 ca50 原语（B115_W20；会话515 R1/R1b 修后）：按运行期 abilityBuffs(ab,lg) 的 IsHandBuff 行挂记录/贴当前手牌/限次核销/到期撤 CostMod；
                // 运行期投影已由本帧逐格核对 truth ↔ runtime，故此处 spec 只给行定位（与 TacticUtility.HandBuffCostHandler.ExecuteRow 同一调用形）。
                var spec = new CardDef.TriggerAbilityIndexSpec
                {
                    Ab = ec.Step.AbilityIndex, Lg = ec.Step.LogicIndex, Trigger = 0, TriggerValue = 0, Ca = 50,
                    Ta = 0, Pa = 0, Fm = 0, Mult = 0,
                };
                int applied = RunHandBuffRowOfEnchantment(ctx, ec.Owner, null, ec.Card, spec, by);
                _tcc2HandBuffApplied += applied;
                ctx.Log(by + "：ca50 buffHand（TacticCostChange.HandBuffCost · cardEffect buffType=2 changeCost=" + p.CostChange + " · untilEndOfTurn=" + p.UntilEndOfTurn + " · limitedUses/numberOfUses=" + p.LimitedUses + "/" + p.NumberOfUses + " · playersAffected=" + p.HandPlayersAffected
                    + " · targetCriteria ta" + p.HandTa + " friendly minions keywordFilter=" + p.HandKeywordFilter + " · 逻辑级休眠残键只入闸/⛔不施加[pa=" + p.DormantLogicPa + " logicTa=" + p.DormantLogicCriteriaTa + " dormantBuff bt" + p.DormantBuffType + "/cost" + p.DormantBuffDelta + "/eot" + p.DormantBuffEot + "]）⇒ 唯一原语 RunHandBuffRowOfEnchantment 落到手牌 " + applied + " 张；施放方 seat=" + ec.Owner + "；计数[" + TacticCostChangeCountersText() + "]");
                return applied;
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  C · 私有整卡解码（内核 AtomComposerDecodeRowList 的镜像 + 本帧私有适配器/私有优先路由/封闭休眠放宽）
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        static bool TacticCostChangeIsCa30Bt2(AtomRowComposerRowPlan row)
        {
            var lg = row != null ? row.Logic : null;
            return lg != null && lg.chosenAbility == 30 && lg.buff != null && !PilotTruthBuffNeutral(lg.buff) && lg.buff.buffType == 2;
        }

        /// <summary>本帧私有整卡行解码。与内核 AtomComposerDecodeRowList 同一三态口径；差别仅在：① 私有适配器先问（ca50 非严格中性逻辑 criteria 的 timed handbuff / ca30 ta150 上一跳筛选）；
        /// ② ca30 bt2 行先问 TacticCostChangeBuffHandler（不被内置 AddStats/Trait 的 bt1/bt3 前导误挡）；③ 全局都拒的 ca0 ta65/top 行由私有封闭放宽再试（仅休眠 buff bt2 固定 changeCost）。</summary>
        internal static bool TacticCostChangeDecodeRowListFull(CardDef card, CardAbilitiesTruth.CardDto tc, int abilityIndex, string payloadCardId, string displayName, out List<AtomRowComposerRowPlan> steps, out string why)
        {
            steps = new List<AtomRowComposerRowPlan>(); why = null;
            var ab = tc != null && tc.abilities != null && abilityIndex >= 0 && abilityIndex < tc.abilities.Length ? tc.abilities[abilityIndex] : null;
            if (ab == null || ab.logic == null) { why = "ability[" + abilityIndex + "] 结构异常"; return false; }
            var lgs = ab.logic;
            for (int li = 0; li < lgs.Length; li++)
            {
                var lg = lgs[li];
                if (lg == null) { why = "logic[" + li + "] 为 null"; return false; }
                var row = new AtomRowComposerRowPlan { AbilityIndex = abilityIndex, LogicIndex = li, Ca = lg.chosenAbility, Logic = lg, Modifiers = AtomRowModifiers.FromLogic(lg) };
                // ① 目标规格：本帧私有适配器最先；其次按内核注册序
                AtomRowTargetSpec spec = null; AtomRowTargetAdapter specAdapter = null;
                if (TacticCostChangeTimedHandBuffAdapter.Instance.TryClassify(tc, abilityIndex, li, lg, out spec, out string aw1) && spec != null) specAdapter = TacticCostChangeTimedHandBuffAdapter.Instance;
                else if (TacticCostChangePrevFilteredAdapter.Instance.TryClassify(tc, abilityIndex, li, lg, out spec, out string aw2) && spec != null) specAdapter = TacticCostChangePrevFilteredAdapter.Instance;
                else
                {
                    spec = null;
                    for (int a = 0; a < _atomRowTargetAdapterOrder.Count; a++)
                    {
                        var ad = _atomRowTargetAdapterOrder[a];
                        AtomRowTargetSpec s; string aw;
                        if (!ad.TryClassify(tc, abilityIndex, li, lg, out s, out aw)) continue;
                        if (s == null) { why = "logic[" + li + "] 目标适配器 " + ad.Shape + " 认领但未给出规格"; return false; }
                        spec = s; specAdapter = ad; break;
                    }
                }
                if (spec == null) { why = "logic[" + li + "] targetCriteria 非已注册目标形状（ta=" + (lg.targetCriteria != null ? lg.targetCriteria.targetsAffected : -1) + "；已注册适配器=" + AtomComposerRegisteredShapeList() + "）"; return false; }
                row.Target = spec; row.TargetAdapter = specAdapter;
                // ② 原子调用：本帧私有行优先；其余与内核同一三态分派
                var dc = new AtomRowDecodeContext
                {
                    Card = card, Truth = tc, Ability = ab, AbilityIndex = abilityIndex, LogicIndex = li,
                    CardId = payloadCardId ?? "?", DisplayName = string.IsNullOrEmpty(displayName) ? (payloadCardId ?? "?") : displayName, Target = spec,
                };
                AtomRowHandler chosenHandler = null; string rejectWhy = null;
                if (ReferenceEquals(specAdapter, TacticCostChangeTimedHandBuffAdapter.Instance))
                {
                    string hw;
                    AtomRowDecodeOutcome oc = TacticCostChangeHandBuffHandler.Instance.TryDecodeRow(dc, row, out hw);
                    if (oc == AtomRowDecodeOutcome.Accepted) chosenHandler = TacticCostChangeHandBuffHandler.Instance;
                    else rejectWhy = hw ?? "ca50 timed handbuff 私有 handler 未接受";
                }
                else if (ReferenceEquals(specAdapter, TacticCostChangePrevFilteredAdapter.Instance))
                {
                    string hw;
                    AtomRowDecodeOutcome oc = TacticCostChangePrevFilteredHandler.Instance.TryDecodeRow(dc, row, out hw);
                    if (oc == AtomRowDecodeOutcome.Accepted) chosenHandler = TacticCostChangePrevFilteredHandler.Instance;
                    else rejectWhy = hw ?? "ca30 ta150 私有 handler 未接受";
                }
                else if (TacticCostChangeIsCa30Bt2(row))
                {
                    // C1：ca30 bt2 先问本族既有 handler（它自带 bt2 封闭闸；NotMine 不会发生在此形状）
                    string hw;
                    AtomRowDecodeOutcome oc = TacticCostChangeBuffHandler.Instance.TryDecodeRow(dc, row, out hw);
                    if (oc == AtomRowDecodeOutcome.Accepted) chosenHandler = TacticCostChangeBuffHandler.Instance;
                    else if (oc == AtomRowDecodeOutcome.Rejected) rejectWhy = hw ?? "ca30 changeCost 封闭闸拒认";
                }
                if (chosenHandler == null && rejectWhy == null)
                {
                    for (int h = 0; h < _atomRowHandlerOrder.Count; h++)
                    {
                        var handler = _atomRowHandlerOrder[h];
                        string hw;
                        AtomRowDecodeOutcome oc = handler.TryDecodeRow(dc, row, out hw);
                        if (oc == AtomRowDecodeOutcome.NotMine) continue;
                        if (oc == AtomRowDecodeOutcome.Rejected) { rejectWhy = hw ?? ("被原子 handler " + handler.Kind + " 拒认"); break; }
                        chosenHandler = handler; break;
                    }
                    // C2：全局拒认后，对本帧整卡内的 ca0 ta65/top 行试私有封闭放宽（只放宽同行休眠 buff bt2 残键）
                    if (chosenHandler == null && lg.chosenAbility == 0 && ReferenceEquals(specAdapter, LineACa0DrawExpandedAdapter.Instance))
                    {
                        string rw;
                        if (TacticCostChangeRelaxedDrawExpandedTryDecode(dc, row, out rw))
                        {
                            chosenHandler = LineADrawExpandedHandler.Instance;
                            rejectWhy = null;
                        }
                        else if (rw != null) rejectWhy = (rejectWhy ?? "") + "；私有放宽亦拒：" + rw;
                    }
                }
                if (chosenHandler == null)
                {
                    why = rejectWhy != null ? ("logic[" + li + "] " + rejectWhy) : ("logic[" + li + "] chosenAbility=" + lg.chosenAbility + " 不在已注册原子 {" + AtomComposerRegisteredKindList() + "}");
                    return false;
                }
                if (row.Payload == null) { why = "logic[" + li + "] 原子 handler " + chosenHandler.Kind + " 接受但未产出载荷"; return false; }
                row.Handler = chosenHandler; row.Kind = chosenHandler.Kind;
                steps.Add(row);
            }
            // ③ 整卡收口：PrevFilteredCost 行之前必须已绑定一个 LineA.DrawExpanded top 抽牌步骤作为上一跳生产者
            for (int i = 0; i < steps.Count; i++)
            {
                var st = steps[i];
                if (!string.Equals(st.Kind, TacticCostChangeKindPrevFilteredCost, StringComparison.Ordinal)) continue;
                bool prod = false;
                for (int j = 0; j < i; j++)
                {
                    var pj = steps[j];
                    if (!string.Equals(pj.Kind, LineADrawExpandedKind, StringComparison.Ordinal)) continue;
                    var dp = pj.Payload as LineADrawExpandedPayload;
                    if (dp != null && string.Equals(dp.Mode, LineADrawExpandedModeTop, StringComparison.Ordinal)) { prod = true; break; }
                }
                if (!prod) { why = "logic[" + i + "] ca30 ta150 previousAbilityFiltered 之前没有已绑定的 LineA.DrawExpanded 牌库顶抽步骤（上一跳无生产者）"; return false; }
            }
            return steps.Count == lgs.Length;
        }

        /// <summary>C2 放宽专用的 ta65 定向抽 criteria 封闭闸（逐条镜像 LineADrawExpandedHandler.LineADrawExpandedTutorCriteriaWhy；后者是嵌套类私有成员，本文件不改正本可见性）。</summary>
        static string TacticCostChangeRelaxedTutorCriteriaWhy(CardAbilitiesTruth.CriteriaDto c)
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

        /// <summary>C2：ca0 ta65/top 私有封闭放宽。除同行休眠 buff 外全部走既有 LineA.DrawExpanded 同一前导闸/同一目标封闭闸；休眠 buff 只认 TacticCostChangeDecodeBuff 可解的 bt2 固定 changeCost（只入闸，⛔ 不施加）。</summary>
        static bool TacticCostChangeRelaxedDrawExpandedTryDecode(AtomRowDecodeContext dc, AtomRowComposerRowPlan row, out string why)
        {
            why = null;
            var lg = row.Logic; var t = dc != null ? dc.Target : null;
            if (lg.chosenAbility != 0 || t == null || t.Subject != AtomRowTargetSubject.Player || !string.Equals(t.Shape, LineADrawExpandedShape, StringComparison.Ordinal)) { why = "非 LineA.DrawExpanded 行"; return false; }
            var c = t.Criteria;
            int ta = c != null ? c.targetsAffected : 0;
            if (ta != t.Ta) { why = "spec.Ta≠criteria.targetsAffected"; return false; }
            if (ta != 0 && ta != 65) { why = "targetsAffected∉{0,65}"; return false; }
            // 旧 LineA.Draw 封闭形不归这里（须全中性且 fm0；本放宽只服务同行 buff 非中性的行）
            if (lg.playersAffected != 0 && lg.playersAffected != 10 && lg.playersAffected != 20) { why = "playersAffected∉{0,10,20}"; return false; }
            if (!AtomRowComposerCriteriaStrictNeutral(lg.multiplier)) { why = "multiplier 非严格中性"; return false; }
            if (lg.furtherMultiplier < 0) { why = "furtherMultiplier<0"; return false; }
            if (lg.chanceOfHappening != 0 && lg.chanceOfHappening != 100) { why = "chanceOfHappening∉{0,100}"; return false; }
            if (lg.checkIfCasterInPlay != 0) { why = "checkIfCasterInPlay≠0"; return false; }
            // 兄弟载荷：damage/heal/handBuff/manaBuff/summon 必须中性；buff 允许非中性但须为封闭 bt2 残形
            if (!PilotTruthDamageNeutral(lg.damage)) { why = "同行 damage 非中性（放宽只及 buff bt2 残键）"; return false; }
            if (!PilotTruthHealNeutral(lg.heal)) { why = "同行 heal 非中性（放宽只及 buff bt2 残键）"; return false; }
            if (!AtomRowComposerHandBuffNeutral(lg.handBuff)) { why = "同行 handBuff 非中性（放宽只及 buff bt2 残键）"; return false; }
            if (!PilotTruthManaNeutral(lg.manaBuff)) { why = "同行 manaBuff 非中性（放宽只及 buff bt2 残键）"; return false; }
            if (!PilotTruthSummonNeutral(lg.summon)) { why = "同行 summon 非中性（放宽只及 buff bt2 残键）"; return false; }
            if (lg.buff == null || PilotTruthBuffNeutral(lg.buff)) { why = "无休眠 buff 残键（本放宽只服务 LineA.DrawExpanded 因同行 buff 非中性拒认的行）"; return false; }
            if (lg.buff.buffType != 2) { why = "同行休眠 buff buffType=" + lg.buff.buffType + "≠2（放宽只及 bt2 固定 changeCost）"; return false; }
            var dummy = new TacticCostChangeBuffPayload();
            string bw = TacticCostChangeDecodeBuff(lg, lg.buff, dummy);
            if (bw != null) { why = "同行休眠 buff 不在 bt2 封闭残形：" + bw; return false; }
            if (ta == 65)
            {
                if (lg.playersAffected != 0 && lg.playersAffected != 10) { why = "定向抽只收 pa∈{0,10}"; return false; }
                string cw = TacticCostChangeRelaxedTutorCriteriaWhy(c);
                if (cw != null) { why = "定向抽 " + cw; return false; }
                row.Payload = new LineADrawExpandedPayload
                {
                    Mode = LineADrawExpandedModeTutor, DrawCount = 0, PlayersAffected = lg.playersAffected, FurtherMultiplier = lg.furtherMultiplier,
                    MaxTargets = c.maxTargets, IncludeMinions = c.includeMinions, IncludeSpells = c.includeSpells, KeywordFilter = c.keywordFilter,
                    DormantDamage = 0, DormantHeal = 0,
                };
                return true;
            }
            row.Payload = new LineADrawExpandedPayload
            {
                Mode = LineADrawExpandedModeTop, DrawCount = lg.furtherMultiplier > 0 ? lg.furtherMultiplier : 1, PlayersAffected = lg.playersAffected, FurtherMultiplier = lg.furtherMultiplier,
                DormantDamage = 0, DormantHeal = 0,
            };
            return true;
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  运行期 criteria 投影核对（本帧口径）：与 AtomCodex145RuntimeCriteriaWhy 逐格同口径，唯一差别 = filterSpecificCards
        //    · 共享 helper 对任何非空 FilterSpecificCardIds 一律拒；但既有 LineA/tactic 帧从不放行带白名单的 criteria。本族 ta50 封闭形允许
        //      filterSpecificCards（如 b3dce3 lg1「Lower the cost of Tyrnak and Fenrir by 1」），运行期 CardDef 也如实投影了同一张表 ⇒
        //      本帧改为「逐项精确镜像才放行」，excludeEnchantments 两边都必须为空；其余 36 格逐字照旧。
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        internal static string TacticCostChangeRuntimeCriteriaWhyExact(CardDef.CountSetSpec s, CardAbilitiesTruth.CriteriaDto c, int ab, int lg)
        {
            string p = "runtime abilityTargetCriteria(" + ab + "," + lg + ") ";
            if (s == null) return p + "缺失/未知";
            // filterSpecificCards：truth 表与运行期投影逐项精确相等（null 与空表等价）
            var rtIds = s.FilterSpecificCardIds;
            var trIds = c != null ? c.filterSpecificCards : null;
            int rn = rtIds != null ? rtIds.Length : 0, tn = trIds != null ? trIds.Length : 0;
            if (rn != tn) return p + "FilterSpecificCardIds 个数=" + rn + "≠truth filterSpecificCards " + tn;
            for (int k = 0; k < tn; k++) if (!string.Equals(rtIds[k] ?? "", trIds[k] ?? "", StringComparison.Ordinal)) return p + "FilterSpecificCardIds[" + k + "]=" + (rtIds[k] ?? "null") + "≠truth " + (trIds[k] ?? "null");
            var rtEx = s.ExcludeEnchantmentIds; var trEx = c != null ? c.excludeEnchantments : null;
            if ((rtEx != null && rtEx.Length != 0) || (trEx != null && trEx.Length != 0)) return p + "夹带 excludeEnchantments（运行期 " + (rtEx != null ? rtEx.Length : 0) + " / truth " + (trEx != null ? trEx.Length : 0) + "）";
            int eT = c != null ? c.targetsAffected : 0, eF = c != null ? c.friendlyUnits : 0, eE = c != null ? c.enemyUnits : 0;
            int eIH = c != null ? c.includeHero : 0, eIM = c != null ? c.includeMinions : 0, eIS = c != null ? c.includeSpells : 0, eIW = c != null ? c.includeWhispers : 0;
            int eIWp = c != null ? c.includeWeapons : 0, eIR = c != null ? c.includeRemnants : 0, eIHP = c != null ? c.includeHeroParts : 0, eISelf = c != null ? c.includeSelf : 0;
            int eENS = c != null ? c.excludeNotSelf : 0, eESC = c != null ? c.excludeSimilarCards : 0, eETg = c != null ? c.excludeTargetted : 0, eEFH = c != null ? c.excludeFriendlyHero : 0, eEEH = c != null ? c.excludeEnemyHero : 0;
            int eCA = c != null ? c.chosenArmy : 0, eAF = c != null ? c.armyFilter : 0, eKF = c != null ? c.keywordFilter : 0, eER = c != null ? c.excludeRace : 0, eTF = c != null ? c.traitsFilter : 0;
            int eCF = c != null ? c.conditionsFilter : 0, eET = c != null ? c.excludeTrait : 0, eEC = c != null ? c.excludeCondition : 0, eMT = c != null ? c.maxTargets : 0, eTSM = c != null ? c.targetSelectMethod : 0;
            int eAtkF = c != null ? c.attackFilter : 0, eAtkO = c != null ? c.attackFilterOption : 0, eHpF = c != null ? c.currentHealthFilter : 0, eHpO = c != null ? c.currentHealthFilterOption : 0;
            int eManaF = c != null ? c.manaCostFilter : 0, eManaO = c != null ? c.manaCostFilterOption : 0, eRarF = c != null ? c.rarityFilter : 0, eRarO = c != null ? c.rarityFilterOption : 0;
            int eSp = c != null ? c.spellType : 0, eSel = c != null ? c.selectFromChooseResolution : 0, ePT = c != null ? c.playerTurn : 0;
            if (ePT == 0) { if (s.PlayerTurn != -1 && s.PlayerTurn != 0) return p + "PlayerTurn=" + s.PlayerTurn + " 哨兵不符"; }
            else if (s.PlayerTurn != ePT) return p + "PlayerTurn=" + s.PlayerTurn + "≠truth " + ePT;
            if (s.TargetsAffected != eT) return p + "TargetsAffected=" + s.TargetsAffected + "≠" + eT;
            if (s.FriendlyUnits != eF || s.EnemyUnits != eE) return p + "friendly/enemy=" + s.FriendlyUnits + "/" + s.EnemyUnits + "≠" + eF + "/" + eE;
            if (s.IncludeHero != eIH || s.IncludeMinions != eIM || s.IncludeSpells != eIS || s.IncludeWhispers != eIW || s.IncludeWeapons != eIWp || s.IncludeRemnants != eIR || s.IncludeHeroParts != eIHP || s.IncludeSelf != eISelf)
                return p + "include* 与 truth 不一致";
            if (s.ExcludeNotSelf != eENS || s.ExcludeSimilarCards != eESC || s.ExcludeTargetted != eETg || s.ExcludeFriendlyHero != eEFH || s.ExcludeEnemyHero != eEEH) return p + "exclude* 与 truth 不一致";
            if (s.ChosenArmy != eCA || s.ArmyFilter != eAF || s.KeywordFilter != eKF || s.ExcludeRace != eER || s.TraitsFilter != eTF || s.ExcludeTrait != eET) return p + "army/keyword/traits 与 truth 不一致";
            // conditionsFilter/excludeCondition 不在 CountSetSpec 上：由本帧后面的 target 条件行审计（AtomRowComposerRuntimeTargetConditionsWhy）核
            if (s.MaxTargets != eMT || s.TargetSelectMethod != eTSM) return p + "maxTargets/targetSelectMethod 与 truth 不一致";
            if (s.AttackFilter != eAtkF || s.AttackFilterOption != eAtkO || s.CurrentHealthFilter != eHpF || s.CurrentHealthFilterOption != eHpO || s.ManaCostFilter != eManaF || s.ManaCostFilterOption != eManaO || s.RarityFilter != eRarF || s.RarityFilterOption != eRarO)
                return p + "数值筛选维度与 truth 不一致";
            if (s.SpellType != eSp || s.SelectFromChooseResolution != eSel) return p + "spellType/selectFromChooseResolution 与 truth 不一致";
            return null;
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  A 的运行期上一跳表维护（只由本帧 Dispatch 调用；不写 ctx.PreviousAbilityTargets/不改旧 EffectResolver 账）
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        internal static List<TacticCostChangePrevEntry> TacticCostChange2PrevScopeEnter()
        {
            var save = _tacticCostChange2PrevRuntime;
            _tacticCostChange2PrevRuntime = null;
            return save;
        }
        internal static void TacticCostChange2PrevScopeExit(List<TacticCostChangePrevEntry> save)
        {
            _tacticCostChange2PrevRuntime = save;
        }

        /// <summary>若本步是受支持的上一跳生产者（LineA.DrawExpanded · 牌库顶抽），按原版 AddDrawCard ta==any 支的 GetNextCardsInDeck(isPlayer,N) 口径在执行前快照抽牌序前 N 张。
        /// 返回 true ⇒ 执行后发布为上一跳表（即使空表也覆盖旧值，同原版 SetPreviousAbilityTargets 整表覆盖）。旧 LineA.Draw/定向抽/其它行返回 false（不改表）。</summary>
        internal static bool TacticCostChange2TryPredictPreviousTargets(BattleContext ctx, int owner, AtomRowComposerRowPlan st, out List<TacticCostChangePrevEntry> pred)
        {
            pred = null;
            if (ctx == null || st == null || ctx.Players == null) return false;
            if (!string.Equals(st.Kind, LineADrawExpandedKind, StringComparison.Ordinal) || !ReferenceEquals(st.Handler, LineADrawExpandedHandler.Instance)) return false;
            var dp = st.Payload as LineADrawExpandedPayload;
            if (dp == null || !string.Equals(dp.Mode, LineADrawExpandedModeTop, StringComparison.Ordinal)) return false;
            int other = 1 - owner;
            int[] sides;
            if (dp.PlayersAffected == 10) sides = new[] { owner };
            else if (dp.PlayersAffected == 20) sides = new[] { other };
            else sides = new[] { owner, other };   // pa0 Both：原版先施放方后另一方，各 N 张
            var list = new List<TacticCostChangePrevEntry>();
            int count = dp.DrawCount;
            for (int s = 0; s < sides.Length; s++)
            {
                int side = sides[s];
                var ps = ctx.Players[side];
                if (ps == null || ps.Deck == null) continue;
                // 牌库末尾 = 顶（既有口径：LineA.DrawExpanded tutor 顶→底遍历 / RuleCore.MoveDeckTopToHand 取 Deck[Count-1]）
                for (int n = 0; n < count && n < ps.Deck.Count; n++)
                {
                    var inst = ps.Deck[ps.Deck.Count - 1 - n];
                    if (inst == null) continue;
                    list.Add(new TacticCostChangePrevEntry { Inst = inst, Side = side });
                }
            }
            pred = list;
            return true;
        }
        /// <summary>执行期诊断计数：本步是否为 C2 私有封闭放宽绑定的 ca0 行（仅执行期调用，纯解码零计数）。</summary>
        internal static bool TacticCostChange2IsRelaxedDrawStep(AtomRowComposerPlan plan, AtomRowComposerRowPlan st)
        {
            if (plan == null || st == null || plan.Truth == null || plan.Truth.abilities == null) return false;
            if (!string.Equals(st.Kind, LineADrawExpandedKind, StringComparison.Ordinal) || !(st.Payload is LineADrawExpandedPayload)) return false;
            if (plan.Truth.abilities.Length <= st.AbilityIndex) return false;
            var ab = plan.Truth.abilities[st.AbilityIndex];
            if (ab == null || ab.logic == null || ab.logic.Length <= st.LogicIndex) return false;
            var lg = ab.logic[st.LogicIndex];
            return lg != null && lg.chosenAbility == 0 && lg.buff != null && !PilotTruthBuffNeutral(lg.buff);
        }
        internal static void TacticCostChange2PrevPublish(List<TacticCostChangePrevEntry> pred)
        {
            _tacticCostChange2PrevRuntime = pred ?? new List<TacticCostChangePrevEntry>();
        }
    }
}
