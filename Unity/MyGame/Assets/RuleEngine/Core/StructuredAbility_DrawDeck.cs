// StructuredAbility_DrawDeck.cs — 会话 473 · B06「抽牌/牌库流转族」波 1（ca0 drawCard · 纯抽牌正文）
//
// 目标：把 truth（cards_truth.json → CardAbilitiesTruth）里的**普通 ability 抽牌行**
//   纳入结构化数据驱动直派：本族总盘 = normal ca0 81 行 / ca270 7 / ca420 5 / ca300 4 / ca301 2 / ca470 1 = 100 行 / 81 卡。
//   本文件是**分批竖切**：只接管能用形状闸证明与原版同语义、且能用既有原语 `RuleCore.Draw` 直接落实的行。
//   · 波 1（本表 1 行 / 1 卡）：**打出时正文通道（trigger 0）· 整条正文只有 ca0 drawCard{playersAffected=10, furtherMultiplier=N}，
//     无任何其他载荷 / 目标表 / 乘数 / 条件 / 兄弟 ability / 付费组 / 附加条件**（truth 与旧正文解析双重唯一的 UM36 英雄的休息）。
//       张数 = `furtherMultiplier > 0 ? furtherMultiplier : 1`（原版 `local_178` 基数 1 × furtherMultiplier；0 = 不放大）。
//   · 其余 80 行 ca0（多指令连段、带 buff/damage/manaBuff 等兄弟载荷、牌库定向检索 ta=65、multiplier 动态张数、
//     法术/单位/英雄的非正文触发通道、与 Spirit/Faith/Codex 等旧正文附加条件耦合的正文）+ 19 行其它 ca 一律不抢旧路
//     （照旧 EffectText.Parse → ResolveOps / 既有触发链）。
//
// ── 原版第一权威（`d:/2/tools/decomp_full/`，本批现读）──────────────────────────────────────────────
//   · 张数（`AbilityLogic__PlayAbility.c:181-237`）：先按乘数表 `multiplier(+0x30)` 的 targetsAffected(+0x10) 求基数：
//       `ta == 0` ⇒ `local_178 = 1`（`:189-191`）；`ta ∈ {210,220}` ⇒ 逐目标累加 trait 值（`:194-224`）；其余 ⇒ 乘数目标表个数（`:232`）。
//     再看 `furtherMultiplier(+0x38)`：`> 0` 才 `local_178 *= furtherMultiplier`（`:235-237`）。
//     本波形状闸要求 multiplier 全空（ta==0）⇒ 基数恒 1；fm 0 ⇒ 1 张，fm=N ⇒ N 张。
//   · ca0 分支（`AbilityLogic__PlayAbility.c:1439-1454`，case 0）：
//       pa(+0x20) ∈ {0 Both, 10 Self} ⇒ 先对**施放者所在方** `AddDrawCard(..., side=actingCard.isPlayer, local_178, targets, ...)`（`:1440-1445`）；
//       pa ∈ {0 Both, 20 Enemy} ⇒ 再对**另一方** `AddDrawCard(..., side=(actingCard.isPlayer == 0), local_178, ...)`（`:1446-1452`）。
//       ⇒ pa=10 只己方抽；pa=20 只敌方抽；pa=0 双方都抽，顺序＝先己方后敌方；其它 pa 值两支都不命中（什么都不抽）。
//   · 抽法（`AbilityLogic__AddDrawCard.c:19-40`，plain 支）：`targetCriteria(+0x28)` 的 targetsAffected(+0x10) == 0 时，
//       `param_5`（= local_178）回依次 `BattleManager__AddDrawCard`（`:27-33`）——每张一条入队抽牌动作（`BattleManager__AddDrawCard.c:29,97`
//       建 `BattleAction` 后 `AddAutoActionToQueue`），随后才 `GetNextCardsInDeck(manager, side, count, 0)` 记账（`:34-39`）。
//       `AddDrawCard.c:42-68` 的 else 支是 `targetCriteria.ta != 0`（如 65 = 牌库里的指定牌）的定向抽牌，**本波不接管**。
//   · 实际抽牌/疲劳/手牌上限不在 PlayAbility 内：由既有唯一原语 `RuleCore.Draw`（Core/RuleCore.cs:3059）承担 ——
//       牌库顶进手（`MoveDeckTopToHand`：空牌库→疲劳递增 + 对督军结算疲劳伤害；手牌上限满→新抽的那张进弃牌堆）、
//       `WhenEventKind.Draw` 广播、本回合抽到记账、`EvtKind.Draw` 信号；其原版判据（`BattleManager._ResolveDrawCard_d__432__MoveNext.c:282-295` /
//       `PlayerHand._AddDrawnCardToHand_d__37__MoveNext.c:110-142` / `BattleManager._ResolveFatigue_d__587__MoveNext.c`）与既有 30+ 调用点共用，本文件不另写第二套。
//
// ── 为什么本波只挂战术/防御正文路（`PlayTacticBodyDeferred`），以及哪些「看起来纯」的正文被刻意排除 ──────
//   · 表内 UM36 是 tactic（type=20），被接管的通道是它的 trigger0「打出时正文」：`RuleCore.PlayCard → PlayTacticCore →
//     PlayTacticBodyDeferred → RunTacticBodyOpsWithDrawDeckOwner`。命中本表 ⇒ 结构化执行 draw；**不再**调用 `ResolveOps`。
//     未命中 / 漂移 ⇒ 转回既有 `RunTacticBodyOpsWithDamageHealOwner`（B02 自己的形状闸，未命中再逐字走旧 `ResolveOps`）。
//   · 单 owner：本文件只在**入队后的正文那一拍**替换正文结算；`DispatchCardAbilityRows` 的 ca380/ca320 卡级派发、
//     战术正文之后的进弃牌堆、巧技/典籍/突进等尾部都保持原样（UM36 truth 只有一条 ability、无 ca380/ca320）。
//     若 play 时带 Synapse 的 chosen（突触重复走旧 ops），与 B02 同口径让路：`OwnsTacticBody` 返回 false，保持单 owner。
//   · ⚠️ **旧正文 ops 不只装 truth 的 ca0 行**：它还把卡面上的 `Spirit N:` / `Faith N:` 付费组、`Codex:` 条件段等一起解析成 op，
//     由 `ResolveOps` 扣资源 / 置 `paidFlags` / 判条件，之后 `EmitTacticAbilityUseTriggers` 等尾部再按这些结果发 600/605 触发。
//     本轮 B06 波 1 若对这类卡整段跳过 `ResolveOps`，那部分会静默失效（不是本族可独立接管的纯抽牌）。故**刻意不纳**：
//       · ASH53 夺回星辰 / Reclaim the Stars：truth trigger0 是纯 {ca0,pa10,fm5}，但卡面还有 `Spirit 5: 降低它们的费用 5 点`
//         （truth ab1 trigger600 Spirit5 ca30）—— 旧路在 ResolveOps 里把它当付费组先扣 Spirit、置 paidFlags，再由尾部发 600；跳过即断。
//       · dcbd…（Master Tactician 战术大师）：truth trigger0 是纯 {ca0,pa10}，但卡面还有 `Codex: 本回合你的战将获得 Armour 1`
//         （truth ab1 trigger145 ca30）—— 引擎把战术卡的 `Codex:` 当旧正文条件段（EffectText `codex:` → ConditionKind energyzero，
//         在 ResolveOps 内判「能量为 0」后结算）；跳过即丢这条通道。
//     这两张（以及所有带其它 trigger/criteria/载荷的 ca0 卡）留给后续「组合正文 / 跨通道尾部」波次，由对应批的 owner 共同接管。
//   · 不接关键词/数值触发队列（`StructuredPilotOwnsKeyword/TriggerNumber`）：波 1 表内没有走那些通道的行。
//     白名单 15 例里的 DA8(Slay→己方抽1) / UM69(Strike→己方抽1) 仍是第一代 pilot 的 owner（回归照旧），本表不重复登记。
//
// ── 表（1 行 / 1 卡；官方主池 tactic，truth 现读于会话 473）──────────────────────────────────────────
//   UM36   英雄的休息 / Hero's Respite    trigger0 ab0 lg0: {ca:0, pa:10, furtherMultiplier:2} ⇒ 己方抽 2。
//       卡面/引擎投影：单 ability、无 keywords、无附加条件/付费组；truth 全文 = abilities:[{trigger:0, logic:[{chosenAbility:0, playersAffected:10, furtherMultiplier:2}]}]。
//   ⛔ 别按名字/前缀批量放行；新增一行必须先给出同等形状证据并更新 `_tmp_view/s473_battle/b06w1/notes.md`。
//
// ── 灭自证（改哪一句会红 → Editor/B473_DrawDeck_Assert.cs）─────────────────────────────────────────
//   · 删表行 / 改 DrawCount ⇒ DATA 或正例手牌/牌库读数红；
//   · 把 `StructuredDrawDeckOwnsTacticBody` 改成恒 true（不看表）⇒ NEG.AM54/ASH53 等旧抽牌战术被抢 ⇒ Exec≠0 红；恒 false ⇒ 正例 Exec=0 红；
//   · 让旧路也跑（在命中分支不 return 而继续 ResolveOps）⇒ 手牌/牌库读数翻倍 ⇒ 正例红；
//   · 漂移不回落（放过 fm/pa/额外载荷变化）⇒ DRIFT 断言红。
using System;
using System.Collections.Generic;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        /// <summary>一行已审计的「纯抽牌正文」truth 形状。字段值来自 live cards_truth 的审计快照（会话 473 盘点）。</summary>
        sealed class StructuredDrawDeckRow
        {
            public string CardId;
            public int TriggerNumber;
            public int Ca;
            public int PlayersAffected;
            public int FurtherMultiplier;
            public int DrawCount;
            public int AbilityIndex;
            public int LogicIndex;
        }

        internal sealed class StructuredDrawDeckPlan
        {
            public string CardId;
            public int TriggerNumber;
            public int Ca;
            public int PlayersAffected;
            public int FurtherMultiplier;
            public int DrawCount;
            public int AbilityIndex;
            public int LogicIndex;
            public CardAbilitiesTruth.LogicDto Logic;
        }

        static StructuredDrawDeckRow DrawDeckRow(string id, int furtherMultiplier, int abilityIndex = 0)
        {
            return new StructuredDrawDeckRow
            {
                CardId = id, TriggerNumber = 0, Ca = 0, PlayersAffected = 10,
                FurtherMultiplier = furtherMultiplier, DrawCount = furtherMultiplier > 0 ? furtherMultiplier : 1,
                AbilityIndex = abilityIndex, LogicIndex = 0,
            };
        }

        /// <summary>
        /// 会话 473 · B06 波 1 白名单（唯一一份，1 行 / 1 卡）。每行快照 = 原版 truth 的 trigger/ability/logic 形状。
        /// ⛔ 别按名字/前缀/通配批量放行；新增一行必须先有同等形状证据。
        /// </summary>
        static readonly StructuredDrawDeckRow[] _structuredDrawDeckRows =
        {
            DrawDeckRow("UM36", 2),                                 // 英雄的休息 / Hero's Respite · 打出：抽 2 张
        };

        /// <summary>结构化抽牌真实执行次数（只增；Editor 单 owner 灭自证用；⛔ 不参与规则）。</summary>
        public static int StructuredDrawDeckExecutionsForTest { get; private set; }
        public static void ResetStructuredDrawDeckForTest() { StructuredDrawDeckExecutionsForTest = 0; }

        /// <summary>波 1 表白名单张数（Editor/B473 用来对照 Matrix；⛔ 不参与规则）。</summary>
        public static int StructuredDrawDeckWhitelistCountForTest { get { return _structuredDrawDeckRows.Length; } }

        /// <summary>波 1 白名单卡 id 快照（Editor/B473 用来逐行验 owner；⛔ 不参与规则）。</summary>
        public static string[] StructuredDrawDeckIdsForTest()
        {
            var ids = new string[_structuredDrawDeckRows.Length];
            for (int i = 0; i < ids.Length; i++) ids[i] = _structuredDrawDeckRows[i].CardId;
            return ids;
        }

        static StructuredDrawDeckRow FindStructuredDrawDeckRow(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < _structuredDrawDeckRows.Length; i++)
                if (string.Equals(_structuredDrawDeckRows[i].CardId, id, StringComparison.Ordinal)) return _structuredDrawDeckRows[i];
            return null;
        }

        static readonly HashSet<string> _structuredDrawDeckDriftNoted = new HashSet<string>(StringComparer.Ordinal);

        static void NoteStructuredDrawDeckShapeDrift(string cardId, string why)
        {
            if (string.IsNullOrEmpty(cardId) || !_structuredDrawDeckDriftNoted.Add(cardId)) return;
            UnityEngine.Debug.LogWarning("[B06-DD] 结构化抽牌白名单卡「" + cardId + "」的 truth 形状与审计快照不符（" + why
                + "）⇒ 本卡整条回落旧路（⛔ 不半执行、不猜）。");
        }

        /// <summary>
        /// 严格形状闸：白名单卡 + live truth 与快照逐字段相等才返回 true；否则 false（旧路接管，并出声一次）。
        /// 本波只认「打出时正文」通道：整张卡 truth 里 trigger==0 的 ability 必须恰一条，且就是表里那一格、它的 logic 恰一行。
        /// </summary>
        static bool TryGetStructuredDrawDeckPlan(CardDef card, out StructuredDrawDeckPlan plan)
        {
            plan = null;
            if (card == null || string.IsNullOrEmpty(card.Id)) return false;
            var w = FindStructuredDrawDeckRow(card.Id);
            if (w == null) return false;
            var tc = CardAbilitiesTruth.Find(card.Id);
            if (tc == null || tc.abilities == null || tc.abilities.Length == 0)
            { NoteStructuredDrawDeckShapeDrift(card.Id, "truth 缺卡 / 无 abilities"); return false; }

            // trigger0 = ThisCardPlayed（打出时正文）。其它 trigger 的 ability 是别的通道（例：ASH53 的 Spirit5 / Master Tactician 的 Codex），
            // 不由本文件结算；但若多出一条 trigger0 的兄弟 ability（组合正文），整张卡的正文就不再是「纯抽牌」⇒ 不接管。
            int zeroCount = 0, zeroIndex = -1;
            for (int i = 0; i < tc.abilities.Length; i++)
            {
                var a = tc.abilities[i];
                if (a != null && a.trigger == 0) { zeroCount++; zeroIndex = i; }
            }
            if (zeroCount != 1 || zeroIndex != w.AbilityIndex)
            { NoteStructuredDrawDeckShapeDrift(card.Id, "trigger0 ability 数=" + zeroCount + " 首格下标=" + zeroIndex + "（快照=" + w.AbilityIndex + "）"); return false; }

            var ab = tc.abilities[zeroIndex];
            if (ab.triggerValue != 0 || ab.priority != 0 || ab.abilityContext != 0 || ab.randomAbilityChoice != 0)
            { NoteStructuredDrawDeckShapeDrift(card.Id, "ability 头字段非默认（triggerValue/priority/abilityContext/randomAbilityChoice）"); return false; }
            if (!TruthCriteriaAbsent(ab.actingCardCriteria) || !TruthCriteriaAbsent(ab.targetCriteria)
                || !TruthCriteriaAbsent(ab.boardCriteria) || !TruthCriteriaAbsent(ab.multiCountCriteria))
            { NoteStructuredDrawDeckShapeDrift(card.Id, "ability 级 criteria/条件非空（本波只接管无条件的纯抽牌正文）"); return false; }
            if (ab.logic == null || ab.logic.Length != 1)
            { NoteStructuredDrawDeckShapeDrift(card.Id, "trigger0 ability 的 logic 行数≠1（组合正文不归本波）"); return false; }
            var lg = ab.logic[0];
            if (lg == null) { NoteStructuredDrawDeckShapeDrift(card.Id, "logic[0] 空"); return false; }

            if (lg.chosenAbility != w.Ca)
            { NoteStructuredDrawDeckShapeDrift(card.Id, "chosenAbility 漂移 " + lg.chosenAbility + "（快照 " + w.Ca + "）"); return false; }
            if (lg.playersAffected != w.PlayersAffected)
            { NoteStructuredDrawDeckShapeDrift(card.Id, "playersAffected 漂移 " + lg.playersAffected + "（快照 " + w.PlayersAffected + "）"); return false; }
            if (lg.furtherMultiplier != w.FurtherMultiplier)
            { NoteStructuredDrawDeckShapeDrift(card.Id, "furtherMultiplier 漂移 " + lg.furtherMultiplier + "（快照 " + w.FurtherMultiplier + "）"); return false; }
            if (lg.chanceOfHappening != 0 || lg.checkIfCasterInPlay != 0)
            { NoteStructuredDrawDeckShapeDrift(card.Id, "chanceOfHappening/checkIfCasterInPlay 非零（概率/入场条件不归本波）"); return false; }

            // 目标表与乘数表必须语义全空：targetCriteria.ta==0（plain 抽牌顶 N 张；ta!=0 是定向抽牌，见 AddDrawCard.c:42-68），
            // multiplier.ta==0（基数恒 1；210/220 等动态张数不归本波）。
            if (!TruthCriteriaAbsent(lg.targetCriteria))
            { NoteStructuredDrawDeckShapeDrift(card.Id, "logic.targetCriteria 非空（定向抽牌/候选筛选不归本波）"); return false; }
            if (!TruthCriteriaAbsent(lg.multiplier))
            { NoteStructuredDrawDeckShapeDrift(card.Id, "logic.multiplier 非空（动态张数不归本波）"); return false; }

            // 其它兄弟载荷必须「全默认」（truth 省略的嵌套对象在 Unity JsonUtility 下会被物化成全零 DTO ⇒ 用值判空，⚠️ 别看 == null）。
            if (!PilotTruthDamageNeutral(lg.damage) || !PilotTruthHealNeutral(lg.heal) || !PilotTruthBuffNeutral(lg.buff)
                || !PilotTruthHandBuffNeutral(lg.handBuff) || !PilotTruthManaNeutral(lg.manaBuff) || !PilotTruthSummonNeutral(lg.summon))
            { NoteStructuredDrawDeckShapeDrift(card.Id, "同行带非默认兄弟载荷（damage/heal/buff/handBuff/manaBuff/summon）"); return false; }

            plan = new StructuredDrawDeckPlan
            {
                CardId = card.Id, TriggerNumber = w.TriggerNumber, Ca = w.Ca, PlayersAffected = w.PlayersAffected,
                FurtherMultiplier = w.FurtherMultiplier, DrawCount = w.DrawCount, AbilityIndex = w.AbilityIndex, LogicIndex = w.LogicIndex,
                Logic = lg,
            };
            return true;
        }

        /// <summary>战术/防御正文路 owner：白名单卡 + truth 形状闸通过（本波 1 张 tactic）。</summary>
        internal static bool StructuredDrawDeckOwnsTacticCard(CardDef card)
        {
            StructuredDrawDeckPlan p;
            return TryGetStructuredDrawDeckPlan(card, out p);
        }

        /// <summary>正文入口带 chosen 的版本：chosen 带 Synapse 时突触重复仍走旧 ops ⇒ 本次不行使结构化，保持单 owner（同 B02 口径）。</summary>
        internal static bool StructuredDrawDeckOwnsTacticBody(CardDef card, UnitState chosen)
        {
            if (!StructuredDrawDeckOwnsTacticCard(card)) return false;
            if (chosen != null && chosen.Has(KeywordTable.Synapse)) return false;
            return true;
        }

        public static bool StructuredDrawDeckOwnsTacticForTest(CardDef card) { return StructuredDrawDeckOwnsTacticCard(card); }
        public static bool StructuredDrawDeckOwnsTacticBodyForTest(CardDef card, UnitState chosen) { return StructuredDrawDeckOwnsTacticBody(card, chosen); }

        /// <summary>
        /// 战术/防御正文队列体的唯一分叉点（由 `EffectResolver.PlayTacticBodyDeferred` 原调用 B02 钩子的那一拍转来）。
        /// 命中本波 → truth 结构化执行器（不再跑正文 op）；否则原样转交 B02 的正文分叉（它未命中再逐字走旧 `ResolveOps`）。
        /// </summary>
        internal static void RunTacticBodyOpsWithDrawDeckOwner(BattleContext ctx, int p, CardDef card, List<EffectOp> ops, UnitState chosen,
                                                               List<string> unresolvedSink, bool[] paidFlags, List<BattleEvent> groupSinks, int[] groupOfOp)
        {
            if (StructuredDrawDeckOwnsTacticBody(card, chosen))
            {
                RunStructuredDrawDeckTacticBody(ctx, p, card, "结构化B06·" + (card != null ? (card.Id ?? card.Name) : "?") + "·tactic");
                return;
            }
            RunTacticBodyOpsWithDamageHealOwner(ctx, p, card, ops, chosen, unresolvedSink, paidFlags, groupSinks, groupOfOp);
        }

        /// <summary>战术/防御卡的纯抽牌正文：没有载体 UnitState；规则原语 = `RuleCore.Draw`（唯一抽牌口）。</summary>
        internal static int RunStructuredDrawDeckTacticBody(BattleContext ctx, int owner, CardDef card, string by)
        {
            if (ctx == null || card == null || owner < 0 || owner > 1) return 0;
            StructuredDrawDeckPlan plan;
            if (!TryGetStructuredDrawDeckPlan(card, out plan)) return 0;
            if (ctx.Players == null || ctx.Players.Length < 2 || ctx.Players[owner] == null) return 0;
            StructuredDrawDeckExecutionsForTest++;
            return RunStructuredDrawDeckRow(ctx, owner, plan, by);
        }

        /// <summary>
        /// 普通 ability 纯抽牌行的执行体（原版 `AbilityLogic__PlayAbility.c:1439-1454` + `AbilityLogic__AddDrawCard.c:19-40`）：
        ///   pa=10 → 己方（owner）抽 DrawCount 张；pa=20 → 敌方（1-owner）抽；pa=0 → 先己方、后敌方各抽 DrawCount 张。
        /// 每张走一次 `RuleCore.Draw`（牌库顶、空牌库疲劳、手牌上限、抽到广播/记账全在同一原语内）。
        /// </summary>
        static int RunStructuredDrawDeckRow(BattleContext ctx, int owner, StructuredDrawDeckPlan plan, string by)
        {
            if (ctx == null || plan == null) return 0;
            int pa = plan.PlayersAffected;
            if (pa != 0 && pa != 10 && pa != 20)
            {
                // 原版两支 if 都不命中 ⇒ 什么都不抽（不猜成自抽）；形状闸已保证当前表内不会走到这里。
                ctx.Log(by + "：`chosenAbility 0`（drawCard）的 playersAffected=" + pa + " 不在原版 {0 Both,10 Self,20 Enemy} ⇒ 不结算");
                return 0;
            }
            int count = plan.DrawCount > 0 ? plan.DrawCount : 1;
            int attempts = 0;
            // 原版先己方后敌方（PlayAbility.c:1440 先 AddDrawCard(acting side)，:1446 再 AddDrawCard(!acting side)）。
            if (pa == 0 || pa == 10) attempts += DrawDeckTopForSide(ctx, owner, count, by);
            if (pa == 0 || pa == 20) attempts += DrawDeckTopForSide(ctx, 1 - owner, count, by);
            ctx.Log(by + "：`chosenAbility 0`（drawCard，truth 结构化·纯抽牌）pa=" + (pa == 0 ? "Both" : (pa == 10 ? "Self" : "Enemy"))
                + " fm=" + plan.FurtherMultiplier + " ⇒ 抽 " + count + " 张 × " + (pa == 0 ? "2 侧（先己后敌）" : "1 侧") + " = " + attempts + " 次抽牌尝试"
                + "（原版 `AbilityLogic__PlayAbility.c:1439-1454` + `181-237` + `AbilityLogic__AddDrawCard.c:19-40`；抽牌口 = `RuleCore.Draw`）");
            return attempts;
        }

        /// <summary>让某一方连续抽 count 次：每次复用 `RuleCore.Draw`（⛔ 本文件不碰牌库/手牌/疲劳/上限的任何状态）。</summary>
        static int DrawDeckTopForSide(BattleContext ctx, int side, int count, string by)
        {
            int n = 0;
            for (int i = 0; i < count && !ctx.IsOver; i++) { Draw(ctx, side); n++; }
            return n;
        }
    }
}
