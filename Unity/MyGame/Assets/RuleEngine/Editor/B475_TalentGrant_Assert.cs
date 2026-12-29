// B475_TalentGrant_Assert.cs — 会话 475 · B10「天赋发放（Talent grant）」Editor 断言
//
// 范围：`Core/StructuredAbility_TalentGrant.cs`（专用结构化 owner）+ `RuleCore.SpawnTalents` 接线，覆盖台账 B10 **96 行 / 96 卡**
//   （hero 56 · unit 40；trigger46 位于 ability 0 的 87 行 / ability 1 的 9 行；94 行单候选 + BL23/BL36 两行三选一，92 张不同候选）。
//
// 真实入口：
//   · 逐行正例 96：直接调生产 `RuleCore.SpawnTalents(ctx, side)` 本体（经 `SpawnTalentsForTest` 可见性薄封装，异常只包一层调用帧，不改行为）；
//     载体用真卡池 CardDef：hero 行把它当 `NewBattle` 的督军（Board[WarlordSlot]），unit 行用真卡池 CardDef `PlaceReady` 上棋盘。
//     ⚠️ 不用整趟 `BeginTurn` 跑全部 96 行：51/96 张宿主另有第二个 ability（trigger 20/31/240/300/560/...），会在同一趟回合开始共触、
//       干扰「只多这一张天赋牌、别的手牌/对手一格不动」的精确读数。整趟 `RuleCore.BeginTurn` 的真实链接线另由 REG 的 AM1(hero)+ASH19(unit) 两条钉住。
//   · 满手/回合结束等边界：AM1、BL23 通过同一生产入口；ASH19 用整趟 `BeginTurn` + `EndTurn` 真时序。
//   · 漂移：只改 `cards_truth` 的内存副本（`CardAbilitiesTruth.InstallFromJson`），owner 必须 false；最后 finally 还原原始文本。
// 口径：实现级 · 本代理只跑 Roslyn 类型检查 + Python 静态自检，**未运行 Unity/Editor/Player/原版**；预期 TOTAL 以主对话实跑日志为准。
// 独立运行：Unity -batchmode -projectPath d:/4/Unity/MyGame -executeMethod B475_TalentGrant_Assert.Run -quit -logFile <日志>
using System;
using System.Collections.Generic;
using System.Linq;
using RuleEngine;
using UnityEngine;

public static class B475_TalentGrant_Assert
{
    const string Tag = "[B475TG]";
    public static int Pass { get; private set; }
    public static int Fail { get; private set; }
    public static int Gap { get; private set; }
    static readonly HashSet<string> Covered = new HashSet<string>(StringComparer.Ordinal);

    sealed class Row
    {
        public string Id;
        public int Ab;
        public string[] Cand;
    }

    // id, truth ability 下标, truth unitsToSummon 有序候选（机读自 cards_truth.json；selfcheck.py 逐行对账）
    static readonly string[][] RawRows =
    {
        new[] { "AM1", "0", "c06453b330af61745beb5fa567ba863e" },
        new[] { "AM15", "0", "3a52026b99bb56f40aa9dc130fc66f34" },
        new[] { "AM2", "0", "af98d423c7279a14c84c0d0382c53541" },
        new[] { "AM27", "0", "98cd4c021d615174aba88df6012219c4" },
        new[] { "AM3", "0", "cc11838649ff68a40b7d5d2b9fccd2bc" },
        new[] { "AM66", "0", "1ff4815a506d2f34e94ec2f50900d352" },
        new[] { "ASH1", "0", "09bcb1b3b8794c4429d82d4b2e68fa1f" },
        new[] { "ASH19", "0", "d3e99cb18b8cbba4081486f57f510f75" },
        new[] { "ASH2", "0", "1bfe0893592c9dd40bed8d68d5d2b516" },
        new[] { "ASH29", "0", "e59ac9e46f4ea804784e954c3b820e77" },
        new[] { "ASH3", "0", "9c3562ffa183ede41b1626d9c9dc1e2f" },
        new[] { "ASH34", "0", "33eabec155f628440a426a4ba480ec24" },
        new[] { "ASH74", "0", "851f73daf747eb642934a16429b391db" },
        new[] { "ASH76", "0", "dc7e575c0a328f446be1521c23ec850b" },
        new[] { "ASH79", "0", "67adbc7f7bce2bd4c8f6937fab3134e5" },
        new[] { "BL22", "0", "3f38d2e2c83df4b4c9052ef4a510cfbb" },
        new[] { "BL23", "0", "7bf8ce67fb6be4744ae44345a5b465fd", "453b0e8f88e094a17866a6979f389ef5", "141c5ed661a9e42bd9a793f0d2a1c682" },
        new[] { "BL34", "0", "97e959444b53f424ea4285e2ca02c7e6" },
        new[] { "BL35", "0", "61046837c330b48978b4af5201230b6e" },
        new[] { "BL36", "0", "7bf8ce67fb6be4744ae44345a5b465fd", "453b0e8f88e094a17866a6979f389ef5", "141c5ed661a9e42bd9a793f0d2a1c682" },
        new[] { "BL65", "0", "9176318eaf469354e858f51af2333aa3" },
        new[] { "BL67", "1", "36892cd906b0e5e4c9bbbe249db009b8" },
        new[] { "DA1", "1", "dd535f7a54bcf6241b24ca6d0e81bbb4" },
        new[] { "DA2", "1", "9e0eecf8cb9a8df49bf18cc5d9051109" },
        new[] { "DA3", "1", "4cdc1b5f965f99945b685bca7660e9fa" },
        new[] { "DA31", "0", "a84a5b49f0ca9144585058db6987c2a0" },
        new[] { "DA36", "1", "7c45a641ec845994097d185af58715f6" },
        new[] { "DA75", "1", "38871853fabb5244d8148766829230cd" },
        new[] { "EC55", "0", "6ed51d59b9f8ea24ab0dc7ceaef7956c" },
        new[] { "EC56", "0", "b9665eadf1207ff49bcf0a730b0b7f9d" },
        new[] { "EC57", "0", "2621d4280735baf4c952e6afea8d0686" },
        new[] { "GOF18", "1", "b4d6d186eb95a3f468013c5be649ee3b" },
        new[] { "GOF21", "0", "9dcbe3d0c04b02f4fbb19974ae0e37b2" },
        new[] { "GOF23", "0", "6ba4b132d24528844a86304f8ce67833" },
        new[] { "GOF27", "0", "8425b809e9e64e24f9035f709f5aaee4" },
        new[] { "GOF28", "0", "3ebb159036778d14ebd1c48451aa6ca0" },
        new[] { "GOF29", "0", "20d0f4451f16fc441836a02f99bf77da" },
        new[] { "GOF75", "0", "6899b199f5e36144ebbdd7ed9d9e7afe" },
        new[] { "GOF76", "0", "64a657fc5ed5bbb4fa7b585cf29c1e95" },
        new[] { "GOF77", "0", "84d4d192e0f57a34a90ac0f6172c3358" },
        new[] { "GOF87", "0", "d19e8b68aaa9a884781d06697ad237a6" },
        new[] { "GOF92", "1", "e3d67d86f73f7564eb0bf886ec848af6" },
        new[] { "GOF94", "0", "8f35df0536e4f7e4d86f3885e2597404" },
        new[] { "GSC1", "0", "d01a5ba5865ded4418194ea50e333b21" },
        new[] { "GSC10", "0", "4959cd9e99597f74ca9af0bd65ae6307" },
        new[] { "GSC2", "0", "fd67b47572987b84cb2990ea1ecfe982" },
        new[] { "GSC21", "0", "e9952f50921d2844a94d39ce883430f4" },
        new[] { "GSC3", "0", "7831725387c8a774dbdf5b6492d928e0" },
        new[] { "GSC37", "0", "f45dd53721b645b4ab45d334edb986af" },
        new[] { "GSC66", "0", "c433e3dde4952cc448220908226127ae" },
        new[] { "SAU19", "0", "27a4b748a7bf358499f038aa09895ead" },
        new[] { "SAU20", "0", "27a4b748a7bf358499f038aa09895ead" },
        new[] { "SAU24", "0", "27a4b748a7bf358499f038aa09895ead" },
        new[] { "SAU28", "1", "27a4b748a7bf358499f038aa09895ead" },
        new[] { "SAU29", "0", "65b2be828179515458a282cf1b027182" },
        new[] { "SAU34", "0", "eb17cd22c6a5d7941a7456838d927ab1" },
        new[] { "SAU35", "0", "30007162b68992e41a422f2061705b65" },
        new[] { "SAU36", "0", "d8a14171b08b54144ba9dbf324b0a042" },
        new[] { "SAU37", "0", "cbabeb234380634479feab1a1b4c733a" },
        new[] { "SAU66", "0", "461354d98aa5e3142afa4eb4922e5456" },
        new[] { "SOR1", "0", "8901e35c5de30eb48804da6651cfb132" },
        new[] { "SOR16", "0", "4d348cff71208c24d8e39252d913ff9d" },
        new[] { "SOR2", "0", "65cfec7d2bc719040b3b4b88622931b2" },
        new[] { "SOR3", "0", "f104d4c21abe84546abc9365d9eda8dd" },
        new[] { "SOR65", "0", "e01f4d54e8a474d96b5a1167cc28eebf" },
        new[] { "SOR9", "0", "4d348cff71208c24d8e39252d913ff9d" },
        new[] { "SW1", "0", "b3dce3f10cc118541910156ec8da1d9b" },
        new[] { "SW2", "0", "a51adc8f5c311584385c3117cfd919e9" },
        new[] { "SW3", "0", "e3b5735d801fcbd49aa8d3975a5b0c31" },
        new[] { "TAU1", "0", "9f75a6fe11922eb409ffbad4ecdeb405" },
        new[] { "TAU12", "0", "f279c5cf1c3e16e4db6b9df4d941ad11" },
        new[] { "TAU19", "0", "f2b80d575cbf8f64597b991022beaf35" },
        new[] { "TAU2", "0", "f8260229254a09746af6d9ff7a9b0b54" },
        new[] { "TAU21", "0", "1688c6146abb1e04f98e540b4cbbabd7" },
        new[] { "TAU3", "0", "c4f5c920744030c4e84428dc5a0f1bf2" },
        new[] { "TAU32", "0", "f2b80d575cbf8f64597b991022beaf35" },
        new[] { "TAU36", "0", "684196db974ab254090f39ef6e89868c" },
        new[] { "TAU38", "0", "507f79fa60945d04e93fe806aca912b7" },
        new[] { "TAU65", "0", "b3735ef3d1408d544b0947e31f898e20" },
        new[] { "TL23", "0", "c0ddba6cc45944f46a65f4fd93bcc0a5" },
        new[] { "TL25", "0", "a58e05916eb5e994daa0349cbe237001" },
        new[] { "TL34", "0", "cbc9d98e39cc7fb4fa6f94c7e69bda18" },
        new[] { "TL35", "0", "5b5425f6e2848b449807bd1643d0d936" },
        new[] { "TL36", "0", "760bd3afde513774d96d6492f995fd37" },
        new[] { "TL68", "0", "468db99b4b10d0745bab346df37d3fb2" },
        new[] { "TL74", "0", "8f2da557fe484ee4bbf427c13eccd4cb" },
        new[] { "UM100", "0", "8482077f309b08943b190f18b5874871" },
        new[] { "UM12", "0", "d94f91051ecfe014f97577ff573571aa" },
        new[] { "UM29", "0", "0544047df88d2ba4cad9c17ff080c0eb" },
        new[] { "UM46", "0", "dcbd28525888ce54aaa93a47ba4de1e6" },
        new[] { "UM47", "0", "9238c27730a0c424288d46ed0f4a742c" },
        new[] { "UM48", "0", "f923701f207d23a4f81d6ff5891b4a0c" },
        new[] { "UM65", "0", "315d9f293e4f56d4f813584b43f0511c" },
        new[] { "UM76", "0", "cc1400347b15ee3449bc18bbdb9ddec9" },
        new[] { "UM87", "0", "40667e346ae58a84dbda1033dff70ccb" },
        new[] { "UM88", "0", "4de4fcfb5d7e0554a88b9f419a2cd7c2" },
    };

    static Row[] _rows;
    static Row[] Rows
    {
        get
        {
            if (_rows != null) return _rows;
            var list = new List<Row>();
            foreach (var r in RawRows)
            {
                var cand = new string[r.Length - 2];
                for (int i = 2; i < r.Length; i++) cand[i - 2] = r[i];
                list.Add(new Row { Id = r[0], Ab = int.Parse(r[1]), Cand = cand });
            }
            _rows = list.ToArray();
            return _rows;
        }
    }

    static readonly string[] AllKeywords = { "rally", "strike", "slay", "codex", "cruelty", "stimulation", "uprising", "mob", "teleport", "artifice", "regiment", "backlash", "whileinplay", "whileinplayvariable", "duty", "ambush", "talent", "ephemeral", "waystone", "stealth" };
    static readonly int[] AllTriggers = { 0, 20, 30, 31, 40, 41, 46, 50, 60, 80, 81, 90, 120, 145, 160, 190, 200, 230, 240, 290, 291, 300, 301, 410, 490, 500, 560, 570, 580, 600, 605, 647, 655, 670, 680, 690, 710, 715, 720, 726 };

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

    static bool SeqEq(string[] a, string[] b)
    {
        if (a == null || b == null) return a == b;
        if (a.Length != b.Length) return false;
        for (int i = 0; i < a.Length; i++) if (!string.Equals(a[i], b[i], StringComparison.Ordinal)) return false;
        return true;
    }

    static string J(string[] a) { return a == null ? "null" : string.Join(",", a); }

    // ---- 计数（纯观察，不参与规则）----
    static void ResetCounters()   // 只重置本波
    {
        RuleCore.ResetStructuredTalentGrantForTest();
        RuleCore.ResetStructuredPilotForTest();
        RuleCore.ResetStructuredDamageHealForTest();      // 一并复位旧 DH / Wave3 / Wave4
        RuleCore.ResetStructuredStatCostBuffForTest();
        RuleCore.ResetStructuredDrawDeckForTest();
        RuleCore.ResetStructuredDoOnlyVfxForTest();
    }
    static int TgExec { get { return RuleCore.StructuredTalentGrantExecutionsForTest; } }
    static int PilotExec { get { return RuleCore.StructuredPilotExecutionsForTest; } }
    static int DhExec { get { return RuleCore.StructuredDamageHealExecutionsForTest; } }
    static int W3Exec { get { return RuleCore.StructuredDamageHealWave3ExecutionsForTest; } }
    static int W4Exec { get { return RuleCore.StructuredDamageHealWave4ExecutionsForTest; } }
    static int ScbExec { get { return RuleCore.StructuredStatCostBuffExecutionsForTest; } }
    static int DrawExec { get { return RuleCore.StructuredDrawDeckExecutionsForTest; } }
    static int VfxExec { get { return RuleCore.StructuredDoOnlyVfxExecutionsForTest; } }
    static bool OthersZero() { return PilotExec == 0 && DhExec == 0 && W3Exec == 0 && W4Exec == 0 && ScbExec == 0 && DrawExec == 0 && VfxExec == 0; }
    static string Counters() { return "tg=" + TgExec + " pilot=" + PilotExec + " dh=" + DhExec + " w3=" + W3Exec + " w4=" + W4Exec + " scb=" + ScbExec + " draw=" + DrawExec + " vfx=" + VfxExec; }

    // ---- 夹具 ----
    static CardDef SynthHero(string id) { return new CardDef(id, id, "hero", "", null, "Test", 0, 2, 30, 0); }
    static CardDef Plain(string id, string type, string desc) { return new CardDef(id, id, type, desc ?? "", "common", "Test", 1, 0, 5, 0); }

    static BattleContext FreshCtx(List<CardDef> pool, int seed, CardDef hero0 = null, CardDef hero1 = null)
    {
        var d0 = new List<CardDef> { hero0 ?? SynthHero("B475_HERO0") };
        var d1 = new List<CardDef> { hero1 ?? SynthHero("B475_HERO1") };
        var ctx = RuleCore.NewBattle(d0, d1, seed: seed, shuffle: false, cardPool: pool);
        RuleCore.PumpActionQueues(ctx);
        for (int p = 0; p < 2; p++)
        {
            ctx.Players[p].Hand.Clear(); ctx.Players[p].Deck.Clear(); ctx.Players[p].Discard.Clear();
            ctx.Players[p].Energy = 10; ctx.Players[p].MaxEnergy = 10;
        }
        ctx.Removed.Clear(); ctx.Signals.Clear(); ctx.Events.Clear();
        ctx.Active = 0;
        ctx.RandomNumbersIndex = 0;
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

    static CardInstance PutSentinel(BattleContext ctx, int p)
    {
        var s = ctx.NewInstance(Plain("B475_SENTINEL_P" + p, "unit", ""));
        ctx.Players[p].Hand.Add(s);
        return s;
    }

    static int TalentSignalCount(BattleContext ctx, string cardNameOrNull = null)
    {
        int n = 0;
        if (ctx == null || ctx.Signals == null) return 0;
        for (int i = 0; i < ctx.Signals.Count; i++)
        {
            var e = ctx.Signals[i];
            if (e == null || e.Kind != EvtKind.Trigger) continue;
            if (e.Keyword != "Talent" && !(e.Keyword != null && e.Keyword.StartsWith("Talent#", StringComparison.Ordinal))) continue;
            if (cardNameOrNull != null && e.CardId != cardNameOrNull) continue;
            n++;
        }
        return n;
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
            for (int i = 0; i < Rows.Length; i++) { int k = i; Try(delegate { PositiveRow(pool, Rows[k], k); }, "POS_" + Rows[k].Id); }
            Try(delegate { SectionBoundaries(pool); }, "EDGE");
            Try(delegate { SectionDrift(pool, originalTruth); }, "DRIFT");
            Try(delegate { SectionRegression(pool); }, "REG");
        }
        catch (Exception e)
        {
            Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
        }
        finally
        {
            if (!string.IsNullOrEmpty(originalTruth)) { try { CardAbilitiesTruth.InstallFromJson(originalTruth); } catch { } }
            int missing = 0;
            foreach (var r in Rows) if (!Covered.Contains(r.Id)) { missing++; Debug.LogError(Tag + " GAP " + r.Id + " | 逐行正例未走到"); }
            Gap = missing;
            ResetCounters();
            Debug.Log(Tag + " TOTAL pass=" + Pass + " fail=" + Fail + " gap=" + Gap);
        }
    }

    // ==================================================================
    //  DATA：白名单 / live truth / engine / talent 表 / owner 判定（只查不执行）
    // ==================================================================
    static bool CritNeutral(CardAbilitiesTruth.CriteriaDto c)
    {
        if (c == null) return true;
        if ((c.filterSpecificCards != null && c.filterSpecificCards.Length > 0) || (c.excludeEnchantments != null && c.excludeEnchantments.Length > 0)) return false;
        return c.targetsAffected == 0 && c.friendlyUnits == 0 && c.enemyUnits == 0 && c.includeHero == 0 && c.includeMinions == 0
            && c.includeSpells == 0 && c.includeWhispers == 0 && c.includeWeapons == 0 && c.includeRemnants == 0 && c.includeHeroParts == 0
            && c.includeSelf == 0 && c.excludeNotSelf == 0 && c.excludeSimilarCards == 0 && c.excludeTargetted == 0 && c.excludeFriendlyHero == 0
            && c.excludeEnemyHero == 0 && c.chosenArmy == 0 && c.armyFilter == 0 && c.keywordFilter == 0 && c.excludeRace == 0
            && c.traitsFilter == 0 && c.conditionsFilter == 0 && c.excludeTrait == 0 && c.excludeCondition == 0 && c.maxTargets == 0
            && c.targetSelectMethod == 0 && c.attackFilter == 0 && c.attackFilterOption == 0 && c.currentHealthFilter == 0 && c.currentHealthFilterOption == 0
            && c.manaCostFilter == 0 && c.manaCostFilterOption == 0 && c.rarityFilter == 0 && c.rarityFilterOption == 0 && c.spellType == 0
            && c.selectFromChooseResolution == 0;
    }
    static bool DmgNeutral(CardAbilitiesTruth.DamageDto d) { return d == null || (d.valueOptions == 0 && d.minDamage == 0 && d.maxDamage == 0 && d.damageType == 0); }
    static bool HealNeutral(CardAbilitiesTruth.HealDto h) { return h == null || (h.valueOptions == 0 && h.minValue == 0 && h.maxValue == 0); }
    static bool BuffNeutral(CardAbilitiesTruth.BuffDto b)
    {
        if (b == null) return true;
        return b.triggerEnchantAnim == 0 && b.extrinsic == 0 && b.extrinsicVariable == 0 && b.untilEndOfTurn == 0 && b.untilPlayerTurnStart == 0
            && b.untilEnemyTurnStart == 0 && b.untilFollowingPlayerTurnStart == 0 && b.untilNextAttack == 0 && b.buffType == 0 && b.trait == 0 && b.traitValue == 0
            && b.newRace == 0 && b.meleeAttackChange == 0 && b.meleeAttackValueOptions == 0 && b.rangeAttackChange == 0 && b.rangeAttackValueOptions == 0
            && b.armourChange == 0 && b.armourValueOptions == 0 && b.healthChange == 0 && b.healthValueOptions == 0 && b.costChange == 0 && b.costValueOptions == 0
            && b.randomValueChange == 0 && b.permanentBuff == 0 && b.doNotStack == 0 && b.markOfChaosType == 0 && b.daemonHostType == 0 && b.mutationType == 0
            && string.IsNullOrEmpty(b.effectName) && string.IsNullOrEmpty(b.effectText)
            && (b.enchantment == null || (b.enchantment.m_FileID == 0 && b.enchantment.m_PathID == 0));
    }
    static bool HandBuffNeutral(CardAbilitiesTruth.HandBuffDto h)
    {
        return h == null || (h.playersAffected == 0 && h.limitedUses == 0 && h.numberOfUses == 0 && CritNeutral(h.targetCriteria) && BuffNeutral(h.cardEffect));
    }
    static bool ManaNeutral(CardAbilitiesTruth.ManaBuffDto m)
    {
        return m == null || (m.manaAmount == 0 && m.friendlyPlayer == 0 && m.enemyPlayer == 0 && m.createMana == 0 && m.refillMana == 0 && m.untilEndOfTurn == 0
            && m.psychicMana == 0 && m.plasmaMana == 0 && m.spiritStoneMana == 0 && m.faithMana == 0 && m.questPoints == 0);
    }

    static void SectionData(List<CardDef> pool, string originalTruth)
    {
        Ok(RuleCore.StructuredTalentGrantCountForTest == Rows.Length && Rows.Length == 96, "data.owner.count.96", "runtime=" + RuleCore.StructuredTalentGrantCountForTest + " matrix=" + Rows.Length);
        var ids = RuleCore.StructuredTalentGrantIdsForTest();
        bool same = ids != null && ids.Length == Rows.Length && ids.Distinct(StringComparer.Ordinal).Count() == ids.Length;
        if (same) foreach (var r in Rows) same &= ids.Contains(r.Id);
        Ok(same, "data.owner.idsMatchMatrix.unique96", "n=" + (ids == null ? -1 : ids.Length));
        Ok(originalTruth.Contains("\"id\":\"AM1\"") && originalTruth.Contains("\"id\":\"UM88\""), "data.rawTruth.containsWhitelistIds", "AM1/UM88 present in raw text");
        Ok(TalentCardData.TableCards >= 96, "data.talentTable.loaded", "TableCards=" + TalentCardData.TableCards + " (json entries=96; hidden may add)");

        int heroN = 0, unitN = 0, ab0 = 0, ab1 = 0, single = 0, triple = 0;
        var distinctCand = new HashSet<string>(StringComparer.Ordinal);
        foreach (var r in Rows)
        {
            var c = Get(pool, r.Id);
            if (c != null && c.Type == "hero") heroN++; else if (c != null && c.Type == "unit") unitN++;
            if (r.Ab == 0) ab0++; else if (r.Ab == 1) ab1++;
            if (r.Cand.Length == 1) single++; else if (r.Cand.Length == 3) triple++;
            foreach (var x in r.Cand) distinctCand.Add(x);
        }
        Ok(heroN == 56 && unitN == 40, "data.familyCounts.hero56.unit40", "hero=" + heroN + " unit=" + unitN);
        Ok(ab0 == 87 && ab1 == 9, "data.abilityIndex.ab0_87.ab1_9", "ab0=" + ab0 + " ab1=" + ab1);
        Ok(single == 94 && triple == 2 && distinctCand.Count == 92, "data.candidates.single94.triple2.distinct92", "single=" + single + " triple=" + triple + " distinct=" + distinctCand.Count);

        int idx = 0;
        foreach (var r in Rows)
        {
            idx++;
            var card = Get(pool, r.Id);
            var tc = CardAbilitiesTruth.Find(r.Id);
            // ---- ① live truth 原始形状 ----
            bool truthOk = false; string got = "missing";
            try
            {
                if (tc != null && tc.abilities != null)
                {
                    int hit = -1, cnt = 0;
                    for (int i = 0; i < tc.abilities.Length; i++)
                        if (tc.abilities[i] != null && tc.abilities[i].trigger == 46) { cnt++; if (hit < 0) hit = i; }
                    if (cnt == 1 && hit == r.Ab && tc.abilities[r.Ab] != null)
                    {
                        var ab = tc.abilities[hit]; var lg = ab.logic != null && ab.logic.Length == 1 ? ab.logic[0] : null; var sm = lg != null ? lg.summon : null;
                        bool abOk = ab.trigger == 46 && ab.triggerValue == 0 && ab.priority == 0 && ab.abilityContext == 0 && ab.randomAbilityChoice == 0
                                    && CritNeutral(ab.actingCardCriteria) && CritNeutral(ab.targetCriteria) && CritNeutral(ab.boardCriteria) && CritNeutral(ab.multiCountCriteria);
                        bool lgOk = lg != null && lg.chosenAbility == 100 && lg.playersAffected == 0 && lg.furtherMultiplier == 0 && lg.chanceOfHappening == 0 && lg.checkIfCasterInPlay == 0
                                    && CritNeutral(lg.targetCriteria) && CritNeutral(lg.multiplier) && DmgNeutral(lg.damage) && HealNeutral(lg.heal) && BuffNeutral(lg.buff)
                                    && HandBuffNeutral(lg.handBuff) && ManaNeutral(lg.manaBuff);
                        bool smOk = sm != null && sm.isForEnemy == 0 && sm.createAtPos == 0 && sm.moveToPos == 0 && sm.summonAllTargets == 0 && sm.chooseCardInPlay == 0
                                    && sm.keepEffects == 0 && sm.shouldRemoveFromCemetery == 0 && SeqEq(sm.unitsToSummon, r.Cand);
                        bool candOk = true;
                        foreach (var cid in r.Cand) { var cd = Get(pool, cid); candOk &= cd != null && cd.Type == "tactic" && cd.HasTrait("ephemeral"); }
                        truthOk = abOk && lgOk && smOk && candOk;
                        got = "nAb=" + tc.abilities.Length + " trigger46#" + hit + "(" + cnt + ") abOk=" + abOk + " lgOk=" + lgOk + " smOk=" + smOk + " candOk=" + candOk
                              + " ca=" + (lg == null ? -9 : lg.chosenAbility) + " pa=" + (lg == null ? -9 : lg.playersAffected) + " fm=" + (lg == null ? -9 : lg.furtherMultiplier)
                              + " unitsToSummon=[" + (sm == null ? "null" : J(sm.unitsToSummon)) + "]";
                    }
                    else got = "trigger46 count=" + cnt + " firstIdx=" + hit + " ledgerAb=" + r.Ab;
                }
            }
            catch (Exception e) { got = "exception " + e.GetType().Name + ": " + e.Message; }
            Ok(card != null && tc != null && truthOk, "data.truth." + r.Id, got);

            // ---- ② engine CardDef / talent_cards.json 与 truth 一致 ----
            bool engOk = false; string eg = "missing";
            try
            {
                if (card != null)
                {
                    var rows = card.TriggerAbilityRowsOf(46);
                    bool rowsOk = rows != null && rows.Length == 1 && rows[0] != null && rows[0].Ab == r.Ab && rows[0].Lg == 0 && rows[0].Ca == 100 && rows[0].Trigger == 46;
                    var sm = card.AbilitySummonAt(r.Ab, 0);
                    bool smOk = sm != null && SeqEq(sm.UnitsToSummon, r.Cand) && sm.CreateAtPos == 0 && sm.MoveToPos == 0 && sm.SummonAllTargets == 0
                                && sm.ChooseCardInPlay == 0 && sm.KeepEffects == 0 && sm.ShouldRemoveFromCemetery == 0 && sm.IsForEnemy == 0;
                    bool traitOk = card.HasTrait("talent");
                    var tids = TalentCardData.Get(r.Id);
                    bool tableOk = SeqEq(tids, r.Cand);
                    engOk = rowsOk && smOk && traitOk && tableOk;
                    eg = "type=" + card.Type + " traitTalent=" + traitOk + " rowsOk=" + rowsOk + " summonOk=" + smOk + " talentTableEq=" + tableOk
                         + " engineIds=[" + (sm == null ? "null" : J(sm.UnitsToSummon)) + "] talentTable=[" + J(tids) + "]";
                }
            }
            catch (Exception e) { eg = "exception " + e.GetType().Name + ": " + e.Message; }
            Ok(card != null && engOk, "data.engine." + r.Id, eg);

            // ---- ③ owner 判定：只认 trigger46；与其它波不抢同一通道 ----
            bool ownerOk = false; string og = "missing";
            try
            {
                if (card != null)
                {
                    bool listed = RuleCore.StructuredTalentGrantIsWhitelistedForTest(r.Id);
                    bool owns = RuleCore.StructuredTalentGrantOwnsForTest(card);
                    bool trigOnly = true; string badTrig = "";
                    foreach (int n in AllTriggers)
                    {
                        bool o = RuleCore.StructuredTalentGrantOwnsTriggerForTest(card, n);
                        if (o != (n == 46)) { trigOnly = false; badTrig += " " + n + "=" + o; }
                    }
                    var row46 = card.TriggerAbilityRowsOf(46);
                    bool others = RuleCore.StructuredPilotOwnsTriggerForTest(card, 46) || RuleCore.StructuredDamageHealOwnsTriggerForTest(card, 46)
                                  || RuleCore.StructuredStatCostBuffOwnsTriggerForTest(card, 46) || RuleCore.StructuredDrawDeckOwnsTacticForTest(card)
                                  || RuleCore.StructuredDrawDeckOwnsKeywordForTest(card, "talent")
                                  || (row46 != null && row46.Length > 0 && RuleCore.StructuredDoOnlyVfxOwnsRowForTest(card, row46[0]));
                    bool oldKwTalent = false;
                    foreach (var k in AllKeywords)
                        oldKwTalent |= RuleCore.StructuredPilotOwnsKeywordForTest(card, k) && string.Equals(k, "talent", StringComparison.Ordinal);
                    bool candSnapEq = SeqEq(RuleCore.StructuredTalentGrantCandidatesForTest(r.Id), r.Cand) && RuleCore.StructuredTalentGrantAbilityIndexForTest(r.Id) == r.Ab;
                    ownerOk = listed && owns && RuleCore.StructuredTalentGrantOwnsTriggerForTest(card, 46) && trigOnly && !others && !oldKwTalent && candSnapEq;
                    og = "listed=" + listed + " owns=" + owns + " trigOnly46=" + trigOnly + (badTrig == "" ? "" : " bad{" + badTrig + "}") + " othersAt46=" + others
                         + " oldPilotKwTalent=" + oldKwTalent + " snapshotEq=" + candSnapEq + " ab=" + RuleCore.StructuredTalentGrantAbilityIndexForTest(r.Id);
                }
            }
            catch (Exception e) { og = "exception " + e.GetType().Name + ": " + e.Message; }
            Ok(card != null && ownerOk, "data.owner." + r.Id + ".trigger46.onlyThisOwner", og);
        }
        Ok(TgExec == 0 && OthersZero(), "data.ownershipChecks.didNotExecute", Counters());
    }

    // ==================================================================
    //  逐行正例：96 行每行一条 PASS（BL23/BL36 内含 3 个 RNG 分支逐一断言）
    // ==================================================================
    static bool VerifySingleGrant(List<CardDef> pool, BattleContext ctx, Row r, string expectedId, CardInstance sentOwn, CardInstance sentOpp,
                                  string carrierName, int ownBefore, int oppBefore, int rngBefore, out string detail)
    {
        var ps = ctx.Players[0]; var os = ctx.Players[1];
        detail = "";
        if (ps.Hand.Count != ownBefore + 1)
        {
            detail = "handCount=" + ps.Hand.Count + " expect=" + (ownBefore + 1) + " hand=[" + string.Join(",", ps.Hand.Select(h => h != null && h.Card != null ? h.Card.Id : "null")) + "]";
            return false;
        }
        var gen = ps.Hand[ps.Hand.Count - 1];
        bool sentOk = ReferenceEquals(ps.Hand[0], sentOwn) && ReferenceEquals(os.Hand[0], sentOpp) && os.Hand.Count == oppBefore;
        bool idOk = gen != null && gen.Card != null && gen.Card.Id == expectedId && ReferenceEquals(gen.Card, Get(pool, expectedId));
        bool legal = r.Cand.Contains(expectedId) && (r.Cand.Length == 1 ? expectedId == r.Cand[0] : true);
        bool fresh = gen != null && !ReferenceEquals(gen, sentOwn);
        bool tempOk = gen != null && gen.EphemeralMarked && ctx.IsEphemeral(gen) && gen.Card != null && gen.Card.HasTrait("ephemeral") && gen.Card.Type == "tactic";
        bool zones = ps.Discard.Count == 0 && ps.Deck.Count == 0 && os.Discard.Count == 0 && ctx.Removed.Count == 0 && !ps.Discard.Contains(gen) && !os.Hand.Contains(gen);
        bool sigOk = TalentSignalCount(ctx) == 1 && TalentSignalCount(ctx, carrierName) == 1;
        int expectRng = r.Cand.Length > 1 ? 1 : 0;
        bool rngOk = ctx.RandomNumbersIndex == rngBefore + expectRng;
        bool cntOk = TgExec == 1 && OthersZero();
        detail = "gen=" + (gen == null || gen.Card == null ? "null" : gen.Card.Id) + " expect=" + expectedId + " candidate=" + legal + " freshInstance=" + fresh
                 + " markedEphemeral=" + (gen != null && gen.EphemeralMarked) + " intrinsicEphemeralTrait=" + (gen != null && gen.Card != null && gen.Card.HasTrait("ephemeral"))
                 + " ownHand=" + string.Join(",", ps.Hand.Select(h => h != null && h.Card != null ? h.Card.Id.Substring(0, Math.Min(8, h.Card.Id.Length)) : "null"))
                 + " oppHand=" + os.Hand.Count + " discard=" + ps.Discard.Count + "/" + os.Discard.Count + " removed=" + ctx.Removed.Count
                 + " talentSignals=" + TalentSignalCount(ctx) + " rngIdx=" + ctx.RandomNumbersIndex + "(+" + expectRng + ") " + Counters();
        return sentOk && idOk && legal && fresh && tempOk && zones && sigOk && rngOk && cntOk;
    }

    static void PositiveRow(List<CardDef> pool, Row r, int idx)
    {
        var card = Get(pool, r.Id);
        if (card == null) { Ok(false, r.Id + ".positive.fixture", "card missing in pool"); return; }
        bool isHero = card.Type == "hero";
        if (r.Cand.Length == 1)
        {
            ResetCounters();
            var ctx = FreshCtx(pool, 1000 + idx, isHero ? card : null);
            UnitState carrier;
            if (isHero) carrier = ctx.Players[0].Warlord;
            else carrier = PlaceReady(ctx, 0, 2, card);
            bool placed = carrier != null && carrier.Card != null && carrier.Card.Id == r.Id && (isHero ? ReferenceEquals(ctx.Players[0].Board[BoardSpec.WarlordSlot], carrier) : ReferenceEquals(ctx.Players[0].Board[2], carrier));
            var sentOwn = PutSentinel(ctx, 0); var sentOpp = PutSentinel(ctx, 1);
            int ownBefore = ctx.Players[0].Hand.Count, oppBefore = ctx.Players[1].Hand.Count;
            ctx.RandomNumbersIndex = 0;
            RuleCore.SpawnTalentsForTest(ctx, 0);
            RuleCore.PumpActionQueues(ctx);
            string detail = "";
            bool ok = placed && VerifySingleGrant(pool, ctx, r, r.Cand[0], sentOwn, sentOpp, card.Name, ownBefore, oppBefore, 0, out detail);
            Ok(ok, r.Id + ".positive." + (isHero ? "heroWarlord" : "unitBoard") + ".beginTurnTalent.grants." + r.Cand[0].Substring(0, 8), "carrier=" + card.Name + "(" + r.Id + ") ab#" + r.Ab + " placed=" + placed + " " + detail);
        }
        else
        {
            bool all = true; var parts = new List<string>(); var coveredBranch = new HashSet<int>();
            for (int k = 0; k < r.Cand.Length; k++)
            {
                ResetCounters();
                var ctx = FreshCtx(pool, 2000 + idx * 7 + k, isHero ? card : null);
                UnitState carrier = isHero ? ctx.Players[0].Warlord : PlaceReady(ctx, 0, 2, card);
                bool placed = carrier != null && carrier.Card != null && carrier.Card.Id == r.Id;
                var sentOwn = PutSentinel(ctx, 0); var sentOpp = PutSentinel(ctx, 1);
                int ownBefore = ctx.Players[0].Hand.Count, oppBefore = ctx.Players[1].Hand.Count;
                // 可控 RNG：预烧表整表填 v（v=0/1/2）⇒ GetRandomInt(0,3)=min+v%3 必为槽 k（与前面是否耗格无关；本入口此刻游标=0）
                for (int q = 0; q < ctx.RandomNumbers.Length; q++) ctx.RandomNumbers[q] = k;
                ctx.RandomNumbersIndex = 0;
                RuleCore.SpawnTalentsForTest(ctx, 0);
                RuleCore.PumpActionQueues(ctx);
                string want = r.Cand[k], detail = "";
                bool ok = placed && VerifySingleGrant(pool, ctx, r, want, sentOwn, sentOpp, card.Name, ownBefore, oppBefore, 0, out detail);
                if (ctx.Players[0].Hand.Count == ownBefore + 1)
                {
                    var g = ctx.Players[0].Hand[ctx.Players[0].Hand.Count - 1];
                    if (g != null && g.Card != null && g.Card.Id == want) coveredBranch.Add(k);
                }
                all &= ok; parts.Add("branch" + k + "(rngV=" + k + "⇒slot" + k + ")=" + (ok ? "PASS" : "FAIL") + "{" + detail + "}");
            }
            bool branchesOk = all && coveredBranch.Count == r.Cand.Length;
            Ok(branchesOk, r.Id + ".positive." + (isHero ? "heroWarlord" : "unitBoard") + ".threeChoice.allRngBranches.truthCandidateOrder", "carrier=" + card.Name + "(" + r.Id + ") ab#" + r.Ab + " candidates=[" + J(r.Cand) + "] branchesCovered=" + coveredBranch.Count + "/" + r.Cand.Length + " | " + string.Join(" | ", parts));
        }
        Covered.Add(r.Id);
    }

    // ==================================================================
    //  边界：满手溢出去向 / 临时卡到期与来源离场 / 重复触发 / 已在手 / 归属 / 多个天赋源
    // ==================================================================
    static void FillHand(BattleContext ctx, int p, List<CardInstance> into)
    {
        var ps = ctx.Players[p]; int limit = ctx.Vars.handLimit;
        for (int i = 0; i < limit; i++)
        {
            var f = ctx.NewInstance(Plain("B475_FILL_" + p + "_" + i, "unit", ""));
            ps.Hand.Add(f); into.Add(f);
        }
    }

    static void SectionBoundaries(List<CardDef> pool)
    {
        // ---- ① 满手 · hero 行 AM1：天赋牌带 ephemeral ⇒ 原版 GoToCemetery 跳过 AddToCemetery ⇒ ctx.Removed，不进弃牌堆 ----
        {
            ResetCounters();
            var card = Get(pool, "AM1");
            var ctx = FreshCtx(pool, 4101, card);
            var ps = ctx.Players[0]; var os = ctx.Players[1];
            var fillers = new List<CardInstance>(); FillHand(ctx, 0, fillers);
            int limit = ctx.Vars.handLimit;
            ctx.Turn = 4; ctx.Signals.Clear(); ctx.RandomNumbersIndex = 0;
            RuleCore.SpawnTalentsForTest(ctx, 0); RuleCore.PumpActionQueues(ctx);
            string want = RuleCore.StructuredTalentGrantCandidatesForTest("AM1")[0];
            bool handSame = ps.Hand.Count == limit && fillers.All(f => ps.Hand.Contains(f)) && ps.Hand.All(h => fillers.Contains(h));
            bool notInHand = !ps.Hand.Any(h => h != null && h.Card != null && h.Card.Id == want);
            var rm = ctx.Removed;
            bool removedOk = rm.Count == 1 && rm[0] != null && rm[0].Instance != null && rm[0].Instance.Card != null && rm[0].Instance.Card.Id == want
                             && rm[0].Owner == 0 && rm[0].Turn == 4 && rm[0].Reason == RuleCore.StructuredTalentGrantOverflowReason
                             && rm[0].Instance.EphemeralMarked && ctx.IsEphemeral(rm[0].Instance);
            bool discardClean = ps.Discard.Count == 0 && !ps.Discard.Any(d => d != null && d.Card != null && d.Card.Id == want);
            bool oppClean = os.Hand.Count == 0 && os.Discard.Count == 0;
            int sig = TalentSignalCount(ctx);
            bool ok = card != null && handSame && notInHand && removedOk && discardClean && oppClean && sig == 1 && TgExec == 1 && OthersZero() && ctx.RandomNumbersIndex == 0;
            Ok(ok, "EDGE.handFull.hero.AM1.ephemeralTalentGoesRemovedNotDiscard.handUntouched.triggerStillEmitted",
               "limit=" + limit + " handSame=" + handSame + " notInHand=" + notInHand + " removedCount=" + rm.Count + " removedId=" + (rm.Count > 0 ? rm[0].Instance.Card.Id.Substring(0, 8) : "-")
               + " reason=" + (rm.Count > 0 ? rm[0].Reason : "-") + " owner=" + (rm.Count > 0 ? rm[0].Owner.ToString() : "-") + " turn=" + (rm.Count > 0 ? rm[0].Turn.ToString() : "-")
               + " discard=" + ps.Discard.Count + " oppHand=" + os.Hand.Count + " talentSignals=" + sig + " rngIdx=" + ctx.RandomNumbersIndex + " " + Counters());
        }
        // ---- ② 满手 · unit 行 BL23（三选一）：仍按预烧表耗 1 格抽到槽 1（Infernal Gaze），移出游戏不进弃牌堆 ----
        {
            ResetCounters();
            var card = Get(pool, "BL23");
            var ctx = FreshCtx(pool, 4102);
            var ps = ctx.Players[0]; var os = ctx.Players[1];
            var carrier = PlaceReady(ctx, 0, 2, card);
            var fillers = new List<CardInstance>(); FillHand(ctx, 0, fillers);
            int limit = ctx.Vars.handLimit;
            ctx.Turn = 5; ctx.Signals.Clear();
            for (int q = 0; q < ctx.RandomNumbers.Length; q++) ctx.RandomNumbers[q] = 1;   // 1 % 3 = 1
            ctx.RandomNumbersIndex = 0;
            RuleCore.SpawnTalentsForTest(ctx, 0); RuleCore.PumpActionQueues(ctx);
            var cands = RuleCore.StructuredTalentGrantCandidatesForTest("BL23");
            string want = cands[1];
            bool handSame = ps.Hand.Count == limit && fillers.All(f => ps.Hand.Contains(f));
            var rm = ctx.Removed;
            bool removedOk = rm.Count == 1 && rm[0] != null && rm[0].Instance != null && rm[0].Instance.Card != null && rm[0].Instance.Card.Id == want
                             && rm[0].Owner == 0 && rm[0].Turn == 5 && rm[0].Reason == RuleCore.StructuredTalentGrantOverflowReason && rm[0].Instance.EphemeralMarked;
            bool clean = ps.Discard.Count == 0 && os.Hand.Count == 0 && os.Discard.Count == 0;
            bool ok = card != null && carrier != null && cands.Length == 3 && handSame && removedOk && clean && ctx.RandomNumbersIndex == 1 && TgExec == 1 && OthersZero() && TalentSignalCount(ctx) == 1;
            Ok(ok, "EDGE.handFull.unit.BL23.threeChoice.rngConsumedOnce.slot1RemovedNotDiscard",
               "wantSlot1=" + want.Substring(0, 8) + " got=" + (rm.Count > 0 && rm[0].Instance != null ? rm[0].Instance.Card.Id.Substring(0, 8) : "-") + " handSame=" + handSame + " removed=" + rm.Count
               + " discard=" + ps.Discard.Count + " rngIdx=" + ctx.RandomNumbersIndex + " signals=" + TalentSignalCount(ctx) + " " + Counters());
        }
        // ---- ③ 整趟 BeginTurn(ASH19) → 来源离场仍留手 → 真 EndTurn：临时牌移出游戏（ctx.Removed:ephemeral），不进弃牌堆 ----
        {
            ResetCounters();
            var card = Get(pool, "ASH19");
            var ctx = FreshCtx(pool, 4103);
            ctx.RandomNumbersIndex = 0;
            var ps = ctx.Players[0]; var os = ctx.Players[1];
            var carrier = PlaceReady(ctx, 0, 2, card);
            RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx);
            var cands = RuleCore.StructuredTalentGrantCandidatesForTest("ASH19");
            CardInstance gen = ps.Hand.Count == 1 ? ps.Hand[0] : null;
            bool granted = card != null && carrier != null && gen != null && gen.Card != null && gen.Card.Id == cands[0] && gen.EphemeralMarked && ctx.IsEphemeral(gen)
                           && TgExec == 1 && OthersZero() && TalentSignalCount(ctx) == 1;
            Ok(granted, "INT.beginTurn.unit.ASH19.realTurnStart.grantsWitchfireEphemeral.ownerExecutedOnce",
               "active=" + ctx.Active + " handCount=" + ps.Hand.Count + " gen=" + (gen != null && gen.Card != null ? gen.Card.Id.Substring(0, 8) : "null") + " marked=" + (gen != null && gen.EphemeralMarked)
               + " signals=" + TalentSignalCount(ctx) + " rngIdx=" + ctx.RandomNumbersIndex + " " + Counters());
            if (gen != null && ps.Board[2] != null)
            {
                ps.Board[2] = null; carrier.Health = 0;                // 夹具模拟来源离场（不触发死亡链）；不调 EndTurn
                RuleCore.PumpActionQueues(ctx);
            }
            bool stays = gen != null && ps.Hand.Contains(gen) && ctx.Removed.Count == 0 && gen.EphemeralMarked;
            Ok(stays, "EDGE.temp.sourceLeavesPlay.ASH19.generatedCardStaysInHandUntilEndTurn",
               "carrierOnBoard=" + (ps.Board[2] != null) + " handStillHasCard=" + (gen != null && ps.Hand.Contains(gen)) + " removed=" + ctx.Removed.Count);
            RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx);
            bool gone = gen != null && !ps.Hand.Contains(gen);
            bool removedOk = false; for (int i = 0; i < ctx.Removed.Count; i++) { var rm = ctx.Removed[i]; if (rm != null && ReferenceEquals(rm.Instance, gen) && rm.Owner == 0 && rm.Reason == "ephemeral") removedOk = true; }
            bool cleanDiscard = ps.Discard.Count == 0 && !ps.Discard.Contains(gen);
            bool okEnd = gen != null && gone && removedOk && cleanDiscard && ps.Hand.Count == 0 && TgExec == 1 && OthersZero() && os.Hand.Count == 0;
            Ok(okEnd, "EDGE.temp.endTurn.ASH19.unplayedTalentRemovedFromGame.notDiscarded.ownerCountUnchanged",
               "afterEndTurn active=" + ctx.Active + " handCount=" + ps.Hand.Count + " removedCount=" + ctx.Removed.Count + " removedReason=" + (ctx.Removed.Count > 0 ? ctx.Removed[0].Reason : "-")
               + " discard=" + ps.Discard.Count + " sameInstance=" + removedOk + " " + Counters());
        }
        // ---- ④ 同一载体连续两次触发（未结束回合）⇒ 每次各新造一份；原版无「已在手就不发」的闸 ----
        {
            ResetCounters();
            var ctx = FreshCtx(pool, 4104);
            var ps = ctx.Players[0]; var card = Get(pool, "ASH19");
            var carrier = PlaceReady(ctx, 0, 2, card);
            string want = RuleCore.StructuredTalentGrantCandidatesForTest("ASH19")[0];
            ctx.RandomNumbersIndex = 0;
            RuleCore.SpawnTalentsForTest(ctx, 0); RuleCore.PumpActionQueues(ctx);
            RuleCore.SpawnTalentsForTest(ctx, 0); RuleCore.PumpActionQueues(ctx);
            bool ok = carrier != null && ps.Hand.Count == 2 && ps.Hand.All(h => h != null && h.Card != null && h.Card.Id == want)
                      && !ReferenceEquals(ps.Hand[0], ps.Hand[1]) && ps.Hand.All(h => h.EphemeralMarked)
                      && TgExec == 2 && OthersZero() && ctx.RandomNumbersIndex == 0 && ps.Discard.Count == 0 && ctx.Removed.Count == 0;
            Ok(ok, "EDGE.repeat.sameCarrier.twiceBeforeEndTurn.twoFreshCopies.noDedupeGate.rngUntouchedForSingleCandidate",
               "handCount=" + ps.Hand.Count + " distinctInstances=" + (ps.Hand.Count == 2 && !ReferenceEquals(ps.Hand[0], ps.Hand[1])) + " sameId=" + want.Substring(0, 8) + " rngIdx=" + ctx.RandomNumbersIndex + " " + Counters());
        }
        // ---- ⑤ 手里本来就有同名天赋牌（例如别的来源给的）⇒ 回合开始仍再发一张；原版 OnTurnStart 不看手牌 ----
        {
            ResetCounters();
            var ctx = FreshCtx(pool, 4105);
            var ps = ctx.Players[0]; var card = Get(pool, "ASH19");
            var carrier = PlaceReady(ctx, 0, 2, card);
            var cands = RuleCore.StructuredTalentGrantCandidatesForTest("ASH19");
            var pre = ctx.NewInstance(Get(pool, cands[0]));
            ps.Hand.Add(pre);
            ctx.RandomNumbersIndex = 0;
            RuleCore.SpawnTalentsForTest(ctx, 0); RuleCore.PumpActionQueues(ctx);
            var fresh = ps.Hand.Count == 2 ? ps.Hand[1] : null;
            bool ok = carrier != null && ps.Hand.Count == 2 && ReferenceEquals(ps.Hand[0], pre) && fresh != null && !ReferenceEquals(fresh, pre)
                      && fresh.Card != null && fresh.Card.Id == cands[0] && fresh.EphemeralMarked && TgExec == 1 && OthersZero() && ctx.RandomNumbersIndex == 0;
            Ok(ok, "EDGE.alreadyInHand.sameTalentCardPresent.stillGrantsAnotherNewInstance",
               "handCount=" + ps.Hand.Count + " preKept=" + (ps.Hand.Count >= 1 && ReferenceEquals(ps.Hand[0], pre)) + " newInstance=" + (fresh != null && !ReferenceEquals(fresh, pre)) + " " + Counters());
        }
        // ---- ⑥ 归属：行动方 0 的部队 ASH19 在自己回合发；对手 P1 的真实督军 AM1 不发给 P0；切到 P1 回合才发给 P1 且 P0 手牌不动 ----
        {
            ResetCounters();
            var ctx = FreshCtx(pool, 4106, null, Get(pool, "AM1"));
            var p0 = ctx.Players[0]; var p1 = ctx.Players[1];
            var ash = PlaceReady(ctx, 0, 2, Get(pool, "ASH19"));
            string wWitch = RuleCore.StructuredTalentGrantCandidatesForTest("ASH19")[0];
            string wLord = RuleCore.StructuredTalentGrantCandidatesForTest("AM1")[0];
            ctx.Active = 0; ctx.RandomNumbersIndex = 0;
            RuleCore.SpawnTalentsForTest(ctx, 0); RuleCore.PumpActionQueues(ctx);
            var gen0 = p0.Hand.Count == 1 ? p0.Hand[0] : null;
            bool phase0 = ash != null && p1.Warlord != null && p1.Warlord.Card != null && p1.Warlord.Card.Id == "AM1"
                          && gen0 != null && gen0.Card != null && gen0.Card.Id == wWitch && p1.Hand.Count == 0 && TgExec == 1 && OthersZero() && ctx.RandomNumbersIndex == 0;
            ctx.Active = 1; ctx.Signals.Clear();
            RuleCore.SpawnTalentsForTest(ctx, 1); RuleCore.PumpActionQueues(ctx);
            var gen1 = p1.Hand.Count == 1 ? p1.Hand[0] : null;
            bool phase1 = gen1 != null && gen1.Card != null && gen1.Card.Id == wLord && gen1.EphemeralMarked
                          && p0.Hand.Count == 1 && ReferenceEquals(p0.Hand[0], gen0) && gen1.EphemeralMarked && TgExec == 2 && OthersZero() && ctx.RandomNumbersIndex == 0 && TalentSignalCount(ctx) == 1;
            Ok(phase0 && phase1, "EDGE.ownership.onlyActiveOwnerGetsTalent.unitP0.then.heroP1.otherSideUntouched",
               "phase0{p0=" + (gen0 != null && gen0.Card != null ? gen0.Card.Id.Substring(0, 8) : "null") + " p1Hand=" + "0" + " ok=" + phase0 + "} phase1{p1=" + (gen1 != null && gen1.Card != null ? gen1.Card.Id.Substring(0, 8) : "null")
               + " p0StillSameInstance=" + (p0.Hand.Count == 1 && ReferenceEquals(p0.Hand[0], gen0)) + " ok=" + phase1 + "} " + Counters());
        }
        // ---- ⑦ 同一方多个带 talent 的在场卡（督军 AM1 + 部队 ASH19）⇒ 各发各的一张；其它手牌/对手不动 ----
        {
            ResetCounters();
            var ctx = FreshCtx(pool, 4107, Get(pool, "AM1"));
            var p0 = ctx.Players[0]; var p1 = ctx.Players[1];
            var ash = PlaceReady(ctx, 0, 2, Get(pool, "ASH19"));
            var sent = PutSentinel(ctx, 0);
            string wWitch = RuleCore.StructuredTalentGrantCandidatesForTest("ASH19")[0];
            string wLord = RuleCore.StructuredTalentGrantCandidatesForTest("AM1")[0];
            ctx.RandomNumbersIndex = 0;
            RuleCore.SpawnTalentsForTest(ctx, 0); RuleCore.PumpActionQueues(ctx);
            int nLord = p0.Hand.Count(h => h != null && h.Card != null && h.Card.Id == wLord);
            int nWitch = p0.Hand.Count(h => h != null && h.Card != null && h.Card.Id == wWitch);
            bool sentKept = p0.Hand.Count > 0 && ReferenceEquals(p0.Hand[0], sent);
            bool allMarked = p0.Hand.Where(h => !ReferenceEquals(h, sent)).All(h => h.EphemeralMarked && ctx.IsEphemeral(h));
            bool distinct = p0.Hand.Where(h => h != null && h.Card != null && (h.Card.Id == wLord || h.Card.Id == wWitch)).Select(h => (object)h).Distinct().Count() == 2;
            bool ok = ash != null && p0.Warlord != null && p0.Warlord.Card.Id == "AM1" && p0.Hand.Count == 3 && nLord == 1 && nWitch == 1 && sentKept && allMarked && distinct
                      && p1.Hand.Count == 0 && p0.Discard.Count == 0 && ctx.Removed.Count == 0 && TgExec == 2 && OthersZero() && ctx.RandomNumbersIndex == 0
                      && TalentSignalCount(ctx) == 2;
            Ok(ok, "EDGE.multipleOwnTalents.warlordAM1+unitASH19.eachTriggersOnce.oneCardEach.otherHandKept",
               "hand=[" + string.Join(",", p0.Hand.Select(h => h != null && h.Card != null ? h.Card.Id.Substring(0, 8) : "null")) + "] nLord=" + nLord + " nWitch=" + nWitch + " sentinelKept=" + sentKept
               + " oppHand=" + p1.Hand.Count + " signals=" + TalentSignalCount(ctx) + " " + Counters());
        }
    }

    // ==================================================================
    //  漂移：白名单卡 live truth 形状一变 ⇒ owner=false；白名单内跳过真值表、整行回落旧路（不半执行）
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
            bool listed = RuleCore.StructuredTalentGrantIsWhitelistedForTest(id);
            bool owned = card != null && RuleCore.StructuredTalentGrantOwnsForTest(card);
            bool owns46 = card != null && RuleCore.StructuredTalentGrantOwnsTriggerForTest(card, 46);
            detail = "installed=" + installed + " whitelisted=" + listed + " owned=" + owned + " owns46=" + owns46 + " label=" + label;
            return installed && listed && card != null && !owned && !owns46;
        }
        finally { CardAbilitiesTruth.InstallFromJson(original); }
    }

    static void SectionDrift(List<CardDef> pool, string original)
    {
        string detail;
        Ok(DriftRejected(pool, original, "AM1", "\"abilities\":[{\"trigger\":46,\"logic\"", "\"abilities\":[{\"trigger\":45,\"logic\"", "trigger46→45", out detail), "DRIFT.AM1.trigger46to45.notOwned", detail);
        Ok(DriftRejected(pool, original, "AM1", "\"chosenAbility\":100,\"summon\"", "\"chosenAbility\":101,\"summon\"", "chosenAbility 100→101", out detail), "DRIFT.AM1.chosenAbility100to101.notOwned", detail);
        Ok(DriftRejected(pool, original, "AM1", "\"unitsToSummon\":[\"c06453b330af61745beb5fa567ba863e\"]", "\"unitsToSummon\":[\"d3e99cb18b8cbba4081486f57f510f75\"]", "candidate id changed", out detail), "DRIFT.AM1.candidateIdChanged.notOwned", detail);
        Ok(DriftRejected(pool, original, "AM1", "\"summon\":{\"unitsToSummon\":[\"c06453b330af61745beb5fa567ba863e\"]}", "\"summon\":{\"unitsToSummon\":[\"c06453b330af61745beb5fa567ba863e\"],\"summonAllTargets\":1}", "add summonAllTargets=1", out detail), "DRIFT.AM1.summonAllTargets1.notOwned", detail);
        Ok(DriftRejected(pool, original, "AM1", "\"chosenAbility\":100,\"summon\"", "\"chosenAbility\":100,\"furtherMultiplier\":2,\"summon\"", "add furtherMultiplier=2", out detail), "DRIFT.AM1.furtherMultiplier2.notOwned", detail);
        Ok(DriftRejected(pool, original, "AM1", "\"trigger\":46,\"logic\"", "\"trigger\":46,\"abilityContext\":20,\"logic\"", "add abilityContext=20", out detail), "DRIFT.AM1.abilityContext20.notOwned", detail);
        Ok(DriftRejected(pool, original, "BL23", "\"unitsToSummon\":[\"7bf8ce67fb6be4744ae44345a5b465fd\",\"453b0e8f88e094a17866a6979f389ef5\",\"141c5ed661a9e42bd9a793f0d2a1c682\"]", "\"unitsToSummon\":[\"453b0e8f88e094a17866a6979f389ef5\",\"7bf8ce67fb6be4744ae44345a5b465fd\",\"141c5ed661a9e42bd9a793f0d2a1c682\"]", "3-candidate order changed", out detail), "DRIFT.BL23.candidateOrderChanged.notOwned", detail);

        bool restored = true; string bad = "";
        foreach (var r in Rows) { var c = Get(pool, r.Id); bool o = c != null && RuleCore.StructuredTalentGrantOwnsForTest(c); if (!o) { restored = false; bad += " " + r.Id; } }
        Ok(restored, "DRIFT.restored.all96RowsOwnedAgain", "restored=" + restored + (bad == "" ? "" : " missing:" + bad));

        // 漂移态真实入口：AM1 trigger46→45 ⇒ 专用 owner 不认（tg 计数 0、不写 ctx.Removed），整行交回既有按名旧路（仍能按名字造出 Lord Commander）
        string mutated = ReplaceInCard(original, "AM1", "\"abilities\":[{\"trigger\":46,\"logic\"", "\"abilities\":[{\"trigger\":45,\"logic\"");
        if (string.IsNullOrEmpty(mutated) || mutated == original) { Ok(false, "DRIFT.AM1.fallback.fixtureMutation", "not found"); return; }
        try
        {
            bool installed = CardAbilitiesTruth.InstallFromJson(mutated);
            ResetCounters();
            var card = Get(pool, "AM1");
            var ctx = FreshCtx(pool, 6101, card);
            var ps = ctx.Players[0];
            bool ownedInDrift = card != null && RuleCore.StructuredTalentGrantOwnsForTest(card);
            ctx.RandomNumbersIndex = 0;
            RuleCore.SpawnTalentsForTest(ctx, 0); RuleCore.PumpActionQueues(ctx);
            string want = RuleCore.StructuredTalentGrantCandidatesForTest("AM1")[0];
            var g = ps.Hand.Count == 1 ? ps.Hand[0] : null;
            bool legacyGranted = g != null && g.Card != null && g.Card.Id == want && g.EphemeralMarked;
            bool ok = installed && card != null && !ownedInDrift && TgExec == 0 && OthersZero() && ps.Hand.Count == 1 && legacyGranted && ctx.Removed.Count == 0 && ps.Discard.Count == 0;
            Ok(ok, "DRIFT.AM1.trigger46to45.realSpawnFallsBackOldNamePath.tgExecZero.legacyStillGrants",
               "installed=" + installed + " ownedInDrift=" + ownedInDrift + " handCount=" + ps.Hand.Count + " got=" + (g != null && g.Card != null ? g.Card.Id.Substring(0, 8) : "null")
               + " expectOldNameGrant=" + want.Substring(0, 8) + " " + Counters());
        }
        finally { CardAbilitiesTruth.InstallFromJson(original); }
    }

    // ==================================================================
    //  既有回归：整趟 BeginTurn(hero) + 旧路合成夹具（按名 / 真值表 SetForTest / 满手非 ephemeral 仍走弃牌堆）
    // ==================================================================
    static void SectionRegression(List<CardDef> pool)
    {
        // ---- ① 整趟 BeginTurn：真实督军 AM1（仅 trigger46 一条 ability）→ 结构化 owner 真被生产回合开始链调到 ----
        {
            ResetCounters();
            var card = Get(pool, "AM1");
            var ctx = FreshCtx(pool, 5101, card);
            var ps = ctx.Players[0]; ctx.RandomNumbersIndex = 0;
            RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx);
            string want = RuleCore.StructuredTalentGrantCandidatesForTest("AM1")[0];
            var g = ps.Hand.Count == 1 ? ps.Hand[0] : null;
            bool ok = card != null && ps.Warlord != null && ps.Warlord.Card.Id == "AM1" && g != null && g.Card != null && g.Card.Id == want && g.EphemeralMarked && ctx.IsEphemeral(g)
                      && TgExec == 1 && OthersZero() && TalentSignalCount(ctx) == 1;
            Ok(ok, "REG.beginTurn.heroWarlord.AM1.realTurnStartCallsStructuredOwner.grantsLordCommander",
               "turn=" + ctx.Turn + " active=" + ctx.Active + " handCount=" + ps.Hand.Count + " gen=" + (g != null && g.Card != null ? g.Card.Id.Substring(0, 8) : "null") + " " + Counters());
        }
        // ---- ② 旧路 A · 按名：合成 Host（不在白名单、TalentCardData 无键）`Talent: Witchfire` → FindByName 真卡 → 仍生成 ----
        {
            ResetCounters();
            var host = new CardDef("B475_SYN_NAME_HOST", "B475_SYN_NAME_HOST", "unit", "Talent: Witchfire", "common", "Test", 1, 0, 9, 0, null, subtype: "Infantry");
            var ctx = FreshCtx(pool, 5102);
            var carrier = PlaceReady(ctx, 0, 2, host);
            var ps = ctx.Players[0]; ctx.RandomNumbersIndex = 0;
            RuleCore.SpawnTalentsForTest(ctx, 0); RuleCore.PumpActionQueues(ctx);
            var g = ps.Hand.Count == 1 ? ps.Hand[0] : null;
            bool ok = carrier != null && host.TalentName == "Witchfire" && g != null && g.Card != null && g.Card.Id == "d3e99cb18b8cbba4081486f57f510f75" && g.EphemeralMarked
                      && TgExec == 0 && OthersZero() && !RuleCore.StructuredTalentGrantIsWhitelistedForTest(host.Id);
            Ok(ok, "REG.legacy.byName.syntheticHost.notWhitelisted.tgZero.stillGrantsWitchfireByOldPath",
               "talentName=" + host.TalentName + " handCount=" + ps.Hand.Count + " got=" + (g != null && g.Card != null ? g.Card.Id.Substring(0, 8) : "null") + " " + Counters());
        }
        // ---- ③ 旧路 B · 真值表原支：合成 Host 经 TalentCardData.SetForTest 映射到真卡 → 原 SpawnTalents 真值表支仍可造（W15 的合成夹具同形） ----
        {
            string synId = "B475_SYN_TABLE_HOST"; string targetId = "d3e99cb18b8cbba4081486f57f510f75";
            TalentCardData.SetForTest(synId, new[] { targetId });
            try
            {
                ResetCounters();
                var host = new CardDef(synId, synId, "unit", "", "common", "Test", 1, 0, 9, 0, null, subtype: "Infantry");
                var ctx = FreshCtx(pool, 5103);
                var carrier = PlaceReady(ctx, 0, 2, host);
                var ps = ctx.Players[0]; ctx.RandomNumbersIndex = 0;
                RuleCore.SpawnTalentsForTest(ctx, 0); RuleCore.PumpActionQueues(ctx);
                var g = ps.Hand.Count == 1 ? ps.Hand[0] : null;
                bool ok = carrier != null && g != null && g.Card != null && g.Card.Id == targetId && g.EphemeralMarked && TgExec == 0 && OthersZero() && !RuleCore.StructuredTalentGrantIsWhitelistedForTest(synId);
                Ok(ok, "REG.legacy.truthTableBranch.syntheticSetForTestHost.notWhitelisted.tgZero.stillResolvesByOldTable",
                   "handCount=" + ps.Hand.Count + " got=" + (g != null && g.Card != null ? g.Card.Id.Substring(0, 8) : "null") + " " + Counters());
            }
            finally { TalentCardData.SetForTest(synId, null); }
        }
        // ---- ④ 旧路 C · 满手：合成非 ephemeral 天赋牌仍走既有 AddCardToHandWithinLimit → 弃牌堆（既有 RuleEngineTest P2-5-E 契约不变；本波只改专用 owner 的 ephemeral 满手去向） ----
        {
            ResetCounters();
            var synTalent = new CardDef("B475SynTalent", "B475SynTalent", "tactic", "Gain 1 Energy", "common", "Test", 0, 0, 0, 0, null);
            synTalent.AttachCardType(CardDef.CardTypeTactic);
            var synHost = new CardDef("B475SynFullHost", "B475SynFullHost", "unit", "Talent: B475SynTalent", "common", "Test", 1, 0, 9, 0, null, subtype: "Infantry");
            var customPool = new List<CardDef>(pool); customPool.Add(synTalent); customPool.Add(synHost);
            var ctx = FreshCtx(customPool, 5104);
            var ps = ctx.Players[0];
            var fillers = new List<CardInstance>(); FillHand(ctx, 0, fillers);
            int limit = ctx.Vars.handLimit;
            var carrier = PlaceReady(ctx, 0, 2, synHost);
            ctx.RandomNumbersIndex = 0;
            RuleCore.SpawnTalentsForTest(ctx, 0); RuleCore.PumpActionQueues(ctx);
            bool handSame = ps.Hand.Count == limit && fillers.All(f => ps.Hand.Contains(f));
            bool discOk = ps.Discard.Count == 1 && ps.Discard[0] != null && ps.Discard[0].Card != null && ps.Discard[0].Card.Id == "B475SynTalent";
            bool ok = carrier != null && synHost.TalentName == "B475SynTalent" && handSame && discOk && ctx.Removed.Count == 0 && TgExec == 0 && OthersZero();
            Ok(ok, "REG.legacy.fullHand.syntheticNonEphemeralTalent.oldPathUnchanged.goesDiscard.tgZero",
               "talentName=" + synHost.TalentName + " handSame=" + handSame + " discardCount=" + ps.Discard.Count + " discardId=" + (ps.Discard.Count > 0 && ps.Discard[0].Card != null ? ps.Discard[0].Card.Id : "null") + " removed=" + ctx.Removed.Count + " " + Counters());
        }
    }
}
