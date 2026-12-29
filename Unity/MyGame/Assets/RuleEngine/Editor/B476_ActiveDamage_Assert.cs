// B476_ActiveDamage_Assert.cs — 会话 476 · B11-A「主动能力 · 单 logic 固定直伤」Editor 断言
//
// 范围：`Core/StructuredAbility_ActiveDamage.cs`（truth 结构化 owner：4 行 / 4 卡）+ 窄接线
//   （RuleCore.UseAlternativeCore 选靶 · FireTriggerAt 两处 OR · UseActiveAbilityCore 计划/行循环 · StructuredAbilityPilot 关键词派发）。
//   · 取：AM1 Lord Solar Leontus(duty·英雄·费0·3伤·fm1) · AM5 Shock Trooper(duty·单位·费0·1伤) ·
//     AM38 Baneblade Tank(duty·单位·费0·8伤) · SW4 Blood Claw(ferocity·单位·费0·2伤)。
//   · 不取（逐行可查，见 disposition.tsv）：34 条英雄 gate=0 死数据（hasActiveAbility=0，真入口是 B10 Talent）；
//     SW21（hasAlternativeAbility=1 条件二选一 + ta10 maxTargets=1 随机目标）；5 条 Oath（真入口 UseOathAbility(ctx,p,slot) 无 targetSlot API）。
//   · 范围外 5 条单 logic damage（AM12/AM30/AM34/SW36/UM99，随机区间/多类型）只做审计排除，不取。
//
// 真实入口：
//   · 正向/边界（duty/ferocity 产品真路由，BattleDriver.DoResolve → alt）：`RuleCore.UseAlternative(ctx, 0, slot, "duty"|"ferocity", targetSlot)` + `RuleCore.PumpActionQueues`。
//     载体 = 真卡池 `CardDatabase.Load()` 的 CardDef：AM1 当 P0 督军（NewBattle hero0）；AM5/AM38/SW4 用 `PlaceReady` 上 P0 棋盘槽 1。
//     目标/旁观者/友军也用真卡池卡：TL30(14血0甲) 活靶 · BL1(1血) 过量击杀靶/旁观 · AM4(2血) 己方旁观 · ASH6(Stealth) 非法目标。
//   · truth 原生主动入口（真 API，非产品 alt 路由）：`RuleCore.UseActiveAbility(ctx,0,slot,targetSlot)` —— owned 卡缺目标 ErrTarget、给目标由同一 owner 结算（本 owner 是唯一 owner）。
//   · 漂移：只改内存 truth 副本（`CardAbilitiesTruth.InstallFromJson`）；owner 必须整体退出（Owns=false），调用仍走旧路并成功（不半执行、不双跑）；finally 还原原文。
// 口径：实现级 · 本代理只跑 Roslyn 类型检查（运行时 0 error / 编辑器 0 error）+ Python 静态自检；**未运行 Unity / Editor / Player / 原版**。
//   预期 TOTAL 以主对话 Unity batchmode 实跑日志为准，不称通过/验收。
// 独立运行：Unity -batchmode -projectPath d:/4/Unity/MyGame -executeMethod B476_ActiveDamage_Assert.Run -quit -logFile <日志>
using System;
using System.Collections.Generic;
using RuleEngine;
using UnityEngine;

public static class B476_ActiveDamage_Assert
{
    const string Tag = "[B476AD]";
    public static int Pass { get; private set; }
    public static int Fail { get; private set; }
    public static int Gap { get; private set; }
    static readonly HashSet<string> Covered = new HashSet<string>(StringComparer.Ordinal);

    sealed class Cfg
    {
        public string Id, Keyword, Cluster;
        public int Amount;        // truth.activeAbility.logic[0].damage.min=max
        public int Armor2Expected; // 对 Armour 2 的非残骸目标：max(1, Amount-2)（Hurt 既有护甲公式）
        public int LegacyAmount;  // 旧正文 desc 解析出的伤害（漂移退出后旧路应打的数）
        public bool Hero;
    }

    // 从左到右与 truth.activeAbility.logic[0].damage 同值；selfcheck.py 逐格对账。
    static readonly Cfg[] Taken =
    {
        new Cfg { Id = "AM1",  Keyword = "duty",     Cluster = "hero_cost0_tgt1_dmg3_fm1", Amount = 3, Armor2Expected = 1, LegacyAmount = 3, Hero = true },
        new Cfg { Id = "AM5",  Keyword = "duty",     Cluster = "unit_cost0_tgt1_fixed",    Amount = 1, Armor2Expected = 1, LegacyAmount = 1, Hero = false },
        new Cfg { Id = "AM38", Keyword = "duty",     Cluster = "unit_cost0_tgt1_fixed",    Amount = 8, Armor2Expected = 6, LegacyAmount = 8, Hero = false },
        new Cfg { Id = "SW4",  Keyword = "ferocity", Cluster = "unit_cost0_tgt1_fixed",    Amount = 2, Armor2Expected = 1, LegacyAmount = 3, Hero = false },
    };

    // 行级台账可查：row_uid, card_id, kind(taken|gate0|altbranch|oath), 静态簇。44 行 = 四簇全体（20+14+9+1），逐行由 SectionData 审计出 PASS/FAIL。
    static readonly string[][] Inventory =
    {
        new[] { "ASH1|active|0|0", "ASH1", "gate0", "hero_cost2_tgt1_dmg2_fm1" }, // Anvirr Keltoc
        new[] { "ASH2|active|0|0", "ASH2", "gate0", "hero_cost2_tgt1_dmg2_fm1" }, // Eliac Zephyrblade
        new[] { "ASH3|active|0|0", "ASH3", "gate0", "hero_cost2_tgt1_dmg2_fm1" }, // Medreyal Ghaelyn
        new[] { "ASH74|active|0|0", "ASH74", "gate0", "hero_cost2_tgt1_dmg2_fm1" }, // Jain Zar
        new[] { "ASH76|active|0|0", "ASH76", "gate0", "hero_cost2_tgt1_dmg2_fm1" }, // Lhykhis
        new[] { "AM5|active|0|0", "AM5", "taken", "unit_cost0_tgt1_fixed" }, // Shock Trooper
        new[] { "AM38|active|0|0", "AM38", "taken", "unit_cost0_tgt1_fixed" }, // Baneblade Tank
        new[] { "AM1|active|0|0", "AM1", "taken", "hero_cost0_tgt1_dmg3_fm1" }, // Lord Solar Leontus
        new[] { "BL34|active|0|0", "BL34", "gate0", "hero_cost2_tgt1_dmg2_fm1" }, // Abaddon the Despoiler
        new[] { "BL35|active|0|0", "BL35", "gate0", "hero_cost2_tgt1_dmg2_fm1" }, // Haarken Worldclaimer
        new[] { "BL36|active|0|0", "BL36", "gate0", "hero_cost2_tgt1_dmg2_fm1" }, // Sylar Hexscorn
        new[] { "BL65|active|0|0", "BL65", "gate0", "hero_cost2_tgt1_dmg2_fm1" }, // Ghallaron the Pious
        new[] { "SAU35|active|0|0", "SAU35", "gate0", "hero_cost2_tgt0_dmg1_fm1" }, // Imotekh the Stormlord
        new[] { "SAU36|active|0|0", "SAU36", "gate0", "hero_cost2_tgt0_dmg1_fm1" }, // Nemesor Zahndrekh
        new[] { "SAU37|active|0|0", "SAU37", "gate0", "hero_cost2_tgt0_dmg1_fm1" }, // Orikan the Diviner
        new[] { "SAU66|active|0|0", "SAU66", "gate0", "hero_cost2_tgt0_dmg1_fm1" }, // Ramatekh the Cruel
        new[] { "GOF28|active|0|0", "GOF28", "gate0", "hero_cost2_tgt0_dmg1_fm1" }, // Ghazghkull Thraka
        new[] { "GOF77|active|0|0", "GOF77", "gate0", "hero_cost2_tgt0_dmg1_fm1" }, // Beastboss Morgrim
        new[] { "GOF76|active|0|0", "GOF76", "gate0", "hero_cost2_tgt0_dmg1_fm1" }, // Mozrog Skragbad
        new[] { "GOF27|active|0|0", "GOF27", "gate0", "hero_cost2_tgt0_dmg1_fm1" }, // Boss Zagstruk
        new[] { "GOF29|active|0|0", "GOF29", "gate0", "hero_cost2_tgt0_dmg1_fm1" }, // Grukk Face-Rippa
        new[] { "GOF75|active|0|0", "GOF75", "gate0", "hero_cost2_tgt0_dmg1_fm1" }, // Warboss Gordrang
        new[] { "SW4|active|0|0", "SW4", "taken", "unit_cost0_tgt1_fixed" }, // Blood Claw
        new[] { "SW21|active|0|0", "SW21", "altbranch", "unit_cost0_tgt1_fixed" }, // Wulfen Pack Leader
        new[] { "TAU2|active|0|0", "TAU2", "gate0", "hero_cost2_tgt0_dmg1_fm1" }, // Aun'Va
        new[] { "TAU3|active|0|0", "TAU3", "gate0", "hero_cost2_tgt0_dmg1_fm1" }, // Commander O'Maisos
        new[] { "TAU1|active|0|0", "TAU1", "gate0", "hero_cost2_tgt0_dmg1_fm1" }, // Shadowsun
        new[] { "TAU65|active|0|0", "TAU65", "gate0", "hero_cost2_tgt0_dmg1_fm1" }, // War Shaper
        new[] { "TL74|active|0|0", "TL74", "gate0", "hero_cost2_tgt1_dmg2_fm1" }, // Terror of Vardenghast
        new[] { "TL36|active|0|0", "TL36", "gate0", "hero_cost2_tgt1_dmg2_fm1" }, // Neurothrope
        new[] { "TL35|active|0|0", "TL35", "gate0", "hero_cost2_tgt1_dmg2_fm1" }, // Swarmlord
        new[] { "TL34|active|0|0", "TL34", "gate0", "hero_cost2_tgt1_dmg2_fm1" }, // Tervigon
        new[] { "UM76|active|0|0", "UM76", "gate0", "hero_cost2_tgt1_dmg2_fm1" }, // Lieutenant Titus
        new[] { "UM101|active|0|0", "UM101", "oath", "unit_cost0_tgt1_fixed" }, // Terminator Sergeant
        new[] { "UM98|active|0|0", "UM98", "oath", "unit_cost0_tgt1_fixed" }, // Devastator Marine
        new[] { "UM106|active|0|0", "UM106", "oath", "unit_cost0_tgt1_fixed" }, // Ferren Areios
        new[] { "UM94|active|0|0", "UM94", "oath", "unit_cost0_tgt1_fixed" }, // Scout Sniper
        new[] { "UM108|active|0|0", "UM108", "oath", "unit_cost0_tgt1_fixed" }, // Brutalis Dreadnought
        new[] { "UM65|active|0|0", "UM65", "gate0", "hero_cost2_tgt1_dmg2_fm1" }, // Chaplain Letharius
        new[] { "UM46|active|0|0", "UM46", "gate0", "hero_cost2_tgt1_dmg2_fm1" }, // Marneus Calgar
        new[] { "UM87|active|0|0", "UM87", "gate0", "hero_cost2_tgt1_dmg2_fm1" }, // Roboute Guilliman
        new[] { "UM47|active|0|0", "UM47", "gate0", "hero_cost2_tgt1_dmg2_fm1" }, // Uriel Ventris
        new[] { "UM88|active|0|0", "UM88", "gate0", "hero_cost2_tgt1_dmg2_fm1" }, // Valius Paxor
        new[] { "UM48|active|0|0", "UM48", "gate0", "hero_cost2_tgt1_dmg2_fm1" }, // Varro Tigurius
    };

    // 范围外：单 logic 且只 damage，但 damageType/vo 不是固定直伤（roadmap 明说另 5 条不进本波）。只审计 exclusion。
    static readonly string[][] OutOfScope =
    {
        new[] { "AM12", "AM12|active|0|0", "5", "90" },
        new[] { "AM30", "AM30|active|0|0", "5", "90" },
        new[] { "AM34", "AM34|active|0|0", "3", "0" },
        new[] { "SW36", "SW36|active|0|0", "5", "90" },
        new[] { "UM99", "UM99|active|0|0", "12", "90" },
    };

    // 台账 B11 已绿 32 行（direct_active_ca462 ×31 + direct_active_ca320 ×1）：本波白名单/owner 必须与它们不相交。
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

    static string J(IEnumerable<string> xs) { return xs == null ? "null" : string.Join(",", xs); }

    // ---- 计数（纯观察，不参与规则）----
    sealed class OldCtr
    {
        public int Pilot, Dh, W3, W4, Scb, Timed, Cost, Draw, Vfx, Tg;
        public bool Same(OldCtr o)
        {
            return o != null && Pilot == o.Pilot && Dh == o.Dh && W3 == o.W3 && W4 == o.W4 && Scb == o.Scb && Timed == o.Timed
                && Cost == o.Cost && Draw == o.Draw && Vfx == o.Vfx && Tg == o.Tg;
        }
        public override string ToString()
        {
            return "pilot=" + Pilot + " dh=" + Dh + " w3=" + W3 + " w4=" + W4 + " scb=" + Scb + " timed=" + Timed + " cost=" + Cost + " draw=" + Draw + " vfx=" + Vfx + " tg=" + Tg;
        }
    }

    static void ResetCounters()
    {
        RuleCore.ResetStructuredActiveDamageForTest();
        RuleCore.ResetStructuredPilotForTest();
        RuleCore.ResetStructuredDamageHealForTest();      // 一并复位 DH / Wave3 / Wave4
        RuleCore.ResetStructuredStatCostBuffForTest();
        RuleCore.ResetStructuredTimedStatBuffForTest();
        RuleCore.ResetStructuredCostBuffForTest();
        RuleCore.ResetStructuredDrawDeckForTest();
        RuleCore.ResetStructuredDoOnlyVfxForTest();
        RuleCore.ResetStructuredTalentGrantForTest();
    }

    static int Exec { get { return RuleCore.StructuredActiveDamageExecutionsForTest; } }

    static OldCtr SnapOld()
    {
        return new OldCtr
        {
            Pilot = RuleCore.StructuredPilotExecutionsForTest,
            Dh = RuleCore.StructuredDamageHealExecutionsForTest,
            W3 = RuleCore.StructuredDamageHealWave3ExecutionsForTest,
            W4 = RuleCore.StructuredDamageHealWave4ExecutionsForTest,
            Scb = RuleCore.StructuredStatCostBuffExecutionsForTest,
            Timed = RuleCore.StructuredTimedStatBuffExecutionsForTest,
            Cost = RuleCore.StructuredCostBuffExecutionsForTest,
            Draw = RuleCore.StructuredDrawDeckExecutionsForTest,
            Vfx = RuleCore.StructuredDoOnlyVfxExecutionsForTest,
            Tg = RuleCore.StructuredTalentGrantExecutionsForTest,
        };
    }

    // ---- 夹具 ----
    static CardDef SynthHero(string id) { return new CardDef(id, id, "hero", "", null, "Test", 0, 2, 30, 0); }

    static BattleContext FreshReady(List<CardDef> pool, int seed, CardDef hero0 = null, CardDef hero1 = null)
    {
        var d0 = new List<CardDef> { hero0 ?? SynthHero("B476_HERO0") };
        var d1 = new List<CardDef> { hero1 ?? SynthHero("B476_HERO1") };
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
        // 多回合边界（duty 跨回合仍拒 / ferocity 下回合刷新）：牌库垫白板牌，隔离空抽疲劳伤害（同 B473_Wave4 CtxWithBlankDecks）。
        var blank = new CardDef("B476_BLANK_DECK", "BlankDeckCard", "unit", "", "common", "Test", 1, 0, 1, 0);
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

    static bool OnBoardRef(PlayerState ps, UnitState u)
    {
        if (ps == null || u == null) return false;
        for (int i = 0; i < ps.Board.Length; i++) if (ReferenceEquals(ps.Board[i], u)) return true;
        return false;
    }

    static bool InZone(List<CardInstance> zone, CardInstance inst)
    {
        if (zone == null || inst == null) return false;
        for (int i = 0; i < zone.Count; i++) if (ReferenceEquals(zone[i], inst)) return true;
        return false;
    }

    static void AdvanceToNextOwnTurn(BattleContext ctx, int p, int prevTurn)
    {
        // 首跑实证：EndTurn 自己会翻 ctx.Active（RuleCore.cs EndTurn 末段），BeginTurn 只做 Turn++；必须成对 EndTurn→BeginTurn。
        // 旧写法在 Active 已翻到对手后只重复 BeginTurn 不加 EndTurn ⇒ Turn 1→11、Active 停在 1（三条 duty + 一条 ferocity 的夹具红）。
        int guard = 0;
        while ((ctx.Active != p || ctx.Turn <= prevTurn) && guard++ < 6)
        {
            RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx);
            RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx);
        }
    }

    // 真入口公共正例夹具：真卡池载体 + 真卡池活靶 TL30(14/0) + 敌旁观 BL1 + 己方友军 AM4；返回载体槽号。
    static int SetupLane(BattleContext ctx, List<CardDef> pool, Cfg c, UnitState[] outs)
    {
        var ps = ctx.Players[0];
        UnitState carrier;
        int cs;
        if (c.Hero) { carrier = ps.Warlord; cs = SlotOf(ctx, 0, carrier); }
        else { cs = 1; carrier = PlaceReady(ctx, 0, cs, Get(pool, c.Id)); }
        outs[0] = carrier;
        outs[1] = PlaceReady(ctx, 1, 1, Get(pool, "TL30"));
        outs[2] = PlaceReady(ctx, 1, 2, Get(pool, "BL1"));
        outs[3] = PlaceReady(ctx, 0, 2, Get(pool, "AM4"));
        return cs;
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
            Ok(Inventory.Length == 44 && OutOfScope.Length == 5 && Green32.Length == 32 && Taken.Length == 4, "data.inventory.sizes", "inventory=" + Inventory.Length + " out=" + OutOfScope.Length + " green=" + Green32.Length + " taken=" + Taken.Length);
            if (pool == null || pool.Count == 0 || string.IsNullOrEmpty(originalTruth)) return;
            ResetCounters();

            Try(delegate { SectionData(pool); }, "DATA");
            for (int i = 0; i < Taken.Length; i++) { int k = i; Try(delegate { PositiveRow(pool, Taken[k], k); }, "POS_" + Taken[k].Id); }
            for (int i = 0; i < Taken.Length; i++) { int k = i; Try(delegate { SectionActiveCoreApi(pool, Taken[k], k); }, "ACT_" + Taken[k].Id); }
            for (int i = 0; i < Taken.Length; i++) { int k = i; Try(delegate { SectionEdges(pool, Taken[k]); }, "EDGE_" + Taken[k].Id); }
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
            for (int i = 0; i < Taken.Length; i++) if (!Covered.Contains(Taken[i].Id)) { missing++; Debug.LogError(Tag + " GAP " + Taken[i].Id + " | 逐行正例未走到"); }
            Gap = missing;
            ResetCounters();
            Debug.Log(Tag + " TOTAL pass=" + Pass + " fail=" + Fail + " gap=" + Gap);
        }
    }

    // ==================================================================
    //  DATA：白名单、44 行逐行审计（取/不取的 live truth 证据）、范围外 5 行、已绿 32 行不相交
    // ==================================================================
    static void SectionData(List<CardDef> pool)
    {
        string[] ids = RuleCore.StructuredActiveDamageIdsForTest();
        string want = "AM1,AM5,AM38,SW4";
        Ok(RuleCore.StructuredActiveDamageWhitelistCountForTest == 4 && J(ids) == want, "DATA.whitelist.count.ids", "count=" + RuleCore.StructuredActiveDamageWhitelistCountForTest + " ids=" + J(ids));
        for (int i = 0; i < Taken.Length; i++)
        {
            var c = Taken[i]; var card = Get(pool, c.Id);
            bool shape = card != null && card.HasActiveAbility == 1 && card.HasAlternativeAbility == 0 && card.ActiveAbilityCostKnown
                && card.ActiveAbilityManaCost == 0 && card.ActiveAbilityPsychicCost == 0 && card.ActiveAbilityPlasmaCost == 0 && card.ActiveAbilityTargeted == 1
                && RuleCore.StructuredActiveDamageOwnsCardForTest(card) && RuleCore.StructuredActiveDamageOwnsKeywordForTest(card, c.Keyword)
                && !RuleCore.StructuredActiveDamageOwnsKeywordForTest(card, "rally") && !RuleCore.StructuredActiveDamageOwnsKeywordForTest(card, "oath");
            Ok(shape, "DATA." + c.Id + ".shape.engine.scalars.owner.kw=" + c.Keyword,
               "card=" + (card == null ? "null" : card.HasActiveAbility + "/" + card.ActiveAbilityManaCost + "/" + card.ActiveAbilityTargeted + "/known=" + card.ActiveAbilityCostKnown + "/gate=" + (card == null ? "?" : card.ActiveAbilityManaCost.ToString())));
        }

        // 44 行四簇全体逐行审计：每行一条可查 PASS/FAIL；taken 行另有 POS/ACT/EDGE 细断言。
        for (int i = 0; i < Inventory.Length; i++)
        {
            string uid = Inventory[i][0], id = Inventory[i][1], kind = Inventory[i][2], cluster = Inventory[i][3];
            var card = Get(pool, id);
            var tc = CardAbilitiesTruth.Find(id);
            bool ok = card != null && tc != null && tc.activeAbility != null && tc.activeAbility.logic != null && tc.activeAbility.logic.Length == 1
                && tc.activeAbility.logic[0] != null && tc.activeAbility.logic[0].chosenAbility == 10;
            string detail = "kind=" + kind + " cluster=" + cluster + " truth=" + (tc == null ? "null" : tc.hasActiveAbility + "/" + tc.hasAlternativeAbility) + " engine=" + (card == null ? "null" : card.HasActiveAbility + "/" + card.HasAlternativeAbility);
            if (ok && kind == "taken")
            {
                var c = Array.Find(Taken, x => x.Id == id);
                ok = RuleCore.StructuredActiveDamageOwnsCardForTest(card) && RuleCore.StructuredActiveDamageOwnsKeywordForTest(card, c.Keyword)
                    && tc.hasActiveAbility == 1 && tc.hasAlternativeAbility == 0 && tc.activeAbility.manaCost == 0 && tc.activeAbility.targeted == 1
                    && tc.activeAbility.logic[0].damage != null && tc.activeAbility.logic[0].damage.minDamage == c.Amount && tc.activeAbility.logic[0].damage.maxDamage == c.Amount
                    && tc.activeAbility.logic[0].damage.damageType == 0 && tc.activeAbility.logic[0].damage.valueOptions == 0
                    && card.ActiveAbilityManaCost == 0 && card.ActiveAbilityTargeted == 1;
            }
            else if (ok && kind == "gate0")
            {
                var d = tc.activeAbility.logic[0].damage;
                ok = tc.hasActiveAbility == 0 && tc.hasAlternativeAbility == 0 && card.HasActiveAbility == 0 && d != null && d.minDamage == d.maxDamage && d.damageType == 0 && d.valueOptions == 0
                    && tc.activeAbility.manaCost == 2 && !RuleCore.StructuredActiveDamageOwnsCardForTest(card);
            }
            else if (ok && kind == "altbranch")
            {
                var al = tc.activeAbility.logic[0]; var alt = tc.alternativeAbility; var altl = alt != null && alt.logic != null && alt.logic.Length == 1 ? alt.logic[0] : null;
                ok = id == "SW21" && tc.hasActiveAbility == 1 && tc.hasAlternativeAbility == 1 && card.HasAlternativeAbility == 1
                    && altl != null && altl.chosenAbility == 10 && altl.damage != null && altl.damage.minDamage == 3 && altl.damage.maxDamage == 3
                    && al.damage != null && al.damage.minDamage == 5 && al.damage.maxDamage == 5 && al.targetCriteria != null
                    && al.targetCriteria.targetsAffected == 10 && al.targetCriteria.enemyUnits == 1 && al.targetCriteria.includeMinions == 1 && al.targetCriteria.maxTargets == 1
                    && !RuleCore.StructuredActiveDamageOwnsCardForTest(card) && !RuleCore.StructuredActiveDamageOwnsKeywordForTest(card, "ferocity");
                detail += " activeDmg=" + (al.damage == null ? "?" : al.damage.minDamage + "/" + al.damage.maxDamage) + " altDmg=" + (altl == null || altl.damage == null ? "?" : altl.damage.minDamage + "/" + altl.damage.maxDamage) + " ta10max=" + al.targetCriteria.maxTargets;
            }
            else if (ok && kind == "oath")
            {
                bool trait = false; if (tc.cardTraits != null) for (int k = 0; k < tc.cardTraits.Length; k++) if (tc.cardTraits[k] != null && tc.cardTraits[k]._trait == 1275 && tc.cardTraits[k]._traitValue > 0) trait = true;
                int oathOps = card.OathOps == null ? -1 : card.OathOps.Count;
                ok = tc.hasActiveAbility == 1 && tc.activeAbility.targeted == 1 && trait && card.HasActiveAbility == 1 && oathOps > 0 && card.OathCost > 0
                    && !RuleCore.StructuredActiveDamageOwnsCardForTest(card) && !RuleCore.StructuredActiveDamageOwnsKeywordForTest(card, "oath");
                detail += " oathTrait=" + trait + " oathOps=" + oathOps + " oathCost=" + card.OathCost + " targeted=" + tc.activeAbility.targeted;
            }
            Ok(ok, (kind == "taken" ? "INV." : "INV.EXCLUDED.") + uid + "." + kind, detail);
        }

        // 范围外 5 行：单 logic damage 但随机区间/多类型 ⇒ 只审计不在本 owner。
        for (int i = 0; i < OutOfScope.Length; i++)
        {
            string id = OutOfScope[i][0]; var card = Get(pool, id); var tc = CardAbilitiesTruth.Find(id);
            bool ok = card != null && tc != null && tc.activeAbility != null && tc.activeAbility.logic != null && tc.activeAbility.logic.Length == 1 && tc.activeAbility.logic[0] != null
                && tc.activeAbility.logic[0].chosenAbility == 10 && tc.activeAbility.logic[0].damage != null
                && tc.activeAbility.logic[0].damage.damageType.ToString() == OutOfScope[i][2] && tc.activeAbility.logic[0].damage.valueOptions.ToString() == OutOfScope[i][3]
                && !RuleCore.StructuredActiveDamageOwnsCardForTest(card);
            Ok(ok, "OUT." + OutOfScope[i][1] + ".excluded_nonfixed_dmgtype" + OutOfScope[i][2] + "_vo" + OutOfScope[i][3],
               "truth type/vo=" + (tc == null || tc.activeAbility == null || tc.activeAbility.logic[0].damage == null ? "?" : tc.activeAbility.logic[0].damage.damageType + "/" + tc.activeAbility.logic[0].damage.valueOptions));
        }

        // 已绿 32 行（既有 direct_active_ca462/ca320 owner）与本波白名单互斥、不被本 owner 接管。
        for (int i = 0; i < Green32.Length; i++)
        {
            var card = Get(pool, Green32[i]);
            Ok(card != null && !RuleCore.StructuredActiveDamageIsWhitelistedForTest(Green32[i]) && !RuleCore.StructuredActiveDamageOwnsCardForTest(card), "REG.green32." + Green32[i] + ".notOwnedByActiveDamage", card == null ? "card=null" : "owned=false");
        }
    }

    // ==================================================================
    //  POS：逐行真入口正例（产品路由 UseAlternative duty/ferocity）
    // ==================================================================
    static void PositiveRow(List<CardDef> pool, Cfg c, int idx)
    {
        string id = c.Id;
        var card = Get(pool, id);
        var ctx = FreshReady(pool, 47600 + idx * 17, c.Hero ? card : null, null);
        var ps = ctx.Players[0]; var os = ctx.Players[1];
        var outs = new UnitState[4];
        int cs = SetupLane(ctx, pool, c, outs);
        var carrier = outs[0]; var prey = outs[1]; var bystander = outs[2]; var ally = outs[3];
        int ownW = ps.Warlord == null ? -1 : ps.Warlord.Health;
        int enemyW = os.Warlord == null ? -1 : os.Warlord.Health;
        // 首跑实证：夹具读数是**发招前**的状态；旧版放在调用之后 ⇒ 目标已掉血，四条 fixture 假红（prey=11/13/6/12 正是真值伤害生效）。
        bool fixtureOk = card != null && carrier != null && cs >= 0 && prey != null && bystander != null && ally != null && prey.Health == 14 && bystander.Health == 1 && ally.Health == 2;
        string fixtureDetail = "pre-call: card=" + (card == null ? "null" : card.Id) + " carrierSlot=" + cs + " carrier=" + (carrier == null ? "null" : carrier.Name) + " prey=" + (prey == null ? -1 : prey.Health) + " bystander=" + (bystander == null ? -1 : bystander.Health) + " ally=" + (ally == null ? -1 : ally.Health);
        ResetCounters(); var old0 = SnapOld();
        int rc = RuleCore.UseAlternative(ctx, 0, cs, c.Keyword, 1);
        RuleCore.PumpActionQueues(ctx);
        int exec = Exec; var old1 = SnapOld();
        bool recalled = !OnBoardRef(ps, carrier) && InZone(ps.Deck, carrier.Instance);
        Covered.Add(id);

        Ok(fixtureOk, id + ".fixture.realPool", fixtureDetail);
        Ok(rc == RuleCodes.OK && exec == 1 && old1.Same(old0), id + ".realEntry.UseAlternative." + c.Keyword + ".singleOwner",
           "rc=" + rc + " exec=" + exec + " old(" + old1 + ")");
        bool preyOk = prey != null && prey.IsAlive && prey.Health == 14 - c.Amount;
        Ok(preyOk, id + ".positive.target.took.truthFixed." + c.Amount,
           "prey=" + (prey == null ? "null" : prey.Health + "/" + prey.MaxHealth + " alive=" + prey.IsAlive) + " want=" + (14 - c.Amount) + " legacyDescWouldBe=" + c.LegacyAmount + " truthAmount=" + c.Amount);
        Ok(bystander != null && bystander.IsAlive && bystander.Health == 1 && ally != null && ally.IsAlive && ally.Health == 2,
           id + ".positive.nonTargetsUntouched", "enemyBystander=" + (bystander == null ? "null" : bystander.Health.ToString()) + " ownAlly=" + (ally == null ? "null" : ally.Health.ToString()));
        Ok(os.Warlord != null && os.Warlord.Health == enemyW && ps.Warlord != null && ps.Warlord.Health == ownW, id + ".positive.warlordsUntouched",
           "enemyW=" + (os.Warlord == null ? -1 : os.Warlord.Health) + "/" + enemyW + " ownW=" + (ps.Warlord == null ? -1 : ps.Warlord.Health) + "/" + ownW);
        Ok(ps.Energy == 10, id + ".positive.zeroCost.energyUnchanged", "energy=" + ps.Energy);
        Ok(carrier != null && carrier.Exhausted && carrier.UsedActiveAbilityThisTurn && carrier.ActiveAbilityUsed, id + ".positive.actionEconomyFlags",
           "exh=" + (carrier != null && carrier.Exhausted) + " usedTurn=" + (carrier != null && carrier.UsedActiveAbilityThisTurn) + " usedLifetime=" + (carrier != null && carrier.ActiveAbilityUsed));
        if (c.Keyword == "ferocity")
        {
            Ok(carrier != null && carrier.IsAlive && recalled, id + ".positive.ferocity.returnedToDeckAfterStrike",
               "alive=" + (carrier != null && carrier.IsAlive) + " onBoard=" + OnBoardRef(ps, carrier) + " inDeck=" + (carrier != null && InZone(ps.Deck, carrier.Instance)));
        }
        else
        {
            Ok(carrier != null && OnBoardRef(ps, carrier) && carrier.IsAlive, id + ".positive.duty.carrierStaysInPlay", "alive=" + (carrier != null && carrier.IsAlive) + " onBoard=" + OnBoardRef(ps, carrier));
        }
    }

    // ==================================================================
    //  ACT：truth 原生真 API `RuleCore.UseActiveAbility`（owned 卡另一条可达入口；同一 owner、旧 RunActiveRowOps 不跑）
    // ==================================================================
    static void SectionActiveCoreApi(List<CardDef> pool, Cfg c, int idx)
    {
        string id = c.Id; var card = Get(pool, id);
        var ctx = FreshReady(pool, 47800 + idx * 13, c.Hero ? card : null, null);
        var ps = ctx.Players[0]; var os = ctx.Players[1];
        var outs = new UnitState[4];
        int cs = SetupLane(ctx, pool, c, outs);
        var carrier = outs[0]; var prey = outs[1]; var bystander = outs[2]; var ally = outs[3];
        int enemyW = os.Warlord == null ? -1 : os.Warlord.Health;

        ResetCounters(); var old0 = SnapOld();
        int canNo = RuleCore.CanUseActiveAbility(ctx, 0, cs, -1);
        int rcNo = RuleCore.UseActiveAbility(ctx, 0, cs, -1);
        RuleCore.PumpActionQueues(ctx);
        int execNo = Exec; var oldNo = SnapOld();
        Ok(canNo == RuleCodes.ErrTarget && rcNo == RuleCodes.ErrTarget && execNo == 0 && oldNo.Same(old0) && prey != null && prey.Health == 14 && ps.Energy == 10
           && carrier != null && !carrier.Exhausted && !carrier.ActiveAbilityUsed && !carrier.UsedActiveAbilityThisTurn,
           id + ".act.missingTarget.rejectedBeforeAnyState", "can=" + canNo + " rc=" + rcNo + " exec=" + execNo + " prey=" + (prey == null ? -1 : prey.Health) + " energy=" + ps.Energy + " exh=" + (carrier != null && carrier.Exhausted));

        int canOk = RuleCore.CanUseActiveAbility(ctx, 0, cs, 1);
        int rcOk = RuleCore.UseActiveAbility(ctx, 0, cs, 1);
        RuleCore.PumpActionQueues(ctx);
        int execOk = Exec; var oldOk = SnapOld();
        Ok(canOk == RuleCodes.OK && rcOk == RuleCodes.OK && execOk == 1 && oldOk.Same(old0), id + ".act.realApi.UseActiveAbility.singleOwner",
           "can=" + canOk + " rc=" + rcOk + " exec=" + execOk + " old(" + oldOk + ")");
        Ok(prey != null && prey.IsAlive && prey.Health == 14 - c.Amount && bystander != null && bystander.Health == 1 && ally != null && ally.Health == 2,
           id + ".act.target.took.truthFixed." + c.Amount + ".nonTargetsUntouched", "prey=" + (prey == null ? "null" : prey.Health + " alive=" + prey.IsAlive) + " want=" + (14 - c.Amount));
        Ok(os.Warlord != null && os.Warlord.Health == enemyW && ps.Energy == 10 && carrier != null && carrier.Exhausted && carrier.UsedActiveAbilityThisTurn && carrier.ActiveAbilityUsed,
           id + ".act.flags.energy.warlords", "energy=" + ps.Energy + " enemyW=" + (os.Warlord == null ? -1 : os.Warlord.Health) + "/" + enemyW + " exh=" + (carrier != null && carrier.Exhausted) + " used=" + (carrier != null && carrier.ActiveAbilityUsed));

        // 第二次同回合：owned 卡走 truth 原生入口的闸仍是 Exhausted（原版行动经济）；不能再结算/不能再伤。
        int preyAfter = prey == null ? -1 : prey.Health;
        int rc2 = RuleCore.UseActiveAbility(ctx, 0, cs, 1);
        RuleCore.PumpActionQueues(ctx);
        Ok(rc2 == RuleCodes.ErrExhausted && Exec == 1 && prey != null && prey.Health == preyAfter, id + ".act.secondCallSameTurn.rejectedNoDoubleRun", "rc2=" + rc2 + " exec=" + Exec + " prey=" + (prey == null ? -1 : prey.Health));
    }

    // ==================================================================
    //  EDGE：逐行边界（护甲/过量/免疫/0费；缺目标/空槽/非法潜行/友方目标；duty 每局一次；ferocity 每回合一次+回牌库）
    // ==================================================================
    static void SectionEdges(List<CardDef> pool, Cfg c)
    {
        string id = c.Id;
        // ① 护甲吸收：Armour 2 ⇒ max(1, Amount-2)（Hurt 既有公式；AM38 8→6 吸收 2；AM5 1→1 最低 1 点）。
        {
            var ctx = FreshReady(pool, 48001, c.Hero ? Get(pool, id) : null, null);
            var outs = new UnitState[4]; int cs = SetupLane(ctx, pool, c, outs);
            var carrier = outs[0]; var prey = outs[1];
            prey.AddKeyword(KeywordTable.Armour, 2);
            ResetCounters(); var old0 = SnapOld();
            int rc = RuleCore.UseAlternative(ctx, 0, cs, c.Keyword, 1); RuleCore.PumpActionQueues(ctx);
            int want = Math.Max(1, c.Amount - 2);
            Ok(rc == RuleCodes.OK && Exec == 1 && SnapOld().Same(old0) && prey != null && prey.IsAlive && prey.Health == 14 - want && prey.Armor == 2,
               id + ".edge.armour2.absorbs.raw" + c.Amount + ".to." + want,
               "rc=" + rc + " exec=" + Exec + " prey=" + (prey == null ? -1 : prey.Health) + "/14 want=" + (14 - want) + " armor=" + (prey == null ? -1 : prey.Armor));
        }
        // ② 过量击杀：真卡池 BL1(1 血) 吃 Amount≥1 → 死亡离场。
        {
            var ctx = FreshReady(pool, 48002, c.Hero ? Get(pool, id) : null, null);
            var ps = ctx.Players[0]; var os = ctx.Players[1];
            UnitState carrier; int cs;
            if (c.Hero) { carrier = ps.Warlord; cs = SlotOf(ctx, 0, carrier); } else { cs = 1; carrier = PlaceReady(ctx, 0, cs, Get(pool, id)); }
            var prey = PlaceReady(ctx, 1, 1, Get(pool, "BL1"));
            int enemyW = os.Warlord == null ? -1 : os.Warlord.Health;
            ResetCounters();
            int rc = RuleCore.UseAlternative(ctx, 0, cs, c.Keyword, 1); RuleCore.PumpActionQueues(ctx);
            Ok(rc == RuleCodes.OK && Exec == 1 && prey != null && !prey.IsAlive && prey.Health <= 0 && !OnBoardRef(os, prey) && os.Board[1] != prey && os.Warlord != null && os.Warlord.Health == enemyW,
               id + ".edge.lethal.overkill.hp1.dies.cleanup", "rc=" + rc + " exec=" + Exec + " preyAlive=" + (prey != null && prey.IsAlive) + " preyHp=" + (prey == null ? -99 : prey.Health) + " onBoard=" + OnBoardRef(os, prey) + " enemyW=" + (os.Warlord == null ? -1 : os.Warlord.Health) + "/" + enemyW);
        }
        // ③ 免疫：Invulnerable 目标合法可点但不掉血（Hurt 唯一口）。
        {
            var ctx = FreshReady(pool, 48003, c.Hero ? Get(pool, id) : null, null);
            var outs = new UnitState[4]; int cs = SetupLane(ctx, pool, c, outs);
            var prey = outs[1]; prey.AddKeyword(ConditionEval.Invulnerable, 1);
            ResetCounters();
            int rc = RuleCore.UseAlternative(ctx, 0, cs, c.Keyword, 1); RuleCore.PumpActionQueues(ctx);
            Ok(rc == RuleCodes.OK && Exec == 1 && prey != null && prey.IsAlive && prey.Health == 14 && prey.Has(ConditionEval.Invulnerable),
               id + ".edge.invulnerable.blocksAllDamage", "rc=" + rc + " exec=" + Exec + " prey=" + (prey == null ? -1 : prey.Health) + "/14 invul=" + (prey != null && prey.Has(ConditionEval.Invulnerable)));
        }
        // ④ 0 费：能量为 0 也能发动且不扣费（truth activeAbility.manaCost=0 / 引擎 activeAbilityManaCost=0）。
        {
            var ctx = FreshReady(pool, 48004, c.Hero ? Get(pool, id) : null, null);
            var ps = ctx.Players[0];
            var outs = new UnitState[4]; int cs = SetupLane(ctx, pool, c, outs);
            var prey = outs[1]; ps.Energy = 0;
            ResetCounters();
            int rc = RuleCore.UseAlternative(ctx, 0, cs, c.Keyword, 1); RuleCore.PumpActionQueues(ctx);
            Ok(rc == RuleCodes.OK && Exec == 1 && ps.Energy == 0 && prey != null && prey.IsAlive && prey.Health == 14 - c.Amount,
               id + ".edge.zeroCost.castsAtZeroEnergy.noDeduction", "rc=" + rc + " exec=" + Exec + " energy=" + ps.Energy + " prey=" + (prey == null ? -1 : prey.Health) + " want=" + (14 - c.Amount));
        }
        // ⑤ 目标非法：缺目标(-1) / 空槽(3) / 敌方潜行单位(ASH6) ⇒ ErrTarget，不扣不伤不置位、Exec=0。
        {
            var ctx = FreshReady(pool, 48005, c.Hero ? Get(pool, id) : null, null);
            var ps = ctx.Players[0];
            var outs = new UnitState[4]; int cs = SetupLane(ctx, pool, c, outs);
            var carrier = outs[0]; var prey = outs[1];
            ResetCounters(); var old0 = SnapOld();
            int rcNeg = RuleCore.UseAlternative(ctx, 0, cs, c.Keyword, -1); RuleCore.PumpActionQueues(ctx);
            int rcEmpty = RuleCore.UseAlternative(ctx, 0, cs, c.Keyword, 3); RuleCore.PumpActionQueues(ctx);
            Ok(rcNeg == RuleCodes.ErrTarget && rcEmpty == RuleCodes.ErrTarget && Exec == 0 && SnapOld().Same(old0) && prey != null && prey.Health == 14 && ps.Energy == 10
               && carrier != null && !carrier.Exhausted && !carrier.ActiveAbilityUsed && !carrier.UsedActiveAbilityThisTurn,
               id + ".edge.invalidTarget.missingAndEmptySlot.rejectedNoSideEffects", "rc(-1)=" + rcNeg + " rc(3)=" + rcEmpty + " exec=" + Exec + " prey=" + (prey == null ? -1 : prey.Health) + " energy=" + ps.Energy);
        }
        {
            var ctx = FreshReady(pool, 48006, c.Hero ? Get(pool, id) : null, null);
            var outs = new UnitState[4]; int cs = SetupLane(ctx, pool, c, outs);
            var stealth = PlaceReady(ctx, 1, 3, Get(pool, "ASH6"));   // 真卡池潜行单位
            ResetCounters();
            int rc = RuleCore.UseAlternative(ctx, 0, cs, c.Keyword, 3); RuleCore.PumpActionQueues(ctx);
            Ok(rc == RuleCodes.ErrTarget && Exec == 0 && stealth != null && stealth.IsAlive && stealth.Health == 2 && stealth.Has(KeywordTable.Stealth),
               id + ".edge.stealthTarget.rejectedByExistingLegalityGate", "rc=" + rc + " exec=" + Exec + " stealthHp=" + (stealth == null ? -1 : stealth.Health));
        }
        // ⑥ 根部点选闸的「己方/敌方」：duty 3 行 root friendly1+enemy1（任意单位，含己方友军）；SW4 root enemy 只认敌方。
        {
            var ctx = FreshReady(pool, 48007, c.Hero ? Get(pool, id) : null, null);
            var outs = new UnitState[4]; int cs = SetupLane(ctx, pool, c, outs);
            var carrier = outs[0]; var prey = outs[1];
            // 干净布局：己方槽 2 换成真卡池 TL30（14/0），**敌方槽 2 也清空**（避免 Any 的敌方优先次序点到敌旁观者）。
            if (outs[3] != null) ctx.Players[0].Board[2] = null;
            if (outs[2] != null) ctx.Players[1].Board[2] = null;
            var friend2 = PlaceReady(ctx, 0, 2, Get(pool, "TL30"));
            ResetCounters();
            int rc = RuleCore.UseAlternative(ctx, 0, cs, c.Keyword, 2); RuleCore.PumpActionQueues(ctx);
            if (c.Keyword == "duty")
            {
                Ok(rc == RuleCodes.OK && Exec == 1 && friend2 != null && friend2.IsAlive && friend2.Health == 14 - c.Amount && prey != null && prey.Health == 14,
                   id + ".edge.friendlyTargetAllowedByTruthRoot.anyUnit.took." + c.Amount, "rc=" + rc + " exec=" + Exec + " friend=" + (friend2 == null ? -1 : friend2.Health) + "/14 want=" + (14 - c.Amount) + " enemyPrey=" + (prey == null ? -1 : prey.Health));
            }
            else
            {
                Ok(rc == RuleCodes.ErrTarget && Exec == 0 && friend2 != null && friend2.Health == 14 && prey != null && prey.Health == 14,
                   id + ".edge.friendlyTargetRejectedByTruthRoot.enemyOnly", "rc=" + rc + " exec=" + Exec + " friend=" + (friend2 == null ? -1 : friend2.Health) + " enemyPrey=" + (prey == null ? -1 : prey.Health));
            }
        }
        // ⑦ duty：每局一次（+0x4C ActiveAbilityUsed 不随回合清）——同回合第二次拒 ErrDutyUsed；下个自己回合仍拒。
        if (c.Keyword == "duty")
        {
            var ctx = FreshReady(pool, 48008, c.Hero ? Get(pool, id) : null, null);
            var outs = new UnitState[4]; int cs = SetupLane(ctx, pool, c, outs);
            var carrier = outs[0]; var prey = outs[1];
            ResetCounters();
            int rc1 = RuleCore.UseAlternative(ctx, 0, cs, c.Keyword, 1); RuleCore.PumpActionQueues(ctx);
            int after1 = prey == null ? -1 : prey.Health;
            int can2 = RuleCore.CanUseAlternative(ctx, 0, cs, c.Keyword);
            int rc2 = RuleCore.UseAlternative(ctx, 0, cs, c.Keyword, 1); RuleCore.PumpActionQueues(ctx);
            // 同回合第二次：先被行动经济 Exhausted 挡下（原版 CanUseActiveAbility 同一顺序）。
            Ok(rc1 == RuleCodes.OK && Exec == 1 && after1 == 14 - c.Amount && can2 == RuleCodes.ErrExhausted && rc2 == RuleCodes.ErrExhausted && Exec == 1 && prey != null && prey.Health == after1,
               id + ".edge.duty.secondUseSameTurn.exhaustedRejected", "rc1=" + rc1 + " rc2=" + rc2 + " can2=" + can2 + " exec=" + Exec + " prey=" + (prey == null ? -1 : prey.Health) + "/" + after1);
            // 单独隔离「每局一次」闸（+0x4C ActiveAbilityUsed）：把行动位人为恢复（等价于额外行动），仍必须 ErrDutyUsed。
            carrier.Exhausted = false;
            int canDuty = RuleCore.CanUseAlternative(ctx, 0, cs, c.Keyword);
            int rcDuty = RuleCore.UseAlternative(ctx, 0, cs, c.Keyword, 1); RuleCore.PumpActionQueues(ctx);
            Ok(canDuty == RuleCodes.ErrDutyUsed && rcDuty == RuleCodes.ErrDutyUsed && Exec == 1 && prey != null && prey.Health == after1 && carrier.ActiveAbilityUsed,
               id + ".edge.duty.oncePerGameGate.errDutyUsedWithoutExhaust", "canDuty=" + canDuty + " rcDuty=" + rcDuty + " exec=" + Exec + " prey=" + (prey == null ? -1 : prey.Health) + "/" + after1);
            int prevTurn = ctx.Turn;
            AdvanceToNextOwnTurn(ctx, 0, prevTurn);
            int canNext = carrier != null && OnBoardRef(ctx.Players[0], carrier) ? RuleCore.CanUseAlternative(ctx, 0, SlotOf(ctx, 0, carrier), c.Keyword) : -999;
            int rcNext = carrier != null && OnBoardRef(ctx.Players[0], carrier) ? RuleCore.UseAlternative(ctx, 0, SlotOf(ctx, 0, carrier), c.Keyword, 1) : -999;
            RuleCore.PumpActionQueues(ctx);
            Ok(ctx.Active == 0 && ctx.Turn > prevTurn && canNext == RuleCodes.ErrDutyUsed && rcNext == RuleCodes.ErrDutyUsed && Exec == 1 && prey != null && prey.Health == after1,
               id + ".edge.duty.oncePerGame.stillRejectedNextOwnTurn", "turn " + prevTurn + "→" + ctx.Turn + " active=" + ctx.Active + " canNext=" + canNext + " rcNext=" + rcNext + " exec=" + Exec + " prey=" + (prey == null ? -1 : prey.Health));
        }
        // ⑧ ferocity：每回合一次（Exhausted），下个自己回合刷新可再用；正常结算后洗回牌库另由 POS 正例钉住。
        if (c.Keyword == "ferocity")
        {
            var ctx = FreshReady(pool, 48009, null, null);
            var ps = ctx.Players[0];
            UnitState carrier; int cs = 1; carrier = PlaceReady(ctx, 0, cs, Get(pool, id));
            var prey = PlaceReady(ctx, 1, 1, Get(pool, "TL30"));
            carrier.FerocityStay = true;   // 引擎既有 Bjorn's Shrine 类标记：本回合这次狂暴留场（消费即清），用于观察同实例跨回合刷新
            ResetCounters();
            int rc1 = RuleCore.UseAlternative(ctx, 0, cs, c.Keyword, 1); RuleCore.PumpActionQueues(ctx);
            int after1 = prey == null ? -1 : prey.Health;
            int can2 = RuleCore.CanUseAlternative(ctx, 0, cs, c.Keyword);
            int rc2 = RuleCore.UseAlternative(ctx, 0, cs, c.Keyword, 1); RuleCore.PumpActionQueues(ctx);
            Ok(rc1 == RuleCodes.OK && Exec == 1 && after1 == 14 - c.Amount && carrier != null && OnBoardRef(ps, carrier) && carrier.Exhausted && !carrier.FerocityStay
               && can2 == RuleCodes.ErrExhausted && rc2 == RuleCodes.ErrExhausted && Exec == 1 && prey != null && prey.Health == after1,
               id + ".edge.ferocityStay.oncePerTurn.secondUseSameTurn.rejected", "rc1=" + rc1 + " rc2=" + rc2 + " can2=" + can2 + " exec=" + Exec + " prey=" + (prey == null ? -1 : prey.Health) + "/" + after1 + " stayConsumed=" + (carrier != null && !carrier.FerocityStay));
            int prevTurn = ctx.Turn;
            AdvanceToNextOwnTurn(ctx, 0, prevTurn);
            bool back = carrier != null && OnBoardRef(ps, carrier) && carrier.IsAlive;
            int canNext = back ? RuleCore.CanUseAlternative(ctx, 0, SlotOf(ctx, 0, carrier), c.Keyword) : -999;
            int rcNext = back ? RuleCore.UseAlternative(ctx, 0, SlotOf(ctx, 0, carrier), c.Keyword, 1) : -999;
            RuleCore.PumpActionQueues(ctx);
            Ok(ctx.Active == 0 && ctx.Turn > prevTurn && back && canNext == RuleCodes.OK && rcNext == RuleCodes.OK && Exec == 2 && prey != null && prey.IsAlive && prey.Health == after1 - c.Amount,
               id + ".edge.ferocity.nextOwnTurn.exhaustedRefreshed.canUseAgain." + c.Amount, "turn " + prevTurn + "→" + ctx.Turn + " canNext=" + canNext + " rcNext=" + rcNext + " exec=" + Exec + " prey=" + (prey == null ? -1 : prey.Health) + " want=" + (after1 - c.Amount));
        }
    }

    // ==================================================================
    //  DRIFT：只改内存 truth 副本 ⇒ owner 整条退出，真入口回落旧路并成功执行旧 desc 值；Exec=0（不半执行、不双跑）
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

    static bool DriftFallback(List<CardDef> pool, string original, Cfg c, string find, string replace, string label, int seed, out string detail)
    {
        detail = "";
        string mutated = ReplaceInCard(original, c.Id, find, replace);
        if (string.IsNullOrEmpty(mutated) || mutated == original) { detail = "fixture mutation not found: " + find; return false; }
        try
        {
            bool installed = CardAbilitiesTruth.InstallFromJson(mutated);
            var card = Get(pool, c.Id);
            bool owned = card != null && RuleCore.StructuredActiveDamageOwnsCardForTest(card);
            bool ownsKw = card != null && RuleCore.StructuredActiveDamageOwnsKeywordForTest(card, c.Keyword);
            var ctx = FreshReady(pool, seed, c.Hero ? card : null, null);
            var outs = new UnitState[4]; int cs = SetupLane(ctx, pool, c, outs);
            var prey = outs[1];
            ResetCounters();
            int rc = RuleCore.UseAlternative(ctx, 0, cs, c.Keyword, 1); RuleCore.PumpActionQueues(ctx);
            int exec = Exec;
            int hp = prey == null ? -99 : prey.Health;
            bool fallbackOk = rc == RuleCodes.OK && exec == 0 && prey != null && prey.IsAlive && hp == 14 - c.LegacyAmount;
            detail = "label=" + label + " installed=" + installed + " owned=" + owned + " ownsKw=" + ownsKw + " rc=" + rc + " exec=" + exec + " prey=" + hp + " legacyWant=" + (14 - c.LegacyAmount);
            return installed && card != null && !owned && !ownsKw && fallbackOk;
        }
        finally { CardAbilitiesTruth.InstallFromJson(original); }
    }

    static void SectionDrift(List<CardDef> pool, string original)
    {
        for (int i = 0; i < Taken.Length; i++)
        {
            var c = Taken[i];
            string find = "\"minDamage\":" + c.Amount + ",\"maxDamage\":" + c.Amount + ",\"damageType\":0,\"valueOptions\":0";
            string repl = "\"minDamage\":" + (c.Amount + 1) + ",\"maxDamage\":" + (c.Amount + 1) + ",\"damageType\":0,\"valueOptions\":0";
            string detail;
            bool ok = DriftFallback(pool, original, c, find, repl, "min/max " + c.Amount + "→" + (c.Amount + 1), 48200 + i, out detail);
            Ok(ok, "DRIFT." + c.Id + ".damageValueDrift.ownerExits.legacyRunsOnce", detail);
        }
        // 结构性漂移（AM38）：ca 10→20、damageType 0→3 都由形状闸拒绝并回落旧路。
        {
            string detail;
            bool ok1 = DriftFallback(pool, original, Taken[2], "\"chosenAbility\":10", "\"chosenAbility\":20", "AM38 chosenAbility 10→20", 48210, out detail);
            Ok(ok1, "DRIFT.AM38.chosenAbilityDrift.ownerExits.legacyRunsOnce", detail);
            bool ok2 = DriftFallback(pool, original, Taken[2], "\"minDamage\":8,\"maxDamage\":8,\"damageType\":0,\"valueOptions\":0", "\"minDamage\":8,\"maxDamage\":8,\"damageType\":3,\"valueOptions\":0", "AM38 damageType 0→3", 48211, out detail);
            Ok(ok2, "DRIFT.AM38.damageTypeDrift.ownerExits.legacyRunsOnce", detail);
            bool ok3 = DriftFallback(pool, original, Taken[1], "\"targeted\":1,\"targetCriteria\":{\"targetsAffected\":10,\"friendlyUnits\":1", "\"targeted\":0,\"targetCriteria\":{\"targetsAffected\":10,\"friendlyUnits\":1", "AM5 active.targeted 1→0", 48212, out detail);
            Ok(ok3, "DRIFT.AM5.targetedDrift.ownerExits.legacyRunsOnce", detail);
        }
    }

    // ==================================================================
    //  REG：旁邻回归（本 owner 不碰任何非白名单卡；已在 SectionData 逐张核 32 行已绿；这里补非 duty/ferocity 关键词与原生对象不串）
    // ==================================================================
    static void SectionRegression(List<CardDef> pool)
    {
        var am38 = Get(pool, "AM38"); var sw4 = Get(pool, "SW4");
        Ok(am38 != null && RuleCore.StructuredActiveDamageOwnsKeywordForTest(am38, "duty") && !RuleCore.StructuredActiveDamageOwnsKeywordForTest(am38, "ferocity")
           && !RuleCore.StructuredActiveDamageOwnsKeywordForTest(am38, "rally") && !RuleCore.StructuredActiveDamageOwnsKeywordForTest(am38, "oath") && !RuleCore.StructuredActiveDamageOwnsKeywordForTest(am38, "whileinplay"),
           "REG.AM38.onlyDutyKeywordOwned", "owned duty only");
        Ok(sw4 != null && RuleCore.StructuredActiveDamageOwnsKeywordForTest(sw4, "ferocity") && !RuleCore.StructuredActiveDamageOwnsKeywordForTest(sw4, "duty"),
           "REG.SW4.onlyFerocityKeywordOwned", "owned ferocity only");
        // 其余任何池内卡的任何关键词都不该被本 owner 认领（全池扫描一次；结构上是白名单 id 闸）。
        int bad = 0; string badId = "";
        for (int i = 0; i < pool.Count; i++)
        {
            var cd = pool[i]; if (cd == null || cd.Id == null) continue;
            if (RuleCore.StructuredActiveDamageOwnsKeywordForTest(cd, "duty") || RuleCore.StructuredActiveDamageOwnsKeywordForTest(cd, "ferocity") || RuleCore.StructuredActiveDamageOwnsKeywordForTest(cd, "rally"))
            { if (!RuleCore.StructuredActiveDamageIsWhitelistedForTest(cd.Id)) { bad++; if (badId == "") badId = cd.Id; } }
        }
        Ok(bad == 0 && RuleCore.StructuredActiveDamageWhitelistCountForTest == 4, "REG.poolwide.noForeignOwner", "foreignOwned=" + bad + " first=" + badId + " whitelist=" + RuleCore.StructuredActiveDamageWhitelistCountForTest);
        // 已绿 32 行原 owner（direct_active_ca462/ca320）的静态归属：其中 SOR66 是 hasActiveAbility=1 的 Pray 系卡，本 owner 绝不认领。
        var sor66 = Get(pool, "SOR66"); var sw9 = Get(pool, "SW9");
        Ok(sor66 != null && !RuleCore.StructuredActiveDamageOwnsCardForTest(sor66) && sw9 != null && !RuleCore.StructuredActiveDamageOwnsCardForTest(sw9),
           "REG.green32.anchorCards.SOR66.SW9.notOwned", "sor66=" + (sor66 != null) + " sw9=" + (sw9 != null));
        Ok(RuleCore.StructuredActiveDamageExecutionsForTest == 0, "REG.counter.zeroAfterResetForDriftAndScan", "exec=" + RuleCore.StructuredActiveDamageExecutionsForTest);
    }
}
