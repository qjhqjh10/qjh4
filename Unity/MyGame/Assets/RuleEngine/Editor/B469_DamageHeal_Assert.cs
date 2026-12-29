// B469_DamageHeal_Assert.cs — 会话 469 · B02「伤害与治疗族」第一批（波 1）Editor 断言
//
// 覆盖：Core/StructuredAbility_DamageHeal.cs 的 21 行 / 21 卡结构化直派（固定等值 · 不掷骰 · 目标确定）。
//   · DATA：21 张真池卡逐张 owner 只对自己那条关键词/触发号（战术：关键词/数值触发一路都不拥有）；
//           第一代白名单 15 例的 owner 判据**不归本表**；非本表形状（volatile / 随机多目标 / 条件筛）不被接管。
//   · 正例：全部走真实生产入口（不直调内部执行器）——
//       Rally(0)   RuleCore.PlayCard(单位，从手牌，带 chosen) → FireTriggerOnBoard(Rally) → 结构化 → Hurt
//       Slay(120)  RuleCore.PlayCard → MakeReady → RuleCore.DeclareAttack 击杀 → TryCreditKill → FireTriggerAt(Slay)
//       Strike(580)RuleCore.PlayCard → MakeReady → RuleCore.DeclareAttack（未被反击致死）→ ResolveUnitAttacked → Strike → HealUnit(自己)
//       Codex(145) 真池 Codex 单位从手牌真 PlayCard 入场（余 4 能）→ 能量调到 1 再真打 1 费 BL1 → 能量归零 → CheckCodex → FireTriggerAt(Codex)
//       战术/防御  RuleCore.PlayCard(手牌战术, slot -1, chosen) → PlayTacticCore → PlayTacticBodyDeferred → 结构化分支
//   · 单 owner：每例断言 StructuredDamageHealExecutionsForTest（真实执行恰 1 次）且旧第一代计数 StructuredPilotExecutionsForTest == 0；
//               AM10 回归例反过来（pilot=1 / DH=0）。若旧路也跑一次 ⇒ 生命读数翻倍 / 计数 ≠1 ⇒ 红。
//   · 负例：AM10 仍归 pilot；UM32（回 2 能量）战术不被 B02 钩子抢；Rally 点定伤害无 chosen → 0 伤害；
//           Slay 非致命 → 不触发、敌方督军不掉血；致死后过量伤害不转移（敌方督军不变）。
//   · 边界：治疗封顶（TL28 缺 2 治 4 → 只回到上限；AM70 治 2）、AoE 含/不含督军按 truth criteria。
//
// 夹具（如实）：内存 Editor 对局（同 B466 形态）；陪练白板 PreyCard 只当靶子/友方，被验的 21 张与 BL1(Chaos Spawn，1 费无触发)/UM32 均真池真卡。
//   🔴 督军基线（r1 Unity 实跑读数，日志 B469_DamageHeal_r1.log）：本夹具在 NewBattle 后 **己方(seat0) 督军 34 血 / 敌方(seat1) 30 血**
//      （引擎当前初始参数，不是本批规则效果；首轮断言误写死 30 ⇒ 22 条「未受伤」类断言因 ownW=34 假红，
//       实际伤害/治疗量全部符合：34-1=33、34-7=27、30-1=29、30-7=23、敌方 30-3=27/30-1=29）。
//      ⇒ 所有断言改为**每例开局实测基线 w0/w1 + 相对量**（不写死数值基线；仍逐项断言 ±amount / 不变）。
//   为使刚打出的单位能攻击，MakeReady 只清 Exhausted/CannotAttackThisTurn/SummonSickness 三格；Codex 例为布置触发前提，把能量调到 1。
//   全部被验单位一律从手牌真 PlayCard（Codex 单位也一样；只在第二张牌之前把能量调到 1 以制造原版「花光能量」触发前提）。
// 本代理只跑 Roslyn 类型检查（运行时 0 / 编辑器 0），**未运行 Unity/Player**；以主对话 Unity batchmode 实跑日志为准。
// 独立运行：Unity -batchmode -projectPath d:/4/Unity/MyGame -executeMethod B469_DamageHeal_Assert.Run -quit -logFile <日志>
using System;
using System.Collections.Generic;
using System.Linq;
using RuleEngine;
using UnityEngine;

public static class B469_DamageHeal_Assert
{
    const string Tag = "[B469DH]";

    public static int Pass { get; private set; }
    public static int Fail { get; private set; }
    /// <summary>21 行里没有走到本文件「真实入口正例」的行数（正常应为 0）。</summary>
    public static int Gap { get; private set; }

    static readonly HashSet<string> Covered = new HashSet<string>(StringComparer.Ordinal);

    // id, lane("kw"/"tactic"), keyword, trigger, ca, amount
    static readonly string[][] Matrix =
    {
        new[] { "6e4f9040e8cc59641a32f29e33ea4cbc", "kw",     "strike", "580", "20", "3"  },
        new[] { "AM70",  "kw",     "rally",  "0",   "20", "2"  },
        new[] { "AM71",  "kw",     "slay",   "120", "10", "3"  },
        new[] { "BL14",  "kw",     "strike", "580", "20", "2"  },
        new[] { "BL68",  "kw",     "rally",  "0",   "10", "1"  },
        new[] { "BL70",  "kw",     "rally",  "0",   "10", "4"  },
        new[] { "EC11",  "kw",     "slay",   "120", "10", "2"  },
        new[] { "SAU65", "kw",     "rally",  "0",   "10", "3"  },
        new[] { "TAU33", "kw",     "rally",  "0",   "10", "2"  },
        new[] { "TAU69", "kw",     "rally",  "0",   "10", "2"  },
        new[] { "TL22",  "kw",     "rally",  "0",   "10", "3"  },
        new[] { "TL28",  "kw",     "strike", "580", "20", "4"  },
        new[] { "UM23",  "kw",     "codex",  "145", "20", "3"  },
        new[] { "UM24",  "kw",     "codex",  "145", "10", "3"  },
        new[] { "UM71",  "kw",     "codex",  "145", "10", "1"  },
        new[] { "AM57",  "tactic", "",       "0",   "10", "10" },
        new[] { "EC43",  "tactic", "",       "0",   "10", "1"  },
        new[] { "EC53",  "tactic", "",       "0",   "10", "7"  },
        new[] { "TAU44", "tactic", "",       "0",   "10", "3"  },
        new[] { "TAU54", "tactic", "",       "0",   "10", "5"  },
        new[] { "UM38",  "tactic", "",       "0",   "10", "2"  },
    };
    static readonly string[] AllKeywords = { "rally", "strike", "slay", "codex", "artifice", "backlash", "regiment", "mob" };
    static readonly int[] AllTriggers = { 0, 80, 120, 145, 301, 580 };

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
    //  夹具（与 B466_StructuredRealEvents_Assert 同形；只造内存对局，不写盘）
    // ==================================================================
    static CardDef Get(List<CardDef> pool, string id)
    {
        if (pool == null) return null;
        for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].Id == id) return pool[i];
        return null;
    }

    static BattleContext Ctx(List<CardDef> pool, int seed = 0)
    {
        var d0 = new List<CardDef> { new CardDef("B469_HERO0", "Hero0", "hero", "", null, "Test", 0, 2, 30, 0) };
        var d1 = new List<CardDef> { new CardDef("B469_HERO1", "Hero1", "hero", "", null, "Test", 0, 2, 30, 0) };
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
    }

    static int DhExec { get { return RuleCore.StructuredDamageHealExecutionsForTest; } }
    static int PilotExec { get { return RuleCore.StructuredPilotExecutionsForTest; } }

    static int BoardCount(PlayerState ps, string id)
    {
        return ps.Board.Count(u => u != null && u.Card != null && u.Card.Id == id);
    }

    static bool OnBoardRef(PlayerState ps, UnitState u)
    {
        return u != null && ps.Board.Any(x => ReferenceEquals(x, u));
    }

    static UnitState OnBoardAt(PlayerState ps, int slot)
    {
        return ps != null && BoardSpec.IsValid(slot) ? ps.Board[slot] : null;
    }

    static int WarlordHp(BattleContext ctx, int p)
    {
        return ctx != null && ctx.Players[p] != null && ctx.Players[p].Warlord != null ? ctx.Players[p].Warlord.Health : -999;
    }

    static UnitState PlaceReady(BattleContext ctx, int p, int slot, CardDef card)
    {
        if (ctx == null || card == null || !BoardSpec.IsValid(slot) || ctx.Players[p].Board[slot] != null) return null;
        var u = new UnitState(ctx.NewInstance(card), false) { Exhausted = false };
        u.DeployedTurn = ctx.Turn;
        u.PlayOrder = ctx.TakePlayOrder();
        u.SetOwnerSeat(p);
        ctx.Players[p].Board[slot] = u;
        return u;
    }

    static void MakeReady(UnitState u)
    {
        if (u == null) return;
        u.Exhausted = false;
        u.CannotAttackThisTurn = false;
        u.SummonSickness = false;
    }

    static CardDef PreyCard(string id, int hp) { return new CardDef(id, id, "unit", "", "common", "Test", 1, 0, hp, 0); }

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
            Try(delegate { SectionRallyTargeted(pool); }, "RALLY_TARGET");
            Try(delegate { SectionRallyHeal(pool); }, "RALLY_HEAL");
            Try(delegate { SectionStrikeHeal(pool); }, "STRIKE_HEAL");
            Try(delegate { SectionSlay(pool); }, "SLAY");
            Try(delegate { SectionCodex(pool); }, "CODEX");
            Try(delegate { SectionTactics(pool); }, "TACTICS");
            Try(delegate { SectionNegatives(pool); }, "NEGATIVE");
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
                Debug.LogError(Tag + " GAP " + r[0] + " | 真实入口正例未走到");
            }
            Gap = missing;
            ResetCounters();
            Debug.Log(Tag + " TOTAL pass=" + Pass + " fail=" + Fail + " gap=" + Gap);
        }
    }

    // ==================================================================
    //  DATA：表 / 成员 / owner 判定 / 负例卡不被接管
    // ==================================================================
    static void SectionData(List<CardDef> pool)
    {
        Ok(RuleCore.StructuredDamageHealWhitelistCountForTest == Matrix.Length, "data.whitelist.count",
           "runtime=" + RuleCore.StructuredDamageHealWhitelistCountForTest + " matrix=" + Matrix.Length);
        var ids = RuleCore.StructuredDamageHealIdsForTest();
        bool sameSet = ids != null && ids.Length == Matrix.Length;
        if (sameSet)
            foreach (var r in Matrix) sameSet &= ids.Contains(r[0]);
        Ok(sameSet, "data.whitelist.idsMatchMatrix", "n=" + (ids == null ? -1 : ids.Length));

        foreach (var r in Matrix)
        {
            string id = r[0], lane = r[1], kw = r[2]; int trig = int.Parse(r[3]), ca = int.Parse(r[4]), amt = int.Parse(r[5]);
            var card = Get(pool, id);
            var t = CardAbilitiesTruth.Find(id);
            bool truthOk = false; string got = "missing";
            if (t != null && t.abilities != null && t.abilities.Length == 1 && t.abilities[0].logic != null && t.abilities[0].logic.Length == 1)
            {
                var a = t.abilities[0]; var lg = a.logic[0];
                truthOk = a.trigger == trig && lg.chosenAbility == ca && lg.playersAffected == 0 && lg.furtherMultiplier == 0;
                got = "trig=" + a.trigger + " ca=" + lg.chosenAbility + " pa=" + lg.playersAffected + " fm=" + lg.furtherMultiplier;
                if (ca == 10) truthOk &= lg.damage != null && lg.damage.minDamage == amt && lg.damage.maxDamage == amt && lg.damage.valueOptions == 0 && lg.damage.damageType == 0;
                else truthOk &= lg.heal != null && lg.heal.minValue == amt && lg.heal.maxValue == amt && lg.heal.valueOptions == 0;
                got += " amt=" + (ca == 10 ? (lg.damage != null ? lg.damage.minDamage : -1) : (lg.heal != null ? lg.heal.minValue : -1));
            }
            Ok(card != null && t != null && truthOk, "data.truth." + id, got);

            bool okKw = true, okTr = true, okTac = true, oldPilot = false;
            if (card != null)
            {
                foreach (var k in AllKeywords)
                {
                    okKw &= RuleCore.StructuredDamageHealOwnsKeywordForTest(card, k) == (lane == "kw" && string.Equals(k, kw, StringComparison.Ordinal));
                    oldPilot |= RuleCore.StructuredPilotOwnsKeywordForTest(card, k);
                }
                foreach (var n in AllTriggers)
                    okTr &= RuleCore.StructuredDamageHealOwnsTriggerForTest(card, n) == (lane == "kw" && n == trig);
                okTac = RuleCore.StructuredDamageHealOwnsTacticForTest(card) == (lane == "tactic");
            }
            Ok(okKw && okTr && okTac, "data.owner." + id + "." + lane + "." + trig, "keywordOnly=" + okKw + " triggerOnly=" + okTr + " tacticOnly=" + okTac);
            Ok(!oldPilot && !RuleCore.StructuredPilotOwnsTriggerForTest(card, trig), "data.oldPilot.disjoint." + id, "oldPilotKeyword=" + oldPilot);
        }

        // 形状闸负例：仍未接管的 B02 卡一张都不归 B02（仍旧路）。
        //   （SAU25/UM55/AM61/SAU6 已在后续波 2a 入表；BL15/GOF9 已在波 2b 入表；各自波断言里有对应正例。）
        //   AM53：type5 vo90 但带 sibling/多段（未入表）；SW30：traitsFilter=1260 hunt mark；UM79：conditionsFilter=244 有护甲；
        //   DA24：targetSelectMethod=1；GOF60：keywordFilter=10；SAU73：ta240 最低血。
        foreach (var id in new[] { "AM53", "SW30", "UM79", "DA24", "GOF60", "SAU73" })
        {
            var c = Get(pool, id);
            bool owned = false;
            if (c != null)
            {
                foreach (var k in AllKeywords) owned |= RuleCore.StructuredDamageHealOwnsKeywordForTest(c, k);
                foreach (var n in new[] { 0, 40, 80, 120, 145, 300, 560, 580 }) owned |= RuleCore.StructuredDamageHealOwnsTriggerForTest(c, n);
                owned |= RuleCore.StructuredDamageHealOwnsTacticForTest(c);
            }
            Ok(c != null && !owned, "gate.rejects." + id, "present=" + (c != null) + " owned=" + owned);
        }
    }

    // ==================================================================
    //  ① Rally(0) · 点定敌方目标伤害（真 PlayCard 带 chosen）
    // ==================================================================
    static void SectionRallyTargeted(List<CardDef> pool)
    {
        Try(delegate { RallyDamage(pool, "BL68", 4, 1); }, "BL68");
        Try(delegate { RallyDamage(pool, "BL70", 6, 4); }, "BL70");
        Try(delegate { RallyDamage(pool, "SAU65", 6, 3); }, "SAU65");
        Try(delegate { RallyDamage(pool, "TAU33", 7, 2); }, "TAU33");
        Try(delegate { RallyDamage(pool, "TAU69", 4, 2); }, "TAU69");
        Try(delegate { RallyDamage(pool, "TL22", 6, 3); }, "TL22");
    }

    static void RallyDamage(List<CardDef> pool, string id, int cost, int amount)
    {
        var card = Get(pool, id);
        ResetCounters();
        var ctx = Ctx(pool); var ps = ctx.Players[0]; var os = ctx.Players[1];
        int w0 = WarlordHp(ctx, 0), w1 = WarlordHp(ctx, 1);
        var prey = PlaceReady(ctx, 1, 3, PreyCard("B469_PREY_R_" + id, 20));
        var ally = PlaceReady(ctx, 0, 3, PreyCard("B469_ALLY_R_" + id, 6));
        ps.Hand.Add(ctx.NewInstance(card));
        int landed = -1;
        int code = RuleCore.PlayCard(ctx, 0, 0, 0, out landed, prey);
        RuleCore.PumpActionQueues(ctx);
        var carrier = OnBoardAt(ps, landed);
        Covered.Add(id);
        Ok(code == RuleCodes.OK && carrier != null && carrier.Card != null && carrier.Card.Id == id && ps.Energy == 10 - cost,
           id + ".rally.real.PlayCard.OK", "code=" + code + " landed=" + landed + " energy=" + ps.Energy + " want=" + (10 - cost));
        Ok(DhExec == 1 && PilotExec == 0, id + ".rally.structured.once", "dh=" + DhExec + " pilot=" + PilotExec);
        Ok(prey != null && prey.IsAlive && prey.Health == 20 - amount, id + ".rally.chosenEnemy.took." + amount,
           "preyHealth=" + (prey == null ? -99 : prey.Health) + " want=" + (20 - amount) + " alive=" + (prey != null && prey.IsAlive));
        Ok(ally != null && ally.IsAlive && ally.Health == 6 && WarlordHp(ctx, 0) == w0 && WarlordHp(ctx, 1) == w1,
           id + ".rally.bystanders.untouched", "ally=" + (ally == null ? -99 : ally.Health) + " ownW=" + WarlordHp(ctx, 0) + "/base" + w0 + " oppW=" + WarlordHp(ctx, 1) + "/base" + w1);
    }

    // ==================================================================
    //  ② Rally(0) · AM70 治疗点定友方（真 PlayCard 带 chosen）
    // ==================================================================
    static void SectionRallyHeal(List<CardDef> pool)
    {
        Try(delegate { RallyHealAM70(pool); }, "AM70");
    }

    static void RallyHealAM70(List<CardDef> pool)
    {
        var card = Get(pool, "AM70");
        ResetCounters();
        var ctx = Ctx(pool); var ps = ctx.Players[0]; var os = ctx.Players[1];
        int w0 = WarlordHp(ctx, 0), w1 = WarlordHp(ctx, 1);
        var ally = PlaceReady(ctx, 0, 3, PreyCard("B469_ALLY_AM70", 10));
        ally.Health = 7;   // 缺 3
        var other = PlaceReady(ctx, 0, 2, PreyCard("B469_OTHER_AM70", 10));
        other.Health = 5;  // 未被点定：不得被治
        ps.Hand.Add(ctx.NewInstance(card));
        int landed = -1;
        int code = RuleCore.PlayCard(ctx, 0, 0, 0, out landed, ally);
        RuleCore.PumpActionQueues(ctx);
        var carrier = OnBoardAt(ps, landed);
        Covered.Add("AM70");
        Ok(code == RuleCodes.OK && carrier != null && carrier.Card != null && carrier.Card.Id == "AM70" && ps.Energy == 6,
           "AM70.rally.real.PlayCard.OK", "code=" + code + " landed=" + landed + " energy=" + ps.Energy);
        Ok(DhExec == 1 && PilotExec == 0, "AM70.rally.structured.once", "dh=" + DhExec + " pilot=" + PilotExec);
        Ok(ally.Health == 9, "AM70.rally.chosenFriendly.healed2", "allyHealth=" + ally.Health + " want=9 (7+2) max=" + ally.MaxHealth);
        Ok(other.Health == 5, "AM70.rally.otherFriendly.untouched", "otherHealth=" + other.Health + " want=5");
        Ok(WarlordHp(ctx, 0) == w0 && WarlordHp(ctx, 1) == w1, "AM70.rally.warlords.untouched", "ownW=" + WarlordHp(ctx, 0) + "/base" + w0 + " oppW=" + WarlordHp(ctx, 1) + "/base" + w1);
    }

    // ==================================================================
    //  ③ Strike(580) · 自身治疗（真 PlayCard → 真 DeclareAttack）
    // ==================================================================
    static void SectionStrikeHeal(List<CardDef> pool)
    {
        Try(delegate { StrikeSelfHeal(pool, "6e4f9040e8cc59641a32f29e33ea4cbc", 10, 3); }, "6e4f");
        Try(delegate { StrikeSelfHeal(pool, "BL14", 4, 2); }, "BL14");
        Try(delegate { StrikeSelfHeal(pool, "TL28", 8, 4); }, "TL28");
    }

    static void StrikeSelfHeal(List<CardDef> pool, string id, int cost, int heal)
    {
        var card = Get(pool, id);
        ResetCounters();
        var ctx = Ctx(pool); var ps = ctx.Players[0]; var os = ctx.Players[1];
        int w0 = WarlordHp(ctx, 0), w1 = WarlordHp(ctx, 1);
        ps.Hand.Add(ctx.NewInstance(card));
        int landed = -1;
        int code = RuleCore.PlayCard(ctx, 0, 0, 0, out landed);
        RuleCore.PumpActionQueues(ctx);
        var carrier = OnBoardAt(ps, landed);
        MakeReady(carrier);
        int max = carrier != null ? carrier.MaxHealth : -1;
        int before = max - 2;                    // 缺 2（6e4f 缺 2 治 3 => 封顶；BL14 缺 2 治 2 => 正好满；TL28 缺 2 治 4 => 封顶）
        if (carrier != null) carrier.Health = before;
        var prey = PlaceReady(ctx, 1, 3, PreyCard("B469_PREY_S_" + id, 20));
        Ok(code == RuleCodes.OK && carrier != null && carrier.Card != null && carrier.Card.Id == id && ps.Energy == 10 - cost && DhExec == 0,
           id + ".strike.playOnly.noTriggerYet", "code=" + code + " landed=" + landed + " energy=" + ps.Energy + " dh=" + DhExec);
        int rc = RuleCore.DeclareAttack(ctx, 0, landed, 1, 3);
        RuleCore.PumpActionQueues(ctx);
        Covered.Add(id);
        Ok(rc == RuleCodes.OK && prey != null && prey.IsAlive, id + ".strike.real.DeclareAttack.OK", "rc=" + rc + " preyAlive=" + (prey != null && prey.IsAlive));
        Ok(DhExec == 1 && PilotExec == 0, id + ".strike.structured.once", "dh=" + DhExec + " pilot=" + PilotExec);
        int want = Math.Min(max, before + heal);
        Ok(carrier != null && carrier.IsAlive && carrier.Health == want, id + ".strike.self.healed." + heal + ".capped",
           "before=" + before + " after=" + (carrier == null ? -99 : carrier.Health) + " want=" + want + " max=" + max);
        Ok(WarlordHp(ctx, 0) == w0 && WarlordHp(ctx, 1) == w1 && ps.Energy == 10 - cost, id + ".strike.warlords.energy.unchanged",
           "ownW=" + WarlordHp(ctx, 0) + "/base" + w0 + " oppW=" + WarlordHp(ctx, 1) + "/base" + w1 + " energy=" + ps.Energy);
    }

    // ==================================================================
    //  ④ Slay(120) · 真实近战击杀 → 敌方督军伤害；非致命负例
    // ==================================================================
    static void SectionSlay(List<CardDef> pool)
    {
        Try(delegate { SlayToWarlord(pool, "AM71", 4, 3, 1); }, "AM71");   // 攻 1：1 血靶子被击杀
        Try(delegate { SlayToWarlord(pool, "EC11", 3, 2, 3); }, "EC11");   // 攻 5：3 血靶子被击杀（过量 2）
        Try(delegate { SlayNonLethalNegative(pool); }, "NEG.AM71");
    }

    static void SlayToWarlord(List<CardDef> pool, string id, int cost, int amount, int preyHp)
    {
        var card = Get(pool, id);
        ResetCounters();
        var ctx = Ctx(pool); var ps = ctx.Players[0]; var os = ctx.Players[1];
        int ownBefore = WarlordHp(ctx, 0);
        ps.Hand.Add(ctx.NewInstance(card));
        int landed = -1;
        int code = RuleCore.PlayCard(ctx, 0, 0, 0, out landed);
        RuleCore.PumpActionQueues(ctx);
        var carrier = OnBoardAt(ps, landed);
        MakeReady(carrier);
        int hpBefore = WarlordHp(ctx, 1);
        var prey = PlaceReady(ctx, 1, 3, PreyCard("B469_PREY_SLAY_" + id, preyHp));
        Ok(code == RuleCodes.OK && carrier != null && carrier.Card != null && carrier.Card.Id == id && ps.Energy == 10 - cost && DhExec == 0 && WarlordHp(ctx, 1) == hpBefore,
           id + ".slay.playOnly.noTriggerYet", "code=" + code + " landed=" + landed + " energy=" + ps.Energy + " dh=" + DhExec);
        int rc = RuleCore.DeclareAttack(ctx, 0, landed, 1, 3);
        RuleCore.PumpActionQueues(ctx);
        Covered.Add(id);
        Ok(rc == RuleCodes.OK && prey != null && !prey.IsAlive && !OnBoardRef(os, prey) && BoardCount(os, "B469_PREY_SLAY_" + id) == 0,
           id + ".slay.real.kill.happened", "rc=" + rc + " preyAlive=" + (prey != null && prey.IsAlive) + " preyHealth=" + (prey == null ? -99 : prey.Health));
        Ok(DhExec == 1 && PilotExec == 0, id + ".slay.structured.once", "dh=" + DhExec + " pilot=" + PilotExec);
        Ok(WarlordHp(ctx, 1) == hpBefore - amount, id + ".slay.enemyWarlord.took." + amount,
           "oppW=" + WarlordHp(ctx, 1) + " want=" + (hpBefore - amount) + " before=" + hpBefore);
        Ok(WarlordHp(ctx, 0) == ownBefore && carrier != null && carrier.IsAlive && OnBoardRef(ps, carrier), id + ".slay.ownSide.untouched",
           "ownW=" + WarlordHp(ctx, 0) + "/base" + ownBefore + " carrierAlive=" + (carrier != null && carrier.IsAlive));
    }

    static void SlayNonLethalNegative(List<CardDef> pool)
    {
        var card = Get(pool, "AM71");
        ResetCounters();
        var ctx = Ctx(pool); var ps = ctx.Players[0]; var os = ctx.Players[1];
        int w1 = WarlordHp(ctx, 1);
        ps.Hand.Add(ctx.NewInstance(card));
        int landed = -1;
        int code = RuleCore.PlayCard(ctx, 0, 0, 0, out landed);
        RuleCore.PumpActionQueues(ctx);
        var carrier = OnBoardAt(ps, landed);
        MakeReady(carrier);
        var prey = PlaceReady(ctx, 1, 3, PreyCard("B469_PREY_SLAYN", 5));   // AM71 攻 1：打 1 后 4 血存活
        int rc = RuleCore.DeclareAttack(ctx, 0, landed, 1, 3);
        RuleCore.PumpActionQueues(ctx);
        Ok(code == RuleCodes.OK && rc == RuleCodes.OK && prey != null && prey.IsAlive && prey.Health == 4 && OnBoardRef(os, prey),
           "negative.AM71.slay.nonlethal.preySurvives", "code=" + code + " rc=" + rc + " preyHealth=" + (prey == null ? -99 : prey.Health) + " alive=" + (prey != null && prey.IsAlive));
        Ok(DhExec == 0 && PilotExec == 0 && WarlordHp(ctx, 1) == w1, "negative.AM71.slay.nonlethal.noSlay.noWarlordDamage",
           "dh=" + DhExec + " pilot=" + PilotExec + " oppW=" + WarlordHp(ctx, 1) + "/base" + w1);
    }

    // ==================================================================
    //  ⑤ Codex(145) · 真实「能量归零」触发：PlaceReady 真 Codex 单位 → 能量=1 → 真打 1 费 BL1
    // ==================================================================
    static void SectionCodex(List<CardDef> pool)
    {
        Try(delegate { CodexHealUM23(pool); }, "UM23");
        Try(delegate { CodexWarlordUM24(pool); }, "UM24");
        Try(delegate { CodexAllEnemiesUM71(pool); }, "UM71");
    }

    static void CodexEmptyManaByPlayingBL1(BattleContext ctx, List<CardDef> pool, out int code, out int sw5Slot)
    {
        var sw5 = Get(pool, "BL1");
        ctx.Players[0].Energy = 1;
        ctx.Players[0].Hand.Add(ctx.NewInstance(sw5));
        sw5Slot = -1;
        code = RuleCore.PlayCard(ctx, 0, 0, 0, out sw5Slot);
        RuleCore.PumpActionQueues(ctx);
    }

    static void CodexHealUM23(List<CardDef> pool)
    {
        var card = Get(pool, "UM23");
        ResetCounters();
        var ctx = Ctx(pool); var ps = ctx.Players[0]; var os = ctx.Players[1];
        int w0 = WarlordHp(ctx, 0), w1 = WarlordHp(ctx, 1);
        ps.Hand.Add(ctx.NewInstance(card));
        int holderSlot = -1;
        int hcode = RuleCore.PlayCard(ctx, 0, 0, 3, out holderSlot);
        RuleCore.PumpActionQueues(ctx);
        var holder = OnBoardAt(ps, holderSlot);
        int hmax = holder != null ? holder.MaxHealth : -1;
        int hbefore = hmax - 3;
        if (holder != null) holder.Health = hbefore;
        int code, sw5Slot;
        CodexEmptyManaByPlayingBL1(ctx, pool, out code, out sw5Slot);
        Covered.Add("UM23");
        Ok(hcode == RuleCodes.OK && holder != null && holder.Card != null && holder.Card.Id == "UM23" && holder.IsAlive,
           "UM23.codex.real.holderPlayedFromHand", "hcode=" + hcode + " slot=" + holderSlot + " health=" + (holder == null ? -99 : holder.Health) + "/" + hmax);
        Ok(code == RuleCodes.OK && ps.Energy == 0 && OnBoardAt(ps, sw5Slot) != null && OnBoardAt(ps, sw5Slot).Card.Id == "BL1",
           "UM23.codex.real.BL1Played.energyZero", "code=" + code + " energy=" + ps.Energy + " bl1Slot=" + sw5Slot);
        Ok(DhExec == 1 && PilotExec == 0, "UM23.codex.structured.once", "dh=" + DhExec + " pilot=" + PilotExec);
        Ok(holder != null && holder.IsAlive && holder.Health == hmax, "UM23.codex.self.healed3.capped", "before=" + hbefore + " health=" + (holder == null ? -99 : holder.Health) + " want=" + hmax + " max=" + hmax);
        Ok(WarlordHp(ctx, 0) == w0 && WarlordHp(ctx, 1) == w1, "UM23.codex.warlords.untouched", "ownW=" + WarlordHp(ctx, 0) + "/base" + w0 + " oppW=" + WarlordHp(ctx, 1) + "/base" + w1);
    }

    static void CodexWarlordUM24(List<CardDef> pool)
    {
        var card = Get(pool, "UM24");
        ResetCounters();
        var ctx = Ctx(pool); var ps = ctx.Players[0]; var os = ctx.Players[1];
        int w0 = WarlordHp(ctx, 0), w1 = WarlordHp(ctx, 1);
        var ally = PlaceReady(ctx, 0, 2, PreyCard("B469_ALLY_UM24", 6));
        ps.Hand.Add(ctx.NewInstance(card));
        int holderSlot = -1;
        int hcode = RuleCore.PlayCard(ctx, 0, 0, 3, out holderSlot);
        RuleCore.PumpActionQueues(ctx);
        var holder = OnBoardAt(ps, holderSlot);
        int code, sw5Slot;
        CodexEmptyManaByPlayingBL1(ctx, pool, out code, out sw5Slot);
        Covered.Add("UM24");
        Ok(hcode == RuleCodes.OK && holder != null && holder.Card != null && holder.Card.Id == "UM24" && ps.Energy == 0 && DhExec == 1 && PilotExec == 0,
           "UM24.codex.structured.once", "hcode=" + hcode + " slot=" + holderSlot + " code=" + code + " energy=" + ps.Energy + " dh=" + DhExec);
        Ok(WarlordHp(ctx, 1) == w1 - 3, "UM24.codex.enemyWarlord.took3", "oppW=" + WarlordHp(ctx, 1) + " base=" + w1 + " want=" + (w1 - 3));
        Ok(WarlordHp(ctx, 0) == w0 && ally.Health == 6 && holder != null && holder.IsAlive && holder.Health == holder.MaxHealth, "UM24.codex.ownSide.untouched",
           "ownW=" + WarlordHp(ctx, 0) + "/base" + w0 + " ally=" + ally.Health + " holder=" + (holder == null ? -99 : holder.Health) + "/" + (holder == null ? -1 : holder.MaxHealth));
    }

    static void CodexAllEnemiesUM71(List<CardDef> pool)
    {
        var card = Get(pool, "UM71");
        ResetCounters();
        var ctx = Ctx(pool); var ps = ctx.Players[0]; var os = ctx.Players[1];
        int w0 = WarlordHp(ctx, 0), w1 = WarlordHp(ctx, 1);
        var ownAlly = PlaceReady(ctx, 0, 2, PreyCard("B469_ALLY_UM71", 5));
        var e1 = PlaceReady(ctx, 1, 3, PreyCard("B469_E1_UM71", 5));
        var e2 = PlaceReady(ctx, 1, 2, PreyCard("B469_E2_UM71", 5));
        ps.Hand.Add(ctx.NewInstance(card));
        int holderSlot = -1;
        int hcode = RuleCore.PlayCard(ctx, 0, 0, 3, out holderSlot);
        RuleCore.PumpActionQueues(ctx);
        var holder = OnBoardAt(ps, holderSlot);
        int code, sw5Slot;
        CodexEmptyManaByPlayingBL1(ctx, pool, out code, out sw5Slot);
        Covered.Add("UM71");
        Ok(hcode == RuleCodes.OK && holder != null && holder.Card != null && holder.Card.Id == "UM71" && ps.Energy == 0 && DhExec == 1 && PilotExec == 0,
           "UM71.codex.structured.once", "hcode=" + hcode + " slot=" + holderSlot + " code=" + code + " energy=" + ps.Energy + " dh=" + DhExec);
        Ok(WarlordHp(ctx, 1) == w1 - 1, "UM71.codex.enemyWarlord.took1", "oppW=" + WarlordHp(ctx, 1) + " base=" + w1 + " want=" + (w1 - 1));
        Ok(e1.Health == 4 && e2.Health == 4, "UM71.codex.enemyMinions.each.took1", "e1=" + e1.Health + " e2=" + e2.Health + " want=4/4");
        Ok(WarlordHp(ctx, 0) == w0 && ownAlly.Health == 5 && OnBoardAt(ps, sw5Slot) != null && holder != null && holder.IsAlive && holder.Health == holder.MaxHealth && OnBoardAt(ps, sw5Slot).Health == OnBoardAt(ps, sw5Slot).MaxHealth,
           "UM71.codex.ownSide.untouched", "ownW=" + WarlordHp(ctx, 0) + "/base" + w0 + " ownAlly=" + ownAlly.Health + " holder=" + (holder == null ? -99 : holder.Health) + " bl1=" + (OnBoardAt(ps, sw5Slot) == null ? -99 : OnBoardAt(ps, sw5Slot).Health));
    }

    // ==================================================================
    //  ⑥ 战术/防御正文路（6 张真池战术：RuleCore.PlayCard 从手牌）
    // ==================================================================
    static void SectionTactics(List<CardDef> pool)
    {
        Try(delegate { TacticAllUnits(pool, "EC43", 1, 1); }, "EC43");
        Try(delegate { TacticAllUnits(pool, "EC53", 7, 7); }, "EC53");
        Try(delegate { TacticAllEnemiesInclHero(pool, "UM38", 4, 2); }, "UM38");
        Try(delegate { TacticEnemyMinionsOnly(pool, "AM57", 9, 10); }, "AM57");
        Try(delegate { TacticTargeted(pool, "TAU44", 2, 3); }, "TAU44");
        Try(delegate { TacticTargeted(pool, "TAU54", 4, 5); }, "TAU54");
    }

    static int PlayTacticReal(BattleContext ctx, int p, int handIdx, UnitState chosen)
    {
        int code = RuleCore.PlayCard(ctx, p, handIdx, -1, chosen);
        RuleCore.PumpActionQueues(ctx);
        return code;
    }

    static void TacticAllUnits(List<CardDef> pool, string id, int cost, int amount)
    {
        var card = Get(pool, id);
        ResetCounters();
        var ctx = Ctx(pool); var ps = ctx.Players[0]; var os = ctx.Players[1];
        int w0 = WarlordHp(ctx, 0), w1 = WarlordHp(ctx, 1);
        var ownAlly = PlaceReady(ctx, 0, 2, PreyCard("B469_ALLY_" + id, 10));
        var enemy = PlaceReady(ctx, 1, 3, PreyCard("B469_PREY_" + id, 10));
        ps.Hand.Add(ctx.NewInstance(card));
        int code = PlayTacticReal(ctx, 0, 0, null);
        Covered.Add(id);
        Ok(code == RuleCodes.OK && ps.Energy == 10 - cost && ps.Discard.Count == 1 && ps.Discard[0].Card != null && ps.Discard[0].Card.Id == id,
           id + ".tactic.real.PlayCard.OK", "code=" + code + " energy=" + ps.Energy + " want=" + (10 - cost) + " discard=" + ps.Discard.Count);
        Ok(DhExec == 1 && PilotExec == 0, id + ".tactic.structured.once", "dh=" + DhExec + " pilot=" + PilotExec);
        Ok(ownAlly != null && ownAlly.IsAlive && ownAlly.Health == 10 - amount && enemy != null && enemy.IsAlive && enemy.Health == 10 - amount,
           id + ".tactic.allUnits.each.took." + amount, "ownAlly=" + (ownAlly == null ? -99 : ownAlly.Health) + " enemy=" + (enemy == null ? -99 : enemy.Health) + " want=" + (10 - amount));
        Ok(WarlordHp(ctx, 0) == w0 - amount && WarlordHp(ctx, 1) == w1 - amount, id + ".tactic.allUnits.bothWarlords.took." + amount,
           "ownW=" + WarlordHp(ctx, 0) + "/base" + w0 + " oppW=" + WarlordHp(ctx, 1) + "/base" + w1 + " want=" + (w0 - amount) + "/" + (w1 - amount));
    }

    static void TacticAllEnemiesInclHero(List<CardDef> pool, string id, int cost, int amount)
    {
        var card = Get(pool, id);
        ResetCounters();
        var ctx = Ctx(pool); var ps = ctx.Players[0]; var os = ctx.Players[1];
        int w0 = WarlordHp(ctx, 0), w1 = WarlordHp(ctx, 1);
        var ownAlly = PlaceReady(ctx, 0, 2, PreyCard("B469_ALLY_" + id, 5));
        var e1 = PlaceReady(ctx, 1, 3, PreyCard("B469_E1_" + id, 5));
        ps.Hand.Add(ctx.NewInstance(card));
        int code = PlayTacticReal(ctx, 0, 0, null);
        Covered.Add(id);
        Ok(code == RuleCodes.OK && ps.Energy == 10 - cost && ps.Discard.Count == 1 && ps.Discard[0].Card != null && ps.Discard[0].Card.Id == id,
           id + ".tactic.real.PlayCard.OK", "code=" + code + " energy=" + ps.Energy + " want=" + (10 - cost));
        Ok(DhExec == 1 && PilotExec == 0, id + ".tactic.structured.once", "dh=" + DhExec + " pilot=" + PilotExec);
        Ok(e1 != null && e1.IsAlive && e1.Health == 5 - amount && WarlordHp(ctx, 1) == w1 - amount, id + ".tactic.allEnemies.enemyMinion.hero.took." + amount,
           "enemyMinion=" + (e1 == null ? -99 : e1.Health) + " oppW=" + WarlordHp(ctx, 1) + " base=" + w1 + " want=" + (5 - amount) + "/" + (w1 - amount));
        Ok(WarlordHp(ctx, 0) == w0 && ownAlly.Health == 5, id + ".tactic.allEnemies.ownSide.untouched", "ownW=" + WarlordHp(ctx, 0) + "/base" + w0 + " ownAlly=" + ownAlly.Health);
    }

    static void TacticEnemyMinionsOnly(List<CardDef> pool, string id, int cost, int amount)
    {
        var card = Get(pool, id);
        ResetCounters();
        var ctx = Ctx(pool); var ps = ctx.Players[0]; var os = ctx.Players[1];
        int w0 = WarlordHp(ctx, 0), w1 = WarlordHp(ctx, 1);
        var ownAlly = PlaceReady(ctx, 0, 2, PreyCard("B469_ALLY_" + id, 12));
        var enemy = PlaceReady(ctx, 1, 3, PreyCard("B469_PREY_" + id, 12));
        ps.Hand.Add(ctx.NewInstance(card));
        int code = PlayTacticReal(ctx, 0, 0, null);
        Covered.Add(id);
        Ok(code == RuleCodes.OK && ps.Energy == 10 - cost, id + ".tactic.real.PlayCard.OK", "code=" + code + " energy=" + ps.Energy + " want=" + (10 - cost));
        Ok(DhExec == 1 && PilotExec == 0, id + ".tactic.structured.once", "dh=" + DhExec + " pilot=" + PilotExec);
        Ok(enemy != null && enemy.IsAlive && enemy.Health == 12 - amount, id + ".tactic.enemyMinion.took." + amount, "enemy=" + (enemy == null ? -99 : enemy.Health) + " want=" + (12 - amount));
        Ok(WarlordHp(ctx, 1) == w1 && WarlordHp(ctx, 0) == w0 && ownAlly.Health == 12, id + ".tactic.enemyMinionsOnly.heroesAndOwnUntouched",
           "ownW=" + WarlordHp(ctx, 0) + "/base" + w0 + " oppW=" + WarlordHp(ctx, 1) + "/base" + w1 + " ownAlly=" + ownAlly.Health);
    }

    static void TacticTargeted(List<CardDef> pool, string id, int cost, int amount)
    {
        var card = Get(pool, id);
        ResetCounters();
        var ctx = Ctx(pool); var ps = ctx.Players[0]; var os = ctx.Players[1];
        int w0 = WarlordHp(ctx, 0), w1 = WarlordHp(ctx, 1);
        var ownAlly = PlaceReady(ctx, 0, 2, PreyCard("B469_ALLY_" + id, 10));
        var prey = PlaceReady(ctx, 1, 3, PreyCard("B469_PREY_" + id, 10));
        var other = PlaceReady(ctx, 1, 2, PreyCard("B469_OTHER_" + id, 10));
        ps.Hand.Add(ctx.NewInstance(card));
        int code = PlayTacticReal(ctx, 0, 0, prey);
        Covered.Add(id);
        Ok(code == RuleCodes.OK && ps.Energy == 10 - cost && ps.Discard.Count == 1 && ps.Discard[0].Card != null && ps.Discard[0].Card.Id == id,
           id + ".tactic.real.PlayCard.OK", "code=" + code + " energy=" + ps.Energy + " want=" + (10 - cost) + " discard=" + ps.Discard.Count);
        Ok(DhExec == 1 && PilotExec == 0, id + ".tactic.structured.once", "dh=" + DhExec + " pilot=" + PilotExec);
        Ok(prey != null && prey.IsAlive && prey.Health == 10 - amount, id + ".tactic.chosenEnemy.took." + amount, "prey=" + (prey == null ? -99 : prey.Health) + " want=" + (10 - amount));
        Ok(other.Health == 10 && ownAlly.Health == 10 && WarlordHp(ctx, 0) == w0 && WarlordHp(ctx, 1) == w1, id + ".tactic.onlyChosenTarget.othersUntouched",
           "otherEnemy=" + other.Health + " ownAlly=" + ownAlly.Health + " ownW=" + WarlordHp(ctx, 0) + "/base" + w0 + " oppW=" + WarlordHp(ctx, 1) + "/base" + w1);
    }

    // ==================================================================
    //  ⑦ 负例 / 单 owner 边界
    // ==================================================================
    static void SectionNegatives(List<CardDef> pool)
    {
        Try(delegate { PilotAM10StillFirst(pool); }, "REG.AM10");
        Try(delegate { TacticUM32NotHijacked(pool); }, "NEG.UM32");
        Try(delegate { RallyNoChosenNoDamage(pool); }, "NEG.BL68");
        Try(delegate { LethalOverkillNoTrample(pool); }, "EDGE.BL70");
    }

    static void PilotAM10StillFirst(List<CardDef> pool)
    {
        var card = Get(pool, "AM10");
        ResetCounters();
        var ctx = Ctx(pool); var ps = ctx.Players[0];
        ps.Hand.Add(ctx.NewInstance(card));
        int landed = -1;
        int code = RuleCore.PlayCard(ctx, 0, 0, 0, out landed);
        RuleCore.PumpActionQueues(ctx);
        Ok(code == RuleCodes.OK && ps.Energy == 6 && BoardCount(ps, "AM10") == 1 && BoardCount(ps, "AM5") == 1, "REG.AM10.pilot.rally.summonAM5",
           "code=" + code + " energy=" + ps.Energy + " AM10=" + BoardCount(ps, "AM10") + " AM5=" + BoardCount(ps, "AM5"));
        Ok(PilotExec == 1 && DhExec == 0, "REG.AM10.pilotOnly.zeroDH", "pilot=" + PilotExec + " dh=" + DhExec);
    }

    static void TacticUM32NotHijacked(List<CardDef> pool)
    {
        var card = Get(pool, "UM32");
        ResetCounters();
        var ctx = Ctx(pool); var ps = ctx.Players[0];
        ps.Hand.Add(ctx.NewInstance(card));
        int code = PlayTacticReal(ctx, 0, 0, null);
        Ok(code == RuleCodes.OK && ps.Energy == 10 && ps.Discard.Count == 1 && DhExec == 0 && PilotExec == 0, "NEG.UM32.legacyTactic.notOwnedByB02",
           "code=" + code + " energy=" + ps.Energy + " (10-1+2 cap10) dh=" + DhExec + " pilot=" + PilotExec);
    }

    static void RallyNoChosenNoDamage(List<CardDef> pool)
    {
        var card = Get(pool, "BL68");
        ResetCounters();
        var ctx = Ctx(pool); var ps = ctx.Players[0]; var os = ctx.Players[1];
        int w0 = WarlordHp(ctx, 0), w1 = WarlordHp(ctx, 1);
        var prey = PlaceReady(ctx, 1, 3, PreyCard("B469_PREY_NOCHOSEN", 10));
        ps.Hand.Add(ctx.NewInstance(card));
        int landed = -1;
        int code = RuleCore.PlayCard(ctx, 0, 0, 0, out landed);   // 不给 chosen
        RuleCore.PumpActionQueues(ctx);
        Ok(code == RuleCodes.OK && OnBoardAt(ps, landed) != null && OnBoardAt(ps, landed).Card.Id == "BL68", "negative.BL68.noChosen.playStillOK", "code=" + code + " landed=" + landed);
        Ok(DhExec == 1 && PilotExec == 0 && prey.Health == 10 && WarlordHp(ctx, 0) == w0 && WarlordHp(ctx, 1) == w1, "negative.BL68.noChosen.zeroTargets.noDamage",
           "dh=" + DhExec + " (structured resolved 0 targets) prey=" + prey.Health + " ownW=" + WarlordHp(ctx, 0) + "/base" + w0 + " oppW=" + WarlordHp(ctx, 1) + "/base" + w1);
    }

    static void LethalOverkillNoTrample(List<CardDef> pool)
    {
        var card = Get(pool, "BL70");
        ResetCounters();
        var ctx = Ctx(pool); var ps = ctx.Players[0]; var os = ctx.Players[1];
        int w0 = WarlordHp(ctx, 0), w1 = WarlordHp(ctx, 1);
        var prey = PlaceReady(ctx, 1, 3, PreyCard("B469_PREY_LETHAL", 3));   // 3 血吃 4 伤：致死，过量 1 不转移
        var ally = PlaceReady(ctx, 0, 3, PreyCard("B469_ALLY_LETHAL", 8));
        ps.Hand.Add(ctx.NewInstance(card));
        int landed = -1;
        int code = RuleCore.PlayCard(ctx, 0, 0, 0, out landed, prey);
        RuleCore.PumpActionQueues(ctx);
        Ok(code == RuleCodes.OK && DhExec == 1 && PilotExec == 0, "BL70.lethal.structured.once", "code=" + code + " dh=" + DhExec);
        Ok(prey != null && !prey.IsAlive && !OnBoardRef(os, prey) && BoardCount(os, "B469_PREY_LETHAL") == 0, "BL70.lethal.prey3hp.dies",
           "preyAlive=" + (prey != null && prey.IsAlive) + " preyHealth=" + (prey == null ? -99 : prey.Health) + " onBoard=" + OnBoardRef(os, prey));
        Ok(WarlordHp(ctx, 1) == w1 && WarlordHp(ctx, 0) == w0 && ally.Health == 8 && OnBoardAt(ps, landed) != null && OnBoardAt(ps, landed).Card.Id == "BL70",
           "BL70.lethal.overkill.notTransferred", "oppW=" + WarlordHp(ctx, 1) + "/base" + w1 + " ownW=" + WarlordHp(ctx, 0) + "/base" + w0 + " ally=" + ally.Health);
    }
}
