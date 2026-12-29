// B473_DoOnlyVfx_Assert.cs — 会话 473 · B14「仅表现/空效果 ca3 doOnlyVfx」Editor 断言
//
// 覆盖：Core/StructuredAbility_DoOnlyVfx.cs（10 行 / 10 卡白名单 + truth 形状闸）与 EffectResolver 的 VfxOnly 分类。
//   · DATA：truth 全量扫描 normal ca3 恰 10 行 / 10 卡、与白名单集合逐项一致；activeAbility/alternativeAbility 0 行；
//           10 张卡逐张核对 truth abilities/logic 形状（trigger/ab/lg、chosenAbility==3、pa/fm/chance/checkIfCaster==0）、
//           engine triggerAbilityIndices 里确有同 (trigger,ab,lg,Ca=3) 行、owner 判据正例；负例（Ca≠3 / 错行 / 非白名单卡）不归属；
//   · KIND：TriggerRowKindOf(3)==VfxOnly、枚举数值不改旧档；其余代表 ca 的归类逐项回归（0/30/40/50/260→BodyOp、320→FollowUp、325/340/380/480→OwnLane、-1→Unknown）；
//   · PLAY：真池 Improvised Barricade（desc「Does nothing」）真实 PlayCard（tactic 正文路）→ 只付 3 费进弃牌堆，无任何其它规则状态变化；
//   · DISPATCH：4 张 sabotage token 的本卡打出 ca3 行 + GOF90 Wurrboy trigger40 的 ca3 行 → 走真实 `FireTriggerRowsByChosenAbility`
//               （合成载体直调＝派发口级，不是自然对局）：fired==0、结构化计数恰 1、能量/手牌/牌堆/弃牌/督军/场上全不变（VFX-only 静默 no-op，不出声不当缺口）。
//   其余 5 张带 sibling 行的卡（SAU46/SAU47/SAU55/SW49/Master Chronomancer）只做 DATA+owner 纯判据：
//   它们的 ca3 行在 production 不走这条 numeric-trigger 兜底；SAU55 同 trigger 还带 ca50，直调会真跑手牌增益，不能当 no-op 夹具。
//
// 本代理只跑 Roslyn 类型检查（运行时 0 / 编辑器 0），**未运行 Unity/Player**；以主对话 Unity batchmode 实跑日志为准。
// 独立运行：Unity -batchmode -projectPath d:/4/Unity/MyGame -executeMethod B473_DoOnlyVfx_Assert.Run -quit -logFile <日志>
using System;
using System.Collections.Generic;
using System.Linq;
using RuleEngine;
using UnityEngine;

public static class B473_DoOnlyVfx_Assert
{
    const string Tag = "[B473VFX]";

    public static int Pass { get; private set; }
    public static int Fail { get; private set; }
    /// <summary>白名单里没被任何断言覆盖的行数（正常应为 0）。</summary>
    public static int Gap { get; private set; }

    static readonly HashSet<string> Covered = new HashSet<string>(StringComparer.Ordinal);

    // id, short, trigger, ab, lg, abilityCount, logicCount
    static readonly string[][] Matrix =
    {
        new[] { "334a32d196d46ed4387bf3740cce069b", "ImprovisedBarricade", "0",  "0", "0", "1", "1" },
        new[] { "68909cf02f472734ea391665e0d28e15", "JammedCommunications","0",  "1", "0", "2", "1" },
        new[] { "7c666a04c1b9e8b4e9a96247e9fe115a", "CultPropaganda",      "0",  "1", "0", "2", "1" },
        new[] { "GOF90",                            "Wurrboy",             "40", "1", "0", "2", "2" },
        new[] { "SAU46",                            "SpyderNest",          "0",  "0", "2", "1", "3" },
        new[] { "SAU47",                            "CurseOfThePhaeron",   "0",  "0", "1", "1", "2" },
        new[] { "SAU55",                            "ImmortalPride",       "0",  "0", "1", "1", "3" },
        new[] { "SW49",                             "FenrisianBlizzard",   "0",  "0", "0", "2", "2" },
        new[] { "a7bb23355a30d344e9d2decf976d91e1", "PoisonedSupplies",    "0",  "1", "0", "2", "1" },
        new[] { "cbabeb234380634479feab1a1b4c733a", "MasterChronomancer",  "0",  "0", "1", "1", "2" },
    };

    // 派发口合成载体直调（ca3 自己那行是唯一会命中的行；其余同行行按旧 BodyOp 只出声/或不在此列）
    static readonly string[][] DispatchMatrix =
    {
        new[] { "334a32d196d46ed4387bf3740cce069b", "ImprovisedBarricade", "0" },
        new[] { "68909cf02f472734ea391665e0d28e15", "JammedCommunications","0" },
        new[] { "7c666a04c1b9e8b4e9a96247e9fe115a", "CultPropaganda",      "0" },
        new[] { "a7bb23355a30d344e9d2decf976d91e1", "PoisonedSupplies",    "0" },
        new[] { "GOF90",                            "Wurrboy",             "40" },
    };

    static void Ok(bool cond, string name, string detail = "")
    {
        if (cond) { Pass++; Debug.Log(Tag + " PASS " + name + (detail == "" ? "" : " | " + detail)); }
        else { Fail++; Debug.LogError(Tag + " FAIL " + name + " | " + detail); }
    }

    static void Try(Action a, string section)
    {
        try { a(); }
        catch (Exception e) { Ok(false, section + ".exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace); }
    }

    // ==================================================================
    //  夹具（与 B469 同形；只造内存对局，不写盘）
    // ==================================================================
    static CardDef Get(List<CardDef> pool, string id)
    {
        if (pool == null) return null;
        for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].Id == id) return pool[i];
        return null;
    }

    static BattleContext Ctx(List<CardDef> pool, int seed = 0)
    {
        var d0 = new List<CardDef> { new CardDef("B473_HERO0", "Hero0", "hero", "", null, "Test", 0, 2, 30, 0) };
        var d1 = new List<CardDef> { new CardDef("B473_HERO1", "Hero1", "hero", "", null, "Test", 0, 2, 30, 0) };
        var ctx = RuleCore.NewBattle(d0, d1, seed: seed, shuffle: false, cardPool: pool);
        RuleCore.PumpActionQueues(ctx);
        for (int p = 0; p < 2; p++)
        {
            ctx.Players[p].Hand.Clear(); ctx.Players[p].Deck.Clear(); ctx.Players[p].Discard.Clear();
            ctx.Players[p].Energy = 10; ctx.Players[p].MaxEnergy = 10;
        }
        return ctx;
    }

    static int WarlordHp(BattleContext ctx, int p)
    {
        return ctx != null && ctx.Players[p] != null && ctx.Players[p].Warlord != null ? ctx.Players[p].Warlord.Health : -999;
    }

    static int BoardCount(PlayerState ps)
    {
        if (ps == null || ps.Board == null) return -1;
        int n = 0;
        for (int i = 0; i < ps.Board.Length; i++) if (ps.Board[i] != null) n++;
        return n;
    }

    static string StateSnap(BattleContext ctx)
    {
        if (ctx == null) return "null";
        var sb = new System.Text.StringBuilder();
        for (int p = 0; p < 2; p++)
        {
            var ps = ctx.Players[p];
            sb.Append("p").Append(p).Append("{E=").Append(ps.Energy).Append(",H=").Append(ps.Hand.Count).Append(",D=").Append(ps.Deck.Count)
              .Append(",X=").Append(ps.Discard.Count).Append(",W=").Append(WarlordHp(ctx, p)).Append(",B=").Append(BoardCount(ps)).Append("}");
        }
        return sb.ToString();
    }

    static CardDef.TriggerAbilityIndexSpec Spec(int trig, int ab, int lg, int ca, int pa = 0, int fm = 0)
    {
        return new CardDef.TriggerAbilityIndexSpec { Ab = ab, Lg = lg, Trigger = trig, TriggerValue = 0, Ca = ca, Pa = pa, Fm = fm, Mult = 0, Ta = -1 };
    }

    // ==================================================================
    //  入口
    // ==================================================================
    public static void Run()
    {
        Pass = 0; Fail = 0; Gap = 0; Covered.Clear();
        try
        {
            var pool = CardDatabase.Load();
            Ok(pool != null && pool.Count >= 1142, "data.pool.loaded", "pool=" + (pool == null ? -1 : pool.Count));
            CardAbilitiesTruth.WarmUp();
            Ok(CardAbilitiesTruth.IsLoaded && CardAbilitiesTruth.Count >= 1351, "data.truth.loaded", "count=" + CardAbilitiesTruth.Count);
            if (pool == null || pool.Count == 0) return;

            Try(delegate { SectionData(pool); }, "DATA");
            Try(delegate { SectionKind(); }, "KIND");
            Try(delegate { SectionPlayBarricade(pool); }, "PLAY");
            Try(delegate { SectionDispatch(pool); }, "DISPATCH");
        }
        catch (Exception e)
        {
            Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
        }
        finally
        {
            int missing = 0;
            foreach (var r in Matrix)
            {
                if (Covered.Contains(r[0])) continue;
                missing++;
                Debug.LogError(Tag + " GAP " + r[0] + " | 没有走到任何断言");
            }
            Gap = missing;
            RuleCore.ResetStructuredDoOnlyVfxForTest();
            Debug.Log(Tag + " TOTAL pass=" + Pass + " fail=" + Fail + " gap=" + Gap);
        }
    }

    // ==================================================================
    //  DATA：truth 全量 = 10 行 ca3；白名单/形状/owner 正负例
    // ==================================================================
    static void SectionData(List<CardDef> pool)
    {
        Ok(RuleCore.StructuredDoOnlyVfxWhitelistCountForTest == Matrix.Length && Matrix.Length == 10,
           "data.whitelist.count", "runtime=" + RuleCore.StructuredDoOnlyVfxWhitelistCountForTest + " matrix=" + Matrix.Length);
        var ids = RuleCore.StructuredDoOnlyVfxIdsForTest();
        bool sameSet = ids != null && ids.Length == Matrix.Length;
        if (sameSet) foreach (var r in Matrix) sameSet &= ids.Contains(r[0]);
        Ok(sameSet, "data.whitelist.idsMatchMatrix", "n=" + (ids == null ? -1 : ids.Length));

        // truth 全量独立扫描（不靠白名单）：normal abilities 里的 ca3 恰 10 行/10 卡；activeAbility/alternativeAbility 0 行。
        var asset = Resources.Load<TextAsset>(CardAbilitiesTruth.ResourcePath);
        var file = asset != null ? JsonUtility.FromJson<CardAbilitiesTruth.FileDto>(asset.text) : null;
        var truthCa3 = new List<string>();
        var truthKeys = new HashSet<string>(StringComparer.Ordinal);
        int activeAltCa3 = 0, otherCa3 = 0;
        if (file != null && file.cards != null)
        {
            for (int ci = 0; ci < file.cards.Length; ci++)
            {
                var tc = file.cards[ci];
                if (tc == null) continue;
                if (tc.abilities != null)
                {
                    for (int ai = 0; ai < tc.abilities.Length; ai++)
                    {
                        var ab = tc.abilities[ai];
                        if (ab == null || ab.logic == null) continue;
                        for (int li = 0; li < ab.logic.Length; li++)
                        {
                            var lg = ab.logic[li];
                            if (lg == null) continue;
                            if (lg.chosenAbility == 3)
                            {
                                truthCa3.Add(tc.id);
                                truthKeys.Add(tc.id + "|" + ab.trigger + "|" + ai + "|" + li);
                            }
                        }
                    }
                }
                for (int k = 0; k < 2; k++)
                {
                    var act = k == 0 ? tc.activeAbility : tc.alternativeAbility;
                    if (act == null || act.logic == null) continue;
                    for (int li = 0; li < act.logic.Length; li++)
                        if (act.logic[li] != null && act.logic[li].chosenAbility == 3) activeAltCa3++;
                }
            }
        }
        Ok(file != null && file.cards != null && file.cards.Length >= 1351, "data.truth.resource.scan", "cards=" + (file == null || file.cards == null ? -1 : file.cards.Length));
        Ok(truthCa3.Count == 10 && new HashSet<string>(truthCa3, StringComparer.Ordinal).Count == 10,
           "data.truth.ca3.total", "rows=" + truthCa3.Count + " cards=" + new HashSet<string>(truthCa3, StringComparer.Ordinal).Count);
        Ok(activeAltCa3 == 0, "data.truth.ca3.activeAlt.zero", "count=" + activeAltCa3);

        foreach (var r in Matrix)
        {
            string id = r[0], nm = r[1]; int trig = int.Parse(r[2]), ab = int.Parse(r[3]), lg = int.Parse(r[4]), ac = int.Parse(r[5]), lc = int.Parse(r[6]);
            var card = Get(pool, id);
            var t = CardAbilitiesTruth.Find(id);
            bool shapeOk = false, idxOk = false;
            string got = "missing";
            if (t != null && t.abilities != null && t.abilities.Length == ac && t.abilities[ab] != null)
            {
                var a = t.abilities[ab];
                idxOk = a.trigger == trig && a.logic != null && a.logic.Length == lc && a.logic[lg] != null;
                if (idxOk)
                {
                    var g = a.logic[lg];
                    shapeOk = g.chosenAbility == 3 && g.playersAffected == 0 && g.furtherMultiplier == 0 && g.chanceOfHappening == 0 && g.checkIfCasterInPlay == 0;
                    got = "trig=" + a.trigger + " chosen=" + g.chosenAbility + " pa=" + g.playersAffected + " fm=" + g.furtherMultiplier + " chance=" + g.chanceOfHappening + " check=" + g.checkIfCasterInPlay;
                }
                else got = "trigger/logic shape mismatch";
            }
            Ok(card != null && t != null && shapeOk && idxOk, "data.truth.shape." + nm, "ab=" + ab + "/" + ac + " lg=" + lg + "/" + lc + " " + got);
            Ok(truthKeys.Contains(id + "|" + trig + "|" + ab + "|" + lg), "data.truth.ca3.row." + nm, id + "|normal|" + ab + "|" + lg);

            // 引擎运行时行必须也在（CardDef.triggerAbilityIndices）
            bool hasEngineRow = false;
            if (card != null)
            {
                var rows = card.TriggerAbilityRowsOf(trig);
                if (rows != null) foreach (var row in rows) if (row != null && row.Ca == 3 && row.Ab == ab && row.Lg == lg) hasEngineRow = true;
            }
            Ok(hasEngineRow, "data.engine.row." + nm, "trig=" + trig + " ab=" + ab + " lg=" + lg + " ca=3");

            var spec = Spec(trig, ab, lg, 3);
            bool own = card != null && RuleCore.StructuredDoOnlyVfxOwnsRowForTest(card, spec);
            Ok(own, "data.owner.positive." + nm, "ca=3 row=(" + trig + "," + ab + "," + lg + ")");
            bool ownCa10 = card != null && RuleCore.StructuredDoOnlyVfxOwnsRowForTest(card, Spec(trig, ab, lg, 10));
            bool ownBadTrig = card != null && RuleCore.StructuredDoOnlyVfxOwnsRowForTest(card, Spec(trig == 0 ? 40 : 0, ab, lg, 3));
            bool ownBadLg = card != null && RuleCore.StructuredDoOnlyVfxOwnsRowForTest(card, Spec(trig, ab, lg + 1, 3));
            bool ownBadAb = card != null && RuleCore.StructuredDoOnlyVfxOwnsRowForTest(card, Spec(trig, ab + 1, lg, 3));
            Ok(!ownCa10 && !ownBadTrig && !ownBadLg && !ownBadAb, "data.owner.negative." + nm,
               "ca10=" + ownCa10 + " badTrig=" + ownBadTrig + " badLg=" + ownBadLg + " badAb=" + ownBadAb);
            Covered.Add(id);
        }

        // 非白名单卡（即使是 ca3 / 任意行）不归 B14
        var outsider = Get(pool, "BL68");
        Ok(outsider != null && !RuleCore.StructuredDoOnlyVfxOwnsRowForTest(outsider, Spec(0, 0, 0, 3)),
           "gate.rejects.nonWhitelist.BL68", "present=" + (outsider != null));
        Ok(!RuleCore.StructuredDoOnlyVfxOwnsRowForTest(null, Spec(0, 0, 0, 3)) && !RuleCore.StructuredDoOnlyVfxOwnsRowForTest(outsider, null),
           "gate.rejects.nullInputs", "");
    }

    // ==================================================================
    //  KIND：ca3 → VfxOnly；其它归类回归
    // ==================================================================
    static void SectionKind()
    {
        Ok((int)RuleCore.TriggerRowKind.Unknown == 0 && (int)RuleCore.TriggerRowKind.FollowUp == 1 && (int)RuleCore.TriggerRowKind.OwnLane == 2
           && (int)RuleCore.TriggerRowKind.BodyOp == 3 && (int)RuleCore.TriggerRowKind.VfxOnly == 4,
           "kind.enum.numericStable", "Unknown=0 FollowUp=1 OwnLane=2 BodyOp=3 VfxOnly=4");
        Ok(RuleCore.TriggerRowKindOf(3) == RuleCore.TriggerRowKind.VfxOnly, "kind.ca3.vfxOnly", "got=" + RuleCore.TriggerRowKindOf(3));
        Ok(RuleCore.TriggerRowKindOf(-1) == RuleCore.TriggerRowKind.Unknown, "kind.ca-1.unknown", "got=" + RuleCore.TriggerRowKindOf(-1));
        foreach (int ca in new[] { 0, 1, 2, 4, 5, 10, 12, 13, 15, 20, 30, 31, 40, 50, 60, 70, 75, 80, 90, 100, 110, 120, 130, 140, 150, 160, 180, 190, 200, 230, 250, 260, 270, 300, 310, 330, 360, 410, 420, 430, 440, 462, 470 })
        {
            var k = RuleCore.TriggerRowKindOf(ca);
            if (k != RuleCore.TriggerRowKind.BodyOp) Ok(false, "kind.ca" + ca + ".bodyOp.regression", "got=" + k);
        }
        Ok(true, "kind.bodyOp.listRegression", "44 ca values checked individually; failures (if any) listed above");
        Ok(RuleCore.TriggerRowKindOf(320) == RuleCore.TriggerRowKind.FollowUp, "kind.ca320.followUp", "got=" + RuleCore.TriggerRowKindOf(320));
        foreach (int ca in new[] { 325, 340, 380, 480 })
            Ok(RuleCore.TriggerRowKindOf(ca) == RuleCore.TriggerRowKind.OwnLane, "kind.ca" + ca + ".ownLane", "got=" + RuleCore.TriggerRowKindOf(ca));
    }

    // ==================================================================
    //  PLAY：Improvised Barricade「Does nothing」真实出牌（tactic 正文路）→ 只付费用/进弃牌堆
    // ==================================================================
    static void SectionPlayBarricade(List<CardDef> pool)
    {
        var card = Get(pool, "334a32d196d46ed4387bf3740cce069b");
        if (card == null) { Ok(false, "play.barricade.cardMissing", ""); return; }
        var ctx = Ctx(pool); var ps = ctx.Players[0]; var os = ctx.Players[1];
        // 出牌前基线：NewBattle 的 Board 数组里已经摆着双方督军（实跑读数 BoardCount=1/1），⛔ 不能硬写 0 当「空场」。
        int w0 = WarlordHp(ctx, 0), w1 = WarlordHp(ctx, 1);
        int b0 = BoardCount(ps), b1 = BoardCount(os);
        int pd0 = ps.Deck.Count, oh0 = os.Hand.Count, od0 = os.Deck.Count, oe0 = os.Energy;
        ps.Hand.Add(ctx.NewInstance(card));
        int code = RuleCore.PlayCard(ctx, 0, 0, -1, null);
        RuleCore.PumpActionQueues(ctx);
        Ok(code == RuleCodes.OK && ps.Energy == 7 && ps.Hand.Count == 0 && ps.Discard.Count == 1 && ps.Discard[0].Card != null && ps.Discard[0].Card.Id == card.Id,
           "play.barricade.real.PlayCard.cost3.discard", "code=" + code + " energy=" + ps.Energy + " hand=" + ps.Hand.Count + " discard=" + ps.Discard.Count);
        // 「无规则副作用」= 除正常出牌应付的 3 费 / 手牌进弃牌堆之外，与出牌前基线逐项相同（督军 HP、双方 Board 实例数、己方牌库、对手手牌/牌库/能量）。
        int b0After = BoardCount(ps), b1After = BoardCount(os);
        Ok(WarlordHp(ctx, 0) == w0 && WarlordHp(ctx, 1) == w1 && b0After == b0 && b1After == b1
           && ps.Deck.Count == pd0 && os.Hand.Count == oh0 && os.Deck.Count == od0 && os.Energy == oe0,
           "play.barricade.noRuleEffect", "ownW=" + WarlordHp(ctx, 0) + "/base" + w0 + " oppW=" + WarlordHp(ctx, 1) + "/base" + w1
           + " boards own=" + b0 + "->" + b0After + " opp=" + b1 + "->" + b1After + " ownDeck=" + pd0 + "->" + ps.Deck.Count
           + " oppHand=" + oh0 + "->" + os.Hand.Count + " oppDeck=" + od0 + "->" + os.Deck.Count + " oppEnergy=" + oe0 + "->" + os.Energy);
    }

    // ==================================================================
    //  DISPATCH：真实 FireTriggerRowsByChosenAbility 的 VfxOnly 支（合成 UnitState 载体直调）
    // ==================================================================
    static void SectionDispatch(List<CardDef> pool)
    {
        var ctx = Ctx(pool);
        foreach (var r in DispatchMatrix)
        {
            string id = r[0], nm = r[1]; int trig = int.Parse(r[2]);
            var card = Get(pool, id);
            if (card == null) { Ok(false, "dispatch." + nm + ".cardMissing", ""); continue; }
            RuleCore.ResetStructuredDoOnlyVfxForTest();
            var u = new UnitState(card, false);
            u.SetOwnerSeat(0);
            string before = StateSnap(ctx);
            int fired = RuleCore.FireTriggerRowsByChosenAbilityForTest(ctx, u, trig, 0, 3, null, null);
            string after = StateSnap(ctx);
            int cnt = RuleCore.StructuredDoOnlyVfxExecutionsForTest;
            Ok(fired == 0 && cnt == 1, "dispatch." + nm + ".vfxOnly.ownedOnce", "fired=" + fired + " vfxExec=" + cnt + " trig=" + trig);
            Ok(before == after, "dispatch." + nm + ".noStateChange", "before=" + before + " after=" + after);
        }
        // 再连调一次：计数是每命中一次 +1（证明走的是 owner 支而不是缓存/偶然）；状态仍不变。
        RuleCore.ResetStructuredDoOnlyVfxForTest();
        var card2 = Get(pool, "334a32d196d46ed4387bf3740cce069b");
        var u2 = new UnitState(card2, false); u2.SetOwnerSeat(0);
        string b2 = StateSnap(ctx);
        int f1 = RuleCore.FireTriggerRowsByChosenAbilityForTest(ctx, u2, 0, 0, 3, null, null);
        int f2 = RuleCore.FireTriggerRowsByChosenAbilityForTest(ctx, u2, 0, 0, 3, null, null);
        Ok(f1 == 0 && f2 == 0 && RuleCore.StructuredDoOnlyVfxExecutionsForTest == 2 && StateSnap(ctx) == b2,
           "dispatch.repeat.twiceCounter2.stateSame", "f1=" + f1 + " f2=" + f2 + " vfxExec=" + RuleCore.StructuredDoOnlyVfxExecutionsForTest);
        RuleCore.ResetStructuredDoOnlyVfxForTest();
    }
}
