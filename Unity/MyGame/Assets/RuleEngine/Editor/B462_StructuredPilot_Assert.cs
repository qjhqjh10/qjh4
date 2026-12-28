// B462_StructuredPilot_Assert.cs — 会话462 · truth 驱动的白名单卡×整条通道最小竖切自检（会话463 保留原两例并并入第 2 批）
// 真卡真 PlayCard（RuleCore.NewBattle → PlayCard → PumpActionQueues），不启动场景/服务端。
// 本文件断言原两例 AM10/SW13 结构化路径结果及邻路未变；末尾调用 B463_StructuredBatch2_Assert.Run() 并累加其 pass/fail（15 张卡矩阵的新例在 B463）。
using System;
using System.Collections.Generic;
using System.Linq;
using RuleEngine;
using UnityEngine;

public static class B462_StructuredPilot_Assert
{
    public static int Pass { get; private set; }
    public static int Fail { get; private set; }
    static void Ok(bool cond, string name, string detail = "")
    {
        if (cond) { Pass++; Debug.Log("[B462] PASS " + name + (detail == "" ? "" : " | " + detail)); }
        else { Fail++; Debug.LogError("[B462] FAIL " + name + " | " + detail); }
    }
    static CardDef Get(List<CardDef> pool, string id) { return pool.FirstOrDefault(c => c != null && c.Id == id); }
    static BattleContext Ctx(List<CardDef> pool)
    {
        var d0 = new List<CardDef> { new CardDef("B462_HERO0", "Hero0", "hero", "", null, "Test", 0, 2, 30, 0) };
        var d1 = new List<CardDef> { new CardDef("B462_HERO1", "Hero1", "hero", "", null, "Test", 0, 2, 30, 0) };
        var ctx = RuleCore.NewBattle(d0, d1, seed: 0, shuffle: false, cardPool: pool);
        RuleCore.PumpActionQueues(ctx);
        for (int p = 0; p < 2; p++)
        {
            ctx.Players[p].Hand.Clear(); ctx.Players[p].Deck.Clear(); ctx.Players[p].Discard.Clear();
            ctx.Players[p].Energy = 10; ctx.Players[p].MaxEnergy = 10;
        }
        return ctx;
    }
    static int BoardCount(PlayerState ps, string id) { return ps.Board.Count(u => u != null && u.Card != null && u.Card.Id == id); }
    static UnitState OnBoard(PlayerState ps, string id) { return ps.Board.FirstOrDefault(u => u != null && u.Card != null && u.Card.Id == id); }
    static bool AiSeesPlayable(BattleContext ctx, string id)
    {
        return SimpleAI.EnumerateActions(ctx, 0).Any(a => a.Kind == AiActionKind.PlayCard && a.HandInst != null && a.HandInst.Card != null && a.HandInst.Card.Id == id);
    }

    public static void Run()
    {
        Pass = 0; Fail = 0;
        try
        {
            var pool = CardDatabase.Load();
            Ok(pool != null && pool.Count == 1142, "pilot.pool.count", "pool=" + (pool == null ? -1 : pool.Count));
            if (pool == null || pool.Count == 0) return;
            var am10 = Get(pool, "AM10"); var sw13 = Get(pool, "SW13"); var am72 = Get(pool, "AM72"); var sau16 = Get(pool, "SAU16");
            Ok(am10 != null && sw13 != null, "pilot.cards.present");

            // ---- truth DTO：整表可反序列化 + 两条精确载荷 ----
            CardAbilitiesTruth.WarmUp();
            Ok(CardAbilitiesTruth.IsLoaded && CardAbilitiesTruth.Count == 1351, "truth.loaded", "count=" + CardAbilitiesTruth.Count);
            var ta = CardAbilitiesTruth.Find("AM10"); var ts = CardAbilitiesTruth.Find("SW13");
            Ok(ta != null && ta.abilities != null && ta.abilities.Length == 1 && ta.abilities[0].trigger == 0 && ta.abilities[0].logic.Length == 1
               && ta.abilities[0].logic[0].chosenAbility == 70 && ta.abilities[0].logic[0].playersAffected == 10
               && ta.abilities[0].logic[0].summon != null && ta.abilities[0].logic[0].summon.unitsToSummon.SequenceEqual(new[] { "AM5" })
               && ta.abilities[0].logic[0].summon.createAtPos == 14 && ta.abilities[0].logic[0].summon.moveToPos == 14, "truth.AM10.ca70.AM5");
            Ok(ts != null && ts.abilities != null && ts.abilities.Length == 1 && ts.abilities[0].trigger == 0 && ts.abilities[0].logic.Length == 1
               && ts.abilities[0].logic[0].chosenAbility == 100 && ts.abilities[0].logic[0].playersAffected == 10
               && ts.abilities[0].logic[0].summon != null && ts.abilities[0].logic[0].summon.unitsToSummon.SequenceEqual(new[] { "SW5" }), "truth.SW13.ca100.SW5");

            // ---- 所有权：只两卡 rally/trigger0；同卡别的路及其他卡不接管 ----
            Ok(RuleCore.StructuredPilotOwnsKeywordForTest(am10, "rally") && RuleCore.StructuredPilotOwnsTriggerForTest(am10, 0), "owner.AM10.rally.trigger0");
            Ok(!RuleCore.StructuredPilotOwnsKeywordForTest(am10, "duty") && !RuleCore.StructuredPilotOwnsTriggerForTest(am10, 400) && !RuleCore.StructuredPilotOwnsTriggerForTest(am10, 1), "owner.AM10.other.lanes.false");
            Ok(RuleCore.StructuredPilotOwnsKeywordForTest(sw13, "rally") && RuleCore.StructuredPilotOwnsTriggerForTest(sw13, 0), "owner.SW13.rally.trigger0");
            Ok(!RuleCore.StructuredPilotOwnsKeywordForTest(sw13, "strike") && !RuleCore.StructuredPilotOwnsTriggerForTest(sw13, 1), "owner.SW13.other.lanes.false");
            // 会话463：TAU67 已升入白名单（见 B463）；这条负例改用仍未接管的 SAU16（带 boardCriteria 条件，形状闸拒绝）。
            Ok(!RuleCore.StructuredPilotOwnsKeywordForTest(am72, "rally") && !RuleCore.StructuredPilotOwnsKeywordForTest(sau16, "rally")
               && !RuleCore.StructuredPilotOwnsTriggerForTest(sau16, 0) && !RuleCore.StructuredPilotOwnsTriggerForTest(sau16, 560), "owner.other.cards.false");

            // ---- AM10：实际 PlayCard，AM5 恰一张在己方棋盘，数值/资源/其他区域逐项核 ----
            RuleCore.ResetStructuredPilotForTest();
            var ctx = Ctx(pool); var ps = ctx.Players[0]; var os = ctx.Players[1];
            ps.Hand.Add(ctx.NewInstance(am10));
            Ok(AiSeesPlayable(ctx, "AM10"), "AI.sees.AM10.PlayCard");
            int landed;
            int code = RuleCore.PlayCard(ctx, 0, 0, 0, out landed); RuleCore.PumpActionQueues(ctx);
            var am5 = OnBoard(ps, "AM5");
            Ok(code == RuleCodes.OK && landed >= 0 && landed < BoardSpec.Size, "AM10.PlayCard.OK", "code=" + code + " landed=" + landed);
            Ok(RuleCore.StructuredPilotExecutionsForTest == 1, "AM10.structured.owner.exec.once", "exec=" + RuleCore.StructuredPilotExecutionsForTest);
            Ok(BoardCount(ps, "AM10") == 1 && BoardCount(ps, "AM5") == 1 && BoardCount(os, "AM5") == 0, "AM10.AM5.count.side.once", "ownAM10=" + BoardCount(ps, "AM10") + " ownAM5=" + BoardCount(ps, "AM5") + " oppAM5=" + BoardCount(os, "AM5"));
            Ok(am5 != null && am5.Attack == 1 && am5.Health == 3 && am5.MaxHealth == 3 && am5.RangedAttack == 2 && am5.OwnerSeat == 0, "AM10.AM5.base.stats.owner", am5 == null ? "missing" : (am5.Attack + "/" + am5.Health + "/" + am5.MaxHealth + "/" + am5.RangedAttack + " owner=" + am5.OwnerSeat));
            Ok(ps.Energy == 6 && ps.MaxEnergy == 10 && ps.Hand.Count == 0 && os.Hand.Count == 0 && ps.Deck.Count == 0 && os.Deck.Count == 0 && ps.Discard.Count == 0, "AM10.resources.zones", "energy=" + ps.Energy + " hand=" + ps.Hand.Count + " oppHand=" + os.Hand.Count + " deck=" + ps.Deck.Count + " discard=" + ps.Discard.Count);

            // ---- 同卡另一条通道：Duty 主动 ca30 仍不归试点（只断言所有权，不改旧主动路） ----
            var unit10 = OnBoard(ps, "AM10");
            Ok(unit10 != null && !RuleCore.StructuredPilotOwnsTriggerForTest(am10, 400), "AM10.active.duty.legacy.not.owned");

            // ---- 数值 trigger0 入口也只有一个结构化 owner（关键词 rally 已在上方实际出牌覆盖） ----
            int before = RuleCore.StructuredPilotExecutionsForTest;
            bool fired = unit10 != null && RuleCore.FireTriggerByNumberForTest(ctx, unit10, 0, 0, landed, unit10, null); RuleCore.PumpActionQueues(ctx);
            Ok(fired && RuleCore.StructuredPilotExecutionsForTest - before == 1 && BoardCount(ps, "AM5") == 2, "AM10.numeric.trigger0.structured.again", "fired=" + fired + " delta=" + (RuleCore.StructuredPilotExecutionsForTest - before) + " AM5=" + BoardCount(ps, "AM5"));

            // ---- SW13：实际 PlayCard，SW5 新实例恰一张进己方手牌，不是从牌库抽 ----
            RuleCore.ResetStructuredPilotForTest();
            var ctx2 = Ctx(pool); var s = ctx2.Players[0]; var os2 = ctx2.Players[1];
            var swInst = ctx2.NewInstance(sw13); s.Hand.Add(swInst);
            Ok(AiSeesPlayable(ctx2, "SW13"), "AI.sees.SW13.PlayCard");
            int landed2; int code2 = RuleCore.PlayCard(ctx2, 0, 0, 0, out landed2); RuleCore.PumpActionQueues(ctx2);
            var made = s.Hand.Count == 1 ? s.Hand[0] : null;
            Ok(code2 == RuleCodes.OK && RuleCore.StructuredPilotExecutionsForTest == 1, "SW13.PlayCard.OK.structured.once", "code=" + code2 + " exec=" + RuleCore.StructuredPilotExecutionsForTest);
            Ok(BoardCount(s, "SW13") == 1 && BoardCount(s, "SW5") == 0 && OnBoard(s, "SW13").OwnerSeat == 0, "SW13.on.own.board");
            Ok(s.Hand.Count == 1 && made != null && made.Card.Id == "SW5" && made.Id != swInst.Id && os2.Hand.Count == 0, "SW13.new.SW5.in.own.hand.once", made == null ? "missing" : ("card=" + made.Card.Id + " inst=" + made.Id + " oppHand=" + os2.Hand.Count));
            Ok(made != null && made.Card.Attack == 2 && made.Card.Health == 2 && made.Card.RangedAttack == 0 && made.Card.Cost == 1, "SW5.definition.stats");
            Ok(s.Energy == 7 && s.MaxEnergy == 10 && s.Deck.Count == 0 && s.Discard.Count == 0 && os2.Deck.Count == 0, "SW13.resources.not.from.decks", "energy=" + s.Energy + " ownDeck=" + s.Deck.Count + " discard=" + s.Discard.Count + " oppDeck=" + os2.Deck.Count);

            // ---- 其他卡仍旧路回归（会话463 改锚）：TAU67 已升入结构化白名单（正例与旧路对拍见 B463）；
            //      这里改用未接管的 SAU16（ca70 但带 boardCriteria 条件）：实际 PlayCard 成功、正常入场、结构化执行计数为 0。----
            RuleCore.ResetStructuredPilotForTest();
            var ctx3 = Ctx(pool); var p3 = ctx3.Players[0]; p3.Hand.Add(ctx3.NewInstance(sau16));
            int landed3; int code3 = RuleCore.PlayCard(ctx3, 0, 0, 0, out landed3); RuleCore.PumpActionQueues(ctx3);
            Ok(code3 == RuleCodes.OK && BoardCount(p3, "SAU16") >= 1 && RuleCore.StructuredPilotExecutionsForTest == 0, "other.SAU16.still.legacy.path", "code=" + code3 + " boardSAU16=" + BoardCount(p3, "SAU16") + " structuredExec=" + RuleCore.StructuredPilotExecutionsForTest);

            // ---- 会话463：原两例断言原样保留；第 2 批（同一白名单表扩到 15 张）在独立文件里追加，并入本聚合总数 ----
            B463_StructuredBatch2_Assert.Run();
            Pass += B463_StructuredBatch2_Assert.Pass;
            Fail += B463_StructuredBatch2_Assert.Fail;
        }
        catch (Exception e)
        {
            Ok(false, "host.exception", e.GetType().Name + ": " + e.Message);
        }
        finally
        {
            RuleCore.ResetStructuredPilotForTest();
            Debug.Log("[B462] TOTAL pass=" + Pass + " fail=" + Fail);
        }
    }
}
