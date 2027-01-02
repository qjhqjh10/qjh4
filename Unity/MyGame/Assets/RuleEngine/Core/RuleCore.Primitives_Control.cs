// RuleCore.Primitives_Control.cs — M1-06 原语中性化（会话517 · 线E）· 控场唯一原语（只搬移，行为零变化）
//
// 纯结构搬移：以下原语从旧竖切宿主 StructuredAbility_Control.cs 原样整段迁出（同一 partial 类 RuleCore）。
// 旧名（RuleCore.CtlStunOne / CtlDestroyOne / CtlDestroyDeathType）与全部调用点零改动；旧宿主只留一行指针注释，
// 其 B05 白名单表与 RunCtlStun/RunCtlDestroy/RunCtlRecall 等旧 lane 逻辑原样不动。
//   · CtlStunOne          ← 原 :439-475（doc 注释 + 方法体）
//   · CtlDestroyDeathType ← 原 :493-510（doc 注释 + 方法体）
//   · CtlDestroyOne       ← 原 :512-532（doc 注释 + 方法体）
// 新原子（LineA.Stun/Destroy、Active.Stun、Builtin 等）与旧 lane 继续共用这一份唯一控场口（眩晕/直接摧毁/死因码）。
using System;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        /// <summary>
        /// 对一个目标施加原版 ca130 stun。返回 true = 原版 `CardScript.Stun` 会返回 true（调用方据此计成功数/广播）。
        /// 逐闸：RawCardScript.IsUnit（Minion 或 Hero）→ cardState ∈ IsInPlay 四档（引擎 IsUnitInPlay）→ unstunnable 免疫 →
        /// AddTraitSilently(100)（已有同 trait 不叠层；仍有返回 true 并重播状态/广播）→ 清 StunnedAtStartOfTurn。
        /// </summary>
        static bool CtlStunOne(BattleContext ctx, UnitState t, string by, string source)
        {
            if (ctx == null || t == null || t.Card == null) return false;
            string ty = t.Card.Type ?? "";
            bool isUnit = string.Equals(ty, "unit", StringComparison.OrdinalIgnoreCase) || string.Equals(ty, "hero", StringComparison.OrdinalIgnoreCase);
            if (!isUnit) return false;                        // CardScript.Stun.c:42：RawCardScript.IsUnit()==false ⇒ return 0（无广播）
            if (!IsUnitInPlay(ctx, t)) return false;          // :44-45：cardState ∉ {2,15,3,17} ⇒ return 0
            if (StunBlockedByTraits(t))                       // :46-47：HasCurrentTrait(unstunnable 250) ⇒ 不施加、return 0
            {
                ctx.Log(by + "：「" + source + "」想眩晕 " + t.Name + "，但它有 unstunnable（原版 CardScript__Stun.c:46 免疫，不加 trait、不广播）");
                return false;
            }
            bool already = t.Has(KeywordTable.Stun);
            if (!already)
            {
                // :48 AddTraitSilently(100)：首次挂上（AddKeyword 同时清同名 removeTrait 簿记 = :101 RemoveActiveEffects(4,100)）。
                t.AddKeyword(KeywordTable.Stun, 1);
                EmitStatusApplied(ctx, t, KeywordTable.Stun, reapply: false);
            }
            else
            {
                // AddTraitSilently.c:45-48：同 id trait 已在 ⇒ 直接 return，不加第二层/不建第二条；但 CardScript.Stun 仍往下走并返回 true
                // ⇒ DisplayStatusAnim 重播（reapply:true）+ ResolveAction 的 BroadcastUnitStunned 再发一次。
                EmitStatusApplied(ctx, t, KeywordTable.Stun, reapply: true);
            }
            // :98 清 stunnedAtStartOfTurn（首挂/重施加都清）；原版另清 canAct/canAttack 两位，本引擎这两个口由 IsStunned 派生闸读（RuleCore 四道 ErrStunned）。
            t.StunnedAtStartOfTurn = false;
            BroadcastKeywordEvent(ctx, WhenEventKind.GetsStun, t);
            ctx.Log(by + "：`chosenAbility 130`（stun）⇒ " + t.Name + (already ? " 已经眩晕：原版 AddTraitSilently 同 id 不再加层，仍返回真并重播广播"
                : " 获得 trait stun(100)（原版 CardScript__Stun.c:48 AddTraitSilently(100)；到自己下个回合末由 OnTurnEnd 摘除）"));
            return true;
        }

        /// <summary>原版 ca110 的 deathType 码（AbilityLogic PlayAbility 进入 DestroyUnit 循环前的 cardEffect1）：SpellType 卡 → 30 Tactic；
        /// 单位卡且 trigger∈{50,60} → 同当前回合方 15 / 异方 10；其余（DA67 trigger690）→ 0 Unknown。</summary>
        static int CtlDestroyDeathType(BattleContext ctx, UnitState actingCard, CardDef actingCardDef, int trigger)
        {
            var def = actingCard != null && actingCard.Card != null ? actingCard.Card : actingCardDef;
            string ty = def != null ? (def.Type ?? "") : "";
            if (string.Equals(ty, "tactic", StringComparison.OrdinalIgnoreCase) || string.Equals(ty, "defence", StringComparison.OrdinalIgnoreCase)
                || string.Equals(ty, "whispers", StringComparison.OrdinalIgnoreCase)) return UnitDeathType.Tactic;
            if (string.Equals(ty, "unit", StringComparison.OrdinalIgnoreCase) || string.Equals(ty, "hero", StringComparison.OrdinalIgnoreCase))
            {
                if (trigger == 50 || trigger == 60)
                {
                    int actor = actingCard != null ? actingCard.OwnerSeat : -1;
                    return ctx != null && actor == ctx.Active ? UnitDeathType.CombatDefender : UnitDeathType.CombatAttacker;
                }
            }
            return UnitDeathType.Unknown;
        }

        /// <summary>
        /// 直接摧毁一个目标 —— 与既有 `EffectResolver.DoDestroy`（:4336-4379）同一形态、同一批死亡原语：
        /// 原版 ca110 循环内 `HasCurrentTrait(invulnerable)` 跳过；否则置 0 血（⛔ 不走 Hurt：不减护甲、不触发伤害吸收）→
        /// `CleanupDeaths(actingCard:…, deathType:…, maySurvive:false)`（真死/残骸翻面/幸存者绕过/Backlash/死亡广播全在这一口）→
        /// 非延后批立即 `TryCreditKill`。返回 true = 已对它执行摧毁（含翻成残骸）。
        /// </summary>
        static bool CtlDestroyOne(BattleContext ctx, UnitState actingCard, int deathType, UnitState t, string by, string source)
        {
            if (ctx == null || t == null || !t.IsAlive) return false;
            if (t.Has(ConditionEval.Invulnerable))
            {
                ctx.Log(by + "：「" + source + "」想摧毁 " + t.Name + "，但它有 Invulnerable —— 挡下了（原版 AbilityLogic ca110 循环内 HasCurrentTrait(0x136) 跳过）");
                return false;
            }
            int o2, s2;
            if (!FindUnit(ctx, t, out o2, out s2)) { ctx.Log(by + "：摧毁 " + t.Name + "，但它已经不在场上"); return false; }
            t.Health = 0;                                      // 摧毁 = 直接置死（⛔ 不是伤害；护甲不参与）
            CleanupDeaths(ctx, o2, s2, actingCard: actingCard, deathType: deathType);
            if (!ctx.DeathsDeferred) TryCreditKill(ctx, actingCard, o2, t);
            return true;
        }

    }
}
