// StructuredAbility_AtomComposer_TacticSummonVariant.cs — 会话512 · 原子引擎 v23–v24 线 A「战术正文召唤变体」：ca70 summonUnit 固定模板召唤（Kind = "LineA.SummonFixed"）
//   ＋ 同行 ca3 doOnlyVfx 中性空效果原子（Kind = "LineA.VfxOnly"，仅随召唤变体卡出现）＋ 专属战术入口帧 linea_summon_variant_tactic（Order=44）。
//
// ── 范围（只追加进 LineA 槽；⛔ 不改内核调度 / Builtin* / V23 / AtomEngine / truth / 旧 lane / D2a / D2b / B115 既有行为）──────
//   A. `chosenAbility=70 summonUnit` 行的「确定模板」形（`summon.unitsToSummon` 非空；单模板，或 ≥2 固定列表且 summonAllTargets≠0）。
//      ⛔ 不认 unitsToSummon 缺席/空（动态池 → D2b/旧 owner；GSC52/SAU50/TL72/EC48/GOF48/SOR42 等）、多模板且 summonAllTargets==0（随机取一 → 未映射）、
//         chooseCardInPlay/keepEffects/shouldRemoveFromCemetery≠0（支③场上/墓地取牌）、targetCriteria 非零 RNG 风险形（含任何 maxTargets 随机裁剪）。
//   B. `chosenAbility=3 doOnlyVfx` 行：原版只写日志/播表现后 return，规则层 no-op；本原子只收「targetCriteria/multiplier 严格中性 ∧ chance∈{0,100} ∧ fm/chance/check 中性」
//      且同卡 truth 至少含一条 ca70 行的休眠 VFX 行（如 SAU46 ab0/lg2 同行带着 summon 死载荷 → 只入闸、⛔ 不召唤）。其它 ca3 卡仍走既有 B14/旧路，不被本模块认领。
//   C. 专属入口帧 `linea_summon_variant_tactic`（Order=44；内置 trigger0_tactic Order=0 先评估）：只收「普通打出战术、全部 ability 均 trigger0 且整卡闸中性、
//      cardTraits ∈ {空, [ephemeral(5) value0]}、全部 logic 行 ∈ {LineA.SummonFixed, LineA.VfxOnly} 且至少一条 SummonFixed」的整卡。
//      ⇒ 单 ability 且 ≥2 行的 SAU46 由内置帧先认领（VfxOnly 使其第三行可解码）；单行/带 ephemeral/多 trigger0 ability 的隐藏战术（Path of Command、Path of the Warrior）
//        由本帧补齐；有非 trigger0 兄弟 ability、board/multiCount/targetCriteria 动态闸、ca75/ca77 兄弟行或非固定模板的卡一律不认领、零半执行。
//
// ── 原版语义（第一权威 Ghidra d:/2/tools/decomp_full/；锚点 atlas A156–A170 已登记，本会话复读）────────────────────────────
//   · `AbilityLogic__PlayAbility.c:723-878`：case 0x46(ca70)/0x47/0x48/0x4b(ca75)/0x4d(ca77) 同组：`if(local_178<1) return; do{ aux=GetCardToSummon(this, logic.summonCriteria, abilityData, manager, possibleTargets, 0); 逐张 … }while(++轮<local_178)`。
//       · 取牌 `AbilityLogic__GetCardToSummon.c:191-236`：unitsToSummon 非空且 summonAllTargets==0 ⇒ GetRandomInt(0,Count) 取恰 1；all!=0 ⇒ 原序整表（保留重复）；两支直接 return，不读 targetCriteria、不扫池。
//       · `MatchData__GetRandomInt.c:17-21`：max<=min+1 直接返 min、不动游标 ⇒ 单模板 GetRandomInt(0,1) 零熵零消耗；多模板随机才真耗游标（本原子不收）。
//       · 归属 `:744-756`：bVar22 = thisCard.isPlayer XOR summonCriteria.isForEnemy(+0x10)；true 用 manager+0xe0（己方），false +0xe8（敌方）。
//       · 落点 `:759-793`：createAtPos(+0x20)==0 self→GetNextSlotToCard(thisCard)；1→GetNextSlotToCard(targetCard)；3→GetNextSlotToCard(GetHero(thisCard.isPlayer))；其余（含 14）→AddMinionOccupation(manager,0)+LogWarning，槽仍默认 GetNextSlotWithoutDisplacing。
//         moveToPos(+0x24) 在 ca70 块不被读（只属别的 case 的表现路径）⇒ 休眠值只入闸/投影。
//       · 调用 `:814-860` case0x46：raw=aux[i]；cardEffect=0、enchantment=0（同行 buffEffect/damage/heal/handBuff/manaBuff 一概不读）；AddSummonUnit(manager,raw,slot,isPlayer,priority,logic.checkIfCasterInPlay(+0x74),abilityData.thisCard(+0x10),…)。
//       · 轮数 `:180-237`：multiplier(+0x30).targetsAffected==0(any)⇒local_178=1；否则 GetTargets(multiplier).Count（动态）；`if(0<fm(+0x38)) local_178*=fm`；chance(+0x70) 仅 0<ch<100 掷骰。本原子只收 multiplier 严格中性 × fm（0⇒1，>0⇒fm 轮）。
//       · `:186-265` 通用前导：无条件 GetTargets(logic.targetCriteria) 存 possibleTargets；对 ta0 且带 maxTargets 等情形可能先随机裁剪（A160 提醒）⇒ 本原子只收「严格中性」或「纯 ta120(friendlyHero) 且其余 35 格全中性」(AtomOnlyTaWhy(c,120)==null) 的休眠 targetCriteria（二者皆零 RNG；ca70 固定模板支不消费目标表）。
//   · `BattleManager__AddSummonUnit.c:22-111` 只构造 action 0x14 入队；`BattleManager._ResolveSummonUnit_d__510__MoveNext.c:55-114/180-299`：IsAvailableSlot 假⇒不建卡；BattleCardManager.CreateCard 新实例；ambush(1200)⇒SetAmbush；SetActive/SetAsUnitInPlay；+0x268=casterCard；阶段2 入 allCardsInPlay→UpdateWhileInPlay→BroadcastUnitSummoned→（+0x90 CardEffect 非空才 AddEffect）→FinishResolvingAction。
//   · `0x4b(ca75 summonBuffedUnit)`：同循环内 `GetNewInstanceOfThisEffect(logic.buffEffect)`→AdjustCardEffect→写 casterCard/isPlayer→作为 AddSummonUnit 的 cardEffect 形参，出队后 AddEffect(created,effect,2)。⇒ 与 ca70「无附魔纯召唤」不同，需 CardEffect 调整/挂载原语；本批**不实现**，留分诊（见报告 §未证）。
//   · `AbilityLogic__PlayAbility.c:1456-1458`：`if(iVar8==3){ CustomDebug__Log(…); return; }` 只表现/日志、规则零动作；同行 payload 是死载荷（既有 StructuredAbility_DoOnlyVfx.cs / B14 同结论）。
//
// ── 执行（⛔ 不另造召唤状态机/RNG/落点/广播）────────────────────────────────────────────────────────────────────
//   SummonFixed 每轮（r=0..Rounds-1）转调既有唯一行原语 `RuleCore.RunSummonUnitRowOfEnchantment(ctx, owner, carrier:本座督军, ec.Card,
//      rowSpec{Ab,Lg,Trigger,TriggerValue,Ca=70,Pa,Fm=0,Mult=0,Ta=-1}, acting:null, chosen:null, ec.By+"·round"+r)`（B115）：
//      GetCardsToSummon 支①② → MapSummonIds(RawCardPool+隐藏变体) → 单模板 GetRandomInt(0,1) 不耗游标 / 整表原序 →
//      逐张 ctx.NewInstance(模板) → DeployFree(ctx, side, inst, out slot, false, DeploySource.Summon, null, req)（side=isForEnemy!=0?1-owner:owner；req=SummonRequestSlotCore 按 createAtPos）。
//      满场：B115 每轮照常取牌/掷骰（d2bfix 后固定轮数），只闩住 DeployFree ⇒ 本原子照实累计 summoned；不写任何新存储/到期器/字段。
//      fired = 本步实际落地新单位数（B115 返回值之和）；0 表示已认领但未落地（满场/模板 id 查不到）→ 内核 declined++。
//   VfxOnly：只记独立计数与日志，返回 0；不摸任何棋盘/手牌/能量/RNG。
//   计费/打出/进弃牌/能量/Ephemeral 退场由外层 PlayTactic 照旧（本原子/帧不碰）。
//
// ── 计数（独立；不读写内核 heals/healActual/statHits/traitHits 或旧 lane/D2a/D2b/计划计数）────────────────────────────────
//   summonRows=ExecuteRow 进入次数 · summonRounds=实际转调 B115 的轮数 · summoned=实际落地新单位数之和 · vfxRows=ca3 空效果行执行次数。
//   内核 Dispatch 仍按通用口径把 handler 返回的 fired 计入 runs/steps/hits；hits 只含实际落地数（VfxOnly 恒 0）。
// =====================================================================================================================
using System;
using System.Collections.Generic;
using System.Text;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        internal const string LineASummonVariantKindSummonFixed = "LineA.SummonFixed";
        internal const string LineASummonVariantKindVfxOnly = "LineA.VfxOnly";
        internal const string LineASummonVariantShapeCa70 = "linea_ca70_summon_fixed";
        internal const string LineASummonVariantShapeCa3Vfx = "linea_ca3_vfx_neutral";
        internal const string LineASummonVariantFrameTactic = "linea_summon_variant_tactic";
        internal const int LineASummonVariantCaSummon = 70;
        internal const int LineASummonVariantCaVfx = 3;
        internal const int LineASummonVariantTraitEphemeral = 5;
        internal const int LineASummonVariantOrder = 44;

        // ── 载荷（handler 私有只读视图；不写回 truth/CardDef）────────────────────────────────────────────────
        sealed class LineASummonFixedPayload : AtomRowPayload
        {
            internal string[] TemplateIds;                        // truth unitsToSummon 原序副本
            internal int TemplateCount;                            // 模板个数（1=单模板；≥2 且 all!=0=固定列表）
            internal int SummonAllTargets, IsForEnemy, CreateAtPos, MoveToPos;
            internal int Rounds, FurtherMultiplier;
            internal int PlayersAffected, ChanceOfHappening;
            internal int TargetShapeKind;                          // 0=严格中性缺席/any；1=纯 ta120 friendlyHero 休眠
            // 同行休眠残键（只入闸/日志/投影；⛔ 不施加）
            internal int DormantDamageMin, DormantBuffType, DormantBuffTrait, DormantBuffTraitValue, DormantHealMin, DormantHandBuff, DormantManaBuff;
        }
        sealed class LineAVfxOnlyPayload : AtomRowPayload
        {
            internal int PlayersAffected, FurtherMultiplier, DormantSummonCount, DormantBuffType, DormantDamageMin;
        }

        // ── 独立计数 ─────────────────────────────────────────────────────────────────────────────────────────
        static int _lineSummonVariantSummonRows;
        static int _lineSummonVariantRounds;
        static int _lineSummonVariantSummoned;
        static int _lineSummonVariantVfxRows;
        public static int StructuredAtomRowComposerSummonVariantRowsForTest { get { return _lineSummonVariantSummonRows; } }
        public static int StructuredAtomRowComposerSummonVariantRoundsForTest { get { return _lineSummonVariantRounds; } }
        public static int StructuredAtomRowComposerSummonVariantSummonedForTest { get { return _lineSummonVariantSummoned; } }
        public static int StructuredAtomRowComposerSummonVariantVfxRowsForTest { get { return _lineSummonVariantVfxRows; } }
        internal static void ResetLineASummonVariantCounters()
        {
            _lineSummonVariantSummonRows = 0; _lineSummonVariantRounds = 0; _lineSummonVariantSummoned = 0; _lineSummonVariantVfxRows = 0;
        }
        public static void ResetStructuredAtomSummonVariantForTest() { ResetLineASummonVariantCounters(); }
        static string LineASummonVariantCountersText()
        {
            return "summonRows=" + _lineSummonVariantSummonRows + " summonRounds=" + _lineSummonVariantRounds + " summoned=" + _lineSummonVariantSummoned + " vfxRows=" + _lineSummonVariantVfxRows;
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  形状判定（纯读 truth 行；adapter/handler/帧共用）
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        static bool LineASummonVariantFlag01(int v) { return v == 0 || v == 1; }

        /// <summary>ca70 确定模板形：chosenAbility==70 ∧ summon 非空 ∧ unitsToSummon 非空 ∧（单模板 或 固定列表 all!=0）。false ⇒ 不属本原子（交旧 owner）。</summary>
        static bool LineASummonVariantIsFixedTemplate(CardAbilitiesTruth.LogicDto lg, out string why)
        {
            why = null;
            if (lg == null) { why = "logic=null"; return false; }
            if (lg.chosenAbility != LineASummonVariantCaSummon) { why = "chosenAbility=" + lg.chosenAbility + "≠70 summonUnit"; return false; }
            var sm = lg.summon;
            if (sm == null) { why = "summon 缺席（动态池/缺导出，交 D2b/旧 owner）"; return false; }
            var ids = sm.unitsToSummon;
            if (ids == null || ids.Length == 0) { why = "unitsToSummon 空（动态池扫收藏/场上取牌，交 D2b/旧 owner）"; return false; }
            if (ids.Length == 1) return true;
            if (sm.summonAllTargets == 0) { why = "unitsToSummon 长=" + ids.Length + " 且 summonAllTargets=0（多模板 GetRandomInt 取一，未映射）"; return false; }
            return true;
        }

        /// <summary>ca70 行休眠目标形状：严格中性（缺席/全零/any）或纯 ta120 friendlyHero 其余 35 格全零。两者皆原版零 RNG 目标求值且 ca70 固定模板支不消费目标表。返回 0/1；-1=不收。</summary>
        static int LineASummonVariantDormantTargetKind(CardAbilitiesTruth.CriteriaDto c)
        {
            if (AtomRowComposerCriteriaStrictNeutral(c)) return 0;
            if (AtomOnlyTaWhy(c, 120) == null) return 1;
            return -1;
        }

        /// <summary>ca70 确定模板行封闭形解码。返回 null=Accepted；非 null=Rejected 原因。调用前已确认固定模板形。</summary>
        static string LineASummonVariantSummonDecode(CardAbilitiesTruth.LogicDto lg, LineASummonFixedPayload p)
        {
            var sm = lg.summon;
            var ids = sm.unitsToSummon;
            int n = ids.Length;
            int all = sm.summonAllTargets;
            if (!LineASummonVariantFlag01(all)) return "summon.summonAllTargets=" + all + "∉{0,1}";
            if (n > 1 && all != 1) return "固定列表(长=" + n + ") 要求 summonAllTargets=1，实际 " + all;
            for (int k = 0; k < n; k++) if (string.IsNullOrEmpty(ids[k])) return "summon.unitsToSummon[" + k + "] 空 id";
            if (!LineASummonVariantFlag01(sm.isForEnemy)) return "summon.isForEnemy=" + sm.isForEnemy + "∉{0,1}";
            if (sm.chooseCardInPlay != 0) return "summon.chooseCardInPlay=" + sm.chooseCardInPlay + "≠0（支③场上/墓地取牌不属固定模板形）";
            if (sm.keepEffects != 0) return "summon.keepEffects=" + sm.keepEffects + "≠0（未映射越形）";
            if (sm.shouldRemoveFromCemetery != 0) return "summon.shouldRemoveFromCemetery=" + sm.shouldRemoveFromCemetery + "≠0（支③摘墓地不属固定模板形）";
            // createAtPos：原版 ca70 四档 0 self / 1 targetCard / 3 friendlyHero / 其余默认格（A158）。本原子 ec.Targets 非单位行为空、不携 chosen ⇒ createAtPos=1(targetCard 锚点) 未建模，拒绝；truth 固定模板战术行实测只出现 0/14。
            if (sm.createAtPos != 0 && sm.createAtPos != 3 && sm.createAtPos != 14) return "summon.createAtPos=" + sm.createAtPos + "∉{0,3,14}（1 targetCard 锚点未在本原子建模；其余枚举未验证）";
            if (sm.createAtPos == 3 && sm.isForEnemy != 0) return "summon.createAtPos=3 ∧ isForEnemy=1（原版取施法方英雄作锚、B115 取 carrier 侧；未证等价，不认）";
            // moveToPos：A158 实读 ca70 块不读 +0x24 ⇒ 任意值都是休眠（只入闸/投影/日志）。
            int tk = LineASummonVariantDormantTargetKind(lg.targetCriteria);
            if (tk < 0) return "targetCriteria 非零 RNG 风险休眠形（原版 :186-265 无条件 GetTargets；只收严格中性或纯 ta120）；audit=" + (lg.targetCriteria != null ? ("ta" + lg.targetCriteria.targetsAffected + " maxTargets=" + lg.targetCriteria.maxTargets) : "null");
            if (!AtomRowComposerCriteriaStrictNeutral(lg.multiplier)) return "multiplier 非中性（原版 local_178 = GetTargets(multiplier).Count × fm ⇒ 动态轮数，不归固定模板形）";
            if (lg.furtherMultiplier < 0) return "furtherMultiplier=" + lg.furtherMultiplier + "<0（未映射）";
            int ch = lg.chanceOfHappening;
            if (ch != 0 && ch != 100) return "chanceOfHappening=" + ch + "（1..99 概率掷骰未映射；原版仅 0/100 必中不掷骰）";
            if (lg.checkIfCasterInPlay != 0) return "checkIfCasterInPlay=" + lg.checkIfCasterInPlay + "≠0（动作队列参数未建模）";
            if (lg.playersAffected != 0 && lg.playersAffected != 10 && lg.playersAffected != 20) return "playersAffected=" + lg.playersAffected + "∉{0,10,20}（同行休眠值仅收现池三档）";

            p.TemplateIds = (string[])ids.Clone();
            p.TemplateCount = n; p.SummonAllTargets = all; p.IsForEnemy = sm.isForEnemy; p.CreateAtPos = sm.createAtPos; p.MoveToPos = sm.moveToPos;
            p.Rounds = lg.furtherMultiplier > 0 ? lg.furtherMultiplier : 1; p.FurtherMultiplier = lg.furtherMultiplier;
            p.PlayersAffected = lg.playersAffected; p.ChanceOfHappening = ch; p.TargetShapeKind = tk;
            // 休眠残键只记录（⛔ 不施加）
            p.DormantDamageMin = lg.damage != null ? lg.damage.minDamage : 0;
            p.DormantBuffType = lg.buff != null ? lg.buff.buffType : 0;
            p.DormantBuffTrait = lg.buff != null ? lg.buff.trait : 0;
            p.DormantBuffTraitValue = lg.buff != null ? lg.buff.traitValue : 0;
            p.DormantHealMin = lg.heal != null ? lg.heal.minValue : 0;
            p.DormantHandBuff = !AtomRowComposerHandBuffNeutral(lg.handBuff) ? 1 : 0;
            p.DormantManaBuff = !PilotTruthManaNeutral(lg.manaBuff) ? 1 : 0;
            return null;
        }

        /// <summary>ca3 doOnlyVfx 休眠空效果行封闭形：chosenAbility==3 ∧ targetCriteria/multiplier 严格中性（原版前导求值零 RNG）∧ chance∈{0,100} ∧ fm≥0 ∧ pa∈{0,10,20} ∧ check==0。返回 null=收。</summary>
        static string LineASummonVariantVfxClosedWhy(CardAbilitiesTruth.LogicDto lg)
        {
            if (lg == null) return "logic=null";
            if (lg.chosenAbility != LineASummonVariantCaVfx) return "chosenAbility=" + lg.chosenAbility + "≠3 doOnlyVfx";
            if (!AtomRowComposerCriteriaStrictNeutral(lg.targetCriteria)) return "ca3 行 targetCriteria 非严格中性（原版 return 前仍 GetTargets，随机裁剪未建模）";
            if (!AtomRowComposerCriteriaStrictNeutral(lg.multiplier)) return "ca3 行 multiplier 非严格中性（前导 local_178 目标求值未建模）";
            int ch = lg.chanceOfHappening;
            if (ch != 0 && ch != 100) return "ca3 行 chanceOfHappening=" + ch + "（概率掷骰未建模）";
            if (lg.furtherMultiplier < 0) return "ca3 行 furtherMultiplier=" + lg.furtherMultiplier + "<0";
            if (lg.checkIfCasterInPlay != 0) return "ca3 行 checkIfCasterInPlay=" + lg.checkIfCasterInPlay + "≠0";
            if (lg.playersAffected != 0 && lg.playersAffected != 10 && lg.playersAffected != 20) return "ca3 行 playersAffected=" + lg.playersAffected + "∉{0,10,20}";
            return null;
        }

        static bool LineASummonVariantTruthHasCa70(CardAbilitiesTruth.CardDto tc)
        {
            if (tc == null || tc.abilities == null) return false;
            for (int ai = 0; ai < tc.abilities.Length; ai++)
            {
                var ab = tc.abilities[ai];
                if (ab == null || ab.logic == null) continue;
                for (int li = 0; li < ab.logic.Length; li++) if (ab.logic[li] != null && ab.logic[li].chosenAbility == LineASummonVariantCaSummon) return true;
            }
            return false;
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  非单位目标适配器 · linea_ca70_summon_fixed（ca70 确定模板行的休眠目标行；Resolve 不调 ResolveUnitTargets ⇒ 0 RNG）
        //    注册在 LineA 槽列尾（内置 ta30_chosen 之后、线 B/C 之前）。只认 chosenAbility==70 ∧ 固定模板 ∧ 休眠目标 ∈ {严格中性, 纯ta120}。
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        internal sealed class LineACa70SummonFixedAdapter : AtomRowTargetAdapter
        {
            internal static readonly LineACa70SummonFixedAdapter Instance = new LineACa70SummonFixedAdapter();
            LineACa70SummonFixedAdapter() { }

            internal override string Shape { get { return LineASummonVariantShapeCa70; } }
            internal override AtomRowTargetSubject Subject { get { return AtomRowTargetSubject.Player; } }

            internal override bool TryClassify(CardAbilitiesTruth.CardDto tc, int abilityIndex, int logicIndex, CardAbilitiesTruth.LogicDto lg, out AtomRowTargetSpec spec, out string why)
            {
                spec = null; why = null;
                string dw;
                if (!LineASummonVariantIsFixedTemplate(lg, out dw)) { why = dw; return false; }
                int tk = LineASummonVariantDormantTargetKind(lg.targetCriteria);
                if (tk < 0) { why = "targetCriteria 非零 RNG 风险休眠形（只收严格中性或纯 ta120）"; return false; }
                var c = lg.targetCriteria;
                spec = new AtomRowTargetSpec { Shape = LineASummonVariantShapeCa70, Ta = c != null ? c.targetsAffected : 0, Subject = AtomRowTargetSubject.Player, Criteria = c };
                return true;
            }

            internal override AtomRowTargetResolution Resolve(AtomRowTargetResolveContext rc)
            {
                // 固定模板支 GetCardToSummon 不消费目标表；前导 GetTargets 对中性/纯ta120 零随机。直接 Ok+空表（不调 ResolveUnitTargets）。
                return new AtomRowTargetResolution { Status = TargetStatus.Ok, Targets = new List<UnitState>() };
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  非单位目标适配器 · linea_ca3_vfx_neutral（仅召唤变体卡内的 ca3 中性空效果行；Subject=None）
        //    只在同卡 truth 含 ca70 行时认领，避免改变其它 ca3 卡（SAU47/SW49/…）的旧 B14/旧路归属。
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        internal sealed class LineACa3VfxNeutralAdapter : AtomRowTargetAdapter
        {
            internal static readonly LineACa3VfxNeutralAdapter Instance = new LineACa3VfxNeutralAdapter();
            LineACa3VfxNeutralAdapter() { }

            internal override string Shape { get { return LineASummonVariantShapeCa3Vfx; } }
            internal override AtomRowTargetSubject Subject { get { return AtomRowTargetSubject.None; } }

            internal override bool TryClassify(CardAbilitiesTruth.CardDto tc, int abilityIndex, int logicIndex, CardAbilitiesTruth.LogicDto lg, out AtomRowTargetSpec spec, out string why)
            {
                spec = null; why = null;
                if (lg == null || lg.chosenAbility != LineASummonVariantCaVfx) return false;
                if (!LineASummonVariantTruthHasCa70(tc)) { why = "同卡 truth 无 ca70 行（ca3 归既有 B14/旧路）"; return false; }
                string w = LineASummonVariantVfxClosedWhy(lg);
                if (w != null) { why = w; return false; }
                var c = lg.targetCriteria;
                spec = new AtomRowTargetSpec { Shape = LineASummonVariantShapeCa3Vfx, Ta = c != null ? c.targetsAffected : 0, Subject = AtomRowTargetSubject.None, Criteria = c };
                return true;
            }

            internal override AtomRowTargetResolution Resolve(AtomRowTargetResolveContext rc)
            {
                return new AtomRowTargetResolution { Status = TargetStatus.Ok, Targets = new List<UnitState>() };
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  线 A 原子 · SummonFixed（ca70 summonUnit 固定模板确定召唤 → B115 唯一行原语 RunSummonUnitRowOfEnchantment）
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        internal sealed class LineASummonFixedHandler : AtomRowHandler
        {
            internal static readonly LineASummonFixedHandler Instance = new LineASummonFixedHandler();
            LineASummonFixedHandler() { }

            internal override string Kind { get { return LineASummonVariantKindSummonFixed; } }
            internal override TargetPayloadRole TargetRole { get { return TargetPayloadRole.Other; } }

            internal override AtomRowDecodeOutcome TryDecodeRow(AtomRowDecodeContext dc, AtomRowComposerRowPlan row, out string why)
            {
                why = null;
                var lg = row != null ? row.Logic : null;
                if (lg == null || lg.chosenAbility != LineASummonVariantCaSummon) return AtomRowDecodeOutcome.NotMine;
                var t = dc != null ? dc.Target : null;
                bool ourShape = t != null && t.Subject == AtomRowTargetSubject.Player && string.Equals(t.Shape, LineASummonVariantShapeCa70, StringComparison.Ordinal);
                if (!ourShape)
                {
                    // 非本模块适配器给出的目标形（如 ta30_chosen/线 B 动态形状）⇒ 不认领该 ca70 行；内核无其它 handler 认 ca70 ⇒ 整卡静默回落。
                    why = "LineA.SummonFixed ca70 固定模板只收本模块非单位行(" + LineASummonVariantShapeCa70 + ")（当前 " + (t != null ? t.Subject + "/" + t.Shape + "/ta" + t.Ta : "null") + "）";
                    return AtomRowDecodeOutcome.NotMine;
                }
                var p = new LineASummonFixedPayload();
                string w = LineASummonVariantSummonDecode(lg, p);
                if (w != null) { why = "LineA.SummonFixed " + w; return AtomRowDecodeOutcome.Rejected; }
                row.Payload = p;
                return AtomRowDecodeOutcome.Accepted;
            }

            /// <summary>行级投影：ca70 不是 ca20 固定治疗读点 ⇒ 运行期 abilityHeal(ai,li) 必须为空。</summary>
            internal override string RuntimeProjectionWhy(AtomRowProjectionContext pc)
            {
                return AtomBuiltinRuntimeRowHealColumnWhy(pc != null ? pc.Card : null, pc != null ? pc.Truth : null, pc != null ? pc.AbilityIndex : -1, pc != null ? pc.LogicIndex : -1);
            }

            internal override int ExecuteRow(AtomRowExecuteContext ec)
            {
                var p = ec != null && ec.Step != null ? ec.Step.Payload as LineASummonFixedPayload : null;
                if (p == null || ec.Ctx == null || ec.Card == null) return 0;
                var ctx = ec.Ctx; int owner = ec.Owner; string by = ec.By ?? "LineA.SummonFixed";
                _lineSummonVariantSummonRows++;
                if (ctx.Players == null || owner < 0 || owner > 1 || owner >= ctx.Players.Length || ctx.Players[owner] == null)
                {
                    ctx.Log((by) + "：LineA.SummonFixed 上下文缺玩家座位 ⇒ 不召唤（零状态）");
                    return 0;
                }
                // B115 行原语要求非空 carrier；ca70 支①②不读它（同 CreateFixed/D2b 先例借本座督军作非空句柄）。极早无督军夹具 ⇒ 空转（零召唤）。
                var carrier = ctx.Players[owner].Warlord;
                if (carrier == null)
                {
                    ctx.Log((by) + "：LineA.SummonFixed 无本座督军句柄（极早夹具）⇒ 不召唤（零状态）");
                    return 0;
                }
                int total = 0, roundsDone = 0;
                for (int r = 0; r < p.Rounds; r++)
                {
                    _lineSummonVariantRounds++;
                    roundsDone++;
                    // 唯一原语：B115 RunSummonUnitRowOfEnchantment。外层按轮展开（Fm=0），每轮恰一次 GetCardToSummon + 逐张 DeployFree（DeploySource.Summon 新实例）。
                    var spec = new CardDef.TriggerAbilityIndexSpec
                    {
                        Ab = ec.Step.AbilityIndex, Lg = ec.Step.LogicIndex,
                        Trigger = ec.Binding != null ? ec.Binding.Trigger : 0, TriggerValue = ec.Binding != null ? ec.Binding.TriggerValue : 0,
                        Ca = LineASummonVariantCaSummon, Pa = p.PlayersAffected, Fm = 0, Mult = 0, Ta = -1,
                    };
                    string roundBy = by + "·round" + r;
                    int got = RunSummonUnitRowOfEnchantment(ctx, owner, carrier, ec.Card, spec, null, null, roundBy);
                    total += got;
                }
                _lineSummonVariantSummoned += total;
                ctx.Log(by + "：ca70 summonUnit（LineA.SummonFixed · " + (p.TemplateCount == 1 ? "单模板" : "固定列表" + p.TemplateCount + "张原序全给") + " [" + string.Join(",", p.TemplateIds) + "]"
                    + " · all=" + p.SummonAllTargets + " · isForEnemy=" + p.IsForEnemy + " → " + (p.IsForEnemy != 0 ? "敌方" : "己方") + "侧 · createAtPos=" + p.CreateAtPos + " · moveToPos=" + p.MoveToPos + " 休眠(不读)"
                    + " · " + roundsDone + " 轮（multiplier 中性基准1 × fm=" + p.FurtherMultiplier + "；单模板 GetRandomInt(0,1) 不耗游标 / 固定列表不掷骰） · pa=" + p.PlayersAffected + " 仅休眠 · 休眠目标型=" + (p.TargetShapeKind == 1 ? "纯ta120" : "严格中性")
                    + " · 同行休眠残键 dormantDamage " + p.DormantDamageMin + " / dormantBuff bt" + p.DormantBuffType + " trait" + p.DormantBuffTrait + " tv" + p.DormantBuffTraitValue + " / dormantHeal " + p.DormantHealMin + " / handBuff " + p.DormantHandBuff + " / manaBuff " + p.DormantManaBuff + " 只入闸/投影、⛔不施加；buffEffect/damage/heal 在 ca70 支不读)"
                    + " ⇒ 唯一原语 RunSummonUnitRowOfEnchantment（B115）本轮起累计实际落地 " + total + " 个新单位；计数[" + LineASummonVariantCountersText() + "]");
                return total;
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  线 A 原子 · VfxOnly（ca3 doOnlyVfx 中性空效果；只随召唤变体卡出现；规则层 no-op）
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        internal sealed class LineAVfxOnlyHandler : AtomRowHandler
        {
            internal static readonly LineAVfxOnlyHandler Instance = new LineAVfxOnlyHandler();
            LineAVfxOnlyHandler() { }

            internal override string Kind { get { return LineASummonVariantKindVfxOnly; } }
            internal override TargetPayloadRole TargetRole { get { return TargetPayloadRole.Other; } }

            internal override AtomRowDecodeOutcome TryDecodeRow(AtomRowDecodeContext dc, AtomRowComposerRowPlan row, out string why)
            {
                why = null;
                var lg = row != null ? row.Logic : null;
                if (lg == null || lg.chosenAbility != LineASummonVariantCaVfx) return AtomRowDecodeOutcome.NotMine;
                var t = dc != null ? dc.Target : null;
                bool ourShape = t != null && string.Equals(t.Shape, LineASummonVariantShapeCa3Vfx, StringComparison.Ordinal);
                if (!ourShape) { why = "LineA.VfxOnly 只收本模块 ca3 中性行(" + LineASummonVariantShapeCa3Vfx + ")（当前 " + (t != null ? t.Subject + "/" + t.Shape : "null") + "）"; return AtomRowDecodeOutcome.NotMine; }
                string w = LineASummonVariantVfxClosedWhy(lg);
                if (w != null) { why = "LineA.VfxOnly " + w; return AtomRowDecodeOutcome.Rejected; }
                var sm = lg.summon;
                row.Payload = new LineAVfxOnlyPayload
                {
                    PlayersAffected = lg.playersAffected, FurtherMultiplier = lg.furtherMultiplier,
                    DormantSummonCount = sm != null && sm.unitsToSummon != null ? sm.unitsToSummon.Length : 0,
                    DormantBuffType = lg.buff != null ? lg.buff.buffType : 0,
                    DormantDamageMin = lg.damage != null ? lg.damage.minDamage : 0,
                };
                return AtomRowDecodeOutcome.Accepted;
            }

            internal override string RuntimeProjectionWhy(AtomRowProjectionContext pc)
            {
                return AtomBuiltinRuntimeRowHealColumnWhy(pc != null ? pc.Card : null, pc != null ? pc.Truth : null, pc != null ? pc.AbilityIndex : -1, pc != null ? pc.LogicIndex : -1);
            }

            internal override int ExecuteRow(AtomRowExecuteContext ec)
            {
                var p = ec != null && ec.Step != null ? ec.Step.Payload as LineAVfxOnlyPayload : null;
                if (p == null || ec.Ctx == null) return 0;
                _lineSummonVariantVfxRows++;
                ec.Ctx.Log((ec.By ?? "LineA.VfxOnly") + "：ca3 doOnlyVfx（LineA.VfxOnly · targetCriteria/multiplier 严格中性 ⇒ 前导 GetTargets 零随机 · 原版 PlayAbility.c:1456-1458 只写日志 return）⇒ 规则层 no-op，不召唤/不伤害/不加 buff/不掷骰；同行休眠残键 summon×" + p.DormantSummonCount + " / buff bt" + p.DormantBuffType + " / damage " + p.DormantDamageMin + " 只入闸、⛔不施加（既有 B14 同口径）；计数[" + LineASummonVariantCountersText() + "]");
                return 0;
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  入口帧 · linea_summon_variant_tactic（Order=44；普通打出 trigger0 战术；整卡全部行 ∈ {ca70 SummonFixed, ca3 VfxOnly 中性}）
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        internal sealed class LineASummonVariantTacticFrame : AtomRowEntryFrame
        {
            internal static readonly LineASummonVariantTacticFrame Instance = new LineASummonVariantTacticFrame();
            LineASummonVariantTacticFrame() { }

            internal override string FrameKey { get { return LineASummonVariantFrameTactic; } }
            internal override int Order { get { return LineASummonVariantOrder; } }
            internal override int TriggerKind { get { return 0; } }
            internal override bool RequiresPayment { get { return false; } }

            /// <summary>资格快速门：truth 是战术且至少含一条 chosenAbility=70 行才进入本帧；其它卡不参与、不覆盖内核诊断 why。</summary>
            internal override bool IsEligible(CardDef card, CardAbilitiesTruth.CardDto tc)
            {
                return card != null && tc != null && tc.cardType == 20 && LineASummonVariantIsOrdinaryTactic(card) && LineASummonVariantTruthHasCa70(tc);
            }

            internal override bool TryDecodeTruth(CardDef card, CardAbilitiesTruth.CardDto tc, out AtomRowComposerPlan plan, out string why)
            {
                plan = null; why = null;
                if (card == null || string.IsNullOrEmpty(card.Id)) { why = "card 为空"; return false; }
                if (tc == null) { why = "truth 为空"; return false; }
                if (tc.cardType != 20) { why = "cardType=" + tc.cardType + "≠20(Tactic)"; return false; }
                if (!LineASummonVariantIsOrdinaryTactic(card)) { why = "runtime Type=" + (card.Type ?? "null") + "≠tactic（defence 卡等归各自轨道，不属普通战术正文）"; return false; }
                if (tc.hasActiveAbility != 0 || tc.hasAlternativeAbility != 0) { why = "hasActiveAbility/hasAlternativeAbility 非零"; return false; }
                if (tc.keyword != 0) { why = "keyword=" + tc.keyword + "≠0"; return false; }
                if (tc.targeted != 0 && tc.targeted != 1) { why = "targeted=" + tc.targeted + "∉{0,1}"; return false; }
                if (tc.maxTargets != 0) { why = "maxTargets=" + tc.maxTargets + "≠0"; return false; }
                string tw = LineASummonVariantCardTraitsWhy(tc);
                if (tw != null) { why = tw; return false; }
                var abils = tc.abilities;
                if (abils == null || abils.Length < 1) { why = "整卡 abilities 为空"; return false; }
                bool anyCa70 = false; int totalRows = 0;
                for (int ai = 0; ai < abils.Length; ai++)
                {
                    var ab = abils[ai];
                    if (ab == null) { why = "abilities[" + ai + "] 为 null"; return false; }
                    if (ab.trigger != 0 || ab.triggerValue != 0 || ab.priority != 0 || ab.abilityContext != 0 || ab.randomAbilityChoice != 0)
                    { why = "abilities[" + ai + "] 头 trigger/triggerValue/priority/abilityContext/randomAbilityChoice 非全零（只收全部 ability 均普通打出 trigger0 的战术；付费/反应/后续兄弟行交旧路）"; return false; }
                    if (!AtomRowComposerCriteriaStrictNeutral(ab.targetCriteria) || !AtomRowComposerCriteriaStrictNeutral(ab.actingCardCriteria) || !AtomRowComposerCriteriaStrictNeutral(ab.boardCriteria) || !AtomRowComposerCriteriaStrictNeutral(ab.multiCountCriteria))
                    { why = "abilities[" + ai + "] ability 级 target/acting/board/multiCount 闸非严格中性（动态闸未建模）"; return false; }
                    var lgs = ab.logic;
                    if (lgs == null || lgs.Length < 1) { why = "abilities[" + ai + "].logic 为空"; return false; }
                    for (int li = 0; li < lgs.Length; li++)
                    {
                        var lg = lgs[li];
                        if (lg == null) { why = "abilities[" + ai + "].logic[" + li + "] 为 null"; return false; }
                        if (lg.chosenAbility == LineASummonVariantCaVfx) { string vw = LineASummonVariantVfxClosedWhy(lg); if (vw != null) { why = "abilities[" + ai + "].logic[" + li + "] " + vw; return false; } }
                        else if (lg.chosenAbility == LineASummonVariantCaSummon) anyCa70 = true;
                        else { why = "abilities[" + ai + "].logic[" + li + "].chosenAbility=" + lg.chosenAbility + "∉{70 summonUnit, 3 doOnlyVfx 中性}（本帧只收纯召唤变体整卡；buff/伤害/ca75/ca77 等兄弟行交旧路）"; return false; }
                        totalRows++;
                    }
                }
                if (!anyCa70) { why = "无 ca70 summonUnit 行"; return false; }
                string cid = tc.id ?? "?";
                string display = string.IsNullOrEmpty(tc.name) ? cid : tc.name;
                var steps = new List<AtomRowComposerRowPlan>(totalRows);
                for (int ai = 0; ai < abils.Length; ai++)
                {
                    List<AtomRowComposerRowPlan> part;
                    string dw;
                    if (!AtomComposerDecodeRowList(card, tc, ai, cid, display, out part, out dw) || part == null) { why = "abilities[" + ai + "] " + (dw ?? "行列表解码失败"); return false; }
                    steps.AddRange(part);
                }
                if (steps.Count != totalRows) { why = "内部 steps 数≠truth 行数"; return false; }
                int nSummon = 0, nVfx = 0;
                for (int i = 0; i < steps.Count; i++)
                {
                    var st = steps[i];
                    if (st == null || st.Target == null || st.Payload == null) { why = "内部 steps[" + i + "] 缺目标规格/载荷"; return false; }
                    bool isSummon = string.Equals(st.Kind, LineASummonVariantKindSummonFixed, StringComparison.Ordinal);
                    bool isVfx = string.Equals(st.Kind, LineASummonVariantKindVfxOnly, StringComparison.Ordinal);
                    if (!isSummon && !isVfx) { why = "内部 steps[" + i + "] 未被 SummonFixed/VfxOnly 认领（kind=" + st.Kind + "）"; return false; }
                    if (isSummon) nSummon++; else nVfx++;
                }
                if (nSummon < 1) { why = "内部 steps 无 LineA.SummonFixed 行"; return false; }
                string cardName = string.IsNullOrEmpty(card.Name) ? (string.IsNullOrEmpty(tc.name) ? card.Id : tc.name) : card.Name;
                plan = new AtomRowComposerPlan
                {
                    CardId = card.Id, Name = cardName, Lane = AtomLaneRowComposer, FrameKey = FrameKey, Frame = this, Steps = steps, Truth = tc,
                    Binding = new AtomRowEntryBinding
                    {
                        Trigger = 0, TriggerValue = 0, AbilityIndex = 0, RequiresPayment = false, PaymentAmount = 0,
                        Caster = AtomRowActorSource.OwnerSeat, ThisCard = AtomRowActorSource.None, ActingCard = AtomRowActorSource.None,
                    },
                };
                return true;
            }

            static bool LineASummonVariantIsCardLevelMetadata(CardDef.ConditionSpec c)
            {
                if (c == null) return false;
                if (AtomRowComposerIsScoringMetadata(c)) return true;
                if (c.Ability != -3) return false;
                return string.Equals(c.Role, "cardtarget", StringComparison.Ordinal) || string.Equals(c.Role, "nontarget", StringComparison.Ordinal);
            }

            internal override string RuntimeProjectionWhy(CardDef card, CardAbilitiesTruth.CardDto tc, AtomRowComposerPlan plan)
            {
                if (card == null || tc == null || tc.abilities == null || plan == null || plan.Steps == null) return "内部 truth/steps 为空";
                var steps = plan.Steps;
                if (tc.abilities.Length < 1) return "内部 truth/steps 为空（本帧要求 abilities≥1）";
                int totalRows = 0;
                for (int ai = 0; ai < tc.abilities.Length; ai++) { var ab0 = tc.abilities[ai]; if (ab0 == null || ab0.logic == null) return "truth abilities[" + ai + "] 结构异常"; totalRows += ab0.logic.Length; }
                if (steps.Count != totalRows) return "内部 steps 数≠truth 行数";
                // ① 卡级：卡种 / 目标旗 / 静态 trait 与 truth 逐项相等（允许的 trait 只有空或 [ephemeral(5) 0]，仍以 truth 为准逐项比）。
                if (card.CardType != 20 || card.IsUnit) return "runtime 卡种 cardType=" + card.CardType + " isUnit=" + card.IsUnit + " 与 truth 20/tactic 不一致";
                if (!LineASummonVariantIsOrdinaryTactic(card)) return "runtime Type=" + (card.Type ?? "null") + "≠tactic（defence 卡不归本帧）";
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
                // ② TriggerAbilityIndices 整卡逐行 = truth 全部 (Ab:Lg:Trigger:TriggerValue:Ca:Pa)
                var all = card.TriggerAbilityIndices;
                if (all == null) return "runtime TriggerAbilityIndices 未知（旧表）";
                var expIdx = new List<string>(8);
                for (int ai = 0; ai < tc.abilities.Length; ai++)
                {
                    var ab0 = tc.abilities[ai];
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
                // ③ TriggerAbilityRowsOf(0) = truth 全部 trigger0 行（本帧全部 ability 均 trigger0）
                var rows = card.TriggerAbilityRowsOf(0);
                if (rows == null || rows.Length != expIdx.Count) return "runtime TriggerAbilityRowsOf(0) 行数=" + (rows == null ? "null" : rows.Length.ToString()) + "≠truth " + expIdx.Count;
                for (int i = 0; i < expIdx.Count; i++)
                {
                    var rr = rows[i];
                    if (rr == null) return "runtime TriggerAbilityRowsOf(0)[" + i + "] 为空";
                    string rsig = rr.Ab + ":" + rr.Lg + ":" + rr.Trigger + ":" + rr.TriggerValue + ":" + rr.Ca + ":" + rr.Pa;
                    if (!string.Equals(rsig, expIdx[i], StringComparison.Ordinal)) return "runtime TriggerAbilityRowsOf(0)[" + i + "]=" + rsig + "≠truth " + expIdx[i];
                }
                // ④ 36 格逐行 + damage/heal/mana 逐行（含 truth 之外不得多出行）；逐行钩交 handler/适配器。
                if (!card.AbilityTargetCriteriaVersioned) return "runtime abilityTargetCriteria 未知（旧表）";
                if (!card.HasAbilityDamage || !card.HasAbilityHeal || !card.HasAbilityManaBuff || !card.HasAbilitySummon) return "runtime 载荷列未知（旧表）";
                for (int ai = 0; ai <= tc.abilities.Length; ai++)
                {
                    for (int li = 0; li < 8; li++)
                    {
                        bool truthHas = ai < tc.abilities.Length && tc.abilities[ai] != null && tc.abilities[ai].logic != null && li < tc.abilities[ai].logic.Length && tc.abilities[ai].logic[li] != null;
                        var cs = card.AbilityTargetCriteriaAt(ai, li);
                        if (!truthHas)
                        {
                            if (cs != null) return "runtime 多出 abilityTargetCriteria(" + ai + "," + li + ")（truth 无此行）";
                            var rd0 = card.AbilityDamageAt(ai, li);
                            if (rd0 != null) return "runtime 多出 abilityDamage(" + ai + "," + li + ")（truth 无此行）";
                            var rh0 = card.AbilityHealAt(ai, li);
                            if (rh0 != null) return "runtime abilityHeal(" + ai + "," + li + ") 非空（truth 该行非 ca20 固定治疗读点）";
                            if (card.AbilityManaBuffAt(ai, li) != null) return "runtime abilityMana(" + ai + "," + li + ") 非空（truth 无能量载荷）";
                            continue;
                        }
                        string cw = AtomCodex145RuntimeCriteriaWhy(cs, tc.abilities[ai].logic[li].targetCriteria, ai, li);
                        if (cw != null) return cw;
                        var rd = card.AbilityDamageAt(ai, li);
                        var lgD = tc.abilities[ai].logic[li];
                        var d = lgD.damage;
                        int emin = d != null ? d.minDamage : 0, emax = d != null ? d.maxDamage : 0, etype = d != null ? d.damageType : 0, evo = d != null ? d.valueOptions : 0;
                        if (rd == null || rd.Ab != ai || rd.Lg != li || rd.Min != emin || rd.Max != emax || rd.Type != etype || rd.ValueOptions != evo)
                            return "runtime abilityDamage(" + ai + "," + li + ") 与 truth 投影不一致";
                        var st = AtomBuiltinFrameFindStep(steps, ai, li);
                        if (st == null || st.Handler == null) return "runtime 行(" + ai + "," + li + ") 无已绑定原子 handler";
                        var pc = new AtomRowProjectionContext { Card = card, Truth = tc, Plan = plan, Step = st, AbilityIndex = ai, LogicIndex = li };
                        string hp = st.Handler.RuntimeProjectionWhy(pc);
                        if (hp != null) return hp;
                        if (st.TargetAdapter != null) { string ap = st.TargetAdapter.RuntimeProjectionWhy(pc); if (ap != null) return ap; }
                        string mp = st.Handler.RuntimeManaProjectionWhy(pc);
                        if (mp != null) return mp;
                    }
                }
                // ⑤ abilityBuffs 旁表（内置 AddStats 等整卡钩）：truth 每行非中性 buff 运行期恰一行逐格相等；休眠残键只投影不施加。
                string bw = AtomComposerRunCardProjectionHooks(card, tc, plan);
                if (bw != null) return bw;
                // ⑥ 逐行 summon 投影：truth 每行（含 ca3 死载荷）运行期 abilitySummon 逐格相同；中性占位/真实名单都只入闸。
                for (int ai = 0; ai < tc.abilities.Length; ai++)
                {
                    var ab2 = tc.abilities[ai];
                    for (int li = 0; li < ab2.logic.Length; li++)
                    {
                        string sw = AtomSingleAddTraitRuntimeSummonWhy(card.AbilitySummonAt(ai, li), ab2.logic[li].summon, ai, li);
                        if (sw != null) return "v23 " + sw;
                    }
                }
                // ⑦ 闸列 / 条件：abilityActingCriteria & abilityLevelCriteria 必须为空；unitConditions 只放行卡级只读元数据 + role=target 投影行（与 truth 逐行双向核）。
                if (!card.AbilityActingCriteriaVersioned || card.AbilityActingCriteriaRowCount != 0 || card.AbilityActingCriteriaAt(0) != null) return "runtime abilityActingCriteria 非空/未知";
                if (!card.AbilityLevelCriteriaVersioned || card.AbilityLevelCriteriaRowCount != 0 || card.AbilityLevelCriteriaAt(0) != null) return "runtime abilityLevelCriteria 非空/未知";
                if (!card.ConditionsVersioned || card.Conditions == null) return "runtime unitConditions 未知/空引用";
                var targetCondRows = new List<CardDef.ConditionSpec>();
                for (int i = 0; i < card.Conditions.Count; i++)
                {
                    var cnd = card.Conditions[i];
                    if (cnd == null) return "runtime unitConditions[" + i + "] 为空";
                    if (LineASummonVariantIsCardLevelMetadata(cnd)) continue;
                    if (string.Equals(cnd.Role, "target", StringComparison.Ordinal)) { targetCondRows.Add(cnd); continue; }
                    return "runtime unitConditions[" + i + "] 非只读卡级元数据行（ability=" + cnd.Ability + " logic=" + cnd.Logic + " role=" + (cnd.Role ?? "null") + " cond=" + cnd.Condition + "）⇒ 疑执行闸漂移";
                }
                string tcw = AtomRowComposerRuntimeTargetConditionsWhy(tc, targetCondRows);
                if (tcw != null) return tcw;
                return null;
            }

            internal override bool PreExecutionGuard(AtomRowExecutionRequest req, AtomRowComposerPlan plan)
            {
                if (req == null || req.Ctx == null || plan == null) return false;
                var chosen = req.Chosen;
                if (chosen != null && chosen.Has(KeywordTable.Synapse))
                {
                    req.Ctx.Log("原子引擎[" + AtomRowComposerName + "]·" + plan.CardId + "：chosen 带突触（Synapse）⇒ ca70 召唤变体整卡不认领、让回旧复读路（零计数、零状态）");
                    return false;
                }
                return true;
            }
        }

        /// <summary>普通战术正文范围门：运行期 CardDef.Type 必须是 "tactic"。truth cardType=20 也涵盖 defence 卡（AM60/GOF49/TAU64：runtime type=defence/subtype Defence/spellType210），它们走防御轨道，不归本帧（Δ0 根因）。</summary>
        internal static bool LineASummonVariantIsOrdinaryTactic(CardDef card)
        {
            return card != null && string.Equals(card.Type ?? "", "tactic", StringComparison.Ordinal);
        }

        /// <summary>本帧允许的卡级 cardTraits：空表，或恰一项 ephemeral(5, value 0)（Path of Command / Path of the Warrior 自带）；其它静态特性列出一律不认领。</summary>
        internal static string LineASummonVariantCardTraitsWhy(CardAbilitiesTruth.CardDto tc)
        {
            var tr = tc != null ? tc.cardTraits : null;
            if (tr == null || tr.Length == 0) return null;
            if (tr.Length == 1 && tr[0] != null && tr[0]._trait == LineASummonVariantTraitEphemeral && tr[0]._traitValue == 0) return null;
            return "卡级 cardTraits 不在本帧封闭形 {空, [ephemeral(5) value0]}（条数=" + tr.Length + "）";
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  ForTest 只读/合成诊断口（仅供 B553；⛔ 生产侧别调；不改旧计数含义）
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        static string LineASummonFixedDecodeText(LineASummonFixedPayload p)
        {
            return "Accepted|templates=" + string.Join("+", p.TemplateIds) + ";n=" + p.TemplateCount + ";all=" + p.SummonAllTargets + ";enemy=" + p.IsForEnemy + ";cap=" + p.CreateAtPos + ";move=" + p.MoveToPos
                + ";rounds=" + p.Rounds + ";fm=" + p.FurtherMultiplier + ";pa=" + p.PlayersAffected + ";chance=" + p.ChanceOfHappening + ";targetKind=" + p.TargetShapeKind
                + ";dormantDamage=" + p.DormantDamageMin + ";dormantBuffType=" + p.DormantBuffType + ";dormantBuffTrait=" + p.DormantBuffTrait + ";dormantBuffTraitValue=" + p.DormantBuffTraitValue
                + ";dormantHeal=" + p.DormantHealMin + ";dormantHandBuff=" + p.DormantHandBuff + ";dormantManaBuff=" + p.DormantManaBuff;
        }

        /// <summary>合成/真读 ca70 DTO 只读解码（同一 adapter.TryClassify(synthetic tc null) + 同一 handler.TryDecodeRow）。返回 NotMine / Rejected / Accepted|…；零计数零状态。</summary>
        /// <summary>ForTest（Unity Editor 断言程序集访问 internal 适配器的公开只读转交）：ca3 Vfx 中性适配器对指定 truth 行的归类结果。零写零 RNG。</summary>
        public static bool LineACa3VfxNeutralClassifyForTest(string cardId, int abilityIndex, int logicIndex, out string shape, out string subject, out string why)
        {
            shape = null; subject = null; why = null;
            var tc = CardAbilitiesTruth.Find(cardId); if (tc == null || tc.abilities == null || abilityIndex < 0 || abilityIndex >= tc.abilities.Length) return false;
            var ab = tc.abilities[abilityIndex]; if (ab == null || ab.logic == null || logicIndex < 0 || logicIndex >= ab.logic.Length) return false;
            AtomRowTargetSpec spec;
            bool claimed = LineACa3VfxNeutralAdapter.Instance.TryClassify(tc, abilityIndex, logicIndex, ab.logic[logicIndex], out spec, out why);
            if (spec != null) { shape = spec.Shape; subject = spec.Subject.ToString(); }
            return claimed;
        }

        public static string StructuredAtomRowComposerSummonFixedDecodeForTest(CardAbilitiesTruth.LogicDto lg, out string why)
        {
            why = null;
            AtomComposerEnsureKernel();
            if (lg == null) { why = "logic=null"; return "NotMine"; }
            var row = new AtomRowComposerRowPlan { AbilityIndex = 0, LogicIndex = 0, Ca = lg.chosenAbility, Logic = lg, Modifiers = AtomRowModifiers.FromLogic(lg) };
            AtomRowTargetSpec spec = null; string aw;
            if (!LineACa70SummonFixedAdapter.Instance.TryClassify(null, 0, 0, lg, out spec, out aw)) { why = aw; return "NotMine"; }
            var dc = new AtomRowDecodeContext { Card = null, Truth = null, Ability = null, AbilityIndex = 0, LogicIndex = 0, CardId = "B553_SYNTH", DisplayName = "B553_SYNTH", Target = spec };
            AtomRowDecodeOutcome oc = LineASummonFixedHandler.Instance.TryDecodeRow(dc, row, out why);
            if (oc == AtomRowDecodeOutcome.NotMine) return "NotMine";
            if (oc == AtomRowDecodeOutcome.Rejected) return "Rejected";
            return LineASummonFixedDecodeText((LineASummonFixedPayload)row.Payload);
        }

        /// <summary>合成/真读 ca3 DTO 只读解码（直接构造本模块 shape 规格；不走 tc 上下文门）。返回 NotMine / Rejected / Accepted|…；零计数零状态。</summary>
        public static string StructuredAtomRowComposerVfxOnlyDecodeForTest(CardAbilitiesTruth.LogicDto lg, out string why)
        {
            why = null;
            AtomComposerEnsureKernel();
            if (lg == null) { why = "logic=null"; return "NotMine"; }
            var row = new AtomRowComposerRowPlan { AbilityIndex = 0, LogicIndex = 0, Ca = lg.chosenAbility, Logic = lg, Modifiers = AtomRowModifiers.FromLogic(lg) };
            var c = lg.targetCriteria;
            var spec = new AtomRowTargetSpec { Shape = LineASummonVariantShapeCa3Vfx, Ta = c != null ? c.targetsAffected : 0, Subject = AtomRowTargetSubject.None, Criteria = c };
            var dc = new AtomRowDecodeContext { Card = null, Truth = null, Ability = null, AbilityIndex = 0, LogicIndex = 0, CardId = "B553_SYNTH", DisplayName = "B553_SYNTH", Target = spec };
            AtomRowDecodeOutcome oc = LineAVfxOnlyHandler.Instance.TryDecodeRow(dc, row, out why);
            if (oc == AtomRowDecodeOutcome.NotMine) return "NotMine";
            if (oc == AtomRowDecodeOutcome.Rejected) return "Rejected";
            var p = (LineAVfxOnlyPayload)row.Payload;
            return "Accepted|dormantSummon=" + p.DormantSummonCount + ";dormantBuffType=" + p.DormantBuffType + ";dormantDamage=" + p.DormantDamageMin + ";pa=" + p.PlayersAffected + ";fm=" + p.FurtherMultiplier;
        }

        static int LineASummonVariantExecRowForTest(BattleContext ctx, int owner, CardDef caster, AtomRowComposerRowPlan row, AtomRowTargetSpec spec, AtomRowTargetAdapter adapter, string byPrefix)
        {
            row.Handler = (AtomRowHandler)(string.Equals(row.Kind, LineASummonVariantKindSummonFixed, StringComparison.Ordinal) ? (AtomRowHandler)LineASummonFixedHandler.Instance : LineAVfxOnlyHandler.Instance);
            row.Target = spec; row.TargetAdapter = adapter;
            var binding = new AtomRowEntryBinding { Trigger = 0, TriggerValue = 0, AbilityIndex = row.AbilityIndex, RequiresPayment = false, PaymentAmount = 0 };
            var ec = new AtomRowExecuteContext
            {
                Ctx = ctx, Owner = owner, Card = caster, Step = row, StepIndex = 0, Targets = new List<UnitState>(), By = byPrefix, ByRoot = "B553合成调用", SourceName = caster.Name ?? caster.Id ?? "?", CastToken = "b553:synth", Binding = binding,
            };
            return row.Handler.ExecuteRow(ec);
        }

        /// <summary>合成 DTO 直调：对合成 ca70 truth 行走同一 adapter/handler/ExecuteRow（B115 唯一原语）。caster 的运行期 AbilitySummons 须与 lg.summon 一致。返回 fired=实际落地单位数；NotMine/Rejected ⇒ 0 + why。只动本原子独立计数。</summary>
        public static int StructuredAtomRowComposerSummonFixedExecuteSyntheticForTest(BattleContext ctx, int owner, CardDef caster, CardAbilitiesTruth.LogicDto lg, out string why)
        {
            why = null;
            if (ctx == null || caster == null) { why = "ctx/caster=null"; return 0; }
            if (lg == null) { why = "logic=null"; return 0; }
            AtomComposerEnsureKernel();
            var row = new AtomRowComposerRowPlan { AbilityIndex = 0, LogicIndex = 0, Ca = lg.chosenAbility, Logic = lg, Modifiers = AtomRowModifiers.FromLogic(lg) };
            AtomRowTargetSpec spec = null; string aw;
            if (!LineACa70SummonFixedAdapter.Instance.TryClassify(null, 0, 0, lg, out spec, out aw)) { why = aw ?? "NotMine"; return 0; }
            var dc = new AtomRowDecodeContext { Card = caster, Truth = null, Ability = null, AbilityIndex = 0, LogicIndex = 0, CardId = caster.Id ?? "B553_SYNTH", DisplayName = caster.Name ?? "B553_SYNTH", Target = spec };
            AtomRowDecodeOutcome oc = LineASummonFixedHandler.Instance.TryDecodeRow(dc, row, out why);
            if (oc != AtomRowDecodeOutcome.Accepted) { if (oc == AtomRowDecodeOutcome.NotMine) why = why ?? "NotMine"; return 0; }
            row.Kind = LineASummonVariantKindSummonFixed;
            return LineASummonVariantExecRowForTest(ctx, owner, caster, row, spec, LineACa70SummonFixedAdapter.Instance, "B553合成DTO·" + (caster.Id ?? "?"));
        }

        /// <summary>合成 DTO 直调 ca3 VFX 中性空效果行（同 handler.ExecuteRow）。返回恒 0（规则层无动作），why=null 表示 Accepted。只动本原子独立计数。</summary>
        public static int StructuredAtomRowComposerVfxOnlyExecuteSyntheticForTest(BattleContext ctx, int owner, CardDef caster, CardAbilitiesTruth.LogicDto lg, out string why)
        {
            why = null;
            if (ctx == null || caster == null) { why = "ctx/caster=null"; return 0; }
            if (lg == null) { why = "logic=null"; return 0; }
            AtomComposerEnsureKernel();
            var row = new AtomRowComposerRowPlan { AbilityIndex = 0, LogicIndex = 0, Ca = lg.chosenAbility, Logic = lg, Modifiers = AtomRowModifiers.FromLogic(lg) };
            string w = LineASummonVariantVfxClosedWhy(lg);
            if (w != null) { why = w; return 0; }
            var c = lg.targetCriteria;
            var spec = new AtomRowTargetSpec { Shape = LineASummonVariantShapeCa3Vfx, Ta = c != null ? c.targetsAffected : 0, Subject = AtomRowTargetSubject.None, Criteria = c };
            row.Kind = LineASummonVariantKindVfxOnly;
            var dc = new AtomRowDecodeContext { Card = caster, Truth = null, Ability = null, AbilityIndex = 0, LogicIndex = 0, CardId = caster.Id ?? "B553_SYNTH", DisplayName = caster.Name ?? "B553_SYNTH", Target = spec };
            AtomRowDecodeOutcome oc = LineAVfxOnlyHandler.Instance.TryDecodeRow(dc, row, out why);
            if (oc != AtomRowDecodeOutcome.Accepted) { if (oc == AtomRowDecodeOutcome.NotMine) why = why ?? "NotMine"; return 0; }
            return LineASummonVariantExecRowForTest(ctx, owner, caster, row, spec, LineACa3VfxNeutralAdapter.Instance, "B553合成VFX·" + (caster.Id ?? "?"));
        }

        /// <summary>真 live truth 行 (ab,lg) 直调同一 adapter/handler/ExecuteRow（不经内核 Dispatch ⇒ 只动本原子独立计数；runs/steps/hits 不动）。仅 ca70 固定模板行。返回 fired=实际落地数。</summary>
        public static int StructuredAtomRowComposerSummonFixedExecuteTruthRowForTest(BattleContext ctx, int owner, CardDef card, int abilityIndex, int logicIndex, out string why)
        {
            why = null;
            if (ctx == null || card == null) { why = "ctx/card=null"; return 0; }
            AtomComposerEnsureKernel();
            var tc = CardAbilitiesTruth.Find(card.Id);
            var lg = tc != null && tc.abilities != null && abilityIndex >= 0 && abilityIndex < tc.abilities.Length && tc.abilities[abilityIndex] != null && tc.abilities[abilityIndex].logic != null && logicIndex >= 0 && logicIndex < tc.abilities[abilityIndex].logic.Length ? tc.abilities[abilityIndex].logic[logicIndex] : null;
            if (lg == null) { why = "truth 行不存在"; return 0; }
            var row = new AtomRowComposerRowPlan { AbilityIndex = abilityIndex, LogicIndex = logicIndex, Ca = lg.chosenAbility, Logic = lg, Modifiers = AtomRowModifiers.FromLogic(lg) };
            AtomRowTargetSpec spec = null; string aw;
            if (!LineACa70SummonFixedAdapter.Instance.TryClassify(tc, abilityIndex, logicIndex, lg, out spec, out aw)) { why = aw ?? "NotMine（非 ca70 固定模板行）"; return 0; }
            var dc = new AtomRowDecodeContext { Card = card, Truth = tc, Ability = tc.abilities[abilityIndex], AbilityIndex = abilityIndex, LogicIndex = logicIndex, CardId = tc.id ?? card.Id, DisplayName = string.IsNullOrEmpty(tc.name) ? card.Id : tc.name, Target = spec };
            AtomRowDecodeOutcome oc = LineASummonFixedHandler.Instance.TryDecodeRow(dc, row, out why);
            if (oc != AtomRowDecodeOutcome.Accepted) { if (oc == AtomRowDecodeOutcome.NotMine) why = "NotMine"; return 0; }
            row.Kind = LineASummonVariantKindSummonFixed;
            return LineASummonVariantExecRowForTest(ctx, owner, card, row, spec, LineACa70SummonFixedAdapter.Instance, "B553真值行·" + card.Id + "·" + abilityIndex + "/" + logicIndex);
        }

        /// <summary>只读整卡诊断：直接问本帧 TryDecodeTruth / RuntimeProjectionWhy（零计数零状态）。返回 "ok: kinds" / "decodeFail: …" / "runtimeDrift: …"。</summary>
        public static string StructuredAtomRowComposerSummonVariantFrameDiagForTest(CardDef card)
        {
            if (card == null || string.IsNullOrEmpty(card.Id)) return "null card";
            var tc = CardAbilitiesTruth.Find(card.Id);
            if (tc == null) return "truth missing";
            AtomComposerEnsureKernel();
            AtomRowComposerPlan p; string why;
            if (!LineASummonVariantTacticFrame.Instance.TryDecodeTruth(card, tc, out p, out why) || p == null) return "decodeFail: " + (why ?? "?");
            var kinds = new List<string>();
            for (int i = 0; i < p.Steps.Count; i++) kinds.Add(p.Steps[i].Kind + "/" + p.Steps[i].TargetShape);
            string rw = LineASummonVariantTacticFrame.Instance.RuntimeProjectionWhy(card, tc, p);
            return rw == null ? "ok: " + string.Join(" ", kinds.ToArray()) : "runtimeDrift: " + rw;
        }
    }
}
