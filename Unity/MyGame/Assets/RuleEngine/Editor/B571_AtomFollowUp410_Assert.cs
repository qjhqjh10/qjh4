// B571_AtomFollowUp410_Assert.cs — 会话516 · 线 eventctx_exec：事件上下文泵首切 · trigger410 follow-up 票据泵 + ca320 通用调度原子 + EC40 / UM39 整卡闭合
//
// 被测（产品 Core/StructuredAbility_AtomComposer_EventCtxFollowUp410.cs；内核 AtomComposer.cs 两行接线：EnsureKernel 末位注册 + Reset 归一）：
//   入口帧 trigger0_tactic_followup410（Order=130；ParticipatesInTacticBodyCompile=true）＋目标适配器 eventctx_ca320_schedule ＋ 原子 handler EventCtx.FollowUpSchedule
//   ＋ 泵点出队体 AtomFollowUp410ResolveTicket（既有 ActionPump 队列；truth 410 经由既有 TruthAbilityGate.Evaluate 三闸 + 既有 TargetCriteriaEval/ConditionEval/HealUnit/CtlDestroyOne 唯一原语）。
//   EC40 Embrace the Pain（3 行）：ab0 lg0 ca10 ta30 固定 2 Normal（LineA.FixedDamage → Hurt）→ ab0 lg1 ca320 调度（票据入 Player 道，priority=0；同行 damage 2..2 残块只入闸不施加）
//     → [队列出队 after 前段结算/死亡清理/弃牌] → trigger410 ctx50：ability 级 targetCriteria ta10 friendly1 enemy1 includeHero/Minions cond220 exclude → 过闸才 ca20 ta30 固定治 5（AtomHealHandler → HealUnit）。
//   UM39 Inspired Retribution（2 行）：ab0 lg0 ca320 调度 → 出队 410（无 criteria 闸）→ ca110 ta30 毁（LineA.Destroy → CtlDestroyOne）。
// 口径：真池 CardDatabase.Load + live truth CardAbilitiesTruth；POS/EDGE/NEG 全走真手牌 RuleCore.PlayCard 自然打出（或既有 ForTest 直调同一帧链）。仅 Editor/ownerprobe L1；不是原版动态对拍/批验收。
// 不改 truth 文件/台账/Resources/旧断言；truth 变异只在内存中临时改写并 finally 还原。
using System;
using System.Collections.Generic;
using System.Text;
using RuleEngine;

public static class B571_AtomFollowUp410_Assert
{
    const string Tag = "B571FUP410";
    const string IdEC40 = "EC40", IdUM39 = "UM39";
    const int SeedBase = 571000;

    // s515 收尾基线（d4fdb467）全池自然认领 58 卡：id|kinds（逗号口径；源 evidence/old58_kinds.tsv）。本帧不得改动其中任何一张。
    static readonly string[] Old58 = {
        "24fcaf45556573549b922c06cad3aa2c|LineA.Destroy,LineA.Stun",
        "27a4b748a7bf358499f038aa09895ead|LineA.Reanimate",
        "453b0e8f88e094a17866a6979f389ef5|TacticDamageBulk.Damage",
        "461354d98aa5e3142afa4eb4922e5456|BuffOthers3.AddStats,BuffOthers3.AddStats",
        "468db99b4b10d0745bab346df37d3fb2|TacticDamageBulk.Damage",
        "55b8e3d2040f86d4190ffb1a91abb5ed|BuffOthers3.AddTrait,BuffOthers3.AddStats",
        "708c0306e73fd494eb0f718ddaeea48a|TacticDamageBulk.Damage",
        "760bd3afde513774d96d6492f995fd37|LineA.FixedDamage,BuffOthers2.AddStats",
        "7c45a641ec845994097d185af58715f6|LineA.Recall,TacticCostChange.BuffEffectCost",
        "9c3562ffa183ede41b1626d9c9dc1e2f|LineA.SummonFixed",
        "9e0eecf8cb9a8df49bf18cc5d9051109|BuffOthers2.AddStats,BuffOthers2.AddStats",
        "9f75a6fe11922eb409ffbad4ecdeb405|BuffOthers2.AddStats,BuffOthers2.AddTrait",
        "AM39|TacticDamageBulk.Damage",
        "AM47|TacticUtility.ResetDuty,LineA.DrawExpanded",
        "ASH36|LineA.Recall,TacticCostChange.BuffEffectCost",
        "ASH39|AddTrait,LineA.Stun",
        "ASH49|TacticDamageBulk.Damage",
        "ASH50|Heal,AddTrait",
        "BL44|AddTrait,AddTrait",
        "BL52|TacticDamageBulk.Damage",
        "DA41|Heal,LineA.BuffMana",
        "DA58|LineA.Destroy,LineA.BuffMana,LineA.BuffMana",
        "DA59|LineA.BuffMana,LineA.BuffMana",
        "EC37|LineA.FixedDamage,LineA.Draw",
        "GOF32|TacticDamageBulk.Damage",
        "GOF35|BuffOthers2.AddTrait,BuffOthers2.AddStats",
        "GOF36|BuffOthers3.AddTrait,BuffOthers3.AddTrait",
        "GOF44|TacticDamageBulk.Damage",
        "GOF53|TacticUtility.HandBuffCost",
        "GOF99|TacticDamageBulk.Damage,LineA.RemoveTrait",
        "GSC40|TacticDamageBulk.Damage",
        "SAU41|LineA.Reanimate",
        "SAU43|AddTrait,LineA.RemoveTrait,LineA.RemoveTrait",
        "SAU46|LineA.SummonFixed,LineA.SummonFixed,LineA.VfxOnly",
        "SAU49|LineA.Reanimate",
        "SAU56|LineA.Destroy,TacticDamageBulk.Damage",
        "SOR46|AddTrait,AddTrait",
        "SOR52|TacticDamageBulk.Damage",
        "SOR60|AddStats,AddStats,LineA.BuffMana",
        "SOR61|TacticUtility.HandBuffCost",
        "SOR75|AddTrait,Heal",
        "TAU45|LineA.Stun,AddTrait",
        "TL43|Heal,AddStats",
        "TL45|AddTrait,AddStats",
        "TL46|TacticDamageBulk.Damage",
        "UM34|TacticDamageBulk.Damage",
        "UM37|TacticDamageBulk.Damage",
        "UM42|AddTrait,AddStats",
        "UM54|AddStats,AddTrait",
        "UM62|TacticCostChange.BuffEffectCost,LineA.DrawExpanded",
        "a84a5b49f0ca9144585058db6987c2a0|TacticDamageBulk.Damage",
        "cc11838649ff68a40b7d5d2b9fccd2bc|BuffOthers2.AddStats,TacticUtility.ResetDuty",
        "d3e99cb18b8cbba4081486f57f510f75|TacticDamageBulk.Damage",
        "e3b5735d801fcbd49aa8d3975a5b0c31|LineA.FixedDamage,BuffOthers2.AddTrait",
        "e3d67d86f73f7564eb0bf886ec848af6|LineA.FixedDamage,BuffOthers2.AddStats",
        "e59ac9e46f4ea804784e954c3b820e77|LineA.SummonFixed,LineA.SummonFixed",
        "f45dd53721b645b4ab45d334edb986af|TacticDamageBulk.Damage",
        "f8260229254a09746af6d9ff7a9b0b54|BuffOthers2.AddStats,BuffOthers2.AddStats,LineA.CreateFixed",
    };
    static readonly string[] NewLines = {
        "EC40|LineA.FixedDamage,EventCtx.FollowUpSchedule",
        "UM39|EventCtx.FollowUpSchedule",
    };
    // 会话516 主对话合并世界最小适配：同波另外 4 条产品线（costchange2/buffothers3b/draw_next/damage_next）正当认领的 16 卡，逐卡 id|kinds 钉死（不是放宽）。
    // 会话517 Wave2 最小原位适配（P-DRAW/P-DMG/P-SELF 三试点合并实测）：全池认领仍 76 = Old58 逐字 + NewLines2 + OtherLanes516 的 16 卡；OtherLanes516 中 6 项 kinds 换主——ASH53/SOR58/dcbd2852…/c4ff2790… LineA.DrawExpanded→Draw（P-DRAW）；GOF30 TacticDamageBulk.Damage,TacticDamageNext.StunDormant→Damage,Stun、GSC59 TacticDamageNext.HandScaledDamage→Damage（P-DMG）；其余 10 项与 Old58/NewLines 逐字不变。
    static readonly string[] OtherLanes516 = {
        "3e99603a7b7b2c54c8f1ad40250ee2ae|LineA.DrawExpanded,TacticCostChange.PrevFilteredCost",
        "508002f5d7ee54f4686aefa2e6adce41|BuffOthers3.AddStats,BuffOthers3.AddTrait",
        "8425b809e9e64e24f9035f709f5aaee4|BuffOthers3.AddStats,BuffOthers3.AddTrait,BuffOthers3.AddStats",
        "9f4e1b7ea9f00da458c6a859a4e958c8|BuffOthers3.AddStats,BuffOthers3.AddTrait",
        "ASH53|Draw",
        "GOF30|Damage,Stun",
        "GSC59|Damage",
        "SAU58|TacticCostChange.BuffEffectCost,LineA.DrawExpanded",
        "SOR58|Draw",
        "b14d1db2b0730d649b3bec35af100363|BuffOthers3.AddTrait",
        "b3dce3f10cc118541910156ec8da1d9b|LineA.DrawExpanded,TacticCostChange.BuffEffectCost",
        "c4ff279078605aa42942c8dd16b77147|Draw",
        "cbc9d98e39cc7fb4fa6f94c7e69bda18|LineA.CreateFixed,TacticCostChange.HandBuffCost",
        "dcbd28525888ce54aaa93a47ba4de1e6|Draw",
        "e874c2bd84895e64694daa44bd5fd5c2|BuffOthers3.AddStats",
        "ef596edae1828bd46bfc4348535a3acc|BuffOthers3.AddTrait,BuffOthers3.AddStats",
    };

    // ── 计数访问器（shared = 内核 v23 九计数；fup = 本泵独立计数；old = _atomKit 旧 lane 对照）──────────────────────────
    sealed class Kit
    {
        public int Runs, Steps, Hits, Declined, Drift, Heals, HealActual, StatHits, TraitHits;
        public int FRuns, FSteps, FSched, FDeq, FPass, FRej, FUnsup, FFollow, FDrift;
        public int OE, OA, OB, OS, OStep, OD, ODr;
    }
    static Kit Now()
    {
        return new Kit
        {
            Runs = RuleCore.StructuredAtomRowComposerRunsForTest, Steps = RuleCore.StructuredAtomRowComposerStepsForTest, Hits = RuleCore.StructuredAtomRowComposerHitsForTest,
            Declined = RuleCore.StructuredAtomRowComposerDeclinedForTest, Drift = RuleCore.StructuredAtomRowComposerDriftForTest, Heals = RuleCore.StructuredAtomRowComposerHealsForTest, HealActual = RuleCore.StructuredAtomRowComposerHealActualForTest,
            StatHits = RuleCore.StructuredAtomRowComposerStatHitsForTest, TraitHits = RuleCore.StructuredAtomRowComposerTraitHitsForTest,
            FRuns = RuleCore.AtomFollowUp410RunsForTest, FSteps = RuleCore.AtomFollowUp410StepsForTest, FSched = RuleCore.AtomFollowUp410ScheduledForTest, FDeq = RuleCore.AtomFollowUp410DequeuedForTest,
            FPass = RuleCore.AtomFollowUp410GatePassForTest, FRej = RuleCore.AtomFollowUp410GateRejectForTest, FUnsup = RuleCore.AtomFollowUp410GateUnsupportedForTest, FFollow = RuleCore.AtomFollowUp410FollowHitsForTest, FDrift = RuleCore.AtomFollowUp410DriftForTest,
            OE = RuleCore.StructuredAtomExecutionsForTest, OA = RuleCore.StructuredAtomAppliedForTest, OB = RuleCore.StructuredAtomBuffedForTest, OS = RuleCore.StructuredAtomStunnedForTest, OStep = RuleCore.StructuredAtomStepsForTest, OD = RuleCore.StructuredAtomDeclinedForTest, ODr = RuleCore.StructuredAtomDriftRejectsForTest,
        };
    }
    static bool OldSame(Kit a, Kit b) { return a.OE == b.OE && a.OA == b.OA && a.OB == b.OB && a.OS == b.OS && a.OStep == b.OStep && a.OD == b.OD && a.ODr == b.ODr; }
    static bool AllZero(Kit a)
    {
        return a.Runs == 0 && a.Steps == 0 && a.Hits == 0 && a.Declined == 0 && a.Drift == 0 && a.Heals == 0 && a.HealActual == 0 && a.StatHits == 0 && a.TraitHits == 0 && a.FRuns == 0 && a.FSteps == 0 && a.FSched == 0 && a.FDeq == 0 && a.FPass == 0 && a.FRej == 0 && a.FUnsup == 0 && a.FFollow == 0 && a.FDrift == 0 && OldSame(a, new Kit());
    }
    static string KD(Kit b, Kit a)
    {
        return "shared[runs " + b.Runs + "→" + a.Runs + " steps " + b.Steps + "→" + a.Steps + " hits " + b.Hits + "→" + a.Hits + " declined " + b.Declined + "→" + a.Declined + " drift " + b.Drift + "→" + a.Drift + " heals " + b.Heals + "→" + a.Heals + " healActual " + b.HealActual + "→" + a.HealActual + " stat " + b.StatHits + "→" + a.StatHits + " trait " + b.TraitHits + "→" + a.TraitHits + "]"
            + " fup[runs " + b.FRuns + "→" + a.FRuns + " steps " + b.FSteps + "→" + a.FSteps + " sched " + b.FSched + "→" + a.FSched + " deq " + b.FDeq + "→" + a.FDeq + " pass " + b.FPass + "→" + a.FPass + " rej " + b.FRej + "→" + a.FRej + " unsup " + b.FUnsup + "→" + a.FUnsup + " followHits " + b.FFollow + "→" + a.FFollow + " fDrift " + b.FDrift + "→" + a.FDrift + "]"
            + " old[exec " + b.OE + "→" + a.OE + " applied " + b.OA + "→" + a.OA + " buffed " + b.OB + "→" + a.OB + " stunned " + b.OS + "→" + a.OS + " steps " + b.OStep + "→" + a.OStep + " declined " + b.OD + "→" + a.OD + " drift " + b.ODr + "→" + a.ODr + "]";
    }
    /// <summary>一次执行相对基线的完整增量：shared 逐项 + fup 逐项 + old _atomKit 零变化 + drift 0。</summary>
    static bool Delta(Kit b, Kit a, int runs, int steps, int hits, int declined, int heals, int actual, int fRuns, int fSteps, int fSched, int fDeq, int fPass, int fRej, int fFollow)
    {
        return a.Runs - b.Runs == runs && a.Steps - b.Steps == steps && a.Hits - b.Hits == hits && a.Declined - b.Declined == declined && a.Heals - b.Heals == heals && a.HealActual - b.HealActual == actual
            && a.StatHits == b.StatHits && a.TraitHits == b.TraitHits && a.Drift == b.Drift && OldSame(a, b)
            && a.FRuns - b.FRuns == fRuns && a.FSteps - b.FSteps == fSteps && a.FSched - b.FSched == fSched && a.FDeq - b.FDeq == fDeq && a.FPass - b.FPass == fPass && a.FRej - b.FRej == fRej && a.FUnsup == b.FUnsup && a.FFollow - b.FFollow == fFollow && a.FDrift == b.FDrift;
    }

    // ── 夹具（真池 + 合成督军/部队；不跑 Unity/游戏）──────────────────────────────────────────────────────────────
    static void ResetAll()
    {
        RuleCore.ResetStructuredAtomForTest(); RuleCore.ResetStructuredAtomRowComposerForTest(); RuleCore.ResetAtomFollowUp410ForTest();
    }
    static CardDef Get(List<CardDef> pool, string id) { if (pool == null) return null; for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].Id == id) return pool[i]; return null; }
    static CardDef Pad(int p, int i) { return new CardDef("B571_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0); }
    static CardDef Hero(string id) { return new CardDef(id, id, "hero", "", null, "Test", 0, 0, 30, 0, null, subtype: "Warlord"); }
    /// <summary>合成普通部队（Infantry keyword5），白板 attack/health/ranged 指定；护甲 0、无静态特性。</summary>
    static CardDef Troop(string id, int attack, int health, int range)
    {
        var c = new CardDef(id, id, "unit", "", "common", "Test", 1, attack, health, range, null, subtype: "Infantry");
        c.AttachKeywordId(5);
        return c;
    }
    static BattleContext Ctx(List<CardDef> pool, int seed)
    {
        var ctx = RuleCore.NewBattle(new List<CardDef> { Hero("B571_HERO0") }, new List<CardDef> { Hero("B571_HERO1") }, seed: seed, shuffle: false, cardPool: pool);
        RuleCore.PumpActionQueues(ctx);
        for (int p = 0; p < 2; p++) { ctx.Players[p].Hand.Clear(); ctx.Players[p].Deck.Clear(); ctx.Players[p].Discard.Clear(); ctx.Players[p].Energy = 20; ctx.Players[p].MaxEnergy = 20; }
        for (int p = 0; p < 2; p++) for (int i = 0; i < 26; i++) ctx.Players[p].Deck.Add(ctx.NewInstance(Pad(p, i)));
        ctx.Active = 0; return ctx;
    }
    static UnitState Place(BattleContext ctx, int p, int slot, CardDef card)
    {
        if (ctx == null || card == null || !BoardSpec.IsValid(slot) || slot == BoardSpec.WarlordSlot || ctx.Players[p].Board[slot] != null) return null;
        var u = new UnitState(ctx.NewInstance(card), false) { Exhausted = false };
        u.DeployedTurn = ctx.Turn; u.PlayOrder = ctx.TakePlayOrder(); u.SetOwnerSeat(p); ctx.Players[p].Board[slot] = u; return u;
    }
    /// <summary>真手牌自然打出点定战术：手牌→扣费→离手→PlayTacticCore→PlayTacticBodyDeferred→…→TryExecuteStructuredAtomTactic→本帧；chosen 明给（点定目标）。</summary>
    static int PlayFromHand(BattleContext ctx, CardDef card, int slot, UnitState chosen, out int placed)
    {
        placed = -1;
        if (ctx == null || card == null) return -999;
        ctx.Players[0].Hand.Add(ctx.NewInstance(card)); int idx = ctx.Players[0].Hand.Count - 1;
        int code = RuleCore.PlayCard(ctx, 0, idx, slot, out placed, chosen);
        return code;
    }
    static bool DirectTactic(BattleContext ctx, int owner, CardDef card, UnitState chosen, out int fired) { return RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, owner, card, chosen, out fired); }

    // ── 日志 / 事件读数辅助 ───────────────────────────────────────────────────────────────────────────────────────
    static int LogIdx(BattleContext ctx, int from, string needle) { for (int i = Math.Max(0, from); i < ctx.Events.Count; i++) { string s = ctx.Events[i]; if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) return i; } return -1; }
    static int CountLog(BattleContext ctx, int from, string needle) { int n = 0; for (int i = Math.Max(0, from); i < ctx.Events.Count; i++) { string s = ctx.Events[i]; if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) n++; } return n; }
    static string Tail(BattleContext ctx, int from, int max)
    {
        var sb = new StringBuilder();
        for (int i = Math.Max(0, from); i < ctx.Events.Count && i < from + max; i++) { if (i > from) sb.Append(" ⏎ "); sb.Append(ctx.Events[i]); }
        return sb.ToString();
    }
    static int CountAlog(BattleContext ctx, int from, EvtKind kind) { int n = 0; for (int i = Math.Max(0, from); i < ctx.ActionLog.Count; i++) { var e = ctx.ActionLog[i]; if (e != null && e.Kind == kind) n++; } return n; }
    static string ALogStr(BattleContext ctx, int from)
    {
        var sb = new StringBuilder();
        for (int i = Math.Max(0, from); i < ctx.ActionLog.Count; i++) { var e = ctx.ActionLog[i]; if (e == null) continue; if (sb.Length > 0) sb.Append(" ; "); sb.Append(e.Kind + "(p" + e.Player + ",slot" + e.Slot + ",inst" + e.InstanceId + "," + e.CardId + (string.IsNullOrEmpty(e.Keyword) ? "" : ",kw=" + e.Keyword) + ",amt=" + e.Amount + ")"); }
        return sb.ToString();
    }
    static BattleEvent AlogKind(BattleContext ctx, int from, EvtKind kind, int skip)
    {
        int k = 0;
        for (int i = Math.Max(0, from); i < ctx.ActionLog.Count; i++) { var e = ctx.ActionLog[i]; if (e != null && e.Kind == kind) { if (k == skip) return e; k++; } }
        return null;
    }
    static string Stats(UnitState u) { return u == null ? "null" : (u.Name + " hp=" + u.Health + "/" + u.MaxHealth + " atk=" + u.Attack + " rng=" + u.RangedAttack + " arm=" + u.Armor + " alive=" + u.IsAlive); }
    static bool SameStats(UnitState u, string snap) { return Stats(u) == snap; }

    // ════════════════════════════════════════════════════════════════════════════════════════════════════
    //  DATA：真池全量自然认领扫描（只读门；不执行）+ 解码摘要
    // ════════════════════════════════════════════════════════════════════════════════════════════════════
    static void SectionData(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetAll();
        Kit k0 = Now();
        var got = new List<string>();
        for (int i = 0; i < pool.Count; i++)
        {
            var c = pool[i]; if (c == null || string.IsNullOrEmpty(c.Id)) continue;
            var snaps = RuleCore.StructuredAtomRowComposerSnapshotForTest(c);
            if (snaps != null && snaps.Length > 0)
            {
                var s = snaps[0];
                got.Add(c.Id + "|" + string.Join(",", s.StepKinds ?? new string[0]));
            }
        }
        Kit k1 = Now();
        got.Sort(StringComparer.Ordinal);
        var exp = new List<string>(Old58); exp.AddRange(NewLines); exp.AddRange(OtherLanes516); exp.Sort(StringComparer.Ordinal);
        string gs = string.Join("\n", got.ToArray()), es = string.Join("\n", exp.ToArray());
        R.Ok(pool.Count == 1142 && got.Count == 76 && string.Equals(gs, es, StringComparison.Ordinal), "data.fullPool.naturalClaims.exact60.old58IdsAndKindsVerbatim.plusEC40UM39Only",
            "pool=" + pool.Count + " claimed=" + got.Count + " added=[" + string.Join(" ; ", got.FindAll(delegate(string x) { return Array.IndexOf(Old58, x) < 0; }).ToArray()) + "]");
        R.Ok(k1.Runs == 0 && k1.Steps == 0 && k1.Hits == 0 && k1.Declined == 0 && k1.Heals == 0 && k1.HealActual == 0 && k1.StatHits == 0 && k1.TraitHits == 0 && OldSame(k0, k1)
            && k1.Drift == 2 && k1.FDrift == 0 && k1.FRuns == 0 && k1.FSteps == 0 && k1.FSched == 0 && k1.FDeq == 0 && k1.FPass == 0 && k1.FRej == 0 && k1.FUnsup == 0 && k1.FFollow == 0,
            "data.fullPool.scanPure.zeroExecCounters.kernelKnownBoundaryDriftStill2.ownPumpDrift0", KD(k0, k1));

        // 真卡解码摘要（纯读）
        string w; string d40 = RuleCore.AtomFollowUp410DecodeProbeForTest(CardAbilitiesTruth.Find(IdEC40), out w);
        R.Ok(d40 == "frame=trigger0_tactic_followup410 trigger0Rows=2[ab0.lg0:ca10:LineA.FixedDamage:ta30_chosen,ab0.lg1:ca320:EventCtx.FollowUpSchedule:eventctx_ca320_schedule] trigger410Rows=1[ab1.lg0:ca20:Heal:ta30_chosen]" && w == null, "data.decode.EC40.trigger0Rows2.damageThenSchedule.follow410Rows1.heal5", d40 ?? ("null why=" + w));
        string d39 = RuleCore.AtomFollowUp410DecodeProbeForTest(CardAbilitiesTruth.Find(IdUM39), out w);
        R.Ok(d39 == "frame=trigger0_tactic_followup410 trigger0Rows=1[ab0.lg0:ca320:EventCtx.FollowUpSchedule:eventctx_ca320_schedule] trigger410Rows=1[ab1.lg0:ca110:LineA.Destroy:ta30_chosen]" && w == null, "data.decode.UM39.trigger0Rows1.scheduleOnly.follow410Rows1.destroy", d39 ?? ("null why=" + w));

        // 快照（ForTest 只读门）：EC40 两步 / UM39 一步；全部既有 58 卡 kinds 已在上一条逐字比对
        var s40 = RuleCore.StructuredAtomRowComposerSnapshotForTest(Get(pool, IdEC40));
        R.Ok(s40 != null && s40.Length == 1 && s40[0].Lane == "tactic_body_row_composer" && s40[0].CardId == IdEC40 && s40[0].Name == "Embrace the Pain" && string.Join(",", s40[0].StepKinds) == "LineA.FixedDamage,EventCtx.FollowUpSchedule" && string.Join(",", Array.ConvertAll(s40[0].StepCa, delegate(int x) { return x.ToString(); })) == "10,320",
            "data.snapshot.EC40.laneComposer.name.stepKindsFixedDamage+FollowUpSchedule.stepCa10,320", s40 != null && s40.Length == 1 ? string.Join("/", s40[0].StepKinds) + " ca=" + string.Join("/", Array.ConvertAll(s40[0].StepCa, delegate(int x) { return x.ToString(); })) : "null");
        var s39 = RuleCore.StructuredAtomRowComposerSnapshotForTest(Get(pool, IdUM39));
        R.Ok(s39 != null && s39.Length == 1 && s39[0].Lane == "tactic_body_row_composer" && s39[0].CardId == IdUM39 && s39[0].Name == "Inspired Retribution" && string.Join(",", s39[0].StepKinds) == "EventCtx.FollowUpSchedule" && string.Join(",", Array.ConvertAll(s39[0].StepCa, delegate(int x) { return x.ToString(); })) == "320",
            "data.snapshot.UM39.laneComposer.name.stepKindsScheduleOnly.stepCa320", s39 != null && s39.Length == 1 ? string.Join("/", s39[0].StepKinds) + " ca=" + string.Join("/", Array.ConvertAll(s39[0].StepCa, delegate(int x) { return x.ToString(); })) : "null");
        ResetAll();
    }

    // ════════════════════════════════════════════════════════════════════════════════════════════════════
    //  POS：EC40 自然打出（非致死）表 + 督军目标 + 延迟出队观察器
    // ════════════════════════════════════════════════════════════════════════════════════════════════════
    static void PosEC40Case(OwnerAssertReporter R, List<CardDef> pool, int seed, string tag, int startHp, int maxHp, int wantActual)
    {
        ResetAll();
        var ctx = Ctx(pool, seed); var p0 = ctx.Players[0]; var p1 = ctx.Players[1]; var h0 = p0.Warlord; var h1 = p1.Warlord; var card = Get(pool, IdEC40);
        var t = Place(ctx, 1, 2, Troop("B571_EC40_T_" + tag, 2, maxHp, 1)); if (t != null) t.Health = startHp;
        var by = Place(ctx, 1, 0, Troop("B571_EC40_BY_" + tag, 2, 4, 1));
        var ally = Place(ctx, 0, 3, Troop("B571_EC40_ALLY_" + tag, 2, 4, 1));
        if (card == null || t == null || by == null || ally == null) { R.Ok(false, "pos.EC40." + tag + ".setup", "missing card/unit"); return; }
        string sBy = Stats(by), sAlly = Stats(ally), sH0 = Stats(h0), sH1 = Stats(h1);
        int energy0 = p0.Energy, ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, al0 = ctx.ActionLog.Count; Kit k0 = Now(); int placed;
        int code = PlayFromHand(ctx, card, 2, t, out placed);
        string p = "pos.EC40." + tag + ".";
        int wantDealt = 2, afterHit = startHp - 2; int wantHealEvents = 1;
        R.Ok(code == RuleCodes.OK && p0.Energy == energy0 - 2 && p0.Hand.Count == 0 && p0.Discard.Count == 1 && placed == -1,
            p + "naturalPlayCodeOK.cost2Paid.leftHand.ownDiscard1", "code=" + code + " energy " + energy0 + "→" + p0.Energy + " hand=" + p0.Hand.Count + " placed=" + placed);
        R.Ok(t.Health == maxHp && t.MaxHealth == maxHp && t.IsAlive && ReferenceEquals(p1.Board[2], t),
            p + "targetSurvives.fullHeal" + maxHp + "_from" + startHp + ".sameInstanceStillOnBoard", Stats(t) + " board2Same=" + ReferenceEquals(p1.Board[2], t));
        R.Ok(SameStats(by, sBy) && SameStats(ally, sAlly) && SameStats(h0, sH0) && SameStats(h1, sH1) && p1.Discard.Count == 0 && p1.Hand.Count == 0,
            p + "onlyTargetTouched.bystander.ally.heroesUntouched.enemyDiscard0", Stats(by) + " | " + Stats(ally) + " | " + Stats(h0) + " | " + Stats(h1));
        R.Ok(ctx.RandomNumbersIndex == ri0 && Now().Drift == 0 && Now().FDrift == 0, p + "zeroRng.noDrift", "riΔ=" + (ctx.RandomNumbersIndex - ri0));
        // ActionLog：Play → Hit(2, T) → Trigger(FollowUpResolution 表现拍) → Heal(actual, T)；各恰一条
        int nHit = CountAlog(ctx, al0, EvtKind.Hit), nHeal = CountAlog(ctx, al0, EvtKind.Heal), nTrig = CountAlog(ctx, al0, EvtKind.Trigger), nDeath = CountAlog(ctx, al0, EvtKind.Death);
        var eHit = AlogKind(ctx, al0, EvtKind.Hit, 0); var eHeal = AlogKind(ctx, al0, EvtKind.Heal, 0); var eTrig = AlogKind(ctx, al0, EvtKind.Trigger, 0);
        int iHit = ctx.ActionLog.IndexOf(eHit), iHeal = ctx.ActionLog.IndexOf(eHeal);
        R.Ok(nHit == 1 && nHeal == wantHealEvents && nTrig == 1 && nDeath == 0 && eHit != null && eHeal != null && eTrig != null
            && eHit.Amount == wantDealt && eHit.InstanceId == t.InstanceId && eHit.Player == 1 && eHit.Slot == 2 && eHit.CardId == t.Name
            && eHeal.Amount == wantActual && eHeal.InstanceId == t.InstanceId && eHeal.Player == 1 && eHeal.Slot == 2 && eHeal.CardId == t.Name
            && eTrig.Keyword == "FollowUpResolution" && eTrig.CardId == card.Name && iHit >= 0 && iHeal > iHit,
            p + "actionLog.hit2ThenHealActual" + wantActual + ".singleEach.sameTargetInstance.enemySide", ALogStr(ctx, al0));
        // 事件日志顺序：step0 伤害 → step1 排票(非立即) → tactic 总结 → [既有表现拍] → 票据出队 → 闸通过 → f0 治疗 → 出队完成
        int iStep0 = LogIdx(ctx, ev0, "原子引擎[RowComposer]·EC40·step0：「B571_EC40_T_" + tag + "」 ca10 doDamage 固定 2 点 Normal");
        int iStep1 = LogIdx(ctx, ev0, "原子引擎[RowComposer]·EC40·step1：ca320 followAfterResolution（EventCtx.FollowUpSchedule");
        int iTac = LogIdx(ctx, ev0, "原子引擎[RowComposer]·EC40·tactic：v23 通用行序列组合结算完成 2 步");
        int iPres = LogIdx(ctx, ev0, "「Embrace the Pain」结算完毕 —— 后续结算触发（原版 `FollowUpResolution` = 410）");
        int iDeq = LogIdx(ctx, ev0, "原子引擎[RowComposer]·EC40·followup410：票据 #1 出队");
        int iPass = LogIdx(ctx, ev0, "EC40·followup410：CanTriggerAbility(410) 通过");
        int iF0 = LogIdx(ctx, ev0, "原子引擎[RowComposer]·EC40·f0：「B571_EC40_T_" + tag + "」 ca20 doHeal 固定 5");
        int iDone = LogIdx(ctx, ev0, "EC40·followup410：trigger410 出队结算完成 1 步");
        R.Ok(iStep0 >= 0 && iStep1 > iStep0 && iTac > iStep1 && iPres > iTac && iDeq > iPres && iPass > iDeq && iF0 > iPass && iDone > iF0,
            p + "eventOrder.step0Damage.step1Schedule.tacticSummary.presentationBeat.ticketDeq.gatePass.f0Heal.done", "step0@" + iStep0 + " step1@" + iStep1 + " tac@" + iTac + " pres@" + iPres + " deq@" + iDeq + " pass@" + iPass + " f0@" + iF0 + " done@" + iDone);
        string lStep1 = iStep1 >= 0 ? ctx.Events[iStep1] : ""; string lPass = iPass >= 0 ? ctx.Events[iPass] : ""; string lF0 = iF0 >= 0 ? ctx.Events[iF0] : "";
        R.Ok(lStep1.Contains("入队目标=「B571_EC40_T_" + tag + "」#inst" + t.InstanceId + " seat=1") && lStep1.Contains("priority=0 ⇒ 道 Player") && lStep1.Contains("票据 #1 入队") && lStep1.Contains("只排程、⛔ 非立即结算") && lStep1.Contains("休眠 damage 残块 2..2 只入闸不施加"),
            p + "log.schedule.ticketHoldsChosenTargetSameInst.priority0PlayerLane.notImmediate.dormantDamage2..2NotApplied", lStep1);
        R.Ok(lPass.Contains("载体在墓地/在场 ctx50 ✓") && lPass.Contains("读闸字段 abilityContext,targetCriteria") && lPass.Contains("执行 410 ability[1] 共 1 行") && lPass.Contains("target=「B571_EC40_T_" + tag + "」"),
            p + "log.gatePass.ctx50Cemetery.targetCriteriaEvaluated.thisActingSchedulingCard.targetChosen", lPass);
        R.Ok(lF0.Contains("HealUnit 声明 5 实际治疗=" + wantActual + "（Health " + afterHit + "/" + maxHp + "→" + maxHp + "/" + maxHp + "）") && lF0.Contains("ca20 doHeal 固定 5"),
            p + "log.heal.claimed5_actual" + wantActual + "_hp" + afterHit + "to" + maxHp, lF0);
        R.Ok(CountLog(ctx, ev0, "战术卡：「") == 0 && CountLog(ctx, ev0, "原子引擎[RowComposer]·EC40·step") == 3 && CountLog(ctx, ev0, "原子引擎[RowComposer]·EC40·f0") == 2 && CountLog(ctx, ev0, "原子引擎[RowComposer]·EC40·followup410：") == 3 && CountLog(ctx, ev0, "原子引擎[RowComposer]·EC40·f1") == 0,
            p + "logs.onlyRowComposerPump.noLegacyTextOps.stepLogs3_handlerF0Logs2_pumpLogs3", "legacyTextOps=" + CountLog(ctx, ev0, "战术卡：「") + " step=" + CountLog(ctx, ev0, "原子引擎[RowComposer]·EC40·step") + " f0=" + CountLog(ctx, ev0, "原子引擎[RowComposer]·EC40·f0") + " followup410=" + CountLog(ctx, ev0, "原子引擎[RowComposer]·EC40·followup410："));
        Kit k1 = Now();
        R.Ok(Delta(k0, k1, 1, 3, 3, 0, 1, wantActual, 1, 1, 1, 1, 1, 0, 1), p + "counters.sharedRuns1_steps3_hits3_heals1_healActual" + wantActual + ".pumpRuns1_steps1_sched1_deq1_pass1_rej0_followHits1.oldZero", KD(k0, k1));
        ResetAll();
    }

    static void PosEC40Hero(OwnerAssertReporter R, List<CardDef> pool, int seed)
    {
        ResetAll();
        var ctx = Ctx(pool, seed); var p0 = ctx.Players[0]; var p1 = ctx.Players[1]; var h0 = p0.Warlord; var h1 = p1.Warlord; var card = Get(pool, IdEC40);
        var by = Place(ctx, 1, 0, Troop("B571_EC40_HBY", 2, 4, 1));
        if (card == null || h1 == null || by == null) { R.Ok(false, "pos.EC40.hero.setup", "missing"); return; }
        h1.Health = 4; int hp0 = h1.Health, mhp0 = h1.MaxHealth; string sH0 = Stats(h0), sBy = Stats(by);
        int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, al0 = ctx.ActionLog.Count; Kit k0 = Now(); int placed;
        int code = PlayFromHand(ctx, card, BoardSpec.WarlordSlot, h1, out placed);
        R.Ok(code == RuleCodes.OK && h1.Health == 7 && h1.MaxHealth == mhp0 && h1.IsAlive && ReferenceEquals(p1.Board[BoardSpec.WarlordSlot], h1) && SameStats(h0, sH0) && SameStats(by, sBy) && ctx.RandomNumbersIndex == ri0,
            "pos.EC40.heroTarget.enemyWarlord4hp_take2to2_heal5actual5_to7.includeHeroGatePassed.othersUntouched", "code=" + code + " " + Stats(h1) + " riΔ=" + (ctx.RandomNumbersIndex - ri0));
        var eHit = AlogKind(ctx, al0, EvtKind.Hit, 0); var eHeal = AlogKind(ctx, al0, EvtKind.Heal, 0);
        R.Ok(eHit != null && eHit.InstanceId == h1.InstanceId && eHit.Amount == 2 && eHeal != null && eHeal.InstanceId == h1.InstanceId && eHeal.Amount == 5 && CountAlog(ctx, al0, EvtKind.Heal) == 1,
            "pos.EC40.heroTarget.actionLog.hit2_healActual5_sameHeroInstance", ALogStr(ctx, al0));
        Kit k1 = Now();
        R.Ok(Delta(k0, k1, 1, 3, 3, 0, 1, 5, 1, 1, 1, 1, 1, 0, 1) && CountLog(ctx, ev0, "读闸字段 abilityContext,targetCriteria") == 1, "pos.EC40.heroTarget.counters.healActual5.gatePass1", KD(k0, k1));
        ResetAll();
    }

    /// <summary>非立即结算硬证据：外层 ActionScope 内先排一枚 DelayedInstant 观察器（在全部 Instant 之后、Player 道之前出队）；观察器看到 T 已被前段打到 1/5、票据已入队但尚未出队/过闸/治疗；整个泵结束后才 5/5。</summary>
    static void PosEC40DeferredObserver(OwnerAssertReporter R, List<CardDef> pool, int seed)
    {
        ResetAll();
        var ctx = Ctx(pool, seed); var card = Get(pool, IdEC40);
        var t = Place(ctx, 1, 2, Troop("B571_EC40_OBS", 2, 5, 1)); t.Health = 3;
        int obsHp = -999, obsSched = -1, obsDeq = -1, obsPass = -1, obsHealActual = -1, obsHeals = -1; bool obsRan = false; int code = -999, hpRightAfterCall = -999; int ri0 = ctx.RandomNumbersIndex;
        using (RuleCore.BeginAction(ctx))
        {
            RuleCore.EnqueueAbility(ctx, ActionPriority.DelayedInstant, "B571-observer", delegate
            {
                obsRan = true; obsHp = t.Health; obsSched = RuleCore.AtomFollowUp410ScheduledForTest; obsDeq = RuleCore.AtomFollowUp410DequeuedForTest; obsPass = RuleCore.AtomFollowUp410GatePassForTest; obsHealActual = RuleCore.StructuredAtomRowComposerHealActualForTest; obsHeals = RuleCore.StructuredAtomRowComposerHealsForTest;
            });
            int placed; code = PlayFromHand(ctx, card, 2, t, out placed);
            hpRightAfterCall = t.Health;
        }
        R.Ok(code == RuleCodes.OK && hpRightAfterCall == 3 && obsRan && obsHp == 1 && obsSched == 1 && obsDeq == 0 && obsPass == 0 && obsHealActual == 0 && obsHeals == 0 && t.Health == 5 && ctx.RandomNumbersIndex == ri0,
            "pos.EC40.deferred.notImmediate.observerBeforeTicketSees_postDamage1hp.ticketScheduledButNotDequeued.noHealYet.thenFinal5hp",
            "code=" + code + " hpRightAfterCall=" + hpRightAfterCall + " observer{ran=" + obsRan + " hp=" + obsHp + " sched=" + obsSched + " deq=" + obsDeq + " pass=" + obsPass + " healActual=" + obsHealActual + "} final=" + t.Health + " riΔ=" + (ctx.RandomNumbersIndex - ri0));
        Kit k1 = Now();
        R.Ok(k1.FRuns == 1 && k1.FSched == 1 && k1.FDeq == 1 && k1.FPass == 1 && k1.FRej == 0 && k1.Heals == 1 && k1.HealActual == 4 && k1.Steps == 3 && k1.Hits == 3, "pos.EC40.deferred.afterDrain.countersConfirmSingleTicketSingleHealActual4", KD(new Kit(), k1));
        ResetAll();
    }

    // ════════════════════════════════════════════════════════════════════════════════════════════════════
    //  POS：UM39 Inspired Retribution（同泵第二卡；ca320 调度 → 410 ctx50 → ca110 毁）
    // ════════════════════════════════════════════════════════════════════════════════════════════════════
    static void PosUM39(OwnerAssertReporter R, List<CardDef> pool, int seed)
    {
        ResetAll();
        var ctx = Ctx(pool, seed); var p0 = ctx.Players[0]; var p1 = ctx.Players[1]; var h0 = p0.Warlord; var h1 = p1.Warlord; var card = Get(pool, IdUM39);
        var t = Place(ctx, 1, 2, Troop("B571_UM39_T", 2, 5, 1)); var by = Place(ctx, 1, 0, Troop("B571_UM39_BY", 2, 4, 1)); var ally = Place(ctx, 0, 3, Troop("B571_UM39_ALLY", 2, 4, 1));
        if (card == null || t == null || by == null || ally == null) { R.Ok(false, "pos.UM39.setup", "missing"); return; }
        int tInst = t.InstanceId; string sBy = Stats(by), sAlly = Stats(ally), sH0 = Stats(h0), sH1 = Stats(h1);
        int energy0 = p0.Energy, ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, al0 = ctx.ActionLog.Count, disc0 = p1.Discard.Count;
        RuleCore.ResetStructuredAtomDestroyForTest();
        Kit k0 = Now(); int placed;
        int code = PlayFromHand(ctx, card, 2, t, out placed);
        var eDeath = AlogKind(ctx, al0, EvtKind.Death, 0);
        R.Ok(code == RuleCodes.OK && p0.Energy == energy0 - 5 && p0.Hand.Count == 0 && p0.Discard.Count == 1,
            "pos.UM39.naturalPlayCodeOK.cost5Paid.leftHand.ownDiscard1", "code=" + code + " energy " + energy0 + "→" + p0.Energy + " hand=" + p0.Hand.Count);
        R.Ok(!t.IsAlive && t.Health == 0 && p1.Board[2] == null && p1.Discard.Count == disc0 + 1 && eDeath != null && eDeath.InstanceId == tInst && eDeath.Player == 1 && eDeath.Slot == 2,
            "pos.UM39.targetDestroyed.health0_removedFromBoard.enemyDiscard+1.deathEventSameInst", Stats(t) + " board2=" + (p1.Board[2] != null ? p1.Board[2].Name : "null") + " p1discard=" + p1.Discard.Count + " " + ALogStr(ctx, al0));
        R.Ok(SameStats(by, sBy) && SameStats(ally, sAlly) && SameStats(h0, sH0) && SameStats(h1, sH1) && ctx.RandomNumbersIndex == ri0,
            "pos.UM39.onlyChosenDestroyed.bystander.ally.heroesUntouched.zeroRng", Stats(by) + " | " + Stats(ally) + " | " + Stats(h0) + " | " + Stats(h1) + " riΔ=" + (ctx.RandomNumbersIndex - ri0));
        int nHit = CountAlog(ctx, al0, EvtKind.Hit), nHeal = CountAlog(ctx, al0, EvtKind.Heal), nTrig = CountAlog(ctx, al0, EvtKind.Trigger);
        R.Ok(nHit == 0 && nHeal == 0 && nTrig == 1 && CountAlog(ctx, al0, EvtKind.Death) == 1, "pos.UM39.actionLog.noHit.noHeal.singlePresentationTrigger.singleDeath.destroyNotViaHurt", ALogStr(ctx, al0));
        int iStep0 = LogIdx(ctx, ev0, "原子引擎[RowComposer]·UM39·step0：ca320 followAfterResolution（EventCtx.FollowUpSchedule");
        int iDeq = LogIdx(ctx, ev0, "原子引擎[RowComposer]·UM39·followup410：票据 #1 出队");
        int iPass = LogIdx(ctx, ev0, "UM39·followup410：CanTriggerAbility(410) 通过");
        int iF0 = LogIdx(ctx, ev0, "原子引擎[RowComposer]·UM39·f0：「B571_UM39_T」 ca110 Destroy");
        int iDone = LogIdx(ctx, ev0, "UM39·followup410：trigger410 出队结算完成 1 步");
        string lStep0 = iStep0 >= 0 ? ctx.Events[iStep0] : ""; string lPass = iPass >= 0 ? ctx.Events[iPass] : ""; string lF0 = iF0 >= 0 ? ctx.Events[iF0] : "";
        R.Ok(iStep0 >= 0 && iDeq > iStep0 && iPass > iDeq && iF0 > iPass && iDone > iF0 && lStep0.Contains("入队目标=「B571_UM39_T」#inst" + tInst + " seat=1") && lStep0.Contains("priority=0 ⇒ 道 Player") && lStep0.Contains("只排程、⛔ 非立即结算"),
            "pos.UM39.eventOrder.step0Schedule.ticketDeq.gatePass.f0Destroy.done", "step0@" + iStep0 + " deq@" + iDeq + " pass@" + iPass + " f0@" + iF0 + " done@" + iDone);
        R.Ok(lPass.Contains("载体在墓地/在场 ctx50 ✓") && lPass.Contains("读闸字段 abilityContext）") && !lPass.Contains("targetCriteria）") && lPass.Contains("执行 410 ability[1] 共 1 行") && lF0.Contains("LineA.Destroy") && lF0.Contains("CtlDestroyOne") && CountLog(ctx, ev0, "战术卡：「") == 0,
            "pos.UM39.logs.gatePassCtx50_noCriteria.ability1Row1.destroyByCtlDestroyOne.noLegacyText", lPass + " || " + lF0);
        Kit k1 = Now();
        R.Ok(Delta(k0, k1, 1, 2, 2, 0, 0, 0, 1, 1, 1, 1, 1, 0, 1) && RuleCore.StructuredAtomDestroyedForTest == 1 && RuleCore.StructuredAtomDestroyRowsForTest == 1 && RuleCore.StructuredAtomDestroyCallsForTest == 1 && RuleCore.StructuredAtomDestroyLastDeathDecidableForTest == 1,
            "pos.UM39.counters.sharedRuns1_steps2_hits2_noHeal.pumpRuns1_steps1_sched1_deq1_pass1_followHits1.destroyPrimitive1Call1Destroyed.decidable", KD(k0, k1) + " destroy[rows=" + RuleCore.StructuredAtomDestroyRowsForTest + " calls=" + RuleCore.StructuredAtomDestroyCallsForTest + " destroyed=" + RuleCore.StructuredAtomDestroyedForTest + " decidable=" + RuleCore.StructuredAtomDestroyLastDeathDecidableForTest + "]");
        ResetAll();
    }

    // ════════════════════════════════════════════════════════════════════════════════════════════════════
    //  EDGE：致死边界（恰好 2 血 / 1 血）→ 410 闸拒、不治疗、死亡流程照走
    // ════════════════════════════════════════════════════════════════════════════════════════════════════
    static void EdgeLethalCase(OwnerAssertReporter R, List<CardDef> pool, int seed, string tag, int startHp, int maxHp)
    {
        ResetAll();
        var ctx = Ctx(pool, seed); var p0 = ctx.Players[0]; var p1 = ctx.Players[1]; var h0 = p0.Warlord; var h1 = p1.Warlord; var card = Get(pool, IdEC40);
        var t = Place(ctx, 1, 2, Troop("B571_EDGE_T_" + tag, 2, maxHp, 1)); t.Health = startHp;
        var by = Place(ctx, 1, 0, Troop("B571_EDGE_BY_" + tag, 2, 4, 1)); var ally = Place(ctx, 0, 3, Troop("B571_EDGE_ALLY_" + tag, 2, 4, 1));
        if (card == null || t == null || by == null || ally == null) { R.Ok(false, "edge.lethal." + tag + ".setup", "missing"); return; }
        int tInst = t.InstanceId; string sBy = Stats(by), sAlly = Stats(ally), sH0 = Stats(h0), sH1 = Stats(h1);
        int energy0 = p0.Energy, ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, al0 = ctx.ActionLog.Count, disc0 = p1.Discard.Count; Kit k0 = Now(); int placed;
        int code = PlayFromHand(ctx, card, 2, t, out placed);
        string p = "edge.lethal." + tag + ".";
        R.Ok(code == RuleCodes.OK && p0.Energy == energy0 - 2 && p0.Discard.Count == 1, p + "naturalPlayOK.cost2Paid.cardSpent", "code=" + code + " energy " + energy0 + "→" + p0.Energy);
        R.Ok(!t.IsAlive && t.Health == startHp - 2 && t.Health <= 0 && p1.Board[2] == null && p1.Discard.Count == disc0 + 1,
            p + "targetDiesHp" + startHp + "to" + (startHp - 2) + ".removedFromBoard.enemyDiscard+1", Stats(t) + " board2=" + (p1.Board[2] != null ? p1.Board[2].Name : "null") + " p1discard=" + p1.Discard.Count);
        R.Ok(SameStats(by, sBy) && SameStats(ally, sAlly) && SameStats(h0, sH0) && SameStats(h1, sH1) && ctx.RandomNumbersIndex == ri0,
            p + "noHealLeakToBystanderOrAlliesOrHeroes.zeroRng", Stats(by) + " | " + Stats(ally) + " | " + Stats(h0) + " | " + Stats(h1) + " riΔ=" + (ctx.RandomNumbersIndex - ri0));
        var eDeath = AlogKind(ctx, al0, EvtKind.Death, 0);
        R.Ok(CountAlog(ctx, al0, EvtKind.Hit) == 1 && CountAlog(ctx, al0, EvtKind.Heal) == 0 && CountAlog(ctx, al0, EvtKind.Death) == 1 && CountAlog(ctx, al0, EvtKind.Trigger) == 1 && eDeath != null && eDeath.InstanceId == tInst && eDeath.Player == 1 && eDeath.Slot == 2,
            p + "actionLog.hit1_noHeal_death1_sameInst.presentationTrigger1", ALogStr(ctx, al0));
        int iStep0 = LogIdx(ctx, ev0, "ca10 doDamage 固定 2 点 Normal");
        int iStep1 = LogIdx(ctx, ev0, "step1：ca320 followAfterResolution（EventCtx.FollowUpSchedule");
        int iTac = LogIdx(ctx, ev0, "EC40·tactic：v23 通用行序列组合结算完成 2 步");
        int iDeq = LogIdx(ctx, ev0, "EC40·followup410：票据 #1 出队");
        int iRej = LogIdx(ctx, ev0, "CanTriggerAbility(410) 拒绝（targetCriteria: 候选「B571_EDGE_T_" + tag + "」不满足 criteria（ta=10 cond=220 ex=1））");
        string lRej = iRej >= 0 ? ctx.Events[iRej] : "";
        R.Ok(iStep0 >= 0 && iStep1 > iStep0 && iTac > iStep1 && iDeq > iTac && iRej > iDeq && lRej.Contains("⇒ 本条 trigger410 不触发") && lRej.Contains("不治疗") && lRej.Contains("health=" + (startHp - 2)) && lRej.Contains("alive=False"),
            p + "eventOrder.scheduleThenDequeueThenGateReject.cond220excludeSeesDyingTarget.noHeal", "step0@" + iStep0 + " step1@" + iStep1 + " tac@" + iTac + " deq@" + iDeq + " rej@" + iRej + " || " + lRej);
        R.Ok(CountLog(ctx, ev0, "CanTriggerAbility(410) 通过") == 0 && CountLog(ctx, ev0, "EC40·f0") == 0 && CountLog(ctx, ev0, "EC40·f1") == 0 && CountLog(ctx, ev0, "ca20 doHeal") == 0 && CountLog(ctx, ev0, "待治疗") == 0 && CountLog(ctx, ev0, "trigger410 出队结算完成") == 0,
            p + "noGatePassLog.noFollowupHandlerLog.noPendingHealingRecord.noHealSummary", "pass=" + CountLog(ctx, ev0, "CanTriggerAbility(410) 通过") + " f0=" + CountLog(ctx, ev0, "EC40·f0") + " f1=" + CountLog(ctx, ev0, "EC40·f1") + " heal=" + CountLog(ctx, ev0, "ca20 doHeal"));
        Kit k1 = Now();
        R.Ok(Delta(k0, k1, 1, 2, 2, 0, 0, 0, 1, 0, 1, 1, 0, 1, 0), p + "counters.sharedRuns1_steps2_hits2_declined0_noHeal.healActual0.pumpRuns1_steps0_sched1_deq1_pass0_rej1_followHits0", KD(k0, k1));
        ResetAll();
    }

    // ════════════════════════════════════════════════════════════════════════════════════════════════════
    //  NEG：T 在票据出队前被另一条动作打死（非 EC40 前段伤害）→ 不治已死对象、不误治他人
    // ════════════════════════════════════════════════════════════════════════════════════════════════════
    static void NegKilledBeforeDequeue(OwnerAssertReporter R, List<CardDef> pool, int seed)
    {
        ResetAll();
        var ctx = Ctx(pool, seed); var p0 = ctx.Players[0]; var p1 = ctx.Players[1]; var h0 = p0.Warlord; var h1 = p1.Warlord; var card = Get(pool, IdEC40);
        var t = Place(ctx, 1, 2, Troop("B571_KILL_T", 2, 5, 1)); t.Health = 3;
        var by = Place(ctx, 1, 0, Troop("B571_KILL_BY", 2, 4, 1)); var ally = Place(ctx, 0, 3, Troop("B571_KILL_ALLY", 2, 4, 1));
        if (card == null || t == null || by == null || ally == null) { R.Ok(false, "neg.killedBeforeDequeue.setup", "missing"); return; }
        int tInst = t.InstanceId; string sBy = Stats(by), sAlly = Stats(ally), sH0 = Stats(h0), sH1 = Stats(h1);
        int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, al0 = ctx.ActionLog.Count; Kit k0 = Now();
        bool killerRan = false, obsRan = false; int obsHp = -999, obsDeq = -1, obsPass = -1, obsSched = -1, obsHealActual = -1; int code = -999; int hitByKiller = 0;
        using (RuleCore.BeginAction(ctx))
        {
            RuleCore.EnqueueAbility(ctx, ActionPriority.DelayedInstant, "B571-death-observer", delegate
            {
                obsRan = true; obsHp = t.Health; obsSched = RuleCore.AtomFollowUp410ScheduledForTest; obsDeq = RuleCore.AtomFollowUp410DequeuedForTest; obsPass = RuleCore.AtomFollowUp410GatePassForTest; obsHealActual = RuleCore.StructuredAtomRowComposerHealActualForTest;
            });
            int placed; code = PlayFromHand(ctx, card, 2, t, out placed);
            // Instant 道 FIFO：[tactic-body][cardax] 已在队；此杀手动作排在其后、但仍在 DelayedInstant 观察器与 Player 道票据之前执行。
            RuleCore.EnqueueAbility(ctx, ActionPriority.Instant, "B571-killer", delegate { killerRan = true; hitByKiller = RuleCore.HurtForTest(ctx, t, 10, "B571·另一效果"); });
        }
        R.Ok(code == RuleCodes.OK && killerRan && hitByKiller > 0 && obsRan && !t.IsAlive && obsHp <= 0 && p1.Board[2] == null,
            "neg.interleavedKiller.instantLaneAfterBodyKillsTBeforeTicket.observerBeforeTicketSeesDeadT.targetGone", "code=" + code + " killerRan=" + killerRan + " killerHurt=" + hitByKiller + " obs{hpt=" + obsHp + " deq=" + obsDeq + " pass=" + obsPass + " sched=" + obsSched + " healActual=" + obsHealActual + "} " + Stats(t));
        R.Ok(obsSched == 1 && obsDeq == 0 && obsPass == 0 && obsHealActual == 0 && t.Health <= 0,
            "neg.interleavedKiller.atObserverMoment.ticketScheduledNotYetDequeued.noHealApplied", "obs{sched=" + obsSched + " deq=" + obsDeq + " pass=" + obsPass + " healActual=" + obsHealActual + "} t=" + Stats(t));
        R.Ok(CountAlog(ctx, al0, EvtKind.Heal) == 0 && CountAlog(ctx, al0, EvtKind.Death) == 1 && CountAlog(ctx, al0, EvtKind.Hit) == 2 && SameStats(by, sBy) && SameStats(ally, sAlly) && SameStats(h0, sH0) && SameStats(h1, sH1) && ctx.RandomNumbersIndex == ri0,
            "neg.interleavedKiller.final.noHealEvent.death1.hit2(EC40+killer).bystander.ally.heroesUntouched.zeroRng", ALogStr(ctx, al0) + " | " + Stats(by) + " | " + Stats(ally) + " | " + Stats(h1) + " riΔ=" + (ctx.RandomNumbersIndex - ri0));
        int iDeq = LogIdx(ctx, ev0, "EC40·followup410：票据 #1 出队");
        int iRej = LogIdx(ctx, ev0, "CanTriggerAbility(410) 拒绝（targetCriteria: 候选「B571_KILL_T」不满足 criteria（ta=10 cond=220 ex=1））");
        int iDone = LogIdx(ctx, ev0, "trigger410 出队结算完成");
        R.Ok(iDeq >= 0 && iRej > iDeq && iDone < 0 && CountLog(ctx, ev0, "CanTriggerAbility(410) 通过") == 0 && CountLog(ctx, ev0, "ca20 doHeal") == 0 && CountLog(ctx, ev0, "待治疗") == 0,
            "neg.interleavedKiller.ticketDequeuesThenGateRejectsDeadTarget.f0NeverRuns.noPendingHeal", "deq@" + iDeq + " rej@" + iRej + " done@" + iDone + " pass=" + CountLog(ctx, ev0, "CanTriggerAbility(410) 通过"));
        Kit k1 = Now();
        R.Ok(Delta(k0, k1, 1, 2, 2, 0, 0, 0, 1, 0, 1, 1, 0, 1, 0), "neg.interleavedKiller.counters.sharedRuns1_steps2_hits2_noHeal.pumpRuns1_steps0_sched1_deq1_pass0_rej1_followHits0", KD(k0, k1));
        ResetAll();
    }

    // ════════════════════════════════════════════════════════════════════════════════════════════════════
    //  NEG：无合法目标 / 不指向 → 不排票、不耗 RNG、零状态
    // ════════════════════════════════════════════════════════════════════════════════════════════════════
    static void NegNoTarget(OwnerAssertReporter R, List<CardDef> pool, int seed)
    {
        string p = "neg.noTarget.";
        // ① 自然出牌不点定（slot=-1, chosen=null）：CanPlayTactic 拒绝，卡留在手、能量不减、零计数零 RNG
        {
            ResetAll(); var ctx = Ctx(pool, seed); var p0 = ctx.Players[0]; var card = Get(pool, IdEC40);
            var t = Place(ctx, 1, 2, Troop("B571_NOTGT_T", 2, 3, 1)); string sT = Stats(t); int energy0 = p0.Energy, ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; Kit k0 = Now();
            var inst = ctx.NewInstance(card); p0.Hand.Add(inst); int idx = p0.Hand.Count - 1; int placed;
            int code = RuleCore.PlayCard(ctx, 0, idx, -1, out placed, null);
            R.Ok(code != RuleCodes.OK && p0.Hand.Count == 1 && ReferenceEquals(p0.Hand[0], inst) && p0.Energy == energy0 && SameStats(t, sT) && ctx.RandomNumbersIndex == ri0 && AllZero(Now()) && ctx.ActionQueue.Count == 0,
                p + "naturalPlayWithoutTargetRejected.cardStaysInHand.energyUntouched.noTicket.noCounters.zeroRng", "code=" + code + " hand=" + p0.Hand.Count + " energy=" + p0.Energy + " queue=" + ctx.ActionQueue.Count + " " + KD(k0, Now()));
            R.Ok(CountLog(ctx, ev0, "followup410") == 0 && CountLog(ctx, ev0, "step1") == 0, p + "naturalPlayWithoutTarget.noScheduleLogs", Tail(ctx, ev0, 4));
        }
        // ② 直调同一帧链且 chosen=null（非点定进入本帧）：前段 ca10 无收件人不动血；ca320 不排票、不掷骰、零计数 hits/declined 口径如实
        {
            ResetAll(); var ctx = Ctx(pool, seed + 1); var card = Get(pool, IdEC40);
            var t = Place(ctx, 1, 2, Troop("B571_NOTGT_T2", 2, 3, 1)); string sT = Stats(t); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, al0 = ctx.ActionLog.Count; Kit k0 = Now(); int fired = -1;
            bool owned = DirectTactic(ctx, 0, card, null, out fired);
            Kit k1 = Now();
            R.Ok(owned && fired == 0 && SameStats(t, sT) && ctx.RandomNumbersIndex == ri0 && ctx.ActionQueue.Count == 0 && CountAlog(ctx, al0, EvtKind.Hit) == 0 && CountAlog(ctx, al0, EvtKind.Heal) == 0,
                p + "directChosenNull.claimedButFired0.targetUntouched.noEvents.zeroRng.queueEmpty", "owned=" + owned + " fired=" + fired + " queue=" + ctx.ActionQueue.Count + " riΔ=" + (ctx.RandomNumbersIndex - ri0));
            R.Ok(Delta(k0, k1, 1, 2, 0, 1, 0, 0, 1, 0, 0, 0, 0, 0, 0), p + "directChosenNull.counters.sharedRuns1_steps2_hits0_declined1.pumpRuns1_sched0_deq0", KD(k0, k1));
            R.Ok(CountLog(ctx, ev0, "无合法入队目标（chosen=null）⇒ ⛔ 不排票据、不掷骰、不改状态") == 1 && CountLog(ctx, ev0, "票据 #") == 0 && CountLog(ctx, ev0, "followup410：") == 0 && CountLog(ctx, ev0, "ca10 doDamage 固定 2 点 Normal") == 1 && CountLog(ctx, ev0, "目标 0 个 · 命中(调用 Hurt) 0") == 1,
                p + "directChosenNull.logs.scheduleHandlerRefusesTicket.noTicketLog.noFollowup.noHurt", Tail(ctx, ev0, 10));
        }
        // ③ UM39 同样：chosen=null 直接进入 → 不排票、不摧毁、零 RNG
        {
            ResetAll(); var ctx = Ctx(pool, seed + 2); var card = Get(pool, IdUM39);
            var t = Place(ctx, 1, 2, Troop("B571_NOTGT_T3", 2, 5, 1)); string sT = Stats(t); int ri0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int fired = -7;
            bool owned = DirectTactic(ctx, 0, card, null, out fired);
            R.Ok(owned && fired == 0 && SameStats(t, sT) && ctx.RandomNumbersIndex == ri0 && ctx.ActionQueue.Count == 0 && Delta(k0, Now(), 1, 1, 0, 1, 0, 0, 1, 0, 0, 0, 0, 0, 0),
                p + "UM39.directChosenNull.claimedFired0.targetAliveUntouched.noTicket.zeroRng", "owned=" + owned + " fired=" + fired + " " + Stats(t) + " " + KD(k0, Now()));
        }
        ResetAll();
    }

    // ════════════════════════════════════════════════════════════════════════════════════════════════════
    //  NEG：整卡漂移（truth 形状破坏）→ 整帧拒认回落旧路；零计数零状态；运行期投影漂移 → Drift
    // ════════════════════════════════════════════════════════════════════════════════════════════════════
    static void NegTruthShapeCase(OwnerAssertReporter R, List<CardDef> pool, int seed, string tag, Action mutate, Action restore, string whyNeedle)
    {
        ResetAll();
        var ctx = Ctx(pool, seed); var card = Get(pool, IdEC40); var tc = CardAbilitiesTruth.Find(IdEC40);
        var t = Place(ctx, 1, 2, Troop("B571_MUT_T_" + tag, 2, 3, 1)); string sT = Stats(t); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, al0 = ctx.ActionLog.Count; Kit k0 = Now();
        string why = null, dp = null, ex = null; bool owns = true; bool direct = true; int fired = -123; int code = -999; int placed = -1; string sTAfter = null; string tail = "";
        mutate();
        try
        {
            dp = RuleCore.AtomFollowUp410DecodeProbeForTest(tc, out why);
            owns = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card);
            direct = DirectTactic(ctx, 0, card, t, out fired);
            sTAfter = Stats(t); tail = Tail(ctx, ev0, 6);
        }
        catch (Exception e) { ex = e.GetType().Name + ": " + e.Message; }
        finally { restore(); }
        Kit k1 = Now();
        R.Ok(ex == null && dp == null && !owns && !direct && fired == 0 && SameStats(t, sT) && ctx.RandomNumbersIndex == ri0 && CountAlog(ctx, al0, EvtKind.Hit) == 0 && CountAlog(ctx, al0, EvtKind.Heal) == 0 && ctx.ActionQueue.Count == 0,
            "neg.truthShape." + tag + ".frameNotMine.ownsFalse.directFalse.fired0.targetUntouched.zeroRng.noTicket", "why=" + (why ?? "null") + " owns=" + owns + " direct=" + direct + " fired=" + fired + " " + sTAfter + " ex=" + (ex ?? "null"));
        R.Ok(why != null && why.IndexOf(whyNeedle, StringComparison.Ordinal) >= 0 && AllZero(k1) && ctx.RandomNumbersIndex == ri0,
            "neg.truthShape." + tag + ".reason[" + whyNeedle + "].zeroAllCounters.zeroDrift", "why=" + (why ?? "null") + " " + KD(k0, k1));
        // 还原后立刻恢复认领（纯读门；真实牌未被改动）
        string wBack; string dpBack = RuleCore.AtomFollowUp410DecodeProbeForTest(tc, out wBack); bool ownsBack = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card);
        R.Ok(dpBack != null && wBack == null && ownsBack, "neg.truthShape." + tag + ".restoredDecodesAndOwnsAgain", dpBack ?? ("null why=" + wBack));
        ResetAll();
    }

    static void NegTruthAndRuntimeDrift(OwnerAssertReporter R, List<CardDef> pool, int seed)
    {
        // ① 加一行（ab0.logic 2→3 行）
        var tc0 = CardAbilitiesTruth.Find(IdEC40);
        NegTruthShapeCase(R, pool, seed + 1, "extraRow", delegate { var o = tc0.abilities[0].logic; tc0.abilities[0].logic = new CardAbilitiesTruth.LogicDto[] { o[0], o[1], o[0] }; }, delegate { var o = tc0.abilities[0].logic; tc0.abilities[0].logic = new CardAbilitiesTruth.LogicDto[] { o[0], o[1] }; }, "是 ca320 但不在末行");
        // ② 改 ca：ca20→21（410 行为未知原子）
        var tc1 = CardAbilitiesTruth.Find(IdEC40);
        NegTruthShapeCase(R, pool, seed + 2, "ca20to21", delegate { tc1.abilities[1].logic[0].chosenAbility = 21; }, delegate { tc1.abilities[1].logic[0].chosenAbility = 20; }, "ability[1] 行列表不可解");
        // ③ 改 ca：ca320→325（调度行不是 ca320）
        var tc2 = CardAbilitiesTruth.Find(IdEC40);
        NegTruthShapeCase(R, pool, seed + 3, "ca320to325", delegate { tc2.abilities[0].logic[1].chosenAbility = 325; }, delegate { tc2.abilities[0].logic[1].chosenAbility = 320; }, "末行 chosenAbility=325");
        // ④ 改 ca：前段 ca10→30（本泵固定伤害行形状断裂）
        var tc3 = CardAbilitiesTruth.Find(IdEC40);
        NegTruthShapeCase(R, pool, seed + 4, "ca10to30", delegate { tc3.abilities[0].logic[0].chosenAbility = 30; }, delegate { tc3.abilities[0].logic[0].chosenAbility = 10; }, "ability[0] 行列表不可解");
        // ⑤ 改 410 abilityContext 50→30（不再是在场或墓地）
        var tc4 = CardAbilitiesTruth.Find(IdEC40);
        NegTruthShapeCase(R, pool, seed + 5, "ctx50to30", delegate { tc4.abilities[1].abilityContext = 30; }, delegate { tc4.abilities[1].abilityContext = 50; }, "ability[1].abilityContext=30≠50");
        // ⑥ 改 410 闸：追加 keywordFilter（本版未接的筛选）→ 拒认
        var tc5 = CardAbilitiesTruth.Find(IdEC40);
        NegTruthShapeCase(R, pool, seed + 6, "gateKeywordFilter", delegate { tc5.abilities[1].targetCriteria.keywordFilter = 10; }, delegate { tc5.abilities[1].targetCriteria.keywordFilter = 0; }, "410 闸夹带阵营/关键词/特性筛选");
        // ⑦ 改 ca320 行休眠 damage 2..2→2..3（区间残块不在封闭形）→ 拒认
        var tc6 = CardAbilitiesTruth.Find(IdEC40);
        NegTruthShapeCase(R, pool, seed + 7, "ca320DormantDamageRange", delegate { tc6.abilities[0].logic[1].damage.maxDamage = 3; }, delegate { tc6.abilities[0].logic[1].damage.maxDamage = 2; }, "ca320 休眠 damage 不在封闭残形");

        // ⑧ 运行期投影：真卡真 CardDef + truth.targeted 临时 1→0 ⇒ 解码仍过，投影报 "runtime Targeted=1≠truth 0"；本帧 Drift+1、零执行计数；同因去重；还原恢复
        {
            ResetAll(); var card = Get(pool, IdEC40); var tc = CardAbilitiesTruth.Find(IdEC40); string pwhy; string ok0 = RuleCore.AtomFollowUp410RuntimeProbeForTest(card, tc, out pwhy);
            R.Ok(ok0 == null && pwhy == null && tc.targeted == 1 && card.Targeted == 1, "neg.runtimeDrift.baseline.liveEC40.projectsNull", "rw=" + (ok0 ?? "null") + " planWhy=" + (pwhy ?? "null"));
            int t0 = tc.targeted; Kit k0 = Now(); string rw = null, pw = null, rw2 = null, pw2 = null;
            try { tc.targeted = 0; rw = RuleCore.AtomFollowUp410RuntimeProbeForTest(card, tc, out pw); rw2 = RuleCore.AtomFollowUp410RuntimeProbeForTest(card, tc, out pw2); }
            finally { tc.targeted = t0; }
            Kit k1 = Now(); string pwhy3; string okAfter = RuleCore.AtomFollowUp410RuntimeProbeForTest(card, tc, out pwhy3); Kit k2 = Now();
            R.Ok(rw != null && rw.IndexOf("runtime Targeted=" + card.Targeted + "≠truth 0", StringComparison.Ordinal) >= 0 && pw == null && k1.FDrift - k0.FDrift == 1 && k1.Runs == k0.Runs && k1.Steps == k0.Steps && k1.Hits == k0.Hits && k1.FRuns == k0.FRuns && k1.FSched == k0.FSched && OldSame(k0, k1),
                "neg.runtimeDrift.truthTargeted1to0.rejectedWithOwnDrift1.zeroExecCounters.otherOwnersSame", "rw=" + (rw ?? "null") + " " + KD(k0, k1));
            R.Ok(rw2 != null && string.Equals(rw, rw2, StringComparison.Ordinal) && k1.FDrift == 1 + k0.FDrift && okAfter == null && pwhy3 == null && k2.FDrift == k1.FDrift && k2.Runs == 0,
                "neg.runtimeDrift.sameCauseDeduped.ownDriftFrozen.restoredProjectsNullAgain", "rw2=" + (rw2 ?? "null") + " after=" + (okAfter ?? "null") + " " + KD(k0, k2));
        }
        ResetAll();
    }

    // ════════════════════════════════════════════════════════════════════════════════════════════════════
    //  OLD：旧 owner 卡 GOF31 / ASH73 不被本帧抢；非成员 T410 卡 / TAU40 / EC49 明确未认领
    // ════════════════════════════════════════════════════════════════════════════════════════════════════
    static void SectionNotMineAndOldOwners(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetAll(); Kit k0 = Now();
        string w = null;
        // GOF31：maxTargets=1 → 本帧早退；旧 owner StructuredFollowUp410OwnsForTest 认领不变（B481 在 all 中 154/0 绿）
        var g31 = Get(pool, "GOF31"); var g31tc = CardAbilitiesTruth.Find("GOF31");
        string d31 = g31 != null ? RuleCore.AtomFollowUp410DecodeProbeForTest(g31tc, out w) : "noget"; string w31 = w;
        R.Ok(d31 == null && w31 != null && w31.IndexOf("maxTargets=1", StringComparison.Ordinal) >= 0 && RuleCore.StructuredFollowUp410OwnsForTest(g31) && RuleCore.AtomFollowUp410RuntimeProbeForTest(g31, g31tc, out w) == null,
            "old.GOF31.notDecodedByPump.maxTargets1.legacyStructuredFollowUp410OwnerStillOwns", "why=" + (w31 ?? "null"));
        // ASH73：maxTargets=2 + ca325（不是 ca320）→ 本帧拒认；旧 owner StructuredAsh73OwnsForTest 认领不变（B483 在 all 中 67/0 绿）
        var a73 = Get(pool, "ASH73"); var a73tc = CardAbilitiesTruth.Find("ASH73");
        string d73 = a73 != null ? RuleCore.AtomFollowUp410DecodeProbeForTest(a73tc, out w) : "noget"; string w73 = w;
        R.Ok(d73 == null && w73 != null && w73.IndexOf("maxTargets=2", StringComparison.Ordinal) >= 0 && RuleCore.StructuredAsh73OwnsForTest(a73) && RuleCore.AtomFollowUp410RuntimeProbeForTest(a73, a73tc, out w) == null,
            "old.ASH73.notDecodedByPump.maxTargets2.legacyStructuredAsh73OwnerStillOwns", "why=" + (w73 ?? "null"));
        // 明确未认领的同簇 T410 卡（零计数零 Drift，交旧路）
        string[][] nm = new string[][] {
            new string[] { "EC49", "410 闸夹带数值筛选" },
            new string[] { "TAU40", "ca320 行 heal 非中性" },
        };
        int nmOk = 0; var nmBad = new List<string>();
        foreach (var pair in nm)
        {
            var c = Get(pool, pair[0]); var tc = CardAbilitiesTruth.Find(pair[0]); string why; string dp = RuleCore.AtomFollowUp410DecodeProbeForTest(tc, out why);
            bool owns = c != null && RuleCore.StructuredAtomOwnsRowComposerTacticForTest(c);
            if (dp == null && why != null && why.IndexOf(pair[1], StringComparison.Ordinal) >= 0 && !owns) nmOk++; else nmBad.Add(pair[0] + ":" + (why ?? "accepted") + ":owns=" + owns);
        }
        R.Ok(nmOk == 2, "notMine.t410Cluster.EC49(attackFilterOption9).TAU40(residueHeal100).explicitlyRejected.notClaimed", "ok=" + nmOk + "/2 bad=" + string.Join(" ; ", nmBad.ToArray()));
        R.Ok(OldSame(k0, Now()) && Now().Drift == k0.Drift && AllZero(Now()), "notMineAndOldOwners.pureDecodeZeroCounters.zeroDrift", KD(k0, Now()));
        ResetAll();
    }

    public static void Run()
    {
        var R = new OwnerAssertReporter(Tag);
        try
        {
            var pool = CardDatabase.Load(); CardAbilitiesTruth.WarmUp();
            if (pool == null || pool.Count == 0) { R.Ok(false, "host.pool.load", "pool empty"); R.Finish(); return; }
            R.Section("DATA", delegate { SectionData(R, pool); });
            R.Section("POS_EC40", delegate
            {
                // start/max/actual：受 2 伤后对同一目标治 5，封顶 MaxHealth；实际治疗 = min(5, MaxHealth-(start-2))
                PosEC40Case(R, pool, SeedBase + 1, "3of5", 3, 5, 4);
                PosEC40Case(R, pool, SeedBase + 2, "4of5", 4, 5, 3);
                PosEC40Case(R, pool, SeedBase + 3, "5of5", 5, 5, 2);
                PosEC40Case(R, pool, SeedBase + 4, "3of3", 3, 3, 2);
            });
            R.Section("POS_OBSERVER", delegate { PosEC40DeferredObserver(R, pool, SeedBase + 100); });
            // 督军目标正例单列（在 POS_EC40 之后；后者若某档异常不阻断本段）
            R.Section("POS_HERO", delegate { PosEC40Hero(R, pool, SeedBase + 101); });
            R.Section("POS_UM39", delegate { PosUM39(R, pool, SeedBase + 102); });
            R.Section("EDGE_LETHAL", delegate
            {
                EdgeLethalCase(R, pool, SeedBase + 200, "2of5", 2, 5);
                EdgeLethalCase(R, pool, SeedBase + 201, "2of3", 2, 3);
                EdgeLethalCase(R, pool, SeedBase + 202, "1of5", 1, 5);
                EdgeLethalCase(R, pool, SeedBase + 203, "1of1", 1, 1);
            });
            R.Section("NEG_INTERLEAVE", delegate { NegKilledBeforeDequeue(R, pool, SeedBase + 300); });
            R.Section("NEG_NOTARGET", delegate { NegNoTarget(R, pool, SeedBase + 400); });
            R.Section("NEG_DRIFT", delegate { NegTruthAndRuntimeDrift(R, pool, SeedBase + 500); });
            R.Section("NOTMINE_OLD", delegate { SectionNotMineAndOldOwners(R, pool); });
        }
        catch (Exception e) { R.Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace); }
        finally { ResetAll(); }
        R.Finish();
    }
}
