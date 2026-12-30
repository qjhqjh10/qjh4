// StructuredAbility_Mob300.cs — 会话 479 · T10「trigger300 Mob：统一事件/状态快照 + 最同构永久 addStats 小批」
//
// 范围：只接管 **GOF70 Krumpaklaw**（1 行）与 **GOF67 Boss Nob**（1 行），均经 `StructuredMobEvent300.cs` 的快照/闸入参/邻接目标池。
//   · GOF70 Krumpaklaw  truth abilities[0] trigger300 ca40 buffSelf：ta20 self，buffType1 addStats 固定永久 **+2 近战 +1 护甲**（整卡另有 abilities[1] trigger81 Unstable，不归本表管；本卡在 truth 里有 2 条 ability，所以 W1 ScbRow/既有单-ability owner 都不认领）。
//   · GOF67 Boss Nob    truth abilities[0] trigger300 ca30 buffOthers：ta100 相邻（friendlyUnits1 + includeHero1 + includeMinions1），buffType1 addStats 固定永久 **+1 生命**（含上限与当前生命各 +1，照 AddEffect case1）。
//   两条 = 整条 Mob ability 头/唯一 logic/载荷逐字段 == 本文件审计快照；值落状态只调 W1 的既有 `ScbApplyAddStats`（唯一一份 AddEffect case1 数值臂：AddStatMod / Health+ / AddKeyword Armour / RecomputeCurrentAttackTypeOf）。
//
// ── 原版第一权威（本轮现读；G=d:/2/tools/decomp_full/）──────────────────────────────────────────────
//   · 触发口/接收者/acting/target：见 StructuredMobEvent300.cs 文件头（G `BattleManagerSupport__BroadcastUnitAttacked.c` / `CardScript__ResolveUnitAttacked.c:28-146`）。
//     ⇒ 自然近战攻击只触发**同侧其他在场单位**（含督军；排除攻击者本人），actingCard=攻击者，targetCard=被宣告目标；远程只走301；手牌卡虽收 OnTrigger(300) 但本池 abilityContext 全 Play(0) ⇒ 区域闸拒。
//   · 闸：`CardAbility.CanTriggerAbility`（TruthAbilityGate.Evaluate，本文件 Run/Evaluate 真调用）；两条 truth 的 ability 级 acting/target/board/multiCount 全缺省 ⇒ 只活 abilityContext=Play(0)、trigger=300 一致性。执行时若闸判不了（Unsupported）不认领、Handles=false 交回旧路；Reject 认领并 0 效果（旧 ResolveOps 不跑）。
//   · 数值/落状态：G `AbilityLogic__PlayAbility.c:1176-1260`（ca30 逐 possibleTargets → NewInstance → AdjustCardEffect → AddEffect）· `:1310-1376`（ca40 只 AddEffect 到 abilityData.thisCard=载体自己）·
//     `AdjustCardEffect.c:1-59` + `NewBuffStat.c:60-73`（valueOptions=0、multiplier 空、fm=0 ⇒ 每项 = truth *Change × 1）· `CardScript__AddEffect.c:159-170,331-457`（残骸只收带 healthChange 的 buffType1；healthChange>0 currentHealth+=Δ；armourChange→AddArmour；UpdateFigures 重挑攻击型）。
//     ⇒ 与 B03 W1 同形，直接复用 `ScbApplyAddStats(ctx,target,row,fold=1,by)`，不复制公式。
//   · 目标：
//     · GOF70 ca40：原版不读 targetCriteria，只给 thisCard=载体自己；truth ta20 self 作为形状核对。
//     · GOF67 ca30 ta100：G `AbilityLogic__GetTargets.c:1001-1009` ⇒ 候选池 = `GetAdjacentUnits(manager, thisCard=载体)`；`:1086-1097` 倒序剔除不过 `CheckIfMeetsCriteria.c:407-425`（ta100 尾判=候选在该相邻表里）者，保留相邻表原序。
//       `MinionManager__GetAdjacentUnits.c:18-115`：随从 = [外侧 list[i+1]（若有）, 内侧 i==0 ? 己方督军 : list[i-1]]；督军 = [左翼[0], 右翼[0]]；两表不滤死活/残骸。
//       `StructuredMobEvent300.ResolveAdjacentTargets` 按此原序 + TargetCriteriaEval.Matches（36 格：friendlyUnits1/includeHero1/includeMinions1/includeRemnants0…）给出目标。⇒ 下方/上方贴邻的己方随从、以及载体在贴督军格时相邻的己方督军各 +1 生命（含上限与当前）；载体自己、另一翼、隔一格、敌方都不吃。
//
// ── 严拒（整行留旧路，出声一次；⛔ 半执行/不猜）────────────────────────────────────────────────────
//   · 只认本表两卡；其余 14 张 Mob 卡/已实现三行(GOF81/GOF9/GOF14)一律不认领。
//   · 形状闸：truth 缺卡/非 unit；trigger300 ability 必须**恰一条**且索引==快照；头字段 trigger/triggerValue/priority/abilityContext/randomAbilityChoice 任一漂移或带 ability 级 criteria；
//     logic 非唯一；chosenAbility/playersAffected/fm/chance/checkIfCasterInPlay 漂移；multiplier 非空；带兄弟 damage/heal/handBuff/manaBuff/summon；
//     targetCriteria 任一格与快照不同；buff 非 buffType1/固定值/永久/无 extrinsic/无 doNotStack/markOfChaos/trait/newRace/自定义文本/附魔；四项 addStats 增量与快照不同 ⇒ false。
//   · 本会话**未接管**（实读 truth 后分诊，详见交付报告）：GOF12（randomAbilityChoice=1 五 logic + 随机选牌 + board count，需原版 RNG 次序证据）·
//     GOF21/GOF24（buffType2 手牌费用 ta50，且带 second ability/board count）· GOF17/GOF22（truth 同时带 damage 与 buff/trait，和卡面互有矛盾）· GOF19/GOF84/GOF87/GOF96/GOF59/GOF97（造牌/随机部署/加 buff 召唤/后继结算/纯伤害，各有专属下游）。
// 计数只供 Editor 单 owner 灭自证；不参与规则。
using System;
using System.Collections.Generic;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        sealed class StructuredMob300Row
        {
            public string CardId;
            public string Name;
            public int AbilityIndex;
            public int Ca;
            public StructuredStatCostBuffRow Scb;
        }

        sealed class StructuredMob300Plan
        {
            public StructuredMob300Row Row;
            public CardAbilitiesTruth.AbilityDto Ability;
            public CardAbilitiesTruth.LogicDto Logic;
            public string CardId;
        }

        // truth 逐字段审计快照（live cards_truth.json / cards_engine.json 本轮现读）。
        static readonly StructuredMob300Row[] _structuredMob300Rows =
        {
            new StructuredMob300Row
            {
                CardId = "GOF70", Name = "Krumpaklaw", AbilityIndex = 0, Ca = 40,
                Scb = new StructuredStatCostBuffRow
                {
                    CardId = "GOF70", TriggerNumber = 300, Keyword = KeywordTable.Mob, Ca = 40, Pa = 0,
                    Melee = 2, Ranged = 0, Armour = 1, Health = 0, Ta = 20,
                    FriendlyUnits = 0, EnemyUnits = 0, IncludeHero = 0, IncludeMinions = 0, IncludeSelf = 0, KeywordFilter = 0, TraitsFilter = 0,
                },
            },
            new StructuredMob300Row
            {
                CardId = "GOF67", Name = "Boss Nob", AbilityIndex = 0, Ca = 30,
                Scb = new StructuredStatCostBuffRow
                {
                    CardId = "GOF67", TriggerNumber = 300, Keyword = KeywordTable.Mob, Ca = 30, Pa = 0,
                    Melee = 0, Ranged = 0, Armour = 0, Health = 1, Ta = 100,
                    FriendlyUnits = 1, EnemyUnits = 0, IncludeHero = 1, IncludeMinions = 1, IncludeSelf = 0, KeywordFilter = 0, TraitsFilter = 0,
                },
            },
        };

        public static int StructuredMob300ExecutionsForTest { get; private set; }
        public static int StructuredMob300RejectedForTest { get; private set; }
        public static int StructuredMob300UnsupportedForTest { get; private set; }
        public static int StructuredMob300AppliedTargetsForTest { get; private set; }
        public static MobEvent300Snapshot StructuredMob300LastEventForTest { get; private set; }

        public static void ResetStructuredMob300ForTest()
        {
            StructuredMob300ExecutionsForTest = 0;
            StructuredMob300RejectedForTest = 0;
            StructuredMob300UnsupportedForTest = 0;
            StructuredMob300AppliedTargetsForTest = 0;
            StructuredMob300LastEventForTest = null;
            _structuredMob300DriftNoted.Clear();
        }

        public static int StructuredMob300CountForTest { get { return _structuredMob300Rows.Length; } }
        public static string[] StructuredMob300IdsForTest()
        {
            var ids = new string[_structuredMob300Rows.Length];
            for (int i = 0; i < ids.Length; i++) ids[i] = _structuredMob300Rows[i].CardId;
            return ids;
        }

        static StructuredMob300Row FindStructuredMob300Row(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < _structuredMob300Rows.Length; i++)
                if (string.Equals(_structuredMob300Rows[i].CardId, id, StringComparison.Ordinal)) return _structuredMob300Rows[i];
            return null;
        }

        static readonly HashSet<string> _structuredMob300DriftNoted = new HashSet<string>(StringComparer.Ordinal);
        static void NoteStructuredMob300Drift(string cardId, string why)
        {
            if (string.IsNullOrEmpty(cardId) || !_structuredMob300DriftNoted.Add(cardId)) return;
            UnityEngine.Debug.LogWarning("[B479-Mob300] 白名单卡「" + cardId + "」的 truth 形状与审计快照不符（" + why + "）⇒ 本卡整条回落旧路（⛔ 不半执行、不猜）。");
        }

        /// <summary>严格形状闸：白名单卡 + live truth 的 trigger300 ability 逐字段等于审计快照（含 buff 固定值/永久/extrinsic=0/无附魔等）才 true。</summary>
        static bool TryGetStructuredMob300Plan(CardDef card, out StructuredMob300Plan plan)
        {
            plan = null;
            if (card == null || string.IsNullOrEmpty(card.Id)) return false;
            var w = FindStructuredMob300Row(card.Id);
            if (w == null) return false;
            var tc = CardAbilitiesTruth.Find(card.Id);
            if (tc == null || tc.abilities == null) { NoteStructuredMob300Drift(card.Id, "truth 缺卡 / abilities 空"); return false; }
            if (tc.cardType != 0) { NoteStructuredMob300Drift(card.Id, "truth cardType=" + tc.cardType + "（只收 unit=0）"); return false; }
            CardAbilitiesTruth.AbilityDto ab = null; int idx = -1; int count300 = 0;
            for (int i = 0; i < tc.abilities.Length; i++)
            {
                var a = tc.abilities[i];
                if (a != null && a.trigger == MobEvent300Snapshot.TriggerNumber) { count300++; idx = i; ab = a; }
            }
            if (count300 != 1 || ab == null || idx != w.AbilityIndex)
            { NoteStructuredMob300Drift(card.Id, "trigger300 ability 不唯一或索引漂移 count=" + count300 + " idx=" + idx + " 期望=" + w.AbilityIndex); return false; }
            if (ab.triggerValue != 0 || ab.priority != 0 || ab.abilityContext != 0 || ab.randomAbilityChoice != 0)
            { NoteStructuredMob300Drift(card.Id, "ability 头字段漂移 tv=" + ab.triggerValue + " prio=" + ab.priority + " ctx=" + ab.abilityContext + " rac=" + ab.randomAbilityChoice); return false; }
            if (!PilotTruthCriteriaNeutral(ab.actingCardCriteria) || !PilotTruthCriteriaNeutral(ab.targetCriteria)
                || !PilotTruthCriteriaNeutral(ab.boardCriteria) || !PilotTruthCriteriaNeutral(ab.multiCountCriteria))
            { NoteStructuredMob300Drift(card.Id, "ability 级 criteria 非空（带闸/计数/复读的行不归本表）"); return false; }
            if (ab.logic == null || ab.logic.Length != 1) { NoteStructuredMob300Drift(card.Id, "Mob ability logic 行数≠1"); return false; }
            var lg = ab.logic[0];
            if (lg == null) { NoteStructuredMob300Drift(card.Id, "logic[0] 空"); return false; }
            if (lg.chosenAbility != w.Ca || lg.playersAffected != w.Scb.Pa) { NoteStructuredMob300Drift(card.Id, "ca/pa 漂移 ca=" + lg.chosenAbility + " pa=" + lg.playersAffected); return false; }
            if (lg.furtherMultiplier != 0 || lg.chanceOfHappening != 0 || lg.checkIfCasterInPlay != 0)
            { NoteStructuredMob300Drift(card.Id, "fm/chance/checkIfCasterInPlay 非零 fm=" + lg.furtherMultiplier + " chance=" + lg.chanceOfHappening + " caster=" + lg.checkIfCasterInPlay); return false; }
            if (!PilotTruthCriteriaNeutral(lg.multiplier)) { NoteStructuredMob300Drift(card.Id, "multiplier 非空（动态倍率不归本表）"); return false; }
            if (!ScbCriteriaMatchesRow(lg.targetCriteria, w.Scb)) { NoteStructuredMob300Drift(card.Id, "targetCriteria 与快照不一致（ta/友敌/英雄/随从/含自己/关键词/特性/条件/上限任一漂移）"); return false; }
            if (!PilotTruthDamageNeutral(lg.damage) || !PilotTruthHealNeutral(lg.heal) || !PilotTruthHandBuffNeutral(lg.handBuff)
                || !PilotTruthManaNeutral(lg.manaBuff) || !PilotTruthSummonNeutral(lg.summon))
            { NoteStructuredMob300Drift(card.Id, "带兄弟载荷 damage/heal/handBuff/manaBuff/summon"); return false; }
            if (!Mob300BuffIsFixedPermanentAddStats(lg.buff, w.Scb)) { NoteStructuredMob300Drift(card.Id, "buff 非固定永久 buffType1 addStats 快照形状"); return false; }
            if (w.Scb.Melee == 0 && w.Scb.Ranged == 0 && w.Scb.Armour == 0 && w.Scb.Health == 0) return false;
            if (w.Ca == 40 && w.Scb.Ta != 20) { NoteStructuredMob300Drift(card.Id, "ca40 必须 ta20 self"); return false; }
            if (w.Ca == 30 && w.Scb.Ta != 100) { NoteStructuredMob300Drift(card.Id, "ca30 只做 ta100 相邻"); return false; }
            if (w.Ca != 40 && w.Ca != 30) return false;
            plan = new StructuredMob300Plan { Row = w, Ability = ab, Logic = lg, CardId = card.Id };
            return true;
        }

        /// <summary>buff 全字段严格等于「buffType1 + 固定值 valueOptions0 + 永久 until*/extrinsic 全0 + 无特殊分类/附魔/文本 + 四项增量==快照」。</summary>
        static bool Mob300BuffIsFixedPermanentAddStats(CardAbilitiesTruth.BuffDto b, StructuredStatCostBuffRow w)
        {
            if (b == null) return false;
            if (b.triggerEnchantAnim != 0 || b.extrinsic != 0 || b.extrinsicVariable != 0) return false;
            if (b.untilEndOfTurn != 0 || b.untilPlayerTurnStart != 0 || b.untilEnemyTurnStart != 0 || b.untilFollowingPlayerTurnStart != 0 || b.untilNextAttack != 0) return false;
            if (b.buffType != 1) return false;
            if (b.trait != 0 || b.traitValue != 0 || b.newRace != 0) return false;
            if (b.meleeAttackChange != w.Melee || b.meleeAttackValueOptions != 0) return false;
            if (b.rangeAttackChange != w.Ranged || b.rangeAttackValueOptions != 0) return false;
            if (b.armourChange != w.Armour || b.armourValueOptions != 0) return false;
            if (b.healthChange != w.Health || b.healthValueOptions != 0) return false;
            if (b.costChange != 0 || b.costValueOptions != 0 || b.randomValueChange != 0) return false;
            if (b.permanentBuff != 0 || b.doNotStack != 0 || b.markOfChaosType != 0 || b.daemonHostType != 0 || b.mutationType != 0) return false;
            if (!string.IsNullOrEmpty(b.effectName) || !string.IsNullOrEmpty(b.effectText)) return false;
            if (b.enchantment != null && (b.enchantment.m_FileID != 0 || b.enchantment.m_PathID != 0)) return false;
            return true;
        }

        static bool Mob300KeywordMatchesPlan(string keyword, StructuredMob300Plan plan)
        {
            if (plan == null || plan.Row == null || string.IsNullOrEmpty(keyword)) return false;
            string reqName = TriggerNameOfKeyword(keyword);
            string rowName;
            if (reqName == null || !CardDef.TryAbilityTriggerNameOfNumber(MobEvent300Snapshot.TriggerNumber, out rowName)) return false;
            return string.Equals(reqName, rowName, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>纯形状/白名单所有权（不依赖局面）：白名单卡 + live truth 形状成立 + 该关键词映射到原版 Mob(300)。</summary>
        internal static bool StructuredMob300OwnsKeyword(CardDef card, string keyword)
        {
            StructuredMob300Plan p;
            return TryGetStructuredMob300Plan(card, out p) && Mob300KeywordMatchesPlan(keyword, p);
        }

        /// <summary>纯形状/白名单所有权（数值触发口）：白名单卡 + live truth 形状成立 + triggerNumber==300。</summary>
        internal static bool StructuredMob300OwnsTriggerNumber(CardDef card, int triggerNumber)
        {
            StructuredMob300Plan p;
            return triggerNumber == MobEvent300Snapshot.TriggerNumber && TryGetStructuredMob300Plan(card, out p);
        }

        // ==========================================================================================
        //  闸评估（TruthAbilityGate 唯一实现；入参由 MobEvent300Snapshot 装配）
        // ==========================================================================================
        static GateResult Mob300EvaluateKeyword(BattleContext ctx, UnitState carrier, string keyword, MobEvent300Snapshot mobEvent,
                                                out StructuredMob300Plan plan, out int owner, out int slot, out MobEvent300Snapshot used)
        {
            plan = null; owner = -1; slot = -1; used = null;
            if (ctx == null || carrier == null || carrier.Card == null) return null;
            if (!TryGetStructuredMob300Plan(carrier.Card, out plan) || !Mob300KeywordMatchesPlan(keyword, plan)) return null;
            if (!GtResolveSeat(ctx, carrier, out owner, out slot)) return null;
            used = mobEvent ?? MobEvent300Rules.CaptureDirectReentry(ctx, carrier, owner, slot);
            var trig = used.ToTruthTriggerContext(owner, slot);
            return TruthAbilityGate.Evaluate(ctx, carrier, plan.Ability, trig);
        }

        /// <summary>RuleCore.FireTriggerAt 两处 OR 的运行时所有权谓词：白名单/形状成立且闸可判定(Pass 或 Reject) ⇒ true；Unsupported ⇒ false 交回旧路。</summary>
        internal static bool StructuredMob300HandlesKeyword(BattleContext ctx, UnitState carrier, string keyword, MobEvent300Snapshot mobEvent)
        {
            StructuredMob300Plan p; int owner, slot; MobEvent300Snapshot used;
            var g = Mob300EvaluateKeyword(ctx, carrier, keyword, mobEvent, out p, out owner, out slot, out used);
            return g != null && g.Decidable;
        }

        /// <summary>数值触发口（trigger300）所有权谓词：同上，入参 acting/target 来自 FireTriggerByNumberWithSink。</summary>
        internal static bool StructuredMob300HandlesTrigger(BattleContext ctx, UnitState carrier, int triggerNumber, UnitState actingCard, UnitState targetCard)
        {
            StructuredMob300Plan p; int owner, slot; MobEvent300Snapshot used;
            var g = Mob300EvaluateTrigger(ctx, carrier, triggerNumber, actingCard, targetCard, out p, out owner, out slot, out used);
            return g != null && g.Decidable;
        }

        static GateResult Mob300EvaluateTrigger(BattleContext ctx, UnitState carrier, int triggerNumber, UnitState actingCard, UnitState targetCard,
                                                out StructuredMob300Plan plan, out int owner, out int slot, out MobEvent300Snapshot used)
        {
            plan = null; owner = -1; slot = -1; used = null;
            if (ctx == null || carrier == null || carrier.Card == null) return null;
            if (triggerNumber != MobEvent300Snapshot.TriggerNumber) return null;
            if (!TryGetStructuredMob300Plan(carrier.Card, out plan)) return null;
            if (!GtResolveSeat(ctx, carrier, out owner, out slot)) return null;
            used = MobEvent300Rules.CaptureTriggerNumber(ctx, carrier, owner, slot, actingCard, targetCard);
            var trig = used.ToTruthTriggerContext(owner, slot);
            return TruthAbilityGate.Evaluate(ctx, carrier, plan.Ability, trig);
        }

        // ==========================================================================================
        //  执行体（只做闸通过后的目标解算 + 复用 W1 ScbApplyAddStats 落永久 addStats）
        // ==========================================================================================
        static int RunStructuredMob300Row(BattleContext ctx, int owner, UnitState carrier, StructuredMob300Plan plan, MobEvent300Snapshot ev, string by)
        {
            if (ctx == null || plan == null || plan.Row == null || plan.Logic == null || plan.Row.Scb == null) return 0;
            var w = plan.Row.Scb;
            List<UnitState> targets;
            if (w.Ca == 40)
            {
                if (carrier == null) { ctx.Log(by + "：ca40 buffSelf 无载体 ⇒ 本行不结算"); return 0; }
                targets = new List<UnitState>(1) { carrier };
            }
            else if (w.Ca == 30 && w.Ta == 100)
            {
                string gap;
                targets = MobEvent300Rules.ResolveAdjacentTargets(ctx, owner, carrier, plan.Logic, ev != null ? ev.ActingCard : null, out gap);
                if (targets == null) { ctx.Log(by + "：ta100 相邻目标判定不了（" + (gap ?? "null") + "）⇒ 本行不结算（⛔ 不半执行）"); return 0; }
            }
            else { ctx.Log(by + "：不在本表形状（ca=" + w.Ca + " ta=" + w.Ta + "）⇒ 不结算"); return 0; }

            int hit = 0;
            for (int i = 0; i < targets.Count; i++)
                if (ScbApplyAddStats(ctx, targets[i], w, 1, by)) hit++;
            StructuredMob300AppliedTargetsForTest += hit;
            ctx.Log(by + "：`chosenAbility " + w.Ca + "`（" + (w.Ca == 40 ? "buffSelf" : "buffOthers(ta100 相邻)") + " · addStats(1) 固定永久值；结构化 Mob300）⇒ "
                  + "近战 " + w.Melee.ToString("+#;-#;0") + " · 远程 " + w.Ranged.ToString("+#;-#;0") + " · 护甲 " + w.Armour.ToString("+#;-#;0") + " · 生命 " + w.Health.ToString("+#;-#;0")
                  + " ⇒ 对 " + hit + "/" + targets.Count + " 个目标生效（原版 `AbilityLogic__PlayAbility.c:1176-1376` + `AdjustCardEffect.c` + `NewBuffStat.c` vo0 + `CardScript__AddEffect.c:159-170,331-457`；广播/上下文见 StructuredMobEvent300.cs）");
            return hit;
        }

        /// <summary>关键词路（FireTriggerAt 的 Mob）执行入口。返回 false = 不是本 owner 或闸 Unsupported（交回既有链）；true = 认领（fired=实际命中目标数，Reject 时 0）。</summary>
        internal static bool TryExecuteStructuredMob300Keyword(BattleContext ctx, UnitState carrier, string keyword, MobEvent300Snapshot mobEvent, out int fired)
        {
            fired = 0;
            StructuredMob300Plan plan; int owner, slot; MobEvent300Snapshot used;
            var g = Mob300EvaluateKeyword(ctx, carrier, keyword, mobEvent, out plan, out owner, out slot, out used);
            if (g == null) return false;
            string by = "结构化Mob300·" + plan.CardId + "·" + keyword;
            if (!g.Decidable)
            {
                StructuredMob300UnsupportedForTest++;
                ctx.Log(by + "：ability 闸判不了（" + g.Reason + "）⇒ 本 owner 不认领，整条交回旧路");
                return false;
            }
            StructuredMob300ExecutionsForTest++;
            StructuredMob300LastEventForTest = used;
            if (g.Verdict == GateVerdict.Reject)
            {
                StructuredMob300RejectedForTest++;
                ctx.Log(by + "：ability 闸拒绝（" + g.Reason + "；读字段 " + string.Join(",", g.FieldsRead) + "）⇒ 触发了但不执行，旧路亦不跑");
                return true;
            }
            fired = RunStructuredMob300Row(ctx, owner, carrier, plan, used, by);
            return true;
        }

        /// <summary>数值触发路（FireTriggerByNumberWithSink 的 trigger=300）执行入口；语义同关键词路。</summary>
        internal static bool TryExecuteStructuredMob300Trigger(BattleContext ctx, UnitState carrier, int triggerNumber, UnitState actingCard, UnitState targetCard, out int fired)
        {
            fired = 0;
            StructuredMob300Plan plan; int owner, slot; MobEvent300Snapshot used;
            var g = Mob300EvaluateTrigger(ctx, carrier, triggerNumber, actingCard, targetCard, out plan, out owner, out slot, out used);
            if (g == null) return false;
            string by = "结构化Mob300·" + plan.CardId + "·trigger" + triggerNumber;
            if (!g.Decidable)
            {
                StructuredMob300UnsupportedForTest++;
                ctx.Log(by + "：ability 闸判不了（" + g.Reason + "）⇒ 本 owner 不认领，整条交回旧路");
                return false;
            }
            StructuredMob300ExecutionsForTest++;
            StructuredMob300LastEventForTest = used;
            if (g.Verdict == GateVerdict.Reject)
            {
                StructuredMob300RejectedForTest++;
                ctx.Log(by + "：ability 闸拒绝（" + g.Reason + "；读字段 " + string.Join(",", g.FieldsRead) + "）⇒ 触发了但不执行，旧路亦不跑");
                return true;
            }
            fired = RunStructuredMob300Row(ctx, owner, carrier, plan, used, by);
            return true;
        }

        // ==========================================================================================
        //  Editor 自检口（只读/调用同一实现；产品判断不读）
        // ==========================================================================================
        public static bool StructuredMob300OwnsKeywordForTest(CardDef card, string keyword) { return StructuredMob300OwnsKeyword(card, keyword); }
        public static bool StructuredMob300OwnsTriggerForTest(CardDef card, int triggerNumber) { return StructuredMob300OwnsTriggerNumber(card, triggerNumber); }
        public static bool StructuredMob300HandlesKeywordForTest(BattleContext ctx, UnitState carrier, string keyword, MobEvent300Snapshot mobEvent) { return StructuredMob300HandlesKeyword(ctx, carrier, keyword, mobEvent); }
        public static bool StructuredMob300HandlesTriggerForTest(BattleContext ctx, UnitState carrier, int triggerNumber, UnitState actingCard, UnitState targetCard) { return StructuredMob300HandlesTrigger(ctx, carrier, triggerNumber, actingCard, targetCard); }
        public static GateResult StructuredMob300EvaluateKeywordForTest(BattleContext ctx, UnitState carrier, string keyword, MobEvent300Snapshot mobEvent)
        {
            StructuredMob300Plan p; int owner, slot; MobEvent300Snapshot used;
            return Mob300EvaluateKeyword(ctx, carrier, keyword, mobEvent, out p, out owner, out slot, out used);
        }
        public static bool StructuredMob300TryExecuteKeywordForTest(BattleContext ctx, UnitState carrier, string keyword, MobEvent300Snapshot mobEvent, out int fired)
        {
            return TryExecuteStructuredMob300Keyword(ctx, carrier, keyword, mobEvent, out fired);
        }
        public static bool StructuredMob300TryExecuteTriggerForTest(BattleContext ctx, UnitState carrier, int triggerNumber, UnitState actingCard, UnitState targetCard, out int fired)
        {
            return TryExecuteStructuredMob300Trigger(ctx, carrier, triggerNumber, actingCard, targetCard, out fired);
        }
    }
}
