// B572_AtomActiveDuty_Assert.cs — 会话516 · 原子引擎提速波 · 主动/替代能力通用轨首竖切 Editor 断言（net8 ownerprobe 可运行）
//
// 范围：Core/StructuredAbility_AtomComposer_ActiveAbility.cs（ActiveAbilityFrame + Active.FixedDamage + Active.Stun + active_ta30_chosen_duty_closed）
//   + 共享文件最小接线（AtomComposer 注册与 3 个只读载体字段 / StructuredAbilityPilot 关键词队列体入口 / RuleCore 关键词路与 truth 原生 API 入口）。
//   真入口（脱 UI 的规则层）：
//     · 产品关键词路：RuleCore.UseAlternative(ctx,0,slot,"duty",targetSlot) + RuleCore.PumpActionQueues(ctx)（BattleDriver.DoResolve 的 alt 路由同口）；
//     · truth 原生 API：RuleCore.CanUseActiveAbility / RuleCore.UseActiveAbility(ctx,0,slot,targetSlot) + Pump。
//   真卡池 CardDatabase.Load() 的 CardDef + cards_truth.json；不跑 Unity / 游戏 / Player；不写真目录。
// 覆盖：整卡闭合 AM68 Tempestus Scion + AM66 Hektor Thenmann（4 行）、两条入口单 owner、duty 本局一次/跨回合/resetDuty、
//   AM68 ta90 仅敌方部队 vs AM66 ta30 点定者（含敌方督军）、护甲/无敌/致死/残骸/unstunnable、非法目标/闸零状态、
//   truth 形状漂移（静默 NotMine）与运行期投影漂移（自有 Drift+1）回落旧路、旧 owner（ActiveDamage 4 卡 / ca462 31 行 / 普通战术帧）不回归、RNGΔ=0。
using System;
using System.Collections.Generic;
using System.Text;
using RuleEngine;
using UnityEngine;

public static class B572_AtomActiveDuty_Assert
{
    const string Tag = "[B572ACTDUTY]";
    public static int Pass { get; private set; }
    public static int Fail { get; private set; }
    public static int Gap { get; private set; }
    static readonly HashSet<string> Covered = new HashSet<string>(StringComparer.Ordinal);

    static readonly string[] TakenIds = { "AM66", "AM68" };
    static readonly string[] SadIds = { "AM1", "AM5", "AM38", "SW4" };
    // 与 B476 相同的旧账 32 行（direct_active_ca462 ×31 + direct_active_ca320 SW9）：本帧一个都不能抢。
    static readonly string[] Green32 =
    {
        "GSC3", "GSC66", "GSC1", "SOR71", "SOR26", "SOR66", "SOR6", "SOR5", "SOR23", "SOR30", "SOR34", "SOR15", "SOR18", "SOR29", "SOR20", "SOR25",
        "SOR68", "SOR67", "SOR13", "SOR24", "SOR4", "SOR17", "SOR37", "SOR69", "SOR72", "SOR35", "SOR70", "SOR65", "SOR1", "SOR2", "SOR3", "SW9",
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
        if (pool == null || id == null) return null;
        for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].Id == id) return pool[i];
        return null;
    }

    static int CountLog(BattleContext ctx, string needle)
    {
        if (ctx == null || ctx.Events == null || string.IsNullOrEmpty(needle)) return 0;
        int n = 0;
        for (int i = 0; i < ctx.Events.Count; i++) if (ctx.Events[i] != null && ctx.Events[i].IndexOf(needle, StringComparison.Ordinal) >= 0) n++;
        return n;
    }

    static string FormatLog(BattleContext ctx, string needle)
    {
        if (ctx == null || ctx.Events == null) return "";
        var sb = new StringBuilder();
        for (int i = 0; i < ctx.Events.Count; i++) if (ctx.Events[i] != null && ctx.Events[i].IndexOf(needle, StringComparison.Ordinal) >= 0) sb.Append(" || ").Append(ctx.Events[i].Length > 260 ? ctx.Events[i].Substring(0, 260) : ctx.Events[i]);
        return sb.ToString();
    }

    // ---- 旧计数器快照（纯观察；本帧运行后这些一个都不能动）----
    sealed class OldCtr
    {
        public int KRun, KSteps, KHits, KDeclined, KDrift, AD, Pilot, AExec, AApplied, AStun, ABuff, ASteps, ADecl, ADrift;
        public string Text()
        {
            return "rowComposer[runs=" + KRun + " steps=" + KSteps + " hits=" + KHits + " declined=" + KDeclined + " drift=" + KDrift + "] activeDamage=" + AD + " pilot=" + Pilot
                + " oldAtom[exec=" + AExec + " applied=" + AApplied + " stunned=" + AStun + " buffed=" + ABuff + " steps=" + ASteps + " declined=" + ADecl + " drift=" + ADrift + "]";
        }
    }
    static OldCtr SnapOld()
    {
        return new OldCtr
        {
            KRun = RuleCore.StructuredAtomRowComposerRunsForTest, KSteps = RuleCore.StructuredAtomRowComposerStepsForTest, KHits = RuleCore.StructuredAtomRowComposerHitsForTest,
            KDeclined = RuleCore.StructuredAtomRowComposerDeclinedForTest, KDrift = RuleCore.StructuredAtomRowComposerDriftForTest,
            AD = RuleCore.StructuredActiveDamageExecutionsForTest, Pilot = RuleCore.StructuredPilotExecutionsForTest,
            AExec = RuleCore.StructuredAtomExecutionsForTest, AApplied = RuleCore.StructuredAtomAppliedForTest, AStun = RuleCore.StructuredAtomStunnedForTest,
            ABuff = RuleCore.StructuredAtomBuffedForTest, ASteps = RuleCore.StructuredAtomStepsForTest, ADecl = RuleCore.StructuredAtomDeclinedForTest, ADrift = RuleCore.StructuredAtomDriftRejectsForTest,
        };
    }
    static bool OldSame(OldCtr a, OldCtr b)
    {
        return a.KRun == b.KRun && a.KSteps == b.KSteps && a.KHits == b.KHits && a.KDeclined == b.KDeclined && a.KDrift == b.KDrift && a.AD == b.AD && a.Pilot == b.Pilot
            && a.AExec == b.AExec && a.AApplied == b.AApplied && a.AStun == b.AStun && a.ABuff == b.ABuff && a.ASteps == b.ASteps && a.ADecl == b.ADecl && a.ADrift == b.ADrift;
    }
    static void ResetAll()
    {
        RuleCore.ResetActiveAtomForTest();
        RuleCore.ResetStructuredAtomRowComposerForTest();
        RuleCore.ResetStructuredActiveDamageForTest();
        RuleCore.ResetStructuredPilotForTest();
        RuleCore.ResetStructuredAtomForTest();
    }
    static int MAtt { get { return RuleCore.ActiveAtomAttemptsForTest; } }
    static int MExec { get { return RuleCore.ActiveAtomExecutionsForTest; } }
    static int MSteps { get { return RuleCore.ActiveAtomStepsForTest; } }
    static int MHits { get { return RuleCore.ActiveAtomHitsForTest; } }
    static int MDecl { get { return RuleCore.ActiveAtomDeclinesForTest; } }
    static int MDrift { get { return RuleCore.ActiveAtomDriftRejectsForTest; } }
    static string MineText() { return "mine[attempts=" + MAtt + " execs=" + MExec + " steps=" + MSteps + " hits=" + MHits + " declines=" + MDecl + " drift=" + MDrift + "]"; }
    static bool MineZero() { return MAtt == 0 && MExec == 0 && MSteps == 0 && MHits == 0 && MDecl == 0 && MDrift == 0; }

    // ---- 夹具（同 B476 口径：真卡池 + 合成督军；不跑 Unity/游戏）----
    static CardDef SynthHero(string id) { return new CardDef(id, id, "hero", "", null, "Test", 0, 2, 30, 0); }

    static BattleContext FreshReady(List<CardDef> pool, int seed, CardDef hero0 = null, CardDef hero1 = null)
    {
        var d0 = new List<CardDef> { hero0 ?? SynthHero("B572_HERO0") };
        var d1 = new List<CardDef> { hero1 ?? SynthHero("B572_HERO1") };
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
        var blank = new CardDef("B572_BLANK_DECK", "BlankDeckCard", "unit", "", "common", "Test", 1, 0, 1, 0);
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

    static BattleContext CtxWithCarrier(List<CardDef> pool, int seed, string id, out UnitState carrier, out int cs, CardDef enemyHero = null)
    {
        bool hero = id == "AM66";
        var ctx = FreshReady(pool, seed, hero ? Get(pool, id) : null, enemyHero);
        if (hero) { carrier = ctx.Players[0].Warlord; cs = SlotOf(ctx, 0, carrier); }
        else { cs = 1; carrier = PlaceReady(ctx, 0, cs, Get(pool, id)); }
        return ctx;
    }

    static void AdvanceToNextOwnTurn(BattleContext ctx, int p, int prevTurn)
    {
        int guard = 0;
        while ((ctx.Active != p || ctx.Turn <= prevTurn) && guard++ < 6)
        {
            RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx);
            RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx);
        }
    }

    static string SignalsText(BattleContext ctx)
    {
        var sb = new StringBuilder();
        foreach (var ev in ctx.Signals) sb.Append(ev.Kind).Append('/').Append(ev.Keyword ?? "").Append('/').Append(ev.Amount).Append('/').Append(ev.Player).Append(':').Append(ev.Slot).Append(":[").Append(ev.CardId ?? "").Append("] ");
        return sb.ToString();
    }

    // ==================================================================
    //  入口
    // ==================================================================
    public static void Run()
    {
        Pass = 0; Fail = 0; Gap = 0; Covered.Clear();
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

            Try(delegate { SectionData(pool); }, "DATA");
            Try(delegate { SectionKeywordPositive(pool); }, "POS");
            Try(delegate { SectionHeroAndBoundaries(pool); }, "EDGE");
            Try(delegate { SectionEconomy(pool); }, "ECON");
            Try(delegate { SectionNegatives(pool); }, "NEG");
            Try(delegate { SectionDrift(pool, originalTruth); }, "DRIFT");
            Try(delegate { SectionReg(pool); }, "REG");
        }
        catch (Exception e)
        {
            Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
        }
        finally
        {
            if (!string.IsNullOrEmpty(originalTruth)) { try { CardAbilitiesTruth.InstallFromJson(originalTruth); } catch { } }
            int missing = 0;
            for (int i = 0; i < TakenIds.Length; i++) if (!Covered.Contains(TakenIds[i])) { missing++; Debug.LogError(Tag + " GAP " + TakenIds[i] + " | 逐卡正例未走到"); }
            Gap = missing;
            ResetAll();
            Debug.Log(Tag + " TOTAL pass=" + Pass + " fail=" + Fail + " gap=" + Gap);
        }
    }

    // ==================================================================
    //  DATA：注册 / 全池自然认领 = 仅 AM66+AM68 / 快照摘要 / truth+runtime 投影 / 旧 owner 不被抢 / 内核 Drift 仍 2
    // ==================================================================
    static void SectionData(List<CardDef> pool)
    {
        ResetAll();
        Ok(RuleCore.ActiveAtomFrameRegisteredForTest && RuleCore.ActiveAtomFrameKeyForTest == "trigger400_active_duty_fixed_stun", "data.frame.registered.trigger400.nonTacticBody",
            "key=" + RuleCore.ActiveAtomFrameKeyForTest);

        var owned = new List<string>();
        int kwOwned = 0, foreignKw = 0;
        for (int i = 0; i < pool.Count; i++)
        {
            var cd = pool[i]; if (cd == null || cd.Id == null) continue;
            if (RuleCore.ActiveAtomOwnsCardForTest(cd)) owned.Add(cd.Id);
            if (RuleCore.ActiveAtomOwnsKeywordForTest(cd, "duty")) kwOwned++;
            foreach (string k in new[] { "rally", "oath", "pray", "ferocity", "agenda", "strike", "codex", "ecstasy", "artifice" })
                if (RuleCore.ActiveAtomOwnsKeywordForTest(cd, k)) foreignKw++;
        }
        owned.Sort(StringComparer.Ordinal);
        Ok(owned.Count == 2 && string.Join(",", owned.ToArray()) == "AM66,AM68" && kwOwned == 2 && foreignKw == 0, "data.pool.exactClaimSet.naturalTwoCards.fourRows",
            "owned=" + owned.Count + " [" + string.Join(",", owned.ToArray()) + "] dutyKw=" + kwOwned + " foreignKw=" + foreignKw + " " + MineText());
        Ok(MineZero(), "data.pool.scan.noOwnCounters", MineText());
        Ok(RuleCore.ActiveAtomOwnsCardForTest(null) == false && RuleCore.ActiveAtomPlanSummaryForTest(null) == "" && !RuleCore.ActiveAtomOwnsKeywordForTest(Get(pool, "AM68"), "rally"), "data.nullOrForeignKeyword.rejected", "ok");

        string sum68 = RuleCore.ActiveAtomPlanSummaryForTest(Get(pool, "AM68"));
        string sum66 = RuleCore.ActiveAtomPlanSummaryForTest(Get(pool, "AM66"));
        Ok(sum68 == "Active.FixedDamage@active_ta30_chosen_duty_closed|Active.Stun@ta90_target_if_meets_criteria", "data.AM68.planSummary.fixedDamageByChosen.thenStunTa90", sum68);
        Ok(sum66 == "Active.FixedDamage@active_ta30_chosen_duty_closed|Active.Stun@active_ta30_chosen_duty_closed", "data.AM66.planSummary.fixedDamageByChosen.thenStunTa30", sum66);

        // truth 快照（值机读自 cards_truth.json）
        for (int k = 0; k < TakenIds.Length; k++)
        {
            string id = TakenIds[k]; bool hero = id == "AM66";
            var tc = CardAbilitiesTruth.Find(id); var card = Get(pool, id);
            bool ok = tc != null && card != null && tc.hasActiveAbility == 1 && tc.hasAlternativeAbility == 0 && tc.cardType == (hero ? 10 : 0) && tc.activeAbility != null && tc.activeAbility.logic != null && tc.activeAbility.logic.Length == 2;
            if (ok)
            {
                var ab = tc.activeAbility; var l0 = ab.logic[0]; var l1 = ab.logic[1];
                int fm = hero ? 1 : 0;
                ok = ab.manaCost == 0 && ab.psychicCost == 0 && ab.plasmaCost == 0 && ab.targeted == 1 && ab.needsLoading == 0
                    && ab.targetCriteria != null && ab.targetCriteria.targetsAffected == 10 && ab.targetCriteria.enemyUnits == 1 && ab.targetCriteria.includeHero == 1 && ab.targetCriteria.includeMinions == 1 && ab.targetCriteria.includeRemnants == 1 && ab.targetCriteria.friendlyUnits == 0
                    && l0.chosenAbility == 10 && l0.furtherMultiplier == fm && l0.playersAffected == 0 && l0.targetCriteria != null && l0.targetCriteria.targetsAffected == 30
                    && l0.damage != null && l0.damage.minDamage == 2 && l0.damage.maxDamage == 2 && l0.damage.damageType == 0 && l0.damage.valueOptions == 0
                    && l1.chosenAbility == 130 && l1.furtherMultiplier == fm && l1.playersAffected == 0 && l1.targetCriteria != null && l1.targetCriteria.targetsAffected == (hero ? 30 : 90)
                    && l1.damage != null && l1.damage.minDamage == 2 && l1.damage.maxDamage == 2 && l1.damage.damageType == 0 && l1.damage.valueOptions == 0
                    && card.HasActiveAbility == 1 && card.HasAlternativeAbility == 0 && card.ActiveAbilityCostKnown && card.ActiveAbilityManaCost == 0 && card.ActiveAbilityPsychicCost == 0 && card.ActiveAbilityPlasmaCost == 0 && card.ActiveAbilityTargeted == 1
                    && card.ActiveAbilityLogicVersioned && card.ActiveAbilityPickCriteriaVersioned && card.ActiveAbilityTargetCriteriaVersioned;
            }
            Ok(ok, "data." + id + ".truthAndRuntime.shape", "truth=" + (tc == null ? "null" : tc.hasActiveAbility + "/" + tc.hasAlternativeAbility + " cardType=" + tc.cardType) + " card=" + (card != null));
        }

        // 旧 ActiveDamage 4 卡白名单原样、不被本帧抢
        string[] sadIds = RuleCore.StructuredActiveDamageIdsForTest();
        Ok(RuleCore.StructuredActiveDamageWhitelistCountForTest == 4 && string.Join(",", sadIds) == "AM1,AM5,AM38,SW4", "data.oldOwner.activeDamageWhitelistUnchanged", "[" + string.Join(",", sadIds) + "]");
        for (int i = 0; i < SadIds.Length; i++)
        {
            var c = Get(pool, SadIds[i]);
            Ok(c != null && RuleCore.StructuredActiveDamageOwnsCardForTest(c) && !RuleCore.ActiveAtomOwnsCardForTest(c) && !RuleCore.ActiveAtomOwnsKeywordForTest(c, "duty"), "data.oldOwner." + SadIds[i] + ".stillActiveDamage.notMine", "sad=" + (c != null && RuleCore.StructuredActiveDamageOwnsCardForTest(c)));
        }
        // 旧绿 32 行（ca462 ×31 + SW9）不被抢
        int greenBad = 0; string greenBadId = "";
        for (int i = 0; i < Green32.Length; i++)
        {
            var c = Get(pool, Green32[i]);
            if (c == null || RuleCore.ActiveAtomOwnsCardForTest(c)) { greenBad++; if (greenBadId == "") greenBadId = Green32[i]; }
        }
        Ok(greenBad == 0 && Green32.Length == 32, "data.oldGreen32.noneClaimedByActiveFrame", "bad=" + greenBad + " first=" + greenBadId);
        var am3 = Get(pool, "AM3");
        Ok(am3 != null && !RuleCore.ActiveAtomOwnsCardForTest(am3), "data.nonMember.AM3.dutyBuffOthers.notMine", "owned=" + (am3 != null && RuleCore.ActiveAtomOwnsCardForTest(am3)));
        Ok(MineZero(), "data.ownsQueries.zeroCounters", MineText());

        // 内核 v23 只读门全池扫描：认领面与 Drift 边界原样（s515 收尾 58 卡；边界 Drift 仍 = 2），本帧自有计数 0
        ResetAll();
        int laneCount = 0;
        for (int i = 0; i < pool.Count; i++) { var cd = pool[i]; if (cd != null && RuleCore.StructuredAtomOwnsRowComposerTacticForTest(cd)) laneCount++; }
        var ko = SnapOld();
        Ok(laneCount == 76 && ko.KRun == 0 && ko.KSteps == 0 && ko.KHits == 0 && ko.KDeclined == 0 && ko.KDrift == 2 && MineZero(), "data.kernel.v23TacticPoolScanUnchanged.58cards.driftStill2",
            "laneCount=" + laneCount + " " + ko.Text() + " " + MineText());
        ResetAll();
    }

    // ==================================================================
    //  POS：两卡走产品关键词路 UseAlternative(duty) 正例：2 血 + 眩晕；单 owner；旧文本不跑；RNGΔ=0
    // ==================================================================
    static void SectionKeywordPositive(List<CardDef> pool)
    {
        for (int i = 0; i < TakenIds.Length; i++)
        {
            string id = TakenIds[i];
            UnitState carrier; int cs;
            var ctx = CtxWithCarrier(pool, 57200 + i * 17, id, out carrier, out cs);
            var ps = ctx.Players[0]; var os = ctx.Players[1];
            var prey = PlaceReady(ctx, 1, 1, Get(pool, "TL30"));
            var bystander = PlaceReady(ctx, 1, 2, Get(pool, "BL1"));
            var ally = PlaceReady(ctx, 0, 2, Get(pool, "AM4"));
            int ownW = ps.Warlord == null ? -1 : ps.Warlord.Health;
            int enemyW = os.Warlord == null ? -1 : os.Warlord.Health;
            bool fixtureOk = carrier != null && cs >= 0 && prey != null && bystander != null && ally != null && prey.Health == 14 && bystander.Health == 1 && ally.Health == 2;
            ctx.Signals.Clear(); ctx.Events.Clear();
            ResetAll(); var old0 = SnapOld();
            int rng0 = ctx.RandomNumbersIndex;
            int rc = RuleCore.UseAlternative(ctx, 0, cs, "duty", 1);
            RuleCore.PumpActionQueues(ctx);
            int rngD = ctx.RandomNumbersIndex - rng0;
            var old1 = SnapOld();
            Covered.Add(id);
            int hitSig = 0, hitAmt = 0, stunSig = 0, abilitySig = 0, triggerSig = 0;
            foreach (var ev in ctx.Signals)
            {
                if (ev.Kind == EvtKind.Hit) { hitSig++; hitAmt += ev.Amount; }
                if (ev.Kind == EvtKind.StatusApplied && ev.CardId == KeywordTable.Stun) stunSig++;
                if (ev.Kind == EvtKind.Ability && ev.Keyword == "duty") abilitySig++;
                if (ev.Kind == EvtKind.Trigger && ev.Keyword == "duty") triggerSig++;
            }
            Ok(fixtureOk, id + ".pos.fixture.realPool", "carrierSlot=" + cs + " prey=" + (prey == null ? -1 : prey.Health) + " bystander=" + (bystander == null ? -1 : bystander.Health) + " ally=" + (ally == null ? -1 : ally.Health));
            Ok(rc == RuleCodes.OK && MAtt == 1 && MExec == 1 && MSteps == 2 && MHits == 2 && MDecl == 0 && MDrift == 0 && OldSame(old0, old1), id + ".pos.keywordRoute.singleOwner.exactCounters",
                "rc=" + rc + " " + MineText() + " old{" + old1.Text() + "}");
            Ok(prey != null && prey.IsAlive && prey.Health == 12 && prey.MaxHealth == 14, id + ".pos.target.tookExactly2.from14.to12", "prey=" + (prey == null ? "null" : prey.Health + "/" + prey.MaxHealth + " alive=" + prey.IsAlive));
            Ok(prey != null && prey.Has(KeywordTable.Stun) && prey.KwValue(KeywordTable.Stun) == 1, id + ".pos.target.stunned.stack1", "has=" + (prey != null && prey.Has(KeywordTable.Stun)) + " kw=" + (prey == null ? -1 : prey.KwValue(KeywordTable.Stun)));
            Ok(bystander != null && bystander.IsAlive && bystander.Health == 1 && !bystander.Has(KeywordTable.Stun) && ally != null && ally.IsAlive && ally.Health == 2 && !ally.Has(KeywordTable.Stun), id + ".pos.nonTargetsUntouched", "enemyBystander=" + (bystander == null ? -1 : bystander.Health) + " ally=" + (ally == null ? -1 : ally.Health));
            Ok(os.Warlord != null && os.Warlord.Health == enemyW && ps.Warlord != null && ps.Warlord.Health == ownW && ps.Energy == 10, id + ".pos.warlordsAndEnergyUntouched", "enemyW=" + (os.Warlord == null ? -1 : os.Warlord.Health) + "/" + enemyW + " ownW=" + (ps.Warlord == null ? -1 : ps.Warlord.Health) + "/" + ownW + " energy=" + ps.Energy);
            Ok(carrier != null && carrier.Exhausted && carrier.AttacksThisTurn == 1 && carrier.ActiveAbilityUsed && carrier.UsedActiveAbilityThisTurn && carrier.DutyUsed && carrier.LastAttackType == 4, id + ".pos.actionEconomySetByOuterOnce",
                "exh=" + (carrier != null && carrier.Exhausted) + " attacks=" + (carrier == null ? -1 : carrier.AttacksThisTurn) + " used=" + (carrier != null && carrier.ActiveAbilityUsed) + " usedTurn=" + (carrier != null && carrier.UsedActiveAbilityThisTurn) + " dutyUsed=" + (carrier != null && carrier.DutyUsed) + " lastAtkType=" + (carrier == null ? -1 : carrier.LastAttackType));
            Ok(hitSig == 1 && hitAmt == 2 && stunSig == 1 && abilitySig == 1 && triggerSig == 1, id + ".pos.signals.singleHit2.singleStun.singleAbilityTrigger", "hitSig=" + hitSig + " hitAmt=" + hitAmt + " stunSig=" + stunSig + " ability=" + abilitySig + " trigger=" + triggerSig + " || " + SignalsText(ctx));
            Ok(rngD == 0, id + ".pos.rngDelta0", "rngIndex " + rng0 + "→" + ctx.RandomNumbersIndex);
            bool newLog = CountLog(ctx, "原子引擎[ActiveAbility]·" + id + "：主动能力帧 trigger400_active_duty_fixed_stun") == 1 && CountLog(ctx, "原子引擎[ActiveAbility]·" + id + "·step0：Active.FixedDamage（") == 1 && CountLog(ctx, "原子引擎[ActiveAbility]·" + id + "·step1：Active.Stun（") == 1;
            bool oldTextAbsent = CountLog(ctx, "对 1 个目标造成 2 点伤害（共 2）") == 0 && CountLog(ctx, "眩晕了 1 个单位") == 0 && CountLog(ctx, "没有合法目标，空过") == 0;
            Ok(newLog && oldTextAbsent, id + ".pos.newFrameLogsPresent.oldTextOpsNotRun", "newLog=" + newLog + " oldTextAbsent=" + oldTextAbsent + FormatLog(ctx, "ActiveAbility"));
        }
    }

    // ==================================================================
    //  EDGE：AM68 ta90 仅敌方部队（督军只掉血不晕）；AM66 ta30 点定者（督军也晕）；护甲/无敌/unstunnable/残骸/致死
    // ==================================================================
    static void SectionHeroAndBoundaries(List<CardDef> pool)
    {
        int seed = 57300;
        // ① AM68 → 敌方督军（真卡 AM66 作 hero1）：−2 但不晕（ta90 includeMinions only）
        {
            string id = "AM68"; UnitState carrier; int cs;
            var ctx = CtxWithCarrier(pool, seed++, id, out carrier, out cs, Get(pool, "AM66"));
            var os = ctx.Players[1]; var osW = os.Warlord;
            var prey = PlaceReady(ctx, 1, 1, Get(pool, "TL30"));
            var ally = PlaceReady(ctx, 0, 2, Get(pool, "AM4"));
            int es = SlotOf(ctx, 1, osW); int hp0 = osW.Health;
            bool sidesOk = RuleCore.AlternativeTargetSide(ctx, 0, cs, "duty") == 1 && RuleCore.AlternativeResolvedTargetSide(ctx, 0, cs, "duty", es) == 1
                && RuleCore.CanPickAlternativeTarget(ctx, 0, cs, "duty", es) && RuleCore.CanPickAlternativeTarget(ctx, 0, cs, "duty", es, 1) && !RuleCore.CanPickAlternativeTarget(ctx, 0, cs, "duty", es, 0)
                && !RuleCore.CanPickAlternativeTarget(ctx, 0, cs, "duty", 2) && RuleCore.AlternativeResolvedTargetSide(ctx, 0, cs, "duty", 2) == -1;
            Ok(sidesOk, "edge.AM68.pickSurface.enemyOnly.heroSlotLegal.allySlotIllegal", "side=" + RuleCore.AlternativeTargetSide(ctx, 0, cs, "duty") + " heroSlot=" + es + " resolvedHero=" + RuleCore.AlternativeResolvedTargetSide(ctx, 0, cs, "duty", es) + " resolvedOwnAllySlot=" + RuleCore.AlternativeResolvedTargetSide(ctx, 0, cs, "duty", 2));
            ctx.Signals.Clear(); ctx.Events.Clear(); ResetAll(); var old0 = SnapOld();
            int rc = RuleCore.UseAlternative(ctx, 0, cs, "duty", es); RuleCore.PumpActionQueues(ctx);
            int stunSig = 0, hitSig = 0, hitAmt = 0; foreach (var ev in ctx.Signals) { if (ev.Kind == EvtKind.StatusApplied && ev.CardId == KeywordTable.Stun) stunSig++; if (ev.Kind == EvtKind.Hit) { hitSig++; hitAmt += ev.Amount; } }
            Ok(rc == RuleCodes.OK && MExec == 1 && MSteps == 2 && MHits == 1 && OldSame(old0, SnapOld()), "edge.AM68.enemyHero.exec1.steps2.hits1(rawHurtOnly)", "rc=" + rc + " " + MineText());
            Ok(osW.Health == hp0 - 2 && !osW.Has(KeywordTable.Stun) && osW.KwValue(KeywordTable.Stun) == 0 && stunSig == 0 && hitSig == 1 && hitAmt == 2,
                "edge.AM68.enemyHero.took2.notStunned.ta90MinionsOnly", "heroHp " + hp0 + "→" + osW.Health + " stun=" + osW.Has(KeywordTable.Stun) + " kw=" + osW.KwValue(KeywordTable.Stun) + " stunSig=" + stunSig + " hitSig=" + hitSig + "/" + hitAmt);
            Ok(prey.Health == 14 && !prey.Has(KeywordTable.Stun) && ally.Health == 2 && !ally.Has(KeywordTable.Stun), "edge.AM68.enemyHero.othersUntouched", "prey=" + prey.Health + " ally=" + ally.Health);
        }
        // ② AM66 → 敌方督军（默认合成 hero1 30 血）：−2 且眩晕（ta30 直返点定者）
        {
            string id = "AM66"; UnitState carrier; int cs;
            var ctx = CtxWithCarrier(pool, seed++, id, out carrier, out cs);
            var os = ctx.Players[1]; var osW = os.Warlord;
            var prey = PlaceReady(ctx, 1, 1, Get(pool, "TL30"));
            int es = SlotOf(ctx, 1, osW); int hp0 = osW.Health;
            bool sidesOk = RuleCore.AlternativeTargetSide(ctx, 0, cs, "duty") == 1 && RuleCore.AlternativeResolvedTargetSide(ctx, 0, cs, "duty", es) == 1 && RuleCore.CanPickAlternativeTarget(ctx, 0, cs, "duty", es) && RuleCore.CanPickAlternativeTarget(ctx, 0, cs, "duty", es, 1) && !RuleCore.CanPickAlternativeTarget(ctx, 0, cs, "duty", es, 0);
            Ok(sidesOk, "edge.AM66.pickSurface.heroSlotLegal.sideEnemy", "side=" + RuleCore.AlternativeTargetSide(ctx, 0, cs, "duty") + " heroSlot=" + es + " resolvedHero=" + RuleCore.AlternativeResolvedTargetSide(ctx, 0, cs, "duty", es));
            ctx.Signals.Clear(); ctx.Events.Clear(); ResetAll(); var old0 = SnapOld();
            int rc = RuleCore.UseAlternative(ctx, 0, cs, "duty", es); RuleCore.PumpActionQueues(ctx);
            int stunSig = 0, hitSig = 0, hitAmt = 0; foreach (var ev in ctx.Signals) { if (ev.Kind == EvtKind.StatusApplied && ev.CardId == KeywordTable.Stun) stunSig++; if (ev.Kind == EvtKind.Hit) { hitSig++; hitAmt += ev.Amount; } }
            Ok(rc == RuleCodes.OK && MExec == 1 && MSteps == 2 && MHits == 2 && OldSame(old0, SnapOld()), "edge.AM66.enemyHero.exec1.steps2.hits2", "rc=" + rc + " " + MineText());
            Ok(osW.Health == hp0 - 2 && osW.Has(KeywordTable.Stun) && osW.KwValue(KeywordTable.Stun) == 1 && stunSig == 1 && hitSig == 1 && hitAmt == 2,
                "edge.AM66.enemyHero.took2.stunned.ta30Chosen", "heroHp " + hp0 + "→" + osW.Health + " stun=" + osW.Has(KeywordTable.Stun) + " kw=" + osW.KwValue(KeywordTable.Stun) + " stunSig=" + stunSig + " hitSig=" + hitSig + "/" + hitAmt + " || " + SignalsText(ctx));
            Ok(prey.Health == 14 && !prey.Has(KeywordTable.Stun), "edge.AM66.enemyHero.otherEnemyUntouched", "prey=" + prey.Health);
        }
        // ③ 逐目标边界（两卡各跑）：armour2 / invuln / unstunnable / remnant / lethal BL1 / lethal AM4(2血)
        string[] modes = { "armour2", "invuln", "unstunnable", "remnant", "lethal1", "lethal2" };
        for (int c = 0; c < TakenIds.Length; c++)
            for (int m = 0; m < modes.Length; m++) { string id = TakenIds[c], mode = modes[m]; Try(delegate { BoundaryCase(pool, id, mode, seed++); }, "EDGE_" + id + "_" + mode); }
    }

    static void BoundaryCase(List<CardDef> pool, string id, string mode, int seed)
    {
        bool am68 = id == "AM68";
        UnitState carrier; int cs;
        var ctx = CtxWithCarrier(pool, seed, id, out carrier, out cs);
        var os = ctx.Players[1];
        UnitState prey;
        if (mode == "lethal1") prey = PlaceReady(ctx, 1, 1, Get(pool, "BL1"));
        else if (mode == "lethal2") prey = PlaceReady(ctx, 1, 1, Get(pool, "AM4"));
        else prey = PlaceReady(ctx, 1, 1, Get(pool, "TL30"));
        int hp0 = prey.Health;
        if (mode == "armour2") prey.AddKeyword(KeywordTable.Armour, 2);
        else if (mode == "invuln") prey.AddKeyword(ConditionEval.Invulnerable, 1);
        else if (mode == "unstunnable") prey.AddKeyword("unstunnable", 1);
        else if (mode == "remnant") prey.IsRemnant = true;
        ctx.Signals.Clear(); ctx.Events.Clear(); ResetAll(); var old0 = SnapOld();
        int rng0 = ctx.RandomNumbersIndex;
        int rc = RuleCore.UseAlternative(ctx, 0, cs, "duty", 1);
        RuleCore.PumpActionQueues(ctx);
        int rngD = ctx.RandomNumbersIndex - rng0;
        int stunSig = 0, hitSig = 0, hitAmt = 0; foreach (var ev in ctx.Signals) { if (ev.Kind == EvtKind.StatusApplied && ev.CardId == KeywordTable.Stun) stunSig++; if (ev.Kind == EvtKind.Hit) { hitSig++; hitAmt += ev.Amount; } }
        string name = id + ".edge." + mode;
        string d = "rc=" + rc + " hp " + hp0 + "→" + prey.Health + "/" + prey.MaxHealth + " alive=" + prey.IsAlive + " onBoard=" + ReferenceEquals(os.Board[1], prey) + " stun=" + prey.Has(KeywordTable.Stun) + " kw=" + prey.KwValue(KeywordTable.Stun) + " " + MineText() + " signs[hit=" + hitSig + " amt=" + hitAmt + " stunSig=" + stunSig + "] rngD=" + rngD;
        Ok(rc == RuleCodes.OK && MExec == 1 && MSteps == 2 && MDrift == 0 && OldSame(old0, SnapOld()) && rngD == 0, name + ".exec1.steps2.oldZero.rng0", d);
        if (mode == "armour2")
            Ok(prey.IsAlive && prey.Health == 13 && prey.Armor == 2 && prey.Has(KeywordTable.Stun) && MHits == 2 && hitSig == 1 && hitAmt == 1 && stunSig == 1, name + ".armour2.absorbs2to1.damage1.stillStunned", d);
        else if (mode == "invuln")
            Ok(prey.IsAlive && prey.Health == 14 && prey.Has(ConditionEval.Invulnerable) && prey.Has(KeywordTable.Stun) && MHits == 2 && hitSig == 1 && hitAmt == 0 && stunSig == 1, name + ".invulnerable.blocksDamage0.stunStillApplied", d);
        else if (mode == "unstunnable")
            Ok(prey.IsAlive && prey.Health == 12 && !prey.Has(KeywordTable.Stun) && prey.KwValue(KeywordTable.Stun) == 0 && MHits == 1 && hitSig == 1 && hitAmt == 2 && stunSig == 0, name + ".unstunnable.takes2.notStunned.hits1", d);
        else if (mode == "remnant")
        {
            if (am68)
                Ok(prey.IsAlive && prey.IsRemnant && prey.Health == 12 && !prey.Has(KeywordTable.Stun) && MHits == 1 && stunSig == 0, name + ".AM68.ta90ExcludesRemnant.takes2.notStunned.hits1", d);
            else
                // 实测判读：AM66 row1 ta30 直返点定者（根闸 includeRemnants=1 允许点残骸）→ 唯一原语 CtlStunOne 对在场残骸返回真并挂 stun；
                // 与设计稿「残骸晕 no-op」的猜想不同——以唯一原语实测为准（见报告 §4/§5 请主对话裁定）。
                Ok(prey.IsAlive && prey.IsRemnant && prey.Health == 12 && prey.Has(KeywordTable.Stun) && prey.KwValue(KeywordTable.Stun) == 1 && MHits == 2 && hitSig == 1 && hitAmt == 2 && stunSig == 1, name + ".AM66.ta30Chosen.CtlStunOneAppliedOnRemnant.takes2.stunned.hits2", d);
        }
        else // lethal1 / lethal2
            Ok(!prey.IsAlive && prey.Health <= 0 && !ReferenceEquals(os.Board[1], prey) && !prey.Has(KeywordTable.Stun) && MHits == 1 && hitSig == 1 && hitAmt == 2 && stunSig == 0 && hp0 - 2 <= 0,
                name + ".lethalOverkill.diesCleanup.notStunned.hits1(rawHurtOnly)", d + " hp0=" + hp0);
    }

    // ==================================================================
    //  ECON：duty 本局一次（关键词路 + truth API 两入口各自）；同回合再发被拒、跨回合仍拒、AddResetDuty 后可再发；RNGΔ=0
    // ==================================================================
    static void EconomyKeyword(List<CardDef> pool, string id, int seed)
    {
        UnitState carrier; int cs;
        var ctx = CtxWithCarrier(pool, seed, id, out carrier, out cs);
        var prey = PlaceReady(ctx, 1, 1, Get(pool, "TL30"));
        var prey2 = PlaceReady(ctx, 1, 2, Get(pool, "TL30"));
        ResetAll();
        int rng0 = ctx.RandomNumbersIndex;
        int rc1 = RuleCore.UseAlternative(ctx, 0, cs, "duty", 1); RuleCore.PumpActionQueues(ctx);
        int rngA = ctx.RandomNumbersIndex;
        Ok(rc1 == RuleCodes.OK && MExec == 1 && MSteps == 2 && MHits == 2 && prey.Health == 12 && prey.Has(KeywordTable.Stun) && rngA == rng0, id + ".econ.kw.firstUseOk.hp12.stun", "rc=" + rc1 + " " + MineText() + " prey=" + prey.Health + " rng " + rng0 + "→" + rngA);
        // 同回合立刻再发：行动已花（Exhausted）⇒ 拒；零新计数零新伤害
        int rc2 = RuleCore.UseAlternative(ctx, 0, cs, "duty", 2); RuleCore.PumpActionQueues(ctx);
        int can2 = RuleCore.CanUseAlternative(ctx, 0, cs, "duty");
        int apiCan2 = RuleCore.CanUseActiveAbility(ctx, 0, cs, 2); int apiUse2 = RuleCore.UseActiveAbility(ctx, 0, cs, 2);
        Ok(rc2 == RuleCodes.ErrExhausted && can2 == RuleCodes.ErrExhausted && apiCan2 == RuleCodes.ErrExhausted && apiUse2 == RuleCodes.ErrExhausted && MExec == 1 && MSteps == 2 && MHits == 2 && MAtt == 1 && prey2.Health == 14 && !prey2.Has(KeywordTable.Stun),
            id + ".econ.kw.sameTurnAgain.rejectedExhausted.noDoubleRun", "rc2=" + rc2 + " can=" + can2 + " apiCan=" + apiCan2 + " apiUse=" + apiUse2 + " " + MineText() + " prey2=" + prey2.Health);
        // 回合切换：Exhausted/UsedActiveAbilityThisTurn 复位，但 duty 的本局位不清 ⇒ ErrDutyUsed
        int prev = ctx.Turn; AdvanceToNextOwnTurn(ctx, 0, prev);
        bool refreshed = ctx.Active == 0 && ctx.Turn > prev && !carrier.Exhausted && carrier.ActiveAbilityUsed;
        int can3 = RuleCore.CanUseAlternative(ctx, 0, cs, "duty");
        int rc3 = RuleCore.UseAlternative(ctx, 0, cs, "duty", 2); RuleCore.PumpActionQueues(ctx);
        int apiCan3 = RuleCore.CanUseActiveAbility(ctx, 0, cs, 2); int apiUse3 = RuleCore.UseActiveAbility(ctx, 0, cs, 2);
        Ok(refreshed && can3 == RuleCodes.ErrDutyUsed && rc3 == RuleCodes.ErrDutyUsed && apiCan3 == RuleCodes.ErrDutyUsed && apiUse3 == RuleCodes.ErrDutyUsed && MExec == 1 && MSteps == 2 && MHits == 2 && MAtt == 1 && prey2.Health == 14 && !prey2.Has(KeywordTable.Stun),
            id + ".econ.kw.nextOwnTurn.refreshedButDutyUsedOncePerGame", "turn " + prev + "→" + ctx.Turn + " active=" + ctx.Active + " exh=" + carrier.Exhausted + " usedLifetime=" + carrier.ActiveAbilityUsed + " can=" + can3 + " rc=" + rc3 + " apiCan=" + apiCan3 + " apiUse=" + apiUse3 + " " + MineText() + " prey2=" + prey2.Health);
        // resetDuty（ca475 唯一原语 AddResetDuty → ResolveResetDuty）：只清 +0x4c ⇒ 可再发动一次
        bool enq = RuleCore.AddResetDuty(ctx, carrier, ActionPriority.Instant); RuleCore.PumpActionQueues(ctx);
        bool cleared = enq && !carrier.ActiveAbilityUsed;
        int rngB = ctx.RandomNumbersIndex;
        int can4 = RuleCore.CanUseAlternative(ctx, 0, cs, "duty");
        int rc4 = RuleCore.UseAlternative(ctx, 0, cs, "duty", 2); RuleCore.PumpActionQueues(ctx);
        int rngC = ctx.RandomNumbersIndex;
        Ok(cleared && can4 == RuleCodes.OK && rc4 == RuleCodes.OK && MExec == 2 && MSteps == 4 && MHits == 4 && MAtt == 2 && MDrift == 0 && rngC == rngB,
            id + ".econ.kw.afterResetDuty.canUseAgain.exec2.steps4.hits4", "enq=" + enq + " cleared=" + cleared + " can=" + can4 + " rc=" + rc4 + " " + MineText() + " rng " + rngB + "→" + rngC);
        Ok(prey2.Health == 12 && prey2.Has(KeywordTable.Stun) && prey.Health == 12 && carrier.Exhausted && carrier.ActiveAbilityUsed && carrier.DutyUsed, id + ".econ.kw.secondUse.dealt2.stunnedAgain.consumedAgain",
            "prey2=" + prey2.Health + " stun2=" + prey2.Has(KeywordTable.Stun) + " prey1=" + prey.Health + " exh=" + carrier.Exhausted + " used=" + carrier.ActiveAbilityUsed + " dutyUsed=" + carrier.DutyUsed);
        // 第二次后：同回合再拒；跨回合仍拒（本局位再次置位）
        int rc5 = RuleCore.UseAlternative(ctx, 0, cs, "duty", 1);
        int prev2 = ctx.Turn; AdvanceToNextOwnTurn(ctx, 0, prev2);
        int rc6 = RuleCore.UseAlternative(ctx, 0, cs, "duty", 1); RuleCore.PumpActionQueues(ctx);
        Ok(rc5 == RuleCodes.ErrExhausted && rc6 == RuleCodes.ErrDutyUsed && MExec == 2 && MSteps == 4 && MHits == 4 && prey.Health == 12, id + ".econ.kw.secondCycle.againOncePerReset", "rc5=" + rc5 + " rc6AfterNextTurn=" + rc6 + " " + MineText() + " prey=" + prey.Health);
    }

    static void EconomyApi(List<CardDef> pool, string id, int seed)
    {
        UnitState carrier; int cs;
        var ctx = CtxWithCarrier(pool, seed, id, out carrier, out cs);
        var prey = PlaceReady(ctx, 1, 1, Get(pool, "TL30"));
        var prey2 = PlaceReady(ctx, 1, 2, Get(pool, "TL30"));
        ResetAll(); var old0 = SnapOld();
        int rng0 = ctx.RandomNumbersIndex;
        int can0 = RuleCore.CanUseActiveAbility(ctx, 0, cs, 1);
        int rc1 = RuleCore.UseActiveAbility(ctx, 0, cs, 1); RuleCore.PumpActionQueues(ctx);
        int rngA = ctx.RandomNumbersIndex;
        Ok(can0 == RuleCodes.OK && rc1 == RuleCodes.OK && MExec == 1 && MSteps == 2 && MHits == 2 && MAtt == 1 && OldSame(old0, SnapOld()) && prey.Health == 12 && prey.Has(KeywordTable.Stun) && rngA == rng0,
            id + ".econ.api.firstUseOk.hp12.stun.rng0", "can=" + can0 + " rc=" + rc1 + " " + MineText() + " prey=" + prey.Health + " rng " + rng0 + "→" + rngA);
        Ok(carrier.Exhausted && carrier.AttacksThisTurn == 1 && carrier.ActiveAbilityUsed && carrier.UsedActiveAbilityThisTurn && carrier.LastAttackType == 4 && ctx.Players[0].Energy == 10,
            id + ".econ.api.actionEconomyFlags.zeroCost", "exh=" + carrier.Exhausted + " attacks=" + carrier.AttacksThisTurn + " used=" + carrier.ActiveAbilityUsed + " usedTurn=" + carrier.UsedActiveAbilityThisTurn + " lastAtkType=" + carrier.LastAttackType + " energy=" + ctx.Players[0].Energy);
        int apiCan2 = RuleCore.CanUseActiveAbility(ctx, 0, cs, 2); int apiUse2 = RuleCore.UseActiveAbility(ctx, 0, cs, 2);
        Ok(apiCan2 == RuleCodes.ErrExhausted && apiUse2 == RuleCodes.ErrExhausted && MExec == 1 && MSteps == 2 && MHits == 2 && prey2.Health == 14, id + ".econ.api.sameTurnAgain.rejectedExhausted", "can=" + apiCan2 + " use=" + apiUse2 + " " + MineText() + " prey2=" + prey2.Health);
        int prev = ctx.Turn; AdvanceToNextOwnTurn(ctx, 0, prev);
        int can3 = RuleCore.CanUseActiveAbility(ctx, 0, cs, 2); int rc3 = RuleCore.UseActiveAbility(ctx, 0, cs, 2); RuleCore.PumpActionQueues(ctx);
        Ok(ctx.Active == 0 && ctx.Turn > prev && !carrier.Exhausted && carrier.ActiveAbilityUsed && can3 == RuleCodes.ErrDutyUsed && rc3 == RuleCodes.ErrDutyUsed && MExec == 1 && MSteps == 2 && MHits == 2 && prey2.Health == 14,
            id + ".econ.api.nextOwnTurn.rejectedDutyUsed", "turn " + prev + "→" + ctx.Turn + " exh=" + carrier.Exhausted + " used=" + carrier.ActiveAbilityUsed + " can=" + can3 + " rc=" + rc3 + " " + MineText() + " prey2=" + prey2.Health);
        bool enq = RuleCore.AddResetDuty(ctx, carrier, ActionPriority.Instant); RuleCore.PumpActionQueues(ctx);
        bool readyAfterReset = !carrier.Exhausted;   // 复位后、第二次发动前的读数（发动后再读 Exhausted 会已置 true）
        int rngB = ctx.RandomNumbersIndex;
        int can4 = RuleCore.CanUseActiveAbility(ctx, 0, cs, 2);
        int rc4 = RuleCore.UseActiveAbility(ctx, 0, cs, 2); RuleCore.PumpActionQueues(ctx);
        int rngC = ctx.RandomNumbersIndex;
        Ok(enq && readyAfterReset && can4 == RuleCodes.OK && rc4 == RuleCodes.OK && MExec == 2 && MSteps == 4 && MHits == 4 && MAtt == 2 && MDrift == 0 && prey2.Health == 12 && prey2.Has(KeywordTable.Stun) && rngC == rngB,
            id + ".econ.api.afterResetDuty.canUseAgain.exec2.steps4.hits4", "enq=" + enq + " readyBefore=" + readyAfterReset + " can=" + can4 + " rc=" + rc4 + " " + MineText() + " prey2=" + prey2.Health + " rng " + rngB + "→" + rngC);
        int prev2 = ctx.Turn; AdvanceToNextOwnTurn(ctx, 0, prev2);
        int rc5 = RuleCore.UseActiveAbility(ctx, 0, cs, 1); RuleCore.PumpActionQueues(ctx);
        Ok(rc5 == RuleCodes.ErrDutyUsed && MExec == 2 && prey.Health == 12, id + ".econ.api.secondCycle.againOncePerReset", "rc5AfterNextTurn=" + rc5 + " " + MineText());
    }

    static void SectionEconomy(List<CardDef> pool)
    {
        for (int i = 0; i < TakenIds.Length; i++)
        {
            string id = TakenIds[i]; int sd = 57400 + i * 50;
            Try(delegate { EconomyKeyword(pool, id, sd); }, "ECON_KW_" + id);
            Try(delegate { EconomyApi(pool, id, sd + 11); }, "ECON_API_" + id);
        }
    }

    // ==================================================================
    //  NEG：非法目标 / 非自己回合 / Exhausted / Stun / 残骸 / jam / 隐藏 / 不在场 —— 两入口均拒且零计数零状态
    // ==================================================================
    static string CarrierFlags(UnitState c)
    {
        return "exh=" + c.Exhausted + " attacks=" + c.AttacksThisTurn + " used=" + c.ActiveAbilityUsed + " usedTurn=" + c.UsedActiveAbilityThisTurn + " dutyUsed=" + c.DutyUsed;
    }
    static bool CleanUnused(UnitState c) { return !c.Exhausted && c.AttacksThisTurn == 0 && !c.ActiveAbilityUsed && !c.UsedActiveAbilityThisTurn; }

    static void SectionNegatives(List<CardDef> pool)
    {
        int seed = 57500;
        for (int i = 0; i < TakenIds.Length; i++)
        {
            string id = TakenIds[i];
            // ---- A. 目标闸：缺目标 / 越界 / 己方友军 / 敌方空格（两入口同一 resolver，ErrTarget，零状态）----
            int[] badSlots = { -1, 99, 2, 3 };
            for (int b = 0; b < badSlots.Length; b++)
            {
                int bad = badSlots[b]; int sd = seed++;
                Try(delegate
                {
                    UnitState carrier; int cs;
                    var ctx = CtxWithCarrier(pool, sd, id, out carrier, out cs);
                    var prey = PlaceReady(ctx, 1, 1, Get(pool, "TL30"));
                    var ally = PlaceReady(ctx, 0, 2, Get(pool, "AM4"));   // 己方友军（敌方同号格为空 → 不可点）
                    ResetAll(); var old0 = SnapOld(); int rng0 = ctx.RandomNumbersIndex;
                    int rcK = RuleCore.UseAlternative(ctx, 0, cs, "duty", bad); RuleCore.PumpActionQueues(ctx);
                    int rcCanA = RuleCore.CanUseActiveAbility(ctx, 0, cs, bad);
                    int rcA = RuleCore.UseActiveAbility(ctx, 0, cs, bad); RuleCore.PumpActionQueues(ctx);
                    bool ok = rcK == RuleCodes.ErrTarget && rcCanA == RuleCodes.ErrTarget && rcA == RuleCodes.ErrTarget && MineZero() && OldSame(old0, SnapOld()) && CleanUnused(carrier) && prey.Health == 14 && !prey.Has(KeywordTable.Stun) && ally.Health == 2 && ctx.Players[0].Energy == 10 && ctx.RandomNumbersIndex == rng0;
                    Ok(ok, id + ".neg.badTargetSlot[" + bad + "].bothEntries.ErrTarget.zeroState", "kwRc=" + rcK + " apiCan=" + rcCanA + " apiRc=" + rcA + " " + MineText() + " prey=" + prey.Health + " ally=" + ally.Health + " " + CarrierFlags(carrier));
                }, "NEG_SLOT_" + id + "_" + bad);
            }
            // ---- B. 目标合法性结构闸：潜行 / ward 异侧候选 ⇒ ErrTarget；高亮接口同口径 ----
            string[] guards = { "stealth", "ward" };
            for (int g = 0; g < guards.Length; g++)
            {
                string guard = guards[g]; int sd = seed++;
                Try(delegate
                {
                    UnitState carrier; int cs;
                    var ctx = CtxWithCarrier(pool, sd, id, out carrier, out cs);
                    var prey = PlaceReady(ctx, 1, 1, Get(pool, "TL30"));
                    if (guard == "stealth") prey.AddKeyword(KeywordTable.Stealth, 1); else prey.AddKeyword(ConditionEval.Ward, 1);
                    bool pickBefore = RuleCore.CanPickAlternativeTarget(ctx, 0, cs, "duty", 1);
                    int resolvedBefore = RuleCore.AlternativeResolvedTargetSide(ctx, 0, cs, "duty", 1);
                    ResetAll(); var old0 = SnapOld();
                    int rcK = RuleCore.UseAlternative(ctx, 0, cs, "duty", 1); RuleCore.PumpActionQueues(ctx);
                    int rcCanA = RuleCore.CanUseActiveAbility(ctx, 0, cs, 1);
                    int rcA = RuleCore.UseActiveAbility(ctx, 0, cs, 1); RuleCore.PumpActionQueues(ctx);
                    bool ok = !pickBefore && resolvedBefore == -1 && rcK == RuleCodes.ErrTarget && rcCanA == RuleCodes.ErrTarget && rcA == RuleCodes.ErrTarget && MineZero() && OldSame(old0, SnapOld()) && CleanUnused(carrier) && prey.Health == 14 && !prey.Has(KeywordTable.Stun);
                    Ok(ok, id + ".neg." + guard + "Target.structGate.ErrTarget.bothEntries.zeroState", "pick=" + pickBefore + " resolvedSide=" + resolvedBefore + " kwRc=" + rcK + " apiCan=" + rcCanA + " apiRc=" + rcA + " " + MineText() + " prey=" + prey.Health + " " + CarrierFlags(carrier));
                }, "NEG_GUARD_" + id + "_" + guard);
            }
            // ---- C. 发动方状态闸（两入口同拒）----
            string[] gates = { "wrongTurn", "exhausted", "stunned", "remnant", "jamSuppressed", "hidden", "offBoard" };
            for (int g = 0; g < gates.Length; g++)
            {
                string gate = gates[g]; int sd = seed++;
                Try(delegate
                {
                    UnitState carrier; int cs;
                    var ctx = CtxWithCarrier(pool, sd, id, out carrier, out cs);
                    var prey = PlaceReady(ctx, 1, 1, Get(pool, "TL30"));
                    int expect;
                    if (gate == "wrongTurn") { RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx); expect = RuleCodes.ErrNotTurn; }
                    else if (gate == "exhausted") { carrier.Exhausted = true; expect = RuleCodes.ErrExhausted; }
                    else if (gate == "stunned") { carrier.AddKeyword(KeywordTable.Stun, 1); expect = RuleCodes.ErrStunned; }
                    else if (gate == "remnant") { carrier.IsRemnant = true; expect = RuleCodes.ErrNotUnit; }
                    else if (gate == "jamSuppressed") { carrier.ActiveAbilitySuppressed = true; expect = RuleCodes.ErrNoAbility; }
                    else if (gate == "hidden") { carrier.ActiveAbilityHidden = true; expect = RuleCodes.ErrNoAbility; }
                    else { ctx.Players[0].Board[cs] = null; expect = RuleCodes.ErrNotUnit; }
                    ResetAll(); var old0 = SnapOld(); int rng0 = ctx.RandomNumbersIndex;
                    int rcCanK = RuleCore.CanUseAlternative(ctx, 0, cs, "duty");
                    int rcK = RuleCore.UseAlternative(ctx, 0, cs, "duty", 1); RuleCore.PumpActionQueues(ctx);
                    // 夹具说明：手工置 Exhausted=true 后被拒绝的 UseAlternative（既有 BeginAction 作用域收尾）会把该字段清回 false —— 这是改动前就有的旧行为，
                    // 与本案无关；为独立验证 truth API 的 Exhausted 闸，这里重新置位后再调 CanUseActiveAbility/UseActiveAbility（两次拒绝都不得执行、不得置 ActiveAbilityUsed）。
                    if (gate == "exhausted") carrier.Exhausted = true;
                    int rcCanA = RuleCore.CanUseActiveAbility(ctx, 0, cs, 1);
                    int rcA = RuleCore.UseActiveAbility(ctx, 0, cs, 1); RuleCore.PumpActionQueues(ctx);
                    bool noLifetime = !carrier.ActiveAbilityUsed;
                    bool ok = rcCanK == expect && rcK == expect && rcCanA == expect && rcA == expect && MineZero() && OldSame(old0, SnapOld()) && noLifetime && CleanUnused(carrier) && prey.Health == 14 && !prey.Has(KeywordTable.Stun) && ctx.RandomNumbersIndex == rng0;
                    Ok(ok, id + ".neg.gate." + gate + ".bothEntries.rejected.zeroState", "want=" + expect + " canKw=" + rcCanK + " kw=" + rcK + " apiCan=" + rcCanA + " api=" + rcA + " " + MineText() + " prey=" + prey.Health + " " + CarrierFlags(carrier));
                }, "NEG_GATE_" + id + "_" + gate);
            }
            // ---- D. 合法目标侧查询（未发动）：duty 仅敌方，side=1；对手同号格合法 ----
            Try(delegate
            {
                UnitState carrier; int cs;
                var ctx = CtxWithCarrier(pool, seed++, id, out carrier, out cs);
                var prey = PlaceReady(ctx, 1, 1, Get(pool, "TL30"));
                int allySlot = 2; PlaceReady(ctx, 0, allySlot, Get(pool, "AM4"));
                bool ok = RuleCore.AlternativeTargetSide(ctx, 0, cs, "duty") == 1 && RuleCore.AlternativeResolvedTargetSide(ctx, 0, cs, "duty", 1) == 1 && RuleCore.CanPickAlternativeTarget(ctx, 0, cs, "duty", 1)
                    && RuleCore.CanPickAlternativeTarget(ctx, 0, cs, "duty", 1, 1) && !RuleCore.CanPickAlternativeTarget(ctx, 0, cs, "duty", 1, 0)
                    && !RuleCore.CanPickAlternativeTarget(ctx, 0, cs, "duty", allySlot) && RuleCore.AlternativeResolvedTargetSide(ctx, 0, cs, "duty", allySlot) == -1 && MineZero() && CleanUnused(carrier);
                Ok(ok, id + ".neg.pickQuery.enemySlotLegal.allySlotIllegal.zeroCounters", "side=" + RuleCore.AlternativeTargetSide(ctx, 0, cs, "duty") + " resolvedEnemy=" + RuleCore.AlternativeResolvedTargetSide(ctx, 0, cs, "duty", 1) + " resolvedAllySlot=" + RuleCore.AlternativeResolvedTargetSide(ctx, 0, cs, "duty", allySlot) + " " + MineText());
            }, "NEG_PICKQUERY_" + id);
        }
    }

    // ==================================================================
    //  DRIFT：改内存 truth 副本 → 整卡拒认回落旧路（形状不符静默零 Drift；值变但形状仍合 ⇒ 运行期投影 Drift+1 去重）零新计数/零新状态由旧路照常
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

    static string ReplaceNthInCard(string json, string id, string find, string replace, int nth)
    {
        if (string.IsNullOrEmpty(json) || string.IsNullOrEmpty(id) || string.IsNullOrEmpty(find) || nth < 1) return null;
        string key = "\"id\":\"" + id + "\"";
        int start = json.IndexOf(key, StringComparison.Ordinal);
        if (start < 0) return null;
        int end = json.IndexOf("{\"id\":\"", start + key.Length, StringComparison.Ordinal);
        if (end < 0) end = json.Length;
        int from = start, k = -1;
        for (int n = 0; n < nth; n++)
        {
            k = json.IndexOf(find, from, end - from, StringComparison.Ordinal);
            if (k < 0 || k + find.Length > end) return null;
            from = k + find.Length;
        }
        return json.Substring(0, k) + replace + json.Substring(k + find.Length);
    }

    static bool DriftScenario(List<CardDef> pool, string original, string id, string find, string replace, int nth, string label, int expectDrift, int seed, out string detail)
    {
        detail = "";
        string mutated = nth <= 1 ? ReplaceInCard(original, id, find, replace) : ReplaceNthInCard(original, id, find, replace, nth);
        if (string.IsNullOrEmpty(mutated) || mutated == original) { detail = "fixture mutation not applied: " + label + " find=" + find; return false; }
        try
        {
            bool installed = CardAbilitiesTruth.InstallFromJson(mutated);
            var card = Get(pool, id);
            ResetAll();
            bool owns = card != null && RuleCore.ActiveAtomOwnsCardForTest(card);
            bool ownsKw = card != null && RuleCore.ActiveAtomOwnsKeywordForTest(card, "duty");
            int d1 = MDrift;
            bool ownsAgain = card != null && RuleCore.ActiveAtomOwnsCardForTest(card);
            int d2 = MDrift;
            int aAfterQueries = MAtt, eAfterQueries = MExec;
            // 关键词真入口：owned=false ⇒ 走旧正文 ResolveOps（旧 desc：2 伤 + 晕）
            UnitState carrier; int cs;
            var ctx = CtxWithCarrier(pool, seed, id, out carrier, out cs);
            var prey = PlaceReady(ctx, 1, 1, Get(pool, "TL30"));
            ctx.Signals.Clear(); ctx.Events.Clear();
            ResetAll(); var old0 = SnapOld();
            int rc = RuleCore.UseAlternative(ctx, 0, cs, "duty", 1); RuleCore.PumpActionQueues(ctx);
            var old1 = SnapOld();
            bool mineZeroRun = MAtt == 0 && MExec == 0 && MSteps == 0 && MHits == 0 && MDrift == expectDrift;
            bool legacyOk = rc == RuleCodes.OK && prey.IsAlive && prey.Health == 12 && prey.Has(KeywordTable.Stun);
            bool legacyLogs = CountLog(ctx, "对 1 个目标造成 2 点伤害（共 2）") >= 1 && CountLog(ctx, "眩晕了 1 个单位") >= 1;
            bool noNewFrameLogs = CountLog(ctx, "原子引擎[ActiveAbility]·" + id + "：主动能力帧") == 0;
            bool ok = installed && card != null && !owns && !ownsKw && d1 == expectDrift && d2 == expectDrift && !ownsAgain && aAfterQueries == 0 && eAfterQueries == 0
                && mineZeroRun && OldSame(old0, old1) && legacyOk && legacyLogs && noNewFrameLogs;
            detail = "label=" + label + " installed=" + installed + " owns=" + owns + " ownsKw=" + ownsKw + " driftFirst=" + d1 + " driftAfterRepeatQuery=" + d2 + " wantDrift=" + expectDrift + " rc=" + rc + " legacyHp=" + (prey == null ? -99 : prey.Health) + " legacyStun=" + (prey != null && prey.Has(KeywordTable.Stun))
                + " legacyTextLogs=" + legacyLogs + " noNewFrameLogs=" + noNewFrameLogs + " mineRun=" + MineText() + " old{" + old1.Text() + "}";
            return ok;
        }
        finally { CardAbilitiesTruth.InstallFromJson(original); ResetAll(); }
    }

    static void SectionDrift(List<CardDef> pool, string original)
    {
        int seed = 57600;
        // ── A. 运行期投影漂移（truth 形状仍在封闭集内 ⇒ decode 通过；CardDef 运行期投影与 truth 不一致 ⇒ 自有 Drift+1 去重；回落旧路）──
        string dmg2 = "\"minDamage\":2,\"maxDamage\":2,\"damageType\":0,\"valueOptions\":0";
        string dmg3 = "\"minDamage\":3,\"maxDamage\":3,\"damageType\":0,\"valueOptions\":0";
        {
            string detail; bool ok = DriftScenario(pool, original, "AM68", dmg2, dmg3, 1, "AM68 row0 damage 2→3 (projection)", 1, seed++, out detail);
            Ok(ok, "DRIFT.proj.AM68.row0Damage2to3.decodeAcceptsOwnDrift1.fallbackLegacy", detail);
        }
        {
            string detail; bool ok = DriftScenario(pool, original, "AM68", dmg2, dmg3, 2, "AM68 row1 dormant damage 2→3 (projection)", 1, seed++, out detail);
            Ok(ok, "DRIFT.proj.AM68.row1DormantDamage2to3.decodeAcceptsOwnDrift1.fallbackLegacy", detail);
        }
        {
            string detail; bool ok = DriftScenario(pool, original, "AM66", "\"furtherMultiplier\":1", "\"furtherMultiplier\":0", 2, "AM66 row1 fm 1→0 (projection)", 1, seed++, out detail);
            Ok(ok, "DRIFT.proj.AM66.row1Fm1to0.decodeAcceptsOwnDrift1.fallbackLegacy", detail);
        }
        // ── B. 形状闸漂移（改 ca / 少行 / 改触发 hasActiveAbility / 根 criteria / 目标形状 / fm∉{0,1}）⇒ 静默 NotMine 零 Drift；旧路照常 ──
        {
            string detail; bool ok = DriftScenario(pool, original, "AM68", "\"chosenAbility\":10", "\"chosenAbility\":20", 1, "AM68 row0 ca 10→20", 0, seed++, out detail);
            Ok(ok, "DRIFT.shape.AM68.row0Ca10to20.silentNotMine0Drift.fallbackLegacy", detail);
        }
        {
            string detail; bool ok = DriftScenario(pool, original, "AM68",
                ",{\"chosenAbility\":130,\"targetCriteria\":{\"targetsAffected\":90,\"enemyUnits\":1,\"includeMinions\":1},\"damage\":{\"minDamage\":2,\"maxDamage\":2,\"damageType\":0,\"valueOptions\":0}}", "", 1, "AM68 drop row1 (2 rows→1)", 0, seed++, out detail);
            Ok(ok, "DRIFT.shape.AM68.dropRow1.oneRow.silentNotMine0Drift.fallbackLegacy", detail);
        }
        {
            string detail; bool ok = DriftScenario(pool, original, "AM68", "\"hasActiveAbility\":1", "\"hasActiveAbility\":0", 1, "AM68 hasActiveAbility 1→0", 0, seed++, out detail);
            Ok(ok, "DRIFT.shape.AM68.hasActiveAbility1to0.silentNotMine0Drift.fallbackLegacy", detail);
        }
        {
            string detail; bool ok = DriftScenario(pool, original, "AM68", "\"includeRemnants\":1", "\"includeRemnants\":0", 1, "AM68 root includeRemnants 1→0", 0, seed++, out detail);
            Ok(ok, "DRIFT.shape.AM68.rootIncludeRemnants1to0.silentNotMine0Drift.fallbackLegacy", detail);
        }
        {
            string detail; bool ok = DriftScenario(pool, original, "AM68", "\"targetsAffected\":90", "\"targetsAffected\":10", 1, "AM68 row1 ta90→ta10", 0, seed++, out detail);
            Ok(ok, "DRIFT.shape.AM68.row1Ta90toTa10.silentNotMine0Drift.fallbackLegacy", detail);
        }
        {
            string detail; bool ok = DriftScenario(pool, original, "AM66", "\"furtherMultiplier\":1", "\"furtherMultiplier\":2", 1, "AM66 row0 fm 1→2 (outside {0,1})", 0, seed++, out detail);
            Ok(ok, "DRIFT.shape.AM66.row0Fm1to2.silentNotMine0Drift.fallbackLegacy", detail);
        }
        {
            string detail; bool ok = DriftScenario(pool, original, "AM66", "\"targeted\":1", "\"targeted\":0", 1, "AM66 active targeted 1→0", 0, seed++, out detail);
            Ok(ok, "DRIFT.shape.AM66.activeTargeted1to0.silentNotMine0Drift.fallbackLegacy", detail);
        }
        Ok(MineZero() && RuleCore.ActiveAtomDriftRejectsForTest == 0, "DRIFT.afterRestore.countersClean", MineText());
    }

    // ==================================================================
    //  REG：旧 owner 真执行对照（ActiveDamage AM5 仍单 owner 吃 truth 1 伤；本帧 0 计数）；普通战术内核计数不被触碰
    // ==================================================================
    static void SectionReg(List<CardDef> pool)
    {
        var am5 = Get(pool, "AM5");
        Ok(am5 != null && RuleCore.StructuredActiveDamageOwnsCardForTest(am5) && RuleCore.StructuredActiveDamageOwnsKeywordForTest(am5, "duty") && !RuleCore.ActiveAtomOwnsCardForTest(am5) && !RuleCore.ActiveAtomOwnsKeywordForTest(am5, "duty"),
            "reg.AM5.oldActiveDamageStillOwns.notActiveFrame", "sad=" + (am5 != null && RuleCore.StructuredActiveDamageOwnsCardForTest(am5)));
        var ctx = FreshReady(pool, 57700, null, null);
        var carrier = PlaceReady(ctx, 0, 1, am5);
        var prey = PlaceReady(ctx, 1, 1, Get(pool, "TL30"));
        ResetAll(); var old0 = SnapOld(); int rng0 = ctx.RandomNumbersIndex;
        int rc = RuleCore.UseAlternative(ctx, 0, 1, "duty", 1); RuleCore.PumpActionQueues(ctx);
        var old1 = SnapOld();
        Ok(rc == RuleCodes.OK && old1.AD == old0.AD + 1 && MineZero() && old1.KRun == old0.KRun && old1.KSteps == old0.KSteps && old1.KHits == old0.KHits && old1.KDrift == old0.KDrift && old1.AExec == old0.AExec && old1.Pilot == old0.Pilot
            && prey.IsAlive && prey.Health == 13 && !prey.Has(KeywordTable.Stun) && ctx.RandomNumbersIndex == rng0 && carrier.Exhausted && carrier.ActiveAbilityUsed,
            "reg.AM5.realUseAlternative.oldActiveDamageExec1.truth1Dmg.mineZero", "rc=" + rc + " " + old1.Text() + " mine=" + MineText() + " prey=" + prey.Health + " rngΔ=" + (ctx.RandomNumbersIndex - rng0));
        ResetAll();
    }
}
