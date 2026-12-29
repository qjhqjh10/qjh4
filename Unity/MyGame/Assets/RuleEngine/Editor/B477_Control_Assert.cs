// B477_Control_Assert.cs — 会话 477 · W6 / B05-A「单 logic 控制 / 离场」Editor 断言
//
// 覆盖 Core/StructuredAbility_Control.cs 的 `_structuredControlRows` **7 行 / 7 卡**：
//   ca130 stun（3）：ASH15 Howling Banshee（rally ta30 chosen）· DA35 Dark Talon（rally ta30 chosen）· UM21 Primaris Judiciar（codex ta10 随机筛选）
//   ca110 destroy（3）：DA67 Assault Terminator（teleport ta10 随机）· GOF40 No Mukkin' About（战术 ta10 随机+excludeTrait invulnerable）
//                      · GOF47 Will of Gork（战术 ta10 双方全部含残骸）
//   ca140 recall（1）：ASH13 Warp Spider（strike ta20 self → 回所有者手牌）
//   ⛔ 第 8 条 G-clean SAU39（ta60 inCemeteryFiltered + selectFromChooseResolution + choicesDefinition 选牌面板）**整行留旧路**，不硬凑；NEG 断言本 owner 不认领它。
//
// 真实入口（派发入口级断言，不冒充整局自然战斗时序；全部走真 RuleCore API + PumpActionQueues）：
//   · 关键词 4 行：真池 CardDef 放上场 → RuleCore.FireTriggerAtForTest(carrier, "rally"/"codex"/"teleport"/"strike", …) → FireTriggerAt
//     → ExecuteStructuredPilotKeyword → ExecuteStructuredControlKeyword → 本族执行体。
//   · 战术 2 行：真 RuleCore.PlayCard(ctx,0,0,-1,null)（手牌→扣费→离手→PlayTacticCore→PlayTacticBodyDeferred → RunTacticBodyOpsWithControlOwner）
//     → 本族执行体；另验两处 TacticIsAutoAll 把 ta10 自动取靶卡从旧 req-pick 路径放行。
//   · 正例每行断言：CtrlExec==1 且旧 13 个结构化 owner 计数全 0；效果精确落在 truth 候选；非目标/错误侧/督军按 criteria 不受影响；
//     stun 目标是既有 UnitState 状态 `IsStunned/Has("stun")`（不改数值）；destroy 是离场（在 Discard、非 Hurt 掉血）；recall 回原实例进手牌且到场复位。
// 边界：
//   STUN：ASH15 真轮转 4 拍（自己回合末保留→敌方回合开始置 StunnedAtStartOfTurn→敌方回合末 OnTurnEnd 摘除回基准）；
//         DA35 点定敌方督军也能晕（RawCardScript.IsUnit 含 Hero）；chosen=null 无目标；unstunnable(250) 免疫；重复施加不叠层仍单层 stun；
//         UM21 只挑「敌方 / 含督军与随从 / 不带 stun / 未将死」中的一个：已晕者/己方/残骸被排除；唯一合格=督军时督军被晕；多个合格时恰新增 1 个。
//   DESTROY：DA67 随机只落在敌方非残骸随从（己方/敌方残骸/督军排除）、护甲不减伤直接离场；唯一合格带 invulnerable 时被选中但 DestroyUnit 挡下；
//            敌方只有督军时 0 目标；GOF47 双方普通随从+残骸全毁、双方 invulnerable 与双方督军存活；带 Remnant 的普通单位被摧毁 → 原位翻残骸留场。
//   RECALL：ASH13 被点定别的单位仍只回自己；运行时附加的 vulnerable/stun 与掉血在回手时 ResetToValuesInHand 清回卡面；棋盘外侧补位（ally 0←1）；
//           回的是自己所有者的手牌、同一 CardInstance、原位置清空、未进弃牌堆；满手时该实例直接进弃牌堆、手牌保持满额不动。
// 负例：SAU39 + 8 张单行带闸/夹外族近邻 + 若干多行/其它 ca 均不被本 owner 认领；控制计数=0。
// 回归：真 PlayCard AM46（W4 ManaHandBuff 战术）· AM41（W2 TraitBuff 战术）· TAU35 真 rally（W2 TraitBuff 关键词）仍归原 owner，CtrlExec==0；
//       ActiveDamage AM5 duty / ManaHandBuff DA4 rally 静态归属不变且不被本 owner 抢。
// 漂移：只改内存 truth 副本（InstallFromJson，finally 还原原文）逐项改 ca/trigger/ta/各 criteria 格/加兄弟载荷/加闸 → owner=false；
//       还原后 7 行全部重新 owned；漂移态 ASH15 真 rally 回落旧路（CtrlExec==0）。
// 本代理只跑 Roslyn typecheck（运行时 0 / 编辑器 0）与 Python 静态自检，**未运行 Unity / Editor / Player / 原版**；通过与否以主对话 Unity batchmode 实跑日志为准。
// 独立运行：Unity -batchmode -projectPath d:/4/Unity/MyGame -executeMethod B477_Control_Assert.Run -quit -logFile <日志>
using System;
using System.Collections.Generic;
using System.Linq;
using RuleEngine;
using UnityEngine;

public static class B477_Control_Assert
{
    const string Tag = "[B477CTL]";
    public static int Pass { get; private set; }
    public static int Fail { get; private set; }
    public static int Gap { get; private set; }
    static readonly HashSet<string> Covered = new HashSet<string>(StringComparer.Ordinal);

    // id, name, lane, keyword, trigger, ca, ta, friendly, enemy, hero, minions, remnants, traits, cond, exTrait, exCond, chosenArmy, maxTargets
    static readonly string[][] Expected =
    {
        new[] { "ASH15", "Howling Banshee",     "kw",     "rally",    "0",   "130", "30", "0", "0", "0", "0", "0", "0",   "0",   "0", "0", "0",  "0" },
        new[] { "DA35",  "Dark Talon",          "kw",     "rally",    "0",   "130", "30", "0", "0", "0", "0", "0", "0",   "0",   "0", "0", "0",  "0" },
        new[] { "UM21",  "Primaris Judiciar",   "kw",     "codex",    "145", "130", "10", "0", "1", "1", "1", "0", "100", "220", "1", "1", "0",  "1" },
        new[] { "DA67",  "Assault Terminator",  "kw",     "teleport", "690", "110", "10", "0", "1", "0", "1", "0", "0",   "0",   "0", "0", "0",  "1" },
        new[] { "GOF40", "No Mukkin' About",    "tactic", "",         "0",   "110", "10", "0", "1", "0", "1", "0", "310", "0",   "1", "0", "20", "1" },
        new[] { "GOF47", "Will of Gork",        "tactic", "",         "0",   "110", "10", "1", "1", "0", "1", "1", "0",   "0",   "0", "0", "0",  "0" },
        new[] { "ASH13", "Warp Spider",         "kw",     "strike",   "580", "140", "20", "0", "0", "0", "0", "0", "0",   "0",   "0", "0", "0",  "0" },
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
    static CardDef Body(string id, int atk, int rng, int hp, int armour = 0)
    {
        return new CardDef(id, id, "unit", "", "common", "Test", 1, atk, hp, rng, armour: armour);
    }
    /// <summary>合成兵 + 原版 Keyword 枚举号（AttachKeywordId）：给旧 owner 的 keywordFilter 筛选回归用（如 AM41 的 Infantry=5）。</summary>
    static CardDef KeywordBody(string id, int keywordId, int atk, int rng, int hp)
    {
        var c = Body(id, atk, rng, hp);
        c.AttachKeywordId(keywordId);
        return c;
    }
    static BattleContext Ctx(List<CardDef> pool, int seed)
    {
        var d0 = new List<CardDef> { new CardDef("B477CTL_HERO0", "Hero0", "hero", "", null, "Test", 0, 3, 30, 3) };
        var d1 = new List<CardDef> { new CardDef("B477CTL_HERO1", "Hero1", "hero", "", null, "Test", 0, 3, 30, 3) };
        var ctx = RuleCore.NewBattle(d0, d1, seed: seed, shuffle: false, cardPool: pool);
        RuleCore.PumpActionQueues(ctx);
        for (int p = 0; p < 2; p++)
        {
            ctx.Players[p].Hand.Clear(); ctx.Players[p].Deck.Clear(); ctx.Players[p].Discard.Clear();
            ctx.Players[p].Energy = 10; ctx.Players[p].MaxEnergy = 10;
            // 垫牌：避免回合推进 BeginTurn 抽牌时撞空牌库疲劳（B475/B476 教训）。每侧 6 张足够 4 拍。
            for (int i = 0; i < 6; i++) ctx.Players[p].Deck.Add(ctx.NewInstance(new CardDef("B477CTL_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0)));
        }
        ctx.Active = 0;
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
    static bool BoardHas(BattleContext ctx, int p, UnitState u)
    {
        if (ctx == null || u == null) return false;
        for (int s = 0; s < ctx.Players[p].Board.Length; s++) if (ReferenceEquals(ctx.Players[p].Board[s], u)) return true;
        return false;
    }
    static bool HasInst(List<CardInstance> list, CardInstance inst)
    {
        if (list == null || inst == null) return false;
        for (int i = 0; i < list.Count; i++) if (ReferenceEquals(list[i], inst)) return true;
        return false;
    }
    static int KwRaw(UnitState u, string kw)
    {
        if (u == null) return -1; int v;
        return u.Keywords.TryGetValue(kw, out v) ? v : 0;
    }
    static string Stats(UnitState u)
    {
        return u == null ? "null" : (u.Attack + "/" + u.RangedAttack + "/" + u.Armor + "/" + u.Health + "/" + u.MaxHealth + " alive=" + u.IsAlive + " stun=" + u.IsStunned + " rawStun=" + KwRaw(u, "stun") + " flag=" + u.StunnedAtStartOfTurn);
    }
    static void EndAndPump(BattleContext ctx) { RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx); }
    static void BeginAndPump(BattleContext ctx) { RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx); }

    // ---- 计数器 ----
    static void ResetCounters()
    {
        RuleCore.ResetStructuredPilotForTest();
        RuleCore.ResetStructuredDamageHealForTest();
        RuleCore.ResetStructuredDamageHealWave3ForTest();
        RuleCore.ResetStructuredDamageHealWave4ForTest();
        RuleCore.ResetStructuredDrawDeckForTest();
        RuleCore.ResetStructuredStatCostBuffForTest();
        RuleCore.ResetStructuredTimedStatBuffForTest();
        RuleCore.ResetStructuredCostBuffForTest();
        RuleCore.ResetStructuredTalentGrantForTest();
        RuleCore.ResetStructuredTraitBuffForTest();
        RuleCore.ResetStructuredDoOnlyVfxForTest();
        RuleCore.ResetStructuredActiveDamageForTest();
        RuleCore.ResetStructuredManaHandBuffForTest();
        RuleCore.ResetStructuredControlForTest();
    }
    static int CtrlExec { get { return RuleCore.StructuredControlExecutionsForTest; } }
    static int PilotExec { get { return RuleCore.StructuredPilotExecutionsForTest; } }
    static int DhExec { get { return RuleCore.StructuredDamageHealExecutionsForTest; } }
    static int W3Exec { get { return RuleCore.StructuredDamageHealWave3ExecutionsForTest; } }
    static int W4Exec { get { return RuleCore.StructuredDamageHealWave4ExecutionsForTest; } }
    static int DrawExec { get { return RuleCore.StructuredDrawDeckExecutionsForTest; } }
    static int ScbExec { get { return RuleCore.StructuredStatCostBuffExecutionsForTest; } }
    static int TimedExec { get { return RuleCore.StructuredTimedStatBuffExecutionsForTest; } }
    static int CostExec { get { return RuleCore.StructuredCostBuffExecutionsForTest; } }
    static int TgExec { get { return RuleCore.StructuredTalentGrantExecutionsForTest; } }
    static int TraitExec { get { return RuleCore.StructuredTraitBuffExecutionsForTest; } }
    static int VfxExec { get { return RuleCore.StructuredDoOnlyVfxExecutionsForTest; } }
    static int ActiveExec { get { return RuleCore.StructuredActiveDamageExecutionsForTest; } }
    static int MhbExec { get { return RuleCore.StructuredManaHandBuffExecutionsForTest; } }
    static bool OthersZero()
    {
        return PilotExec == 0 && DhExec == 0 && W3Exec == 0 && W4Exec == 0 && DrawExec == 0 && ScbExec == 0 && TimedExec == 0 && CostExec == 0
            && TgExec == 0 && TraitExec == 0 && VfxExec == 0 && ActiveExec == 0 && MhbExec == 0;
    }
    static bool OnlyCtl(int n) { return CtrlExec == n && OthersZero(); }
    static string Counters()
    {
        return "ctl=" + CtrlExec + " pilot=" + PilotExec + " dh=" + DhExec + " w3=" + W3Exec + " w4=" + W4Exec + " draw=" + DrawExec + " scb=" + ScbExec
            + " timed=" + TimedExec + " cost=" + CostExec + " tg=" + TgExec + " trait=" + TraitExec + " vfx=" + VfxExec + " active=" + ActiveExec + " mhb=" + MhbExec;
    }

    // ==========================================================================================
    //  DATA：白名单/truth 快照/通道互斥
    // ==========================================================================================
    static void SectionData(List<CardDef> pool)
    {
        var ids = RuleCore.StructuredControlIdsForTest();
        Ok(RuleCore.StructuredControlWhitelistCountForTest == 7 && ids != null && ids.Length == 7
           && ids.Contains("ASH15") && ids.Contains("DA35") && ids.Contains("UM21") && ids.Contains("DA67") && ids.Contains("GOF40") && ids.Contains("GOF47") && ids.Contains("ASH13")
           && !ids.Contains("SAU39"),
           "DATA.whitelist.ids.count7.noSAU39", "ids=" + string.Join(",", ids));
        int stun = 0, destroy = 0, recall = 0;
        foreach (var e in Expected)
        {
            int ca = RuleCore.StructuredControlCaOfForTest(e[0]);
            if (ca == 130) stun++; else if (ca == 110) destroy++; else if (ca == 140) recall++;
        }
        Ok(stun == 3 && destroy == 3 && recall == 1, "DATA.whitelist.familyCounts", "stun=" + stun + " destroy=" + destroy + " recall=" + recall);
        foreach (var e in Expected)
        {
            string id = e[0];
            var card = Get(pool, id);
            bool owned = card != null && RuleCore.StructuredControlOwnsCardForTest(card);
            bool laneOk = RuleCore.StructuredControlLaneOfForTest(id) == e[2] && RuleCore.StructuredControlCaOfForTest(id) == int.Parse(e[5]);
            Ok(card != null && owned && laneOk, "DATA." + id + ".truthShape.owned",
               "card=" + (card != null) + " owned=" + owned + " lane=" + RuleCore.StructuredControlLaneOfForTest(id) + " ca=" + RuleCore.StructuredControlCaOfForTest(id) + " expect=" + string.Join("/", e));
            bool chan;
            string chDetail;
            if (e[2] == "tactic")
            {
                bool tOwn = RuleCore.StructuredControlOwnsTacticForTest(card) && RuleCore.StructuredControlOwnsTacticBodyForTest(card, null);
                bool autoAll = RuleCore.StructuredControlTacticIsAutoAllForTest(card, null) == (e[6] == "10");
                bool noKw = !RuleCore.StructuredControlOwnsKeywordForTest(card, "rally") && !RuleCore.StructuredControlOwnsKeywordForTest(card, "strike");
                chan = tOwn && autoAll && noKw;
                chDetail = "tacticOwn=" + tOwn + " autoAll(ta10)=" + autoAll + " noKeywordChannel=" + noKw;
            }
            else
            {
                bool kwOwn = card != null && RuleCore.StructuredControlOwnsKeywordForTest(card, e[3]);
                string alt = e[3] == "rally" ? "strike" : "rally";
                bool kwOther = card != null && RuleCore.StructuredControlOwnsKeywordForTest(card, alt);
                bool noTactic = !RuleCore.StructuredControlOwnsTacticForTest(card);
                chan = kwOwn && !kwOther && noTactic;
                chDetail = "kwOwn(" + e[3] + ")=" + kwOwn + " kwOwn(" + alt + ")=" + kwOther + " noTactic=" + noTactic;
            }
            Ok(chan, "DATA." + id + ".channel.exclusive", chDetail);
        }
    }

    // ==========================================================================================
    //  POS：逐行真入口
    // ==========================================================================================
    static bool PosStunTa30Key(List<CardDef> pool, string id, bool chooseWarlord, int seed)
    {
        ResetCounters();
        var card = Get(pool, id);
        var ctx = Ctx(pool, seed); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var carrier = PlaceReady(ctx, 0, 1, card);
        var ally = PlaceReady(ctx, 0, 2, Body("B477_" + id + "_ALLY", 3, 1, 20));
        var foe = PlaceReady(ctx, 1, 2, Body("B477_" + id + "_FOE", 4, 5, 20));
        if (carrier == null || ally == null || foe == null || card == null) return false;
        UnitState tgt = chooseWarlord ? os.Warlord : foe;
        string before = Stats(tgt);
        // 首跑回填（会话477 主对话）：敌督军实池夹具是 3/3/0/30/40（Health=30、MaxHealth=40，NewBattle 给督军 +10 上限），
        // 原断言把 MaxHealth 写成 30 ⇒ DA35 目标已真晕(IsStunned=True raw=1)仍被误判红。改为逐格对比**施加前基线**，不写死夹具血量/投影。
        int bAtk = tgt.Attack, bRng = tgt.RangedAttack, bArm = tgt.Armor, bHp = tgt.Health, bMax = tgt.MaxHealth;
        int allyRaw0 = KwRaw(ally, "stun"), foeRaw0 = KwRaw(foe, "stun");
        bool fired = RuleCore.FireTriggerAtForTest(ctx, carrier, "rally", 0, 1, tgt);
        RuleCore.PumpActionQueues(ctx);
        string after = Stats(tgt);
        bool targetHit = tgt != null && tgt.IsStunned && KwRaw(tgt, "stun") == 1 && tgt.Health == bHp && tgt.MaxHealth == bMax && tgt.Armor == bArm && tgt.Attack == bAtk && tgt.RangedAttack == bRng && !tgt.StunnedAtStartOfTurn;
        bool bystandersOk;
        if (chooseWarlord) bystandersOk = foe.IsAlive && KwRaw(foe, "stun") == foeRaw0 && !foe.IsStunned && ally.IsAlive && KwRaw(ally, "stun") == 0;
        else bystandersOk = ally.IsAlive && KwRaw(ally, "stun") == allyRaw0 && os.Warlord.IsAlive && !os.Warlord.IsStunned && KwRaw(os.Warlord, "stun") == 0;
        bool ok = fired && OnlyCtl(1) && targetHit && bystandersOk && ReferenceEquals(ctx.Players[0].Board[1], carrier) && carrier.IsAlive;
        if (ok) Covered.Add(id);
        Ok(ok, "POS." + id + ".keyword.rally.ta30." + (chooseWarlord ? "chosenEnemyWarlord" : "chosenEnemyMinion") + ".stun100",
           "fired=" + fired + " target=" + (chooseWarlord ? "enemyWarlord" : "enemyMinion") + " before{" + before + "} after{" + after + "} allyRaw=" + KwRaw(ally, "stun") + " foeRaw=" + KwRaw(foe, "stun") + " " + Counters());
        return ok;
    }

    static bool PosUm21(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "UM21");
        var ctx = Ctx(pool, 4772); var os = ctx.Players[1];
        var carrier = PlaceReady(ctx, 0, 1, card);
        var ally = PlaceReady(ctx, 0, 2, Body("B477_UM21_ALLY", 4, 2, 20));
        var eligible = PlaceReady(ctx, 1, 2, Body("B477_UM21_ELIGIBLE", 3, 4, 20));
        var already = PlaceReady(ctx, 1, 3, Body("B477_UM21_ALREADY_STUNNED", 2, 2, 20));
        var remnant = PlaceReady(ctx, 1, 5, Body("B477_UM21_ENEMY_REMNANT", 1, 1, 1)); remnant.IsRemnant = true;
        if (carrier == null || ally == null || eligible == null || already == null || remnant == null || card == null) return false;
        already.AddKeyword(KeywordTable.Stun, 1); already.StunnedAtStartOfTurn = false;
        os.Warlord.AddKeyword(KeywordTable.Stun, 1); os.Warlord.StunnedAtStartOfTurn = false; // 让唯一合格者 = eligible（否则督军也合格会随机）
        string beforeElig = Stats(eligible), beforeAlready = Stats(already);
        bool fired = RuleCore.FireTriggerAtForTest(ctx, carrier, "codex", 0, 1, null);
        RuleCore.PumpActionQueues(ctx);
        bool hit = eligible.IsStunned && KwRaw(eligible, "stun") == 1 && eligible.Health == 20 && eligible.Attack == 3 && eligible.RangedAttack == 4;
        bool untouched = KwRaw(already, "stun") == 1 && !already.StunnedAtStartOfTurn && !remnant.IsStunned && !ally.IsStunned && KwRaw(ally, "stun") == 0
            && os.Warlord.IsStunned && KwRaw(os.Warlord, "stun") == 1 && ally.IsAlive && remnant.IsAlive && KwRaw(remnant, "stun") == 0;
        bool ok = fired && OnlyCtl(1) && hit && untouched && ReferenceEquals(ctx.Players[1].Board[2], eligible);
        if (ok) Covered.Add("UM21");
        Ok(ok, "POS.UM21.keyword.codex.t145.ta10.enemyOnly.notStunned.notRemnant.eligibleMinionHit",
           "fired=" + fired + " eligible{" + beforeElig + " -> " + Stats(eligible) + "} alreadyStunned{" + beforeAlready + "} allyRaw=" + KwRaw(ally, "stun") + " remnantRaw=" + KwRaw(remnant, "stun") + " foeWarlordRaw=" + KwRaw(os.Warlord, "stun") + " " + Counters());
        return ok;
    }

    static bool PosDa67(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "DA67");
        var ctx = Ctx(pool, 4773); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var carrier = PlaceReady(ctx, 0, 1, card);
        var ally = PlaceReady(ctx, 0, 2, Body("B477_DA67_ALLY", 5, 2, 20));
        var target = PlaceReady(ctx, 1, 2, Body("B477_DA67_ARMOURED_TARGET", 4, 3, 5, 3)); // 5 血 3 甲：若误走伤害打 1 伤不会死
        if (carrier == null || ally == null || target == null || card == null) return false;
        var tInst = target.Instance;
        bool fired = RuleCore.FireTriggerAtForTest(ctx, carrier, "teleport", 0, 1, null);
        RuleCore.PumpActionQueues(ctx);
        bool gone = !BoardHas(ctx, 1, target) && ctx.Players[1].Board[2] != target;
        bool discard = HasInst(os.Discard, tInst);
        bool others = ally.IsAlive && BoardHas(ctx, 0, ally) && ReferenceEquals(ps.Board[1], carrier) && carrier.IsAlive && os.Warlord.IsAlive && ps.Warlord.IsAlive && BoardHas(ctx, 1, os.Warlord);
        bool ok = fired && OnlyCtl(1) && gone && discard && others;
        if (ok) Covered.Add("DA67");
        Ok(ok, "POS.DA67.keyword.teleport.t690.ta10.destroyRandomEnemyMinion.armourIgnored.leavesPlay",
           "fired=" + fired + " gone=" + gone + " inDiscard=" + discard + " carrierAlive=" + carrier.IsAlive + " allyAlive=" + ally.IsAlive + " foeW=" + os.Warlord.IsAlive + " " + Counters());
        return ok;
    }

    static bool PosGof40(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "GOF40");
        var ctx = Ctx(pool, 4774); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var ally = PlaceReady(ctx, 0, 2, Body("B477_GOF40_ALLY", 4, 2, 20));
        var eligible = PlaceReady(ctx, 1, 2, Body("B477_GOF40_ELIGIBLE_NONORK", 3, 3, 6, 2));
        var invuln = PlaceReady(ctx, 1, 3, Body("B477_GOF40_INVULNERABLE", 2, 2, 9));
        if (ally == null || eligible == null || invuln == null || card == null) return false;
        invuln.AddKeyword(ConditionEval.Invulnerable, 1);
        var eInst = eligible.Instance;
        var inst = ctx.NewInstance(card); ps.Hand.Add(inst);
        int code = RuleCore.PlayCard(ctx, 0, 0, -1, null); RuleCore.PumpActionQueues(ctx);
        bool paid = code == RuleCodes.OK && ps.Energy == 10 - card.Cost && !ps.Hand.Contains(inst);
        bool gone = !BoardHas(ctx, 1, eligible) && ctx.Players[1].Board[2] != eligible && HasInst(os.Discard, eInst);
        bool safe = BoardHas(ctx, 1, invuln) && invuln.IsAlive && invuln.Health == 9 && ally.IsAlive && BoardHas(ctx, 0, ally) && os.Warlord.IsAlive && ps.Warlord.IsAlive;
        bool ok = paid && OnlyCtl(1) && gone && safe;
        if (ok) Covered.Add("GOF40");
        Ok(ok, "POS.GOF40.tactic.realPlay.ta10.randomEnemyMinion.excludesInvulnerable.chosenArmy20AnyArmyIgnored",
           "code=" + code + " energy=" + ps.Energy + " gone=" + gone + " invulnAlive=" + invuln.IsAlive + "/" + invuln.Health + " allyAlive=" + ally.IsAlive + " " + Counters());
        return ok;
    }

    static bool PosGof47(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "GOF47");
        var ctx = Ctx(pool, 4775); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var ally = PlaceReady(ctx, 0, 0, Body("B477_GOF47_ALLY_MINION", 4, 2, 20));
        var allyRem = PlaceReady(ctx, 0, 1, Body("B477_GOF47_ALLY_REMNANT", 1, 0, 1)); allyRem.IsRemnant = true;
        var allyInv = PlaceReady(ctx, 0, 2, Body("B477_GOF47_ALLY_INVULNERABLE", 3, 3, 7));
        var foe = PlaceReady(ctx, 1, 0, Body("B477_GOF47_FOE_MINION", 5, 4, 20));
        var foeRem = PlaceReady(ctx, 1, 1, Body("B477_GOF47_FOE_REMNANT", 1, 0, 1)); foeRem.IsRemnant = true;
        var foeInv = PlaceReady(ctx, 1, 2, Body("B477_GOF47_FOE_INVULNERABLE", 2, 5, 8));
        if (ally == null || allyRem == null || allyInv == null || foe == null || foeRem == null || foeInv == null || card == null) return false;
        allyInv.AddKeyword(ConditionEval.Invulnerable, 1); foeInv.AddKeyword(ConditionEval.Invulnerable, 1);
        var aI = ally.Instance; var arI = allyRem.Instance; var fI = foe.Instance; var frI = foeRem.Instance;
        var inst = ctx.NewInstance(card); ps.Hand.Add(inst);
        int code = RuleCore.PlayCard(ctx, 0, 0, -1, null); RuleCore.PumpActionQueues(ctx);
        bool paid = code == RuleCodes.OK && ps.Energy == 10 - card.Cost && !ps.Hand.Contains(inst);
        bool gone = !BoardHas(ctx, 0, ally) && !BoardHas(ctx, 0, allyRem) && !BoardHas(ctx, 1, foe) && !BoardHas(ctx, 1, foeRem)
            && HasInst(ps.Discard, aI) && HasInst(ps.Discard, arI) && HasInst(os.Discard, fI) && HasInst(os.Discard, frI);
        bool safe = BoardHas(ctx, 0, allyInv) && allyInv.IsAlive && allyInv.Health == 7 && BoardHas(ctx, 1, foeInv) && foeInv.IsAlive && foeInv.Health == 8
            && ps.Warlord.IsAlive && os.Warlord.IsAlive && BoardHas(ctx, 0, ps.Warlord) && BoardHas(ctx, 1, os.Warlord);
        bool ok = paid && OnlyCtl(1) && gone && safe;
        if (ok) Covered.Add("GOF47");
        Ok(ok, "POS.GOF47.tactic.realPlay.ta10.destroyAllTroopsBothSides.aliveMinionsAndRemnants.invulnerableAndWarlordsSurvive",
           "code=" + code + " energy=" + ps.Energy + " gone=" + gone + " allyInv=" + (BoardHas(ctx, 0, allyInv) ? allyInv.Health.ToString() : "gone") + " foeInv=" + (BoardHas(ctx, 1, foeInv) ? foeInv.Health.ToString() : "gone") + " " + Counters());
        return ok;
    }

    static bool PosAsh13(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "ASH13");
        var ctx = Ctx(pool, 4776); var ps = ctx.Players[0]; var os = ctx.Players[1];
        // 首跑回填（会话477 主对话）：原夹具把两张友军摆在 slot0/slot1 = 左翼**最外两格**（左翼连续段应从贴督军的 slot3 起），
        // IsContiguous=false ⇒ BoardSlots.RemoveAt 走「有洞只清本格」降级，队友不会补位；那是夹具违反连续无洞模型，不是 DoReturn 缺口。
        // 改为合法连续布置：ASH13 在左翼最内 slot3，mate 在外侧一格 slot2；回手后 mate 应内移到 slot3、slot2 空出。
        var ash = PlaceReady(ctx, 0, 3, card);
        var mate = PlaceReady(ctx, 0, 2, Body("B477_ASH13_MATE_NEXT_SLOT", 2, 6, 7));
        var bystander = PlaceReady(ctx, 1, 1, Body("B477_ASH13_CHOSEN_BYSTANDER", 6, 1, 9));
        if (ash == null || mate == null || bystander == null || card == null) return false;
        var inst = ash.Instance;
        // 运行时附加物：脆弱 2 层 + stun + 掉血至 1 —— 回手走 ResetToValuesInHand(true) 必须清回卡面。
        ash.AddKeyword("vulnerable", 2); ash.AddKeyword("stun", 1); ash.Health = 1;
        bool fired = RuleCore.FireTriggerAtForTest(ctx, ash, "strike", 0, 3, bystander); // 点定的是别人：ta20 self 不受影响
        RuleCore.PumpActionQueues(ctx);
        bool boardOk = !BoardHas(ctx, 0, ash) && ReferenceEquals(ctx.Players[0].Board[3], mate) && ctx.Players[0].Board[2] == null; // 外侧 mate(slot2) 朝督军内移到 slot3
        bool handOk = HasInst(ps.Hand, inst) && ReferenceEquals(inst, ash.Instance) && ps.Hand.Count == 1 && !HasInst(ps.Discard, inst);
        // 首跑回填：回手 ResetToValuesInHand(true) 逐句照原版 ⑥：先按卡面重新挂 Keywords（Waystone/Stealth/Strike 三条），
        // 再**显式摘掉 stealth(70)**（ResetToValuesInHand.c:138-156；引擎 UnitState.cs:2658）⇒ 回手后的 Warp Spider 是 2 个关键词
        // （waystone+strike），不是 3 个。原断言拿它跟 card.Keywords.Count(3) 比是断言错，产品走的是既有唯一重置原语。
        bool resetOk = ash.Health == card.Health && ash.Health == ash.MaxHealth && ash.Attack == card.Attack && ash.RangedAttack == card.RangedAttack
            && !ash.Has("vulnerable") && !ash.Has("stun") && !ash.IsStunned && !ash.StunnedAtStartOfTurn
            && ash.Has("waystone") && ash.Has("strike") && !ash.Has(KeywordTable.Stealth) && ash.Keywords.Count == card.Keywords.Count - 1;
        bool others = mate.IsAlive && ReferenceEquals(ctx.Players[0].Board[3], mate) && mate.Health == 7 && bystander.IsAlive && !bystander.IsStunned && ReferenceEquals(ctx.Players[1].Board[1], bystander);
        bool ok = fired && OnlyCtl(1) && boardOk && handOk && resetOk && others;
        if (ok) Covered.Add("ASH13");
        Ok(ok, "POS.ASH13.keyword.strike.t580.ta20.selfRecallToOwnerHand.sameInstance.resetToCardValues.boardCompacted",
           "fired=" + fired + " boardOk=" + boardOk + " handOk=" + handOk + " resetOk=" + resetOk + " ash{" + Stats(ash) + "} kwN=" + ash.Keywords.Count + "/" + card.Keywords.Count + " hasWaystone=" + ash.Has("waystone") + " hasStrike=" + ash.Has("strike") + " hasStealth=" + ash.Has(KeywordTable.Stealth) + " slot3IsMate=" + ReferenceEquals(ctx.Players[0].Board[3], mate) + " slot2Null=" + (ctx.Players[0].Board[2] == null) + " mate=" + Stats(mate) + " bystander=" + Stats(bystander) + " " + Counters());
        return ok;
    }

    // ==========================================================================================
    //  边界
    // ==========================================================================================
    static void BoundaryAsh15Lifecycle(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "ASH15"); var ctx = Ctx(pool, 4781); var os = ctx.Players[1];
        var carrier = PlaceReady(ctx, 0, 1, card);
        var tgt = PlaceReady(ctx, 1, 2, Body("B477_ASH15_LIFE_TARGET", 4, 6, 20));
        if (carrier == null || tgt == null) { Ok(false, "EDGE.ASH15.lifecycle.fixture", "null"); return; }
        bool fired = RuleCore.FireTriggerAtForTest(ctx, carrier, "rally", 0, 1, tgt); RuleCore.PumpActionQueues(ctx);
        bool a0 = fired && tgt.IsStunned && KwRaw(tgt, "stun") == 1 && tgt.Health == 20 && ctx.Active == 0;
        EndAndPump(ctx);
        bool a1 = ctx.Active == 1 && tgt.IsStunned && KwRaw(tgt, "stun") == 1 && !tgt.StunnedAtStartOfTurn && tgt.Health == 20;
        BeginAndPump(ctx);
        bool a2 = ctx.Active == 1 && tgt.IsStunned && tgt.Has(KeywordTable.Stun) && tgt.StunnedAtStartOfTurn && tgt.Health == 20;
        EndAndPump(ctx);
        bool a3 = ctx.Active == 0 && !tgt.IsStunned && !tgt.Has(KeywordTable.Stun) && KwRaw(tgt, "stun") == 0 && !tgt.StunnedAtStartOfTurn && tgt.IsAlive && tgt.Health == 20 && tgt.Attack == 4;
        bool ok = a0 && a1 && a2 && a3 && OnlyCtl(1) && ReferenceEquals(os.Board[2], tgt);
        Ok(ok, "EDGE.ASH15.stun.onlyDisablesVictimsOwnNextTurn:applied(P0)->survivesP0End->flagAtP1Start->removedAtP1End",
           "fired=" + fired + " applied=" + a0 + " afterP0End=" + a1 + " afterP1Start=" + a2 + " afterP1End=" + a3 + " active=" + ctx.Active + " target{" + Stats(tgt) + "} " + Counters());
    }

    static void BoundaryAsh15NullChosen(List<CardDef> pool)
    {
        // ta30 点定行：调用方没带 chosen ⇒ 本 owner **不认领**（不替玩家编目标），交回旧正文路原样处理（兼容既有 RuleEngineTest 的旧 API 调用）。
        ResetCounters();
        var card = Get(pool, "ASH15"); var ctx = Ctx(pool, 4782);
        var carrier = PlaceReady(ctx, 0, 1, card);
        var foe = PlaceReady(ctx, 1, 2, Body("B477_ASH15_NULLCHOSEN_FOE", 4, 6, 20));
        if (carrier == null || foe == null) { Ok(false, "EDGE.ASH15.nullChosen.fixture", "null"); return; }
        bool shapeOwned = RuleCore.StructuredControlOwnsKeywordForTest(card, "rally");
        bool claimsNull = RuleCore.StructuredControlClaimsKeywordForTest(card, "rally", null);
        bool claimsWithTarget = foe != null && RuleCore.StructuredControlClaimsKeywordForTest(card, "rally", foe);
        bool fired = RuleCore.FireTriggerAtForTest(ctx, carrier, "rally", 0, 1, null); RuleCore.PumpActionQueues(ctx);
        bool ok = shapeOwned && !claimsNull && claimsWithTarget && OnlyCtl(0);
        Ok(ok, "EDGE.ASH15.ta30.withoutChosen:ownerDoesNotClaim.legacyPathUntouched.ctrlExecZero",
           "shapeOwned=" + shapeOwned + " claims(null)=" + claimsNull + " claims(foe)=" + claimsWithTarget + " fired=" + fired + " foe{" + Stats(foe) + "} " + Counters());
    }

    static void BoundaryAsh15Unstunnable(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "ASH15"); var ctx = Ctx(pool, 4783);
        var carrier = PlaceReady(ctx, 0, 1, card);
        var foe = PlaceReady(ctx, 1, 2, Body("B477_ASH15_UNSTUNNABLE_FOE", 4, 6, 20));
        if (carrier == null || foe == null) { Ok(false, "EDGE.ASH15.unstunnable.fixture", "null"); return; }
        foe.AddKeyword("unstunnable", 1);
        bool fired = RuleCore.FireTriggerAtForTest(ctx, carrier, "rally", 0, 1, foe); RuleCore.PumpActionQueues(ctx);
        bool ok = OnlyCtl(1) && KwRaw(foe, "unstunnable") == 1 && !foe.IsStunned && KwRaw(foe, "stun") == 0 && foe.Health == 20 && foe.StunnedAtStartOfTurn == false;
        Ok(ok, "EDGE.ASH15.unstunnable250.immune:noTrait100.noStateChange", "fired=" + fired + " foe{" + Stats(foe) + "} " + Counters());
    }

    static void BoundaryAsh15Repeat(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "ASH15"); var ctx = Ctx(pool, 4784);
        var carrier = PlaceReady(ctx, 0, 1, card);
        var foe = PlaceReady(ctx, 1, 2, Body("B477_ASH15_REPEAT_FOE", 4, 6, 20));
        if (carrier == null || foe == null) { Ok(false, "EDGE.ASH15.repeat.fixture", "null"); return; }
        bool f1 = RuleCore.FireTriggerAtForTest(ctx, carrier, "rally", 0, 1, foe); RuleCore.PumpActionQueues(ctx);
        int raw1 = KwRaw(foe, "stun"); bool st1 = foe.IsStunned;
        bool f2 = RuleCore.FireTriggerAtForTest(ctx, carrier, "rally", 0, 1, foe); RuleCore.PumpActionQueues(ctx);
        int raw2 = KwRaw(foe, "stun"); bool st2 = foe.IsStunned;
        bool ok = f1 && f2 && raw1 == 1 && st1 && raw2 == 1 && st2 && foe.Health == 20 && OnlyCtl(2);
        Ok(ok, "EDGE.ASH15.repeatedStun.sameSourceTwice:AddTraitSilentlySameIdDoesNotStack.oneLayerRemains.bothCallsExecute",
           "f1=" + f1 + " raw1=" + raw1 + " f2=" + f2 + " raw2=" + raw2 + " stillStunned=" + st2 + " " + Counters());
    }

    static void BoundaryUm21Variants(List<CardDef> pool)
    {
        // ① 唯一合格者 = 敌方督军（includeHero=1，督军可被晕）
        ResetCounters();
        var card = Get(pool, "UM21"); var ctx = Ctx(pool, 4785); var os = ctx.Players[1];
        var carrier = PlaceReady(ctx, 0, 1, card);
        var onlyStunnedMinion = PlaceReady(ctx, 1, 2, Body("B477_UM21_PRE_STUNNED", 2, 2, 10)); onlyStunnedMinion.AddKeyword(KeywordTable.Stun, 1);
        bool f1 = RuleCore.FireTriggerAtForTest(ctx, carrier, "codex", 0, 1, null); RuleCore.PumpActionQueues(ctx);
        bool wStunned = os.Warlord.IsStunned && KwRaw(os.Warlord, "stun") == 1 && os.Warlord.StunnedAtStartOfTurn == false;
        bool minionStillOne = KwRaw(onlyStunnedMinion, "stun") == 1;
        Ok(f1 && OnlyCtl(1) && wStunned && minionStillOne, "EDGE.UM21.warlordIsEligibleEnemy(includeHero1):soleEligibleEnemyWarlordGetsStunned",
           "f1=" + f1 + " warlord{" + Stats(os.Warlord) + "} preStunnedMinionRaw=" + KwRaw(onlyStunnedMinion, "stun") + " " + Counters());

        // ② 多个合格者：恰新增 1 个（maxTargets=1 随机；不冒充固定次序）
        ResetCounters();
        ctx = Ctx(pool, 4786); os = ctx.Players[1];
        carrier = PlaceReady(ctx, 0, 1, card);
        var e1 = PlaceReady(ctx, 1, 2, Body("B477_UM21_RAND_A", 3, 3, 10));
        var e2 = PlaceReady(ctx, 1, 3, Body("B477_UM21_RAND_B", 4, 4, 10));
        bool f2 = RuleCore.FireTriggerAtForTest(ctx, carrier, "codex", 0, 1, null); RuleCore.PumpActionQueues(ctx);
        int hits = (e1.IsStunned ? 1 : 0) + (e2.IsStunned ? 1 : 0) + (os.Warlord.IsStunned ? 1 : 0);
        bool noStack = KwRaw(e1, "stun") <= 1 && KwRaw(e2, "stun") <= 1 && KwRaw(os.Warlord, "stun") <= 1;
        Ok(f2 && OnlyCtl(1) && hits == 1 && noStack, "EDGE.UM21.threeEligibleEnemies.maxTargets1.randomPicksExactlyOne",
           "f2=" + f2 + " hits=" + hits + " e1=" + KwRaw(e1, "stun") + " e2=" + KwRaw(e2, "stun") + " foeW=" + KwRaw(os.Warlord, "stun") + " " + Counters());

        // ③ 全部敌人不满足（都已晕）⇒ 空池，不施加
        ResetCounters();
        ctx = Ctx(pool, 4787); os = ctx.Players[1];
        carrier = PlaceReady(ctx, 0, 1, card);
        var s1 = PlaceReady(ctx, 1, 2, Body("B477_UM21_ALL_STUN_A", 3, 3, 10));
        var s2 = PlaceReady(ctx, 1, 3, Body("B477_UM21_ALL_STUN_B", 4, 4, 10));
        s1.AddKeyword(KeywordTable.Stun, 1); s2.AddKeyword(KeywordTable.Stun, 1); os.Warlord.AddKeyword(KeywordTable.Stun, 1);
        bool f3 = RuleCore.FireTriggerAtForTest(ctx, carrier, "codex", 0, 1, null); RuleCore.PumpActionQueues(ctx);
        bool ok3 = OnlyCtl(1) && KwRaw(s1, "stun") == 1 && KwRaw(s2, "stun") == 1 && KwRaw(os.Warlord, "stun") == 1 && s1.Health == 10 && s2.Health == 10;
        Ok(ok3, "EDGE.UM21.excludeTraitStun:allEnemiesAlreadyStunned.emptyPoolNoChange", "f3=" + f3 + " s1=" + KwRaw(s1, "stun") + " s2=" + KwRaw(s2, "stun") + " foeW=" + KwRaw(os.Warlord, "stun") + " " + Counters());
    }

    static void BoundaryDa67Variants(List<CardDef> pool)
    {
        // ① 候选排除：己方随从 / 敌方残骸 / 敌方督军都不是合法目标；多个合格敌方随从恰随机毁 1 个
        ResetCounters();
        var card = Get(pool, "DA67"); var ctx = Ctx(pool, 4791); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var carrier = PlaceReady(ctx, 0, 1, card);
        var ally = PlaceReady(ctx, 0, 2, Body("B477_DA67_EX_ALLY", 4, 2, 20));
        var a = PlaceReady(ctx, 1, 2, Body("B477_DA67_EX_ENEMY_A", 3, 3, 20));
        var b = PlaceReady(ctx, 1, 3, Body("B477_DA67_EX_ENEMY_B", 5, 4, 20));
        var rem = PlaceReady(ctx, 1, 5, Body("B477_DA67_EX_ENEMY_REMNANT", 1, 0, 1)); rem.IsRemnant = true;
        bool f1 = RuleCore.FireTriggerAtForTest(ctx, carrier, "teleport", 0, 1, null); RuleCore.PumpActionQueues(ctx);
        int deadAmong = (!BoardHas(ctx, 1, a) ? 1 : 0) + (!BoardHas(ctx, 1, b) ? 1 : 0);
        bool ok1 = f1 && OnlyCtl(1) && deadAmong == 1 && BoardHas(ctx, 0, ally) && ally.IsAlive && BoardHas(ctx, 1, rem) && rem.IsRemnant && os.Warlord.IsAlive && BoardHas(ctx, 1, os.Warlord) && carrier.IsAlive;
        Ok(ok1, "EDGE.DA67.ta10.enemyMinionsOnly:twoEligibleRandomExactlyOne.friendlyRemnantWarlordExcluded",
           "f1=" + f1 + " deadAmong=" + deadAmong + " ally=" + BoardHas(ctx, 0, ally) + " remnant=" + BoardHas(ctx, 1, rem) + " foeW=" + os.Warlord.IsAlive + " " + Counters());

        // ② 唯一合格带 invulnerable：会被随机选中，但 ca110 DestroyUnit 循环内 Has(invulnerable) 跳过 ⇒ 存活
        ResetCounters();
        ctx = Ctx(pool, 4792); ps = ctx.Players[0]; os = ctx.Players[1];
        carrier = PlaceReady(ctx, 0, 1, card);
        var inv = PlaceReady(ctx, 1, 2, Body("B477_DA67_INVULNERABLE_ENEMY", 4, 3, 12, 2)); inv.AddKeyword(ConditionEval.Invulnerable, 1);
        bool f2 = RuleCore.FireTriggerAtForTest(ctx, carrier, "teleport", 0, 1, null); RuleCore.PumpActionQueues(ctx);
        bool ok2 = f2 && OnlyCtl(1) && BoardHas(ctx, 1, inv) && inv.IsAlive && inv.Health == 12 && inv.Armor == 2 && KwRaw(inv, "invulnerable") == 1 && !HasInst(os.Discard, inv.Instance);
        Ok(ok2, "EDGE.DA67.invulnerableTargetSelectedThenDestroySkipped:survivesUntouched(noDamageNoArmourLoss)",
           "f2=" + f2 + " inv{" + Stats(inv) + "} armour=" + inv.Armor + " " + Counters());

        // ③ 敌方无随从（只有督军）：includeHero=0 ⇒ 0 目标，督军不可被毁
        ResetCounters();
        ctx = Ctx(pool, 4793); ps = ctx.Players[0]; os = ctx.Players[1];
        carrier = PlaceReady(ctx, 0, 1, card);
        bool f3 = RuleCore.FireTriggerAtForTest(ctx, carrier, "teleport", 0, 1, null); RuleCore.PumpActionQueues(ctx);
        bool ok3 = f3 && OnlyCtl(1) && os.Warlord.IsAlive && BoardHas(ctx, 1, os.Warlord) && os.Warlord.Health == 30 && carrier.IsAlive;
        Ok(ok3, "EDGE.DA67.enemyHasOnlyWarlord.includeHero0:noTarget.warlordUntouched", "f3=" + f3 + " foeW{" + Stats(os.Warlord) + "} " + Counters());
    }

    static void BoundaryGof47Remnant(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "GOF47"); var ctx = Ctx(pool, 4794); var ps = ctx.Players[0];
        var carrierLike = PlaceReady(ctx, 0, 1, Body("B477_GOF47_REMNANT_CAPABLE", 3, 2, 5));
        if (carrierLike == null) { Ok(false, "EDGE.GOF47.remnantTransform.fixture", "null"); return; }
        carrierLike.AddKeyword(KeywordTable.Remnant, 1); // 印刷/当前 trait：被摧毁时不进墓地而是原位翻残骸（HasToTransformIntoRemnant）
        var inst = ctx.NewInstance(card); ps.Hand.Add(inst);
        int code = RuleCore.PlayCard(ctx, 0, 0, -1, null); RuleCore.PumpActionQueues(ctx);
        var occ = ctx.Players[0].Board[1];
        bool transformed = occ != null && occ.IsRemnant && !ReferenceEquals(occ, carrierLike);
        bool ok = code == RuleCodes.OK && OnlyCtl(1) && transformed && !HasInst(ps.Discard, carrierLike.Instance);
        Ok(ok, "EDGE.GOF47.destroyNonRemnantWithRemnantTrait:transformsIntoRemnantInPlace(notCemetery)",
           "code=" + code + " occ=" + (occ == null ? "null" : ("IsRemnant=" + occ.IsRemnant + " name=" + occ.Name)) + " oldInDiscard=" + HasInst(ps.Discard, carrierLike.Instance) + " " + Counters());
    }

    static void BoundaryAsh13HandFull(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "ASH13"); var ctx = Ctx(pool, 4795); var ps = ctx.Players[0];
        var ash = PlaceReady(ctx, 0, 3, card);   // 左翼贴督军的合法连续格（与正例同口径，避免有洞夹具）
        if (ash == null || card == null) { Ok(false, "EDGE.ASH13.handFull.fixture", "null"); return; }
        int limit = ctx.Vars.handLimit;
        for (int i = 0; i < limit; i++) ps.Hand.Add(ctx.NewInstance(Body("B477_ASH13_FILLER_" + i, 1, 1, 1)));
        var fill0 = ps.Hand[0]; var fillLast = ps.Hand[limit - 1];
        var inst = ash.Instance;
        bool fired = RuleCore.FireTriggerAtForTest(ctx, ash, "strike", 0, 3, null); RuleCore.PumpActionQueues(ctx);
        bool boardGone = !BoardHas(ctx, 0, ash) && ctx.Players[0].Board[3] == null;
        bool handStillFull = ps.Hand.Count == limit && ReferenceEquals(ps.Hand[0], fill0) && ReferenceEquals(ps.Hand[limit - 1], fillLast) && !HasInst(ps.Hand, inst);
        bool toDiscard = HasInst(ps.Discard, inst);
        bool ok = fired && OnlyCtl(1) && boardGone && handStillFull && toDiscard;
        Ok(ok, "EDGE.ASH13.recall.ownerHandFull:instanceGoesToDiscard.handUnchanged.boardSlotRemoved",
           "fired=" + fired + " limit=" + limit + " hand=" + ps.Hand.Count + " boardGone=" + boardGone + " inDiscard=" + toDiscard + " " + Counters());
    }

    // ==========================================================================================
    //  负例：SAU39 + 单行带闸/夹外族近邻不被认领
    // ==========================================================================================
    static void SectionNegatives(List<CardDef> pool)
    {
        ResetCounters();
        string[] notOwned = { "SAU39", "BL50", "SAU17", "EC2", "GSC25", "GOF78", "GOF65", "TL17", "TL11", "GOF30", "SOR48" };
        foreach (string id in notOwned)
        {
            var c = Get(pool, id);
            bool owns = c != null && RuleCore.StructuredControlOwnsCardForTest(c);
            bool tac = c != null && RuleCore.StructuredControlOwnsTacticForTest(c);
            bool kw = c != null && (RuleCore.StructuredControlOwnsKeywordForTest(c, "rally") || RuleCore.StructuredControlOwnsKeywordForTest(c, "strike") || RuleCore.StructuredControlOwnsKeywordForTest(c, "codex") || RuleCore.StructuredControlOwnsKeywordForTest(c, "teleport"));
            Ok(c != null && !owns && !tac && !kw, "NEG." + id + ".notOwnedByControl",
               "id=" + id + " card=" + (c != null) + " ownsCard=" + owns + " ownsTactic=" + tac + " ownsAnyKw=" + kw + " ctlExec=" + CtrlExec);
        }
        Ok(CtrlExec == 0 && OthersZero(), "NEG.queriesDoNotExecute", Counters());
    }

    // ==========================================================================================
    //  回归：旁邻既有 owner 不被抢、外层包装不截断旧链
    // ==========================================================================================
    static void RegressionEarlierOwners(List<CardDef> pool)
    {
        // ① W4 ManaHandBuff 战术（AM46 High Command，refill）：真 PlayCard 经 Control 外层 → 转回 ManaHand owner
        ResetCounters();
        var am46 = Get(pool, "AM46"); var ctx = Ctx(pool, 4801); var ps = ctx.Players[0];
        var i46 = ctx.NewInstance(am46); ps.Hand.Add(i46);
        int code46 = RuleCore.PlayCard(ctx, 0, 0, -1, null); RuleCore.PumpActionQueues(ctx);
        Ok(am46 != null && code46 == RuleCodes.OK && MhbExec == 1 && CtrlExec == 0 && !ps.Hand.Contains(i46), "REG.AM46.tactic.stillOwnedByManaHandBuff.control0",
           "code=" + code46 + " " + Counters());

        // ② W2 TraitBuff 战术（AM41 Move! Move! Move!）：真 PlayCard 经 Control→ManaHand→TraitBuff
        ResetCounters();
        var am41 = Get(pool, "AM41"); ctx = Ctx(pool, 4802); ps = ctx.Players[0];
        var i41 = ctx.NewInstance(am41); ps.Hand.Add(i41);
        var inf = PlaceReady(ctx, 0, 2, KeywordBody("B477_REG_AM41_INFANTRY", 5, 4, 4, 8));
        int code41 = RuleCore.PlayCard(ctx, 0, 0, -1, null); RuleCore.PumpActionQueues(ctx);
        bool flank = inf != null && inf.Has("flank");
        Ok(am41 != null && code41 == RuleCodes.OK && TraitExec == 1 && CtrlExec == 0 && flank, "REG.AM41.tactic.stillOwnedByTraitBuff.control0.flankApplied",
           "code=" + code41 + " flank=" + flank + " " + Counters());

        // ③ W2 TraitBuff 关键词（TAU35 Longstrike rally）：真 FireTriggerAt 经 Control 关键词分支 → TraitBuff
        ResetCounters();
        var tau35 = Get(pool, "TAU35"); ctx = Ctx(pool, 4803);
        var carrier = PlaceReady(ctx, 0, 1, tau35);
        var foe = PlaceReady(ctx, 1, 2, Body("B477_REG_TAU35_ENEMY", 3, 3, 20));
        bool fired = carrier != null && foe != null && RuleCore.FireTriggerAtForTest(ctx, carrier, "rally", 0, 1, foe); RuleCore.PumpActionQueues(ctx);
        bool marker = foe != null && foe.Has("markerlight") && KwRaw(foe, "markerlight") == 3;
        Ok(fired && marker && TraitExec == 1 && CtrlExec == 0, "REG.TAU35.rally.stillOwnedByTraitBuff.markerlight3.control0",
           "fired=" + fired + " markerlight=" + KwRaw(foe, "markerlight") + " " + Counters());

        // ④ 静态归属：W3 ActiveDamage（AM5 duty）与 W4 ManaHandBuff（DA4 rally）仍是原 owner，不被 Control 抢
        var am5 = Get(pool, "AM5"); var da4 = Get(pool, "DA4");
        bool aOwn = am5 != null && RuleCore.StructuredActiveDamageOwnsKeywordForTest(am5, "duty") && !RuleCore.StructuredControlOwnsKeywordForTest(am5, "duty");
        bool mOwn = da4 != null && RuleCore.StructuredManaHandBuffOwnsKeywordForTest(da4, "rally") && !RuleCore.StructuredControlOwnsKeywordForTest(da4, "rally");
        Ok(aOwn && mOwn && CtrlExec == 0, "REG.disjointOwnership.AM5duty->ActiveDamage.DA4rally->ManaHandBuff.notControl",
           "AM5.duty->Active=" + aOwn + " DA4.rally->MHB=" + mOwn + " " + Counters());
    }

    // ==========================================================================================
    //  漂移：只改内存 truth 副本；每次 finally 还原原文
    // ==========================================================================================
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
        // 必须唯一命中（避免误改同卡其它字段）
        int k2 = json.IndexOf(find, k + 1, end - (k + 1), StringComparison.Ordinal);
        if (k2 >= 0) return null;
        return json.Substring(0, k) + replace + json.Substring(k + find.Length);
    }
    static bool DriftRejected(List<CardDef> pool, string original, string id, string find, string replace, string label, out string detail)
    {
        detail = "";
        string mutated = ReplaceInCard(original, id, find, replace);
        if (string.IsNullOrEmpty(mutated) || mutated == original) { detail = "fixture mutation not found/not unique: " + find; return false; }
        try
        {
            bool installed = CardAbilitiesTruth.InstallFromJson(mutated);
            var card = Get(pool, id);
            bool owned = card != null && RuleCore.StructuredControlOwnsCardForTest(card);
            bool kw = card != null && (RuleCore.StructuredControlOwnsKeywordForTest(card, "rally") || RuleCore.StructuredControlOwnsKeywordForTest(card, "strike") || RuleCore.StructuredControlOwnsKeywordForTest(card, "codex") || RuleCore.StructuredControlOwnsKeywordForTest(card, "teleport"));
            bool body = card != null && RuleCore.StructuredControlOwnsTacticBodyForTest(card, null);
            detail = "installed=" + installed + " ownedCard=" + owned + " ownsAnyKw=" + kw + " ownsTacticBody=" + body + " label=" + label;
            return installed && card != null && !owned && !kw && !body;
        }
        finally { CardAbilitiesTruth.InstallFromJson(original); }
    }
    static void SectionDrift(List<CardDef> pool, string original)
    {
        string d;
        // ASH15（raw: "abilities":[{"trigger":0,"logic":[{"chosenAbility":130,"targetCriteria":{"targetsAffected":30}}]}])
        Ok(DriftRejected(pool, original, "ASH15", "\"chosenAbility\":130,\"targetCriteria\":{\"targetsAffected\":30}", "\"chosenAbility\":110,\"targetCriteria\":{\"targetsAffected\":30}", "ca130->110", out d), "DRIFT.ASH15.ca.change.notOwned", d);
        Ok(DriftRejected(pool, original, "ASH15", "\"chosenAbility\":130,\"targetCriteria\":{\"targetsAffected\":30}", "\"chosenAbility\":130,\"targetCriteria\":{\"targetsAffected\":20}", "ta30->20", out d), "DRIFT.ASH15.ta.change.notOwned", d);
        Ok(DriftRejected(pool, original, "ASH15", "\"chosenAbility\":130,\"targetCriteria\":{\"targetsAffected\":30}", "\"chosenAbility\":130,\"buff\":{\"buffType\":3,\"trait\":460},\"targetCriteria\":{\"targetsAffected\":30}", "add sibling buff", out d), "DRIFT.ASH15.siblingBuff.notOwned", d);
        Ok(DriftRejected(pool, original, "ASH15", "\"abilities\":[{\"trigger\":0,\"logic\":[{\"chosenAbility\":130,\"targetCriteria\":{\"targetsAffected\":30}}]}", "\"abilities\":[{\"trigger\":145,\"logic\":[{\"chosenAbility\":130,\"targetCriteria\":{\"targetsAffected\":30}}]}", "trigger0->145", out d), "DRIFT.ASH15.trigger.change.notOwned", d);
        // DA35
        Ok(DriftRejected(pool, original, "DA35", "\"chosenAbility\":130,\"targetCriteria\":{\"targetsAffected\":30}", "\"chosenAbility\":130,\"targetCriteria\":{\"targetsAffected\":30,\"includeHero\":1}", "add includeHero", out d), "DRIFT.DA35.criteria.addIncludeHero.notOwned", d);
        Ok(DriftRejected(pool, original, "DA35", "\"chosenAbility\":130,\"targetCriteria\":{\"targetsAffected\":30}", "\"chosenAbility\":130,\"damage\":{\"minDamage\":1,\"maxDamage\":1,\"damageType\":0,\"valueOptions\":0},\"targetCriteria\":{\"targetsAffected\":30}", "add sibling damage", out d), "DRIFT.DA35.siblingDamage.notOwned", d);
        // UM21
        Ok(DriftRejected(pool, original, "UM21", "\"traitsFilter\":100", "\"traitsFilter\":310", "traitsFilter100->310", out d), "DRIFT.UM21.traitsFilter.change.notOwned", d);
        Ok(DriftRejected(pool, original, "UM21", "\"excludeCondition\":1,\"maxTargets\":1", "\"excludeCondition\":0,\"maxTargets\":1", "excludeCondition1->0", out d), "DRIFT.UM21.excludeCondition.off.notOwned", d);
        Ok(DriftRejected(pool, original, "UM21", "\"maxTargets\":1}}]}", "\"maxTargets\":2}}]}", "maxTargets1->2", out d), "DRIFT.UM21.maxTargets.change.notOwned", d);
        Ok(DriftRejected(pool, original, "UM21", "\"includeHero\":1,\"includeMinions\":1,\"traitsFilter\":100", "\"includeHero\":0,\"includeMinions\":1,\"traitsFilter\":100", "includeHero1->0", out d), "DRIFT.UM21.includeHero.off.notOwned", d);
        Ok(DriftRejected(pool, original, "UM21", "\"chosenAbility\":130", "\"chosenAbility\":110", "ca130->110", out d), "DRIFT.UM21.ca.change.notOwned", d);
        // DA67
        Ok(DriftRejected(pool, original, "DA67", "\"maxTargets\":1}}]}", "\"maxTargets\":0}}]}", "maxTargets1->0", out d), "DRIFT.DA67.maxTargets.off.notOwned", d);
        Ok(DriftRejected(pool, original, "DA67", "\"enemyUnits\":1,\"includeMinions\":1,\"maxTargets\":1", "\"enemyUnits\":1,\"includeMinions\":0,\"maxTargets\":1", "includeMinions1->0", out d), "DRIFT.DA67.includeMinions.off.notOwned", d);
        Ok(DriftRejected(pool, original, "DA67", "\"abilities\":[{\"trigger\":690,", "\"abilities\":[{\"trigger\":0,", "trigger690->0", out d), "DRIFT.DA67.trigger.change.notOwned", d);
        // GOF40
        Ok(DriftRejected(pool, original, "GOF40", "\"chosenArmy\":20", "\"chosenArmy\":10", "chosenArmy20->10", out d), "DRIFT.GOF40.chosenArmy.change.notOwned", d);
        Ok(DriftRejected(pool, original, "GOF40", "\"excludeTrait\":1,\"maxTargets\":1", "\"excludeTrait\":0,\"maxTargets\":1", "excludeTrait1->0", out d), "DRIFT.GOF40.excludeTrait.off.notOwned", d);
        Ok(DriftRejected(pool, original, "GOF40", "\"traitsFilter\":310", "\"traitsFilter\":100", "traitsFilter310->100", out d), "DRIFT.GOF40.traitsFilter.change.notOwned", d);
        Ok(DriftRejected(pool, original, "GOF40", "\"chosenAbility\":110", "\"chosenAbility\":130", "ca110->130", out d), "DRIFT.GOF40.ca.change.notOwned", d);
        // GOF47
        Ok(DriftRejected(pool, original, "GOF47", "\"includeMinions\":1,\"includeRemnants\":1", "\"includeMinions\":1,\"includeRemnants\":0", "includeRemnants1->0", out d), "DRIFT.GOF47.includeRemnants.off.notOwned", d);
        Ok(DriftRejected(pool, original, "GOF47", "\"targetsAffected\":10,\"friendlyUnits\":1,\"enemyUnits\":1,\"includeMinions\":1,\"includeRemnants\":1", "\"targetsAffected\":10,\"friendlyUnits\":0,\"enemyUnits\":1,\"includeMinions\":1,\"includeRemnants\":1", "friendlyUnits1->0", out d), "DRIFT.GOF47.friendlyUnits.off.notOwned", d);
        Ok(DriftRejected(pool, original, "GOF47", "\"includeMinions\":1,\"includeRemnants\":1}", "\"includeMinions\":1,\"includeRemnants\":1,\"maxTargets\":1}", "add maxTargets1", out d), "DRIFT.GOF47.maxTargets.added.notOwned", d);
        Ok(DriftRejected(pool, original, "GOF47", "\"chosenAbility\":110", "\"chosenAbility\":130", "ca110->130", out d), "DRIFT.GOF47.ca.change.notOwned", d);
        // ASH13
        Ok(DriftRejected(pool, original, "ASH13", "\"chosenAbility\":140", "\"chosenAbility\":130", "ca140->130", out d), "DRIFT.ASH13.ca.change.notOwned", d);
        Ok(DriftRejected(pool, original, "ASH13", "\"chosenAbility\":140,\"targetCriteria\":{\"targetsAffected\":20}", "\"chosenAbility\":140,\"targetCriteria\":{\"targetsAffected\":30}", "ta20->30", out d), "DRIFT.ASH13.ta.change.notOwned", d);
        Ok(DriftRejected(pool, original, "ASH13", "\"chosenAbility\":140,\"targetCriteria\":", "\"chosenAbility\":140,\"chanceOfHappening\":1,\"targetCriteria\":", "add chance1", out d), "DRIFT.ASH13.chance.added.notOwned", d);
        Ok(DriftRejected(pool, original, "ASH13", "\"chosenAbility\":140,\"targetCriteria\":", "\"chosenAbility\":140,\"damage\":{\"minDamage\":2,\"maxDamage\":2,\"damageType\":0,\"valueOptions\":0},\"targetCriteria\":", "add sibling damage", out d), "DRIFT.ASH13.siblingDamage.notOwned", d);

        // 还原后 7 行重新全部 owned
        bool all = true; string miss = "";
        foreach (var e in Expected) { var c = Get(pool, e[0]); if (c == null || !RuleCore.StructuredControlOwnsCardForTest(c)) { all = false; miss += e[0] + ","; } }
        Ok(all, "DRIFT.restored.all7RowsOwnedAgain", "missing=" + miss);

        // 漂移态真入口回落旧路：ASH15 ca 130→110（关键字仍是 rally，旧正文 "Rally: Stun an enemy" 仍可走旧路；本 owner 不认领、不计数）
        ResetCounters();
        string mutated = ReplaceInCard(original, "ASH15", "\"chosenAbility\":130,\"targetCriteria\":{\"targetsAffected\":30}", "\"chosenAbility\":110,\"targetCriteria\":{\"targetsAffected\":30}");
        if (string.IsNullOrEmpty(mutated) || mutated == original) { Ok(false, "DRIFT.ASH15.fallback.fixture", "mutation not found"); return; }
        try
        {
            bool installed = CardAbilitiesTruth.InstallFromJson(mutated);
            var def = Get(pool, "ASH15");
            var ctx = Ctx(pool, 4809);
            var carrier = PlaceReady(ctx, 0, 1, def);
            var foe = PlaceReady(ctx, 1, 2, Body("B477_DRIFT_ASH15_FOE", 4, 6, 20));
            bool owned = def != null && RuleCore.StructuredControlOwnsKeywordForTest(def, "rally");
            bool fired = carrier != null && foe != null && RuleCore.FireTriggerAtForTest(ctx, carrier, "rally", 0, 1, foe); RuleCore.PumpActionQueues(ctx);
            Ok(installed && !owned && CtrlExec == 0 && OthersZero(), "DRIFT.ASH15.fallback.realRally.oldPath.controlExecZero",
               "installed=" + installed + " owned=" + owned + " fired=" + fired + " foe{" + Stats(foe) + "} " + Counters());
        }
        finally { CardAbilitiesTruth.InstallFromJson(original); }
    }

    // ==========================================================================================
    //  Run
    // ==========================================================================================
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
            ResetCounters();

            Try(delegate { SectionData(pool); }, "DATA");
            Try(delegate { PosStunTa30Key(pool, "ASH15", false, 4771); }, "POS_ASH15");
            Try(delegate { PosStunTa30Key(pool, "DA35", true, 4772); }, "POS_DA35");
            Try(delegate { PosUm21(pool); }, "POS_UM21");
            Try(delegate { PosDa67(pool); }, "POS_DA67");
            Try(delegate { PosGof40(pool); }, "POS_GOF40");
            Try(delegate { PosGof47(pool); }, "POS_GOF47");
            Try(delegate { PosAsh13(pool); }, "POS_ASH13");
            Try(delegate { BoundaryAsh15Lifecycle(pool); }, "EDGE_ASH15_LIFECYCLE");
            Try(delegate { BoundaryAsh15NullChosen(pool); }, "EDGE_ASH15_NULL");
            Try(delegate { BoundaryAsh15Unstunnable(pool); }, "EDGE_ASH15_UNSTUNNABLE");
            Try(delegate { BoundaryAsh15Repeat(pool); }, "EDGE_ASH15_REPEAT");
            Try(delegate { BoundaryUm21Variants(pool); }, "EDGE_UM21");
            Try(delegate { BoundaryDa67Variants(pool); }, "EDGE_DA67");
            Try(delegate { BoundaryGof47Remnant(pool); }, "EDGE_GOF47_REMNANT");
            Try(delegate { BoundaryAsh13HandFull(pool); }, "EDGE_ASH13_HANDFULL");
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
            foreach (var e in Expected) if (!Covered.Contains(e[0])) { missing++; Debug.LogError(Tag + " GAP " + e[0] + " | 真实入口正例未走到"); }
            Gap = missing;
            ResetCounters();
            Debug.Log(Tag + " TOTAL pass=" + Pass + " fail=" + Fail + " gap=" + Gap);
        }
    }
}
