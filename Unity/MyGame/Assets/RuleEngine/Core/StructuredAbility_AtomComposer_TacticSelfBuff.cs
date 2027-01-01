// StructuredAbility_AtomComposer_TacticSelfBuff.cs — 会话512 · 线 buffself · 普通战术正文 trigger0 的 ca40 buffSelf 自增益帧（wave4 原子补全）
//
// ── 目标形状（全部取自 truth，⛔ 无卡号白名单）──────────────────────────────────────────────────────────────────────
//   普通战术（cardType=20）唯一 ability trigger0(ThisCardPlayed)，表头/ability 头/ability 级 criteria 全中性；logic 1..N 行**全部**为
//   chosenAbility==40(buffSelf buffSelf)，每行 buff 非中性且 buffType∈{1 addStats, 3 addTrait}；目标 criteria 走既有线 C 适配器
//   ta20_ca40_self（裸 ta20；载体=本次施放传入的 chosen 单位）。其余一律 NotMine（零计数零状态）。
//   本帧 Order=-10：只抢「整卡全是 ca40 自增益行」这一形状（既有内置 trigger0_tactic 要求 logic≥2 且没有常规 ca40 卡）；
//   其它任何卡（含内置 v23 认领面、线 C 付费单位帧）评估次序与行为逐字不变。
//
// ── 原版第一权威（d:/2/tools/decomp_full/，只读；本轮复核，不改锚点表）────────────────────────────────────────────
//   · AbilityLogic__PlayAbility.c:1310-1376（既有锚点 A180）：ca40(0x28) 只取 logic.buffEffect(+0x50) → GetNewInstanceOfThisEffect →
//     AdjustCardEffect(param_1,&eff,abilityData,local_178*abilityData+0x18) → doNotStack 时 AlreadyContainsEffect 去重检查 → BattleManager.AddEffect(thisCard,…)。
//     targetCard/thisCard = abilityData.thisCard(+0x10)，**不读 targetCriteria / damage / heal / summon / handBuff / manaBuff**。
//     ⇒ 同行其它载荷块（damage/heal/handBuff/manaBuff/summon）只入封闭残键闸，⛔ 不施加（K04 休眠残键口径，沿用线 C 的封闭形）。
//   · 锚点 A052/A068（AbilityLogic__PlayAbility.c:235-237 / AdjustCardEffect.c:12-50）：local_178 只在 fm>0 时乘 furtherMultiplier，再作
//     AdjustCardEffect 的 multiplierFactor；本帧与线 C 相同只收 modifiers 全中性（fm=0、multiplier 严格缺席）⇒ fold=1。
//   · CardScript__AddEffect.c:331-459（clean CardScript.cs:10730-10860，case 0/1/9 = buffType 1 addStats 合并循环）：
//     :376 `*(char*)(param_2+0x75)=='\0'`（doNotStack）是「合并进既有同效记录」的必要条件 ⇒ doNotStack=1 时新记录 List.Add(:436，clean:10800) 独立入账、
//     增量仍全额施加。既有闸 I AtomGateStackCriteria.EvaluateDoNotStackBuff 已实读并只放行 bt1∧doNotStack==1 ⇒ 本帧复用该闸（仅 bt1）。
//   · CardScript__AddEffect.c:461-520（既有锚点 A147/A186，clean CardScript.cs:11210-11233）：case3 addTrait 只读 trait(+0x3c)/traitValue(+0x40)/时限位，
//     走 ApplyTraitEffect→AddTrait；bt3 里夹带的 melee/range/armour/health 增量是休眠残键（A147：不施加）⇒ 只入闸/快照。
//   · effectName(+0x20)：Ghidra CardScript__AddEffect.c 全文无 `(param_2 + 0x20)` 读取；PlayAbility ca40 段(:1310-1380)与 AdjustCardEffect 也不读；
//     clean 全程序集只有显示层读它（CardEffectItem.cs:113-115 写 enchanterText / GameStaticData.cs:1038,1057-1059 GetEffectName 按 uniqueId 匹配动画表）。
//     ⇒ effectName 是表现标签，不参与规则；本帧对 bt1/bt3 放行任意非空 effectName（live 值 TL49/TL50 所在 12 行即此形），effectText 仍须为空。
//   · 时限：AtomRowComposerDecodeExpiry（既有）只收 永久 / untilEndOfTurn=1 / untilPlayerTurnStart=1 三档；到期/施加全走既有唯一原语：
//     bt1 永久 → ScbApplyAddStats(…, fold:1)；bt1 EOT/PTS → TsbApplyAddStats(…, owner, castToken)；bt3 → TbApplyTrait（内部 timingBits/TempBuff）。
//
// ── 覆盖与边界（live truth 普查，证据 _tmp_view/s512_agents/buffself/evidence/census_tactic_trig0_ca40.tsv）──────────
//   truth 1351 张里 cardType=20 ∧ trigger=0 ∧ ca=40 恰 21 行/21 卡：
//     · 18 行为 choice_option_cards.json 的选项 SO（parents TL20/TL49/TL50/DA39，⛔ 不在 cards_engine 可玩池、不在 1814 台账）；
//       其中 3 行 keyword=15(Keyword.Monster) 不是本帧封闭形（卡级 keyword≠0 ⇒ NotMine，零 Drift；旧选项结构路照旧）。
//       其余 15 行为本帧可解码形：bt1 11 行（health+2/+3、melee+2/+3、range+2/+3、armour+1 含 1 行 doNotStack=1；11 行中 8 行带 effectName，3 行无）、
//       bt3 4 行（trait70 stealth tv0 ×2 带休眠 armour+1、trait980 vanguard tv0 ×2；4 行全带 effectName）。
//     · 3 行为 GOF50/GOF51/GOF54 环境卡（spellType=200，buffType=12 enchantment，env_cards_39.tsv 旧 B466 环境路）⇒ 非 {bt1,bt3} 明确 NotMine。
//   ⇒ 引擎可玩池自然认领 Δ0、台账未开工 ca40 tactic trigger0 行数 = 0（台账 17 条 tactic ca40 全是 trigger500/240/90/190/650）。
//     本帧是「能力就绪、生产池无对应 CardDef」；⛔ 未改 TryRunChoiceOptionRows / 选项 SO 旧结构路 / 任何旧 lane。
//
// ── 计数（独立；⛔ 不读写旧 _atomKit/v21/v22，也不增减内置 v23 的 runs/steps/hits/statHits/traitHits）────────────────────
//   _tacticSelfBuffRuns/Steps/Hits/Declined/DriftRejects/StatHits/TraitHits + CastSeq；ForTest 只读属性 + Reset。
//   运行期投影不符：本帧自己的 DriftRejects++（同卡同因去重）+ 警告 [B556SELFBUFF]；内核通用 AtomRowComposerNoteDrift 也会按框架口径记一次（仅真漂移时）。
// =====================================================================================================================
using System;
using System.Collections.Generic;
using System.Text;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        internal const string TacticSelfBuffFrameKey = "trigger0_tactic_selfbuff";
        internal const string TacticSelfBuffKindStats = "TacticSelfBuff.AddStats";
        internal const string TacticSelfBuffKindTrait = "TacticSelfBuff.AddTrait";
        internal const string TacticSelfBuffLogRoot = "原子引擎[TacticSelfBuff]";

        // ── 私有载荷（只读值，不写回 truth/CardDef；Dormant* 只作闸/日志/诊断，⛔ ExecuteRow 不施加）────────────────────────
        sealed class TacticSelfBuffStatsPayload : AtomRowPayload
        {
            internal int Melee, Ranged, Armour, Health, Expiry, DoNotStack;
            internal string EffectName;
            internal int DormantDamage, DormantSummonCount;
            internal StructuredStatCostBuffRow StatRow;       // 永久 → ScbApplyAddStats(fold:1)
            internal StructuredTimedStatBuffRow TimedRow;     // EOT/PTS → TsbApplyAddStats
        }

        sealed class TacticSelfBuffTraitPayload : AtomRowPayload
        {
            internal int TraitNumber, TraitValue, Expiry;
            internal string TraitKey, EffectName;
            internal int DormantMelee, DormantRanged, DormantArmour, DormantHealth;   // bt3 内休眠属性残键（A147：不施加）
            internal int DormantDamage, DormantSummonCount;                           // 同行兄弟块残键（只记录，不施加）
            internal StructuredTraitBuffRow TraitRow;                                 // → TbApplyTrait
        }

        // ── 独立计数（只经本文件读写）────────────────────────────────────────────────────────────────────────────────
        static int _tacticSelfBuffRuns, _tacticSelfBuffSteps, _tacticSelfBuffHits, _tacticSelfBuffDeclined, _tacticSelfBuffDriftRejects, _tacticSelfBuffStatHits, _tacticSelfBuffTraitHits, _tacticSelfBuffCastSeq;
        static readonly HashSet<string> _tacticSelfBuffDriftNoted = new HashSet<string>(StringComparer.Ordinal);

        public static int StructuredTacticSelfBuffRunsForTest { get { return _tacticSelfBuffRuns; } }
        public static int StructuredTacticSelfBuffStepsForTest { get { return _tacticSelfBuffSteps; } }
        public static int StructuredTacticSelfBuffHitsForTest { get { return _tacticSelfBuffHits; } }
        public static int StructuredTacticSelfBuffDeclinedForTest { get { return _tacticSelfBuffDeclined; } }
        public static int StructuredTacticSelfBuffDriftRejectsForTest { get { return _tacticSelfBuffDriftRejects; } }
        public static int StructuredTacticSelfBuffStatHitsForTest { get { return _tacticSelfBuffStatHits; } }
        public static int StructuredTacticSelfBuffTraitHitsForTest { get { return _tacticSelfBuffTraitHits; } }

        public static void ResetStructuredTacticSelfBuffForTest() { ResetTacticSelfBuffCounters(); }
        internal static void ResetTacticSelfBuffCounters()
        {
            _tacticSelfBuffRuns = 0; _tacticSelfBuffSteps = 0; _tacticSelfBuffHits = 0; _tacticSelfBuffDeclined = 0; _tacticSelfBuffDriftRejects = 0;
            _tacticSelfBuffStatHits = 0; _tacticSelfBuffTraitHits = 0; _tacticSelfBuffCastSeq = 0;
            _tacticSelfBuffDriftNoted.Clear();
        }
        static string TacticSelfBuffCountersText()
        {
            return "runs=" + _tacticSelfBuffRuns + " steps=" + _tacticSelfBuffSteps + " hits=" + _tacticSelfBuffHits + " declined=" + _tacticSelfBuffDeclined
                + " drift=" + _tacticSelfBuffDriftRejects + " statHits=" + _tacticSelfBuffStatHits + " traitHits=" + _tacticSelfBuffTraitHits;
        }
        static void TacticSelfBuffNoteDrift(string cardId, string why)
        {
            string key = (cardId ?? "?") + "|" + (why ?? "?");
            if (!_tacticSelfBuffDriftNoted.Add(key)) return;
            _tacticSelfBuffDriftRejects++;
            UnityEngine.Debug.LogWarning("[B556SELFBUFF] " + TacticSelfBuffFrameKey + "「" + (cardId ?? "?") + "」运行期投影漂移（" + why + "）⇒ 整卡回落旧路（⛔ 不半执行、不计 runs/steps/hits）。");
        }

        /// <summary>内核接线（仅由 AtomComposerEnsureKernel 在 lock 内、LineC 之前调用一次）：注册两个行原子 + 本帧。
        /// ⛔ 不注册/不修改任何目标适配器（复用线 C 已注册的 ta20_ca40_self 与内置 ta30_chosen）。</summary>
        internal static void RegisterRowComposerTacticSelfBuff()
        {
            AtomComposerRegisterHandler(TacticSelfBuffStatsHandler.Instance);
            AtomComposerRegisterHandler(TacticSelfBuffTraitHandler.Instance);
            AtomComposerRegisterEntryFrame(TacticSelfBuffTrigger0Frame.Instance);
        }

        // ── 真值形状（纯读）──────────────────────────────────────────────────────────────────────────────────────
        /// <summary>卡级 + ability 头 + ability 级 criteria 闸（与内置 trigger0_tactic 同口径；理由见各条）。返回 null=通过。</summary>
        internal static string TacticSelfBuffCardGateWhy(CardAbilitiesTruth.CardDto tc)
        {
            if (tc == null) return "truth 为空";
            if (tc.cardType != 20) return "cardType=" + tc.cardType + "≠20(Tactic)";
            if (tc.hasActiveAbility != 0 || tc.hasAlternativeAbility != 0) return "hasActiveAbility/hasAlternativeAbility 非零";
            if (tc.keyword != 0) return "keyword=" + tc.keyword + "≠0（卡级静态关键词层不归本帧；含 Keyword.Monster=15 的 3 张选项 SO）";
            if (tc.targeted != 0 && tc.targeted != 1) return "targeted=" + tc.targeted + "∉{0,1}";
            if (tc.maxTargets != 0) return "maxTargets=" + tc.maxTargets + "≠0";
            if (tc.cardTraits != null && tc.cardTraits.Length != 0) return "卡级 cardTraits 非空（静态特性层不归本帧）";
            var abils = tc.abilities;
            if (abils == null || abils.Length != 1 || abils[0] == null) return "整卡 abilities 不是恰 1 条";
            var ab = abils[0];
            if (ab.trigger != 0 || ab.triggerValue != 0 || ab.priority != 0 || ab.abilityContext != 0 || ab.randomAbilityChoice != 0)
                return "ability 头 trigger/triggerValue/priority/abilityContext/randomAbilityChoice 非全零（只收普通打出 trigger0）";
            var tcGate = AtomGateStackCriteria.EvaluateAbilityTargetCriteria(ab.targetCriteria);
            if (!AtomRowComposerCriteriaStrictNeutral(ab.actingCardCriteria) || !tcGate.Passed || !AtomRowComposerCriteriaStrictNeutral(ab.boardCriteria) || !AtomRowComposerCriteriaStrictNeutral(ab.multiCountCriteria))
                return "ability 级 acting/target/board/multiCount criteria 闸非缺席" + (tcGate.Passed ? "" : "；targetCriteria 闸 I=" + tcGate.Code);
            if (ab.logic == null || ab.logic.Length < 1) return "logic 行数为空";
            return null;
        }

        /// <summary>整卡候选形状（handler 参与门）：卡级闸通过 ∧ 每行非空 ca40 buffSelf ∧ buff 非中性且 buffType∈{1,3}。纯读。</summary>
        internal static bool TacticSelfBuffIsCandidateTruth(CardAbilitiesTruth.CardDto tc)
        {
            if (TacticSelfBuffCardGateWhy(tc) != null) return false;
            var lgs = tc.abilities[0].logic;
            for (int i = 0; i < lgs.Length; i++)
            {
                var lg = lgs[i];
                if (lg == null || lg.chosenAbility != 40) return false;
                var b = lg.buff;
                if (b == null || PilotTruthBuffNeutral(b)) return false;
                if (b.buffType != 1 && b.buffType != 3) return false;
            }
            return true;
        }

        /// <summary>effectName 允许非空（表现标签，原版规则层不读）；effectText 仍须为空。其余旗标/附魔引用须中性。doNotStack 由调用方另行处理。</summary>
        static bool TacticSelfBuffBuffFieldsNeutralForName(CardAbilitiesTruth.BuffDto b, bool allowDoNotStack)
        {
            if (b == null) return false;
            if (b.triggerEnchantAnim != 0 || b.extrinsic != 0 || b.extrinsicVariable != 0 || b.newRace != 0) return false;
            if (b.permanentBuff != 0 || b.markOfChaosType != 0 || b.daemonHostType != 0 || b.mutationType != 0) return false;
            if (!allowDoNotStack && b.doNotStack != 0) return false;
            if (!string.IsNullOrEmpty(b.effectText)) return false;
            if (b.enchantment != null && (b.enchantment.m_FileID != 0 || b.enchantment.m_PathID != 0)) return false;
            return true;
        }

        /// <summary>bt1 addStats 解码：固定 vo0 非负且至少一项&gt;0；永久/EOT/PTS；effectName 表现标签放行；doNotStack=1 经既有闸 I 放行（其余旗标须中性）。返回 null=吻合。</summary>
        internal static string TacticSelfBuffDecodeStatsBuff(CardAbilitiesTruth.BuffDto b, out int melee, out int ranged, out int armour, out int health, out int expiry, out int doNotStack, out string effectName)
        {
            melee = ranged = armour = health = 0; expiry = TbPerm; doNotStack = 0; effectName = null;
            if (b == null) return "buff 缺席";
            if (b.buffType != 1) return "buffType=" + b.buffType + "≠1(addStats)";
            if (b.doNotStack != 0)
            {
                var dns = AtomGateStackCriteria.EvaluateDoNotStackBuff(b);
                if (!dns.Passed) return "bt1 doNotStack 闸未放行（" + dns.Code + "：" + dns.Reason + "）";
                if (!TacticSelfBuffBuffFieldsNeutralForName(b, true)) return "bt1 夹带其它旗标/文本/附魔（effectName 以外的文本须空、permanentBuff/extrinsic/markOfChaos/… 须中性）";
                doNotStack = 1;
            }
            else if (!TacticSelfBuffBuffFieldsNeutralForName(b, false)) return "bt1 夹带旗标/文本/附魔（doNotStack/permanentBuff/extrinsic/markOfChaos/…/effectText/enchantment 须全中性）";
            if (b.trait != 0 || b.traitValue != 0) return "bt1 活动行夹带 trait/traitValue";
            if (b.meleeAttackValueOptions != 0 || b.rangeAttackValueOptions != 0 || b.armourValueOptions != 0 || b.healthValueOptions != 0) return "bt1 动态取值选项≠0（只收固定值）";
            if (b.costChange != 0 || b.costValueOptions != 0 || b.randomValueChange != 0) return "bt1 夹带 cost/random";
            int ex; string ew = AtomRowComposerDecodeExpiry(b, out ex);
            if (ew != null) return "bt1 " + ew;
            expiry = ex;
            melee = b.meleeAttackChange; ranged = b.rangeAttackChange; armour = b.armourChange; health = b.healthChange;
            if (melee < 0 || ranged < 0 || armour < 0 || health < 0) return "bt1 负增量不归本帧（只收增益）";
            if (melee == 0 && ranged == 0 && armour == 0 && health == 0) return "bt1 全零增量";
            effectName = b.effectName;   // 任意文本均只作表现标签；不参与任何判定/数值
            return null;
        }

        /// <summary>bt3 addTrait 解码：已映射 trait&gt;0、数值词 tv&gt;0 / 纯存在词 tv=0、旗标/动态值/cost/random 中性、时限 永久/EOT/PTS；四属性增量为休眠残键（须非负、只入闸/快照/日志）。effectName 表现标签放行。</summary>
        internal static string TacticSelfBuffDecodeTraitBuff(CardAbilitiesTruth.BuffDto b, out int traitNumber, out int traitValue, out int expiry, out int dormantMelee, out int dormantRanged, out int dormantArmour, out int dormantHealth, out string effectName)
        {
            traitNumber = traitValue = 0; expiry = TbPerm; dormantMelee = dormantRanged = dormantArmour = dormantHealth = 0; effectName = null;
            if (b == null) return "buff 缺席";
            if (b.buffType != 3) return "buffType=" + b.buffType + "≠3(addTrait)";
            if (!TacticSelfBuffBuffFieldsNeutralForName(b, false)) return "bt3 夹带旗标/文本/附魔（doNotStack/permanentBuff/extrinsic/markOfChaos/…/effectText/enchantment 须全中性）";
            if (b.meleeAttackValueOptions != 0 || b.rangeAttackValueOptions != 0 || b.armourValueOptions != 0 || b.healthValueOptions != 0) return "bt3 动态属性选项≠0（休眠属性残键只收固定常数）";
            if (b.costChange != 0 || b.costValueOptions != 0 || b.randomValueChange != 0) return "bt3 夹带 cost/random";
            int ex; string ew = AtomRowComposerDecodeExpiry(b, out ex);
            if (ew != null) return "bt3 " + ew;
            expiry = ex;
            int tn = b.trait, tv = b.traitValue;
            if (tn <= 0) return "bt3 trait=" + tn + "≤0";
            string key = TbTraitKeyOfNumber(tn);
            if (string.IsNullOrEmpty(key)) return "bt3 trait=" + tn + " 未映射（TbTraitKeyOfNumber=null）";
            if (TbIsValuedTrait(key)) { if (tv <= 0) return "bt3 数值词 " + key + "(" + tn + ") traitValue=" + tv + "≤0"; }
            else { if (tv != 0) return "bt3 纯存在词 " + key + "(" + tn + ") traitValue=" + tv + "≠0"; }
            int dm = b.meleeAttackChange, dr = b.rangeAttackChange, da = b.armourChange, dh = b.healthChange;
            if (dm < 0 || dr < 0 || da < 0 || dh < 0) return "bt3 休眠属性残键出现负增量（只收非负残键）";
            traitNumber = tn; traitValue = tv; dormantMelee = dm; dormantRanged = dr; dormantArmour = da; dormantHealth = dh;
            effectName = b.effectName;
            return null;
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  行原子 1 · TacticSelfBuff.AddStats（ca40 buffSelf · bt1 · 唯一原语 ScbApplyAddStats / TsbApplyAddStats）
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        internal sealed class TacticSelfBuffStatsHandler : AtomRowHandler
        {
            internal static readonly TacticSelfBuffStatsHandler Instance = new TacticSelfBuffStatsHandler();
            TacticSelfBuffStatsHandler() { }

            internal override string Kind { get { return TacticSelfBuffKindStats; } }

            internal override AtomRowDecodeOutcome TryDecodeRow(AtomRowDecodeContext dc, AtomRowComposerRowPlan row, out string why)
            {
                why = null;
                var lg = row != null ? row.Logic : null;
                if (lg == null || dc == null || dc.Truth == null) return AtomRowDecodeOutcome.NotMine;
                if (!TacticSelfBuffIsCandidateTruth(dc.Truth)) return AtomRowDecodeOutcome.NotMine;   // 只参与「整卡全 ca40 自增益」候选；其它卡逐字交旧 owner
                if (lg.chosenAbility != 40) return AtomRowDecodeOutcome.NotMine;
                var b = lg.buff;
                if (b == null || PilotTruthBuffNeutral(b)) return AtomRowDecodeOutcome.NotMine;
                if (b.buffType != 1) return AtomRowDecodeOutcome.NotMine;                              // bt3 让给 TacticSelfBuff.AddTrait
                string mw = LineCPaidRowModifiersWhy(row);
                if (mw != null) { why = "ca40 buffSelf addStats 修饰非中性：" + mw; return AtomRowDecodeOutcome.Rejected; }
                int m, r, a, hp, ex, dns; string ename;
                string dw = TacticSelfBuffDecodeStatsBuff(b, out m, out r, out a, out hp, out ex, out dns, out ename);
                if (dw != null) { why = "ca40 buffSelf " + dw; return AtomRowDecodeOutcome.Rejected; }
                CardAbilitiesTruth.CriteriaDto c;
                string tw = LineCPaidSelfTargetWhy(row, dc.Target, out c);                              // 复用线 C ta20_ca40_self 目标合同
                if (tw != null) { why = tw; return AtomRowDecodeOutcome.Rejected; }
                int dd, ds;
                string rw = LineCPaidDormantResiduesWhy(lg, out dd, out ds);                             // ca40 不读的兄弟块：只闭合残键入闸
                if (rw != null) { why = "ca40 buffSelf addStats " + rw; return AtomRowDecodeOutcome.Rejected; }
                string cid = dc.CardId; string display = dc.DisplayName;
                var payload = new TacticSelfBuffStatsPayload { Melee = m, Ranged = r, Armour = a, Health = hp, Expiry = ex, DoNotStack = dns, EffectName = ename, DormantDamage = dd, DormantSummonCount = ds };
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

            internal override string RuntimeProjectionWhy(AtomRowProjectionContext pc)
            {
                if (pc == null || pc.Card == null || pc.Truth == null) return "runtime abilityHeal 核对上下文为空";
                return AtomBuiltinRuntimeRowHealColumnWhy(pc.Card, pc.Truth, pc.AbilityIndex, pc.LogicIndex);
            }

            internal override int ExecuteRow(AtomRowExecuteContext ec)
            {
                var p = (TacticSelfBuffStatsPayload)ec.Step.Payload;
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
                    // 唯一原语：永久 ScbApplyAddStats(fold:1) / 限时 TsbApplyAddStats(owner, 本帧 castToken)；⛔ 不另写加减算式。
                    bool ok = timed ? TsbApplyAddStats(ctx, t, p.TimedRow, ec.Owner, ec.CastToken, by) : ScbApplyAddStats(ctx, t, p.StatRow, 1, by);
                    int tb1 = t.TempBuffs != null ? t.TempBuffs.Count : -1;
                    if (ok) { _tacticSelfBuffStatHits++; stepHits++; }
                    ctx.Log(by + "：「" + (t.Name ?? "?") + "」 ca40 buffSelf(trigger0) " + expiryLabel + " addStats(1) melee+" + p.Melee + " ranged+" + p.Ranged + " armour+" + p.Armour + " health+" + p.Health
                        + (p.DoNotStack != 0 ? " doNotStack=1(独立记录，全长施加)" : "") + " ⇒ " + (ok ? "已施加" : "未施加（已死/残骸/无可变属性等）") + " atk " + atk0 + "→" + t.Attack + " rng " + rng0 + "→" + t.RangedAttack + " arm " + arm0 + "→" + t.Armor
                        + " hp " + hp0 + "/" + mhp0 + "→" + t.Health + "/" + t.MaxHealth + (timed ? " TempBuffs " + tb0 + "→" + tb1 + " src=" + ec.CastToken : " 永久无 TempBuff")
                        + "（唯一原语 " + (timed ? "TsbApplyAddStats" : "ScbApplyAddStats") + "；effectName=" + (string.IsNullOrEmpty(p.EffectName) ? "<空>" : p.EffectName) + " 仅表现标签不参与规则；休眠残键只入闸/投影、⛔不施放[dormantDamage=" + p.DormantDamage + " dormantSummon=" + p.DormantSummonCount + "]）");
                }
                ctx.Log(by + "：ca40 buffSelf trigger0 " + expiryLabel + " addStats(1)（固定值 fold=1 · ta20 self=载体 · 休眠残键只入闸/投影、⛔不施放）⇒ 目标 " + targets.Count + " 个 · 成功 " + stepHits + "；计数[" + TacticSelfBuffCountersText() + "]");
                return stepHits;
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  行原子 2 · TacticSelfBuff.AddTrait（ca40 buffSelf · bt3 · 唯一原语 TbApplyTrait）
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        internal sealed class TacticSelfBuffTraitHandler : AtomRowHandler
        {
            internal static readonly TacticSelfBuffTraitHandler Instance = new TacticSelfBuffTraitHandler();
            TacticSelfBuffTraitHandler() { }

            internal override string Kind { get { return TacticSelfBuffKindTrait; } }

            internal override AtomRowDecodeOutcome TryDecodeRow(AtomRowDecodeContext dc, AtomRowComposerRowPlan row, out string why)
            {
                why = null;
                var lg = row != null ? row.Logic : null;
                if (lg == null || dc == null || dc.Truth == null) return AtomRowDecodeOutcome.NotMine;
                if (!TacticSelfBuffIsCandidateTruth(dc.Truth)) return AtomRowDecodeOutcome.NotMine;
                if (lg.chosenAbility != 40) return AtomRowDecodeOutcome.NotMine;
                var b = lg.buff;
                if (b == null || PilotTruthBuffNeutral(b)) return AtomRowDecodeOutcome.NotMine;
                if (b.buffType != 3) return AtomRowDecodeOutcome.NotMine;                              // bt1 已由 TacticSelfBuff.AddStats 先认领
                string mw = LineCPaidRowModifiersWhy(row);
                if (mw != null) { why = "ca40 buffSelf addTrait 修饰非中性：" + mw; return AtomRowDecodeOutcome.Rejected; }
                int tn, tv, ex, dm, dr, da, dh; string ename;
                string dw = TacticSelfBuffDecodeTraitBuff(b, out tn, out tv, out ex, out dm, out dr, out da, out dh, out ename);
                if (dw != null) { why = "ca40 buffSelf " + dw; return AtomRowDecodeOutcome.Rejected; }
                CardAbilitiesTruth.CriteriaDto c;
                string tw = LineCPaidSelfTargetWhy(row, dc.Target, out c);
                if (tw != null) { why = tw; return AtomRowDecodeOutcome.Rejected; }
                int dd, ds;
                string rw = LineCPaidDormantResiduesWhy(lg, out dd, out ds);
                if (rw != null) { why = "ca40 buffSelf addTrait " + rw; return AtomRowDecodeOutcome.Rejected; }
                string key = TbTraitKeyOfNumber(tn);
                var payload = new TacticSelfBuffTraitPayload
                {
                    TraitNumber = tn, TraitValue = tv, TraitKey = key, Expiry = ex, EffectName = ename,
                    DormantMelee = dm, DormantRanged = dr, DormantArmour = da, DormantHealth = dh, DormantDamage = dd, DormantSummonCount = ds,
                    TraitRow = new StructuredTraitBuffRow
                    {
                        CardId = dc.CardId, Name = dc.DisplayName, Tactic = true, Keyword = null, TriggerNumber = 0, Ca = 40, Pa = 0, TraitNumber = tn, TraitValue = tv, Expiry = ex,
                        Ta = 20, FriendlyUnits = c.friendlyUnits, EnemyUnits = c.enemyUnits, IncludeHero = c.includeHero, IncludeMinions = c.includeMinions, IncludeSelf = c.includeSelf,
                        KeywordFilter = c.keywordFilter, TraitsFilter = c.traitsFilter, ExcludeTrait = c.excludeTrait, MaxTargets = c.maxTargets, TargetSelectMethod = c.targetSelectMethod,
                    },
                };
                var d = row.Dormant;
                d.BuffType = 3; d.BuffTrait = tn; d.BuffTraitValue = tv; d.BuffMelee = dm; d.BuffRanged = dr; d.BuffArmour = da; d.BuffHealth = dh; d.BuffExpiry = ex;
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
                var p = (TacticSelfBuffTraitPayload)ec.Step.Payload;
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
                    // 唯一原语：TbApplyTrait（永久/限时到期机、记录合并、拒收全在原语内）。
                    bool ok = TbApplyTrait(ctx, t, p.TraitRow, ec.Owner, ec.SourceName, by);
                    int kv1 = t.KwValue(keyword), tb1 = t.TempBuffs != null ? t.TempBuffs.Count : -1;
                    if (ok) { _tacticSelfBuffTraitHits++; stepHits++; }
                    ctx.Log(by + "：「" + (t.Name ?? "?") + "」 ca40 buffSelf(trigger0) addTrait(3) " + keyword + "(" + p.TraitNumber + ") traitValue=" + p.TraitValue + "（写入层数 " + writeVal + "）" + expiryLabel
                        + " ⇒ " + (ok ? "已施加" : "未施加（已死/残骸/拒收等）") + " KwValue " + kv0 + "→" + kv1 + (timed ? " 限时TempBuff " + tb0 + "→" + tb1 + " timingBits=" + timingBits : " 永久无 TempBuff")
                        + "（唯一原语 TbApplyTrait；ta20_ca40_self=载体；effectName=" + (string.IsNullOrEmpty(p.EffectName) ? "<空>" : p.EffectName) + " 仅表现标签不参与规则；休眠残键只入闸/投影、⛔不施加[dormant attr m=" + p.DormantMelee + " r=" + p.DormantRanged + " a=" + p.DormantArmour + " h=" + p.DormantHealth + " damage=" + p.DormantDamage + " summon=" + p.DormantSummonCount + "]）");
                }
                ctx.Log(by + "：ca40 buffSelf trigger0 " + expiryLabel + " addTrait(3) " + keyword + "(" + p.TraitNumber + ") traitValue=" + p.TraitValue + "（写入层数 " + writeVal + " · ta20_ca40_self · 休眠残键只入闸/投影、⛔不施加）⇒ 目标 " + targets.Count + " 个 · 成功 " + stepHits + "；计数[" + TacticSelfBuffCountersText() + "]");
                return stepHits;
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  入口帧 · trigger0_tactic_selfbuff（普通战术正文 trigger0；整卡 1..N 行全 ca40 bt1/bt3；Order=-10）
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        internal sealed class TacticSelfBuffTrigger0Frame : AtomRowEntryFrame
        {
            internal static readonly TacticSelfBuffTrigger0Frame Instance = new TacticSelfBuffTrigger0Frame();
            TacticSelfBuffTrigger0Frame() { }

            internal override string FrameKey { get { return TacticSelfBuffFrameKey; } }
            /// <summary>-10：先于内置 trigger0_tactic(0)。只认内置结构上不可能认领的「单行 ca40」或内置无主管的整卡全 ca40 多行形；其它卡仍落到内置帧逐字旧路。</summary>
            internal override int Order { get { return -10; } }
            internal override int TriggerKind { get { return 0; } }
            internal override bool RequiresPayment { get { return false; } }

            internal override bool IsEligible(CardDef card, CardAbilitiesTruth.CardDto tc) { return card != null && tc != null && !string.IsNullOrEmpty(card.Id); }

            internal override bool TryDecodeTruth(CardDef card, CardAbilitiesTruth.CardDto tc, out AtomRowComposerPlan plan, out string why)
            {
                plan = null; why = null;
                if (card == null || string.IsNullOrEmpty(card.Id)) { why = "card 为空"; return false; }
                string gw = TacticSelfBuffCardGateWhy(tc);
                if (gw != null) { why = gw; return false; }
                var ab = tc.abilities[0];
                var lgs = ab.logic;
                for (int li = 0; li < lgs.Length; li++)
                {
                    var lg = lgs[li];
                    if (lg == null || lg.chosenAbility != 40) { why = "logic[" + li + "] chosenAbility=" + (lg != null ? lg.chosenAbility : -1) + "≠40 buffSelf（整卡须全为 ca40）"; return false; }
                    var b = lg.buff;
                    if (b == null || PilotTruthBuffNeutral(b)) { why = "logic[" + li + "] buff 缺席/中性（buffs 中没有可施加载荷）"; return false; }
                    if (b.buffType != 1 && b.buffType != 3) { why = "logic[" + li + "] buffType=" + b.buffType + "∉{1 addStats,3 addTrait}（BT12 enchantment 属附魔/环境路）"; return false; }
                }
                string cid = tc.id ?? "?";
                string display = string.IsNullOrEmpty(tc.name) ? cid : tc.name;
                List<AtomRowComposerRowPlan> steps;
                if (!AtomComposerDecodeRowList(card, tc, 0, cid, display, out steps, out why) || steps == null) return false;
                if (steps.Count != lgs.Length) { why = "内部 steps 数≠truth 行数"; return false; }
                for (int i = 0; i < steps.Count; i++)
                {
                    var kind = steps[i] != null ? steps[i].Kind : null;
                    if (!string.Equals(kind, TacticSelfBuffKindStats, StringComparison.Ordinal) && !string.Equals(kind, TacticSelfBuffKindTrait, StringComparison.Ordinal))
                    { why = "step" + i + " 未由本帧行原子解码（kind=" + (kind ?? "null") + "）"; return false; }
                }
                string cardName = string.IsNullOrEmpty(card.Name) ? (string.IsNullOrEmpty(tc.name) ? card.Id : tc.name) : card.Name;
                plan = new AtomRowComposerPlan
                {
                    CardId = card.Id, Name = cardName, Lane = AtomLaneRowComposer, FrameKey = FrameKey, Frame = this, Steps = steps, Truth = tc,
                    Binding = new AtomRowEntryBinding
                    {
                        Trigger = ab.trigger, TriggerValue = ab.triggerValue, AbilityIndex = 0, RequiresPayment = false, PaymentAmount = 0,
                        Caster = AtomRowActorSource.OwnerSeat, ThisCard = AtomRowActorSource.ChosenUnit, ActingCard = AtomRowActorSource.None,
                    },
                };
                return true;
            }

            /// <summary>运行期投影：复用内置 trigger0_tactic 的通用审计体（CardDef 行/条件/载荷列/abilityBuffs 镜像；逐行调本帧 handler 的虚钩）。
            /// 不符 ⇒ 记本帧独立 DriftRejects（同卡同因去重）并返回原因，内核据此整卡 false、零计数零状态。</summary>
            internal override string RuntimeProjectionWhy(CardDef card, CardAbilitiesTruth.CardDto tc, AtomRowComposerPlan plan)
            {
                string why = AtomTrigger0TacticFrame.Instance.RuntimeProjectionWhy(card, tc, plan);
                if (why != null) TacticSelfBuffNoteDrift(plan != null ? plan.CardId : (card != null ? card.Id : "?"), why);
                return why;
            }

            /// <summary>本帧自有调度（⛔ 不调用 base.Dispatch ⇒ 不增减内置 v23 九计数）：runs++ → 逐行 steps++ → handler.ExecuteRow（唯一原语）→ hits/declined；令牌 atomtsb:&lt;CardId&gt;#seq 只作 Tsb Src 标签。</summary>
            internal override bool Dispatch(AtomRowExecutionRequest req, AtomRowComposerPlan plan, List<UnitState>[] resolved, out int fired)
            {
                fired = 0;
                if (req == null || req.Ctx == null || plan == null || plan.Steps == null) return false;
                var ctx = req.Ctx;
                int n = plan.Steps.Count;
                _tacticSelfBuffRuns++;
                string sourceName = string.IsNullOrEmpty(req.Card != null ? req.Card.Name : null) ? plan.CardId : req.Card.Name;
                string byRoot = TacticSelfBuffLogRoot + "·" + plan.CardId;
                string castToken = "atomtsb:" + plan.CardId + "#" + (++_tacticSelfBuffCastSeq);
                int totalHits = 0;
                for (int i = 0; i < n; i++)
                {
                    var st = plan.Steps[i];
                    if (st == null || st.Handler == null) return false;
                    var targets = resolved != null && i < resolved.Length && resolved[i] != null ? resolved[i] : new List<UnitState>();
                    _tacticSelfBuffSteps++;
                    string by = byRoot + "·step" + i;
                    var ec = new AtomRowExecuteContext
                    {
                        Ctx = ctx, Owner = req.Owner, Card = req.Card, Plan = plan, Step = st, StepIndex = i, Targets = targets, By = by, ByRoot = byRoot,
                        SourceName = sourceName, CastToken = castToken, Frame = plan.Frame, Binding = plan.Binding,
                    };
                    totalHits += st.Handler.ExecuteRow(ec);
                }
                fired = totalHits;
                _tacticSelfBuffHits += totalHits;
                if (totalHits == 0) _tacticSelfBuffDeclined++;
                ctx.Log(byRoot + "·tactic：" + TacticSelfBuffFrameKey + " 普通战术 trigger0 自增益结算完成 " + n + " 步（逐行唯一原语；fired=" + fired + "）；计数[" + TacticSelfBuffCountersText() + "]");
                return true;
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  ForTest（仅供断言/诊断；与生产共用同一帧/解码/调度/原语，⛔ 生产侧别调）
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        public sealed class TacticSelfBuffSnapshot
        {
            public string CardId, Name, FrameKey;
            public int RowCount, Keyword, SpellType, Targeted, CardType;
            public string[] Kind, TraitKey, EffectName, RowLogicCanons;
            public int[] Ca, Ta, BuffType, Expiry, Melee, Ranged, Armour, Health, DoNotStack, TraitNumber, TraitValue, DormantMelee, DormantRanged, DormantArmour, DormantHealth, DormantDamage, DormantSummonCount;
        }

        static TacticSelfBuffSnapshot TacticSelfBuffSnapshotOf(AtomRowComposerPlan p)
        {
            var tc = p.Truth; int n = p.Steps.Count;
            var s = new TacticSelfBuffSnapshot
            {
                CardId = p.CardId, Name = p.Name, FrameKey = p.FrameKey, RowCount = n, Keyword = tc.keyword, SpellType = 0, Targeted = tc.targeted, CardType = tc.cardType,
                Kind = new string[n], TraitKey = new string[n], EffectName = new string[n], RowLogicCanons = new string[n], Ca = new int[n], Ta = new int[n], BuffType = new int[n], Expiry = new int[n],
                Melee = new int[n], Ranged = new int[n], Armour = new int[n], Health = new int[n], DoNotStack = new int[n], TraitNumber = new int[n], TraitValue = new int[n],
                DormantMelee = new int[n], DormantRanged = new int[n], DormantArmour = new int[n], DormantHealth = new int[n], DormantDamage = new int[n], DormantSummonCount = new int[n],
            };
            for (int i = 0; i < n; i++)
            {
                var st = p.Steps[i];
                s.Kind[i] = st.Kind; s.Ca[i] = st.Ca; s.RowLogicCanons[i] = GtCanonLogic(st.Logic) ?? "";
                s.Ta[i] = st.Target != null ? st.Target.Ta : -1; s.BuffType[i] = st.Logic != null && st.Logic.buff != null ? st.Logic.buff.buffType : 0;
                s.EffectName[i] = st.Logic != null && st.Logic.buff != null ? st.Logic.buff.effectName : null;
                var sp = st.Payload as TacticSelfBuffStatsPayload;
                if (sp != null) { s.Expiry[i] = sp.Expiry; s.Melee[i] = sp.Melee; s.Ranged[i] = sp.Ranged; s.Armour[i] = sp.Armour; s.Health[i] = sp.Health; s.DoNotStack[i] = sp.DoNotStack; s.DormantDamage[i] = sp.DormantDamage; s.DormantSummonCount[i] = sp.DormantSummonCount; }
                var tp = st.Payload as TacticSelfBuffTraitPayload;
                if (tp != null) { s.Expiry[i] = tp.Expiry; s.TraitNumber[i] = tp.TraitNumber; s.TraitValue[i] = tp.TraitValue; s.TraitKey[i] = tp.TraitKey; s.DormantMelee[i] = tp.DormantMelee; s.DormantRanged[i] = tp.DormantRanged; s.DormantArmour[i] = tp.DormantArmour; s.DormantHealth[i] = tp.DormantHealth; s.DormantDamage[i] = tp.DormantDamage; s.DormantSummonCount[i] = tp.DormantSummonCount; }
            }
            return s;
        }

        /// <summary>ForTest 纯 truth 解码：与生产 TryDecodeTruth 同一实现（占位 CardDef 只承载 id/name，无运行期作用）。返回 null=NotMine/Rejected（why 为原因），不计数。</summary>
        public static TacticSelfBuffSnapshot TacticSelfBuffDecodeSnapshotForTest(CardAbilitiesTruth.CardDto tc, out string why)
        {
            why = null;
            if (tc == null) { why = "truth 为空"; return null; }
            var placeholder = new CardDef(tc.id ?? "?", string.IsNullOrEmpty(tc.name) ? (tc.id ?? "?") : tc.name, "tactic", "", "common", "Test", 0, 0, 0, 0);
            AtomComposerEnsureKernel();
            AtomRowComposerPlan plan;
            if (!TacticSelfBuffTrigger0Frame.Instance.TryDecodeTruth(placeholder, tc, out plan, out why) || plan == null) return null;
            return TacticSelfBuffSnapshotOf(plan);
        }

        /// <summary>ForTest：直接以给定 truth DTO 驱动同一帧执行体（不查 CardAbilitiesTruth.Find/不写 truth 文件/不绕过任何形状闸或唯一原语）。
        /// carrier 语义 = 原版 AbilityData.thisCard（选项 SO 路 = 父卡所在单位）；ta20_ca40_self 由共享契约取 [chosen]。仅 Editor/ownerprobe L1。</summary>
        public static bool TacticSelfBuffTryExecuteForTest(BattleContext ctx, int owner, CardDef card, CardAbilitiesTruth.CardDto tc, UnitState chosen, out int fired)
        {
            fired = 0;
            if (ctx == null || card == null || tc == null || owner < 0 || owner > 1) return false;
            AtomComposerEnsureKernel();
            var frame = TacticSelfBuffTrigger0Frame.Instance;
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

        /// <summary>ForTest：对给定真值 DTO 解出 plan 后调用与生产同一 RuntimeProjectionWhy（含本帧独立 Drift 记账）。返回 null=吻合；planWhy 非空=truth 不属本帧。</summary>
        public static string TacticSelfBuffRuntimeProbeForTest(CardDef card, CardAbilitiesTruth.CardDto tc, out string planWhy)
        {
            planWhy = null;
            if (card == null || tc == null) { planWhy = "card/truth 为空"; return null; }
            AtomComposerEnsureKernel();
            var frame = TacticSelfBuffTrigger0Frame.Instance;
            AtomRowComposerPlan plan;
            if (!frame.TryDecodeTruth(card, tc, out plan, out planWhy) || plan == null) return null;
            return frame.RuntimeProjectionWhy(card, tc, plan);
        }
    }
}
