// B476_ManaHandBuff_Assert.cs — 会话 476 · W4 / B07-A「手牌增益 / 资源族」结构化 owner Editor 断言
//
// 覆盖 Core/StructuredAbility_ManaHandBuff.cs 白名单 **15 行 / 15 卡**：
//   · 纯资源 10（ca60 buffMana）：ASH55/ASH51（只加灵魂石，create/refill 旗被 spirit 分支短路）· AM46/GSC63/UM32（refill 当前能量，夹上限）· DA61（create：上限+1 当前不动，永久跨回合）
//     · DA4 RALLY / DA6 SLAY / DA9 STRIKE / DA10 SLAY（任务点 +1，不是法力）。
//   · 手牌费用 5（ca50 buffHand）：AM40（载具 −2，限1，回合末）· GSC54（部队 −3，不限次，回合末）· SAU60（法术 −1，限1，**不过期**）· TL54（部队 −2，限1，回合末）· UM53（任意牌 −1，限1，回合末）。
//   · DA29 明确排除（410 FollowUpResolution 只能由 activeAbility ca325 条件后续结算产生；本引擎 FollowUpSchedulerOf 不收 / ca325 不执行）→ 在 Excluded 内并单独点验。
// 真实入口：
//   · 战术/防御（ASH55/ASH51/AM46/GSC63/UM32/DA61 + AM40/GSC54/SAU60/TL54/UM53）= 真 `RuleCore.PlayCard(ctx,0,idx,-1,null)` → PlayTacticCore 扣费 → 正文队列体 → 新外层 `RunTacticBodyOpsWithManaHandBuffOwner` → 本族执行体 → Pump。
//   · DA4 = 真 `RuleCore.PlayCard` 部署真池 Intercessor → Rally 关键词派发；DA6/DA9 = `FireTriggerAtForTest`（slay/strike 关键词路）；DA10 = `FireTriggerByNumberForTest(...,120,...)`（数值路）。
// 真实消费者：能量/上限读 PlayerState.Energy/MaxEnergy + ctx.Vars.ManaBonus（下回合真 BeginTurn 重算）；灵魂石/任务点读 PlayerState.SpiritStones/QuestPoints；
//   手牌费用唯一读点 `RuleCore.CostOf(ctx, owner, CardInstance)`，并真打折扣后的单位/战术看实付能量与次数核销；新进手牌走真 `RuleCore.AddCardToHandWithinLimit → SetupCardInHand`。
// 口径：本代理只做 Roslyn typecheck + Python 静态自检；**未运行 Unity/Editor/Player/原版**。下列 pass 数是静态推算，以主对话 batchmode 实跑日志为准；不写「通过/验收」。
// 独立运行：Unity -batchmode -projectPath d:/4/Unity/MyGame -executeMethod B476_ManaHandBuff_Assert.Run -quit -logFile <日志>
using System;
using System.Collections.Generic;
using System.Linq;
using RuleEngine;
using UnityEngine;

public static class B476_ManaHandBuff_Assert
{
    const string Tag = "[B476MH]";
    public static int Pass { get; private set; }
    public static int Fail { get; private set; }
    public static int Gap { get; private set; }
    static readonly HashSet<string> Covered = new HashSet<string>(StringComparer.Ordinal);

    sealed class Mat
    {
        public string Id, Lane, Keyword; public bool IsHand;
        public int Trig, Ca, Pa, Ta, Friendly, Minions, Spells, Kw;                    // 逻辑级
        public int Amount, Create, Refill, Spirit, Quest;                              // manaBuff 期望（其余 friendly=1/enemy=0/until=0/psychic=0/plasma=0/faith=0）
        public int HbPa, HbLimited, HbNumUses, HbCost, HbUntil;                        // handBuff 期望（buffType=2）
    }
    static Mat[] _rows;
    static Mat[] Rows
    {
        get
        {
            if (_rows != null) return _rows;
            _rows = new[]
            {
                new Mat{ Id="ASH55", Lane="tactic", IsHand=false, Trig=0, Ca=60, Pa=0, Amount=2, Create=1, Refill=1, Spirit=1 },
                new Mat{ Id="ASH51", Lane="tactic", IsHand=false, Trig=0, Ca=60, Pa=0, Amount=5, Create=1, Refill=1, Spirit=1 },
                new Mat{ Id="AM46",  Lane="tactic", IsHand=false, Trig=0, Ca=60, Pa=0, Amount=100, Create=0, Refill=1 },
                new Mat{ Id="GSC63", Lane="tactic", IsHand=false, Trig=0, Ca=60, Pa=10, Amount=1, Create=0, Refill=1 },
                new Mat{ Id="UM32",  Lane="tactic", IsHand=false, Trig=0, Ca=60, Pa=0, Amount=2, Create=0, Refill=1 },
                new Mat{ Id="DA61",  Lane="tactic", IsHand=false, Trig=0, Ca=60, Pa=10, Ta=20, Amount=1, Create=1, Refill=0 },
                new Mat{ Id="DA4",   Lane="kw", Keyword="rally",  IsHand=false, Trig=0,   Ca=60, Pa=10, Amount=1, Quest=1 },
                new Mat{ Id="DA6",   Lane="kw", Keyword="slay",   IsHand=false, Trig=120, Ca=60, Pa=10, Amount=1, Quest=1 },
                new Mat{ Id="DA9",   Lane="kw", Keyword="strike", IsHand=false, Trig=580, Ca=60, Pa=10, Amount=1, Quest=1 },
                new Mat{ Id="DA10",  Lane="kw", Keyword="slay",   IsHand=false, Trig=120, Ca=60, Pa=10, Amount=1, Quest=1 },
                new Mat{ Id="AM40",  Lane="tactic", IsHand=true, Trig=0, Ca=50, Pa=10, Ta=10, Friendly=1, Minions=1, Kw=10, Amount=0, HbPa=0,  HbLimited=1, HbNumUses=1, HbCost=-2, HbUntil=1 },
                new Mat{ Id="GSC54", Lane="tactic", IsHand=true, Trig=0, Ca=50, Pa=10, Ta=10, Friendly=1, Minions=1,        Amount=0, HbPa=10, HbLimited=0, HbNumUses=0, HbCost=-3, HbUntil=1 },
                new Mat{ Id="SAU60", Lane="tactic", IsHand=true, Trig=0, Ca=50, Pa=0,  Ta=50, Friendly=1, Spells=1,          Amount=1, Refill=1, HbPa=0,  HbLimited=1, HbNumUses=1, HbCost=-1, HbUntil=0 },
                new Mat{ Id="TL54",  Lane="tactic", IsHand=true, Trig=0, Ca=50, Pa=0,  Ta=50, Friendly=1, Minions=1,         Amount=1, Refill=1, HbPa=10, HbLimited=1, HbNumUses=1, HbCost=-2, HbUntil=1 },
                new Mat{ Id="UM53",  Lane="tactic", IsHand=true, Trig=0, Ca=50, Pa=0,  Ta=50, Friendly=1, Minions=1, Spells=1, Amount=1, Refill=1, HbPa=0, HbLimited=1, HbNumUses=1, HbCost=-1, HbUntil=1 },
            };
            return _rows;
        }
    }

    static readonly string[] AllKeywords = { "rally", "strike", "slay", "codex", "cruelty", "stimulation", "uprising", "mob", "teleport", "artifice", "regiment", "backlash", "whileinplay", "whileinplayvariable", "duty", "ambush", "pray", "agenda", "battle" };
    static readonly int[] AllTriggers = { 0, 10, 20, 30, 40, 50, 60, 80, 90, 120, 145, 180, 190, 220, 240, 260, 280, 300, 301, 410, 420, 500, 560, 580, 600, 605, 610, 655, 662, 680, 690, 705, 710, 720, 725 };

    /// <summary>非白名单的 48 张卡（B07 共 63 卡 / 71 行；本波取 15 卡 15 行，余 48 卡 56 行全部留旧路；含明确排除的 DA29）。</summary>
    static readonly string[] Excluded =
    {
        "ASH28", "ASH48", "09bcb1b3b8794c4429d82d4b2e68fa1f", "BL27", "DA19", "DA22", "DA58", "DA59", "DA43", "DA49", "DA52", "DA41",
        "a84a5b49f0ca9144585058db6987c2a0", "b3364cdc54882b04e8a931e86700ac23", "DA29", "DA33", "DA15", "DA14", "DA38", "GSC45", "SAU55", "GOF103",
        "GOF37", "GOF53", "SOR71", "SOR66", "SOR29", "SOR16", "SOR31", "SOR10", "SOR74", "SOR61", "SOR60", "SOR48", "SOR39", "SOR50", "SOR59", "SOR49",
        "SW18", "TAU51", "TL29", "cbc9d98e39cc7fb4fa6f94c7e69bda18", "TL47", "TL41", "UM45", "4cdc1b5f965f99945b685bca7660e9fa",
        "e8cf1eb55ca41534abe38efc90b302e9", "9218576fd3e26554db5b4c239a36dbc7",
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
        var d0 = new List<CardDef> { new CardDef("B476MH_HERO0", "Hero0", "hero", "", null, "Test", 0, 2, 30, 0) };
        var d1 = new List<CardDef> { new CardDef("B476MH_HERO1", "Hero1", "hero", "", null, "Test", 0, 2, 30, 0) };
        var ctx = RuleCore.NewBattle(d0, d1, seed: seed, shuffle: false, cardPool: pool);
        RuleCore.PumpActionQueues(ctx);
        for (int p = 0; p < 2; p++)
        {
            ctx.Players[p].Hand.Clear(); ctx.Players[p].Deck.Clear(); ctx.Players[p].Discard.Clear();
            ctx.Players[p].Energy = 10; ctx.Players[p].MaxEnergy = 10;
        }
        ctx.Active = 0;
        // 垫牌：避免回合推进 BeginTurn 抽牌时撞空牌库疲劳（波1/波2 首跑教训）。每侧至多抽 4 次，8 张足够；均为合成白板 unit（不吃本族任何手牌效果）。
        for (int p = 0; p < 2; p++)
            for (int i = 0; i < 8; i++) ctx.Players[p].Deck.Add(ctx.NewInstance(SynthUnit("B476MH_PAD_" + p + "_" + i, 1, 0, 1)));
        return ctx;
    }

    static void ResetCounters()
    {
        RuleCore.ResetStructuredPilotForTest();
        RuleCore.ResetStructuredDamageHealForTest();
        RuleCore.ResetStructuredDamageHealWave3ForTest();
        RuleCore.ResetStructuredDamageHealWave4ForTest();
        RuleCore.ResetStructuredDoOnlyVfxForTest();
        RuleCore.ResetStructuredDrawDeckForTest();
        RuleCore.ResetStructuredStatCostBuffForTest();
        RuleCore.ResetStructuredCostBuffForTest();
        RuleCore.ResetStructuredTimedStatBuffForTest();
        RuleCore.ResetStructuredTalentGrantForTest();
        RuleCore.ResetStructuredManaHandBuffForTest();
    }
    static int MhbExec { get { return RuleCore.StructuredManaHandBuffExecutionsForTest; } }
    static int PilotExec { get { return RuleCore.StructuredPilotExecutionsForTest; } }
    static int DhExec { get { return RuleCore.StructuredDamageHealExecutionsForTest; } }
    static int W3Exec { get { return RuleCore.StructuredDamageHealWave3ExecutionsForTest; } }
    static int W4Exec { get { return RuleCore.StructuredDamageHealWave4ExecutionsForTest; } }
    static int VfxExec { get { return RuleCore.StructuredDoOnlyVfxExecutionsForTest; } }
    static int DrawExec { get { return RuleCore.StructuredDrawDeckExecutionsForTest; } }
    static int ScbExec { get { return RuleCore.StructuredStatCostBuffExecutionsForTest; } }
    static int TimedExec { get { return RuleCore.StructuredTimedStatBuffExecutionsForTest; } }
    static int CostExec { get { return RuleCore.StructuredCostBuffExecutionsForTest; } }
    static int TalentExec { get { return RuleCore.StructuredTalentGrantExecutionsForTest; } }
    static bool OnlyMhb(int n = 1)
    {
        return MhbExec == n && PilotExec == 0 && DhExec == 0 && W3Exec == 0 && W4Exec == 0 && VfxExec == 0 && DrawExec == 0 && ScbExec == 0 && TimedExec == 0 && CostExec == 0 && TalentExec == 0;
    }
    static string Counters()
    {
        return "mhb=" + MhbExec + " pilot=" + PilotExec + " dh=" + DhExec + " w3=" + W3Exec + " w4=" + W4Exec + " vfx=" + VfxExec + " draw=" + DrawExec + " scb=" + ScbExec + " timed=" + TimedExec + " cost=" + CostExec + " talent=" + TalentExec;
    }

    // 合成卡必须显式 AttachCardTraits(空表)：否则 RawCardMeetsTraitCriteria 判「cardTraits 没挂 ⇒ 判不了」⇒ 我们的运行时资格判定按「判不了不放行」不给减费（原版每张卡都有 cardTraits 列表，哪怕空）。
    static CardDef SynthUnit(string id, int cost, int atk = 0, int hp = 5) { var c = new CardDef(id, id, "unit", "", "common", "Test", cost, atk, hp, 0); c.AttachCardTraits(new string[0]); return c; }
    static CardDef SynthTactic(string id, int cost) { var c = new CardDef(id, id, "tactic", "", "common", "Test", cost, 0, 0, 0); c.AttachCardTraits(new string[0]); return c; }
    static CardDef SynthDefence(string id, int cost) { var c = new CardDef(id, id, "defence", "", "special", "Test", cost, 0, 0, 0); c.AttachCardTraits(new string[0]); return c; }

    static int FreeSlot(BattleContext ctx, int p)
    {
        for (int s = 0; s < BoardSpec.Size; s++) { if (s == BoardSpec.WarlordSlot) continue; if (ctx.Players[p].Board[s] == null) return s; }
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
    static UnitState PlaceReady(BattleContext ctx, int p, int slot, CardDef card)
    {
        if (ctx == null || card == null || !BoardSpec.IsValid(slot) || ctx.Players[p].Board[slot] != null) return null;
        var u = new UnitState(ctx.NewInstance(card), false) { Exhausted = false };
        u.DeployedTurn = ctx.Turn; u.PlayOrder = ctx.TakePlayOrder(); u.SetOwnerSeat(p);
        ctx.Players[p].Board[slot] = u;
        return u;
    }
    static int C(BattleContext ctx, int owner, CardInstance inst) { return RuleCore.CostOf(ctx, owner, inst); }
    static int C(BattleContext ctx, int owner, CardDef card) { return RuleCore.CostOf(ctx, owner, card); }
    static void EndAndPump(BattleContext ctx) { RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx); }
    static void BeginAndPump(BattleContext ctx) { RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx); }

    static bool IsMhbTag(string tag) { return tag != null && tag.StartsWith(RuleCore.StructuredManaHandBuffTagPrefix, StringComparison.Ordinal); }
    static bool IsOurRec(CardInstance.HandEffect e) { return e != null && e.Source != null && e.Source.StartsWith(RuleCore.StructuredManaHandBuffSourcePrefix, StringComparison.Ordinal); }
    static int CountMhbMods(BattleContext ctx)
    {
        int n = 0; for (int i = 0; i < ctx.CostMods.Count; i++) { var m = ctx.CostMods[i]; if (m != null && IsMhbTag(m.Tag)) n++; } return n;
    }
    static int CountMhbModsFor(BattleContext ctx, CardInstance inst)
    {
        int n = 0; for (int i = 0; i < ctx.CostMods.Count; i++) { var m = ctx.CostMods[i]; if (m != null && IsMhbTag(m.Tag) && m.HandInstanceId == inst.Id) n++; } return n;
    }
    static int CountOursRecords(BattleContext ctx, int owner)
    {
        int n = 0; var r = ctx.Players[owner].HandEffectRecords; for (int i = 0; i < r.Count; i++) if (IsOurRec(r[i])) n++; return n;
    }
    static int CountOursEntries(CardInstance inst)
    {
        if (inst == null) return 0; int n = 0; for (int i = 0; i < inst.HandEffects.Count; i++) if (IsOurRec(inst.HandEffects[i])) n++; return n;
    }
    static CostMod FirstMhbMod(BattleContext ctx, CardInstance inst)
    {
        for (int i = 0; i < ctx.CostMods.Count; i++) { var m = ctx.CostMods[i]; if (m != null && IsMhbTag(m.Tag) && m.HandInstanceId == inst.Id) return m; }
        return null;
    }
    static CardInstance.HandEffect FirstOurRec(BattleContext ctx, int owner)
    {
        var r = ctx.Players[owner].HandEffectRecords; for (int i = 0; i < r.Count; i++) if (IsOurRec(r[i])) return r[i]; return null;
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
            Try(delegate { PosAsh55(pool); }, "POS_ASH55");
            Try(delegate { PosAsh51(pool); }, "POS_ASH51");
            Try(delegate { PosAm46(pool); }, "POS_AM46");
            Try(delegate { PosGsc63(pool); }, "POS_GSC63");
            Try(delegate { PosUm32(pool); }, "POS_UM32");
            Try(delegate { PosDa61(pool); }, "POS_DA61");
            Try(delegate { PosDa4(pool); }, "POS_DA4");
            Try(delegate { PosSlayStrike(pool, "DA6", "slay", false); }, "POS_DA6");
            Try(delegate { PosSlayStrike(pool, "DA9", "strike", false); }, "POS_DA9");
            Try(delegate { PosSlayStrike(pool, "DA10", null, true); }, "POS_DA10");
            Try(delegate { PosAm40(pool); }, "POS_AM40");
            Try(delegate { PosGsc54(pool); }, "POS_GSC54");
            Try(delegate { PosSau60(pool); }, "POS_SAU60");
            Try(delegate { PosTl54(pool); }, "POS_TL54");
            Try(delegate { PosUm53(pool); }, "POS_UM53");
            Try(delegate { SectionEdges(pool); }, "EDGE");
            Try(delegate { RegressionEarlierOwners(pool); }, "REG");
            Try(delegate { SectionDrift(pool, originalTruth); }, "DRIFT");
        }
        catch (Exception e) { Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace); }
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
    //  DATA：表长/ids/truth/owner 单通道/排除集/零执行
    // ==================================================================
    static bool MhbOwnsAny(CardDef c)
    {
        if (c == null) return false;
        bool owned = RuleCore.StructuredManaHandBuffOwnsTacticForTest(c) || RuleCore.StructuredManaHandBuffOwnsTacticBodyForTest(c, null) || RuleCore.StructuredManaHandBuffTacticIsAutoAllForTest(c, null);
        foreach (var k in AllKeywords) owned |= RuleCore.StructuredManaHandBuffOwnsKeywordForTest(c, k);
        foreach (var n in AllTriggers) owned |= RuleCore.StructuredManaHandBuffOwnsTriggerForTest(c, n);
        return owned;
    }

    static bool TruthSnapshot(Mat m, out string got)
    {
        var t = CardAbilitiesTruth.Find(m.Id);
        got = "missing";
        if (t == null || t.abilities == null || t.abilities.Length != 1 || t.abilities[0] == null || t.abilities[0].logic == null || t.abilities[0].logic.Length != 1) return false;
        var a = t.abilities[0]; var lg = a.logic[0];
        if (lg == null) return false;
        var mb = lg.manaBuff ?? new CardAbilitiesTruth.ManaBuffDto();   // 缺席的嵌套对象：Unity JsonUtility 通常物化成默认实例；这里两种表现都按全 0 处理
        var hb = lg.handBuff ?? new CardAbilitiesTruth.HandBuffDto();
        var tc = lg.targetCriteria;
        bool baseOk = a.trigger == m.Trig && a.triggerValue == 0 && a.priority == 0 && a.abilityContext == 0 && a.randomAbilityChoice == 0
            && lg.chosenAbility == m.Ca && lg.playersAffected == m.Pa && lg.furtherMultiplier == 0 && lg.chanceOfHappening == 0 && lg.checkIfCasterInPlay == 0
            && mb.manaAmount == m.Amount && mb.friendlyPlayer == (m.IsHand && m.Amount == 0 ? 0 : 1) && mb.enemyPlayer == 0 && mb.createMana == m.Create && mb.refillMana == m.Refill
            && mb.untilEndOfTurn == 0 && mb.psychicMana == 0 && mb.plasmaMana == 0 && mb.spiritStoneMana == m.Spirit && mb.faithMana == 0 && mb.questPoints == m.Quest;
        if (!baseOk) { got = "trig=" + a.trigger + " ca=" + lg.chosenAbility + " pa=" + lg.playersAffected + " mb=" + mb.manaAmount + "/" + mb.friendlyPlayer + "/" + mb.createMana + "/" + mb.refillMana + "/" + mb.spiritStoneMana + "/" + mb.questPoints; return false; }
        bool tcOk;
        if (!m.IsHand)
        {
            if (m.Ta == 0) tcOk = tc == null || (tc.targetsAffected == 0 && tc.friendlyUnits == 0 && tc.includeMinions == 0 && tc.keywordFilter == 0);
            else tcOk = tc != null && tc.targetsAffected == m.Ta && tc.friendlyUnits == 0 && tc.includeMinions == 0 && tc.includeSpells == 0 && tc.keywordFilter == 0;
            bool hbNeutral = hb.cardEffect == null || (hb.cardEffect.buffType == 0 && hb.cardEffect.costChange == 0 && hb.cardEffect.untilEndOfTurn == 0);
            got = "tcOk=" + tcOk + " hbNeutral=" + hbNeutral + " pa.limited=" + hb.playersAffected + "/" + hb.limitedUses + "/" + hb.numberOfUses;
            return tcOk && hbNeutral && hb.playersAffected == 0 && hb.limitedUses == 0 && hb.numberOfUses == 0;
        }
        var b = hb.cardEffect;
        bool hbOk = b != null && b.buffType == 2 && b.costChange == m.HbCost && b.untilEndOfTurn == m.HbUntil
            && b.extrinsic == 0 && b.extrinsicVariable == 0 && b.untilPlayerTurnStart == 0 && b.untilEnemyTurnStart == 0 && b.untilFollowingPlayerTurnStart == 0 && b.untilNextAttack == 0
            && b.costValueOptions == 0 && b.randomValueChange == 0 && b.permanentBuff == 0 && b.doNotStack == 0 && b.trait == 0 && b.traitValue == 0
            && b.meleeAttackChange == 0 && b.rangeAttackChange == 0 && b.armourChange == 0 && b.healthChange == 0
            && string.IsNullOrEmpty(b.effectName) && string.IsNullOrEmpty(b.effectText) && (b.enchantment == null || (b.enchantment.m_FileID == 0 && b.enchantment.m_PathID == 0))
            && hb.playersAffected == m.HbPa && hb.limitedUses == m.HbLimited && hb.numberOfUses == m.HbNumUses;
        var hc = hb.targetCriteria;
        bool hcOk = hc != null && hc.targetsAffected == m.Ta && hc.friendlyUnits == m.Friendly && hc.enemyUnits == 0 && hc.includeHero == 0
            && hc.includeMinions == m.Minions && hc.includeSpells == m.Spells && hc.includeWhispers == 0 && hc.includeRemnants == 0 && hc.includeSelf == 0
            && hc.keywordFilter == m.Kw && hc.excludeRace == 0 && hc.traitsFilter == 0 && hc.maxTargets == 0 && hc.selectFromChooseResolution == 0 && hc.spellType == 0 && hc.armyFilter == 0
            && (hc.filterSpecificCards == null || hc.filterSpecificCards.Length == 0);
        got = "hb=" + (b == null ? "null" : (b.buffType + "/" + b.costChange + "/" + b.untilEndOfTurn + "/ext" + b.extrinsic + "/dos" + b.doNotStack)) + " pa=" + hb.playersAffected + " lim=" + hb.limitedUses + "/" + hb.numberOfUses + " tc=" + (hc == null ? "null" : (hc.targetsAffected + "/" + hc.friendlyUnits + "/" + hc.includeMinions + "/" + hc.includeSpells + "/" + hc.keywordFilter));
        return hbOk && hcOk && tc == null || (hbOk && hcOk);
    }

    static void SectionData(List<CardDef> pool, string originalTruth)
    {
        int expected = 15;
        Ok(RuleCore.StructuredManaHandBuffCountForTest == expected && Rows.Length == expected, "data.count.15", "runtime=" + RuleCore.StructuredManaHandBuffCountForTest + " matrix=" + Rows.Length);
        var ids = RuleCore.StructuredManaHandBuffIdsForTest();
        bool same = ids != null && ids.Length == Rows.Length && ids.Distinct().Count() == ids.Length;
        if (same) foreach (var r in Rows) same &= ids.Contains(r.Id);
        Ok(same, "data.idsMatchMatrix.unique", "n=" + (ids == null ? -1 : ids.Length));
        bool rawHas = true; foreach (var r in Rows) rawHas &= originalTruth.Contains("\"id\":\"" + r.Id + "\"");
        Ok(rawHas, "data.rawTruth.containsWhitelistIds", "n=" + Rows.Length);

        int kwN = Rows.Count(r => r.Lane == "kw"), tacN = Rows.Count(r => r.Lane == "tactic"), manaN = Rows.Count(r => !r.IsHand), handN = Rows.Count(r => r.IsHand);
        Ok(kwN == 4 && tacN == 11 && manaN == 10 && handN == 5, "data.familyCounts.kw4.tactic11.mana10.hand5", "kw=" + kwN + " tactic=" + tacN + " mana=" + manaN + " hand=" + handN);
        bool allPos = true; foreach (var r in Rows) if (!r.IsHand && r.Amount <= 0) allPos = false;
        Ok(allPos, "data.mana.allWhitelistAmountsPositive", "no zero/negative manaAmount rows in whitelist (negative original branch therefore unreachable from live truth; drift rejects amount changes)");

        foreach (var r in Rows)
        {
            var card = Get(pool, r.Id);
            string got; bool truthOk = TruthSnapshot(r, out got);
            Ok(card != null && truthOk, "data.truth." + r.Id, got);

            bool okKw = true, okTr = true;
            if (card != null)
            {
                foreach (var k in AllKeywords) okKw &= RuleCore.StructuredManaHandBuffOwnsKeywordForTest(card, k) == (r.Lane == "kw" && string.Equals(k, r.Keyword, StringComparison.Ordinal));
                foreach (var n in AllTriggers) okTr &= RuleCore.StructuredManaHandBuffOwnsTriggerForTest(card, n) == (r.Lane == "kw" && n == r.Trig);
            }
            bool tac = card != null && RuleCore.StructuredManaHandBuffOwnsTacticForTest(card);
            bool body = card != null && RuleCore.StructuredManaHandBuffOwnsTacticBodyForTest(card, null);
            bool autoAll = card != null && RuleCore.StructuredManaHandBuffTacticIsAutoAllForTest(card, null);
            bool ok = card != null && okKw && okTr && tac == (r.Lane == "tactic") && body == (r.Lane == "tactic") && autoAll == (r.Lane == "tactic");
            Ok(ok, "data.owner." + r.Id + "." + r.Lane, "keywordOnly=" + okKw + " triggerOnly=" + okTr + " tactic=" + tac + "/body=" + body + "/autoAll=" + autoAll);
        }

        bool exAll = true; string exBad = "";
        foreach (var id in Excluded)
        {
            var c = Get(pool, id);
            if (c == null || MhbOwnsAny(c)) { exAll = false; exBad += " " + id + "(present=" + (c != null) + ",owned=" + (c != null && MhbOwnsAny(c)) + ")"; }
        }
        Ok(exAll && Excluded.Length == 48 && Excluded.Distinct().Count() == 48, "data.excluded48.notOwnedAnyChannel", "n=" + Excluded.Length + " bad=" + exBad);
        var da29 = Get(pool, "DA29");
        Ok(da29 != null && !MhbOwnsAny(da29) && Excluded.Contains("DA29"), "data.DA29.explicitlyExcluded.ca325FollowUpNotDirectOwner", "DA29owned=" + (da29 != null && MhbOwnsAny(da29)));
        Ok(MhbExec == 0 && PilotExec == 0 && DhExec == 0 && W3Exec == 0 && W4Exec == 0 && VfxExec == 0 && DrawExec == 0 && ScbExec == 0 && TimedExec == 0 && CostExec == 0 && TalentExec == 0, "data.ownershipChecks.didNotExecute", Counters());
    }

    // ==================================================================
    //  POS 资源：ASH55 / ASH51 灵魂石（spirit 分支最先判；create/refill 旗被忽略）
    // ==================================================================
    static void PosAsh55(List<CardDef> pool)
    {
        ResetCounters(); var card = Get(pool, "ASH55"); var ctx = Ctx(pool, 801); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var inst = ctx.NewInstance(card); ps.Hand.Add(inst);
        ps.Energy = 10; ps.MaxEnergy = 10; ps.SpiritStones = 3; ps.Faith = 1; ps.QuestPoints = 1; ps.QuestMilestone = 0;
        os.Energy = 10; os.MaxEnergy = 10; os.SpiritStones = 4; os.Faith = 2; os.QuestPoints = 2;
        int code = RuleCore.PlayCard(ctx, 0, HandIndex(ctx, 0, inst), -1, null); RuleCore.PumpActionQueues(ctx);
        bool ok = card != null && code == RuleCodes.OK && ps.Energy == 10 - card.Cost && ps.MaxEnergy == 10 && ctx.Vars.ManaBonus(0) == 0
            && ps.SpiritStones == 5 && ps.Faith == 1 && ps.QuestPoints == 1 && ps.QuestMilestone == 0
            && os.SpiritStones == 4 && os.Energy == 10 && os.MaxEnergy == 10 && os.Faith == 2 && os.QuestPoints == 2 && ctx.Vars.ManaBonus(1) == 0
            && ps.Discard.Count == 1 && ps.Discard[0].Card.Id == "ASH55" && CountMhbMods(ctx) == 0 && OnlyMhb(1);
        Ok(ok, "ASH55.tactic.realPlay.spiritPlus2Only.createRefillFlagsIgnored.normalManaOnlyPaidCost.enemyUntouched", "code=" + code + " p0 E/M=" + ps.Energy + "/" + ps.MaxEnergy + " spirit=" + ps.SpiritStones + " faith=" + ps.Faith + " qp=" + ps.QuestPoints + " | p1 spirit=" + os.SpiritStones + " " + Counters());
        if (ok) Covered.Add("ASH55");
    }

    static void PosAsh51(List<CardDef> pool)
    {
        ResetCounters(); var card = Get(pool, "ASH51"); var ctx = Ctx(pool, 802); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var inst = ctx.NewInstance(card); ps.Hand.Add(inst);
        ps.Energy = 10; ps.MaxEnergy = 10; ps.SpiritStones = 2; ps.Faith = 0; ps.QuestPoints = 0;
        os.Energy = 10; os.MaxEnergy = 10; os.SpiritStones = 1;
        int code = RuleCore.PlayCard(ctx, 0, HandIndex(ctx, 0, inst), -1, null); RuleCore.PumpActionQueues(ctx);
        bool ok = card != null && code == RuleCodes.OK && ps.Energy == 10 - card.Cost && ps.MaxEnergy == 10 && ctx.Vars.ManaBonus(0) == 0
            && ps.SpiritStones == 7 && ps.Faith == 0 && ps.QuestPoints == 0 && os.SpiritStones == 1 && os.Energy == 10 && os.MaxEnergy == 10
            && ps.Discard.Count == 1 && ps.Discard[0].Card.Id == "ASH51" && OnlyMhb(1);
        Ok(ok, "ASH51.tactic.realPlay.spiritPlus5Only.createRefillFlagsIgnored.normalManaOnlyPaidCost.enemyUntouched", "code=" + code + " p0 E/M=" + ps.Energy + "/" + ps.MaxEnergy + " spirit=" + ps.SpiritStones + " p1spirit=" + os.SpiritStones + " " + Counters());
        if (ok) Covered.Add("ASH51");
    }

    // ==================================================================
    //  POS 资源：AM46 / GSC63 / UM32 refill（补当前，夹上限，不抬上限）
    // ==================================================================
    static void PosAm46(List<CardDef> pool)
    {
        ResetCounters(); var card = Get(pool, "AM46"); var ctx = Ctx(pool, 803); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var inst = ctx.NewInstance(card); ps.Hand.Add(inst);
        ps.Energy = 8; ps.MaxEnergy = 10; os.Energy = 3; os.MaxEnergy = 10;
        int code = RuleCore.PlayCard(ctx, 0, HandIndex(ctx, 0, inst), -1, null); RuleCore.PumpActionQueues(ctx);
        bool ok = card != null && code == RuleCodes.OK && ps.Energy == 8 - card.Cost + card.Cost && ps.Energy == 10 && ps.MaxEnergy == 10 && ctx.Vars.ManaBonus(0) == 0
            && os.Energy == 3 && os.MaxEnergy == 10 && ps.SpiritStones == 0 && ps.Faith == 0 && ps.QuestPoints == 0
            && ps.Discard.Count == 1 && ps.Discard[0].Card.Id == "AM46" && OnlyMhb(1);
        // 8 − cost4 = 4 → RefillOneMana ×100 逐点补到上限 10 后其余迭代 if(unused != total) 为假自然停；上限仍 10。
        Ok(ok, "AM46.tactic.realPlay.refillAll100.toExactMax.noMaxRaise.noBonus.enemyUntouched", "code=" + code + " p0 E/M=" + ps.Energy + "/" + ps.MaxEnergy + " bonus=" + ctx.Vars.ManaBonus(0) + " p1 E/M=" + os.Energy + "/" + os.MaxEnergy + " " + Counters());
        if (ok) Covered.Add("AM46");
    }

    static void PosGsc63(List<CardDef> pool)
    {
        ResetCounters(); var card = Get(pool, "GSC63"); var ctx = Ctx(pool, 804); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var inst = ctx.NewInstance(card); ps.Hand.Add(inst);
        ps.Energy = 4; ps.MaxEnergy = 10; os.Energy = 4; os.MaxEnergy = 10;
        int code = RuleCore.PlayCard(ctx, 0, HandIndex(ctx, 0, inst), -1, null); RuleCore.PumpActionQueues(ctx);
        bool ok = card != null && code == RuleCodes.OK && ps.Energy == 5 && ps.MaxEnergy == 10 && ctx.Vars.ManaBonus(0) == 0 && os.Energy == 4 && os.MaxEnergy == 10 && ps.Discard.Count == 1 && OnlyMhb(1);
        Ok(ok, "GSC63.defence.realPlay.refill1.energy4to5.maxStays10.enemyUntouched", "code=" + code + " p0 E/M=" + ps.Energy + "/" + ps.MaxEnergy + " bonus=" + ctx.Vars.ManaBonus(0) + " p1 E=" + os.Energy + " " + Counters());
        if (ok) Covered.Add("GSC63");
    }

    static void PosUm32(List<CardDef> pool)
    {
        ResetCounters(); var card = Get(pool, "UM32"); var ctx = Ctx(pool, 805); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var inst = ctx.NewInstance(card); ps.Hand.Add(inst);
        ps.Energy = 3; ps.MaxEnergy = 10; os.Energy = 3; os.MaxEnergy = 10;
        int code = RuleCore.PlayCard(ctx, 0, HandIndex(ctx, 0, inst), -1, null); RuleCore.PumpActionQueues(ctx);
        bool ok = card != null && code == RuleCodes.OK && ps.Energy == 3 - card.Cost + 2 && ps.Energy == 4 && ps.MaxEnergy == 10 && ctx.Vars.ManaBonus(0) == 0 && os.Energy == 3 && os.MaxEnergy == 10 && ps.Discard.Count == 1 && OnlyMhb(1);
        Ok(ok, "UM32.tactic.realPlay.pay1ThenRefill2.energy3to4.maxStays10.enemyUntouched", "code=" + code + " p0 E/M=" + ps.Energy + "/" + ps.MaxEnergy + " bonus=" + ctx.Vars.ManaBonus(0) + " p1 E=" + os.Energy + " " + Counters());
        if (ok) Covered.Add("UM32");
    }

    // ==================================================================
    //  POS 资源：DA61 create-only（max +1、当前不动；永久经 ManaBonus 跨回合保留）
    // ==================================================================
    static void PosDa61(List<CardDef> pool)
    {
        ResetCounters(); var card = Get(pool, "DA61"); var ctx = Ctx(pool, 806); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var inst = ctx.NewInstance(card); ps.Hand.Add(inst);
        ps.Energy = 5; ps.MaxEnergy = 10; os.Energy = 7; os.MaxEnergy = 9;
        int code = RuleCore.PlayCard(ctx, 0, HandIndex(ctx, 0, inst), -1, null); RuleCore.PumpActionQueues(ctx);
        bool immediate = card != null && code == RuleCodes.OK && ps.Energy == 5 - card.Cost && ps.Energy == 2 && ps.MaxEnergy == 11 && ctx.Vars.ManaBonus(0) == 1
            && os.Energy == 7 && os.MaxEnergy == 9 && ctx.Vars.ManaBonus(1) == 0 && ps.Discard.Count == 1 && OnlyMhb(1);

        EndAndPump(ctx);   // P0 回合结束（未用能量在经典不结转；MaxEnergy/当前应仍是 11/2）
        bool afterEnd = ctx.Active == 1 && ps.MaxEnergy == 11 && ps.Energy == 0 && ctx.Vars.ManaBonus(0) == 1 && OnlyMhb(1);   // EndTurnCore:2884 清零未用能量（经典无结转）；上限/永久 bonus 保留
        BeginAndPump(ctx); // P1 回合开始
        bool p1turn = ctx.Active == 1 && ps.MaxEnergy == 11 && ctx.Vars.ManaBonus(0) == 1 && ctx.Vars.ManaBonus(1) == 0 && os.MaxEnergy == (ReferenceEquals(os, ctx.Players[ctx.SecondSeat]) ? ctx.Vars.startingManaSecond : ctx.Vars.startingMana) + os.TurnCount * ctx.Vars.manaPerTurn && OnlyMhb(1);
        EndAndPump(ctx);
        BeginAndPump(ctx); // P0 下个自己的回合：MaxEnergy 从公式重算，ManaBonus 加回 ⇒ 比自然曲线永久 +1
        int natural = (ReferenceEquals(ps, ctx.Players[ctx.SecondSeat]) ? ctx.Vars.startingManaSecond : ctx.Vars.startingMana) + ps.TurnCount * ctx.Vars.manaPerTurn;
        bool nextOwn = ctx.Active == 0 && ps.MaxEnergy == natural + 1 && ps.MaxEnergy == natural + ctx.Vars.ManaBonus(0) && ctx.Vars.ManaBonus(0) == 1
            && ps.Energy == ps.MaxEnergy && ps.TurnCount >= 2 && OnlyMhb(1);
        Ok(immediate && afterEnd && p1turn && nextOwn, "DA61.defence.realPlay.createOnly.maxPlus1.currentUnchanged.permanentAcrossOwnNextTurnFormula.enemyUntouched",
           "code=" + code + " immediate E/M=" + ps.Energy + "/" + ps.MaxEnergy + " bonus=" + ctx.Vars.ManaBonus(0) + " afterEnd=" + afterEnd + " p1turn=" + p1turn + " nextOwn=" + nextOwn + " natural=" + natural + " turnCount=" + ps.TurnCount + " " + Counters());
        if (immediate && afterEnd && p1turn && nextOwn) Covered.Add("DA61");
    }

    // ==================================================================
    //  POS 资源：DA4 Rally → 任务点 +1（真 PlayCard 自然触发）
    // ==================================================================
    static void PosDa4(List<CardDef> pool)
    {
        ResetCounters(); var card = Get(pool, "DA4"); var ctx = Ctx(pool, 807); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var inst = ctx.NewInstance(card); ps.Hand.Add(inst);
        ps.Energy = 10; ps.MaxEnergy = 10; ps.QuestPoints = 0; ps.QuestMilestone = 0; ps.SpiritStones = 0; ps.Faith = 0; os.QuestPoints = 0; os.Energy = 10; os.MaxEnergy = 10;
        int code = RuleCore.PlayCard(ctx, 0, HandIndex(ctx, 0, inst), FreeSlot(ctx, 0)); RuleCore.PumpActionQueues(ctx);
        bool ok = card != null && code == RuleCodes.OK && SlotOfInstance(ctx, 0, inst) >= 0 && ps.Energy == 10 - card.Cost && ps.MaxEnergy == 10 && ctx.Vars.ManaBonus(0) == 0
            && ps.QuestPoints == 1 && ps.QuestMilestone == 0 && ps.SpiritStones == 0 && ps.Faith == 0 && os.QuestPoints == 0 && os.Energy == 10 && os.MaxEnergy == 10
            && ctx.Vars.ManaBonus(1) == 0 && OnlyMhb(1);
        Ok(ok, "DA4.unit.realPlay.rallyKeyword.questPointPlus1.notMana.notSpirit.enemyUntouched", "code=" + code + " onBoard=" + SlotOfInstance(ctx, 0, inst) + " energy=" + ps.Energy + "/" + ps.MaxEnergy + " qp=" + ps.QuestPoints + " spirit=" + ps.SpiritStones + " faith=" + ps.Faith + " p1qp=" + os.QuestPoints + " " + Counters());
        if (ok) Covered.Add("DA4");
    }

    // ==================================================================
    //  POS 资源：DA6 Slay / DA9 Strike（关键词路）· DA10 Slay（数值路 120）→ 任务点 +1
    // ==================================================================
    static void PosSlayStrike(List<CardDef> pool, string id, string keyword, bool numeric)
    {
        ResetCounters(); var card = Get(pool, id); var ctx = Ctx(pool, 810 + (id.GetHashCode() & 15)); var ps = ctx.Players[0]; var os = ctx.Players[1];
        ps.QuestPoints = 0; ps.QuestMilestone = 0; ps.Energy = 10; ps.MaxEnergy = 10; ps.SpiritStones = 0; ps.Faith = 0; os.QuestPoints = 0;
        var carrier = PlaceReady(ctx, 0, 2, card);
        var foe = PlaceReady(ctx, 1, 2, SynthUnit("B476_" + id + "_FOE", 1, 1, 9));
        bool fired = numeric ? RuleCore.FireTriggerByNumberForTest(ctx, carrier, 120, 0, 2, carrier, foe)
                             : RuleCore.FireTriggerAtForTest(ctx, carrier, keyword, 0, 2);
        RuleCore.PumpActionQueues(ctx);
        bool ok = card != null && carrier != null && fired && ps.QuestPoints == 1 && ps.QuestMilestone == 0 && os.QuestPoints == 0
            && ps.Energy == 10 && ps.MaxEnergy == 10 && ctx.Vars.ManaBonus(0) == 0 && ps.SpiritStones == 0 && ps.Faith == 0 && OnlyMhb(1);
        Ok(ok, id + ".unit." + (numeric ? "numericTrigger120" : keyword + "Keyword") + ".questPointPlus1.notMana.notSpirit.enemyUntouched", "fired=" + fired + " qp=" + ps.QuestPoints + " energy=" + ps.Energy + "/" + ps.MaxEnergy + " p1qp=" + os.QuestPoints + " " + Counters());
        if (ok) Covered.Add(id);
    }

    // ==================================================================
    //  POS 手牌：AM40 Full Throttle — 己方载具 −2，限 1 次，回合末；敌方手恒不吃；后进手载具即时吃上
    // ==================================================================
    static void PosAm40(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "AM40"); var vehA = Get(pool, "DA10"); var vehB = Get(pool, "DA29");   // 两张真卡池 Vehicles（keyword id 10）
        var ctx = Ctx(pool, 811); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var v1 = ctx.NewInstance(vehA); var v2 = ctx.NewInstance(vehB); var non = ctx.NewInstance(SynthUnit("B476_AM40_NONVEH", 4)); var spell = ctx.NewInstance(SynthTactic("B476_AM40_SPELL", 2));
        var foeV = ctx.NewInstance(vehA); var inst = ctx.NewInstance(card);
        ps.Hand.Add(v1); ps.Hand.Add(v2); ps.Hand.Add(non); ps.Hand.Add(spell); ps.Hand.Add(inst); os.Hand.Add(foeV);
        ps.Energy = 20; ps.MaxEnergy = 20; os.Energy = 20; os.MaxEnergy = 20;
        bool pre = C(ctx, 0, v1) == 3 && C(ctx, 0, v2) == 6 && C(ctx, 1, foeV) == 3;
        int code = RuleCore.PlayCard(ctx, 0, HandIndex(ctx, 0, inst), -1, null); RuleCore.PumpActionQueues(ctx);
        var rec = FirstOurRec(ctx, 0); var m1 = FirstMhbMod(ctx, v1); var m2 = FirstMhbMod(ctx, v2);
        bool recOk = rec != null && rec.RecordId > 0 && rec.Source == RuleCore.StructuredManaHandBuffSourcePrefix + "AM40" && rec.Uses != null && rec.Uses.Limited && rec.Uses.Left == 1 && rec.Uses.Max == 1
            && rec.Expire == CardInstance.HandBuffExpiry.EndOfTurn && rec.ExpireTurn == ctx.Turn && !rec.Extrinsic && !rec.Permanent
            && ReferenceEquals(rec, m1 == null ? null : v1.HandEffects.FirstOrDefault(IsOurRec)) && v1.HandEffects.Contains(rec) && v2.HandEffects.Contains(rec) && !non.HandEffects.Contains(rec) && !spell.HandEffects.Contains(rec) && !foeV.HandEffects.Contains(rec);
        bool modOk = m1 != null && m2 != null && m1.Player == 0 && m1.HandOf == 0 && m1.Key == "*" && m1.Delta == -2 && m1.ExpireTurn == ctx.Turn && !m1.Once && m1.Tag == RuleCore.StructuredManaHandBuffTagPrefix + rec.RecordId
            && m2.Delta == -2 && m2.Tag == m1.Tag && CountMhbMods(ctx) == 2 && CountMhbModsFor(ctx, non) == 0 && CountMhbModsFor(ctx, foeV) == 0;
        bool mainOk = card != null && vehA != null && vehB != null && pre && code == RuleCodes.OK && ps.Energy == 19 && ps.MaxEnergy == 20 && ctx.Vars.ManaBonus(0) == 0
            && C(ctx, 0, v1) == 1 && C(ctx, 0, v2) == 4 && C(ctx, 0, non) == 4 && C(ctx, 0, spell) == 2 && C(ctx, 1, foeV) == 3 && C(ctx, 0, vehA) == 3 && C(ctx, 0, vehB) == 6
            && CountOursRecords(ctx, 0) == 1 && CountOursRecords(ctx, 1) == 0 && recOk && modOk && ps.Discard.Count == 1 && ps.Discard[0].Card.Id == "AM40" && OnlyMhb(1);
        Ok(mainOk, "AM40.tactic.realPlay.ownVehiclesMinus2.bothHandEffectRecordOnlyOwnEffective.limited1.untilEOT.othersEnemyUntouched", "code=" + code + " energy=" + ps.Energy + " costs v1/v2/non/spell/foeV= " + C(ctx, 0, v1) + "/" + C(ctx, 0, v2) + "/" + C(ctx, 0, non) + "/" + C(ctx, 0, spell) + "/" + C(ctx, 1, foeV) + " recOk=" + recOk + " modOk=" + modOk + " mods=" + CountMhbMods(ctx) + " " + Counters());

        // 后进手：己方新载具即时 −2；敌方新载具不吃
        var v3 = ctx.NewInstance(vehA); bool landed3 = RuleCore.AddCardToHandWithinLimit(ctx, 0, v3);
        var foeNew = ctx.NewInstance(vehA); bool landedE = RuleCore.AddCardToHandWithinLimit(ctx, 1, foeNew);
        bool entryOk = landed3 && landedE && C(ctx, 0, v3) == 1 && v3.HandEffects.Contains(rec) && CountMhbModsFor(ctx, v3) == 1 && C(ctx, 1, foeNew) == 3 && CountMhbModsFor(ctx, foeNew) == 0 && CountOursRecords(ctx, 1) == 0 && CountMhbMods(ctx) == 3 && OnlyMhb(1);

        // 打出一张被减费的载具：实付折后 1；全局唯一 1 次用完 ⇒ 记录/所有剩余减费/条目清理
        int eBefore = ps.Energy; int idx1 = HandIndex(ctx, 0, v1);
        int code2 = idx1 < 0 ? -99 : RuleCore.PlayCard(ctx, 0, idx1, FreeSlot(ctx, 0)); RuleCore.PumpActionQueues(ctx);
        bool consumeOk = code2 == RuleCodes.OK && SlotOfInstance(ctx, 0, v1) >= 0 && ps.Energy == eBefore - 1 && ps.Energy == 18
            && CountOursRecords(ctx, 0) == 0 && CountMhbMods(ctx) == 0 && CountOursEntries(v1) == 0 && v3.HandEffects.All(e => !IsOurRec(e))
            && C(ctx, 0, v2) == 6 && C(ctx, 0, v3) == 3 && C(ctx, 0, non) == 4 && C(ctx, 0, spell) == 2 && C(ctx, 1, foeV) == 3 && C(ctx, 1, foeNew) == 3 && OnlyMhb(1);
        Ok(entryOk && consumeOk, "AM40.newOwnVehicleDrawGetsDiscount.enemyNewStaysFull.firstDiscountedVehiclePlay.pays1.consumesOnlyUse.clearsAllRemainingAndMods",
           "landed=" + landed3 + "/" + landedE + " v3/newFoe cost=" + C(ctx, 0, v3) + "/" + C(ctx, 1, foeNew) + " modsBeforePlay=" + 3 + " code2=" + code2 + " energy=" + ps.Energy + " recordsAfter=" + CountOursRecords(ctx, 0) + " modsAfter=" + CountMhbMods(ctx) + " v2/v3=" + C(ctx, 0, v2) + "/" + C(ctx, 0, v3) + " " + Counters());
        if (mainOk && entryOk && consumeOk) Covered.Add("AM40");
    }

    // ==================================================================
    //  POS 手牌：GSC54 — 己方全部部队 −3，不限次，回合末到期；打出一张只清该份，其余/新进手仍减
    // ==================================================================
    static void PosGsc54(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "GSC54"); var ctx = Ctx(pool, 812); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var u1 = ctx.NewInstance(SynthUnit("B476_GSC54_U3", 3)); var u2 = ctx.NewInstance(SynthUnit("B476_GSC54_U4", 4)); var tac = ctx.NewInstance(SynthTactic("B476_GSC54_TAC", 2));
        var foeU = ctx.NewInstance(SynthUnit("B476_GSC54_FOE", 3)); var inst = ctx.NewInstance(card);
        ps.Hand.Add(u1); ps.Hand.Add(u2); ps.Hand.Add(tac); ps.Hand.Add(inst); os.Hand.Add(foeU);
        ps.Energy = 20; ps.MaxEnergy = 20; os.Energy = 20; os.MaxEnergy = 20;
        int code = RuleCore.PlayCard(ctx, 0, HandIndex(ctx, 0, inst), -1, null); RuleCore.PumpActionQueues(ctx);
        var rec = FirstOurRec(ctx, 0); var m1 = FirstMhbMod(ctx, u1); var m2 = FirstMhbMod(ctx, u2);
        bool recOk = rec != null && rec.Uses == null && rec.Expire == CardInstance.HandBuffExpiry.EndOfTurn && rec.ExpireTurn == ctx.Turn && rec.Source == RuleCore.StructuredManaHandBuffSourcePrefix + "GSC54" && u1.HandEffects.Contains(rec) && u2.HandEffects.Contains(rec) && !tac.HandEffects.Contains(rec) && !foeU.HandEffects.Contains(rec);
        bool modOk = m1 != null && m2 != null && m1.Delta == -3 && m2.Delta == -3 && m1.ExpireTurn == ctx.Turn && m2.ExpireTurn == ctx.Turn && m1.Player == 0 && m1.HandOf == 0 && m1.Key == "*" && m1.Tag == RuleCore.StructuredManaHandBuffTagPrefix + rec.RecordId && m2.Tag == m1.Tag && !m1.Once;
        bool mainOk = card != null && code == RuleCodes.OK && ps.Energy == 13 && ps.MaxEnergy == 20 && ps.Discard.Count == 1 && ps.Discard[0].Card.Id == "GSC54"
            && C(ctx, 0, u1) == 0 && C(ctx, 0, u2) == 1 && C(ctx, 0, tac) == 2 && C(ctx, 1, foeU) == 3 && C(ctx, 0, u1.Card) == 3 && C(ctx, 0, u2.Card) == 4
            && CountMhbMods(ctx) == 2 && CountOursRecords(ctx, 0) == 1 && CountOursRecords(ctx, 1) == 0 && recOk && modOk && OnlyMhb(1);
        Ok(mainOk, "GSC54.tactic.realPlay.allOwnTroopsMinus3.clampZero.unlimitedUses.untilEOT.spellsEnemyUntouched", "code=" + code + " energy=" + ps.Energy + " costs u1/u2/tac/foe=" + C(ctx, 0, u1) + "/" + C(ctx, 0, u2) + "/" + C(ctx, 0, tac) + "/" + C(ctx, 1, foeU) + " recOk=" + recOk + " modOk=" + modOk + " " + Counters());

        // 打出一张被减费的部队（u2，折后 1）⇒ 只清该份；记录/次数无限仍在，剩余 u1 与新进手部队仍减，敌方新进手不吃
        int idx2 = HandIndex(ctx, 0, u2);
        int code2 = idx2 < 0 ? -98 : RuleCore.PlayCard(ctx, 0, idx2, FreeSlot(ctx, 0)); RuleCore.PumpActionQueues(ctx);
        var u3 = ctx.NewInstance(SynthUnit("B476_GSC54_U5", 5)); bool landed3 = RuleCore.AddCardToHandWithinLimit(ctx, 0, u3);
        var foeNew = ctx.NewInstance(SynthUnit("B476_GSC54_FOE2", 5)); bool landedF = RuleCore.AddCardToHandWithinLimit(ctx, 1, foeNew);
        bool keepOk = code2 == RuleCodes.OK && SlotOfInstance(ctx, 0, u2) >= 0 && ps.Energy == 12 && CountOursEntries(u2) == 0 && CountMhbModsFor(ctx, u2) == 0
            && CountOursRecords(ctx, 0) == 1 && ReferenceEquals(FirstOurRec(ctx, 0), rec) && CountOursEntries(u1) == 1 && C(ctx, 0, u1) == 0
            && landed3 && C(ctx, 0, u3) == 2 && CountOursEntries(u3) == 1 && CountMhbModsFor(ctx, u3) == 1 && landedF && C(ctx, 1, foeNew) == 5 && CountOursEntries(foeNew) == 0 && CountMhbMods(ctx) == 2 && OnlyMhb(1);

        // 回合末：untilEndOfTurn ⇒ 记录与所有剩余减费当场摘，回印价
        EndAndPump(ctx);
        bool endOk = CountOursRecords(ctx, 0) == 0 && CountMhbMods(ctx) == 0 && C(ctx, 0, u1) == 3 && C(ctx, 0, u3) == 5 && C(ctx, 0, tac) == 2 && CountOursEntries(u1) == 0 && CountOursEntries(u3) == 0 && OnlyMhb(1);
        Ok(keepOk && endOk, "GSC54.playOneDiscountedTroop.pays1.onlyThatCopyCleared.recordStaysUnlimited.newTroopGetsDiscount.endTurnExpiresAllRevert",
           "code2=" + code2 + " energy=" + ps.Energy + " records=" + CountOursRecords(ctx, 0) + " u1/u3/u2board=" + C(ctx, 0, u1) + "/" + C(ctx, 0, u3) + " landed=" + landed3 + "/" + landedF + " afterEnd u1/u3/tac=" + C(ctx, 0, u1) + "/" + C(ctx, 0, u3) + "/" + C(ctx, 0, tac) + " mods=" + CountMhbMods(ctx) + " " + Counters());
        if (mainOk && keepOk && endOk) Covered.Add("GSC54");
    }

    // ==================================================================
    //  POS 手牌：SAU60 — 己方「法术类」(cardType20: tactic + defence) −1，限 1 次，**不过期**；打非法术不消耗
    // ==================================================================
    static void PosSau60(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "SAU60"); var ctx = Ctx(pool, 813); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var sT = ctx.NewInstance(SynthTactic("B476_SAU60_TAC1", 1)); var sD = ctx.NewInstance(SynthDefence("B476_SAU60_DEF2", 2)); var unit = ctx.NewInstance(SynthUnit("B476_SAU60_UNIT", 3));
        var eT = ctx.NewInstance(SynthTactic("B476_SAU60_FOETAC", 1)); var inst = ctx.NewInstance(card);
        ps.Hand.Add(sT); ps.Hand.Add(sD); ps.Hand.Add(unit); ps.Hand.Add(inst); os.Hand.Add(eT);
        ps.Energy = 12; ps.MaxEnergy = 12; os.Energy = 12; os.MaxEnergy = 12;
        int code = RuleCore.PlayCard(ctx, 0, HandIndex(ctx, 0, inst), -1, null); RuleCore.PumpActionQueues(ctx);
        var rec = FirstOurRec(ctx, 0); var mT = FirstMhbMod(ctx, sT); var mD = FirstMhbMod(ctx, sD);
        bool recOk = rec != null && rec.RecordId > 0 && rec.Source == RuleCore.StructuredManaHandBuffSourcePrefix + "SAU60" && rec.Uses != null && rec.Uses.Limited && rec.Uses.Left == 1 && rec.Uses.Max == 1
            && rec.Expire == CardInstance.HandBuffExpiry.Never && rec.ExpireTurn == 0 && !rec.Extrinsic && !rec.Permanent && sT.HandEffects.Contains(rec) && sD.HandEffects.Contains(rec) && !unit.HandEffects.Contains(rec) && !eT.HandEffects.Contains(rec);
        bool modOk = mT != null && mD != null && mT.Delta == -1 && mD.Delta == -1 && mT.ExpireTurn == -1 && mD.ExpireTurn == -1 && mT.Player == 0 && mT.HandOf == 0 && mT.Key == "*" && mT.Tag == RuleCore.StructuredManaHandBuffTagPrefix + rec.RecordId && mD.Tag == mT.Tag && !mT.Once;
        bool mainOk = card != null && code == RuleCodes.OK && ps.Energy == 12 && ps.MaxEnergy == 12 && ctx.Vars.ManaBonus(0) == 0 && ps.SpiritStones == 0 && ps.Faith == 0 && ps.QuestPoints == 0
            && C(ctx, 0, sT) == 0 && C(ctx, 0, sD) == 1 && C(ctx, 0, unit) == 3 && C(ctx, 1, eT) == 1 && C(ctx, 0, sT.Card) == 1 && C(ctx, 0, sD.Card) == 2
            && CountMhbMods(ctx) == 2 && CountOursRecords(ctx, 0) == 1 && CountOursRecords(ctx, 1) == 0 && recOk && modOk && ps.Discard.Count == 1 && OnlyMhb(1);
        Ok(mainOk, "SAU60.defence.realPlay.ownTacticsAndDefencesMinus1.neverExpires.limited1.inertManaBuffNotExecuted", "code=" + code + " energy=" + ps.Energy + "/" + ps.MaxEnergy + " spirit=" + ps.SpiritStones + " costs sT/sD/unit/foeTac=" + C(ctx, 0, sT) + "/" + C(ctx, 0, sD) + "/" + C(ctx, 0, unit) + "/" + C(ctx, 1, eT) + " recOk=" + recOk + " modOk=" + modOk + " " + Counters());

        // 打一个不在池内的己方部队（折前 3）：不消耗「下一张法术」；实付 3，记录与两个法术折扣仍在
        int idxU = HandIndex(ctx, 0, unit);
        int codeU = idxU < 0 ? -97 : RuleCore.PlayCard(ctx, 0, idxU, FreeSlot(ctx, 0)); RuleCore.PumpActionQueues(ctx);
        bool unitOk = codeU == RuleCodes.OK && SlotOfInstance(ctx, 0, unit) >= 0 && ps.Energy == 9 && CountOursRecords(ctx, 0) == 1 && CountMhbMods(ctx) == 2 && C(ctx, 0, sT) == 0 && C(ctx, 0, sD) == 1 && OnlyMhb(1);

        // 后进手的己方战术即时 −1；敌方后进战术不吃
        var freshT = ctx.NewInstance(SynthTactic("B476_SAU60_TAC4", 4)); bool landedO = RuleCore.AddCardToHandWithinLimit(ctx, 0, freshT);
        var freshE = ctx.NewInstance(SynthTactic("B476_SAU60_FOETAC4", 4)); bool landedE = RuleCore.AddCardToHandWithinLimit(ctx, 1, freshE);
        bool freshOk = landedO && C(ctx, 0, freshT) == 3 && freshT.HandEffects.Contains(rec) && CountMhbModsFor(ctx, freshT) == 1 && landedE && C(ctx, 1, freshE) == 4 && CountOursEntries(freshE) == 0 && CountOursRecords(ctx, 1) == 0 && CountMhbMods(ctx) == 3 && OnlyMhb(1);

        // 打出被减费的己方战术（1→0）：实付 0；唯一 1 次用完 ⇒ 记录整条摘，其余手牌法术/新进手全部回印价
        int idxT = HandIndex(ctx, 0, sT);
        int codeT = idxT < 0 ? -96 : RuleCore.PlayCard(ctx, 0, idxT, -1, null); RuleCore.PumpActionQueues(ctx);
        bool consumeOk = codeT == RuleCodes.OK && ps.Energy == 9 && ps.Discard.Any(d => ReferenceEquals(d, sT)) && CountOursRecords(ctx, 0) == 0 && CountMhbMods(ctx) == 0
            && CountOursEntries(sD) == 0 && CountOursEntries(freshT) == 0 && C(ctx, 0, sD) == 2 && C(ctx, 0, freshT) == 4 && C(ctx, 1, freshE) == 4 && OnlyMhb(1);
        Ok(unitOk && freshOk && consumeOk, "SAU60.nonSpellUnitPlayDoesNotConsume.newOwnSpellGetsDiscount.enemyNewSpellNot.discountedTacticPays0.consumesUse.removesRecordAllRevert",
           "codeU=" + codeU + " energyAfterU=" + 9 + " landed=" + landedO + "/" + landedE + " freshOwn/enemy=" + C(ctx, 0, freshT) + "/" + C(ctx, 1, freshE) + " codeT=" + codeT + " energy=" + ps.Energy + " records=" + CountOursRecords(ctx, 0) + " mods=" + CountMhbMods(ctx) + " sD/fresh=" + C(ctx, 0, sD) + "/" + C(ctx, 0, freshT) + " " + Counters());
        if (mainOk && unitOk && freshOk && consumeOk) Covered.Add("SAU60");
    }

    // ==================================================================
    //  POS 手牌：TL54 — 己方部队(随从) −2，限 1 次，回合末；后进手部队即时吃上；打该部队（单位路）消耗并清全
    // ==================================================================
    static void PosTl54(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "TL54"); var ctx = Ctx(pool, 814); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var a = ctx.NewInstance(SynthUnit("B476_TL54_A4", 4)); var b = ctx.NewInstance(SynthUnit("B476_TL54_B2", 2)); var tac = ctx.NewInstance(SynthTactic("B476_TL54_TAC", 2));
        var foe = ctx.NewInstance(SynthUnit("B476_TL54_FOE", 4)); var inst = ctx.NewInstance(card);
        ps.Hand.Add(a); ps.Hand.Add(b); ps.Hand.Add(tac); ps.Hand.Add(inst); os.Hand.Add(foe);
        ps.Energy = 15; ps.MaxEnergy = 15; os.Energy = 15; os.MaxEnergy = 15;
        int code = RuleCore.PlayCard(ctx, 0, HandIndex(ctx, 0, inst), -1, null); RuleCore.PumpActionQueues(ctx);
        var rec = FirstOurRec(ctx, 0); var ma = FirstMhbMod(ctx, a); var mb = FirstMhbMod(ctx, b);
        bool recOk = rec != null && rec.Source == RuleCore.StructuredManaHandBuffSourcePrefix + "TL54" && rec.Uses != null && rec.Uses.Limited && rec.Uses.Left == 1 && rec.Uses.Max == 1
            && rec.Expire == CardInstance.HandBuffExpiry.EndOfTurn && rec.ExpireTurn == ctx.Turn && a.HandEffects.Contains(rec) && b.HandEffects.Contains(rec) && !tac.HandEffects.Contains(rec) && !foe.HandEffects.Contains(rec);
        bool modOk = ma != null && mb != null && ma.Delta == -2 && mb.Delta == -2 && ma.ExpireTurn == ctx.Turn && mb.ExpireTurn == ctx.Turn && ma.Player == 0 && ma.HandOf == 0 && ma.Tag == RuleCore.StructuredManaHandBuffTagPrefix + rec.RecordId && mb.Tag == ma.Tag && !ma.Once;
        bool mainOk = card != null && code == RuleCodes.OK && ps.Energy == 15 && ps.MaxEnergy == 15 && ctx.Vars.ManaBonus(0) == 0 && ps.SpiritStones == 0
            && C(ctx, 0, a) == 2 && C(ctx, 0, b) == 0 && C(ctx, 0, tac) == 2 && C(ctx, 1, foe) == 4 && C(ctx, 0, a.Card) == 4 && C(ctx, 0, b.Card) == 2
            && CountMhbMods(ctx) == 2 && CountOursRecords(ctx, 0) == 1 && CountOursRecords(ctx, 1) == 0 && recOk && modOk && OnlyMhb(1);
        Ok(mainOk, "TL54.defence.realPlay.ownTroopsMinus2.clampZero.onlyTroops.limited1.untilEOT.inertManaBuffNotExecuted", "code=" + code + " energy=" + ps.Energy + "/" + ps.MaxEnergy + " costs a/b/tac/foe=" + C(ctx, 0, a) + "/" + C(ctx, 0, b) + "/" + C(ctx, 0, tac) + "/" + C(ctx, 1, foe) + " recOk=" + recOk + " modOk=" + modOk + " " + Counters());

        var c = ctx.NewInstance(SynthUnit("B476_TL54_C3", 3)); bool landedO = RuleCore.AddCardToHandWithinLimit(ctx, 0, c);
        var foeNew = ctx.NewInstance(SynthUnit("B476_TL54_FOE3", 3)); bool landedE = RuleCore.AddCardToHandWithinLimit(ctx, 1, foeNew);
        bool freshOk = landedO && C(ctx, 0, c) == 1 && c.HandEffects.Contains(rec) && CountMhbModsFor(ctx, c) == 1 && landedE && C(ctx, 1, foeNew) == 3 && CountMhbMods(ctx) == 3 && OnlyMhb(1);

        // 打出后进手的那张部队 c（3→1）走单位路 ApplyHandBuffs：实付 1；唯一一次用完 ⇒ 记录/所有减费/条目清，a/b 回印价
        int eBefore = ps.Energy; int idxC = HandIndex(ctx, 0, c);
        int codeC = idxC < 0 ? -95 : RuleCore.PlayCard(ctx, 0, idxC, FreeSlot(ctx, 0)); RuleCore.PumpActionQueues(ctx);
        bool consumeOk = codeC == RuleCodes.OK && SlotOfInstance(ctx, 0, c) >= 0 && ps.Energy == eBefore - 1 && ps.Energy == 14
            && CountOursRecords(ctx, 0) == 0 && CountMhbMods(ctx) == 0 && CountOursEntries(a) == 0 && CountOursEntries(b) == 0 && CountOursEntries(c) == 0
            && C(ctx, 0, a) == 4 && C(ctx, 0, b) == 2 && C(ctx, 0, tac) == 2 && C(ctx, 1, foeNew) == 3 && OnlyMhb(1);
        Ok(freshOk && consumeOk, "TL54.newOwnTroopGetsDiscount.enemyNewTroopNot.playFreshDiscountedTroopPays1.consumesOnlyUse.clearsRecordAndAllMods.remainingRevert",
           "landed=" + landedO + "/" + landedE + " c/foe=" + C(ctx, 0, c) + "/" + C(ctx, 1, foeNew) + " codeC=" + codeC + " energy=" + ps.Energy + " records=" + CountOursRecords(ctx, 0) + " mods=" + CountMhbMods(ctx) + " a/b/tac after=" + C(ctx, 0, a) + "/" + C(ctx, 0, b) + "/" + C(ctx, 0, tac) + " " + Counters());
        if (mainOk && freshOk && consumeOk) Covered.Add("TL54");
    }

    // ==================================================================
    //  POS 手牌：UM53 — 己方任意牌(部队+战术/防御) −1，限 1 次，回合末；战术路消耗（本族新钩子）
    // ==================================================================
    static void PosUm53(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "UM53"); var ctx = Ctx(pool, 815); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var u = ctx.NewInstance(SynthUnit("B476_UM53_U3", 3)); var t = ctx.NewInstance(SynthTactic("B476_UM53_T2", 2)); var d = ctx.NewInstance(SynthDefence("B476_UM53_D1", 1));
        var eU = ctx.NewInstance(SynthUnit("B476_UM53_FOEU", 3)); var eT = ctx.NewInstance(SynthTactic("B476_UM53_FOET", 2)); var inst = ctx.NewInstance(card);
        ps.Hand.Add(u); ps.Hand.Add(t); ps.Hand.Add(d); ps.Hand.Add(inst); os.Hand.Add(eU); os.Hand.Add(eT);
        ps.Energy = 12; ps.MaxEnergy = 12; os.Energy = 12; os.MaxEnergy = 12;
        int code = RuleCore.PlayCard(ctx, 0, HandIndex(ctx, 0, inst), -1, null); RuleCore.PumpActionQueues(ctx);
        var rec = FirstOurRec(ctx, 0); var mu = FirstMhbMod(ctx, u); var mt = FirstMhbMod(ctx, t); var md = FirstMhbMod(ctx, d);
        bool recOk = rec != null && rec.Source == RuleCore.StructuredManaHandBuffSourcePrefix + "UM53" && rec.Uses != null && rec.Uses.Limited && rec.Uses.Left == 1 && rec.Uses.Max == 1
            && rec.Expire == CardInstance.HandBuffExpiry.EndOfTurn && rec.ExpireTurn == ctx.Turn && u.HandEffects.Contains(rec) && t.HandEffects.Contains(rec) && d.HandEffects.Contains(rec) && !eU.HandEffects.Contains(rec) && !eT.HandEffects.Contains(rec);
        bool modOk = mu != null && mt != null && md != null && mu.Delta == -1 && mt.Delta == -1 && md.Delta == -1 && mu.ExpireTurn == ctx.Turn && mt.Tag == mu.Tag && md.Tag == mu.Tag && mu.Tag == RuleCore.StructuredManaHandBuffTagPrefix + rec.RecordId && mu.Player == 0 && mu.HandOf == 0;
        bool mainOk = card != null && code == RuleCodes.OK && ps.Energy == 12 && ps.MaxEnergy == 12 && ctx.Vars.ManaBonus(0) == 0 && ps.SpiritStones == 0
            && C(ctx, 0, u) == 2 && C(ctx, 0, t) == 1 && C(ctx, 0, d) == 0 && C(ctx, 1, eU) == 3 && C(ctx, 1, eT) == 2 && C(ctx, 0, u.Card) == 3
            && CountMhbMods(ctx) == 3 && CountOursRecords(ctx, 0) == 1 && CountOursRecords(ctx, 1) == 0 && recOk && modOk && OnlyMhb(1);
        Ok(mainOk, "UM53.defence.realPlay.ownAnyCardMinus1.unitsTacticsDefences.onlyOwnHand.limited1.untilEOT.inertManaBuffNotExecuted", "code=" + code + " energy=" + ps.Energy + "/" + ps.MaxEnergy + " costs u/t/d/eU/eT=" + C(ctx, 0, u) + "/" + C(ctx, 0, t) + "/" + C(ctx, 0, d) + "/" + C(ctx, 1, eU) + "/" + C(ctx, 1, eT) + " recOk=" + recOk + " modOk=" + modOk + " " + Counters());

        var freshT = ctx.NewInstance(SynthTactic("B476_UM53_T3", 3)); bool landedO = RuleCore.AddCardToHandWithinLimit(ctx, 0, freshT);
        var freshE = ctx.NewInstance(SynthTactic("B476_UM53_ET3", 3)); bool landedE = RuleCore.AddCardToHandWithinLimit(ctx, 1, freshE);
        bool freshOk = landedO && C(ctx, 0, freshT) == 2 && freshT.HandEffects.Contains(rec) && CountMhbMods(ctx) == 4 && landedE && C(ctx, 1, freshE) == 3 && CountOursEntries(freshE) == 0 && CountOursRecords(ctx, 1) == 0 && OnlyMhb(1);

        // 打出被减费的战术 t（2→1）走 PlayTacticCore 后的本族钩子：实付 1；唯一一次用完 ⇒ 记录/剩余所有手牌减费/条目清
        int eBefore = ps.Energy; int idxT = HandIndex(ctx, 0, t);
        int codeT = idxT < 0 ? -94 : RuleCore.PlayCard(ctx, 0, idxT, -1, null); RuleCore.PumpActionQueues(ctx);
        bool consumeOk = codeT == RuleCodes.OK && ps.Discard.Any(x => ReferenceEquals(x, t)) && ps.Energy == eBefore - 1 && ps.Energy == 11
            && CountOursRecords(ctx, 0) == 0 && CountMhbMods(ctx) == 0 && CountOursEntries(u) == 0 && CountOursEntries(d) == 0 && CountOursEntries(freshT) == 0
            && C(ctx, 0, u) == 3 && C(ctx, 0, d) == 1 && C(ctx, 0, freshT) == 3 && C(ctx, 1, eU) == 3 && C(ctx, 1, freshE) == 3 && OnlyMhb(1);
        Ok(freshOk && consumeOk, "UM53.newOwnCardGetsDiscount.enemyNewNot.discountedTacticPays1.viaTacticPlayedHook.consumesUse.clearsRecordAndAllMods.remainingRevert",
           "landed=" + landedO + "/" + landedE + " freshOwn/enemy=" + C(ctx, 0, freshT) + "/" + C(ctx, 1, freshE) + " codeT=" + codeT + " energy=" + ps.Energy + " records=" + CountOursRecords(ctx, 0) + " mods=" + CountMhbMods(ctx) + " u/d/fresh after=" + C(ctx, 0, u) + "/" + C(ctx, 0, d) + "/" + C(ctx, 0, freshT) + " " + Counters());
        if (mainOk && freshOk && consumeOk) Covered.Add("UM53");
    }

    // ==================================================================
    //  EDGE：上限/封顶/叠加/到期/离手/重置/新进残段
    // ==================================================================
    static void SectionEdges(List<CardDef> pool)
    {
        // 1) AM46 在满能量时打出：先付费后回满，refill 不会溢出上限。
        ResetCounters();
        { var card = Get(pool, "AM46"); var ctx = Ctx(pool, 821); var ps = ctx.Players[0]; var inst = ctx.NewInstance(card); ps.Hand.Add(inst); ps.Energy = 10; ps.MaxEnergy = 10;
          int code = RuleCore.PlayCard(ctx, 0, 0, -1, null); RuleCore.PumpActionQueues(ctx);
          bool ok = code == RuleCodes.OK && ps.Energy == 10 && ps.MaxEnergy == 10 && ctx.Vars.ManaBonus(0) == 0 && OnlyMhb(1);
          Ok(ok, "EDGE.refill.AM46.startAtCap.afterPaying4.refillsBackTo10.notBeyond", "code=" + code + " E/M=" + ps.Energy + "/" + ps.MaxEnergy + " " + Counters()); }

        // 2) GSC63 在满能量时打出（费 0）：RefillOneMana 见 unused==total 不动，仍 10/10。
        ResetCounters();
        { var card = Get(pool, "GSC63"); var ctx = Ctx(pool, 822); var ps = ctx.Players[0]; var inst = ctx.NewInstance(card); ps.Hand.Add(inst); ps.Energy = 10; ps.MaxEnergy = 10;
          int code = RuleCore.PlayCard(ctx, 0, 0, -1, null); RuleCore.PumpActionQueues(ctx);
          bool ok = code == RuleCodes.OK && ps.Energy == 10 && ps.MaxEnergy == 10 && ctx.Vars.ManaBonus(0) == 0 && OnlyMhb(1);
          Ok(ok, "EDGE.refill.GSC63.atCap.noOverflow.stays10of10", "code=" + code + " E/M=" + ps.Energy + "/" + ps.MaxEnergy + " " + Counters()); }

        // 3) UM32 近上限：9/10 → 付费 1 → 8/10 → 逐点 +1、+1：9、10（第二次到顶，不是 11）。
        ResetCounters();
        { var card = Get(pool, "UM32"); var ctx = Ctx(pool, 823); var ps = ctx.Players[0]; var inst = ctx.NewInstance(card); ps.Hand.Add(inst); ps.Energy = 9; ps.MaxEnergy = 10;
          int code = RuleCore.PlayCard(ctx, 0, 0, -1, null); RuleCore.PumpActionQueues(ctx);
          bool ok = code == RuleCodes.OK && ps.Energy == 10 && ps.MaxEnergy == 10 && ctx.Vars.ManaBonus(0) == 0 && OnlyMhb(1);
          Ok(ok, "EDGE.refill.UM32.nearCap.9pay1to8.refill2clampsAtMax10.not11", "code=" + code + " E/M=" + ps.Energy + "/" + ps.MaxEnergy + " " + Counters()); }

        // 4) DA61 两张叠加：create-only 各 +1 上限/永久 bonus；当前只各扣自己的费用，不受 create 影响。
        ResetCounters();
        { var card = Get(pool, "DA61"); var ctx = Ctx(pool, 824); var ps = ctx.Players[0]; var a = ctx.NewInstance(card); var b = ctx.NewInstance(card); ps.Hand.Add(a); ps.Hand.Add(b); ps.Energy = 10; ps.MaxEnergy = 10;
          int c1 = RuleCore.PlayCard(ctx, 0, 0, -1, null); RuleCore.PumpActionQueues(ctx);
          int c2 = RuleCore.PlayCard(ctx, 0, 0, -1, null); RuleCore.PumpActionQueues(ctx);
          bool ok = c1 == RuleCodes.OK && c2 == RuleCodes.OK && ps.MaxEnergy == 12 && ps.Energy == 4 && ctx.Vars.ManaBonus(0) == 2 && ctx.Players[1].MaxEnergy == 10 && ctx.Players[1].Energy == 10 && OnlyMhb(2);
          Ok(ok, "EDGE.create.DA61.twoCopies.stackBonusPlus2.max12.energyOnlyPaidCosts4of10.enemyUntouched", "c=" + c1 + "/" + c2 + " E/M=" + ps.Energy + "/" + ps.MaxEnergy + " bonus=" + ctx.Vars.ManaBonus(0) + " " + Counters()); }

        // 5) SAU60 不过期：跨两个回合末与对手回合，记录/减费仍在；P0 下回合新进手战术照样 −1。
        ResetCounters();
        { var card = Get(pool, "SAU60"); var ctx = Ctx(pool, 825); var ps = ctx.Players[0]; var t = ctx.NewInstance(SynthTactic("B476_EDGE_SAU_T1", 1)); var inst = ctx.NewInstance(card); ps.Hand.Add(t); ps.Hand.Add(inst); ps.Energy = 10; ps.MaxEnergy = 10;
          int code = RuleCore.PlayCard(ctx, 0, 1, -1, null); RuleCore.PumpActionQueues(ctx);
          bool a0 = code == RuleCodes.OK && C(ctx, 0, t) == 0 && CountOursRecords(ctx, 0) == 1 && CountMhbMods(ctx) == 1;
          EndAndPump(ctx); bool a1 = ctx.Active == 1 && CountOursRecords(ctx, 0) == 1 && C(ctx, 0, t) == 0 && CountMhbMods(ctx) == 1;
          BeginAndPump(ctx); bool a2 = ctx.Active == 1 && CountOursRecords(ctx, 0) == 1 && C(ctx, 0, t) == 0 && CountMhbMods(ctx) == 1;
          EndAndPump(ctx); bool a3 = CountOursRecords(ctx, 0) == 1 && C(ctx, 0, t) == 0 && CountMhbMods(ctx) == 1;
          BeginAndPump(ctx); bool a4 = ctx.Active == 0 && ps.TurnCount >= 2 && CountOursRecords(ctx, 0) == 1 && C(ctx, 0, t) == 0 && CountMhbMods(ctx) == 1;
          var late = ctx.NewInstance(SynthTactic("B476_EDGE_SAU_LATE", 3)); bool landed = RuleCore.AddCardToHandWithinLimit(ctx, 0, late);
          bool a5 = landed && C(ctx, 0, late) == 2 && CountMhbMods(ctx) == 2 && OnlyMhb(1);
          Ok(a0 && a1 && a2 && a3 && a4 && a5, "EDGE.hand.SAU60.neverExpires.acrossEndTurnsAndEnemyTurn.newLateSpellStillDiscounted", "a=" + a0 + a1 + a2 + a3 + a4 + a5 + " turn=" + ctx.Turn + " active=" + ctx.Active + " costT/late=" + C(ctx, 0, t) + "/" + C(ctx, 0, late) + " records=" + CountOursRecords(ctx, 0) + " mods=" + CountMhbMods(ctx) + " " + Counters()); }

        // 6) AM40 两张叠加：载具印 3 −2 −2 = −1 ⇒ 夹 0；两条独立记录/两个共享盒；打出该载具付 0，同时消耗两个盒并整批清。
        ResetCounters();
        { var card = Get(pool, "AM40"); var veh = Get(pool, "DA10"); var ctx = Ctx(pool, 826); var ps = ctx.Players[0]; var v = ctx.NewInstance(veh); var vOther = ctx.NewInstance(Get(pool, "DA29")); var a1 = ctx.NewInstance(card); var a2 = ctx.NewInstance(card);
          ps.Hand.Add(v); ps.Hand.Add(vOther); ps.Hand.Add(a1); ps.Hand.Add(a2); ps.Energy = 20; ps.MaxEnergy = 20;
          int c1 = RuleCore.PlayCard(ctx, 0, HandIndex(ctx, 0, a1), -1, null); RuleCore.PumpActionQueues(ctx);
          int c2 = RuleCore.PlayCard(ctx, 0, HandIndex(ctx, 0, a2), -1, null); RuleCore.PumpActionQueues(ctx);
          bool mid = c1 == RuleCodes.OK && c2 == RuleCodes.OK && ps.Energy == 18 && C(ctx, 0, v) == 0 && C(ctx, 0, vOther) == 2 && CountMhbModsFor(ctx, v) == 2 && CountMhbModsFor(ctx, vOther) == 2 && CountMhbMods(ctx) == 4 && CountOursRecords(ctx, 0) == 2 && v.HandEffects.Count(IsOurRec) == 2 && OnlyMhb(2);
          int eBefore = ps.Energy; int idxV = HandIndex(ctx, 0, v);
          int c3 = idxV < 0 ? -93 : RuleCore.PlayCard(ctx, 0, idxV, FreeSlot(ctx, 0)); RuleCore.PumpActionQueues(ctx);
          bool after = c3 == RuleCodes.OK && ps.Energy == eBefore && SlotOfInstance(ctx, 0, v) >= 0 && CountOursRecords(ctx, 0) == 0 && CountMhbMods(ctx) == 0 && C(ctx, 0, vOther) == 6 && OnlyMhb(2);
          Ok(mid && after, "EDGE.hand.AM40.twoCasts.stackMinus4.clamp0.vehiclePays0.consumesBothBoxes.clearsBothRecords.otherVehicleReverts", "c=" + c1 + "/" + c2 + "/" + c3 + " energy=" + ps.Energy + " mods=" + CountMhbMods(ctx) + " records=" + CountOursRecords(ctx, 0) + " otherCost=" + C(ctx, 0, vOther) + " " + Counters()); }

        // 7) 既有 CardScript.RemoveCostEffects（销毁式离手原语）：摘该份 Tagged CostMod 并摘该份的本族条目；记录表/别的牌仍减；次数不核销。
        ResetCounters();
        { var card = Get(pool, "GSC54"); var ctx = Ctx(pool, 827); var ps = ctx.Players[0]; var x = ctx.NewInstance(SynthUnit("B476_EDGE_RM_X", 4)); var y = ctx.NewInstance(SynthUnit("B476_EDGE_RM_Y", 3)); var inst = ctx.NewInstance(card); ps.Hand.Add(x); ps.Hand.Add(y); ps.Hand.Add(inst); ps.Energy = 15; ps.MaxEnergy = 15;
          int code = RuleCore.PlayCard(ctx, 0, 2, -1, null); RuleCore.PumpActionQueues(ctx);
          bool before = code == RuleCodes.OK && C(ctx, 0, x) == 1 && C(ctx, 0, y) == 0 && CountMhbMods(ctx) == 2 && CountOursEntries(x) == 1;
          int removed = RuleCore.RemoveCostEffects(ctx, x);
          bool after = removed == 1 && C(ctx, 0, x) == 4 && CountOursEntries(x) == 0 && CountMhbModsFor(ctx, x) == 0 && C(ctx, 0, y) == 0 && CountOursEntries(y) == 1 && CountOursRecords(ctx, 0) == 1 && CountMhbMods(ctx) == 1 && OnlyMhb(1);
          Ok(before && after, "EDGE.hand.RemoveCostEffects.onDiscountedCard.restoresItsPrintedCost.dropsItsEntry.recordsAndOtherCardsDiscountedRemain", "removed=" + removed + " x/y cost=" + C(ctx, 0, x) + "/" + C(ctx, 0, y) + " xEntries=" + CountOursEntries(x) + " yEntries=" + CountOursEntries(y) + " records=" + CountOursRecords(ctx, 0) + " mods=" + CountMhbMods(ctx) + " " + Counters()); }

        // 8) Reset（偷/回手/变身走 ResetHandCardToValuesInHand 同一行钩子）：摘该份条目与 Tagged CostMod，不核销次数；别的牌仍减。
        ResetCounters();
        { var card = Get(pool, "UM53"); var ctx = Ctx(pool, 828); var ps = ctx.Players[0]; var x = ctx.NewInstance(SynthTactic("B476_EDGE_RST_X", 2)); var y = ctx.NewInstance(SynthUnit("B476_EDGE_RST_Y", 3)); var inst = ctx.NewInstance(card); ps.Hand.Add(x); ps.Hand.Add(y); ps.Hand.Add(inst); ps.Energy = 10; ps.MaxEnergy = 10;
          int code = RuleCore.PlayCard(ctx, 0, 2, -1, null); RuleCore.PumpActionQueues(ctx);
          var rec = FirstOurRec(ctx, 0);
          int ec = CountOursEntries(x); int mc = CountMhbModsFor(ctx, x);
          bool before = code == RuleCodes.OK && C(ctx, 0, x) == 1 && C(ctx, 0, y) == 2 && ec == 1 && mc == 1 && rec != null && rec.Uses.Left == 1;
          RuleCore.StructuredManaHandBuffResetForInstance(ctx, x);
          bool after = C(ctx, 0, x) == 2 && CountOursEntries(x) == 0 && CountMhbModsFor(ctx, x) == 0 && CountOursRecords(ctx, 0) == 1 && rec.Uses.Left == 1 && C(ctx, 0, y) == 2 && CountOursEntries(y) == 1 && CountMhbModsFor(ctx, y) == 1 && OnlyMhb(1);
          Ok(before && after, "EDGE.hand.ResetForInstance.clearsThatCopyEntryAndModOnly.noUseConsumed.recordAndOtherCardsRemain", "before=" + before + " after=" + after + " x/y cost=" + C(ctx, 0, x) + "/" + C(ctx, 0, y) + " xEntries=" + CountOursEntries(x) + " yEntries=" + CountOursEntries(y) + " xMods=" + CountMhbModsFor(ctx, x) + " yMods=" + CountMhbModsFor(ctx, y) + " usesLeft=" + (rec == null ? -1 : rec.Uses.Left) + " " + Counters()); }

        // 9) 触发入口单通道：DA10 numeric 正例已走；再验 DA4/DA6/DA9 用**数值 trigger**也到本族（0/120/580），而 kw 行对别的 trigger/关键词不 owned 已在 DATA。此处验 keyword 大小写不匹配不接管。
        ResetCounters();
        { var ctx = Ctx(pool, 829); var da6 = Get(pool, "DA6"); var c = PlaceReady(ctx, 0, 2, da6); ctx.Players[0].QuestPoints = 0;
          bool firedUpper = RuleCore.FireTriggerAtForTest(ctx, c, "slay", 0, 2); RuleCore.PumpActionQueues(ctx);
          bool ok = firedUpper && ctx.Players[0].QuestPoints == 1 && OnlyMhb(1);
          Ok(ok, "EDGE.trigger.DA6.keywordPathSecondTrigger.repeatableOwnedCount1", "fired=" + firedUpper + " qp=" + ctx.Players[0].QuestPoints + " " + Counters()); }

        // 10) 任务点 +1 不动 manaBonus/上限；DA10 数值路触发两次则点数 +2（每次独立执行计数2）。
        ResetCounters();
        { var ctx = Ctx(pool, 830); var da10 = Get(pool, "DA10"); var c = PlaceReady(ctx, 0, 2, da10); var foe = PlaceReady(ctx, 1, 2, SynthUnit("B476_EDGE_DA10_FOE", 1, 1, 9)); var ps = ctx.Players[0]; ps.QuestPoints = 0; ps.Energy = 10; ps.MaxEnergy = 10;
          bool f1 = RuleCore.FireTriggerByNumberForTest(ctx, c, 120, 0, 2, c, foe); RuleCore.PumpActionQueues(ctx);
          bool f2 = RuleCore.FireTriggerByNumberForTest(ctx, c, 120, 0, 2, c, foe); RuleCore.PumpActionQueues(ctx);
          bool ok = f1 && f2 && ps.QuestPoints == 2 && ps.QuestMilestone == 0 && ps.Energy == 10 && ps.MaxEnergy == 10 && ctx.Vars.ManaBonus(0) == 0 && OnlyMhb(2);
          Ok(ok, "EDGE.quest.DA10.numericTriggerTwice.questPlus2.repeatable.noManaChange", "fired=" + f1 + "/" + f2 + " qp=" + ps.QuestPoints + " bonus=" + ctx.Vars.ManaBonus(0) + " " + Counters()); }
    }

    // ==================================================================
    //  旧主真实入口回归：新外层战术分叉 + 新回退不得截断既有 owner
    // ==================================================================
    static void RegressionEarlierOwners(List<CardDef> pool)
    {
        ResetCounters();
        var bl54 = Get(pool, "BL54");
        var ctx = Ctx(pool, 505); var ps = ctx.Players[0];
        var ally = ctx.NewInstance(SynthUnit("B476_REG_ALLY", 1, 0, 20)); var blInst = ctx.NewInstance(bl54);
        ps.Hand.Add(ally); ps.Hand.Add(blInst); ps.Energy = 10; ps.MaxEnergy = 10;
        var allyU = new UnitState(ally, false) { Exhausted = false }; allyU.DeployedTurn = ctx.Turn; allyU.PlayOrder = ctx.TakePlayOrder(); allyU.SetOwnerSeat(0); ctx.Players[0].Board[2] = allyU;
        int code = RuleCore.PlayCard(ctx, 0, HandIndex(ctx, 0, blInst), -1, allyU); RuleCore.PumpActionQueues(ctx);
        Ok(bl54 != null && code == RuleCodes.OK && MhbExec == 0 && CostExec == 0 && ScbExec == 1 && PilotExec == 0 && DrawExec == 0 && ps.Discard.Count == 1,
           "REG.tacticWrapper.fallsThroughToWave1.BL54.scbOnce.mhbZero", "code=" + code + " " + Counters());

        ResetCounters();
        var bl42 = Get(pool, "BL42");
        var ctx2 = Ctx(pool, 506); var ps2 = ctx2.Players[0];
        var b42 = ctx2.NewInstance(bl42); ps2.Hand.Add(b42); ps2.Energy = 10; ps2.MaxEnergy = 10;
        int code2 = RuleCore.PlayCard(ctx2, 0, 0, -1, null); RuleCore.PumpActionQueues(ctx2);
        Ok(bl42 != null && code2 == RuleCodes.OK && MhbExec == 0 && CostExec == 0 && ScbExec == 0 && W3Exec == 1 && PilotExec == 0 && DrawExec == 0,
           "REG.tacticWrapper.fallsThroughWave2Wave1ToB02Wave3.BL42.w3Once.mhbZero", "code=" + code2 + " " + Counters());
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
            bool owned = MhbOwnsAny(card);
            detail = "installed=" + installed + " ownedAny=" + owned + " label=" + label;
            return installed && card != null && !owned;
        }
        finally { CardAbilitiesTruth.InstallFromJson(original); }
    }

    static void SectionDrift(List<CardDef> pool, string original)
    {
        string d;
        // ── 资源行：数量/旗标/触发/头字段/外族载荷 ──
        Ok(DriftRejected(pool, original, "ASH55", "\"manaAmount\":2,\"friendlyPlayer\":1,\"createMana\":1,\"refillMana\":1,\"spiritStoneMana\":1", "\"manaAmount\":3,\"friendlyPlayer\":1,\"createMana\":1,\"refillMana\":1,\"spiritStoneMana\":1", "ASH55 amount 2→3", out d), "DRIFT.ASH55.amount2to3.notOwned", d);
        Ok(DriftRejected(pool, original, "ASH55", ",\"spiritStoneMana\":1}}", "}}", "ASH55 drop spiritStone flag", out d), "DRIFT.ASH55.spiritFlagDropped.notOwned", d);
        Ok(DriftRejected(pool, original, "ASH55", "\"spiritStoneMana\":1}}", "\"spiritStoneMana\":1,\"faithMana\":1}}", "ASH55 add faith flag", out d), "DRIFT.ASH55.addFaithFlag.notOwned", d);
        Ok(DriftRejected(pool, original, "ASH51", "\"manaAmount\":5", "\"manaAmount\":4", "ASH51 amount 5→4", out d), "DRIFT.ASH51.amount5to4.notOwned", d);
        Ok(DriftRejected(pool, original, "AM46", "\"manaAmount\":100", "\"manaAmount\":99", "AM46 amount 100→99", out d), "DRIFT.AM46.amount100to99.notOwned", d);
        Ok(DriftRejected(pool, original, "AM46", "\"manaAmount\":100,\"friendlyPlayer\":1,\"refillMana\":1", "\"manaAmount\":100,\"friendlyPlayer\":1,\"refillMana\":1,\"createMana\":1", "AM46 add create flag (create+refill different semantics)", out d), "DRIFT.AM46.addCreateFlag.notOwned", d);
        Ok(DriftRejected(pool, original, "GSC63", "\"manaAmount\":1,\"friendlyPlayer\":1,\"refillMana\":1", "\"manaAmount\":0,\"friendlyPlayer\":1,\"refillMana\":1", "GSC63 amount 1→0", out d), "DRIFT.GSC63.amount1toZero.notOwned", d);
        Ok(DriftRejected(pool, original, "UM32", "\"manaAmount\":2", "\"manaAmount\":3", "UM32 amount 2→3", out d), "DRIFT.UM32.amount2to3.notOwned", d);
        Ok(DriftRejected(pool, original, "DA61", "\"createMana\":1}}", "\"createMana\":1,\"refillMana\":1}}", "DA61 add refill flag", out d), "DRIFT.DA61.addRefillFlag.notOwned", d);
        Ok(DriftRejected(pool, original, "DA61", ",\"targetCriteria\":{\"targetsAffected\":20}", "", "DA61 drop truth targetCriteria ta20", out d), "DRIFT.DA61.dropTargetCriteria.notOwned", d);
        Ok(DriftRejected(pool, original, "DA4", "\"questPoints\":1", "\"questPoints\":0", "DA4 questPoints flag→0", out d), "DRIFT.DA4.questFlagDropped.notOwned", d);
        Ok(DriftRejected(pool, original, "DA4", "\"playersAffected\":10,", "", "DA4 drop playersAffected10", out d), "DRIFT.DA4.paDropped.notOwned", d);
        Ok(DriftRejected(pool, original, "DA6", "\"trigger\":120", "\"trigger\":121", "DA6 trigger 120→121", out d), "DRIFT.DA6.trigger120to121.notOwned", d);
        Ok(DriftRejected(pool, original, "DA9", "\"chosenAbility\":60", "\"chosenAbility\":61", "DA9 ca 60→61", out d), "DRIFT.DA9.ca60to61.notOwned", d);
        Ok(DriftRejected(pool, original, "DA10", "\"manaAmount\":1,\"friendlyPlayer\":1,\"questPoints\":1", "\"manaAmount\":2,\"friendlyPlayer\":1,\"questPoints\":1", "DA10 amount 1→2", out d), "DRIFT.DA10.amount1to2.notOwned", d);
        // ── 手牌行：costChange/until/uses/playersAffected/criteria/keyword/buffType/extrinsic + 惰性死字段 ──
        Ok(DriftRejected(pool, original, "AM40", "\"untilEndOfTurn\":1,\"buffType\":2,\"costChange\":-2", "\"untilEndOfTurn\":1,\"buffType\":2,\"costChange\":-3", "AM40 costChange −2→−3", out d), "DRIFT.AM40.costMinus2toMinus3.notOwned", d);
        Ok(DriftRejected(pool, original, "AM40", "\"untilEndOfTurn\":1,\"buffType\":2,\"costChange\":-2", "\"untilEndOfTurn\":1,\"buffType\":1,\"costChange\":-2", "AM40 buffType 2→1", out d), "DRIFT.AM40.buffType2to1.notOwned", d);
        Ok(DriftRejected(pool, original, "AM40", "\"untilEndOfTurn\":1,\"buffType\":2,\"costChange\":-2", "\"untilEndOfTurn\":1,\"buffType\":2,\"costChange\":-2,\"extrinsic\":1", "AM40 add extrinsic=1", out d), "DRIFT.AM40.extrinsic.notOwned", d);
        Ok(DriftRejected(pool, original, "AM40", "\"untilEndOfTurn\":1,\"buffType\":2,\"costChange\":-2", "\"untilPlayerTurnStart\":1,\"buffType\":2,\"costChange\":-2", "AM40 untilEndOfTurn→untilPlayerTurnStart", out d), "DRIFT.AM40.untilKindChanged.notOwned", d);
        Ok(DriftRejected(pool, original, "AM40", "\"limitedUses\":1,\"numberOfUses\":1", "\"limitedUses\":0,\"numberOfUses\":1", "AM40 limitedUses 1→0", out d), "DRIFT.AM40.unlimitedToggleOff.notOwned", d);
        Ok(DriftRejected(pool, original, "AM40", "\"limitedUses\":1,\"numberOfUses\":1", "\"limitedUses\":1,\"numberOfUses\":2", "AM40 numberOfUses 1→2", out d), "DRIFT.AM40.numUses1to2.notOwned", d);
        Ok(DriftRejected(pool, original, "AM40", "\"keywordFilter\":10}}", "\"keywordFilter\":5}}", "AM40 keywordFilter 10(Vehicle)→5(Infantry)", out d), "DRIFT.AM40.keywordFilter.notOwned", d);
        Ok(DriftRejected(pool, original, "AM40", "\"playersAffected\":10,\"handBuff\"", "\"playersAffected\":0,\"handBuff\"", "AM40 logic-level pa10→0", out d), "DRIFT.AM40.logicPa.notOwned", d);
        Ok(DriftRejected(pool, original, "GSC54", "\"costChange\":-3", "\"costChange\":-2", "GSC54 cost −3→−2", out d), "DRIFT.GSC54.costMinus3toMinus2.notOwned", d);
        Ok(DriftRejected(pool, original, "GSC54", "\"handBuff\":{\"cardEffect\":{\"untilEndOfTurn\":1,\"buffType\":2,\"costChange\":-3},\"playersAffected\":10,", "\"handBuff\":{\"cardEffect\":{\"untilEndOfTurn\":1,\"buffType\":2,\"costChange\":-3},\"playersAffected\":10,\"limitedUses\":1,\"numberOfUses\":1,", "GSC54 add limitedUses to unlimited row", out d), "DRIFT.GSC54.addLimitedUses.notOwned", d);
        Ok(DriftRejected(pool, original, "GSC54", "\"buffType\":2,\"costChange\":-3", "\"buffType\":2,\"costChange\":-3,\"doNotStack\":1", "GSC54 add truth doNotStack=1", out d), "DRIFT.GSC54.doNotStack.notOwned", d);
        Ok(DriftRejected(pool, original, "SAU60", "\"buffType\":2,\"costChange\":-1", "\"buffType\":2,\"costChange\":-2", "SAU60 cost −1→−2", out d), "DRIFT.SAU60.costMinus1toMinus2.notOwned", d);
        Ok(DriftRejected(pool, original, "SAU60", "\"cardEffect\":{\"buffType\":2,\"costChange\":-1},\"limitedUses\":1", "\"cardEffect\":{\"buffType\":2,\"costChange\":-1},\"limitedUses\":0", "SAU60 limitedUses 1→0 (would become permanent unlimited)", out d), "DRIFT.SAU60.limitedUses1to0.notOwned", d);
        Ok(DriftRejected(pool, original, "SAU60", ",\"manaBuff\":{\"manaAmount\":1,\"friendlyPlayer\":1,\"refillMana\":1}", "", "SAU60 drop inert manaBuff (truth drift)", out d), "DRIFT.SAU60.inertManaDropped.notOwned", d);
        Ok(DriftRejected(pool, original, "SAU60", "\"targetCriteria\":{\"targetsAffected\":50,\"friendlyUnits\":1,\"includeSpells\":1}", "\"targetCriteria\":{\"targetsAffected\":50,\"friendlyUnits\":1,\"includeMinions\":1}", "SAU60 hand criteria spells→minions", out d), "DRIFT.SAU60.criteriaTypeChanged.notOwned", d);
        Ok(DriftRejected(pool, original, "TL54", "\"costChange\":-2", "\"costChange\":-3", "TL54 cost −2→−3", out d), "DRIFT.TL54.costMinus2toMinus3.notOwned", d);
        Ok(DriftRejected(pool, original, "TL54", "\"untilEndOfTurn\":1,\"buffType\":2,\"costChange\":-2", "\"buffType\":2,\"costChange\":-2", "TL54 drop untilEndOfTurn (would become permanent limited)", out d), "DRIFT.TL54.untilDropped.notOwned", d);
        Ok(DriftRejected(pool, original, "TL54", "\"manaBuff\":{\"manaAmount\":1,\"friendlyPlayer\":1,\"refillMana\":1}", "\"manaBuff\":{\"manaAmount\":2,\"friendlyPlayer\":1,\"refillMana\":1}", "TL54 inert manaBuff amount 1→2", out d), "DRIFT.TL54.inertManaChanged.notOwned", d);
        Ok(DriftRejected(pool, original, "UM53", "\"costChange\":-1", "\"costChange\":0", "UM53 cost −1→0", out d), "DRIFT.UM53.costMinus1toZero.notOwned", d);
        Ok(DriftRejected(pool, original, "UM53", "\"handBuff\":{\"cardEffect\"", "\"handBuff\":{\"playersAffected\":10,\"cardEffect\"", "UM53 handBuff playersAffected 0(Both)→10(Self)", out d), "DRIFT.UM53.handPaBothToSelf.notOwned", d);
        Ok(DriftRejected(pool, original, "UM53", "\"includeMinions\":1,\"includeSpells\":1}}", "\"includeMinions\":1,\"includeSpells\":1,\"includeWhispers\":1}}", "UM53 add includeWhispers", out d), "DRIFT.UM53.includeWhispersAdded.notOwned", d);

        bool restored = true; foreach (var r in Rows) { var c = Get(pool, r.Id); restored &= c != null && MhbOwnsAny(c); }
        Ok(restored, "DRIFT.restored.allRowsOwnedAgain", "restored=" + restored);

        // ── 漂移态真实入口：本族计数 0，旧路照常把牌打出去（不断言旧路数值）──
        ResetCounters();
        string mut1 = ReplaceInCard(original, "AM46", "\"manaAmount\":100", "\"manaAmount\":99");
        try
        {
            bool installed = CardAbilitiesTruth.InstallFromJson(mut1); var card = Get(pool, "AM46"); var ctx = Ctx(pool, 601); var ps = ctx.Players[0]; var inst = ctx.NewInstance(card); ps.Hand.Add(inst); ps.Energy = 10; ps.MaxEnergy = 10;
            int code = RuleCore.PlayCard(ctx, 0, 0, -1, null); RuleCore.PumpActionQueues(ctx);
            Ok(installed && card != null && code == RuleCodes.OK && MhbExec == 0 && PilotExec == 0 && ScbExec == 0 && TimedExec == 0 && CostExec == 0 && ps.Energy == 10 - card.Cost && ps.Discard.Count == 1 && ctx.Vars.ManaBonus(0) == 0,
               "DRIFT.AM46.fallback.realPlay.oldPath.mhbZero", "code=" + code + " energy=" + ps.Energy + " bonus=" + ctx.Vars.ManaBonus(0) + " discard=" + ps.Discard.Count + " (old path value not judged) " + Counters());
        }
        finally { CardAbilitiesTruth.InstallFromJson(original); }

        ResetCounters();
        string mut2 = ReplaceInCard(original, "AM40", "\"costChange\":-2", "\"costChange\":-3");
        try
        {
            bool installed = CardAbilitiesTruth.InstallFromJson(mut2); var card = Get(pool, "AM40"); var ctx = Ctx(pool, 602); var ps = ctx.Players[0]; var veh = Get(pool, "DA10"); var v = ctx.NewInstance(veh); var inst = ctx.NewInstance(card); ps.Hand.Add(v); ps.Hand.Add(inst); ps.Energy = 10; ps.MaxEnergy = 10;
            int code = RuleCore.PlayCard(ctx, 0, 1, -1, null); RuleCore.PumpActionQueues(ctx);
            Ok(installed && card != null && code == RuleCodes.OK && MhbExec == 0 && CountOursRecords(ctx, 0) == 0 && CountMhbMods(ctx) == 0 && ps.Energy == 10 - card.Cost && ps.Discard.Count == 1,
               "DRIFT.AM40.fallback.realPlay.oldPath.mhbZero.noOursRecordNoTaggedMod", "code=" + code + " energy=" + ps.Energy + " records=" + CountOursRecords(ctx, 0) + " mods=" + CountMhbMods(ctx) + " vehCostByOldPath=" + C(ctx, 0, v) + " (old path value not judged) " + Counters());
        }
        finally { CardAbilitiesTruth.InstallFromJson(original); }

        ResetCounters();
        string mut3 = ReplaceInCard(original, "DA4", "\"trigger\":0", "\"trigger\":1");
        try
        {
            bool installed = CardAbilitiesTruth.InstallFromJson(mut3); var card = Get(pool, "DA4"); var ctx = Ctx(pool, 603); var ps = ctx.Players[0]; var inst = ctx.NewInstance(card); ps.Hand.Add(inst); ps.Energy = 10; ps.MaxEnergy = 10; ps.QuestPoints = 0;
            int code = RuleCore.PlayCard(ctx, 0, 0, FreeSlot(ctx, 0)); RuleCore.PumpActionQueues(ctx);
            Ok(installed && card != null && code == RuleCodes.OK && MhbExec == 0 && PilotExec == 0 && ScbExec == 0 && CostExec == 0 && SlotOfInstance(ctx, 0, inst) >= 0 && ps.Energy == 10 - card.Cost,
               "DRIFT.DA4.fallback.realPlay.oldPath.mhbZero", "code=" + code + " energy=" + ps.Energy + " qpByOldPath=" + ps.QuestPoints + " (old path value not judged) " + Counters());
        }
        finally { CardAbilitiesTruth.InstallFromJson(original); }
    }
}
