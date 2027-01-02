// RuleCore.Primitives_TutorDraw.cs — M1-06b 共享 helper 中性化（会话517 · 线E）· 定向抽牌（tutor）唯一原语
//
// 纯结构搬移：Dd2DrawSpecificInstance 自 StructuredAbility_DrawDeckWave2.cs（B06 波2 旧竖切宿主）原样整段迁出（同 partial 类 RuleCore）。
//   · Dd2DrawSpecificInstance ← 原 :366-393（doc 注释 + 方法体）：目标在牌库 ⇒ 抽该指定实例；不在 ⇒ 抽牌库顶；空库 ⇒ 走 RuleCore.Draw 疲劳。
// 只复用 RuleCore.Draw 同一批内部原语（AddCardToHandWithinLimit / DrawReferentScope / BeginAction / DrawCore / DeckDrawingInstanceIds）；
// 新原子 LineA.DrawExpanded（:334）与旧 Dd2DrawSpecificForSide 共用，旧名/调用点零改动。
// 旧宿主只留一行指针注释；其白名单表/形状闸/RunStructuredDrawDeckWave2Keyword/Dd2* 旧 lane helper 原样不动。
using System;
using System.Collections.Generic;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        /// <summary>
        /// 原版 `BattleManager__AddDrawSpecificCard.c` + `_ResolveDrawCard_d__432__MoveNext.c:183-200/271-295` + `BattleManager__DrawCardFromDeck.c:20-62`：
        ///   · 目标在牌库（含顶牌）⇒ 抽的就是目标；目标为空/不在牌库（理论到不了）⇒ 抽牌库顶；
        ///   · 入队时对目标置 `cardState 16 (inDeckDrawing)`；离库清；离库后的手牌上限/满手进墓地/抽到广播/draw trap 记账/本回合抽到记账全部复用
        ///     `RuleCore.Draw` 的同一批内部原语（`AddCardToHandWithinLimit` / `DrawReferentScope` / `BeginAction` / `DrawCore`），⛔ 不另写第二套抽牌规则。
        ///   · 牌库空 ⇒ 与 `RuleCore.Draw`/原版 `_ResolveDrawCard` 牌库空支一致走疲劳（本表候选来自牌库：空库时候选必为 0，根本不会调到这里）。
        /// </summary>
        static bool Dd2DrawSpecificInstance(BattleContext ctx, int side, CardInstance specific, string by)
        {
            var ps = ctx.Players[side];
            if (ps == null) return false;
            if (ps.Deck == null || ps.Deck.Count == 0) { Draw(ctx, side); return true; }   // 原版空库 → ResolveFatigue；RuleCore.Draw 等价
            CardInstance inst = (specific != null && ps.Deck.Contains(specific)) ? specific : ps.Deck[ps.Deck.Count - 1];
            if (inst == null) return false;
            // 原版 AddDrawSpecificCard.c:32 对目标 SetAsDeckDrawing（cardState 16）；我们同一张旁表 `DeckDrawingInstanceIds`。
            ctx.DeckDrawingInstanceIds.Add(inst.Id);
            ps.Deck.Remove(inst);                               // 原版 case 5 RemoveCardFromDeck（按引用 Remove，其余牌相对序不变、不洗牌）
            bool landed = AddCardToHandWithinLimit(ctx, side, inst);   // 原版 _AddDrawnCardToHand：Count < Max 才进手，否则刚抽的这张 SendToCemetery
            ClearDeckDrawingMark(ctx, inst);
            if (!landed) ctx.Emit(EvtKind.Draw, side, -1, inst.Card.Name, effect: "handFull", instanceId: inst.Id);
            using (DrawReferentScope.Seed(ctx, inst))
            using (BeginAction(ctx))
            {
                DrawCore(ctx, side, inst, true);                 // asDraw=true：广播 Draw / EvtKind.Draw（非换牌期）/ DrawnThisTurn=true，与 RuleCore.Draw 逐句相同
            }
            ctx.Log(by + "：定向抽到「" + inst.Card.Name + "」" + (landed ? "进手牌" : "手牌已满 ⇒ 进墓地") + "（specific=" + (specific != null && ReferenceEquals(inst, specific)) + "）");
            return true;
        }

    }
}
