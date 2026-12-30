// EnchantmentExecutor_B478R4.cs — 会话479 · T7 · W5 trigger90 `OtherUnitDeath`（DA55 Wages of Retribution）的通用非环境附魔模板派发口
//
// ── 范围与唯一 owner ────────────────────────────────────────────────────────────────────────────
//   · 只处理**已放回 W5 白名单**且 `SpellType == 0` 的附魔模板在 trigger90 上的行（`StructuredSpecialBuffTemplateDispatchEnabled` 为真；
//     目前 = DA55 的 `41642ef512a2dbf42889c51fff3a8aaa`，唯一行 ab0/lg0 ca60 ta20 pa10）。其它模板（SAU53 Undying Legions 等未放回者）一条都不碰。
//   · 入口 = `EnchantmentExecutor_B478.RunGenericB478OnPlayOrDeploy` 的 `WhenEventKind.Die` 分支（生产 Die 广播 = `RuleCore.CleanupDeaths` 的
//     `BroadcastWhen(Die, …)` → `EffectResolver.BroadcastWhenCore:10255` 那一行本来就无条件调的同一入口）。
//     残骸**被摧毁**的原版第二次死亡在 `RuleCore.CleanupDeaths` 的 `if (u.IsRemnant)` 早期支：那里没有 `BroadcastWhen(Die)`，本文件在同一物理行追加**只喂本通用口**的调用
//     （零行数变化；不广播给旧文本监听器、不改它们的既有行为）。
//   · 行执行**不另造第二套**：`B478RunGenericForCarrier` → `RunEnvB466RunAbility` → `RunEnchantmentLogicRows`（B115）→ ca60 `RunManaBuffRowOfEnchantment`
//     → `ProcessManaBuffForSide`（属性优先序 questPoints → `DoFactionResource(ctx, side, …, "quest")` → `QuestPointThreshold` 既有里程碑/扣阈值）。
//
// ── 原版 / truth 实读（cards_truth.json、enchantment_templates.json、cards_engine.json、d:/2/tools/cpp2il/out_il2csharp/Assembly-CSharp、decomp_full）──
//   · 外层 DA55：manaCost 3 · cardType20/spellType0 · abilities[0] trigger0 · logic[0] chosenAbility30 buffOthers · targetCriteria{ta120 friendlyHero}
//     · buff{buffType12 enchantment m_PathID 5500860342435260374 effectText "EffectWagesRetribution"} · until* 五位全 0（永久）。
//     engine DA55.enchantment = {buffEffect,ab0,lg0,buffType12,trigger0,ta120,token 41642ef5…}。W5 真打时由 `RunStructuredSpecialBuffTacticBody`
//     单挂外层到己方督军（`Enchantments.Attach`，untilEndOfTurn:false）；旧 `PersistentEffects` 路不再登记（单 owner）。
//   · 模板 41642ef5…（name "Wages of Retribution"，cardType20，spellType0）：abilities[0].trigger = 90 `OtherUnitDeath`；
//     **ability 级 targetCriteria** = `{targetsAffected:10(allFiltered), enemyUnits:1, includeMinions:1, includeRemnants:1}`（其余 0；无 actingCardCriteria / boardCriteria / multiCountCriteria / abilityContext=0）。
//     logic[0] = ca60 buffMana · pa10 · ta20 · fm0 · manaBuff{manaAmount:1, friendlyPlayer:1, enemyPlayer:0, questPoints:1, createMana/refillMana/spiritStoneMana/faithMana/psychic/plasma/untilEndOfTurn 全 0}。
//   · 原版 `RawCardScript__OnMinionDeath.c:7-24`（IL2CSharp RawCardScript.OnMinionDeath:1406-1429 逐句）：
//       thisCard != deadCard ⇒ `OnTrigger(OtherUnitDeath(90), manager, thisCard=观察者, actingCard=攻击/来源卡, deadCard=死者, null)`；
//       thisCard == deadCard ⇒ 只发 ThisUnitDeath(80)/Unstable(81)（不是 90）。
//   · 原版 `BattleManagerSupport.BroadcastDeadUnit`（out_il2csharp BattleManagerSupport.cs:282-318；decomp_full 同名 .c:82-145）：
//       遍历 `manager.unitsInPlay`，只对 `IsInPlay()` 且 `!= battleAction.actingCard` 的在场卡调 `ResolveDeadCard` ⇒ 普通/翻面死亡时**除来源卡（凶手）本人外**的全场卡（含双方督军格）都会收到 90。
//       ⚠️ 这是原版形状（含「凶手 = 载体本人 ⇒ 它自己不作为观察者」这一格），照抄、不自行放宽。
//   · 原版 `CardAbility.CanTriggerAbility`（decomp_full 同名 .c:130-141）：acting 闸后是
//       `FilterMethods.CheckIfMeetsCriteria(thisCard=观察者, evaluatedCard=targetCard, targetCard, ability.targetCriteria(+0x30))`
//       ⇒ DA55 的 enemy/minions/remnants 筛的是 **deadCard**，`enemyUnits` 相对观察者 `thisCard.isPlayer`（= 载体属主 owner）。
//       `CardAbility.IsRightContext`：abilityContext 0 ⇒ 载体须在场上存活（待死不算）。
//   · 资源模型：`AbilityLogic.PlayAbility` ca60 的 `manaAmount *= fm`（fm0⇒按1，既有 B115 同式）；此处 `friendlyPlayer=1` 相对载体 owner ⇒ 只给载体属主一侧；
//     `ProcessManaBuff` 的 else-if 链里 questPoints 优先于 create/refill 能量 ⇒ 本行**只** +1 任务点，不改能量/上限/对方；`questPoints` 满阈值由既有 `QuestPointThreshold` 扣减并记里程碑。
//   · 残骸两次死亡：原版 `CardScript.CheckIfDead`（out_il2csharp CardScript.cs:8691-8910）对 `HasToTransformIntoRemnant && !isRemnant` 的部队先 TriggerUnitBacklashActions 再排队变残骸；
//     对 `isRemnant` 的残骸被摧毁同样置 waitingToDie 并 TriggerUnitBacklashActions ⇒ 两次都进 `_ResolveBacklash → BroadcastDeadUnit`，两次都是 90 观察者事件。
//     模板的 `includeMinions:1 + includeRemnants:1` 正对应「部队死亡（含翻面那一次）」与「残骸被摧毁（第二次）」都算。本文件两处生产入口分别接住它们。
//
// ── 为什么需要独立闸（不改 B466 原闸）────────────────────────────────────────────────────────────
//   `EnvB466AbilityGate` 是环境模板（spellType200）落地时的回退闸，对 ability 级 targetCriteria 非空一律判「本回退未实现 ⇒ null 缺口」；
//   DA55 truth 恰是非空的 `{ta10,enemyUnits1,includeMinions1,includeRemnants1}` ⇒ 直接复用会把整张模板当缺口跳过。
//   本文件 `B478R4OtherUnitDeathAbilityGate` 只服务 trigger90，其余闸格逐项沿用同一套既有实现：`EnvB466TruthAbility` 读 truth ·
//   `EnvActingCriteriaFromTruth`（B115）转 36 格 · `TargetCriteriaEval.Matches`（全仓唯一 CheckIfMeetsCriteria 复刻）对 **targetCard=死者** 求值（`sideOverride = deadOwner`：
//   死者已摘棋盘/或已是残骸，SideOf 现查不到；归属在 Die 广播入口由 RuleCore 的 p 传入）· `EnvB466BoardCriteria` · `RunEnvB466RunAbility`。
//   actingCardCriteria 若语义非空也按 B466 同形求值；未实现的格子（excludeEnchantments、target 的 cond/ex 非零、multiCount、未知 context）照 B466 纪律回 null + 一次缺口出声，不猜。
//
// ── 三态闸 / 归属 ────────────────────────────────────────────────────────────────────────────────
//   true = 放行并执行；false = 明确不满足（静默跳过）；null = 判不了（`NoteEnvB466GateGap` 出声 + 跳过）。
//   扫描双方棋盘每个在场 `UnitState` 的 `Instance.ActiveEnchantments`：载体属主 = 所在棋盘侧 p（= 原版 thisCard.isPlayer）。
//   跳过：死者本人（ReferenceEquals deadCard）· `actingCard`（原版棋盘跳排除来源卡）· `ctx.IsPendingDeath(u)`（待死 = IsInPlay 假；同批多死时的另一个待死载体不会诈尸触发）。
//   每个载体每件模板每条 trigger90 ability 恰过一次闸 → 一次 `RunEnvB466RunAbility`；`allSpent` 附魔（buffType15/16 花掉）跳过同原版。
//   本口只同步改任务点（DoFactionResource 入 Events/Signals），不重新广播 Die、不入新死亡触发 ⇒ 不递归。
//
// ── 爆半径 / 灭自证 ──────────────────────────────────────────────────────────────────────────────
//   · `StructuredSpecialBuffTemplateDispatchEnabled` 恒假/删白名单 ⇒ 本口零命中，DA55 真打后敌人死亡任务点不动（B479_SpecialBuffR4_Assert POS 红）；
//   · 去掉 `SpellType != 0` 闸 ⇒ 环境模板（BL60 Daemonic Feast 等）会被本口与 `RunWhenEventActiveEnvManaRows` 双发（口径分叉；现池环境模板不走本口）；
//   · 去掉 `ReferenceEquals(u, actingCard)` ⇒ 原版「凶手本人不作观察者」负例红；
//   · 去掉 `ctx.IsPendingDeath(u)` / gate 的载体存活检查 ⇒ 同批已死的附魔载体仍发任务点；
//   · gate 把 enemyUnits 忽略或改成 friendlyUnits ⇒ 友军死亡负例红 / 敌军死亡正例红；
//   · gate 不判 targetsAffected/includeMinions ⇒ 督军/非法目标也会过；去掉 `includeRemnants` 透传 ⇒ 残骸被摧毁那一次不给（REM 段红）；
//   · 删 RuleCore.CleanupDeaths `if (u.IsRemnant)` 支的调用 ⇒ 残骸第二死不给任务点（REM.remnantDestroyed 红）；
//   · 把 ca60 改走能量分支 / 忽略 questPoints ⇒ 断言里「只任务点+1、能量不动」红。
using System.Collections.Generic;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        /// <summary>**trigger90 `OtherUnitDeath`**（会话479 · T7）：真实死亡广播的通用非环境模板派发。
        /// <para>`who` = 死者属主（`RuleCore.CleanupDeaths` 的 `p`，原版 `deadCard.isPlayer`）；`deadCard` = 死者（`BroadcastWhen(Die)` 的 `subject`）；
        /// `actingCard` = 击杀/来源卡（`BroadcastWhen(Die)` 的 `actingCard`，可空）。</para>
        /// <para>观察者 = 双方棋盘中除死者本人与 `actingCard` 外的在场（非待死）单位；actingCard 原样作为 `AbilityData.actingCard` 下传，`targetCard` = 死者。</para></summary>
        internal static int RunGenericB478R4OtherUnitDeath(BattleContext ctx, int who, UnitState deadCard, UnitState actingCard)
        {
            if (ctx == null || ctx.IsOver || ctx.Players == null || ctx.Players.Length < 2) return 0;
            if (who != 0 && who != 1) return 0;
            if (deadCard == null || deadCard.Card == null) return 0;
            if (_structuredSpecialBuffRows.Length == 0) return 0;      // 白名单空 ⇒ 一声不响
            int done = 0;
            for (int p = 0; p < 2; p++)
            {
                var ps = ctx.Players[p];
                var board = ps != null ? ps.Board : null;
                if (board == null) continue;
                for (int s = 0; s < board.Length; s++)
                {
                    var u = board[s];
                    if (u == null || u.Instance == null) continue;
                    if (ReferenceEquals(u, deadCard)) continue;                      // RawCardScript.OnMinionDeath：thisCard == deadCard 走 80/81，不是 90
                    if (actingCard != null && ReferenceEquals(u, actingCard)) continue; // 原版 BroadcastDeadUnit 棋盘跳：unitsInPlay[i] != battleAction.actingCard
                    if (ctx.IsPendingDeath(u)) continue;                             // 原版该跳先判 IsInPlay()：waitingToDie(5) 不算
                    var got = new List<string>(2);
                    string label = $"otherunitdeath(dead「{deadCard.Name ?? "?"}」owner=P{who}"
                                 + $", acting「{(actingCard != null ? (actingCard.Name ?? "?") : "<null>")}」)";
                    done += B478RunGenericForCarrier(ctx, u, p, s, 90, "OtherUnitDeath", actingCard, deadCard, label, got,
                                                     null, -1, who);
                }
            }
            return done;
        }

        /// <summary>trigger90 专用 ability 闸（三态）。对 DA55：truth abilities[0].trigger=90 · abilityContext=0 ⇒ 载体存活/非待死 ·
        /// targetCriteria `{ta10,enemyUnits1,includeMinions1,includeRemnants1}` 对 targetCard=死者求值（owner=载体属主，死者侧 = deadOwner）。
        /// 仅服务已在场的非环境附魔模板行；未实现的形格回 null 出声。</summary>
        static bool? B478R4OtherUnitDeathAbilityGate(BattleContext ctx, int owner, UnitState carrier, CardDef card, int ab,
                                                     UnitState actingUnit, UnitState targetUnit, int deadOwner, out string why)
        {
            why = null;
            if (card == null || carrier == null) { why = "卡/载体缺失"; return null; }
            var a = EnvB466TruthAbility(card, ab, 90, out why);
            if (a == null) return null;
            // ① abilityContext（原版 CanTriggerAbility.c:126 IsRightContext；trigger90 不在 skip 表）—— 与 B466 同口径：只接 Play(0)/未知 + 载体在场存活。
            int actx = a.abilityContext;
            if (actx != CardDef.AbilityContextUnknown && actx != 0)
            { why = $"cards_truth abilities[{ab}].abilityContext={actx}（本 trigger90 口只判 Play(0)）"; return null; }
            if (carrier.Instance == null || !carrier.IsAlive || ctx.IsPendingDeath(carrier))
            { why = $"abilityContext=Play(0) 但载体「{carrier.Name ?? "?"}」不在场/已死/待死"; return false; }
            if (a.randomAbilityChoice != 0) { why = $"abilities[{ab}].randomAbilityChoice={a.randomAbilityChoice}（随机选一条 ability）未实现"; return null; }
            // ② actingCardCriteria（truth 模板多数没有；有则同 B466 的 UnitState 求值形）。
            var act = a.actingCardCriteria;
            if (!TruthCriteriaAbsent(act))
            {
                if (act.excludeEnchantments != null && act.excludeEnchantments.Length > 0)
                { why = $"abilities[{ab}].actingCardCriteria 带 excludeEnchantments（truth 只有 m_PathID）"; return null; }
                if (actingUnit == null) { why = $"abilities[{ab}] 有 actingCardCriteria，但本次没有 actingCard（来源卡）"; return null; }
                var actSet = EnvActingCriteriaFromTruth(act);
                CardDef.ConditionSpec actCond = null;
                if (act.conditionsFilter != 0 || act.excludeCondition != 0)
                    actCond = new CardDef.ConditionSpec { Ability = ab, Logic = -1, Role = "acting", Condition = act.conditionsFilter, Exclude = act.excludeCondition != 0 };
                string actGap;
                bool? actOk = TargetCriteriaEval.Matches(ctx, owner, actSet, actingUnit, actCond, thisCard: carrier, targetCard: targetUnit,
                                                         out actGap, actingCard: actingUnit);
                if (actOk == false) { why = $"abilities[{ab}].actingCardCriteria 不满足：actingCard「{actingUnit.Name ?? "?"}」不是候选（owner=P{owner}）"; return false; }
                if (actOk == null) { why = actGap ?? $"abilities[{ab}].actingCardCriteria 判不了"; return null; }
            }
            // ③ ability 级 targetCriteria：原版 CheckIfMeetsCriteria(thisCard=观察者, evaluatedCard=targetCard(死者), targetCard, ability.targetCriteria)。
            var tc = a.targetCriteria;
            if (!TruthCriteriaAbsent(tc) && tc != null && tc.targetsAffected != 0)
            {
                if (targetUnit == null) { why = $"abilities[{ab}].targetCriteria 需要 targetCard（死者），本次为空"; return null; }
                if (deadOwner != 0 && deadOwner != 1) { why = $"abilities[{ab}].targetCriteria 需要死者归属侧，本次 deadOwner={deadOwner}"; return null; }
                if (tc.excludeEnchantments != null && tc.excludeEnchantments.Length > 0)
                { why = $"abilities[{ab}].targetCriteria 带 excludeEnchantments（truth 只有 m_PathID）"; return null; }
                if (tc.conditionsFilter != 0 || tc.excludeCondition != 0)
                { why = $"abilities[{ab}].targetCriteria 带 conditionsFilter/excludeCondition（本口未接死者条件求值）"; return null; }
                var set = EnvActingCriteriaFromTruth(tc);
                string gap;
                // sideOverride = deadOwner：死者已摘棋盘（真死）或本就不是棋盘上活手（残骸摧毁支），归属取 Die 广播入口的 who = 原版 deadCard.isPlayer。
                bool? ok = TargetCriteriaEval.Matches(ctx, owner, set, targetUnit, null, thisCard: carrier, targetCard: targetUnit,
                                                      out gap, sideOverride: deadOwner, actingCard: actingUnit);
                if (ok == false)
                {
                    why = $"abilities[{ab}].targetCriteria 不满足：deadCard「{targetUnit.Name ?? "?"}」(owner=P{deadOwner}) 不是载体 owner=P{owner} 的合格目标";
                    return false;
                }
                if (ok == null) { why = gap ?? $"abilities[{ab}].targetCriteria 判不了"; return null; }
            }
            if (!TruthCriteriaAbsent(a.multiCountCriteria)) { why = $"abilities[{ab}].multiCountCriteria 语义非空，本口未实现"; return null; }
            // ④ boardCriteria（读 cards_truth 原文五格；Wages 无 board 条件 ⇒ EnvB466BoardCriteria 全 0 早退 true）。
            var rawCard = EnvB466TruthCard(card);
            if (rawCard == null || rawCard.abilities == null || ab >= rawCard.abilities.Length || rawCard.abilities[ab] == null)
            { why = $"abilities[{ab}]：cards_truth 原文里查不到该模板的 boardCriteria（rawCard={(rawCard != null)}）"; return null; }
            var rawAb = rawCard.abilities[ab];
            if (rawAb.trigger != 90) { why = $"abilities[{ab}]：cards_truth 原文 trigger={rawAb.trigger} ≠ 90"; return null; }
            var bc = rawAb.boardCriteria;
            if (bc != null)
            {
                bool? bcOk = EnvB466BoardCriteria(ctx, owner, bc, actingUnit, targetUnit, out why);
                if (bcOk != true) { if (why != null) why = $"abilities[{ab}].boardCriteria：{why}"; return bcOk; }
            }
            return true;
        }
    }
}
