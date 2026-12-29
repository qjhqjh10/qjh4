// EnchantmentExecutor_B466.cs — 会话 466 · `B466` · 环境卡附魔模板（spellType == 200）**其余 26 张**的事件派发口
//
// ── 这是什么 ────────────────────────────────────────────────────────────────────────────────
//   会话 464/465（`RunWhenEventActiveEnvManaRows` / `RunWhenSkullActiveEnvAbilityRows`）只接了
//   trigger 640 EarnedSkull（12 张）与 trigger 90 Die 的 ca60（Daemonic Feast）。
//   本文件接**其余 26 张模板**（trigger 30/40/190/10/15/641；20/240/280 见文末 GAP）：
//     · 只在**真实事件发生的那一刻**由生产代码调用（BeginTurn / EndTurn 的同一物理行、`BroadcastWhenCore`
//       的 Play/Deploy 跳、`FirePlayedThirdCardInTurn`、`FireSpentAllMana → FireTriggerAt` 的附魔关键词尾块）；
//     · 行执行**一律**复用既有 `RunEnchantmentLogicRows`（`EnchantmentExecutor_B115.cs`）——
//       本文件**没有**第二套 ca 效果实现；只在它外面补三样原版闸/语义：
//         ① ability 级三道闸（acting / target / board）—— 读 `cards_truth.json` 的模板真值
//            （运行时模板 CardDef 由 `LoadEnchantmentTemplates` 直造，**没有** ability 级 criteria 列）；
//         ② `AbilityLogic.chanceOfHappening`（`AbilityLogic__PlayAbility.c:131-179`：0 < chance < 100 时
//            `GetRandomInt(0,100)`，`chance <= roll` ⇒ 整行 return）；
//         ③ `buffType 1 addStats` 的两处收尾（都在 `AbilityLogic__PlayAbility.c` 的 ca30 分支里，原版 `AddEffect`
//            自己完成，而仓内 `ApplyAbilityBuff` 的 case 1 只 `AddStatMod`）：
//              · `healthChange > 0 ⇒ currentHealth += healthChange`；`healthChange <= 0 ⇒ currentHealth = min(currentHealth, 新上限)`
//                （`CardScript__AddEffect.c:331-346`，同文件 `UnitState.ApplyGrant` 那条注释引的原文口径）；
//              · `untilPlayerTurnStart / untilEnemyTurnStart` 的**限时属性 buff**（Night Attack / Cacophonic Surge）：
//                原版 `CardScript__OnTurnSetup` 在回合开始的 BroadcastTurnSetup 里把到期的 CardEffect 摘掉；
//                `StatMod` 今天没有时间位 ⇒ 这里用 `_b466TimedStatMods` 记「修饰对象 + 到期方（被 buff 单位的控制者）」，
//                在 `RunEnvB466TurnStartPass` 开头（= BeginTurn 的 TurnStart 段）按 `ctx.Active` 摘除。
//
// ── 原版派发时刻（第一权威 = d:/2/tools/decomp_full/ 与 d:/2/tools/cpp2il/out_cpp2il_dev_ilspy/）──────────
//   · trigger 30 TurnStart：`BattleManager._NextTurn_d__395__MoveNext.c:371 BroadcastTurnStart` → 每个在场卡
//       `CardScript__OnTurnStart.c:137` → `OnTrigger(0x1e, bm, thisCard=载体, actingCard=载体, targetCard=null)`。
//       两方回合各发一次；哪条 ability 生效由 `boardCriteria.playerTurn`（10=载体方回合 / 20=对方回合）与 acting 闸决定。
//   · trigger 40 TurnEnd：`BattleManager__ResolveEndTurn.c:433 BroadcastTurnEnd` → `CardScript__OnTurnEnd.c:72`
//       → `OnTrigger(0x28, bm, thisCard=载体, actingCard=载体, targetCard=null)`；在行动方切走之前（replica: EndTurnCore 的
//       `ResolveAtTurn(ctx,"turn_end")` 同一行、`ctx.Active` 仍是结束回合的一方、`p.Energy` 尚未清零）。
//   · trigger 10 OtherCardPlayed：`BattleManagerSupport__BroadcastCardPlayed` → 每个**别的**在场卡
//       `CardScript.ResolveCardPlayed` → `RawCardScript__OnCardPlayedWithTarget.c:102-107 TriggerAbilities(10, thisCard=观察者,
//       cardPlayed, targetCard)`。⇒ actingCard = 打出的牌，owner = 观察者（载体）归属方 p。
//   · trigger 190 OtherUnitSummoned：`BroadcastUnitSummoned` / `ResolveCardPlayed→ResolveUnitSummoned`
//       → `CardScript__ResolveUnitSummoned.c:31` `OnTrigger(0xbe, bm, thisCard=观察者, actingCard=新单位, targetCard)`；
//       观察者 != 新单位。⇒ actingCard = 被部署/召唤的单位。
//   · trigger 641 SpentAllMana：`RuleCore.FireSpentAllMana`（原版 `PlayerManager__UseNormalEnergy.c:100-124`）→
//       `FireTriggerAt(w, KeywordTable.SpentAllMana, seat, WarlordSlot, subject: 花钱方督军)`；关键词尾块
//       `FireTriggerDeferred` 对每件匹配的附魔调 `RunEnchantmentLogicRowsByKeyword` —— 本文件在 B115 的那个方法里
//       接管 spellType200 模板（见 `RunEnvB466KeywordRows`）。
//   · trigger 15 PlayedThirdCardInTurn：`RawCardScript__OnCardPlayedWithTarget.c:108-112`（`thisCard != cardPlayed &&
//       CardsPlayedInTurn()==3` → TriggerAbilities(0xf, thisCard=观察者, cardPlayed, targetCard)）。既有
//       `PlayedThirdCardInTurn.cs` 走 `OffensiveCardData`（2022 旧快照）把**所有** ability 的行都跑、无 acting/board 闸；
//       本文件改为对已挂载的环境模板逐个 ability 过闸后交 `RunEnchantmentLogicRows`。只有在场上有 trigger15 模板时
//       才接管（无模板的旧夹具仍走旧路，保持原断言）。
//
// ── ability 级闸（原版 `CardAbility__CanTriggerAbility.c:126-141`，逐句）────────────────────────
//   ① `FilterMethods.CheckIfMeetsCriteria(thisCard=载体, evaluatedCard=actingCard, targetCard, ability.actingCardCriteria)`；
//   ② `CheckIfMeetsCriteria(载体, evaluatedCard=targetCard, targetCard, ability.targetCriteria)`；
//   ③ `BoardAnalysis__MeetsCriteria(bm, ability.boardCriteria(+0x38), 载体, actingCard, targetCard, ignoreRandom)`：
//        · `triggerIf == RandomChance(8) && referenceValue > 0` ⇒ `GetRandomInt(0,100) < referenceValue`（不看 playerTurn/计数）；
//        · 否则（`countCriteria(+0x18) == null` ⇒ true；原版 SO 里 countCriteria 恒非 null 空对象 ⇒ 继续判 playerTurn）：
//            `playerTurn == 10(Self)` ⇒ `IsPlayerTurn == 载体方`；`== 20(Enemy)` ⇒ `!=`；
//            再数 `countCriteria`（`AbilityLogic__GetTargets.c:220-319`：`ta=160 currentMana` = 该侧**每点未用能量各添一次督军**，
//            故计数 = 该侧 `Energy`）并由 `triggerIf`（1 =/2 >=/3 <=）与 `referenceValue` 比；8 或其它值 ⇒ 原版 LogError 后 true。
//   acting 候选两种：
//     · UnitState（trigger 30/40/190/641）：走全仓唯一 36 格求值 `TargetCriteriaEval.Matches`（同 B465）；
//     · 已打出的牌 CardDef（trigger 10/15，可能是战术卡没有 UnitState）：`EnvB466ActingPlayedCardAllows` 只按
//       `TypeGatePasses`（卡种白名单）+ friendlyUnits/enemyUnits（出牌方 == 载体方？）判；现读这类模板的 acting
//       只用到这几格，遇到别的非 0 格一律 null ⇒ 出声不结算（⛔ 不猜）。
//   三态：true 放行 / false 明确不满足（静默跳过）/ null 判不了（`NoteEnvB466GateGap` 一次 Warning + 跳过）。
//
// ── 不碰的东西 ────────────────────────────────────────────────────────────────────────────────
//   · trigger 640 与 Daemonic Feast（trigger 90 ca60）仍走 B463/B465 两个旧口（本文件扫描时对它们没有行 ⇒ 零交集）；
//   · GAP（本文件不派发，如实留白）：
//       - trigger 20 WhileInPlay（SW64 Everstorm）：常驻属性层；原版 `CardScript__UpdateWhileInPlay` 每次动作边界「先摘
//         extrinsic 再重加」，本仓等价物是 Aura 层（`Auras.RefreshInPlayNumericAndKeywords`）且 `StatMod.Extrinsic` 今天只由
//         `Auras.GrantTag` 写；结构化模板行没有注册 extrinsic-aura 的口 ⇒ 一次性施加会变成永久 debuff（错），故不接。
//       - trigger 240 WhileInPlayVariable（TL57 Acid Rain）：同上，`WhileInPlayVariablePass` 只处理载体自己的正文 op 行；
//         模板行若一次性 ca30 addTrait vulnerable 不会随离场/失效撤销。
//       - trigger 280 AboutToAttack（GOF50 Dust Storm）：原版要经过 `CheckUnitsCancellingAttack`（全在场卡过
//         `CardAbility.CanTriggerAbility(280)`，**含 25% 随机闸的第 1 次掷**）→ 取消原攻击 → `ResolveCancelAttack`（OnTrigger(280)
//         → TriggerAbilities **再判一次 CanTriggerAbility**，第 2 次掷）→ ca236 `AddRedirectedAttack`。现仓没有「取消攻击者登记表 +
//         每张卡两次闸」的可挂点，硬接会改变几率/与既有 TryCancelAttackByOwnAboutToAttack 重叠 ⇒ 不接。
//       - EC62 Cacophonic Surge：除限时 buff 外，其 truth ability 级 `targetCriteria={friendlyUnits:1, includeMinions:1}` 是对
//         事件 targetCard 求值的；trigger190 的 targetCard 在 `ResolveSummonUnit/_ResolveCardAutoSummoned` 恒传 null，从手牌打出
//         单位那一路的 targetCard 语义未取到原版动态证据 ⇒ 闸判不了（null，出声跳过）。
//       - SOR62 Raging Storm 链（ef43a236 → 2ef404c4）：ef43a236 两条 ability 的 acting 均要求 `includeMinions=1`，而真实环境
//         入口把模板挂在**督军（hero）**上 ⇒ 原版 `CanTriggerAbility` 判 false；且 offensive_env_cards 里 SOR62 的授予行
//         `chosenAbility=0`，`EnsureOffensiveEnvGrantsMerged` 只收 30/40 ⇒ 两张模板在现数据下均不可达（见报告/断言 GAP 组）。
//       - SW63 Full Moon 模板 f240bc73：offensive_env_cards 里 SW63 只授 Night/b432 系的 ca60 行，f240bc73 `owners=[]`
//         ⇒ 无环境卡会挂它；若直接 `Enchantments.Attach` 到督军，本文件同样按 trigger30 ca10 chance10 派发（断言用直接挂载验证）。
//
// ── 自证（改哪句会红）──────────────────────────────────────────────────────────────────────────
//   · 去掉 `boardCriteria.playerTurn` ⇒ Planetary Invasion / Immortal Beams / Solar Storm 等两侧都会结算（断言红）；
//   · 把 RandomChance 挪到 playerTurn 之后或方向写反 ⇒ Orbital Bombardment 的 10% 统计/ Dust Storm 闸读数不符；
//   · trigger190 不排除观察者 == 新单位 ⇒ 新单位身上的附魔会对自己触发（负例）；
//   · trigger10 不按 acting 的 friendly/enemy 过滤 ⇒ Electro-Static/Void Combat/Blazing Biomass 两方向同时生效（断言红）；
//   · 不补 timed 摘除 ⇒ Night 的 -1 远程在下一回合开始后仍在（断言红）；
//   · 不补 healthChange>0 的当前生命 ⇒ First Light 的新兵 3/5 而不是 5/5（断言红）。

using System.Collections.Generic;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        // ================================================================================================
        //  诊断读数（⛔ 不参与规则）
        // ================================================================================================
        internal static int _b466EnvRowsExecuted;
        internal static int _b466EnvGateGaps;
        internal static int _b466EnvChanceSkips;
        internal static int _b466EnvTimedExpired;
        /// <summary>本文件各事件口经 `RunEnchantmentLogicRows` 真正结算的行/目标总数。</summary>
        public static int EnvB466RowsForTest { get { return _b466EnvRowsExecuted; } }
        /// <summary>三态闸判不了而跳过的次数（每次判不了计 1，另有一次性 Warning）。</summary>
        public static int EnvB466GateGapsForTest { get { return _b466EnvGateGaps; } }
        /// <summary>chanceOfHappening 掷骰没过的 ability 次数。</summary>
        public static int EnvB466ChanceSkipsForTest { get { return _b466EnvChanceSkips; } }
        /// <summary>限时属性 buff 到期摘掉的修饰条数。</summary>
        public static int EnvB466TimedExpiredForTest { get { return _b466EnvTimedExpired; } }
        /// <summary>当前仍登记着、未到期的限时属性 buff 条数。</summary>
        public static int EnvB466TimedPendingForTest { get { return _b466TimedStatMods.Count; } }

        static readonly HashSet<string> _b466EnvGateGapNoted = new HashSet<string>(System.StringComparer.Ordinal);

        /// <summary>B466 闸「判不了」的一次性出声（`Debug.LogWarning`、不进 `ctx.Log`，同 B465 的纪律）。</summary>
        static void NoteEnvB466GateGap(CardDef card, int ab, int triggerNumber, string why)
        {
            _b466EnvGateGaps++;
            string key = (card != null ? (string.IsNullOrEmpty(card.Id) ? (card.Name ?? "?") : card.Id) : "?")
                       + "|" + ab + "|" + triggerNumber + "|" + (why ?? "");
            if (!_b466EnvGateGapNoted.Add(key)) return;
            UnityEngine.Debug.LogWarning(
                $"[B466-ENV-EVT] 环境附魔「{(card != null ? (card.Name ?? "?") : "?")}」的 ability#{ab}（trigger#{triggerNumber}）"
              + $"闸**判不了**：{why} ⇒ 本次不结算该 ability 的行（⛔ 不把「判不了」当放行）");
        }

        // ================================================================================================
        //  限时属性 buff 登记（Night Attack / Cacophonic Surge 的 untilPlayerTurnStart / untilEnemyTurnStart）
        // ================================================================================================
        sealed class EnvB466TimedMod
        {
            public UnitState Unit;
            public UnitState.StatMod Mod;
            public int Side;          // 被 buff 单位施加时的控制者（= 原版 originalIsPlayer 的口径：到该方回合开始摘）
            public string Source;
        }
        static readonly List<EnvB466TimedMod> _b466TimedStatMods = new List<EnvB466TimedMod>();

        /// <summary>回合开始：把「到期方 == 本回合行动方」的限时属性修饰摘掉（原版 `CardScript__OnTurnSetup` 的 until* 段）。</summary>
        internal static int ExpireEnvB466TimedStatMods(BattleContext ctx)
        {
            if (ctx == null) return 0;
            int removed = 0;
            for (int i = _b466TimedStatMods.Count - 1; i >= 0; i--)
            {
                var t = _b466TimedStatMods[i];
                if (t == null) { _b466TimedStatMods.RemoveAt(i); continue; }
                if (t.Side != ctx.Active) continue;
                var u = t.Unit; var m = t.Mod;
                if (u != null && m != null && u.StatMods != null)
                {
                    bool present = false;
                    for (int k = 0; k < u.StatMods.Count; k++) if (ReferenceEquals(u.StatMods[k], m)) { present = true; break; }
                    if (present) { u.RemoveStatMod(m); removed++; }
                }
                _b466TimedStatMods.RemoveAt(i);
            }
            _b466EnvTimedExpired += removed;
            if (removed > 0) ctx.Log($"[B466-ENV-EVT] 限时属性 buff 到期：P{ctx.Active} 回合开始摘掉 {removed} 条 StatMod（原版 CardScript__OnTurnSetup untilPlayerTurnStart/untilEnemyTurnStart）");
            return removed;
        }

        static int[][] EnvB466SnapshotStatMods(BattleContext ctx)
        {
            var a = new int[2][];
            for (int p = 0; p < 2; p++)
            {
                var b = ctx.Players[p] != null ? ctx.Players[p].Board : null;
                int n = b != null ? b.Length : 0;
                a[p] = new int[n];
                for (int s = 0; s < n; s++)
                    a[p][s] = (b[s] != null && b[s].StatMods != null) ? b[s].StatMods.Count : 0;
            }
            return a;
        }

        /// <summary>ca30/40 行跑完之后的收尾：① 正/负 healthChange 对**当前生命**的同步；② 限时属性修饰登记。</summary>
        static void EnvB466AfterBuffRows(BattleContext ctx, int[][] before, bool timed, string by)
        {
            if (ctx == null || ctx.Players == null) return;
            for (int p = 0; p < 2; p++)
            {
                var ps = ctx.Players[p]; var board = ps != null ? ps.Board : null;
                if (board == null) continue;
                for (int s = 0; s < board.Length; s++)
                {
                    var u = board[s];
                    if (u == null || u.StatMods == null) continue;
                    int start = (before != null && p < before.Length && before[p] != null && s < before[p].Length) ? before[p][s] : 0;
                    if (start > u.StatMods.Count) start = u.StatMods.Count;   // 期间被清过（jam 等）⇒ 只处理剩余的
                    for (int k = start; k < u.StatMods.Count; k++)
                    {
                        var m = u.StatMods[k];
                        if (m == null) continue;
                        if (string.Equals(m.Attr, "health", System.StringComparison.Ordinal) && !m.IsSet)
                        {
                            if (m.Value > 0) u.Health += m.Value;                 // 原版 AddEffect addStats：currentHealth += healthChange（正）
                            else if (m.Value < 0 && u.Health > u.MaxHealth) u.ClampHealthToMax();   // 非正：currentHealth = min(currentHealth, 新上限)
                            ctx.Log($"[B466-ENV-EVT] {by}：结构化 addStats 的 healthChange {m.Value:+#;-#;0} ⇒ 同步当前生命（原版 CardScript__AddEffect.c:331-346）");
                        }
                        if (timed && m.BuffType == 1)
                            _b466TimedStatMods.Add(new EnvB466TimedMod { Unit = u, Mod = m, Side = p, Source = by });
                    }
                }
            }
        }

        // ================================================================================================
        //  真值读取
        // ================================================================================================
        static CardAbilitiesTruth.AbilityDto EnvB466TruthAbility(CardDef card, int ab, int triggerNumber, out string why)
        {
            why = null;
            if (card == null || ab < 0) { why = "卡/ability 下标缺失"; return null; }
            var truth = CardAbilitiesTruth.Find(card.Id);
            var abilities = truth != null ? truth.abilities : null;
            if (abilities == null || ab >= abilities.Length || abilities[ab] == null)
            {
                why = $"cards_truth 旁表里查不到该模板/ability（truth={(truth != null)} abilities={(abilities != null ? abilities.Length : -1)}）";
                return null;
            }
            var a = abilities[ab];
            if (a.trigger != triggerNumber) { why = $"cards_truth 的 abilities[{ab}].trigger={a.trigger} ≠ {triggerNumber}（下标对不上 ⇒ 不猜）"; return null; }
            return a;
        }

        /// <summary>timed/unsupported 判定：这个 ability 的 `buffEffect` 行里有没有 until* 位（读运行期真表 `CardDatabase.AbilityBuffsOf`）。</summary>
        static void EnvB466TimingOf(CardDef card, int ab, out bool timed, out bool unsupported)
        {
            timed = false; unsupported = false;
            var rows = CardDatabase.AbilityBuffsOf(card);
            if (rows == null) return;
            for (int i = 0; i < rows.Count; i++)
            {
                var b = rows[i];
                if (b == null || b.IsHandBuff || b.Ab != ab) continue;
                if (b.UntilPlayerTurnStart != 0 || b.UntilEnemyTurnStart != 0) timed = true;
                if (b.UntilEndOfTurn != 0 || b.UntilFollowingPlayerTurnStart != 0 || b.UntilNextAttack != 0) unsupported = true;
            }
        }

        // ================================================================================================
        //  ability 级三态闸
        // ================================================================================================
        /// <summary>已打出的牌（CardDef，可能是战术卡没有 UnitState）过 actingCardCriteria。只判现读模板用到的那几格。</summary>
        static bool? EnvB466ActingPlayedCardAllows(BattleContext ctx, int owner, CardDef.CountSetSpec set, CardDef.ConditionSpec cond,
                                                  CardDef played, int playedSeat, out string why)
        {
            why = null;
            if (set == null) return true;
            int ta = set.TargetsAffected;
            if (ta != 0 && ta != 10) { why = $"actingCardCriteria.targetsAffected={ta}（已打出的牌本回退只判 0/10）"; return null; }
            if (set.ExcludeSimilarCards != 0 || set.ExcludeTargetted != 0 || set.ExcludeFriendlyHero != 0 || set.ExcludeEnemyHero != 0
                || set.ExcludeNotSelf != 0 || set.ExcludeRace != 0 || set.ExcludeTrait != 0
                || set.TraitsFilter != 0 || set.KeywordFilter != 0 || set.ChosenArmy != 0 || set.ArmyFilter != 0 || set.SpellType != 0
                || set.RarityFilter != 0 || set.AttackFilter != 0 || set.CurrentHealthFilter != 0 || set.ManaCostFilter != 0
                || set.SelectFromChooseResolution != 0 || (set.ExcludeEnchantmentIds != null && set.ExcludeEnchantmentIds.Length > 0))
            { why = "actingCardCriteria 带了对已打出的牌未实现的筛格（trait/keyword/stat/army/select…）"; return null; }
            if (cond != null && (cond.Condition != 0 || cond.Exclude)) { why = "actingCardCriteria 带 conditionsFilter，对已打出的牌本回退未实现"; return null; }
            if (played == null) { why = "有 actingCardCriteria 但本次没有已打出的牌（CardDef）"; return null; }
            if (playedSeat != 0 && playedSeat != 1) { why = "出牌座位未知 ⇒ 阵营判不了"; return null; }
            bool same = playedSeat == owner;
            int gate = same ? set.FriendlyUnits : set.EnemyUnits;
            if (gate == CardDef.CountSetSpec.Unknown) { why = (same ? "friendlyUnits" : "enemyUnits") + " 未知（没落）"; return null; }
            if (gate == 0) return false;
            if (set.FilterSpecificCardIds != null && set.FilterSpecificCardIds.Length > 0)
            {
                bool hit = false;
                for (int i = 0; i < set.FilterSpecificCardIds.Length; i++)
                    if (string.Equals(played.Id, set.FilterSpecificCardIds[i], System.StringComparison.Ordinal)) { hit = true; break; }
                if (!hit) return false;
            }
            bool? kind = TargetCriteriaEval.TypeGatePasses(played.Type, set);
            if (kind == null) { why = $"已打出的牌 type「{played.Type}」卡种白名单判不了"; return null; }
            if (!kind.Value) return false;
            return true;
        }

        // ---- boardCriteria 的运行时真值来源（Data 层 `EnvB466TruthRaw`）---------------------------------
        //   🔴 `CardAbilitiesTruth.AbilityDto.boardCriteria` 的字段类型是 `CriteriaDto`（36 格目标筛），而原版 boardCriteria
        //      是 **BoardCriteria** `{playerTurn(+0x10), countCriteria(+0x18), countOptions(+0x20), triggerIf(+0x24), referenceValue(+0x28)}`
        //      （`dump.cs:20128`）—— 运行时那张 DTO 的 boardCriteria 读不到这五格。
        //   ⇒ 原文解析放在 **Data 层** `Data/EnvB466TruthRaw.cs`（Core 层不许直接引用 Resources/TextAsset/JsonUtility ——
        //      `RuleEngineTest.TestCoreLayerPurity` 红线）；本文件只调 `EnvB466TruthRaw.Find(id)` 取强类型只读 DTO。
        //     读不到 ⇒ Data 层 Warning + 本方法返回 null ⇒ 凡带 boardCriteria 的 ability 一律 null（出声不结算，⛔ 不当成没有闸）。
        static EnvB466TruthCardDto EnvB466TruthCard(CardDef card)
        {
            if (card == null || string.IsNullOrEmpty(card.Id)) return null;
            return EnvB466TruthRaw.Find(card.Id);
        }

        static bool EnvB466CountCriteriaAbsent(EnvB466CritDto c)
        {
            if (c == null) return true;
            if ((c.filterSpecificCards != null && c.filterSpecificCards.Length > 0)
                || (c.excludeEnchantments != null && c.excludeEnchantments.Length > 0)) return false;
            return c.targetsAffected == 0 && c.friendlyUnits == 0 && c.enemyUnits == 0 && c.maxTargets == 0
                && c.conditionsFilter == 0 && c.excludeCondition == 0 && c.selectFromChooseResolution == 0;
        }

        /// <summary>原版 `BoardAnalysis__MeetsCriteria`（`BoardAnalysis__MeetsCriteria.c:1-155`）的模板真值版（`bc` = cards_truth 原文的 boardCriteria）。</summary>
        static bool? EnvB466BoardCriteria(BattleContext ctx, int owner, EnvB466BoardDto bc,
                                          UnitState actingUnit, UnitState targetUnit, out string why)
        {
            why = null;
            if (bc == null) return true;
            var cc = bc.countCriteria;
            bool ccAbsent = EnvB466CountCriteriaAbsent(cc);
            bool absent = bc.playerTurn == 0 && bc.countOptions == 0 && bc.triggerIf == 0 && bc.referenceValue == 0 && ccAbsent;
            if (absent) return true;
            // playerTurn（原版 :50-64；truth 的 BoardCriteria 在 SO 里恒有 countCriteria 对象（可能全 0）⇒ 不是 null 早退）
            int pt = bc.playerTurn;
            if (pt != 0 && pt != 10 && pt != 20) { why = $"boardCriteria.playerTurn={pt} 不在 PlayersAffected(0/10/20)"; return null; }
            if (pt != 0)
            {
                if (ctx == null || ctx.Players == null || owner < 0 || owner > 1) { why = "playerTurn 需要 ctx/owner"; return null; }
                bool myTurn = ctx.Active == owner;
                if (pt == 10 && !myTurn) return false;
                if (pt == 20 && myTurn) return false;
            }
            // RandomChance(8)（原版 :65-99）：先于计数；referenceValue>0 才掷
            if (bc.triggerIf == 8 && bc.referenceValue > 0)
            {
                if (ctx == null) { why = "RandomChance 需要 ctx"; return null; }
                return ctx.GetRandomInt(0, 100) < bc.referenceValue;
            }
            if (cc == null || ccAbsent) return true;      // 原版 :100-103 ta==any ⇒ true（Spore Cloud 的 countCriteria 只数不比）
            if (bc.countOptions != 0 && bc.countOptions != 10) { why = $"boardCriteria.countOptions={bc.countOptions} 未实现"; return null; }
            if (bc.countOptions == 10) { why = "boardCriteria.countOptions=10（同方−1/异方+1 加权）对 ta160 未实现"; return null; }
            if (cc.maxTargets != 0 || cc.selectFromChooseResolution != 0 || cc.conditionsFilter != 0 || cc.excludeCondition != 0
                || (cc.filterSpecificCards != null && cc.filterSpecificCards.Length > 0) || (cc.excludeEnchantments != null && cc.excludeEnchantments.Length > 0))
            { why = "boardCriteria.countCriteria 带了 maxTargets/select/conditions 等本回退未实现的格"; return null; }
            int ta = cc.targetsAffected;
            if (ta != 160) { why = $"boardCriteria.countCriteria.targetsAffected={ta}（本回退只实现 160 currentMana）"; return null; }
            // ta=160 currentMana（GetTargets.c:220-319）：friendlyUnits ⇒ 载体方每点 GetUnusedMana 往表里添一次督军；enemyUnits ⇒ 对方
            int count = 0;
            if (cc.friendlyUnits != 0) count += ctx.Players[owner] != null ? ctx.Players[owner].Energy : 0;
            if (cc.enemyUnits != 0) count += ctx.Players[1 - owner] != null ? ctx.Players[1 - owner].Energy : 0;
            switch (bc.triggerIf)
            {
                case 1: return count == bc.referenceValue;
                case 2: return count >= bc.referenceValue;
                case 3: return count <= bc.referenceValue;
                case 8: return true;
                default:
                    // 原版 :118-130：不是 1/2/3/8 ⇒ LogError 之后照样 return true（不比较）
                    return true;
            }
        }

        /// <summary>B466 通用 ability 闸。`actingUnit`（UnitState 候选）与 `actingDef`（已打出的牌）二选一。</summary>
        static bool? EnvB466AbilityGate(BattleContext ctx, int owner, UnitState carrier, CardDef card, int ab, int triggerNumber,
                                        UnitState actingUnit, CardDef actingDef, int actingSeat, UnitState targetUnit, out string why)
        {
            why = null;
            if (card == null || carrier == null) { why = "卡/载体缺失"; return null; }
            var a = EnvB466TruthAbility(card, ab, triggerNumber, out why);
            if (a == null) return null;
            // ① abilityContext（原版 CanTriggerAbility.c:126 IsRightContext；skip 表 {0,80,145,220,500} 不含本文件任何 trigger）
            int actx = a.abilityContext;
            if (actx != CardDef.AbilityContextUnknown && actx != 0)
            { why = $"cards_truth abilities[{ab}].abilityContext={actx}（本回退只判 Play(0)）"; return null; }
            if (carrier.Instance == null || !carrier.IsAlive || ctx.IsPendingDeath(carrier))
            { why = $"abilityContext=Play(0) 但载体「{carrier.Name ?? "?"}」不在场/待死"; return false; }
            if (a.randomAbilityChoice != 0) { why = $"abilities[{ab}].randomAbilityChoice={a.randomAbilityChoice}（随机选一条 ability）本回退未实现"; return null; }
            // ② actingCardCriteria
            var act = a.actingCardCriteria;
            if (!TruthCriteriaAbsent(act))
            {
                if (act.excludeEnchantments != null && act.excludeEnchantments.Length > 0)
                { why = $"abilities[{ab}].actingCardCriteria 带 excludeEnchantments（truth 只有 m_PathID）"; return null; }
                var set = EnvActingCriteriaFromTruth(act);
                CardDef.ConditionSpec cond = null;
                if (act.conditionsFilter != 0 || act.excludeCondition != 0)
                    cond = new CardDef.ConditionSpec { Ability = ab, Logic = -1, Role = "acting", Condition = act.conditionsFilter, Exclude = act.excludeCondition != 0 };
                if (actingUnit != null)
                {
                    string gap;
                    var ok = TargetCriteriaEval.Matches(ctx, owner, set, actingUnit, cond, thisCard: carrier, targetCard: targetUnit, out gap, actingCard: actingUnit);
                    if (ok == false) { why = $"abilities[{ab}].actingCardCriteria 不满足：actingCard「{actingUnit.Name ?? "?"}」不是候选（owner=P{owner}）"; return false; }
                    if (ok == null) { why = gap ?? $"abilities[{ab}].actingCardCriteria 判不了"; return null; }
                }
                else if (actingDef != null)
                {
                    bool? ok = EnvB466ActingPlayedCardAllows(ctx, owner, set, cond, actingDef, actingSeat, out why);
                    if (ok != true) { if (why != null) why = $"abilities[{ab}].actingCardCriteria：{why}"; return ok; }
                }
                else { why = $"abilities[{ab}] 有 actingCardCriteria，但本次没有 actingCard"; return null; }
            }
            // ③ ability 级 targetCriteria / multiCountCriteria（现读只有 Cacophonic Surge 的 targetCriteria 非空）
            // 原版 `FilterMethods__CheckIfMeetsCriteria.c:38-42`：criteria 非空但 `targetsAffected == 0 (any)` ⇒ 头两句直接 `return 1`，其余格一律不看。
            // Cacophonic Surge 的 ability 级 targetCriteria 正是 `{friendlyUnits:1, includeMinions:1}`（未设 targetsAffected ⇒ 0=any）⇒ 原版恒放行。
            if (!TruthCriteriaAbsent(a.targetCriteria) && a.targetCriteria != null && a.targetCriteria.targetsAffected != 0) { why = $"abilities[{ab}].targetCriteria 语义非空（targetsAffected={a.targetCriteria.targetsAffected}，对事件 targetCard 的筛选）本回退未实现"; return null; }
            if (!TruthCriteriaAbsent(a.multiCountCriteria)) { why = $"abilities[{ab}].multiCountCriteria 语义非空，本回退未实现"; return null; }
            // ④ boardCriteria（读 cards_truth 原文；CardAbilitiesTruth 的 DTO 字段型别对不上 BoardCriteria，见上）
            var rawCard = EnvB466TruthCard(card);
            if (rawCard == null || rawCard.abilities == null || ab >= rawCard.abilities.Length || rawCard.abilities[ab] == null)
            { why = $"abilities[{ab}]：cards_truth 原文里查不到该模板的 boardCriteria（rawCard={(rawCard != null)}）"; return null; }
            var rawAb = rawCard.abilities[ab];
            if (rawAb.trigger != triggerNumber) { why = $"abilities[{ab}]：cards_truth 原文 trigger={rawAb.trigger} ≠ {triggerNumber}"; return null; }
            var bc = rawAb.boardCriteria;
            if (bc != null)
            {
                bool? ok = EnvB466BoardCriteria(ctx, owner, bc, actingUnit, targetUnit, out why);
                if (ok != true) { if (why != null) why = $"abilities[{ab}].boardCriteria：{why}"; return ok; }
            }
            return true;
        }

        // ================================================================================================
        //  核心扫描：在场单位 ActiveEnchantments 里 spellType200 模板 → 逐 ability 过闸 → RunEnchantmentLogicRows
        // ================================================================================================
        /// <returns>真正结算的行/目标数；<paramref name="anyCandidate"/> = 是否见到至少一张该 trigger 的环境模板。</returns>
        static int RunEnvB466Scan(BattleContext ctx, int triggerNumber, string triggerName,
                                  UnitState actingUnit, CardDef actingDef, int actingSeat, UnitState targetUnit,
                                  string eventLabel, out bool anyCandidate)
        {
            anyCandidate = false;
            if (ctx == null || ctx.IsOver || ctx.Players == null || ctx.Players.Length < 2) return 0;
            int done = 0; List<string> settled = null;
            for (int p = 0; p < 2; p++)
            {
                var ps = ctx.Players[p]; if (ps == null) continue;
                var board = ps.Board; if (board == null) continue;
                for (int s = 0; s < board.Length; s++)
                {
                    var u = board[s];
                    if (u == null || u.Instance == null) continue;
                    if (ReferenceEquals(u, actingUnit) && (triggerNumber == 190 || triggerNumber == 15 || triggerNumber == 10)) continue;   // 原版 ResolveCardPlayed/ResolveUnitSummoned：thisCard == cardPlayed 不走「别的卡 / 别的单位」那两跳
                    if (ctx.IsPendingDeath(u)) continue;
                    var active = u.Instance.ActiveEnchantments;
                    if (active == null || active.Count == 0) continue;
                    int count = active.Count;
                    for (int i = 0; i < count; i++)
                    {
                        var e = active[i];
                        if (e == null || e.Card == null) continue;
                        var card = e.Card;
                        if (card.SpellType != Enchantments.SpellTypeOffensiveCard) continue;
                        if (IsHandWrittenEnchantmentLane(card) || CarrierBodyCoversSelfEnchantment(e, u)) continue;
                        if (Enchantments.AllSpent(u.Instance, card)) continue;
                        var rows = card.TriggerAbilityRowsOf(triggerNumber);
                        if (rows == null || rows.Length == 0) continue;
                        List<int> abilities = null;
                        for (int ri = 0; ri < rows.Length; ri++)
                        {
                            var rr = rows[ri];
                            if (rr == null || rr.Lg < 0) continue;
                            if (abilities == null) abilities = new List<int>(2);
                            if (!abilities.Contains(rr.Ab)) abilities.Add(rr.Ab);
                        }
                        if (abilities == null) continue;
                        abilities.Sort();
                        anyCandidate = true;
                        for (int ai = 0; ai < abilities.Count; ai++)
                        {
                            int ab = abilities[ai];
                            string why;
                            bool? gate = EnvB466AbilityGate(ctx, p, u, card, ab, triggerNumber, actingUnit, actingDef, actingSeat, targetUnit, out why);
                            if (gate == false) continue;
                            if (gate == null) { NoteEnvB466GateGap(card, ab, triggerNumber, why); continue; }
                            var ta = EnvB466TruthAbility(card, ab, triggerNumber, out why);
                            if (ta == null) { NoteEnvB466GateGap(card, ab, triggerNumber, why); continue; }

                            // 概率 + 行执行 + ca30/40 收尾：与单载体通道同一份 `RunEnvB466RunAbility`
                            int n = RunEnvB466RunAbility(ctx, e, u, p, s, triggerNumber, triggerName, actingUnit, targetUnit, card, ab, rows);
                            if (n > 0)
                            {
                                done += n;
                                if (settled == null) settled = new List<string>(4);
                                settled.Add($"{(card.Name ?? "?")}[ab{ab}]×{n}");
                            }
                        }
                    }
                }
            }
            _b466EnvRowsExecuted += done;
            if (done > 0 && ctx != null)
                ctx.Log($"[B466-ENV-EVT] 环境附魔 {eventLabel} · trigger#{triggerNumber}({triggerName}) ⇒ {string.Join("、", settled.ToArray())}，共结算 {done} 行/目标");
            return done;
        }

        // ================================================================================================
        //  各真实事件口
        // ================================================================================================

        /// <summary>BeginTurn 的 TurnStart 段（`RuleCore.BeginTurn` 内 `ResolveAtTurn(ctx,"turn_start")` 同一物理行调用）。
        /// 先摘到期的限时属性 buff（原版 BroadcastTurnSetup 的 OnTurnSetup），再跑 trigger 30。actingCard = 载体督军自己。</summary>
        internal static int RunEnvB466TurnStartPass(BattleContext ctx)
        {
            if (ctx == null || ctx.IsOver || ctx.Players == null || ctx.Players.Length < 2) return 0;
            ExpireEnvB466TimedStatMods(ctx);
            bool any; int done = 0; List<string> settled = null;
            for (int p = 0; p < 2; p++)
            {
                var ps = ctx.Players[p]; if (ps == null) continue;
                var board = ps.Board; if (board == null) continue;
                for (int s = 0; s < board.Length; s++)
                {
                    var u = board[s];
                    if (u == null || u.Instance == null) continue;
                    int n = RunEnvB466ScanForCarrier(ctx, u, p, s, 30, "TurnStart", u, null, "turnstart(active=P" + ctx.Active + ")", out any);
                    if (n > 0) { done += n; if (settled == null) settled = new List<string>(4); settled.Add($"{(u.Name ?? "?")}×{n}"); }
                }
            }
            if (done > 0) ctx.Log($"[B466-ENV-EVT] 环境附魔 TurnStart(active=P{ctx.Active}) ⇒ {string.Join("、", settled.ToArray())}");
            return done;
        }

        /// <summary>EndTurn 的 TurnEnd 段（`RuleCore.EndTurnCore` 内 `EmitTurnEndResolution(ctx)` 同一物理行调用）。actingCard = 载体督军自己。</summary>
        internal static int RunEnvB466TurnEndPass(BattleContext ctx)
        {
            if (ctx == null || ctx.IsOver || ctx.Players == null || ctx.Players.Length < 2) return 0;
            int done = 0; List<string> settled = null;
            for (int p = 0; p < 2; p++)
            {
                var ps = ctx.Players[p]; if (ps == null) continue;
                var board = ps.Board; if (board == null) continue;
                for (int s = 0; s < board.Length; s++)
                {
                    var u = board[s];
                    if (u == null || u.Instance == null) continue;
                    bool any;
                    int n = RunEnvB466ScanForCarrier(ctx, u, p, s, 40, "TurnEnd", u, null, "turnend(active=P" + ctx.Active + ")", out any);
                    if (n > 0) { done += n; if (settled == null) settled = new List<string>(4); settled.Add($"{(u.Name ?? "?")}×{n}"); }
                }
            }
            if (done > 0) ctx.Log($"[B466-ENV-EVT] 环境附魔 TurnEnd(active=P{ctx.Active}) ⇒ {string.Join("、", settled.ToArray())}");
            return done;
        }

        /// <summary>Scan 的单载体包装：只有「载体 = u」的那一件附魔会被处理。
        /// <para>为什么要拆：`RunEnvB466Scan` 是「扫全场」；TurnStart/TurnEnd 的 actingCard 是**每个载体自己**，
        /// 不能全场共用一个 acting 候选（否则友方督军的 buff 会被拿去当敌方督军那条 ability 的 actingCard）。</para></summary>
        static int RunEnvB466ScanForCarrier(BattleContext ctx, UnitState u, int p, int s, int triggerNumber, string triggerName,
                                            UnitState actingUnit, UnitState targetUnit, string eventLabel, out bool anyCandidate)
        {
            anyCandidate = false;
            if (ctx == null || ctx.IsOver || u == null || u.Instance == null) return 0;
            if (ctx.IsPendingDeath(u)) return 0;
            var active = u.Instance.ActiveEnchantments;
            if (active == null || active.Count == 0) return 0;
            int done = 0; List<string> settled = null;
            int count = active.Count;
            for (int i = 0; i < count; i++)
            {
                var e = active[i];
                if (e == null || e.Card == null) continue;
                var card = e.Card;
                if (card.SpellType != Enchantments.SpellTypeOffensiveCard) continue;
                if (IsHandWrittenEnchantmentLane(card) || CarrierBodyCoversSelfEnchantment(e, u)) continue;
                if (Enchantments.AllSpent(u.Instance, card)) continue;
                var rows = card.TriggerAbilityRowsOf(triggerNumber);
                if (rows == null || rows.Length == 0) continue;
                List<int> abilities = null;
                for (int ri = 0; ri < rows.Length; ri++)
                {
                    var rr = rows[ri];
                    if (rr == null || rr.Lg < 0) continue;
                    if (abilities == null) abilities = new List<int>(2);
                    if (!abilities.Contains(rr.Ab)) abilities.Add(rr.Ab);
                }
                if (abilities == null) continue;
                abilities.Sort();
                anyCandidate = true;
                for (int ai = 0; ai < abilities.Count; ai++)
                {
                    int ab = abilities[ai];
                    string why;
                    bool? gate = EnvB466AbilityGate(ctx, p, u, card, ab, triggerNumber, actingUnit, null, -1, targetUnit, out why);
                    if (gate == false) continue;
                    if (gate == null) { NoteEnvB466GateGap(card, ab, triggerNumber, why); continue; }
                    int n = RunEnvB466RunAbility(ctx, e, u, p, s, triggerNumber, triggerName, actingUnit, targetUnit, card, ab, rows);
                    if (n > 0) { done += n; if (settled == null) settled = new List<string>(4); settled.Add($"{(card.Name ?? "?")}[ab{ab}]×{n}"); }
                }
            }
            _b466EnvRowsExecuted += done;
            if (done > 0)
                ctx.Log($"[B466-ENV-EVT] 环境附魔 {eventLabel} · {(u.Name ?? "?")} 身上 ⇒ {string.Join("、", settled.ToArray())}，共结算 {done} 行/目标");
            return done;
        }

        /// <summary>一张模板的一条 ability：chance 掷骰 → `RunEnchantmentLogicRows` → ca30/40 收尾（当前生命同步 / 限时登记）。</summary>
        static int RunEnvB466RunAbility(BattleContext ctx, ActiveEnchantment e, UnitState carrier, int owner, int slot,
                                        int triggerNumber, string triggerName, UnitState actingUnit, UnitState targetUnit,
                                        CardDef card, int ab, CardDef.TriggerAbilityIndexSpec[] rows)
        {
            var ta = EnvB466TruthAbility(card, ab, triggerNumber, out _);
            bool chanceOk = true, buffPost = false, timed = false, unsupportedTiming = false;
            var logic = ta != null ? ta.logic : null;
            for (int ri = 0; ri < rows.Length; ri++)
            {
                var rr = rows[ri];
                if (rr == null || rr.Lg < 0 || rr.Ab != ab) continue;
                int ch = 0;
                if (logic != null && rr.Lg < logic.Length && logic[rr.Lg] != null) ch = logic[rr.Lg].chanceOfHappening;
                if (ch > 0 && ch < 100 && ctx.GetRandomInt(0, 100) >= ch) chanceOk = false;
                if (rr.Ca == ChosenBuffOthers || rr.Ca == ChosenBuffSelf)
                {
                    buffPost = true;
                    bool t2, u2; EnvB466TimingOf(card, ab, out t2, out u2);
                    if (t2) timed = true;
                    if (u2) unsupportedTiming = true;
                }
            }
            if (unsupportedTiming)
            {
                NoteEnvB466GateGap(card, ab, triggerNumber, "该 ability 的 buffEffect 带 untilEndOfTurn/untilFollowingPlayerTurnStart/untilNextAttack ⇒ 结构化 StatMod 无对应期限，本回退不结算");
                return 0;
            }
            if (logic != null)
            {
                bool hasChance = false;
                for (int ri = 0; ri < rows.Length; ri++) { var rr = rows[ri]; if (rr == null || rr.Lg < 0 || rr.Ab != ab) continue; if (logic != null && rr.Lg < logic.Length && logic[rr.Lg] != null) { int ch = logic[rr.Lg].chanceOfHappening; if (ch > 0 && ch < 100) hasChance = true; } }
                if (hasChance && !chanceOk) { _b466EnvChanceSkips++; return 0; }
            }
            int[][] before = buffPost ? EnvB466SnapshotStatMods(ctx) : null;
            // 原版附魔能力的 `abilityData.thisCard` = 载体（`RawCardScript__TriggerAbilities.c:184-186` 传 param_4 = 载体）；
            //   结构化 `AddEffect` 路的施放者闸（`AddEffectCasterGates`）读 `ctx.ActingUnit` ⇒ ca30/40 这段临时把它钉成载体
            //   （督军不受「部队施放者须在场」那道闸；避免事件现场残留的旧 ActingUnit 误伤）。事毕原样还原。
            UnitState prevActing = ctx.ActingUnit;
            if (buffPost) ctx.ActingUnit = carrier;
            int n;
            try { n = RunEnchantmentLogicRows(ctx, e, carrier, owner, slot, triggerNumber, triggerName, actingUnit, targetUnit, onlyAbility: ab, skipBuffMana: false); }
            finally { if (buffPost) ctx.ActingUnit = prevActing; }
            if (buffPost && n > 0) EnvB466AfterBuffRows(ctx, before, timed, $"{(card.Name ?? "?")}[ab{ab}]·trigger#{triggerNumber}");
            return n;
        }

        /// <summary>`BroadcastWhenCore` 的 Play / Deploy 跳钩子（`EffectResolver.cs:10229` 同一物理行调用）。
        /// <para>kind == Play（who = 出牌方）→ trigger 10 OtherCardPlayed：观察者 = 除刚打出那张牌以外的所有在场卡
        /// （`BroadcastCardPlayed`）；这里只扫挂了环境模板的在场载体。actingCard = 打出的牌 CardDef。</para>
        /// <para>kind == Deploy（subject = 新到场单位）→ trigger 190 OtherUnitSummoned：观察者 = 除新单位以外的所有在场卡
        /// （`ResolveUnitSummoned.c:31`）；actingCard = 新单位 UnitState，targetCard = null（`ResolveSummonUnit.c:185` 传 0）。</para></summary>
        internal static int RunEnvB466OnPlayOrDeploy(BattleContext ctx, string kind, int who, CardDef card, UnitState subject, UnitState actingCard)
        {
            if (ctx == null || ctx.IsOver) return 0;
            if (kind == WhenEventKind.Play)
            {
                if (card == null) return 0;
                bool any;
                return RunEnvB466Scan(ctx, 10, "OtherCardPlayed", null, card, who, null,
                                      $"othercardplayed(played「{card.Name ?? "?"}」by P{who})", out any);
            }
            if (kind == WhenEventKind.Deploy)
            {
                var summoned = subject ?? actingCard;
                if (summoned == null || summoned.Card == null) return 0;
                bool any;
                return RunEnvB466Scan(ctx, 190, "OtherUnitSummoned", summoned, null, -1, null,
                                      $"otherunitsummoned(「{summoned.Name ?? "?"}」)", out any);
            }
            return 0;
        }

        /// <summary>`PlayedThirdCardInTurn.FirePlayedThirdCardInTurn` 的调用门：true = 已由环境模板接管（不再走旧 OffensiveCardData 路）。</summary>
        internal static bool RuleB466ThirdCardDispatch(BattleContext ctx, int playedBySeat, CardDef playedCard)
        {
            return RunEnvB466ThirdCardRows(ctx, playedBySeat, playedCard);
        }

        /// <summary>trigger 15 的环境模板派发（`PlayedThirdCardInTurn.FirePlayedThirdCardInTurn` 调用）。
        /// 返回 true = 场上确有 trigger15 环境模板 ⇒ 调用方**不再**走 OffensiveCardData 旧路（避免双发/无闸旧行为）。</summary>
        internal static bool RunEnvB466ThirdCardRows(BattleContext ctx, int playedBySeat, CardDef playedCard)
        {
            if (ctx == null || ctx.IsOver) return false;
            if (ctx.CardsPlayedInTurn != 3) return false;
            bool any = false;
            // 先只探测有没有候选模板（避免在「无模板」的旧夹具上多写日志）
            for (int p = 0; p < 2 && !any; p++)
            {
                var ps = ctx.Players[p]; if (ps == null) continue;
                var board = ps.Board; if (board == null) continue;
                for (int s = 0; s < board.Length && !any; s++)
                {
                    var u = board[s]; if (u == null || u.Instance == null) continue;
                    if (ctx.IsPendingDeath(u)) continue;
                    var act = u.Instance.ActiveEnchantments; if (act == null) continue;
                    for (int i = 0; i < act.Count; i++)
                    {
                        var e = act[i]; if (e == null || e.Card == null) continue;
                        if (e.Card.SpellType != Enchantments.SpellTypeOffensiveCard) continue;
                        var rows = e.Card.TriggerAbilityRowsOf(15);
                        if (rows != null && rows.Length > 0) { any = true; break; }
                    }
                }
            }
            if (!any) return false;
            RunEnvB466Scan(ctx, 15, "PlayedThirdCardInTurn", null, playedCard, playedBySeat, null,
                           $"playedthirdcard(p3 by P{playedBySeat}「{(playedCard != null ? (playedCard.Name ?? "?") : "?")}」)", out any);
            return true;
        }

        /// <summary>哪些 trigger 的**环境模板**关键词路归 B466 接管（`RunEnchantmentLogicRowsByKeyword` 的闸）。
        /// 现读只有 SpentAllMana(641) 会真实经关键词路打到环境模板；其余列在这里是防御：避免将来某个 `FireTriggerAt`
        /// 的关键词把模板行**无闸**跑一遍（它们各自有显式事件口）。</summary>
        internal static bool EnvB466InterceptsKeyword(int triggerNumber)
        {
            switch (triggerNumber)
            {
                case 10: case 15: case 20: case 30: case 40: case 190: case 240: case 280: case 641: return true;
                default: return false;
            }
        }

        internal static int RunEnvB466KeywordRows(BattleContext ctx, ActiveEnchantment e, UnitState carrier, int owner, int slot,
                                                  int triggerNumber, string triggerName, UnitState actingCard, UnitState targetCard)
        {
            if (ctx == null || ctx.IsOver || e == null || e.Card == null || carrier == null || carrier.Instance == null) return 0;
            var card = e.Card;
            var rows = card.TriggerAbilityRowsOf(triggerNumber);
            if (rows == null || rows.Length == 0) return 0;
            List<int> abilities = null;
            for (int ri = 0; ri < rows.Length; ri++)
            {
                var rr = rows[ri];
                if (rr == null || rr.Lg < 0) continue;
                if (abilities == null) abilities = new List<int>(2);
                if (!abilities.Contains(rr.Ab)) abilities.Add(rr.Ab);
            }
            if (abilities == null) return 0;
            abilities.Sort();
            int done = 0; List<string> settled = null;
            for (int ai = 0; ai < abilities.Count; ai++)
            {
                int ab = abilities[ai];
                string why;
                bool? gate = EnvB466AbilityGate(ctx, owner, carrier, card, ab, triggerNumber, actingCard, null, -1, targetCard, out why);
                if (gate == false) continue;
                if (gate == null) { NoteEnvB466GateGap(card, ab, triggerNumber, why); continue; }
                int n = RunEnvB466RunAbility(ctx, e, carrier, owner, slot, triggerNumber, triggerName, actingCard, targetCard, card, ab, rows);
                if (n > 0) { done += n; if (settled == null) settled = new List<string>(4); settled.Add($"{(card.Name ?? "?")}[ab{ab}]×{n}"); }
            }
            _b466EnvRowsExecuted += done;
            if (done > 0)
                ctx.Log($"[B466-ENV-EVT] 环境附魔 keyword {triggerName} · trigger#{triggerNumber} · carrier「{carrier.Name ?? "?"}」· acting「{(actingCard != null ? (actingCard.Name ?? "?") : "<null>")}」⇒ {string.Join("、", settled.ToArray())}，共结算 {done} 行/目标");
            return done;
        }

        // ================================================================================================
        //  🆕 Round2 · trigger 20 WhileInPlay（SW64 Everstorm）与 trigger 240 WhileInPlayVariable（TL57 Acid Rain）
        // ================================================================================================
        //  原版（RawCardScript__UpdateWhileInPlay.c:14-17 → TriggerAbilities(0x14/0xf0)）：每个动作边界
        //  `FinishResolvingAction` 尾部 BroadcastWhileInPlay → `CardScript__UpdateWhileInPlay` 对载体「先摘掉此前加的
        //  extrinsic 效果、再重加一份」。本仓等价物 = Auras 层：`Auras.RecomposeCore` 开头 `ClearAuraNumericAndKeywords`
        //  （摘掉 `RecordGrant(..., Auras.GrantTag)` 的属性 + `AddAuraKeyword` 的关键词）→ ③ 重放池卡光环。
        //  本方法在 `Auras.RecomposeCore` 的收尾被调用（`Auras.Recompose` 与 `Auras.RefreshInPlayNumericAndKeywords` 两条都经过），
        //  在同一 `BeginAuraRecompute/EndAuraRecompute` 窗口内把**环境模板**的常驻效果按当前棋盘重挂：
        //    · 因此「先摘再加」自动成立：上一拍挂的在我们进入前已被清掉；本拍按当前棋盘重新决定目标；
        //    · 载体/模板离场或附魔被摘 ⇒ 下一次 recompute/refresh 扫不到来源，旧修饰不再重挂（已清）；
        //    · 在 Recompose 窗口内 health 类授予由 EndAuraRecompute 统一结算（本两族不含 health 属性）。
        //  只读模板真值（enchantment_templates.json / cards_truth.json）落实，不发明数值：
        //    · SW64 Everstorm：模板 7c06b811… trigger20 ab0 ca30 buffOthers；buffEffect = buffType1 addStats rangeAttackChange -1；
        //      目标 criteria = targetsAffected10 friendlyUnits1 enemyUnits1 includeHero1 includeMinions1 includeSelf1
        //      attackFilter1 attackFilterOption10（`MeetsStatCriteria` case10 ⇒ 1 <= 候选.RangedAttack：只挑仍有远程攻击的单位）；
        //      卡面「down to a minimum of 1」⇒ 只对当前投影 RangedAttack > 1 的单位各挂一条 extrinsic -1（2→1、6→5；1 不再降、0 不动）。
        //      近战（attack）不改；英雄/部队都在目标内（includeHero+includeMinions，督军自己 includeSelf 也含）。
        //    · TL57 Acid Rain：模板 5a790d31… trigger240 ab0 ca30 buffOthers；buffEffect buffType3 addTrait trait480(vulnerable) traitValue1；
        //      目标 criteria = targetsAffected10 friendlyUnits1 enemyUnits1 includeMinions1（双方部队、不含督军、不含残骸）。
        //      通过 `UnitState.AddAuraKeyword("vulnerable",1)` 挂（`VulnerableRaw` 读 `Has("vulnerable") && KwValue>0` ⇒ raw=1）；
        //      英雄不加；DOT/易伤伤害走既有 Hurt/VulnerableDamagePart。
        //  ⚠️ 只认 SpellType200 模板且有对应 trigger 行；其它 20/240 池卡仍由既有 AuraSpecs / WhileInPlayVariablePass 处理，互不重叠。
        internal static int RunEnvB466WhileInPlayRefresh(BattleContext ctx)
        {
            if (ctx == null || ctx.Players == null || ctx.Players.Length < 2 || ctx.IsOver) return 0;
            int applied = 0;
            for (int p = 0; p < 2; p++)
            {
                var ps = ctx.Players[p]; if (ps == null) continue;
                var board = ps.Board; if (board == null) continue;
                for (int s = 0; s < board.Length; s++)
                {
                    var carrier = board[s];
                    if (carrier == null || carrier.Instance == null || carrier.Card == null) continue;
                    if (ctx.IsPendingDeath(carrier)) continue;
                    var active = carrier.Instance.ActiveEnchantments;
                    if (active == null || active.Count == 0) continue;
                    int count = active.Count;
                    for (int i = 0; i < count; i++)
                    {
                        var e = active[i];
                        if (e == null || e.Card == null) continue;
                        var card = e.Card;
                        if (card.SpellType != Enchantments.SpellTypeOffensiveCard) continue;
                        if (IsHandWrittenEnchantmentLane(card) || CarrierBodyCoversSelfEnchantment(e, carrier)) continue;
                        if (Enchantments.AllSpent(carrier.Instance, card)) continue;
                        // --- trigger 20 WhileInPlay：Everstorm（数据驱动：只对卡面/模板对得上的这一件生效）
                        if (card.Id == "7c06b8117fe86e74dbc454139da8653b")
                        {
                            for (int tp = 0; tp < 2; tp++)
                            {
                                var tb = ctx.Players[tp] != null ? ctx.Players[tp].Board : null;
                                if (tb == null) continue;
                                for (int ts = 0; ts < tb.Length; ts++)
                                {
                                    var t = tb[ts];
                                    if (t == null || t.Card == null) continue;
                                    if (ctx.IsPendingDeath(t)) continue;              // 原版只对 IsInPlay 的目标挂
                                    if (t.IsRemnant) continue;                       // includeRemnants 未开
                                    if (t.RangedAttack <= 1) continue;                // 卡面「down to a minimum of 1」：1 及以下不再减；攻击窗口之外（盲→0）也不挂
                                    t.RecordGrant("ranged", -1, Auras.GrantTag, caster: card.Name);   // source=光环 ⇒ Extrinsic=true；下一次 ClearAuraNumericAndKeywords 整份收回
                                    applied++;
                                }
                            }
                        }
                        // --- trigger 240 WhileInPlayVariable：Acid Rain（常驻 vulnerable 1，双方部队）
                        if (card.Id == "5a790d31393197845a833476a455c598")
                        {
                            for (int tp = 0; tp < 2; tp++)
                            {
                                var tb = ctx.Players[tp] != null ? ctx.Players[tp].Board : null;
                                if (tb == null) continue;
                                for (int ts = 0; ts < tb.Length; ts++)
                                {
                                    var t = tb[ts];
                                    if (t == null || t.Card == null) continue;
                                    if (ctx.IsPendingDeath(t)) continue;
                                    if (t.IsWarlord || t.IsRemnant) continue;        // 卡面 troops：只 minions（includeHero/includeRemnants 未开）
                                    t.AddAuraKeyword("vulnerable", 1);                 // 光环关键词：ClearAuraNumericAndKeywords 会 RawKw-1 收回
                                    applied++;
                                }
                            }
                        }
                    }
                }
            }
            return applied;
        }

        // ================================================================================================
        //  🆕 Round2 · trigger 280 AboutToAttack（GOF50 Dust Storm）— 攻击取消 + ca236 重定向
        // ================================================================================================
        //  判据（decomp_full）：
        //    · `BattleManager._ResolveAttack…:531` → `CheckUnitsCancellingAttack(bm, attacker, target)` 遍历全部在场卡
        //      `CardScript__HasCancelAttackAbility.c:40` → `HasCancelAttackEffect`：对卡的每件附魔（`TriggerOps(280)` 或
        //      数据位 AbilityTriggerPresence(280)==1）逐条 `CanTriggerAbility(280, bm, thisCard=该卡, actingCard=attacker, targetCard=target, ignoreRandomTrigger=0)`。
        //      Dust Storm ab0 acting=friendlyUnits+includeMinions（攻击者是载体方部队）/ ab1 acting=enemyUnits+includeMinions（攻击者是敌方部队）；
        //      boardCriteria `{triggerIf: 8 RandomChance, referenceValue: 25}` ⇒ `GetRandomInt(0,100) < 25` **每张卡每条 ability 各掷一次**。
        //    · 命中 ⇒ 原攻击被取消（CancelAttack/清 pending），对每张命中卡 `ResolveCancelAttack(卡, attacker, target, 1)`
        //      → `RawCardScript__OnTrigger(0x118, bm, thisCard=卡, actingCard=attacker, targetCard=target, 0, param_4=1, 0)`
        //      → `TriggerAbilities(…, param_8=1)` → `CanTriggerAbility(…, param_10=1)`：**ignoreRandomTrigger=1** ⇒ BoardAnalysis 跳过随机支
        //      （triggerIf=8 落「不比」= 通过；不会第二次掷骰）→ `PlayAbility(ca 236)`：
        //      `AddRedirectedAttack(bm, actingCard=attacker, targets[0], attacker.currentAttackType)` —— `targets[0]` 由本行 targetCriteria
        //      ta10 enemyUnits/friendlyUnits(相对载体) includeHero+includeMinions+includeRemnants max1 随机挑 1（`ResolveEnchantmentTargets`）。
        //    ⇒ 本实现：gate 只做一次（含唯一一次 25% 掷），过闸即交既有 `RunScriptedAttackRowOfEnchantment(ca236 → DeclareAttackCore(forced:true))`；
        //      外层 `DeclareAttackCore` 收到 true 直接 `return RuleCodes.OK`（不增 AttacksThisTurn、不扣行动额度），重定向的那一记由 forced:true 路径正常消耗额度。
        //      `forced:true` 的递归攻击不再进本闸（`!forced` 条件），不会连环重定向。
        //  ⚠️ 与既有取消路的边界：`Enchantments.FindCancelAttack` 现在跳过 SpellType200 模板（见 Enchantment.cs HasAboutToAttackAbility），
        //      故 `TryCancelAttackByOwnAboutToAttack` / `TryCancelAttackByUnits` 不再把环境模板当「无正文的 280」误取消；全部由本函数按上式处理。
        //      Bodyguard/池卡正文 280 等非模板来源仍走原有两函数（本函数不影响）。
        internal static bool _b466AboutToAttackGatePassed;
        internal static int _b466AboutToAttackRedirects;

        internal static bool TryEnvB466AboutToAttackCancel(BattleContext ctx, int atkP, int atkSlot, int tgtP, int tgtSlot)
        {
            if (ctx == null || ctx.IsOver || ctx.Players == null || ctx.Players.Length < 2) return false;
            if (atkP < 0 || atkP > 1 || tgtP < 0 || tgtP > 1) return false;
            var ab = ctx.Players[atkP].Board; var tb = ctx.Players[tgtP].Board;
            if (ab == null || tb == null || atkSlot < 0 || atkSlot >= ab.Length || tgtSlot < 0 || tgtSlot >= tb.Length) return false;
            var attacker = ab[atkSlot]; var target = tb[tgtSlot];
            if (attacker == null || !attacker.IsAlive || target == null || !target.IsAlive) return false;
            if (ctx.IsPendingDeath(attacker)) return false;
            bool passed = false; int done = 0; List<string> settled = null;
            for (int p = 0; p < 2; p++)
            {
                var ps = ctx.Players[p]; if (ps == null) continue;
                var board = ps.Board; if (board == null) continue;
                for (int s = 0; s < board.Length; s++)
                {
                    var u = board[s];
                    if (u == null || u.Instance == null) continue;
                    if (ctx.IsPendingDeath(u)) continue;
                    var active = u.Instance.ActiveEnchantments;
                    if (active == null || active.Count == 0) continue;
                    int count = active.Count;
                    for (int i = 0; i < count; i++)
                    {
                        var e = active[i];
                        if (e == null || e.Card == null) continue;
                        var card = e.Card;
                        if (card.SpellType != Enchantments.SpellTypeOffensiveCard) continue;
                        if (IsHandWrittenEnchantmentLane(card) || CarrierBodyCoversSelfEnchantment(e, u)) continue;
                        if (Enchantments.AllSpent(u.Instance, card)) continue;
                        var rows = card.TriggerAbilityRowsOf(280);
                        if (rows == null || rows.Length == 0) continue;
                        List<int> abilities = null;
                        for (int ri = 0; ri < rows.Length; ri++)
                        {
                            var rr = rows[ri];
                            if (rr == null || rr.Lg < 0) continue;
                            if (abilities == null) abilities = new List<int>(2);
                            if (!abilities.Contains(rr.Ab)) abilities.Add(rr.Ab);
                        }
                        if (abilities == null) continue;
                        abilities.Sort();
                        for (int ai = 0; ai < abilities.Count; ai++)
                        {
                            int abil = abilities[ai];
                            string why;
                            bool? gate = EnvB466AbilityGate(ctx, p, u, card, abil, 280, attacker, null, -1, target, out why);
                            if (gate == false) continue;
                            if (gate == null) { NoteEnvB466GateGap(card, abil, 280, why); continue; }
                            passed = true;
                            int n = RunEnvB466RunAbility(ctx, e, u, p, s, 280, "AboutToAttack", attacker, target, card, abil, rows);
                            if (n > 0)
                            {
                                done += n;
                                if (settled == null) settled = new List<string>(4);
                                settled.Add($"{(card.Name ?? "?")}[ab{abil}]×{n}");
                            }
                        }
                    }
                }
            }
            _b466EnvRowsExecuted += done;
            if (passed) _b466AboutToAttackRedirects++;
            if (done > 0 || passed)
                ctx.Log($"[B466-ENV-EVT] 环境附魔 AboutToAttack · 攻方「{(attacker.Name ?? "?")}」→「{(target.Name ?? "?")}」· trigger#280 ⇒ {(passed ? "有取消/重定向闸命中（第1次且唯一一次 25% 掷过闸；ResolveCancelAttack 的 ignoreRandomTrigger=1 不重掷）" : "无命中")}"
                      + (done > 0 ? $" · {string.Join("、", settled.ToArray())} 共 {done} 行/目标" : " · 过闸但 ca236 未产出行/目标（攻击仍按原版取消）"));
            return passed;
        }

        // ================================================================================================
        //  🆕 Round3 · SOR62 Raging Storm 自身 raw 环境卡 `trigger0 → chosenAbility 0 (drawCard)` 的一次性效果
        // ================================================================================================
        //  原版动态真值（主对话 oracle，fresh original practice battle stage50 turn2，P0 手7 牌库25）：
        //    `env.apply SOR62 army80 isPlayer=true` 经原版 ApplyEnvEffect → ok / rawFound / invokeError None；
        //    2.5s 后 P0 手 7→8（+ASH45）牌库 25→24；P1 同（双方各抽1，P0 手牌/牌库读数；oracle activeEnchantments P0/P1 **皆空** `enchP [] enchE []`）。
        //  ⇒ SOR62 raw 环境卡（cards_raw.json uniqueId=SOR62，cardShortId 651）`cardAbilities[0].trigger=0` 的唯一 logic：
        //      `chosenAbility=0(drawCard), playersAffected=0(Both), furtherMultiplier=0` ⇒ 打出/应用环境卡时**双方各抽 1**；
        //      它**不**走 `AddEffect`、**不**挂模板 ef43a236（offensive_env_cards.json 里的 -1 是该表对缺省值的哨兵；raw SO 真值是 0 Both）。
        //  全 39 张 env raw card 的 abilities 里 `chosenAbility==0` 只有这一行（见 notes §十一 扫描）⇒ 本方法只对含 ca0 行的环境卡生效。
        //  行执行复用既有 `RunDrawCardRowOfEnchantment`（owner=施放/应用方；pa=0 Both ⇒ 用同一个 `RuleCore.Draw` 给 owner 与 1-owner 各抽1；
        //  空牌库/疲劳/手牌上限等全部交既有 `Draw` 规则，不发明）。
        internal static int RunOwnDrawCardEnvRowsOfCard(BattleContext ctx, CardDef card, int owner, int triggerNumber, string by)
        {
            if (ctx == null || card == null) return 0;
            if (card.SpellType != Enchantments.SpellTypeOffensiveCard) return 0;
            if (owner != 0 && owner != 1) return 0;
            var abilities = CardDatabase.OffensiveEnvAbilitiesOf(card.Id);
            if (abilities == null || abilities.Length == 0) return 0;
            int drawn = 0;
            for (int ai = 0; ai < abilities.Length; ai++)
            {
                var a = abilities[ai];
                if (a == null || a.logic == null || a.trigger != triggerNumber) continue;
                for (int li = 0; li < a.logic.Length; li++)
                {
                    var lg = a.logic[li];
                    if (lg == null || lg.chosenAbility != ChosenDrawCard) continue;
                    int pa = lg.playersAffected;
                    if (pa < 0) pa = 0;   // raw cards_raw.json: SOR62 playersAffected=0 (Both)；offensive_env_cards.json 的 -1 = 生成器缺省哨兵
                    if (pa != 0 && pa != 10 && pa != 20)
                    {
                        NoteEnchantRowDataGapEx(card, null, $"环境卡 raw `chosenAbility 0 drawCard` 的 `playersAffected={lg.playersAffected}` 不认识 ⇒ 本行不结算");
                        continue;
                    }
                    var row = new CardDef.TriggerAbilityIndexSpec
                    {
                        Ab = ai, Lg = li, Trigger = a.trigger, TriggerValue = 0, Ca = ChosenDrawCard,
                        Ta = lg.targetsAffected, Pa = pa, Fm = 0, Mult = 0,
                    };
                    drawn += RunDrawCardRowOfEnchantment(ctx, owner, null, card, row, by);
                }
            }
            if (drawn > 0)
            {
                _b466EnvRowsExecuted += drawn;
                ctx.Log($"[B466-ENV-EVT] 环境卡「{card.Name ?? "?"}」自身 raw ability（trigger#{triggerNumber} · chosenAbility 0 drawCard）⇒ 实际抽 {drawn} 张（原版 SOR62 动态真值：双方各抽 1、不挂任何附魔）；by={by}");
            }
            return drawn;
        }
    }
}
