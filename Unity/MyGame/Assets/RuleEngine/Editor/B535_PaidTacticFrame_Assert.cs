// B535_PaidTacticFrame_Assert.cs — 会话510 · 线 C C1-b「付费战术复合帧」Editor 断言（TAG [B535PTAC]）
//
// 被测（新增 Core/StructuredAbility_AtomComposer_LineC_PaidTactics.cs；TruthAbilityGate.cs 仅追加 EvaluateForPlayedCard 重载；
//       V24_LineC.cs 仅追加两个入口帧注册；StructuredAbility_DamageHeal.cs 仅 RunTacticBodyOpsWithDamageHealOwner 顶部一行接线）：
//   · 整卡 = trigger0 正文（abilities[0]）＋ 同一种 trigger 的 600 或 605 追加 ability；全部行由既有 handler/适配器封闭解码。
//   · truth 1351 张里带 600/605 的战术 27 张：本帧自然认领 7 张（605×6：SOR44/SOR53/SOR54/SOR55/SOR56/Righteous Repugnance；600×1：ASH54 Wailing Doom），15 abilities / 17 rows（正文 8 行 + 付费 9 行）；其余 20 张逐张钉 NotMine 根因；防御卡（cardType10）带 600/605 = 0 张。
//   · 口径：真池 CardDatabase.Load + live truth；POS = 真手牌 RuleCore.PlayTactic（整条生产链：卡费→正文队列体→本帧→表现事件）；
//       边界/负例 = 直调与真实入口同一执行体 LineCPaidTacticTryExecuteForTest；truth 突变 / 运行期投影突变均在 finally 还原。
//       ⚠️ 只到 Editor/ownerprobe L1 实现级自测，不是原版动态对拍/批验收；Unity/Player 由主对话合并后实跑裁定。
using System;
using System.Collections.Generic;
using System.Text;
using RuleEngine;
using TC = RuleEngine.RuleCore.LineCPaidTacticSnapshot;
using TRA = RuleEngine.RuleCore.LineCPaidTacticAbilitySnapshot;
using TRW = RuleEngine.RuleCore.LineCPaidTacticRowSnapshot;

public static class B535_PaidTacticFrame_Assert
{
    const string Tag = "B535PTAC";
    const string F605 = "trigger605_tactic_faith";
    const string F600 = "trigger600_tactic_spiritstone";
    const string KStats = "AddStats";
    const string KHeal = "Heal";
    const string KFixed = "LineA.FixedDamage";
    const string KDraw = "LineA.Draw";
    const string Ta30 = "ta30_chosen";
    const string Ta10 = "ta10_allfiltered_clean";
    const string Ta110 = "ta110_adjacent_to_chosen";
    const string DrawAny = "linea_ca0_draw_any";

    static readonly string[] Owned7 = { "ASH54", "SOR44", "SOR53", "SOR54", "SOR55", "SOR56", "f104d4c21abe84546abc9365d9eda8dd" };
    static readonly string[] NonOwned20 =
    {
        "65cfec7d2bc719040b3b4b88622931b2", "33eabec155f628440a426a4ba480ec24", "851f73daf747eb642934a16429b391db", "8901e35c5de30eb48804da6651cfb132",
        "d3e99cb18b8cbba4081486f57f510f75", "e01f4d54e8a474d96b5a1167cc28eebf", "ASH38", "ASH41", "ASH48", "ASH49", "ASH52", "ASH53", "ASH64", "ASH84", "ASH86", "SOR47", "SOR48", "SOR50", "SOR51", "SOR58",
    };
    // 会话511 最小原位适配（Wave4 合并世界实测）：v23 正文自然认领 16→20 卡。+SOR60（圣火：ta113 督军相邻适配器闭合，AddStats/AddStats/LineA.BuffMana）、+27a4b748…（隐藏 Reanimate）、+SAU41、+SAU49（LineA.Reanimate）；数组更名 V23Baseline16→V23Baseline20。
    // 两处引用同步：① data 段 v23 认领集合逐字核对；② ISO 段「非付费战术本帧绝不认领」逐卡探针数 16→20（新 4 卡同为非付费战术，理由必须仍是 NotMine:没有 trigger600/605 ability）。断言条数不变。
    // 会话512 最小原位适配（Wave4 summonbuff 合并实测）：v23 正文自然认领 20→23 卡（+9c3562ff…[LineA.SummonFixed]、+SAU46[SummonFixed×2/LineA.VfxOnly]、+e59ac9e4…[SummonFixed×2]）；数组更名 V23Baseline20→V23Baseline23。
    // 两处引用同步：① data 段 v23 认领集合逐字核对；② ISO 段「非付费战术本帧绝不认领」逐卡探针数 20→23。断言条数不变。
    // 会话513 最小原位适配（s512 三线合并实测）：v23 正文自然认领 23→50 卡；数组更名 V23Baseline23→V23Baseline50。data 段与 ISO 非付费战术循环两处引用同步。
    // 会话514 最小原位适配（最终合并实测）：v23 正文自然认领 50→55 卡（+SAU56/GOF99/ASH36/7c45a641…/UM62，见 B520 注释；8901e35c… 多 ability 在卡闸让路旧路，不计入）；数组更名 V23Baseline50→V23Baseline55。data 段与 ISO 非付费战术循环两处引用同步。
    // 会话515 最小原位适配（buffothers3 合入实测）：自然认领 55→58 卡（+461354d9… Hardwired Destruction、+55b8e3d2… Master of Arms、+GOF36 Scrag ’Em，均为 BuffOthers3.*）；数组更名 V23Baseline55→V23Baseline58。data 段与 ISO 非付费战术循环两处引用同步。
    static readonly string[] V23Baseline76 = { "24fcaf45556573549b922c06cad3aa2c", "27a4b748a7bf358499f038aa09895ead", "3e99603a7b7b2c54c8f1ad40250ee2ae", "453b0e8f88e094a17866a6979f389ef5", "461354d98aa5e3142afa4eb4922e5456", "468db99b4b10d0745bab346df37d3fb2", "508002f5d7ee54f4686aefa2e6adce41", "55b8e3d2040f86d4190ffb1a91abb5ed", "708c0306e73fd494eb0f718ddaeea48a", "760bd3afde513774d96d6492f995fd37", "7c45a641ec845994097d185af58715f6", "8425b809e9e64e24f9035f709f5aaee4", "9c3562ffa183ede41b1626d9c9dc1e2f", "9e0eecf8cb9a8df49bf18cc5d9051109", "9f4e1b7ea9f00da458c6a859a4e958c8", "9f75a6fe11922eb409ffbad4ecdeb405", "AM39", "AM47", "ASH36", "ASH39", "ASH49", "ASH50", "ASH53", "BL44", "BL52", "DA41", "DA58", "DA59", "EC37", "EC40", "GOF30", "GOF32", "GOF35", "GOF36", "GOF44", "GOF53", "GOF99", "GSC40", "GSC59", "SAU41", "SAU43", "SAU46", "SAU49", "SAU56", "SAU58", "SOR46", "SOR52", "SOR58", "SOR60", "SOR61", "SOR75", "TAU45", "TL43", "TL45", "TL46", "UM34", "UM37", "UM39", "UM42", "UM54", "UM62", "a84a5b49f0ca9144585058db6987c2a0", "b14d1db2b0730d649b3bec35af100363", "b3dce3f10cc118541910156ec8da1d9b", "c4ff279078605aa42942c8dd16b77147", "cbc9d98e39cc7fb4fa6f94c7e69bda18", "cc11838649ff68a40b7d5d2b9fccd2bc", "d3e99cb18b8cbba4081486f57f510f75", "dcbd28525888ce54aaa93a47ba4de1e6", "e3b5735d801fcbd49aa8d3975a5b0c31", "e3d67d86f73f7564eb0bf886ec848af6", "e59ac9e46f4ea804784e954c3b820e77", "e874c2bd84895e64694daa44bd5fd5c2", "ef596edae1828bd46bfc4348535a3acc", "f45dd53721b645b4ab45d334edb986af", "f8260229254a09746af6d9ff7a9b0b54" };
    static readonly string[] UnitPaid12 = { "SOR7", "SOR19", "SOR9", "ASH12", "ASH24", "ASH34", "SOR12", "SOR36", "SOR23", "SOR67", "SOR71", "SOR38" };

    static readonly string[] NonOwnedWhySubstr =
    {
        "行原子 LineA.SummonFixed 不属付费战术帧封闭集 {AddStats, Heal, AddTrait, LineA.FixedDamage, LineA.Draw}",   // 65cfec7d…：ca70 行现被识别为 LineA.SummonFixed，但付费战术帧行白名单不含 SummonFixed ⇒ 仍正确 NotMine（非 Drift）
        "休眠 damage.valueOptions=90",                           // Wrath of Khaine 休眠随机伤害残键
        "maxTargets=1≠0",                                        // Storm of Silence 卡级 maxTargets
        "targetCriteria 非已注册目标形状（ta=30",               // Fury of the Righteous ab0 目标形状不被内置 ta30 认领（另有休眠负属性）
        "LineA.FixedDamage valueOptions=90",                     // Witchfire 随机伤害
        "abilities[0] ability 级 acting/target/board/multiCount criteria 闸非严格缺席",   // Daemonbreaker body boardCriteria
        "LineA.DrawExpanded 同行 buff 非中性",                  // 会话512：ASH38 的 ab1 Draw 行现先由新 LineA.DrawExpanded 解码并因同行 buff 非中性被拒（原因串 handler 名由 LineA.Draw 变 LineA.DrawExpanded，结论仍 NotMine 非 Drift）
        "maxTargets=1≠0",                                        // Webway Gate
        "targetCriteria 非已注册目标形状（ta=10",               // Cosmic Serpent ca440
        "LineA.FixedDamage valueOptions=90",                     // Eldritch Storm 随机伤害
        "abilities[0] 非普通正文 trigger0（trigger=0 tv=0 priority=0 ctx=50", // Hosts of the Dead body ctx50
        "maxTargets=5≠0",                                        // Reclaim the Stars
        "休眠 damage.valueOptions=90",                           // Devoted of Khaine 休眠随机伤害残键
        "行原子 LineA.CreateFixed 不属付费战术帧封闭集 {AddStats, Heal, AddTrait, LineA.FixedDamage, LineA.Draw}",   // ASH84：ca100 行现由 LineA.CreateFixed 认领，但付费战术帧行白名单不含 CreateFixed ⇒ 仍正确 NotMine（非 Drift）
        "abilities[1] ability 级 acting/target/board/multiCount criteria 闸非严格缺席",   // Forewarned ab1 boardCriteria
        "LineA.RemoveTrait bt4 trait=310",                      // Miraculous Feat trait310 不在 RemoveTrait 封闭值域
        "maxTargets=3≠0",                                        // Imperial Creed
        "LineA.BuffMana 不属付费战术帧封闭集",                  // Relics of St. Katherine
        "maxTargets=1≠0",                                        // Divine Intervention
        "maxTargets=1≠0",                                        // Devout Warriors
    };

    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    //  夹具 / 读数
    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    static CardDef Get(List<CardDef> pool, string id)
    {
        if (pool == null) return null;
        for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].Id == id) return pool[i];
        return null;
    }
    static CardDef Hero(string id) { return new CardDef(id, id, "hero", "", null, "Test", 0, 2, 30, 0, null, subtype: "Warlord"); }
    static CardDef Unit(string id, string name, int cost, int attack, int health, int ranged = 0, int armour = 0)
    { return new CardDef(id, name, "unit", "", "common", "Test", cost, attack, health, ranged, armour: armour); }

    static BattleContext NewCtx(List<CardDef> pool, int seed)
    {
        var ctx = RuleCore.NewBattle(new List<CardDef> { Hero("B535_HERO0") }, new List<CardDef> { Hero("B535_HERO1") }, seed: seed, shuffle: false, cardPool: pool);
        RuleCore.PumpActionQueues(ctx);
        for (int p = 0; p < 2; p++)
        {
            var ps = ctx.Players[p];
            ps.Hand.Clear(); ps.Deck.Clear(); ps.Discard.Clear(); ps.Energy = 30; ps.MaxEnergy = 30; ps.Faith = 0; ps.SpiritStones = 0;
        }
        var blank = new CardDef("B535_BLANK", "BlankDeckCard", "unit", "", "common", "Test", 1, 0, 1, 0);
        for (int p = 0; p < 2; p++) for (int i = 0; i < 24; i++) ctx.Players[p].Deck.Add(ctx.NewInstance(blank));
        ctx.Active = 0;
        return ctx;
    }

    static UnitState Place(BattleContext ctx, int p, int slot, CardDef card)
    {
        if (ctx == null || card == null || !BoardSpec.IsValid(slot) || slot == BoardSpec.WarlordSlot || ctx.Players[p].Board[slot] != null) return null;
        var u = new UnitState(ctx.NewInstance(card), false) { Exhausted = false };
        u.DeployedTurn = ctx.Turn; u.PlayOrder = ctx.TakePlayOrder(); u.SetOwnerSeat(p); ctx.Players[p].Board[slot] = u;
        return u;
    }

    /// <summary>标准棋盘：友 f1 槽1(2/5) · f2 槽2(1/3) · 敌 e1 槽5(2/10) · e2 槽7(1/4)；督军自动在槽4。</summary>
    static void Field(BattleContext ctx, out UnitState f1, out UnitState f2, out UnitState e1, out UnitState e2)
    {
        f1 = Place(ctx, 0, 1, Unit("B535_F1", "AllyOne", 1, 2, 5));
        f2 = Place(ctx, 0, 2, Unit("B535_F2", "AllyTwo", 1, 1, 3));
        e1 = Place(ctx, 1, 5, Unit("B535_E1", "EnemyOne", 1, 2, 10));
        e2 = Place(ctx, 1, 7, Unit("B535_E2", "EnemyTwo", 1, 1, 4));
    }

    static int PlayNatural(BattleContext ctx, CardDef card, int targetSlot, UnitState chosen)
    {
        var ps = ctx.Players[0];
        ps.Hand.Add(ctx.NewInstance(card)); int idx = ps.Hand.Count - 1;
        int code = RuleCore.PlayTactic(ctx, 0, idx, targetSlot, chosen);
        RuleCore.PumpActionQueues(ctx);
        return code;
    }

    static int TrigCount(BattleContext ctx, string name, int abilityIndex)
    {
        int n = 0;
        for (int i = 0; i < ctx.Signals.Count; i++)
        {
            var e = ctx.Signals[i];
            if (e == null || e.Kind != EvtKind.Trigger || e.Keyword == null) continue;
            if (!(e.Keyword == name || e.Keyword.StartsWith(name + "#", StringComparison.Ordinal))) continue;
            if (e.AbilityIndex != abilityIndex) continue;
            n++;
        }
        return n;
    }

    static void ResetAll()
    {
        RuleCore.ResetLineCPaidTacticsForTest();
        RuleCore.ResetLineCPaidForTest();
        RuleCore.ResetStructuredAtomRowComposerForTest();
        RuleCore.ResetStructuredGatedTraitR2ForTest();
        RuleCore.ResetStructuredGatedStatBuffForTest();
        RuleCore.ResetStructuredTraitBuffForTest();
        RuleCore.ResetStructuredStatCostBuffForTest();
        RuleCore.ResetStructuredTimedStatBuffForTest();
        RuleCore.ResetStructuredCostBuffForTest();
    }

    sealed class Tc
    {
        public int Attempts, Runs, Drift, BodyRows, BodyHits, PaidPassed, PaidRejected, PaidUnsupported, PaidRows, PaidSteps, PaidHits, PaidSpirit, FaithChecked, FaithRejected;
        public static Tc Now()
        {
            return new Tc
            {
                Attempts = RuleCore.LineCPaidTacticAttemptsForTest, Runs = RuleCore.LineCPaidTacticRunsForTest, Drift = RuleCore.LineCPaidTacticDriftForTest,
                BodyRows = RuleCore.LineCPaidTacticBodyRowsForTest, BodyHits = RuleCore.LineCPaidTacticBodyHitsForTest,
                PaidPassed = RuleCore.LineCPaidTacticPaidAbilitiesPassedForTest, PaidRejected = RuleCore.LineCPaidTacticPaidAbilitiesRejectedForTest, PaidUnsupported = RuleCore.LineCPaidTacticPaidAbilitiesUnsupportedForTest,
                PaidRows = RuleCore.LineCPaidTacticPaidRowsForTest, PaidSteps = RuleCore.LineCPaidTacticPaidStepsForTest, PaidHits = RuleCore.LineCPaidTacticPaidHitsForTest, PaidSpirit = RuleCore.LineCPaidTacticPaidSpiritForTest,
                FaithChecked = RuleCore.LineCPaidTacticFaithCheckedForTest, FaithRejected = RuleCore.LineCPaidTacticFaithRejectedForTest,
            };
        }
        public string Text()
        {
            return "attempts=" + Attempts + " runs=" + Runs + " drift=" + Drift + " bodyRows=" + BodyRows + " bodyHits=" + BodyHits + " paidPassed=" + PaidPassed + " paidRejected=" + PaidRejected + " paidUnsup=" + PaidUnsupported
                + " paidRows=" + PaidRows + " paidSteps=" + PaidSteps + " paidHits=" + PaidHits + " paidSpirit=" + PaidSpirit + " faithChecked=" + FaithChecked + " faithRejected=" + FaithRejected;
        }
    }
    static bool TcIs(Tc c, int attempts, int runs, int drift, int bodyRows, int bodyHits, int paidPassed, int paidRejected, int paidRows, int paidSteps, int paidHits, int paidSpirit, int faithChecked, int faithRejected)
    {
        return c.Attempts == attempts && c.Runs == runs && c.Drift == drift && c.BodyRows == bodyRows && c.BodyHits == bodyHits && c.PaidPassed == paidPassed && c.PaidRejected == paidRejected && c.PaidUnsupported == 0
            && c.PaidRows == paidRows && c.PaidSteps == paidSteps && c.PaidHits == paidHits && c.PaidSpirit == paidSpirit && c.FaithChecked == faithChecked && c.FaithRejected == faithRejected;
    }
    static bool TcZero(Tc c) { return TcIs(c, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0); }
    static bool TcOnlyAttempts(Tc c) { return TcIs(c, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0); }

    /// <summary>旧计数：v23 帧级五计数 + 旧线 C 单位付费计数 + 工具读到的 handler 级计数。</summary>
    sealed class OldC
    {
        public int V23Runs, V23Steps, V23Hits, V23Declined, V23Drift, V23Heals, V23HealActual, V23StatHits, V23TraitHits;
        public int UnitAttempts, UnitRuns, UnitRows, UnitSteps, UnitHits, UnitPaidSpirit, UnitFaithChecked;
        public static OldC Now()
        {
            return new OldC
            {
                V23Runs = RuleCore.StructuredAtomRowComposerRunsForTest, V23Steps = RuleCore.StructuredAtomRowComposerStepsForTest, V23Hits = RuleCore.StructuredAtomRowComposerHitsForTest,
                V23Declined = RuleCore.StructuredAtomRowComposerDeclinedForTest, V23Drift = RuleCore.StructuredAtomRowComposerDriftForTest,
                V23Heals = RuleCore.StructuredAtomRowComposerHealsForTest, V23HealActual = RuleCore.StructuredAtomRowComposerHealActualForTest, V23StatHits = RuleCore.StructuredAtomRowComposerStatHitsForTest, V23TraitHits = RuleCore.StructuredAtomRowComposerTraitHitsForTest,
                UnitAttempts = RuleCore.LineCPaidAttemptsForTest, UnitRuns = RuleCore.LineCPaidRunsForTest, UnitRows = RuleCore.LineCPaidRowsForTest, UnitSteps = RuleCore.LineCPaidStepsForTest,
                UnitHits = RuleCore.LineCPaidHitsForTest, UnitPaidSpirit = RuleCore.LineCPaidPaidSpiritForTest, UnitFaithChecked = RuleCore.LineCPaidFaithCheckedForTest,
            };
        }
        public string Text()
        {
            return "v23[runs=" + V23Runs + " steps=" + V23Steps + " hits=" + V23Hits + " declined=" + V23Declined + " drift=" + V23Drift + " heals=" + V23Heals + " healActual=" + V23HealActual + " statHits=" + V23StatHits + " traitHits=" + V23TraitHits
                + "] unitPaid[attempts=" + UnitAttempts + " runs=" + UnitRuns + " rows=" + UnitRows + " steps=" + UnitSteps + " hits=" + UnitHits + " paidSpirit=" + UnitPaidSpirit + " faithChecked=" + UnitFaithChecked + "]";
        }
    }
    /// <summary>旧「帧级」计数零增量（内置 handler 的命中计数 heals/statHits 属被复用原子的正常累加，不在此列）。</summary>
    static bool OldFramesZero(OldC o)
    {
        return o.V23Runs == 0 && o.V23Steps == 0 && o.V23Hits == 0 && o.V23Declined == 0 && o.V23Drift == 0 && o.UnitAttempts == 0 && o.UnitRuns == 0 && o.UnitRows == 0 && o.UnitSteps == 0 && o.UnitHits == 0 && o.UnitPaidSpirit == 0 && o.UnitFaithChecked == 0;
    }
    static bool OldAllZero(OldC o) { return OldFramesZero(o) && o.V23Heals == 0 && o.V23HealActual == 0 && o.V23StatHits == 0 && o.V23TraitHits == 0; }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    //  SECTION 1 · DATA：自然认领面 / 快照逐格 / 旧 lane 优先不变
    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    static bool RowIs(TRW r, int ai, int li, int ca, int ta, string kind, string shape, int bt, int expiry)
    {
        return r != null && r.AbilityIndex == ai && r.LogicIndex == li && r.Ca == ca && r.Ta == ta && r.Kind == kind && r.TargetShape == shape && r.BuffType == bt && r.Expiry == expiry
            && r.TraitNumber == 0 && r.TraitValue == 0 && r.TraitKey == null;
    }
    static string RowText(TRW r)
    {
        if (r == null) return "null";
        return "(ab" + r.AbilityIndex + ",lg" + r.LogicIndex + ") ca" + r.Ca + " ta" + r.Ta + " " + r.Kind + " " + r.TargetShape + " bt" + r.BuffType + " exp" + r.Expiry + " trait" + r.TraitNumber + "=" + r.TraitValue + " key=" + (r.TraitKey ?? "null");
    }
    static bool AbIs(TRA a, int ai, int trigger, int tv, int ctx, bool body, bool paid, int rowCount)
    {
        return a != null && a.AbilityIndex == ai && a.Trigger == trigger && a.TriggerValue == tv && a.Context == ctx && a.IsBody == body && a.IsPaid == paid && a.RowCount == rowCount && a.Rows != null && a.Rows.Length == rowCount;
    }
    static void SnapHead(OwnerAssertReporter R, TC s, string name, string frame, string res, int kind, bool req, int abCount, int paidCount, int rowCount, int[] paidIdx, int[] paidTv)
    {
        bool head = s != null && s.FrameKey == frame && s.Resource == res && s.TriggerKind == kind && s.RequiresPayment == req && s.AbilityCount == abCount && s.PaidAbilityCount == paidCount && s.RowCount == rowCount
            && s.Abilities != null && s.Abilities.Length == abCount && s.Rows != null && s.Rows.Length == rowCount && s.PaidAbilityIndices != null && s.PaidTriggerValues != null;
        bool idx = head && s.PaidAbilityIndices.Length == paidIdx.Length && s.PaidTriggerValues.Length == paidTv.Length;
        if (idx) for (int i = 0; i < paidIdx.Length; i++) if (s.PaidAbilityIndices[i] != paidIdx[i] || s.PaidTriggerValues[i] != paidTv[i]) idx = false;
        R.Ok(idx, name + ".head", s == null ? "null" : s.FrameKey + "/" + s.Resource + "/kind" + s.TriggerKind + "/req" + s.RequiresPayment + "/ab" + s.AbilityCount + "/paid" + s.PaidAbilityCount + "/rows" + s.RowCount
            + " paidIdx=[" + (s.PaidAbilityIndices == null ? "null" : string.Join(",", Array.ConvertAll(s.PaidAbilityIndices, x => x.ToString()))) + "] paidTv=[" + (s.PaidTriggerValues == null ? "null" : string.Join(",", Array.ConvertAll(s.PaidTriggerValues, x => x.ToString()))) + "]");
    }
    static void SnapRow(OwnerAssertReporter R, TC s, string name, int k, int ai, int li, int ca, int ta, string kind, string shape, int bt, int expiry)
    {
        var r = s != null && s.Rows != null && k >= 0 && k < s.Rows.Length ? s.Rows[k] : null;
        R.Ok(RowIs(r, ai, li, ca, ta, kind, shape, bt, expiry), name + ".row" + k, RowText(r));
    }

    static void SectionData(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetAll();
        var owned = new List<string>(); var detail = new StringBuilder();
        int totAb = 0, totPaidAb = 0, totRows = 0, totBodyRows = 0, totPaidRows = 0, bad = 0;
        int tacPaid = 0, tacOwned = 0;
        int defTotal = 0, defPaid = 0, defOwned = 0;
        for (int i = 0; i < pool.Count; i++)
        {
            var c = pool[i]; if (c == null) continue;
            var tc = CardAbilitiesTruth.Find(c.Id); if (tc == null) continue;
            bool paid = false;
            if (tc.abilities != null) for (int a = 0; a < tc.abilities.Length; a++) { var ab = tc.abilities[a]; if (ab != null && (ab.trigger == 600 || ab.trigger == 605)) { paid = true; break; } }
            if (tc.cardType == 10) { defTotal++; if (paid) defPaid++; if (RuleCore.LineCPaidTacticFrameOwnsForTest(c)) defOwned++; }
            if (tc.cardType == 20 && paid)
            {
                tacPaid++;
                if (!RuleCore.LineCPaidTacticFrameOwnsForTest(c)) continue;
                tacOwned++; owned.Add(c.Id);
                var s = RuleCore.LineCPaidTacticFrameSnapshotForTest(c);
                if (s == null) { bad++; detail.Append(c.Id).Append("[null] "); continue; }
                totAb += s.AbilityCount; totPaidAb += s.PaidAbilityCount; totRows += s.RowCount;
                for (int a = 0; a < s.Abilities.Length; a++) { if (s.Abilities[a] == null) { bad++; continue; } if (s.Abilities[a].IsBody) totBodyRows += s.Abilities[a].RowCount; if (s.Abilities[a].IsPaid) totPaidRows += s.Abilities[a].RowCount; }
                detail.Append(c.Id).Append('[').Append(s.FrameKey).Append("/ab").Append(s.AbilityCount).Append("/rows").Append(s.RowCount).Append("] ");
            }
        }
        owned.Sort(StringComparer.Ordinal);
        var exp = new List<string>(Owned7); exp.Sort(StringComparer.Ordinal);
        R.Ok(tacPaid == 27, "data.paidTactics27.total", "paidTacticsWith600or605=" + tacPaid);
        R.Ok(tacOwned == 7 && string.Join(",", owned.ToArray()) == string.Join(",", exp.ToArray()), "data.claimSet.exact7", "n=" + tacOwned + " ids=" + string.Join(",", owned.ToArray()) + " detail=" + detail);
        R.Ok(totAb == 15 && totPaidAb == 8 && totRows == 17 && totBodyRows == 8 && totPaidRows == 9 && bad == 0, "data.claimSurface.abilities15.paidAbilities8.rows17(body8+paid9)", "ab=" + totAb + " paidAb=" + totPaidAb + " rows=" + totRows + " bodyRows=" + totBodyRows + " paidRows=" + totPaidRows + " bad=" + bad);
        R.Ok(defTotal == 56 && defPaid == 0 && defOwned == 0, "data.defense.cardType10.runtimePool56.zeroPaid.defenseNotClaimed", "defTotal=" + defTotal + " defWith600or605=" + defPaid + " defOwned=" + defOwned);
        R.Ok(TcZero(Tc.Now()), "data.pureReadOnlyGates.noTacticCounters", Tc.Now().Text());

        // ── 逐卡快照（7 张真 truth）──
        var s54 = RuleCore.LineCPaidTacticFrameSnapshotForTest(Get(pool, "ASH54"));
        SnapHead(R, s54, "data.snap.ASH54", F600, "spirit", 600, true, 2, 1, 2, new[] { 1 }, new[] { 2 });
        R.Ok(s54 != null && AbIs(s54.Abilities[0], 0, 0, 0, 0, true, false, 1) && AbIs(s54.Abilities[1], 1, 600, 2, 50, false, true, 1), "data.snap.ASH54.abilities", s54 == null ? "null" : "count=" + s54.AbilityCount);
        SnapRow(R, s54, "data.snap.ASH54", 0, 0, 0, 10, 30, KFixed, Ta30, 0, 0);
        SnapRow(R, s54, "data.snap.ASH54", 1, 1, 0, 10, 110, KFixed, Ta110, 0, 0);

        var s44 = RuleCore.LineCPaidTacticFrameSnapshotForTest(Get(pool, "SOR44"));
        SnapHead(R, s44, "data.snap.SOR44", F605, "faith", 605, false, 2, 1, 2, new[] { 1 }, new[] { 5 });
        R.Ok(s44 != null && AbIs(s44.Abilities[0], 0, 0, 0, 0, true, false, 1) && AbIs(s44.Abilities[1], 1, 605, 5, 50, false, true, 1), "data.snap.SOR44.abilities", s44 == null ? "null" : "count=" + s44.AbilityCount);
        SnapRow(R, s44, "data.snap.SOR44", 0, 0, 0, 30, 30, KStats, Ta30, 1, 1);
        SnapRow(R, s44, "data.snap.SOR44", 1, 1, 0, 0, 0, KDraw, DrawAny, 0, 0);

        var s53 = RuleCore.LineCPaidTacticFrameSnapshotForTest(Get(pool, "SOR53"));
        SnapHead(R, s53, "data.snap.SOR53", F605, "faith", 605, false, 2, 1, 2, new[] { 1 }, new[] { 4 });
        R.Ok(s53 != null && AbIs(s53.Abilities[0], 0, 0, 0, 0, true, false, 1) && AbIs(s53.Abilities[1], 1, 605, 4, 50, false, true, 1), "data.snap.SOR53.abilities", s53 == null ? "null" : "count=" + s53.AbilityCount);
        SnapRow(R, s53, "data.snap.SOR53", 0, 0, 0, 10, 30, KFixed, Ta30, 0, 0);
        SnapRow(R, s53, "data.snap.SOR53", 1, 1, 0, 10, 30, KFixed, Ta30, 0, 0);

        var s54f = RuleCore.LineCPaidTacticFrameSnapshotForTest(Get(pool, "SOR54"));
        SnapHead(R, s54f, "data.snap.SOR54", F605, "faith", 605, false, 2, 1, 2, new[] { 1 }, new[] { 4 });
        R.Ok(s54f != null && AbIs(s54f.Abilities[0], 0, 0, 0, 0, true, false, 1) && AbIs(s54f.Abilities[1], 1, 605, 4, 50, false, true, 1), "data.snap.SOR54.abilities", s54f == null ? "null" : "count=" + s54f.AbilityCount);
        SnapRow(R, s54f, "data.snap.SOR54", 0, 0, 0, 30, 10, KStats, Ta10, 1, 2);
        SnapRow(R, s54f, "data.snap.SOR54", 1, 1, 0, 30, 10, KStats, Ta10, 1, 2);

        var s55 = RuleCore.LineCPaidTacticFrameSnapshotForTest(Get(pool, "SOR55"));
        SnapHead(R, s55, "data.snap.SOR55", F605, "faith", 605, false, 2, 1, 3, new[] { 1 }, new[] { 2 });
        R.Ok(s55 != null && AbIs(s55.Abilities[0], 0, 0, 0, 0, true, false, 2) && AbIs(s55.Abilities[1], 1, 605, 2, 50, false, true, 1), "data.snap.SOR55.abilities", s55 == null ? "null" : "count=" + s55.AbilityCount);
        SnapRow(R, s55, "data.snap.SOR55", 0, 0, 0, 10, 30, KFixed, Ta30, 0, 0);
        SnapRow(R, s55, "data.snap.SOR55", 1, 0, 1, 30, 30, KStats, Ta30, 1, 0);
        SnapRow(R, s55, "data.snap.SOR55", 2, 1, 0, 30, 30, KStats, Ta30, 1, 0);

        var s56 = RuleCore.LineCPaidTacticFrameSnapshotForTest(Get(pool, "SOR56"));
        SnapHead(R, s56, "data.snap.SOR56", F605, "faith", 605, false, 3, 2, 3, new[] { 1, 2 }, new[] { 4, 7 });
        R.Ok(s56 != null && AbIs(s56.Abilities[0], 0, 0, 0, 0, true, false, 1) && AbIs(s56.Abilities[1], 1, 605, 4, 50, false, true, 1) && AbIs(s56.Abilities[2], 2, 605, 7, 50, false, true, 1), "data.snap.SOR56.abilities", s56 == null ? "null" : "count=" + s56.AbilityCount);
        SnapRow(R, s56, "data.snap.SOR56", 0, 0, 0, 30, 10, KStats, Ta10, 1, 0);
        SnapRow(R, s56, "data.snap.SOR56", 1, 1, 0, 30, 10, KStats, Ta10, 1, 0);
        SnapRow(R, s56, "data.snap.SOR56", 2, 2, 0, 30, 10, KStats, Ta10, 1, 0);

        var sRR = RuleCore.LineCPaidTacticFrameSnapshotForTest(Get(pool, "f104d4c21abe84546abc9365d9eda8dd"));
        SnapHead(R, sRR, "data.snap.Righteous", F605, "faith", 605, false, 2, 1, 3, new[] { 1 }, new[] { 4 });
        R.Ok(sRR != null && AbIs(sRR.Abilities[0], 0, 0, 0, 0, true, false, 1) && AbIs(sRR.Abilities[1], 1, 605, 4, 50, false, true, 2), "data.snap.Righteous.abilities", sRR == null ? "null" : "count=" + sRR.AbilityCount);
        SnapRow(R, sRR, "data.snap.Righteous", 0, 0, 0, 30, 10, KStats, Ta10, 1, 1);
        SnapRow(R, sRR, "data.snap.Righteous", 1, 1, 0, 30, 10, KStats, Ta10, 1, 1);
        SnapRow(R, sRR, "data.snap.Righteous", 2, 1, 1, 20, 10, KHeal, Ta10, 0, 0);

        // ── 未认领 20 张：逐张钉 NotMine 根因（非 Drift、零副作用）──
        for (int i = 0; i < NonOwned20.Length; i++)
        {
            string id = NonOwned20[i];
            var c = Get(pool, id);
            R.Ok(c != null && !RuleCore.LineCPaidTacticFrameOwnsForTest(c) && RuleCore.LineCPaidTacticFrameSnapshotForTest(c) == null, "data.nonOwned." + id + ".notClaimed.snapshotNull", c == null ? "missing" : RuleCore.LineCPaidTacticDecodeWhyForTest(c));
            string w = c != null ? RuleCore.LineCPaidTacticDecodeWhyForTest(c) : "";
            R.Ok(w.StartsWith("NotMine:", StringComparison.Ordinal) && w.IndexOf(NonOwnedWhySubstr[i], StringComparison.Ordinal) >= 0, "data.nonOwned." + id + ".truthShapeReasonNotDrift", w);
        }
        R.Ok(TcZero(Tc.Now()), "data.nonOwnedGateReads.noCountersNoDrift", Tc.Now().Text());

        // ── 旧 lane 优先不变：v23 正文 20 卡（会话511 合并世界）/ 线 C 单位付费 12 卡 集合逐字不变；与本帧 7 卡交集为空 ──
        var v23 = new List<string>(); var unitPaid = new List<string>();
        for (int i = 0; i < pool.Count; i++)
        {
            var c = pool[i]; if (c == null) continue;
            if (RuleCore.StructuredAtomOwnsRowComposerTacticForTest(c)) v23.Add(c.Id);
            if (RuleCore.LineCPaidFrameOwnsForTest(c)) unitPaid.Add(c.Id);
        }
        v23.Sort(StringComparer.Ordinal); unitPaid.Sort(StringComparer.Ordinal);
        var expV23 = new List<string>(V23Baseline76); expV23.Sort(StringComparer.Ordinal);
        var expUnit = new List<string>(UnitPaid12); expUnit.Sort(StringComparer.Ordinal);
        R.Ok(v23.Count == 76 && string.Join(",", v23.ToArray()) == string.Join(",", expV23.ToArray()), "reg.v23TacticBody58.unchanged", "n=" + v23.Count + " ids=" + string.Join(",", v23.ToArray()));
        R.Ok(unitPaid.Count == 12 && string.Join(",", unitPaid.ToArray()) == string.Join(",", expUnit.ToArray()), "reg.lineCUnitPaid12.unchanged", "n=" + unitPaid.Count + " ids=" + string.Join(",", unitPaid.ToArray()));
        int interV23 = 0, interUnit = 0; foreach (var id in owned) { if (v23.Contains(id)) interV23++; if (unitPaid.Contains(id)) interUnit++; }
        R.Ok(interV23 == 0 && interUnit == 0, "reg.new7.disjointFromOldV23AndUnitPaid", "interV23=" + interV23 + " interUnit=" + interUnit);
        foreach (var id in Owned7)
        {
            var c = Get(pool, id);
            bool oldFree = c != null && !RuleCore.StructuredAtomOwnsRowComposerTacticForTest(c) && !RuleCore.StructuredAtomOwnsTacticBodyForTest(c) && !RuleCore.LineCPaidFrameOwnsForTest(c)
                && !RuleCore.StructuredDamageHealOwnsTacticForTest(c) && !RuleCore.StructuredDrawDeckOwnsTacticForTest(c);
            R.Ok(oldFree, "reg." + id + ".noOldStructuredLaneClaims", c == null ? "missing" : "v23row=" + RuleCore.StructuredAtomOwnsRowComposerTacticForTest(c) + " atomBody=" + RuleCore.StructuredAtomOwnsTacticBodyForTest(c) + " unitPaid=" + RuleCore.LineCPaidFrameOwnsForTest(c)
                + " dh=" + RuleCore.StructuredDamageHealOwnsTacticForTest(c) + " drawDeck=" + RuleCore.StructuredDrawDeckOwnsTacticForTest(c));
            R.Ok(c != null && !RuleCore.LineCPaidFrameOwnsForTest(c), "reg." + id + ".unitPaidSnapshotNull", c == null ? "missing" : (RuleCore.LineCPaidFrameSnapshotForTest(c) == null ? "null-ok" : "unit-snapshot-not-null"));
        }
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    //  SECTION 2 · GATE：TruthAbilityGate.EvaluateForPlayedCard 三态
    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    static GateVerdict EvalFaith(CardAbilitiesTruth.AbilityDto ab, int? faith, int owner = 0, int triggerNumber = 605)
    {
        var trig = new TruthAbilityTriggerContext { TriggerNumber = triggerNumber, Keyword = "faith", OwnerSeat = owner, Slot = -1, CurrentFaith = faith, ActingCard = null, TargetCard = null };
        var g = TruthAbilityGate.EvaluateForPlayedCard(null, trig, ab);
        return g == null ? GateVerdict.Unsupported : g.Verdict;
    }
    static GateVerdict EvalSpirit(CardAbilitiesTruth.AbilityDto ab, int? spirit, int owner = 0, int triggerNumber = 600)
    {
        var trig = new TruthAbilityTriggerContext { TriggerNumber = triggerNumber, Keyword = "spirit", OwnerSeat = owner, Slot = -1, CurrentSpiritStone = spirit, ActingCard = null, TargetCard = null };
        var g = TruthAbilityGate.EvaluateForPlayedCard(null, trig, ab);
        return g == null ? GateVerdict.Unsupported : g.Verdict;
    }

    static void SectionGate(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetAll();
        var tc53 = CardAbilitiesTruth.Find("SOR53"); var ab653 = tc53.abilities[1];
        R.Ok(ab653.trigger == 605 && ab653.triggerValue == 4 && ab653.abilityContext == 50, "gate.setup.SOR53.ab1", "trigger=" + ab653.trigger + " tv=" + ab653.triggerValue + " ctx=" + ab653.abilityContext);
        R.Ok(EvalFaith(ab653, null) == GateVerdict.Unsupported && EvalFaith(ab653, 0) == GateVerdict.Reject && EvalFaith(ab653, 3) == GateVerdict.Reject && EvalFaith(ab653, 4) == GateVerdict.Pass && EvalFaith(ab653, 9) == GateVerdict.Pass,
            "gate.faith605.tv4.threshold", "null=" + EvalFaith(ab653, null) + " 0=" + EvalFaith(ab653, 0) + " 3=" + EvalFaith(ab653, 3) + " 4=" + EvalFaith(ab653, 4) + " 9=" + EvalFaith(ab653, 9));
        R.Ok(EvalFaith(ab653, 4, 1) == GateVerdict.Pass && EvalFaith(ab653, 4, -1) == GateVerdict.Unsupported && EvalFaith(ab653, 4, 2) == GateVerdict.Unsupported, "gate.ownerSeat.only01", "o1=" + EvalFaith(ab653, 4, 1) + " o-1=" + EvalFaith(ab653, 4, -1) + " o2=" + EvalFaith(ab653, 4, 2));
        var gRej = TruthAbilityGate.EvaluateForPlayedCard(null, new TruthAbilityTriggerContext { TriggerNumber = 605, OwnerSeat = 0, CurrentFaith = 2 }, ab653);
        R.Ok(gRej.Verdict == GateVerdict.Reject && gRej.Decidable && gRej.Reason != null && gRej.Reason.Contains("当前信仰 2"), "gate.faith.rejectReason", gRej.Reason);
        R.Ok(EvalFaith(ab653, 9, 0, 600) == GateVerdict.Reject, "gate.triggerMismatch.reject", "600-on-605=" + EvalFaith(ab653, 9, 0, 600));

        var tc54 = CardAbilitiesTruth.Find("ASH54"); var ab600 = tc54.abilities[1];
        R.Ok(ab600.trigger == 600 && ab600.triggerValue == 2 && ab600.abilityContext == 50, "gate.setup.ASH54.ab1", "trigger=" + ab600.trigger + " tv=" + ab600.triggerValue + " ctx=" + ab600.abilityContext);
        R.Ok(EvalSpirit(ab600, null) == GateVerdict.Unsupported && EvalSpirit(ab600, 0) == GateVerdict.Reject && EvalSpirit(ab600, 1) == GateVerdict.Reject && EvalSpirit(ab600, 2) == GateVerdict.Pass && EvalSpirit(ab600, 5) == GateVerdict.Pass,
            "gate.spirit600.tv2.threshold", "null=" + EvalSpirit(ab600, null) + " 0=" + EvalSpirit(ab600, 0) + " 1=" + EvalSpirit(ab600, 1) + " 2=" + EvalSpirit(ab600, 2) + " 5=" + EvalSpirit(ab600, 5));
        R.Ok(EvalFaith(ab600, 99, 0, 600) == GateVerdict.Unsupported, "gate.spiritAbility.withFaithContextOnly.unsupported", "=" + EvalFaith(ab600, 99, 0, 600));
        var gsRej = TruthAbilityGate.EvaluateForPlayedCard(null, new TruthAbilityTriggerContext { TriggerNumber = 600, OwnerSeat = 0, CurrentSpiritStone = 1 }, ab600);
        R.Ok(gsRej.Verdict == GateVerdict.Reject && gsRej.Decidable && gsRej.Reason != null && gsRej.Reason.Contains("当前灵魂石 1"), "gate.spirit.rejectReason", gsRej.Reason);

        var tc56 = CardAbilitiesTruth.Find("SOR56"); var ab4 = tc56.abilities[1]; var ab7 = tc56.abilities[2];
        R.Ok(ab4.triggerValue == 4 && ab7.triggerValue == 7 && EvalFaith(ab4, 4) == GateVerdict.Pass && EvalFaith(ab7, 4) == GateVerdict.Reject && EvalFaith(ab4, 7) == GateVerdict.Pass && EvalFaith(ab7, 7) == GateVerdict.Pass && EvalFaith(ab7, 6) == GateVerdict.Reject,
            "gate.SOR56.two605IndependentThresholds.tv4.tv7", "f4: " + EvalFaith(ab4, 4) + "/" + EvalFaith(ab7, 4) + " f6ab7=" + EvalFaith(ab7, 6) + " f7: " + EvalFaith(ab4, 7) + "/" + EvalFaith(ab7, 7));
        R.Ok(EvalFaith(tc56.abilities[0], 99, 0, 0) == GateVerdict.Unsupported, "gate.bodyAbility.trigger0.unsupported", "=" + EvalFaith(tc56.abilities[0], 99, 0, 0));
        R.Ok(EvalFaith(null, 99) == GateVerdict.Unsupported, "gate.nullAbility.unsupported", "=" + EvalFaith(null, 99));

        // 合成形状越界（纯 DTO，不改 truth）
        Func<int, int, int, GateVerdict> syn = (trigger, tv, ctx) => EvalFaith(new CardAbilitiesTruth.AbilityDto { trigger = trigger, triggerValue = tv, abilityContext = ctx }, 99, 0, trigger);
        R.Ok(syn(604, 4, 50) == GateVerdict.Unsupported && syn(606, 4, 50) == GateVerdict.Unsupported && syn(0, 0, 0) == GateVerdict.Unsupported, "gate.synthetic.non600605.unsupported", "604=" + syn(604, 4, 50) + " 606=" + syn(606, 4, 50) + " 0=" + syn(0, 0, 0));
        R.Ok(syn(605, 0, 50) == GateVerdict.Unsupported && syn(605, -1, 50) == GateVerdict.Unsupported && syn(605, 4, 0) == GateVerdict.Unsupported && syn(605, 4, 40) == GateVerdict.Unsupported && syn(605, 4, 30) == GateVerdict.Unsupported,
            "gate.synthetic.tvNonPositive.or.contextNot50.unsupported", "tv0=" + syn(605, 0, 50) + " tv-1=" + syn(605, -1, 50) + " ctx0=" + syn(605, 4, 0) + " ctx40=" + syn(605, 4, 40) + " ctx30=" + syn(605, 4, 30));
        R.Ok(EvalFaith(new CardAbilitiesTruth.AbilityDto { trigger = 605, triggerValue = 4, abilityContext = 50, priority = 3 }, 99) == GateVerdict.Unsupported
            && EvalFaith(new CardAbilitiesTruth.AbilityDto { trigger = 605, triggerValue = 4, abilityContext = 50, randomAbilityChoice = 1 }, 99) == GateVerdict.Unsupported,
            "gate.synthetic.priorityOrRandom.unsupported", "priority3/random1");
        R.Ok(EvalFaith(new CardAbilitiesTruth.AbilityDto { trigger = 605, triggerValue = 4, abilityContext = 50, multiCountCriteria = new CardAbilitiesTruth.CriteriaDto { friendlyUnits = 1 } }, 99) == GateVerdict.Unsupported
            && EvalFaith(new CardAbilitiesTruth.AbilityDto { trigger = 605, triggerValue = 4, abilityContext = 50, boardCriteria = new CardAbilitiesTruth.CriteriaDto { playerTurn = 10 } }, 99) == GateVerdict.Unsupported
            && EvalFaith(new CardAbilitiesTruth.AbilityDto { trigger = 605, triggerValue = 4, abilityContext = 50, actingCardCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 30 } }, 99) == GateVerdict.Unsupported
            && EvalFaith(new CardAbilitiesTruth.AbilityDto { trigger = 605, triggerValue = 4, abilityContext = 50, targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 30 } }, 99) == GateVerdict.Unsupported,
            "gate.synthetic.criteriaGatesNonVacuous.unsupported", "multi/board/acting/target");
        R.Ok(TcZero(Tc.Now()) && OldAllZero(OldC.Now()), "gate.pureReadOnly.noCounters", "tc=" + Tc.Now().Text() + " old=" + OldC.Now().Text());
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    //  SECTION 3 · POS 自然打出：真实 PlayTactic（卡费仍由旧路收；本帧整卡接管正文+付费）
    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    static void SecPosSor53(OwnerAssertReporter R, List<CardDef> pool)
    {
        var card = Get(pool, "SOR53");
        // faith=3 < tv4：只正文 3 伤
        ResetAll(); var ctx = NewCtx(pool, 53501); var ps = ctx.Players[0]; ps.Faith = 3; UnitState f1, f2, e1, e2; Field(ctx, out f1, out f2, out e1, out e2);
        int code = PlayNatural(ctx, card, 5, e1); var c = Tc.Now(); var o = OldC.Now();
        R.Ok(code == RuleCodes.OK && ps.Energy == 27 && ps.Faith == 3 && ps.SpiritStones == 0 && ps.Hand.Count == 0 && ps.Discard.Count == 1, "pos.SOR53.faith3.codeCostResources", "code=" + code + " energy=" + ps.Energy + " faith=" + ps.Faith + " spirit=" + ps.SpiritStones + " hand=" + ps.Hand.Count + " discard=" + ps.Discard.Count);
        R.Ok(e1.Health == 7 && e2.Health == 4 && f1.Attack == 2 && f1.Health == 5 && f2.Attack == 1 && f2.Health == 3, "pos.SOR53.faith3.bodyOnly.enemy10to7", "e1=" + e1.Health + "/" + e1.MaxHealth + " e2=" + e2.Health + " f1=" + f1.Attack + "/" + f1.Health + " f2=" + f2.Attack + "/" + f2.Health);
        R.Ok(TcIs(c, 1, 1, 0, 1, 1, 0, 1, 0, 0, 0, 0, 1, 1), "pos.SOR53.faith3.counters", c.Text());
        R.Ok(TrigCount(ctx, "UseFaith", -1) == 0 && TrigCount(ctx, "UseSpiritStone", -1) == 0 && OldFramesZero(o), "pos.SOR53.faith3.noEvent.oldFramesZero", "sigFaith=" + TrigCount(ctx, "UseFaith", -1) + " old=" + o.Text());

        // faith=4 == tv：正文 3 + 付费 3（门槛不扣信仰）
        ResetAll(); ctx = NewCtx(pool, 53502); ps = ctx.Players[0]; ps.Faith = 4; Field(ctx, out f1, out f2, out e1, out e2);
        code = PlayNatural(ctx, card, 5, e1); c = Tc.Now(); o = OldC.Now();
        R.Ok(code == RuleCodes.OK && ps.Energy == 27 && ps.Faith == 4 && ps.SpiritStones == 0 && ps.Hand.Count == 0 && ps.Discard.Count == 1, "pos.SOR53.faith4exact.codeCostResources.faithNotSpent", "code=" + code + " energy=" + ps.Energy + " faith=" + ps.Faith + " spirit=" + ps.SpiritStones + " hand=" + ps.Hand.Count + " discard=" + ps.Discard.Count);
        R.Ok(e1.Health == 4 && e2.Health == 4 && f1.Health == 5 && f2.Health == 3, "pos.SOR53.faith4exact.body3thenpaid3.enemy10to4", "e1=" + e1.Health + " e2=" + e2.Health);
        R.Ok(TcIs(c, 1, 1, 0, 1, 1, 1, 0, 1, 1, 1, 0, 1, 0), "pos.SOR53.faith4exact.counters", c.Text());
        R.Ok(TrigCount(ctx, "UseFaith", -1) == 1 && TrigCount(ctx, "UseSpiritStone", -1) == 0 && OldFramesZero(o), "pos.SOR53.faith4exact.oneUseFaithEvent.oldFramesZero", "sigFaith=" + TrigCount(ctx, "UseFaith", -1) + " old=" + o.Text());

        // faith=9 > tv：仍只施放一次付费（无倍率/不重复）
        ResetAll(); ctx = NewCtx(pool, 53503); ps = ctx.Players[0]; ps.Faith = 9; Field(ctx, out f1, out f2, out e1, out e2);
        code = PlayNatural(ctx, card, 5, e1); c = Tc.Now();
        R.Ok(code == RuleCodes.OK && ps.Faith == 9 && e1.Health == 4 && TcIs(c, 1, 1, 0, 1, 1, 1, 0, 1, 1, 1, 0, 1, 0) && TrigCount(ctx, "UseFaith", -1) == 1, "pos.SOR53.faith9.noDoublePaid.onceOnly", "e1=" + e1.Health + " tc=" + c.Text() + " sig=" + TrigCount(ctx, "UseFaith", -1));
        ResetAll();
    }

    static void SecPosSor44(OwnerAssertReporter R, List<CardDef> pool)
    {
        var card = Get(pool, "SOR44");
        // faith=4 < tv5：正文 EOT +2/+2 点定友方；不抽牌
        ResetAll(); var ctx = NewCtx(pool, 53511); var ps = ctx.Players[0]; ps.Faith = 4; UnitState f1, f2, e1, e2; Field(ctx, out f1, out f2, out e1, out e2);
        int code = PlayNatural(ctx, card, 1, f1); var c = Tc.Now(); var o = OldC.Now();
        R.Ok(code == RuleCodes.OK && ps.Energy == 29 && ps.Faith == 4 && ps.Hand.Count == 0 && ps.Deck.Count == 24 && ps.Discard.Count == 1, "pos.SOR44.faith4.codeCost.noDraw", "code=" + code + " energy=" + ps.Energy + " faith=" + ps.Faith + " hand=" + ps.Hand.Count + " deck=" + ps.Deck.Count + " discard=" + ps.Discard.Count);
        R.Ok(f1.Attack == 4 && f1.RangedAttack == 2 && f1.TempBuffs != null && f1.TempBuffs.Count == 2 && f2.Attack == 1 && f2.RangedAttack == 0 && e1.Attack == 2 && e1.Health == 10, "pos.SOR44.faith4.bodyEotMelee2Range2.onChosenOnly", "f1 atk=" + f1.Attack + " rng=" + f1.RangedAttack + " tmp=" + (f1.TempBuffs == null ? -1 : f1.TempBuffs.Count) + " f2 atk=" + f2.Attack + " rng=" + f2.RangedAttack);
        R.Ok(TcIs(c, 1, 1, 0, 1, 1, 0, 1, 0, 0, 0, 0, 1, 1) && TrigCount(ctx, "UseFaith", -1) == 0 && OldFramesZero(o), "pos.SOR44.faith4.counters.noEvent.oldFramesZero", c.Text() + " old=" + o.Text());

        // faith=5 == tv：正文 +2/+2，再付费抽 1 张（LineA.Draw → RuleCore.Draw）
        ResetAll(); ctx = NewCtx(pool, 53512); ps = ctx.Players[0]; ps.Faith = 5; Field(ctx, out f1, out f2, out e1, out e2);
        code = PlayNatural(ctx, card, 1, f1); c = Tc.Now(); o = OldC.Now();
        R.Ok(code == RuleCodes.OK && ps.Energy == 29 && ps.Faith == 5 && ps.Hand.Count == 1 && ps.Deck.Count == 23 && ps.Discard.Count == 1, "pos.SOR44.faith5exact.paidDraw1.hand0to1.deck24to23", "code=" + code + " energy=" + ps.Energy + " faith=" + ps.Faith + " hand=" + ps.Hand.Count + " deck=" + ps.Deck.Count + " discard=" + ps.Discard.Count);
        R.Ok(f1.Attack == 4 && f1.RangedAttack == 2 && f2.Attack == 1 && f2.RangedAttack == 0 && e1.Health == 10 && e2.Health == 4, "pos.SOR44.faith5exact.bodyAppliedOnce.othersUntouched", "f1 atk=" + f1.Attack + " rng=" + f1.RangedAttack + " f2 atk=" + f2.Attack + " rng=" + f2.RangedAttack);
        R.Ok(TcIs(c, 1, 1, 0, 1, 1, 1, 0, 1, 1, 1, 0, 1, 0) && TrigCount(ctx, "UseFaith", -1) == 1 && OldFramesZero(o), "pos.SOR44.faith5exact.counters.oneEvent.oldFramesZero", c.Text() + " sigFaith=" + TrigCount(ctx, "UseFaith", -1) + " old=" + o.Text());
        ResetAll();
    }

    static void SecPosSor54(OwnerAssertReporter R, List<CardDef> pool)
    {
        var card = Get(pool, "SOR54");
        // faith=3 <4：正文 PTS 近战+2 给全部友方督军+随从（f1/f2/hero = 3 目标）
        ResetAll(); var ctx = NewCtx(pool, 53521); var ps = ctx.Players[0]; ps.Faith = 3; UnitState f1, f2, e1, e2; Field(ctx, out f1, out f2, out e1, out e2);
        var hero = ps.Warlord; int hAtk0 = hero.Attack; int tmp0 = f1.TempBuffs == null ? 0 : f1.TempBuffs.Count;
        int code = PlayNatural(ctx, card, -1, null); var c = Tc.Now(); var o = OldC.Now();
        R.Ok(code == RuleCodes.OK && ps.Energy == 26 && ps.Faith == 3 && ps.Discard.Count == 1, "pos.SOR54.faith3.codeCostResources", "code=" + code + " energy=" + ps.Energy + " faith=" + ps.Faith + " discard=" + ps.Discard.Count);
        R.Ok(f1.Attack == 4 && f2.Attack == 3 && hero.Attack == hAtk0 + 2 && f1.RangedAttack == 0 && f2.RangedAttack == 0 && f1.TempBuffs != null && f1.TempBuffs.Count == tmp0 + 1
            && e1.Attack == 2 && e2.Attack == 1 && e1.Health == 10 && e1.MaxHealth == 10, "pos.SOR54.faith3.bodyPtsMelee2.onAllFriendlyHeroAndMinions", "f1 atk=" + f1.Attack + " tmp=" + (f1.TempBuffs == null ? -1 : f1.TempBuffs.Count) + " f2 atk=" + f2.Attack + " hero atk " + hAtk0 + "->" + hero.Attack);
        R.Ok(TcIs(c, 1, 1, 0, 1, 3, 0, 1, 0, 0, 0, 0, 1, 1) && TrigCount(ctx, "UseFaith", -1) == 0 && OldFramesZero(o), "pos.SOR54.faith3.counters.oldFramesZero", c.Text() + " old=" + o.Text());

        // faith=4 == tv：正文 +2 近战，再付费 +1 近战（PTS，同一友方池）⇒ 合计 +3
        ResetAll(); ctx = NewCtx(pool, 53522); ps = ctx.Players[0]; ps.Faith = 4; Field(ctx, out f1, out f2, out e1, out e2);
        hero = ps.Warlord; hAtk0 = hero.Attack; tmp0 = f1.TempBuffs == null ? 0 : f1.TempBuffs.Count;
        code = PlayNatural(ctx, card, -1, null); c = Tc.Now(); o = OldC.Now();
        R.Ok(code == RuleCodes.OK && ps.Energy == 26 && ps.Faith == 4 && ps.Discard.Count == 1, "pos.SOR54.faith4exact.codeCostResources.faithNotSpent", "code=" + code + " energy=" + ps.Energy + " faith=" + ps.Faith);
        R.Ok(f1.Attack == 5 && f2.Attack == 4 && hero.Attack == hAtk0 + 3 && f1.RangedAttack == 0 && f2.RangedAttack == 0 && f1.TempBuffs != null && f1.TempBuffs.Count == tmp0 + 2
            && e1.Attack == 2 && e2.Attack == 1 && e1.MaxHealth == 10 && e2.MaxHealth == 4, "pos.SOR54.faith4exact.body2pluspaid1.ptsOnFriendlyPool", "f1 atk=" + f1.Attack + " tmp=" + (f1.TempBuffs == null ? -1 : f1.TempBuffs.Count) + " f2 atk=" + f2.Attack + " hero atk " + hAtk0 + "->" + hero.Attack);
        R.Ok(TcIs(c, 1, 1, 0, 1, 3, 1, 0, 1, 1, 3, 0, 1, 0) && TrigCount(ctx, "UseFaith", -1) == 1 && OldFramesZero(o), "pos.SOR54.faith4exact.counters.oneEvent.oldFramesZero", c.Text() + " old=" + o.Text());
        ResetAll();
    }

    static void SecPosSor56(OwnerAssertReporter R, List<CardDef> pool)
    {
        var card = Get(pool, "SOR56");
        // faith=3：仅正文 永久+2 生命（3 目标）
        ResetAll(); var ctx = NewCtx(pool, 53531); var ps = ctx.Players[0]; ps.Faith = 3; UnitState f1, f2, e1, e2; Field(ctx, out f1, out f2, out e1, out e2);
        var hero = ps.Warlord; int hHp0 = hero.Health, hMax0 = hero.MaxHealth;
        int code = PlayNatural(ctx, card, -1, null); var c = Tc.Now(); var o = OldC.Now();
        R.Ok(code == RuleCodes.OK && ps.Energy == 28 && ps.Faith == 3 && ps.Discard.Count == 1, "pos.SOR56.faith3.codeCostResources", "code=" + code + " energy=" + ps.Energy + " faith=" + ps.Faith);
        R.Ok(f1.Health == 7 && f1.MaxHealth == 7 && f2.Health == 5 && f2.MaxHealth == 5 && hero.Health == hHp0 + 2 && hero.MaxHealth == hMax0 + 2 && f1.Attack == 2 && f2.Attack == 1 && e1.MaxHealth == 10 && e2.MaxHealth == 4,
            "pos.SOR56.faith3.bodyPermHealth2.allFriendlyPool", "f1 hp=" + f1.Health + "/" + f1.MaxHealth + " f2 hp=" + f2.Health + "/" + f2.MaxHealth + " hero hp " + hHp0 + "/" + hMax0 + "->" + hero.Health + "/" + hero.MaxHealth);
        R.Ok(TcIs(c, 1, 1, 0, 1, 3, 0, 2, 0, 0, 0, 0, 2, 2) && TrigCount(ctx, "UseFaith", -1) == 0 && TrigCount(ctx, "UseFaith", 1) == 0 && TrigCount(ctx, "UseFaith", 2) == 0 && OldFramesZero(o), "pos.SOR56.faith3.counters.paidRejected2.noEvent.oldFramesZero", c.Text() + " old=" + o.Text());

        // faith=4：正文 +2 生命，再 ab1(tv4) +1 生命 ⇒ +3；ab2(tv7) Reject
        ResetAll(); ctx = NewCtx(pool, 53532); ps = ctx.Players[0]; ps.Faith = 4; Field(ctx, out f1, out f2, out e1, out e2);
        hero = ps.Warlord; hHp0 = hero.Health; hMax0 = hero.MaxHealth;
        code = PlayNatural(ctx, card, -1, null); c = Tc.Now(); o = OldC.Now();
        R.Ok(code == RuleCodes.OK && ps.Energy == 28 && ps.Faith == 4, "pos.SOR56.faith4exact.codeCostResources", "code=" + code + " energy=" + ps.Energy + " faith=" + ps.Faith);
        R.Ok(f1.Health == 8 && f1.MaxHealth == 8 && f2.Health == 6 && f2.MaxHealth == 6 && hero.Health == hHp0 + 3 && hero.MaxHealth == hMax0 + 3 && f1.Attack == 2 && f2.Attack == 1 && f1.RangedAttack == 0 && e1.MaxHealth == 10,
            "pos.SOR56.faith4exact.body2plusAb1Health1.total3", "f1 hp=" + f1.Health + "/" + f1.MaxHealth + " f2 hp=" + f2.Health + "/" + f2.MaxHealth + " hero hp=" + hero.Health + "/" + hero.MaxHealth);
        R.Ok(TcIs(c, 1, 1, 0, 1, 3, 1, 1, 1, 1, 3, 0, 2, 1) && TrigCount(ctx, "UseFaith", 1) == 1 && TrigCount(ctx, "UseFaith", 2) == 0 && TrigCount(ctx, "UseFaith", -1) == 0 && OldFramesZero(o), "pos.SOR56.faith4exact.counters.onlyAb1Event", c.Text() + " realIdx1=" + TrigCount(ctx, "UseFaith", 1) + " idx2=" + TrigCount(ctx, "UseFaith", 2) + " old=" + o.Text());

        // faith=6：同 faith=4（tv7 不足）
        ResetAll(); ctx = NewCtx(pool, 53533); ps = ctx.Players[0]; ps.Faith = 6; Field(ctx, out f1, out f2, out e1, out e2);
        code = PlayNatural(ctx, card, -1, null); c = Tc.Now();
        R.Ok(code == RuleCodes.OK && ps.Faith == 6 && f1.Health == 8 && f1.MaxHealth == 8 && f2.Health == 6 && f2.MaxHealth == 6 && f1.Attack == 2 && f2.Attack == 1 && TcIs(c, 1, 1, 0, 1, 3, 1, 1, 1, 1, 3, 0, 2, 1) && TrigCount(ctx, "UseFaith", 1) == 1 && TrigCount(ctx, "UseFaith", 2) == 0,
            "pos.SOR56.faith6.sameAs4.ab2StillRejected", "f1=" + f1.Health + "/" + f1.MaxHealth + " atk=" + f1.Attack + " tc=" + c.Text());

        // faith=7 == tv7：ab1 + ab2 两条都触发 ⇒ +2 生命 +1/+1；两条 UseFaith 事件带 AbilityIndex 1/2
        ResetAll(); ctx = NewCtx(pool, 53534); ps = ctx.Players[0]; ps.Faith = 7; Field(ctx, out f1, out f2, out e1, out e2);
        hero = ps.Warlord; hHp0 = hero.Health; hMax0 = hero.MaxHealth; int hAtk1 = hero.Attack, hRng1 = hero.RangedAttack;
        code = PlayNatural(ctx, card, -1, null); c = Tc.Now(); o = OldC.Now();
        R.Ok(code == RuleCodes.OK && ps.Energy == 28 && ps.Faith == 7 && ps.SpiritStones == 0 && ps.Hand.Count == 0, "pos.SOR56.faith7.allBoth.codeCostResources.faithStill7", "code=" + code + " energy=" + ps.Energy + " faith=" + ps.Faith + " spirit=" + ps.SpiritStones + " hand=" + ps.Hand.Count);
        R.Ok(f1.Health == 8 && f1.MaxHealth == 8 && f2.Health == 6 && f2.MaxHealth == 6 && hero.Health == hHp0 + 3 && hero.MaxHealth == hMax0 + 3
            && f1.Attack == 3 && f1.RangedAttack == 1 && f2.Attack == 2 && f2.RangedAttack == 1 && hero.Attack == hAtk1 + 1 && hero.RangedAttack == hRng1 + 1 && e1.Health == 10 && e2.Health == 4,
            "pos.SOR56.faith7.bodyHealth2.plusAb1Health1.plusAb2MeleeRange1", "f1 " + f1.Attack + "/" + f1.RangedAttack + " hp=" + f1.Health + "/" + f1.MaxHealth + " f2 " + f2.Attack + "/" + f2.RangedAttack + " hp=" + f2.Health + "/" + f2.MaxHealth + " hero " + hero.Attack + "/" + hero.RangedAttack + " hp=" + hero.Health + "/" + hero.MaxHealth);
        R.Ok(TcIs(c, 1, 1, 0, 1, 3, 2, 0, 2, 2, 6, 0, 2, 0) && TrigCount(ctx, "UseFaith", 1) == 1 && TrigCount(ctx, "UseFaith", 2) == 1 && TrigCount(ctx, "UseFaith", -1) == 0 && OldFramesZero(o), "pos.SOR56.faith7.counters.twoGroupsIdx1And2.oldFramesZero", c.Text() + " idx1=" + TrigCount(ctx, "UseFaith", 1) + " idx2=" + TrigCount(ctx, "UseFaith", 2) + " old=" + o.Text());
        ResetAll();
    }

    static void SecPosSor55(OwnerAssertReporter R, List<CardDef> pool)
    {
        var card = Get(pool, "SOR55");
        // faith=1 <2：正文 [伤害1 → 护甲+1 永久]；休眠 damage1 不二次施加；付费不跑
        ResetAll(); var ctx = NewCtx(pool, 53541); var ps = ctx.Players[0]; ps.Faith = 1; UnitState f1, f2, e1, e2; Field(ctx, out f1, out f2, out e1, out e2);
        int code = PlayNatural(ctx, card, 1, f1); var c = Tc.Now(); var o = OldC.Now();
        R.Ok(code == RuleCodes.OK && ps.Energy == 29 && ps.Faith == 1 && ps.Discard.Count == 1, "pos.SOR55.faith1.codeCostResources", "code=" + code + " energy=" + ps.Energy + " faith=" + ps.Faith);
        R.Ok(f1.Health == 4 && f1.MaxHealth == 5 && f1.Armor == 1 && f2.Health == 3 && f2.Armor == 0 && e1.Health == 10 && e2.Health == 4, "pos.SOR55.faith1.bodyDmg1ThenArmour1.dormantNotApplied", "f1 hp=" + f1.Health + "/" + f1.MaxHealth + " arm=" + f1.Armor + " f2 hp=" + f2.Health + " arm=" + f2.Armor);
        R.Ok(TcIs(c, 1, 1, 0, 2, 2, 0, 1, 0, 0, 0, 0, 1, 1) && TrigCount(ctx, "UseFaith", -1) == 0 && OldFramesZero(o), "pos.SOR55.faith1.counters.noEvent.oldFramesZero", c.Text() + " old=" + o.Text());

        // faith=2 == tv：正文 伤害1→护甲+1，付费 再护甲+1 ⇒ 护甲2、生命只掉1（休眠伤害不再扣）
        ResetAll(); ctx = NewCtx(pool, 53542); ps = ctx.Players[0]; ps.Faith = 2; Field(ctx, out f1, out f2, out e1, out e2);
        code = PlayNatural(ctx, card, 1, f1); c = Tc.Now(); o = OldC.Now();
        R.Ok(code == RuleCodes.OK && ps.Energy == 29 && ps.Faith == 2, "pos.SOR55.faith2exact.codeCostResources", "code=" + code + " energy=" + ps.Energy + " faith=" + ps.Faith);
        R.Ok(f1.Health == 4 && f1.MaxHealth == 5 && f1.Armor == 2 && f1.Keywords.ContainsKey("armour") && f2.Armor == 0 && f2.Health == 3 && e1.Health == 10 && e2.Health == 4, "pos.SOR55.faith2exact.bodyDmg1ThenArmour2Total.dormantDamageNotReapplied", "f1 hp=" + f1.Health + "/" + f1.MaxHealth + " arm=" + f1.Armor + " kw=" + f1.Keywords.Count + " f2 arm=" + f2.Armor);
        R.Ok(TcIs(c, 1, 1, 0, 2, 2, 1, 0, 1, 1, 1, 0, 1, 0) && TrigCount(ctx, "UseFaith", -1) == 1 && OldFramesZero(o), "pos.SOR55.faith2exact.counters.oneEvent.oldFramesZero", c.Text() + " old=" + o.Text());
        ResetAll();
    }

    static void SecPosRighteous(OwnerAssertReporter R, List<CardDef> pool)
    {
        const string RID = "f104d4c21abe84546abc9365d9eda8dd";
        var card = Get(pool, RID);
        // faith=3 <4：正文 EOT +1/+1 给全部友方（3 目标），不治疗
        ResetAll(); var ctx = NewCtx(pool, 53551); var ps = ctx.Players[0]; ps.Faith = 3; UnitState f1, f2, e1, e2; Field(ctx, out f1, out f2, out e1, out e2);
        f1.Health = 2; f2.Health = 1; var hero = ps.Warlord; int hAtk0 = hero.Attack, hRng0 = hero.RangedAttack, hMax0 = hero.MaxHealth; hero.Health = hMax0 - 2;
        int code = PlayNatural(ctx, card, -1, null); var c = Tc.Now(); var o = OldC.Now();
        R.Ok(code == RuleCodes.OK && ps.Energy == 28 && ps.Faith == 3 && ps.Discard.Count == 1, "pos.Righteous.faith3.codeCostResources", "code=" + code + " energy=" + ps.Energy + " faith=" + ps.Faith);
        R.Ok(f1.Attack == 3 && f1.RangedAttack == 1 && f1.TempBuffs != null && f1.TempBuffs.Count == 2 && f2.Attack == 2 && f2.RangedAttack == 1 && hero.Attack == hAtk0 + 1 && hero.RangedAttack == hRng0 + 1
            && f1.Health == 2 && f2.Health == 1 && hero.Health == hMax0 - 2 && e1.Attack == 2 && e1.Health == 10, "pos.Righteous.faith3.bodyEotStats1_1.noHeal", "f1 atk=" + f1.Attack + " rng=" + f1.RangedAttack + " tmp=" + f1.TempBuffs.Count + " hp=" + f1.Health + " f2 atk=" + f2.Attack + " hp=" + f2.Health + " hero hp=" + hero.Health);
        R.Ok(TcIs(c, 1, 1, 0, 1, 3, 0, 1, 0, 0, 0, 0, 1, 1) && o.V23Heals == 0 && o.V23HealActual == 0 && TrigCount(ctx, "UseFaith", -1) == 0 && OldFramesZero(o), "pos.Righteous.faith3.counters.noHealCalls.noEvent", c.Text() + " old=" + o.Text());

        // faith=4 == tv：正文 EOT +1/+1 → 付费 lg0 再 EOT +1/+1（合计 +2/+2）→ lg1 ca20 Heal 1 给全部友方（休眠 damage1/buff 不施加）
        ResetAll(); ctx = NewCtx(pool, 53552); ps = ctx.Players[0]; ps.Faith = 4; Field(ctx, out f1, out f2, out e1, out e2);
        f1.Health = 2; f2.Health = 1; hero = ps.Warlord; hAtk0 = hero.Attack; hRng0 = hero.RangedAttack; hMax0 = hero.MaxHealth; hero.Health = hMax0 - 2;
        code = PlayNatural(ctx, card, -1, null); c = Tc.Now(); o = OldC.Now();
        R.Ok(code == RuleCodes.OK && ps.Energy == 28 && ps.Faith == 4 && ps.SpiritStones == 0 && ps.Hand.Count == 0 && ps.Discard.Count == 1, "pos.Righteous.faith4exact.codeCostResources.faithNotSpent", "code=" + code + " energy=" + ps.Energy + " faith=" + ps.Faith);
        R.Ok(f1.Attack == 4 && f1.RangedAttack == 2 && f1.TempBuffs != null && f1.TempBuffs.Count == 4 && f1.Health == 3 && f1.MaxHealth == 5
            && f2.Attack == 3 && f2.RangedAttack == 2 && f2.TempBuffs != null && f2.TempBuffs.Count == 4 && f2.Health == 2 && f2.MaxHealth == 3
            && hero.Attack == hAtk0 + 2 && hero.RangedAttack == hRng0 + 2 && hero.Health == hMax0 - 1 && hero.MaxHealth == hMax0
            && e1.Attack == 2 && e1.Health == 10 && e2.Health == 4,
            "pos.Righteous.faith4exact.bodyStats1.paidStats1AndHeal1.dormantDamageNotDealt", "f1 " + f1.Attack + "/" + f1.RangedAttack + " tmp=" + f1.TempBuffs.Count + " hp=" + f1.Health + "/" + f1.MaxHealth + " f2 " + f2.Attack + "/" + f2.RangedAttack + " tmp=" + f2.TempBuffs.Count + " hp=" + f2.Health + "/" + f2.MaxHealth + " hero atk=" + hero.Attack + " rng=" + hero.RangedAttack + " hp=" + hero.Health + "/" + hero.MaxHealth);
        R.Ok(TcIs(c, 1, 1, 0, 1, 3, 1, 0, 2, 2, 6, 0, 1, 0) && o.V23Heals == 3 && o.V23HealActual == 3 && o.V23StatHits >= 3 && TrigCount(ctx, "UseFaith", -1) == 1 && OldFramesZero(o),
            "pos.Righteous.faith4exact.counters.heal3actual3.paidHits6.oneEvent", c.Text() + " old=" + o.Text() + " sig=" + TrigCount(ctx, "UseFaith", -1));
        ResetAll();
    }

    static void SecPosAsh54(OwnerAssertReporter R, List<CardDef> pool)
    {
        var card = Get(pool, "ASH54");
        // spirit=1 < tv2：只正文 8 伤点定 e1；不扣石、不施放付费
        ResetAll(); var ctx = NewCtx(pool, 53561); var ps = ctx.Players[0]; ps.SpiritStones = 1; UnitState f1, f2, e1, e2; Field(ctx, out f1, out f2, out e1, out e2);
        var eh = ctx.Players[1].Warlord; int ehHp0 = eh.Health;
        int code = PlayNatural(ctx, card, 5, e1); var c = Tc.Now(); var o = OldC.Now();
        R.Ok(code == RuleCodes.OK && ps.Energy == 22 && ps.Faith == 0 && ps.SpiritStones == 1 && ps.Hand.Count == 0 && ps.Discard.Count == 1, "pos.ASH54.spirit1.codeCostResources.noSpend", "code=" + code + " energy=" + ps.Energy + " spirit=" + ps.SpiritStones + " discard=" + ps.Discard.Count);
        R.Ok(e1.Health == 2 && e1.IsAlive && e2.Health == 4 && e2.IsAlive && eh.Health == ehHp0 && f1.Health == 5 && f2.Health == 3, "pos.ASH54.spirit1.body8Only.neighboursUntouched", "e1=" + e1.Health + " e2=" + e2.Health + " enemyHero=" + eh.Health + " f1=" + f1.Health);
        R.Ok(TcIs(c, 1, 1, 0, 1, 1, 0, 1, 0, 0, 0, 0, 0, 0) && TrigCount(ctx, "UseSpiritStone", -1) == 0 && OldFramesZero(o), "pos.ASH54.spirit1.counters.paidRejected.noEvent.oldFramesZero", c.Text() + " old=" + o.Text());

        // spirit=2 == tv：正文 8 伤 → 扣 2 石（2→0）→ 付费 4 伤打 e1 的敌方邻居 {敌督军, e2}（不含锚点 e1）
        ResetAll(); ctx = NewCtx(pool, 53562); ps = ctx.Players[0]; ps.SpiritStones = 2; Field(ctx, out f1, out f2, out e1, out e2);
        eh = ctx.Players[1].Warlord; ehHp0 = eh.Health;
        code = PlayNatural(ctx, card, 5, e1); c = Tc.Now(); o = OldC.Now();
        R.Ok(code == RuleCodes.OK && ps.Energy == 22 && ps.Faith == 0 && ps.SpiritStones == 0 && ps.Hand.Count == 0 && ps.Discard.Count == 1, "pos.ASH54.spirit2exact.codeCostResources.paid2stones2to0", "code=" + code + " energy=" + ps.Energy + " faith=" + ps.Faith + " spirit=" + ps.SpiritStones + " hand=" + ps.Hand.Count);
        R.Ok(e1.Health == 2 && e1.IsAlive && e2.Health <= 0 && !e2.IsAlive && eh.Health == ehHp0 - 4 && f1.Health == 5 && f2.Health == 3 && f1.Attack == 2, "pos.ASH54.spirit2exact.bodyE1To2.paidTa110HitsEnemyHeroAndE2.anchorExcluded.doesNotHitFriends", "e1=" + e1.Health + " e2=" + e2.Health + "/alive" + (e2.IsAlive ? 1 : 0) + " enemyHero " + ehHp0 + "->" + eh.Health + " f1=" + f1.Health + " f2=" + f2.Health);
        R.Ok(TcIs(c, 1, 1, 0, 1, 1, 1, 0, 1, 1, 2, 2, 0, 0) && TrigCount(ctx, "UseSpiritStone", -1) == 1 && OldFramesZero(o), "pos.ASH54.spirit2exact.counters.paidHits2.paidSpirit2.oneEvent.oldFramesZero", c.Text() + " sigSpirit=" + TrigCount(ctx, "UseSpiritStone", -1) + " old=" + o.Text());

        // spirit=5 > tv：只扣 2（5→3），效果同 exact（不是全扣/不是按余额放大）
        ResetAll(); ctx = NewCtx(pool, 53563); ps = ctx.Players[0]; ps.SpiritStones = 5; Field(ctx, out f1, out f2, out e1, out e2);
        eh = ctx.Players[1].Warlord; ehHp0 = eh.Health;
        code = PlayNatural(ctx, card, 5, e1); c = Tc.Now();
        R.Ok(code == RuleCodes.OK && ps.SpiritStones == 3 && e1.Health == 2 && e2.Health <= 0 && !e2.IsAlive && eh.Health == ehHp0 - 4 && TcIs(c, 1, 1, 0, 1, 1, 1, 0, 1, 1, 2, 2, 0, 0) && TrigCount(ctx, "UseSpiritStone", -1) == 1,
            "pos.ASH54.spirit5.onlyTv2Spent.5to3.sameEffect", "spirit=" + ps.SpiritStones + " e1=" + e1.Health + " e2=" + e2.Health + " enemyHero=" + eh.Health + " tc=" + c.Text());
        ResetAll();
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    //  SECTION 4 · NEG / EDGE：越形零半执行 / 未证口径 / 运行期投影 / 免付边界 / 空目标
    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    static string BoardFingerprint(BattleContext ctx, UnitState f1, UnitState f2, UnitState e1, UnitState e2)
    {
        var ps = ctx.Players[0];
        return "energy=" + ps.Energy + " faith=" + ps.Faith + " spirit=" + ps.SpiritStones + " hand=" + ps.Hand.Count + " deck=" + ps.Deck.Count + " discard=" + ps.Discard.Count
            + " f1=" + f1.Attack + "/" + f1.RangedAttack + "/" + f1.Armor + "/" + f1.Health + "/" + f1.MaxHealth + "/" + (f1.TempBuffs == null ? -1 : f1.TempBuffs.Count)
            + " f2=" + f2.Attack + "/" + f2.RangedAttack + "/" + f2.Armor + "/" + f2.Health + "/" + f2.MaxHealth
            + " e1=" + e1.Attack + "/" + e1.Armor + "/" + e1.Health + "/" + e1.MaxHealth + "/" + (e1.TempBuffs == null ? -1 : e1.TempBuffs.Count)
            + " e2=" + e2.Attack + "/" + e2.Armor + "/" + e2.Health + "/" + e2.MaxHealth
            + " hero0=" + ps.Warlord.Health + "/" + ps.Warlord.MaxHealth + " hero1=" + ctx.Players[1].Warlord.Health + "/" + ctx.Players[1].Warlord.MaxHealth;
    }

    static void SectionNegOutOfShape(OwnerAssertReporter R, List<CardDef> pool)
    {
        // 20 张未认领付费战术：高资源 + 真实执行体直调 ⇒ 整卡 NotMine、零 Drift、零半执行、零旧计数
        for (int i = 0; i < NonOwned20.Length; i++)
        {
            string id = NonOwned20[i]; var card = Get(pool, id);
            ResetAll(); var ctx = NewCtx(pool, 53600 + i); var ps = ctx.Players[0]; ps.Faith = 20; ps.SpiritStones = 20;
            UnitState f1, f2, e1, e2; Field(ctx, out f1, out f2, out e1, out e2);
            string fp0 = BoardFingerprint(ctx, f1, f2, e1, e2);
            int fired = -1, bodyFired = -1, paidAct = -1; bool spAct = false; int ret = -999; string err = null;
            try { ret = RuleCore.LineCPaidTacticTryExecuteForTest(ctx, 0, card, e1, out spAct, out paidAct, out fired, out bodyFired); } catch (Exception ex) { err = ex.GetType().Name + ": " + ex.Message; }
            var c = Tc.Now(); var o = OldC.Now(); string fp1 = BoardFingerprint(ctx, f1, f2, e1, e2);
            R.Ok(err == null && ret == 0 && !spAct && paidAct == 0 && fired == 0 && bodyFired == 0 && TcOnlyAttempts(c) && OldAllZero(o), "neg.outOfShape." + id + ".notMine.zeroDrift.zeroHalfExec", "err=" + (err ?? "-") + " ret=" + ret + " tc=" + c.Text() + " old=" + o.Text());
            R.Ok(fp0 == fp1, "neg.outOfShape." + id + ".stateUnchanged", fp0 == fp1 ? "same" : ("before[" + fp0 + "] after[" + fp1 + "]"));
        }
        ResetAll();
    }

    static void MutTruthCase(OwnerAssertReporter R, List<CardDef> pool, string id, string name, Func<CardAbilitiesTruth.AbilityDto[], Action> mutate, bool expectAttempt)
    {
        ResetAll(); var card = Get(pool, id); var tc = CardAbilitiesTruth.Find(id);
        bool pre = card != null && RuleCore.LineCPaidTacticFrameOwnsForTest(card);
        Action undo = null; string err = null; bool owns = true; TC snap = null; int ret = -999; Tc c = null; OldC o = null; bool same = false; string fp0 = null, fp1 = null; int fired = -1, bodyFired = -1, paidAct = -1; bool spAct = false;
        var ctx = NewCtx(pool, 53650); var ps = ctx.Players[0]; ps.Faith = 20; ps.SpiritStones = 20;
        UnitState f1, f2, e1, e2; Field(ctx, out f1, out f2, out e1, out e2);
        try
        {
            undo = mutate(tc.abilities);
            owns = RuleCore.LineCPaidTacticFrameOwnsForTest(card);
            snap = RuleCore.LineCPaidTacticFrameSnapshotForTest(card);
            fp0 = BoardFingerprint(ctx, f1, f2, e1, e2);
            ret = RuleCore.LineCPaidTacticTryExecuteForTest(ctx, 0, card, e1, out spAct, out paidAct, out fired, out bodyFired);
            c = Tc.Now(); o = OldC.Now(); fp1 = BoardFingerprint(ctx, f1, f2, e1, e2); same = fp0 == fp1;
        }
        catch (Exception ex) { err = ex.GetType().Name + ": " + ex.Message; }
        finally { if (undo != null) undo(); ResetAll(); }
        bool okCounters = c != null && (expectAttempt ? TcOnlyAttempts(c) : TcZero(c));
        R.Ok(err == null && pre && !owns && snap == null && ret == 0 && fired == 0 && bodyFired == 0 && paidAct == 0 && !spAct && okCounters && o != null && OldAllZero(o) && same,
            "neg.truthMutation." + name + ".rejectedZeroHalfExec", "err=" + (err ?? "-") + " pre=" + pre + " ownsAfter=" + owns + " snap=" + (snap == null ? "null" : "non-null") + " ret=" + ret + " tc=" + (c == null ? "null" : c.Text()) + " old=" + (o == null ? "null" : o.Text()) + " stateSame=" + same);
    }

    static void SectionNegTruthShape(OwnerAssertReporter R, List<CardDef> pool)
    {
        MutTruthCase(R, pool, "SOR53", "ab1.trigger605to604", a => { int o = a[1].trigger; a[1].trigger = 604; return () => { a[1].trigger = o; }; }, false);
        MutTruthCase(R, pool, "SOR53", "ab1.triggerValue4to0", a => { int o = a[1].triggerValue; a[1].triggerValue = 0; return () => { a[1].triggerValue = o; }; }, true);
        MutTruthCase(R, pool, "SOR53", "ab1.triggerValue4toNeg1", a => { int o = a[1].triggerValue; a[1].triggerValue = -1; return () => { a[1].triggerValue = o; }; }, true);
        MutTruthCase(R, pool, "SOR53", "ab1.abilityContext50to0", a => { int o = a[1].abilityContext; a[1].abilityContext = 0; return () => { a[1].abilityContext = o; }; }, true);
        MutTruthCase(R, pool, "SOR53", "ab1.priority0to3", a => { int o = a[1].priority; a[1].priority = 3; return () => { a[1].priority = o; }; }, true);
        MutTruthCase(R, pool, "SOR53", "ab1.randomAbilityChoice0to1", a => { int o = a[1].randomAbilityChoice; a[1].randomAbilityChoice = 1; return () => { a[1].randomAbilityChoice = o; }; }, true);
        MutTruthCase(R, pool, "SOR53", "ab1.boardCriteriaPlayerTurn10", a => { var o = a[1].boardCriteria; a[1].boardCriteria = new CardAbilitiesTruth.CriteriaDto { playerTurn = 10 }; return () => { a[1].boardCriteria = o; }; }, true);
        MutTruthCase(R, pool, "SOR53", "ab1.actingCardCriteriaTa30", a => { var o = a[1].actingCardCriteria; a[1].actingCardCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 30 }; return () => { a[1].actingCardCriteria = o; }; }, true);
        MutTruthCase(R, pool, "SOR53", "ab0.bodyContext0to50", a => { int o = a[0].abilityContext; a[0].abilityContext = 50; return () => { a[0].abilityContext = o; }; }, true);
        MutCardTruthCase(R, pool, "SOR54", "cardType20to0", tc => { int o = tc.cardType; tc.cardType = 0; return () => { tc.cardType = o; }; }, false);
        MutCardTruthCase(R, pool, "ASH54", "targeted1to2", tc => { int o = tc.targeted; tc.targeted = 2; return () => { tc.targeted = o; }; }, true);
        MutCardTruthCase(R, pool, "SOR56", "keyword0to5", tc => { int o = tc.keyword; tc.keyword = 5; return () => { tc.keyword = o; }; }, true);
        ResetAll();
    }

    /// <summary>卡级 truth 字段突变（cardType/targeted/keyword…）：期望本帧拒认、零 Drift、零半执行，finally 还原。</summary>
    static void MutCardTruthCase(OwnerAssertReporter R, List<CardDef> pool, string id, string name, Func<CardAbilitiesTruth.CardDto, Action> mutate, bool expectAttempt)
    {
        ResetAll(); var card = Get(pool, id); var tc = CardAbilitiesTruth.Find(id);
        bool pre = card != null && RuleCore.LineCPaidTacticFrameOwnsForTest(card);
        Action undo = null; string err = null; bool owns = true; TC snap = null; int ret = -999; Tc c = null; OldC o = null; bool same = false; int fired = -1, bodyFired = -1, paidAct = -1; bool spAct = false;
        var ctx = NewCtx(pool, 53660); var ps = ctx.Players[0]; ps.Faith = 20; ps.SpiritStones = 20;
        UnitState f1, f2, e1, e2; Field(ctx, out f1, out f2, out e1, out e2);
        try
        {
            undo = mutate(tc);
            owns = RuleCore.LineCPaidTacticFrameOwnsForTest(card);
            snap = RuleCore.LineCPaidTacticFrameSnapshotForTest(card);
            string fp0 = BoardFingerprint(ctx, f1, f2, e1, e2);
            ret = RuleCore.LineCPaidTacticTryExecuteForTest(ctx, 0, card, e1, out spAct, out paidAct, out fired, out bodyFired);
            c = Tc.Now(); o = OldC.Now(); string fp1 = BoardFingerprint(ctx, f1, f2, e1, e2); same = fp0 == fp1;
        }
        catch (Exception ex) { err = ex.GetType().Name + ": " + ex.Message; }
        finally { if (undo != null) undo(); ResetAll(); }
        bool okCounters = c != null && (expectAttempt ? TcOnlyAttempts(c) : TcZero(c));
        R.Ok(err == null && pre && !owns && snap == null && ret == 0 && fired == 0 && bodyFired == 0 && paidAct == 0 && !spAct && okCounters && o != null && OldAllZero(o) && same,
            "neg.truthMutation." + name + ".rejectedZeroHalfExec", "err=" + (err ?? "-") + " pre=" + pre + " ownsAfter=" + owns + " snap=" + (snap == null ? "null" : "non-null") + " ret=" + ret + " tc=" + (c == null ? "null" : c.Text()) + " old=" + (o == null ? "null" : o.Text()) + " stateSame=" + same);
    }

    static void MutRuntimeCase(OwnerAssertReporter R, List<CardDef> pool, string id, string name, Func<CardDef, Action> mutate, int expectDrift)
    {
        ResetAll(); var card = Get(pool, id); bool pre = card != null && RuleCore.LineCPaidTacticFrameOwnsForTest(card);
        var ctx = NewCtx(pool, 53670); var ps = ctx.Players[0]; ps.Faith = 20; ps.SpiritStones = 20;
        UnitState f1, f2, e1, e2; Field(ctx, out f1, out f2, out e1, out e2);
        string err = null; bool ownsAfter = true; TC snap = null; int ret = -999, fired = -1, bodyFired = -1, paidAct = -1; bool spAct = false; Tc c = null; OldC o = null; bool same = false;
        Action undo = null;
        try
        {
            undo = mutate(card);
            ownsAfter = RuleCore.LineCPaidTacticFrameOwnsForTest(card);
            snap = RuleCore.LineCPaidTacticFrameSnapshotForTest(card);
            string fp0 = BoardFingerprint(ctx, f1, f2, e1, e2);
            ret = RuleCore.LineCPaidTacticTryExecuteForTest(ctx, 0, card, e1, out spAct, out paidAct, out fired, out bodyFired);
            c = Tc.Now(); o = OldC.Now(); string fp1 = BoardFingerprint(ctx, f1, f2, e1, e2); same = fp0 == fp1;
        }
        catch (Exception ex) { err = ex.GetType().Name + ": " + ex.Message; }
        finally { if (undo != null) undo(); ResetAll(); }
        bool okD = c != null && c.Attempts == 1 && c.Drift == expectDrift && c.Runs == 0 && c.BodyRows == 0 && c.PaidRows == 0 && c.PaidPassed == 0 && c.PaidSpirit == 0 && o != null && OldAllZero(o);
        R.Ok(err == null && pre && !ownsAfter && snap == null && ret == 0 && fired == 0 && bodyFired == 0 && paidAct == 0 && !spAct && okD && same, "neg.runtimeProjection." + name + ".driftNotMineZeroState",
            "err=" + (err ?? "-") + " pre=" + pre + " ownsAfter=" + ownsAfter + " ret=" + ret + " tc=" + (c == null ? "null" : c.Text()) + " old=" + (o == null ? "null" : o.Text()) + " stateSame=" + same);
    }

    static void SectionNegRuntime(OwnerAssertReporter R, List<CardDef> pool)
    {
        MutRuntimeCase(R, pool, "SOR53", "TriggerAbilityIndices[1].TriggerValue4to5", card => { var s = card.TriggerAbilityIndices[1]; int o = s.TriggerValue; s.TriggerValue = 5; return () => { s.TriggerValue = o; }; }, 1);
        MutRuntimeCase(R, pool, "ASH54", "TriggerAbilityIndices[1].Ca10to11", card => { var s = card.TriggerAbilityIndices[1]; int o = s.Ca; s.Ca = 11; return () => { s.Ca = o; }; }, 1);
        MutRuntimeCase(R, pool, "SOR56", "TriggerAbilityIndices[2].TriggerValue7to6", card => { var s = card.TriggerAbilityIndices[2]; int o = s.TriggerValue; s.TriggerValue = 6; return () => { s.TriggerValue = o; }; }, 1);
        MutRuntimeCase(R, pool, "SOR44", "TriggerAbilityIndices[1].Trigger605to600", card => { var s = card.TriggerAbilityIndices[1]; int o = s.Trigger; s.Trigger = 600; return () => { s.Trigger = o; }; }, 1);
    }

    static void SectionEdge(OwnerAssertReporter R, List<CardDef> pool)
    {
        // ① Synapse chosen：让回旧复读路（零计数零状态）
        ResetAll(); var ctx = NewCtx(pool, 53680); var ps = ctx.Players[0]; ps.Faith = 20; ps.SpiritStones = 20;
        UnitState f1, f2, e1, e2; Field(ctx, out f1, out f2, out e1, out e2);
        var synCard = new CardDef("B535_SYN", "SynapseAlly", "unit", "", "common", "Test", 1, 2, 5, 0, keywords: new List<string> { KeywordTable.Synapse });
        var syn = Place(ctx, 0, 3, synCard);
        string fp0 = BoardFingerprint(ctx, f1, f2, e1, e2);
        bool spA; int pA, fr, bf; int ret = RuleCore.LineCPaidTacticTryExecuteForTest(ctx, 0, Get(pool, "SOR53"), syn, out spA, out pA, out fr, out bf);
        string fp1 = BoardFingerprint(ctx, f1, f2, e1, e2);
        R.Ok(syn != null && syn.Has(KeywordTable.Synapse) && ret == 0 && fr == 0 && bf == 0 && pA == 0 && !spA && TcZero(Tc.Now()) && OldAllZero(OldC.Now()) && fp0 == fp1, "edge.synapseChosen.yieldToLegacy.zeroCounters.zeroState", "ret=" + ret + " tc=" + Tc.Now().Text() + " same=" + (fp0 == fp1));

        // ② ctx.SuppressCostDepth>0（单位强制免付档）：战术不适用 ⇒ NotMine 零状态（不吞成免付）；撤掉后同一体正常
        ResetAll(); ctx = NewCtx(pool, 53681); ps = ctx.Players[0]; ps.SpiritStones = 2; Field(ctx, out f1, out f2, out e1, out e2);
        var eh = ctx.Players[1].Warlord; int ehHp0 = eh.Health;
        ctx.SuppressCostDepth++;
        try { ret = RuleCore.LineCPaidTacticTryExecuteForTest(ctx, 0, Get(pool, "ASH54"), e1, out spA, out pA, out fr, out bf); }
        finally { ctx.SuppressCostDepth--; }
        var c = Tc.Now(); var o = OldC.Now();
        R.Ok(ret == 0 && fr == 0 && bf == 0 && pA == 0 && !spA && ps.SpiritStones == 2 && e1.Health == 10 && eh.Health == ehHp0 && TcOnlyAttempts(c) && OldAllZero(o), "edge.suppressCostDepth.tacticHasNoWaiver.notMine.zeroState", "ret=" + ret + " stones=" + ps.SpiritStones + " e1=" + e1.Health + " tc=" + c.Text());
        ResetAll();
        ret = RuleCore.LineCPaidTacticTryExecuteForTest(ctx, 0, Get(pool, "ASH54"), e1, out spA, out pA, out fr, out bf);
        c = Tc.Now();
        R.Ok(ret == 2 && spA && pA == 1 && fr == 3 && bf == 1 && ps.SpiritStones == 0 && e1.Health == 2 && eh.Health == ehHp0 - 4 && TcIs(c, 1, 1, 0, 1, 1, 1, 0, 1, 1, 2, 2, 0, 0), "edge.suppressCostDepthCleared.sameCallNormalPaidExecuted", "ret=" + ret + " fired=" + fr + " bodyFired=" + bf + " stones=" + ps.SpiritStones + " e1=" + e1.Health + " eh=" + eh.Health + " tc=" + c.Text());

        // ③ 空目标（chosen=null）：付费已激活零命中 ⇒ 不退款；正文同样零命中
        ResetAll(); ctx = NewCtx(pool, 53682); ps = ctx.Players[0]; ps.SpiritStones = 2; Field(ctx, out f1, out f2, out e1, out e2);
        eh = ctx.Players[1].Warlord; ehHp0 = eh.Health;
        ret = RuleCore.LineCPaidTacticTryExecuteForTest(ctx, 0, Get(pool, "ASH54"), null, out spA, out pA, out fr, out bf);
        c = Tc.Now();
        R.Ok(ret == 2 && spA && pA == 1 && bf == 0 && fr == 0 && ps.SpiritStones == 0 && e1.Health == 10 && e2.IsAlive && eh.Health == ehHp0 && TcIs(c, 1, 1, 0, 1, 0, 1, 0, 1, 1, 0, 2, 0, 0), "edge.ASH54.chosenNull.paidActivatedZeroTargets.noRefund", "ret=" + ret + " spA=" + spA + " paidAct=" + pA + " fired=" + fr + " stones=" + ps.SpiritStones + " tc=" + c.Text());
        ResetAll(); ctx = NewCtx(pool, 53683); ps = ctx.Players[0]; ps.Faith = 4; Field(ctx, out f1, out f2, out e1, out e2);
        ret = RuleCore.LineCPaidTacticTryExecuteForTest(ctx, 0, Get(pool, "SOR53"), null, out spA, out pA, out fr, out bf);
        c = Tc.Now();
        R.Ok(ret == 2 && !spA && pA == 1 && bf == 0 && fr == 0 && ps.Faith == 4 && e1.Health == 10 && TcIs(c, 1, 1, 0, 1, 0, 1, 0, 1, 1, 0, 0, 1, 0), "edge.SOR53.chosenNull.faithPassZeroTargets.faithUnchanged", "ret=" + ret + " fired=" + fr + " faith=" + ps.Faith + " tc=" + c.Text());
        ResetAll();
    }

    static void SectionUnitAndNonPaidIsolation(OwnerAssertReporter R, List<CardDef> pool)
    {
        // 单位（含旧线 C 付费单位）不属于本帧：truth cardType0 ⇒ NotMine，本帧零计数；旧单位付费门仍认领
        ResetAll();
        foreach (var id in new[] { "SOR7", "ASH12", "SOR12" })
        {
            var c = Get(pool, id); var tc = CardAbilitiesTruth.Find(id);
            bool oldOwns = c != null && RuleCore.LineCPaidFrameOwnsForTest(c);
            string why = RuleCore.LineCPaidTacticDecodeWhyForTest(c);
            R.Ok(c != null && tc != null && tc.cardType == 0 && !RuleCore.LineCPaidTacticFrameOwnsForTest(c) && why.StartsWith("NotMine:cardType=0", StringComparison.Ordinal) && oldOwns, "iso.unit." + id + ".notTacticLane.oldUnitPaidStillOwns", "why=" + why + " oldUnitOwns=" + oldOwns);
        }
        // 非付费战术（v23 正文 20 卡 = 会话511 合并世界；原 16 + SOR60/27a4b748…/SAU41/SAU49）：本帧绝不认领、直调零计数零状态
        var ctx = NewCtx(pool, 53690); var ps = ctx.Players[0]; ps.Faith = 20; ps.SpiritStones = 20; UnitState f1, f2, e1, e2; Field(ctx, out f1, out f2, out e1, out e2);
        string fp0 = BoardFingerprint(ctx, f1, f2, e1, e2);
        int checkedN = 0, bad = 0;
        foreach (var id in V23Baseline76)
        {
            var c = Get(pool, id); if (c == null) { bad++; continue; }
            string why = RuleCore.LineCPaidTacticDecodeWhyForTest(c);
            // 会话513 最小原位适配（damage2 合并世界）：按实测 v23 自然认领 50 卡中 48 张仍以「没有 trigger600/605 ability」被付费战术帧拒绝；
            // 新增的 damage2 两张区间/取值型真卡 ASH49、d3e99cb1… 是非付费战术（paidOwns=False、未执行、零计数），只是付费帧诊断先在行解码处给出
            // 「NotMine:ab0 行解码失败（logic[0] LineA.FixedDamage valueOptions=90≠0…）」而非通用无 trigger 文案 —— 对这两张按实测原因串放行，仍要求 paidOwns==False。其它卡不放宽。
            bool paidOwns = RuleCore.LineCPaidTacticFrameOwnsForTest(c);
            // 会话514 最终口径（damage2b 卡闸只收单 ability 整卡；旧路完整处理多 ability）：合并世界自然认领 55 卡中 53 张仍以「没有 trigger600/605 ability」被本付费帧拒绝；仅 s513 已记的 ASH49、d3e99cb18b8cbba4081486f57f510f75（d3e99…f75）两张非付费战术是付费帧诊断先在行解码处给出「NotMine:ab0 行解码失败（logic[0] LineA.FixedDamage valueOptions=90≠0…）」而非通用无 trigger 文案 —— 对这两张按实测原因前缀放行，仍要求 paidOwns==False、直调 ret=0、付费帧零计数零状态。其它卡不放宽。原多 ability 混合形 8901e35c… 已被卡闸挡在本帧之外（NotMine: abilities[1] 存在），不再进入本 ISO 非付费认领名单（由 B562 钉其零认领不半执行）。
            // 实测原因前缀（ASCII 锚，避免全角标点录入差异）：通用为 NotMine:没有 trigger600/605 ability；ASH49/d3e99 两张先在 ab0 行解码失败，按实测关键片段放行。
            bool okWhy = why.StartsWith("NotMine:没有 trigger600/605 ability", StringComparison.Ordinal);
            if (!okWhy && (id == "ASH49" || id == "d3e99cb18b8cbba4081486f57f510f75")) okWhy = why.StartsWith("NotMine:ab0 ", StringComparison.Ordinal) && why.IndexOf("LineA.FixedDamage valueOptions=90", StringComparison.Ordinal) >= 0;
            // 会话516 最小原位适配：draw_next 新帧正当认领的 ASH53 / SOR58 同属非付费战术（paidOwns=False、未执行、零计数）；付费帧诊断先在 maxTargets 裁剪处给出 NotMine:maxTargets=N≠0，按实测关键片段放行，其它卡不放宽。
            if (!okWhy && (id == "ASH53" || id == "SOR58")) okWhy = why.StartsWith("NotMine:maxTargets=", StringComparison.Ordinal) && why.IndexOf("战术级选靶上限裁剪不归本帧", StringComparison.Ordinal) >= 0;
            if (paidOwns || !okWhy) bad++;
            checkedN++;
        }
        bool spA; int pA, fr, bf; int ret = RuleCore.LineCPaidTacticTryExecuteForTest(ctx, 0, Get(pool, "TL43"), e1, out spA, out pA, out fr, out bf);
        string fp1 = BoardFingerprint(ctx, f1, f2, e1, e2);
        R.Ok(checkedN == 76 && bad == 0 && ret == 0 && fr == 0 && bf == 0 && pA == 0 && !spA && TcZero(Tc.Now()) && OldAllZero(OldC.Now()) && fp0 == fp1, "iso.nonPaidTactics58.notOwned.directCallZeroCountersZeroState", "n=" + checkedN + " bad=" + bad + " ret=" + ret + " tc=" + Tc.Now().Text() + " old=" + OldC.Now().Text() + " same=" + (fp0 == fp1));
        ResetAll();
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    //  RUN
    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    public static void Run()
    {
        var R = new OwnerAssertReporter(Tag);
        List<CardDef> pool = null;
        try { pool = CardDatabase.Load(); CardAbilitiesTruth.WarmUp(); }
        catch (Exception e) { R.Ok(false, "setup.loadPoolOrTruth", e.GetType().Name + ": " + e.Message); }
        R.Ok(pool != null && pool.Count > 1000 && CardAbilitiesTruth.IsLoaded, "setup.poolAndTruthLoaded", "pool=" + (pool == null ? -1 : pool.Count) + " truthLoaded=" + CardAbilitiesTruth.IsLoaded + " truthCount=" + CardAbilitiesTruth.Count);
        if (pool != null && CardAbilitiesTruth.IsLoaded)
        {
            R.Section("DATA.claimSurface.snapshots.oldLanes", () => SectionData(R, pool));
            R.Section("GATE.EvaluateForPlayedCard", () => SectionGate(R, pool));
            R.Section("POS.natural.SOR53", () => SecPosSor53(R, pool));
            R.Section("POS.natural.SOR44", () => SecPosSor44(R, pool));
            R.Section("POS.natural.SOR54", () => SecPosSor54(R, pool));
            R.Section("POS.natural.SOR56", () => SecPosSor56(R, pool));
            R.Section("POS.natural.SOR55", () => SecPosSor55(R, pool));
            R.Section("POS.natural.RighteousRepugnance", () => SecPosRighteous(R, pool));
            R.Section("POS.natural.ASH54", () => SecPosAsh54(R, pool));
            R.Section("NEG.outOfShape20", () => SectionNegOutOfShape(R, pool));
            R.Section("NEG.truthShape", () => SectionNegTruthShape(R, pool));
            R.Section("NEG.runtimeProjection", () => SectionNegRuntime(R, pool));
            R.Section("EDGE.synapseWaiverEmptyTarget", () => SectionEdge(R, pool));
            R.Section("ISO.unitsAndNonPaidTactics", () => SectionUnitAndNonPaidIsolation(R, pool));
        }
        ResetAll();
        R.Finish();
    }
}
