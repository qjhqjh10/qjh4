// B476_TraitBuff_Assert.cs — 会话 476 · B04 W2「buffType 3 addTrait（加特性/关键词）」Editor 断言
//
// 覆盖 Core/StructuredAbility_TraitBuff.cs 的 `_structuredTraitBuffRows` **41 行 / 41 卡**（永久 29 + 限时 12）：
//   A 战术正文路 23：永久 16 + untilEndOfTurn 4（ASH47/SW52/TL63/TL64）+ untilPlayerTurnStart 3（98cd…/GSC57/UM60）
//   B 兵种关键词路 17：BL71(Strike) · EC6(Stimulation) · SAU9(Artifice) · GOF62(Strike) · SW6(Artifice) · SW29(Rally) · SW12(Rally) ·
//                    TAU9/TAU35/TAU37(Rally) · TL26(Artifice) · UM16(Codex) · ASH16(Strike,untilEnd) · BL66(Backlash,untilEnd) · GOF81(Mob,untilEnd) ·
//                    SOR33(Rally,untilStart,self) · UM2(Rally,untilStart,chosen)
//   C 兵种数值触发路 1：SW10 Grey Hunter（trigger 195 ThisUnitSummoned，无关键词映射）
// 真实入口：
//   · 战术 23 行：真 RuleCore.PlayCard（手牌→扣费→弃牌→正文队列体→本波 owner）+ PumpActionQueues；ta10 传 chosen=null（truth 自动取全体/随机裁剪），ta30/ta120 点定/督军由 owner 解算。
//   · 兵种关键词 17 行：真池 CardDef 放上场 + RuleCore.FireTriggerAtForTest(载体自带触发关键词) → FireTriggerAt → ExecuteStructuredPilotKeyword → 本波 owner + Pump。
//   · SW10：RuleCore.FireTriggerByNumberForTest(trigger 195) → FireTriggerByNumber → ExecuteStructuredPilotTrigger → 本波 owner + Pump。
//     ⚠️ 以上是派发入口级断言，不冒充整局实战里的自然攻击/阵亡/部署时机。
//   · 到期：不用手工 Sweep；每条限时正例都真调 RuleCore.EndTurn / RuleCore.BeginTurn + PumpActionQueues 走生产 TempBuff 到期路径（EndTurn 的 action61→DelayedInstant 摘除；BeginTurn 的 Instant 逐条摘除）。
// 每行正例（数据驱动 Obs 快照）：结算成功（fired/code OK/扣费/弃牌）· TraitExec==1 且旧 pilot/DH/W3/波1/波2/费用/Draw/Talent 计数全 0 · 命中者 stats 逐格不变且
//   `Keywords` 只有目标词 +层数（纯存在词 tv0 规范成 +1 层；数值词 tv>0 按原值；卡面已印同一词如 GOF62 Stealth 为 base+1）· `TraitEffectValue` +同量 · 本波 TempBuff 命中限时各 1/永久 0；
//   旁观友军/敌军/错误侧/双方督军逐格 `Keywords`+stats 全等基准、无本波 TempBuff；限时到期后命中者 `Keywords`/stats 精确回基准、TraitEffects 该词回 0、TempBuff 清零。
// 边界：同源同刻重复（TAU35 两次 Rally：Markerlight 3→6 合并同一 TraitEffectRecord 累加）；异源同刻叠加（TAU9+TAU35 → 2+3=5 一条记录）；
//   永久+限时同词不同 timingBits 并存各自到期（ASH42 永久 Shuriken2 + ASH47 限时 Shuriken2：4→回合末回 2 且永久记录仍在）；
//   布尔词限时同刻重复规范化两层（GSC57×2 Invulnerable：两层/一条记录/两个 TempBuff → 到期清空）；敌方回合里获得的 untilEndOfTurn 在该敌方回合末撤（helper 探针）；
//   载体离场后已挂在敌方的 intrinsic 限时 Vulnerable 保留到该回合末（BL66）；随机裁剪 maxTargets=2/4 合格者恰盲 2；残骸拒收 addTrait（helper 探针）；
//   盾卫边界：TL26 excludeTrait=Shield 把带盾的载体/督军排除只给无盾队友；UM16/TL51 excludeTrait=Blind 不给已盲者且 Blind 写入攻击型=近战。
// 负例：同形但未取的 3 行（SAU67/UM107 WhileInPlayVariable240 · UM93 WhileInPlay20）及光环/夹数值/自定义文本/其它 buffType 均不被本波认领；SW10 仅数值路 owned。
//   回归：波1 BL54 真 PlayCard、波2 限时 TAU71 真 Rally、限时 BL20 真数值触发仍归原 owner；费用 AM4 / B10 天赋静态仍归原 owner。
// 漂移：只改内存 truth 副本（InstallFromJson，finally 还原原文）逐项改值/去计时/换计时/加旗标/加兄弟/改判据/改触发 → owner false；还原后 41 行重新全部 owned；漂移态 ASH42 真 PlayCard 回落旧路（TraitExec==0）。
// 本代理只跑 Roslyn typecheck（运行时 0 / 编辑器 0）与 Python 静态自检，**未运行 Unity / Editor / Player / 原版**；通过与否以主对话 Unity batchmode 实跑日志为准。
// 独立运行：Unity -batchmode -projectPath d:/4/Unity/MyGame -executeMethod B476_TraitBuff_Assert.Run -quit -logFile <日志>
using System;
using System.Collections.Generic;
using System.Linq;
using RuleEngine;
using UnityEngine;

public static class B476_TraitBuff_Assert
{
    const string Tag = "[B476TRAIT]";
    public static int Pass { get; private set; }
    public static int Fail { get; private set; }
    public static int Gap { get; private set; }
    static readonly HashSet<string> Covered = new HashSet<string>(StringComparer.Ordinal);

    sealed class Mat
    {
        public string Id, Name, Lane, Keyword, Expiry;
        public int Trig, Ca, Pa, TraitNum, TVal, Ta, Friendly, Enemy, Hero, Minions, Self, KwFilter, TraitsFilter, ExcludeTrait, MaxTargets;
        public string TraitKey { get { return RuleCore.StructuredTraitBuffTraitKeyForTest(TraitNum); } }
        public int Add { get { return RuleCore.StructuredTraitBuffInternalValueForTest(TVal); } }
    }

    // id, name, lane(tactic|kw|num), keyword, trigger, ca, pa, traitNum, traitValue, expiry(perm|end|start), ta, friendly, enemy, hero, minions, self, keywordFilter, traitsFilter, excludeTrait, maxTargets
    static readonly string[][] RawMatrix =
    {
        new[] { "ASH42", "Dance of Death", "tactic", "", "0", "30", "0", "1120", "2", "perm", "30", "0", "0", "0", "0", "0", "0", "0", "0", "0" },
        new[] { "ASH37", "Webway Incursion", "tactic", "", "0", "30", "0", "70", "0", "perm", "30", "0", "0", "0", "0", "0", "0", "0", "0", "0" },
        new[] { "AM41", "Move! Move! Move!", "tactic", "", "0", "30", "0", "460", "0", "perm", "10", "1", "0", "0", "1", "0", "5", "0", "0", "0" },
        new[] { "BL71", "Havoc Champion", "kw", "strike", "580", "30", "0", "480", "2", "perm", "10", "0", "1", "0", "1", "0", "0", "0", "0", "0" },
        new[] { "EC6", "Plasma Gun Tormentor", "kw", "stimulation", "710", "40", "0", "350", "1", "perm", "20", "0", "0", "0", "0", "0", "0", "0", "0", "0" },
        new[] { "SAU9", "Ophydian Destroyer", "kw", "artifice", "560", "40", "0", "70", "0", "perm", "20", "0", "0", "0", "0", "0", "0", "0", "0", "0" },
        new[] { "GOF62", "Kommando", "kw", "strike", "580", "40", "10", "70", "0", "perm", "20", "0", "0", "0", "0", "0", "0", "0", "0", "0" },
        new[] { "SW6", "Blood Claw Pack Leader", "kw", "artifice", "560", "30", "0", "1260", "1", "perm", "10", "0", "1", "0", "1", "0", "0", "0", "0", "1" },
        new[] { "SW10", "Grey Hunter", "num", "", "195", "30", "0", "1260", "1", "perm", "10", "0", "1", "0", "1", "0", "0", "0", "0", "1" },
        new[] { "SW29", "Sons of Morkai Eliminator", "kw", "rally", "0", "30", "0", "1260", "1", "perm", "10", "0", "1", "0", "1", "0", "0", "0", "0", "1" },
        new[] { "SW12", "Thunderwolf Cavalry", "kw", "rally", "0", "30", "0", "1260", "1", "perm", "30", "0", "0", "0", "0", "0", "0", "0", "0", "0" },
        new[] { "SW39", "Canis Helix", "tactic", "", "0", "30", "0", "610", "0", "perm", "30", "0", "0", "0", "0", "0", "0", "0", "0", "0" },
        new[] { "SW50", "Hordeslayer", "tactic", "", "0", "30", "0", "1260", "1", "perm", "10", "0", "1", "0", "1", "0", "0", "0", "0", "0" },
        new[] { "TAU9", "Pathfinder", "kw", "rally", "0", "30", "0", "1170", "2", "perm", "30", "0", "0", "0", "0", "0", "0", "0", "0", "0" },
        new[] { "TAU53", "Fortified Positions", "tactic", "", "0", "30", "0", "1160", "0", "perm", "10", "1", "0", "1", "1", "0", "0", "0", "0", "0" },
        new[] { "TAU39", "Kauyon Tactics", "tactic", "", "0", "30", "0", "1170", "2", "perm", "10", "0", "1", "0", "1", "0", "0", "0", "0", "0" },
        new[] { "TAU50", "Priority Target", "tactic", "", "0", "30", "0", "1170", "2", "perm", "30", "0", "0", "0", "0", "0", "0", "0", "0", "0" },
        new[] { "684196db974ab254090f39ef6e89868c", "Shield Generator", "tactic", "", "0", "30", "0", "80", "0", "perm", "30", "0", "0", "0", "0", "0", "0", "0", "0", "0" },
        new[] { "f279c5cf1c3e16e4db6b9df4d941ad11", "Structural Analyzer", "tactic", "", "0", "30", "0", "1170", "2", "perm", "30", "0", "0", "0", "0", "0", "0", "0", "0", "0" },
        new[] { "TAU41", "Zephyr's Grace", "tactic", "", "0", "30", "0", "80", "0", "perm", "30", "0", "0", "0", "0", "0", "0", "0", "0", "0" },
        new[] { "TAU35", "Longstrike", "kw", "rally", "0", "30", "0", "1170", "3", "perm", "30", "0", "0", "0", "0", "0", "0", "0", "0", "0" },
        new[] { "TAU37", "Sun Shark Bomber", "kw", "rally", "0", "30", "0", "1170", "2", "perm", "30", "0", "0", "0", "0", "0", "0", "0", "0", "0" },
        new[] { "TL26", "Maleceptor", "kw", "artifice", "560", "30", "0", "80", "0", "perm", "10", "1", "0", "1", "1", "1", "0", "80", "1", "1" },
        new[] { "TL39", "Ambush Predator", "tactic", "", "0", "30", "0", "985", "0", "perm", "30", "0", "0", "0", "0", "0", "0", "0", "0", "0" },
        new[] { "TL32", "Encircle the Prey", "tactic", "", "0", "30", "0", "70", "0", "perm", "30", "0", "0", "0", "0", "0", "0", "0", "0", "0" },
        new[] { "TL48", "Predator Instincts", "tactic", "", "0", "30", "0", "460", "0", "perm", "30", "0", "0", "0", "0", "0", "0", "0", "0", "0" },
        new[] { "TL51", "Toxic Miasma", "tactic", "", "0", "30", "0", "975", "0", "perm", "10", "0", "1", "1", "1", "0", "0", "975", "1", "2" },
        new[] { "UM16", "Sergeant Allectius", "kw", "codex", "145", "30", "0", "975", "0", "perm", "10", "0", "1", "1", "1", "0", "0", "975", "1", "1" },
        new[] { "UM31", "Sheltered Location", "tactic", "", "0", "30", "0", "985", "0", "perm", "10", "1", "0", "0", "1", "0", "0", "0", "0", "0" },
        new[] { "ASH47", "Bladestorm", "tactic", "", "0", "30", "0", "1120", "2", "end", "10", "1", "0", "1", "1", "0", "0", "0", "0", "0" },
        new[] { "ASH16", "Nuadhu 'Fireheart'", "kw", "strike", "580", "30", "0", "310", "0", "end", "100", "1", "0", "0", "1", "0", "0", "0", "0", "0" },
        new[] { "98cd4c021d615174aba88df6012219c4", "Renowned Bodyguard", "tactic", "", "0", "30", "0", "310", "0", "start", "120", "1", "0", "1", "1", "0", "0", "0", "0", "0" },
        new[] { "BL66", "Ghallaron's Disciple", "kw", "backlash", "80", "30", "0", "480", "1", "end", "10", "0", "1", "1", "1", "0", "0", "0", "0", "0" },
        new[] { "GSC57", "Perfect Ambush", "tactic", "", "0", "30", "0", "310", "0", "start", "30", "0", "0", "0", "0", "0", "0", "0", "0", "0" },
        new[] { "GOF81", "Thump Gun Beast Snagga", "kw", "mob", "300", "40", "0", "350", "1", "end", "20", "0", "0", "0", "0", "0", "0", "0", "0", "0" },
        new[] { "SOR33", "Saint Celestine", "kw", "rally", "0", "40", "0", "310", "0", "start", "20", "0", "0", "0", "0", "0", "0", "0", "0", "0" },
        new[] { "SW52", "Proper Hunt", "tactic", "", "0", "30", "0", "220", "0", "end", "120", "0", "0", "0", "0", "0", "0", "0", "0", "0" },
        new[] { "TL63", "Bounding Leap", "tactic", "", "0", "30", "0", "350", "2", "end", "30", "0", "0", "0", "0", "0", "0", "0", "0", "0" },
        new[] { "TL64", "Ravenous Hunter", "tactic", "", "0", "30", "0", "220", "0", "end", "30", "0", "0", "0", "0", "0", "0", "0", "0", "0" },
        new[] { "UM2", "Octavio Infiltrator", "kw", "rally", "0", "30", "0", "975", "0", "start", "30", "0", "1", "1", "1", "0", "0", "0", "0", "1" },
        new[] { "UM60", "Humanity's Shield", "tactic", "", "0", "30", "0", "310", "0", "start", "120", "0", "0", "0", "0", "0", "0", "0", "0", "0" },
    };
    static Mat[] _rows;
    static Mat[] Rows
    {
        get
        {
            if (_rows != null) return _rows;
            var list = new List<Mat>();
            foreach (var r in RawMatrix)
                list.Add(new Mat
                {
                    Id = r[0], Name = r[1], Lane = r[2], Keyword = r[3], Trig = int.Parse(r[4]), Ca = int.Parse(r[5]), Pa = int.Parse(r[6]),
                    TraitNum = int.Parse(r[7]), TVal = int.Parse(r[8]), Expiry = r[9], Ta = int.Parse(r[10]),
                    Friendly = int.Parse(r[11]), Enemy = int.Parse(r[12]), Hero = int.Parse(r[13]), Minions = int.Parse(r[14]), Self = int.Parse(r[15]),
                    KwFilter = int.Parse(r[16]), TraitsFilter = int.Parse(r[17]), ExcludeTrait = int.Parse(r[18]), MaxTargets = int.Parse(r[19]),
                });
            _rows = list.ToArray();
            return _rows;
        }
    }
    static readonly string[] AllKeywords = { "rally", "strike", "slay", "codex", "cruelty", "stimulation", "uprising", "mob", "teleport", "artifice", "regiment", "backlash", "whileinplay", "whileinplayvariable", "duty", "ambush", "companion", "vanguard", "pack" };
    static readonly int[] AllTriggers = { 0, 20, 40, 60, 80, 120, 145, 190, 195, 240, 300, 301, 410, 500, 560, 580, 600, 605, 680, 690, 710, 720 };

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

    static CardDef Body(string id, int atk, int rng, int hp, int armour = 0)
    {
        return new CardDef(id, id, "unit", "", "common", "Test", 1, atk, hp, rng, armour: armour);
    }
    static CardDef KeywordBody(string id, int keywordId, int atk, int rng, int hp)
    {
        var c = Body(id, atk, rng, hp);
        c.AttachKeywordId(keywordId);
        return c;
    }

    static BattleContext Ctx(List<CardDef> pool, int seed)
    {
        var d0 = new List<CardDef> { new CardDef("B476TB_HERO0", "Hero0", "hero", "", null, "Test", 0, 3, 30, 3) };
        var d1 = new List<CardDef> { new CardDef("B476TB_HERO1", "Hero1", "hero", "", null, "Test", 0, 3, 30, 3) };
        var ctx = RuleCore.NewBattle(d0, d1, seed: seed, shuffle: false, cardPool: pool);
        RuleCore.PumpActionQueues(ctx);
        for (int p = 0; p < 2; p++)
        {
            ctx.Players[p].Hand.Clear(); ctx.Players[p].Deck.Clear(); ctx.Players[p].Discard.Clear();
            ctx.Players[p].Energy = 10; ctx.Players[p].MaxEnergy = 10;
            // 垫牌：避免回合推进 BeginTurn 抽牌时撞空牌库疲劳（B475 首跑教训）。每侧至多抽 3 次，6 张足够。
            for (int i = 0; i < 6; i++) ctx.Players[p].Deck.Add(ctx.NewInstance(new CardDef("B476TB_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0)));
        }
        ctx.Active = 0;     // 合成夹具固定从 0 号位开始；之后全部走真 RuleCore.EndTurn / BeginTurn 推导 Active
        return ctx;
    }

    static void ResetCounters()
    {
        RuleCore.ResetStructuredPilotForTest();
        RuleCore.ResetStructuredDamageHealForTest();
        RuleCore.ResetStructuredDrawDeckForTest();
        RuleCore.ResetStructuredStatCostBuffForTest();
        RuleCore.ResetStructuredTimedStatBuffForTest();
        RuleCore.ResetStructuredCostBuffForTest();
        RuleCore.ResetStructuredTalentGrantForTest();
        RuleCore.ResetStructuredTraitBuffForTest();
    }
    static int TraitExec { get { return RuleCore.StructuredTraitBuffExecutionsForTest; } }
    static int TimedExec { get { return RuleCore.StructuredTimedStatBuffExecutionsForTest; } }
    static int ScbExec { get { return RuleCore.StructuredStatCostBuffExecutionsForTest; } }
    static int CostExec { get { return RuleCore.StructuredCostBuffExecutionsForTest; } }
    static int DhExec { get { return RuleCore.StructuredDamageHealExecutionsForTest; } }
    static int W3Exec { get { return RuleCore.StructuredDamageHealWave3ExecutionsForTest; } }
    static int PilotExec { get { return RuleCore.StructuredPilotExecutionsForTest; } }
    static int DrawExec { get { return RuleCore.StructuredDrawDeckExecutionsForTest; } }
    static int TgExec { get { return RuleCore.StructuredTalentGrantExecutionsForTest; } }
    static bool OthersZero() { return ScbExec == 0 && TimedExec == 0 && CostExec == 0 && DhExec == 0 && W3Exec == 0 && PilotExec == 0 && DrawExec == 0 && TgExec == 0; }
    static bool OnlyTrait(int n) { return TraitExec == n && OthersZero(); }
    static bool OnlyOld(string who, int n)
    {
        bool me = who == "scb" ? ScbExec == n : who == "timed" ? TimedExec == n : who == "w3" ? W3Exec == n : who == "cost" ? CostExec == n : false;
        return me && TraitExec == 0 && PilotExec == 0 && DhExec == 0 && DrawExec == 0 && TgExec == 0
            && (who == "scb" || ScbExec == 0) && (who == "timed" || TimedExec == 0) && (who == "w3" || W3Exec == 0) && (who == "cost" || CostExec == 0);
    }
    static string Counters() { return "trait=" + TraitExec + " timed=" + TimedExec + " scbW1=" + ScbExec + " cost=" + CostExec + " pilot=" + PilotExec + " dh=" + DhExec + " w3=" + W3Exec + " draw=" + DrawExec + " tg=" + TgExec; }

    static UnitState PlaceReady(BattleContext ctx, int p, int slot, CardDef card)
    {
        if (ctx == null || card == null || !BoardSpec.IsValid(slot) || ctx.Players[p].Board[slot] != null) return null;
        var u = new UnitState(ctx.NewInstance(card), false) { Exhausted = false };
        u.DeployedTurn = ctx.Turn; u.PlayOrder = ctx.TakePlayOrder(); u.SetOwnerSeat(p);
        ctx.Players[p].Board[slot] = u;
        return u;
    }

    static int OwnedTraitBuffs(UnitState u)
    {
        if (u == null || u.TempBuffs == null) return 0;
        int n = 0;
        for (int i = 0; i < u.TempBuffs.Count; i++)
        {
            var b = u.TempBuffs[i];
            if (b != null && !string.IsNullOrEmpty(b.Src) && b.Src.StartsWith("B476|", StringComparison.Ordinal)) n++;
        }
        return n;
    }
    static int OwnedOldTimedBuffs(UnitState u)
    {
        if (u == null || u.TempBuffs == null) return 0;
        int n = 0;
        for (int i = 0; i < u.TempBuffs.Count; i++)
        {
            var b = u.TempBuffs[i];
            if (b != null && !string.IsNullOrEmpty(b.Src) && b.Src.StartsWith("B03W2|", StringComparison.Ordinal)) n++;
        }
        return n;
    }
    static Dictionary<string, int> KwMap(UnitState u)
    {
        var d = new Dictionary<string, int>(StringComparer.Ordinal);
        if (u == null) return d;
        foreach (var kv in u.Keywords) d[kv.Key] = kv.Value;
        return d;
    }
    static bool KwEq(Dictionary<string, int> a, Dictionary<string, int> b)
    {
        if (a == null || b == null || a.Count != b.Count) return false;
        foreach (var kv in a) { int v; if (!b.TryGetValue(kv.Key, out v) || v != kv.Value) return false; }
        return true;
    }
    static int RawOf(UnitState u, string kw) { int v; return u != null && KwMap(u).TryGetValue(kw, out v) ? v : 0; }
    static int RecCount(UnitState u, string kw)
    {
        if (u == null) return 0; int n = 0;
        for (int i = 0; i < u.TraitEffects.Count; i++) { var r = u.TraitEffects[i]; if (r != null && r.Trait == kw) n++; }
        return n;
    }
    static int RecValueOfSingle(UnitState u, string kw)
    {
        if (u == null) return -999;
        for (int i = 0; i < u.TraitEffects.Count; i++) { var r = u.TraitEffects[i]; if (r != null && r.Trait == kw) return r.TraitValue; }
        return -999;
    }
    static bool HasRecTiming(UnitState u, string kw, int timingBits)
    {
        if (u == null) return false;
        for (int i = 0; i < u.TraitEffects.Count; i++) { var r = u.TraitEffects[i]; if (r != null && r.Trait == kw && r.TimingBits == timingBits) return true; }
        return false;
    }

    sealed class Obs
    {
        public string Role; public UnitState U; public bool Hit; public int Add;
        public int Atk, Rng, Arm, Hp, Max; public Dictionary<string, int> Kw; public int RecVal;
    }
    static Obs Observe(string role, UnitState u, bool hit, int add)
    {
        if (u == null) return null;
        return new Obs { Role = role, U = u, Hit = hit, Add = hit ? add : 0, Atk = u.Attack, Rng = u.RangedAttack, Arm = u.Armor, Hp = u.Health, Max = u.MaxHealth, Kw = KwMap(u), RecVal = 0 };
    }
    static Obs ObserveN(string role, UnitState u, bool hit, int add, string traitKey)
    {
        var o = Observe(role, u, hit, add);
        if (o != null) o.RecVal = u.TraitEffectValue(traitKey);
        return o;
    }
    static Obs[] ObsN(string traitKey, int add, params object[] roleUnitHitPairs)
    {
        var list = new List<Obs>();
        for (int i = 0; i + 2 < roleUnitHitPairs.Length; i += 3)
            list.Add(ObserveN((string)roleUnitHitPairs[i], (UnitState)roleUnitHitPairs[i + 1], (bool)roleUnitHitPairs[i + 2], add, traitKey));
        return list.ToArray();
    }
    static bool StatsSame(Obs o)
    {
        var u = o.U;
        return u != null && u.Attack == o.Atk && u.RangedAttack == o.Rng && u.Armor == o.Arm && u.Health == o.Hp && u.MaxHealth == o.Max;
    }
    static bool CheckObs(Obs o, string keyword, string expiry)
    {
        if (o == null || o.U == null) return false;
        // 原版 blind(975)：AddEffect case3 置 +0x120=1（近战攻击型）；本引擎 AddKeyword→SyncKeywordState:1244 同跳，且
        // UnitState.RangedAttack 投影 ProjectRangeAttack:1961-1964 `if (IsBlind) return 0;`（原版 get_CurrentRangeAttack 同口径）。
        // ⇒ 命中 blind 的活跃期：Attack/Armor/Hp/Max 不变、IsBlind 真、RangedAttack 读数 0（是真实规则投影，不是测试放宽）；到期摘词后投影回基准。
        bool statsOk;
        if (o.Hit && keyword == "blind")
            statsOk = o.U.Attack == o.Atk && o.U.IsBlind && o.U.RangedAttack == 0 && o.U.Armor == o.Arm && o.U.Health == o.Hp && o.U.MaxHealth == o.Max;
        else
            statsOk = StatsSame(o);
        if (!statsOk) return false;
        var exp = new Dictionary<string, int>(o.Kw, StringComparer.Ordinal);
        if (o.Hit) { int cur; exp.TryGetValue(keyword, out cur); exp[keyword] = cur + o.Add; }
        if (!KwEq(exp, KwMap(o.U))) return false;
        if (o.U.TraitEffectValue(keyword) != o.RecVal + (o.Hit ? o.Add : 0)) return false;
        int nb = OwnedTraitBuffs(o.U);
        if (o.Hit && expiry != "perm") { if (nb != 1) return false; }
        else if (nb != 0) return false;
        return true;
    }
    static bool CheckExpired(Obs o, string keyword)
    {
        if (o == null || o.U == null) return false;
        return StatsSame(o) && KwEq(o.Kw, KwMap(o.U)) && o.U.TraitEffectValue(keyword) == o.RecVal && OwnedTraitBuffs(o.U) == 0;
    }
    static bool AllObs(Obs[] obs, string keyword, string expiry)
    {
        if (obs == null || obs.Length == 0) return false;
        for (int i = 0; i < obs.Length; i++) if (!CheckObs(obs[i], keyword, expiry)) return false;
        return true;
    }
    static string ObsDetail(Obs[] obs, string keyword, string expiry)
    {
        var sb = new System.Text.StringBuilder();
        sb.Append("expiry=" + expiry + " kw=" + keyword);
        foreach (var o in obs)
        {
            if (o == null || o.U == null) { sb.Append(" [null]"); continue; }
            bool ok = CheckObs(o, keyword, expiry);
            sb.Append(" | " + o.Role + (o.Hit ? "*" : "") + " ok=" + ok + " raw(" + keyword + ")=" + RawOf(o.U, keyword) + "/base" + (o.Kw.ContainsKey(keyword) ? o.Kw[keyword].ToString() : "0") + "+" + (o.Hit ? o.Add.ToString() : "0")
              + " rec=" + o.U.TraitEffectValue(keyword) + " buffs=" + OwnedTraitBuffs(o.U) + " stats=" + o.U.Attack + "/" + o.U.RangedAttack + "/" + o.U.Armor + "/" + o.U.Health + "/" + o.U.MaxHealth + " kwN=" + o.U.Keywords.Count);
        }
        return sb.ToString();
    }

    static void EndAndPump(BattleContext ctx) { RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx); }
    static void BeginAndPump(BattleContext ctx) { RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx); }
    /// <summary>从施放者自己的回合出发：回合末 → 对方回合开始 → 对方回合末 → 施放者下个回合开始；返回过期前是否一直保留、到点是否精确撤回。</summary>
    static bool SurvivesUntilOwnerNextTurnStart(BattleContext ctx, int owner, Func<bool> stillActive, Func<bool> expired)
    {
        EndAndPump(ctx);
        bool a = stillActive() && ctx.Active == 1 - owner;
        BeginAndPump(ctx);
        bool b = stillActive();
        EndAndPump(ctx);
        bool c = stillActive() && ctx.Active == owner;
        BeginAndPump(ctx);
        bool d = expired();
        return a && b && c && d;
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
            foreach (var r in Rows)
            {
                var rr = r;
                Try(delegate { Positive(pool, rr); }, "POS_" + rr.Id);
            }
            Try(delegate { BoundarySameSourceRepeat(pool); }, "EDGE_REPEAT");
            Try(delegate { BoundaryDifferentSourcesStack(pool); }, "EDGE_DIFF_SOURCE");
            Try(delegate { BoundaryPermanentPlusTimed(pool); }, "EDGE_PERM_TIMED");
            Try(delegate { BoundaryBooleanTimedRepeat(pool); }, "EDGE_BOOL_TIMED");
            Try(delegate { BoundaryRandomMaxTargetsTruncates(pool); }, "EDGE_RANDOM_MAX");
            Try(delegate { BoundaryCarrierLeavesBL66(pool); }, "EDGE_CARRIER_LEAVES");
            Try(delegate { ProbeUntilEndObtainedInEnemyTurn(pool); }, "PROBE_ENEMY_TURN_END");
            Try(delegate { ProbeRemnantReject(pool); }, "PROBE_REMNANT");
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
    //  DATA：表长/ids/truth/owner 单通道/旧主不相交（只查不执行）
    // ==================================================================
    static bool W2OwnsAny(CardDef c)
    {
        if (c == null) return false;
        bool owned = RuleCore.StructuredTraitBuffOwnsTacticForTest(c);
        foreach (var k in AllKeywords) owned |= RuleCore.StructuredTraitBuffOwnsKeywordForTest(c, k);
        foreach (var n in AllTriggers) owned |= RuleCore.StructuredTraitBuffOwnsTriggerForTest(c, n);
        return owned;
    }
    static bool OldOwnersAny(CardDef c)
    {
        if (c == null) return false;
        bool old = RuleCore.StructuredStatCostBuffOwnsTacticForTest(c) || RuleCore.StructuredTimedStatBuffOwnsTacticForTest(c) || RuleCore.StructuredCostBuffOwnsTacticForTest(c);
        foreach (var k in AllKeywords)
        {
            old |= RuleCore.StructuredPilotOwnsKeywordForTest(c, k);
            old |= RuleCore.StructuredDamageHealOwnsKeywordForTest(c, k);
            old |= RuleCore.StructuredStatCostBuffOwnsKeywordForTest(c, k);
            old |= RuleCore.StructuredTimedStatBuffOwnsKeywordForTest(c, k);
            old |= RuleCore.StructuredCostBuffOwnsKeywordForTest(c, k);
        }
        foreach (var n in AllTriggers)
        {
            old |= RuleCore.StructuredPilotOwnsTriggerForTest(c, n);
            old |= RuleCore.StructuredDamageHealOwnsTriggerForTest(c, n);
            old |= RuleCore.StructuredStatCostBuffOwnsTriggerForTest(c, n);
            old |= RuleCore.StructuredTimedStatBuffOwnsTriggerForTest(c, n);
            old |= RuleCore.StructuredCostBuffOwnsTriggerForTest(c, n);
        }
        old |= RuleCore.StructuredDamageHealOwnsTacticForTest(c) || RuleCore.StructuredDrawDeckOwnsTacticForTest(c);
        return old;
    }

    static void SectionData(List<CardDef> pool, string originalTruth)
    {
        Ok(RuleCore.StructuredTraitBuffCountForTest == Rows.Length && Rows.Length == 41, "data.count.41", "runtime=" + RuleCore.StructuredTraitBuffCountForTest + " matrix=" + Rows.Length);
        var ids = RuleCore.StructuredTraitBuffIdsForTest();
        bool same = ids != null && ids.Length == Rows.Length && ids.Distinct().Count() == ids.Length;
        if (same) foreach (var r in Rows) same &= ids.Contains(r.Id);
        Ok(same && Rows.Select(r => r.Id).Distinct().Count() == Rows.Length, "data.idsMatchMatrix.unique", "n=" + (ids == null ? -1 : ids.Length));
        bool rawIds = originalTruth.Contains("\"id\":\"ASH42\"") && originalTruth.Contains("\"id\":\"TAU35\"") && originalTruth.Contains("\"id\":\"684196db974ab254090f39ef6e89868c\"");
        Ok(rawIds, "data.rawTruth.containsWhitelistIds");

        int tacticN = Rows.Count(r => r.Lane == "tactic"), kwN = Rows.Count(r => r.Lane == "kw"), numN = Rows.Count(r => r.Lane == "num");
        int permN = Rows.Count(r => r.Expiry == "perm"), endN = Rows.Count(r => r.Expiry == "end"), startN = Rows.Count(r => r.Expiry == "start");
        int presenceN = Rows.Count(r => r.TVal == 0), valuedN = Rows.Count(r => r.TVal > 0);
        int exN = Rows.Count(r => r.ExcludeTrait != 0), maxN = Rows.Count(r => r.MaxTargets > 0);
        Ok(tacticN == 23 && kwN == 17 && numN == 1, "data.familyCounts.tactic23.keyword17.numeric1", "tactic=" + tacticN + " kw=" + kwN + " num=" + numN);
        Ok(permN == 29 && endN == 7 && startN == 5, "data.expiryCounts.perm29.untilEndOfTurn7.untilPlayerTurnStart5", "perm=" + permN + " end=" + endN + " start=" + startN);
        Ok(presenceN == 23 && valuedN == 18 && exN == 3 && maxN == 7, "data.traitShape.presence23.valued18.excludeTrait3.maxTargets7", "presence=" + presenceN + " valued=" + valuedN + " exTrait=" + exN + " maxT=" + maxN);
        Ok(RuleCore.StructuredStatCostBuffCountForTest == 30 && RuleCore.StructuredTimedStatBuffCountForTest == 16 && RuleCore.StructuredCostBuffCountForTest == 4 && RuleCore.StructuredTalentGrantCountForTest == 96,
           "data.earlierOwnerTablesUnchanged.30.16.4.96", "w1=" + RuleCore.StructuredStatCostBuffCountForTest + " timed=" + RuleCore.StructuredTimedStatBuffCountForTest + " cost=" + RuleCore.StructuredCostBuffCountForTest + " talent=" + RuleCore.StructuredTalentGrantCountForTest);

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
                    int wantEnd = r.Expiry == "end" ? 1 : 0, wantStart = r.Expiry == "start" ? 1 : 0;
                    truthOk = a.trigger == r.Trig && a.triggerValue == 0 && a.priority == 0 && a.abilityContext == 0 && a.randomAbilityChoice == 0
                              && lg.chosenAbility == r.Ca && lg.playersAffected == r.Pa && lg.furtherMultiplier == 0 && lg.chanceOfHappening == 0 && lg.checkIfCasterInPlay == 0
                              && b.buffType == 3 && b.trait == r.TraitNum && b.traitValue == r.TVal
                              && b.untilEndOfTurn == wantEnd && b.untilPlayerTurnStart == wantStart && b.untilEnemyTurnStart == 0 && b.untilFollowingPlayerTurnStart == 0 && b.untilNextAttack == 0
                              && b.extrinsic == 0 && b.extrinsicVariable == 0 && b.doNotStack == 0 && b.markOfChaosType == 0 && b.daemonHostType == 0 && b.mutationType == 0 && b.newRace == 0 && b.permanentBuff == 0 && b.triggerEnchantAnim == 0
                              && b.meleeAttackChange == 0 && b.rangeAttackChange == 0 && b.armourChange == 0 && b.healthChange == 0 && b.costChange == 0 && b.randomValueChange == 0
                              && b.meleeAttackValueOptions == 0 && b.rangeAttackValueOptions == 0 && b.armourValueOptions == 0 && b.healthValueOptions == 0 && b.costValueOptions == 0
                              && string.IsNullOrEmpty(b.effectName) && string.IsNullOrEmpty(b.effectText) && (b.enchantment == null || (b.enchantment.m_FileID == 0 && b.enchantment.m_PathID == 0))
                              && tc.targetsAffected == r.Ta && tc.friendlyUnits == r.Friendly && tc.enemyUnits == r.Enemy && tc.includeHero == r.Hero && tc.includeMinions == r.Minions
                              && tc.includeSelf == r.Self && tc.keywordFilter == r.KwFilter && tc.traitsFilter == r.TraitsFilter && tc.excludeTrait == r.ExcludeTrait && tc.conditionsFilter == 0
                              && tc.maxTargets == r.MaxTargets && tc.targetSelectMethod == 0;
                    got = "trig=" + a.trigger + " ca=" + lg.chosenAbility + " pa=" + lg.playersAffected + " fm=" + lg.furtherMultiplier + " type=" + b.buffType + " trait/tv=" + b.trait + "/" + b.traitValue
                          + " until(end/playerStart/enemyStart/following/nextAtk)=" + b.untilEndOfTurn + "/" + b.untilPlayerTurnStart + "/" + b.untilEnemyTurnStart + "/" + b.untilFollowingPlayerTurnStart + "/" + b.untilNextAttack
                          + " ext=" + b.extrinsic + "/" + b.extrinsicVariable + " dns=" + b.doNotStack + " ta=" + tc.targetsAffected + " fr/en/hero/min/self/kw/tr/exT/maxT=" + tc.friendlyUnits + "/" + tc.enemyUnits + "/" + tc.includeHero + "/" + tc.includeMinions + "/" + tc.includeSelf + "/" + tc.keywordFilter + "/" + tc.traitsFilter + "/" + tc.excludeTrait + "/" + tc.maxTargets;
                }
            }
            Ok(card != null && truthOk && r.TraitKey != null && r.Add >= 1, "data.truth." + r.Id, got + " key=" + r.TraitKey + " add=" + r.Add);

            bool okKw = true, okTr = true;
            if (card != null)
            {
                foreach (var k in AllKeywords) okKw &= RuleCore.StructuredTraitBuffOwnsKeywordForTest(card, k) == (r.Lane == "kw" && string.Equals(k, r.Keyword, StringComparison.Ordinal));
                foreach (var n in AllTriggers) okTr &= RuleCore.StructuredTraitBuffOwnsTriggerForTest(card, n) == (r.Lane == "num" && n == r.Trig);
            }
            bool tacOwned = card != null && RuleCore.StructuredTraitBuffOwnsTacticForTest(card);
            bool laneOk = okKw && okTr && tacOwned == (r.Lane == "tactic");
            if (r.Lane == "tactic")
            {
                var probe = PlaceReady(Ctx(pool, 11), 0, 2, Body("B476TB_BODYPROBE", 3, 3, 10));
                bool bodyPlain = card != null && RuleCore.StructuredTraitBuffOwnsTacticBodyForTest(card, null) && RuleCore.StructuredTraitBuffOwnsTacticBodyForTest(card, probe);
                bool autoExpect = r.Ta == 10;
                bool autoOk = card != null && RuleCore.StructuredTraitBuffTacticIsAutoAllForTest(card, null) == autoExpect && RuleCore.StructuredTraitBuffTacticIsAutoAllForTest(card, probe) == autoExpect;
                laneOk &= bodyPlain && autoOk;
            }
            if (r.Lane == "num")
            {
                var probe = PlaceReady(Ctx(pool, 12), 0, 2, Body("B476TB_NUMPROBE", 3, 3, 10));
                laneOk &= card != null && RuleCore.StructuredTraitBuffOwnsTriggerForTest(card, r.Trig) && !RuleCore.StructuredTraitBuffOwnsKeywordForTest(card, "rally") && !RuleCore.StructuredTraitBuffOwnsKeywordForTest(card, "strike");
            }
            Ok(card != null && laneOk, "data.owner." + r.Id + "." + r.Lane + "." + r.Trig, "keywordOnly=" + okKw + " triggerOnly=" + okTr + " tactic=" + tacOwned);
            Ok(card != null && !OldOwnersAny(card), "data.oldOwners.disjoint." + r.Id, "oldOwnsAny=" + OldOwnersAny(card));
        }
        bool prevDisjoint = true; string bad = "";
        var prevIds = new List<string>();
        prevIds.AddRange(RuleCore.StructuredStatCostBuffIdsForTest()); prevIds.AddRange(RuleCore.StructuredTimedStatBuffIdsForTest()); prevIds.AddRange(RuleCore.StructuredCostBuffIdsForTest()); prevIds.AddRange(RuleCore.StructuredTalentGrantIdsForTest());
        foreach (var id in prevIds.Distinct()) { var c = Get(pool, id); if (c != null && W2OwnsAny(c)) { prevDisjoint = false; bad += " " + id; } }
        Ok(prevDisjoint, "data.earlierOwnerIds.notOwnedByW2", "checked=" + prevIds.Distinct().Count() + bad);
        Ok(OnlyTrait(0), "data.ownershipChecks.didNotExecute", Counters());
    }

    // ==================================================================
    //  正例（41 行逐行走真实入口；每行一条 PASS/FAIL）
    // ==================================================================
    static void Positive(List<CardDef> pool, Mat r)
    {
        switch (r.Id)
        {
            case "ASH42": case "ASH37": case "SW39": case "TAU41": case "684196db974ab254090f39ef6e89868c":
            case "TL39": case "TL32": case "TL48": case "GSC57": case "TL63": case "TL64":
                PosTacticChosen(pool, r, true); break;
            case "TAU50": case "f279c5cf1c3e16e4db6b9df4d941ad11":
                PosTacticChosen(pool, r, false); break;
            case "AM41": PosTacticAm41(pool, r); break;
            case "SW50": PosTacticEnemyMinions(pool, r); break;
            case "TAU39": PosTacticTau39(pool, r); break;
            case "TAU53": PosTacticFriendlyWithHero(pool, r); break;
            case "TL51": PosTacticTl51(pool, r); break;
            case "UM31": PosTacticUm31(pool, r); break;
            case "ASH47": PosTacticAsh47(pool, r); break;
            case "98cd4c021d615174aba88df6012219c4": PosTacticOwnHeroStart(pool, r); break;
            case "SW52": PosTacticOwnHeroEnd(pool, r); break;
            case "UM60": PosTacticOwnHeroStart(pool, r); break;
            case "EC6": case "SAU9": case "GOF62": case "GOF81": case "SOR33":
                PosUnitSelfKeyword(pool, r); break;
            case "BL71": PosUnitBl71(pool, r); break;
            case "TL26": PosUnitTl26(pool, r); break;
            case "UM16": PosUnitUm16(pool, r); break;
            case "SW6": PosUnitRandomOne(pool, r); break;
            case "SW29": PosUnitRandomOne(pool, r); break;
            case "SW10": PosUnitSw10Numeric(pool, r); break;
            case "SW12": case "TAU9": case "TAU35": case "TAU37":
                PosUnitChosenEnemy(pool, r); break;
            case "ASH16": PosUnitAsh16Adjacent(pool, r); break;
            case "BL66": PosUnitBl66Enemies(pool, r); break;
            case "UM2": PosUnitUm2(pool, r); break;
            default: Ok(false, "positive." + r.Id + ".noFixture", "missing fixture branch"); break;
        }
    }

    static bool PaidAndGone(BattleContext ctx, PlayerState ps, CardInstance inst, int code, int cost, out bool discardExact)
    {
        discardExact = ps.Discard.Count == 1 && inst != null && ReferenceEquals(ps.Discard[0], inst);
        return code == RuleCodes.OK && ps.Energy == 10 - cost && inst != null && !ps.Hand.Contains(inst);
    }

    // 通用 ta30 点定行（13 行：永久 8 + untilEndOfTurn TL63/TL64/GSC57? GSC57 start；明细见 switch）。
    static void PosTacticChosen(List<CardDef> pool, Mat r, bool targetFriendly)
    {
        ResetCounters();
        var card = Get(pool, r.Id); var ctx = Ctx(pool, 1301); var ps = ctx.Players[0]; var os = ctx.Players[1];
        // 684 Shield Generator 的卡面限定 friendly Battlesuit：点定目标用 KeywordId=25(Battlesuit) 的合成兵，满足旧 CanPlayTactic 的选靶合法性。
        CardDef tgtDef = r.Id == "684196db974ab254090f39ef6e89868c" ? KeywordBody("B476_" + r.Id + "_TGT_BATTLESUIT_KW25", 25, 4, 4, 20) : Body("B476_" + r.Id + "_TGT", 4, 4, 20);
        var tgt = PlaceReady(ctx, targetFriendly ? 0 : 1, 2, tgtDef);
        var same = PlaceReady(ctx, targetFriendly ? 0 : 1, 3, Body("B476_" + r.Id + "_SAME_SIDE_BYSTANDER", 5, 2, 20));
        var other = PlaceReady(ctx, targetFriendly ? 1 : 0, 2, Body("B476_" + r.Id + "_OTHER_SIDE_BYSTANDER", 3, 6, 20));
        if (tgt == null || same == null || other == null) { Ok(false, "positive." + r.Id + ".fixture", "PlaceReady null"); return; }
        var obs = ObsN(r.TraitKey, r.Add, "target", tgt, true, targetFriendly ? "allyOther" : "enemyOther", same, false, targetFriendly ? "foe" : "ally", other, false, "ownW", ps.Warlord, false, "foeW", os.Warlord, false);
        var inst = ctx.NewInstance(card); ps.Hand.Add(inst);
        int code = RuleCore.PlayCard(ctx, 0, 0, -1, tgt); RuleCore.PumpActionQueues(ctx);
        bool discardExact; bool paid = PaidAndGone(ctx, ps, inst, code, card == null ? -99 : card.Cost, out discardExact);
        bool applied = card != null && paid && OnlyTrait(1) && AllObs(obs, r.TraitKey, r.Expiry);
        bool done = applied;
        if (r.Expiry == "end")
        {
            EndAndPump(ctx);
            done = applied && ctx.Active == 1 && CheckExpired(obs[0], r.TraitKey) && AllObs(new[] { obs[1], obs[2], obs[3], obs[4] }, r.TraitKey, "perm");
        }
        else if (r.Expiry == "start")
        {
            done = applied && ctx.Active == 0 && SurvivesUntilOwnerNextTurnStart(ctx, 0,
                () => AllObs(obs, r.TraitKey, "start"),
                () => CheckExpired(obs[0], r.TraitKey) && AllObs(new[] { obs[1], obs[2], obs[3], obs[4] }, r.TraitKey, "perm"));
        }
        Ok(done, r.Id + "." + r.Lane + ".realPlay.ta30.chosen." + r.TraitKey + "." + r.Expiry + ".onlyChosen.exactTraitValue",
           "code=" + code + " energy=" + ps.Energy + "/" + (card == null ? -99 : 10 - card.Cost) + " discard=" + ps.Discard.Count + " discardExact=" + discardExact + " " + Counters() + " || " + ObsDetail(obs, r.TraitKey, r.Expiry) + " active=" + ctx.Active);
        Covered.Add(r.Id);
    }

    // AM41 Move! Move! Move!：ta10 己方 Infantry(keywordFilter=5) 全部获得 Flank 永久；Vehicle/敌方 Infantry/督军不命中。
    static void PosTacticAm41(List<CardDef> pool, Mat r)
    {
        ResetCounters();
        var card = Get(pool, r.Id); var ctx = Ctx(pool, 1302); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var infA = PlaceReady(ctx, 0, 2, KeywordBody("B476_AM41_INF_A", 5, 4, 4, 8));
        var infB = PlaceReady(ctx, 0, 3, KeywordBody("B476_AM41_INF_B", 5, 3, 5, 7));
        var veh = PlaceReady(ctx, 0, 1, KeywordBody("B476_AM41_VEHICLE", 10, 6, 6, 9));
        var foeInf = PlaceReady(ctx, 1, 2, KeywordBody("B476_AM41_ENEMY_INF", 5, 3, 3, 20));
        var obs = ObsN(r.TraitKey, r.Add, "infA", infA, true, "infB", infB, true, "vehicle(not infantry)", veh, false, "enemyInfantry(wrong side)", foeInf, false, "ownW(not included)", ps.Warlord, false, "foeW", os.Warlord, false);
        var inst = ctx.NewInstance(card); ps.Hand.Add(inst);
        int code = RuleCore.PlayCard(ctx, 0, 0, -1, null); RuleCore.PumpActionQueues(ctx);
        bool discardExact; bool paid = PaidAndGone(ctx, ps, inst, code, card == null ? -99 : card.Cost, out discardExact);
        bool applied = card != null && paid && OnlyTrait(1) && AllObs(obs, r.TraitKey, "perm");
        Ok(applied, "AM41.MoveMoveMove.tactic.realPlay.ta10.friendlyInfantryOnly.flank.permanent.allEligibleHit",
           "code=" + code + " energy=" + ps.Energy + "/" + (card == null ? -99 : 10 - card.Cost) + " discard=" + ps.Discard.Count + " " + Counters() + " || " + ObsDetail(obs, r.TraitKey, "perm"));
        Covered.Add(r.Id);
    }

    // SW50 Hordeslayer：ta10 敌方全部随从 Hunt Mark 1 永久；敌方督军(includeHero=0)/己方/己方督军不命中。
    static void PosTacticEnemyMinions(List<CardDef> pool, Mat r)
    {
        ResetCounters();
        var card = Get(pool, r.Id); var ctx = Ctx(pool, 1303); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var ally = PlaceReady(ctx, 0, 2, Body("B476_SW50_ALLY", 4, 4, 20));
        var ea = PlaceReady(ctx, 1, 2, Body("B476_SW50_ENEMY_A", 3, 3, 20));
        var eb = PlaceReady(ctx, 1, 3, Body("B476_SW50_ENEMY_B", 5, 5, 20));
        var obs = ObsN(r.TraitKey, r.Add, "ally", ally, false, "enemyA", ea, true, "enemyB", eb, true, "ownW", ps.Warlord, false, "foeW(hero excluded)", os.Warlord, false);
        var inst = ctx.NewInstance(card); ps.Hand.Add(inst);
        int code = RuleCore.PlayCard(ctx, 0, 0, -1, null); RuleCore.PumpActionQueues(ctx);
        bool discardExact; bool paid = PaidAndGone(ctx, ps, inst, code, card == null ? -99 : card.Cost, out discardExact);
        bool applied = card != null && paid && OnlyTrait(1) && AllObs(obs, r.TraitKey, "perm");
        Ok(applied, "SW50.Hordeslayer.tactic.realPlay.ta10.allEnemyMinions.huntMark1.permanent.enemyWarlordExcluded",
           "code=" + code + " energy=" + ps.Energy + "/" + (card == null ? -99 : 10 - card.Cost) + " discard=" + ps.Discard.Count + " " + Counters() + " || " + ObsDetail(obs, r.TraitKey, "perm"));
        Covered.Add(r.Id);
    }

    // TAU39 Kauyon Tactics：ta10 敌方全部随从 Markerlight 2 永久（值 2）；敌方督军不命中。
    static void PosTacticTau39(List<CardDef> pool, Mat r)
    {
        ResetCounters();
        var card = Get(pool, r.Id); var ctx = Ctx(pool, 1304); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var ally = PlaceReady(ctx, 0, 2, Body("B476_TAU39_ALLY", 4, 4, 20));
        var ea = PlaceReady(ctx, 1, 2, Body("B476_TAU39_ENEMY_A", 3, 3, 20));
        var eb = PlaceReady(ctx, 1, 3, Body("B476_TAU39_ENEMY_B", 5, 5, 20));
        var obs = ObsN(r.TraitKey, r.Add, "ally", ally, false, "enemyA", ea, true, "enemyB", eb, true, "ownW", ps.Warlord, false, "foeW(hero excluded)", os.Warlord, false);
        var inst = ctx.NewInstance(card); ps.Hand.Add(inst);
        int code = RuleCore.PlayCard(ctx, 0, 0, -1, null); RuleCore.PumpActionQueues(ctx);
        bool discardExact; bool paid = PaidAndGone(ctx, ps, inst, code, card == null ? -99 : card.Cost, out discardExact);
        bool applied = card != null && paid && OnlyTrait(1) && AllObs(obs, r.TraitKey, "perm") && ea.KwValue("markerlight") == 2 && eb.KwValue("markerlight") == 2;
        Ok(applied, "TAU39.KauyonTactics.tactic.realPlay.ta10.allEnemyMinions.markerlightPlus2.permanent.exactValue2",
           "code=" + code + " energy=" + ps.Energy + "/" + (card == null ? -99 : 10 - card.Cost) + " discard=" + ps.Discard.Count + " " + Counters() + " || " + ObsDetail(obs, r.TraitKey, "perm"));
        Covered.Add(r.Id);
    }

    // TAU53 Fortified Positions：ta10 己方 hero+随从 Long Range(纯存在词 tv0→1 层) 永久；敌方/敌方督军不命中。
    static void PosTacticFriendlyWithHero(List<CardDef> pool, Mat r)
    {
        ResetCounters();
        var card = Get(pool, r.Id); var ctx = Ctx(pool, 1305); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var a = PlaceReady(ctx, 0, 2, Body("B476_TAU53_A", 4, 4, 20));
        var b = PlaceReady(ctx, 0, 3, Body("B476_TAU53_B", 2, 6, 20));
        var foe = PlaceReady(ctx, 1, 2, Body("B476_TAU53_FOE", 3, 3, 20));
        var obs = ObsN(r.TraitKey, r.Add, "allyA", a, true, "allyB", b, true, "ownW", ps.Warlord, true, "foe", foe, false, "foeW", os.Warlord, false);
        var inst = ctx.NewInstance(card); ps.Hand.Add(inst);
        int code = RuleCore.PlayCard(ctx, 0, 0, -1, null); RuleCore.PumpActionQueues(ctx);
        bool discardExact; bool paid = PaidAndGone(ctx, ps, inst, code, card == null ? -99 : card.Cost, out discardExact);
        bool applied = card != null && paid && OnlyTrait(1) && AllObs(obs, r.TraitKey, "perm");
        Ok(applied, "TAU53.FortifiedPositions.tactic.realPlay.ta10.friendlyHeroAndMinions.longrange.permanent.exactPresence",
           "code=" + code + " energy=" + ps.Energy + "/" + (card == null ? -99 : 10 - card.Cost) + " discard=" + ps.Discard.Count + " " + Counters() + " || " + ObsDetail(obs, r.TraitKey, "perm"));
        Covered.Add(r.Id);
    }

    // TL51 Toxic Miasma：ta10 敌方 hero+随从、excludeTrait=1 traitsFilter=975(blind) maxTargets=2。_board 上两名合格 + 一名已盲 + 敌方督军已盲 ⇒ 恰 EA/EB 盲，已盲者不动，攻击型改近战。
    static void PosTacticTl51(List<CardDef> pool, Mat r)
    {
        ResetCounters();
        var card = Get(pool, r.Id); var ctx = Ctx(pool, 1306); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var ally = PlaceReady(ctx, 0, 2, Body("B476_TL51_ALLY", 4, 4, 20));
        var ea = PlaceReady(ctx, 1, 2, Body("B476_TL51_ENEMY_A", 2, 5, 20));     // 近战2 < 远程5 ⇒ 自动攻击型=远程(2)，被 Blind 后应改近战(1) 且远程投影0
        var eb = PlaceReady(ctx, 1, 3, Body("B476_TL51_ENEMY_B", 3, 6, 20));
        var already = PlaceReady(ctx, 1, 1, Body("B476_TL51_ALREADY_BLIND", 2, 7, 20));
        int eaType0 = ea.CurrentAttackType, ebType0 = eb.CurrentAttackType;
        already.AddKeyword("blind", 1); os.Warlord.AddKeyword("blind", 1);     // 夹具：已盲者被 excludeTrait 排除
        var obs = ObsN(r.TraitKey, r.Add, "ally", ally, false, "enemyA(eligible)", ea, true, "enemyB(eligible)", eb, true, "enemyAlreadyBlind(excluded)", already, false, "enemyWarlordAlreadyBlind(excluded)", os.Warlord, false, "ownW", ps.Warlord, false);
        bool preRaw = RawOf(already, "blind") == 1 && RawOf(os.Warlord, "blind") == 1 && eaType0 != UnitState.AttackTypeMelee && ebType0 != UnitState.AttackTypeMelee;
        var inst = ctx.NewInstance(card); ps.Hand.Add(inst);
        int code = RuleCore.PlayCard(ctx, 0, 0, -1, null); RuleCore.PumpActionQueues(ctx);
        bool discardExact; bool paid = PaidAndGone(ctx, ps, inst, code, card == null ? -99 : card.Cost, out discardExact);
        bool blindSideEffect = ea.CurrentAttackType == UnitState.AttackTypeMelee && eb.CurrentAttackType == UnitState.AttackTypeMelee && ea.RangedAttack == 0 && eb.RangedAttack == 0 && ea.Attack == 2 && eb.Attack == 3;
        bool applied = card != null && preRaw && paid && OnlyTrait(1) && AllObs(obs, r.TraitKey, "perm") && blindSideEffect;
        Ok(applied, "TL51.ToxicMiasma.tactic.realPlay.ta10.enemiesWithoutBlind.maxTargets2.randomAllHitWhenTwoEligible.excludeTrait.blindMakesRangedUnitsMeleeAndZeroesRangeProjection",
           "code=" + code + " energy=" + ps.Energy + "/" + (card == null ? -99 : 10 - card.Cost) + " discard=" + ps.Discard.Count + " " + Counters() + " eaAtkType=" + eaType0 + "->" + ea.CurrentAttackType + " ebAtkType=" + ebType0 + "->" + eb.CurrentAttackType + " eaAtk/Rng=" + ea.Attack + "/" + ea.RangedAttack + " ebAtk/Rng=" + eb.Attack + "/" + eb.RangedAttack + " || " + ObsDetail(obs, r.TraitKey, "perm"));
        Covered.Add(r.Id);
    }

    // UM31 Sheltered Location：ta10 friendlyUnits+includeMinions（不含督军）→ 己方随从 Camouflage 永久；督军/敌不命中。
    static void PosTacticUm31(List<CardDef> pool, Mat r)
    {
        ResetCounters();
        var card = Get(pool, r.Id); var ctx = Ctx(pool, 1307); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var a = PlaceReady(ctx, 0, 2, Body("B476_UM31_A", 4, 4, 20));
        var b = PlaceReady(ctx, 0, 3, Body("B476_UM31_B", 2, 6, 20));
        var foe = PlaceReady(ctx, 1, 2, Body("B476_UM31_FOE", 3, 3, 20));
        var obs = ObsN(r.TraitKey, r.Add, "allyA", a, true, "allyB", b, true, "ownW(hero not included)", ps.Warlord, false, "foe", foe, false, "foeW", os.Warlord, false);
        var inst = ctx.NewInstance(card); ps.Hand.Add(inst);
        int code = RuleCore.PlayCard(ctx, 0, 0, -1, null); RuleCore.PumpActionQueues(ctx);
        bool discardExact; bool paid = PaidAndGone(ctx, ps, inst, code, card == null ? -99 : card.Cost, out discardExact);
        bool applied = card != null && paid && OnlyTrait(1) && AllObs(obs, r.TraitKey, "perm");
        Ok(applied, "UM31.ShelteredLocation.tactic.realPlay.ta10.friendlyMinionsOnly.camouflage.permanent.warlordExcluded",
           "code=" + code + " energy=" + ps.Energy + "/" + (card == null ? -99 : 10 - card.Cost) + " discard=" + ps.Discard.Count + " " + Counters() + " || " + ObsDetail(obs, r.TraitKey, "perm"));
        Covered.Add(r.Id);
    }

    // ASH47 Bladestorm：ta10 己方 hero+随从 Shuriken 2 untilEndOfTurn；回合末到期精确回基准。
    static void PosTacticAsh47(List<CardDef> pool, Mat r)
    {
        ResetCounters();
        var card = Get(pool, r.Id); var ctx = Ctx(pool, 1308); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var a = PlaceReady(ctx, 0, 2, Body("B476_ASH47_A", 4, 4, 20));
        var b = PlaceReady(ctx, 0, 3, Body("B476_ASH47_B", 5, 2, 20));
        var foe = PlaceReady(ctx, 1, 2, Body("B476_ASH47_FOE", 3, 3, 20));
        var obs = ObsN(r.TraitKey, r.Add, "allyA", a, true, "allyB", b, true, "ownW", ps.Warlord, true, "foe", foe, false, "foeW", os.Warlord, false);
        var inst = ctx.NewInstance(card); ps.Hand.Add(inst);
        int code = RuleCore.PlayCard(ctx, 0, 0, -1, null); RuleCore.PumpActionQueues(ctx);
        bool discardExact; bool paid = PaidAndGone(ctx, ps, inst, code, card == null ? -99 : card.Cost, out discardExact);
        bool applied = card != null && paid && OnlyTrait(1) && AllObs(obs, r.TraitKey, "end")
                       && a.KwValue("shuriken") == 2 && b.KwValue("shuriken") == 2 && ps.Warlord.KwValue("shuriken") == 2;
        EndAndPump(ctx);
        bool expired = ctx.Active == 1 && CheckExpired(obs[0], r.TraitKey) && CheckExpired(obs[1], r.TraitKey) && CheckExpired(obs[2], r.TraitKey)
                       && AllObs(new[] { obs[3], obs[4] }, r.TraitKey, "perm");
        Ok(applied && expired, "ASH47.Bladestorm.tactic.realPlay.ta10.friendlyHeroAndMinions.shurikenPlus2.untilEndOfTurn.expiresAtTurnEnd",
           "code=" + code + " energy=" + ps.Energy + "/" + (card == null ? -99 : 10 - card.Cost) + " discard=" + ps.Discard.Count + " " + Counters() + " || " + ObsDetail(obs, r.TraitKey, "end") + " afterEnd active=" + ctx.Active);
        Covered.Add(r.Id);
    }

    // 98cd Renowned Bodyguard / UM60 Humanity's Shield：ta120 friendlyHero ⇒ 只给施放方 P0 督军 Invulnerable untilPlayerTurnStart。
    // 己方随从/敌方随从/敌方督军不命中；跨过整个 P1 回合，到 P0 下个回合开始才撤。
    static void PosTacticOwnHeroStart(List<CardDef> pool, Mat r)
    {
        ResetCounters();
        var card = Get(pool, r.Id); var ctx = Ctx(pool, 1310); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var ally = PlaceReady(ctx, 0, 2, Body("B476_" + r.Id + "_ALLY", 4, 4, 20));
        var foe = PlaceReady(ctx, 1, 2, Body("B476_" + r.Id + "_FOE", 3, 3, 20));
        var obs = ObsN(r.TraitKey, r.Add, "ownWarlord(ta120)", ps.Warlord, true, "allyMinion(not hero)", ally, false, "enemyMinion", foe, false, "enemyWarlord", os.Warlord, false);
        var inst = ctx.NewInstance(card); ps.Hand.Add(inst);
        int code = RuleCore.PlayCard(ctx, 0, 0, -1, null); RuleCore.PumpActionQueues(ctx);
        bool discardExact; bool paid = PaidAndGone(ctx, ps, inst, code, card == null ? -99 : card.Cost, out discardExact);
        bool applied = card != null && paid && OnlyTrait(1) && AllObs(obs, r.TraitKey, "start") && ps.Warlord.Has("invulnerable");
        bool held = SurvivesUntilOwnerNextTurnStart(ctx, 0, () => AllObs(obs, r.TraitKey, "start"), () => CheckExpired(obs[0], r.TraitKey) && AllObs(new[] { obs[1], obs[2], obs[3] }, r.TraitKey, "perm"));
        Ok(applied && held, r.Id + ".tactic.realPlay.ta120.friendlyHeroOnly.invulnerable.untilCasterNextTurnStart.heldThroughEnemyTurn.exactRevert",
           "code=" + code + " energy=" + ps.Energy + "/" + (card == null ? -99 : 10 - card.Cost) + " discard=" + ps.Discard.Count + " " + Counters() + " || " + ObsDetail(obs, r.TraitKey, "start") + " held=" + held);
        Covered.Add(r.Id);
    }

    // SW52 Proper Hunt：ta120 己方督军 Blood Thirst(纯存在词→1层) untilEndOfTurn；随从/敌方不命中；P0 回合末即撤。
    static void PosTacticOwnHeroEnd(List<CardDef> pool, Mat r)
    {
        ResetCounters();
        var card = Get(pool, r.Id); var ctx = Ctx(pool, 1311); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var ally = PlaceReady(ctx, 0, 2, Body("B476_SW52_ALLY", 5, 5, 20));
        var foe = PlaceReady(ctx, 1, 2, Body("B476_SW52_FOE", 5, 5, 20));
        var obs = ObsN(r.TraitKey, r.Add, "ownWarlord(ta120)", ps.Warlord, true, "allyMinion", ally, false, "enemyMinion", foe, false, "enemyWarlord", os.Warlord, false);
        var inst = ctx.NewInstance(card); ps.Hand.Add(inst);
        int code = RuleCore.PlayCard(ctx, 0, 0, -1, null); RuleCore.PumpActionQueues(ctx);
        bool discardExact; bool paid = PaidAndGone(ctx, ps, inst, code, card == null ? -99 : card.Cost, out discardExact);
        bool applied = card != null && paid && OnlyTrait(1) && AllObs(obs, r.TraitKey, "end") && ps.Warlord.Has("bloodthirst");
        EndAndPump(ctx);
        bool expired = ctx.Active == 1 && CheckExpired(obs[0], r.TraitKey) && AllObs(new[] { obs[1], obs[2], obs[3] }, r.TraitKey, "perm");
        Ok(applied && expired, "SW52.ProperHunt.tactic.realPlay.ta120.friendlyHeroOnly.bloodthirst.untilEndOfTurn.expiresAtTurnEnd",
           "code=" + code + " energy=" + ps.Energy + "/" + (card == null ? -99 : 10 - card.Cost) + " discard=" + ps.Discard.Count + " " + Counters() + " || " + ObsDetail(obs, r.TraitKey, "end") + " afterEnd active=" + ctx.Active);
        Covered.Add(r.Id);
    }

    static bool FireKw(BattleContext ctx, UnitState carrier, string keyword, UnitState chosen)
    {
        return RuleCore.FireTriggerAtForTest(ctx, carrier, keyword, 0, 2, chosen);
    }

    // 兵种自加关键词 5 行：EC6 Blast1 永久 · SAU9 Stealth 永久 · GOF62 Stealth（卡面已印 Stealth：base+1 层）永久 · GOF81 Blast1 untilEnd · SOR33 Invulnerable untilStart。
    static void PosUnitSelfKeyword(List<CardDef> pool, Mat r)
    {
        ResetCounters();
        var card = Get(pool, r.Id); var ctx = Ctx(pool, 1320); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var carrier = PlaceReady(ctx, 0, 2, card);
        var ally = PlaceReady(ctx, 0, 3, Body("B476_" + r.Id + "_ALLY", 4, 4, 20));
        var foe = PlaceReady(ctx, 1, 2, Body("B476_" + r.Id + "_FOE", 5, 5, 20));
        if (carrier == null) { Ok(false, "positive." + r.Id + ".fixture", "carrier null"); return; }
        int baseRaw = RawOf(carrier, r.TraitKey);
        var obs = ObsN(r.TraitKey, r.Add, "carrier", carrier, true, "ally", ally, false, "foe", foe, false, "ownW", ps.Warlord, false, "foeW", os.Warlord, false);
        bool fired = FireKw(ctx, carrier, r.Keyword, null); RuleCore.PumpActionQueues(ctx);
        bool applied = card != null && r.Lane == "kw" && fired && OnlyTrait(1) && AllObs(obs, r.TraitKey, r.Expiry);
        bool done = applied;
        if (r.Expiry == "end")
        {
            EndAndPump(ctx);
            done = applied && ctx.Active == 1 && CheckExpired(obs[0], r.TraitKey) && AllObs(new[] { obs[1], obs[2], obs[3], obs[4] }, r.TraitKey, "perm");
        }
        else if (r.Expiry == "start")
        {
            done = applied && SurvivesUntilOwnerNextTurnStart(ctx, 0, () => AllObs(obs, r.TraitKey, "start"), () => CheckExpired(obs[0], r.TraitKey) && AllObs(new[] { obs[1], obs[2], obs[3], obs[4] }, r.TraitKey, "perm"));
        }
        Ok(done, r.Id + ".self." + r.Keyword + ".keywordDispatch.ca40.onlyCarrier." + r.TraitKey + "." + r.Expiry + ".exactDeltaFromPrintedBase" + baseRaw,
           "fired=" + fired + " " + Counters() + " || " + ObsDetail(obs, r.TraitKey, r.Expiry) + " active=" + ctx.Active + " printedBaseRaw=" + baseRaw);
        Covered.Add(r.Id);
    }

    // BL71 Havoc Champion：Strike 580 → ta10 敌方全部随从 Vulnerable 2 永久；敌方督军/己方/载体自己不动。
    static void PosUnitBl71(List<CardDef> pool, Mat r)
    {
        ResetCounters();
        var card = Get(pool, r.Id); var ctx = Ctx(pool, 1321); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var carrier = PlaceReady(ctx, 0, 2, card);
        var ally = PlaceReady(ctx, 0, 3, Body("B476_BL71_ALLY", 4, 4, 20));
        var ea = PlaceReady(ctx, 1, 2, Body("B476_BL71_ENEMY_A", 3, 3, 20));
        var eb = PlaceReady(ctx, 1, 3, Body("B476_BL71_ENEMY_B", 5, 5, 20));
        var obs = ObsN(r.TraitKey, r.Add, "carrier", carrier, false, "ally", ally, false, "enemyA", ea, true, "enemyB", eb, true, "ownW", ps.Warlord, false, "foeW(hero excluded)", os.Warlord, false);
        bool fired = FireKw(ctx, carrier, r.Keyword, null); RuleCore.PumpActionQueues(ctx);
        bool applied = card != null && fired && OnlyTrait(1) && AllObs(obs, r.TraitKey, r.Expiry) && ea.KwValue("vulnerable") == 2 && eb.KwValue("vulnerable") == 2;
        Ok(applied, "BL71.HavocChampion.strike580.keywordDispatch.ca30.ta10.allEnemyMinions.vulnerablePlus2.permanent.enemyWarlordExcluded",
           "fired=" + fired + " " + Counters() + " || " + ObsDetail(obs, r.TraitKey, r.Expiry));
        Covered.Add(r.Id);
    }

    // TL26 Maleceptor：Artifice 560 → ta10 己方无 Shield 者(hero+随从+self) 随机至多1 得 Shield。夹具给载体与己方督军先加 Shield(排除)，只留无盾队友 allyB 合格。
    static void PosUnitTl26(List<CardDef> pool, Mat r)
    {
        ResetCounters();
        var card = Get(pool, r.Id); var ctx = Ctx(pool, 1322); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var carrier = PlaceReady(ctx, 0, 2, card);
        var allyB = PlaceReady(ctx, 0, 3, Body("B476_TL26_UNSHIELDED_ALLY", 4, 4, 20));
        var foe = PlaceReady(ctx, 1, 2, Body("B476_TL26_FOE", 3, 3, 20));
        carrier.AddKeyword("shield", 1); ps.Warlord.AddKeyword("shield", 1);     // 夹具：带盾者被 excludeTrait=1 traitsFilter=80 排除
        var obs = ObsN(r.TraitKey, r.Add, "carrier(already shield,excluded)", carrier, false, "allyB(unshielded eligible)", allyB, true, "ownWarlord(already shield excluded)", ps.Warlord, false, "foe", foe, false, "foeW", os.Warlord, false);
        bool pre = RawOf(carrier, "shield") == 1 && RawOf(ps.Warlord, "shield") == 1 && RawOf(allyB, "shield") == 0;
        bool fired = FireKw(ctx, carrier, r.Keyword, null); RuleCore.PumpActionQueues(ctx);
        bool applied = card != null && pre && fired && OnlyTrait(1) && AllObs(obs, r.TraitKey, r.Expiry) && allyB.HasShield && allyB.KwValue("shield") == 1;
        Ok(applied, "TL26.Maleceptor.artifice560.ca30.ta10.randomFriendlyWithoutShield.maxTargets1.excludeTrait.shieldGoesToUnshieldedAlly",
           "fired=" + fired + " " + Counters() + " || " + ObsDetail(obs, r.TraitKey, r.Expiry));
        Covered.Add(r.Id);
    }

    // UM16 Sergeant Allectius：Codex 145 → ta10 敌方无 Blind 者(hero+随从) 随机至多1 得 Blind 永久。夹具 EA 合格；EB 与敌方督军已盲(排除)。
    static void PosUnitUm16(List<CardDef> pool, Mat r)
    {
        ResetCounters();
        var card = Get(pool, r.Id); var ctx = Ctx(pool, 1323); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var carrier = PlaceReady(ctx, 0, 2, card);
        var ally = PlaceReady(ctx, 0, 3, Body("B476_UM16_ALLY", 4, 4, 20));
        var ea = PlaceReady(ctx, 1, 2, Body("B476_UM16_ENEMY_ELIGIBLE", 2, 5, 20));   // 近战2 < 远程5 ⇒ 自动攻击型=远程(2)
        var eb = PlaceReady(ctx, 1, 3, Body("B476_UM16_ENEMY_ALREADY_BLIND", 5, 5, 20));
        int eaType0 = ea.CurrentAttackType;
        eb.AddKeyword("blind", 1); os.Warlord.AddKeyword("blind", 1);
        var obs = ObsN(r.TraitKey, r.Add, "carrier", carrier, false, "ally", ally, false, "enemyEligible", ea, true, "enemyAlreadyBlind(excluded)", eb, false, "ownW", ps.Warlord, false, "enemyWarlordAlreadyBlind(excluded)", os.Warlord, false);
        bool pre = RawOf(eb, "blind") == 1 && RawOf(os.Warlord, "blind") == 1 && RawOf(ea, "blind") == 0 && eaType0 != UnitState.AttackTypeMelee;
        bool fired = FireKw(ctx, carrier, r.Keyword, null); RuleCore.PumpActionQueues(ctx);
        bool blindSideEffect = ea.CurrentAttackType == UnitState.AttackTypeMelee && ea.RangedAttack == 0 && ea.Attack == 2;
        bool applied = card != null && pre && fired && OnlyTrait(1) && AllObs(obs, r.TraitKey, r.Expiry) && blindSideEffect;
        Ok(applied, "UM16.SergeantAllectius.codex145.ca30.ta10.randomEnemyWithoutBlind.maxTargets1.excludeTrait.blindMakesRangedEnemyMeleeAndZeroesRangeProjection",
           "fired=" + fired + " " + Counters() + " || " + ObsDetail(obs, r.TraitKey, r.Expiry) + " eaAtkType=" + eaType0 + "->" + ea.CurrentAttackType + " eaAtk/Rng=" + ea.Attack + "/" + ea.RangedAttack);
        Covered.Add(r.Id);
    }

    // SW29(Rally keyword) / SW6(Artifice keyword)：ta10 敌方随从随机至多1 得 Hunt Mark 1 永久。夹具只放一名敌方随从合格(敌方督军不在 includeMinions/hero)；确定性命中。
    static void PosUnitRandomOne(List<CardDef> pool, Mat r)
    {
        ResetCounters();
        var card = Get(pool, r.Id); var ctx = Ctx(pool, 1324); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var carrier = PlaceReady(ctx, 0, 2, card);
        var ally = PlaceReady(ctx, 0, 3, Body("B476_" + r.Id + "_ALLY", 4, 4, 20));
        var ea = PlaceReady(ctx, 1, 2, Body("B476_" + r.Id + "_ONLY_ENEMY_MINION", 3, 3, 20));
        if (carrier == null || ea == null) { Ok(false, "positive." + r.Id + ".fixture", "null unit"); return; }
        var obs = ObsN(r.TraitKey, r.Add, "carrier", carrier, false, "ally", ally, false, "onlyEnemyMinion", ea, true, "ownW", ps.Warlord, false, "foeW(hero excluded)", os.Warlord, false);
        bool fired = FireKw(ctx, carrier, r.Keyword, null); RuleCore.PumpActionQueues(ctx);
        bool applied = card != null && r.Lane == "kw" && fired && OnlyTrait(1) && AllObs(obs, r.TraitKey, r.Expiry) && ea.KwValue("huntmark") == 1;
        Ok(applied, r.Id + "." + r.Keyword + ".keywordDispatch.ca30.ta10.randomEnemyMinion.maxTargets1.huntMarkPlus1.permanent.singleEligibleHit",
           "fired=" + fired + " " + Counters() + " || " + ObsDetail(obs, r.TraitKey, r.Expiry));
        Covered.Add(r.Id);
    }

    // SW10 Grey Hunter：trigger195 ThisUnitSummoned（无关键词映射，唯一数值触发行）→ 敌方随从随机至多1 Hunt Mark1 永久。
    static void PosUnitSw10Numeric(List<CardDef> pool, Mat r)
    {
        ResetCounters();
        var card = Get(pool, r.Id); var ctx = Ctx(pool, 1325); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var carrier = PlaceReady(ctx, 0, 2, card);
        var ally = PlaceReady(ctx, 0, 3, Body("B476_SW10_ALLY", 4, 4, 20));
        var ea = PlaceReady(ctx, 1, 2, Body("B476_SW10_ONLY_ENEMY_MINION", 3, 3, 20));
        if (carrier == null || ea == null) { Ok(false, "positive.SW10.fixture", "null unit"); return; }
        var obs = ObsN(r.TraitKey, r.Add, "carrier", carrier, false, "ally", ally, false, "onlyEnemyMinion", ea, true, "ownW", ps.Warlord, false, "foeW(hero excluded)", os.Warlord, false);
        bool fired = RuleCore.FireTriggerByNumberForTest(ctx, carrier, 195, 0, 2, actingCard: carrier, targetCard: carrier); RuleCore.PumpActionQueues(ctx);
        bool applied = card != null && r.Lane == "num" && fired && OnlyTrait(1) && AllObs(obs, r.TraitKey, r.Expiry) && ea.KwValue("huntmark") == 1 && RawOf(carrier, "huntmark") == 0;
        Ok(applied, "SW10.GreyHunter.trigger195.ThisUnitSummoned.numericDispatch.ca30.ta10.randomEnemyMinion.huntMarkPlus1.permanent.singleEligibleHit",
           "fired=" + fired + " " + Counters() + " || " + ObsDetail(obs, r.TraitKey, r.Expiry));
        Covered.Add(r.Id);
    }

    // SW12 / TAU9 / TAU35 / TAU37：Rally(0) 关键词 → ca30 ta30 点定一名敌方 troop 得 Hunt Mark1 / Markerlight2 / Markerlight3 / Markerlight2 永久。
    static void PosUnitChosenEnemy(List<CardDef> pool, Mat r)
    {
        ResetCounters();
        var card = Get(pool, r.Id); var ctx = Ctx(pool, 1326); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var carrier = PlaceReady(ctx, 0, 2, card);
        var ally = PlaceReady(ctx, 0, 3, Body("B476_" + r.Id + "_ALLY", 4, 4, 20));
        var tgt = PlaceReady(ctx, 1, 2, Body("B476_" + r.Id + "_CHOSEN_ENEMY", 4, 4, 20));
        var eb = PlaceReady(ctx, 1, 3, Body("B476_" + r.Id + "_OTHER_ENEMY", 5, 5, 20));
        if (carrier == null || tgt == null) { Ok(false, "positive." + r.Id + ".fixture", "null unit"); return; }
        var obs = ObsN(r.TraitKey, r.Add, "chosenEnemy", tgt, true, "otherEnemy", eb, false, "ally", ally, false, "carrier(self not target)", carrier, false, "ownW", ps.Warlord, false, "foeW", os.Warlord, false);
        bool fired = FireKw(ctx, carrier, r.Keyword, tgt); RuleCore.PumpActionQueues(ctx);
        bool applied = card != null && r.Lane == "kw" && fired && OnlyTrait(1) && AllObs(obs, r.TraitKey, r.Expiry) && tgt.KwValue(r.TraitKey) == r.Add;
        Ok(applied, r.Id + "." + r.Name.Replace(" ", "") + "." + r.Keyword + ".keywordDispatch.ca30.ta30.chosenEnemy." + r.TraitKey + "Plus" + r.Add + ".permanent.onlyChosen",
           "fired=" + fired + " " + Counters() + " || " + ObsDetail(obs, r.TraitKey, r.Expiry));
        Covered.Add(r.Id);
    }

    // ASH16 Nuadhu 'Fireheart'：Strike 580 → ta100 adjacentToSelfIfMeetsCriteria：与载体相邻的己方随从(不含督军/自己/远端/另一侧/敌方) Invulnerable untilEndOfTurn。
    static void PosUnitAsh16Adjacent(List<CardDef> pool, Mat r)
    {
        ResetCounters();
        var card = Get(pool, r.Id); var ctx = Ctx(pool, 1327); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var carrier = PlaceReady(ctx, 0, 2, card);                         // 左排 index1（slot2）
        var innerAdj = PlaceReady(ctx, 0, 3, Body("B476_ASH16_INNER_ADJACENT", 4, 4, 20));   // 左排 index0 贴督军，紧邻载体
        var outerAdj = PlaceReady(ctx, 0, 1, Body("B476_ASH16_OUTER_ADJACENT", 4, 4, 20));   // 左排 index2，紧邻载体
        var far = PlaceReady(ctx, 0, 0, Body("B476_ASH16_FAR_NONADJACENT", 4, 4, 20));        // 左排 index3，隔一格
        var rightSide = PlaceReady(ctx, 0, 5, Body("B476_ASH16_OTHER_WING_NONADJACENT", 4, 4, 20)); // 右排 index0，另一翼
        var foe = PlaceReady(ctx, 1, 2, Body("B476_ASH16_ENEMY", 4, 4, 20));
        if (carrier == null || innerAdj == null || outerAdj == null || far == null || rightSide == null || foe == null) { Ok(false, "positive.ASH16.fixture", "PlaceReady null"); return; }
        var obs = ObsN(r.TraitKey, r.Add, "carrier(self not adjacent)", carrier, false, "adjacentInner", innerAdj, true, "adjacentOuter", outerAdj, true, "farSameWing(not adjacent)", far, false, "otherWing(not adjacent)", rightSide, false, "enemy", foe, false, "ownWarlord(hero/self excluded)", ps.Warlord, false, "foeWarlord", os.Warlord, false);
        bool fired = FireKw(ctx, carrier, r.Keyword, null); RuleCore.PumpActionQueues(ctx);
        bool applied = card != null && fired && OnlyTrait(1) && AllObs(obs, r.TraitKey, "end") && innerAdj.Has("invulnerable") && outerAdj.Has("invulnerable") && !far.Has("invulnerable") && !rightSide.Has("invulnerable") && !carrier.Has("invulnerable") && !ps.Warlord.Has("invulnerable");
        EndAndPump(ctx);
        bool expired = ctx.Active == 1 && CheckExpired(obs[1], r.TraitKey) && CheckExpired(obs[2], r.TraitKey) && AllObs(new[] { obs[0], obs[3], obs[4], obs[5], obs[6], obs[7] }, r.TraitKey, "perm");
        Ok(applied && expired, "ASH16.NuadhuFireheart.strike580.keywordDispatch.ca30.ta100.adjacentFriendlyMinionsOnly.invulnerable.untilEndOfTurn.expiresAtTurnEnd",
           "fired=" + fired + " " + Counters() + " || " + ObsDetail(obs, r.TraitKey, "end") + " afterEnd active=" + ctx.Active);
        Covered.Add(r.Id);
    }

    // BL66 Ghallaron's Disciple：Backlash/ThisUnitDeath 80 → ca30 ta10 敌方 hero+随从 Vulnerable 1 untilEndOfTurn；己方/敌方督军之外逐格核对；回合末到期。
    static void PosUnitBl66Enemies(List<CardDef> pool, Mat r)
    {
        ResetCounters();
        var card = Get(pool, r.Id); var ctx = Ctx(pool, 1328); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var carrier = PlaceReady(ctx, 0, 2, card);
        var ally = PlaceReady(ctx, 0, 3, Body("B476_BL66_ALLY", 4, 4, 20));
        var ea = PlaceReady(ctx, 1, 2, Body("B476_BL66_ENEMY_A", 3, 3, 20));
        var eb = PlaceReady(ctx, 1, 3, Body("B476_BL66_ENEMY_B", 5, 5, 20));
        var obs = ObsN(r.TraitKey, r.Add, "enemyA", ea, true, "enemyB", eb, true, "enemyWarlord(included hero)", os.Warlord, true, "carrier", carrier, false, "ally", ally, false, "ownWarlord", ps.Warlord, false);
        bool fired = FireKw(ctx, carrier, r.Keyword, null); RuleCore.PumpActionQueues(ctx);
        bool applied = card != null && r.Keyword == "backlash" && fired && OnlyTrait(1) && AllObs(obs, r.TraitKey, "end");
        EndAndPump(ctx);
        bool expired = ctx.Active == 1 && CheckExpired(obs[0], r.TraitKey) && CheckExpired(obs[1], r.TraitKey) && CheckExpired(obs[2], r.TraitKey) && AllObs(new[] { obs[3], obs[4], obs[5] }, r.TraitKey, "perm");
        Ok(applied && expired, "BL66.GhallaronsDisciple.backlash80.keywordDispatch.ca30.ta10.allEnemiesInclEnemyWarlord.vulnerablePlus1.untilEndOfTurn.expiresAtTurnEnd",
           "fired=" + fired + " " + Counters() + " || " + ObsDetail(obs, r.TraitKey, "end") + " afterEnd active=" + ctx.Active);
        Covered.Add(r.Id);
    }

    // UM2 Octavio Infiltrator：Rally 0 → ca30 ta30 点定一名敌方 troop Blind untilPlayerTurnStart（施放者 P0 下个回合开始撤，不随敌方 P1 回合开始撤）。
    static void PosUnitUm2(List<CardDef> pool, Mat r)
    {
        ResetCounters();
        var card = Get(pool, r.Id); var ctx = Ctx(pool, 1329); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var carrier = PlaceReady(ctx, 0, 2, card);
        var ally = PlaceReady(ctx, 0, 3, Body("B476_UM2_ALLY", 4, 4, 20));
        var tgt = PlaceReady(ctx, 1, 2, Body("B476_UM2_CHOSEN_ENEMY", 2, 5, 20));   // 近战2 < 远程5 ⇒ 自动攻击型=远程(2)，被 Blind 后应改近战(1) 且 IsBlind⇒远程投影0
        var eb = PlaceReady(ctx, 1, 3, Body("B476_UM2_OTHER_ENEMY", 5, 5, 20));
        if (carrier == null || tgt == null) { Ok(false, "positive.UM2.fixture", "null unit"); return; }
        int tgtType0 = tgt.CurrentAttackType;
        var obs = ObsN(r.TraitKey, r.Add, "chosenEnemy", tgt, true, "otherEnemy", eb, false, "carrier", carrier, false, "ally", ally, false, "ownW", ps.Warlord, false, "foeW", os.Warlord, false);
        bool fired = FireKw(ctx, carrier, r.Keyword, tgt); RuleCore.PumpActionQueues(ctx);
        bool applied = card != null && fired && OnlyTrait(1) && tgtType0 != UnitState.AttackTypeMelee && AllObs(obs, r.TraitKey, "start") && tgt.CurrentAttackType == UnitState.AttackTypeMelee && tgt.Has("blind") && tgt.RangedAttack == 0 && tgt.Attack == 2;
        string afterApply = ObsDetail(obs, r.TraitKey, "start") + " targetAtkType=" + tgtType0 + "->" + tgt.CurrentAttackType;
        // 原版 blind 的强制清除（G CardScript__OnTurnEnd.c:130-134）：+0x56 在目标自己的 OnTurnStart 置位，那个回合末 RemoveActiveEffect(blind)+RemoveTrait(blind)，
        // 早于 truth 的 untilPlayerTurnStart（施放者下个回合开始）；被盲的是 P1 单位 ⇒ 在 P1 回合末即到期，且引擎 RuleCore.EndTurn 既有 blind 清理已照做关键词摘除。
        EndAndPump(ctx);       // P0 回合末：目标 P1 尚未轮到自己 ⇒ 仍失明
        bool survivesCasterEnd = ctx.Active == 1 && tgt.IsBlind && RawOf(tgt, "blind") == 1 && AllObs(obs, r.TraitKey, "start");
        BeginAndPump(ctx);     // P1 回合开始：OnTurnStart 对己方盲者置 BlindedAtStartOfTurn
        bool survivesOwnTurnStart = ctx.Active == 1 && tgt.IsBlind && tgt.BlindedAtStartOfTurn && AllObs(obs, r.TraitKey, "start");
        string atEnemyStart = "active=" + ctx.Active + " blind=" + tgt.IsBlind + " flagged=" + tgt.BlindedAtStartOfTurn + " raw=" + RawOf(tgt, "blind") + " rec=" + RecCount(tgt, "blind") + " recVal=" + tgt.TraitEffectValue("blind") + " buffs=" + OwnedTraitBuffs(tgt) + " atkType=" + tgt.CurrentAttackType + " stats=" + tgt.Attack + "/" + tgt.RangedAttack;
        EndAndPump(ctx);       // P1 回合末：原版 OnTurnEnd 强制摘 blind；W2 StructuredW2 记录与 TempBuff 随 RemoveAll 一并收账
        bool autoCleared = ctx.Active == 0 && !tgt.IsBlind && !tgt.Has("blind") && !tgt.BlindedAtStartOfTurn && CheckExpired(obs[0], r.TraitKey)
                           && RecCount(tgt, "blind") == 0 && tgt.TraitEffectValue("blind") == 0 && OwnedTraitBuffs(tgt) == 0
                           && AllObs(new[] { obs[1], obs[2], obs[3], obs[4], obs[5] }, r.TraitKey, "perm");
        Ok(applied && survivesCasterEnd && survivesOwnTurnStart && autoCleared, "UM2.OctavioInfiltrator.rally0.keywordDispatch.ca30.ta30.chosenEnemy.blindMakesRangedEnemyMeleeAndZeroesRangeProjection.survivesCasterEndAndEnemyTurnStart.autoClearedAtAfflictedUnitOwnTurnEnd(Marker/record/tempbuffPurged).exactRevert",
           "fired=" + fired + " " + Counters() + " || afterApply: " + afterApply + " || casterEndSurvive=" + survivesCasterEnd + " ownStartSurvive=" + survivesOwnTurnStart + " atEnemyStart{" + atEnemyStart + "} || afterEnemyEnd active=" + ctx.Active + " blind=" + tgt.IsBlind + " raw=" + RawOf(tgt, "blind") + " rec=" + RecCount(tgt, "blind") + " recVal=" + tgt.TraitEffectValue("blind") + " buffs=" + OwnedTraitBuffs(tgt) + " atkType=" + tgt.CurrentAttackType + " stats=" + tgt.Attack + "/" + tgt.RangedAttack + " autoCleared=" + autoCleared);
        Covered.Add(r.Id);
    }

    // ==================================================================
    //  边界
    // ==================================================================
    static int RecValueAtTiming(UnitState u, string kw, int timingBits)
    {
        if (u == null) return -999;
        for (int i = 0; i < u.TraitEffects.Count; i++) { var r = u.TraitEffects[i]; if (r != null && r.Trait == kw && r.TimingBits == timingBits) return r.TraitValue; }
        return -999;
    }

    // 同源同刻重复（永久数值词）：TAU35 Longstrike 的 Rally 对同一敌方目标连续触发两次 ⇒ 原版 case3 合并进同一 TraitEffectRecord，traitValue 3→6；关键词读数 3→6；只有一条记录。
    static void BoundarySameSourceRepeat(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "TAU35"); var ctx = Ctx(pool, 1401); var ps = ctx.Players[0];
        var carrier = PlaceReady(ctx, 0, 2, card);
        var tgt = PlaceReady(ctx, 1, 2, Body("B476_TAU35_REPEAT_TARGET", 4, 4, 20));
        var c0 = ObserveN("carrier", carrier, false, 0, "markerlight"); var t0 = ObsN("target", 3, "markerlight", tgt, true)[0];   // 基线先拍：Hit=true，期望首拍 raw0+3 / rec0+3
        bool f1 = FireKw(ctx, carrier, "rally", tgt); RuleCore.PumpActionQueues(ctx);
        bool after1 = f1 && OnlyTrait(1) && CheckObs(t0, "markerlight", "perm") && RawOf(tgt, "markerlight") == 3 && RecCount(tgt, "markerlight") == 1 && RecValueAtTiming(tgt, "markerlight", 0) == 3 && StatsSame(t0);
        bool f2 = FireKw(ctx, carrier, "rally", tgt); RuleCore.PumpActionQueues(ctx);
        bool after2 = f2 && OnlyTrait(2) && RawOf(tgt, "markerlight") == 6 && tgt.KwValue("markerlight") == 6 && RecCount(tgt, "markerlight") == 1 && RecValueAtTiming(tgt, "markerlight", 0) == 6 && tgt.TraitEffectValue("markerlight") == 6
                      && StatsSame(t0) && KwMap(t0.U) != null && StatsSame(c0) && KwEq(c0.Kw, KwMap(carrier)) && OwnedTraitBuffs(tgt) == 0 && OwnedTraitBuffs(carrier) == 0;
        Ok(after1 && after2, "EDGE.repeatSameSource.TAU35.rallyTwiceOnSameTarget.markerlight3then6.singleMergedRecordTraitValue6.keyword6",
           "fired=" + f1 + "/" + f2 + " " + Counters() + " raw=" + RawOf(tgt, "markerlight") + " recCount=" + RecCount(tgt, "markerlight") + " recValue=" + RecValueAtTiming(tgt, "markerlight", 0) + " TraitEffectValue=" + tgt.TraitEffectValue("markerlight"));
    }

    // 异源同刻叠加（永久数值词）：TAU9 Pathfinder(Markerlight 2) + TAU35 Longstrike(Markerlight 3) 两个不同施放者打同一敌方目标 ⇒ 同一记录 add 累加 5；关键词 5。
    static void BoundaryDifferentSourcesStack(List<CardDef> pool)
    {
        ResetCounters();
        var ctx = Ctx(pool, 1402); var ps = ctx.Players[0];
        var c9 = PlaceReady(ctx, 0, 2, Get(pool, "TAU9"));
        var c35 = PlaceReady(ctx, 0, 3, Get(pool, "TAU35"));
        var tgt = PlaceReady(ctx, 1, 2, Body("B476_TWO_SOURCE_TARGET", 4, 4, 20));
        var o9 = ObserveN("TAU9", c9, false, 0, "markerlight"); var o35 = ObserveN("TAU35", c35, false, 0, "markerlight"); var ot = ObsN("target", 5, "markerlight", tgt, true) [0];
        bool f1 = FireKw(ctx, c9, "rally", tgt); RuleCore.PumpActionQueues(ctx);
        bool mid = f1 && OnlyTrait(1) && RawOf(tgt, "markerlight") == 2 && RecValueAtTiming(tgt, "markerlight", 0) == 2;
        bool f2 = FireKw(ctx, c35, "rally", tgt); RuleCore.PumpActionQueues(ctx);
        bool after = f2 && OnlyTrait(2) && CheckObs(ot, "markerlight", "perm") && CheckObs(o9, "markerlight", "perm") && CheckObs(o35, "markerlight", "perm")
                     && RawOf(tgt, "markerlight") == 5 && tgt.KwValue("markerlight") == 5 && RecCount(tgt, "markerlight") == 1 && RecValueAtTiming(tgt, "markerlight", 0) == 5 && tgt.TraitEffectValue("markerlight") == 5;
        Ok(mid && after, "EDGE.differentSourcesStack.TAU9.markerlight2.plus.TAU35.markerlight3.sameTarget.sameTiming.mergeToOneRecordValue5.keyword5",
           "fired=" + f1 + "/" + f2 + " " + Counters() + " raw=" + RawOf(tgt, "markerlight") + " recCount=" + RecCount(tgt, "markerlight") + " recValue=" + RecValueAtTiming(tgt, "markerlight", 0));
    }

    // 永久 + 限时 同词并存（数值词 Shuriken 2）：先 ASH42(永久 timingBits0) 再 ASH47(untilEndOfTurn timingBits1) 同一友方目标。
    // 激活时关键词 2+2=4、TraitEffects 两条独立记录各 2；P0 回合末只撤限时那条 ⇒ 关键词回 2、永久记录与卡面读数保留。
    static void BoundaryPermanentPlusTimed(List<CardDef> pool)
    {
        ResetCounters();
        var cPerm = Get(pool, "ASH42"); var cTmp = Get(pool, "ASH47"); var ctx = Ctx(pool, 1403); var ps = ctx.Players[0];
        var a = PlaceReady(ctx, 0, 2, Body("B476_PERM_PLUS_TIMED_A", 4, 4, 20));
        var baseA = ObserveN("A", a, false, 0, "shuriken");
        var i1 = ctx.NewInstance(cPerm); var i2 = ctx.NewInstance(cTmp); ps.Hand.Add(i1); ps.Hand.Add(i2);
        int code1 = RuleCore.PlayCard(ctx, 0, 0, -1, a); RuleCore.PumpActionQueues(ctx);
        bool after1 = code1 == RuleCodes.OK && OnlyTrait(1) && RawOf(a, "shuriken") == 2 && a.KwValue("shuriken") == 2 && RecCount(a, "shuriken") == 1 && RecValueAtTiming(a, "shuriken", 0) == 2 && HasRecTiming(a, "shuriken", 0) && OwnedTraitBuffs(a) == 0 && StatsSame(baseA);
        int code2 = RuleCore.PlayCard(ctx, 0, 0, -1, a); RuleCore.PumpActionQueues(ctx);
        bool both = code2 == RuleCodes.OK && OnlyTrait(2) && ps.Energy == 2 && ps.Discard.Count == 2 && RawOf(a, "shuriken") == 4 && a.KwValue("shuriken") == 4
                    && RecCount(a, "shuriken") == 2 && a.TraitEffectValue("shuriken") == 4 && RecValueAtTiming(a, "shuriken", 0) == 2 && RecValueAtTiming(a, "shuriken", 1) == 2
                    && OwnedTraitBuffs(a) == 1 && StatsSame(baseA);
        EndAndPump(ctx);
        bool timedGonePermStays = ctx.Active == 1 && RawOf(a, "shuriken") == 2 && a.KwValue("shuriken") == 2 && RecCount(a, "shuriken") == 1 && HasRecTiming(a, "shuriken", 0) && !HasRecTiming(a, "shuriken", 1)
                                 && RecValueAtTiming(a, "shuriken", 0) == 2 && a.TraitEffectValue("shuriken") == 2 && OwnedTraitBuffs(a) == 0 && StatsSame(baseA);
        Ok(after1 && both && timedGonePermStays, "EDGE.permanentPlusTimed.ASH42.shuriken2.permanent.plus.ASH47.shuriken2.untilEnd.sameTarget.separateTimingRecords.expiryLeavesPermanent2",
           "codes=" + code1 + "/" + code2 + " energy=" + ps.Energy + " discard=" + ps.Discard.Count + " " + Counters() + " afterBoth raw=" + RawOf(a, "shuriken") + " recs=" + RecCount(a, "shuriken") + " afterEnd raw=" + RawOf(a, "shuriken") + " recs=" + RecCount(a, "shuriken") + " timing0=" + RecValueAtTiming(a, "shuriken", 0) + " timing1=" + RecValueAtTiming(a, "shuriken", 1) + " buffs=" + OwnedTraitBuffs(a) + " active=" + ctx.Active);
    }

    // 布尔词（原版 traitValue==0）限时同刻重复：GSC57 Perfect Ambush 两张不同实体副本都给同一友方 Invulnerable untilPlayerTurnStart。
    // 本引擎存在性用正向层数：raw 1→2、合并成一条 TraitEffectRecord（TraitValue 1→2 规范层数）、两个 TempBuff；跨敌回合保留，P0 下个回合开始两段都到期清空回基准。
    static void BoundaryBooleanTimedRepeat(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "GSC57"); var ctx = Ctx(pool, 1404); var ps = ctx.Players[0];
        var a = PlaceReady(ctx, 0, 2, Body("B476_GSC57_TWICE_TARGET", 4, 4, 20));
        var baseA = ObserveN("A", a, false, 0, "invulnerable");
        var i1 = ctx.NewInstance(card); var i2 = ctx.NewInstance(card); ps.Hand.Add(i1); ps.Hand.Add(i2);
        int code1 = RuleCore.PlayCard(ctx, 0, 0, -1, a); RuleCore.PumpActionQueues(ctx);
        bool after1 = code1 == RuleCodes.OK && OnlyTrait(1) && a.Has("invulnerable") && RawOf(a, "invulnerable") == 1 && RecCount(a, "invulnerable") == 1 && RecValueAtTiming(a, "invulnerable", 2) == 1 && OwnedTraitBuffs(a) == 1 && StatsSame(baseA);
        int code2 = RuleCore.PlayCard(ctx, 0, 0, -1, a); RuleCore.PumpActionQueues(ctx);
        bool both = code2 == RuleCodes.OK && OnlyTrait(2) && ps.Energy == 8 && ps.Discard.Count == 2 && a.Has("invulnerable") && RawOf(a, "invulnerable") == 2 && a.KwValue("invulnerable") == 2
                    && RecCount(a, "invulnerable") == 1 && RecValueAtTiming(a, "invulnerable", 2) == 2 && a.TraitEffectValue("invulnerable") == 2 && OwnedTraitBuffs(a) == 2 && StatsSame(baseA);
        bool held = SurvivesUntilOwnerNextTurnStart(ctx, 0,
            () => a.Has("invulnerable") && RawOf(a, "invulnerable") == 2 && RecCount(a, "invulnerable") == 1 && RecValueAtTiming(a, "invulnerable", 2) == 2 && OwnedTraitBuffs(a) == 2 && StatsSame(baseA),
            () => !a.Has("invulnerable") && KwEq(baseA.Kw, KwMap(a)) && RecCount(a, "invulnerable") == 0 && a.TraitEffectValue("invulnerable") == 0 && OwnedTraitBuffs(a) == 0 && StatsSame(baseA));
        Ok(after1 && both && held, "EDGE.booleanTimedRepeat.GSC57.twoCopies.sameTiming.invulnerable.normalizedPresenceLayers1then2.oneMergedRecord.twoTempBuffs.expireBothBackToAbsent",
           "codes=" + code1 + "/" + code2 + " energy=" + ps.Energy + " discard=" + ps.Discard.Count + " " + Counters() + " afterBoth raw=" + RawOf(a, "invulnerable") + " recs=" + RecCount(a, "invulnerable") + " recVal=" + RecValueAtTiming(a, "invulnerable", 2) + " buffs=" + OwnedTraitBuffs(a) + " heldThroughEnemyTurn=" + held + " finalRaw=" + RawOf(a, "invulnerable") + " finalBuffs=" + OwnedTraitBuffs(a));
    }

    // maxTargets 随机裁剪真路径：TL51 Toxic Miasma ta10 敌方 hero+随从、无 Blind 资格；敌方督军 + 3 随从共 4 名合格，maxTargets=2 ⇒ 恰随机 2 名得 Blind（各 +1），其余合格者仍 0；己方不动。
    static void BoundaryRandomMaxTargetsTruncates(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "TL51"); var ctx = Ctx(pool, 1405); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var ally = PlaceReady(ctx, 0, 2, Body("B476_TL51_RAND_ALLY", 4, 4, 20));
        var ea = PlaceReady(ctx, 1, 2, Body("B476_TL51_RAND_A", 3, 3, 20));
        var eb = PlaceReady(ctx, 1, 3, Body("B476_TL51_RAND_B", 4, 4, 20));
        var ec = PlaceReady(ctx, 1, 1, Body("B476_TL51_RAND_C", 5, 5, 20));
        var w1 = os.Warlord;
        bool preNone = RawOf(ea, "blind") == 0 && RawOf(eb, "blind") == 0 && RawOf(ec, "blind") == 0 && RawOf(w1, "blind") == 0 && RawOf(ally, "blind") == 0;
        var inst = ctx.NewInstance(card); ps.Hand.Add(inst);
        int code = RuleCore.PlayCard(ctx, 0, 0, -1, null); RuleCore.PumpActionQueues(ctx);
        int hits = (RawOf(ea, "blind") == 1 ? 1 : 0) + (RawOf(eb, "blind") == 1 ? 1 : 0) + (RawOf(ec, "blind") == 1 ? 1 : 0) + (RawOf(w1, "blind") == 1 ? 1 : 0);
        bool eachBinary = RawOf(ea, "blind") <= 1 && RawOf(eb, "blind") <= 1 && RawOf(ec, "blind") <= 1 && RawOf(w1, "blind") <= 1;
        bool ok = card != null && preNone && code == RuleCodes.OK && OnlyTrait(1) && hits == 2 && eachBinary && RawOf(ally, "blind") == 0 && OwnedTraitBuffs(ally) == 0 && OwnedTraitBuffs(ps.Warlord) == 0;
        Ok(ok, "EDGE.randomMaxTargets.TL51.ta10.fourEligibleEnemies.maxTargets2.randomSelect.trimsToExactlyTwo.blindPlus1Each",
           "code=" + code + " " + Counters() + " hits=" + hits + "/2 raw ea/eb/ec/w1=" + RawOf(ea, "blind") + "/" + RawOf(eb, "blind") + "/" + RawOf(ec, "blind") + "/" + RawOf(w1, "blind") + " ally=" + RawOf(ally, "blind"));
    }

    // 载体离场（intrinsic 限时）：BL66 触发后把载体移出棋盘置血0；已挂在敌方三目标上的 Vulnerable 1 untilEndOfTurn 仍在（extrinsic=0 ⇒ 来源离场不撤），到 P0 回合末由双方棋盘 TempBuff 扫描撤干净。
    static void BoundaryCarrierLeavesBL66(List<CardDef> pool)
    {
        ResetCounters();
        var ctx = Ctx(pool, 1406); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var carrier = PlaceReady(ctx, 0, 2, Get(pool, "BL66"));
        var ally = PlaceReady(ctx, 0, 3, Body("B476_BL66_LEAVES_ALLY", 4, 4, 20));
        var ea = PlaceReady(ctx, 1, 2, Body("B476_BL66_LEAVES_EA", 3, 3, 20));
        var eb = PlaceReady(ctx, 1, 3, Body("B476_BL66_LEAVES_EB", 5, 5, 20));
        var obs = ObsN("vulnerable", 1, "enemyA", ea, true, "enemyB", eb, true, "enemyWarlord", os.Warlord, true, "ally", ally, false, "ownWarlord", ps.Warlord, false);
        bool fired = FireKw(ctx, carrier, "backlash", null); RuleCore.PumpActionQueues(ctx);
        bool applied = fired && OnlyTrait(1) && AllObs(obs, "vulnerable", "end");
        ps.Board[2] = null; carrier.Health = 0; RuleCore.PumpActionQueues(ctx);     // 夹具模拟来源离场（同 B475 GSC24 边界）
        bool sourceGoneBuffStays = ps.Board[2] == null && AllObs(obs, "vulnerable", "end") && OwnedTraitBuffs(carrier) == 0;
        EndAndPump(ctx);
        bool expired = ctx.Active == 1 && CheckExpired(obs[0], "vulnerable") && CheckExpired(obs[1], "vulnerable") && CheckExpired(obs[2], "vulnerable") && AllObs(new[] { obs[3], obs[4] }, "vulnerable", "perm");
        Ok(applied && sourceGoneBuffStays && expired, "EDGE.carrierLeaves.BL66.intrinsicTimedVulnerableOnEnemiesSurvivesSourceRemoval.expiresAtTurnEnd",
           "fired=" + fired + " " + Counters() + " sourceRemoved=" + (ps.Board[2] == null) + " || " + ObsDetail(obs, "vulnerable", "end") + " active=" + ctx.Active);
    }

    // helper 探针（同一 TbApplyTrait，不是卡行入口、不计 TraitExec）：P0 的卡在 P1 回合里获得 Blast 1 untilEndOfTurn ⇒ 仍在 P1 这个回合末撤（untilEndOfTurn 不看施放者/归属）。
    static void ProbeUntilEndObtainedInEnemyTurn(List<CardDef> pool)
    {
        ResetCounters();
        var ctx = Ctx(pool, 1420);
        var t = PlaceReady(ctx, 0, 2, Body("B476_PROBE_TAINT_TARGET", 3, 3, 10));
        var baseT = ObserveN("target", t, false, 0, "blast");
        EndAndPump(ctx);              // P0 回合结束（此时尚无 buff）
        BeginAndPump(ctx);            // P1 回合开始
        bool p1 = ctx.Active == 1 && CheckObs(baseT, "blast", "perm");
        var active = ObsN("target", 1, "blast", t, true)[0];     // 必须在施加前拍基线（Hit=true：raw0+1 / rec0+1）
        bool accepted = RuleCore.StructuredTraitBuffApplyProbeForTest(ctx, t, 350, 1, 1, 0, "blastDuringEnemyTurn");
        int duringRaw = RawOf(t, "blast"), duringRec = RecCount(t, "blast"), duringBuffs = OwnedTraitBuffs(t), duringRecVal = RecValueAtTiming(t, "blast", 1);
        bool during = accepted && ctx.Active == 1 && OnlyTrait(0) && CheckObs(active, "blast", "end") && t.KwValue("blast") == 1 && duringRec == 1 && duringRecVal == 1;
        EndAndPump(ctx);              // P1（敌方）回合末：双方场上 untilEndOfTurn 全撤
        bool expired = ctx.Active == 0 && CheckExpired(baseT, "blast") && OnlyTrait(0);
        Ok(p1 && during && expired, "PROBE.untilEndOfTurn.obtainedDuringEnemyTurn.expiresAtThatEnemyTurnEnd.notCasterOwned",
           "p1=" + p1 + " accepted=" + accepted + " during=" + during + " duringRaw=" + duringRaw + " duringRec=" + duringRec + " duringRecVal=" + duringRecVal + " duringBuffs=" + duringBuffs + " afterEnemyTurnEnd active=" + ctx.Active + " raw=" + RawOf(t, "blast") + " recCount=" + RecCount(t, "blast") + " buffs=" + OwnedTraitBuffs(t) + " " + Counters());
    }

    // helper 探针：残骸只放行 buffType90 addTraitRemnant / 带生命增减的 addStats；addTrait(3) 对残骸整条拒收、零写账。
    static void ProbeRemnantReject(List<CardDef> pool)
    {
        ResetCounters();
        var ctx = Ctx(pool, 1421);
        var t = PlaceReady(ctx, 0, 2, Body("B476_PROBE_REMNANT", 3, 3, 10));
        t.IsRemnant = true;
        var baseT = ObserveN("remnant", t, false, 0, "blast");
        bool accepted = RuleCore.StructuredTraitBuffApplyProbeForTest(ctx, t, 350, 1, 1, 0, "blastOnRemnant");
        bool rejected = !accepted && OnlyTrait(0) && StatsSame(baseT) && KwEq(baseT.Kw, KwMap(t)) && t.TraitEffectValue("blast") == 0 && RecCount(t, "blast") == 0 && OwnedTraitBuffs(t) == 0;
        Ok(rejected, "PROBE.remnant.addTrait3.rejectedWholeRow.noKeyword.noRecord.noTempBuff",
           "accepted=" + accepted + " remnant=" + t.IsRemnant + " rawBlast=" + RawOf(t, "blast") + " recCount=" + RecCount(t, "blast") + " buffs=" + OwnedTraitBuffs(t) + " " + Counters());
    }

    // ==================================================================
    //  负例：同形未取 3 行 / 光环 / 夹数值 / 自定义文本 / 其它 buffType 不被本波认领
    // ==================================================================
    static void SectionNegatives(List<CardDef> pool)
    {
        string[][] excluded =
        {
            new[] { "SAU67", "同形永久但 trigger240 WhileInPlayVariable（相邻友方 Regeneration 2）——既有 while-in-play 层驱动，本波三层入口接不到，整行留旧路" },
            new[] { "UM107", "同形永久但 trigger240 WhileInPlayVariable（其他友军 Sentry 2）——同上留旧路" },
            new[] { "UM93", "同形永久但 trigger20 WhileInPlay（友方部队 OathInAllTurns）——既有 Aura 誓约授予层驱动，本波留旧路" },
            new[] { "BL18", "同形但 extrinsic=1 while-in-play 光环 Vulnerable1" }, new[] { "DA27", "extrinsicVariable=1 光环 Flank" },
            new[] { "SW25", "extrinsicVariable=1 + doNotStack=1 光环 Pack" }, new[] { "UM106", "extrinsicVariable=1 光环 OathTripleActivation" },
            new[] { "GOF38", "Proper Killy：夹 meleeAttackChange=2 + untilEndOfTurn，非纯 addTrait" },
            new[] { "SW36", "Bjorn the Fell-Handed：buff 带自定义 effectText=EffectFellhanded（且 trigger20 WhileInPlay）" },
            new[] { "0740581c2c0523745a42dbec1b2ef82a", "Might of Heroes：夹 healthChange=2 + healthValueOptions=90 + randomValueChange=5 动态值" },
            new[] { "AM51", "buffType12 附魔族另案" }, new[] { "GOF71", "buffType12 + untilEndOfTurn 另案" },
        };
        bool all = true; string bad = "";
        foreach (var e in excluded)
        {
            var c = Get(pool, e[0]);
            bool owned = W2OwnsAny(c);
            if (c == null || owned) { all = false; bad += " " + e[0] + "(present=" + (c != null) + ",owned=" + owned + ")"; }
        }
        Ok(all, "negative.gate.rejects.excludedNeighbours." + excluded.Length, "rejectedAll=" + all + bad);
        var bl54 = Get(pool, "BL54");
        Ok(bl54 != null && !RuleCore.StructuredTraitBuffOwnsTacticForTest(bl54) && RuleCore.StructuredStatCostBuffOwnsTacticForTest(bl54), "negative.adjacentTactics.notStolen.BL54");
        Ok(OnlyTrait(0), "negative.ownershipQueries.didNotExecute", Counters());
    }

    // 旧主真实入口回归：本波插在最外层 owner 查询/包装不得截断既有波次。
    static void RegressionEarlierOwners(List<CardDef> pool)
    {
        ResetCounters();
        var bl54 = Get(pool, "BL54");
        var ctx = Ctx(pool, 1501); var ps = ctx.Players[0];
        var tgt = PlaceReady(ctx, 0, 2, Body("B476_REG_BL54_TGT", 3, 3, 20));
        ps.Hand.Add(ctx.NewInstance(bl54));
        int code = RuleCore.PlayCard(ctx, 0, 0, -1, tgt); RuleCore.PumpActionQueues(ctx);
        Ok(bl54 != null && code == RuleCodes.OK && OnlyOld("scb", 1) && tgt.Attack == 7 && OwnedTraitBuffs(tgt) == 0,
           "REG.tacticWrapper.fallsThroughW2ToB03W1.BL54.realPlay.scbW1Once.traitZero", "code=" + code + " " + Counters() + " tgtAtk=" + tgt.Attack);

        ResetCounters();
        var tau71 = Get(pool, "TAU71");
        var ctx2 = Ctx(pool, 1502);
        var carrier2 = PlaceReady(ctx2, 0, 2, tau71);
        int tauAtk0 = carrier2 == null ? -999 : carrier2.Attack;
        bool fired2 = RuleCore.FireTriggerAtForTest(ctx2, carrier2, "rally", 0, 2); RuleCore.PumpActionQueues(ctx2);
        Ok(tau71 != null && carrier2 != null && fired2 && OnlyOld("timed", 1) && carrier2.Attack == tauAtk0 + 3 && OwnedOldTimedBuffs(carrier2) == 1 && OwnedTraitBuffs(carrier2) == 0,
           "REG.keywordPath.fallsThroughW2ToB03W2Timed.TAU71.rally.timedOnce.traitZero", "fired=" + fired2 + " " + Counters() + " carrierAtk=" + tauAtk0 + "->" + (carrier2 == null ? -1 : carrier2.Attack) + " expect +3 legacyTimedBuffs=" + (carrier2 == null ? -1 : OwnedOldTimedBuffs(carrier2)) + " w2Buffs=" + (carrier2 == null ? -1 : OwnedTraitBuffs(carrier2)));

        ResetCounters();
        var bl20 = Get(pool, "BL20");
        var ctx3 = Ctx(pool, 1503);
        var carrier3 = PlaceReady(ctx3, 0, 2, bl20);
        int bl20Rng0 = carrier3 == null ? -999 : carrier3.RangedAttack;
        var foe3 = PlaceReady(ctx3, 1, 2, Body("B476_REG_BL20_FOE", 5, 5, 20));
        bool fired3 = RuleCore.FireTriggerByNumberForTest(ctx3, carrier3, 60, 0, 2, actingCard: foe3, targetCard: carrier3); RuleCore.PumpActionQueues(ctx3);
        Ok(bl20 != null && carrier3 != null && fired3 && OnlyOld("timed", 1) && carrier3.RangedAttack == bl20Rng0 + 1 && OwnedOldTimedBuffs(carrier3) == 1 && OwnedTraitBuffs(carrier3) == 0,
           "REG.numericPath.fallsThroughW2ToB03W2Timed.BL20.trigger60.timedOnce.traitZero", "fired=" + fired3 + " " + Counters() + " carrierRng=" + bl20Rng0 + "->" + (carrier3 == null ? -1 : carrier3.RangedAttack) + " expect +1 legacyTimedBuffs=" + (carrier3 == null ? -1 : OwnedOldTimedBuffs(carrier3)) + " w2Buffs=" + (carrier3 == null ? -1 : OwnedTraitBuffs(carrier3)));

        var am4 = Get(pool, "AM4");
        Ok(am4 != null && RuleCore.StructuredCostBuffOwnsKeywordForTest(am4, "rally") && !W2OwnsAny(am4), "REG.costOwnerStillOwnsAM4.rally.notW2", "am4=" + (am4 != null));
        var tgIds = RuleCore.StructuredTalentGrantIdsForTest();
        var tgCard = tgIds != null && tgIds.Length > 0 ? Get(pool, tgIds[0]) : null;
        Ok(tgCard != null && RuleCore.StructuredTalentGrantOwnsForTest(tgCard) && !W2OwnsAny(tgCard), "REG.talentGrantOwnerStillOwns." + (tgIds != null && tgIds.Length > 0 ? tgIds[0] : "?"), "tgCount=" + (tgIds == null ? -1 : tgIds.Length));
        Ok(TraitExec == 0, "REG.earlierOwnersRealEntries.didNotInvokeTraitOwner", Counters());
    }

    // ==================================================================
    //  形状漂移：只改 cards_truth 的内存副本；owner 必须 false；还原后 41 行重新全部 owned；漂移态真实 PlayCard 回落旧路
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
            bool owned = W2OwnsAny(card);
            bool body = card != null && RuleCore.StructuredTraitBuffOwnsTacticBodyForTest(card, null);
            detail = "installed=" + installed + " ownedAny=" + owned + " ownsBody=" + body + " label=" + label;
            return installed && card != null && !owned && !body;
        }
        finally { CardAbilitiesTruth.InstallFromJson(original); }
    }

    static void SectionDrift(List<CardDef> pool, string original)
    {
        string d;
        Ok(DriftRejected(pool, original, "ASH42", "\"trait\":1120,\"traitValue\":2}", "\"trait\":1120,\"traitValue\":3}", "valued traitValue 2->3", out d), "DRIFT.ASH42.traitValue2to3.notOwned", d);
        Ok(DriftRejected(pool, original, "ASH42", "\"trait\":1120,\"traitValue\":2}", "\"trait\":1120,\"traitValue\":0}", "valued traitValue 2->0", out d), "DRIFT.ASH42.traitValue2to0.notOwned", d);
        Ok(DriftRejected(pool, original, "ASH42", "\"trait\":1120,\"traitValue\":2}", "\"trait\":1120,\"traitValue\":1}", "valued traitValue 2->1", out d), "DRIFT.ASH42.traitValue2to1.notOwned", d);
        Ok(DriftRejected(pool, original, "ASH42", "\"trait\":1120,\"traitValue\":2}", "\"trait\":350,\"traitValue\":2}", "trait number 1120->350", out d), "DRIFT.ASH42.traitNumber.notOwned", d);
        Ok(DriftRejected(pool, original, "ASH42", ",\"traitValue\":2}", "}", "drop traitValue", out d), "DRIFT.ASH42.dropTraitValue.notOwned", d);
        Ok(DriftRejected(pool, original, "ASH42", "\"buff\":{\"buffType\":3,\"trait\":1120,\"traitValue\":2}", "\"buff\":{\"buffType\":3,\"trait\":1120,\"traitValue\":2},\"damage\":{\"minDamage\":1,\"maxDamage\":1}", "add sibling damage", out d), "DRIFT.ASH42.siblingDamage.notOwned", d);
        Ok(DriftRejected(pool, original, "ASH42", "\"buffType\":3,\"trait\":1120", "\"buffType\":1,\"trait\":1120", "buffType 3->1", out d), "DRIFT.ASH42.buffType3to1.notOwned", d);
        Ok(DriftRejected(pool, original, "AM41", "\"keywordFilter\":5},\"buff\":{\"buffType\":3,\"trait\":460}", "\"keywordFilter\":10},\"buff\":{\"buffType\":3,\"trait\":460}", "criteria keywordFilter 5->10", out d), "DRIFT.AM41.criteriaDrift.notOwned", d);
        Ok(DriftRejected(pool, original, "AM41", "\"targetsAffected\":10,\"friendlyUnits\":1,\"includeMinions\":1,\"keywordFilter\":5},\"buff\":{\"buffType\":3,\"trait\":460}", "\"targetsAffected\":10,\"includeMinions\":1,\"keywordFilter\":5},\"buff\":{\"buffType\":3,\"trait\":460}", "criteria drop friendlyUnits", out d), "DRIFT.AM41.friendlyDropped.notOwned", d);
        Ok(DriftRejected(pool, original, "AM41", "\"buff\":{\"buffType\":3,\"trait\":460}", "\"buff\":{\"buffType\":3,\"trait\":460,\"traitValue\":1}", "presence traitValue 0->1", out d), "DRIFT.AM41.traitValue0to1.notOwned", d);
        Ok(DriftRejected(pool, original, "GSC57", "\"untilPlayerTurnStart\":1,\"buffType\":3,\"trait\":310", "\"untilEndOfTurn\":1,\"buffType\":3,\"trait\":310", "timing swap start->end", out d), "DRIFT.GSC57.timingSwapped.notOwned", d);
        Ok(DriftRejected(pool, original, "GSC57", "\"buff\":{\"untilPlayerTurnStart\":1", "\"buff\":{\"untilEnemyTurnStart\":1,\"untilPlayerTurnStart\":1", "add untilEnemyTurnStart", out d), "DRIFT.GSC57.extraUntilEnemy.notOwned", d);
        Ok(DriftRejected(pool, original, "GSC57", "\"buff\":{\"untilPlayerTurnStart\":1", "\"buff\":{\"doNotStack\":1,\"untilPlayerTurnStart\":1", "add doNotStack", out d), "DRIFT.GSC57.doNotStack.notOwned", d);
        Ok(DriftRejected(pool, original, "GSC57", "\"buff\":{\"untilPlayerTurnStart\":1", "\"buff\":{\"extrinsic\":1,\"untilPlayerTurnStart\":1", "add extrinsic", out d), "DRIFT.GSC57.extrinsic.notOwned", d);
        Ok(DriftRejected(pool, original, "TL51", "\"excludeTrait\":1,\"maxTargets\":2", "\"excludeTrait\":1,\"maxTargets\":3", "criteria maxTargets 2->3", out d), "DRIFT.TL51.maxTargets.notOwned", d);
        Ok(DriftRejected(pool, original, "TL51", "\"traitsFilter\":975,\"excludeTrait\":1,\"maxTargets\":2", "\"traitsFilter\":975,\"excludeTrait\":0,\"maxTargets\":2", "criteria excludeTrait 1->0", out d), "DRIFT.TL51.excludeTraitOff.notOwned", d);
        Ok(DriftRejected(pool, original, "TL51", "\"traitsFilter\":975,\"excludeTrait\":1,\"maxTargets\":2", "\"traitsFilter\":80,\"excludeTrait\":1,\"maxTargets\":2", "criteria traitsFilter 975->80", out d), "DRIFT.TL51.traitsFilter.notOwned", d);
        Ok(DriftRejected(pool, original, "SW10", "\"trigger\":195", "\"trigger\":60", "trigger 195->60", out d), "DRIFT.SW10.trigger195to60.notOwned", d);
        Ok(DriftRejected(pool, original, "SW10", "\"chosenAbility\":30", "\"chosenAbility\":40", "ca 30->40", out d), "DRIFT.SW10.ca30to40.notOwned", d);
        Ok(DriftRejected(pool, original, "SW10", "\"includeMinions\":1,\"maxTargets\":1", "\"includeMinions\":1,\"maxTargets\":2", "criteria maxTargets 1->2", out d), "DRIFT.SW10.maxTargets.notOwned", d);
        Ok(DriftRejected(pool, original, "EC6", "\"trait\":350,\"traitValue\":1}", "\"trait\":350,\"traitValue\":1,\"meleeAttackChange\":2}", "add sibling meleeAttackChange in buff", out d), "DRIFT.EC6.mixedMeleeStat.notOwned", d);
        Ok(DriftRejected(pool, original, "EC6", "\"buffType\":3,\"trait\":350", "\"buffType\":3,\"rangeAttackValueOptions\":201,\"trait\":350", "add rangeAttackValueOptions", out d), "DRIFT.EC6.valueOptions.notOwned", d);
        Ok(DriftRejected(pool, original, "TAU35", "\"trait\":1170,\"traitValue\":3", "\"trait\":1170,\"traitValue\":2", "markerlight traitValue 3->2", out d), "DRIFT.TAU35.value3to2.notOwned", d);
        Ok(DriftRejected(pool, original, "ASH16", "\"targetsAffected\":100", "\"targetsAffected\":10", "criteria ta100->10", out d), "DRIFT.ASH16.ta100to10.notOwned", d);
        Ok(DriftRejected(pool, original, "ASH16", "\"buff\":{\"untilEndOfTurn\":1,\"buffType\":3,\"trait\":310}", "\"buff\":{\"buffType\":3,\"trait\":310}", "drop untilEndOfTurn (timed->perm)", out d), "DRIFT.ASH16.untilEndDropped.notOwned", d);
        Ok(DriftRejected(pool, original, "ASH47", "\"untilEndOfTurn\":1,\"buffType\":3,\"trait\":1120", "\"untilPlayerTurnStart\":1,\"buffType\":3,\"trait\":1120", "timed tactic timing end->start", out d), "DRIFT.ASH47.timingSwapped.notOwned", d);

        bool restored = true;
        foreach (var r in Rows) { var c = Get(pool, r.Id); restored &= c != null && W2OwnsAny(c); }
        Ok(restored, "DRIFT.restored.all41RowsOwnedAgain", "restored=" + restored);

        // 漂移态真实入口：ASH42 traitValue 2→3 ⇒ 本波不接管（TraitExec==0），真 PlayCard 由旧正文路照常完成扣费/离场（不判旧路数值）。
        string mutated = ReplaceInCard(original, "ASH42", "\"trait\":1120,\"traitValue\":2}", "\"trait\":1120,\"traitValue\":3}");
        if (string.IsNullOrEmpty(mutated) || mutated == original) { Ok(false, "DRIFT.ASH42.fallback.fixtureMutation", "not found"); return; }
        try
        {
            bool installed = CardAbilitiesTruth.InstallFromJson(mutated);
            var card = Get(pool, "ASH42");
            ResetCounters();
            var ctx = Ctx(pool, 1601); var ps = ctx.Players[0];
            var tgt = PlaceReady(ctx, 0, 2, Body("B476_DRIFT_ASH42_TGT", 4, 4, 20));
            var inst = ctx.NewInstance(card); ps.Hand.Add(inst);
            int code = RuleCore.PlayCard(ctx, 0, 0, -1, tgt); RuleCore.PumpActionQueues(ctx);
            bool discardExact; bool paid = PaidAndGone(ctx, ps, inst, code, card == null ? -99 : card.Cost, out discardExact);
            Ok(installed && card != null && paid && OnlyTrait(0), "DRIFT.ASH42.fallback.realPlay.oldPath.traitZero",
               "installed=" + installed + " code=" + code + " energy=" + ps.Energy + "/" + (card == null ? -99 : 10 - card.Cost) + " discard=" + ps.Discard.Count + " " + Counters() + " targetAfterOldPath rawShuriken=" + RawOf(tgt, "shuriken") + " legacyTempBuffs=" + tgt.TempBuffs.Count + " (旧路结果不归B04W2判)");
        }
        finally { CardAbilitiesTruth.InstallFromJson(original); }
    }
}
