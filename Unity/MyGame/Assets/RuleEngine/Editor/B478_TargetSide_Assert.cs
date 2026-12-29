// B478_TargetSide_Assert.cs — 会话 478 · 遗留小修 B：W3 固定直伤（AM1/AM5/AM38/SW4）表现层目标侧不再单侧近似
//
// 背景（交接477 §三 3.2 / 报告476 §三）：truth 根部 targetCriteria：
//   AM1/AM5/AM38 = ta10 friendlyUnits=1 enemyUnits=1 includeHero=1 includeMinions=1 includeRemnants=1（任意一方单位，含双方督军/残骸）
//   SW4          = ta10 enemyUnits=1 includeHero=1 includeMinions=1 includeRemnants=1（只敌方）
// 引擎 truth resolver `RuleCore.StructuredActiveDamageResolvePick` 已按真值（UseAlternativeCore 产品真入口；UseActiveAbilityCore truth 原生口用同一 resolver）。
// 旧表现层 `RuleCore.AlternativeTargetSide/CanPickAlternativeTarget` 读的是旧正文 `EffectText.PickTarget`（单侧 spec.Side="enemy"）⇒ AM1/AM5/AM38 己方友军点不了/不亮。
// B478 修：owned 卡这两个口直接复用引擎同一选靶口（AlternativeTargetSide 返回哨兵 AlternativeTargetSideBoth=-2 对应任意侧；SW4 仍 1-p 单侧；CanPick 调 ResolvePick）；
//   BattleDriver（CommandTargetSideFor/高亮/准星/点击/录像 TargetP）与 SimpleAI（动作枚举 TargetP）按同序消费；非 owned 卡旧正文路逐字不动。
//
// 本代理只跑 Roslyn 类型检查 + Python 静态自检；**未运行 Unity / Editor / Player / 原版**。TOTAL pass 为静态推算，以主对话 Unity batchmode 实跑为准。
// 独立运行：Unity -batchmode -projectPath d:/4/Unity/MyGame -executeMethod B478_TargetSide_Assert.Run -quit -logFile <日志>
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using CardPresentation;
using RuleEngine;
using UnityEngine;

public static class B478_TargetSide_Assert
{
    const string Tag = "[B478TS]";
    public static int Pass { get; private set; }
    public static int Fail { get; private set; }

    sealed class Cfg
    {
        public string Id, Keyword;
        public int Amount;
        public bool Hero;
        public bool AnySide { get { return Keyword == "duty"; } }   // 本批 duty 3 行 = truth 任意单位；ferocity SW4 = 仅敌方
    }
    static readonly Cfg[] Taken =
    {
        new Cfg { Id = "AM1",  Keyword = "duty",     Amount = 3, Hero = true },
        new Cfg { Id = "AM5",  Keyword = "duty",     Amount = 1, Hero = false },
        new Cfg { Id = "AM38", Keyword = "duty",     Amount = 8, Hero = false },
        new Cfg { Id = "SW4",  Keyword = "ferocity", Amount = 2, Hero = false },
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
    static CardDef FindByName(List<CardDef> pool, string name)
    {
        if (pool == null) return null;
        for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].Name == name) return pool[i];
        return null;
    }
    static string J(string[] xs) { return xs == null ? "null" : string.Join(",", xs); }
    static CardDef SynthHero(string id) { return new CardDef(id, id, "hero", "", null, "Test", 0, 2, 30, 0); }

    // 与 B476_ActiveDamage_Assert.FreshReady / PlaceReady / SetupLane 同一夹具形状（那套已在 Unity 实跑 193/0/0）。
    static BattleContext FreshReady(List<CardDef> pool, int seed, CardDef hero0 = null, CardDef hero1 = null)
    {
        var d0 = new List<CardDef> { hero0 ?? SynthHero("B478_HERO0") };
        var d1 = new List<CardDef> { hero1 ?? SynthHero("B478_HERO1") };
        var ctx = RuleCore.NewBattle(d0, d1, seed: seed, shuffle: false, cardPool: pool);
        RuleCore.PumpActionQueues(ctx);
        int guard = 0;
        while ((ctx.Turn != 1 || ctx.Active != 0) && guard++ < 8)
        {
            if (ctx.Turn == 0) RuleCore.BeginTurn(ctx);
            else { RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx); RuleCore.BeginTurn(ctx); }
            RuleCore.PumpActionQueues(ctx);
        }
        for (int p = 0; p < 2; p++)
        {
            ctx.Players[p].Hand.Clear(); ctx.Players[p].Deck.Clear(); ctx.Players[p].Discard.Clear();
            ctx.Players[p].Energy = 10; ctx.Players[p].MaxEnergy = 10;
        }
        ctx.Removed.Clear(); ctx.Signals.Clear(); ctx.Events.Clear();
        ctx.Active = 0;
        ctx.RandomNumbersIndex = 0;
        var blank = new CardDef("B478_BLANK_DECK", "BlankDeckCard", "unit", "", "common", "Test", 1, 0, 1, 0);
        for (int p = 0; p < 2; p++) for (int i = 0; i < 24; i++) ctx.Players[p].Deck.Add(ctx.NewInstance(blank));
        return ctx;
    }
    static UnitState PlaceReady(BattleContext ctx, int p, int slot, CardDef card)
    {
        if (ctx == null || card == null || !BoardSpec.IsValid(slot) || ctx.Players[p].Board[slot] != null) return null;
        var u = new UnitState(ctx.NewInstance(card), false) { Exhausted = false };
        u.DeployedTurn = ctx.Turn; u.PlayOrder = ctx.TakePlayOrder(); u.SetOwnerSeat(p);
        ctx.Players[p].Board[slot] = u;
        return u;
    }
    static int SlotOf(BattleContext ctx, int p, UnitState u)
    {
        if (ctx == null || u == null) return -1;
        var b = ctx.Players[p].Board;
        for (int i = 0; i < b.Length; i++) if (ReferenceEquals(b[i], u)) return i;
        return -1;
    }
    static int SetupLane(BattleContext ctx, List<CardDef> pool, Cfg c, out UnitState carrier, out UnitState prey)
    {
        var ps = ctx.Players[0];
        int cs;
        if (c.Hero) { carrier = ps.Warlord; cs = SlotOf(ctx, 0, carrier); }
        else { cs = 1; carrier = PlaceReady(ctx, 0, cs, Get(pool, c.Id)); }
        prey = PlaceReady(ctx, 1, 1, Get(pool, "TL30"));      // 敌方活靶 14/0
        PlaceReady(ctx, 1, 2, Get(pool, "BL1"));              // 敌方槽2占位（各子例自行替换/清空）
        PlaceReady(ctx, 0, 2, Get(pool, "AM4"));              // 己方槽2占位（各子例自行替换/清空）
        return cs;
    }
    static int FriendlyOnlyLane(BattleContext ctx, List<CardDef> pool, Cfg c, out UnitState carrier, out UnitState friend2, out UnitState prey)
    {
        int cs = SetupLane(ctx, pool, c, out carrier, out prey);
        ctx.Players[0].Board[2] = null; ctx.Players[1].Board[2] = null;
        friend2 = PlaceReady(ctx, 0, 2, Get(pool, "TL30"));   // 己方友军 TL30 14/0；敌方同槽 2 为空
        return cs;
    }
    static int StealthLane(BattleContext ctx, List<CardDef> pool, Cfg c, out UnitState carrier, out UnitState friend2, out UnitState prey, out UnitState stealth)
    {
        int cs = SetupLane(ctx, pool, c, out carrier, out prey);
        ctx.Players[0].Board[2] = null; ctx.Players[1].Board[2] = null;
        friend2 = PlaceReady(ctx, 0, 2, Get(pool, "TL30"));
        stealth = PlaceReady(ctx, 1, 2, Get(pool, "ASH6"));   // 异侧潜行：CanUseAbilityTarget 拒；同槽己方友军合法 ⇒ Any 落到友军
        return cs;
    }
    static int CollisionLane(BattleContext ctx, List<CardDef> pool, Cfg c, out UnitState carrier, out UnitState ownT, out UnitState foeT, out UnitState prey)
    {
        int cs = SetupLane(ctx, pool, c, out carrier, out prey);
        ctx.Players[0].Board[2] = null; ctx.Players[1].Board[2] = null;
        ownT = PlaceReady(ctx, 0, 2, Get(pool, "TL30"));
        foeT = PlaceReady(ctx, 1, 2, Get(pool, "TL30"));
        return cs;
    }
    static int Exec { get { return RuleCore.StructuredActiveDamageExecutionsForTest; } }
    static int Cast(BattleContext ctx, Cfg c, int cs, int targetSlot)
    {
        RuleCore.ResetStructuredActiveDamageForTest();
        int rc = RuleCore.UseAlternative(ctx, 0, cs, c.Keyword, targetSlot);
        RuleCore.PumpActionQueues(ctx);
        return rc;
    }

    // ==================================================================
    //  入口
    // ==================================================================
    public static void Run()
    {
        Pass = 0; Fail = 0;
        try
        {
            var pool = CardDatabase.Load();
            Ok(pool != null && pool.Count >= 1142, "data.pool.loaded", "pool=" + (pool == null ? -1 : pool.Count));
            CardAbilitiesTruth.WarmUp();
            Ok(CardAbilitiesTruth.IsLoaded && CardAbilitiesTruth.Count >= 1351, "data.truth.loaded", "count=" + CardAbilitiesTruth.Count);
            string ids = RuleCore.StructuredActiveDamageIdsForTest() != null ? J(RuleCore.StructuredActiveDamageIdsForTest()) : "null";
            Ok(RuleCore.StructuredActiveDamageWhitelistCountForTest == 4 && ids == "AM1,AM5,AM38,SW4", "data.whitelist.4cards", "count=" + RuleCore.StructuredActiveDamageWhitelistCountForTest + " ids=" + ids);
            Ok(RuleCore.AlternativeTargetSideBoth == -2 && RuleCore.AlternativeTargetSideBoth != -1, "data.sentinel.AlternativeTargetSideBoth==-2.distinctFromNoTarget-1", "value=" + RuleCore.AlternativeTargetSideBoth);
            if (pool == null || pool.Count == 0) return;

            for (int i = 0; i < Taken.Length; i++) { int k = i; Try(delegate { RowTests(pool, Taken[k], k); }, "ROW_" + Taken[k].Id); }
            Try(delegate { LegacyNonOwnedUntouched(pool); }, "LEGACY");
            Try(delegate { DriverRuntime(pool); }, "DRIVER");
            Try(delegate { SimpleAiRuntime(pool); }, "SIMPLEAI");
            Try(delegate { SourceChecks(); }, "SOURCE");
        }
        catch (Exception e)
        {
            Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
        }
        finally
        {
            RuleCore.ResetStructuredActiveDamageForTest();
            Debug.Log(Tag + " TOTAL pass=" + Pass + " fail=" + Fail);
        }
    }

    // ==================================================================
    //  逐卡：规则层（RuleCore.AlternativeTargetSide / CanPickAlternativeTarget 5参+6参 / AlternativeResolvedTargetSide）与真引擎结算一致性
    // ==================================================================
    static void RowTests(List<CardDef> pool, Cfg c, int idx)
    {
        string id = c.Id; var card = Get(pool, id);

        // T1 目标侧：duty 3 行 both 哨兵；SW4 仍只敌方 1-p。
        {
            var ctx = FreshReady(pool, 47800 + idx * 100 + 1, c.Hero ? card : null, null);
            UnitState carrier, prey; int cs = SetupLane(ctx, pool, c, out carrier, out prey);
            int side = RuleCore.AlternativeTargetSide(ctx, 0, cs, c.Keyword);
            int want = c.AnySide ? RuleCore.AlternativeTargetSideBoth : 1;
            Ok(card != null && carrier != null && prey != null && side == want, "TS." + id + ".targetSide." + (c.AnySide ? "anyUnit.bothSides.sentinelBoth" : "enemyOnly.singleEnemy.notWidened"),
               "side=" + side + " want=" + want + " keyword=" + c.Keyword + " cs=" + cs);
        }

        // T2 敌方目标（两槽都有合法敌人时的基本盘）：演示层可点、引擎解到敌座 1；带侧判据只认敌方那一张。
        {
            var ctx = FreshReady(pool, 47800 + idx * 100 + 2, c.Hero ? card : null, null);
            UnitState carrier, prey; int cs = SetupLane(ctx, pool, c, out carrier, out prey);
            bool baseOk = RuleCore.CanPickAlternativeTarget(ctx, 0, cs, c.Keyword, 1);
            int resolved = RuleCore.AlternativeResolvedTargetSide(ctx, 0, cs, c.Keyword, 1);
            bool foeSide = RuleCore.CanPickAlternativeTarget(ctx, 0, cs, c.Keyword, 1, 1);
            bool ownSide = RuleCore.CanPickAlternativeTarget(ctx, 0, cs, c.Keyword, 1, 0);
            Ok(carrier != null && prey != null && baseOk && resolved == 1 && foeSide && !ownSide, "TS." + id + ".enemyTarget.slot1.pickable.resolvedEnemySeat.sideAwareEnemyOnly",
               "base=" + baseOk + " resolved=" + resolved + " side[1]=" + foeSide + " side[0]=" + ownSide);
        }

        // T3 仅己方槽 2 有合法友军 TL30（敌方槽 2 为空）：duty 3 行两侧允许（仅己方那张可点、引擎打己方）；SW4 纯敌方限定不放宽、引擎拒。
        {
            var ctx = FreshReady(pool, 47800 + idx * 100 + 3, c.Hero ? card : null, null);
            UnitState carrier, friend2, prey; int cs = FriendlyOnlyLane(ctx, pool, c, out carrier, out friend2, out prey);
            bool baseOk = RuleCore.CanPickAlternativeTarget(ctx, 0, cs, c.Keyword, 2);
            int resolved = RuleCore.AlternativeResolvedTargetSide(ctx, 0, cs, c.Keyword, 2);
            bool ownSide = RuleCore.CanPickAlternativeTarget(ctx, 0, cs, c.Keyword, 2, 0);
            bool foeSide = RuleCore.CanPickAlternativeTarget(ctx, 0, cs, c.Keyword, 2, 1);
            int wantSide = c.AnySide ? 0 : -1;
            Ok(carrier != null && friend2 != null && prey != null && baseOk == c.AnySide && resolved == wantSide && ownSide == c.AnySide && !foeSide,
               "TS." + id + ".friendlyOnlyAtOwnSlot2." + (c.AnySide ? "pickable.ownSideHighlightedOnly.resolvedOwnSeat" : "rejected.notWidened"),
               "base=" + baseOk + " resolved=" + resolved + " side[0]=" + ownSide + " side[1]=" + foeSide + " wantSide=" + wantSide);
            int rc = Cast(ctx, c, cs, 2);
            bool took = c.AnySide
                      ? rc == RuleCodes.OK && Exec == 1 && friend2 != null && friend2.IsAlive && friend2.Health == 14 - c.Amount
                      : rc == RuleCodes.ErrTarget && Exec == 0 && friend2 != null && friend2.Health == 14;
            Ok(took && prey != null && prey.Health == 14, "TS." + id + ".friendlyOnly.castOutcome.matchesPresentation." + (c.AnySide ? "friendlyTookTruthDamage" : "engineRejectedNoDamage"),
               "rc=" + rc + " exec=" + Exec + " friend=" + (friend2 == null ? -1 : friend2.Health) + "/14 want=" + (c.AnySide ? (14 - c.Amount).ToString() : "14") + " enemyPrey=" + (prey == null ? -1 : prey.Health));
        }

        // T4 目标条件过滤：同槽 2 敌方是异侧潜行 ASH6（引擎拒）、己方是合法 TL30。duty 的 Any 落到己方 ⇒ 只应亮/点己方，潜行敌卡不得被高亮成合法；
        //    SW4 只认敌方 ⇒ 潜行敌被拒后无其它合法侧 ⇒ 两侧都不可点，真引擎 ErrTarget。证明不是「任意 = 全部放行」。
        {
            var ctx = FreshReady(pool, 47800 + idx * 100 + 4, c.Hero ? card : null, null);
            UnitState carrier, friend2, prey, stealth; int cs = StealthLane(ctx, pool, c, out carrier, out friend2, out prey, out stealth);
            bool baseOk = RuleCore.CanPickAlternativeTarget(ctx, 0, cs, c.Keyword, 2);
            int resolved = RuleCore.AlternativeResolvedTargetSide(ctx, 0, cs, c.Keyword, 2);
            bool ownSide = RuleCore.CanPickAlternativeTarget(ctx, 0, cs, c.Keyword, 2, 0);
            bool foeSide = RuleCore.CanPickAlternativeTarget(ctx, 0, cs, c.Keyword, 2, 1);
            int wantSide = c.AnySide ? 0 : -1;
            bool fx = friend2 != null && stealth != null && stealth.Has(KeywordTable.Stealth);
            Ok(fx && baseOk == c.AnySide && resolved == wantSide && ownSide == c.AnySide && !foeSide,
               "TS." + id + ".stealthEnemyAtSlot2.friendlyLegalSameSlot." + (c.AnySide ? "fallsToFriendly.onlyOwnSidePickable.stealthEnemyNotHighlighted" : "enemyOnlyCardStillRejected"),
               "base=" + baseOk + " resolved=" + resolved + " side[0]=" + ownSide + " side[1]=" + foeSide + " stealthHp=" + (stealth == null ? -1 : stealth.Health) + " hasStealth=" + (stealth != null && stealth.Has(KeywordTable.Stealth)));
            int rc = Cast(ctx, c, cs, 2);
            bool good = c.AnySide
                      ? rc == RuleCodes.OK && Exec == 1 && friend2 != null && friend2.IsAlive && friend2.Health == 14 - c.Amount
                      : rc == RuleCodes.ErrTarget && Exec == 0 && friend2 != null && friend2.Health == 14;
            Ok(good && prey != null && prey.Health == 14 && stealth != null && stealth.IsAlive && stealth.Health == 2 && stealth.Has(KeywordTable.Stealth),
               "TS." + id + ".stealthSameSlot.castOutcome.matchesPresentation." + (c.AnySide ? "friendlyTookDamage.stealthUntouched" : "rejectedBothUntouched"),
               "rc=" + rc + " exec=" + Exec + " friend=" + (friend2 == null ? -1 : friend2.Health) + "/14 enemyPrey=" + (prey == null ? -1 : prey.Health) + " stealth=" + (stealth == null ? -1 : stealth.Health) + "/2");
        }

        // T5 同号格碰撞（敌我槽 2 都有合法 TL30）：引擎 Any 敌先友后只选敌方 ⇒ 演示层只能把敌侧那张算可点（side[1] true / side[0] false），resolved=1。
        //    （这是引擎 slot-only 入口的既有确定性次序；逐侧判据与高亮必须跟它一致，⛔ 不能把被遮住的友军也亮成可点。）
        {
            var ctx = FreshReady(pool, 47800 + idx * 100 + 5, c.Hero ? card : null, null);
            UnitState carrier, ownT, foeT, prey; int cs = CollisionLane(ctx, pool, c, out carrier, out ownT, out foeT, out prey);
            bool baseOk = RuleCore.CanPickAlternativeTarget(ctx, 0, cs, c.Keyword, 2);
            int resolved = RuleCore.AlternativeResolvedTargetSide(ctx, 0, cs, c.Keyword, 2);
            bool foeSide = RuleCore.CanPickAlternativeTarget(ctx, 0, cs, c.Keyword, 2, 1);
            bool ownSide = RuleCore.CanPickAlternativeTarget(ctx, 0, cs, c.Keyword, 2, 0);
            Ok(carrier != null && ownT != null && foeT != null && baseOk && resolved == 1 && foeSide && !ownSide, "TS." + id + ".collisionBothLegalAtSlot2.enemyFirstPerEngine.resolvedEnemySeat.sideAwareEnemyOnly",
               "base=" + baseOk + " resolved=" + resolved + " side[1]=" + foeSide + " side[0]=" + ownSide);
        }

        // T6 自身不可点（非英雄单位 3 行）：只有载体自己占己方槽 1、敌方槽 1 空 ⇒ truth 根 includeSelf=0 拒；演示层不得因「任意侧」把施放者自己亮成合法。
        if (!c.Hero)
        {
            var ctx = FreshReady(pool, 47800 + idx * 100 + 6, null, null);
            var carrier = PlaceReady(ctx, 0, 1, card);
            bool baseOk = RuleCore.CanPickAlternativeTarget(ctx, 0, 1, c.Keyword, 1);
            int resolved = RuleCore.AlternativeResolvedTargetSide(ctx, 0, 1, c.Keyword, 1);
            bool ownSide = RuleCore.CanPickAlternativeTarget(ctx, 0, 1, c.Keyword, 1, 0);
            Ok(carrier != null && !baseOk && resolved == -1 && !ownSide, "TS." + id + ".selfAtOwnSlot1.includeSelf0.notPickable.notResolved", "base=" + baseOk + " resolved=" + resolved + " side[0]=" + ownSide);
        }
    }

    // ==================================================================
    //  非 owned 卡旧正文路不动：Celestian Sacresant `Pray: Heal 3 to a friendly unit` ⇒ 侧=己方 p（不是 both）
    // ==================================================================
    static void LegacyNonOwnedUntouched(List<CardDef> pool)
    {
        var pray = FindByName(pool, "Celestian Sacresant");
        Ok(pray != null && pray.TriggerOps("pray") != null, "legacy.fixture.CelestianSacresant.prayOps", "card=" + (pray == null ? "null" : pray.Id));
        if (pray == null) return;
        var ctx = FreshReady(pool, 47891, null, null);
        var u = PlaceReady(ctx, 0, 1, pray);
        bool owned = RuleCore.StructuredActiveDamageOwnsCardForTest(pray);
        int side = u != null ? RuleCore.AlternativeTargetSide(ctx, 0, 1, "pray") : -99;
        Ok(u != null && !owned && side == 0 && side != RuleCore.AlternativeTargetSideBoth, "legacy.nonOwnedAltCard.pray.friendlySide0.unchangedNotBoth", "owned=" + owned + " side=" + side);
    }

    // ==================================================================
    //  消费方运行期：真实 BattleDriver 组件（AddComponent 探针，同 B99A1 手法）—— CommandTargetSideForTest / BuildActForTest.TargetP
    // ==================================================================
    static void DriverRuntime(List<CardDef> pool)
    {
        var go = new GameObject("B478TargetSideProbe");
        try
        {
            var drv = go.AddComponent<BattleDriver>();
            Ok(drv != null && drv.MyIndex == 0, "driver.probe.addComponent.myIndex0", "drv=" + (drv != null));
            if (drv == null) return;
            var prop = typeof(BattleDriver).GetProperty("Ctx", BindingFlags.Public | BindingFlags.Instance);
            var setter = prop != null ? prop.GetSetMethod(true) : null;
            Ok(setter != null, "driver.probe.Ctx.privateSetterReachable");
            if (setter == null) return;
            Action<BattleContext> SetCtx = delegate(BattleContext c) { setter.Invoke(drv, new object[] { c }); };

            for (int i = 0; i < Taken.Length; i++)
            {
                var c = Taken[i]; string id = c.Id; var card = Get(pool, id);
                // ① CommandTargetSideForTest：alt → RuleCore.AlternativeTargetSide；duty 3 行应为哨兵 -2，SW4 仍 1-_me。
                {
                    var ctx = FreshReady(pool, 47820 + i * 10, c.Hero ? card : null, null);
                    UnitState carrier, prey; int cs = SetupLane(ctx, pool, c, out carrier, out prey);
                    SetCtx(ctx); drv.SetCommandForTest(AttackKind.Ability, cs);
                    int got = drv.CommandTargetSideForTest;
                    int want = c.AnySide ? -2 : 1;
                    Ok(carrier != null && got == want, "driver." + id + ".CommandTargetSideForTest." + (c.AnySide ? "sentinelBoth-2" : "singleEnemy1"),
                       "got=" + got + " want=" + want + " cmd=" + AttackKind.Ability + " cs=" + cs);
                    // ② BuildAct（敌目标槽 1）：录像/联机 TargetP = 1
                    var actE = drv.BuildActForTest(AttackKind.Ability, cs, 1);
                    Ok(actE != null && actE.TargetP == 1 && actE.TargetSlot == 1, "driver." + id + ".BuildAct.enemyTargetSlot1.TargetP1",
                       "TargetP=" + (actE == null ? -99 : actE.TargetP) + " TargetSlot=" + (actE == null ? -99 : actE.TargetSlot));
                }
                if (!c.AnySide) continue;
                // ③ BuildAct（仅己方槽 2 有合法友军）：duty 必须记 TargetP=己方 0（不是写死敌方），与引擎实际命中座位一致
                {
                    var ctx = FreshReady(pool, 47821 + i * 10, c.Hero ? card : null, null);   // 会话478首跑订正：旧夹具传 null ⇒ AM1 局督军是合成白板 HERO0，BuildAct 认不出 duty；与①同源用真卡作 hero0
                    UnitState carrier, friend2, prey; int cs = FriendlyOnlyLane(ctx, pool, c, out carrier, out friend2, out prey);
                    SetCtx(ctx); drv.SetCommandForTest(AttackKind.Ability, cs);
                    var act = drv.BuildActForTest(AttackKind.Ability, cs, 2);
                    // 首跑 478 诊断（只读）：BuildAct 内部取 Board[cs]→AltActionOf→AlternativeResolvedTargetSide 的中间读数
                    var dbgBau = ctx.Players[0].Board[cs];
                    string dbgKw = dbgBau != null ? (RuleCore.AlternativeActionKeyword(dbgBau) ?? "<null>") : "<noBoardUnit>";
                    int dbgSide = dbgBau != null && dbgKw != "<null>" ? RuleCore.AlternativeResolvedTargetSide(ctx, 0, cs, dbgKw, 2) : -77;
                    bool dbgIsWarlord = dbgBau != null && ReferenceEquals(dbgBau, ctx.Players[0].Warlord);
                    Ok(carrier != null && friend2 != null && act != null && act.TargetP == 0 && act.TargetSlot == 2, "driver." + id + ".BuildAct.friendlyOnlyAtOwnSlot2.TargetP0.ownSeat",
                       "TargetP=" + (act == null ? -99 : act.TargetP) + " TargetSlot=" + (act == null ? -99 : act.TargetSlot)
                       + " | dbg cs=" + cs + " boardSlot=" + (dbgBau != null ? dbgBau.Name : "null") + " isWarlord=" + dbgIsWarlord + " kw=" + dbgKw + " resolvedSide=" + dbgSide
                       + " carrierSlot=" + SlotOf(ctx, 0, carrier) + " friend2Slot=" + SlotOf(ctx, 0, friend2));
                }
                // ④ BuildAct（敌我槽 2 都合法）：敌先友后 ⇒ TargetP=敌方 1
                {
                    var ctx = FreshReady(pool, 47822 + i * 10, c.Hero ? card : null, null);   // 同上：AM1 必须以真卡入督军位，敌我同槽碰撞才算在真 carrier 上
                    UnitState carrier, ownT, foeT, prey; int cs = CollisionLane(ctx, pool, c, out carrier, out ownT, out foeT, out prey);
                    SetCtx(ctx); drv.SetCommandForTest(AttackKind.Ability, cs);
                    var act = drv.BuildActForTest(AttackKind.Ability, cs, 2);
                    Ok(carrier != null && ownT != null && foeT != null && act != null && act.TargetP == 1 && act.TargetSlot == 2, "driver." + id + ".BuildAct.collisionSlot2.enemyFirst.TargetP1",
                       "TargetP=" + (act == null ? -99 : act.TargetP) + " TargetSlot=" + (act == null ? -99 : act.TargetSlot));
                }
            }
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(go);
        }
    }

    // ==================================================================
    //  消费方运行期：SimpleAI.EnumerateActions（真实 AI 动作表枚举）—— owned duty 3 行须枚举出敌方目标与**己方友军**两种 AltKeyword 动作，TargetP=引擎实际座位；
    //  SW4 只敌方、不得出现己方槽 2 的 ferocity 动作。
    //  夹具 = FriendlyOnlyLane：敌座 = TL30@1 + 敌方督军@4；己座 = 载体@1(或督军@4)/TL30@2/己方督军@4。
    //  引擎逐槽：slot1→敌 TL30、slot2→己方 TL30（敌方同槽空）、slot4→敌方督军（敌先友后压过己方督军）⇒ duty 合法 3 条（含 TargetP=0 的己方一条）；SW4 合法 2 条（slot1/slot4）。
    // ==================================================================
    static void SimpleAiRuntime(List<CardDef> pool)
    {
        for (int i = 0; i < Taken.Length; i++)
        {
            var c = Taken[i]; string id = c.Id; var card = Get(pool, id);
            var ctx = FreshReady(pool, 47830 + i * 10, c.Hero ? card : null, null);
            UnitState carrier, friend2, prey; int cs = FriendlyOnlyLane(ctx, pool, c, out carrier, out friend2, out prey);
            var acts = SimpleAI.EnumerateActions(ctx, 0);
            int total = 0; bool ownSlot2Action = false; bool allMatchEngine = true; string seen = "";
            if (acts != null)
            {
                for (int k = 0; k < acts.Count; k++)
                {
                    var a = acts[k];
                    if (a == null || a.Kind != AiActionKind.ActiveAbility || a.AltKeyword != c.Keyword || a.Slot != cs) continue;
                    total++;
                    if (a.TargetSlot == 2 && a.TargetP == 0) ownSlot2Action = true;
                    int resolved = RuleCore.AlternativeResolvedTargetSide(ctx, 0, cs, c.Keyword, a.TargetSlot);
                    bool ok = (a.TargetP == 0 || a.TargetP == 1) && resolved == a.TargetP
                              && RuleCore.CanPickAlternativeTarget(ctx, 0, cs, c.Keyword, a.TargetSlot);
                    if (!ok) allMatchEngine = false;
                    seen += "[T" + a.TargetP + ":" + a.TargetSlot + (ok ? "" : "!") + "]";
                }
            }
            int wantTotal = c.AnySide ? 3 : 2;
            Ok(carrier != null && friend2 != null && prey != null && acts != null && total == wantTotal && allMatchEngine && ownSlot2Action == c.AnySide,
               "ai." + id + ".EnumerateActions.friendlyOnlyLane." + (c.AnySide ? "enemyAndFriendlyTargets.ownSlot2TargetP0.present" : "enemyOnly.noFriendlySlot2Action"),
               "acts=" + total + "/" + wantTotal + " ownSlot2=" + ownSlot2Action + " allMatchEngine=" + allMatchEngine + " seen=" + seen);
        }
    }

    // ==================================================================
    //  源码级：确认消费方确实调用新判据（BattleDriver / SimpleAI / RuleCore 落点；⛔ 不靠行号）
    // ==================================================================
    static string ReadRel(string rel)
    {
        try
        {
            var abs = Path.Combine(Directory.GetCurrentDirectory(), rel);
            return File.Exists(abs) ? File.ReadAllText(abs) : null;
        }
        catch { return null; }
    }
    static int CountOf(string s, string needle)
    {
        if (string.IsNullOrEmpty(s) || string.IsNullOrEmpty(needle)) return 0;
        int n = 0, i = 0;
        while ((i = s.IndexOf(needle, i, StringComparison.Ordinal)) >= 0) { n++; i += needle.Length; }
        return n;
    }
    static void SourceChecks()
    {
        string rc = ReadRel("Assets/RuleEngine/Core/RuleCore.cs");
        string ai = ReadRel("Assets/RuleEngine/Data/SimpleAI.cs");
        string dr = ReadRel("Assets/CardPresentation/Battle/BattleDriver.cs");
        Ok(rc != null && ai != null && dr != null && rc.Length > 100000 && ai.Length > 50000 && dr.Length > 1000000, "SOURCE.files.readable",
           "RuleCore=" + (rc == null ? -1 : rc.Length) + " SimpleAI=" + (ai == null ? -1 : ai.Length) + " BattleDriver=" + (dr == null ? -1 : dr.Length));
        if (rc == null || ai == null || dr == null) return;

        Ok(rc.Contains("public const int AlternativeTargetSideBoth = -2;"), "SOURCE.RuleCore.sentinelConst.-2");
        Ok(rc.Contains("if (plan.RootFriendly > 0 && plan.RootEnemy > 0) return AlternativeTargetSideBoth;")
           && rc.Contains("if (plan.RootEnemy > 0) return 1 - p;"), "SOURCE.RuleCore.AlternativeTargetSide.ownedTruthRoot.friendlyEnemyBoth_to_sentinel.enemyOnly_to_1-p");
        Ok(rc.Contains("return StructuredActiveDamageResolvePick(ctx, p, u, targetSlot, out picked, out seat) == RuleCodes.OK;"),
           "SOURCE.RuleCore.CanPickAlternativeTarget.owned.delegatesToEnginePickResolver");
        Ok(rc.Contains("public static bool CanPickAlternativeTarget(BattleContext ctx, int p, int slot, string keyword, int targetSlot, int targetSide)")
           && rc.Contains("return AlternativeResolvedTargetSide(ctx, p, slot, keyword, targetSlot) == targetSide;"),
           "SOURCE.RuleCore.CanPickAlternativeTarget.sideAwareOverload.matchesResolvedSeat");
        Ok(rc.Contains("public static int AlternativeResolvedTargetSide(BattleContext ctx, int p, int slot, string keyword, int targetSlot)")
           && rc.Contains("if (StructuredActiveDamageResolvePick(ctx, p, u, targetSlot, out picked, out seat) != RuleCodes.OK) return -1;"),
           "SOURCE.RuleCore.AlternativeResolvedTargetSide.delegatesToEnginePickResolver");

        Ok(ai.Contains("if (side == RuleCore.AlternativeTargetSideBoth)"), "SOURCE.SimpleAI.handlesBothSentinel");
        Ok(ai.Contains("if (RuleCore.AlternativeResolvedTargetSide(ctx, me, s, alt, t) != seat) continue;")
           && ai.Contains("TargetP = seat, TargetSlot = t });"), "SOURCE.SimpleAI.enumeratesBothSides.resolvedSeatFilter.TargetPEqualsActualSeat");

        Ok(dr.Contains("if (alt != null) return RuleCore.AlternativeTargetSide(Ctx, _me, slot, alt);"), "SOURCE.BattleDriver.CommandTargetSideFor.alt.delegatesRuleCore");
        Ok(dr.Contains("const int TargetSideBoth = RuleCore.AlternativeTargetSideBoth;"), "SOURCE.BattleDriver.TargetSideBoth.sameValueAsRuleCoreSentinel");
        Ok(dr.Contains("RuleCore.CanPickAlternativeTarget(Ctx, _me, _selectedSlot, alt, t, side)"), "SOURCE.BattleDriver.LegalTargetCodeFor.alt.sideAwareCall");
        Ok(dr.Contains("? LegalTargetCodeFor(owner, t, cmd) == RuleCodes.OK"), "SOURCE.BattleDriver.HighlightTargetsCore.TargetSideBoth.perSideLegality");
        Ok(CountOf(dr, "LegalTargetCodeFor(s, t, _command)") >= 3, "SOURCE.BattleDriver.reticle.hit.skillPanelName.perSideLegality", "count=" + CountOf(dr, "LegalTargetCodeFor(s, t, _command)"));
        Ok(dr.Contains("int resolvedSide = RuleCore.AlternativeResolvedTargetSide(Ctx, _me, slot, bak, targetSlot);"), "SOURCE.BattleDriver.BuildAct.TargetP.resolvedSeatViaRuleCore");
        Ok(CountOf(dr, "RuleCore.CanPickAlternativeTarget(Ctx, _me, _selectedSlot, alt, t)") == 0, "SOURCE.BattleDriver.noOldSlotOnlyCallLeftOnAltPath", "old=" + CountOf(dr, "RuleCore.CanPickAlternativeTarget(Ctx, _me, _selectedSlot, alt, t)"));
    }
}
