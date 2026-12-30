// EnchantmentExecutor_B478.cs — 会话478 · W5-R2：**通用非环境附魔模板**（spellType 0 / cardType 20）的事件派发口
//
// ── 会话479 · T7 增补：trigger90 `OtherUnitDeath`（W5 白名单 DA55）──────────────────────────────
//   · 派发口 = 新同族文件 `EnchantmentExecutor_B478R4.cs` 的 `RunGenericB478R4OtherUnitDeath`；本文件 `RunGenericB478OnPlayOrDeploy`
//     在真实 `WhenEventKind.Die` 广播上转给它（`RuleCore.CleanupDeaths` 的 `BroadcastWhen(Die, …)` → `BroadcastWhenCore` 那一行本来就无条件调本方法；
//     `EffectResolver.cs` / `RuleCore.cs` 的 Die 广播调用零改动）。残骸被摧毁那一支在 `RuleCore.CleanupDeaths` 的 `if (u.IsRemnant)` 生产口最小接线（同一物理行追加调用，零行数变化）。
//   · `B478RunGenericForCarrier` 对 trigger90 改走 `B478R4OtherUnitDeathAbilityGate`（原版 `CardAbility.CanTriggerAbility` 的 ability 级 targetCriteria 对 targetCard=死者求值；
//     既有 `EnvB466AbilityGate` 对非空 targetCriteria 一律回 null 缺口，DA55 truth 恰是 `{ta10,enemyUnits1,includeMinions1,includeRemnants1}`）。其它 trigger 逐字旧路。
//
// ── 会话479 · T6 增补：trigger10 `OtherCardPlayed`（W5 白名单 GOF71 / UM44）────────────────────────
//   · 派发口 = 同文件 `RunGenericB478OtherCardPlayed`，由 `BroadcastWhenCore` 的 Play 跳经 `RunGenericB478OnPlayOrDeploy` 进入。
//     原版：`BattleManagerSupport__BroadcastCardPlayed.c` → `allCardsInPlay(+0x470)` 逐张（出牌那张自己不进「other」那一支）
//     `CardScript.ResolveCardPlayed` → `RawCardScript__OnCardPlayedWithTarget.c` `param_3 != param_4` ⇒ `TriggerAbilities(10, …)`
//     → 附魔尾块逐件 `activeEnchantments(+0x110)` 调 `CardAbility__CanTriggerAbility` → 过了才 `TriggerAbility`。
//     本仓真实 Play 广播只有两处：`RuleCore.PlayCardCore`（单位牌，subject=刚落位的 UnitState）与 `EffectResolver.PlayTacticCore`
//     （战术/防御牌，只有 CardDef 没有 UnitState）。两处 `BroadcastWhen(Play)` 已在 `BroadcastWhenCore:10255` 调到 B478。
//   · 观察者扫描双方棋盘含督军格（`OtherCardPlayed` = 「别的在场卡」）；acting = 刚打出的那张牌。
//     本波两张模板的 actingCardCriteria 都只收「己方部队」（UM44 另加 keywordFilter10 Vehicle），logic target 都是 ta80；
//     原版 `AbilityLogic__GetTargets.c` 的 ta80 = 直接返回 actingCard 本人（B115 `ResolveEnchantmentRowTargets` case80；
//     `TaGoesThroughCriteriaFilter(80)=false`）。⇒ 这里只在「打出的是一张有 UnitState 的部队牌」时进闸与执行：
//     actingUnit = 那张部队；targetUnit = null（trigger10 无 targetCard）。非部队牌没有 UnitState，两张模板的 ta80 都指不到人，
//     原版卡种白名单也不收法术牌 ⇒ 直接 0，不送进 `EnvB466ActingPlayedCardAllows`（那会对 UM44 的 keywordFilter 报一次无意义的「判不了」）。
//   · 时长按 live truth（不是按卡面字面猜）：GOF71 外层 `untilEndOfTurn=1` 由 W5 `SpUntilEndOfTurn` 写进外层附魔记录，
//     回合末既有 `EnqueueSpecialBuffEndOfTurnEnchantmentRemovals` 摘掉督军身上这条外层；模板内层 buff 的 until* 五位全 0 ⇒
//     走既有 `RunEnvB466RunAbility → RunEnchantmentLogicRows → RunAbilityBuffRowOfEnchantment → ApplyAbilityBuff`：
//     GOF71 = case3 addTrait(460→"flank", traitValue 0) → `ApplyAddTraitRecordRow` 的 AddKeyword("flank",0)；
//     UM44 = case1 addStats(armourChange 1) → `AddKeyword("armour",1)`（Armor 同步 +1）。两条都只落在被触发的那张部队本人身上，
//     不是全场光环、不是载体督军；内层记录无到期位 ⇒ 单位身上的 trait/护甲不随回合末外层摘除而消失（原版 `CardScript__RemoveEffect.c`
//     case 0xc/0xf/0x10 只从载体 param_1 的 activeEffects/activeEnchantments 摘外层，不波及其他单位）。
//   · 单 owner：白名单放回后 W5 战术正文只走 `StructuredAbility_SpecialBuff.RunStructuredSpecialBuffTacticBody`（旧正文/DoPersist 不跑），
//     本口只派发 `StructuredSpecialBuffTemplateDispatchEnabled(tmpl)` 为真的非环境模板；其它模板、旧文本常驻路一条都不碰。
//
// ── 为什么需要它（会话477 W5 四红的根因之一）──────────────────────────────────────────────────────
//   原版 `RawCardScript__TriggerAbilities.c:49-197` 的附魔尾块：载体每逢一个 trigger，都把它 `activeEnchantments(+0x110)`
//   里每件**附魔卡自己**的 `cardAbilities` 按 `ability.trigger == 传入 trigger` 一起派发。本仓已有的通用口：
//     · `FireEnchantmentAbilitiesByNumber`（数值路 60/185/187/210/410）与 `RunEnchantmentLogicRowsByKeyword`（关键词路
//       slay/mob/backlash/…）—— 都要求**有人先在这个时机对载体调 `FireTriggerAt` / `FireTriggerByNumber`**；
//     · `EnchantmentExecutor_B466.cs` 的 TurnStart(30)/TurnEnd(40)/OtherCardPlayed(10)/OtherUnitSummoned(190)… 只扫
//       `card.SpellType == 200`（环境卡附魔）—— **非环境模板（本波 10 张全是 spellType 0）一条也进不去**。
//   ⇒ 会话477 的 W5 把整条正文切到「只挂模板」后，AM51 Cadia Stands 的 trigger 31 / TAU42 Experimental Drones 的
//     trigger 190 在整局里**从未被派发** ⇒ 旧行为消失。本文件补的就是这两个「事件 → 模板 ability」的派发跳。
//
// ── 原版依据（第一权威 d:/2/tools/decomp_full/，只读）──────────────────────────────────────────────
//   · trigger 31 `TurnStartPlayer`：`CardScript__OnTurnStart.c:137` 先 `RawCardScript__OnTrigger(raw, 0x1e /*30 TurnStart*/,
//     …, actingCard = thisCard, targetCard = 0)`；`:141` `if (param_2 != *(char *)(thisCard + 0x40)) return;` —— 只有
//     **当前行动方自己的卡**继续；`:145` 再 `OnTrigger(raw, 0x1f /*31 TurnStartPlayer*/, …, actingCard = thisCard, targetCard = 0)`。
//     `OnTrigger` 的共享尾块就是上面的附魔趟 ⇒ 己方督军身上的模板行 trigger 31 在**每个己方回合开始**响一次。
//   · trigger 190 `OtherUnitSummoned`：`BattleManagerSupport__BroadcastUnitSummoned.c` → 每个在场观察者
//     `CardScript__ResolveUnitSummoned.c:31` `OnTrigger(0xbe, thisCard = 观察者, actingCard = 新单位, targetCard = 0)`，
//     观察者 != 新单位。本仓真实部署广播 = `EffectResolver.BroadcastWhenCore` 的 `WhenEventKind.Deploy` 跳
//     （B466 的环境模板同在此处接入）。
//   · 目标/闸：`AbilityLogic__PlayAbility.c` ca30/40/70 等与 `CardAbility__CanTriggerAbility.c` 的三道 ability 级 criteria；
//     本文件**不重造** —— 直接复用 B466 已落地并由断言验过的 `EnvB466AbilityGate`（读 cards_truth 模板 ability）与
//     `RunEnvB466RunAbility`（chance 掷骰 → `RunEnchantmentLogicRows`（B115 的 ca 执行器）→ ca30/40 的 addStats/限时收尾）。
//
// ── 爆半径闸（⛔ 别放宽）──────────────────────────────────────────────────────────────────────────
//   只处理 `StructuredSpecialBuffTemplateDispatchEnabled(card)` 为真的模板 —— 即 **W5 白名单当前放回的行所指向的模板**
//   （白名单空 / 某行未放回 ⇒ 恒 false）。其它任何附魔模板（SAU53 Undying Legions、EC38/UM113… 尚未放回者、
//   GOF56 Deffkopta 等自挂模板）**一条都不碰**，仍走各自改前的路。（会话479 T7 起 DA55 已放回，其 trigger90 走同族 `EnchantmentExecutor_B478R4.cs`；本文件 31/190/10 扫描对 DA55 仍零行命中。）
//   所以本文件对既有 17349 条测试的净增量 =
//   只有「白名单里已放回的行在真实事件上真的结算」这一件事。
//
// ── 自证（改哪句会红）─────────────────────────────────────────────────────────────────────────────
//   · 删掉 RuleCore.BeginTurnTail 的 `RunGenericB478TurnStartPlayerPass(ctx)` 调用 ⇒ B478 的 AM51 正例红（回合开始不多 Shock Trooper）；
//   · 去掉 `owner == ctx.Active` 那道扫侧（改扫双方）⇒ B478「敌方回合开始不给我方召」红；
//   · 去掉 Deploy 跳调用 ⇒ B478 的 BL75 正例红（敌方部署不加 Vulnerable）；
//   · 去掉 `ReferenceEquals(u, summoned)` 自排除 ⇒ 新单位自己身上若有模板会对自己响（负例）；
//   · 把 `StructuredSpecialBuffTemplateDispatchEnabled` 改成恒 true ⇒ 未放回行（如 TAU42）的模板也会被派发 ⇒ 与 B477/B478 的「未放回」守卫红。
using System.Collections.Generic;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        /// <summary>B478 通用非环境模板派发口真正结算出去的行/目标数（诊断读数，⛔ 不参与判据）。</summary>
        internal static int _b478GenericRowsExecuted;
        public static int GenericTemplateRowsExecutedForTest { get { return _b478GenericRowsExecuted; } }
        public static void ResetGenericTemplateDispatchForTest() { _b478GenericRowsExecuted = 0; }

        /// <summary>单个在场载体 `u`（属主 `owner`，格号 `slot`）身上**已放回的通用模板**在 `triggerNumber` 上的派发。
        /// 每件模板：登记闸（已放回 / 非环境 / 非手写链 / 未花 / 有这条 trigger 的真值行）→ 逐 ability 过
        /// `EnvB466AbilityGate` → `RunEnvB466RunAbility`。返回真实结算的行/目标数。
        /// <para>`actingDef` / `actingSeat`（会话479 · T6，可选尾参）：trigger10 的 acting 是刚打出的牌；部队牌由 `actingUnit`（UnitState）
        /// 过闸，非部队牌只剩 CardDef + 出牌方座位 —— 由 `EnvB466AbilityGate` 的 actingDef 支判。既有两个入口（trigger31/190）不传，逐字旧行为。</para></summary>
        static int B478RunGenericForCarrier(BattleContext ctx, UnitState u, int owner, int slot, int triggerNumber, string triggerName,
                                            UnitState actingUnit, UnitState targetUnit, string eventLabel, List<string> settled,
                                            CardDef actingDef = null, int actingSeat = -1, int deadOwner = -1)
        {
            if (ctx == null || ctx.IsOver || u == null || u.Instance == null) return 0;
            if (owner < 0 || owner > 1) return 0;
            if (ctx.IsPendingDeath(u)) return 0;
            var active = u.Instance.ActiveEnchantments;
            if (active == null || active.Count == 0) return 0;
            int done = 0;
            int count = active.Count;
            for (int i = 0; i < count; i++)
            {
                var e = active[i];
                if (e == null || e.Card == null) continue;
                var card = e.Card;
                if (!StructuredSpecialBuffTemplateDispatchEnabled(card)) continue;     // 只派发已放回行的模板（见文件头「爆半径闸」）
                if (card.SpellType != 0) continue;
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
                for (int ai = 0; ai < abilities.Count; ai++)
                {
                    int ab = abilities[ai];
                    string why;
                    // 会话479 · T7：trigger90 的 truth 模板 ability 级 targetCriteria 非空（DA55 = 敌方部队/残骸筛选；B466 原闸对该格一律回 null 缺口）⇒ 走 B478R4 的 Die 专用闸（其它 trigger 仍逐字 EnvB466AbilityGate）。
                    bool? gate = triggerNumber == 90
                               ? B478R4OtherUnitDeathAbilityGate(ctx, owner, u, card, ab, actingUnit, targetUnit, deadOwner, out why)
                               : EnvB466AbilityGate(ctx, owner, u, card, ab, triggerNumber, actingUnit, actingDef, actingSeat, targetUnit, out why);
                    if (gate == false) continue;
                    if (gate == null) { NoteEnvB466GateGap(card, ab, triggerNumber, why); continue; }
                    int n = RunEnvB466RunAbility(ctx, e, u, owner, slot, triggerNumber, triggerName, actingUnit, targetUnit, card, ab, rows);
                    if (n > 0)
                    {
                        done += n;
                        if (settled != null) settled.Add($"{(card.Name ?? "?")}[ab{ab}]×{n}");
                    }
                }
            }
            _b478GenericRowsExecuted += done;
            if (done > 0 && ctx != null && settled != null && settled.Count > 0)
                ctx.Log($"[B478-GENERIC-EVT] 附魔模板 {eventLabel} · trigger#{triggerNumber}({triggerName}) · 载体「{(u.Name ?? "?")}」⇒ {string.Join("、", settled.ToArray())}，共结算 {done} 行/目标"
                      + "（通用非环境模板派发口；原版 `RawCardScript__TriggerAbilities.c:49-197` 附魔尾块）");
            return done;
        }

        /// <summary>**trigger 31 `TurnStartPlayer`**：己方回合开始（`RuleCore.BeginTurnTail` 的 turn_start 段，紧跟环境模板 TurnStart 口之后）。
        /// 原版 `CardScript__OnTurnStart.c:141/:145`：只在`当前行动方自己的卡`上发 ⇒ 只扫 `ctx.Active` 的棋盘（含督军格）；
        /// actingCard = 载体自己、targetCard = null。</summary>
        internal static int RunGenericB478TurnStartPlayerPass(BattleContext ctx)
        {
            if (ctx == null || ctx.IsOver || ctx.Players == null || ctx.Players.Length < 2) return 0;
            if (ctx.Active < 0 || ctx.Active > 1) return 0;
            if (_structuredSpecialBuffRows.Length == 0) return 0;      // 白名单空 ⇒ 一声不响、连棋盘都不扫
            int p = ctx.Active;
            var ps = ctx.Players[p];
            var board = ps != null ? ps.Board : null;
            if (board == null) return 0;
            int done = 0; List<string> settled = null;
            for (int s = 0; s < board.Length; s++)
            {
                var u = board[s];
                if (u == null || u.Instance == null) continue;
                var got = new List<string>(2);
                int n = B478RunGenericForCarrier(ctx, u, p, s, 31, "TurnStartPlayer", u, null, "turnstartplayer(active=P" + p + ")", got);
                if (n > 0)
                {
                    done += n;
                    if (settled == null) settled = new List<string>(4);
                    settled.Add($"{(u.Name ?? "?")}×{n}");
                }
            }
            return done;
        }

        /// <summary>**trigger 10 `OtherCardPlayed`**（会话479 · T6）：真实 Play 广播（`EffectResolver.BroadcastWhenCore` 的 `WhenEventKind.Play`，
        /// 紧跟环境模板口之后；生产调用点只有 `RuleCore.PlayCardCore` 的单位牌与 `EffectResolver.PlayTacticCore` 的战术牌两处）。
        /// 原版 `BroadcastCardPlayed`：对场上每张「别的」卡（含双方督军格）发 OtherCardPlayed，actingCard = 刚打出的牌、targetCard = null。
        /// <para>本口只处理有 UnitState 的部队牌：W5 已放回的两张 trigger10 模板 acting 闸都只收己方部队（UM44 另要 Vehicle），
        /// 目标 ta80 = actingCard 本人；非部队牌没有 UnitState 可当 acting/目标，原版卡种白名单也拒法术牌 ⇒ 直接 0（连闸都不送）。
        /// 观察者 `u` 不是刚打出的那张（`ReferenceEquals(u, playedUnit)` 自排除；督军载体本来就与部队不同）。</para></summary>
        internal static int RunGenericB478OtherCardPlayed(BattleContext ctx, int who, CardDef card, UnitState playedUnit)
        {
            if (ctx == null || ctx.IsOver || ctx.Players == null || ctx.Players.Length < 2) return 0;
            if (card == null || who < 0 || who > 1) return 0;
            if (_structuredSpecialBuffRows.Length == 0) return 0;
            if (playedUnit == null) return 0;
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
                    if (ReferenceEquals(u, playedUnit)) continue;               // 原版 OnCardPlayedWithTarget：thisCard != cardPlayed 才走 trigger10
                    var got = new List<string>(2);
                    done += B478RunGenericForCarrier(ctx, u, p, s, 10, "OtherCardPlayed", playedUnit, null,
                                                     $"othercardplayed(played「{card.Name ?? "?"}」by P{who})", got, card, who);
                }
            }
            return done;
        }

        /// <summary>**`BroadcastWhenCore` 的 Play / Deploy 跳分发口**：Play → trigger10 `OtherCardPlayed`（会话479 · T6）；
        /// Deploy → trigger190 `OtherUnitSummoned`（会话478）。其它 kind 一声不响返回 0。
        /// <para>Deploy：观察者 = 除新单位以外的所有在场卡（含双方督军格）；actingCard = 新单位、targetCard = null。</para></summary>
        internal static int RunGenericB478OnPlayOrDeploy(BattleContext ctx, string kind, int who, CardDef card, UnitState subject, UnitState actingCard)
        {
            if (ctx == null || ctx.IsOver || ctx.Players == null || ctx.Players.Length < 2) return 0;
            if (_structuredSpecialBuffRows.Length == 0) return 0;
            if (string.Equals(kind, WhenEventKind.Play, System.StringComparison.Ordinal))
                return RunGenericB478OtherCardPlayed(ctx, who, card, subject ?? actingCard);
            // 会话479 · T7：trigger90 OtherUnitDeath（真实 Die 广播：RuleCore.CleanupDeaths → BroadcastWhenCore:10255；who = 死者属主、subject = 死者、actingCard = 凶手/来源卡）。
            if (string.Equals(kind, WhenEventKind.Die, System.StringComparison.Ordinal))
                return RunGenericB478R4OtherUnitDeath(ctx, who, subject, actingCard);
            if (!string.Equals(kind, WhenEventKind.Deploy, System.StringComparison.Ordinal)) return 0;
            var summoned = subject ?? actingCard;
            if (summoned == null || summoned.Card == null) return 0;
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
                    if (ReferenceEquals(u, summoned)) continue;                 // 原版 ResolveUnitSummoned：thisCard == 新单位不走「别的单位」那跳
                    var got = new List<string>(2);
                    done += B478RunGenericForCarrier(ctx, u, p, s, 190, "OtherUnitSummoned", summoned, null, $"otherunitsummoned(「{summoned.Name ?? "?"}」)", got);
                }
            }
            return done;
        }
    }
}
