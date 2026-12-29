// EnchantmentExecutor_B478.cs — 会话478 · W5-R2：**通用非环境附魔模板**（spellType 0 / cardType 20）的事件派发口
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
//   （白名单空 / 某行未放回 ⇒ 恒 false）。其它任何附魔模板（SAU53 Undying Legions、DA55/EC38/UM113… 尚未放回者、
//   GOF56 Deffkopta 等自挂模板）**一条都不碰**，仍走各自改前的路。所以本文件对既有 17349 条测试的净增量 =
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
        /// `EnvB466AbilityGate` → `RunEnvB466RunAbility`。返回真实结算的行/目标数。</summary>
        static int B478RunGenericForCarrier(BattleContext ctx, UnitState u, int owner, int slot, int triggerNumber, string triggerName,
                                            UnitState actingUnit, UnitState targetUnit, string eventLabel, List<string> settled)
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
                    bool? gate = EnvB466AbilityGate(ctx, owner, u, card, ab, triggerNumber, actingUnit, null, -1, targetUnit, out why);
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

        /// <summary>**trigger 190 `OtherUnitSummoned`**：真实部署广播（`EffectResolver.BroadcastWhenCore` 的 `WhenEventKind.Deploy`，
        /// 紧跟环境模板口之后）。观察者 = 除新单位以外的所有在场卡（含双方督军格）；actingCard = 新单位、targetCard = null。
        /// kind != Deploy 一声不响返回 0（Play 快照的 trigger 10 不在这里，见 notes 设计）。</summary>
        internal static int RunGenericB478OnPlayOrDeploy(BattleContext ctx, string kind, int who, CardDef card, UnitState subject, UnitState actingCard)
        {
            if (ctx == null || ctx.IsOver || ctx.Players == null || ctx.Players.Length < 2) return 0;
            if (!string.Equals(kind, WhenEventKind.Deploy, System.StringComparison.Ordinal)) return 0;
            if (_structuredSpecialBuffRows.Length == 0) return 0;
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
