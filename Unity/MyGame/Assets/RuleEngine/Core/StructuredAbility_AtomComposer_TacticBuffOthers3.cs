// StructuredAbility_AtomComposer_TacticBuffOthers3.cs — 会话515 · 线 buffothers3 · 普通战术正文 ca30 buffOthers 扩面第二波（Order=6，BuffOthers2 之后）
//
// ── 定位（⛔ 不改内置帧 / 内置 handler / BuffOthers2 帧 / 旧 lane；本帧只接 BuffOthers2 拒认的封闭扩面形）──────────────────────
//   s513 的 BuffOthers2 帧（Order=5）已收 7 卡；s514 合入 costchange/atom_mix 后全池自然认领 55。重算 census（未开工 trigger0 ca30 tactic
//   187 行/140 卡，其中未被任何 owner 认领 178 行/131 卡）后，剩余整卡绝大多数卡在别的原子族（bt12/15 附魔模板、bt8 markOfChaos、
//   ta150/ta50/ta65 手牌/牌库域、bt16 选择窗、多 ability 整卡让路）。本帧只做三条**通用且可由原版静态实读闭环**的扩面，不改任何算式：
//
//   D1. 直接档 ta 的「附带筛选/裁剪旗标」放行（ta30_chosen / ta120_friendly_hero 的非纯形）：
//       原版 AbilityLogic.GetTargets 的 ta30(target，:193-207；clean AbilityLogic.cs:3202-3222) 与 ta120(friendlyHero，:721-737；clean :3708-3714)
//       是**直接返回档**：ta30 `if (targetCard != null) Add(targetCard)` 后直接返回；ta120 取 actingCard 一侧 GetHero(单例) 直接返回；
//       两档都不读 friendlyUnits/include*/keywordFilter/traitsFilter/conditionsFilter/maxTargets/targetSelectMethod/白名单等任何格、不筛不裁不掷骰。
//       既有唯一共享契约 RuleCore.ResolveUnitTargets（RuleCore.TargetContracts.cs:874-896）已按此实现（「直接返回档（不筛不裁、零 RNG；附带 criteria 旗标/
//       maxTargets/method 一概不看）」）。既有内置/线 B 适配器只做「纯 ta30 / 纯 ta120」形状归属（AtomOnlyTaWhy），把带筛选旗标的同类行留给旧路。
//       本帧新增两个**私有**直属适配器（不入全局适配器表，其它帧/旧 owner 看不到）：
//         · buffothers3_ta30_flagged_direct   —— targetsAffected==30 即认；BuildRequest 用基类默认（Chosen=rc.Chosen）→ ResolveUnitTargets ta30 直接档。
//         · buffothers3_ta120_flagged_direct  —— targetsAffected==120 即认；BuildRequest 同线 B（ActingCard=WarlordOfSide(ctx,owner)）→ ResolveUnitTargets ta120 直接档。
//       ⇒ 效果落点与纯 ta30/ta120 逐字同一分支；筛选/白名单/裁剪旗标只属于「选择合法目标」的 UI 层，执行器不在正文重复校验（与既有原语合同一致）。
//
//   D2. playersAffected（AbilityLogic +0x20）对 ca30 buffOthers 是**原版不读的死字段**：
//       Ghidra `AbilityLogic__PlayAbility.c` 对 `param_1 + 0x20` 的读取仅 6 处：:295/:311（ca0xa5 支，SupportMethods__IsPlayerAffected）、
//       :1440/:1446（ca0 drawCard 支，PlayersAffected 0/10/20 三态）、:2393/:2405（弃手牌族支）；ca30 支 :1179-1250（0x1e/0x1f）与倍率前导 :175-237
//       从头到尾不读 +0x20；AdjustCardEffect.c 全文不读 +0x20；GetTargets 不接收 AbilityLogic。字段偏移 +0x20 由 ILSpy 字段序
//       （chosenAbility/cardAnimations/playersAffected/targetCriteria/multiplier/furtherMultiplier…）+ DeepCopy.c（+0x28 targetCriteria、+0x30 multiplier）
//       与上列 +0x20 参与 SupportMethods__IsPlayerAffected 的用法互证。⇒ 本帧只在 ca30 bt1/bt3 行放行合法枚举值 playersAffected∈{0 Both,10 Self,20 Enemy}（仅入日志，⛔ 不据此选目标/选玩家）；其它值不是已映射枚举、仍拒。
//
//   D3. 卡级 maxTargets 展示元数据 + 同行休眠残块「只入闸/日志、⛔ 不施加」：
//       · 卡级 truth `card.maxTargets`（0..16）与 ca30 正文结算无关（原版 PlayAbility ca30 只读 possibleTargets 与该行 buffEffect；CardDef 运行期不投影该格），
//         按 s513 damage2 同口径放行 [0,16]，其它值仍拒。
//       · ca30 支只读 `EffectLogic +0x50` buffEffect（PlayAbility.c:1179-1188）；同行 damage(+0x40)/heal(+0x48)/summon(+0x58)/handBuff(+0x60)/manaBuff(+0x68)
//         是原版该分支不读的残键。BuffOthers2 对休眠残块用封闭白名单（固定伤害/固定治疗/窄手牌…），放不进的卡仍被挡。本帧改为：这些休眠块**任意形状都只入闸/日志**，
//         执行体（Stats/Trait ExecuteRow）只读本行 bt1/bt3 活动载荷，⛔ 永不读取/施加休眠块。仍属「活性修饰」的 chanceOfHappening/checkIfCasterInPlay/multiplier 保持严格中性（拒）。
//       · bt3 的四个属性增量（melee/range/armour/health，含其 *ValueOptions）是 CardScript.AddEffect case3 不施加的休眠残键（既有 BuiltinAtoms/AddTrait 口径），
//         本帧只把「非负 + 选项=0」的残形闸放宽为任意值入日志，仍 ⛔ 不施加（GOF36 Scrag 'Em 的休眠 armour+1/health+3 healthValueOptions=17 不生效）。
//       · bt3 furtherMultiplier 仍只收 {0,1}（×1 恒等）；bt1 furtherMultiplier 按 s508 已订正原版口径 effective=fm>0?fm:1，永久 ScbApplyAddStats(fold=effective)、
//         限时用既有 AtomAddStatsScaledTimedRow 生成同倍率行副本后 TsbApplyAddStats（四属性同倍率、每目标同倍率，不按目标数放大；fm≤0 基准 1）。
//
// ── 仍拒（本帧不做）──────────────────────────────────────────────────────────────────────────────────────────────────────
//   bt2 changeCost / bt12/15 附魔模板 / bt8 markOfChaos / bt16 选择窗 / bt95 setCost(属 costchange 或附魔/其它族)；ta150/ta50/ta65/ta51/ta52 手牌/牌库域；
//   bt1 负增量/全零/动态取值选项；bt3 未映射 trait、doNotStack/permanentBuff/extrinsic/markOfChaos/effectText/enchantment 非中性；untilEnemyTurnStart/untilFollowingPlayerTurnStart/
//   untilNextAttack 等非 {永久,EOT,PTS} 时限；动态 multiplier（非严格中性）；chanceOfHappening/checkIfCasterInPlay≠0；非普通战术（SpellType≠0）、defence、多 ability、
//   非惰性 cardTraits。多 ability 卡整卡 NotMine（s514 教训）。bt3 doNotStack=1 未放行（仅 2 张 SpellType270 卡带此形状，非普通战术，本帧不收）。
//   非 ca30 兄弟行一律由既有内核 AtomComposerDecodeRowList 已接受的 handler 执行（如 LineA.*），本帧不接管、不改它们。
//
// ── 计数（独立；⛔ 不读写 BuffOthers2 / 内置 v23 九计数 / _atomKit / v21）──────────────────────────────────────────────────────
//   _buffOthers3Runs/Steps/Hits/Declined/DriftRejects/StatHits/TraitHits + CastSeq；ForTest 只读属性；Reset 随内核 Reset。
//   运行期投影复用内置 trigger0_tactic 的通用审计体（与 BuffOthers2 同口径）；不符 ⇒ 本帧独立 DriftRejects++（同卡同因去重）+ 警告 [B566BUFFO3]，整卡零执行。
// =====================================================================================================================
using System;
using System.Collections.Generic;
using System.Text;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        internal const string BuffOthers3FrameKey = "trigger0_tactic_buffothers3_bulk";
        internal const string BuffOthers3KindStats = "BuffOthers3.AddStats";
        internal const string BuffOthers3KindTrait = "BuffOthers3.AddTrait";
        internal const string BuffOthers3LogRoot = "原子引擎[BuffOthers3]";
        internal const int BuffOthers3CardMaxTargetsCap = 16;
        internal const string BuffOthers3ShapeTa30Flagged = "buffothers3_ta30_flagged_direct";
        internal const string BuffOthers3ShapeTa120Flagged = "buffothers3_ta120_flagged_direct";

        // ── 独立计数（只经本文件读写）──────────────────────────────────────────────────────────────────────
        static int _buffOthers3Runs, _buffOthers3Steps, _buffOthers3Hits, _buffOthers3Declined, _buffOthers3DriftRejects, _buffOthers3StatHits, _buffOthers3TraitHits, _buffOthers3CastSeq;
        static readonly HashSet<string> _buffOthers3DriftNoted = new HashSet<string>(StringComparer.Ordinal);

        public static int StructuredBuffOthers3RunsForTest { get { return _buffOthers3Runs; } }
        public static int StructuredBuffOthers3StepsForTest { get { return _buffOthers3Steps; } }
        public static int StructuredBuffOthers3HitsForTest { get { return _buffOthers3Hits; } }
        public static int StructuredBuffOthers3DeclinedForTest { get { return _buffOthers3Declined; } }
        public static int StructuredBuffOthers3DriftRejectsForTest { get { return _buffOthers3DriftRejects; } }
        public static int StructuredBuffOthers3StatHitsForTest { get { return _buffOthers3StatHits; } }
        public static int StructuredBuffOthers3TraitHitsForTest { get { return _buffOthers3TraitHits; } }
        public static void ResetStructuredBuffOthers3ForTest() { ResetBuffOthers3Counters(); }
        internal static void ResetBuffOthers3Counters()
        {
            _buffOthers3Runs = 0; _buffOthers3Steps = 0; _buffOthers3Hits = 0; _buffOthers3Declined = 0; _buffOthers3DriftRejects = 0;
            _buffOthers3StatHits = 0; _buffOthers3TraitHits = 0; _buffOthers3CastSeq = 0;
            _buffOthers3DriftNoted.Clear();
        }
        static string BuffOthers3CountersText()
        {
            return "runs=" + _buffOthers3Runs + " steps=" + _buffOthers3Steps + " hits=" + _buffOthers3Hits + " declined=" + _buffOthers3Declined
                + " drift=" + _buffOthers3DriftRejects + " statHits=" + _buffOthers3StatHits + " traitHits=" + _buffOthers3TraitHits;
        }
        static void BuffOthers3NoteDrift(string cardId, string why)
        {
            string key = (cardId ?? "?") + "|" + (why ?? "?");
            if (!_buffOthers3DriftNoted.Add(key)) return;
            _buffOthers3DriftRejects++;
            UnityEngine.Debug.LogWarning("[B566BUFFO3] " + BuffOthers3FrameKey + "「" + (cardId ?? "?") + "」运行期投影漂移（" + why + "）⇒ 整卡回落旧路（⛔ 不半执行、不计 runs/steps/hits）。");
        }

        /// <summary>内核接线（仅由 AtomComposerEnsureKernel 在 RegisterRowComposerBuffOthersBulk 之后调用一次）：只注册本帧（Order=6）；两个行原子不注册进全局 handler 表（仅本帧 Path A 复核 / Path B 直调），其它帧零可见。</summary>
        internal static void RegisterRowComposerBuffOthers3()
        {
            AtomComposerRegisterEntryFrame(BuffOthers3Trigger0Frame.Instance);
        }

        // ── 真值形状（纯读）────────────────────────────────────────────────────────────────────────────────────
        /// <summary>会话516 buffothers3b · 本帧认「与普通战术同一打出/结算路径」的运行期 SpellType 封闭白名单（原版 SpellType 枚举 + clean C# 消费点实读）：
        ///   · 0   Normal  —— 既有口径。
        ///   · 270 Codicil —— 原版 clean C# 全仓对 SpellType.Codicil 无任何规则分支（只出现在枚举/卡面文字；FilterMethods 仅按目标 criteria.spellType 筛，不是打出规则）。
        ///                    真卡 Master of Battle / Primarch of the XIII / Supreme Strategist 的正文就是普通 ca30 bt1/bt3（EOT/PTS + doNotStack，见 BuffOthers3DecodeTrait），三张均整卡闭合。
        ///   ⛔ 其余值保持拒：70 Trap / 60 SecretOrder / 230 Sabotage / 210 Defence / 150 Secret / 200 OffensiveCard 被原版 CardScript/BattleManager 特判；260 CombatElixir/265 Rune/90 Psychic 未整段证其打出/正文同路或无其它真卡阻断；
        ///      220 Invocation / 240 Genomic 经查真卡（TAU41/TAU46/TAU52、GSC42/GSC43）已被旧结构化 owner（traitbuff/statcostbuff/timedstatbuff）先行认领，本帧让路、无需开口。</summary>
        internal static bool BuffOthers3SpellTypeAllowed(int spellType)
        {
            return spellType == 0 || spellType == 270;
        }
        /// <summary>ForTest（Editor 程序集可见）：只读转交 SpellType 白名单判定。</summary>
        public static bool BuffOthers3SpellTypeAllowedForTest(int spellType) { return BuffOthers3SpellTypeAllowed(spellType); }

        // ── 真值形状（纯读）────────────────────────────────────────────────────────────────────────────────────
        /// <summary>卡级 + ability 头 + ability 级 criteria 闸（与 BuffOthers2 同口径；相对 BuffOthers2 唯一放宽 = 卡级 maxTargets∈[0,16]）。返回 null=通过。</summary>
        internal static string BuffOthers3CardGateWhy(CardAbilitiesTruth.CardDto tc)
        {
            if (tc == null) return "truth 为空";
            if (tc.cardType != 20) return "cardType=" + tc.cardType + "≠20(Tactic)";
            if (tc.hasActiveAbility != 0 || tc.hasAlternativeAbility != 0) return "hasActiveAbility/hasAlternativeAbility 非零";
            if (tc.keyword != 0) return "keyword=" + tc.keyword + "≠0（卡级静态关键词层不归本帧）";
            if (tc.targeted != 0 && tc.targeted != 1) return "targeted=" + tc.targeted + "∉{0,1}";
            if (tc.maxTargets < 0 || tc.maxTargets > BuffOthers3CardMaxTargetsCap) return "maxTargets=" + tc.maxTargets + "∉[0," + BuffOthers3CardMaxTargetsCap + "]（只收展示元数据范围）";
            if (tc.cardTraits != null)
            {
                for (int i = 0; i < tc.cardTraits.Length; i++)
                {
                    if (BuffOthersBulkIsInertEphemeral(tc.cardTraits[i])) continue;
                    var t = tc.cardTraits[i];
                    return "卡级 cardTraits[" + i + "]=" + (t == null ? "null" : ((t.name ?? "null") + "/" + t._trait + "/" + t._traitValue)) + " 非惰性 ephemeral 标记（其它静态特性不归本帧）";
                }
            }
            var abils = tc.abilities;
            if (abils == null || abils.Length != 1 || abils[0] == null) return "整卡 abilities 不是恰 1 条";
            var ab = abils[0];
            if (ab.trigger != 0 || ab.triggerValue != 0 || ab.priority != 0 || ab.abilityContext != 0 || ab.randomAbilityChoice != 0)
                return "ability 头 trigger/triggerValue/priority/abilityContext/randomAbilityChoice 非全零（只收普通打出 trigger0）";
            var tcGate = AtomGateStackCriteria.EvaluateAbilityTargetCriteria(ab.targetCriteria);
            if (!AtomRowComposerCriteriaStrictNeutral(ab.actingCardCriteria) || !tcGate.Passed || !AtomRowComposerCriteriaStrictNeutral(ab.boardCriteria) || !AtomRowComposerCriteriaStrictNeutral(ab.multiCountCriteria))
                return "ability 级 acting/target/board/multiCount criteria 闸非缺席" + (tcGate.Passed ? "" : "；targetCriteria 闸 I=" + tcGate.Code);
            var lgs = ab.logic;
            if (lgs == null || lgs.Length < 1) return "logic 行数为空";
            bool hasBuffOthers = false;
            for (int i = 0; i < lgs.Length; i++)
            {
                var lg = lgs[i];
                if (lg == null) return "logic[" + i + "] 为 null";
                // 会话516 buffothers3b：运行期投影审计已能逐项核对 filterSpecificCards / excludeEnchantments（AtomCodex145RuntimeCriteriaListsWhy），
                // 本帧不再于卡级形状闸按「表非空」整卡拒；两表随通用投影闸 AtomCodex145RuntimeCriteriaWhy 与 truth 实算（不符 ⇒ 本帧独立 DriftRejects++、整卡零执行）。
                // 执行侧：ta30/ta120 是直接返回档，不读白名单表（ResolveUnitTargets 合同）；D3 卡级 maxTargets 属展示元数据。
                if (lg.chosenAbility != 30) continue;
                var b = lg.buff;
                if (b == null || PilotTruthBuffNeutral(b)) continue;
                if (b.buffType == 1 || b.buffType == 3) hasBuffOthers = true;
            }
            if (!hasBuffOthers) return "整卡无 ca30 buffOthers bt1/bt3 活动行（非本帧族）";
            return null;
        }

        /// <summary>会话516 buffothers3b · 本帧活动 buff 时限解码：恰为 永久(五旗全0) / untilEndOfTurn=1 / untilPlayerTurnStart=1 / untilEnemyTurnStart=1 四档之一；其它旗标或组合拒。
        /// 旧共享解码 AtomRowComposerDecodeExpiry 保持「只收 永久/EOT/PTS」逐字不动（内置/旧帧认领集合不变）；第四档只在本帧新 kinds 下发生。
        /// 到期全部复用既有唯一 UnitState.TempBuff 机：EOT=+0x32（回合末扫描）；PTS=+0x33 UntilMyNextTurn（施放者下回合开始）；untilEnemyTurnStart=+0x34 UntilOpponentNextTurn（敌方回合开始 IsDueAtTurnStart(Owner≠turnPlayer)）。⛔ 不新建到期器/账。</summary>
        internal static string BuffOthers3DecodeExpiry(CardAbilitiesTruth.BuffDto b, out int expiry)
        {
            expiry = TbPerm;
            if (b == null) return "buff 缺席";
            int eot = b.untilEndOfTurn, pts = b.untilPlayerTurnStart, ets = b.untilEnemyTurnStart;
            if (b.untilFollowingPlayerTurnStart != 0 || b.untilNextAttack != 0)
                return "untilFollowingPlayerTurnStart/untilNextAttack 非零（时限只收 永久/EOT/PTS/untilEnemyTurnStart 四档）";
            if (ets != 0 && ets != 1) return "untilEnemyTurnStart=" + ets + "∉{0,1}";
            if (eot != 0 && eot != 1) return "untilEndOfTurn=" + eot + "∉{0,1}";
            if (pts != 0 && pts != 1) return "untilPlayerTurnStart=" + pts + "∉{0,1}";
            int bits = (eot == 1 ? 1 : 0) + (pts == 1 ? 1 : 0) + (ets == 1 ? 1 : 0);
            if (bits > 1) return "untilEndOfTurn/untilPlayerTurnStart/untilEnemyTurnStart 同时置位（时限须恰一档）";
            expiry = eot == 1 ? TbUntilEndOfTurn : (pts == 1 ? TbUntilPlayerTurnStart : (ets == 1 ? TbUntilEnemyTurnStart : TbPerm));
            return null;
        }

        /// <summary>活动修饰闸（只查原版 ca30 真会读的修饰）：chanceOfHappening / checkIfCasterInPlay≠0 拒；multiplier 非严格中性（动态倍率）拒。
        /// playersAffected 对 ca30 是死字段（D2）⇒ 合法枚举 {0 Both,10 Self,20 Enemy} 放行只入日志（其它值/未映射枚举仍拒）；
        /// furtherMultiplier 交各 handler 按 bt 解；休眠兄弟块不在此闸（只入日志、⛔ 不施加）。</summary>
        internal static string BuffOthers3RowActiveModifierWhy(CardAbilitiesTruth.LogicDto lg)
        {
            if (lg == null) return "logic 为空";
            if (lg.playersAffected != 0 && lg.playersAffected != 10 && lg.playersAffected != 20) return "playersAffected=" + lg.playersAffected + "∉{0 Both,10 Self,20 Enemy}（非已映射枚举；ca30 虽不读也不收脏枚举）";
            if (lg.chanceOfHappening != 0) return "chanceOfHappening=" + lg.chanceOfHappening + "≠0（概率/随机不归本帧）";
            if (lg.checkIfCasterInPlay != 0) return "checkIfCasterInPlay=" + lg.checkIfCasterInPlay + "≠0（条件在场闸不归本帧）";
            if (!AtomRowComposerCriteriaStrictNeutral(lg.multiplier)) return "multiplier 非严格中性（动态倍率不归本帧）";
            return null;
        }

        /// <summary>bt1 addStats 解码（BuffOthers2 同口径 + furtherMultiplier 按原版 s508：任意 int，effective=fm&gt;0?fm:1；playersAffected/休眠块不在此拒）。</summary>
        internal static string BuffOthers3DecodeStats(CardAbilitiesTruth.LogicDto lg, CardAbilitiesTruth.BuffDto b, out int melee, out int ranged, out int armour, out int health, out int expiry, out int doNotStack, out int furtherMultiplier, out string effectName)
        {
            melee = ranged = armour = health = 0; expiry = TbPerm; doNotStack = 0; furtherMultiplier = 0; effectName = null;
            if (b == null) return "buff 缺席";
            if (b.buffType != 1) return "buffType=" + b.buffType + "≠1(addStats)";
            int fm = lg != null ? lg.furtherMultiplier : 0;
            if (b.doNotStack != 0)
            {
                var dns = AtomGateStackCriteria.EvaluateDoNotStackBuff(b);
                if (!dns.Passed) return "bt1 doNotStack 闸未放行（" + dns.Code + "：" + dns.Reason + "）";
                if (!AtomGateStackCriteria.BuffOtherFieldsNeutralExceptDoNotStack(b)) return "bt1 夹带其它旗标/文本/附魔（effectName 以外的文本须空、permanentBuff/extrinsic/markOfChaos/… 须中性）";
                doNotStack = 1;
            }
            else if (!AtomCodex145BuffOtherFieldsZero(b)) return "bt1 夹带旗标/文本/附魔（permanentBuff/doNotStack/extrinsic/markOfChaos/…/effectText/enchantment 须全中性）";
            if (b.trait != 0 || b.traitValue != 0) return "bt1 活动行夹带 trait/traitValue";
            if (b.meleeAttackValueOptions != 0 || b.rangeAttackValueOptions != 0 || b.armourValueOptions != 0 || b.healthValueOptions != 0) return "bt1 动态取值选项≠0（只收固定值）";
            if (b.costChange != 0 || b.costValueOptions != 0 || b.randomValueChange != 0) return "bt1 夹带 cost/random";
            if (b.newRace != 0) return "bt1 夹带 newRace";
            int ex; string ew = BuffOthers3DecodeExpiry(b, out ex);
            if (ew != null) return "bt1 " + ew;
            expiry = ex;
            melee = b.meleeAttackChange; ranged = b.rangeAttackChange; armour = b.armourChange; health = b.healthChange;
            if (melee < 0 || ranged < 0 || armour < 0 || health < 0) return "bt1 负增量不归本帧（只收增益）";
            if (melee == 0 && ranged == 0 && armour == 0 && health == 0) return "bt1 全零增量";
            furtherMultiplier = fm;
            effectName = b.effectName;
            return null;
        }

        /// <summary>会话516 buffothers3b · 本帧 bt3 trait 号→规范键：TbTraitKeyOfNumber 原表 + 三个原版 DefinedTrait 实读补键（仅本帧用；⛔ 不改共享 TbTraitKeyOfNumber，旧帧认领/拒绝集合逐字不变）。
        ///   · 40  = DefinedTrait.fast   → "fast"   （纯存在词；既有消费 RuleCore.cs:3609/3760/5801 HasCurrentTrait("fast")、UnitState.cs:1194/1328/3239 RecomputeActAndAttack）
        ///   · 990 = DefinedTrait.sniper → "sniper" （纯存在词；既有消费 RuleCore.cs:7389 Has(KeywordTable.Sniper)、CounterAttack.cs:239）
        ///   · 1280= DefinedTrait.sentry → "sentry" （数值词；既有消费 RuleCore.cs:6965-6967 KwValue("sentry")；先例 StructuredAbility_TraitBuff.cs TwTraitKeyOfNumber/TwIsValuedTrait 已用同键同值义）</summary>
        internal static string BuffOthers3TraitKeyOfNumber(int traitNumber)
        {
            switch (traitNumber)
            {
                case 40: return "fast";
                case 990: return "sniper";
                case 1280: return "sentry";
                default: return TbTraitKeyOfNumber(traitNumber);
            }
        }

        /// <summary>本帧数值词判定：原 TbIsValuedTrait 五项 + sentry（既有 TwIsValuedTrait 同口径；KwValue 有意义 ⇒ truth traitValue 必为正）。fast/sniper 为纯存在词 ⇒ traitValue 必 0。</summary>
        internal static bool BuffOthers3IsValuedTrait(string traitKey)
        {
            return TbIsValuedTrait(traitKey) || traitKey == "sentry";
        }

        /// <summary>bt3 addTrait 解码（BuffOthers2 同口径 + bt3 休眠属性残键任意值只入日志 ⛔ 不施加；会话516：bt3 doNotStack∈{0,1} 为休眠旗标只入日志、时限收 untilEnemyTurnStart、trait 40/990/1280 映射；furtherMultiplier 仍只收 {0,1}）。</summary>
        internal static string BuffOthers3DecodeTrait(CardAbilitiesTruth.LogicDto lg, CardAbilitiesTruth.BuffDto b, out int traitNumber, out int traitValue, out int expiry, out int dormantMelee, out int dormantRanged, out int dormantArmour, out int dormantHealth, out int furtherMultiplier, out string effectName)
        {
            traitNumber = traitValue = 0; expiry = TbPerm; dormantMelee = dormantRanged = dormantArmour = dormantHealth = 0; furtherMultiplier = 0; effectName = null;
            if (b == null) return "buff 缺席";
            if (b.buffType != 3) return "buffType=" + b.buffType + "≠3(addTrait)";
            int fm = lg != null ? lg.furtherMultiplier : 0;
            if (fm != 0 && fm != 1) return "furtherMultiplier=" + fm + "∉{0,1}（bt3 只收恒等 ×1；≥2/负值交旧路）";
            // 会话516：bt3 的 doNotStack 是休眠旗标 —— Ghidra CardScript__AddEffect.c 全文仅 :376（case 1/2/10 合并段）读 +0x75；case3(:460-697) 只读 trait(+0x3c)/traitValue(+0x40)/extrinsic 位/SameTimingAsEffect，不读 +0x75。
            //   ⇒ bt3 ∧ doNotStack=1 原版不改变合并/数值（仍按 SameTiming 合并）；本帧只放行 bool 域 {0,1}、仅入日志、⛔ 不传入 TbApplyTrait 的合并/数值路径。其它旗标/文本/附魔仍须全中性。
            if (b.doNotStack != 0)
            {
                if (b.doNotStack != 1) return "bt3 doNotStack=" + b.doNotStack + "∉{0,1}";
                if (!AtomGateStackCriteria.BuffOtherFieldsNeutralExceptDoNotStack(b)) return "bt3 夹带旗标/文本/附魔（doNotStack 已单列休眠；permanentBuff/extrinsic/markOfChaos/…/effectText/enchantment 须全中性）";
            }
            else if (!AtomCodex145BuffOtherFieldsZero(b)) return "bt3 夹带旗标/文本/附魔（doNotStack/permanentBuff/extrinsic/markOfChaos/…/effectText/enchantment 须全中性）";
            if (b.costChange != 0 || b.costValueOptions != 0 || b.randomValueChange != 0) return "bt3 夹带 cost/random";
            if (b.newRace != 0) return "bt3 夹带 newRace";
            int ex; string ew = BuffOthers3DecodeExpiry(b, out ex);
            if (ew != null) return "bt3 " + ew;
            expiry = ex;
            int tn = b.trait, tv = b.traitValue;
            if (tn <= 0) return "bt3 trait=" + tn + "≤0";
            string key = BuffOthers3TraitKeyOfNumber(tn);
            if (string.IsNullOrEmpty(key)) return "bt3 trait=" + tn + " 未映射（BuffOthers3TraitKeyOfNumber=null）";
            if (BuffOthers3IsValuedTrait(key)) { if (tv <= 0) return "bt3 数值词 " + key + "(" + tn + ") traitValue=" + tv + "≤0"; }
            else { if (tv != 0) return "bt3 纯存在词 " + key + "(" + tn + ") traitValue=" + tv + "≠0"; }
            // 休眠属性残键：只读入日志（可为任意值/任意 *ValueOptions），⛔ 不施加、不参与任何算式。
            traitNumber = tn; traitValue = tv; dormantMelee = b.meleeAttackChange; dormantRanged = b.rangeAttackChange; dormantArmour = b.armourChange; dormantHealth = b.healthChange;
            furtherMultiplier = fm;
            effectName = b.effectName;
            return null;
        }

        /// <summary>休眠块日志摘要（只读展示；⛔ 不参与任何判定/施加）。</summary>
        internal static string BuffOthers3DormantNote(CardAbilitiesTruth.LogicDto lg)
        {
            if (lg == null) return "无";
            var sb = new StringBuilder();
            if (lg.damage != null && !PilotTruthDamageNeutral(lg.damage)) sb.Append("damage{").Append(lg.damage.minDamage).Append("..").Append(lg.damage.maxDamage).Append(" type=").Append(lg.damage.damageType).Append(" vo=").Append(lg.damage.valueOptions).Append("} ");
            if (lg.heal != null && !PilotTruthHealNeutral(lg.heal)) sb.Append("heal{").Append(lg.heal.minValue).Append("..").Append(lg.heal.maxValue).Append(" vo=").Append(lg.heal.valueOptions).Append("} ");
            if (lg.summon != null && !PilotTruthSummonNeutral(lg.summon)) sb.Append("summon{").Append(lg.summon.unitsToSummon != null ? string.Join("+", lg.summon.unitsToSummon) : "?").Append("} ");
            if (!AtomRowComposerHandBuffNeutral(lg.handBuff)) sb.Append("handBuff{非中性} ");
            if (!PilotTruthManaNeutral(lg.manaBuff)) sb.Append("manaBuff{非中性} ");
            if (lg.buff != null && lg.buff.buffType == 3 && lg.buff.doNotStack != 0) sb.Append("doNotStack=").Append(lg.buff.doNotStack).Append("(bt3休眠·AddEffect case3不读+0x75) ");
            if (lg.playersAffected != 0) sb.Append("playersAffected=").Append(lg.playersAffected).Append("(ca30不读·死字段) ");
            return sb.Length == 0 ? "无" : sb.ToString().Trim();
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  私有直属适配器（⛔ 不入全局适配器表；只被本帧 Path B 询问；最终一律调唯一共享契约 ResolveUnitTargets）
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        /// <summary>D1 · ta30 直接档（带任意附带筛选/裁剪旗标）。原版 GetTargets ta30 直接返回 targetCard；ResolveUnitTargets ta30 支同口径。</summary>
        internal sealed class BuffOthers3Ta30FlaggedDirectAdapter : AtomUnitTargetAdapterBase
        {
            internal static readonly BuffOthers3Ta30FlaggedDirectAdapter Instance = new BuffOthers3Ta30FlaggedDirectAdapter();
            BuffOthers3Ta30FlaggedDirectAdapter() { }
            internal override string Shape { get { return BuffOthers3ShapeTa30Flagged; } }
            internal override bool TryClassify(CardAbilitiesTruth.CardDto tc, int abilityIndex, int logicIndex, CardAbilitiesTruth.LogicDto lg, out AtomRowTargetSpec spec, out string why)
            {
                spec = null; why = null;
                var c = lg != null ? lg.targetCriteria : null;
                if (c == null || c.targetsAffected != 30) { why = "targetsAffected≠30"; return false; }
                spec = AtomRowTargetSpec.FromCriteria(Shape, AtomRowTargetSubject.Unit, c);
                return true;
            }
            // BuildRequest 用基类默认（Chosen=rc.Chosen）→ ResolveUnitTargets ta30 直接档；AcceptsTargetStatus 默认 Ok/Empty。
        }

        /// <summary>D1 · ta120 直接档（带任意附带筛选/裁剪旗标）。原版 GetTargets ta120 = actingCard 侧 GetHero 单例；ResolveUnitTargets ta120 支同口径（须显式 ActingCard）。</summary>
        internal sealed class BuffOthers3Ta120FlaggedDirectAdapter : AtomUnitTargetAdapterBase
        {
            internal static readonly BuffOthers3Ta120FlaggedDirectAdapter Instance = new BuffOthers3Ta120FlaggedDirectAdapter();
            BuffOthers3Ta120FlaggedDirectAdapter() { }
            internal override string Shape { get { return BuffOthers3ShapeTa120Flagged; } }
            internal override bool TryClassify(CardAbilitiesTruth.CardDto tc, int abilityIndex, int logicIndex, CardAbilitiesTruth.LogicDto lg, out AtomRowTargetSpec spec, out string why)
            {
                spec = null; why = null;
                var c = lg != null ? lg.targetCriteria : null;
                if (c == null || c.targetsAffected != 120) { why = "targetsAffected≠120"; return false; }
                spec = AtomRowTargetSpec.FromCriteria(Shape, AtomRowTargetSubject.Unit, c);
                return true;
            }
            internal override UnitTargetRequest BuildRequest(AtomRowTargetResolveContext rc)
            {
                var ctx = rc != null ? rc.Ctx : null;
                int owner = rc != null ? rc.Owner : -1;
                return new UnitTargetRequest
                {
                    Ctx = ctx, CasterSeat = owner, ThisCard = null, ActingCard = WarlordOfSide(ctx, owner),
                    Chosen = rc != null ? rc.Chosen : null,
                    CriteriaRow = rc != null && rc.Step != null && rc.Step.Logic != null ? rc.Step.Logic.targetCriteria : null,
                    Role = rc != null ? rc.Role : TargetPayloadRole.Buff,
                    CommitRandom = rc != null && rc.CommitRandom,
                };
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  行原子 1 · BuffOthers3.AddStats（ca30 buffOthers · bt1 · 唯一原语 ScbApplyAddStats(fold=effective) / TsbApplyAddStats(同倍率行副本)）
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        internal sealed class BuffOthers3StatsHandler : AtomRowHandler
        {
            internal static readonly BuffOthers3StatsHandler Instance = new BuffOthers3StatsHandler();
            BuffOthers3StatsHandler() { }
            internal override string Kind { get { return BuffOthers3KindStats; } }

            internal override AtomRowDecodeOutcome TryDecodeRow(AtomRowDecodeContext dc, AtomRowComposerRowPlan row, out string why)
            {
                why = null;
                var lg = row != null ? row.Logic : null;
                if (lg == null || dc == null || dc.Truth == null) return AtomRowDecodeOutcome.NotMine;
                if (lg.chosenAbility != 30) return AtomRowDecodeOutcome.NotMine;
                var b = lg.buff;
                if (b == null || PilotTruthBuffNeutral(b)) return AtomRowDecodeOutcome.NotMine;
                if (b.buffType != 1) return AtomRowDecodeOutcome.NotMine;
                string mw = BuffOthers3RowActiveModifierWhy(lg);
                if (mw != null) { why = "buffOthers3 " + mw; return AtomRowDecodeOutcome.Rejected; }
                int m, r, a, hp, ex, dns, fm; string ename;
                string dw = BuffOthers3DecodeStats(lg, b, out m, out r, out a, out hp, out ex, out dns, out fm, out ename);
                if (dw != null) { why = "buffOthers3 " + dw; return AtomRowDecodeOutcome.Rejected; }
                if (dc.Target == null || dc.Target.Subject != AtomRowTargetSubject.Unit) { why = "ca30 buffOthers addStats 只收单位目标行（当前目标适配器 " + (dc.Target != null ? dc.Target.Shape : "null") + "）"; return AtomRowDecodeOutcome.Rejected; }
                var c = lg.targetCriteria;
                int ta = dc.Target.Ta;
                int dormantHeal = lg.heal != null && !PilotTruthHealNeutral(lg.heal) ? lg.heal.minValue : 0;
                var payload = new BuffOthersBulkStatsPayload { Melee = m, Ranged = r, Armour = a, Health = hp, Expiry = ex, DoNotStack = dns, FurtherMultiplier = fm, EffectName = ename, DormantHeal = dormantHeal, DormantDamage = lg.damage != null ? lg.damage.minDamage : 0 };
                if (ex == TbPerm)
                {
                    payload.StatRow = new StructuredStatCostBuffRow
                    {
                        CardId = dc.CardId, TriggerNumber = 0, Keyword = null, Ca = 30, Pa = 0, Melee = m, Ranged = r, Armour = a, Health = hp,
                        Ta = ta, FriendlyUnits = c.friendlyUnits, EnemyUnits = c.enemyUnits, IncludeHero = c.includeHero, IncludeMinions = c.includeMinions, IncludeSelf = c.includeSelf,
                        KeywordFilter = c.keywordFilter, TraitsFilter = c.traitsFilter,
                    };
                }
                else
                {
                    payload.TimedRow = new StructuredTimedStatBuffRow
                    {
                        CardId = dc.CardId, Name = dc.DisplayName, Tactic = true, Keyword = null, TriggerNumber = 0, Ca = 30, Pa = 0, Melee = m, Ranged = r, Armour = a, Health = hp,
                        Expiry = ex == TbUntilEndOfTurn ? TtbUntilEndOfTurn : (ex == TbUntilPlayerTurnStart ? TtbUntilPlayerTurnStart : TtbUntilEnemyTurnStart),
                        Ta = ta, FriendlyUnits = c.friendlyUnits, EnemyUnits = c.enemyUnits, IncludeHero = c.includeHero, IncludeMinions = c.includeMinions, IncludeSelf = c.includeSelf,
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
                var p = (BuffOthersBulkStatsPayload)ec.Step.Payload;
                var ctx = ec.Ctx; var targets = ec.Targets; string by = ec.By;
                int stepHits = 0;
                bool timed = p.Expiry != TbPerm;
                // 原版 s508：effective = fm>0 ? fm : 1（multiplier 严格中性 ⇒ 基准 1）；每目标同一倍率；永久 fold / 限时同倍率行副本。
                int scale = AtomAddStatsEffectiveMultiplier(p.FurtherMultiplier);
                StructuredTimedStatBuffRow timedRow = timed && scale != 1 ? AtomAddStatsScaledTimedRow(p.TimedRow, scale) : p.TimedRow;
                string expiryLabel = p.Expiry == TbUntilEndOfTurn ? "untilEndOfTurn(本回合末撤)" : (p.Expiry == TbUntilPlayerTurnStart ? "untilPlayerTurnStart(施放者下个回合开始撤)" : (p.Expiry == TbUntilEnemyTurnStart ? "untilEnemyTurnStart(敌方下个回合开始撤)" : "永久"));
                string dormant = BuffOthers3DormantNote(ec.Step.Logic);
                for (int k = 0; k < targets.Count; k++)
                {
                    var t = targets[k];
                    if (t == null) continue;
                    int atk0 = t.Attack, rng0 = t.RangedAttack, arm0 = t.Armor, hp0 = t.Health, mhp0 = t.MaxHealth;
                    int tb0 = t.TempBuffs != null ? t.TempBuffs.Count : -1;
                    bool ok = timed ? TsbApplyAddStats(ctx, t, timedRow, ec.Owner, ec.CastToken, by) : ScbApplyAddStats(ctx, t, p.StatRow, scale, by);
                    int tb1 = t.TempBuffs != null ? t.TempBuffs.Count : -1;
                    if (ok) { _buffOthers3StatHits++; stepHits++; }
                    ctx.Log(by + "：「" + (t.Name ?? "?") + "」 ca30 buffOthers(trigger0·BuffOthers3) " + expiryLabel + " addStats(1) raw melee+" + p.Melee + " ranged+" + p.Ranged + " armour+" + p.Armour + " health+" + p.Health
                        + " fm=" + p.FurtherMultiplier + " effective×" + scale + " ⇒ " + (ok ? "已施加" : "未施加（已死/残骸/无可变属性等）") + " atk " + atk0 + "→" + t.Attack + " rng " + rng0 + "→" + t.RangedAttack + " arm " + arm0 + "→" + t.Armor
                        + " hp " + hp0 + "/" + mhp0 + "→" + t.Health + "/" + t.MaxHealth + (timed ? " TempBuffs " + tb0 + "→" + tb1 + " src=" + ec.CastToken : " 永久无 TempBuff")
                        + "（唯一原语 " + (timed ? "TsbApplyAddStats(同倍率行副本)" : "ScbApplyAddStats(fold=" + scale + ")") + "；休眠残块只入日志、⛔不施加[" + dormant + "]）");
                }
                ctx.Log(by + "：ca30 buffOthers trigger0 " + expiryLabel + " addStats(1)（fm=" + p.FurtherMultiplier + " effective×" + scale + " · 休眠残块只入日志、⛔不施加[" + dormant + "]）⇒ 目标 " + targets.Count + " 个 · 成功 " + stepHits + "；计数[" + BuffOthers3CountersText() + "]");
                return stepHits;
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  行原子 2 · BuffOthers3.AddTrait（ca30 buffOthers · bt3 · 唯一原语 TbApplyTrait；fm∈{0,1} 恒等；休眠属性/伤害/治疗等只入日志）
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        internal sealed class BuffOthers3TraitHandler : AtomRowHandler
        {
            internal static readonly BuffOthers3TraitHandler Instance = new BuffOthers3TraitHandler();
            BuffOthers3TraitHandler() { }
            internal override string Kind { get { return BuffOthers3KindTrait; } }

            internal override AtomRowDecodeOutcome TryDecodeRow(AtomRowDecodeContext dc, AtomRowComposerRowPlan row, out string why)
            {
                why = null;
                var lg = row != null ? row.Logic : null;
                if (lg == null || dc == null || dc.Truth == null) return AtomRowDecodeOutcome.NotMine;
                if (lg.chosenAbility != 30) return AtomRowDecodeOutcome.NotMine;
                var b = lg.buff;
                if (b == null || PilotTruthBuffNeutral(b)) return AtomRowDecodeOutcome.NotMine;
                if (b.buffType != 3) return AtomRowDecodeOutcome.NotMine;
                string mw = BuffOthers3RowActiveModifierWhy(lg);
                if (mw != null) { why = "buffOthers3 " + mw; return AtomRowDecodeOutcome.Rejected; }
                int tn, tv, ex, dm, dr, da, dh, fm; string ename;
                string dw = BuffOthers3DecodeTrait(lg, b, out tn, out tv, out ex, out dm, out dr, out da, out dh, out fm, out ename);
                if (dw != null) { why = "buffOthers3 " + dw; return AtomRowDecodeOutcome.Rejected; }
                if (dc.Target == null || dc.Target.Subject != AtomRowTargetSubject.Unit) { why = "ca30 buffOthers addTrait 只收单位目标行（当前目标适配器 " + (dc.Target != null ? dc.Target.Shape : "null") + "）"; return AtomRowDecodeOutcome.Rejected; }
                string key = BuffOthers3TraitKeyOfNumber(tn);
                var c = lg.targetCriteria;
                int ta = dc.Target.Ta;
                int dormantHeal = lg.heal != null && !PilotTruthHealNeutral(lg.heal) ? lg.heal.minValue : 0;
                var payload = new BuffOthersBulkTraitPayload
                {
                    TraitNumber = tn, TraitValue = tv, TraitKey = key, Expiry = ex, FurtherMultiplier = fm, EffectName = ename,
                    DormantMelee = dm, DormantRanged = dr, DormantArmour = da, DormantHealth = dh, DormantHeal = dormantHeal, DormantDamage = lg.damage != null ? lg.damage.minDamage : 0,
                    TraitRow = new StructuredTraitBuffRow
                    {
                        CardId = dc.CardId, Name = dc.DisplayName, Tactic = true, Keyword = null, TriggerNumber = 0, Ca = 30, Pa = 0, TraitNumber = tn, TraitValue = tv, Expiry = ex,
                        Ta = ta, FriendlyUnits = c.friendlyUnits, EnemyUnits = c.enemyUnits, IncludeHero = c.includeHero, IncludeMinions = c.includeMinions, IncludeSelf = c.includeSelf,
                        KeywordFilter = c.keywordFilter, TraitsFilter = c.traitsFilter, ExcludeTrait = c.excludeTrait, MaxTargets = c.maxTargets, TargetSelectMethod = c.targetSelectMethod,
                    },
                };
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
                var p = (BuffOthersBulkTraitPayload)ec.Step.Payload;
                var ctx = ec.Ctx; var targets = ec.Targets; string by = ec.By;
                int stepHits = 0;
                string keyword = p.TraitKey ?? BuffOthers3TraitKeyOfNumber(p.TraitNumber) ?? "?";
                int writeVal = TbInternalValue(p.TraitValue);
                int timingBits = TbTimingBits(p.Expiry);
                bool timed = p.Expiry != TbPerm;
                string expiryLabel = p.Expiry == TbUntilEndOfTurn ? "untilEndOfTurn(本回合末撤)" : (p.Expiry == TbUntilPlayerTurnStart ? "untilPlayerTurnStart(施放者下个回合开始撤)" : (p.Expiry == TbUntilEnemyTurnStart ? "untilEnemyTurnStart(敌方下个回合开始撤)" : "永久"));
                string dormant = BuffOthers3DormantNote(ec.Step.Logic);
                for (int k = 0; k < targets.Count; k++)
                {
                    var t = targets[k];
                    if (t == null) continue;
                    int kv0 = t.KwValue(keyword), tb0 = t.TempBuffs != null ? t.TempBuffs.Count : -1;
                    // 唯一原语：TbApplyTrait（永久/限时到期机、记录合并、拒收全在原语内）。fm∈{0,1} ⇒ 恒等 ×1，不缩放 traitValue。
                    // 会话516：显式传本帧规范键（含扩展映射 sentry/sniper/fast）；原语据此取键，旧调用不传 ⇒ 逐字走 TbTraitKeyOfNumber。bt3 休眠 doNotStack 不进本行/不参与合并。
                    bool ok = TbApplyTrait(ctx, t, p.TraitRow, ec.Owner, ec.SourceName, by, keyword);
                    int kv1 = t.KwValue(keyword), tb1 = t.TempBuffs != null ? t.TempBuffs.Count : -1;
                    if (ok) { _buffOthers3TraitHits++; stepHits++; }
                    ctx.Log(by + "：「" + (t.Name ?? "?") + "」 ca30 buffOthers addTrait(3) " + keyword + "(" + p.TraitNumber + ") traitValue=" + p.TraitValue + "（写入层数 " + writeVal + "）fm=" + p.FurtherMultiplier + "(恒等×1) " + expiryLabel
                        + " ⇒ " + (ok ? "已施加" : "未施加（已死/残骸/拒收等）") + " KwValue " + kv0 + "→" + kv1 + (timed ? " 限时TempBuff " + tb0 + "→" + tb1 + " timingBits=" + timingBits : " 永久无 TempBuff")
                        + "（唯一原语 TbApplyTrait；休眠残键只入日志、⛔不施加[attr m=" + p.DormantMelee + " r=" + p.DormantRanged + " a=" + p.DormantArmour + " h=" + p.DormantHealth + " damage=" + p.DormantDamage + " heal=" + p.DormantHeal + "；" + dormant + "]）");
                }
                ctx.Log(by + "：ca30 buffOthers trigger0 " + expiryLabel + " addTrait(3) " + keyword + "(" + p.TraitNumber + ") traitValue=" + p.TraitValue + "（写入层数 " + writeVal + " · fm=" + p.FurtherMultiplier + " 恒等×1 · 休眠残键只入日志、⛔不施加[attr m=" + p.DormantMelee + " r=" + p.DormantRanged + " a=" + p.DormantArmour + " h=" + p.DormantHealth + "；" + dormant + "]）⇒ 目标 " + targets.Count + " 个 · 成功 " + stepHits + "；计数[" + BuffOthers3CountersText() + "]");
                return stepHits;
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  入口帧 · trigger0_tactic_buffothers3_bulk（Order=6：BuffOthers2 之后；只接 BuffOthers2/内置拒认的 D1–D3 封闭扩面形）
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        internal sealed class BuffOthers3Trigger0Frame : AtomRowEntryFrame
        {
            internal static readonly BuffOthers3Trigger0Frame Instance = new BuffOthers3Trigger0Frame();
            BuffOthers3Trigger0Frame() { }

            internal override string FrameKey { get { return BuffOthers3FrameKey; } }
            /// <summary>6：内置(0)/BuffOthers2(5) 先评估；它们认领的卡/形状逐字不变，本帧只接其后仍拒认的扩面形。</summary>
            internal override int Order { get { return 6; } }
            internal override int TriggerKind { get { return 0; } }
            internal override bool RequiresPayment { get { return false; } }

            internal override bool IsEligible(CardDef card, CardAbilitiesTruth.CardDto tc) { return card != null && tc != null && !string.IsNullOrEmpty(card.Id); }

            static AtomRowDecodeContext MakeDecodeContext(CardDef card, CardAbilitiesTruth.CardDto tc, AtomRowComposerRowPlan st, string cid, string display)
            {
                return new AtomRowDecodeContext
                {
                    Card = card, Truth = tc, Ability = tc.abilities[0], AbilityIndex = 0, LogicIndex = st.LogicIndex,
                    CardId = cid, DisplayName = string.IsNullOrEmpty(display) ? cid : display, Target = st.Target,
                };
            }

            /// <summary>Path B 单位目标适配器询问序：先与全局注册同序的既有单位适配器；都不认时才问本帧两个私有直属适配器（D1 ta30/ta120 带旗标直接档）。</summary>
            static AtomRowTargetAdapter ClassifyUnit(CardAbilitiesTruth.CardDto tc, int li, CardAbilitiesTruth.LogicDto lg, out AtomRowTargetSpec spec, out string why)
            {
                spec = null; why = null;
                AtomRowTargetSpec s; string w;
                if (AtomTa30ChosenTargetAdapter.Instance.TryClassify(tc, 0, li, lg, out s, out w)) { spec = s; return AtomTa30ChosenTargetAdapter.Instance; }
                if (LineBTa120FriendlyHeroAdapter.Instance.TryClassify(tc, 0, li, lg, out s, out w)) { spec = s; return LineBTa120FriendlyHeroAdapter.Instance; }
                if (LineBTa10AllFilteredCleanAdapter.Instance.TryClassify(tc, 0, li, lg, out s, out w)) { spec = s; return LineBTa10AllFilteredCleanAdapter.Instance; }
                if (LineBTa90TargetIfMeetsCriteriaAdapter.Instance.TryClassify(tc, 0, li, lg, out s, out w)) { spec = s; return LineBTa90TargetIfMeetsCriteriaAdapter.Instance; }
                if (LineBTa110AdjacentToChosenAdapter.Instance.TryClassify(tc, 0, li, lg, out s, out w)) { spec = s; return LineBTa110AdjacentToChosenAdapter.Instance; }
                if (LineBTa113AdjacentToFriendlyWarlordAdapter.Instance.TryClassify(tc, 0, li, lg, out s, out w)) { spec = s; return LineBTa113AdjacentToFriendlyWarlordAdapter.Instance; }
                if (LineBTa115AdjacentToEnemyWarlordAdapter.Instance.TryClassify(tc, 0, li, lg, out s, out w)) { spec = s; return LineBTa115AdjacentToEnemyWarlordAdapter.Instance; }
                if (BuffOthers3Ta30FlaggedDirectAdapter.Instance.TryClassify(tc, 0, li, lg, out s, out w)) { spec = s; return BuffOthers3Ta30FlaggedDirectAdapter.Instance; }
                if (BuffOthers3Ta120FlaggedDirectAdapter.Instance.TryClassify(tc, 0, li, lg, out s, out w)) { spec = s; return BuffOthers3Ta120FlaggedDirectAdapter.Instance; }
                why = "targetCriteria 非既有单位适配器/本帧直接档封闭形（ta=" + (lg.targetCriteria != null ? lg.targetCriteria.targetsAffected : -1) + "）";
                return null;
            }

            /// <summary>Path A：把内核已解出的计划里的 ca30 行换成本帧 handler（独立计数 + D1–D3 复核）；非 ca30 行保留既有 handler。返回 null=全部复核通过。</summary>
            static string AdoptSteps(CardDef card, CardAbilitiesTruth.CardDto tc, string cid, string display, List<AtomRowComposerRowPlan> steps)
            {
                if (steps == null) return "steps 为空";
                for (int i = 0; i < steps.Count; i++)
                {
                    var st = steps[i];
                    if (st == null || st.Logic == null || st.Handler == null) return "step" + i + " 结构异常";
                    if (st.Logic.chosenAbility != 30) continue;   // 既有原子（LineA.* 等）原样保留
                    AtomRowHandler mine = null;
                    if (st.Handler == AtomAddStatsHandler.Instance) mine = BuffOthers3StatsHandler.Instance;
                    else if (st.Handler == AtomAddTraitHandler.Instance) mine = BuffOthers3TraitHandler.Instance;
                    else return "step" + i + " ca30 行由非预期 handler " + (st.Kind ?? "?") + " 认领";
                    var dc = MakeDecodeContext(card, tc, st, cid, display);
                    string why;
                    AtomRowDecodeOutcome oc = mine.TryDecodeRow(dc, st, out why);
                    if (oc != AtomRowDecodeOutcome.Accepted) return "step" + i + " 本帧复核未通过：" + (why ?? oc.ToString());
                    st.Handler = mine; st.Kind = mine.Kind;
                }
                return null;
            }

            /// <summary>Path B：整卡每行皆 ca30 bt1/bt3 的纯增益卡逐行用同一批单位目标适配器 + 本帧 handler 解码（含 D1 私有直接档、bt1 任意 fm、bt3 fm∈{0,1}）。任一不合返回 false。</summary>
            static bool DecodePureCa30(CardDef card, CardAbilitiesTruth.CardDto tc, string cid, string display, out List<AtomRowComposerRowPlan> steps, out string why)
            {
                steps = null; why = null;
                var lgs = tc.abilities[0].logic;
                for (int i = 0; i < lgs.Length; i++)
                {
                    var g = lgs[i];
                    if (g.chosenAbility != 30) { why = "路径 B 只收整卡全 ca30（logic[" + i + "] ca=" + g.chosenAbility + "）"; return false; }
                    var b = g.buff;
                    if (b == null || PilotTruthBuffNeutral(b) || (b.buffType != 1 && b.buffType != 3)) { why = "路径 B 只收整卡 ca30 bt1/bt3（logic[" + i + "]）"; return false; }
                }
                var list = new List<AtomRowComposerRowPlan>(lgs.Length);
                for (int li = 0; li < lgs.Length; li++)
                {
                    var lg = lgs[li];
                    var row = new AtomRowComposerRowPlan { AbilityIndex = 0, LogicIndex = li, Ca = 30, Logic = lg, Modifiers = AtomRowModifiers.FromLogic(lg) };
                    AtomRowTargetSpec spec; string aw;
                    AtomRowTargetAdapter adapter = ClassifyUnit(tc, li, lg, out spec, out aw);
                    if (adapter == null || spec == null) { why = "logic[" + li + "] " + (aw ?? "目标适配器未命中"); return false; }
                    row.Target = spec; row.TargetAdapter = adapter;
                    var dc = new AtomRowDecodeContext { Card = card, Truth = tc, Ability = tc.abilities[0], AbilityIndex = 0, LogicIndex = li, CardId = cid, DisplayName = string.IsNullOrEmpty(display) ? cid : display, Target = spec };
                    AtomRowHandler mine = lg.buff.buffType == 1 ? (AtomRowHandler)BuffOthers3StatsHandler.Instance : BuffOthers3TraitHandler.Instance;
                    string dw;
                    AtomRowDecodeOutcome oc = mine.TryDecodeRow(dc, row, out dw);
                    if (oc != AtomRowDecodeOutcome.Accepted || row.Payload == null) { why = "logic[" + li + "] " + (dw ?? oc.ToString()); return false; }
                    row.Handler = mine; row.Kind = mine.Kind;
                    list.Add(row);
                }
                steps = list;
                return true;
            }

            internal override bool TryDecodeTruth(CardDef card, CardAbilitiesTruth.CardDto tc, out AtomRowComposerPlan plan, out string why)
            {
                plan = null; why = null;
                if (card == null || string.IsNullOrEmpty(card.Id)) { why = "card 为空"; return false; }
                string lw = BuffOthersBulkLegacyOwnerWhy(card);
                if (lw != null) { why = "让路 " + lw + "（已落账旧结构化战术 owner 优先）"; return false; }
                // 显式让路 BuffOthers2(Order=5)：凡其 TryDecodeTruth 可解码的形状（含 GOF38 这类形状可解但运行期投影漂移的已知边界、以及旧 atom lane 持有卡）本帧一律不认领；
                // 生产里 Order 已保证先问它，此处再声明一次使 ForTest 直调/诊断与本帧「只接 BuffOthers2 拒认的扩面形」口径逐字一致（纯读、无计数）。
                { AtomRowComposerPlan ignoredPlan; string ignoredWhy; if (BuffOthersBulkTrigger0Frame.Instance.TryDecodeTruth(card, tc, out ignoredPlan, out ignoredWhy)) { why = "让路 BuffOthers2(Order=5) 形状可解码（旧帧优先；本帧只接其拒认的 D1–D3 扩面形）"; return false; } }
                if (!BuffOthers3SpellTypeAllowed(card.SpellType)) { why = "运行期 SpellType=" + card.SpellType + "≠{0 Normal,270 Codicil}（只收实读与普通战术同路且有整卡闭合的两种；220/240 归旧结构化 owner、210 Defence/150 Secret/230 Sabotage/260 CombatElixir/265 Rune/90 Psychic 等另族或未证不归本帧）"; return false; }
                string gw = BuffOthers3CardGateWhy(tc);
                if (gw != null) { why = gw; return false; }
                var ab = tc.abilities[0];
                var lgs = ab.logic;
                string cid = tc.id ?? "?";
                string display = string.IsNullOrEmpty(tc.name) ? cid : tc.name;
                List<AtomRowComposerRowPlan> steps = null; string whyA;
                bool okA = AtomComposerDecodeRowList(card, tc, 0, cid, display, out steps, out whyA);
                if (okA && steps != null)
                {
                    string sw = AdoptSteps(card, tc, cid, display, steps);
                    if (sw != null) { why = sw; return false; }
                }
                else
                {
                    string whyB;
                    if (!DecodePureCa30(card, tc, cid, display, out steps, out whyB))
                    {
                        why = "路径A:" + (whyA ?? "?") + "；路径B:" + (whyB ?? "?");
                        return false;
                    }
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

            /// <summary>运行期投影：复用内置 trigger0_tactic 的通用审计体；不符 ⇒ 本帧独立 DriftRejects++ 并整卡 false。</summary>
            internal override string RuntimeProjectionWhy(CardDef card, CardAbilitiesTruth.CardDto tc, AtomRowComposerPlan plan)
            {
                string why = AtomTrigger0TacticFrame.RuntimeProjectionCoreForBuffOthers3(card, tc, plan);
                if (why != null) BuffOthers3NoteDrift(plan != null ? plan.CardId : (card != null ? card.Id : "?"), why);
                return why;
            }

            /// <summary>Synapse 让路：与内置帧同一守卫（chosen 带突触 ⇒ 零计数零状态让回旧复读路）。</summary>
            internal override bool PreExecutionGuard(AtomRowExecutionRequest req, AtomRowComposerPlan plan)
            {
                return AtomTrigger0TacticFrame.Instance.PreExecutionGuard(req, plan);
            }

            /// <summary>本帧自有调度（⛔ 不调用 base.Dispatch ⇒ 不增减内置 v23 九计数 / BuffOthers2 计数）：runs++ → 逐行 steps++ → handler.ExecuteRow → hits/declined；令牌 atombob3:&lt;CardId&gt;#seq 只作 Tsb Src 标签。</summary>
            internal override bool Dispatch(AtomRowExecutionRequest req, AtomRowComposerPlan plan, List<UnitState>[] resolved, out int fired)
            {
                fired = 0;
                if (req == null || req.Ctx == null || plan == null || plan.Steps == null) return false;
                var ctx = req.Ctx;
                int n = plan.Steps.Count;
                _buffOthers3Runs++;
                string sourceName = string.IsNullOrEmpty(req.Card != null ? req.Card.Name : null) ? plan.CardId : req.Card.Name;
                string byRoot = BuffOthers3LogRoot + "·" + plan.CardId;
                string castToken = "atombob3:" + plan.CardId + "#" + (++_buffOthers3CastSeq);
                int totalHits = 0;
                for (int i = 0; i < n; i++)
                {
                    var st = plan.Steps[i];
                    if (st == null || st.Handler == null) return false;
                    var targets = resolved != null && i < resolved.Length && resolved[i] != null ? resolved[i] : new List<UnitState>();
                    _buffOthers3Steps++;
                    string by = byRoot + "·step" + i;
                    var ec = new AtomRowExecuteContext
                    {
                        Ctx = ctx, Owner = req.Owner, Card = req.Card, Plan = plan, Step = st, StepIndex = i, Targets = targets, By = by, ByRoot = byRoot,
                        SourceName = sourceName, CastToken = castToken, Frame = plan.Frame, Binding = plan.Binding,
                    };
                    totalHits += st.Handler.ExecuteRow(ec);
                }
                fired = totalHits;
                _buffOthers3Hits += totalHits;
                if (totalHits == 0) _buffOthers3Declined++;
                ctx.Log(byRoot + "·tactic：" + BuffOthers3FrameKey + " 普通战术 trigger0 buffOthers 扩面第二波结算完成 " + n + " 步（逐行唯一原语；fired=" + fired + "）；计数[" + BuffOthers3CountersText() + "]");
                return true;
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  ForTest（仅供断言/诊断；与生产共用同一帧/解码/调度/原语，⛔ 生产侧别调）
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        /// <summary>ForTest 纯 truth 解码：与生产 TryDecodeTruth 同一实现（占位 CardDef 只承载 id/name，无运行期作用）。返回 null=NotMine/Rejected（why 为原因），不计数。</summary>
        public static BuffOthersBulkSnapshot BuffOthers3DecodeSnapshotForTest(CardAbilitiesTruth.CardDto tc, out string why)
        {
            why = null;
            AtomComposerEnsureKernel();
            if (tc == null) { why = "truth 为空"; return null; }
            var placeholder = new CardDef(tc.id ?? "?", string.IsNullOrEmpty(tc.name) ? (tc.id ?? "?") : tc.name, "tactic", "", "common", "Test", 0, 0, 0, 0, spellType: 0);
            AtomRowComposerPlan plan;
            if (!BuffOthers3Trigger0Frame.Instance.TryDecodeTruth(placeholder, tc, out plan, out why) || plan == null) return null;
            return BuffOthersBulkSnapshotOf(plan);
        }

        /// <summary>ForTest：直接以给定 truth DTO 驱动同一帧执行体（不查 CardAbilitiesTruth.Find/不写 truth 文件/不绕过任何形状闸或唯一原语）。仅 Editor/ownerprobe L1。</summary>
        public static bool BuffOthers3TryExecuteForTest(BattleContext ctx, int owner, CardDef card, CardAbilitiesTruth.CardDto tc, UnitState chosen, out int fired)
        {
            fired = 0;
            if (ctx == null || card == null || tc == null || owner < 0 || owner > 1) return false;
            AtomComposerEnsureKernel();
            var frame = BuffOthers3Trigger0Frame.Instance;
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
        public static string BuffOthers3RuntimeProbeForTest(CardDef card, CardAbilitiesTruth.CardDto tc, out string planWhy)
        {
            planWhy = null;
            if (card == null || tc == null) { planWhy = "card/truth 为空"; return null; }
            AtomComposerEnsureKernel();
            var frame = BuffOthers3Trigger0Frame.Instance;
            AtomRowComposerPlan plan;
            if (!frame.TryDecodeTruth(card, tc, out plan, out planWhy) || plan == null) return null;
            return frame.RuntimeProjectionWhy(card, tc, plan);
        }
    }
}
