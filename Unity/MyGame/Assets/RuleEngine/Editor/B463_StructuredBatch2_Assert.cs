// B463_StructuredBatch2_Assert.cs — 会话463 · 真值白名单第 2 批（15 张卡 × 各自 truth 通道）纯引擎自检
// 真卡：CardDatabase.Load → 真 PlayCard（TAU67）或真 DeployFree 摆好载体 → RuleCore.FireTriggerAtForTest（= 真 FireTriggerAt 的关键词入口）/ FireTriggerByNumberForTest。
// 不启动场景、服务端或 Player；断言事实来自 cards_truth.json 的整行 + cards_engine.json 的卡面定义（见 rule_structured_b2.md）。
// 预期总数：[B463] TOTAL pass=57 fail=0；B462.Run 末尾会调用本文件并累加 ⇒ 一次跑 B462 的聚合预期为 [B462] TOTAL pass=82 fail=0。
// （计数：池/真值 2 + 矩阵 15 + 形状闸拒绝 10 + TAU67 7 + Artifice 5×2 + Backlash 2+2+2 + Slay 2+1 + Regiment/Strike 2+1 + 数值 560 1 = 57。）
using System;
using System.Collections.Generic;
using System.Linq;
using RuleEngine;
using UnityEngine;

public static class B463_StructuredBatch2_Assert
{
    public static int Pass { get; private set; }
    public static int Fail { get; private set; }

    static void Ok(bool cond, string name, string detail = "")
    {
        if (cond) { Pass++; Debug.Log("[B463] PASS " + name + (detail == "" ? "" : " | " + detail)); }
        else { Fail++; Debug.LogError("[B463] FAIL " + name + " | " + detail); }
    }

    static CardDef Get(List<CardDef> pool, string id) { return pool.FirstOrDefault(c => c != null && c.Id == id); }
    static int BoardCount(PlayerState ps, string id) { return ps.Board.Count(u => u != null && u.Card != null && u.Card.Id == id); }
    static UnitState OnBoard(PlayerState ps, string id) { return ps.Board.FirstOrDefault(u => u != null && u.Card != null && u.Card.Id == id); }
    static int SlotOf(PlayerState ps, UnitState u) { for (int i = 0; i < ps.Board.Length; i++) if (ReferenceEquals(ps.Board[i], u)) return i; return -1; }

    static BattleContext Ctx(List<CardDef> pool)
    {
        var d0 = new List<CardDef> { new CardDef("B463_HERO0", "Hero0", "hero", "", null, "Test", 0, 2, 30, 0) };
        var d1 = new List<CardDef> { new CardDef("B463_HERO1", "Hero1", "hero", "", null, "Test", 0, 2, 30, 0) };
        var ctx = RuleCore.NewBattle(d0, d1, seed: 0, shuffle: false, cardPool: pool);
        RuleCore.PumpActionQueues(ctx);
        for (int p = 0; p < 2; p++)
        {
            ctx.Players[p].Hand.Clear(); ctx.Players[p].Deck.Clear(); ctx.Players[p].Discard.Clear();
            ctx.Players[p].Energy = 10; ctx.Players[p].MaxEnergy = 10;
        }
        return ctx;
    }

    static bool AiSeesPlayable(BattleContext ctx, string id)
    {
        return SimpleAI.EnumerateActions(ctx, 0).Any(a => a.Kind == AiActionKind.PlayCard && a.HandInst != null && a.HandInst.Card != null && a.HandInst.Card.Id == id);
    }

    /// <summary>把载体直接摆到 owner 棋盘（效果召唤式入场，不付费用、不冒充从手牌打出）；返回棋盘上的那个 UnitState。</summary>
    static UnitState Put(BattleContext ctx, CardDef card, int owner, out int slot)
    {
        slot = -1;
        if (ctx == null || card == null) return null;
        bool ok = RuleCore.DeployFree(ctx, owner, ctx.NewInstance(card), out slot);
        RuleCore.PumpActionQueues(ctx);
        if (!ok || slot < 0 || slot >= ctx.Players[owner].Board.Length) return null;
        return ctx.Players[owner].Board[slot];
    }

    static bool AllStats(PlayerState ps, string id, int atk, int hp, int ranged)
    {
        bool any = false;
        foreach (var u in ps.Board)
        {
            if (u == null || u.Card == null || u.Card.Id != id) continue;
            any = true;
            if (u.Attack != atk || u.Health != hp || u.MaxHealth != hp || u.RangedAttack != ranged || u.OwnerSeat != 0) return false;
        }
        return any;
    }

    // id, keyword, triggerNumber, chosenAbility, target（ca0 = "-"）, truth 导出的 priority（省略读 0）, abilityContext
    static readonly string[][] Matrix =
    {
        new[] { "AM10",  "rally",     "0",   "70",  "AM5",  "0", "0"  },
        new[] { "SW13",  "rally",     "0",   "100", "SW5",  "0", "0"  },
        new[] { "TAU67", "rally",     "0",   "70",  "TAU67","0", "0"  },
        new[] { "SAU1",  "artifice",  "560", "70",  "SAU1", "0", "0"  },
        new[] { "SAU13", "artifice",  "560", "70",  "SAU1", "3", "0"  },
        new[] { "SAU69", "artifice",  "560", "70",  "SAU3", "0", "0"  },
        new[] { "TL14",  "artifice",  "560", "70",  "TL37", "0", "0"  },
        new[] { "GSC31", "artifice",  "560", "70",  "GSC5", "0", "0"  },
        new[] { "GOF83", "backlash",  "80",  "70",  "GOF3", "0", "0"  },
        new[] { "BL62",  "backlash",  "80",  "100", "BL37", "0", "0"  },
        new[] { "SAU72", "backlash",  "80",  "100", "SAU49", "0", "0"  },
        new[] { "EC34",  "slay",      "120", "100", "EC36", "0", "0"  },
        new[] { "DA8",   "slay",      "120", "0",   "-",    "0", "0"  },
        new[] { "AM26",  "regiment",  "301", "100", "AM5",  "0", "40" },
        new[] { "UM69",  "strike",    "580", "0",   "-",    "0", "0"  },
    };
    static readonly string[] AllKeywords = { "rally", "artifice", "backlash", "slay", "regiment", "strike" };
    static readonly int[] AllTriggers = { 0, 80, 120, 301, 560, 580 };

    static void KeywordSummonCase(List<CardDef> pool, string id, string keyword, string target, int atk, int hp, int ranged)
    {
        var card = Get(pool, id);
        RuleCore.ResetStructuredPilotForTest();
        var ctx = Ctx(pool); var ps = ctx.Players[0]; var os = ctx.Players[1];
        int slot; var carrier = Put(ctx, card, 0, out slot);
        RuleCore.ResetStructuredPilotForTest();
        bool fired = carrier != null && RuleCore.FireTriggerAtForTest(ctx, carrier, keyword, 0, slot);
        RuleCore.PumpActionQueues(ctx);
        int exec = RuleCore.StructuredPilotExecutionsForTest;
        int wantOwn = target == id ? 2 : 1;
        Ok(fired && exec == 1 && BoardCount(ps, target) == wantOwn && BoardCount(os, target) == 0, "exec." + id + "." + keyword + ".summon." + target,
           "fired=" + fired + " exec=" + exec + " own" + target + "=" + BoardCount(ps, target) + " want=" + wantOwn + " opp" + target + "=" + BoardCount(os, target));
        bool alive = carrier != null && ps.Board.Any(u => ReferenceEquals(u, carrier));
        Ok(alive && AllStats(ps, target, atk, hp, ranged) && ps.Hand.Count == 0 && os.Hand.Count == 0 && ps.Deck.Count == 0 && ps.Discard.Count == 0 && ps.Energy == 10 && os.Energy == 10,
           "state." + id + ".summon." + target,
           "carrierAlive=" + alive + " own" + target + "=" + BoardCount(ps, target) + " stats=" + atk + "/" + hp + "/" + ranged + " hand=" + ps.Hand.Count + "/" + os.Hand.Count + " energy=" + ps.Energy + "/" + os.Energy + " discard=" + ps.Discard.Count);
    }

    static void KeywordHandCase(List<CardDef> pool, string id, string keyword, string target, int targetCost)
    {
        var card = Get(pool, id);
        RuleCore.ResetStructuredPilotForTest();
        var ctx = Ctx(pool); var ps = ctx.Players[0]; var os = ctx.Players[1];
        int slot; var carrier = Put(ctx, card, 0, out slot);
        RuleCore.ResetStructuredPilotForTest();
        bool fired = carrier != null && RuleCore.FireTriggerAtForTest(ctx, carrier, keyword, 0, slot);
        RuleCore.PumpActionQueues(ctx);
        int exec = RuleCore.StructuredPilotExecutionsForTest;
        bool alive = carrier != null && ps.Board.Any(u => ReferenceEquals(u, carrier));
        Ok(fired && exec == 1 && alive && BoardCount(ps, id) == 1, "exec." + id + "." + keyword + ".toHand." + target, "fired=" + fired + " exec=" + exec + " carrierAlive=" + alive);
        var made = ps.Hand.Count == 1 ? ps.Hand[0] : null;
        bool madeOk = made != null && made.Card != null && made.Card.Id == target && made.Card.Cost == targetCost;
        Ok(madeOk && BoardCount(ps, target) == 0 && BoardCount(os, target) == 0 && os.Hand.Count == 0 && ps.Deck.Count == 0 && os.Deck.Count == 0 && ps.Discard.Count == 0 && ps.Energy == 10 && os.Energy == 10,
           "state." + id + ".toHand." + target,
           made == null ? "hand=missing count=" + ps.Hand.Count : ("hand=" + ps.Hand.Count + " card=" + made.Card.Id + " cost=" + made.Card.Cost + " type=" + made.Card.Type + " oppHand=" + os.Hand.Count + " discard=" + ps.Discard.Count));
    }

    static void KeywordDrawCase(List<CardDef> pool, string id, string keyword, CardDef filler)
    {
        var card = Get(pool, id);
        RuleCore.ResetStructuredPilotForTest();
        var ctx = Ctx(pool); var ps = ctx.Players[0]; var os = ctx.Players[1];
        int slot; var carrier = Put(ctx, card, 0, out slot);
        for (int i = 0; i < 3; i++) ps.Deck.Add(ctx.NewInstance(filler));
        RuleCore.ResetStructuredPilotForTest();
        bool fired = carrier != null && RuleCore.FireTriggerAtForTest(ctx, carrier, keyword, 0, slot);
        RuleCore.PumpActionQueues(ctx);
        int exec = RuleCore.StructuredPilotExecutionsForTest;
        bool alive = carrier != null && ps.Board.Any(u => ReferenceEquals(u, carrier));
        Ok(fired && exec == 1 && alive && BoardCount(ps, id) == 1 && ps.Hand.Count == 1 && ps.Hand[0].Card.Id == "SW5" && ps.Deck.Count == 2 && os.Hand.Count == 0 && os.Deck.Count == 0 && ps.Discard.Count == 0 && os.Discard.Count == 0,
           "exec." + id + "." + keyword + ".draw1.self",
           "fired=" + fired + " exec=" + exec + " ownHand=" + ps.Hand.Count + " ownDeck=" + ps.Deck.Count + " oppHand=" + os.Hand.Count + " oppDeck=" + os.Deck.Count + " discard=" + ps.Discard.Count);
    }

    public static void Run()
    {
        Pass = 0; Fail = 0;
        try
        {
            var pool = CardDatabase.Load();
            Ok(pool != null && pool.Count == 1142, "b463.pool.count", "pool=" + (pool == null ? -1 : pool.Count));
            if (pool == null || pool.Count == 0) return;
            CardAbilitiesTruth.WarmUp();
            Ok(CardAbilitiesTruth.IsLoaded && CardAbilitiesTruth.Count == 1351, "b463.truth.loaded", "count=" + CardAbilitiesTruth.Count);

            // ---- ① 白名单矩阵：每张卡的 truth 触发号/关键词唯一对应；旧两例与新 13 例同表 ----
            foreach (var r in Matrix)
            {
                string id = r[0], kw = r[1]; int trig = int.Parse(r[2]), ca = int.Parse(r[3]), prio = int.Parse(r[5]), actx = int.Parse(r[6]);
                var card = Get(pool, id);
                var t = CardAbilitiesTruth.Find(id);
                bool truthOk = false; string got = "missing";
                if (card != null && t != null && t.abilities != null && t.abilities.Length == 1)
                {
                    var a = t.abilities[0]; var l = a.logic != null && a.logic.Length == 1 ? a.logic[0] : null;
                    truthOk = a.trigger == trig && a.priority == prio && a.abilityContext == actx && a.triggerValue == 0 && a.randomAbilityChoice == 0
                              && l != null && l.chosenAbility == ca && l.playersAffected == 10 && l.furtherMultiplier == 0;
                    if (rid_IsSummon(r[4])) truthOk &= l.summon != null && l.summon.unitsToSummon != null && l.summon.unitsToSummon.Length == 1 && l.summon.unitsToSummon[0] == r[4];
                    got = "trig=" + a.trigger + " prio=" + a.priority + " ctx=" + a.abilityContext + " ca=" + (l == null ? -99 : l.chosenAbility) + " pa=" + (l == null ? -99 : l.playersAffected);
                }
                bool okKw = true, okTr = true;
                foreach (var k in AllKeywords) okKw &= card != null && RuleCore.StructuredPilotOwnsKeywordForTest(card, k) == string.Equals(k, kw, StringComparison.Ordinal);
                foreach (var n in AllTriggers) okTr &= card != null && RuleCore.StructuredPilotOwnsTriggerForTest(card, n) == (n == trig);
                Ok(card != null && truthOk && okKw && okTr, "matrix." + id + ".truth.owner." + kw + "." + trig, got + " keywordOnly=" + okKw + " triggerOnly=" + okTr);
            }

            // ---- ② 形状闸外的卡仍旧路：条件/多候选/随机/未实现 ca 一张都不接管 ----
            foreach (var id in new[] { "SAU16", "TAU66", "GSC10", "GOF19", "GOF94", "TL8", "UM17", "AM60", "GSC29", "AM72" })
            {
                var c = Get(pool, id);
                bool owned = false;
                foreach (var k in AllKeywords) owned |= RuleCore.StructuredPilotOwnsKeywordForTest(c, k);
                foreach (var n in AllTriggers) owned |= RuleCore.StructuredPilotOwnsTriggerForTest(c, n);
                Ok(!owned, "gate.rejects." + id, "owned=" + owned + " (条件/多候选/非白名单卡不得被接管)");
            }

            // ---- ③ TAU67：实际 PlayCard（真出牌/扣费/入场/Rally）+ 数值 trigger0 入口 ----
            {
                var tau67 = Get(pool, "TAU67");
                RuleCore.ResetStructuredPilotForTest();
                var ctx = Ctx(pool); var ps = ctx.Players[0]; var os = ctx.Players[1];
                ps.Hand.Add(ctx.NewInstance(tau67));
                Ok(AiSeesPlayable(ctx, "TAU67"), "AI.sees.TAU67.PlayCard");
                int landed; int code = RuleCore.PlayCard(ctx, 0, 0, 0, out landed); RuleCore.PumpActionQueues(ctx);
                Ok(code == RuleCodes.OK && landed >= 0 && landed < BoardSpec.Size, "TAU67.PlayCard.OK", "code=" + code + " landed=" + landed);
                Ok(RuleCore.StructuredPilotExecutionsForTest == 1, "TAU67.structured.owner.exec.once", "exec=" + RuleCore.StructuredPilotExecutionsForTest);
                Ok(BoardCount(ps, "TAU67") == 2 && BoardCount(os, "TAU67") == 0 && BoardCount(ps, "AM5") == 0 && BoardCount(ps, "SW5") == 0, "TAU67.copies.side.count", "ownTAU67=" + BoardCount(ps, "TAU67") + " oppTAU67=" + BoardCount(os, "TAU67"));
                Ok(AllStats(ps, "TAU67", 3, 3, 0), "TAU67.both.copies.base.stats.owner", "want 3/3/0 owner0");
                Ok(ps.Energy == 7 && ps.MaxEnergy == 10 && ps.Hand.Count == 0 && os.Hand.Count == 0 && ps.Deck.Count == 0 && os.Deck.Count == 0 && ps.Discard.Count == 0 && os.Discard.Count == 0, "TAU67.resources.zones", "energy=" + ps.Energy + " hand=" + ps.Hand.Count + " oppHand=" + os.Hand.Count + " deck=" + ps.Deck.Count + " discard=" + ps.Discard.Count);
                var unit = OnBoard(ps, "TAU67"); int uslot = SlotOf(ps, unit); int before = RuleCore.StructuredPilotExecutionsForTest;
                bool fired = unit != null && uslot >= 0 && RuleCore.FireTriggerByNumberForTest(ctx, unit, 0, 0, uslot, unit, null); RuleCore.PumpActionQueues(ctx);
                Ok(fired && RuleCore.StructuredPilotExecutionsForTest - before == 1 && BoardCount(ps, "TAU67") == 3, "TAU67.numeric.trigger0.structured.again", "fired=" + fired + " delta=" + (RuleCore.StructuredPilotExecutionsForTest - before) + " ownTAU67=" + BoardCount(ps, "TAU67"));
            }

            // ---- ④ Artifice(560)：ca70 五张 —— 固定单体/整表单元素/不同落位，同一既有召唤执行器 ----
            KeywordSummonCase(pool, "SAU1",  "artifice", "SAU1", 1, 1, 0);
            KeywordSummonCase(pool, "SAU13", "artifice", "SAU1", 1, 1, 0);
            KeywordSummonCase(pool, "SAU69", "artifice", "SAU3", 4, 2, 0);
            KeywordSummonCase(pool, "TL14",  "artifice", "TL37", 2, 2, 0);
            KeywordSummonCase(pool, "GSC31", "artifice", "GSC5", 5, 1, 0);

            // ---- ⑤ Backlash(80)：ca70 召唤 / ca100 进手牌（载体只由既有生命周期闸决定何时触发；本夹具直接发关键词验执行体）----
            KeywordSummonCase(pool, "GOF83", "backlash", "GOF3", 2, 2, 0);
            KeywordHandCase(pool, "BL62",  "backlash", "BL37", 1);
            KeywordHandCase(pool, "SAU72", "backlash", "SAU49", 3);

            // ---- ⑥ Slay(120)：ca100 进手牌 / ca0 drawCard 自方抽 1（对手手牌/牌库不动）----
            KeywordHandCase(pool, "EC34", "slay", "EC36", 1);
            var filler = Get(pool, "SW5");
            KeywordDrawCase(pool, "DA8", "slay", filler);

            // ---- ⑦ Regiment(301) ca100 进手牌（abilityContext=40 仍由既有闸处理）/ Strike(580) ca0 自方抽 1 ----
            KeywordHandCase(pool, "AM26", "regiment", "AM5", 2);
            KeywordDrawCase(pool, "UM69", "strike", filler);

            // ---- ⑧ 数值入口已泛化到 truth 触发号（不只 0）：SAU1 走 triggerNumber=560 也恰执行一次、产物同型 ----
            {
                var sau1 = Get(pool, "SAU1");
                RuleCore.ResetStructuredPilotForTest();
                var ctx = Ctx(pool); var ps = ctx.Players[0]; var os = ctx.Players[1];
                int slot; var carrier = Put(ctx, sau1, 0, out slot);
                RuleCore.ResetStructuredPilotForTest();
                bool fired = carrier != null && RuleCore.FireTriggerByNumberForTest(ctx, carrier, 560, 0, slot, carrier, null); RuleCore.PumpActionQueues(ctx);
                Ok(fired && RuleCore.StructuredPilotExecutionsForTest == 1 && BoardCount(ps, "SAU1") == 2 && BoardCount(os, "SAU1") == 0 && AllStats(ps, "SAU1", 1, 1, 0),
                   "exec.SAU1.numeric.560.once", "fired=" + fired + " exec=" + RuleCore.StructuredPilotExecutionsForTest + " ownSAU1=" + BoardCount(ps, "SAU1") + " oppSAU1=" + BoardCount(os, "SAU1"));
            }
        }
        catch (Exception e)
        {
            Ok(false, "host.exception", e.GetType().Name + ": " + e.Message);
        }
        finally
        {
            RuleCore.ResetStructuredPilotForTest();
            Debug.Log("[B463] TOTAL pass=" + Pass + " fail=" + Fail);
        }
    }

    static bool rid_IsSummon(string target) { return !string.IsNullOrEmpty(target) && target != "-"; }
}
