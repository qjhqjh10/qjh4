// StructuredAbility_DamageHealWave4.cs — 会话 474 · B02「伤害与治疗族」波 4（at-turn 第四通道 · AM67）
//
// 本波接管：AM67 Aquilon Servo-Sentry（unit，truth trigger=40 TurnEnd，ca10 doDamage）**1 行 / 1 卡**。
//   · truth（live cards_truth.json）：abilities 恰 1 条 · logic 恰 1 行；ability 头 trigger=40、其余段全 0；
//     lg: chosenAbility=10 · playersAffected=0 · furtherMultiplier=0 · multiplier 缺席 · buff/handBuff/manaBuff/summon/heal 全空；
//     targetCriteria: ta=10(allFiltered) · enemyUnits=1 · includeHero=1 · includeMinions=1 · includeRemnants=1 ·
//                     conditionsFilter=220 · excludeCondition=1 · maxTargets=1 · targetSelectMethod=0；
//     damage: min=1 max=1 type=0 valueOptions=0。
//   · 原文：“At the end of each turn, deal 1 damage to a random enemy”（中文：在每个回合结束时，对一个随机敌人造成1点伤害）。
//   · 其余 257 行仍留旧路（归因见 `_tmp_view/s474_battle/b02w4/notes.md`）：ca12 多段随机 4 行缺原版 pendingDamage 批结算原语；
//     其余 253 行命中 multi ability/logic、sibling payload（buff/manaBuff/handBuff/summon/playersAffected/multiplier 等）或 ability 级闸门，
//     ⛔ 本波不越界硬吃、不半成品上线。
//
// ── 为什么是「第四通道」：原版 TurnEnd(40) 派发链（第一权威 `d:/2/tools/decomp_full/`，本轮现读）───────────────────────
//   · `BattleManager__ResolveEndTurn.c:385` → `BattleManagerSupport__BroadcastTurnBeforeEnd`（41）整趟；
//     `:433` → `BattleManagerSupport__BroadcastTurnEnd`（40）整趟。
//   · `BattleManagerSupport__BroadcastTurnEnd.c:18-43`：遍历 `manager+0x470`（allCardsInPlay，**双方**在场的牌），
//     对 `IsInPlay` 的牌逐张 `CardScript__OnTurnEnd(lVar3)`（不按主人过滤 ⇒ 每个回合结束、每张在场牌的 TurnEnd 都响）。
//   · `CardScript__OnTurnEnd.c:68-74`：无条件 `RawCardScript__OnTrigger(raw, 0x28 /*40 TurnEnd*/, manager, thisCard, thisCard, 0, 0)`；
//     `:75` 的 `param_2 == *(char*)(card+0x40)` 只挡后面的 `0x2d=45 Courtesy`，与 40 无关。
//   · `RawCardScript__TriggerAbilities.c:108/207`：按 `ability.trigger == 40` 逐个调 `CardAbility__CanTriggerAbility`；
//     本卡 ability 头 actingCard/target/board criteria 全空、abilityContext=0(Play) ⇒ 过闸只取决于运行态上下文。
//   · `CardAbility__IsRightContext.c`（`case 0` = Play）：`IsInPlay` ∧ `!EnoughPendingDamageToDie` ∧ `*(char*)(card+0x65)==0`
//     （`+0x65` = `EntityScript__get_isRemnant`，见 RuleCore.ApplyDamage 注释的同一判据）⇒ **在场、非残骸、未将死**才放行。
//   · `RawCardScript__TriggerAbilities.c:184/231/257` → `RawCardScript__TriggerAbility.c:82-105`：本卡 randomAbilityChoice=0、
//     logic 仅 1 行 ⇒ 直接 `AbilityLogic__PlayAbility(logic[0], …)` 一次（不掷随机选 logic）。
//   · `AbilityLogic__PlayAbility.c:1461-1508`（case 10）：`GetValueFromCriteria(damageCriteria)` 算一次；DamageInfo；
//     `damageType(0x5a=90)!=90 ∧ type==5` 才清类型（本卡 type0 不受影响）→ `BattleManager__DealMultiDamage` 打整张目标表。
//   · `AbilityLogic__GetValueFromCriteria.c:32-36`（vo0）：min==max ⇒ 直接返回 min=1，**不掷骰**。
//   · `AbilityLogic__GetTargets.c:972-989`（ta=10/also 0xd2）：`GetUnitsInPlayList(inclHero,inclMinions,…,inclRemnants,…)` 建池；
//     `:1086-1095` 逐候选 `FilterMethods__CheckIfMeetsCriteria`（含 cond220/exclude=1 → 排除将死）；
//     `:1164-1170` 仅当 `maxTargets>=1 ∧ 数量>maxTargets` 才裁；`:1171` switch(`targetSelectMethod`+0x44)；
//     本卡 selectMethod=0 走 `default:`（`:1251-1273`）：循环 maxTargets 次 `GetRandomInt(0, 当前个数)` 取一个、加入结果并 RemoveAt。
//     ⇒ maxTargets=1 时：候选 >1 只掷 **1 次** `GetRandomInt(0,Count)` 取一个；候选 ≤1 时不裁剪、不耗随机。
//   · 伤害落地沿用 B02 唯一口 `RuleCore.Hurt`（= 原版 DealMultiDamage→ApplyDamage/_ReceiveDamage 的等价物：护甲 max(1,dmg−Armour)、
//     护盾/闪避/免疫/易死/死亡广播全在里面）；本卡 raw=1，带甲目标也只能净掉 1（floor 1），⛔ 不绕过 Hurt 直接扣血。
//
// ── 本引擎里为什么是「第四条通道」──────────────────────────────────────────────────────────────
//   · 兵种关键词路（rally/strike/…）走 `RuleCore.FireTriggerAt → FireTriggerDeferred → ExecuteStructuredPilotKeyword`；
//   · 兵种数值触发路走 `EffectResolver.FireTriggerByNumberWithSink → ExecuteStructuredPilotTrigger`（现读只发 60/185/187/410 等）；
//   · 战术/防御正文路走 `PlayTacticBodyDeferred → RunTacticBodyOpsWithDamageHealOwner`；
//   · TurnEnd(40)/TurnStart 的棋盘单位在旧引擎里**没有**走上面三条：`EffectResolver.ResolveAtTurn("turn_end")` 从卡面文本
//     `EffectText.AtTurnClauses` 解析出 `AtTurnUnitJob`，`AtTurnUnitJobDeferred → ResolveOps` 结算（第四条 at-turn job 通道）。
//   ⇒ AM67 的 truth 语义只能在这个通道的**建 / 发 / 结算**三拍上窄接线：
//     ① 建（`ResolveAtTurn` 棋盘循环，EffectResolver.cs）：`StructuredDamageHealWave4OwnsAtTurn(card, phase)` 命中 ⇒ 不再解析旧正文；
//        若 `StructuredDamageHealWave4CanFireAtTurn`（在场 ∧ 非残骸 ∧ 非将死 ∧ 非不在场残骸支）则入一条 `AtTurnUnitJob{ StructuredDamageHealWave4=true, Ops=null }`，
//        否则**整条不入作业**（仍不回落旧正文）。其它 at-turn 卡 `OwnsAtTurn=false` ⇒ 逐字旧路（含 from-text View 规则）。
//     ② 发（`EmitAtTurnTriggers` → `EmitTurnTriggerNamed`）：结构化作业照旧留在 `unitJobs`、照旧按 `PlayOrder` 排、照旧发 `EvtKind.Trigger`
//        （CardId=卡名 · Keyword=TurnEnd · Effect=turn_end）—— 发射/排序/队列道**一行不改**。
//     ③ 结（`AtTurnUnitJobDeferred`）：`j.StructuredDamageHealWave4` ⇒ `ExecuteStructuredDamageHealWave4AtTurnUnit`（本文件），
//        ⛔ 不调 `ResolveOps`；并在 `ResolveWithTriggerTargetSink` 已 arm 的同一回调里把选中的第一个目标经 `NoteTriggerTargetSink`
//        写回广播那条事件（对齐原版 PlayAbility→PlayAnim(possibleTargets) 的落点；旧路是 ResolveTargets 收口代填）。
//   · 单 owner：AM67 **不**登记进旧三表 / 波3 表 / `StructuredDamageHealOwnsKeyword|TriggerNumber|TacticCard` / `StructuredPilot*` ⇒
//     关键词路、数值路、战术路 owner 查询对 AM67 全为 false（B473 波3 负例照旧绿），不会第二条路也跑；旧正文在①被 `continue` 跳过 ⇒ 不双跑。
//   · 形状漂移（truth 任一格变了 / 原文不再有对应 at-turn 从句）⇒ `TryGetStructuredDamageHealWave4Plan` false ⇒ 整条回落旧路（不半执行）。
//
// ── 数值/目标口径总结（AM67）─────────────────────────────────────────────────────────────────
//   · 触发时机：每个回合结束（`phase=="turn_end"`）；自己的回合与对手的回合都触发；双方各自主人的 AM67 都会响（原版 BroadcastTurnEnd 全盘遍历）。
//   · 运行态闸：在场（IsAlive ∧ !IsPendingDeath）∧ !IsRemnant；不在场残骸支（旧文本第三支）**不归**本 ability（abilityContext=Play）。
//   · 目标：owner 的敌方侧全部在场单位（含敌方督军 / 随从 / 残骸），cond220 排除将死（EnoughPendingDamageToDie 或已进将死队列）；
//     候选数>1 时 `ctx.GetRandomInt(0,Count)` 均匀取 1 个（与原版同一张预烧随机表）；无“最高攻/最低血”等优先级（selectMethod=0 random）。
//   · 数值：固定 1（vo0 min==max，一次算值）；逐目标走 `Hurt(actingCard=AM67, deathType=DeathTypeOfSource(ctx,0), kind=Spell)`。
using System;
using System.Collections.Generic;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        /// <summary>波 4 一行：AM67 at-turn 通道的 truth 形状审计快照（字段含义同波 3 行 + at-turn 原文相位/视角）。</summary>
        sealed class StructuredDamageHealWave4Row
        {
            public string CardId;
            public int TriggerNumber;
            /// <summary>原版 turn_end ⇔ Trigger 40（`CardScript__OnTurnEnd.c:68-74`）。</summary>
            public string AtTurnPhase;
            /// <summary>旧文本通道的从句视角（`each` = 双方回合都发；本行 truth/原版均如此）。</summary>
            public string AtTurnView;
            public int Ca;
            public int Ta;
            public int Amount, MaxAmount;
            public int DamageType, ValueOptions;
            public int FriendlyUnits, EnemyUnits, IncludeHero, IncludeMinions, IncludeRemnants;
            public int ConditionsFilter, ExcludeCondition, MaxTargets, TargetSelectMethod;
        }

        sealed class StructuredDamageHealWave4Plan
        {
            public StructuredDamageHealWave4Row Row;
            public string CardId;
            public int TriggerNumber;
            public string AtTurnPhase;
            public string AtTurnView;
            public CardAbilitiesTruth.LogicDto Logic;
        }

        /// <summary>
        /// 波 4 白名单（1 行 / 1 卡）。逐字段 = 本轮现读 live cards_truth.json 的审计快照；⛔ 别按名字/前缀批量放行。
        /// </summary>
        static readonly StructuredDamageHealWave4Row[] _structuredDamageHealWave4Rows =
        {
            new StructuredDamageHealWave4Row
            {
                CardId = "AM67", TriggerNumber = 40, AtTurnPhase = "turn_end", AtTurnView = "each",
                Ca = 10, Ta = 10, Amount = 1, MaxAmount = 1, DamageType = 0, ValueOptions = 0,
                FriendlyUnits = 0, EnemyUnits = 1, IncludeHero = 1, IncludeMinions = 1, IncludeRemnants = 1,
                ConditionsFilter = 220, ExcludeCondition = 1, MaxTargets = 1, TargetSelectMethod = 0,
            },
            // Aquilon Servo-Sentry · At the end of each turn, deal 1 damage to a random enemy
        };

        /// <summary>波 4 结构化执行次数（只增；Editor 单 owner/不双跑灭自证用；⛔ 不参与规则）。</summary>
        public static int StructuredDamageHealWave4ExecutionsForTest { get; private set; }
        public static void ResetStructuredDamageHealWave4ForTest() { StructuredDamageHealWave4ExecutionsForTest = 0; }
        public static int StructuredDamageHealWave4CountForTest { get { return _structuredDamageHealWave4Rows.Length; } }
        /// <summary>B02 全族结构化已登记行数（旧三表 43 + 波3 10 + 波4 1 = 54）。旧口径 `StructuredDamageHealOverallCountForTest` 仍为 53，不动。</summary>
        public static int StructuredDamageHealWithWave4CountForTest { get { return _structuredDamageHealRows.Length + _structuredDamageHealWave2Rows.Length + _structuredDamageHealWave2BRows.Length + _structuredDamageHealWave3Rows.Length + _structuredDamageHealWave4Rows.Length; } }
        public static string[] StructuredDamageHealWave4IdsForTest()
        {
            var ids = new string[_structuredDamageHealWave4Rows.Length];
            for (int i = 0; i < ids.Length; i++) ids[i] = _structuredDamageHealWave4Rows[i].CardId;
            return ids;
        }

        static StructuredDamageHealWave4Row FindStructuredDamageHealWave4Row(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < _structuredDamageHealWave4Rows.Length; i++)
                if (string.Equals(_structuredDamageHealWave4Rows[i].CardId, id, StringComparison.Ordinal)) return _structuredDamageHealWave4Rows[i];
            return null;
        }

        /// <summary>波4 truth 形状闸之一：targetCriteria 逐格等于审计快照（其余 30+ 格必须全 0/空，不做隐式筛选）。</summary>
        static bool DhW4CriteriaMatchesRow(CardAbilitiesTruth.CriteriaDto c, StructuredDamageHealWave4Row w)
        {
            if (c == null) return false;
            if (c.targetsAffected != w.Ta) return false;
            if (c.friendlyUnits != w.FriendlyUnits || c.enemyUnits != w.EnemyUnits) return false;
            if (c.includeHero != w.IncludeHero || c.includeMinions != w.IncludeMinions || c.includeRemnants != w.IncludeRemnants) return false;
            if (c.includeSpells != 0 || c.includeWhispers != 0 || c.includeWeapons != 0 || c.includeHeroParts != 0) return false;
            if (c.includeSelf != 0 || c.excludeNotSelf != 0 || c.excludeSimilarCards != 0 || c.excludeTargetted != 0) return false;
            if (c.excludeFriendlyHero != 0 || c.excludeEnemyHero != 0) return false;
            if (c.chosenArmy != 0 || c.armyFilter != 0 || c.keywordFilter != 0 || c.excludeRace != 0) return false;
            if (c.traitsFilter != 0 || c.excludeTrait != 0) return false;
            if (c.conditionsFilter != w.ConditionsFilter || c.excludeCondition != w.ExcludeCondition) return false;
            if (c.maxTargets != w.MaxTargets || c.targetSelectMethod != w.TargetSelectMethod) return false;
            if (c.attackFilter != 0 || c.attackFilterOption != 0 || c.currentHealthFilter != 0 || c.currentHealthFilterOption != 0) return false;
            if (c.manaCostFilter != 0 || c.manaCostFilterOption != 0 || c.rarityFilter != 0 || c.rarityFilterOption != 0) return false;
            if (c.spellType != 0 || c.selectFromChooseResolution != 0) return false;
            if (c.filterSpecificCards != null && c.filterSpecificCards.Length > 0) return false;
            if (c.excludeEnchantments != null && c.excludeEnchantments.Length > 0) return false;
            return true;
        }

        static readonly HashSet<string> _structuredDamageHealWave4DriftNoted = new HashSet<string>(StringComparer.Ordinal);

        static void NoteStructuredDamageHealWave4Drift(string cardId, string why)
        {
            if (string.IsNullOrEmpty(cardId) || !_structuredDamageHealWave4DriftNoted.Add(cardId)) return;
            UnityEngine.Debug.LogWarning("[B02-DH-W4] 波4白名单卡「" + cardId + "」的 truth/原路形状与审计快照不符（" + why
                + "）⇒ 本卡整条回落旧路（⛔ 不半执行、不猜）。");
        }

        /// <summary>波4 严格形状闸：白名单卡 + live truth 逐字段等于审计快照 + 原文确有对应 at-turn 从句（证旧通道本会建同一条作业）。</summary>
        static bool TryGetStructuredDamageHealWave4Plan(CardDef card, string phase, out StructuredDamageHealWave4Plan plan)
        {
            plan = null;
            if (card == null || string.IsNullOrEmpty(card.Id)) return false;
            var w = FindStructuredDamageHealWave4Row(card.Id);
            if (w == null) return false;
            if (!string.Equals(phase, w.AtTurnPhase, StringComparison.Ordinal)) return false;   // 另一相位不归本行：静默 false（不是漂移）
            if (!string.Equals(card.Type, "unit", StringComparison.OrdinalIgnoreCase))
            { NoteStructuredDamageHealWave4Drift(card.Id, "卡型不是 unit（truth cardType=0 只对应普通 unit）"); return false; }
            var tc = CardAbilitiesTruth.Find(card.Id);
            if (tc == null || tc.abilities == null || tc.abilities.Length != 1) { NoteStructuredDamageHealWave4Drift(card.Id, "truth 缺卡 / abilities 不唯一"); return false; }
            var ab = tc.abilities[0];
            if (ab == null) { NoteStructuredDamageHealWave4Drift(card.Id, "ability[0] 空"); return false; }
            if (ab.trigger != w.TriggerNumber || ab.triggerValue != 0 || ab.priority != 0 || ab.abilityContext != 0 || ab.randomAbilityChoice != 0)
            { NoteStructuredDamageHealWave4Drift(card.Id, "ability 头字段漂移 trig=" + ab.trigger + " tv=" + ab.triggerValue + " prio=" + ab.priority + " ctx=" + ab.abilityContext + " rac=" + ab.randomAbilityChoice); return false; }
            if (!TruthCriteriaAbsent(ab.actingCardCriteria) || !TruthCriteriaAbsent(ab.targetCriteria)
                || !TruthCriteriaAbsent(ab.boardCriteria) || !TruthCriteriaAbsent(ab.multiCountCriteria))
            { NoteStructuredDamageHealWave4Drift(card.Id, "ability 级 criteria 非空（本波不接管带闸门条件的行）"); return false; }
            if (ab.logic == null || ab.logic.Length != 1) { NoteStructuredDamageHealWave4Drift(card.Id, "logic 行数≠1"); return false; }
            var lg = ab.logic[0];
            if (lg == null) { NoteStructuredDamageHealWave4Drift(card.Id, "logic[0] 空"); return false; }
            if (lg.chosenAbility != w.Ca) { NoteStructuredDamageHealWave4Drift(card.Id, "ca 漂移 " + lg.chosenAbility); return false; }
            if (lg.playersAffected != 0 || lg.furtherMultiplier != 0 || lg.chanceOfHappening != 0 || lg.checkIfCasterInPlay != 0)
            { NoteStructuredDamageHealWave4Drift(card.Id, "pa/fm/chance/checkIfCasterInPlay 非零"); return false; }
            if (!TruthCriteriaAbsent(lg.multiplier)) { NoteStructuredDamageHealWave4Drift(card.Id, "multiplier 非空"); return false; }
            if (!DhW4CriteriaMatchesRow(lg.targetCriteria, w)) { NoteStructuredDamageHealWave4Drift(card.Id, "targetCriteria 与快照不一致"); return false; }
            if (!PilotTruthBuffNeutral(lg.buff) || !PilotTruthHandBuffNeutral(lg.handBuff) || !PilotTruthManaNeutral(lg.manaBuff) || !PilotTruthSummonNeutral(lg.summon))
            { NoteStructuredDamageHealWave4Drift(card.Id, "附带非本族载荷（buff/handBuff/manaBuff/summon）"); return false; }
            var d = lg.damage;
            if (d == null || d.valueOptions != w.ValueOptions || d.damageType != w.DamageType || d.minDamage != w.Amount || d.maxDamage != w.MaxAmount || !PilotTruthHealNeutral(lg.heal))
            { NoteStructuredDamageHealWave4Drift(card.Id, "damage 载荷与快照不一致（需 vo0/type0/min=max=1 且无同行 heal）"); return false; }
            // 旧正文通道对应性：本卡原文必须仍解析出恰好一条同相位/同视角的 at-turn 从句（旧通道本会为它建一条 unitJob）。
            // 这是「单 owner 接管的是同一条通道」的证据闸；原文变了 ⇒ 不接管、整条交回旧路（不猜）。
            var clauses = EffectText.AtTurnClauses(card.Desc);
            int hit = 0;
            for (int i = 0; i < clauses.Count; i++)
                if (string.Equals(clauses[i].Phase, w.AtTurnPhase, StringComparison.Ordinal)
                    && string.Equals(clauses[i].View, w.AtTurnView, StringComparison.OrdinalIgnoreCase)) hit++;
            if (hit != 1 || clauses.Count != 1)
            { NoteStructuredDamageHealWave4Drift(card.Id, "原文 at-turn 从句与快照不对应（命中=" + hit + " 总数=" + clauses.Count + "）"); return false; }
            plan = new StructuredDamageHealWave4Plan
            {
                Row = w, CardId = card.Id, TriggerNumber = w.TriggerNumber, AtTurnPhase = w.AtTurnPhase, AtTurnView = w.AtTurnView, Logic = lg,
            };
            return true;
        }

        /// <summary>
        /// 波4 at-turn 通道的 **shape owner**：返回 true 即「这张卡的这条 at-turn 通道归 B02 结构化」——
        /// `ResolveAtTurn` 对 true 的卡**不再解析旧正文**（无论本刻运行态是否满足触发上下文，都不回落旧路）。
        /// 只认表内卡 + 严格形状闸；其余 at-turn 卡一律 false（逐字旧路）。
        /// </summary>
        internal static bool StructuredDamageHealWave4OwnsAtTurn(CardDef card, string phase)
        {
            StructuredDamageHealWave4Plan p;
            return TryGetStructuredDamageHealWave4Plan(card, phase, out p);
        }

        /// <summary>
        /// 波4 运行态上下文闸（对应原版 `CardAbility__IsRightContext.c` 的 `Play(0)` + `IsInPlay`）：
        /// 在场（IsAlive ∧ 未进将死队列）∧ 非残骸 ∧ 不是「不在场待死残骸」第三支。
        /// 不在场 / 将死 / 残骸 ⇒ 本次**不建结构化作业**（旧正文也不跑 = 单 owner）。
        /// </summary>
        internal static bool StructuredDamageHealWave4CanFireAtTurn(BattleContext ctx, UnitState u, bool notInPlayBranch)
        {
            if (ctx == null || u == null || u.Card == null) return false;
            if (notInPlayBranch) return false;
            if (!u.IsAlive || ctx.IsPendingDeath(u)) return false;
            if (u.IsRemnant) return false;                 // 原版 IsRightContext case 0：*(char*)(card+0x65)==0
            if (EnoughPendingDamageToDie(u)) return false;
            return true;
        }

        public static bool StructuredDamageHealWave4OwnsAtTurnForTest(CardDef card, string phase)
        {
            return StructuredDamageHealWave4OwnsAtTurn(card, phase);
        }

        public static bool StructuredDamageHealWave4CanFireAtTurnForTest(BattleContext ctx, UnitState u, bool notInPlayBranch)
        {
            return StructuredDamageHealWave4CanFireAtTurn(ctx, u, notInPlayBranch);
        }

        // ==========================================================================================
        //  目标解算：直接复用波3已实装的 ta10 语义（唯一一份：TargetCriteriaEval.Matches / cond220 / PlayOrder 池序 / random maxTargets）
        // ==========================================================================================
        //
        // 不复写第二套筛选：把波4行投影成波3解析器的只读行视图（ta=10 + cond/ex + maxTargets/selectMethod + Logic），
        // 交 `ResolveStructuredDamageHealWave3Targets` 执行。该解析器对 ta10 的全部行为：
        //   · set = EnvActingCriteriaFromTruth(Logic.targetCriteria)（truth 36 格 → CountSetSpec）；
        //   · cond = ConditionSpec{ Ability=0, Logic=0, Role="target", Condition=220, Exclude=true } ⇒ TargetCriteriaEval.Matches 逐候选；
        //   · 候选 = 双方棋盘存活单位 + 双方督军去重，按 sideOverride 判敌方/兵种/残骸；`excludeCondition=1` 的真值语义见 ConditionEval case220；
        //   · 池序 = PlayOrder 升序；maxTargets=1 且 selectMethod=0：候选>1 时 `ctx.GetRandomInt(0,copy.Count)` 取 1（只掷一次）。
        // 返回 null = 判不了（整行不结算，不半打）；空表 = 本刻无合法目标。
        static StructuredDamageHealWave3Plan DhW4AsWave3ResolverView(StructuredDamageHealWave4Plan plan)
        {
            var r = plan.Row;
            return new StructuredDamageHealWave3Plan
            {
                Row = new StructuredDamageHealWave3Row
                {
                    CardId = plan.CardId, TriggerNumber = r.TriggerNumber, Keyword = null, Ca = r.Ca, Ta = r.Ta,
                    Amount = r.Amount, MaxAmount = r.MaxAmount, DamageType = r.DamageType, ValueOptions = r.ValueOptions,
                    FriendlyUnits = r.FriendlyUnits, EnemyUnits = r.EnemyUnits, IncludeHero = r.IncludeHero, IncludeMinions = r.IncludeMinions,
                    IncludeRemnants = r.IncludeRemnants, ConditionsFilter = r.ConditionsFilter, ExcludeCondition = r.ExcludeCondition,
                    MaxTargets = r.MaxTargets, TargetSelectMethod = r.TargetSelectMethod,
                },
                CardId = plan.CardId, TriggerNumber = r.TriggerNumber, Ca = r.Ca, Ta = r.Ta, Keyword = null, TacticLane = false, Logic = plan.Logic,
            };
        }

        static List<UnitState> DhW4ResolveTargets(BattleContext ctx, int owner, UnitState carrier, StructuredDamageHealWave4Plan plan)
        {
            return ResolveStructuredDamageHealWave3Targets(ctx, owner, carrier, null, DhW4AsWave3ResolverView(plan));
        }

        // ==========================================================================================
        //  执行体（唯一生产调用点 = EffectResolver.AtTurnUnitJobDeferred 的 `j.StructuredDamageHealWave4` 支）
        // ==========================================================================================

        /// <summary>
        /// AM67 的 at-turn 结构化结算：重验形状闸 → 目标解算 → 写回广播事件目标 → 逐目标走唯一 `Hurt`。
        /// 返回实际命中数（hits；0 = 无合法目标/判不了/载体缺 owner）。⛔ 不回落 ResolveOps、不掷数值骰（vo0 min==max）。
        /// </summary>
        internal static int ExecuteStructuredDamageHealWave4AtTurnUnit(BattleContext ctx, int owner, UnitState carrier, string label)
        {
            if (ctx == null || carrier == null || carrier.Card == null) return 0;
            StructuredDamageHealWave4Plan plan;
            if (!TryGetStructuredDamageHealWave4Plan(carrier.Card, "turn_end", out plan)) return 0;   // 建作业时已过闸；truth 静态，此处只作防御
            int seat = owner;
            if (seat != 0 && seat != 1)
            {
                seat = carrier.OwnerSeat >= 0 ? carrier.OwnerSeat : -1;
                if (seat < 0) { int found; FindUnit(ctx, carrier, out found, out _); seat = found; }
            }
            if (seat < 0) { ctx.Log("⚠️ B02 波4结构化：" + carrier.Name + " 找不到 owner ⇒ 本行不结算"); return 0; }
            StructuredDamageHealWave4ExecutionsForTest++;
            var w = plan.Row;
            string by = string.IsNullOrEmpty(label) ? ("结构化W4·" + plan.CardId + "·TurnEnd") : ("结构化W4·" + plan.CardId + "·" + label);
            var targets = DhW4ResolveTargets(ctx, seat, carrier, plan);
            if (targets == null || targets.Count == 0)
            {
                ctx.Log(by + "：`chosenAbility 10`（doDamage，truth 结构化波4·trigger" + plan.TriggerNumber + " TurnEnd）⇒ 0 个合法目标，不结算");
                return 0;
            }
            // 原版 PlayAbility→PlayAnim(possibleTargets) 的落点：广播那一拍发的 TurnEnd 事件在结算这一拍补目标（只填第一个；此刻目标还活着，FindSlot 取格号）。
            NoteTriggerTargetSink(ctx, targets);
            int hits = 0;
            for (int i = 0; i < targets.Count; i++)
            {
                var t = targets[i];
                if (t == null || !t.IsAlive) continue;
                // 原版 ca10：vo0 min==max=1 一次算值、不掷骰；逐目标同一份 DealMultiDamage。护甲/护盾/免疫/将死/死亡广播全走唯一口 Hurt。
                Hurt(ctx, t, w.Amount, by + "·伤害", actingCard: carrier, deathType: DeathTypeOfSource(ctx, w.DamageType), kind: DamageKind.Spell);
                hits++;
            }
            ctx.Log(by + "：`chosenAbility 10`（doDamage，truth 结构化波4·固定值 " + w.Amount + "，type" + w.DamageType + "/vo" + w.ValueOptions
                  + "；targetSelectMethod" + w.TargetSelectMethod + " 随机取 " + w.MaxTargets + "，cond" + w.ConditionsFilter + "/ex" + w.ExcludeCondition
                  + "）⇒ 对 " + hits + "/" + targets.Count + " 张结算"
                  + "（原版 `RawCardScript__TriggerAbilities.c:108/207` → `AbilityLogic__PlayAbility.c:1461-1508` → `DealMultiDamage`；伤害口 = `RuleCore.Hurt`）");
            return hits;
        }
    }
}
