// B475_CostBuff_Assert.cs — 会话 475 · B03「属性/费用数值增益族」buffType2 / changeCost 子波 Editor 断言
//
// 覆盖 Core/StructuredAbility_CostBuff.cs 白名单 **4 行 / 4 卡**（全部 buffType==2 · 固定 costChange · 无 until*/extrinsic 真值位/multiplier/兄弟载荷）：
//   · AM4   Faeburn Vanquisher  kw/rally   costChange −1  己方手牌选 1 支 troop（钉那一份）
//   · GSC67 Jackal Scout        kw/rally   costChange +1  敌方手牌选 1 张牌（钉那一份）
//   · TAU20 Piranha             aura(t20)  costChange −1  己方手牌全部 Drone（来源在场有效、离场撤；truth 驱动登记）
//   · UM74  Rapid Deployment    tactic     costChange −2  己方手牌选 1 支 troop（钉那一份）
//
// 真实入口：AM4/GSC67 = 真 `RuleCore.PlayCard` 部署真 pool 卡 → Rally 关键词派发 → 队列体 → StructuredAbilityPilot 关键词回退 → 本族执行体；
//           UM74 = 真 `RuleCore.PlayCard`（战术分支 → PlayTacticCore 扣费）→ 正文队列体 → `RunTacticBodyOpsWithCostBuffOwner` → 本族执行体；
//           TAU20 = 真 `RuleCore.PlayCard` 部署真 pool Piranha → `Auras.Recompose` ② → `StructuredCostBuffRegisterAuraCostMods` → `CostOf` 现算。
// 真实费用读点：`RuleCore.CostOf(ctx, owner, CardInstance)`（玩家 UI/CanPlay/PlayCard/PlayTactic 扣费的唯一现算口）；付得起的边界直接看真 `PlayCard` 的 ErrCost / 扣后 Energy。
// 每行正例：折后现价 = 印价 + costChange（夹 0）；只动被选中的那一份；别的同名/同类/敌方/非 Drone 不动；实际支付后剩余法力 = 初值 − 折后价；用后记录清理；本族计数 1、波1/旧 pilot/B02/B03-W3/B06 计数 0。
// 边界：AM4 两来源叠加（3→2→1）与夹 0（1→0→0，仍登记 2 条）；GSC67 可选敌方战术牌；强制销毁离手原语 `RuleCore.RemoveCostEffects` 摘掉本族按份记录并恢复印价；
//       TAU20 重算幂等不累积 · 两张 Piranha 各 −1 叠加（2→1→0） · 新进手 Drone 即时吃光环 · 来源依次离场恢复印价（夹 0 的一并回升） · 敌方 Drone/非 Drone 不吃；
//       UM74 手牌无 troop 时空过但战术照常付费/进弃牌堆。
// 负例：其余 49 张 buffType2 卡（53 行）本族任一 owner 查询全 false；5 张单 ability 单 logic 近邻（AM31/DA28/TL70/UM20/Greatest Deeds）逐张点名；EC15 的另一个能力仍归 B06 DrawDeck；
//       B03 波1 的 BL54/TAU46 等仍归波1；旧 pilot AM10 仍归旧 pilot。
// 回归：BL54 真 PlayCard 仍由波1 接管（ScbExec=1、本族 0）；BL42 真 PlayCard 穿过本族新分叉仍落到 B02 Wave3（W3Exec=1、本族 0）。
// 漂移（只改内存 truth 副本，`InstallFromJson`，finally 还原）：4 卡共 14 个字段漂移（值/符号/0值/buffType/extrinsic/until/valueOptions/兄弟 damage/目标格/关键字/触发）⇒ owner 全 false；
//       漂移态 4 卡各走一次真入口 ⇒ 本族计数 0、旧路照常（AM4/GSC67/UM74 旧正文；TAU20 旧 AuraSpec 文字光环；不断言旧路数值）；还原后 4 卡重新全部 owned。
// 本代理只做 Roslyn typecheck（运行时 0 error / 编辑器 0 error）+ Python 静态自检；**未运行 Unity/Editor/Player/原版**；以下 pass 数为静态推算，以主对话 batchmode 实跑日志为准。
// 独立运行：Unity -batchmode -projectPath d:/4/Unity/MyGame -executeMethod B475_CostBuff_Assert.Run -quit -logFile <日志>
using System;
using System.Collections.Generic;
using System.Linq;
using RuleEngine;
using UnityEngine;

public static class B475_CostBuff_Assert
{
    const string Tag = "[B475COST]";
    public static int Pass { get; private set; }
    public static int Fail { get; private set; }
    public static int Gap { get; private set; }
    static readonly HashSet<string> Covered = new HashSet<string>(StringComparer.Ordinal);

    sealed class Mat
    {
        public string Id, Lane, Keyword;
        public int Trig, Ca, Pa, CostChange, Ta, MaxTargets, Select;
    }

    // id, lane, keyword, trigger, ca, pa, costChange, ta, maxTargets, selectFromChooseResolution
    static readonly string[][] RawMatrix =
    {
        new[] { "AM4",   "kw",     "rally", "0",  "30", "0",  "-1", "50", "1", "1" },
        new[] { "GSC67", "kw",     "rally", "0",  "30", "0",  "1",  "50", "1", "1" },
        new[] { "TAU20", "aura",   "",      "20", "30", "10", "-1", "50", "0", "0" },
        new[] { "UM74",  "tactic", "",      "0",  "30", "0",  "-2", "50", "1", "1" },
    };
    static Mat[] _rows;
    static Mat[] Rows
    {
        get
        {
            if (_rows != null) return _rows;
            var list = new List<Mat>();
            foreach (var r in RawMatrix)
                list.Add(new Mat { Id = r[0], Lane = r[1], Keyword = r[2], Trig = int.Parse(r[3]), Ca = int.Parse(r[4]), Pa = int.Parse(r[5]), CostChange = int.Parse(r[6]), Ta = int.Parse(r[7]), MaxTargets = int.Parse(r[8]), Select = int.Parse(r[9]) });
            _rows = list.ToArray();
            return _rows;
        }
    }

    static readonly string[] AllKeywords = { "rally", "strike", "slay", "codex", "cruelty", "stimulation", "uprising", "mob", "teleport", "artifice", "regiment", "backlash", "whileinplay", "whileinplayvariable", "duty", "ambush" };
    static readonly int[] AllTriggers = { 0, 20, 40, 60, 80, 120, 145, 190, 240, 260, 300, 301, 410, 500, 560, 580, 600, 605, 680, 690, 710, 720 };

    /// <summary>其余 49 张 buffType2 卡（53 行；truth 只读筛选 → _tmp_view/s475_battle/b03cost/disposition_cost.tsv NOT_TAKEN）。</summary>
    static readonly string[] Excluded =
    {
        "ASH85", "ASH36", "ASH53", "ASH41", "ASH44", "AM15", "AM62", "AM31", "AM52", "AM54", "AM55", "AM56",
        "BL32", "BL56", "BL52", "DA28", "3e99603a7b7b2c54c8f1ad40250ee2ae", "DA56", "DA40", "7c45a641ec845994097d185af58715f6",
        "EC15", "GSC64", "GSC29", "GSC30", "GSC37", "GSC55", "GSC75", "GSC71", "SAU58", "GOF91", "GOF107", "GOF102",
        "GOF2", "GOF21", "GOF24", "SW58", "b3dce3f10cc118541910156ec8da1d9b", "SW2", "TAU32", "TAU57", "TAU48", "TL16", "TL70",
        "UM20", "UM75", "UM40", "UM62", "0544047df88d2ba4cad9c17ff080c0eb", "EC61",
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

    static CardDef Get(List<CardDef> pool, string id)
    {
        if (pool == null) return null;
        for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].Id == id) return pool[i];
        return null;
    }

    static BattleContext Ctx(List<CardDef> pool, int seed)
    {
        var d0 = new List<CardDef> { new CardDef("B475COST_HERO0", "Hero0", "hero", "", null, "Test", 0, 2, 30, 0) };
        var d1 = new List<CardDef> { new CardDef("B475COST_HERO1", "Hero1", "hero", "", null, "Test", 0, 2, 30, 0) };
        var ctx = RuleCore.NewBattle(d0, d1, seed: seed, shuffle: false, cardPool: pool);
        RuleCore.PumpActionQueues(ctx);
        for (int p = 0; p < 2; p++)
        {
            ctx.Players[p].Hand.Clear(); ctx.Players[p].Deck.Clear(); ctx.Players[p].Discard.Clear();
            ctx.Players[p].Energy = 10; ctx.Players[p].MaxEnergy = 10;
        }
        return ctx;
    }

    static void ResetCounters()
    {
        RuleCore.ResetStructuredPilotForTest();
        RuleCore.ResetStructuredDamageHealForTest();
        RuleCore.ResetStructuredDrawDeckForTest();
        RuleCore.ResetStructuredStatCostBuffForTest();
        RuleCore.ResetStructuredCostBuffForTest();
    }
    static int CostExec { get { return RuleCore.StructuredCostBuffExecutionsForTest; } }
    static int ScbExec { get { return RuleCore.StructuredStatCostBuffExecutionsForTest; } }
    static int DhExec { get { return RuleCore.StructuredDamageHealExecutionsForTest; } }
    static int W3Exec { get { return RuleCore.StructuredDamageHealWave3ExecutionsForTest; } }
    static int PilotExec { get { return RuleCore.StructuredPilotExecutionsForTest; } }
    static int DrawExec { get { return RuleCore.StructuredDrawDeckExecutionsForTest; } }
    static bool OnlyCost(int n = 1) { return CostExec == n && ScbExec == 0 && DhExec == 0 && W3Exec == 0 && PilotExec == 0 && DrawExec == 0; }
    static string Counters() { return "cost=" + CostExec + " scbW1=" + ScbExec + " pilot=" + PilotExec + " dh=" + DhExec + " w3=" + W3Exec + " draw=" + DrawExec; }

    static CardDef SynthUnit(string id, int cost, int atk = 0, int hp = 5)
    {
        return new CardDef(id, id, "unit", "", "common", "Test", cost, atk, hp, 0);
    }
    static CardDef SynthTactic(string id, int cost)
    {
        return new CardDef(id, id, "tactic", "", "common", "Test", cost, 0, 0, 0);
    }

    static int FreeSlot(BattleContext ctx, int p)
    {
        for (int s = 0; s < BoardSpec.Size; s++)
        {
            if (s == BoardSpec.WarlordSlot) continue;
            if (ctx.Players[p].Board[s] == null) return s;
        }
        return -1;
    }
    static int HandIndex(BattleContext ctx, int p, CardInstance inst)
    {
        var h = ctx.Players[p].Hand;
        for (int i = 0; i < h.Count; i++) if (ReferenceEquals(h[i], inst)) return i;
        return -1;
    }
    static bool HasInHand(BattleContext ctx, int p, CardInstance inst) { return HandIndex(ctx, p, inst) >= 0; }
    static int SlotOfInstance(BattleContext ctx, int p, CardInstance inst)
    {
        var b = ctx.Players[p].Board;
        for (int s = 0; s < BoardSpec.Size; s++) if (b[s] != null && ReferenceEquals(b[s].Instance, inst)) return s;
        return -1;
    }

    static int CountPinned(BattleContext ctx, CardInstance inst)
    {
        int n = 0;
        if (ctx == null || inst == null) return -1;
        for (int i = 0; i < ctx.CostMods.Count; i++)
        {
            var m = ctx.CostMods[i];
            if (m != null && m.Tag == RuleCore.StructuredCostBuffTag && m.HandInstanceId == inst.Id) n++;
        }
        return n;
    }
    static int CountTaggedAll(BattleContext ctx, string tag)
    {
        int n = 0;
        for (int i = 0; i < ctx.CostMods.Count; i++) { var m = ctx.CostMods[i]; if (m != null && m.Tag == tag) n++; }
        return n;
    }
    static int CountDroneAuras(BattleContext ctx, int player)
    {
        int n = 0;
        for (int i = 0; i < ctx.CostMods.Count; i++)
        {
            var m = ctx.CostMods[i];
            if (m == null) continue;
            if (m.Tag == Auras.GrantTag && m.Player == player && m.Key == "*" && m.Criteria != null && (m.Criteria.KindWord == "drone" || m.Criteria.KindWord == "drones")) n++;   // 结构化登记写单数 "drone"；旧 AuraSpecs 文字解析写复数 "drones"（同一判据 CreatePool.MatchesKind 会 Singular）；漂移回落检查两态都认
        }
        return n;
    }

    static void EnsureDeck(BattleContext ctx, int p)
    {
        if (ctx.Players[p].Deck.Count == 0) ctx.Players[p].Deck.Add(ctx.NewInstance(SynthUnit("B475COST_PAD" + p, 1, 0, 3)));
    }

    /// <summary>推进到对手（p=1）的行动回合（供 GSC67 的敌方加价实际扣费验证）。镜像 RuleEngineTest.ToP1Turn 的 BeginTurn/EndTurn 口径。</summary>
    static bool GotoEnemyTurn(BattleContext ctx)
    {
        EnsureDeck(ctx, 0); EnsureDeck(ctx, 1);
        int guard = 0;
        if (ctx.Turn == 0 && ctx.Active == 0) RuleCore.BeginTurn(ctx);
        while (ctx.Active != 1)
        {
            RuleCore.EndTurn(ctx); RuleCore.BeginTurn(ctx);
            if (++guard > 8) return false;
        }
        return ctx.Active == 1;
    }

    // ==================================================================
    //  入口
    // ==================================================================
    public static void Run()
    {
        Pass = 0; Fail = 0; Gap = 0; Covered.Clear(); _rows = null;
        string originalTruth = null;
        try
        {
            var pool = CardDatabase.Load();
            Ok(pool != null && pool.Count >= 1142, "data.pool.loaded", "pool=" + (pool == null ? -1 : pool.Count));
            CardAbilitiesTruth.WarmUp();
            Ok(CardAbilitiesTruth.IsLoaded && CardAbilitiesTruth.Count >= 1351, "data.truth.loaded", "count=" + CardAbilitiesTruth.Count);
            var raw = Resources.Load<TextAsset>("cards_truth");
            originalTruth = raw != null ? raw.text : null;
            Ok(!string.IsNullOrEmpty(originalTruth), "data.truth.rawText.loaded", "len=" + (originalTruth == null ? -1 : originalTruth.Length));
            if (pool == null || pool.Count == 0 || string.IsNullOrEmpty(originalTruth)) return;
            ResetCounters();

            Try(delegate { SectionData(pool, originalTruth); }, "DATA");
            Try(delegate { PosAm4(pool); }, "POS_AM4");
            Try(delegate { PosGsc67(pool); }, "POS_GSC67");
            Try(delegate { PosUm74(pool); }, "POS_UM74");
            Try(delegate { PosTau20(pool); }, "POS_TAU20");
            Try(delegate { PosGsc67Spell(pool); }, "POS_GSC67_SPELL");
            Try(delegate { EdgeAm4Stack(pool); }, "EDGE_AM4_STACK");
            Try(delegate { EdgeAm4ClampZero(pool); }, "EDGE_AM4_CLAMP0");
            Try(delegate { EdgeRemoveCostEffects(pool); }, "EDGE_REMOVE_COST");
            Try(delegate { EdgeUm74NoTroop(pool); }, "EDGE_UM74_NOTROOP");
            Try(delegate { SectionNegatives(pool); }, "NEG");
            Try(delegate { RegressionEarlierOwners(pool); }, "REG");
            Try(delegate { SectionDrift(pool, originalTruth); }, "DRIFT");
        }
        catch (Exception e)
        {
            Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
        }
        finally
        {
            if (!string.IsNullOrEmpty(originalTruth)) { try { CardAbilitiesTruth.InstallFromJson(originalTruth); } catch { } }
            int missing = 0;
            foreach (var r in Rows) if (!Covered.Contains(r.Id)) { missing++; Debug.LogError(Tag + " GAP " + r.Id + " | 真实入口正例未走到"); }
            Gap = missing;
            ResetCounters();
            Debug.Log(Tag + " TOTAL pass=" + Pass + " fail=" + Fail + " gap=" + Gap);
        }
    }

    // ==================================================================
    //  DATA：表长/ids/truth/owner 单通道/与旧主不相交（只查不执行）
    // ==================================================================
    static bool CostOwnsAny(CardDef c)
    {
        if (c == null) return false;
        bool owned = RuleCore.StructuredCostBuffOwnsTacticForTest(c) || RuleCore.StructuredCostBuffOwnsTacticBodyForTest(c, null) || RuleCore.StructuredCostBuffOwnsInPlayAuraForTest(c);
        foreach (var k in AllKeywords) owned |= RuleCore.StructuredCostBuffOwnsKeywordForTest(c, k);
        foreach (var n in AllTriggers) owned |= RuleCore.StructuredCostBuffOwnsTriggerForTest(c, n);
        return owned;
    }

    static void SectionData(List<CardDef> pool, string originalTruth)
    {
        Ok(RuleCore.StructuredCostBuffCountForTest == Rows.Length && Rows.Length == 4, "data.count.4", "runtime=" + RuleCore.StructuredCostBuffCountForTest + " matrix=" + Rows.Length);
        var ids = RuleCore.StructuredCostBuffIdsForTest();
        bool same = ids != null && ids.Length == Rows.Length && ids.Distinct().Count() == ids.Length;
        if (same) foreach (var r in Rows) same &= ids.Contains(r.Id);
        Ok(same, "data.idsMatchMatrix.unique", "n=" + (ids == null ? -1 : ids.Length));
        Ok(originalTruth.Contains("\"id\":\"AM4\"") && originalTruth.Contains("\"id\":\"GSC67\"") && originalTruth.Contains("\"id\":\"TAU20\"") && originalTruth.Contains("\"id\":\"UM74\""), "data.rawTruth.containsWhitelistIds");

        int kwN = Rows.Count(r => r.Lane == "kw"), tacN = Rows.Count(r => r.Lane == "tactic"), auraN = Rows.Count(r => r.Lane == "aura");
        Ok(kwN == 2 && tacN == 1 && auraN == 1, "data.familyCounts.kw2.tactic1.aura1", "kw=" + kwN + " tactic=" + tacN + " aura=" + auraN);

        foreach (var r in Rows)
        {
            var card = Get(pool, r.Id);
            var t = CardAbilitiesTruth.Find(r.Id);
            bool truthOk = false; string got = "missing";
            if (card != null && t != null && t.abilities != null && t.abilities.Length == 1 && t.abilities[0] != null && t.abilities[0].logic != null && t.abilities[0].logic.Length == 1)
            {
                var a = t.abilities[0]; var lg = a.logic[0]; var b = lg != null ? lg.buff : null; var tc = lg != null ? lg.targetCriteria : null;
                if (b != null && tc != null)
                {
                    truthOk = a.trigger == r.Trig && a.triggerValue == 0 && a.priority == 0 && a.abilityContext == 0 && a.randomAbilityChoice == 0
                              && lg.chosenAbility == r.Ca && lg.playersAffected == r.Pa && lg.furtherMultiplier == 0 && lg.chanceOfHappening == 0 && lg.checkIfCasterInPlay == 0
                              && b.buffType == 2 && b.costChange == r.CostChange && b.costValueOptions == 0 && b.randomValueChange == 0
                              && b.untilEndOfTurn == 0 && b.untilPlayerTurnStart == 0 && b.untilEnemyTurnStart == 0 && b.untilFollowingPlayerTurnStart == 0 && b.untilNextAttack == 0
                              && b.extrinsic == 0 && b.extrinsicVariable == 0 && b.doNotStack == 0 && b.permanentBuff == 0 && b.trait == 0
                              && tc.targetsAffected == r.Ta && tc.maxTargets == r.MaxTargets && tc.selectFromChooseResolution == r.Select
                              && tc.friendlyUnits == (r.Id == "GSC67" ? 0 : 1)
                              && tc.enemyUnits == (r.Id == "GSC67" ? 1 : 0)
                              && tc.includeMinions == 1 && tc.includeSpells == (r.Id == "GSC67" ? 1 : 0) && tc.includeWhispers == (r.Id == "GSC67" ? 1 : 0)
                              && tc.keywordFilter == (r.Id == "TAU20" ? 30 : 0);
                    got = "trig=" + a.trigger + " ca=" + lg.chosenAbility + " pa=" + lg.playersAffected + " fm=" + lg.furtherMultiplier + " type=" + b.buffType + " cost=" + b.costChange + " cvo=" + b.costValueOptions + " ta=" + tc.targetsAffected + " max=" + tc.maxTargets + " sel=" + tc.selectFromChooseResolution + " kw=" + tc.keywordFilter + " ext=" + b.extrinsic + "/" + b.extrinsicVariable;
                }
            }
            Ok(card != null && truthOk, "data.truth." + r.Id, got);

            bool okKw = true, okTr = true;
            if (card != null)
            {
                foreach (var k in AllKeywords) okKw &= RuleCore.StructuredCostBuffOwnsKeywordForTest(card, k) == (r.Lane == "kw" && string.Equals(k, r.Keyword, StringComparison.Ordinal));
                foreach (var n in AllTriggers) okTr &= RuleCore.StructuredCostBuffOwnsTriggerForTest(card, n) == (r.Lane == "kw" && n == r.Trig);
            }
            bool tacOwned = card != null && RuleCore.StructuredCostBuffOwnsTacticForTest(card);
            bool bodyPlain = card != null && RuleCore.StructuredCostBuffOwnsTacticBodyForTest(card, null);
            bool auraOwned = card != null && RuleCore.StructuredCostBuffOwnsInPlayAuraForTest(card);
            bool ok = card != null && okKw && okTr && tacOwned == (r.Lane == "tactic") && bodyPlain == (r.Lane == "tactic") && auraOwned == (r.Lane == "aura");
            Ok(ok, "data.owner." + r.Id + "." + r.Lane, "keywordOnly=" + okKw + " triggerOnly=" + okTr + " tactic=" + tacOwned + "/body=" + bodyPlain + " aura=" + auraOwned);

            // 与 B03 波1 同族不同行：4 张都不归波1（wave1 的反向 negative 也如此断言）；且波1 计数通道不接本族行。
            bool w1 = false;
            if (card != null)
            {
                foreach (var k in AllKeywords) w1 |= RuleCore.StructuredStatCostBuffOwnsKeywordForTest(card, k);
                foreach (var n in AllTriggers) w1 |= RuleCore.StructuredStatCostBuffOwnsTriggerForTest(card, n);
                w1 |= RuleCore.StructuredStatCostBuffOwnsTacticForTest(card) || RuleCore.StructuredStatCostBuffOwnsTacticBodyForTest(card, null) || RuleCore.StructuredStatCostBuffTacticIsAutoAllForTest(card, null);
            }
            Ok(card != null && !w1, "data.disjoint.wave1." + r.Id, "wave1Owned=" + w1);
        }
        Ok(CostExec == 0 && ScbExec == 0 && DhExec == 0 && W3Exec == 0 && PilotExec == 0 && DrawExec == 0, "data.ownershipChecks.didNotExecute", Counters());

        // TAU20：旧 AuraSpecs 解析产物保持原样（RuleEngineTest.TestAuraParse 查它）；本族只改 Recompose ② 的登记者。
        var t20 = Get(pool, "TAU20");
        int auraSpecN = 0;
        if (t20 != null && t20.AuraSpecs != null) foreach (var sp in t20.AuraSpecs) if (sp != null && sp.CostLess == 1 && string.IsNullOrEmpty(sp.Payload)) auraSpecN++;
        Ok(t20 != null && auraSpecN == 1, "data.auraSpecs.TAU20.legacyParsePreserved", "costLess1NoPayload=" + auraSpecN);

        bool exAll = true; string exBad = "";
        foreach (var id in Excluded)
        {
            var c = Get(pool, id);
            if (c == null || CostOwnsAny(c)) { exAll = false; exBad += " " + id + "(present=" + (c != null) + ")"; }
        }
        Ok(exAll && Excluded.Length == 49 && Excluded.Distinct().Count() == 49, "negative.gate.rejects.allOther49Cards.notOwnedAnyChannel", "n=" + Excluded.Length + " bad=" + exBad);
    }

    // ==================================================================
    //  正例 AM4：真 PlayCard(Rally) → 选己方手牌一支 troop → 钉那份 −1 → 付不起/付得起边界/剩余法力/用后清理
    // ==================================================================
    static void PosAm4(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "AM4");
        var ctx = Ctx(pool, seed: 401); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var tA = ctx.NewInstance(SynthUnit("B475_AM4_TA", 3));       // 被选中的 troop（印 3 → 2）
        var tB = ctx.NewInstance(SynthUnit("B475_AM4_TB", 4));       // 同类旁观 troop（不动）
        var decoy = ctx.NewInstance(SynthTactic("B475_AM4_DECOY", 2)); // 手牌里的战术（不是 troop，不进候选）
        var enemyU = ctx.NewInstance(SynthUnit("B475_AM4_FOE", 2));
        var amInst = ctx.NewInstance(card);
        ps.Hand.Add(tA); ps.Hand.Add(tB); ps.Hand.Add(decoy); ps.Hand.Add(amInst);
        os.Hand.Add(enemyU);
        ps.Energy = 10; ps.MaxEnergy = 10;
        ctx.ResetChoices();
        ctx.ChooseCardIds.Enqueue("B475_AM4_TA");
        bool pre = RuleCore.CostOf(ctx, 0, tA) == 3 && RuleCore.CostOf(ctx, 0, tB) == 4;
        int code = RuleCore.PlayCard(ctx, 0, HandIndex(ctx, 0, amInst), FreeSlot(ctx, 0));
        RuleCore.PumpActionQueues(ctx);
        bool mainOk = card != null && pre && code == RuleCodes.OK
            && ps.Energy == 10 - card.Cost
            && SlotOfInstance(ctx, 0, amInst) >= 0
            && ReferenceEquals(ctx.LastChosenCard, tA) && ctx.LastCreated.Count == 1 && ReferenceEquals(ctx.LastCreated[0], tA) && ReferenceEquals(ctx.CardChosenInSelection, tA.Card)
            && ctx.ChooseSites == 1 && ctx.ChooseAnswered == 1
            && RuleCore.CostOf(ctx, 0, tA) == 2 && RuleCore.CostOf(ctx, 0, tB) == 4 && RuleCore.CostOf(ctx, 0, decoy) == 2 && RuleCore.CostOf(ctx, 1, enemyU) == 2
            && RuleCore.CostOf(ctx, 0, tA.Card) == 3
            && CountPinned(ctx, tA) == 1 && CountPinned(ctx, tB) == 0 && CountTaggedAll(ctx, RuleCore.StructuredCostBuffTag) == 1
            && OnlyCost(1);
        var m = ctx.CostMods.FirstOrDefault(x => x != null && x.Tag == RuleCore.StructuredCostBuffTag);
        bool fields = m != null && m.Player == 0 && m.HandOf == 0 && m.Key == "*" && m.HandInstanceId == tA.Id && m.Delta == -1 && m.ExpireTurn == -1 && !m.Once;
        Ok(mainOk && fields, "AM4.rally.realPlay.chooseOwnHandTroop.minus1.pinnedOnlyChosen.payEnergy9.onlyCostOnce",
           "code=" + code + " energy=" + ps.Energy + " lastChosen=" + (ctx.LastChosenCard == null ? "null" : ctx.LastChosenCard.Card.Name) + " answer=" + ctx.ChooseAnswered + "/" + ctx.ChooseSites
           + " costs tA/tB/decoy/enemy=" + RuleCore.CostOf(ctx, 0, tA) + "/" + RuleCore.CostOf(ctx, 0, tB) + "/" + RuleCore.CostOf(ctx, 0, decoy) + "/" + RuleCore.CostOf(ctx, 1, enemyU)
           + " tpl=" + RuleCore.CostOf(ctx, 0, tA.Card) + " pinned=" + CountPinned(ctx, tA) + "/" + CountPinned(ctx, tB) + " tagged=" + CountTaggedAll(ctx, RuleCore.StructuredCostBuffTag)
           + " mod=" + (m == null ? "null" : ("P" + m.Player + " handOf=" + m.HandOf + " key=" + m.Key + " inst=" + m.HandInstanceId + " Δ=" + m.Delta + " exp=" + m.ExpireTurn + " once=" + m.Once)) + " " + Counters());

        // 付不起边界：能量 1 < 折后 2 ⇒ ErrCost，分文未扣、牌仍在手、费用仍 2。
        int idxT = HandIndex(ctx, 0, tA);
        ps.Energy = 1;
        int fail = RuleCore.PlayCard(ctx, 0, idxT, FreeSlot(ctx, 0));
        bool failOk = fail == RuleCodes.ErrCost && ps.Energy == 1 && HasInHand(ctx, 0, tA) && RuleCore.CostOf(ctx, 0, tA) == 2 && CountPinned(ctx, tA) == 1 && CostExec == 1;
        // 付得起边界：能量 2 = 折后价（印价 3 −1）⇒ OK、扣后 0、离手、本族按份记录清掉，别的牌不受影响。
        ps.Energy = 2;
        int idxT2 = HandIndex(ctx, 0, tA);
        int ok2 = idxT2 < 0 ? -999 : RuleCore.PlayCard(ctx, 0, idxT2, FreeSlot(ctx, 0));
        RuleCore.PumpActionQueues(ctx);
        bool okOk = ok2 == RuleCodes.OK && ps.Energy == 0 && !HasInHand(ctx, 0, tA) && SlotOfInstance(ctx, 0, tA) >= 0 && CountPinned(ctx, tA) == 0 && CountTaggedAll(ctx, RuleCore.StructuredCostBuffTag) == 0
            && RuleCore.CostOf(ctx, 0, tB) == 4 && CostExec == 1 && ScbExec == 0 && PilotExec == 0 && DrawExec == 0;
        Ok(failOk && okOk, "AM4.boundary.energy1.ErrCostNoCharge.energy2.OK.paysDiscounted2.remaining0.modCleared",
           "failCode=" + fail + " e1=" + (failOk ? "1" : "?") + " okCode=" + ok2 + " eAfter=" + ps.Energy + " pinnedAfter=" + CountPinned(ctx, tA) + " taggedAfter=" + CountTaggedAll(ctx, RuleCore.StructuredCostBuffTag) + " " + Counters());
        if (mainOk && fields) Covered.Add("AM4");
    }

    // ==================================================================
    //  正例 GSC67：真 PlayCard(Rally) → 选敌方手牌一张 → 钉那份 +1 → 敌方实际按 加价 付费
    // ==================================================================
    static void PosGsc67(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "GSC67");
        var ctx = Ctx(pool, seed: 421); var ps = ctx.Players[0]; var foe = ctx.Players[1];
        var foeTroop = ctx.NewInstance(SynthUnit("B475_GSC_FOET", 2));
        var foeSpell = ctx.NewInstance(SynthTactic("B475_GSC_FOES", 3));
        var ownU = ctx.NewInstance(SynthUnit("B475_GSC_OWN", 2));
        var gInst = ctx.NewInstance(card);
        foe.Hand.Add(foeTroop); foe.Hand.Add(foeSpell); ps.Hand.Add(ownU); ps.Hand.Add(gInst);
        ps.Energy = 10; ps.MaxEnergy = 10;
        ctx.ResetChoices();
        ctx.ChooseCardIds.Enqueue("B475_GSC_FOET");
        bool pre = RuleCore.CostOf(ctx, 1, foeTroop) == 2 && RuleCore.CostOf(ctx, 1, foeSpell) == 3 && RuleCore.CostOf(ctx, 0, ownU) == 2;
        int code = RuleCore.PlayCard(ctx, 0, HandIndex(ctx, 0, gInst), FreeSlot(ctx, 0));
        RuleCore.PumpActionQueues(ctx);
        var m = ctx.CostMods.FirstOrDefault(x => x != null && x.Tag == RuleCore.StructuredCostBuffTag);
        bool mainOk = card != null && pre && code == RuleCodes.OK
            && ps.Energy == 10 - card.Cost
            && SlotOfInstance(ctx, 0, gInst) >= 0
            && ReferenceEquals(ctx.LastChosenCard, foeTroop) && ctx.LastCreated.Count == 1 && ReferenceEquals(ctx.LastCreated[0], foeTroop) && ctx.ChooseSites == 1 && ctx.ChooseAnswered == 1
            && RuleCore.CostOf(ctx, 1, foeTroop) == 3 && RuleCore.CostOf(ctx, 1, foeSpell) == 3 && RuleCore.CostOf(ctx, 0, ownU) == 2 && RuleCore.CostOf(ctx, 1, foeTroop.Card) == 2
            && CountPinned(ctx, foeTroop) == 1 && CountPinned(ctx, foeSpell) == 0 && CountPinned(ctx, ownU) == 0 && CountTaggedAll(ctx, RuleCore.StructuredCostBuffTag) == 1
            && m != null && m.Player == 1 && m.HandOf == 1 && m.Key == "*" && m.HandInstanceId == foeTroop.Id && m.Delta == 1 && m.ExpireTurn == -1 && !m.Once
            && OnlyCost(1);
        Ok(mainOk, "GSC67.rally.realPlay.chooseEnemyHandCard.plus1.pinnedOnlyChosen.ownUnaffected.onlyCostOnce",
           "code=" + code + " energy=" + ps.Energy + " lastChosen=" + (ctx.LastChosenCard == null ? "null" : ctx.LastChosenCard.Card.Name) + " answer=" + ctx.ChooseAnswered + "/" + ctx.ChooseSites
           + " enemy troop/spell/own=" + RuleCore.CostOf(ctx, 1, foeTroop) + "/" + RuleCore.CostOf(ctx, 1, foeSpell) + "/" + RuleCore.CostOf(ctx, 0, ownU) + " tplEnemy=" + RuleCore.CostOf(ctx, 1, foeTroop.Card)
           + " pinned=" + CountPinned(ctx, foeTroop) + "/" + CountPinned(ctx, foeSpell) + " mod=" + (m == null ? "null" : ("P" + m.Player + " handOf=" + m.HandOf + " inst=" + m.HandInstanceId + " Δ=" + m.Delta)) + " " + Counters());

        // 敌方实际付费：+1 后印价 2 ⇒ 现价 3。能量 2 付不起；能量 3 付得起，扣后 0。
        bool adv = GotoEnemyTurn(ctx);
        foe.Energy = 2; foe.MaxEnergy = 10;
        int idxF = HandIndex(ctx, 1, foeTroop);
        int fail = idxF < 0 ? -998 : RuleCore.PlayCard(ctx, 1, idxF, FreeSlot(ctx, 1));
        bool failOk = adv && fail == RuleCodes.ErrCost && foe.Energy == 2 && HasInHand(ctx, 1, foeTroop) && RuleCore.CostOf(ctx, 1, foeTroop) == 3 && CountPinned(ctx, foeTroop) == 1;
        foe.Energy = 3; foe.MaxEnergy = 10;
        int idxF2 = HandIndex(ctx, 1, foeTroop);
        int ok2 = idxF2 < 0 ? -997 : RuleCore.PlayCard(ctx, 1, idxF2, FreeSlot(ctx, 1));
        RuleCore.PumpActionQueues(ctx);
        bool okOk = ok2 == RuleCodes.OK && foe.Energy == 0 && !HasInHand(ctx, 1, foeTroop) && SlotOfInstance(ctx, 1, foeTroop) >= 0 && CountPinned(ctx, foeTroop) == 0 && CountTaggedAll(ctx, RuleCore.StructuredCostBuffTag) == 0
            && RuleCore.CostOf(ctx, 1, foeSpell) == 3 && CostExec == 1;
        Ok(failOk && okOk, "GSC67.boundary.enemyTurn.energy2.ErrCost.energy3.OK.paysIncreased3.remaining0.modCleared",
           "advanced=" + adv + " turn=" + ctx.Turn + " active=" + ctx.Active + " failCode=" + fail + " okCode=" + ok2 + " eAfter=" + foe.Energy + " pinnedAfter=" + CountPinned(ctx, foeTroop) + " taggedAfter=" + CountTaggedAll(ctx, RuleCore.StructuredCostBuffTag) + " spellCost=" + RuleCore.CostOf(ctx, 1, foeSpell) + " " + Counters());
        if (mainOk) Covered.Add("GSC67");
    }

    // GSC67 候选含 spells/whispers：这一条选敌方手牌里的战术牌（Type=tactic），仍 +1；troop 旁观不动。
    static void PosGsc67Spell(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "GSC67");
        var ctx = Ctx(pool, seed: 422); var ps = ctx.Players[0]; var foe = ctx.Players[1];
        var foeSpell = ctx.NewInstance(SynthTactic("B475_GSC2_SPELL", 3));
        var foeTroop = ctx.NewInstance(SynthUnit("B475_GSC2_TROOP", 2));
        var ownTactic = ctx.NewInstance(SynthTactic("B475_GSC2_OWNTAC", 1));
        var gInst = ctx.NewInstance(card);
        foe.Hand.Add(foeSpell); foe.Hand.Add(foeTroop); ps.Hand.Add(ownTactic); ps.Hand.Add(gInst);
        ps.Energy = 10; ps.MaxEnergy = 10;
        ctx.ResetChoices();
        ctx.ChooseCardIds.Enqueue("B475_GSC2_SPELL");
        int code = RuleCore.PlayCard(ctx, 0, HandIndex(ctx, 0, gInst), FreeSlot(ctx, 0));
        RuleCore.PumpActionQueues(ctx);
        bool ok = card != null && code == RuleCodes.OK && ReferenceEquals(ctx.LastChosenCard, foeSpell) && ctx.ChooseAnswered == 1
            && RuleCore.CostOf(ctx, 1, foeSpell) == 4 && RuleCore.CostOf(ctx, 1, foeTroop) == 2 && RuleCore.CostOf(ctx, 0, ownTactic) == 1
            && CountPinned(ctx, foeSpell) == 1 && OnlyCost(1);
        Ok(ok, "GSC67.selection.enemySpellEligible.plus1.enemyTroopAndOwnSpellUntouched",
           "code=" + code + " lastChosen=" + (ctx.LastChosenCard == null ? "null" : ctx.LastChosenCard.Card.Name) + " spell/troop/own=" + RuleCore.CostOf(ctx, 1, foeSpell) + "/" + RuleCore.CostOf(ctx, 1, foeTroop) + "/" + RuleCore.CostOf(ctx, 0, ownTactic) + " " + Counters());
    }

    // ==================================================================
    //  正例 UM74：真 PlayCard（战术）→ 选己方手牌一支 troop → 钉那份 −2 → 付不起/付得起边界/剩余法力/用后清理
    // ==================================================================
    static void PosUm74(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "UM74");
        var ctx = Ctx(pool, seed: 431); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var t1 = ctx.NewInstance(SynthUnit("B475_UM74_T1", 4));       // 选中的 troop：印 4 → 2
        var t2 = ctx.NewInstance(SynthUnit("B475_UM74_T2", 2));       // 旁观 troop：不动
        var decoy = ctx.NewInstance(SynthTactic("B475_UM74_DECOY", 1)); // 手牌战术：不是 troop，不进候选
        var enemyU = ctx.NewInstance(SynthUnit("B475_UM74_FOE", 2));
        var uInst = ctx.NewInstance(card);
        ps.Hand.Add(t1); ps.Hand.Add(t2); ps.Hand.Add(decoy); ps.Hand.Add(uInst);
        os.Hand.Add(enemyU);
        ps.Energy = 10; ps.MaxEnergy = 10;
        ctx.ResetChoices();
        ctx.ChooseCardIds.Enqueue("B475_UM74_T1");
        bool pre = RuleCore.CostOf(ctx, 0, t1) == 4 && RuleCore.CostOf(ctx, 0, t2) == 2;
        int code = RuleCore.PlayCard(ctx, 0, HandIndex(ctx, 0, uInst), -1, null);
        RuleCore.PumpActionQueues(ctx);
        var m = ctx.CostMods.FirstOrDefault(x => x != null && x.Tag == RuleCore.StructuredCostBuffTag);
        bool mainOk = card != null && pre && code == RuleCodes.OK
            && ps.Energy == 10 - card.Cost
            && ps.Discard.Count == 1 && ps.Discard[0].Card != null && ps.Discard[0].Card.Id == "UM74"
            && ReferenceEquals(ctx.LastChosenCard, t1) && ctx.LastCreated.Count == 1 && ReferenceEquals(ctx.LastCreated[0], t1) && ReferenceEquals(ctx.CardChosenInSelection, t1.Card)
            && ctx.ChooseSites == 1 && ctx.ChooseAnswered == 1
            && RuleCore.CostOf(ctx, 0, t1) == 2 && RuleCore.CostOf(ctx, 0, t2) == 2 && RuleCore.CostOf(ctx, 0, decoy) == 1 && RuleCore.CostOf(ctx, 1, enemyU) == 2
            && RuleCore.CostOf(ctx, 0, t1.Card) == 4
            && CountPinned(ctx, t1) == 1 && CountPinned(ctx, t2) == 0 && CountTaggedAll(ctx, RuleCore.StructuredCostBuffTag) == 1
            && m != null && m.Player == 0 && m.HandOf == 0 && m.Key == "*" && m.HandInstanceId == t1.Id && m.Delta == -2 && m.ExpireTurn == -1 && !m.Once
            && OnlyCost(1);
        Ok(mainOk, "UM74.tactic.realPlay.chooseOwnHandTroop.minus2.pinnedOnlyChosen.payEnergy7.onlyCostOnce",
           "code=" + code + " energy=" + ps.Energy + " discard=" + ps.Discard.Count + " lastChosen=" + (ctx.LastChosenCard == null ? "null" : ctx.LastChosenCard.Card.Name) + " answer=" + ctx.ChooseAnswered + "/" + ctx.ChooseSites
           + " costs t1/t2/decoy/enemy=" + RuleCore.CostOf(ctx, 0, t1) + "/" + RuleCore.CostOf(ctx, 0, t2) + "/" + RuleCore.CostOf(ctx, 0, decoy) + "/" + RuleCore.CostOf(ctx, 1, enemyU)
           + " tpl=" + RuleCore.CostOf(ctx, 0, t1.Card) + " pinned=" + CountPinned(ctx, t1) + "/" + CountPinned(ctx, t2) + " mod=" + (m == null ? "null" : ("P" + m.Player + " inst=" + m.HandInstanceId + " Δ=" + m.Delta)) + " " + Counters());

        int idxT = HandIndex(ctx, 0, t1);
        ps.Energy = 1;
        int fail = idxT < 0 ? -996 : RuleCore.PlayCard(ctx, 0, idxT, FreeSlot(ctx, 0));
        bool failOk = fail == RuleCodes.ErrCost && ps.Energy == 1 && HasInHand(ctx, 0, t1) && RuleCore.CostOf(ctx, 0, t1) == 2 && CountPinned(ctx, t1) == 1 && CostExec == 1;
        ps.Energy = 2;
        int idxT2 = HandIndex(ctx, 0, t1);
        int ok2 = idxT2 < 0 ? -995 : RuleCore.PlayCard(ctx, 0, idxT2, FreeSlot(ctx, 0));
        RuleCore.PumpActionQueues(ctx);
        bool okOk = ok2 == RuleCodes.OK && ps.Energy == 0 && !HasInHand(ctx, 0, t1) && SlotOfInstance(ctx, 0, t1) >= 0 && CountPinned(ctx, t1) == 0 && CountTaggedAll(ctx, RuleCore.StructuredCostBuffTag) == 0
            && RuleCore.CostOf(ctx, 0, t2) == 2 && CostExec == 1 && ScbExec == 0 && PilotExec == 0 && DrawExec == 0;
        Ok(failOk && okOk, "UM74.boundary.energy1.ErrCostNoCharge.energy2.OK.paysDiscounted2.remaining0.modCleared",
           "failCode=" + fail + " okCode=" + ok2 + " eAfter=" + ps.Energy + " pinnedAfter=" + CountPinned(ctx, t1) + " taggedAfter=" + CountTaggedAll(ctx, RuleCore.StructuredCostBuffTag) + " " + Counters());
        if (mainOk) Covered.Add("UM74");
    }

    // ==================================================================
    //  正例 TAU20：真 PlayCard(Piranha) → Auras.Recompose ② truth 驱动登记 → 己方手牌 Drone 各 −1（夹 0）；来源离场恢复
    // ==================================================================
    static void PosTau20(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "TAU20");
        var gun = Get(pool, "TAU6");      // Gun Drone · 印 2
        var guard = Get(pool, "TAU4");    // Guardian Drone · 印 1
        var marker = Get(pool, "TAU7");   // Marker Drone · 印 2（稍后新进手）
        if (card == null || gun == null || guard == null || marker == null)
        {
            Ok(false, "TAU20.fixture.poolCardsPresent", "TAU20/TAU6/TAU4/TAU7 missing");
            return;
        }
        var ctx = Ctx(pool, seed: 441); var ps = ctx.Players[0]; var foe = ctx.Players[1];
        var p1 = ctx.NewInstance(card); var p2 = ctx.NewInstance(card);
        var gunI = ctx.NewInstance(gun); var guardI = ctx.NewInstance(guard);
        var nonDrone = ctx.NewInstance(SynthUnit("B475_TAU20_NONDRONE", 3));
        var enemyGun = ctx.NewInstance(gun);
        ps.Hand.Add(p1); ps.Hand.Add(p2); ps.Hand.Add(gunI); ps.Hand.Add(guardI); ps.Hand.Add(nonDrone);
        foe.Hand.Add(enemyGun);
        ps.Energy = 20; ps.MaxEnergy = 20;
        bool pre = RuleCore.CostOf(ctx, 0, gunI) == gun.Cost && RuleCore.CostOf(ctx, 0, guardI) == guard.Cost && RuleCore.CostOf(ctx, 0, nonDrone) == 3 && RuleCore.CostOf(ctx, 1, enemyGun) == gun.Cost && CountDroneAuras(ctx, 0) == 0;

        // 第一张 Piranha
        ResetCounters();
        int code1 = RuleCore.PlayCard(ctx, 0, HandIndex(ctx, 0, p1), FreeSlot(ctx, 0));
        RuleCore.PumpActionQueues(ctx);
        int slot1 = SlotOfInstance(ctx, 0, p1);
        bool oneOk = code1 == RuleCodes.OK && slot1 >= 0 && ps.Energy == 20 - card.Cost
            && RuleCore.CostOf(ctx, 0, gunI) == 1 && RuleCore.CostOf(ctx, 0, guardI) == 0 && RuleCore.CostOf(ctx, 0, nonDrone) == 3
            && RuleCore.CostOf(ctx, 1, enemyGun) == gun.Cost
            && CountDroneAuras(ctx, 0) == 1
            && ScbExec == 0 && DhExec == 0 && W3Exec == 0 && PilotExec == 0 && DrawExec == 0;
        Ok(oneOk, "TAU20.whileInPlay.realPlay.dronesMinus1.guardianClamped0.nonDroneAndEnemyUntouched.structuredOwner",
           "code=" + code1 + " energy=" + ps.Energy + " gun=" + RuleCore.CostOf(ctx, 0, gunI) + " guard=" + RuleCore.CostOf(ctx, 0, guardI) + " nonDrone=" + RuleCore.CostOf(ctx, 0, nonDrone)
           + " enemyGun=" + RuleCore.CostOf(ctx, 1, enemyGun) + " droneAurasP0=" + CountDroneAuras(ctx, 0) + " " + Counters());
        if (!oneOk) return;

        // 重算幂等：清计数后 Recompose 一次 ⇒ 本族计数恰 1（证明是 truth 驱动的结构化登记在起作用，不是旧 AuraSpec 循环）；再 Recompose 一次 ⇒ 记录仍只有 1 条、价不叠加。
        ResetCounters();
        Auras.Recompose(ctx);
        bool idem1 = CostExec == 1 && CountDroneAuras(ctx, 0) == 1 && RuleCore.CostOf(ctx, 0, gunI) == 1 && RuleCore.CostOf(ctx, 0, guardI) == 0;
        Auras.Recompose(ctx);
        bool idem2 = CostExec == 2 && CountDroneAuras(ctx, 0) == 1 && RuleCore.CostOf(ctx, 0, gunI) == 1 && RuleCore.CostOf(ctx, 0, guardI) == 0 && ScbExec == 0 && DrawExec == 0;
        Ok(idem1 && idem2, "TAU20.recompose.truthDrivenRegistrationOncePerSource.idempotentNoAccumulation",
           "after1=" + idem1 + " after2=" + idem2 + " auras=" + CountDroneAuras(ctx, 0) + " gun=" + RuleCore.CostOf(ctx, 0, gunI) + " guard=" + RuleCore.CostOf(ctx, 0, guardI) + " " + Counters());

        // 新进手 Drone（无抽牌事件，直接放进手牌模拟中途加入）：光环筛的是手牌集合，CostOf 现算立即 −1；非 Drone 新卡不吃。
        var fresh = ctx.NewInstance(marker);
        ps.Hand.Add(fresh);
        var freshNon = ctx.NewInstance(SynthUnit("B475_TAU20_FRESH_NON", 2));
        ps.Hand.Add(freshNon);
        Ok(RuleCore.CostOf(ctx, 0, fresh) == marker.Cost - 1 && RuleCore.CostOf(ctx, 0, freshNon) == 2,
           "TAU20.newDroneInHandWhileInPlay.discountedImmediately.freshNonDroneUntouched",
           "freshMarker cost=" + RuleCore.CostOf(ctx, 0, fresh) + "/" + (marker.Cost - 1) + " freshNon=" + RuleCore.CostOf(ctx, 0, freshNon));

        // 第二张 Piranha：两来源各 −1（gun 2−2→0 夹 0；guard 1−2→0 夹 0；fresh Marker 印2 同时吃两张 Piranha 的 −1 ⇒ 2−2→0 夹 0；nonDrone 仍 3）。
        // ⚠️ fresh 在只有第一张 Piranha 时实测 2→1；第二张 Piranha 是**第二个来源**，各挂一条 GrantTag 光环记录（首跑实得 auras=2、fresh=0、cost=2）。原版 `EntityScript__get_CurrentCost.c:30-92` = clamp0(印价 + Σ costChange)，两张不同 enchantingCard 的 extrinsic 记录各自 −1、相加后夹 0。⛔ 不是只算最后一个来源的 2→1。
        ResetCounters();
        int code2 = RuleCore.PlayCard(ctx, 0, HandIndex(ctx, 0, p2), FreeSlot(ctx, 0));
        RuleCore.PumpActionQueues(ctx);
        int slot2 = SlotOfInstance(ctx, 0, p2);
        bool twoOk = code2 == RuleCodes.OK && slot2 >= 0 && ps.Energy == 20 - 2 * card.Cost
            && RuleCore.CostOf(ctx, 0, gunI) == 0 && RuleCore.CostOf(ctx, 0, guardI) == 0 && RuleCore.CostOf(ctx, 0, fresh) == 0 && RuleCore.CostOf(ctx, 0, nonDrone) == 3
            && CountDroneAuras(ctx, 0) == 2 && ScbExec == 0 && PilotExec == 0 && DrawExec == 0;
        Ok(twoOk, "TAU20.twoSources.stackMinus2.gun2to0.clamp0.guardStays0.freshMarker2to0clamp0.nonDroneStill3",
           "code=" + code2 + " energy=" + ps.Energy + " gun=" + RuleCore.CostOf(ctx, 0, gunI) + " guard=" + RuleCore.CostOf(ctx, 0, guardI) + " fresh=" + RuleCore.CostOf(ctx, 0, fresh) + " nonDrone=" + RuleCore.CostOf(ctx, 0, nonDrone) + " auras=" + CountDroneAuras(ctx, 0) + " " + Counters());

        // 实际扣费：折到 0 的 Gun Drone 在能量 0 时仍可打出，实付 0、扣后仍 0、进棋盘、本族光环记录仍在。
        ps.Energy = 0; ps.MaxEnergy = 10;
        int idxG = HandIndex(ctx, 0, gunI);
        int codeG = idxG < 0 ? -994 : RuleCore.PlayCard(ctx, 0, idxG, FreeSlot(ctx, 0));
        RuleCore.PumpActionQueues(ctx);
        Ok(codeG == RuleCodes.OK && ps.Energy == 0 && !HasInHand(ctx, 0, gunI) && SlotOfInstance(ctx, 0, gunI) >= 0 && CountDroneAuras(ctx, 0) == 2 && CountTaggedAll(ctx, RuleCore.StructuredCostBuffTag) == 0,
           "TAU20.payment.gunDroneEffective0.withZeroEnergy.playsOK.pays0.modIsAuraNotPinned",
           "code=" + codeG + " energy=" + ps.Energy + " onBoardSlot=" + SlotOfInstance(ctx, 0, gunI) + " auras=" + CountDroneAuras(ctx, 0) + " pinnedTag=" + CountTaggedAll(ctx, RuleCore.StructuredCostBuffTag));

        // 来源离场：先移走第一张 Piranha + Recompose ⇒ 只剩 1 条光环（gun 已上场不在手，看 guard 印1→0、fresh 印2→1、nonDrone 3）。清计数后 Recompose ⇒ 本族登记 1。
        var u1 = ps.Board[slot1]; var u2 = ps.Board[slot2];
        ps.Board[slot1] = null; if (u1 != null) u1.Health = 0;
        ResetCounters();
        Auras.Recompose(ctx);
        bool leave1 = CountDroneAuras(ctx, 0) == 1 && CostExec == 1 && RuleCore.CostOf(ctx, 0, guardI) == 0 && RuleCore.CostOf(ctx, 0, fresh) == 1 && RuleCore.CostOf(ctx, 0, nonDrone) == 3;
        // 再移走第二张 ⇒ 0 条；guard 回印价 1、fresh 回印价 2、nonDrone 仍 3。清计数后 Recompose ⇒ 本族登记 0。
        ps.Board[slot2] = null; if (u2 != null) u2.Health = 0;
        ResetCounters();
        Auras.Recompose(ctx);
        bool leave2 = CountDroneAuras(ctx, 0) == 0 && CostExec == 0 && RuleCore.CostOf(ctx, 0, guardI) == guard.Cost && RuleCore.CostOf(ctx, 0, fresh) == marker.Cost && RuleCore.CostOf(ctx, 0, nonDrone) == 3
            && RuleCore.CostOf(ctx, 0, gunI) == gun.Cost;
        Ok(leave1 && leave2, "TAU20.sourceLeavesPlay.firstThenSecond.restoresPrintedCost.recomputeNoLongerRegisters",
           "after1=" + leave1 + " after2=" + leave2 + " auras=" + CountDroneAuras(ctx, 0) + " guard=" + RuleCore.CostOf(ctx, 0, guardI) + "/" + guard.Cost + " fresh=" + RuleCore.CostOf(ctx, 0, fresh) + "/" + marker.Cost + " " + Counters());
        Covered.Add("TAU20");
    }

    // ==================================================================
    //  边界
    // ==================================================================
    // AM4 两来源叠加（非只夹0）：同一张印 3 的 troop 先后吃两张 AM4 ⇒ 3 → 2 → 1；两条按份记录并存。
    static void EdgeAm4Stack(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "AM4");
        var ctx = Ctx(pool, seed: 411); var ps = ctx.Players[0];
        var t = ctx.NewInstance(SynthUnit("B475_STACK_T", 3));
        var a1 = ctx.NewInstance(card); var a2 = ctx.NewInstance(card);
        ps.Hand.Add(t); ps.Hand.Add(a1); ps.Hand.Add(a2);
        ps.Energy = 20; ps.MaxEnergy = 20;
        ctx.ResetChoices(); ctx.ChooseCardIds.Enqueue("B475_STACK_T");
        int c1 = RuleCore.PlayCard(ctx, 0, HandIndex(ctx, 0, a1), FreeSlot(ctx, 0)); RuleCore.PumpActionQueues(ctx);
        int v1 = RuleCore.CostOf(ctx, 0, t); int p1n = CountPinned(ctx, t);
        ctx.ChooseCardIds.Enqueue("B475_STACK_T");
        int c2 = RuleCore.PlayCard(ctx, 0, HandIndex(ctx, 0, a2), FreeSlot(ctx, 0)); RuleCore.PumpActionQueues(ctx);
        int v2 = RuleCore.CostOf(ctx, 0, t); int p2n = CountPinned(ctx, t);
        int neg = 0; for (int i = 0; i < ctx.CostMods.Count; i++) { var m = ctx.CostMods[i]; if (m != null && m.Tag == RuleCore.StructuredCostBuffTag && m.HandInstanceId == t.Id) neg += m.Delta; }
        Ok(c1 == RuleCodes.OK && c2 == RuleCodes.OK && v1 == 2 && v2 == 1 && p1n == 1 && p2n == 2 && neg == -2 && ps.Energy == 18 && OnlyCost(2),
           "EDGE.AM4.twoSourcesSameTarget.stackAdditive.cost3to2to1.twoModsSumMinus2",
           "codes=" + c1 + "/" + c2 + " cost after1=" + v1 + " after2=" + v2 + " pinned=" + p1n + "→" + p2n + " ΣΔ=" + neg + " energy=" + ps.Energy + " " + Counters());
    }

    // AM4 夹 0：印 1 的 troop 吃两次 −1 ⇒ 现价 0 → 0（ΣΔ=−2，clamp0）；能量 0 仍可打出、实付 0、扣后 0。
    static void EdgeAm4ClampZero(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "AM4");
        var ctx = Ctx(pool, seed: 412); var ps = ctx.Players[0];
        var t = ctx.NewInstance(SynthUnit("B475_ZERO_T", 1));
        var a1 = ctx.NewInstance(card); var a2 = ctx.NewInstance(card);
        ps.Hand.Add(t); ps.Hand.Add(a1); ps.Hand.Add(a2);
        ps.Energy = 20; ps.MaxEnergy = 20;
        ctx.ResetChoices(); ctx.ChooseCardIds.Enqueue("B475_ZERO_T");
        int c1 = RuleCore.PlayCard(ctx, 0, HandIndex(ctx, 0, a1), FreeSlot(ctx, 0)); RuleCore.PumpActionQueues(ctx);
        int v1 = RuleCore.CostOf(ctx, 0, t);
        ctx.ChooseCardIds.Enqueue("B475_ZERO_T");
        int c2 = RuleCore.PlayCard(ctx, 0, HandIndex(ctx, 0, a2), FreeSlot(ctx, 0)); RuleCore.PumpActionQueues(ctx);
        int v2 = RuleCore.CostOf(ctx, 0, t); int pn = CountPinned(ctx, t);
        ps.Energy = 0; ps.MaxEnergy = 10;
        int idx = HandIndex(ctx, 0, t);
        int cp = idx < 0 ? -993 : RuleCore.PlayCard(ctx, 0, idx, FreeSlot(ctx, 0));
        RuleCore.PumpActionQueues(ctx);
        Ok(c1 == RuleCodes.OK && c2 == RuleCodes.OK && v1 == 0 && v2 == 0 && pn == 2 && cp == RuleCodes.OK && ps.Energy == 0 && !HasInHand(ctx, 0, t) && SlotOfInstance(ctx, 0, t) >= 0 && CountPinned(ctx, t) == 0 && OnlyCost(2),
           "EDGE.AM4.cost1.minus1twice.clampedAtZero.notNegative.zeroEnergyStillPlayable.pays0",
           "codes=" + c1 + "/" + c2 + "/" + cp + " after1=" + v1 + " after2=" + v2 + " pinned=" + pn + " energyAfter=" + ps.Energy + " onBoard=" + SlotOfInstance(ctx, 0, t) + " " + Counters());
    }

    // 销毁式离手：对齐原版 Discard/Disappear → RemoveCostEffects。磁盘 API `RuleCore.RemoveCostEffects(ctx, inst)` 应摘掉本族按份记录并回印价。
    static void EdgeRemoveCostEffects(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "AM4");
        var ctx = Ctx(pool, seed: 413); var ps = ctx.Players[0];
        var t = ctx.NewInstance(SynthUnit("B475_DISCARD_T", 3));
        var a1 = ctx.NewInstance(card);
        ps.Hand.Add(t); ps.Hand.Add(a1); ps.Energy = 10; ps.MaxEnergy = 10;
        ctx.ResetChoices(); ctx.ChooseCardIds.Enqueue("B475_DISCARD_T");
        int c1 = RuleCore.PlayCard(ctx, 0, HandIndex(ctx, 0, a1), FreeSlot(ctx, 0)); RuleCore.PumpActionQueues(ctx);
        bool before = c1 == RuleCodes.OK && RuleCore.CostOf(ctx, 0, t) == 2 && CountPinned(ctx, t) == 1;
        int removed = RuleCore.RemoveCostEffects(ctx, t);
        bool after = RuleCore.CostOf(ctx, 0, t) == 3 && CountPinned(ctx, t) == 0 && CountTaggedAll(ctx, RuleCore.StructuredCostBuffTag) == 0;
        Ok(before && after && removed == 1 && OnlyCost(1), "EDGE.RemoveCostEffects.AM4.buffedHandCardDestroyLeave.clearsPinned.restoresPrinted3",
           "code=" + c1 + " removed=" + removed + " costAfter=" + RuleCore.CostOf(ctx, 0, t) + " pinnedAfter=" + CountPinned(ctx, t) + " " + Counters());
    }

    // UM74 手牌里没有 troop 可选（只有战术牌）：战术本身照常扣费/进弃牌堆，效果空过、不登记任何费用修正。
    static void EdgeUm74NoTroop(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "UM74");
        var ctx = Ctx(pool, seed: 414); var ps = ctx.Players[0];
        var onlyTactic = ctx.NewInstance(SynthTactic("B475_UM74_ONLYTAC", 1));
        var uInst = ctx.NewInstance(card);
        ps.Hand.Add(onlyTactic); ps.Hand.Add(uInst); ps.Energy = 10; ps.MaxEnergy = 10;
        ctx.ResetChoices();
        int code = RuleCore.PlayCard(ctx, 0, HandIndex(ctx, 0, uInst), -1, null);
        RuleCore.PumpActionQueues(ctx);
        Ok(code == RuleCodes.OK && ps.Energy == 10 - card.Cost && ps.Discard.Count == 1 && ps.Discard[0].Card.Id == "UM74"
           && CountTaggedAll(ctx, RuleCore.StructuredCostBuffTag) == 0 && RuleCore.CostOf(ctx, 0, onlyTactic) == 1 && ctx.LastChosenCard == null && OnlyCost(1),
           "EDGE.UM74.noTroopInHand.tacticStillPaidAndDiscarded.effectNoop.noMod.chooseSitesNotAsked",
           "code=" + code + " energy=" + ps.Energy + " discard=" + ps.Discard.Count + " tagged=" + CountTaggedAll(ctx, RuleCore.StructuredCostBuffTag) + " lastChosen=" + (ctx.LastChosenCard == null ? "null" : ctx.LastChosenCard.Card.Name) + " chooseSites=" + ctx.ChooseSites + " " + Counters());
    }

    // ==================================================================
    //  负例：未接管近邻不误抢；旧主仍归旧主
    // ==================================================================
    static void SectionNegatives(List<CardDef> pool)
    {
        string[][] near =
        {
            new[] { "AM31", "Cadian Castellan：单 ability/logic 但 trigger301 Regiment + abilityContext=40 + ta50 manaCostFilter=1/option2/maxTargets1（无 selectFromChooseResolution）" },
            new[] { "DA28", "Company Master：单 ability/logic 但 trigger260 OtherCardDrawn + actingCardCriteria + ta80 actingCard + buff.untilEndOfTurn=1" },
            new[] { "TL70", "Norn Emissary：单 ability/logic 但 trigger630 + abilityContext10 + acting/target criteria + fm=1 + sibling handBuff(buffType2) + ta20 self" },
            new[] { "UM20", "Sergeant Telion：单 ability/logic 但 trigger145 + chance=100 + sibling manaBuff(+1 mana/refill) + keywordFilter5/manaCostFilter 手牌随机 1" },
            new[] { "0544047df88d2ba4cad9c17ff080c0eb", "Greatest Deeds：单 ability/logic 但 sibling heal5 + buff.trait=980（vanguard）+ costChange−2 同记录" },
        };
        foreach (var e in near)
        {
            var c = Get(pool, e[0]);
            Ok(c != null && !CostOwnsAny(c), "negative.gate." + e[0] + ".staysLegacy", e[1]);
        }
        // EC15：另一个能力（Cruelty 720 随机抽 Daemon）归 B06 DrawDeck Wave2；它的 WhileInPlayVariable 行（cost −2 + 同 ability 兄弟 addStats +2近战 + extrinsicVariable + ta52 + costVO80）不归本族。
        var ec15 = Get(pool, "EC15");
        bool ec15Draw = ec15 != null && RuleCore.StructuredDrawDeckOwnsKeywordForTest(ec15, "cruelty");
        bool ec15Cost = ec15 != null && CostOwnsAny(ec15);
        Ok(ec15 != null && ec15Draw && !ec15Cost, "negative.EC15.otherAbilityOwnedByDrawDeckWave2.costRowNotOwnedHere.noHalfTakeover", "drawDeckOwningCruelty=" + ec15Draw + " costOwned=" + ec15Cost);
        // 旧 pilot 15 例仍归旧 pilot、不归本族。
        var am10 = Get(pool, "AM10");
        Ok(am10 != null && RuleCore.StructuredPilotOwnsKeywordForTest(am10, "rally") && !CostOwnsAny(am10), "negative.oldPilot15.AM10.stillOldPilot.notCostOwned");
        // 已接管 4 张：其它关键词/触发不得被本族抢（单通道）。
        foreach (var r in Rows)
        {
            var c = Get(pool, r.Id);
            bool only = false;
            if (c != null)
            {
                if (r.Lane == "kw")
                {
                    only = RuleCore.StructuredCostBuffOwnsKeywordForTest(c, "rally") && !RuleCore.StructuredCostBuffOwnsTacticForTest(c) && !RuleCore.StructuredCostBuffOwnsInPlayAuraForTest(c);
                    foreach (var k in AllKeywords) if (k != "rally") only &= !RuleCore.StructuredCostBuffOwnsKeywordForTest(c, k);
                    foreach (var n in AllTriggers) only &= RuleCore.StructuredCostBuffOwnsTriggerForTest(c, n) == (n == 0);
                }
                else if (r.Lane == "tactic")
                {
                    only = RuleCore.StructuredCostBuffOwnsTacticForTest(c) && !RuleCore.StructuredCostBuffOwnsInPlayAuraForTest(c);
                    foreach (var k in AllKeywords) only &= !RuleCore.StructuredCostBuffOwnsKeywordForTest(c, k);
                    foreach (var n in AllTriggers) only &= !RuleCore.StructuredCostBuffOwnsTriggerForTest(c, n);
                }
                else
                {
                    only = RuleCore.StructuredCostBuffOwnsInPlayAuraForTest(c) && !RuleCore.StructuredCostBuffOwnsTacticForTest(c);
                    foreach (var k in AllKeywords) only &= !RuleCore.StructuredCostBuffOwnsKeywordForTest(c, k);
                    foreach (var n in AllTriggers) only &= !RuleCore.StructuredCostBuffOwnsTriggerForTest(c, n);
                }
            }
            Ok(c != null && only, "negative.singleChannel." + r.Id + "." + r.Lane, "onlyThisChannel=" + only);
        }
    }

    // 旧主真实入口回归：新的战术分叉与关键词回退不得截断旧路。
    static void RegressionEarlierOwners(List<CardDef> pool)
    {
        // B03 波1 BL54：真 PlayCard → 本族 wrapper 未命中 → 波1 包装 → ScbExec=1、本族 0。
        ResetCounters();
        var bl54 = Get(pool, "BL54");
        var ctx = Ctx(pool, seed: 505); var ps = ctx.Players[0];
        var ally = ctx.NewInstance(SynthUnit("B475_REG_ALLY", 1, 0, 20));
        var blInst = ctx.NewInstance(bl54);
        ps.Hand.Add(ally); ps.Hand.Add(blInst); ps.Energy = 10; ps.MaxEnergy = 10;
        var allyU = new UnitState(ally, false) { Exhausted = false };
        allyU.DeployedTurn = ctx.Turn; allyU.PlayOrder = ctx.TakePlayOrder(); allyU.SetOwnerSeat(0);
        ctx.Players[0].Board[2] = allyU;
        int code = RuleCore.PlayCard(ctx, 0, HandIndex(ctx, 0, blInst), -1, allyU); RuleCore.PumpActionQueues(ctx);
        Ok(bl54 != null && code == RuleCodes.OK && CostExec == 0 && ScbExec == 1 && PilotExec == 0 && DrawExec == 0 && ps.Discard.Count == 1,
           "REG.tacticWrapper.fallsThroughToWave1.BL54.scbOnce.costZero", "code=" + code + " " + Counters());

        // B02 Wave3 BL42：真 PlayCard → 本族未命中 → 波1未命中 → 旧链落到 W3Exec=1、本族 0。
        ResetCounters();
        var bl42 = Get(pool, "BL42");
        var ctx2 = Ctx(pool, seed: 506); var ps2 = ctx2.Players[0];
        var b42 = ctx2.NewInstance(bl42);
        ps2.Hand.Add(b42); ps2.Energy = 10; ps2.MaxEnergy = 10;
        int code2 = RuleCore.PlayCard(ctx2, 0, 0, -1, null); RuleCore.PumpActionQueues(ctx2);
        Ok(bl42 != null && code2 == RuleCodes.OK && CostExec == 0 && ScbExec == 0 && W3Exec == 1 && PilotExec == 0 && DrawExec == 0,
           "REG.tacticWrapper.fallsThroughWave1ToB02Wave3.BL42.w3Once.costZero.scbZero", "code=" + code2 + " " + Counters());
    }

    // ==================================================================
    //  形状漂移：只改 cards_truth 内存副本；owner 必须 false；漂移态真入口计数 0；finally 还原
    // ==================================================================
    static string ReplaceInCard(string json, string id, string find, string replace)
    {
        if (string.IsNullOrEmpty(json) || string.IsNullOrEmpty(id) || string.IsNullOrEmpty(find)) return null;
        string key = "\"id\":\"" + id + "\"";
        int start = json.IndexOf(key, StringComparison.Ordinal);
        if (start < 0) return null;
        int end = json.IndexOf("{\"id\":\"", start + key.Length, StringComparison.Ordinal);
        if (end < 0) end = json.Length;
        int k = json.IndexOf(find, start, end - start, StringComparison.Ordinal);
        if (k < 0 || k + find.Length > end) return null;
        return json.Substring(0, k) + replace + json.Substring(k + find.Length);
    }

    static bool DriftRejected(List<CardDef> pool, string original, string id, string find, string replace, string label, out string detail)
    {
        detail = "";
        string mutated = ReplaceInCard(original, id, find, replace);
        if (string.IsNullOrEmpty(mutated) || mutated == original) { detail = "fixture mutation not found: " + find; return false; }
        try
        {
            bool installed = CardAbilitiesTruth.InstallFromJson(mutated);
            var card = Get(pool, id);
            bool owned = CostOwnsAny(card);
            detail = "installed=" + installed + " ownedAny=" + owned + " label=" + label;
            return installed && card != null && !owned;
        }
        finally { CardAbilitiesTruth.InstallFromJson(original); }
    }

    static void SectionDrift(List<CardDef> pool, string original)
    {
        string detail;
        const string AM4Buff = "\"buff\":{\"buffType\":2,\"costChange\":-1}";
        const string G67Buff = "\"buff\":{\"buffType\":2,\"costChange\":1}";
        const string UM74Buff = "\"buff\":{\"buffType\":2,\"costChange\":-2}";
        Ok(DriftRejected(pool, original, "AM4", AM4Buff, "\"buff\":{\"buffType\":2,\"costChange\":-2}", "AM4 costChange -1→-2", out detail), "DRIFT.AM4.costMinus1toMinus2.notOwned", detail);
        Ok(DriftRejected(pool, original, "AM4", AM4Buff, "\"buff\":{\"buffType\":2,\"costChange\":0}", "AM4 costChange -1→0", out detail), "DRIFT.AM4.costMinus1toZero.notOwned", detail);
        Ok(DriftRejected(pool, original, "AM4", AM4Buff, "\"buff\":{\"buffType\":2,\"costChange\":-1,\"extrinsic\":1}", "AM4 add extrinsic=1", out detail), "DRIFT.AM4.extrinsic.notOwned", detail);
        Ok(DriftRejected(pool, original, "AM4", AM4Buff, "\"buff\":{\"buffType\":2,\"costChange\":-1,\"untilEndOfTurn\":1}", "AM4 add untilEndOfTurn=1", out detail), "DRIFT.AM4.untilEndOfTurn.notOwned", detail);
        Ok(DriftRejected(pool, original, "AM4", AM4Buff, "\"buff\":{\"buffType\":2,\"costChange\":-1,\"doNotStack\":1}", "AM4 add doNotStack=1", out detail), "DRIFT.AM4.doNotStack.notOwned", detail);
        Ok(DriftRejected(pool, original, "AM4", "\"buff\":{\"buffType\":2,\"costChange\":-1}}", "\"buff\":{\"buffType\":2,\"costChange\":-1},\"damage\":{\"minDamage\":1,\"maxDamage\":1,\"damageType\":0,\"valueOptions\":0}}", "AM4 add sibling damage", out detail), "DRIFT.AM4.siblingDamage.notOwned", detail);
        Ok(DriftRejected(pool, original, "AM4", "\"buffType\":2", "\"buffType\":1", "AM4 buffType 2→1", out detail), "DRIFT.AM4.buffType2to1.notOwned", detail);
        Ok(DriftRejected(pool, original, "AM4", "\"maxTargets\":1,\"selectFromChooseResolution\":1", "\"maxTargets\":2,\"selectFromChooseResolution\":1", "AM4 maxTargets 1→2", out detail), "DRIFT.AM4.maxTargets1to2.notOwned", detail);
        Ok(DriftRejected(pool, original, "AM4", "\"chosenAbility\":30", "\"chosenAbility\":31", "AM4 ca 30→31", out detail), "DRIFT.AM4.ca30to31.notOwned", detail);
        Ok(DriftRejected(pool, original, "GSC67", G67Buff, "\"buff\":{\"buffType\":2,\"costChange\":-1}", "GSC67 costChange +1→−1 (sign)", out detail), "DRIFT.GSC67.costSignFlip.notOwned", detail);
        Ok(DriftRejected(pool, original, "GSC67", "\"includeSpells\":1,\"includeWhispers\":1,\"maxTargets\":1", "\"includeSpells\":1,\"maxTargets\":1", "GSC67 drop includeWhispers from ability target criteria", out detail), "DRIFT.GSC67.includeWhispersDropped.notOwned", detail);
        Ok(DriftRejected(pool, original, "GSC67", G67Buff, "\"buff\":{\"buffType\":2,\"costChange\":1,\"untilPlayerTurnStart\":1}", "GSC67 add untilPlayerTurnStart=1", out detail), "DRIFT.GSC67.untilPlayerTurnStart.notOwned", detail);
        Ok(DriftRejected(pool, original, "TAU20", "\"keywordFilter\":30", "\"keywordFilter\":35", "TAU20 keywordFilter 30→35", out detail), "DRIFT.TAU20.keywordFilter.notOwned", detail);
        Ok(DriftRejected(pool, original, "TAU20", AM4Buff, "\"buff\":{\"buffType\":2,\"costChange\":-1,\"extrinsic\":1}", "TAU20 add truth extrinsic=1", out detail), "DRIFT.TAU20.extrinsic.notOwned", detail);
        Ok(DriftRejected(pool, original, "TAU20", AM4Buff, "\"buff\":{\"buffType\":2,\"costChange\":-1,\"costValueOptions\":80}", "TAU20 add costValueOptions=80", out detail), "DRIFT.TAU20.costValueOptions.notOwned", detail);
        Ok(DriftRejected(pool, original, "TAU20", "\"abilities\":[{\"trigger\":20,", "\"abilities\":[{\"trigger\":21,", "TAU20 trigger 20→21", out detail), "DRIFT.TAU20.trigger20to21.notOwned", detail);
        Ok(DriftRejected(pool, original, "UM74", UM74Buff, "\"buff\":{\"buffType\":2,\"costChange\":-3}", "UM74 costChange −2→−3", out detail), "DRIFT.UM74.costMinus2toMinus3.notOwned", detail);
        Ok(DriftRejected(pool, original, "UM74", UM74Buff, "\"buff\":{\"buffType\":2,\"costChange\":-2,\"untilEndOfTurn\":1}", "UM74 add untilEndOfTurn=1", out detail), "DRIFT.UM74.untilEndOfTurn.notOwned", detail);
        Ok(DriftRejected(pool, original, "UM74", ",\"selectFromChooseResolution\":1", "", "UM74 drop selectFromChooseResolution", out detail), "DRIFT.UM74.selectFlagDropped.notOwned", detail);

        bool restored = true;
        foreach (var r in Rows) { var c = Get(pool, r.Id); restored &= c != null && CostOwnsAny(c); }
        Ok(restored, "DRIFT.restored.allRowsOwnedAgain", "restored=" + restored);

        // 漂移态真实入口（逐卡）：
        // AM4 −1→−2：本族不接管（CostExec=0）；旧正文路照常完成出牌/扣费/上板。
        string mut = ReplaceInCard(original, "AM4", AM4Buff, "\"buff\":{\"buffType\":2,\"costChange\":-2}");
        if (string.IsNullOrEmpty(mut) || mut == original) { Ok(false, "DRIFT.AM4.fallback.fixtureMutation", "not found"); }
        else
        {
            try
            {
                bool installed = CardAbilitiesTruth.InstallFromJson(mut);
                var card = Get(pool, "AM4");
                ResetCounters();
                var ctx = Ctx(pool, seed: 601); var ps = ctx.Players[0];
                var t = ctx.NewInstance(SynthUnit("B475_DRIFT_AM4_T", 3));
                var a = ctx.NewInstance(card);
                ps.Hand.Add(t); ps.Hand.Add(a); ps.Energy = 10; ps.MaxEnergy = 10;
                int code = RuleCore.PlayCard(ctx, 0, HandIndex(ctx, 0, a), FreeSlot(ctx, 0)); RuleCore.PumpActionQueues(ctx);
                Ok(installed && card != null && code == RuleCodes.OK && CostExec == 0 && ScbExec == 0 && PilotExec == 0 && DrawExec == 0 && ps.Energy == 10 - card.Cost && SlotOfInstance(ctx, 0, a) >= 0 && CountTaggedAll(ctx, RuleCore.StructuredCostBuffTag) == 0,
                   "DRIFT.AM4.fallback.realPlay.oldPath.costZero", "code=" + code + " energy=" + ps.Energy + " onBoard=" + SlotOfInstance(ctx, 0, a) + " targetCostByOldPath=" + RuleCore.CostOf(ctx, 0, t) + " (old path value not judged here) " + Counters());
            }
            finally { CardAbilitiesTruth.InstallFromJson(original); }
        }

        // GSC67 +1→−1：本族不接管；旧正文 inccost 路照常完成 Rally 出牌/扣费（旧值不判）。
        mut = ReplaceInCard(original, "GSC67", G67Buff, "\"buff\":{\"buffType\":2,\"costChange\":-1}");
        if (string.IsNullOrEmpty(mut) || mut == original) { Ok(false, "DRIFT.GSC67.fallback.fixtureMutation", "not found"); }
        else
        {
            try
            {
                bool installed = CardAbilitiesTruth.InstallFromJson(mut);
                var card = Get(pool, "GSC67");
                ResetCounters();
                var ctx = Ctx(pool, seed: 602); var ps = ctx.Players[0];
                var e1 = ctx.NewInstance(SynthUnit("B475_DRIFT_GSC_FOE", 2));
                var g = ctx.NewInstance(card);
                ps.Hand.Add(g); ctx.Players[1].Hand.Add(e1); ps.Energy = 10; ps.MaxEnergy = 10;
                int code = RuleCore.PlayCard(ctx, 0, HandIndex(ctx, 0, g), FreeSlot(ctx, 0)); RuleCore.PumpActionQueues(ctx);
                Ok(installed && card != null && code == RuleCodes.OK && CostExec == 0 && ScbExec == 0 && PilotExec == 0 && ps.Energy == 10 - card.Cost && SlotOfInstance(ctx, 0, g) >= 0 && CountTaggedAll(ctx, RuleCore.StructuredCostBuffTag) == 0,
                   "DRIFT.GSC67.fallback.realPlay.oldPath.costZero", "code=" + code + " energy=" + ps.Energy + " enemyCostByOldPath=" + RuleCore.CostOf(ctx, 1, e1) + " (old path value not judged here) " + Counters());
            }
            finally { CardAbilitiesTruth.InstallFromJson(original); }
        }

        // TAU20 keywordFilter 30→35：本族不接管；旧 AuraSpecs 文字光环（仍解析自卡面 Your Drones cost 1 less）照旧登记 1 条、Gun Drone −1。
        mut = ReplaceInCard(original, "TAU20", "\"keywordFilter\":30", "\"keywordFilter\":35");
        if (string.IsNullOrEmpty(mut) || mut == original) { Ok(false, "DRIFT.TAU20.fallback.fixtureMutation", "not found"); }
        else
        {
            try
            {
                bool installed = CardAbilitiesTruth.InstallFromJson(mut);
                var card = Get(pool, "TAU20"); var gun = Get(pool, "TAU6");
                ResetCounters();
                var ctx = Ctx(pool, seed: 603); var ps = ctx.Players[0];
                var gunI = ctx.NewInstance(gun);
                var pInst = ctx.NewInstance(card);
                ps.Hand.Add(gunI); ps.Hand.Add(pInst); ps.Energy = 12; ps.MaxEnergy = 12;
                int code = RuleCore.PlayCard(ctx, 0, HandIndex(ctx, 0, pInst), FreeSlot(ctx, 0)); RuleCore.PumpActionQueues(ctx);
                Ok(installed && card != null && gun != null && code == RuleCodes.OK && CostExec == 0 && ScbExec == 0 && PilotExec == 0 && ps.Energy == 12 - card.Cost
                   && CountDroneAuras(ctx, 0) == 1 && RuleCore.CostOf(ctx, 0, gunI) == gun.Cost - 1 && CountTaggedAll(ctx, RuleCore.StructuredCostBuffTag) == 0,
                   "DRIFT.TAU20.fallback.realPlay.legacyAuraSpecStillApplies.costExecZero", "code=" + code + " energy=" + ps.Energy + " legacyAuraMods=" + CountDroneAuras(ctx, 0) + " gun=" + RuleCore.CostOf(ctx, 0, gunI) + "/" + (gun == null ? -1 : gun.Cost - 1) + " " + Counters());
            }
            finally { CardAbilitiesTruth.InstallFromJson(original); }
        }

        // UM74 −2→−3：本族不接管；旧正文 lowercost 路照常完成战术扣费/弃牌（旧值不判）。
        mut = ReplaceInCard(original, "UM74", UM74Buff, "\"buff\":{\"buffType\":2,\"costChange\":-3}");
        if (string.IsNullOrEmpty(mut) || mut == original) { Ok(false, "DRIFT.UM74.fallback.fixtureMutation", "not found"); }
        else
        {
            try
            {
                bool installed = CardAbilitiesTruth.InstallFromJson(mut);
                var card = Get(pool, "UM74");
                ResetCounters();
                var ctx = Ctx(pool, seed: 604); var ps = ctx.Players[0];
                var t1 = ctx.NewInstance(SynthUnit("B475_DRIFT_UM74_T1", 4));
                var t2 = ctx.NewInstance(SynthUnit("B475_DRIFT_UM74_T2", 2));
                var u = ctx.NewInstance(card);
                ps.Hand.Add(t1); ps.Hand.Add(t2); ps.Hand.Add(u); ps.Energy = 10; ps.MaxEnergy = 10;
                int code = RuleCore.PlayCard(ctx, 0, HandIndex(ctx, 0, u), -1, null); RuleCore.PumpActionQueues(ctx);
                Ok(installed && card != null && code == RuleCodes.OK && CostExec == 0 && ScbExec == 0 && PilotExec == 0 && DrawExec == 0 && ps.Energy == 10 - card.Cost && ps.Discard.Count == 1 && ps.Discard[0].Card.Id == "UM74" && CountTaggedAll(ctx, RuleCore.StructuredCostBuffTag) == 0,
                   "DRIFT.UM74.fallback.realPlay.oldPath.costZero", "code=" + code + " energy=" + ps.Energy + " discard=" + ps.Discard.Count + " oldPathCosts=" + RuleCore.CostOf(ctx, 0, t1) + "/" + RuleCore.CostOf(ctx, 0, t2) + " (old path value not judged here) " + Counters());
            }
            finally { CardAbilitiesTruth.InstallFromJson(original); }
        }
    }
}
