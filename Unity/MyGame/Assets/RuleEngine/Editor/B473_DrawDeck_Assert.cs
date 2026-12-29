// B473_DrawDeck_Assert.cs — 会话 473 · B06「抽牌/牌库流转族」波 1 Editor 断言
//
// 覆盖：Core/StructuredAbility_DrawDeck.cs 的 1 行 / 1 卡结构化直派（trigger0 正文 · 纯抽牌 · pa=10 · fm=0/N）。
//   · DATA：1 张真池战术核对 truth 形状、owner 只归 B06、与 B02/pilot 不相交；非本表形状的 B06 卡一张都不被接管。
//   · 正例（全部走真实生产入口，不直调内部执行器）：
//       RuleCore.PlayCard(手牌战术, slot -1) → PlayTacticCore → PlayTacticBodyDeferred → RunTacticBodyOpsWithDrawDeckOwner → RuleCore.Draw
//       UM36 fm=2 ⇒ 己方抽 2；手牌顺序 = 牌库顶起逐张（D4,D3）、牌库余数/对手区不变。
//   · 单 owner 灭自证：每例断言 StructuredDrawDeckExecutionsForTest == 1 且 B02/DH 与第一代 pilot 计数 == 0；
//       若命中后旧 ResolveOps 又跑一次 ⇒ 抽牌数/手牌数翻倍或计数 ≠1 ⇒ 红。
//   · 边界（复用 RuleCore.Draw 既有原语，本文件不另定规则）：
//       手牌上限：UM36 在 上限-1 张手牌时打两张，第一张进手、第二张（刚抽的那张）直接进弃牌堆；
//       空牌库：UM36 两次都抽空 ⇒ 每次 Fatigue 先 +1、再按递增后的当前值伤害督军（夹具起手已累计 f0=3 ⇒ 吃 4+5=9）；
//         断言按实测基线 f0 写成 `hp == w0 − ((f0+1)+(f0+2))`，不写死从 1 起算；手牌/牌库仍为空。
//   · 负例：AM54（draw3 + ca380 + ca320 连段）、ASH53（纯抽牌正文但接 Spirit5 付费组/触发600，刻意留旧路）、
//       Master Tactician（truth 正文纯 draw1，但卡面 Codex 条件段在旧 ResolveOps 里，刻意留旧路）、
//       BL51/SW51 等多指令或带兄弟 trigger0 的抽牌战术不被本钩子抢（计数 0，仍旧路）。
//   · 回归：白名单 15 例里的 DA8(Slay→抽1) / UM69(Strike→抽1) 仍归第一代 pilot：真实入口 FireTriggerAtForTest 后 pilot==1、B06==0、抽 1 张。
//   · 形状漂移（真改 Resources/cards_truth 文本再 InstallFromJson，测完还原）：fm 2→3 / pa 10→20 / trigger 0→120 / ca 0→10 /
//       额外 damage 载荷 / 多一条 trigger0 兄弟 ability ⇒ owner 判 false；UM36 在漂移态真实 PlayCard 时 B06 计数 ==0（回落旧路）。
//
// 夹具（如实）：内存 Editor 对局（同 B469 形态）；督军/牌库垫牌用合成白板 CardDef（只让 RuleCore.Draw 有牌可抽），
//   被验的 UM36 与 SW5 均真池真卡；本代理只跑 Roslyn typecheck，**未运行 Unity/Player**；以主对话 Unity batchmode 实跑日志为准。
// 独立运行：Unity -batchmode -projectPath d:/4/Unity/MyGame -executeMethod B473_DrawDeck_Assert.Run -quit -logFile <日志>
using System;
using System.Collections.Generic;
using System.Linq;
using RuleEngine;
using UnityEngine;

public static class B473_DrawDeck_Assert
{
    const string Tag = "[B473DD]";

    public static int Pass { get; private set; }
    public static int Fail { get; private set; }
    /// <summary>矩阵里没有走到「真实入口正例」的行数（正常应为 0）。</summary>
    public static int Gap { get; private set; }

    static readonly HashSet<string> Covered = new HashSet<string>(StringComparer.Ordinal);

    // id, furtherMultiplier, drawCount
    static readonly string[][] Matrix =
    {
        new[] { "UM36",  "2", "2" },                                // 英雄的休息 / Hero's Respite · 抽 2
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
    //  夹具（与 B469_DamageHeal_Assert 同形；只造内存对局，不写盘）
    // ==================================================================
    static CardDef Get(List<CardDef> pool, string id)
    {
        if (pool == null) return null;
        for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].Id == id) return pool[i];
        return null;
    }

    static CardDef Filler(string id)
    {
        return new CardDef(id, id, "unit", "", "common", "Test", 1, 0, 1, 0);
    }

    static BattleContext Ctx(List<CardDef> pool, int seed = 0)
    {
        var d0 = new List<CardDef> { new CardDef("B473_HERO0", "Hero0", "hero", "", null, "Test", 0, 2, 30, 0) };
        var d1 = new List<CardDef> { new CardDef("B473_HERO1", "Hero1", "hero", "", null, "Test", 0, 2, 30, 0) };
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
    }

    static int DrawExec { get { return RuleCore.StructuredDrawDeckExecutionsForTest; } }
    static int DhExec { get { return RuleCore.StructuredDamageHealExecutionsForTest; } }
    static int PilotExec { get { return RuleCore.StructuredPilotExecutionsForTest; } }

    static int PlayTacticReal(BattleContext ctx, int p, int handIdx)
    {
        int code = RuleCore.PlayCard(ctx, p, handIdx, -1, null);
        RuleCore.PumpActionQueues(ctx);
        return code;
    }

    /// <summary>按「先加的在下、后加的在上」铺牌库（RuleCore.Draw 从 Deck 末尾=顶抽）；返回按加入序的 id。</summary>
    static string[] AddDeck(BattleContext ctx, PlayerState ps, string tag, int n)
    {
        var ids = new string[n];
        for (int i = 0; i < n; i++)
        {
            var def = Filler("B473_" + tag + "_D" + i);
            ids[i] = def.Id;
            ps.Deck.Add(ctx.NewInstance(def));
        }
        return ids;
    }

    static string JoinIds(IEnumerable<CardInstance> xs)
    {
        if (xs == null) return "(null)";
        return string.Join(",", xs.Select(c => c == null || c.Card == null ? "?" : c.Card.Id));
    }

    static string ExpectTop(IList<string> added, int drawn)
    {
        var want = new List<string>();
        for (int i = 0; i < drawn; i++) want.Add(added[added.Count - 1 - i]);
        return string.Join(",", want);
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

    static bool DtoPayloadNeutral(CardAbilitiesTruth.LogicDto lg)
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
            Try(delegate { PositiveDraw(pool, "UM36", 5); }, "UM36");
            Try(delegate { EdgeHandFull(pool); }, "EDGE_HANDFULL");
            Try(delegate { EdgeEmptyDeckFatigue(pool); }, "EDGE_FATIGUE");
            Try(delegate { SectionNegatives(pool); }, "NEGATIVE");
            Try(delegate { PilotDrawRegressions(pool); }, "REG_PILOT");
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
    //  DATA：表 / truth 形状 / owner 判定 / 负例卡不被接管
    // ==================================================================
    static void SectionData(List<CardDef> pool)
    {
        Ok(RuleCore.StructuredDrawDeckWhitelistCountForTest == Matrix.Length, "data.whitelist.count",
           "runtime=" + RuleCore.StructuredDrawDeckWhitelistCountForTest + " matrix=" + Matrix.Length);
        var ids = RuleCore.StructuredDrawDeckIdsForTest();
        bool sameSet = ids != null && ids.Length == Matrix.Length;
        if (sameSet) foreach (var r in Matrix) sameSet &= ids.Contains(r[0]);
        Ok(sameSet, "data.whitelist.idsMatchMatrix", "n=" + (ids == null ? -1 : ids.Length));

        foreach (var r in Matrix)
        {
            string id = r[0]; int fm = int.Parse(r[1]), count = int.Parse(r[2]);
            var card = Get(pool, id);
            var t = CardAbilitiesTruth.Find(id);
            bool truthOk = false; string got = "missing";
            if (card != null && t != null && t.abilities != null && t.abilities.Length >= 1 && t.abilities[0] != null)
            {
                var a = t.abilities[0];
                var lg = a.logic != null && a.logic.Length == 1 ? a.logic[0] : null;
                int zeros = 0; for (int i = 0; i < t.abilities.Length; i++) if (t.abilities[i] != null && t.abilities[i].trigger == 0) zeros++;
                bool headerOk = a.trigger == 0 && a.triggerValue == 0 && a.priority == 0 && a.abilityContext == 0 && a.randomAbilityChoice == 0
                                && RuleCore.TruthCriteriaAbsentForTest(a.actingCardCriteria) && RuleCore.TruthCriteriaAbsentForTest(a.targetCriteria)
                                && RuleCore.TruthCriteriaAbsentForTest(a.boardCriteria) && RuleCore.TruthCriteriaAbsentForTest(a.multiCountCriteria);
                bool logicOk = lg != null && lg.chosenAbility == 0 && lg.playersAffected == 10 && lg.furtherMultiplier == fm
                               && lg.chanceOfHappening == 0 && lg.checkIfCasterInPlay == 0
                               && RuleCore.TruthCriteriaAbsentForTest(lg.targetCriteria) && RuleCore.TruthCriteriaAbsentForTest(lg.multiplier)
                               && DtoPayloadNeutral(lg);
                truthOk = zeros == 1 && headerOk && logicOk && count == (fm > 0 ? fm : 1);
                got = "type=" + card.Type + " zeros=" + zeros + " trig=" + a.trigger + " headerOk=" + headerOk + " ca=" + (lg == null ? -99 : lg.chosenAbility)
                    + " pa=" + (lg == null ? -99 : lg.playersAffected) + " fm=" + (lg == null ? -99 : lg.furtherMultiplier) + " logicN=" + (a.logic == null ? -1 : a.logic.Length) + " logicOk=" + logicOk;
            }
            Ok(card != null && card.Type == "tactic" && truthOk, "data.truth." + id, got);

            bool ownT = card != null && RuleCore.StructuredDrawDeckOwnsTacticForTest(card);
            bool ownB = card != null && RuleCore.StructuredDrawDeckOwnsTacticBodyForTest(card, null);
            Ok(ownT && ownB, "data.owner." + id + ".tacticOnly", "ownsTactic=" + ownT + " ownsBody=" + ownB);
            bool dh = card != null && RuleCore.StructuredDamageHealOwnsTacticForTest(card);
            bool pilot = card != null && (RuleCore.StructuredPilotOwnsTriggerForTest(card, 0) || RuleCore.StructuredPilotOwnsKeywordForTest(card, "rally"));
            Ok(!dh && !pilot, "data.disjoint." + id, "dh=" + dh + " oldPilot0=" + pilot);
        }

        // 负例：B06 里其它形状（连段 / 兄弟载荷 / 兄弟 trigger0 / 定向抽牌 / 动态张数 / 单位次生触发）或已归别家的卡，一张都不归本表。
        foreach (var id in new[] { "ASH53", "dcbd28525888ce54aaa93a47ba4de1e6", "AM54", "BL51", "SW51", "EC37", "GSC50", "UM61", "ASH41", "GSC74", "BL48", "AM9", "DA8", "UM69", "AM10", "EC43", "AM57" })
        {
            var c = Get(pool, id);
            bool owned = c != null && (RuleCore.StructuredDrawDeckOwnsTacticForTest(c) || RuleCore.StructuredDrawDeckOwnsTacticBodyForTest(c, null));
            Ok(c != null && !owned, "gate.rejects." + id, "present=" + (c != null) + " owned=" + owned);
        }
    }

    // ==================================================================
    //  正例：真实 PlayCard 战术 → 正文结构化 → RuleCore.Draw
    // ==================================================================
    static void PositiveDraw(List<CardDef> pool, string id, int deckCount)
    {
        int fm = 0, count = 0;
        foreach (var r in Matrix) if (r[0] == id) { fm = int.Parse(r[1]); count = int.Parse(r[2]); }
        var card = Get(pool, id);
        ResetCounters();
        var ctx = Ctx(pool); var ps = ctx.Players[0]; var os = ctx.Players[1];
        ps.Hand.Add(ctx.NewInstance(card));
        var added = AddDeck(ctx, ps, id.Substring(0, Math.Min(4, id.Length)), deckCount);
        int cost = card.Cost;
        int code = PlayTacticReal(ctx, 0, 0);
        Covered.Add(id);
        Ok(code == RuleCodes.OK && ps.Energy == 10 - cost && HasCard(ps.Discard, id),
           id + ".tactic.real.PlayCard.OK", "code=" + code + " energy=" + ps.Energy + " want=" + (10 - cost) + " discard=[" + JoinIds(ps.Discard) + "]");

        Ok(DrawExec == 1 && DhExec == 0 && PilotExec == 0, id + ".structured.once.onlyOwner",
           "draw=" + DrawExec + " dh=" + DhExec + " pilot=" + PilotExec + " fm=" + fm + " wantCount=" + count);

        string wantHand = ExpectTop(added, count);
        string gotHand = JoinIds(ps.Hand);
        Ok(ps.Hand.Count == count && gotHand == wantHand, id + ".ownHand.drew" + count + ".topDownOrder", "hand=[" + gotHand + "] want=[" + wantHand + "]");
        int left = deckCount - count;
        var wantLeft = new List<string>(); for (int i = 0; i < left; i++) wantLeft.Add(added[i]);
        string gotLeft = JoinIds(ps.Deck);
        Ok(ps.Deck.Count == left && gotLeft == string.Join(",", wantLeft), id + ".ownDeck.left" + left + ".orderPreserved", "deck=[" + gotLeft + "] want=[" + string.Join(",", wantLeft) + "]");
        // 只有本张战术进己方墓地（没有额外弃牌 / 手牌上限溢出 / 新造牌）；对手手牌/牌库/弃牌/能量全不动。
        Ok(ps.Discard.Count == 1 && os.Hand.Count == 0 && os.Deck.Count == 0 && os.Discard.Count == 0 && os.Energy == 10,
           id + ".zones.onlyTacticDiscarded.opponentUntouched", "ownDiscard=[" + JoinIds(ps.Discard) + "] oppHand=" + os.Hand.Count + " oppDeck=" + os.Deck.Count + " oppDiscard=" + os.Discard.Count + " oppEnergy=" + os.Energy);
    }

    // ==================================================================
    //  边界：手牌上限（RuleCore.Draw 既有语义；结构化钩子只负责按张数调用它）
    // ==================================================================
    static void EdgeHandFull(List<CardDef> pool)
    {
        var card = Get(pool, "UM36");
        ResetCounters();
        var ctx = Ctx(pool); var ps = ctx.Players[0]; var os = ctx.Players[1];
        int limit = ctx.Vars.handLimit;
        ps.Hand.Add(ctx.NewInstance(card));
        for (int i = 0; i < limit - 1; i++) ps.Hand.Add(ctx.NewInstance(Filler("B473_HF_PRE_" + i)));
        int before = ps.Hand.Count;
        var added = AddDeck(ctx, ps, "HF", 5);   // 顶 = D4，其次 D3
        int code = PlayTacticReal(ctx, 0, 0);
        Ok(code == RuleCodes.OK && before == limit && DrawExec == 1 && DhExec == 0 && PilotExec == 0,
           "EDGE.UM36.handFull.playOK.structuredOnce", "code=" + code + " handBefore=" + before + "/limit" + limit + " draw=" + DrawExec + " dh=" + DhExec + " pilot=" + PilotExec);
        // 打出后手牌 limit-1：第一张 D4 进手（到上限），第二张 D3 满手 ⇒ 刚抽的 D3 直接进弃牌堆，手牌仍 limit。
        Ok(ps.Hand.Count == limit && HasCard(ps.Hand, added[4]) && !HasCard(ps.Hand, added[3]),
           "EDGE.UM36.handFull.firstEnters.secondOverflows", "hand=" + ps.Hand.Count + "/" + limit + " hasTopD4=" + HasCard(ps.Hand, added[4]) + " hasSecondD3=" + HasCard(ps.Hand, added[3]));
        Ok(ps.Discard.Any(c => c != null && c.Card != null && c.Card.Id == added[3]) && HasCard(ps.Discard, "UM36") && ps.Discard.Count == 2,
           "EDGE.UM36.handFull.overflowCardToCemetery", "discard=[" + JoinIds(ps.Discard) + "] wantContains=" + added[3] + "+UM36");
        Ok(ps.Deck.Count == 3 && JoinIds(ps.Deck) == string.Join(",", added[0], added[1], added[2]) && os.Hand.Count == 0,
           "EDGE.UM36.handFull.deckLeft3.orderPreserved", "deck=[" + JoinIds(ps.Deck) + "] oppHand=" + os.Hand.Count);
    }

    // ==================================================================
    //  边界：空牌库 ⇒ 疲劳（RuleCore.Draw 既有语义：每张 +1，再对督军造成等同当前 Fatigue 的伤害）
    // ==================================================================
    static void EdgeEmptyDeckFatigue(List<CardDef> pool)
    {
        var card = Get(pool, "UM36");
        ResetCounters();
        var ctx = Ctx(pool); var ps = ctx.Players[0]; var os = ctx.Players[1];
        int w0 = ps.Warlord.Health, w1 = os.Warlord.Health, f0 = ps.Fatigue;
        ps.Hand.Add(ctx.NewInstance(card));
        // 牌库为空、墓地也为空 ⇒ 不能洗回；UM36 两次抽牌都落到疲劳。
        // 既有 `RuleCore.Draw` / 原版 `_ResolveFatigue_d__587`: **每次空抽先 Fatigue+1，再按递增后的当前 Fatigue 值伤害督军**
        // （`RuleCore.cs:3179 ps.Fatigue++` → `:3212 ApplyFatigueDamage(ctx, Warlord, ps.Fatigue)`；原版 `_ResolveFatigue…:72/95` Increment
        //  → `:110 uVar3=递增后值` → `:134 DamageInfo(量=uVar3)`）。⚠️ 本夹具的合成督军初始牌库为空，`Ctx` 的 NewBattle 起手发牌
        // 已按同一规则累计过疲劳（r1 实跑读数 f0=3），`Ctx` 只清手牌/牌库/弃牌、**不清 Fatigue**；所以这两次是打到 (f0+1) 与 (f0+2)，
        // 合计 2*f0+3（f0=3 ⇒ 4+5=9），不是从 1 起算。这不是 B06 新执行体的额外扣血：执行体只调了两次 `RuleCore.Draw`（Fatigue 3→5 恰 +2）。
        int expectedHp = w0 - ((f0 + 1) + (f0 + 2));
        int code = PlayTacticReal(ctx, 0, 0);
        Ok(code == RuleCodes.OK && DrawExec == 1 && DhExec == 0 && PilotExec == 0,
           "EDGE.UM36.emptyDeck.playOK.structuredOnce", "code=" + code + " draw=" + DrawExec + " dh=" + DhExec + " pilot=" + PilotExec);
        Ok(ps.Fatigue == f0 + 2 && ps.Hand.Count == 0 && ps.Deck.Count == 0 && HasCard(ps.Discard, "UM36") && ps.Discard.Count == 1,
           "EDGE.UM36.emptyDeck.fatiguePlus2.noCardsDrawn", "fatigue=" + ps.Fatigue + " (base " + f0 + ") hand=" + ps.Hand.Count + " deck=" + ps.Deck.Count + " discard=[" + JoinIds(ps.Discard) + "]");
        Ok(ps.Warlord.Health == expectedHp && os.Warlord.Health == w1 && ps.Warlord.Health > 0,
           "EDGE.UM36.emptyDeck.warlordTookNextTwoFatigueValues", "ownWarlord=" + ps.Warlord.Health + " base=" + w0 + " fatigueBase=" + f0 + " hits=" + (f0 + 1) + "+" + (f0 + 2) + " want=" + expectedHp + " oppWarlord=" + os.Warlord.Health);
    }

    // ==================================================================
    //  负例：不归本表的抽牌战术不被抢；旧路 / B02 / pilot 计数均不增
    // ==================================================================
    static void SectionNegatives(List<CardDef> pool)
    {
        // AM54「不惜一切代价」：truth trigger0 有 3 行（ca0 draw3 + ca380 + ca320），不是纯抽牌正文 ⇒ 不归 B06。
        var card = Get(pool, "AM54");
        ResetCounters();
        var ctx = Ctx(pool); var ps = ctx.Players[0];
        ps.Hand.Add(ctx.NewInstance(card));
        AddDeck(ctx, ps, "NEGAM54", 6);
        int cost = card.Cost;
        int code = PlayTacticReal(ctx, 0, 0);
        Ok(code == RuleCodes.OK && DrawExec == 0 && DhExec == 0 && PilotExec == 0 && ps.Discard.Any(c => c != null && c.Card != null && c.Card.Id == "AM54"),
           "NEG.AM54.compoundDrawTactic.notOwnedByB06.legacyRuns", "code=" + code + " draw=" + DrawExec + " dh=" + DhExec + " pilot=" + PilotExec + " energy=" + ps.Energy + " wantCost=" + cost + " hand=[" + JoinIds(ps.Hand) + "]");

        // ASH53「夺回星辰」：truth trigger0 虽是纯 ca0 draw5，但卡面 Spirit5 降费是付费组 + trigger600 通道，整段跳过旧 ResolveOps 会断掉付费/触发标记 ⇒ 刻意不归本波。
        var ash53 = Get(pool, "ASH53");
        ResetCounters();
        {
            var ctxA = Ctx(pool); var psA = ctxA.Players[0];
            psA.Hand.Add(ctxA.NewInstance(ash53));
            AddDeck(ctxA, psA, "NEGASH53", 7);
            int codeA = PlayTacticReal(ctxA, 0, 0);
            Ok(ash53 != null && !RuleCore.StructuredDrawDeckOwnsTacticForTest(ash53) && codeA == RuleCodes.OK && DrawExec == 0 && HasCard(psA.Discard, "ASH53"),
               "NEG.ASH53.paidGroupCoupledTactic.notOwnedByB06.legacyRuns", "code=" + codeA + " draw=" + DrawExec + " dh=" + DhExec + " pilot=" + PilotExec + " hand=[" + JoinIds(psA.Hand) + "] deck=" + psA.Deck.Count);
        }

        // SW51「猎手的狡诈」：truth trigger0 有两条 ability（ab0 ca0 draw2 + ab1 ca30 huntMark 兄弟）⇒ 整卡正文不是纯抽牌，不归 B06。
        var sw51 = Get(pool, "SW51");
        Ok(sw51 != null && !RuleCore.StructuredDrawDeckOwnsTacticForTest(sw51) && !RuleCore.StructuredDrawDeckOwnsTacticBodyForTest(sw51, null),
           "NEG.SW51.secondTrigger0Ability.notOwnedByB06", "present=" + (sw51 != null));
    }

    // ==================================================================
    //  回归：DA8 / UM69 仍由第一代 pilot 白名单拥有并抽 1（与 B463/B466 同口径的轻量复验）
    // ==================================================================
    static void PilotDrawRegressions(List<CardDef> pool)
    {
        PilotKeywordDraw(pool, "DA8", "slay");
        PilotKeywordDraw(pool, "UM69", "strike");
    }

    static void PilotKeywordDraw(List<CardDef> pool, string id, string keyword)
    {
        var card = Get(pool, id); var filler = Get(pool, "SW5");
        var ctx = Ctx(pool); var ps = ctx.Players[0]; var os = ctx.Players[1];
        int slot; var carrier = Put(ctx, card, 0, out slot);
        for (int i = 0; i < 3; i++) ps.Deck.Add(ctx.NewInstance(filler));
        ResetCounters();
        bool fired = carrier != null && RuleCore.FireTriggerAtForTest(ctx, carrier, keyword, 0, slot);
        RuleCore.PumpActionQueues(ctx);
        int pexec = RuleCore.StructuredPilotExecutionsForTest;
        Ok(card != null && fired && pexec == 1 && DrawExec == 0 && DhExec == 0 && ps.Hand.Count == 1 && ps.Hand[0].Card != null && ps.Hand[0].Card.Id == "SW5"
           && ps.Deck.Count == 2 && os.Hand.Count == 0 && os.Deck.Count == 0,
           "REG." + id + "." + keyword + ".pilotStillOwnsDraw1.B06zero",
           "fired=" + fired + " pilot=" + pexec + " b06=" + DrawExec + " dh=" + DhExec + " ownHand=[" + JoinIds(ps.Hand) + "] ownDeck=" + ps.Deck.Count + " oppHand=" + os.Hand.Count + " oppDeck=" + os.Deck.Count);
    }

    // ==================================================================
    //  形状漂移：只改 cards_truth 的内存副本 → owner 必须 false；UM36 漂移态真实 PlayCard 时 B06 计数 0（回落旧路）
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
            bool owned = card != null && RuleCore.StructuredDrawDeckOwnsTacticForTest(card);
            bool body = card != null && RuleCore.StructuredDrawDeckOwnsTacticBodyForTest(card, null);
            detail = "installed=" + installed + " owned=" + owned + " ownsBody=" + body + " label=" + label;
            return installed && card != null && !owned && !body;
        }
        finally
        {
            CardAbilitiesTruth.InstallFromJson(original);
        }
    }

    static void SectionDrift(List<CardDef> pool, string original)
    {
        string detail;
        Ok(DriftRejected(pool, original, "UM36", "\"furtherMultiplier\":2", "\"furtherMultiplier\":3", "fm 2->3", out detail), "DRIFT.UM36.fm2to3.notOwned", detail);
        Ok(DriftRejected(pool, original, "UM36", "\"playersAffected\":10", "\"playersAffected\":20", "pa 10->20", out detail), "DRIFT.UM36.pa10to20.notOwned", detail);
        Ok(DriftRejected(pool, original, "UM36", "\"abilities\":[{\"trigger\":0,", "\"abilities\":[{\"trigger\":120,", "trigger 0->120", out detail), "DRIFT.UM36.trigger0to120.notOwned", detail);
        Ok(DriftRejected(pool, original, "UM36", "\"chosenAbility\":0,", "\"chosenAbility\":10,", "ca 0->10", out detail), "DRIFT.UM36.ca0to10.notOwned", detail);
        Ok(DriftRejected(pool, original, "UM36", "\"furtherMultiplier\":2}", "\"furtherMultiplier\":2,\"damage\":{\"minDamage\":1,\"maxDamage\":1}}", "extra damage payload", out detail), "DRIFT.UM36.extraDamagePayload.notOwned", detail);
        Ok(DriftRejected(pool, original, "UM36", "\"abilities\":[{\"trigger\":0,\"logic\":[{\"chosenAbility\":0,\"playersAffected\":10,\"furtherMultiplier\":2}]}]",
                         "\"abilities\":[{\"trigger\":0,\"logic\":[{\"chosenAbility\":0,\"playersAffected\":10,\"furtherMultiplier\":2}]},{\"trigger\":0,\"logic\":[{\"chosenAbility\":30,\"playersAffected\":10,\"targetCriteria\":{\"targetsAffected\":120},\"buff\":{\"buffType\":3,\"trait\":80}}]}]", "second trigger0 sibling ability", out detail),
           "DRIFT.UM36.secondTrigger0Ability.notOwned", detail);

        // 还原确认：所有漂移用例跑完，真表回来 ⇒ 表内卡 owner 再次为 true。
        bool restored = true;
        foreach (var r in Matrix) { var c = Get(pool, r[0]); restored &= c != null && RuleCore.StructuredDrawDeckOwnsTacticForTest(c); }
        Ok(restored, "DRIFT.restored.ownerAgain", "restored=" + restored);

        // 漂移态真实入口：UM36 fm 2→3 ⇒ 本钩子不接管（计数 0），PlayCard 仍走旧路完成出牌。
        string mutated = ReplaceInCard(original, "UM36", "\"furtherMultiplier\":2", "\"furtherMultiplier\":3");
        if (string.IsNullOrEmpty(mutated) || mutated == original) { Ok(false, "DRIFT.UM36.fallback.fixtureMutation", "not found"); return; }
        try
        {
            bool installed = CardAbilitiesTruth.InstallFromJson(mutated);
            var card = Get(pool, "UM36");
            ResetCounters();
            var ctx = Ctx(pool); var ps = ctx.Players[0];
            ps.Hand.Add(ctx.NewInstance(card));
            AddDeck(ctx, ps, "DRIFTUM36", 6);
            int code = PlayTacticReal(ctx, 0, 0);
            Ok(installed && code == RuleCodes.OK && DrawExec == 0 && HasCard(ps.Discard, "UM36") && ps.Energy == 10 - card.Cost,
               "DRIFT.UM36.fallback.realPlay.oldPath.B06zero",
               "installed=" + installed + " code=" + code + " drawExec=" + DrawExec + " dh=" + DhExec + " pilot=" + PilotExec + " energy=" + ps.Energy + " hand=[" + JoinIds(ps.Hand) + "] deck=" + ps.Deck.Count);
        }
        finally
        {
            CardAbilitiesTruth.InstallFromJson(original);
        }
    }
}
