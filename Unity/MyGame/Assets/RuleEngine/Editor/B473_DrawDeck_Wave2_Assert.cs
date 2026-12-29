// B473_DrawDeck_Wave2_Assert.cs — 会话 474 · B06「抽牌/牌库流转族」波 2 Editor 断言（牌库定向抽牌 AddDrawSpecificCard · 关键词路）
//
// 覆盖：Core/StructuredAbility_DrawDeckWave2.cs 的 3 行 / 3 卡关键词触发结构化直派：
//   AM36 Maelon Dhrost · regiment(301) → 随机抽己方牌库里 1 张战术（Stratagem）
//   DA2  Belial        · slay(120)     → 抽己方牌库顶往下第一张随从（targetSelectMethod=7，不掷骰）
//   EC15 Winged Daemon Prince · cruelty(720) → 随机抽己方牌库里 1 张 Daemon（keyword=40）
// 断言口径 = 原版反编译（见产品文件头）：ta=65 → 牌库随机/定序挑指定牌 → AddDrawSpecificCard → 抽那张（不洗牌、不按顶顺抽、无合格目标不抽顶也不疲劳）。
//   · DATA：白名单 3 行与 Matrix 一致；逐张核 truth 形状；只认自己的关键词；与 pilot15 / B02 不相交；同族未接管卡/别的通道一律 false。
//   · 正例（走真实生产入口：真实池卡 DeployFree 上场 → FireTriggerAtForTest → FireTriggerDeferred → ExecuteStructuredPilotKeyword → B06 波2 → DrawCore）：
//       随机行按预烧表算期望实例（候选表序 = 牌库顶→底），断言手牌恰为所选那张、牌库 = 原序去掉所选（不洗牌）、对手不动、RNG 游标恰 +1；
//       DA2 断言取的是「跳过顶上的战术后从顶往下第一张随从」、不消耗随机表；单候选不掷骰。
//   · 边界：无合格候选 / 空牌库 ⇒ 不抽、不疲劳、不耗 RNG；手牌已满 ⇒ 抽到的那张进墓地、手牌不动（RuleCore.AddCardToHandWithinLimit 既有语义）；
//       同种子可复现、跨种子取到不同候选（证明不是固定取顶/底）。
//   · 负例：同关键词族但未接管的 SW19（rally，payload 残留）仍走旧路 → B06 计数 0；拥有卡的非本行关键词（AM36 duty）不归本行；波 1 UM36 回归仍归 B06。
//   · 形状漂移：真改 Resources/cards_truth 内存副本再 InstallFromJson（finally 还原）⇒ owner 全 false；漂移态真实触发 ⇒ B06 计数 0（旧路照跑、不双跑）。
// 夹具如实：内存 Editor 对局；督军/垫牌用合成 CardDef（AttachKeywordId 设 keyword 数值），被验 3 张均为真池卡；只跑 Roslyn typecheck，**未运行 Unity/Player**，以主对话 batchmode 实跑日志为准。
// 独立运行：Unity -batchmode -projectPath d:/4/Unity/MyGame -executeMethod B473_DrawDeck_Wave2_Assert.Run -quit -logFile <日志>
using System;
using System.Collections.Generic;
using System.Linq;
using RuleEngine;
using UnityEngine;

public static class B473_DrawDeck_Wave2_Assert
{
    const string Tag = "[B473DD2]";

    public static int Pass { get; private set; }
    public static int Fail { get; private set; }
    /// <summary>矩阵里没有走到「真实入口正例」的行数（正常应为 0）。</summary>
    public static int Gap { get; private set; }

    static readonly HashSet<string> Covered = new HashSet<string>(StringComparer.Ordinal);

    // id, keyword, trigger, abilityIndex, abilityContext, pa, cardType, includeMinions, includeSpells, keywordFilter, targetSelectMethod, kind
    static readonly string[][] Matrix =
    {
        new[] { "AM36", "regiment", "301", "0", "40", "10", "unit", "0", "1", "0",  "0", "random" },   // 梅隆·德罗斯特 · Regiment：随机抽 1 张战术
        new[] { "DA2",  "slay",     "120", "2", "0",  "0",  "hero", "1", "0", "0",  "7", "first"  },   // 贝利亚 · Slay：抽牌库下一张随从
        new[] { "EC15", "cruelty",  "720", "0", "0",  "0",  "unit", "1", "0", "40", "0", "random" },   // 翼魔王子 · Cruelty：随机抽 1 张 Daemon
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
    //  夹具（与 B473_DrawDeck_Assert 同形；只造内存对局，不写盘）
    // ==================================================================
    static CardDef Get(List<CardDef> pool, string id)
    {
        if (pool == null) return null;
        for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].Id == id) return pool[i];
        return null;
    }

    /// <summary>合成随从垫牌；keywordId ≥ 0 时写 CardDef.KeywordId（原版 RawCardScript.keyword 数值，= keywordFilter 的判据）。</summary>
    static CardDef UnitFiller(string id, int keywordId = -1)
    {
        var d = new CardDef(id, id, "unit", "", "common", "Test", 1, 0, 1, 0);
        if (keywordId >= 0) d.AttachKeywordId(keywordId);
        return d;
    }

    /// <summary>合成战术垫牌（truth/引擎 type = tactic → 原版 cardType Tactic(20)，落 includeSpells 那一格）。</summary>
    static CardDef TacticFiller(string id)
    {
        return new CardDef(id, id, "tactic", "", "common", "Test", 1, 0, 0, 0);
    }

    static BattleContext Ctx(List<CardDef> pool, int seed = 0)
    {
        var d0 = new List<CardDef> { new CardDef("B473W2_HERO0", "Hero0", "hero", "", null, "Test", 0, 2, 30, 0) };
        var d1 = new List<CardDef> { new CardDef("B473W2_HERO1", "Hero1", "hero", "", null, "Test", 0, 2, 30, 0) };
        var ctx = RuleCore.NewBattle(d0, d1, seed: seed, shuffle: false, cardPool: pool);
        RuleCore.PumpActionQueues(ctx);
        for (int p = 0; p < 2; p++)
        {
            ctx.Players[p].Hand.Clear(); ctx.Players[p].Deck.Clear(); ctx.Players[p].Discard.Clear();
            ctx.Players[p].Energy = 10; ctx.Players[p].MaxEnergy = 10;
        }
        ctx.RandomNumbersIndex = 0;   // 夹具把预烧表游标归零，便于按 ctx.RandomNumbers[0] 独立算期望
        return ctx;
    }

    static void ResetCounters()
    {
        RuleCore.ResetStructuredPilotForTest();
        RuleCore.ResetStructuredDamageHealForTest();
        RuleCore.ResetStructuredDrawDeckForTest();
    }

    static int DrawExec { get { return RuleCore.StructuredDrawDeckExecutionsForTest; } }
    static int DhExec { get { return RuleCore.StructuredDamageHealExecutionsForTest; } }
    static int PilotExec { get { return RuleCore.StructuredPilotExecutionsForTest; } }

    static string JoinIds(IEnumerable<CardInstance> xs)
    {
        if (xs == null) return "(null)";
        return string.Join(",", xs.Select(c => c == null || c.Card == null ? "?" : c.Card.Id));
    }

    static bool HasCard(IEnumerable<CardInstance> xs, string id)
    {
        return xs != null && xs.Any(c => c != null && c.Card != null && c.Card.Id == id);
    }

    static UnitState Put(BattleContext ctx, CardDef card, int owner, out int slot)
    {
        slot = -1;
        if (ctx == null || card == null) return null;
        bool ok = RuleCore.DeployFree(ctx, owner, ctx.NewInstance(card), out slot);
        RuleCore.PumpActionQueues(ctx);
        if (!ok || slot < 0 || slot >= ctx.Players[owner].Board.Length) return null;
        return ctx.Players[owner].Board[slot];
    }

    /// <summary>往牌库按「先加的在下（底）、后加的在上（顶）」铺牌；返回按加入序的实例。</summary>
    static List<CardInstance> AddDeck(BattleContext ctx, PlayerState ps, params CardDef[] defs)
    {
        var xs = new List<CardInstance>();
        for (int i = 0; i < defs.Length; i++) { var inst = ctx.NewInstance(defs[i]); ps.Deck.Add(inst); xs.Add(inst); }
        return xs;
    }

    /// <summary>期望牌库余牌 = 原加入序（底→顶）去掉某一张；返回值仍是底→顶的 id 序列。</summary>
    static string ExpectDeckMinus(IEnumerable<CardInstance> bottomToTop, CardInstance picked)
    {
        return string.Join(",", bottomToTop.Where(c => !ReferenceEquals(c, picked)).Select(c => c.Card.Id));
    }

    static int IndexOfRef(List<CardInstance> xs, CardInstance x)
    {
        for (int i = 0; i < xs.Count; i++) if (ReferenceEquals(xs[i], x)) return i;
        return -1;
    }

    /// <summary>真实入口：FireTriggerAtForTest（= FireTriggerAt，仅对自检开门）+ 泵队列。返回 FireTriggerAt 的 bool。</summary>
    static bool FireKeyword(BattleContext ctx, UnitState carrier, string keyword, int slot)
    {
        bool fired = carrier != null && RuleCore.FireTriggerAtForTest(ctx, carrier, keyword, 0, slot);
        RuleCore.PumpActionQueues(ctx);
        return fired;
    }

    static string[] Row(string id)
    {
        foreach (var r in Matrix) if (r[0] == id) return r;
        return null;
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
            Try(delegate { PositiveRandom(pool, "AM36", "regiment"); }, "AM36");
            Try(delegate { PositiveRandom(pool, "EC15", "cruelty"); }, "EC15");
            Try(delegate { PositiveDeterministicNext(pool, "DA2", "slay"); }, "DA2");
            Try(delegate { BoundarySingleCandidateNoRng(pool); }, "EDGE_SINGLE");
            Try(delegate { BoundaryNoCandidateAndEmptyDeck(pool); }, "EDGE_NONE");
            Try(delegate { BoundaryHandFull(pool); }, "EDGE_HANDFULL");
            Try(delegate { BoundarySeedDeterminism(pool); }, "EDGE_SEED");
            Try(delegate { SectionNegatives(pool); }, "NEGATIVE");
            Try(delegate { Wave1Regression(pool); }, "REG_WAVE1");
            Try(delegate { SectionDrift(pool, originalTruth); }, "DRIFT");
        }
        catch (Exception e)
        {
            Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
        }
        finally
        {
            if (!string.IsNullOrEmpty(originalTruth))
            {
                try { CardAbilitiesTruth.InstallFromJson(originalTruth); } catch { }
            }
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
    //  DATA：表 / truth 形状 / owner 判定 / 不相交 / 未接管卡拒收
    // ==================================================================
    static bool PayloadNeutral(CardAbilitiesTruth.LogicDto lg)
    {
        if (lg == null) return false;
        bool dmg = lg.damage == null || (lg.damage.valueOptions == 0 && lg.damage.minDamage == 0 && lg.damage.maxDamage == 0 && lg.damage.damageType == 0);
        bool heal = lg.heal == null || (lg.heal.valueOptions == 0 && lg.heal.minValue == 0 && lg.heal.maxValue == 0);
        bool buff = lg.buff == null || (lg.buff.buffType == 0 && lg.buff.trait == 0 && lg.buff.traitValue == 0 && lg.buff.costChange == 0
                                        && lg.buff.meleeAttackChange == 0 && lg.buff.rangeAttackChange == 0 && lg.buff.armourChange == 0 && lg.buff.healthChange == 0
                                        && string.IsNullOrEmpty(lg.buff.effectName) && string.IsNullOrEmpty(lg.buff.effectText));
        bool summon = lg.summon == null || ((lg.summon.unitsToSummon == null || lg.summon.unitsToSummon.Length == 0)
                                            && lg.summon.isForEnemy == 0 && lg.summon.createAtPos == 0 && lg.summon.moveToPos == 0 && lg.summon.summonAllTargets == 0
                                            && lg.summon.chooseCardInPlay == 0 && lg.summon.keepEffects == 0 && lg.summon.shouldRemoveFromCemetery == 0);
        bool hand = lg.handBuff == null || (lg.handBuff.playersAffected == 0 && lg.handBuff.limitedUses == 0 && lg.handBuff.numberOfUses == 0);
        bool mana = lg.manaBuff == null || (lg.manaBuff.manaAmount == 0 && lg.manaBuff.friendlyPlayer == 0 && lg.manaBuff.enemyPlayer == 0 && lg.manaBuff.createMana == 0
                                            && lg.manaBuff.refillMana == 0 && lg.manaBuff.untilEndOfTurn == 0 && lg.manaBuff.psychicMana == 0 && lg.manaBuff.plasmaMana == 0
                                            && lg.manaBuff.spiritStoneMana == 0 && lg.manaBuff.faithMana == 0 && lg.manaBuff.questPoints == 0);
        return dmg && heal && buff && summon && hand && mana;
    }

    static void SectionData(List<CardDef> pool)
    {
        Ok(RuleCore.StructuredDrawDeckWave2KeywordWhitelistCountForTest == Matrix.Length, "data.whitelist.count",
           "runtime=" + RuleCore.StructuredDrawDeckWave2KeywordWhitelistCountForTest + " matrix=" + Matrix.Length);
        var ids = RuleCore.StructuredDrawDeckWave2KeywordIdsForTest();
        bool sameSet = ids != null && ids.Length == Matrix.Length;
        if (sameSet) foreach (var r in Matrix) sameSet &= ids.Contains(r[0]);
        Ok(sameSet, "data.whitelist.idsMatchMatrix", "n=" + (ids == null ? -1 : ids.Length));

        var allKw = new[] { "rally", "strike", "duty", "talent", "flying", "artifice", "backlash", "codex", "cruelty", "slay", "regiment", "regiment2" };
        foreach (var r in Matrix)
        {
            string id = r[0], kw = r[1]; int trig = int.Parse(r[2]), ai = int.Parse(r[3]), actx = int.Parse(r[4]), pa = int.Parse(r[5]);
            string ctype = r[6]; int incMin = int.Parse(r[7]), incSp = int.Parse(r[8]), kwf = int.Parse(r[9]), tsm = int.Parse(r[10]);
            var card = Get(pool, id);
            var t = CardAbilitiesTruth.Find(id);
            bool truthOk = false; string got = "missing";
            if (card != null && t != null && t.abilities != null && ai < t.abilities.Length && t.abilities[ai] != null)
            {
                var a = t.abilities[ai];
                int same = 0; for (int i = 0; i < t.abilities.Length; i++) if (t.abilities[i] != null && t.abilities[i].trigger == trig) same++;
                var lg = a.logic != null && a.logic.Length == 1 ? a.logic[0] : null;
                var c = lg == null ? null : lg.targetCriteria;
                bool headerOk = a.trigger == trig && same == 1 && a.triggerValue == 0 && a.priority == 0 && a.abilityContext == actx && a.randomAbilityChoice == 0
                                && RuleCore.TruthCriteriaAbsentForTest(a.actingCardCriteria) && RuleCore.TruthCriteriaAbsentForTest(a.targetCriteria)
                                && RuleCore.TruthCriteriaAbsentForTest(a.boardCriteria) && RuleCore.TruthCriteriaAbsentForTest(a.multiCountCriteria);
                bool critOk = c != null && c.targetsAffected == 65 && c.friendlyUnits == 1 && c.enemyUnits == 0 && c.includeMinions == incMin && c.includeSpells == incSp
                              && c.includeHero == 0 && c.keywordFilter == kwf && c.maxTargets == 1 && c.targetSelectMethod == tsm && c.selectFromChooseResolution == 0
                              && c.excludeRace == 0 && c.traitsFilter == 0 && c.conditionsFilter == 0 && c.armyFilter == 0 && c.chosenArmy == 0
                              && c.attackFilter == 0 && c.currentHealthFilter == 0 && c.manaCostFilter == 0 && c.rarityFilter == 0 && c.spellType == 0
                              && (c.filterSpecificCards == null || c.filterSpecificCards.Length == 0);
                bool logicOk = lg != null && lg.chosenAbility == 0 && lg.playersAffected == pa && lg.furtherMultiplier == 0 && lg.chanceOfHappening == 0 && lg.checkIfCasterInPlay == 0
                               && RuleCore.TruthCriteriaAbsentForTest(lg.multiplier) && PayloadNeutral(lg);
                truthOk = card.Type == ctype && headerOk && critOk && logicOk;
                got = "type=" + card.Type + "/" + ctype + " sameTrig=" + same + " headerOk=" + headerOk + " critOk=" + critOk + " logicOk=" + logicOk
                      + " ca=" + (lg == null ? -99 : lg.chosenAbility) + " pa=" + (lg == null ? -99 : lg.playersAffected) + " logicN=" + (a.logic == null ? -1 : a.logic.Length);
            }
            Ok(card != null && truthOk, "data.truth." + id, got);

            var row = card;
            bool owns = card != null && RuleCore.StructuredDrawDeckOwnsKeywordForTest(card, kw);
            Ok(owns, "data.owner." + id + "." + kw, "owns=" + owns);
            bool wrong = true;
            var wrongKw = new List<string>();
            if (card != null)
                foreach (var k in allKw)
                    if (!string.Equals(k, kw, StringComparison.OrdinalIgnoreCase) && RuleCore.StructuredDrawDeckOwnsKeywordForTest(card, k)) { wrong = false; wrongKw.Add(k); }
            Ok(wrong, "data.owner." + id + ".otherKeywordsRejected", "wrongOwned=[" + string.Join(",", wrongKw) + "]");
            bool pilotOwned = card != null && RuleCore.StructuredPilotOwnsKeywordForTest(card, kw);
            bool dhOwned = card != null && RuleCore.StructuredDamageHealOwnsKeywordForTest(card, kw);
            Ok(!pilotOwned && !dhOwned, "data.disjoint." + id + ".pilot15andB02untouched", "pilot=" + pilotOwned + " dh=" + dhOwned);
        }

        // 未接管 / 别家 owner：我们的关键词闸一张都不认。
        var reject = new[]
        {
            new[] { "SW19", "rally" }, new[] { "ASH80", "rally" }, new[] { "GOF34", "rally" }, new[] { "AM47", "rally" }, new[] { "GOF39", "rally" },
            new[] { "SOR58", "rally" }, new[] { "c4ff279078605aa42942c8dd16b77147", "rally" },
            new[] { "AM26", "regiment" }, new[] { "DA24", "slay" }, new[] { "SW30", "rally" }, new[] { "GOF60", "rally" },
        };
        foreach (var rj in reject)
        {
            var c = Get(pool, rj[0]);
            bool owned = c != null && RuleCore.StructuredDrawDeckOwnsKeywordForTest(c, rj[1]);
            Ok(c != null && !owned, "gate.rejects." + rj[0] + "." + rj[1], "present=" + (c != null) + " owned=" + owned);
        }
    }

    // ==================================================================
    //  正例 · 随机行（AM36 战术 / EC15 Daemon）：按预烧表算期望实例
    // ==================================================================
    static void PositiveRandom(List<CardDef> pool, string id, string keyword)
    {
        var row = Row(id); bool isSpell = row[8] == "1";
        var card = Get(pool, id);
        ResetCounters();
        var ctx = Ctx(pool, seed: 11); var ps = ctx.Players[0]; var os = ctx.Players[1];
        int slot; var carrier = Put(ctx, card, 0, out slot);
        Ok(carrier != null, id + ".carrier.deployed", "slot=" + slot);
        // 底→顶（后加的在顶）。候选顺序 = 顶→底；混入不合格牌与「对手同名合格牌」验证不乱动。
        List<CardInstance> deck;
        List<CardInstance> candsTopDown;   // 顶→底
        if (isSpell)
        {
            var u0 = UnitFiller("B473W2_" + id + "_U0"); var t0 = TacticFiller("B473W2_" + id + "_T0"); var t1 = TacticFiller("B473W2_" + id + "_T1");
            var t2 = TacticFiller("B473W2_" + id + "_T2"); var u1 = UnitFiller("B473W2_" + id + "_U1");
            deck = AddDeck(ctx, ps, u0, t0, t1, t2, u1);          // 顶 = U1（不合格）；其下 T2,T1,T0；最底 U0
            candsTopDown = new List<CardInstance> { deck[3], deck[2], deck[1] };   // T2,T1,T0
        }
        else
        {
            var v0 = UnitFiller("B473W2_" + id + "_V0", 10); var d0 = UnitFiller("B473W2_" + id + "_D0", 40); var tmid = TacticFiller("B473W2_" + id + "_TAC");
            var d1 = UnitFiller("B473W2_" + id + "_D1", 40); var inf = UnitFiller("B473W2_" + id + "_I", 5); var d2 = UnitFiller("B473W2_" + id + "_D2", 40);
            var v1 = UnitFiller("B473W2_" + id + "_V1", 10);
            deck = AddDeck(ctx, ps, v0, d0, tmid, d1, inf, d2, v1); // 顶 = V1（vehicle 不合格）；其下 D2,D1,D0
            candsTopDown = new List<CardInstance> { deck[5], deck[3], deck[1] };   // D2,D1,D0
        }
        // 对手牌库：同样形状的合格牌，验证只动己方。
        var oppA = isSpell ? TacticFiller("B473W2_" + id + "_OPP0") : UnitFiller("B473W2_" + id + "_OPP0", 40);
        var oppB = isSpell ? TacticFiller("B473W2_" + id + "_OPP1") : UnitFiller("B473W2_" + id + "_OPP1", 40);
        var oppDeck = AddDeck(ctx, os, oppA, oppB);
        string oppBefore = JoinIds(oppDeck);
        int n = candsTopDown.Count;
        int rngBase = ctx.RandomNumbersIndex;
        int roll = ctx.RandomNumbers[rngBase % ctx.RandomNumbers.Length];
        int idxExpect = roll % n;                   // 原版 GetRandomInt(0,候选数)：取预烧表当前游标那一格再取模；只此一次
        var expectPick = candsTopDown[idxExpect];
        int w0 = ps.Warlord.Health, ow0 = os.Warlord.Health, f0 = ps.Fatigue, of0 = os.Fatigue;
        ResetCounters();
        bool fired = FireKeyword(ctx, carrier, keyword, slot);
        Covered.Add(id);

        Ok(fired && DrawExec == 1 && DhExec == 0 && PilotExec == 0, id + "." + keyword + ".structured.once.onlyOwner",
           "fired=" + fired + " b06=" + DrawExec + " dh=" + DhExec + " pilot=" + PilotExec);
        Ok(ctx.RandomNumbersIndex == rngBase + 1, id + ".rng.consumedExactlyOnce.multiCandidate", "cursor=" + ctx.RandomNumbersIndex + " base=" + rngBase + " n=" + n);
        Ok(ps.Hand.Count == 1 && ReferenceEquals(ps.Hand[0], expectPick), id + ".hand.isRandomPickFromOwnDeck",
           "hand=[" + JoinIds(ps.Hand) + "] want=" + expectPick.Card.Id + " roll=" + roll + " idx=" + idxExpect + "/" + n + " candsTopDown=[" + JoinIds(candsTopDown) + "]");
        Ok(JoinIds(ps.Deck) == ExpectDeckMinus(deck, expectPick) && ps.Deck.Count == deck.Count - 1, id + ".deck.removedPickOnly.orderPreserved.noShuffle",
           "deck=[" + JoinIds(ps.Deck) + "] want=[" + ExpectDeckMinus(deck, expectPick) + "]");
        Ok(ps.Discard.Count == 0 && ps.Fatigue == f0 && ps.Warlord.Health == w0, id + ".ownDiscardEmpty.noFatigue.noDamage", "discard=[" + JoinIds(ps.Discard) + "] fatigue=" + ps.Fatigue + " hp=" + ps.Warlord.Health);
        Ok(JoinIds(os.Deck) == oppBefore && os.Hand.Count == 0 && os.Discard.Count == 0 && os.Warlord.Health == ow0 && os.Fatigue == of0, id + ".opponent.deckHandDiscardUntouched", "oppDeck=[" + JoinIds(os.Deck) + "] oppHand=" + os.Hand.Count + " oppFatigue=" + os.Fatigue + "/" + of0);
        Ok(expectPick.DrawnThisTurn && !RuleCore.IsDeckDrawing(ctx, expectPick), id + ".pick.markedDrawnThisTurn.notDeckDrawing", "drawnThisTurn=" + expectPick.DrawnThisTurn + " stillMarked16=" + RuleCore.IsDeckDrawing(ctx, expectPick));
        Ok(JoinIds(ps.Hand).IndexOf(expectPick.Card.Id, StringComparison.Ordinal) >= 0 && expectPick.Card.Id.StartsWith("B473W2_" + id + "_", StringComparison.Ordinal), id + ".pick.isSyntheticCandidate.notTriggerCarrier", "pick=" + expectPick.Card.Id);
    }

    // ==================================================================
    //  正例 · DA2 targetSelectMethod=7：跳过顶上的战术，取从顶往下第一张随从；不掷骰
    // ==================================================================
    static void PositiveDeterministicNext(List<CardDef> pool, string id, string keyword)
    {
        var card = Get(pool, id);
        ResetCounters();
        var ctx = Ctx(pool, seed: 11); var ps = ctx.Players[0]; var os = ctx.Players[1];
        int slot; var carrier = Put(ctx, card, 0, out slot);
        Ok(carrier != null, id + ".carrier.deployed", "slot=" + slot);
        var u0 = UnitFiller("B473W2_DA2_U0"); var tmid = TacticFiller("B473W2_DA2_TMID"); var u1 = UnitFiller("B473W2_DA2_U1"); var stop = TacticFiller("B473W2_DA2_STOP");
        var deck = AddDeck(ctx, ps, u0, tmid, u1, stop);   // 底→顶：U0,Tmid,U1,Stop(顶=战术)
        var expectPick = deck[2];                            // U1 = 从顶往下第一张随从（不是顶牌 Stop，也不是最底 U0）
        var oppA = UnitFiller("B473W2_DA2_OPP0"); var oppDeck = AddDeck(ctx, os, oppA);
        string oppBefore = JoinIds(oppDeck);
        int w0 = ps.Warlord.Health, f0 = ps.Fatigue;
        ResetCounters();
        bool fired = FireKeyword(ctx, carrier, keyword, slot);
        Covered.Add(id);
        Ok(fired && DrawExec == 1 && DhExec == 0 && PilotExec == 0, id + "." + keyword + ".structured.once.onlyOwner",
           "fired=" + fired + " b06=" + DrawExec + " dh=" + DhExec + " pilot=" + PilotExec);
        Ok(ctx.RandomNumbersIndex == 0, id + ".rng.notConsumed.targetSelectMethod7", "cursor=" + ctx.RandomNumbersIndex);
        Ok(ps.Hand.Count == 1 && ReferenceEquals(ps.Hand[0], expectPick), id + ".hand.nextTroopFromTop.skipTopStratagem",
           "hand=[" + JoinIds(ps.Hand) + "] want=" + expectPick.Card.Id + " topWas=" + deck[deck.Count - 1].Card.Id);
        Ok(JoinIds(ps.Deck) == ExpectDeckMinus(deck, expectPick) && ps.Deck.Count == deck.Count - 1, id + ".deck.removedNextTroopOnly.orderPreserved.noShuffle",
           "deck=[" + JoinIds(ps.Deck) + "] want=[" + ExpectDeckMinus(deck, expectPick) + "]");
        Ok(ps.Discard.Count == 0 && ps.Fatigue == f0 && ps.Warlord.Health == w0 && JoinIds(os.Deck) == oppBefore && os.Hand.Count == 0, id + ".zones.onlyOwnHandGained.opponentUntouched",
           "discard=[" + JoinIds(ps.Discard) + "] fatigue=" + ps.Fatigue + " oppDeck=[" + JoinIds(os.Deck) + "] oppHand=" + os.Hand.Count);
        Ok(expectPick.DrawnThisTurn && !RuleCore.IsDeckDrawing(ctx, expectPick), id + ".pick.markedDrawnThisTurn.notDeckDrawing", "drawnThisTurn=" + expectPick.DrawnThisTurn);
    }

    // ==================================================================
    //  边界：候选数 == maxTargets == 1 ⇒ 原样取那一张、不掷骰（随机行）
    // ==================================================================
    static void BoundarySingleCandidateNoRng(List<CardDef> pool)
    {
        // AM36：牌库 3 张里只有 1 张战术，且它在中间；上下都是随从。
        {
            var card = Get(pool, "AM36");
            ResetCounters();
            var ctx = Ctx(pool, seed: 3); var ps = ctx.Players[0];
            int slot; var carrier = Put(ctx, card, 0, out slot);
            var u0 = UnitFiller("B473W2_S_AM_U0"); var tsolo = TacticFiller("B473W2_S_AM_TSOLO"); var u1 = UnitFiller("B473W2_S_AM_U1");
            var deck = AddDeck(ctx, ps, u0, tsolo, u1);
            int rngBase = ctx.RandomNumbersIndex;
            ResetCounters();
            bool fired = FireKeyword(ctx, carrier, "regiment", slot);
            Ok(fired && DrawExec == 1, "EDGE.AM36.singleCandidate.structuredOnce", "fired=" + fired + " b06=" + DrawExec);
            Ok(ps.Hand.Count == 1 && ReferenceEquals(ps.Hand[0], deck[1]) && JoinIds(ps.Deck) == ExpectDeckMinus(deck, deck[1]), "EDGE.AM36.singleCandidate.drawnIt.noShuffle",
               "hand=[" + JoinIds(ps.Hand) + "] deck=[" + JoinIds(ps.Deck) + "]");
            Ok(ctx.RandomNumbersIndex == rngBase, "EDGE.AM36.singleCandidate.noRngConsumed", "cursor=" + ctx.RandomNumbersIndex + " base=" + rngBase);
        }
        // EC15：3 张里只有 1 张 Daemon（中间），其余是 vehicle / tactic。
        {
            var card = Get(pool, "EC15");
            ResetCounters();
            var ctx = Ctx(pool, seed: 3); var ps = ctx.Players[0];
            int slot; var carrier = Put(ctx, card, 0, out slot);
            var v0 = UnitFiller("B473W2_S_EC_V0", 10); var dsolo = UnitFiller("B473W2_S_EC_DSOLO", 40); var v1 = UnitFiller("B473W2_S_EC_V1", 10);
            var deck = AddDeck(ctx, ps, v0, dsolo, v1);
            int rngBase = ctx.RandomNumbersIndex;
            ResetCounters();
            bool fired = FireKeyword(ctx, carrier, "cruelty", slot);
            Ok(fired && DrawExec == 1, "EDGE.EC15.singleCandidate.structuredOnce", "fired=" + fired + " b06=" + DrawExec);
            Ok(ps.Hand.Count == 1 && ReferenceEquals(ps.Hand[0], deck[1]) && JoinIds(ps.Deck) == ExpectDeckMinus(deck, deck[1]), "EDGE.EC15.singleCandidate.drawnIt.noShuffle",
               "hand=[" + JoinIds(ps.Hand) + "] deck=[" + JoinIds(ps.Deck) + "]");
            Ok(ctx.RandomNumbersIndex == rngBase, "EDGE.EC15.singleCandidate.noRngConsumed", "cursor=" + ctx.RandomNumbersIndex + " base=" + rngBase);
        }
    }

    // ==================================================================
    //  边界：无合格候选（非空牌库）与空牌库 ⇒ 一张都不抽、不疲劳、不耗 RNG、不洗牌
    // ==================================================================
    static void BoundaryNoCandidateAndEmptyDeck(List<CardDef> pool)
    {
        foreach (var r in Matrix)
        {
            string id = r[0], kw = r[1]; bool isSpell = r[8] == "1";
            // (a) 非空牌库但无合格候选
            {
                var card = Get(pool, id);
                ResetCounters();
                var ctx = Ctx(pool, seed: 5); var ps = ctx.Players[0]; var os = ctx.Players[1];
                int slot; var carrier = Put(ctx, card, 0, out slot);
                List<CardInstance> deck;
                if (isSpell)
                {
                    deck = AddDeck(ctx, ps, UnitFiller("B473W2_NC_" + id + "_U0"), UnitFiller("B473W2_NC_" + id + "_U1", 40), UnitFiller("B473W2_NC_" + id + "_U2", 10));
                }
                else if (id == "EC15")
                {
                    deck = AddDeck(ctx, ps, UnitFiller("B473W2_NC_EC_V0", 10), TacticFiller("B473W2_NC_EC_TAC"), UnitFiller("B473W2_NC_EC_I", 5));
                }
                else
                {
                    deck = AddDeck(ctx, ps, TacticFiller("B473W2_NC_DA_T0"), TacticFiller("B473W2_NC_DA_T1"), TacticFiller("B473W2_NC_DA_T2"));
                }
                string before = JoinIds(deck); int w0 = ps.Warlord.Health, f0 = ps.Fatigue; int rngBase = ctx.RandomNumbersIndex;
                ResetCounters();
                bool fired = FireKeyword(ctx, carrier, kw, slot);
                Ok(fired && DrawExec == 1 && ps.Hand.Count == 0 && JoinIds(ps.Deck) == before && ps.Deck.Count == deck.Count && ps.Discard.Count == 0
                   && ps.Fatigue == f0 && ps.Warlord.Health == w0 && ctx.RandomNumbersIndex == rngBase && os.Hand.Count == 0,
                   "EDGE." + id + ".noQualifyingCandidate.drawsNothing.noFatigue.noRng.noShuffle",
                   "fired=" + fired + " b06=" + DrawExec + " hand=[" + JoinIds(ps.Hand) + "] deck=[" + JoinIds(ps.Deck) + "] fatigue=" + ps.Fatigue + "/" + f0 + " hp=" + ps.Warlord.Health + "/" + w0 + " cursor=" + ctx.RandomNumbersIndex + "/" + rngBase);
            }
            // (b) 空牌库：不抽顶、不疲劳（与「普通抽牌顶」相反 —— 原版没有 target 就没有 AddDrawSpecificCard 动作）
            {
                var card = Get(pool, id);
                ResetCounters();
                var ctx = Ctx(pool, seed: 5); var ps = ctx.Players[0];
                int slot; var carrier = Put(ctx, card, 0, out slot);
                int w0 = ps.Warlord.Health, f0 = ps.Fatigue; int rngBase = ctx.RandomNumbersIndex;
                ResetCounters();
                bool fired = FireKeyword(ctx, carrier, kw, slot);
                Ok(fired && DrawExec == 1 && ps.Hand.Count == 0 && ps.Deck.Count == 0 && ps.Discard.Count == 0 && ps.Fatigue == f0 && ps.Warlord.Health == w0 && ctx.RandomNumbersIndex == rngBase,
                   "EDGE." + id + ".emptyDeck.noDrawTop.noFatigue",
                   "fired=" + fired + " b06=" + DrawExec + " hand=" + ps.Hand.Count + " fatigue=" + ps.Fatigue + "/" + f0 + " hp=" + ps.Warlord.Health + "/" + w0 + " cursor=" + ctx.RandomNumbersIndex + "/" + rngBase);
            }
        }
    }

    // ==================================================================
    //  边界：手牌已满 ⇒ 抽到的那张（刚抽的）进墓地、手牌一张不动、牌库照常少了它
    // ==================================================================
    static void BoundaryHandFull(List<CardDef> pool)
    {
        var card = Get(pool, "AM36");
        ResetCounters();
        var ctx = Ctx(pool, seed: 11); var ps = ctx.Players[0];
        int slot; var carrier = Put(ctx, card, 0, out slot);
        int limit = ctx.Vars.handLimit;
        for (int i = 0; i < limit; i++) ps.Hand.Add(ctx.NewInstance(UnitFiller("B473W2_HF_PRE_" + i)));
        int hBefore = ps.Hand.Count;
        var t0 = TacticFiller("B473W2_HF_T0"); var t1 = TacticFiller("B473W2_HF_T1"); var t2 = TacticFiller("B473W2_HF_T2");
        var deck = AddDeck(ctx, ps, t0, t1, t2);   // 全合格：顶→底 T2,T1,T0
        var cands = new List<CardInstance> { deck[2], deck[1], deck[0] };
        int rngBase = ctx.RandomNumbersIndex;
        int roll = ctx.RandomNumbers[rngBase % ctx.RandomNumbers.Length];
        var expectPick = cands[roll % 3];
        string preHand = JoinIds(ps.Hand);
        ResetCounters();
        bool fired = FireKeyword(ctx, carrier, "regiment", slot);
        Ok(fired && DrawExec == 1 && hBefore == limit, "EDGE.AM36.handFull.structuredOnce", "fired=" + fired + " b06=" + DrawExec + " handBefore=" + hBefore + "/" + limit);
        Ok(ps.Hand.Count == limit && JoinIds(ps.Hand) == preHand && !HasCard(ps.Hand, expectPick.Card.Id), "EDGE.AM36.handFull.existingHandUntouched.drawnCardNeverEntersHand",
           "hand=" + ps.Hand.Count + "/" + limit + " picked=" + expectPick.Card.Id + " pickedInHand=" + HasCard(ps.Hand, expectPick.Card.Id));
        Ok(ps.Discard.Count == 1 && ReferenceEquals(ps.Discard[0], expectPick) && JoinIds(ps.Deck) == ExpectDeckMinus(deck, expectPick),
           "EDGE.AM36.handFull.overflowDrawnCardToCemetery.deckMinusPick",
           "discard=[" + JoinIds(ps.Discard) + "] want=" + expectPick.Card.Id + " deck=[" + JoinIds(ps.Deck) + "]");
        Ok(ctx.RandomNumbersIndex == rngBase + 1 && !RuleCore.IsDeckDrawing(ctx, expectPick), "EDGE.AM36.handFull.rngOnce.markCleared", "cursor=" + ctx.RandomNumbersIndex + " base=" + rngBase + " roll=" + roll + " stillMarked16=" + RuleCore.IsDeckDrawing(ctx, expectPick));
    }

    // ==================================================================
    //  边界：随机行的种子 —— 同种子两次同结果；跨若干种子能取到不同候选（非固定取顶/底）
    // ==================================================================
    static string RunRandomPickOnce(List<CardDef> pool, string id, string keyword, int seed, out int cursor)
    {
        var card = Get(pool, id);
        ResetCounters();
        var ctx = Ctx(pool, seed: seed); var ps = ctx.Players[0];
        int slot; var carrier = Put(ctx, card, 0, out slot);
        bool isSpell = Row(id)[8] == "1";
        AddDeck(ctx, ps, isSpell
            ? new[] { UnitFiller("K_U0"), TacticFiller("K_T0"), TacticFiller("K_T1"), TacticFiller("K_T2") }
            : new[] { UnitFiller("K_V0", 10), UnitFiller("K_D0", 40), UnitFiller("K_D1", 40), UnitFiller("K_D2", 40) });
        int rngBase = ctx.RandomNumbersIndex;
        ResetCounters();
        FireKeyword(ctx, carrier, keyword, slot);
        cursor = ctx.RandomNumbersIndex - rngBase;
        return ps.Hand.Count == 1 ? ps.Hand[0].Card.Id : "(hand" + ps.Hand.Count + ")";
    }

    static void BoundarySeedDeterminism(List<CardDef> pool)
    {
        foreach (var pair in new[] { new[] { "AM36", "regiment" }, new[] { "EC15", "cruelty" } })
        {
            string id = pair[0], kw = pair[1];
            int c1, c2;
            string a = RunRandomPickOnce(pool, id, kw, 11, out c1);
            string a2 = RunRandomPickOnce(pool, id, kw, 11, out c2);
            Ok(a == a2 && c1 == 1 && c2 == 1 && a.StartsWith("K_T", StringComparison.Ordinal) || (id == "EC15" && a == a2 && c1 == 1 && c2 == 1 && a.StartsWith("K_D", StringComparison.Ordinal)),
               "EDGE." + id + ".seed11.reproducible", "run1=" + a + " run2=" + a2 + " cursor=" + c1 + "/" + c2);
            var seen = new HashSet<string>(StringComparer.Ordinal); bool cursorsOk = true;
            for (int s = 0; s < 12; s++)
            {
                int c; var p = RunRandomPickOnce(pool, id, kw, s, out c);
                seen.Add(p); cursorsOk &= c == 1;
            }
            Ok(cursorsOk && seen.Count >= 2, "EDGE." + id + ".acrossSeeds.notFixedTopOrBottom", "distinct=" + seen.Count + " picks=[" + string.Join(",", seen.OrderBy(x => x, StringComparer.Ordinal)) + "]");
            // 跨种子不变量（只强化、不降阈值）：12 个 seed 的每次随机结果都必须落在合法合格候选集内，且「候选表首位(顶) / 中间 / 末位(底)」三种位置都能出现。
            // 候选取自牌库顶→底：K_T2 是顶位候选、K_T1 中间、K_T0 底位候选（Daemon 同为 D2/D1/D0）。三个位置全覆盖 = 随机性良好；旧版「不能同时含顶与底」的布尔在全覆盖时反红，是断言写反了（首次主树实跑读数 picks=[K_T0,K_T1,K_T2] / [K_D0,K_D1,K_D2]）。
            string topId = isSpellId(id) ? "K_T2" : "K_D2", midId = isSpellId(id) ? "K_T1" : "K_D1", botId = isSpellId(id) ? "K_T0" : "K_D0";
            var legalIds = new HashSet<string>(StringComparer.Ordinal) { topId, midId, botId };
            bool allLegal = seen.Count > 0 && seen.All(x => legalIds.Contains(x));
            bool topSeen = seen.Contains(topId), midSeen = seen.Contains(midId), botSeen = seen.Contains(botId);
            Ok(allLegal && topSeen && midSeen && botSeen, "EDGE." + id + ".acrossSeeds.allLegalAndAllPositionsReachable",
               "picks=[" + string.Join(",", seen.OrderBy(x => x, StringComparer.Ordinal)) + "] legal=[" + topId + "," + midId + "," + botId + "] covered top/mid/bottom=" + topSeen + "/" + midSeen + "/" + botSeen + " allLegal=" + allLegal);
        }
    }

    static bool isSpellId(string id) { return Row(id)[8] == "1"; }

    // ==================================================================
    //  负例：同族未接管仍走旧路（B06 计数 0）；拥有卡的非本行关键词不归本行；旧 pilot/DH 不动
    // ==================================================================
    static void SectionNegatives(List<CardDef> pool)
    {
        // SW19 Iron Priest：同名 Rally 抽 Vehicle，truth 的 buff 格非空（残留）⇒ 本波刻意不纳；真实触发仍走旧路，B06 计数必须 0。
        var sw19 = Get(pool, "SW19");
        Ok(sw19 != null && !RuleCore.StructuredDrawDeckOwnsKeywordForTest(sw19, "rally"), "NEG.SW19.rally.payloadResidue.notOwnedByB06", "present=" + (sw19 != null));
        if (sw19 != null)
        {
            ResetCounters();
            var ctx = Ctx(pool, seed: 7); var ps = ctx.Players[0];
            int slot; var carrier = Put(ctx, sw19, 0, out slot);
            AddDeck(ctx, ps, UnitFiller("B473W2_NEGSW19_V0", 10), TacticFiller("B473W2_NEGSW19_T"), UnitFiller("B473W2_NEGSW19_V1", 10));
            ResetCounters();
            bool fired = FireKeyword(ctx, carrier, "rally", slot);
            Ok(carrier != null && DrawExec == 0 && DhExec == 0 && PilotExec == 0, "NEG.SW19.rally.realTrigger.legacyRuns.B06zero",
               "slot=" + slot + " fired=" + fired + " b06=" + DrawExec + " dh=" + DhExec + " pilot=" + PilotExec + " hand=[" + JoinIds(ps.Hand) + "] deckCount=" + ps.Deck.Count);
        }

        // AM36 的另一个关键词 Duty（旧路里另有正文）：不归本行结构化 ⇒ 即使能触发，B06 计数 0。
        {
            var am36 = Get(pool, "AM36");
            ResetCounters();
            var ctx = Ctx(pool, seed: 7); var ps = ctx.Players[0];
            int slot; var carrier = Put(ctx, am36, 0, out slot);
            var t0 = TacticFiller("B473W2_NEGAM_T0"); var t1 = TacticFiller("B473W2_NEGAM_T1");
            var deck = AddDeck(ctx, ps, t0, t1); string before = JoinIds(deck);
            ResetCounters();
            bool fired = FireKeyword(ctx, carrier, "duty", slot);
            Ok(carrier != null && DrawExec == 0 && JoinIds(ps.Deck) == before && ps.Hand.Count == 0, "NEG.AM36.duty.notOwnedByB06.noDrawFromThisLane",
               "fired=" + fired + " b06=" + DrawExec + " deck=[" + JoinIds(ps.Deck) + "] hand=[" + JoinIds(ps.Hand) + "]");
        }
        // DA2 的 Talent 关键词与 EC15 的 Flying：都不是本行通道 ⇒ B06 不接管。
        var da2 = Get(pool, "DA2"); var ec15 = Get(pool, "EC15");
        Ok(da2 != null && !RuleCore.StructuredDrawDeckOwnsKeywordForTest(da2, "talent") && !RuleCore.StructuredDrawDeckOwnsKeywordForTest(da2, "agenda") && !RuleCore.StructuredDrawDeckOwnsKeywordForTest(da2, "rally"),
           "NEG.DA2.otherChannels.notOwnedByB06", "talent/agenda/rally all false");
        Ok(ec15 != null && !RuleCore.StructuredDrawDeckOwnsKeywordForTest(ec15, "flying") && !RuleCore.StructuredDrawDeckOwnsKeywordForTest(ec15, "rally"),
           "NEG.EC15.otherChannels.notOwnedByB06", "flying/rally both false");
    }

    // ==================================================================
    //  回归：波 1 的 UM36（战术正文路纯抽 2）仍由同一 B06 计数执行一次
    // ==================================================================
    static void Wave1Regression(List<CardDef> pool)
    {
        var card = Get(pool, "UM36");
        ResetCounters();
        var ctx = Ctx(pool); var ps = ctx.Players[0];
        ps.Hand.Add(ctx.NewInstance(card));
        var d0 = UnitFiller("B473W2_R_UM36_D0"); var d1 = UnitFiller("B473W2_R_UM36_D1"); var d2 = UnitFiller("B473W2_R_UM36_D2"); var d3 = UnitFiller("B473W2_R_UM36_D3");
        AddDeck(ctx, ps, d0, d1, d2, d3);   // 顶 = D3，其次 D2
        int code = RuleCore.PlayCard(ctx, 0, 0, -1, null);
        RuleCore.PumpActionQueues(ctx);
        Ok(card != null && code == RuleCodes.OK && DrawExec == 1 && DhExec == 0 && PilotExec == 0 && ps.Hand.Count == 2 && ps.Hand[0].Card.Id == "B473W2_R_UM36_D3" && ps.Hand[1].Card.Id == "B473W2_R_UM36_D2",
           "REG.UM36.wave1.tacticBodyStillOwnedAndDrawsTop2", "present=" + (card != null) + " code=" + code + " b06=" + DrawExec + " dh=" + DhExec + " pilot=" + PilotExec + " hand=[" + JoinIds(ps.Hand) + "]");
    }

    // ==================================================================
    //  形状漂移：只改 cards_truth 内存副本 → owner 必须 false；漂移态真实触发 B06 计数 0（旧路照跑）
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

    static bool DriftRejected(List<CardDef> pool, string original, string id, string keyword, string find, string replace, string label, out string detail)
    {
        detail = "";
        string mutated = ReplaceInCard(original, id, find, replace);
        if (string.IsNullOrEmpty(mutated) || mutated == original) { detail = "fixture mutation not found: " + find; return false; }
        try
        {
            bool installed = CardAbilitiesTruth.InstallFromJson(mutated);
            var card = Get(pool, id);
            bool owned = card != null && RuleCore.StructuredDrawDeckOwnsKeywordForTest(card, keyword);
            detail = "installed=" + installed + " owned=" + owned + " label=" + label;
            return installed && card != null && !owned;
        }
        finally
        {
            CardAbilitiesTruth.InstallFromJson(original);
        }
    }

    static void DriftFallback(List<CardDef> pool, string original, string id, string keyword, string find, string replace, string label)
    {
        string mutated = ReplaceInCard(original, id, find, replace);
        if (string.IsNullOrEmpty(mutated) || mutated == original) { Ok(false, "DRIFT." + id + ".fallback.fixtureMutation", label + " not found"); return; }
        try
        {
            bool installed = CardAbilitiesTruth.InstallFromJson(mutated);
            var card = Get(pool, id);
            ResetCounters();
            var ctx = Ctx(pool, seed: 13); var ps = ctx.Players[0];
            int slot; var carrier = Put(ctx, card, 0, out slot);
            // 给足合格牌，旧路若真跑有东西可抽（不锁旧路结果，只锁 B06 不双跑）。
            AddDeck(ctx, ps, TacticFiller("B473W2_DF_" + id + "_T0"), TacticFiller("B473W2_DF_" + id + "_T1"), UnitFiller("B473W2_DF_" + id + "_U0", 40), UnitFiller("B473W2_DF_" + id + "_U1", 40));
            ResetCounters();
            bool fired = FireKeyword(ctx, carrier, keyword, slot);
            Ok(installed && card != null && carrier != null && DrawExec == 0, "DRIFT." + id + ".fallback.realTrigger.oldPath.B06zero",
               "label=" + label + " installed=" + installed + " slot=" + slot + " fired=" + fired + " b06=" + DrawExec + " dh=" + DhExec + " pilot=" + PilotExec + " hand=[" + JoinIds(ps.Hand) + "] deckCount=" + ps.Deck.Count);
        }
        finally
        {
            CardAbilitiesTruth.InstallFromJson(original);
        }
    }

    static void SectionDrift(List<CardDef> pool, string original)
    {
        string detail;
        // ── AM36（regiment / 301）──
        Ok(DriftRejected(pool, original, "AM36", "regiment", "\"trigger\":301,\"abilityContext\":40", "\"trigger\":302,\"abilityContext\":40", "trigger 301->302", out detail), "DRIFT.AM36.trigger.notOwned", detail);
        Ok(DriftRejected(pool, original, "AM36", "regiment", "\"abilityContext\":40", "\"abilityContext\":0", "abilityContext 40->0", out detail), "DRIFT.AM36.abilityContext.notOwned", detail);
        Ok(DriftRejected(pool, original, "AM36", "regiment", "\"playersAffected\":10,\"targetCriteria\":{\"targetsAffected\":65", "\"playersAffected\":20,\"targetCriteria\":{\"targetsAffected\":65", "pa 10->20", out detail), "DRIFT.AM36.pa10to20.notOwned", detail);
        Ok(DriftRejected(pool, original, "AM36", "regiment", "\"includeSpells\":1,\"maxTargets\":1}}", "\"includeSpells\":0,\"maxTargets\":1}}", "includeSpells 1->0", out detail), "DRIFT.AM36.includeSpells0.notOwned", detail);
        Ok(DriftRejected(pool, original, "AM36", "regiment", "\"targetsAffected\":65,\"friendlyUnits\":1,\"includeSpells\":1,\"maxTargets\":1}}", "\"targetsAffected\":65,\"friendlyUnits\":1,\"includeSpells\":1,\"maxTargets\":1,\"selectFromChooseResolution\":1}}", "add selectFromChooseResolution", out detail), "DRIFT.AM36.addSelectFlag.notOwned", detail);
        Ok(DriftRejected(pool, original, "AM36", "regiment", "\"chosenAbility\":0,\"playersAffected\":10,\"targetCriteria\":{\"targetsAffected\":65,\"friendlyUnits\":1,\"includeSpells\":1,\"maxTargets\":1}}", "\"chosenAbility\":0,\"playersAffected\":10,\"targetCriteria\":{\"targetsAffected\":65,\"friendlyUnits\":1,\"includeSpells\":1,\"maxTargets\":1},\"buff\":{\"buffType\":1,\"meleeAttackChange\":1}}", "add buff payload", out detail), "DRIFT.AM36.extraBuffPayload.notOwned", detail);
        Ok(DriftRejected(pool, original, "AM36", "regiment", "\"maxTargets\":1}}]}],\"activeAbility\"", "\"maxTargets\":1}},{\"chosenAbility\":0,\"playersAffected\":10}]}],\"activeAbility\"", "add second logic row", out detail), "DRIFT.AM36.secondLogicRow.notOwned", detail);
        // ── DA2（slay / 120 / ab2）──
        Ok(DriftRejected(pool, original, "DA2", "slay", "\"targetSelectMethod\":7", "\"targetSelectMethod\":0", "targetSelectMethod 7->0", out detail), "DRIFT.DA2.selectMethod7to0.notOwned", detail);
        Ok(DriftRejected(pool, original, "DA2", "slay", "\"targetsAffected\":65,\"friendlyUnits\":1,\"includeMinions\":1,\"maxTargets\":1,\"targetSelectMethod\":7", "\"targetsAffected\":65,\"friendlyUnits\":1,\"includeMinions\":0,\"maxTargets\":1,\"targetSelectMethod\":7", "includeMinions 1->0", out detail), "DRIFT.DA2.includeMinions0.notOwned", detail);
        Ok(DriftRejected(pool, original, "DA2", "slay", "\"targetsAffected\":65,\"friendlyUnits\":1,\"includeMinions\":1,\"maxTargets\":1,\"targetSelectMethod\":7", "\"targetsAffected\":10,\"friendlyUnits\":1,\"includeMinions\":1,\"maxTargets\":1,\"targetSelectMethod\":7", "ta 65->10", out detail), "DRIFT.DA2.ta65to10.notOwned", detail);
        Ok(DriftRejected(pool, original, "DA2", "slay", "{\"trigger\":120,\"logic\":[{\"chosenAbility\":0", "{\"trigger\":121,\"logic\":[{\"chosenAbility\":0", "trigger 120->121", out detail), "DRIFT.DA2.trigger.notOwned", detail);
        Ok(DriftRejected(pool, original, "DA2", "slay", "\"chosenAbility\":0,\"targetCriteria\":{\"targetsAffected\":65,\"friendlyUnits\":1,\"includeMinions\":1,\"maxTargets\":1,\"targetSelectMethod\":7}}", "\"chosenAbility\":0,\"targetCriteria\":{\"targetsAffected\":65,\"friendlyUnits\":1,\"includeMinions\":1,\"maxTargets\":1,\"targetSelectMethod\":7},\"damage\":{\"minDamage\":1,\"maxDamage\":1}}", "add damage payload", out detail), "DRIFT.DA2.extraDamagePayload.notOwned", detail);
        // ── EC15（cruelty / 720）──
        Ok(DriftRejected(pool, original, "EC15", "cruelty", "{\"trigger\":720,\"logic\":[{\"chosenAbility\":0", "{\"trigger\":721,\"logic\":[{\"chosenAbility\":0", "trigger 720->721", out detail), "DRIFT.EC15.trigger.notOwned", detail);
        Ok(DriftRejected(pool, original, "EC15", "cruelty", "\"targetsAffected\":65,\"friendlyUnits\":1,\"includeMinions\":1,\"keywordFilter\":40,\"maxTargets\":1", "\"targetsAffected\":65,\"friendlyUnits\":1,\"includeMinions\":1,\"keywordFilter\":10,\"maxTargets\":1", "keywordFilter 40->10", out detail), "DRIFT.EC15.keywordFilter.notOwned", detail);
        Ok(DriftRejected(pool, original, "EC15", "cruelty", "\"targetsAffected\":65,\"friendlyUnits\":1,\"includeMinions\":1,\"keywordFilter\":40,\"maxTargets\":1", "\"targetsAffected\":65,\"friendlyUnits\":1,\"includeMinions\":0,\"keywordFilter\":40,\"maxTargets\":1", "includeMinions 1->0", out detail), "DRIFT.EC15.includeMinions0.notOwned", detail);
        Ok(DriftRejected(pool, original, "EC15", "cruelty", "\"chosenAbility\":0,\"targetCriteria\":{\"targetsAffected\":65,\"friendlyUnits\":1,\"includeMinions\":1,\"keywordFilter\":40,\"maxTargets\":1}}", "\"chosenAbility\":0,\"targetCriteria\":{\"targetsAffected\":65,\"friendlyUnits\":1,\"includeMinions\":1,\"keywordFilter\":40,\"maxTargets\":1},\"handBuff\":{\"playersAffected\":10}}", "add handBuff payload", out detail), "DRIFT.EC15.extraHandBuffPayload.notOwned", detail);
        Ok(DriftRejected(pool, original, "EC15", "cruelty", "{\"trigger\":720,\"logic\":[{\"chosenAbility\":0,\"targetCriteria\"", "{\"trigger\":720,\"logic\":[{\"chosenAbility\":0,\"playersAffected\":20,\"targetCriteria\"", "inject playersAffected 20", out detail), "DRIFT.EC15.pa0to20.notOwned", detail);

        bool restored = true;
        foreach (var r in Matrix) { var c = Get(pool, r[0]); restored &= c != null && RuleCore.StructuredDrawDeckOwnsKeywordForTest(c, r[1]); }
        Ok(restored, "DRIFT.restored.ownerAgain", "restored=" + restored);

        DriftFallback(pool, original, "AM36", "regiment", "\"abilityContext\":40", "\"abilityContext\":0", "abilityContext 40->0");
        DriftFallback(pool, original, "DA2", "slay", "\"targetSelectMethod\":7", "\"targetSelectMethod\":0", "targetSelectMethod 7->0");
        DriftFallback(pool, original, "EC15", "cruelty", "\"keywordFilter\":40,\"maxTargets\":1", "\"keywordFilter\":10,\"maxTargets\":1", "keywordFilter 40->10");
    }
}
