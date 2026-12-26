// Sor1TalentRule_Assert.cs — SOR1「Fury of the Righteous / 正义的怒火」才能规则（会话446 用户拍板口径）
//
// 口径（用户 2026-12-26 选定）：经典 = 以前的效果（3 信仰额外 2 伤、7 信仰再眩晕）；其余模式 = 官方现行 5 信仰额外 2 伤。
// 真打路径：RuleCore.NewBattle → 真实 SOR1 才能卡实例进手 → RuleCore.PlayCard(ctx,0,idx,敌方槽) → 看敌方假人掉血/是否眩晕。
// 独立入口：Unity -batchmode -executeMethod Sor1TalentRule_Assert.Run；同时并入 RuleEngineTest.Run 聚合。
using System;
using System.Collections.Generic;
using RuleEngine;
using UnityEngine;

public static class Sor1TalentRule_Assert
{
    static int _pass, _fail;
    public static int Pass { get { return _pass; } }
    public static int Fail { get { return _fail; } }

    static void Check(bool ok, string msg)
    {
        if (ok) { _pass++; Debug.Log("[SOR1] ✓ " + msg); }
        else { _fail++; Debug.LogError("[SOR1] ✗ " + msg); }
    }

    static CardDef Plain(string id, string type, string faction, int atk, int hp)
    {
        return new CardDef(id, id, type, "", "common", faction, 1, atk, hp, 0, null,
                           subtype: type == "unit" ? "Infantry" : (type == "hero" ? "Warlord" : null));
    }

    static BattleContext MakeBattle()
    {
        var heroA = Plain("SOR1T_HeroA", "hero", "Sororitas", 2, 30);
        var heroB = Plain("SOR1T_HeroB", "hero", "Goff", 2, 30);
        var deckA = new List<CardDef> { heroA };
        var deckB = new List<CardDef> { heroB };
        for (int i = 0; i < 8; i++) { deckA.Add(Plain("SOR1T_FillA" + i, "unit", "Sororitas", 1, 1)); deckB.Add(Plain("SOR1T_FillB" + i, "unit", "Goff", 1, 1)); }
        return RuleCore.NewBattle(deckA, deckB, seed: 0, shuffle: false, cardPool: new List<CardDef>());
    }

    static UnitState Place(BattleContext ctx, int p, int slot, CardDef card)
    {
        var u = new UnitState(ctx.NewInstance(card), false);
        u.DeployedTurn = ctx.Turn;
        u.PlayOrder = ctx.TakePlayOrder();
        ctx.Players[p].Board[slot] = u;
        return u;
    }

    static void ToP1FirstTurn(BattleContext ctx)
    {
        int guard = 0;
        while ((ctx.Turn != 1 || ctx.Active != 0) && guard++ < 20)
        {
            if (ctx.Turn == 0) RuleCore.BeginTurn(ctx);
            else { RuleCore.EndTurn(ctx); RuleCore.BeginTurn(ctx); }
        }
    }

    static CardDef _sor1;
    static CardDef Sor1(List<CardDef> pool)
    {
        if (_sor1 != null) return _sor1;
        foreach (var c in pool) if (c != null && c.Id == SororitasTalentLegacy.Sor1TalentId) { _sor1 = c; break; }
        return _sor1;
    }

    /// <summary>真打一次 SOR1 才能：返回 (执行码, 实际掉血, 目标是否眩晕, 信仰前后)。</summary>
    static void Cast(GameMode mode, int faith, int expectedDamage, bool expectStun, string tag)
    {
        var pool = CardDatabase.Load();
        var card = Sor1(pool);
        if (card == null) { Check(false, tag + " 前提：卡池里找得到 SOR1 才能卡"); return; }
        var ctx = MakeBattle();
        ctx.PlayMode = mode;
        ToP1FirstTurn(ctx);
        ctx.Players[0].Energy = 50;
        ctx.Players[0].Faith = faith;
        var enemy = Place(ctx, 1, 3, Plain("SOR1T_Dummy_" + tag, "unit", "Goff", 1, 20));
        ctx.Players[0].Hand.Add(ctx.NewInstance(card));
        int hi = ctx.Players[0].Hand.Count - 1;
        int hpBefore = enemy.Health;
        int code = RuleCore.PlayCard(ctx, 0, hi, 3);
        int dmg = hpBefore - enemy.Health;
        bool stunned = enemy.IsStunned;
        bool ok = code == RuleCodes.OK && dmg == expectedDamage && stunned == expectStun && ctx.Players[0].Faith == faith;
        Check(ok, $"{tag} mode={mode} faith={faith}：执行码={code}（期望 OK={RuleCodes.OK}）· 掉血={dmg}（期望 {expectedDamage}）· 眩晕={stunned}（期望 {expectStun}）· 信仰={ctx.Players[0].Faith}（应不扣={faith}）");
    }

    public static void Run()
    {
        _pass = 0; _fail = 0;
        Debug.Log("[SOR1] === SOR1 才能规则（用户口径：经典旧版 3/7，其余官方 5）开始 ===");
        var pool = CardDatabase.Load();
        var card = Sor1(pool);
        Check(card != null, "前提：真实卡池找到 8901e35c… Fury of the Righteous");
        if (card != null)
        {
            var raw = RuleCore.TacticOpsOf(card);
            Check(raw != null && raw.Count == 2 && raw[1].Cost == 4, $"前提：静态官方 Desc 解析仍是原样 [基础 deal1, deal2 cost4]（实测 {(raw == null ? -1 : raw.Count)} 条）—— 本轮只在带 ctx 的实际结算口按模式改写，未改官方解析表/官方表");

            var ctxC = MakeBattle(); ctxC.PlayMode = GameMode.Classic;
            var opsC = RuleCore.TacticOpsOf(card, ctxC);
            Check(opsC != null && opsC.Count == 3 && opsC[0].Verb == "deal" && opsC[0].Amount == 1 && opsC[0].Cost == 0, "经典有效 ops：第 0 条仍是基础 Deal 1（费用 0）");
            Check(opsC != null && opsC.Count == 3 && opsC[1].Verb == "deal" && opsC[1].Amount == 2 && opsC[1].Cost == 3 && opsC[1].CostKind == "faith", "经典有效 ops：第 1 条 = 门槛 3 信仰 · Deal 2 additional damage");
            Check(opsC != null && opsC.Count == 3 && opsC[2].Verb == "stun" && opsC[2].Cost == 7 && opsC[2].CostKind == "faith" && opsC[2].Target != null && opsC[2].Target.Side == "prev", "经典有效 ops：第 2 条 = 门槛 7 信仰 · Stun 同一目标（prev）");

            var ctxS = MakeBattle(); ctxS.PlayMode = GameMode.Skirmish;
            var opsS = RuleCore.TacticOpsOf(card, ctxS);
            Check(opsS != null && opsS.Count == 2 && opsS[1].Verb == "deal" && opsS[1].Cost == 5 && opsS[1].Amount == 2 && opsS[1].CostKind == "faith", "小冲突有效 ops：仍 2 条，信仰段门槛从引擎误解析的 4 校正为官方 5、只 Deal 2、无眩晕段");

            // 非目标卡不受影响（抽查一张别的战术卡：带 ctx 与静态解析逐项相同）
            CardDef other = null;
            foreach (var c in pool) if (c != null && c.Type == "tactic" && c.Id != SororitasTalentLegacy.Sor1TalentId && c.Desc != null && c.Desc.Contains("Deal")) { other = c; break; }
            if (other != null)
            {
                var a = RuleCore.TacticOpsOf(other); var b = RuleCore.TacticOpsOf(other, ctxC);
                Check(a != null && b != null && a.Count == b.Count, $"对照：非 SOR1 战术卡 `{other.Id}` 走带 ctx 口仍同条数（{a.Count} vs {b.Count}），不被特例波及");
            }
        }

        Debug.Log("[SOR1] --- 经典模式：旧版 3/7（真实 PlayCard，敌方 20 血假人）---");
        Cast(GameMode.Classic, 0, 1, false, "C0");
        Cast(GameMode.Classic, 1, 1, false, "C1");
        Cast(GameMode.Classic, 2, 1, false, "C2");
        Cast(GameMode.Classic, 3, 3, false, "C3");
        Cast(GameMode.Classic, 4, 3, false, "C4");
        Cast(GameMode.Classic, 6, 3, false, "C6");
        Cast(GameMode.Classic, 7, 3, true, "C7");
        Cast(GameMode.Classic, 8, 3, true, "C8");
        Cast(GameMode.Classic, 12, 3, true, "C12");

        // 边界：经典 7 信仰，目标残血。眩晕必须落在同一目标上；目标被伤害打死时不许转火去晕旁边的敌人。
        {
            var pool2 = CardDatabase.Load();
            var c2 = Sor1(pool2);
            if (c2 != null)
            {
                var ctx = MakeBattle(); ctx.PlayMode = GameMode.Classic; ToP1FirstTurn(ctx);
                ctx.Players[0].Energy = 50; ctx.Players[0].Faith = 7;
                var thin = Place(ctx, 1, 3, Plain("SOR1T_Thin", "unit", "Goff", 1, 4));
                ctx.Players[0].Hand.Add(ctx.NewInstance(c2));
                int code = RuleCore.PlayCard(ctx, 0, ctx.Players[0].Hand.Count - 1, 3);
                Check(code == RuleCodes.OK && thin.IsAlive && thin.Health == 1 && thin.IsStunned,
                      $"经典 faith=7 · 目标 4 血（3 伤后剩 1 血仍活着）：应存活并眩晕 —— 实得 code={code} alive={thin.IsAlive} hp={thin.Health} stunned={thin.IsStunned}");

                var ctx2 = MakeBattle(); ctx2.PlayMode = GameMode.Classic; ToP1FirstTurn(ctx2);
                ctx2.Players[0].Energy = 50; ctx2.Players[0].Faith = 7;
                var fragile = Place(ctx2, 1, 3, Plain("SOR1T_Fragile", "unit", "Goff", 1, 3));
                var bystander = Place(ctx2, 1, 4, Plain("SOR1T_Bystander", "unit", "Goff", 1, 20));
                ctx2.Players[0].Hand.Add(ctx2.NewInstance(c2));
                int code2 = RuleCore.PlayCard(ctx2, 0, ctx2.Players[0].Hand.Count - 1, 3);
                Check(code2 == RuleCodes.OK && !fragile.IsAlive && bystander.Health == 20 && !bystander.IsStunned,
                      $"经典 faith=7 · 目标 3 血被打死：3 伤合计致死，不把眩晕转火给旁边 20 血敌人 —— 实得 code={code2} 原目标存活={fragile.IsAlive} 旁敌hp={bystander.Health} 旁敌眩晕={bystander.IsStunned}");
            }
        }

        Debug.Log("[SOR1] --- 其余模式：官方现行 5 信仰额外 2 伤、无眩晕（逐档真打）---");
        foreach (GameMode m in Enum.GetValues(typeof(GameMode)))
        {
            if (m == GameMode.Classic) continue;
            Cast(m, 4, 1, false, "N4");      // 4 < 官方5 ⇒ 不触发（旧引擎误按4会在这里多2伤）
            Cast(m, 5, 3, false, "N5");      // 正好5 ⇒ 额外2伤，不眩晕
            Cast(m, 7, 3, false, "N7");      // 7 在官方现行只仍是额外2伤，不眩晕（旧版7眩晕不得泄漏）
        }

        string line = $"SOR1TALENT === 合计：{_pass} 通过 / {_fail} 失败 ===";
        if (_fail == 0) Debug.Log(line); else Debug.LogError(line);
    }
}
